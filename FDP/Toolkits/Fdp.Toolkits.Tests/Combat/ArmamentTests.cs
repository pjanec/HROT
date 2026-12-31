using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Perception;
using Fdp.Toolkit.Tests.Utility;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>⭐ The process-wide <see cref="Armament.ConductJudgements"/> counter is read by these rails: run them alone, so no other
    /// class's civilians move it mid-test.</summary>
    [CollectionDefinition(Name, DisableParallelization = true)]
    public sealed class ArmamentCounterCollection { public const string Name = "Armament counter (CE-3229)"; }

    /// <summary>
    /// ⭐⭐ <c>CE-3229</c> (B-7; docs/DESIGN_Civilians_And_Crowd_Control.md §5h AW-15…AW-24, §7.8) — THE armed rule: a combatant on STATUS,
    /// exactly as before; a civilian by what the observer can IDENTIFY (appearance × range × light × optics). Numbers: identification =
    /// 300 m per metre of size by day (a rifle 300 m, a pistol 60 m), a tenth of that at night.
    /// </summary>
    [Collection(ArmamentCounterCollection.Name)]
    public sealed class ArmamentTests : IDisposable
    {
        private const long RiflemanType = 9201, PistolCivType = 9202, ToyGunCivType = 9203, PhoneCivType = 9204, StonesCivType = 9205,
                           KnifeCivType = 9206, BatonLauncherType = 9207, FlaresOnlyType = 9208;
        private const long BulletAmmo = 9290, BatonRoundAmmo = 9291, StoneAmmo = 9292, FlareAmmo = 9293;

        private static readonly DISEntityType CivilianDis = new() { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Civilian };

        private static readonly SeeingConditions Day = new(1f, float.PositiveInfinity, 1f);
        private static readonly SeeingConditions Night = new(0.001f, float.PositiveInfinity, 1f);
        private static readonly SeeingConditions DayBinoculars = new(1f, float.PositiveInfinity, 4f);

        private readonly UtilityTestWorld _world = new();

        public ArmamentTests()
        {
            _world.Repo.RegisterComponent<EntityInfo>();
            _world.UseTkb(
                Typed("Rifleman", RiflemanType, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo }),
                Typed("Civilian with a pistol", PistolCivType, new WeaponMountDto
                {
                    Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo, Appearance = new ItemAppearanceDto { Look = ItemLook.Pistol },
                }),
                Typed("Civilian with a toy gun", ToyGunCivType, new WeaponMountDto
                {
                    Category = WeaponCategory.SmallArms, Appearance = new ItemAppearanceDto { Look = ItemLook.Rifle, Lethal = true },
                }),
                Typed("Civilian with a phone", PhoneCivType, new WeaponMountDto
                {
                    Category = WeaponCategory.Unknown, Appearance = new ItemAppearanceDto { Look = ItemLook.SmallObject, Lethal = false },
                }),
                Typed("Civilian with stones", StonesCivType, new WeaponMountDto { Category = WeaponCategory.Grenade, AmmoGuid = (ulong)StoneAmmo }),
                Typed("Civilian with a knife", KnifeCivType, new WeaponMountDto
                {
                    Category = WeaponCategory.Unknown, Appearance = new ItemAppearanceDto { Look = ItemLook.SmallObject, SizeM = 0.3f, Lethal = true, ReachM = 2f },
                }),
                Typed("Police, baton launcher only", BatonLauncherType, new WeaponMountDto { Category = WeaponCategory.Grenade, AmmoGuid = (ulong)BatonRoundAmmo }),
                Typed("Flares only", FlaresOnlyType, new WeaponMountDto { Category = WeaponCategory.Countermeasure, AmmoGuid = (ulong)FlareAmmo }),
                Round("Bullet", BulletAmmo, null),
                Round("Baton round", BatonRoundAmmo, WarheadKind.Blunt),
                Round("Stone", StoneAmmo, WarheadKind.Blunt),
                Round("Flare", FlareAmmo, null));
        }

        public void Dispose() => _world.Dispose();

        private static Fdp.Interfaces.TkbTemplate Typed(string name, long type, WeaponMountDto mount)
        {
            var t = new Fdp.Interfaces.TkbTemplate(name, type);
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { mount } });
            return t;
        }

        private static Fdp.Interfaces.TkbTemplate Round(string name, long type, WarheadKind? kind)
        {
            var t = new Fdp.Interfaces.TkbTemplate(name, type);
            if (kind is { } k) t.AddDescriptor(new WarheadDto { Kind = k });
            return t;
        }

        private Entity Man(long type, Vector3 at, ForceId? side = null, bool civilian = false)
        {
            var e = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _world.Repo.AddComponent(e, new Health { Current = 100, Max = 100 });
            _world.Repo.AddComponent(e, new WeaponState { Ammo = 10, MaxAmmo = 10 });
            _world.SetType(e, type);
            if (side is { } s) _world.Repo.AddComponent(e, new EntityInfo { ForceId = s });
            if (civilian) _world.Repo.SetDisType(e, CivilianDis);
            return e;
        }

        private Entity Observer() => Man(RiflemanType, Vector3.Zero, ForceId.Friend);

        /// <summary>⭐⭐ AW-21 / AW-24 — <c>ua-armed-status</c>'s in-process twin: an enemy rifleman AT 300 m AT NIGHT is armed by STATUS (danger
        /// 1, exactly as before), and a whole military read — every soldier on every soldier — enters the conduct path ZERO times (the counter
        /// rail). ✅ Red-proof: <see cref="Armament.IsCombatant"/> returning false ⇒ the night rifleman reads Unidentified and the counter moves.</summary>
        [Fact]
        public void CE3229_AnEnemyRiflemanAtNight_IsArmedByStatus_AndTheConductPathIsNeverEntered()
        {
            var me = Observer();
            var enemy = Man(RiflemanType, new Vector3(300f, 0f, 0f), ForceId.Hostile);
            var unsided = Man(RiflemanType, new Vector3(0f, 300f, 0f));   // no EntityInfo — a combatant, as ThreatDanger read it before
            long before = Armament.ConductJudgements;

            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, me, enemy, Night));
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, me, unsided, Night));
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, me, enemy));
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, enemy, me));
            Assert.Equal(1f, ThreatDanger.OwnStrength(_world.Repo, me));

            Assert.Equal(before, Armament.ConductJudgements);
        }

        /// <summary>⭐⭐ AW-15 (note 1's acceptance) — a pistol is identified lethal at 20 m by day, UNIDENTIFIED at 200 m at night, and
        /// identified again at 200 m by day through binoculars (×4 ⇒ 240 m). Every one of those judgements goes through the conduct path.</summary>
        [Fact]
        public void CE3229_APistol_IsIdentifiedAt20m_UnidentifiedAt200mAtNight_AndIdentifiedThroughBinoculars()
        {
            var me = Observer();
            var near = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true);
            var far = Man(PistolCivType, new Vector3(200f, 0f, 0f), ForceId.Hostile, civilian: true);
            long before = Armament.ConductJudgements;

            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, me, near, Day));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, me, far, Night));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, me, far, Day));   // 60 m by day, unaided
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, me, far, DayBinoculars));

            Assert.Equal(before + 4, Armament.ConductJudgements);
        }

        /// <summary>⭐ AW-15 — a toy gun LOOKS like a rifle and is identified lethal at 20 m (the training outcome); a phone at 150 m is
        /// "something" (unidentified) and at 20 m nothing — never lethal at any range.</summary>
        [Fact]
        public void CE3229_AToyGunIsLethalToTheEye_APhoneIsNeverLethal()
        {
            var me = Observer();
            Assert.Equal(ArmedJudgement.IdentifiedLethal,
                Armament.Judge(_world.Repo, me, Man(ToyGunCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true), Day));
            Assert.Equal(ArmedJudgement.Unidentified,
                Armament.Judge(_world.Repo, me, Man(PhoneCivType, new Vector3(150f, 0f, 0f), ForceId.Hostile, civilian: true), Day));
            Assert.Equal(ArmedJudgement.Nothing,
                Armament.Judge(_world.Repo, me, Man(PhoneCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true), Day));
        }

        /// <summary>⭐ CE-3455 (found by ua-animal-guard-dog) — an ATTACKING animal reads full danger (1): the patrol it bites may fire (AR-6); the same
        /// animal calm reads 0, as any neutral. 🔴 Red-proof: drop the Dangerous line in <see cref="ThreatDanger.Of"/> ⇒ the attacking dog reads Unarmed (0.3).</summary>
        [Fact]
        public void CE3455_AnAttackingDog_IsAFullDanger_ACalmOneIsNone()
        {
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var me = Observer();
            var dog = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(dog, new SimTransform { Position = new Vector3(5f, 0f, 0f), Rotation = Quaternion.Identity });
            _world.Repo.AddComponent(dog, new Health { Current = 30, Max = 30 });
            _world.Repo.AddComponent(dog, new EntityInfo { ForceId = ForceId.Neutral });
            _world.Repo.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState());
            Assert.Equal(0f, ThreatDanger.Of(_world.Repo, me, dog));
            _world.Repo.GetComponentRW<Fdp.Toolkit.Animals.AnimalState>(dog).Flags = Fdp.Toolkit.Animals.AnimalFlags.Dangerous;
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, me, dog));
        }

        /// <summary>⭐ AW-2 / note 2 — a Hostile-flipped civilian holding only STONES is unarmed: nothing up close, "something" far off — and
        /// to <see cref="ThreatDanger"/> both read <see cref="ThreatDanger.Unarmed"/> (A-6). A pistol at 20 m reads 1.</summary>
        [Fact]
        public void CE3229_StonesArmNobody_AndThreatDangerReadsTheJudgement()
        {
            var me = Observer();
            var stonesNear = Man(StonesCivType, new Vector3(10f, 0f, 0f), ForceId.Hostile, civilian: true);
            var stonesFar = Man(StonesCivType, new Vector3(100f, 0f, 0f), ForceId.Hostile, civilian: true);
            Assert.Equal(ArmedJudgement.Nothing, Armament.Judge(_world.Repo, me, stonesNear, Day));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, me, stonesFar, Day));

            // no World Environment in this world ⇒ ThreatDanger judges under a clear day (A-4)
            Assert.Equal(ThreatDanger.Unarmed, ThreatDanger.Of(_world.Repo, me, stonesNear));
            Assert.Equal(ThreatDanger.Unarmed, ThreatDanger.Of(_world.Repo, me, stonesFar));
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, me, Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true)));
            Assert.Equal(ThreatDanger.Unarmed, ThreatDanger.Of(_world.Repo, me, Man(PistolCivType, new Vector3(200f, 0f, 0f), ForceId.Hostile, civilian: true)));
        }

        /// <summary>⭐ AW-19 — a knife is lethal only within its reach (2 m): at 1.5 m identified lethal, at 10 m identified but out of reach
        /// ⇒ "warn" (Unidentified).</summary>
        [Fact]
        public void CE3229_AKnifeIsLethalOnlyWithinItsReach()
        {
            var me = Observer();
            Assert.Equal(ArmedJudgement.IdentifiedLethal,
                Armament.Judge(_world.Repo, me, Man(KnifeCivType, new Vector3(1.5f, 0f, 0f), ForceId.Hostile, civilian: true), Day));
            Assert.Equal(ArmedJudgement.Unidentified,
                Armament.Judge(_world.Repo, me, Man(KnifeCivType, new Vector3(10f, 0f, 0f), ForceId.Hostile, civilian: true), Day));
        }

        /// <summary>⭐ A-2 — a NEUTRAL non-civilian is judged by conduct (an unidentified neutral soldier at night is "something"); a civilian
        /// class man of the FRIENDLY side is judged by conduct too ("the Civilian class of any side").</summary>
        [Fact]
        public void CE3229_ANeutralSoldierAndAFriendlyCivilian_AreJudgedByConduct()
        {
            var me = Observer();
            var neutralSoldier = Man(RiflemanType, new Vector3(400f, 0f, 0f), ForceId.Neutral);
            Assert.False(Armament.IsCombatant(_world.Repo, neutralSoldier));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, me, neutralSoldier, Night));
            var friendlyCivilian = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Friend, civilian: true);
            Assert.False(Armament.IsCombatant(_world.Repo, friendlyCivilian));
        }

        /// <summary>⭐ A-7 — the TRUTH form: a rifleman is armed; a police unit with ONLY a baton launcher, and a flares-only aircraft, are not
        /// (AW-2, CE-2188) — so their own strength is health × <see cref="ThreatDanger.Unarmed"/>. ✅ Red-proof: <see cref="ItemAppearances.FiresLethal"/>
        /// returning true ⇒ the baton launcher reads armed ⇒ red.</summary>
        [Fact]
        public void CE3229_LethalInHand_TheBatonLauncherAndTheFlaresArmNobody()
        {
            var rifleman = Man(RiflemanType, Vector3.Zero, ForceId.Friend);
            var police = Man(BatonLauncherType, Vector3.Zero, ForceId.Friend);
            var flares = Man(FlaresOnlyType, Vector3.Zero, ForceId.Friend);
            Assert.True(Armament.LethalInHand(_world.Repo, rifleman));
            Assert.False(Armament.LethalInHand(_world.Repo, police));
            Assert.False(Armament.LethalInHand(_world.Repo, flares));
            Assert.Equal(ThreatDanger.Unarmed, ThreatDanger.OwnStrength(_world.Repo, police), precision: 4);
            Assert.Equal(1f, ThreatDanger.OwnStrength(_world.Repo, rifleman), precision: 4);
        }

        /// <summary>⭐ A-4 — the identification range: a rifle 300 m and a pistol 60 m by day, a pistol 6 m at night, ×4 through binoculars,
        /// capped by the visibility (fog).</summary>
        [Fact]
        public void CE3229_IdentificationRange_SizeLightOpticsAndVisibility()
        {
            Assert.Equal(300f, Identification.RangeM(1.0f, Day), precision: 3);
            Assert.Equal(60f, Identification.RangeM(0.2f, Day), precision: 3);
            Assert.Equal(6f, Identification.RangeM(0.2f, new SeeingConditions(0f, float.PositiveInfinity, 1f)), precision: 3);
            Assert.Equal(240f, Identification.RangeM(0.2f, DayBinoculars), precision: 3);
            Assert.Equal(50f, Identification.RangeM(1.0f, new SeeingConditions(1f, 50f, 1f)), precision: 3);
        }

        /// <summary>⭐ AW-24 — an item's appearance DEFAULTS from its weapon category: a rifle-class weapon is a 1 m rifle, a thrown one a small
        /// object, a dispenser nothing; lethality from its rounds.</summary>
        [Fact]
        public void CE3229_AppearanceDefaultsFromTheCategory()
        {
            var rifle = ItemAppearances.Of(_world.Repo, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo });
            Assert.Equal(ItemLook.Rifle, rifle.Look); Assert.Equal(1f, rifle.SizeM); Assert.True(rifle.Lethal);
            var stone = ItemAppearances.Of(_world.Repo, new WeaponMountDto { Category = WeaponCategory.Grenade, AmmoGuid = (ulong)StoneAmmo });
            Assert.Equal(ItemLook.SmallObject, stone.Look); Assert.False(stone.Lethal);
            Assert.Equal(ItemLook.None, ItemAppearances.Of(_world.Repo, new WeaponMountDto { Category = WeaponCategory.Countermeasure }).Look);
        }

        // ── ⭐ CE-2238 part 3 (AW-22, R-2028; §5h.6) — the KNOWN combatant, per unit ──────────────────────────────────────────────────

        /// <summary>A unit with a memory that perceived <paramref name="contact"/> <paramref name="ticksAgo"/> ticks ago.</summary>
        private unsafe Entity Watcher(Vector3 at, Entity contact, uint ticksAgo)
        {
            var e = Observer();
            _world.Repo.GetComponentRW<SimTransform>(e).Position = at;
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            if (!contact.IsNull)
                Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)contact.PackedValue, 150f, 0f, 1f,
                    _world.Repo.SimulationTick - ticksAgo, Fdp.Toolkit.Perception.Components.SensorModality.Visual);
            _world.Repo.AddComponent(e, mem);
            return e;
        }

        private void Squad(Entity commander, params Entity[] members)
        {
            var roster = new Fdp.Core.CommandHierarchy.UnitRoster();
            foreach (var m in members)
            {
                roster.SubordinateEntities[roster.Count++] = m;
                _world.Repo.AddComponent(m, new Fdp.Core.CommandHierarchy.UnitSubordinate { Commander = commander });
            }
            _world.Repo.AddComponent(commander, roster);
        }

        /// <summary>⭐ KC-2/KC-3/KC-4 — a civilian 150 m off with a pistol (by day it identifies at 60 m ⇒ Unidentified to everyone) commits a
        /// LETHAL act: the rifleman who SAW it (perceived 10 ticks ago) and his squad-mate (who never saw the man) now read him
        /// IdentifiedLethal; a patrol that last saw him 10 s ago, and a stranger, still see a civilian. ✅ Red-proof: the Knows line dropped
        /// from Judge ⇒ the witness reads Unidentified ⇒ red; the squad read dropped from Knows ⇒ the mate reads Unidentified ⇒ red.</summary>
        [Fact]
        public void CE2238_ALethalAct_MakesHimKnown_ToItsWitnessAndHisSquad_NotToAStalePatrolOrAStranger()
        {
            for (int i = 0; i < 1000; i++) _world.Repo.Tick();
            // Hostile, as his act leaves him (CV-4) — a Neutral is no danger before Judge is asked (CE-2233)
            var civ = Man(PistolCivType, new Vector3(150f, 0f, 0f), ForceId.Hostile, civilian: true);
            var witness = Watcher(Vector3.Zero, civ, ticksAgo: 10);
            var mate = Watcher(new Vector3(0f, 5f, 0f), Entity.Null, 0);
            var leader = Watcher(new Vector3(0f, -5f, 0f), Entity.Null, 0);
            Squad(leader, witness, mate);
            var stale = Watcher(new Vector3(0f, 10f, 0f), civ, ticksAgo: 600);
            var stranger = Watcher(new Vector3(0f, 15f, 0f), Entity.Null, 0);
            foreach (var o in new[] { witness, mate, stale, stranger })
                Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, o, civ, Day));

            Assert.Equal(1, KnownCombatants.MarkWitnesses(_world.Repo, civ));
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, witness, civ, Day));
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, mate, civ, Day));    // his squad, through the mate's list
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, leader, civ, Day));
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, stale, civ, Day));       // saw him 10 s ago, not the act
            Assert.Equal(ArmedJudgement.Unidentified, Armament.Judge(_world.Repo, stranger, civ, Day));
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, witness, civ));                                   // the one production reader
        }

        /// <summary>⭐ KC-1 — the knowledge is STICKY: the witness forgets the contact (out of sight long enough) and still knows him; a
        /// known combatant with nothing lethal on him (stones) reads Nothing, and the list keeps the newest
        /// <see cref="KnownCombatants.Max"/>. ✅ Red-proof: the knowledge kept in the slot (cleared by Forget) ⇒ red.</summary>
        [Fact]
        public unsafe void CE2238_AKnownCombatant_StaysKnownAfterHisContactIsForgotten_AndReadsOnWhatHeCarries()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            var civ = Man(PistolCivType, new Vector3(150f, 0f, 0f), ForceId.Neutral, civilian: true);
            var stones = Man(StonesCivType, new Vector3(20f, 0f, 0f), ForceId.Neutral, civilian: true);
            var witness = Watcher(Vector3.Zero, civ, ticksAgo: 0);
            Assert.True(KnownCombatants.Mark(_world.Repo, witness, civ));
            Assert.True(KnownCombatants.Mark(_world.Repo, witness, stones));
            ref var mem = ref _world.Repo.GetComponentRW<Fdp.Toolkit.Perception.Components.TargetMemory>(witness);
            Fdp.Toolkit.Perception.Components.TargetMemory.Forget(ref mem, 0);
            Assert.Equal(0, mem.Count);
            Assert.Equal(ArmedJudgement.IdentifiedLethal, Armament.Judge(_world.Repo, witness, civ, Day));
            Assert.Equal(ArmedJudgement.Nothing, Armament.Judge(_world.Repo, witness, stones, Day));      // stones are nothing lethal

            for (int i = 0; i < KnownCombatants.Max; i++)
                KnownCombatants.Mark(_world.Repo, witness, Man(PhoneCivType, new Vector3(30f + i, 0f, 0f), ForceId.Neutral, civilian: true));
            Assert.False(KnownCombatants.Knows(_world.Repo, witness, civ));                                // the oldest went
            Assert.Equal(KnownCombatants.Max, (int)_world.Repo.GetComponentRO<KnownCombatantList>(witness).Count);
        }

        /// <summary>⭐ KC-5 — the act's KIND decides: a NON-lethal act (a stone) marks nobody; a LETHAL one by the same man marks his witness
        /// even though he already committed an act (HA-2's upgrade). ✅ Red-proof: MarkWitnesses moved inside Commit's first-time guard ⇒ red.</summary>
        [Fact]
        public void CE2238_OnlyALethalAct_MarksTheWitnesses_EvenAfterANonLethalOne()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            var civ = Man(StonesCivType, new Vector3(150f, 0f, 0f), ForceId.Neutral, civilian: true);
            _world.Repo.AddComponent(civ, new Fdp.Toolkit.Civilians.CivilianState());
            var witness = Watcher(Vector3.Zero, civ, ticksAgo: 0);
            Fdp.Toolkit.Civilians.HostileActs.Commit(_world.Repo, civ, Fdp.Toolkit.Civilians.HostileActKind.NonLethal);
            Assert.False(KnownCombatants.Knows(_world.Repo, witness, civ));
            Fdp.Toolkit.Civilians.HostileActs.Commit(_world.Repo, civ, Fdp.Toolkit.Civilians.HostileActKind.Lethal);
            Assert.True(KnownCombatants.Knows(_world.Repo, witness, civ));
        }

        /// <summary>
        /// ⭐ <c>CE-13378</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13.3) — a civilian's BLOW is a hostile act only when he hit a soldier or a policeman; hitting another
        /// civilian leaves both on their side. 🔴 Red-proof: the victim not asked ⇒ the brawler turns Hostile.
        /// </summary>
        [Fact]
        public void CE13378_ABlow_IsAHostileAct_OnlyAgainstTheForces()
        {
            var civ = Man(StonesCivType, new Vector3(1f, 0f, 0f), ForceId.Neutral, civilian: true);
            var other = Man(PhoneCivType, new Vector3(2f, 0f, 0f), ForceId.Neutral, civilian: true);
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            _world.Repo.AddComponent(civ, new Fdp.Toolkit.Civilians.CivilianState());
            Assert.False(Fdp.Toolkit.Civilians.HostileActs.ByBlow(_world.Repo, civ, other));
            Assert.False(Fdp.Toolkit.Civilians.HostileActs.Committed(_world.Repo, civ));
            Assert.True(Fdp.Toolkit.Civilians.HostileActs.ByBlow(_world.Repo, civ, Police(Vector3.Zero)));
            Assert.True(Fdp.Toolkit.Civilians.HostileActs.Committed(_world.Repo, civ));
            Assert.True(Fdp.Toolkit.Civilians.HostileActs.ByBlow(_world.Repo, other, Observer()));
        }

        /// <summary>⭐ <c>CE-2238</c> part 4 (KC-1 revised; measured on <c>ua-armed-blend-back</c>) — a mark survives the memory's own
        /// write-back in the SAME frame: <c>ThreatEvaluationSystem</c> copies the witness's memory and queues the copy, the act marks him,
        /// then the queue plays back. ✅ Red-proof: the list kept inside <c>TargetMemory</c> (the copy is from before the mark) ⇒ red.</summary>
        [Fact]
        public void CE2238_AMark_SurvivesTheMemorysWriteBack_InTheSameFrame()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            var civ = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Neutral, civilian: true);
            var witness = Watcher(Vector3.Zero, civ, ticksAgo: 0);
            ISimulationView view = _world.Repo;
            new Fdp.Toolkit.Perception.Systems.ThreatEvaluationSystem().Execute(view, 0.1f);   // copies the memory, queues the decayed copy
            Assert.Equal(1, KnownCombatants.MarkWitnesses(_world.Repo, civ));
            ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(_world.Repo);
            Assert.True(KnownCombatants.Knows(_world.Repo, witness, civ));
        }

        /// <summary>⭐ <c>CE-2238</c> part 4 (AW-21/AW-22, R-2027/R-2028; §5h.7b CH-1) — the CONDUCT hold: a LETHAL round at a Hostile civilian
        /// who shows nothing lethal is held for a unit that does not know him, and fired by one that does (it saw his act); a non-lethal round
        /// is never held; a soldier target is never held (status); a civilian aiming a pistol at the unit lifts it. ✅ Red-proofs: the
        /// combatant shortcut removed ⇒ an unarmed soldier target is held ⇒ red; the Judge line removed ⇒ the witness is held ⇒ red; the
        /// aim line removed ⇒ the aiming civilian is held ⇒ red.</summary>
        [Fact]
        public void CE2238_TheConductHold_NoLethalRoundAtAnUnarmedCivilian_UnlessKnownOrAimingAtMe()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            if (!_world.Repo.IsComponentTypeRegistered<WeaponPosture>()) _world.Repo.RegisterComponent<WeaponPosture>();
            var civ = Man(StonesCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true);   // Hostile, nothing lethal on him
            var stranger = Observer();
            var witness = Watcher(new Vector3(0f, 5f, 0f), civ, ticksAgo: 0);
            Assert.False(ForceLevels.ConductPermits(_world.Repo, stranger, civ, lethal: true));
            Assert.True(ForceLevels.ConductPermits(_world.Repo, stranger, civ, lethal: false));            // non-lethal force only
            Assert.True(KnownCombatants.Mark(_world.Repo, witness, civ));
            Assert.False(ForceLevels.ConductPermits(_world.Repo, witness, civ, lethal: true));             // he knows him — but stones are nothing lethal

            var hid = Man(PistolCivType, new Vector3(150f, 5f, 0f), ForceId.Hostile, civilian: true);   // 150 m by day: his pistol unidentified
            Assert.False(ForceLevels.ConductPermits(_world.Repo, stranger, hid, lethal: true));
            Assert.True(KnownCombatants.Mark(_world.Repo, witness, hid));
            Assert.True(ForceLevels.ConductPermits(_world.Repo, witness, hid, lethal: true));              // known: read on what he carries

            var soldier = Man(RiflemanType, new Vector3(30f, 0f, 0f), ForceId.Hostile);
            Assert.True(ForceLevels.ConductPermits(_world.Repo, stranger, soldier, lethal: true));         // status
            var unarmedEnemy = _world.Repo.CreateEntity();                                                // a Hostile of no Civilian class, nothing in hand
            _world.Repo.AddComponent(unarmedEnemy, new SimTransform { Position = new Vector3(35f, 0f, 0f), Rotation = Quaternion.Identity });
            _world.Repo.AddComponent(unarmedEnemy, new EntityInfo { ForceId = ForceId.Hostile });
            Assert.Equal(ArmedJudgement.Nothing, Armament.Judge(_world.Repo, stranger, unarmedEnemy, Day));
            Assert.True(ForceLevels.ConductPermits(_world.Repo, stranger, unarmedEnemy, lethal: true));    // a combatant: status, never the conduct hold (AW-24)

            var aiming = Man(PistolCivType, new Vector3(150f, 0f, 0f), ForceId.Hostile, civilian: true);  // 150 m: his pistol unidentified
            Assert.False(ForceLevels.ConductPermits(_world.Repo, stranger, aiming, lethal: true));
            _world.Repo.AddComponent(aiming, new WeaponPosture { Kind = WeaponPostureKind.Aimed, Target = stranger });
            Assert.True(ForceLevels.ConductPermits(_world.Repo, stranger, aiming, lethal: true));           // he aims at me
        }
        /// <summary>⭐⭐ <c>CE-4649</c> PART C ① (R-3101) — an EXPLICIT ORDER lifts the conduct hold for THAT target: a man whose running behaviour was given by a Superior / Operator and
        /// designated the civilian (or a bird) may fire a lethal round at him; the same man on his OWN (SOP origin), or ordered at a DIFFERENT entity, is still held; the unit's force cap still
        /// applies (a NonLethal unit ordered to attack fires nothing lethal). ✅ Red-proof: <c>IsOrdered</c> returning false ⇒ the ordered rows are held ⇒ red.</summary>
        [Fact]
        public void CE4649_AnExplicitOrder_LiftsTheConductHold_ForThatTargetOnly_AndTheForceCapStays()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            if (!_world.Repo.IsComponentTypeRegistered<WeaponPosture>()) _world.Repo.RegisterComponent<WeaponPosture>();
            if (!_world.Repo.IsComponentTypeRegistered<BehaviorState>()) _world.Repo.RegisterComponent<BehaviorState>();
            if (!_world.Repo.IsComponentTypeRegistered<Roe>()) _world.Repo.RegisterComponent<Roe>();
            var civ = Man(PistolCivType, new Vector3(150f, 0f, 0f), ForceId.Hostile, civilian: true);   // 150 m: his pistol unidentified ⇒ held on the unit's own
            var other = Man(PistolCivType, new Vector3(150f, 20f, 0f), ForceId.Hostile, civilian: true);
            var bird = _world.Repo.CreateEntity();
            _world.Repo.AddComponent(bird, new SimTransform { Position = new Vector3(40f, 0f, 20f), Rotation = Quaternion.Identity });
            _world.Repo.AddComponent(bird, new EntityInfo { ForceId = ForceId.Neutral });
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            _world.Repo.AddComponent(bird, new Fdp.Toolkit.Animals.AnimalState());
            var own = Observer(); var ordered = Observer(); var cop = Observer();
            foreach (var u in new[] { own, ordered, cop }) _world.Repo.AddComponent(u, new BehaviorState { InstanceId = 7, Origin = BehaviorOrigin.Superior });
            _world.Repo.GetComponentRW<BehaviorState>(own).Origin = BehaviorOrigin.Sop;
            _world.Repo.AddComponent(cop, new Roe { ForceLevel = RoeForceLevel.NonLethal });
            foreach (var u in new[] { own, ordered, cop }) DesignatedTarget.Set(_world.Repo, u, civ);

            Assert.True(ForceLevels.ConductPermits(_world.Repo, ordered, civ, lethal: true));    // told to attack him
            Assert.False(ForceLevels.ConductPermits(_world.Repo, own, civ, lethal: true));       // the same civilian on his own initiative
            Assert.False(ForceLevels.ConductPermits(_world.Repo, ordered, other, lethal: true)); // ordered at someone else
            Assert.True(ForceLevels.IsOrdered(_world.Repo, ordered, civ));
            Assert.True(ForceLevels.Permits(_world.Repo, ordered, civ, BulletAmmo));
            Assert.False(ForceLevels.Permits(_world.Repo, cop, civ, BulletAmmo));               // ordered, but a NonLethal unit stays non-lethal
            Assert.True(ForceLevels.Permits(_world.Repo, cop, civ, StoneAmmo));                  // …and its non-lethal round is fine

            DesignatedTarget.Set(_world.Repo, ordered, bird);
            Assert.True(ForceLevels.IsOrdered(_world.Repo, ordered, bird));                      // ordered at a bird
            Assert.False(ForceLevels.IsOrdered(_world.Repo, own, bird));                         // on his own: no
        }

        /// <summary>⭐⭐ <c>CE-4649</c> PART D (AN-21g) — the HUNTER's STANDING rule (<c>HuntingRulesDto</c>): a unit whose TYPE lists a species may engage animals of exactly those species on its own — it reads them as a CONTACT, as danger 1, not a
        /// neutral, conduct and neutral holds lifted — while an animal of another species, a DOG, and every PERSON stay held; a unit with no rule engages none. ✅ Red-proof: <c>MayEngage</c> returning true for any animal ⇒ the dog / duck rows go red.</summary>
        [Fact]
        public void CE4649_TheHuntersStandingRule_NamesSpecies_NeverADogNeverAPerson()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            if (!_world.Repo.IsComponentTypeRegistered<BehaviorState>()) _world.Repo.RegisterComponent<BehaviorState>();
            var hunterT = Typed("Hunter", 9301, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo });
            hunterT.AddDescriptor(new HuntingRulesDto { Species = new System.Collections.Generic.List<byte> { (byte)Fdp.Toolkit.Animals.AnimalSpecies.Rabbit } });
            // ⭐ CE-4628 — an animal's species is its TKB type's: one type per species (9310 + species) carrying the temperament descriptor
            var speciesTypes = new System.Collections.Generic.List<Fdp.Interfaces.TkbTemplate> { hunterT, Typed("Soldier", RiflemanType, new WeaponMountDto { Category = WeaponCategory.SmallArms, AmmoGuid = (ulong)BulletAmmo }) };
            foreach (var species in new[] { Fdp.Toolkit.Animals.AnimalSpecies.Rabbit, Fdp.Toolkit.Animals.AnimalSpecies.HuntingDog, Fdp.Toolkit.Animals.AnimalSpecies.Duck })
            {
                var st = new Fdp.Interfaces.TkbTemplate(species.ToString(), 9310 + (long)species);
                st.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = (byte)species });
                speciesTypes.Add(st);
            }
            _world.UseTkb(speciesTypes.ToArray());
            var hunter = Man(9301, Vector3.Zero, ForceId.Friend);
            var soldier = Observer();
            Entity Animal(Fdp.Toolkit.Animals.AnimalSpecies sp)
            {
                var a = _world.Repo.CreateEntity();
                _world.Repo.AddComponent(a, new SimTransform { Position = new Vector3(30f, 0f, 0f), Rotation = Quaternion.Identity });
                _world.Repo.AddComponent(a, new EntityInfo { ForceId = ForceId.Neutral });
                _world.Repo.AddComponent(a, new Health { Current = 3, Max = 3 });
                _world.Repo.AddComponent(a, new Fdp.Toolkit.Animals.AnimalState());
                _world.Repo.AddComponent(a, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)(9310 + (long)sp) });
                return a;
            }
            var rabbit = Animal(Fdp.Toolkit.Animals.AnimalSpecies.Rabbit); var dog = Animal(Fdp.Toolkit.Animals.AnimalSpecies.HuntingDog); var duck = Animal(Fdp.Toolkit.Animals.AnimalSpecies.Duck);
            var civ = Man(PistolCivType, new Vector3(30f, 5f, 0f), ForceId.Hostile, civilian: true);
            Assert.True(Fdp.Toolkit.Animals.Animals.MayEngage(_world.Repo, hunter, rabbit));
            Assert.False(Fdp.Toolkit.Animals.Animals.MayEngage(_world.Repo, hunter, dog));    // a dog: never
            Assert.False(Fdp.Toolkit.Animals.Animals.MayEngage(_world.Repo, hunter, duck));   // not listed
            Assert.False(Fdp.Toolkit.Animals.Animals.MayEngage(_world.Repo, hunter, civ));    // a person: never
            Assert.False(Fdp.Toolkit.Animals.Animals.MayEngage(_world.Repo, soldier, rabbit)); // no rule
            Assert.False(ThreatDanger.IsNeutralFor(_world.Repo, hunter, rabbit));
            Assert.True(ThreatDanger.IsNeutralFor(_world.Repo, hunter, dog));
            Assert.True(ThreatDanger.IsNeutralFor(_world.Repo, soldier, rabbit));
            Assert.Equal(1f, ThreatDanger.Of(_world.Repo, hunter, rabbit));
            Assert.Equal(0f, ThreatDanger.Of(_world.Repo, hunter, dog));
            Assert.True(ForceLevels.ConductPermits(_world.Repo, hunter, rabbit, lethal: true));
            Assert.True(ForceLevels.ConductPermits(_world.Repo, hunter, civ, lethal: true) == false);
            Assert.False(Fdp.Toolkit.Animals.Animals.NotAContact(_world.Repo, rabbit, hunter));   // game enters the hunter's memory
            Assert.True(Fdp.Toolkit.Animals.Animals.NotAContact(_world.Repo, rabbit, soldier));   // …and nobody else's
        }

        private static readonly DISEntityType PoliceDis = new() { Kind = 3, Domain = 1, Category = Armament.SecurityForceCategory };

        private Entity Police(Vector3 at)
        {
            var e = Man(RiflemanType, at, ForceId.Friend);
            _world.Repo.SetDisType(e, PoliceDis);
            return e;
        }

        private void Pose(Entity man, WeaponPostureKind kind, Entity target = default)
        {
            if (!_world.Repo.IsComponentTypeRegistered<WeaponPosture>()) _world.Repo.RegisterComponent<WeaponPosture>();
            if (!_world.Repo.HasComponent<WeaponPosture>(man)) _world.Repo.AddComponent(man, new WeaponPosture());
            ref var p = ref _world.Repo.GetComponentRW<WeaponPosture>(man);
            p.Kind = kind;
            p.Target = target;
        }

        /// <summary>⭐ <c>CE-2239</c> part 3 (AW-10, AW-18, §5k EL-1/EL-2) — the LADDER, rung by rung, for a police unit at a Hostile civilian
        /// with a pistol 20 m off (identified by day): AT EASE ⇒ Warn (no round, not even a baton round); READY ⇒ NonLethal; still ready
        /// 5 s after the warning ⇒ Lethal; at ease again ⇒ Warn; AIMED at the policeman ⇒ Lethal at once (self-defence). An UNARMED one ⇒
        /// NonLethal; a SOLDIER never runs it (his cap); a NonLethal cap stays the ceiling. ✅ Red-proofs: the at-ease rung removed ⇒ red; the
        /// ignored-warning clock removed (Lethal from ready) ⇒ red; Applies without the SecurityForce test ⇒ the soldier is laddered ⇒ red;
        /// the cap not applied to the rung ⇒ red.</summary>
        [Fact]
        public void CE2239_TheLadder_WarnAtEase_NonLethalWhenReady_LethalAfterAnIgnoredWarning_SelfDefenceAtOnce()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            _world.Repo.SetSimulationTime(10f);
            var cop = Police(Vector3.Zero);
            var soldier = Observer();
            var armed = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true);
            var unarmed = Man(StonesCivType, new Vector3(15f, 0f, 0f), ForceId.Hostile, civilian: true);
            RoeForceLevel Level(Entity unit, Entity man) => ForceLevels.LevelFor(_world.Repo, unit, man);

            Assert.Equal(RoeForceLevel.Warn, Level(cop, armed));                                           // armed at ease
            Assert.False(ForceLevels.Permits(_world.Repo, cop, armed, BatonRoundAmmo));
            Assert.Equal(RoeForceLevel.NonLethal, Level(cop, unarmed));
            Assert.Equal(RoeForceLevel.Lethal, Level(soldier, armed));                                     // AW-24: no ladder for a soldier

            Pose(armed, WeaponPostureKind.Ready);
            Assert.Equal(RoeForceLevel.NonLethal, Level(cop, armed));                                      // ready, not yet warned
            Assert.True(EscalationLadder.WarnIfDue(_world.Repo, cop, armed));
            Assert.Equal(10.0, EscalationLadder.WarnedAt(_world.Repo, cop, armed), 3);
            _world.Repo.SetSimulationTime(13f);
            Assert.Equal(RoeForceLevel.NonLethal, Level(cop, armed));                                      // 3 s — not yet ignored
            Assert.True(EscalationLadder.WarnIfDue(_world.Repo, cop, armed));
            Assert.Equal(10.0, EscalationLadder.WarnedAt(_world.Repo, cop, armed), 3);                     // a repeated shout keeps the clock
            Assert.Equal(12.0, _world.Repo.GetComponentRO<WarningLog>(cop).ShowUntil, 3);                  // …and does not raise the cue again
            _world.Repo.SetSimulationTime(15.5f);
            Assert.Equal(RoeForceLevel.Lethal, Level(cop, armed));                                         // ignored ⇒ lethal
            Assert.True(ForceLevels.Permits(_world.Repo, cop, armed, BulletAmmo));

            Pose(armed, WeaponPostureKind.AtEase);
            Assert.Equal(RoeForceLevel.Warn, Level(cop, armed));                                           // lowered: back down by posture alone
            Pose(armed, WeaponPostureKind.Aimed, cop);
            Assert.Equal(RoeForceLevel.Lethal, Level(cop, armed));                                         // aimed at me: self-defence

            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.Roe>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.Roe>();
            _world.Repo.AddComponent(cop, new Fdp.Toolkit.Behavior.Components.Roe { ForceLevel = RoeForceLevel.NonLethal });
            Pose(armed, WeaponPostureKind.Ready);
            Assert.Equal(RoeForceLevel.NonLethal, Level(cop, armed));                                      // the cap is the ceiling
        }

        /// <summary>⭐ <c>CE-2239</c> part 3 (AW-16, §5k EL-3/EL-5) — the WARNING: the police watch warns an identified-armed man it remembers
        /// — a NEUTRAL too (drawn ⇒ warn) — and shows the cue for 2 s; not one too far to IDENTIFY, not an unarmed one; firing into the air
        /// (aimed at a point) is the ready rung, never self-defence. ⭐ R-4179 (CE-4124, `2026-11-09`) — SUPERSEDES the 40 m reach cut: the
        /// ladder warns an armed man it SEES, so whether the 55 m man is warned is exactly whether he is identified armed (<c>Armament.Judge</c>);
        /// a man at 400 m is not. ✅ Red-proofs: a reach cut put back ⇒ the 55 m (identified) man is not warned ⇒ red;
        /// the cue never lowered ⇒ red; <c>ForceLevels.AimsAt</c> without its <c>Target == unit</c> test ⇒ the volley reads self-defence ⇒ red.</summary>
        [Fact]
        public unsafe void CE2239_TheWarning_ArmedInReach_ANeutralToo_CueShowsTwoSeconds_AndFireIntoTheAirReadsReady()
        {
            for (int i = 0; i < 100; i++) _world.Repo.Tick();
            _world.Repo.SetSimulationTime(20f);
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Demeanour>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            var cop = Police(Vector3.Zero);
            var near = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Neutral, civilian: true);
            var far = Man(PistolCivType, new Vector3(55f, 0f, 0f), ForceId.Neutral, civilian: true);
            var beyond = Man(PistolCivType, new Vector3(400f, 0f, 0f), ForceId.Neutral, civilian: true);
            var stones = Man(StonesCivType, new Vector3(10f, 0f, 0f), ForceId.Hostile, civilian: true);
            var mem = new Fdp.Toolkit.Perception.Components.TargetMemory();
            foreach (var (e, x) in new[] { (near, 20f), (far, 55f), (beyond, 400f), (stones, 10f) })
                Fdp.Toolkit.Perception.Components.TargetMemory.AddOrUpdateTarget(ref mem, (long)e.PackedValue, x, 0f, 1f, _world.Repo.SimulationTick,
                    Fdp.Toolkit.Perception.Components.SensorModality.Visual);
            _world.Repo.AddComponent(cop, mem);

            EscalationLadder.Watch(_world.Repo, cop);
            Assert.True(EscalationLadder.WarnedAt(_world.Repo, cop, near) > 0);
            Assert.Equal(Armament.Judge(_world.Repo, cop, far) == ArmedJudgement.IdentifiedLethal,
                         EscalationLadder.WarnedAt(_world.Repo, cop, far) > 0);                           // R-4179: warned iff SEEN armed
            Assert.Equal(0.0, EscalationLadder.WarnedAt(_world.Repo, cop, beyond));                        // too far to identify
            Assert.Equal(0.0, EscalationLadder.WarnedAt(_world.Repo, cop, stones));                        // nothing lethal on him
            Assert.Equal(GestureKind.Warning, Gestures.Of(_world.Repo, cop));
            _world.Repo.SetSimulationTime(21f);
            EscalationLadder.Watch(_world.Repo, cop);
            Assert.Equal(GestureKind.Warning, Gestures.Of(_world.Repo, cop));
            _world.Repo.SetSimulationTime(22.5f);
            EscalationLadder.Watch(_world.Repo, cop);
            Assert.Equal(GestureKind.None, Gestures.Of(_world.Repo, cop));                                 // the cue shown, lowered

            var volley = Man(PistolCivType, new Vector3(25f, 5f, 0f), ForceId.Hostile, civilian: true);
            Pose(volley, WeaponPostureKind.Aimed);                                                          // aimed at a POINT — into the air
            Assert.Equal(RoeForceLevel.NonLethal, ForceLevels.LevelFor(_world.Repo, cop, volley));          // ready, not yet warned: never lethal
        }

        /// <summary>⭐ <c>CE-2238</c> part 4 (AW-16, §5h.7 CO-1) — AIMING at the forces is the hostile act, drawing is not: a civilian whose
        /// weapon is READY at a soldier commits nothing; aimed at another civilian, nothing; aimed at the SOLDIER — a LETHAL act; an enemy
        /// soldier aiming at him (a combatant: his status already says it) commits none. ✅ Red-proof: the <c>AimedAtTheForces</c> call removed
        /// from <c>WeaponPostureOf.Report</c> ⇒ red; its combatant guard removed ⇒ red (the enemy soldier "acts"); the target's combatant test
        /// removed ⇒ red (a Friend-side CIVILIAN is not the forces).</summary>
        [Fact]
        public void CE2238_AimingAtTheForces_IsALethalAct_ForACivilian_NotForASoldier_NorAimedAtACivilian()
        {
            if (!_world.Repo.IsComponentTypeRegistered<WeaponPosture>()) _world.Repo.RegisterComponent<WeaponPosture>();
            if (!_world.Repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.HostileAct>()) _world.Repo.RegisterComponent<Fdp.Toolkit.Civilians.HostileAct>();
            var soldier = Observer();
            var civ = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Neutral, civilian: true);
            var bystander = Man(PhoneCivType, new Vector3(25f, 0f, 0f), ForceId.Neutral, civilian: true);
            var enemy = Man(RiflemanType, new Vector3(30f, 0f, 0f), ForceId.Hostile);
            foreach (var e in new[] { civ, enemy }) _world.Repo.AddComponent(e, new WeaponPosture());
            Fdp.Toolkit.Civilians.HostileActKind Act(Entity e) => Fdp.Toolkit.Civilians.HostileActs.Of(_world.Repo, e);

            WeaponPostureOf.Report(_world.Repo, civ, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.HoldNeutral, soldier);   // drawn, ready
            Assert.Equal(Fdp.Toolkit.Civilians.HostileActKind.None, Act(civ));
            WeaponPostureOf.Report(_world.Repo, civ, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, bystander);      // at a civilian
            Assert.Equal(Fdp.Toolkit.Civilians.HostileActKind.None, Act(civ));
            var friendlyCiv = Man(PhoneCivType, new Vector3(26f, 0f, 0f), ForceId.Friend, civilian: true);                  // the forces' side, not the forces
            WeaponPostureOf.Report(_world.Repo, civ, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, friendlyCiv);
            Assert.Equal(Fdp.Toolkit.Civilians.HostileActKind.None, Act(civ));
            WeaponPostureOf.Report(_world.Repo, civ, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, soldier);        // at the forces
            Assert.Equal(Fdp.Toolkit.Civilians.HostileActKind.Lethal, Act(civ));
            WeaponPostureOf.Report(_world.Repo, enemy, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, soldier);      // a combatant
            Assert.Equal(Fdp.Toolkit.Civilians.HostileActKind.None, Act(enemy));
        }

        /// <summary>⭐⭐ <c>CE-13391</c> — a gangster (a fighter by class) who AIMS at a policeman does a lethal act, so the police may fire on him after he looks away; at a soldier he does none (his status is enough).
        /// 🔴 Red-proof (compiles): the police not excepted ⇒ no act, and they wait until he aims again.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13391_AGangsterWhoAimsAtThePolice_DoesALethalAct(bool police)
        {
            var w = _world.Repo;
            if (!w.IsComponentTypeRegistered<Roe>()) w.RegisterComponent<Roe>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.HostileAct>()) w.RegisterComponent<Fdp.Toolkit.Civilians.HostileAct>();
            var officer = Man(RiflemanType, Vector3.Zero, ForceId.Friend);
            if (police) w.SetDisType(officer, new DISEntityType { Kind = 3, Domain = 1, Category = Armament.SecurityForceCategory });
            w.AddComponent(officer, new Roe { ForceLevel = RoeForceLevel.NonLethal });
            var gangster = Man(RiflemanType, new Vector3(20f, 0f, 0f), ForceId.Hostile);
            Pose(gangster, WeaponPostureKind.AtEase);
            WeaponPostureOf.Report(w, gangster, Fdp.Toolkit.Behavior.Diagnostics.ActionReason.Aiming, officer);
            Assert.Equal(WeaponPostureKind.Aimed, w.GetComponentRO<WeaponPosture>(gangster).Kind);
            Pose(gangster, WeaponPostureKind.Ready);
            Assert.Equal(police, Fdp.Toolkit.Civilians.HostileActs.Of(w, gangster) == Fdp.Toolkit.Civilians.HostileActKind.Lethal);
            Assert.Equal(police, ForceLevels.LevelFor(w, officer, gangster) == RoeForceLevel.Lethal);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13391</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — DEFENCE OF OTHERS: a policeman under a NonLethal ROE may use lethal force on a man who aims at a colleague, or holds his weapon raised on a
        /// civilian; only on THAT man, and only while he does it. ⛔ Not when he aims at another gangster (hostile, in civilian clothes), not when he only carries it, and never on a colleague who covers somebody.
        /// 🔴 Red-proofs (compiling): the victim's side not asked ⇒ two gangs shooting at each other are both fair game · the colleague not excepted ⇒ police fire on police · raised counted as nothing ⇒ the robber is never a threat.
        /// </summary>
        [Theory]
        [InlineData("civilian", WeaponPostureKind.Aimed, true)]
        [InlineData("civilian", WeaponPostureKind.Ready, true)]
        [InlineData("civilian", WeaponPostureKind.AtEase, false)]
        [InlineData("colleague", WeaponPostureKind.Aimed, true)]
        [InlineData("colleague", WeaponPostureKind.Ready, false)]
        [InlineData("gangster", WeaponPostureKind.Aimed, false)]
        [InlineData("dead civilian", WeaponPostureKind.Aimed, false)]
        public void CE13391_APolicemanDefendsOthers(string aimedAt, WeaponPostureKind kind, bool lethal)
        {
            var w = _world.Repo;
            if (!w.IsComponentTypeRegistered<Roe>()) w.RegisterComponent<Roe>();
            Entity Police(Vector3 at)
            {
                var e = Man(RiflemanType, at, ForceId.Friend);
                w.SetDisType(e, new DISEntityType { Kind = 3, Domain = 1, Category = Armament.SecurityForceCategory });
                w.AddComponent(e, new Roe { ForceLevel = RoeForceLevel.NonLethal });
                return e;
            }
            var me = Police(Vector3.Zero);
            var gunman = Man(PistolCivType, new Vector3(20f, 0f, 0f), ForceId.Hostile, civilian: true);
            var bystander = Man(PistolCivType, new Vector3(22f, 5f, 0f), ForceId.Hostile, civilian: true);
            var other = aimedAt == "colleague" ? Police(new Vector3(10f, 0f, 0f))
                      : Man(PhoneCivType, new Vector3(21f, 0f, 0f), aimedAt == "gangster" ? ForceId.Hostile : ForceId.Neutral, civilian: true);
            if (aimedAt == "dead civilian") w.GetComponentRW<Health>(other).Current = 0;
            Pose(gunman, kind, other);
            Assert.Equal(lethal, ForceLevels.DefenceOfOthers(w, me, gunman));
            Assert.Equal(lethal, ForceLevels.LevelFor(w, me, gunman) == RoeForceLevel.Lethal);
            Assert.NotEqual(RoeForceLevel.Lethal, ForceLevels.LevelFor(w, me, bystander));   // only that man
            var colleague = Police(new Vector3(0f, 10f, 0f));
            Pose(colleague, WeaponPostureKind.Aimed, other);
            Assert.False(ForceLevels.DefenceOfOthers(w, me, colleague));
        }

        private struct MarkJob : Fdp.Core.Jobs.IEntityBatchJob
        {
            public EntityRepository Repo;
            public Entity Observer;
            public void Execute(Entity man, int index, Fdp.Core.Jobs.BatchContext ctx)
                => Assert.True(KnownCombatants.Mark(Repo, Observer, man));   // the observer is ANOTHER entity than the one processed
            public void ApplyDeferred(EntityRepository repo, in Fdp.Core.Jobs.Deferred d) { }
        }

        /// <summary>
        /// ⭐ <c>CE-16020</c> — a mark made inside a per-entity phase writes the OBSERVER's list (another entity) as a follow-up: it does not throw under
        /// <c>HROT_READ_CHECK=1</c>, and two marks of one phase both land. 🔴 Red-proof: the direct write ⇒ a cross-write throw under the check, and one mark lost.
        /// </summary>
        [Fact]
        public void CE16020_AMarkInsideAPhase_IsAFollowUp_AndBothMarksLand()
        {
            var one = Man(PistolCivType, new Vector3(30f, 0f, 0f), ForceId.Hostile, civilian: true);
            var two = Man(PistolCivType, new Vector3(40f, 0f, 0f), ForceId.Hostile, civilian: true);
            var witness = Watcher(Vector3.Zero, one, ticksAgo: 10);
            if (!_world.Repo.IsComponentTypeRegistered<KnownCombatantList>()) _world.Repo.RegisterComponent<KnownCombatantList>();
            var seed = Man(PistolCivType, new Vector3(50f, 0f, 0f), ForceId.Hostile, civilian: true);
            Assert.True(KnownCombatants.Mark(_world.Repo, witness, seed));   // he already has the list: the in-phase write is the RW one
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Perception.Components.TargetMemory>();   // the brain phase declares it (BrainReads)
            bool was = Fdp.Core.Jobs.ParallelEntities.Enabled;
            Fdp.Core.Jobs.ParallelEntities.Enabled = true;
            try { Fdp.Core.Jobs.ParallelEntities.Run(_world.Repo, new[] { one, two }, 2, new MarkJob { Repo = _world.Repo, Observer = witness }); }
            finally { Fdp.Core.Jobs.ParallelEntities.Enabled = was; }
            Assert.True(KnownCombatants.Knows(_world.Repo, witness, one), "the first mark");
            Assert.True(KnownCombatants.Knows(_world.Repo, witness, two), "the second mark");
        }
    }
}
