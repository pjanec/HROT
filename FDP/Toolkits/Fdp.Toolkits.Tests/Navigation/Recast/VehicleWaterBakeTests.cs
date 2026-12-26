using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Terrain.Tests;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation.Recast
{
    /// <summary>
    /// ⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-2, VW-3, VW-7; §9 V-2) — THE VEHICLE LAYER'S WATER on an authored test world (⏳ not coast: its ford waits for terrain's
    /// per-body bank, CE-5105): the band's carved bed baked into the vehicle layer with its areas by depth (fords, brooks, deep), the infantry layer untouched, a mined ford a composite,
    /// a rim cell band 1, an uncarved body still cut; and which bodies are brooks.
    /// </summary>
    public sealed class VehicleWaterBakeTests
    {
        private const float Level = -0.15f;
        private static string F(float v) => v.ToString(CultureInfo.InvariantCulture);
        private static string Water(string? kind, float x0, float y0, float x1, float y1)
            => "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\"," + (kind != null ? "\"water\":\"" + kind + "\"," : "") + "\"level\":" + F(Level) + "},"
             + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[" + F(x0) + "," + F(y0) + "],[" + F(x1) + "," + F(y0) + "],[" + F(x1) + "," + F(y1) + "],[" + F(x0) + "," + F(y1) + "],[" + F(x0) + "," + F(y0) + "]]]}}";

        /// <summary>A FORD river (x −15…15, y −120…200): banks fall 1 : 6 to 0.2 m deep (|x| 11…13), then to 0.4 m deep (|x| &lt; 9); an islet (x −3…3, y 50…56) 0.8 m above the level.
        /// A STREAM (x 60…65, 0.4 m deep, gentle banks). An UNCARVED pond on flat ground (x −100…−80, y −100…−80). Flat land at 0, 1 m cells, bounds ±200.</summary>
        internal static TerrainWorld FordWorld()
        {
            const int N = 401; const float Cell = 1f; var o = new Vector2(-200f);
            var z = new float[N * N];
            float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
            for (int r = 0; r < N; r++)
                for (int c = 0; c < N; c++)
                {
                    float x = o.X + c * Cell, y = o.Y + r * Cell, ax = MathF.Abs(x), h = 0f;
                    if (y >= -120f && ax < 15f)
                        h = ax >= 13f ? Lerp(0f, -0.35f, (15f - ax) / 2f) : ax >= 11f ? -0.35f : ax >= 9f ? Lerp(-0.35f, -0.55f, (11f - ax) / 2f) : -0.55f;
                    if (x >= -3f && x <= 3f && y >= 50f && y <= 56f) h = 0.65f;   // the islet: 0.8 m above the level
                    if (x >= 60f && x <= 65f && MathF.Abs(y) <= 150f) h = Lerp(0f, -0.55f, MathF.Min(x - 60f, 65f - x) / 2f);   // the stream: 0.4 m deep, banks 1 : 3.6
                    z[r * N + c] = h;
                }
            string json = "{\"type\":\"FeatureCollection\",\"features\":[" + Water("river", -15, -120, 15, 200) + "," + Water("stream", 60, -150, 65, 150) + "," + Water("pond", -100, -100, -80, -80) + "]}";
            var parsed = TerrainWorldParser.Parse(json, "fords");
            return new TerrainWorld { Name = "fords", BoundsMin = o, BoundsMax = o + new Vector2((N - 1) * Cell), Height = new TerrainHeightGrid(o, Cell, N, N, z), Surfaces = parsed.Surfaces };
        }

        private static (DotRecastNavmeshProvider Nav, RecastNavmeshFactory Factory) Bake(TerrainWorld w, bool vehicleWater = true)
        {
            var f = new RecastNavmeshFactory { TileCache = new NavTileCache(null), Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, VehicleWater = vehicleWater };
            return (Assert.IsType<DotRecastNavmeshProvider>(f.Build(w)), f);
        }

        private static TerrainWorld? s_world; private static DotRecastNavmeshProvider? s_nav; private static RecastNavmeshFactory? s_factory;
        private static readonly object Gate = new();
        private static (TerrainWorld, DotRecastNavmeshProvider, RecastNavmeshFactory) Baked()
        {
            lock (Gate) { if (s_world == null) { s_world = FordWorld(); (s_nav, s_factory) = Bake(s_world); } return (s_world, s_nav!, s_factory!); }
        }

        private static int VehicleAreaAt(DotRecastNavmeshProvider nav, float x, float y, float z) => NavalLayerTests.AreaAt(nav, new Vector3(x, y, z), NavLayerMask.Vehicle, 0.6f);

        /// <summary>
        /// ⭐ VW-2 / VW-3 — the ford's bed is IN the vehicle layer, by depth: 0.2 m ⇒ <c>Ford1</c> (16), 0.4 m ⇒ <c>Ford2</c> (17), the stream's 0.4 m ⇒ <c>Brook2</c> (24); the infantry layer
        /// keeps its own band areas there. Without vehicle water the vehicle layer has no polygon in the river. 🔴 Red-proof: <c>VehicleExtra</c> not passed to the baker ⇒ no vehicle polygon.
        /// </summary>
        [Fact]
        public void CE3844_TheBedIsInTheVehicleLayer_ByDepth_FordsAndBrooks()
        {
            var (_, nav, _) = Baked();
            Assert.Equal(WaterCrossing.Ford1Area, VehicleAreaAt(nav, 12f, 0f, -0.35f));
            Assert.Equal(WaterCrossing.Ford1Area + 1, VehicleAreaAt(nav, 0.5f, 0f, -0.55f));
            Assert.Equal(WaterCrossing.Brook1Area + 1, VehicleAreaAt(nav, 62.5f, 0f, -0.55f));
            Assert.Equal(NavDoorways.ShallowArea, NavalLayerTests.AreaAt(nav, new Vector3(0.5f, 0f, Level)));   // the infantry's own (0.4 m ≤ 0.5)
            var (off, _) = Bake(FordWorld(), vehicleWater: false);
            Assert.Equal(-1, VehicleAreaAt(off, 0.5f, 0f, -0.55f));
        }

        /// <summary>⭐ VW-3 (review #5) — a carved bed's dry RIM (the islet, 0.8 m above the level — above level + 0.5) is <c>Ford1</c> on the vehicle layer, ⛔ never the infantry's
        /// <c>ShallowArea</c>; an UNCARVED body (water drawn on flat ground) stays CUT on the vehicle layer as for a swimmer (VW-2).</summary>
        [Fact]
        public void CE3844_ARimIsBandOne_AndAnUncarvedBodyStaysCut()
        {
            var (_, nav, _) = Baked();
            Assert.Equal(WaterCrossing.Ford1Area, VehicleAreaAt(nav, 0.5f, 53f, 0.65f));
            Assert.Equal(-1, VehicleAreaAt(nav, -90f, -90f, 0f));
        }

        /// <summary>⭐ VW-3 — the INFANTRY layer is untouched: every infantry tile key equal with and without the vehicle layer's water (the band's volumes now mark the infantry layer only,
        /// the vehicle's the vehicle layer only). 🔴 Red-proof: the per-layer filing dropped (every volume on every layer) ⇒ the infantry keys of the river's tiles move.</summary>
        [Fact]
        public void CE3844_TheInfantryLayer_KeepsEveryTileKey()
        {
            var w = FordWorld();
            var (_, with) = Bake(w);
            var (_, without) = Bake(w, vehicleWater: false);
            var a = with.LastKeys.Where(k => k.Key.Layer == NavLayerMask.Infantry).ToDictionary(k => k.Key, k => k.Value.Hash);
            var b = without.LastKeys.Where(k => k.Key.Layer == NavLayerMask.Infantry).ToDictionary(k => k.Key, k => k.Value.Hash);
            Assert.NotEmpty(a);
            Assert.Equal(b.Count, a.Count);
            foreach (var (k, h) in b) Assert.Equal(h, a[k]);
            Assert.Contains(with.LastKeys, k => k.Key.Layer == NavLayerMask.Vehicle && without.LastKeys.TryGetValue(k.Key, out var o) && o.Hash != k.Value.Hash);   // the vehicle layer's river tiles did move
        }

        /// <summary>⭐ VW-3 (review #6) — a MINED ford is a composite: <c>MinefieldFord2</c> (27) on the vehicle layer, a minefield to the polygon map, and still a ford to the band rule.
        /// 🔴 Red-proof: the vehicle water stamped AFTER the minefields ⇒ the plain ford area, out of the minefield map.</summary>
        [Fact]
        public void CE3844_AMinedFord_IsAComposite_InTheMinefieldMap()
        {
            using var r = new EntityRepository();
            r.RegisterComponent<SimTransform>(); r.RegisterComponent<EntityGuid>(); r.RegisterComponent<Minefield>(); r.RegisterComponent<MinefieldKnowledge>(); r.RegisterComponent<MinefieldLanes>();
            r.RegisterManagedComponent<TestAreaOutline>();
            var field = r.CreateEntity();
            r.AddComponent(field, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            r.AddComponent(field, new Minefield { Type = MineType.AntiTank, SpacingM = 5f });
            r.AddComponent(field, new EntityGuid(new Guid("c3844000-0000-4000-8000-000000000001")));
            r.SetManagedComponent(field, new TestAreaOutline { Points = new[] { new Vector2(-30, 100), new Vector2(30, 100), new Vector2(30, 140), new Vector2(-30, 140) } });
            r.Tick();
            var w = TerrainObstacles.With(FordWorld(), Array.Empty<TerrainPrism>(), null, null, null, MinefieldSet.Of(r));
            var (nav, _) = Bake(w);
            int area = VehicleAreaAt(nav, 0.5f, 120f, -0.55f);
            Assert.Equal(WaterCrossing.Ford1Area + 1 + WaterCrossing.MinefieldOffset, area);
            Assert.True(NavDoorways.IsMinefield(area) && NavDoorways.IsVehicleWater(area));
            Assert.True(nav.TryGetNavMesh(NavLayerMask.Vehicle, out var mesh));
            var map = NavDoorways.MinefieldPolys(mesh!, w);
            Assert.True(map.Count > 0, "the vehicle layer's mined ford is in the minefield map");
        }

        /// <summary>
        /// ⭐ VW-7 (coordinator `2026-12-24`) — WHICH BODIES ARE BROOKS: a body of kind <c>stream</c> no deeper than 0.75 m; a river split into TEN reaches with no kind reads as ONE 10 m body
        /// (2·ΣA / ΣP over its reach group) — not a brook — while a 5 m one is; a pond with no kind 8 × 8 m that is shallow counts; the kinded river never. 🔴 Red-proof: the reach groups
        /// dropped (each reach measured alone) ⇒ the ten 10 × 20 m reaches read 6.7 m wide ⇒ brooks.
        /// </summary>
        [Fact]
        public void CE3844_Brooks_AreStreams_OrNarrowShallowUnkindedReachGroups()
        {
            var (w, _, _) = Baked();
            var bodies = WaterBodies.Of(w);
            TerrainSurface At(float x, float y) => TerrainWater.Of(w).At(new Vector2(x, y))!;
            Assert.True(bodies.IsBrook(At(62.5f, 0f)), "the 0.4 m stream");
            Assert.False(bodies.IsBrook(At(0.5f, 0f)), "the river (a kind, not a stream)");

            // ten 10 m × 20 m reaches of one river with no kind, and a 5 m one, both 0.4 m deep
            const int N = 401; var o = new Vector2(-200f); var z = new float[N * N];
            for (int i = 0; i < z.Length; i++)
            {
                float x = o.X + i % N, y = o.Y + i / N;
                if ((x > -100 && x < -90 && y > 0 && y < 200) || (x > 50 && x < 55 && y > 0 && y < 200)) z[i] = -0.55f;
            }
            var feats = new List<string>();
            for (int k = 0; k < 10; k++) feats.Add(Water(null, -100, k * 20, -90, (k + 1) * 20));
            feats.Add(Water(null, 50, 0, 55, 200));
            var w2 = new TerrainWorld { Name = "reaches", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z),
                                         Surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[" + string.Join(",", feats) + "]}", "reaches").Surfaces };
            var b2 = WaterBodies.Of(w2);
            TerrainSurface At2(float x, float y) => TerrainWater.Of(w2).At(new Vector2(x, y))!;
            Assert.False(b2.IsBrook(At2(-95f, 50f)), "the ten-reach 10 m river reads as one 10 m body");
            Assert.True(b2.IsBrook(At2(52.5f, 50f)), "the 5 m shallow body is a brook");
        }

        /// <summary>
        /// ⭐ <c>CE-3852</c> — A WATER CELL IS AS DEEP AS ITS DEEPEST CORNER: on the river bank (bed falling 0 → −1.05 m over y 10…13, level −0.15) the cell y 12…13 is 0.73 m deep at its centre
        /// and 0.90 m at its deep edge — it is a 1.0 m ford (band 4), not a 0.75 m one, so a 0.76 m HMMWV is not planned along its deep edge. 🔴 Red-proof: the centre's depth ⇒ band 3.
        /// </summary>
        [Fact]
        public void CE3852_AWaterCell_IsAsDeepAsItsDeepestCorner()
        {
            var w = global::CarKinem.Tests.Systems.VehicleFordingStepTests.River();
            var (min, max, cell, _, _) = TerrainWorldMesh.GroundCells(w);
            int ix = (int)MathF.Floor((0.5f - min.X) / cell), iy = (int)MathF.Floor((12.5f - min.Y) / cell);
            int area = VehicleWater.AreaOfCell(w, TerrainWater.Of(w), ShoreBand.Of(w), new List<TerrainPrism>(), min, max, cell, ix, iy, out _, out _);
            Assert.Equal(WaterCrossing.Ford1Area + 3, area);
        }
    }
}
