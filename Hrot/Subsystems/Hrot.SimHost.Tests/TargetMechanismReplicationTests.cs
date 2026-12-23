using System;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-11088 (marksmanship design §25 BR-6) — a pop-up target's CHANGING state (Up, UpSince, Exposure, DownReason, Origin, Armed) written by the Muscle reaches the brain whole: the egress wire form applied by the ingress on a second world gives the same
    /// fields, the brain's copy KEEPS its authored schedule (Kind, Count, Rise, Hold, FallsWhenHit), and <c>PhysicalPresence.IsLoweredPopUp</c> on the brain follows the Muscle's Up at every exposure. 🔴 Red-proof (compiles): the ingress not applying <c>Up</c> ⇒ the brain's
    /// pop-up stays lowered while the Muscle's is up ⇒ red.
    /// </summary>
    public sealed class TargetMechanismReplicationTests
    {
        private static (EntityRepository World, Entity Unit, NetworkEntityMap Map) Node(int netId, bool withMechanism)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<TargetMechanism>();
            var unit = w.CreateEntity();
            w.AddComponent(unit, new NetworkIdentity { Value = netId });
            if (withMechanism)   // the brain loaded the scenario: it holds the AUTHORED schedule, not yet armed, down
            {
                var m = new TargetMechanism { Kind = TargetMechanism.PopUp, FallsWhenHit = 1, Count = 2 };
                m.Rise[0] = 3f; m.Rise[1] = 10f; m.Hold[0] = 5f; m.Hold[1] = 5f;
                w.AddComponent(unit, m);
            }
            var map = new NetworkEntityMap();
            map.Register(netId, unit);
            return (w, unit, map);
        }

        [Fact]
        public void TheMusclesChangingState_ReachesTheBrain_AndTheBrainKeepsTheAuthoredSchedule()
        {
            var muscle = new TargetMechanism { Kind = TargetMechanism.PopUp, FallsWhenHit = 1, Count = 2, Up = 1, Armed = 1, Exposure = 1, UpSince = 11.25, Origin = 8.0, DownReason = TargetMechanism.DownByHit };
            muscle.Rise[0] = 3f; muscle.Rise[1] = 10f; muscle.Hold[0] = 5f; muscle.Hold[1] = 5f;   // the muscle's running mechanism carries the schedule it was built from (BR-6 correction)
            var sample = EntityTargetMechanismEgressTranslator.ToSample(77, muscle);
            var (brain, unit, map) = Node(77, withMechanism: true);
            using (brain)
            {
                var ingress = new EntityTargetMechanismIngressTranslator(participant: null, map);
                using var cmd = new EntityCommandBuffer();
                ingress.Apply(in sample, cmd, brain); cmd.Playback(brain);
                var got = brain.GetComponentRO<TargetMechanism>(unit);
                Assert.Equal((muscle.Up, muscle.Exposure, muscle.UpSince, muscle.DownReason), (got.Up, got.Exposure, got.UpSince, got.DownReason));
                // ⭐ CE-3533 (§26 D-4) — the brain holds the PLAN: it keeps its own schedule, Armed and Origin (taking the muscle's origin back would change the plan it publishes and restart the mechanism)
                Assert.Equal((TargetMechanism.PopUp, (byte)1, (byte)2, 3f, 10f, (byte)0, 0d), (got.Kind, got.FallsWhenHit, got.Count, got.Rise[0], got.Rise[1], got.Armed, got.Origin));
            }
        }

        [Fact]
        public void TheBrainsPopUp_FollowsTheMusclesUp_AtEveryExposure()
        {
            var (brain, unit, map) = Node(78, withMechanism: true);
            using (brain)
            {
                var ingress = new EntityTargetMechanismIngressTranslator(participant: null, map);
                Assert.True(PhysicalPresence.IsLoweredPopUp(brain, unit));   // starts down
                for (uint exposure = 1; exposure <= 3; exposure++)
                {
                    foreach (byte up in new byte[] { 1, 0 })
                    {
                        var s = EntityTargetMechanismEgressTranslator.ToSample(78, new TargetMechanism { Kind = TargetMechanism.PopUp, Up = up, Armed = 1, Exposure = exposure, UpSince = exposure * 10.0 });
                        using var cmd = new EntityCommandBuffer();
                        ingress.Apply(in s, cmd, brain); cmd.Playback(brain);
                        Assert.Equal(up == 0, PhysicalPresence.IsLoweredPopUp(brain, unit));   // up ⇒ not lowered; down ⇒ lowered
                    }
                }
            }
        }

        [Fact]
        public void ASampleForAnUnknownEntity_IsDropped_AndASecondSampleIsIdempotent()
        {
            var (brain, unit, map) = Node(79, withMechanism: false);
            using (brain)
            {
                var ingress = new EntityTargetMechanismIngressTranslator(participant: null, map);
                var s = EntityTargetMechanismEgressTranslator.ToSample(999, new TargetMechanism { Up = 1 });
                using (var cmd = new EntityCommandBuffer()) { ingress.Apply(in s, cmd, brain); cmd.Playback(brain); }
                Assert.Equal(1, ingress.DroppedSampleCount);
                var own = EntityTargetMechanismEgressTranslator.ToSample(79, new TargetMechanism { Kind = TargetMechanism.PopUp, Up = 1, Exposure = 2, UpSince = 5.5, Armed = 1 });
                for (int i = 0; i < 2; i++) { using var cmd = new EntityCommandBuffer(); ingress.Apply(in own, cmd, brain); cmd.Playback(brain); }
                var got = brain.GetComponentRO<TargetMechanism>(unit);   // the brain had none: a default pop-up carries the changing fields
                Assert.Equal((TargetMechanism.PopUp, (byte)1, 2u, 5.5), (got.Kind, got.Up, got.Exposure, got.UpSince));
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3525 (BR-6 CORRECTION) — a REAL split: the brain holds the authored mechanism, the muscle's copy of the same entity has NONE (the muscle never loads the scenario; found by the first split run — it
        /// scored every round). The authored schedule travels brain → muscle ONCE and the muscle ADDS the mechanism from it (Up 0), then owns it: a second sample never overwrites a running one.
        /// 🔴 Red-proof: the schedule ingress's AddComponent dropped ⇒ the muscle has no mechanism ⇒ red.
        /// </summary>
        [Fact]
        public void TheAuthoredSchedule_TravelsBrainToMuscleOnce_AndTheMuscleAddsTheMechanismFromIt()
        {
            var (brain, brainUnit, _) = Node(80, withMechanism: true);
            var (muscle, muscleUnit, muscleMap) = Node(80, withMechanism: false);
            using (brain) using (muscle)
            {
                Assert.False(muscle.HasComponent<TargetMechanism>(muscleUnit));   // the premise: the muscle starts WITHOUT it
                var sample = EntityTargetScheduleEgressTranslator.ToSample(80, brain.GetComponentRO<TargetMechanism>(brainUnit));
                var ingress = new EntityTargetScheduleIngressTranslator(participant: null, muscleMap);
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                var got = muscle.GetComponentRO<TargetMechanism>(muscleUnit);
                Assert.Equal((TargetMechanism.PopUp, (byte)1, (byte)2, (byte)0, 3f, 10f, 5f, 5f), (got.Kind, got.FallsWhenHit, got.Count, got.Up, got.Rise[0], got.Rise[1], got.Hold[0], got.Hold[1]));
                // it runs on the muscle now; a repeated authored sample must not reset it
                muscle.GetComponentRW<TargetMechanism>(muscleUnit).Up = 1;
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                Assert.Equal((byte)1, muscle.GetComponentRO<TargetMechanism>(muscleUnit).Up);
            }
        }

        /// <summary>⭐ <c>CE-3803</c> — network ids are reused by the next world: the plan applied to last world's id 85 is forgotten, so the same plan is applied to the new target.
        /// 🔴 Red-proof: the epoch check dropped ⇒ it counts as "the plan it runs" and is skipped.</summary>
        [Fact]
        public void CE3803_AfterAWorldReplacement_TheSamePlanIsAppliedAgain()
        {
            var (brain, brainUnit, _) = Node(85, withMechanism: true);
            var (muscle, muscleUnit, muscleMap) = Node(85, withMechanism: false);
            using (brain) using (muscle)
            {
                var plan = brain.GetComponentRO<TargetMechanism>(brainUnit); plan.Armed = 1; plan.Origin = 5d;
                var sample = EntityTargetScheduleEgressTranslator.ToSample(85, plan);
                var ingress = new EntityTargetScheduleIngressTranslator(participant: null, muscleMap);
                using (var cmd = new EntityCommandBuffer()) { ingress.PollIngress(cmd, muscle); Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                muscle.GetComponentRW<TargetMechanism>(muscleUnit).Up = 1;
                Fdp.Toolkit.Replication.Services.WorldEpoch.Advance(muscle);
                using (var cmd = new EntityCommandBuffer()) { ingress.PollIngress(cmd, muscle); Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                Assert.Equal((byte)0, muscle.GetComponentRO<TargetMechanism>(muscleUnit).Up);
            }
        }

        [Fact]
        public void ASchedule_ForAnEntityNotBuiltYet_Waits_AndIsNeverDropped()
        {
            var (muscle, muscleUnit, _) = Node(81, withMechanism: false);
            using (muscle)
            {
                var emptyMap = new NetworkEntityMap();   // the entity is not mapped yet
                var ingress = new EntityTargetScheduleIngressTranslator(participant: null, emptyMap);
                var m = new TargetMechanism { Kind = TargetMechanism.PopUp, Count = 1 }; m.Rise[0] = 2f;
                var sample = EntityTargetScheduleEgressTranslator.ToSample(81, m);
                using (var cmd = new EntityCommandBuffer()) { Assert.False(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                Assert.False(muscle.HasComponent<TargetMechanism>(muscleUnit));
                emptyMap.Register(81, muscleUnit);   // it appears
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                Assert.Equal(2f, muscle.GetComponentRO<TargetMechanism>(muscleUnit).Rise[0]);
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (marksmanship §26 D-4) — the course runs on the BRAIN and writes each exposure into the target's PLAN; dtTargetSchedule carries it, with its origin, to the muscle, where a
        /// CHANGED plan RESTARTS the running mechanism (Exposure 0, Up 0, no reason, armed at the plan's origin) and the same plan again changes nothing.
        /// 🔴 Red-proof (compiles): the ingress returning early when the muscle already holds a mechanism (CE-3525's "never overwritten") ⇒ the course's second row never reaches the muscle ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_ABrainCourseExposure_RestartsTheMusclesMechanism_AndTheSamePlanAgainChangesNothing()
        {
            var (brain, brainUnit, _) = Node(83, withMechanism: true);
            var (muscle, muscleUnit, muscleMap) = Node(83, withMechanism: false);
            using (brain) using (muscle)
            {
                var ingress = new EntityTargetScheduleIngressTranslator(participant: null, muscleMap);
                var authored = EntityTargetScheduleEgressTranslator.ToSample(83, brain.GetComponentRO<TargetMechanism>(brainUnit));
                Assert.Equal(0d, authored.Origin);   // an authored target is not armed: no origin, the muscle arms it at its own first tick
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in authored, cmd, muscle)); cmd.Playback(muscle); }
                ref var running = ref muscle.GetComponentRW<TargetMechanism>(muscleUnit);
                running.Armed = 1; running.Origin = 1.0; running.Up = 0; running.Exposure = 2; running.DownReason = TargetMechanism.DownByHit;   // it ran: two exposures, the last one hit

                // the brain's course starts a row on it: ONE exposure from now (CourseSystem's write)
                ref var plan = ref brain.GetComponentRW<TargetMechanism>(brainUnit);
                plan.Count = 1; plan.Exposure = 0; plan.Up = 0; plan.DownReason = TargetMechanism.NoReason; plan.Armed = 1; plan.Origin = 20.5; plan.Rise[0] = 0f; plan.Hold[0] = 8f;
                var exposure = EntityTargetScheduleEgressTranslator.ToSample(83, brain.GetComponentRO<TargetMechanism>(brainUnit));
                Assert.Equal(20.5, exposure.Origin);
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in exposure, cmd, muscle)); cmd.Playback(muscle); }
                var got = muscle.GetComponentRO<TargetMechanism>(muscleUnit);
                Assert.Equal(((byte)1, (byte)1, 20.5, 0u, (byte)0, TargetMechanism.NoReason, 0f, 8f), (got.Count, got.Armed, got.Origin, got.Exposure, got.Up, got.DownReason, got.Rise[0], got.Hold[0]));

                muscle.GetComponentRW<TargetMechanism>(muscleUnit).Up = 1;   // it rose on the muscle; the same plan received again must not restart it
                muscle.GetComponentRW<TargetMechanism>(muscleUnit).Exposure = 1;
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in exposure, cmd, muscle)); cmd.Playback(muscle); }
                Assert.Equal(((byte)1, 1u), (muscle.GetComponentRO<TargetMechanism>(muscleUnit).Up, muscle.GetComponentRO<TargetMechanism>(muscleUnit).Exposure));
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (§26 D-4) — the node holding the plan (the brain) takes the muscle's RUNNING state but keeps its plan, and DROPS a state sample of an OLDER plan (its origin is not the plan's): that
        /// sample would close the course's new row on the previous row's fall. 🔴 Red-proof (compiles): the origin guard removed ⇒ the older plan's "down by hit" lands ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_ThePlanHolder_KeepsItsPlan_TakesTheRunningState_AndDropsTheStateOfAnOlderPlan()
        {
            var (brain, unit, map) = Node(84, withMechanism: true);
            using (brain)
            {
                ref var plan = ref brain.GetComponentRW<TargetMechanism>(unit);
                plan.Count = 1; plan.Armed = 1; plan.Origin = 30.0; plan.Rise[0] = 0f; plan.Hold[0] = 8f;   // the course's exposure
                var ingress = new EntityTargetMechanismIngressTranslator(participant: null, map);

                var older = new TargetMechanism { Kind = TargetMechanism.PopUp, Count = 1, Armed = 1, Origin = 12.0, Up = 0, Exposure = 1, DownReason = TargetMechanism.DownByHit };
                var s1 = EntityTargetMechanismEgressTranslator.ToSample(84, older);
                using (var cmd = new EntityCommandBuffer()) { ingress.Apply(in s1, cmd, brain); cmd.Playback(brain); }
                Assert.Equal(1, ingress.DroppedSampleCount);
                Assert.Equal((0u, TargetMechanism.NoReason), (brain.GetComponentRO<TargetMechanism>(unit).Exposure, brain.GetComponentRO<TargetMechanism>(unit).DownReason));

                var current = new TargetMechanism { Kind = TargetMechanism.PopUp, Count = 2, Armed = 1, Origin = 30.0, Up = 1, Exposure = 1, UpSince = 30.05 };
                current.Hold[0] = 5f;   // a different schedule on the wire must not replace the plan
                var s2 = EntityTargetMechanismEgressTranslator.ToSample(84, current);
                using (var cmd = new EntityCommandBuffer()) { ingress.Apply(in s2, cmd, brain); cmd.Playback(brain); }
                var got = brain.GetComponentRO<TargetMechanism>(unit);
                Assert.Equal(((byte)1, 1u, 30.05), (got.Up, got.Exposure, got.UpSince));
                Assert.Equal(((byte)1, 8f, 30.0), (got.Count, got.Hold[0], got.Origin));
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3533 (§26 D-4) — the plan holder gets its OWN plan sample back from the bus (253 reaches every reader). Applying it restarted its copy (Up 0, Exposure 0) and wiped the state the
        /// muscle sent on 250, so on the split the brain never saw a target up and every shot record lost its fire half (measured: <c>ClosestFace</c> found every face lowered). The holder skips it.
        /// 🔴 Red-proof (compiles): the owner guard removed ⇒ the sample restarts the copy ⇒ Up 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE3533_ThePlanHolder_IgnoresItsOwnPlanSample_AndKeepsTheRunningState()
        {
            var (brain, unit, map) = Node(85, withMechanism: true);
            using (brain)
            {
                brain.RegisterComponent<NetworkAuthority>();
                brain.AddComponent(unit, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));   // the creator: it holds the plan
                ref var m = ref brain.GetComponentRW<TargetMechanism>(unit);
                m.Count = 1; m.Armed = 1; m.Origin = 30.0; m.Rise[0] = 0f; m.Hold[0] = 8f;   // the course's exposure …
                m.Up = 1; m.Exposure = 1; m.UpSince = 30.05;                                // … and the muscle's state (250): it is up
                var own = EntityTargetScheduleEgressTranslator.ToSample(85, brain.GetComponentRO<TargetMechanism>(unit));
                var ingress = new EntityTargetScheduleIngressTranslator(participant: null, map);
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in own, cmd, brain)); cmd.Playback(brain); }
                var got = brain.GetComponentRO<TargetMechanism>(unit);
                Assert.Equal(((byte)1, 1u, 30.05, 30.0), (got.Up, got.Exposure, got.UpSince, got.Origin));
            }
        }

        /// <summary>
        /// ⭐ CE-3525 — the two target-mechanism egress scans build their query ONCE per world, never per scan: a build allocates and walks the candidate index on the live world's egress path (the method a split run
        /// crashed in, <c>QueryCandidateIndex.Build</c>). Steady state 0 B (two back-to-back 1000-scan windows after warm-up; the second must be 0). 🔴 Red-proof: <c>QueryOf</c> building each time ⇒ bytes per scan ⇒ red.
        /// </summary>
        [Fact]
        public void TheTwoEgressScans_AllocateNothing_InTheSteadyState()
        {
            var (w, _, _) = Node(90, withMechanism: true);
            using (w)
            {
                var mech = new EntityTargetMechanismEgressTranslator(participant: null);
                var sched = new EntityTargetScheduleEgressTranslator(participant: null);
                mech.ScanAndPublish(w); sched.ScanAndPublish(w);
                Assert.Equal((1L, 1L), (mech.SentSampleCount, sched.SentSampleCount));   // each published the target once
                mech.ScanAndPublish(w); sched.ScanAndPublish(w);
                Assert.Equal((1L, 1L), (mech.SentSampleCount, sched.SentSampleCount));   // unchanged: nothing more
                for (int i = 0; i < 300; i++) { mech.ScanAndPublish(w); sched.ScanAndPublish(w); }
                long Window(Action scan) { long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) scan(); return GC.GetAllocatedBytesForCurrentThread() - before; }
                Action a = () => mech.ScanAndPublish(w), b = () => sched.ScanAndPublish(w);
                Window(a); Window(b);
                long a1 = Window(a), a2 = Window(a), b1 = Window(b), b2 = Window(b);
                Assert.True(a2 == 0 && b2 == 0, $"steady scans allocated mechanism {a1} / {a2} B, schedule {b1} / {b2} B (the second of each pair must be 0)");
            }
        }
    }
}
