using System;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ <c>CE-3220</c> (civilians B-2, CV-1/CV-2/CV-11, R-3013; docs/DESIGN_Civilians_And_Crowd_Control.md §7.2) — the civilian family
    /// and the security-force people. A civilian is one family whose panic, riot or hostility is a MODE of one HSM, never a type.
    /// <para>⭐ Each is a person: health, injury, an unarmoured body, the person poses, can carry one casualty or a load, footsteps, and
    /// hears 100 m / sees 30 m (CV-2). DIS Kind 3 / Domain 1 with the SISO v37 organisation category (<c>DisCodes.LifeFormCategory</c> Civilian 130 or
    /// LawEnforcement 50), which the class table names <c>Civilian</c> / <c>SecurityForce</c> (R-280).</para>
    /// <para>⭐ The civilians' <c>DefaultBehaviorHash</c> is <c>CivilianHsm</c> (<c>CE-2235</c>, behaviors): <c>BehaviorTkbTranslator</c>
    /// starts it on the brain owner, so a civilian placed with no behaviour lives his routine. The
    /// security forces carry the non-lethal loadouts of B-5 (<c>CE-3223</c>): stun grenades, a baton-round launcher.</para>
    /// <para>⛔ <c>CE-3220</c> part 2 — the old <c>CivilianPedestrian</c> (1001) and <c>CivilianChild</c> (1003) are RETIRED, never reused,
    /// now that the neutral-target safety gate (<c>CE-2233</c>) holds a soldier's fire on these (they have health). A scenario that wants
    /// the old behaviourless stand-in places one of these with the <c>Idle</c> behaviour (design §7.2b).</para>
    /// </summary>
    public static class CivilianTkbCatalog
    {
        /// <summary>⭐ <c>CE-2322</c> (AQ97 D2) — the civilian family's SOP.</summary>
        public const string CivilianSop = "CivilianSop";


        // ⭐ CE-4648 (docs/designs/person-looks/DESIGN_Person_Outfits.md §3 OF-8, §5) — the Middle-East civilians: the same body, behaviour and
        //   PersonDto as the civilians above (the one Civilian(...) helper), each with an OutfitDto saying what it wears (OutfitCatalog).


        // ⛔ R-1067 (CE-6557): the DIS categories are SISO v37's now (Fdp.Core.DisCodes.LifeFormCategory: 130 civilian, 50 law enforcement); each type's DIS is its BuiltInDisTypes row.

        private const float CivilianMaxHealth = 100f;

        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));

            Civilian(tkb, "CivilianAdultMale",   TkbEntityTypes.Civilian_AdultMale,   height: 1.78f, radius: 0.30f, runSpeed: 6.0f, AgeBand.Adult,   PersonSex.Male);
            Civilian(tkb, "CivilianAdultFemale", TkbEntityTypes.Civilian_AdultFemale, height: 1.65f, radius: 0.28f, runSpeed: 5.6f, AgeBand.Adult,   PersonSex.Female);
            Civilian(tkb, "CivilianMinor",       TkbEntityTypes.Civilian_Child,       height: 1.25f, radius: 0.22f, runSpeed: 4.5f, AgeBand.Child,   PersonSex.Unspecified);   // under 1.5 m: the 3-D map draws a child (CE-1099)
            Civilian(tkb, "CivilianElderly",     TkbEntityTypes.Civilian_Elderly,     height: 1.68f, radius: 0.30f, runSpeed: 3.0f, AgeBand.Elderly, PersonSex.Unspecified);

            // ⭐ CE-4648 (OF-8) — Middle-East civilians; the sizes follow the existing ones (a boy / girl under 1.5 m is drawn a child)
            Civilian(tkb, "CivilianMiddleEastMan",          TkbEntityTypes.Civilian_MiddleEastMan,          height: 1.76f, radius: 0.30f, runSpeed: 6.0f, AgeBand.Adult,   PersonSex.Male,   OutfitCatalog.MiddleEastMan);
            Civilian(tkb, "CivilianMiddleEastWoman",        TkbEntityTypes.Civilian_MiddleEastWoman,        height: 1.64f, radius: 0.28f, runSpeed: 5.6f, AgeBand.Adult,   PersonSex.Female, OutfitCatalog.MiddleEastWoman);
            Civilian(tkb, "CivilianMiddleEastBoy",          TkbEntityTypes.Civilian_MiddleEastBoy,          height: 1.28f, radius: 0.22f, runSpeed: 4.5f, AgeBand.Child,   PersonSex.Male,   OutfitCatalog.MiddleEastBoy);
            Civilian(tkb, "CivilianMiddleEastGirl",         TkbEntityTypes.Civilian_MiddleEastGirl,         height: 1.24f, radius: 0.22f, runSpeed: 4.5f, AgeBand.Child,   PersonSex.Female, OutfitCatalog.MiddleEastGirl);
            Civilian(tkb, "CivilianMiddleEastElderlyMan",   TkbEntityTypes.Civilian_MiddleEastElderlyMan,   height: 1.68f, radius: 0.30f, runSpeed: 3.0f, AgeBand.Elderly, PersonSex.Male,   OutfitCatalog.MiddleEastElderlyMan);
            Civilian(tkb, "CivilianMiddleEastElderlyWoman", TkbEntityTypes.Civilian_MiddleEastElderlyWoman, height: 1.58f, radius: 0.28f, runSpeed: 2.8f, AgeBand.Elderly, PersonSex.Female, OutfitCatalog.MiddleEastElderlyWoman);
            // ⭐ CE-4648 (R-1066) — Afghan civilians: the same helper, the same sizes
            Civilian(tkb, "CivilianAfghanMan",          TkbEntityTypes.Civilian_AfghanMan,          height: 1.74f, radius: 0.30f, runSpeed: 6.0f, AgeBand.Adult,   PersonSex.Male,   OutfitCatalog.AfghanMan);
            Civilian(tkb, "CivilianAfghanWoman",        TkbEntityTypes.Civilian_AfghanWoman,        height: 1.62f, radius: 0.28f, runSpeed: 5.6f, AgeBand.Adult,   PersonSex.Female, OutfitCatalog.AfghanWoman);
            Civilian(tkb, "CivilianAfghanBoy",          TkbEntityTypes.Civilian_AfghanBoy,          height: 1.28f, radius: 0.22f, runSpeed: 4.5f, AgeBand.Child,   PersonSex.Male,   OutfitCatalog.AfghanBoy);
            Civilian(tkb, "CivilianAfghanGirl",         TkbEntityTypes.Civilian_AfghanGirl,         height: 1.24f, radius: 0.22f, runSpeed: 4.5f, AgeBand.Child,   PersonSex.Female, OutfitCatalog.AfghanGirl);
            Civilian(tkb, "CivilianAfghanElderlyMan",   TkbEntityTypes.Civilian_AfghanElderlyMan,   height: 1.66f, radius: 0.30f, runSpeed: 3.0f, AgeBand.Elderly, PersonSex.Male,   OutfitCatalog.AfghanElderlyMan);
            Civilian(tkb, "CivilianAfghanElderlyWoman", TkbEntityTypes.Civilian_AfghanElderlyWoman, height: 1.56f, radius: 0.28f, runSpeed: 2.8f, AgeBand.Elderly, PersonSex.Female, OutfitCatalog.AfghanElderlyWoman);

            // ⭐ CE-3223 (B-5, CV-9) — the non-lethal loadouts: the shield and baton men carry stun grenades (the baton's blow is a behaviours
            //   melee node, D5); the launcher man a 40 mm baton-round launcher. Tear gas waits for the cloud (CE-3219 part 3).
            Security(tkb, "SecurityShield",   TkbEntityTypes.Security_Shield,   StunGrenades());
            Security(tkb, "SecurityBaton",    TkbEntityTypes.Security_Baton,    StunGrenades());
            Security(tkb, "SecurityLauncher", TkbEntityTypes.Security_Launcher, BatonLauncher(), StunGrenades(), TearGasGrenades());   // ⭐ CE-3219 part 3 — and gas
            // ⭐ CE-13351 (§19.1) — the PATROL POLICEMAN, a police car's crew: the same template (non-lethal ROE, self-defence lifts it, he holds the line when
            //   given nothing) with the soldier's sidearm and the patrol dress (the uniform without the riot kit — Outfits keys the riot look on the shield man)
            Security(tkb, "SecurityPatrol",   TkbEntityTypes.Security_Patrol,   UrbanCombatTkbCatalog.Pistol());
            // ⭐⭐ CE-13391 (Everyday Calls §15) — the ARMED RESPONSE officer: the same police ROE, a soldier's rifle, senses and SOP (cover, fire and movement under a squad's plays)
            Security(tkb, "SecurityArmedResponse", TkbEntityTypes.Security_ArmedResponse, soldierly: true, UrbanCombatTkbCatalog.Rifle(), UrbanCombatTkbCatalog.Pistol(), StunGrenades());

            // ⭐ CE-13396 (Everyday Calls, E18) — the ROBBER: the adult man, a pick-up pistol in his hidden station (a seat preset, WS-4)
            Civilian(tkb, "CivilianRobber", TkbEntityTypes.Civilian_Robber, height: 1.78f, radius: 0.30f, runSpeed: 6.0f, AgeBand.Adult, PersonSex.Male);
            var hides = CarrierDefDto.PersonCarrier();
            hides.Seats[3] = hides.Seats[3] with { StartWith = TkbEntityTypes.WeaponSystem_PickUpPistol };
            tkb.GetByType(TkbEntityTypes.Civilian_Robber)!.AddDescriptor(hides);

            Firefighter(tkb);   // ⭐ CE-3902 (flame §9 W-7)
            Paramedic(tkb);     // ⭐ CE-3924 (unreal-ig's city models ②D)
        }

        /// <summary>Water shots a second (a stream spends its water as "rounds", as the flamethrower spends fuel): 10.</summary>
        public const float HoseShotsPerMinute = 600f;
        /// <summary>A hand line's water, in shots: 10 minutes of flow (a hydrant / the engine's tank — never the limit in a fire scene).</summary>
        public const int HoseShots = 6000;

        /// <summary>
        /// ⭐ <c>CE-3902</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-7) — a FIREFIGHTER (1117): a civilian adult man (helmet and coat: the class template's)
        /// with ONE mount, a hand line — a <see cref="WeaponCategory.WaterCannon"/> on <see cref="TkbEntityTypes.Munition_HoseWater"/> — fired by the ordinary
        /// <c>FireAtPoint</c> order at a fire (mount 0). A tactical brain (BTree), as the police, so he takes that order; no ROE force (water harms nobody).
        /// </summary>
        private static void Firefighter(ITkbDatabase tkb)
        {
            var t = new TkbTemplate("Firefighter", TkbEntityTypes.Civilian_Firefighter);
            UrbanCombatTkbCatalog.Master(t, "Firefighter");
            Person(t, height: 1.80f, radius: 0.30f, runSpeed: 5.0f);
            t.AddDescriptor(new PersonDto { Age = AgeBand.Adult, Sex = PersonSex.Male });
            t.AddDescriptor(OutfitCatalog.Firefighter);   // ⭐ CE-3902 look (flame §9.7 V-6)
            t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree,
                                                    CanMove = true, CanShoot = true, CanInteract = true });
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = UrbanCombatTkbCatalog.CivilianVisionRange,
                                                        HearingRange = UrbanCombatTkbCatalog.CivilianHearingRange, FieldOfViewDegrees = 360f });
            t.AddDescriptor(new WeaponSuiteDto { Mounts =
            {
                new WeaponMountDto { WeaponType = "Fire_Hose", Category = WeaponCategory.WaterCannon, AmmoGuid = TkbEntityTypes.Munition_HoseWater, InitialAmmunition = HoseShots,
                                     RateOfFire = HoseShotsPerMinute, Range = MunitionTkbCatalog.HoseStreamMps * MunitionTkbCatalog.HoseStreamMps / 9.81f,
                                     MuzzleVelocity = MunitionTkbCatalog.HoseStreamMps,
                                     // ⭐ CE-3908 (ui's NOTE_Ui_To_Backend_Water_Stream_Drawn) — the nozzle at his hands, not his eye: the stream (sim and drawn) leaves it
                                     MuzzleOffsetX = 0.6f, MuzzleOffsetZ = 1.05f },
            } });
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐ <c>CE-3924</c> (unreal-ig's NOTE_UnrealIg_To_Backend_City_Models ②D) — a PARAMEDIC (1118), built as the firefighter is: a civilian adult man with a
        /// tactical brain (BTree), so he takes orders; unarmed, and no helmet or armour.
        /// </summary>
        private static void Paramedic(ITkbDatabase tkb)
        {
            var t = new TkbTemplate("Paramedic", TkbEntityTypes.Civilian_Paramedic);
            UrbanCombatTkbCatalog.Master(t, "Paramedic");
            Person(t, height: 1.78f, radius: 0.30f, runSpeed: 5.5f);
            t.AddDescriptor(new PersonDto { Age = AgeBand.Adult, Sex = PersonSex.Male });
            t.AddDescriptor(OutfitCatalog.Paramedic);
            t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree,
                                                    CanMove = true, CanInteract = true,
                                                    CanShoot = true });   // his hands throw through the weapon channel (CE-2238), no weapon
            NoArmour(t);
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = UrbanCombatTkbCatalog.CivilianVisionRange,
                                                        HearingRange = UrbanCombatTkbCatalog.CivilianHearingRange, FieldOfViewDegrees = 360f });
            tkb.Register(t);
        }

        /// <summary>The class template (bodies.json "Soldier") gives a helmet and a vest; a civilian wears neither.</summary>
        private static void NoArmour(TkbTemplate t)
            => t.AddDescriptor(new BodyZonesDto { Zones =
            {
                new BodyZoneDto { Zone = "Head",  ArmourSide = 0, ArmourRear = 0, ArmourTop = 0 },
                new BodyZoneDto { Zone = "Torso", ArmourFront = 0, ArmourRear = 0 },
            } });

        private static void Civilian(ITkbDatabase tkb, string name, long type, float height, float radius, float runSpeed, AgeBand age, PersonSex sex,
                                      OutfitDto? outfit = null)
        {
            var t = new TkbTemplate(name, type);
            UrbanCombatTkbCatalog.Master(t, name);
            Person(t, height, radius, runSpeed);
            t.AddDescriptor(new PersonDto { Age = age, Sex = sex });   // ⭐ F-4 (design §7.6) — the outfits read who the person is
            if (outfit != null) t.AddDescriptor(outfit);               // ⭐ CE-4648 (OF-1) — and what he wears; absent ⇒ the everyday wardrobe
            t.AddDescriptor(new PocketItemsDto { Phone = true });      // ⭐ CE-3234 (B-12, HI-3) — a phone in his pocket (AW-14)
            t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierCivilian, BrainTier = BehaviorConstants.BrainTierHsm,
                                                    CanMove = true, CanInteract = true,   // no weapon: picks one up (PersonCarrier)
                                                    // ⭐ CE-2238 part 2 (behaviors, cross-lane; design §5i.2a) — his HANDS (B-8) throw through the weapon
                                                    //    channel, which the dispatcher fails without CanShoot; it gives him no weapon (H-3 reads the hands)
                                                    CanShoot = true,
                                                    // ⭐ CE-2235 (behaviors, the cross-lane edit backend OK'd; design §5d) — his one behaviour
                                                    DefaultBehaviorHash = BehaviorHash.FromName(Hrot.Map.Definitions.Behavior.BehaviorNames.CivilianHsm),
                                                    // ⭐ CE-2322 (AQ97 D2, R-2062) — and his SOP: his fear reacts on ANY task (ordered somewhere, he still
                                                    //   shelters); while his routine runs, the HSM keeps his fear itself and the SOP stands aside
                                                    DefaultSop = CivilianSop });
            NoArmour(t);
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = UrbanCombatTkbCatalog.CivilianVisionRange,
                                                        HearingRange = UrbanCombatTkbCatalog.CivilianHearingRange, FieldOfViewDegrees = 360f });
            tkb.Register(t);
        }

        private static WeaponMountDto StunGrenades() => new()
        {
            WeaponType = "Stun_Grenade", InitialAmmunition = 2, MuzzleVelocity = 15f, Range = 25f, AmmoGuid = TkbEntityTypes.Munition_StunGrenade, Category = WeaponCategory.Grenade,
        };

        /// <summary>⭐ <c>CE-3219</c> part 3 — two tear-gas grenades, thrown like the stun grenade (their cloud drifts on the wind).</summary>
        private static WeaponMountDto TearGasGrenades() => new()
        {
            WeaponType = "TearGas_Grenade", InitialAmmunition = 2, MuzzleVelocity = 15f, Range = 25f, AmmoGuid = TkbEntityTypes.Munition_TearGasGrenade, Category = WeaponCategory.Grenade,
        };

        private static WeaponMountDto BatonLauncher() => new()
        {
            WeaponType = "Baton_Launcher", InitialAmmunition = 20, MagazineSize = 1, ReloadSeconds = 2.5f, MuzzleVelocity = 80f, Range = 50f, DamagePerHit = 5f,
            DispersionMils = 6f, AmmoGuid = TkbEntityTypes.Munition_BatonRound, Category = WeaponCategory.SmallArms,
        };

        private static void Security(ITkbDatabase tkb, string name, long type, params WeaponMountDto[] mounts) => Security(tkb, name, type, soldierly: false, mounts);

        /// <param name="soldierly">⭐ <c>CE-13391</c> — he fights as a soldier does (the soldier SOP, eyes and ears, a rifle's report) under the police ROE; else he holds the line when given nothing.</param>
        private static void Security(ITkbDatabase tkb, string name, long type, bool soldierly, params WeaponMountDto[] mounts)
        {
            var t = new TkbTemplate(name, type);
            UrbanCombatTkbCatalog.Master(t, name);
            Person(t, height: 1.80f, radius: 0.30f, runSpeed: 5.5f, avoidance: VehicleParametersDto.CloseOrderAvoidanceRadius);   // ⭐ R-2065 — a line stands close; the class template's helmet and vest stay
            t.AddDescriptor(new PersonDto { Age = AgeBand.Adult });
            var profile = new BehaviorProfileDto { DefaultSop = soldierly ? UrbanCombatTkbCatalog.SoldierSop : "", SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree,
                                                    CanMove = true, CanShoot = true, CanInteract = true,
                                                    // ⭐ CE-2239 part 1 (CV-8, §5j FL-1) — the police use non-lethal force; self-defence lifts it (AW-18)
                                                    DefaultRoeForceLevel = Fdp.Toolkit.Behavior.Components.RoeForceLevel.NonLethal,
                                                    // ⭐ CE-2239 part 2 (behaviors, cross-lane; §5j FL-5) — placed with no task, a policeman holds the line
                                                    DefaultBehavior = soldierly ? "" : Hrot.Map.Definitions.Behavior.BehaviorNames.HoldTheLine,   // ⭐ CE-4151 — by name (params null = its authored defaults, Reach 40 m)
                                                    DefaultBehaviorHash = soldierly ? 0 : BehaviorHash.FromName(Hrot.Map.Definitions.Behavior.BehaviorNames.HoldTheLine) };   // the fallback on a node without the managed AssignBehaviorEvent
            t.AddDescriptor(profile);
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = 150f, HearingRange = 300f, FieldOfViewDegrees = 360f });
            var suite = new WeaponSuiteDto();
            foreach (var m in mounts) suite.Mounts.Add(m);
            t.AddDescriptor(suite);
            // ⭐ CE-3281 (DESIGN_Thermal_And_Acoustic_Sensing §8.6) — his footsteps (as Person), a baton round's report at the pistol's 200 m and
            //   a stun / gas grenade's burst at 400 m (⚠ an estimate: a flash-bang is as loud as a rifle shot or louder). Replaces Person's.
            bool launcher = System.Array.Exists(mounts, m => m.Category == WeaponCategory.SmallArms);
            bool grenades = System.Array.Exists(mounts, m => m.Category == WeaponCategory.Grenade);
            t.AddDescriptor(UrbanCombatTkbCatalog.Sounds(UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps,
                soldierly ? UrbanCombatTkbCatalog.RifleShotRange : launcher ? 200f : 0f, launcher ? SoundSourceClass.SmallArms : SoundSourceClass.Unknown, grenades ? 400f : 0f));
            tkb.Register(t);
        }

        /// <summary>The body every person here shares: the mannequin, a pedestrian mover, health, injury, a person carrier, the person
        /// poses and footsteps.</summary>
        /// <param name="avoidance">⭐ <c>CE-2336</c> (R-2065) — how far he keeps from others: 0 = a civilian's (the preset's; a crowd keeps
        /// its distance), <see cref="VehicleParametersDto.CloseOrderAvoidanceRadius"/> for the security forces (a line, shoulder to shoulder).</param>
        private static void Person(TkbTemplate t, float height, float radius, float runSpeed, float avoidance = 0f)
        {
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = radius, ShapeHeight = height });
            t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, Length = radius * 2f, Width = radius * 1.4f,
                                                      MaxSpeedFwd = runSpeed, MaxAccel = 2.5f, AvoidanceRadius = avoidance });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = CivilianMaxHealth });
            t.AddDescriptor(new InjuryDefDto());
            t.AddDescriptor(CarrierDefDto.PersonCarrier());
            t.AddDescriptor(UrbanCombatTkbCatalog.Sounds(UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps));
            t.AddDescriptor(UrbanCombatTkbCatalog.BuildMannequinAnimationDef());
        }
    }
}
