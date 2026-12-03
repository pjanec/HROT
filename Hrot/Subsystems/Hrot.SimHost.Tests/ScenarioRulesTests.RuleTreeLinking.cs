using System;
using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Brains.Objectives;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4796 / CE-4788 (📄 docs/DESIGN_Scenario_Rules.md §11a) — a composite judges its AUTHORED children from the first frame: <c>RuleTree.PrepareFrame</c> (the brains' serial pre-pass) links every NEW rule to its
    /// authored parent / subject before any rule's own first tick. Run these under <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c> too.
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        /// <summary>
        /// A-1 — a <c>WeightedMean</c> with THREE children created in one frame; the first child is created BEFORE the composite (it ticks first and achieves on its very first tick), the other two after it (their first ticks come
        /// later than the composite's own). The composite must read "1/3", never "1/1" ⇒ it does not settle when the first child achieves. 🔴 Red-proof: the pre-pass link disabled ⇒ the composite sees one child and is Achieved ⇒ red.
        /// </summary>
        [Fact]
        public void CE4796_ACompositeCountsEveryAuthoredChild_FromTheFirstFrame_AndDoesNotSettleOnTheFirstOne()
        {
            var w = new ObjWorld();
            var inside = w.Man(Inside, ForceId.Friend); var outside = w.Man(Outside, ForceId.Friend);
            var done = w.Squad(ForceId.Friend, inside); var wait = w.Squad(ForceId.Friend, outside);
            int rootNet = w.Net(wait) + 2;
            string parent = $",\"parent\":{rootNet},\"required\":true";
            var c1 = w.Objective("ReachArea", $"{{{Common(w, done, parent)},\"area\":{Circle0}}}");     // ticks FIRST, achieves at once
            var root = w.Objective("WeightedMean", $"{{{Common(w, wait)}}}");
            var c2 = w.Objective("ReachArea", $"{{{Common(w, wait, parent)},\"area\":{Circle0}}}");
            var c3 = w.Objective("ReachArea", $"{{{Common(w, wait, parent)},\"area\":{Circle0}}}");
            Assert.Equal(rootNet, w.Net(root));
            w.Tick();
            Assert.Equal(3, w.S(root).ProgressNeed);                                                   // never "0/1" / "1/1"
            Assert.NotEqual(ObjectiveState.Achieved, w.S(root).State);
            w.Run(2);                                                                                   // (a parallel phase reads the children's tick-start view: the "1" lands a tick later)
            Assert.Equal((3, 1), (w.S(root).ProgressNeed, w.S(root).ProgressCur));
            Assert.Contains("1/3", w.S(root).Reason.ToString());
            Assert.NotEqual(ObjectiveState.Achieved, w.S(root).State);
            Assert.Equal(ObjectiveState.Achieved, w.S(c1).State);
            Assert.Equal(ObjectiveState.Active, w.S(c2).State);
            Assert.Equal(ObjectiveState.Active, w.S(c3).State);
        }

        /// <summary>
        /// A-4 / CE-4788 — a member root and its three steps appear in one frame while the exercise is already closing (an instructor stopping the episode within a tick of a late check-in; every step is past its deadline ⇒ NotObserved).
        /// The root must wait for the three it was authored with and read NotObserved — never "Skipped: never became active" over zero linked children. 🔴 Red-proof: the pre-pass link disabled ⇒ the root closes at 0 = 0 Skipped ⇒ red.
        /// </summary>
        [Fact]
        public void CE4788_ARootClosedWithinATickOfCreation_WaitsForItsChildren_AndReadsNotObserved()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            w.Run(10);
            var env = w.Environment();
            w.Repo.AddComponent(env, new ExerciseResult { Phase = ExercisePhase.Closing, Reason = new FixedString64("test") });
            ClosePhaseIndex.Invalidate(w.Repo);
            var root = w.Objective("WeightedMean", $"{{{Common(w, squad)}}}");
            string p = $",\"parent\":{w.Net(root)},\"required\":true,\"deadlineSeconds\":5";
            for (int i = 0; i < 3; i++) w.Objective("ReachArea", $"{{{Common(w, squad, p)},\"area\":{Circle0}}}");
            w.Run(3);
            Assert.Equal(ObjectiveState.NotObserved, w.S(root).State);
        }

        /// <summary>
        /// CE-4788 (§44 L-7) — the real course's shape: the steps are NOT past their deadlines (one 30 s, one none) when the member root and its steps appear in a frame the
        /// exercise is already closing. Never observed once ⇒ each step and the root read NotObserved — never "Failed: not achieved by the end" (which rolled the root up to NO-GO).
        /// 🔴 Red-proof: the begun-this-tick branch in <c>ObjectiveHost.Enter</c> disabled ⇒ the steps Fail and the root Fails ⇒ red.
        /// </summary>
        [Fact]
        public void CE4788_StepsClosedInTheTickTheyBegan_ReadNotObserved_EvenBeforeTheirDeadline()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            w.Run(10);
            var env = w.Environment();
            w.Repo.AddComponent(env, new ExerciseResult { Phase = ExercisePhase.Closing, Reason = new FixedString64("test") });
            ClosePhaseIndex.Invalidate(w.Repo);
            var root = w.Objective("WeightedMean", $"{{{Common(w, squad)}}}");
            var withDeadline = w.Objective("ReachArea", $"{{{Common(w, squad, $",\"parent\":{w.Net(root)},\"required\":true,\"deadlineSeconds\":30")},\"area\":{Circle0}}}");
            var noDeadline = w.Objective("ReachArea", $"{{{Common(w, squad, $",\"parent\":{w.Net(root)},\"required\":true")},\"area\":{Circle0}}}");
            w.Run(3);
            Assert.Equal(ObjectiveState.NotObserved, w.S(withDeadline).State);
            Assert.Equal(ObjectiveState.NotObserved, w.S(noDeadline).State);
            Assert.Equal(ObjectiveState.NotObserved, w.S(root).State);
        }

        /// <summary>A-3 — 0 B steady: with every rule already linked and no new one, the pre-pass allocates nothing.</summary>
        [Fact]
        public void CE4796_ThePrePass_AllocatesNothing_WhenNoRuleIsNew()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var root = w.Objective("WeightedMean", $"{{{Common(w, squad)}}}");
            for (int i = 0; i < 3; i++) w.Objective("ReachArea", $"{{{Common(w, squad, $",\"parent\":{w.Net(root)}")},\"area\":{Circle0}}}");
            w.Run(3);
            for (int i = 0; i < 5; i++) RuleTree.PrepareFrame(w.Repo);                                  // warm
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) { w.Repo.Tick(); RuleTree.PrepareFrame(w.Repo); }
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
