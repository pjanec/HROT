namespace Fdp.Core
{
    /// <summary>
    /// ⭐⭐ <c>R-1067</c> / <c>R-1068</c> (CE-6557, docs/DESIGN_Unique_Dis_Entity_Types.md §4, §9; user <c>2026-12-16</c>: <i>"the HROT specific DIS entity types
    /// (or their parts) constants must be centrailized in one file. Those that are used to branch logic, like the MG vs other weapon"</i>) — THE ONE FILE of
    /// DIS values: every code that BRANCHES on a DIS field, and every HROT-local value, names it here. ⛔ No DIS number literal anywhere else in production
    /// code (a source-scan rail checks it). Values follow SISO-REF-010 v37 wherever SISO has one; an HROT-local value sits only in a range SISO leaves free
    /// at that level (mostly ≥ 200) and is marked <c>HROT</c>.
    /// </summary>
    public static class DisCodes
    {
        /// <summary>The Kind field.</summary>
        public static class Kind
        {
            public const byte Other = 0, Platform = 1, Munition = 2, LifeForm = 3, Environmental = 4, CulturalFeature = 5, Supply = 6, Radio = 7, Expendable = 8, SensorEmitter = 9;
            /// <summary>HROT — a UNIT (an aggregate: Category = arm, Subcategory = echelon, Specific = variant; rule K2). SISO kinds stop at 9.</summary>
            public const byte Unit = 11;
        }

        /// <summary>The Domain field (platforms, life forms, cultural features).</summary>
        public static class Domain
        {
            public const byte Other = 0, Land = 1, Air = 2, Surface = 3, Subsurface = 4, Space = 5;
        }

        /// <summary>The Domain field of a MUNITION (SISO: what it is used against).</summary>
        public static class MunitionDomain
        {
            public const byte AntiAir = 1, AntiArmor = 2, AntiGuidedWeapon = 3, AntiRadar = 4, AntiSatellite = 5, AntiShip = 6, AntiSubmarine = 7, AntiPersonnel = 8, BattlefieldSupport = 9;
        }

        /// <summary>The countries HROT's built-in types use (SISO-REF-010 enum 29).</summary>
        public static class Country
        {
            public const ushort Other = 0, Afghanistan = 1, Iraq = 102, Israel = 105, Sweden = 205, Russia = 222, UnitedStates = 225;
        }

        /// <summary>A life form's Category on land (SISO v37 enum 472): the ORGANISATION.</summary>
        public static class LifeFormCategory
        {
            public const byte ConventionalArmedForces = 10, Army = 11, AirForce = 13, SpecialForces = 30, LawEnforcement = 50, NonMilitaryGovernment = 70,
                              IrregularForces = 100, TerroristCombatant = 101, Insurgent = 102, Paramilitary = 110, Humanitarian = 120, Civilian = 130;
            /// <summary>Land animals: SISO 200 mammal (the species is the subcategory, enum 100).</summary>
            public const byte Mammal = 200;
            /// <summary>The ranges the person classes match (EntityClassTable): a soldier / fighter, the police, a civilian.</summary>
            public const byte CombatantFirst = 10, CombatantLast = 49, IrregularFirst = 90, IrregularLast = 119, LawFirst = 50, LawLast = 89, CivilianFirst = 120, CivilianLast = 139;
            /// <summary>The animal range (SISO land 200 mammal … 206 marsupial).</summary>
            public const byte AnimalFirst = 200, AnimalLast = 209;
        }

        /// <summary>A person's Subcategory: the EQUIPMENT CLASS he carries (SISO v37 enum 473).</summary>
        public static class Equipment
        {
            public const byte None = 0, WeaponNonSpecific = 1, AssaultRifle = 5, SniperRifle = 15, Shotgun = 25, GrenadeLauncher = 30, MachineGun = 35,
                              AntiTankRocket = 45, AntiTankMissile = 50, FlameThrower = 65, Mortar = 75, Handgun = 80, Manpads = 85, DroneGun = 95,
                              EquipmentNonSpecific = 150, Sensors = 151;
        }

        /// <summary>HROT — a person's Specific under <see cref="Equipment.WeaponNonSpecific"/> where SISO has no weapon (enum 514 uses 0-160).</summary>
        public static class HrotWeapon
        {
            public const byte Bow = 200, Crossbow = 201, Warrior = 202;
        }

        /// <summary>A person's / platform's Extra. People: SISO personal data (enum 477: 0-190). ≥ 200 = HROT variant.</summary>
        public static class Extra
        {
            public const byte Child = 30, AdultMale = 70, ElderlyMale = 90, Girl = 130, AdultFemale = 170, ElderlyFemale = 190;
            /// <summary>Bird flock shape (SISO enum 136).</summary>
            public const byte IrregularFlock = 4;
            /// <summary>HROT — the first variant value (a type SISO cannot tell from its base: no crew, doors off, a load, an airborne rifleman …).</summary>
            public const byte HrotVariant = 200, HrotVariant2 = 201;
        }

        /// <summary>A land platform's Category (SISO enum 9).</summary>
        public static class LandCategory
        {
            public const byte Tank = 1, ArmoredFightingVehicle = 2, ArmoredUtilityVehicle = 3, SelfPropelledArtillery = 4, TowedArtillery = 5, SmallWheeledUtility = 6,
                              LargeWheeledUtility = 7, SmallTrackedUtility = 8, LargeTrackedUtility = 9, Mortar = 10, AirDefence = 28,
                              FixedGun = 42, FixedLauncher = 43, Unmanned = 50, Motorcycle = 80, Car = 81, Bus = 82, CargoTruck = 83;
        }

        /// <summary>HROT — a WEAPON SYSTEM (a weapon that is an entity): SISO 42 fixed gun / 43 fixed launcher, subcategories HROT's (no SISO rows at country 0).
        /// ⛔ Was land 50, which SISO names Unmanned.</summary>
        public static class WeaponSystem
        {
            public const byte GunHmg = 1, GunMinigun = 2, GunRwsMg = 3, GunSentry = 4, GunAa = 5, GunPickUpRifle = 6, GunPickUpPistol = 7;
            public const byte LauncherAtgm = 1, LauncherAtRocket = 2, LauncherManpads = 3, LauncherCharge = 4;
        }

        /// <summary>The engineer vehicles (SISO rows: D9R 3.22, ABV 3.31, AVLB 3.4) and HROT's floating-bridge truck.</summary>
        public static class Engineer
        {
            public const byte BulldozerSub = 22, MineClearerSub = 31, BridgeLayerSub = 4;
            /// <summary>HROT — the floating-bridge engineer: large wheeled utility, subcategory 200.</summary>
            public const byte FloatingBridgeSub = 200;
        }

        /// <summary>HROT subcategories / specifics where SISO has no row.</summary>
        public static class Hrot
        {
            /// <summary>Land 6.4 — the pickup / technical class (country 0); Extra numbers the technicals.</summary>
            public const byte PickupSub = 4;
            /// <summary>Air 28.200 — the radar SAM vehicle.</summary>
            public const byte RadarSamSub = 200;
            /// <summary>Air 50.200-202 — the FPV / recon / bomber drones.</summary>
            public const byte FpvDroneSub = 200, ReconDroneSub = 201, BomberDroneSub = 202;
            /// <summary>Air 20.199 — the dragon (fantasy, under the attack helicopter).</summary>
            public const byte DragonSub = 199;
            /// <summary>Land mammal 220 / 221 — cat, rabbit (SISO enum 100 uses 1-200).</summary>
            public const byte CatSub = 220, RabbitSub = 221;
            /// <summary>Cultural obstacle 5.200 — a vehicle wreck (SISO 31 is AIRCRAFT wreckage).</summary>
            public const byte WreckSub = 200;
            /// <summary>Cultural obstacle 5.25 (target) specifics 200-205 — the range targets.</summary>
            public const byte TargetArchery = 200, TargetTenRing = 201, TargetFullSilhouette = 202, TargetHalfSilhouette = 203, TargetHead = 204, TargetNoShoot = 205;
            /// <summary>Munition specifics/subcategories ≥ 200 — what SISO has no row for (baton round, thrown objects, fuels, FPV warhead, radar SAM missile).</summary>
            public const byte MunitionFirst = 200;
        }

        /// <summary>A land mammal's Subcategory: the SPECIES (SISO enum 100).</summary>
        public static class Mammal
        {
            public const byte SmallDog = 1, MediumDog = 10, LargeDog = 20, VeryLargeDogLast = 39, Sheep = 40, Goat = 41, Pig = 50, Cow = 60, Ox = 61,
                              Horse = 80, Donkey = 81, Mule = 82, HorseWithRider = 90, HorseWithCargo = 91;
            public const byte Cat = Hrot.CatSub, Rabbit = Hrot.RabbitSub;
        }

        /// <summary>An air life form (SISO enum 478) and a bird's species (enum 110).</summary>
        public static class AirLifeForm
        {
            public const byte Bird = 200, Insect = 201, AirMammal = 202;
            public const byte BirdOther = 0, Duck = 13, Chicken = 22;
        }

        /// <summary>A cultural feature (land, SISO): the categories and the obstacle subcategories HROT uses.</summary>
        public static class Cultural
        {
            public const byte Bridge = 1, Obstacle = 5, TemporaryBuilding = 30;
            public const byte BridgeAvlb = 11, BridgeRibbon = 12;
            public const byte MinefieldHasty = 10, MinefieldPrepared = 11, MinefieldScatterable = 12, Barrier = 15, Boxes = 21, Target = 25, Sandbags = 47, MetalBarrels = 54;
            /// <summary>HROT — the scenario macro instance marker: Kind 5, Domain 0, Category 90 (not a DIS entity on the wire).</summary>
            public const byte HrotScenarioMacro = 90;
        }

        /// <summary>An expendable's Category (SISO enum 25).</summary>
        public static class ExpendableCategory
        {
            public const byte Chaff = 1, Flare = 2;
        }

        /// <summary>An air platform's Category (SISO enum 10) and the subcategories HROT keys a class on.</summary>
        public static class AirCategory
        {
            public const byte Fighter = 1, Attack = 2, CargoTanker = 4, AttackHelicopter = 20, UtilityHelicopter = 21, Unmanned = 50;
            /// <summary>SISO 1.2.222.1.2 — the MiG-29 Fulcrum (the twin-fin body class).</summary>
            public const byte MiG29Sub = 2;
        }

        /// <summary>A unit's (Kind 11) Category = arm, Subcategory = echelon (rule K2; the full enums are UnitArm / UnitEchelon).</summary>
        public static class UnitEchelon
        {
            public const byte First = 1, Last = 9;
        }

        /// <summary>⭐ <c>CE-13439</c> — a CIVIL unit's Category (arm codes below 50 are the military ones, <c>UnitArm</c>); they mirror the person's organisation
        /// (<see cref="LifeFormCategory"/>). Everything from <see cref="CivilFirst"/> up is civil: it files no military contact report.</summary>
        public static class UnitCategory
        {
            public const byte CivilFirst = 50;
            public const byte Police = 50, FireService = 70, Medical = 120, CivilOrganisation = 130;
        }
    }
}
