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

/// <summary>
/// ⭐ aero's NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness (CE-5060 follow-up) — where a first-use import of <c>airfield</c> goes SILENT: the import's own
/// progress reports, then the navmesh prefill's steps timed one by one (read the world, the factory's setup before its first tile, the tiles). Run with
/// <c>HROT_IMPORT_PROBE=1</c>. The harness voids a load that reports nothing for 30 s.
/// </summary>
public sealed class ImportSilenceProbeTests
{
    private readonly ITestOutputHelper _out;
    public ImportSilenceProbeTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public async System.Threading.Tasks.Task Import_Airfield_LongestSilence_Probe()
    {
        if (Environment.GetEnvironmentVariable("HROT_IMPORT_PROBE") != "1") return;
        using var env = new Env();
        string set = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", Environment.GetEnvironmentVariable("HROT_IMPORT_PROBE_SET") ?? "airfield");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        double last = 0, worst = 0; string worstAt = "";
        var log = new System.Collections.Generic.List<string>();
        void Mark(string what)
        {
            double now = sw.Elapsed.TotalSeconds;
            if (now - last > worst) { worst = now - last; worstAt = what; }
            if (now - last > 1) log.Add(FormattableString.Invariant($"{now,7:0.0} s (+{now - last:0.0}) {what}"));
            last = now;
        }
        var progress = new Sync(p => Mark($"{p.Stage} {p.Fraction:0.000}"));
        string folder = await env.Importer().ImportAsync(set, "probe", false, progress, default);
        Mark("import done (no prefill)");
        // the prefill, step by step (NavmeshPrefill.Bake's own steps)
        string def = Path.Combine(folder, "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "probe")!;
        Mark("prefill: world read");
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache(), Progress = (done, total) => { lock (log) Mark($"navmesh {done}/{total}"); } };
        factory.Build(w);
        Mark("prefill: built");
        foreach (var l in log) _out.WriteLine(l);
        _out.WriteLine(FormattableString.Invariant($"LONGEST SILENCE {worst:0.0} s, ending at: {worstAt}"));
    }

    private sealed class Sync : IProgress<ImportProgress>
    {
        private readonly Action<ImportProgress> _a;
        public Sync(Action<ImportProgress> a) => _a = a;
        public void Report(ImportProgress value) { lock (this) _a(value); }
    }
}

/// <summary>⭐ the same, as a LOAD sees it: the ambient progress a node sets, the production importer and its <c>LoadDetailProgress</c>; another thread polls
/// <see cref="Fdp.Core.LoadProgress.Detail"/> as the stall check does. Run with <c>HROT_IMPORT_PROBE=1</c>.</summary>
public sealed class ImportSilenceAsALoadProbeTests
{
    private readonly ITestOutputHelper _out;
    public ImportSilenceAsALoadProbeTests(ITestOutputHelper output) => _out = output;

    [Fact]
    public async System.Threading.Tasks.Task Import_Airfield_AsALoadSeesIt_Probe()
    {
        if (Environment.GetEnvironmentVariable("HROT_IMPORT_PROBE") != "1") return;
        using var env = new Env();
        string set = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", Environment.GetEnvironmentVariable("HROT_IMPORT_PROBE_SET") ?? "airfield");
        var lp = Fdp.Core.LoadProgress.For(new object());
        string? seen = null; double seenAt = 0, worst = 0; string worstText = "";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var stop = new CancellationTokenSource();
        // ⭐ two watchers: a DEDICATED thread (what the detail really does) and a thread-POOL loop (what pool work — a heartbeat, a timer — gets to see)
        double poolWorst = 0; string poolText = "";
        var pool = System.Threading.Tasks.Task.Run(async () =>
        {
            string? ps = null; double pa = 0;
            while (!stop.IsCancellationRequested)
            {
                string? d = lp.Detail; double now = sw.Elapsed.TotalSeconds;
                if (!string.Equals(d, ps, StringComparison.Ordinal)) { if (now - pa > poolWorst) { poolWorst = now - pa; poolText = ps ?? "(none)"; } ps = d; pa = now; }
                await System.Threading.Tasks.Task.Delay(100);
            }
        });
        var poll = new Thread(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                string? d = lp.Detail; double now = sw.Elapsed.TotalSeconds;
                if (!string.Equals(d, seen, StringComparison.Ordinal))
                {
                    if (now - seenAt > worst) { worst = now - seenAt; worstText = seen ?? "(none)"; }
                    if (now - seenAt > 2) _out.WriteLine(FormattableString.Invariant($"{now,7:0.0} s (+{now - seenAt:0.0}) after '{seen}' → '{d}'"));
                    seen = d; seenAt = now;
                }
                Thread.Sleep(100);
            }
        }) { IsBackground = true };
        poll.Start();
        Fdp.Core.LoadProgress.Current = lp;
        var importer = SourceImport.DefaultImporter(env.Terrains);
        await System.Threading.Tasks.Task.Run(async () => await importer.ImportAsync(set, "probe", false, new SourceImport.LoadDetailProgress(), default));
        Fdp.Core.LoadProgress.Current = null;
        double end = sw.Elapsed.TotalSeconds;
        stop.Cancel(); poll.Join(); await pool;
        _out.WriteLine(FormattableString.Invariant($"thread-POOL watcher: longest unchanged {poolWorst:0.0} s, showing '{poolText}'"));
        if (end - seenAt > worst) { worst = end - seenAt; worstText = seen ?? "(none)"; }
        _out.WriteLine(FormattableString.Invariant($"done at {end:0.0} s; LONGEST UNCHANGED DETAIL {worst:0.0} s, showing '{worstText}'"));
    }
}
