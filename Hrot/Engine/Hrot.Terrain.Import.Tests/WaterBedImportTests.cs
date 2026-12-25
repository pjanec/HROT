using System.Numerics;
using System.Text.Json.Nodes;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;
using Hrot.Tools.TerrainSynth;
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

    private static AreaFeature Area(string kind, double x0, double y0, double x1, double y1, double? depth = null, double? level = null,
                                    double? slope = null, double? bank = null)
        => new(new (double, double)[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0) }, kind) { Depth = depth, Level = level, Slope = slope, Bank = bank };

    private Task<(TerrainWorld World, string Definition)> Import(params AreaFeature[] water) => Import((x, y) => 10f, water);

    private async Task<(TerrainWorld World, string Definition)> Import(Func<double, double, float> ground, params AreaFeature[] water)
    {
        var mini = new MiniSet { Ground = ground, Water = water.ToList() };
        string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(mini.Write(Path.Combine(_env.Root, "set-" + Guid.NewGuid().ToString("N")[..6])), "wet", true, null, default);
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
        // ⭐ CE-5104 — the DEM shows the sea's surface AT its level (a post above it would be land)
        var (w, def) = await Import((x, y) => x >= 0 ? 9f : 10f, Area("sea", 0, -100, 100, 100, level: 9), Area("pond", -90, -90, -60, -60, depth: 0.4));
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

    /// <summary>
    /// ⭐⭐ <c>CE-5069</c> (unreal-ig, Štěchovice) — OSM's water area is often wider than the wet water (the bank up to a road inside it): the BANK is not carved to the
    /// bed (a post standing clearly above the level stays ground, cut only to a 1 : 1 slope at the waterline), so there is no wall at the polygon's edge — and the wet
    /// middle is still deep. A river 20 m wide whose east 6 m rise 4 m inside the polygon.
    /// 🔴 Red-proof: every post inside carved (the wet test gone) ⇒ a ~4 m step at the polygon's edge ⇒ red.
    /// </summary>
    [Fact]
    public async Task CE5069_TheBankInsideTheWaterArea_IsNotCarved_NoWallAtItsEdge()
    {
        var (w, _) = await Import((x, y) => x <= 4 ? 10f : (float)(10 + Math.Min(4, (x - 4) * 4 / 6.0)), Area("river", -10, -100, 10, 100));   // local x 90…110
        float worst = 0;
        for (int x = 85; x < 116; x++) worst = MathF.Max(worst, MathF.Abs(w.GroundHeightAt(x + 1, 100) - w.GroundHeightAt(x, 100)));
        Assert.True(worst <= 1.5f, $"the steepest step across the river and its bank: {worst:0.00} m (the old carve left a ~4 m wall at the polygon's edge)");
        Assert.True(TerrainWater.Of(w).DepthAt(w, new Vector2(96, 100)) > 1.5f, "the wet middle is still deep");
        Assert.True(w.GroundHeightAt(109.5f, 100) > 11f, "the bank inside the area is still bank");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5069</c> (unreal-ig, Štěchovice: the Vltava as a reservoir's area AND a riverbank's, two sheets 22 cm apart) — overlapping water areas import as ONE body
    /// with ONE level (the larger's kind).
    /// 🔴 Red-proof: <c>WaterBedCarver.Merge</c> returning its input ⇒ two bodies ⇒ red.
    /// </summary>
    [Fact]
    public async Task CE5069_OverlappingWaterAreas_AreOneBody_WithOneLevel()
    {
        var (w, _) = await Import(Area("lake", -10, -100, 10, 100), Area("river", -8, -50, 12, 50));
        var bodies = w.Surfaces.Where(s => s.Type == TerrainSurfaceType.Water).ToList();
        var only = Assert.Single(bodies);
        Assert.Equal(WaterBed.Lake, only.WaterKind);
        Assert.True(TerrainWater.Of(w).Contains(new Vector2(111.5f, 100)), "the union keeps the river's part outside the lake");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5104</c> (§19.10) — inside a SEA polygon the DEM is believed: an ISLAND (above the level) stays land and leaves the water polygon, a 3 m SHOAL and
    /// a deep bed (BATHYMETRY) are kept as they are, and only the posts the DEM shows AT the surface get the shelf. A river over the same DEM carves as before.
    /// 🔴 Red-proofs: every sea post carved (the island and the shoal gone); the island left in the polygon.
    /// </summary>
    [Fact]
    public async Task CE5104_ASea_KeepsItsIslandAndBathymetry_AndShelvesOnlyTheSurface()
    {
        // local x 0…200, y 0…200 (input −100…100): an island 15 m high at (100, 140), a shoal 3 m deep at (100, 60), a 12 m deep bed west of x 40, the surface elsewhere
        static float Dem(double x, double y)
        {
            if (Math.Abs(x) <= 12 && Math.Abs(y - 40) <= 12) return 15f;
            if (Math.Abs(x) <= 12 && Math.Abs(y + 40) <= 12) return -3f;
            return x < -60 ? -12f : 0f;
        }
        var (w, _) = await Import(Dem, Area("sea", -110, -110, 110, 110, slope: 0.5));   // a steep shelf, so the profile would dig far below the shoal and the deep bed
        var water = TerrainWater.Of(w);

        Assert.Equal(15f, w.GroundHeightAt(100, 140), 2);                                   // the island stands
        Assert.False(water.Contains(new Vector2(100, 140)), "the island is not water");
        Assert.True(water.Contains(new Vector2(100, 165)) && water.Contains(new Vector2(130, 140)) && water.Contains(new Vector2(70, 140)), "the sea all round it");
        Assert.Equal(-3f, w.GroundHeightAt(100, 60), 2);                                    // the shoal stays 3 m
        Assert.Equal(3f, water.DepthAt(w, new Vector2(100, 60)), 2);
        Assert.Equal(-12f, w.GroundHeightAt(20, 100), 2);                                   // real bathymetry kept, not the shelf's few metres
        float surface = water.DepthAt(w, new Vector2(150, 100));
        Assert.True(surface > 0.3f, $"a post the DEM shows at the surface gets the bed: {surface:0.00} m");

        var (river, _) = await Import(Dem, Area("river", -110, -30, 110, -10, level: 9));   // a river keeps its rule: every wet post to its profile
        Assert.True(river.GroundHeightAt(100, 80) <= 6.1f, $"{river.GroundHeightAt(100, 80):0.00}");
    }

    /// <summary>
    /// ⭐ <c>CE-5104</c> on the committed <c>sparse-sea-tiny</c> set — ONE sea polygon over the map with the island inside: imported, the island stands at its height
    /// outside every water body and the shoal keeps 3 m (input → local: + 2000).
    /// </summary>
    [Fact]
    public async Task CE5104_TheSparseSeaTiny_KeepsItsIslandAndShoal()
    {
        string set = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", SparseSeaTinySynth.Name);
        var importer = new TerrainImporter(_env.Terrains, _env.Scenarios);
        string def = Path.Combine(await importer.ImportAsync(set, "wet", true, null, default), "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "wet")!;
        var water = TerrainWater.Of(w);
        var island = new Vector2((float)(SparseSeaTinySynth.Island.X + SparseSeaTinySynth.Half), (float)(SparseSeaTinySynth.Island.Y + SparseSeaTinySynth.Half));
        var shoal = new Vector2((float)(SparseSeaTinySynth.ShoalCentre.X + SparseSeaTinySynth.Half), (float)(SparseSeaTinySynth.ShoalCentre.Y + SparseSeaTinySynth.Half));
        Assert.InRange(w.GroundHeightAt(island.X, island.Y), (float)SparseSeaTinySynth.IslandTop - 0.5f, (float)SparseSeaTinySynth.IslandTop + 0.5f);
        Assert.False(water.Contains(island), "the island is land");
        Assert.InRange(water.DepthAt(w, shoal), 2.8f, 3.2f);
        Assert.True(water.Contains(island + new Vector2(400, 0)) && water.Contains(island - new Vector2(400, 0)), "sea round the island");
        Assert.Equal(1, importer.LastReport!.SeaIslands);
    }

    /// <summary>The steepest step between neighbouring posts (1 m apart) in the box round a 5 m wide body on flat ground, its bed wanting to be steep and deep.</summary>
    private async Task<float> SteepestBank(string kind, double? bank = null)
    {
        var (w, _) = await Import(Area(kind, -2.5, -40, 2.5, 40, depth: 3, slope: 2, bank: bank));   // x 97.5…102.5 once shifted
        float worst = 0;
        for (int x = 93; x <= 107; x++)
            for (int y = 57; y <= 143; y++)
            {
                worst = MathF.Max(worst, MathF.Abs(w.GroundHeightAt(x + 1, y) - w.GroundHeightAt(x, y)));
                worst = MathF.Max(worst, MathF.Abs(w.GroundHeightAt(x, y + 1) - w.GroundHeightAt(x, y)));
            }
        Assert.True(w.GroundHeightAt(100, 100) < 9.9f, "the bed is carved");
        return worst;
    }

    /// <summary>⭐ <c>CE-5105</c> (§3c B-3) — a stream's banks are drivable: never steeper than its bank (1 : 5, CE-5108), whatever its bed wants; its kind reaches the world file.
    /// 🔴 Red-proof: <c>WaterBed.BankOf</c> returning 1 ⇒ a 1 : 1 step ⇒ red.</summary>
    [Fact]
    public async Task CE5105_AStreamsBanks_AreNeverSteeperThanOneInThree()
    {
        float worst = await SteepestBank("stream");
        Assert.True(worst <= WaterBed.StreamBank + 0.02f, $"the steepest step of a brook's bank: {worst:0.00} m per m");
        var (w, _) = await Import(Area("stream", -2.5, -40, 2.5, 40));
        Assert.Equal(WaterBed.Stream, w.Surfaces.Single(s => s.Type == TerrainSurfaceType.Water).WaterKind);
        Assert.InRange(TerrainWater.Of(w).DepthAt(w, new Vector2(100, 100)), 0.2f, 0.5f);
    }

    [Fact]
    public async Task CE5105_ARiversBank_IsStillOneInOne()
        => Assert.InRange(await SteepestBank("river"), 0.9f, 1.02f);

    [Fact]
    public async Task CE5105_AnAuthoredBank_Wins()
    {
        Assert.InRange(await SteepestBank("stream", bank: 1), 0.9f, 1.02f);
        Assert.InRange(await SteepestBank("river", bank: 0.2), 0.1f, 0.22f);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5105</c> (§3c B-5) — a stream body loses the road corridors: split in two, each part a stream body; no road post inside the corridor is carved;
    /// another kind is untouched. 🔴 Red-proof: <c>BrookCulverts.Cut</c> returning its input ⇒ red.
    /// </summary>
    [Fact]
    public void CE5105_AStreamAcrossARoad_IsSplit_AndTheRoadIsNotCarved()
    {
        var ring = new (double, double)[] { (18, 2), (23, 2), (23, 38), (18, 38) };
        var stream = new WorldWater(ring, WaterBed.Stream, float.NaN, float.NaN, float.NaN);
        var river = stream with { Kind = WaterBed.River, Ring = new (double, double)[] { (2, 2), (8, 2), (8, 38), (2, 38) } };
        var road = new PathsD { new PathD { new PointD(0, 16), new PointD(40, 16), new PointD(40, 24), new PointD(0, 24) } };
        var rep = new ImportReport();
        var cut = BrookCulverts.Cut(new[] { stream, river }, road, rep);
        var parts = cut.Where(b => b.Kind == WaterBed.Stream).ToList();
        Assert.Equal(2, parts.Count);
        Assert.Equal(1, rep.BrookCulverts);
        Assert.Contains(cut, b => ReferenceEquals(b.Ring, river.Ring));
        Assert.All(parts, p => Assert.True(p.Ring.All(v => v.Y <= 16.001 || v.Y >= 23.999), "a part reaches into the road"));
        var posts = Enumerable.Repeat(10f, 41 * 41).ToArray();
        WaterBedCarver.Carve(new PostGrid(posts, 41, 41), parts, null, rep);
        for (int y = 17; y <= 23; y++)
            for (int x = 0; x <= 40; x++) Assert.Equal(10f, posts[y * 41 + x]);
        Assert.True(posts[9 * 41 + 20] < 9.9f && posts[31 * 41 + 20] < 9.9f, "the brook is carved on both sides");
    }

    /// <summary>⭐ <c>CE-5105</c> — and the import itself cuts them: the mini set's road (input y 0 = local y 100) crosses a stream.</summary>
    [Fact]
    public async Task CE5105_TheImport_LeavesTheRoadDry_WhereAStreamCrossesIt()
    {
        var mini = new MiniSet { Ground = (x, y) => 10f, Net = true, Water = new() { Area("stream", -2.5, -40, 2.5, 40) } };
        string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(mini.Write(Path.Combine(_env.Root, "set-" + Guid.NewGuid().ToString("N")[..6])), "wet", true, null, default);
        string def = Path.Combine(folder, "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "wet")!;
        var water = TerrainWater.Of(w);
        Assert.Equal(2, w.Surfaces.Count(s => s.Type == TerrainSurfaceType.Water));
        Assert.False(water.Contains(new Vector2(100, 100)));
        Assert.Equal(10f, w.GroundHeightAt(100, 100), 2);
        Assert.True(water.Contains(new Vector2(100, 80)) && water.Contains(new Vector2(100, 120)));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13127</c> (§9g, SR-5) — two water bodies that SHARE an edge (a river running into a lake, a channel, a river's mouth on the sea) are one water for
    /// the bed: the depth is measured to the LAND, so the bed runs on across the seam — no bar where they meet (📐 coast: 0.7 m between a 2.5 m channel and a 3 m
    /// river, and no boat path left the sea). A 40 m river and a 60 m lake side by side, flat ground at 10.
    /// 🔴 Red-proof: <c>Other</c> ⇒ false (each body's depth measured to its own edge) ⇒ ~0 m at the seam ⇒ red.
    /// </summary>
    [Fact]
    public async Task CE13127_TwoBodiesSharingAnEdge_AreOneWater_NoBarAtTheSeam()
    {
        var (w, _) = await Import(Area("river", -40, -40, 0, 40, depth: 3, level: 9.5), Area("lake", 0, -40, 60, 40, depth: 3, level: 9.5));
        var water = TerrainWater.Of(w);
        for (int x = 92; x <= 108; x += 2)
            Assert.True(water.DepthAt(w, new Vector2(x, 100)) > 2.5f, $"the depth at x {x} (the seam at 100): {water.DepthAt(w, new Vector2(x, 100)):0.00} m");
        Assert.True(water.DepthAt(w, new Vector2(100, 61.5f)) < 1f, "but at the real shore (the bodies' common south bank) it is shallow");
    }
}
