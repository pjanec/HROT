using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐ <c>CE-13142</c> (DESIGN_Airfields_And_Runways §19) — a plane goes home: a free spot, one landing move, the divert after five minutes, the turnaround.</summary>
    [Collection("SerialTests")]
    public sealed class ReturnToBaseTests : IDisposable
    {
        private static readonly Vector3 West = new(0, 0, 0), East = new(2000, 0, 0), West2 = new(0, 3000, 0), East2 = new(1600, 3000, 0);
        private readonly EntityRepository _w = new();
        private Entity _plane;
        private double _t;

        public ReturnToBaseTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<Locomotion>(); _w.RegisterComponent<FlightState>(); _w.RegisterComponent<FlightParams>(); _w.RegisterComponent<DroneBattery>();
            _w.RegisterComponent<NavigationIntent>(); _w.RegisterComponent<NavigationStatus>(); _w.RegisterComponent<LocomotionChannel>(); _w.RegisterComponent<BehaviorState>();
            _w.RegisterComponent<HomeRunway>(); _w.RegisterComponent<CoverClaim>(); _w.RegisterComponent<WeaponState>(); _w.RegisterComponent<WeaponAmmo>(); _w.RegisterComponent<WeaponMountInfo>();
            _w.RegisterComponent<PartMetadata>(); _w.RegisterComponent<BehaviorOwnedPart>(); _w.RegisterComponent<EqsSensor>(); _w.RegisterComponent<EqsCognitiveBuffer>();
            _plane = Plane(new Vector3(9000, 0, 600));
        }

        public void Dispose() => _w.Dispose();

        private Entity Plane(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.FixedWing });
            _w.AddComponent(e, new FlightState { Airborne = 1 });
            _w.AddComponent(e, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 200f, CruiseSpeedMps = 150f, StallSpeedMps = 60f, EnduranceSeconds = 1000f, LandingRunM = 750f, TurnaroundSeconds = 100f }));
            _w.AddComponent(e, new DroneBattery { Remaining01 = 1f });
            _w.AddComponent(e, new NavigationIntent()); _w.AddComponent(e, new NavigationStatus()); _w.AddComponent(e, new LocomotionChannel());
            _w.AddComponent(e, new BehaviorState { InstanceId = 3 });
            _w.AddComponent(e, new HomeRunway { RunwayA = West, RunwayB = East });
            return e;
        }

        private NodeStatus Step(ref ReturnToBaseState s, double dt = 1)
        {
            _t += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _t, DeltaTime = (float)dt, TimeScale = 1f });
            var status = ReturnToBaseBehavior.Return(ref s, _plane, _w);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetCommandBuffer()).Playback(_w);   // the tick's end: an answered question goes
            return status;
        }

        /// <summary>Answers the plane's one open question with these points (the runway halves carry the pair's flags and scores).</summary>
        private EqsSensor Answer(params EqsResult[] results)
        {
            foreach (var e in _w.Query().With<EqsSensor>().With<EqsCognitiveBuffer>().Build())
            {
                var sensor = _w.GetComponentRO<EqsSensor>(e);
                var b = new EqsCognitiveBuffer { Count = results.Length, LastUpdateTick = 1 };
                for (int i = 0; i < results.Length; i++) b.GetSpanRW()[i] = results[i];
                _w.SetComponent(e, b);
                return sensor;
            }
            Assert.Fail("it asked nothing");
            return default;
        }

        private static EqsResult At(Vector3 p, short flag = 0, float score = 1f) => new() { EntityId = 0, PositionX = p.X, PositionY = p.Y, PositionZ = p.Z, Flags = flag, FlagsMeaningful = flag, Score = score };
        private unsafe MoveToParams Move() { var ch = _w.GetComponentRO<LocomotionChannel>(_plane); return *(MoveToParams*)ch.Params; }
        private void Flown(NodeStatus s) => _w.GetComponentRW<LocomotionChannel>(_plane).Status = s;
        private void Fly(Vector3 to) => _w.GetComponentRW<SimTransform>(_plane).Position = to;

        /// <summary>Asked at its home runway, it takes the first spot no other plane going home holds, and gives ONE landing move there. 🔴 Red-proof: <c>Taken ⇒ false</c> ⇒ the held spot ⇒ red.</summary>
        [Fact]
        public void ItLandsOnTheFirstSpotNoOtherPlaneHolds()
        {
            var other = Plane(new Vector3(5000, 0, 600));
            _w.AddComponent(other, new CoverClaim { Use = ClaimUse.Landing, Hide = new Vector3(12, -60, 0) });
            var s = default(ReturnToBaseState);
            Assert.Equal(NodeStatus.Running, Step(ref s));
            var asked = Answer(At(new Vector3(12, -60, 0)), At(new Vector3(37, -60, 0)));
            Assert.Equal((FindParkingSpots.BlueprintId, West), (asked.BlueprintId, (Vector3)asked.ContextPoint1));
            Step(ref s);
            var m = Move();
            Assert.Equal((byte)NavigationBackend.AirfieldLanding, m.BackendForce);
            Assert.Equal(new Vector3(37, -60, 0), (Vector3)m.Destination);
            int open = 0; foreach (var _ in _w.Query().With<EqsSensor>().Build()) open++;
            Assert.Equal(0, open);                                                               // the question is cleaned up
            uint id = _w.GetComponentRO<LocomotionChannel>(_plane).ActionInstanceId;
            for (int i = 0; i < 20; i++) Step(ref s);
            Assert.Equal(id, _w.GetComponentRO<LocomotionChannel>(_plane).ActionInstanceId);     // one move, not one a tick
        }

        /// <summary>
        /// ⭐ <c>CE-13150</c> (Airfields §20) — two HELICOPTERS that chose one spot in the same tick: the older claim's lower index keeps it, the other asks again and takes the next. Each moves straight to its spot (an
        /// ordinary move, no landing procedure) and names no runway; its claim is live while it flies in. With every spot held it stays and asks again. 🔴 Red-proofs: <c>Yields ⇒ false</c> ⇒ both on one spot · the claim
        /// not refreshed ⇒ it lapses.
        /// </summary>
        [Fact]
        public void TwoHelicopters_TakeTwoSpots_AndNoRunway()
        {
            Vector3 one = new(12, -60, 0), two = new(37, -60, 0);
            Entity a = Plane(new Vector3(900, 0, 100)), b = Plane(new Vector3(900, 50, 100));
            foreach (var h in new[] { a, b }) _w.SetComponent(h, new Locomotion { Class = LocomotionClass.Rotorcraft });
            ReturnToBaseState sa = default, sb = default;
            void Tick(double dt = 1) { _plane = a; Step(ref sa, dt); _plane = b; Step(ref sb, 0); }
            void AnswerAll(params EqsResult[] r)
            {
                foreach (var e in _w.Query().With<EqsSensor>().With<EqsCognitiveBuffer>().Build())
                {
                    var buf = new EqsCognitiveBuffer { Count = r.Length, LastUpdateTick = 1 };
                    for (int i = 0; i < r.Length; i++) buf.GetSpanRW()[i] = r[i];
                    _w.SetComponent(e, buf);
                }
            }
            Tick(); AnswerAll(At(one), At(two));
            _plane = a; Step(ref sa);
            _w.RemoveComponent<CoverClaim>(a);                                                   // as the parallel phase shows it: neither sees the other's claim of this tick
            _plane = b; Step(ref sb, 0);
            _w.AddComponent(a, _w.GetComponentRO<CoverClaim>(b));
            Assert.Equal((one, one), (_w.GetComponentRO<CoverClaim>(a).Hide, _w.GetComponentRO<CoverClaim>(b).Hide));

            Tick();
            Assert.Equal((1, 0), (sa.Stage, sb.Stage));                                          // b gives way
            Tick(); AnswerAll(At(one)); Tick();
            Assert.Equal(0, sb.Stage);                                                           // the only spot is held: it asks again
            Tick(); AnswerAll(At(one), At(two)); Tick();
            _plane = b;
            Assert.Equal((two + new Vector3(0, 0, ReturnToBaseBehavior.OverSpotM), (byte)0), ((Vector3)Move().Destination, Move().BackendForce));   // over it first
            for (int i = 0; i < 10; i++) Tick();
            foreach (var (h, spot) in new[] { (a, one), (b, two) })
            {
                var c = _w.GetComponentRO<CoverClaim>(h);
                Assert.Equal((ClaimUse.Parked, spot, Vector3.Zero, Vector3.Zero), (c.Use, c.Hide, c.RunwayA, c.RunwayB));
                Assert.True(c.Until > (Fdp.Core.SimInstant)_t, "the claim lapsed in flight");
            }
            Flown(NodeStatus.Success); Tick(); _plane = b;                                       // over the spot ⇒ straight down on it, then the turnaround
            Assert.Equal((two, 1), ((Vector3)Move().Destination, sb.Stage));
            Flown(NodeStatus.Success); Tick();
            Assert.Equal(2, sb.Stage);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14032</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §77) — a HELICOPTER away on a sortie keeps its home on the ship that sails on: 120 m later its home still names her runway, and a
        /// spot of it is a place in HER frame. 🔴 Red-proof: <c>TrackHome</c> not run (as it was: planes only) ⇒ the home stays where she lay ⇒ red. 📐 It then found no spot and hovered for good.
        /// </summary>
        [Fact]
        public void CE14032_AHelicoptersHome_FollowsItsShip_WhileItIsAway()
        {
            string folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            _w.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>(); _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>(); _w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _w.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { BoundsMin = new(-500, -500), BoundsMax = new(6000, 6000), Prisms = Array.Empty<Fdp.Toolkit.Terrain.TerrainPrism>(), SourceFolder = folder });
            var ship = _w.CreateEntity();
            _w.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            _w.AddComponent(ship, new SimTransform { Position = new Vector3(5000f, 5000f, 0f), Rotation = Quaternion.Identity });
            var heli = Plane(new Vector3(9000, 0, 600));
            _w.SetComponent(heli, new Locomotion { Class = LocomotionClass.Rotorcraft });
            _w.AddComponent(heli, new HomeRunway { RunwayA = new Vector3(4840f, 5000f, 19.54f), RunwayB = new Vector3(5150f, 5000f, 19.54f) });
            var use = new AirfieldUseSystem();
            for (int i = 1; i <= 240; i++)
            {
                _w.GetComponentRW<SimTransform>(ship).Position = new Vector3(5000f + 0.5f * i, 5000f, 0f);   // 30 kn at 30 Hz
                use.Execute(_w, 1f / 30f);
            }
            var home = _w.GetComponent<HomeRunway>(heli);
            Assert.Equal(4960f, home.RunwayA.X, 1);
            Assert.Equal(5270f, home.RunwayB.X, 1);
            Assert.True(Airfields.SpotOnDeck(_w, home.RunwayA, home.RunwayB, new Vector3(5120f, 5000f, 19.54f), out var hers, out var local));
            Assert.Equal(ship, hers);
            _w.GetComponentRW<SimTransform>(ship).Position = new Vector3(5400f, 5000f, 0f);
            Assert.True(Airfields.PoseOf(_w, ship, out var pose));
            Assert.Equal(400f, pose.ToWorld(local).X - 5000f - local.X, 1);   // the same place on her, wherever she is
        }

        /// <summary>⭐ <c>CE-13143</c> — a plane PARKED at the start (no phase yet, its reference point 1.75 m up on its gear) is on the ground: its standing orders do not send it home. 🔴 Red-proof: the helicopters' 1.5 m for it ⇒ it "goes home".</summary>
        [Theory, InlineData(1.75f, false), InlineData(4f, false), InlineData(60f, true)]
        public void AParkedPlane_IsNotSentHome(float height, bool flying)
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,60,60],\"groundZ\":0},\"features\":[]}"));
            Fly(new Vector3(30, 30, height));
            Assert.Equal(flying, ReturnToBaseBehavior.InTheAirWithAHome(_plane, _w));
        }

        /// <summary>⭐ <c>CE-13150</c> — a type with no flight model (the static UH-60, 400) given the order fails it. 🔴 Red-proof: the check dropped ⇒ the MoveTo executor throws on its missing <c>NavigationIntent</c> and the program dies.</summary>
        [Fact]
        public void ABodyThatCannotMove_FailsTheOrder()
        {
            _w.RemoveComponent<NavigationIntent>(_plane);
            var s = default(ReturnToBaseState);
            Assert.Equal(NodeStatus.Failure, Step(ref s));
        }

        /// <summary>Nobody answers: after ten seconds it lands all the same, no spot chosen.</summary>
        [Fact]
        public void WithNoAnswer_ItLandsAnyway()
        {
            var s = default(ReturnToBaseState);
            for (int i = 0; i < 9; i++) { Step(ref s); Assert.Equal(0, s.Stage); }
            for (int i = 0; i < 4; i++) Step(ref s);
            Assert.Equal(1, s.Stage);
            Assert.Equal(Vector3.Zero, (Vector3)Move().Destination);
        }

        /// <summary>
        /// ⭐ R-5 — five minutes near the gate and still up ⇒ a new landing at the nearest OTHER runway, named on its own claim, and <see cref="AirfieldUse"/> keeps to it though home is another; not before the five minutes, and not low over
        /// the runway. 🔴 Red-proofs: take the first pair whatever it is ⇒ home again · <c>RunwayOf</c> reads home first ⇒ the end is home's.
        /// </summary>
        [Fact]
        public void HeldFiveMinutes_ItDivertsToTheNearestOtherRunway()
        {
            var s = default(ReturnToBaseState);
            Step(ref s); Answer(At(new Vector3(12, -60, 0))); Step(ref s);
            Fly(new Vector3(-3000, 0, 300));
            for (int i = 0; i < 299; i++) Step(ref s);
            Assert.Equal((byte)0, s.Diverting);
            Fly(new Vector3(-100, 0, 40)); for (int i = 0; i < 10; i++) Step(ref s);
            Assert.Equal((byte)0, s.Diverting);                                                  // 40 m over the threshold: it lands
            Fly(new Vector3(-3000, 0, 300)); Step(ref s);
            var asked = Answer(At(West, EqsRunway.First, 8f), At(East, EqsRunway.Second, 7f), At(West2, EqsRunway.First, 6f), At(East2, EqsRunway.Second, 5f));
            Assert.Equal(FindRunways.BlueprintId, asked.BlueprintId);
            Step(ref s);
            Assert.Equal((1, West2, East2), (s.Diverts, s.RunwayA, s.RunwayB));
            Step(ref s); Assert.Equal(West2, (Vector3)Answer(At(new Vector3(12, 2940, 0))).ContextPoint1);
            Step(ref s);
            Assert.Equal(new Vector3(12, 2940, 0), (Vector3)Move().Destination);
            Assert.True(AirfieldUse.RunwayOf(_w, _plane, _w.GetComponentRO<SimTransform>(_plane).Position, out var a, out _));
            Assert.Equal(West2, a);
        }

        /// <summary>No other runway: it keeps trying at home and asks again five minutes later.</summary>
        [Fact]
        public void WithNoOtherRunway_ItKeepsTrying()
        {
            var s = default(ReturnToBaseState);
            Step(ref s); Answer(At(new Vector3(12, -60, 0))); Step(ref s);
            Fly(new Vector3(-3000, 0, 300));
            for (int i = 0; i < 302; i++) Step(ref s);
            Answer(At(West, EqsRunway.First, 8f), At(East, EqsRunway.Second, 7f));
            Step(ref s);
            Assert.Equal((0, (byte)1, (byte)0), (s.Diverts, s.Stage, s.Diverting));
            for (int i = 0; i < 290; i++) Step(ref s);
            Assert.Equal((byte)0, s.Diverting);
        }

        /// <summary>⭐ R-4 — parked, it stays busy for its type's turnaround, then every weapon is full and it is done. 🔴 Red-proof: rearm on arrival ⇒ red.</summary>
        [Fact]
        public void Parked_ItIsRearmedAfterItsTurnaround()
        {
            _w.AddComponent(_plane, new WeaponState { Ammo = 0, MaxAmmo = 4 });
            var gun = _w.CreateEntity();
            _w.AddComponent(gun, new PartMetadata { ParentEntity = _plane, InstanceId = 9 }); _w.AddComponent(gun, new WeaponMountInfo { MountIndex = 1 }); _w.AddComponent(gun, new WeaponState { Ammo = 7, MaxAmmo = 1150 });
            var s = default(ReturnToBaseState);
            Step(ref s); Answer(At(new Vector3(12, -60, 0))); Step(ref s);
            Flown(NodeStatus.Success);
            for (int i = 0; i < 100; i++) Assert.Equal(NodeStatus.Running, Step(ref s));
            Assert.Equal(0, _w.GetComponentRO<WeaponState>(_plane).Ammo);
            Assert.Equal(NodeStatus.Success, Step(ref s));
            Assert.Equal((4, 1150), (_w.GetComponentRO<WeaponState>(_plane).Ammo, _w.GetComponentRO<WeaponState>(gun).Ammo));
        }

        /// <summary>The standing orders' conditions: only a plane in the air with a home; on a task, fuel at 20 % or every weapon empty sends it home, and a plane already going home is left alone.</summary>
        [Fact]
        public void ItGoesHome_OutOfFuelOrOrdnance_OnlyWithAHome()
        {
            Assert.True(ReturnToBaseBehavior.InTheAirWithAHome(_plane, _w));
            _w.GetComponentRW<BehaviorState>(_plane).ActiveBehaviorHash = 12345;
            Assert.False(ReturnToBaseBehavior.OutOfFuelOrOrdnance(_plane, _w));
            _w.GetComponentRW<DroneBattery>(_plane).Remaining01 = 0.2f;
            Assert.True(ReturnToBaseBehavior.OutOfFuelOrOrdnance(_plane, _w));
            _w.GetComponentRW<DroneBattery>(_plane).Remaining01 = 1f;
            _w.AddComponent(_plane, new WeaponAmmo { Count = 2, Ammo0 = 0, Max0 = 4, Ammo1 = 1, Max1 = 1150 });
            Assert.False(ReturnToBaseBehavior.OutOfFuelOrOrdnance(_plane, _w));
            _w.SetComponent(_plane, new WeaponAmmo { Count = 2, Ammo0 = 0, Max0 = 4, Ammo1 = 0, Max1 = 1150 });
            Assert.True(ReturnToBaseBehavior.OutOfFuelOrOrdnance(_plane, _w));
            _w.GetComponentRW<BehaviorState>(_plane).ActiveBehaviorHash = BehaviorHash.FromName(Hrot.Map.Definitions.Behavior.BehaviorNames.ReturnToBase);
            Assert.False(ReturnToBaseBehavior.OutOfFuelOrOrdnance(_plane, _w));
            _w.SetComponent(_plane, default(HomeRunway));
            Assert.False(ReturnToBaseBehavior.InTheAirWithAHome(_plane, _w));
        }

        /// <summary>⭐ A plane's fuel is the drones' battery: drained in the air by its endurance, filled on the ground over its turnaround.</summary>
        [Fact]
        public void ItsFuelDrainsInTheAir_AndFillsOnTheGround()
        {
            DroneBatterySystem.Drain(_w, _plane, 500f);
            Assert.Equal(0.5f, _w.GetComponentRO<DroneBattery>(_plane).Remaining01, 3);
            _w.GetComponentRW<FlightState>(_plane).Airborne = 0;
            DroneBatterySystem.Drain(_w, _plane, 25f);
            Assert.Equal(0.75f, _w.GetComponentRO<DroneBattery>(_plane).Remaining01, 3);
            DroneBatterySystem.Drain(_w, _plane, 60f);
            Assert.Equal(1f, _w.GetComponentRO<DroneBattery>(_plane).Remaining01);
        }
    }
}
