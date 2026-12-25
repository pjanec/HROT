using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;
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
        // ⭐ CE-5104 — the quay is a wall with deep water at its foot, not a shallow strip out to sea
        var out300 = L(CoastSynth.QuayLadder.X, CoastSynth.QuayY - 300);
        Assert.True(water.DepthAt(w, out300) > 8f, $"300 m out from the quay {water.DepthAt(w, out300):0.0} m");
        Assert.Equal((float)-CoastSynth.QuayFoot, CoastSynth.Height(CoastSynth.QuayLadder.X, CoastSynth.QuayY - 0.01), 1);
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

    /// <summary>
    /// ⭐⭐ <c>CE-5105</c> (§3c) — the coast's BROOK, on the COMMITTED set (it holds the road net; the generator writes one only with netconvert): the set's brook
    /// is the generator's; it imports as <c>stream</c> reaches, each ≤ 8 m wide and ≤ 0.75 m deep (a brook, design VW-7), water on both sides of the tertiary
    /// road and none on it. 🔴 Red-proof: <c>BrookCulverts.Cut</c> a no-op ⇒ water on the road ⇒ red.
    /// ⭐ And ≥ 85 % of its length off the road holds water ≥ 0.1 m deep (CE-5108: 87 % with the vehicles' 1 : 5 banks; the short north arm on a 10–12 % slope keeps ~6 m) (🔴 <c>BrookReaches.ReachMetres</c> 60 ⇒ long dry reaches ⇒ red).
    /// </summary>
    [Fact]
    public async Task CE5105_TheCoastsBrook_ImportsAsShallowStreamReaches_AndStopsAtTheRoad()
    {
        string set = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", "coast");
        var written = InputSetReader.Open(set).ReadAreas(InputSetLayout.Water).Where(a => a.Kind == "stream").ToList();
        var authored = CoastSynth.Water().Where(a => a.Kind == "stream").ToList();
        Assert.Equal(authored.Count, written.Count);
        Assert.All(written, a => Assert.Equal(CoastSynth.BrookDepth, a.Depth));
        for (int i = 0; i < authored.Count; i++)
            for (int k = 0; k < authored[i].Ring.Count; k++)
            {
                Assert.Equal(authored[i].Ring[k].X, written[i].Ring[k].X, 6);
                Assert.Equal(authored[i].Ring[k].Y, written[i].Ring[k].Y, 6);
            }

        string folder = await new TerrainImporter(_env.Terrains, _env.Scenarios).ImportAsync(set, "coast", false, null, default);
        string def = Path.Combine(folder, "terrain.json");
        var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "coast")!;
        var water = TerrainWater.Of(w);
        var reaches = w.Surfaces.Where(s => s.Type == TerrainSurfaceType.Water && s.WaterKind == WaterBed.Stream).ToList();
        Assert.True(reaches.Count >= authored.Count - 6, $"{reaches.Count} reaches of {authored.Count}");   // the road, crossed at a slant, takes a few whole

        // walk the brook's centreline every metre: the water's width and depth; the road's own band (two carriageways of 2 x 6.5 m about y -150, the shoulder
        //   and the margin) is the culvert's gap
        var line = CoastSynth.BrookLine();
        float deepest = 0;
        int outside = 0, wet = 0, road = 0, wetNorth = 0, wetSouth = 0;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            double dx = line[i + 1].X - line[i].X, dy = line[i + 1].Y - line[i].Y, length = Math.Sqrt(dx * dx + dy * dy);
            for (double t = 0; t < length; t += 1)
            {
                double x = line[i].X + dx * t / length, y = line[i].Y + dy * t / length;
                if (y < -150) Assert.True(Math.Abs(x + 700) >= 60, $"the brook at ({x:0}, {y:0}) is in the landing beach's way");
                if (y >= -162 && y <= -138) { road++; Assert.False(water.Contains(L(x, y)), $"water on the road at ({x:0}, {y:0})"); }
                if (y >= -166 && y <= -134) continue;
                outside++;
                if (line.Any(v => Math.Abs(v.X - x) < 8 && Math.Abs(v.Y - y) < 8)) { if (water.DepthAt(w, L(x, y)) >= 0.1f) { wet++; if (y > -150) wetNorth++; else wetSouth++; } continue; }   // at a bend a cross-section cuts both legs
                int width = 0;
                for (double a = -8; a <= 8; a += 0.5)
                {
                    var p = L(x - dy / length * a, y + dx / length * a);
                    if (!water.Contains(p)) continue;
                    width++;
                    deepest = MathF.Max(deepest, water.DepthAt(w, p));
                }
                Assert.True(width * 0.5 <= 8, $"the brook at ({x:0}, {y:0}) is {width * 0.5} m wide");
                if (water.DepthAt(w, L(x, y)) >= 0.1f)
                {
                    wet++;
                    if (y > -150) wetNorth++; else wetSouth++;
                }
            }
        }
        Assert.True(road > 20, "the brook crosses the road");
        Assert.True(outside > 250, $"only {outside} m of brook off the road");
        Assert.InRange(deepest, 0.2f, 0.75f);
        Assert.True(wet >= 0.85 * outside, $"the brook holds water over {wet} of {outside} m");
        Assert.True(wetNorth >= 4 && wetSouth > 200, $"the brook holds water on both sides of the road: {wetNorth} m north, {wetSouth} m south");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3846</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md §13 V-0b) — the coast's TEST FORD is entered at a vehicle's grade: across it (y −105) no metre of the ground from the
    /// valley floor down to the bed is steeper than 1 : 3 (its authored bank, terrain's per-body seam CE-5105), while the deep reach (y −200) keeps the default 1 : 1 cut bank. 📐 Before (V-0): the
    /// ford fell 1.20 → 1.08 → 0.11 → −0.60 m in three metres; after: 1.20 · 1.16 · 0.83 · 0.49 · 0.16 · −0.17 · −0.48 · −0.60 (the vehicle layer then crosses it in 81 m for a direct 80).
    /// 🔴 Red-proof: the ford body's <c>Bank</c> dropped from <c>CoastSynth.Water</c> ⇒ the 1 : 1 cliff again.
    /// </summary>
    [Fact]
    public async Task CE3846_TheTestFord_IsEnteredAtAVehiclesGrade_TheDeepReachKeepsItsCutBank()
    {
        var w = await World();
        float Steepest(double y)
        {
            double cx = CoastSynth.RiverX(y); float m = 0;
            for (double x = cx - CoastSynth.RiverHalfWidth - 4; x < cx + CoastSynth.RiverHalfWidth + 4; x += 1)
            {
                var a = L(x, y); var b = L(x + 1, y);
                m = MathF.Max(m, MathF.Abs(w.GroundHeightAt(b.X, b.Y) - w.GroundHeightAt(a.X, a.Y)));
            }
            return m;
        }
        float ford = Steepest((CoastSynth.FordFromY + CoastSynth.FordToY) / 2), deep = Steepest(-200);
        Assert.True(ford <= 1f / 3f + 0.05f, $"the ford's steepest metre {ford:0.00} m (1 : 3 authored)");
        Assert.True(deep >= 0.8f, $"the deep reach's steepest metre {deep:0.00} m (the default cut bank)");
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

    /// <summary>
    /// ⭐⭐ <c>CE-13123</c> (§3b, Small Boat Raids SR-10) — the COVE's one property: a man at <see cref="CoastSynth.CoveTarget"/> is seen from NO water
    /// 300 m or more away (the gunboat's stand-off ring) — not even standing — and IS seen from water in the basin. Sight is the terrain's own rule
    /// (<c>TerrainWorld.SegmentBlocked</c>), an eye 2 m and 5.5 m over the water (a boat's deck and its highest gunner), the man's standing body
    /// points; water with any depth on a 4 m grid out to 1 200 m (the lagoon's island is inside its water body but dry, depth 0).
    /// 🔴 Red-proof: the spit and the headland lowered to the water (<c>CoastSynth.CoveTop</c> 0) ⇒ far water sees him ⇒ red; and as first built
    /// (the spit's root ending at the shoreline) a notch showed his head to water 532 m west.
    /// </summary>
    [Fact]
    public async Task CE13123_TheCovesBack_IsSeenFromNoWater300mAway_OnlyFromInTheCove()
    {
        var w = await World();
        var water = TerrainWater.Of(w);
        var (tx, ty) = CoastSynth.CoveTarget;
        var at = L(tx, ty);
        float ground = w.GroundHeightAt(at.X, at.Y);
        Assert.InRange(ground, 2.5f, 3.7f);   // on the rock shelf, above the water
        float[] eyes = { 2f, 5.5f }, aims = { 0.2f, 0.9f, 1.7f };
        int far = 0, farSeen = 0, inBasinSeen = 0;
        string farWorst = "";
        for (double x = tx - 1200; x <= tx + 1200; x += 4)
            for (double y = ty - 1200; y <= ty + 1200; y += 4)
            {
                double dist = Math.Sqrt((x - tx) * (x - tx) + (y - ty) * (y - ty));
                if (dist > 1200 || x < CoastSynth.MinX || x > CoastSynth.MaxX || y < CoastSynth.MinY || y > CoastSynth.MaxY) continue;
                var p = L(x, y);
                if (!water.Contains(p) || !(water.DepthAt(w, p) > 0.2f)) continue;
                bool basin = x > CoastSynth.CoveSpitFromX + 30 && x < CoastSynth.CoveSpitToX && y > CoastSynth.CoveSpitNearY;
                if (dist >= 300) far++;
                else if (!basin) continue;
                float level = water.LevelAt(w, p);
                bool seen = false;
                for (int k = 0; k < eyes.Length && !seen; k++)
                    for (int a = 0; a < aims.Length && !seen; a++)
                        seen = !w.SegmentBlocked(new Vector3(p, level + eyes[k]), new Vector3(at, ground + aims[a]));
                if (!seen) continue;
                if (dist < 300) inBasinSeen++;
                else if (farSeen++ == 0) farWorst = FormattableString.Invariant($"input ({x:0}, {y:0}), {dist:0} m");
            }
        Assert.True(far > 6000, $"only {far} water samples 300 m or more away — the sweep measured nothing");
        Assert.True(farSeen == 0, $"{farSeen} water samples 300 m or more away see the cove's back, e.g. {farWorst}");
        Assert.True(inBasinSeen > 0, "no water in the basin sees the cove's back — no firing pass could find him");
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13123</c> (§3b) — a boat can get INTO the cove: on the small craft's layer a path runs from the open sea through the passage
    /// (input x 900…950, between the spit's end and the headland) into the basin, to water near the cove's back — the firing pass's ground.
    /// 🔴 Red-proof: the headland brought to 2 m off the spit's end (<c>CoastSynth.CoveHeadFromX</c> 902) ⇒ the passage closes ⇒ no path ⇒ red.
    /// </summary>
    [Fact]
    public async Task CE13123_ASmallCraft_PathsFromTheOpenSea_ThroughThePassage_IntoTheCove()
    {
        var w = await World();
        var water = TerrainWater.Of(w);
        var nav = new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(w)!;
        Vector3 P(double x, double y) { var p = L(x, y); return new Vector3(p, water.LevelAt(w, p)); }
        var sea = P(800, -600);
        var back = P(CoastSynth.CoveTarget.X, CoastSynth.CoveTarget.Y - 15);   // water below the man at the back
        var wp = new NavWaypoint[512];
        int n = nav.PlanPath(sea, back, wp, (uint)NavLayerMask.Naval);
        Assert.True(n > 1, "no small-craft path from the open sea into the cove");
        float shortBy = Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(back.X, back.Y));
        Assert.True(shortBy < 3f, FormattableString.Invariant($"the path ends {shortBy:0.0} m short of the cove's back"));

        // where it crosses the spit's line it is in the passage
        float line = L(0, (CoastSynth.CoveSpitNearY + CoastSynth.CoveSpitFarY) / 2).Y;
        float crossX = float.NaN;
        for (int i = 0; i + 1 < n && float.IsNaN(crossX); i++)
        {
            Vector3 a = wp[i].Position, b = wp[i + 1].Position;
            if (a.Y < line && b.Y >= line) crossX = a.X + (b.X - a.X) * (line - a.Y) / (b.Y - a.Y) + (float)CoastSynth.MinX;
        }
        Assert.InRange(crossX, (float)CoastSynth.CoveSpitToX, (float)CoastSynth.CoveHeadFromX);
    }
}
