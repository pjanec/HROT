using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-13445</c> Q4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q4; R-180) — <c>ReserveBay</c>, a curated tree of one node (<see cref="BayNodes.ReserveBay"/>): a car asks the
    /// muscle for a bay in an open lot and waits for the answer; a full lot sends it on to the next. The household trip (drone's <c>CarTrip</c>, CE-13446) asks it before it sets off; <c>pl-lot-full</c>
    /// uses it as the stub planner.
    /// </summary>
    public static class ReserveBayBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ReserveBayBlackboard
        {
            public ReserveBayParams Reserve;
        }

        [BehaviorResolver(BehaviorNames.ReserveBay)]
        public static void Resolve(in ReserveBayParamsJsonDto authored, ref ReserveBayBlackboard block, EntityRepository world, Entity self)
            => block.Reserve = new ReserveBayParams { Lot = (short)authored.Lot };

        [Behavior(BehaviorNames.ReserveBay, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.ReserveBayParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car asks for a parking bay in an open lot and waits for it; a full lot sends it to the next one.")]
        [BTreeDefinition(BehaviorNames.ReserveBay, Curated = true, Group = "Library/Orders", ParamsType = typeof(ReserveBayBlackboard))]
        public static BTreeBuilder<ReserveBayBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ReserveBayBlackboard, BTreeContext>()
                .Action(bb => bb.Reserve, BayNodes.ReserveBay);
    }

    /// <summary>
    /// ⭐ <c>CE-13445</c> Q4 — <c>ParkInLot</c>: reserve a bay FIRST (<see cref="BayNodes.ReserveBay"/>, a full lot sends it on), and only then drive to the lot (the order move). ⛔ Never set off for a lot
    /// that has no bay for it (the user: "so that we do not plan a trip to an already occupied parking lot"). The stub planner of <c>pl-open-lot</c>; drone's <c>CarTrip</c> uses the same two nodes.
    /// </summary>
    public static class ParkInLotBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct ParkInLotBlackboard
        {
            public ReserveBayParams Reserve;
            public CgfNodes.OrderMoveParams Move;
        }

        [BehaviorResolver(BehaviorNames.ParkInLot)]
        public static void Resolve(in ParkInLotParamsJsonDto authored, ref ParkInLotBlackboard block, EntityRepository world, Entity self)
        {
            block.Reserve = new ReserveBayParams { Lot = (short)authored.Lot };
            block.Move = new CgfNodes.OrderMoveParams { X = authored.To.X, Y = authored.To.Y, Z = authored.To.Z, Speed = authored.Speed, ArrivalRadius = 3f, RoadUse = Fdp.Toolkit.Navigation.RoadUse.Unspecified };
        }

        [Behavior(BehaviorNames.ParkInLot, Classes = new[] { "LandPlatform" }, Params = typeof(global::Hrot.Map.Definitions.Behavior.ParkInLotParamsJsonDto), Categories = BehaviorCategory.Civilian,
                  Description = "A car reserves a bay in an open lot first, and only then drives there.")]
        [BTreeDefinition(BehaviorNames.ParkInLot, Curated = true, Group = "Library/Orders", ParamsType = typeof(ParkInLotBlackboard))]
        public static BTreeBuilder<ParkInLotBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ParkInLotBlackboard, BTreeContext>()
                .Sequence(seq => seq
                    .Action(bb => bb.Reserve, BayNodes.ReserveBay)
                    .Action(bb => bb.Move, CgfNodes.Action_WriteOrderMoveToChannel));
    }
}
