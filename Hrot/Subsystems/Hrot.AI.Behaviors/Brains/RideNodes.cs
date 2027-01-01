using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13444</c> S-3 — one person and one vehicle he rides: which, in what seat, where he walks to when he is out, and how far he has got.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RideStepState
    {
        public EmbarkNodeParams Board;
        public DisembarkNodeParams Leave;
        /// <summary>Where he walks once he is out (zero = nowhere: he is done on the pavement).</summary>
        public Vector3 Spot;
        /// <summary>His walking pace (m/s); 0 ⇒ <see cref="RideNodes.WalkMps"/>.</summary>
        public float Speed;
        public byte Out, Issued, Tries;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13444</c> S-3 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.4; DESIGN_City_Pattern_Of_Life.md §8.2 C-6) — THE person's half of a drive, for anybody in any car: a taxi's passenger, a household's
    /// driver at an open lot. Composed of the existing nodes, no second boarding: <see cref="EmbarkNodes.Embark"/> (to the door of the seat he gets, in through it) and <see cref="EmbarkNodes.Disembark"/>
    /// (out by his own door), then his walk.
    /// </summary>
    public static class RideNodes
    {
        public const float WalkMps = 1.4f, AtSpotM = 1f;
        public const byte MaxTries = 4;

        /// <summary>To the vehicle and into a seat of <paramref name="role"/>: Running until he sits; Failure = no seat of that kind, or the vehicle gone.</summary>
        public static NodeStatus GetIn(ref RideStepState s, Entity vehicle, SeatRole role, Entity self, EntityRepository world)
        {
            if (vehicle.IsNull || !world.IsAlive(vehicle)) return NodeStatus.Failure;
            if (IsIn(world, self, vehicle)) return NodeStatus.Success;
            if (s.Board.Vehicle != vehicle || s.Board.Role != role)
            {
                s.Board = new EmbarkNodeParams { Vehicle = vehicle, Role = role, Speed = s.Speed > 0f ? s.Speed : WalkMps, Gait = MoveGait.Upright };
                s.Out = 0; s.Issued = 0; s.Tries = 0; s.Leave = default;
            }
            var status = EmbarkNodes.Embark(ref s.Board, self, world);
            if (status != NodeStatus.Failure) return NodeStatus.Running;   // ⭐ Success is read from his seat (above), the next tick
            return ++s.Tries > MaxTries ? NodeStatus.Failure : NodeStatus.Running;   // a door taken for a moment, a way blocked: again
        }

        /// <summary>Out by his door, then on foot to <see cref="RideStepState.Spot"/>: Running until he is there. ⛔ The vehicle must stand; while it moves he stays in his seat.</summary>
        [SharedAiAction]
        public static NodeStatus GetOutAndWalkOn(ref RideStepState s, Entity self, EntityRepository world)
        {
            if (s.Out == 0)
            {
                var left = EmbarkNodes.Disembark(ref s.Leave, self, world);
                if (left != NodeStatus.Success) return NodeStatus.Running;   // ⭐ refused (still moving, the door in use) ⇒ asked again
                if (BoardingDoors.On(world, self, TraversalKind.ExitVehicle)) return NodeStatus.Running;   // he is still stepping out
                s.Out = 1; s.Issued = 0; s.Tries = 0; s.Leave = default; s.Board = default;
            }
            if (s.Spot == Vector3.Zero) return NodeStatus.Success;
            if (s.Issued != 0)
            {
                var walk = LocomotionMoveTo.Status(world, self);
                if (walk == NodeStatus.Running) return NodeStatus.Running;
                if (walk == NodeStatus.Success) return NodeStatus.Success;
                if (++s.Tries > MaxTries) return NodeStatus.Failure;
            }
            if (!LocomotionMoveTo.Issue(world, self, s.Spot, s.Speed > 0f ? s.Speed : WalkMps, AtSpotM, MoveGait.Upright, source: LocomotionMoveTo.OrderSource(world, self))) return NodeStatus.Failure;
            s.Issued = 1;
            return NodeStatus.Running;
        }

        public static bool IsIn(EntityRepository world, Entity man, Entity vehicle)
            => world.IsComponentTypeRegistered<IsEmbarkedTag>() && world.HasComponent<IsEmbarkedTag>(man) && world.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity == vehicle;
    }

    /// <summary>⭐ <c>CE-13444</c> S-3 — the order: where he walks once he is out of the vehicle.</summary>
    [Fdp.Core.ParamsDto]
    [StructLayout(LayoutKind.Sequential)]
    public struct AlightAndWalkParams
    {
        [System.Text.Json.Serialization.JsonPropertyName("spot")] public Fdp.Toolkit.Replication.PointLink Spot;
        [System.Text.Json.Serialization.JsonPropertyName("speed")] public float Speed;
    }

    /// <summary>⭐ <c>CE-13444</c> S-3 — <c>AlightAndWalk</c>: out of the vehicle by his own door and on foot to a place (getting in is <c>Embark</c>).</summary>
    public static class AlightAndWalkBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Blackboard { public RideStepState Ride; }

        [BehaviorResolver(BehaviorNames.AlightAndWalk)]
        public static void Resolve(in AlightAndWalkParams authored, ref Blackboard block, EntityRepository world, Entity self)
            => block.Ride = new RideStepState { Spot = authored.Spot, Speed = authored.Speed };

        [Behavior(BehaviorNames.AlightAndWalk, Classes = new[] { "Infantry", "SecurityForce", "Civilian" }, Params = typeof(AlightAndWalkParams), Categories = BehaviorCategory.Civilian, Description = "Gets out of the vehicle by his door and walks on to a place.")]
        [BTreeDefinition(BehaviorNames.AlightAndWalk, Curated = true, Group = "Library/Weapons and vehicles", ParamsType = typeof(Blackboard))]
        public static BTreeBuilder<Blackboard, BTreeContext> BuildTree() => new BTreeBuilder<Blackboard, BTreeContext>().Action(bb => bb.Ride, RideNodes.GetOutAndWalkOn);
    }
}
