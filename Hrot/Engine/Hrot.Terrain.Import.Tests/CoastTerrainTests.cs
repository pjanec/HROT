using System.Numerics;
using Fdp.Toolkit.Terrain;
using Hrot.Tools.TerrainSynth;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐⭐ <c>CE-13104</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3b) — the COASTAL TEST TERRAIN <c>coast</c> has every feature the naval scenarios
/// stand on, measured through the REAL importer (the generator's set → <see cref="TerrainImporter"/> → the world a node loads; the bed carved by CE-13092):
/// the sea at its level, a beach a craft can run onto, a rocky shore it runs aground on, a quay with deep water at its foot, a river deep enough to swim
/// in with a ford to wade. (The committed <c>assets/terrain-input/coast</c> is this generator's output.)
/// 🔴 Red-proof: the ford's authored depth dropped (<c>CoastSynth.Water</c>) ⇒ the ford is the river's 3 m ⇒ red.
/// </summary>
public sealed class CoastTerrainTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private static TerrainWorld? _world;
    private static readonly SemaphoreSlim Gate = new(1, 1);

    private async Task<TerrainWorld> World()
    {
        await Gate.WaitAsync();
        try
        {
            if (_world != null) return _world;
            string set = Path.Combine(_env.Root, "coast-set");
            Assert.Empty(CoastSynth.Write(set, TextWriter.Null));
            string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(set, "coast", false, null, default);
            string def = Path.Combine(folder, "terrain.json");
            return _world = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "coast")!;
        }
        finally { Gate.Release(); }
    }

    /// <summary>A point of the generator's (input) frame in the world's local frame.</summary>
    private static Vector2 L(double x, double y) => new((float)(x - CoastSynth.MinX), (float)(y - CoastSynth.MinY));

    [Fact]
    public async Task CE13104_TheCoast_HasTheSeaABeachARockyShoreAQuayARiverAndAFord()
    {
        var w = await World();
        var water = TerrainWater.Of(w);

        // the sea, at its level, deep offshore
        Assert.Equal(WaterBed.Sea, water.At(L(-500, -800))!.WaterKind);
        Assert.Equal((float)CoastSynth.SeaLevel, water.LevelAt(w, L(-500, -800)), 2);
        Assert.True(water.DepthAt(w, L(-500, -800)) > 10f);

        // the BEACH (west): 40 m out about a metre deep (1 : 40 — a craft runs onto it); 20 m in, dry and low
        double beachShore = CoastSynth.ShoreY(-700);
        float beachDepth = water.DepthAt(w, L(-700, beachShore - 40));
        Assert.InRange(beachDepth, 0.6f, 1.5f);
        Assert.False(water.Contains(L(-700, beachShore + 20)));
        Assert.InRange(w.GroundHeightAt(L(-700, beachShore + 20).X, L(-700, beachShore + 20).Y), 0.5f, 2f);

        // the ROCKY shore (east): 20 m out already deep; 10 m in a cliff
        double rockShore = CoastSynth.ShoreY(300);
        Assert.True(water.DepthAt(w, L(300, rockShore - 20)) > 8f, $"20 m off the rocks {water.DepthAt(w, L(300, rockShore - 20)):0.0} m");
        Assert.True(w.GroundHeightAt(L(300, rockShore + 10).X, L(300, rockShore + 10).Y) > 6f);

        // the QUAY: the apron 2 m up, 4 m of water 3 m off its wall
        var apron = L(CoastSynth.QuayLadder.X, CoastSynth.QuayY + 10);
        Assert.Equal((float)CoastSynth.QuayApron, w.GroundHeightAt(apron.X, apron.Y), 1);
        Assert.True(water.DepthAt(w, L(CoastSynth.QuayLadder.X, CoastSynth.QuayY - 3)) >= 4f);

        // the RIVER: a deep reach (swimming) and the FORD (wading), both at the estuary's level
        var deep = L(CoastSynth.RiverX(-200), -200);
        Assert.Equal(WaterBed.River, water.At(deep)!.WaterKind);
        Assert.Equal((float)CoastSynth.RiverLevel, water.LevelAt(w, deep), 2);
        Assert.True(water.DepthAt(w, deep) > 2.5f, $"the deep reach {water.DepthAt(w, deep):0.0} m");
        var ford = L(CoastSynth.RiverX((CoastSynth.FordFromY + CoastSynth.FordToY) / 2), (CoastSynth.FordFromY + CoastSynth.FordToY) / 2);
        Assert.InRange(water.DepthAt(w, ford), 0.4f, (float)CoastSynth.FordDepth + 0.05f);
        // the valley's banks are dry above the water
        var bank = L(CoastSynth.RiverX(-200) - CoastSynth.RiverHalfWidth - 10, -200);
        Assert.False(water.Contains(bank));
        Assert.True(w.GroundHeightAt(bank.X, bank.Y) > 0.5f);
    }
}
