using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

/// <summary>
/// ⭐ <c>CE-5516</c> (DESIGN_Terrain_From_OSM §15.3) — the pipeline writes an <see cref="OsmArea"/>: one box alone is TODAY'S dense set, byte for byte; with insets ONE layout
/// set (schemaVersion 2) — the coarse heights, each inset's 1 m heights with its ring, buildings only inside the insets (R-5083), the rest whole; a HARD problem is refused
/// before anything is downloaded. Offline: the synthetic-town fixture (≈ 600 × 500 m) with one 150 × 200 m inset over its west half.
/// </summary>
public sealed class LayoutWriteTests
{
    private const double MidLat = 49.02288677, Lat = 1 / 111194.0, Lon = 1 / 72990.0;   // degrees per metre here
    private static readonly OsmInsetBox Centre = new("west", new GeoBox(MidLat - 100 * Lat, 15.0 - 150 * Lon, MidLat + 100 * Lat, 15.0));   // the town's west half: the terraces in, the east (x 22…298 m) out
    private static OsmArea Area(double cell = 20) => new(Fx.Box, new[] { Centre }, cell);

    /// <summary>One box alone is today's set: the same files, the same bytes, no layout.</summary>
    [Fact]
    public async Task OneBoxAlone_IsTodaysDenseSet_ByteForByte()
    {
        using var tmp = new TempDir();
        var p = Fx.Pipeline(FuncDem.EastSlope(), new TestRoads(), new DownloadCache(tmp.Combine("cache")));
        string a = await p.WriteInputSetAsync(Fx.Box, Fx.Options, tmp.Combine("a"), null, default);
        string b = await ((IOsmTerrainPipeline)p).WriteInputSetAsync(OsmArea.Dense(Fx.Box), Fx.Options, tmp.Combine("b"), null, default);
        Assert.Null(InputSetReader.Open(b).Manifest.Layout);
        foreach (var f in new[] { InputSetLayout.Buildings, InputSetLayout.Trees, InputSetLayout.HeightsF32 })
            Assert.Equal(File.ReadAllBytes(Path.Combine(a, f)), File.ReadAllBytes(Path.Combine(b, f)));
    }

    /// <summary>An area with an inset writes ONE layout set that passes the format's checks: the outer at its cell over the whole box, the inset at 1 m over its box ⊕ the
    /// 100 m ring, buildings only inside the inset, the roads net over the whole area. 🔒 R-5083. 🔴 Red-proof: keep every building (drop the inset filter) ⇒ the
    /// "only inside" row reds.</summary>
    [Fact]
    public async Task AnAreaWithAnInset_WritesOneLayoutSet()
    {
        using var tmp = new TempDir();
        var p = Fx.Pipeline(FuncDem.EastSlope(), new TestRoads(), new DownloadCache(tmp.Combine("cache")));
        string dir = await ((IOsmTerrainPipeline)p).WriteInputSetAsync(Area(), Fx.Options, tmp.Combine("layout"), null, default);

        Assert.Empty(InputSetChecks.Check(dir));
        var set = InputSetReader.Open(dir);
        Assert.Equal(2, set.Manifest.SchemaVersion);
        var l = set.Manifest.Layout!;
        Assert.Equal(20, l.Outer.CellM);
        Assert.Equal(OsmAreaRules.RingM, l.RingM);
        var inset = Assert.Single(l.Insets);
        Assert.Equal("west", inset.Name);
        Assert.InRange(inset.MaxX - inset.MinX, 148, 153);
        Assert.InRange(inset.MaxY - inset.MinY, 198, 203);

        var (outerInfo, _) = HeightsGrid.ReadAll(dir, InputSetLayout.OuterHeights);
        Assert.Equal(20, outerInfo.CellSize);
        var (insetInfo, _) = HeightsGrid.ReadAll(dir, InputSetLayout.InsetHeights("west"));
        Assert.Equal(1, insetInfo.CellSize);
        Assert.Equal(inset.MinX - l.RingM, insetInfo.OriginX);

        var buildings = set.ReadBuildings();
        Assert.NotEmpty(buildings);
        Assert.True(buildings.Count < 15, $"{buildings.Count} of the fixture's 15 buildings — those outside the inset are left out");
        Assert.All(buildings, b => Assert.All(b.Footprint, q => Assert.True(q.X >= inset.MinX && q.X <= inset.MaxX && q.Y >= inset.MinY && q.Y <= inset.MaxY, $"{b.Id} lies outside the inset")));
        Assert.NotNull(set.RoadsNet);
    }

    /// <summary>A HARD problem (here an inset whose ring leaves the area) is refused before any download, naming the inset; a recommendation never refuses.</summary>
    [Fact]
    public async Task AHardProblem_IsRefused_BeforeAnyDownload()
    {
        using var tmp = new TempDir();
        var source = new CountingSource(new FileOsmSource(Fx.FixturePath));
        var p = Fx.Pipeline(FuncDem.Flat(), new TestRoads(), new DownloadCache(tmp.Combine("cache")), source: source);
        var edge = new OsmInsetBox("edge", new GeoBox(Fx.Box.South + 20 * Lat, 15.0 - 50 * Lon, Fx.Box.South + 120 * Lat, 15.0 + 50 * Lon));
        var e = await Assert.ThrowsAsync<ArgumentException>(() => ((IOsmTerrainPipeline)p).WriteInputSetAsync(new OsmArea(Fx.Box, new[] { edge }), Fx.Options, tmp.Combine("x"), null, default));
        Assert.Contains("edge: its 100 m ring leaves the area", e.Message);
        Assert.Equal(0, source.Fetches);
    }
}
