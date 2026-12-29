using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Perception.Events;
using Fdp.Toolkit.Perception.LineOfSight;
using Fdp.Toolkit.Perception.Sensors;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Perception.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3260</c> (BR-7, DA-3, R-2035; docs/DESIGN_Sensors_And_Doctrine.md §5.7) — ACQUISITION TIME BY EXPOSURE: a seen man becomes
    /// a contact after a dwell that grows with range and with how few of his body points show, and shrinks with the observer's proficiency;
    /// 0 for a fully exposed man within 100 m.
    /// </summary>
    public sealed class AcquisitionTests
    {
        /// <summary>AQ-2 — the delays the frame names: 0 fully exposed within 100 m; one of three points at 300 m later than fully exposed
        /// there; an Elite observer quicker, an Untrained one slower.</summary>
        [Fact]
        public void CE3260_TheDelay_GrowsWithRangeAndHiddenPoints_ShrinksWithProficiency()
        {
            Assert.Equal(0f, Acquisition.DelaySeconds(50f, 1f, 1f));
            Assert.Equal(0f, Acquisition.DelaySeconds(100f, 1f, 1f));
            float full300 = Acquisition.DelaySeconds(300f, 1f, 1f), third300 = Acquisition.DelaySeconds(300f, 1f / 3f, 1f);
            Assert.Equal(1f, full300, 3);
            Assert.Equal(2f * (0.5f + 2f / 3f), third300, 3);
            Assert.True(third300 > full300);
            Assert.True(Acquisition.DelaySeconds(300f, 1f / 3f, 0.7f) < third300);
            Assert.True(Acquisition.DelaySeconds(300f, 1f / 3f, 1.8f) > third300);
        }

        /// <summary>AQ-3 — the exposure rides the result's flags; a result with none (another sensor's) carries none and waits for nothing.</summary>
        [Fact]
        public void CE3260_TheExposure_RidesTheResult_AndOnlyASightTestedResultWaits()
        {
            var r = new EqsResult { EntityId = 7 };
            Assert.False(Acquisition.Carries(in r));
            Assert.Equal(0f, Acquisition.DwellOf(in r, 400f, 1f));   // a radar at 400 m: acquired the tick it is seen, as before
            Acquisition.Encode(ref r, 1, 3);
            Assert.True(Acquisition.Carries(in r));
            Assert.Equal(1f / 3f, Acquisition.ExposureOf(in r), 4);
            Assert.True(Acquisition.DwellOf(in r, 400f, 1f) > 0f);
        }

        /// <summary>
        /// AQ-4 — a 1.2 m wall a metre in front of a standing man hides his low and middle points: the sight test sees ONE of his three.
        /// The visual sensor's sight test writes that 1 of 3 into the result. ✅ Red-proofs: <c>VisiblePoints</c> stopping at the first clear
        /// point ⇒ the open case reads 1 of 3 ⇒ red; the sight test not encoding ⇒ the exposure reads 1 ⇒ red.
        /// </summary>
        [Fact]
        public void CE3260_AWallBeforeHim_ShowsOneOfHisThreePoints_TheOpenShowsAll()
        {
            var world = PerceptionTestWorldFactory.Create();
            world.RegisterComponent<PhysicsCollider>();
            var obs = world.CreateEntity();
            world.AddComponent(obs, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var man = world.CreateEntity();
            world.AddComponent(man, new SimTransform { Position = new Vector3(10f, 0f, 0f), Rotation = Quaternion.Identity });
            var los = new TerrainWorldLosStrategy(() => (TerrainWorld?)null,
                (v, e) => v.HasComponent<PhysicsCollider>(e) ? v.GetComponentRO<PhysicsCollider>(e).Radius : 0f,
                (v, e) => v.HasComponent<PhysicsCollider>(e) ? 1.2f : 0f);
            ISimulationView view = world;

            los.BeginBatch(view);
            Assert.Equal(3, ((ILosStrategy)los).VisiblePoints(view, obs, man, out int open));
            Assert.Equal(3, open);

            var wall = world.CreateEntity();
            world.AddComponent(wall, new SimTransform { Position = new Vector3(9f, 0f, 0f), Rotation = Quaternion.Identity });
            world.AddComponent(wall, new PhysicsCollider { Radius = 0.5f });
            los.BeginBatch(view);
            Assert.Equal(1, ((ILosStrategy)los).VisiblePoints(view, obs, man, out int total));
            Assert.Equal(3, total);
            Assert.True(los.IsVisible(view, obs, man));   // seen — his head shows

            // the visual sensor's sight test writes it into the result the memory stage reads
            var candidates = new[] { new EqsResult { EntityId = (long)man.PackedValue } };
            var sensor = new EqsSensor();
            new StrategySightTest(los).ExecuteBatch(obs, ref sensor, view, candidates);
            Assert.Equal((long)man.PackedValue, candidates[0].EntityId);
            Assert.Equal(1f / 3f, Acquisition.ExposureOf(in candidates[0]), 4);
            world.Dispose();
        }

        /// <summary>
        /// AQ-1 / AQ-5 — through the memory stage, at 10 Hz: a fully exposed man at 50 m is acquired the tick he is seen (as before); a man
        /// showing one of three points at 300 m is acquired only after ≈ 2.3 s of being seen; hidden longer than the lost threshold, he starts
        /// over. ✅ Red-proof: the dwell check removed from <c>ContactHysteresis</c> ⇒ the 300 m man is acquired at once ⇒ red.
        /// </summary>
        [Fact]
        public void CE3260_TheMemoryStage_AcquiresTheExposedManAtOnce_TheHalfHiddenOneAfterHisDwell_AndAHideResets()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SensorTag>();
            w.RegisterComponent<PartMetadata>();
            w.RegisterComponent<SensorContactList>();
            w.RegisterComponent<EqsSensor>();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterEvent<SensorTrackStateEvent>();
            var unit = w.CreateEntity();
            w.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var sensor = w.CreateEntity();
            w.AddComponent(sensor, new SensorTag { Kind = SensorModality.Visual });
            w.AddComponent(sensor, new PartMetadata { ParentEntity = unit });
            w.AddComponent(sensor, new EqsSensor());
            Entity Man(float x) { var e = w.CreateEntity(); w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity }); return e; }
            var near = Man(50f);
            var far = Man(300f);
            var stage = new SensorMemoryStage();
            uint tick = 0;
            double t = 0;

            SensorContactState StateOf(Entity target)
            {
                var list = w.GetComponentRO<SensorContactList>(sensor);
                unsafe { for (int i = 0; i < list.Count; i++) if (list.EntityIds[i] == (long)target.PackedValue) return (SensorContactState)list.State[i]; }
                return SensorContactState.Pending;
            }
            void See(params (Entity Who, int Clear)[] seen)
            {
                tick++; t += 0.1;
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f });
                var results = new EqsResult[seen.Length];
                for (int i = 0; i < seen.Length; i++)
                {
                    results[i] = new EqsResult { EntityId = (long)seen[i].Who.PackedValue };
                    Acquisition.Encode(ref results[i], seen[i].Clear, 3);
                }
                stage.Begin(w);
                stage.Observe(w, sensor, tick, results);
                using var cmd = new EntityCommandBuffer();
                stage.Flush(w, cmd);
                cmd.Playback(w);
            }

            See((near, 3), (far, 1));
            Assert.Equal(SensorContactState.Acquired, StateOf(near));   // fully exposed within 100 m: the same tick, as before
            Assert.NotEqual(SensorContactState.Acquired, StateOf(far));
            for (int i = 0; i < 21; i++) See((near, 3), (far, 1));       // 2.2 s seen
            Assert.NotEqual(SensorContactState.Acquired, StateOf(far));
            for (int i = 0; i < 3; i++) See((near, 3), (far, 1));        // 2.5 s ≥ 2.33 s
            Assert.Equal(SensorContactState.Acquired, StateOf(far));

            // he hides longer than the lost threshold, then shows again: lost, and the dwell starts over
            for (int i = 0; i <= (int)MathF.Ceiling(Fdp.Toolkit.Perception.Systems.ContactHysteresis.TrackLostSeconds / 0.1f) + 1; i++) See((near, 3));   // ⭐ CE-2620 — sim seconds
            Assert.Equal(SensorContactState.Lost, StateOf(far));
            See((near, 3), (far, 1));
            Assert.NotEqual(SensorContactState.Acquired, StateOf(far));
            w.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13030</c> (D-16) — a man watching the sky (<c>AirWatch.On</c>) acquires an AIRCRAFT after a quarter of the dwell; the same man off
        /// watch, and any other target, wait as before. 🔴 Red-proof: the factor's condition made false ⇒ the watched drone keeps its full dwell.
        /// </summary>
        [Fact]
        public void CE13030_AWatcherAcquiresAnAircraftAfterAQuarterOfTheDwell_NothingElseChanges()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SensorTag>();
            w.RegisterComponent<PartMetadata>();
            w.RegisterComponent<SensorContactList>();
            w.RegisterComponent<EqsSensor>();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            w.RegisterComponent<AirWatch>();
            w.RegisterEvent<SensorTrackStateEvent>();
            var unit = w.CreateEntity();
            w.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var sensor = w.CreateEntity();
            w.AddComponent(sensor, new SensorTag { Kind = SensorModality.Visual });
            w.AddComponent(sensor, new PartMetadata { ParentEntity = unit });
            w.AddComponent(sensor, new EqsSensor());
            Entity Target(Fdp.Toolkit.Tkb.Domain.LocomotionClass c)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(300f, 0f, 0f), Rotation = Quaternion.Identity });
                w.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = c });
                return e;
            }
            var drone = Target(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft);
            var man = Target(Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian);
            Assert.True(Fdp.Toolkit.Motion.Locomotions.IsAircraft((ISimulationView)w, drone));
            var stage = new SensorMemoryStage();
            uint tick = 0;

            (float Drone, float Man) Dwell()
            {
                var results = new[] { new EqsResult { EntityId = (long)drone.PackedValue }, new EqsResult { EntityId = (long)man.PackedValue } };
                for (int i = 0; i < results.Length; i++) Acquisition.Encode(ref results[i], 3, 3);
                stage.Begin(w);
                stage.Observe(w, sensor, ++tick, results);
                using var cmd = new EntityCommandBuffer();
                stage.Flush(w, cmd);
                cmd.Playback(w);
                var list = w.GetComponentRO<SensorContactList>(sensor);
                float d = -1f, m = -1f;
                unsafe
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list.EntityIds[i] == (long)drone.PackedValue) d = list.AcquireAfter[i];
                        if (list.EntityIds[i] == (long)man.PackedValue) m = list.AcquireAfter[i];
                    }
                }
                return (d, m);
            }

            var unmarked = Dwell();
            Assert.True(unmarked.Drone > 0f && unmarked.Man > 0f);
            w.AddComponent(unit, new AirWatch { On = 1 });
            var watching = Dwell();
            Assert.Equal(unmarked.Drone * 0.25f, watching.Drone, 4);
            Assert.Equal(unmarked.Man, watching.Man, 4);
            w.SetComponent(unit, new AirWatch { On = 0 });
            var off = Dwell();
            Assert.Equal(unmarked.Drone, off.Drone, 4);
            Assert.Equal(unmarked.Man, off.Man, 4);
            w.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3267</c> — the memory stage as the EQS solver runs it: on a MODULE SNAPSHOT of the world, re-taken each tick, its answers
        /// played back into the live world. A fully exposed man at 113 m (a dwell of ≈ 0.07 s) is acquired within two ticks. 📌 Found live by
        /// behaviors (ld-sentry-surprise, NOTE_Behaviors_To_Backend_Sight_Beyond_100m): a snapshot carried no clock, the stage read time 0,
        /// and every dwell above 0 — every man beyond 100 m — waited for ever. ✅ Red-proof: <c>CopyClockFrom</c> emptied ⇒ never ⇒ red.
        /// </summary>
        [Fact]
        public void CE3267_OnAModuleSnapshot_AnExposedManBeyond100m_IsAcquiredAfterHisDwell()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SensorTag>();
            w.RegisterComponent<PartMetadata>();
            w.RegisterComponent<SensorContactList>();
            w.RegisterComponent<EqsSensor>();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterEvent<SensorTrackStateEvent>();
            var unit = w.CreateEntity();
            w.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var sensor = w.CreateEntity();
            w.AddComponent(sensor, new SensorTag { Kind = SensorModality.Visual });
            w.AddComponent(sensor, new PartMetadata { ParentEntity = unit });
            w.AddComponent(sensor, new EqsSensor());
            var man = w.CreateEntity();
            w.AddComponent(man, new SimTransform { Position = new Vector3(0f, 113f, 0f), Rotation = Quaternion.Identity });
            var stage = new SensorMemoryStage();
            var snap = new EntityRepository();
            uint tick = 0;
            double t = 100.0;

            SensorContactState State()
            {
                var list = w.GetComponentRO<SensorContactList>(sensor);
                unsafe { for (int i = 0; i < list.Count; i++) if (list.EntityIds[i] == (long)man.PackedValue) return (SensorContactState)list.State[i]; }
                return SensorContactState.Pending;
            }
            void Solve()
            {
                tick++; t += 0.1;
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f });
                snap.SyncFrom(w);            // the provider's two steps
                snap.CopyClockFrom(w);
                var results = new[] { new EqsResult { EntityId = (long)man.PackedValue } };
                Acquisition.Encode(ref results[0], 3, 3);   // fully exposed
                stage.Begin(snap);
                stage.Observe(snap, sensor, tick, results);
                using var cmd = new EntityCommandBuffer();
                stage.Flush(snap, cmd);
                cmd.Playback(w);
            }

            Solve();
            Assert.NotEqual(SensorContactState.Acquired, State());   // a dwell above 0: not the tick he is first seen
            Solve();
            Solve();
            Assert.Equal(SensorContactState.Acquired, State());
            snap.Dispose();
            w.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13025</c> (Drone_War §9.1 DW-8) — the CONCEALMENT factor on the one delay: moving (or no known speed) × 1; still in the open × 1.25; camouflaged
        /// (his type's <c>Gen.Camouflage</c>) × 2 more for a VISUAL sensor and not for a thermal one; in a hole × 1.5 more; capped at × 4; and a man who FIRED in the last
        /// 10 s × 0 — given away. Through the memory stage: the still camouflaged man at 300 m showing one of three points waits 2.33 × 2.5 s, not 2.33 s.
        /// 🔴 Red-proof: the factor not applied in the memory stage ⇒ he is acquired at 2.5 s ⇒ red.
        /// </summary>
        [Fact]
        public void CE13025_TheConcealmentFactor_StillCamouflagedInAHole_MovingOrFiringGivesHimAway()
        {
            var w = new EntityRepository();
            w.RegisterComponent<SimTransform>();
            w.RegisterComponent<SimVelocity>();
            w.RegisterComponent<TkbIdentity>();
            w.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponAmmo>();
            w.RegisterComponent<SensorTag>();
            w.RegisterComponent<PartMetadata>();
            w.RegisterComponent<SensorContactList>();
            w.RegisterComponent<EqsSensor>();
            w.RegisterComponent<NetworkIdentity>();
            w.RegisterEvent<SensorTrackStateEvent>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var ghillie = new TkbTemplate("ghillie", 9801); ghillie.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CamouflageDto { Factor = 2f }); db.Register(ghillie);
            w.SetSingletonManaged<ITkbDatabase>(db);
            Entity Man(float x, bool camo, Vector3 v)
            {
                var e = w.CreateEntity();
                w.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = Quaternion.Identity });
                w.AddComponent(e, new SimVelocity { Linear = v });
                if (camo) w.AddComponent(e, new TkbIdentity { TkbType = (TkbTypeId)9801 });
                return e;
            }
            var walker = Man(300f, true, new Vector3(1.5f, 0f, 0f));
            var still = Man(300f, false, Vector3.Zero);
            var camo = Man(300f, true, Vector3.Zero);
            Assert.Equal(1f, Concealment.FactorOf(w, walker, SensorModality.Visual, 10.0));
            Assert.Equal(Concealment.StillOpen, Concealment.FactorOf(w, still, SensorModality.Visual, 10.0));
            Assert.Equal(Concealment.StillOpen * 2f, Concealment.FactorOf(w, camo, SensorModality.Visual, 10.0));
            Assert.Equal(Concealment.StillOpen, Concealment.FactorOf(w, camo, SensorModality.Thermal, 10.0));   // a thermal camera is not fooled
            var holed = Man(300f, true, Vector3.Zero);
            w.AddComponent(holed, new Fdp.Toolkit.Terrain.FightingPositionOccupant { Depth = 1.2f });
            Assert.Equal(MathF.Min(Concealment.StillOpen * 2f * Concealment.InHole, Concealment.MaxFactor), Concealment.FactorOf(w, holed, SensorModality.Visual, 10.0));
            var shooter = Man(300f, true, Vector3.Zero);
            var ammo = new Fdp.Toolkit.Combat.Components.WeaponAmmo { Count = 1 };
            ammo.SetBurst(0, 3, 4.0, 5.0, 0f, 0f);
            w.AddComponent(shooter, ammo);
            Assert.Equal(0f, Concealment.FactorOf(w, shooter, SensorModality.Visual, 10.0));                      // fired 5 s ago: given away
            Assert.Equal(Concealment.StillOpen * 2f, Concealment.FactorOf(w, shooter, SensorModality.Visual, 20.0));   // 15 s ago: hidden again

            // ⭐ CE-13025 fix (found by front-still-vs-recon) — on the perception SNAPSHOT (a world with no TKB singleton) the stage hands the live TKB in:
            //   the camouflage still counts (📐 live it read "none" and the ghillie man was acquired at 1.25×, not 2.5×)
            var snap = new EntityRepository();
            snap.RegisterComponent<SimVelocity>();
            snap.RegisterComponent<TkbIdentity>();
            snap.RegisterComponent<Fdp.Toolkit.Terrain.FightingPositionOccupant>();
            var snapCamo = snap.CreateEntity();
            snap.AddComponent(snapCamo, new SimVelocity());
            snap.AddComponent(snapCamo, new TkbIdentity { TkbType = (TkbTypeId)9801 });
            Assert.Equal(Concealment.StillOpen * 2f, Concealment.FactorOf(snap, snapCamo, SensorModality.Visual, 10.0, db, holes: true));
            snap.Dispose();

            // through the memory stage: the still camouflaged man, 1 of 3 points at 300 m — 2.33 s × 2.5 = 5.8 s
            var unit = w.CreateEntity();
            w.AddComponent(unit, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var sensor = w.CreateEntity();
            w.AddComponent(sensor, new SensorTag { Kind = SensorModality.Visual });
            w.AddComponent(sensor, new PartMetadata { ParentEntity = unit });
            w.AddComponent(sensor, new EqsSensor());
            var stage = new SensorMemoryStage();
            uint tick = 0; double t = 100;
            SensorContactState State()
            {
                var list = w.GetComponentRO<SensorContactList>(sensor);
                unsafe { for (int i = 0; i < list.Count; i++) if (list.EntityIds[i] == (long)camo.PackedValue) return (SensorContactState)list.State[i]; }
                return SensorContactState.Pending;
            }
            void See()
            {
                tick++; t += 0.1;
                w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f });
                var r = new[] { new EqsResult { EntityId = (long)camo.PackedValue } };
                Acquisition.Encode(ref r[0], 1, 3);
                stage.Begin(w); stage.Observe(w, sensor, tick, r);
                using var cmd = new EntityCommandBuffer();
                stage.Flush(w, cmd); cmd.Playback(w);
            }
            for (int i = 0; i < 26; i++) See();   // 2.6 s — an unconcealed one is acquired by now
            Assert.NotEqual(SensorContactState.Acquired, State());
            for (int i = 0; i < 35; i++) See();   // 6.1 s
            Assert.Equal(SensorContactState.Acquired, State());
            w.Dispose();
        }
    }
}
