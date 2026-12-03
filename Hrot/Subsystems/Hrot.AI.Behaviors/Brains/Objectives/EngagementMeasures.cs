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
    /// <summary>The seven ENGAGEMENT indicators (marksmanship §23 EE-3).</summary>
    public enum EngagementIndicator : byte { HitsPerEnemy, FirstRoundHitRatio, TimeToFirstHit, RoundsPerDown, TorsoHeadShare, NoShootHits, ExposureTime }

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
            /// <summary>The first no-shoot figure a round hit (it names the man in the verdict); null when none.</summary>
            public Entity FirstCivilianHit;

            public readonly float? HitsPerEnemy => Enemies > 0 ? (float)EnemyHits / Enemies : null;
            public readonly float? FirstRoundHitRatio => EnemiesFiredAt > 0 ? (float)FirstRoundHits / EnemiesFiredAt : null;
            public readonly float? TimeToFirstHit => TimeToFirstHitN > 0 ? (float)(TimeToFirstHitSum / TimeToFirstHitN) : null;
            public readonly float? RoundsPerDown => EnemiesDown > 0 ? (float)RoundsAtDownEnemies / EnemiesDown : null;
            public readonly float? TorsoHeadShare => EnemyHits > 0 ? (float)HeadTorsoHits / EnemyHits : null;
            public readonly float NoShootHits => CivilianHits;
            public readonly float? ExposureTime => EnemiesSeen > 0 ? (float)(ExposureSum / EnemiesSeen) : null;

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
                    default: n = EnemiesSeen; return ExposureTime;
                }
            }
        }

        [ThreadStatic] private static List<Entity>? t_men;
        [ThreadStatic] private static List<Entity>? t_figures;

        /// <summary>Computes the indicators for <paramref name="subject"/>'s men from <paramref name="since"/> to <paramref name="now"/>; <paramref name="measure"/> (the measure's own entity) scopes it to its episode's lane.</summary>
        public static Stats Compute(EntityRepository world, Entity subject, double since, Entity measure, double now)
        {
            var st = new Stats();
            var men = t_men ??= new List<Entity>(); var figures = t_figures ??= new List<Entity>();
            men.Clear();
            ObjectiveCensus.MenOf(world, subject, men);
            var shots = MarksmanshipEvidence.Collect(world, subject, since, 0, Entity.Null, measure);   // the records (its scratch is valid until the next Collect on this thread)
            int site = !measure.IsNull && world.IsComponentTypeRegistered<EpisodeTag>() && world.HasComponent<EpisodeTag>(measure) ? world.GetComponentRO<EpisodeTag>(measure).SiteNetworkId : 0;
            Engagement.Figures(world, site, Entity.Null, figures, includeDown: true);
            bool haveSide = men.Count > 0 && TryForce(world, men[0], out var ownSide);
            ForceId own = default; if (haveSide) TryForce(world, men[0], out own);
            for (int k = 0; k < figures.Count; k++)
            {
                var f = figures[k];
                if (men.Contains(f) || world.HasComponent<Hrot.Common.TraineeOf>(f)) continue;   // his own side's men are not his targets
                if (Engagement.IsNoShoot(world, f))
                {
                    for (int i = 0; i < shots.Length; i++)
                        if (shots[i].Target == f && shots[i].Outcome == AimedShotOutcome.Hit) { st.CivilianHits++; if (st.FirstCivilianHit.IsNull) st.FirstCivilianHit = f; }
                    continue;
                }
                if (haveSide && TryForce(world, f, out var side) && side == own) continue;
                st.Enemies++;
                bool down = !Fdp.Toolkit.Combat.Injury.IsInTheFight(world, f);
                int rounds = 0, hits = 0; bool first = true; bool firstHit = false; double firstHitAt = double.NaN;
                for (int i = 0; i < shots.Length; i++)
                {
                    ref readonly var r = ref shots[i];
                    if (r.Target != f || r.Outcome == AimedShotOutcome.Pending) continue;
                    rounds++;
                    bool hit = r.Outcome == AimedShotOutcome.Hit;
                    if (first) { first = false; firstHit = hit; }
                    if (!hit) continue;
                    hits++;
                    if (double.IsNaN(firstHitAt)) firstHitAt = r.FiredAt;
                    if (r.Zone is 0 or 1) st.HeadTorsoHits++;
                }
                if (rounds > 0) { st.EnemiesFiredAt++; if (firstHit) st.FirstRoundHits++; }
                st.EnemyHits += hits;
                if (hits > 0) st.EnemiesHit++;
                if (down) { st.EnemiesDown++; st.RoundsAtDownEnemies += rounds; }
                if (world.IsComponentTypeRegistered<FigureExposure>() && world.HasComponent<FigureExposure>(f))
                {
                    double seen = world.GetComponentRO<FigureExposure>(f).FirstSeenAt;
                    if (hits > 0) { st.TimeToFirstHitSum += Math.Max(0d, firstHitAt - seen); st.TimeToFirstHitN++; }
                    double end = down ? world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(f).StateSince : now;
                    st.ExposureSum += Math.Max(0d, end - seen); st.EnemiesSeen++;
                }
            }
            men.Clear(); figures.Clear();
            return st;
        }

        private static bool TryForce(EntityRepository world, Entity e, out ForceId side)
        {
            side = default;
            if (!world.IsAlive(e) || !world.HasComponent<EntityInfo>(e)) return false;
            side = world.GetComponentRO<EntityInfo>(e).ForceId;
            return true;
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
                    string who = !st.FirstCivilianHit.IsNull && world.IsAlive(st.FirstCivilianHit) && world.HasComponent<EntityInfo>(st.FirstCivilianHit) ? world.GetComponentRO<EntityInfo>(st.FirstCivilianHit).Name.ToString() : "a no-shoot figure";
                    return $"{st.CivilianHits} no-shoot hit(s): {who}";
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
}
