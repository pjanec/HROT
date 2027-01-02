using System;
using System.Numerics;
using CarKinem.Road;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Perception.Signatures;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tests.Squad;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Time;
using Fdp.Toolkit.Weather;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Tests.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13321</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §9.1, PLAN_Living_City SP-2…SP-5) — the scene plan's new EQS
    /// pieces, one rail each. The road graph is test-town's (<see cref="TestTownRoads"/>): Main Street y = 200, Cross Street x = 200, meeting at (200, 200).
    /// </summary>
    public sealed class SceneQueryTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private SpatialHashGrid _grid = SpatialHashGrid.Create(200, 200, 5f, 256, Fdp.Core.Collections.Allocator.Persistent);

        public SceneQueryTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<StanceIntent>();
            _w.RegisterComponent<EqsContextPoints>();
            _w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            _w.SetSingletonManaged(new RoadNetworkHolder(TestTownRoads.Build(), takeOwnership: true));
            _grid.Clear();
            _w.SetSingleton(new SpatialGridData { Grid = _grid });
        }

        public void Dispose()
        {
            _w.GetSingletonManaged<RoadNetworkHolder>()!.Dispose();
            _grid.Dispose();
            _w.Dispose();
        }

        private Entity At(float x, float y, bool person = false)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.Identity });
            if (person) _w.AddComponent(e, new StanceIntent { TargetStance = StanceId.Prone });
            _grid.Add(e, new Vector2(x, y));
            return e;
        }

        private static EqsSensor Ask(Entity self, float x, float y, float radius) => new()
        {
            ContextSlot0 = self, ContextPoint1 = new Vector3(x, y, 0f), ContextPointMask = EqsSensor.Point1Bit, SearchRadius = radius,
        };

        private static EqsResult[] Points(params (float x, float y)[] at)
        {
            var r = new EqsResult[at.Length];
            for (int i = 0; i < at.Length; i++) r[i] = new EqsResult { PositionX = at[i].x, PositionY = at[i].y };
            return r;
        }

        private static bool Kept(EqsResult[] c, int i) => c[i].EntityId != -1L;

        private static float Dist(in EqsResult r, float x, float y) => Vector2.Distance(new Vector2(r.PositionX, r.PositionY), new Vector2(x, y));

        /// <summary>⭐ SP-2 — road points every 10 m inside the ring, on the roads only, nearest the preferred place first; beyond the ring when asked.
        /// 🔴 Red-proof: drop the band test in <c>RoadPointsGenerator.Generate</c> ⇒ points outside the ring.</summary>
        [Fact]
        public void CE13321_RoadPoints_AreOnTheRoadsInTheBand_NearestThePreferredPlaceFirst()
        {
            var self = At(200f, 120f);
            var near = At(260f, 200f);
            var sensor = Ask(self, 200f, 200f, 50f);
            sensor.ContextSlot2 = near;
            var found = new EqsResult[64];

            int n = new RoadPointsGenerator().Generate(self, ref sensor, _w, found);

            Assert.InRange(n, 16, 24);   // four 50 m arms at 10 m
            for (int i = 0; i < n; i++)
            {
                Assert.InRange(Dist(found[i], 200f, 200f), 0f, 50.5f);
                Assert.True(MathF.Abs(found[i].PositionX - 200f) < 0.5f || MathF.Abs(found[i].PositionY - 200f) < 0.5f, "on a road");
            }
            Assert.Equal((250f, 200f), (MathF.Round(found[0].PositionX), MathF.Round(found[0].PositionY)));   // nearest the preferred place

            int m = new RoadPointsGenerator { BeyondMetres = 50f, DepthMetres = 60f }.Generate(self, ref sensor, _w, found);
            Assert.True(m > 4, $"points beyond the ring: {m}");
            for (int i = 0; i < m; i++) Assert.InRange(Dist(found[i], 200f, 200f), 99.5f, 160.5f);
        }

        /// <summary>⭐ CE-13487 — a patrol's next road point is across the district, not the next kerb. 🔴 Red-proof: <c>PreferFar</c> off the template (as it was) ⇒ the 45 m one.</summary>
        [Fact]
        public void CE13487_APatrolsNextRoadPoint_IsAcrossHisDistrict_NotTheNextKerb()
        {
            var self = At(200f, 200f);
            var sensor = Ask(self, 200f, 200f, 400f);
            var c = Points((245f, 200f), (200f, 330f), (520f, 200f));
            foreach (var score in FindPatrolRoadPoint.Build(null!).ScoreCheap!) score.ExecuteBatch(self, ref sensor, _w, c);
            Assert.True(c[2].Score > c[1].Score && c[1].Score > c[0].Score, $"{c[0].Score:F2} · {c[1].Score:F2} · {c[2].Score:F2}");
        }

        /// <summary>⭐ SP-3 — with hull lengths, a point where the vehicles cannot stand along the road is not offered.
        /// 🔴 Red-proof: skip the <c>FitsArriving</c> call ⇒ the point under the block is offered.</summary>
        [Fact]
        public void CE13321_RoadPoints_WhereTheHullDoesNotFit_AreNotOffered()
        {
            _w.RegisterManagedComponent<TerrainWorld>();
            var block = new[] { new Vector2(225, 195), new Vector2(235, 195), new Vector2(235, 205), new Vector2(225, 205) };   // across Main Street
            _w.SetSingletonManaged(new TerrainWorld
            {
                BoundsMin = new Vector2(-500), BoundsMax = new Vector2(900),
                Prisms = new[] { new TerrainPrism { Kind = TerrainPrismKind.Building, Footprint = block, BaseZ = 0, TopZ = 6, Min = new Vector2(225, 195), Max = new Vector2(235, 205) } },
            });
            var self = At(200f, 120f);
            _w.AddComponent(self, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Truck, Length = 6f, Width = 2.5f });
            _w.AddComponent(self, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 3f, Height = 2.5f });
            var sensor = Ask(self, 200f, 200f, 60f);
            var found = new EqsResult[64];

            int plain = new RoadPointsGenerator().Generate(self, ref sensor, _w, found);
            int three = new RoadPointsGenerator { HullLengths = 3f }.Generate(self, ref sensor, _w, found);

            Assert.True(three < plain, $"{three} of {plain}");
            for (int i = 0; i < three; i++) Assert.False(found[i].PositionX is > 215f and < 245f && MathF.Abs(found[i].PositionY - 200f) < 1f, "inside the block's reach");
            Assert.True(three > 8, "the clear arms still answer");
        }

        /// <summary>⭐ SP-2 — nobody standing or lying within 3 m; a vehicle there is not a person; the asking vehicle's own hull widens the radius.
        /// 🔴 Red-proof: <c>peopleOnly: false</c> ⇒ the vehicle's point is rejected too.</summary>
        [Fact]
        public void CE13321_PeopleClear_RejectsAPlaceAManLiesAt_NotOneAVehicleStandsAt()
        {
            At(100f, 100f, person: true);   // lying
            At(120f, 100f);                 // a vehicle (no stance)
            var self = At(0f, 0f);
            var sensor = Ask(self, 110f, 100f, 50f);
            var c = Points((102f, 100f), (121f, 100f), (104.5f, 100f));

            new PeopleClearTest().ExecuteBatch(self, ref sensor, _w, c);

            Assert.False(Kept(c, 0));
            Assert.True(Kept(c, 1));
            Assert.True(Kept(c, 2));   // 4.5 m off

            _w.AddComponent(self, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Truck, Length = 9f, Width = 2.5f });
            var big = Points((104.5f, 100f));
            new PeopleClearTest { CoverHull = true }.ExecuteBatch(self, ref sensor, _w, big);
            Assert.False(Kept(big, 0));   // half of 9 m + 1
        }

        /// <summary>⭐ SP-2 — never within 4 m of the lane access → CCS → exit. 🔴 Red-proof: judge only the lane's points, not its legs ⇒ the middle of a leg is kept.</summary>
        [Fact]
        public void CE13321_OffLane_KeepsTheLaneFree()
        {
            var self = At(0f, 0f);
            var lane = new EqsContextPoints { Count = 3 };
            lane.Set(0, new Vector3(0, 0, 0)); lane.Set(1, new Vector3(100, 0, 0)); lane.Set(2, new Vector3(100, 100, 0));
            var carrier = _w.CreateEntity();
            _w.AddComponent(carrier, lane);
            var sensor = Ask(self, 0f, 0f, 200f);
            var c = Points((50f, 3f), (103f, 50f), (50f, 6f), (90f, 50f));

            new OffLaneTest().ExecuteBatch(carrier, ref sensor, _w, c);

            Assert.False(Kept(c, 0));
            Assert.False(Kept(c, 1));
            Assert.True(Kept(c, 2));
            Assert.True(Kept(c, 3));
        }

        /// <summary>⭐ SP-4 — outside the sensor's hazard radius and 15 m clear of every fire. 🔴 Red-proof: ignore <c>KeepOutRadius</c> ⇒ the near point is kept.</summary>
        [Fact]
        public void CE13321_Hazard_IsKeptOutOfTheRadius_AndClearOfFire()
        {
            _w.RegisterComponent<FireState>();
            var holder = At(300f, 0f);
            var fire = new FireState();
            var spot = new FireSpot(0, 0, 0f, 2f, (SimInstant)0.0, 1000f, 1f);
            fire.TryAdd(in spot, 0.0);
            _w.AddComponent(holder, fire);
            var self = At(0f, 0f);
            var sensor = Ask(self, 100f, 0f, 500f);
            sensor.KeepOutRadius = 100f;
            var c = Points((150f, 0f), (250f, 0f), (285f, 0f), (320f, 0f));

            new HazardTest().ExecuteBatch(self, ref sensor, _w, c);

            Assert.False(Kept(c, 0));   // 50 m from the scene
            Assert.True(Kept(c, 1));    // 150 m out, far from the fire
            Assert.False(Kept(c, 2));   // 15 m from the fire's edge and less
            Assert.True(Kept(c, 3));    // 18 m beyond
        }

        /// <summary>⭐ SP-3 — a casualty station is within 30 m of a road. 🔴 Red-proof: keep every candidate ⇒ the field point is kept.</summary>
        [Fact]
        public void CE13321_RoadNear_KeepsOnlyPlacesByARoad()
        {
            var self = At(0f, 0f);
            var sensor = Ask(self, 200f, 200f, 100f);
            var c = Points((150f, 225f), (150f, 240f), (320f, 200f));

            new RoadNearTest().ExecuteBatch(self, ref sensor, _w, c);

            Assert.True(Kept(c, 0));
            Assert.False(Kept(c, 1));
            Assert.Equal(TestTownHasEast(320f), Kept(c, 2));   // past the street's end: rejected only when the street ends first
        }

        private bool TestTownHasEast(float x)
        {
            var holder = _w.GetSingletonManaged<RoadNetworkHolder>()!;
            using var lease = holder.Borrow();
            var roads = lease.Value;
            for (int s = 0; s < roads.Segments.Length; s++)
            {
                RoadWalk.Box(roads.Segments[s], out _, out var max);
                if (max.X >= x - 30f && MathF.Abs(max.Y - 200f) < 1f) return true;
            }
            return false;
        }

        /// <summary>⭐ SP-5 — upwind of the scene scores; with no wind it adds nothing. 🔴 Red-proof: score toward the wind ⇒ the downwind point wins.</summary>
        [Fact]
        public void CE13321_Upwind_ScoresTheSideTheWindComesFrom_AndNothingInACalm()
        {
            _w.RegisterComponent<ScenarioClock>();
            _w.RegisterComponent<WeatherConditions>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, ScenarioClock.Default);
            var weather = WeatherConditions.Standard;
            weather.SetWind(0, 3f, 270f, 6f, 0f);   // from the west, at the ground
            weather.WindCount = 1;
            _w.AddComponent(env, weather);
            var self = At(0f, 0f);
            var sensor = Ask(self, 200f, 200f, 100f);
            var c = Points((150f, 200f), (250f, 200f));

            new UpwindScoreTest { Weight = 1f }.ExecuteBatch(self, ref sensor, _w, c);

            Assert.True(c[0].Score > 0.9f && c[1].Score < 0.1f, $"west {c[0].Score}, east {c[1].Score}");

            var calm = weather;
            calm.WindCount = 0;
            _w.SetComponent(env, calm);
            var again = Points((150f, 200f), (250f, 200f));
            new UpwindScoreTest { Weight = 1f }.ExecuteBatch(self, ref sensor, _w, again);
            Assert.Equal(0f, again[0].Score);
            Assert.Equal(0f, again[1].Score);
        }

        /// <summary>⭐ SP-3 — near the centre of the people DOWN, not of everyone. 🔴 Red-proof: count the standing men too ⇒ the east point wins.</summary>
        [Fact]
        public void CE13321_NearCasualties_ScoresTheCentreOfTheMenDown()
        {
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            Entity Man(float x, float health)
            {
                var e = At(x, 200f, person: true);
                _w.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
                return e;
            }
            Man(160f, 0f); Man(170f, 0f);
            for (int i = 0; i < 6; i++) Man(240f + i, 100f);
            var self = At(0f, 0f);
            var sensor = Ask(self, 200f, 200f, 100f);
            var c = Points((165f, 200f), (243f, 200f));

            new NearCasualtiesScoreTest().ExecuteBatch(self, ref sensor, _w, c);

            Assert.True(c[0].Score > c[1].Score, $"{c[0].Score} vs {c[1].Score}");
        }

        /// <summary>⭐ SP-4 — the hazard radius is the larger of the charge's reach and the standoff for the device. 🔴 Red-proof: take the smaller.</summary>
        [Fact]
        public void CE13321_SceneHazard_TakesTheLargerOfTheChargeAndTheStandOff()
        {
            var sop = new SecondaryStandOffDto();
            Assert.Equal(100f, SceneHazard.RadiusM(new WarheadDto { BlastInjuryRadiusM = 40f }, SecondaryDevice.PersonBorne, sop));
            Assert.Equal(200f, SceneHazard.RadiusM(null, SecondaryDevice.VehicleBorne, sop));
            Assert.Equal(400f, SceneHazard.RadiusM(null, SecondaryDevice.Unknown, sop));
            Assert.Equal(250f, SceneHazard.RadiusM(new WarheadDto { BlastInjuryRadiusM = 250f }, SecondaryDevice.VehicleBorne, sop));
        }
    }
}
