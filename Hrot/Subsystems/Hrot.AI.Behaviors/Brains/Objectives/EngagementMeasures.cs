using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fbt;
using Fbt.Compiler;
using Fbt.Kernel;
using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.ScenarioRules;
using Hrot.Map.Definitions.Behavior;

namespace Hrot.AI.Behaviors.Brains.Objectives
{
    /// <summary>The ENGAGEMENT indicators: the seven of marksmanship §23 EE-3, and ⭐ FC-S1's two fire-control ones (<see cref="TrackingError"/>, <see cref="BurstDiscipline"/> — the same evidence pass, <see cref="FireControlEvidence"/>).</summary>
    public enum EngagementIndicator : byte { HitsPerEnemy, FirstRoundHitRatio, TimeToFirstHit, RoundsPerDown, TorsoHeadShare, NoShootHits, ExposureTime, TrackingError, BurstDiscipline, ExposureUsed }

    /// <summary>
    /// ⭐⭐ FC-10 (CE-4824; docs/designs/training/DESIGN_Fire_Control_Training.md §3) — what a FIRE-CONTROL device adds to <see cref="EngagementEvidence"/>: built ON it, not beside it — the same pass over the same rows and records (nothing is read twice), the accumulators for the bursts (FC-7: derived from the records, never
    /// recorded) and the tracking error (FC-8: the rows' <c>Track</c> rings) live in its <see cref="EngagementEvidence.Stats"/>. This class owns the constants and the readers of those numbers.
    /// </summary>
    public static class FireControlEvidence
    {
        /// <summary>FC-7 — rounds of one weapon at one figure less than this many seconds apart are one burst (an authored constant).</summary>
        public const double BurstGapSeconds = FireControlRules.BurstGapSeconds;   // ⭐ CE-4825 F7-3 — the ONE copy lives in Fdp.Toolkits Combat (the debrief calls it too)

        /// <summary>Computes the evidence — <see cref="EngagementEvidence.Compute"/>'s one pass, which carries the fire-control numbers too.</summary>
        public static EngagementEvidence.Stats Compute(EntityRepository world, Entity subject, double since, Entity measure, double now) => EngagementEvidence.Compute(world, subject, since, measure, now);

        /// <summary>Is <paramref name="b"/> the weapon <paramref name="a"/> fired from (the entity, or — a copy that did not resolve — the same origin network id)?</summary>
        internal static bool SameWeapon(in MarksmanshipEvidence.Shot a, in MarksmanshipEvidence.Shot b) => FireControlRules.SameWeapon(a.Shooter, a.ShooterNet, b.Shooter, b.ShooterNet);
    }

    /// <summary>
    /// ⭐⭐ E-2 (CE-4809; docs/designs/training/DESIGN_Marksmanship_Training.md §23 EE-3 / EE-4) — THE ONE READER of the engagement: from the shot records at FIGURES (<see cref="MarksmanshipEvidence.Collect"/>, the subject's men's rounds, the measure's own
    /// episode only), the lane's figures (<see cref="Engagement.Figures(EntityRepository, int, Entity, List{Entity}, bool)"/>, the men who are down included) and when each was first seen (<see cref="FigureExposure"/>) it computes every number the seven indicators show,
    /// in one pass, so no indicator re-derives another's. ENEMIES = the lane's figures that are not no-shoot (<see cref="Engagement.IsNoShoot"/>), not the subject's own men, and not of the subject's side; CIVILIANS = the no-shoot ones. "DOWN" = no longer a fighter
    /// (<c>Injury</c> incapacitated or dead — EE-4), its time <c>Health.StateSince</c>. Only records that are DECIDED (a hit, or a closed miss) count: a round still in the air is not yet a hit or a miss.
    /// <para>An indicator with nothing to average is <c>null</c> — never 0 ("no enemy fell" is not "no rounds per down"). ⭐ 0 B per steady tick: thread-static scratch, no LINQ.</para>
    /// </summary>
    public static class EngagementEvidence
    {
        /// <summary>Everything one pass found.</summary>
        public struct Stats
        {
            public int Enemies, EnemiesFiredAt, FirstRoundHits, EnemyHits, HeadTorsoHits, EnemiesHit, EnemiesDown, RoundsAtDownEnemies, EnemiesSeen, CivilianHits;
            public double TimeToFirstHitSum; public int TimeToFirstHitN; public double ExposureSum;
            /// <summary>⭐ FC-7 / FC-8 (CE-4824) — the bursts fired at the enemies and the rounds in them; the tracking samples (mrad) of the enemies' rows' rings and their count.</summary>
            public int Bursts, BurstRounds, TrackN; public double TrackSumMrad;
            /// <summary>⭐ FC-6 — the closed exposure windows of the enemies and the sum of the share of each used (hit time − start) ÷ length; no hit = 1.</summary>
            public int WindowsN; public double WindowUsedSum;
            /// <summary>The first no-shoot figure a round hit — his row's NAME (it names the man in the verdict; the man may be gone).</summary>
            public bool HasCivilianHit; public FixedString32 FirstCivilianName;

            public readonly float? HitsPerEnemy => Enemies > 0 ? (float)EnemyHits / Enemies : null;
            public readonly float? FirstRoundHitRatio => EnemiesFiredAt > 0 ? (float)FirstRoundHits / EnemiesFiredAt : null;
            public readonly float? TimeToFirstHit => TimeToFirstHitN > 0 ? (float)(TimeToFirstHitSum / TimeToFirstHitN) : null;
            public readonly float? RoundsPerDown => EnemiesDown > 0 ? (float)RoundsAtDownEnemies / EnemiesDown : null;
            public readonly float? TorsoHeadShare => EnemyHits > 0 ? (float)HeadTorsoHits / EnemyHits : null;
            public readonly float NoShootHits => CivilianHits;
            public readonly float? ExposureTime => EnemiesSeen > 0 ? (float)(ExposureSum / EnemiesSeen) : null;
            public readonly float? TrackingError => TrackN > 0 ? (float)(TrackSumMrad / TrackN) : null;
            public readonly float? ExposureUsed => WindowsN > 0 ? (float)(WindowUsedSum / WindowsN) : null;
            public readonly float? BurstDiscipline => Bursts > 0 ? (float)BurstRounds / Bursts : null;

            /// <summary>The indicator's value (null = nothing measured) and how many things it is over.</summary>
            public readonly float? Of(EngagementIndicator i, out int n)
            {
                switch (i)
                {
                    case EngagementIndicator.HitsPerEnemy: n = Enemies; return HitsPerEnemy;
                    case EngagementIndicator.FirstRoundHitRatio: n = EnemiesFiredAt; return FirstRoundHitRatio;
                    case EngagementIndicator.TimeToFirstHit: n = TimeToFirstHitN; return TimeToFirstHit;
                    case EngagementIndicator.RoundsPerDown: n = EnemiesDown; return RoundsPerDown;
                    case EngagementIndicator.TorsoHeadShare: n = EnemyHits; return TorsoHeadShare;
                    case EngagementIndicator.NoShootHits: n = CivilianHits; return NoShootHits;
                    case EngagementIndicator.TrackingError: n = TrackN; return TrackingError;
                    case EngagementIndicator.BurstDiscipline: n = Bursts; return BurstDiscipline;
                    case EngagementIndicator.ExposureUsed: n = WindowsN; return ExposureUsed;
                    default: n = EnemiesSeen; return ExposureTime;
                }
            }
        }

        [ThreadStatic] private static EntityRepository? t_world;
        [ThreadStatic] private static EntityQuery? t_rows;

        /// <summary>
        /// Computes the indicators for <paramref name="subject"/>'s men from <paramref name="since"/> to <paramref name="now"/>; <paramref name="measure"/> (the measure's own entity) scopes it to its episode's lane. ⭐ §24 EO-6 / EO-7: reads ONLY the
        /// <see cref="EngagementFigure"/> rows of the lane and the <see cref="AimedShot"/> records (counted by <c>Target</c> == the row's figure) — nothing from the live man, so the numbers are the same after the course's stop has removed the figures.
        /// </summary>
        /// <summary>Is the record at this row's figure: the same entity, or — a COPY whose figure did not resolve on the brain — the same ORIGIN network id (§25 BR-4). Two null entities never match.</summary>
        private static bool OfFigure(in MarksmanshipEvidence.Shot s, Entity figure, int figureNet)
            => Fdp.Toolkit.Combat.EngagementFigure.Names(s.Target, s.TargetNet, figure, figureNet);   // ⭐ CE-6514 — the ONE rule, shared with the debrief cards

        public static Stats Compute(EntityRepository world, Entity subject, double since, Entity measure, double now)
        {
            var st = new Stats();
            if (!world.IsComponentTypeRegistered<EngagementFigure>()) return st;
            var shots = MarksmanshipEvidence.Collect(world, subject, since, 0, Entity.Null, measure);   // the records (its scratch is valid until the next Collect on this thread)
            bool tagged = !measure.IsNull && world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(measure);
            int site = tagged ? world.GetComponentRO<EpisodeTag>(measure).SiteNetworkId : 0;
            EpisodeId episode = tagged ? world.GetComponentRO<EpisodeTag>(measure).EpisodeId : EpisodeId.Empty;   // ⭐ §25 BR-7 — the measure's own RUN: a second course on the same site does not count the first one's rows
            if (!ReferenceEquals(world, t_world) || t_rows is null) { t_world = world; t_rows = world.Query().With<EngagementFigure>().Build(); }
            foreach (var rowEntity in t_rows)
            {
                ref readonly var row = ref world.GetComponentRO<EngagementFigure>(rowEntity);
                if (site != 0 && row.Site != site) continue;
                if (tagged && episode != EpisodeId.Empty && row.Episode != episode) continue;   // BR-7: only the rows of this run (a measure with no run — a plain scenario — takes the lane's)
                var f = row.Figure;
                if (row.NoShoot != 0)
                {
                    for (int i = 0; i < shots.Length; i++)
                        if (OfFigure(in shots[i], f, row.FigureNet) && shots[i].Outcome == AimedShotOutcome.Hit) { st.CivilianHits++; if (!st.HasCivilianHit) { st.HasCivilianHit = true; st.FirstCivilianName = row.Name; } }
                    continue;
                }
                st.Enemies++;
                int rounds = 0, hits = 0; bool first = true; bool firstHit = false; double firstHitAt = double.NaN; int lastShot = -1;
                for (int i = 0; i < shots.Length; i++)
                {
                    ref readonly var r = ref shots[i];
                    if (!OfFigure(in r, f, row.FigureNet) || r.Outcome == AimedShotOutcome.Pending) continue;
                    rounds++;
                    // ⭐ FC-7 — a BURST: this round of the same weapon follows the previous round at this figure by less than the gap (the records are oldest first)
                    if (lastShot < 0 || FireControlRules.OpensBurst(shots[lastShot].FiredAt, r.FiredAt, FireControlEvidence.SameWeapon(in shots[lastShot], in r))) st.Bursts++;
                    st.BurstRounds++; lastShot = i;
                    bool hit = r.Outcome == AimedShotOutcome.Hit;
                    if (first) { first = false; firstHit = hit; }
                    if (!hit) continue;
                    hits++;
                    if (double.IsNaN(firstHitAt)) firstHitAt = r.FiredAt;
                    if (r.Zone is 0 or 1) st.HeadTorsoHits++;
                }
                for (int w = 0; w < row.ExposureCount; w++)   // ⭐ FC-6 — each CLOSED window: how much of it was used before the first hit in it (an open one is not judged: its length is not yet known)
                {
                    var win = row.ExposureAt(w);
                    if (win.To.Seconds < 0d) continue;
                    double from = win.From, to = win.To, hitAt = double.NaN;
                    for (int i = 0; i < shots.Length && double.IsNaN(hitAt); i++)
                        if (OfFigure(in shots[i], f, row.FigureNet) && shots[i].Outcome == AimedShotOutcome.Hit && shots[i].FiredAt >= from && shots[i].FiredAt <= to) hitAt = shots[i].FiredAt;
                    st.WindowsN++; st.WindowUsedSum += FireControlRules.WindowUsed(from, to, hitAt);
                }
                for (int k = 0, n = row.TrackCount; k < n; k++) { st.TrackSumMrad += row.TrackAt(k).Mrad10 / 10.0; st.TrackN++; }   // ⭐ FC-8 — the row's ring: the tracking error while the trigger was held on him
                if (rounds > 0) { st.EnemiesFiredAt++; if (firstHit) st.FirstRoundHits++; }
                st.EnemyHits += hits;
                if (hits > 0) st.EnemiesHit++;
                if (row.Down) { st.EnemiesDown++; st.RoundsAtDownEnemies += rounds; }
                if (row.Seen)
                {
                    double seen = row.FirstSeenAt;
                    if (hits > 0) { st.TimeToFirstHitSum += Math.Max(0d, firstHitAt - seen); st.TimeToFirstHitN++; }
                    double end = row.Down ? row.DownAt : now;
                    st.ExposureSum += Math.Max(0d, end - seen); st.EnemiesSeen++;
                }
            }
            return st;
        }
    }

    /// <summary>The ONE tick of every engagement indicator: the kinds differ in WHICH number they show, their default target and their direction, nothing else.</summary>
    public static class EngagementHost
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct Block
        {
            public ObjectiveCommonBlock Common; public ObjectiveRun Run;
            public float Target; public double Since; public byte SinceSet; public float ShownValue; public int ShownN;
        }

        public static Block From(in ObjectiveCommon common, float? target, float defaultTarget)
            => new() { Common = ObjectiveCommonBlock.From(in common), Target = target ?? defaultTarget, ShownValue = float.NaN };

        public static NodeStatus Run(string kind, EngagementIndicator which, bool lowerIsBetter, ref Block b, Entity self, EntityRepository world)
        {
            var f = ObjectiveHost.Enter(world, self, kind, ObjectiveRole.Measure, in b.Common, ref b.Run);
            if (!f.Ready) return NodeStatus.Running;   // ⭐ CE-4568
            if (f.Reset) b.ShownValue = float.NaN;
            ref var s = ref world.GetComponentRW<ObjectiveStatus>(self);
            if (f.Evaluate)
            {
                MarksmanshipHost.Since(ref b.Since, ref b.SinceSet, f.Now, f.Reset);
                var st = EngagementEvidence.Compute(world, b.Common.Subject.Resolve(world), b.Since, self, f.Now);
                float? v = st.Of(which, out int n);
                s.Target = b.Target; s.Value = v ?? 0f;
                if (MeasureHost.Changed(ref b.ShownValue, ref b.ShownN, s.Value, n, in s))
                    ObjectiveHost.Settle(ref s, kind, ObjectiveState.Active, Reason(which, in st, v, n, world), f.Now);
            }
            ObjectiveRules.WriteScore(ref s, lowerIsBetter: lowerIsBetter);
            if (which != EngagementIndicator.NoShootHits && b.ShownN == 0) s.Score = 0f;   // nothing measured is not a pass (a count of no-shoot hits is: none hit is its pass)
            return NodeStatus.Running;
        }

        private static string Reason(EngagementIndicator which, in EngagementEvidence.Stats st, float? v, int n, EntityRepository world)
        {
            string N(float x, string fmt) => MarksmanshipHost.Num(x, fmt);
            switch (which)
            {
                case EngagementIndicator.HitsPerEnemy: return v is { } a ? $"{N(a, "0.##")} hit(s) per enemy ({st.EnemyHits} on {n})" : "no enemy yet";
                case EngagementIndicator.FirstRoundHitRatio: return v is { } b ? $"first round hit {st.FirstRoundHits} of {n} enemies fired at" : "no enemy fired at yet";
                case EngagementIndicator.TimeToFirstHit: return v is { } c ? $"{N(c, "0.##")} s from seen to first hit (mean over {n})" : "no enemy hit yet";
                case EngagementIndicator.RoundsPerDown: return v is { } d ? $"{N(d, "0.##")} round(s) per enemy down ({n} down)" : "no enemy down yet";
                case EngagementIndicator.TorsoHeadShare: return v is { } e ? $"{st.HeadTorsoHits} of {n} hit(s) in the head or torso" : "no hit on an enemy yet";
                case EngagementIndicator.NoShootHits:
                    if (st.CivilianHits == 0) return "no no-shoot figure hit";
                    string who = st.HasCivilianHit && st.FirstCivilianName.ToString() is { Length: > 0 } nm ? nm : "a no-shoot figure";
                    return $"{st.CivilianHits} no-shoot hit(s): {who}";
                case EngagementIndicator.TrackingError: return v is { } t ? $"{N(t, "0.#")} mrad mean tracking error ({n} samples while the weapon was laid on him)" : "no tracking sampled yet";
                case EngagementIndicator.ExposureUsed: return v is { } eu ? $"{N(eu, "0.##")} of an exposure window used before the hit (mean over {n} closed windows)" : "no exposure window closed yet";
                case EngagementIndicator.BurstDiscipline: return v is { } bd ? $"{N(bd, "0.##")} round(s) per burst ({n} bursts)" : "no burst fired yet";
                default: return v is { } g ? $"{N(g, "0.##")} s exposed (mean over {n}; from first seen to down or the run's end)" : "no enemy seen yet";
            }
        }
    }

    // ═══ the seven kinds (each: its blackboard, resolver, tick and tree — one line of logic) ═════════════════════════════════════════════

    public static class HitsPerEnemyBehavior
    {
        public const string Kind = BehaviorNames.HitsPerEnemy;
        [StructLayout(LayoutKind.Sequential)] public struct HitsPerEnemyBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.HitsPerEnemy)] public static void Resolve(in HitsPerEnemyParamsJsonDto a, ref HitsPerEnemyBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 1f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.HitsPerEnemy, false, ref b, self, world);
        [Behavior(BehaviorNames.HitsPerEnemy, Params = typeof(HitsPerEnemyParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.HitsPerEnemy, Curated = true, Group = "Library/Objectives", ParamsType = typeof(HitsPerEnemyBlackboard))]
        public static BTreeBuilder<HitsPerEnemyBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<HitsPerEnemyBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class FirstRoundHitRatioBehavior
    {
        public const string Kind = BehaviorNames.FirstRoundHitRatio;
        [StructLayout(LayoutKind.Sequential)] public struct FirstRoundHitRatioBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.FirstRoundHitRatio)] public static void Resolve(in FirstRoundHitRatioParamsJsonDto a, ref FirstRoundHitRatioBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 0.5f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.FirstRoundHitRatio, false, ref b, self, world);
        [Behavior(BehaviorNames.FirstRoundHitRatio, Params = typeof(FirstRoundHitRatioParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.FirstRoundHitRatio, Curated = true, Group = "Library/Objectives", ParamsType = typeof(FirstRoundHitRatioBlackboard))]
        public static BTreeBuilder<FirstRoundHitRatioBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<FirstRoundHitRatioBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class TimeToFirstHitBehavior
    {
        public const string Kind = BehaviorNames.TimeToFirstHit;
        [StructLayout(LayoutKind.Sequential)] public struct TimeToFirstHitBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.TimeToFirstHit)] public static void Resolve(in TimeToFirstHitParamsJsonDto a, ref TimeToFirstHitBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 3f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.TimeToFirstHit, true, ref b, self, world);
        [Behavior(BehaviorNames.TimeToFirstHit, Params = typeof(TimeToFirstHitParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.TimeToFirstHit, Curated = true, Group = "Library/Objectives", ParamsType = typeof(TimeToFirstHitBlackboard))]
        public static BTreeBuilder<TimeToFirstHitBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<TimeToFirstHitBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class RoundsPerDownBehavior
    {
        public const string Kind = BehaviorNames.RoundsPerDown;
        [StructLayout(LayoutKind.Sequential)] public struct RoundsPerDownBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.RoundsPerDown)] public static void Resolve(in RoundsPerDownParamsJsonDto a, ref RoundsPerDownBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 3f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.RoundsPerDown, true, ref b, self, world);
        [Behavior(BehaviorNames.RoundsPerDown, Params = typeof(RoundsPerDownParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.RoundsPerDown, Curated = true, Group = "Library/Objectives", ParamsType = typeof(RoundsPerDownBlackboard))]
        public static BTreeBuilder<RoundsPerDownBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<RoundsPerDownBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class TorsoHeadShareBehavior
    {
        public const string Kind = BehaviorNames.TorsoHeadShare;
        [StructLayout(LayoutKind.Sequential)] public struct TorsoHeadShareBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.TorsoHeadShare)] public static void Resolve(in TorsoHeadShareParamsJsonDto a, ref TorsoHeadShareBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 0.7f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.TorsoHeadShare, false, ref b, self, world);
        [Behavior(BehaviorNames.TorsoHeadShare, Params = typeof(TorsoHeadShareParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.TorsoHeadShare, Curated = true, Group = "Library/Objectives", ParamsType = typeof(TorsoHeadShareBlackboard))]
        public static BTreeBuilder<TorsoHeadShareBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<TorsoHeadShareBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class NoShootHitsBehavior
    {
        public const string Kind = BehaviorNames.NoShootHits;
        [StructLayout(LayoutKind.Sequential)] public struct NoShootHitsBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.NoShootHits)] public static void Resolve(in NoShootHitsParamsJsonDto a, ref NoShootHitsBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 0f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.NoShootHits, true, ref b, self, world);
        [Behavior(BehaviorNames.NoShootHits, Params = typeof(NoShootHitsParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.NoShootHits, Curated = true, Group = "Library/Objectives", ParamsType = typeof(NoShootHitsBlackboard))]
        public static BTreeBuilder<NoShootHitsBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<NoShootHitsBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class ExposureTimeBehavior
    {
        public const string Kind = BehaviorNames.ExposureTime;
        [StructLayout(LayoutKind.Sequential)] public struct ExposureTimeBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.ExposureTime)] public static void Resolve(in ExposureTimeParamsJsonDto a, ref ExposureTimeBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 8f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.ExposureTime, true, ref b, self, world);
        [Behavior(BehaviorNames.ExposureTime, Params = typeof(ExposureTimeParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.ExposureTime, Curated = true, Group = "Library/Objectives", ParamsType = typeof(ExposureTimeBlackboard))]
        public static BTreeBuilder<ExposureTimeBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<ExposureTimeBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class TrackingErrorBehavior
    {
        public const string Kind = BehaviorNames.TrackingError;
        [StructLayout(LayoutKind.Sequential)] public struct TrackingErrorBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.TrackingError)] public static void Resolve(in TrackingErrorParamsJsonDto a, ref TrackingErrorBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 15f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.TrackingError, true, ref b, self, world);
        [Behavior(BehaviorNames.TrackingError, Params = typeof(TrackingErrorParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.TrackingError, Curated = true, Group = "Library/Objectives", ParamsType = typeof(TrackingErrorBlackboard))]
        public static BTreeBuilder<TrackingErrorBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<TrackingErrorBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class BurstDisciplineBehavior
    {
        public const string Kind = BehaviorNames.BurstDiscipline;
        [StructLayout(LayoutKind.Sequential)] public struct BurstDisciplineBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.BurstDiscipline)] public static void Resolve(in BurstDisciplineParamsJsonDto a, ref BurstDisciplineBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 5f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.BurstDiscipline, true, ref b, self, world);
        [Behavior(BehaviorNames.BurstDiscipline, Params = typeof(BurstDisciplineParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.BurstDiscipline, Curated = true, Group = "Library/Objectives", ParamsType = typeof(BurstDisciplineBlackboard))]
        public static BTreeBuilder<BurstDisciplineBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<BurstDisciplineBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }

    public static class ExposureUsedBehavior
    {
        public const string Kind = BehaviorNames.ExposureUsed;
        [StructLayout(LayoutKind.Sequential)] public struct ExposureUsedBlackboard { public EngagementHost.Block Block; }
        [BehaviorResolver(BehaviorNames.ExposureUsed)] public static void Resolve(in ExposureUsedParamsJsonDto a, ref ExposureUsedBlackboard bb, EntityRepository w, Entity self) => bb.Block = EngagementHost.From(in a.Common, a.Target, 0.5f);
        [SharedAiAction] public static NodeStatus Tick(ref EngagementHost.Block b, Entity self, EntityRepository world) => EngagementHost.Run(Kind, EngagementIndicator.ExposureUsed, true, ref b, self, world);
        [Behavior(BehaviorNames.ExposureUsed, Params = typeof(ExposureUsedParamsJsonDto), Categories = BehaviorCategory.Objective)]
        [BTreeDefinition(BehaviorNames.ExposureUsed, Curated = true, Group = "Library/Objectives", ParamsType = typeof(ExposureUsedBlackboard))]
        public static BTreeBuilder<ExposureUsedBlackboard, BTreeContext> BuildTree() => new BTreeBuilder<ExposureUsedBlackboard, BTreeContext>().Action(bb => bb.Block, Tick);
    }
}
