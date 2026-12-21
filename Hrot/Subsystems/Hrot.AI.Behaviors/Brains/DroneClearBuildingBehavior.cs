using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Perception.Survey;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13078</c> — the drone's clearing of one building: the order, the survey, each room's state, the room in hand and the stage.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DroneClearParams
    {
        public const int MaxRooms = 32;
        public const byte StageSurvey = 0, StageEnter = 1, StageLook = 2, StageStrike = 3, StageExit = 4, StageDown = 5;

        /// <summary>The building's point (the order's).</summary>
        public Vector3 Point;
        /// <summary>1 = an FPV that strikes the first enemy it finds; 0 = it only looks (recon).</summary>
        public byte Strike;
        public byte Stage;
        public byte Asked;
        public byte Started;
        public SimInstant AskedAt;
        public SimInstant LookUntil;
        public SimInstant NextSteer;
        /// <summary>Since when its radio has been lost (0 = it is not) · 1 while a lost link holds it where it is · the flight in hand (a room's
        /// look point, or the way out), flown again after a hold.</summary>
        public SimInstant LostSince;
        public byte Held;
        public Vector3 Goal;
        public int Building;
        /// <summary>The room in hand (its building-local index), −1 none.</summary>
        public int Current;
        /// <summary>Where it began (outside): it flies back here when no room is left.</summary>
        public Vector3 Entry;
        /// <summary>The building's middle and the radius its rooms lie within (from the survey): the enemies a strike may take.</summary>
        public Vector3 Centre;
        public float InsideRadius;
        /// <summary>The enemy a strike flies at (an entity's packed id), 0 none.</summary>
        public long Target;
        /// <summary>Per room index: <see cref="RoomOrder.Unknown"/>, <c>Cleared</c> (looked into) or <c>Blocked</c> (no way flown).</summary>
        public fixed byte Rooms[MaxRooms];
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13078</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.4, DW-14…DW-18; user `2026-12-20`: <i>"for reconnaissance
    /// the drone simply might want to go to the room, look to different rooms where the doors are opened, and even go upstairs to other rooms. And if
    /// it is an attack drone, it is likely that he will attack the enemy found there"</i>) — <c>DroneClearBuilding</c>: one survey of the building, then
    /// the squad's OWN room walk (<see cref="RoomOrder.Next"/> with <c>flyer</c>) room by room through the ways a flyer may pass, each flown by the
    /// motion node (<c>NavigationMode.FlyIndoors</c>, CE-13076 — the brain names the room's look point, the muscle finds the way), a hover there to
    /// LOOK — its camera fills its memory, which its squad's pool merges and the staff reports up (the observer chain, as <c>DroneRecon</c>). A
    /// strike FPV takes the first enemy it remembers inside (<see cref="DroneTargets.Pick"/>: the same target priority as the dive) and flies indoors
    /// at him — it bursts on contact (<c>DroneImpactSystem</c>). No room left ⇒ back out where it came in. Battery, jamming or the radio lost (the
    /// muscle's <c>RadioLink</c>, CE-13077) ⇒ down where it is.
    /// <para>⭐ Parallel (R-4212): it writes only its own locomotion channel and its own survey child; the brain never reads the walls (R-2037).</para>
    /// </summary>
    public static class DroneClearBuildingBehavior
    {
        /// <summary>The survey's site · its radius round the order's point (m) · given up after this long (s) · the hover in each room (s) · the
        /// height of a room's look point over its floor (m; the muscle's <c>IndoorFlight.LookHeightM</c>) · the re-aim of a strike (s) · the strike's
        /// aim over the man's feet (m).</summary>
        public const int Site = 0x13078001;
        public const float AskMetres = 3f, AskTimeoutSeconds = 5f, LookSeconds = 3f, LookHeightM = IndoorFlight.LookHeightM, StrikeAimM = 1.0f;
        public const double SteerPeriod = 0.5;

        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard
        {
            public DroneClearParams Clear;
        }

        [BehaviorResolver(BehaviorNames.DroneClearBuilding)]
        public static void Resolve(in DroneClearBuildingOrder order, ref Blackboard block, EntityRepository world, Entity self)
        {
            var at = (Vector3)order.Location;
            bool armed = AirAttackProfiles.DetonatesOnImpact(world, self);
            block.Clear = new DroneClearParams
            {
                Point = at, Current = -1, Building = -1,
                Strike = order.LookOnly ? (byte)0 : armed ? (byte)1 : (byte)0,
            };
        }

        [Behavior(BehaviorNames.DroneClearBuilding, Classes = new[] { "Uav" }, Params = typeof(DroneClearBuildingOrder), Categories = BehaviorCategory.MilitaryApc,
                  Description = "Flies into a building room by room through open ways and looks; an FPV strikes the first enemy it finds.")]
        [BTreeDefinition(BehaviorNames.DroneClearBuilding, Curated = true, Group = "Library/Orders", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<Blackboard, BTreeContext>()
                .Action(bb => bb.Clear, Clear);

        /// <summary>Leaving the node: the survey goes.</summary>
        [BTreeDeactivator("Hrot.AI.Behaviors.Brains.DroneClearBuildingBehavior.Clear")]
        public static void Deactivate_Clear(ref DroneClearParams p, Entity self, EntityRepository world)
        {
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(world, self, Site);
            if (!child.IsNull) WorldSurveyChildSensor.Release(world, child);
        }

        /// <summary>One tick of the clearing (see the class).</summary>
        [SharedAiAction]
        public static unsafe NodeStatus Clear(ref DroneClearParams p, Entity self, EntityRepository world)
        {
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            double now = world.HasSingleton<GlobalTime>() ? world.GetSingleton<GlobalTime>().TotalTime : 0d;
            Vector3 at = world.GetComponentRO<SimTransform>(self).Position;
            if (p.Started == 0) { p.Started = 1; p.Entry = at; }

            // ⭐ the failsafe: battery out or jammed ⇒ down at once; the radio lost ⇒ down only once it has stayed lost for the type's FailsafeSeconds
            //   (📐 live: at t = 0 the drone is spawned before its post and its RadioLink reads lost for one tick — latched, it landed where it began)
            if (p.Stage != DroneClearParams.StageDown && (DroneBatteries.Empty(world, self) || DroneJamming.Jammed(world, self, at) || RadioLostFor(ref p, world, self, now)))
            { p.Stage = DroneClearParams.StageDown; p.NextSteer = default; }
            // the link lost, its failsafe not yet up: the drone HOVERS where it is (D-107) — nobody flies it on
            if (p.Stage != DroneClearParams.StageDown && (double)p.LostSince > 0d)
            {
                if (now < (double)p.NextSteer) return NodeStatus.Running;
                p.NextSteer = (SimInstant)(now + SteerPeriod);
                p.Held = 1;
                return LocomotionMoveTo.Issue(world, self, at, 1f, 0f, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }
            // the link back after a hold: the flight it was on is flown again (the hold replaced it)
            if (p.Held != 0 && p.Stage != DroneClearParams.StageDown)
            {
                p.Held = 0;
                p.NextSteer = default;
                if (p.Stage is DroneClearParams.StageEnter or DroneClearParams.StageExit)
                    return FlyIndoors(world, self, p.Goal, 0f) ? NodeStatus.Running : NodeStatus.Failure;
            }
            if (p.Stage == DroneClearParams.StageDown) return Down(ref p, self, world, at, now);

            if (p.Stage == DroneClearParams.StageSurvey) return Survey(ref p, self, world, at, now);

            // ⭐ DW-18 — a strike FPV takes the first enemy it remembers inside, whatever stage it is in
            if (p.Strike != 0 && p.Stage is DroneClearParams.StageEnter or DroneClearParams.StageLook && Pick(ref p, self, world))
            {
                p.Stage = DroneClearParams.StageStrike;
                p.NextSteer = default;
            }

            switch (p.Stage)
            {
                case DroneClearParams.StageEnter:
                {
                    var s = LocomotionMoveTo.Status(world, self);
                    if (s == NodeStatus.Running) return NodeStatus.Running;
                    if (s == NodeStatus.Failure) { Mark(ref p, RoomOrder.Blocked); return NextRoom(ref p, self, world, at); }   // no way flown (a door shut since)
                    p.Stage = DroneClearParams.StageLook;
                    p.LookUntil = (SimInstant)(now + LookSeconds);
                    return NodeStatus.Running;
                }
                case DroneClearParams.StageLook:
                    if (now < p.LookUntil) return NodeStatus.Running;
                    Mark(ref p, RoomOrder.Cleared);
                    return NextRoom(ref p, self, world, at);
                case DroneClearParams.StageStrike:
                {
                    var target = new Entity((ulong)p.Target);
                    if (!world.IsAlive(target) || !Injury.IsInTheFight(world, target))
                    {
                        p.Target = 0;
                        p.Stage = DroneClearParams.StageLook;   // he is down: look on, the next room after
                        p.LookUntil = (SimInstant)now;
                        return NodeStatus.Running;
                    }
                    if (LocomotionMoveTo.Status(world, self) == NodeStatus.Failure)
                    {
                        p.Target = 0;                           // no way to him: on with the rooms
                        p.Stage = DroneClearParams.StageLook;
                        p.LookUntil = (SimInstant)now;
                        return NodeStatus.Running;
                    }
                    if (now < p.NextSteer) return NodeStatus.Running;
                    p.NextSteer = (SimInstant)(now + SteerPeriod);
                    if (!Fdp.Toolkit.Replication.ReplicatedMotion.Of(world, target, out var where, out _)) return NodeStatus.Running;
                    return FlyIndoors(world, self, where + new Vector3(0f, 0f, StrikeAimM), 0f) ? NodeStatus.Running : NodeStatus.Failure;
                }
                case DroneClearParams.StageExit:
                {
                    var s = LocomotionMoveTo.Status(world, self);
                    return s == NodeStatus.Running ? NodeStatus.Running : NodeStatus.Success;
                }
            }
            return NodeStatus.Running;
        }

        /// <summary>The survey round the order's point; the building nearest it; its extent; the first room.</summary>
        private static NodeStatus Survey(ref DroneClearParams p, Entity self, EntityRepository world, Vector3 at, double now)
        {
            if (p.Asked == 0)
            {
                WorldSurveyChildSensor.Ensure(world, self, Site, WorldSurveyRequest.OfArea(new Vector2(p.Point.X, p.Point.Y), AskMetres));
                p.Asked = 1;
                p.AskedAt = (SimInstant)now;
                return NodeStatus.Running;
            }
            var answer = Answer(world, self, now);
            if (answer == null) return now - p.AskedAt >= AskTimeoutSeconds ? NodeStatus.Failure : NodeStatus.Running;
            if (!Choose(answer, p.Point, out p.Building, out p.Centre, out p.InsideRadius)) return NodeStatus.Failure;
            return NextRoom(ref p, self, world, at);
        }

        /// <summary>
        /// ⭐ The building the order names: the solid-free one whose middle is nearest the point; its middle and the radius its rooms' corners lie in
        /// (a strike takes only an enemy inside it). False when the survey found none.
        /// </summary>
        public static bool Choose(WorldSurveyPayload answer, Vector3 point, out int building, out Vector3 centre, out float radius)
        {
            building = -1; centre = default; radius = 0f;
            float best = float.MaxValue;
            foreach (var b in answer.Buildings)
            {
                if (b.Solid) continue;
                float d = Vector2.Distance(new Vector2(b.CentreX, b.CentreY), new Vector2(point.X, point.Y));
                if (d < best) { best = d; building = b.Building; centre = new Vector3(b.CentreX, b.CentreY, point.Z); }
            }
            if (building < 0) return false;
            foreach (var r in answer.Rooms)
            {
                if (r.Building != building) continue;
                for (int c = 0; c + 1 < r.Corners.Length; c += 2)
                    radius = MathF.Max(radius, Vector2.Distance(new Vector2(r.Corners[c], r.Corners[c + 1]), new Vector2(centre.X, centre.Y)));
            }
            return true;
        }

        /// <summary>The next room by the ONE room walk (flyer) and the flight to its look point; none left ⇒ out where it came in.</summary>
        private static unsafe NodeStatus NextRoom(ref DroneClearParams p, Entity self, EntityRepository world, Vector3 at)
        {
            var answer = Answer(world, self, 0d, any: true);
            if (answer != null)
            {
                fixed (byte* rooms = p.Rooms)
                {
                    if (RoomOrder.Next(answer, p.Building, new ReadOnlySpan<byte>(rooms, DroneClearParams.MaxRooms), at, out var room, out _, flyer: true))
                    {
                        p.Current = room.Index;
                        p.Stage = DroneClearParams.StageEnter;
                        p.Goal = LookPoint(room);
                        return FlyIndoors(world, self, p.Goal, 0f) ? NodeStatus.Running : NodeStatus.Failure;
                    }
                }
            }
            p.Current = -1;
            p.Stage = DroneClearParams.StageExit;
            p.Goal = p.Entry;
            return FlyIndoors(world, self, p.Goal, 0f) ? NodeStatus.Running : NodeStatus.Failure;
        }

        /// <summary>⭐ The room's look point from the SURVEY (its middle, <see cref="LookHeightM"/> over its floor) — the muscle's
        /// <c>IndoorFlight.LookPoint</c> over the same layout (§13.9a), read without the walls (R-2037).</summary>
        public static Vector3 LookPoint(SurveyRoom room) => new(room.CentreX, room.CentreY, room.FloorZ + LookHeightM);

        /// <summary>⭐ DW-18 — the enemy a strike takes: the best one it remembers inside the building (the dive's own target priority).</summary>
        private static bool Pick(ref DroneClearParams p, Entity self, EntityRepository world)
        {
            var e = DroneTargets.Pick(world, self, p.Centre, p.InsideRadius);
            if (e.IsNull) return false;
            p.Target = (long)e.PackedValue;
            return true;
        }

        private static unsafe void Mark(ref DroneClearParams p, byte state)
        {
            if (p.Current >= 0 && p.Current < DroneClearParams.MaxRooms) p.Rooms[p.Current] = state;
            p.Current = -1;
        }

        /// <summary>Its radio (the muscle's <c>RadioLink</c>, CE-13077 — a drone that has one) has been lost for the type's failsafe time
        /// (<c>RemoteLinkDto.FailsafeSeconds</c>, 5 s by default) without a break.</summary>
        private static bool RadioLostFor(ref DroneClearParams p, EntityRepository world, Entity self, double now)
        {
            bool lost = world.IsComponentTypeRegistered<RadioLink>() && world.HasComponent<RadioLink>(self) && world.GetComponentRO<RadioLink>(self).Lost != 0;
            if (!lost) { p.LostSince = default; return false; }
            if ((double)p.LostSince <= 0d) p.LostSince = (SimInstant)Math.Max(now, 1e-6);
            return now - (double)p.LostSince >= RemoteLinks.FailsafeOf(world, self);
        }

        /// <summary>Down where it is (the failsafe); Success once it is on the ground.</summary>
        private static NodeStatus Down(ref DroneClearParams p, Entity self, EntityRepository world, Vector3 at, double now)
        {
            if (world.HasComponent<FlightState>(self) && world.GetComponentRO<FlightState>(self).Airborne == 0) return NodeStatus.Success;
            if (now < p.NextSteer) return NodeStatus.Running;
            p.NextSteer = (SimInstant)(now + SteerPeriod);
            float ground = Fdp.Toolkit.World.WorldQuery.Of(world)?.GroundHeightAt(at.X, at.Y) ?? 0f;
            return LocomotionMoveTo.Issue(world, self, new Vector3(at.X, at.Y, ground), 2f, 0f, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
        }

        private static bool FlyIndoors(EntityRepository world, Entity self, Vector3 to, float speed)
            => LocomotionMoveTo.Issue(world, self, to, speed, 0f, source: MoveSource.Order, indoors: true);

        /// <summary>The kept survey's answer (the rooms do not move; a door's state and a flyer's way are as surveyed).</summary>
        private static WorldSurveyPayload? Answer(EntityRepository world, Entity self, double now, bool any = false)
        {
            var child = Fdp.Toolkit.Spatial.Eqs.EqsChildSensor.Find(world, self, Site);
            if (child.IsNull) return null;
            var read = WorldSurveyChildSensor.Read(world, child, now);
            return read.Ready || any && read.Payload != null ? read.Payload : null;
        }
    }

    /// <summary>⭐ <c>CE-13078</c> — the authored order: the building (a point in or by it); <c>LookOnly</c> keeps an armed drone from striking.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct DroneClearBuildingOrder
    {
        public const string BehaviorId = BehaviorNames.DroneClearBuilding;

        [System.Text.Json.Serialization.JsonPropertyName("Location")] public Fdp.Toolkit.Replication.PointLink Location;
        /// <summary>An armed drone only looks (no strike).</summary>
        [System.Text.Json.Serialization.JsonPropertyName("LookOnly")] public bool LookOnly;
    }
}
