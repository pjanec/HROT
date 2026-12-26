using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation.Recast
{
    /// <summary>
    /// ⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5, VW-6, VW-6b, VW-6c, VW-8; §9 V-3 — the parts that need no fordable bank) — the vehicle layer's water areas
    /// (16…35) on a flat test mesh with ONE stripe of a water area across it (⏳ no real bake stamps them until V-2, held at V-0 §12): closed to every default query, opened by band and order
    /// through ONE composed filter, and the band set from <see cref="Locomotion"/> on a node with no <see cref="VehicleParams"/>.
    /// </summary>
    public sealed class VehicleWaterFilterTests
    {
        private const uint Veh = (uint)NavLayerMask.Vehicle;
        private static uint Band(int b) => NavLayerSelection.BandBits(b);
        private const uint Order = NavLayerSelection.WaterModifier;

        private static readonly Vector3 West = new(5f, 10f, 0f), East = new(55f, 10f, 0f), InStripe = new(33f, 10f, 0f);

        /// <summary>A 60 × 20 m flat ground on the vehicle layer, the stripe x 30…36 (the whole width, so a crossing must pass it) stamped <paramref name="area"/>.</summary>
        internal static DotRecastNavmeshProvider Stripe(int area)
        {
            float[] verts = { 0f, 0f, 0f, 60f, 0f, 0f, 60f, 0f, 20f, 0f, 0f, 20f };
            int[] idx = { 0, 2, 1, 0, 3, 2 };
            var vol = new NavDoorways.Volume(-1, new[] { 30f, 0f, -1f, 36f, 0f, -1f, 36f, 0f, 21f, 30f, 0f, 21f }, -1f, 1f) { Area = area };
            var meshes = new RecastNavmeshBaker().Bake(verts, idx, NavLayerMask.Vehicle, new[] { vol });
            var world = new TerrainWorld { Name = "stripe", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(60f, 20f) };
            return new DotRecastNavmeshProvider(meshes, world, Array.Empty<NavDoorways.Volume>());
        }

        private static int Ford(int band) => WaterCrossing.Ford1Area + band - 1;
        private static int Brook(int band) => WaterCrossing.Brook1Area + band - 1;

        /// <summary>
        /// ⭐ VW-6 / R-3132 — WHO crosses WHAT: a ford (0.75 m) only with the order and a deep enough band; a brook (0.5 m) by band alone; deep water only a floater; a mined ford is a ford AND
        /// a minefield; with no band nothing. 🔴 Red-proofs: the base filter's vehicle-water test dropped ⇒ the plain vehicle crosses; <c>Opens</c> ignoring the order ⇒ the unordered truck fords.
        /// </summary>
        [Theory]
        // area, mask, crosses
        [InlineData(18, 0u, false)]                                   // a plain vehicle mask: closed
        [InlineData(18, 5u, false)]                                   // band 5, NO order: a ford wants the order
        [InlineData(18, 5u | 0x80u, true)]                            // band 5 + the order: fords 0.75 m
        [InlineData(18, 2u | 0x80u, false)]                           // band 2 (0.5 m) + the order: too deep
        [InlineData(18, 7u, true)]                                    // a floater: unordered (VW-6a's lean)
        [InlineData(24, 2u, true)]                                    // a 0.5 m brook, band 2, no order: R-3132's brook
        [InlineData(24, 1u, false)]                                   // band 1 (0.3 m): too deep for it
        [InlineData(24, 0u, false)]                                   // no band
        [InlineData(22, 6u | 0x80u, false)]                           // deep water: no ford band reaches it
        [InlineData(22, 7u, true)]                                    // … a floater does
        [InlineData(27, 2u | 0x80u, true)]                            // a MINED 0.5 m ford (the composite of 17): a ford to the band rule
        [InlineData(27, 0u, false)]
        public void CE3842_TheVehicleLayersWater_OpensByBandAndOrder(int area, uint code, bool crosses)
        {
            var nav = Stripe(area);
            uint mask = Veh | Band((int)(code & 0x7u)) | ((code & 0x80u) != 0 ? Order : 0u);
            Assert.Equal(crosses, nav.PathExists(West, East, mask));
            Assert.True(nav.PathExists(West, new Vector3(25f, 10f, 0f), Veh), "the dry ground is walkable to everyone");
        }

        /// <summary>A mined vehicle-water area is a minefield AND vehicle water (the composites 26…35); the infantry band's areas are not vehicle water.</summary>
        [Fact]
        public void CE3842_AMinedFord_IsAMinefieldAndVehicleWater_TheInfantrysWaterIsNot()
        {
            for (int a = 26; a <= 35; a++) { Assert.True(NavDoorways.IsMinefield(a), $"area {a}"); Assert.True(NavDoorways.IsVehicleWater(a), $"area {a}"); }
            for (int a = 16; a <= 25; a++) { Assert.False(NavDoorways.IsMinefield(a), $"area {a}"); Assert.True(NavDoorways.IsVehicleWater(a), $"area {a}"); }
            for (int a = NavDoorways.ShallowArea; a <= NavDoorways.HullArea; a++) Assert.False(NavDoorways.IsVehicleWater(a), $"area {a}");
            Assert.False(NavDoorways.IsVehicleWater(NavDoorways.GroundArea));
        }

        /// <summary>
        /// ⭐ VW-6b — EQS, PLACEMENT AND COVER NEVER RETURN A POINT IN VEHICLE WATER, even for a vehicle whose band OPENS a brook: the EQS reachability (<c>PathExists</c>) with the default
        /// mask, a placement (<c>ProjectToNavmesh</c>), cover sampling (<c>SampleNavmeshPoints</c>) and a snap (<c>ProjectNear</c>) each read the base filter. 🔴 Red-proof: the base filter's
        /// vehicle-water test dropped ⇒ each finds the stripe.
        /// </summary>
        [Fact]
        public void CE3842_EqsPlacementAndCover_NeverReturnAPointInVehicleWater()
        {
            var nav = Stripe(Brook(2));
            static bool Inside(Vector3 p) => p.X > 30.2f && p.X < 35.8f;
            Assert.False(nav.PathExists(West, InStripe, Veh), "EQS: a point in the brook is not reachable by the default mask");
            foreach (uint m in new[] { Veh, Veh | Band(2) })
            {
                if (nav.ProjectToNavmesh(InStripe, out var placed, m)) Assert.False(Inside(placed), $"placement put a vehicle in the brook at {placed}");
                Assert.False(nav.ProjectNear(InStripe, 0.5f, out _, m), "a snap inside the brook");
                Span<Vector3> pts = stackalloc Vector3[64];
                int n = nav.SampleNavmeshPoints(new Vector3(26f, 10f, 0f), 12f, pts, m);   // round a point on the dry ground beside the brook — the brook is within reach
                Assert.True(n > 0, "cover sampling finds the dry ground");
                for (int i = 0; i < n; i++) Assert.False(Inside(pts[i]), $"a cover sample in the brook at {pts[i]}");
            }
            Assert.True(nav.PathExists(West, InStripe, Veh | Band(2)), "… the vehicle's own route plans into it (the brook is open to band 2)");
        }

        /// <summary>
        /// ⭐ VW-6c — ONE filter per COMPOSED key: a tracked vehicle with an authored woods factor, a band and an order keeps ALL FOUR in its filter (⛔ before, the order took the plain filter and
        /// dropped the woods factor and the tracked rule); the same key gives the same filter; a warm ask allocates nothing (R-220). 🔴 Red-proof: the composed filter built from the plain
        /// <c>Filter</c> ⇒ its woods cost is the wheeled 0.
        /// </summary>
        [Fact]
        public void CE3842_TheFilterCache_KeepsBandOrderTrackedAndWoods_InOneFilter()
        {
            var nav = Stripe(Ford(3));
            uint woods = NavLayerSelection.WoodsFactorBits(0.5f);
            uint all = Veh | NavLayerSelection.TrackedModifier | woods | Band(5) | Order;
            var f = nav.FilterFor(null, all)!;
            Assert.Equal(NavLayerSelection.WoodsCostOf(all), f.WoodsCost, 3);
            Assert.Equal(5, f.FordBand);
            Assert.True(f.OpensWater);
            var tracked = nav.FilterFor(null, Veh | NavLayerSelection.TrackedModifier | Band(5) | Order)!;
            Assert.Equal(DoorAwareQueryFilter.TrackedWoodsCost, tracked.WoodsCost, 3);
            Assert.Equal(5, tracked.FordBand);
            var plainBand = nav.FilterFor(null, Veh | Band(4))!;
            Assert.Equal(4, plainBand.FordBand);
            Assert.False(plainBand.OpensWater);
            Assert.Same(f, nav.FilterFor(null, all));
            Assert.Equal(0, nav.FilterFor(null, Veh)!.FordBand);   // the default: closed
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) { nav.FilterFor(null, all); nav.FilterFor(null, Veh | Band(4)); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐ VW-5 — the band rides the request's mask, set by <see cref="NavLayerSelection.For"/> from <see cref="Locomotion"/> on a node with NO <see cref="VehicleParams"/> (CE-3730): a Patriot
        /// truck (1.2 m) band 5, a HMMWV (0.76) band 3, an unauthored tracked hull (1.0) band 4, a motorcycle (0.3) band 1, an amphibian band 7; a person none. 🔴 Red-proof: <c>For</c> without the
        /// band ⇒ every row reads 0.
        /// </summary>
        [Theory]
        [InlineData(LocomotionClass.Wheeled, 1.2f, 5)]
        [InlineData(LocomotionClass.Wheeled, 0.76f, 3)]
        [InlineData(LocomotionClass.Tracked, 0f, 4)]
        [InlineData(LocomotionClass.Wheeled, 0.3f, 1)]
        [InlineData(LocomotionClass.Amphibious, 0f, 7)]
        public void CE3842_TheBandRidesTheMask_FromLocomotion_WithNoVehicleParams(LocomotionClass cls, float depth, int band)
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Locomotion>();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavAgentProfile>();
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            var t = new TkbTemplate("type", 9801);
            t.AddDescriptor(new LocomotionDto { Class = cls, FordingDepthM = depth });
            new LocomotionTkbTranslator().Inject(repo, e, t);
            uint mask = (uint)NavLayerSelection.For(repo, e, 0);
            Assert.NotEqual(0u, mask & Veh);
            Assert.Equal(band, NavLayerSelection.BandOf(mask));
        }

        /// <summary>A person's mask carries no band (he plans on the infantry layer's own water).</summary>
        [Fact]
        public void CE3842_APersonsMask_CarriesNoBand()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Locomotion>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<NavAgentProfile>();
            var man = repo.CreateEntity();
            repo.AddComponent(man, new VehicleParams { Class = VehicleClass.Pedestrian });
            repo.AddComponent(man, new Locomotion { Class = LocomotionClass.Pedestrian });
            Assert.Equal(0, NavLayerSelection.BandOf((uint)NavLayerSelection.For(repo, man, 0)));
        }

        /// <summary>⭐ VW-1 / VW-8 — the rule's own numbers: bands round DOWN; every price ≥ 1 (the A* heuristic stays admissible); a ford ×2 up to half the type's depth, ×4 deeper; a floater ×3 afloat.</summary>
        [Fact]
        public void CE3842_WaterCrossing_BandsRoundDown_AndEveryPriceIsAtLeastOne()
        {
            Assert.Equal(0, WaterCrossing.BandOf(0.2f, false));
            Assert.Equal(1, WaterCrossing.BandOf(0.3f, false));
            Assert.Equal(2, WaterCrossing.BandOf(0.7f, false));
            Assert.Equal(3, WaterCrossing.BandOf(0.76f, false));
            Assert.Equal(4, WaterCrossing.BandOf(1.07f, false));
            Assert.Equal(5, WaterCrossing.BandOf(1.2f, false));
            Assert.Equal(6, WaterCrossing.BandOf(1.4f, false));
            // ⭐ CE-3865 — every fleet figure crosses water of its own depth (1.07 rounds down to 1.0, the one margin)
            foreach (var depth in new[] { 0.3f, 0.7f, 0.76f, 1.0f, 1.2f, 1.4f })
                Assert.True(WaterCrossing.BandTopM[WaterCrossing.AreaOf(depth, false) - WaterCrossing.Ford1Area] <= depth + 1e-4f, $"{depth}");
            Assert.Equal(6, WaterCrossing.BandOf(3f, false));
            Assert.Equal(7, WaterCrossing.BandOf(0f, true));
            Assert.Equal(Locomotions.AmphibiousFloatDepthM, WaterCrossing.FloatDepthM);
            for (int area = WaterCrossing.FirstArea; area <= WaterCrossing.LastArea; area++)
                for (int band = 1; band <= 7; band++)
                    Assert.True(WaterCrossing.CostOf(area, band) >= 1f, $"area {area} band {band}");
            Assert.Equal(WaterCrossing.ShallowFordCost, WaterCrossing.CostOf(Ford(1), 5));   // 0.3 m ≤ half of 1.2 m
            Assert.Equal(WaterCrossing.DeepFordCost, WaterCrossing.CostOf(Ford(2), 5));      // 0.7 m > 0.6 m
            Assert.Equal(WaterCrossing.AfloatCost, WaterCrossing.CostOf(Ford(6), 7));        // 1.4 m: deeper than the float depth
            Assert.Equal(WaterCrossing.AfloatCost, WaterCrossing.CostOf(WaterCrossing.DeepWaterArea, 7));
            Assert.Equal(WaterCrossing.ShallowFordCost, WaterCrossing.CostOf(Ford(1), 7));   // the amphibian drives a shallow ford
            Assert.Equal(1f, WaterCrossing.CostOf(NavDoorways.GroundArea, 5));
        }
    }
}
