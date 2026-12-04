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
    
        // ── CE-3526 (marksmanship §25.1 BR-9) — a COURSE on the split ──────────────────────────────────────────────────────────────────────────────

        private static (EntityRepository World, Entity Controller, Entity Target, NetworkEntityMap Map) CourseNode(bool authored)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<TargetMechanism>();
            w.RegisterComponent<CourseProgress>();
            w.RegisterManagedComponent<CourseDefinition>();
            w.SetSingleton(new Fdp.Core.GlobalTime { TotalTime = 0d });
            var map = new NetworkEntityMap();
            var controller = w.CreateEntity(); w.AddComponent(controller, new NetworkIdentity { Value = 90 }); map.Register(90, controller);
            var target = w.CreateEntity(); w.AddComponent(target, new NetworkIdentity { Value = 91 }); map.Register(91, target);
            w.AddComponent(target, new TargetMechanism { Kind = TargetMechanism.PopUp });   // the pop-up (its own schedule arrives by 253 — here already built)
            if (authored)   // the brain loaded the course macro: the controller holds the definition and the empty progress
            {
                w.SetManagedComponent(controller, new CourseDefinition
                {
                    Rows = { new CourseRow { Target = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(91)), Start = 2f, Up = 8f, FallsWhenHit = true, Group = 1 } },
                    Shuffle = true, Seed = 7,
                });
                w.AddComponent(controller, new CourseProgress());
            }
            return (w, controller, target, map);
        }

        /// <summary>
        /// ⭐⭐ CE-3526 (BR-9a) — a REAL split: the muscle's copy of the course controller has NEITHER course component (the muscle loads no scenario — found by the first split run: no course
        /// started). The authored definition travels brain → muscle (rows, each target as its network id, shuffle, seed) and the muscle ADDS it with an empty progress; a sample before the controller
        /// exists WAITS; a repeated sample never resets a running course. ⭐ The definition egress sends once and is 0 B after (the record is immutable).
        /// 🔴 Red-proof: the ingress not adding <c>CourseProgress</c> ⇒ <c>CourseSystem</c> (it walks <c>With&lt;CourseProgress&gt;</c>) never runs the course ⇒ red.
        /// </summary>
        [Fact]
        public void CE3526_TheCourseDefinition_TravelsBrainToMuscleOnce_AndTheMuscleAddsItWithAnEmptyProgress()
        {
            var (brain, brainCtl, _, _) = CourseNode(authored: true);
            var (muscle, muscleCtl, _, muscleMap) = CourseNode(authored: false);
            using (brain) using (muscle)
            {
                Assert.False(muscle.HasManagedComponent<CourseDefinition>(muscleCtl));   // the premise: the muscle starts WITHOUT it
                var sample = EntityCourseDefinitionEgressTranslator.ToSample(90, ((Fdp.ModuleHost.Abstractions.ISimulationView)brain).GetManagedComponentRO<CourseDefinition>(brainCtl));
                Assert.Equal((91, 2f, 8f, (byte)1, 1, (byte)1, 7u), (sample.Rows[0].TargetNet, sample.Rows[0].Start, sample.Rows[0].Up, sample.Rows[0].FallsWhenHit, sample.Rows[0].Group, sample.Shuffle, sample.Seed));

                var waiting = new EntityCourseDefinitionIngressTranslator(participant: null, new NetworkEntityMap());   // the controller not built yet
                using (var cmd = new EntityCommandBuffer()) Assert.False(waiting.Apply(in sample, cmd, muscle));

                var ingress = new EntityCourseDefinitionIngressTranslator(participant: null, muscleMap);
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                var def = ((Fdp.ModuleHost.Abstractions.ISimulationView)muscle).GetManagedComponentRO<CourseDefinition>(muscleCtl);
                Assert.Equal((91, 2f, 8f, true, 1, true, 7u), (def.Rows[0].Target.Ref.NetworkId, def.Rows[0].Start, def.Rows[0].Up, def.Rows[0].FallsWhenHit, def.Rows[0].Group, def.Shuffle, def.Seed));
                Assert.True(muscle.HasComponent<CourseProgress>(muscleCtl));
                Assert.Equal((byte)0, muscle.GetComponentRO<CourseProgress>(muscleCtl).Built);

                muscle.GetComponentRW<CourseProgress>(muscleCtl).Built = 1;   // it runs on the muscle now; a repeated sample must not reset it
                using (var cmd = new EntityCommandBuffer()) { Assert.True(ingress.Apply(in sample, cmd, muscle)); cmd.Playback(muscle); }
                Assert.Equal((byte)1, muscle.GetComponentRO<CourseProgress>(muscleCtl).Built);
                Assert.Same(def, ((Fdp.ModuleHost.Abstractions.ISimulationView)muscle).GetManagedComponentRO<CourseDefinition>(muscleCtl));
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3526 (BR-9b) — where a course stands, written by the muscle's <c>CourseSystem</c>, reaches the brain's COPY whole — the shuffled order and every slot's state through the packed
        /// words, <c>Done</c> (what the brain's course trigger and checks read), the times — and the owner never takes its own sample back.
        /// 🔴 Red-proof: the ingress not unpacking <c>State</c> ⇒ the brain's row states stay Pending ⇒ red.
        /// </summary>
        [Fact]
        public void CE3526_TheMusclesCourseProgress_ReachesTheBrainWhole()
        {
            var running = new CourseProgress { Built = 1, Done = 1, Rows = 3, ActiveSlot = -1, NextSlot = 3, Origin = 1.5, NextRise = 20.25 };
            running.Order[0] = 2; running.Order[1] = 0; running.Order[2] = 1; running.Order[63] = 9;
            running.State[0] = CourseProgress.DownByHit; running.State[1] = CourseProgress.DownByTimeout; running.State[2] = CourseProgress.Skipped; running.State[40] = 4;
            var sample = EntityCourseProgressEgressTranslator.ToSample(90, running);
            var (brain, brainCtl, _, map) = CourseNode(authored: true);
            using (brain)
            {
                var ingress = new EntityCourseProgressIngressTranslator(participant: null, map);
                using (var cmd = new EntityCommandBuffer()) { ingress.Apply(in sample, cmd, brain); cmd.Playback(brain); }
                var got = brain.GetComponentRO<CourseProgress>(brainCtl);
                Assert.Equal((running.Built, running.Done, running.Rows, running.ActiveSlot, running.NextSlot, running.Origin, running.NextRise), (got.Built, got.Done, got.Rows, got.ActiveSlot, got.NextSlot, got.Origin, got.NextRise));
                for (int i = 0; i < CourseProgress.MaxRows; i++) { Assert.Equal(running.Order[i], got.Order[i]); Assert.Equal(running.State[i], got.State[i]); }
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3526 — the loop on the muscle: the replicated definition drives the muscle's ONE <c>CourseSystem</c> — it builds the order and, after the row's Start, writes the exposure into the
        /// row's target's mechanism (which 250 carries to the brain). ⭐ Without the replicated definition the course never starts (the split run's defect).
        /// </summary>
        [Fact]
        public void CE3526_TheReplicatedDefinition_RunsTheMusclesCourse_AndExposesTheRowsTarget()
        {
            var (brain, brainCtl, _, _) = CourseNode(authored: true);
            var (muscle, muscleCtl, muscleTarget, muscleMap) = CourseNode(authored: false);
            using (brain) using (muscle)
            {
                var system = new Fdp.Toolkit.Combat.Systems.CourseSystem();
                void Tick(double t) { muscle.SetSingleton(new Fdp.Core.GlobalTime { TotalTime = t }); system.Execute(muscle, 0.05f); }
                Tick(0.0); Tick(5.0);
                Assert.Equal((byte)0, muscle.GetComponentRO<TargetMechanism>(muscleTarget).Armed);   // no definition: nothing runs
                var sample = EntityCourseDefinitionEgressTranslator.ToSample(90, ((Fdp.ModuleHost.Abstractions.ISimulationView)brain).GetManagedComponentRO<CourseDefinition>(brainCtl));
                using (var cmd = new EntityCommandBuffer()) { new EntityCourseDefinitionIngressTranslator(participant: null, muscleMap).Apply(in sample, cmd, muscle); cmd.Playback(muscle); }
                Tick(6.0);   // builds the order: the first row may start at 6 + 2
                Assert.Equal((byte)1, muscle.GetComponentRO<CourseProgress>(muscleCtl).Built);
                Tick(8.1);
                var m = muscle.GetComponentRO<TargetMechanism>(muscleTarget);
                Assert.Equal(((byte)1, 8f), (m.Armed, m.Hold[0]));   // the row's exposure, written into its target on the muscle
                Assert.Equal(0, muscle.GetComponentRO<CourseProgress>(muscleCtl).ActiveSlot);
            }
        }
}
}
