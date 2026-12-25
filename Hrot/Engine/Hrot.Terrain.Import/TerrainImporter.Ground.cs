using System.Numerics;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐⭐ The importer's GROUND (📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §12). <see cref="GroundStages"/> is THE stage sequence — corridors → pads →
/// entrance steps → bridge plan → water bed — run over every FINE grid: the dense set's one (<c>DenseGround</c>) or each inset's of a sparse set
/// (<c>SparseGroundOf</c>, <c>CE-5095</c>), which then derives the coarse OUTER store from the carved insets.
/// </summary>
public sealed partial class TerrainImporter
{
    private sealed record GroundJob(InputSetReader Set, string Name, string Folder, double SwX, double SwY, double Width, double Height, string? Net, double Ax, double Ay,
                                    IReadOnlyList<BuiltBuilding> Built, List<WorldWater> Water, ImportReport Rep, Action<string> Stage,
                                    IProgress<ImportProgress>? Progress, CancellationToken Cancel)
    {
        /// <summary>⭐ CE-5104 — the land found inside the sea bodies, from every grid carved.</summary>
        public PathsD Islands { get; } = new();
    }

    /// <summary>What the ground hands the rest of the import. <paramref name="Stored"/> is the terrain's ground as STORED (terrain-local x, y).</summary>
    private sealed record GroundResult(List<EntranceSteps.Ramp> Entrances, List<Bridges.Deck> Decks, List<WorldWater> Water, Func<float, float, float> Stored,
                                       string? HeightsFile, SparseGround? Sparse);

    /// <summary>One fine grid with the buildings that stand on it and the decks it may hold.</summary>
    private sealed class FineGrid(PostGrid posts, IReadOnlyList<BuiltBuilding> built, Func<Bridges.Deck, bool> holds)
    {
        public PostGrid Posts { get; } = posts;
        public IReadOnlyList<BuiltBuilding> Built { get; } = built;
        public Func<Bridges.Deck, bool> Holds { get; } = holds;
        public bool[]? RoadLock { get; set; }
    }

    /// <summary>
    /// Runs the stages over <paramref name="grids"/>. ⭐ Each water body has ONE still level: with one grid the carver takes it there; with several,
    /// <paramref name="elsewhere"/> answers off them and the levels are taken before any grid is carved.
    /// </summary>
    private static (List<EntranceSteps.Ramp> Entrances, List<Bridges.Deck> Decks, List<WorldWater> Water) GroundStages(
        GroundJob job, IReadOnlyList<FineGrid> grids, Func<float, float, float>? elsewhere)
    {
        var rep = job.Rep;
        var entrances = new List<EntranceSteps.Ramp>();
        var decks = new List<Bridges.Deck>();
        foreach (var g in grids)
        {
            var part = new ImportReport();
            // ⭐⭐ CE-4403 (P-1; 📄 DESIGN_Ground_Patches_And_Road_Blockage.md §4 G-2…G-4, R-4228) — every house stands on a PAD: the ground under it cut
            //   down to its own base (the lowest ground under it — no house moves), a skirt blending it into the slope; then the store is written
            // ⭐⭐ CE-4403 part 2 (G-21…G-24, D-3) — the roads level the ground under them FIRST; their posts are LOCKED for the pads
            g.RoadLock = job.Net is string levelNet ? Corridors.Apply(g.Posts, levelNet, job.Ax, job.Ay, g.Built, part) : null;
            job.Stage("corridors"); job.Progress?.Report(new ImportProgress("levelling", 0.4));
            Pads.Apply(g.Posts, g.Built, part, g.RoadLock);
            // ⭐ CE-5056 ④ — entrance steps on the FINAL ground (after the pads): a raised ground-floor door gets a ramp down to it
            var finalGround = g.Posts.Sampler();
            entrances.AddRange(EntranceSteps.For(g.Built, (x, y) => finalGround.Sample((float)x, (float)y), part));
            // ⭐⭐ CE-5057 / CE-11063 (DESIGN_Terrain_OSM_Bridges §2) — BRIDGES: every bridged edge chain becomes one deck from bank to bank on the LEVELLED ground (the bank
            //   roads' height at its ends, straight between); its parts go to the world, and the net's bridged lanes onto it
            if (job.Net is string bridgeNet)
                decks.AddRange(Bridges.Plan(Corridors.Read(bridgeNet, job.Ax, job.Ay).Edges, p => finalGround.Sample(p.X, p.Y)).Where(g.Holds));
            job.Stage("pads"); job.Progress?.Report(new ImportProgress("levelling", 0.6));
            rep.Absorb(part);
        }

        // ⭐⭐ CE-13092 (NV-6, DESIGN_Water_And_Boats §3a) — the water BED carved into the final ground: each body's still level taken once (before the carve),
        //   every post inside lowered to level − depth(distance to the shore); a road post (a ford) kept. After this the bed IS the ground.
        var bodies = job.Water;
        // ⭐⭐ CE-5105 (§3c B-5) — a brook never crosses a road: the on-ground road corridors are cut out of every stream body (the culvert OSM rarely tags)
        if (job.Net is string culvertNet) bodies = BrookCulverts.Cut(bodies, Corridors.Outlines(culvertNet, job.Ax, job.Ay), rep);
        if (elsewhere != null) bodies = WaterBedCarver.Levelled(bodies, Over(grids.Select(g => g.Posts).ToList(), elsewhere), rep);
        var water = bodies;
        foreach (var g in grids)
        {
            var part = new ImportReport();
            water = WaterBedCarver.Carve(g.Posts, bodies, g.RoadLock, part, job.Islands);
            rep.Absorb(part);
        }
        job.Stage("water"); job.Progress?.Report(new ImportProgress("levelling", 0.7));
        return (entrances, decks, water);
    }

    /// <summary>The ground of the first of <paramref name="grids"/> that covers a point (as the grids stand now), else <paramref name="elsewhere"/>.</summary>
    private static Func<float, float, float> Over(IReadOnlyList<PostGrid> grids, Func<float, float, float> elsewhere)
    {
        var samplers = grids.Select(g => g.Sampler()).ToArray();
        return (x, y) =>
        {
            foreach (var s in samplers)
                if (x >= s.Origin.X && y >= s.Origin.Y && x <= s.Max.X && y <= s.Max.Y) return s.Sample(x, y);
            return elsewhere(x, y);
        };
    }

    private static GroundResult DenseGround(GroundJob job, PostGrid posts)
    {
        var (entrances, decks, water) = GroundStages(job, new[] { new FineGrid(posts, job.Built, _ => true) }, elsewhere: null);
        water = SeaIslands.Cut(water, job.Islands, job.Rep);   // ⭐ CE-5104 — an island is not water
        string heightsFile = job.Name + TerrainHeightGrid.StoreSuffix;
        HeightStage.Write(posts, Path.Combine(job.Folder, heightsFile), job.Rep);
        var stored = posts.Sampler();
        return new GroundResult(entrances, decks, water, stored.Sample, heightsFile, null);
    }

    // ── the sparse terrain (CE-5095, B4 ③ ④) ─────────────────────────────────────────────────

    /// <summary>A building's pad reaches this far past its footprint at most (m): the skirt of the deepest cut (V-16), at least the smallest skirt.</summary>
    private static readonly double PadReach = Math.Max(GroundPatches.MinSkirt, GroundPatches.SkirtPerMetreOfCut * GroundPatches.DefaultMaxCut);

    /// <summary>Does the inset hold the building: its footprint grown by the pad's skirt inside the inset's bounds (input frame)?</summary>
    private static bool Holds(LayoutInset i, IReadOnlyList<(double X, double Y)> footprint)
        => footprint.All(p => p.X - PadReach >= i.MinX && p.X + PadReach <= i.MaxX && p.Y - PadReach >= i.MinY && p.Y + PadReach <= i.MaxY);

    /// <summary>A house's share of a built-up area reaches this far round it (m): houses up to twice this apart are one area.</summary>
    private const double BuiltUpReachM = 25;

    /// <summary>⭐ <c>CE-5096</c> (G9) — the buildings no inset holds as built-up AREAS (terrain-local): their footprints grown by <see cref="BuiltUpReachM"/> and
    /// united; a hole in an area (a yard ringed by houses) is filled.</summary>
    private static List<List<(double X, double Y)>> BuiltUpOf(IEnumerable<Building> buildings, double swX, double swY)
    {
        var paths = new PathsD();
        foreach (var b in buildings)
        {
            var ring = new PathD(b.Footprint.Select(p => new PointD(p.X - swX, p.Y - swY)));
            paths.AddRange(Clipper.InflatePaths(new PathsD { ring }, BuiltUpReachM, JoinType.Miter, EndType.Polygon, 2.0, 3));
        }
        var areas = new List<List<(double X, double Y)>>();
        foreach (var path in Clipper.Union(paths, new PathsD(), FillRule.NonZero, 3))
            if (Clipper.Area(path) > 0) areas.Add(path.Select(p => (Math.Round(p.x, 3), Math.Round(p.y, 3))).ToList());
        return areas;
    }

    /// <summary>An inset's rectangle in the terrain's local frame.</summary>
    private readonly record struct Rect(double MinX, double MinY, double MaxX, double MaxY)
    {
        public bool Has(double x, double y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        public double Distance(double x, double y)
        {
            double dx = Math.Max(0, Math.Max(MinX - x, x - MaxX)), dy = Math.Max(0, Math.Max(MinY - y, y - MaxY));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    private static GroundResult SparseGroundOf(GroundJob job, SetLayout layout)
    {
        var rep = job.Rep;
        rep.Insets = layout.Insets.Count;
        var rects = layout.Insets.Select(i => new Rect(i.MinX - job.SwX, i.MinY - job.SwY, i.MaxX - job.SwX, i.MaxY - job.SwY)).ToArray();

        // ③ each inset's fine posts over its bounds ⊕ the ring, carved on its own grid; the buildings it holds stand on it
        var grids = new FineGrid[layout.Insets.Count];
        for (int k = 0; k < grids.Length; k++)
        {
            var inset = layout.Insets[k];
            var rect = rects[k];
            double ring = Math.Ceiling(layout.RingM / inset.CellM - 1e-9) * inset.CellM;   // whole posts, so the inset's own posts stay on its lattice
            var posts = HeightStage.Resample(job.Set, inset.Heights, inset.MinX - ring, inset.MinY - ring, inset.MaxX + ring, inset.MaxY + ring, inset.CellM,
                                             job.SwX, job.SwY, rep, job.Cancel, job.Progress);
            grids[k] = new FineGrid(posts, job.Built.Where(b => b.Ring.All(p => rect.Has(p.X, p.Y))).ToList(),
                                    d => d.Line.All(p => rect.Has(p.X, p.Y)));
        }
        var outer = HeightStage.Resample(job.Set, layout.Outer.Heights, layout.Outer.MinX, layout.Outer.MinY, layout.Outer.MaxX, layout.Outer.MaxY, layout.Outer.CellM,
                                         job.SwX, job.SwY, rep, job.Cancel, job.Progress);
        var outerSource = outer.Sampler();
        job.Stage("heights");

        var (entrances, decks, water) = GroundStages(job, grids, outerSource.Sample);

        // the inset stores: the carved grid cropped to the inset's bounds (the ring is the outer's)
        var stores = new List<(string Name, string File)>(grids.Length);
        for (int k = 0; k < grids.Length; k++)
        {
            string file = $"{job.Name}.{layout.Insets[k].Name}{TerrainHeightGrid.StoreSuffix}";
            HeightStage.Write(Cropped(grids[k].Posts, rects[k]), Path.Combine(job.Folder, file), rep);
            stores.Add((layout.Insets[k].Name, file));
        }

        // ④ the outer: its roads level their posts (§15: the SAME corridor rule on the coarse cell — else a road on 20 m posts is a staircase), then the carved fine
        //   ground under each inset, blended into the outer across the ring; then the water, keeping those posts and the roads
        if (job.Net is string levelNet)
        {
            var roads = new ImportReport();
            Corridors.Apply(outer, levelNet, job.Ax, job.Ay, Array.Empty<BuiltBuilding>(), roads);
            rep.Absorb(roads);
        }
        var locked = new bool[outer.Z.LongLength];
        for (int k = 0; k < grids.Length; k++) Derive(outer, grids[k].Posts.Sampler(), rects[k], layout.RingM, locked);
        if (job.Net is string roadNet) Lock(outer, Corridors.Outlines(roadNet, job.Ax, job.Ay), locked);
        var part = new ImportReport();
        WaterBedCarver.Carve(outer, water, locked, part, job.Islands);
        rep.Absorb(part);
        water = SeaIslands.Cut(water, job.Islands, rep);   // ⭐ CE-5104 — an island is not water
        string outerFile = $"{job.Name}.outer{TerrainHeightGrid.StoreSuffix}";
        HeightStage.Write(outer, Path.Combine(job.Folder, outerFile), rep);   // last: the report's height posts are the outer's
        // ⑤ the steepest source slope per outer cell: the carved fine grids under the insets and their rings, the outer's source (at its own resolution) elsewhere
        string? steepFile = null;
        if (SteepStage.Measure(job.Set, layout.Outer.Heights, grids.Select(g => g.Posts).ToList(), outer, job.SwX, job.SwY, job.Cancel) is { } steep)
        {
            steepFile = $"{job.Name}.outer{TerrainSteepGrid.StoreSuffix}";
            using var store = File.Create(Path.Combine(job.Folder, steepFile));
            steep.WriteStore(store);
        }
        job.Stage("outer");

        // ⭐ CE-5098 (B7 ①) — the set's sea level is the outer sea's: the lowest of its sea bodies' (none ⇒ the outer has no sea)
        float seaLevel = float.NaN;
        foreach (var w in water)
            if (w.Kind == Fdp.Toolkit.Terrain.WaterBed.Sea && float.IsFinite(w.Level)) seaLevel = float.IsNaN(seaLevel) ? w.Level : MathF.Min(seaLevel, w.Level);
        var sparse = new SparseGround(layout.RingM, outerFile, stores, steepFile, seaLevel);
        var stored = Composed(job, sparse);
        // ⭐ D8 (R-5077) — a deck no inset holds is BUILT too: planned on the composed ground (a deck the insets' plans already laid covers this one's middle)
        if (job.Net is string net)
        {
            var onOuter = Bridges.Plan(Corridors.Read(net, job.Ax, job.Ay).Edges, p => stored(p.X, p.Y))
                                 .Where(d => !decks.Any(k => k.Covers(Bridges.PointAt(d.Line, d.Length / 2f), out _))).ToList();
            decks.AddRange(onOuter);
            rep.BridgesOutsideInsets = onOuter.Count;
        }
        return new GroundResult(entrances, decks, water, stored, null, sparse);
    }

    /// <summary>The posts of <paramref name="posts"/> over <paramref name="rect"/>.</summary>
    private static PostGrid Cropped(PostGrid posts, Rect rect)
    {
        int c0 = (int)Math.Round(posts.ColumnOf(rect.MinX)), r0 = (int)Math.Round(posts.RowOf(rect.MinY));
        int cols = (int)Math.Round((rect.MaxX - rect.MinX) / posts.Cell) + 1, rows = (int)Math.Round((rect.MaxY - rect.MinY) / posts.Cell) + 1;
        var z = new float[(long)cols * rows];
        for (int r = 0; r < rows; r++) Array.Copy(posts.Z, posts.Index(c0, r0 + r), z, (long)r * cols, cols);
        return new PostGrid(z, cols, rows, posts.XOf(c0), posts.YOf(r0), posts.Cell);
    }

    /// <summary>§12 — each outer post under the inset takes the carved fine ground; in the ring it goes from that to the outer's source with the distance.</summary>
    private static void Derive(PostGrid outer, TerrainHeightGrid fine, Rect rect, double ringM, bool[] locked)
    {
        var (c0, r0, c1, r1) = outer.Covering(rect.MinX - ringM, rect.MinY - ringM, rect.MaxX + ringM, rect.MaxY + ringM);
        for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
            {
                double x = outer.XOf(c), y = outer.YOf(r), d = rect.Distance(x, y);
                if (d > ringM) continue;
                long i = outer.Index(c, r);
                float carved = fine.Sample((float)x, (float)y);
                outer.Z[i] = d <= 0 ? carved : carved + (outer.Z[i] - carved) * (float)(d / ringM);
                locked[i] = true;
            }
    }

    /// <summary>The posts inside the outlines (outer rings counter-clockwise, holes clockwise) — a road post on the outer stays (a ford).</summary>
    private static void Lock(PostGrid posts, PathsD outlines, bool[] locked)
    {
        if (outlines.Count == 0) return;
        var winding = new int[posts.Z.LongLength];
        foreach (var path in outlines)
        {
            var b = Clipper.GetBounds(path);
            var (c0, r0, c1, r1) = posts.Covering(b.left, b.top, b.right, b.bottom);
            int sign = Clipper.Area(path) >= 0 ? 1 : -1;
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                    if (Clipper.PointInPolygon(new PointD(posts.XOf(c), posts.YOf(r)), path, 3) != PointInPolygonResult.IsOutside)
                        winding[posts.Index(c, r)] += sign;
        }
        for (long i = 0; i < winding.LongLength; i++) if (winding[i] > 0) locked[i] = true;
    }

    /// <summary>
    /// ⭐ The stored sparse ground as the RUNTIME composes it (insets, seam, outer): the stores just written, named by a ground-only world file and read back through
    /// <see cref="TerrainWorldParser"/>. The import's later world replaces that file.
    /// </summary>
    private static Func<float, float, float> Composed(GroundJob job, SparseGround sparse)
    {
        string path = Path.Combine(job.Folder, job.Name + ".world.geojson");
        TerrainFolderWriter.WriteWorld(path, "ground only", job.Width, job.Height, null, Array.Empty<WorldWater>(), Array.Empty<Wood>(), Array.Empty<BuiltBuilding>(),
                                       Array.Empty<WorldWall>(), Array.Empty<(double, double)>(), sparse: sparse);
        var world = TerrainWorldParser.Parse(File.ReadAllText(path), job.Name, TerrainAssets.ForFolder(job.Folder));
        return world.GroundHeightAt;
    }
}
