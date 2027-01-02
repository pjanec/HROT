using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;

namespace Hrot.Core.Tkb
{
    /// <summary>One entity class: a NAMED DIS mask (<c>Tank = 1.1.*.1</c>).</summary>
    /// <param name="Name">The identifier — what a behaviour fulfilling an order for this class is named after
    /// (<c>&lt;Class&gt;&lt;Order&gt;</c>, R-278 (behaviors)). Unique in the table.</param>
    /// <param name="DisplayName">What a person reads (the picker folder, "what is this?").</param>
    /// <param name="Mask">The DIS types it covers.</param>
    public sealed record EntityClass(string Name, string DisplayName, DisTypeMask Mask)
    {
        /// <summary>⭐ CE-4958 (U-7, LC-30) — <see cref="DisplayName"/> without the table's <c>" (HROT)"</c> tag (it marks OUR name for a level SISO
        /// leaves generic — a maintainer's note, never a word for the person). ONE owner: the picker's folders and chips and the role line read this.</summary>
        public string ShownName => DisplayName.EndsWith(HrotTag, StringComparison.Ordinal) ? DisplayName.Substring(0, DisplayName.Length - HrotTag.Length) : DisplayName;
        private const string HrotTag = " (HROT)";

        /// <summary>True when this class NAMES one DIS level — Kind, Domain or Category — exactly, with every other segment
        /// <c>*</c>: <c>1.*</c>, <c>1.1</c>, <c>1.1.*.1</c>. These are the picker's folder levels; a grouping class with a list
        /// or a range (<c>Armor = 1.1.*.1,2</c>) is a class but never a folder.</summary>
        public bool NamesALevel
        {
            get
            {
                int deepest = Mask.DeepestPinned;
                if (deepest is not (0 or 1 or 3)) return false;
                for (int i = 0; i <= deepest; i++)
                {
                    var k = Mask.KindOf(i);
                    if (i == 2) { if (k != DisTypeMask.SegmentKind.Any) return false; }
                    else if (k != DisTypeMask.SegmentKind.Exact) return false;
                }
                return true;
            }
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2138</c> (C2, docs/DESIGN_Orders_Params_Entity_Classes.md §2, rule K1; R-279 / R-280 (behaviors)) — THE one
    /// hard-coded answer to "what kind of entity is this": named DIS masks, general → specific. Shared by the 3-D model
    /// (<c>VisualFamilies</c>), the Add-Entity picker (<see cref="DisNameTable"/>), and the behaviour lookup (D3).
    /// <para>⛔ Hard-coded C#, no data file (R-279, R-280). Add a class here; a rail checks names and masks are unique and that
    /// two classes of equal specificity never overlap (which would make "most specific" a tie).</para>
    /// </summary>
    [Fdp.Core.NotState("static built-in entity class table")]
    public sealed class EntityClassTable
    {
        private readonly EntityClass[] _classes;
        private readonly Dictionary<string, EntityClass> _byName;

        /// <summary>The table shipped with the engine.</summary>
        public static EntityClassTable Default { get; } = new(BuiltIn());

        /// <summary>Builds a table; throws on a duplicate name or an identical mask.</summary>
        public EntityClassTable(IEnumerable<EntityClass> classes)
        {
            _classes = classes.ToArray();
            _byName = new Dictionary<string, EntityClass>(StringComparer.Ordinal);
            var masks = new Dictionary<DisTypeMask, string>();
            foreach (var c in _classes)
            {
                if (!_byName.TryAdd(c.Name, c)) throw new ArgumentException($"entity classes: the name '{c.Name}' appears twice.");
                if (!masks.TryAdd(c.Mask, c.Name))
                    throw new ArgumentException($"entity classes: '{c.Name}' and '{masks[c.Mask]}' share the mask {c.Mask}.");
            }
        }

        /// <summary>Every class, in table order (general → specific within each branch).</summary>
        public IReadOnlyList<EntityClass> Classes => _classes;

        /// <summary>The class named <paramref name="name"/>, or null.</summary>
        public EntityClass? Find(string name) => _byName.TryGetValue(name, out var c) ? c : null;

        /// <summary>Every class whose mask matches <paramref name="dis"/>, from general to specific (ascending
        /// <see cref="DisTypeMask.Specificity"/>; table order breaks an equal rank).</summary>
        /// <remarks>⭐ CE-2394 — built once per DIS type and kept (the table never changes after construction): it filtered and LINQ-sorted
        /// into a new list on every call, and the map asks it per entity per frame (the IED marker, the 3-D kits and families, the 2-D
        /// shapes). ⛔ No LINQ, no allocation after a type's first call. The returned array is shared — never cast it back and write.</remarks>
        public IReadOnlyList<EntityClass> Chain(DISEntityType dis)
        {
            if (_chains.TryGetValue(dis.Value, out var cached)) return cached;
            return _chains.GetOrAdd(dis.Value, BuildChain(dis));
        }

        private readonly System.Collections.Concurrent.ConcurrentDictionary<ulong, EntityClass[]> _chains = new();

        private EntityClass[] BuildChain(DISEntityType dis)
        {
            int n = 0;
            foreach (var c in _classes) if (c.Mask.Matches(dis)) n++;
            var chain = new EntityClass[n];
            n = 0;
            foreach (var c in _classes) if (c.Mask.Matches(dis)) chain[n++] = c;
            // stable insertion sort by ascending specificity (table order breaks a tie) — the order OrderBy gave
            for (int i = 1; i < chain.Length; i++)
            {
                var x = chain[i];
                int j = i - 1;
                while (j >= 0 && chain[j].Mask.Specificity > x.Mask.Specificity) { chain[j + 1] = chain[j]; j--; }
                chain[j + 1] = x;
            }
            return chain;
        }

        /// <summary>⭐ CE-2394 — is a class named <paramref name="name"/> in <paramref name="dis"/>'s chain? (no allocation)</summary>
        public bool ChainContains(DISEntityType dis, string name)
        {
            var chain = Chain(dis);
            for (int i = 0; i < chain.Count; i++) if (chain[i].Name == name) return true;
            return false;
        }

        /// <summary>The most specific matching class, or null when none matches.</summary>
        public EntityClass? MostSpecific(DISEntityType dis)
        {
            EntityClass? best = null;
            foreach (var c in _classes)
                if (c.Mask.Matches(dis) && (best is null || c.Mask.Specificity > best.Mask.Specificity)) best = c;
            return best;
        }

        /// <summary>Pairs of classes with equal specificity whose masks overlap — each a type for which "most specific" would
        /// be a tie. The built-in table has none (rail).</summary>
        public IEnumerable<(EntityClass A, EntityClass B)> Ties()
        {
            for (int i = 0; i < _classes.Length; i++)
                for (int j = i + 1; j < _classes.Length; j++)
                    if (_classes[i].Mask.Specificity == _classes[j].Mask.Specificity && _classes[i].Mask.Overlaps(_classes[j].Mask))
                        yield return (_classes[i], _classes[j]);
        }

        private static EntityClass C(string name, string display, string mask) => new(name, display, DisTypeMask.Parse(mask));

        // ── THE TABLE ────────────────────────────────────────────────────────────────────────────────────────────────────────
        // SISO-REF-010 names; "(HROT)" marks this project's own name for a level SISO leaves generic. The level classes (one
        // exact Kind / Domain / Category) were DisNames.json until CE-2138; the grouping classes (lists, ranges) were the
        // switches in VisualFamilies.Of.
        private static IEnumerable<EntityClass> BuiltIn()
        {
            // Kinds
            yield return C("Platform", "Platform", "1");
            yield return C("Munition", "Munition", "2");
            yield return C("Person", "Life Form", "3");
            yield return C("Environmental", "Environmental", "4");
            yield return C("CulturalFeature", "Cultural Feature", "5");
            // ⭐ macros S3a ③ (SR-178, docs/DESIGN_Scenario_Macros.md §14) — a macro INSTANCE marker: a cultural feature of Category 90 (HROT; free — no other class
            //   uses Kind 5 below the level). The mask names the level Kind 5 · Domain 0 · Category 90, so the picker names it (DisNameTable).
            yield return C("ScenarioMacro", "Scenario Macro (HROT)", "5.0.*.90");
            // ⭐ CE-4624 (minefields §3a, MS-T1) — the minefield: a cultural feature (5.0.*.91, beside the scenario macro's 5.0.*.90), one entity per field
            yield return C("Minefield", "Minefield", "5.1.*.5.10-12");   // ⭐ R-1067 (CE-6557) — SISO obstacle minefields (hasty 10 · prepared 11 · scatterable 12) was HROT 5.0.*.91;
            // ⭐ R-1067 (CE-6557) — SISO cultural features are LAND (domain 1): the levels the built-in obstacles / bridges / targets use
            yield return C("LandFeature", "Land", "5.1");
            yield return C("FeatureBridge", "Bridge", "5.1.*.1");
            yield return C("FeatureObstacle", "Obstacle", "5.1.*.5");
            yield return C("PlacedLadder", "Placed Ladder (HROT)", "5.1.*.5.201");   // ⭐ CE-3723 ui half (a cross-lane one-line edit) — TKB 8827, a ladder entity on a wall line; the 3-D map and the 2-D map draw it as a ladder
            yield return C("TemporaryBuilding", "Temporary Building Structure", "5.1.*.30");
            yield return C("StationPost", "Station Post (HROT)", "5.1.*.30.210-214");   // ⭐ CE-13294 (a cross-lane one-line edit) — TKB 660–663, a hospital / fire / police / news station post
            yield return C("DroneTeamPost", "Drone Team Post (HROT)", "5.1.*.30.201");   // ⭐ CE-3781 (ui; a cross-lane one-line edit) — TKB 8828: a bunker with antennas; the 3-D map's family keys on it
            yield return C("Supply", "Supply", "6");
            yield return C("Radio", "Radio", "7");
            yield return C("Expendable", "Expendable", "8");
            yield return C("SensorEmitter", "Sensor/Emitter", "9");

            // Platform domains
            yield return C("LandPlatform", "Land", "1.1");
            yield return C("AirPlatform", "Air", "1.2");
            yield return C("SurfacePlatform", "Surface", "1.3");
            yield return C("SubsurfacePlatform", "Subsurface", "1.4");
            yield return C("Submarine", "Attack Submarine (conventional)", "1.4.*.5");   // ⭐ CE-19010 — SISO subsurface category 5 (SS): the Type 209
            yield return C("SpacePlatform", "Space", "1.5");

            // ⭐ CE-3780 (CE-13094's boats, SISO-REF-010 surface categories) — the boats' categories NAMED, so their picker path and their class resolve
            yield return C("PatrolCraft", "Patrol Craft", "1.3.*.7");          // the Swift boat, the CB90
            yield return C("LandingCraft", "Landing Craft", "1.3.*.11");       // the LCM
            yield return C("Motorboat", "Private Motorboat", "1.3.*.84");      // the speedboat
            yield return C("AssaultBoat", "Assault Boat", "1.3.*.18");         // ⭐ CE-13118 — the Assault RHIB
            yield return C("SmallShip", "Small Ship", "1.3.*.16");             // ⭐ CE-13116 — the raid's small ship
            yield return C("AircraftCarrier", "Carrier", "1.3.*.1");           // ⭐ CE-3818 — CVN-65
            yield return C("InflatableBoat", "Inflatable Boat", "1.3.*.65");   // ⭐ CE-13178 — the CRRC and the fast RIB
            yield return C("LifeSavingCraft", "Life-Saving Equipment", "1.3.*.101");   // ⭐ CE-13178 — the rescue inflatable
            yield return C("Frigate", "Guided Missile Frigate", "1.3.*.6");           // ⭐ CE-13187 — FFG-7, Type 054A
            yield return C("Usv", "Unmanned Surface Vehicle (HROT)", "1.3.*.50");     // ⭐ CE-13187 — the strike USVs
            yield return C("PassengerVessel", "Passenger Vessel", "1.3.*.80");        // ⭐ CE-5121 — the ferries (SISO Group 1 Merchant)
            yield return C("Ferry", "Ferry", "1.3.*.80.4");                            // ⭐ CE-5121 — the LCT car ferry
            yield return C("CruiseFerry", "Cruise Ferry", "1.3.*.80.2");               // ⭐ CE-5121 — Cinderella
            yield return C("DryCargoShip", "Dry Cargo Ship", "1.3.*.81");              // ⭐ CE-3908 — the container feeder (SISO Group 1 Merchant)
            yield return C("Tanker", "Tanker", "1.3.*.82");                            // ⭐ CE-3908 — the two crude tankers

            // Land platforms: groups, then categories
            yield return C("Armor", "Armor", "1.1.*.1,2");
            yield return C("WheeledUtility", "Wheeled Utility", "1.1.*.6,7");   // ⭐ R-1067 (CE-6557) — no longer 3: SISO's ARMOURED utility holds the tracked engineer vehicles (D9R, ABV, AVLB); a generic 3 keeps the wheeled-utility LOOK through VisualFamily["ArmoredUtilityVehicle"]
            yield return C("Tank", "Tank", "1.1.*.1");
            yield return C("Afv", "Armored Fighting Vehicle", "1.1.*.2");
            yield return C("ArmoredUtilityVehicle", "Armored Utility Vehicle", "1.1.*.3");
            yield return C("SelfPropelledArtillery", "Self-Propelled Artillery", "1.1.*.4");
            yield return C("TowedArtillery", "Towed Artillery", "1.1.*.5");
            yield return C("SmallWheeledUtilityVehicle", "Small Wheeled Utility Vehicle", "1.1.*.6");
            yield return C("LargeWheeledUtilityVehicle", "Large Wheeled Utility Vehicle", "1.1.*.7");
            yield return C("SmallTrackedUtilityVehicle", "Small Tracked Utility Vehicle", "1.1.*.8");
            yield return C("LargeTrackedUtilityVehicle", "Large Tracked Utility Vehicle", "1.1.*.9");
            // ⭐ CE-6006 (showcase world, D-6) — the bulldozer: a large tracked utility vehicle (a D9) with its own subcategory, so the 3-D map draws a dozer, not a box
            yield return C("Bulldozer", "Bulldozer", "1.1.*.3.22");   // ⭐ R-1067 — SISO Armored Bulldozer D9R (was HROT 1.1.*.9.1)
            // ⭐ CE-4624 (minefields MS-T4, MF-9) — the mine-clearing vehicle (TKB 116): a heavier large tracked utility vehicle, beside the dozer; ui maps the class to its 3-D family (MS-U4)
            yield return C("MineClearer", "Mine Clearer", "1.1.*.3.31");   // ⭐ R-1067 — SISO M1150 Assault Breacher Vehicle (was HROT 1.1.*.9.2)
            // ⭐ CE-4693 (bridge laying BL-S3 / BL-S4) — the bridge engineers: an assault bridge layer on a tracked chassis (TKB 118), a floating-bridge transporter on wheels (TKB 119)
            yield return C("AssaultBridgeLayer", "Assault Bridge Layer", "1.1.*.3.4");   // ⭐ R-1067 — SISO AVLB (was HROT 1.1.*.9.3)
            yield return C("FloatingBridgeEngineer", "Floating Bridge Engineer (HROT)", "1.1.*.7.200");   // ⭐ R-1067 — HROT subcategory 200 (SISO has the ribbon BRIDGE, not its truck)
            // ⭐ CE-4617 (B-2, the ids note) — the radar SAM vehicle: SISO category 28 "Air Defense / Missile Defense Unit Equipment"; ui maps
            //   the class to its 3-D family (VisualFamily.AirDefenceVehicle) — the ONE key both lanes share
            yield return C("AirDefenceVehicle", "Air Defence Vehicle", "1.1.*.28");
            // ⭐ CE-13089 (behaviors, D-16, user `2026-12-22`) — the DRONE LAUNCHERS' own classes (extra 201 on the HMMWV / the UH-60): an order routed to the
            //   launch play reaches these two types only — never every vehicle (ResolutionRoutingTable: Defend ⇒ DroneLaunchSwarm)
            yield return C("DroneLauncherTruck", "Drone Launcher Truck (HROT)", "1.1.*.6.1.18.201");
            yield return C("DroneCarrierHelicopter", "Drone Carrier Helicopter (HROT)", "1.2.*.21.2.1.201");
            yield return C("DroneCarrierBoat", "Drone Carrier Boat (HROT)", "1.3.*.50.203");   // ⭐ CE-19027 — the Magura V5 drone carrier
            yield return C("Mortar", "Mortar", "1.1.*.10");
            yield return C("Car", "Car", "1.1.*.81");
            // ⭐ CE-11042 (R-11020) — the civilian bus and the single-unit cargo truck (delivery van, box truck): SISO-REF-010 categories 82 / 83
            yield return C("Bus", "Bus", "1.1.*.82");
            yield return C("CargoTruck", "Cargo Truck", "1.1.*.83");
            // ⭐ CE-4621 (MC-1, DESIGN_Motorcycle §2a) — the motorcycle: SISO category 80 "Motorcycle"; ui maps the class to its 3-D family
            //   (VisualFamily.Motorcycle) — the ONE key both lanes share
            yield return C("Motorcycle", "Motorcycle", "1.1.*.80");
            // ⭐ CE-13067 (Combat_Ugv UG-1, R-4421) — the UNMANNED GROUND VEHICLES: SISO land 50 "Unmanned", HROT subcategories from 200 as the air drones (1.2.*.50.200…)
            yield return C("Ugv", "Unmanned Ground Vehicle", "1.1.*.50");
            yield return C("GunUgv", "Gun Robot (HROT)", "1.1.*.50.200");
            yield return C("KamikazeUgv", "Kamikaze Robot (HROT)", "1.1.*.50.201");
            // ⭐ Weapon systems WS-1 (R-2016, docs/designs/weapons/DESIGN_Weapon_Systems.md §5) — a weapon that is an entity: Category 50
            //   (HROT; free on land), subcategories by kind.
            yield return C("WeaponSystem", "Weapon System (HROT)", "1.1.*.42-43");
            yield return C("FixedGun", "Fixed Gun", "1.1.*.42");             // ⭐ R-1067 — the SISO levels name the picker folders
            yield return C("FixedLauncher", "Fixed Missile Launcher", "1.1.*.43");   // ⭐ R-1067 (CE-6557) — SISO 42 fixed gun / 43 fixed launcher ⛔ was 50, which SISO names Unmanned;
            yield return C("HmgWeaponSystem", "Heavy Machine Gun (HROT)", "1.1.*.42.1");
            yield return C("MinigunWeaponSystem", "Minigun (HROT)", "1.1.*.42.2");
            yield return C("AtgmWeaponSystem", "ATGM Launcher (HROT)", "1.1.*.43.1");
            yield return C("LauncherWeaponSystem", "Rocket Launcher (HROT)", "1.1.*.43.2");
            yield return C("SentryWeaponSystem", "Sentry Gun (HROT)", "1.1.*.42.3-4");
            // ⭐ CE-1112 (docs/DESIGN_Map_3D_Mode.md §6v AD-V1) — backend's air defence (CE-2187 / CE-2190, Weapon Systems §5c)
            yield return C("ManpadsWeaponSystem", "MANPADS (HROT)", "1.1.*.43.3");
            yield return C("AaGunWeaponSystem", "Anti-Aircraft Gun (HROT)", "1.1.*.42.5");
            // ⭐ CE-1169 / CE-1179 (ui; backend's pick-up weapons and charge, CE-3233 B-11) — drawn as what they are, not the generic HMG
            yield return C("PickUpRifleWeaponSystem", "Rifle, pick-up (HROT)", "1.1.*.42.6");
            yield return C("PickUpPistolWeaponSystem", "Pistol, pick-up (HROT)", "1.1.*.42.7");
            yield return C("ExplosiveChargeWeaponSystem", "Explosive Charge (HROT)", "1.1.*.43.4");

            // Air platforms: groups, then categories
            yield return C("Helicopter", "Helicopter", "1.2.*.20-25");
            yield return C("Jet", "Jet", "1.2.*.1,2,6,7,40,47,50");
            yield return C("CargoPlane", "Cargo Plane", "1.2.*.3,4,5,8,57");
            yield return C("Fighter", "Fighter/Air Defense", "1.2.*.1");
            yield return C("AttackAircraft", "Attack/Strike", "1.2.*.2");
            // ⭐ CE-10000 (air lane, AC-7, R-10002) — the MiG-29 class (409): a HROT subcategory under Fighter (the LandAnimal 200+ precedent), so its
            //   twin-fin body is keyed by a class, never a country (DESIGN_Air_Combat §4d; the look is ui's, AC-15)
            yield return C("TwinEngineFighter", "Twin-Engine Fighter", "1.2.222.1.2");   // ⭐ R-1067 — SISO MiG-29 Fulcrum (was HROT 1.2.*.1.200)
            yield return C("Bomber", "Bomber", "1.2.*.3");
            yield return C("CargoTanker", "Cargo/Tanker", "1.2.*.4");
            yield return C("PatrolAircraft", "ASW/Patrol/Observation", "1.2.*.5");
            yield return C("ElectronicWarfareAircraft", "Electronic Warfare", "1.2.*.6");
            yield return C("ReconnaissanceAircraft", "Reconnaissance", "1.2.*.7");
            yield return C("SurveillanceAircraft", "Surveillance/C2 (AEW)", "1.2.*.8");
            yield return C("AttackHelicopter", "Attack Helicopter", "1.2.*.20");
            // ⭐ CE-4634 (ui, DESIGN_Dragon §8.2 K-1; cross-lane: behaviors owns the dragon, TKB 411 DIS 1.2.0.20.99) — a HROT subcategory under the attack
            //   helicopter (the TwinEngineFighter precedent), so the dragon's look is keyed by a class: more specific, so it is not drawn as an AH-64
            yield return C("Dragon", "Dragon (HROT)", "1.2.*.20.199");   // ⭐ R-1067 — 199 (SISO uses the attack-helicopter subcategories 1-…)
            yield return C("UtilityHelicopter", "Utility Helicopter", "1.2.*.21");
            yield return C("PatrolHelicopter", "ASW/Patrol Helicopter", "1.2.*.22");
            yield return C("CargoHelicopter", "Cargo Helicopter", "1.2.*.23");
            yield return C("ObservationHelicopter", "Observation Helicopter", "1.2.*.24");
            yield return C("SpecialOperationsHelicopter", "Special Operations Helicopter", "1.2.*.25");
            yield return C("Trainer", "Trainer", "1.2.*.40");
            yield return C("LightAircraft", "Light/Patrol Craft", "1.2.*.47");
            yield return C("Uav", "Unmanned Air Vehicle", "1.2.*.50");
            yield return C("CommercialAircraft", "Non-Combatant Commercial Aircraft", "1.2.*.57");
            yield return C("CivilAircraft", "Civilian Fixed Wing Aircraft", "1.2.*.85");   // ⭐ CE-3816 — SISO air 85 (small civil): the Cessna 172

            // Life-form domains and categories
            yield return C("LandPerson", "Land", "3.1");
            yield return C("AirPerson", "Air", "3.2");
            yield return C("SurfacePerson", "Surface", "3.3");
            yield return C("SubsurfacePerson", "Subsurface", "3.4");
            yield return C("Infantry", "Infantry", "3.1.*.10-49,90-119");   // ⭐ R-1067 (CE-6557) — SISO v37 organisations: armed forces 10-49 (11 army, 13 air force, 30 special forces …), irregular / insurgent / paramilitary 90-119 was HROT 3.1.*.1;
            // ⭐ CE-3220 (civilians B-2, CV-1, R-3013) — the civilian family and the security forces (CivilianTkbCatalog), HROT's own categories
            yield return C("Civilian", "Civilian", "3.1.*.120-139");   // ⭐ R-1067 — SISO v37 humanitarian 120, civilian 130, EMT / firefighter / press 131-133 was HROT 3.1.*.2;
            yield return C("SecurityForce", "Security Force", "3.1.*.50-89");   // ⭐ R-1067 — SISO v37 law enforcement 50, non-military government 70 was HROT 3.1.*.3;
            // ⭐ R-1067 (CE-6557) — the SISO v37 ORGANISATION levels (enum 472) a built-in person uses: each names its category, so the picker's
            //   folders read "Army", "Insurgent", "Civilian" (a range above names no level). More specific than the three ranges, so they win.
            yield return C("ConventionalForces", "Conventional Armed Forces", "3.1.*.10");
            yield return C("Army", "Army", "3.1.*.11");
            yield return C("AirForcePersonnel", "Air Force", "3.1.*.13");
            yield return C("SpecialForces", "Special Operations Forces", "3.1.*.30");
            yield return C("LawEnforcement", "Law Enforcement", "3.1.*.50");
            yield return C("IrregularForces", "Irregular Forces", "3.1.*.100");
            yield return C("TerroristCombatant", "Terrorist Combatant", "3.1.*.101");
            yield return C("Insurgent", "Insurgent", "3.1.*.102");
            yield return C("CivilianPeople", "Civilian", "3.1.*.130");
            // ⭐ CE-4623 AB-1 (DESIGN_Animals §4a, AR-19) — the ANIMALS: parents split by domain (a range below "LandPerson" in rank would lose to
            //   it — these are more specific, so they win, R-279), then the species. ⛔ Never "Person": nothing that means a man may match an animal.
            yield return C("LandAnimal", "Land Animal (HROT)", "3.1.*.200-209");
            yield return C("SeaAnimal", "Sea Animal (HROT)", "3.4.*.200-209");   // ⭐ CE-13481
            yield return C("AirAnimal", "Air Animal", "3.2.*.200-209");   // ⚠ a range (L-A1): "Bird" holds the exact 3.2.*.200 and two classes may not share a mask
            yield return C("Mammal", "Mammal", "3.1.*.200");   // ⭐ R-1067 — SISO land mammal: names the level; the species below it
            yield return C("Cattle", "Cattle", "3.1.*.200.60-70");   // ⭐ R-1067 — SISO mammal 200, the species in the subcategory (enum 100): cow 60, ox 61, ox with cart 70
            yield return C("Sheep", "Sheep", "3.1.*.200.40");
            yield return C("Horse", "Horse", "3.1.*.200.80-95");   // horse 80 … mule with cargo 95
            yield return C("Dog", "Dog", "3.1.*.200.1-39");   // small 1 … very large 31
            yield return C("Cat", "Cat (HROT)", "3.1.*.200.220");
            yield return C("Poultry", "Poultry", "3.2.*.200.22");   // SISO puts the chicken among the air birds
            yield return C("Pig", "Pig", "3.1.*.200.50");
            yield return C("Goat", "Goat", "3.1.*.200.41");
            yield return C("Rabbit", "Rabbit (HROT)", "3.1.*.200.221");   // ⭐ the rabbit (TKB 715, AN-21e): without a class of its own it fell back to Person and was drawn as a child
            yield return C("Bird", "Bird", "3.2.*.200");

            // ⭐ CE-2139 (C3, R-278) — UNITS, under their own Kind (UnitDis): Category = arm, Subcategory = echelon. The Kind's
            //   display name is the picker's units folder (EntityTypeCatalog.UnitsFolder, which ExCon's ORBAT list keys on).
            yield return C("Unit", "Units", "11");
            yield return C("LandUnit", "Land", "11.1");
            yield return C("InfantryUnit", "Infantry", "11.1.*.1");
            yield return C("ArmorUnit", "Armor", "11.1.*.2");
            yield return C("MechanizedInfantryUnit", "Mechanized Infantry", "11.1.*.3");
            yield return C("ArtilleryUnit", "Artillery", "11.1.*.4");
            yield return C("ReconnaissanceUnit", "Reconnaissance", "11.1.*.5");
            // ⭐ CE-13439 — the civil services' crews
            yield return C("PoliceUnit", "Police", "11.1.*.50");
            yield return C("FireServiceUnit", "Fire Service", "11.1.*.70");
            yield return C("MedicalUnit", "Medical", "11.1.*.120");
            yield return C("CivilUnit", "Civil", "11.1.*.130");
            yield return C("InfantrySquad", "Infantry Squad", "11.1.*.1.2");
            // ⭐ CE-8307 (agg-behaviors, R-8386; DESIGN_Split_One_Level.md §6 Q-e, X2-I) — the platoon and the company, so a split platoon / company
            //   re-resolves its order at Physical through the routing table's fallback rows (UnitEchelon Platoon 4, Company 5)
            yield return C("InfantryPlatoon", "Infantry Platoon", "11.1.*.1.4");
            yield return C("InfantryCompany", "Infantry Company", "11.1.*.1.5");
            yield return C("TankPlatoon", "Tank Platoon", "11.1.*.2.4");
            yield return C("AirUnit", "Air", "11.2");   // ⭐ CE-19004
            yield return C("AircraftUnit", "Aircraft", "11.2.*.1");
            yield return C("AircraftFlight", "Aircraft Flight", "11.2.*.1.3");
        }
    }

    /// <summary>
    /// ⭐ <c>CE-2138</c> (C2, R-280 (behaviors)) — SISO-REF-010 country codes and names, hard-coded. A country is not a class
    /// (it is orthogonal to what a thing is); it sits beside <see cref="EntityClassTable"/>.
    /// </summary>
    public static class CountryTable
    {
        public const ushort France = 71;
        public const ushort Netherlands = 153;   // ⭐ CE-19040
        public const ushort Italy = 106;   // ⭐ CE-19003
        public const ushort Germany = 78;
        public const ushort Russia = 222;
        public const ushort UnitedKingdom = 224;
        public const ushort UnitedStates = 225;
        public const ushort China = 45;   // ⭐ CE-13187
        public const ushort Finland = 70, SouthKorea = 120;   // ⭐ CE-5121 — SISO-REF-010 v37 (read 2026-12-25)
        /// <summary>⭐ CE-13187 — ⚠ country code unverified: the value the unreal-ig note suggested; no SISO table in the repo and none found. Change it here only.</summary>
        public const ushort Ukraine = 260;
        // ⭐ R-1067 (CE-6557) — the countries the SISO codes of the built-in types use (DisCodes.Country)
        public const ushort Afghanistan = DisCodes.Country.Afghanistan, Iraq = DisCodes.Country.Iraq, Israel = DisCodes.Country.Israel, Sweden = DisCodes.Country.Sweden;

        private static readonly Dictionary<ushort, string> s_names = new()
        {
            [France] = "France", [Germany] = "Germany", [Italy] = "Italy", [Netherlands] = "Netherlands", [Russia] = "Russia",
            [UnitedKingdom] = "United Kingdom", [UnitedStates] = "United States", [China] = "China", [Ukraine] = "Ukraine", [Finland] = "Finland", [SouthKorea] = "South Korea",
            [Afghanistan] = "Afghanistan", [Iraq] = "Iraq", [Israel] = "Israel", [Sweden] = "Sweden",
        };

        /// <summary>Every named country.</summary>
        public static IReadOnlyDictionary<ushort, string> All => s_names;

        /// <summary>The name of <paramref name="code"/>, or null when the table does not name it.</summary>
        public static string? NameOf(ushort code) => s_names.TryGetValue(code, out var n) ? n : null;
    }
}
