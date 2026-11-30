using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>⭐ rules S1-f — <c>NoHarm</c> (§10.2, a constraint): each tick it reads this frame's <see cref="DamageAssessedEvent"/>s (the
    /// <c>HealthApplicationSystem</c> way) and counts DISTINCT victims of the <c>protected</c> affiliation harmed by the side (default: the subject's;
    /// <c>anySide</c> for anybody). Failed when more than <c>maxCount</c>; JUDGED AT THE END (at the deadline Achieved). ⚠ Harm with no known source
    /// (a crash, an ejection) counts only for <c>anySide</c>; a gas cloud's pulse names its creator, a drone's blast its drone (CE-4155). ⭐ <c>attribute</c>
    /// (SR-82) says which source of a RETHROWN round's harm is judged: <c>last</c> (default) · <c>original</c> · <c>both</c>.</summary>
    public static class NoHarmBehavior
    {
        public const string Kind = BehaviorNames.NoHarm;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public ForceId Protected, BySide; public byte AnySide; public int MaxCount; public HarmAttribute Attribute;
            /// <summary>Working state: the victims counted so far (16 slots; beyond them harm is counted without dedupe).</summary>
            public Ids16 Victims; public int Counted, Overflow;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NoHarmBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.NoHarm)]
        public static void Resolve(in NoHarmParamsJsonDto authored, ref NoHarmBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block
            {
                Common = ObjectiveCommonBlock.From(in authored.Common), Protected = authored.Protected, BySide = authored.BySide,
                AnySide = (byte)(authored.AnySide ? 1 : 0), MaxCount = authored.MaxCount, Attribute = authored.Attribute,
            };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Objective, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568 — its components land at the merge; it begins next tick
            if (f.Reset) { b.Victims = default; b.Counted = 0; b.Overflow = 0; }   // SR-114: a reset clears the working state
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var bySide = b.BySide != ForceId.Neutral ? b.BySide : ObjectiveCensus.SideOf(world, b.Common.Subject.Resolve(world));
                int before = b.Counted + b.Overflow;
                var events = world.ReadEvents<DamageAssessedEvent>();
                for (int i = 0; i < events.Length; i++)
                {
                    ref readonly var e = ref events[i];
                    if (e.TotalDamage <= 0f || e.HitEntity.IsNull || ObjectiveCensus.SideOf(world, e.HitEntity) != b.Protected) continue;
                    if (b.Protected == ForceId.Neutral && Fdp.Toolkit.Animals.Animals.IsAnimal(world, e.HitEntity)) continue;   // ⭐ CE-4623 (AR-6): "no harm to civilians" — an animal is not one
                    if (b.AnySide == 0 && !Attributed(world, in e, b.Attribute, bySide)) continue;
                    Count(ref b, (long)e.HitEntity.PackedValue);
                }
                int harmed = b.Counted + b.Overflow;
                bool dirty = harmed != before || s.ProgressNeed != b.MaxCount;
                s.ProgressCur = harmed; s.ProgressNeed = b.MaxCount;
                var next = harmed > b.MaxCount ? ObjectiveState.Failed : ObjectiveRules.DeadlinePassed(in b.Common, f.CourseNow) ? ObjectiveState.Achieved : ObjectiveState.Active;
                if (next != ObjectiveState.Active || dirty || s.Reason.Length == 0)
                    ObjectiveHost.Settle(ref s, Kind, next, $"{harmed} harmed of {b.MaxCount} allowed", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, judgedAtEnd: true);
            return NodeStatus.Running;
        }

        /// <summary>⭐ CE-4155 (SR-82) — does this harm count as the side's? <c>Last</c>: its <c>Source</c>; <c>Original</c>: its <c>OriginalSource</c> (Null = the
        /// same as <c>Source</c>, nothing was rethrown); <c>Both</c>: either. ⚠ Harm with no known source never counts (only <c>anySide</c> counts it).</summary>
        internal static bool Attributed(EntityRepository world, in DamageAssessedEvent e, HarmAttribute attribute, ForceId bySide)
        {
            Sources(in e, attribute, out var last, out var first);
            return (!last.IsNull && ObjectiveCensus.SideOf(world, last) == bySide) || (!first.IsNull && ObjectiveCensus.SideOf(world, first) == bySide);
        }

        /// <summary>⭐ CE-4155 / rules S4 E-2 — the source(s) of a harm that <paramref name="attribute"/> judges: <paramref name="last"/> = its <c>Source</c> (Null unless <c>Last</c> / <c>Both</c>),
        /// <paramref name="first"/> = its <c>OriginalSource</c>, or <c>Source</c> when nothing was rethrown (Null unless <c>Original</c> / <c>Both</c>). The ONE reading of the attribute — the
        /// side test (<see cref="Attributed"/>) and the measures' men test (<c>MeasureEvidence</c>) both go through it.</summary>
        internal static void Sources(in DamageAssessedEvent e, HarmAttribute attribute, out Entity last, out Entity first)
            => Sources(e.Source, e.OriginalSource, attribute, out last, out first);

        /// <summary>⭐ CE-3364 — the same ONE choice for any event carrying a <c>Source</c> / <c>OriginalSource</c> pair (the <c>ManDownedEvent</c> of a kill too).</summary>
        internal static void Sources(Entity source, Entity originalSource, HarmAttribute attribute, out Entity last, out Entity first)
        {
            var original = originalSource.IsNull ? source : originalSource;
            last = attribute != HarmAttribute.Original ? source : Entity.Null;
            first = attribute != HarmAttribute.Last ? original : Entity.Null;
        }

        private static void Count(ref Block b, long victim)
        {
            for (int i = 0; i < b.Counted; i++) if (b.Victims[i] == victim) return;
            if (b.Counted < 16) b.Victims[b.Counted++] = victim; else b.Overflow++;
        }

        [Behavior(BehaviorNames.NoHarm, Params = typeof(NoHarmParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.NoHarm, Curated = true, Group = "Library/Objectives", ParamsType = typeof(NoHarmBlackboard))]
        public static BTreeBuilder<NoHarmBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<NoHarmBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
