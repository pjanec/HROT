namespace Hrot.Map.Common
{
    public static class TkbEntityTypes
    {
        // Ground Platforms
        public const long Tank_M1Abrams = 100;
        public const long IFV_Bradley = 101;
        public const long Truck_HMMWV = 102;
        public const long Tank_T72 = 103;
        /// <summary>⭐ M9 (DESIGN_Vehicle_Exposure_Cycle §6) — a pickup with a 12.7 mm HMG on a pintle: shoot and scoot.</summary>
        public const long Technical_Hmg = 104;
        /// <summary>⭐ M9 — a pickup with a command-guided ATGM: halts for the flight, then scoots.</summary>
        public const long Technical_Atgm = 105;
        /// <summary>⭐⭐ Weapon systems WS-4 (W-F; DESIGN_Weapon_Systems §5) — a bare Toyota pickup: a driver, a gunner, and one bed station
        /// (pintle) the gunner operates. 104 / 105 are this pickup with a weapon and a gunner in its seats (W-I, SeatPresets).</summary>
        public const long Pickup_Toyota = 106;
        /// <summary>⭐ IF-1 (I8, IF-G) — the 155 mm self-propelled howitzer (SelfPropelledArtillery 1.1.*.4), a vehicle with a brain.</summary>
        public const long Sph_M109 = 107;
        /// <summary>⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a) — the pickup (106) with a DShK in the bed and a rifleman at it.</summary>
        public const long Technical_Dshk = 108;
        /// <summary>⭐ ui handoff P1 — the pickup (106) with an M134 minigun in the bed and a rifleman at it.</summary>
        public const long Technical_Minigun = 109;
        /// <summary>⭐ <c>CE-2190</c> (DESIGN_Weapon_Systems §5c) — the pickup (106) with a ZU-23-2 in the bed and a rifleman at it.</summary>
        public const long Technical_Zu23 = 110;
        /// <summary>⭐ 2026-10-31 — the HMMWV (102) with NO crew: the M2 in its roof ring, the gunner and driver seats empty (a player takes them).</summary>
        public const long Truck_HMMWV_NoCrew = 111;
        /// <summary>⭐ Simulated devices S1e-1 (DESIGN_Simulated_Devices §3.2 D-1″) — the OBSERVER HMMWV: the no-crew HMMWV plus a COMMANDER seat (6) and the device
        /// STATION (7) it operates, which starts with a laser rangefinder (<see cref="Device_LaserRangefinder"/>). 120 measured free on every lane 2026-11-28.</summary>
        public const long Truck_HMMWV_Observer = 120;
        /// <summary>SD-S4c (devices sec 3.13f D-155) - the HMMWV with a REMOTE WEAPON STATION: the crewed HMMWV whose roof ring holds an uncrewed 7.62 mm MG (<see cref="WeaponSystem_RwsMg"/>) and whose
        /// gunner's own device station (6) holds the <see cref="Device_RwsConsole"/> that commands it. 121 measured free on every lane 2026-11-28.</summary>
        public const long Truck_HMMWV_Rws = 121;
        /// <summary>⭐ CE-4748 / CE-4749 (training stations §21 E-65, §20 E-59) — the CABIN HMMWV: the HMMWV's seats, its roof ring empty, a DRIVER DEVICE station (6) the Driver seat (5)
        /// operates and the LASER DESIGNATOR's station (7) the Gunner seat (3) operates; its brain drives from the driver device. 122 measured free 2026-11-29.</summary>
        public const long Truck_HMMWV_Cabin = 122;
        /// <summary>⭐ <c>CE-4827</c> (training stations §20a E-4798, fire-control FC-Q10, R-4313) — the FIRE-CONTROL CABIN HMMWV: the cabin's seats (<see cref="Truck_HMMWV_Cabin"/>, indices kept), the roof ring holding the uncrewed
        /// RWS MG (<see cref="WeaponSystem_RwsMg"/>) and the Gunner seat (3) operating the <see cref="Device_RwsConsole"/> at station 7 instead of the laser designator. 123 measured free on every lane 2026-12-05.
        /// ⛔ A permanent wire value: never reuse or renumber it.</summary>
        public const long Truck_HMMWV_CabinRws = 123;
        /// <summary>⭐ <c>CE-6006</c> (showcase world, DESIGN_City_Battle_Showcase §6 / D-6) — the BULLDOZER: a D9-class armoured engineering dozer, tracked, no weapon. ⛔ A permanent wire value: never reuse or renumber it.</summary>
        public const long Engineer_Bulldozer = 112;
        /// <summary>⭐ <c>CE-7014</c> (City Battle §11 R-2) — the HMMWV (102) carrying a DRONE JAMMER (a 400 m bubble, <c>JammerDto</c>): an enemy drone inside
        /// loses its link. ⛔ A permanent wire value: never reuse or renumber it.</summary>
        public const long Ew_DroneJammer = 113;
        /// <summary>⭐ <c>CE-4617</c> (B-2, RS-1; docs/designs/air-attack/DESIGN_Radar_SAM.md §2a) — the RADAR SAM vehicle: one wheeled truck carrying
        /// the search-and-track radar on a mast AND four ready missiles on its turret-0 launcher. One type — the side comes from the scenario's
        /// faction. DIS 1.1.*.28.1, class <c>"AirDefenceVehicle"</c>. ⛔ A permanent wire value: never reuse or renumber it.</summary>
        public const long AirDefence_RadarSam = 114;
        /// <summary>⭐ <c>CE-4621</c> (MC-1; docs/designs/vehicle-tactics/DESIGN_Motorcycle.md §2a) — the MOTORCYCLE: one type for soldiers, insurgents and
        /// civilian traffic (the side from the scenario's faction): seat 0 the rider (Driver), seat 1 the pillion — a FIRING seat (PF-1). DIS 1.1.*.80.1,
        /// class <c>"Motorcycle"</c>, SUMO class <c>motorcycle</c>. ⛔ A permanent wire value: never reuse or renumber it.</summary>
        public const long Motorcycle = 115;
        /// <summary>⭐ CE-4624 (docs/designs/minefields/DESIGN_Minefields.md §3a) — the MINE-CLEARING vehicle: an engineering tank with a plough / flail and a line-charge mount.
        /// DIS 1.1.*.9.2 (beside the bulldozer's 1.1.*.9.1), class <c>"MineClearer"</c>. ⛔ A permanent wire value. (Registered in MS-T4.)</summary>
        public const long Engineer_MineClearer = 116;
        /// <summary>⭐ CE-3486 (flame FL-2; docs/designs/weapons/DESIGN_Flame_Weapons.md F-11) — the FLAME TANK (the M67, the M48's flamethrower variant): a
        /// turret flamethrower in place of the gun, the coax and the smoke dischargers kept. DIS 1.1.225.1.20 (a tank; 20 HROT-local). ⛔ A permanent wire
        /// value (117 measured free on every lane 2026-11-19).</summary>
        public const long Tank_FlameM67 = 117;
        /// <summary>⭐ <c>CE-4693</c> (BL-S3; docs/designs/engineering/DESIGN_Bridge_Laying.md §12) — the ASSAULT BRIDGE LAYER: an M1-chassis bridge launcher (the M104 Wolverine's
        /// figures) carrying one assault span (8825). DIS 1.1.*.9.3 (beside the dozer 9.1 and the mine clearer 9.2), class <c>"AssaultBridgeLayer"</c>.
        /// ⛔ A permanent wire value (118 measured free on every lane 2026-11-25).</summary>
        public const long Engineer_AssaultBridgeLayer = 118;
        /// <summary>⭐ <c>CE-4693</c> (BL-S4) — the FLOATING-BRIDGE ENGINEER: a wheeled bridge transporter laying a floating span (8826) as long as its river.
        /// DIS 1.1.*.7.1 (a large wheeled utility vehicle), class <c>"FloatingBridgeEngineer"</c>. ⛔ A permanent wire value (119 measured free on every lane 2026-11-25).</summary>
        public const long Engineer_FloatingBridge = 119;

        // ⛔ PERMANENT WIRE VALUES. ⭐ CE-4623 AB-1 (docs/designs/animals/DESIGN_Animals.md §4a, R-4269) — the ANIMALS: 700…711 the species
        //   (TKB order = AnimalSpecies, the sound block's species index), 712 the domestic animal AREA. 700–799 measured free on every lane 2026-11-16.
        public const long Animal_Cattle = 700;
        public const long Animal_Sheep = 701;
        public const long Animal_HorseHerd = 702;
        public const long Animal_HorseRiding = 703;
        public const long Animal_HorseWar = 704;
        public const long Animal_Dog = 705;
        public const long Animal_Cat = 706;
        public const long Animal_BirdFlock = 707;
        public const long Animal_Bird = 708;
        public const long Animal_Hen = 709;
        public const long Animal_Pig = 710;
        public const long Animal_Goat = 711;
        public const long AnimalArea = 712;
        /// <summary>⭐ CE-4649 part C ④ (AN-20c) — the DUCK and its flock; 713/714 measured free on every lane 2026-11-17 (700–799 beyond 712).</summary>
        public const long Animal_Duck = 713, Animal_DuckFlock = 714;
        /// <summary>⭐ CE-4649 part D (AN-21a / AN-21f) — the RABBIT and the HUNTING DOG; 715/716 measured free on every lane 2026-11-17 by a whole-repo grep (origin/behaviors, ui, coordinator, terrain, backend), 713/714 re-checked.</summary>
        public const long Animal_Rabbit = 715, Animal_HuntingDog = 716;

        // ⭐⭐ Weapon systems WS-4 (600–699) — separable weapons, entities of their own (Gen.WeaponSystem, DIS 1.1.*.50).
        public const long WeaponSystem_M2Hmg = 600;
        public const long WeaponSystem_DshkHmg = 601;
        public const long WeaponSystem_M134Minigun = 602;
        public const long WeaponSystem_Javelin = 603;
        public const long WeaponSystem_Nlaw = 604;
        public const long WeaponSystem_Law = 605;
        public const long WeaponSystem_KornetTripod = 606;
        public const long WeaponSystem_TowTripod = 607;
        /// <summary>⭐ W-E — an AUTOMATIC remote weapon station: its own sensor and brain, it fights unmanned.</summary>
        public const long WeaponSystem_SentryGun = 608;
        /// <summary>⭐ Indirect fire IF-1 (I8, IF-G) — the tubes (class Mortar 1.1.*.10) and the towed howitzer (TowedArtillery 1.1.*.5).</summary>
        public const long WeaponSystem_Mortar60 = 609;
        public const long WeaponSystem_Mortar81 = 610;
        public const long WeaponSystem_Mortar120 = 611;
        public const long WeaponSystem_Howitzer105 = 612;
        /// <summary>⭐ <c>CE-2187</c> (§5c) — a Stinger-class MANPADS launcher (carried, fires carried).</summary>
        public const long WeaponSystem_Stinger = 613;
        /// <summary>⭐ <c>CE-2187</c> (§5c) — an Igla-class MANPADS launcher.</summary>
        public const long WeaponSystem_Igla = 614;
        /// <summary>⭐ <c>CE-2190</c> (§5c) — the ZU-23-2 twin 23 mm anti-aircraft gun (two-man, ground or a pintle).</summary>
        public const long WeaponSystem_Zu23 = 615;
        /// <summary>⭐ CE-3233 (civilians B-11, AW-6; docs/DESIGN_Civilians_And_Crowd_Control.md §7.13 ST-7) — a PICK-UP rifle: one man carries
        /// it in a carry station and fires it from his hands (the covert insurgent's, a dropped soldier's).</summary>
        public const long WeaponSystem_PickUpRifle = 616;
        /// <summary>⭐ CE-3233 (B-11, ST-7) — a PICK-UP pistol (it looks like one).</summary>
        public const long WeaponSystem_PickUpPistol = 617;
        /// <summary>⭐ CE-3233 (B-11b, AW-12; §7.13 ST-8) — an EXPLOSIVE CHARGE: worn in a hidden station, placed, or in a car's cargo
        /// station; never fired, only set off where it stands.</summary>
        public const long WeaponSystem_ExplosiveCharge = 618;
        /// <summary>SD-S4 (devices sec 3.13b D-98) - the TOW tripod with a SIGHT UNIT in a device station its Gunner seat operates: the trainee variant (the AI TOW stays 607, untouched).</summary>
        public const long WeaponSystem_TowTripodSight = 619;
        /// <summary>SD-S4c (devices sec 3.13f D-155) - the REMOTE WEAPON STATION's 7.62 mm MG: uncrewed (<c>NeedsOperator = false</c>), no sensor of its own (it never fights by itself), a pintle in a vehicle's ring;
        /// commanded by a console (<see cref="Device_RwsConsole"/>). 620 measured free on every lane 2026-11-28.</summary>
        public const long WeaponSystem_RwsMg = 620;
        /// <summary>SD-S4b (devices sec 3.13b D-97, sec 3.13f D-155) - the 9M14 MALYUTKA suitcase launcher: uncrewed (<c>NeedsOperator = false</c>), commanded by a <see cref="Device_MalyutkaBox"/> through <c>ControlledEntities</c> + <c>RemoteOperated</c>.</summary>
        public const long WeaponSystem_Malyutka = 621;
        /// <summary>SD-S4d (devices sec 3.13g D-176 / D-179) - a tripod ATGM launcher loaded with a linked fire-and-forget missile (<c>TkbSpikeMissile</c>, <c>GuidanceLink.Wire</c>) and a <see cref="Device_LockMissileUnit"/> in its device station.</summary>
        public const long WeaponSystem_LockLauncher = 622;
        /// <summary>SD-S4d (devices sec 3.13g D-176) - the twin tripod ATGM launcher loaded with an unlinked fire-and-forget missile (<c>TkbJavelinMissile</c>, <c>GuidanceLink.None</c>) and a <see cref="Device_LockMissileUnit"/>.</summary>
        public const long WeaponSystem_NoLinkLauncher = 623;
        /// <summary>SD-S4d (devices sec 3.13g D-178 rule 3) - the AutoView variant of <see cref="WeaponSystem_LockLauncher"/> starting with <see cref="Device_LockMissileUnitAutoView"/>.</summary>
        public const long WeaponSystem_LockLauncherAuto = 624;
        /// <summary>⭐ CE-3510 (training §22 RW-1, R-3122) - the M4A1 a trainee's RIFLE replica stands for: a carried weapon in his HANDS (seat 1), the pick-up rifle's
        /// pattern (616) with the M4A1's numbers; its 5.56 ball flies G7 0.151 (SD-S7 R-2). 625 measured free on every lane 2026-12-01.</summary>
        public const long WeaponSystem_M4A1 = 625;
        /// <summary>⭐ CE-3512 (training §22 RW-8, R-7) - the Glock 17 a trainee's PISTOL replica stands for: a carried weapon in his hands, 617's mount (9 mm, 360 m/s) with
        /// a 17-round magazine and ONE fire mode (semi). 626 measured free on every lane 2026-12-01.</summary>
        public const long WeaponSystem_Glock17 = 626;

        // ⭐⭐ Simulated devices S1e-1 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.1 R7-4) — DEVICES (640–659, measured free on every lane
        //   2026-11-28): items a trainee operates whose logic is a behaviour on their own brain (Gen.Device). ⛔ PERMANENT WIRE VALUES.
        /// <summary>⭐ S1e-1 — a hand-held LASER RANGEFINDER (7×, RANGE / MODE / MENU / SELECT): carried in a kit station or mounted in a device station.</summary>
        public const long Device_LaserRangefinder = 640;
        /// <summary>⭐ S1e-1 — BINOCULARS as a device (5× / 7× / 10×, ZOOM IN / ZOOM OUT) — the trainee's optic (D-75 replaced CE-1219's station binoculars).</summary>
        public const long Device_Binoculars = 641;
        /// <summary>⭐ SD-S2c (§3.13c D-110) — the drone GROUND STATION (hand-held kit device): POWER · ARM · TAKEOFF · LAND · RTH · CAM UP · CAM DOWN · ATTI (CE-2508) and four
        /// stick axes (Mode 2); it flies the drone its <c>ControlledEntities</c> slot 0 names.</summary>
        public const long Device_DroneStation = 642;
        /// <summary>⭐ SD-S5c (§3.13d D-113) — a LASER TARGET DESIGNATOR (hand-held kit device, 10×): POWER · LASE · CODE · RANGE; lases a coded band-2 beam for at
        /// most 60 s, then cools 30 s.</summary>
        public const long Device_LaserDesignator = 643;
        /// <summary>SD-S4 (sec 3.13b D-92 / D-172) - the launcher SIGHT UNIT (the TOW's TAS): the fire-control unit in its mounted one-weapon profile - POWER - ARM - FIRE - VIEW; the device
        /// station of <see cref="WeaponSystem_TowTripodSight"/>.</summary>
        public const long Device_AtgmSight = 644;
        /// <summary>SD-S4c (sec 3.13f D-154 / D-155 / D-157) - the RWS CONSOLE: the fire-control unit in its CONTROL-UNIT profile - POWER - ARM - FIRE - VIEW - SELECT - ZOOM, the MODE and RNG switches and the stick;
        /// the device station of <see cref="Truck_HMMWV_Rws"/>. 645 measured free on every lane 2026-11-28.</summary>
        public const long Device_RwsConsole = 645;
        /// <summary>SD-S4b (sec 3.13b D-97, sec 3.13f D-155) - the 9S415 MCLOS control box: POWER - ARM - FIRE - VIEW and two stick axes (YAW, PITCH), 8x sight, no self-test (<c>TestSeconds = 0</c>); commands <see cref="WeaponSystem_Malyutka"/>.</summary>
        public const long Device_MalyutkaBox = 646;
        /// <summary>SD-S4d (sec 3.13g D-172 - D-180, mockups 28 - 30) - the LOCK-ON MISSILE UNIT: POWER - ARM - FIRE - VIEW - SELECT - ZOOM - TRACK, the GUIDE switch (SEEKER / STICK) and two stick axes; requires a lock before launch.</summary>
        public const long Device_LockMissileUnit = 647;
        /// <summary>SD-S4d (sec 3.13g D-178 rule 3) - the AUTO-VIEW variant of <see cref="Device_LockMissileUnit"/> (<c>AutoView = true</c>): switches to the missile's view automatically at launch.</summary>
        public const long Device_LockMissileUnitAutoView = 648;
        /// <summary>⭐ CE-4748 (training stations §21 E-63) — the DRIVER DEVICE: steering, throttle, brake, clutch, the GEAR switch, ENGINE · LIGHTS · HORN; it drives the cabin
        /// vehicle it is mounted in. 650 measured free 2026-11-29 (stations TST-17 named 650–654 as placeholders for the training devices).</summary>
        public const long Device_DriverControls = 650;
        /// <summary>⭐ SD-S7 R-1 (CE-4783; devices §3.13g D-185) — the RIFLE device: a trainee's personal weapon aimed and fired by his own hands (the crosshair weapon mode, or a
        /// replica later). ⭐ 649 — free in the 640–659 device block (training E-3's "rifle 650" was stale: 650 is the driver device).</summary>
        public const long Device_Rifle = 649;
        /// <summary>⭐ CE-4810 G-4b (marksmanship §28 G4b-2) — the HEART-RATE BELT device (one Axis, one named output <c>HeartRate</c>; Real or Fake by its params). 651 measured free on every lane 2026-12-05 (origin/backend, ui, behaviors, coordinator).</summary>
        public const long Device_HeartRateBelt = 651;

        // Lifeforms
        public const long Infantry_Rifleman = 200;
        public const long Infantry_Officer = 201;
        /// <summary>⭐ <c>CE-2187</c> (§5c) — a rifleman carrying a Stinger (his carry station starts with 613).</summary>
        public const long Infantry_StingerGunner = 202;
        /// <summary>⭐ <c>CE-2187</c> (§5c) — a rifleman carrying an Igla (614).</summary>
        public const long Infantry_IglaGunner = 203;
        /// <summary>⭐ Airborne insertion B-5 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §4) — a rifleman who jumps on a static line
        /// under a ROUND canopy (Gen.Parachute).</summary>
        public const long Infantry_Paratrooper = 204;
        /// <summary>⭐ Airborne insertion B-5 (§4) — a special-forces operator: fast-rope trained, and a military free fall under a steerable
        /// RAM-AIR canopy (Gen.Parachute).</summary>
        public const long Infantry_SfOperator = 205;
        /// <summary>⭐ Airborne insertion B-7 (§7d) — a PILOT: spawned by his aircraft's ejection seat (Gen.Ejection), down under a round canopy.</summary>
        public const long Infantry_Pilot = 206;
        /// <summary>⭐ <c>CE-3253</c> (BR-8, DA-19) — an AUTOMATIC RIFLEMAN with an M249-class LMG (5.56, 200-round belt). ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_AutomaticRifleman = 207;
        /// <summary>⭐ <c>CE-3253</c> (BR-8, DA-19) — a MACHINE GUNNER with a PKM-class gun (7.62, 100-round belt), the other side's (faction 2).
        /// ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_MachineGunnerPkm = 208;
        /// <summary>⭐ <c>CE-3254</c> (BR-9, DA-13) — a SNIPER: an M24-class bolt rifle (7.62, ≈ 0.3 mil) under a ×4 scope. ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_Sniper = 209;
        /// <summary>⭐ <c>CE-3254</c> (BR-9) — a MARKSMAN: an M110-class designated-marksman rifle (7.62, ≈ 1 mil), ×4. ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_Marksman = 210;
        /// <summary>⭐ <c>CE-3254</c> (BR-9) — the other side's marksman: an SVD-class DMR (≈ 1 mil), ×4, faction 2. ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_MarksmanSvd = 211;
        /// <summary>⭐ <c>CE-2436</c> AU-7 (A-10a) — the ANTI-DRONE man: a rifleman with a 12-gauge shotgun as his second weapon (12 pellets, 60 m).
        /// ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_AntiDrone = 212;
        /// <summary>⭐ <c>CE-2436</c> AU-7 — the other side's anti-drone man (faction 2). ⛔ PERMANENT WIRE VALUE.</summary>
        public const long Infantry_AntiDroneRed = 213;
        /// <summary>⭐ CE-4649 part D (AN-21g) — the HUNTER: the 12-gauge only, a standing rule to engage listed animals, never people (214 free on every lane 2026-11-17).</summary>
        public const long Infantry_Hunter = 214;
        /// <summary>⭐ <c>CE-4658</c> (thermal drivers TD-S2) — a rifleman with a hand-held THERMAL sight (1 500 m, resolves a signature ≥ 0.3: a cold hull no, an idling
        /// engine and a body yes) — the observer of <c>th-idling-tank</c>; the M1 / Bradley carriage stays withdrawn (CE-2349). ⛔ PERMANENT WIRE VALUE.
        /// 215 free on every lane 2026-11-18 (origin/behaviors, ui, coordinator, terrain, backend).</summary>
        public const long Infantry_ThermalObserver = 215;
        /// <summary>⭐ <c>CE-4987</c> — the US GRENADIER: the rifleman's body (<c>Soldier</c>'s health, sensors, DIS 3.1.225.1) with hand grenades (M67 + smoke) on
        /// mount 1 — so a squad is one body. Was the urban-combat Grenadier (2004: health 100, vision 150 m, DIS 3.1.0.1) in the US squad roster (CE-4953).
        /// ⛔ PERMANENT WIRE VALUE. 216 free on every lane 2026-12-16 (origin/backend, behaviors, ui, coordinator, unreal-ig).</summary>
        public const long Infantry_Grenadier = 216;

        // Tactical Graphics
        public const long TacGraphic_FireLine = 8801;
        public const long TacGraphic_Route = 8802;
        public const long TacGraphic_Area = 8803;

        // ── Terrain ───────────────────────────────────────────────────────────────────────────
        // ⛔ PERMANENT WIRE VALUE. This id reaches replays and saved scenarios — deprecate, never
        //    recycle, never renumber.
        // ⭐ Deliberately NOT a TacGraphic_* value: a zone is a LOAD DIRECTIVE that happens to be
        //    drawn, not a tactical graphic. Consumers of 8803 (symbology, ORBAT, templates) must not
        //    have to branch to exclude zones, which is exactly what a second discriminator field on
        //    TacGraphic_Area would have forced.
        // 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §2.1.
        public const long TerrainZone = 8804;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ Buildings Stage 5b — a terrain DOOR as an entity: created once per terrain door
        //    by the scenario load step, its runtime id from the one allocator, its key a TerrainObjectKey, its state a replicated
        //    DoorState. Never in the palette (a bare template with no visual). 📄 docs/DESIGN_Building_Interiors.md §3a, §3b, §3j.
        public const long Door = 8805;

        // ⭐ CE-3136 P-7a (O4, R-242) — STATIC OBSTACLES: entities that are TERRAIN (a box of a wall-library material, baked into every
        //   node's world). 📄 docs/DESIGN_Peek_And_Fire.md §9.
        public const long Obstacle_Car           = 8806;
        public const long Obstacle_SandbagWall   = 8807;
        public const long Obstacle_ConcreteBlock = 8808;
        public const long Obstacle_Crate         = 8809;
        // ⭐ CE-6005 (city battle O-2, Peek and Fire §9.10) — a heavy vehicle's WRECK as a static obstacle: created on the hulk when a tank / IFV
        //   dies (its footprint per instance), cleared by a charge or a blade (CE-6003). ⛔ PERMANENT WIRE VALUE; 8819 measured free on every lane
        //   (git grep of every origin branch, 2026-11-13). Not in Obstacles (the palette's starter set): the simulation makes it.
        public const long Obstacle_Wreck         = 8819;
        // ⭐ CE-4624 (minefields §3a) — the MINEFIELD: one entity per field (a closed outline, its mines derived). DIS 5.0.0.91, class "Minefield". ⛔ A permanent wire value.
        public const long Minefield              = 8830;
        // ⭐ CE-10004 (air combat AC-10, R-10013) — the AIR ARENA: one authored entity per show stage (its AirArena component: centre, radius,
        //   floor, ceiling, the shot cap, the stalemate). A map graphic, no body. ⛔ PERMANENT WIRE VALUE; 8840 measured free on every origin
        //   branch's TkbEntityTypes.cs and nowhere else in the tree (`git grep 8840`), 2026-11-17.
        public const long AirArena               = 8840;
        // ⭐ CE-11034 (R-11014; docs/designs/audio/DESIGN_Ambience.md AM-2) — an AMBIENCE LAYER: an entity carrying Ambience { Kind, Intensity, Radius, Until } — positionless (no SimTransform)
        //   = heard everywhere, with a SimTransform = heard within its Radius. Created by the scenario (an authored layer) or by the SetAmbience action. ⛔ PERMANENT WIRE VALUE;
        //   8841 measured free on every origin branch's TkbEntityTypes.cs and nowhere else in the tree (`git grep 8841`), 2026-11-22.
        public const long AmbienceLayer          = 8841;
        // ⭐ CE-5010 (docs/DESIGN_Terrain_Editor_UX.md §5 TE-5, R-4264) — the three clutter-only boxes become obstacle types too, so a row of barrels / jersey barriers / booths is real obstacle ENTITIES.
        //   ⛔ PERMANENT WIRE VALUES; 8820–8822 measured free (no use in any origin branch's TkbEntityTypes.cs, nor anywhere in the tree), 2026-11-16.
        public const long Obstacle_Barrel        = 8820;
        public const long Obstacle_JerseyBarrier = 8821;
        public const long Obstacle_GuardBooth    = 8822;
        // ⭐ CE-3473 (user 2026-11-18) — a barrel's FILL decides its protection and how hard it is to ram: 8820 is the EMPTY drum; these two are filled.
        //   ⛔ PERMANENT WIRE VALUES; 8823–8824 measured free on every origin branch's TkbEntityTypes.cs and nowhere else in the tree, 2026-11-18.
        public const long Obstacle_BarrelWater   = 8823;
        public const long Obstacle_BarrelSand    = 8824;
        /// <summary>⭐ <c>CE-4692</c> BL-1 — a LAID BRIDGE (a walkable-deck static obstacle, docs/designs/engineering/DESIGN_Bridge_Laying.md): the ASSAULT span a bridge-layer
        /// vehicle launches, and the FLOATING span (pontoon bays). ⚠ Placeholder figures until Q-6 (BL-S3) fills them from open sources.</summary>
        public const long Obstacle_AssaultBridge  = 8825;
        public const long Obstacle_FloatingBridge = 8826;

        /// <summary>The starter obstacle types (O4; ⭐ CE-5010 adds the barrel, the jersey barrier and the guard booth — seven).</summary>
        public static readonly long[] Obstacles = { Obstacle_Car, Obstacle_SandbagWall, Obstacle_ConcreteBlock, Obstacle_Crate, Obstacle_Barrel, Obstacle_JerseyBarrier, Obstacle_GuardBooth, Obstacle_BarrelWater, Obstacle_BarrelSand };

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ CE-3216 (R-3012, W-0) — the WORLD ENVIRONMENT: one per scenario, the FIRST entity with
        //   no SimTransform (presence of SimTransform is the engine's "is this spatial?" predicate, docs/designs/tkb-1/DESIGN.md
        //   2026-09-13 — so it is never a perception, EQS or ballistics candidate). Carries the ScenarioClock (and, S1, the global
        //   weather). Never in the palette; the load creates it (C-3). 📄 docs/designs/weather/DESIGN_Weather_And_Time.md.
        public const long WorldEnvironment = 8810;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ CE-3216 S1 (R-3012, W-1) — a WEATHER REGION: an area (EditablePolyline + a SimTransform)
        //   carrying WeatherConditions, blended into the global weather by WeatherField. Its OWN type, like TerrainZone (8804) — consumers of
        //   the tactical area never have to branch to exclude it. 📄 docs/designs/weather/DESIGN_Weather_And_Time.md §1.
        public const long WeatherRegion = 8811;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ CE-3235 (B-13, AW-8) — a STONE SOURCE: an area (EditablePolyline + a SimTransform) whose
        //   inside tops a man's hands up with stones (ItemSourceDto on its template; ItemSources.Refill). Its OWN type, like the Weather
        //   Region. 📄 docs/DESIGN_Civilians_And_Crowd_Control.md §7.10 PU-7.
        public const long StoneSource = 8812;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ macros S3a ③ (SR-178, docs/DESIGN_Scenario_Macros.md §14) — a SCENARIO MACRO instance: the marker
        //   entity (it HAS a position, SR-70 — a SimTransform arrives with its request) carrying MacroInstance; the expander makes the macro's entities
        //   beside it. 8813 measured free on all four lanes 2026-11-02. Its OWN type, like the Weather Region.
        public const long ScenarioMacro = 8813;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ Player Join S2-b (D-11) — a SPAWN AREA: an area (EditablePolyline + a SimTransform) a role's man spawns inside, carrying SpawnArea { Side, FacingDeg }.
        //   Its OWN type, like the Stone Source. 8814 / 8815 measured free on all four lanes 2026-11-05.
        public const long SpawnArea = 8814;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ Player Join S2-a (D-10) — a DEPLOY ROLE: a bare authored entity carrying DeployRole, like the Traffic settings entity (no body, never a unit).
        public const long DeployRole = 8815;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ Initial state S4 (docs/UX/DESIGN_Initial_State.md §3, R-4137) — a named, optionally ORIENTED POINT
        //   (LZ Alpha, a rally point): a map graphic with a name (EntityInfo), a position and a heading (SimTransform, from its request), no body.
        //   A point picker stores a PointLink to it (resolved once, SR-130). 8816 measured free on all four lanes 2026-11-07.
        public const long Point = 8816;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ Terrain authoring U-2 (docs/DESIGN_Terrain_Authoring.md §11 B-2, §15.U-2) — a placed terrain BLOCK (8817: a recipe + seed, carrying TerrainBlock)
        //   and a placed single terrain FEATURE (8818: today a house, carrying TerrainFeature). Bare authored entities with a position, no body, never in the palette's DIS tree
        //   (Add Entity lists them in its terrain groups). 8817 / 8818 measured free on every lane 2026-11-11.
        public const long TerrainBlock = 8817;
        public const long TerrainFeature = 8818;
        // ⭐ AQ93 — the TRAFFIC block 8850–8859 (SUMO), kept clear of the sequential 88xx run so two lanes cannot collide again:
        //   8812 was allocated twice on 2026-10-17 (the backend's Stone Source kept it, the traffic types moved here).
        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ AQ93 R-4021 — the scenario's TRAFFIC settings: positionless like the World Environment,
        //   carrying TrafficDemand. Never in the palette. 📄 docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md §11.3 (D4).
        public const long TrafficDemand = 8850;

        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ AQ93 R-4038 — a SUMO CAR's replica: an inert body SUMO drives (no brain, no car
        //   kinematics — the mirror writes its pose every frame), with the civilian car's DIS type. Never in the palette.
        public const long TrafficCar = 8851;

        // ⭐ rules S1-a (📄 docs/DESIGN_Scenario_Rules.md §00.8) — the RULES block 8860–8869 (objectives, triggers, measures), a block like Traffic's
        //   so two lanes cannot collide. 8861 Trigger (S2). (Backend's ScenarioMacro took 8813, so 8862 is free.)
        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ rules S1 — an OBJECTIVE (or a measure / aggregator): positionless like the World Environment, a
        //   brain with no body that runs one objective behaviour (ReachArea, HoldArea ...) and carries ObjectiveStatus. Never in the palette.
        public const long Objective = 8860;
        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ rules S2-c — a TRIGGER: an objective-like entity (positionless, a brain with no body, ObjectiveStatus with
        //   Role = Trigger) that runs the one `Trigger` behaviour — the §10.11 state machine. Never in the palette.
        public const long Trigger = 8861;

        // ⭐ CE-3530 — the TRAINING block 8870–8879, a block like Traffic's and the rules' so two lanes cannot collide. 8870 measured free on every lane 2026-12-04.
        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ marksmanship §25.1 BR-9b (user-approved 2026-12-04) — a COURSE controller: positionless like the Traffic
        //   settings, carrying CourseDefinition (authored) + CourseProgress (the Muscle's — its CourseDto puts it in the Muscle group). Never in the palette.
        public const long Course = 8870;

        // ⭐ CE-1041 — Aircraft (400–499): CG-referenced bodies resting on their gear (Body.Geometry).
        //   📄 docs/DESIGN_Body_Geometry_And_Ground_Contact.md G4.
        public const long Heli_UH60  = 400;
        public const long Jet_F16    = 401;
        public const long Cargo_C130 = 402;
        /// <summary>⭐ M7 (DESIGN_FPV_Drone §2) — a small FPV attack quadcopter: a Rotorcraft with a shaped-charge warhead (munition 6016).</summary>
        public const long Drone_Fpv  = 403;
        /// <summary>⭐ CE-1083 (DESIGN_Map_3D_Mode §6m C-3) — a UH-60 flown with its cabin doors off: eight riders sit in the doors, legs out.</summary>
        public const long Heli_UH60_DoorsOff = 404;
        /// <summary>⭐ Air Ops slice 4 (DESIGN_Air_Operations §6, §8) — an A-10 class ATTACK AIRCRAFT (~150 m/s): a FixedWing flyer with four
        /// Mk-82 bombs (munition 6022) on a Bomb mount, released by the weapon brain's Release profile.</summary>
        public const long Jet_AttackA10 = 405;
        /// <summary>⭐ Air Ops slice 6a (DESIGN_Air_Operations §7a, AW-5) — an AH-64-class ATTACK HELICOPTER: a Rotorcraft with a chin M134
        /// turret (mount 0) and a fixed-forward Hydra-70 rocket pod (mount 1, munition 6025).</summary>
        public const long Heli_AH64 = 406;
        /// <summary>⭐ <c>CE-7028</c> (City Battle §11 R-1c) — a RECON quadcopter: the FPV's airframe with no warhead, a 30-minute battery and its
        /// camera; it orbits an area (<c>DroneRecon</c>) and, as a member of its team's squad, its sightings reach the observer chain. ⛔ A permanent wire value.</summary>
        public const long Drone_Recon = 407;
        /// <summary>⭐ <c>CE-7027</c> (City Battle §11 R-1b) — a BOMBER quadcopter: the quadcopter airframe with a drop rack of two M67s; it hovers
        /// over a point, drops one and flies back (<c>AirAttackProfile.HoverDrop</c>). ⛔ A permanent wire value.</summary>
        public const long Drone_Bomber = 408;
        /// <summary>⭐ <c>CE-10000</c> (air lane, AC-7; docs/designs/air-attack/DESIGN_Air_Combat.md §5a) — a MiG-29-class FIGHTER: DIS 1.2.222.1.200
        /// (a HROT subcategory, R-10002), class <c>TwinEngineFighter</c> (its own body, ui's). The better instantaneous turn; the F-16 the better
        /// sustained one. Faction from the scenario. ⛔ A permanent wire value.</summary>
        public const long Jet_MiG29 = 409;
        /// <summary>⭐ CE-3487 (flame FL-3, N-8) — the A-10 with a Mk 77 FIREBOMB (napalm) rack in place of the Mk 82s; DIS 1.2.225.2.0.1 (the A-10's, specific 1).
        /// ⛔ A permanent wire value (410 measured free on every lane 2026-11-19).</summary>
        public const long Jet_AttackA10Napalm = 410;

        /// <summary>⭐ <c>CE-4634</c> D-1 (docs/designs/fun/DESIGN_Dragon.md, R-3112) — the fun pack's DRAGON: a rotorcraft "helicopter in disguise" with a
        /// breath on its neck turret, a rider and a firing pillion (411 — the aircraft block, free on every lane <c>2026-11-19</c>; defined by
        /// <c>FunTkbCatalog</c>, R-4281).</summary>
        public const long Dragon = 411;

        /// <summary>⭐⭐ <c>CE-3490</c> BA-9 (docs/designs/air-attack/DESIGN_Breath_Attack.md §7, user 2026-11-19: "Sure i want flame heli") — the FLAME HELICOPTER:
        /// the AH-64 airframe with a flame projector on its chin turret (the flame tank's fuel, 60 m) in place of the M134, its Hydra-70 pod kept — it breathes on
        /// what burns (the breath attack) and rockets what does not. DIS 1.2.225.20.0.1 (the AH-64's, specific 1). ⛔ A permanent wire value (412 measured
        /// free on every lane 2026-11-19).</summary>
        public const long Heli_AH64Flame = 412;
        /// <summary>SD-S6b (devices sec 3.13d D-118) - the A-10 with a GBU-12 Paveway II laser-guided bomb rack (munition 6074) in place of the Mk-82s; DIS 1.2.225.2.0.2 (specific 2).</summary>
        public const long Jet_AttackA10Gbu12 = 413;

        // Composite Units
        public const long Unit_TankPlatoon = 301;
        public const long Unit_InfantrySquad = 302;
        public const long Unit_TankPlatoon_Auto = 303;
        /// <summary>⭐ IF-1 (I8, FM-1) — an artillery battery (ArtilleryUnit 11.1.*.4): the commander unit of a fire mission.</summary>
        public const long Unit_ArtilleryBattery = 304;
        /// <summary>⭐ <c>CE-2262</c> SL-0 (CB-16, R-2030) — an INFANTRY PLATOON: a body-less commander whose roster is three
        /// <see cref="Unit_InfantrySquad"/> commanders — the first composite of composites (the platoon plays, Command Chain CC-D).</summary>
        public const long Unit_InfantryPlatoon = 305;
        /// <summary>⭐ <c>CE-7021</c> (City Battle §11 C-1a) — an INFANTRY COMPANY: a body-less commander over <see cref="Unit_InfantryPlatoon"/>
        /// commanders (and a support element), running <c>CompanyAttack</c> / <c>CompanyDefend</c>. ⛔ A permanent wire value.</summary>
        public const long Unit_InfantryCompany = 306;

        // Civilian & Insurgent Types
        // ⛔ CE-3220 part 2 — 501 (CivilianPedestrian) retired: a person is the civilian family (Hrot.Core.Tkb.CivilianTkbCatalog 1101–1104).
        public const long CivilianCar = 502;
        public const long MilitaryApc = 503;
        public const long InfantrySoldier = 504;
        public const long Insurgent = 505;
    }
}
