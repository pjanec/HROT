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
}
