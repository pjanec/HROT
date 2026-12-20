using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐⭐ <c>CE-13092</c> (NV-6 / NV-7, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the import CARVES the water's bed into the ground heights and
/// stores each body's kind and still level: a river is deepest in its middle, the sea shelves away from its shore (a beach), an authored depth wins. The
/// real importer and the real parsers; flat ground at 10 m (the set's bounds shift to 0…200, as in <see cref="RiverNavmeshTests"/>).
/// 🔴 Red-proof: the carve skipped (<c>WaterBedCarver.Carve</c> not called) ⇒ the ground under the river stays at 10 and its depth is 0.
/// </summary>
public sealed class WaterBedImportTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private static AreaFeature Area(string kind, double x0, double y0, double x1, double y1, double? depth = null, double? level = null)
        => new(new (double, double)[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0) }, kind) { Depth = depth, Level = level };

    private async Task<(TerrainWorld World, string Definition)> Import(params AreaFeature[] water)
    {
        var mini = new MiniSet { Ground = (x, y) => 10f, Water = water.ToList() };
        string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(mini.Write(Path.Combine(_env.Root, "set")), "wet", false, null, default);
        string def = Path.Combine(folder, "terrain.json");
        return (TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "wet")!, def);
    }

    [Fact]
    public async Task CE13092_ARiversBed_IsDeepestInItsMiddle_AndItsLevelIsStored()
    {
        var (w, _) = await Import(Area("river", -10, -100, 10, 100));   // x 90…110 once shifted
        var water = TerrainWater.Of(w);
        var body = water.At(new Vector2(100, 100))!;
        Assert.Equal(WaterBed.River, body.WaterKind);
        Assert.Equal(10f - TerrainWater.BelowBank, body.WaterLevel, 2);           // stored: the bank rule, taken before the carve
        Assert.Equal(10f, w.GroundHeightAt(80, 100), 2);                           // the bank is untouched
        float middle = water.DepthAt(w, new Vector2(100, 100)), nearBank = water.DepthAt(w, new Vector2(91.5f, 100));
        Assert.Equal(3f, middle, 1);                                               // 10 m from the shore: 1 : 3 reaches the river's 3 m
        Assert.True(nearBank > 0.1f && nearBank < middle - 1f, $"near the bank {nearBank:0.00} m, the middle {middle:0.00} m");
        Assert.Equal(TerrainWater.LevelOf(w, body) - middle, w.GroundHeightAt(100, 100), 2);   // the bed IS the ground
    }

    [Fact]
    public async Task CE13092_TheSea_ShelvesAwayFromItsShore_AtItsOwnLevel_AndAnAuthoredDepthWins()
    {
        var (w, def) = await Import(Area("sea", 0, -100, 100, 100, level: 9), Area("pond", -90, -90, -60, -60, depth: 0.4));
        var water = TerrainWater.Of(w);
        Assert.Equal(9f, water.LevelAt(w, new Vector2(150, 100)), 2);              // the authored sea level
        float d10 = water.DepthAt(w, new Vector2(110, 100)), d60 = water.DepthAt(w, new Vector2(160, 100));
        Assert.True(d60 > d10 + 1f, $"10 m out {d10:0.00} m, 60 m out {d60:0.00} m");   // the shelf (a beach: 1 : 40)
        Assert.Equal(60f / 40f, d60, 1);
        Assert.Equal(0.4f, water.DepthAt(w, new Vector2(25, 25)), 2);               // the pond's authored 0.4 m (a ford's depth), not its default 1.5 m
        // the world file carries what the runtime reads
        var json = JsonNode.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(def)!, "wet.world.geojson")))!;
        var sea = json["features"]!.AsArray().First(f => (string?)f!["properties"]!["water"] == "sea")!["properties"]!;
        Assert.Equal(9.0, (double)sea["level"]!, 2);
    }
}
