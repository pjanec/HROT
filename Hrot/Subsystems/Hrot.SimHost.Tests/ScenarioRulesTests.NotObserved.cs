using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4744 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §44 L-1…L-3, TDR-10) — a step that ENDED BEFORE the trainee joined: an objective that BEGINS after its own deadline (read in COURSE time inside an
    /// episode) is <see cref="ObjectiveState.NotObserved"/> — final, scored NaN, never a fail, left out of every aggregate. Run these under <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c>.
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        private static void RegisterEpisodeTag(ObjWorld w) { if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>(); }

        /// <summary>B-1 — NotObserved is FINAL and its score is NaN (excluded). 🔴 Red-proof: <c>IsFinal</c> without it ⇒ red.</summary>
        [Fact]
        public void NotObserved_IsFinal_AndItsScoreIsNaN()
        {
            Assert.True(new ObjectiveStatus { State = ObjectiveState.NotObserved }.IsFinal);
            Assert.True(float.IsNaN(ObjectiveRules.Score(new ObjectiveStatus { State = ObjectiveState.NotObserved })));
            Assert.Equal(6, (int)ObjectiveState.NotObserved);
        }

        /// <summary>B-3 L-3 — an objective that BEGINS after its own deadline is NotObserved (not Failed), final, with its reason. 🔴 Red-proof: <c>BeginsAfterItsDeadline</c> returning false ⇒ it fails instead ⇒ red.</summary>
        [Fact]
        public void LateObjective_PastDeadline_BeginsNotObserved()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            w.Run(10);                                                     // the world is already 10 s old
            var o = w.Objective("ReachArea", $"{{{Common(w, squad, ",\"deadlineSeconds\":5")},\"area\":{Circle0}}}");
            w.Run(2);
            Assert.Equal(ObjectiveState.NotObserved, w.S(o).State);
            Assert.Contains("before he joined", w.S(o).Reason.ToString());
            Assert.True(w.S(o).IsFinal);
        }

        /// <summary>B-3 L-2 — inside an episode the deadline counts from the COURSE start: the same objective, begun at world time 10 in a course that began at 8, is still Active at course time 2 and FAILS at course time 5.
        /// 🔴 Red-proof: <c>CourseNow</c> = world time ⇒ NotObserved at once ⇒ red.</summary>
        [Fact]
        public void Episode_DeadlineCountsFromCourseStart()
        {
            var w = new ObjWorld(); RegisterEpisodeTag(w);
            var squad = OutsideSquad(w);
            w.Run(10);
            var o = w.Objective("ReachArea", $"{{{Common(w, squad, ",\"deadlineSeconds\":5")},\"area\":{Circle0}}}");
            w.Repo.AddComponent(o, new EpisodeTag { StartedAt = 8.0 });
            w.Run(1.5);
            Assert.Equal(ObjectiveState.Active, w.S(o).State);             // course time ~1.5 < 5
            Assert.Equal(13d, w.S(o).ExpectedAt, 3);                       // 8 + 5: the world moment the deadline falls on
            w.Run(4);
            Assert.Equal(ObjectiveState.Failed, w.S(o).State);             // course time ~5.5: begun in time, then the deadline passed
        }

        /// <summary>B-3 — a RESET objective is not NotObserved even when its deadline is behind: a reset is a deliberate restart, not a late start. 🔴 Red-proof: the <c>then == 0</c> guard dropped ⇒ red.</summary>
        [Fact]
        public void Reset_AfterDeadline_NotNotObserved()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var o = w.Objective("ReachArea", $"{{{Common(w, squad, ",\"deadlineSeconds\":3")},\"area\":{Circle0}}}");
            w.Run(5);
            Assert.Equal(ObjectiveState.Failed, w.S(o).State);
            Ctl(w, o, RuleRequest.Reset, 1); w.Run(2);
            Assert.NotEqual(ObjectiveState.NotObserved, w.S(o).State);
        }

        /// <summary>B-4 L-1 — a REQUIRED NotObserved child is neither a pass nor a fail for its parent: with the other required child Achieved the parent is Achieved (score 1), never Failed.
        /// 🔴 Red-proof: the aggregator treating it as a required Skipped ⇒ the parent FAILS ⇒ red.</summary>
        [Fact]
        public void RequiredNotObserved_NeitherPassNorFail()
        {
            var w = new ObjWorld();
            var man = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, man);
            var parent = w.Objective("WeightedMean", $"{{{Common(w, squad)}}}");
            w.Run(10);
            string p = $",\"parent\":{w.Net(parent)},\"required\":true";
            var late = w.Objective("ReachArea", $"{{{Common(w, squad, p + ",\"deadlineSeconds\":5")},\"area\":{Circle0}}}");
            var ok = w.Objective("ReachArea", $"{{{Common(w, squad, p)},\"area\":{Circle0}}}");
            w.Run(4);
            Assert.Equal(ObjectiveState.NotObserved, w.S(late).State);
            Assert.Equal(ObjectiveState.Achieved, w.S(ok).State);
            Assert.Equal(ObjectiveState.Achieved, w.S(parent).State);
            Assert.Equal(1f, w.S(parent).Score);
        }

        /// <summary>B-4 — a composite whose children are ALL NotObserved is NotObserved itself once the close is open (it rolls up); while the course runs it only waits (children begin on staggered ticks, so a lone early NotObserved must not
        /// make its parent final). 🔴 Red-proof: the roll-up removed ⇒ the root stays Pending ⇒ red.</summary>
        [Fact]
        public void AllNotObserved_RollsUp_AtTheClose_AndWaitsBefore()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var parent = w.Objective("WeightedMean", $"{{{Common(w, squad)}}}");
            w.Run(10);
            string p = $",\"parent\":{w.Net(parent)},\"required\":true,\"deadlineSeconds\":5";
            var a = w.Objective("ReachArea", $"{{{Common(w, squad, p)},\"area\":{Circle0}}}");
            w.Run(3);
            Assert.Equal(ObjectiveState.NotObserved, w.S(a).State);
            Assert.NotEqual(ObjectiveState.NotObserved, w.S(parent).State);   // running: not final yet
            var env = w.Environment();
            w.Repo.AddComponent(env, new ExerciseResult { Phase = ExercisePhase.Closing, Reason = new FixedString64("test") });
            ClosePhaseIndex.Invalidate(w.Repo);
            w.Run(3);
            Assert.Equal(ObjectiveState.NotObserved, w.S(parent).State);
        }
    }
}
