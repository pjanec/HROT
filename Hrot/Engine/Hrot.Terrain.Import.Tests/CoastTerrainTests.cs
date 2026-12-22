using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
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
        var bank = L(CoastSynth.RiverX(-260) - CoastSynth.RiverHalfWidth - 10, -260);   // south of the channel (CE-13126)
        Assert.False(water.Contains(bank));
        Assert.True(w.GroundHeightAt(bank.X, bank.Y) > 0.5f);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13127</c> (§9g, SR-5) — the coast's water is ONE network for a boat: on the small craft's layer a path runs from the sea through the estuary, up
    /// the river and along the channel into the lagoon (and round the lagoon's island); the tarn on the hill joins nothing, and the ford (0.6 m) closes the upper river.
    /// 🔴 Red-proof: the carve's depth measured to the body's own edge again (<c>WaterBedCarver</c> <c>Other</c> ⇒ false) ⇒ a bar at every seam ⇒ no path leaves the sea.
    /// </summary>
    [Fact]
    public async Task CE13127_TheCoastsWater_IsOneNetwork_SeaRiverChannelLagoon_TheTarnAlone()
    {
        var w = await World();
        var water = TerrainWater.Of(w);
        var nav = new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(w)!;
        uint m = (uint)NavLayerMask.Naval;
        Vector3 P(double x, double y) { var p = L(x, y); float lv = water.LevelAt(w, p); return new Vector3(p, float.IsNaN(lv) ? 0 : lv); }
        var sea = P(-520, -420);
        var lagoonW = P(CoastSynth.LagoonCentre.X - 80, CoastSynth.LagoonCentre.Y);
        var lagoonE = P(CoastSynth.LagoonCentre.X + 70, CoastSynth.LagoonCentre.Y);
        var wp = new NavWaypoint[512];
        float End(Vector3 a, Vector3 b)
        {
            int n = nav.PlanPath(a, b, wp, m);
            return n > 0 ? Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(b.X, b.Y)) : float.MaxValue;
        }
        Assert.True(End(sea, lagoonW) < 2f, $"sea -> river -> channel -> lagoon: the path ends {End(sea, lagoonW):0.0} m short");
        // round the island, never onto it
        int k = nav.PlanPath(lagoonW, lagoonE, wp, m);
        Assert.True(k > 2, "the way across the lagoon bends round the island");
        var island = L(CoastSynth.LagoonCentre.X, CoastSynth.LagoonCentre.Y);
        float shallowest = float.MaxValue;
        for (int i = 0; i + 1 < k; i++)
            for (float t = 0; t <= 1f; t += 0.05f)
            {
                var q = Vector3.Lerp(wp[i].Position, wp[i + 1].Position, t);
                shallowest = MathF.Min(shallowest, water.DepthAt(w, new Vector2(q.X, q.Y)));
            }
        // ⚠ the layer's edge is as fine as its 2 m cells and Recast's simplification (~1-2 m): the path keeps to WATER round the island (never its land)
        Assert.True(shallowest > 0.5f, $"the path keeps to the water round the island: {shallowest:0.00} m at its shallowest");
        Assert.True(End(sea, P(CoastSynth.TarnCentre.X, CoastSynth.TarnCentre.Y)) > 100f, "no water joins the tarn");
        Assert.True(End(sea, P(CoastSynth.RiverX(50), 50)) > 100f, "the ford (0.6 m) closes the upper river to a small craft");
    }
}
