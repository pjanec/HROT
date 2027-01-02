using System.Numerics;
using Fbt;
using Fdp.Core;
using Hrot.MuscleCharacter.Animation.Components;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Executors;
using Fdp.Toolkit.Behavior.Systems;
using Fdp.Toolkit.Behavior.Translators;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Translators;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Executors;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Interfaces;
using Hrot.AI.Behaviors.Brains;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-1056</c> I-2d (📄 docs/DESIGN_Entity_Interactions.md §7.3) — the AI asks to board and to leave: the two shared nodes walk on
    /// the locomotion channel, put ONE action on the interaction channel, and forward its answer; the vehicle's owner
    /// (<see cref="EmbarkationSystem"/>) is still the only applier. One world; the interaction dispatcher's calls are made by hand.
    /// </summary>
    // ⭐ CE-2241 ② — with every class that strikes: others read the process-wide Melee.Strikes (📐 a cow "tossed" a man: a blow landed here at the same moment)
    [Collection("MeleeStrikes")]
    public class EmbarkNodesTests
    {
        private readonly EntityRepository _w = new();
        private readonly EmbarkationSystem _owner = new();

        public EmbarkNodesTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
        }

        private Entity Vehicle(Vector3 at)
        {
            var v = _w.CreateEntity();
            _w.AddComponent(v, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(v, new PassengerBuffer());
            return v;
        }

        private Entity Soldier(Vector3 at)
        {
            var s = _w.CreateEntity();
            _w.AddComponent(s, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(s, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot | ActorCapabilities.CanInteract });
            _w.AddComponent(s, new LocomotionChannel());
            _w.AddComponent(s, new InteractionChannel());
            return s;
        }

        /// <summary>⭐ <c>CE-3759</c> (Fighting_Aboard §11e F) — a man in the queue goes through an open door from where the man in front stopped him, not only from the exact place before it (📌 bus-stand-and-sit:
        /// two of four stood 0.7 m short of it for ever); beside the door, or along the wall, he does not cut the corner through the wall. 🔴 Red-proof: back to "he stands on the place" ⇒ the queue row.</summary>
        [Fact]
        public void CE3759_ThroughAnOpenDoor_FromTheQueue_NeverThroughTheWall()
        {
            var door = new CabinDoor(1, new Vector3(-1.97f, -0.45f, 0.37f), new Vector3(-1.97f, -2.25f, 0f));   // the bus' middle door
            bool Out(float x, float y) => CabinNodes.ClearThrough(in door, new Vector3(x, y, 0.37f), door.Inside, door.Outside, VehicleCabins.InsideM, VehicleCabins.OutsideM);
            bool In(float x, float y) => CabinNodes.ClearThrough(in door, new Vector3(x, y, 0f), door.Outside, door.Inside, VehicleCabins.OutsideM, VehicleCabins.InsideM);
            Assert.True(Out(-1.97f, -0.45f));
            Assert.True(Out(-2.32f, 0.17f), "the second in the queue");
            Assert.False(Out(-0.7f, -0.45f), "beside the door");
            Assert.False(Out(-3.4f, 0.6f), "from the back of the saloon");
            Assert.True(In(-1.97f, -2.25f));
            Assert.True(In(-1.7f, -2.9f), "the second in the queue outside");
            Assert.False(In(0.2f, -1.9f), "along the outside of the wall");
        }

        /// <summary>
        /// ⭐ CE-15033 (found walking tutorial T83) — out of a bus a man walks clear of its door: eight men's places are all 2.4 m or more from it, no two the same, and the leaving is done only when he is
        /// there. 🔴 Red-proof: Disembark answers Success once he is outside ⇒ no walk ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE15033_OutOfABus_HeWalksClearOfTheDoor()
        {
            var door = new CabinDoor(1, new Vector3(-1.97f, -0.45f, 0.37f), new Vector3(-1.97f, -2.25f, 0f));
            var spots = new System.Collections.Generic.List<Vector3>();
            for (int i = 0; i < 8; i++)
            {
                double f = (30 + i) * 0.6180339887498949; var spot = CabinNodes.ClearSpot(in door, (float)(f - Math.Floor(f)));
                Assert.True(Vector3.Distance(spot, door.Outside + new Vector3(0f, 1f, 0f)) > 2.4f, $"{spot} is in the doorway's way");
                foreach (var other in spots) Assert.True(Vector3.Distance(spot, other) > 0.8f, $"{spot} on {other}");
                spots.Add(spot);
            }
            var man = Soldier(new Vector3(0f, -3f, 0f));   // just out
            var p = new DisembarkNodeParams { Clear = 1, ClearTo = spots[0] };
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Disembark(ref p, man, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponent<LocomotionChannel>(man).ActiveAction);
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Disembark(ref p, man, _w));
            _w.GetComponentRW<LocomotionChannel>(man).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Disembark(ref p, man, _w));
        }

        /// <summary>⭐ <c>CE-3759</c> — a man who reached his place aboard and was shoved off it walks to it again; one who stands at it (as near as the crowd let him) does not. 📌 bus-under-fire: three men
        /// stood 1.5 m from the door they had once reached, "arrived". 🔴 Red-proof: the shove test dropped ⇒ the last row.</summary>
        [Fact]
        public void CE3759_AWalkAboard_IsWalkedAgain_OnceHeIsShovedOffThePlace()
        {
            var man = Soldier(Vector3.Zero);
            var door = new Vector3(-1.97f, -0.45f, 0.37f);
            _w.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3759), Local = new Vector3(-2.3f, 0.1f, 0.37f) });
            LocomotionMoveTo.WalkAboard(_w, man, 3759, door, 1.4f, 0.2f);
            uint first = (uint)_w.GetComponent<LocomotionChannel>(man).ActionInstanceId;
            _w.GetComponentRW<LocomotionChannel>(man).Status = NodeStatus.Success;   // the muscle: arrived, a stride short in the crowd
            Assert.Equal(NodeStatus.Success, LocomotionMoveTo.WalkAboard(_w, man, 3759, door, 1.4f, 0.2f));
            Assert.Equal(first, (uint)_w.GetComponent<LocomotionChannel>(man).ActionInstanceId);

            _w.GetComponentRW<Fdp.Toolkit.Terrain.Aboard>(man).Local = new Vector3(-1.09f, 0.95f, 0.37f);
            Assert.Equal(NodeStatus.Running, LocomotionMoveTo.WalkAboard(_w, man, 3759, door, 1.4f, 0.2f));
            Assert.NotEqual(first, (uint)_w.GetComponent<LocomotionChannel>(man).ActionInstanceId);
        }

        /// <summary>
        /// ⭐ <c>CE-3761</c> (Fighting_Aboard §11e J) — in a bus under fire: a seated man gets up; standing, he lies on the floor while the bus drives; once it stands he waits his moment and walks to a door,
        /// asking for it; when no round has come for a while it is over. In a truck (no cabin) the row is silent. 🔴 Red-proofs: the bus' own senses not read ⇒ the first row; the "it stands" test dropped ⇒ he
        /// walks in a moving bus.
        /// </summary>
        [Fact]
        public unsafe void CE3761_UnderFireInABus_HeGetsUp_LiesOnTheFloor_AndLeavesOnlyOnceItStands()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[]}", "range"));
            var bus = Vehicle(Vector3.Zero);
            _w.AddComponent(bus, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3761 });
            _w.AddComponent(bus, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("bus-saloon") });
            _w.AddComponent(bus, new SimVelocity { Linear = new Vector3(10f, 0f, 0f) });
            _w.AddComponent(bus, new RecentSenses());
            var man = Soldier(new Vector3(-4f, 0f, 0.4f));
            _w.AddComponent(man, new StanceIntent { TargetStance = StanceId.Standing });
            _w.AddComponent(man, new IsEmbarkedTag { VehicleEntity = bus, Seat = 3 });
            double now = 0;
            void At(double t) { now = t; _w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f }); _w.SetSimulationTime((float)t); }
            void Hit() { ref var s = ref _w.GetComponentRW<RecentSenses>(bus); s.Record(Fdp.Toolkit.Perception.Events.SensorChange.Hit, now); s.SeenMask |= 1u << (int)Fdp.Toolkit.Perception.Events.SensorChange.Hit; }
            At(10);
            Assert.False(PassengerUnderFireBehavior.UnderFireInACabin(man, _w), "nobody shoots");
            Hit();
            Assert.True(PassengerUnderFireBehavior.UnderFireInACabin(man, _w), "the bus is hit: that is reason enough");

            PassengerUnderFireBehavior.State ws = default;
            Assert.Equal(NodeStatus.Running, PassengerUnderFireBehavior.Run(ref ws, man, _w));
            ref readonly var ask = ref _w.GetComponentRO<InteractionChannel>(man);
            Assert.Equal(BehaviorConstants.ActionIdDisembark, ask.ActiveAction);
            fixed (byte* b = ask.Params) Assert.Equal(Fdp.Toolkit.Motion.ExitKind.StandUp, ((DisembarkParams*)b)->Exit);

            _w.RemoveComponent<IsEmbarkedTag>(man);   // up
            _w.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3761), Local = new Vector3(-4f, 0f, 0.37f) });
            for (double t = 11; t < 20; t += 0.5)
            {
                At(t); Hit();
                Assert.Equal(NodeStatus.Running, PassengerUnderFireBehavior.Run(ref ws, man, _w));
                Assert.Equal(StanceId.Prone, _w.GetComponent<StanceIntent>(man).TargetStance);
                Assert.NotEqual(NavigationConstants.ActionIdMoveAboard, _w.GetComponent<LocomotionChannel>(man).ActiveAction);
            }
            // the same man with a rifle, the bus still driving: not on the floor — the row is silent and the reaction ends, so FireFromSeat takes him to a window
            _w.AddComponent(man, new WeaponState { Ammo = 30, MaxAmmo = 30 });
            Assert.False(PassengerUnderFireBehavior.UnderFireInACabin(man, _w), "armed, on his feet, driving: he fights");
            var again = ws;
            Assert.Equal(NodeStatus.Success, PassengerUnderFireBehavior.Run(ref again, man, _w));

            _w.SetComponent(bus, new SimVelocity());   // it stops
            Assert.True(PassengerUnderFireBehavior.UnderFireInACabin(man, _w), "it stands: out, rifle or not");
            At(20.5); Hit();
            Assert.Equal(NodeStatus.Running, PassengerUnderFireBehavior.Run(ref ws, man, _w));
            Assert.Equal(StanceId.Crouched, _w.GetComponent<StanceIntent>(man).TargetStance);
            ref readonly var loco = ref _w.GetComponentRO<LocomotionChannel>(man);
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, loco.ActiveAction);
            fixed (byte* b = loco.Params) Assert.True(((MoveAboardParams*)b)->Local.X is > -2.8f and < -1.1f, "to the middle door, the nearest");

            At(21 + PassengerUnderFireBehavior.QuietSeconds);
            Assert.Equal(NodeStatus.Success, PassengerUnderFireBehavior.Run(ref ws, man, _w));

            var truck = Vehicle(new Vector3(50f, 0f, 0f));
            _w.AddComponent(truck, new RecentSenses { Hit = now, SeenMask = 1u << (int)Fdp.Toolkit.Perception.Events.SensorChange.Hit });
            var rider = Soldier(new Vector3(50f, 0f, 0f));
            _w.AddComponent(rider, new IsEmbarkedTag { VehicleEntity = truck, Seat = 1 });
            Assert.False(PassengerUnderFireBehavior.UnderFireInACabin(rider, _w), "no cabin, no doors: the crew decides");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3738</c> (W&amp;B §9d BW-4) — NO FREE SEAT, ON THE DECK: a landing craft with every passenger seat taken. A man at its ramp's foot asks the
        /// ramp down and waits; once it is down he walks up it in the craft's frame to a place behind the seats; standing there he is done (and asks it up). One
        /// with a free seat boards as before. 🔴 Red-proof: the full-seats branch dropped ⇒ the node fails for him.
        /// </summary>
        [Fact]
        public unsafe void CE3738_AFullLandingCraft_AManStandsOnItsDeck_ByTheRamp()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[]}", "range"));
            var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.SetSingleton(new GlobalTime { TotalTime = 100, DeltaTime = 0.1f, TimeScale = 1f });
            var craft = Vehicle(Vector3.Zero);
            _w.AddComponent(craft, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 3738 });
            _w.AddComponent(craft, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Boat_LandingCraft });
            _w.AddComponent(craft, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("lcm-well") });
            var roles = new CarrierSeats { SeatCount = PassengerBuffer.Capacity };
            var list = new PassengerBuffer();
            var filler = Soldier(Vector3.Zero);
            for (int i = 0; i < PassengerBuffer.Capacity; i++) { roles.Roles[i] = SeatRole.Passenger; list.Passengers[i] = filler; }
            _w.AddComponent(craft, roles);
            _w.SetComponent(craft, list);
            _w.AddComponent(craft, new VehicleOpenings { Count = 1 });
            var man = Soldier(new Vector3(10.4f, 0f, 0f));   // at the ramp's foot
            var p = new EmbarkNodeParams { Vehicle = craft };

            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            _w.Bus.SwapBuffers();
            var ask = Assert.Single(_w.Bus.Read<OpeningRequestEvent>().ToArray());
            Assert.Equal((OpeningVerb.Lower, craft), (ask.Verb, ask.Vehicle));
            Assert.NotEqual(NavigationConstants.ActionIdMoveAboard, _w.GetComponent<LocomotionChannel>(man).ActiveAction);   // never through a ramp still up

            var open = new VehicleOpenings { Count = 1 };
            open.Slots[0] = new OpeningSlot { State = OpeningState.Open, Since = 0 };
            _w.SetComponent(craft, open);
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, _w.GetComponent<LocomotionChannel>(man).ActiveAction);
            Vector3 spot;
            fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(man).Params) spot = ((MoveAboardParams*)b)->Local;
            Assert.InRange(spot.X, -4f, 1f);                       // in the well, behind the seats
            Assert.InRange(spot.Y, -1.6f, 1.6f);

            _w.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(3738), Local = spot });
            _w.GetComponentRW<SimTransform>(man).Position = spot;   // the craft stands at the origin, unturned
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Embark(ref p, man, _w));
            _w.Bus.SwapBuffers();
            Assert.Equal(OpeningVerb.Raise, Assert.Single(_w.Bus.Read<OpeningRequestEvent>().ToArray()).Verb);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(man));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5123</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5n) — A JEEP ORDERED ONTO THE CAR FERRY's deck, tick by tick: off the ramp's line it goes to the far point ON the line; there, to the
        /// near point clear of the ramp's swing; there, it stands and asks the ramp down — never a move up a ramp still up; down ⇒ up it in the ferry's frame; at its place it is done and asks the ramp up. A man
        /// with the same order walks as before. 🔴 Red-proofs: the drive-on branch dropped ⇒ the first leg; the wait for the ramp dropped ⇒ it drives at a raised ramp.
        /// </summary>
        [Fact]
        public unsafe void CE5123_AJeep_LinesUp_WaitsForTheRamp_AndDrivesAboard()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[]}", "range"));
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            _w.SetSingleton(new GlobalTime { TotalTime = 100, DeltaTime = 0.1f, TimeScale = 1f });
            if (!_w.IsComponentTypeRegistered<CarKinem.Core.VehicleParams>()) _w.RegisterComponent<CarKinem.Core.VehicleParams>();
            var ferry = Vehicle(Vector3.Zero);   // bow to +X
            _w.AddComponent(ferry, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 5123 });
            _w.AddComponent(ferry, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Ship_CarFerryLct });
            _w.AddComponent(ferry, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("lct-cardeck") });
            _w.AddComponent(ferry, new VehicleOpenings { Count = 1 });
            var hull = CarKinem.Core.VehiclePresets.GetPreset(CarKinem.Core.VehicleClass.PersonalCar); hull.Length = 4.8f;
            var jeep = Soldier(new Vector3(60f, 25f, 0f));
            _w.AddComponent(jeep, hull);
            var p = new CgfNodes.MoveToLocationParams { OnVehicle = 5123, X = 4f, Y = 0f, Z = 0.85f, Speed = 4f, ArrivalRadius = 1f };
            Vector3 Goal() { fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(jeep).Params) return ((MoveToParams*)b)->Destination; }
            ushort Action() => (ushort)_w.GetComponentRO<LocomotionChannel>(jeep).ActiveAction;
            void Stand(Vector3 at) => _w.SetComponent(jeep, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });   // nose at the bow

            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, Action());
            var far = Goal();
            Assert.InRange(far.Y, -0.01f, 0.01f);
            Assert.True(far.X > 23.62f + 9.75f + 10f, $"far out on the ramp's line: {far}");
            uint one = (uint)_w.GetComponent<LocomotionChannel>(jeep).ActionInstanceId;
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            Assert.Equal(one, (uint)_w.GetComponent<LocomotionChannel>(jeep).ActionInstanceId);   // one order a leg, not one a tick

            Stand(far); _w.GetComponentRW<LocomotionChannel>(jeep).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            var near = Goal();
            Assert.True(near.X - 2.4f > 23.62f + 9.75f + 1f && near.X < far.X - 5f, $"its nose clear of the ramp's swing: {near}");
            Assert.Empty(Asked());

            Stand(near); _w.GetComponentRW<LocomotionChannel>(jeep).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            var ask = Assert.Single(Asked());
            Assert.Equal((OpeningVerb.Lower, ferry), (ask.Verb, ask.Vehicle));
            Assert.NotEqual(NavigationConstants.ActionIdMoveAboard, Action());

            var open = new VehicleOpenings { Count = 1 };
            open.Slots[0] = new OpeningSlot { State = OpeningState.Open, Since = 0 };
            _w.SetComponent(ferry, open);
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, Action());

            _w.AddComponent(jeep, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(5123), Local = new Vector3(4f, 0f, 0.85f) });
            Stand(new Vector3(4f, 0f, 0.85f)); _w.GetComponentRW<LocomotionChannel>(jeep).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Success, CgfNodes.Action_WriteMoveToChannel(ref p, jeep, _w));
            Assert.Equal(OpeningVerb.Raise, Assert.Single(Asked()).Verb);

            // ⭐ a place beside the ramp's line: through the middle of the bow first (red: the turn-in dropped ⇒ straight at the side wall)
            var q = p; q.X = 10f; q.Y = 2.6f;
            Stand(near); _w.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(jeep); LocomotionMoveTo.Stop(_w, jeep);
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref q, jeep, _w));
            fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(jeep).Params) Assert.True(((MoveAboardParams*)b)->Local is { X: > 18f and < 21f, Y: > -0.1f and < 0.1f }, "in through the bow");
            _w.AddComponent(jeep, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(5123), Local = new Vector3(19.2f, 0f, 0.85f) });
            Stand(new Vector3(19.2f, 0f, 0.85f)); _w.GetComponentRW<LocomotionChannel>(jeep).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref q, jeep, _w));
            fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(jeep).Params) Assert.Equal(new Vector3(10f, 2.6f, 0.85f), ((MoveAboardParams*)b)->Local);

            var man = Soldier(new Vector3(60f, 25f, 0f));
            CgfNodes.Action_WriteMoveToChannel(ref p, man, _w);
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, _w.GetComponent<LocomotionChannel>(man).ActiveAction);

            // ⭐ CE-16032 — a man on foot waits at the ramp's foot: the next jeep, in line at the far point, stands off (never in among the men); he gone, it goes on; he stays, it goes on after its three minutes.
            //   🔴 Red-proof: the lane not looked at ⇒ it drives up behind him at once
            void Reg<T>() where T : unmanaged { if (!_w.IsComponentTypeRegistered<T>()) _w.RegisterComponent<T>(); }
            Reg<EntityInfo>(); Reg<Fdp.Toolkit.Combat.Components.Health>(); Reg<Fdp.Toolkit.Motion.Locomotion>();
            var waiting = Soldier(new Vector3(34.5f, 0.5f, 0f));
            _w.AddComponent(waiting, new EntityInfo());
            _w.AddComponent(waiting, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _w.AddComponent(waiting, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Pedestrian });
            void At(double t) { _w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f, TimeScale = 1f }); _w.Tick(); }
            bool GoesNear(double leaves, double until)
            {
                var second = Soldier(far); _w.AddComponent(second, hull);
                _w.SetComponent(second, new SimTransform { Position = far, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
                var r = new CgfNodes.MoveToLocationParams { OnVehicle = 5123, X = 4f, Y = 0f, Z = 0.85f, Speed = 4f, ArrivalRadius = 1f };
                bool went = false;
                for (double t = 200; t <= until; t += 5)
                {
                    At(t);
                    _w.SetComponent(waiting, new SimTransform { Position = new Vector3(34.5f, t >= leaves ? 20f : 0.5f, 0f), Rotation = Quaternion.Identity });
                    Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref r, second, _w));
                    went = _w.GetComponentRO<LocomotionChannel>(second).ActiveAction == NavigationConstants.ActionIdMoveTo;
                    if (t < leaves && t < 370) Assert.False(went, $"t {t}: it drove in among the men");
                }
                _w.DestroyEntity(second);
                return went;
            }
            Assert.True(GoesNear(leaves: 230, until: 240), "the lane is clear and it still stands");
            Assert.True(GoesNear(leaves: 9999, until: 390), "it waits for a man who never leaves for ever");

            OpeningRequestEvent[] Asked() { _w.Bus.SwapBuffers(); return _w.Bus.Read<OpeningRequestEvent>().ToArray(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5132</c> (📄 docs/designs/naval/DESIGN_Open_Sea_Navigation.md §7 OS-R5a) — A MAN BOARDS THE CINDERELLA OVER HER STERN RAMP though she has a free seat: from the quay he walks to the ramp's foot (never
        /// to the point abeam of her middle, in the sea), asks the ramp down, walks up, and on the deck his boarding starts. At sea (the foot over water) the order is refused and he does not take a step.
        /// 🔴 Red-proofs: the over-the-ramp branch dropped ⇒ the first walk goes abeam; the quay test dropped ⇒ he walks at sea.
        /// </summary>
        [Fact]
        public unsafe void CE5132_AManBoardsADeepShip_OverItsRamp_AndNeverAtSea()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":0},\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0},"
                + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-97.5,-500],[500,-500],[500,500],[-97.5,500],[-97.5,-500]]]}}]}", "quay"));   // the quay west of x -97.5
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Hrot.Map.Common.HrotEnvironment.CreateTkb());
            _w.SetSingleton(new GlobalTime { TotalTime = 100, DeltaTime = 0.1f, TimeScale = 1f });
            var ship = Vehicle(Vector3.Zero);   // bow east, her stern to the quay
            _w.AddComponent(ship, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 5132 });
            _w.AddComponent(ship, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Ship_CruiseFerry });
            _w.AddComponent(ship, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("cinderella-garage") });
            var roles = new CarrierSeats { SeatCount = 4 };
            for (int i = 0; i < 4; i++) roles.Roles[i] = SeatRole.Passenger;
            _w.AddComponent(ship, roles);
            _w.AddComponent(ship, new VehicleOpenings { Count = 1 });
            var man = Soldier(new Vector3(-115f, 4f, 0f));
            var p = new EmbarkNodeParams { Vehicle = ship };

            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            Vector3 foot;
            fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(man).Params) foot = ((MoveToParams*)b)->Destination;
            Assert.InRange(foot.X, -101f, -99.8f);
            Assert.InRange(foot.Y, -0.1f, 0.1f);

            _w.GetComponentRW<SimTransform>(man).Position = foot;
            _w.GetComponentRW<LocomotionChannel>(man).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            _w.Bus.SwapBuffers();
            Assert.Equal(OpeningVerb.Lower, Assert.Single(_w.Bus.Read<OpeningRequestEvent>().ToArray()).Verb);
            var open = new VehicleOpenings { Count = 1 };
            open.Slots[0] = new OpeningSlot { State = OpeningState.Open, Since = 0 };
            _w.SetComponent(ship, open);
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            Vector3 spot;
            Assert.Equal(NavigationConstants.ActionIdMoveAboard, _w.GetComponent<LocomotionChannel>(man).ActiveAction);
            fixed (byte* b = _w.GetComponentRO<LocomotionChannel>(man).Params) spot = ((MoveAboardParams*)b)->Local;
            _w.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard { Frame = new Fdp.Toolkit.Replication.EntityRef(5132), Local = spot });
            _w.GetComponentRW<SimTransform>(man).Position = spot;
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, man, _w));
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponent<InteractionChannel>(man).ActiveAction);   // on the deck: to his seat

            _w.GetComponentRW<SimTransform>(ship).Position = new Vector3(60f, 0f, 0f);   // she lies 60 m off
            var late = Soldier(new Vector3(-115f, 6f, 0f));
            var q = new EmbarkNodeParams { Vehicle = ship };
            Assert.Equal(NodeStatus.Failure, EmbarkNodes.Embark(ref q, late, _w));
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, _w.GetComponent<LocomotionChannel>(late).ActiveAction);
        }

        /// <summary>What the interaction dispatcher does for the action the node just put on the channel: enter, execute, let the
        /// owner apply the raised command next frame, execute again.</summary>
        /// <param name="seconds">⭐ CE-3932 — then keep the executor running this long (0.1 s steps) while it holds (the lift / the lay of a man in the arms).</param>
        private void Dispatch(Entity soldier, IActionExecutor<InteractionChannel> executor, float seconds = 0f)
        {
            ref var ch = ref _w.GetComponentRW<InteractionChannel>(soldier);
            executor.OnEnter(soldier, ref ch, _w);
            executor.Execute(soldier, ref ch, _w, 0f);
            _w.Bus.SwapBuffers();
            _owner.Execute(_w, 0f);
            ref var ch2 = ref _w.GetComponentRW<InteractionChannel>(soldier);
            if (ch2.Status == NodeStatus.Running) executor.Execute(soldier, ref ch2, _w, 0f);
            for (float t = 0f; t < seconds + 0.2f && _w.GetComponentRO<InteractionChannel>(soldier).Status == NodeStatus.Running; t += 0.1f)
                executor.Execute(soldier, ref _w.GetComponentRW<InteractionChannel>(soldier), _w, 0.1f);
        }

        [Fact]
        public void CE1056_Embark_WalksToTheBoardingPoint_ThenBoardsThroughTheOwner()
        {
            var vehicle = Vehicle(new Vector3(50f, 0f, 0f));
            var soldier = Soldier(Vector3.Zero);
            var p = new EmbarkNodeParams { Vehicle = vehicle };

            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, soldier, _w));
            var walk = _w.GetComponentRO<LocomotionChannel>(soldier);
            Assert.Equal(NavigationConstants.ActionIdMoveTo, walk.ActiveAction);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(soldier).ActiveAction);   // not asking yet: out of reach
            Assert.True(Vector3.Distance(Embarkation.BoardingPoint(_w, vehicle), new Vector3(50f, 0f, 0f)) > Embarkation.DefaultHullRadius);

            _w.GetComponentRW<SimTransform>(soldier).Position = Embarkation.BoardingPoint(_w, vehicle);   // the walk arrives
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, soldier, _w));
            Assert.Equal(0, _w.GetComponentRO<LocomotionChannel>(soldier).ActiveAction);                   // the walk handed back
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponentRO<InteractionChannel>(soldier).ActiveAction);
            Assert.Equal(0, _w.GetComponentRO<PassengerBuffer>(vehicle).Count);                            // asked, not written

            Dispatch(soldier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Embark(ref p, soldier, _w));
            Assert.Equal(1, _w.GetComponentRO<PassengerBuffer>(vehicle).Count);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(soldier));
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(soldier).ActiveAction);                  // the channel handed back
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Embark(ref p, soldier, _w));                      // already aboard: at once
        }

        /// <summary>⭐ WS-6 — a walk to the boarding point that ENDS out of reach (here: it fails) is walked again — at most
        /// <c>EmbarkNodes.MaxWalks</c> walks in all, then the boarding fails. 📐 Live <c>ua-weapon-systems</c>: the M2 gunner's first walk
        /// failed in his first second and <c>SetUpWeapon</c> ended for good. 🔴 Red-proof: the old "walk ended ⇒ Failure" and the first
        /// assertion in the loop fails.</summary>
        [Fact]
        public void WS6_Embark_AWalkThatEndsOutOfReach_WalksAgain_ThenGivesUp()
        {
            var vehicle = Vehicle(new Vector3(50f, 0f, 0f));
            var soldier = Soldier(Vector3.Zero);
            var p = new EmbarkNodeParams { Vehicle = vehicle };
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, soldier, _w));
            for (int walk = 1; walk < EmbarkNodes.MaxWalks; walk++)
            {
                _w.GetComponentRW<LocomotionChannel>(soldier).Status = NodeStatus.Failure;                 // the walk failed, nowhere near
                Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref p, soldier, _w));
                Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(soldier).ActiveAction);   // walking again
                Assert.Equal(NodeStatus.Running, _w.GetComponentRO<LocomotionChannel>(soldier).Status);
            }
            _w.GetComponentRW<LocomotionChannel>(soldier).Status = NodeStatus.Failure;
            Assert.Equal(NodeStatus.Failure, EmbarkNodes.Embark(ref p, soldier, _w));                       // the last walk too: give up
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3875</c> (CE-5114; 📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.5 ⑫) — A SHIP IN THE WATER WITH NO SEAT FOR HIM IS REFUSED AT THE ORDER: a man on the quay
        /// ordered aboard a crew-seats-only vessel lying in the sea gets Failure at once and issues NO walk (the walk would have swum to the hull — 📌 os-carrier-loads, a marine in the sea at
        /// 857 s). The same vessel with a passenger seat is walked to (the swim may go on), and a seatless vehicle on LAND is unchanged (walked to; the executor refuses there).
        /// 🔴 Red-proof: the refusal removed ⇒ the first Embark is Running with a MoveTo on his channel.
        /// </summary>
        [Fact]
        public void CE3875_AVesselInTheWaterWithNoSeatForHim_IsRefused_AndHeNeverWalks()
        {
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-200,-200],[200,-200],[200,0],[-200,0],[-200,-200]]]}}]}""", "sea"));
            Entity Ship(Vector3 at, SeatRole second)
            {
                var v = Vehicle(at);
                var seats = new CarrierSeats { SeatCount = 2 };
                seats.Roles[0] = SeatRole.Driver;
                seats.Roles[1] = second;
                _w.AddComponent(v, seats);
                return v;
            }
            var crewOnly = Ship(new Vector3(0f, -60f, 0f), SeatRole.Commander);
            Assert.NotEqual(0u, Embarkation.BoardingWaterMask(_w, crewOnly));   // the ship lies in the sea
            var marine = Soldier(new Vector3(0f, 20f, 2f));                     // on the quay
            var p = new EmbarkNodeParams { Vehicle = crewOnly };
            Assert.Equal(NodeStatus.Failure, EmbarkNodes.Embark(ref p, marine, _w));
            Assert.Equal(0, _w.GetComponentRO<LocomotionChannel>(marine).ActiveAction);   // no walk, no swim: he holds
            Assert.Equal(0, p.Walking);

            var withSeat = Ship(new Vector3(60f, -60f, 0f), SeatRole.Passenger);
            var q = new EmbarkNodeParams { Vehicle = withSeat };
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref q, Soldier(new Vector3(60f, 20f, 2f)), _w));

            var truck = Ship(new Vector3(-60f, 80f, 0f), SeatRole.Commander);     // on land: unchanged, walked to
            Assert.Equal(0u, Embarkation.BoardingWaterMask(_w, truck));
            var r = new EmbarkNodeParams { Vehicle = truck };
            var driver = Soldier(new Vector3(-60f, 20f, 0f));
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref r, driver, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(driver).ActiveAction);
        }

        /// <summary>
        /// ⭐ <c>CE-2176</c> (Weapon Systems §4b, W-B) — MANNING is boarding the Gunner seat. A two-man crew weapon (the 81 mm: a Gunner seat,
        /// then the loader's plain seat): a plain <c>Embark</c> takes the LOADER's seat and controls nothing; <c>ManWeapon</c> (the same node,
        /// <c>Role = Gunner</c>) takes seat 0 and is the weapon's one controller — the man a fire mission finds the tube through.
        /// 📐 Live (`ua-indirect-fire` ①): the gunners boarded seat 1, so <c>BatteryFireMissionPlay.Plan</c> logged "no indirect weapon".
        /// ✅ Red-proofs: the executor ignoring the role ⇒ the ManWeapon man in seat 1 ⇒ red; the resolver not setting Gunner ⇒ red.
        /// </summary>
        [Fact]
        public void CE2176_ManWeapon_TakesTheGunnerSeat_ControlsAndFiresTheWeapon_APlainEmbarkTakesTheLoadersSeat()
        {
            Entity Mortar()
            {
                var m = Vehicle(new Vector3(0f, 0f, 0f));
                var seats = new CarrierSeats { SeatCount = 2 };
                seats.Roles[0] = SeatRole.Gunner;
                seats.Roles[1] = SeatRole.Passenger;   // the loader
                _w.AddComponent(m, seats);
                _w.AddComponent(m, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); _w.AddComponent(m, new Fdp.Toolkit.Combat.Mountable());
                return m;
            }
            var rider = Mortar();
            var plain = Soldier(Embarkation.BoardingPoint(_w, rider));
            var ride = new EmbarkNodeParams { Vehicle = rider };
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref ride, plain, _w));
            Dispatch(plain, new EmbarkExecutor());
            Assert.Equal(1, _w.GetComponentRO<IsEmbarkedTag>(plain).Seat);                     // the loader's seat
            Assert.True(WeaponSystems.ControllerOf(_w, rider).IsNull);                         // nobody mans it
            Assert.False(_w.GetComponentRO<ActorCapabilityState>(plain).Capabilities.HasFlag(ActorCapabilities.CanShoot));   // the loader fires nothing

            var tube = Mortar();
            var gunner = Soldier(Embarkation.BoardingPoint(_w, tube));
            var block = default(ManWeaponBehavior.ManWeaponBlackboard);
            ManWeaponBehavior.Resolve(default, ref block, _w, gunner);
            Assert.Equal(SeatRole.Gunner, block.Board.Role);
            var man = block.Board;
            man.Vehicle = tube;
            Assert.Equal(NodeStatus.Running, EmbarkNodes.Embark(ref man, gunner, _w));
            Dispatch(gunner, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Embark(ref man, gunner, _w));
            Assert.Equal(0, _w.GetComponentRO<IsEmbarkedTag>(gunner).Seat);                    // the Gunner seat
            Assert.Equal(gunner, WeaponSystems.ControllerOf(_w, tube));                        // he controls it
            // ⭐ IF-4 ① (WS-3) — and he may FIRE it: the weapon dispatcher fails a weapon action of a man without CanShoot before its
            //   executor runs (measured live: the mortar section never fired). He still cannot walk off with the tube.
            var caps = _w.GetComponentRO<ActorCapabilityState>(gunner).Capabilities;
            Assert.True(caps.HasFlag(ActorCapabilities.CanShoot), $"the gunner keeps his fire: {caps}");
            Assert.False(caps.HasFlag(ActorCapabilities.CanMove));
        }

        /// <summary>
        /// ⭐ CE-4135 — a fire mission must not stand down a mortar man who is still walking to his tube: a member the plan found with NO
        /// indirect weapon gets <c>Stay</c> (nothing sent — he keeps his ManWeapon), a member with nothing left to fire gets the standby Hold.
        /// 📐 Live on ua-indirect-fire the standby Hold became CombatPosture and replaced Mortar Gunner 1's and 3's ManWeapon at 1.24 s.
        /// ✅ Red-proof: the Unarmed → Stay branch removed ⇒ the unarmed member gets Hold ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE4135_AFireMission_LeavesAManStillManningHisTube_ToFinish()
        {
            var c = _w.CreateEntity();
            var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
            var walking = _w.CreateEntity(); var spent = _w.CreateEntity();
            Fdp.Core.CommandHierarchy.UnitRoster.Add(ref roster, walking);
            Fdp.Core.CommandHierarchy.UnitRoster.Add(ref roster, spent);
            _w.AddComponent(c, roster);
            var ctx = new SquadPlayContext(_w, c, 0d, in roster);
            var play = new BatteryFireMissionPlay();
            var p = new BatteryFireParams();
            p.Unarmed[0] = 1;                 // the plan found no indirect weapon on him (not aboard yet)
            p.Able[1] = 0;                    // no reach / nothing to fire
            var ws = new SquadPlayState();
            Assert.Equal(MemberOrderKind.Stay, play.OrderFor(ref p, ref ws, in ctx, 0, 0, default).Kind);
            Assert.Equal(MemberOrderKind.Hold, play.OrderFor(ref p, ref ws, in ctx, 1, 0, default).Kind);
        }

        [Fact]
        public void CE1056_Disembark_LeavesBesideTheHull_ThroughTheOwner_AndNotAboardIsSuccess()
        {
            var vehicle = Vehicle(new Vector3(20f, 0f, 0f));
            var soldier = Soldier(new Vector3(20f, 0f, 0f));
            Embarkation.TryEmbark(_w, soldier, vehicle);
            var p = new DisembarkNodeParams();

            Assert.Equal(NodeStatus.Running, EmbarkNodes.Disembark(ref p, soldier, _w));
            Assert.Equal(BehaviorConstants.ActionIdDisembark, _w.GetComponentRO<InteractionChannel>(soldier).ActiveAction);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(soldier));                                           // asked, not written
            Dispatch(soldier, new DisembarkExecutor());
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Disembark(ref p, soldier, _w));

            Assert.False(_w.HasComponent<IsEmbarkedTag>(soldier));
            Assert.Equal(0, _w.GetComponentRO<PassengerBuffer>(vehicle).Count);
            Assert.True(_w.GetComponentRO<ActorCapabilityState>(soldier).Capabilities.HasFlag(ActorCapabilities.CanMove));
            Assert.True(Vector3.Distance(_w.GetComponentRO<SimTransform>(soldier).Position, new Vector3(20f, 0f, 0f)) > Embarkation.DefaultHullRadius);

            var p2 = new DisembarkNodeParams();
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Disembark(ref p2, soldier, _w));                   // not aboard: nothing to do
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(soldier).ActiveAction);
        }

        /// <summary>⭐ <c>CE-15023</c> (tutorial T69) — <i>Disembark</i>'s way out is a NAMED value (the order form lists an enum by name), and an order saved with the old bare number still means the same.</summary>
        [Fact]
        public void CE15023_TheWayOut_IsNamed_AndAStoredNumberStillReads()
        {
            var o = Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed;
            Assert.True(typeof(Hrot.Map.Definitions.Behavior.DisembarkParamsJsonDto).GetField("Exit")!.FieldType.IsEnum);
            Assert.Equal(Fdp.Toolkit.Motion.ExitKind.JumpOut, System.Text.Json.JsonSerializer.Deserialize<Hrot.Map.Definitions.Behavior.DisembarkParamsJsonDto>("{\"exit\":2}", o).Exit);
            Assert.Equal(Fdp.Toolkit.Motion.ExitKind.JumpOut, System.Text.Json.JsonSerializer.Deserialize<Hrot.Map.Definitions.Behavior.DisembarkParamsJsonDto>("{\"exit\":\"JumpOut\"}", o).Exit);
        }

        /// <summary>⭐ CE-1118 H-1 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §6.5 D-18) — the node carries HOW he leaves: a jump
        /// from door 1 with a landing point ends, through the executor's command and the owner, as his Descent with that point as its Target.
        /// ✅ Red-proof: the executor not copying the channel's params ⇒ a step-out beside the hull, no Descent ⇒ red.</summary>
        [Fact]
        public void CE1118_Disembark_CarriesTheExit_AndAJumpersLandingPoint_IntoHisDescent()
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Descent>()) _w.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            var heli = Vehicle(new Vector3(0f, 0f, 400f));
            var man = Soldier(new Vector3(0f, 0f, 400f));
            Embarkation.TryEmbark(_w, man, heli);
            var p = new DisembarkNodeParams { Exit = Fdp.Toolkit.Motion.ExitKind.JumpOut, AnchorIndex = 1, Landing = new Vector3(300f, 20f, 0f) };

            Assert.Equal(NodeStatus.Running, EmbarkNodes.Disembark(ref p, man, _w));
            Dispatch(man, new DisembarkExecutor());
            Assert.Equal(NodeStatus.Success, EmbarkNodes.Disembark(ref p, man, _w));
            var d = _w.GetComponentRO<Fdp.Toolkit.Motion.Descent>(man);
            Assert.Equal((Fdp.Toolkit.Motion.DescentKind.StaticLine, (byte)1, new Vector3(300f, 20f, 0f)), (d.Kind, d.AnchorIndex, d.Target));
        }

        // ── CE-1118 H-3 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §6.5 D-24, D-25) — the ejection and the downed pilot ───────

        /// <summary>⭐ D-24 — <c>Eject</c> starts the aircraft's interaction action 11 once and forwards the executor's answer: Running until
        /// the aircraft is abandoned (its Health at 0), then Success, and the channel is handed back. ✅ Red-proof: the node not forwarding
        /// the answer ⇒ Running for ever ⇒ red.</summary>
        [Fact]
        public void CE1118_Eject_StartsActionEleven_AndSucceedsWhenTheAircraftIsAbandoned()
        {
            var jet = Soldier(new Vector3(0f, 0f, 300f));
            _w.AddComponent(jet, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            var p = new EjectNodeParams();
            Assert.Equal(NodeStatus.Running, AirborneIndividualNodes.Eject(ref p, jet, _w));
            Assert.Equal(BehaviorConstants.ActionIdEject, _w.GetComponentRO<InteractionChannel>(jet).ActiveAction);
            var exec = new EjectExecutor();
            ref var ch = ref _w.GetComponentRW<InteractionChannel>(jet);
            exec.OnEnter(jet, ref ch, _w);
            exec.Execute(jet, ref ch, _w, 0f);
            Assert.Equal(NodeStatus.Running, AirborneIndividualNodes.Eject(ref p, jet, _w));        // the ejection asked, the jet still alive
            _w.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(jet).Current = 0f;               // EjectionSystem: the pilot out, the jet ended
            ref var ch2 = ref _w.GetComponentRW<InteractionChannel>(jet);
            exec.Execute(jet, ref ch2, _w, 0f);
            Assert.Equal(NodeStatus.Success, AirborneIndividualNodes.Eject(ref p, jet, _w));
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(jet).ActiveAction);                // handed back
        }

        /// <summary>⭐ D-25 ★ — the downed pilot waits while he is coming down, then gets AWAY: straight from the nearest remembered live
        /// enemy to a point 120 m from it; already far, or knowing no enemy, he needs no move. ✅ Red-proof: the move toward the enemy
        /// (the sign flipped) ⇒ the point 20 m from it ⇒ red.</summary>
        [Fact]
        public unsafe void CE1118_EvadeAndSignal_WaitsForTheGround_ThenGetsAwayFromTheNearestKnownEnemy()
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Descent>()) _w.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            var pilot = Soldier(new Vector3(100f, 0f, 0f));
            _w.AddComponent(pilot, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.Ejection, Phase = Fdp.Toolkit.Motion.DescentPhase.Landed });
            Assert.Equal(NodeStatus.Running, AirborneIndividualNodes.WaitForTheGround(pilot, _w));     // still in his harness
            _w.RemoveComponent<Fdp.Toolkit.Motion.Descent>(pilot);
            Assert.Equal(NodeStatus.Success, AirborneIndividualNodes.WaitForTheGround(pilot, _w));

            var p = new GetAwayParams { AwayMetres = 120f, Speed = 3f };
            Assert.Equal(NodeStatus.Success, AirborneIndividualNodes.GetAway(ref p, pilot, _w));      // knows nobody: nothing to get away from

            var enemy = _w.CreateEntity();
            _w.AddComponent(enemy, new SimTransform { Position = new Vector3(60f, 0f, 0f), Rotation = Quaternion.Identity });
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory { Count = 1 };
            mem.EntityIds[0] = (long)enemy.PackedValue;
            mem.PositionsX[0] = 60f; mem.PositionsY[0] = 0f;
            _w.AddComponent(pilot, mem);
            Assert.Equal(NodeStatus.Running, AirborneIndividualNodes.GetAway(ref p, pilot, _w));
            var move = _w.GetComponentRO<LocomotionChannel>(pilot);
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, move.ActiveAction);
            Assert.Equal(new Vector3(180f, 0f, 0f), p.To);                                            // ★ 120 m from the enemy, away from him

            var far = new GetAwayParams { AwayMetres = 30f };
            Assert.Equal(NodeStatus.Success, AirborneIndividualNodes.GetAway(ref far, pilot, _w));     // already 40 m off: no move
        }

        // ── CE-2152 C-b (C6, R-2011; docs/DESIGN_Entity_Interactions.md §7.4.10) — the CARRIER's pick-up and put-down ──────────────

        /// <summary>A soldier of a type declaring the person carrier and the injury band, through the real translators.</summary>
        private Entity Man(Vector3 at, float health)
        {
            var s = Soldier(at);
            _w.AddComponent(s, new Health { Current = health, Max = 100f });
            var t = new TkbTemplate("Rifleman", 4545L);
            t.AddDescriptor(CarrierDefDto.PersonCarrier());
            t.AddDescriptor(new InjuryDefDto());
            new CarrierTkbTranslator().Inject(_w, s, t);
            new InjuryTkbTranslator().Inject(_w, s, t);
            CombatLife.ApplyHitCapabilities(_w, s, in _w.GetComponentRO<Health>(s));
            return s;
        }

        private const ActorCapabilities MoveAndFire = ActorCapabilities.CanMove | ActorCapabilities.CanShoot;

        /// <summary>⭐ C6 — PickUp walks to the man who is down, hands the walk back in reach, asks the owner on the interaction channel, and
        /// answers Success once he is carried by this unit, dragged. ✅ Red-proof: PickUp not stopping its walk ⇒ the locomotion channel
        /// still holds the MoveTo ⇒ red.</summary>
        [Fact]
        public void CE2152_PickUp_WalksToTheCasualty_ThenTakesHimThroughTheOwner()
        {
            var carrier = Man(Vector3.Zero, 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            var p = new PickUpNodeParams { Casualty = down, Mode = CarryMode.Dragged };

            Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref p, carrier, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(carrier).ActiveAction);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);              // not asking yet: out of reach

            _w.GetComponentRW<SimTransform>(carrier).Position = new Vector3(9f, 0f, 0f);              // the walk arrives
            Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref p, carrier, _w));
            Assert.Equal(0, _w.GetComponentRO<LocomotionChannel>(carrier).ActiveAction);              // the walk handed back
            Assert.Equal(BehaviorConstants.ActionIdPickUp, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(down));                                        // asked, not written

            Dispatch(carrier, new PickUpExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.PickUp(ref p, carrier, _w));
            Assert.Equal(carrier, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
            Assert.Equal(CarryMode.Dragged, _w.GetComponentRO<IsEmbarkedTag>(down).Mode);
            Assert.Equal(ActorCapabilities.CanMove, _w.GetComponentRO<ActorCapabilityState>(carrier).Capabilities & MoveAndFire);   // C7
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);             // the channel handed back
        }

        /// <summary>⭐ <c>CE-2152</c> R-e — the walk to him ends just short of reach (📐 measured live: the medic stopped 1.7 m from the man,
        /// whose body had been nudged): the node walks to him again rather than giving up — at most <c>MaxWalks</c> times in all, then it
        /// fails. 🔴 Red before: the first walk that ended out of reach failed the pick-up.</summary>
        [Fact]
        public void CE2152_PickUp_AWalkThatEndsJustShort_WalksAgain_ThenGivesUp()
        {
            var carrier = Man(Vector3.Zero, 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            var p = new PickUpNodeParams { Casualty = down, Mode = CarryMode.Dragged };
            Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref p, carrier, _w));
            for (int walk = 1; walk < CarryNodes.MaxWalks; walk++)
            {
                _w.GetComponentRW<SimTransform>(carrier).Position = new Vector3(8f, 0f, 0f);              // 2 m short of him …
                _w.GetComponentRW<LocomotionChannel>(carrier).Status = NodeStatus.Success;                // … and the walk says it arrived
                Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref p, carrier, _w));
                Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(carrier).ActiveAction);   // walking again
                Assert.Equal(NodeStatus.Running, _w.GetComponentRO<LocomotionChannel>(carrier).Status);
            }
            _w.GetComponentRW<LocomotionChannel>(carrier).Status = NodeStatus.Success;
            Assert.Equal(NodeStatus.Failure, CarryNodes.PickUp(ref p, carrier, _w));                      // the last walk too: give up
        }

        /// <summary>⭐ C-b — the carry end to end, node by node as the CarryCasualty tree runs them: pick him up, the plain move to the point
        /// starts AFRESH (not read as already arrived), put him down where he is held — beside the point, still down — and the carrier gets
        /// his fire back. ✅ Red-proofs: LeavePoint using the hull column for a person ⇒ he lands ~1 m to the carrier's right ⇒ red;
        /// PickUp not stopping its walk ⇒ the move node answers Success at once ⇒ red.</summary>
        [Fact]
        public void CE2152_TheCarrierDragsTheCasualtyToAPoint_AndPutsHimDownThere()
        {
            var carrier = Man(new Vector3(9f, 0f, 0f), 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            var take = new PickUpNodeParams { Casualty = down, Mode = CarryMode.Dragged };
            _w.GetComponentRW<LocomotionChannel>(carrier).ActiveAction = NavigationConstants.ActionIdMoveTo;   // a walk that arrived …
            _w.GetComponentRW<LocomotionChannel>(carrier).Status = NodeStatus.Success;                          // … and said so
            take.Walking = 1;
            Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref take, carrier, _w));
            Dispatch(carrier, new PickUpExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.PickUp(ref take, carrier, _w));

            var bring = new CgfNodes.MoveToLocationParams { X = 30f, Y = 0f, Speed = 3f, ArrivalRadius = 1.5f };
            Assert.Equal(NodeStatus.Running, CgfNodes.Action_WriteMoveToChannel(ref bring, carrier, _w));   // a NEW move, not the old Success

            // the drag arrives: the carrier at the point, facing +X; the casualty held 1 m behind him (EmbarkedStateSystem)
            _w.GetComponentRW<SimTransform>(carrier).Position = new Vector3(30f, 0f, 0f);
            new EmbarkedStateSystem().Execute(_w, 0.016f); new Fdp.Toolkit.Terrain.CarrySystem().Execute(_w, 0.016f);   // ⭐ CE-3719 — the ONE carry places him
            Assert.Equal(29f, _w.GetComponentRO<SimTransform>(down).Position.X, 3);

            // ⭐ CE-2173 slice 3c — "keep him" (CarryCasualty keep / SquadRecover): Success, and he stays on his carrier
            var keep = new PutDownNodeParams { Skip = 1 };
            Assert.Equal(NodeStatus.Success, CarryNodes.PutDown(ref keep, carrier, _w));
            Assert.Equal(carrier, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
            Assert.NotEqual(BehaviorConstants.ActionIdPutDown, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);

            var leave = new PutDownNodeParams();
            Assert.Equal(NodeStatus.Running, CarryNodes.PutDown(ref leave, carrier, _w));
            Assert.Equal(BehaviorConstants.ActionIdPutDown, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);
            Dispatch(carrier, new PutDownExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.PutDown(ref leave, carrier, _w));

            Assert.False(_w.HasComponent<IsEmbarkedTag>(down));
            Assert.Equal<System.Numerics.Vector3>(new Vector3(29f, 0f, 0f), _w.GetComponentRO<SimTransform>(down).Position);          // C-b1: where he was held
            Assert.Equal((ActorCapabilities)0, _w.GetComponentRO<ActorCapabilityState>(down).Capabilities & MoveAndFire);   // still down
            Assert.Equal(MoveAndFire, _w.GetComponentRO<ActorCapabilityState>(carrier).Capabilities & MoveAndFire);         // C7: fire back
            var again = new PutDownNodeParams();
            Assert.Equal(NodeStatus.Success, CarryNodes.PutDown(ref again, carrier, _w));                     // carrying nobody: at once
        }

        /// <summary>⭐ C3 / C-b4 — a man carried by someone else fails at once; a man who is NOT down is refused by the rules, and the
        /// carrier's pick-up fails when no answer comes. ✅ Red-proof: PickUp treating "carried by another" like "not yet carried" ⇒ it
        /// walks to him ⇒ red.</summary>
        [Fact]
        public void CE2152_PickUp_FailsForAManCarriedByAnother_AndForAManWhoIsNotDown()
        {
            var a = Man(new Vector3(0f, 5f, 0f), 100f);
            var b = Man(Vector3.Zero, 100f);
            var down = Man(new Vector3(1f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, a, mode: CarryMode.Dragged));
            var p = new PickUpNodeParams { Casualty = down };
            Assert.Equal(NodeStatus.Failure, CarryNodes.PickUp(ref p, b, _w));
            Assert.Equal(0, _w.GetComponentRO<LocomotionChannel>(b).ActiveAction);

            var healthy = Man(new Vector3(1f, 1f, 0f), 90f);
            var q = new PickUpNodeParams { Casualty = healthy };
            Assert.Equal(NodeStatus.Running, CarryNodes.PickUp(ref q, b, _w));
            var exec = new PickUpExecutor();
            Dispatch(b, exec);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(healthy));                                        // the rules refused
            ref var ch = ref _w.GetComponentRW<InteractionChannel>(b);
            exec.Execute(b, ref ch, _w, PickUpExecutor.ResultTimeoutSeconds + 1f);
            Assert.Equal(NodeStatus.Failure, CarryNodes.PickUp(ref q, b, _w));
        }

        [Fact]
        public void CE1056_Embark_AGoneVehicle_Fails_AndTheBoardingPointLiesWithinTheBoardingRange()
        {
            var soldier = Soldier(Vector3.Zero);
            var gone = new EmbarkNodeParams { Vehicle = Entity.Null };
            Assert.Equal(NodeStatus.Failure, EmbarkNodes.Embark(ref gone, soldier, _w));

            // the executor's range test agrees with where the walk stops: the boarding point lies within BoardingRange
            var vehicle = Vehicle(new Vector3(5f, 5f, 0f));
            Assert.True(Vector3.Distance(Embarkation.BoardingPoint(_w, vehicle), new Vector3(5f, 5f, 0f)) < Embarkation.BoardingRange(_w, vehicle));
        }
    

        // ── CE-2173 slice 3 (B10; docs/designs/air-attack/DESIGN_Air_Operations.md §9) — a carried man is SEATED, not boarded on his carrier ──

        /// <summary>⭐⭐ <c>CE-13472</c> — a man with a casualty in his ARMS walks UPRIGHT to the vehicle, also when he feels threatened: nobody crouches along carrying a man. The loader who carries
        /// nobody still moves as he would (crouched under a threat). 🔴 Before: crouched, at half the carry's pace — 0.49 m/s on the wire.</summary>
        [Fact]
        public void CE13472_ACarrierWalksUpright_EvenThreatened()
        {
            _w.SetSingleton(new GlobalTime { TotalTime = 20.0, DeltaTime = 0.1f, TimeScale = 1f }); _w.SetSimulationTime(20f);
            if (!_w.IsComponentTypeRegistered<RecentSenses>()) _w.RegisterComponent<RecentSenses>();
            if (!_w.IsComponentTypeRegistered<StanceIntent>()) _w.RegisterComponent<StanceIntent>();
            Entity Threatened(float x)
            {
                var man = Man(new Vector3(x, 0f, 0f), 100f);
                _w.AddComponent(man, new StanceIntent { TargetStance = StanceId.Crouched });
                _w.AddComponent(man, new RecentSenses { NearMiss = 19.5, SeenMask = 1u << (int)Fdp.Toolkit.Perception.Events.SensorChange.NearMiss });
                return man;
            }
            var vehicle = Vehicle(new Vector3(40f, 0f, 0f));
            var carrier = Threatened(9f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));
            Assert.True(Embarkation.CarriesInArms(_w, carrier));
            var p = new LoadCasualtyNodeParams { Vehicle = vehicle };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(StanceId.Standing, _w.GetComponentRO<StanceIntent>(carrier).TargetStance);

            var dragger = Threatened(5f);
            var dragged = Man(new Vector3(6f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, dragged, dragger, mode: CarryMode.Dragged));
            Assert.False(Embarkation.CarriesInArms(_w, dragger));
            var q = new LoadCasualtyNodeParams { Vehicle = vehicle };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref q, dragger, _w));
            Assert.Equal(StanceId.Crouched, _w.GetComponentRO<StanceIntent>(dragger).TargetStance);   // he who drags keeps low
        }

        /// <summary>⭐ <c>CE-2173</c> — LoadCasualty walks the carrier to the vehicle with the man carried, puts him down beside it, then boards
        /// HIM (the embark action with <c>Passenger</c> = the man): he ends in the vehicle's own seat, nobody carries him, and the carrier
        /// is free to board. ✅ Red-proofs: boarding the carrier instead (Passenger left null) ⇒ the man is never aboard the vehicle ⇒ red;
        /// skipping the put-down ⇒ the man is still on his carrier's list when he is asked aboard ⇒ red.</summary>
        [Fact]
        public void CE2173_LoadCasualty_PutsTheCarriedManDown_AndSeatsHimInTheVehicle()
        {
            var vehicle = Vehicle(new Vector3(30f, 0f, 0f));
            var carrier = Man(new Vector3(9f, 0f, 0f), 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));
            var p = new LoadCasualtyNodeParams { Vehicle = vehicle };

            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(carrier).ActiveAction);   // walks, carrying
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);

            _w.GetComponentRW<SimTransform>(carrier).Position = Embarkation.BoardingPoint(_w, vehicle);       // the walk arrives
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(BehaviorConstants.ActionIdPutDown, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);   // first: down
            Dispatch(carrier, new PutDownExecutor(), PutDownExecutor.PutDownSeconds);   // ⭐ CE-3932 — laid down over 6.6 s
            Assert.True(Embarkation.LoadOf(_w, carrier).IsNull);
            // ⭐ CE-2225 — he lies a body-length from his carrier, on the far side from the vehicle: OUTSIDE the boarding range himself
            //   (live ua-air-rescue). The loader is in range, so the loading goes on.
            var away = Vector3.Normalize(Embarkation.BoardingPoint(_w, vehicle) - _w.GetComponentRO<SimTransform>(vehicle).Position);
            _w.GetComponentRW<SimTransform>(down).Position = Embarkation.BoardingPoint(_w, vehicle) + away * 2.5f;
            Assert.True(Vector3.Distance(_w.GetComponentRO<SimTransform>(down).Position, _w.GetComponentRO<SimTransform>(vehicle).Position)
                        > Embarkation.BoardingRange(_w, vehicle));

            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);    // then: seat him
            Dispatch(carrier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref p, carrier, _w));

            Assert.Equal(vehicle, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);                      // in the vehicle's seat
            Assert.Equal(CarryMode.Seated, _w.GetComponentRO<IsEmbarkedTag>(down).Mode);
            Assert.Equal(1, _w.GetComponentRO<PassengerBuffer>(vehicle).Count);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(carrier));                                            // the carrier is still out
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);                     // the channel handed back

            var none = new LoadCasualtyNodeParams { Vehicle = vehicle };
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref none, Man(Vector3.Zero, 100f), _w));  // carrying nobody: done
        }

        /// <summary>
        /// ⭐ <c>CE-15051</c> — a loader jostled out of the boarding range after he laid the man down (or while the seating was asked) walks back up to the vehicle, then seats him.
        /// 🔴 Red-proof (compiles): <c>OutOfReach</c> only while carrying ⇒ the seating is started from too far and waits for ever ⇒ red (📐 <c>ir-traffic-accident</c>: 100 s).
        /// </summary>
        [Theory]
        [InlineData(false)]   // pushed away before the seating starts
        [InlineData(true)]    // pushed away while it waits
        public void CE15051_ALoaderPushedOutOfRange_WalksBack_AndSeatsHim(bool seatingAsked)
        {
            var vehicle = Vehicle(new Vector3(30f, 0f, 0f));
            var point = Embarkation.BoardingPoint(_w, vehicle);
            var carrier = Man(point, 100f);
            var down = Man(point, 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));
            var p = new LoadCasualtyNodeParams { Vehicle = vehicle };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Dispatch(carrier, new PutDownExecutor(), PutDownExecutor.PutDownSeconds);
            Assert.True(Embarkation.LoadOf(_w, carrier).IsNull);
            if (seatingAsked) Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));

            var away = Vector3.Normalize(point - (Vector3)_w.GetComponentRO<SimTransform>(vehicle).Position);
            _w.GetComponentRW<SimTransform>(carrier).Position = _w.GetComponentRO<SimTransform>(vehicle).Position + away * (Embarkation.BoardingRange(_w, vehicle) + 0.5f);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(carrier).ActiveAction);   // he walks back
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);

            _w.GetComponentRW<SimTransform>(carrier).Position = point;
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponentRO<InteractionChannel>(carrier).ActiveAction);
            Dispatch(carrier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(vehicle, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
        }

        /// <summary>
        /// ⭐ <c>CE-13308</c> (Urban Incident §20.1, SD-7) — loading a casualty into the catalogue's AMBULANCE opens its two rear leaves (0, 1) before he goes in,
        /// they stay open while it stands, and driving away shuts them. 🔴 Red-proofs: no ask from <c>LoadCasualty</c> ⇒ shut when he arrives ⇒ red; no
        /// close on driving off ⇒ still open under way ⇒ red. ⭐ CE-13409 — the bearer walks to the REAR doors and the casualty lies in the back: 🔴 <c>LaidInTheBack</c>
        /// answering false ⇒ he is walked to the cab and seated beside the driver.
        /// </summary>
        [Fact]
        public void CE13308_LoadingACasualty_OpensTheAmbulancesRearDoors_AndDrivingOffShutsThem()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var type = db.GetByType(Hrot.Map.Common.TkbEntityTypes.Truck_Ambulance)!;
            var ambulance = _w.CreateEntity();
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(_w, ambulance, type);
            if (!_w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(ambulance))
                _w.AddComponent(ambulance, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type.TkbType });
            _w.AddComponent(ambulance, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            var carrier = Man(new Vector3(9f, 0f, 0f), 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));

            var arbiter = new Fdp.Toolkit.Behavior.Systems.VehicleOpeningsSystem();
            double now = 0;
            void Run(double seconds)
            {
                for (double until = now + seconds; now < until;)
                {
                    now += 0.25;
                    _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = now });
                    _w.Bus.SwapBuffers();
                    arbiter.Execute(_w, 0.25f);
                }
            }
            float Open(int id)
            {
                var openings = VehicleOpeningsCatalog.Of(type);
                int slot = System.Array.FindIndex(openings, o => o.Id == id);
                return _w.GetComponentRO<VehicleOpenings>(ambulance).ProgressAt(slot, openings[slot].OpenSeconds, now);
            }
            Run(0.5);   // the arbiter sees it: every leaf shut
            var p = new LoadCasualtyNodeParams { Vehicle = ambulance };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // still walking to it
            Run(2);
            Assert.Equal((0f, 0f), (Open(0), Open(1)));
            Assert.True(p.WalkTo.X < 30f - 2.95f && System.MathF.Abs(p.WalkTo.Y) < 1.2f, $"⭐ CE-13409 — behind the ambulance, at its rear doors: {p.WalkTo}");

            _w.GetComponentRW<SimTransform>(carrier).Position = p.WalkTo;
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // there: asks, and puts him down
            Run(2);
            Assert.Equal((1f, 1f), (Open(0), Open(1)));                                        // open before he is in
            Assert.Equal((0f, 0f), (Open(2), Open(3)));                                        // the cab's doors are not asked for
            Dispatch(carrier, new PutDownExecutor(), PutDownExecutor.PutDownSeconds);   // ⭐ CE-3932 — laid down over 6.6 s
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Dispatch(carrier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(ambulance, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
            Assert.InRange((int)_w.GetComponentRO<IsEmbarkedTag>(down).Seat, 2, 3);            // ⭐ CE-13409 — in the back, never beside the driver
            Run(10);
            Assert.Equal((1f, 1f), (Open(0), Open(1)));                                        // held while it stands

            _w.SetComponent(ambulance, new SimVelocity { Linear = new Vector3(3f, 0f, 0f) });
            Run(3);
            Assert.Equal((0f, 0f), (Open(0), Open(1)));                                        // driven away: shut
        }

        /// <summary>⭐⭐ <c>CE-13474</c> — a WOUNDED man who walks to the catalogue's AMBULANCE (told to, CE-15056) takes a seat in the BACK, through its rear doors — ⛔ never
        /// the cab passenger seat; a healthy man still takes the first free seat. 📐 lc-showcase-traffic-accident (live): the hurt driver got in by the cab door, twice.
        /// 🔴 Red-proof: the wounded clause removed ⇒ the cab seat.</summary>
        [Fact]
        public void CE13474_AWoundedManWalkingToTheAmbulance_TakesASeatInTheBack()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var type = db.GetByType(Hrot.Map.Common.TkbEntityTypes.Truck_Ambulance)!;
            var ambulance = _w.CreateEntity();
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(_w, ambulance, type);
            if (!_w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(ambulance))
                _w.AddComponent(ambulance, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type.TkbType });
            _w.AddComponent(ambulance, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            var hurt = Man(new Vector3(20f, 0f, 0f), 45f);                                     // wounded, on his feet
            var well = Man(new Vector3(20f, 2f, 0f), 100f);
            Assert.Equal(Fdp.Toolkit.Combat.InjuryState.Wounded, Fdp.Toolkit.Combat.Injury.StateOf(_w, hurt));
            Assert.InRange(Embarkation.SeatFor(_w, hurt, ambulance), 2, 3);                    // ⭐ in the back (CE-13409's rear seats)
            Assert.NotInRange(Embarkation.SeatFor(_w, well, ambulance), 2, 3);                 // a healthy man: the first free seat, as before
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13455</c> — the bearer's walk to the ambulance's REAR door ends there, outside the circle round its centre (📐 <c>ir-triage-transport</c>: 5.6 m
        /// from the middle, the circle 5.5 m): he still puts the man down and seats him, from the door. 🔴 Red-proof: the reach tested on the circle only
        /// (<c>OutOfReachOrDoor</c> ⇒ <c>OutOfReach</c>) ⇒ the walk ends "out of reach", LoadCasualty fails, and he stands there with the man in his arms.
        /// </summary>
        [Fact]
        public void CE13455_AtTheAmbulancesRearDoor_OutsideItsCircle_HePutsTheManDown_AndSeatsHim()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var type = db.GetByType(Hrot.Map.Common.TkbEntityTypes.Truck_Ambulance)!;
            var ambulance = _w.CreateEntity();
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(_w, ambulance, type);
            if (!_w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(ambulance))
                _w.AddComponent(ambulance, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type.TkbType });
            _w.AddComponent(ambulance, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            var small = new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.3f };   // a circle that does not hold the rear door
            if (_w.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(ambulance)) _w.SetComponent(ambulance, small); else _w.AddComponent(ambulance, small);
            var carrier = Man(new Vector3(9f, 0f, 0f), 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));

            var p = new LoadCasualtyNodeParams { Vehicle = ambulance };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // walking to the rear door
            Assert.True(Vector3.Distance(p.WalkTo, new Vector3(30f, 0f, 0f)) > Embarkation.BoardingRange(_w, ambulance),
                        $"the premise: the rear door {p.WalkTo} lies outside the circle ({Embarkation.BoardingRange(_w, ambulance)} m)");

            _w.GetComponentRW<SimTransform>(carrier).Position = p.WalkTo;   // he is there, and his walk has ended
            LocomotionMoveTo.Stop(_w, carrier);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // ⛔ was Failure: "out of reach" at the door
            Dispatch(carrier, new PutDownExecutor(), PutDownExecutor.PutDownSeconds);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // laid down: now seat him
            Dispatch(carrier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(ambulance, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13455</c> — the ambulance settles 1.7 m on after the bearer sets off (inside <c>RewalkMetres</c>, so no re-walk while he walks): his walk ends
        /// 1.7 m short of the door, outside the circle. He walks again to where the door is now, and loads the man. 🔴 Red-proof: no re-walk when the
        /// door moved (<c>DoorMovedM</c> ⇒ ∞) ⇒ Failure there, the man still in his arms — 📐 exactly the deterministic <c>ir-triage-transport</c> run.
        /// </summary>
        [Fact]
        public void CE13455_TheDoorMovedWhileHeWalked_HeWalksAgain_AndLoadsTheMan()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var type = db.GetByType(Hrot.Map.Common.TkbEntityTypes.Truck_Ambulance)!;
            var ambulance = _w.CreateEntity();
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(_w, ambulance, type);
            if (!_w.HasComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>(ambulance))
                _w.AddComponent(ambulance, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type.TkbType });
            _w.AddComponent(ambulance, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
            var small = new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.3f };   // a circle that does not hold the rear door
            if (_w.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(ambulance)) _w.SetComponent(ambulance, small); else _w.AddComponent(ambulance, small);
            var carrier = Man(new Vector3(9f, 0f, 0f), 100f);
            var down = Man(new Vector3(10f, 0f, 0f), 20f);
            Assert.Equal(EmbarkResult.Applied, Embarkation.TryEmbark(_w, down, carrier, mode: CarryMode.Carried));

            var p = new LoadCasualtyNodeParams { Vehicle = ambulance };
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // walking to the rear door
            var first = p.WalkTo;
            _w.GetComponentRW<SimTransform>(ambulance).Position = new Vector3(31.7f, 0f, 0f);   // it settles on, 1.7 m
            _w.GetComponentRW<SimTransform>(carrier).Position = first;                          // his walk ends where it was sent
            LocomotionMoveTo.Stop(_w, carrier);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // ⛔ was Failure: walks again
            Assert.True(p.WalkTo.X > first.X + 1.5f, $"to where the door is now: {first} → {p.WalkTo}");

            _w.GetComponentRW<SimTransform>(carrier).Position = p.WalkTo;
            LocomotionMoveTo.Stop(_w, carrier);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));   // there: puts him down
            Dispatch(carrier, new PutDownExecutor(), PutDownExecutor.PutDownSeconds);
            Assert.Equal(NodeStatus.Running, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Dispatch(carrier, new EmbarkExecutor());
            Assert.Equal(NodeStatus.Success, CarryNodes.LoadCasualty(ref p, carrier, _w));
            Assert.Equal(ambulance, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
        }

        // ── CE-1154 (docs/DESIGN_Entity_Control.md §8h U-1, U-2, U-6, U-7, §8h.6) — the operator's USE key on the brain ───────────────

        private Fdp.Toolkit.Replication.Services.NetworkEntityMap NetMap()
        {
            if (!_w.HasSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>())
                _w.SetSingletonManaged(new Fdp.Toolkit.Replication.Services.NetworkEntityMap());
            return _w.GetSingletonManaged<Fdp.Toolkit.Replication.Services.NetworkEntityMap>()!;
        }

        private int NetIdOf(Entity e)
        {
            int id = 7000 + e.Index;
            if (!NetMap().TryGetEntity(id, out _)) NetMap().Register(id, e);
            return id;
        }

        /// <summary>A possessed operator: a soldier with a navigation intent (the operator behaviour drives it) and a station frame.</summary>
        private Entity Operator(Vector3 at)
        {
            var s = Man(at, 100f);
            _w.AddComponent(s, new NavigationIntent());
            // the possession registers the frame component on the brain host when it first holds a unit (PossessionSystem)
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Possession.OperatorInput>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.OperatorInput>();
            _w.AddComponent(s, new Fdp.Toolkit.Behavior.Possession.OperatorInput { Seq = 1 });
            return s;
        }

        private Entity DoorAt(Vector3 at, Fdp.Toolkit.Terrain.TerrainDoorState state)
        {
            var d = _w.CreateEntity();
            _w.AddComponent(d, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(d, new Fdp.Toolkit.Terrain.DoorState { State = state });
            return d;
        }

        /// <summary>The station's next frame: a new <c>Seq</c>; a use press bumps <c>UseSeq</c> and names the target.</summary>
        private void Press(Entity op, Entity target, byte verb = 0)
        {
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++;
            unchecked { input.UseSeq++; }
            input.UseVerb = verb;
            input.UseTarget = target.IsNull ? 0 : NetIdOf(target);
        }

        private void Tick(Entity op, ref OperatorControlBehavior.ManualControlState ws)
        {
            var p = default(OperatorControlBehavior.ManualControlParams);
            OperatorControlBehavior.ManualControl(ref p, ref ws, op, _w);
        }

        private Fdp.Toolkit.Behavior.Possession.OperatorUseStatus StatusOf(Entity op) => _w.GetComponentRO<Fdp.Toolkit.Behavior.Possession.OperatorUseStatus>(op);

        /// <summary>What the interaction dispatcher and the door's owner do for a door action: enter, spend its time, raise the one
        /// command, the owner applies it next frame, the executor reads the replicated state back.</summary>
        private void DispatchDoor(Entity op, Fdp.Toolkit.Terrain.DoorVerb verb)
        {
            var exec = new DoorActionExecutor(verb);
            ref var ch = ref _w.GetComponentRW<InteractionChannel>(op);
            exec.OnEnter(op, ref ch, _w);
            exec.Execute(op, ref ch, _w, Fdp.Toolkit.Terrain.DoorRules.ActionSeconds(verb) + 0.1f);
            _w.Bus.SwapBuffers();
            new Fdp.Toolkit.Terrain.DoorCommandSystem().Execute(_w, 0.016f);
            ref var ch2 = ref _w.GetComponentRW<InteractionChannel>(op);
            if (ch2.Status == NodeStatus.Running) exec.Execute(op, ref ch2, _w, 0.016f);
        }

        /// <summary>⭐ <c>CE-1212</c> (docs/DESIGN_Entity_Control.md §8j L-1) — the lean the operator holds reaches his replicated
        /// <c>Lean</c> through its one writer, and goes when he lets go of the key; when the possession ends his body stands straight.</summary>
        [Fact]
        public void CE1212_TheOperatorsLean_IsSetByHisBrain_AndGoesWithTheKey_AndWithThePossession()
        {
            var op = Operator(Vector3.Zero);
            var ws = default(OperatorControlBehavior.ManualControlState);
            void Hold(Fdp.Toolkit.Combat.LeanSide side)
            {
                ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
                input.Seq++;
                input.Lean = (byte)side;
                Tick(op, ref ws);
            }
            Tick(op, ref ws);
            Assert.False(_w.HasComponent<Fdp.Toolkit.Combat.Lean>(op));                          // never leaned: nothing added
            Hold(Fdp.Toolkit.Combat.LeanSide.LeanLeft);
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanLeft, Fdp.Toolkit.Combat.Leans.Of(_w, op));
            Hold(Fdp.Toolkit.Combat.LeanSide.LeanRight);
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanRight, Fdp.Toolkit.Combat.Leans.Of(_w, op));
            Hold(Fdp.Toolkit.Combat.LeanSide.LeanNone);
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanNone, Fdp.Toolkit.Combat.Leans.Of(_w, op));

            Hold(Fdp.Toolkit.Combat.LeanSide.LeanLeft);                                          // leaning when the possession ends
            if (!_w.HasComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>(op))
                _w.AddComponent(op, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            _w.SetAuthority<Fdp.Toolkit.Behavior.Components.BehaviorState>(op, true);
            new Fdp.Toolkit.Behavior.Possession.PossessionSystem(Hrot.Map.Definitions.Behavior.BehaviorNames.OperatorControl).Execute(_w, 0.016f);
            Assert.Equal(Fdp.Toolkit.Combat.LeanSide.LeanNone, Fdp.Toolkit.Combat.Leans.Of(_w, op));   // let go with the body
        }

        /// <summary>⭐⭐ Simulated devices S1d-3 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.10 D-63 / R4-3 / D-75 — rehomes CE-1219's rail, whose
        /// B level is gone): while a view of his station shows a hand-held device he CARRIES (its frame's <c>Viewed</c>), his brain raises the held
        /// binoculars through their one writer — a man of a type with no pockets binoculars, so the DEVICE is what lets him (R4-3); unviewed, they go down;
        /// a viewed device he does NOT carry raises nothing; the possession's end puts them away. ✅ Red-proof: <c>CarriedDevices.AnyViewed</c> → false ⇒ red.</summary>
        [Fact]
        public void S1d3_AViewedCarriedDevice_RaisesHisBinoculars_UnviewedLowersThem_AndThePossessionsEndPutsThemAway()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            db.Register(new TkbTemplate("Rifleman", 4547L));                                   // no pocket binoculars
            _w.SetSingletonManaged<ITkbDatabase>(db);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>()) _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInfo>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>();
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInput>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInput>();
            Entity Op()
            {
                var op = Operator(Vector3.Zero);
                _w.AddComponent(op, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(4547L) });
                if (!_w.HasComponent<WeaponPosture>(op)) _w.AddComponent(op, new WeaponPosture());
                if (!_w.HasComponent<PassengerBuffer>(op)) _w.AddComponent(op, new PassengerBuffer());
                return op;
            }
            Entity Device()
            {
                var d = _w.CreateEntity();
                _w.AddComponent(d, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 78, Behavior = new FixedString64("DeviceBinoculars") });
                return d;
            }
            void Viewed(Entity device, bool on, Entity op, ref OperatorControlBehavior.ManualControlState ws)
            {
                var c = new Fdp.Toolkit.Behavior.Devices.DeviceControl { Viewed = on ? (byte)1 : (byte)0 };
                var input = new Fdp.Toolkit.Behavior.Devices.DeviceInput { Control = c };
                if (_w.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInput>(device)) _w.SetComponent(device, input); else _w.AddComponent(device, input);
                _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op).Seq++;
                Tick(op, ref ws);
            }
            var eyes = Op();
            var binoculars = Device();
            _w.GetComponentRW<PassengerBuffer>(eyes).Passengers[4] = binoculars;               // in his first kit station
            var ws = default(OperatorControlBehavior.ManualControlState);
            Viewed(binoculars, false, eyes, ref ws);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_w, eyes));                          // carried, not viewed: down
            Viewed(binoculars, true, eyes, ref ws);
            Assert.True(HeldItems.BinocularsUp(_w, eyes));                                     // viewed: raised (the device is his binoculars, R4-3)
            Viewed(binoculars, false, eyes, ref ws);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_w, eyes));                          // the view left it: lowered

            var plain = Op();
            var lying = Device();                                                              // a device he does not carry, viewed
            var ws2 = default(OperatorControlBehavior.ManualControlState);
            Viewed(lying, true, plain, ref ws2);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_w, plain));

            Viewed(binoculars, true, eyes, ref ws);                                            // up when the possession ends
            if (!_w.HasComponent<BehaviorState>(eyes)) _w.AddComponent(eyes, new BehaviorState());
            _w.SetAuthority<BehaviorState>(eyes, true);
            new Fdp.Toolkit.Behavior.Possession.PossessionSystem(Hrot.Map.Definitions.Behavior.BehaviorNames.OperatorControl).Execute(_w, 0.016f);
            Assert.Equal(HeldItemKind.None, HeldItems.Of(_w, eyes));                          // put away with the body
        }

        // ── ⭐⭐ CE-13384 — the player's crime acts (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §14) ──

        private Fdp.Toolkit.Behavior.Possession.UseAction UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind verb, Entity target)
            => new(verb, verb.ToString(), 0, true, Fdp.Toolkit.Behavior.Possession.UseReason.Ok, target, 3f);

        private void SideOf(Entity e, ForceId side)
        {
            if (!_w.IsComponentTypeRegistered<EntityInfo>()) _w.RegisterComponent<EntityInfo>();
            if (_w.HasComponent<EntityInfo>(e)) _w.GetComponentRW<EntityInfo>(e).ForceId = side; else _w.AddComponent(e, new EntityInfo { ForceId = side });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13384</c> — THE ONE TABLE of which use press is a crime: a CIVILIAN car taken by a civilian, by a man turned hostile, but ⛔ not by a policeman;
        /// getting into an EMPTY civilian car (the civilian car has no driver seat: Board is how it is taken), ⛔ not one with someone in it; a LOCKED door forced,
        /// ⛔ not a closed one; a bag taken. 🔴 Red-proof (compiling): the Friend test dropped ⇒ the policeman "steals" ⇒ red.
        /// </summary>
        [Fact]
        public void CE13384_TheCrimeTable_ACivilianCarTaken_ALockedDoorForced_ABagTaken_ButNotAPolicemanOrAClosedDoor()
        {
            var V = Fdp.Toolkit.Behavior.Possession.UseVerbKind.Drive;
            var car = Vehicle(new Vector3(3f, 0f, 0f));
            var civilian = Operator(Vector3.Zero);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.Of(_w, civilian, UseOn(V, car)));
            var hostile = Operator(new Vector3(0f, 2f, 0f));
            SideOf(hostile, ForceId.Hostile);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.Of(_w, hostile, UseOn(V, car)));
            var police = Operator(new Vector3(0f, 4f, 0f));
            SideOf(police, ForceId.Friend);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.NoCrime, CrimeActs.Of(_w, police, UseOn(V, car)));
            var policeCar = Vehicle(new Vector3(3f, 4f, 0f));
            SideOf(policeCar, ForceId.Friend);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.NoCrime, CrimeActs.Of(_w, police, UseOn(V, policeCar)));
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.Of(_w, civilian, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.Board, car)));   // empty
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.NoCrime, CrimeActs.Of(_w, police, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.Board, car)));
            var taxi = Vehicle(new Vector3(3f, 8f, 0f));
            _w.GetComponentRW<PassengerBuffer>(taxi).Count = 1;   // someone is in it already
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.NoCrime, CrimeActs.Of(_w, civilian, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.Board, taxi)));

            var locked = DoorAt(new Vector3(1f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Locked);
            var closed = DoorAt(new Vector3(1f, 1f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.BreakIn, CrimeActs.Of(_w, civilian, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.BreachDoor, locked)));
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.NoCrime, CrimeActs.Of(_w, civilian, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.BreachDoor, closed)));
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.Mugging, CrimeActs.Of(_w, civilian, UseOn(Fdp.Toolkit.Behavior.Possession.UseVerbKind.TakeBag, police)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13384</c> — through the USE KEY: forcing a locked door is MARKED ON HIM (the door's place, for <c>BreakInSeconds</c>), the breach still starts;
        /// opening a closed door marks nothing. 🔴 Red-proof (compiling): the mark dropped from <c>OperateUse</c> ⇒ no <c>CrimeAct</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE13384_ForcingALockedDoor_ThroughTheUseKey_IsMarkedOnHim_OpeningAClosedOneIsNot()
        {
            var op = Operator(Vector3.Zero);
            var locked = DoorAt(new Vector3(1f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Locked);
            var ws = default(OperatorControlBehavior.ManualControlState);
            var offers = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, locked);
            int breach = System.Array.FindIndex(offers, a => a.Verb == Fdp.Toolkit.Behavior.Possession.UseVerbKind.BreachDoor);
            Assert.True(breach >= 0, "a locked door offers Breach");
            Press(op, locked, (byte)breach);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdBreachDoor, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);   // the breach itself, as before
            Assert.True(_w.HasComponent<Hrot.Map.Common.Components.CrimeAct>(op), "forcing a locked door is a break-in, marked on him");
            var act = _w.GetComponentRO<Hrot.Map.Common.Components.CrimeAct>(op);
            Assert.Equal((Hrot.Map.Common.Components.CrimeActKind.BreakIn, new Vector3(1f, 0f, 0f)), (act.Kind, act.At));
            Assert.Equal(_w.SimulationTime + CrimeActs.BreakInSeconds, (double)act.Until, 3);

            var other = Operator(new Vector3(0f, 5f, 0f));
            var closed = DoorAt(new Vector3(1f, 5f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            var ws2 = default(OperatorControlBehavior.ManualControlState);
            Press(other, closed);
            Tick(other, ref ws2);
            Assert.False(_w.HasComponent<Hrot.Map.Common.Components.CrimeAct>(other), "opening a closed door is no crime");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13384</c> — "Take the bag" through the USE KEY: her bag goes to HIM (aero's <c>Bags.Take</c>, the one way a bag changes hands), the press is Done
        /// at once (no executor), and the mugging is marked on him. ⛔ While her hands are down it is refused (she holds on) and nothing changes hands.
        /// 🔴 Red-proof (compiling): the TakeBag branch dropped from <c>OperateUse</c> ⇒ the press starts action 0 and the bag stays with her ⇒ red.
        /// </summary>
        [Fact]
        public void CE13384_TakingTheBag_ThroughTheUseKey_HerBagIsHis_AndTheMuggingIsMarked()
        {
            var op = Operator(Vector3.Zero);
            _w.AddComponent(op, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            var her = Man(new Vector3(1.5f, 0f, 0f), 100f);
            _w.AddComponent(her, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Fdp.Toolkit.Combat.HeldItems.Set(_w, her, Fdp.Toolkit.Combat.Components.HeldItemKind.Bag);
            var ws = default(OperatorControlBehavior.ManualControlState);

            Press(op, her);
            Tick(op, ref ws);
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseOutcome.Refused, Fdp.Toolkit.Behavior.Possession.UseReason.HoldsOn), (StatusOf(op).Outcome, StatusOf(op).Reason));
            Assert.Equal(Fdp.Toolkit.Combat.Components.HeldItemKind.Bag, Fdp.Toolkit.Combat.HeldItems.Of(_w, her));
            Assert.False(_w.HasComponent<Hrot.Map.Common.Components.CrimeAct>(op));

            Fdp.Toolkit.Combat.Gestures.Set(_w, her, Fdp.Toolkit.Combat.GestureKind.HandsUp);   // the gun on her (CE-13380): she gives it up
            Press(op, her);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal((Fdp.Toolkit.Combat.Components.HeldItemKind.Bag, Fdp.Toolkit.Combat.Components.HeldItemKind.None),
                (Fdp.Toolkit.Combat.HeldItems.Of(_w, op), Fdp.Toolkit.Combat.HeldItems.Of(_w, her)));
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.Mugging, _w.GetComponentRO<Hrot.Map.Common.Components.CrimeAct>(op).Kind);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);   // no executor was started
        }

        /// <summary>⭐⭐ <c>CE-13466</c> — a player at the driver's door of a parked civilian car is offered Drive and sits in a DRIVER's seat (so his station takes the wheel); at a rear door he is a
        /// passenger. 🔴 Before: seat 0 was a Passenger seat — "Get in", role Passenger, no drive.</summary>
        [Fact]
        public void CE13466_APlayerAtTheCivilianCarsDriverDoor_IsItsDriver_AtARearDoorAPassenger()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<ITkbDatabase>(db);
            var car = Vehicle(Vector3.Zero);
            _w.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar });
            Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar, out var type));
            var declared = type!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!;
            var seats = new CarrierSeats { SeatCount = (byte)declared.Seats.Count };
            for (int i = 0; i < declared.Seats.Count; i++) seats.Roles[i] = declared.Seats[i].Role;
            if (_w.HasComponent<CarrierSeats>(car)) _w.SetComponent(car, seats); else _w.AddComponent(car, seats);

            var op = Player(DoorPoint(car, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft) + new Vector3(0f, 0.3f, 0f));
            var first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseVerbKind.Drive, SeatRole.Driver, true), (first.Verb, first.Role, first.Available));
            int seat = Embarkation.SeatFor(_w, op, car, first.Role);
            Assert.Equal((0, SeatRole.Driver), (seat, BoardingDoors.RoleOf(_w, car, seat)));

            _w.GetComponentRW<SimTransform>(op).Position = DoorPoint(car, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft);
            first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseVerbKind.Board, SeatRole.Passenger), (first.Verb, first.Role));
            Assert.Equal(2, Embarkation.SeatFor(_w, op, car, first.Role));
        }

        // ── ⭐⭐ CE-13410 — the carjacking (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §19) ──

        private Entity OccupiedCar(out Entity driver, out Entity passenger)
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.UrbanCombatTkbCatalog.RegisterAll(db);
            _w.SetSingletonManaged<ITkbDatabase>(db);
            var car = Vehicle(Vector3.Zero);
            _w.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Urban_CivilianCar });
            _w.AddComponent(car, new SimVelocity());
            var men = new Entity[2];
            for (int i = 0; i < 2; i++)   // seat 0 at the wheel, seat 2 behind him
            {
                men[i] = Man(Vector3.Zero, 100f);
                _w.AddComponent(men[i], new IsEmbarkedTag { VehicleEntity = car, Seat = (byte)(2 * i) });
                ref var list = ref _w.GetComponentRW<PassengerBuffer>(car);
                list.Passengers[2 * i] = men[i];
                list.Count++;
            }
            driver = men[0]; passenger = men[1];
            return car;
        }

        /// <summary>What was raised since the last look: who was told to get out, the blow, and the order the car got.</summary>
        private (Entity[] Out, float Down, string? Car) Raised()
        {
            _w.Bus.SwapBuffers();
            var gone = new System.Collections.Generic.List<Entity>();
            foreach (var c in _w.Bus.Read<Fdp.Toolkit.Behavior.Events.DisembarkEntityCommand>()) gone.Add(c.Passenger);
            float down = 0f;
            foreach (var d in _w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) down = d.EffectSeconds;
            string? car = null;
            foreach (var o in _w.Bus.ReadManaged<Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent>()) car = o.IntentId;
            return (gone.ToArray(), down, car);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13410</c> — the player's use key at the DRIVER'S DOOR of a standing civilian car with somebody at the wheel: with a weapon in his hands "Pull the driver out" is the tap, without one it stands behind Board. The press
        /// puts everybody out, the driver struck down until he has lain on the ground, tells the car to stand and marks a car theft on him. ⛔ Not from the other side of the car, not while it rolls, not from an empty one.
        /// 🔴 Red-proofs (compiling): the door not asked ⇒ offered from the pavement side · the speed not asked ⇒ offered on a rolling car · the blow left out ⇒ he just gets out.
        /// </summary>
        [Fact]
        public void CE13410_ThePlayerPullsTheDriverOut_AtHisDoor_OfAStandingCar()
        {
            var V = Fdp.Toolkit.Behavior.Possession.UseVerbKind.PullOut;
            var car = OccupiedCar(out var driver, out var passenger);
            var op = Operator(new Vector3(0.5f, 1.8f, 0f));   // at the front left door
            int Offer() => System.Array.FindIndex(Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car), a => a.Verb == V && a.Available);
            Assert.True(Offer() > 0, "unarmed: behind Board");
            var gun = Vehicle(Vector3.Zero);
            _w.AddComponent(gun, new Fdp.Toolkit.Combat.WeaponSystemParams());
            _w.GetComponentRW<PassengerBuffer>(op).Passengers[CarryStations.Hands(_w, op)] = gun;
            Assert.Equal(0, Offer());
            _w.GetComponentRW<SimVelocity>(car).Linear = new Vector3(2f, 0f, 0f);
            Assert.True(Offer() < 0, "it rolls");
            _w.GetComponentRW<SimVelocity>(car).Linear = Vector3.Zero;
            _w.GetComponentRW<SimTransform>(op).Position = new Vector3(0.5f, -1.8f, 0f);
            Assert.True(Offer() < 0, "the pavement side");
            _w.GetComponentRW<SimTransform>(op).Position = new Vector3(0.5f, 1.8f, 0f);

            var ws = default(OperatorControlBehavior.ManualControlState);
            Raised();
            Press(op, car);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            var (gone, down, order) = Raised();
            Assert.Equal(new[] { driver, passenger }, gone);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.BoardingClipDto.Of(Fdp.Toolkit.Tkb.Domain.BoardingStyle.Sit, @out: true).Seconds + Carjacking.LiesSeconds, down, 2);
            Assert.Equal(Hrot.Map.Definitions.Behavior.BehaviorNames.PlatformHold, order);
            Assert.Equal(Hrot.Map.Common.Components.CrimeActKind.CarTheft, _w.GetComponentRO<Hrot.Map.Common.Components.CrimeAct>(op).Kind);

            ref var list = ref _w.GetComponentRW<PassengerBuffer>(car);
            list.Passengers[0] = Entity.Null; list.Passengers[2] = Entity.Null; list.Count = 0;
            Assert.True(Offer() < 0, "nobody at the wheel");
        }

        // ── ⭐⭐ CE-13420 — the player's use key boards by the door he stands at (docs/DESIGN_Entity_Control.md §8t) ──

        /// <summary>The police cruiser (178) standing at the origin, facing +x: its four doors (front left: the driver, seat 4 · front right: seat 0 · rear left: seat 3 · rear right: seats 1 and 2).</summary>
        private Entity Cruiser()
        {
            var db = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            _w.SetSingletonManaged<ITkbDatabase>(db);
            var car = Vehicle(Vector3.Zero);
            _w.AddComponent(car, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Car_PoliceCruiser });
            _w.AddComponent(car, new SimVelocity());
            new CarrierTkbTranslator().Inject(_w, car, db.GetByType(Hrot.Map.Common.TkbEntityTypes.Car_PoliceCruiser)!);
            return car;
        }

        /// <summary>⭐ <c>CE-13441</c> — the police cruiser carries its two officers in FRONT (the driver, seat 4; his partner, seat 0) and a prisoner in the BACK (seat 3).
        /// 🔴 Red-proof: the custody rule dropped ⇒ the prisoner takes the partner's seat.</summary>
        [Fact]
        public void CE13441_TheCruiser_SeatsTheOfficersInFront_AndAPrisonerInTheBack()
        {
            var car = Cruiser();
            var officer = Soldier(Vector3.Zero);
            var prisoner = Soldier(Vector3.Zero);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Custody>()) _w.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();
            _w.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Restrained = 1 });

            Assert.Equal(0, Fdp.Toolkit.Behavior.Embarkation.SeatFor(_w, officer, car, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger));
            Assert.Equal(4, Fdp.Toolkit.Behavior.Embarkation.SeatFor(_w, officer, car, Fdp.Toolkit.Behavior.Components.SeatRole.Driver));
            Assert.Equal(3, Fdp.Toolkit.Behavior.Embarkation.SeatFor(_w, prisoner, car, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger));
        }

        /// <summary>The door of that name in the type's openings (⭐ <c>CE-13452</c>: its id is the type's, never a literal here).</summary>
        private Fdp.Toolkit.Tkb.Domain.OpeningDto Door(Entity car, Fdp.Toolkit.Tkb.Domain.DoorName name)
        {
            Assert.True(Fdp.Toolkit.Combat.CombatTkb.TryGetTemplate(_w, car, out var type));
            foreach (var d in Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(type)) if (d.Name == name && d.HasPoint) return d;
            throw new Xunit.Sdk.XunitException($"no {name} door");
        }

        private Vector3 DoorPoint(Entity car, Fdp.Toolkit.Tkb.Domain.DoorName name) => BoardingDoors.PointOf(_w, car, Door(car, name));

        private Entity Player(Vector3 at)
        {
            var op = Operator(at);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Possession.PossessedBy>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
            _w.AddComponent(op, new Fdp.Toolkit.Behavior.Possession.PossessedBy { Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            return op;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13420</c> — a player at a door of the cruiser is offered THAT door ("Get in (rear left)", "Drive (front left)"), and the seat every node picks for him is the one it serves: his walk goes to
        /// the door he stands at (no walk round the car) and his crossing goes through it. An AI man at the same door is untouched (he walks to the first free seat's door, as before).
        /// 🔴 Red-proofs (compiling): the player's seat by role only (the door not asked in <c>SeatFor</c>) ⇒ seat 0, the far side · the door entry left out of the menu ⇒ "Board" / "Drive".
        /// </summary>
        [Fact]
        public void CE13420_ThePlayerAtADoor_IsOfferedThatDoor_AndGetsInThroughIt_NotRoundTheCar()
        {
            var car = Cruiser();
            var rearLeft = DoorPoint(car, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft);
            var op = Player(rearLeft + new Vector3(0f, 0.3f, 0f));
            var first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal(("Get in (rear left)", Fdp.Toolkit.Behavior.Possession.UseVerbKind.Board, true), (first.Label, first.Verb, first.Available));
            Assert.Equal(3, Embarkation.SeatFor(_w, op, car, SeatRole.Passenger));
            Assert.True(BoardingDoors.TryPointFor(_w, op, car, SeatRole.Passenger, out var walkTo));
            Assert.True(Vector3.Distance(walkTo, rearLeft) < 0.01f, "he walks to the door he stands at");
            Assert.True(BoardingDoors.TryEnter(_w, op, car, 3, out var crossing));
            Assert.Equal((byte)(Door(car, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft).Id + 1), crossing.OpeningIdPlus1);   // through the rear left door

            // the driver's door: Drive, into the driver's seat
            _w.GetComponentRW<SimTransform>(op).Position = DoorPoint(car, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft);
            first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal(("Drive (front left)", Fdp.Toolkit.Behavior.Possession.UseVerbKind.Drive, SeatRole.Driver, true), (first.Label, first.Verb, first.Role, first.Available));
            Assert.Equal(4, Embarkation.SeatFor(_w, op, car, SeatRole.Driver));

            // an AI man at the rear left door: the first free passenger seat, as before
            var ai = Man(rearLeft, 100f);
            Assert.Equal(0, Embarkation.SeatFor(_w, ai, car, SeatRole.Passenger));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13420</c> — at a door whose seats are all taken the entry is REFUSED with the reason (the seat is taken — go to another door), and nothing boards him into another seat from there;
        /// one of its two seats free ⇒ he gets that one. 🔴 Red-proof (compiling): the door's seats not asked (its first seat only) ⇒ refused while the middle seat is free.
        /// </summary>
        [Fact]
        public void CE13420_ADoorWhoseSeatsAreTaken_IsRefusedWithTheReason()
        {
            var car = Cruiser();
            var op = Player(DoorPoint(car, Fdp.Toolkit.Tkb.Domain.DoorName.RearRight));
            ref var list = ref _w.GetComponentRW<PassengerBuffer>(car);
            list.Passengers[1] = Man(Vector3.Zero, 100f); list.Count++;
            var first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal(("Get in (rear right)", true), (first.Label, first.Available));
            Assert.Equal(2, Embarkation.SeatFor(_w, op, car, SeatRole.Passenger));   // the middle seat, by the same door

            ref var list2 = ref _w.GetComponentRW<PassengerBuffer>(car);
            list2.Passengers[2] = Man(Vector3.Zero, 100f); list2.Count++;
            first = Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, car)[0];
            Assert.Equal(("Get in (rear right)", false, Fdp.Toolkit.Behavior.Possession.UseReason.SeatTaken), (first.Label, first.Available, first.Reason));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13410</c> — the robber's <c>StealCar</c>: an occupied car is left alone unless he is told to carjack; then he lets a moving car come to him, pulls the driver out once it stands, and gets in only when everybody is
        /// out of it. 🔴 Red-proofs (compiling): the flag not asked ⇒ every car thief is a carjacker · the wait for the others left out ⇒ he sits down beside the driver · the chase not limited ⇒ he runs after a car in the street.
        /// </summary>
        [Fact]
        public void CE13410_TheRobber_LetsItCome_PullsHimOut_AndGetsInAfterHim()
        {
            var car = OccupiedCar(out var driver, out _);
            var thief = Man(new Vector3(20f, 1.8f, 0f), 100f);
            var s = default(StealCarBehavior.StealCarState);
            var p = new StealCarBehavior.StealCarParams { Car = car, Away = new Vector3(200f, 0f, 0f) };
            Assert.Equal(NodeStatus.Failure, StealCarBehavior.Tick(ref p, ref s, thief, _w));

            p.Carjack = 1;
            s = default;
            _w.GetComponentRW<SimVelocity>(car).Linear = new Vector3(8f, 0f, 0f);
            Assert.Equal(NodeStatus.Running, StealCarBehavior.Tick(ref p, ref s, thief, _w));
            Assert.NotEqual(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(thief).ActiveAction);   // he lets it come
            _w.GetComponentRW<SimVelocity>(car).Linear = Vector3.Zero;
            Assert.Equal(NodeStatus.Running, StealCarBehavior.Tick(ref p, ref s, thief, _w));
            Assert.Equal(NavigationConstants.ActionIdMoveTo, _w.GetComponentRO<LocomotionChannel>(thief).ActiveAction);

            _w.GetComponentRW<SimTransform>(thief).Position = new Vector3(0.5f, 1.8f, 0f);
            Raised();
            Assert.Equal(NodeStatus.Running, StealCarBehavior.Tick(ref p, ref s, thief, _w));
            Assert.Contains(driver, Raised().Out);
            Assert.Equal((byte)StealCarBehavior.Phase.PullOut, s.Phase);
            StealCarBehavior.Tick(ref p, ref s, thief, _w);
            Assert.Equal((byte)StealCarBehavior.Phase.PullOut, s.Phase);   // they are in it still
            ref var list = ref _w.GetComponentRW<PassengerBuffer>(car);
            list.Passengers[0] = Entity.Null; list.Count--;
            StealCarBehavior.Tick(ref p, ref s, thief, _w);
            Assert.Equal((byte)StealCarBehavior.Phase.PullOut, s.Phase);   // the man in the back
            list = ref _w.GetComponentRW<PassengerBuffer>(car);
            list.Passengers[2] = Entity.Null; list.Count--;
            StealCarBehavior.Tick(ref p, ref s, thief, _w);
            Assert.Equal((byte)StealCarBehavior.Phase.GetIn, s.Phase);
            // ⭐⭐ CE-13492 — he takes the wheel he emptied, on his feet. 🔴 Before: the front passenger seat, by the other door
            StealCarBehavior.Tick(ref p, ref s, thief, _w);
            Assert.Equal((SeatRole.Driver, MoveGait.Upright), (s.Board.Role, s.Board.Gait));
            Assert.Equal(Carjacking.DriverSeat(_w, car), Embarkation.SeatFor(_w, thief, car, s.Board.Role));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13395</c> (R-4471; 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c) — a player lets go of the bag he holds: "Drop the bag" on the hold list, never by a tap; it leaves his hand as one lying
        /// thing asked for at his feet, and the press is Done. 🔴 Red-proof (compiling): the Drop branch out of <c>OperateUse</c> ⇒ the press starts action 0 and he keeps it.
        /// </summary>
        [Fact]
        public void CE13395_DroppingTheBag_ThroughTheUseKey()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var lying = new Fdp.Interfaces.TkbTemplate("Handbag", Fdp.Toolkit.Civilians.Bags.LyingType);
            lying.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HandItemDto { LiesSeconds = 3600f, Laid = true });
            db.Register(lying);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var op = Operator(Vector3.Zero);
            _w.AddComponent(op, new Fdp.Toolkit.Combat.Components.WeaponPosture());
            Assert.Empty(Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, Entity.Null));
            Fdp.Toolkit.Combat.HeldItems.Set(_w, op, Fdp.Toolkit.Combat.Components.HeldItemKind.Bag);
            var offered = Assert.Single(Fdp.Toolkit.Behavior.Possession.OperatorUseActions.For(_w, op, Entity.Null));
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseVerbKind.Drop, "Drop the bag", true, true), (offered.Verb, offered.Label, offered.Available, offered.HoldOnly));

            var ws = default(OperatorControlBehavior.ManualControlState);
            Press(op, Entity.Null);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal(Fdp.Toolkit.Combat.Components.HeldItemKind.None, Fdp.Toolkit.Combat.HeldItems.Of(_w, op));
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
        }

        /// <summary>⭐ <c>CE-1154</c> (U-7) — one E on a closed door within reach opens it, a second closes it; the brain's verdict is
        /// Running when the action starts and Done when it ends, each for the press it answers, and the channel is handed back between.
        /// ✅ Red-proof: OperateUse not called from ManualControl ⇒ no action on the channel ⇒ red.</summary>
        [Fact]
        public void CE1154_OneUseOpensAClosedDoor_ASecondClosesIt_AndTheVerdictFollowsEachPress()
        {
            var op = Operator(Vector3.Zero);
            var door = DoorAt(new Vector3(1f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            var ws = default(OperatorControlBehavior.ManualControlState);
            Tick(op, ref ws);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);              // no press yet

            Press(op, door);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdOpenDoor, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Assert.Equal((ws.UseSeq, BehaviorConstants.ActionIdOpenDoor, Fdp.Toolkit.Behavior.Possession.UseOutcome.Running),
                (StatusOf(op).UseSeq, StatusOf(op).ActionId, StatusOf(op).Outcome));
            DispatchDoor(op, Fdp.Toolkit.Terrain.DoorVerb.Open);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Terrain.TerrainDoorState.Open, _w.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(door).State);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);              // handed back

            Tick(op, ref ws);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);              // a frame with no new press does nothing

            Press(op, door);                                                                     // the toggle: open ⇒ close
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdCloseDoor, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            DispatchDoor(op, Fdp.Toolkit.Terrain.DoorVerb.Close);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Terrain.TerrainDoorState.Closed, _w.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(door).State);
            Assert.Equal((ws.UseSeq, Fdp.Toolkit.Behavior.Possession.UseOutcome.Done), (StatusOf(op).UseSeq, StatusOf(op).Outcome));
        }

        /// <summary>⭐ <c>CE-1154</c> (U-3) — out of reach the brain REFUSES with the rule's reason and starts nothing: no walk-to, the
        /// door unchanged; a locked door says Locked; a verb past the target's list says NothingToDo. ✅ Red-proof: starting the action
        /// without checking <c>Available</c> ⇒ the channel holds Open door ⇒ red.</summary>
        [Fact]
        public void CE1154_OutOfReach_IsRefusedWithItsReason_AndNothingStarts()
        {
            var op = Operator(Vector3.Zero);
            var far = DoorAt(new Vector3(Fdp.Toolkit.Terrain.DoorRules.ReachMetres + 2f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            var ws = default(OperatorControlBehavior.ManualControlState);
            Press(op, far);
            Tick(op, ref ws);
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseOutcome.Refused, Fdp.Toolkit.Behavior.Possession.UseReason.OutOfReach),
                (StatusOf(op).Outcome, StatusOf(op).Reason));
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Assert.Equal(0, _w.GetComponentRO<LocomotionChannel>(op).ActiveAction);              // no walk-to
            Assert.Equal(Fdp.Toolkit.Terrain.TerrainDoorState.Closed, _w.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(far).State);

            var locked = DoorAt(new Vector3(1f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Locked);
            Press(op, locked);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseReason.Locked, StatusOf(op).Reason);

            Press(op, locked, verb: 7);                                                         // past the list (Open, Unlock, Breach)
            Tick(op, ref ws);
            Assert.Equal((Fdp.Toolkit.Behavior.Possession.UseOutcome.Refused, Fdp.Toolkit.Behavior.Possession.UseReason.NothingToDo),
                (StatusOf(op).Outcome, StatusOf(op).Reason));
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
        }

        /// <summary>⭐ <c>CE-1154</c> (U-6) — E on a man who is down drags him (the rule's primary), E again — whatever the crosshair rests
        /// on — puts him down. ✅ Red-proof: the params not written ⇒ the pick-up names no casualty ⇒ the executor fails ⇒ red.</summary>
        [Fact]
        public void CE1154_UseOnAManDown_DragsHim_AndUseAgain_PutsHimDown()
        {
            var op = Operator(Vector3.Zero);
            var down = Man(new Vector3(1f, 0f, 0f), 20f);
            var ws = default(OperatorControlBehavior.ManualControlState);

            Press(op, down);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdPickUp, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Dispatch(op, new PickUpExecutor());
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal(op, _w.GetComponentRO<IsEmbarkedTag>(down).VehicleEntity);
            Assert.Equal(CarryMode.Dragged, _w.GetComponentRO<IsEmbarkedTag>(down).Mode);

            Press(op, Entity.Null);                                                              // the crosshair on nothing
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdPutDown, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Dispatch(op, new PutDownExecutor());
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(down));
        }

        /// <summary>⭐ <c>CE-1154</c> — a new station's frames start again from 1 and its use counter from 0 (the trigger's rule): its
        /// first press is acted on even though the counter equals one this brain already acted on. ✅ Red-proof: no reset on a stale
        /// <c>Seq</c> ⇒ the press reads as old ⇒ nothing starts ⇒ red.</summary>
        [Fact]
        public void CE1154_ANewStationsFirstPress_IsActedOn_AfterTheCounterReset()
        {
            var op = Operator(Vector3.Zero);
            var door = DoorAt(new Vector3(1f, 0f, 0f), Fdp.Toolkit.Terrain.TerrainDoorState.Closed);
            var ws = default(OperatorControlBehavior.ManualControlState);
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq = 40; input.UseSeq = 1; input.UseTarget = NetIdOf(door);
            Tick(op, ref ws);                                                                    // the old station's press 1
            DispatchDoor(op, Fdp.Toolkit.Terrain.DoorVerb.Open);
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Terrain.TerrainDoorState.Open, _w.GetComponentRO<Fdp.Toolkit.Terrain.DoorState>(door).State);

            ref var fresh = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            fresh.Seq = 1; fresh.UseSeq = 0;                                                     // a new station: frame 1, no press yet
            Tick(op, ref ws);
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Press(op, door);                                                                     // its press 1 (Seq 2)
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdCloseDoor, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
        }

        // ── CE-1155 (docs/DESIGN_Entity_Control.md §8h U-5; Weapon Systems §6 WS-6) — E on a standalone weapon: man it, fire it ──────

        private const long KornetType = 115501;

        /// <summary>A standalone ATGM on a tripod: its own Gunner seat, it needs an operator, its type's one mount is an ATGM.</summary>
        private Entity Kornet(Vector3 at)
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("Kornet", KornetType);
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = WeaponCategory.Atgm, TurretIndex = -1 } } });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var k = Vehicle(at);
            var seats = new CarrierSeats { SeatCount = 1 };
            seats.Roles[0] = SeatRole.Gunner;
            _w.AddComponent(k, seats);
            _w.AddComponent(k, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); _w.AddComponent(k, new Fdp.Toolkit.Combat.Mountable());
            _w.AddComponent(k, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(KornetType) });
            _w.AddComponent(k, new WeaponState { Ammo = 2 });
            return k;
        }

        /// <summary>⭐ <c>CE-1155</c> — E on a standalone weapon takes its GUNNER seat (the rule's "Man", through the embark executor and the
        /// owner), and he then controls it; possession stays on him. 📐 Measured gap, then fixed: his weapon keys name the controlled
        /// mount (32+k) — the executor already fires the weapon through it (WS-3), but <c>OperateWeapon</c> read that index on the MAN, so
        /// the weapon's type was lost: an ATGM fired by sight with a held trigger repeating. Now the weapon's own mount decides — it LOCKS one
        /// round per press. ✅ Red-proof: <c>OperatedMount</c> returning the man ⇒ the shot is a SIGHT shot (Pending 2) ⇒ red.</summary>
        [Fact]
        public unsafe void CE1155_UseOnAStandaloneWeapon_MansItsGunnerSeat_AndItsControlledMountFiresAsThatWeapon()
        {
            var op = Operator(Vector3.Zero);
            _w.AddComponent(op, new WeaponChannel());
            var kornet = Kornet(new Vector3(1f, 0f, 0f));
            var ws = default(OperatorControlBehavior.ManualControlState);

            Press(op, kornet);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Dispatch(op, new EmbarkExecutor());
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal(0, _w.GetComponentRO<IsEmbarkedTag>(op).Seat);                          // the Gunner seat
            Assert.Equal(op, WeaponSystems.ControllerOf(_w, kornet));                             // he controls it
            Assert.Equal(kornet, WeaponSystems.ControlledAt(_w, op, WeaponSystems.ControlledMountBase));

            // his weapon keys select the controlled mount; one trigger press, held
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++; input.Mount = (byte)WeaponSystems.ControlledMountBase; input.ShotSeq = 1; input.Trigger = 1;
            input.AimPoint = new Vector3(300f, 0f, 0f);
            Tick(op, ref ws);
            Assert.Equal((byte)1, ws.Pending);                                                    // an ATGM LOCKS (not a sight shot)
            var p = System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Combat.Executors.AimAndFireParams>(ref _w.GetComponentRW<WeaponChannel>(op).Params[0]);
            Assert.Equal(WeaponSystems.ControlledMountBase, (int)p.Mount);

            ref var cancel = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            cancel.Seq++; cancel.CancelSeq = 1;                                                   // RMB drops the lock; the trigger stays held
            Tick(op, ref ws);
            p = System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Combat.Executors.AimAndFireParams>(ref _w.GetComponentRW<WeaponChannel>(op).Params[0]);
            Assert.Equal((byte)0, p.Trigger);                                                     // an ATGM fires one round per press

            Press(op, Entity.Null);                                                               // E again, aboard: get out
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdDisembark, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
        }

        // ── CE-4143 (docs/DESIGN_Entity_Control.md §8r) — a player's rapid-fire turret gun fires where he looks ─────────────────────

        private const long TurretMgType = 414301;

        /// <summary>An operator whose one mount is a MACHINE GUN on a turret he has (a coax / RWS), with a weapon channel.</summary>
        private Entity TurretMgOperator(WeaponCategory category = WeaponCategory.MachineGun)
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("TurretMg", TurretMgType);
            t.AddDescriptor(new TurretSuiteDto { Turrets = { new TurretDto { PivotZ = 2f } } });
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = category, TurretIndex = 0 } } });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var op = Operator(Vector3.Zero);
            _w.AddComponent(op, new WeaponChannel());
            _w.AddComponent(op, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TurretMgType) });
            TurretParts.Ensure(_w, op, 0);
            return op;
        }

        private unsafe Fdp.Toolkit.Combat.Executors.AimAndFireParams ParamsOf(Entity op)
            => System.Runtime.CompilerServices.Unsafe.As<byte, Fdp.Toolkit.Combat.Executors.AimAndFireParams>(ref _w.GetComponentRW<WeaponChannel>(op).Params[0]);

        /// <summary>
        /// ⭐⭐ <c>CE-4143</c> (§8r R-3, R-4) — SIGHT on a turret machine gun aims along the LOOK RAY at the zero range — never at the frame's
        /// crosshair HIT point (the terrain behind a vehicle he is leading) — and asks the muscle to fire along the barrel
        /// (<c>Operator = OperatorAlongBarrel</c>); an <c>L</c> preference of 2 (LOCK) is today's latch, unchanged: the crosshair point, no
        /// along-barrel flag. 🔴 Red-proof: in <c>OperateWeapon</c> use <c>input.AimPoint</c> for a SIGHT turret shot ⇒ the Point assertion fails.
        /// </summary>
        [Fact]
        public void CE4143_SightOnATurretMachineGun_AimsAlongTheLookRay_AtTheZeroRange_AndLockIsUnchanged()
        {
            var op = TurretMgOperator();
            var ws = default(OperatorControlBehavior.ManualControlState);
            var hit = new Vector3(0f, 900f, 0f);   // the far background terrain the crosshair ray ends on
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++; input.Mount = 0; input.ShotSeq = 1; input.Trigger = 1; input.AimPoint = hit;
            input.LookFrom = new Vector3(0f, 0f, 1.7f); input.LookDir = new Vector3(0f, 0.6f, 0.8f);
            Tick(op, ref ws);

            Assert.Equal((byte)2, ws.Pending);                                       // SIGHT: nothing held
            var p = ParamsOf(op);
            Assert.Equal(Fdp.Toolkit.Combat.Executors.AimAndFireParams.OperatorAlongBarrel, p.Operator);
            Assert.Equal((byte)1, p.AlongBarrel);
            var expected = new Vector3(0f, 0.6f * OperatorFireModes.SightZeroMetres, 1.7f + 0.8f * OperatorFireModes.SightZeroMetres);
            Assert.Equal(expected.Y, p.Point.Y, 2);
            Assert.Equal(expected.Z, p.Point.Z, 2);
            Assert.NotEqual(hit, p.Point);                                           // never at what the ray hits
            Assert.True(p.Target.IsNull);

            // the held trigger, once the shot has left: still along the barrel
            ref var held = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            held.Seq++; held.LookDir = new Vector3(0f, 1f, 0f);
            Tick(op, ref ws);
            p = ParamsOf(op);
            Assert.Equal(Fdp.Toolkit.Combat.Executors.AimAndFireParams.OperatorAlongBarrel, p.Operator);
            Assert.Equal(OperatorFireModes.SightZeroMetres, p.Point.Y, 2);

            // L pressed (FirePref 2 = LOCK): the old latch — the crosshair's point, the AI-style gate (no AlongBarrel)
            var lockWs = default(OperatorControlBehavior.ManualControlState);
            ref var lk = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            lk.Seq++; lk.FirePref = 2; lk.ShotSeq = 2;
            Tick(op, ref lockWs);
            Assert.Equal((byte)1, lockWs.Pending);
            p = ParamsOf(op);
            Assert.Equal((byte)1, p.Operator);
            Assert.Equal((byte)0, p.AlongBarrel);
            Assert.Equal(hit, p.Point);
        }

        /// <summary>
        /// ⭐ <c>CE-1299</c> (§8r.2) — the crosshair on a MAN 30 m away: the gun converges THERE (on the look ray, at the hit's distance), so a
        /// muzzle below the eye puts the round on him, not at his feet. The old fixed 300 m point, seen from a muzzle 2 m below the eye, passes
        /// ~1.8 m under the crosshair at 30 m. 🔴 Red-proof: <c>SightPoint</c> ignoring the hit (always the zero range) ⇒ the Point assertion fails.
        /// </summary>
        [Fact]
        public void CE1299_SightOnATurretGun_ConvergesWhereTheCrosshairIs_SoTheRoundIsNotAtHisFeet()
        {
            var op = TurretMgOperator();
            var ws = default(OperatorControlBehavior.ManualControlState);
            var eye = new Vector3(0f, 0f, 3.5f);
            var dir = Vector3.Normalize(new Vector3(0f, 30f, -2.5f));          // looking at a man's chest 30 m out, from a pickup's bed
            var chest = eye + dir * 30.1f;
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++; input.Mount = 0; input.ShotSeq = 1; input.Trigger = 1; input.AimPoint = chest;
            input.LookFrom = eye; input.LookDir = dir;
            Tick(op, ref ws);

            var p = ParamsOf(op);
            Assert.Equal(Fdp.Toolkit.Combat.Executors.AimAndFireParams.OperatorAlongBarrel, p.Operator);
            Assert.True(Vector3.Distance(chest, p.Point) < 0.01f, $"converges at {p.Point}, the crosshair is on {chest}");

            // the round from a muzzle 2 m below the eye, along the barrel to that point, crosses the man's range AT the crosshair
            var muzzle = eye - new Vector3(0f, 0f, 2f);
            var along = Vector3.Normalize(p.Point - muzzle);
            var atHisRange = muzzle + along * ((chest.Y - muzzle.Y) / along.Y);
            Assert.True(System.MathF.Abs(atHisRange.Z - chest.Z) < 0.05f, $"the round is {chest.Z - atHisRange.Z:F2} m under the crosshair");

            // the far terrain behind (leading a car, CE-4143) keeps the 300 m zero
            ref var far = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            far.Seq++; far.AimPoint = eye + dir * 900f;
            Tick(op, ref ws);
            Assert.True(Vector3.Distance(eye + dir * OperatorFireModes.SightZeroMetres, ParamsOf(op).Point) < 0.01f);
        }

        /// <summary>⭐ <c>CE-4344</c> (backend's measurement, NOTE_Backend_To_Behaviors_Possessed_Shot_Through_Reload) — a press while the weapon
        /// RELOADS is dropped: no shot is latched, and none fires when the reload ends; the next press after it fires. 🔴 Red-proof: remove the
        /// <c>CanFireNow</c> gate in <c>OperateWeapon</c> ⇒ the first <c>Pending</c> is 2 (latched through the reload).</summary>
        [Fact]
        public void CE4344_APressDuringAReload_IsDropped_AndTheNextPressFires()
        {
            var op = TurretMgOperator();
            var ws = default(OperatorControlBehavior.ManualControlState);
            var mount = WeaponMountQuery.MountEntity(_w, op, 0);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) _w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            var state = new Fdp.Toolkit.Combat.Components.WeaponState { Ammo = 60, MagazineSize = 30, MagazineRounds = 0, ReloadSeconds = 3f, ReloadSecondsRemaining = 2f };
            if (_w.HasComponent<Fdp.Toolkit.Combat.Components.WeaponState>(mount)) _w.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(mount) = state;
            else _w.AddComponent(mount, state);

            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++; input.ShotSeq = 1; input.Trigger = 1; input.AimPoint = new Vector3(5f, 500f, 0f);
            Tick(op, ref ws);
            Assert.Equal(0, (int)ws.Pending);

            ref var w = ref _w.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponState>(mount);
            w.ReloadSecondsRemaining = 0f; w.MagazineRounds = 30;                  // the reload ends
            ref var still = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            still.Seq++; still.Trigger = 0;
            Tick(op, ref ws);
            Assert.Equal(0, (int)ws.Pending);                                       // nothing remembered

            ref var again = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            again.Seq++; again.ShotSeq = 2; again.Trigger = 1;
            Tick(op, ref ws);
            Assert.NotEqual(0, (int)ws.Pending);                                    // a press when ready fires
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1298</c> (docs/DESIGN_Entity_Control.md §8s) — an operator with EMPTY HANDS selected: the fire mode is SIGHT (no lock box),
        /// and a press on a man in reach strikes him once — the fist every brain strikes (<c>Melee.Strike</c>: a <c>StrikeNotification</c> and a
        /// Blunt hit); a second press inside the cooldown, and a press on a man out of reach, strike nothing. 🔒 User: <i>"in FPS mode when I
        /// select the hand as the weapon … press fire, it will do some melee attack. Now, only a range box is shown … nothing happens."</i>
        /// ✅ Red-proof: <c>OperateWeapon</c> without the <c>EmptyHanded</c> branch ⇒ the press locks (Pending 1) and no blow is struck.
        /// </summary>
        [Fact]
        public void CE1298_EmptyHands_APressStrikesTheManInReach_OncePerCooldown_AndNeverLocks()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var type = new Fdp.Interfaces.TkbTemplate("Man", 414302L);
            type.AddDescriptor(new WeaponSuiteDto { Mounts = { PersonHands.Mount() } });
            db.Register(type);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            if (!_w.Bus.IsRegistered<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) _w.Bus.Register<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            if (!_w.Bus.IsRegistered<StrikeNotification>()) _w.Bus.Register<StrikeNotification>();
            var op = Operator(Vector3.Zero);
            _w.AddComponent(op, new WeaponChannel());
            _w.AddComponent(op, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)414302L });
            var near = Man(new Vector3(1f, 0f, 0f), 100f);
            var far = Man(new Vector3(4f, 0f, 0f), 100f);
            var ws = default(OperatorControlBehavior.ManualControlState);
            Assert.Equal(OperatorFireMode.Sight, OperatorFireModes.Of(_w, op, CombatTkb.MountOf(_w, op, 0)));   // no lock box on the HUD

            int Struck(Entity victim, byte seq)
            {
                ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
                input.Seq++; input.Mount = 0; input.ShotSeq = seq; input.Trigger = 1; input.ShotTarget = NetIdOf(victim);
                Tick(op, ref ws);
                Assert.Equal(0, (int)ws.Pending);                                                      // nothing locked, nothing waits
                _w.Bus.SwapBuffers();
                int n = 0;
                foreach (var s in _w.Bus.Read<StrikeNotification>()) if (s.Striker == op && s.Target == victim) n++;
                return n;
            }
            Assert.Equal(1, Struck(near, 1));                                                          // the blow
            Assert.Equal(0, Struck(near, 2));                                                          // inside the cooldown
            Assert.Equal(0, Struck(far, 3));                                                           // out of reach
        }

        /// <summary>⭐ <c>CE-4143</c> — a frame with no look ray (an older station: <c>LookDir</c> zero) keeps today's SIGHT: the crosshair's
        /// point and the on-target gate, never a point at the zero range of nothing.</summary>
        [Fact]
        public void CE4143_AFrameWithNoLookRay_KeepsTheCrosshairPoint()
        {
            var op = TurretMgOperator();
            var ws = default(OperatorControlBehavior.ManualControlState);
            ref var input = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            input.Seq++; input.ShotSeq = 1; input.Trigger = 1; input.AimPoint = new Vector3(5f, 500f, 0f);
            Tick(op, ref ws);
            var p = ParamsOf(op);
            Assert.Equal((byte)1, p.Operator);
            Assert.Equal(new Vector3(5f, 500f, 0f), p.Point);
        }

        // ── CE-1157 (docs/DESIGN_Entity_Control.md §8h U-4, O-2, O-3, the driving sequence) — drive, ride, get out ────────────────────

        /// <summary>⭐ <c>CE-1157</c> — E on a vehicle boards him in its DRIVER seat; while the station holds him as a rider
        /// (<c>PossessionMode.Riding</c>: the possession takes his frames away — <c>PossessionReplicationTests.CE1156_…</c>) the operator
        /// brain holds him still, starts nothing and he stays aboard; back in Fps, E is Get out and he disembarks. The station's hand-over
        /// is the ui lane's (<c>CE-1158</c>). The station here CONTINUES its frames after the ride; the next rail restarts them.</summary>
        [Fact]
        public void CE1157_UseOnAVehicle_DrivesIt_ARiderHoldsStillAboard_AndUseAgain_GetsOut()
        {
            var op = Operator(Vector3.Zero);
            var bmp = Vehicle(new Vector3(2f, 0f, 0f));
            var seats = new CarrierSeats { SeatCount = 2 };
            seats.Roles[0] = SeatRole.Driver;
            seats.Roles[1] = SeatRole.Passenger;
            _w.AddComponent(bmp, seats);
            var ws = default(OperatorControlBehavior.ManualControlState);

            Press(op, bmp);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdEmbark, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Dispatch(op, new EmbarkExecutor());
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.Equal((bmp, 0), (_w.GetComponentRO<IsEmbarkedTag>(op).VehicleEntity, (int)_w.GetComponentRO<IsEmbarkedTag>(op).Seat));   // the Driver seat

            // Riding: the station now drives the vehicle; the soldier's frames stop (the possession removes OperatorInput)
            var lastInput = _w.GetComponentRO<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            _w.RemoveComponent<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);
            for (int i = 0; i < 30; i++) Tick(op, ref ws);
            Assert.Equal(0f, _w.GetComponentRO<ManualDrive>(op).Forward);                         // held still
            Assert.Equal(0, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);              // started nothing
            Assert.Equal(bmp, _w.GetComponentRO<IsEmbarkedTag>(op).VehicleEntity);                // still aboard

            // back in Fps (a take-over on the same station): frames again, and E is Get out
            _w.AddComponent(op, lastInput);
            Press(op, Entity.Null);
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdDisembark, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
            Dispatch(op, new DisembarkExecutor());
            Tick(op, ref ws);
            Assert.Equal(Fdp.Toolkit.Behavior.Possession.UseOutcome.Done, StatusOf(op).Outcome);
            Assert.False(_w.HasComponent<IsEmbarkedTag>(op));                                    // out
        }

        /// <summary>⭐ <c>CE-1157</c> — a station that RESTARTS its frames after the ride (Seq 1, counters from 0, its Get out press = UseSeq 1,
        /// the same value as the Drive press) is still acted on. 🔴 Measured red before the fix: the rider's frameless ticks zeroed the last
        /// frame number, so the restart was not seen and the press read as the Drive press already acted on. ✅ Red-proof: zeroing
        /// <c>ws.Seq</c> without a frame again ⇒ nothing starts ⇒ red.</summary>
        [Fact]
        public void CE1157_AStationThatRestartsItsFramesAfterTheRide_IsStillHeard()
        {
            var op = Operator(Vector3.Zero);
            var bmp = Vehicle(new Vector3(2f, 0f, 0f));
            var seats = new CarrierSeats { SeatCount = 1 };
            seats.Roles[0] = SeatRole.Driver;
            _w.AddComponent(bmp, seats);
            var ws = default(OperatorControlBehavior.ManualControlState);
            for (int i = 0; i < 5; i++) { _w.GetComponentRW<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op).Seq++; Tick(op, ref ws); }
            Press(op, bmp);                                                                       // UseSeq 1: Drive
            Tick(op, ref ws);
            Dispatch(op, new EmbarkExecutor());
            Tick(op, ref ws);
            Assert.True(_w.HasComponent<IsEmbarkedTag>(op));

            _w.RemoveComponent<Fdp.Toolkit.Behavior.Possession.OperatorInput>(op);              // riding
            for (int i = 0; i < 10; i++) Tick(op, ref ws);

            _w.AddComponent(op, new Fdp.Toolkit.Behavior.Possession.OperatorInput { Seq = 1, UseSeq = 1 });   // a restarted station's first press
            Tick(op, ref ws);
            Assert.Equal(BehaviorConstants.ActionIdDisembark, _w.GetComponentRO<InteractionChannel>(op).ActiveAction);
        }
    }
}
