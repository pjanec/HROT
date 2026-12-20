using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Hrot.Tools.IgExport.Tests;

/// <summary>
/// CE-11121 (R-11026) — the executable <c>hrot-ig-export</c>, run as a process on the REAL terrains: <c>panels</c> and <c>roads</c> write exactly the bytes the two retired tools wrote (hashes captured from
/// <c>hrot-building-panels</c> / <c>hrot-roadscene</c> on city-battle BEFORE they were deleted), <c>ground</c> writes a core at 1 m whose every post is the world's own ground and is byte-identical on a second run,
/// <c>all</c> writes the three into one folder, and no argument or an unknown verb exits 1 with the usage on stderr.
/// </summary>
public class IgExportToolTests
{
    private static string Root => ContentLayout.TryFindSourceTree(AppContext.BaseDirectory)!;
    private static string Terrain(string name) => Path.Combine(ContentLayout.TerrainAssets(Root), name);
    /// <summary>The built tool beside this test project (the same configuration and framework folder): its own bin has the runtimeconfig <c>dotnet &lt;dll&gt;</c> needs, which a project reference does not copy.</summary>
    private static string Dll => Path.Combine(AppContext.BaseDirectory.Replace("Hrot.Tools.IgExport.Tests", "Hrot.Tools.IgExport", StringComparison.Ordinal), "hrot-ig-export.dll");

    private static (int Exit, string Out, string Err) Run(params string[] args)
    {
        var psi = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
        psi.ArgumentList.Add(Dll);
        foreach (string a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        string output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output, err.Result);
    }

    private static string Fresh(string tag) { string d = Path.Combine(Path.GetTempPath(), "igexport-" + tag + "-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }

    private static string Hex(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();

    /// <summary>One digest over a folder: each file's name and content hash, names in ordinal order (the digest the baseline was taken with).</summary>
    private static string FolderDigest(string dir)
    {
        var sb = new StringBuilder();
        foreach (string f in Directory.GetFiles(dir).Select(Path.GetFileName).OfType<string>().OrderBy(n => n, StringComparer.Ordinal))
            sb.Append(f).Append('\n').Append(Hex(File.ReadAllBytes(Path.Combine(dir, f)))).Append('\n');
        return Hex(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    [Fact]
    public void Panels_AndRoads_WriteTheBytesTheRetiredToolsWrote()
    {
        string o = Fresh("p");
        try
        {
            var p = Run("panels", Terrain("city-battle"), Path.Combine(o, "panels.json"));
            Assert.Equal(0, p.Exit);
            Assert.Equal("1a8c26d61f1d8128f45903f3cda8b00fdf72d9983164c46e98c2f9967cd73d71", Hex(File.ReadAllBytes(Path.Combine(o, "panels.json"))));   // ⭐ CE-3708 — the retired hrot-building-panels bytes (4c8c0d40…f850) + each panel's "material" and each building's "walkables": stripping exactly those two fields gives the old hash back (measured 2026-12-20), so the change is purely additive
            var r = Run("roads", Terrain("city-battle"), Path.Combine(o, "roads"));
            Assert.Equal(0, r.Exit);
            Assert.Equal(22, Directory.GetFiles(Path.Combine(o, "roads")).Length);
            Assert.Equal("722ba62fafeea1b7806df70a9af08054e4179da0c11f4feaa7c0736a56d7f20d", FolderDigest(Path.Combine(o, "roads")));   // hrot-roadscene, city-battle
        }
        finally { Directory.Delete(o, true); }
    }

    [Fact]
    public void Ground_OnBasicDesert_WritesA1mCore_EveryPostTheWorldsGround_AndTwoRunsAreIdentical()
    {
        string a = Fresh("ga"), b = Fresh("gb");
        try
        {
            Assert.Equal(0, Run("ground", Terrain("basic-desert"), a, "--band-extent", "800").Exit);
            Assert.Equal(0, Run("ground", Terrain("basic-desert"), b, "--band-extent", "800").Exit);
            foreach (string f in new[] { "core.heights", "band.heights", "ground.json" })
                Assert.Equal(File.ReadAllBytes(Path.Combine(a, f)), File.ReadAllBytes(Path.Combine(b, f)));
            string def = Path.Combine(Terrain("basic-desert"), "terrain.json");
            var definition = TerrainFolderWorld.ReadDefinition(def);
            var world = TerrainFolderWorld.ReadWorld(def, definition, definition.Name)!;
            using var fs = File.OpenRead(Path.Combine(a, "core.heights"));
            var core = TerrainHeightTiles.Read(fs, "core", out var origin, out float cell);
            Assert.Equal(1f, cell);   // the core is 1 m (basic-desert is stored at 1 m since CE-11123)
            int bad = 0;
            for (int r = 0; r < core.Rows; r++)
                for (int c = 0; c < core.Cols; c++)
                    if (core[c, r] != world.GroundHeightAt(origin.X + c * cell, origin.Y + r * cell)) bad++;
            Assert.Equal(0, bad);
            Assert.Contains("\"cell\": 1", File.ReadAllText(Path.Combine(a, "ground.json")));
        }
        finally { Directory.Delete(a, true); Directory.Delete(b, true); }
    }

    /// <summary>The band is the ground a NODE draws: the SUMO net attaches its own ground beyond the terrain, so `ground` prepares the net first and `all` (panels, roads, ground in one process) writes the same bytes as `ground` alone. 🔴 Mutation: `ground` without the prepare ⇒ the band differs on city-battle.</summary>
    [Fact]
    public void Ground_OnATerrainWithANet_IsTheSameAlone_AndInsideAll()
    {
        string a = Fresh("gn"), b = Fresh("all2");
        try
        {
            Assert.Equal(0, Run("ground", Terrain("city-battle"), a).Exit);
            Assert.Equal(0, Run("all", Terrain("city-battle"), b).Exit);
            foreach (string f in new[] { "core.heights", "band.heights", "ground.json" })
                Assert.Equal(File.ReadAllBytes(Path.Combine(a, f)), File.ReadAllBytes(Path.Combine(b, "ground", f)));
            Assert.Contains("\"beyond\": \"sumo-field\"", File.ReadAllText(Path.Combine(a, "ground.json")));
            Assert.Equal(22, Directory.GetFiles(Path.Combine(b, "roads")).Length);
        }
        finally { Directory.Delete(a, true); Directory.Delete(b, true); }
    }

    /// <summary>CE-11122 (R-11028) — a base terrain's own foxhole is carved when it loads, so `ground` exports the carved ground (the core's post at the hole's centre is ground - depth), the same ground a node stands on.</summary>
    [Fact]
    public void Ground_OfATerrainWithItsOwnFoxhole_ExportsTheCarvedGround()
    {
        string t = Fresh("fox"), o = Fresh("foxout");
        try
        {
            File.WriteAllText(Path.Combine(t, "terrain.json"), "{\"schemaVersion\":2,\"origin\":{\"lat\":52.52,\"lon\":13.405,\"alt\":0.0},\"name\":\"fox\",\"world\":\"fox.world.geojson\"}");
            File.WriteAllText(Path.Combine(t, "fox.world.geojson"),
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,40,40],\"groundZ\":5},\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"ground\",\"mode\":\"lower\",\"value\":1.5},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[18,18],[22,18],[22,22],[18,22],[18,18]]]}}]}");
            Assert.Equal(0, Run("ground", t, o).Exit);
            using var fs = File.OpenRead(Path.Combine(o, "core.heights"));
            var core = TerrainHeightTiles.Read(fs, "core", out _, out float cell);
            Assert.Equal(1f, cell);
            Assert.Equal(5f - 1.5f, core[20, 20], 3);
            Assert.Equal(5f, core[3, 3], 3);
        }
        finally { Directory.Delete(t, true); Directory.Delete(o, true); }
    }

    /// <summary>
    /// ⭐ CE-13041 (U-30) — a base terrain that DECLARES a trench (hrot.features, CE-13038) exports its DERIVED parts: `parts` writes the trench's board pieces (material
    /// <c>boards</c>, their corners 1.5 m under the natural ground) — the list a live image generator receives (ScenarioTerrain.PartsOf) — and `all` writes the same file.
    /// 🔴 Red-proof: `all` not calling PartsVerb ⇒ no parts.json.
    /// </summary>
    [Fact]
    public void Parts_OfATerrainWithItsOwnTrench_ExportsTheBoards_AloneAndInsideAll()
    {
        string t = Fresh("trench"), o = Fresh("trenchout");
        try
        {
            File.WriteAllText(Path.Combine(t, "terrain.json"), "{\"schemaVersion\":2,\"origin\":{\"lat\":52.52,\"lon\":13.405,\"alt\":0.0},\"name\":\"tr\",\"world\":\"tr.world.geojson\"}");
            File.WriteAllText(Path.Combine(t, "tr.world.geojson"),
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,80,80],\"groundZ\":5,\"features\":[{\"key\":\"tr\",\"kind\":\"ground\",\"template\":\"ditch\",\"points\":[[20,40],[40,40]]}]},\"features\":[]}");
            string alone = Path.Combine(o, "parts.json");
            Assert.Equal(0, Run("parts", t, alone).Exit);
            using (var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(alone)))
            {
                var boards = doc.RootElement.GetProperty("parts").EnumerateArray().Where(p => p.GetProperty("material").GetString() == "boards").ToList();
                Assert.NotEmpty(boards);
                Assert.All(boards, b => Assert.All(b.GetProperty("points").EnumerateArray(), q => Assert.Equal(5.0 - 1.5, q[2].GetDouble(), 2)));
            }
            string all = Path.Combine(o, "all");
            Assert.Equal(0, Run("all", t, all).Exit);
            Assert.Equal(File.ReadAllText(alone), File.ReadAllText(Path.Combine(all, "parts.json")));
        }
        finally { Directory.Delete(t, true); Directory.Delete(o, true); }
    }

    [Fact]
    public void All_WritesPanels_Roads_AndGround_IntoOneFolder_AndASkipsRoadsWhenThereIsNoNet()
    {
        string o = Fresh("all");
        try
        {
            var r = Run("all", Terrain("basic-desert"), o, "");
            Assert.NotEqual(0, r.Exit);   // all takes no options: the extra argument is a usage error
            var ok = Run("all", Terrain("basic-desert"), o);
            Assert.Equal(0, ok.Exit);
            Assert.True(File.Exists(Path.Combine(o, "panels.json")));
            Assert.True(File.Exists(Path.Combine(o, "ground", "core.heights")) && File.Exists(Path.Combine(o, "ground", "band.heights")) && File.Exists(Path.Combine(o, "ground", "ground.json")));
            Assert.Contains("no SUMO net", ok.Out);   // basic-desert declares no SUMO net: no road tiles, not a failure
        }
        finally { Directory.Delete(o, true); }
    }

    [Theory]
    [InlineData]
    [InlineData("frobnicate", "x", "y")]
    [InlineData("panels")]
    [InlineData("ground", "x")]
    public void NoArgumentsAnUnknownVerbOrAMissingArgument_ExitOne_WithTheUsageOnStderr(params string[] args)
    {
        var r = Run(args);
        Assert.Equal(1, r.Exit);
        Assert.Contains("usage", r.Err);
        Assert.Equal(string.Empty, r.Out);
    }
}
