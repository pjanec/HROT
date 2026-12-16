using System.Collections.Generic;
using Fdp.Core;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐⭐ <c>R-1067</c> / <c>R-1068</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §9; user <c>2026-12-16</c>: <i>"DIS table approved, build"</i>) — THE DIS
    /// of every built-in TKB type, in ONE table: the catalogues read it (<see cref="Of"/>), so a type's DIS is written once. Every row is distinct (rail
    /// <c>EveryBuiltInTkbType_HasItsOwnDis</c>); SISO-REF-010 v37 wherever SISO has the thing, an HROT-local value (≥ 200, named in <see cref="DisCodes"/>)
    /// only where it has not. A type with no row has no DIS (effects, sounds, voices, devices, graphics, objective, trigger) — or owns it by rule: a UNIT's DIS is <c>UnitDis</c>'s (K2).
    /// </summary>
    public static class BuiltInDisTypes
    {
        private static DISEntityType D(byte kind, byte domain, ushort country, byte category, byte sub, byte specific, byte extra)
            => new() { Kind = kind, Domain = domain, Country = country, Category = category, Subcategory = sub, Specific = specific, Extra = extra };

        /// <summary>The DIS of built-in TKB type <paramref name="tkbType"/>. ⛔ Throws for a type with no row — a catalogue asking for one is a defect.</summary>
        public static DISEntityType Of(long tkbType)
            => Table.TryGetValue(tkbType, out var d) ? d : throw new KeyNotFoundException($"BuiltInDisTypes: no DIS row for TKB type {tkbType} (R-1067: every built-in physical type has one).");

        /// <summary>Whether built-in TKB type <paramref name="tkbType"/> has a DIS.</summary>
        public static bool Has(long tkbType) => Table.ContainsKey(tkbType);

        /// <summary>Every row (for rails).</summary>
        public static IReadOnlyDictionary<long, DISEntityType> All => Table;

        private static readonly Dictionary<long, DISEntityType> Table = new()
        {
            [100] = D(1, 1, 225, 1, 1, 3, 0),   // M1 Abrams — SISO M1A2
            [101] = D(1, 1, 225, 2, 1, 1, 0),   // M2 Bradley IFV — SISO M2A2 Bradley IFV
            [102] = D(1, 1, 225, 6, 1, 18, 0),   // HMMWV (M2, crewed) — SISO M1025 Armament Carrier w/ M2
            [103] = D(1, 1, 222, 1, 2, 1, 0),   // T-72 — SISO T-72
            [104] = D(1, 1, 0, 6, 4, 0, 1),   // Technical (HMG) — HROT Small wheeled · sub 4 Toyota 4x4 class + extra 1 = technical HMG (SISO 1.1.110.6.4 is the Japanese Mega Cruiser — country 0 keeps it generic)
            [105] = D(1, 1, 0, 6, 4, 0, 2),   // Technical (ATGM) — HROT … technical ATGM
            [106] = D(1, 1, 0, 6, 4, 0, 0),   // Pickup (Toyota) — HROT Small wheeled · sub 4 · pickup
            [107] = D(1, 1, 225, 4, 3, 7, 0),   // M109 155 mm self-propelled howitzer — SISO M109A6
            [108] = D(1, 1, 0, 6, 4, 0, 3),   // Technical (DShK) — HROT … technical DShK
            [109] = D(1, 1, 0, 6, 4, 0, 4),   // Technical (minigun) — HROT … technical minigun
            [110] = D(1, 1, 0, 6, 4, 0, 5),   // Technical (ZU-23-2) — HROT … technical ZU-23-2
            [111] = D(1, 1, 225, 6, 1, 18, 200),   // HMMWV (M2, no crew) — HROT M1025 w/ M2 + extra 200 = no crew
            [112] = D(1, 1, 225, 3, 22, 0, 0),   // Bulldozer (D9-class) — SISO Armored Bulldozer, D9R (was 1.1.225.9.1 — HROT class row moves)
            [113] = D(1, 1, 225, 6, 1, 34, 200),   // HMMWV (drone jammer) — HROT M1165 Up-Armored HMMWV + extra 200 = drone jammer (no SISO C-UAS HMMWV; was 1.1.225.6.9, Unreal's jammer prefix moves with it)
            [114] = D(1, 1, 222, 28, 200, 0, 0),   // Radar SAM vehicle — HROT Air defence equipment · 200 = radar SAM vehicle (generic: 4 missiles, 8 km — no named SISO system)
            [115] = D(1, 1, 0, 80, 0, 0, 0),   // Motorcycle — SISO Motorcycle
            [116] = D(1, 1, 225, 3, 31, 0, 0),   // Mine Clearer (engineer tank) — SISO M1150 Assault Breacher Vehicle (was 1.1.225.9.2)
            [117] = D(1, 1, 225, 1, 1, 3, 200),   // M67 flame tank — HROT M1A2 hull + extra 200 = M67-style flame tank (no SISO entry; was 1.1.225.1.20)
            [118] = D(1, 1, 225, 3, 4, 1, 0),   // Assault Bridge Layer — SISO M1 AVLB bridge layer (was 1.1.225.9.3)
            [119] = D(1, 1, 225, 7, 200, 0, 0),   // Floating Bridge Engineer — HROT Large wheeled · subcategory 200 = floating-bridge engineer (SISO has the M17 ribbon BRIDGE, a cultural feature, not its truck)
            [120] = D(1, 1, 225, 6, 1, 7, 200),   // HMMWV (observer, rangefinder) — HROT M1025 Armament Carrier + extra 200 = observer (rangefinder)
            [121] = D(1, 1, 225, 6, 1, 32, 0),   // HMMWV (RWS) — SISO M1151 Enhanced Armament Carrier (RWS)
            [122] = D(1, 1, 225, 6, 1, 7, 0),   // HMMWV (cabin) — SISO M1025 Armament Carrier (cabin)
            [123] = D(1, 1, 225, 6, 1, 32, 200),   // HMMWV (cabin, RWS) — HROT M1151 + extra 200 = cabin with RWS
            [200] = D(3, 1, 225, 11, 5, 42, 0),   // Rifleman — SISO Army · assault rifle · Colt M4
            [201] = D(3, 1, 225, 11, 150, 30, 0),   // Officer — SISO Army · equipment non-specific · binoculars (TKB: rifle + binoculars — measured)
            [202] = D(3, 1, 225, 11, 85, 2, 0),   // Rifleman (Stinger) — SISO Army · MANPADS · FIM-92 Stinger
            [203] = D(3, 1, 222, 11, 85, 22, 0),   // Rifleman (Igla) — SISO Army · MANPADS · 9K38 Igla
            [204] = D(3, 1, 225, 11, 5, 42, 200),   // Paratrooper — HROT Army · assault rifle · M4 + extra 200 = airborne (SISO extra = personal data 0-190; 200+ free)
            [205] = D(3, 1, 225, 30, 5, 43, 0),   // SF operator — SISO Special Forces · assault rifle · M4 SOPMOD
            [206] = D(3, 1, 225, 13, 80, 31, 0),   // Pilot — SISO Air Force · handgun · M9
            [207] = D(3, 1, 225, 11, 35, 20, 0),   // Automatic rifleman (M249) — SISO Army · machine gun · M249
            [208] = D(3, 1, 222, 11, 35, 140, 0),   // Machine gunner (PKM) — SISO Army · machine gun · PK GPMG
            [209] = D(3, 1, 225, 11, 15, 37, 0),   // Sniper (M24) — SISO Army · sniper · M24
            [210] = D(3, 1, 225, 11, 15, 46, 0),   // Marksman (M110) — SISO Army · sniper · M110 SASS
            [211] = D(3, 1, 222, 11, 15, 40, 0),   // Marksman (SVD) — SISO Army · sniper · SVD
            [212] = D(3, 1, 225, 11, 25, 41, 0),   // Rifleman (anti-drone shotgun) — SISO Army · shotgun · Mossberg 590 12 ga (anti-drone)
            [213] = D(3, 1, 222, 11, 25, 41, 0),   // Rifleman (anti-drone shotgun, red) — SISO Army · shotgun · Mossberg 590 12 ga (anti-drone, red)
            [214] = D(3, 1, 225, 130, 25, 38, 0),   // Hunter (12-gauge) — SISO Civilian · shotgun · Mossberg 500 12 ga (hunter)
            [215] = D(3, 1, 225, 11, 151, 0, 0),   // Observer (thermal sight) — SISO Army · sensors (thermal sight)
            [216] = D(3, 1, 225, 11, 1, 20, 0),   // Rifleman (grenadier) — SISO Army · weapon non-specific · hand grenade (CE-4987: the rifleman's body + M67 grenades; the 2004 row's pattern, US Army) — added by coordinator at the ui (CE-6557) × backend (CE-4987) merge
            [400] = D(1, 2, 225, 21, 2, 1, 0),   // UH-60A Black Hawk — SISO UH-60A Blackhawk
            [401] = D(1, 2, 225, 1, 3, 3, 0),   // F-16C Fighting Falcon — SISO F-16C
            [402] = D(1, 2, 225, 4, 1, 23, 0),   // C-130H Hercules — SISO C-130H
            [403] = D(1, 2, 0, 50, 200, 0, 0),   // FPV drone — HROT Unmanned · subcategory 200 = FPV drone (SISO 0.50 has only 1 Generic UAV)
            [404] = D(1, 2, 225, 21, 2, 1, 200),   // UH-60A Black Hawk (doors off) — HROT UH-60A + extra 200 = doors off
            [405] = D(1, 2, 225, 2, 4, 3, 0),   // A-10C Thunderbolt II — SISO A-10C
            [406] = D(1, 2, 225, 20, 1, 0, 0),   // AH-64 Apache (attack helicopter) — SISO McDonnell-Douglas AH-64 Apache (the TKB names no variant)
            [407] = D(1, 2, 0, 50, 201, 0, 0),   // Recon drone — HROT Unmanned · 201 = recon drone
            [408] = D(1, 2, 0, 50, 202, 0, 0),   // Bomber drone — HROT Unmanned · 202 = bomber drone
            [409] = D(1, 2, 222, 1, 2, 0, 0),   // MiG-29 Fulcrum — SISO MiG-29 Fulcrum
            [410] = D(1, 2, 225, 2, 4, 3, 200),   // A-10C (napalm) — HROT A-10C + extra 200 = napalm load
            [411] = D(1, 2, 0, 20, 199, 0, 0),   // Dragon — HROT Attack helicopter class · subcategory 199 = dragon (fantasy; was 20.99)
            [412] = D(1, 2, 225, 20, 1, 0, 200),   // AH-64 (flame) — HROT AH-64 + extra 200 = flame chin
            [413] = D(1, 2, 225, 2, 4, 3, 201),   // A-10C (GBU-12) — HROT A-10C + extra 201 = GBU-12 load
            [600] = D(1, 1, 0, 42, 1, 1, 0),   // M2 HMG — HROT Fixed gun · 1 HMG · 1 M2
            [601] = D(1, 1, 0, 42, 1, 2, 0),   // DShK HMG — HROT Fixed gun · 1 HMG · 2 DShK
            [602] = D(1, 1, 0, 42, 2, 0, 0),   // M134 minigun — HROT Fixed gun · 2 minigun (M134)
            [603] = D(1, 1, 0, 43, 1, 1, 0),   // Javelin — HROT Fixed launcher · 1 ATGM · 1 Javelin
            [604] = D(1, 1, 0, 43, 2, 1, 0),   // NLAW — HROT Fixed launcher · 2 AT rocket · 1 NLAW
            [605] = D(1, 1, 0, 43, 2, 2, 0),   // M72 LAW — HROT … M72 LAW
            [606] = D(1, 1, 0, 43, 1, 2, 0),   // Kornet (tripod) — HROT … Kornet (tripod)
            [607] = D(1, 1, 0, 43, 1, 3, 0),   // TOW (tripod) — HROT … TOW (tripod)
            [608] = D(1, 1, 0, 42, 4, 0, 0),   // Sentry gun — HROT Fixed gun · 4 sentry gun
            [609] = D(1, 1, 225, 10, 2, 0, 0),   // 60 mm mortar — SISO M224 60-mm light company mortar
            [610] = D(1, 1, 225, 10, 8, 0, 0),   // 81 mm mortar — SISO M252 81-mm
            [611] = D(1, 1, 225, 10, 9, 0, 0),   // 120 mm mortar — SISO M120 120-mm
            [612] = D(1, 1, 225, 5, 4, 0, 0),   // 105 mm towed howitzer — SISO M119 105-mm light howitzer
            [613] = D(1, 1, 0, 43, 3, 1, 0),   // Stinger (MANPADS) — HROT Fixed launcher · 3 MANPADS · 1 Stinger
            [614] = D(1, 1, 0, 43, 3, 2, 0),   // Igla (MANPADS) — HROT … Igla
            [615] = D(1, 1, 0, 42, 5, 0, 0),   // ZU-23-2 — HROT Fixed gun · 5 AA gun (ZU-23-2)
            [616] = D(1, 1, 0, 42, 6, 0, 0),   // Rifle (pick-up) — HROT Fixed gun · 6 pick-up rifle
            [617] = D(1, 1, 0, 42, 7, 0, 0),   // Pistol (pick-up) — HROT Fixed gun · 7 pick-up pistol
            [618] = D(1, 1, 0, 43, 4, 0, 0),   // Explosive charge — HROT Fixed launcher · 4 explosive charge
            [619] = D(1, 1, 0, 43, 1, 3, 1),   // TOW (tripod, sight unit) — HROT … TOW (sight unit)
            [620] = D(1, 1, 0, 42, 3, 0, 0),   // RWS 7.62 mm MG — HROT Fixed gun · 3 RWS 7.62 MG
            [621] = D(1, 1, 0, 43, 1, 4, 0),   // Malyutka (suitcase) — HROT … Malyutka
            [622] = D(1, 1, 0, 43, 1, 5, 0),   // Spike-LR (tripod, lock unit) — HROT … Spike-LR (lock unit)
            [623] = D(1, 1, 0, 43, 1, 1, 1),   // Javelin (tripod, lock unit) — HROT … Javelin (tripod, lock unit)
            [624] = D(1, 1, 0, 43, 1, 5, 1),   // Spike-LR (tripod, auto-view) — HROT … Spike-LR (auto-view)
            [625] = D(1, 1, 0, 42, 6, 1, 0),   // M4A1 — HROT Fixed gun · 6 pick-up rifle · 1 M4A1
            [626] = D(1, 1, 0, 42, 7, 1, 0),   // Glock 17 — HROT Fixed gun · 7 pick-up pistol · 1 Glock 17
            [700] = D(3, 1, 0, 200, 60, 0, 0),   // Cattle — SISO Mammal · cow
            [701] = D(3, 1, 0, 200, 40, 0, 0),   // Sheep — SISO Mammal · sheep
            [702] = D(3, 1, 0, 200, 80, 0, 0),   // HorseHerd — SISO Mammal · horse (herd)
            [703] = D(3, 1, 0, 200, 90, 0, 0),   // HorseRiding — SISO Mammal · horse with rider
            [704] = D(3, 1, 0, 200, 90, 0, 200),   // HorseWar — HROT Mammal · horse with rider + extra 200 = war horse (SISO variants 1-6)
            [705] = D(3, 1, 0, 200, 10, 0, 0),   // Dog — SISO Mammal · medium dog
            [706] = D(3, 1, 0, 200, 220, 0, 0),   // Cat — HROT Mammal · subcategory 220 = cat (SISO 1-200 used)
            [707] = D(3, 2, 0, 200, 0, 0, 4),   // BirdFlock — SISO Bird · other · irregular flock
            [708] = D(3, 2, 0, 200, 0, 0, 0),   // Bird — SISO Bird · other
            [709] = D(3, 2, 0, 200, 22, 0, 0),   // Hen — SISO Bird · chicken (hen)
            [710] = D(3, 1, 0, 200, 50, 0, 0),   // Pig — SISO Mammal · pig
            [711] = D(3, 1, 0, 200, 41, 0, 0),   // Goat — SISO Mammal · goat
            [713] = D(3, 2, 0, 200, 13, 0, 0),   // Duck — SISO Bird · duck
            [714] = D(3, 2, 0, 200, 13, 0, 4),   // DuckFlock — SISO Bird · duck · irregular flock
            [715] = D(3, 1, 0, 200, 221, 0, 0),   // Rabbit — HROT Mammal · subcategory 221 = rabbit
            [716] = D(3, 1, 0, 200, 20, 0, 0),   // HuntingDog — SISO Mammal · large dog (hunting)
            [1002] = D(1, 1, 0, 81, 10, 0, 0),   // CivilianCar — SISO Car (sub 10 — as the traffic NOTE)
            [1050] = D(1, 1, 0, 81, 52, 0, 0),   // Hatchback — SISO Car · hatchback
            [1051] = D(1, 1, 0, 83, 74, 0, 0),   // DeliveryVan — SISO Van, delivery
            [1052] = D(1, 1, 0, 82, 1, 0, 0),   // CityBus — SISO Bus · commuter
            [1053] = D(1, 1, 0, 83, 101, 0, 0),   // BoxTruck — SISO Delivery truck, box
            [1054] = D(1, 1, 0, 81, 43, 0, 0),   // Sedan — SISO Car · sedan
            [1055] = D(1, 1, 0, 81, 63, 0, 0),   // Estate — SISO Car · estate
            [1056] = D(1, 1, 0, 81, 113, 0, 0),   // Suv — SISO Car · SUV
            [1101] = D(3, 1, 0, 130, 0, 0, 70),   // CivilianAdultMale — SISO Civilian · adult male
            [1102] = D(3, 1, 0, 130, 0, 0, 170),   // CivilianAdultFemale — SISO Civilian · adult female
            [1103] = D(3, 1, 0, 130, 0, 0, 30),   // CivilianMinor — SISO Civilian · child (male) — 'minor'
            [1104] = D(3, 1, 0, 130, 0, 0, 90),   // CivilianElderly — SISO Civilian · elderly male
            [1105] = D(3, 1, 102, 130, 0, 0, 70),   // CivilianMiddleEastMan — SISO Iraq · civilian · adult male
            [1106] = D(3, 1, 102, 130, 0, 0, 170),   // CivilianMiddleEastWoman — SISO Iraq · civilian · adult female
            [1107] = D(3, 1, 102, 130, 0, 0, 30),   // CivilianMiddleEastBoy — SISO Iraq · civilian · boy
            [1108] = D(3, 1, 102, 130, 0, 0, 130),   // CivilianMiddleEastGirl — SISO Iraq · civilian · girl
            [1109] = D(3, 1, 102, 130, 0, 0, 90),   // CivilianMiddleEastElderlyMan — SISO Iraq · civilian · elderly man
            [1110] = D(3, 1, 102, 130, 0, 0, 190),   // CivilianMiddleEastElderlyWoman — SISO Iraq · civilian · elderly woman
            [1111] = D(3, 1, 1, 130, 0, 0, 70),   // CivilianAfghanMan — SISO Afghanistan · civilian · adult male
            [1112] = D(3, 1, 1, 130, 0, 0, 170),   // CivilianAfghanWoman — SISO Afghanistan · civilian · adult female
            [1113] = D(3, 1, 1, 130, 0, 0, 30),   // CivilianAfghanBoy — SISO Afghanistan · civilian · boy
            [1114] = D(3, 1, 1, 130, 0, 0, 130),   // CivilianAfghanGirl — SISO Afghanistan · civilian · girl
            [1115] = D(3, 1, 1, 130, 0, 0, 90),   // CivilianAfghanElderlyMan — SISO Afghanistan · civilian · elderly man
            [1116] = D(3, 1, 1, 130, 0, 0, 190),   // CivilianAfghanElderlyWoman — SISO Afghanistan · civilian · elderly woman
            [1201] = D(3, 1, 0, 50, 150, 0, 0),   // SecurityShield — SISO Law enforcement · equipment non-specific (shield)
            [1202] = D(3, 1, 0, 50, 1, 0, 0),   // SecurityBaton — SISO Law enforcement · weapon non-specific (baton)
            [1203] = D(3, 1, 0, 50, 30, 0, 0),   // SecurityLauncher — SISO Law enforcement · grenade launcher (40 mm baton / gas)
            [2001] = D(1, 1, 0, 2, 0, 0, 0),   // MilitaryAPC — SISO Armored fighting vehicle (generic APC)
            [2002] = D(3, 1, 0, 10, 5, 0, 0),   // InfantrySoldier — SISO Conventional forces · assault rifle
            [2003] = D(3, 1, 0, 102, 45, 110, 0),   // Insurgent — SISO Insurgent · AT rocket · RPG-7
            [2004] = D(3, 1, 0, 10, 1, 20, 0),   // Grenadier — SISO Conventional forces · weapon non-specific · hand grenade (TKB: rifle + M67 grenades + pistol — measured)
            [2005] = D(3, 1, 0, 10, 75, 0, 0),   // MortarTeam — SISO Conventional forces · mortar
            [2006] = D(3, 1, 0, 10, 50, 60, 0),   // JavelinTeam — SISO Conventional forces · AT missile · FGM-148 Javelin
            [2007] = D(3, 1, 0, 10, 50, 83, 0),   // NlawGunner — SISO Conventional forces · AT missile · RB-57 NLAW
            [2008] = D(3, 1, 0, 100, 0, 0, 0),   // UnarmedFighter — SISO Irregular forces · no weapon
            [2009] = D(3, 1, 0, 10, 5, 0, 200),   // AssaultRifleman — HROT Conventional forces · assault rifle + extra 200 = assault (TKB: + stun and M67 grenades, no pistol — measured)
            [2010] = D(3, 1, 0, 102, 5, 112, 0),   // MiddleEastFighter — SISO Insurgent · assault rifle · AK-47
            [2012] = D(3, 1, 0, 102, 35, 140, 0),   // MiddleEastMachineGunner — SISO Insurgent · machine gun · PK
            [2013] = D(3, 1, 0, 100, 1, 200, 0),   // Archer — HROT Irregular · weapon non-specific · specific 200 = bow (SISO 0-160 used)
            [2014] = D(3, 1, 0, 100, 1, 201, 0),   // Crossbowman — HROT Irregular · weapon non-specific · specific 201 = crossbow
            [2015] = D(5, 1, 0, 5, 25, 200, 0),   // ArcheryTarget — HROT Target · specific 200 = archery target
            [2016] = D(3, 1, 0, 100, 1, 202, 0),   // Native American warrior — HROT Irregular · weapon non-specific · specific 202 = warrior (TKB: bow + tomahawk — measured)
            [2017] = D(3, 1, 0, 10, 0, 0, 0),   // TraineeBody — SISO Conventional forces · no weapon (trainee body)
            [2019] = D(3, 1, 1, 101, 5, 112, 0),   // AfghanFighter — SISO Afghanistan · terrorist combatant · AK-47
            [2020] = D(3, 1, 1, 101, 45, 110, 0),   // AfghanFighterRpg — SISO Afghanistan · terrorist combatant · RPG-7
            [2021] = D(3, 1, 1, 101, 35, 140, 0),   // AfghanMachineGunner — SISO Afghanistan · terrorist combatant · PK
            [2022] = D(3, 1, 0, 10, 65, 0, 0),   // FlamethrowerSoldier — SISO Conventional forces · flame thrower
            [2023] = D(5, 1, 0, 5, 25, 201, 0),   // RoundTenRing — HROT Target · 201 = round ten-ring
            [2024] = D(5, 1, 0, 5, 25, 202, 0),   // FullSilhouette — HROT Target · 202 = full silhouette
            [2025] = D(5, 1, 0, 5, 25, 203, 0),   // HalfSilhouette — HROT Target · 203 = half silhouette
            [2026] = D(5, 1, 0, 5, 25, 204, 0),   // HeadTarget — HROT Target · 204 = head target
            [2027] = D(5, 1, 0, 5, 25, 205, 0),   // NoShootSilhouette — HROT Target · 205 = no-shoot silhouette
            [2028] = D(3, 1, 0, 10, 35, 0, 0),   // InfantryMachineGunner — SISO Conventional forces · machine gun
            [6001] = D(2, 9, 225, 2, 85, 1, 0),   // M67 grenade — SISO Fragmentation M67
            [6002] = D(2, 9, 225, 2, 8, 11, 0),   // 81mm mortar HE — SISO M374 81 mm HE
            [6003] = D(2, 8, 225, 2, 1, 5, 0),   // 5.56x45 ball — SISO M855 (5.56 ball; was 1.4)
            [6004] = D(2, 8, 225, 2, 1, 2, 0),   // 5.56x45 tracer — SISO M193 tracer (5.56)
            [6005] = D(2, 2, 225, 2, 3, 2, 0),   // 25mm APDS-T — SISO M791 APDS-T
            [6006] = D(2, 2, 225, 2, 13, 9, 0),   // 120mm APFSDS — SISO M829A3 APFSDS-T
            [6007] = D(2, 2, 222, 2, 11, 1, 0),   // 125mm APFSDS — SISO 125 mm BM-9 APFSDS-T
            [6008] = D(2, 2, 225, 1, 1, 3, 0),   // TOW missile — SISO BGM-71D TOW 2
            [6009] = D(2, 2, 222, 2, 4, 7, 0),   // RPG-7 rocket — SISO PG-7VM HEAT (RPG-7; was 2.8 = 85 mm)
            [6010] = D(2, 2, 222, 2, 27, 1, 0),   // PG-7VL rocket — SISO PG-7VL HEAT
            [6011] = D(2, 2, 222, 2, 23, 5, 0),   // PG-7VR rocket — SISO PG-7VR HEAT tandem
            [6012] = D(2, 2, 225, 2, 5, 0, 0),   // M72 LAW rocket — SISO 66 mm M72 LAW
            [6013] = D(2, 2, 205, 1, 2, 0, 0),   // NLAW missile — SISO NLAW/MBT-LAW
            [6014] = D(2, 2, 225, 1, 8, 0, 0),   // Javelin missile — SISO Javelin
            [6015] = D(2, 2, 222, 1, 15, 0, 0),   // Kornet missile — SISO AT-14 Kornet
            [6016] = D(2, 2, 0, 1, 200, 0, 0),   // FPV warhead — HROT Anti-armor guided · 200 = FPV warhead
            [6017] = D(2, 2, 225, 2, 13, 6, 0),   // 120mm HEAT-MP round — SISO M830A1 HEAT-MP-T
            [6018] = D(2, 9, 0, 2, 203, 0, 0),   // tank HE-FRAG round — HROT Battlefield support · 203 = tank HE-FRAG (SISO lists no 120 mm tank HE-FRAG round)
            [6019] = D(2, 8, 225, 2, 5, 3, 0),   // 12.7mm AP round — SISO .50 API M8 (12.7 AP)
            [6020] = D(2, 8, 225, 2, 2, 5, 0),   // 7.62x51 ball — SISO 7.62x51 ball M80
            [6021] = D(2, 8, 225, 2, 2, 4, 0),   // 7.62x51 tracer — SISO 7.62x51 4 ball + 1 tracer
            [6022] = D(2, 9, 225, 2, 73, 0, 0),   // Mk-82 bomb — SISO Mk-82
            [6023] = D(2, 2, 225, 2, 4, 2, 0),   // GAU-8 30mm HEI — SISO PGU-14/B API, PGU-13/B HEI 4:1 (the HEI-heavy GAU-8 belt)
            [6024] = D(2, 2, 225, 2, 4, 7, 0),   // GAU-8 30mm API — SISO PGU-14/B API, PGU-13/B HEI 1:1 (the API-heavy GAU-8 belt; SISO lists belts, not rounds)
            [6025] = D(2, 9, 225, 2, 21, 0, 0),   // Hydra-70 HE rocket — SISO Hydra 70
            [6026] = D(2, 9, 225, 2, 5, 5, 0),   // 60mm mortar HE — SISO M720 60 mm HE
            [6027] = D(2, 9, 225, 2, 11, 1, 0),   // 120mm mortar HE — SISO M933 120 mm HE
            [6028] = D(2, 9, 225, 2, 10, 0, 0),   // 105mm howitzer HE — SISO 105 mm
            [6029] = D(2, 9, 225, 2, 14, 0, 0),   // 155mm howitzer HE — SISO 155 mm
            [6030] = D(2, 1, 225, 1, 15, 0, 0),   // Stinger missile — SISO Stinger
            [6031] = D(2, 1, 222, 1, 30, 0, 0),   // Igla missile — SISO SA-18 Grouse (9M39)
            [6032] = D(2, 1, 222, 2, 3, 5, 0),   // ZU-23 23mm HE-I — SISO 23 mm ZSU AAA HEI OFZ
            [6033] = D(2, 1, 222, 2, 3, 0, 0),   // ZU-23 23mm API — SISO 23 mm
            [6034] = D(8, 2, 225, 2, 0, 0, 0),   // IR decoy flare — SISO Flare
            [6035] = D(8, 2, 225, 1, 0, 0, 0),   // chaff bundle — SISO Chaff
            [6036] = D(2, 8, 0, 2, 200, 0, 0),   // 40mm baton round — HROT Anti-personnel ballistic · 200 = 40 mm baton round
            [6037] = D(2, 9, 225, 2, 85, 7, 0),   // stun grenade — SISO Stun M84
            [6038] = D(2, 8, 0, 2, 201, 0, 0),   // thrown stone — HROT … 201 = thrown stone
            [6039] = D(2, 9, 225, 2, 85, 10, 0),   // tear gas grenade — SISO CS M7A3 (tear gas grenade)
            [6040] = D(2, 9, 225, 2, 4, 14, 0),   // 40mm tear gas canister — SISO M651 tactical CS (40 mm)
            [6041] = D(2, 9, 225, 2, 85, 11, 0),   // smoke grenade — SISO Smoke AN-M8HC
            [6042] = D(2, 8, 225, 2, 3, 0, 0),   // 9x19 ball — SISO 9.0 mm (was 2.0 = ballistic generic)
            [6043] = D(2, 9, 225, 3, 3, 1, 0),   // 8 kg demolition charge — SISO COMP C-4 M112 (8 kg demolition charge)
            [6044] = D(2, 8, 0, 2, 202, 0, 0),   // throwing hatchet — HROT … 202 = throwing hatchet
            [6045] = D(2, 8, 0, 2, 203, 0, 0),   // throwing spear — HROT … 203 = throwing spear
            [6046] = D(2, 8, 0, 2, 204, 0, 0),   // throwing star — HROT … 204 = throwing star
            [6047] = D(2, 9, 225, 2, 5, 8, 0),   // 60mm mortar smoke — SISO M722 60 mm smoke
            [6048] = D(2, 9, 225, 2, 8, 10, 0),   // 81mm mortar smoke — SISO M370 81 mm smoke
            [6049] = D(2, 9, 225, 2, 11, 5, 0),   // 120mm mortar smoke — SISO M929 120 mm WP
            [6050] = D(2, 1, 222, 1, 200, 0, 0),   // radar SAM missile — HROT Anti-air guided · 200 = the generic radar SAM's missile
            [6051] = D(2, 8, 225, 3, 1, 2, 0),   // anti-personnel mine — SISO M16A1 anti-personnel mine
            [6052] = D(2, 2, 225, 3, 5, 0, 0),   // anti-tank mine — SISO M21 heavy anti-tank mine
            [6053] = D(2, 9, 225, 3, 3, 12, 0),   // line charge — SISO Demo flex linear (MICLIC) M58
            [6060] = D(2, 1, 225, 1, 1, 0, 0),   // AIM-9X class missile — SISO AIM-9 Sidewinder
            [6061] = D(2, 1, 225, 1, 2, 0, 0),   // AIM-120 class missile — SISO AIM-120 AMRAAM
            [6062] = D(2, 1, 222, 1, 11, 1, 0),   // R-73 class missile — SISO R-73 (was 1.2 = AA-2 Atoll)
            [6063] = D(2, 1, 222, 1, 12, 1, 0),   // R-77 class missile — SISO R-77 (was 1.3 = AA-3 Anab)
            [6064] = D(2, 2, 225, 2, 2, 0, 0),   // M61 20mm HEI — SISO 20 mm (M61; was 2.3 = 25 mm)
            [6065] = D(2, 2, 222, 2, 2, 0, 0),   // GSh-30-1 30mm HEI — SISO 30 mm (was 2.4 = 73 mm)
            [6066] = D(2, 8, 0, 2, 205, 0, 0),   // arrow — HROT … 205 = arrow
            [6067] = D(2, 8, 0, 2, 206, 0, 0),   // crossbow bolt — HROT … 206 = crossbow bolt
            [6068] = D(2, 9, 225, 2, 40, 0, 0),   // vehicle smoke grenade — SISO M76 vehicle smoke grenade
            [6069] = D(2, 9, 0, 2, 200, 0, 0),   // flamethrower fuel — HROT Battlefield support ballistic · 200 = flamethrower fuel
            [6070] = D(2, 9, 0, 2, 201, 0, 0),   // flame tank fuel — HROT … 201 = flame tank fuel
            [6071] = D(2, 9, 225, 2, 78, 1, 0),   // Mk-77 firebomb — SISO MK-77
            [6072] = D(2, 9, 0, 2, 202, 0, 0),   // dragon fire — HROT … 202 = dragon fire
            [6073] = D(2, 2, 222, 1, 5, 0, 0),   // 9M14 Malyutka — SISO AT-3 Sagger (9M14 Malyutka)
            [6074] = D(2, 9, 225, 1, 14, 1, 0),   // GBU-12 Paveway II — SISO GBU-12 Mk 82 500-lb (was 1.1 = AGM-86)
            [6075] = D(2, 2, 105, 1, 3, 2, 0),   // Spike-LR missile — SISO Spike-LR (Israel; was 225.1.9 = Stinger ATAS)
            [8806] = D(1, 1, 0, 81, 0, 0, 0),   // Car — SISO Car
            [8807] = D(5, 1, 0, 5, 47, 0, 0),   // Sandbag wall — SISO Sandbags
            [8808] = D(5, 1, 0, 5, 15, 0, 0),   // Concrete block — SISO Barrier (concrete block)
            [8809] = D(5, 1, 0, 5, 21, 0, 0),   // Crate — SISO Cardboard boxes (the crate)
            [8813] = D(5, 0, 0, 90, 0, 0, 0),   // Scenario Macro — HROT Scenario macro (not a DIS entity on the wire; unchanged)
            [8819] = D(5, 1, 0, 5, 200, 0, 0),   // Wreck — HROT Obstacle · 200 = vehicle wreck (SISO 31 is AIRCRAFT wreckage)
            [8820] = D(5, 1, 0, 5, 54, 0, 0),   // Barrel — SISO Barrels, metal
            [8821] = D(5, 1, 0, 5, 15, 0, 1),   // Jersey barrier — HROT Barrier + extra 1 = Jersey barrier
            [8822] = D(5, 1, 0, 30, 0, 0, 0),   // Guard booth — SISO Temporary building structure (guard booth)
            [8823] = D(5, 1, 0, 5, 54, 0, 1),   // Barrel, water-filled — HROT Barrels + extra 1 = water-filled
            [8824] = D(5, 1, 0, 5, 54, 0, 2),   // Barrel, sand-filled — HROT Barrels + extra 2 = sand-filled
            [8825] = D(5, 1, 0, 1, 11, 0, 0),   // Assault bridge — SISO Bridge · AVLB
            [8826] = D(5, 1, 0, 1, 12, 0, 0),   // Floating bridge — SISO Bridge · ribbon bridge
            [8830] = D(5, 1, 0, 5, 11, 0, 0),   // Minefield — SISO Minefield, prepared (was HROT 5.0.*.91)
            [8851] = D(1, 1, 0, 81, 0, 0, 200),   // SUMO car — HROT Car + extra 200 = SUMO traffic car
        };
    }
}
