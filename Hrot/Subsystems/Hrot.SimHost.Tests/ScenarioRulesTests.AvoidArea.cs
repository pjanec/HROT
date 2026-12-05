using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.ScenarioRules;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4763 (DESIGN_Training_Data_And_Rules §39 NV-1; Scenario Rules §10.2) — <c>AvoidArea</c>: a constraint, Failed the moment any man of the subject is inside the area (and final),
    /// judged at the end otherwise. Each rail also runs under <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1</c> (the objective brains are a per-entity parallel phase).
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        private static string AvoidJson(ObjWorld w, Entity squad) => $"{{{Common(w, squad)},\"area\":{Circle0}}}";

        /// <summary>One man steps into the forbidden area ⇒ Failed at once ("1 men inside"), Closed by nothing yet; the other man outside changes nothing before that.
        /// 🔴 Red-proof (compiles): the inside test inverted (<c>inside == 0</c> ⇒ Failed) ⇒ red.</summary>
        [Fact]
        public void AvoidArea_FailsTheMomentOneIsInside()
        {
            var w = new ObjWorld();
            var a = w.Man(Outside, ForceId.Friend); var b = w.Man(Outside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, a, b);
            var avoid = w.Objective("AvoidArea", AvoidJson(w, squad));
            w.Run(2);
            Assert.Equal((ObjectiveState.Active, "never entered", "AvoidArea"), (w.S(avoid).State, w.S(avoid).Reason.ToString(), w.S(avoid).Kind.ToString()));
            Assert.Equal(1f, w.S(avoid).Score);
            w.Move(b, Inside);
            w.Run(1);
            Assert.Equal((ObjectiveState.Failed, "1 men inside", 1), (w.S(avoid).State, w.S(avoid).Reason.ToString(), w.S(avoid).ProgressCur));
            Assert.Equal(0f, w.S(avoid).Score);
        }

        /// <summary>Nobody ever enters ⇒ Active until the exercise closes, then Achieved (JudgedAtEnd) and Closed.</summary>
        [Fact]
        public void AvoidArea_AchievedAtCloseWhenNeverEntered()
        {
            var w = new ObjWorld();
            var env = w.Environment();
            var squad = w.Squad(ForceId.Friend, w.Man(Outside, ForceId.Friend), w.Man(Outside, ForceId.Friend));
            var avoid = w.Objective("AvoidArea", AvoidJson(w, squad));
            var src = Cond(w);
            Fire(w, src, Do(Step("EndExercise", "{\"reason\":\"done\"}")));
            w.Run(3);
            Assert.Equal(ObjectiveState.Active, w.S(avoid).State);                      // nothing says "achieved" while the exercise runs
            Flip(w, src, true); w.Run(3);
            Assert.Equal((ObjectiveState.Achieved, (byte)1), (w.S(avoid).State, w.S(avoid).Closed));
            Assert.Equal(ExercisePhase.Ended, w.Repo.GetComponentRO<ExerciseResult>(env).Phase);
        }

        /// <summary>Failed is final: the man walks back out and nothing changes — not while the exercise runs, and not at the close (judged-at-end only Achieves what did not fail).
        /// ObjectiveHost evaluates only while Active, so there is nothing left to re-judge.</summary>
        [Fact]
        public void AvoidArea_FailedIsFinal()
        {
            var w = new ObjWorld();
            var env = w.Environment();
            var a = w.Man(Inside, ForceId.Friend);
            var squad = w.Squad(ForceId.Friend, a);
            var avoid = w.Objective("AvoidArea", AvoidJson(w, squad));
            var src = Cond(w);
            Fire(w, src, Do(Step("EndExercise", "{\"reason\":\"done\"}")));
            w.Run(2);
            Assert.Equal(ObjectiveState.Failed, w.S(avoid).State);
            w.Move(a, Outside); w.Run(3);
            Assert.Equal((ObjectiveState.Failed, "1 men inside"), (w.S(avoid).State, w.S(avoid).Reason.ToString()));   // out again: still Failed, the reason is not rewritten
            Flip(w, src, true); w.Run(3);
            Assert.Equal((ObjectiveState.Failed, (byte)1), (w.S(avoid).State, w.S(avoid).Closed));                     // and the close keeps it
        }

        /// <summary>⭐ HOT PATH (R-2084) — steady frames allocate 0 B BEYOND the harness: the same world without the objective allocates the harness's own 128 B/tick (the rail's <c>GlobalTime</c> write and brain
        /// plumbing, measured equal for ReachArea), and a world with AvoidArea (one Active "never entered", one already Failed) allocates exactly that and not a byte more — the reason is written only on a change.</summary>
        [Fact]
        public void AvoidArea_SteadyFrame_ZeroAlloc()
        {
            long Steady(bool withObjectives)
            {
                var w = new ObjWorld();
                var squad = w.Squad(ForceId.Friend, w.Man(Outside, ForceId.Friend), w.Man(Outside, ForceId.Friend));
                Entity avoid = default, failing = default;
                if (withObjectives)
                {
                    avoid = w.Objective("AvoidArea", AvoidJson(w, squad));
                    failing = w.Objective("AvoidArea", AvoidJson(w, w.Squad(ForceId.Hostile, w.Man(Inside, ForceId.Hostile))));
                }
                for (int i = 0; i < 60; i++) w.Tick();                                  // warm: the first writes happen here
                if (withObjectives) Assert.Equal((ObjectiveState.Active, ObjectiveState.Failed), (w.S(avoid).State, w.S(failing).State));
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 300; i++) w.Tick();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
            long baseline = Steady(false), withAvoid = Steady(true);
            Assert.Equal(baseline, withAvoid);                                          // the objective adds 0 B per steady frame
        }
    }
}
