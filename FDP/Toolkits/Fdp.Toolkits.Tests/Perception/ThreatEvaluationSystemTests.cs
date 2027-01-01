using System;
using System.Linq;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Perception.Systems;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// Unit tests for <see cref="ThreatEvaluationSystem"/>.
    /// Uses the IModuleSystem test pattern: EntityRepository cast to ISimulationView,
    /// ECB flushed and bus swapped after Execute.
    ///
    /// <para>
    /// Since the architectural refactor (CQRS sensor pipeline), <see cref="ThreatEvaluationSystem"/>
    /// reads <see cref="ActiveSensorTracks"/> (Brain cognitive buffer written by
    /// <c>SensorTrackStateIngressTranslator</c>) instead of the retired <c>TargetVisibleEvent</c>.
    /// </para>
    /// </summary>
    public class ThreatEvaluationSystemTests
    {
        // ── Helpers ──────────────────────────────────────────────────────────────────

        private static void FlushEcbAndSwap(ISimulationView view, EntityRepository world)
        {
            var ecb = (EntityCommandBuffer)view.GetCommandBuffer();
            ecb.Playback(world);
            world.Bus.SwapBuffers();
        }

        /// <summary>
        /// ⭐ <c>CE-2429</c> (Next_3 H-2) — on the live world the evaluation writes the memory IN PLACE: a seed a behaviour writes after it (an
        /// attack order designating its target) survives the frame's playback, and the evaluation's decay is visible at once. 📐 Live
        /// (ua-technical-scoot): the whole memory copy played back after the brain tick and erased the seed. 🔴 Red-proof: write through the
        /// command buffer again ⇒ the seed is gone after playback.
        /// </summary>
        [Fact]
        public unsafe void CE2429_ABehavioursSameFrameSeed_SurvivesTheEvaluation()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();
            var unit = world.CreateEntity();
            world.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var mem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref mem, entityId: Target(world), posX: 10f, posY: 20f, scoreBoost: 100f, tick: 0u);
            world.AddComponent(unit, mem);

            sys.Execute(view, 1.0f);                                                       // the evaluation (decay ⇒ changed)
            Assert.Equal(100f * (1f - PerceptionConstants.ThreatScoreDecayPerSecond), world.GetComponent<TargetMemory>(unit).Freshness[0], 3);   // visible at once
            long seeded = Target(world);
            ref var live = ref world.GetComponentRW<TargetMemory>(unit);                   // a behaviour seeds its named target, same frame
            TargetMemory.AddOrUpdateTarget(ref live, entityId: seeded, posX: 50f, posY: 60f, scoreBoost: 80f, tick: 1u);
            FlushEcbAndSwap(view, world);                                                  // the frame's playback

            var after = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(2, after.Count);
            Assert.True(after.EntityIds[0] == seeded || after.EntityIds[1] == seeded, "the same-frame seed survives the playback");
        }

        // ── Test 1: decay ─────────────────────────────────────────────────────────────

        [Fact]
        public unsafe void ThreatEvaluation_DecaysExistingScore_ByConstantFactor()
        {
            // Arrange
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = Quaternion.Identity,
            });

            // Seed TargetMemory with a single entry at score 100.
            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem,
                entityId:   Target(world),
                posX:       10f,
                posY:       20f,
                scoreBoost: 100f,
                tick:       0u);
            world.AddComponent(observer, initMem);

            // Act - 1-second tick; ThreatScoreDecayPerSecond = 0.1 -> factor = 0.9
            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            // Assert - score decayed from 100 to 90.
            const float expected = 100f * (1f - PerceptionConstants.ThreatScoreDecayPerSecond * 1.0f);
            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, resultMem.Count);
            Assert.Equal(expected, resultMem.Freshness[0]);
        }

        // ── Test 2: ActiveSensorTracks boost ─────────────────────────────────────────

        /// <summary>
        /// Verifies that an <see cref="ActiveSensorTracks"/> buffer causes
        /// <see cref="ThreatEvaluationSystem"/> to boost the threat score.
        /// Boost = 50 * deltaTime per active track per second.
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_BoostsScore_FromActiveSensorTracks()
        {
            // Arrange
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            long targetEntityId = Target(world);   // CE-3046 — a live target (a dead one is forgotten)

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new TargetMemory());

            // Add an ActiveSensorTracks buffer with one acquired track.
            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0]  = targetEntityId;
            tracks.PositionsX[0] = 30f;
            tracks.PositionsY[0] = 0f;
            tracks.Count = 1;
            world.AddComponent(observer, tracks);

            // Act - 1 second tick so boost = 50 * 1.0 = 50.
            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            // Assert - TargetMemory should have one entry with a positive score.
            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, resultMem.Count);
            Assert.Equal(targetEntityId, resultMem.EntityIds[0]);
            Assert.True(resultMem.Freshness[0] > 0f,
                "Score must be boosted when ActiveSensorTracks has acquired targets.");
            Assert.True(resultMem.Freshness[0] >= 49f,
                "Boost rate must be approximately 50 * deltaTime per second.");
        }

        /// <summary>
        /// ⭐ <c>CE-3453</c> (found by the animal feature scenarios, `2026-11-16`) — a CALM animal and an animal AREA never enter the target memory;
        /// a man and an ATTACKING animal (the guard dog, Dangerous) do. 🔴 Red-proof: drop the <c>NotAContact</c> skip ⇒ four entries. On a farm the
        /// cows, the hens and the area entities used to fill the 16 slots and evict every enemy as fast as he entered: nobody fired.
        /// </summary>
        [Fact]
        public unsafe void CE3453_ACalmAnimalAndAnAnimalArea_AreNoContact_AManAndADangerousDogAre()
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) world.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalArea>()) world.RegisterComponent<Fdp.Toolkit.Animals.AnimalArea>();
            var view = (ISimulationView)world;
            var sys  = new ThreatEvaluationSystem();
            var man = world.CreateEntity();
            var cow = world.CreateEntity();
            world.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState());
            var area = world.CreateEntity();
            world.AddComponent(area, new Fdp.Toolkit.Animals.AnimalArea { Species = Fdp.Toolkit.Animals.AnimalSpecies.Cattle, Count = 8 });
            var dog = world.CreateEntity();
            world.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Flags = Fdp.Toolkit.Animals.AnimalFlags.Dangerous });

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new TargetMemory());
            var tracks = new ActiveSensorTracks();
            var seen = new[] { man, cow, area, dog };
            for (int i = 0; i < seen.Length; i++) { tracks.EntityIds[i] = (long)seen[i].PackedValue; tracks.PositionsX[i] = 10f * (i + 1); }
            tracks.Count = seen.Length;
            world.AddComponent(observer, tracks);

            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            var mem = world.GetComponent<TargetMemory>(observer);
            var held = new System.Collections.Generic.List<long>();
            for (int i = 0; i < mem.Count; i++) held.Add(mem.EntityIds[i]);
            Assert.Equal(2, mem.Count);
            Assert.Contains((long)man.PackedValue, held);
            Assert.Contains((long)dog.PackedValue, held);
        }

        // ── Test 3: CE-3046 — a faded entry no sensor tracks is FORGOTTEN ───────────

        /// <summary>
        /// ⭐ CE-3046 — once a score fades below <see cref="PerceptionConstants.ForgetThreatScore"/> and no sensor tracks the
        /// target, the entry is removed. 🔴 It used to be retained forever ("Phase 2 policy"), so a long scenario filled the
        /// table with dead and long-lost targets.
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_FadedUntrackedEntry_IsForgotten_CE3046()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });

            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: Target(world), posX: 0f, posY: 0f, scoreBoost: 1.0f, tick: 0u);
            world.AddComponent(observer, initMem);

            // Apply dt large enough to drive score to 0.
            float dt = 1f / PerceptionConstants.ThreatScoreDecayPerSecond; // 10 seconds

            sys.Execute(view, dt);
            FlushEcbAndSwap(view, world);

            Assert.Equal(0, world.GetComponent<TargetMemory>(observer).Count);
        }

        /// <summary>
        /// ⭐⭐ CE-2371 (AQ104 D, R-2079) — an ALERTED contact (a lease his task renews) is not forgotten while the lease runs: it is held at
        /// the forget line, still remembered; once the lease lapses the next fade forgets it as before. 🔴 Red-proof: the lease check
        /// dropped from the forget step ⇒ it is forgotten at once.
        /// </summary>
        [Fact]
        public unsafe void CE2371_AnAlertedContact_IsNotForgotten_WhileTheLeaseRuns()
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.IsComponentTypeRegistered<Alerted>()) world.RegisterComponent<Alerted>();
            var view = (ISimulationView)world;
            var sys  = new ThreatEvaluationSystem();
            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            long id = Target(world);
            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: id, posX: 0f, posY: 0f, scoreBoost: 1.0f, tick: 0u);
            world.AddComponent(observer, initMem);
            world.SetSingleton(new GlobalTime { TotalTime = 100.0, DeltaTime = 0.1f, TimeScale = 1f, FrameNumber = 1000 });
            Assert.True(Alerts.Pin(world, observer, id, 100.0));

            sys.Execute(view, 1f / PerceptionConstants.ThreatScoreDecayPerSecond);   // drives the score to 0
            FlushEcbAndSwap(view, world);
            var mem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, mem.Count);
            Assert.Equal(PerceptionConstants.ForgetThreatScore, mem.Freshness[0]);

            world.SetSingleton(new GlobalTime { TotalTime = 100.0 + Alerts.LeaseSeconds + 0.1, DeltaTime = 0.1f, TimeScale = 1f, FrameNumber = 1030 });
            sys.Execute(view, 1f / PerceptionConstants.ThreatScoreDecayPerSecond);
            FlushEcbAndSwap(view, world);
            Assert.Equal(0, world.GetComponent<TargetMemory>(observer).Count);   // the lease lapsed: forgotten as before
        }

        private struct PinOtherJob : Fdp.Core.Jobs.IEntityBatchJob
        {
            public EntityRepository Repo;
            public Entity Other;
            public long Id;
            public void Execute(Entity e, int index, Fdp.Core.Jobs.BatchContext ctx)
            {
                s_pinned = Alerts.Pin(Repo, Other, Id, 100.0);                   // a squad's play pins its MEMBER — another entity
                // ⭐ CE-13458 — the rail's OWN probe reads the member in the phase; under HROT_READ_CHECK=1 that undeclared cross-entity read threw (seen by aero).
                //   ⭐ The job claims him for the probe only (F-11), AFTER the pin: Pin defers on the phase itself (Defers), not on ownership, so the check is unchanged
                if (Fdp.Core.ParallelReadCheck.Active) Fdp.Core.ParallelReadCheck.OwnAlso(Other);
                s_idInPhase = Repo.GetComponent<Alerted>(Other).Id0;              // what the member holds during the phase
            }
            public void ApplyDeferred(EntityRepository repo, in Fdp.Core.Jobs.Deferred d) { }
        }
        private static bool s_pinned;
        private static long s_idInPhase;

        /// <summary>
        /// ⭐⭐ CE-13412 (R-4212) — a pin on ANOTHER man inside the per-entity parallel phase is a FOLLOW-UP: nothing of his is touched in the phase, and
        /// after it his lease is there. 📐 bc-room-clear under HROT_READ_CHECK=1 crashed on `ClearRoomPlay → AreaAlert.KeepInArea → Alerts.Pin`.
        /// ⚠ The member already HAS an <c>Alerted</c> (an add is deferred by the repository anyway, so only a held one shows the in-phase write).
        /// 🔴 Red-proof (compiling): the deferral dropped ⇒ the pin writes the member inside the phase ⇒ his slot holds the id in the phase ⇒ red.
        /// </summary>
        [Fact]
        public void CE13412_APinOnAnotherMan_InsideTheParallelPhase_IsAFollowUp()
        {
            bool was = Fdp.Core.Jobs.ParallelEntities.Enabled;
            Fdp.Core.Jobs.ParallelEntities.Enabled = true;
            try
            {
                var world = PerceptionTestWorldFactory.Create();
                if (!world.IsComponentTypeRegistered<Alerted>()) world.RegisterComponent<Alerted>();
                var squad = world.CreateEntity();
                var member = world.CreateEntity();
                world.AddComponent(member, new Alerted());                             // he holds an (empty) table already
                long id = Target(world);
                s_pinned = false; s_idInPhase = -1;
                Fdp.Core.Jobs.ParallelEntities.Run(world, new[] { squad }, 1, new PinOtherJob { Repo = world, Other = member, Id = id });
                Assert.True(s_pinned);
                Assert.Equal(0L, s_idInPhase);                                      // ⛔ not written in the phase
                Assert.Equal(id, world.GetComponent<Alerted>(member).Id0);
                Assert.Equal(100.0 + Alerts.LeaseSeconds, world.GetComponent<Alerted>(member).Until0, 3);
            }
            finally { Fdp.Core.Jobs.ParallelEntities.Enabled = was; }
        }

        /// <summary>⭐ CE-3046 — a target that no longer exists is forgotten at once, whatever its score.</summary>
        [Fact]
        public unsafe void ThreatEvaluation_DeadTarget_IsForgotten_CE3046()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            long alive = Target(world);
            var gone   = world.CreateEntity();
            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: alive, posX: 0f, posY: 0f, scoreBoost: 100f, tick: 0u);
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: (long)gone.PackedValue, posX: 0f, posY: 0f, scoreBoost: 400f, tick: 0u);
            world.AddComponent(observer, initMem);
            world.DestroyEntity(gone);

            sys.Execute(view, 0.1f);
            FlushEcbAndSwap(view, world);

            var mem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, mem.Count);
            Assert.Equal(alive, mem.EntityIds[0]);
        }

        /// <summary>⭐ CE-3046 — a faded entry a sensor STILL tracks is kept (it is boosted back up).</summary>
        [Fact]
        public unsafe void ThreatEvaluation_FadedButTrackedEntry_IsKept_CE3046()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            long id = Target(world);
            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: id, posX: 0f, posY: 0f, scoreBoost: 0.01f, tick: 0u);
            world.AddComponent(observer, initMem);
            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0] = id;
            tracks.Count = 1;
            world.AddComponent(observer, tracks);

            sys.Execute(view, 0.001f);   // boost 0.05: still under the forget threshold
            FlushEcbAndSwap(view, world);

            Assert.Equal(1, world.GetComponent<TargetMemory>(observer).Count);
        }

        // ── ⭐ CE-3063 — anonymous (heard) contacts (DESIGN_Thermal_And_Acoustic_Sensing §5.1, §6 D′–D″, §6.1a) ──────────

        private static (EntityRepository world, ISimulationView view, ThreatEvaluationSystem sys, Entity unit) HearingWorld()
        {
            var world = PerceptionTestWorldFactory.Create();
            if (!world.Bus.IsRegistered<SoundContactEvent>()) world.RegisterEvent<SoundContactEvent>();
            var unit = world.CreateEntity();
            world.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(unit, new TargetMemory());
            return (world, world, new ThreatEvaluationSystem(), unit);
        }

        private static void Hear(EntityRepository world, Entity unit, float x, float y, float radius, byte cls)
        {
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = x, Y = y, Radius = radius, Kind = 2, SourceClass = cls });
            world.Bus.SwapBuffers();
        }

        private const byte Footsteps = 1, TrackedEngine = 3, SmallArms = 4;

        /// <summary>⭐ Acceptance 1 — a shot heard 200 m north is ONE anonymous contact there; repeated shots keep ONE and shrink it.</summary>
        [Fact]
        public unsafe void AHeardShot_IsOneAnonymousContact_AndRepeatsShrinkIt_CE3063()
        {
            var (world, view, sys, unit) = HearingWorld();

            Hear(world, unit, 3f, 200f, radius: 30f, SmallArms);          // 0.15 × 200 m
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            var mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(1, mem.Count);
            Assert.True(TargetMemory.IsAnonymous(in mem, 0));
            Assert.True(mem.EntityIds[0] < 0, "a synthetic negative id, never an entity");
            Assert.Equal(30f, mem.Radius[0]);
            Assert.Equal(SmallArms, mem.SourceClass[0]);
            Assert.Equal((byte)SensorModality.Acoustic, mem.Modalities[0]);
            long id = mem.EntityIds[0];

            Hear(world, unit, -4f, 196f, radius: 30f, SmallArms);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(1, mem.Count);
            Assert.Equal(id, mem.EntityIds[0]);                                // the SAME contact, followable across ticks
            Assert.True(mem.Radius[0] < 30f, $"fusing two estimates narrows the contact (radius {mem.Radius[0]})");
        }

        /// <summary>⭐ K3 — the class guards fusing: footsteps never fuse with a tank engine.</summary>
        [Fact]
        public void IncompatibleClasses_DoNotFuse_CE3063()
        {
            var (world, view, sys, unit) = HearingWorld();
            Hear(world, unit, 0f, 100f, 20f, Footsteps);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            Hear(world, unit, 2f, 101f, 20f, TrackedEngine);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            Assert.Equal(2, world.GetComponent<TargetMemory>(unit).Count);
        }

        /// <summary>⭐ Acceptance 2 — seeing the shooter inside the circle turns the contact INTO the shooter: no duplicate.</summary>
        [Fact]
        public unsafe void ASightingInsideTheCircle_AbsorbsTheHeardContact_CE3063()
        {
            var (world, view, sys, unit) = HearingWorld();
            Hear(world, unit, 0f, 200f, 30f, SmallArms);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);

            long shooter = Target(world);
            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0] = shooter; tracks.PositionsX[0] = 10f; tracks.PositionsY[0] = 190f; tracks.Count = 1;
            world.AddComponent(unit, tracks);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);

            var mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(1, mem.Count);
            Assert.Equal(shooter, mem.EntityIds[0]);
            Assert.False(TargetMemory.IsAnonymous(in mem, 0));
            Assert.Equal(SmallArms, mem.SourceClass[0]);                       // what it sounded like is kept
        }

        /// <summary>⭐ A heard contact is not an entity: it is never forgotten as "dead", only by fading; and the first one
        /// is the unit's FirstThreat (K2).</summary>
        [Fact]
        public void AHeardContact_FadesButIsNotDead_AndIsAFirstThreat_CE3063()
        {
            var (world, view, sys, unit) = HearingWorld();
            Hear(world, unit, 0f, 50f, 8f, SmallArms);
            sys.Execute(view, 0.1f);
            var ecb = (EntityCommandBuffer)view.GetCommandBuffer(); ecb.Playback(world);
            world.Bus.SwapBuffers();
            Assert.Contains(view.ReadEvents<SensorChangedEvent>().ToArray(), e => e.Unit == unit && e.What == SensorChange.FirstThreat);

            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            Assert.Equal(1, world.GetComponent<TargetMemory>(unit).Count);    // survives the dead-entity check

            sys.Execute(view, 60f); FlushEcbAndSwap(view, world);             // fades below the forget threshold
            Assert.Equal(0, world.GetComponent<TargetMemory>(unit).Count);
        }

        // ── ⭐ CE-2165 V8 — the AIR THREAT edge (DESIGN_Vehicle_Exposure_Cycle §8) ─────────────────────────────────────────

        private const byte Rotor = (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.Rotor;

        /// <summary>One tick; true when it raised <see cref="SensorChange.AirThreat"/> on <paramref name="unit"/>.</summary>
        private static bool TickRaisesAirThreat(EntityRepository world, ISimulationView view, ThreatEvaluationSystem sys, Entity unit)
        {
            sys.Execute(view, 0.1f);
            ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(world);
            world.Bus.SwapBuffers();
            return view.ReadEvents<SensorChangedEvent>().ToArray().Any(e => e.Unit == unit && e.What == SensorChange.AirThreat);
        }

        private static Entity Body(EntityRepository world, Fdp.Toolkit.Tkb.Domain.LocomotionClass cls)
        {
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = cls });
            return e;
        }

        private static unsafe void See(EntityRepository world, Entity unit, Entity target, float x, float y)
        {
            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0] = (long)target.PackedValue; tracks.PositionsX[0] = x; tracks.PositionsY[0] = y; tracks.Count = 1;
            if (world.HasComponent<ActiveSensorTracks>(unit)) world.SetComponent(unit, tracks); else world.AddComponent(unit, tracks);
        }

        /// <summary>
        /// ⭐⭐ <c>V8_AHeardDrone_Raises_AirThreat</c> — rotors heard: <see cref="SensorChange.AirThreat"/>; the same rotors heard again (one
        /// fused contact) do not raise it again; a SECOND drone heard elsewhere does; a heard rifle never does. 🔴 Red-proof: count new
        /// slots of any class and the rifle raises it.
        /// </summary>
        [Fact]
        public void V8_AHeardDrone_Raises_AirThreat()
        {
            var (world, view, sys, unit) = HearingWorld();
            Hear(world, unit, 0f, 100f, 15f, Rotor);
            Assert.True(TickRaisesAirThreat(world, view, sys, unit), "rotors heard: an air threat");
            Hear(world, unit, 3f, 98f, 15f, Rotor);
            Assert.False(TickRaisesAirThreat(world, view, sys, unit), "the same drone heard again is the same contact");
            Hear(world, unit, 300f, 0f, 40f, Rotor);
            Assert.True(TickRaisesAirThreat(world, view, sys, unit), "a second drone");
            Hear(world, unit, -200f, 0f, 30f, SmallArms);
            Assert.False(TickRaisesAirThreat(world, view, sys, unit), "a rifle is not an air threat");
        }

        /// <summary>
        /// ⭐⭐ <c>V8_ASeenFlyer_Raises_AirThreat</c> — a SEEN contact whose body moves in the Air domain (a rotorcraft) raises it, a seen tank
        /// does not; and a drone first HEARD, then SEEN inside its circle (the sighting absorbs the heard slot) is ONE alarm, not two.
        /// </summary>
        [Fact]
        public void V8_ASeenFlyer_Raises_AirThreat_ATankDoesNot_AndHeardThenSeenIsOneAlarm()
        {
            var (world, view, sys, unit) = HearingWorld();
            See(world, unit, Body(world, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Tracked), 50f, 0f);
            Assert.False(TickRaisesAirThreat(world, view, sys, unit), "a tank is not an air threat");

            var (w2, v2, s2, u2) = HearingWorld();
            See(w2, u2, Body(w2, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft), 50f, 0f);
            Assert.True(TickRaisesAirThreat(w2, v2, s2, u2), "a seen drone is an air threat");

            var (w3, v3, s3, u3) = HearingWorld();
            Hear(w3, u3, 0f, 200f, 30f, Rotor);
            Assert.True(TickRaisesAirThreat(w3, v3, s3, u3));
            See(w3, u3, Body(w3, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft), 10f, 190f);
            Assert.False(TickRaisesAirThreat(w3, v3, s3, u3), "heard, then seen: still one drone");
            Assert.Equal(1, w3.GetComponent<TargetMemory>(u3).Count);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2474</c> (Sensing §8.6d ②; 🔒 user: "Can't we somehow assign the sound position to the seen position of the enemy?") — he SEES a
        /// rifleman 40 m north and hears a shot whose estimate lands 8 m off him (within <see cref="TargetMemory.AttributeDegrees"/> of his bearing):
        /// the shot is HIS — one contact, the seen one, Acoustic added, the shot's token stamped. A shot from the east (off every seen bearing), a
        /// shot heard round a corner from a point AHEAD of him (⭐ CE-2484: a through-opening hearing is his only when he stands beyond its point), and
        /// footsteps from his bearing are NOT attributed: each is its own heard slot.
        /// 🔴 Red-proof: skip <c>AttributeToSeen</c> in the heard loop ⇒ 2 slots after the first shot.
        /// </summary>
        [Fact]
        public unsafe void CE2474_AShotFromTheBearingOfAManHeSees_IsThatMan()
        {
            var (world, view, sys, unit) = HearingWorld();
            var rifleman = world.CreateEntity();
            See(world, unit, rifleman, 0f, 40f);
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 6f, Y = 45f, Radius = 6f, Kind = 2, SourceClass = SmallArms, Sound = 31 });
            world.Bus.SwapBuffers();
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            var mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(1, mem.Count);
            Assert.Equal((long)rifleman.PackedValue, mem.EntityIds[0]);
            Assert.True((mem.Modalities[0] & (byte)SensorModality.Acoustic) != 0, "heard as well as seen");
            Assert.Equal(31L, mem.SoundIds[0]);

            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 60f, Y = 0f, Radius = 9f, Kind = 2, SourceClass = SmallArms, Sound = 32 });
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 0f, Y = 60f, Radius = 6f, Kind = 2, SourceClass = SmallArms, Sound = 33, Via = 1 });   // beyond him
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 0f, Y = 300f, Radius = 40f, Kind = 1, SourceClass = Footsteps });
            world.Bus.SwapBuffers();
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            mem = world.GetComponent<TargetMemory>(unit);
            int heard = 0;
            for (int i = 0; i < mem.Count; i++) if (TargetMemory.IsAnonymous(in mem, i)) heard++;
            Assert.Equal(3, heard);

            // ⭐ CE-2484 — a shot heard THROUGH AN OPENING 20 m ahead and 30° off his bearing (inside 45°), the seen rifleman beyond it: it is HIS
            int before = world.GetComponent<TargetMemory>(unit).Count;
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 10f, Y = 17.3f, Radius = 3f, Kind = 2, SourceClass = SmallArms, Sound = 34, Via = 1 });
            world.Bus.SwapBuffers();
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(before, mem.Count);
            int slot = -1; for (int i = 0; i < mem.Count; i++) if (mem.EntityIds[i] == (long)rifleman.PackedValue) slot = i;
            Assert.Equal(34L, mem.SoundIds[slot]);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2490</c> (Sensing §8.6g; 🔒 user: "its the timing that binds the visual muzzle flash with the sound from side doors") — 📐 pe-house-shot:
        /// he SEES the rifleman 40 m north and hears his shot round a door to the EAST (off every seen bearing, the point nearer than him): he saw the
        /// flash at the bang, so it is HIS — one contact. The same doorway bang fired by a man he does NOT see stays anonymous, and so does a bang of
        /// the rifleman's 5 s old (the flash binds only the same instant). 🔴 Red-proof: skip the flash binding ⇒ 2 slots after the first shot.
        /// </summary>
        [Fact]
        public unsafe void CE2490_AShotHeardRoundADoor_FromAManHeSawFire_IsThatMan()
        {
            var (world, view, sys, unit) = HearingWorld();
            var rifleman = world.CreateEntity();
            var unseen   = world.CreateEntity();
            See(world, unit, rifleman, 0f, 40f);
            var ring = Fdp.Toolkit.Perception.Signatures.SoundEmissionRing.Of(world);
            long Bang(Entity by, double at) => ring.Append(new Fdp.Toolkit.Perception.Signatures.SoundEmission
                { Source = by.PackedValue, Kind = 2, Class = SmallArms, Time = (SimInstant)at });
            long his = Bang(rifleman, 0), theirs = Bang(unseen, 0), stale = Bang(rifleman, -5);

            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 3f, Y = 0f, Radius = 1f, Kind = 2, SourceClass = SmallArms, Sound = his, Via = 1 });
            world.Bus.SwapBuffers();
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            var mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(1, mem.Count);
            Assert.Equal((long)rifleman.PackedValue, mem.EntityIds[0]);
            Assert.Equal(his, mem.SoundIds[0]);

            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 3f, Y = 0f, Radius = 1f, Kind = 2, SourceClass = SmallArms, Sound = theirs, Via = 1 });
            world.Bus.Publish(new SoundContactEvent { Observer = unit, X = 6f, Y = 0f, Radius = 1f, Kind = 2, SourceClass = SmallArms, Sound = stale, Via = 1 });
            world.Bus.SwapBuffers();
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            mem = world.GetComponent<TargetMemory>(unit);
            int heard = 0;
            for (int i = 0; i < mem.Count; i++) if (TargetMemory.IsAnonymous(in mem, i)) heard++;
            Assert.Equal(2, heard);
        }

        /// <summary>⭐ K3 — danger of a heard slot is read from its class (there is no entity to read).</summary>
        [Fact]
        public void TheDangerOfAHeardSlot_ComesFromItsClass_CE3063()
        {
            var (world, view, sys, unit) = HearingWorld();
            Hear(world, unit, 0f, 50f, 8f, Footsteps);
            sys.Execute(view, 0.1f); FlushEcbAndSwap(view, world);
            var mem = world.GetComponent<TargetMemory>(unit);
            Assert.Equal(ThreatDanger.OfClass(Footsteps), ThreatDanger.OfSlot(view, unit, in mem, 0));
            Assert.True(ThreatDanger.OfClass(Footsteps) < ThreatDanger.OfClass(TrackedEngine));
        }

        /// <summary>
        /// ⭐ <c>CE-2326</c> (R-3030; Peek and Fire §11.6a) — a SEEN person's logical stance is remembered with his slot, so a blind
        /// burst at his spot later is aimed as at that body; a man only HEARD, and a vehicle (it has a hull, no stance), stay unknown.
        /// 🔴 Red-proof: stamp 0 ⇒ the crouched man reads unknown.
        /// </summary>
        [Fact]
        public void CE2326_ASeenMansStance_IsRemembered_AHeardOneAndAVehiclesAreNot()
        {
            var world = PerceptionTestWorldFactory.Create();
            world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            world.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var view = (ISimulationView)world;

            Entity Body(Vector3 at)
            {
                var e = world.CreateEntity();
                world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                return e;
            }
            var seen  = Body(new Vector3(30f, 0f, 0f));
            world.AddComponent(seen, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
            var heard = Body(new Vector3(40f, 0f, 0f));
            world.AddComponent(heard, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });
            var truck = Body(new Vector3(50f, 0f, 0f));
            world.AddComponent(truck, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2f, Height = 2.4f });

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new TargetMemory());
            var tracks = new ActiveSensorTracks();
            unsafe
            {
                tracks.EntityIds[0] = (long)seen.PackedValue;  tracks.Modalities[0] = (byte)SensorModality.Visual;
                tracks.EntityIds[1] = (long)heard.PackedValue; tracks.Modalities[1] = (byte)SensorModality.Acoustic;
                tracks.EntityIds[2] = (long)truck.PackedValue; tracks.Modalities[2] = (byte)SensorModality.Visual;
            }
            tracks.Count = 3;
            world.AddComponent(observer, tracks);

            new ThreatEvaluationSystem().Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            var mem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, StanceOf(mem, seen));
            Assert.Null(StanceOf(mem, heard));
            Assert.Null(StanceOf(mem, truck));
        }

        private static unsafe Fdp.Toolkit.Tkb.Domain.StanceId? StanceOf(TargetMemory mem, Entity e)
        {
            for (int i = 0; i < mem.Count; i++) if (mem.EntityIds[i] == (long)e.PackedValue) return TargetMemory.StanceSeen(in mem, i);
            Assert.Fail($"{e} not remembered");
            return null;
        }

        private static long Target(EntityRepository world) => (long)world.CreateEntity().PackedValue;

        // ── Test 4: no crash with no TargetMemory entities ───────────────────────────

        [Fact]
        public void ThreatEvaluation_DoesNotCrash_WithNoTargetMemoryEntities()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var ex = Record.Exception(() =>
            {
                sys.Execute(view, 1.0f);
                FlushEcbAndSwap(view, world);
            });

            Assert.Null(ex);
        }

        // ── Test 5: decay only when no ActiveSensorTracks ────────────────────────────

        /// <summary>
        /// When an entity has <see cref="TargetMemory"/> but no <see cref="ActiveSensorTracks"/>,
        /// only decay is applied (no boost).
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_OnlyDecays_WhenNoActiveTracks()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });

            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: Target(world), posX: 1f, posY: 1f, scoreBoost: 100f, tick: 0u);
            world.AddComponent(observer, initMem);

            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            const float expected = 100f * (1f - PerceptionConstants.ThreatScoreDecayPerSecond * 1.0f);
            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, resultMem.Count);
            Assert.Equal(expected, resultMem.Freshness[0]);
        }

        // ── Test 6: decay and boost in one frame ─────────────────────────────────────

        /// <summary>
        /// Entity has both <see cref="TargetMemory"/> (with existing entry) and
        /// <see cref="ActiveSensorTracks"/> (matching that entry).
        /// System must apply decay and then boost in the same frame.
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_DecaysAndBoosts_WhenBothPresent()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            long targetId = Target(world);

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });

            var initMem = new TargetMemory();
            TargetMemory.AddOrUpdateTarget(ref initMem, entityId: targetId, posX: 5f, posY: 5f, scoreBoost: 100f, tick: 0u);
            world.AddComponent(observer, initMem);

            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0]  = targetId;
            tracks.PositionsX[0] = 5f;
            tracks.PositionsY[0] = 5f;
            tracks.Count = 1;
            world.AddComponent(observer, tracks);

            // dt=1s: decay factor=0.9, boost+=50*1=50 -> result = 100*0.9 + 50 = 140.
            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, resultMem.Count);
            Assert.Equal(targetId, resultMem.EntityIds[0]);
            Assert.True(resultMem.Freshness[0] > 90f,
                "Score must exceed the decay-only value (90) when ActiveSensorTracks is present.");
        }

        // ── Test 6b (P3D-206): boost records the live target's authoritative altitude ──

        /// <summary>
        /// When a live replica of the tracked target exists, <see cref="ThreatEvaluationSystem"/>
        /// must record that target's authoritative <c>SimTransform.Position.Z</c> into the
        /// observer's <see cref="TargetMemory.PositionsZ"/> slot.
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_RecordsLiveTargetAltitude_IntoPositionsZ()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            // Live target at altitude 12.5 m.
            var target = world.CreateEntity();
            world.AddComponent(target, new SimTransform { Position = new Vector3(5f, 5f, 12.5f), Rotation = Quaternion.Identity });

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new TargetMemory());

            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0]  = (long)target.PackedValue;
            tracks.PositionsX[0] = 5f;
            tracks.PositionsY[0] = 5f;
            tracks.Count = 1;
            world.AddComponent(observer, tracks);

            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(1, resultMem.Count);
            Assert.Equal((long)target.PackedValue, resultMem.EntityIds[0]);
            Assert.Equal(12.5f, resultMem.PositionsZ[0]); // authoritative altitude recorded
        }

        // ── Test 8: multiple active tracks all boost ─────────────────────────────────

        /// <summary>
        /// Verifies that all entries in <see cref="ActiveSensorTracks"/> receive a
        /// continuous boost when <see cref="ThreatEvaluationSystem"/> executes.
        /// </summary>
        [Fact]
        public unsafe void ThreatEvaluation_BoostsAllActiveTracks()
        {
            var world = PerceptionTestWorldFactory.Create();
            var view  = (ISimulationView)world;
            var sys   = new ThreatEvaluationSystem();

            var observer = world.CreateEntity();
            world.AddComponent(observer, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            world.AddComponent(observer, new TargetMemory());

            // Two active tracks.
            var tracks = new ActiveSensorTracks();
            tracks.EntityIds[0]  = Target(world);
            tracks.PositionsX[0] = 10f;
            tracks.PositionsY[0] = 0f;
            tracks.EntityIds[1]  = Target(world);
            tracks.PositionsX[1] = 20f;
            tracks.PositionsY[1] = 0f;
            tracks.Count = 2;
            world.AddComponent(observer, tracks);

            sys.Execute(view, 1.0f);
            FlushEcbAndSwap(view, world);

            var resultMem = world.GetComponent<TargetMemory>(observer);
            Assert.Equal(2, resultMem.Count);
            Assert.True(resultMem.Freshness[0] > 0f, "First track must have positive threat score.");
            Assert.True(resultMem.Freshness[1] > 0f, "Second track must have positive threat score.");
        }
    }
}