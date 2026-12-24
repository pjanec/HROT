using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains
{
    /// <summary>
    /// ⭐ <c>CE-2123</c> — the library's <c>AdvanceTo</c>: ONE shared node, <see cref="PostureNodes.AdvanceAndAttack"/> — move to the
    /// objective firing at the top threat, Success on arrival. The order a squad commander gives a member it wants MOVED
    /// (<see cref="SquadManeuverRunner"/>); a hold is still <c>CombatPosture</c>. 📄 docs/designs/group-maneuvers/DESIGN_Squad_Tactics.md §3.6.
    /// </summary>
    public static class AdvanceToBehavior
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct AdvanceToBlackboard
        {
            public AdvanceParams Advance;
            public AdvanceState State;
        }

        [BehaviorResolver(BehaviorNames.AdvanceTo)]
        public static void Resolve(in AdvanceToParamsJsonDto authored, ref AdvanceToBlackboard block, EntityRepository world, Entity self)
        {
            block.Advance = new AdvanceParams
            {
                Objective       = authored.Objective,
                Speed           = authored.Speed > 0f ? authored.Speed : 3f,
                ArrivalRadius   = authored.ArrivalRadius > 0f ? authored.ArrivalRadius : 3f,
                CooldownSeconds = authored.CooldownSeconds > 0f ? authored.CooldownSeconds : 1f,
                // ⭐⭐ CE-13017 (VT-4: "an ordered climb out"; the trench handoff: "on the move order the squad climbs out as one act, never each man
                //   walking off") — a man ordered on while he stands IN a fighting position climbs out over its edge from the first try. 📐
                //   front-trench-exit: with only the no-way rule, a trench whose ends run out gave every man SOME way along the floor, so nobody
                //   climbed: each walked off to an end, the last 20 s+ after the first was out. ⭐ A lone man's own move (PersonMove,
                //   front-trench-move) keeps to the floor; a squad's order reaches its men as AdvanceTo
                MayClimb        = authored.KeepToWorks == 0 && PeekAndFireNodes.InAHole(world, self) ? (byte)1 : (byte)0,   // ⭐ CE-6605 (R-4437) — kept to the works: never
            };
            block.State = default;
        }
[Behavior(BehaviorNames.AdvanceTo, Classes = new[] { "Infantry", "SecurityForce" } /* CE-6558 */, Params = typeof(global::Hrot.Map.Definitions.Behavior.AdvanceToParamsJsonDto), Categories = BehaviorCategory.Infantry | BehaviorCategory.Insurgent, Description = "Moves forward to a location in bounds, observing between moves.")]   // ⭐ CE-2134

        [BTreeDefinition(BehaviorNames.AdvanceTo, Curated = true, Group = "Library/Movement", ParamsType = typeof(AdvanceToBlackboard))]
        public static BTreeBuilder<AdvanceToBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<AdvanceToBlackboard, BTreeContext>()
                .StatefulAction(bb => bb.Advance, bb => bb.State, PostureNodes.AdvanceAndAttack);
    }
}
