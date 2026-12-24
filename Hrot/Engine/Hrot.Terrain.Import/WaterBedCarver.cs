using System.Numerics;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>A water body as the importer writes it: its ring (terrain-local), its kind, the still level it took and an authored depth / slope (NaN ⇒ the kind's default).</summary>
internal sealed record WorldWater(IReadOnlyList<(double X, double Y)> Ring, string? Kind, float Level, float Depth, float Slope)
{
    /// <summary>⭐ CE-5105 (§3c B-4) — an authored bank cut slope (rise per metre from the waterline); NaN ⇒ the kind's (<see cref="WaterBed.BankOf"/>).</summary>
    public float Bank { get; init; } = float.NaN;

    /// <summary>⭐ CE-5069 — the bodies that were ONE water (an overlap that could not be unioned): they share the level of the group's largest. −1 = none.</summary>
    public int Group { get; init; } = -1;
}

/// <summary>
/// ⭐⭐ <c>CE-13092</c> (NV-6, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the BED is carved into the ground heights at import (user,
/// <c>2026-12-20</c>: <i>"go ahead with both leans"</i>). Per water body, on the final dry ground:
/// <list type="number">
/// <item>⭐ <c>CE-5069</c> — bodies whose polygons OVERLAP are first MERGED into one (the larger's kind and authored values): OSM often draws one water twice
/// (a reservoir's area AND its riverbank's), which gave two flat sheets 22 cm apart and two answers to "where is the surface" (unreal-ig, Štěchovice);</item>
/// <item>the still level is taken ONCE (an authored level — the sea's —, the sea at 0 m, else the lowest bank − <see cref="TerrainWater.BelowBank"/>, the CE-11074 rule);</item>
/// <item>⭐ <c>CE-5069</c> — the WET posts are told from the BANK: OSM's area is often wider than the wet water (the bank up to a road), and the DEM's water
/// surface stands above the level (📐 Štěchovice: the interior 0.2…1.1 m above it, the banks to 4.7 m and more). A post is wet when it stands at most
/// <see cref="WetThreshold"/> above the level (from the body's own interior); a higher post is BANK and is never carved to the bed — ⛔ carving it made
/// a 4–5 m wall along the polygon's edge;</item>
/// <item>every wet post is lowered to <c>level − WaterBed.DepthAt(distance to the BANK or the LAND)</c> — ⭐ CE-13127: across an edge shared with another water body the water goes on (no bar at a river's mouth), and a bank post near the water is cut
/// (never raised) to the body's BANK slope up from the waterline (⭐ CE-5105: 1 : 1, a stream's 1 : 3, or an authored one), so no step is left at the waterline either.</item>
/// </list>
/// ⭐ After this the bed IS the ground, so every reader sees one bed. A road post (a ford — <paramref name="roadLock"/>) is kept. Distances are two-pass
/// chamfers over the polygon's box (no per-post ring search).
/// </summary>
internal static class WaterBedCarver
{
    /// <summary>Posts this far (m) from the polygon's edge are its INTERIOR: the sample that tells how high the wet ground stands above the level.</summary>
    public const float InteriorMetres = 25f;

    /// <summary>⭐ <c>CE-5104</c> — in a SEA, only a post the DEM shows at the surface (within this below the level) gets the bed profile; a deeper one is real
    /// bathymetry and is kept (m).</summary>
    public const float SeaSurfaceBandM = 0.5f;

    /// <summary>A sea post this far (m) over the level still counts as the surface, not as land (float noise).</summary>
    private const float SeaNoiseM = 0.001f;

    /// <summary>An island smaller than this many posts of its grid stays part of the sea polygon (its height is kept all the same).</summary>
    private const int MinIslandPosts = 4;

    /// <param name="islands">⭐ CE-5104 — receives the outlines of the LAND found inside sea bodies (<see cref="SeaIslands.Cut"/> takes it out of their polygons).</param>
    public static List<WorldWater> Carve(PostGrid posts, IReadOnlyList<WorldWater> water, bool[]? roadLock, ImportReport rep, PathsD? islands = null)
    {
        var ground = posts.Sampler();   // the final dry ground, before the carve (a copy)
        var levels = Levelled(water, ground.Sample, rep);   // ALL levels first: a carve never moves another body's bank
        // ⭐ CE-13127 (§9g) — every post inside ANY water: where two bodies share an edge (a river's mouth on the sea, a channel into a lake) the water goes ON
        //   — the distance to the shore and the 1 : 1 limit at the edge are measured to the LAND, never to the neighbour's water (📐 coast: a 0.7 m bar
        //   between a 2.5 m channel and a 3 m river, 1.3 m at the river's mouth — no boat path left the sea)
        var anyWater = new bool[(long)posts.Cols * posts.Rows];
        foreach (var body in levels)
            if (body.Ring.Count >= 3 && float.IsFinite(body.Level))
            {
                // ⭐ CE-5104 — an island inside a sea is LAND, for its neighbours' distances too
                float top = body.Kind == WaterBed.Sea ? body.Level + SeaNoiseM : float.PositiveInfinity;
                Fill(posts, body.Ring, 0, posts.Cols - 1, 0, posts.Rows - 1, (r, c) => { long i = posts.Index(c, r); if (posts.Z[i] <= top) anyWater[i] = true; });
            }
        for (int b = 0; b < levels.Count; b++)
        {
            var body = levels[b];
            if (body.Ring.Count < 3 || !float.IsFinite(body.Level)) continue;
            rep.WaterPostsCarved += CarveOne(posts, body, roadLock, anyWater, b, levels.Count);
            if (islands != null && body.Kind == WaterBed.Sea) SeaIslands.Find(posts, body, SeaNoiseM, MinIslandPosts, Fill, islands);
        }
        rep.WaterBodies = levels.Count;
        return levels;
    }

    /// <summary>
    /// ⭐ One body per water (<see cref="Merge"/>), each with its still level taken from <paramref name="ground"/>. A body that already has its level keeps it, so
    /// <see cref="Carve"/> over another grid gives the same water (<c>CE-5095</c>: a sparse import takes the levels once, for all its grids).
    /// </summary>
    internal static List<WorldWater> Levelled(IReadOnlyList<WorldWater> water, Func<float, float, float> ground, ImportReport rep)
    {
        var merged = Merge(water, rep);
        var levels = new List<WorldWater>(merged.Count);
        foreach (var body in merged) levels.Add(body with { Level = LevelOf(body, ground) });
        // ⭐ CE-5069 — one water, one level: the members of a group take the level of its largest (the first member Merge emits)
        for (int i = 0; i < levels.Count; i++)
            if (levels[i].Group >= 0 && !float.IsFinite(merged[i].Level))
                levels[i] = levels[i] with { Level = levels.First(l => l.Group == levels[i].Group).Level };
        return levels;
    }

    /// <summary>
    /// ⭐ <c>CE-5069</c> — one body per water: bodies whose polygons overlap (more than a square metre) are unioned, the LARGEST member giving the kind and the
    /// authored level / depth / slope. A union that is not one simple ring (a loop round an island, two parts) keeps its members apart, counted in the report.
    /// </summary>
    internal static List<WorldWater> Merge(IReadOnlyList<WorldWater> water, ImportReport rep)
    {
        int n = water.Count;
        var paths = water.Select(w => new PathD(w.Ring.Select(p => new PointD(p.X, p.Y)))).ToList();
        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                var bi = Clipper.GetBounds(paths[i]); var bj = Clipper.GetBounds(paths[j]);
                if (bi.right < bj.left || bj.right < bi.left || bi.bottom < bj.top || bj.bottom < bi.top) continue;
                var both = Clipper.Intersect(new PathsD { paths[i] }, new PathsD { paths[j] }, FillRule.NonZero, 2);
                if (both.Sum(p => Math.Abs(Clipper.Area(p))) > 1.0) parent[Find(i)] = Find(j);
            }
        var result = new List<WorldWater>();
        foreach (var group in Enumerable.Range(0, n).GroupBy(Find).OrderBy(g => g.Min()))
        {
            var members = group.ToList();
            if (members.Count == 1) { result.Add(water[members[0]]); continue; }
            var union = Clipper.Union(new PathsD(members.Select(i => paths[i])), new PathsD(), FillRule.NonZero, 2);
            if (union.Count != 1)
            {
                // ⭐ CE-5069 — not one simple ring (a loop round an island, a gap): the LARGEST keeps its shape, the others lose the overlap (a difference), and all
                //   of them share one level (Group) — one water still, never two sheets one over the other
                rep.WaterOverlapsSplit++;
                int big = members.OrderByDescending(i => Math.Abs(Clipper.Area(paths[i]))).First();
                int gid = result.Count;
                result.Add(water[big] with { Group = gid });
                foreach (int i in members.Where(i => i != big))
                    foreach (var part in Clipper.Difference(new PathsD { paths[i] }, new PathsD { paths[big] }, FillRule.NonZero, 2))
                    {
                        if (Clipper.Area(part) <= 1.0) continue;   // a sliver, or a hole the difference left (an island inside it)
                        result.Add(water[i] with { Ring = part.Select(p => (Math.Round(p.x, 3), Math.Round(p.y, 3))).ToList(), Group = gid });
                    }
                continue;
            }
            var largest = members.OrderByDescending(i => Math.Abs(Clipper.Area(paths[i]))).First();
            var ring = union[0];
            if (Clipper.Area(ring) < 0) ring.Reverse();   // counter-clockwise, the input set's rule
            result.Add(water[largest] with { Ring = ring.Select(p => (Math.Round(p.x, 3), Math.Round(p.y, 3))).ToList() });
            rep.WaterBodiesMerged += members.Count - 1;
        }
        return result;
    }

    /// <summary>The still level: an authored one, else the sea at 0 m, else the lowest bank (the ring's vertices on the ground) − 0.15 m.</summary>
    internal static float LevelOf(WorldWater body, Func<float, float, float> ground)
    {
        if (float.IsFinite(body.Level)) return body.Level;
        if (body.Kind == WaterBed.Sea) return 0f;
        if (body.Ring.Count < 3) return float.NaN;
        float level = float.MaxValue;
        foreach (var (x, y) in body.Ring) level = MathF.Min(level, ground((float)x, (float)y));
        return level - TerrainWater.BelowBank;
    }

    /// <summary>
    /// ⭐ <c>CE-5069</c> — how far above the level a post may stand and still be WET (m): the 90th percentile of the INTERIOR's height above the level + 0.3 m,
    /// or, for a body with no interior (narrower than 50 m), its median + 0.5 m; at least 0.5 m, at most 2 m. 📐 Štěchovice: the reservoir 0.9 m, the lower
    /// lake 1.4 m, the river reaches 0.5…0.9 m — every bank above it.
    /// </summary>
    internal static float WetThreshold(List<float> interior, List<float> all)
    {
        float t;
        if (interior.Count >= 20) { interior.Sort(); t = interior[(int)(0.9 * (interior.Count - 1))] + 0.3f; }
        else if (all.Count > 0) { all.Sort(); t = all[all.Count / 2] + 0.5f; }
        else t = 0.5f;
        return Math.Clamp(t, 0.5f, 2f);
    }

    private static int CarveOne(PostGrid posts, WorldWater body, bool[]? roadLock, bool[] anyWater, int index, int count)
    {
        var ring = body.Ring;
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var (x, y) in ring) { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
        // the box one post wider, so the shore (the first post outside) is inside it
        var (c0, r0, c1, r1) = posts.Covering(minX, minY, maxX, maxY, margin: 1);
        var z = posts.Z;
        float cell = posts.CellSize;   // the chamfers count posts; the distances are metres
        if (c0 > c1 || r0 > r1) return 0;
        int w = c1 - c0 + 1, h = r1 - r0 + 1;
        long cells = (long)w * h;
        long Post(long i) => posts.Index((int)(c0 + i % w), (int)(r0 + i / w));

        // ① inside the polygon, by scanline (even-odd)
        var inside = new bool[cells];
        Fill(posts, ring, c0, c1, r0, r1, (r, c) => inside[(long)(r - r0) * w + (c - c0)] = true);
        // ⭐ CE-13127 — a post of ANOTHER body: the water goes on there (counted as wet for the distances below)
        bool Other(long i) => !inside[i] && anyWater[Post(i)];

        // ② the distance to the LAND (outside every water — CE-13127) ⇒ its interior ⇒ the wet threshold ⇒ which posts are WET (the rest inside are bank)
        var (edge, edgeHeight) = Chamfer(w, h, cell, i => inside[i] || Other(i), i => z[Post(i)]);
        var interior = new List<float>(); var all = new List<float>();
        for (long i = 0; i < cells; i++)
        {
            if (!inside[i]) continue;
            float above = z[Post(i)] - body.Level;
            all.Add(above);
            if (edge[i] >= InteriorMetres) interior.Add(above);
        }
        // ⭐ CE-5104 — the sea's level is authored: a post above it is an ISLAND (never carved), every other post inside is sea
        bool sea = body.Kind == WaterBed.Sea;
        float wetAbove = sea ? SeaNoiseM : WetThreshold(interior, all);
        var wet = new bool[cells];
        for (long i = 0; i < cells; i++) wet[i] = inside[i] && z[Post(i)] - body.Level <= wetAbove;

        // ③ the bed: each wet post at level − depth(distance to the bank or the edge); ④ the bank near the water cut to a 1 : 1 slope up from the waterline
        var (shore, _) = Chamfer(w, h, cell, i => wet[i] || Other(i), null);
        var (fromWater, _) = Chamfer(w, h, cell, i => !(wet[i] || Other(i)), null);   // a bank post's distance to the nearest WET post (⛔ not to the polygon's edge: that would cut a new wall there)
        // ⭐ CE-5105 (§3c) — the body's bank: the steepest the ground is cut up from the waterline, and may fall from the polygon's EDGE into the water
        float bank = float.IsFinite(body.Bank) && body.Bank > 0f ? body.Bank : WaterBed.BankOf(body.Kind);
        int carved = 0;
        for (long i = 0; i < cells; i++)
        {
            if (i % w == 0) Fdp.Core.LoadProgress.ReportDetail("import water bed", (long)index * 1000 + i * 1000 / cells, (long)count * 1000);   // ⭐ CE-5066
            if (!inside[i]) continue;
            long post = Post(i);
            if (roadLock != null && roadLock[post]) continue;   // a ford: the road is kept
            // ⭐ CE-5104 — in a sea only the posts the DEM shows AT the surface take the profile: an island is land, a deeper post is real bathymetry
            if (sea && (!wet[i] || z[post] < body.Level - SeaSurfaceBandM)) continue;
            float target = wet[i]
                ? body.Level - WaterBed.DepthAt(body.Kind, body.Depth, body.Slope, shore[i])
                : body.Level + bank * fromWater[i];
            // ⭐ CE-5069 — never steeper than the bank (1 : 1) down from the ground just outside the polygon (the outside is never carved): no step at the polygon's edge
            //   (📐 Štěchovice's hill lakes: their level sits at the lowest rim, the rest of the rim up to 2 m higher — a 1–2 m step where the wet posts met it)
            if (!sea) target = MathF.Max(target, edgeHeight![i] - bank * edge[i]);
            if (target < z[post]) { z[post] = target; carved++; }
        }
        return carved;
    }

    /// <summary>
    /// A two-pass chamfer (1, √2 posts of <paramref name="cell"/> metres): each cell where <paramref name="member"/> holds gets its distance (m) to the nearest cell where it does not (others 0) — and,
    /// when <paramref name="value"/> is given, that nearest cell's value carried along (null otherwise).
    /// </summary>
    /// <summary>The posts (row, col) inside <paramref name="ring"/> (terrain-local) within the box of posts, by scanline: per row the ring's crossings, filled between pairs (even-odd).</summary>
    internal static void Fill(PostGrid posts, IReadOnlyList<(double X, double Y)> ring, int c0, int c1, int r0, int r1, Action<int, int> post)
    {
        double minY = double.MaxValue, maxY = double.MinValue;
        foreach (var (_, y) in ring) { minY = Math.Min(minY, y); maxY = Math.Max(maxY, y); }
        r0 = Math.Max(r0, (int)Math.Floor(posts.RowOf(minY))); r1 = Math.Min(r1, (int)Math.Ceiling(posts.RowOf(maxY)));
        var xs = new List<double>(16);
        for (int r = r0; r <= r1; r++)
        {
            xs.Clear();
            double py = posts.YOf(r);
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                var (xi, yi) = ring[i]; var (xj, yj) = ring[j];
                if ((yi > py) != (yj > py)) xs.Add(xi + (py - yi) * (xj - xi) / (yj - yi));
            }
            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                int a = Math.Max(c0, (int)Math.Ceiling(posts.ColumnOf(xs[k]))), z = Math.Min(c1, (int)Math.Floor(posts.ColumnOf(xs[k + 1])));
                for (int c = a; c <= z; c++) post(r, c);
            }
        }
    }

    private static (float[] Distance, float[]? Source) Chamfer(int w, int h, float cell, Func<long, bool> member, Func<long, float>? value)
    {
        float D1 = cell, D2 = 1.41421356f * cell;
        var d = new float[(long)w * h];
        float[]? src = value == null ? null : new float[d.Length];
        for (long i = 0; i < d.Length; i++)
        {
            bool m = member(i);
            d[i] = m ? float.PositiveInfinity : 0f;
            if (src != null) src[i] = m ? float.NaN : value!(i);
        }
        void Take(long i, long from, float step, ref float v)
        {
            float c = d[from] + step;
            if (c < v) { v = c; if (src != null) src[i] = src[from]; }
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                long i = (long)y * w + x;
                if (d[i] == 0f) continue;
                float v = d[i];
                if (x > 0) Take(i, i - 1, D1, ref v);
                if (y > 0)
                {
                    Take(i, i - w, D1, ref v);
                    if (x > 0) Take(i, i - w - 1, D2, ref v);
                    if (x + 1 < w) Take(i, i - w + 1, D2, ref v);
                }
                d[i] = v;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                long i = (long)y * w + x;
                if (d[i] == 0f) continue;
                float v = d[i];
                if (x + 1 < w) Take(i, i + 1, D1, ref v);
                if (y + 1 < h)
                {
                    Take(i, i + w, D1, ref v);
                    if (x + 1 < w) Take(i, i + w + 1, D2, ref v);
                    if (x > 0) Take(i, i + w - 1, D2, ref v);
                }
                d[i] = v;
            }
        return (d, src);
    }
}
