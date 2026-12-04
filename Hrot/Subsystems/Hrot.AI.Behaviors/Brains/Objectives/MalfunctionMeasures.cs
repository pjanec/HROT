using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Fdp.Toolkit.Malfunctions;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.3, MD-7; DESIGN_Malfunctions.md M-8) — <c>MalfunctionReaction</c>: the share of a trainee's malfunctions he
    /// REACTED to within the standard. Its SUBJECT is the MAN (the HUD bars and the debrief keep the measures whose subject is the man — MD-7); it reaches his drone through the
    /// station device he operates (<see cref="OperatedDevices.StationOf"/> → the devices that station operates → a device's <see cref="ControlledEntities"/> slot 0 that carries
    /// <see cref="MalfunctionReactions"/>), and a subject that is itself a judged entity is read directly. Every read is a DECLARED tick-start read (<c>BrainReads</c>).
    /// Value = met ÷ judged (a pending reaction counts as not met: a run that ended first is not met); target 1. No malfunction yet ⇒ Value 0, Score 0. 0 B per steady tick.
    /// </summary>
    public static class MalfunctionReactionBehavior
    {
        public const string Kind = BehaviorNames.MalfunctionReaction;
        public const float DefaultTarget = 1f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public float Target; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MalfunctionReactionBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.MalfunctionReaction)]
        public static void Resolve(in MalfunctionReactionParamsJsonDto authored, ref MalfunctionReactionBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var drone = JudgedOf(world, b.Common.Subject.Resolve(world));
                var (met, judged) = drone.IsNull ? (0, 0) : world.GetComponentRO<MalfunctionReactions>(drone).Tally();
                s.Target = b.Target;
                s.Value = judged == 0 ? 0f : (float)met / judged;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, judged * 64 + met * 2 + (drone.IsNull ? 1 : 0), in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active,
                        drone.IsNull ? "no drone found for the subject (the station device he operates names none)"
                                     : $"{met} of {judged} malfunction(s) reacted to within the standard", f.Now);
            }
            ObjectiveRules.WriteScore(ref s);
            if (b.ShownN < 64) s.Score = 0f;   // nothing judged yet is not a pass
            return NodeStatus.Running;
        }

        /// <summary>The judged entity of <paramref name="subject"/>: itself when it carries <see cref="MalfunctionReactions"/>, else the drone its operated station device controls; null when none.</summary>
        public static Entity JudgedOf(EntityRepository w, Entity subject)
        {
            if (subject.IsNull || !w.IsAlive(subject) || !w.IsComponentTypeRegistered<MalfunctionReactions>()) return Entity.Null;
            if (w.HasComponent<MalfunctionReactions>(subject)) return subject;
            if (OperatedDevices.StationOf(w, subject, null) is not { } station || !w.IsComponentTypeRegistered<ControlledEntities>()) return Entity.Null;
            Span<Entity> devices = stackalloc Entity[8];
            int n = OperatedDevices.Of(w, station, devices);
            for (int i = 0; i < n; i++)
            {
                if (!w.HasComponent<ControlledEntities>(devices[i])) continue;
                var d = w.GetComponentRO<ControlledEntities>(devices[i]).Resolve(w, 0);
                if (!d.IsNull && w.IsAlive(d) && w.HasComponent<MalfunctionReactions>(d)) return d;
            }
            return Entity.Null;
        }

        [Behavior(BehaviorNames.MalfunctionReaction, Params = typeof(MalfunctionReactionParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.MalfunctionReaction, Curated = true, Group = "Library/Objectives", ParamsType = typeof(MalfunctionReactionBlackboard))]
        public static BTreeBuilder<MalfunctionReactionBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<MalfunctionReactionBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
