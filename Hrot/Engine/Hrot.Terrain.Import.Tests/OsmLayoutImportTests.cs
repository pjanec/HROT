using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Hrot.Terrain.Osm.Tests;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5516</c> (DESIGN_Terrain_From_OSM §15.3) — an OSM area with an inset, written by the pipeline, IMPORTS through the sparse path: one 1 m inset, a 20 m outer,
/// the buildings standing in the inset. Offline: the synthetic-town fixture with a 150 × 200 m inset over its west half (LayoutWriteTests' area).
/// </summary>
public sealed class OsmLayoutImportTests
{
    [Fact]
    public async Task AnOsmAreaWithAnInset_ImportsAsAnInsetAndAnOuter()
    {
        using var env = new Env();
        const double MidLat = 49.02288677, Lat = 1 / 111194.0, Lon = 1 / 72990.0;
        var area = new OsmArea(Fx.Box, new[] { new OsmInsetBox("west", new GeoBox(MidLat - 100 * Lat, 15.0 - 150 * Lon, MidLat + 100 * Lat, 15.0)) });
        IOsmTerrainPipeline p = Fx.Pipeline(FuncDem.EastSlope(), new TestRoads(), new DownloadCache(Path.Combine(env.Root, "cache")));
        string set = await p.WriteInputSetAsync(area, Fx.Options, Path.Combine(env.Root, "set"), null, default);
        int written = InputSetReader.Open(set).ReadBuildings().Count;

        var imp = env.Importer();
        string folder = await imp.ImportAsync(set, "osm-layout", false, null, default);
        var w = Env.Load(folder, "osm-layout");
        var inset = Assert.Single(w.Insets);
        Assert.Equal("west", inset.Name);
        Assert.Equal(1f, inset.Cell);
        Assert.Equal(20f, w.Outer!.Grid.CellSize);
        Assert.False(File.Exists(Path.Combine(folder, "osm-layout.heights")), "a sparse terrain has no dense store");
        Assert.Equal(0, imp.LastReport!.BuildingsOutsideInsets);
        Assert.InRange(w.Buildings.Count, 1, written);
    }
}
