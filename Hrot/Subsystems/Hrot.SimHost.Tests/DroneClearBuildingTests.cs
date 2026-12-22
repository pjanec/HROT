using System;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Perception.Survey;
using Fdp.Toolkit.Terrain;
using Hrot.AI.Behaviors.Brains;
using Hrot.CGF.Configuration;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13078</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.4, DW-15, DW-18) — <see cref="DroneClearBuildingBehavior"/>
    /// and the flyer's room walk (<see cref="RoomOrder.Next"/> with <c>flyer</c>), against a two-storey house whose front door is SHUT, whose
    /// ground room has a paneless window and whose stair is open. The motion node's answer (the indoor flight, CE-13076) is stood in by the
    /// locomotion channel's status, as <see cref="DroneOperatorBehaviorTests"/> does.
    /// </summary>
    public sealed class DroneClearBuildingTests : IDisposable
    {
        private const long Fpv = 9478;
        private readonly EntityRepository _w = new();
        private readonly Entity _drone;
        private double _time;
        private long _frame;

        public DroneClearBuildingTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
            BrainPhase.Prepare(_w);
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("test fpv", Fpv);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { InitialAmmunition = 1, Range = 0.8f, DamagePerHit = 450 } } });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _drone = _w.CreateEntity();
            _w.AddComponent(_drone, new SimTransform { Position = new Vector3(5f, -15f, 10f), Rotation = Quaternion.Identity });
            _w.AddComponent(_drone, new Health { Current = 10f, Max = 10f });
            _w.AddComponent(_drone, new LocomotionChannel());
            _w.AddComponent(_drone, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)Fpv });
            _w.AddComponent(_drone, new EntityInfo { ForceId = ForceId.Friend });
        }

        public void Dispose() => _w.Dispose();

        /// <summary>The house (building 7): room 0 the ground floor (0..6 × 0..6, floor 0), room 1 above it (floor 3); the front door SHUT, a
        /// paneless window on room 0, the stair 0 ↔ 1.</summary>
        private static WorldSurveyPayload House()
        {
            var a = new WorldSurveyPayload { Kind = WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new SurveyBuilding { Building = 7, CentreX = 3f, CentreY = 3f });
            float[] box = { 0f, 0f, 6f, 0f, 6f, 6f, 0f, 6f };
            a.Rooms.Add(new SurveyRoom { Building = 7, Index = 0, Level = 0, FloorZ = 0f, CentreX = 3f, CentreY = 3f, Indoors = true, Corners = box });
            a.Rooms.Add(new SurveyRoom { Building = 7, Index = 1, Level = 1, FloorZ = 3f, CentreX = 3f, CentreY = 3f, Indoors = true, Corners = box });
            a.Portals.Add(new SurveyPortal { Building = 7, Kind = (byte)BuildingPortalKind.Door, RoomA = 0, RoomB = -1, X = 3f, Y = 0f, IsDoor = true, DoorState = 0, Flyable = false });
            a.Portals.Add(new SurveyPortal { Building = 7, Kind = (byte)BuildingPortalKind.Window, RoomA = 0, RoomB = -1, X = 6f, Y = 3f, Flyable = true });
            a.Portals.Add(new SurveyPortal { Building = 7, Kind = (byte)BuildingPortalKind.Stair, RoomA = 0, RoomB = 1, X = 1f, Y = 5f, Flyable = true });
            return a;
        }

        private NodeStatus Step(ref DroneClearParams p, double dt = 0.25)
        {
            _w.SetSingleton(new GlobalTime { TotalTime = _time, DeltaTime = (float)dt, TimeScale = 1f, FrameNumber = ++_frame });
            var s = DroneClearBuildingBehavior.Clear(ref p, _drone, _w);
            AnswerSurvey(House());
            _time += dt;
            return s;
        }

        private void AnswerSurvey(WorldSurveyPayload payload)
        {
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(_w, _drone, DroneClearBuildingBehavior.Site);
            if (child.IsNull || !_w.IsAlive(child)) return;
            if (_w.HasComponent<WorldSurveyStatus>(child) && _w.GetComponentRO<WorldSurveyStatus>(child).Version != 0) return;
            _w.SetComponent(child, new WorldSurveyStatus { LastUpdateTick = 1, LastUpdateTimeSeconds = (float)_time, Version = 1 });
            _w.SetManagedComponent(child, new WorldSurveyAnswer { Payload = payload });
        }

        private unsafe MoveToParams Move() { var ch = _w.GetComponentRO<LocomotionChannel>(_drone); return *(MoveToParams*)ch.Params; }

        /// <summary>The motion node's answer to the move in hand: arrived (Success) or no way (Failure).</summary>
        private void Flown(NodeStatus s) => _w.GetComponentRW<LocomotionChannel>(_drone).Status = s;

        /// <summary>
        /// ⭐ DW-15 — ONE room walk: a squad enters the ground room by the (shut) front DOOR — it opens doors; a FLYER cannot pass a shut door and goes
        /// in by the paneless WINDOW; neither takes the upper room first (only by the stair from a cleared room).
        /// ✅ Red-proof (mutant): the flyer branch keeping the squad's kinds ⇒ the drone is sent at the shut door ⇒ red.
        /// </summary>
        [Fact]
        public void CE13078_TheRoomWalk_AFlyerTakesThePanelessWindow_NotTheShutDoor()
        {
            var house = House();
            Span<byte> none = stackalloc byte[DroneClearParams.MaxRooms];
            Assert.True(RoomOrder.Next(house, 7, none, new Vector3(3f, -10f, 0f), out var room, out var way));
            Assert.Equal((0, (byte)BuildingPortalKind.Door), (room.Index, way.Kind));
            Assert.True(RoomOrder.Next(house, 7, none, new Vector3(3f, -10f, 0f), out room, out way, flyer: true));
            Assert.Equal((0, (byte)BuildingPortalKind.Window), (room.Index, way.Kind));
            none[0] = RoomOrder.Cleared;
            Assert.True(RoomOrder.Next(house, 7, none, new Vector3(3f, 3f, 1.5f), out room, out way, flyer: true));
            Assert.Equal((1, (byte)BuildingPortalKind.Stair), (room.Index, way.Kind));
        }

        /// <summary>
        /// ⭐ CE-13079 — the room walk's PREFERENCE: of two ground rooms each with its own door, the squad's walk takes the one nearest it — unless the
        /// caller prefers the other (its drone saw an enemy in it). ✅ Red-proof (mutant): the preference ignored ⇒ the nearer room ⇒ red.
        /// </summary>
        [Fact]
        public void CE13079_TheRoomWalk_TakesAPreferredRoomFirst()
        {
            var a = new WorldSurveyPayload { Kind = WorldSurveyKind.BuildingSurvey };
            a.Buildings.Add(new SurveyBuilding { Building = 2, CentreX = 6f, CentreY = 3f });
            a.Rooms.Add(new SurveyRoom { Building = 2, Index = 0, Level = 0, CentreX = 3f, CentreY = 3f, Indoors = true, Corners = new[] { 0f, 0f, 6f, 0f, 6f, 6f, 0f, 6f } });
            a.Rooms.Add(new SurveyRoom { Building = 2, Index = 1, Level = 0, CentreX = 9f, CentreY = 3f, Indoors = true, Corners = new[] { 6f, 0f, 12f, 0f, 12f, 6f, 6f, 6f } });
            a.Portals.Add(new SurveyPortal { Building = 2, Kind = (byte)BuildingPortalKind.Door, RoomA = 0, RoomB = -1, X = 3f, Y = 0f, IsDoor = true });
            a.Portals.Add(new SurveyPortal { Building = 2, Kind = (byte)BuildingPortalKind.Door, RoomA = 1, RoomB = -1, X = 9f, Y = 0f, IsDoor = true });
            Span<byte> states = stackalloc byte[DroneClearParams.MaxRooms];
            Assert.True(RoomOrder.Next(a, 2, states, new Vector3(2f, -5f, 0f), out var room, out _));
            Assert.Equal(0, room.Index);                                       // the nearer
            Span<byte> prefer = stackalloc byte[DroneClearParams.MaxRooms];
            prefer[1] = 1;
            Assert.True(RoomOrder.Next(a, 2, states, new Vector3(2f, -5f, 0f), out room, out _, prefer: prefer));
            Assert.Equal(1, room.Index);                                       // the one the drone saw an enemy in
        }

        /// <summary>
        /// ⭐ The FAILSAFE (CE-13077's radio, D-107): a link lost for a moment (2 s — 📐 live, the drone reads lost for one tick at its spawn, before
        /// its post) only HOLDS the drone where it is, and it goes on when the link is back; a link lost for its type's <c>FailsafeSeconds</c> (5 s)
        /// brings it down where it is. ✅ Red-proof (compiling mutant): down on the first lost tick ⇒ red.
        /// </summary>
        [Fact]
        public void CE13078_ALinkLostForAMoment_OnlyHoldsTheDrone_ItsFailsafeTimeBringsItDown()
        {
            var p = new DroneClearParams { Point = new Vector3(3f, 3f, 0f), Current = -1, Building = -1, Strike = 0 };
            Step(ref p); Step(ref p);                                            // asks · answered: the first room
            var here = _w.GetComponentRO<SimTransform>(_drone).Position.AsVector3;
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.DroneHqLink>()) _w.RegisterComponent<Fdp.Toolkit.Motion.DroneHqLink>();
            _w.AddComponent(_drone, new Fdp.Toolkit.Motion.DroneHqLink());   // it names a post (CE-13086: only a drone with a station is judged)
            _w.AddComponent(_drone, new Fdp.Toolkit.Motion.RadioLink { Lost = 1 });
            for (int i = 0; i < 8; i++) Step(ref p);                             // 2 s lost
            Assert.NotEqual(DroneClearParams.StageDown, p.Stage);
            Assert.Equal(here, Move().Destination);                               // held where it is
            _w.SetComponent(_drone, new Fdp.Toolkit.Motion.RadioLink { Lost = 0, Quality = 1f });
            Step(ref p); Step(ref p);
            Assert.Equal(new Vector3(3f, 3f, DroneClearBuildingBehavior.LookHeightM), Move().Destination);   // on into the room
            _w.SetComponent(_drone, new Fdp.Toolkit.Motion.RadioLink { Lost = 1 });
            for (int i = 0; i < 4 * 5 + 2; i++) Step(ref p);                     // 5.5 s lost
            Assert.Equal(DroneClearParams.StageDown, p.Stage);
        }

        /// <summary>
        /// ⭐⭐ DW-18 recon — the drone asks the survey, flies INDOORS (the motion node's FlyIndoors, never a plain point move) to the ground room's look
        /// point, hovers there <see cref="DroneClearBuildingBehavior.LookSeconds"/>, then the upper room's, then flies back out where it began; Success.
        /// ✅ Red-proof (mutant): the move issued without <c>indoors</c> ⇒ the backend is not the indoor flight ⇒ red.
        /// </summary>
        [Fact]
        public void CE13078_ARecon_LooksIntoEveryRoomItCanFly_ThenComesBackOut()
        {
            var start = _w.GetComponentRO<SimTransform>(_drone).Position.AsVector3;
            var p = new DroneClearParams { Point = new Vector3(3f, 3f, 0f), Current = -1, Building = -1, Strike = 0 };
            Assert.Equal(NodeStatus.Running, Step(ref p));                       // asks
            Assert.Equal(NodeStatus.Running, Step(ref p));                       // answered: the first room
            var m = Move();
            Assert.Equal((byte)NavigationBackend.FlyerIndoors, m.BackendForce);
            Assert.Equal(new Vector3(3f, 3f, DroneClearBuildingBehavior.LookHeightM), m.Destination);
            Flown(NodeStatus.Success);
            Step(ref p);
            Assert.Equal(DroneClearParams.StageLook, p.Stage);
            for (int i = 0; i < (int)(DroneClearBuildingBehavior.LookSeconds / 0.25) - 2; i++) Step(ref p);
            Assert.Equal(DroneClearParams.StageLook, p.Stage);                  // still looking
            Step(ref p); Step(ref p);
            Assert.Equal(new Vector3(3f, 3f, 3f + DroneClearBuildingBehavior.LookHeightM), Move().Destination);   // up the stair
            Flown(NodeStatus.Success);
            for (int i = 0; i < 20; i++) Step(ref p);
            Assert.Equal(DroneClearParams.StageExit, p.Stage);
            Assert.Equal(start, Move().Destination);                             // back out where it began
            Assert.Equal((byte)NavigationBackend.FlyerIndoors, Move().BackendForce);
            Flown(NodeStatus.Success);
            Assert.Equal(NodeStatus.Success, Step(ref p));
        }

        /// <summary>
        /// ⭐⭐ DW-18 strike — an FPV looking into the ground room that remembers an enemy inside the house flies indoors AT him (his chest), and
        /// re-aims as he moves; an enemy outside the house is not taken.
        /// ✅ Red-proof (mutant): the strike check removed ⇒ it looks on and never flies at him ⇒ red.
        /// </summary>
        [Fact]
        public unsafe void CE13078_AStrikeFpv_FliesIndoorsAtTheEnemyItFindsInside()
        {
            var enemy = _w.CreateEntity();
            _w.AddComponent(enemy, new SimTransform { Position = new Vector3(4f, 4f, 3f), Rotation = Quaternion.Identity });
            _w.AddComponent(enemy, new Health { Current = 100f, Max = 100f });
            _w.AddComponent(enemy, new EntityInfo { ForceId = ForceId.Hostile });
            var outside = _w.CreateEntity();
            _w.AddComponent(outside, new SimTransform { Position = new Vector3(40f, 40f, 0f), Rotation = Quaternion.Identity });
            _w.AddComponent(outside, new Health { Current = 100f, Max = 100f });
            _w.AddComponent(outside, new EntityInfo { ForceId = ForceId.Hostile });

            var p = new DroneClearParams { Point = new Vector3(3f, 3f, 0f), Current = -1, Building = -1, Strike = 1 };
            Step(ref p); Step(ref p);
            Assert.Equal(DroneClearParams.StageEnter, p.Stage);

            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory { Count = 1 };
            mem.EntityIds[0] = (long)outside.PackedValue; mem.PositionsX[0] = 40f; mem.PositionsY[0] = 40f; mem.Freshness[0] = 1f;
            _w.AddComponent(_drone, mem);
            Step(ref p);
            Assert.Equal(DroneClearParams.StageEnter, p.Stage);                 // an enemy outside the house is not this order's

            mem.Count = 2;
            mem.EntityIds[1] = (long)enemy.PackedValue; mem.PositionsX[1] = 4f; mem.PositionsY[1] = 4f; mem.PositionsZ[1] = 3f; mem.Freshness[1] = 1f;
            _w.SetComponent(_drone, mem);
            Step(ref p);
            Assert.Equal(DroneClearParams.StageStrike, p.Stage);
            Assert.Equal((long)enemy.PackedValue, p.Target);
            Step(ref p);
            Assert.Equal(new Vector3(4f, 4f, 3f + DroneClearBuildingBehavior.StrikeAimM), Move().Destination);
            Assert.Equal((byte)NavigationBackend.FlyerIndoors, Move().BackendForce);
        }
    }
}
