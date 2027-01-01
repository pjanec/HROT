using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Spatial.Eqs;
using FDP.Eqs;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>⭐ <c>CE-13445</c> ③ — the state of <see cref="HiddenPlaceNodes.VanishWhereHidden"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct VanishState
    {
        public EqsSensorHandle Sensor;
        public uint LastAnswerTick;
        public byte Done;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> ③ (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.2 — 🔒 "removed when back home or in invisible place like garage bay behind a garage door") — a car leaves the
    /// world ONLY where nobody sees it go: it asks the muscle whether its own spot is a hidden place (<see cref="IsHiddenPlace"/>; a brain reads no terrain, R-3151) and, when it is, is put away with
    /// everybody in it through the one removal (<see cref="GarageNodes.PutAway"/>, serially after the phase). Not hidden ⇒ Failure (⛔ never vanish in sight).
    /// </summary>
    public static class HiddenPlaceNodes
    {
        /// <summary>The EQS sensor's site of the ask.</summary>
        public const int HiddenSite = 0x13445003;

        [SharedAiAction]
        public static NodeStatus VanishWhereHidden(ref VanishState s, Entity self, EntityRepository world)
        {
            if (s.Done != 0) return NodeStatus.Success;
            if (!world.HasComponent<SimTransform>(self)) return NodeStatus.Failure;
            var at = world.GetComponentRO<SimTransform>(self).Position;
            if (!SquadManeuverRunner.AskTerrainAll(world, self, ref s.Sensor, ref s.LastAnswerTick, IsHiddenPlace.BlueprintId, HiddenSite, 0f, self, at, out var answer)) return NodeStatus.Running;
            if (answer.Count <= 0)
            {
                Fdp.Core.Logging.FdpLog<HiddenPlaceNodesLog>.Info($"Vanish: ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0}) is not a hidden place — the car stays. (entity {self.Index})");
                return NodeStatus.Failure;
            }
            s.Done = 1;
            if (ParallelReadCheck.Defers(world)) ParallelReadCheck.CurrentBatch!.Later(PutAwayAfterPhase.Instance, self, 0, 0L);
            else GarageNodes.PutAway(world, self, Entity.Null);
            return NodeStatus.Success;
        }

        private sealed class PutAwayAfterPhase : Fdp.Core.Jobs.IPhaseFollowUp
        {
            public static readonly PutAwayAfterPhase Instance = new();
            public void Apply(EntityRepository repo, Entity e, int code, long arg) => GarageNodes.PutAway(repo, e, Entity.Null);
        }

        private sealed class HiddenPlaceNodesLog { }
    }

    /// <summary>
    /// ⭐ <c>CE-13445</c> ③ — <c>ParkHidden</c>: drive to a spot (our own path, never SUMO's) and leave the world there if it is a hidden place (<see cref="HiddenPlaceNodes.VanishWhereHidden"/>). The household
    /// trip's last leg into a covered deck or underground level (drone's <c>CarTrip</c>, CE-13446, uses the same node); <c>pl-carpark-ramp</c> uses it as its stub.
    /// </summary>
    public static class ParkHiddenBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ParkHiddenBlackboard
        {
            public CgfNodes.OrderMoveParams Move;
            public VanishState Vanish;
        }

        [BehaviorResolver(BehaviorNames.ParkHidden)]
        public static void Resolve(in ParkHiddenParamsJsonDto authored, ref ParkHiddenBlackboard block, EntityRepository world, Entity self)
            => block.Move = new CgfNodes.OrderMoveParams { X = authored.Spot.X, Y = authored.Spot.Y, Z = authored.Spot.Z, Speed = authored.Speed, ArrivalRadius = 2f, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };

        [Behavior(BehaviorNames.ParkHidden, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.ParkHiddenParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car drives to a spot and leaves the world there, only if nobody can see it (a covered deck, underground, a shut garage).")]
        [BTreeDefinition(BehaviorNames.ParkHidden, Curated = true, Group = "Library/Orders", ParamsType = typeof(ParkHiddenBlackboard))]
        public static BTreeBuilder<ParkHiddenBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ParkHiddenBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Move, CgfNodes.Action_WriteOrderMoveToChannel)
                    .Action(bb => bb.Vanish, HiddenPlaceNodes.VanishWhereHidden));
    }
}
