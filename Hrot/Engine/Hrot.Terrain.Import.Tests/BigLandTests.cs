using System.Numerics;
using Hrot.Terrain.InputSet;
using Hrot.Tools.TerrainSynth;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5500</c> (HANDOFF_Zones_To_Terrain_Big_Land_Preset; DESIGN_Sparse_Terrain_Build §6) — the 40 km sparse LAND preset <c>bigland</c>: three 2 × 2 km towns at
/// 1 m, ~6 km apart, joined by roads across a 20 m outer with one river and its bridge. The write rails always run; the IMPORT measurement (time, peak memory,
/// navmesh tiles) runs with <c>HROT_BIGLAND_MEASURE=1</c> — it does NOT gate on memory (R-5079: imports are not gated, the load is).
/// </summary>
public sealed class BigLandTests : IDisposable
{
    private readonly ITestOutputHelper _out;
    private readonly Env _env = new();
    public BigLandTests(ITestOutputHelper output) => _out = output;
    public void Dispose() => _env.Dispose();

    /// <summary>The set is ONE sparse layout set (schemaVersion 2): a 40 km outer at 20 m and one 2 × 2 km inset at 1 m per town, each town's square inside its own
    /// inset and clear of every house; and the same build writes the same bytes (the manifest carries every file's sha256).
    /// 🔴 Red-proof: a town moved off its inset's centre ⇒ red.</summary>
    [Fact]
    public void CE5500_BigLand_IsOneSparseLayoutSet_ThreeTownsAboutSixKilometresApart_AndDeterministic()
    {
        string a = Path.Combine(_env.Root, "a"), b = Path.Combine(_env.Root, "b");
        BigLandSynth.Write(a, TextWriter.Null);
        BigLandSynth.Write(b, TextWriter.Null);
        Assert.Equal(File.ReadAllBytes(Path.Combine(a, InputSetLayout.Manifest)), File.ReadAllBytes(Path.Combine(b, InputSetLayout.Manifest)));

        var m = InputSetReader.Open(a).Manifest;
        Assert.Equal(2, m.SchemaVersion);
        var layout = m.Layout!;
        Assert.Equal((-20000d, -20000d, 20000d, 20000d, 20d), (layout.Outer.MinX, layout.Outer.MinY, layout.Outer.MaxX, layout.Outer.MaxY, layout.Outer.CellM));
        Assert.Equal(BigLandSynth.Towns.Length, layout.Insets.Count);
        var houses = InputSetReader.Open(a).ReadBuildings();
        Assert.True(houses.Count > 1000, $"{houses.Count} houses");
        for (int i = 0; i < BigLandSynth.Towns.Length; i++)
        {
            var (name, x, y) = BigLandSynth.Towns[i];
            var inset = layout.Insets.Single(s => s.Name == name);
            Assert.Equal((2000d, 2000d, 1d), (inset.MaxX - inset.MinX, inset.MaxY - inset.MinY, inset.CellM));
            Assert.Equal((x, y), ((inset.MinX + inset.MaxX) / 2, (inset.MinY + inset.MaxY) / 2));   // the square is the inset's centre
            Assert.DoesNotContain(houses, h => h.Footprint.Any(p => Math.Abs(p.X - x) < 30 && Math.Abs(p.Y - y) < 30));   // the square is open
            if (i > 0)
            {
                var (_, px, py) = BigLandSynth.Towns[i - 1];
                double d = Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                Assert.InRange(d, 5500, 7500);
            }
        }
    }

    /// <summary>The import measurement (opt-in): time, peak memory, navmesh tiles — printed, never gated (R-5079).</summary>
    [Fact]
    public async System.Threading.Tasks.Task CE5500_BigLand_Import_Measurement()
    {
        if (Environment.GetEnvironmentVariable("HROT_BIGLAND_MEASURE") != "1") return;
        string set = Path.Combine(_env.Root, "set");
        BigLandSynth.Write(set, TextWriter.Null);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var proc = System.Diagnostics.Process.GetCurrentProcess(); proc.Refresh();
        long peak0 = proc.PeakWorkingSet64;
        var importer = new TerrainImporter(_env.Terrains, _env.Scenarios) { NavmeshPrefill = new NavmeshPrefill() };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        string folder = await importer.ImportAsync(set, "bigland", false, null, default);
        sw.Stop(); proc.Refresh();
        var r = importer.LastReport!;
        _out.WriteLine(FormattableString.Invariant($"bigland import: {sw.Elapsed.TotalSeconds:0.0} s; peak working set {proc.PeakWorkingSet64 / 1048576.0:0} MB (before {peak0 / 1048576.0:0} MB); navmesh {r.NavmeshTiles} tiles, {r.NavmeshBaked} baked, {r.NavmeshBytes / 1e6:0.0} MB"));
        var text = new StringWriter(); r.WriteTo(text); _out.WriteLine(text.ToString());
        Assert.True(File.Exists(Path.Combine(folder, "terrain.json")));
    }
}
