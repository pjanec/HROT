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
                Assert.Equal((muscle.Up, muscle.Armed, muscle.Exposure, muscle.UpSince, muscle.Origin, muscle.DownReason), (got.Up, got.Armed, got.Exposure, got.UpSince, got.Origin, got.DownReason));
                Assert.Equal((TargetMechanism.PopUp, (byte)1, (byte)2, 3f, 10f), (got.Kind, got.FallsWhenHit, got.Count, got.Rise[0], got.Rise[1]));   // the schedule arrives with the state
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

        [Fact]
        public void ACourseWrittenSchedule_OnTheMuscle_ReachesTheBrainWithTheState()
        {
            var (brain, unit, map) = Node(82, withMechanism: true);
            using (brain)
            {
                var ingress = new EntityTargetMechanismIngressTranslator(participant: null, map);
                var running = new TargetMechanism { Kind = TargetMechanism.PopUp, FallsWhenHit = 1, Count = 1, Up = 1, Armed = 1, Exposure = 1, UpSince = 4.0 };
                running.Rise[0] = 0f; running.Hold[0] = 7f;   // the course wrote ONE exposure into it: rise at 0, hold 7
                var s = EntityTargetMechanismEgressTranslator.ToSample(82, running);
                using (var cmd = new EntityCommandBuffer()) { ingress.Apply(in s, cmd, brain); cmd.Playback(brain); }
                var got = brain.GetComponentRO<TargetMechanism>(unit);
                Assert.Equal(((byte)1, 0f, 7f, 4.0), (got.Count, got.Rise[0], got.Hold[0], got.UpSince));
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
