using System.Numerics;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Navigation.Recast;
using Hrot.Terrain.InputSet;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ zones → terrain handoff item 1 (NOTE_Zones_To_Terrain_Warm_Load_And_Shipped_Suite; DESIGN_Sparse_Terrain_Build §20 "Fine soup speed") — a WARM navmesh load
/// (every tile in the cache) on the COMMITTED <c>sparse-land-mini</c> set: what it still costs to key every tile. The measurement instrument (committed, CLAUDE.md
/// "commit the instrument"): run with <c>HROT_WARM_PROBE=1</c>, read the output.
/// </summary>
public sealed class WarmNavmeshLoadTests
{
    private readonly ITestOutputHelper _out;
    public WarmNavmeshLoadTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public async System.Threading.Tasks.Task WarmLoad_LandMini_Probe()
    {
        if (Environment.GetEnvironmentVariable("HROT_WARM_PROBE") != "1") return;
        using var env = new Env();
        string set = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", "sparse-land-mini");
        string def = Path.Combine(await env.Importer().ImportAsync(set, "land-mini", false, null, default), "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "land-mini")!;
        var cache = new NavTileCache();
        var cold = new RecastNavmeshFactory { TileCache = cache };
        cold.Build(w);
        Report("cold", cold.LastStats, 0);
        // where a warm load's bytes go: the gather alone, then the cache reads alone (each over the same tiles the bake visits)
        var src = new TerrainTileTriangles(w);
        var fv = new List<float>(); var fi = new List<int>();
        float tm = cold.LastStats.Tiles > 0 ? 24f : 24f, mg = 3f;
        long gb0 = GC.GetTotalAllocatedBytes(true); int tiles = 0, tris = 0;
        foreach (var (x0, z0, x1, z1) in src.Regions ?? new List<(float, float, float, float)>())
            for (float x = MathF.Floor(x0 / tm) * tm; x < x1; x += tm)
                for (float z = MathF.Floor(z0 / tm) * tm; z < z1; z += tm)
                { fv.Clear(); fi.Clear(); src.Gather(x - mg, z - mg, x + tm + mg, z + tm + mg, fv, fi); tiles++; tris += fi.Count / 3; }
        _out.WriteLine(FormattableString.Invariant($"gather alone: {tiles} region-tiles, {tris} triangles, alloc {(GC.GetTotalAllocatedBytes(true) - gb0) / 1048576.0:0} MB"));
        for (int run = 1; run <= 3; run++)
        {
            var warm = new RecastNavmeshFactory { TileCache = cache };
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
            long a0 = GC.GetTotalAllocatedBytes(true); int g0 = GC.CollectionCount(0), g2 = GC.CollectionCount(2);
            warm.Build(w);
            long bytes = GC.GetTotalAllocatedBytes(true) - a0;
            Report($"warm {run}", warm.LastStats, bytes);
            _out.WriteLine($"   gen0 GCs {GC.CollectionCount(0) - g0}, gen2 {GC.CollectionCount(2) - g2}");
        }
    }

    private void Report(string what, RecastNavmeshBaker.BakeStats s, long bytes)
        => _out.WriteLine(FormattableString.Invariant(
            $"{what}: {s.Milliseconds} ms wall; tiles {s.Tiles} (fine {s.FineTiles}), baked {s.Baked}, cache {s.FromCache}, gathered {s.Gathered}; thread-ms gather {s.GatherMs}, hash {s.HashMs}, cache {s.CacheMs}, bake {s.BakeMs}; parallel {s.ParallelMs} ms; alloc {bytes / 1048576.0:0} MB"));
}
