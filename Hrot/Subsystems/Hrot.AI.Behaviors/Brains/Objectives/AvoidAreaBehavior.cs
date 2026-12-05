using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>⭐ CE-4763 (DESIGN_Training_Data_And_Rules §39 NV-1, Scenario Rules §10.2) — <c>AvoidArea</c>: a CONSTRAINT, closed <c>JudgedAtEnd</c> like <c>NoHarm</c>. The moment ANY man of the
    /// subject is inside the area it is Failed (and Failed is final — <see cref="ObjectiveHost"/> evaluates only while Active and not closed); otherwise it stays Active and the exercise's close judges it
    /// Achieved. Mirrors <see cref="ReachAreaBehavior"/>: a thin behaviour over the census.</summary>
    public static class AvoidAreaBehavior
    {
        public const string Kind = BehaviorNames.AvoidArea;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block { public ObjectiveCommonBlock Common; public ObjectiveRun Run; public AreaLink Area; }

        [StructLayout(LayoutKind.Sequential)]
        public struct AvoidAreaBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.AvoidArea)]
        public static void Resolve(in AvoidAreaParamsJsonDto authored, ref AvoidAreaBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Area = authored.Area };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Objective, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568 — its components land at the merge; it begins next tick
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                int inside = ObjectiveCensus.MenInside(world, b.Common.Subject, in b.Area);
                bool dirty = inside != s.ProgressCur || s.ProgressNeed != 1;
                s.ProgressCur = inside; s.ProgressNeed = 1;
                // the reason is written ONLY on a change (a steady frame allocates nothing): "never entered" until a man is inside, then "<n> men inside" once, as it fails
                if (inside > 0) ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Failed, $"{inside} men inside", f.Now);
                else if (dirty || s.Reason.Length == 0) ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, "never entered", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, judgedAtEnd: true);
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.AvoidArea, Params = typeof(AvoidAreaParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.AvoidArea, Curated = true, Group = "Library/Objectives", ParamsType = typeof(AvoidAreaBlackboard))]
        public static BTreeBuilder<AvoidAreaBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<AvoidAreaBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
