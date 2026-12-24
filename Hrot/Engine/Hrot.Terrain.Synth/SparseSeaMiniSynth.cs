using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5091</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6, stage B0) — the LIGHT sea test terrain for sparse terrain: a 20 × 20 km SEA with a 3 km piece of
/// coast at its north edge, ONE 1.5 × 1 km fine coastal INSET (a harbour basin 15 m deep, a quay, a beach), an ISLAND and a 3 m SHOAL on the line from the south to the
/// harbour, and a dredged approach. Written in two parts like <see cref="SparseLandMiniSynth"/>: <c>inset</c> (1 m) and <c>outer</c> (50 m).
/// </summary>
public static class SparseSeaMiniSynth
{
    public const string Name = "sparse-sea-mini";
    public const double Half = 10000, OuterCell = 50, InsetCell = 1;
    public const double CoastHalfWidth = 1500, ShoreY = 8000, BeachTop = 2.5;
    public const double InsetMinX = -750, InsetMinY = 7600, InsetMaxX = 750, InsetMaxY = 8600;
    public const double BasinHalfWidth = 200, BasinFromY = 7900, QuayY = 8250, BasinDepth = 15, QuayTop = 2.0;
    public static readonly (double X, double Y) Island = (0, 0), ShoalCentre = (0, 4000);
    public const double IslandRadius = 600, IslandTop = 25, ShoalRadius = 400, ShoalDepth = 3;

    private static bool Land(double x, double y) => Math.Abs(x) <= CoastHalfWidth && y >= ShoreY;
    private static bool InBasin(double x, double y) => Math.Abs(x) <= BasinHalfWidth && y >= BasinFromY && y <= QuayY;

    public static float Height(double x, double y)
    {
        double h;
        if (InBasin(x, y)) h = -BasinDepth;
        else if (Land(x, y))
        {
            double up = y - ShoreY;
            h = 0.5 + Math.Min(40, up * 0.04) + (Math.Abs(x) <= BasinHalfWidth + 80 && y > QuayY && y < QuayY + 60 ? QuayTop - 0.5 : 0);
        }
        else
        {
            double dx = Math.Max(0, Math.Abs(x) - CoastHalfWidth), dy = Math.Max(0, ShoreY - y);
            double d = Math.Sqrt(dx * dx + dy * dy);
            h = -Math.Min(80, 2 + d * 0.03);   // a beach shelving out to deep water
            if (Math.Abs(x) <= BasinHalfWidth && y < BasinFromY && y > ShoreY - 2000) h = Math.Min(h, -16);   // the dredged approach
        }
        h = Math.Max(h, Mound(x, y, Island, IslandRadius, IslandTop));
        h = Math.Max(h, Mound(x, y, ShoalCentre, ShoalRadius, -ShoalDepth));
        if (Land(x, y)) h = Math.Max(h, Mound(x, y, Bluff, BluffRadius, BluffTop));   // ⭐ pass 4 — sentry B's bluff (sp-hull-down), on the coast, outside the inset
        return (float)h;
    }

    public static readonly (double X, double Y) Bluff = (1200, 8150);
    public const double BluffRadius = 120, BluffTop = 65;

    private static double Mound(double x, double y, (double X, double Y) c, double r, double top)
    {
        double q = Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) / r;
        return q >= 1.3 ? double.NegativeInfinity : top - (top + 30) * (q / 1.3) * (q / 1.3);
    }

    /// <summary>The sea: the map minus the coast's land; the basin is sea.</summary>
    public static List<AreaFeature> Water(double minX, double minY, double maxX, double maxY)
    {
        var shore = new List<(double X, double Y)>();
        for (double x = CoastHalfWidth; x >= -CoastHalfWidth - 1e-9; x -= 50)
        {
            if (x < BasinHalfWidth + 50 && x > BasinHalfWidth) { shore.Add((x, ShoreY)); shore.Add((BasinHalfWidth, ShoreY)); shore.Add((BasinHalfWidth, QuayY)); shore.Add((-BasinHalfWidth, QuayY)); shore.Add((-BasinHalfWidth, ShoreY)); continue; }
            if (Math.Abs(x) <= BasinHalfWidth) continue;
            shore.Add((x, ShoreY));
        }
        var ring = new List<(double X, double Y)> { (-Half, -Half), (Half, -Half), (Half, Half), (CoastHalfWidth, Half) };
        ring.AddRange(shore);
        ring.Add((-CoastHalfWidth, Half)); ring.Add((-Half, Half)); ring.Add((-Half, -Half));
        // clip to the part's bounds (the inset sees only its piece of sea)
        var clipped = Clip(ring, minX, minY, maxX, maxY);
        return clipped.Count >= 4 ? new List<AreaFeature> { new(clipped, "sea") { Level = 0 } } : new List<AreaFeature>();
    }

    /// <summary>Sutherland–Hodgman clip of a closed ring to a rectangle (the sea ring is simple; the result is closed, counter-clockwise as the input).</summary>
    private static List<(double X, double Y)> Clip(List<(double X, double Y)> ring, double x0, double y0, double x1, double y1)
    {
        List<(double X, double Y)> Edge(List<(double X, double Y)> pts, Func<(double X, double Y), bool> inside, Func<(double X, double Y), (double X, double Y), (double X, double Y)> cut)
        {
            var o = new List<(double X, double Y)>();
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                bool ia = inside(a), ib = inside(b);
                if (ia) o.Add(a);
                if (ia != ib) o.Add(cut(a, b));
            }
            if (o.Count > 0) o.Add(o[0]);
            return o;
        }
        (double, double) Lx(double x, (double X, double Y) a, (double X, double Y) b) => (x, a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X));
        (double, double) Ly(double y, (double X, double Y) a, (double X, double Y) b) => (a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y), y);
        var r = Edge(ring, p => p.X >= x0, (a, b) => Lx(x0, a, b));
        r = Edge(r, p => p.X <= x1, (a, b) => Lx(x1, a, b));
        r = Edge(r, p => p.Y >= y0, (a, b) => Ly(y0, a, b));
        r = Edge(r, p => p.Y <= y1, (a, b) => Ly(y1, a, b));
        return r;
    }

    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (0, QuayY + 30), (0, InsetMaxY - 20) }),
        (RoadClass.Unclassified, new (double, double)[] { (-600, QuayY + 30), (600, QuayY + 30) }),
    };

    public static IReadOnlyList<string> Write(string dir, TextWriter log, string part)
    {
        Directory.CreateDirectory(dir);
        bool inset = part == "inset";
        double minX = inset ? InsetMinX : -Half, minY = inset ? InsetMinY : -Half, maxX = inset ? InsetMaxX : Half, maxY = inset ? InsetMaxY : Half, cell = inset ? InsetCell : OuterCell;
        var frame = new UtmFrame(33, false, 500000, 4800000);
        int cols = (int)Math.Round((maxX - minX) / cell) + 1, rows = (int)Math.Round((maxY - minY) / cell) + 1;
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(minX, minY, cell, cols, rows, frame)))
        {
            var row = new float[cols];
            for (int r = 0; r < rows; r++)
            {
                double y = minY + (rows - 1 - r) * cell;
                for (int c = 0; c < cols; c++) row[c] = Height(minX + c * cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water(minX, minY, maxX, maxY));
        var roads = inset ? Roads().Select(r => (r.Class, r.Points)).ToList() : new List<(RoadClass, IReadOnlyList<(double X, double Y)>)>();
        string rd = Path.Combine(dir, "roads");
        if (roads.Count > 0) { var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, roads); SumoWriter.WritePlain(net, rd); SumoWriter.TryNetconvert(rd, log); }
        Manifest.Write(dir, new ManifestHead(Name + (inset ? "-inset" : "-outer"), frame, minX, minY, maxX, maxY), "generator",
            w => { w.WriteString("name", Name); w.WriteString("part", part); w.WriteString("design", "docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6"); });
        File.WriteAllText(Path.Combine(dir, "insets.json"), System.FormattableString.Invariant(
            $"{{ \"outer\": {{ \"bounds\": [{-Half}, {-Half}, {Half}, {Half}], \"cellM\": {OuterCell}, \"waterLevel\": 0 }}, \"insets\": [ {{ \"name\": \"harbour\", \"bounds\": [{InsetMinX}, {InsetMinY}, {InsetMaxX}, {InsetMaxY}], \"cellM\": {InsetCell} }} ] }}\n"));
        return InputSetChecks.Check(dir);
    }
}
