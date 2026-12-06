using System;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐ CE-4810 G-4b (marksmanship §28 G4b-3) — <c>HeartRate</c>: what the subject's belt reported over the run (<see cref="DeviceOutputs.TryRead"/> "HeartRate", sampled every evaluated tick, weighted by sim dt):
    /// <c>aspect</c> <c>mean</c> (default) · <c>max</c> · <c>secondsAbove</c> (the seconds spent above <c>zone</c> bpm). LOWER is better, default target 120 bpm (secondsAbove: 0). No belt reading yet ⇒ Score 0 (nothing measured is never a pass).
    /// 0 B per steady tick (the reason is rewritten only when the whole-bpm / whole-second figure moves).
    /// </summary>
    public static class HeartRateBehavior
    {
        public const string Kind = BehaviorNames.HeartRate;
        public const float DefaultTargetBpm = 120f;
        public const byte AspectMean = 0, AspectMax = 1, AspectSecondsAbove = 2;

        public static byte AspectOf(string? a) => a?.ToLowerInvariant() switch { "max" => AspectMax, "secondsabove" => AspectSecondsAbove, _ => AspectMean };

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public byte Aspect; public float Zone, Target;
            public double Seconds, WeightedSum, Above; public float Max;
            public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HeartRateBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.HeartRate)]
        public static void Resolve(in HeartRateParamsJsonDto a, ref HeartRateBlackboard bb, EntityRepository world, Entity self)
        {
            byte aspect = AspectOf(a.Aspect);
            bb.Block = new Block
            {
                Common = ObjectiveCommonBlock.From(in a.Common), Aspect = aspect, Zone = a.Zone ?? 0f,
                Target = a.Target ?? (aspect == AspectSecondsAbove ? 0f : DefaultTargetBpm), ShownValue = float.NaN,
            };
        }

        /// <summary>The aspect's value from the accumulated run (pure; the rails use it).</summary>
        public static float ValueOf(in Block b) => b.Seconds <= 0d ? 0f : b.Aspect switch
        {
            AspectMax => b.Max,
            AspectSecondsAbove => (float)b.Above,
            _ => (float)(b.WeightedSum / b.Seconds),
        };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.Seconds = 0d; b.WeightedSum = 0d; b.Above = 0d; b.Max = 0f; b.ShownValue = float.NaN; b.ShownN = 0; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                if (DeviceOutputs.TryRead(world, b.Common.Subject.Resolve(world), "HeartRate", out float bpm))
                {
                    double dt = f.Dt > 0d ? f.Dt : 0d;
                    if (b.Seconds <= 0d && dt <= 0d) dt = 1e-6;   // a first sample counts, so Max / Mean exist from the first reading
                    b.Seconds += dt; b.WeightedSum += bpm * dt;
                    if (bpm > b.Max) b.Max = bpm;
                    if (b.Aspect == AspectSecondsAbove && bpm > b.Zone) b.Above += dt;
                }
                s.Value = ValueOf(in b);
                s.Target = b.Target;
                int whole = (int)MathF.Round(s.Value), n = b.Seconds > 0d ? 1 : 0;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, whole, n, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, n > 0 ? $"heart rate {b.Aspect switch { AspectMax => "max", AspectSecondsAbove => "seconds above " + MarksmanshipHost.Num(b.Zone) + " bpm", _ => "mean" }} {whole}" : "no belt reading yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.Seconds <= 0d) s.Score = 0f;
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.HeartRate, Params = typeof(HeartRateParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.HeartRate, Curated = true, Group = "Library/Objectives", ParamsType = typeof(HeartRateBlackboard))]
        public static BTreeBuilder<HeartRateBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<HeartRateBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    /// <summary>
    /// ⭐ CE-4810 G-4b (marksmanship §28 G4b-4) — <c>MuzzleSafety</c>: the seconds the subject's bore line swept a friendly (<c>MuzzleSweep.Seconds</c>, written by <c>EngagementFigureSystem.SampleMuzzle</c>). LOWER is better, default
    /// target 0 s (Score 1 only while nothing was swept). No <c>MuzzleSweep</c> yet = 0 s (nothing swept — the safe default, like NoShootHits).
    /// </summary>
    public static class MuzzleSafetyBehavior
    {
        public const string Kind = BehaviorNames.MuzzleSafety;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block { public ObjectiveCommonBlock Common; public ObjectiveRun Run; public float Target; public float ShownValue; public int ShownN; }

        [StructLayout(LayoutKind.Sequential)]
        public struct MuzzleSafetyBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.MuzzleSafety)]
        public static void Resolve(in MuzzleSafetyParamsJsonDto a, ref MuzzleSafetyBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in a.Common), Target = a.Target ?? 0f, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;
            if (f.Reset) { b.ShownValue = float.NaN; b.ShownN = 0; }
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                var man = b.Common.Subject.Resolve(world);
                float seconds = 0f; int count = 0;
                if (!man.IsNull && world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.MuzzleSweep>() && world.HasComponent<Fdp.Toolkit.Combat.MuzzleSweep>(man))
                { ref readonly var m = ref world.GetComponentRO<Fdp.Toolkit.Combat.MuzzleSweep>(man); seconds = m.Seconds; count = m.Count; }
                s.Value = seconds; s.Target = b.Target;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, seconds, count, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, count > 0 ? $"bore swept a friendly {MarksmanshipHost.Num(seconds, "0.00")} s in {count} sweep(s)" : "no friendly swept", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.MuzzleSafety, Params = typeof(MuzzleSafetyParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.MuzzleSafety, Curated = true, Group = "Library/Objectives", ParamsType = typeof(MuzzleSafetyBlackboard))]
        public static BTreeBuilder<MuzzleSafetyBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<MuzzleSafetyBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
