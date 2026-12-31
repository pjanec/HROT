using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Diagnostics;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — <c>StealCar</c>: a man walks up to a parked car that is not his, gets in and drives off. The act is marked as the player's is
    /// (<see cref="CrimeActs"/>), so whoever stands near sees it, and only he can call.
    /// <para>⭐ He writes only himself; the car is ORDERED to drive (the order seam).</para>
    /// </summary>
    public static class StealCarBehavior
    {
        /// <summary>He is at the car within this (m); his walk; how he drives (m/s).</summary>
        public const float AtCarM = 4f, WalkSpeed = 1.5f, DriveSpeed = 11f;

        public enum Phase : byte { Walk = 0, GetIn = 1, Drive = 2 }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarParams { public Entity Car; public Vector3 Away; }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarState
        {
            public byte Phase, Issued;
            public EmbarkNodeParams Board;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct StealCarBlackboard { public StealCarParams Params; public StealCarState State; }

        [BehaviorResolver(BehaviorNames.StealCar)]
        public static void Resolve(in StealCarParamsJsonDto authored, ref StealCarBlackboard block, EntityRepository world, Entity self)
        {
            block.Params = new StealCarParams { Car = authored.Car.Ref.Resolve(world), Away = authored.Away.Local };
            block.State = default;
        }

        [Behavior(BehaviorNames.StealCar, Classes = new[] { "Civilian", "Infantry" }, Params = typeof(StealCarParamsJsonDto),
            Categories = BehaviorCategory.Civilian, Description = "Takes a parked car that is not his and drives off.")]
        [BTreeDefinition(BehaviorNames.StealCar, Curated = true, Group = "Library/Civilians", ParamsType = typeof(StealCarBlackboard))]
        public static BTreeBuilder<StealCarBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<StealCarBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Params, bb => bb.State, Tick);

        public static NodeStatus Tick(ref StealCarParams p, ref StealCarState s, Entity self, EntityRepository world)
        {
            var car = p.Car;
            if (car.IsNull || !world.IsAlive(car) || !CombatLife.IsAlive(world, car) || !world.HasComponent<SimTransform>(car) || !world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            switch ((Phase)s.Phase)
            {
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
                    var boarded = EmbarkNodes.Embark(ref s.Board, self, world);
                    if (boarded == NodeStatus.Running) return NodeStatus.Running;
                    if (boarded != NodeStatus.Success) return NodeStatus.Failure;
                    s.Phase = (byte)Phase.Drive;
                    var json = System.Text.Json.JsonSerializer.Serialize(new MoveToLocationParamsJsonDto
                    {
                        Location = p.Away, Speed = DriveSpeed, ArrivalRadius = 8f, RoadUse = RoadUse.Prefer,
                    }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
                    world.Bus.PublishManaged(new Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent
                    {
                        Entity = car, IntentId = BehaviorNames.MoveToLocation, JsonParams = json, Origin = BehaviorOrigin.Superior,
                    });
                    return NodeStatus.Running;

                default:   // he sits in it until it is there
                    return Vector3.Distance((Vector3)world.GetComponentRO<SimTransform>(car).Position, p.Away) <= 12f ? NodeStatus.Success : NodeStatus.Running;
            }
        }

        /// <summary>A civilian car standing empty.</summary>
        public static bool IsFree(EntityRepository world, Entity car)
            => world.HasComponent<PassengerBuffer>(car) && world.GetComponentRO<PassengerBuffer>(car).Count == 0;
    }
}
