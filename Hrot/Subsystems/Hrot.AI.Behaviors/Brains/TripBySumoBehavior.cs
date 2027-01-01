using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Traffic;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-13445</c> Q1 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q1–Q3; C-2) — <c>TripBySumo</c>, a curated tree of two existing-shape nodes: ask the switch
    /// (<see cref="TripNodes.AskTheSwitch"/>), then the order move IN TRAFFIC to the end. Off the road it is our own path (G1: out of a garage to the road point); on the road the traffic node makes
    /// it a plain SUMO car under its id; at the end's entrance (G2) it is ours again. The household trip (drone's <c>CarTrip</c>, CE-13446) uses the same two nodes; the <c>pl-</c> scenarios use
    /// this as their stub planner.
    /// </summary>
    public static class TripBySumoBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct TripBySumoBlackboard
        {
            public AskTheSwitchParams Switch;
            public CgfNodes.OrderMoveParams Move;
        }

        [BehaviorResolver(BehaviorNames.TripBySumo)]
        public static void Resolve(in TripBySumoParamsJsonDto authored, ref TripBySumoBlackboard block, EntityRepository world, Entity self)
        {
            block.Switch = new AskTheSwitchParams { End = authored.End, Taker = authored.Taker };
            block.Move = new CgfNodes.OrderMoveParams { X = authored.End.X, Y = authored.End.Y, Z = authored.End.Z, Speed = authored.Speed, ArrivalRadius = 3f, RoadUse = RoadUse.InTraffic };
        }

        [Behavior(BehaviorNames.TripBySumo, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.TripBySumoParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car drives to a place; on the road it is a plain SUMO car, ours again at the place's entrance.")]
        [BTreeDefinition(BehaviorNames.TripBySumo, Curated = true, Group = "Library/Orders", ParamsType = typeof(TripBySumoBlackboard))]
        public static BTreeBuilder<TripBySumoBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<TripBySumoBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Switch, TripNodes.AskTheSwitch)
                    .Action(bb => bb.Move, CgfNodes.Action_WriteOrderMoveToChannel));
    }
}
