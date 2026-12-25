using System;
using System.Globalization;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkits.Tests.Navigation.Recast
{
    /// <summary>
    /// ⭐⭐ <c>CE-3856</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md A-1, VW-11, VW-11a) — the AMPHIBIAN as a mover: tracks as a fact, the vehicle layer with band 7, a deep reach
    /// crossed in one query. A river across y 0…60 (level 0): banks falling 2.5 m over 15 m (1 : 6) to a reach 2.5 m deep (y 15…45); flat land at 1 m, 1 m cells.
    /// </summary>
    public sealed class AmphibianTests
    {
        internal static TerrainWorld DeepRiver()
        {
            const int N = 241; var o = new Vector2(-120f); var z = new float[N * N];
            for (int i = 0; i < z.Length; i++) { float y = o.Y + i / N; z[i] = y < 0f || y > 60f ? 0f : y < 15f ? -2.5f * y / 15f : y > 45f ? -2.5f * (60f - y) / 15f : -2.5f; }
            string json = "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":0},"
                        + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-120,0],[120,0],[120,60],[-120,60],[-120,0]]]}}]}";
            return new TerrainWorld { Name = "deep", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z), Surfaces = TerrainWorldParser.Parse(json, "deep").Surfaces };
        }

        private static DotRecastNavmeshProvider? s_nav;
        private static readonly object Gate = new();
        private static DotRecastNavmeshProvider Nav()
        {
            lock (Gate) return s_nav ??= Assert.IsType<DotRecastNavmeshProvider>(new RecastNavmeshFactory
                { TileCache = new NavTileCache(null), Layers = NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f }.Build(DeepRiver()));
        }

        /// <summary>
        /// ⭐ A-1 — an amphibian (band 7, on tracks) crosses the 2.5 m reach in ONE query, nearly straight (the 80 m across, not a detour — there is none); a tank (1.2 m) cannot,
        /// ordered or not (deep water is closed but to a floater). 🔴 Red-proof: deep water closed to band 7 ⇒ the amphibian finds no path.
        /// </summary>
        [Fact]
        public void CE3856_AnAmphibian_CrossesADeepReach_InOneQuery_ATankCannot()
        {
            var nav = Nav();
            var from = new Vector3(0f, -20f, 0f); var to = new Vector3(0f, 80f, 0f);
            uint amphibian = (uint)NavLayerMask.Vehicle | NavLayerSelection.TrackedModifier | NavLayerSelection.BandBits(WaterCrossing.Floats);
            var wp = new NavWaypoint[256];
            int n = nav.PlanPath(from, to, wp, amphibian);
            Assert.True(n >= 2, "the amphibian has a path");
            float len = 0f; for (int i = 1; i < n; i++) len += Vector3.Distance(wp[i - 1].Position, wp[i].Position);
            Assert.True(Vector2.Distance(new Vector2(wp[n - 1].Position.X, wp[n - 1].Position.Y), new Vector2(to.X, to.Y)) < 2f, "it reaches the far bank");
            Assert.True(len < 110f, $"one crossing, {len:0} m for 100");
            uint tank = (uint)NavLayerMask.Vehicle | NavLayerSelection.TrackedModifier | NavLayerSelection.BandBits(WaterCrossing.BandOf(1.2f, false));
            Assert.False(nav.PathExists(from, to, tank), "a tank cannot cross 2.5 m");
            Assert.False(nav.PathExists(from, to, tank | NavLayerSelection.WaterModifier), "ordered neither");
        }

        /// <summary>⭐ VW-11a — "on tracks" is a FACT: an amphibian with <c>Locomotion.Tracks</c> has tracks (so it plans with the tracked modifier), a wheeled one does not; a Tracked class always does.
        /// 🔴 Red-proof: <c>HasTracks</c> reading the class alone ⇒ the AAV7 is not tracked.</summary>
        [Fact]
        public void CE3856_TracksAreAFact_TheAav7PlansTracked_WithBandSeven()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<Locomotion>(); repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<VehicleState>();
            Entity Make(LocomotionClass c, byte tracks)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new Locomotion { Class = c, Tracks = tracks });
                repo.AddComponent(e, new VehicleParams { Class = VehicleClass.Tank });
                repo.AddComponent(e, new VehicleState());
                return e;
            }
            var aav7 = Make(LocomotionClass.Amphibious, 1); var wheeledAmphibian = Make(LocomotionClass.Amphibious, 0); var tank = Make(LocomotionClass.Tracked, 0);
            Assert.True(Locomotions.HasTracks(repo, aav7));
            Assert.False(Locomotions.HasTracks(repo, wheeledAmphibian));
            Assert.True(Locomotions.HasTracks(repo, tank));
            uint mask = (uint)NavLayerSelection.For(repo, aav7, 0u);
            Assert.True((mask & NavLayerSelection.TrackedModifier) != 0, "the AAV7 plans tracked");
            Assert.Equal(WaterCrossing.Floats, NavLayerSelection.BandOf(mask));
        }
    }
}
