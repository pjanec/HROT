using System.Globalization;
using Hrot.Terrain.InputSet;
using Hrot.Tools.TerrainOsm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

public class CliTests
{
    private static string Bbox => string.Create(CultureInfo.InvariantCulture, $"{Fx.Box.South},{Fx.Box.West},{Fx.Box.North},{Fx.Box.East}");

    private static async Task<(int Code, string Out, string Err)> Run(params string[] args)
    {
        var o = new StringWriter(); var e = new StringWriter();
        int code = await OsmCli.RunAsync(args, o, e, default);
        return (code, o.ToString(), e.ToString());
    }

    // as Run, over the offline DEM and road builder (no network, no netconvert); the OSM source and cache stay the CLI's
    private static async Task<(int Code, string Out, string Err)> RunOffline(params string[] args)
    {
        var o = new StringWriter(); var e = new StringWriter();
        int code = await OsmCli.RunAsync(args, o, e, default, (osm, _, cache) => Fx.Pipeline(FuncDem.EastSlope(), new TestRoads(), cache, source: osm));
        return (code, o.ToString(), e.ToString());
    }

    // LayoutWriteTests' inset over the town's west half, and one 150 m east of it
    private const double MidLat = 49.02288677, Lat = 1 / 111194.0, Lon = 1 / 72990.0;
    private static string Inset(string name, double west, double east) => name + ":" + string.Create(CultureInfo.InvariantCulture,
        $"{MidLat - 100 * Lat},{15.0 + west * Lon},{MidLat + 100 * Lat},{15.0 + east * Lon}");

    [Fact]
    public async Task AnInset_WritesALayoutSet_AtTheCoarseCell()
    {
        using var tmp = new TempDir();
        var r = await RunOffline("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--inset", Inset("west", -150, 0), "--coarse-cell", "10", "--out", tmp.Combine("set"));
        Assert.True(r.Code == 0, r.Err);
        var layout = InputSetReader.Open(tmp.Combine("set")).Manifest.Layout!;
        Assert.Equal("west", Assert.Single(layout.Insets).Name);
        Assert.Equal(10, layout.Outer.CellM);
    }

    [Fact]
    public async Task TwoInsetsTooClose_AreAnError_NamingTheInset_AndNothingIsWritten()
    {
        using var tmp = new TempDir();
        var r = await RunOffline("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath,
            "--inset", Inset("west", -180, -100), "--inset", Inset("east", 50, 120), "--out", tmp.Combine("set"));
        Assert.Equal(2, r.Code);
        Assert.Contains("ERROR east: ", r.Err);
        Assert.Contains("needs 200 m", r.Err);
        Assert.False(Directory.Exists(tmp.Combine("set")));
        Assert.DoesNotContain("enterable buildings", r.Out);   // refused before the download
    }

    [Fact]
    public async Task AnInsetNameThatIsNoFolderName_IsAnError_Exit2()
    {
        using var tmp = new TempDir();
        var r = await RunOffline("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--inset", Inset("../west", -150, 0), "--out", tmp.Combine("set"));
        Assert.Equal(2, r.Code);
        Assert.Contains("ERROR ../west: the name must be a folder name", r.Err);
        Assert.False(Directory.Exists(tmp.Combine("set")));
    }

    [Theory]
    [InlineData("west")]
    [InlineData("west:1,2,3")]
    [InlineData(":49.0,15.0,49.1,15.1")]
    [InlineData("west:a,b,c,d")]
    public async Task AMalformedInset_PrintsTheUsage_Exit2(string inset)
    {
        var r = await Run("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--preview-only", "--inset", inset);
        Assert.Equal(2, r.Code); Assert.Contains("--inset must be", r.Err); Assert.Contains("usage:", r.Err);
    }

    [Fact]
    public async Task TheCoarseCell_Is10Or20Or50_AndOnlyWithInsets()
    {
        var bad = await Run("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--preview-only", "--inset", Inset("west", -150, 0), "--coarse-cell", "30");
        Assert.Equal(2, bad.Code); Assert.Contains("10, 20 or 50", bad.Err);
        var alone = await Run("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--preview-only", "--coarse-cell", "20");
        Assert.Equal(2, alone.Code); Assert.Contains("needs at least one --inset", alone.Err);
    }

    /// <summary>A box over 6 × 6 km is a NOTE, not a refusal (R-5082): the run goes on to the data (here a missing file, exit 1).</summary>
    [Fact]
    public async Task ABoxOverTheRecommendation_IsANote_AndGoesOn()
    {
        var r = await Run("--bbox", "49.0,15.0,49.063,15.04", "--name", "x", "--osm-file", "/nonexistent/none.osm", "--preview-only");
        Assert.Contains("NOTE over 6 × 6 km at 1 m", r.Out);
        Assert.Equal(1, r.Code); Assert.Contains("none.osm", r.Err);
    }

    /// <summary>R-4221 — the estimate line under a comma culture still has decimal points.</summary>
    [Fact]
    public async Task TheEstimate_HasNoDecimalComma_UnderCsCz()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
            Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);   // else this rail is blind
            var r = await Run("--bbox", Bbox, "--name", "x", "--osm-file", Fx.FixturePath, "--preview-only", "--inset", Inset("west", -150, 0));
            Assert.True(r.Code == 0, r.Err);
            string line = Assert.Single(r.Out.Split('\n'), l => l.StartsWith("estimate:", StringComparison.Ordinal)).Trim();
            Assert.Matches(@"1 m ground 0\.\d\d km², coarse 0\.\d\d km²", line);
            Assert.DoesNotMatch(@"\d,\d", line);
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public async Task PreviewOnly_RunsOffline_FromAnOsmFile_AndNeedsNoDemNoNetconvert()
    {
        var (code, o, e) = await Run("--bbox", Bbox, "--name", "fixture", "--osm-file", Fx.FixturePath, "--preview-only");
        Assert.Equal(0, code); Assert.Equal("", e);
        Assert.Contains("enterable buildings 11", o);
        Assert.Contains("budget: Ok", o);
        Assert.Contains("© OpenStreetMap contributors · Copernicus DEM GLO-30", o);
        Assert.Contains("SOLID", o);
    }

    [Fact]
    public async Task MissingOrBadArguments_PrintTheUsage_Exit2()
    {
        var r = await Run("--name", "x");
        Assert.Equal(2, r.Code); Assert.Contains("--bbox is required", r.Err); Assert.Contains("usage:", r.Err);
        Assert.Equal(2, (await Run("--bbox", "1,2,3", "--name", "x")).Code);
        Assert.Equal(2, (await Run("--bbox", Bbox, "--name", "x", "--frobnicate")).Code);
        var big = await Run("--bbox", "49.0,15.0,49.1,15.1", "--name", "x");
        Assert.Equal(2, big.Code); Assert.Contains("M posts", big.Err);   // ⭐ R-5082: refused for the grid (≈ 11 × 7 km at 1 m), not for the 6 km recommendation
    }

    [Fact]
    public async Task AMissingOsmFile_FailsWithItsMessage()
    {
        var r = await Run("--bbox", Bbox, "--name", "x", "--osm-file", "/nonexistent/none.osm", "--preview-only");
        Assert.Equal(1, r.Code); Assert.Contains("none.osm", r.Err);
    }

    [Fact]
    public void TheDefaultOutput_IsTerrainInputSlashName()
    {
        var a = OsmCli.Parse(new[] { "--bbox", Bbox, "--name", "alpha" });
        Assert.Equal(Path.Combine("terrain-input", "alpha"), a.Out);
        Assert.False(a.PreviewOnly);
    }
}
