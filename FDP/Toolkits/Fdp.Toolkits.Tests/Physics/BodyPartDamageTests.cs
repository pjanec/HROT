using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Physics.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Tkb.Parameters;
using Xunit;

namespace Fdp.Toolkit.Physics.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3210</c> (S1b — docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md HL-4, HL-6..HL-8, HL-12) — a person's damage
    /// BY PART: the zones resolve through the type's override, its own armour, its DIS-class profile and the engine (each value says where
    /// it came from); a head hit counts ×4 and meets the helmet on the face entered; the Health owner keeps a level per part; a wounded leg
    /// slows him and a wounded arm spoils his aim; the muscle leaves a mark where the round struck.
    /// </summary>
    public sealed class BodyPartDamageTests : IDisposable
    {
        private const long Soldier = 1, Civilian = 2, Militia = 3, Vested = 4, Truck = 5, Tank = 6, Hmg = 7, Atgm = 8, Heli = 9, AttackJet = 10;
        private readonly EntityRepository _world = new();
        private readonly TkbDatabase _db = new();

        public BodyPartDamageTests()
        {
            _world.RegisterComponent<Health>();
            _world.RegisterComponent<ActorCapabilityState>();
            _world.RegisterComponent<MobilityKill>();
            _world.RegisterComponent<NetworkAuthority>();
            _world.RegisterComponent<NetworkIdentity>();
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<InjuryThresholds>();
            _world.RegisterComponent<PartDamage>();
            _world.RegisterComponent<HitMarks>();
            _world.RegisterEvent<DetonationNotification>();
            _world.RegisterEvent<DamageAssessedEvent>();
            _world.RegisterManagedEvent<DestroyEntityCommand>();

            _db.Register(Type(Soldier, new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army }));
            _db.Register(Type(Civilian, new DISEntityType { Kind = 3, Domain = 1 }));
            var militia = Type(Militia, new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army });
            militia.AddDescriptor(new BodyZonesDto { Zones = { new BodyZoneDto { Zone = "Torso", ArmourFront = 0, ArmourRear = 0 } } });
            _db.Register(militia);
            var vested = Type(Vested, new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army });
            vested.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 100f, ArmorFront = 8f });
            _db.Register(vested);
            _db.Register(Type(Truck, new DISEntityType { Kind = 1, Domain = 1, Category = 7 }));
            var tank = Type(Tank, new DISEntityType { Kind = 1, Domain = 1, Category = 1 });
            tank.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f, ArmorFront = 500f, ArmorSide = 80f, ArmorRear = 40f, ArmorTop = 30f });
            _db.Register(tank);
            foreach (var (id, cat, sub) in new[] { (Hmg, DisCodes.LandCategory.FixedGun, DisCodes.WeaponSystem.GunHmg), (Atgm, DisCodes.LandCategory.FixedLauncher, DisCodes.WeaponSystem.LauncherAtgm) })   // ⭐ CE-3214 — weapon systems (§5b's casing and health)
            {
                var w = Type(id, new DISEntityType { Kind = 1, Domain = 1, Category = cat, Subcategory = sub });
                w.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 80f, ArmorFront = 1.5f, ArmorSide = 1.5f, ArmorRear = 1.5f, ArmorTop = 1.5f });
                _db.Register(w);
            }
            foreach (var (id, cat) in new[] { (Heli, (byte)21), (AttackJet, (byte)2) })   // ⭐ CE-3215 — aircraft
            {
                var a = Type(id, new DISEntityType { Kind = 1, Domain = 2, Category = cat });
                a.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f, ArmorFront = 5f, ArmorSide = 5f, ArmorRear = 5f, ArmorTop = 5f });
                _db.Register(a);
            }
            _world.SetSingletonManaged<ITkbDatabase>(_db);
        }

        public void Dispose() => _world.Dispose();

        private static TkbTemplate Type(long id, DISEntityType dis) => new($"T{id}", id) { DisType = dis };

        private Entity Body(long type, float health = 100f)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            _world.AddComponent(e, new Health { Current = health, Max = health });
            _world.AddComponent(e, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));
            _world.AddComponent(e, new NetworkIdentity(9000 + e.Index));
            _world.SetAuthority<Health>(e, true);
            return e;
        }

        // ── the zones resolve, and say where each value came from ─────────────────────────────────────────────────────────────

        [Fact]
        public void CE3210_ASoldier_GetsTheSoldierProfile_HelmetAndVest_ByDis()
        {
            var body = BodyZones.Of(_db.GetByType(Soldier))!;
            Assert.Equal(BodyPlan.Person, body.Plan);
            Assert.Equal(ParameterProvenance.ReferenceByDis, body.ProfileProvenance);
            Assert.StartsWith("profile Soldier", body.Profile);
            var head = body.ZoneOf(PersonPart.Head)!;
            Assert.Equal("Head", head.Name);
            Assert.Equal(4f, head.Multiplier);
            Assert.Equal(0f, head.ArmourOn(Facing.Front));   // the face is open
            Assert.Equal(3f, head.ArmourOn(Facing.Side));    // the helmet
            Assert.Equal(5f, body.ZoneOf(PersonPart.Torso)!.ArmourOn(Facing.Front));   // the vest
            Assert.Equal("Leg", body.ZoneOf(PersonPart.ShinL)!.Name);
            Assert.Equal("Arm", body.ZoneOf(PersonPart.ForearmR)!.Name);
        }

        [Fact]
        public void CE3210_ACivilian_GetsThePersonProfile_NoArmour()
        {
            var body = BodyZones.Of(_db.GetByType(Civilian))!;
            Assert.StartsWith("profile Person", body.Profile);
            Assert.Equal(0f, body.ZoneOf(PersonPart.Head)!.ArmourOn(Facing.Side));
            Assert.Equal(0f, body.ZoneOf(PersonPart.Torso)!.ArmourOn(Facing.Front));
            Assert.Equal(4f, body.ZoneOf(PersonPart.Head)!.Multiplier);
        }

        [Fact]
        public void CE3210_ATypesSparseOverride_ChangesOnlyItsFields_AndIsExplicit()
        {
            var torso = BodyZones.Of(_db.GetByType(Militia))!.Zone("Torso")!;
            Assert.Equal(0f, torso.ArmourOn(Facing.Front));   // no vest
            Assert.Equal(ParameterProvenance.Explicit, torso.Sources["Armour.Front"].Provenance);
            var head = BodyZones.Of(_db.GetByType(Militia))!.Zone("Head")!;
            Assert.Equal(3f, head.ArmourOn(Facing.Side));     // the helmet is still the profile's
            Assert.Equal(ParameterProvenance.ReferenceByDis, head.Sources["Armour.Side"].Provenance);
        }

        [Fact]
        public void CE3210_APersonsOwnPlatformArmour_IsItsTorsos()
        {
            var torso = BodyZones.Of(_db.GetByType(Vested))!.Zone("Torso")!;
            Assert.Equal(8f, torso.ArmourOn(Facing.Front));
            Assert.Equal((ParameterProvenance.Explicit, "Combat.PlatformDef.ArmorFront"), torso.Sources["Armour.Front"]);
            Assert.Equal(5f, torso.ArmourOn(Facing.Rear));    // the profile's, where the type said nothing
        }

        [Fact]
        public void CE3210_AVehicle_HasNoPersonBody_EvenThroughTheEntityLookup()
        {
            Assert.Null(BodyZones.Of(_db.GetByType(Truck)));
            Assert.Null(BodyZones.Of(_world, Body(Truck)));
            var untyped = _world.CreateEntity();
            Assert.NotNull(BodyZones.Of(_world, untyped));   // ⭐ a person with no type: the engine's person body
        }

        [Fact]
        public void CE3210_TkbResolve_ReportsTheBodyZones_WithTheirSources()
        {
            var all = ParameterResolver.ResolveAll(_db.GetByType(Militia));
            var vest = all.Single(p => p.Name == "Body.Torso.Armour.Front");
            Assert.Equal(0f, vest.Value);
            Assert.Equal(ParameterProvenance.Explicit, vest.Provenance);
            var head = all.Single(p => p.Name == "Body.Head.Multiplier");
            Assert.Equal(4f, head.Value);
            Assert.Equal(ParameterProvenance.ReferenceByDis, head.Provenance);
            Assert.DoesNotContain(ParameterResolver.ResolveAll(_db.GetByType(Truck)), p => p.Name.StartsWith("Body."));
        }

        // ── the damage step: the zone's armour on the face entered, × its multiplier ─────────────────────────────────────────

        private float Assess(Entity target, byte part, Facing face, float penetration, float damage = 10f)
        {
            _world.Bus.Publish(new DetonationNotification
            {
                Target = target, HasBodyPart = part == PersonPart.None ? (byte)0 : (byte)1, BodyPart = part, Face = (byte)face,
                Penetration = penetration, Damage = damage,
            });
            _world.Bus.SwapBuffers();
            new DamageCalculationSystem().Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var assessed = Assert.Single(_world.Bus.Read<DamageAssessedEvent>().ToArray(), e => !(e.Effect == HitEffect.Stun && e.TotalDamage == 0f));
            Assert.Equal(part == PersonPart.None ? 0 : 1, assessed.HasBodyPart);
            if (part != PersonPart.None) Assert.Equal(part, assessed.BodyPart);
            return assessed.TotalDamage;
        }

        [Fact]
        public void CE3210_AHeadHit_CountsFourTimes_ALegHalf()
        {
            var man = Body(Civilian);
            Assert.Equal(40f, Assess(man, PersonPart.Head, Facing.Front, penetration: 0f));
            Assert.Equal(5f, Assess(man, PersonPart.ThighL, Facing.Front, penetration: 0f));
            Assert.Equal(10f, Assess(man, PersonPart.None, Facing.Front, penetration: 0f));   // ⛔ no part ⇒ the whole body, as before
        }

        [Fact]
        public void CE3210_TheHelmet_StopsMoreFromTheSideThanTheOpenFace()
        {
            var man = Body(Soldier);
            float face = Assess(man, PersonPart.Head, Facing.Front, penetration: 3f);
            float side = Assess(man, PersonPart.Head, Facing.Side, penetration: 3f);
            Assert.True(side < face, $"helmet side {side} should take less than the open face {face}");
        }

        // ── ⭐⭐ CE-2571 — the HIT SHOCK (docs/DESIGN_Injury_States.md §10, HS-1…HS-6) ─────────────────────────────────────────────

        /// <summary>The hit's DAMAGE event (⭐ CE-3931: a hit that throws him down also publishes its unsteady stun — <see cref="Shots"/> has both).</summary>
        private DamageAssessedEvent Shot(Entity target, byte part, Facing face, float penetration, float hitX = 1f)
            => Assert.Single(Shots(target, part, face, penetration, hitX), e => !(e.Effect == HitEffect.Stun && e.TotalDamage == 0f));

        private DamageAssessedEvent[] Shots(Entity target, byte part, Facing face, float penetration, float hitX = 1f)
        {
            _world.Bus.Publish(new DetonationNotification
            {
                Target = target, HasBodyPart = 1, BodyPart = part, Face = (byte)face, Penetration = penetration, Damage = 30f, HitX = hitX,
            });
            _world.Bus.SwapBuffers();
            new DamageCalculationSystem().Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            return _world.Bus.Read<DamageAssessedEvent>().ToArray();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3931</c> (🔒 user 2026-12-30: <i>"yes, floor head torso leg, keep arm"</i>) — a hit that THROWS the man down (head, torso, leg: a zone shock of 3 s or
        /// more) keeps him down at least the shocked rise (5 s) and then leaves him unsteady (stunned) 2.6 s past it; an ARM hit stays a stagger — its own seconds, no
        /// stun. 🔴 Red-proofs (compiling): the floor dropped ⇒ the leg / the stopped head under 5 s · the throws-down test dropped ⇒ the arm floored to 5 s.
        /// </summary>
        [Fact]
        public void CE3931_AHitThatThrowsHimDown_KeepsHimDownTheShockedRise_ThenUnsteady_AnArmHitStaysAStagger()
        {
            var civilian = Body(Civilian);
            var soldier = Body(Soldier);
            for (int i = 0; i < 6; i++)   // across the ±30 % spread
            {
                float x = 1f + i * 0.37f;
                var leg = Shots(civilian, PersonPart.ThighL, Facing.Front, 30f, hitX: x);
                var legDown = leg.Single(e => e.Effect == HitEffect.Impact);
                Assert.True((float)legDown.EffectSeconds >= 5f - 1e-3f, $"leg {(float)legDown.EffectSeconds} s");
                Assert.Equal((double)legDown.EffectSeconds + 2.6, (double)leg.Single(e => e.Effect == HitEffect.Stun).EffectSeconds, 3);

                var stoppedTorso = Shot(soldier, PersonPart.Torso, Facing.Front, 1f, hitX: x);   // the vest takes it: 5 s ± 30 %, floored
                Assert.True((float)stoppedTorso.EffectSeconds >= 5f - 1e-3f, $"stopped torso {(float)stoppedTorso.EffectSeconds} s");

                var arm = Shots(civilian, PersonPart.UpperArmL, Facing.Front, 30f, hitX: x);
                var armDown = arm.Single(e => e.Effect == HitEffect.Impact);
                Assert.InRange((float)armDown.EffectSeconds, 2f * 0.7f, 2f * 1.3f);   // ⭐ kept: a stagger
                Assert.DoesNotContain(arm, e => e.Effect == HitEffect.Stun);
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2571</c> — a round on a PERSON knocks him down (the lethal <see cref="HitEffect.Impact"/>, stored as the knockdown) for the
        /// zone's seconds ±30 %: the soldier's vest TAKES a weak round ⇒ the torso's stopped 5 s and almost no damage; a rifle round through it ⇒
        /// the torso's 8 s and the damage; a civilian (no vest) ⇒ 8 s; a leg ⇒ 4 s; the open face of the head ⇒ 0 (no shock: ×4 does the rest);
        /// a vehicle ⇒ Kinetic, no shock. The same hit gives the same seconds (deterministic, HS-6). 🔴 Red-proof: the shock dropped from the
        /// damage step ⇒ Kinetic everywhere ⇒ red.
        /// </summary>
        [Fact]
        public void CE2571_ARoundOnAPerson_KnocksHimDown_ByTheZone_AndByWhetherTheArmourTookIt()
        {
            var soldier = Body(Soldier);
            var stopped = Shot(soldier, PersonPart.Torso, Facing.Front, penetration: 1f);    // the vest (5 mm) takes a 1 mm round
            Assert.Equal(HitEffect.Impact, stopped.Effect);
            Assert.InRange((float)stopped.EffectSeconds, 5f * 0.7f, 5f * 1.3f);
            Assert.True(stopped.TotalDamage < 15f, $"the vest took most of it: {stopped.TotalDamage}");
            var through = Shot(soldier, PersonPart.Torso, Facing.Front, penetration: 30f);   // a rifle round through it
            Assert.Equal(HitEffect.Impact, through.Effect);
            Assert.InRange((float)through.EffectSeconds, 8f * 0.7f, 8f * 1.3f);
            Assert.True(through.TotalDamage > 25f, $"through: {through.TotalDamage}");

            var civilian = Body(Civilian);
            Assert.InRange((float)Shot(civilian, PersonPart.Torso, Facing.Front, 1f).EffectSeconds, 8f * 0.7f, 8f * 1.3f);   // no vest: through
            Assert.InRange((float)Shot(civilian, PersonPart.ThighL, Facing.Front, 30f).EffectSeconds, 4f * 0.7f, 4f * 1.3f);
            var face = Shot(civilian, PersonPart.Head, Facing.Front, 30f);
            Assert.Equal(HitEffect.Kinetic, face.Effect);   // through the head: no shock seconds (×4 kills or downs him)

            Assert.Equal(HitEffect.Kinetic, Shot(Body(Truck), 0, Facing.Front, 30f).Effect);   // ⛔ a vehicle: no person zone, no shock

            float a = (float)Shot(civilian, PersonPart.Torso, Facing.Front, 30f, hitX: 3f).EffectSeconds;
            float b = (float)Shot(civilian, PersonPart.Torso, Facing.Front, 30f, hitX: 3f).EffectSeconds;
            Assert.Equal(a, b);   // HS-6: the same hit, the same seconds
        }

        // ── the Health owner keeps a level per part ─────────────────────────────────────────────────────────────────────────

        [Fact]
        public void CE3210_HealthApplication_WritesTheLevel_OnThePartHit()
        {
            var man = Body(Soldier, health: 100f);
            _world.Bus.Publish(new DamageAssessedEvent { HitEntity = man, TotalDamage = 25f, HasBodyPart = 1, BodyPart = PersonPart.ShinR });
            _world.Bus.SwapBuffers();
            new HealthApplicationSystem().Execute(_world, 0.016f);

            Assert.Equal(75f, _world.GetComponentRO<Health>(man).Current);
            var parts = _world.GetComponentRO<PartDamage>(man);
            Assert.Equal(BodyPlan.Person, parts.Plan);
            Assert.Equal(64, parts.LevelOf(PersonPart.ShinR));   // a quarter of his health ⇒ the starter wound threshold
            Assert.Equal(0, parts.LevelOf(PersonPart.ShinL));
        }

        [Fact]
        public void CE3210_PartDamage_IsWrittenOnTheHealthOwnerOnly()
        {
            var replica = _world.CreateEntity();
            _world.AddComponent(replica, new Health { Current = 100f, Max = 100f });
            _world.AddComponent(replica, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            _world.Bus.Publish(new DamageAssessedEvent { HitEntity = replica, TotalDamage = 25f, HasBodyPart = 1, BodyPart = PersonPart.Head });
            _world.Bus.SwapBuffers();
            new HealthApplicationSystem().Execute(_world, 0.016f);
            Assert.False(_world.HasComponent<PartDamage>(replica));   // ⭐ the owner's level arrives by replication (dtPartDamage)
        }

        [Fact]
        public void CE3210_AHitWithNoPart_AddsNoPartDamage()
        {
            var man = Body(Soldier);
            _world.Bus.Publish(new DamageAssessedEvent { HitEntity = man, TotalDamage = 25f });
            _world.Bus.SwapBuffers();
            new HealthApplicationSystem().Execute(_world, 0.016f);
            Assert.False(_world.HasComponent<PartDamage>(man));
        }

        // ── the derived wounds ──────────────────────────────────────────────────────────────────────────────────────────────

        private void Wound(Entity man, byte part, int level)
        {
            if (!_world.HasComponent<PartDamage>(man)) _world.AddComponent(man, new PartDamage { Plan = BodyPlan.Person });
            _world.GetComponentRW<PartDamage>(man).Add(part, level);
        }

        [Fact]
        public void CE3210_AWoundedLeg_SlowsHim_BelowTheThreshold_NothingChanges()
        {
            var man = Body(Soldier);
            Wound(man, PersonPart.ShinL, 63);
            Assert.Equal(1f, Injury.SpeedFactor(_world, man));
            Wound(man, PersonPart.ShinL, 1);
            Assert.Equal(Wounds.WoundedLegSpeedFactor, Injury.SpeedFactor(_world, man));
            Assert.False(Wounds.ArmWounded(_world, man));
        }

        [Fact]
        public void CE3210_AWoundedArm_WidensHisAim_NotHisSpeed()
        {
            var man = Body(Soldier);
            Assert.Equal(1f, Wounds.AimFactor(_world, man));
            Wound(man, PersonPart.ForearmR, 200);
            Assert.Equal(Wounds.WoundedAimFactor, Wounds.AimFactor(_world, man));
            Assert.Equal(1f, Injury.SpeedFactor(_world, man));
        }

        // ── the marks the rounds leave ──────────────────────────────────────────────────────────────────────────────────────

        [Fact]
        public void CE3210_HitMarks_IsARing_TheOldestGoesFirst_TheSequenceRuns()
        {
            var marks = new HitMarks();
            for (int i = 0; i < HitMarks.Capacity + 3; i++)
                marks.Add((byte)(i % 10), new Vector3(0.25f, -0.5f, 0.125f), (byte)Facing.Side, HitMarkKind.Bullet);
            Assert.Equal(HitMarks.Capacity + 3, marks.NextSeq);
            Assert.Equal(HitMarks.Capacity, marks.Count);
            Assert.False(marks.TryGet(2, out _, out _, out _, out _));   // overwritten
            Assert.True(marks.TryGet(3, out var part, out var local, out var face, out var kind));
            Assert.Equal(3, part);
            Assert.Equal((byte)Facing.Side, face);
            Assert.Equal(HitMarkKind.Bullet, kind);
            Assert.InRange(local.X, 0.2499f, 0.2501f);
            Assert.InRange(local.Y, -0.5001f, -0.4999f);
            Assert.False(marks.TryGet(HitMarks.Capacity + 3, out _, out _, out _, out _));   // not written yet
        }

        [Fact]
        public void CE3210_FragmentMarks_AreSampled_Capped_OnTheFaceTowardTheBurst_AndRepeat()
        {
            var a = Body(Soldier);
            var b = Body(Soldier);
            AreaEffectSystem.MarkFragments(_world, a, hits: 40, burstSeq: 7, Facing.Side);
            Assert.Equal(AreaEffectSystem.MaxFragmentMarks, _world.GetComponentRO<HitMarks>(a).NextSeq);
            for (int seq = 0; seq < AreaEffectSystem.MaxFragmentMarks; seq++)
            {
                Assert.True(_world.GetComponentRO<HitMarks>(a).TryGet(seq, out var part, out var local, out var face, out var kind));
                Assert.InRange(part, 0, PersonPart.Count - 1);
                Assert.Equal(((byte)Facing.Side, HitMarkKind.Fragment), (face, kind));
                Assert.InRange(local.Y, 0.4999f, 0.5001f);   // on the side face of the part
            }
            // the same burst and body draw the same marks (a replay agrees); a later mark is added after, never over, the earlier ones
            var first = _world.GetComponentRO<HitMarks>(a);
            Assert.False(_world.HasComponent<HitMarks>(b));
            AreaEffectSystem.MarkFragments(_world, a, hits: 1, burstSeq: 7, Facing.Side);
            Assert.Equal(AreaEffectSystem.MaxFragmentMarks + 1, _world.GetComponentRO<HitMarks>(a).NextSeq);
            Assert.True(_world.GetComponentRO<HitMarks>(a).TryGet(AreaEffectSystem.MaxFragmentMarks, out var p1, out var l1, out _, out _));
            Assert.True(first.TryGet(0, out var p0, out var l0, out _, out _));
            Assert.Equal((p0, l0), (p1, l1));
        }

        [Fact]
        public void CE3210_HitResolution_LeavesAMark_OnThePartStruck()
        {
            _world.RegisterEvent<RaycastResultEvent>();
            _world.RegisterEvent<HitEvent>();
            var man = Body(Soldier);
            var miss = Body(Soldier);
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(999), HitEntity = man, T = 0.5f,
                Start = Vector3.Zero, End = new Vector3(10, 0, 0),
                HasBodyPart = 1, BodyPart = PersonPart.Head, Face = (byte)Facing.Front, LocalPoint = new Vector3(0.1f, 0f, 0.3f),
            } });
            _world.Bus.SwapBuffers();
            new HitResolutionSystem().Execute(_world, 0.016f);

            var marks = _world.GetComponentRO<HitMarks>(man);
            Assert.Equal(1, marks.NextSeq);
            Assert.True(marks.TryGet(0, out var part, out var local, out _, out var kind));
            Assert.Equal(PersonPart.Head, part);
            Assert.Equal(HitMarkKind.Bullet, kind);
            Assert.InRange(local.Z, 0.299f, 0.301f);
            Assert.False(_world.HasComponent<HitMarks>(miss));   // ⭐ only a body that was struck carries marks
        }
    
        // ── ⭐⭐ CE-3211 (§9 S2) — a ground vehicle's compartments ──────────────────────────────────────────────────────────────────

        [Fact]
        public void CE3211_ATank_GetsTheTankProfile_ItsKit_AndInheritsItsPlatformArmour()
        {
            var body = BodyZones.Of(_db.GetByType(Tank))!;
            Assert.Equal((BodyPlan.TrackedVehicle, "Tank", EngineEnd.Rear), (body.Plan, body.Kit, body.EngineEnd));
            Assert.True(float.IsNaN(body.ZoneOf(VehiclePart.Turret)!.ArmourOn(Facing.Front)));   // the platform's, kept by ArmorModel
            Assert.Equal("Engine", body.ZoneOf(VehiclePart.Engine)!.Name);
            Assert.Equal(WoundEffect.Mobility, body.ZoneOf(VehiclePart.RunningGearR)!.Effect);
            Assert.NotNull(VehicleBody.Of(_db.GetByType(Tank)));
            Assert.Null(BodyZones.Of(_db.GetByType(Truck)));   // ⛔ a vehicle with no combat platform has no body (S2-5)

            var resolved = ParameterResolver.ResolveAll(_db.GetByType(Tank));
            var turretFront = resolved.Single(p => p.Name == "Body.Turret.Armour.Front");
            Assert.Equal((500f, ParameterProvenance.Explicit), (turretFront.Value, turretFront.Provenance));
            Assert.StartsWith("inherited", turretFront.Source);
        }

        [Fact]
        public void CE3211_ATurretHit_MeetsThePlatformArmour_OnTheFaceEntered_AndAGunHitCountsAFifth()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            var tank = Body(Tank, health: 1000f);
            _world.AddComponent(tank, new SimTransform { Rotation = Quaternion.Identity });   // the damage step reads the armour only on a placed body
            float wholeSide = Assess(tank, VehiclePart.Hull, Facing.Side, penetration: 300f, damage: 100f);   // the hull: × 1, the platform's side
            Assert.True(wholeSide > 50f, $"a 300 mm round should get through 80 mm of side armour: {wholeSide}");
            Assert.Equal(wholeSide, Assess(tank, VehiclePart.Turret, Facing.Side, penetration: 300f, damage: 100f), 3);
            Assert.True(Assess(tank, VehiclePart.Turret, Facing.Front, penetration: 300f, damage: 100f) < wholeSide / 2f);   // 500 mm in front
            Assert.Equal(wholeSide * 0.2f, Assess(tank, VehiclePart.Gun, Facing.Side, penetration: 300f, damage: 100f), 3);
        }

        private Entity Armed(long type, float health = 1000f)
        {
            var e = Body(type, health: health);
            _world.AddComponent(e, new ActorCapabilityState { Capabilities = ActorCapabilities.CanMove | ActorCapabilities.CanShoot });
            return e;
        }

        private void Apply(Entity e, byte part, float damage)
        {
            _world.Bus.Publish(new DamageAssessedEvent { HitEntity = e, TotalDamage = damage, HasBodyPart = 1, BodyPart = part });
            _world.Bus.SwapBuffers();
            new HealthApplicationSystem().Execute(_world, 0.016f);
        }

        [Fact]
        public void CE3211_AWreckedTrack_IsTheMobilityKill_AWreckedGun_TheFirepowerKill()
        {
            var a = Armed(Tank);
            Apply(a, VehiclePart.RunningGearL, 100f);   // 10 % of its health on the track ⇒ level 26, under 32: still moves
            Assert.Equal(ActorCapabilities.CanMove | ActorCapabilities.CanShoot, _world.GetComponentRO<ActorCapabilityState>(a).Capabilities);
            Apply(a, VehiclePart.RunningGearL, 50f);    // level 39 ⇒ the mobility kill
            Assert.Equal(ActorCapabilities.CanShoot, _world.GetComponentRO<ActorCapabilityState>(a).Capabilities);
            Assert.Equal(BodyPlan.TrackedVehicle, _world.GetComponentRO<PartDamage>(a).Plan);

            var b = Armed(Tank);
            Apply(b, VehiclePart.Gun, 150f);
            Assert.Equal(ActorCapabilities.CanMove, _world.GetComponentRO<ActorCapabilityState>(b).Capabilities);
            var c = Armed(Tank);
            Apply(c, VehiclePart.Hull, 200f);             // level 51, under the hull's 60: health only
            Assert.Equal(ActorCapabilities.CanMove | ActorCapabilities.CanShoot, _world.GetComponentRO<ActorCapabilityState>(c).Capabilities);
            Apply(c, VehiclePart.Hull, 100f);             // ⭐ CE-13340 (R-263) — level 77: the crew compartment struck ⇒ it can no longer fight (firepower), it still drives
            Assert.Equal(ActorCapabilities.CanMove, _world.GetComponentRO<ActorCapabilityState>(c).Capabilities);
        }

        // ── ⭐⭐ CE-4670 (vehicle appearance VA-S1, VA-7) — the kill KIND, decided once on the hit that kills ─────────────────────────────

        /// <summary>
        /// ⭐ <c>CE-4670</c> (VA-7) — the Health owner decides HOW a vehicle was destroyed from the killing hit's part and the class's stowage (the
        /// <c>Tank</c> profile: ammunition in the turret, fuel at the engine): turret ⇒ Catastrophic, engine ⇒ BurntOut, hull ⇒ KnockedOut, a blast with
        /// no part ⇒ KnockedOut; a wounding hit decides nothing, and a later hit on the wreck never changes it. A person stays None.
        /// 🔴 Red-proof: with the decision removed every kind reads None.
        /// </summary>
        [Fact]
        public void CE4670_TheKillKind_FollowsTheKillingHitsPart_AndIsDecidedOnce()
        {
            var turret = Armed(Tank);
            Apply(turret, VehiclePart.Turret, 400f);
            Assert.Equal(DestructionKind.None, _world.GetComponentRO<Health>(turret).Destruction);   // wounded: no kind yet
            Apply(turret, VehiclePart.Turret, 700f);
            Assert.Equal(DestructionKind.Catastrophic, _world.GetComponentRO<Health>(turret).Destruction);
            Apply(turret, VehiclePart.Engine, 500f);                                                   // a hit on the wreck
            Assert.Equal(DestructionKind.Catastrophic, _world.GetComponentRO<Health>(turret).Destruction);

            var engine = Armed(Tank);
            Apply(engine, VehiclePart.Engine, 1200f);
            Assert.Equal(DestructionKind.BurntOut, _world.GetComponentRO<Health>(engine).Destruction);

            var hull = Armed(Tank);
            Apply(hull, VehiclePart.Hull, 1200f);
            Assert.Equal(DestructionKind.KnockedOut, _world.GetComponentRO<Health>(hull).Destruction);

            var blast = Armed(Tank);
            _world.Bus.Publish(new DamageAssessedEvent { HitEntity = blast, TotalDamage = 1200f });
            _world.Bus.SwapBuffers();
            new HealthApplicationSystem().Execute(_world, 0.016f);
            Assert.Equal(DestructionKind.KnockedOut, _world.GetComponentRO<Health>(blast).Destruction);

            var man = Body(Soldier);
            Apply(man, PersonPart.Torso, 200f);
            Assert.Equal(0f, _world.GetComponentRO<Health>(man).Current);
            Assert.Equal(DestructionKind.None, _world.GetComponentRO<Health>(man).Destruction);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3791</c> (Vehicles_With_Decks §3d-1) — A ROUND ON A BOAT WITH NO LAYOUT GOES ON INSIDE: a patrol craft (the PatrolCraft profile, DIS 1.3.*.7 — the CB90 has no layout) struck
        /// on its HULL box abeam of its magazine by a round that passes its 6 mm side strikes the MAGAZINE inside too (a second detonation, on part 7, weakened by the plate); a round the side
        /// stops (3 mm) strikes nothing inside; a TANK's hull hit (not a watercraft) is not followed. 🔴 Red-proof: the walk not called from HitResolutionSystem ⇒ no magazine detonation.
        /// </summary>
        [Fact]
        public void CE3791_ARoundThroughABoatsHullBox_StrikesTheMagazineInside_IfThePlatePassesIt()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            if (!_world.IsComponentTypeRegistered<BallisticProjectile>()) _world.RegisterComponent<BallisticProjectile>();
            _world.RegisterEvent<RaycastResultEvent>();
            _world.RegisterEvent<HitEvent>();
            const long Patrol = 21;
            var t = Type(Patrol, new DISEntityType { Kind = 1, Domain = 3, Category = 7 });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f, ArmorFront = 6f, ArmorSide = 6f, ArmorRear = 6f, ArmorTop = 6f });
            _db.Register(t);
            var boat = Body(Patrol, health: 1000f);
            _world.AddComponent(boat, new SimTransform { Rotation = Quaternion.Identity });
            var shape = VehicleBody.Of(_world, boat)!;
            Assert.Equal(BodyPlan.Watercraft, shape.Plan);
            Span<BodyBox> boxes = stackalloc BodyBox[VehicleBody.MaxBoxes];
            int nb = VehicleBody.Pose(shape, VehicleBody.SizeOf(_world, boat, shape), 0f, 0f, boxes);
            Vector3 magazine = default;
            for (int i = 0; i < nb; i++) if (boxes[i].Part == VehiclePart.Magazine) magazine = boxes[i].Centre;
            Assert.NotEqual(default, magazine);
            var a = new Vector3(magazine.X, -20f, magazine.Z); var b = new Vector3(magazine.X, 20f, magazine.Z);   // abeam, through the magazine
            Span<BodyPartHitResult> entries = stackalloc BodyPartHitResult[VehicleBody.MaxBoxes];
            int ne = BodyPartHit.Entries(boxes[..nb], Vector3.Zero, Quaternion.Identity, a, b, entries);
            Assert.True(ne > 0 && entries[0].Part == VehiclePart.Hull, "the premise: the line meets the hull first");

            List<DetonationNotification> Shoot(Entity target, float penetration, Vector3 from, Vector3 to, float t0, long ammo = 0)
            {
                var round = _world.CreateEntity();
                _world.AddComponent(round, new BallisticProjectile { Penetration = penetration, Damage = 40f, Ammo = ammo });
                _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
                {
                    HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(round), HitEntity = target, T = t0, Start = from, End = to,
                    HasBodyPart = 1, BodyPart = VehiclePart.Hull, Face = (byte)Facing.Side,
                } });
                _world.Bus.SwapBuffers();
                new HitResolutionSystem().Execute(_world, 0.016f);
                _world.Bus.SwapBuffers();
                return _world.Bus.Read<DetonationNotification>().ToArray().ToList();
            }
            var through = Shoot(boat, 30f, a, b, entries[0].T);
            Assert.Contains(through, d => d.HasBodyPart == 0 || d.BodyPart == VehiclePart.Hull);   // the hull hit itself
            var mag = Assert.Single(through, d => d.HasBodyPart != 0 && d.BodyPart == VehiclePart.Magazine);
            Assert.True(mag.Penetration < 30f && mag.Penetration > 0f, $"weakened by the plate: {mag.Penetration}");

            var stopped = Shoot(boat, 3f, a, b, entries[0].T);
            Assert.DoesNotContain(stopped, d => d.HasBodyPart != 0 && d.BodyPart != VehiclePart.Hull);

            var tank = Body(Tank, health: 1000f);
            _world.AddComponent(tank, new SimTransform { Rotation = Quaternion.Identity });
            var onTank = Shoot(tank, 900f, AlongX0, AlongX1, 0.45f);
            Assert.Single(onTank);

            // ⭐⭐ CE-3802 — an HE round on the hull box is ONE burst, however many parts inside it meets. 🔴 Red-proof: the inner hits unmarked (or the area
            //   effect not skipping them) ⇒ one burst per part.
            const long HeRound = 7301;
            var he = new TkbTemplate("he round", HeRound) { DisType = new DISEntityType { Kind = 2 } };
            he.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, ExplosiveKg = 0.2f, BlastLethalDamage = 100f, BlastLethalRadiusM = 1f, BlastInjuryRadiusM = 3f });
            _db.Register(he);
            var second = Body(Patrol, health: 1000f);
            _world.AddComponent(second, new SimTransform { Rotation = Quaternion.Identity });
            var burstOn = Shoot(second, 30f, a, b, entries[0].T, HeRound);
            Assert.Contains(burstOn, d => d.HasBodyPart == DetonationNotification.OnInnerPart);
            var area = new Fdp.Toolkit.Combat.Systems.AreaEffectSystem();
            _world.Bus.SwapBuffers();
            foreach (var d in burstOn) _world.Bus.Publish(d);
            _world.Bus.SwapBuffers();
            area.Execute(_world, 0.016f);
            Assert.Equal(1, area.Assessed);
            new Fdp.Toolkit.Combat.DetonationMemorySystem().Execute(_world, 0.016f);
            Assert.Equal(1, Fdp.Toolkit.Combat.RecentDetonations.CountOf(_world));   // one burst remembered

        }

        /// <summary>
        /// ⭐⭐ <c>CE-3833</c> (hit-location §20) — A HIT ON THE RADAR SILENCES IT: a radar SAM (the AirDefenceVehicle profile, DIS 1.1.*.28) whose radar is searching radiates; 100 on its
        /// HULL leaves it radiating; 150 on its RADAR (part 8 — the mast: level 38, under Sensors 48) still radiates; 100 more (level 63 ≥ 48) and it radiates
        /// NO more — the radar sensor, the warning receivers and the direction finding all read that one rule — while it is still in the fight, moving and shooting (it only lost its eyes).
        /// The wound is the replicated and saved <c>PartDamage</c> (DataPolicy.Default), as the mobility kill's. 🔴 Red-proofs: the Sensors test dropped from <c>Radiates</c> ⇒ it still radiates;
        /// the profile's Radar zone removed ⇒ it still radiates.
        /// </summary>
        [Fact]
        public void CE3833_AHitOnTheRadar_SilencesIt_AHullHitDoesNot()
        {
            const long Sam = 22;
            var samType = Type(Sam, new DISEntityType { Kind = 1, Domain = 1, Country = 222, Category = 28, Subcategory = 200 });
            samType.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f, ArmorFront = 20f, ArmorSide = 10f, ArmorRear = 10f, ArmorTop = 5f });
            _db.Register(samType);
            Assert.NotNull(BodyZones.Of(_db.GetByType(Sam))!.Zone("Radar"));
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Radar.RadarEmission>()) _world.RegisterComponent<Fdp.Toolkit.Perception.Radar.RadarEmission>();
            var sam = Armed(Sam);
            _world.AddComponent(sam, new Fdp.Toolkit.Perception.Radar.RadarEmission { Mode = Fdp.Toolkit.Perception.Radar.RadarMode.Search, RangeM = 8000f });
            bool On() => Fdp.Toolkit.Perception.Radar.RadarEmissions.IsOn(_world, sam);
            Assert.True(On(), "searching: it radiates");
            Apply(sam, VehiclePart.Hull, 100f);
            Assert.True(On(), "a hull hit: the radar is untouched");
            Apply(sam, VehiclePart.Sensor, 150f);   // level 38 (150 of 1000 health × 255)
            Assert.True(On(), "a light radar hit (under the threshold): still radiating");
            Apply(sam, VehiclePart.Sensor, 100f);   // level 63 ≥ 48
            Assert.True(Wounds.Has(_world, sam, Fdp.Toolkit.Tkb.Domain.WoundEffect.Sensors));
            Assert.False(On(), "the radar is shot out: no emission, no detection");
            Assert.True(Fdp.Toolkit.Combat.Injury.IsInTheFight(_world, sam), "… while the vehicle is still in the fight");
            Assert.Equal(ActorCapabilities.CanMove | ActorCapabilities.CanShoot, _world.GetComponentRO<ActorCapabilityState>(sam).Capabilities);
            Assert.Equal(Fdp.Core.DataPolicy.Default, typeof(PartDamage).GetCustomAttributes(typeof(Fdp.Core.DataPolicyAttribute), false).Cast<Fdp.Core.DataPolicyAttribute>().Single().Policy);   // replicated, recorded, saved
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3790</c> (Vehicles_With_Decks §3d-1) — A BOAT FOUNDERS BY FLOODING: a landing craft (the LandingCraft profile, DIS 1.3.*.11) floating at z 0 takes a round on its HULL
        /// above the waterline (z 1.0) at a tenth of its damage, the same round below it (z −0.5) whole; a round on its ENGINE above the water keeps the engine's full ×0.8 — wrecking a part
        /// is real damage. A tank (not a watercraft) hit at z 1.0 takes it whole. ② A 400 hit on its ENGINE knocks the engine out (its level whole) and costs the craft 40 health. 🔴 Red-proofs: the share not applied ⇒ 10
        /// above the water; the inner share not applied ⇒ 600 health left.
        /// </summary>
        [Fact]
        public void CE3790_ABoatsHullHoleAboveTheWater_CostsItOnlyAShare_BelowIt_Whole()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            const long Boat = 20;
            var boatType = Type(Boat, new DISEntityType { Kind = 1, Domain = 3, Category = 11 });
            boatType.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f });
            _db.Register(boatType);
            Assert.Equal(BodyPlan.Watercraft, BodyZones.Of(_db.GetByType(Boat))!.Plan);
            var boat = Body(Boat, health: 1000f);
            _world.AddComponent(boat, new SimTransform { Rotation = Quaternion.Identity });
            float At(Entity e, byte part, float z)
            {
                _world.Bus.Publish(new DetonationNotification { Target = e, HasBodyPart = part == 255 ? (byte)0 : (byte)1, BodyPart = part == 255 ? (byte)0 : part, HitZ = z, Damage = 10f });
                _world.Bus.SwapBuffers();
                new DamageCalculationSystem().Execute(_world, 0.016f);
                _world.Bus.SwapBuffers();
                return Assert.Single(_world.Bus.Read<DamageAssessedEvent>().ToArray()).TotalDamage;
            }
            Assert.Equal(1f, At(boat, 255, 1.0f), 3);                   // the hull above the water: a share
            Assert.Equal(1f, At(boat, VehiclePart.Hull, 1.0f), 3);      // the Hull part the same
            Assert.Equal(10f, At(boat, 255, -0.5f), 3);                 // below the waterline: whole (flooding)
            Assert.Equal(8f, At(boat, VehiclePart.Engine, 1.0f), 3);    // a part inside: its full zone dose
            var tank = Body(Tank, health: 1000f);
            _world.AddComponent(tank, new SimTransform { Rotation = Quaternion.Identity });
            Assert.Equal(10f, At(tank, 255, 1.0f), 3);                  // not a boat: unchanged

            // ② a part INSIDE: wrecked by the full dose (the engine past Mobility), the craft's health only a share
            Apply(boat, VehiclePart.Engine, 400f);   // level 102 ≥ 48
            Assert.True(Wounds.Has(_world, boat, Fdp.Toolkit.Tkb.Domain.WoundEffect.Mobility));
            Assert.Equal(960f, _world.GetComponentRO<Health>(boat).Current, 3);
            Apply(boat, VehiclePart.Hull, 100f);     // the hull itself (scored above): whole here
            Assert.Equal(860f, _world.GetComponentRO<Health>(boat).Current, 3);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3752</c> (Vehicles_With_Decks §3d, C-9 — 🔒 <i>"magazine would blow on enough damage"</i>) — THE MAGAZINE BLOWS AT ITS THRESHOLD, not only on the killing hit: a tank
        /// (1000 health) hit 650 on its turret is a firepower kill and still alive (level 165: past Firepower 160, under the magazine's 200); 200 more — not lethal, 150 health left —
        /// takes the turret to 216 ⇒ Health 0 and DestructionKind.Catastrophic (the brew-up); the same damage on the HULL ⇒ alive, no kind. 🔴 Red-proof: the Tank profile's Turret stage
        /// removed ⇒ the 216 hit leaves it alive.
        /// </summary>
        [Fact]
        public void CE3752_TheMagazineBlowsAtItsThreshold_ThoughTheHitIsNotLethal()
        {
            var tank = Armed(Tank);
            Apply(tank, VehiclePart.Turret, 650f);
            Assert.True(_world.GetComponentRO<Health>(tank).Current > 0f);
            Assert.Equal(DestructionKind.None, _world.GetComponentRO<Health>(tank).Destruction);
            Apply(tank, VehiclePart.Turret, 200f);   // 150 left: not lethal by itself
            Assert.Equal(0f, _world.GetComponentRO<Health>(tank).Current);
            Assert.Equal(DestructionKind.Catastrophic, _world.GetComponentRO<Health>(tank).Destruction);

            // ⭐ CE-13340 (R-263) — ⛔ SUPERSEDED "the same damage on the HULL ⇒ alive": the hull is the crew compartment — 650 (level 166, past its 110) destroys
            //   the tank, KNOCKED OUT (its ammunition is in the turret, so no brew-up)
            var hull = Armed(Tank);
            Apply(hull, VehiclePart.Hull, 650f);
            Assert.Equal(0f, _world.GetComponentRO<Health>(hull).Current);
            Assert.Equal(DestructionKind.KnockedOut, _world.GetComponentRO<Health>(hull).Destruction);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13340</c> (R-263, 🔒 user: <i>"it takes 3 shots to kill the T-72"</i> · <i>"after the first shock, T72 still is healthy enough to aim at the Abrams and
        /// fire back"</i> · <i>"including the damage model, which counts with compartments"</i>) — the T-72 (2500 health, its carousel in the HULL — NedTkbCatalog's stowage): ONE
        /// M1 APFSDS penetration (1200 ⇒ level 123) through the HULL destroys it, Catastrophic; through the TURRET it can no longer fire but still drives; on a track it is
        /// the mobility kill (as before). 🔴 Red-proof: the Tank profile's hull stage removed ⇒ the T-72 survives the hull hit with 1300 health.
        /// </summary>
        [Fact]
        public void CE13340_OneM1RoundThroughAT72sHull_DestroysIt_ThroughItsTurret_ItCannotFire()
        {
            const long T72Like = 61;
            var t = Type(T72Like, new DISEntityType { Kind = 1, Domain = 1, Category = 1 });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 2500f, ArmorFront = 500f, ArmorSide = 250f, ArmorRear = 150f, ArmorTop = 40f,
                                                       AmmoStowage = new() { VehiclePart.Hull, VehiclePart.Turret } });
            _db.Register(t);

            var hull = Armed(T72Like, 2500f);
            Apply(hull, VehiclePart.Hull, 1200f);
            Assert.Equal(0f, _world.GetComponentRO<Health>(hull).Current);
            Assert.Equal(DestructionKind.Catastrophic, _world.GetComponentRO<Health>(hull).Destruction);

            var turret = Armed(T72Like, 2500f);
            Apply(turret, VehiclePart.Turret, 1200f);
            Assert.True(_world.GetComponentRO<Health>(turret).Current > 0f);
            Assert.Equal(ActorCapabilities.CanMove, _world.GetComponentRO<ActorCapabilityState>(turret).Capabilities);

            var track = Armed(T72Like, 2500f);
            Apply(track, VehiclePart.RunningGearL, 1200f);
            Assert.Equal(ActorCapabilities.CanShoot, _world.GetComponentRO<ActorCapabilityState>(track).Capabilities);
        }

        /// <summary>
        /// ⭐ <c>CE-13340</c> — a type with NO ammunition in the hull (the class Tank: the M1's bustle): a T-72 round through its hull (1100 of 3000 ⇒ level 94) is a crew hit —
        /// it can no longer fight, alive; a second one knocks it out (KnockedOut, never a brew-up). 🔴 Red-proof: the hull's first stage removed ⇒ it still shoots.
        /// </summary>
        [Fact]
        public void CE13340_AHullHitOnATankWithoutHullAmmunition_IsACrewHit_ThenKnockedOut()
        {
            const long M1Like = 62;
            var t = Type(M1Like, new DISEntityType { Kind = 1, Domain = 1, Category = 1 });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 3000f, ArmorFront = 600f, ArmorSide = 300f, ArmorRear = 150f, ArmorTop = 50f });
            _db.Register(t);
            var m1 = Armed(M1Like, 3000f);
            Apply(m1, VehiclePart.Hull, 1100f);
            Assert.True(_world.GetComponentRO<Health>(m1).Current > 0f);
            Assert.Equal(ActorCapabilities.CanMove, _world.GetComponentRO<ActorCapabilityState>(m1).Capabilities);
            Apply(m1, VehiclePart.Hull, 1100f);
            Assert.Equal(0f, _world.GetComponentRO<Health>(m1).Current);
            Assert.Equal(DestructionKind.KnockedOut, _world.GetComponentRO<Health>(m1).Destruction);
        }

        /// <summary>
        /// ⭐ <c>CE-3752</c> — "for EVERY type with ammo stowage", by construction: every body profile that names ammunition stowage has a CATASTROPHIC stage (or effect) on each zone holding
        /// a stowage part. 🔴 Red-proof: a stage removed from one profile ⇒ that profile named.
        /// </summary>
        [Fact]
        public void CE3752_EveryProfileWithAmmoStowage_HasACatastrophicStageOnIt()
        {
            var path = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!, "FDP", "Toolkits", "Fdp.Toolkits", "Tkb", "Reference", "Data", "bodies.json");
            var doc = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(path))!;
            var missing = new List<string>();
            foreach (var p in doc["profiles"]!.AsArray())
            {
                if (p!["ammoStowage"] is not System.Text.Json.Nodes.JsonArray ammo || ammo.Count == 0) continue;
                foreach (var a in ammo)
                {
                    int part = a!.GetValue<int>();
                    bool ok = false;
                    foreach (var z in p["zones"]?.AsArray() ?? new System.Text.Json.Nodes.JsonArray())
                    {
                        bool holds = false;
                        foreach (var q in z!["parts"]!.AsArray()) if (q!.GetValue<int>() == part) holds = true;
                        if (!holds) continue;
                        if ((string?)z["effect"] == "Catastrophic") ok = true;
                        if (z["stages"] is System.Text.Json.Nodes.JsonArray st)
                            foreach (var x in st) if ((string?)x!["effect"] == "Catastrophic") ok = true;
                    }
                    if (!ok) missing.Add($"{p["name"]} part {part}");
                }
            }
            Assert.True(missing.Count == 0, "no Catastrophic stage on the ammunition of: " + string.Join(", ", missing));
        }

        /// <summary>⭐ <c>CE-4670</c> (VA-S1, HL-12's rule) — a TYPE overrides its class's stowage and smoulder on its platform: this tank keeps its
        /// ammunition in the HULL, so a hull kill is Catastrophic and a turret kill only knocks it out.</summary>
        [Fact]
        public void CE4670_ATypesPlatform_OverridesItsClassesStowage()
        {
            const long HullAmmo = 60;
            var t = Type(HullAmmo, new DISEntityType { Kind = 1, Domain = 1, Category = 1 });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000f, ArmorFront = 500f, ArmorSide = 80f, ArmorRear = 40f, ArmorTop = 30f,
                                                       AmmoStowage = new() { VehiclePart.Hull }, SmoulderSeconds = 60f });
            _db.Register(t);
            var body = BodyZones.Of(_db.GetByType(HullAmmo))!;
            Assert.Equal((1u << VehiclePart.Hull, 1u << VehiclePart.Engine, 60f), (body.AmmoStowageMask, body.FuelStowageMask, body.SmoulderSeconds));
            var classTank = BodyZones.Of(_db.GetByType(Tank))!;
            Assert.Equal((1u << VehiclePart.Turret, 1800f), (classTank.AmmoStowageMask, classTank.SmoulderSeconds));

            var hull = Armed(HullAmmo);
            Apply(hull, VehiclePart.Hull, 1200f);
            Assert.Equal(DestructionKind.Catastrophic, _world.GetComponentRO<Health>(hull).Destruction);
            var turret = Armed(HullAmmo);
            Apply(turret, VehiclePart.Turret, 1200f);
            Assert.Equal(DestructionKind.KnockedOut, _world.GetComponentRO<Health>(turret).Destruction);
        }

        // ── ⭐⭐ CE-3214 (§11 S2b) — a weapon system's parts ─────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ <c>CE-3214</c> (S2b-4, S2b-5) — a weapon type gets its kind's profile by DIS class (the HMG and the ATGM tripod), the
        /// weapon-system plan, its kit and its casing as the inherited armour.</summary>
        [Fact]
        public void CE3214_AWeaponType_GetsItsKindsProfile_ByDis()
        {
            var hmg = BodyZones.Of(_db.GetByType(Hmg))!;
            Assert.Equal((BodyPlan.WeaponSystem, "Hmg"), (hmg.Plan, hmg.Kit));
            Assert.Equal("Atgm", BodyZones.Of(_db.GetByType(Atgm))!.Kit);
            Assert.Equal(WoundEffect.Firepower, hmg.ZoneOf(WeaponPart.Weapon)!.Effect);
            Assert.Equal(0.5f, hmg.ZoneOf(WeaponPart.Mount)!.Multiplier);
            Assert.True(float.IsNaN(hmg.ZoneOf(WeaponPart.Weapon)!.ArmourOn(Facing.Side)));   // the casing, kept by ArmorModel
            Assert.NotNull(VehicleBody.Of(_db.GetByType(Hmg))?.Stowed);
        }

        /// <summary>
        /// ⭐ <c>CE-3214</c> (S2b-6) — a round through the WEAPON (receiver, barrel, sight) past its threshold breaks it — the fire gate
        /// (<c>CanFire</c> ⇒ <c>Destroyed</c>) reads it, though its health is far from 0; a leg of its tripod shot off does not.
        /// 🔴 Red-proof: with <c>IsBroken</c> reading health alone the weapon still fires.
        /// </summary>
        [Fact]
        public void CE3214_AWrecked_Weapon_Part_BreaksTheWeapon_ATripodLegDoesNot()
        {
            _world.RegisterComponent<WeaponSystemParams>(); _world.RegisterComponent<Mountable>();
            var w = Body(Hmg, health: 80f);
            _world.AddComponent(w, new Fdp.Toolkit.Combat.WeaponSystemParams()); _world.AddComponent(w, new Fdp.Toolkit.Combat.Mountable());
            Apply(w, WeaponPart.Mount, 30f);    // the tripod: level 96, no effect
            Assert.False(WeaponSystems.IsBroken(_world, w));
            Apply(w, WeaponPart.Weapon, 25f);   // level 80 ≥ 64 ⇒ the firepower wound
            Assert.True(_world.GetComponentRO<Health>(w).Current > 0f);
            Assert.True(WeaponSystems.IsBroken(_world, w));
            Assert.False(WeaponSystems.CanFire(_world, w, out var why));
            Assert.Equal(WeaponHold.Destroyed, why);
        }

        // ── ⭐⭐ CE-3215 (§12 S2c) — an aircraft's parts ───────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ <c>CE-3215</c> (S2c-3, S2c-7) — a helicopter gets the Rotorcraft plan and its kit by DIS, an attack jet the FixedWing
        /// plan and the AttackJet kit; their engine and tail zones are Catastrophic.</summary>
        [Fact]
        public void CE3215_AnAircraft_GetsItsFamilysProfile_ByDis()
        {
            var heli = BodyZones.Of(_db.GetByType(Heli))!;
            Assert.Equal((BodyPlan.Rotorcraft, "Helicopter"), (heli.Plan, heli.Kit));
            var jet = BodyZones.Of(_db.GetByType(AttackJet))!;
            Assert.Equal((BodyPlan.FixedWing, "AttackJet"), (jet.Plan, jet.Kit));
            Assert.Equal(WoundEffect.Catastrophic, heli.ZoneOf(AircraftPart.Tail)!.Effect);
            Assert.Equal(WoundEffect.Catastrophic, jet.ZoneOf(AircraftPart.Engine)!.Effect);
            Assert.NotNull(VehicleBody.Of(_db.GetByType(Heli)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3215</c> (S2c-5) — a helicopter's TAIL over its threshold (128) is the crash: Health to 0 (the fall, CE-2184, follows
        /// Health), though most of its health is left; a fuselage hit of the same size only takes its health. An ENGINE wrecks it at 96.
        /// 🔴 Red-proof: without the Catastrophic rule the tail-shot helicopter keeps 450 health and flies on.
        /// </summary>
        [Fact]
        public void CE3215_AShotOffTail_IsTheCrash_AFuselageHitIsNot()
        {
            var a = Body(Heli, health: 1000f);
            Apply(a, AircraftPart.Tail, 400f);   // level 102 < 128
            Assert.Equal(600f, _world.GetComponentRO<Health>(a).Current);
            Apply(a, AircraftPart.Tail, 150f);   // level 140 ⇒ the tail is gone
            Assert.Equal(0f, _world.GetComponentRO<Health>(a).Current);

            var b = Body(Heli, health: 1000f);
            Apply(b, AircraftPart.Fuselage, 550f);
            Assert.Equal(450f, _world.GetComponentRO<Health>(b).Current);

            var c = Body(Heli, health: 1000f);
            Apply(c, AircraftPart.Engine, 380f);   // level 97 ⇒ wrecked
            Assert.Equal(0f, _world.GetComponentRO<Health>(c).Current);
        }

        // ── ⭐⭐ CE-4080 — the FPS crosshair runs the part test over EVERY drawn entity, so a degenerate pose must be a miss, never a throw ──────

        private static readonly Vector3 AlongX0 = new(-60f, 0f, 0.8f), AlongX1 = new(60f, 0f, 0.8f);   // through a tank's hull, low

        /// <summary>
        /// ⭐⭐ <c>CE-13082</c> (Drone_War §14.3 DW-19; the handoff: "prove … the part met decides — measure, do not assume") — a drone's BURST lands on the part its flight line
        /// met (<see cref="Fdp.Toolkit.Motion.DroneImpactSystem.PartMet"/>, the bullet's part rule): low on a tank's SIDE ⇒ its running gear; down onto the REAR deck ⇒ its engine;
        /// down onto the FRONT deck ⇒ not the engine. 📐 Before, a burst named no part at all. 🔴 Red-proof: PartMet answering false ⇒ red.
        /// </summary>
        [Fact]
        public void CE13082_ADroneBurst_LandsOnThePartItMet_LowSideRunningGear_RearDeckEngine()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            var tank = Body(Tank, health: 1000f);
            _world.AddComponent(tank, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var size = VehicleBody.SizeOf(_world, tank, VehicleBody.Of(_world, tank)!);
            var scratch = new BodyBox[VehicleBody.MaxBoxes];

            Assert.True(Fdp.Toolkit.Motion.DroneImpactSystem.PartMet(_world, tank, new Vector3(0f, -size.Y * 0.5f, size.Z * 0.15f), new Vector3(0f, 20f, 0f), scratch, out var side));
            Assert.Contains(side.Part, new[] { VehiclePart.RunningGearL, VehiclePart.RunningGearR });

            Assert.True(Fdp.Toolkit.Motion.DroneImpactSystem.PartMet(_world, tank, new Vector3(-size.X * 0.4f, 0f, size.Z * 0.6f), new Vector3(0f, 0f, -20f), scratch, out var rear));
            Assert.Equal(VehiclePart.Engine, rear.Part);

            Assert.True(Fdp.Toolkit.Motion.DroneImpactSystem.PartMet(_world, tank, new Vector3(size.X * 0.4f, 0f, size.Z * 0.6f), new Vector3(0f, 0f, -20f), scratch, out var front));
            Assert.NotEqual(VehiclePart.Engine, front.Part);
        }

        private (BodyPartTest Test, BodyPartHitResult Hit) ShootTank(Entity tank, Quaternion rotation, Entity? turretPart = null)
        {
            var shape = VehicleBody.Of(_world, tank)!;
            var tf = new SimTransform { Position = Vector3.Zero, Rotation = rotation };
            var scratch = new BodyBox[VehicleBody.MaxBoxes];
            var test = BodyPartRay.Vehicle(_world, tank, shape, tf, turretPart ?? Entity.Null, AlongX0, AlongX1, scratch, out var hit);
            return (test, hit);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4080</c> — live: a Player node died seconds after it possessed a tank, <c>ArithmeticException</c> from <c>MathF.Sign(NaN)</c> in
        /// the slab test. The tank it aimed across was a REPLICA still holding the zero rotation <c>SpatialCoreTkbTranslator</c> stamped when the
        /// ghost was promoted (its first <c>WorldPos</c> not yet landed): <c>Quaternion.Inverse(0,0,0,0)</c> is NaN. A body with no rotation is
        /// UNTURNED, so the shot must give exactly what the same tank at identity gives.
        /// 🔴 Red-proof: <c>BodyPartHit.Usable</c> returning its argument ⇒ the zero rotation reaches <c>Inverse</c> ⇒ NaN ⇒ red.
        /// </summary>
        [Fact]
        public void CE4080_AVehicleWithAZeroRotation_IsShotAsUnturned_NeverAThrow()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            var tank = Body(Tank, health: 1000f);

            var unturned = ShootTank(tank, Quaternion.Identity);
            Assert.Equal(BodyPartTest.Hit, unturned.Test);   // the premise: this line crosses the hull

            var zero = ShootTank(tank, default);   // (0,0,0,0)
            Assert.Equal(unturned.Test, zero.Test);
            Assert.Equal(unturned.Hit.Part, zero.Hit.Part);
            Assert.Equal(unturned.Hit.T, zero.Hit.T, 4);

            var nan = ShootTank(tank, new Quaternion(float.NaN, 0f, 0f, 1f));
            Assert.Equal(unturned.Test, nan.Test);
        }

        /// <summary>
        /// ⭐ <c>CE-4080</c> — a NaN turret angle (a replicated <c>TurretPose</c> a slew divided by zero into) poses the turret and gun boxes at NaN.
        /// Those boxes are skipped; the hull, which no turret angle moves, is still hit.
        /// 🔴 Red-proof: removing the finite checks in <c>BodyPartHit.Segment</c> and <c>Slab</c> ⇒ the NaN box is entered as "starts inside" ⇒ red.
        /// </summary>
        [Fact]
        public void CE4080_ANaNTurretAngle_SkipsTheTurretBoxes_TheHullIsStillHit()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.TurretPose>()) _world.RegisterComponent<Fdp.Toolkit.Combat.Components.TurretPose>();
            var tank = Body(Tank, health: 1000f);
            var turret = _world.CreateEntity();
            _world.AddComponent(turret, new Fdp.Toolkit.Combat.Components.TurretPose { Azimuth = (Fdp.Core.Angle)(float.NaN), Elevation = (Fdp.Core.Angle)(float.NaN) });

            // the premise: a NaN azimuth really does pose boxes at NaN (else this rail proves nothing)
            var shape = VehicleBody.Of(_world, tank)!;
            var posed = new BodyBox[VehicleBody.MaxBoxes];
            int n = VehicleBody.Pose(shape, VehicleBody.SizeOf(_world, tank, shape), float.NaN, 0f, posed);
            Assert.Contains(posed.Take(n), b => !BodyPartHit.IsFinite(b.Centre));

            var reference = ShootTank(tank, Quaternion.Identity);   // no turret part: the kit's rest pose
            Assert.Equal(BodyPartTest.Hit, reference.Test);
            Assert.Contains(reference.Hit.Part, new[] { VehiclePart.Hull, VehiclePart.Engine });   // low along the hull: not the turret, not the gun

            var shot = ShootTank(tank, Quaternion.Identity, turret);
            Assert.Equal(BodyPartTest.Hit, shot.Test);
            Assert.Equal(reference.Hit.Part, shot.Hit.Part);   // the NaN turret's boxes are skipped; the hull answers as before
        }

        /// <summary>⭐ <c>CE-4080</c> — a MAN with a zero rotation (his ghost's stamp) is shot as unturned too: <c>BodyPartRay.Person</c> is the same slab test.
        /// 🔴 Red-proof: <c>Usable</c> returning its argument ⇒ red.</summary>
        [Fact]
        public void CE4080_APersonWithAZeroRotation_IsShotAsUnturned_NeverAThrow()
        {
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            var man = Body(Soldier);
            var a = new Vector3(-10f, 0f, 1.0f);
            var b = new Vector3(10f, 0f, 1.0f);
            var unturned = BodyPartRay.Person(_world, man, new SimTransform { Rotation = Quaternion.Identity }, 0f, a, b, out var expected);
            Assert.Equal(BodyPartTest.Hit, unturned);   // the premise: chest height through his middle

            var zero = BodyPartRay.Person(_world, man, new SimTransform { Rotation = default }, 0f, a, b, out var hit);
            Assert.Equal(BodyPartTest.Hit, zero);
            Assert.Equal(expected.Part, hit.Part);
        }

        /// <summary>
        /// ⭐ <c>CE-4080</c> — the slab test itself: a zero body or box rotation is identity, a non-finite endpoint or position is a miss, and a box
        /// with a NaN extent is skipped (it used to be "entered at 0" — a false hit).
        /// 🔴 Red-proof: dropping the finite checks ⇒ the NaN-extent box answers Hit; <c>Usable</c> returning its argument ⇒ the zero rotations throw.
        /// </summary>
        [Fact]
        public void CE4080_TheSlabTest_TreatsZeroRotationAsIdentity_AndNonFiniteInputAsAMiss()
        {
            var unit = new BodyBox(1, Vector3.Zero, new Vector3(1f, 1f, 1f), Quaternion.Identity);
            var a = new Vector3(-5f, 0f, 0f);
            var b = new Vector3(5f, 0f, 0f);

            Assert.True(BodyPartHit.Segment(new[] { unit }, Vector3.Zero, Quaternion.Identity, 1f, a, b, out var identity));
            Assert.Equal(0.4f, identity.T, 4);

            Assert.True(BodyPartHit.Segment(new[] { unit }, Vector3.Zero, default, 1f, a, b, out var zeroBody));
            Assert.Equal(identity.T, zeroBody.T, 4);
            Assert.True(BodyPartHit.Segment(new[] { unit with { Rotation = default } }, Vector3.Zero, Quaternion.Identity, 1f, a, b, out var zeroBox));
            Assert.Equal(identity.T, zeroBox.T, 4);

            Assert.False(BodyPartHit.Segment(new[] { unit with { Half = new Vector3(float.NaN, 1f, 1f) } }, Vector3.Zero, Quaternion.Identity, 1f, a, b, out _));
            Assert.False(BodyPartHit.Segment(new[] { unit }, Vector3.Zero, Quaternion.Identity, 1f, new Vector3(float.NaN, 0f, 0f), b, out _));
            Assert.False(BodyPartHit.Segment(new[] { unit }, new Vector3(0f, float.PositiveInfinity, 0f), Quaternion.Identity, 1f, a, b, out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4624</c> (MR-10) — the zone armour table has a fifth face, the BOTTOM: a zone with no belly figure takes its REAR (a soldier's torso 5 mm vest-back…), a platform's
        /// <c>ArmorBottom</c> is a person's torso belly, a tank's inheriting zone keeps inheriting (NaN, the platform's by <c>ArmorModel</c>); the part-hit face for a normal pointing DOWN is the Bottom
        /// (it read a side), and a part-frame round travelling UP enters the Bottom. The parameters list names <c>Armour.Bottom</c>.
        /// 🔴 Red-proof: leave <c>Armour[4]</c> unset (0) ⇒ the soldier's belly reads 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4624_TheBottomFace_OfAZone_AndOfAPartHit()
        {
            var body = BodyZones.Of(_db.GetByType(Soldier))!;
            var torso = body.ZoneOf(PersonPart.Torso)!;
            Assert.Equal(torso.ArmourOn(Facing.Rear), torso.ArmourOn(Facing.Bottom));
            Assert.Equal(5f, torso.ArmourOn(Facing.Bottom));                                 // the soldier's vest, every face but the open ones
            var tank = BodyZones.Of(_db.GetByType(Tank))!;
            Assert.True(float.IsNaN(tank.ZoneOf(VehiclePart.Turret)!.ArmourOn(Facing.Bottom)));   // inherited: ArmorModel reads ArmorBottom ⇒ the rear
            var resolved = ParameterResolver.ResolveAll(_db.GetByType(Tank));
            Assert.Contains(resolved, p => p.Name == "Body.Turret.Armour.Bottom");

            Assert.Equal(Facing.Bottom, BodyPartHit.FaceOf(new System.Numerics.Vector3(0, 0, -1)));
            Assert.Equal(Facing.Top, BodyPartHit.FaceOf(new System.Numerics.Vector3(0, 0, 1)));
            Assert.Equal(Facing.Front, BodyPartHit.FaceOf(new System.Numerics.Vector3(1, 0, 0)));
            Assert.Equal(Facing.Bottom, BodyPartHit.ArcFaceOf(new System.Numerics.Vector3(0, 0, 1)));   // travelling up
            Assert.Equal(Facing.Top, BodyPartHit.ArcFaceOf(new System.Numerics.Vector3(0, 0, -1)));
            Assert.Equal(Facing.Front, BodyPartHit.ArcFaceOf(new System.Numerics.Vector3(-1, 0, 0)));
        }

        /// <summary>
        /// ⭐ <c>CE-3765</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md C-9 — 🔒 <i>"go with stages"</i>) — ONE zone, rising STAGES: a turret with Firepower at 160
        /// and Catastrophic at 200 (the magazine in it) — at 170 a firepower kill and no brew-up; at 210 both; <c>ZoneOf</c> names the zone that passed. A zone with no
        /// stages is the one-stage shorthand, unchanged. 🔴 Red-proof: the stages not read ⇒ 210 is no brew-up.
        /// </summary>
        [Fact]
        public void CE3765_AZonesStages_AFirepowerKillThenABrewUp()
        {
            var turret = new ResolvedZone { Name = "Turret", PartMask = 1u << 1, Effect = Fdp.Toolkit.Tkb.Domain.WoundEffect.Firepower, WoundedAt = 160,
                Stages = new[] { new Fdp.Toolkit.Tkb.Domain.WoundStageDto { Effect = Fdp.Toolkit.Tkb.Domain.WoundEffect.Catastrophic, At = 200 } } };
            var engine = new ResolvedZone { Name = "Engine", PartMask = 1u << 2, Effect = Fdp.Toolkit.Tkb.Domain.WoundEffect.Mobility, WoundedAt = 96 };
            var body = new ResolvedBody { Zones = new[] { turret, engine } };
            var d = new PartDamage();
            d.Add(1, 170);
            Assert.Same(turret, Wounds.ZoneOf(body, in d, Fdp.Toolkit.Tkb.Domain.WoundEffect.Firepower));
            Assert.Null(Wounds.ZoneOf(body, in d, Fdp.Toolkit.Tkb.Domain.WoundEffect.Catastrophic));
            d.Add(1, 40);
            Assert.Same(turret, Wounds.ZoneOf(body, in d, Fdp.Toolkit.Tkb.Domain.WoundEffect.Catastrophic));
            Assert.Null(Wounds.ZoneOf(body, in d, Fdp.Toolkit.Tkb.Domain.WoundEffect.Mobility));
            d.Add(2, 100);
            Assert.Same(engine, Wounds.ZoneOf(body, in d, Fdp.Toolkit.Tkb.Domain.WoundEffect.Mobility));
        }
    }
}
