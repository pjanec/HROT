using System;
using System.Collections.Generic;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;

namespace Hrot.Core.Tkb
{
    /// <summary>
    /// The ONE shared source of the UrbanCombat TKB templates (types 1002-2007):
    /// CivilianCar, MilitaryAPC, InfantrySoldier, Insurgent, and (⭐ CE-1032) Grenadier and MortarTeam. ⛔ The pedestrian (1001) and child
    /// (1003) are retired (CE-3220 part 2): people are the civilian family, <see cref="CivilianTkbCatalog"/>.
    ///
    /// <para><b>Why this lives in Hrot.Core.</b> These templates used to live in
    /// <c>Fdp.Examples.Scenarios</c>, an assembly referenced by exactly TWO production projects
    /// (Hrot.Editor and HrotStrideApp.Game). SimHost, CGF and IG therefore <i>could not</i> resolve
    /// TkbTypes 1001-2003 even if they wanted to: a scenario referencing 1001 loaded in the Editor and
    /// failed on a cluster node. User ruling 2026-08-30: "if editor builds UrbanCombat stuff then
    /// everyone should, editor is the most advanced in that matter." Seeded from
    /// <c>HrotEnvironment.CreateTkb()</c>, so every host gets identical catalogue CONTENTS.</para>
    ///
    /// <para><b>There used to be TWO copies</b>, both inside <c>UrbanCombatNewScenario</c>: five private
    /// per-template methods used by the scenario's own run, and this public one used by the Editor. They
    /// were identical EXCEPT that the private copy omitted <see cref="CollisionShapeDto"/> from all
    /// five templates - so entities spawned through the scenario's own path had no render model and no
    /// collider. THIS (the Editor's, richer) version is authoritative; the private copy was deleted and
    /// <c>UrbanCombatNewScenario</c> now forwards here. That is the "one unified TKB template source"
    /// the user asked for on 2026-08-31.</para>
    ///
    /// <para>⚠ <b>DEVELOPMENT DEFAULT, NOT THE END STATE.</b> User, 2026-08-31: "these exist as default
    /// for development now, real system would read everything from files synced to all nodes." So this
    /// class is a code-registered seed to make development and tests self-contained; the production
    /// system loads TKB content from files replicated across nodes. Do NOT grow it into the product's
    /// authoring surface, and do not treat its contents as a contract.</para>
    ///
    /// <para>📄 docs/DESIGN_Entity_Creation_Unification.md §3.3.</para>
    /// </summary>
    public static class UrbanCombatTkbCatalog
    {
        /// <summary>⭐ <c>CE-2322</c> (AQ97 A, R-2062) — every soldier type's own SOP: a lone soldier reacts when shot at or hit (under command or
        /// aboard a vehicle its rows stand aside). <c>InertSop</c> on a unit says "no response" explicitly.</summary>
        public const string SoldierSop = "BasicInfantrySop";

        // ── TKB type codes — ⭐ CE-6559: they live in TkbEntityTypes (Urban_*), the ONE file of type ids; this catalogue only builds the templates. ──
        // ⛔ CE-3220 part 2 — 1001 (CivilianPedestrian) and 1003 (CivilianChild) are retired, never reused: see CivilianTkbCatalog.
        // ⛔ 2011 MiddleEastFighterRpg MERGED into 2003 Insurgent (CE-6557, user 2026-12-16: "if they are identical in TKB, then you can merge") — measured:
        //   all 14 descriptors equal but the name (the same Insurgent() call, outfit and RPG + rifle); used by no scenario, macro or recipe. The id stays free.
        /// <summary>⭐ CE-4635 — his fuel as rounds: 10 a second (a fuel shot every 0.1 s keeps the jet lit, FlameJets.LitSeconds 0.25) for ~9 s of flame.</summary>
        public const int FlameShotsPerMinute = 600, FlameFuelShots = 90;

        // ── Tuning constants — moved verbatim with the templates; used only here. ────────────────
        internal const float CivilianVisionRange  = 30f;
        internal const float CivilianHearingRange = 100f;
        private const float SoldierVisionRange   = 150f;
        private const float SoldierHearingRange  = 200f;

        private const float ApcMaxHealth     = 500f;
        private const float SoldierMaxHealth = 100f;

        /// <summary>⭐ CE-4030 — a civilian road vehicle's combat platform: a soft skin, as the technical's pickup (5 mm sheet, 300 hit points,
        /// immobilised below 60 %, a near burst wrecks it). 📌 Measured 2026-10-18: no civilian car type had one, so a burst never damaged a
        /// civilian car and a SUMO car converted by a hit (AQ93 §15 K7) had no health to take the hit on.</summary>
        internal static CombatPlatformDefDto SoftSkinCar() => new()
        {
            ArmorFront = 5, ArmorSide = 5, ArmorRear = 5, ArmorTop = 3,
            MaxHealth = 300f, BlastSusceptibility = 1f, MobilityKillBelowFraction = 0.6f,
        };

        // ⭐ CE-2106 — what each type gives off to EARS (AcousticSignatureDto, R-205 / R-207). First-cut ranges (m), heard when
        //   within both the sound's range and the listener's HearingRange. 📄 docs/DESIGN_Thermal_And_Acoustic_Sensing.md §8.1.
        internal const float FootstepsRange   = 25f;
        private const float CarEngineRange   = 80f;
        private const float ApcEngineRange   = 300f;
        /// <summary>⭐ BR-16 — the RWS station's height on the APC (m): the 2.5 m hull's roof; the weapon's own 0.3 m pivot sits above it.</summary>
        private const float ApcRwsZ = 2.5f;
        internal const float RifleShotRange   = 1500f;   // ⭐ CE-2480 (R-2143) — a rifle's crack at a human's audibility (was 400, and capped by the 200 m ear)
        /// <summary>⭐ CE-4635 — a flamethrower's roar (m): a loud hiss and a whoomph, heard closer than a rifle's crack.</summary>
        internal const float FlameRoarRange  = 200f;
        private const float RpgShotRange     = 1500f;   // ⭐ CE-2480 — a shoulder launch, as NedTkbCatalog's LauncherReport
        private const float RpgBurstRange    = 800f;
        /// <summary>⭐ CE-3284 (Q95 B1) — the 81 mm tube's real carry, shot and burst (the BDC catalogue's <c>Mortar81Report</c>; Sensing §8.5).</summary>
        private const float Mortar81ReportRange = 5000f;

        // ⭐ CE-3136 P-5 (peek-and-fire D9, R-239) — 5 magazines of 30 (was one load of 30, G4: "a duel runs dry in a minute"); a
        //   3 s magazine change. RifleAmmo stays the TOTAL carried (WeaponState.Ammo), the magazine is beside it.
        private const int   RifleMagazine       = 30;
        private const int   RifleAmmo           = 5 * RifleMagazine;
        private const float RifleReloadSeconds  = 3f;
        private const float RifleMuzzleVelocity = 800f;
        // ⭐ M5 (DESIGN_Missiles_And_Ammo §5, programme §2) — the RPG man carries FOUR rockets (was one), lays the launcher 2 s before
        //   each and needs 6 s to load the next; he stands to fire (D-L).
        private const int   RpgAmmo             = 4;
        private const float RpgMuzzleVelocity   = 300f;
        private const float RpgAimSeconds = 2f, RpgReloadSeconds = 6f;

        // ⭐ M5 — the anti-tank teams (§5): the Javelin locks 4 s, carries two, 20 s to mount the next; the NLAW tracks 2.5 s, two tubes.
        private const int   JavelinMissiles = 2;
        private const float JavelinAimSeconds = 4f, JavelinReloadSeconds = 20f, JavelinRange = 2500f, JavelinDamage = 1500f, JavelinSpeed = 140f;
        private const int   NlawTubes = 2;
        private const float NlawAimSeconds = 2.5f, NlawReloadSeconds = 3f, NlawRange = 800f, NlawDamage = 900f, NlawSpeed = 200f;

        // ⭐ M6 (DESIGN_Armour_Hit_Model §2, D-F) — the APC is armoured against rifles, not against a rocket (it was unarmoured: a rifle
        //   took 25 off it per hit). Its health stays as stated.
        private const float ApcArmorFront = 30f, ApcArmorSide = 20f, ApcArmorRear = 15f, ApcArmorTop = 10f;

        // ⭐ CE-3071 — the munitions (docs/DESIGN_Utility_AI_Demo_Scenarios.md §9 calibration). The rifle keeps today's 25 per hit.
        private const float RifleRange = 300f, RiflePenetration = 5f,   RifleDamage = 25f;
        /// <summary>⭐ AQ85 C (R-216) — the rifle's aim dispersion: σ = 6 mils ⇒ a 0.3 m target is hit ~50 % at 100 m standing
        /// still, ~always inside 37 m, ~42 % at 120 m; half that while moving or under fire.</summary>
        public const float RifleDispersionMils = 6f;
        // ⭐ CE-3231 (B-9, §7.12 PI-3) — the pistol: 15-round magazines, a 2 s change, 360 m/s, 50 m, twice the rifle's dispersion.
        private const int   PistolMagazine = 15;
        private const float PistolReloadSeconds = 2f, PistolMuzzleVelocity = 360f, PistolRange = 50f, PistolDispersionMils = 12f;
        private const float RpgRange   = 300f, RpgPenetration   = 300f, RpgDamage   = 400f;

        // ⭐ CE-1032 (W-8) — the warhead mounts. Their numbers are the munition's (MunitionTkbCatalog → the reference library by name);
        //   the mount states only how it is fired: a THROW (15 m/s ⇒ ~23 m at 45°) and a mortar on a reduced charge (60 m/s ⇒ up to
        //   ~370 m, fired high). No DamagePerHit/Penetration: a direct hit is the flat default; the warhead does the work.
        internal const int   GrenadeCount = 4;   // ⭐ CE-4987 — shared with the NED catalog's US grenadier (one figure, not a copy)
        /// <summary>⭐ CE-2260 (CB-71) — the assault rifleman's stun grenades and fragmentation grenades.</summary>
        private const int   AssaultStunGrenades = 2, AssaultFragGrenades = 2;
        /// <summary>⭐ <c>CE-2278</c> (DA-12, DA-G) — smoke grenades a Grenadier / AssaultRifleman carries beside his M67s: a second LOADOUT entry of
        /// the same grenade mount (⛔ not a new mount — the replicated per-mount ammo carries mounts 0…3 and the AssaultRifleman's are full). The
        /// M67 stays entry 0 (the weapon brain's throw); a squad's <c>ThrowSmoke</c> loads the smoke for one throw (FireAtPoint, round Smoke).</summary>
        internal const int   SmokeGrenades = 2;

        private static List<AmmoLoadDto> FragAndSmoke(int frags) => new()
        {
            new AmmoLoadDto { AmmoGuid = TkbEntityTypes.Munition_M67Grenade, Rounds = frags },
            new AmmoLoadDto { AmmoGuid = TkbEntityTypes.Munition_SmokeGrenade, Rounds = SmokeGrenades },
        };
        internal const float GrenadeThrowSpeed = 15f, GrenadeRange = 25f;
        private const int   MortarBombs = 10;
        private const float MortarMuzzleVelocity = 60f, MortarRange = 360f;

        /// <summary>
        /// Registers all the UrbanCombat entity blueprints (1002–2007) into <paramref name="tkb"/>.
        ///
        /// <para>⚠ <c>TkbDatabase.Register</c> THROWS on a duplicate name or type, so call this exactly
        /// once per database. <c>HrotEnvironment.CreateTkb()</c> already does; a host that uses
        /// <c>CreateTkb()</c> must NOT call this again.</para>
        /// </summary>
        public static void RegisterAll(ITkbDatabase tkb)
        {
            if (tkb == null) throw new ArgumentNullException(nameof(tkb));

            // ⭐⭐⭐ P3 step 0 — EVERY template here declares SimTransform BIRTH-CRITICAL.
            //   📄 docs/DESIGN_Role_Affinity_Ownership.md §3.1. Under role-affinity ownership a node
            //   owns a component only if it holds that component's role — applied to POSITION that is
            //   wrong: a Brain-role node (CGF) creating one of these would produce SimTransform
            //   UNOWNED, and since every egress translator gates on HasAuthority the spawn coordinate
            //   would be written correctly and NEVER PUBLISHED. Peers would see the origin.
            //   ⭐ Safe on all five even though none lists SimTransform as a MandatoryComponent: the
            //   create leg intersects this set with the entity's LIVE component mask, so a template
            //   whose entity never receives one contributes no bits. ⛔ UNDER-declaring is the
            //   dangerous direction, and it is silent.
            //   ⚠ Nothing reads it yet — steps 1-3 of that design are the consumers.

            // ⛔ CE-3220 part 2 (civilians B-2, B2-c; docs/DESIGN_Civilians_And_Crowd_Control.md §7.2b) — CivilianPedestrian (1001) and
            //   CivilianChild (1003) are RETIRED, never reused: a person is one of the civilian family (CivilianTkbCatalog 1101–1104).

            // CivilianCar (1002)
            {
                var t = new TkbTemplate("CivilianCar", TkbEntityTypes.Urban_CivilianCar);
                Master(t, "CivilianCar");   // ⭐ CE-11042 — SISO-REF-010 Car › Generic
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.OrientedBox, ShapeHeight = 1.5f });
                var car = CarrierDefDto.PassengerSeats(4);   // ⭐ CE-2151 (R-2009) — a car seats four: ⭐ CE-13466 the driver (seat 0, below) and three
                // ⭐ CE-3233 (civilians B-11b, AW-12, §7.13 ST-9) — and its BOOT: one cargo station, stowed and concealed (a car bomb's load
                //   is seen by nobody and fired by nobody), appended after the seats
                car.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Cargo, Stowed = true, Concealed = true, Exposed = false });
                // ⭐⭐ CE-13410 (S6 §19, CJ-4) — its four DOORS and where its people sit: seat 0 is at the FRONT LEFT (every saved scenario has its driver there), 1 beside him, 2 back left, 3 back right.
                //   ⭐ CE-13418 — the numbers are the police cruiser's, measured in the IG's boarding lab, on this car's width
                foreach (var (seat, x, y) in new[] { (0, 0.02f, 0.40f), (1, 0.02f, -0.40f), (2, -0.92f, 0.40f), (3, -0.92f, -0.40f) })
                    car.Seats[seat] = car.Seats[seat] with
                    {
                        X = x, Y = y, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit,
                        // ⭐⭐ CE-13466 — and seat 0 IS the driver's (CJ-4), as on every other traffic car. ⛔ It was a Passenger seat behind a door that serves the Driver: a player who got in
                        //   there was a passenger (no drive, no hand-over to the wheel), and the image generator drew him as one
                        Role = seat == 0 ? Fdp.Toolkit.Behavior.Components.SeatRole.Driver : Fdp.Toolkit.Behavior.Components.SeatRole.Passenger,
                    };
                t.AddDescriptor(new VehicleOpeningsDto
                {
                    Openings =
                    {
                        VehicleDoors.Side(VehicleDoors.FrontLeft, DoorName.FrontLeft, BoardingStyle.Sit, 0.95f, 2.0f, 0.02f, 0.40f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0),
                        VehicleDoors.Side(VehicleDoors.FrontRight, DoorName.FrontRight, BoardingStyle.Sit, 0.95f, 2.0f, 0.02f, -0.40f, null, 1),
                        VehicleDoors.Side(VehicleDoors.RearLeft, DoorName.RearLeft, BoardingStyle.Sit, -0.20f, 2.0f, -0.92f, 0.40f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 2),
                        VehicleDoors.Side(VehicleDoors.RearRight, DoorName.RearRight, BoardingStyle.Sit, -0.20f, 2.0f, -0.92f, -0.40f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 3),
                    },
                });
                t.AddDescriptor(car);
                // ⭐ CE-3473 — its MASS (a sedan, 1.4 t): it was 0 ("unknown"), so the contact rule's ramming row (≥ 800 kg) never took a car on RamTarget. Below the
                //   AT mine's 1500 kg and the crush 3500 kg, so neither changes; a strike's harm is × √(1400/1500) ≈ 0.97 of the unknown-mass default.
                t.AddDescriptor(new VehicleParametersDto { Length = 4.5f, Width = 2.0f, MaxSpeedFwd = 25.0f, MaxAccel = 3.0f, Mass = 1400f });
                t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierCivilian, BrainTier = 0, CanMove = true });
                t.AddDescriptor(Sounds(CarEngineRange, SoundSourceClass.WheeledEngine));
                t.AddDescriptor(new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = "passenger", Weight = 6f });   // ⭐ AQ93 T1 — SUMO drives it too
                t.AddDescriptor(new VisualDefinitionDto { ColorHex = "", BodyStyle = "Sedan" });   // ⭐ CE-1457 — a sedan; no type colour
                t.AddDescriptor(SoftSkinCar());   // ⭐ CE-4030 — it can be hit
                tkb.Register(t);
            }

            // ⭐ AQ93 §12 T1 (R-4056) — the rest of the traffic: each its own type (its own model and size), SUMO's share by weight.
            // ⭐ CE-1457 (§6ad-3 TC3) — every traffic type names its BODY STYLE (a kit of its own in the 3-D map); the passenger mix is Sedan 3 · Estate 2 ·
            //   Hatchback 3 · Suv 2 · CivilianCar (a Sedan, above) 6
            // ⭐ CE-11042 (R-11020) — each kind its own SISO-REF-010 DIS type, so a DIS-only image generator tells a bus from a sedan:
            //   Car 81 › 43 sedan / 63 wagon / 52 5-door hatchback (compact) / 113 SUV; Single Unit Cargo Truck 83 › 74 delivery van / 101 box
            //   delivery truck; Bus 82 › 1 commuter (flat nose). Values from open-dis7's enumerations (generated from SISO-REF-010).
            TrafficCar(tkb, "Sedan", TkbEntityTypes.Urban_TrafficSedan, 4.6f, 1.8f, 1.45f, 24f, "passenger", 3f, "Sedan");
            TrafficCar(tkb, "Estate", TkbEntityTypes.Urban_TrafficEstate, 4.7f, 1.82f, 1.5f, 24f, "passenger", 2f, "Estate");
            TrafficCar(tkb, "Hatchback", TkbEntityTypes.Urban_TrafficHatchback, 3.7f, 1.66f, 1.5f, 22f, "passenger", 3f, "SmallHatch");
            TrafficCar(tkb, "Suv", TkbEntityTypes.Urban_TrafficSuv, 4.6f, 1.9f, 1.75f, 23f, "passenger", 2f, "Suv");
            TrafficCar(tkb, "DeliveryVan", TkbEntityTypes.Urban_TrafficVan, 5.3f, 2.0f, 2.3f, 20f, "delivery", 1.5f, "Van");
            TrafficCar(tkb, "CityBus", TkbEntityTypes.Urban_TrafficBus, 11.34f, 2.68f, 3.05f, 15f, "bus", 0.4f, "Bus");
            TrafficCar(tkb, "BoxTruck", TkbEntityTypes.Urban_TrafficTruck, 11.6f, 2.5f, 3.3f, 18f, "truck", 0.6f, "BoxTruck");
            VehicleInteriors(tkb);

            // MilitaryAPC (2001)
            {
                var t = new TkbTemplate("MilitaryAPC", TkbEntityTypes.Urban_MilitaryApc);
                Master(t, "MilitaryAPC");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.OrientedBox, ShapeHeight = 2.5f });
                var apc = CarrierDefDto.PassengerSeats(8);   // ⭐ CE-2151 (R-2009) — the APC carries a squad (the convoy ambush boards five)
                // ⭐ BR-16 (Urban Battle §4 ⑧; R-1001 — a vehicle's weapon is a TKB preset) — a 12.7 mm REMOTE weapon station: a Gunner
                //   seat (8, enclosed — he works it from inside) that starts with a soldier, and the roof station (9) it operates — a pintle,
                //   the M2's own all-round limits, NeedsGunner — that starts with an M2. Appended: seats 0–7 stay the indices scenarios name.
                apc.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = TkbEntityTypes.Urban_InfantrySoldier, Exposed = false });
                apc.Seats.Add(new SeatDto
                {
                    Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Pintle, OperatedBy = 8, NeedsGunner = true,
                    Z = ApcRwsZ, StartWith = Hrot.Map.Common.TkbEntityTypes.WeaponSystem_M2Hmg,
                });
                t.AddDescriptor(apc);
                t.AddDescriptor(new VehicleParametersDto { Length = 7.0f, Width = 3.5f, MaxSpeedFwd = 12.0f, MaxAccel = 2.0f });
                t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierHsm, CanMove = true, CanInteract = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = ApcMaxHealth, MobilityKillBelowFraction = 1f,   // CE-3092 — the APC's mobility kill (PACK-M002)
                    ArmorFront = ApcArmorFront, ArmorSide = ApcArmorSide, ArmorRear = ApcArmorRear, ArmorTop = ApcArmorTop,   // ⭐ M6
                    BlastSusceptibility = 0.3f });   // ⭐ R-2019 D-M2 (AE3) — a light APC (20 mm sides): close blast hurts it
                t.AddDescriptor(Sounds(ApcEngineRange, SoundSourceClass.WheeledEngine));
                tkb.Register(t);
            }

            // InfantrySoldier (2002) — ⭐ CE-4146: the ONE rifle (it carries Category SmallArms; the inline copies did not, so their barrel heat was a
            //   tank gun's) · ⭐ CE-3231 (B-9): his sidearm, mount 1 (the hands go to 2)
            Soldier(tkb, "InfantrySoldier", TkbEntityTypes.Urban_InfantrySoldier, Rifle(), Pistol());
            // ⭐ CE-2562 (behaviors, 2026-12-14) — InfantryMachineGunner (2028): the SAME soldier with the squad's machine gun (the PKM / M240 class,
            //   MachineGun()) as mount 0 and his sidearm. 📐 pc-defend-house: NED's gunner types (207 / 208) carry the gun but none of the infantry
            //   soldier's parts (stance, stress, look, under-fire move) — they walked to their posts and never fired. A scenario gives him the role
            //   ("Designation": "MachineGunner"); the post plan puts him on the longest view (D-2h), FireBursts fires his bursts (R-2167).
            Soldier(tkb, "InfantryMachineGunner", TkbEntityTypes.Urban_InfantryMachineGunner, MachineGun(), Pistol());
            // ⭐ CE-3890 (K-5) — InfantrySoldierHumanEyes (2029): the SAME soldier with a 200° field of view (LD-1's human eyes, before LD-4 narrows 2002 itself).
            //   📐 ld-sentry-surprise authored 200° as a PerceptionReceptor block, ignored on load since CE-168 — its sentry saw all round, the same as its 360° control.
            SoldierCore(tkb, "InfantrySoldierHumanEyes", TkbEntityTypes.Urban_InfantrySoldierHumanEyes, HumanFieldOfViewDegrees, Rifle(), Pistol());

            // ⭐ CE-3510 (training §22 RW-1 / RW-5) — TraineeBody (2017): the InfantrySoldier with NO WeaponSuiteDto. His weapon channel comes from his brain
            //   tier (BehaviorTkbTranslator), so he fires the weapon in his hands (WeaponSystems.PrimaryMount: no own mount 0 ⇒ his first controlled,
            //   un-stowed weapon). ⛔ never armed here: an armed body would hold TWO rifles and PrimaryMount prefers his own (§22.6 R-4).
            {
                var t = new TkbTemplate("TraineeBody", TkbEntityTypes.Urban_TraineeBody);
                Master(t, "TraineeBody");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });
                t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
                t.AddDescriptor(new InjuryDefDto());
                t.AddDescriptor(CarrierDefDto.PersonCarrier());   // seat 1 the HANDS (his weapon), 4–7 the device kit (his replica's device)
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps));   // his shots sound from the weapon (its own report)
                t.AddDescriptor(BuildMannequinAnimationDef());
                tkb.Register(t);
            }

            // ⭐ CE-3220 part 2 (Civilians §7.2b) — UnarmedFighter (2008): the retired 1001's body (no weapon, no brain, a civilian's senses and
            //   footsteps, a soldier's health) under the Infantry class, so a soldier judges him on STATUS (AW-21) — a Civilian-class person
            //   who has done nothing hostile is no target, whatever his side. The scenarios' unarmed hostiles and decoys are these.
            {
                var t = new TkbTemplate("UnarmedFighter", TkbEntityTypes.Urban_UnarmedFighter);
                Master(t, "UnarmedFighter");
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });   // ⭐ CE-18076 — placed in the editor he had NO health: nothing could hurt him (a scenario's own Health still wins)
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.7f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });
                t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierTactical, BrainTier = 0, CanMove = true, CanInteract = true });
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = CivilianVisionRange, HearingRange = CivilianHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps));
                tkb.Register(t);
            }

            // ⭐ CE-1032 — Grenadier (2004): the InfantrySoldier, plus hand grenades on mount 1
            {
                var t = new TkbTemplate("Grenadier", TkbEntityTypes.Urban_Grenadier);
                Master(t, "Grenadier");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });   // ⭐ AQ88 A (R-265) — a person can RUN (was 2.0, every run clamped to a walk); the stance scales it (StanceSpeed)
                t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
                t.AddDescriptor(new InjuryDefDto());   // ⭐ CE-2155 (R-2011) — wounded, incapacitated, bleeds out
                t.AddDescriptor(CarrierDefDto.PersonCarrier());   // ⭐ CE-2152 (R-2011 C1) — carries or drags one casualty
                t.AddDescriptor(new WeaponSuiteDto { Mounts =
                {
                    Rifle() /* ⭐ CE-4146 — the ONE rifle (it carries Category SmallArms; the inline copies did not, so their barrel heat was a tank gun's) */,
                    new WeaponMountDto { WeaponType = "M67_HandGrenade", InitialAmmunition = GrenadeCount, MuzzleVelocity = GrenadeThrowSpeed, Range = GrenadeRange, AmmoGuid = TkbEntityTypes.Munition_M67Grenade, Category = WeaponCategory.Grenade, Loadout = FragAndSmoke(GrenadeCount) },   // ⭐ CE-2278 — + smoke (entry 1)   // ⭐ WL-4 (W-5) — the category the weapon brain reads
                    Pistol(),   // ⭐ CE-3231 (B-9) — his sidearm, mount 2 AFTER the grenades (PI-2: the grenade stays mount 1; the hands go to 3)
                } });
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, RifleShotRange, SoundSourceClass.SmallArms, RpgBurstRange));
                t.AddDescriptor(BuildMannequinAnimationDef());
                tkb.Register(t);
            }

            // ⭐ CE-4635 FL-1 (R-3111; docs/designs/weapons/DESIGN_Flame_Weapons.md F-6) — FlamethrowerSoldier (2022): the InfantrySoldier with a man-portable
            //   FLAMETHROWER as his ONLY mount (so an order to fire uses it — mount 0, the one FlameJets reads); its fuel is the flame munition
            {
                var t = new TkbTemplate("FlamethrowerSoldier", TkbEntityTypes.Urban_FlamethrowerSoldier);
                Master(t, "FlamethrowerSoldier");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });   // ⭐ AQ88 A (R-265) — a person can RUN (was 2.0, every run clamped to a walk); the stance scales it (StanceSpeed)
                t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
                t.AddDescriptor(new InjuryDefDto());   // ⭐ CE-2155 (R-2011) — wounded, incapacitated, bleeds out
                t.AddDescriptor(CarrierDefDto.PersonCarrier());   // ⭐ CE-2152 (R-2011 C1) — carries or drags one casualty
                t.AddDescriptor(new WeaponSuiteDto { Mounts =
                {
                    new WeaponMountDto { WeaponType = "M7-6_flamethrower", Category = WeaponCategory.Flamethrower, AmmoGuid = TkbEntityTypes.Munition_FlameFuel, InitialAmmunition = FlameFuelShots,
                                         RateOfFire = FlameShotsPerMinute, Range = MunitionTkbCatalog.FlameReachM, MuzzleVelocity = 40f },
                } });
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, FlameRoarRange, SoundSourceClass.Flame));
                t.AddDescriptor(BuildMannequinAnimationDef());
                tkb.Register(t);
            }

            // ⭐ CE-2260 BC-4 (CB-71) — AssaultRifleman (2009): the InfantrySoldier, plus stun grenades (mount 1) and M67 (mount 2) for the room
            //   drill's "bang out" (§7.3); the hands go to 3 — no pistol (four mounts is all dtWeaponAmmo carries). Only the clearing demos field him — the InfantrySoldier
            //   stays grenade-free, so no other demo's weapon brain starts throwing (R-261).
            {
                var t = new TkbTemplate("AssaultRifleman", TkbEntityTypes.Urban_AssaultRifleman);
                Master(t, "AssaultRifleman");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });
                t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
                t.AddDescriptor(new InjuryDefDto());
                t.AddDescriptor(CarrierDefDto.PersonCarrier());
                t.AddDescriptor(new WeaponSuiteDto { Mounts =
                {
                    Rifle() /* ⭐ CE-4146 — the ONE rifle (it carries Category SmallArms; the inline copies did not, so their barrel heat was a tank gun's) */,
                    new WeaponMountDto { WeaponType = "Stun_Grenade", InitialAmmunition = AssaultStunGrenades, MuzzleVelocity = GrenadeThrowSpeed, Range = GrenadeRange, AmmoGuid = TkbEntityTypes.Munition_StunGrenade, Category = WeaponCategory.Grenade },
                    new WeaponMountDto { WeaponType = "M67_HandGrenade", InitialAmmunition = AssaultFragGrenades, MuzzleVelocity = GrenadeThrowSpeed, Range = GrenadeRange, AmmoGuid = TkbEntityTypes.Munition_M67Grenade, Category = WeaponCategory.Grenade, Loadout = FragAndSmoke(AssaultFragGrenades) },   // ⭐ CE-2278 — + smoke (entry 1)
                } });   // ⚠ no pistol: the hands make mount 3, the last the replicated per-mount ammo carries (dtWeaponAmmo, 0…3)
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, RifleShotRange, SoundSourceClass.SmallArms));
                t.AddDescriptor(BuildMannequinAnimationDef());
                tkb.Register(t);
            }

            // ⭐ CE-1032 — MortarTeam (2005): an 81 mm mortar, fired high at a point
            {
                var t = new TkbTemplate("MortarTeam", TkbEntityTypes.Urban_MortarTeam);
                Master(t, "MortarTeam");
                t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
                t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 4.0f, MaxAccel = 2.0f });   // ⭐ AQ88 A (R-265) — a loaded crew runs slower than a rifleman (was 1.5)
                t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true });
                t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
                t.AddDescriptor(new InjuryDefDto());   // ⭐ CE-2155 (R-2011) — wounded, incapacitated, bleeds out
                t.AddDescriptor(CarrierDefDto.PersonCarrier());   // ⭐ CE-2152 (R-2011 C1) — carries or drags one casualty
                t.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { WeaponType = "81mm_M252", InitialAmmunition = MortarBombs, MuzzleVelocity = MortarMuzzleVelocity, Range = MortarRange, AmmoGuid = TkbEntityTypes.Munition_81mmMortarHe } } });
                t.AddDescriptor(new PocketItemsDto { Binoculars = true });   // ⭐ CE-3234 (B-12, HI-3) — the crew watches its fall of shot
                t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
                t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, Mortar81ReportRange, SoundSourceClass.HeavyWeapon, Mortar81ReportRange, SoundFamily.Mortar));   // ⭐ CE-3283 / CE-3284 — an 81 mm, heard 5 km (was the RPG's 500 m)
                t.AddDescriptor(BuildMannequinAnimationDef());
                tkb.Register(t);
            }

            // ⭐ M5 — JavelinTeam (2006) and NlawGunner (2007): an anti-tank weapon (mount 0) and a rifle (mount 1)
            AntiTank(tkb, "JavelinTeam", TkbEntityTypes.Urban_JavelinTeam, JavelinRange, new WeaponMountDto { WeaponType = "Javelin_ATGM", InitialAmmunition = JavelinMissiles, MuzzleVelocity = JavelinSpeed, Range = JavelinRange,
                DamagePerHit = JavelinDamage, AmmoGuid = TkbEntityTypes.Munition_JavelinMissile, Category = WeaponCategory.Atgm,
                MagazineSize = 1, ReloadSeconds = JavelinReloadSeconds, AimSeconds = JavelinAimSeconds });
            AntiTank(tkb, "NlawGunner", TkbEntityTypes.Urban_NlawGunner, NlawRange, new WeaponMountDto { WeaponType = "NLAW", InitialAmmunition = NlawTubes, MuzzleVelocity = NlawSpeed, Range = NlawRange,
                DamagePerHit = NlawDamage, AmmoGuid = TkbEntityTypes.Munition_NlawMissile, Category = WeaponCategory.Atgm,
                MagazineSize = 1, ReloadSeconds = NlawReloadSeconds, AimSeconds = NlawAimSeconds });

            // Insurgent (2003) + the Middle-East fighters (2010-2012, CE-4648 OF-10) — ONE helper builds them all from the insurgent template
            //   (⛔ no second copy of its descriptors); ⭐ OF-12: the Insurgent himself wears the fighter wardrobe now (a camouflaged soldier read as a
            //   soldier of the hostile side). Behaviour, body, senses and the RPG + rifle of the 2003 are unchanged.
            Insurgent(tkb, "Insurgent", TkbEntityTypes.Urban_Insurgent, OutfitCatalog.MiddleEastFighter, RpgLauncher(), AkRifle());
            Insurgent(tkb, "MiddleEastFighter", TkbEntityTypes.Urban_MiddleEastFighter, OutfitCatalog.MiddleEastFighter, AkRifle());
            Insurgent(tkb, "MiddleEastMachineGunner", TkbEntityTypes.Urban_MiddleEastMachineGunner, OutfitCatalog.MiddleEastFighter, MachineGun());
            // ⭐ CE-4648 (R-1066) — the Afghan fighters: the SAME helper, the Afghan wardrobe
            Insurgent(tkb, "AfghanFighter", TkbEntityTypes.Urban_AfghanFighter, OutfitCatalog.AfghanFighter, AkRifle());
            Insurgent(tkb, "AfghanFighterRpg", TkbEntityTypes.Urban_AfghanFighterRpg, OutfitCatalog.AfghanFighter, RpgLauncher(), AkRifle());
            Insurgent(tkb, "AfghanMachineGunner", TkbEntityTypes.Urban_AfghanMachineGunner, OutfitCatalog.AfghanFighter, MachineGun());
            // ⭐ CE-4649 (BW-12) — the Archer and the Crossbowman: the same template, everyday clothes (OutfitCatalog.Archer), their silent weapon
            Insurgent(tkb, "GangMember", TkbEntityTypes.Urban_GangMember, OutfitCatalog.Gang, AkRifle());   // ⭐ CE-13391 — street clothes, a rifle or a pistol
            Insurgent(tkb, "GangMemberPistol", TkbEntityTypes.Urban_GangMemberPistol, OutfitCatalog.Gang, Pistol());
            Insurgent(tkb, "Archer", TkbEntityTypes.Urban_Archer, OutfitCatalog.Archer, Bow());
            Insurgent(tkb, "Crossbowman", TkbEntityTypes.Urban_Crossbowman, OutfitCatalog.Archer, Crossbow());
            ArcheryTarget(tkb);
            ScoringTargets(tkb);   // ⭐ B-2 (CE-4798) — the five scoring-face props
        }

        /// <summary>⭐ <c>CE-2562</c> — THE regular infantry soldier's template (the InfantrySoldier 2002, extracted unchanged): his body, gait, brain
        /// tier, health, injury, carrier, senses, sounds and animation, with <paramref name="mounts"/> as his weapons.</summary>
        private static void Soldier(ITkbDatabase tkb, string name, long type, params WeaponMountDto[] mounts) => SoldierCore(tkb, name, type, 360f, mounts);

        /// <summary>⭐ CE-3890 — a human's field of view (DESIGN_Look_Direction_And_FOV, the decision: "narrow humans to ~200°").</summary>
        public const float HumanFieldOfViewDegrees = 200f;

        private static void SoldierCore(ITkbDatabase tkb, string name, long type, float fieldOfViewDegrees, params WeaponMountDto[] mounts)
        {
            var t = new TkbTemplate(name, type);
            Master(t, name);
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
            t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });   // ⭐ AQ88 A (R-265) — a person can RUN (was 2.0, every run clamped to a walk); the stance scales it (StanceSpeed)   // ⭐ CE-3112 — a human: the Infantry navmesh layer + the pedestrian presets (was unset ⇒ PersonalCar)
            t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });   // ⭐ 5d-2 — doors
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
            t.AddDescriptor(new InjuryDefDto());   // ⭐ CE-2155 (R-2011) — wounded, incapacitated, bleeds out
            t.AddDescriptor(CarrierDefDto.PersonCarrier());   // ⭐ CE-2152 (R-2011 C1) — carries or drags one casualty
            var suite = new WeaponSuiteDto();
            foreach (var m in mounts) suite.Mounts.Add(m);
            t.AddDescriptor(suite);
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = fieldOfViewDegrees });
            t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, RifleShotRange, SoundSourceClass.SmallArms));
            t.AddDescriptor(BuildMannequinAnimationDef());  // ST-011
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐ <c>CE-4648</c> (OF-10, OF-12) — the INSURGENT template, one place: an irregular with <paramref name="mounts"/>, no helmet or vest, the
        /// insurgent temperament, the soldier SOP and brain, wearing <paramref name="outfit"/>. 2003 (RPG + rifle) is its first instance; the Middle-East
        /// fighters are the same descriptors with another weapon set.
        /// </summary>
        internal static void Insurgent(ITkbDatabase tkb, string name, long type, OutfitDto outfit, params WeaponMountDto[] mounts)
        {
            var t = new TkbTemplate(name, type);
            Master(t, name);
            t.AddDescriptor(TemperamentDto.Insurgent());   // ⭐ CE-2269 TS-2/TS-3 — an insurgent obeys little (0.3, ± his own spread)
            t.AddDescriptor(new PocketItemsDto { Phone = true });   // ⭐ CE-3234 (B-12, HI-3/HI-6) — a phone: his charge's remote trigger
            t.AddDescriptor(outfit);   // ⭐ CE-4648 (OF-11) — what he wears; the wardrobe wins over his Infantry class
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
            t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 6.0f, MaxAccel = 2.5f });   // ⭐ AQ88 A (R-265) — a person can RUN (was 2.0, every run clamped to a walk); the stance scales it (StanceSpeed)   // ⭐ CE-3112 — a human: the Infantry navmesh layer + the pedestrian presets (was unset ⇒ PersonalCar)
            t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });   // ⭐ 5d-2 — doors
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
            t.AddDescriptor(new InjuryDefDto());   // ⭐ CE-2155 (R-2011) — wounded, incapacitated, bleeds out
            // ⭐ CE-3210 (hit location HL-12) — the class template (bodies.json "Soldier") gives a helmet and a vest; an insurgent wears
            //   neither: a SPARSE override of the two armour fields it changes, nothing else restated.
            t.AddDescriptor(new BodyZonesDto { Zones =
            {
                new BodyZoneDto { Zone = "Head",  ArmourSide = 0, ArmourRear = 0, ArmourTop = 0 },
                new BodyZoneDto { Zone = "Torso", ArmourFront = 0, ArmourRear = 0 },
            } });
            t.AddDescriptor(CarrierDefDto.PersonCarrier());   // ⭐ CE-2152 (R-2011 C1) — carries or drags one casualty
            var suite = new WeaponSuiteDto();
            foreach (var m in mounts) suite.Mounts.Add(m);
            t.AddDescriptor(suite);
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = SoldierVisionRange, HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
            bool rpg = System.Array.Exists(mounts, m => m.Category == WeaponCategory.Atgm || m.AmmoGuid == TkbEntityTypes.Munition_Rpg7Rocket);
            bool silent = mounts.Length > 0 && System.Array.TrueForAll(mounts, m => m.Category == WeaponCategory.Bow || m.AmmoGuid == (ulong)TkbEntityTypes.Munition_ThrowingHatchet);   // ⭐ CE-4650 — a thrown hatchet makes no report either   // ⭐ CE-4649 (BW-9) — a bow is heard by nobody
            t.AddDescriptor(silent ? Sounds(FootstepsRange, SoundSourceClass.Footsteps) : rpg ? Sounds(FootstepsRange, SoundSourceClass.Footsteps, RpgShotRange, SoundSourceClass.HeavyWeapon, RpgBurstRange, SoundFamily.Launcher)   // ⭐ CE-3283 — an RPG / an ATGM
                                : Sounds(FootstepsRange, SoundSourceClass.Footsteps, RifleShotRange, SoundSourceClass.SmallArms));
            t.AddDescriptor(BuildMannequinAnimationDef());  // ST-011
            tkb.Register(t);
        }

        /// <summary>⭐ M5 — the insurgent's RPG (mount 0 where he has one): a one-round launcher, aimed, fired standing.</summary>
        private static WeaponMountDto RpgLauncher() => new()
        {
            WeaponType = "RPG-7", InitialAmmunition = RpgAmmo, MuzzleVelocity = RpgMuzzleVelocity, Range = RpgRange, Penetration = RpgPenetration, DamagePerHit = RpgDamage, AmmoGuid = TkbEntityTypes.Munition_Rpg7Rocket /* ⭐ LR-1 (R-271) */,
            MagazineSize = 1, ReloadSeconds = RpgReloadSeconds, AimSeconds = RpgAimSeconds, FireOnMove = false,   // ⭐ M5
        };

        /// <summary>
        /// ⭐ <c>CE-4649</c> (BW-11) — the ARCHERY TARGET: a prop (no brain, no weapon) the rounds can strike — a thin oriented box 1.2 m wide and 1.4 m high with a plenty of health, so it
        /// is a body an arrow's raycast meets; its <see cref="ArcheryTargetDto"/> is the scoring face (centre 1.0 m up, 10 rings of 6 cm).
        /// </summary>
        private static void ArcheryTarget(ITkbDatabase tkb)
        {
            var t = new TkbTemplate("ArcheryTarget", TkbEntityTypes.Urban_ArcheryTarget);
            // a culture feature (a prop). ✅ In the palette since CE-4806 (ui gave it its stand and face picture; the rail
            //   S1_EveryPlaceableBuiltInType_HasAFamily): a scenario still places it by its id (2015).
            Master(t, "ArcheryTarget");
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.OrientedBox, ShapeHeight = 1.4f });
            t.AddDescriptor(new BodyGeometryDto { Length = 0.3f, Width = 1.2f, Height = 1.4f });
            t.AddDescriptor(new VehicleParametersDto { Length = 0.3f, Width = 1.2f, MaxSpeedFwd = 0f, MaxAccel = 0f });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 100000f });
            t.AddDescriptor(new ArcheryTargetDto());
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐⭐ B-2 (CE-4798; docs/designs/training/DESIGN_Marksmanship_Training.md §15 B2-5) — the five SCORING-FACE targets: the archery prop's shape (a 0.3 m thin oriented box, a plenty of health) with a
        /// <see cref="ScoringFaceDto"/> each, hidden from the palette until ui gives them looks. ⚠ Starter numbers (tuning is data): zone positions are metres from the face centre, x to the shooter's right, y up.
        /// </summary>
        private static void ScoringTargets(ITkbDatabase tkb)
        {
            var rings = new List<ScoringZoneDto>();
            for (int k = 1; k <= 10; k++) rings.Add(new ScoringZoneDto { Name = (11 - k).ToString(System.Globalization.CultureInfo.InvariantCulture), Shape = ZoneShape.Circle, SizeX = k * 0.05f, Score = 11 - k });
            ScoringProp(tkb, "RoundTenRing", TkbEntityTypes.Urban_RoundTenRing, propWidth: 1.2f, propHeight: 1.6f, new ScoringFaceDto { FaceCentreZ = 1.0f, Width = 1.0f, Height = 1.0f, Zones = rings });
            ScoringProp(tkb, "FullSilhouette", TkbEntityTypes.Urban_FullSilhouette, propWidth: 0.7f, propHeight: 1.7f, new ScoringFaceDto
            {
                FaceCentreZ = 0.85f, Width = 0.5f, Height = 1.5f,
                Zones =
                {
                    new ScoringZoneDto { Name = "centre chest", Shape = ZoneShape.Circle, CentreY = 0.25f, SizeX = 0.08f, Score = 10 },
                    new ScoringZoneDto { Name = "head", Shape = ZoneShape.Ellipse, CentreY = 0.58f, SizeX = 0.08f, SizeY = 0.11f, Score = 8 },
                    new ScoringZoneDto { Name = "torso", Shape = ZoneShape.Rect, CentreY = 0.12f, SizeX = 0.17f, SizeY = 0.38f, Score = 6 },
                    new ScoringZoneDto { Name = "outer", Shape = ZoneShape.Rect, SizeX = 0.22f, SizeY = 0.72f, Score = 3 },
                },
            });
            ScoringProp(tkb, "HalfSilhouette", TkbEntityTypes.Urban_HalfSilhouette, propWidth: 0.7f, propHeight: 1.45f, new ScoringFaceDto
            {
                FaceCentreZ = 1.0f, Width = 0.5f, Height = 0.65f,
                Zones =
                {
                    new ScoringZoneDto { Name = "centre chest", Shape = ZoneShape.Circle, CentreY = -0.02f, SizeX = 0.08f, Score = 10 },
                    new ScoringZoneDto { Name = "head", Shape = ZoneShape.Ellipse, CentreY = 0.2f, SizeX = 0.08f, SizeY = 0.1f, Score = 8 },
                    new ScoringZoneDto { Name = "torso", Shape = ZoneShape.Rect, CentreY = -0.05f, SizeX = 0.17f, SizeY = 0.2f, Score = 6 },
                    new ScoringZoneDto { Name = "outer", Shape = ZoneShape.Rect, SizeX = 0.22f, SizeY = 0.3f, Score = 3 },
                },
            });
            ScoringProp(tkb, "HeadTarget", TkbEntityTypes.Urban_HeadTarget, propWidth: 0.45f, propHeight: 1.7f, new ScoringFaceDto
            {
                FaceCentreZ = 1.5f, Width = 0.25f, Height = 0.30f,
                Zones =
                {
                    new ScoringZoneDto { Name = "centre", Shape = ZoneShape.Circle, SizeX = 0.04f, Score = 10 },
                    new ScoringZoneDto { Name = "head", Shape = ZoneShape.Ellipse, SizeX = 0.10f, SizeY = 0.13f, Score = 8 },
                    new ScoringZoneDto { Name = "outer", Shape = ZoneShape.Rect, SizeX = 0.115f, SizeY = 0.14f, Score = 3 },
                },
            });
            ScoringProp(tkb, "NoShootSilhouette", TkbEntityTypes.Urban_NoShootSilhouette, propWidth: 0.7f, propHeight: 1.7f, new ScoringFaceDto
            {
                FaceCentreZ = 0.85f, Width = 0.5f, Height = 1.5f, NoShoot = true,
                Zones =
                {
                    new ScoringZoneDto { Name = "head", Shape = ZoneShape.Ellipse, CentreY = 0.58f, SizeX = 0.08f, SizeY = 0.11f, Score = -1, Required = true },
                    new ScoringZoneDto { Name = "torso", Shape = ZoneShape.Rect, CentreY = 0.12f, SizeX = 0.17f, SizeY = 0.38f, Score = -1, Required = true },
                },
            });
        }

        /// <summary>A scoring-face prop: <see cref="ArcheryTarget"/>'s shape (0.3 m deep, <paramref name="propWidth"/> × <paramref name="propHeight"/>), hidden from the palette, carrying <paramref name="face"/>.</summary>
        private static void ScoringProp(ITkbDatabase tkb, string name, long id, float propWidth, float propHeight, ScoringFaceDto face)
        {
            var t = new TkbTemplate(name, id);
            Master(t, name);
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.OrientedBox, ShapeHeight = propHeight });
            t.AddDescriptor(new BodyGeometryDto { Length = 0.3f, Width = propWidth, Height = propHeight });
            t.AddDescriptor(new VehicleParametersDto { Length = 0.3f, Width = propWidth, MaxSpeedFwd = 0f, MaxAccel = 0f });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 100000f });
            t.AddDescriptor(face);
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-1, BW-2, BW-6, BW-7; §5) — a BOW as a man's mount: 60 m/s, drawn in 1.0 s and the next arrow nocked in 1.0 s (a magazine of ONE: every
        /// arrow is a draw), 20 in the quiver, a 100 m engagement limit (the brain fires inside Mount.Range; §5's 60 m is the EFFECTIVE range, its 150 m the flight's), 4 mm / 45 damage, 8 mils of spread; the LOW arc only (<see cref="IndirectArc.LowOnly"/>); fires on the move
        /// (BW-8: from a horse); no heat. Its round is the silent, sticking <see cref="TkbEntityTypes.Munition_Arrow"/>. ⚠ Starter numbers — tuning starts here.
        /// </summary>
        public static WeaponMountDto Bow() => new()
        {
            WeaponType = "Bow", Category = WeaponCategory.Bow, InitialAmmunition = 20, MagazineSize = 1, ReloadSeconds = 1.0f, AimSeconds = 1.0f, MuzzleVelocity = 60f, Range = 100f,
            Penetration = MunitionTkbCatalog.ArrowPenetrationMm, DamagePerHit = MunitionTkbCatalog.ArrowDamage, DispersionMils = 8f,
            AmmoGuid = TkbEntityTypes.Munition_Arrow, Arc = IndirectArc.LowOnly, FireOnMove = true,
        };

        /// <summary>⭐ <c>CE-4649</c> (BW-1, §5) — a CROSSBOW: the bow's kind with its own numbers — 90 m/s, drawn (aimed) in 0.5 s but SPANNED in 6 s per bolt, 15 bolts, 80 m, 6 mm /
        /// 55 damage, 4 mils; its round is <see cref="TkbEntityTypes.Munition_CrossbowBolt"/>.</summary>
        public static WeaponMountDto Crossbow() => new()
        {
            WeaponType = "Crossbow", Category = WeaponCategory.Bow, InitialAmmunition = 15, MagazineSize = 1, ReloadSeconds = 6.0f, AimSeconds = 0.5f, MuzzleVelocity = 90f, Range = 120f,
            Penetration = MunitionTkbCatalog.BoltPenetrationMm, DamagePerHit = MunitionTkbCatalog.BoltDamage, DispersionMils = 4f,
            AmmoGuid = TkbEntityTypes.Munition_CrossbowBolt, Arc = IndirectArc.LowOnly, FireOnMove = true,
        };

        /// <summary>⭐ <c>CE-4648</c> (OF-10) — a man's machine gun (the PKM class of NedTkbCatalog's infantry machine gunner, CE-3253: 7.62, ~650 rpm,
        /// 1000 m, a 100-round box, 1 in 5 traces), as a mount of his own (mount 0, where the rifleman has his rifle).</summary>
        private static WeaponMountDto MachineGun() => new()
        {
            InitialAmmunition = 500, MagazineSize = 100, ReloadSeconds = 7f, MuzzleVelocity = RifleMuzzleVelocity, Range = 1000f, RateOfFire = 650f, Penetration = 8f,
            DamagePerHit = 30f, DispersionMils = RifleDispersionMils, AmmoGuid = TkbEntityTypes.Munition_762Ball, TracerAmmoGuid = TkbEntityTypes.Munition_762Tracer,
            TracerEvery = 5, Category = WeaponCategory.MachineGun,
            WeaponType = "PKM_LMG",   // ⭐ R-1066 — the PKM class: its burst is the M240 model's (TkbEntityTypes.Sound_WeaponMgM240)
        };

        /// <summary>⭐ R-1066 (DESIGN_Procedural_Sound_Models §2a) — the insurgents' rifle: the infantry rifle's numbers, named an AK-class rifle so a shot plays the AK's sound (<c>TkbEntityTypes.Sound_WeaponAk</c>); nothing else about it differs.</summary>
        private static WeaponMountDto AkRifle() => Rifle() with { WeaponType = "AK_Rifle" };

        /// <summary>⭐ M5 — the infantry rifle (the InfantrySoldier's mount), as a second mount.</summary>
        internal static WeaponMountDto Rifle() => new()   // ⭐ CE-13391 — internal: the armed response officer carries the same rifle (one mount, not a copy)
        {
            WeaponType = "M4_Carbine",   // ⭐ CE-13463 — the IG picks the gun's model by the name
            InitialAmmunition = RifleAmmo, MagazineSize = RifleMagazine, ReloadSeconds = RifleReloadSeconds, MuzzleVelocity = RifleMuzzleVelocity,
            Range = RifleRange, Penetration = RiflePenetration, AmmoGuid = TkbEntityTypes.Munition_556Ball, TracerAmmoGuid = TkbEntityTypes.Munition_556Tracer,
            TracerEvery = 5, DamagePerHit = RifleDamage, DispersionMils = RifleDispersionMils, Category = WeaponCategory.SmallArms,
            RateOfFire = 700f,   // ⭐ CE-11033 (§5l) — the M4 class's cyclic rate (as NedTkbCatalog.M4Carbine): the gap inside an AI burst; it had none, so an asked 0 meant 'every frame'
        };

        /// <summary>⭐ <c>CE-3231</c> (civilians B-9, AW-4; docs/DESIGN_Civilians_And_Crowd_Control.md §7.12) — the soldier's PISTOL, a built-in
        /// mount AFTER his others (PI-2: every authored mount index stays): 3 magazines of 15, 50 m, a 9 mm round a vest stops. The weapon brain
        /// ranks it (PI-4): the rifle wins while it has ammo; the rifle empty, the pistol fires inside its range. Looks like a pistol (B-7).</summary>
        internal static WeaponMountDto Pistol() => new()   // ⭐ CE-13351 — internal: the patrol policeman carries the same sidearm (one mount, not a copy)
        {
            WeaponType = "9mm_pistol",
            InitialAmmunition = PistolMagazine * 3, MagazineSize = PistolMagazine, ReloadSeconds = PistolReloadSeconds,
            MuzzleVelocity = PistolMuzzleVelocity, Range = PistolRange, Penetration = MunitionTkbCatalog.Pistol9mmPenetrationMm,
            DamagePerHit = MunitionTkbCatalog.Pistol9mmDamage, DispersionMils = PistolDispersionMils, AmmoGuid = TkbEntityTypes.Munition_Pistol9mm,
            Category = WeaponCategory.SmallArms, Appearance = new ItemAppearanceDto { Look = ItemLook.Pistol },
        };

        /// <summary>⭐ M5 — an anti-tank soldier: the InfantrySoldier's body, sensors and sounds, <paramref name="launcher"/> on mount 0 (its
        /// penetration is the munition's own — <c>MunitionTkbCatalog</c> — so the mount states none) and a rifle on mount 1.</summary>
        private static void AntiTank(ITkbDatabase tkb, string name, long type, float sightRange, WeaponMountDto launcher)
        {
            var t = new TkbTemplate(name, type);
            Master(t, name);
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.Capsule, ShapeRadius = 0.3f, ShapeHeight = 1.8f });
            t.AddDescriptor(new VehicleParametersDto { VehicleClass = VehicleClass.Pedestrian, AvoidanceRadius = VehicleParametersDto.CloseOrderAvoidanceRadius, Length = 0.6f, Width = 0.4f, MaxSpeedFwd = 5.0f, MaxAccel = 2.0f });   // a loaded man runs a little slower
            t.AddDescriptor(new BehaviorProfileDto { DefaultSop = SoldierSop, SimTier = BehaviorConstants.SimTierTactical, BrainTier = BehaviorConstants.BrainTierBTree, CanMove = true, CanShoot = true, CanInteract = true });
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = SoldierMaxHealth });
            t.AddDescriptor(new InjuryDefDto());
            t.AddDescriptor(CarrierDefDto.PersonCarrier());
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { launcher, Rifle() } });
            // the launcher's sight (the Javelin's CLU) sees as far as the weapon reaches; a rifleman's eyes would cap it at 150 m
            t.AddDescriptor(new SensorCapabilitiesDto { VisionRange = MathF.Max(SoldierVisionRange, sightRange), HearingRange = SoldierHearingRange, FieldOfViewDegrees = 360f });
            t.AddDescriptor(Sounds(FootstepsRange, SoundSourceClass.Footsteps, RpgShotRange, SoundSourceClass.HeavyWeapon, RpgBurstRange, SoundFamily.Launcher));   // ⭐ CE-3283 — an RPG / an ATGM
            t.AddDescriptor(BuildMannequinAnimationDef());
            tkb.Register(t);
        }

        /// <summary>
        /// ⭐ <c>CE-1017</c> S0 — the master descriptor and the template's DIS type, set together so they never disagree. ⛔ Before,
        /// these five types carried NO DIS type: their entities were DIS 0, so the map's layer filters never matched them (they
        /// fell into the always-visible fallback) and the Add Entity picker could not group them. Country 0 = generic (the
        /// picker skips an unknown level); 81 = car, 2 = armoured fighting vehicle (SISO-REF-010 land categories).
        /// </summary>
        /// <summary>⭐ AQ93 T1 — a civilian road vehicle SUMO may drive: a car's descriptors at its own size, plus its SUMO class and weight.</summary>
        private static void TrafficCar(ITkbDatabase tkb, string name, long type, float length, float width, float height, float maxSpeed,
                                       string vClass, float weight, string bodyStyle)
        {
            var t = new TkbTemplate(name, type);
            Master(t, name);
            t.AddDescriptor(new CollisionShapeDto { ShapeKind = CollisionShapeKind.OrientedBox, ShapeHeight = height });
            t.AddDescriptor(new VehicleParametersDto { Length = length, Width = width, MaxSpeedFwd = maxSpeed, MaxAccel = 2.0f });
            t.AddDescriptor(new BehaviorProfileDto { SimTier = BehaviorConstants.SimTierCivilian, BrainTier = 0, CanMove = true });
            t.AddDescriptor(Sounds(CarEngineRange, SoundSourceClass.WheeledEngine));
            t.AddDescriptor(new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = vClass, Weight = weight });
            t.AddDescriptor(new VisualDefinitionDto { ColorHex = "", BodyStyle = bodyStyle });   // ⭐ CE-1457 — no type colour (each car is painted per car), a body style
            t.AddDescriptor(SoftSkinCar());   // ⭐ CE-4030 — it can be hit
            // ⭐ CE-13419 — a car SUMO gives up has a driver, who gets out by his door: every car its seats and doors, as the CivilianCar has (CE-13410); the bus's are its cabin's, the truck's its cab's (VehicleInteriors)
            if (vClass == "passenger") FrontCab(t, width, 0.25f, 0.42f, 0.55f, BoardingStyle.Sit, 1, backX: -0.75f);
            else if (vClass == "delivery") FrontCab(t, width, 1.15f, 0.48f, 0.95f, BoardingStyle.StepUp, 1);
            tkb.Register(t);
        }

        /// <summary>⭐ <c>CE-13419</c> — the front seats of a road vehicle (0 at the wheel, 1 beside him) and, with <paramref name="backX"/>, the back two, each with its own door on its side. ⏳ ESTIMATES
        /// from the type's drawn size: the boarding lab has not measured these models.</summary>
        private static void FrontCab(TkbTemplate t, float width, float seatX, float seatY, float seatZ, BoardingStyle style, byte firstId, float? backX = null)
        {
            var carrier = new CarrierDefDto();
            var doors = new List<OpeningDto>();
            for (int seat = 0; seat < (backX is null ? 2 : 4); seat++)
            {
                bool left = seat % 2 == 0, front = seat < 2;
                float side = left ? 1f : -1f, x = front ? seatX : backX!.Value;
                var role = seat == 0 ? Fdp.Toolkit.Behavior.Components.SeatRole.Driver : Fdp.Toolkit.Behavior.Components.SeatRole.Passenger;
                carrier.Seats.Add(new SeatDto { Role = role, X = x, Y = side * seatY, Z = seatZ, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit });
                doors.Add(new OpeningDto
                {
                    Id = (byte)(firstId + seat), Kind = OpeningKind.Door, Style = style, OpenSeconds = 1f, Seats = new() { seat }, Roles = new() { role },
                    Name = front ? left ? DoorName.FrontLeft : DoorName.FrontRight : left ? DoorName.RearLeft : DoorName.RearRight,
                    Socket = $"door_{(front ? "front" : "rear")}_{(left ? "left" : "right")}", HingeX = x + 0.70f, HingeY = side * width * 0.5f, PointX = x + 0.25f, PointY = side * (width * 0.5f + 0.7f),
                });
            }
            t.AddDescriptor(carrier);
            t.AddDescriptor(new VehicleOpeningsDto { Openings = doors });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3756</c> (docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3b, §5j) — the two traffic types with room inside carry their layout
        /// (<see cref="Fdp.Toolkit.Terrain.DeckLayoutDto"/>), and the bus its seats: the driver, then 11 passengers in two columns beside the aisle, clear of both doors.
        /// </summary>
        private static void VehicleInteriors(ITkbDatabase tkb)
        {
            if (tkb.TryGetByType(TkbEntityTypes.Urban_TrafficTruck, out var truck))
            {
                truck.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "box-truck-cargo" });
                // ⭐ CE-16006 — its two rear leaves are ONE opening: one state, which the image generator swings them by
                var rear = new OpeningDto { Id = 0, Kind = OpeningKind.Door, OpenSeconds = 2f, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger } };
                FrontCab(truck, 2.5f, 4.20f, 0.60f, 1.45f, BoardingStyle.Climb, 1);   // ⭐ CE-13419 — its cab: two seats, two doors
                truck.GetDescriptor<VehicleOpeningsDto>()!.Openings.Insert(0, rear);
            }
            if (!tkb.TryGetByType(TkbEntityTypes.Urban_TrafficBus, out var bus)) return;
            bus.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "bus-saloon" });
            var seats = new CarrierDefDto();
            seats.Seats.Add(BusSeat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, BusDriverX, BusDriverY));
            // ⭐ the passengers on the model's benches (NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models §1), front to back, then the rear bench; a seat beside a window is a
            //   FIRING seat (an arc out of its side); the left side is closed opposite the middle door (x −2.99 … −0.90), so those two seats have none
            foreach (var (x, y, window) in new[]
                     {
                         (-0.02f, BusColumnY, true), (-0.02f, -BusColumnY, true), (-0.86f, BusColumnY, true), (-0.86f, -BusColumnY, true),
                         (-1.71f, BusColumnY, false), (-2.43f, BusColumnY, false), (-3.93f, BusColumnY, true), (-3.93f, -BusColumnY, true),
                         (BusRearX, 0.6f, false), (BusRearX, 0f, false), (BusRearX, -0.6f, false),
                     })
                seats.Seats.Add(!window ? BusSeat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y)
                    : BusSeat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y) with { TraverseMinDeg = y > 0f ? 30f : 210f, TraverseMaxDeg = y > 0f ? 150f : 330f });
            bus.AddDescriptor(seats);
            // ⭐ CE-3757 — the two doors are the bus's OPENINGS (bus-saloon's doors name these ids): one state each, drawn and replicated with the vehicle
            bus.AddDescriptor(new VehicleOpeningsDto
            {
                Openings = new List<OpeningDto>
                {
                    new() { Id = 0, Kind = OpeningKind.Door, OpenSeconds = 1.5f, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Driver, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger } },   // front
                    new() { Id = 1, Kind = OpeningKind.Door, OpenSeconds = 1.5f, Roles = new() { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger } },   // middle
                },
            });
        }

        private const float BusDriverX = 4.42f, BusDriverY = 0.32f, BusColumnY = 0.78f, BusRearX = -5.14f;
        /// <summary>The bus floor over the road (the layout's <c>frameZ</c>) plus a sitting man's pelvis.</summary>
        private const float BusSeatZ = 0.37f + 0.5f;

        private static SeatDto BusSeat(Fdp.Toolkit.Behavior.Components.SeatRole role, float x, float y)
            => new() { Role = role, X = x, Y = y, Z = BusSeatZ, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };

        /// <summary>⭐ R-1067 (CE-6557) — the type's DIS is its <see cref="BuiltInDisTypes"/> row (one table for every built-in type).</summary>
        internal static void Master(TkbTemplate t, string name)
        {
            var dis = BuiltInDisTypes.Of(t.TkbType);
            t.DisType = dis;
            t.AddDescriptor(new TkbMasterDto { CustomName = name, DisType = dis.ToString() });
        }

        /// <summary>⭐ <c>CE-2106</c> — a type's sounds (movement always; shots and bursts when it has a weapon).</summary>
        /// <param name="family">⭐ CE-3283 (Q95 A) — the weapon family a trained ear tells its shots by; Unknown ⇒ SmallArms for a small-arms
        /// shooter, else none. ⭐ CE-3285 — each sound's band is its class's (Q95 B3).</param>
        internal static SignaturesDto Sounds(float moving, SoundSourceClass movingClass,
                                            float firing = 0f, SoundSourceClass firingClass = SoundSourceClass.Unknown, float detonation = 0f,
                                            SoundFamily family = SoundFamily.Untold)
        {
            var detonationClass = detonation > 0f ? SoundSourceClass.Explosion : SoundSourceClass.Unknown;
            return new SignaturesDto
            {
                Acoustic = new AcousticSignatureDto
                {
                    MovingAudibleRange     = moving,
                    MovingClass            = movingClass,
                    FiringAudibleRange     = firing,
                    FiringClass            = firingClass,
                    DetonationAudibleRange = detonation,
                    DetonationClass        = detonationClass,
                    Family         = family != SoundFamily.Untold ? family
                                   : firingClass == SoundSourceClass.SmallArms ? SoundFamily.Rifle : SoundFamily.Untold,
                    MovingBand     = SoundBands.Of(movingClass),
                    FiringBand     = SoundBands.Of(firingClass),
                    DetonationBand = SoundBands.Of(detonationClass),
                },
            };
        }

        /// <summary>
        /// Builds the mannequin character-class animation descriptor (STR-P4-T2, DD-4 §2).
        ///
        /// <para>Carries the idle/walk/run locomotion clips (driven by the
        /// <c>StrideAnimationBackend</c>'s blend tree on slot 0 = Locomotion) and the
        /// three jump traversal montages (<c>Jump_Start</c>/<c>Jump_Loop</c>/<c>Jump_End</c>
        /// on slot 100 = FullBody). All six <see cref="MontageDefDto.AssetRef"/>s point at the
        /// template-seeded Stride asset URLs (<c>Animations/*</c>, §12). Shared by the
        /// InfantrySoldier (2002) and Insurgent (2003) humanoid templates — both use the
        /// mannequin model.</para>
        /// </summary>
        public static CharacterAnimationDefDto BuildMannequinAnimationDef()
        {
            return new CharacterAnimationDefDto
            {
                Slots = new[]
                {
                    new SlotDefDto { SlotId = 0,   Name = "Locomotion", BoneMask = new[] { "root" }, Mode = SlotCompositingMode.Override, Priority = 0 },
                    new SlotDefDto { SlotId = 100, Name = "FullBody",   BoneMask = new[] { "root" }, Mode = SlotCompositingMode.Override, Priority = 100 },
                },
                Montages = new[]
                {
                    // Locomotion clips — blended (not played as one-shots) by the backend's
                    // idle/walk/run blend tree; carried here so the AssetRefs resolve and the
                    // backend can look up the Stride AnimationClip URLs.
                    new MontageDefDto { Name = "Idle", AssetRef = "Animations/Idle", Slot = 0, DefaultBlendInTime = 0.2f, DefaultBlendOutTime = 0.2f, DurationSeconds = 1.0f, Sections = Array.Empty<string>(), Notifies = Array.Empty<MontageNotifyRefDto>() },
                    new MontageDefDto { Name = "Walk", AssetRef = "Animations/Walk", Slot = 0, DefaultBlendInTime = 0.2f, DefaultBlendOutTime = 0.2f, DurationSeconds = 1.0f, Sections = Array.Empty<string>(),
                        Notifies = new[]
                        {
                            new MontageNotifyRefDto { MarkerName = "Footstep_Left",  TimeSeconds = 0.25f, PayloadByte = 0 },
                            new MontageNotifyRefDto { MarkerName = "Footstep_Right", TimeSeconds = 0.75f, PayloadByte = 1 },
                        } },
                    new MontageDefDto { Name = "Run", AssetRef = "Animations/Run", Slot = 0, DefaultBlendInTime = 0.15f, DefaultBlendOutTime = 0.15f, DurationSeconds = 0.7f, Sections = Array.Empty<string>(),
                        Notifies = new[]
                        {
                            new MontageNotifyRefDto { MarkerName = "Footstep_Left",  TimeSeconds = 0.2f, PayloadByte = 0 },
                            new MontageNotifyRefDto { MarkerName = "Footstep_Right", TimeSeconds = 0.6f, PayloadByte = 1 },
                        } },

                    // Jump traversal montages (off-mesh-link discrete playback, §6.4).
                    new MontageDefDto { Name = "Jump_Start", AssetRef = "Animations/Jump_Start", Slot = 100, DefaultBlendInTime = 0.08f, DefaultBlendOutTime = 0.1f, DurationSeconds = 0.4f, Sections = new[] { "Launch" }, Notifies = Array.Empty<MontageNotifyRefDto>() },
                    new MontageDefDto { Name = "Jump_Loop",  AssetRef = "Animations/Jump_Loop",  Slot = 100, DefaultBlendInTime = 0.1f,  DefaultBlendOutTime = 0.1f, DurationSeconds = 0.6f, Sections = new[] { "Airborne" }, Notifies = Array.Empty<MontageNotifyRefDto>() },
                    new MontageDefDto { Name = "Jump_End",   AssetRef = "Animations/Jump_End",   Slot = 100, DefaultBlendInTime = 0.1f,  DefaultBlendOutTime = 0.12f, DurationSeconds = 0.5f, Sections = new[] { "Land" },
                        Notifies = new[]
                        {
                            new MontageNotifyRefDto { MarkerName = "Footstep_Left", TimeSeconds = 0.05f, PayloadByte = 0 },
                        } },
                },
                SupportedStances = new[] { StanceId.Standing, StanceId.Crouched, StanceId.Prone },   // ⭐ CE-2121: HoldProne (CE-3090) lies down
                StanceTransitions = Array.Empty<StanceTransitionDto>(),
                AimConfig = null,
                NotifyMarkers = new[]
                {
                    new NotifyMarkerDefDto { Name = "Footstep_Left",  Hash = 0xC1D2E3F4u, Kind = AnimNotifyCategory.Footstep },
                    new NotifyMarkerDefDto { Name = "Footstep_Right", Hash = 0xD1E2F3A4u, Kind = AnimNotifyCategory.Footstep },
                },
            };
        }
    }
}
