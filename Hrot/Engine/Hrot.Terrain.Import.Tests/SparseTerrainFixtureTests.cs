using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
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
            Assert.False(provider.IsWalkable(new Vector3(0f, -2000f, SparseLandMiniSynth.Height(0, -2000))), "the outer is the coarse bake's (B5): no fine mesh there");
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    /// <summary>
    /// ⭐ CE-5095 (B4 ①) — the generated land-mini SET (one set with a layout) passes the input-set checks, and the importer refuses it LOUDLY, naming the missing
    /// step, until B4 ③ — never a crash on its absent top-level heights. 🔴 Red-proof: no refusal ⇒ a file-not-found deep in a stage.
    /// </summary>
    [Fact]
    public async System.Threading.Tasks.Task ALayoutSet_IsRefusedByTheImporter_NamingTheMissingStep()
    {
        string root = Path.Combine(Path.GetTempPath(), "sparse-set-" + Guid.NewGuid().ToString("N"));
        try
        {
            string set = Path.Combine(root, "set");
            SparseLandMiniSynth.Write(set, TextWriter.Null);
            Assert.Empty(Hrot.Terrain.InputSet.InputSetChecks.Check(set));
            var imp = new TerrainImporter(Path.Combine(root, "terrains"));
            var e = await Assert.ThrowsAsync<NotSupportedException>(() => imp.ImportAsync(set, "land-mini", false, null, default));
            Assert.Contains("B4 step 3", e.Message);
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }
}
