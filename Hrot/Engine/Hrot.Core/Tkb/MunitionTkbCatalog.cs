using System;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// ⭐ Buildings programme Stage 6 (<c>CE-1032</c>, R-225 W-1) — the development MUNITION types: the TKB types a weapon mount loads
    /// (<see cref="WeaponMountDto.AmmoGuid"/>) and a shot and a detonation carry (W-2). Their warheads come from the reference library
    /// BY NAME (<c>ParameterResolver.Warhead</c>), so each type is named exactly like its <c>ammo.json</c> entry and states no numbers;
    /// a type that needs other numbers adds a <see cref="WarheadDto"/>.
    /// <para>DIS kind 2 (munition), hidden from the Add Entity palette — a munition is not a unit anybody places. ⚠ Development
    /// default like <see cref="UrbanCombatTkbCatalog"/>: the real system loads TKB from files synced to all nodes.</para>
    /// <para>📄 docs/DESIGN_Building_Interiors.md §3k.</para>
    /// </summary>
    public static class MunitionTkbCatalog
    {
        /// <summary>The M67 hand grenade (fragmentation, time fuze).</summary>
        public const int TkbM67Grenade = 6001;
        /// <summary>An 81 mm mortar HE bomb (impact fuze, indirect).</summary>
        public const int Tkb81mmMortarHe = 6002;

        public const string M67GrenadeName = "M67 grenade";
        public const string Mortar81mmHeName = "81mm mortar HE";

        // ⭐⭐ LR-1 (docs/DESIGN_Visual_Effects.md §8.5, R-271: "Every ammo needs its tkb type, always") — a munition type for every
        //   built-in mount. ⚠ COMBAT-NEUTRAL BY CONSTRUCTION, pinned by EffectTests.LR1_*: every mount states its own penetration (it
        //   wins before the reference library's by-name pair), and no name below matches an EXPLOSIVE reference entry
        //   (ParameterResolver.Warhead falls back to the library BY NAME) — the kinetic ones carry their real names (no warhead there),
        //   the two shaped-charge ones (RPG, TOW) deliberately do NOT match "PG-7V HEAT" / "TOW-2 HEAT": giving them a real HEAT
        //   warhead is the combat lane's call, not a side effect of naming.
        //   ⭐ M3 (docs/designs/vehicle-tactics/DESIGN_Armour_Hit_Model.md §2, by decision): that call is made — the RPG and TOW TEMPLATES
        //   carry their OWN WarheadDto (the template-first rule of ParameterResolver.Warhead makes it win), copied from the library's
        //   "PG-7V HEAT" / "TOW-2 HEAT" so the numbers have one source; the names stay. A shaped charge reads the armour's …Ce column.
        /// <summary>5.56 mm ball (the rifles' round) — an ordinary bullet: no look, never replicated (R-271).</summary>
        public const int Tkb556Ball = 6003;
        /// <summary>5.56 mm tracer — mixed one in five into the rifles' magazines; drawn and replicated.</summary>
        public const int Tkb556Tracer = 6004;
        /// <summary>25 mm APDS-T (the Bradley's cannon) — every round traces.</summary>
        public const int Tkb25mmApdsT = 6005;
        /// <summary>120 mm APFSDS-T (the M1).</summary>
        public const int Tkb120mmApfsds = 6006;
        /// <summary>125 mm APFSDS-T (the T-72).</summary>
        public const int Tkb125mmApfsds = 6007;
        /// <summary>The TOW anti-tank missile (the Bradley).</summary>
        public const int TkbTowMissile = 6008;
        /// <summary>The RPG-7 rocket (the insurgents).</summary>
        public const int TkbRpg7Rocket = 6009;

        public const string Ball556Name = "5.56x45 ball", Tracer556Name = "5.56x45 tracer", Apds25Name = "25mm APDS-T",
                            Apfsds120Name = "120mm APFSDS", Apfsds125Name = "125mm APFSDS", TowName = "TOW missile", Rpg7Name = "RPG-7 rocket";

        // ⭐⭐ M5 (docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md §5) — the anti-armour family and the tank rounds. Unlike the
        //   LR-1 types above, each states its OWN numbers on the template: a generic AmmoWeaponBallisticsDto (penetration + damage — what
        //   another round of a loadout reads, CombatTkb.RoundOf), a WarheadDto copied from the nearest reference-library entry (one source
        //   for the fragment and blast numbers) and, for a rocket or missile, a MissileDto (speed, flight time, guidance, minimum range).
        //   The names deliberately match NO library entry, so nothing is picked up by name. Approximate public figures: tuning starts here.
        /// <summary>PG-7VL — the RPG-7's bigger single shaped charge.</summary>
        public const int TkbPg7vlRocket = 6010;
        /// <summary>PG-7VR — the RPG-7's tandem round (defeats ERA).</summary>
        public const int TkbPg7vrRocket = 6011;
        /// <summary>An M72-class disposable light anti-tank weapon.</summary>
        public const int TkbLawRocket = 6012;
        /// <summary>NLAW — fire-and-forget; ⚠ flies DIRECT here (its overfly top attack needs a downward fuze the model lacks — CE-3198).</summary>
        public const int TkbNlawMissile = 6013;
        /// <summary>Javelin — fire-and-forget, tandem, top attack beyond 150 m.</summary>
        public const int TkbJavelinMissile = 6014;
        /// <summary>A Kornet-class command-guided tandem ATGM (the technical's, M9).</summary>
        public const int TkbKornetMissile = 6015;
        /// <summary>An FPV drone's shaped-charge warhead (the drone flies it, M7) — no flight of its own.</summary>
        public const int TkbFpvWarhead = 6016;
        /// <summary>120 mm HEAT-MP — the tank guns' multi-purpose shaped charge (the M1's and, approximated, the T-72's).</summary>
        public const int TkbTankHeatMp = 6017;
        /// <summary>120 / 125 mm HE-FRAG — the tank guns' high-explosive round: against men and soft targets.</summary>
        public const int TkbTankHeFrag = 6018;
        /// <summary>12.7 / 14.5 mm AP — the heavy machine gun's round (the technicals', M9).</summary>
        public const int TkbHmgAp = 6019;
        /// <summary>⭐ M5 — 7.62 mm ball: the tanks' coaxial machine gun.</summary>
        public const int Tkb762Ball = 6020;
        /// <summary>⭐ M5 — 7.62 mm tracer, one in five in the coax belt.</summary>
        public const int Tkb762Tracer = 6021;
        /// <summary>⭐ Air Ops slice 4 (DESIGN_Air_Operations §8) — a Mk-82-class 500 lb free-fall bomb: an indirect area warhead (the
        /// library's own <c>"Mk-82 bomb"</c> entry, CE-3201: 94 kg TNT-equivalent in a 227 kg case), dropped by the Release profile.</summary>
        public const int TkbMk82Bomb = 6022;
        /// <summary>⭐ Air Ops slice 6a (AW-2, DESIGN_Air_Operations §7a) — the A-10's GAU-8 30 mm HEI: the library's <c>"30mm HE"</c> warhead
        /// (an area burst against men and soft vehicles).</summary>
        public const int TkbGau8Hei = 6023;
        /// <summary>⭐ Air Ops 6a (AW-2) — the GAU-8's armour-piercing round: the library's nearest penetrator, <c>"30mm APFSDS"</c>.</summary>
        public const int TkbGau8Api = 6024;
        /// <summary>⭐ Air Ops 6a (AW-4) — a Hydra-70-class UNGUIDED 70 mm rocket with an HE warhead (the library's <c>"70mm rocket HE"</c>,
        /// public M151 figures): fast and flat, scattered by its pod's dispersion.</summary>
        public const int TkbHydra70Rocket = 6025;
        /// <summary>⭐ Indirect fire IF-1 (I7, IF-A; DESIGN_Indirect_Fire §4) — the 60 mm mortar's HE bomb (the library's <c>"60mm mortar HE"</c>, BY
        /// NAME like the 81 mm), with its charges.</summary>
        public const int Tkb60mmMortarHe = 6026;
        /// <summary>⭐ IF-1 (I7) — the 120 mm mortar's HE bomb (library <c>"120mm mortar HE"</c>, by name), with its charges.</summary>
        public const int Tkb120mmMortarHe = 6027;
        /// <summary>⭐ IF-1 (I7) — the 105 mm howitzer's HE shell (library <c>"105mm howitzer HE"</c>, by name), with its charges.</summary>
        public const int Tkb105mmHowitzerHe = 6028;
        /// <summary>⭐ IF-1 (I7) — the 155 mm howitzer's HE shell (library <c>"155mm howitzer HE"</c>, by name), with its charges.</summary>
        public const int Tkb155mmHowitzerHe = 6029;
        /// <summary>⭐ <c>CE-2187</c> (DESIGN_Missiles_And_Ammo §3c, Weapon Systems §5c) — a Stinger-class MANPADS missile: an IR seeker
        /// (cone, flare rejection), air targets only, a proximity-fused fragmentation warhead (the library's <c>"Stinger warhead"</c>).</summary>
        public const int TkbStingerMissile = 6030;
        /// <summary>⭐ <c>CE-2187</c> — an Igla-class MANPADS missile: slower, a smaller warhead, an older seeker (more easily decoyed).</summary>
        public const int TkbIglaMissile = 6031;
        /// <summary>⭐ <c>CE-2190</c> (Weapon Systems §5c) — the ZU-23-2's 23 mm HE-I (the library's <c>"23mm HEI"</c>): no proximity fuze.</summary>
        public const int Tkb23mmHei = 6032;
        /// <summary>⭐ <c>CE-2190</c> — the ZU-23-2's 23 mm API (the library's <c>"23mm API"</c>).</summary>
        public const int Tkb23mmApi = 6033;
        /// <summary>⭐ <c>CE-2188</c> / <c>CE-1111</c> (BS-1-DESIGN §5.4c) — an aircraft's IR decoy FLARE: an expendable (DIS 8.2.2), one
        /// round of the dispenser mount's loadout; it fools an <c>InfraRed</c> seeker.</summary>
        public const int TkbFlare = 6034;
        /// <summary>⭐ <c>CE-2188</c> / <c>CE-1111</c> — a CHAFF bundle: an expendable (DIS 8.2.1); it fools a <c>Radar</c> seeker.</summary>
        public const int TkbChaff = 6035;
        /// <summary>⭐ <c>CE-3223</c> (civilians B-5, CV-9, R-3013) — a 40 mm BATON round (a less-lethal launcher's): a blunt hit that knocks
        /// a man down.</summary>
        public const int TkbBatonRound = 6036;
        /// <summary>⭐ <c>CE-3223</c> — a STUN grenade (thrown, time fuze): stuns everyone its flash-bang reaches, no fragments.</summary>
        public const int TkbStunGrenade = 6037;
        /// <summary>⭐ <c>CE-3223</c> — a thrown STONE (a rioter's): a blunt hit.</summary>
        public const int TkbStone = 6038;
        /// <summary>⭐ <c>CE-3219</c> part 3 (civilians B-5, CV-9) — a TEAR-GAS grenade (thrown, time fuze): leaves an irritant cloud that
        /// drifts on the wind (<c>AreaEffectCloud</c>, docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b).</summary>
        public const int TkbTearGasGrenade = 6039;
        /// <summary>⭐ <c>CE-3219</c> part 3 — a 40 mm TEAR-GAS canister (a less-lethal launcher's, impact): a larger irritant cloud.</summary>
        public const int TkbTearGasCanister = 6040;
        /// <summary>⭐ <c>CE-3219</c> part 3 — a SMOKE grenade (thrown, time fuze): a cloud that blocks sight and hurts nobody.</summary>
        public const int TkbSmokeGrenade = 6041;
        /// <summary>⭐ <c>CE-3231</c> (civilians B-9, AW-4; docs/DESIGN_Civilians_And_Crowd_Control.md §7.12 PI-3) — the soldier's PISTOL
        /// round, 9×19 ball: 18 per hit, 2 mm (a vest stops it).</summary>
        public const int TkbPistol9mm = 6042;
        public const string Pistol9mmName = "9x19 ball";
        /// <summary>⭐ <c>CE-3231</c> — the 9 mm round's own numbers (the pistol mount states the same, LR-1).</summary>
        public const float Pistol9mmPenetrationMm = 2f, Pistol9mmDamage = 18f;
        /// <summary>⭐ <c>CE-3233</c> (civilians B-11b, AW-12; §7.13 ST-8) — an EXPLOSIVE CHARGE (a suicide vest, an IED, a car bomb's load): 8 kg
        /// and its shrapnel; its warhead is the reference library's entry of the same name (one formula for blast and fragments).</summary>
        public const int TkbExplosiveCharge = 6043;
        public const string ExplosiveChargeName = "8 kg demolition charge";
        /// <summary>⭐⭐ <c>CE-3247</c> (civilians B-17, TC-1…TC-5, R-3016; docs/DESIGN_Civilians_And_Crowd_Control.md §7.17) — a THROWING HATCHET: a
        /// <c>Kinetic</c> round on the throw's arc (the stone's path), struck by the first body on its line; it lies where it lands and is
        /// picked up again. ⛔ No throwing knife: a knife is melee (R-3016).</summary>
        public const int TkbThrowingHatchet = 6044;
        /// <summary>⭐ <c>CE-3247</c> — a thrown SPEAR (a javelin — not the missile).</summary>
        public const int TkbThrowingSpear = 6045;
        /// <summary>⭐ <c>CE-3247</c> — a THROWING STAR.</summary>
        public const int TkbThrowingStar = 6046;
        /// <summary>⭐ <c>CE-7025</c> (City Battle §5, Indirect Fire IF-5) — the mortars' SMOKE bombs (60 / 81 / 120 mm): no blast, a screen where
        /// they land (an <c>AreaEffectCloud</c>, as the smoke grenade's, larger and longer), the HE bomb's charges. ⛔ Permanent wire values.</summary>
        public const int Tkb60mmMortarSmoke = 6047, Tkb81mmMortarSmoke = 6048, Tkb120mmMortarSmoke = 6049;
        /// <summary>⭐ <c>CE-4617</c> (B-2, RS-3; docs/designs/air-attack/DESIGN_Radar_SAM.md) — the RADAR SAM vehicle's missile: a radar seeker
        /// (wide cone, chaff only in its end-game), air targets only, a proximity-fused fragmentation warhead (the library's
        /// <c>"Radar SAM warhead"</c>). ⚠ The ids note named 6047 — taken by the mortar smoke on every lane (CE-7025) — so 6050. ⛔ Permanent wire value.</summary>
        public const int TkbRadarSamMissile = 6050;
        /// <summary>⭐ CE-4624 (minefields §3a, MR-17) — the mines' bursts: anti-personnel, anti-tank, the line charge (registered in MS-T1 / MS-T4). ⛔ Permanent wire values.</summary>
        public const int TkbMineAntiPersonnel = 6051, TkbMineAntiTank = 6052, TkbLineCharge = 6053;
        public const string MineAntiPersonnelName = "anti-personnel mine", MineAntiTankName = "anti-tank mine", LineChargeName = "line charge";
        /// <summary>⭐ CE-4624 (MS-T1) — an anti-tank mine's burst against the BELLY: penetration (mm RHA) and damage of its direct hit on the hull's bottom (starter values, tune with the armour's <c>ArmorBottom</c>).</summary>
        public const float AntiTankMinePenetrationMm = 120f, AntiTankMineDamage = 250f;
        /// <summary>⭐⭐ <c>CE-10000</c> (air lane, AC-6 / AC-8; docs/designs/air-attack/DESIGN_Air_Combat.md §5b, §7) — the air-to-air missiles and the
        /// fighter guns: AIM-9X class (IR), AIM-120 class (radar), R-73 class (IR), R-77 class (radar), the M61's 20 mm HEI, the GSh-30-1's 30 mm HEI.
        /// A motor (boost then coast), a g limit that falls with speed², a 0.4 s steering lag — dodgeable by drag and a timely break. ⛔ Permanent wire values.</summary>
        public const int TkbAim9x = 6060, TkbAim120 = 6061, TkbR73 = 6062, TkbR77 = 6063, TkbM61Hei = 6064, TkbGsh30Hei = 6065;
        public const string Aim9xName = "AIM-9X class missile", Aim120Name = "AIM-120 class missile", R73Name = "R-73 class missile",
                            R77Name = "R-77 class missile", M61HeiName = "M61 20mm HEI", Gsh30HeiName = "GSh-30-1 30mm HEI";
        /// <summary>⭐ <c>CE-10000</c> — the library entries the air-to-air rounds take their numbers from.</summary>
        public const string IrAamLibraryName = "IR AAM warhead", RadarAamLibraryName = "radar AAM warhead", M61HeiLibraryName = "20mm HEI";
        /// <summary>⭐ <c>CE-10000</c> (§5b, RV-11) — the AAMs' proximity fuze reach (m): IR 8, radar 12.</summary>
        public const float IrAamFuzeM = 8f, RadarAamFuzeM = 12f;
        /// <summary>⭐ CE-4624 — the mines' blast INJURY radii (m): an AP mine 5, an AT mine 12, a line-charge burst 15 (starter values).</summary>
        public const float MineApInjuryRadiusM = 5f, MineAtInjuryRadiusM = 12f, LineChargeInjuryRadiusM = 15f;
        public const string Mortar60mmSmokeName = "60mm mortar smoke", Mortar81mmSmokeName = "81mm mortar smoke", Mortar120mmSmokeName = "120mm mortar smoke";
        /// <summary>⭐⭐ <c>CE-4649</c> (bows, docs/designs/weapons/DESIGN_Bows_And_Crossbows.md BW-2…BW-6, BW-9, BW-12; R-4289) — an ARROW (6066) and a crossbow BOLT (6067): a
        /// <c>Kinetic</c> round on the arc (the hatchet's <c>Indirect</c> path, launched on the LOW solution), SILENT (<c>WarheadDto.Silent</c>, R-3100), STICKING where it
        /// stops (<c>MunitionVisualDto.Sticks</c>) and lying as a hand item for <see cref="ArrowLiesSeconds"/>. ⛔ Permanent wire values.</summary>
        public const int TkbArrow = 6066, TkbCrossbowBolt = 6067;
        /// <summary>⭐ <c>CE-4670</c> (VA-S5) — a vehicle's smoke DISCHARGER grenade (6068 free on every lane, <c>2026-11-19</c>).</summary>
        public const int TkbVehicleSmokeGrenade = 6068;
        public const string VehicleSmokeGrenadeName = "vehicle smoke grenade";
        /// <summary>⭐ <c>CE-4635</c> FL-1 (R-3111; DESIGN_Flame_Weapons F-6) — a flamethrower's thickened FUEL (6069 free on every lane, <c>2026-11-19</c>): an
        /// incendiary jet <see cref="FlameReachM"/> long, 6° wide (half-angle), full intensity; what it lights burns 60 s. ⛔ A permanent wire value.</summary>
        public const int TkbFlameFuel = 6069;
        public const string FlameFuelName = "flamethrower fuel";
        /// <summary>The man-portable jet's reach (m) — LPO-50 / M2 class (20–70 m).</summary>
        public const float FlameReachM = 40f;
        /// <summary>⭐ <c>CE-3486</c> FL-2 (DESIGN_Flame_Weapons F-6, F-11) — a flame TANK's fuel (6070 free on every lane, <c>2026-11-19</c>): the same
        /// jet thrown <see cref="TankFlameReachM"/> by a pump, a little narrower; what it lights burns 60 s. ⛔ A permanent wire value.</summary>
        public const int TkbTankFlameFuel = 6070;
        public const string TankFlameFuelName = "flame tank fuel";
        /// <summary>⭐ CE-3486 — how far a flame tank's jet reaches (m).</summary>
        public const float TankFlameReachM = 60f;
        /// <summary>⭐ <c>CE-3487</c> FL-3 (DESIGN_Flame_Weapons F-5, §7b) — the Mk 77 FIREBOMB (napalm; 6071 free on every lane, <c>2026-11-19</c>): a free-fall
        /// incendiary canister that lays its fire in an ellipse <see cref="NapalmLengthM"/> × <see cref="NapalmWidthM"/> along the flight line, burning
        /// <see cref="NapalmBurnSeconds"/>, under a smoke cloud. No blast, no fragments. ⛔ A permanent wire value.</summary>
        public const int TkbMk77Firebomb = 6071;
        /// <summary>⭐ <c>CE-4634</c> D-1 (DESIGN_Dragon DR-4) — a DRAGON's FIRE: its breath as the flame's fuel (6072 free on every lane, <c>2026-11-19</c>) — a jet
        /// <see cref="DragonFireReachM"/> long, wider than a pump's (9°), burning what it lights 60 s. ⛔ A permanent wire value.</summary>
        public const int TkbDragonFire = 6072;
        public const string DragonFireName = "dragon fire";
        /// <summary>SD-S4b (DESIGN_Simulated_Devices sec 3.13b D-97) - the 9M14 MALYUTKA (AT-3 Sagger): a wire-guided MCLOS anti-tank missile (<c>GuidanceKind.Manual</c>, ~115 m/s, ~26 s). Permanent wire value.</summary>
        public const int TkbMalyutkaMissile = 6073;
        public const string MalyutkaName = "9M14 Malyutka";
        /// <summary>SD-S6b (DESIGN_Simulated_Devices sec 3.13d D-118) - the GBU-12 Paveway II 500 lb laser-guided bomb: Mk-82 warhead + laser seeker (PRF 1688, cone 30 deg, 2 g). Permanent wire value.</summary>
        public const int TkbGbu12Bomb = 6074;
        public const string Gbu12Name = "GBU-12 Paveway II";
        /// <summary>SD-S4d (DESIGN_Simulated_Devices sec 3.13g D-176) - a Spike-LR class fire-and-forget ATGM with a wire data link (<c>GuidanceLink.Wire</c>): accepts Guide switches and retargeting in flight. Permanent wire value.</summary>
        public const int TkbSpikeMissile = 6075;
        public const string SpikeName = "Spike-LR missile";
        /// <summary>⭐ CE-4634 — how far a dragon's breath reaches (m).</summary>
        public const float DragonFireReachM = 50f;
        public const string Mk77Name = "Mk-77 firebomb";
        public const float NapalmLengthM = 80f, NapalmWidthM = 25f, NapalmBurnSeconds = 300f;
        public const string ArrowName = "arrow", CrossbowBoltName = "crossbow bolt";
        /// <summary>⭐ CE-4649 (BW-6, §5) — a bow arrow's penetration (mm RHA: a soft vest and a helmet stop it) and damage (0.45 of a soldier's 100 health), a bolt's 6 mm / 0.55;
        /// how long a stuck round lies (BW-4).</summary>
        public const float ArrowPenetrationMm = 4f, ArrowDamage = 45f, BoltPenetrationMm = 6f, BoltDamage = 55f, ArrowLiesSeconds = 600f;
        public const string ThrowingHatchetName = "throwing hatchet", ThrowingSpearName = "throwing spear", ThrowingStarName = "throwing star";
        /// <summary>⭐ <c>CE-3247</c> (TC-2) — their numbers: damage per hit (starter values) and a small penetration (body armour stops them),
        /// and how long one lies where it landed.</summary>
        public const float ThrowingHatchetDamage = 35f, ThrowingSpearDamage = 45f, ThrowingStarDamage = 8f, ThrownBladePenetrationMm = 1.5f,
                           ThrownBladeLiesSeconds = 300f;

        public const string BatonRoundName = "40mm baton round", StunGrenadeName = "stun grenade", StoneName = "thrown stone";
        public const string TearGasGrenadeName = "tear gas grenade", TearGasCanisterName = "40mm tear gas canister", SmokeGrenadeName = "smoke grenade";

        public const string Mortar60mmHeName = "60mm mortar HE", Mortar120mmHeName = "120mm mortar HE",
                            Howitzer105HeName = "105mm howitzer HE", Howitzer155HeName = "155mm howitzer HE";

        /// <summary>
        /// ⭐ IF-1 (I7, IF-B) — the CHARGES, vacuum-equivalent: <c>v = √(g · R_max)</c> per charge (m/s), from public maximum ranges per charge
        /// (rounded): the M224 60 mm (≈ 0.42 / 1.0 / 1.75 / 2.6 / 3.49 km), the M252 81 mm (1.0 / 2.2 / 3.4 / 4.5 / 5.6 km), the M120 120 mm
        /// (1.5 / 3.0 / 4.5 / 5.9 / 7.2 km), the M119 105 mm (3.5 / 4.5 / 5.5 / 6.8 / 8.0 / 9.8 / 11.5 km) and the M109 155 mm
        /// (4.0 / 5.5 / 7.0 / 9.0 / 11.0 / 13.0 / 15.5 / 18.1 km). ⚠ Range per charge is approximate — tuning starts here.
        /// </summary>
        public static System.Collections.Generic.List<float> ChargesFor(params float[] maxRangesKm)
        {
            var speeds = new System.Collections.Generic.List<float>(maxRangesKm.Length);
            foreach (float km in maxRangesKm) speeds.Add(MathF.Round(MathF.Sqrt(9.81f * km * 1000f), 1));
            return speeds;
        }

        public static readonly float[] Mortar60RangesKm = { 0.42f, 1.0f, 1.75f, 2.6f, 3.49f };
        public static readonly float[] Mortar81RangesKm = { 1.0f, 2.2f, 3.4f, 4.5f, 5.6f };
        public static readonly float[] Mortar120RangesKm = { 1.5f, 3.0f, 4.5f, 5.9f, 7.2f };
        public static readonly float[] Howitzer105RangesKm = { 3.5f, 4.5f, 5.5f, 6.8f, 8.0f, 9.8f, 11.5f };
        public static readonly float[] Howitzer155RangesKm = { 4.0f, 5.5f, 7.0f, 9.0f, 11.0f, 13.0f, 15.5f, 18.1f };

        public const string Pg7vlName = "PG-7VL rocket", Pg7vrName = "PG-7VR rocket", LawName = "M72 LAW rocket", NlawName = "NLAW missile",
                            JavelinName = "Javelin missile", KornetName = "Kornet missile", FpvWarheadName = "FPV warhead",
                            TankHeatMpName = "120mm HEAT-MP round", TankHeFragName = "tank HE-FRAG round", HmgApName = "12.7mm AP round",
                            Ball762Name = "7.62x51 ball", Tracer762Name = "7.62x51 tracer", Mk82Name = "Mk-82 bomb",
                            Gau8HeiName = "GAU-8 30mm HEI", Gau8ApiName = "GAU-8 30mm API", Hydra70Name = "Hydra-70 HE rocket",
                            StingerName = "Stinger missile", IglaName = "Igla missile", Zu23HeiName = "ZU-23 23mm HE-I", Zu23ApiName = "ZU-23 23mm API",
                            FlareName = "IR decoy flare", ChaffName = "chaff bundle", RadarSamName = "radar SAM missile";

        /// <summary>⭐ <c>CE-2187</c> / <c>CE-2190</c> — the library entries the air-defence rounds take their numbers from.</summary>
        public const string StingerLibraryName = "Stinger warhead", IglaLibraryName = "Igla warhead",
                            Zu23HeiLibraryName = "23mm HEI", Zu23ApiLibraryName = "23mm API", RadarSamLibraryName = "Radar SAM warhead";

        /// <summary>⭐ <c>CE-2187</c> (§3c, AD2) — the SAMs' proximity fuze reach (m).</summary>
        public const float SamProximityFuzeM = 4f;

        /// <summary>⭐ Air Ops 6a — the reference-library entries the air weapons' rounds take their numbers from (the template's own names
        /// match no entry, so nothing is picked up by name — LR-1).</summary>
        public const string Gau8HeiLibraryName = "30mm HE", Gau8ApiLibraryName = "30mm APFSDS", Hydra70LibraryName = "70mm rocket HE";

        /// <summary>⭐ M5 — the reference-library entries the new warheads are copied from (the nearest real one; the template's numbers win).</summary>
        public const string TankHeatLibraryName = "120mm HEAT", TankHeLibraryName = "125mm HE-frag";

        /// <summary>Registers the munition types. ⚠ Once per database (<c>TkbDatabase.Register</c> throws on a duplicate).</summary>
        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));
            // ⭐⭐ CE-3213 (R-3011) — every round carries its FULL SISO DIS munition type, cited beside it from SISO-REF-010 v37 (2026-05-25,
            //   the XML the opendis7 generator ships): kind.domain.country.category.subcategory.specific. A round the catalog NAMES
            //   exactly gets its specific; a generic one stops at its calibre; a field the enumeration does not give stays 0 (a
            //   wildcard) — ⛔ never invented. ⚠ The coarse domains of 2026-10-08 were WRONG (anti-armour coded 9, the SAMs 2): SISO's
            //   munition domain is 1 anti-air · 2 anti-armour · 8 anti-personnel · 9 battlefield support.
            Register(tkb, M67GrenadeName, TkbM67Grenade, Dis(9, Usa, 2, 85, 1));                 // "Grenade, Hand / Fragmentation M67"
            Register(tkb, Mortar81mmHeName, Tkb81mmMortarHe, Dis(9, Usa, 2, 8),                   // "81 mm" (battlefield support)
                     charges: ChargesFor(Mortar81RangesKm));   // ⭐ IF-1 (I7) — charges only (no pen/damage: the MortarTeam 2005 reads nothing new)
            // ⭐ LR-1 — DIS kind 2 (munition), domain 9 anti-armour / 8 anti-personnel, category 2 ballistic / 1 guided
            Register(tkb, Ball556Name, Tkb556Ball, Dis(8, Usa, 2, 1, 4), g7Bc: 0.151f);   // ⭐ SD-S7 R-2 — G7 0.151: the BRL value for SS109 / M855                         // "5.56 mm / 5.56 x 45"
            Register(tkb, Tracer556Name, Tkb556Tracer, Dis(8, Usa, 2, 1));                        // "5.56 mm"
            // ⭐ CE-3231 (B-9, §7.12 PI-3) — the pistol round: anti-personnel, ballistic; its calibre fields stay 0 (R-3011: never invented)
            Register(tkb, Pistol9mmName, TkbPistol9mm, Dis(8, Usa, 2), penetrationMm: Pistol9mmPenetrationMm, damage: Pistol9mmDamage);
            // ⭐ CE-3233 (B-11b, §7.13 ST-8) — the charge: anti-personnel, its numbers the library's by name (calibre fields 0, R-3011)
            Register(tkb, ExplosiveChargeName, TkbExplosiveCharge, Dis(9, 0, 2));   // no entry: a demolition charge — battlefield support, no calibre
            Register(tkb, Apds25Name, Tkb25mmApdsT, Dis(2, Usa, 2, 3, 2));                        // "25 mm / M791 APDS-T" (the Bradley's)
            Register(tkb, Apfsds120Name, Tkb120mmApfsds, Dis(2, Usa, 2, 13));                     // "120 mm"
            Register(tkb, Apfsds125Name, Tkb125mmApfsds, Dis(2, Russia, 2, 11));                  // "125 mm"
            // ⭐ M5 — the TOW and the RPG gain their flight (§5): the TOW a command-guided 280 m/s for 15 s (it flew at the 1875 m/s the
            //   NED builder derives from its range), the PG-7V an unguided 300 m/s (its mount's own muzzle speed) for 4.5 s (self-destruct).
            //   Their penetration and damage stay on the mounts (LR-1: every mount states its own).
            Register(tkb, TowName, TkbTowMissile, Dis(2, Usa, 1, 1, 3), ShapedChargeOf(TowLibraryName),   // "BGM-71 TOW / BGM-71D TOW 2"
                     missile: new MissileDto { Guidance = GuidanceKind.Command, SpeedMps = 280f, MaxFlightSeconds = 15f, MinRangeM = 65f,
                                               TargetDomain = TargetDomain.Ground });   // ⭐ CE-2187 (AD1) — the ATGMs: ground targets only
            Register(tkb, Rpg7Name, TkbRpg7Rocket, Dis(2, Russia, 2, 8), ShapedChargeOf(Rpg7LibraryName),   // "85 mm" (the PG-7V's warhead)
                     missile: Rocket(300f, 4.5f));

            // ⭐ M5 — the §5 table: name, id, DIS (domain 9 anti-armour / 8 anti-personnel, category 1 guided / 2 ballistic), warhead,
            //   penetration (mm RHA), damage, flight.
            Register(tkb, Pg7vlName, TkbPg7vlRocket, Dis(2, Russia, 2, 27, 1), ShapedChargeOf(Rpg7LibraryName), 500f, 450f, Rocket(300f, 4.5f));   // "93 mm / PG-7VL HEAT"
            Register(tkb, Pg7vrName, TkbPg7vrRocket, Dis(2, Russia, 2, 23, 5), ShapedChargeOf(Rpg7LibraryName, tandem: true), 650f, 500f, Rocket(280f, 4.5f));   // "105 mm / PG-7VR HEAT Tandem"
            Register(tkb, LawName, TkbLawRocket, Dis(2, Usa, 2, 5), ShapedChargeOf(Rpg7LibraryName), 300f, 350f, Rocket(145f, 3f));   // "66 mm 72 LAW"
            Register(tkb, NlawName, TkbNlawMissile, Dis(2, Sweden, 1, 2), ShapedChargeOf(Rpg7LibraryName), 500f, 900f,   // "NLAW/MBT-LAW"
                     new MissileDto { Guidance = GuidanceKind.FireAndForget, SpeedMps = 200f, MaxFlightSeconds = 5f, MinRangeM = 20f, TargetDomain = TargetDomain.Ground,
                                      Overfly = true, OverflyHeightM = 1f });   // ⭐ CE-3198 — the overfly top attack (§3b)
            Register(tkb, JavelinName, TkbJavelinMissile, Dis(2, Usa, 1, 8), ShapedChargeOf(TowLibraryName, tandem: true), 760f, 1500f,   // "Javelin"
                     new MissileDto { Guidance = GuidanceKind.FireAndForget, SpeedMps = 140f, MaxFlightSeconds = 20f, MinRangeM = 65f, TargetDomain = TargetDomain.Ground,
                                      TopAttack = true, TopAttackMinRangeM = 150f, CruiseAltitudeM = 150f, DiveAngleDeg = 60f,
                                      // ⭐ CE-2222 — a missile, not a 30 °/s airframe: at 120 °/s and a 45° climb the profile FITS from its own
                                      //   150 m (apex ~48 m at 200 m); at the engine's 30 °/s it fitted only beyond ~610 m, so every closer shot flew direct
                                      TurnRateDegPerSec = 120f, ClimbAngleDeg = 45f });
            Register(tkb, KornetName, TkbKornetMissile, Dis(2, Russia, 1, 15), ShapedChargeOf(TowLibraryName, tandem: true), 1100f, 2000f,   // "AT-14"
                     new MissileDto { Guidance = GuidanceKind.Command, SpeedMps = 300f, MaxFlightSeconds = 20f, MinRangeM = 100f, TargetDomain = TargetDomain.Ground });
            Register(tkb, MalyutkaName, TkbMalyutkaMissile, Dis(2, Russia, 1, 4), ShapedChargeOf(Rpg7LibraryName), 400f, 1000f,   // "AT-3 Sagger / 9M14 Malyutka" (SD-S4b D-97)
                     new MissileDto { Guidance = GuidanceKind.Manual, SpeedMps = 115f, MaxFlightSeconds = 26f, MinRangeM = 100f, TargetDomain = TargetDomain.Ground });
            Register(tkb, SpikeName, TkbSpikeMissile, Dis(2, Usa, 1, 9), ShapedChargeOf(TowLibraryName, tandem: true), 800f, 1500f,   // SD-S4d (D-176): linked fire-and-forget ATGM
                     new MissileDto { Guidance = GuidanceKind.FireAndForget, Link = GuidanceLink.Wire, SpeedMps = 140f, MaxFlightSeconds = 25f,
                                      MinRangeM = 100f, TargetDomain = TargetDomain.Ground, SeekerConeDeg = 40f });
            Register(tkb, FpvWarheadName, TkbFpvWarhead, Dis(2, 0, 1), ShapedChargeOf(Rpg7LibraryName), 400f, 450f);   // no entry: anti-armour, guided
            Register(tkb, TankHeatMpName, TkbTankHeatMp, Dis(2, Usa, 2, 13, 6), ShapedChargeOf(TankHeatLibraryName), 600f, 1200f);   // "120 mm / M830A1 HEAT-MP-T"
            Register(tkb, TankHeFragName, TkbTankHeFrag, Dis(9, 0, 2), LibraryWarhead(TankHeLibraryName), 50f, 600f);   // no calibre named: battlefield support, ballistic
            Register(tkb, HmgApName, TkbHmgAp, Dis(8, Usa, 2, 5), null, 25f, 60f);               // "12.7 mm"
            Register(tkb, Ball762Name, Tkb762Ball, Dis(8, Usa, 2, 2), g7Bc: 0.200f);      // ⭐ SD-S7 R-2 — G7 0.200: an M80-class 147 gr ball                            // "7.62 mm"
            Register(tkb, Tracer762Name, Tkb762Tracer, Dis(8, Usa, 2, 2));                        // "7.62 mm"
            // ⭐ Air Ops slice 4 — a free-fall bomb: indirect + area from the library (falls under gravity, bursts where it lands)
            Register(tkb, Mk82Name, TkbMk82Bomb, Dis(9, Usa, 2, 73),                                // "Mk-82" (ballistic)
                     LibraryWarhead(Mk82Name), 50f, 1200f);   // CE-3201: the library's own bomb entry (indirect, 94 kg)
            // SD-S6b (DESIGN_Simulated_Devices sec 3.13d D-118) - GBU-12 Paveway II: Mk-82 warhead + laser seeker (1688, cone 30 deg, 2 g)
            Register(tkb, Gbu12Name, TkbGbu12Bomb, Dis(9, Usa, 1, 1),
                     LibraryWarhead(Mk82Name), 50f, 1200f,
                     new MissileDto { Guidance = GuidanceKind.Laser, LaserCode = 1688, SeekerConeDeg = 30f, MaxG = 2f, MaxFlightSeconds = 60f, TargetDomain = TargetDomain.Ground });
            // ⭐ CE-3487 FL-3 — the napalm firebomb: falls like the Mk 82 (indirect), bursts into the ellipse of fire (NapalmSystem) under a smoke cloud
            Register(tkb, Mk77Name, TkbMk77Firebomb, Dis(9, Usa, 2),
                     new WarheadDto { Kind = WarheadKind.Incendiary, Indirect = true, AreaLengthM = NapalmLengthM, AreaWidthM = NapalmWidthM,
                                      BurnSeconds = NapalmBurnSeconds, FlameIntensity = 1f, CloudRadiusM = 30f, CloudHeightM = 12f });
            // ⭐ Air Ops 6a (AW-2, AW-4) — the air weapons' rounds: every number from the library entry (its generic pair: penetration
            //   and damage; its generated warhead); the rocket's flight is its own (700 m/s, self-destruct after 6 s, ~4 km).
            Register(tkb, Gau8HeiName, TkbGau8Hei, Dis(2, Usa, 2, 4),     // "30 mm" (SISO lists only the PGU-14 / PGU-13 belts, not each round)
                     LibraryWarhead(Gau8HeiLibraryName), LibraryPenetration(Gau8HeiLibraryName), LibraryDamage(Gau8HeiLibraryName));
            Register(tkb, Gau8ApiName, TkbGau8Api, Dis(2, Usa, 2, 4),     // "30 mm"
                     null, LibraryPenetration(Gau8ApiLibraryName), LibraryDamage(Gau8ApiLibraryName));
            Register(tkb, Hydra70Name, TkbHydra70Rocket, Dis(9, Usa, 2, 21),   // "Hydra 70 Rocket System (70 mm, 2.75 in)"
                     LibraryWarhead(Hydra70LibraryName), LibraryPenetration(Hydra70LibraryName), LibraryDamage(Hydra70LibraryName),
                     Rocket(700f, 6f));
            // ⭐ IF-1 (I7, IF-A) — the indirect rounds: warheads BY NAME from the library (like the 81 mm), their charges on the generic profile
            Register(tkb, Mortar60mmHeName, Tkb60mmMortarHe, Dis(9, Usa, 2, 5), charges: ChargesFor(Mortar60RangesKm));            // "60 mm"
            Register(tkb, Mortar120mmHeName, Tkb120mmMortarHe, Dis(9, Usa, 2, 11), charges: ChargesFor(Mortar120RangesKm));       // "120 mm"
            Register(tkb, Howitzer105HeName, Tkb105mmHowitzerHe, Dis(9, Usa, 2, 10), charges: ChargesFor(Howitzer105RangesKm));   // "105 mm"
            Register(tkb, Howitzer155HeName, Tkb155mmHowitzerHe, Dis(9, Usa, 2, 14), charges: ChargesFor(Howitzer155RangesKm));   // "155 mm"

            // ⭐⭐ CE-2187 (DESIGN_Missiles_And_Ammo §3c, AD1/AD2) — the MANPADS: an IR seeker, AIR targets only, a proximity-fused
            //   fragmentation warhead (the library's, its fuze switched to proximity). Public figures, rounded: Stinger Mach ~2.2, 8 km
            //   flight, 200 m minimum; Igla ~570 m/s, 500 m minimum, an older seeker (more easily decoyed). The cone and rejections are
            //   starter values — tuning starts here.
            Register(tkb, StingerName, TkbStingerMissile, Dis(1, Usa, 1, 15), ProximityFused(StingerLibraryName), 0f, LibraryDamage(StingerLibraryName),   // "Stinger" (anti-air)
                     new MissileDto { Guidance = GuidanceKind.InfraRed, SpeedMps = 700f, MaxFlightSeconds = 12f, MinRangeM = 200f,
                                      TargetDomain = TargetDomain.Air, SeekerConeDeg = 20f, FlareRejection = 0.82f,
                                      BurnSeconds = 2f, MaxG = 25f, DragPerS = 60f, MinSpeedMps = 250f, SteerLagS = 0.4f });   // ⭐ CE-10002 (AC-6, §5b) — the motor · ⭐ R-10018 MaxG 20 → 25, flares rejected 0.6 → 0.82
            Register(tkb, IglaName, TkbIglaMissile, Dis(1, Russia, 1, 30), ProximityFused(IglaLibraryName), 0f, LibraryDamage(IglaLibraryName),   // "SA-18 Grouse (9M39)"
                     new MissileDto { Guidance = GuidanceKind.InfraRed, SpeedMps = 570f, MaxFlightSeconds = 14f, MinRangeM = 500f,
                                      TargetDomain = TargetDomain.Air, SeekerConeDeg = 20f, FlareRejection = 0.7f,
                                      BurnSeconds = 2f, MaxG = 23f, DragPerS = 60f, MinSpeedMps = 250f, SteerLagS = 0.4f });   // ⭐ CE-10002 (AC-6, §5b)
            // ⭐⭐ CE-4617 (B-2, RS-3, RV-6 / RV-7) — the radar SAM's missile: a short-range radar-guided round (an SA-8 / Tor class, rounded:
            //   ~800 m/s, 0.5–8 km, 15 kg-class fragmentation warhead). The seeker cone is WIDE (60°) so a crossing jet's lead (~21° at
            //   250 / 700 m/s) stays inside it; it flies 18 s (8 km at 800 m/s with margin); chaff is rejected 9 in 10, and only in the
            //   end-game (CountermeasureSystem.InChaffEndGame). Starter values — lane decisions L-7…L-9.
            Register(tkb, RadarSamName, TkbRadarSamMissile, Dis(1, Russia, 1, 0), ProximityFused(RadarSamLibraryName), 0f, LibraryDamage(RadarSamLibraryName),
                     new MissileDto { Guidance = GuidanceKind.Radar, SpeedMps = 800f, MaxFlightSeconds = 18f, MinRangeM = 500f,
                                      TargetDomain = TargetDomain.Air, SeekerConeDeg = 60f, ChaffRejection = 0.9f,
                                      MinTargetRcsM2 = 0.03f,   // ⭐ RS-8 — refuses an FPV (0.01 m²), takes a recon drone (0.05)
                                      BurnSeconds = 4f, MaxG = 38f, DragPerS = 40f, MinSpeedMps = 300f, SteerLagS = 0.4f });   // ⭐ CE-10002 (AC-6, §5b) · ⭐ R-10018 MaxG 30 → 38
            // ⭐ CE-2190 (Weapon Systems §5c, AD5) — the ZU-23-2's rounds: plain (no proximity fuze), AT2's lead aims them
            Register(tkb, Zu23HeiName, Tkb23mmHei, Dis(1, Russia, 2, 3, 5),   // "23 mm / 23 mm ZSU AAA HEI OFZ" (the ZU-23's 23×152 round)
                     LibraryWarhead(Zu23HeiLibraryName), LibraryPenetration(Zu23HeiLibraryName), LibraryDamage(Zu23HeiLibraryName));
            Register(tkb, Zu23ApiName, Tkb23mmApi, Dis(1, Russia, 2, 3),      // "23 mm"
                     null, LibraryPenetration(Zu23ApiLibraryName), LibraryDamage(Zu23ApiLibraryName));

            // ⭐⭐ CE-2188 / CE-1111 (BS-1-DESIGN §5.4c) — the EXPENDABLES a dispenser mount carries: DIS kind 8 (expendable), domain 2
            //   (air), category 2 flare / 1 chaff — the kind decides which seeker each fools (Munitions.DecoyOf). A flare burns ~5 s and
            //   falls; chaff blooms and hangs longer, sinking slowly. Starter values — tuning starts here.
            // ⭐ CE-3213 — SISO-REF-010 v37: kind 8 (Expendable), domain 2 (Air), category 2 "Flare" / 1 "Chaff" (enumeration 25); a generic
            //   decoy names no country or type ⇒ 0.
            // ⭐⭐ CE-10000 (air lane, AC-6 / AC-8; DESIGN_Air_Combat §5b) — the air-to-air missiles: public figures, rounded (the design's table). The
            //   motor: SpeedMps is the BURN-OUT speed reached over BurnSeconds from the launcher's speed, then DragPerS is lost (more while turning);
            //   the g available = MaxG·(v / SpeedMps)²; the steering follows the lead through SteerLagS; below MinSpeedMps the round is Defeated.
            Register(tkb, Aim9xName, TkbAim9x, Dis(1, Usa, 1, 1), AamFused(IrAamLibraryName, IrAamFuzeM), 0f, LibraryDamage(IrAamLibraryName),
                     IrAam(seekerConeDeg: 90f, flareRejection: 0.82f));
            Register(tkb, Aim120Name, TkbAim120, Dis(1, Usa, 1, 2), AamFused(RadarAamLibraryName, RadarAamFuzeM), 0f, LibraryDamage(RadarAamLibraryName),
                     RadarAam(chaffRejection: 0.9f));
            Register(tkb, R73Name, TkbR73, Dis(1, Russia, 1, 2), AamFused(IrAamLibraryName, IrAamFuzeM), 0f, LibraryDamage(IrAamLibraryName),
                     IrAam(seekerConeDeg: 90f, flareRejection: 0.82f));
            Register(tkb, R77Name, TkbR77, Dis(1, Russia, 1, 3), AamFused(RadarAamLibraryName, RadarAamFuzeM), 0f, LibraryDamage(RadarAamLibraryName),
                     RadarAam(chaffRejection: 0.9f));
            // ⭐ CE-10000 (AC-8) — the fighter guns' rounds: plain HEI (no proximity fuze), led by the gun lead (the target's acceleration included)
            Register(tkb, M61HeiName, TkbM61Hei, Dis(2, Usa, 2, 3),     // "20 mm"
                     LibraryWarhead(M61HeiLibraryName), LibraryPenetration(M61HeiLibraryName), LibraryDamage(M61HeiLibraryName));
            Register(tkb, Gsh30HeiName, TkbGsh30Hei, Dis(2, Russia, 2, 4),   // "30 mm"
                     LibraryWarhead(Gau8HeiLibraryName), LibraryPenetration(Gau8HeiLibraryName), LibraryDamage(Gau8HeiLibraryName));

            Register(tkb, FlareName, TkbFlare, new DISEntityType { Kind = 8, Domain = 2, Category = 2 },
                     expendable: new ExpendableDto { LifeSeconds = 5f, SinkMps = 8f });
            Register(tkb, ChaffName, TkbChaff, new DISEntityType { Kind = 8, Domain = 2, Category = 1 },
                     expendable: new ExpendableDto { LifeSeconds = 8f, SinkMps = 2f });
            // ⭐⭐ CE-3223 (civilians B-5, CV-9, R-3013; docs/DESIGN_Civilians_And_Crowd_Control.md §7.5) — the NON-LETHAL rounds and the
            //   rioter's stone. Their WarheadDto names the effect (CE-3219's HitEffect, stored by the Health owner); none has fragments,
            //   and no name matches an explosive reference entry (the resolver's by-name fallback). Starter values — tuning starts here.
            //   DIS kind 2 (munition), domain 8 (anti-personnel), category 2 (ballistic); a generic round names no country ⇒ 0.
            Register(tkb, BatonRoundName, TkbBatonRound, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Blunt, EffectSeconds = 4f }, damage: 5f);
            // ⭐ CE-4624 (minefields §3a, MS-T1, MR-17) — the mines' bursts, their blast from the library by name: an anti-personnel mine a small frag blast at the foot (no direct
            //   hit), an anti-tank mine a large blast whose direct hit lands on the hull's BOTTOM (the trigger sends it travelling UP), the line charge (MS-T4) a big one.
            //   ⭐ Each with its OWN warhead (behaviors' mf-at-vs-vehicle finding: with none, the blast radii came from a default that hurt a man 35 m off an AT burst).
            //   Starter values: an AP mine (~0.1–0.2 kg) maims at the foot; an AT mine (~7.5 kg, directed up into the belly) kills within a few metres; the line charge's
            //   bursts are its 8 m strip's.
            //   ⭐ CE-2446 — and the blast law's DAMAGE (the reference library's one value): with radii alone the damage inside them was 0, so an AP mine under a man hurt nobody.
            float blast = Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.BlastLethalDamage;
            Register(tkb, MineAntiPersonnelName, TkbMineAntiPersonnel, Dis(8, 0, 2),
                     new WarheadDto { Kind = WarheadKind.HighExplosive, BlastLethalRadiusM = 1f, BlastInjuryRadiusM = MineApInjuryRadiusM, BlastLethalDamage = blast });
            Register(tkb, MineAntiTankName, TkbMineAntiTank, Dis(2, 0, 2),
                     new WarheadDto { Kind = WarheadKind.HighExplosive, BlastLethalRadiusM = 3f, BlastInjuryRadiusM = MineAtInjuryRadiusM, BlastLethalDamage = blast },
                     penetrationMm: AntiTankMinePenetrationMm, damage: AntiTankMineDamage);
            Register(tkb, LineChargeName, TkbLineCharge, Dis(9, 0, 2),
                     new WarheadDto { Kind = WarheadKind.HighExplosive, BlastLethalRadiusM = 4f, BlastInjuryRadiusM = LineChargeInjuryRadiusM, BlastLethalDamage = blast });
            Register(tkb, StunGrenadeName, TkbStunGrenade, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Stun, BlastLethalRadiusM = 0.5f, BlastInjuryRadiusM = 8f, EffectSeconds = 8f,
                                      Fuze = FuzeKind.Time, FuzeDelayS = 1.5f, Indirect = true });   // ⭐ CE-3230 (B-8, AW-7) — thrown on the arc
            Register(tkb, StoneName, TkbStone, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Blunt, EffectSeconds = 2f, Indirect = true }, damage: 3f);   // ⭐ CE-3230 — a stone arcs
            // ⭐⭐ CE-3247 (B-17, TC-1/TC-2) — the thrown blades: KINETIC rounds on the stone's arc (a direct hit, no burst), each a hand item
            Register(tkb, ThrowingHatchetName, TkbThrowingHatchet, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Kinetic, Indirect = true }, penetrationMm: ThrownBladePenetrationMm, damage: ThrowingHatchetDamage);
            Register(tkb, ThrowingSpearName, TkbThrowingSpear, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Kinetic, Indirect = true }, penetrationMm: ThrownBladePenetrationMm, damage: ThrowingSpearDamage);
            // ⭐⭐ CE-4649 (bows BW-2, BW-4, BW-6, BW-9) — the arrow and the bolt: the hatchet's arc path, silent, sticking
            Register(tkb, ArrowName, TkbArrow, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Kinetic, Indirect = true, Silent = true }, penetrationMm: ArrowPenetrationMm, damage: ArrowDamage);
            Register(tkb, CrossbowBoltName, TkbCrossbowBolt, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Kinetic, Indirect = true, Silent = true }, penetrationMm: BoltPenetrationMm, damage: BoltDamage);
            Register(tkb, ThrowingStarName, TkbThrowingStar, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Kinetic, Indirect = true }, penetrationMm: ThrownBladePenetrationMm, damage: ThrowingStarDamage);
            // ⭐⭐ CE-3219 part 3 (§7.3b) — the CLOUD rounds: no blast, no fragments; the warhead's Cloud* fields make AreaEffectSystem ask
            //   for an AreaEffectCloud where it bursts. A CS grenade's cloud ≈ 6 m across the first minute (public M7A3 figures, rounded);
            //   a smoke grenade's screen ≈ 8 m for about a minute (M18). Starter values — tuning starts here.
            Register(tkb, TearGasGrenadeName, TkbTearGasGrenade, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Irritant, EffectSeconds = 2f, CloudRadiusM = 6f, CloudHeightM = 3f, CloudSeconds = 60f,
                                      Fuze = FuzeKind.Time, FuzeDelayS = 1.5f });
            Register(tkb, TearGasCanisterName, TkbTearGasCanister, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Irritant, EffectSeconds = 2f, CloudRadiusM = 8f, CloudHeightM = 3f, CloudSeconds = 90f });
            // ⭐ CE-4670 (VA-S5, VA-9) — the discharger's grenade: a SCREENING round (red phosphorus class) — it blocks the thermal sight too (CE-4662,
            //   TD-12), a larger, taller cloud than the hand signal smoke, burst a moment after it leaves the tube (starter values)
            Register(tkb, VehicleSmokeGrenadeName, TkbVehicleSmokeGrenade, new DISEntityType { Kind = 2, Domain = 9, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 10f, CloudHeightM = 6f, CloudSeconds = 60f,
                                      Fuze = FuzeKind.Time, FuzeDelayS = 1.5f, Indirect = true, SmokeBlocksInfrared = true });
            // ⭐ CE-4635 FL-1 — the flamethrower's fuel: no round flies (FireProcessingSystem); FlameJets reads this jet off the burst record
            Register(tkb, FlameFuelName, TkbFlameFuel, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = FlameReachM, FlameHalfAngleDeg = 6f, FlameIntensity = 1f, BurnSeconds = 60f });
            // ⭐ CE-3486 FL-2 — the flame tank's fuel
            Register(tkb, TankFlameFuelName, TkbTankFlameFuel, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = TankFlameReachM, FlameHalfAngleDeg = 5f, FlameIntensity = 1f, BurnSeconds = 60f });
            // ⭐ CE-4634 D-1 — a dragon's breath (the fun pack's carrier of the shared flame, DESIGN_Flame_Weapons F-11)
            Register(tkb, DragonFireName, TkbDragonFire, new DISEntityType { Kind = 2, Domain = 8, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Incendiary, FlameRangeM = DragonFireReachM, FlameHalfAngleDeg = 9f, FlameIntensity = 1f, BurnSeconds = 60f });
            Register(tkb, SmokeGrenadeName, TkbSmokeGrenade, new DISEntityType { Kind = 2, Domain = 9, Category = 2 },
                     new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 8f, CloudHeightM = 4f, CloudSeconds = 75f,
                                      Fuze = FuzeKind.Time, FuzeDelayS = 1.5f, Indirect = true });   // ⭐ CE-2278 — thrown on the arc (as the stun grenade, CE-3230)
            // ⭐ CE-4662 (TD-12) — the mortar bombs are phosphorus screens and block infrared too (starter); the hand grenade is a signal
            //   smoke that blocks only the eye.
            // ⭐ CE-7025 (IF-5) — the mortar smoke bombs: a screen ≈ 15 / 20 / 25 m across for 90 s where each lands (starter values; an M302-
            //   class 81 mm WP/RP screen is of that order). Impact-fused, indirect, the HE bomb's charges; DIS battlefield support, its calibre.
            Register(tkb, Mortar60mmSmokeName, Tkb60mmMortarSmoke, Dis(9, Usa, 2, 5),
                     new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 15f, CloudHeightM = 6f, CloudSeconds = 90f, Indirect = true, SmokeBlocksInfrared = true },
                     charges: ChargesFor(Mortar60RangesKm));
            Register(tkb, Mortar81mmSmokeName, Tkb81mmMortarSmoke, Dis(9, Usa, 2, 8),
                     new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 20f, CloudHeightM = 8f, CloudSeconds = 90f, Indirect = true, SmokeBlocksInfrared = true },
                     charges: ChargesFor(Mortar81RangesKm));
            Register(tkb, Mortar120mmSmokeName, Tkb120mmMortarSmoke, Dis(9, Usa, 2, 11),
                     new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 25f, CloudHeightM = 10f, CloudSeconds = 90f, Indirect = true, SmokeBlocksInfrared = true },
                     charges: ChargesFor(Mortar120RangesKm));
        }

        // ⭐ CE-3213 — the SISO-REF-010 countries the munition codes use (enumeration 29, Country).
        private const ushort Usa = 225, Russia = 222, Sweden = 205;

        /// <summary>⭐ <c>CE-3213</c> — a munition's DIS type (kind 2): domain (1 anti-air · 2 anti-armour · 8 anti-personnel · 9 battlefield
        /// support), country, category (1 guided · 2 ballistic), subcategory and specific, as SISO-REF-010 v37 enumerates them.</summary>
        private static DISEntityType Dis(byte domain, ushort country, byte category, byte subcategory = 0, byte specific = 0)
            => new() { Kind = 2, Domain = domain, Country = country, Category = category, Subcategory = subcategory, Specific = specific };

        /// <summary>⭐ <c>CE-2187</c> — the library's warhead for <paramref name="libraryName"/>, its fuze a proximity fuze of
        /// <see cref="SamProximityFuzeM"/>.</summary>
        /// <summary>⭐ <c>CE-10000</c> — an air-to-air missile's proximity-fused warhead with its own fuze reach.</summary>
        private static WarheadDto? AamFused(string libraryName, float fuzeM)
            => LibraryWarhead(libraryName) is { } w ? w with { Fuze = FuzeKind.Proximity, ProximityFuzeM = fuzeM } : null;

        /// <summary>⭐ <c>CE-10000</c> (§5b) — the IR air-to-air missile's flight: 850 m/s after a 5 s burn, 40 g, −40 m/s per s coasting, defeated below 300.</summary>
        private static MissileDto IrAam(float seekerConeDeg, float flareRejection) => new()
        {
            Guidance = GuidanceKind.InfraRed, SpeedMps = 850f, MaxFlightSeconds = 25f, MinRangeM = 300f, TargetDomain = TargetDomain.Air,
            SeekerConeDeg = seekerConeDeg, FlareRejection = flareRejection,
            BurnSeconds = 5f, MaxG = 50f, DragPerS = 40f, MinSpeedMps = 300f, SteerLagS = 0.4f,   // ⭐ R-10018 MaxG 40 → 50, flares rejected 0.6 → 0.82
        };

        /// <summary>⭐ <c>CE-10000</c> (§5b) — the radar air-to-air missile's flight: 1 100 m/s after an 8 s burn, 35 g, −30 m/s per s coasting, defeated below 350.</summary>
        private static MissileDto RadarAam(float chaffRejection) => new()
        {
            Guidance = GuidanceKind.Radar, SpeedMps = 1100f, MaxFlightSeconds = 30f, MinRangeM = 500f, TargetDomain = TargetDomain.Air,
            SeekerConeDeg = 60f, ChaffRejection = chaffRejection,
            BurnSeconds = 8f, MaxG = 44f, DragPerS = 30f, MinSpeedMps = 350f, SteerLagS = 0.4f,   // ⭐ R-10018 MaxG 35 → 44
        };

        private static WarheadDto? ProximityFused(string libraryName)
            => LibraryWarhead(libraryName) is { } w ? w with { Fuze = FuzeKind.Proximity, ProximityFuzeM = SamProximityFuzeM } : null;

        /// <summary>⭐ M5 — an unguided rocket's flight: its speed and how long until it self-destructs.</summary>
        private static MissileDto Rocket(float speed, float seconds)
            => new() { Guidance = GuidanceKind.Unguided, SpeedMps = speed, MaxFlightSeconds = seconds };

        /// <summary>⭐ M3 — the reference-library entries the RPG and TOW warheads are copied from.</summary>
        public const string Rpg7LibraryName = "PG-7V HEAT", TowLibraryName = "TOW-2 HEAT";

        /// <summary>⭐ M3 — the library's generated warhead for <paramref name="libraryName"/>, as a template's own (a shaped charge).</summary>
        private static WarheadDto? ShapedChargeOf(string libraryName, bool tandem = false)
            => LibraryWarhead(libraryName) is { } w ? w with { Kind = WarheadKind.ShapedCharge, Tandem = tandem } : null;

        /// <summary>⭐ M5 — the library's generated warhead for <paramref name="libraryName"/>, as is (an HE round keeps its kind).</summary>
        private static WarheadDto? LibraryWarhead(string libraryName)
            => Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.TryGetAmmo(libraryName, out var r) && r.Warhead != null ? r.Warhead.Dto : null;

        /// <summary>⭐ Air Ops 6a — the library entry's generic penetration (mm RHA) and damage, so a round's numbers have one source.</summary>
        public static float LibraryPenetration(string libraryName)
            => Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.TryGetAmmo(libraryName, out var r) ? r.Generic.PenetrationMm : 0f;

        /// <inheritdoc cref="LibraryPenetration"/>
        public static float LibraryDamage(string libraryName)
            => Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.TryGetAmmo(libraryName, out var r) ? r.Generic.Damage : 0f;

        private static void Register(ITkbDatabase tkb, string name, int type, DISEntityType dis, WarheadDto? warhead = null,
                                     float penetrationMm = 0f, float damage = 0f, MissileDto? missile = null,
                                     System.Collections.Generic.List<float>? charges = null, ExpendableDto? expendable = null, float g7Bc = 0f)
        {
            var t = new TkbTemplate(name, type) { DisType = dis };
            t.AddDescriptor(new TkbMasterDto { CustomName = name, DisType = dis.ToString(), HideFromPalette = true });
            if (BuiltInLooks.TryGetValue(type, out var look)) t.AddDescriptor(look);   // ⭐ P1 — how its round looks
            if (HandItems.TryGetValue(type, out var hand)) t.AddDescriptor(hand);       // ⭐ CE-3235 — a hand may pick a lying one up
            if (warhead != null) t.AddDescriptor(warhead);
            // ⭐ M5 — the round's own numbers (generic: from any weapon), what CombatTkb.RoundOf reads for a loadout's other rounds
            if (penetrationMm > 0f || damage > 0f || charges != null || g7Bc > 0f)
                t.AddDescriptor(new AmmoWeaponBallisticsDto { WeaponGuid = 0, PenetrationMm = penetrationMm, Damage = damage,
                                                              ChargeSpeedsMps = charges ?? new(),   // ⭐ IF-1 (I7) — the charges
                                                              G7Bc = g7Bc });                      // ⭐ SD-S7 R-2 — a human-aimed round's drag
            if (missile != null) t.AddDescriptor(missile);
            if (expendable != null) t.AddDescriptor(expendable);   // ⭐ CE-2188 (§5.4c) — a flare / chaff: its decoy's life and sink
            // ⭐ CE-2186 (W2, R-2020) — what one round costs, relative: the weapon brain picks the CHEAPEST round that is enough
            if (Costs.TryGetValue(type, out float cost)) t.AddDescriptor(new MunitionCostDto { RelativeCost = cost });
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐ <c>CE-2186</c> (W2, R-2020; docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md §2c) — each built-in munition's RELATIVE
        /// cost: tiers by class, ordered by public unit prices and compressed (a rifle round 1, a guided missile or a bomb in the hundreds)
        /// — only the ORDER matters to <c>AmmoChoice.Best</c>, which picks the cheapest round that is enough.
        /// </summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<long, float> Costs =
            new System.Collections.Generic.Dictionary<long, float>
            {
                [Tkb556Ball] = 1, [Tkb556Tracer] = 1, [Tkb762Ball] = 1, [Tkb762Tracer] = 1,     // small arms
                [TkbPistol9mm] = 1,                                                              // ⭐ CE-3231 — the pistol's
                [TkbExplosiveCharge] = 50,                                                       // ⭐ CE-3233 — the charge
                [TkbHmgAp] = 3,                                                                  // heavy MG
                [TkbM67Grenade] = 5,                                                             // hand grenade
                [TkbGau8Hei] = 10, [TkbGau8Api] = 10, [Tkb25mmApdsT] = 20,                        // autocannon
                [TkbRpg7Rocket] = 30, [TkbLawRocket] = 30, [TkbPg7vlRocket] = 40, [TkbPg7vrRocket] = 60,   // unguided rockets
                [Tkb60mmMortarHe] = 30, [Tkb81mmMortarHe] = 50, [TkbTankHeFrag] = 60, [Tkb120mmMortarHe] = 80,
                [Tkb105mmHowitzerHe] = 80, [TkbTankHeatMp] = 80, [Tkb120mmApfsds] = 100, [Tkb125mmApfsds] = 100,
                [Tkb155mmHowitzerHe] = 100,                                                      // shells
                [TkbFpvWarhead] = 50, [TkbHydra70Rocket] = 100, [TkbTowMissile] = 300, [TkbNlawMissile] = 300,
                [TkbKornetMissile] = 300, [TkbMk82Bomb] = 300, [TkbMk77Firebomb] = 300, [TkbJavelinMissile] = 500,         // guided / air
                [Tkb23mmHei] = 15, [Tkb23mmApi] = 15,                                            // ⭐ CE-2190 — the ZU-23's rounds
                [TkbIglaMissile] = 400, [TkbStingerMissile] = 600,                               // ⭐ CE-2187 — the MANPADS
                [TkbRadarSamMissile] = 800,                                                      // ⭐ CE-4617 — the radar SAM's missile
                [TkbAim9x] = 700, [TkbR73] = 650, [TkbAim120] = 1000, [TkbR77] = 950,              // ⭐ CE-10000 — the air-to-air missiles
                [TkbM61Hei] = 8, [TkbGsh30Hei] = 10,                                               // ⭐ CE-10000 — the fighter guns' rounds
                [TkbMineAntiPersonnel] = 10, [TkbMineAntiTank] = 60, [TkbLineCharge] = 400,           // ⭐ CE-4624 — the mines and the line charge (rule order: a mine a few small-arms rounds' worth, a charge in the hundreds)
                [TkbFlare] = 2, [TkbChaff] = 2,                                                  // ⭐ CE-2188 — expendables (never chosen to hurt)
                [TkbStone] = 0.1f, [TkbBatonRound] = 2, [TkbStunGrenade] = 5,                    // ⭐ CE-3223 — non-lethal (CV-9)
                [TkbTearGasGrenade] = 5, [TkbTearGasCanister] = 4, [TkbSmokeGrenade] = 4,        // ⭐ CE-3219 part 3 — the cloud rounds
                [TkbVehicleSmokeGrenade] = 6,                                                    // ⭐ CE-4670 — the discharger's
                [TkbFlameFuel] = 1,
                [TkbDragonFire] = 1,                                                             // ⭐ CE-4634 — one breath shot of a dragon
                [TkbTankFlameFuel] = 1,                                                          // ⭐ CE-3486 — one fuel shot of the flame tank                                                              // ⭐ CE-4635 — one fuel shot (a tenth of a second of flame)
                [Tkb60mmMortarSmoke] = 25, [Tkb81mmMortarSmoke] = 40, [Tkb120mmMortarSmoke] = 60, // ⭐ CE-7025 — the smoke bombs
                [TkbThrowingHatchet] = 1, [TkbThrowingSpear] = 1, [TkbThrowingStar] = 0.5f,      // ⭐ CE-3247 — the thrown blades
                [TkbArrow] = 1, [TkbCrossbowBolt] = 1.5f,                                         // ⭐ CE-4649 — the bow's and the crossbow's rounds
                [TkbMalyutkaMissile] = 200,                                                       // SD-S4b - 9M14 Malyutka MCLOS ATGM
                [TkbGbu12Bomb] = 450,                                                             // SD-S6b - GBU-12 Paveway II laser-guided bomb
                [TkbSpikeMissile] = 550,                                                          // SD-S4d - Spike-LR linked ATGM
            };

        /// <summary>
        /// ⭐ <c>CE-3235</c> (B-13, AW-8 / AW-9; docs/DESIGN_Civilians_And_Crowd_Control.md §7.10 PU-1/PU-2) — the built-in munitions a HAND
        /// may pick up where they lie: the thrown ones and the canister. A stone lies 60 s (AW-8); the others lie until their fuze (or, the
        /// canister, until it bursts — B-14 makes it vent).
        /// </summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<long, HandItemDto> HandItems =
            new System.Collections.Generic.Dictionary<long, HandItemDto>
            {
                [TkbStone] = new() { LiesSeconds = 60f },
                [TkbM67Grenade] = new(), [TkbStunGrenade] = new(), [TkbTearGasGrenade] = new(), [TkbTearGasCanister] = new(), [TkbSmokeGrenade] = new(),
                // ⭐ CE-3247 (TC-2) — a thrown blade lies where it landed and is picked up again
                [TkbThrowingHatchet] = new() { LiesSeconds = ThrownBladeLiesSeconds }, [TkbThrowingSpear] = new() { LiesSeconds = ThrownBladeLiesSeconds },
                [TkbThrowingStar] = new() { LiesSeconds = ThrownBladeLiesSeconds },
                // ⭐ CE-4649 (BW-4) — a stuck arrow lies 600 s
                [TkbArrow] = new() { LiesSeconds = ArrowLiesSeconds }, [TkbCrossbowBolt] = new() { LiesSeconds = ArrowLiesSeconds },
            };

        /// <summary>⭐ P1 (docs/DESIGN_Visual_Effects.md §8 PR-A) — how the built-in munitions' rounds look: the M67 a small olive
        /// grenade, the 81 mm a finned bomb.</summary>
        public static readonly System.Collections.Generic.IReadOnlyDictionary<long, MunitionVisualDto> BuiltInLooks =
            new System.Collections.Generic.Dictionary<long, MunitionVisualDto>
            {
                [TkbM67Grenade] = new() { Shape = MunitionShape.Grenade, Length = 0.11f, Diameter = 0.064f, ColorHex = "#4B5320" },
                [Tkb81mmMortarHe] = new() { Shape = MunitionShape.Bomb, Length = 0.5f, Diameter = 0.081f, ColorHex = "#5A5E3A" },
                // ⭐ LR-1 — the visible ones (R-271): tracers, the big gun rounds, the rocket and the missile. 5.56 ball has NO look.
                [Tkb556Tracer] = new() { Shape = MunitionShape.Bullet, Length = 0.023f, Diameter = 0.0057f, Tracer = true, TracerColorHex = "#FF6A30" },
                [Tkb25mmApdsT] = new() { Shape = MunitionShape.Shell, Length = 0.13f, Diameter = 0.025f, ColorHex = "#2F2F2F", Tracer = true, TracerColorHex = "#FF8A30" },
                [Tkb120mmApfsds] = new() { Shape = MunitionShape.Shell, Length = 0.68f, Diameter = 0.03f, ColorHex = "#3A3A3A", Tracer = true, TracerColorHex = "#FFB050" },
                [Tkb125mmApfsds] = new() { Shape = MunitionShape.Shell, Length = 0.57f, Diameter = 0.03f, ColorHex = "#3A3A3A", Tracer = true, TracerColorHex = "#FFB050" },
                [TkbTowMissile] = new() { Shape = MunitionShape.Missile, Length = 1.17f, Diameter = 0.152f, ColorHex = "#6B6E4A", SmokeTrail = true },
                [TkbRpg7Rocket] = new() { Shape = MunitionShape.Rocket, Length = 0.95f, Diameter = 0.085f, ColorHex = "#5C5A3E", SmokeTrail = true },
                // ⭐ M5 — the rockets, the missiles and the tank rounds are seen; the HMG's AP and the 7.62 ball are bullets (no look)
                [TkbPg7vlRocket] = new() { Shape = MunitionShape.Rocket, Length = 1.0f, Diameter = 0.093f, ColorHex = "#5C5A3E", SmokeTrail = true },
                [TkbPg7vrRocket] = new() { Shape = MunitionShape.Rocket, Length = 1.13f, Diameter = 0.105f, ColorHex = "#5C5A3E", SmokeTrail = true },
                [TkbLawRocket] = new() { Shape = MunitionShape.Rocket, Length = 0.5f, Diameter = 0.066f, ColorHex = "#4B5320", SmokeTrail = true },
                [TkbNlawMissile] = new() { Shape = MunitionShape.Missile, Length = 1.0f, Diameter = 0.15f, ColorHex = "#4B5320", SmokeTrail = true },
                [TkbJavelinMissile] = new() { Shape = MunitionShape.Missile, Length = 1.1f, Diameter = 0.127f, ColorHex = "#6B6E4A", SmokeTrail = true },
                [TkbKornetMissile] = new() { Shape = MunitionShape.Missile, Length = 1.2f, Diameter = 0.152f, ColorHex = "#5A5E3A", SmokeTrail = true },
                [TkbTankHeatMp] = new() { Shape = MunitionShape.Shell, Length = 0.98f, Diameter = 0.12f, ColorHex = "#3A3A3A", Tracer = true, TracerColorHex = "#FFB050" },
                [TkbTankHeFrag] = new() { Shape = MunitionShape.Shell, Length = 0.98f, Diameter = 0.12f, ColorHex = "#5A5E3A", Tracer = true, TracerColorHex = "#FFB050" },
                [Tkb762Tracer] = new() { Shape = MunitionShape.Bullet, Length = 0.033f, Diameter = 0.0078f, Tracer = true, TracerColorHex = "#FF6A30" },
                [TkbMk82Bomb] = new() { Shape = MunitionShape.Bomb, Length = 2.2f, Diameter = 0.27f, ColorHex = "#4B5320" },
                [TkbMk77Firebomb] = new() { Shape = MunitionShape.Bomb, Length = 3.0f, Diameter = 0.5f, ColorHex = "#8A8F86" },   // ⭐ CE-3487
                // ⭐ Air Ops 6a — the GAU-8's rounds trace (a gun run is seen); the Hydra is a rocket with a smoke trail
                [TkbGau8Hei] = new() { Shape = MunitionShape.Shell, Length = 0.29f, Diameter = 0.03f, ColorHex = "#5A5E3A", Tracer = true, TracerColorHex = "#FF8A30" },
                [TkbGau8Api] = new() { Shape = MunitionShape.Shell, Length = 0.29f, Diameter = 0.03f, ColorHex = "#2F2F2F", Tracer = true, TracerColorHex = "#FF8A30" },
                [TkbHydra70Rocket] = new() { Shape = MunitionShape.Rocket, Length = 1.4f, Diameter = 0.07f, ColorHex = "#6B6E4A", SmokeTrail = true },
                // ⭐ IF-1 (I7) — mortar bombs and shells in flight
                [Tkb60mmMortarHe] = new() { Shape = MunitionShape.Bomb, Length = 0.35f, Diameter = 0.06f, ColorHex = "#5A5E3A" },
                [Tkb120mmMortarHe] = new() { Shape = MunitionShape.Bomb, Length = 0.7f, Diameter = 0.12f, ColorHex = "#5A5E3A" },
                [Tkb105mmHowitzerHe] = new() { Shape = MunitionShape.Shell, Length = 0.5f, Diameter = 0.105f, ColorHex = "#5A5E3A" },
                [Tkb155mmHowitzerHe] = new() { Shape = MunitionShape.Shell, Length = 0.7f, Diameter = 0.155f, ColorHex = "#5A5E3A" },
                // ⭐ CE-2187 / CE-2190 — the MANPADS missiles trail smoke; the 23 mm traces
                [TkbStingerMissile] = new() { Shape = MunitionShape.Missile, Length = 1.52f, Diameter = 0.07f, ColorHex = "#6B6E4A", SmokeTrail = true },
                [TkbIglaMissile] = new() { Shape = MunitionShape.Missile, Length = 1.57f, Diameter = 0.072f, ColorHex = "#5A5E3A", SmokeTrail = true },
                // ⭐ CE-4617 (B-2, RV-15) → CE-4618 (ui U-2) — the radar SAM's missile: a slim 3 m body (a Tor-class 9M330: ~2.9 m × 0.23 m, drawn 0.17 for a slimmer read),
                //   nose, mid wings and tail fins (the Missile shape), light grey-green so it shows against sky and ground, smoke trail on
                [TkbRadarSamMissile] = new() { Shape = MunitionShape.Missile, Length = 3.0f, Diameter = 0.17f, ColorHex = "#C4C8B8", SmokeTrail = true },
                // ⭐ CE-4647 (AC-15 step 4, ui) — the air-to-air rounds' looks (replacing the air lane's placeholders; mockup air-combat-stores.svg): the public lengths, a slightly stout body so it reads at a few hundred metres
                //   (the layer also draws every round at least 10 px long), IR missiles grey (the rail's metal), radar missiles near-white (the stores' light colour); each trails smoke only while its motor burns (BurnSeconds, ProjectileLayer.TrailFactor).
                //   The guns' rounds trace: the M61's a yellow-orange streak, the GSh-30's a hotter red-orange one — so two jets' bursts are told apart.
                [TkbAim9x] = new() { Shape = MunitionShape.Missile, Length = 3.0f, Diameter = 0.16f, ColorHex = "#9AA3AE", SmokeTrail = true },
                [TkbAim120] = new() { Shape = MunitionShape.Missile, Length = 3.66f, Diameter = 0.2f, ColorHex = "#E6E8E2", SmokeTrail = true },
                [TkbR73] = new() { Shape = MunitionShape.Missile, Length = 2.9f, Diameter = 0.17f, ColorHex = "#8E968F", SmokeTrail = true },
                [TkbR77] = new() { Shape = MunitionShape.Missile, Length = 3.6f, Diameter = 0.22f, ColorHex = "#D8DAD2", SmokeTrail = true },
                [TkbM61Hei] = new() { Shape = MunitionShape.Shell, Length = 0.17f, Diameter = 0.02f, ColorHex = "#5A5E3A", Tracer = true, TracerColorHex = "#FFC040" },
                [TkbGsh30Hei] = new() { Shape = MunitionShape.Shell, Length = 0.29f, Diameter = 0.03f, ColorHex = "#5A5E3A", Tracer = true, TracerColorHex = "#FF5A30" },
                [Tkb23mmHei] = new() { Shape = MunitionShape.Shell, Length = 0.2f, Diameter = 0.023f, ColorHex = "#5A5E3A", Tracer = true, TracerColorHex = "#FF8A30" },
                [Tkb23mmApi] = new() { Shape = MunitionShape.Shell, Length = 0.2f, Diameter = 0.023f, ColorHex = "#2F2F2F", Tracer = true, TracerColorHex = "#FF8A30" },
                // ⭐ CE-3235 (B-13, §7.10 PU-3) — the hand items are SEEN (so a lying one replicates and a brain can pick it up): the grenade
                //   shape (a short, round-ended body) for each — a stone a grey lump, the canister a can
                [TkbStone] = new() { Shape = MunitionShape.Grenade, Length = 0.08f, Diameter = 0.07f, ColorHex = "#8A8580" },
                [TkbStunGrenade] = new() { Shape = MunitionShape.Grenade, Length = 0.13f, Diameter = 0.05f, ColorHex = "#2F2F2F" },
                [TkbTearGasGrenade] = new() { Shape = MunitionShape.Grenade, Length = 0.15f, Diameter = 0.065f, ColorHex = "#5A6B3A" },
                [TkbTearGasCanister] = new() { Shape = MunitionShape.Grenade, Length = 0.12f, Diameter = 0.04f, ColorHex = "#5A6B3A" },
                [TkbSmokeGrenade] = new() { Shape = MunitionShape.Grenade, Length = 0.15f, Diameter = 0.065f, ColorHex = "#7A7A7A" },
                [TkbVehicleSmokeGrenade] = new() { Shape = MunitionShape.Grenade, Length = 0.24f, Diameter = 0.076f, ColorHex = "#6B6F4E" },   // ⭐ CE-4670 — a 76 mm round
                // ⭐ CE-3247 (TC-3) — the thrown blades are drawn as blades (three appended shapes), in flight and lying
                [TkbThrowingHatchet] = new() { Shape = MunitionShape.Axe, Length = 0.4f, Diameter = 0.1f, ColorHex = "#6B5A45" },
                [TkbThrowingSpear] = new() { Shape = MunitionShape.Spear, Length = 1.6f, Diameter = 0.03f, ColorHex = "#7A6A50" },
                [TkbThrowingStar] = new() { Shape = MunitionShape.Star, Length = 0.1f, Diameter = 0.1f, ColorHex = "#9A9A9A" },
                // ⭐ CE-4649 (BW-3 data, BW-4) — an arrow 0.75 m × Ø 8 mm, a bolt 0.40 m × Ø 10 mm: both STICK (ui draws them fletched, and along their stuck rotation)
                [TkbArrow] = new() { Shape = MunitionShape.Arrow, Length = 0.75f, Diameter = 0.008f, ColorHex = "#8B7355", Sticks = true },
                [TkbCrossbowBolt] = new() { Shape = MunitionShape.Arrow, Length = 0.40f, Diameter = 0.010f, ColorHex = "#5A4A3A", Sticks = true, Bolt = true },
                [TkbMalyutkaMissile] = new() { Shape = MunitionShape.Missile, Length = 0.86f, Diameter = 0.125f, ColorHex = "#5A5E3A", SmokeTrail = true },
                [TkbGbu12Bomb] = new() { Shape = MunitionShape.Bomb, Length = 3.27f, Diameter = 0.27f, ColorHex = "#4B5320" },
                [TkbSpikeMissile] = new() { Shape = MunitionShape.Missile, Length = 1.2f, Diameter = 0.13f, ColorHex = "#6B6E4A", SmokeTrail = true },
            };

        /// <summary>⭐ LR-3 — one of the built-in munition types above (6001–6035), whether or not it has a look: a round, never a body.</summary>
        public static bool IsBuiltIn(long type) => type >= TkbM67Grenade && type <= TkbSpikeMissile;

        /// <summary>
        /// ⭐ CE-1238 (People Display U7a, R-1023) — is <paramref name="mount"/> a MORTAR: its category says so, or it names none and fires a
        /// bomb (the MortarTeam 2005's 81 mm — an aircraft bomb mount is category <c>Bomb</c>). The ONE rule the 3-D figure (what he holds)
        /// and the brain (he crouches beside it to fire) both read.
        /// </summary>
        public static bool IsMortar(ITkbDatabase? tkb, Fdp.Toolkit.Tkb.Domain.WeaponMountDto? mount)
            => mount != null && (mount.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Mortar
                                 || mount.Category == Fdp.Toolkit.Tkb.Domain.WeaponCategory.Unknown
                                    && VisualOf(tkb, unchecked((long)mount.AmmoGuid))?.Shape == MunitionShape.Bomb);

        /// <summary>⭐ P1 (§8 PR-A) — the look of a round of munition type <paramref name="ammo"/>: its TKB <see cref="MunitionVisualDto"/>,
        /// else the built-in one (a host with no TKB — the replay browser — still draws the built-ins), else null (no body: a bullet).</summary>
        public static MunitionVisualDto? VisualOf(ITkbDatabase? tkb, long ammo)
        {
            if (ammo == 0) return null;
            if (tkb != null && tkb.TryGetByType(ammo, out var t) && t?.GetDescriptor<MunitionVisualDto>() is { } v) return v;
            return BuiltInLooks.TryGetValue(ammo, out var b) ? b : null;
        }
    }
}
