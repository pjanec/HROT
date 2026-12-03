using System;
using System.Globalization;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>
    /// ⭐⭐ CH-1 (CE-4800; docs/designs/training/DESIGN_Marksmanship_Training.md §18 CH1-2…CH1-5) — the MEASURES over the shot records: each is a <see cref="ObjectiveRole.Measure"/> that stays Active, writes <c>Value</c> / <c>Target</c> and is scored by the ONE
    /// <see cref="ObjectiveRules.Score"/> (<c>lowerIsBetter</c> its flag); every one reads the records through <see cref="MarksmanshipEvidence"/> — the subject's men's, fired since the measure began, optionally the last N and one face. ⚠ No evidence yet (no hit, no group of two, no pop-up exposure) ⇒ Value 0, Score 0:
    /// nothing measured is never a pass. ⭐ 0 B per steady tick: the reason is rewritten only when its numbers change; every number invariant (R-4221).
    /// </summary>
    internal static class MarksmanshipHost
    {
        /// <summary>The run start a measure reads from: the sim time of its first evaluating tick (and again after a reset).</summary>
        public static void Since(ref double since, ref byte set, double now, bool reset)
        {
            if (reset) set = 0;
            if (set == 0) { since = now - 1e-6; set = 1; }
        }

        public static string Num(float v, string format = "0.#") => v.ToString(format, CultureInfo.InvariantCulture);
    }

    // ═══ TargetScore ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary><c>TargetScore</c> — Σ of the zone <c>Score</c> of the subject's men's shots on a scoring face (a miss or an off-face strike adds 0); default target 50 (five tens). No hit yet ⇒ Value 0, Score 0.</summary>
    public static class TargetScoreBehavior
    {
        public const string Kind = BehaviorNames.TargetScore;
        public const float DefaultTarget = 50f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TargetScoreBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.TargetScore)]
        public static void Resolve(in TargetScoreParamsJsonDto authored, ref TargetScoreBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568 — its components land at the merge; it begins next tick
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            int hits = 0;
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                int sum = 0;
                for (int i = 0; i < shots.Length; i++) if (shots[i].OnFace) { sum += shots[i].Score; hits++; }
                s.Target = b.Target; s.Value = sum;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, hits, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, $"{sum} points with {hits} hit(s)", f.Now);
            }
            ObjectiveRules.WriteScore(ref s);
            if (b.ShownN == 0) s.Score = 0f;   // nothing hit yet is not a pass
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.TargetScore, Params = typeof(TargetScoreParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.TargetScore, Curated = true, Group = "Library/Objectives", ParamsType = typeof(TargetScoreBlackboard))]
        public static BTreeBuilder<TargetScoreBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<TargetScoreBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    // ═══ Dispersion ═════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// <c>Dispersion</c> — the EXTREME SPREAD of the subject's men's hits on ONE face (the largest centre-to-centre distance, the range's convention, T-85): the authored <c>face</c>, else the face of the first hit. <c>unit</c> <c>"mm"</c> (default) or <c>"moa"</c> (by the horizontal range from the shot's start to the face).
    /// LOWER is better: Score 1 while Value ≤ Target, else Target / Value; default target 50 mm (2 MOA). Fewer than two hits ⇒ no group: Value 0, Score 0.
    /// </summary>
    public static class DispersionBehavior
    {
        public const string Kind = BehaviorNames.Dispersion;
        public const float DefaultTargetMm = 50f, DefaultTargetMoa = 2f;
        /// <summary>One minute of angle at 1 m: 1 / 3437.75 rad → 0.29089 mm per metre.</summary>
        public const float MmPerMoaPerMetre = 0.290888f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public byte Moa; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct DispersionBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.Dispersion)]
        public static void Resolve(in DispersionParamsJsonDto authored, ref DispersionBlackboard bb, EntityRepository world, Entity self)
        {
            bool moa = string.Equals(authored.Unit, "moa", StringComparison.OrdinalIgnoreCase);
            bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Moa = (byte)(moa ? 1 : 0),
                                   Target = authored.Target ?? (moa ? DefaultTargetMoa : DefaultTargetMm), ShownValue = float.NaN };
        }

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            int n = 0;
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                float mm = MarksmanshipEvidence.ExtremeSpreadMm(shots, b.Face.Resolve(world), out n, out var face);
                float v = mm;
                if (b.Moa != 0 && n >= 2) v = mm / (MmPerMoaPerMetre * Math.Max(RangeOf(world, shots, face), 1f));
                s.Target = b.Target; s.Value = n >= 2 ? v : 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, n, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, n >= 2 ? $"group {MarksmanshipHost.Num(s.Value, b.Moa != 0 ? "0.00" : "0.#")} {(b.Moa != 0 ? "MOA" : "mm")} over {n} hits" : $"{n} hit(s): no group yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.ShownN < 2) s.Score = 0f;   // no group is not a pass
            return NodeStatus.Running;
        }

        /// <summary>The horizontal range (m) from the first on-face hit's start to <paramref name="face"/>.</summary>
        private static float RangeOf(EntityRepository world, ReadOnlySpan<MarksmanshipEvidence.Shot> shots, Entity face)
        {
            if (face.IsNull || !world.IsAlive(face) || !world.HasComponent<SimTransform>(face)) return 0f;
            var at = world.GetComponentRO<SimTransform>(face).Position;
            for (int i = 0; i < shots.Length; i++)
                if (shots[i].OnFace && shots[i].Target == face)
                {
                    float dx = at.X - shots[i].Start.X, dy = at.Y - shots[i].Start.Y;
                    return MathF.Sqrt(dx * dx + dy * dy);
                }
            return 0f;
        }

        [Behavior(BehaviorNames.Dispersion, Params = typeof(DispersionParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.Dispersion, Curated = true, Group = "Library/Objectives", ParamsType = typeof(DispersionBlackboard))]
        public static BTreeBuilder<DispersionBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<DispersionBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    // ═══ MissBias ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// <c>MissBias</c> — the mean point of impact of the subject's men's hits from the face's centre along ONE axis (<c>axis</c> <c>"right"</c> or <c>"up"</c>), signed mm (an indicator holds one value). Score 1 while |Value| ≤ Target (default 25 mm), else Target / |Value|.
    /// No hit yet ⇒ Value 0, Score 0.
    /// </summary>
    public static class MissBiasBehavior
    {
        public const string Kind = BehaviorNames.MissBias;
        public const float DefaultTarget = 25f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public byte Up; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MissBiasBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.MissBias)]
        public static void Resolve(in MissBiasParamsJsonDto authored, ref MissBiasBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTarget,
                                      Up = (byte)(string.Equals(authored.Axis, "up", StringComparison.OrdinalIgnoreCase) ? 1 : 0), ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                int n = 0; float sum = 0f;
                for (int i = 0; i < shots.Length; i++) if (shots[i].OnFace) { sum += b.Up != 0 ? shots[i].FaceY : shots[i].FaceX; n++; }
                s.Target = b.Target; s.Value = n > 0 ? sum / n : 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, n, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, n > 0 ? $"{MarksmanshipHost.Num(s.Value)} mm {(b.Up != 0 ? "up" : "right")} over {n} hit(s)" : "no hit yet", f.Now);
            }
            // the value is SIGNED: the score is the size of the bias against the tolerance (the ONE lower-is-better formula over |Value|)
            var magnitude = s; magnitude.Value = Math.Abs(s.Value);
            ObjectiveRules.WriteScore(ref magnitude, lowerIsBetter: true);
            s.Score = b.ShownN == 0 ? 0f : magnitude.Score;   // no hit is not a pass
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.MissBias, Params = typeof(MissBiasParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.MissBias, Curated = true, Group = "Library/Objectives", ParamsType = typeof(MissBiasBlackboard))]
        public static BTreeBuilder<MissBiasBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<MissBiasBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    // ═══ ReactionTime ═══════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary><c>ReactionTime</c> — the mean REACTION TIME (s) of the subject's men's shots at pop-up targets that were up (the records that carry one, ≥ 0). LOWER is better; default target 2 s. No such shot yet ⇒ Value 0, Score 0.</summary>
    public static class ReactionTimeBehavior
    {
        public const string Kind = BehaviorNames.ReactionTime;
        public const float DefaultTarget = 2f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct ReactionTimeBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.ReactionTime)]
        public static void Resolve(in ReactionTimeParamsJsonDto authored, ref ReactionTimeBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                int n = 0; float sum = 0f;
                for (int i = 0; i < shots.Length; i++) if (shots[i].ReactionTime >= 0f) { sum += shots[i].ReactionTime; n++; }
                s.Target = b.Target; s.Value = n > 0 ? sum / n : 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, n, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, n > 0 ? $"{MarksmanshipHost.Num(s.Value, "0.00")} s over {n} exposure(s)" : "no exposure shot yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.ShownN == 0) s.Score = 0f;   // nothing reacted to yet is not a pass
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.ReactionTime, Params = typeof(ReactionTimeParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.ReactionTime, Curated = true, Group = "Library/Objectives", ParamsType = typeof(ReactionTimeBlackboard))]
        public static BTreeBuilder<ReactionTimeBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<ReactionTimeBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    // ═══ RoundsFired ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// <c>RoundsFired</c> — how many rounds the subject's men fired at (or that struck) a scoring face since the measure began: the NUMBER of their shot records, hit or miss (CH-3a; the "rounds" indicator of M-1 / M-2).
    /// ⚠ Counted from the records, not <c>WeaponFireIntent</c>: a trainee's rifle is a weapon he CARRIES (training §22), so the shooter of an intent is that weapon, not his man. Higher is better against <c>target</c> (default 1): a step ends when it has
    /// fired its rounds (a <c>Trigger</c> on this score). Nothing fired yet ⇒ Value 0, Score 0.
    /// </summary>
    public static class RoundsFiredBehavior
    {
        public const string Kind = BehaviorNames.RoundsFired;
        public const float DefaultTarget = 1f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RoundsFiredBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.RoundsFired)]
        public static void Resolve(in RoundsFiredParamsJsonDto authored, ref RoundsFiredBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                s.Target = b.Target; s.Value = shots.Length;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, shots.Length, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, $"{shots.Length} round(s) of {MarksmanshipHost.Num(b.Target, "0")}", f.Now);
            }
            ObjectiveRules.WriteScore(ref s);
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.RoundsFired, Params = typeof(RoundsFiredParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.RoundsFired, Curated = true, Group = "Library/Objectives", ParamsType = typeof(RoundsFiredBlackboard))]
        public static BTreeBuilder<RoundsFiredBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<RoundsFiredBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    // ═══ Hits ════════════════════════════════════════════════════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// <c>Hits</c> — how many of the subject's men's rounds STRUCK a scoring face since the measure began: the shot records that are ON the face (CH-2; the "hits" indicator of M-4 / M-6; the records-based twin of <c>RoundsFired</c>).
    /// ⚠ Counted from the records, not <c>WeaponFireIntent</c>: a trainee's rifle is a weapon he CARRIES (training §22), so the shooter of an intent is that weapon, not his man. Higher is better against <c>target</c> (default 1): a step ends when it has
    /// fired its rounds (a <c>Trigger</c> on this score). Nothing fired yet ⇒ Value 0, Score 0.
    /// </summary>
    public static class HitsBehavior
    {
        public const string Kind = BehaviorNames.Hits;
        public const float DefaultTarget = 1f;

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HitsBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.Hits)]
        public static void Resolve(in HitsParamsJsonDto authored, ref HitsBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTarget, ShownValue = float.NaN };

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self);
                int hits = 0;
                for (int i = 0; i < shots.Length; i++) if (shots[i].OnFace) hits++;
                s.Target = b.Target; s.Value = hits;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, hits, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, $"{hits} hit(s) of {MarksmanshipHost.Num(b.Target, "0")}", f.Now);
            }
            ObjectiveRules.WriteScore(ref s);
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.Hits, Params = typeof(HitsParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.Hits, Curated = true, Group = "Library/Objectives", ParamsType = typeof(HitsBlackboard))]
        public static BTreeBuilder<HitsBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<HitsBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
    // ═══ Steadiness ═══════════════════════════════════════════════════════════════════

    /// <summary>
    /// ⭐ P-6 (CE-4813; marksmanship design §21 P6-2) — <c>Steadiness</c>: the MEAN steadiness (mil — the rifle device's aim spread over the last second, copied into each record at the shot) of the subject's men's CLOSED shots,
    /// optionally on ONE <c>face</c> and in ONE <c>stance</c> (the record's <c>Stance</c>, written at the shot). LOWER is better: Score 1 while Value ≤ Target, else Target / Value; default target 2 mil. No closed shot yet ⇒ Value 0, Score 0 (nothing measured is never a pass).
    /// </summary>
    public static class SteadinessBehavior
    {
        public const string Kind = BehaviorNames.Steadiness;
        public const float DefaultTargetMil = 2f;

        /// <summary><c>standing</c> → 0 · <c>crouched</c> / <c>kneeling</c> → 1 · <c>prone</c> → 2 (<c>StanceId</c>); null / unknown → −1 (every stance).</summary>
        public static int StanceFilter(string? stance) => stance?.ToLowerInvariant() switch { "standing" => 0, "crouched" or "kneeling" => 1, "prone" => 2, _ => -1 };

        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public EntityRef Face; public int Last; public float Target; public int Stance; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SteadinessBlackboard { public Block Block; }

        [BehaviorResolver(BehaviorNames.Steadiness)]
        public static void Resolve(in SteadinessParamsJsonDto authored, ref SteadinessBlackboard bb, EntityRepository world, Entity self)
            => bb.Block = new Block { Common = ObjectiveCommonBlock.From(in authored.Common), Face = authored.Face.Ref, Last = authored.Last ?? 0, Target = authored.Target ?? DefaultTargetMil, Stance = StanceFilter(authored.Stance), ShownValue = float.NaN };

        /// <summary>The mean steadiness of the CLOSED shots among <paramref name="shots"/> (0 when none); <paramref name="n"/> counts them.</summary>
        public static float MeanOf(ReadOnlySpan<MarksmanshipEvidence.Shot> shots, out int n)
        {
            n = 0; double sum = 0d;
            for (int i = 0; i < shots.Length; i++) if (shots[i].Open == 0) { sum += shots[i].Steadiness; n++; }
            return n == 0 ? 0f : (float)(sum / n);
        }

        [SharedAiAction]
        public static NodeStatus Tick(ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, Kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var shots = MarksmanshipEvidence.Collect(world, b.Common.Subject.Resolve(world), b.Since, b.Last, b.Face.Resolve(world), self, b.Stance);
                s.Value = MeanOf(shots, out int n);
                s.Target = b.Target;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, n, in s))
                    ObjectiveHost.Settle(ref s, Kind, ObjectiveState.Active, n > 0 ? $"steadiness {MarksmanshipHost.Num(s.Value, "0.00")} mil over {n} shot(s)" : "no shot yet", f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: true);
            if (b.ShownN == 0) s.Score = 0f;   // nothing measured is not a pass
            return NodeStatus.Running;
        }

        [Behavior(BehaviorNames.Steadiness, Params = typeof(SteadinessParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.Steadiness, Curated = true, Group = "Library/Objectives", ParamsType = typeof(SteadinessBlackboard))]
        public static BTreeBuilder<SteadinessBlackboard, BTreeContext> BuildTree()
            => new BTreeBuilder<SteadinessBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
