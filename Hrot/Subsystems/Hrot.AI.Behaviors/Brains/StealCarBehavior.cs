using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Civilians;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — <c>StealCar</c>: a man walks up to a parked car that is not his, gets in and drives off. The act is marked as the player's is
    /// (<see cref="CrimeActs"/>), so whoever stands near sees it, and only he can call.
    /// <para>⭐⭐ <c>CE-13410</c> (§19) — with <c>carjack</c>, a car somebody drives: he waits at the driver's door until it stands, pulls him out (<see cref="Carjacking"/>) and takes his seat.</para>
    /// <para>⭐ He writes only himself; the car is ORDERED to drive (the order seam).</para>
    /// </summary>
    public static class StealCarBehavior
    {
        /// <summary>He is at the car within this (m); his walk; how he drives (m/s).</summary>
        public const float AtCarM = 4f, WalkSpeed = 1.5f, DriveSpeed = 11f;

        public enum Phase : byte { Walk = 0, GetIn = 1, Drive = 2, PullOut = 3 }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarParams { public Entity Car; public Vector3 Away; public byte Carjack; }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarState
        {
            public byte Phase, Issued, Tries;
            /// <summary>Where the car stood, where it is sent, and when.</summary>
            public Vector3 From, To;
            public SimInstant OrderedAt;
            public EmbarkNodeParams Board;
            /// <summary>⭐ CE-13410 — where he was sent, and since when he waits for the car or for the driver to be out of it.</summary>
            public Vector3 WalkTo;
            public SimInstant Since;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarBlackboard { public StealCarParams Params; public StealCarState State; }

        [BehaviorResolver(BehaviorNames.StealCar)]
        public static void Resolve(in StealCarParamsJsonDto authored, ref StealCarBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new StealCarParams { Car = authored.Car.Ref.Resolve(world), Away = authored.Away.Local, Carjack = authored.Carjack ? (byte)1 : (byte)0 };
            block.State = default;
        }

        [Behavior(BehaviorNames.StealCar, Classes = new[] { "Civilian", "Infantry" }, Params = typeof(StealCarParamsJsonDto),
            Categories = BehaviorCategory.Civilian, Description = "Takes a parked car that is not his and drives off.")]
        [BTreeDefinition(BehaviorNames.StealCar, Curated = true, Group = "Library/Crowd and surrender", ParamsType = typeof(StealCarBlackboard))]
        public static BTreeBuilder<StealCarBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<StealCarBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref StealCarParams p, ref StealCarState s, Entity self, EntityRepository world)
        {
            var car = p.Car;
            if (car.IsNull || !world.IsAlive(car) || !CombatLife.IsAlive(world, car) || !world.HasComponent<SimTransform>(car) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            switch ((Phase)s.Phase)
            {
                case Phase.Walk when p.Carjack != 0 && !IsFree(world, car):
                    return ToTheDriver(ref s, self, world, car);

                case Phase.PullOut:
                    if (Carjacking.SomebodyInIt(world, car, self))
                        return world.SimulationTime - (double)s.Since > OutSeconds ? NodeStatus.Failure : NodeStatus.Running;   // he could not get him out of it
                    CrimeActs.Mark(world, self, Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.PlaceOf(world, self, car));
                    s.Phase = (byte)Phase.GetIn;
                    return NodeStatus.Running;

                case Phase.Walk:
                {
                    if (!IsFree(world, car)) return NodeStatus.Failure;   // somebody else was quicker
                    var door = Embarkation.BoardingPoint(world, car);
                    if (Vector3.Distance((Vector3)world.GetComponentRO<SimTransform>(self).Position, door) > AtCarM)
                    {
                        if (s.Issued != 0) return LocomotionMoveTo.Status(world, self) == NodeStatus.Running ? NodeStatus.Running : NodeStatus.Failure;
                        s.Issued = 1;
                        return LocomotionMoveTo.Issue(world, self, door, WalkSpeed, 1.5f, MoveGait.Upright, onSurface: true, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
                    }
                    LocomotionMoveTo.Stop(world, self);
                    CrimeActs.Mark(world, self, Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.PlaceOf(world, self, car));
                    s.Phase = (byte)Phase.GetIn;
                    return NodeStatus.Running;
                }

                case Phase.GetIn:
                    s.Board.Vehicle = car;
                    // ⭐⭐ CE-13492 — he takes the WHEEL, by the driver's door, on his feet. ⛔ Since seat 0 is the Driver's (CE-13466) a plain boarding asked for a passenger seat: he pulled the driver out and walked round to
                    //   the other side (the user, live)
                    s.Board.Role = SeatRole.Driver; s.Board.Gait = MoveGait.Upright;
                    var boarded = EmbarkNodes.Embark(ref s.Board, self, world);
                    if (boarded == NodeStatus.Running) return NodeStatus.Running;
                    if (boarded != NodeStatus.Success) return NodeStatus.Failure;
                    s.Phase = (byte)Phase.Drive;
                    DriveOff(ref s, world, car, StreetRobberyBehavior.EscapeOf((Vector3)world.GetComponentRO<SimTransform>(car).Position, p.Away, 0));
                    return NodeStatus.Running;

                default:   // he sits in it until it is there
                {
                    var at = (Vector3)world.GetComponentRO<SimTransform>(car).Position;
                    if (Flat(at, s.To) <= ThereM) return NodeStatus.Success;
                    // ⭐ no road there: another direction, as far (as a robber's escape). A move that ended counts once it had the time to start
                    bool ended = world.SimulationTime - (double)s.OrderedAt > 3.0 && world.HasComponent<BehaviorState>(car) && world.GetComponentRO<BehaviorState>(car).ActiveBehaviorHash == BehaviorIds.None;
                    if (!ended) return NodeStatus.Running;
                    if (Flat(at, s.From) >= GoneM || ++s.Tries > 7) return NodeStatus.Success;
                    DriveOff(ref s, world, car, StreetRobberyBehavior.EscapeOf(s.From, p.Away, s.Tries));
                    return NodeStatus.Running;
                }
            }
        }

        /// <summary>He runs the last steps to an occupied car (m/s); waits this long for it to stand (s); the people in it are out within this (s).</summary>
        public const float RunSpeed = 3.5f, ChaseM = 6f, StandsSeconds = 60f, OutSeconds = 25f;

        /// <summary>⭐ <c>CE-13410</c> — to the driver's door, there until the car stands; then the car is told to stand, and the driver pulled out.</summary>
        private static NodeStatus ToTheDriver(ref StealCarState s, Entity self, EntityRepository world, Entity car)
        {
            double now = world.SimulationTime > 0 ? world.SimulationTime : 1e-6;
            if (s.Since == default) s.Since = (SimInstant)now;
            if (now - (double)s.Since > StandsSeconds || Carjacking.DriverOf(world, car).IsNull || !Carjacking.TryDoor(world, car, out var door)) { LocomotionMoveTo.Stop(world, self); return NodeStatus.Failure; }
            float far = Flat((Vector3)world.GetComponentRO<SimTransform>(self).Position, door);
            if (far > ChaseM && !Carjacking.Stands(world, car)) { if (s.Issued != 0) LocomotionMoveTo.Stop(world, self); s.Issued = 0; return NodeStatus.Running; }   // it is on its way: he lets it come, he does not run after it
            if (far > Carjacking.AtDoorM * 0.5f)
            {
                if (s.Issued != 0 && Flat(s.WalkTo, door) < 1f && LocomotionMoveTo.Status(world, self) == NodeStatus.Running) return NodeStatus.Running;
                s.Issued = 1; s.WalkTo = door;
                return LocomotionMoveTo.Issue(world, self, door, RunSpeed, 0.4f, MoveGait.Upright, onSurface: true, source: MoveSource.Order) ? NodeStatus.Running : NodeStatus.Failure;
            }
            LocomotionMoveTo.Stop(world, self);
            if (!Carjacking.PullOut(world, self, car)) return NodeStatus.Running;   // it rolls still
            Halt(world, car);
            CrimeActs.Mark(world, self, Hrot.Map.Common.Components.CrimeActKind.CarTheft, CrimeActs.PlaceOf(world, self, car));
            HostileActs.Commit(world, self, HostileActKind.NonLethal);
            s.Since = (SimInstant)now;
            s.Issued = 0;
            s.Phase = (byte)Phase.PullOut;
            return NodeStatus.Running;
        }

        /// <summary>⭐ <c>CE-13410</c> — <paramref name="car"/> stands: with nobody at its wheel it does not go on along its route.</summary>
        public static void Halt(EntityRepository world, Entity car)
            => world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent { Entity = car, IntentId = BehaviorNames.PlatformHold, Origin = BehaviorOrigin.Superior, JsonParams = "{}" });

        /// <summary>He has got away once the car stopped this far from where it stood; it is there within this (m).</summary>
        public const float GoneM = 60f, ThereM = 12f;

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();

        private static void DriveOff(ref StealCarState s, EntityRepository world, Entity car, Vector3 to)
        {
            if (s.Tries == 0) s.From = (Vector3)world.GetComponentRO<SimTransform>(car).Position;
            s.To = to;
            s.OrderedAt = (SimInstant)world.SimulationTime;
            world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
            {
                Entity = car, IntentId = BehaviorNames.MoveToLocation, Origin = BehaviorOrigin.Superior,
                JsonParams = System.Text.Json.JsonSerializer.Serialize(new MoveToLocationParamsJsonDto { Location = to, Speed = DriveSpeed, ArrivalRadius = 8f, RoadUse = RoadUse.Prefer }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed),
            });
        }

        /// <summary>A civilian car standing empty.</summary>
        public static bool IsFree(EntityRepository world, Entity car)
            => world.HasComponent<PassengerBuffer>(car) && world.GetComponentRO<PassengerBuffer>(car).Count == 0;
    }
}
