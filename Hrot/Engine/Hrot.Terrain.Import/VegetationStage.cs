using System.Globalization;
using System.Numerics;
using System.Xml;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

internal sealed record Wood(IReadOnlyList<(double X, double Y)> Ring, double Density, string? Look = null);   // ⭐ CE-12023 — Look: an image generator's mark (a wood "burnt")

internal sealed class VegetationResult
{
    public List<Wood> Woods { get; } = new();
    public List<(double X, double Y)> LoneTrees { get; } = new();
}

/// <summary>
/// ⭐ I-j: woods from <c>woods.geojson</c> POLYGONS with their density, else <c>trees.csv</c> through <see cref="TerrainWoods.Cluster"/> (the
/// importer's one clustering, roads left open); lone trees → tree points; scrub is not imported (no class yet, T-8) — reported.
/// </summary>
internal static class VegetationStage
{
    public static VegetationResult Run(InputSetReader set, double swX, double swY, double width, double height,
                                       IReadOnlyList<TerrainWoods.RoadSegment> roads, ImportReport rep)
    {
        var res = new VegetationResult();
        var trees = set.ReadTrees();
        if (set.Has(InputSetLayout.Woods))
        {
            // ⭐ CE-5512 (W-8 for wood POLYGONS) — a road through a wood is left open, the trees RoadGap back from its edge
            var corridors = RoadClearing.Corridors(roads, RoadClearing.Gap);
            foreach (var a in set.ReadAreas(InputSetLayout.Woods))
            {
                var ring = a.Ring.Take(a.Ring.Count - 1).Select(p => (Math.Round(p.X - swX, 3), Math.Round(p.Y - swY, 3))).ToList();
                var pieces = RoadClearing.Cut(ring, corridors);
                if (pieces == null) { res.Woods.Add(new Wood(ring, a.Density ?? TerrainWoods.DefaultDensity, a.Look)); continue; }
                rep.WoodsCutByRoads++;
                foreach (var piece in pieces) res.Woods.Add(new Wood(piece, a.Density ?? TerrainWoods.DefaultDensity, a.Look));
            }
            rep.WoodsPolygons = res.Woods.Count;
            foreach (var (x, y, _) in trees)
                if (!RoadClearing.Inside(corridors, x - swX, y - swY)) AddLone(res, x - swX, y - swY, width, height);
                else rep.TreesOffRoads++;
        }
        else
        {
            var pts = new List<Vector2>(trees.Count);
            foreach (var (x, y, _) in trees)
            {
                var v = new Vector2((float)(x - swX), (float)(y - swY));
                if (v.X >= 0 && v.Y >= 0 && v.X <= width && v.Y <= height) pts.Add(v);
            }
            var r = TerrainWoods.Cluster(pts.ToArray(), Vector2.Zero, new Vector2((float)width, (float)height), roads);
            foreach (var wr in r.Woods)
                res.Woods.Add(new Wood(new (double, double)[] { (wr.Min.X, wr.Min.Y), (wr.Max.X, wr.Min.Y), (wr.Max.X, wr.Max.Y), (wr.Min.X, wr.Max.Y) }, wr.Density));
            foreach (int i in r.LoneTrees) res.LoneTrees.Add((pts[i].X, pts[i].Y));
            rep.WoodsFromPoints = res.Woods.Count;
        }
        rep.LoneTrees = res.LoneTrees.Count;
        rep.ScrubPolygons = set.Has(InputSetLayout.Scrub) ? set.ReadAreas(InputSetLayout.Scrub).Count : 0;   // ⭐ CE-5502 — written as scrub surfaces by the world writer
        return res;
    }

    private static void AddLone(VegetationResult res, double x, double y, double w, double h)
    {
        if (x >= 0 && y >= 0 && x <= w && y <= h) res.LoneTrees.Add((Math.Round(x, 2), Math.Round(y, 2)));
    }
}

/// <summary>The lanes of a SUMO net as road segments (terrain-local, half the lane width) — what the woods leave open.</summary>
internal static class NetRoads
{
    public static List<TerrainWoods.RoadSegment> Read(string netPath, double anchorX, double anchorY)
    {
        var list = new List<TerrainWoods.RoadSegment>();
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using var r = XmlReader.Create(netPath, settings);
        while (r.Read())
        {
            if (r.NodeType != XmlNodeType.Element || r.Name != "lane") continue;
            string? shape = r.GetAttribute("shape");
            if (shape == null) continue;
            float half = float.TryParse(r.GetAttribute("width"), NumberStyles.Float, CultureInfo.InvariantCulture, out var wd) ? wd / 2f : 1.6f;
            var pts = shape.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s =>
            {
                var c = s.Split(',');
                return new Vector2((float)(double.Parse(c[0], CultureInfo.InvariantCulture) - anchorX), (float)(double.Parse(c[1], CultureInfo.InvariantCulture) - anchorY));
            }).ToList();
            for (int i = 0; i + 1 < pts.Count; i++) list.Add(new TerrainWoods.RoadSegment(pts[i], pts[i + 1], half));
        }
        return list;
    }
}

/// <summary>
/// ⭐ <c>CE-5512</c> (DESIGN_Terrain_World W-8, for wood POLYGONS) — the roads' corridors and the woods cut by them. W-8 left a wood CELL a road crosses open, but only
/// for woods clustered from tree points; a wood POLYGON (OSM <c>natural=wood</c>, WorldCover) was planted straight over its roads. 🔒 User, `2026-12-28`: <i>"If there is a
/// road on the island, then we cannot plant the trees in the middle of the road. The trees must stay away from the road and also a little with some gap from the road."</i>
/// </summary>
public static class RoadClearing
{
    /// <summary>The clear ground between a lane's edge and the first tree (m).</summary>
    public const double Gap = 3;
    /// <summary>A piece of wood smaller than this after the cut is dropped (m²).</summary>
    public const double MinPiece = 25;

    /// <summary>Every lane, its half width + <paramref name="gap"/> each side, round ends (so junctions close), as one set of polygons.</summary>
    public static PathsD Corridors(IReadOnlyList<TerrainWoods.RoadSegment> roads, double gap)
    {
        var result = new PathsD();
        // grouped by width: one inflate per width keeps it linear
        foreach (var byWidth in roads.GroupBy(r => Math.Round(r.HalfWidth, 2)))
        {
            var lines = new PathsD(byWidth.Select(r => new PathD(new[] { new PointD(r.A.X, r.A.Y), new PointD(r.B.X, r.B.Y) })));
            result.AddRange(Clipper.InflatePaths(lines, byWidth.Key + gap, JoinType.Round, EndType.Round, 2, 2));
        }
        return result.Count == 0 ? result : Clipper.Union(result, new PathsD(), FillRule.NonZero, 2);
    }

    /// <summary>The wood <paramref name="ring"/> (open, terrain-local) with <paramref name="corridors"/> cut out, as hole-free rings (<see cref="HoleFree"/>);
    /// null when no corridor touches it (kept exactly as it was).</summary>
    public static List<List<(double X, double Y)>>? Cut(IReadOnlyList<(double X, double Y)> ring, PathsD corridors)
    {
        if (corridors.Count == 0) return null;
        var wood = new PathD(ring.Select(p => new PointD(p.X, p.Y)));
        var wb = Clipper.GetBounds(new PathsD { wood });
        var near = new PathsD(corridors.Where(c => Clipper.GetBounds(new PathsD { c }).Intersects(wb)));
        if (near.Count == 0) return null;
        var left = Clipper.Difference(new PathsD { wood }, near, FillRule.NonZero, 2);
        if (Math.Abs(left.Sum(Clipper.Area) - Math.Abs(Clipper.Area(wood))) < 0.01) return null;
        return HoleFree.Split(left).Where(p => Clipper.Area(p) >= MinPiece)
            .Select(p => p.Select(q => (Math.Round(q.x, 3), Math.Round(q.y, 3))).ToList()).ToList();
    }

    /// <summary>Is (<paramref name="x"/>, <paramref name="y"/>) on a corridor?</summary>
    public static bool Inside(PathsD corridors, double x, double y)
    {
        int w = 0; var pt = new PointD(x, y);
        foreach (var c in corridors)
            if (Clipper.PointInPolygon(pt, c) != PointInPolygonResult.IsOutside) w += Clipper.Area(c) >= 0 ? 1 : -1;
        return w > 0;
    }
}
