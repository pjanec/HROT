using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Perception.Components;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Squad;
using Fdp.Toolkit.Utility;
using Xunit;

namespace Fdp.Toolkit.Tests.Utility
{
    /// <summary>
    /// Tests for all 17 Phase 1 standard input readers and the StandardInputIds hash constants.
    /// Success criteria: SC-P1-06-1 through SC-P1-06-5 and additional coverage.
    /// </summary>
    public class StandardInputReaderTests : IDisposable
    {
        private readonly UtilityTestWorld _world;

        public StandardInputReaderTests()
        {
            _world = new UtilityTestWorld();
            StandardInputs.RegisterAll();
        }

        public void Dispose()
        {
            UtilityInputReaderStore.Clear();
            _world.Dispose();
        }

        // ── helpers ─────────────────────────────────────────────────────────────

        private UtilityInputCtx MakeCtx(Entity self, Entity context = default, InputParams parms = default)
            => new UtilityInputCtx { Repo = _world.Repo, Self = self, Context = context, Params = parms };

        private static uint Fnv1a32(string name)
        {
            uint hash = 2166136261u;
            foreach (char c in name) { hash ^= (byte)c; hash *= 16777619u; }
            return hash;
        }

        // ── ⭐ CE-2071 — the EQS inputs read through UnitSensors.OfTemplate ─────────────────

        [Fact]
        public void CE2071_TwoSensorsOnOneTemplate_EqsTopScoreReadsTheCurrentRunsOwn()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>())
                repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>())
                repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>();
            const uint template = 0xC0FE2071u;
            var unit = repo.CreateEntity();
            repo.AddComponent(unit, new Fdp.Toolkit.Behavior.Components.BehaviorState { InstanceId = 5 });
            _world.SpawnEqsSensor(unit, template, topScore: 0.2f, count: 1, instanceId: 0);           // another run's, stale
            var mine = _world.SpawnEqsSensor(unit, template, topScore: 0.9f, count: 1, instanceId: 1);
            repo.AddComponent(mine, new Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart { OwnerInstanceId = 5 });

            var ctx = MakeCtx(unit, parms: new InputParams { BlueprintId = template });
            Assert.Equal(0.9f, StandardInputs.EqsTopScore(in ctx), 3);
            Assert.Equal(1f / 16f, StandardInputs.EqsResultCount(in ctx), 3);
        }

        /// <summary>⭐ CE-4652 — the posture's scoring sensor and the TakeCover branch's own (PeekAndFire) run ONE template for ONE run; the
        /// branch's fresh one takes the lowest free part id, and while it has not answered the cover score must still read the answered one.
        /// 📐 Live (uf-squad-under-fire): it read 0 ⇒ HoldProne for a tick ⇒ the branch released its sensor ⇒ TakeCover again — ~33 flips in
        /// 30 s and no aimed fire.</summary>
        [Fact]
        public void CE4652_TwoOfTheRunsOwnSensorsOnOneTemplate_TheAnsweredOneIsRead_NotAFreshOneWithALowerPartId()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>())
                repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>())
                repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart>();
            const uint template = 0xC0FE4652u;
            var unit = repo.CreateEntity();
            repo.AddComponent(unit, new Fdp.Toolkit.Behavior.Components.BehaviorState { InstanceId = 5 });
            var answered = _world.SpawnEqsSensor(unit, template, topScore: 0.9f, count: 1, instanceId: 3);
            repo.AddComponent(answered, new Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart { OwnerInstanceId = 5 });
            var fresh = repo.CreateEntity();   // the branch's own, made this tick: no answer yet, a LOWER part id (a freed slot)
            repo.AddComponent(fresh, new EqsSensor { BlueprintId = template });
            repo.AddComponent(fresh, new EqsCognitiveBuffer { Count = 0, LastUpdateTick = 0 });
            repo.AddComponent(fresh, new Fdp.Toolkit.Replication.Components.PartMetadata { ParentEntity = unit, InstanceId = 1 });
            repo.AddComponent(fresh, new Fdp.Toolkit.Behavior.Components.BehaviorOwnedPart { OwnerInstanceId = 5 });

            var ctx = MakeCtx(unit, parms: new InputParams { BlueprintId = template });
            Assert.Equal(0.9f, StandardInputs.EqsTopScore(in ctx), 3);
        }

        /// <summary>⭐ CE-4652 — a sensor RE-ASKED (re-pointed at a new threat) scores its last answer until the new one lands; one whose last
        /// answer was empty still reads 0. 📐 Live (uf-squad-under-fire): the posture's own cover sensor was refreshed every ~0.5 s as the
        /// hostile's top threat changed, the decision re-scored in that tick, read 0 ⇒ HoldProne ⇒ TakeCover again — no aimed fire.</summary>
        [Fact]
        public void CE4652_AReAskedSensor_ScoresItsLastAnswer_UntilTheNewOneLands_AnEmptyOneStillReadsZero()
        {
            var repo = _world.Repo;
            const uint template = 0xC0DE4652u;
            var unit = repo.CreateEntity();
            var sensor = _world.SpawnEqsSensor(unit, template, topScore: 0.9f, count: 1, instanceId: 1);
            var ctx = MakeCtx(unit, parms: new InputParams { BlueprintId = template });
            Assert.Equal(0.9f, StandardInputs.EqsTopScore(in ctx), 3);

            Assert.True(EqsChildSensor.Refresh(repo, sensor));
            Assert.False(repo.GetComponentRO<EqsCognitiveBuffer>(sensor).IsReady);   // no reader takes a POINT from it
            Assert.Equal(0.9f, StandardInputs.EqsTopScore(in ctx), 3);

            // an EMPTY answer, then re-asked: nothing to hold
            ref var buffer = ref repo.GetComponentRW<EqsCognitiveBuffer>(sensor);
            buffer.Count = 0; buffer.LastUpdateTick = 7;
            Assert.Equal(0f, StandardInputs.EqsTopScore(in ctx));
            Assert.True(EqsChildSensor.Refresh(repo, sensor));
            Assert.Equal(0f, StandardInputs.EqsTopScore(in ctx));
        }

        // ── SC-P1-06-1: AmmoFraction ─────────────────────────────────────────────

        [Fact]
        public void AmmoFraction_ReturnsZero_WhenMaxAmmoIsZero()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new WeaponState { Ammo = 0, MaxAmmo = 0 });
            float result = StandardInputs.AmmoFraction(MakeCtx(agent));
            Assert.Equal(0f, result);
        }

        [Fact]
        public void AmmoFraction_ReturnsHalf_For15of30()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new WeaponState { Ammo = 15, MaxAmmo = 30 });
            float result = StandardInputs.AmmoFraction(MakeCtx(agent));
            Assert.Equal(0.5f, result, precision: 5);
        }

        [Fact]
        public void AmmoFraction_ClampsToOne_WhenAmmoExceedsMax()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new WeaponState { Ammo = 40, MaxAmmo = 30 });
            float result = StandardInputs.AmmoFraction(MakeCtx(agent));
            Assert.Equal(1.0f, result);
        }

        [Fact]
        public void AmmoFraction_ReturnsZero_WhenNoWeaponState()
        {
            var agent = _world.Repo.CreateEntity();
            float result = StandardInputs.AmmoFraction(MakeCtx(agent));
            Assert.Equal(0f, result);
        }

        // ── SC-P1-06-1: WeaponHasAmmo ────────────────────────────────────────────

        [Fact]
        public void WeaponHasAmmo_ReturnsOne_WhenAmmoPositive()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new WeaponState { Ammo = 1, MaxAmmo = 30 });
            Assert.Equal(1f, StandardInputs.WeaponHasAmmo(MakeCtx(agent)));
        }

        [Fact]
        public void WeaponHasAmmo_ReturnsZero_WhenAmmoIsZero()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new WeaponState { Ammo = 0, MaxAmmo = 30 });
            Assert.Equal(0f, StandardInputs.WeaponHasAmmo(MakeCtx(agent)));
        }

        // ── HealthFraction ────────────────────────────────────────────────────────

        [Fact]
        public void HealthFraction_ReturnsZero_WhenMaxIsZero()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new Health { Current = 0f, Max = 0f });
            Assert.Equal(0f, StandardInputs.HealthFraction(MakeCtx(agent)));
        }

        [Fact]
        public void HealthFraction_ReturnsHalf_WhenCurrentIsHalfMax()
        {
            var agent = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(agent, new Health { Current = 50f, Max = 100f });
            Assert.Equal(0.5f, StandardInputs.HealthFraction(MakeCtx(agent)), precision: 5);
        }

        // ── SC-P1-06-4: DistanceToContext ────────────────────────────────────────

        [Fact]
        public void DistanceToContext_ReturnsOne_AtDistanceZero()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(contact, new SimTransform { Position = Vector3.Zero });
            var parms   = new InputParams { MaxRange = 500f };
            float result = StandardInputs.DistanceToContext(MakeCtx(self, contact, parms));
            Assert.Equal(1f, result, precision: 5);
        }

        [Fact]
        public void DistanceToContext_ReturnsZero_AtMaxRange()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(contact, new SimTransform { Position = new Vector3(500f, 0f, 0f) });
            var parms   = new InputParams { MaxRange = 500f };
            float result = StandardInputs.DistanceToContext(MakeCtx(self, contact, parms));
            Assert.Equal(0f, result, precision: 5);
        }

        [Fact]
        public void DistanceToContext_ReturnsHalf_AtHalfMaxRange()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(contact, new SimTransform { Position = new Vector3(250f, 0f, 0f) });
            var parms   = new InputParams { MaxRange = 500f };
            float result = StandardInputs.DistanceToContext(MakeCtx(self, contact, parms));
            Assert.Equal(0.5f, result, precision: 4);
        }

        [Fact]
        public void DistanceToContext_ClampsToZero_BeyondMaxRange()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(contact, new SimTransform { Position = new Vector3(1000f, 0f, 0f) });
            var parms   = new InputParams { MaxRange = 500f };
            float result = StandardInputs.DistanceToContext(MakeCtx(self, contact, parms));
            Assert.Equal(0f, result);
        }

        // ── Step-1.5: 3D reconciliation — multi-level fixture ─────────────────────

        [Fact]
        public void DistanceToContext_MultiLevel_PureAltitude_CountsInDistance()
        {
            // Contact directly above self (same X/Y, Z = 100 m).
            // With 2D distance the XY offset is 0 -> old score would be 1.0 (wrong).
            // With 3D distance the altitude gap = 100 m -> correct score = 1 - 100/200 = 0.5.
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(contact, new SimTransform { Position = new Vector3(0f, 0f, 100f) });
            var parms   = new InputParams { MaxRange = 200f };
            float result = StandardInputs.DistanceToContext(MakeCtx(self, contact, parms));
            Assert.Equal(0.5f, result, precision: 4);
        }

        [Fact]
        public void DistanceToContext_MultiLevel_StreetVsBridge_SameXY_DifferentScores()
        {
            // Street contact: (100, 0, 0)  — 3D distance = 100 m       -> score = 0.8
            // Bridge contact: (100, 0, 40) — 3D distance ~= 107.703 m  -> score ~= 0.7846
            // On flat terrain (2D) both would have XY distance = 100 m -> identical score = 0.8.
            // With 3D distance the altitude-separated bridge contact is farther, so it scores lower.
            var self          = _world.SpawnAgent(1f, 1f);
            var streetContact = _world.Repo.CreateEntity();
            var bridgeContact = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(streetContact, new SimTransform { Position = new Vector3(100f, 0f,  0f) });
            _world.Repo.AddComponent(bridgeContact, new SimTransform { Position = new Vector3(100f, 0f, 40f) });
            var parms         = new InputParams { MaxRange = 500f };
            float streetScore = StandardInputs.DistanceToContext(MakeCtx(self, streetContact, parms));
            float bridgeScore = StandardInputs.DistanceToContext(MakeCtx(self, bridgeContact, parms));
            // Street: exact 0.8 (100/500)
            Assert.Equal(0.8f, streetScore, precision: 4);
            // Bridge: 3D distance computed via Vector3.Distance matches the reader's own formula
            float expected3D = 1f - Vector3.Distance(Vector3.Zero, new Vector3(100f, 0f, 40f)) / 500f;
            Assert.Equal(expected3D, bridgeScore, precision: 4);
            // Altitude-separated contact must score strictly lower than its street-level counterpart.
            Assert.True(bridgeScore < streetScore);
        }

        // ── SC-P1-06-2: HasLineOfSight ────────────────────────────────────────────

        [Fact]
        public unsafe void HasLineOfSight_ReturnsOne_WhenVisualBitSet()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, distanceM: 50f, threatBoost: 1f, contactHealth01: -1f, hasLos: true);
            float result = StandardInputs.HasLineOfSight(MakeCtx(self, contact));
            Assert.Equal(1f, result);
        }

        [Fact]
        public unsafe void HasLineOfSight_ReturnsZero_WhenOnlyAcousticBitSet()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, distanceM: 50f, threatBoost: 1f, contactHealth01: -1f, hasLos: false);
            float result = StandardInputs.HasLineOfSight(MakeCtx(self, contact));
            Assert.Equal(0f, result);
        }

        [Fact]
        public void HasLineOfSight_ReturnsZero_WhenContactNotInMemory()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            // contact never seeded into self's TargetMemory
            float result = StandardInputs.HasLineOfSight(MakeCtx(self, contact));
            Assert.Equal(0f, result);
        }

        [Fact]
        public unsafe void HasLineOfSight_ReturnsZero_VisualAndAcousticBothUnset()
        {
            // Seed with acoustic only (hasLos=false), then verify Visual bit is 0
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, distanceM: 10f, threatBoost: 1f, contactHealth01: -1f, hasLos: false);
            ref readonly var mem = ref _world.Repo.GetComponentRO<TargetMemory>(self);
            // Acoustic bit should be set, Visual should not
            Assert.Equal(0, mem.Modalities[0] & (byte)Fdp.Toolkit.Perception.Components.SensorModality.Visual);
            Assert.NotEqual(0, mem.Modalities[0] & (byte)Fdp.Toolkit.Perception.Components.SensorModality.Acoustic);
        }

        // ── HaveLiveTarget ────────────────────────────────────────────────────────

        [Fact]
        public void HaveLiveTarget_ReturnsOne_WhenContactExists()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 1f, -1f, true);
            Assert.Equal(1f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
        }

        [Fact]
        public void HaveLiveTarget_ReturnsZero_WhenNoContacts()
        {
            var self = _world.SpawnAgent(1f, 1f);
            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
        }

        // ── ContactThreatLevel ────────────────────────────────────────────────────

        [Fact]
        public void ContactThreatLevel_ReturnsScore_WhenContactFound()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.75f, -1f, true);
            _world.Repo.AddComponent(contact, new WeaponState { Ammo = 30, MaxAmmo = 30 });   // armed ⇒ danger 1
            float result = StandardInputs.ContactThreatLevel(MakeCtx(self, contact));
            Assert.Equal(0.75f, result, precision: 4);
        }

        // ⭐ CE-3054 C — threat = danger × freshness: an UNARMED contact as fresh reads 0.3 of it.
        [Fact]
        public void CE3054_ContactThreatLevel_IsDangerTimesFreshness()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.75f, -1f, true);
            Assert.Equal(0.3f, StandardInputs.ContactDanger(MakeCtx(self, contact)), precision: 4);
            Assert.Equal(0.75f, StandardInputs.ContactFreshness(MakeCtx(self, contact)), precision: 4);
            Assert.Equal(0.225f, StandardInputs.ContactThreatLevel(MakeCtx(self, contact)), precision: 4);
        }

        // ⭐ CE-3054 B — a contact this node does not hold (destroyed / never replicated) counts as dangerous.
        [Fact]
        public void CE3054_ContactDanger_UnknownTarget_IsDangerous()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.Repo.DestroyEntity(contact);
            Assert.Equal(1f, StandardInputs.ContactDanger(MakeCtx(self, contact)));
        }

        // ⭐ CE-3080 (R-214) — a KILLED armed contact (entity kept, Health 0, WeaponState still on) is no danger and no
        //   threat, and adds nothing to the enemy's strength; a wounded one still counts in full.
        [Fact]
        public void CE3080_KilledArmedContact_IsNoDanger_NoThreat_NoStrength()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.75f, 0f, true);                       // Health 0 — killed
            _world.Repo.AddComponent(contact, new WeaponState { Ammo = 30, MaxAmmo = 30 });   // still armed
            Assert.True(Fdp.Toolkit.Perception.ThreatDanger.IsOutOfTheFight(_world.Repo, contact));
            Assert.Equal(0f, StandardInputs.ContactDanger(MakeCtx(self, contact)));
            Assert.Equal(0f, StandardInputs.ContactThreatLevel(MakeCtx(self, contact)));
            Assert.Equal(0f, StandardInputs.EnemyStrengthRatio(MakeCtx(self)));

            _world.Repo.GetComponentRW<Health>(contact).Current = 10f;                        // wounded, alive
            Assert.Equal(1f, StandardInputs.ContactDanger(MakeCtx(self, contact)));
            Assert.Equal(0.5f, StandardInputs.EnemyStrengthRatio(MakeCtx(self)), precision: 4);
        }

        // ⭐ CE-3054 C — HaveLiveTarget: a contact long unseen (faded) is NOT a live target; one a sensor tracks is,
        //   however new (its score still ramping).
        [Fact]
        public unsafe void CE3054_HaveLiveTarget_FadedIsNotLive_TrackedIs()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.1f, -1f, true);   // faded below LiveFreshness (0.25)
            // ⭐ CE-2528 — and LONG unseen: a contact sensed within a peek cycle stays the target (EngagedHoldSeconds); this one is 20 s gone
            if (!_world.Repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                _world.Repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            _world.Repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 10_000 - 20 * 60;
            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));

            if (!_world.Repo.IsComponentTypeRegistered<ActiveSensorTracks>()) _world.Repo.RegisterComponent<ActiveSensorTracks>();
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)contact.PackedValue;
            _world.Repo.AddComponent(self, tracks);
            Assert.Equal(1f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
        }

        /// <summary>
        /// ⭐ <c>CE-2528</c> (part 1) — a contact he last SENSED within a peek cycle (<c>ThreatFreshness.EngagedHoldSeconds</c>, 8 s) is still
        /// his ENGAGED target while he ducks — faded and untracked; 9 s gone it is not. <c>HaveLiveTarget</c> keeps "live" (seen now): the
        /// approach decision reads it, and held 8 s it sent men across open ground (of-platoon-attack). 📐 uf-car-shootout: on "live" alone the
        /// posture flipped TakeCover ↔ Suppress every 2 s. 🔴 Red-proof: HaveEngagedTarget on IsLive ⇒ the 5 s case reads 0.
        /// </summary>
        [Fact]
        public unsafe void CE2528_HaveEngagedTarget_HoldsAContactSensedWithinAPeekCycle_HaveLiveTargetDoesNot()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.05f, -1f, true);   // faded far below LiveFreshness, no track
            repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 10_000 - 5 * 60;   // sensed 5 s ago
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
            repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 10_000 - 9 * 60;   // 9 s ago
            Assert.Equal(0f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2583</c> — the SUPPRESS posture's engagement leaves out an enemy he does not see now and remembers on ANOTHER FLOOR close by
        /// (3 m above, 3 m across): blind fire into the slab suppresses nobody. The same man on his floor, far up the street, or SEEN now still
        /// counts; <c>HaveEngagedTarget</c> is unchanged. 📐 tut-1-house-duel: the attacker at the stair foot suppressed the ceiling and never
        /// climbed. 🔴 Red-proof: <c>OnAnotherFloor</c> always false ⇒ the first case reads 1.
        /// </summary>
        [Fact]
        public unsafe void CE2583_HaveSuppressibleTarget_NotAnUnseenEnemyOnAnotherFloorCloseBy()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            var self  = _world.SpawnAgent(1f, 1f);
            var enemy = repo.CreateEntity();
            _world.SeedContact(self, enemy, 9f, 1f, -1f, false);   // heard, fresh — 9 m across: past CE-2588's CloseUnseenMetres, so the floor rule alone decides
            ref var mem = ref repo.GetComponentRW<TargetMemory>(self);
            mem.LastSeenTick[0] = 10_000;
            mem.PositionsZ[0] = 3f;                                   // upstairs, in the same house
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));

            mem.PositionsZ[0] = 0.5f;                                 // on his floor
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
            mem.PositionsZ[0] = 3f; mem.PositionsX[0] = 25f;          // a window up the street
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
            mem.PositionsX[0] = 9f;                                   // above him again, but SEEN now (the stairwell's line)
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)enemy.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(self, tracks);
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2586</c> — an engaged man he does not see, whose last round at him the muscle refused as MASKED (a wall between, the same floor),
        /// is not suppressible: the posture takes him to a line. A refusal at ANOTHER man, an old one (2 s), or the same man SEEN now (a window
        /// man's sill-masked muzzle) still count. 📐 tut-1b-house-duel-plan: 4 m apart through a wall, Masked every round for 50 s.
        /// 🔴 Red-proof: <c>MaskedAt</c> always false ⇒ the first case reads 1.
        /// </summary>
        [Fact]
        public unsafe void CE2586_HaveSuppressibleTarget_NotAnUnseenManWhoseRoundsAreMasked()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            repo.SetSingleton(new GlobalTime { TotalTime = 20.0, DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>())
                repo.RegisterComponent<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>();
            var self  = _world.SpawnAgent(1f, 1f);
            var enemy = repo.CreateEntity();
            _world.SeedContact(self, enemy, 10f, 1f, -1f, false);   // heard, fresh, the same floor — past CE-2588's CloseUnseenMetres, so MaskedAt alone decides
            repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 10_000;
            var status = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatus();
            status.Weapon = new Fdp.Toolkit.Behavior.Diagnostics.ActionStatusRow
                { Reason = Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Masked, Target = enemy, At = (SimInstant)19.5 };
            repo.AddComponent(self, status);
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));      // masked at him, unseen

            repo.GetComponentRW<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(self).Weapon.At = (SimInstant)18.0;
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));      // 2 s ago: no longer
            ref var row = ref repo.GetComponentRW<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(self).Weapon;
            row.At = (SimInstant)19.5; row.Target = repo.CreateEntity();
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));      // masked at another man
            repo.GetComponentRW<Fdp.Toolkit.Behavior.Diagnostics.ActionStatus>(self).Weapon.Target = enemy;
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)enemy.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(self, tracks);
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));      // SEEN now: the window man keeps his Suppress
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2588</c> — an enemy he does not see now, remembered within <c>CloseUnseenMetres</c> (8 m, 3-D), is not suppressible: so near and
        /// unseen, a wall or a floor is between them. The same man 1.9 m below him on a stair (under the other-floor rule's 2 m) counts as close;
        /// 9 m off still counts for Suppress; SEEN now at 5 m he is fought as before. (The peek's blind burst reads the same test —
        /// <c>PeekAndFireNodesTests.CE2588_*</c>.)
        /// 🔴 Red-proof: <c>CloseUnseen</c> always false ⇒ the stair case reads 1.
        /// </summary>
        [Fact]
        public unsafe void CE2588_HaveSuppressibleTarget_NotAnUnseenEnemyCloseBy()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            var self  = _world.SpawnAgent(1f, 1f);
            var enemy = repo.CreateEntity();
            _world.SeedContact(self, enemy, 5f, 1f, -1f, false);   // heard, fresh, 5 m off
            ref var mem = ref repo.GetComponentRW<TargetMemory>(self);
            mem.LastSeenTick[0] = 10_000;
            mem.PositionsZ[0] = -1.9f;                                // on the stair below him: not "another floor" (< 2 m)
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));

            mem.PositionsZ[0] = 0f;                                   // the next room, through a wall
            Assert.Equal(0f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
            mem.PositionsX[0] = 9f;                                   // 9 m off: a fighting range — Suppress as before
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
            mem.PositionsX[0] = 5f;                                   // close again, but SEEN now
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)enemy.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(self, tracks);
            Assert.Equal(1f, StandardInputs.HaveSuppressibleTarget(MakeCtx(self)));
        }

        /// <summary>
        /// ⭐ <c>CE-3464</c> (R-2160) — UNDER FIRE, a remembered identified enemy is his engagement although not sensed for long (Suppress then fires
        /// blind at the last-known spot); out of fire the same memory is not. 📐 rf-pinned-in-open: the window gunman, heard and remembered, unseen
        /// ⇒ Pinned held fire. 🔴 Red-proof: the under-fire clause dropped ⇒ the shot-at case reads 0.
        /// </summary>
        [Fact]
        public unsafe void CE3464_UnderFire_ARememberedEnemyIsEngaged_UnseenOrNot()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            if (!repo.IsComponentTypeRegistered<RecentSenses>()) repo.RegisterComponent<RecentSenses>();
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 0.05f, -1f, false);   // heard, faded, never seen
            repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 0;
            Assert.Equal(0f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));                          // out of fire: not engaged
            repo.SetSingleton(new GlobalTime { TotalTime = 20.0, DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            var senses = new RecentSenses();
            senses.Record(Fdp.Toolkit.Perception.Events.SensorChange.NearMiss, 19.5);
            repo.AddComponent(self, senses);
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(self)));                          // shot at: he returns fire
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2563</c> (R-2168) — a man whose PRIMARY weapon is a MACHINE GUN counts a remembered identified enemy within his gun's range as his
        /// engagement, unseen and out of fire (Suppress then lays his bursts on the last-known spot); beyond its range he does not, and a RIFLEMAN with
        /// the same memory does not. 📐 pc-defend-house: a posted gunner knew 12 Blue positions ~145 m out, saw none and fired 2 rounds in 330 s.
        /// 🔴 Red-proof: the support-weapon clause dropped ⇒ the 300 m gunner reads 0.
        /// </summary>
        [Fact]
        public unsafe void CE2563_AMachineGunner_EngagesAKnownEnemyInHisGunsRange_UnseenAndOutOfFire_ARiflemanDoesNot()
        {
            var repo = _world.Repo;
            if (!repo.HasSingletonUnmanaged<Fdp.Core.GlobalTime>())
                repo.SetSingletonUnmanaged(new Fdp.Core.GlobalTime { DeltaTime = 1f / 60f, FrameNumber = 10_000, TimeScale = 1f });
            const long MgMan = 9701;
            var type = new Fdp.Interfaces.TkbTemplate("MG man", MgMan);
            type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { InitialAmmunition = 500, Range = 1000, RateOfFire = 650, Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun },
            } });
            _world.UseTkb(type, UtilityTestWorld.InfantryTemplate());
            Entity Man(bool gun, float enemyAt)
            {
                var self = _world.SpawnAgent(1f, 1f);
                if (!repo.HasComponent<SimTransform>(self)) repo.AddComponent(self, new SimTransform { Position = Vector3.Zero });
                if (gun) _world.SetType(self, MgMan);
                var contact = repo.CreateEntity();
                _world.SeedContact(self, contact, enemyAt, 0.05f, -1f, false);   // heard, faded, never seen
                repo.GetComponentRW<TargetMemory>(self).LastSeenTick[0] = 0;
                return self;
            }
            Assert.Equal(1f, StandardInputs.HaveEngagedTarget(MakeCtx(Man(gun: true, enemyAt: 300f))));    // the gun: area fire on a known position
            Assert.Equal(0f, StandardInputs.HaveEngagedTarget(MakeCtx(Man(gun: true, enemyAt: 1500f))));   // beyond the gun's range
            Assert.Equal(0f, StandardInputs.HaveEngagedTarget(MakeCtx(Man(gun: false, enemyAt: 300f))));   // a rifleman: as before
        }

        /// <summary>⭐ <c>CE-2233</c> (CIV-0, 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §5b) — the two inputs that gate the FIRING
        /// postures do not count a NEUTRAL contact: one seen now and remembered is no live target and no threat in sight, until its
        /// side flips to Hostile.</summary>
        [Fact]
        public unsafe void CE2233_ANeutralIsNoLiveTarget_AndNoThreatInSight_UntilItsSideFlips()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            var self     = _world.SpawnAgent(1f, 1f);
            var civilian = repo.CreateEntity();
            _world.SeedContact(self, civilian, 20f, 1f, -1f, true);
            repo.AddComponent(civilian, new EntityInfo { ForceId = ForceId.Neutral });
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)civilian.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(self, tracks);
            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(self)));

            repo.GetComponentRW<EntityInfo>(civilian).ForceId = ForceId.Hostile;   // a hostile act flips the side
            Assert.Equal(1f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
            Assert.Equal(1f, StandardInputs.ThreatInSight(MakeCtx(self)));
        }

        // ⭐ CE-3054 C — EnemyStrengthRatio sums DANGER, not freshness: a hidden enemy does not make the unit braver.
        [Fact]
        public void CE3054_EnemyStrengthRatio_DoesNotFadeWithFreshness()
        {
            var self  = _world.SpawnAgent(1f, 1f);   // healthy, armed: own strength 1
            var enemy = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(enemy, new WeaponState { Ammo = 30, MaxAmmo = 30 });
            _world.SeedContact(self, enemy, 50f, 1f, -1f, true);
            Assert.Equal(0.5f, StandardInputs.EnemyStrengthRatio(MakeCtx(self)), precision: 4);

            ref var mem = ref _world.Repo.GetComponentRW<TargetMemory>(self);
            unsafe { mem.Freshness[0] = 1f; }   // nearly forgotten
            Assert.Equal(0.5f, StandardInputs.EnemyStrengthRatio(MakeCtx(self)), precision: 4);
        }

        /// <summary>⭐ <c>CE-3063</c> ② — a HEARD contact weighs by its class (a heard tank as much as a seen armed enemy), but it
        /// is not a live TARGET: <c>HaveLiveTarget</c> gates the firing postures, and a point cannot be shot.</summary>
        [Fact]
        public void CE3063_AHeardContact_CountsAsStrength_ButIsNotALiveTarget()
        {
            var self = _world.SpawnAgent(1f, 1f);   // healthy, armed: own strength 1
            _world.SeedHeard(self, 120f, 0f, 25f, (byte)Fdp.Toolkit.Tkb.Domain.SoundSourceClass.TrackedEngine);
            Assert.Equal(0.5f, StandardInputs.EnemyStrengthRatio(MakeCtx(self)), precision: 4);
            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));

            var enemy = _world.Repo.CreateEntity();
            _world.SeedContact(self, enemy, 50f, 1f, -1f, true);
            Assert.Equal(1f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
        }

        [Fact]
        public void ContactThreatLevel_ReturnsZero_WhenContactNotFound()
        {
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = _world.Repo.CreateEntity();
            float result = StandardInputs.ContactThreatLevel(MakeCtx(self, contact));
            Assert.Equal(0f, result);
        }

        // ── SC-P1-06-3: EqsTopScore ──────────────────────────────────────────────

        [Fact]
        public void EqsTopScore_ReturnsTopScore_WhenReady()
        {
            var agent     = _world.SpawnAgent(1f, 1f);
            uint bpId     = global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.BlueprintId;
            _world.SpawnEqsSensor(agent, bpId, topScore: 0.8f, count: 2, instanceId: 0);
            var parms     = new InputParams { BlueprintId = bpId };
            float result  = StandardInputs.EqsTopScore(MakeCtx(agent, default, parms));
            Assert.Equal(0.8f, result, precision: 4);
        }

        [Fact]
        public void EqsTopScore_ReturnsZero_WhenNoBlueprintIdMatch()
        {
            var agent    = _world.SpawnAgent(1f, 1f);
            uint bpId    = global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.BlueprintId;
            _world.SpawnEqsSensor(agent, bpId, topScore: 0.8f, count: 2, instanceId: 0);
            var parms    = new InputParams { BlueprintId = 0xDEADBEEFu };
            float result = StandardInputs.EqsTopScore(MakeCtx(agent, default, parms));
            Assert.Equal(0f, result);
        }

        [Fact]
        public void EqsTopScore_ReturnsZero_WhenNotReady()
        {
            var agent     = _world.SpawnAgent(1f, 1f);
            uint bpId     = UtilityTestWorld.Fnv1a32("FlankQuery");
            var sensor    = _world.Repo.CreateEntity();
            // Add sensor with LastUpdateTick == 0 (not ready)
            _world.Repo.AddComponent(sensor, new EqsSensor { BlueprintId = bpId });
            _world.Repo.AddComponent(sensor, new EqsCognitiveBuffer { Count = 1, LastUpdateTick = 0 });
            _world.Repo.AddComponent(sensor, new Fdp.Toolkit.Replication.Components.PartMetadata
            {
                ParentEntity = agent, InstanceId = 0
            });
            var parms    = new InputParams { BlueprintId = bpId };
            float result = StandardInputs.EqsTopScore(MakeCtx(agent, default, parms));
            Assert.Equal(0f, result);
        }

        // ── CE-2046: the EQS input names its template by AssetId — the id every sensor carries ─────────────
        //    📄 DESIGN_Unified_Behaviour_Run.md "S8i". It hashed the NAME, which no sensor carries.

        [Fact]
        public void CE2046_EqsInputs_KeyTheTemplateByTheIdItsSensorsCarry()
        {
            uint canonical = global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.BlueprintIdOf(
                new Guid(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.AssetId));

            Assert.Equal(canonical, In.EqsTopScore(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.AssetId).Params.BlueprintId);
            Assert.Equal(canonical, In.EqsResultCount(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.AssetId).Params.BlueprintId);
            Assert.Equal(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.BlueprintId, canonical);
        }

        [Fact]
        public void CE2046_EqsTopScore_ThroughTheBuiltInput_ReadsASensorKeyedTheWayProducersKeyIt()
        {
            var agent = _world.SpawnAgent(1f, 1f);
            // a producer (blueprint SpawnEqsSensor, EqsLifecycleNodes, …) keys the sensor by the registry's id
            uint producerId = global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.BlueprintIdOf(
                new Guid(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.AssetId));
            _world.SpawnEqsSensor(agent, producerId, topScore: 0.7f, count: 1, instanceId: 0);

            var input = In.EqsTopScore(global::Fdp.Toolkit.Spatial.Eqs.FindCoverFromTarget.AssetId);
            float result = StandardInputs.EqsTopScore(MakeCtx(agent, default, input.Params));

            Assert.Equal(0.7f, result, precision: 4);
        }

        [Theory]
        [InlineData("CoverQuery")]
        [InlineData("")]
        public void CE2046_EqsInputs_ANameThatIsNotAnAssetId_FailsAtBuild(string notAnAssetId)
        {
            Assert.Throws<ArgumentException>(() => In.EqsTopScore(notAnAssetId));
            Assert.Throws<ArgumentException>(() => In.EqsResultCount(notAnAssetId));
        }

        [Fact]
        public void CE2046_FindSafeRetreatPoint_IsRegistered_WithTheCanonicalId()
        {
            var t = typeof(global::Fdp.Toolkit.Spatial.Eqs.FindSafeRetreatPoint);
            Assert.Equal(
                global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.BlueprintIdOf(
                    new Guid(global::Fdp.Toolkit.Spatial.Eqs.FindSafeRetreatPoint.AssetId)),
                global::Fdp.Toolkit.Spatial.Eqs.FindSafeRetreatPoint.BlueprintId);
            // ⭐ BUILT by backend's terrain EQS slice (CE-3030, EQS design §19.6), which closed CE-2051: it is discovered.
            var registry = global::Fdp.Toolkit.Spatial.Eqs.EqsTemplateRegistry.Discover(new[] { t.Assembly });
            Assert.True(registry.TryGetTemplate(global::Fdp.Toolkit.Spatial.Eqs.FindSafeRetreatPoint.BlueprintId, out _));
        }

        // ── SC-P1-06-5: IsAssignedTarget ─────────────────────────────────────────

        [Fact]
        public unsafe void IsAssignedTarget_ReturnsOne_WhenAssignmentMatches()
        {
            var leader = _world.SpawnLeader();
            var member = _world.SpawnSquadMember(leader, 1f, 1f);
            var target = _world.Repo.CreateEntity();

            // Write assignment into leader's blackboard
            ref var state = ref _world.Repo.GetComponentRW<SquadCognitiveState>(leader).Assignment;
            ref var roster = ref _world.Repo.GetComponentRW<UnitRoster>(leader);
            int idx = UnitRoster.IndexOf(ref roster, member);
            state.GetSlot(idx).AssignedTargetHandle = (long)target.PackedValue;

            float result = StandardInputs.IsAssignedTarget(MakeCtx(member, target));
            Assert.Equal(1f, result);
        }

        [Fact]
        public unsafe void IsAssignedTarget_ReturnsZero_WhenDifferentTarget()
        {
            var leader  = _world.SpawnLeader();
            var member  = _world.SpawnSquadMember(leader, 1f, 1f);
            var target1 = _world.Repo.CreateEntity();
            var target2 = _world.Repo.CreateEntity();

            // Assign target1, query for target2
            ref var state = ref _world.Repo.GetComponentRW<SquadCognitiveState>(leader).Assignment;
            ref var roster = ref _world.Repo.GetComponentRW<UnitRoster>(leader);
            int idx = UnitRoster.IndexOf(ref roster, member);
            state.GetSlot(idx).AssignedTargetHandle = (long)target1.PackedValue;

            float result = StandardInputs.IsAssignedTarget(MakeCtx(member, target2));
            Assert.Equal(0f, result);
        }

        [Fact]
        public void IsAssignedTarget_ReturnsOne_WhenNoSubordinate()
        {
            // Units with no UnitSubordinate are not managed by the assignment system;
            // the input is a neutral pass (1f) so it does not veto WeightedProduct scores.
            var agent  = _world.SpawnAgent(1f, 1f);
            var target = _world.Repo.CreateEntity();
            Assert.Equal(1f, StandardInputs.IsAssignedTarget(MakeCtx(agent, target)));
        }

        // ── Constant ─────────────────────────────────────────────────────────────

        [Fact]
        public void Constant_ReturnsParamsMaxRange_Clamped()
        {
            var agent   = _world.SpawnAgent(1f, 1f);
            var parms   = new InputParams { MaxRange = 0.7f };
            float result = StandardInputs.Constant(MakeCtx(agent, default, parms));
            Assert.Equal(0.7f, result, precision: 5);
        }

        // ── AssignmentFor helper (via UtilityTestWorld.AssignmentFor) ─────────────

        [Fact]
        public unsafe void AssignmentFor_ReturnsAssignedTarget_WhenSet()
        {
            var leader = _world.SpawnLeader();
            var member = _world.SpawnSquadMember(leader, 1f, 1f);
            var target = _world.Repo.CreateEntity();

            ref var state = ref _world.Repo.GetComponentRW<SquadCognitiveState>(leader).Assignment;
            ref var roster = ref _world.Repo.GetComponentRW<UnitRoster>(leader);
            int idx = UnitRoster.IndexOf(ref roster, member);
            state.GetSlot(idx).AssignedTargetHandle = (long)target.PackedValue;

            long result = _world.AssignmentFor(leader, member);
            Assert.Equal((long)target.PackedValue, result);
        }

        [Fact]
        public void AssignmentFor_ReturnsNegativeOne_WhenMemberNotInRoster()
        {
            var leader = _world.SpawnLeader();
            var stranger = _world.SpawnAgent(1f, 1f); // not added to roster
            long result = _world.AssignmentFor(leader, stranger);
            Assert.Equal(-1L, result);
        }

        // ── SC hash values pin test ───────────────────────────────────────────────

        [Fact]
        public void StandardInputIds_HashValues_MatchFnv1a32()
        {
            Assert.Equal((ushort)(Fnv1a32("AmmoFraction")          & 0xFFFF), StandardInputIds.AmmoFraction);
            Assert.Equal((ushort)(Fnv1a32("WeaponHasAmmo")         & 0xFFFF), StandardInputIds.WeaponHasAmmo);
            Assert.Equal((ushort)(Fnv1a32("WeaponReadiness")       & 0xFFFF), StandardInputIds.WeaponReadiness);
            Assert.Equal((ushort)(Fnv1a32("HealthFraction")        & 0xFFFF), StandardInputIds.HealthFraction);
            Assert.Equal((ushort)(Fnv1a32("ContactHealthFraction") & 0xFFFF), StandardInputIds.ContactHealthFraction);
            Assert.Equal((ushort)(Fnv1a32("DistanceToContext")     & 0xFFFF), StandardInputIds.DistanceToContext);
            Assert.Equal((ushort)(Fnv1a32("ContactThreatLevel")    & 0xFFFF), StandardInputIds.ContactThreatLevel);
            Assert.Equal((ushort)(Fnv1a32("HasLineOfSight")        & 0xFFFF), StandardInputIds.HasLineOfSight);
            Assert.Equal((ushort)(Fnv1a32("HaveLiveTarget")        & 0xFFFF), StandardInputIds.HaveLiveTarget);
            Assert.Equal((ushort)(Fnv1a32("EnemyStrengthRatio")    & 0xFFFF), StandardInputIds.EnemyStrengthRatio);
            Assert.Equal((ushort)(Fnv1a32("EqsTopScore")           & 0xFFFF), StandardInputIds.EqsTopScore);
            Assert.Equal((ushort)(Fnv1a32("EqsResultCount")        & 0xFFFF), StandardInputIds.EqsResultCount);
            Assert.Equal((ushort)(Fnv1a32("IsAssignedTarget")      & 0xFFFF), StandardInputIds.IsAssignedTarget);
            Assert.Equal((ushort)(Fnv1a32("AllyAdvancingNearby")   & 0xFFFF), StandardInputIds.AllyAdvancingNearby);
            Assert.Equal((ushort)(Fnv1a32("Constant")              & 0xFFFF), StandardInputIds.Constant);
            Assert.Equal((ushort)(Fnv1a32("WeaponRangeBandFit")    & 0xFFFF), StandardInputIds.WeaponRangeBandFit);
            Assert.Equal((ushort)(Fnv1a32("WeaponEffectivenessVsTarget") & 0xFFFF), StandardInputIds.WeaponEffectivenessVsTarget);
        }

        // ── ⭐ CE-3071 — the weapon inputs read the TKB through ArmorModel (design §9) ────────────

        private (Entity Gun, Entity Tow) BradleyWithMounts()
        {
            _world.UseTkb(UtilityTestWorld.BradleyTemplate(), UtilityTestWorld.TankTemplate(), UtilityTestWorld.InfantryTemplate());
            var bradley = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(bradley, new SimTransform { Position = Vector3.Zero });
            _world.SetType(bradley, UtilityTestWorld.BradleyType);
            // ⚠ the mount children carry the LEGACY range (the platform's primary, 2500) — A4 says each mount has its own.
            var gun = _world.SpawnWeaponMount(bradley, mountIndex: 0, weaponGuid: 1, effRange: 2500f, ammo01: 1f, initialAmmunition: 300);
            var tow = _world.SpawnWeaponMount(bradley, mountIndex: 1, weaponGuid: 2, effRange: 2500f, ammo01: 1f, initialAmmunition: 7);
            return (gun, tow);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3071</c> (A1) — effectiveness is the share of a kill one hit does, through the SAME ArmorModel the
        /// simulation applies: the 25 mm does nothing to a T-72's front, the TOW 2000/2500; on infantry the 25 mm 60/100 and the
        /// TOW a certain kill. ⛔ Was a copy of the range fit — every mount scored the same against any target at one distance.
        /// </summary>
        [Fact]
        public void CE3071_Effectiveness_IsTheShareOfAKill_ThroughTheArmorModel()
        {
            var (gun, tow) = BradleyWithMounts();
            var tank  = _world.SpawnTypedTarget(UtilityTestWorld.TankType, 1500f, maxHealth: 2500f);
            var rifle = _world.SpawnTypedTarget(UtilityTestWorld.InfantryType, 300f, maxHealth: 100f);

            Assert.Equal(0f,   StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(gun, tank)),  precision: 4);
            Assert.Equal(0.8f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(tow, tank)),  precision: 4);
            Assert.Equal(0.6f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(gun, rifle)), precision: 4);
            Assert.Equal(1f,   StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(tow, rifle)), precision: 4);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2451</c> D-9 (user-approved `2026-11-19`; Aggregate Squad R-3) — an RPG man (mount 0 an RPG whose round is a SHAPED
        /// CHARGE, mount 1 a rifle): against a soldier 13 m off the RPG suits nothing (0) and the rifle does (1); against a tank the RPG suits (1);
        /// with the rifle EMPTY the RPG suits the soldier again (1 — his only loaded mount: he does not stand idle). 📐 Before: the RPG won a near
        /// tie against a man (`ts-house-defenders`, one rocket into the stack). ✅ Red-proof: <c>HeldForArmour</c> never true ⇒ the first row red.
        /// </summary>
        [Fact]
        public void CE2451_D9_AnRpg_SuitsATankNotASoldier_UnlessItIsHisOnlyLoadedMount()
        {
            const long RpgRound = 9601, RpgMan = 9602;
            var round = new Fdp.Interfaces.TkbTemplate("RPG round", RpgRound);
            round.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.ShapedCharge, FragmentRadiusM = 20f });
            var type = new Fdp.Interfaces.TkbTemplate("RPG man", RpgMan);
            type.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { InitialAmmunition = 3,   Range = 300, Penetration = 500, DamagePerHit = 400, AmmoGuid = (ulong)RpgRound },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { InitialAmmunition = 150, Range = 400, Penetration = 8,   DamagePerHit = 35 },
            } });
            _world.UseTkb(type, round, UtilityTestWorld.TankTemplate(), UtilityTestWorld.InfantryTemplate());
            var man = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(man, new SimTransform { Position = Vector3.Zero });
            _world.SetType(man, RpgMan);
            var rpg   = _world.SpawnWeaponMount(man, mountIndex: 0, weaponGuid: 1, effRange: 300f, ammo01: 1f, initialAmmunition: 3);
            var rifle = _world.SpawnWeaponMount(man, mountIndex: 1, weaponGuid: 2, effRange: 400f, ammo01: 1f, initialAmmunition: 150);
            var soldier = _world.SpawnTypedTarget(UtilityTestWorld.InfantryType, 13f, maxHealth: 100f);
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.Repo.AddComponent(soldier, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian });
            var tank = _world.SpawnTypedTarget(UtilityTestWorld.TankType, 300f, maxHealth: 2500f);

            Assert.Equal(0f, StandardInputs.MountSuitsTarget(MakeCtx(rpg, soldier)));
            Assert.Equal(1f, StandardInputs.MountSuitsTarget(MakeCtx(rifle, soldier)));
            Assert.Equal(1f, StandardInputs.MountSuitsTarget(MakeCtx(rpg, tank)));
            _world.Repo.GetComponentRW<WeaponState>(rifle).Ammo = 0;
            Assert.Equal(1f, StandardInputs.MountSuitsTarget(MakeCtx(rpg, soldier)));
        }

        /// <summary>
        /// ⭐ M1 (DESIGN_Armour_Hit_Model §5) — the AI expects the face the SHOT would meet, in 3-D: a Bradley 30 m above a tank
        /// 10 m away expects its roof (20 mm: the 25 mm defeats it — 60 of 2500), level at 1500 m its front (500 mm: nothing). The
        /// same ArmorModel the damage step applies (R-212 A1).
        /// </summary>
        [Fact]
        public void M1_Effectiveness_ReadsTheFaceInThreeD_AShooterAboveExpectsTheRoof()
        {
            const long RoofTank = 990;
            var roof = new Fdp.Interfaces.TkbTemplate("roof T-72", RoofTank);
            roof.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { MaxHealth = 2500, ArmorFront = 500, ArmorSide = 250, ArmorRear = 150, ArmorTop = 20 });
            _world.UseTkb(UtilityTestWorld.BradleyTemplate(), roof);
            var bradley = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(bradley, new SimTransform { Position = new Vector3(0, 0, 30) });
            _world.SetType(bradley, UtilityTestWorld.BradleyType);
            var gun = _world.SpawnWeaponMount(bradley, mountIndex: 0, weaponGuid: 1, effRange: 2500f, ammo01: 1f, initialAmmunition: 300);

            var below = _world.SpawnTypedTarget(RoofTank, 10f, maxHealth: 2500f);
            Assert.Equal(60f / 2500f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(gun, below)), precision: 4);

            _world.Repo.GetComponentRW<SimTransform>(bradley).Position = Vector3.Zero;
            var far = _world.SpawnTypedTarget(RoofTank, 1500f, maxHealth: 2500f);
            Assert.Equal(0f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(gun, far)), precision: 4);
        }

        /// <summary>
        /// ⭐⭐ M8 (D-I; DESIGN_Missiles_And_Ammo §2) — the effectiveness of a mount with a LOADOUT is its BEST round for this target,
        /// through the same rule the weapon brain picks with (AmmoChoice): HE is loaded, yet against a T-72 the mount scores the APFSDS
        /// it would switch to (1100 / 2500). And the penetration is the RESOLVED one (the round × weapon pair — the mount itself states
        /// none here): ⛔ it read the mount's own number, so this mount scored as an unknown munition.
        /// </summary>
        [Fact]
        public void M8_Effectiveness_ReadsTheBestRound_AndTheResolvedPenetration()
        {
            // the mount's OWN round is HE (its AmmoGuid): scoring it would give 0 against the T-72's front
            var gun = Fdp.Toolkit.Combat.Tests.M8Rounds.TankGun() with { AmmoGuid = unchecked((ulong)Fdp.Toolkit.Combat.Tests.M8Rounds.He), Loadout = new()
            {
                new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = unchecked((ulong)Fdp.Toolkit.Combat.Tests.M8Rounds.He), Rounds = 10 },
                new Fdp.Toolkit.Tkb.Domain.AmmoLoadDto { AmmoGuid = unchecked((ulong)Fdp.Toolkit.Combat.Tests.M8Rounds.Apfsds), Rounds = 10 },
            } };
            var tank = new Fdp.Interfaces.TkbTemplate("Tank", Fdp.Toolkit.Combat.Tests.M8Rounds.TankGunType);
            tank.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { gun } });
            var all = new System.Collections.Generic.List<Fdp.Interfaces.TkbTemplate>(Fdp.Toolkit.Combat.Tests.M8Rounds.Templates())
                { tank, UtilityTestWorld.TankTemplate() };
            _world.UseTkb(all.ToArray());
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.AmmoLoadout>())
                _world.Repo.RegisterComponent<Fdp.Toolkit.Combat.Components.AmmoLoadout>();
            var shooter = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(shooter, new SimTransform { Position = Vector3.Zero });
            _world.SetType(shooter, Fdp.Toolkit.Combat.Tests.M8Rounds.TankGunType);
            _world.Repo.AddComponent(shooter, Fdp.Toolkit.Combat.Components.AmmoLoadout.From(gun.Loadout));

            var t72 = _world.SpawnTypedTarget(UtilityTestWorld.TankType, 800f, maxHealth: 2500f);   // faces the shooter: the 500 mm front
            Assert.Equal(1100f / 2500f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(shooter, t72)), precision: 4);
        }

        /// <summary>⭐ <c>CE-3071</c> — the target's OWN maximum counts (scenarios override it): a 50-HP tank dies to one TOW.</summary>
        [Fact]
        public void CE3071_Effectiveness_UsesTheTargetsOwnMaximum()
        {
            var (_, tow) = BradleyWithMounts();
            var tank = _world.SpawnTypedTarget(UtilityTestWorld.TankType, 1500f, maxHealth: 50f);
            Assert.Equal(1f, StandardInputs.WeaponEffectivenessVsTarget(MakeCtx(tow, tank)), precision: 4);
        }

        /// <summary>
        /// ⭐ <c>CE-3071</c> (A4) — each mount uses its OWN range: the TOW's 3750 m, not the 2500 m the mount child was stamped with
        /// (the platform's primary). A target at 3750 m is exactly at the TOW's range (1.0) and beyond the 25 mm's (1.5).
        /// </summary>
        [Fact]
        public void CE3071_RangeBandFit_UsesEachMountsOwnRange()
        {
            var (gun, tow) = BradleyWithMounts();
            var far = _world.SpawnTypedTarget(UtilityTestWorld.TankType, 3750f, maxHealth: 2500f);
            Assert.Equal(1.0f, StandardInputs.WeaponRangeBandFit(MakeCtx(tow, far)), precision: 4);
            Assert.Equal(1.5f, StandardInputs.WeaponRangeBandFit(MakeCtx(gun, far)), precision: 4);
        }

        /// <summary>⭐ <c>CE-3071</c> — rounds left on a log scale: 7 TOW ⇒ ln 8 / ln 301 ≈ 0.364, 300 of 25 mm ⇒ 1, none ⇒ 0.</summary>
        [Fact]
        public void CE3071_RoundsLeft_IsALogScale()
        {
            var (gun, tow) = BradleyWithMounts();
            Assert.Equal(MathF.Log(8f) / MathF.Log(301f), StandardInputs.RoundsLeft(MakeCtx(tow)), precision: 4);
            Assert.Equal(1f, StandardInputs.RoundsLeft(MakeCtx(gun)), precision: 4);
            _world.Repo.GetComponentRW<WeaponState>(tow).Ammo = 0;
            Assert.Equal(0f, StandardInputs.RoundsLeft(MakeCtx(tow)));
            Assert.Equal(0xCAE9, (int)(Fnv1a32("RoundsLeft") & 0xFFFF));
            Assert.Equal(StandardInputIds.RoundsLeft, (ushort)(Fnv1a32("RoundsLeft") & 0xFFFF));
        }
            /// <summary>
        /// ⭐ <c>CE-3084</c> (§3.3e F1) — <see cref="StandardInputs.ThreatInSight"/>: 1 only for a contact a sensor holds NOW by SIGHT
        /// that the unit remembers as identified; a heard-only track, a track it does not remember, an anonymous memory slot, or no
        /// track at all ⇒ 0.
        /// </summary>
        [Fact]
        public unsafe void CE3084_ThreatInSight_IsAVisualTrackOfARememberedIdentifiedContact()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            if (!repo.IsComponentTypeRegistered<TargetMemory>()) repo.RegisterComponent<TargetMemory>();
            var unit = repo.CreateEntity();
            var enemy = repo.CreateEntity();
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(unit)));                 // no components

            var mem = new TargetMemory { Count = 1 };
            mem.EntityIds[0] = (long)enemy.PackedValue;
            mem.Freshness[0] = PerceptionConstants.FreshnessSaturation;
            repo.AddComponent(unit, mem);
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)enemy.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(unit, tracks);
            Assert.Equal(1f, StandardInputs.ThreatInSight(MakeCtx(unit)));                 // seen now, remembered

            repo.GetComponentRW<ActiveSensorTracks>(unit).Modalities[0] = (byte)SensorModality.Acoustic;
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(unit)));                 // heard, not seen

            repo.GetComponentRW<ActiveSensorTracks>(unit).Modalities[0] = (byte)SensorModality.Visual;
            repo.GetComponentRW<TargetMemory>(unit).Count = 0;
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(unit)));                 // seen, but not a remembered threat

            repo.GetComponentRW<ActiveSensorTracks>(unit).Count = 0;
            repo.GetComponentRW<TargetMemory>(unit).Count = 1;
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(unit)));                 // remembered, not held by a sensor now

            Assert.Equal(StandardInputIds.ThreatInSight, (ushort)(Fnv1a32("ThreatInSight") & 0xFFFF));
        }

        /// <summary>
        /// ⭐ <c>CE-2120</c> (R-214) — a KILLED contact (entity kept, Health 0), remembered fresh and held by sight, is neither a
        /// live target nor a threat in sight ⇒ the attack approach does not flank a corpse. Alive again ⇒ both read 1.
        /// </summary>
        [Fact]
        public unsafe void CE2120_AKilledContact_IsNoLiveTarget_AndNoThreatInSight()
        {
            var repo = _world.Repo;
            if (!repo.IsComponentTypeRegistered<ActiveSensorTracks>()) repo.RegisterComponent<ActiveSensorTracks>();
            var self    = _world.SpawnAgent(1f, 1f);
            var contact = repo.CreateEntity();
            _world.SeedContact(self, contact, 50f, 1f, 0f, true);                          // fresh, Health 0 — killed
            var tracks = new ActiveSensorTracks { Count = 1 };
            tracks.EntityIds[0] = (long)contact.PackedValue;
            tracks.Modalities[0] = (byte)SensorModality.Visual;
            repo.AddComponent(self, tracks);

            Assert.Equal(0f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
            Assert.Equal(0f, StandardInputs.ThreatInSight(MakeCtx(self)));

            repo.GetComponentRW<Health>(contact).Current = 10f;                            // alive
            Assert.Equal(1f, StandardInputs.HaveLiveTarget(MakeCtx(self)));
            Assert.Equal(1f, StandardInputs.ThreatInSight(MakeCtx(self)));
        }
    }
}
