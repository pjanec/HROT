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
        /// figures) carrying one assault span (8825). DIS 1.1.*.3.4 (SISO AVLB, R-1067; was HROT 1.1.*.9.3), class <c>"AssaultBridgeLayer"</c>.
        /// ⛔ A permanent wire value (118 measured free on every lane 2026-11-25).</summary>
        public const long Engineer_AssaultBridgeLayer = 118;
        /// <summary>⭐ <c>CE-4693</c> (BL-S4) — the FLOATING-BRIDGE ENGINEER: a wheeled bridge transporter laying a floating span (8826) as long as its river.
        /// DIS 1.1.*.7.1 (a large wheeled utility vehicle), class <c>"FloatingBridgeEngineer"</c>. ⛔ A permanent wire value (119 measured free on every lane 2026-11-25).</summary>
        public const long Engineer_FloatingBridge = 119;
        /// <summary>⭐ <c>CE-13094</c> (docs/designs/naval/DESIGN_Water_And_Boats.md §9 W2; unreal-ig's NOTE_UnrealIg_To_Backend_Boat_Models) — the four BOATS the IG has kits for:
        /// the SWIFT boat (PCF Mk I patrol craft, two .50 cal stations), the CB90 (Swedish fast combat boat, a 120 mm mortar turret), an LCM-class LANDING CRAFT (a bow ramp)
        /// and a civilian SPEEDBOAT. ⛔ PERMANENT WIRE VALUES; 124–127 measured free on every origin branch's TkbEntityTypes.cs, 2026-12-21.</summary>
        public const long Boat_Swift = 124;
        public const long Boat_Cb90 = 125;
        public const long Boat_LandingCraft = 126;
        public const long Boat_Speed = 127;
        /// <summary>⭐ <c>CE-13118</c> (docs/designs/naval/DESIGN_Small_Boat_Raids.md SR-2) — the ASSAULT RHIB: the US Navy 7 m rigid-hull inflatable (7.87 m over all, CE-13178; was an 11 m design value), a coxswain, a bow
        /// 7.62 mm MG station on its gunner's seat (<see cref="WeaponSystem_PintleMg"/>) and 9 troop seats (one squad). ⛔ A permanent wire value (131 measured free on every origin
        /// branch, 2026-12-22).</summary>
        public const long Boat_AssaultRhib = 131;
        /// <summary>⭐ <c>CE-13178</c> (NOTE_UnrealIg_To_Backend_Small_Boats) — three small inflatables, unarmed: the 4.9 m RESCUE inflatable (8 places), the 4.0 m combat
        /// rubber raiding craft (CRRC, 8) and the 4.7 m fast RIB (7). ⛔ Permanent wire values.</summary>
        public const long Boat_RescueInflatable = 140;
        public const long Boat_Crrc = 141;
        public const long Boat_FastRib = 142;
        // ⭐ CE-3816 (NOTE_UnrealIg_To_Backend_New_Vehicle_Models) — the ten vehicles unreal-ig has models for (ground 133 … 138, air 415 … 418; permanent wire values).
        public const long Tank_Leopard2 = 133;
        public const long Tank_T62A = 134;
        public const long Afv_Jaguar = 135;
        /// <summary>⭐ CE-3816 — the Patriot launching station on its trailer (static: it has no kinematics).</summary>
        public const long AirDefence_PatriotTrailer = 136;
        public const long AirDefence_PatriotTruck = 137;
        public const long Radar_TrmTruck = 138;
        /// <summary>⭐ <c>CE-5100</c> (sparse terrain B9) — the COASTAL ELECTRO-OPTICAL LOOKOUT: a fixed mast with a long-range day / thermal optic (20 km), no
        /// ears, no weapon. ⛔ A permanent wire value (157 measured free on every origin branch, 2026-12-25).</summary>
        public const long Post_CoastalLookout = 157;
        /// <summary>⭐ <c>CE-5121</c> (NOTE_UnrealIg_To_Backend_Ferries_And_Cutter) — unreal-ig's three ship kits (158 … 160; permanent wire values, measured free on
        /// every origin branch 2026-12-25): the LCT car ferry (an open car deck and a bow ramp), the cruise ferry Cinderella (a garage and a stern ramp, CE-5112) and a cutter with a twin gun turret.</summary>
        public const long Ship_CarFerryLct = 158;
        public const long Ship_CruiseFerry = 159;
        public const long Ship_Cutter = 160;
        /// <summary>⭐ <c>CE-13116</c> (Small_Boat_Raids SR-4) — the SMALL SHIP: a ~60 m patrol / support vessel, draught ~3 m, that carries the raid's RHIBs (its stock: CE-13109, behaviors).
        /// ⛔ A permanent wire value (132 measured free on every origin branch, 2026-12-22).</summary>
        public const long Ship_Small = 132;
        /// <summary>⭐ CE-3818 — the aircraft carrier (USS Enterprise, CVN-65): its flight deck is a moving building (<c>cvn65-flight-deck</c>). A permanent wire value.</summary>
        public const long Ship_Carrier = 139;
        /// <summary>⭐ <c>CE-3856</c> (DESIGN_Vehicles_In_Water A-1) — the AAV7A1 amphibious assault vehicle: tracks ashore, swims afloat (float depth 1.1 m, 3.6 m/s).
        /// ⛔ A permanent wire value (143 measured free on every origin branch, 2026-12-24).</summary>
        public const long Amphibian_AAV7A1 = 143;
        /// <summary>⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — unreal-ig's new surface and ground models (144 … 156; permanent wire values): three strike
        /// USVs (uncrewed, a charge aboard), two frigates, seven ground vehicles / trucks and the S-400 launcher.</summary>
        public const long Usv_MaguraV5 = 144;
        public const long Usv_MaguraV3 = 145;
        public const long Usv_SeaBaby = 146;
        public const long Ship_FrigateFfg7 = 147;
        public const long Ship_FrigateType054A = 148;
        public const long IFV_Puma = 149;
        public const long Tank_T72B3 = 150;
        public const long Truck_Eq240 = 151;
        public const long Truck_HemttTanker = 152;
        public const long Car_GazTigr = 153;
        public const long Mrap_Matv = 154;
        public const long Mrap_Foxhound = 155;
        public const long AirDefence_S400 = 156;
        /// <summary>⭐ <c>CE-19027</c> (docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3) — the MAGURA V5 DRONE CARRIER: the V5's hull with a bay of FPVs under a deck hatch in
        /// place of the charge. DIS 1.3.260.50.203. ⛔ A permanent wire value (161 measured free on every origin branch, 2026-12-25; 158–160 are the ferries' on `ship`).</summary>
        public const long Usv_MaguraV5Carrier = 161;
        /// <summary>⭐ <c>CE-19027</c> — the MAGURA V7: the larger hull with two missiles on a twin launcher. DIS 1.3.260.50.204. ⛔ A permanent wire value (162 measured free, 2026-12-25).</summary>
        public const long Usv_MaguraV7 = 162;
        /// <summary>⭐ <c>CE-19040</c> (NOTE_UnrealIg_To_Backend_Damen_LSV, NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ④) — unreal-ig's landing / support ship and three vehicles. ⛔ Permanent
        /// wire values (163–166 measured free on every origin branch, 2026-12-25).</summary>
        public const long Ship_DamenLsv = 163;
        public const long Spaag_Zsu234 = 164;
        public const long Recon_Fennek = 165;
        public const long Car_DefenderPolice = 166;
        /// <summary>⭐ <c>CE-19010</c> (docs/designs/undersea/DESIGN_Undersea_Warfare.md §10) — the Type 209 submarine, unreal-ig's <c>Boats/DA_Sub_Type209</c>. ⛔ A permanent wire value (167 measured free on every
        /// origin branch, 2026-12-26).</summary>
        public const long Sub_Type209 = 167;
        /// <summary>⭐ <c>CE-3899</c> (NOTE_UnrealIg_To_Backend_Jet_Ski) — unreal-ig's two JET SKIS, one per IG kit (the IG maps by TKB id and their sizes differ): <c>DA_Boat_JetSki</c> (3.40 m) and
        /// <c>DA_Boat_JetSki2</c> (3.30 m); three riders astride, seat 0 the driver. ⛔ Permanent wire values (168, 169 measured free on every origin branch, 2026-12-27).</summary>
        public const long Boat_JetSki = 168;
        public const long Boat_JetSki2 = 169;
        /// <summary>⭐ <c>CE-3902</c> (DESIGN_Flame_Weapons §9 W-7) — a FIRE ENGINE: a civilian pumper with a roof monitor (a water cannon on munition 6082). ⛔ Permanent wire value (170 measured free on every origin branch, 2026-12-27).</summary>
        public const long Truck_FireEngine = 170;
        /// <summary>⭐ <c>CE-13296</c> (Urban Incident §19.1) — the AMBULANCE and the NEWS VAN. ⛔ Permanent wire values (176, 177 measured free on every origin branch, 2026-12-29).</summary>
        public const long Truck_Ambulance = 176;
        public const long Car_NewsVan = 177;
        /// <summary>⭐ <c>CE-3924</c> (unreal-ig's NOTE_UnrealIg_To_Backend_City_Models ②B) — a CITY POLICE CAR (a US cruiser); 166 stays the Land Rover police.
        /// ⛔ Permanent wire value (178 measured free on every origin branch, 2026-12-29).</summary>
        public const long Car_PoliceCruiser = 178;
        /// <summary>⭐ <c>CE-13391</c> (Everyday Calls §15) — the ARMED RESPONSE vehicle: the police Defender's body with five armed officers aboard. 179 measured free on every lane 2026-12-31; ⛔ a permanent wire value.</summary>
        public const long Car_ArmedResponse = 179;
        /// <summary>⭐ <c>CE-13418</c> — the VAB, a French 4×4 armoured personnel carrier: ten men who leave by its two rear doors. Unarmed.</summary>
        public const long Apc_Vab = 180;
        /// <summary>⭐ <c>CE-13444</c> (docs/designs/city-life/DESIGN_Taxi_Service.md T-8) — the TAXI: the city cruiser's body, doors and seats in a taxi's colour, a civilian driver, a roof sign instead of the beacon.
        /// ⛔ A permanent wire value (181 measured free on every lane, 2027-01-01).</summary>
        public const long Car_Taxi = 181;
        /// <summary>⭐ <c>CE-3908</c> (NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats) — unreal-ig's five ships, one per IG kit (the IG maps by TKB id):
        /// two crude TANKERS (Suezmax 322 m, VLCC-like 303 m), a small CONTAINER FEEDER (64 m) and two armed PATROL BOATS (18 m, 22 m; a 12.7 mm bow turret, the
        /// M21 a second facing aft). ⛔ Permanent wire values (171–175 measured free on every origin branch's TkbEntityTypes.cs, 2026-12-27).</summary>
        public const long Ship_SuezTanker = 171;
        public const long Ship_Tanker = 172;
        public const long Ship_Coaster = 173;
        public const long Boat_Patrol18 = 174;
        public const long Boat_PatrolM21 = 175;
        /// <summary>⭐ <c>CE-13090</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.11 DW-31) — the DRONE LAUNCHER TRUCK: an HMMWV carrying a stock of
        /// autonomous FPVs (<c>Gen.DroneStock</c>), released beside it when it stands. DIS 1.1.225.6.1.18 extra 201. ⛔ A permanent wire value (128 measured free on every
        /// origin branch's TkbEntityTypes.cs, 2026-12-21).</summary>
        public const long Truck_DroneLauncher = 128;
        /// <summary>⭐ <c>CE-13067</c> (docs/designs/modern-front/DESIGN_Combat_Ugv.md §8 UG-1 / UG-2, R-4419 / R-4421) — the GUN ROBOT: a small tracked unmanned ground vehicle whose
        /// 7.62 mm MG (<see cref="WeaponSystem_UgvMg"/>) its OWN brain works (the self-operated station mount, CE-8333). DIS 1.1.0.50.200. ⛔ A permanent wire value (129 measured free on
        /// every origin branch, 2026-12-21).</summary>
        public const long Ugv_Gun = 129;
        /// <summary>⭐ <c>CE-13067</c> (UG-1, UG-12) — the KAMIKAZE ROBOT: the gun robot's body carrying an explosive charge in its cargo station (the car bomb's pair). DIS 1.1.0.50.201.
        /// ⛔ A permanent wire value (130 measured free on every origin branch, 2026-12-21).</summary>
        public const long Ugv_Kamikaze = 130;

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
        /// <summary>⭐ CE-13379 (Everyday Calls §17) — a STRAY that goes for people and a BUFFALO: types of the species Dog and Cattle; 717/718 measured free on every lane 2026-12-31.</summary>
        public const long Animal_StrayDog = 717, Animal_Buffalo = 718;
        /// <summary>⭐ CE-13481 (DESIGN_Sea_Animals.md SA-1) — the bottlenose DOLPHIN and the SHARK; 719/720 measured free on every lane 2027-01-02. ⛔ Permanent wire values.</summary>
        public const long Animal_Dolphin = 719, Animal_Shark = 720;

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
        /// <summary>⭐ <c>CE-19037</c> (docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3; user, 2026-12-25) — a SEA DRONE's charge, 250 kg, in its hold: a charge as 618, too heavy to carry.
        /// ⛔ A permanent wire value (629 measured free on every origin branch, 2026-12-25).</summary>
        public const long WeaponSystem_SeaDroneCharge = 629;

        /// <summary>⭐ <c>CE-13349</c> (ship, <c>2026-12-29</c>; 📄 docs/blueprints/batches/DECISIONS_Ship.md §1) — an INCENDIARY DEVICE (arson /
        /// molotov size): it lights the room it is in and hurts almost nobody. ⭐ It exists because the only room-igniting munition was the 8 kg
        /// charge, which KILLS the man a fire-rescue scenario means to trap (measured four placements) — so no rescue could be staged at all.</summary>
        public const long WeaponSystem_IncendiaryDevice = 632;
        /// <summary>⭐ <c>CE-19040</c> — two crewed guns: the 88 mm Flak on a pedestal, the 152 mm M-10 howitzer. ⛔ Permanent (630, 631 measured free, 2026-12-25).</summary>
        public const long WeaponSystem_Flak88 = 630;
        public const long WeaponSystem_HowitzerM10 = 631;
        /// <summary>SD-S4 (devices sec 3.13b D-98) - the TOW tripod with a SIGHT UNIT in a device station its Gunner seat operates: the trainee variant (the AI TOW stays 607, untouched).</summary>
        public const long WeaponSystem_TowTripodSight = 619;
        /// <summary>SD-S4c (devices sec 3.13f D-155) - the REMOTE WEAPON STATION's 7.62 mm MG: uncrewed (<c>NeedsOperator = false</c>), no sensor of its own (it never fights by itself), a pintle in a vehicle's ring;
        /// commanded by a console (<see cref="Device_RwsConsole"/>). 620 measured free on every lane 2026-11-28.</summary>
        public const long WeaponSystem_RwsMg = 620;
        /// <summary>⭐ <c>CE-13067</c> (Combat_Ugv UG-1) — the GUN ROBOT's 7.62 mm MG: the RWS gun on a ring 360° / −10…+75°, ~700 rounds, ~800 m. DIS 1.1.0.42.3.1. ⛔ A permanent wire value
        /// (627 measured free on every origin branch, 2026-12-21).</summary>
        public const long WeaponSystem_UgvMg = 627;
        /// <summary>⭐ <c>CE-13118</c> (Small_Boat_Raids SR-2) — a CREWED 7.62 mm general-purpose MG on a pintle (an M240 class): a gunner's seat works it (the Swift's M2 station pattern);
        /// the RHIB's bow gun. ⛔ A permanent wire value (628 measured free on every origin branch, 2026-12-22).</summary>
        public const long WeaponSystem_PintleMg = 628;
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
        /// <summary>⭐ <c>CE-13044</c> (docs/designs/modern-front/DESIGN_Trench_Fighting.md §6 TF-6) — the HAND-HELD drone JAMMER: a carried device with a 150 m <c>JammerDto</c>,
        /// silent until switched on (<c>JammerEmissions.Switch</c>). ⛔ A permanent wire value (652 measured free on every origin branch, 2026-12-21).</summary>
        public const long Device_HandJammer = 652;

        /// <summary>⭐ <c>CE-13294</c> (Urban Incident §19.1) — one STATION type per emergency service (the post at its building's vehicle bay). ⛔ Permanent wire values
        /// (660–663 measured free on every origin branch, 2026-12-29).</summary>
        public const long Station_Hospital = 660;
        public const long Station_Fire = 661;
        public const long Station_Police = 662;
        public const long Station_News = 663;
        /// <summary>⭐ <c>CE-13444</c> — the TAXI station's post. ⛔ A permanent wire value (664 measured free on every lane, 2027-01-01).</summary>
        public const long Station_Taxi = 664;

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
        /// <summary>⭐ <c>CE-3884</c> (smoke K-1) — an OBSERVER WITH BINOCULARS: the rifleman's body with an 800 m eye and NO thermal sight (a camouflaged man still takes his
        /// dwell to pick out). Was authored in scenarios as an urban soldier (150 m) with a hand-written <c>PerceptionReceptor</c> of 700 m — a block CE-168 now ignores on load
        /// (DESIGN_Entity_State_Sourcing §3: a per-type value lives only in the TKB). ⛔ PERMANENT WIRE VALUE. 217 free on every lane 2026-12-26.</summary>
        public const long Infantry_Observer = 217;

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
        /// <summary>⭐ <c>CE-3723</c> (docs/designs/motion-models/DESIGN_Link_Traversal.md LT-12 B) — a PLACED LADDER (a ladder static obstacle): put against any wall in a scenario, removed or destroyed in play.
        /// ⛔ PERMANENT WIRE VALUE; 8827 measured free on every origin branch's TkbEntityTypes.cs and in every .cs of the tree, 2026-12-20.</summary>
        public const long Obstacle_Ladder = 8827;

        /// <summary>⭐ <c>CE-3613</c> (underground stage D, docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a TR-1) — a LIFT CAR placed in a building's shaft
        /// (its cabin <c>lift-cabin</c>, its door at its +X; its stops found from the building) and a TRAIN CAR (its car <c>train-car</c>, its route its polyline).
        /// ⛔ PERMANENT WIRE VALUES; 8880 / 8881 measured free on every origin branch's TkbEntityTypes.cs, 2026-12-22.</summary>
        public const long LiftCar = 8880;
        /// <inheritdoc cref="LiftCar"/>
        public const long TrainCar = 8881;
        /// <summary>⭐ <c>CE-13027</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.1 DW-9, R-4409) — the DRONE TEAM POST: ONE static, sided entity — a covered bunker
        /// with antennas on it, its crew inside — the drone HQ its drones launch from and link to (§12.2). ⛔ PERMANENT WIRE VALUE; 8828 measured free on every origin branch's
        /// TkbEntityTypes.cs and in every .cs of the tree, 2026-12-21.</summary>
        public const long Facility_DroneTeamPost = 8828;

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
        // ⛔ PERMANENT WIRE VALUE (as above). ⭐ CE-13449 — a CONTROL MARKER: a place that runs a behaviour for a scenario (the emergency dispatch,
        //   the background crimes, a city director). A brain with no body and no DIS type: not a military unit on the map or on the wire. Never in the palette.
        public const long ControlMarker = 8862;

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
        /// <summary>⭐ <c>CE-13090</c> (Drone_War §14.11 DW-31) — the DRONE CARRIER HELICOPTER: the flying UH-60 (doors off) carrying a stock of autonomous FPVs it
        /// releases IN FLIGHT, at its height and speed. DIS 1.2.225.21.2.1 extra 201. ⛔ A permanent wire value (414 measured free on every origin branch, 2026-12-21).</summary>
        public const long Heli_UH60_DroneCarrier = 414;
        // ⭐ CE-3816 — the aircraft of the same note.
        public const long Heli_CH47 = 415;
        public const long Heli_MH6 = 416;
        public const long Heli_RAH66 = 417;
        public const long Plane_Cessna172 = 418;
        /// <summary>⭐ <c>CE-19003</c> (docs/designs/air-show/DESIGN_Air_Show.md; unreal-ig's note S-1) — the MB-339 PAN, the display team's jet trainer. ⛔ A permanent wire value.</summary>
        public const long Jet_MB339 = 419;
        /// <summary>⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — unreal-ig's new air models (420 … 425; permanent wire values).</summary>
        public const long Drone_OrionE = 420;
        public const long Drone_Chaklun = 421;
        public const long Drone_P1Sun = 422;
        public const long Jet_Su75 = 423;
        /// <summary>⭐ <c>CE-19040</c> — the F/A-18C Hornet. ⛔ Permanent (426 measured free, 2026-12-25).</summary>
        public const long Jet_FA18C = 426;
        public const long Heli_UH1Y = 424;
        /// <summary>⭐ <c>CE-13296</c> (Urban Incident §19.1) — the civil helicopters: air ambulance, police, news. ⛔ Permanent wire values (427–429 measured free on every origin branch, 2026-12-29).</summary>
        public const long Heli_AirAmbulance = 427;
        public const long Heli_Police = 428;
        public const long Heli_News = 429;
        /// <summary>⭐ CE-13465 (Everyday Calls §17.3c) — the Bell H-13, two seats: the pilot right, a marksman left at the removed door.</summary>
        public const long Heli_BellH13 = 430;
        public const long Tiltrotor_V22 = 425;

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
        /// <summary>⭐ <c>CE-19004</c> (docs/designs/air-show/DESIGN_Air_Show.md) — an AIRCRAFT FLIGHT: a body-less commander over aircraft. ⛔ A permanent wire value.</summary>
        public const long Unit_AircraftFlight = 307;
        /// <summary>⭐ <c>CE-13439</c> — the group a CIVIL station launches (a car and its crew), by its service: a police patrol, a fire crew, an ambulance crew, a news crew.
        /// ⛔ Never an infantry squad: the DIS type is civil. Permanent wire values.</summary>
        public const long Unit_PolicePatrol = 308;
        public const long Unit_FireCrew = 309;
        public const long Unit_AmbulanceCrew = 310;
        public const long Unit_NewsCrew = 311;

        // Civilian & Insurgent Types
        // ⛔ CE-3220 part 2 — 501 (CivilianPedestrian) retired: a person is the civilian family (Hrot.Core.Tkb.CivilianTkbCatalog 1101–1104).
        public const long CivilianCar = 502;
        public const long MilitaryApc = 503;
        public const long InfantrySoldier = 504;
        public const long Insurgent = 505;
    

        // ⭐⭐ CE-6559 (user 2026-12-17: "Shouldn't it be one file for easier maintenance?") — the type ids the catalogues used to declare beside their
        //   templates (MunitionTkbCatalog, UrbanCombatTkbCatalog, CivilianTkbCatalog, FunTkbCatalog). ⛔ PERMANENT WIRE VALUES, as every id above.

        // ── from MunitionTkbCatalog ──
        /// <summary>The M67 hand grenade (fragmentation, time fuze).</summary>
        public const long Munition_M67Grenade = 6001;
        /// <summary>An 81 mm mortar HE bomb (impact fuze, indirect).</summary>
        public const long Munition_81mmMortarHe = 6002;
        /// <summary>5.56 mm ball (the rifles' round) — an ordinary bullet: no look, never replicated (R-271).</summary>
        public const long Munition_556Ball = 6003;
        /// <summary>5.56 mm tracer — mixed one in five into the rifles' magazines; drawn and replicated.</summary>
        public const long Munition_556Tracer = 6004;
        /// <summary>25 mm APDS-T (the Bradley's cannon) — every round traces.</summary>
        public const long Munition_25mmApdsT = 6005;
        /// <summary>120 mm APFSDS-T (the M1).</summary>
        public const long Munition_120mmApfsds = 6006;
        /// <summary>125 mm APFSDS-T (the T-72).</summary>
        public const long Munition_125mmApfsds = 6007;
        /// <summary>The TOW anti-tank missile (the Bradley).</summary>
        public const long Munition_TowMissile = 6008;
        /// <summary>The RPG-7 rocket (the insurgents).</summary>
        public const long Munition_Rpg7Rocket = 6009;
        /// <summary>PG-7VL — the RPG-7's bigger single shaped charge.</summary>
        public const long Munition_Pg7vlRocket = 6010;
        /// <summary>PG-7VR — the RPG-7's tandem round (defeats ERA).</summary>
        public const long Munition_Pg7vrRocket = 6011;
        /// <summary>An M72-class disposable light anti-tank weapon.</summary>
        public const long Munition_LawRocket = 6012;
        /// <summary>NLAW — fire-and-forget; ⚠ flies DIRECT here (its overfly top attack needs a downward fuze the model lacks — CE-3198).</summary>
        public const long Munition_NlawMissile = 6013;
        /// <summary>Javelin — fire-and-forget, tandem, top attack beyond 150 m.</summary>
        public const long Munition_JavelinMissile = 6014;
        /// <summary>A Kornet-class command-guided tandem ATGM (the technical's, M9).</summary>
        public const long Munition_KornetMissile = 6015;
        /// <summary>An FPV drone's shaped-charge warhead (the drone flies it, M7) — no flight of its own.</summary>
        public const long Munition_FpvWarhead = 6016;
        /// <summary>120 mm HEAT-MP — the tank guns' multi-purpose shaped charge (the M1's and, approximated, the T-72's).</summary>
        public const long Munition_TankHeatMp = 6017;
        /// <summary>120 / 125 mm HE-FRAG — the tank guns' high-explosive round: against men and soft targets.</summary>
        public const long Munition_TankHeFrag = 6018;
        /// <summary>12.7 / 14.5 mm AP — the heavy machine gun's round (the technicals', M9).</summary>
        public const long Munition_HmgAp = 6019;
        /// <summary>⭐ M5 — 7.62 mm ball: the tanks' coaxial machine gun.</summary>
        public const long Munition_762Ball = 6020;
        /// <summary>⭐ M5 — 7.62 mm tracer, one in five in the coax belt.</summary>
        public const long Munition_762Tracer = 6021;
        /// <summary>⭐ Air Ops slice 4 (DESIGN_Air_Operations §8) — a Mk-82-class 500 lb free-fall bomb: an indirect area warhead (the
        /// library's own <c>"Mk-82 bomb"</c> entry, CE-3201: 94 kg TNT-equivalent in a 227 kg case), dropped by the Release profile.</summary>
        public const long Munition_Mk82Bomb = 6022;
        /// <summary>⭐ Air Ops slice 6a (AW-2, DESIGN_Air_Operations §7a) — the A-10's GAU-8 30 mm HEI: the library's <c>"30mm HE"</c> warhead
        /// (an area burst against men and soft vehicles).</summary>
        public const long Munition_Gau8Hei = 6023;
        /// <summary>⭐ Air Ops 6a (AW-2) — the GAU-8's armour-piercing round: the library's nearest penetrator, <c>"30mm APFSDS"</c>.</summary>
        public const long Munition_Gau8Api = 6024;
        /// <summary>⭐ Air Ops 6a (AW-4) — a Hydra-70-class UNGUIDED 70 mm rocket with an HE warhead (the library's <c>"70mm rocket HE"</c>,
        /// public M151 figures): fast and flat, scattered by its pod's dispersion.</summary>
        public const long Munition_Hydra70Rocket = 6025;
        /// <summary>⭐ Indirect fire IF-1 (I7, IF-A; DESIGN_Indirect_Fire §4) — the 60 mm mortar's HE bomb (the library's <c>"60mm mortar HE"</c>, BY
        /// NAME like the 81 mm), with its charges.</summary>
        public const long Munition_60mmMortarHe = 6026;
        /// <summary>⭐ IF-1 (I7) — the 120 mm mortar's HE bomb (library <c>"120mm mortar HE"</c>, by name), with its charges.</summary>
        public const long Munition_120mmMortarHe = 6027;
        /// <summary>⭐ IF-1 (I7) — the 105 mm howitzer's HE shell (library <c>"105mm howitzer HE"</c>, by name), with its charges.</summary>
        public const long Munition_105mmHowitzerHe = 6028;
        /// <summary>⭐ IF-1 (I7) — the 155 mm howitzer's HE shell (library <c>"155mm howitzer HE"</c>, by name), with its charges.</summary>
        public const long Munition_155mmHowitzerHe = 6029;
        /// <summary>⭐ <c>CE-2187</c> (DESIGN_Missiles_And_Ammo §3c, Weapon Systems §5c) — a Stinger-class MANPADS missile: an IR seeker
        /// (cone, flare rejection), air targets only, a proximity-fused fragmentation warhead (the library's <c>"Stinger warhead"</c>).</summary>
        public const long Munition_StingerMissile = 6030;
        /// <summary>⭐ <c>CE-2187</c> — an Igla-class MANPADS missile: slower, a smaller warhead, an older seeker (more easily decoyed).</summary>
        public const long Munition_IglaMissile = 6031;
        /// <summary>⭐ <c>CE-2190</c> (Weapon Systems §5c) — the ZU-23-2's 23 mm HE-I (the library's <c>"23mm HEI"</c>): no proximity fuze.</summary>
        public const long Munition_23mmHei = 6032;
        /// <summary>⭐ <c>CE-2190</c> — the ZU-23-2's 23 mm API (the library's <c>"23mm API"</c>).</summary>
        public const long Munition_23mmApi = 6033;
        /// <summary>⭐ <c>CE-2188</c> / <c>CE-1111</c> (BS-1-DESIGN §5.4c) — an aircraft's IR decoy FLARE: an expendable (DIS 8.2.2), one
        /// round of the dispenser mount's loadout; it fools an <c>InfraRed</c> seeker.</summary>
        public const long Munition_Flare = 6034;
        /// <summary>⭐ <c>CE-2188</c> / <c>CE-1111</c> — a CHAFF bundle: an expendable (DIS 8.2.1); it fools a <c>Radar</c> seeker.</summary>
        public const long Munition_Chaff = 6035;
        /// <summary>⭐ <c>CE-3223</c> (civilians B-5, CV-9, R-3013) — a 40 mm BATON round (a less-lethal launcher's): a blunt hit that knocks
        /// a man down.</summary>
        public const long Munition_BatonRound = 6036;
        /// <summary>⭐ <c>CE-3223</c> — a STUN grenade (thrown, time fuze): stuns everyone its flash-bang reaches, no fragments.</summary>
        public const long Munition_StunGrenade = 6037;
        /// <summary>⭐ <c>CE-3223</c> — a thrown STONE (a rioter's): a blunt hit.</summary>
        public const long Munition_Stone = 6038;
        /// <summary>⭐ <c>CE-3219</c> part 3 (civilians B-5, CV-9) — a TEAR-GAS grenade (thrown, time fuze): leaves an irritant cloud that
        /// drifts on the wind (<c>AreaEffectCloud</c>, docs/DESIGN_Civilians_And_Crowd_Control.md §7.3b).</summary>
        public const long Munition_TearGasGrenade = 6039;
        /// <summary>⭐ <c>CE-3219</c> part 3 — a 40 mm TEAR-GAS canister (a less-lethal launcher's, impact): a larger irritant cloud.</summary>
        public const long Munition_TearGasCanister = 6040;
        /// <summary>⭐ <c>CE-3219</c> part 3 — a SMOKE grenade (thrown, time fuze): a cloud that blocks sight and hurts nobody.</summary>
        public const long Munition_SmokeGrenade = 6041;
        /// <summary>⭐ <c>CE-3231</c> (civilians B-9, AW-4; docs/DESIGN_Civilians_And_Crowd_Control.md §7.12 PI-3) — the soldier's PISTOL
        /// round, 9×19 ball: 18 per hit, 2 mm (a vest stops it).</summary>
        public const long Munition_Pistol9mm = 6042;
        /// <summary>⭐ <c>CE-3233</c> (civilians B-11b, AW-12; §7.13 ST-8) — an EXPLOSIVE CHARGE (a suicide vest, an IED, a car bomb's load): 8 kg
        /// and its shrapnel; its warhead is the reference library's entry of the same name (one formula for blast and fragments).</summary>
        public const long Munition_ExplosiveCharge = 6043;
        /// <summary>⭐ <c>CE-19037</c> — the sea drone charge's burst (the library's <c>"250 kg sea drone charge"</c>). ⛔ Permanent (6076 measured free on every origin branch, 2026-12-25).</summary>
        public const long Munition_SeaDroneCharge = 6076;

        /// <summary>⭐ <c>CE-13395</c> (R-4471; docs/DESIGN_Civilians_And_Crowd_Control.md §7.14c) — a HANDBAG while it lies on the ground: dropped, picked up, never thrown. ⛔ Permanent (6085 measured free
        /// on every origin branch, 2026-12-31).</summary>
        public const long Munition_Handbag = Fdp.Toolkit.Civilians.Bags.LyingType;
        /// <summary>⭐ <c>CE-13349</c> — the incendiary device's load: it IGNITES like the charge and blasts like almost nothing.</summary>
        public const long Munition_IncendiaryDevice = 6084;   // ⚠ 6077-6080 are the Flak 88 / howitzer / Hedp rounds, declared on ONE multi-constant line that a per-constant scan misses
        /// <summary>⭐ <c>CE-19040</c> — the rounds of the Flak 88, the M-10 and the Fennek's grenade launcher. ⛔ Permanent (6077–6080 measured free, 2026-12-25).</summary>
        public const long Munition_88mmHe = 6077, Munition_88mmAp = 6078, Munition_152mmHowitzerHe = 6079, Munition_40mmHedp = 6080;
        /// <summary>⭐ <c>CE-3901</c> (flame §9 W-7) — the WATER of a fire hose (a hand line) and of a fire engine's roof monitor. ⛔ Permanent wire values (6081, 6082 measured free on every origin branch, 2026-12-27).</summary>
        public const long Munition_HoseWater = 6081, Munition_MonitorWater = 6082;
        /// <summary>⭐⭐ <c>CE-3247</c> (civilians B-17, TC-1…TC-5, R-3016; docs/DESIGN_Civilians_And_Crowd_Control.md §7.17) — a THROWING HATCHET: a
        /// <c>Kinetic</c> round on the throw's arc (the stone's path), struck by the first body on its line; it lies where it lands and is
        /// picked up again. ⛔ No throwing knife: a knife is melee (R-3016).</summary>
        public const long Munition_ThrowingHatchet = 6044;
        /// <summary>⭐ <c>CE-3247</c> — a thrown SPEAR (a javelin — not the missile).</summary>
        public const long Munition_ThrowingSpear = 6045;
        /// <summary>⭐ <c>CE-3247</c> — a THROWING STAR.</summary>
        public const long Munition_ThrowingStar = 6046;
        /// <summary>⭐ <c>CE-7025</c> (City Battle §5, Indirect Fire IF-5) — the mortars' SMOKE bombs (60 / 81 / 120 mm): no blast, a screen where
        /// they land (an <c>AreaEffectCloud</c>, as the smoke grenade's, larger and longer), the HE bomb's charges. ⛔ Permanent wire values.</summary>
        public const long Munition_60mmMortarSmoke = 6047;
        public const long Munition_81mmMortarSmoke = 6048;
        public const long Munition_120mmMortarSmoke = 6049;
        /// <summary>⭐ <c>CE-4617</c> (B-2, RS-3; docs/designs/air-attack/DESIGN_Radar_SAM.md) — the RADAR SAM vehicle's missile: a radar seeker
        /// (wide cone, chaff only in its end-game), air targets only, a proximity-fused fragmentation warhead (the library's
        /// <c>"Radar SAM warhead"</c>). ⚠ The ids note named 6047 — taken by the mortar smoke on every lane (CE-7025) — so 6050. ⛔ Permanent wire value.</summary>
        public const long Munition_RadarSamMissile = 6050;
        /// <summary>⭐ CE-4624 (minefields §3a, MR-17) — the mines' bursts: anti-personnel, anti-tank, the line charge (registered in MS-T1 / MS-T4). ⛔ Permanent wire values.</summary>
        public const long Munition_MineAntiPersonnel = 6051;
        public const long Munition_MineAntiTank = 6052;
        public const long Munition_LineCharge = 6053;
        /// <summary>⭐⭐ <c>CE-10000</c> (air lane, AC-6 / AC-8; docs/designs/air-attack/DESIGN_Air_Combat.md §5b, §7) — the air-to-air missiles and the
        /// fighter guns: AIM-9X class (IR), AIM-120 class (radar), R-73 class (IR), R-77 class (radar), the M61's 20 mm HEI, the GSh-30-1's 30 mm HEI.
        /// A motor (boost then coast), a g limit that falls with speed², a 0.4 s steering lag — dodgeable by drag and a timely break. ⛔ Permanent wire values.</summary>
        public const long Munition_Aim9x = 6060;
        public const long Munition_Aim120 = 6061;
        public const long Munition_R73 = 6062;
        public const long Munition_R77 = 6063;
        public const long Munition_M61Hei = 6064;
        public const long Munition_Gsh30Hei = 6065;
        /// <summary>⭐⭐ <c>CE-4649</c> (bows, docs/designs/weapons/DESIGN_Bows_And_Crossbows.md BW-2…BW-6, BW-9, BW-12; R-4289) — an ARROW (6066) and a crossbow BOLT (6067): a
        /// <c>Kinetic</c> round on the arc (the hatchet's <c>Indirect</c> path, launched on the LOW solution), SILENT (<c>WarheadDto.Silent</c>, R-3100), STICKING where it
        /// stops (<c>MunitionVisualDto.Sticks</c>) and lying as a hand item for <see cref="ArrowLiesSeconds"/>. ⛔ Permanent wire values.</summary>
        public const long Munition_Arrow = 6066;
        public const long Munition_CrossbowBolt = 6067;
        /// <summary>⭐ <c>CE-4670</c> (VA-S5) — a vehicle's smoke DISCHARGER grenade (6068 free on every lane, <c>2026-11-19</c>).</summary>
        public const long Munition_VehicleSmokeGrenade = 6068;
        /// <summary>⭐ <c>CE-4635</c> FL-1 (R-3111; DESIGN_Flame_Weapons F-6) — a flamethrower's thickened FUEL (6069 free on every lane, <c>2026-11-19</c>): an
        /// incendiary jet <see cref="FlameReachM"/> long, 6° wide (half-angle), full intensity; what it lights burns 60 s. ⛔ A permanent wire value.</summary>
        public const long Munition_FlameFuel = 6069;
        /// <summary>⭐ <c>CE-3486</c> FL-2 (DESIGN_Flame_Weapons F-6, F-11) — a flame TANK's fuel (6070 free on every lane, <c>2026-11-19</c>): the same
        /// jet thrown <see cref="TankFlameReachM"/> by a pump, a little narrower; what it lights burns 60 s. ⛔ A permanent wire value.</summary>
        public const long Munition_TankFlameFuel = 6070;
        /// <summary>⭐ <c>CE-3487</c> FL-3 (DESIGN_Flame_Weapons F-5, §7b) — the Mk 77 FIREBOMB (napalm; 6071 free on every lane, <c>2026-11-19</c>): a free-fall
        /// incendiary canister that lays its fire in an ellipse <see cref="NapalmLengthM"/> × <see cref="NapalmWidthM"/> along the flight line, burning
        /// <see cref="NapalmBurnSeconds"/>, under a smoke cloud. No blast, no fragments. ⛔ A permanent wire value.</summary>
        public const long Munition_Mk77Firebomb = 6071;
        /// <summary>⭐ <c>CE-4634</c> D-1 (DESIGN_Dragon DR-4) — a DRAGON's FIRE: its breath as the flame's fuel (6072 free on every lane, <c>2026-11-19</c>) — a jet
        /// <see cref="DragonFireReachM"/> long, wider than a pump's (9°), burning what it lights 60 s. ⛔ A permanent wire value.</summary>
        public const long Munition_DragonFire = 6072;
        /// <summary>SD-S4b (DESIGN_Simulated_Devices sec 3.13b D-97) - the 9M14 MALYUTKA (AT-3 Sagger): a wire-guided MCLOS anti-tank missile (<c>GuidanceKind.Manual</c>, ~115 m/s, ~26 s). Permanent wire value.</summary>
        public const long Munition_MalyutkaMissile = 6073;
        /// <summary>SD-S6b (DESIGN_Simulated_Devices sec 3.13d D-118) - the GBU-12 Paveway II 500 lb laser-guided bomb: Mk-82 warhead + laser seeker (PRF 1688, cone 30 deg, 2 g). Permanent wire value.</summary>
        public const long Munition_Gbu12Bomb = 6074;
        /// <summary>SD-S4d (DESIGN_Simulated_Devices sec 3.13g D-176) - a Spike-LR class fire-and-forget ATGM with a wire data link (<c>GuidanceLink.Wire</c>): accepts Guide switches and retargeting in flight. Permanent wire value.</summary>
        public const long Munition_SpikeMissile = 6075;

        // ── from UrbanCombatTkbCatalog ──
        /// <summary>TKB type code for the CivilianCar template.</summary>
        public const long Urban_CivilianCar = 1002;
        /// <summary>⭐ <c>CE-13446</c> B-5 (📄 DESIGN_City_Pattern_Of_Life.md §8.5) — a HOUSEHOLD CAR: a civilian car with a civilian at the wheel whose default task is <c>CarTrip</c> (its own
        /// <c>TripLeg</c> says where it goes); made only by the household planner, ⛔ never by SUMO. 1057 measured unused on every branch `2027-01-02` (⛔ not 1003: CivilianChild, retired). The IG draws
        /// it as the civilian car.</summary>
        public const long Urban_HouseholdCar = 1057;
        /// <summary>⭐ AQ93 §12 T1 — the TRAFFIC car block 1050–1059 (SUMO drives these; kept clear of the sequential run): a hatchback.</summary>
        public const long Urban_TrafficHatchback = 1050;
        /// <summary>⭐ AQ93 T1 — a delivery van.</summary>
        public const long Urban_TrafficVan = 1051;
        /// <summary>⭐ AQ93 T1 — a city bus.</summary>
        public const long Urban_TrafficBus = 1052;
        /// <summary>⭐ AQ93 T1 — a box truck.</summary>
        public const long Urban_TrafficTruck = 1053;
        /// <summary>⭐ CE-1457 (§6ad-3 TC3) — a sedan, an estate and an SUV: the passenger mix's own body styles.</summary>
        public const long Urban_TrafficSedan = 1054;
        public const long Urban_TrafficEstate = 1055;
        public const long Urban_TrafficSuv = 1056;
        /// <summary>TKB type code for the MilitaryAPC template.</summary>
        public const long Urban_MilitaryApc = 2001;
        /// <summary>TKB type code for the InfantrySoldier template.</summary>
        public const long Urban_InfantrySoldier = 2002;
        /// <summary>TKB type code for the Insurgent template.</summary>
        public const long Urban_Insurgent = 2003;
        /// <summary>⭐ <c>CE-1032</c> — an infantry soldier who also carries hand grenades (mount 1).</summary>
        public const long Urban_Grenadier = 2004;
        /// <summary>⭐ <c>CE-1032</c> — an 81 mm mortar team (one mount, indirect).</summary>
        public const long Urban_MortarTeam = 2005;
        /// <summary>⭐ M5 (DESIGN_Missiles_And_Ammo §5) — an anti-tank team with a Javelin (fire-and-forget, top attack) and a rifle.</summary>
        public const long Urban_JavelinTeam = 2006;
        /// <summary>⭐ M5 — an anti-tank gunner with NLAWs (fire-and-forget, short range) and a rifle.</summary>
        public const long Urban_NlawGunner = 2007;
        /// <summary>⭐ <c>CE-3220</c> part 2 (Civilians §7.2b) — an UNARMED FIGHTER: an Infantry-class person (3.1.*.1, a combatant by STATUS —
        /// AW-21) with no weapon and no brain. The stand-in the retired 1001 used to play by accident (an unclassed LandPerson), now explicit.</summary>
        public const long Urban_UnarmedFighter = 2008;
        /// <summary>⭐ <c>CE-2260</c> BC-4 (CB-71) — an ASSAULT RIFLEMAN: the InfantrySoldier plus stun grenades (mount 1) and M67 (mount 2) — what
        /// the clearing demos field, so the room drill can bang a room out. 📄 docs/designs/group-maneuvers/DESIGN_Building_Clearing.md §7.3.</summary>
        public const long Urban_AssaultRifleman = 2009;
        /// <summary>⭐ CE-3510 (training §22 RW-1 / RW-5, R-3122) — a TRAINEE BODY: the InfantrySoldier's body, senses, injury and brain tier with NO weapon of his
        /// own — the replica's weapon is a separate weapon entity carried in his HANDS (seat 1), made in his deploy batch. 2017 measured free on every lane 2026-12-01.</summary>
        public const long Urban_TraineeBody = 2017;
        /// <summary>⭐ <c>CE-4648</c> (OF-10, docs/designs/person-looks/DESIGN_Person_Outfits.md) — a Middle-East FIGHTER with a rifle: the Insurgent's body,
        /// senses, temperament and brain in the local dress of <see cref="OutfitCatalog.MiddleEastFighter"/>.</summary>
        public const long Urban_MiddleEastFighter = 2010;
        /// <summary>⭐ <c>CE-4648</c> — a Middle-East machine gunner: a man-portable machine gun (the PKM class) as his mount 0.</summary>
        public const long Urban_MiddleEastMachineGunner = 2012;
        /// <summary>⭐ <c>CE-4648</c> (R-1066) — the Afghan fighters (the insurgent template in <see cref="OutfitCatalog.AfghanFighter"/>): a rifleman, an RPG + rifle, a machine gunner (PKM class).</summary>
        public const long Urban_AfghanFighter = 2019;
        public const long Urban_AfghanFighterRpg = 2020;
        public const long Urban_AfghanMachineGunner = 2021;
        /// <summary>⭐ <c>CE-4649</c> (bows BW-12, docs/designs/weapons/DESIGN_Bows_And_Crossbows.md) — an ARCHER (a bow, 20 arrows) and a CROSSBOWMAN (15 bolts): the insurgent
        /// template (a soldier brain, no armour) in everyday clothes, with the weapon of <see cref="Bow"/> / <see cref="Crossbow"/>. Silent: no shot sound (BW-9).</summary>
        public const long Urban_Archer = 2013;
        public const long Urban_Crossbowman = 2014;
        /// <summary>⭐ <c>CE-4635</c> FL-1 (R-3111) — the man-portable flamethrower man (2022 free on every lane, <c>2026-11-19</c>). ⛔ A permanent wire value.</summary>
        public const long Urban_FlamethrowerSoldier = 2022;
        /// <summary>⭐ <c>CE-2562</c> — the regular infantry machine gunner: the InfantrySoldier with the squad's machine gun (2028 measured free repo-wide, 2026-12-14; ⛔ a permanent wire value).</summary>
        public const long Urban_InfantryMachineGunner = 2028;
        /// <summary>⭐ <c>CE-3890</c> (coordinator K-5) — the InfantrySoldier with a HUMAN field of view (200°) instead of the type's 360°: what <c>ld-sentry-surprise</c>
        /// authored as a <c>PerceptionReceptor</c> block, which CE-168 ignores on load (DESIGN_Entity_State_Sourcing §3.0). ⚠ LD-4 (narrow every human to ~200°) makes it
        /// 2002 again. 2029 measured free on every lane, 2026-12-26; ⛔ a permanent wire value.</summary>
        public const long Urban_InfantrySoldierHumanEyes = 2029;
        /// <summary>⭐ <c>CE-13391</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — a GANG MEMBER in street clothes: the insurgent template (a soldier brain, no armour, obeys little)
        /// with a rifle (2030) or a pistol (2031). 2030 and 2031 measured free on every lane 2026-12-31; ⛔ permanent wire values.</summary>
        public const long Urban_GangMember = 2030;
        public const long Urban_GangMemberPistol = 2031;
        /// <summary>⭐ <c>CE-4649</c> (BW-11) — the ARCHERY TARGET prop: a straw boss on a stand (a thin box with an <see cref="ArcheryTargetDto"/> scoring face).</summary>
        public const long Urban_ArcheryTarget = 2015;
        /// <summary>⭐ B-2 (CE-4798; marksmanship §15 B2-5) — the SCORING-FACE targets, beside 2015 (2023…2027 measured free on every lane's catalogue, repo-wide, <c>2026-12-02</c>; ⛔ permanent wire values): a round 10-ring face, a full and a half silhouette, a head target, a no-shoot silhouette.</summary>
        public const long Urban_RoundTenRing = 2023;
        public const long Urban_FullSilhouette = 2024;
        public const long Urban_HalfSilhouette = 2025;
        public const long Urban_HeadTarget = 2026;
        public const long Urban_NoShootSilhouette = 2027;

        // ── from CivilianTkbCatalog ──
        public const long Civilian_AdultMale = 1101;
        public const long Civilian_AdultFemale = 1102;
        public const long Civilian_Child = 1103;
        public const long Civilian_Elderly = 1104;
        /// <summary>⭐ <c>CE-4648</c> (R-1066) — Afghan civilians: man, woman, boy, girl, elderly man, elderly woman (<see cref="OutfitCatalog.AfghanMan"/> …).</summary>
        public const long Civilian_AfghanMan = 1111;
        public const long Civilian_AfghanWoman = 1112;
        public const long Civilian_AfghanBoy = 1113;
        public const long Civilian_AfghanGirl = 1114;
        public const long Civilian_AfghanElderlyMan = 1115;
        public const long Civilian_AfghanElderlyWoman = 1116;
        /// <summary>⭐ <c>CE-3902</c> (flame §9 W-7) — a FIREFIGHTER: a civilian man with a hand line (a water cannon, munition <see cref="Munition_HoseWater"/>). ⛔ Permanent wire value (1117 measured free on every origin branch, 2026-12-27).</summary>
        public const long Civilian_Firefighter = 1117;
        /// <summary>⭐ <c>CE-3924</c> (unreal-ig's city models ②D) — a PARAMEDIC: an unarmed civilian man, the ambulance's crew. ⛔ Permanent wire value (1118 measured free on every origin branch, 2026-12-29).</summary>
        public const long Civilian_Paramedic = 1118;
        /// <summary>⭐ <c>CE-13396</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — a ROBBER: a civilian man like any other, with a pistol hidden on him. ⛔ Permanent wire value (1119 measured free on every lane 2026-12-31).</summary>
        public const long Civilian_Robber = 1119;
        public const long Civilian_MiddleEastMan = 1105;
        public const long Civilian_MiddleEastWoman = 1106;
        public const long Civilian_MiddleEastBoy = 1107;
        public const long Civilian_MiddleEastGirl = 1108;
        public const long Civilian_MiddleEastElderlyMan = 1109;
        public const long Civilian_MiddleEastElderlyWoman = 1110;
        public const long Security_Shield = 1201;
        public const long Security_Baton = 1202;
        public const long Security_Launcher = 1203;
        /// <summary>⭐ <c>CE-13351</c> (DESIGN_Urban_Incident_Response §19.1) — the PATROL POLICEMAN: the crew of a police car (the cruiser 178, the Defender 166, the
        /// police station's cars) — the <c>Security</c> template's non-lethal law-enforcement man with a SIDEARM and patrol dress, no shield or riot kit; he obeys the
        /// dispatch HQ's cordon (CE-3928). 1204 measured free on every lane 2026-12-30.</summary>
        public const long Security_Patrol = 1204;
        /// <summary>⭐ <c>CE-13391</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §15) — an ARMED RESPONSE officer: the police's rifleman. The <c>Security</c> template's man (non-lethal ROE
        /// that danger to himself or to others lifts) with a soldier's rifle, sidearm and soldier SOP, so a team of them runs the infantry squad's plays. 1205 measured free on every lane 2026-12-31.</summary>
        public const long Security_ArmedResponse = 1205;

        // ⭐ CE-6559 — and the presentation types: effects (71xx), sounds (73xx), the map camera (7201).

        // ── from EffectTkbCatalog ──
        public const long Effect_MuzzleFlashSmall = 7101;
        public const long Effect_MuzzleFlashMedium = 7102;
        public const long Effect_MuzzleFlashLarge = 7103;
        public const long Effect_ExplosionSmall = 7111;
        public const long Effect_ExplosionMedium = 7112;
        public const long Effect_ExplosionLarge = 7113;
        /// <summary>⭐ CE-1231 (docs/DESIGN_Visual_Effects.md §11 CH-1, R-1016) — the burst of 5 kg of explosive and more: an IED, a suicide vest, a
        /// car bomb, a 155 mm shell, a bomb.</summary>
        public const long Effect_ExplosionHuge = 7114;
        /// <summary>⭐ CE-4145 (docs/DESIGN_Visual_Effects.md §12 K-2) — the dust puff of an INERT (kinetic) round: a 12.7 mm / 25 mm AP (medium), an
        /// APFSDS (large). Not an explosion — dust.</summary>
        public const long Effect_ImpactPuffMedium = 7115;
        public const long Effect_ImpactPuffLarge = 7116;
        public const long Effect_DecalSmall = 7121;
        public const long Effect_DecalMedium = 7122;
        public const long Effect_DecalLarge = 7123;
        /// <summary>⭐ CE-4145 (§12 K-2) — the mark of an inert round: a bullet hole (8 cm for a 12.7 mm) and a gouge (30 cm for an APFSDS).</summary>
        public const long Effect_DecalHoleMedium = 7124;
        public const long Effect_DecalGouge = 7125;
        public const long Effect_Tracer = 7131;
        /// <summary>⭐ W3 (docs/DESIGN_Visual_Effects.md §7 VE-P) — what a destroyed vehicle burns with: flames ≈ 60 s, smoke ≈ 180 s
        /// fading (U6: "Durations ok").</summary>
        public const long Effect_Fire = 7141;
        public const long Effect_Smoke = 7151;
        /// <summary>⭐ CE-1090 (docs/DESIGN_Map_3D_Mode.md §6n N-4) — the dust thrown BEHIND a recoilless launcher, and the ground blast round a
        /// howitzer when it fires.</summary>
        public const long Effect_Backblast = 7161;
        public const long Effect_GunBlast = 7162;
        /// <summary>⭐ CE-1115 (docs/DESIGN_Visual_Effects.md §9) — a decoy flare burning as it falls, and a chaff cloud.</summary>
        public const long Effect_Flare = 7171;
        public const long Effect_ChaffCloud = 7172;
        /// <summary>⭐ CE-4618 (radar SAM U-2, docs/designs/air-attack/DESIGN_Radar_SAM.md §5) — a SAM's LAUNCH: the booster's flash at the canister's mouth (the round's
        /// <c>Effect.Set.MuzzleFlash</c>, anchored to the muzzle like every flash) and the puff of smoke it leaves there (<c>FiringBlast.Launch</c>, ui).</summary>
        public const long Effect_MissileLaunchFlash = 7173;
        public const long Effect_MissileLaunchSmoke = 7174;
        /// <summary>⭐ CE-4635 (docs/designs/weapons/DESIGN_Flame_Weapons.md §8 U-5) — a flamethrower's JET: drawn from STATE (<c>FlameJets.TryGet</c>), never spawned
        /// as an effect entity; this type only carries its look (colour, the muzzle-end size in metres).</summary>
        public const long Effect_FlameJet = 7175;
        /// <summary>⭐ CE-3901 look (flame weapons §9.7) — a water stream, drawn from state like the flame jet. 7176 (checked free on every lane, 2026-12-27).</summary>
        public const long Effect_WaterStream = 7176;

        // ── from SoundTkbCatalog ──
        public const long Sound_ShotSmall = 7301;
        public const long Sound_ShotMedium = 7302;
        public const long Sound_ShotLarge = 7303;
        public const long Sound_ShotFarSmall = 7304;
        public const long Sound_ShotFarMedium = 7305;
        public const long Sound_ShotFarLarge = 7306;
        public const long Sound_Burst = 7307;
        public const long Sound_ExplosionSmall = 7311;
        public const long Sound_ExplosionMedium = 7312;
        public const long Sound_ExplosionLarge = 7313;
        /// <summary>⭐ CE-1231 (DESIGN_Visual_Effects §11 CH-1) — the bang of the huge burst (<see cref="Effect_ExplosionHuge"/>).</summary>
        public const long Sound_ExplosionHuge = 7314;
        public const long Sound_BulletPass = 7321;
        public const long Sound_ImpactSoft = 7331;
        public const long Sound_ImpactHard = 7332;
        public const long Sound_Footsteps = 7341;
        public const long Sound_WheeledEngine = 7342;
        public const long Sound_TrackedEngine = 7343;
        public const long Sound_Rotor = 7344;
        public const long Sound_Jet = 7345;
        public const long Sound_Reload = 7351;
        public const long Sound_EmptyClick = 7352;
        public const long Sound_Breathing = 7353;
        public const long Sound_Door = 7354;
        /// <summary>⭐ CE-4600 (B-3b, V-17) — a wall / fence broken by a vehicle (heard as far as the AI hears it, 300 m).</summary>
        public const long Sound_Crash = 7355;
        /// <summary>⭐ PM-E — the RUBBLE that falls with a <see cref="Sound_Crash"/> (the second clip of the pair; id 7376 checked free on every branch `2026-12-12`). The crash itself plays at <see cref="CrashPitch"/>, the rubble at <see cref="RubbleGain"/> of its level — as the Unreal client mixes them.</summary>
        public const long Sound_CrashRubble = 7376;
        /// <summary>⭐ PM-F — the footsteps by the ground under the mover (<see cref="Sound_Footsteps"/> is the dirt's): street, mud, sand, metal, glass; ids 7377…7381 checked free on every branch `2026-12-12`. Each sound is the four takes of its ground, one footfall a play.</summary>
        public const long Sound_FootStreet = 7377;
        public const long Sound_FootMud = 7378;
        public const long Sound_FootSand = 7379;
        public const long Sound_FootMetal = 7380;
        public const long Sound_FootGlass = 7381;
        /// <summary>⭐ PM-F — the flamethrower's ignition (when the jet lights) and cut-off (when it goes out); the hold is <see cref="Sound_FlameRoar"/>. Ids 7382, 7383. The ignition's own length (the model's <c>ign_s</c> less <c>xfade_s</c>) is when the hold fades in.</summary>
        public const long Sound_FlameIgnition = 7382;
        public const long Sound_FlameCutoff = 7383;
        /// <summary>⭐ PM-F — a burning wreck / building / ground-fire spot's crackle, a loop held per spot near the ear (id 7384 checked free).</summary>
        public const long Sound_FireBurning = 7384;
        /// <summary>⭐ CE-5034 (glass windows GW-3, D-8) — a pane shattering (the AI hears it at 150 m, <c>SoundEmissionSystem</c>).</summary>
        public const long Sound_Glass = 7356;
        /// <summary>⭐ CE-4635 (flame weapons §8) — a flamethrower's roar, a LOOP held while its jet is lit (<c>SoundSources.Movers</c>); id checked free on every lane's catalogue.</summary>
        public const long Sound_FlameRoar = 7357;
        /// <summary>⭐ CE-4634 (DESIGN_Dragon §8.2 S) — a dragon's wingbeat whoosh, its roar, its dying roar (one-shots, <c>SoundSources.Dragons</c>); ids checked free on every lane's catalogue `2026-11-19`.</summary>
        public const long Sound_DragonWhoosh = 7358;
        public const long Sound_DragonRoar = 7359;
        public const long Sound_DragonDeathRoar = 7360;
        /// <summary>⭐ PM-B (R-1065 design §2) — the automatic weapons' ROUND + TAIL sounds, each a measured model (rounds played per shot event, the tail when the rounds stop): a weapon's <c>SoundSetDto.Burst</c> names one;
        /// ids 7366…7370 checked free on every branch's catalogue `2026-12-12`. 7307 (<see cref="Sound_Burst"/>) is the default (the M4).</summary>
        public const long Sound_BurstRifleAk = 7366;
        public const long Sound_BurstMgM240 = 7367;
        public const long Sound_BurstMgHeavy = 7368;
        public const long Sound_BurstSmg = 7369;
        public const long Sound_BurstAutocannon = 7370;
        /// <summary>⭐ PM-C (PM-6, PM-7) — the RUN loops of the movers (a mover holds its idle loop and its run loop, gains by speed): wheeled, tracked, rotor; and the jet's cruise and full-power loops
        /// (the jet's idle is <see cref="Sound_Jet"/>). Ids 7371…7375 checked free on every branch `2026-12-12`.</summary>
        public const long Sound_WheeledRun = 7371;
        public const long Sound_TrackedRun = 7372;
        public const long Sound_RotorRun = 7373;
        public const long Sound_JetCruise = 7374;
        public const long Sound_JetFull = 7375;
        /// <summary>⭐ R-1066 (§2a) — the single SHOTS of the weapons that have their own model: a pistol, an AK-class rifle, a howitzer (a sniper's is <see cref="Sound_ShotMedium"/>, already <c>single_sniper</c>). Ids 7385…7387 checked free on every branch `2026-12-13`.</summary>
        public const long Sound_ShotPistol = 7385;
        public const long Sound_ShotRifleAk = 7386;
        public const long Sound_ShotHowitzer = 7387;
        /// <summary>⭐ R-1066 (§2a) — the WEAPON sound types: a hidden TKB type per weapon class, each carrying the <see cref="SoundSetDto"/> (its shot and its burst) of the weapons of that class; a mount names one by
        /// <c>WeaponGuid</c> or, for the built-in weapons, by its <c>WeaponType</c> name (<see cref="WeaponTypeOf(WeaponMountDto?)"/>). Ids 7388…7395 checked free on every branch `2026-12-13`.</summary>
        public const long Sound_WeaponAk = 7388;
        public const long Sound_WeaponMgM240 = 7389;
        public const long Sound_WeaponMgHeavy = 7390;
        public const long Sound_WeaponSmg = 7391;
        public const long Sound_WeaponAutocannon = 7392;
        public const long Sound_WeaponPistol = 7393;
        public const long Sound_WeaponSniper = 7394;
        public const long Sound_WeaponHowitzer = 7395;
        /// <summary>⭐ CE-13297 — an emergency vehicle's siren loop. Id 7396 checked free on every lane `2026-12-29`.</summary>
        public const long Sound_Siren = 7396;
        public const long Sound_Wind = 7361;
        public const long Sound_Birds = 7362;
        public const long Sound_Insects = 7363;
        public const long Sound_Town = 7364;
        public const long Sound_BattleRumble = 7365;

        // ── from MapCameraTkb ──
        /// <summary>The camera entity's TKB type (next to the effect types, 7101–7131).</summary>
        public const long MapCamera = 7201;

        // ── a computed BLOCK (no constant per member) ──
        /// <summary>The first voice-line id: voice <c>v</c>, line <c>l</c> is <c>Voice_First + v·VoiceTkbCatalog.Lines + l</c> (<c>VoiceTkbCatalog.ClipOf</c>) — the lines are made by the
        /// catalogue from its voices × spoken kinds, so the block, not each line, is named here.</summary>
        public const long Voice_First = 7400;

        // ── from FunTkbCatalog ──
        /// <summary>The Native American warrior — the next free person type after the archer (2013), crossbowman (2014) and archery target (2015), measured free on every lane 2026-11-17.</summary>
        public const long Fun_NativeWarrior = 2016;
    }
}
