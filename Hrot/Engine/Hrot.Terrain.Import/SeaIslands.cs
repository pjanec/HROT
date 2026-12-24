using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐⭐ <c>CE-5104</c> (📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §19.10, docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the LAND inside a sea
/// polygon. A water body is its polygon to every runtime reader (the ground under it is cut away, whatever its height), so an island the DEM holds above the level
/// must leave the polygon: <see cref="Find"/> takes its outline from the posts, <see cref="Cut"/> subtracts the outlines and cuts the sea into simple rings (the
/// world file has no holes).
/// </summary>
internal static class SeaIslands
{
    /// <summary>Adds the outlines of the runs of posts inside <paramref name="body"/> standing above its level (each post a square of one cell).</summary>
    public static void Find(PostGrid posts, WorldWater body, float noise, int minPosts,
                            Action<PostGrid, IReadOnlyList<(double X, double Y)>, int, int, int, int, Action<int, int>> fill, PathsD into)
    {
        var rects = new PathsD();
        double half = posts.CellSize / 2.0;
        int row = -1, from = 0, to = -2;
        void Close()
        {
            if (to < from) return;
            double x0 = posts.XOf(from) - half, x1 = posts.XOf(to) + half, y0 = posts.YOf(row) - half, y1 = posts.YOf(row) + half;
            rects.Add(new PathD { new PointD(x0, y0), new PointD(x1, y0), new PointD(x1, y1), new PointD(x0, y1) });
        }
        fill(posts, body.Ring, 0, posts.Cols - 1, 0, posts.Rows - 1, (r, c) =>
        {
            if (posts.Z[posts.Index(c, r)] <= body.Level + noise) return;
            if (r == row && c == to + 1) { to = c; return; }
            Close();
            row = r; from = to = c;
        });
        Close();
        if (rects.Count == 0) return;
        double least = minPosts * (double)posts.CellSize * posts.CellSize;
        foreach (var ring in Clipper.Union(rects, new PathsD(), FillRule.NonZero, 3))
            if (Clipper.Area(ring) >= least) into.Add(Clipper.SimplifyPath(ring, posts.CellSize * 0.75, true));
    }

    /// <summary>The bodies with every sea's polygon less the <paramref name="islands"/>, as simple counter-clockwise rings; the others unchanged.</summary>
    public static List<WorldWater> Cut(List<WorldWater> water, PathsD islands, ImportReport rep)
    {
        if (islands.Count == 0) return water;
        var land = Clipper.Union(islands, new PathsD(), FillRule.NonZero, 3);
        var result = new List<WorldWater>(water.Count);
        foreach (var body in water)
        {
            var ring = new PathD(body.Ring.Select(p => new PointD(p.X, p.Y)));
            if (body.Kind != WaterBed.Sea || Clipper.Intersect(new PathsD { ring }, land, FillRule.NonZero, 3) is not { Count: > 0 } touching)
            { result.Add(body); continue; }
            rep.SeaIslands += touching.Count;
            var sea = Clipper.Difference(new PathsD { ring }, land, FillRule.NonZero, 3);
            // a hole (an island wholly inside) is opened by a north–south cut through it: cut the sea into strips at every hole's middle
            var bounds = Clipper.GetBounds(sea);
            var cuts = new SortedSet<double> { bounds.left - 1, bounds.right + 1 };
            foreach (var path in sea)
                if (Clipper.Area(path) < 0) { var b = Clipper.GetBounds(path); cuts.Add(Math.Round((b.left + b.right) / 2, 3)); }
            double? previous = null;
            foreach (double x in cuts)
            {
                if (previous is double x0)
                {
                    var strip = new PathD { new PointD(x0, bounds.top - 1), new PointD(x, bounds.top - 1), new PointD(x, bounds.bottom + 1), new PointD(x0, bounds.bottom + 1) };
                    foreach (var part in Clipper.Intersect(sea, new PathsD { strip }, FillRule.NonZero, 3))
                        if (Clipper.Area(part) > 1.0)
                            result.Add(body with { Ring = part.Select(p => (Math.Round(p.x, 3), Math.Round(p.y, 3))).ToList() });
                }
                previous = x;
            }
        }
        return result;
    }
}
