namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// Single source of truth for behavior identity names. Referenced instead of raw
    /// string literals so a typo is a compile error, not a silent <c>BehaviorHash.FromName</c>
    /// mismatch.
    /// </summary>
    public static class BehaviorNames
    {
        public const string MoveToLocation = "MoveToLocation";
        public const string FollowRoute = "FollowRoute";
        public const string JoinFormation = "JoinFormation";
        public const string Idle = "Idle";
        public const string WanderMilitary = "WanderMilitary";
        public const string FireAtTarget = "FireAtTarget";
        public const string HullDownAttackRun = "HullDownAttackRun";
        /// <summary>⭐ CE-2132 — the danger-crossing tree (its blueprint twin is DangerCrossingBp); takes <c>DangerCrossingParams</c>.</summary>
        public const string DangerCrossing = "DangerCrossing";
        public const string PlatoonHillAttack = "PlatoonHillAttack";
        public const string InfantryCombat = "InfantryCombat";
        public const string Ambush = "Ambush";
        public const string ConvoyEscort = "ConvoyEscort";
        public const string DefendArea = "DefendArea";
        /// <summary>⭐ CE-472 — the tactical intent a commander sends a tank; mapped to <see cref="HullDownAttackRun"/>.</summary>
        public const string HullDownAttack = "HullDownAttack";
        /// <summary>⭐ Buildings 5d-2 — walk to a door, unlock it, open it, walk through (the curated door test behaviour, R-223).</summary>
        public const string DoorLocksmith = "DoorLocksmith";
        /// <summary>⭐ Buildings Stage 6 (<c>CE-1032</c>, W-8) — fire a mount at a ground point (a thrown grenade, a mortar).</summary>
        public const string FireAtPoint = "FireAtPoint";
        /// <summary>⭐ WL-4 L-8 — keep the gun on the top threat without firing (DESIGN_Weapon_Layers §5f).</summary>
        public const string TrackTarget = "TrackTarget";
        /// <summary>⭐ <c>CE-1032</c> — a TEST behaviour: hold a posture (stand, crouch, lie) and do nothing else — a target for the warhead demos.</summary>
        public const string HoldStance = "HoldStance";
        /// <summary>⭐ <c>CE-3136</c> P-8 (D10) — the window duel: <c>PeekAndFire</c> with a shape — <c>window</c> (A: stance peeks, rotates
        /// windows) or <c>street</c> (B: step peeks round a cover, suppresses and bounds). 📄 docs/DESIGN_Peek_And_Fire.md §8.4.</summary>
        public const string WindowDuel = "WindowDuel";

        /// <summary>⭐ CE-3160 (R-266) — the library's combat posture, a C#-built tree (DESIGN_Decision_Layer §3.3h).</summary>
        public const string CombatPosture = "CombatPosture";

        /// <summary>⭐ CE-3160 / CE-507 D2 (a) (R-264) — a squad commander's bounding overwatch (DESIGN_Squad_Wiring §6).</summary>
        public const string BoundingOverwatch = "BoundingOverwatch";

        /// <summary>⭐ CE-2123 — a squad commander's suppress-and-manoeuvre: base of fire + flank + assault through (DESIGN_Squad_Tactics §3).</summary>
        public const string SuppressAndManeuver = "SuppressAndManeuver";
        /// <summary>⭐ <c>CE-13049</c> / <c>CE-13018</c> — the squad gets into a trench the enemy holds and clears it (Trench Fighting §4; stage A: into it).</summary>
        public const string TrenchClear = "TrenchClear";

        /// <summary>⭐ CE-2436 AU-1 (A-1) — a squad commander's base of fire: hold at the support point and keep SUSTAINED fire on the REPORTED
        /// posts, seen or not (DESIGN_Assault_Under_Fire §5).</summary>
        public const string SupportByFire = "SupportByFire";

        /// <summary>⭐ CE-2436 AU-3 (A-1 at the company) — a platoon's base of fire: each squad <c>SupportByFire</c> on the same posts, spread across the
        /// line of fire; SET once every squad is (DESIGN_Assault_Under_Fire §9.3).</summary>
        public const string PlatoonSupportByFire = "PlatoonSupportByFire";

        /// <summary>⭐ CE-2436 AU-4 (A-4) — a vehicle's support by fire: to a stand-off point, then the exposure cycle from cover, relocating after
        /// each engagement; it never leads across the open (DESIGN_Assault_Under_Fire §9.4).</summary>
        public const string VehicleSupportByFire = "VehicleSupportByFire";

        /// <summary>⭐ CE-2436 AU-5 (A-6) — a company's DRONE TEAM in the attack: its recon drone circles the objective (its sightings are the target
        /// list), its operator flies the armed drones at the reported posts (DESIGN_Assault_Under_Fire §9.6).</summary>
        public const string DroneTeam = "DroneTeam";

        /// <summary>⭐ CE-13112 (W&amp;B §10.11) — a landing force's top commander lands its STOWED squads: one <c>Lift</c> request up the chain to its ship, then
        /// Running until every squad is out of its boat (Failure after the give-up time).</summary>
        public const string AmphibiousAssault = "AmphibiousAssault";

        /// <summary>⭐ CE-13111 (W&amp;B §10.11) — a ship's boat WAVE (a group unit created with its boats): each boat to the lane, home once its squad is out.</summary>
        public const string BoatWave = "BoatWave";

        /// <summary>⭐ CE-2123 — go to a point firing at the top threat, no posture decision: a superior's MOVE order (DESIGN_Squad_Tactics §3.6).</summary>
        public const string AdvanceTo = "AdvanceTo";

        /// <summary>⭐ <c>CE-2123</c> S2 — the squad leader's reaction to contact: hold and return fire, decide once, run a drill.</summary>
        public const string ReactToContact = "ReactToContact";

        /// <summary>⭐ <c>CE-2123</c> S2 — the squad gets out of the enemy's sight, element covering element.</summary>
        public const string BreakContact = "BreakContact";

        /// <summary>⭐ <c>CE-2123</c> S2 — the squad holds where it stands and fights.</summary>
        public const string SquadHold = "SquadHold";

        /// <summary>⭐ <c>CE-2275</c> D-1 — the squad defends a position: posts per man, his arc toward the squad's sector, displacing under fire.</summary>
        public const string SquadDefend = "SquadDefend";
        /// <summary>⭐ <c>CE-2257</c> BC-1 — a squad clears one room (Battle Drill 6).</summary>
        public const string ClearRoom = "ClearRoom";
        /// <summary>⭐ <c>CE-2259</c> BC-3 (CB-57) — a squad clears a building room by room (Building Clearing §7.2).</summary>
        public const string ClearBuilding = "ClearBuilding";
        /// <summary>⭐ <c>CE-2374</c> (AQ104 B, R-2079) — a squad clears an AREA: its buildings one after another (Building Clearing §7.4).</summary>
        public const string ClearArea = "ClearArea";
        /// <summary>⭐ <c>CE-2257</c> BC-1 (CB-53) — a man opens a door, and breaches it when it is locked.</summary>
        public const string BreachDoor = "BreachDoor";
        /// <summary>⭐ CE-13445 Q4 — reserve a bay in an open lot (the muscle grants it).</summary>
        public const string ReserveBay = "ReserveBay";
        /// <summary>⭐ CE-13445 Q1 — drive to a place as a plain SUMO car on the road (the switch there and back).</summary>
        public const string TripBySumo = "TripBySumo";
        /// <summary>⭐ CE-13445 ③ — drive to a spot and leave the world there, only if it is a hidden place.</summary>
        public const string ParkHidden = "ParkHidden";
        /// <summary>⭐ CE-13445 Q4 — reserve an open-lot bay first, then drive to the lot.</summary>
        public const string ParkInLot = "ParkInLot";
        /// <summary>⭐ CE-13446 B-5 — a household car's own brain: it does what its TripLeg says (out and in traffic, into a garage, park hidden).</summary>
        public const string CarTrip = "CarTrip";
        /// <summary>⭐ CE-13446 — a control marker's behaviour: when each household drives and where to (City Director §9).</summary>
        public const string HouseholdPlanner = "HouseholdPlanner";

        /// <summary>⭐ <c>CE-2123</c> S3 — the squad marches to a point in File / Wedge / Line, falling back to file on the lead's trail.</summary>
        public const string SquadMarch = "SquadMarch";

        /// <summary>⭐ <c>CE-2294</c> CC-D (Command Chain §1, §6) — a platoon's task: its support squad moves to the support point; once
        /// that squad reports SET, its assault squad moves to the objective; done when the assault squad reports SET. An HSM.</summary>
        public const string PlatoonBound = "PlatoonBound";

        /// <summary>⭐ <c>CE-2294</c> CC-D — a platoon's reaction to a reported enemy element: every squad holds, until no such element is
        /// fresh in the platoon's picture (then the paused task resumes where it was).</summary>
        public const string PlatoonHold = "PlatoonHold";

        /// <summary>⭐ <c>CE-2276</c> E-1 (DA-E) — a platoon's task: each squad defends its point, the line squads each watch a slice of
        /// the engagement area and hold fire until an enemy is reported inside it. An HSM.</summary>
        public const string PlatoonDefend = "PlatoonDefend";

        /// <summary>⭐ <c>CE-2141</c> (D2) — an infantry squad fulfils the MOVE order: it marches there (Wedge, or File on a road).</summary>
        public const string InfantrySquadMove = "InfantrySquadMove";

        /// <summary>⭐ <c>CE-2141</c> (D2) — an infantry squad fulfils the HOLD order: it holds where it stands and fights, until told otherwise.</summary>
        public const string InfantrySquadHold = "InfantrySquadHold";

        /// <summary>⭐ <c>CE-2141</c> (D2) — an infantry squad fulfils the ATTACK order: suppress and manoeuvre on the named target.</summary>
        public const string InfantrySquadAttack = "InfantrySquadAttack";

        // ⭐ CE-2143 (D4-B) — the broad classes' order behaviours, so every entity the menu ordered before keeps its orders:
        //   Person (DIS Kind 3) and Platform (Kind 1), each over the behaviour the sender used to name directly.
        public const string PersonMove = "PersonMove";
        public const string PersonAttack = "PersonAttack";
        public const string PersonHold = "PersonHold";
        public const string PlatformMove = "PlatformMove";
        public const string PlatformAttack = "PlatformAttack";
        public const string PlatformHold = "PlatformHold";

        /// <summary>⭐ <c>CE-2165</c> V4 — a LAND vehicle (DIS 1.1) fulfils the ATTACK order: it fights from cover — hide, expose, fire,
        /// withdraw (DESIGN_Vehicle_Exposure_Cycle §4). More specific than <see cref="PlatformAttack"/>.</summary>
        public const string LandPlatformAttack = "LandPlatformAttack";

        /// <summary>⭐ <c>CE-2165</c> V4 — the library vehicle behaviour: the exposure cycle against the top threat.</summary>
        public const string VehicleFightFromCover = "VehicleFightFromCover";

        /// <summary>⭐ <c>CE-2165</c> V8 — a vehicle with a drone about: under overhead cover, else keep moving; fire at it when seen.</summary>
        public const string ShelterFromAir = "ShelterFromAir";

        /// <summary>⭐ <c>CE-2191</c> (Air Ops §7f) — a unit with an air-defence weapon stands and fires at the aircraft it sees.</summary>
        public const string EngageAircraft = "EngageAircraft";

        /// <summary>⭐ <c>CE-4617</c> (DESIGN_Radar_SAM RS-5) — a radar SAM: radar on, a salvo at the aircraft it tracks, then radar off and relocate.</summary>
        public const string RadarSamEngage = "RadarSamEngage";

        /// <summary>⭐ <c>CE-1056</c> I-2d — a soldier walks to a vehicle and boards it (DESIGN_Entity_Interactions §7.3).</summary>
        public const string Embark = "Embark";
        /// <summary>⭐ <c>CE-2176</c> (Weapon Systems §4b) — walk to a crew weapon and take its Gunner seat.</summary>
        public const string ManWeapon = "ManWeapon";
        /// <summary>⭐ WS-6 (Weapon Systems §10) — a soldier sets a weapon system up: puts it down if he carries it, mans it, deploys it.</summary>
        public const string SetUpWeapon = "SetUpWeapon";
        /// <summary>⭐ WS-6 (Weapon Systems §10) — a soldier packs his weapon system up (Stowed) and steps off it.</summary>
        public const string PackUpWeapon = "PackUpWeapon";
        /// <summary>⭐ WS-6 (Weapon Systems §10) — a soldier picks a portable weapon system up and carries it (one-man; two-man is T-c, later).</summary>
        public const string CarryWeapon = "CarryWeapon";
        /// <summary>⭐ WS-6 (Weapon Systems §10, R-278 <c>&lt;Class&gt;&lt;Order&gt;</c>) — a weapon system's ATTACK: it fights the named
        /// target from where it stands (it cannot move) until the target is down.</summary>
        public const string WeaponSystemAttack = "WeaponSystemAttack";
        /// <summary>⭐ WS-6 (Weapon Systems §10, W-E) — a weapon system's HOLD: it stays and fires at whatever threat comes (an automatic
        /// turret's standing behaviour) — not <c>Idle</c>.</summary>
        public const string WeaponSystemHold = "WeaponSystemHold";

        /// <summary>⭐ <c>CE-1056</c> I-2d — a passenger leaves its vehicle, beside the hull (DESIGN_Entity_Interactions §7.3).</summary>
        public const string Disembark = "Disembark";
        /// <summary>⭐ CE-3759 — stand up from a seat of a vehicle with a cabin or a deck (he stays aboard, standing).</summary>
        public const string StandUp = "StandUp";
        /// <summary>⭐ CE-3759 — take a free seat of the vehicle he stands in.</summary>
        public const string SitDown = "SitDown";
        /// <summary>⭐ CE-3761 — a passenger in a bus under fire: to the floor, then out by the door away from the fire.</summary>
        public const string PassengerUnderFire = "PassengerUnderFire";
        /// <summary>⭐ CE-13149 — a boat fights another boat: the range band, both guns bearing, never stopped, the jink, the enemy's blind arc, breaking off.</summary>
        public const string BoatDuel = "BoatDuel";

        /// <summary>⭐ <c>CE-2152</c> C-b — a soldier walks to a man who is down, drags (or carries) him to a point and puts him down
        /// (DESIGN_Entity_Interactions §7.4.10).</summary>
        public const string CarryCasualty = "CarryCasualty";

        /// <summary>⭐ <c>CE-13374</c> — a firefighter raises a ladder to a window of the storey a hurt man lies on, climbs in and carries him down it
        /// (DESIGN_Living_City_Everyday_Calls §10).</summary>
        public const string LadderRescue = "LadderRescue";
        /// <summary>⭐ <c>CE-13381</c> (Everyday Calls §12) — robs a passer-by of the bag at gunpoint, then runs and hides.</summary>
        public const string StreetRobbery = "StreetRobbery";
        /// <summary>⭐ <c>CE-13391</c> — an armed response team's commander at an incident with shooting.</summary>
        public const string ArmedResponse = "ArmedResponse";
        /// <summary>⭐ <c>CE-13396</c> — a man takes a parked car that is not his and drives off.</summary>
        public const string StealCar = "StealCar";
        /// <summary>⭐ <c>CE-13396</c> — the small crimes of a place, at a low rate.</summary>
        public const string BackgroundCrimes = "BackgroundCrimes";

        /// <summary>⭐ <c>CE-2152</c> C-c (R-b) — hold and put rounds on a named contact, seen or not (DESIGN_Squad_Tactics §7.5).</summary>
        public const string Suppress = "Suppress";

        /// <summary>⭐ <c>CE-2152</c> C-c (R-c) — a commander's casualty care: the squad covers, the medic brings a man who is down to
        /// cover (DESIGN_Squad_Tactics §7.5).</summary>
        public const string CasualtyCare = "CasualtyCare";
        /// <summary>⭐ CE-2173 slice 3c — the squad brings in a man who is down (any man, a downed pilot too) and keeps him carried.</summary>
        public const string SquadRecover = "SquadRecover";

        /// <summary>⭐ <c>CE-2158</c> F-b — a commander closes on an objective in contact by halves: one suppresses, the other rushes to
        /// cover, then they swap (DESIGN_Squad_Tactics §7.6).</summary>
        public const string FireAndMovement = "FireAndMovement";

        /// <summary>⭐ <c>CE-2159</c> X-b — a commander crosses a danger area: security watches the near side, the rest cross one pair
        /// at a time, watch from the far side, then security follows (DESIGN_Squad_Tactics §7.7).</summary>
        public const string SquadDangerCrossing = "SquadDangerCrossing";

        /// <summary>⭐ <c>CE-1056</c> I-2d — the squad gets out of its vehicles; done when nobody is aboard (DESIGN_Squad_Tactics §5a).</summary>
        public const string SquadDismount = "SquadDismount";

        /// <summary>⭐ <c>CE-2173</c> slice 3 (B10, R-2015) — the squad boards one vehicle; done when every live member is aboard it
        /// (docs/designs/air-attack/DESIGN_Air_Operations.md §9).</summary>
        public const string SquadEmbark = "SquadEmbark";

        /// <summary>⭐ <c>CE-2173</c> slice 3 (B8) — the squad RIDES: every live member is aboard a vehicle; it does nothing, keeps the task
        /// paused, and ends the moment somebody is out (Air Operations §9b).</summary>
        public const string SquadRide = "SquadRide";

        /// <summary>⭐ <c>CE-2173</c> slice 3 — a soldier carrying a casualty seats him in a vehicle, then boards it himself (Air Operations §9).</summary>
        public const string LoadCasualty = "LoadCasualty";

        /// <summary>⭐ <c>CE-13318</c> (Living City S5 row 2, PD-3) — a bearer picks a man who is down UP and loads him into a vehicle: <c>PickUp</c> + <c>LoadCasualty</c>'s own two nodes. ⚠ <c>LoadCasualty</c> alone succeeds at once when the bearer carries nobody, so it cannot start a stretcher load.</summary>
        public const string StretcherToVehicle = "StretcherToVehicle";

        /// <summary>⭐ <c>CE-2173</c> (B4, R-278) — MOVE for any aircraft: fly to the point at cruise height above the ground (Air Operations §7).</summary>
        public const string AirPlatformMove = "AirPlatformMove";

        /// <summary>⭐ <c>CE-2173</c> slice 5 (B4, R-278) — STRIKE for any aircraft: the one air attack on the order's point, the profile
        /// picked from the aircraft and its weapons (Air Operations §7, §9c).</summary>
        public const string AirPlatformStrike = "AirPlatformStrike";

        /// <summary>⭐ <c>CE-2173</c> slice 6c (B12–B14, R-278, R-2020) — ATTACK for any aircraft: the one air attack on the order's ENTITY —
        /// direct fire first, led at the moving target, passes until it is destroyed (Air Operations §9e).</summary>
        public const string AirPlatformAttack = "AirPlatformAttack";

        /// <summary>⭐ <c>CE-2176</c> IF-2 (FM-1, R-278) — STRIKE for an artillery battery: the virtual battery commander's fire mission —
        /// every gun's aim point (the sheaf), its rounds and its fire time (time on target) (Indirect Fire §3.4).</summary>
        public const string ArtilleryUnitStrike = "ArtilleryUnitStrike";

        /// <summary>⭐ <c>CE-2176</c> IF-2 (FM-1, R-278) — STRIKE for one self-propelled gun: its rounds on the point (Indirect Fire §4).</summary>
        public const string SelfPropelledArtilleryStrike = "SelfPropelledArtilleryStrike";
        /// <summary>⭐ <c>CE-2176</c> IF-3 — a soldier observes and adjusts a battery's fire (ObserveFire).</summary>
        public const string PersonObserveFire = "PersonObserveFire";

        /// <summary>⭐ CE-3172 (R-270, M-7) — what a POSSESSED unit runs: the station's controls drive its body
        /// (DESIGN_Entity_Control §8b). Assigned by <c>PossessionSystem</c> at origin Possession only.</summary>
        public const string OperatorControl = "OperatorControl";

        /// <summary>⭐ CE-1118 H-1 (Airborne Insertion §6) — the squad goes down its hovering helicopter's ropes, one man per rope at a time,
        /// and takes a 360° ring round the rope point (on a roof, inside its outline).</summary>
        public const string SquadFastRope = "SquadFastRope";

        /// <summary>⭐ CE-1118 H-1 (§6) — the jumpmaster: the stick leaves one per second at each man's release point along the Drop leg,
        /// each with his landing point; then the squad assembles.</summary>
        public const string SquadAirborneExit = "SquadAirborneExit";
        /// <summary>⭐ CE-13157 (Airborne §10.10) — a team jumps and flies ONE canopy route in a stack, then assembles at its landing point.</summary>
        public const string CanopyTeamFlight = "CanopyTeamFlight";
        /// <summary>⭐ CE-13163 — a transport aircraft's drop run and release.</summary>
        public const string AirDrop = "AirDrop";
        /// <summary>⭐ CE-19004 (docs/designs/air-show/DESIGN_Air_Show.md) — a flight performs one item of an air show · one aircraft's part in it.</summary>
        public const string AirDisplay = "AirDisplay";
        public const string FlyDisplay = "FlyDisplay";

        /// <summary>⭐ CE-1118 H-1 (§6, D-22) — the squad rallies in a ring round a point once every man is down.</summary>
        public const string AssembleAfterDrop = "AssembleAfterDrop";

        /// <summary>⭐ CE-13164 (Airborne §11.14) — the unit's side of a drop from a transport aircraft: waits until every man under it has landed and is out of his harness.</summary>
        public const string AirborneJump = "AirborneJump";

        /// <summary>⭐ CE-13120 / CE-13121 (Small Boat Raids §7a) — a gunboat supports by fire from a station on water that sees the target.</summary>
        public const string BoatSupportByFire = "BoatSupportByFire";

        /// <summary>⭐ CE-2615 (DESIGN_Water_Jets_And_Firefighting §6) — a firefighter puts a burning house OUT: room by room, from where his hose's water lands inside each room.</summary>
        public const string Extinguish = "Extinguish";
        /// <summary>⭐ CE-2615 (Water_Jets §6.6) — a fire engine puts a house out with its riders: drive to a stand-off, the crew out, each man <c>Extinguish</c>, the roof monitor on the fire.</summary>
        public const string Firefight = "Firefight";

        /// <summary>⭐ CE-1118 H-3 (§6, D-24) — an aircraft's crew ejects (interaction action 11); Success once the aircraft is down.</summary>
        public const string Eject = "Eject";

        /// <summary>⭐ CE-1118 H-3 (§6, D-25) — a downed pilot, once out of his harness, gets away from the nearest known enemy into cover,
        /// goes prone and stays down.</summary>
        public const string EvadeAndSignal = "EvadeAndSignal";

        /// <summary>⭐ CE-2235 (civilians CIV-1, CV-3; DESIGN_Civilians_And_Crowd_Control §5d) — a civilian's one behaviour: his routine,
        /// alarm and casualty (slice 1), later panic, shelter, protest and riot — modes of one HSM, never types.</summary>
        public const string CivilianHsm = "CivilianHsm";
        /// <summary>⭐ <c>CE-2322</c> (AQ97 D, R-2062) — a civilian's fear reaction on ANY task: the alarm / panic / shelter / cower / casualty
        /// part of <see cref="CivilianHsm"/>, run by his SOP (<c>CivilianSop</c>) when his task is something else. Ends when he calms.</summary>
        public const string CivilianReact = "CivilianReact";
        /// <summary>⭐ <c>CE-4623</c> AB-4 (docs/designs/animals/DESIGN_Animals.md AN-1) — EVERY animal's one brain: graze, rest, alert, flee,
        /// recover; the species is data (its temperament); the species plays (dog, cat, riding horse) are states of it.</summary>
        public const string AnimalHsm = "AnimalHsm";
        /// <summary>⭐ <c>CE-13481</c> (docs/designs/animals/DESIGN_Sea_Animals.md) — the one brain of an animal in the water: a dolphin, a shark.</summary>
        public const string SeaAnimalHsm = "SeaAnimalHsm";
        /// <summary>⭐ <c>CE-2241</c> ① (AW-5, AW-21; docs/DESIGN_Civilians_And_Crowd_Control.md §5h.5) — lay every weapon down and raise the hands; after
        /// <c>Seconds</c> (0 = for good) take them up again and finish (the feint).</summary>
        public const string Surrender = "Surrender";
        /// <summary>⭐ <c>CE-13375</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375) — a person in CUSTODY: he stands, hands up (detained) or
        /// cuffed (restrained), and walks after whoever holds him. A reaction of the civilian standing orders; done when he is released.</summary>
        public const string Held = "Held";
        /// <summary>⭐ <c>CE-13375</c> (same design) — a policeman arrests a man already held: out of the car, challenge, cuff, search, walk him to the car, seat him in the back,
        /// board. Ordered by the HQ at an arrest incident, or by a patrol that sees a fight.</summary>
        public const string Arrest = "Arrest";
        /// <summary>⭐ <c>CE-13385</c> (S6 E17, the traffic stop) — the officer's half of a traffic stop: out, round the back to the driver's window, talk; a ticket
        /// and back to his car, or (a swerving car — a drunk driver) "out, hands up" and the arrest.</summary>
        public const string TrafficStopTalk = "TrafficStopTalk";
        /// <summary>⭐ <c>CE-13375</c> (same design) — a guard (or anyone) holds a man who has given up and phones it in, once.</summary>
        public const string HoldAndCall = "HoldAndCall";
        /// <summary>⭐ <c>CE-13378</c> (same design, §13) — a man quarrels with another and comes to blows, until he has had enough or the police stop it.</summary>
        public const string StreetFight = "StreetFight";
        /// <summary>⭐ <c>CE-13378</c> — a policeman breaks up a fight and arrests the one who keeps on.</summary>
        public const string BreakUpFight = "BreakUpFight";
        /// <summary>⭐ <c>CE-13379</c> (same design, §17) — a policeman looks for the animal that attacks people and shoots it while it does.</summary>
        public const string AnimalControl = "AnimalControl";
        /// <summary>⭐ <c>CE-13465</c> (same design, §17.3c) — a police car follows a large dangerous animal at a distance; nobody gets out.</summary>
        public const string FollowAnimal = "FollowAnimal";
        /// <summary>⭐ <c>CE-13465</c> — a helicopter circles the animal while the marksman in its open door shoots it, then flies home and lands.</summary>
        public const string AnimalHuntFromAir = "AnimalHuntFromAir";
        /// <summary>⭐ <c>CE-13465</c> — the marksman in the open door: he shoots the animal he was told of whenever he sees it, one aimed shot at a time.</summary>
        public const string ShootAnimal = "ShootAnimal";
        /// <summary>⭐ <c>CE-2239</c> part 2 (CV-11, FL-5; docs/DESIGN_Civilians_And_Crowd_Control.md §5j) — a policeman holds his post in
        /// the line, fires at the nearest Hostile within <c>Reach</c> (his ROE's force level picks the weapon) and strikes with the baton
        /// within arm's reach. The security types run it by default.</summary>
        public const string HoldTheLine = "HoldTheLine";
        /// <summary>⭐ <c>CE-13319</c> (PD-4; docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §22.1) — the police cordon: the
        /// commander plans an outer ring round the scene, puts one of his men on every road that crosses it facing OUT, fills a gap wider
        /// than <c>MaxGap</c>, and reports the scene secure once EVERY post is held.</summary>
        public const string SecureScene = "SecureScene";
        /// <summary>⭐ <c>CE-13364</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §9) — a police GROUP closes one lane round an accident: its officers
        /// stand at the two ends and wave the two sides past in turn.</summary>
        public const string CloseLane = "CloseLane";
        /// <summary>⭐ <c>CE-13364</c> — one officer at an end of a closed lane: he walks to his place, looks at his side and waves it on when it has its turn.</summary>
        public const string DirectTraffic = "DirectTraffic";
        /// <summary>⭐ <c>CE-13329</c> (MD-2; docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.6) — the civil medic at a
        /// scene: he searches, triages (the incapacitated first, then the wounded, nearest first) and treats each in turn until nobody is
        /// left; the dead, the already stabilised and anyone beside a fire are passed by.</summary>
        public const string MedicalResponse = "MedicalResponse";
        /// <summary>⭐ <c>CE-2238</c> part 4 (AW-11, AW-16; docs/DESIGN_Civilians_And_Crowd_Control.md §5h.7 CO-2) — put the carried weapon in a
        /// carry station: Hands (draw), Back (sling) or Hidden (conceal); hold still <c>Seconds</c>, then finish.</summary>
        public const string StationWeapon = "StationWeapon";
        /// <summary>⭐ <c>CE-2238</c> part 5 (AW-12, §5l BM-1) — he sets off the charge he carries.</summary>
        public const string DetonateCharge = "DetonateCharge";

        /// <summary>⭐ <c>CE-2360</c> (AQ102 I) — the grenade reflex <c>GrenadeDangerSystem</c> starts as a reaction: run clear, drop flat, or
        /// throw it back.</summary>
        public const string EvadeGrenade = "EvadeGrenade";
        /// <summary>⭐ <c>CE-2272</c> (TS-6, R-2034) — a man who broke under stress: away to a retreat point if he has one, else to ground —
        /// no fire — until he recovers. Started by <c>StressSystem</c> as a reaction (urgency Break).</summary>
        public const string Break = "Break";
        /// <summary>⭐ <c>CE-2241</c> ② (CV-14, §5m PV-4) — a police order: go at the point and strike the protesters within reach of it.</summary>
        public const string BatonCharge = "BatonCharge";
        /// <summary>⭐ <c>CE-2306</c> (DA-93, Defend &amp; Attack §8e) — the trigger man sets off a placed charge by phone when a hostile vehicle he
        /// sees is in its kill zone.</summary>
        public const string TriggerIed = "TriggerIed";
        /// <summary>⭐ CE-4621 M-5 (IM-2) — a vehicle rides its cargo charge to a spot, parks, arms its timer and puts its riders out.</summary>
        public const string ParkedBomb = "ParkedBomb";
        /// <summary>⭐ CE-4621 M-5 (IM-1) — a bike rides up to a target, passes it slowly while the pillion fires, and escapes at speed.</summary>
        public const string DriveBy = "DriveBy";
        /// <summary>⭐ CE-4621 M-6 (IM-5) — a commander's bikes converge on an objective from N directions, fight, then disperse on divergent routes to a rally point.</summary>
        public const string SwarmRaid = "SwarmRaid";
        /// <summary>⭐ CE-4650 NA-4 — the mounted CIRCLE RAID: a group play over riders, mirroring <see cref="SwarmRaid"/>.</summary>
        public const string CircleRaid = "CircleRaid";
        /// <summary>⭐ CE-4621 M-4 (MC-3) — a commander's bikes cross an exposed zone under a Dash: full speed, spaced, never stop, riders out at the edge.</summary>
        public const string GreyZoneDash = "GreyZoneDash";
        /// <summary>⭐ CE-4621 M-4 (MC-3, MC-4) — a bike's own dash: the legs at speed, the lookout's break across a diving drone, riders out at the end.</summary>
        public const string DashRide = "DashRide";
        /// <summary>⭐ CE-4624 MS-B1 — a unit or vehicle that set off a mine: halt, care in place, hold for the engineers (Halts | LeavesRoute).</summary>
        public const string MineStrike = "MineStrike";
        /// <summary>⭐ CE-4624 MS-B2 — an engineer sweeps toward a suspected point and traces the minefield's edge on swept-clear cells; marks it.</summary>
        public const string ReconMinefield = "ReconMinefield";
        /// <summary>⭐ CE-4624 MS-B3 — the mine clearer drives a lane with its plough / flail on (the engine clears the swath).</summary>
        public const string ClearLane = "ClearLane";
        /// <summary>⭐ CE-4624 MS-B3 — a squad crosses a cleared lane in single file along its axis.</summary>
        public const string CrossLane = "CrossLane";
        /// <summary>⭐ CE-4624 MS-B3 — a commander's breach: fire on the far side, smoke, the clearer cuts the lane, the assault crosses.</summary>
        public const string Breach = "Breach";
        /// <summary>⭐ CE-4624 MS-B4 — a squad whose route reaches a minefield halts short of it and calls the engineers.</summary>
        public const string MinefieldAhead = "MinefieldAhead";
        /// <summary>⭐ CE-2466 R6 — a squad whose route reaches ground a known enemy covers holds short of it; after a while it asks for fire support and reports the task failed.</summary>
        public const string CoveredByFireAhead = "CoveredByFireAhead";
        /// <summary>⭐ CE-4624 MS-B1 back-out (MR-5) — a man walks his own breadcrumbs back out of a minefield, then holds (his unit’s MineStrike orders it).</summary>
        public const string BackOut = "BackOut";
        /// <summary>⭐ CE-4622 K-2 (Checkpoint RM-2) — a vehicle drives INTO a body or a crowd: its avoidance skips the target, it may break a weak barrier, the car commits a Lethal act.</summary>
        public const string RamTarget = "RamTarget";
        /// <summary>⭐ CE-4622 K-4 (Checkpoint CP-1) — a squad mans a vehicle checkpoint: stopper, searchers, the overwatch MG and the reaction at their posts, watching the approach.</summary>
        public const string Checkpoint = "Checkpoint";
        /// <summary>⭐ CE-4622 K-6 (Checkpoint CP-4) — a stopped civilian answers "out, hands up": he gets out and stands with his hands up (a reaction).</summary>
        public const string ComplyAtCheckpoint = "ComplyAtCheckpoint";
        /// <summary>⭐ CE-4622 follow-up (R-2133) — a vehicle the checkpoint signals slows and stops at the line until it is let go (a reaction).</summary>
        public const string StopAtSignal = "StopAtSignal";
        /// <summary>⭐ CE-3454 (Motorcycle PF-3) — a man in an open FIRING seat (a pillion, a mounted archer, a pickup-bed rifleman) fires at an enemy he sees inside his seat's arc, from the seat (a reaction).</summary>
        public const string FireFromSeat = "FireFromSeat";
        /// <summary>⭐ <c>CE-2307</c> (CH-1, Squad Tactics §5b) — a carrier hit while it drives with troops aboard keeps going, out of the
        /// kill zone.</summary>
        public const string PushThrough = "PushThrough";
        /// <summary>⭐ <c>CE-2308</c> (SP-1, Indirect Fire §3.11) — an observer who picks his own target and calls fire on it, mission after
        /// mission.</summary>
        public const string SpotForFire = "SpotForFire";
        /// <summary>⭐ <c>CE-2311</c> (HQ-9, Command Chain §8d) — an aircraft searches an area for targets and attacks what it finds.</summary>
        public const string AirArmedSearch = "AirArmedSearch";
        /// <summary>⭐ <c>CE-2312</c> (HQ-6, Command Chain §8d) — the headquarters answers FireSupport and Reinforce with its assets.</summary>
        public const string SupportCommand = "SupportCommand";
        /// <summary>⭐ <c>CE-2277</c> DA-F (Defend &amp; Attack §8f) — the platoon attacks an AREA: base of fire, approach, assault, objective by
        /// objective, then consolidates.</summary>
        public const string PlatoonAttack = "PlatoonAttack";
        /// <summary>⭐ <c>CE-7023</c> (City Battle §6, §11 C-1b) — the company attacks through its objectives (phase lines) in order: a base of
        /// fire platoon, an assault platoon, a reserve that relieves a failing assault.</summary>
        public const string CompanyAttack = "CompanyAttack";
        /// <summary>⭐ <c>CE-7024</c> (City Battle §6, §11 C-1c) — the company defends a line: a block per platoon facing the threat, a reserve
        /// behind that reinforces a failing block, the whole company falls back to the next line when half its blocks fail.</summary>
        public const string CompanyDefend = "CompanyDefend";
        /// <summary>⭐ <c>CE-7012</c> (City Battle §11 V-2) — the bulldozer drives to an obstacle and pushes it away (CE-6003's damage seam).</summary>
        public const string ClearObstacle = "ClearObstacle";
        /// <summary>⭐ <c>CE-7029</c> (City Battle §11 R-1d) — every man of the squad takes overhead cover from a drone (the squad SOP's air row).</summary>
        public const string SquadShelterFromAir = "SquadShelterFromAir";
        /// <summary>⭐ <c>CE-7026</c> (City Battle §11 R-1a) — a drone operator launches his stock's drones one at a time at an area.</summary>
        public const string DroneOperator = "DroneOperator";
        /// <summary>⭐ <c>CE-7028</c> (City Battle §11 R-1c) — a recon drone circles an area and watches it.</summary>
        public const string DroneRecon = "DroneRecon";

        /// <summary>⭐ <c>CE-13317</c> (Living City S5, PD-1 / IR-21; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §23.3) — a police or news helicopter's WATCH ORBIT over an incident: it rides the ONE search circle (<c>AirAttackNodes.SearchCircle</c>), never a second orbit.</summary>
        public const string WatchOrbit = "WatchOrbit";

        /// <summary>⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — a police car PATROLS its district: road point to road point, in traffic, until the dispatch sends it somewhere.</summary>
        public const string CityPatrol = "CityPatrol";
        /// <summary>⭐ <c>CE-13078</c> (Drone War §13, DW-18) — a drone clears a building from the air: room by room through open ways, looking (recon),
        /// or striking the first enemy it finds (an FPV).</summary>
        public const string DroneClearBuilding = "DroneClearBuilding";
        /// <summary>⭐ CE-13032 — an FPV hunts an area (Drone_War §5.2).</summary>
        public const string DroneFpvHunt = "DroneFpvHunt";
        /// <summary>⭐ CE-13033 — a bomber drone raids an area (Drone_War §5.3).</summary>
        public const string DroneBomberRaid = "DroneBomberRaid";
        /// <summary>⭐ CE-13085 — a strike group of drones strikes one target (Drone_War §14.6).</summary>
        public const string DroneStrike = "DroneStrike";
        /// <summary>⭐ CE-13085 — a drone post's Strike (the order's name rule: CulturalFeature + Strike): it asks for a strike group.</summary>
        public const string CulturalFeatureStrike = "CulturalFeatureStrike";
        /// <summary>⭐ CE-13089 — an autonomous drone swarm defends an area (Drone_War §14.11 DW-30).</summary>
        public const string SwarmDefendArea = "SwarmDefendArea";
        /// <summary>⭐ CE-13089 — a launcher (truck, helicopter, post) launches its whole FPV stock as a swarm defending an area.</summary>
        public const string DroneLaunchSwarm = "DroneLaunchSwarm";
        /// <summary>⭐ <c>CE-13295</c> — a station post sends vehicles of one type out with their crews (Urban Incident §19.2).</summary>
        public const string StationLaunch = "StationLaunch";
        /// <summary>⭐ <c>CE-13444</c> S-2 (docs/designs/city-life/DESIGN_Taxi_Service.md §9.3) — a car leaves the garage it stands in, the door shutting behind it; a car drives into a garage and is gone once its door is shut.</summary>
        /// <summary>⭐ <c>CE-13444</c> S-3 (§9.4) — a person gets out of the vehicle by his door and walks on to a place.</summary>
        public const string AlightAndWalk = "AlightAndWalk";
        /// <summary>⭐ <c>CE-13444</c> (§9.5) — a taxi on duty.</summary>
        public const string TaxiDriver = "TaxiDriver";
        /// <summary>⭐ <c>CE-13444</c> (§9.6) — a taxi station takes the calls and sends the taxis.</summary>
        public const string TaxiDispatch = "TaxiDispatch";
        public const string LeaveGarage = "LeaveGarage", EnterGarage = "EnterGarage";
        /// <summary>⭐ <c>CE-2347</c> (R-2069, Defend &amp; Attack §11a) — the platoon rides a route: the squads in their vehicles, a halt on
        /// contact, secure when it is quiet, remount and carry on.</summary>
        public const string PlatoonConvoy = "PlatoonConvoy";
        /// <summary>⭐ <c>CE-9004</c> (C-9, DESIGN_Road_Convoy) — a vehicle in a road convoy: the lead drives to the destination, the rest drive its path, never split.</summary>
        public const string PlatformConvoy = "PlatformConvoy";

        /// <summary>⭐ <c>CE-13324</c> (`R-4456`, DESIGN_Urban_Incident_Response §16a) — an emergency service's run to an incident and home.</summary>
        public const string EmergencyRun = "EmergencyRun";

        /// <summary>⭐ <c>CE-13331</c> (`R-4456`, DESIGN_Urban_Incident_Response §16b) — the fire service at an incident: rescue first, then water.</summary>
        public const string FireResponse = "FireResponse";
        /// <summary>⭐ <c>CE-2284</c> (DA-17) — a platoon moves through town on foot along legs (Defend and Attack §11b).</summary>
        public const string UrbanMovement = "UrbanMovement";
        /// <summary>⭐ <c>CE-2284</c> U-2 (UM-12) — the platoon SOP's answer to fire from a building on the move: the attack play, preset 2.</summary>
        public const string ReactToFireFromBuilding = "ReactToFireFromBuilding";
        /// <summary>⭐ <c>CE-2331</c> (AQ98 A/B, R-2070) — the soldier's cover REACTION: fights from cover (<c>PeekAndFire</c>) and ends once he is
        /// in cover with no hit or near miss on him for a quiet lapse, so his task resumes.</summary>
        public const string FightFromCover = "FightFromCover";

        // ⭐ CE-1410 (R-1042) — the shipped library trees, C#-built since their JSON assets were converted (Hrot.AI.Behaviors/Brains/*Sop.cs,
        //   *Tactics*.cs). The SOPs (a unit's standing orders, CE-1019) first, then the tactics.
        public const string BasicInfantrySop = "BasicInfantrySop";
        /// <summary>⭐ CE-4649 part D (AN-21g) — the hunter's standing orders (a SOP) and the reaction it starts: shoot the game in sight from where he stands.</summary>
        public const string HunterSop = "HunterSop", Hunt = "Hunt";
        public const string BasicSquadSop = "BasicSquadSop";
        public const string BasicPlatoonSop = "BasicPlatoonSop";
        public const string BasicVehicleSop = "BasicVehicleSop";
        public const string CivilianSop = "CivilianSop";
        public const string InertSop = "InertSop";
        public const string PilotSop = "PilotSop";
        /// <summary>⭐ CE-13142 — a plane's standing orders: go home when idle in the air, or out of fuel or ordnance.</summary>
        public const string PlaneSop = "PlaneSop";
        /// <summary>⭐ CE-19010 (docs/designs/undersea/DESIGN_Undersea_Warfare.md §10) — a submarine's standing orders (its crew's depth rule), and the order that sets the rule.</summary>
        public const string SubmarineSop = "SubmarineSop", SetDepth = "SetDepth";
        /// <summary>⭐ CE-13142 — a plane lands at its home runway, diverts when it cannot, and is turned round.</summary>
        public const string ReturnToBase = "ReturnToBase";
        public const string TakeCover = "TakeCover";
        public const string FallBack = "FallBack";
        public const string Flank = "Flank";
        public const string FiringPosition = "FiringPosition";
        public const string Sentry = "Sentry";
        // ⭐ rules S1 (DESIGN_Scenario_Rules §10.2) — the objective kinds and aggregators (the brain of an Objective entity, TKB 8860)
        /// <summary>at least MinMen of the subject's men inside an area.</summary>
        public const string ReachArea = "ReachArea";
        /// <summary>⭐ CE-4763 — a constraint: no man of the subject ever inside an area (Failed at once, judged at the end).</summary>
        public const string AvoidArea = "AvoidArea";
        /// <summary>hold an area against enemy for a time (or capture it).</summary>
        public const string HoldArea = "HoldArea";
        /// <summary>no enemy inside for a time. ⚠ Named <c>ClearAreaObjective</c>: <c>ClearArea</c> is the building-clearing task.</summary>
        public const string ClearAreaObjective = "ClearAreaObjective";
        /// <summary>⭐ CE-4614 — the subject unit's strength in men crosses a threshold (below by default).</summary>
        public const string StrengthObjective = "Strength";
        /// <summary>⭐ CE-4614 — no shot, burst or hit inside an area for a time.</summary>
        public const string QuietAreaObjective = "QuietArea";
        /// <summary>destroy the named targets.</summary>
        public const string DestroyTargets = "DestroyTargets";
        /// <summary>keep the named targets alive (judged at the end).</summary>
        public const string Protect = "Protect";
        /// <summary>a side is not harmed by another (judged at the end).</summary>
        public const string NoHarm = "NoHarm";
        /// <summary>a composite: the weighted mean of its children.</summary>
        public const string WeightedMean = "WeightedMean";
        /// <summary>a composite: every child must pass.</summary>
        public const string AllMustPass = "AllMustPass";
        /// <summary>⭐ rules S4 E-1 (SR-72 / SR-81): a composite over a commander's men — one library macro per member, by key / role / class / default.</summary>
        public const string MemberEvaluation = "MemberEvaluation";
        /// <summary>⭐ rules S4 ①: a composite over a SELECTION of statuses (every man of a role under one evaluation; one standard across the men) — a mean by selection, not by parenting.</summary>
        public const string SelectionMean = "SelectionMean";
        /// <summary>⭐ rules S6 (DESIGN_Scenario_Rules §00.12 G-2) — a MEASURE: a number that starts at <c>start</c>, that verbs (<c>AddToCounter</c>) and the deaths of a side move (a ticket pool, a lead).</summary>
        public const string Counter = "Counter";
        /// <summary>⭐ rules S4 E-2 — MEASURES of what the subject's men DID (a hit ratio, counts, report latency, time to an objective, a sampled utility input); <see cref="Counter"/> is the other thing (a pool the scenario moves).</summary>
        public const string HitRatio = "HitRatio";
        public const string Count = "Count";
        /// <summary>⭐ <c>CE-4649</c> (bows BW-11, R-3103) — a MEASURE: the rings the subject's arrows scored on archery targets (<c>ArcheryScoring</c>).</summary>
        public const string ArcheryScore = "ArcheryScore";
        /// <summary>⭐ CH-1 (CE-4800; Marksmanship §18) — MEASURES over the shot records (<c>AimedShot</c>): the points, the group's extreme spread, the mean point of impact on one axis, the mean pop-up reaction time.</summary>
        public const string TargetScore = "TargetScore";
        public const string Dispersion = "Dispersion";
        public const string MissBias = "MissBias";
        public const string ReactionTime = "ReactionTime";
        /// <summary>⭐ CH-3a (CE-4804) — a MEASURE: how many rounds the subject's men fired at a scoring face (their shot records, hit or miss).</summary>
        public const string RoundsFired = "RoundsFired";
        /// <summary>⭐ CE-2510 (drone §13, MF-4) — the share of a trainee's malfunctions he reacted to within the standard (his drone's <c>MalfunctionReactions</c>).</summary>
        public const string MalfunctionReaction = "MalfunctionReaction";
        /// <summary>⭐ CE-2512 (drone DR-8) — the NATURAL link losses of the trainee's drone in flight (an injected <c>drone.link-loss</c> never counts).</summary>
        public const string LinkLosses = "LinkLosses";
        /// <summary>⭐ CE-2512 (drone DR-8) — how far from the landing pad the trainee's drone last touched down (m).</summary>
        public const string LandingAccuracy = "LandingAccuracy";
        /// <summary>⭐ CE-2519 (drone §9.2c DC-7) — how far the trainee's drone flew from its route (a <c>RoutePlan</c> entity), on average (m).</summary>
        public const string RouteAdherence = "RouteAdherence";
        /// <summary>⭐ CH-2 (CE-4803) — a MEASURE: how many of the subject's men's rounds STRUCK a scoring face (the shot records that are on the face), the records-based count (not the event-based <c>HitRatio</c>).</summary>
        public const string Hits = "Hits";
        /// <summary>⭐ P-6 (CE-4813, marksmanship §21) — a MEASURE: the mean steadiness (mil, the rifle device's aim spread over the last second at each shot) of the subject's men's CLOSED shot records, optionally on one face and in one stance. LOWER is better.</summary>
        public const string Steadiness = "Steadiness";
        /// <summary>⭐ E-2 (CE-4809, marksmanship §23 EE-3) — the ENGAGEMENT indicators: MEASURES over the shot records at FIGURES (<c>AimedShot</c> with a man as <c>Target</c>), the lane's figures (<c>Engagement.Figures</c>) and when each was first seen (<c>FigureExposure</c>).
        /// <c>HitsPerEnemy</c> (mean), <c>FirstRoundHitRatio</c>, <c>TimeToFirstHit</c> (mean over the enemies hit), <c>RoundsPerDown</c> (mean over the enemies that fell), <c>TorsoHeadShare</c>, <c>NoShootHits</c> (a count; required, target 0), <c>ExposureTime</c> (mean).</summary>
        public const string HitsPerEnemy = "HitsPerEnemy";
        public const string FirstRoundHitRatio = "FirstRoundHitRatio";
        public const string TimeToFirstHit = "TimeToFirstHit";
        public const string RoundsPerDown = "RoundsPerDown";
        public const string TorsoHeadShare = "TorsoHeadShare";
        public const string NoShootHits = "NoShootHits";
        public const string ExposureTime = "ExposureTime";
        /// <summary>⭐ FC-S1 (CE-4824, fire-control training FC-8 / FC-7 / FC-10) — two more ENGAGEMENT-family MEASURES read by the same one evidence pass: <c>TrackingError</c> (the mean angle, mrad, between a fire-control device's laid direction and the figure it tracked while its trigger was held — the rows' <c>Track</c> rings) and
        /// <c>BurstDiscipline</c> (the mean rounds per burst: consecutive rounds of one weapon at one figure less than <c>FireControlEvidence.BurstGapSeconds</c> apart). Both: lower is better.</summary>
        public const string TrackingError = "TrackingError";
        public const string BurstDiscipline = "BurstDiscipline";
        /// <summary>⭐ FC-6 / FC-S1 (CE-4824) — <c>ExposureUsed</c>: how much of each CLOSED exposure window of an enemy the trainee used before hitting it (the time from the window's start to the first hit in it ÷ the window's length; a window with no hit counts 1), averaged. Lower is better.</summary>
        public const string ExposureUsed = "ExposureUsed";
        /// <summary>⭐ FC-9 / FC-S1 — <c>ProcedureOrder</c>: the fire-control device's procedure steps (POWER, ARM, FIRE) the trainee took in the authored order ÷ the steps he took, read from the console's recorded press counters against the sim clock. Higher is better.</summary>
        public const string ProcedureOrder = "ProcedureOrder";
        public const string ReportLatency = "ReportLatency";
        public const string TimeTo = "TimeTo";
        public const string Sample = "Sample";
        /// <summary>⭐ rules S7 P-2 (DESIGN_Scenario_Rules §00.13) — a MEASURE composite: the sum of its scored children's <c>Value × points</c> (a player's game score).</summary>
        public const string Points = "Points";
        /// <summary>⭐ rules S7 P-7 — an award: among the measures titled <c>measure</c> under <c>among</c>, the best value wins; at the close Achieved with <c>ObjectiveLinks.Subject</c> = the winner.</summary>
        public const string Best = "Best";
        /// <summary>⭐ rules S7 P-8b — a bounty on a man: Active while his kill streak stands, Pending once claimed (his downing).</summary>
        public const string Bounty = "Bounty";
        // ⭐ rules S2-c (DESIGN_Scenario_Rules §10.11) — the trigger: the one behaviour of a Trigger entity (TKB 8861)
        /// <summary>when a condition rises: hold, wait, run a list of actions, cool down (§10.11).</summary>
        public const string Trigger = "Trigger";

        // ⭐ Simulated devices S1c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.1 D-57) — a DEVICE's logic: the one behaviour its type
        //   names (DeviceInfo.Behavior), started and kept running by the device tick; offered to nothing else (Requires = DeviceInfo).
        /// <summary>The laser rangefinder: RANGE measures (laser on until the spot answers), MODE / MENU step its modes (§3.8).</summary>
        public const string DeviceRangefinder = "DeviceRangefinder";
        /// <summary>⭐ S1d-3 — the binoculars: ZOOM IN / OUT step its magnification (5× / 7× / 10×); its view's field follows the step (§3.10).</summary>
        public const string DeviceBinoculars = "DeviceBinoculars";
        /// <summary>⭐ SD-S2c (§3.13c D-110) — the drone GROUND STATION's logic (TKB 642).</summary>
        public const string DeviceDroneStation = "DeviceDroneStation";
        /// <summary>⭐ SD-S5c (§3.13d D-113) — the LASER TARGET DESIGNATOR's logic (TKB 643): OFF · STANDBY · LASING · COOLING, the PRF code, one RANGE pulse.</summary>
        public const string DeviceDesignator = "DeviceDesignator";
        /// <summary>⭐ SD-S2c (§3.13c D-104 / D-107) — a drone flown THROUGH a ground station: its own brain reads the station's command (never possessed).</summary>
        public const string RemotePilot = "RemotePilot";
        /// <summary>SD-S4 (sec 3.13g D-172) - the ONE fire-control unit's logic: the launcher sight unit (mounted, one weapon) today; the control unit and the lock follow in S4c / S4d (TKB 644).</summary>
        public const string DeviceFireControlUnit = "DeviceFireControlUnit";
        /// <summary>SD-S4e (sec 3.13f D-149) - an UNCREWED weapon commanded by a control unit: lays and fires as its console says while selected, holds otherwise.</summary>
        public const string RemoteOperated = "RemoteOperated";
        /// <summary>⭐ CE-4748 (training stations §21) — the DRIVER DEVICE's logic (TKB 650): its axes, GEAR switch and dashboard → <c>DriveControl</c> on itself.</summary>
        public const string DeviceDriverControls = "DeviceDriverControls";
        /// <summary>⭐ SD-S7 R-1 (devices §3.13g D-185) — the RIFLE device's logic.</summary>
        public const string DeviceRifle = "DeviceRifle";
        /// <summary>⭐ CE-4748 (training stations §21) — a CABIN vehicle's brain: it drives from its driver-station device's <c>DriveControl</c> while that device is operated (never possessed).</summary>
        public const string CabinVehicle = "CabinVehicle";
        /// <summary>⭐ CE-4810 G-4b (marksmanship §28 G4b-2) — the HEART-RATE BELT device's logic: <c>Real</c> passes an adapter's axis through, <c>Fake</c> derives the rate from his speed and his <c>Stress</c> (first-order lag).</summary>
        public const string DeviceHeartRate = "DeviceHeartRate";
        /// <summary>⭐ CE-4810 G-4b (§28 G4b-3) — the <c>HeartRate</c> MEASURE: the trainee's belt output (<c>DeviceOutputs</c>, "HeartRate") as mean · max · secondsAbove(zone) over the run.</summary>
        public const string HeartRate = "HeartRate";
        /// <summary>⭐ CE-4810 G-4b (§28 G4b-4) — the <c>MuzzleSafety</c> MEASURE: the seconds his bore line swept a friendly (<c>MuzzleSweep.Seconds</c>); lower is better, target 0.</summary>
        public const string MuzzleSafety = "MuzzleSafety";
    }
}
