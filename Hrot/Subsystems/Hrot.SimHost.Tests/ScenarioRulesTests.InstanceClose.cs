using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4742 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §28 PC-1…PC-5) — the PER-INSTANCE close: an evaluation macro instance closes on its own
    /// (<see cref="EvaluationClose"/>), and every objective asks <c>ExerciseResult.PhaseOf(world, self)</c>, a lookup in the serial pre-pass's <see cref="ClosePhaseIndex"/>.
    /// 🔴 Red-proofs (compile): <c>ClosePhaseIndex.PhaseOf</c> ignoring the instance ⇒ <c>PhaseOf_Self_FollowsItsInstance</c> red; a query built per call ⇒ <c>PhaseOf_ZeroAllocation</c> red.
    /// </summary>
    public sealed partial class ScenarioRulesTests
    {
        /// <summary>An instance entity: a network id and the managed <see cref="MacroInstance"/> marker; <paramref name="outer"/> = the instance it is nested in (its own <see cref="MacroOrigin"/>).</summary>
        private static Entity EvalInstance(ObjWorld w, Entity? outer = null)
        {
            var e = w.Repo.CreateEntity();
            w.Repo.AddComponent(e, new NetworkIdentity { Value = 900 + e.Index });
            w.Repo.SetManagedComponent(e, new MacroInstance { Macro = "test/instance" });
            if (outer is { } o) w.Repo.AddComponent(e, new MacroOrigin { Instance = new EntityRef(w.Net(o)), Local = Guid.NewGuid() });
            return e;
        }

        /// <summary>A never-reached ReachArea objective that belongs to <paramref name="instance"/> (null = to none).</summary>
        private static Entity InstanceObjective(ObjWorld w, Entity squad, Entity? instance)
        {
            var o = w.Objective("ReachArea", $"{{{Common(w, squad)},\"area\":{Circle0}}}");
            if (instance is { } i) w.Repo.AddComponent(o, new MacroOrigin { Instance = new EntityRef(w.Net(i)), Local = Guid.NewGuid() });
            return o;
        }

        private static Entity OutsideSquad(ObjWorld w) => w.Squad(ForceId.Friend, w.Man(Outside, ForceId.Friend));

        /// <summary>PC-2 — two instances, one closed: ITS objectives read Closing and close on their kind's rule; the other instance's (and an objective in none) read Running; the exercise stays Running.</summary>
        [Fact]
        public void PhaseOf_Self_FollowsItsInstance()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var a = EvalInstance(w); var b = EvalInstance(w);
            var oa = InstanceObjective(w, squad, a); var ob = InstanceObjective(w, squad, b); var free = InstanceObjective(w, squad, null);
            w.Run(2);
            Assert.All(new[] { oa, ob, free }, o => Assert.Equal(ObjectiveState.Active, w.S(o).State));

            InstanceClose.Close(w.Repo, a, (SimInstant)w.Time, "test");
            Assert.Equal(ExercisePhase.Closing, ExerciseResult.PhaseOf(w.Repo, oa));
            Assert.Equal(ExercisePhase.Running, ExerciseResult.PhaseOf(w.Repo, ob));
            Assert.Equal(ExercisePhase.Running, ExerciseResult.PhaseOf(w.Repo, free));
            Assert.Equal(ExercisePhase.Running, ExerciseResult.PhaseOf(w.Repo));   // the EXERCISE (the presentation readers) is untouched

            w.Run(2);
            Assert.NotEqual(0, w.S(oa).Closed);                                      // took its kind's close rule
            Assert.Equal((0, 0), (w.S(ob).Closed, w.S(free).Closed));
            Assert.Equal(ObjectiveState.Active, w.S(ob).State);
            Assert.Equal(ExercisePhase.Ended, w.Repo.GetComponentRO<EvaluationClose>(a).Phase);   // every objective of the instance closed ⇒ Ended
            Assert.False(w.Repo.HasComponent<EvaluationClose>(b));
        }

        /// <summary>PC-2 — the exercise closing closes EVERY instance (and an objective in none) with no extra step; PC-5 — the exercise phase alone is what a scenario with no instances sees.</summary>
        [Fact]
        public void PhaseOf_ExerciseClosing_ClosesEveryInstance()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var a = EvalInstance(w); var b = EvalInstance(w);
            var oa = InstanceObjective(w, squad, a); var ob = InstanceObjective(w, squad, b); var free = InstanceObjective(w, squad, null);
            var env = w.Environment();
            w.Run(1);
            w.Repo.AddComponent(env, new ExerciseResult { Phase = ExercisePhase.Closing, Reason = new FixedString64("test") });
            ClosePhaseIndex.Invalidate(w.Repo);
            Assert.All(new[] { oa, ob, free }, o => Assert.Equal(ExercisePhase.Closing, ExerciseResult.PhaseOf(w.Repo, o)));
            w.Run(2);
            Assert.All(new[] { oa, ob, free }, o => Assert.NotEqual(0, w.S(o).Closed));
            Assert.False(w.Repo.HasComponent<EvaluationClose>(a));                   // no instance state was needed
        }

        /// <summary>PC-4 — <c>RuleRequest.Close</c> asked of an objective of instance A closes A AND the instance nested in A, not a sibling; their objectives close; both become Ended.</summary>
        [Fact]
        public void CloseRequest_ClosesNestedInstances()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var a = EvalInstance(w); var nested = EvalInstance(w, a); var sibling = EvalInstance(w);
            var oa = InstanceObjective(w, squad, a); var on = InstanceObjective(w, squad, nested); var os = InstanceObjective(w, squad, sibling);
            w.Run(2);
            Assert.Equal(EntityWriteRoute.Direct, Ctl(w, oa, RuleRequest.Close, 1));
            w.Run(3);
            Assert.NotEqual(ExercisePhase.Running, w.Repo.GetComponentRO<EvaluationClose>(a).Phase);
            Assert.NotEqual(ExercisePhase.Running, w.Repo.GetComponentRO<EvaluationClose>(nested).Phase);
            Assert.False(w.Repo.HasComponent<EvaluationClose>(sibling));
            Assert.Equal((ExercisePhase.Ended, ExercisePhase.Ended), (w.Repo.GetComponentRO<EvaluationClose>(a).Phase, w.Repo.GetComponentRO<EvaluationClose>(nested).Phase));
            Assert.NotEqual(0, w.S(oa).Closed); Assert.NotEqual(0, w.S(on).Closed);
            Assert.Equal((0, ObjectiveState.Active), (w.S(os).Closed, w.S(os).State));
            Assert.Equal("closed by Instructor", w.Repo.GetComponentRO<EvaluationClose>(a).Reason.ToString());
        }

        /// <summary>⭐ HOT PATH (R-2084; the CE-2394 pattern) — the serial pre-pass plus every objective's <c>PhaseOf(world, self)</c> allocates 0 B over 300 steady ticks, with an instance closing,
        /// one ended and one running. The old per-call query is gone.</summary>
        [Fact]
        public void PhaseOf_ZeroAllocation()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var closing = EvalInstance(w); var ended = EvalInstance(w); var running = EvalInstance(w);
            var objectives = new Entity[24];
            var owners = new[] { closing, ended, running, (Entity?)null };
            for (int i = 0; i < objectives.Length; i++) objectives[i] = InstanceObjective(w, squad, owners[i % 4]);
            w.Run(1);
            InstanceClose.Close(w.Repo, closing, (SimInstant)1, "z");
            InstanceClose.Close(w.Repo, ended, (SimInstant)1, "z");
            w.Repo.GetComponentRW<EvaluationClose>(ended).Phase = ExercisePhase.Ended;
            for (int i = 0; i < 50; i++) Step();   // warm (the buffers grow here, never later)
            long before = GC.GetAllocatedBytesForCurrentThread();
            ExercisePhase last = ExercisePhase.Running;
            for (int t = 0; t < 300; t++) last = Step();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(0, bytes);
            Assert.Equal(ExercisePhase.Closing, ExerciseResult.PhaseOf(w.Repo, objectives[0]));
            Assert.Equal(ExercisePhase.Ended, ExerciseResult.PhaseOf(w.Repo, objectives[1]));
            Assert.Equal(ExercisePhase.Running, ExerciseResult.PhaseOf(w.Repo, objectives[2]));
            Assert.Equal(ExercisePhase.Running, last);

            ExercisePhase Step()
            {
                ClosePhaseIndex.PrepareFrame(w.Repo);
                ExercisePhase p = ExercisePhase.Running;
                for (int i = 0; i < objectives.Length; i++) p = ExerciseResult.PhaseOf(w.Repo, objectives[i]);
                return p;
            }
        }

        /// <summary>
        /// ⭐ CH-2 (CE-4803 CH2-3) — the <c>CloseInstance</c> verb: a trigger of instance A whose <c>do</c> is <c>CloseInstance</c> closes A (and nothing else): A's objective closes on its kind's rule, A becomes Ended with the reason "closed by Rule", the SIBLING instance B stays
        /// Running with its objective Active. A trigger that belongs to no instance fires and is refused (its journal line says why) — nothing closes.
        /// 🔴 Red-proof (compiles): the <c>RuleCommands.Control</c> call removed from the verb ⇒ A never closes ⇒ red.
        /// </summary>
        [Fact]
        public void CloseInstanceVerb_ClosesTheTriggersOwnInstance_LeavesASiblingRunning_AndRefusesAnOrphan()
        {
            var w = new ObjWorld();
            var squad = OutsideSquad(w);
            var a = EvalInstance(w); var b = EvalInstance(w);
            var oa = InstanceObjective(w, squad, a); var ob = InstanceObjective(w, squad, b);
            var srcA = Cond(w); var srcOrphan = Cond(w);
            var inA = Fire(w, srcA, Do(Step("CloseInstance", "{}")));
            w.Repo.AddComponent(inA, new MacroOrigin { Instance = new EntityRef(w.Net(a)), Local = Guid.NewGuid() });
            var orphan = Fire(w, srcOrphan, Do(Step("CloseInstance", "{}")));
            w.Run(2);
            Assert.Equal((0, 0), (w.S(oa).Closed, w.S(ob).Closed));
            Assert.False(w.Repo.HasComponent<EvaluationClose>(a));

            Flip(w, srcA, true); w.Run(3);
            Assert.NotEqual(0, w.S(oa).Closed);                                     // A's objective took its kind's close rule
            Assert.Equal(ExercisePhase.Ended, w.Repo.GetComponentRO<EvaluationClose>(a).Phase);
            Assert.Equal("closed by Rule", w.Repo.GetComponentRO<EvaluationClose>(a).Reason.ToString());
            Assert.False(w.Repo.HasComponent<EvaluationClose>(b));                 // the sibling instance is untouched
            Assert.Equal((0, ObjectiveState.Active), (w.S(ob).Closed, w.S(ob).State));

            Flip(w, srcOrphan, true); w.Run(3);
            Assert.Equal(1, w.S(orphan).FireCount);                                  // it fired, asked, and was REFUSED (no instance: its journal line says why) — nothing else closed
            Assert.False(w.Repo.HasComponent<EvaluationClose>(b));
            Assert.Equal((0, ObjectiveState.Active), (w.S(ob).Closed, w.S(ob).State));
        }

        /// <summary>An episode's instance: tagged with <paramref name="episode"/>; a MEMBER carries the reserved <c>subject</c> / <c>parent</c> args (<c>MemberEvaluation</c> writes both), the COURSE does not.</summary>
        private static Entity EpisodeInstance(ObjWorld w, EpisodeId episode, bool member)
        {
            var e = w.Repo.CreateEntity();
            if (!w.Repo.IsComponentTypeRegistered<EpisodeTag>()) w.Repo.RegisterComponent<EpisodeTag>();
            w.Repo.AddComponent(e, new NetworkIdentity { Value = 900 + e.Index });
            w.Repo.SetManagedComponent(e, new MacroInstance { Macro = member ? "test/member" : "test/course", ArgsJson = member ? "{\"subject\":\"@s\",\"parent\":\"@p\"}" : "{}" });
            w.Repo.AddComponent(e, new EpisodeTag { EpisodeId = episode });
            return e;
        }

        /// <summary>
        /// ⭐ CH-2 (CE-4803 CH2-3; CE-4776) — a COURSE instance's close closes the episode's MEMBER instances beside it (they carry the tag but are not nested), exactly as the course stop does: closing the course closes A and B; ⛔ closing ONE member
        /// closes only that member (a member carries the tag too: without the guard it would close every trainee's evaluation); another episode's members are untouched.
        /// 🔴 Red-proof (compiles): the <c>!TraineeEvaluation.IsMemberInstance</c> guard dropped in <c>ObjectiveHost.CloseInstanceOf</c> ⇒ closing member A closes B too ⇒ red.
        /// </summary>
        [Fact]
        public void CloseRequest_OnACourse_ClosesEveryMember_OnAMember_ClosesOnlyThatOne()
        {
            var ep = new EpisodeId(Guid.NewGuid()); var other = new EpisodeId(Guid.NewGuid());
            {   // a MEMBER closes: the course, the other member and another episode's member are untouched
                var w = new ObjWorld(); var squad = OutsideSquad(w);
                var course = EpisodeInstance(w, ep, false); var ma = EpisodeInstance(w, ep, true); var mb = EpisodeInstance(w, ep, true); var foreign = EpisodeInstance(w, other, true);
                var oc = InstanceObjective(w, squad, course); var oa = InstanceObjective(w, squad, ma); var ob = InstanceObjective(w, squad, mb); var of = InstanceObjective(w, squad, foreign);
                w.Run(2);
                Ctl(w, oa, RuleRequest.Close, 1); w.Run(3);
                Assert.Equal(ExercisePhase.Ended, w.Repo.GetComponentRO<EvaluationClose>(ma).Phase);
                Assert.All(new[] { course, mb, foreign }, i => Assert.False(w.Repo.HasComponent<EvaluationClose>(i)));
                Assert.All(new[] { oc, ob, of }, o => Assert.Equal((0, ObjectiveState.Active), (w.S(o).Closed, w.S(o).State)));
            }
            {   // the COURSE closes: itself and every member of ITS episode (not another's)
                var w = new ObjWorld(); var squad = OutsideSquad(w);
                var course = EpisodeInstance(w, ep, false); var ma = EpisodeInstance(w, ep, true); var mb = EpisodeInstance(w, ep, true); var foreign = EpisodeInstance(w, other, true);
                var oc = InstanceObjective(w, squad, course); var oa = InstanceObjective(w, squad, ma); var ob = InstanceObjective(w, squad, mb); var of = InstanceObjective(w, squad, foreign);
                w.Run(2);
                Ctl(w, oc, RuleRequest.Close, 1); w.Run(3);
                Assert.All(new[] { course, ma, mb }, i => Assert.Equal(ExercisePhase.Ended, w.Repo.GetComponentRO<EvaluationClose>(i).Phase));
                Assert.All(new[] { oc, oa, ob }, o => Assert.NotEqual(0, w.S(o).Closed));
                Assert.False(w.Repo.HasComponent<EvaluationClose>(foreign));
                Assert.Equal((0, ObjectiveState.Active), (w.S(of).Closed, w.S(of).State));
            }
        }
    }
}
