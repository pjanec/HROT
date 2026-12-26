using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;
using Hrot.Tools.TerrainSynth;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐⭐ <c>CE-5091</c> / <c>CE-5094</c> (sparse terrain B0 ② + the B3 ② gate, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6, §17) — <c>sparse-land-mini</c> as a
/// SPARSE terrain, written straight from its generator's ground (<see cref="SparseLandMiniSynth.Height"/>) until the importer knows insets (B4): the village
/// (1 × 1 km) and the farm (0.5 × 0.5 km) as 1 m stores, the 8 km outer as a 20 m store with the ring baked in (§12: lerp of the fine source and the outer source
/// over <see cref="RingM"/> — here both are the one analytic ground, so the ring is exact), and a world file naming them (<c>hrot.insets</c> + <c>hrot.outer</c>).
/// </summary>
public sealed class SparseTerrainFixtureTests
{
    private readonly ITestOutputHelper _out;
    public SparseTerrainFixtureTests(ITestOutputHelper output) => _out = output;

    /// <summary>The import ring (m) — the band outside each inset baked into the outer store (§12).</summary>
    public const float RingM = 100f;

    private static void WriteStore(string path, float x0, float y0, float cell, int cols, int rows)
    {
        var h = new float[cols * rows];
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) h[r * cols + c] = SparseLandMiniSynth.Height(x0 + c * cell, y0 + r * cell);
        using var f = File.Create(path);
        new TerrainHeightGrid(new Vector2(x0, y0), cell, cols, rows, h).WriteStore(f);
    }

    /// <summary>Writes the fixture terrain into <paramref name="dir"/>; returns the world file's path.</summary>
    public static string Write(string dir)
    {
        Directory.CreateDirectory(dir);
        string n = SparseLandMiniSynth.Name;
        float half = (float)SparseLandMiniSynth.Half, oc = (float)SparseLandMiniSynth.OuterCell;
        int outerPosts = (int)(2 * half / oc) + 1;
        WriteStore(Path.Combine(dir, $"{n}.outer.heights"), -half, -half, oc, outerPosts, outerPosts);
        WriteStore(Path.Combine(dir, $"{n}.village.heights"), (float)SparseLandMiniSynth.InsetMinX, (float)SparseLandMiniSynth.InsetMinY, 1f,
                   (int)(SparseLandMiniSynth.InsetMaxX - SparseLandMiniSynth.InsetMinX) + 1, (int)(SparseLandMiniSynth.InsetMaxY - SparseLandMiniSynth.InsetMinY) + 1);
        WriteStore(Path.Combine(dir, $"{n}.farm.heights"), (float)SparseLandMiniSynth.FarmMinX, (float)SparseLandMiniSynth.FarmMinY, 1f,
                   (int)(SparseLandMiniSynth.FarmMaxX - SparseLandMiniSynth.FarmMinX) + 1, (int)(SparseLandMiniSynth.FarmMaxY - SparseLandMiniSynth.FarmMinY) + 1);
        string world = Path.Combine(dir, $"{n}.world.geojson");
        File.WriteAllText(world, FormattableString.Invariant(
            $"{{\"type\":\"FeatureCollection\",\"hrot\":{{\"schemaVersion\":2,\"bounds\":[{-half},{-half},{half},{half}],\"groundZ\":0,\"ringM\":{RingM},")
          + FormattableString.Invariant($"\"outer\":{{\"heightGrid\":\"{n}.outer.heights\"}},\"insets\":[{{\"name\":\"village\",\"heightGrid\":\"{n}.village.heights\"}},{{\"name\":\"farm\",\"heightGrid\":\"{n}.farm.heights\"}}]}},\"features\":[]}}"));
        return world;
    }

    private static TerrainWorld Load(string world)
        => TerrainWorldParser.Parse(File.ReadAllText(world), SparseLandMiniSynth.Name, TerrainAssets.ForFolder(Path.GetDirectoryName(world)!));

    /// <summary>
    /// ⭐ B0 ② — the fixture loads as a sparse terrain: two insets at 1 m, the outer at 20 m, and the composed ground IS the generator's ground at every post — in each
    /// inset, out on the outer, and across the seam (the ring is exact here, so the seam's blend is too).
    /// </summary>
    [Fact]
    public void TheFixture_LoadsAsASparseTerrain_AndItsGroundIsTheGenerators()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sparse-fixture-" + Guid.NewGuid().ToString("N"));
        try
        {
            var w = Load(Write(dir));
            Assert.Equal(new[] { "village", "farm" }, w.Insets.Select(i => i.Name).ToArray());
            Assert.All(w.Insets, i => Assert.Equal(1f, i.Cell));
            Assert.Equal(20f, w.Outer!.Grid.CellSize);
            // the posts: each inset's (1 m) and the outer's (20 m) — exact
            foreach (var (x, y) in new[] { (3000f, 0f), (2600f, -400f), (-1250f, 1150f), (0f, -2000f), (1500f, 0f), (-3500f, 3500f), (-2000f, 2600f) })
                Assert.Equal(SparseLandMiniSynth.Height(x, y), w.GroundHeightAt(x, y), 2);
            // the seam (one outer cell past an inset's edge): the blend of the fine edge and the outer, within the outer grid's own interpolation of the hills
            foreach (var (x, y) in new[] { (2490f, 0f), (3510f, 250f), (-1250f, 1410f) })
                Assert.InRange(w.GroundHeightAt(x, y) - SparseLandMiniSynth.Height(x, y), -0.5f, 0.5f);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>
    /// ⭐⭐ the B3 ② gate (§17: "the 8 km bake 480 s → ≈ 10 s") — the production factory bakes the fixture's FINE navmesh over its two insets' tiles only: the tiles
    /// visited are the insets ⊕ rings' (≈ 4 300 of 24 m), not the 8 km window's (≈ 111 000), and both insets get a walkable mesh. The time is reported (a timing
    /// is an outcome on a shared VM, not a gate row — CLAUDE.md R-3130); the tile count is the gate. 🔴 Red-proof: the baker ignoring the regions ⇒ ≈ 111 000.
    /// </summary>
    [Fact]
    public void TheFineBake_VisitsOnlyTheInsetsTiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "sparse-fixture-" + Guid.NewGuid().ToString("N"));
        try
        {
            var w = Load(Write(dir));
            var factory = new RecastNavmeshFactory();
            var sw = Stopwatch.StartNew();
            var provider = factory.Build(w);
            sw.Stop();
            var st = factory.LastStats;
            _out.WriteLine($"sparse-land-mini fine bake: {st.Visited} tiles visited, {st.Tiles} layer-tiles, {sw.ElapsedMilliseconds} ms");
            Assert.NotNull(provider);
            float tile = RecastNavmeshBaker.DefaultTileMetres;
            double perVillage = Math.Pow(Math.Ceiling((1000 + 2 * (20 + 40)) / tile) + 2, 2), perFarm = Math.Pow(Math.Ceiling((500 + 2 * (20 + 40)) / tile) + 2, 2);
            Assert.InRange(st.Visited, 1000, (int)(perVillage + perFarm));
            Assert.True(provider!.IsWalkable(new Vector3(3000f, 0f, SparseLandMiniSynth.Height(3000, 0))), "the village has its mesh");
            Assert.True(provider.IsWalkable(new Vector3(-1250f, 1300f, SparseLandMiniSynth.Height(-1250, 1300))), "the farm has its mesh");
            var sparse = Assert.IsType<DomainNavmeshProvider>(provider);   // ⭐ CE-5096 — a world with an outer gets both meshes behind one provider
            Assert.False(sparse.Fine!.IsWalkable(new Vector3(0f, -2000f, SparseLandMiniSynth.Height(0, -2000))), "the outer is the coarse bake's (B5): no fine mesh there");
            Assert.True(sparse.IsWalkable(new Vector3(0f, -2000f, SparseLandMiniSynth.Height(0, -2000))), "and the coarse one answers there");
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    // ── CE-5095 (B4 ③ ④) — the IMPORTER on a layout set ────────────────────────────────────────

    private static TerrainHeightGrid Store(string folder, string file)
    {
        using var f = File.OpenRead(Path.Combine(folder, file));
        return TerrainHeightGrid.ReadStore(f, file);
    }

    /// <summary>
    /// ⭐ The generated land-mini SET (one set with a layout) imports and loads: two 1 m insets and the 20 m outer, a v2 world with no top-level heightGrid. A
    /// building no inset holds with its pad (the 10 hamlet houses and the one straddling the village's edge) is counted, not written; the river bridge, out on
    /// the outer, is a deck all the same (D8) and the net's lanes over the river stand on it, not on the bed.
    /// 🔴 Red-proof: no outer decks ⇒ no deck in the world and the lanes at the bed.
    /// 🔴 Red-proof: the building filter removed ⇒ 19 buildings written and none counted.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheLandMiniSet_Imports_AsInsetsAndAnOuter()
    {
        using var env = new Env();
        string set = Path.Combine(env.Root, "set");
        Assert.Empty(SparseLandMiniSynth.Write(set, TextWriter.Null));
        var imp = env.Importer();
        string folder = await imp.ImportAsync(set, "land-mini", false, null, default);
        var rep = imp.LastReport!;
        var w = Env.Load(folder, "land-mini");

        Assert.Equal(new[] { "village", "farm" }, w.Insets.Select(i => i.Name).ToArray());
        Assert.All(w.Insets, i => Assert.Equal(1f, i.Cell));
        Assert.Equal(20f, w.Outer!.Grid.CellSize);
        Assert.False(File.Exists(Path.Combine(folder, "land-mini.heights")), "a sparse terrain has no dense store");
        // the village is 1 × 1 km at input (2500, -500); local = input + 4000
        Assert.Equal(new Vector2(6500, 3500), w.Insets[0].Min); Assert.Equal(new Vector2(7500, 4500), w.Insets[0].Max);
        Assert.Equal(11, rep.BuildingsOutsideInsets);
        Assert.Equal(8, rep.BuildingsSolid);
        // D8 — the river bridge is on the outer
        Assert.Equal((1, 1), (rep.Bridges, rep.BridgesOutsideInsets));
        Assert.Contains("\"structure\":\"osm-bridge/", File.ReadAllText(Path.Combine(folder, "land-mini.world.geojson")));
        using var def = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, "terrain.json")));
        var anchor = def.RootElement.GetProperty("sumoNet").GetProperty("anchor");
        double ax = anchor[0].GetDouble(), ay = anchor[1].GetDouble();
        double riverX = SparseLandMiniSynth.RiverX(SparseLandMiniSynth.BridgeY) + SparseLandMiniSynth.Half, roadY = SparseLandMiniSynth.BridgeY + SparseLandMiniSynth.Half;
        var overWater = System.Xml.Linq.XDocument.Load(Path.Combine(folder, "land-mini.net.xml")).Descendants("lane")
            .SelectMany(l => ((string)l.Attribute("shape")!).Split(' '))
            .Select(p => p.Split(',').Select(t => double.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray())
            .Where(v => Math.Abs(v[0] - ax - riverX) < 10 && Math.Abs(v[1] - ay - roadY) < 10).ToList();
        Assert.NotEmpty(overWater);
        Assert.All(overWater, v => Assert.True(v[2] > SparseLandMiniSynth.RiverLevel, $"a lane point over the river at z {v[2]:0.00}: the bed, not the deck"));
        Assert.InRange(rep.OutputBytes, 1, 40_000_000);
    }

    /// <summary>
    /// ⭐⭐ §17's B4 ③ gate — the inset store IS today's import over its rectangle: the village part as a DENSE set of its own (the same heights, roads, buildings,
    /// water, woods) imports to the same posts. ⚠ Away from the edge (30 m): what straddles it (the road leaving west, the house on the edge) is clamped at the
    /// dense set's edge and at the inset's ring edge — different places.
    /// 🔴 Red-proof: the crop one post off, or the pads skipped on an inset's grid.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheVillageInsetStore_IsTheDenseImportOfTheVillage()
    {
        using var env = new Env();
        string set = Path.Combine(env.Root, "set");
        Assert.Empty(SparseLandMiniSynth.Write(set, TextWriter.Null));
        var imp = env.Importer();
        string sparse = await imp.ImportAsync(set, "land-mini", false, null, default);
        int sparsePads = imp.LastReport!.Pads;

        // the same set cut down to the village: its heights part as the set's heights, its bounds as the set's
        string dense = Path.Combine(env.Root, "village-set");
        foreach (var file in Directory.EnumerateFiles(set, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(set, file).Replace('\\', '/');
            if (rel == InputSetLayout.Manifest || rel.StartsWith("outer/", StringComparison.Ordinal) || rel.StartsWith("insets/farm/", StringComparison.Ordinal)) continue;
            rel = rel.Replace("insets/village/heights/", InputSetLayout.HeightsDir + "/");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(dense, rel))!);
            File.Copy(file, Path.Combine(dense, rel));
        }
        var m = InputSetReader.Open(set).Manifest;
        Manifest.Write(dense, new ManifestHead("village", m.Frame, SparseLandMiniSynth.InsetMinX, SparseLandMiniSynth.InsetMinY,
                                               SparseLandMiniSynth.InsetMaxX, SparseLandMiniSynth.InsetMaxY), "generator", w => w.WriteString("name", "village"));
        Assert.Empty(InputSetChecks.Check(dense));
        string one = await imp.ImportAsync(dense, "village", false, null, default);
        Assert.True(sparsePads >= 8 && imp.LastReport!.Pads >= 8, "both cut the village's pads");

        TerrainHeightGrid a = Store(sparse, "land-mini.village.heights"), d = Store(one, "village.heights");
        Assert.Equal((d.Cols, d.Rows, d.CellSize), (a.Cols, a.Rows, a.CellSize));
        const int Edge = 30;
        int differ = 0; float worst = 0;
        for (int r = Edge; r < d.Rows - Edge; r++)
            for (int c = Edge; c < d.Cols - Edge; c++)
            {
                float gap = MathF.Abs(a[c, r] - d[c, r]);
                worst = MathF.Max(worst, gap);
                if (gap > 1e-3f) differ++;
            }
        Assert.True(differ == 0, $"{differ} posts differ, the worst by {worst:0.000} m");
        // and the stages did change the ground there (the roads, the pads): the rail compares carved ground, not the source twice
        float changed = 0;
        for (int r = Edge; r < d.Rows - Edge; r += 2)
            for (int c = Edge; c < d.Cols - Edge; c += 2)
                changed = MathF.Max(changed, MathF.Abs(a[c, r] - SparseLandMiniSynth.Height(SparseLandMiniSynth.InsetMinX + c, SparseLandMiniSynth.InsetMinY + r)));
        Assert.True(changed > 0.1f, $"the carved ground differs from the source by {changed:0.000} m at most");
    }

    /// <summary>
    /// A small sparse set whose parts DISAGREE on purpose, so each rule shows: the outer's source is flat at 10, the inset's (±100 m, ring 100 m) flat at 15 with
    /// a 5 m valley a bridge spans at y 60 and a small bump no outer post sees; a pond in the inset, a 50 m river out on the outer, and a road along y 0 through both.
    /// </summary>
    private static string WriteStepSet(string dir)
    {
        var frame = new UtmFrame(33, false, 500000, 5550000);
        var layout = new SetLayout(new LayoutPart(-400, -400, 400, 400, 20, InputSetLayout.OuterHeights), 100,
                                   new[] { new LayoutInset("a", -100, -100, 100, 100, 1, InputSetLayout.InsetHeights("a")) });
        void Heights(string part, double min, double cell, int n, Func<double, double, float> z)
        {
            using var hw = new HeightsWriter(Path.Combine(dir, part), new HeightsInfo(min, min, cell, n, n, frame));
            var row = new float[n];
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++) row[c] = z(min + c * cell, min + (n - 1 - r) * cell);
                hw.WriteRow(row);
            }
        }
        Heights(layout.Outer.Heights, -400, 20, 41, (x, y) => y < -250 ? (float)(10 + 0.1 * Math.Max(0, x - 200)) : 10f);   // the south: a slope from x 200
        Heights(layout.Insets[0].Heights, -200, 1, 401, (x, y) => y is > 40 and < 80 ? (float)(15 - 5 * Math.Max(0, 1 - Math.Abs(x) / 25))
                                        : x is > 44 and < 56 && y is > -16 and < -4 ? 16f : 15f);   // a bump between the outer's posts
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        AreaFeature Area(string kind, double x0, double y0, double x1, double y1, double level, double depth, double slope)
            => new(new (double, double)[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0) }, kind) { Level = level, Depth = depth, Slope = slope };
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), new List<AreaFeature>
        {
            Area("pond", -60, -60, -30, -30, 14, 2, 1),
            Area("river", 280, -400, 330, 400, 9.5, 3, 0.25),
        });
        Directory.CreateDirectory(Path.Combine(dir, "roads"));
        File.WriteAllText(Path.Combine(dir, InputSetLayout.RoadsNet),
            "<net version=\"1.20\"><location netOffset=\"0,0\"/>"
          + "<edge id=\"road\"><lane id=\"road_0\" index=\"0\" width=\"3.2\" shape=\"-400,0 -50,0 0,0 200,0 400,0\"/></edge>"
          + "<edge id=\"hill\"><lane id=\"hill_0\" index=\"0\" width=\"3.2\" shape=\"-400,-300 400,-300\"/></edge>"
          + "<edge id=\"br\"><lane id=\"br_0\" index=\"0\" width=\"3.2\" shape=\"-60,60 0,60 60,60\"/><param key=\"bridge\" value=\"yes\"/><param key=\"layer\" value=\"1\"/></edge>"
          + "<edge id=\"tun\"><lane id=\"tun_0\" index=\"0\" width=\"3.2\" shape=\"30,-10 50,-10 70,-10\"/><param key=\"tunnel\" value=\"yes\"/></edge></net>\n");
        Manifest.Write(dir, new ManifestHead("step", frame, -400, -400, 400, 400) { Layout = layout }, "generator", w => w.WriteString("name", "step"));
        return dir;
    }

    /// <summary>
    /// ⭐⭐ §12, B4 ④ — the OUTER store's posts: under the inset the CARVED fine ground (the pond's bed too), across the ring from that to the outer's source
    /// with the distance, beyond it the source; a river on the outer is carved to its bed, the road across it stays. The inset store is cropped to its bounds.
    /// 🔴 Red-proof: no lerp in the ring ⇒ a 5 m step at the inset's edge; the outer's water carve skipped ⇒ the river is dry.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheOuterStore_IsTheCarvedInset_TheRing_AndItsOwnWater()
    {
        using var env = new Env();
        string set = WriteStepSet(Path.Combine(env.Root, "set"));
        Assert.Empty(InputSetChecks.Check(set));
        var imp = env.Importer();
        string folder = await imp.ImportAsync(set, "step", false, null, default);
        var inset = Store(folder, "step.a.heights");
        var outer = Store(folder, "step.outer.heights");
        Assert.Equal((201, 201, new Vector2(300, 300)), (inset.Cols, inset.Rows, inset.Origin));   // local = input + 400
        Assert.Equal((41, 41, 20f), (outer.Cols, outer.Rows, outer.CellSize));
        float Outer(double x, double y) => outer[(int)(x + 400) / 20, (int)(y + 400) / 20];

        // under the inset: the carved fine ground, at every outer post
        for (int y = -100; y <= 100; y += 20)
            for (int x = -100; x <= 100; x += 20)
                Assert.Equal(inset.Sample(x + 400, y + 400), Outer(x, y), 3);
        Assert.InRange(Outer(-40, -40), 11.9f, 12.1f);                  // the pond's bed: level 14 − 2
        // the ring: carved (15) → the source (10) with the distance from the inset's bounds
        Assert.Equal(13f, Outer(140, -80), 3);                         // 40 m out
        Assert.Equal(15f - 5f * MathF.Sqrt(2) * 60 / 100, Outer(160, 160), 3);
        Assert.Equal(10f, Outer(220, -80), 3);                         // beyond the ring
        // the river on the outer: its bed, but the road across it is kept
        Assert.Equal(6.5f, Outer(300, 100), 3);                        // level 9.5 − 3
        Assert.Equal(10f, Outer(300, 0), 3);
        // ⭐ a road on the outer is LEVELLED as on a fine grid: at the foot of the slope the 30 m profile takes the post up (≈ 0.33 m); off the road the source
        Assert.InRange(Outer(200, -300), 10.27f, 10.38f);
        Assert.Equal(10f, Outer(200, -320), 3);
        // the composed ground steps nowhere from the inset out across the seam and the ring: the ring slopes 0.1 m per 2 m, the runtime's one-cell seam blend
        // at most doubles that (0.2); an unblended 5 m between the parts would be 0.5 per 2 m
        var w = Env.Load(folder, "step");
        for (float x = 80; x < 240; x += 2)
            Assert.True(MathF.Abs(w.GroundHeightAt(x + 402, 320) - w.GroundHeightAt(x + 400, 320)) <= 0.21f, $"a step at x {x}");
        Assert.Equal(6.5f, w.GroundHeightAt(700, 500), 2);
    }

    /// <summary>
    /// ⭐ The deck inside the inset is written, and the net's heights come from the COMPOSED ground (insets, seam, outer — the runtime's own function): the road's
    /// points take the inset's 15 inside it and the outer's 10 far out; the bridge's lane stays up over the valley.
    /// 🔴 Red-proof: the composed sampler replaced by the outer grid's own ⇒ the lane over the bump at 15, not 16.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheNetAndTheDeck_StandOnTheComposedGround()
    {
        using var env = new Env();
        var imp = env.Importer();
        string folder = await imp.ImportAsync(WriteStepSet(Path.Combine(env.Root, "set")), "step", false, null, default);
        Assert.Equal((1, 0), (imp.LastReport!.Bridges, imp.LastReport.BridgesOutsideInsets));
        Assert.Contains("osm-bridge/br", File.ReadAllText(Path.Combine(folder, "step.world.geojson")));
        var z = new System.Collections.Generic.Dictionary<(int, int), float>();
        foreach (var lane in System.Xml.Linq.XDocument.Load(Path.Combine(folder, "step.net.xml")).Descendants("lane"))
            foreach (var p in ((string)lane.Attribute("shape")!).Split(' '))
            {
                var v = p.Split(',').Select(t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                z[((int)MathF.Round(v[0]), (int)MathF.Round(v[1]))] = v[2];
            }
        Assert.Equal(15f, z[(-50, 0)], 2);
        Assert.Equal(10f, z[(400, 0)], 2);
        Assert.Equal(16f, z[(50, -10)], 2);                             // the inset's own ground (not the outer's 20 m posts)
        Assert.InRange(z[(0, 60)], 14f, 15.1f);                         // on the deck, not down in the valley (10)
    }

    // ── CE-5096 (B5 ②, B6 ① point routing) — the OUTER bake and the DOMAIN provider ──────────────

    /// <summary>The generated land-mini SET imported (its river, bridge and roads are real), loaded and baked ONCE for the read-only rails. Local = input + 4000.</summary>
    private static async System.Threading.Tasks.Task<(TerrainWorld World, RecastNavmeshFactory Factory, DomainNavmeshProvider Nav)> Imported()
    {
        await ImportGate.WaitAsync();
        try
        {
            if (_imported is { } made) return made;
            using var env = new Env();
            string set = Path.Combine(env.Root, "set");
            Assert.Empty(SparseLandMiniSynth.Write(set, TextWriter.Null));
            // ⭐ CE-5096 — through the folder read a load uses: it gives the outer its roads (the crossing links)
            string def = Path.Combine(await env.Importer().ImportAsync(set, "land-mini", false, null, default), "terrain.json");
            var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "land-mini")!;
            var factory = new RecastNavmeshFactory { TileCache = new NavTileCache() };
            return (_imported = (w, factory, Assert.IsType<DomainNavmeshProvider>(factory.Build(w)))).Value;
        }
        finally { ImportGate.Release(); }
    }

    private static readonly System.Threading.SemaphoreSlim ImportGate = new(1, 1);
    private static (TerrainWorld, RecastNavmeshFactory, DomainNavmeshProvider)? _imported;

    private static Vector3 At(TerrainWorld w, float x, float y) => new(x, y, w.GroundHeightAt(x, y));

    /// <summary>
    /// ⭐⭐ §11.2 — one provider over a sparse terrain: the outer is baked coarse (1 200 m tiles, both land layers) and a point is answered by where it lies — the
    /// village by the fine mesh, between the insets by the outer, the ring by both. A path between two outer points is planned on the outer with every height from
    /// the ground; village to village on the fine; village to anywhere on the outer is NOT FOUND until the portals (B6 ②).
    /// 🔴 Red-proofs: the factory returning the fine provider alone; the ground not put under the outer's waypoints.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5096_ASparseTerrainsNavmesh_RoutesEveryQueryByWhereItsPointsLie()
    {
        var (w, factory, nav) = await Imported();
        var st = factory.LastOuterStats;
        Assert.True(nav.Outer!.TryGetNavMesh(NavLayerMask.Infantry, out var infantry) && nav.Outer.TryGetNavMesh(NavLayerMask.Vehicle, out _), "both land layers");
        Assert.False(nav.Outer.TryGetNavMesh(NavLayerMask.Naval, out _));
        _out.WriteLine($"land-mini outer bake: {st.Tiles} layer-tiles, {st.Milliseconds} ms; polys infantry {nav.Outer.DebugMesh(NavLayerMask.Infantry)!.PolyCount}, vehicle {nav.Outer.DebugMesh(NavLayerMask.Vehicle)!.PolyCount}");
        Assert.Equal(1200f, nav.Outer.TileMetres);
        Assert.InRange(st.Tiles, 50, 128);   // 8 km / 1.2 km squared, two layers

        const uint Man = (uint)NavLayerMask.Infantry, Truck = (uint)NavLayerMask.Vehicle;
        Vector3 village = At(w, 6700, 3700), out1 = At(w, 4000, 2000), ring = At(w, 6490, 4000);
        Assert.Equal((NavDomain.Inset, NavDomain.Outer, NavDomain.Ring), (nav.DomainOf(village), nav.DomainOf(out1), nav.DomainOf(ring)));
        foreach (var p in new[] { village, out1, ring })
        {
            Assert.True(nav.IsWalkable(p, Man) && nav.HasMeshAt(p, Truck), $"walkable at {p}");
            Assert.True(nav.ProjectToNavmesh(p, out var on, Man) && Vector2.Distance(new(on.X, on.Y), new(p.X, p.Y)) < 2f);
        }
        Assert.True(nav.Fine!.IsWalkable(village, Man) && !nav.Outer.IsWalkable(village, Man), "the village: the fine mesh alone (the outer is cut under it)");
        Assert.True(nav.Fine.IsWalkable(ring, Man) && nav.Outer.IsWalkable(ring, Man), "the ring: both");
        Assert.True(!nav.Fine.IsWalkable(out1, Man) && nav.Outer.IsWalkable(out1, Man));

        // 2 km on the outer: planned there, every height the ground's
        Vector3 a = At(w, 3000, 1000), b = At(w, 4800, 2000);
        var path = new NavWaypoint[256];
        foreach (uint mask in new[] { Man, Truck })
        {
            Assert.True(nav.PathExists(a, b, mask));
            // ⭐ asked 3 m up: Detour keeps a straight path's end heights as given, so only the ground rule can answer the ground's
            var up = new Vector3(0f, 0f, 3f);
            int n = nav.PlanPath(a + up, b + up, path, mask);
            Assert.True(n >= 2 && Vector2.Distance(new(path[n - 1].Position.X, path[n - 1].Position.Y), new(b.X, b.Y)) < 5f, "it arrives");
            for (int i = 0; i < n; i++) Assert.Equal(w.GroundHeightAt(path[i].Position.X, path[i].Position.Y), path[i].Position.Z, 3);
            Assert.InRange(nav.PathCost(a, b, mask), 2000f, 2600f);
        }

        // village to village: the fine mesh
        Vector3 v2 = At(w, 7300, 4300);
        Assert.True(nav.PathExists(village, v2, Man));
        Assert.Equal(nav.Fine.PathCost(village, v2, Man), nav.PathCost(village, v2, Man));

        // across meshes: joined through a ring portal (B6 ②, its own rail below)
        Vector3 farm = At(w, 2600, 5150);   // the farm, west of the river
        foreach (var (from, to) in new[] { (village, out1), (out1, village), (village, farm) })
            Assert.True(nav.PathExists(from, to, Man));

        var costs = new float[3];
        nav.PathCosts(a, new[] { b, village, out1 }, costs, 5000f, Man, null);
        Assert.InRange(costs[0], 2000f, 2600f);
        Assert.InRange(costs[1], 4000f, 5600f);   // into the village (the batch costs ~11 % over PathCost here)
        Assert.InRange(costs[2], 1000f, 2000f);

        // samples out on the outer: spread over the whole disc, on the ground
        var samples = new Vector3[32];
        int m = nav.SampleNavmeshPoints(out1, 200f, samples, Man);
        Assert.InRange(m, 24, 32);
        Assert.True(samples.Take(m).Min(p => p.Y) < out1.Y - 150f && samples.Take(m).Max(p => p.Y) > out1.Y + 150f, "not only the southern rows");
        for (int i = 0; i < m; i++) Assert.Equal(w.GroundHeightAt(samples[i].X, samples[i].Y), samples[i].Z, 3);
    }

    /// <summary>
    /// ⭐ §16 "The soup" through the bake — the outer mesh has no polygon over an inset's interior and none over water (the river is crossed by its roads' links
    /// alone: the rail below).
    /// 🔴 Red-proofs: the water cut dropped from the outer soup ⇒ polygons in the river; the outer's edge length at 12 m ⇒ over 1 500 polygons.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5096_TheOuterMesh_HasNothingOverAnInsetOrWater()
    {
        var (w, _, nav) = await Imported();
        var water = TerrainWater.Of(w);
        foreach (var layer in new[] { NavLayerMask.Infantry, NavLayerMask.Vehicle })
        {
            var mesh = nav.Outer!.DebugMesh(layer)!;
            int inInset = 0, inWater = 0;
            for (int i = 0; i < mesh.PolyCount; i++)
            {
                var c = Vector2.Zero; var poly = mesh.Polygon(i).ToArray();
                foreach (var v in poly) c += new Vector2(v.X, v.Y);
                c /= poly.Length;
                if (w.Insets.Any(s => c.X > s.Min.X + 20f && c.X < s.Max.X - 20f && c.Y > s.Min.Y + 20f && c.Y < s.Max.Y - 20f)) inInset++;
                if (water.Contains(c)) inWater++;
            }
            Assert.InRange(mesh.PolyCount, 100, 1500);   // ⭐ the top: the recipe's long edges (at the fine recipe's 12 m: 5 154 / 6 539)
            Assert.Equal((0, 0), (inInset, inWater));
        }
        // the river at y 1000 (input −3000) and one point each side of it
        float x = (float)(SparseLandMiniSynth.RiverX(-3000) + SparseLandMiniSynth.Half);
        Assert.False(nav.IsWalkable(At(w, x, 1000), (uint)NavLayerMask.Infantry), "the river");
        // ⭐ …and nowhere along it: Detour alone would answer with any coarse polygon whose bounding box reaches the point (901 of 1 029, measured)
        int wet = 0;
        for (double y = -3900; y < 3900; y += 70)
        {
            if (y > 850 && y < 1450) continue;   // the farm inset (the band's water is walkable there)
            if (nav.IsWalkable(At(w, (float)(SparseLandMiniSynth.RiverX(y) + SparseLandMiniSynth.Half), (float)(y + SparseLandMiniSynth.Half)), (uint)NavLayerMask.Infantry)) wet++;
        }
        Assert.Equal(0, wet);
        Assert.True(nav.IsWalkable(At(w, x - 100, 1000), (uint)NavLayerMask.Infantry) && nav.IsWalkable(At(w, x + 100, 1000), (uint)NavLayerMask.Infantry));
    }

    /// <summary>
    /// ⭐⭐ B5 ③ on the imported land-mini — the river bridge out on the outer is crossed by its road's link, on the DECK (never the bed), by men and vehicles;
    /// with the links off there is no way over at all.
    /// 🔴 Red-proofs: the roads not attached by the folder read; the road points' heights from the ground (the river bed).
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5096_TheOutersBridge_IsCrossedOnItsDeck()
    {
        var (w, _, nav) = await Imported();
        float x = (float)(SparseLandMiniSynth.RiverX(SparseLandMiniSynth.BridgeY) + SparseLandMiniSynth.Half), y = (float)(SparseLandMiniSynth.BridgeY + SparseLandMiniSynth.Half);
        Vector3 west = At(w, x - 300, y), east = At(w, x + 300, y);
        var path = new NavWaypoint[256];
        foreach (uint mask in new[] { (uint)NavLayerMask.Infantry, (uint)NavLayerMask.Vehicle })
        {
            Assert.True(nav.PathExists(west, east, mask), $"over the bridge ({mask})");
            int n = nav.PlanPath(west, east, path, mask);
            var overWater = path.Take(n).Where(p => MathF.Abs(p.Position.X - x) < SparseLandMiniSynth.RiverHalf && MathF.Abs(p.Position.Y - y) < 20f).ToArray();
            Assert.NotEmpty(overWater);
            Assert.All(overWater, p => Assert.True(p.Position.Z > SparseLandMiniSynth.RiverLevel, $"on the deck, not the bed: z {p.Position.Z:0.0}"));
            Assert.All(path.Take(n), p => Assert.Equal(TraversalKind.Walk, p.Traversal));
            Assert.InRange(nav.PathCost(west, east, mask), 590f, 660f);
        }

        var bare = Assert.IsType<DomainNavmeshProvider>(new RecastNavmeshFactory { TileCache = null, CrossingLinkBake = false }.Build(w));
        Assert.False(bare.PathExists(west, east, (uint)NavLayerMask.Infantry), "without the links the river is closed");
    }

    /// <summary>
    /// ⭐⭐ B5 ⑤ (§16 "A blown bridge") on the imported land-mini — the bridge's deck collapses: there is no way over the river (men and vehicles:
    /// the filter closes the crossing link, the mesh unchanged), the SAME view without the collapse still crosses; the one BridgeClosureSystem drops the road's
    /// segments and re-plans the truck whose route runs over the bridge; and a rebake of the collapsed world keeps
    /// the link closed and moves the navmesh's query version.
    /// 🔴 Red-proofs: the filter ignoring the collapse; the folder read not handing the bridge rows to the outer.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5096_ABlownOuterBridge_ClosesItsCrossingLink_AndItsTruckReplans()
    {
        using var env = new Env();
        string set = Path.Combine(env.Root, "set");
        Assert.Empty(SparseLandMiniSynth.Write(set, TextWriter.Null));
        string def = Path.Combine(await env.Importer().ImportAsync(set, "land-mini", false, null, default), "terrain.json");
        var definition = TerrainFolderWorld.ReadDefinition(def);
        var w = TerrainFolderWorld.ReadWorld(def, definition, "land-mini")!;
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache() };
        var nav = Assert.IsType<DomainNavmeshProvider>(factory.Build(w));
        var published = new SwitchableNavmeshProvider();
        published.Publish(nav);

        var bridge = Assert.Single(definition.Bridges);
        var crossing = Assert.Single(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges), c => c.Bridges.Length > 0);
        Assert.Equal(bridge.Key, Assert.Single(crossing.Bridges));
        // §16 "Fords": the deck's link is a plain crossing, the ford 2 km north a gated one
        var all = CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges);
        Assert.Equal(NavPolyFlags.Cross, crossing.Link.Flag);
        Assert.Equal(NavPolyFlags.Ford, Assert.Single(all, c => c.Path.Any(p => MathF.Abs(p.Y - (float)(SparseLandMiniSynth.FordY + SparseLandMiniSynth.Half)) < 1f)).Link.Flag);
        int structure = w.Buildings.ToList().FindIndex(b => b.Label == bridge.Key);
        Assert.True(structure >= 0);

        float x = (float)(SparseLandMiniSynth.RiverX(SparseLandMiniSynth.BridgeY) + SparseLandMiniSynth.Half), y = (float)(SparseLandMiniSynth.BridgeY + SparseLandMiniSynth.Half);
        Vector3 west = At(w, x - 300, y), east = At(w, x + 300, y);
        const uint Man = (uint)NavLayerMask.Infantry, Truck = (uint)NavLayerMask.Vehicle;

        using var repo = new EntityRepository();
        using var holder = new CarKinem.Road.RoadNetworkHolder();
        using var pool = new CarKinem.Trajectory.TrajectoryPoolManager();
        repo.RegisterManagedComponent<TerrainWorld>(); repo.SetSingletonManaged(w);
        repo.RegisterManagedComponent<TerrainDefinition>(); definition.ResolvedBridges = new TerrainBridges(definition.Bridges); repo.SetSingletonManaged(definition);
        repo.RegisterManagedComponent<CarKinem.Road.RoadNetworkHolder>(); repo.SetSingletonManaged(holder);
        holder.Publish(CarKinem.Road.RoadNetworkLoader.LoadFromJson(Path.Combine(Path.GetDirectoryName(def)!, definition.RoadNetworks[0])));
        repo.RegisterComponent<BuildingDamage>(); repo.RegisterManagedComponent<TerrainObjectKey>();
        repo.RegisterComponent<NavigationIntent>(); repo.RegisterComponent<NavigationStatus>(); repo.RegisterComponent<CarKinem.Core.NavState>(); repo.RegisterComponent<SimTransform>();

        var path = new NavWaypoint[256];
        int n = published.PlanPath(west, east, path, Truck, DoorStates.Of(repo, w));
        Assert.True(n >= 2);
        var route = path.Take(n).Select(p => new Vector3(p.Position.X, p.Position.Y, p.Position.Z)).ToArray();
        pool.RegisterTrajectoryWithKey(route, 7001);
        var truck = repo.CreateEntity();
        repo.AddComponent(truck, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1, FinalDestination = east });
        repo.AddComponent(truck, new NavigationStatus { IntentId = 1, Result = NavigationResult.InProgress });
        repo.AddComponent(truck, new CarKinem.Core.NavState { Mode = CarKinem.Core.KinematicsMode.CustomTrajectory, TrajectoryId = 7001 });
        repo.AddComponent(truck, new SimTransform { Position = west });

        var closure = new Hrot.Traffic.BridgeClosureSystem(runtime: null, () => pool);
        closure.Execute(repo, 0.1f);
        Assert.Equal((0, 0), (closure.Fallen, closure.Replans));
        uint version = published.QueryVersion();

        var fallen = repo.CreateEntity();
        repo.AddComponent(fallen, new BuildingDamage { Building = structure, Collapsed = 1 });
        repo.SetManagedComponent(fallen, new TerrainObjectKey { Key = BuildingDamages.KeyOf(w, structure) });
        closure.Execute(repo, 0.1f);
        Assert.Equal((1, 1), (closure.Fallen, closure.Replans));

        var doors = DoorStates.Of(repo, w);
        bool OverTheDeck(int count) => path.Take(count).Any(p => MathF.Abs(p.Position.X - x) < SparseLandMiniSynth.RiverHalf && MathF.Abs(p.Position.Y - y) < 20f);
        // the synth's FORD (2 km north) is a gated link: with the bridge gone there is NO way over
        foreach (uint mask in new[] { Man, Truck, Truck | NavLayerSelection.TrackedModifier, Man | NavLayerSelection.JumpModifier })
        {
            Assert.False(published.PathExists(west, east, mask, doors), $"the fallen bridge ({mask})");
            Assert.Equal(float.MaxValue, published.PathCost(west, east, mask, doors));
            int k = published.PlanPath(west, east, path, mask, doors);   // ⚠ an unreachable goal still answers a PARTIAL path (the provider's contract)
            Assert.All(path.Take(k), p => Assert.True(p.Position.X < SparseLandMiniSynth.RiverX(p.Position.Y - SparseLandMiniSynth.Half) + SparseLandMiniSynth.Half,
                $"never across the river: {p.Position.X:0},{p.Position.Y:0}"));
            Assert.True(published.PathExists(west, east, mask, null), $"the mesh is as baked ({mask})");
            Assert.True(OverTheDeck(published.PlanPath(west, east, path, mask, null)), "and it goes over the deck");
        }

        // ⭐⭐ CE-3863 (backend, zones' D3 acceptance) — the bridge gone, the FORD 2 km north is the way over for a fording-capable vehicle without an order (a road ford, R-3133) and a man
        //   whose move may swim, ⛔ never a man without the order (Swimmers R3). ⚠ On the IMPORTED set the road through the ford is DRY (the importer keeps the road's posts, ≈ 0.4 m over
        //   the water), so every band passes; the 0.6 m depth split (HMMWV yes, pickup no) is CrossingLinksTests.CE3863_* on the synthetic mesh
        float fordY = (float)(SparseLandMiniSynth.FordY + SparseLandMiniSynth.Half);
        foreach (uint mask in new[] { Truck | NavLayerSelection.BandBits(Fdp.Toolkit.Navigation.WaterCrossing.BandOf(0.76f, false)), Man | NavLayerSelection.WaterModifier })
        {
            Assert.True(published.PathExists(west, east, mask, doors), $"by the ford ({mask})");
            int k = published.PlanPath(west, east, path, mask, doors);
            Assert.Contains(path.Take(k), p => MathF.Abs(p.Position.Y - fordY) < 20f);
            Assert.False(OverTheDeck(k), "never over the fallen deck");
        }
        Assert.False(published.PathExists(west, east, Man, doors), "a man without the order is refused at the ford");

        // the collapse's rebake (StaticObstacleBakeSystem → CommitObstacles) publishes a provider over the collapsed world: the outer is reused, still closed
        var damage = doors.Damage!;
        var after = TerrainObstacles.With(w, Array.Empty<TerrainPrism>(), damage);
        published.Publish(factory.Build(after, new[] { (new Vector2(x - 50, y - 50), new Vector2(x + 50, y + 50)) }));
        Assert.NotEqual(version, published.QueryVersion());
        repo.SetSingletonManaged(after);
        Assert.False(published.PathExists(west, east, Truck, DoorStates.Of(repo, after)), "the rebaked world: still closed");
    }

    /// <summary>
    /// ⭐⭐ B6 ② (§11.2 "Portals") on the imported land-mini — a route between an inset and the outer goes through a ring portal: complete, every waypoint on the
    /// ground, as cheap as the best portal; village to farm goes out, over the river by the bridge, and in; a line across the village goes through it; PathCost is
    /// the planned route's length and the batch agrees; with the bridge blown the path is PARTIAL; a ring with no portal warns; warm queries allocate nothing.
    /// 🔴 Red-proofs: the first portal taken instead of the cheapest; no portals; the outer pair never tried through the inset.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5097_RoutesBetweenAnInsetAndTheOuter_GoThroughThePortals()
    {
        var (w, _, nav) = await Imported();
        const uint Man = (uint)NavLayerMask.Infantry, Truck = (uint)NavLayerMask.Vehicle;
        foreach (uint mask in new[] { Man, Truck })
            for (int i = 0; i < w.Insets.Count; i++)
                Assert.InRange(nav.Portals(i, mask).Length, 8, 80);
        Assert.Empty(nav.PortalWarnings);

        var path = new NavWaypoint[2048];
        float Planned(Vector3 from, Vector3 to, uint mask, out NavWaypoint[] route)
        {
            Assert.True(nav.PathExists(from, to, mask), $"{from} → {to} ({mask})");
            int n = nav.PlanPath(from, to, path, mask);
            route = path.Take(n).ToArray();
            Assert.True(n >= 2);
            Assert.True(Vector2.Distance(new(route[^1].Position.X, route[^1].Position.Y), new(to.X, to.Y)) < 5f, $"it arrives: {route[^1].Position}");
            float length = 0f;
            for (int i = 1; i < n; i++) length += Vector3.Distance(route[i - 1].Position, route[i].Position);
            foreach (var p in route)
                if (MathF.Abs(p.Position.X - (float)(SparseLandMiniSynth.RiverX(p.Position.Y - SparseLandMiniSynth.Half) + SparseLandMiniSynth.Half)) > 60f)   // not a bridge deck
                    Assert.InRange(p.Position.Z - w.GroundHeightAt(p.Position.X, p.Position.Y), -1.5f, 1.5f);
            Assert.Equal(length, nav.PathCost(from, to, mask), 1);
            return length;
        }

        // out of the village and back: to the west, and to the far north-east of the first portals
        Vector3 village = At(w, 7000, 4000), west = At(w, 6000, 3600), east = At(w, 8000, 4500);
        foreach (uint mask in new[] { Man, Truck })
            foreach (var (from, to) in new[] { (village, west), (west, village), (village, east), (east, village) })
            {
                float length = Planned(from, to, mask, out var route);
                float line = Vector3.Distance(from, to);
                _out.WriteLine($"{from} → {to} ({mask}): {length:0} m for {line:0} m");
                Assert.InRange(length, line - 10f, line * 1.2f);
                Assert.Contains(route, p => nav.DomainOf(p.Position) == NavDomain.Ring);
            }

        // village to farm: two portals, three legs, the river by the bridge
        Vector3 farm = At(w, 2600, 5150);   // the farm, west of the river
        float bridgeX = (float)(SparseLandMiniSynth.RiverX(SparseLandMiniSynth.BridgeY) + SparseLandMiniSynth.Half);
        bool OverTheBridge(NavWaypoint p) => MathF.Abs(p.Position.X - bridgeX) < SparseLandMiniSynth.RiverHalf && MathF.Abs(p.Position.Y - 4000f) < 20f;
        float far = Planned(village, farm, Man, out var there);
        Assert.Contains(there, OverTheBridge);
        Assert.InRange(far, 4300f, 6200f);
        Planned(farm, village, Man, out _);
        Planned(village, farm, Truck, out var drive);
        Assert.Contains(drive, OverTheBridge);
        Vector3 west2 = At(w, 5000, 4000);

        // outer to outer across the village: through it, shorter than round it
        Vector3 before = At(w, 6000, 4000), after = At(w, 8000, 4000);
        float through = Planned(before, after, Truck, out var cut);
        Assert.Contains(cut, p => nav.DomainOf(p.Position) == NavDomain.Inset);
        Assert.True(through < nav.Outer!.PathCost(before, after, Truck) - 20f, $"through {through:0}, round {nav.Outer.PathCost(before, after, Truck):0}");

        // the batch agrees with the single cost
        var targets = new[] { west, east, At(w, 6200, 4400), At(w, 7100, 4100), farm };
        var costs = new float[targets.Length];
        nav.PathCosts(village, targets, costs, 10000f, Man, null);
        for (int i = 0; i < targets.Length; i++)
        {
            float one = nav.PathCost(village, targets[i], Man);
            Assert.InRange(costs[i], one * 0.95f, one * 1.1f);   // the batch's search tree on the coarse mesh's huge polygons costs a little more than A*
        }
        nav.PathCosts(west, new[] { village, At(w, 7300, 4300) }, costs, 10000f, Man, null);
        Assert.InRange(costs[0], nav.PathCost(west, village, Man) * 0.95f, nav.PathCost(west, village, Man) * 1.1f);
        Assert.True(costs[1] < 3000f);

        // a short span: the head of the route, and it is not a route that exists short
        var few = new NavWaypoint[4];
        Assert.Equal(4, nav.PlanPath(village, farm, few, Man));
        nav.PlanPath(village, farm, path, Man);
        Assert.Equal(path.Take(4).Select(p => p.Position), few.Select(p => p.Position));

        // the bridge blown: no route, a PARTIAL path to the near bank
        using (var repo = new EntityRepository())
        {
            repo.RegisterComponent<BuildingDamage>();
            var fallen = repo.CreateEntity();
            repo.AddComponent(fallen, new BuildingDamage { Building = w.Buildings.ToList().FindIndex(b => b.Label.StartsWith("osm-bridge/", StringComparison.Ordinal)), Collapsed = 1 });
            var doors = DoorStates.Of(repo, w);
            Assert.False(nav.PathExists(west2, farm, Truck, doors));
            Assert.Equal(float.MaxValue, nav.PathCost(west2, farm, Truck, doors));
            int k = nav.PlanPath(west2, farm, path, Truck, doors);
            Assert.True(k >= 2 && path[k - 1].Position.X > bridgeX && path[k - 1].Position.X < 4000f, $"as near as it gets: {path[k - 1].Position}");
        }

        // a ring with no portal is reported, and nothing crosses it
        var cut0 = new DomainNavmeshProvider(new DotRecastNavmeshProvider(), nav.Outer, w);
        Assert.Equal(w.Insets.Count * 2, cut0.PortalWarnings.Count);
        Assert.False(cut0.PathExists(village, west, Man));

        // warm: nothing allocated (alternating pairs, so the kept route never answers)
        var pairs = new[] { (village, west), (east, village), (village, farm), (before, after) };
        void Ask()
        {
            for (int k = 0; k < pairs.Length; k++)
            {
                var (from, to) = pairs[k];
                nav.PathCost(from, to, Truck, null);
                nav.PlanPath(from, to, path, Man, null);
                nav.PathCosts(from, targets, costs, 10000f, Man, null);
            }
        }
        Ask(); Ask();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        Ask();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - bytes);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5097</c> — a MAN walks the planned route from the outer INTO the village: the bridge, the solver, the walker and the watchdog as a host runs them,
    /// with the navmesh published so the walker's on-mesh guard works. He arrives. 📌 The defect (sp-walk-out-of-the-village): the fine mesh stops 0.3 m inside the
    /// ring's outer edge, its search box still reached the points there and answered a snap 0.25 m off, the outer was never asked — the guard held him at x 6480
    /// and the move ended FailedBlocked. Also: no point just inside any ring edge reads off the mesh while the outer has ground there.
    /// 🔴 Red-proof: the fine mesh's snap taken first in a ring.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5097_AManWalksFromTheOuterIntoTheVillage()
    {
        var (w, _, nav) = await Imported();
        const uint Man = (uint)NavLayerMask.Infantry;

        // just inside a ring's outer edge, all round both insets: on the mesh
        float ring = TerrainWorldMesh.InsetRingMetres(w);
        foreach (var s in w.Insets)
        {
            var min = s.Min - new Vector2(ring - 0.1f); var max = s.Max + new Vector2(ring - 0.1f);
            for (float x = min.X + 30f; x < max.X - 30f; x += 7f)
            {
                var p = At(w, x, min.Y);
                if (!nav.Outer!.IsWalkable(p, Man) || TerrainWater.Of(w).Contains(new Vector2(p.X, p.Y))) continue;
                Assert.True(nav.ProjectToNavmesh(p, out var on, Man), $"{p}");
                Assert.InRange(Vector2.Distance(new(on.X, on.Y), new(p.X, p.Y)), 0f, 0.05f);
            }
        }

        using var repo = new EntityRepository();
        repo.RegisterComponent<CarKinem.Core.NavState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
        repo.RegisterComponent<CarKinem.Core.VehicleState>(); repo.RegisterComponent<CarKinem.Core.VehicleParams>(); repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
        repo.RegisterComponent<NavigationIntent>(); repo.RegisterComponent<NavigationApplied>(); repo.RegisterComponent<NavigationStatus>(); repo.RegisterComponent<global::CarKinem.Core.FrustrationTicks>();
        repo.RegisterComponent<NavigationCorridorMuscle>(); repo.RegisterComponent<DoorState>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(); repo.RegisterComponent<global::CarKinem.Core.DoorPassage>(); repo.RegisterManagedComponent<TerrainObjectKey>();
        repo.RegisterEvent<DoorCommandEvent>(); repo.RegisterEvent<PathfindingRequestEvent>(); repo.RegisterEvent<PathfindingResultEvent>(); repo.RegisterEvent<PathReplannedEvent>();
        repo.RegisterEvent<NavigationPathDetailsResponseEvent>(); repo.RegisterEvent<MoveCompletedEvent>(); repo.RegisterEvent<MoveStartedEvent>(); repo.RegisterEvent<MoveBlockedEvent>(); repo.RegisterEvent<WaypointReachedEvent>();
        repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1f });
        repo.RegisterManagedComponent<TerrainWorld>(); repo.SetSingletonManaged(w);
        repo.RegisterManagedComponent<INavmeshProvider>(); repo.SetSingletonManaged<INavmeshProvider>(nav);
        using var results = new Fdp.Core.Collections.NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Fdp.Core.Collections.Allocator.Persistent);
        repo.SetSingleton(new PathfindingBatchData { Results = results });
        using var pool = new CarKinem.Trajectory.TrajectoryPoolManager();
        var bridge = new Fdp.Toolkit.Navigation.Systems.NavigationIntentBridgeSystem(pool, null);
        var solver = new Fdp.Toolkit.Navigation.Systems.PathfindingSolverSystem(default, pool, nav, null);
        var response = new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathResponseSystem(new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathRegistry(pool));
        var spatial = new CarKinem.Systems.SpatialHashSystem();
        var walk = new CarKinem.Systems.CarKinematicsSystem(pool);
        var watch = new CarKinem.Systems.NavigationExecutionSystem();

        var start = At(w, 6000.43f, 3600.75f);
        var man = repo.CreateEntity();
        repo.AddComponent(man, new CarKinem.Core.VehicleState());
        repo.AddComponent(man, new SimTransform { Position = start, Rotation = Quaternion.Identity });
        repo.SetAuthority<SimTransform>(man, true);
        repo.AddComponent(man, new SimVelocity());
        // ⭐ a body in the collider grid, as a unit has: his own collider makes avoidance run (and clamp his speed), which is what arms the on-mesh guard
        repo.AddComponent(man, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.3f });
        repo.AddComponent(man, CarKinem.Core.VehiclePresets.GetPreset(CarKinem.Core.VehicleClass.Pedestrian));
        repo.AddComponent(man, new CarKinem.Core.NavState());
        repo.AddComponent(man, new NavigationIntent());
        repo.AddComponent(man, new NavigationStatus());
        repo.AddComponent(man, new global::CarKinem.Core.FrustrationTicks());

        const float Dt = 1f / 60f;
        var status = NavigationResult.InProgress;
        for (int i = 0; i < 60 * 240 && (i < 10 || status == NavigationResult.InProgress); i++)
        {
            repo.Tick();
            if (i == 0)   // as MoveToLocation writes it: to the surface, fast, no replan
                repo.SetComponent(man, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(7000, 4000, 0), ArrivalRadius = 5f,
                    IntentId = 1, TargetSpeed = 15f, LayerMask = Man, Flags = (byte)NavigationConstants.FlagDestinationOnSurface });
            bridge.Execute(repo, Dt); repo.Bus.SwapBuffers();
            solver.Execute(repo, Dt); repo.FlushCommandBuffers(); repo.Bus.SwapBuffers();
            response.Execute(repo, Dt); spatial.Execute(repo, Dt); walk.Execute(repo, Dt); watch.Execute(repo, Dt); repo.Bus.SwapBuffers();
            status = repo.GetComponent<NavigationStatus>(man).Result;
        }
        var at = repo.GetComponent<SimTransform>(man).Position;
        Assert.True(status == NavigationResult.Arrived, $"{status} at {at.X:0.00}, {at.Y:0.00}");
    }

    /// <summary>
    /// ⭐ <c>CE-5091</c> / <c>CE-5098</c> — <c>sparse-sea-mini</c> as ONE set with a layout: the format checks pass, the committed input set is what the generator writes,
    /// and it imports: the harbour inset and the 20 km outer, one sea (the island and the coast outside it, the island standing, the shoal at 3 m), the basin 15 m deep,
    /// the bluff on the coast. Input → local: + 10 000.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5098_TheSparseSeaMini_IsOneSet_AndImports()
    {
        using var env = new Env();
        string set = Path.Combine(env.Root, "sea-set");
        Assert.Empty(SparseSeaMiniSynth.Write(set, TextWriter.Null));
        var layout = InputSetReader.Open(set).Manifest.Layout!;
        Assert.Equal("harbour", Assert.Single(layout.Insets).Name);
        Assert.Equal((100d, 50d, 1d), (layout.RingM, layout.Outer.CellM, layout.Insets[0].CellM));
        string committed = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", SparseSeaMiniSynth.Name);
        foreach (string file in new[] { "manifest.json", "water/water.geojson", "outer/heights/heights.f32", "insets/harbour/heights/heights.f32" })
            Assert.True(File.ReadAllBytes(Path.Combine(set, file)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(committed, file))), $"the committed set's {file}");

        var importer = env.Importer();
        string folder = await importer.ImportAsync(committed, "sea-mini", false, null, default);
        var w = Env.Load(folder, "sea-mini");
        const float Half = (float)SparseSeaMiniSynth.Half;
        Assert.Equal(new Vector2(2 * Half), w.Outer!.Max - w.Outer.Min);
        Assert.Equal("harbour", Assert.Single(w.Insets).Name);
        var water = TerrainWater.Of(w);
        var island = new Vector2(Half, Half);
        Assert.False(water.Contains(island), "the island is land");
        Assert.InRange(w.GroundHeightAt(island.X, island.Y), (float)SparseSeaMiniSynth.IslandTop - 1f, (float)SparseSeaMiniSynth.IslandTop + 0.5f);
        Assert.InRange(water.DepthAt(w, new Vector2(Half, Half + (float)SparseSeaMiniSynth.ShoalCentre.Y)), 2.5f, 3.5f);
        Assert.InRange(water.DepthAt(w, new Vector2(Half, Half + 8100)), 14.5f, 15.5f);   // the harbour basin
        var bluff = new Vector2(Half + (float)SparseSeaMiniSynth.Bluff.X, Half + (float)SparseSeaMiniSynth.Bluff.Y);
        Assert.False(water.Contains(bluff));
        Assert.True(w.GroundHeightAt(bluff.X, bluff.Y) > 55f, $"the bluff {w.GroundHeightAt(bluff.X, bluff.Y):0.0}");
        Assert.InRange(importer.LastReport!.SeaIslands, 1, 3);   // the island (and the shore posts on the coast edge of the ring)

        // ⭐ CE-5098 (B7 ①) — the sea level is carried to the outer; loaded through the folder read, the navmesh bakes with the boats' layers on the inset only
        Assert.Equal(0f, w.Outer.SeaLevel);
        var sw = Stopwatch.StartNew();
        string def = Path.Combine(folder, "terrain.json");
        var loaded = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "sea-mini")!;
        long read = sw.ElapsedMilliseconds;
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache() };
        var nav = Assert.IsType<DomainNavmeshProvider>(factory.Build(loaded));
        long bake = sw.ElapsedMilliseconds - read;
        var grid = TerrainWaterGrid.Of(loaded);
        long gridMs = sw.ElapsedMilliseconds - read - bake;
        _out.WriteLine($"sparse-sea-mini: read {read} ms, navmesh {bake} ms, water grid {gridMs} ms; fine {factory.LastStats.Tiles} layer-tiles, "
                     + $"fine {factory.LastStats.Milliseconds} ms (gather {factory.LastStats.GatherMs} hash {factory.LastStats.HashMs} bake {factory.LastStats.BakeMs} thread-ms), outer {factory.LastOuterStats.Tiles} tiles {factory.LastOuterStats.Milliseconds} ms, boats {string.Join(", ", factory.LastWaterStats.Select(k => $"{k.Key} {k.Value.Visited} visited {k.Value.Milliseconds} ms"))}");
        var inset = Assert.Single(loaded.Insets);
        foreach (var (layer, st) in factory.LastWaterStats)
            Assert.True(st.Visited < 2 * ((inset.Max.X - inset.Min.X + 2 * RingM + 32) / factory.TileMetres) * ((inset.Max.Y - inset.Min.Y + 2 * RingM + 32) / factory.TileMetres),
                        $"{layer}: {st.Visited} tiles — the boats' layers are on the inset only");
        Assert.True(nav.IsWalkable(new Vector3(Half, Half + 8100, 0), (uint)NavLayerMask.Naval), "the harbour carries the boats' mesh");
        Assert.False(nav.IsWalkable(new Vector3(Half, Half - 5000, 0), (uint)NavLayerMask.Naval), "none out on the sea");
        var points = new System.Collections.Generic.List<Vector2>();
        Assert.True(WaterRoute.Plan(grid, new Vector2(Half, Half - 8000), new Vector2(Half + 6000, Half + 2000), 4f, 6f, new WaterRouteScratch(), points), "a route on the outer sea");

        // ⭐ CE-5102 (B7 ②) — a boat ordered from the harbour basin to 6 km out, and back: ONE path each way, through a water portal in the inset's ring
        Vector2 basin = new(Half, Half + 8100), out6 = new(Half, Half + 2000);
        foreach (var (from, to) in new[] { (basin, out6), (out6, basin) })
        {
            var path = Sail(loaded, nav, from, to);
            Assert.True(Vector2.Distance(new Vector2(path.Points[^1].X, path.Points[^1].Y), to) < 3f, $"{from} → {to} ends {path.Points[^1]}");
            Vector3? join = null;
            for (int i = 1; i < path.Points.Length; i++)
            {
                Assert.True(Vector3.Distance(path.Points[i - 1], path.Points[i]) < 20f, "one unbroken path");
                bool a = InRect(inset, path.Points[i - 1]), b = InRect(inset, path.Points[i]);
                if (a != b) { Assert.Null(join); join = path.Points[i]; }
            }
            Assert.NotNull(join);   // it leaves (or enters) the inset once
            _out.WriteLine($"sea-mini boat {from - new Vector2(Half)} → {to - new Vector2(Half)} (input): {path.Length:0} m, crosses the inset's edge at {join!.Value.X - Half:0},{join.Value.Y - Half:0}");
        }
    }

    private static bool InRect(TerrainInset s, Vector3 p) => p.X >= s.Min.X && p.X <= s.Max.X && p.Y >= s.Min.Y && p.Y <= s.Max.Y;

    // a small craft (8 m, 1.45 m draught) ordered from one point to another; the path its planner made
    private static Fdp.Toolkit.Motion.AirPath Sail(TerrainWorld world, INavmeshProvider navmesh, Vector2 from, Vector2 to)
    {
        using var repo = new EntityRepository();
        repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>(); repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        repo.RegisterComponent<NavigationIntent>(); repo.RegisterComponent<NavigationStatus>();
        repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        repo.SetSingletonManaged(world);
        repo.SetSingletonManaged(navmesh);
        var db = new Fdp.Toolkit.Tkb.TkbDatabase();
        var t = new Fdp.Interfaces.TkbTemplate("boat", 9127);
        t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre, Length = 8f, Width = 3f, Height = 2f });
        t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 12f, TurnRateDeg = 20f, AccelMps2 = 2f, DraughtM = 1.45f });
        db.Register(t);
        repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        repo.SetSingleton(new GlobalTime { TotalTime = 0 });
        var e = repo.CreateEntity();
        repo.AddComponent(e, new SimTransform { Position = new Vector3(from, 0f), Rotation = Quaternion.Identity });
        repo.AddComponent(e, new SimVelocity());
        repo.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
        repo.AddComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = new Vector3(to, 0f), IntentId = 7 });
        repo.AddComponent(e, new NavigationStatus());
        repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9127 });
        repo.SetAuthority<SimTransform>(e, true);
        new Fdp.Toolkit.Motion.NavalMotionSystem().Execute(repo, 1f / 30f);
        return ((Fdp.ModuleHost.Abstractions.ISimulationView)repo).GetManagedComponentRO<Fdp.Toolkit.Motion.AirPath>(e);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5095</c> / <c>CE-5096</c> — the steep store on land-mini: the ridge's 30° flanks are the vehicles' band, so the road over the PASS (and the narrow
    /// pass) gets a crossing link and a truck drives it ALONG THE ROAD; off the road no vehicle stands on a flank; a man walks both.
    /// 🔴 Red-proofs: the store not written; the crossing rule ignoring the steep band.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheRidge_IsCrossedByTrucksOnlyByItsRoads()
    {
        var (w, _, nav) = await Imported();
        const uint Man = (uint)NavLayerMask.Infantry, Truck = (uint)NavLayerMask.Vehicle;
        float rx = (float)(SparseLandMiniSynth.RidgeX + SparseLandMiniSynth.Half);   // the ridge's line, local
        var steep = w.Outer!.Steep!;
        int At1(float v) => (int)MathF.Floor((v - steep.Origin.X) / steep.CellSize);
        Assert.InRange(steep[At1(rx + 100), At1(5500)], 25, 35);   // a flank (30°)

        // the failing case: a truck from 6300 to 5800 goes through the pass, along the road
        Vector3 east = At(w, 6300, 4000), top = At(w, 5800, 4000);
        var path = new NavWaypoint[512];
        foreach (uint mask in new[] { Truck, Man })
        {
            Assert.True(nav.PathExists(east, top, mask), $"through the pass ({mask})");
            Assert.InRange(nav.PathCost(east, top, mask), 495f, 560f);
            int n = nav.PlanPath(east, top, path, mask);
            Assert.All(path.Take(n), p => Assert.InRange(p.Position.Y, 3985f, 4015f));
        }
        Vector3 flank = At(w, 5830, 4100);
        Assert.False(nav.IsWalkable(flank, Truck), "no vehicle on the flank off the road");
        Assert.True(nav.IsWalkable(flank, Man));

        // the narrow pass: a link on its road, a truck through it
        float y = (float)(SparseLandMiniSynth.NotchY + SparseLandMiniSynth.Half);
        Vector3 w2 = At(w, rx - 500, y), e2 = At(w, rx + 500, y);
        Assert.Contains(CrossingLinks.For(w, w.Outer!.Roads!, w.Outer.Bridges), c => c.Path.Any(p => MathF.Abs(p.Y - y) < 1f && MathF.Abs(p.X - rx) < 300f));
        foreach (uint mask in new[] { Truck, Man }) Assert.True(nav.PathExists(w2, e2, mask), $"the narrow pass ({mask})");
        Assert.InRange(nav.PathCost(w2, e2, Truck), 990f, 1080f);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5095</c> (§17 B4 ⑤'s gate) — the 12 m cliff: with the outer heights sampled at 10 m the store marks its cells over 46° and the outer mesh cuts them
    /// (the 20 m posts alone show 31°, which the committed set's 20 m source also does: the vehicles' band, a man walks it).
    /// 🔴 Red-proofs: the source read at the posts' resolution; the cut ignoring the store.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5095_TheCliff_IsMarkedAndCut_WhenTheSourceSeesIt()
    {
        using var env = new Env();
        string set = Path.Combine(env.Root, "set");
        Assert.Empty(SparseLandMiniSynth.Write(set, TextWriter.Null, outerSourceCellM: 10));
        string folder = await env.Importer().ImportAsync(set, "land-mini", false, null, default);
        Assert.True(File.Exists(Path.Combine(folder, "land-mini.outer.steep")));
        Assert.Contains("land-mini.outer.steep", File.ReadAllText(Path.Combine(folder, "land-mini.world.geojson")));
        var w = Env.Load(folder, "land-mini");
        var steep = w.Outer!.Steep!;
        // the cliff runs along y = CliffY, tapering over 200 m at both ends
        int row = (int)MathF.Floor(((float)(SparseLandMiniSynth.CliffY + SparseLandMiniSynth.Half) - 5f - steep.Origin.Y) / steep.CellSize);
        int cells = 0;
        for (float x = (float)(SparseLandMiniSynth.CliffMinX + SparseLandMiniSynth.Half) + 220f; x < SparseLandMiniSynth.CliffMaxX + SparseLandMiniSynth.Half - 220; x += 20f, cells++)
        {
            int c = (int)MathF.Floor((x - steep.Origin.X) / steep.CellSize);
            Assert.True(steep[c, row] > TerrainSteepGrid.InfantryCutDegrees, $"the cliff at x {x}: {steep[c, row]}°");
            Assert.True(TerrainWorldMesh.OuterCellCut(w, c, row), "cut");
        }
        Assert.True(cells > 60);
    }

    /// <summary>
    /// ⭐ B5 ④ on the imported land-mini — the hamlet's houses (outside every inset, so not written) arrive as a BUILT-UP area: a vehicle keeps to the hamlet's
    /// street, a man walks between the houses.
    /// 🔴 Red-proof: the importer writing no built-up areas.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5096_TheHamlet_IsBuiltUp_ItsStreetOpenToVehicles()
    {
        var (w, _, nav) = await Imported();
        Assert.InRange(w.Outer!.BuiltUp!.Count, 1, 4);
        float x = (float)(SparseLandMiniSynth.HamletX + SparseLandMiniSynth.Half), y = (float)(SparseLandMiniSynth.HamletY + SparseLandMiniSynth.Half);
        Assert.True(nav.IsWalkable(At(w, x, y), (uint)NavLayerMask.Vehicle), "the street");
        Assert.False(nav.IsWalkable(At(w, x + 35, y), (uint)NavLayerMask.Vehicle), "between the houses, no wheels");
        Assert.True(nav.IsWalkable(At(w, x + 35, y), (uint)NavLayerMask.Infantry), "a man may");
    }
}
