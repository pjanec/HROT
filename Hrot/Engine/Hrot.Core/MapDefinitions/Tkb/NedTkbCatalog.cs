using Fdp.Core.CommandHierarchy;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Map.Common;

namespace Hrot.Map.Definitions.Tkb
{
    public static class NedTkbCatalog
    {
        /// <summary>⭐ AQ85 C (R-216) — the rifle's aim dispersion, mils (same as UrbanCombat's).</summary>
        public const float RifleDispersionMils = 6f;
        /// <summary>⭐ CE-1017 S0 — SISO-REF-010 country codes used by the built-in types; ⭐ CE-2138 — the codes and names live
        /// in <see cref="Hrot.Core.Tkb.CountryTable"/>.</summary>
        public const ushort UnitedStates = Hrot.Core.Tkb.CountryTable.UnitedStates;
        /// <summary>⭐ CE-1017 S0 — SISO-REF-010 Russia.</summary>
        public const ushort Russia = Hrot.Core.Tkb.CountryTable.Russia;

        /// <summary>⭐ M5 (DESIGN_Missiles_And_Ammo §2, §5) — a tank gun's loadout: its APFSDS, the HEAT-MP and the HE-FRAG.</summary>
        /// <summary>⭐ <c>CE-7025</c> (IF-5) — a mortar's loadout: its HE bombs first (the round a plain mission fires), then its smoke bombs (what a
        /// mission that asks for smoke loads).</summary>
        private static List<(long, int)> MortarLoadout(long he, int heRounds, long smoke, int smokeRounds) => new() { (he, heRounds), (smoke, smokeRounds) };

        private static List<(long, int)> TankLoadout(long apfsds, int kinetic, int heat, int he)
            => new() { (apfsds, kinetic), (TkbEntityTypes.Munition_TankHeatMp, heat), (TkbEntityTypes.Munition_TankHeFrag, he) };

        /// <summary>⭐ M5 — a tank's coaxial machine gun: on the turret beside the gun, a 200-round belt (6 s to change), 1 in 5 traces;
        /// it fires on the move (a machine gun, D-L).</summary>
        /// <summary>
        /// ⭐ <c>CE-4670</c> (vehicle appearance VA-S5, VA-9) — a tank's / an IFV's SMOKE DISCHARGERS, its LAST mount: one fire is a salvo of
        /// <paramref name="tubes"/> screening grenades (<see cref="TkbEntityTypes.Munition_VehicleSmokeGrenade"/>) laid in a 110° fan centred on
        /// the bearing it is fired towards, bursting 30 m out (each a cloud that blocks sight and the thermal sight); <paramref name="salvos"/> loads.
        /// Self-protection, never a weapon (<see cref="WeaponCategory.SmokeDischarger"/>). Starter values (a 4- or 6-tube bank, a 76 mm grenade at ~30 m/s).
        /// </summary>
        private static WeaponMount SmokeDischargers(int tubes, int salvos) => new()
        {
            WeaponType = "smoke_discharger", Category = WeaponCategory.SmokeDischarger, TurretIndex = 0,
            Ammunition = salvos, MagazineSize = salvos, Range = 30f, MuzzleVelocity = 30f, RateOfFire = 6f,
            Pellets = tubes, PelletSpreadMils = 1920f,   // 110° in mils (÷1000 = the fan in radians, the pellet rule)
            MuzzleOffset = new System.Numerics.Vector3(0f, 0f, 2.2f),
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_VehicleSmokeGrenade),
        };

        private static WeaponMount Coax(System.Numerics.Vector3 muzzle) => new()
        {
            WeaponType = "7.62mm_coax", Ammunition = 2000, Range = 900, RateOfFire = 600, Penetration = 8, DamagePerHit = 30, DispersionMils = 3f,
            Category = WeaponCategory.MachineGun, TurretIndex = 0, MuzzleOffset = muzzle, MagazineSize = 200, ReloadSeconds = 6f,
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Tracer), TracerEvery = 5,
        };

        /// <summary>⭐ <c>CE-3253</c> (BR-8, DA-19) — an INFANTRY light machine gun: a man's own mount (mount 0, where the rifleman has his M4),
        /// <see cref="WeaponCategory.MachineGun"/> (so the gunfire streams and the possessed HUD read it as automatic), belt-fed, 1 in 5 traces.
        /// The man's aim error is the rifleman's (<see cref="RifleDispersionMils"/>) — a bipod or a better shooter is BR-6's factor, not data.</summary>
        private static WeaponMount InfantryLmg(string weaponType, int ammunition, int belt, float range, float rateOfFire, float penetration,
                                               float damage, long ammo, long tracer) => new()
        {
            WeaponType = weaponType, Ammunition = ammunition, Range = range, RateOfFire = rateOfFire, Penetration = penetration, DamagePerHit = damage,
            DispersionMils = RifleDispersionMils, MagazineSize = belt, ReloadSeconds = 7f,
            AmmoTkb = (Fdp.Core.TkbTypeId)(ammo), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(tracer), TracerEvery = 5, Category = WeaponCategory.MachineGun,
        };

        /// <summary>The rifleman's M4-class carbine (mount 0): 5.56, 300 m, 1 in 5 traces, the rifle's spread.</summary>
        private static WeaponMount M4Carbine() => new()
        {
            WeaponType = "M4_Carbine", Ammunition = 210, Range = 300, RateOfFire = 700, Penetration = 5, DamagePerHit = 25,
            DispersionMils = RifleDispersionMils,   // ⭐ AQ85 C — the first opt-in (~50 % at 100 m standing still)
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Tracer), TracerEvery = 5,   // ⭐ LR-1 — 1 in 5 traces
            Category = WeaponCategory.SmallArms,
        };

        /// <summary>
        /// ⭐⭐ <c>CE-2436</c> AU-7 (A-10a, R-2110; docs/designs/group-maneuvers/DESIGN_Assault_Under_Fire.md §9.5) — the anti-drone SHOTGUN, a
        /// semi-automatic 12-gauge carried as the anti-drone man's second weapon (mount 1): 12 pellets a shot over a 15-mil pattern (≈ 0.9 m wide
        /// at 30 m), spent past 60 m; one pellet downs a drone (12 against its 10 hp), a man's body armour stops it. Ammunition: the 5.56 ball's
        /// munition stands in for the shell (its look and its report are a rifle's — lane default).
        /// </summary>
        private static WeaponMount AntiDroneShotgun() => new()
        {
            WeaponType = "M1014_Shotgun", Ammunition = 40, Range = 60, MuzzleVelocity = 400f, RateOfFire = 120, Penetration = 1, DamagePerHit = 12,
            DispersionMils = RifleDispersionMils, Pellets = 12, PelletSpreadMils = 15f, MagazineSize = 7, ReloadSeconds = 6f,
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball), Category = WeaponCategory.SmallArms,
        };

        /// <summary>⭐ <c>CE-3254</c> (BR-9, DA-13) — a SCOPED rifle (mount 0): small arms, a slow precise shot, ×4 through a narrow scope while
        /// aimed (<c>HeldItems.ScopeUp</c>). <paramref name="dispersionMils"/> is the rifle's spread — the design's ≈ 0.3 mil sniper / ≈ 1 mil DMR.</summary>
        private static WeaponMount ScopedRifle(string weaponType, int ammunition, int magazine, float range, float rateOfFire, float dispersionMils,
                                               float scopeFovDegrees) => new()
        {
            WeaponType = weaponType, Ammunition = ammunition, Range = range, RateOfFire = rateOfFire, Penetration = 8, DamagePerHit = 35,
            DispersionMils = dispersionMils, MagazineSize = magazine, ReloadSeconds = 4f, AimSeconds = 1.5f,
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), Category = WeaponCategory.SmallArms,
            ScopeMagnification = 4f, ScopeFovDegrees = scopeFovDegrees,
        };

        /// <summary>⭐ The US rifleman's body, carbine, sensor, injury, carrier and brain (DIS 3.1.US.1) — the rifleman (200) and, ⭐ CE-3277,
        /// the officer (201), who also carries binoculars (a leader by ROLE holds them anyway, CE-1224; a seated commander has no role).</summary>
        private static void Soldier(NedTkbBuilder builder, long type, string name, bool binoculars)
        {
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v =>
                {
                    v.IconName = "rifleman";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCI--------";
                    v.ModelPath = "models/soldier.obj";
                    v.ColorHex = "#556B2F";
                    v.Scale = 0.6f;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 100;
                    p.Length = 0.6f;
                    p.Width = 0.4f;
                    p.Height = 1.75f;
                    p.MaxSpeed = PersonRunSpeed;   // ⭐ CE-1208 (R-265 A) — his RUN; was 2.5 "walking", so Shift ran at a walk
                    p.Acceleration = PersonAcceleration;
                    p.TurnRate = 90.0f;
                    p.Mobility = TerrainMobility.Infantry; p.AvoidanceRadius = Fdp.Toolkit.Tkb.Domain.VehicleParametersDto.CloseOrderAvoidanceRadius;   // ⭐ R-2065
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 5; // Body armor
                    c.Weapons.Add(M4Carbine());
                    c.SensorRange = 500;
                })
                .WithFaction(type, 1)
                .WithInjury(type, new Fdp.Toolkit.Tkb.Domain.InjuryDefDto())   // ⭐ CE-2155 — wounded, incapacitated, bleeds out (R-2011)
                .WithSoldierBody(type)   // ⭐ CE-2595 — the regular soldier's body: stances (crouch, prone) and their clips; was none, so every drop and crouch was inert
                .WithCarrier(type, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier())   // ⭐ CE-2152 — carries or drags one casualty (R-2011 C1)
                .WithBehavior(type, Hrot.Core.Tkb.UrbanCombatTkbCatalog.SoldierSop)   // ⭐ CE-2322 (AQ97 A)
                .WithPocketItems(type, new Fdp.Toolkit.Tkb.Domain.PocketItemsDto { Binoculars = binoculars })
                .WithSignatures(type, Heard(Hrot.Core.Tkb.UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps, RifleReport))   // ⭐ CE-3281
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>⭐ <c>CE-4987</c> — the soldier's hand grenades: M67s and smoke on ONE mount (CE-2278's loadout: the M67 entry 0, smoke entry 1), the urban
        /// Grenadier's count, throw speed and range (<see cref="Hrot.Core.Tkb.UrbanCombatTkbCatalog"/> — one figure, not a copy).</summary>
        private static WeaponMount HandGrenades() => new()
        {
            WeaponType = "M67_HandGrenade", Ammunition = Hrot.Core.Tkb.UrbanCombatTkbCatalog.GrenadeCount, Range = Hrot.Core.Tkb.UrbanCombatTkbCatalog.GrenadeRange,
            MuzzleVelocity = Hrot.Core.Tkb.UrbanCombatTkbCatalog.GrenadeThrowSpeed, Category = WeaponCategory.Grenade,
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_M67Grenade),
            Loadout = new List<(long AmmoTkb, int Rounds)>
            {
                (TkbEntityTypes.Munition_M67Grenade, Hrot.Core.Tkb.UrbanCombatTkbCatalog.GrenadeCount),
                (TkbEntityTypes.Munition_SmokeGrenade, Hrot.Core.Tkb.UrbanCombatTkbCatalog.SmokeGrenades),
            },
        };

        /// <summary>⭐ <c>CE-3253</c> (BR-8) — an infantry MACHINE GUNNER: the rifleman's body, sensor, injury, carrier and brain with an LMG
        /// as mount 0. DIS type the rifleman's (3.1.country.1) — the role rides <c>TacticalDesignation</c>, never the type. ⭐ <c>CE-3254</c>:
        /// the sniper and the marksmen are the same man with a scoped rifle.</summary>
        private static void MachineGunner(NedTkbBuilder builder, long type, string name, WeaponMount lmg, ushort country, byte faction,
                                          WeaponMount? second = null, float thermalRange = 0f, float thermalMin = 0f, float sensorRange = 500f)
        {
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.IconName = "rifleman"; v.SymbolCode = "SFGPUCI--------"; v.ModelPath = "models/soldier.obj"; v.ColorHex = "#556B2F"; v.Scale = 0.6f; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 100; p.Length = 0.6f; p.Width = 0.4f; p.Height = 1.75f;
                    p.MaxSpeed = PersonRunSpeed; p.Acceleration = PersonAcceleration; p.TurnRate = 90.0f; p.Mobility = TerrainMobility.Infantry; p.AvoidanceRadius = Fdp.Toolkit.Tkb.Domain.VehicleParametersDto.CloseOrderAvoidanceRadius;   // ⭐ R-2065
                })
                .WithCombat(type, c => { c.ArmorFront = 5; c.Weapons.Add(lmg); if (second is { } w2) c.Weapons.Add(w2); c.SensorRange = sensorRange;   // ⭐ CE-3884 — 500 m unless the type says (an observer's binoculars)
                                         c.ThermalRange = thermalRange; c.ThermalMinContrastK = thermalMin; })   // ⭐ CE-4658 — a hand-held thermal sight (0 = none)
                .WithFaction(type, faction)
                .WithInjury(type, new Fdp.Toolkit.Tkb.Domain.InjuryDefDto())
                .WithSoldierBody(type)   // ⭐ CE-2595 — the regular soldier's body: stances (crouch, prone) and their clips; was none, so every drop and crouch was inert
                .WithCarrier(type, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier())
                .WithBehavior(type, Hrot.Core.Tkb.UrbanCombatTkbCatalog.SoldierSop)   // ⭐ CE-2322 (AQ97 A)
                // ⭐ CE-3281 — an LMG's report is the 7.62 mm RWS figure; a scoped rifle's the rifle's
                .WithSignatures(type, Heard(Hrot.Core.Tkb.UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps,
                                            lmg.Category == WeaponCategory.MachineGun ? MgReport : RifleReport))
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>⭐ M9 (Exposure Cycle §6) — a pickup: drives like a car, no armour, a 2.2 m eye in the bed, hostile. ⭐⭐ WS-4 (W-F, W-I;
        /// DESIGN_Weapon_Systems §5) — its weapon is no longer TYPE data: the bed is a STATION (a pintle, operated by the gunner seat,
        /// NeedsGunner) and a technical is this pickup with a weapon system and a gunner in its seats (<paramref name="weapon"/>,
        /// <paramref name="gunner"/> — <c>SeatDto.StartWith</c>, filled once on the creating node by <c>SeatPresets</c>).</summary>
        /// <param name="icon">an icon with embedded art (the HMMWV's until a pickup icon is drawn — CE1017's icon rail).</param>
        private static void Pickup(NedTkbBuilder builder, long type, string name, string icon, long weapon = 0, long gunner = 0,
                                   float traverseDeg = 0f, float elevationMinDeg = 0f, float elevationMaxDeg = 0f,
                                   float stationZ = PintleZ, SeatDto? gunnerSeat = null, float stationX = PintleX)
        {
            bool arc = traverseDeg > 0f;
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.IconName = icon; v.SymbolCode = "SHGPUCV--------"; v.ModelPath = "models/technical.obj"; v.ColorHex = "#C8C2B0"; v.Scale = 0.9f; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 2_100; p.Length = 5.3f; p.Width = 1.9f; p.Height = 1.9f;
                    p.MaxSpeed = 25f; p.MaxSpeedRev = 6f; p.Acceleration = 3.5f; p.TurnRate = 35f;
                    p.Mobility = TerrainMobility.Wheeled;
                    p.Preset = CarKinem.Core.VehicleClass.PersonalCar;   // drives like a car, not the Wheeled ⇒ Truck preset
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 5; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                    c.MaxHealth = 300;
                    c.BlastSusceptibility = 1f;   // ⭐ R-2019 D-M2 (AE3) — a soft skin (5 mm sheet): a near burst wrecks it
                    c.MobilityKillBelowFraction = 0.6f;
                    c.EyeHeight = 2.2f;   // standing in the bed
                    c.SensorRange = 2000;
                })
                .WithCarrier(type, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,   // a bed and a cab window: the crew is seen and hit
                    Seats =
                    {
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 0.25f, Y = 0.42f, Z = 0.73f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit },   // ⭐ CE-19040 — behind the wheel
                        // ⭐ CE-1108 — kneeling in the bed behind his pintle (the place is his feet; read only by the 3-D drawing): without
                        //   a place he was drawn at the pickup's reference point, inside the body
                        gunnerSeat ?? new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = gunner,
                                                    X = -1.75f, Z = 0.87f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand },   // ⭐ CE-19040 — STANDING behind the grips: they are 1.9 m up, a metre over a kneeling man's hands
                        // the bed pintle: the weapon's own pivot ends on the drawn post's top, 1.88 m up and 1.03 m behind the reference point (CE-19040)
                        new SeatDto
                        {
                            Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true,
                            X = stationX, Z = stationZ, StartWith = weapon,
                            TraverseMinDeg = arc ? -traverseDeg : null, TraverseMaxDeg = arc ? traverseDeg : null,
                            ElevationMinDeg = arc ? elevationMinDeg : null, ElevationMaxDeg = arc ? elevationMaxDeg : null,
                        },
                    },
                })
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto
                {
                    MovingAudibleRange = 100f, MovingClass = SoundSourceClass.WheeledEngine,
                    FiringAudibleRange = 1000f, FiringClass = SoundSourceClass.HeavyWeapon,
                } })
                .WithFaction(type, 2)
                .WithBehavior(type, weapon != 0 ? Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop : null)   // ⭐ CE-8318 — an armed vehicle with no SOP authored fights by default (village-street-fight: the M1 and the T-72 never fired) — a bare pickup stays inert
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // 1.1.*.6 small wheeled utility vehicle
        }

        /// <summary>
        /// ⭐⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a; W-I) — the patrol HMMWV's seats: the three passenger seats it always had (0–2, the
        /// indices saved scenarios name), then a Gunner seat (3) that starts with a rifleman, EXPOSED in the roof ring while the passengers
        /// stay enclosed, and the roof-ring STATION (4) it operates — a pintle, all round (the weapon's own limits), NeedsGunner — that
        /// starts with an M2. The ring's pivot is 2.3 m up (the station 2.0 m + the weapon's 0.3 m pivot), over the rear seats.
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto HmmwvSeats(bool crewed, long ringWeapon = TkbEntityTypes.WeaponSystem_M2Hmg)
        {
            var dto = Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(3);
            // ⭐ CE-13418 — where they sit, as the IG measured it on its M1151: 0 back left · 1 back right · 2 beside the driver
            foreach (var (seat, x, y, z) in new[] { (0, -0.63f, 0.55f, 0.93f), (1, -0.63f, -0.55f, 0.93f), (2, 0.30f, -0.55f, 0.91f) })
                dto.Seats[seat] = dto.Seats[seat] with { X = x, Y = y, Z = z, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = crewed ? TkbEntityTypes.Infantry_Rifleman : 0L, Exposed = true,
                // ⭐ CE-1108 — STANDING in the hatch on the rear floor (the place is his feet): seated at 1.2 m only his head cleared the roof
                X = -0.4f, Z = 0.7f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand,
            });
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Pintle, OperatedBy = 3, NeedsGunner = true,
                // ⭐ 2026-10-31 — 0.45 m FORWARD of the gunner (he stands behind his gun at the ring's front edge): at the same X as him the M2's
                //   receiver sat on his head (seen on the CE-1459 render)
                X = 0.05f, Z = HmmwvRingPivotZ - WeaponPivotZ, StartWith = ringWeapon,
                // ⭐ 2026-10-31 — EXPOSED: the ring is on the roof. Without it the station inherited the ENCLOSED carrier, the M2 counted as a hidden
                //   passenger (PhysicalPresence.IsEnclosedPassenger) and the 3-D map never drew it — the user saw only the gunner standing there
                Exposed = true,
            });
            // ⭐ 2026-10-31 (user: "a gunner seat and driver seat and a few passenger seats so that players can either drive or shoot or be
            //   transported") — the DRIVER seat (5), appended so the indices saved scenarios name (0–4) stay; front left, seated. It starts
            //   EMPTY: a player walks up and drives (OperatorUse offers Drive only on a free Driver seat); the AI drives as before without one
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver,
                X = 0.30f, Y = 0.55f, Z = 0.91f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit,
            });
            return dto;
        }

        /// <summary>
        /// ⭐⭐ Simulated devices S1e-1 (DESIGN_Simulated_Devices §3.2 D-1″, §3.3 R4-2) — the observer variant's seats: the HMMWV's (0–5, their indices
        /// kept), then a COMMANDER seat (6, front right, seated) and the DEVICE STATION (7) he operates (<c>OperatedBy = 6</c>, accepts only a device), at
        /// his eye through the windscreen, starting with a laser rangefinder. ⭐ A station, not a crew seat: the device is a full entity mounted there
        /// (the HMMWV roof-M2 shape), its operator is whoever sits in seat 6 (<c>DeviceOperators</c> ③).
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto ObserverSeats(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Commander,
                X = 0.30f, Y = -0.55f, Z = 0.91f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit,
            });
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 6,
                X = 0.6f, Y = -0.45f, Z = 1.45f, StartWith = TkbEntityTypes.Device_LaserRangefinder,
            });
            return dto;
        }

        /// <summary>
        /// ⭐⭐ CE-4748 / CE-4749 (training stations §21 E-65, §20 E-59) — the CABIN variant's seats: the HMMWV's (0–5, indices kept; the roof ring (4) left empty), then the
        /// DRIVER DEVICE station (6) the Driver seat (5) operates, starting with the driver controls, and the LASER DESIGNATOR's station (7) the Gunner seat (3) operates —
        /// the observer HMMWV's station shape (<see cref="ObserverSeats"/>), one per crew position, both created with the vehicle (E-49).
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto CabinSeats(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            CabinDriverStation(dto);
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 3,
                X = -0.3f, Z = 2.0f, StartWith = TkbEntityTypes.Device_LaserDesignator,              // in the roof ring, at the gunner's eye
                Exposed = true,
            });
            CabinCommanderSeat(dto);
            return dto;
        }

        /// <summary>
        /// ⭐ CE-4827 (training stations §20a E-4798, R-4313) — the FIRE-CONTROL cabin's seats: the same indices as <see cref="CabinSeats"/> (stations.json positions and the shared view work unchanged) — the HMMWV's (0–5, the roof ring
        /// (4) holding the uncrewed RWS MG), the DRIVER DEVICE station (6), the RWS CONSOLE's station (7, the Gunner seat (3) operates it, <c>ControlsSeat = 4</c> — as in <see cref="RwsSeats"/>), the Commander seat (8). No laser designator.
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto CabinRwsSeats(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            // ⭐⭐ CE-8333 (devices D-149) — the roof ring's RWS gun (seat 4) is worked by its OWN brain, RemoteOperated, from the console that names it: in the cabin no
            //   gunner is possessed, so the ring's controller is the host, and the host's brain (CabinVehicle) is an SOP, which must never fire (CE-2084). ⛔ Type 121 keeps
            //   its possessed gunner's path (no task on its ring).
            dto.Seats[4] = dto.Seats[4] with { StartTask = Hrot.Map.Definitions.Behavior.BehaviorNames.RemoteOperated, OperatesItself = true };
            CabinDriverStation(dto);
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 3, ControlsSeat = 4,
                X = -0.2f, Z = 1.1f, StartWith = TkbEntityTypes.Device_RwsConsole,                   // low in the gunner's well, as RwsSeats
            });
            CabinCommanderSeat(dto);
            return dto;
        }

        /// <summary>The cabins' DRIVER DEVICE station (6) the Driver seat (5) operates — ONE definition for both cabin types.</summary>
        private static void CabinDriverStation(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 5,
                X = 0.75f, Y = 0.45f, Z = 0.9f, StartWith = TkbEntityTypes.Device_DriverControls,   // at the driver's wheel
            });
        }

        /// <summary>
        /// ⭐ CE-4751 (devices §3v-C SV-2) — the COMMANDER seat (8; the saved indices stay), front right, seated, EMPTY: the eyepoint of the cabin's SHARED view
        /// (stations.json `display.source` = vehicleSeat Commander, eye hatch). No man is made for it; it only has a PLACE the view is taken from. ONE definition for both cabin types.
        /// </summary>
        private static void CabinCommanderSeat(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Commander,
                X = 0.35f, Y = -0.45f, Z = 0.55f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit,
            });
        }

        /// <summary>
        /// SD-S4c (DESIGN_Simulated_Devices sec 3.13f D-155) - the REMOTE WEAPON STATION variant's seats: the HMMWV's (0-5, their indices kept; the roof ring (4) holds the uncrewed RWS MG), then the
        /// console's device STATION (6) the Gunner seat (3) operates, starting with the RWS console that COMMANDS the weapon in seat 4 (<c>ControlsSeat</c>; the preset fills both, the console is
        /// created with <c>ControlledEntities</c> naming the weapon). The console sits low in the gunner's well, where he stands.
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto RwsSeats(Fdp.Toolkit.Tkb.Domain.CarrierDefDto dto)
        {
            // ⭐ CE-11107 — a REMOTE weapon station's operator sits INSIDE (that is what remote means): the gunner seat is NOT exposed (HmmwvSeats' is the M2's, standing in the hatch). Effects of Exposed = false:
            //   he is an enclosed passenger (PhysicalPresence.IsEnclosedPassenger: not seen or hit from outside, not drawn by Carriage) and the shared slot rule (OperatorSlots) gives him the station weapon only — no rifle
            dto.Seats[3] = dto.Seats[3] with { Exposed = false };
            dto.Seats.Add(new SeatDto
            {
                Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 3, ControlsSeat = 4,
                X = -0.2f, Z = 1.1f, StartWith = TkbEntityTypes.Device_RwsConsole,
            });
            return dto;
        }

        /// <summary>
        /// ⭐⭐ Simulated devices S1e-1 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.1 R7-4 / D-26) — the DEVICE types: a hand-held laser
        /// rangefinder and binoculars (<c>Gen.Device</c>). Each names the behaviour the device tick runs and its input ELEMENTS by NAME (D-142 — the wire is the
        /// index — <c>RangefinderChannels</c> / <c>BinocularsChannels</c>, pinned to these names by <c>DeviceTkbTypesTests</c>) and its optic.
        /// ⭐ SD-S5e (D-179) — each in the <see cref="DevicesFolder"/> folder (its <c>CategoryPath</c>: the picker's folder for a type with no DIS). ⚠ Still
        /// <c>HiddenFromPalette</c> — measured: listing them reds three ui-lane rails that ARE the missing ui pieces — the gallery groups a type ONLY by its DIS
        /// mask, so a device lands in Other (<c>EntityTypeCatalogTests.CE4142_GL1_…</c>), it has no 3-D family until D-181's lying form
        /// (<c>Map3DTests.S1_EveryPlaceableBuiltInType_HasAFamily_…</c>), and the picker snapshot (<c>CE2138_…</c>). ⇒ the ui slice drops the four
        /// <c>HiddenFromPalette</c> calls with those (design §3.10b S5e backend AS BUILT). Given to a unit meanwhile with <c>DeviceEquip.Equip</c>; taken from
        /// the ground (D-180) wherever a scenario lays one.
        /// </summary>
        private static void RegisterDevices(NedTkbBuilder builder)
        {
            builder.DefineVehicle(TkbEntityTypes.Device_LaserRangefinder, "Laser rangefinder", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_LaserRangefinder, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRangefinder,
                    Look = "Rangefinder",   // ⭐ SD-S5d (D-163) — drawn as a rangefinder (ui, the one field the handoff lets ui add)
                    // ⭐ SD-S5v (D-142 / D-124) — the descriptor: four buttons, each with its virtual-panel hotkey (keys the operator does not need
                    //   while he looks through a device: R next round, O the shoulder view; P and Enter are free)
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("RANGE", "R"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("MODE", "O"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("MENU", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SELECT", "Enter"),
                        // ⭐ SD-S5b (D-119) — SEND the last range to the link; Y: no body key (the embodied keymap leaves Y and P unbound), so it shadows nothing
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SEND", "Y"),
                    },
                    Magnifications = { 7f },
                    Messages = { "TargetLocation" },
                })
                // ⭐⭐ SD-S5b (D-120 / D-61) — the STACKING STATION: one Gen.Carrier seat accepting only a DEVICE, on top of the rangefinder (x forward, z up — a
                //   device stacked here sits 8 cm above it and points as the rangefinder does, DevicePoses). The kit stations' one mechanism: boarding, the carry,
                //   the operator walk (a stacked device is operated by the rangefinder's operator). Open (it is seen), and it never dies with its host.
                .WithCarrier(TkbEntityTypes.Device_LaserRangefinder, new Fdp.Toolkit.Tkb.Domain.CarrierDefDto
                {
                    Seats = { new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, Z = StackStationZ } },
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,
                    DiesWithCarrier = false,
                })
                // ⭐ CE-2504 (DESIGN_Malfunctions.md §5) — the generic device malfunctions the rangefinder HAS: power loss lasts until something ends it (the trainee's
                //   power cycle CLEARS it — MF-2, within 30 s — or the instructor repairs it); the faults last what the scenario asks, 1 s … 10 min.
                .WithMalfunctions(TkbEntityTypes.Device_LaserRangefinder, new Fdp.Toolkit.Tkb.Domain.MalfunctionsDto
                {
                    Kinds =
                    {
                        new() { Kind = "device.power-loss", Expected = "Cleared", WithinSeconds = 30f, Label = "Power loss" },
                        new() { Kind = "device.video-loss", DurationMin = 1f, DurationMax = 600f, Label = "Video loss" },
                        new() { Kind = "device.display-fault", DurationMin = 1f, DurationMax = 600f, Label = "Display fault" },
                        new() { Kind = "device.input-fault", DurationMin = 1f, DurationMax = 600f, Label = "Input fault" },
                    },
                });   // ⭐ SD-S5e (D-179) — listed: the gallery's Devices group, drawn lying when loose (ui)
            builder.DefineVehicle(TkbEntityTypes.Device_Binoculars, "Binoculars", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_Binoculars, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars,
                    Look = "Binoculars",    // ⭐ SD-S5d (D-163)
                    // ⭐ SD-S5v (D-124 / D-125) — the WHEEL zooms (a notch up = ZOOM IN, down = ZOOM OUT; ⛔ S1d-3's wheel-by-index retired); + / − too
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ZOOM IN", "Equals", Fdp.Toolkit.Tkb.Domain.DeviceWheelRole.Up),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ZOOM OUT", "Minus", Fdp.Toolkit.Tkb.Domain.DeviceWheelRole.Down),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SENSOR", "O"),   // ⭐ user 2026-11-30: one binoculars, with a thermal channel (the thermal binoculars merged in) — SENSOR steps DAY ⇄ THERMAL
                    },
                    Sensors = { "Day", "Thermal" },
                    Magnifications = { 5f, 7f, 10f },
                    DefaultStep = 1,
                    Messages = { "TargetLocation" },
                });   // ⭐ SD-S5e (D-179) — listed: the gallery's Devices group, drawn lying when loose (ui)
            // ⭐⭐ SD-S2c (§3.13c D-110) — the drone GROUND STATION: seven buttons (the pad's A … RB are buttons 0–5) and the four stick axes in Mode 2 —
            //   axis 0 / 1 the left stick X / up (YAW / THROTTLE), 2 / 3 the right stick X / up (ROLL / PITCH), the pad's own order (EmbodiedKeys.DeviceAxis).
            //   ⛔ M / B / J / Esc are never shadowed; the wheel tilts the gimbal. It flies the drone its ControlledEntities slot 0 names (DroneStationChannels)
            builder.DefineVehicle(TkbEntityTypes.Device_DroneStation, "Drone station", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_DroneStation, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation,
                    Look = "DroneController",   // ⭐ SD-S5d (D-163) — drawn as a ground-station tablet
                    RemoteStation = true,   // its RemoteControl from creation (the drone's brain reads it)
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ARM", "Enter"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("TAKEOFF", "T"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("LAND", "L"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("RTH", "H"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("CAM UP", "Equals", Fdp.Toolkit.Tkb.Domain.DeviceWheelRole.Up),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("CAM DOWN", "Minus", Fdp.Toolkit.Tkb.Domain.DeviceWheelRole.Down),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ATTI", "G"),   // ⭐ CE-2508 (drone §9.2 DR-0) — the flight mode switch: POS ⇄ ATTI (button 7, appended)
                        // ⭐ CE-2514 (drone §9.8 DT4-1 / DT4-2) — the sticks' KEYS: the SIGNS are the station's (DroneStationBehavior: Forward = pitch, Lateral = −roll ⇒ roll + is RIGHT, Yaw = −yaw ⇒ yaw + is clockwise,
                        //   Vertical = throttle ⇒ + climbs): W / S pitch, A / D roll, Q / E yaw (Q turns left), R / F climb
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("YAW", "E", "Q"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("THROTTLE", "R", "F"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("ROLL", "D", "A"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("PITCH", "W", "S"),
                    },
                    RcSticks = true,   // ⭐ CE-2514 (DT4-3) — an RC transmitter's sticks: the operator's Mode 1 / 2 applies at the pad
                });   // ⭐ SD-S5e (D-179) — listed: the gallery's Devices group, drawn lying when loose (ui)
            // ⭐⭐ SD-S5c (§3.13d D-113 / D-114) — the LASER TARGET DESIGNATOR: POWER · LASE · CODE · RANGE (the mockup's chips P · L · C · R — keys the operator does
            //   not need while he looks through a device; the type's own keymap place shadows them only then), 10× (a SOFLAM-class optic), a 60 s lase / 30 s cool
            //   duty cycle and the default PRF code 1688. It receives a TargetLocation (the rangefinder's SEND, D-119) — the received-target cue.
            builder.DefineVehicle(TkbEntityTypes.Device_LaserDesignator, "Laser designator", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_LaserDesignator, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDesignator,
                    Look = "Designator",        // ⭐ SD-S5d (D-163)
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("LASE", "L"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("CODE", "C"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("RANGE", "R"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SENSOR", "O"),   // ⭐ user 2026-11-30: a night-vision channel — SENSOR steps DAY ⇄ NV
                    },
                    Sensors = { "Day", "NightVision" },
                    Magnifications = { 10f },
                    Messages = { "TargetLocation" },
                })
                .WithLaserDesignator(TkbEntityTypes.Device_LaserDesignator, new Fdp.Toolkit.Tkb.Domain.LaserDesignatorDto { LaseSeconds = 60f, CoolSeconds = 30f, DefaultCode = 1688 })
                // ⭐ CE-2506 (DESIGN_Malfunctions.md §5a, MF-2 ①) — the four generic device malfunctions (the second type beside the rangefinder): it HAS a POWER button, so its
                //   power cycle (POWER off, on) clears a power loss.
                .WithMalfunctions(TkbEntityTypes.Device_LaserDesignator, new Fdp.Toolkit.Tkb.Domain.MalfunctionsDto
                {
                    Kinds =
                    {
                        new() { Kind = "device.power-loss", Expected = "Cleared", WithinSeconds = 30f, Label = "Power loss" },
                        new() { Kind = "device.video-loss", DurationMin = 1f, DurationMax = 600f, Label = "Video loss" },
                        new() { Kind = "device.display-fault", DurationMin = 1f, DurationMax = 600f, Label = "Display fault" },
                        new() { Kind = "device.input-fault", DurationMin = 1f, DurationMax = 600f, Label = "Input fault" },
                    },
                });   // ⭐ SD-S5e (D-179) — listed: the gallery's Devices group, drawn lying when loose (ui)
            // ⭐⭐ CE-4748 (training stations §21 E-63 / E-64) — the DRIVER DEVICE: four axes (STEER · THROTTLE · BRAKE · CLUTCH — a wheel and pedals, the pad order), the GEAR
            //   switch (D · R · N · 1 · 2 · 3; position 0 = D so a fresh device drives forward) and the dashboard (ENGINE · LIGHTS toggle, HORN held). Its logic writes DriveControl
            //   on itself; the cabin vehicle's own brain drives from it (CabinVehicle). Hotkeys are proposals for the virtual panel (a cabin has no body keys to shadow)
            builder.DefineVehicle(TkbEntityTypes.Device_DriverControls, "Driver controls", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_DriverControls, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDriverControls,
                    Look = "Console",        // ⭐ SD-S5d (D-163; ui, 2026-11-30) — a control set mounted at its station, as the fire-control units: never the generic box
                    DriverControls = true,   // its DriveControl exists from creation (the vehicle reads it across entities)
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ENGINE", "I"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("LIGHTS", "L"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("HORN", "H"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("GEAR", Fdp.Toolkit.Behavior.Devices.DriveGears.Positions, "G"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("STEER"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("THROTTLE"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("BRAKE"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("CLUTCH"),
                    },
                })
                .HiddenFromPalette(TkbEntityTypes.Device_DriverControls);   // a vehicle's part (the cabin HMMWV's driver station), never placed alone
            // ⭐⭐ SD-S7 R-1 (CE-4783; devices §3.13g D-185 / D-196) — the RIFLE DEVICE: a trainee's personal weapon fired by his own hands. TRIGGER (a button: LMB in the station's WEAPON
            //   mode — no hotkey) and the MODE lever (a switch: SAFE · SINGLE · AUTO, position 0 = SAFE so a fresh device fires nothing; hotkey Y — a proposal, free in the Embodied keymap,
            //   mockup panels 33–36). No optic of its own (the eye's view along the bore). Its WeaponDeviceAim exists from creation (the man's brain reads it). ⚠ Look Box until a rifle
            //   look kind exists (the man's own weapon is what is drawn — a ui follow-up)
            builder.DefineVehicle(TkbEntityTypes.Device_Rifle, "Rifle device", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_Rifle, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRifle,
                    Look = "Box",
                    WeaponDevice = true,
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("TRIGGER"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("MODE", Fdp.Toolkit.Behavior.Devices.RifleModes.Positions, "Y"),
                        // ⭐ SD-S7 R-3 (CE-4785; D-200) — the MAGAZINE: 0 = in, 1 = out (a replica senses it; R steps it from the crosshair, as the designator's R is its RANGE)
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("MAG", 2, "R"),
                        // ⭐ CE-4644 (weapons malfunctions WS-4) — the CHARGING HANDLE: a press clears a weapon.stoppage (the immediate-action drill). Hotkey X — a proposal: every other letter is a body
                        //   key or this type's own (Y MODE, R MAG); X is "drop the locked shot", a fire-control act no rifle in WEAPON mode uses, and the type's key shadows it only while the rifle is in view
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("CHARGE", "X"),
                    },
                })
                // ⭐ CE-4644 (docs/designs/weapons/DESIGN_Weapon_Malfunctions.md WS-1) — the weapon device's malfunction kind: a STOPPAGE (the rifle's own logic refuses the trigger while it stands; the
                //   CHARGE press ends it Cleared — within 5 s is the standard). It lasts until cleared (no duration): the trainee's drill ends it, or the instructor repairs it.
                .WithMalfunctions(TkbEntityTypes.Device_Rifle, new Fdp.Toolkit.Tkb.Domain.MalfunctionsDto
                {
                    Kinds = { new() { Kind = "weapon.stoppage", Expected = "Cleared", WithinSeconds = 5f, Label = "Stoppage" } },
                })
                .HiddenFromPalette(TkbEntityTypes.Device_Rifle);   // issued at a check-in (a replica) or by DeviceEquip, never placed alone
            // ⭐⭐ CE-4810 G-4b (marksmanship §28 G4b-2) — the HEART-RATE BELT: a wearable SENSOR device, the first with a NAMED output (training design T-10 / T-17). One Axis BPM (a replica's belt sends it, 40…220 bpm mapped from -1…1) and the output
            //   HeartRate (bpm, panel value 0). Its behaviour reads the axis (Real) or derives the rate from his speed and Stress (Fake) — params on the device / replica row. Worn in a kit station like any hand-held device.
            builder.DefineVehicle(TkbEntityTypes.Device_HeartRateBelt, "Heart-rate belt", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_HeartRateBelt, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceHeartRate,
                    Look = "Box",
                    Elements = { Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("BPM", 40f, 220f) },
                    Outputs = { new Fdp.Toolkit.Tkb.Domain.DeviceOutputDto { Name = "HeartRate", Unit = "bpm", Index = 0 } },
                })
                .HiddenFromPalette(TkbEntityTypes.Device_HeartRateBelt);   // issued at a check-in (a replica) or by DeviceEquip, never placed alone
            // ⭐ CE-13044 (Trench_Fighting §6 TF-6) — the HAND-HELD drone JAMMER: carried in a kit station like any hand-held device (its JammerDto is added in RegisterAll);
            //   no controls of its own yet — behaviors' UseJammer (CE-13053) switches it, by JammerEmissions.Switch
            builder.DefineVehicle(TkbEntityTypes.Device_HandJammer, "Hand jammer", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_HandJammer, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto { Look = "Box" });
            // SD-S4 (sec 3.13b D-92 / D-93 / D-172) - the launcher SIGHT UNIT (the TOW's TAS): the ONE fire-control unit in its mounted one-weapon profile. Four buttons (the sight
            //   sheet's chips, mockup panels 7-10; the hotkeys are proposals): POWER, ARM, FIRE, VIEW (FireControlUnitChannels); a 10x optic; a 3 s power-up self-test. Its FireControl
            //   and GuidedFlight exist from creation (the weapon's controller and the muscle read / write them across entities)
            builder.DefineVehicle(TkbEntityTypes.Device_AtgmSight, "Launcher sight unit", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_AtgmSight, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit,
                    Look = "Console",          // ⭐ SD-S5d (D-163; ui, 2026-11-30) — a fire-control unit is drawn as a control console, never the generic box
                    FireControl = true,
                    TestSeconds = 3f,
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ARM", "A"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("FIRE", "F"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("VIEW", "V"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SENSOR", "O"),   // ⭐ user 2026-11-30: the sight's night and thermal channels — SENSOR steps DAY → NV → THERMAL
                    },
                    Sensors = { "Day", "NightVision", "Thermal" },
                    Magnifications = { 10f },
                })
                .HiddenFromPalette(TkbEntityTypes.Device_AtgmSight);
            // SD-S4c (sec 3.13f D-154 / D-155 / D-157, sec 3.13g D-172) - the RWS CONSOLE: the ONE fire-control unit in its CONTROL-UNIT profile (it commands the weapon its ControlledEntities name).
            //   Buttons POWER, ARM, FIRE, VIEW (the same four indices as the sight unit), SELECT, ZOOM; the MODE switch (3 positions SINGLE / BURST / AUTO) and the RNG switch (AUTO / HOLD); the stick's two
            //   axes (YAW, PITCH: a lay RATE). Hotkeys are proposals (M / B / J / Esc are never shadowed). 4x / 8x / 16x camera, a 2 s self-test (ControlUnitChannels, pinned by FireControlUnitTests)
            builder.DefineVehicle(TkbEntityTypes.Device_RwsConsole, "RWS console", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_RwsConsole, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit,
                    Look = "Console",          // ⭐ SD-S5d (D-163; ui, 2026-11-30) — a fire-control unit is drawn as a control console, never the generic box
                    FireControl = true,
                    ControlUnit = true,
                    TestSeconds = 2f,
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ARM", "A"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("FIRE", "F"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("VIEW", "V"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SELECT", "S"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ZOOM", "Z"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("TRACK", "T"),   // SD-S4d (D-174): lock the target under the cross
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("MODE", 3, "G"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("RNG", 2, "R"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("YAW"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("PITCH"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SENSOR", "O"),   // ⭐ user 2026-11-30: the RWS's night and thermal cameras — SENSOR steps DAY → NV → THERMAL
                    },
                    Sensors = { "Day", "NightVision", "Thermal" },
                    Magnifications = { 4f, 8f, 16f },
                    LockLossSeconds = 3f,
                })
                .HiddenFromPalette(TkbEntityTypes.Device_RwsConsole);
            // SD-S4b (sec 3.13b D-97, sec 3.13f D-155) - the 9S415 MCLOS control box: POWER, ARM, FIRE, VIEW and the stick's two axes (YAW, PITCH: direct missile turn rate), 8x sight, no self-test (TestSeconds 0).
            builder.DefineVehicle(TkbEntityTypes.Device_MalyutkaBox, "9S415 control box", DevicesFolder)
                .WithDevice(TkbEntityTypes.Device_MalyutkaBox, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit,
                    Look = "Console",          // ⭐ SD-S5d (D-163; ui, 2026-11-30) — a fire-control unit is drawn as a control console, never the generic box
                    FireControl = true,
                    TestSeconds = 0f,
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ARM", "A"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("FIRE", "F"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("VIEW", "V"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("YAW"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("PITCH"),
                    },
                    Magnifications = { 8f },
                })
                .HiddenFromPalette(TkbEntityTypes.Device_MalyutkaBox);
            // SD-S4d (sec 3.13g D-172 - D-180, mockups 28 - 30) - the LOCK-ON MISSILE UNIT: ControlUnit profile with GUIDE switch (SEEKER / STICK), TRACK, RequiresLock, 4x / 8x sight (default 8x).
            DefineLockMissileUnit(builder, TkbEntityTypes.Device_LockMissileUnit, "Lock-on missile unit", autoView: false);
            DefineLockMissileUnit(builder, TkbEntityTypes.Device_LockMissileUnitAutoView, "Lock-on missile unit (auto-view)", autoView: true);
        }

        private static void DefineLockMissileUnit(NedTkbBuilder builder, long type, string name, bool autoView)
        {
            builder.DefineVehicle(type, name, DevicesFolder)
                .WithDevice(type, new Fdp.Toolkit.Tkb.Domain.DeviceDefDto
                {
                    Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit,
                    Look = "Console",          // ⭐ SD-S5d (D-163; ui, 2026-11-30) — a fire-control unit is drawn as a control console, never the generic box
                    FireControl = true,
                    ControlUnit = true,
                    RequiresLock = true,
                    AutoView = autoView,
                    TestSeconds = 2f,
                    LockLossSeconds = 3f,
                    DefaultStep = 1,
                    Elements =
                    {
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("POWER", "P"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ARM", "A"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("FIRE", "F"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("VIEW", "V"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SELECT", "S"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("ZOOM", "Z"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("TRACK", "T"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Switch("GUIDE", 2, "G"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("YAW"), Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Axis("PITCH"),
                        Fdp.Toolkit.Tkb.Domain.DeviceElementDto.Button("SENSOR", "O"),   // ⭐ user 2026-11-30: the CLU's day / night / thermal channels (it shares the control-unit HUD) — SENSOR steps DAY → NV → THERMAL
                    },
                    Sensors = { "Day", "NightVision", "Thermal" },
                    Magnifications = { 4f, 8f },
                })
                .HiddenFromPalette(type);
        }

        /// <summary>⭐ SD-S5e (D-179) — the Add Entity folder every device type is listed under (its <c>CategoryPath</c>: devices have no DIS type).</summary>
        public const string DevicesFolder = "Devices";

        /// <summary>⭐ SD-S5b (D-120) — the rangefinder's stacking station: a device stacked on it sits this high above it (m).</summary>
        public const float StackStationZ = 0.08f;

        /// <summary>⭐ ui handoff P1 — the HMMWV roof ring's weapon pivot height (m): the roof at 1.83 m + the ring.</summary>
        private const float HmmwvRingPivotZ = 2.3f;

        /// <summary>⭐ WS-4 — the bed station's height: a weapon's pintle pivot (<see cref="WeaponPivotZ"/>) above it ends at the M9 pintle's 1.9 m.</summary>
        private const float WeaponPivotZ = 0.3f, PintleZ = 1.88f - WeaponPivotZ;   // ⭐ CE-19040 — the drawn post's top is 1.88 (was 1.9)
        private const float PintleX = -1.03f;
        /// <summary>⭐ CE-1112 — a pickup's bed floor above its reference point (m): where a man in the bed kneels and a ground gun stands.</summary>
        private const float BedFloorZ = 0.85f;

        /// <summary>
        /// ⭐⭐ Weapon systems WS-4 (W-F; DESIGN_Weapon_Systems §5) — a WEAPON SYSTEM type: an entity of its own (Gen.WeaponSystem) whose gun is
        /// its mount 0 and whose pintle / tripod is its own turret 0; manned through a Gunner seat (+ a loader's for a two-man weapon); seen,
        /// hit and destroyed — ⭐ CE-3203 (§5b) by <paramref name="breaks"/>: its own area, casing and health (a fragment hits it as EQUIPMENT,
        /// Building Interiors §3k.1). DIS = its BuiltInDisTypes row, 1.1.*.42 (gun) / 43 (launcher) (the WeaponSystem class, R-1067). Every one has a BRAIN (§6: it runs only
        /// while the weapon controls itself, else it holds — and the Brain group must own its Health and deploy state, CE-523); an AUTOMATIC one
        /// (<c>NeedsOperator = false</c>) also sees (a sensor) and so fights on its own.
        /// ⭐ BR-14 (Urban Battle §4 ②; DESIGN_Thermal_And_Acoustic_Sensing §6 B) — and its REPORT (<paramref name="report"/>: how far its
        /// shot carries, and its class): a weapon system's round names the WEAPON as its shooter (WS-3, <c>AimAndFireExecutor</c> /
        /// <c>FireAtPointExecutor</c>), so the sound is stamped on the weapon's own emitter, from where the weapon stands — a host's or a
        /// soldier's own firing range never sounds for it. None (a charge never fires) = no acoustic signature.
        /// </summary>
        private static void WeaponSystemType(NedTkbBuilder builder, long type, string name, WeaponSystemDto ws, WeaponMount weapon,
                                             TurretDto? turret, WeaponBreaks breaks, float sensorRange = 0f,
                                             Report report = default, SeatDto? deviceStation = null, SeatDto? gunnerAt = null, SeatDto? loaderAt = null)
        {
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.SymbolCode = "SFGPEWM--------"; v.ColorHex = "#5A5F52"; v.Scale = 0.5f; })
                .WithCombat(type, c =>
                {
                    c.MaxHealth = breaks.Health;
                    c.BlastSusceptibility = breaks.BlastShare;   // ⭐ R-2019 D-M2 (AE3) — a weapon on a mount or tripod: no hull
                    c.PresentedAreaM2 = breaks.AreaM2;           // ⭐ CE-3203 — EQUIPMENT in a burst: its own area, not a man's
                    c.ArmorFront = c.ArmorSide = c.ArmorRear = c.ArmorTop = breaks.CasingMm;
                    if (sensorRange > 0f) { c.SensorRange = sensorRange; c.EyeHeight = 1f; }
                    c.Weapons.Add(weapon);
                })
                .WithWeaponSystem(type, ws)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // ⭐ R-1067 — its BuiltInDisTypes row (guns 42, launchers 43, a mortar 10, a towed gun 5)
                // ⭐ CE-6616 (tutorial T14) — LISTED in Add Entity (the Weapon systems group): it was hidden "until the ui lane draws the class"
                //   (WS-5), and the drawings exist (WeaponKits: the charge, the HMG, the launchers …), so a person can place one — an explosive
                //   charge at a man's feet, then Carries ▸ Add — exactly as scenarios do.
            if (report.Range > 0f)
                builder.WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto
                    { FiringAudibleRange = report.Range, FiringClass = report.Class, DetonationAudibleRange = report.Burst,   // ⭐ CE-3278 — and its burst
                      Family = report.Family,                                                                               // ⭐ CE-3283
                      FiringBand = SoundBands.Of(report.Class), DetonationBand = report.Burst > 0f ? SoundBand.Low : SoundBand.Unset } });   // ⭐ CE-3285
            if (turret != null) builder.WithTurrets(type, turret);
            if (ws.NeedsOperator)
            {
                var crew = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
                crew.Seats.Add(gunnerAt ?? new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner });
                if (ws.Portable == WeaponPortability.TwoMan || loaderAt != null) crew.Seats.Add(loaderAt ?? new SeatDto());   // the loader (⭐ CE-19040 — a static gun's too, when it has a place)
                if (deviceStation != null) crew.Seats.Add(deviceStation);   // SD-S4 (D-98) - a device station the Gunner seat (0) operates: the launcher's sight unit
                builder.WithCarrier(type, crew);
            }
            else builder.WithFaction(type, 1);   // W-E — it fights on its own
            builder.WithBehavior(type);
        }

        /// <summary>
        /// ⭐ CE-3203 (DESIGN_Weapon_Systems §5b) — how a weapon type BREAKS: the area a burst's fragments see (m²), its casing (mm RHA, what a
        /// fragment must pierce), its health and its share of the blast. Sophisticated weapons (optics, seekers, electronics) have no casing
        /// and little health — one fragment breaks them; a steel gun takes several.
        /// </summary>
        private readonly record struct WeaponBreaks(float AreaM2, float CasingMm, float Health, float BlastShare = 1f);

        /// <summary>
        /// ⭐ <c>CE-2187</c> (DESIGN_Weapon_Systems §5c) — a MANPADS gunner: the rifleman (body, rifle as mount 0, sensor, injury) whose
        /// person-carrier carry station starts with <paramref name="launcher"/> (W-I: <c>SeatPresets</c> fills it once on the creating node).
        /// The launcher fires carried (<c>FireWhileCarried</c>); his weapon brain picks it only against an aircraft (its missile's
        /// <c>TargetDomain</c>), the rifle otherwise.
        /// </summary>
        private static void ManpadsGunner(NedTkbBuilder builder, long type, string name, long launcher, ushort country, byte faction = 1)
        {
            var carrier = Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier();
            carrier.Seats[1] = carrier.Seats[1] with { StartWith = launcher };   // seat 1 = the carry station
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.IconName = "rifleman"; v.SymbolCode = "SFGPUCDM-------"; v.ModelPath = "models/soldier.obj"; v.ColorHex = "#556B2F"; v.Scale = 0.6f; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 100; p.Length = 0.6f; p.Width = 0.4f; p.Height = 1.75f;
                    p.MaxSpeed = PersonRunSpeed; p.Acceleration = PersonAcceleration; p.TurnRate = 90.0f; p.Mobility = TerrainMobility.Infantry; p.AvoidanceRadius = Fdp.Toolkit.Tkb.Domain.VehicleParametersDto.CloseOrderAvoidanceRadius;   // ⭐ R-2065
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 5;
                    c.Weapons.Add(new WeaponMount { WeaponType = "M4_Carbine", Ammunition = 210, Range = 300, RateOfFire = 700, Penetration = 5, DamagePerHit = 25,
                        DispersionMils = RifleDispersionMils, AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball),
                        TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Tracer), TracerEvery = 5, Category = WeaponCategory.SmallArms });
                    c.SensorRange = 5000;   // the launcher's sight: he must see an aircraft as far as the missile reaches
                })
                .WithFaction(type, faction)
                .WithInjury(type, new Fdp.Toolkit.Tkb.Domain.InjuryDefDto())
                .WithSoldierBody(type)   // ⭐ CE-2595 — the regular soldier's body: stances (crouch, prone) and their clips; was none, so every drop and crouch was inert
                .WithCarrier(type, carrier)
                .WithBehavior(type, Hrot.Core.Tkb.UrbanCombatTkbCatalog.SoldierSop)   // ⭐ CE-2322 (AQ97 A)
                .WithSignatures(type, Heard(Hrot.Core.Tkb.UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps, RifleReport))   // ⭐ CE-3281 — his launcher reports as its own weapon system (BR-14)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>
        /// ⭐ Airborne insertion B-5 (§4) — a JUMPER: the rifleman (body, M4 as mount 0, sensor, injury, a person carrier, a brain) with a
        /// <c>Gen.Parachute</c> of <paramref name="canopy"/> — round ⇒ a static-line jump, ram-air ⇒ a free fall (<c>Descents.Start</c>). His
        /// DIS type is the rifleman's (3.1.225.1): SISO-REF-010 v37 enumerates US lifeforms by the WEAPON carried, not by a role.
        /// </summary>
        private static void Jumper(NedTkbBuilder builder, long type, string name, Fdp.Toolkit.Motion.CanopyKind canopy, float openSeconds = 0f,
                                   string? defaultSop = null)
        {
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.IconName = "rifleman"; v.SymbolCode = "SFGPUCI--------"; v.ModelPath = "models/soldier.obj"; v.ColorHex = "#556B2F"; v.Scale = 0.6f; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 100; p.Length = 0.6f; p.Width = 0.4f; p.Height = 1.75f;
                    p.MaxSpeed = PersonRunSpeed; p.Acceleration = PersonAcceleration; p.TurnRate = 90.0f; p.Mobility = TerrainMobility.Infantry; p.AvoidanceRadius = Fdp.Toolkit.Tkb.Domain.VehicleParametersDto.CloseOrderAvoidanceRadius;   // ⭐ R-2065
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 5;
                    c.Weapons.Add(new WeaponMount { WeaponType = "M4_Carbine", Ammunition = 210, Range = 300, RateOfFire = 700, Penetration = 5, DamagePerHit = 25,
                        DispersionMils = RifleDispersionMils, AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball),
                        TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Tracer), TracerEvery = 5, Category = WeaponCategory.SmallArms });
                    c.SensorRange = 500;
                })
                .WithFaction(type, 1)
                .WithInjury(type, new Fdp.Toolkit.Tkb.Domain.InjuryDefDto())
                .WithCarrier(type, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier())
                .WithParachute(type, new Fdp.Toolkit.Tkb.Domain.ParachuteDto { Canopy = canopy, OpenSeconds = openSeconds })
                .WithBehavior(type, defaultSop ?? Hrot.Core.Tkb.UrbanCombatTkbCatalog.SoldierSop)   // ⭐ CE-2322 (AQ97 A) — a paratrooper is a soldier; the pilot keeps PilotSop
                .WithSignatures(type, Heard(Hrot.Core.Tkb.UrbanCombatTkbCatalog.FootstepsRange, SoundSourceClass.Footsteps, RifleReport))   // ⭐ CE-3281
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>⭐ WS-4 — a pintle / tripod turret of a weapon system: all round, its pivot <see cref="WeaponPivotZ"/> above its base.</summary>
        private static TurretDto Pintle(float elevationMinDeg, float elevationMaxDeg, float traverseRate, float elevationRate, float trunnionX)
            => new() { PivotZ = WeaponPivotZ, TrunnionX = trunnionX, TraverseMinDeg = -180f, TraverseMaxDeg = 180f,
                       ElevationMinDeg = elevationMinDeg, ElevationMaxDeg = elevationMaxDeg,
                       TraverseRateDegPerSec = traverseRate, ElevationRateDegPerSec = elevationRate };

        /// <summary>⭐ <c>CE-1208</c> (AQ88 A, R-265 A — the urban soldiers' figures, missed here) — a BDC person's top speed is his SPRINT
        /// (the AI's moves ask their own speed under it; the operator's Shift runs at it) and his acceleration; his walk is the engine's
        /// default (<c>HumanGait.WalkSpeed</c>, 1.5 m/s) unless the type states one.</summary>
        private const float PersonRunSpeed = 6.0f, PersonAcceleration = 2.5f;

        /// <summary>⭐ BR-14 — a weapon's report: how far its shot is heard (m) and what it sounds like (a class, never an identity — R-207).</summary>
        private readonly record struct Report(float Range, SoundSourceClass Class, float Burst = 0f, SoundFamily Family = SoundFamily.Untold);   // ⭐ CE-3283 — the family a trained ear tells
        // ⭐ CE-3278 — a round's BURST is stamped on its shooter's emitter (SoundEmissionSystem: DetonationNotification.Shooter), so a weapon
        //   that fires an explosive round states how far its burst carries (class Explosion, the translator's default); 0 = a round that
        //   does not burst (ball, AP). 🔴 BR-14 gave the tubes no burst: a shell bursting 35 m from a soldier was heard by nobody.

        // ⭐ BR-14 — the reports. ⭐ CE-2480 (R-2143; 🔒 user: "of course 200 meters for a rifle shot is very small") — at a HUMAN's audibility, the low end
        //   (an open field, no wind; the weather scales it, §8.2): a rifle's crack is heard 1–3 km off, so 1.5 km; the reports ordered by loudness
        //   pistol < rifle < 7.62 MG < 12.7 HMG < 23 mm cannon. ⚠ Approximate — no sound-ranging source as the tubes have (§8.5); a gunshot is LOUD
        //   now (IsLoud), so no ear range caps it.
        private static readonly Report HmgReport      = new(2500f, SoundSourceClass.HeavyWeapon, Family: SoundFamily.HeavyMg);   // the technicals' figure (12.7 / 7.62 mm minigun)
        private static readonly Report CannonReport   = new(3000f, SoundSourceClass.HeavyWeapon, Burst: 600f, Family: SoundFamily.AaGun);   // the ZU-23's 23 mm (its HEI bursts)
        private static readonly Report LauncherReport = new(1500f, SoundSourceClass.HeavyWeapon, Burst: 800f, Family: SoundFamily.Launcher);   // a shoulder launch (the urban RPG's, and its burst)
        private static readonly Report AtgmReport     = new(1500f, SoundSourceClass.HeavyWeapon, Burst: 800f, Family: SoundFamily.Launcher);   // a tripod ATGM's launch and burst
        private static readonly Report RifleReport    = new(1500f, SoundSourceClass.SmallArms, Family: SoundFamily.Rifle);     // the urban rifle's
        private static readonly Report PistolReport   = new(800f,  SoundSourceClass.SmallArms, Family: SoundFamily.Rifle);
        private static readonly Report MgReport       = new(2000f, SoundSourceClass.SmallArms, Family: SoundFamily.Rifle);     // a 7.62 mm RWS
        // ⭐ CE-3481 — a fighter's guns and missile launches. STARTER value, no source: above the 7.62 RWS (2 km), far below a tank gun (12 km);
        //   family HeavyMg — a rotary 20 mm reads as a heavy automatic, not as a field gun (AaGun is the ZU-23's). Burst 3 km (same
        //   STARTER value and comparison): the air-to-air missiles' proximity warheads and the HE-I rounds (CE-1955) burst audibly. ⚠ The rail
        //   cannot see this gap (its "bursts unheard" arm looks only at Grenade / Bomb / Unknown mounts): the burst is here on the merits.
        private static readonly Report AircraftGunReport = new(3000f, SoundSourceClass.HeavyWeapon, Burst: 3000f, Family: SoundFamily.HeavyMg);
        /// <summary>
        /// ⭐ CE-3284 (Q95 B1, R-3024) — the tubes and guns at their REAL carry (BR-14's 1.5–5 km starter figures superseded): the low end of
        /// the 1B19 sound-ranging bands (mortars ≤ 81 mm 4–5 km, ≤ 120 mm 6–8 km, howitzers ≤ 105 mm 12–15 km) and the handoff's 15–20 km for a
        /// 155 mm; the burst carries as far as the shot. 📄 DESIGN_Thermal_And_Acoustic_Sensing.md §8.5 (the sources).
        /// </summary>
        private static readonly Report Mortar60Report = new(4000f, SoundSourceClass.HeavyWeapon, Burst: 4000f, Family: SoundFamily.Mortar),
                                       Mortar81Report = new(5000f, SoundSourceClass.HeavyWeapon, Burst: 5000f, Family: SoundFamily.Mortar),
                                       Mortar120Report = new(7000f, SoundSourceClass.HeavyWeapon, Burst: 7000f, Family: SoundFamily.Mortar),
                                       Howitzer105Report = new(12000f, SoundSourceClass.HeavyWeapon, Burst: 12000f, Family: SoundFamily.Gun),
                                       Howitzer155Report = new(18000f, SoundSourceClass.HeavyWeapon, Burst: 18000f, Family: SoundFamily.Gun);
        /// <summary>⭐ BR-14 — a tracked hull's engine (the urban APC's figure).</summary>
        private const float TrackedEngineRange = 300f;

        // ⭐⭐ CE-3281 (DESIGN_Thermal_And_Acoustic_Sensing §8.6, the sources there) — the built-in catalogue is HEARD: the tanks' main guns,
        //   the aircraft, the persons. ⚠ A fixed-wing engine is heard as class Rotor ("an aircraft overhead"): the 3-bit class is full.
        private const float WheeledEngineRange = 100f;    // the technicals' figure
        private const float RotorRange         = 3000f;   // below the ~5 km detector figure for heavy military helicopters
        private const float JetRange           = 15000f;  // the low end of a jet's 15–25 km (⚠ a non-authoritative guide)
        private const float BombBurstRange     = 10000f;  // a 1 000 kg bomb heard ~10 km (⚠ news reports)
        /// <summary>⭐ CE-3486 — a flame tank's ROAR (heard once a second while it burns, SoundEmissionSystem); ⚠ one class per type: its coax reads as it.</summary>
        private static readonly Report FlameRoarReport = new(Hrot.Core.Tkb.UrbanCombatTkbCatalog.FlameRoarRange * 1.5f, SoundSourceClass.Flame);
        private static readonly Report TankGunReport = new(12000f, SoundSourceClass.HeavyWeapon, Burst: 12000f, Family: SoundFamily.Gun);   // 120 / 125 mm: ≥ the 1B19 floor for guns ≤ 90 mm (12 km)

        /// <summary>⭐ CE-3281 — a type's sounds: its movement, and its loudest weapon's report and burst (one figure each, §8.4) — the urban
        /// catalogue's <c>Sounds</c>, so the family and the bands come out the same way.</summary>
        private static SignaturesDto Heard(float moving, SoundSourceClass movingClass, Report report = default)
            => Hrot.Core.Tkb.UrbanCombatTkbCatalog.Sounds(moving, movingClass, report.Range, report.Class, report.Burst, report.Family);

        /// <summary>⭐ WS-4 — the 12.7 mm heavy machine gun as the M9 technical carried it (penetration: the round's own, 25 mm).</summary>
        private static WeaponMount Hmg(string name) => new()
        {
            WeaponType = name, Ammunition = 300, Range = 1500, RateOfFire = 600, DamagePerHit = 60,
            DispersionMils = 4f, MagazineSize = 50, ReloadSeconds = 8f, FireOnMove = true,
            AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_HmgAp), Category = WeaponCategory.MachineGun, TurretIndex = 0,
            MuzzleOffset = new System.Numerics.Vector3(1.6f, 0f, 0f),
        };

        /// <summary>⭐ WS-4 — the weapon systems (600–608): the separable weapons a host's station, a soldier or the ground holds.</summary>
        private static void RegisterWeaponSystems(NedTkbBuilder builder)
        {
            var heavy = new WeaponSystemDto { Portable = WeaponPortability.TwoMan, MountKinds = MountKinds.Ground | MountKinds.Pintle,
                                              DeploySeconds = 20f, PackSeconds = 15f, CarrySpeedFactor = 0.5f };
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_M2Hmg, "M2 HMG", heavy, Hmg("12.7mm_M2"), Pintle(-10f, 70f, 90f, 45f, 0.4f), new(0.35f, 1.5f, 80f), report: HmgReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_DshkHmg, "DShK HMG", heavy, Hmg("12.7mm_DShK"), Pintle(-10f, 70f, 90f, 45f, 0.4f), new(0.35f, 1.5f, 80f), report: HmgReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_M134Minigun, "M134 minigun",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Door | MountKinds.Pintle | MountKinds.Ground },   // ⭐ CE-19040 — Ground: a pedestal
                new WeaponMount { WeaponType = "7.62mm_M134", Ammunition = 3000, Range = 1000, RateOfFire = 3000, Penetration = 8, DamagePerHit = 30,
                    DispersionMils = 6f, MagazineSize = 1500, ReloadSeconds = 10f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Tracer), TracerEvery = 5,
                    MuzzleOffset = new System.Numerics.Vector3(0.8f, 0f, 0f) },
                Pintle(-60f, 30f, 120f, 90f, 0.3f), new(0.25f, 1f, 40f), report: HmgReport,
                gunnerAt: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, X = -0.75f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand });
            var shoulder = new WeaponSystemDto { Portable = WeaponPortability.OneMan, MountKinds = MountKinds.Ground | MountKinds.Carried,
                                                 FireWhileCarried = true, CarrySpeedFactor = 0.9f, DeploySeconds = 2f, PackSeconds = 2f };
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Javelin, "Javelin", shoulder with { CarrySpeedFactor = 0.8f },
                new WeaponMount { WeaponType = "Javelin_ATGM", Ammunition = 2, Range = 2500, RateOfFire = 3, DamagePerHit = 1500,
                    AimSeconds = 4f, MagazineSize = 1, ReloadSeconds = 20f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_JavelinMissile), Category = WeaponCategory.Atgm }, turret: null, new(0.3f, 0f, 20f), report: LauncherReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Nlaw, "NLAW", shoulder,
                new WeaponMount { WeaponType = "NLAW", Ammunition = 1, Range = 800, RateOfFire = 3, DamagePerHit = 900,
                    AimSeconds = 2.5f, MagazineSize = 1, ReloadSeconds = 3f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_NlawMissile), Category = WeaponCategory.Atgm }, turret: null, new(0.15f, 0f, 15f), report: LauncherReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Law, "M72 LAW", shoulder with { MountKinds = MountKinds.Carried },
                new WeaponMount { WeaponType = "M72_LAW", Ammunition = 1, Range = 200, RateOfFire = 3, DamagePerHit = 600,
                    AimSeconds = 1.5f, MagazineSize = 1, ReloadSeconds = 3f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_LawRocket) }, turret: null, new(0.1f, 0f, 10f), report: LauncherReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_KornetTripod, "Kornet (tripod)", heavy with { DeploySeconds = 30f },
                new WeaponMount { WeaponType = "Kornet_ATGM", Ammunition = 4, Range = 5000, RateOfFire = 2, DamagePerHit = 2000,   // as the M9 technical carried it
                    AimSeconds = 1.5f, MagazineSize = 1, ReloadSeconds = 20f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_KornetMissile), Category = WeaponCategory.Atgm, TurretIndex = 0,
                    MuzzleOffset = new System.Numerics.Vector3(0.6f, 0f, 0.2f) },
                Pintle(-10f, 20f, 40f, 20f, 0.3f), new(0.35f, 0f, 25f), report: AtgmReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_TowTripod, "TOW (tripod)", heavy with { DeploySeconds = 30f },
                new WeaponMount { WeaponType = "TOW_ATGM", Ammunition = 4, Range = 3750, RateOfFire = 2, DamagePerHit = 1800,
                    AimSeconds = 1.5f, MagazineSize = 1, ReloadSeconds = 15f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TowMissile), Category = WeaponCategory.Atgm, TurretIndex = 0,
                    MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0.2f) },
                Pintle(-10f, 20f, 30f, 15f, 0.3f), new(0.4f, 0f, 25f), report: AtgmReport);
            // SD-S4 (devices sec 3.13b D-98) - the trainee's TOW: the same tripod and missile (the AI TOW 607 is untouched, no golden moves) with a DEVICE STATION its Gunner seat
            //   (0) operates, starting with the sight unit. The tripod's seats: Gunner 0, loader 1, the station 2.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_TowTripodSight, "TOW (tripod, sight unit)", heavy with { DeploySeconds = 30f },
                new WeaponMount { WeaponType = "TOW_ATGM", Ammunition = 4, Range = 3750, RateOfFire = 2, DamagePerHit = 1800,
                    AimSeconds = 1.5f, MagazineSize = 1, ReloadSeconds = 15f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TowMissile), Category = WeaponCategory.Atgm, TurretIndex = 0,
                    MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0.2f) },
                Pintle(-10f, 20f, 30f, 15f, 0.3f), new(0.4f, 0f, 25f), report: AtgmReport,
                deviceStation: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 0,
                                             X = 0.1f, Z = 0.7f, StartWith = TkbEntityTypes.Device_AtgmSight });
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_SentryGun, "Sentry gun",
                new WeaponSystemDto { NeedsOperator = false, Portable = WeaponPortability.Static, MountKinds = MountKinds.Ground | MountKinds.Pintle },
                new WeaponMount { WeaponType = "7.62mm_RWS", Ammunition = 1000, Range = 900, RateOfFire = 600, Penetration = 8, DamagePerHit = 30,
                    DispersionMils = 3f, MagazineSize = 200, ReloadSeconds = 6f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0f) },
                Pintle(-20f, 60f, 120f, 60f, 0.2f), new(0.3f, 1f, 30f), sensorRange: 1200f, report: MgReport);
            // SD-S4c (devices sec 3.13f D-155) - the REMOTE WEAPON STATION's 7.62 mm MG: the sentry's gun with NO sensor (it never fights by itself) and an all-round pintle ring, for a vehicle's station; its controller is
            //   the host / the possessed gunner (ControllerOf), who fires it from the console (D-150). 200-round belt of 600 rpm, the sentry's own ammunition.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_RwsMg, "RWS 7.62 mm MG",
                new WeaponSystemDto { NeedsOperator = false, Portable = WeaponPortability.Static, MountKinds = MountKinds.Pintle },
                new WeaponMount { WeaponType = "7.62mm_RWS", Ammunition = 400, Range = 900, RateOfFire = 600, Penetration = 8, DamagePerHit = 30,
                    DispersionMils = 3f, MagazineSize = 200, ReloadSeconds = 6f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0f) },
                Pintle(-20f, 60f, 90f, 60f, 0.2f), new(0.3f, 1f, 30f), report: MgReport);
            // ⭐ CE-13118 (Small_Boat_Raids SR-2) — a CREWED 7.62 mm MG on a pintle (an M240 class): its gunner's seat works it (NeedsOperator, the M2's way); a 200-round belt, ~1100 m
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_PintleMg, "7.62 mm MG (pintle)",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Pintle },
                new WeaponMount { WeaponType = "7.62mm_M240", Ammunition = 800, Range = 1100, RateOfFire = 650, Penetration = 8, DamagePerHit = 30,
                    DispersionMils = 4f, MagazineSize = 200, ReloadSeconds = 7f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Tracer), TracerEvery = 5,
                    MuzzleOffset = new System.Numerics.Vector3(0.9f, 0f, 0f) },
                Pintle(-15f, 60f, 90f, 60f, 0.25f), new(0.3f, 1f, 30f), report: MgReport);
            // ⭐ CE-13067 (Combat_Ugv UG-1) — the GUN ROBOT's 7.62 mm MG: the RWS gun with a longer belt (~700 rounds), ~800 m, its ring −10…+75° all round; no sensor of its
            //   own (the robot's optic sees), worked by the robot's own brain (UG-2, the CE-8333 self-operated station mount)
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_UgvMg, "Gun robot 7.62 mm MG",
                new WeaponSystemDto { NeedsOperator = false, Portable = WeaponPortability.Static, MountKinds = MountKinds.Pintle },
                new WeaponMount { WeaponType = "7.62mm_RWS", Ammunition = 700, Range = 800, RateOfFire = 600, Penetration = 8, DamagePerHit = 30,
                    DispersionMils = 3f, MagazineSize = 350, ReloadSeconds = 6f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), MuzzleOffset = new System.Numerics.Vector3(0.5f, 0f, 0f) },
                Pintle(-10f, 75f, 90f, 60f, 0.15f), new(0.2f, 0.6f, 30f), report: MgReport);
            // SD-S4b (devices sec 3.13b D-97, sec 3.13f D-155) - the 9M14 Malyutka suitcase launcher: uncrewed (NeedsOperator = false, no sensor), commanded by a 9S415 box via RemoteOperated.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Malyutka, "Malyutka (suitcase)",
                new WeaponSystemDto { NeedsOperator = false, Portable = WeaponPortability.OneMan, MountKinds = MountKinds.Ground, DeploySeconds = 20f, PackSeconds = 15f, CarrySpeedFactor = 0.7f },
                new WeaponMount { WeaponType = "9M14_Malyutka", Ammunition = 1, Range = 3000, RateOfFire = 2, DamagePerHit = 1000,
                    AimSeconds = 0f, MagazineSize = 1, ReloadSeconds = 25f, FireOnMove = false, Category = WeaponCategory.Atgm, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_MalyutkaMissile), MuzzleOffset = new System.Numerics.Vector3(0.4f, 0f, 0.25f) },
                Pintle(-5f, 15f, 30f, 15f, 0.15f), new(0.25f, 0f, 20f), report: AtgmReport);
            // SD-S4d (devices sec 3.13g D-176 / D-179) - tripod lock-on ATGM launchers (622 linked Spike-LR, 623 unlinked Javelin) with Device_LockMissileUnit in their device station.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_LockLauncher, "Spike-LR (tripod, lock unit)", heavy with { DeploySeconds = 20f },
                new WeaponMount { WeaponType = "Spike_LR", Ammunition = 4, Range = 4000, RateOfFire = 10, DamagePerHit = 1500,
                    AimSeconds = 0f, MagazineSize = 1, ReloadSeconds = 6f, FireOnMove = false, Category = WeaponCategory.Atgm, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_SpikeMissile), MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0.2f) },
                Pintle(-15f, 35f, 90f, 60f, 0.3f), new(0.35f, 0f, 25f), report: AtgmReport,
                deviceStation: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 0,
                                             X = 0.1f, Z = 0.7f, StartWith = TkbEntityTypes.Device_LockMissileUnit });
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_NoLinkLauncher, "Javelin (tripod, lock unit)", heavy with { DeploySeconds = 20f },
                new WeaponMount { WeaponType = "Javelin_ATGM", Ammunition = 4, Range = 2500, RateOfFire = 10, DamagePerHit = 1500,
                    AimSeconds = 0f, MagazineSize = 1, ReloadSeconds = 6f, FireOnMove = false, Category = WeaponCategory.Atgm, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_JavelinMissile), MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0.2f) },
                Pintle(-15f, 35f, 90f, 60f, 0.3f), new(0.35f, 0f, 25f), report: AtgmReport,
                deviceStation: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 0,
                                             X = 0.1f, Z = 0.7f, StartWith = TkbEntityTypes.Device_LockMissileUnit });
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_LockLauncherAuto, "Spike-LR (tripod, auto-view)", heavy with { DeploySeconds = 20f },
                new WeaponMount { WeaponType = "Spike_LR", Ammunition = 4, Range = 4000, RateOfFire = 10, DamagePerHit = 1500,
                    AimSeconds = 0f, MagazineSize = 1, ReloadSeconds = 6f, FireOnMove = false, Category = WeaponCategory.Atgm, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_SpikeMissile), MuzzleOffset = new System.Numerics.Vector3(0.7f, 0f, 0.2f) },
                Pintle(-15f, 35f, 90f, 60f, 0.3f), new(0.35f, 0f, 25f), report: AtgmReport,
                deviceStation: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Device, OperatedBy = 0,
                                             X = 0.1f, Z = 0.7f, StartWith = TkbEntityTypes.Device_LockMissileUnitAutoView });

            // ⭐ CE-19040 (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ③) — where a gun's crew stand or kneel, in the gun's frame, his FEET; facing + = turned left
            static SeatDto At(Fdp.Toolkit.Behavior.Components.SeatRole role, Fdp.Toolkit.Tkb.Domain.SeatPose pose, float x, float y, float facing = 0f)
                => new() { Role = role, Pose = pose, X = x, Y = y, FacingDegrees = facing };
            const Fdp.Toolkit.Behavior.Components.SeatRole gunner = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, loader = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger;
            const Fdp.Toolkit.Tkb.Domain.SeatPose kneel = Fdp.Toolkit.Tkb.Domain.SeatPose.Kneel, stand = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand;
            // ⭐⭐ Indirect fire IF-1 (I8, IF-G; docs/designs/indirect-fire/DESIGN_Indirect_Fire.md §4) — the tubes and the towed gun: weapon
            //   systems crewed through their Gunner seat (+ a loader's for a two-man tube), class Mortar 1.1.*.10 / TowedArtillery 1.1.*.5.
            //   Each fires at a POINT by a fire solution (Arc HighOnly / Both + the elevation limits) at its round's charges (I7). Public
            //   figures, rounded; the dispersion, rates and deploy times are starter values — tuning starts here.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Mortar60, "60 mm mortar",
                new WeaponSystemDto { Portable = WeaponPortability.OneMan, MountKinds = MountKinds.Ground, DeploySeconds = 20f, PackSeconds = 15f, CarrySpeedFactor = 0.8f },
                Laid(IndirectMount("60mm_M224", TkbEntityTypes.Munition_60mmMortarHe, Hrot.Core.Tkb.MunitionTkbCatalog.Mortar60mmHeName,
                              WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, rounds: 20, rangeM: 3490f, dispersionMils: 6f, reloadSeconds: 3f, muzzleX: 0.98f) with { Loadout = MortarLoadout(TkbEntityTypes.Munition_60mmMortarHe, 20, TkbEntityTypes.Munition_60mmMortarSmoke, 6) }),
                LayingTurret(45f, 85f, pivotZ: 0.02f, pivotX: -0.15f), new(0.2f, 2f, 60f), report: Mortar60Report,
                gunnerAt: At(gunner, kneel, -0.55f, 0.35f));
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Mortar81, "81 mm mortar",
                new WeaponSystemDto { Portable = WeaponPortability.TwoMan, MountKinds = MountKinds.Ground, DeploySeconds = 60f, PackSeconds = 45f, CarrySpeedFactor = 0.5f },
                Laid(IndirectMount("81mm_M252", TkbEntityTypes.Munition_81mmMortarHe, Hrot.Core.Tkb.MunitionTkbCatalog.Mortar81mmHeName,
                              WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, rounds: 30, rangeM: 5600f, dispersionMils: 5f, reloadSeconds: 3f, muzzleX: 1.25f) with { Loadout = MortarLoadout(TkbEntityTypes.Munition_81mmMortarHe, 30, TkbEntityTypes.Munition_81mmMortarSmoke, 10) }),
                LayingTurret(45f, 85f, pivotZ: 0.03f, pivotX: -0.20f), new(0.3f, 2f, 80f), report: Mortar81Report,
                gunnerAt: At(gunner, kneel, -0.65f, 0.45f), loaderAt: At(loader, kneel, 0.30f, -0.50f, 90f));
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Mortar120, "120 mm mortar",
                new WeaponSystemDto { Portable = WeaponPortability.TwoMan, MountKinds = MountKinds.Ground, DeploySeconds = 90f, PackSeconds = 60f, CarrySpeedFactor = 0.4f },
                Laid(IndirectMount("120mm_M120", TkbEntityTypes.Munition_120mmMortarHe, Hrot.Core.Tkb.MunitionTkbCatalog.Mortar120mmHeName,
                              WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, rounds: 20, rangeM: 7200f, dispersionMils: 4f, reloadSeconds: 6f, muzzleX: 1.69f) with { Loadout = MortarLoadout(TkbEntityTypes.Munition_120mmMortarHe, 20, TkbEntityTypes.Munition_120mmMortarSmoke, 6) }),
                LayingTurret(45f, 85f, pivotZ: 0.08f, pivotX: -0.29f), new(0.5f, 2f, 120f), report: Mortar120Report,
                gunnerAt: At(gunner, kneel, -0.80f, 0.50f), loaderAt: At(loader, stand, 0.35f, -0.65f, 90f));
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Howitzer105, "105 mm towed howitzer",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Ground },   // emplaced: no towing yet (IF-G)
                Laid(IndirectMount("105mm_M119", TkbEntityTypes.Munition_105mmHowitzerHe, Hrot.Core.Tkb.MunitionTkbCatalog.Howitzer105HeName,
                              WeaponCategory.Howitzer, IndirectArc.Both, -5f, 70f, rounds: 40, rangeM: 11500f, dispersionMils: 3f, reloadSeconds: 8f)),
                LayingTurret(-5f, 70f, pivotZ: 1.0f), new(3.0f, 6f, 400f, BlastShare: 0.5f), report: Howitzer105Report,
                gunnerAt: At(gunner, stand, -0.35f, 0.75f), loaderAt: At(loader, stand, -1.20f, -0.10f));
            // ⭐ CE-19040 (the note ②…④) — the 152 mm M-10: the 105's pattern, its own round (12.4 km), the drawn pivots
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_HowitzerM10, "152 mm M-10 howitzer",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Ground },
                Laid(IndirectMount("152mm_M10", TkbEntityTypes.Munition_152mmHowitzerHe, Hrot.Core.Tkb.MunitionTkbCatalog.Howitzer152HeName,
                              WeaponCategory.Howitzer, IndirectArc.Both, -1f, 65f, rounds: 30, rangeM: 12400f, dispersionMils: 3f, reloadSeconds: 15f, muzzleX: 2.91f)),
                LayingTurret(-1f, 65f, pivotZ: 0.50f, pivotX: 0.45f, trunnionX: -0.25f, trunnionZ: 0.25f), new(4.0f, 6f, 500f, BlastShare: 0.5f), report: Howitzer155Report,
                gunnerAt: At(gunner, stand, -0.35f, 0.75f), loaderAt: At(loader, stand, -1.20f, -0.10f));
            // ⭐ CE-19040 — the 88 mm Flak 18/36 on a pedestal: a direct-fire gun at ground and air targets, HE and AP; public figures, rounded. ⚠ No time fuze: against aircraft it must hit
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Flak88, "88 mm Flak 18/36",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Ground },
                new WeaponMount { WeaponType = "88mm_Flak36", Ammunition = 40, Range = 5000, RateOfFire = 15, MuzzleVelocity = 820f,
                    DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.He88Name),
                    DispersionMils = 0.6f, AimSeconds = 3f, MagazineSize = 1, ReloadSeconds = 4f, FireOnMove = false, Category = WeaponCategory.TankGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_88mmHe), MuzzleOffset = new System.Numerics.Vector3(3.49f, 0f, 0f),
                    Loadout = new() { (TkbEntityTypes.Munition_88mmHe, 24), (TkbEntityTypes.Munition_88mmAp, 16) } },
                new TurretDto { PivotX = 0.45f, PivotY = -0.18f, PivotZ = 0.78f, TrunnionZ = 1.67f, ElevationMinDeg = -3f, ElevationMaxDeg = 85f, TraverseRateDegPerSec = 20f, ElevationRateDegPerSec = 12f },
                new(4.0f, 8f, 600f, BlastShare: 0.5f), report: TankGunReport,
                gunnerAt: At(gunner, kneel, 0.31f, 1.00f, -90f), loaderAt: At(loader, stand, -0.90f, -0.80f, 90f));

            // ⭐⭐ CE-2187 / CE-2190 (DESIGN_Weapon_Systems §5c; Air Ops §7d AD1/AD5) — air defence. The MANPADS are the shoulder pattern
            //   (the Javelin's: carried, fires carried); the lock is the aim time. The ZU-23-2 is the M2's station pattern with a two-man
            //   ground crew: twin 23 mm, −10…+90°, a fast traverse; its rounds are aimed by AT2's lead (no proximity fuze). Public figures,
            //   rounded — tuning starts here.
            var manpads = shoulder with { CarrySpeedFactor = 0.85f };
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Stinger, "Stinger (MANPADS)", manpads,
                new WeaponMount { WeaponType = "Stinger_SAM", Ammunition = 1, Range = 4800, RateOfFire = 3, DamagePerHit = 400,
                    AimSeconds = 4f, MagazineSize = 1, ReloadSeconds = 8f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_StingerMissile), Category = WeaponCategory.Sam }, turret: null, new(0.15f, 0f, 15f), report: LauncherReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Igla, "Igla (MANPADS)", manpads,
                new WeaponMount { WeaponType = "Igla_SAM", Ammunition = 1, Range = 5200, RateOfFire = 3, DamagePerHit = 300,
                    AimSeconds = 4f, MagazineSize = 1, ReloadSeconds = 8f, FireOnMove = false,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_IglaMissile), Category = WeaponCategory.Sam }, turret: null, new(0.15f, 0f, 15f), report: LauncherReport);
            // ⭐ CE-3233 (civilians B-11, AW-6, §7.13 ST-7) — the PICK-UP rifle and pistol: the shoulder carry of one man, fired from his hands
            //   (FireWhileCarried) — not from his back or his hidden station (ST-5). Their mounts are the built-in soldier's rifle and pistol
            //   (UrbanCombatTkbCatalog), muzzle speed stated (the range fallback would fly them at 150 / 25 m/s).
            var pickUp = shoulder with { CarrySpeedFactor = 1f, DeploySeconds = 0f, PackSeconds = 0f };
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_PickUpRifle, "Rifle (pick-up)", pickUp,
                new WeaponMount { WeaponType = "5.56mm_rifle", Ammunition = 150, Range = 300, Penetration = 5, DamagePerHit = 25, DispersionMils = 6f,
                    MagazineSize = 30, ReloadSeconds = 3f, MuzzleVelocity = 800f, FireOnMove = true, Category = WeaponCategory.SmallArms,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Tracer), TracerEvery = 5 },
                turret: null, new(0.1f, 0f, 10f), report: RifleReport);
            // ⭐ CE-3510 (training §22 RW-1, R-3122) — the replica's REAL weapon: the M4A1 a trainee carries in his hands. One weapon type per real
            //   weapon; the replica row names it ("weapon": 625) and the deploy server makes it in his batch. The 616 pattern and numbers (a 30-round
            //   magazine, 5.56 ball / tracer every 5th, 800 m/s near the M4's 14.5" barrel's ~880 — kept at 616's until a range rail asks otherwise).
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_M4A1, "M4A1", pickUp,
                new WeaponMount { WeaponType = "M4A1_5.56mm", Ammunition = 150, Range = 300, Penetration = 5, DamagePerHit = 25, DispersionMils = 6f,
                    RateOfFire = 700,   // ⭐ CE-3511 — the M4 class's cyclic rate (the soldier's Rifle(), CE-11033); 616 states none ⇒ an AUTO replica fired 3 rounds/s (dv-rifle-crosshair, measured)
                    MagazineSize = 30, ReloadSeconds = 3f, MuzzleVelocity = 800f, FireOnMove = true, Category = WeaponCategory.SmallArms,
                    FireModes = Fdp.Toolkit.Tkb.Domain.FireModes.FireSafe | Fdp.Toolkit.Tkb.Domain.FireModes.FireSemi | Fdp.Toolkit.Tkb.Domain.FireModes.FireAuto,   // ⭐ CE-3512 (RW-8) — safe / semi / auto
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_556Tracer), TracerEvery = 5 },
                turret: null, new(0.1f, 0f, 10f), report: RifleReport);
            // ⭐ CE-3512 (training §22 RW-8, R-7) — the PISTOL replica's real weapon: 617's mount (9 mm ball, 360 m/s) as a Glock 17: 17 rounds, semi only (no manual safety).
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Glock17, "Glock 17", pickUp,
                new WeaponMount { WeaponType = "Glock17_9mm", Ammunition = 51, Range = 50, Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.Pistol9mmPenetrationMm,
                    DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.Pistol9mmDamage, DispersionMils = 12f, MagazineSize = 17, ReloadSeconds = 2f,
                    MuzzleVelocity = 360f, FireOnMove = true, Category = WeaponCategory.SmallArms, Look = ItemLook.Pistol,
                    FireModes = Fdp.Toolkit.Tkb.Domain.FireModes.FireSemi,   // ⭐ CE-3512 (RW-8) — no manual safety, no auto
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_Pistol9mm) },
                turret: null, new(0.02f, 0f, 5f), report: PistolReport);
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_PickUpPistol, "Pistol (pick-up)", pickUp,
                new WeaponMount { WeaponType = "9mm_pistol", Ammunition = 45, Range = 50, Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.Pistol9mmPenetrationMm,
                    DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.Pistol9mmDamage, DispersionMils = 12f, MagazineSize = 15, ReloadSeconds = 2f,
                    MuzzleVelocity = 360f, FireOnMove = true, Category = WeaponCategory.SmallArms, Look = ItemLook.Pistol,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_Pistol9mm) },
                turret: null, new(0.02f, 0f, 5f), report: PistolReport);
            // ⭐ CE-3233 (B-11b, AW-12, §7.13 ST-8) — the EXPLOSIVE CHARGE: one man carries it (worn hidden), it lies where it is placed, or
            //   it rides a vehicle's cargo station; a CHARGE never fires — Charges.Detonate sets it off where it stands.
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_ExplosiveCharge, "Explosive charge",
                new WeaponSystemDto { Portable = WeaponPortability.OneMan, MountKinds = MountKinds.Ground | MountKinds.Carried | MountKinds.Cargo,
                                      Charge = true, CarrySpeedFactor = 0.9f, DeploySeconds = 0f, PackSeconds = 0f },
                new WeaponMount { WeaponType = "explosive_charge", Ammunition = 1, Category = WeaponCategory.Grenade,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_ExplosiveCharge) },
                turret: null, new(0.05f, 0f, 20f));
            // ⭐ CE-19037 — a sea drone's charge: 250 kg (the Magura V5 carries up to 320), only ever a boat's hold; nobody lifts it
            // ⭐ CE-13349 — the incendiary device: placed and fired exactly as the charge is (a Trigger, or the attack macros' Detonate)
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_IncendiaryDevice, "Incendiary device",
                new WeaponSystemDto { Portable = WeaponPortability.OneMan, MountKinds = MountKinds.Ground | MountKinds.Carried | MountKinds.Cargo,
                                      Charge = true, CarrySpeedFactor = 0.98f, DeploySeconds = 0f, PackSeconds = 0f },
                new WeaponMount { WeaponType = "explosive_charge", Ammunition = 1, Category = WeaponCategory.Grenade,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_IncendiaryDevice) },
                turret: null, new(0.02f, 0f, 5f));
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_SeaDroneCharge, "Sea drone charge",
                new WeaponSystemDto { Portable = WeaponPortability.Static, MountKinds = MountKinds.Cargo, Charge = true, DeploySeconds = 0f, PackSeconds = 0f },
                new WeaponMount { WeaponType = "explosive_charge", Ammunition = 1, Category = WeaponCategory.Grenade,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_SeaDroneCharge) },
                turret: null, new(0.3f, 0f, 250f));
            WeaponSystemType(builder, TkbEntityTypes.WeaponSystem_Zu23, "ZU-23-2", heavy with { DeploySeconds = 30f, PackSeconds = 20f, CarrySpeedFactor = 0.3f },
                new WeaponMount { WeaponType = "2A14_23mm", Ammunition = 100, Range = 2500, RateOfFire = 400,
                    DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.Zu23ApiLibraryName),
                    DispersionMils = 3f, MagazineSize = 50, ReloadSeconds = 10f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_23mmApi), MuzzleOffset = new System.Numerics.Vector3(1.8f, 0f, 0f),
                    Loadout = new() { (TkbEntityTypes.Munition_23mmApi, 50), (TkbEntityTypes.Munition_23mmHei, 50) } },   // one box each
                Pintle(-10f, 90f, 70f, 50f, 0.4f), new(1.0f, 3f, 120f), report: CannonReport);
        }

        /// <summary>
        /// ⭐⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — the LAYING turret of a mortar / towed gun: turret 0, all round (the crew shifts the
        /// baseplate or the trails), inside the mount's elevation window, at a crew's rates. It is what replicates the laid elevation
        /// and azimuth (<c>dtTurretPose</c>, W-9) — no field of its own. Starter rates: 30 °/s traverse, 15 °/s elevation — a
        /// full lay (180°, 0 → 85°) in ≈ 6 s, inside FM-4's 10 s lay time.
        /// </summary>
        private static TurretDto LayingTurret(float elevationMinDeg, float elevationMaxDeg, float pivotZ, float pivotX = 0f, float trunnionX = 0f, float trunnionZ = 0f)
            => new() { PivotX = pivotX, PivotZ = pivotZ, TrunnionX = trunnionX, TrunnionZ = trunnionZ, TraverseMinDeg = -180f, TraverseMaxDeg = 180f,
                       ElevationMinDeg = elevationMinDeg, ElevationMaxDeg = elevationMaxDeg,
                       TraverseRateDegPerSec = 30f, ElevationRateDegPerSec = 15f };

        /// <summary>⭐ ui handoff P2 — the mount is laid by turret 0 (<see cref="LayingTurret"/>).</summary>
        private static WeaponMount Laid(WeaponMount mount) { mount.TurretIndex = 0; return mount; }

        /// <summary>⭐ IF-1 (I8) — an INDIRECT mount: a point-firing gun whose round flies the fire solution's charge and arc. Its damage is
        /// the round's library pair (the warhead does the work); it stands to fire.</summary>
        private static WeaponMount IndirectMount(string name, long ammo, string libraryName, WeaponCategory category, IndirectArc arc,
            float minElevationDeg, float maxElevationDeg, int rounds, float rangeM, float dispersionMils, float reloadSeconds, float muzzleX = 0f)
            => new()
            {
                MuzzleOffset = new System.Numerics.Vector3(muzzleX, 0f, 0f),
                WeaponType = name, Ammunition = rounds, Range = rangeM, RateOfFire = 60f / reloadSeconds,
                DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(libraryName), DispersionMils = dispersionMils,
                AimSeconds = 2f, MagazineSize = 1, ReloadSeconds = reloadSeconds, FireOnMove = false,
                AmmoTkb = (Fdp.Core.TkbTypeId)(ammo), Category = category, Arc = arc, MinElevationDeg = minElevationDeg, MaxElevationDeg = maxElevationDeg,
            };

        /// <summary>
        /// ⭐⭐ IF-1 (I8, IF-G, FM-1) — the 155 mm SELF-PROPELLED HOWITZER (M109 class): a tracked vehicle with a turret (all round, −3…+75°), a
        /// brain (a Strike to it resolves to <c>SelfPropelledArtilleryStrike</c>, the behaviour lane's), and a preset crew (W-I: driver,
        /// gunner, commander, two loaders). Class SelfPropelledArtillery 1.1.*.4. Public figures, rounded.
        /// </summary>
        /// <summary>⭐ The HMMWV (M1025-class, an M2 in its roof ring), ONE definition for both variants (2026-10-31, user: "HMMWV (M2, crewed)" /
        /// "HMMWV (M2, no crew)"): <paramref name="crewed"/> = its gunner seat starts with a rifleman at the M2, else it starts empty.</summary>
        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-2, RS-1 / RV-2 / RV-6 / RV-15 / RV-17; docs/designs/air-attack/DESIGN_Radar_SAM.md) — the RADAR SAM vehicle: a
        /// 6×6 truck (an SA-8 class, rounded) carrying a search-and-track radar on its mast and four ready missiles on its turret-0 launcher
        /// (the canisters elevate with it, 0–85°; no reload). The radar's eye IS the vehicle's sight height (the mast — L-4): its eyes, its
        /// radar and its launcher share it. The launcher fires a salvo of two, 2 s apart (<c>RoundsInFlight</c> / <c>SalvoIntervalS</c>);
        /// the lock is the aim time. Unarmoured-ish (splinter protection). Starter values — lane decisions L-7…L-10.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> (MC-1, MC-2, PF-1; docs/designs/vehicle-tactics/DESIGN_Motorcycle.md §2 / §2a) — the MOTORCYCLE: a ~200 kg trail bike,
        /// ~28 m/s on a road, slowed off it by its OWN factors (open 0.6 · scrub 0.45 · forest 0.3 — MC-2; a wood is open to its route at that
        /// factor, MC-2a). Seat 0 the RIDER (Driver: keeps CanShoot, holds fire on the move — PF-4); seat 1 the PILLION, a FIRING seat whose arc is
        /// both sides and the rear — never forward across the rider (PF-1: 30°…330° measured from the bike's nose, wrapping through the rear). Both
        /// exposed. No faction: the side comes from the scenario. SUMO drives it as a <c>motorcycle</c> with weight 0 (never spawned by SUMO; OUR
        /// bike handed to traffic drives as itself, MV-10). Starter values — lane decisions.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13067</c> (📄 docs/designs/modern-front/DESIGN_Combat_Ugv.md §4, §8 UG-1 / UG-2 / UG-12; R-4419, R-4421) — the two COMBAT ROBOTS on ONE body: ~1.5 × 1.0 × 0.8 m,
        /// skid-steer tracks, ~11.5 km/h, fragment armour, a camera at 0.7 m, an electric drive heard ~100 m. The GUN robot carries <see cref="TkbEntityTypes.WeaponSystem_UgvMg"/> in
        /// its ring station, worked by its OWN brain (<c>RemoteOperated</c>, <c>OperatesItself</c> — the CE-8333 self-operated station mount: no crew seat, no hidden gunner); the
        /// KAMIKAZE robot an explosive charge in its cargo station (the car bomb's pair: <c>RamTarget</c> + <c>DetonateCharge</c>). Both have a brain (their plays are behaviors').
        /// ⏭ The remote control, link, failsafe, battery and jamming are the drone's, widened by CE-13068. ⚠ Design values from the design's sources, to tune.
        /// </summary>
        private static void Ugv(NedTkbBuilder builder, long type, string name, bool gun)
        {
            var station = gun
                ? new SeatDto
                {
                    Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Pintle, Exposed = true,
                    X = 0f, Z = 0.8f, StartWith = TkbEntityTypes.WeaponSystem_UgvMg,
                    StartTask = Hrot.Map.Definitions.Behavior.BehaviorNames.RemoteOperated, OperatesItself = true,   // ⭐ UG-2 — its own brain works it
                }
                : new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Cargo, Stowed = true, Concealed = true, Exposed = false,
                                StartWith = TkbEntityTypes.WeaponSystem_ExplosiveCharge };   // ⭐ UG-12 — the charge rides its cargo station, as a car bomb's
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.SymbolCode = "SFGPUCUG-------"; v.ColorHex = "#4B5320"; v.Scale = 0.5f; v.ShowLabel = true; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 700; p.Length = 1.5f; p.Width = 1.0f; p.Height = 0.8f;
                    p.MaxSpeed = 3.2f; p.MaxSpeedRev = 2f; p.Acceleration = 1.5f; p.TurnRate = 90f;   // ~11.5 km/h, turns on the spot
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 6; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;   // fragment protection: a rifle round goes through only close, a fragment does not
                    c.MaxHealth = 200;
                    c.BlastSusceptibility = 0.7f;
                    c.MobilityKillBelowFraction = 0.6f;
                    c.EyeHeight = 0.7f;      // its camera mast
                    c.SensorRange = 800;
                })
                .WithCarrier(type, new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed, Seats = { station } })
                .WithSignatures(type, Heard(100f, SoundSourceClass.TrackedEngine))   // an electric drive: quiet
                .WithFaction(type, 1)
                .WithBehavior(type)
                // ⭐ CE-13068 (UG-4) — driven by radio from its cell, as a drone from its post: the same link rule, failsafe and jammer (⚠ design values)
                .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 3000f, FailsafeSeconds = 5f })
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        private static void Motorcycle(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Motorcycle;
            builder
                .DefineVehicle(type, "Motorcycle")
                .WithVisual(type, v => { v.IconName = "_motorcycle"; v.SymbolCode = "SHGPEVC--------"; v.ColorHex = "#5C5C5C"; v.Scale = 0.6f; })   // ⭐ ui (CE-4621): IconName = its own picker glyph (assets/icons/_motorcycle)
                .WithPhysics(type, p =>
                {
                    p.Mass = 200; p.Length = 2.1f; p.Width = 0.8f; p.Height = 1.2f;
                    p.MaxSpeed = 28f; p.MaxSpeedRev = 2f; p.Acceleration = 4.5f; p.TurnRate = 60f;
                    p.Mobility = TerrainMobility.Wheeled;
                    p.Preset = CarKinem.Core.VehicleClass.PersonalCar;   // nimble: a car's steering, not the Wheeled ⇒ Truck preset
                    p.OffRoadOpen = 0.6f; p.OffRoadScrub = 0.45f; p.OffRoadForest = 0.3f;   // ⭐ MC-2
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 0; c.ArmorSide = 0; c.ArmorRear = 0; c.ArmorTop = 0;
                    c.MaxHealth = 80;
                    c.BlastSusceptibility = 1f;   // nothing between the riders and a burst
                    c.MobilityKillBelowFraction = 0.6f;
                    c.EyeHeight = 1.6f;   // a seated rider's eye
                    c.SensorRange = 1500;
                })
                .WithCarrier(type, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,   // both men sit in the open: seen and hit
                    Seats =
                    {
                        // ⭐ PF-4 — the rider: a firing seat (front and sides) that fires only while the bike is STOPPED — he drives
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, Exposed = true,
                                      X = 0.1f, Z = 0.75f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Ride,   // ⭐ ui (CE-4621 U-2): astride, the 3-D map's figure
                                      TraverseMinDeg = -120f, TraverseMaxDeg = 120f, FiresStoppedOnly = true },
                        // ⭐ PF-1 — the pillion: a passenger seat with a traverse arc ⇒ a FIRING seat (his own weapon, inside the arc)
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, Exposed = true,
                                      X = -0.45f, Z = 0.85f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Ride,
                                      TraverseMinDeg = 30f, TraverseMaxDeg = 330f },
                        // ⭐ CE-4621 IM-2 (feature scenario ua-moto-parked-bomb, R-3088) — the PANNIER: one cargo station, stowed and concealed,
                        //   appended after the seats as the car's boot (CE-3233 ST-9). ⛔ Without it a ParkedBomb's "cargo charge" could not ride the
                        //   bike at all — the play's rail placed the charge by hand, so no rail saw the gap; the scenario did.
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Cargo, Stowed = true, Concealed = true, Exposed = false },
                    },
                })
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto
                {
                    MovingAudibleRange = 150f, MovingClass = SoundSourceClass.WheeledEngine,
                } })
                .WithTraffic(type, new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = "motorcycle", Weight = 0f })   // ⭐ MV-10
                .WithBehavior(type)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // 1.1.*.80.1 SISO Motorcycle
        }

        private static void RadarSam(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.AirDefence_RadarSam;
            builder
                .DefineVehicle(type, "Radar SAM vehicle")
                .WithVisual(type, v =>
                {
                    v.SymbolCode = "SHGPUCDM-------";   // 2525B ground unit · combat · air defence · missile
                    v.ColorHex = "#5A5E3A";
                    v.Scale = 1.0f;
                    v.ShowLabel = true;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 17_500;
                    p.Length = 9.1f;
                    p.Width = 2.8f;
                    p.Height = 4.2f;
                    p.MaxSpeed = 16.0f;
                    p.Acceleration = 1.5f;
                    p.TurnRate = 15.0f;
                    p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 20; c.ArmorSide = 10; c.ArmorRear = 10; c.ArmorTop = 5;
                    c.MaxHealth = 400;
                    c.BlastSusceptibility = 0.3f;
                    c.EyeHeight = RadarSamMastM;   // ⭐ RV-17 / L-4 — the radar's eye on the mast
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "RadarSam_Launcher", Ammunition = 4, Range = 8000, RateOfFire = 30,
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.RadarSamLibraryName),
                        AimSeconds = 2f,   // the lock (M4: "the lock IS the aim time")
                        FireOnMove = false,
                        MuzzleVelocity = 800f,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_RadarSamMissile),
                        Category = WeaponCategory.Sam, TurretIndex = 0,
                        RoundsInFlight = 2, SalvoIntervalS = 2f,   // ⭐ RV-2 — a salvo of two, 2 s apart
                        // ⭐ CE-4618 (ui, cross-lane): the canister's MOUTH — hinge (−1.1) + 2.8 m, so the missile and its flash leave where the launcher ends (was 1.0 m: mid-launcher)
                        MuzzleOffset = new System.Numerics.Vector3(2.8f, 0f, 0.3f),
                    });
                    c.SensorRange = 3000;
                    c.RadarRange = 8000;   // ⭐ RS-2 — against the 10 m² reference (RadarPerception)
                })
                .WithTurrets(type, new TurretDto { PivotX = -1.5f, PivotZ = 2.6f, TrunnionX = 0.4f,
                    ElevationMinDeg = 0f, ElevationMaxDeg = 85f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 40f })
                .WithFaction(type, 2)
                .WithBehavior(type, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)   // ⭐ CE-8318 — the radar SAM engages aircraft by default
                .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine, LauncherReport))
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>⭐ <c>CE-4617</c> (RV-17) — the radar SAM's mast: its radar's (and so its sight's) height above the ground, m.</summary>
        public const float RadarSamMastM = 6f;

        private static void Hmmwv(NedTkbBuilder builder, long type, string name, bool crewed, bool observer = false, bool rws = false, bool cabin = false, bool cabinRws = false)
        {
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v =>
                {
                    v.IconName = "hmmwv";   // CE-1017 S0
                    v.SymbolCode = "SFGPUUS--------";
                    v.ModelPath = "models/hmmwv.obj";
                    v.ColorHex = "#3E5641";
                    v.Scale = 0.9f;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 2_400;
                    p.Length = 4.57f;
                    p.Width = 2.16f;
                    p.Height = 1.83f;
                    p.MaxSpeed = 25.0f;
                    p.Acceleration = 4.0f;
                    p.TurnRate = 30.0f;
                    p.Mobility = TerrainMobility.Wheeled;
                })
                // ⭐ BR-15 (Urban Battle §4 ⑧) — a LIGHT vehicle that can be hit and killed: the M998's thin aluminium body (a rifle round's
                //   pen 5 against its 5 mm sides scales the hit by half, ArmorModel), health one RPG (400) takes, most of a burst's blast
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 6; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                    c.MaxHealth = 350;
                    c.BlastSusceptibility = 0.9f;   // ⭐ R-2019 D-M2 (AE3) — near a soft skin: a near burst wrecks it
                    c.MobilityKillBelowFraction = 0.6f;
                    c.EyeHeight = 2.3f;   // the gunner in the roof ring
                    c.SensorRange = 2000;
                })
                .WithFaction(type, 1)
                .WithCarrier(type, cabinRws ? CabinRwsSeats(HmmwvSeats(crewed, TkbEntityTypes.WeaponSystem_RwsMg)) : cabin ? CabinSeats(HmmwvSeats(crewed, ringWeapon: 0L)) : rws ? RwsSeats(HmmwvSeats(crewed, TkbEntityTypes.WeaponSystem_RwsMg)) : observer ? ObserverSeats(HmmwvSeats(crewed)) : HmmwvSeats(crewed))   // ⭐ CE-2151 three passengers; ⭐ ui P1 + the roof ring; ⭐ 2026-10-31 a driver seat a player can take
                .WithBehavior(type, cabin || cabinRws ? Hrot.Map.Definitions.Behavior.BehaviorNames.CabinVehicle : crewed && !rws ? Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop : null)   // ⭐ CE-4748 — a cabin vehicle drives from its driver device   // SD-S4c: a remote weapon station is the trainee's, not the vehicle SOP's;  ⭐ CE-8318 — the crewed HMMWV (its roof M2 manned) fights by default
                .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))   // ⭐ CE-3281 — its M2 reports as its own weapon system
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // CE-1017 S0: 6 = small wheeled utility vehicle (SISO-REF-010); 3 read "armored utility vehicle"
        }

        private static void DefineSelfPropelledHowitzer(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Sph_M109;
            builder
                .DefineVehicle(type, "M109 155 mm self-propelled howitzer")
                .WithVisual(type, v => { v.SymbolCode = "SFGPUCFHE------"; v.ColorHex = "#5A5F52"; v.Scale = 1.2f; v.ShowLabel = true; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 27_500; p.Length = 6.19f; p.Width = 3.15f; p.Height = 3.25f;
                    p.MaxSpeed = 15f; p.MaxSpeedRev = 5f; p.Acceleration = 1.5f; p.TurnRate = 20f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 30; c.ArmorSide = 25; c.ArmorRear = 20; c.ArmorTop = 20;
                    c.MaxHealth = 1200;
                    c.BlastSusceptibility = 0.25f;   // ⭐ R-2019 D-M2 (AE3) — aluminium hull, 25 mm sides
                    c.EyeHeight = 2.8f;
                    c.SensorRange = 2000;
                    var gun = IndirectMount("155mm_M284", TkbEntityTypes.Munition_155mmHowitzerHe, Hrot.Core.Tkb.MunitionTkbCatalog.Howitzer155HeName,
                                            WeaponCategory.Howitzer, IndirectArc.Both, -3f, 75f, rounds: 39, rangeM: 18100f, dispersionMils: 3f, reloadSeconds: 10f);
                    gun.TurretIndex = 0;
                    gun.MuzzleOffset = new System.Numerics.Vector3(6.0f, 0f, 0f);
                    c.Weapons.Add(gun);
                })
                .WithTurrets(type, new TurretDto
                {
                    PivotX = -0.5f, PivotZ = 2.6f, TrunnionX = 0.8f,
                    TraverseMinDeg = -180f, TraverseMaxDeg = 180f, ElevationMinDeg = -3f, ElevationMaxDeg = 75f,
                    TraverseRateDegPerSec = 10f, ElevationRateDegPerSec = 5f,
                })
                .WithCarrier(type, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, StartWith = TkbEntityTypes.Infantry_Rifleman },
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = TkbEntityTypes.Infantry_Rifleman },
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Commander, StartWith = TkbEntityTypes.Infantry_Officer },
                        new SeatDto { StartWith = TkbEntityTypes.Infantry_Rifleman },   // the loaders
                        new SeatDto { StartWith = TkbEntityTypes.Infantry_Rifleman },
                    },
                })
                // ⭐ BR-14 — its gun is the hull's own mount (the round names the vehicle), so the report sits on the vehicle; and its tracks
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto
                {
                    MovingAudibleRange = TrackedEngineRange, MovingClass = SoundSourceClass.TrackedEngine,
                    FiringAudibleRange = Howitzer155Report.Range, FiringClass = Howitzer155Report.Class,
                    DetonationAudibleRange = Howitzer155Report.Burst,   // ⭐ CE-3278
                    Family = Howitzer155Report.Family,                  // ⭐ CE-3283
                    MovingBand = SoundBand.Mid, FiringBand = SoundBand.Low, DetonationBand = SoundBand.Low,   // ⭐ CE-3285
                } })
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6006</c> (showcase world, DESIGN_City_Battle_Showcase §6 <c>Bulldozer</c> / D-6; 🔒 user, 2026-11-13: <i>"no need to look armored,
        /// just it should stand some shots as armored one would"</i>) — the BULLDOZER: a D9-class engineering dozer, tracked, NO weapon. Its brain
        /// (ClearObstacle, B's CE-7012) is the behaviours lane's; this is the TYPE. Class <c>Bulldozer</c> 1.1.*.9.1 (a large tracked utility
        /// vehicle). The crew stays abstract, as the tanks' (R-2009 B5).
        /// <para>🛡 ARMOUR (📐 <c>ArmorModel</c>, <c>P = clamp((pen / armour − 0.8) / 0.4, 0, 1)</c>): 40 mm on the sides and rear, 50 on the front, 35 on
        /// the roof — a steel cab and appliqué kit, ⛔ not a tank's. A rifle round (pen 5) and a 7.62 (pen ≤ 8) are 0 % at any face, the 12.7 AP (pen 25)
        /// too (25/35 = 0.71 &lt; 0.8); the RPG-7 (pen 300 ≥ 1.2 × 50) is 100 % at every face. Health 1000: an RPG hit does 400 (its stated
        /// <c>DamagePerHit</c>), so the third kills (3 × 400 ≥ 1000) and two do not (800), while <c>BlastSusceptibility</c> 0.1 keeps the
        /// burst's blast on the hull from moving that arithmetic. The profile is the light-armour idea (the APC's, the pickup's) tuned by
        /// parameters — no new armour mechanism.</para>
        /// </summary>
        private static void DefineBulldozer(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Engineer_Bulldozer;
            builder
                .DefineVehicle(type, "Bulldozer (D9-class)")
                .WithVisual(type, v =>
                {
                    v.SymbolCode = "SFGPEVEE-------";   // 2525B ground equipment · vehicle · engineer · earthmover
                    v.ColorHex = "#E3B01C";             // construction yellow
                    v.Scale = 1.2f;
                    v.ShowLabel = true;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 49_000;   // a D9 (about 49 t)
                    p.Length = 8.0f;   // with the blade
                    p.Width = 4.3f;    // the blade's
                    p.Height = 4.0f;   // the cab's ROPS
                    p.MaxSpeed = 4.5f; p.MaxSpeedRev = 4.5f; p.Acceleration = 1.0f; p.TurnRate = 25f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 50; c.ArmorSide = 40; c.ArmorRear = 40; c.ArmorTop = 35;
                    c.MaxHealth = 1000;
                    c.BlastSusceptibility = 0.1f;
                    c.EyeHeight = 3.2f;   // the operator in the cab
                    c.SensorRange = 500;
                })
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithSignatures(type, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine))
                // ⭐ R-1067 — SISO Armored Bulldozer D9R 1.1.225.3.22 (EntityClassTable "Bulldozer"; was HROT 1.1.*.9.1)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4624</c> (minefields MS-T4, DESIGN_Minefields.md MF-9, §3a) — the MINE-CLEARING VEHICLE, TKB 116: an engineering tank (a heavier tracked utility vehicle than the dozer — a plough, a flail and a line-charge
        /// launcher are hung on it), NO weapon. Class <c>MineClearer</c> 1.1.*.9.2 (beside the dozer's 1.1.*.9.1). The brain (<c>ClearLane</c>, behaviors' MS-B3) adds and drives its
        /// <see cref="Fdp.Toolkit.Terrain.MineClearing"/> marker exactly as the dozer's brain adds <c>BladeCut</c> (the type carries none until its first order); the MUSCLE (<c>MineTriggerSystem</c>) clears. The kit (plough / flail
        /// / launcher meshes, the loop sound) is ui's MS-U4.
        /// <para>🛡 Heavier than the dozer (58 t against 49 t): 70 mm front, 50 sides and rear, 40 roof, health 1500; blast susceptibility 0.1 so a mine's burst under the hull stays survivable (the AT mine's 250 damage ×
        /// 6 hits, not 1). Starter numbers — the engine decides nothing by them but the "heavier than the dozer" order and the armour law.</para>
        /// </summary>
        /// <summary>⭐ CE-3486 (flame FL-2, F-6/F-11) — the M67 FLAME TANK: an M48 hull and turret whose gun is a FLAMETHROWER (mount 0, its fuel as rounds:
        /// 10 a second, ~60 s of flame), the coax kept for what the flame may not reach (or the ROE forbids — the weapon choice then takes it), and
        /// the smoke dischargers. Armour of the M48 (a heavy hull never catches fire from a flame: side ≥ ArmorModel.SoftSkinArmourMm).</summary>
        private static void DefineFlameTank(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Tank_FlameM67;
            builder
                .DefineVehicle(type, "M67 flame tank")
                .WithVisual(type, v =>
                {
                    v.SymbolCode = "SFGPUCIZ-------";
                    v.ColorHex = "#4A5A2E";
                    v.Scale = 1.1f;
                    v.ShowLabel = true;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 48_000;
                    p.Length = 6.9f;
                    p.Width = 3.6f;
                    p.Height = 3.1f;
                    p.MaxSpeed = 13.0f; p.MaxSpeedRev = 6.0f; p.Acceleration = 1.8f; p.TurnRate = 18f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 120; c.ArmorSide = 76; c.ArmorRear = 50; c.ArmorTop = 40; c.ArmorBottom = 25;
                    c.MaxHealth = 2000;
                    c.BlastSusceptibility = 0.05f;
                    c.EyeHeight = 2.6f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "M7-6_flamethrower", Category = WeaponCategory.Flamethrower, TurretIndex = 0,
                        Ammunition = 600, MagazineSize = 600, RateOfFire = 600, Range = Hrot.Core.Tkb.MunitionTkbCatalog.TankFlameReachM, MuzzleVelocity = 40f,
                        MuzzleOffset = new System.Numerics.Vector3(2.4f, 0f, 0f),
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TankFlameFuel),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 2));
                    c.SensorRange = 2000;
                })
                .WithTurrets(type, new TurretDto { PivotX = -0.3f, PivotZ = 2.0f, TrunnionX = 1.2f,
                    ElevationMinDeg = -9f, ElevationMaxDeg = 20f, TraverseRateDegPerSec = 24f, ElevationRateDegPerSec = 8f })
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithSignatures(type, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, FlameRoarReport))
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        /// <summary>⭐ <c>CE-4693</c> (Bridge Laying §12d, Q-6) — the assault bridge's figures (the M104 Wolverine): a 26 m bridge over a 24 m gap, 4 m wide, MLC 70
        /// (man.fas.org/dod-101/sys/land/wolverine.htm; en.wikipedia.org/wiki/M104_Wolverine); launched in ≤ 5 min, recovered in ≤ 10 min (slashgear.com — ONE source).</summary>
        public const string AssaultBridgeSource = "M104 Wolverine: 26 m bridge for a 24 m gap, 4 m wide, MLC 70 (man.fas.org/dod-101/sys/land/wolverine.htm; en.wikipedia.org/wiki/M104_Wolverine); launch <= 5 min, recovery <= 10 min (slashgear.com/1600839/army-m104-wolverine-bridgelayer, one source)";
        /// <summary>⭐ <c>CE-4693</c> — the floating bridge: an Improved Ribbon Bridge bay is 6.9 m (22 ft 8.5 in) and unfolds to 8.1 m (militarymachine.com/improved-ribbon-bridge, an
        /// enthusiast source); ⚠ the 4.5 m roadway, the 100 m longest gap and the 20-minute build / recover are ESTIMATES — no open source was found.</summary>
        public const string FloatingBridgeSource = "Improved Ribbon Bridge: bay 6.9 m, unfolded 8.1 m (militarymachine.com/improved-ribbon-bridge); ESTIMATE: roadway 4.5 m, longest gap 100 m, build / recover 20 min (no open source found)";

        private static void DefineBridgeLayers(NedTkbBuilder builder)
        {
            // the assault bridge layer: an M1-chassis launcher carrying ONE 26 m span (the Wolverine)
            const long assault = TkbEntityTypes.Engineer_AssaultBridgeLayer;
            builder
                .DefineVehicle(assault, "Assault Bridge Layer")
                .WithVisual(assault, v => { v.SymbolCode = "SFGPEVEB-------"; v.ColorHex = "#6B6B3A"; v.Scale = 1.2f; v.ShowLabel = true; })   // 2525B ground equipment · vehicle · engineer · bridge
                .WithPhysics(assault, p =>
                {
                    p.Mass = 68_700;   // with the bridge (deagel.com)
                    p.Length = 13.4f;  // the folded span on the hull
                    p.Width = 4.0f;
                    p.Height = 4.0f;
                    p.MaxSpeed = 18.0f; p.MaxSpeedRev = 6.0f; p.Acceleration = 1.5f; p.TurnRate = 25f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(assault, c => { c.ArmorFront = 400; c.ArmorSide = 60; c.ArmorRear = 40; c.ArmorTop = 30; c.MaxHealth = 2500; c.BlastSusceptibility = 0.1f; c.EyeHeight = 3.0f; c.SensorRange = 500; })
                .WithFaction(assault, 1)
                .WithBehavior(assault)
                .WithSignatures(assault, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine))
                .WithBridgeLayer(assault, new Fdp.Toolkit.Tkb.Domain.BridgeLayerDto
                {
                    BridgeType = TkbEntityTypes.Obstacle_AssaultBridge, Carried = 1, SpanMaxM = 24f, BuildSeconds = 300f, RecoverSeconds = 600f, Source = AssaultBridgeSource,
                })
                // ⭐ R-1067 — SISO M1 AVLB 1.1.225.3.4.1 (EntityClassTable "AssaultBridgeLayer"; was HROT 1.1.*.9.3)
                .WithDisType(assault, Hrot.Core.Tkb.BuiltInDisTypes.Of(assault));

            // the floating-bridge engineer: a wheeled transporter laying a floating span as long as its river (BL-S4)
            const long floating = TkbEntityTypes.Engineer_FloatingBridge;
            builder
                .DefineVehicle(floating, "Floating Bridge Engineer")
                .WithVisual(floating, v => { v.SymbolCode = "SFGPEVEB-------"; v.ColorHex = "#5E6B3A"; v.Scale = 1.1f; v.ShowLabel = true; })
                .WithPhysics(floating, p =>
                {
                    p.Mass = 30_000;
                    p.Length = 11.0f; p.Width = 2.6f; p.Height = 3.5f;
                    p.MaxSpeed = 22.0f; p.MaxSpeedRev = 4.0f; p.Acceleration = 1.2f; p.TurnRate = 30f;
                    p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(floating, c => { c.ArmorFront = 10; c.ArmorSide = 8; c.ArmorRear = 8; c.ArmorTop = 5; c.MaxHealth = 600; c.BlastSusceptibility = 0.4f; c.EyeHeight = 2.6f; c.SensorRange = 400; })
                .WithFaction(floating, 1)
                .WithBehavior(floating)
                .WithSignatures(floating, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine))
                .WithBridgeLayer(floating, new Fdp.Toolkit.Tkb.Domain.BridgeLayerDto
                {
                    BridgeType = TkbEntityTypes.Obstacle_FloatingBridge, Carried = 1, SpanMaxM = 100f, BuildSeconds = 1200f, RecoverSeconds = 1200f, Source = FloatingBridgeSource,
                })
                // ⭐ R-1067 — HROT large wheeled utility · 200 = the floating-bridge engineer (EntityClassTable "FloatingBridgeEngineer"; was 7.1)
                .WithDisType(floating, Hrot.Core.Tkb.BuiltInDisTypes.Of(floating));
        }

        private static void DefineMineClearer(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Engineer_MineClearer;
            builder
                .DefineVehicle(type, "Mine Clearer (engineer tank)")
                .WithVisual(type, v =>
                {
                    v.SymbolCode = "SFGPEVEM-------";   // 2525B ground equipment · vehicle · engineer · mine clearing
                    v.ColorHex = "#8C7A3A";             // dull olive
                    v.Scale = 1.2f;
                    v.ShowLabel = true;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 58_000;
                    p.Length = 9.0f;   // with the plough / flail boom
                    p.Width = 4.4f;
                    p.Height = 3.2f;
                    p.MaxSpeed = 9.0f; p.MaxSpeedRev = 4.5f; p.Acceleration = 1.0f; p.TurnRate = 25f;   // it drives the lane at the tool's pace (the brain), not at this
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 70; c.ArmorSide = 50; c.ArmorRear = 50; c.ArmorTop = 40;
                    c.MaxHealth = 1500;
                    c.BlastSusceptibility = 0.1f;
                    c.EyeHeight = 2.8f;
                    c.SensorRange = 500;
                })
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithSignatures(type, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine))
                // ⭐ R-1067 — SISO M1150 Assault Breacher Vehicle 1.1.225.3.31 (EntityClassTable "MineClearer"; was HROT 1.1.*.9.2)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
        }

        public static void RegisterAll(TkbDatabase tkbDb)
        {
            var builder = new NedTkbBuilder(tkbDb);
            
            // M1 Abrams
            builder
                .DefineVehicle(TkbEntityTypes.Tank_M1Abrams, "M1 Abrams")
                .WithVisual(TkbEntityTypes.Tank_M1Abrams, v =>
                {
                    v.IconName = "m1_abrams";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCIZ-------";
                    v.ModelPath = "models/m1_abrams.obj";
                    v.ColorHex = "#2E4057";
                    v.Scale = 1.2f;
                    v.ShowLabel = true;
                })
                .WithPhysics(TkbEntityTypes.Tank_M1Abrams, p =>
                {
                    p.Mass = 61_000; // kg
                    p.Length = 7.93f;
                    p.Width = 3.66f;
                    p.Height = 2.44f;
                    p.MaxSpeed = 20.0f; // m/s
                    p.MaxSpeedRev = 12.0f; // m/s
                    p.Acceleration = 2.5f;
                    p.TurnRate = 15.0f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Tank_M1Abrams, c =>
                {
                    c.ArmorFront = 600; // mm RHA
                    c.ArmorSide = 350;
                    c.ArmorRear = 200;
                    // ⭐ M6 (DESIGN_Armour_Hit_Model §2, D-F) — the roof, the composite front against a shaped charge, and the health
                    //   STATED (the value front × 5 gave it, so no fight moves on that number)
                    c.ArmorTop = 60; c.ArmorFrontCe = 900; c.ArmorSideCe = 450;
                    c.ArmorBottom = 50;   // ⭐ CE-4624 (MR-10) — the belly plate: an anti-tank mine's burst (120 mm) gets through it (behaviors' mf-at-vs-vehicle finding)
                    c.MaxHealth = 3000;
                    c.BlastSusceptibility = 0f;   // ⭐ R-2019 D-M2 (AE3) — an MBT shrugs off blast; its fragments and direct hits still count
                    c.EyeHeight = 2.5f;   // ⭐ M5 — the gunner's sight / the commander's hatch
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "120mm_M256",
                        Ammunition = 42,
                        Range = 3000,
                        RateOfFire = 6,
                        Penetration = 650,     // CE-3071 — mm RHA (design §9 calibration)
                        DamagePerHit = 1200,
                        Category = WeaponCategory.TankGun, TurretIndex = 0,   // ⭐ WL-1
                        AimSeconds = 3.5f,   // ⭐ R-2086 (B, amended 2026-11-10: 2.5 → 3.5 s, a real first-round time) — a tank gun's lay, declared (was the engine's 0.8 s fallback)
                        DispersionMils = 0.3f,   // ⭐ R-2086 (2026-11-10, an estimate) — a stabilised tank gun's spread (was 0: every round exact)
                        MuzzleOffset = new System.Numerics.Vector3(5.3f, 0f, 0f),   // ⭐ E4 — the 120 mm L/44 barrel from its trunnion
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_120mmApfsds),   // ⭐ LR-1 (R-271)
                        // ⭐ M5 (DESIGN_Missiles_And_Ammo §2) — the 42 rounds as a loadout the weapon brain picks from: APFSDS for armour,
                        //   HEAT-MP, HE-FRAG for men and soft targets
                        Loadout = TankLoadout(TkbEntityTypes.Munition_120mmApfsds, 20, 10, 12),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));   // ⭐ M5 — the coaxial M240
                    c.Weapons.Add(SmokeDischargers(tubes: 12, salvos: 2));   // ⭐ CE-4670 (VA-S5) — the two M250 banks, fired together
                    c.SensorRange = 8000;
                    // ⛔ CE-2349 — NO thermal sight here yet (WITHDRAWN `2026-10-22`): carried, it changed ua-hill-attack (A/B: 4 tanks on the
                    //   slope at once vs 2 without) while seeing nothing — no template has a heat signature. Re-add with the signatures slice.
                })
                // ⭐ WL-1 (DESIGN_Weapon_Layers W-9) — the turret: pivot aft of centre, −10…+20° gun, 40°/s traverse.
                .WithTurrets(TkbEntityTypes.Tank_M1Abrams, new TurretDto { PivotX = -0.55f, PivotZ = 1.9f, TrunnionX = 1.65f,
                    ElevationMinDeg = -10f, ElevationMaxDeg = 20f, TraverseRateDegPerSec = 40f, ElevationRateDegPerSec = 10f })
                .WithFaction(TkbEntityTypes.Tank_M1Abrams, 1)
                .WithBehavior(TkbEntityTypes.Tank_M1Abrams, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)   // ⭐ CE-8318 — an armed vehicle with no SOP authored fights by default (village-street-fight: the M1 and the T-72 never fired)
                .WithSignatures(TkbEntityTypes.Tank_M1Abrams, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, TankGunReport))   // ⭐ CE-3281
                .WithDisType(TkbEntityTypes.Tank_M1Abrams, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tank_M1Abrams));
            
            // Bradley IFV
            builder
                .DefineVehicle(TkbEntityTypes.IFV_Bradley, "M2 Bradley IFV")
                .WithVisual(TkbEntityTypes.IFV_Bradley, v =>
                {
                    v.IconName = "m2_bradley";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCI--------";
                    v.ModelPath = "models/bradley.obj";
                    v.ColorHex = "#2E4057";
                    v.Scale = 1.0f;
                })
                .WithPhysics(TkbEntityTypes.IFV_Bradley, p =>
                {
                    p.Mass = 27_000;
                    p.Length = 6.55f;
                    p.Width = 3.6f;
                    p.Height = 2.98f;
                    p.MaxSpeed = 18.0f;
                    p.Acceleration = 3.0f;
                    p.TurnRate = 20.0f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.IFV_Bradley, c =>
                {
                    c.ArmorFront = 100;
                    c.ArmorSide = 60;
                    c.ArmorRear = 40;
                    // ⭐ M6 — aluminium + spaced steel: the roof, the spaced front against a shaped charge, the health as before (100 × 5)
                    c.ArmorTop = 30; c.ArmorFrontCe = 150; c.ArmorSideCe = 80;
                    c.ArmorBottom = 25;   // ⭐ CE-4624 (MR-10) — the belly
                    c.MaxHealth = 500;
                    c.BlastSusceptibility = 0.1f;   // ⭐ R-2019 D-M2 (AE3) — IFV: blast damages optics and running gear only
                    c.EyeHeight = 2.7f;   // ⭐ M5
                    c.Weapons.Add(new WeaponMount { WeaponType = "25mm_M242", Ammunition = 300, Range = 2500, RateOfFire = 200, Penetration = 60, DamagePerHit = 60,
                        DispersionMils = 0.5f,   // ⭐ R-2086 (2026-11-10, an estimate) — the 25 mm's spread (was 0). ⛔ No declared aim: a 1.0 s lay broke ua-rpg-window's IFV reply (measured), and at 1 mil the weapon choice spent a TOW on a man (ua-weapon-choice)
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_25mmApdsT),   // ⭐ LR-1
                        Category = WeaponCategory.Autocannon, TurretIndex = 0,   // ⭐ WL-1 — the 25 mm and the TOW share one turret
                        MuzzleOffset = new System.Numerics.Vector3(2.6f, 0f, 0f) });   // ⭐ E4

                    c.Weapons.Add(new WeaponMount { WeaponType = "TOW_ATGM", Ammunition = 7, Range = 3750, RateOfFire = 2, Penetration = 800, DamagePerHit = 2000,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TowMissile),   // ⭐ LR-1
                        AimSeconds = 1.5f,   // ⭐ M5 (§5) — the gunner's lay before the launch; the TOW then flies command-guided (MissileDto)
                        Category = WeaponCategory.Atgm, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(0.4f, 1.0f, 0.35f) });   // ⭐ E4 — the launcher on the turret's left
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 2));   // ⭐ CE-4670 (VA-S5) — the two M257 banks
                    c.SensorRange = 5000;
                    // ⛔ CE-2349 — NO thermal sight here yet (WITHDRAWN `2026-10-22`): carried, it changed ua-hill-attack (A/B: 4 tanks on the
                    //   slope at once vs 2 without) while seeing nothing — no template has a heat signature. Re-add with the signatures slice.
                })
                .WithTurrets(TkbEntityTypes.IFV_Bradley, new TurretDto { PivotX = -0.33f, PivotZ = 2.3f, TrunnionX = 0.65f,
                    ElevationMinDeg = -10f, ElevationMaxDeg = 60f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 30f })
                .WithFaction(TkbEntityTypes.IFV_Bradley, 1)
                .WithCarrier(TkbEntityTypes.IFV_Bradley, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(6))   // ⭐ CE-2151 — six dismounts; the crew stay abstract (R-2009 B5)
                .WithBehavior(TkbEntityTypes.IFV_Bradley, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)   // ⭐ CE-8318 — an armed vehicle with no SOP authored fights by default (village-street-fight: the M1 and the T-72 never fired)
                .WithSignatures(TkbEntityTypes.IFV_Bradley, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, CannonReport))   // ⭐ CE-3281 — the 25 mm as the catalogue's autocannon
                .WithDisType(TkbEntityTypes.IFV_Bradley, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.IFV_Bradley));
            
            // ⭐ CE-3856 (DESIGN_Vehicles_In_Water A-1) — the AAV7A1 amphibious assault vehicle: tracks ashore, afloat in deep water (VW-10). Unarmed here (its Mk19 / M2 turret
            //   is a crewed weapon station, not in this slice); 12 embarked troops (the passenger list's maximum; the real one takes 21).
            builder
                .DefineVehicle(TkbEntityTypes.Amphibian_AAV7A1, "AAV7A1 amphibious assault vehicle")
                .WithVisual(TkbEntityTypes.Amphibian_AAV7A1, v =>
                {
                    v.IconName = "m2_bradley";   // ⏳ its own icon and model: the Bradley's stand in
                    v.SymbolCode = "SFGPUCIZ-------";   // MIL-STD-2525: armoured amphibious infantry
                    v.ModelPath = "models/bradley.obj";
                    v.ColorHex = "#3B5249";
                    v.Scale = 1.0f;
                })
                .WithPhysics(TkbEntityTypes.Amphibian_AAV7A1, p =>
                {
                    p.Mass = 29_000;
                    p.Length = 7.94f;
                    p.Width = 3.27f;
                    p.Height = 3.26f;
                    p.MaxSpeed = 20.0f;   // 72 km/h ashore
                    p.Acceleration = 2.5f;
                    p.TurnRate = 20.0f;
                    p.Mobility = TerrainMobility.Amphibious;
                    p.Tracks = true;
                    p.WaterSpeedMps = 3.6f;   // 13 km/h afloat (waterjets)
                })
                .WithCombat(TkbEntityTypes.Amphibian_AAV7A1, c =>
                {
                    c.ArmorFront = 45; c.ArmorSide = 35; c.ArmorRear = 30; c.ArmorTop = 20; c.ArmorBottom = 20;   // aluminium hull
                    c.MaxHealth = 450;
                    c.BlastSusceptibility = 0.15f;
                    c.EyeHeight = 2.9f;
                    c.SensorRange = 3000;
                })
                .WithFaction(TkbEntityTypes.Amphibian_AAV7A1, 1)
                .WithBehavior(TkbEntityTypes.Amphibian_AAV7A1, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)   // ⭐ CE-3858 — a brain: without it its orders were dropped (now refused loudly)
                .WithCarrier(TkbEntityTypes.Amphibian_AAV7A1, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(12))   // ⚠ the passenger list (and its wire topic) carries at most 12 — the real AAV7 takes 21
                .WithSignatures(TkbEntityTypes.Amphibian_AAV7A1, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine))
                .WithDisType(TkbEntityTypes.Amphibian_AAV7A1, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Amphibian_AAV7A1));

            // HMMWV — ⭐ 2026-10-31 two variants of ONE definition (Hmmwv): 102 crewed (as before), 111 with no crew
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV, "HMMWV (M2, crewed)", crewed: true);
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV_NoCrew, "HMMWV (M2, no crew)", crewed: false);
            // ⭐ Simulated devices S1e-1 (DESIGN_Simulated_Devices §3.2 D-1″) — the OBSERVER HMMWV: the no-crew HMMWV + a commander seat and the device station he operates
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV_Observer, "HMMWV (observer, rangefinder)", crewed: false, observer: true);
            // SD-S4c (devices sec 3.13f D-155) - the HMMWV with a REMOTE WEAPON STATION: its roof ring holds the uncrewed RWS 7.62 mm MG, its gunner's device station the console that commands it
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV_Rws, "HMMWV (RWS)", crewed: true, rws: true);
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV_Cabin, "HMMWV (cabin)", crewed: false, cabin: true);   // ⭐ CE-4748 / CE-4749 — the training cabin's vehicle (§21 E-65)
            Hmmwv(builder, TkbEntityTypes.Truck_HMMWV_CabinRws, "HMMWV (cabin, RWS)", crewed: false, cabinRws: true);   // ⭐ CE-4827 — the fire-control cabin's vehicle: the RWS console on the Gunner seat (§20a E-4798)
            // ⭐ CE-7014 (City Battle R-2) — the HMMWV with a DRONE JAMMER: the crewed HMMWV plus the jammer's bubble; DIS subcategory 9 (HROT-local) tells it apart
            Hmmwv(builder, TkbEntityTypes.Ew_DroneJammer, "HMMWV (drone jammer)", crewed: true);
            builder.WithDisType(TkbEntityTypes.Ew_DroneJammer, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Ew_DroneJammer));
            if (tkbDb.TryGetByType(TkbEntityTypes.Ew_DroneJammer, out var jammer) && jammer != null)
                jammer.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 400f });
            // ⭐ CE-13090 (Drone_War §14.11 DW-31) — the DRONE LAUNCHER TRUCK: the crewed HMMWV; its stock and control model below (DroneLauncher)
            Hmmwv(builder, TkbEntityTypes.Truck_DroneLauncher, "HMMWV (drone launcher)", crewed: true);
            RadarSam(builder);
            Motorcycle(builder);   // ⭐ CE-4621 MC-1
            Ugv(builder, TkbEntityTypes.Ugv_Gun, "Gun robot", gun: true);             // ⭐ CE-13067 (Combat_Ugv UG-1 / UG-2)
            Ugv(builder, TkbEntityTypes.Ugv_Kamikaze, "Kamikaze robot", gun: false);  // ⭐ CE-13067 (UG-1 / UG-12)
            foreach (var robot in new[] { TkbEntityTypes.Ugv_Gun, TkbEntityTypes.Ugv_Kamikaze })   // ⭐ CE-13068 (UG-4) — ~4 h on a charge (⚠ design value)
                tkbDb.GetByType(robot)!.AddDescriptor(new Fdp.Toolkit.Motion.BatteryDto { EnduranceSeconds = 4f * 3600f });
            DroneTeamPost(builder, tkbDb);   // ⭐ CE-13027 (Drone_War §12.1 DW-9)
            Boats(builder, tkbDb);           // ⭐ CE-13094 (Water_And_Boats W2) — the four boats the IG has kits for
            FerriesAndCutter(builder, tkbDb);   // ⭐ CE-5121 — unreal-ig's two ferries and the cutter
            
            // T-72 (OPFOR)
            builder
                .DefineVehicle(TkbEntityTypes.Tank_T72, "T-72")
                .WithVisual(TkbEntityTypes.Tank_T72, v =>
                {
                    v.IconName = "t72";   // CE-1017 S0
                    v.SymbolCode = "SHGPUCIZ-------"; // Hostile
                    v.ModelPath = "models/t72.obj";
                    v.ColorHex = "#8B0000";
                    v.Scale = 1.1f;
                })
                .WithPhysics(TkbEntityTypes.Tank_T72, p =>
                {
                    p.Mass = 41_000;
                    p.Length = 6.95f;
                    p.Width = 3.59f;
                    p.Height = 2.23f;
                    p.MaxSpeed = 17.0f;
                    p.MaxSpeedRev = 10.0f;
                    p.Acceleration = 2.0f;
                    p.TurnRate = 12.0f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Tank_T72, c =>
                {
                    c.ArmorFront = 500;
                    c.ArmorSide = 250;
                    c.ArmorRear = 150;
                    // ⭐ M6 — the roof, Kontakt ERA on the front and sides against a shaped charge, the health as before (500 × 5)
                    c.ArmorTop = 40; c.ArmorFrontCe = 700; c.ArmorSideCe = 350;
                    c.ArmorBottom = 40;   // ⭐ CE-4624 (MR-10) — the belly
                    c.MaxHealth = 2500;
                    c.BlastSusceptibility = 0f;   // ⭐ R-2019 D-M2 (AE3) — an MBT
                    c.EyeHeight = 2.2f;   // ⭐ M5
                    // ⭐ CE-4670 (VA-S1) — the autoloader's carousel sits in the HULL under the turret: a hull or turret kill sets the ammunition off (the turret thrown)
                    c.AmmoStowage = new[] { (int)Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull, (int)Fdp.Toolkit.Physics.BodyParts.VehiclePart.Turret };
                    c.Weapons.Add(new WeaponMount { WeaponType = "125mm_2A46", Ammunition = 39, Range = 2800, RateOfFire = 8, Penetration = 600, DamagePerHit = 1100,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_125mmApfsds),   // ⭐ LR-1
                        Category = WeaponCategory.TankGun, TurretIndex = 0,   // ⭐ WL-1
                        AimSeconds = 3.5f,   // ⭐ R-2086 (B) — as the M256
                        DispersionMils = 0.4f,   // ⭐ R-2086 (2026-11-10, an estimate) — a little wider than the M256
                        MuzzleOffset = new System.Numerics.Vector3(6.0f, 0f, 0f),   // ⭐ E4 — the 125 mm L/48 barrel
                        Loadout = TankLoadout(TkbEntityTypes.Munition_125mmApfsds, 18, 9, 12) });   // ⭐ M5 — the 39 as a loadout
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));   // ⭐ M5 — the coaxial PKT (7.62 × 51 stands in)
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 1));   // ⭐ CE-4670 (VA-S5) — the 902 Tucha bank
                    c.SensorRange = 6000;
                })
                .WithTurrets(TkbEntityTypes.Tank_T72, new TurretDto { PivotX = -0.3f, PivotZ = 1.75f, TrunnionX = 1.2f,
                    ElevationMinDeg = -6f, ElevationMaxDeg = 14f, TraverseRateDegPerSec = 24f, ElevationRateDegPerSec = 6f })
                .WithFaction(TkbEntityTypes.Tank_T72, 2)
                .WithBehavior(TkbEntityTypes.Tank_T72, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)   // ⭐ CE-8318 — an armed vehicle with no SOP authored fights by default (village-street-fight: the M1 and the T-72 never fired)
                .WithSignatures(TkbEntityTypes.Tank_T72, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, TankGunReport))   // ⭐ CE-3281
                .WithDisType(TkbEntityTypes.Tank_T72, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tank_T72));

            // ⭐⭐ M9 (docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md §6, D-K) — the TECHNICALS: an unarmoured pickup
            //   (5 mm all round, 300 hp, a mobility kill below 60 %) with one weapon on a pintle in the bed. No armour, so speed and
            //   surprise are the protection: shoot and scoot (the behaviour lane's BasicVehicleSop). The gunner is the vehicle (D-K).
            // ⭐⭐ WS-4 (W-F, W-I, STEER_Behaviors_To_Backend_Weapon_Systems_Crew_Presets) — the gun is an ENTITY now: a bare pickup (106) and two
            //   presets of it — 104 = + an M2 in the bed station + a rifleman in the gunner seat, 105 = + a Kornet (the old ±120° / −10…+20° arc,
            //   now the station's) + a rifleman. Orders go to the pickup; its weapon brain fires the station weapon (WS-3).
            RegisterWeaponSystems(builder);
            RegisterDevices(builder);   // ⭐ Simulated devices S1e-1 — before the observer HMMWV, whose station starts with one
            // ⭐ CE-13044 (Trench_Fighting §6 TF-6, R-5) — the hand jammer's bubble: 150 m (a vehicle's is 400), SILENT until a behaviour switches it on
            tkbDb.GetByType(TkbEntityTypes.Device_HandJammer)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.JammerDto { RadiusM = 150f, StartsOn = false });
            Pickup(builder, TkbEntityTypes.Pickup_Toyota, "Pickup (Toyota)", "hmmwv");
            Pickup(builder, TkbEntityTypes.Technical_Hmg, "Technical (HMG)", "hmmwv",
                weapon: TkbEntityTypes.WeaponSystem_M2Hmg, gunner: TkbEntityTypes.Infantry_Rifleman);
            Pickup(builder, TkbEntityTypes.Technical_Atgm, "Technical (ATGM)", "hmmwv",
                weapon: TkbEntityTypes.WeaponSystem_KornetTripod, gunner: TkbEntityTypes.Infantry_Rifleman,
                traverseDeg: 120f, elevationMinDeg: -10f, elevationMaxDeg: 20f);
            // ⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a) — the other two bed weapons as presets of the same pickup; 106 stays bare
            Pickup(builder, TkbEntityTypes.Technical_Dshk, "Technical (DShK)", "hmmwv",
                weapon: TkbEntityTypes.WeaponSystem_DshkHmg, gunner: TkbEntityTypes.Infantry_Rifleman);
            Pickup(builder, TkbEntityTypes.Technical_Minigun, "Technical (minigun)", "hmmwv",
                weapon: TkbEntityTypes.WeaponSystem_M134Minigun, gunner: TkbEntityTypes.Infantry_Rifleman);
            // ⭐ CE-2190 (DESIGN_Weapon_Systems §5c, AD5) — the ZU-23-2 in the same bed (its own −10…+90°, all round)
            Pickup(builder, TkbEntityTypes.Technical_Zu23, "Technical (ZU-23-2)", "hmmwv",
                weapon: TkbEntityTypes.WeaponSystem_Zu23, gunner: TkbEntityTypes.Infantry_Rifleman,
                // ⭐ CE-1112 (ui, DESIGN_Map_3D_Mode.md §6v AD-V5 — a cross-lane edit to this preset's data, read only by the 3-D drawing):
                //   the ZU-23 stands ON the bed floor (not at an HMG's pintle height — its own trunnions are 1 m up), and its gunner SITS on
                //   the gun's left seat (WeaponKits.GunnerSpot(AaGun): 0.55 m behind its pivot, 0.45 m left, hips 0.95 m up)
                stationZ: BedFloorZ, stationX: -1.3f,
                gunnerSeat: new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = TkbEntityTypes.Infantry_Rifleman,
                                          X = -1.3f - 0.55f, Y = 0.45f, Z = BedFloorZ + 0.95f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit });
            
            // Infantry Rifleman · ⭐ CE-3277 — and the OFFICER (201): the same man with binoculars in his pocket. The squad's leader slot and the
            //   M109's commander seat named 201 since they were written, and it had no template — both spawned nothing.
            Soldier(builder, TkbEntityTypes.Infantry_Rifleman, "Rifleman", binoculars: false);
            Soldier(builder, TkbEntityTypes.Infantry_Officer, "Officer", binoculars: true);

            // ⭐ CE-2187 (DESIGN_Weapon_Systems §5c) — the MANPADS gunners: a rifleman whose carry station starts with the launcher
            //   (W-I SeatPresets fills it once on the creating node) — the first soldier preset with a weapon on his back
            ManpadsGunner(builder, TkbEntityTypes.Infantry_StingerGunner, "Rifleman (Stinger)", TkbEntityTypes.WeaponSystem_Stinger, UnitedStates);
            ManpadsGunner(builder, TkbEntityTypes.Infantry_IglaGunner, "Rifleman (Igla)", TkbEntityTypes.WeaponSystem_Igla, Russia, faction: 2);
            // ⭐ Airborne insertion B-5 (DESIGN_Airborne_Insertion §4) — the jumpers: a rifleman with a parachute. Every figure is the canopy's
            //   default (ParachuteModel.Defaults, design §2: T-11 class round, MC-4 class ram-air) — nothing invented per type.
            // ⭐ CE-12043 (user, 2026-12-22: "do they use the ram air canopy? … I think this is a good default, and only the ejected pilot really needs his own round
            //   parachute") — the PARATROOPER jumps free-fall under a STEERABLE ram-air canopy (was the T-11 class round, static line).
            Jumper(builder, TkbEntityTypes.Infantry_Paratrooper, "Paratrooper", Fdp.Toolkit.Motion.CanopyKind.RamAir);
            Jumper(builder, TkbEntityTypes.Infantry_SfOperator, "SF operator", Fdp.Toolkit.Motion.CanopyKind.RamAir);
            // ⭐ Airborne insertion B-7 (§7d D-16) — the PILOT: a jumper whose round canopy opens fast off the seat (1.5 s ⇒ open by ~3 s
            //   after the ejection, §7 B-7); he carries the rifleman's carbine (USAF aircrew carry an M4-class survival rifle). Spawned by
            //   his aircraft's ejection seat, never placed by hand (still in the picker, like every lifeform).
            Jumper(builder, TkbEntityTypes.Infantry_Pilot, "Pilot", Fdp.Toolkit.Motion.CanopyKind.Round, openSeconds: 1.5f,
                   defaultSop: "PilotSop");   // ⭐ CE-1118 H-3 (D-23) — down on the ground he evades (EvadeAndSignal)
            // ⭐ CE-3253 (BR-8, DA-19) — the infantry machine guns: an M249-class AR (5.56, ~750 rpm cyclic, 800 m, 200-round belt) and a
            //   PKM-class gunner for the other side (7.62 — the catalogue's 7.62 ball — ~650 rpm, 1000 m, 100-round box). A scenario gives
            //   the man his role ("Designation": "AutomaticRifleman" / "MachineGunner"); the squad's composition is behaviors' (CE-2281).
            // ⭐ CE-4987 — the US GRENADIER: the rifleman's carbine on mount 0, hand grenades on mount 1 (PI-2: the grenade is mount 1), the urban Grenadier's figures
            MachineGunner(builder, TkbEntityTypes.Infantry_Grenadier, "Rifleman (grenadier)", M4Carbine(), UnitedStates, faction: 1, second: HandGrenades());
            MachineGunner(builder, TkbEntityTypes.Infantry_AutomaticRifleman, "Automatic rifleman (M249)",
                InfantryLmg("M249_LMG", 600, 200, 800, 750, 5, 25, TkbEntityTypes.Munition_556Ball, TkbEntityTypes.Munition_556Tracer),
                UnitedStates, faction: 1);
            MachineGunner(builder, TkbEntityTypes.Infantry_MachineGunnerPkm, "Machine gunner (PKM)",
                InfantryLmg("PKM_LMG", 500, 100, 1000, 650, 8, 30, TkbEntityTypes.Munition_762Ball, TkbEntityTypes.Munition_762Tracer),
                Russia, faction: 2);
            // ⭐ CE-3254 (BR-9, DA-13) — the scoped rifles: an M24-class sniper (≈ 0.3 mil, 5 rounds, 800 m, 4° scope), an M110-class DMR
            //   (≈ 1 mil, 20 rounds, 600 m, 6°) and an SVD-class DMR for the other side. Behaviour (the hide, few shots, relocate) is behaviors'.
            MachineGunner(builder, TkbEntityTypes.Infantry_Sniper, "Sniper (M24)", ScopedRifle("M24_Sniper", 40, 5, 800, 40, 0.3f, 4f), UnitedStates, faction: 1);
            tkbDb.GetByType(TkbEntityTypes.Infantry_Sniper)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CamouflageDto { Factor = 2f });   // ⭐ CE-13025 (DW-8) — his ghillie: still, twice as long to pick out by eye
            MachineGunner(builder, TkbEntityTypes.Infantry_Marksman, "Marksman (M110)", ScopedRifle("M110_DMR", 100, 20, 600, 60, 1f, 6f), UnitedStates, faction: 1);
            MachineGunner(builder, TkbEntityTypes.Infantry_MarksmanSvd, "Marksman (SVD)", ScopedRifle("SVD_DMR", 100, 10, 600, 60, 1f, 6f), Russia, faction: 2);
            // ⭐ CE-2436 AU-7 (A-10a) — the anti-drone men: the rifleman with a shotgun as his second weapon, one a squad (Blue and the other side)
            MachineGunner(builder, TkbEntityTypes.Infantry_AntiDrone, "Rifleman (anti-drone shotgun)", M4Carbine(), UnitedStates, faction: 1, second: AntiDroneShotgun());
            MachineGunner(builder, TkbEntityTypes.Infantry_AntiDroneRed, "Rifleman (anti-drone shotgun, red)", M4Carbine(), Russia, faction: 2, second: AntiDroneShotgun());
            // ⭐⭐ CE-4649 part D (AN-21g) — the HUNTER: the 12-gauge ONLY (the weapon choice prefers a rifle when both are carried, 📌 measured in part C) and a STANDING hunting rule: animals of the listed species, never people
            //   (Gen.HuntingRules — read through Animals.MayEngage by the weapon brain's target choice; a dog is never listed).
            MachineGunner(builder, TkbEntityTypes.Infantry_Hunter, "Hunter (12-gauge)", AntiDroneShotgun(), UnitedStates, faction: 1);
            // ⭐ CE-4658 (thermal drivers TD-S2) — the thermal observer: a rifleman with a hand-held thermal sight (th-idling-tank's observer)
            // ⭐ CE-3884 (smoke K-1) — the observer with BINOCULARS: an 800 m eye, no thermal (front-still-vs-recon's Blue Observer: concealment delays him, never hides from him)
            MachineGunner(builder, TkbEntityTypes.Infantry_Observer, "Observer (binoculars)", M4Carbine(), UnitedStates, faction: 1, sensorRange: 800f);
            MachineGunner(builder, TkbEntityTypes.Infantry_ThermalObserver, "Observer (thermal sight)", M4Carbine(), UnitedStates, faction: 1, thermalRange: 1500f, thermalMin: 4f);   // ⭐ CE-1987 (R-1058) — 4 K of contrast (was a 0.3 signature)
            {   // his standing orders are the hunter's own SOP (the soldier's reaction takes cover in the open and never fires at game)
                var hunter = tkbDb.GetByType(TkbEntityTypes.Infantry_Hunter)!;
                hunter.AddDescriptor(hunter.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BehaviorProfileDto>()! with { DefaultSop = Hrot.Map.Definitions.Behavior.BehaviorNames.HunterSop });
            }
            tkbDb.GetByType(TkbEntityTypes.Infantry_Hunter)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HuntingRulesDto
            {
                Species = new List<byte> { (byte)Fdp.Toolkit.Animals.AnimalSpecies.Rabbit, (byte)Fdp.Toolkit.Animals.AnimalSpecies.Bird, (byte)Fdp.Toolkit.Animals.AnimalSpecies.BirdFlock,
                                           (byte)Fdp.Toolkit.Animals.AnimalSpecies.Duck, (byte)Fdp.Toolkit.Animals.AnimalSpecies.DuckFlock },
            });
            
            // Tank Platoon (Composite)
            builder
                .DefineVehicle(TkbEntityTypes.Unit_TankPlatoon, "Tank Platoon")
                .WithVisual(TkbEntityTypes.Unit_TankPlatoon, v =>
                {
                    v.IconName = "tank_platoon";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCIZ--H----"; // Platoon echelon
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.5f;
                })
                .WithFaction(TkbEntityTypes.Unit_TankPlatoon, 1)
                .WithBehavior(TkbEntityTypes.Unit_TankPlatoon)
                .AsComposite(TkbEntityTypes.Unit_TankPlatoon, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Tank_M1Abrams), Count = 4, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Platoon";
                    comp.AutoCreateChildren = false; // Manual creation
                })
                .AsLandUnit(TkbEntityTypes.Unit_TankPlatoon, Hrot.Core.Tkb.UnitArm.Armor, UnitedStates);   // ⭐ CE-2139 — 11.1.225.2.4.1
            
            // Infantry Squad (Composite)
            builder
                .DefineVehicle(TkbEntityTypes.Unit_InfantrySquad, "Infantry Squad")
                .WithVisual(TkbEntityTypes.Unit_InfantrySquad, v =>
                {
                    v.IconName = "infantry_squad";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCI---H----"; // Squad echelon
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.2f;
                })
                .WithFaction(TkbEntityTypes.Unit_InfantrySquad, 1)
                .WithBehavior(TkbEntityTypes.Unit_InfantrySquad, defaultSop: "BasicSquadSop")   // ⭐ CE-2125 (R-272) — the squad's body-less commander runs the squad SOP and drills; ⭐ CE-2358 (AQ102 G) — by default: a squad with no SOP authored did nothing at all (rf-car-squads: 0 rounds, no task, 120 s)
                .AsComposite(TkbEntityTypes.Unit_InfantrySquad, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Officer), Count = 1, Designation = TacticalDesignation.SquadLeader });
                    // ⭐ CE-4953 (DESIGN_Add_Entity_Picker §2k K-2) — the squad's real roster: a leader and two fire teams of four (9 men), the roles the plays read (SquadSensing, SquadRoles, MemberRoles)
                    foreach (var team in new[] { Fdp.Core.CommandHierarchy.FireTeam.A, Fdp.Core.CommandHierarchy.FireTeam.B })
                    {
                        comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman), Count = 1, Designation = TacticalDesignation.TeamLeader, FireTeam = team });
                        comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_AutomaticRifleman), Count = 1, Designation = TacticalDesignation.AutomaticRifleman, FireTeam = team });
                        comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Grenadier), Count = 1, Designation = TacticalDesignation.Grenadier, FireTeam = team });   // ⭐ CE-4987 — the US grenadier: one body per squad (was the urban 2004)
                        comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Infantry_Rifleman), Count = 1, Designation = TacticalDesignation.Wingman, FireTeam = team });
                    }
                    comp.Echelon = "Squad";
                    comp.AutoCreateChildren = false;
                })
                .AsLandUnit(TkbEntityTypes.Unit_InfantrySquad, Hrot.Core.Tkb.UnitArm.Infantry, UnitedStates);   // ⭐ CE-2139 — 11.1.225.1.2.1

            // ⭐ CE-2262 SL-0 (CB-16, R-2030) — Infantry Platoon (Composite of composites): a body-less commander over three squad commanders.
            //   ⭐ CE-2294 CC-D — its standing orders are BasicPlatoonSop (hold on a reported enemy element); a scenario or an order gives it its play.
            builder
                .DefineVehicle(TkbEntityTypes.Unit_InfantryPlatoon, "Infantry Platoon")
                .WithVisual(TkbEntityTypes.Unit_InfantryPlatoon, v =>
                {
                    v.IconName = "infantry_squad";
                    v.SymbolCode = "SFGPUCI---H----";
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.5f;
                })
                .WithFaction(TkbEntityTypes.Unit_InfantryPlatoon, 1)
                .WithBehavior(TkbEntityTypes.Unit_InfantryPlatoon, defaultSop: "BasicPlatoonSop")
                .AsComposite(TkbEntityTypes.Unit_InfantryPlatoon, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Unit_InfantrySquad), Count = 3, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Platoon";
                    comp.AutoCreateChildren = false;
                })
                .AsLandUnit(TkbEntityTypes.Unit_InfantryPlatoon, Hrot.Core.Tkb.UnitArm.Infantry, UnitedStates);

            // ⭐ CE-7021 (City Battle §11 C-1a) — Infantry Company: a body-less commander over three platoon commanders (the support element
            //   is authored beside them in a scenario: the company plays order the first three slots and leave any further one to its own task).
            //   ⭐ No standing orders (lane default R-7000): the company's work is its task; a platoon's SOP already reacts to contact below it.
            builder
                .DefineVehicle(TkbEntityTypes.Unit_InfantryCompany, "Infantry Company")
                .WithVisual(TkbEntityTypes.Unit_InfantryCompany, v =>
                {
                    v.IconName = "infantry_squad";
                    v.SymbolCode = "SFGPUCI---E----"; // Company echelon
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.8f;
                })
                .WithFaction(TkbEntityTypes.Unit_InfantryCompany, 1)
                .WithBehavior(TkbEntityTypes.Unit_InfantryCompany)
                .AsComposite(TkbEntityTypes.Unit_InfantryCompany, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Unit_InfantryPlatoon), Count = 3, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Company";
                    comp.AutoCreateChildren = false;
                })
                .AsLandUnit(TkbEntityTypes.Unit_InfantryCompany, Hrot.Core.Tkb.UnitArm.Infantry, UnitedStates);

            // ⭐ CE-19004 (docs/designs/air-show/DESIGN_Air_Show.md) — an aircraft flight: a body-less commander over aircraft of any type (a display team; authored beside it). Its work is its task.
            builder
                .DefineVehicle(TkbEntityTypes.Unit_AircraftFlight, "Aircraft Flight")
                .WithVisual(TkbEntityTypes.Unit_AircraftFlight, v =>
                {
                    v.IconName = "infantry_squad";
                    v.SymbolCode = "SFGPUCVF--C----";
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.5f;
                })
                .WithFaction(TkbEntityTypes.Unit_AircraftFlight, 3)
                .WithBehavior(TkbEntityTypes.Unit_AircraftFlight)
                .AsComposite(TkbEntityTypes.Unit_AircraftFlight, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Jet_MB339), Count = 3, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Section";
                    comp.AutoCreateChildren = false;
                })
                .WithDisType(TkbEntityTypes.Unit_AircraftFlight, Hrot.Core.Tkb.UnitDis.Air(Hrot.Core.Tkb.UnitEchelon.Section, UnitedStates));

            // Tank Platoon (Auto-Spawning)
            builder
                .DefineVehicle(TkbEntityTypes.Unit_TankPlatoon_Auto, "Tank Platoon (Auto Spawn)")
                .WithVisual(TkbEntityTypes.Unit_TankPlatoon_Auto, v =>
                {
                    v.IconName = "tank_platoon";   // CE-1017 S0
                    v.SymbolCode = "SFGPUCIZ--H----"; // Platoon echelon
                    v.ColorHex = "#0000FF";
                    v.Scale = 1.5f;
                })
                .WithFaction(TkbEntityTypes.Unit_TankPlatoon_Auto, 1)
                .WithBehavior(TkbEntityTypes.Unit_TankPlatoon_Auto)
                .AsComposite(TkbEntityTypes.Unit_TankPlatoon_Auto, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Tank_M1Abrams), Count = 4, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Platoon";
                    comp.AutoCreateChildren = true; // The engine will now auto-spawn 4x M1 Abrams when this is created
                })
                .AsLandUnit(TkbEntityTypes.Unit_TankPlatoon_Auto, Hrot.Core.Tkb.UnitArm.Armor, UnitedStates, variant: 2);   // ⭐ CE-2139 — the auto-spawning variant

            // ⭐⭐ CE-1041 — AIRCRAFT. CG-referenced bodies resting on their gear: the gear positions are what landing and parking
            //   use (BodyGeometry.RestingPose). ⛔ No WithPhysics — that adds VehicleParametersDto, i.e. CAR kinematics; an aircraft
            //   carries its size in Body.Geometry. (⭐ CE-2185: both UH-60s now carry a brain and health, below.)
            //   Public figures, rounded; the gear's X is from the CG. DIS subcategory left 0 (generic) — not verified.
            //   📄 docs/DESIGN_Body_Geometry_And_Ground_Contact.md G4.
            DefineAircraft(builder, TkbEntityTypes.Heli_UH60, "UH-60A Black Hawk", "SFAPMHU-------", "#56604F",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_UH60), Uh60Geometry());
            // ⭐ CE-1083 (docs/DESIGN_Map_3D_Mode.md §6m C-3) — the same Black Hawk with its cabin doors off: Gen.Carrier OPEN, eight seats,
            //   four in each door on the cabin floor's edge (the drawn fuselage: ±1.15 m wide, its floor ~0.9 m under the CG), legs out.
            DefineAircraft(builder, TkbEntityTypes.Heli_UH60_DoorsOff, "UH-60A Black Hawk (doors off)", "SFAPMHU-------", "#56604F",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_UH60_DoorsOff), Uh60Geometry());
            builder.WithCarrier(TkbEntityTypes.Heli_UH60_DoorsOff, DoorSeats());
            // ⭐ CE-13090 (Drone_War §14.11 DW-31) — the DRONE CARRIER: the same flying Black Hawk, its cabin a drone rack (no seats); its stock below (DroneLauncher)
            DefineAircraft(builder, TkbEntityTypes.Heli_UH60_DroneCarrier, "UH-60A Black Hawk (drone carrier)", "SFAPMHU-------", "#56604F",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_UH60_DroneCarrier), Uh60Geometry());
            // ⭐ CE-2185 (AT4, R-2021, DESIGN_Air_Operations §7c) — both Black Hawks can be downed: the AH-64 class's numbers (health 800, a
            //   helicopter's blast susceptibility 0.8 — armour covers the crew, not the rotors). Source: the attack helicopter's entry
            //   (no public damage model for a UH-60 exists); no armour FACES yet — the A-10 / AH-64 have none either, and per-face armour
            //   for all four aircraft goes to the user as a proposal (the handoff's "report numbers, do not build").
            //   ⭐ And a BRAIN (`WithBehavior`): Health is in the Brain ownership group and only the Brain node applies damage
            //   (CE-523, `HrotOwnershipGroupsTests`) — a brainless type with Health keeps it with its creator and is never downed. The
            //   doors-off one's design already assumes one (Air Ops: the hold's release is "the brain's").
            // ⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — the UH-1Y: the UH-60's combat, brain and flight (the lists below), the note's size on the
            //   ground-centred frame; the doors-off UH-60's seats, moved up by the UH-60's centre-of-gravity height (1.75 m) since this reference is on the ground
            var huey = new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                Length = 16.0f, Width = 14.26f, Height = 5.13f, BodyCentreZ = 5.13f * 0.5f,   // 0.86 × 16 = the ~13.8 m fuselage; width = the rotor
                GroundContacts =
                {
                    new() { Name = "skid left front",  X = 2.0f,  Y = 1.3f,  Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                    new() { Name = "skid left rear",   X = -1.0f, Y = 1.3f,  Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                    new() { Name = "skid right front", X = 2.0f,  Y = -1.3f, Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                    new() { Name = "skid right rear",  X = -1.0f, Y = -1.3f, Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                },
            };
            DefineAircraft(builder, TkbEntityTypes.Heli_UH1Y, "UH-1Y Venom", "SFAPMHU-------", "#4F5850",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_UH1Y), huey);
            var hueySeats = DoorSeats();
            for (int i = 0; i < hueySeats.Seats.Count; i++) hueySeats.Seats[i] = hueySeats.Seats[i] with { Z = hueySeats.Seats[i].Z + 1.75f };
            builder.WithCarrier(TkbEntityTypes.Heli_UH1Y, hueySeats);
            foreach (var uh60 in new[] { TkbEntityTypes.Heli_UH60, TkbEntityTypes.Heli_UH60_DoorsOff, TkbEntityTypes.Heli_UH60_DroneCarrier, TkbEntityTypes.Heli_UH1Y })
                builder
                    .WithCombat(uh60, c =>
                    {
                        c.MaxHealth = 800;
                        c.BlastSusceptibility = 0.8f;
                        // ⭐ CE-2185 (R-3028, Air Ops §7c-i) — the airframe and crew seats against 7.62 mm: front · side · rear · top (mm RHA)
                        c.ArmorFront = 8; c.ArmorSide = 6; c.ArmorRear = 4; c.ArmorTop = 4;
                        c.Weapons.Add(Dispenser(flares: 30, chaff: 30));   // ⭐ CE-2188 (BS-1 §5.4c) — its only mount: not a weapon
                    })
                    .WithBehavior(uh60);
            // ⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, §6) — it FLIES: a route takes it off its gear, rounds
            //   its corners at 60 m, holds 30 m over the ground and sets it down on a Ground waypoint. Public figures, rounded: cruise
            //   ~70 m/s, climb ~8 m/s; the collider is the fuselage, not the rotor disc. ⭐ CE-18141 — the plain UH-60 (400) too: ⛔ it was "a static body", yet the picker offers it first, it has a brain and takes orders.
            foreach (var flying in new[] { TkbEntityTypes.Heli_UH60, TkbEntityTypes.Heli_UH60_DoorsOff, TkbEntityTypes.Heli_UH60_DroneCarrier, TkbEntityTypes.Heli_UH1Y })   // ⭐ CE-13090 — the carrier flies the same · CE-13187 the UH-1Y
                builder.WithFlight(flying, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                {
                    MaxSpeedMps = 70f, ClimbMps = 8f, TurnRateDeg = 30f, EnduranceSeconds = 7200f,
                    ContactRadiusM = 1f, BodyRadiusM = 1.5f, BodyHeightM = 3.5f,
                    HoverHeightM = 30f, TurnRadiusM = 60f, AccelMps2 = 3f,   // R-3007: a heavy helicopter eases into its speed
                });
            DefineAircraft(builder, TkbEntityTypes.Jet_F16, "F-16C Fighting Falcon", "SFAPMFF-------", "#8A929C",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Jet_F16),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 15.06f, Width = 9.96f, Height = 4.88f,
                    BodyCentreX = 0.50f, BodyCentreZ = 0.54f,          // box bottom = the tyres (−1.90)
                    GroundContacts =
                    {
                        Wheel("nose",        3.4f,  0f,    -1.90f, 0.24f, 1.2f, retractable: true),
                        Wheel("main left",  -0.6f,  1.18f, -1.90f, 0.36f, 1.0f, retractable: true),
                        Wheel("main right", -0.6f, -1.18f, -1.90f, 0.36f, 1.0f, retractable: true),
                    },
                });
            // ⭐ CE-10000 (air lane, AC-7; DESIGN_Air_Combat §5a) — the MiG-29 class (409): the body (public figures, rounded: 17.3 m long, 11.4 m
            //   span, 4.7 m high, a tricycle gear), the hostile symbol; DIS 1.2.222.1.200 (R-10002). Flight, weapons, radar and brain arrive in S3.
            DefineAircraft(builder, TkbEntityTypes.Jet_MiG29, "MiG-29 Fulcrum", "SHAPMFF-------", "#7C8A96",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Jet_MiG29),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 17.32f, Width = 11.36f, Height = 4.73f,
                    BodyCentreX = 0.50f, BodyCentreZ = 0.46f,          // box bottom = the tyres (−1.90)
                    GroundContacts =
                    {
                        Wheel("nose",        3.9f,  0f,    -1.90f, 0.26f, 1.2f, retractable: true),
                        Wheel("main left",  -0.7f,  1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                        Wheel("main right", -0.7f, -1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                    },
                });
            builder.WithFaction(TkbEntityTypes.Jet_MiG29, 2);
            // ⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — the Su-75 Checkmate: the MiG-29's flight, weapons, radar and ejection (the lists below),
            //   the note's size (17.50 × 11.86 × 4.65); one engine, so only its DIS class is a Fighter, not the twin-engine one
            DefineAircraft(builder, TkbEntityTypes.Jet_Su75, "Su-75 Checkmate", "SHAPMFF-------", "#5F6B76",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Jet_Su75),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 17.50f, Width = 11.86f, Height = 4.65f,
                    BodyCentreX = 0.50f, BodyCentreZ = 0.425f,         // box bottom = the tyres (−1.90)
                    GroundContacts =
                    {
                        Wheel("nose",        3.9f,  0f,    -1.90f, 0.26f, 1.2f, retractable: true),
                        Wheel("main left",  -0.7f,  1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                        Wheel("main right", -0.7f, -1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                    },
                });
            builder.WithFaction(TkbEntityTypes.Jet_Su75, 2);
            // ⭐⭐ CE-10001 (air lane, AC-3, §5a) — the jets FLY, and they DIFFER (RV-8): the F-16 the better sustained turn (6.5 g at 220 m/s —
            //   the integrator's thrust − parasite − DragK·(n² − 1) balance: 12 − 12·(220/400)² = 0.203·(6.5² − 1)), the MiG the better
            //   instantaneous turn and roll (9.5 g, 270 deg/s; sustains 5.5 g at 220). Public figures, rounded (DESIGN_Air_Combat §5a). Route
            //   flight: cruise 220 m/s at 300 m, a 50 m/s climb, a 60 deg route bank.
            builder.WithFlight(TkbEntityTypes.Jet_F16, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
            {
                MaxSpeedMps = 400f, CruiseSpeedMps = 220f, StallSpeedMps = 70f, MaxBankDeg = 60f, ClimbMps = 50f, TurnRateDeg = 20f,
                EnduranceSeconds = 7200f, ContactRadiusM = 2f, BodyRadiusM = 2f, BodyHeightM = 4.9f, HoverHeightM = 300f,
                AccelMps2 = 12f, MaxG = 9f, CornerSpeedMps = 170f, DragK = 0.203f, RollRateDeg = 240f,
            });
            // ⭐ CE-19040 (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ④) — the F/A-18C: the F-16's weapons, radar and brain, the note's size; it sustains 5.5 g at 200 m/s
            //   (11 − 11·(200/360)² = 0.26·(5.5² − 1)). Public figures, rounded
            DefineAircraft(builder, TkbEntityTypes.Jet_FA18C, "F/A-18C Hornet", "SFAPMFF-------", "#8A929C", Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Jet_FA18C),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 17.07f, Width = 12.3f, Height = 4.75f, BodyCentreX = 0.50f, BodyCentreZ = 0.475f,   // box bottom = the tyres (−1.90)
                    GroundContacts =
                    {
                        Wheel("nose",        4.4f,  0f,    -1.90f, 0.28f, 1.2f, retractable: true),
                        Wheel("main left",  -1.0f,  1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                        Wheel("main right", -1.0f, -1.55f, -1.90f, 0.38f, 1.0f, retractable: true),
                    },
                });
            builder.WithFlight(TkbEntityTypes.Jet_FA18C, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
            {
                MaxSpeedMps = 360f, CruiseSpeedMps = 210f, StallSpeedMps = 65f, MaxBankDeg = 60f, ClimbMps = 45f, TurnRateDeg = 20f,
                EnduranceSeconds = 7200f, ContactRadiusM = 2f, BodyRadiusM = 2f, BodyHeightM = 4.75f, HoverHeightM = 300f,
                AccelMps2 = 11f, MaxG = 7.5f, CornerSpeedMps = 155f, DragK = 0.26f, RollRateDeg = 220f,
            });
            var fulcrumFlight = new FlightParamsDto
            {
                MaxSpeedMps = 380f, CruiseSpeedMps = 220f, StallSpeedMps = 70f, MaxBankDeg = 60f, ClimbMps = 50f, TurnRateDeg = 20f,
                EnduranceSeconds = 7200f, ContactRadiusM = 2f, BodyRadiusM = 2f, BodyHeightM = 4.7f, HoverHeightM = 300f,
                AccelMps2 = 13f, MaxG = 9.5f, CornerSpeedMps = 160f, DragK = 0.295f, RollRateDeg = 270f,
            };
            builder.WithFlight(TkbEntityTypes.Jet_MiG29, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, fulcrumFlight)
                   .WithFlight(TkbEntityTypes.Jet_Su75, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, fulcrumFlight);   // ⭐ CE-13187
            // ⭐ CE-10001 (AC-7, §5a, RV-17) — health and armour faces (front · side · rear · top, mm RHA against cannon fragments), the eyes
            //   (8 km: ≥ the show's 6 km shot cap — S0 ③, the vision range is the observer's own), a brain (AT4: Health is the Brain group's),
            //   the dispenser as the LAST mount (BS-1 §5.4c). The guns and the missile rails are S3's (CE-10003).
            foreach (var (jet, health, front, side) in new[] { (TkbEntityTypes.Jet_F16, 400, 4f, 4f), (TkbEntityTypes.Jet_MiG29, 450, 5f, 5f), (TkbEntityTypes.Jet_Su75, 450, 5f, 5f),
                                                                    (TkbEntityTypes.Jet_FA18C, 450, 4f, 4f) })   // ⭐ CE-19040
                builder.WithCombat(jet, c =>
                {
                    c.MaxHealth = health;
                    c.BlastSusceptibility = 0.8f;
                    c.ArmorFront = front; c.ArmorSide = side; c.ArmorRear = 2; c.ArmorTop = 2;
                    c.EyeHeight = 1f;
                    c.SensorRange = 8000;
                    // ⭐ CE-10003 (S3, AC-8, §5a) — the weapon suite, in the order ui's JetStores draws: the gun (mount 0, FIXED forward,
                    //   a 2° cone, ≤ 500 m by the employment rule), the IR rail pair (OUTBOARD), the radar rail pair (INBOARD), the dispenser LAST.
                    //   The guns' damage is their round's (the library); a missile's is its warhead's. The radar: 40 km stated against 10 m².
                    bool us = jet is TkbEntityTypes.Jet_F16 or TkbEntityTypes.Jet_FA18C;
                    long gunRound = us ? TkbEntityTypes.Munition_M61Hei : TkbEntityTypes.Munition_Gsh30Hei;
                    string gunLib = us ? Hrot.Core.Tkb.MunitionTkbCatalog.M61HeiLibraryName : Hrot.Core.Tkb.MunitionTkbCatalog.Gau8HeiLibraryName;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = us ? "M61A1 Vulcan 20mm" : "GSh-30-1 30mm", Ammunition = us ? 500 : 150, Range = 1500f,
                        RateOfFire = us ? 6000 : 1800, DispersionMils = 4f, FixedConeDeg = 2f, FireOnMove = true, Category = WeaponCategory.Autocannon,
                        Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryPenetration(gunLib), DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(gunLib),
                        AmmoTkb = (Fdp.Core.TkbTypeId)gunRound, MuzzleOffset = new System.Numerics.Vector3(5f, 0.5f, 0.3f),
                    });
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = us ? "AIM-9X rails" : "R-73 rails", Ammunition = 2, MagazineSize = 2, Range = 8000f, RateOfFire = 30, DamagePerHit = 400,
                        AimSeconds = 1f, FireOnMove = true, Category = WeaponCategory.AirToAir,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(us ? TkbEntityTypes.Munition_Aim9x : TkbEntityTypes.Munition_R73),
                    });
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = us ? "AIM-120 rails" : "R-77 rails", Ammunition = 2, MagazineSize = 2, Range = 20000f, RateOfFire = 30, DamagePerHit = 600,
                        AimSeconds = 1f, FireOnMove = true, Category = WeaponCategory.AirToAir,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(us ? TkbEntityTypes.Munition_Aim120 : TkbEntityTypes.Munition_R77),
                    });
                    c.RadarRange = 40000;
                    c.Weapons.Add(Dispenser(flares: 30, chaff: 30));
                })
                .WithBehavior(jet, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop);   // ⭐ CE-13142 — it goes home when idle, out of fuel or out of ordnance
            // ⭐ CE-10001 — the F-16's ejection seat: the A-10's (Airborne insertion B-7), the seat 4 m ahead of the CG
            builder.WithEjection(TkbEntityTypes.Jet_F16, new Fdp.Toolkit.Tkb.Domain.EjectionDto
                { PilotType = TkbEntityTypes.Infantry_Pilot, SeatX = 4f, SeatZ = 1.1f, AutoEjectBelowFraction = 0.2f });
            builder.WithEjection(TkbEntityTypes.Jet_FA18C, new Fdp.Toolkit.Tkb.Domain.EjectionDto   // ⭐ CE-19040
                { PilotType = TkbEntityTypes.Infantry_Pilot, SeatX = 4.5f, SeatZ = 1.1f, AutoEjectBelowFraction = 0.2f });
            builder.WithEjection(TkbEntityTypes.Jet_MiG29, new Fdp.Toolkit.Tkb.Domain.EjectionDto
                { PilotType = TkbEntityTypes.Infantry_Pilot, SeatX = 4.5f, SeatZ = 1.1f, AutoEjectBelowFraction = 0.2f });
            builder.WithEjection(TkbEntityTypes.Jet_Su75, new Fdp.Toolkit.Tkb.Domain.EjectionDto   // ⭐ CE-13187
                { PilotType = TkbEntityTypes.Infantry_Pilot, SeatX = 4.5f, SeatZ = 1.1f, AutoEjectBelowFraction = 0.2f });
            DefineAircraft(builder, TkbEntityTypes.Cargo_C130, "C-130H Hercules", "SFAPMFC-------", "#7A8076",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Cargo_C130),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 29.7f, Width = 38.8f, Height = 10.0f,
                    BodyCentreX = -3.5f, BodyCentreZ = 2.3f,           // box bottom = the tyres (−2.7); the box is −2.7 … +7.3 (z 2.3 ± 5.0)
                    // ⭐ CE-12042 — fitted to unreal-ig's new 3-D model (NOTE_UnrealIg_To_Backend_C130_New_Model.md); the origin (CG) is 2.7 m above the ground parked; the main gear has the model's narrow track (±0.83, tandem)
                    GroundContacts =
                    {
                        Wheel("nose",        6.7f,  0f,    -2.7f, 0.45f, 1.6f, retractable: true),
                        Wheel("main left",  -1.2f,  0.83f, -2.7f, 0.55f, 1.2f, retractable: true),
                        Wheel("main right", -1.2f, -0.83f, -2.7f, 0.55f, 1.2f, retractable: true),
                    },
                });
            DefineFpvDrone(builder);   // ⭐ M7
            DefineReconDrone(builder);   // ⭐ CE-7028
            DefineBomberDrone(builder);  // ⭐ CE-7027
            DefineAttackPlane(builder);   // ⭐ Air Ops slice 4
            DefineAttackHelicopter(builder);   // ⭐ Air Ops slice 6a
            DefineAttackHelicopter(builder, TkbEntityTypes.Heli_AH64Flame, "AH-64 (flame)", FlameChin());   // ⭐ CE-3490 BA-9 — the same airframe
            // ⭐⭐ CE-3281 (Sensing §8.6) — the aircraft are HEARD: rotors 3 km, jets 15 km (⚠ a fixed-wing engine is class Rotor — "an aircraft
            //   overhead", the 3-bit class is full); the AH-64's Hydra-70 as the ATGM's report; the A-10's GAU-8 as the catalogue's autocannon,
            //   its burst a Mk-82's (the larger of its two).
            builder.WithSignatures(TkbEntityTypes.Heli_UH60, Heard(RotorRange, SoundSourceClass.Rotor))
                   .WithSignatures(TkbEntityTypes.Heli_UH60_DoorsOff, Heard(RotorRange, SoundSourceClass.Rotor))
                   .WithSignatures(TkbEntityTypes.Heli_UH60_DroneCarrier, Heard(RotorRange, SoundSourceClass.Rotor))   // ⭐ CE-13090
                   .WithSignatures(TkbEntityTypes.Heli_AH64, Heard(RotorRange, SoundSourceClass.Rotor, AtgmReport))
                   .WithSignatures(TkbEntityTypes.Heli_AH64Flame, Heard(RotorRange, SoundSourceClass.Rotor, AtgmReport))   // ⭐ CE-3490 BA-9 — the same airframe and pod
                   .WithSignatures(TkbEntityTypes.Heli_UH1Y, Heard(RotorRange, SoundSourceClass.Rotor))   // ⭐ CE-13187
                   .WithSignatures(TkbEntityTypes.Jet_Su75, Heard(JetRange, SoundSourceClass.Rotor, AircraftGunReport))   // ⭐ CE-13187
                   .WithSignatures(TkbEntityTypes.Jet_FA18C, Heard(JetRange, SoundSourceClass.Rotor, AircraftGunReport))   // ⭐ CE-19040
                   .WithSignatures(TkbEntityTypes.Jet_F16, Heard(JetRange, SoundSourceClass.Rotor, AircraftGunReport))   // ⭐ CE-3481
                   .WithSignatures(TkbEntityTypes.Jet_MiG29, Heard(JetRange, SoundSourceClass.Rotor, AircraftGunReport))   // ⭐ CE-10000 (AC-7) · CE-3481
                   .WithSignatures(TkbEntityTypes.Cargo_C130, Heard(JetRange, SoundSourceClass.Rotor))
                   .WithSignatures(TkbEntityTypes.Jet_AttackA10, Heard(JetRange, SoundSourceClass.Rotor, CannonReport with { Burst = BombBurstRange }))
                   .WithSignatures(TkbEntityTypes.Jet_AttackA10Napalm, Heard(JetRange, SoundSourceClass.Rotor, CannonReport with { Burst = BombBurstRange }))   // ⭐ CE-3487 — the same airframe
                   .WithSignatures(TkbEntityTypes.Jet_AttackA10Gbu12, Heard(JetRange, SoundSourceClass.Rotor, CannonReport with { Burst = BombBurstRange }));   // SD-S6b - GBU-12 variant
            // ⭐ CE-4617 (RS-2; DESIGN_Radar_SAM, a lane decision) — what a radar sees of each aircraft (m²; a radar's range is stated against
            //   10 m² and scales as RCS^¼): open-source orders of magnitude, frontal. ⇒ an 8 km radar sees a UH-60 at ~6.4 km, an FPV at ~1.4 km.
            builder.WithRadarCrossSection(TkbEntityTypes.Heli_UH60, 4f)
                   .WithRadarCrossSection(TkbEntityTypes.Heli_UH60_DoorsOff, 4f)
                   .WithRadarCrossSection(TkbEntityTypes.Heli_UH60_DroneCarrier, 4f)   // ⭐ CE-13090
                   .WithRadarCrossSection(TkbEntityTypes.Heli_AH64, 3f)
                   .WithRadarCrossSection(TkbEntityTypes.Heli_AH64Flame, 3f)   // ⭐ CE-3490 BA-9
                   .WithRadarCrossSection(TkbEntityTypes.Jet_F16, 3f)
                   .WithRadarCrossSection(TkbEntityTypes.Jet_FA18C, 3f)   // ⭐ CE-19040
                   .WithRadarCrossSection(TkbEntityTypes.Jet_MiG29, 4f)   // ⭐ CE-10000 (AC-7, §5a)
                   .WithRadarCrossSection(TkbEntityTypes.Heli_UH1Y, 4f)    // ⭐ CE-13187 — the UH-60's
                   .WithRadarCrossSection(TkbEntityTypes.Jet_Su75, 1f)     // ⭐ CE-13187 — ⚠ design: a reduced-signature airframe
                   .WithRadarCrossSection(TkbEntityTypes.Jet_AttackA10, 10f)
                   .WithRadarCrossSection(TkbEntityTypes.Jet_AttackA10Napalm, 10f)   // ⭐ CE-3487
                   .WithRadarCrossSection(TkbEntityTypes.Jet_AttackA10Gbu12, 10f)    // SD-S6b
                   .WithRadarCrossSection(TkbEntityTypes.Cargo_C130, 40f)
                   .WithRadarCrossSection(TkbEntityTypes.Drone_Fpv, 0.01f)
                   .WithRadarCrossSection(TkbEntityTypes.Drone_Recon, 0.05f)
                   .WithRadarCrossSection(TkbEntityTypes.Drone_Bomber, 0.3f);
            // ⭐⭐ CE-13159 (Airborne Insertion §11.11, H0) — the C-130H FLIES and has a brain. Public figures, rounded: 290 kt cruise, stall ~100 kt with flaps, a gentle transport's bank and climb; Vr 1.15 × and approach 1.3 × the
            //   stall as the A-10's (CE-13138); ⚠ the runs are a mid-weight aircraft's; the turnaround half an hour. It carries no weapon: only the dispenser
            builder
                .WithFlight(TkbEntityTypes.Cargo_C130, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
                {
                    MaxSpeedMps = 165f, CruiseSpeedMps = 150f, StallSpeedMps = 50f, MaxBankDeg = 30f, ClimbMps = 9f, TurnRateDeg = 6f,
                    EnduranceSeconds = 36000f, ContactRadiusM = 3f, BodyRadiusM = 3f, BodyHeightM = 5f, HoverHeightM = 300f,
                    RotateSpeedMps = 58f, ApproachSpeedMps = 65f, GlideDeg = 3f, TakeOffRunM = 1000f, LandingRunM = 700f, TaxiSpeedMps = 8f, TurnaroundSeconds = 1800f,
                })
                .WithCombat(TkbEntityTypes.Cargo_C130, c =>
                {
                    c.MaxHealth = 900;
                    c.BlastSusceptibility = 0.8f;
                    c.ArmorFront = 4; c.ArmorSide = 3; c.ArmorRear = 2; c.ArmorTop = 2;
                    c.EyeHeight = 1f;
                    c.SensorRange = 5000;
                    c.Weapons.Add(Dispenser(flares: 90, chaff: 90));
                })
                .WithBehavior(TkbEntityTypes.Cargo_C130, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop);
            // ⭐ CE-3621 (Buried_And_Moving E3) — the C-130H's HOLD and FLIGHT DECK are a moving building (assets/buildings/c130-hold.building.json): men walk its
            //   decks (paths aboard, E2); its closed hull hides its riders, not the aircraft (CE-3786)
            tkbDb.GetByType(TkbEntityTypes.Cargo_C130)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "c130-hold" });
            // ⭐ CE-3622 — it CARRIES: passenger seats to the wire maximum (no crew seat — its flying is abstract, as a car's driver is). Without a carrier it had no
            //   PassengerBuffer, so the openings' arbiter never saw it: its ramp stood closed for ever and nothing could lower it
            //   ⭐ CE-13159 (Airborne Insertion §11.11) — each seat has a PLACE forward of the two cargo platforms, and the two para doors are its exits
            tkbDb.GetByType(TkbEntityTypes.Cargo_C130)!.AddDescriptor(HerculesSeats());
            // ⭐ CE-3785 — its REAR RAMP has a SHAPE (the CargoPlane class's opening 1, "ramp_rear", overridden by id): hinged at the hold floor's aft edge (−5.6, 0, −1.65 —
            //   the layout's frameZ), 3.2 m long and 3.1 wide, opening AFT (facing 180°) and turning down until its lip meets the ground (C-5; ⚠ design: the floor is 1.05 m above
            //   the ground (CE-12042, unreal-ig's model), so the lowered ramp lies at ~19° to the ground). Up it closes the hold's open rear; down men walk off it (the LCM's bow ramp, CE-3749)
            tkbDb.GetByType(TkbEntityTypes.Cargo_C130)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 1, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 8f, Socket = "ramp_rear",
                    HingeX = -5.6f, HingeY = 0f, HingeZ = -1.65f, LengthM = 3.2f, WidthM = 3.1f, DownDegrees = 120f, FacingDegrees = 180f },   // ⭐ 3.1 (the model's underside strips): the closed ramp spans the 3.08 m between the hull walls' inner faces — no slits either side
                    // ⭐ CE-13159 (R-4433 R-3) — the two PARA DOORS, just forward of the ramp's hinge (the hold template's openings 2 and 3). ⛔ No seat role: a role opens a door for everyone who boards or leaves, and
                    //   parked its sill is 1 m up — only the drop opens them (CE-13163)
                    new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 2, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Door, OpenSeconds = 3f, Socket = "door_para_left" },
                    new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 3, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Door, OpenSeconds = 3f, Socket = "door_para_right" } },
            });
            DroneLauncher(tkbDb, TkbEntityTypes.Truck_DroneLauncher, fpvs: 6);      // ⭐ CE-13090 (DW-31)
            DroneLauncher(tkbDb, TkbEntityTypes.Heli_UH60_DroneCarrier, fpvs: 4);   // ⭐ CE-13090 (DW-31)
            // ⭐⭐ CE-2188 / CE-1111 (BS-1-DESIGN §5.4c) — the crewed aircraft with a brain carry a flare / chaff DISPENSER as their last
            //   weapon mount (Dispenser, below): the UH-60s, the AH-64, the A-10. ⚠ The F-16 and the C-130 had no combat block and no
            //   brain (nothing could release their flares), so they carry none yet.
            DefineSelfPropelledHowitzer(builder);   // ⭐ Indirect fire IF-1 (I8)
            DefineBulldozer(builder);               // ⭐ CE-6006 — the engineering dozer
            DefineMineClearer(builder);             // ⭐ CE-4624 (MS-T4, MF-9) — the mine-clearing vehicle: plough / flail / line charge
            DefineBridgeLayers(builder);            // ⭐ CE-4693 (BL-S3 / BL-S4) — the assault bridge layer and the floating-bridge engineer
            DefineFlameTank(builder);               // ⭐ CE-3486 (flame FL-2) — the M67 flame tank
            DefineIgModelVehicles(builder, tkbDb);  // ⭐ CE-3816 — the ten vehicles unreal-ig has models for
            DefineIgModelBoatsDronesVehicles(builder, tkbDb);   // ⭐ CE-13187 — USVs, frigates, drones, ground vehicles, the V-22

            // ⭐ IF-1 (I8, FM-1) — the ARTILLERY BATTERY: a body-less commander unit (class ArtilleryUnit 11.1.*.4) whose roster is its guns;
            //   a Strike to it resolves to ArtilleryUnitStrike (the behaviour lane's battery play). Three M109s, placed by hand (no auto spawn).
            builder
                .DefineVehicle(TkbEntityTypes.Unit_ArtilleryBattery, "Artillery Battery")
                .WithVisual(TkbEntityTypes.Unit_ArtilleryBattery, v => { v.SymbolCode = "SFGPUCF---E----"; v.ColorHex = "#0000FF"; v.Scale = 1.2f; })
                .WithFaction(TkbEntityTypes.Unit_ArtilleryBattery, 1)
                .WithBehavior(TkbEntityTypes.Unit_ArtilleryBattery)
                .AsComposite(TkbEntityTypes.Unit_ArtilleryBattery, comp =>
                {
                    comp.Subordinates.Add(new TkbChildSlot { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Sph_M109), Count = 3, Designation = TacticalDesignation.Wingman });
                    comp.Echelon = "Company";   // a battery is a company-level echelon
                    comp.AutoCreateChildren = false;
                })
                .AsLandUnit(TkbEntityTypes.Unit_ArtilleryBattery, Hrot.Core.Tkb.UnitArm.Artillery, UnitedStates);   // 11.1.225.4.5.1

            // Tactical graphic: area overlay
            var areaTemplate = new TkbTemplate("TacGraphic_Area", TkbEntityTypes.TacGraphic_Area);
            // TKB-014 (Phase 6): ECS components will be injected by translators.
            areaTemplate.AddDescriptor(new MapGraphicDef());   // ⭐ CE-2324 — drawn, not a body
            tkbDb.Register(areaTemplate);

            // Tactical graphic: route entity (ROUTES1-T003)
            // RoutePlan (managed) is added by RouteTkbExtensions.ApplyRoutePlanToBlueprint()
            // in Phase 6 via translator.
            var routeTemplate = new TkbTemplate("TacGraphic_Route", TkbEntityTypes.TacGraphic_Route);
            // TKB-014 (Phase 6): ECS components will be injected by translators.
            routeTemplate.AddDescriptor(new MapGraphicDef());   // ⭐ CE-2324 — the insurgents shot at one ("Avenue E north")
            tkbDb.Register(routeTemplate);

            // ⭐ CE-2324 — a fire line: the third tactical graphic, until now with no template (so nothing could mark it)
            var fireLine = new TkbTemplate("TacGraphic_FireLine", TkbEntityTypes.TacGraphic_FireLine);
            fireLine.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(fireLine);

            // ⭐ Buildings Stage 5b — a terrain door (📄 docs/DESIGN_Building_Interiors.md §3j). A bare template like the two above:
            //   its state (DoorState) and key (TerrainObjectKey) arrive with the creation request on the creator and through the
            //   EntityDoorState descriptor everywhere else — nothing for a TKB translator to inject.
            tkbDb.Register(new TkbTemplate("Door", TkbEntityTypes.Door));

            // ⭐ CE-3216 (W-0) — the scenario's World Environment: a bare template like the door's — its ScenarioClock arrives with the
            //   creation request on the creator and through dtScenarioClock everywhere else. No SimTransform: it is nowhere.
            tkbDb.Register(new TkbTemplate("World Environment", TkbEntityTypes.WorldEnvironment));
            // ⭐ rules S1-a (DESIGN_Scenario_Rules §00.8) — an Objective: a positionless entity with a BRAIN and no body — it runs one objective
            //   behaviour (params in the scenario record) and keeps ObjectiveStatus. Cannot move, shoot or interact; never in the palette.
            var objective = new TkbTemplate("Objective", TkbEntityTypes.Objective);
            objective.AddDescriptor(new BehaviorProfileDto
            {
                SimTier     = Fdp.Toolkit.Behavior.BehaviorConstants.SimTierTactical,
                BrainTier   = Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBTree,
                CanMove     = false,
                CanShoot    = false,
                CanInteract = false,
                Faction     = ForceId.Neutral,
            });
            tkbDb.Register(objective);
            // ⭐ rules S2-c — a Trigger: the same shape as the Objective (a brain, no body), running the one `Trigger` behaviour (§10.11)
            var trigger = new TkbTemplate("Trigger", TkbEntityTypes.Trigger);
            trigger.AddDescriptor(new BehaviorProfileDto
            {
                SimTier     = Fdp.Toolkit.Behavior.BehaviorConstants.SimTierTactical,
                BrainTier   = Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBTree,
                CanMove     = false,
                CanShoot    = false,
                CanInteract = false,
                Faction     = ForceId.Neutral,
            });
            tkbDb.Register(trigger);
            // ⭐ CE-13449 — the control marker: the same bodiless brain, standing somewhere (the dispatch's and the crimes' places come from its position)
            var marker = new TkbTemplate("Control Marker", TkbEntityTypes.ControlMarker);
            marker.AddDescriptor(new BehaviorProfileDto
            {
                SimTier     = Fdp.Toolkit.Behavior.BehaviorConstants.SimTierTactical,
                BrainTier   = Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBTree,
                CanMove     = false,
                CanShoot    = false,
                CanInteract = false,
                Faction     = ForceId.Neutral,
            });
            tkbDb.Register(marker);
            // ⭐ CE-3216 S1 (W-1) — a Weather Region: an area like TacGraphic_Area; its outline, position and WeatherConditions arrive with
            //   the request on the creator and on their descriptors everywhere else.
            var weather = new TkbTemplate("Weather Region", TkbEntityTypes.WeatherRegion);
            weather.AddDescriptor(new MapGraphicDef());   // ⭐ CE-2324 — an area, not a body
            tkbDb.Register(weather);
            // ⭐ macros S3a ③ (SR-178) — a Scenario Macro instance marker: a bare template like the World Environment's, but it HAS a position (a
            //   SimTransform arrives with the request, SR-70) and a DIS type (Kind 5, Category 90 — the ScenarioMacro class) so the map draws it.
            tkbDb.Register(new TkbTemplate("Scenario Macro", TkbEntityTypes.ScenarioMacro) { DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.ScenarioMacro) });
            // ⭐ CE-3235 (B-13, AW-8) — a Stone Source: an area like the Weather Region; its template names what a hand takes there
            var stones = new TkbTemplate("Stone Source", TkbEntityTypes.StoneSource);
            stones.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ItemSourceDto { Ammo = TkbEntityTypes.Munition_Stone, UpTo = 5 });
            stones.AddDescriptor(new MapGraphicDef());   // ⭐ CE-2324 — an area, not a body (ItemSources.At reads the world, not the grid)
            tkbDb.Register(stones);
            // ⭐ Player Join S2-b (D-11) — a Spawn Area: an area like the Stone Source; SpawnArea { Side, FacingDeg } is added when it is drawn.
            var spawnArea = new TkbTemplate("Spawn Area", TkbEntityTypes.SpawnArea);
            spawnArea.AddDescriptor(new MapGraphicDef());   // an area, not a body
            tkbDb.Register(spawnArea);
            // ⭐ Player Join S2-a (D-10) — a Deploy Role: a bare template like Traffic's; its DeployRole is added when it is placed.
            tkbDb.Register(new TkbTemplate("Deploy Role", TkbEntityTypes.DeployRole));
            // ⭐ Initial state S4 — a named / oriented Point: a map graphic, not a body; its name and pose arrive with the creation request.
            var point = new TkbTemplate("Point", TkbEntityTypes.Point);
            point.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(point);
            // ⭐ Terrain authoring U-2 — a placed terrain block / feature: a map graphic (no body); TerrainBlock / TerrainFeature are added when it is placed (TerrainBirth).
            var terrainBlock = new TkbTemplate("Terrain Block", TkbEntityTypes.TerrainBlock);
            terrainBlock.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(terrainBlock);
            var terrainFeature = new TkbTemplate("Terrain Feature", TkbEntityTypes.TerrainFeature);
            terrainFeature.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(terrainFeature);
            // ⭐ CE-4624 (minefields §3a, MS-T1) — the MINEFIELD: one authored entity per field (DIS 5.0.0.91, class "Minefield"), a map graphic like a terrain feature;
            //   its Minefield component and its ONE EditablePolyline outline arrive when it is placed / loaded (the mines are derived, never entities).
            var minefield = new TkbTemplate("Minefield", TkbEntityTypes.Minefield) { DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Minefield) };
            minefield.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(minefield);
            // ⭐ CE-10004 (air combat AC-10, R-10013) — the AIR ARENA: an authored stage (a map graphic like the minefield); its AirArena component
            //   arrives when it is placed / loaded (ui's picker row, R-1060, keys on this type)
            var airArena = new TkbTemplate("Air Arena", TkbEntityTypes.AirArena);
            airArena.AddDescriptor(new MapGraphicDef());
            tkbDb.Register(airArena);
            // ⭐ CE-11034 (R-11014, AM-2) — an Ambience Layer: a bare template like the World Environment's — its Ambience arrives with the creation request on the creator and through
            //   dtAmbience everywhere else; a positioned layer also gets a SimTransform with the request. Positionless = heard everywhere. Never in the palette until slice 2's picker row.
            tkbDb.Register(new TkbTemplate("Ambience Layer", TkbEntityTypes.AmbienceLayer));
            // ⭐ AQ93 R-4021 — the scenario's traffic settings: a bare template like the World Environment's; its TrafficDemand arrives with
            //   the creation request. No SimTransform: it is nowhere.
            var traffic = new TkbTemplate("Traffic", TkbEntityTypes.TrafficDemand);
            traffic.AddDescriptor(new Fdp.Toolkit.Traffic.TrafficDemandDto());   // ⭐ AQ93 S2 — makes the Traffic ownership group apply
            tkbDb.Register(traffic);
            // ⭐ CE-3530 (marksmanship §25.1 BR-9b) — a course controller: a bare template like Traffic's; its CourseDefinition arrives with the
            //   creation request (the course macro). No SimTransform: it is nowhere. CourseDto makes the Muscle group apply (CourseProgress).
            var course = new TkbTemplate("Course", TkbEntityTypes.Course);
            course.AddDescriptor(new Fdp.Toolkit.Combat.CourseDto());
            tkbDb.Register(course);
            // ⭐ AQ93 R-4038 — a SUMO car's replica: the TYPE only (like an obstacle — ⛔ no TkbMasterDto, so it is not in the Add Entity
            //   picker, and ⛔ no VehicleParametersDto, so no car kinematics fights the mirror that poses it). Its collider comes with it.
            tkbDb.Register(new TkbTemplate("SUMO car", TkbEntityTypes.TrafficCar) { DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.TrafficCar) });

            RegisterObstacles(tkbDb);
        }

        /// <summary>
        /// ⭐ CE-3136 P-7a (O4, R-242) — the four starter STATIC OBSTACLES: terrain made of a wall-library material
        /// (📄 docs/DESIGN_Peek_And_Fire.md §9). ⚠ The sizes and the car-body material are starter values to tune (§3c).
        /// ⭐ CE-1037 — public so a host with a smaller catalogue (the editor test harness) registers THESE, never a copy.
        /// </summary>
        public static void RegisterObstacles(TkbDatabase tkbDb)
        {
            // ⭐ CE-3148 — every obstacle states its DIS type (they drew the magenta unknown-type box): the parked car is a car
            //   (1.1.0.81, the civilian car's), the rest are cultural features (5 — no domain pinned: an unnamed level is a rail failure)
            // ⭐ R-1067 (CE-6557) — each obstacle's DIS is its own row in BuiltInDisTypes (SISO cultural features, domain 1)
            // ⭐ T-2 (CE-4429 G-3) — the sizes and materials are the CLUTTER table's (Fdp.Toolkit.Terrain.ClutterTypes): a baked clutter item and the live obstacle of the same name are one box of one material
            // ⭐ CE-6003 (city battle O-1, Peek and Fire §9.9) — every obstacle is DESTRUCTIBLE; MaxHealth in Fdp.Toolkit.Combat.ObstacleDamage's unit
            //   (100 per kg of explosive at contact): a concrete block takes a 6 kg contact charge (the 8 kg demolition charge removes it; a 120 mm
            //   mortar round, 3 kg, needs two direct hits; an 81 mm, five), a sandbag wall 3 kg, a parked car 1.5 kg (one tank HE round), a crate
            //   0.6 kg. ⚠ Starter values to tune, like the sizes.
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.Car,           TkbEntityTypes.Obstacle_Car,     maxHealth: 150f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.SandbagWall,   TkbEntityTypes.Obstacle_SandbagWall, maxHealth: 300f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.ConcreteBlock, TkbEntityTypes.Obstacle_ConcreteBlock, maxHealth: 600f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.Crate,         TkbEntityTypes.Obstacle_Crate, maxHealth: 60f);
            // ⭐ CE-5010 (TE-5, R-4264) — the clutter-only boxes as obstacle types, from the SAME ClutterTypes entries. ⚠ Starter MaxHealth values (the unit above): a barrel 50, a jersey barrier 400, a guard booth 120 — to tune.
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.Barrel,        TkbEntityTypes.Obstacle_Barrel, maxHealth: 50f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.JerseyBarrier, TkbEntityTypes.Obstacle_JerseyBarrier, maxHealth: 400f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.GuardBooth,    TkbEntityTypes.Obstacle_GuardBooth, maxHealth: 120f);
            // ⭐ CE-3473 — the FILLED drums (the empty one is 8820): ~200 kg of water / ~350 kg of sand absorb a blast better than an empty shell. ⚠ Starter values.
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.BarrelWater,   TkbEntityTypes.Obstacle_BarrelWater, maxHealth: 150f);
            RegisterObstacle(tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.BarrelSand,    TkbEntityTypes.Obstacle_BarrelSand, maxHealth: 250f);
            // ⭐ CE-6005 (city battle O-2, Peek and Fire §9.10) — the WRECK of a heavy vehicle: a box of car-body (sight 0) sized per instance from
            //   the hulk, as tough as a concrete block (the 8 kg charge or a blade clears it); and the heavy types that leave one (tanks, the IFV —
            //   a light car stays as it is). A host whose smaller catalogue lacks a type skips it.
            RegisterObstacle(tkbDb, "Wreck", TkbEntityTypes.Obstacle_Wreck, 6.5f, 3.4f, 2.4f, "car-body", maxHealth: 600f);
            RegisterBridges(tkbDb);   // ⭐ CE-4692 BL-1
            // ⭐ CE-3723 (DESIGN_Link_Traversal LT-12 B) — the PLACED LADDER: Length 0.5 m (off the wall), Width 0.6 m, Height = its REACH 7 m (an assault / builder's extension ladder
            //   reaches a two-storey eave); timber; destructible (100 hp: a grenade at its foot takes it away — the obstacle blast law). ⚠ Design values, not sourced.
            tkbDb.Register(LadderTemplate());
            // ⭐ CE-3613 / CE-3617 (underground stage D, §7.6a) — the lift car (1.5 m/s, called) and the tunnel train car (8 m/s, a shuttle: 12 s at each station)
            tkbDb.Register(CarTemplate("Lift Car", TkbEntityTypes.LiftCar, "lift-cabin", new Fdp.Toolkit.Terrain.TrackDto { Kind = Fdp.Toolkit.Terrain.TrackKind.Vertical, SpeedMps = 1.5f, DoorSeconds = 2f }));
            tkbDb.Register(CarTemplate("Train Car", TkbEntityTypes.TrainCar, "train-car", new Fdp.Toolkit.Terrain.TrackDto { Kind = Fdp.Toolkit.Terrain.TrackKind.Path, SpeedMps = 8f, DwellSeconds = 12f, DoorSeconds = 2f }));
            foreach (long heavy in new[] { TkbEntityTypes.Tank_M1Abrams, TkbEntityTypes.Tank_T72, TkbEntityTypes.IFV_Bradley, TkbEntityTypes.IFV_Puma, TkbEntityTypes.Tank_T72B3 })
                if (tkbDb.TryGetByType(heavy, out var vehicle) && vehicle.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WreckObstacleDto>() == null)
                    vehicle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WreckObstacleDto { ObstacleType = TkbEntityTypes.Obstacle_Wreck });
        }

        /// <summary>
        /// ⭐ <c>CE-13294</c> / <c>CE-13296</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.1) — the ambulance, the news van, the three civil
        /// helicopters and the four STATION posts. A station is a small static MARKER (0.6 × 0.6 m, no physical body, no health — CE-3920) with <c>Gen.Station</c>, a stock (<c>Gen.DroneStock</c>, the ONE stock)
        /// and launch offsets (<c>Gen.DroneHq</c>, = its bay point). Crew seats carry PRESETS, so one creation request brings the vehicle and its crew (WS-4).
        /// ⚠ All figures are STARTER design values, not sourced: sizes, health, speeds, stocks, beds, the pads (the building template decides).
        /// </summary>
        private static void EmergencyServices(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            const byte Civil = 3;
            // ⭐ no police officer type yet (§19.1): a civilian man stands for him (and the news and helicopter crews) until one exists
            const long Crew = TkbEntityTypes.Civilian_AdultMale;
            const long Medic = TkbEntityTypes.Civilian_Paramedic;   // ⭐ CE-3924 — the ambulance's two
            static SeatDto Sit(Fdp.Toolkit.Behavior.Components.SeatRole role, float x, float y, float z, long startWith = 0L)
                => new() { Role = role, X = x, Y = y, Z = z, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, StartWith = startWith };
            void Emergency(long type, Fdp.Toolkit.Tkb.Domain.EmergencyService service)
            {
                var t = tkbDb.GetByType(type)!;
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.EmergencyServiceDto { Service = service });
                if (service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Police) t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.SecondaryStandOffDto());   // ⭐ CE-13321 (SP-4)
                // ⭐ CE-13297 (§6g) — its beacon: one more light group beside its class's (id 9, merged by id), ⛔ not the aircraft's light_beacon
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleLightsDto
                {
                    Lights = { new() { Id = 9, Kind = Fdp.Toolkit.Tkb.Domain.LightKind.EmergencyBeacon, Socket = "light_emergency" } },
                });
            }

            // ── the ground vehicles: a van's box (Sprinter class), a soft skin, a driver and his partner up front ──
            void Van(long type, string name, string color, float mass, float length, float width, float height, Fdp.Toolkit.Tkb.Domain.CarrierDefDto seats)
                => builder
                    .DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SNGPEVC--------"; v.ColorHex = color; v.ShowLabel = true; v.BodyStyle = nameof(Fdp.Toolkit.Tkb.Domain.CarBodyStyle.Van); })
                    .WithPhysics(type, p =>
                    {
                        p.Mass = mass; p.Length = length; p.Width = width; p.Height = height;
                        p.MaxSpeed = 30f; p.MaxSpeedRev = 5f; p.Acceleration = 2.5f; p.TurnRate = 30f; p.Mobility = TerrainMobility.Wheeled;
                        p.Preset = CarKinem.Core.VehicleClass.PersonalCar;
                    })
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 5; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                        c.MaxHealth = 320; c.BlastSusceptibility = 1f; c.MobilityKillBelowFraction = 0.6f; c.EyeHeight = 1.9f; c.SensorRange = 500;
                    })
                    .WithCarrier(type, seats)
                    .WithFaction(type, Civil)
                    .WithBehavior(type)
                    .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));

            var ambulance = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            ambulance.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 1.31f, 0.48f, 1.08f, Medic));
            ambulance.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1.31f, -0.48f, 1.08f, Medic));   // ⭐ CE-13418 — the cab's two, as the IG measured them
            ambulance.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -0.8f, 0.4f, 1.0f));
            ambulance.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -0.8f, -0.4f, 1.0f));
            // ⭐ CE-3924 — unreal-ig's Type II van: 5.90 long, 2.62 high; the width stays the BODY's (their 2.76 is over the mirrors)
            Van(TkbEntityTypes.Truck_Ambulance, "Ambulance", "#F5F5F5", 3_800, 5.9f, 2.2f, 2.62f, ambulance);
            Emergency(TkbEntityTypes.Truck_Ambulance, Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance);
            // ⭐⭐ CE-13409, CE-13418 (docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §6h) — a type's DOORS: the IG boarding lab's points, timings and headings (VehicleDoors), from its seats' places.
            //   A car of PassengerSeats(4) + the driver: 0 beside him · 1 back right · 2 back middle · 3 back left · 4 the driver
            void FourDoors(long type, float width, Fdp.Toolkit.Tkb.Domain.BoardingStyle style, float frontHinge, float rearHinge)
            {
                var seats = tkbDb.GetByType(type)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!.Seats;
                tkbDb.GetByType(type)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
                {
                    Openings =
                    {
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontLeft, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, style, frontHinge, width, seats[4].X, seats[4].Y, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 4),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontRight, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, style, frontHinge, width, seats[0].X, seats[0].Y, null, 0),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearLeft, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft, style, rearHinge, width, seats[3].X, seats[3].Y, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 3),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearRight, Fdp.Toolkit.Tkb.Domain.DoorName.RearRight, style, rearHinge, width, seats[1].X, seats[1].Y, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1, 2),
                    },
                });
            }
            // ⭐⭐ CE-13470 (unreal-ig, lc-showcase-traffic-accident: the wrecked pickup's driver "materialized next to car") — the pickups' cab: the driver's door at the front left (0), the front right one (1) nobody's seat.
            //   The class Car's rear doors go: a pickup has none. Who stands in the bed climbs over its side
            foreach (long pickup in new[] { TkbEntityTypes.Pickup_Toyota, TkbEntityTypes.Technical_Hmg, TkbEntityTypes.Technical_Atgm, TkbEntityTypes.Technical_Dshk, TkbEntityTypes.Technical_Minigun, TkbEntityTypes.Technical_Zu23 })
                tkbDb.GetByType(pickup)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
                {
                    Openings =
                    {
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontLeft, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.95f, 1.9f, 0.25f, 0.42f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontRight, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.95f, 1.9f, 0.25f, -0.42f, null),
                        new() { Id = Hrot.Core.Tkb.VehicleDoors.RearLeft, Remove = true }, new() { Id = Hrot.Core.Tkb.VehicleDoors.RearRight, Remove = true },
                    },
                });
            // ⭐ CE-3924 (NOTE_UnrealIg_To_Backend_City_Models ②A) — its two REAR LEAVES: opening 0 the LEFT (+y), 1 the RIGHT, the IG's part ids. The class Car's openings are
            //   1 (driver's door), 2 (front right), 3 (one rear door): the leaves take 0 and 1, ⭐ CE-13418 the cab's two doors 2 (left) and 3 (right), the IG kit's
            tkbDb.GetByType(TkbEntityTypes.Truck_Ambulance)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings =
                {
                    Hrot.Core.Tkb.VehicleDoors.RearLeaf(0, -2.95f, 1.0f, -3.95f, 0.35f, 1.5f, 2, 3), Hrot.Core.Tkb.VehicleDoors.RearLeaf(1, -2.95f, -1.0f, -3.95f, -0.35f, 1.5f, 2, 3),
                    Hrot.Core.Tkb.VehicleDoors.Side(2, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 1.95f, 2.2f, 1.31f, 0.48f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0),
                    Hrot.Core.Tkb.VehicleDoors.Side(3, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 1.95f, 2.2f, 1.31f, -0.48f, null, 1),
                },
            });

            var newsVan = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            newsVan.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 1.3f, 0.45f, 1.15f, Crew));
            newsVan.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1.3f, -0.45f, 1.15f, Crew));
            Van(TkbEntityTypes.Car_NewsVan, "News van", "#3A6EA5", 3_000, 5.3f, 2.0f, 2.5f, newsVan);
            Emergency(TkbEntityTypes.Car_NewsVan, Fdp.Toolkit.Tkb.Domain.EmergencyService.News);
            tkbDb.GetByType(TkbEntityTypes.Car_NewsVan)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto   // ⭐ CE-13409 — a crew of two up front; the rear door is nobody's seat
            {
                Openings =
                {
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontLeft, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 1.85f, 2.0f, 1.3f, 0.45f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0),
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontRight, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 1.85f, 2.0f, 1.3f, -0.45f, null, 1),
                    new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 2, Remove = true },   // the class's front right: it is 1 here
                },
            });

            // ── ⭐ CE-3924 (②B) — the CITY POLICE CAR: a US cruiser (unreal-ig's 5.30 × 2.18 × 1.64), the police Defender's skin, seats and crew presets ──
            // ⭐ CE-13444 (T-8) — ONE body, two types: the police cruiser and the TAXI differ in colour, crew and roof light only
            void CityCar(long type, string name, string color, long driverSeat, long frontSeat, Fdp.Toolkit.Behavior.Components.SeatRole frontRole = Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, string? task = null)
            {
                var cruiser = Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(4);
                // ⭐ CE-13351 (§19.1) — a police car is crewed by POLICEMEN, not the civil vehicles' civilian Crew: 📐 ir-dispatch, two civilians fled the blast instead of ringing it
                cruiser.Seats[0] = cruiser.Seats[0] with { Role = frontRole, X = 0.02f, Y = -0.40f, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, StartWith = frontSeat };   // ⭐ CE-13409 — he had no place; hips 0.60 m up (the IG measured the cushion on its mesh, step 2): at 0.75 a man's head was through a sedan's roof
                // ⭐ CE-13375 (D3) — the back seat: seats 1–3 sit behind the cage (a prisoner takes the last free one)
                cruiser.Seats[1] = cruiser.Seats[1] with { X = -0.92f, Y = -0.40f, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };
                cruiser.Seats[2] = cruiser.Seats[2] with { X = -0.92f, Y = 0f, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };
                cruiser.Seats[3] = cruiser.Seats[3] with { X = -0.92f, Y = 0.40f, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };
                cruiser.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 0.02f, Y = 0.40f, Z = 0.60f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, StartWith = driverSeat });
                builder
                    .DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SNGPEVC--------"; v.ColorHex = color; v.ShowLabel = true; v.BodyStyle = nameof(Fdp.Toolkit.Tkb.Domain.CarBodyStyle.Sedan); })
                    .WithPhysics(type, p =>
                    {
                        p.Mass = 1_900; p.Length = 5.30f; p.Width = 2.18f; p.Height = 1.64f;
                        p.MaxSpeed = 45f; p.MaxSpeedRev = 6f; p.Acceleration = 4f; p.TurnRate = 35f; p.Mobility = TerrainMobility.Wheeled;
                        p.Preset = CarKinem.Core.VehicleClass.PersonalCar;
                    })
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 5; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                        c.MaxHealth = 300; c.BlastSusceptibility = 1f; c.MobilityKillBelowFraction = 0.6f; c.EyeHeight = 1.3f; c.SensorRange = 500;
                    })
                    .WithCarrier(type, cruiser)
                    .WithFaction(type, Civil)
                    .WithBehavior(type, defaultTask: task)
                    .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
                FourDoors(type, 2.18f, Fdp.Toolkit.Tkb.Domain.BoardingStyle.Sit, 0.95f, -0.20f);   // ⭐ CE-13409
            }
            CityCar(TkbEntityTypes.Car_PoliceCruiser, "Police cruiser", "#2A4B8D", driverSeat: TkbEntityTypes.Security_Patrol, frontSeat: TkbEntityTypes.Security_Patrol);
            Emergency(TkbEntityTypes.Car_PoliceCruiser, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police);
            CityCar(TkbEntityTypes.Car_Taxi, "Taxi", "#F2C230", driverSeat: Crew, frontSeat: 0L, frontRole: Fdp.Toolkit.Behavior.Components.SeatRole.Commander, task: Hrot.Map.Definitions.Behavior.BehaviorNames.TaxiDriver);   // ⭐ CE-13444 — a civilian at the wheel; T-6: the seat beside him is no PASSENGER seat, so a fare sits in the back, the right-hand (kerb) side first
            tkbDb.GetByType(TkbEntityTypes.Car_Taxi)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleLightsDto
            {
                Lights = { new() { Id = 10, Kind = Fdp.Toolkit.Tkb.Domain.LightKind.TaxiSign, Socket = "light_taxi" } },   // ⭐ T-7 — ⛔ no EmergencyServiceDto: a taxi is no emergency vehicle
            });
            tkbDb.GetByType(TkbEntityTypes.Car_Taxi)!.AddDescriptor(new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = "passenger", Weight = 0f });
            // ⭐⭐ CE-13446 B-5 — the HOUSEHOLD CAR: a civilian at the wheel, its default task CarTrip (it reads its own TripLeg); ⛔ SUMO never spawns one of its own (weight 0)
            CityCar(TkbEntityTypes.Urban_HouseholdCar, "Household car", "#7F8C99", driverSeat: Crew, frontSeat: 0L, task: Hrot.Map.Definitions.Behavior.BehaviorNames.CarTrip);
            tkbDb.GetByType(TkbEntityTypes.Urban_HouseholdCar)!.AddDescriptor(new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = "passenger", Weight = 0f });   // ⭐ an ordinary car to SUMO (SumoSharp knows no "taxi" class); ⛔ SUMO never spawns one of its own (T-8)
            FourDoors(TkbEntityTypes.Car_DefenderPolice, 2.04f, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.85f, -0.15f);
            FourDoors(TkbEntityTypes.Car_ArmedResponse, 2.04f, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.85f, -0.15f);
            tkbDb.GetByType(TkbEntityTypes.Truck_FireEngine)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                // its own seat order (unreal-ig's fire truck note): 0 front right · 1 back left · 2 back right · 3 back middle · 4 the driver
                Openings =
                {
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontLeft, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.Climb, 1.75f, 2.64f, 1.18f, 0.49f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 4),
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontRight, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.Climb, 1.75f, 2.64f, 1.18f, -0.49f, null, 0),
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearLeft, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.Climb, 0.75f, 2.64f, 0.25f, 0.49f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1),
                    Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearRight, Fdp.Toolkit.Tkb.Domain.DoorName.RearRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.Climb, 0.75f, 2.64f, 0.25f, -0.49f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 2, 3),
                },
            });
            // ⭐ CE-13418 ⑤ — the HMMWV, every variant (DIS 1.1.225.6.1): its passenger seats 0 back left · 1 back right · 2 front right, 5 the driver, 6 an observer's front right. The man in the roof ring (3)
            //   goes by the back right door: no door's clip ends standing in a hatch, so it ends on the back seat, and he stands up from there
            foreach (long hmmwv in new[] { TkbEntityTypes.Truck_HMMWV, TkbEntityTypes.Truck_HMMWV_NoCrew, TkbEntityTypes.Truck_HMMWV_Observer, TkbEntityTypes.Truck_HMMWV_Rws, TkbEntityTypes.Truck_HMMWV_Cabin,
                                          TkbEntityTypes.Truck_HMMWV_CabinRws, TkbEntityTypes.Ew_DroneJammer, TkbEntityTypes.Truck_DroneLauncher })
            {
                var backRight = Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearRight, Fdp.Toolkit.Tkb.Domain.DoorName.RearRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, -0.10f, 2.16f, -0.63f, -0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1);
                backRight.Roles.Add(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner);
                backRight.Seats.Add(3);   // ⭐ CE-13447 DB-19 — the gunner: down into the cab and out by this door, and in the same way
                bool observer = hmmwv == TkbEntityTypes.Truck_HMMWV_Observer;
                tkbDb.GetByType(hmmwv)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
                {
                    Openings =
                    {
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontLeft, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.95f, 2.16f, 0.30f, 0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 5),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.FrontRight, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 0.95f, 2.16f, 0.30f, -0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Commander, observer ? new[] { 2, 6 } : new[] { 2 }),
                        Hrot.Core.Tkb.VehicleDoors.Side(Hrot.Core.Tkb.VehicleDoors.RearLeft, Fdp.Toolkit.Tkb.Domain.DoorName.RearLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, -0.10f, 2.16f, -0.63f, 0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 0), backRight,
                    },
                });
            }

            // ⭐ CE-13296 — the police car, the fire engine (the CE-13296 emergency types that exist) and SUMO's type list (weight 0: never random demand)
            Emergency(TkbEntityTypes.Car_DefenderPolice, Fdp.Toolkit.Tkb.Domain.EmergencyService.Police);
            Emergency(TkbEntityTypes.Car_ArmedResponse, Fdp.Toolkit.Tkb.Domain.EmergencyService.ArmedResponse);   // ⭐ CE-13391
            Emergency(TkbEntityTypes.Truck_FireEngine, Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire);
            foreach (var type in new[] { TkbEntityTypes.Car_DefenderPolice, TkbEntityTypes.Truck_FireEngine, TkbEntityTypes.Truck_Ambulance, TkbEntityTypes.Car_PoliceCruiser })
                builder.WithTraffic(type, new Fdp.Toolkit.Traffic.TrafficVehicleDto { VClass = "emergency", Weight = 0f });

            // ── the civil helicopters: a light utility airframe on skids; pilot and crewman preset, two seats behind ──
            void Helicopter(long type, string name, string color, Fdp.Toolkit.Tkb.Domain.EmergencyService service, float length, float rotor, float height, float maxSpeed,
                            Fdp.Toolkit.Tkb.Domain.CarrierDefDto? carrier = null, float skidFront = 1.4f, float skidRear = -1.0f, float skidSide = 1.0f, float turnRadius = 40f)
            {
                var body = new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                    Length = length, Width = rotor, Height = height, BodyCentreZ = height * 0.5f,
                    GroundContacts =
                    {
                        new() { Name = "skid left front",  X = skidFront, Y = skidSide,  Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                        new() { Name = "skid left rear",   X = skidRear,  Y = skidSide,  Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                        new() { Name = "skid right front", X = skidFront, Y = -skidSide, Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                        new() { Name = "skid right rear",  X = skidRear,  Y = -skidSide, Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid },
                    },
                };
                DefineAircraft(builder, type, name, "SNAPCH---------", color, Hrot.Core.Tkb.BuiltInDisTypes.Of(type), body);
                var seats = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
                if (carrier != null) seats = carrier;
                else
                {
                seats.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 1.6f, -0.45f, 1.2f, Crew));       // the pilot
                seats.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 1.6f, 0.45f, 1.2f, Crew));     // the crewman / medic / cameraman
                seats.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 0.4f, 0.5f, 1.1f));
                seats.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 0.4f, -0.5f, 1.1f));
                }
                builder
                    .WithCarrier(type, seats)
                    .WithFaction(type, Civil)
                    .WithCombat(type, c =>
                    {
                        c.MaxHealth = 500; c.BlastSusceptibility = 0.9f;
                        c.ArmorFront = 3; c.ArmorSide = 2; c.ArmorRear = 2; c.ArmorTop = 2;
                    })
                    .WithBehavior(type)
                    .WithFlight(type, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                    {
                        MaxSpeedMps = maxSpeed, ClimbMps = 8f, TurnRateDeg = 40f, EnduranceSeconds = 7200f,
                        ContactRadiusM = 0.5f, BodyRadiusM = 1f, BodyHeightM = 3.3f, HoverHeightM = 30f, TurnRadiusM = turnRadius, AccelMps2 = 3.5f,
                    })
                    .WithSignatures(type, Heard(RotorRange, SoundSourceClass.Rotor))
                    .WithRadarCrossSection(type, 2f);
                Emergency(type, service);
            }
            Helicopter(TkbEntityTypes.Heli_AirAmbulance, "Air ambulance (H135)", "#D8D83A", Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, 12.2f, 10.4f, 3.9f, 65f);
            Helicopter(TkbEntityTypes.Heli_Police,       "Police helicopter (H135)", "#2A4B8D", Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, 12.2f, 10.4f, 3.9f, 65f);
            Helicopter(TkbEntityTypes.Heli_News,         "News helicopter (AS350)", "#C0392B", Fdp.Toolkit.Tkb.Domain.EmergencyService.News, 11.0f, 10.7f, 3.3f, 60f);
            // ⭐ CE-13409 (Vehicle Appearance §6h) — their doors: the cockpit's, right (the pilot, seat 0) and left (seat 1), and a side door each side for the two seats behind. ⚠ Beside the CABIN, not the rotor disc the type's width is
            const float CabinWidthM = 1.9f;
            foreach (var type in new[] { TkbEntityTypes.Heli_AirAmbulance, TkbEntityTypes.Heli_Police, TkbEntityTypes.Heli_News })
            {
                const Fdp.Toolkit.Tkb.Domain.BoardingStyle Step = Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp;
                var pilot = Hrot.Core.Tkb.VehicleDoors.Side(1, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Step, 2.1f, CabinWidthM, 1.6f, -0.45f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0);
                var crewman = Hrot.Core.Tkb.VehicleDoors.Side(3, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Step, 2.1f, CabinWidthM, 1.6f, 0.45f, Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 1);
                tkbDb.GetByType(type)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
                {
                    Openings =
                    {
                        pilot, Hrot.Core.Tkb.VehicleDoors.Side(2, Fdp.Toolkit.Tkb.Domain.DoorName.SideLeft, Step, 0.9f, CabinWidthM, 0.4f, 0.5f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 2),
                        crewman, Hrot.Core.Tkb.VehicleDoors.Side(4, Fdp.Toolkit.Tkb.Domain.DoorName.SideRight, Step, 0.9f, CabinWidthM, 0.4f, -0.5f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 3),
                    },
                });
            }

            // ⭐ CE-13465 (Everyday Calls §17.3c) — the Bell H-13, unreal-ig's measured frame (NOTE_UnrealIg_To_Coordinator_Bell_H13_Helicopter): the pilot on the right behind the glass; on the left, in the open
            //   door, a SNIPER in a FIRING seat (the motorcycle pillion's kind: his own rifle, inside the arc — abeam to the left, never across the nose or the tail)
            const float H13SeatX = 3.00f, H13SeatY = 0.28f, H13SeatZ = 0.95f, H13DoorX = 3.10f, H13DoorY = 1.15f;
            var h13 = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            h13.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, H13SeatX, -H13SeatY, H13SeatZ, Crew));
            h13.Seats.Add(Sit(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, H13SeatX, H13SeatY, H13SeatZ, TkbEntityTypes.Infantry_Sniper) with { Exposed = true, TraverseMinDeg = 25f, TraverseMaxDeg = 155f });
            Helicopter(TkbEntityTypes.Heli_BellH13, "Marksman helicopter (Bell H-13)", "#8FA39B", Fdp.Toolkit.Tkb.Domain.EmergencyService.Marksman, 9.98f, 9.16f, 2.84f, 38f,
                       h13, skidFront: 4.40f, skidRear: 1.63f, skidSide: 1.12f, turnRadius: 15f);
            OpeningDto H13Door(byte id, Fdp.Toolkit.Tkb.Domain.DoorName name, float side, Fdp.Toolkit.Behavior.Components.SeatRole role, int seat)
                => Hrot.Core.Tkb.VehicleDoors.Side(id, name, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 3.6f, 1.36f, H13SeatX, side * H13SeatY, role, seat) with { PointX = H13DoorX, PointY = side * H13DoorY };
            tkbDb.GetByType(TkbEntityTypes.Heli_BellH13)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings =
                {
                    H13Door(1, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, -1f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0),
                    H13Door(2, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, 1f, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 1),
                },
            });

            // ── the STATION posts (D-2): a post at the bay; its bay point 3.5 m ahead of it (the post stands at the bay's back wall) ──
            void Station(long type, string name, Fdp.Toolkit.Tkb.Domain.EmergencyService service, bool pad, params (long Type, int Count)[] stock)
            {
                builder
                    .DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SNGPI----------"; v.ColorHex = "#8A2BE2"; v.ShowLabel = true; })
                    .WithFaction(type, Civil)
                    .WithBehavior(type, service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Taxi ? Hrot.Map.Definitions.Behavior.BehaviorNames.TaxiDispatch : null)   // ⭐ CE-13444 — a taxi station takes calls by itself
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
                // ⭐ CE-13444 (T-4) — a TAXI station's bay is INSIDE its garage (the post stands 1 m before the door): its cars are made and put away behind the shut door (GarageNodes)
                float bayAhead = service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Taxi ? -4.5f : 3.5f;
                var t = tkbDb.GetByType(type)!;
                // ⭐ CE-3920 — a MARKER, not an obstacle: no WithPhysics (no VehicleParams, no locomotion ⇒ no hull, no avoidance) and no WithCombat
                //   (the combat translator gives every combat platform a collider, 2.5 m by default) ⇒ no body at all, like a named Point: it has no
                //   health and a round passes it. Its SIZE only (the map symbol, the look).
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                    Length = 0.6f, Width = 0.6f, Height = 1.2f, BodyCentreZ = 0.6f,
                });
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StationDto
                {
                    Service = service, BayForwardM = bayAhead, BayLeftM = 0f,
                    Pad = pad ? new Fdp.Toolkit.Tkb.Domain.StationPadDto { ForwardM = 0f, LeftM = -10f, HeightM = 10f } : null,   // ⚠ starter: the template decides
                });
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = bayAhead, LaunchSideM = 0f });
                if (service == Fdp.Toolkit.Tkb.Domain.EmergencyService.Police) t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.SecondaryStandOffDto());   // ⭐ CE-13321 (SP-4)
                var held = new Fdp.Toolkit.Tkb.Domain.DroneStockDto();
                foreach (var (item, count) in stock) held.Entries.Add(new() { Type = item, Count = count });
                t.AddDescriptor(held);
            }
            Station(TkbEntityTypes.Station_Hospital, "Hospital station", Fdp.Toolkit.Tkb.Domain.EmergencyService.Ambulance, pad: true,
                    (TkbEntityTypes.Truck_Ambulance, 4), (TkbEntityTypes.Heli_AirAmbulance, 1));
            Station(TkbEntityTypes.Station_Fire, "Fire station", Fdp.Toolkit.Tkb.Domain.EmergencyService.Fire, pad: false,
                    (TkbEntityTypes.Truck_FireEngine, 3));
            Station(TkbEntityTypes.Station_Police, "Police station", Fdp.Toolkit.Tkb.Domain.EmergencyService.Police, pad: true,
                    (TkbEntityTypes.Car_PoliceCruiser, 4), (TkbEntityTypes.Heli_Police, 1), (TkbEntityTypes.Car_ArmedResponse, 1));
            Station(TkbEntityTypes.Station_News, "News station", Fdp.Toolkit.Tkb.Domain.EmergencyService.News, pad: false,
                    (TkbEntityTypes.Car_NewsVan, 2), (TkbEntityTypes.Heli_News, 1));
            Station(TkbEntityTypes.Station_Taxi, "Taxi station", Fdp.Toolkit.Tkb.Domain.EmergencyService.Taxi, pad: false,
                    (TkbEntityTypes.Car_Taxi, 4));   // ⭐ CE-13444 (T-3)
            tkbDb.GetByType(TkbEntityTypes.Station_Hospital)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HospitalDto { BedsP1 = 4, BedsP2 = 8, BedsP3 = 20 });

            // ⭐ CE-13439 — the groups a civil station launches: a body-less commander like a squad, of a CIVIL DIS type (11.1.0.<service>.1.1), with no slots (the station
            //   hands it its vehicles) and no squad drills (InertSop: its orders come from the HQ).
            void Crew_(long type, string name, Hrot.Core.Tkb.UnitArm arm)
                => builder
                    .DefineVehicle(type, name)
                    .WithVisual(type, v => { v.IconName = "infantry_squad"; v.SymbolCode = "SNGPEVC--------"; v.ColorHex = "#8A2BE2"; v.Scale = 1.2f; })
                    .WithFaction(type, Civil)
                    .WithBehavior(type, defaultSop: Hrot.Map.Definitions.Behavior.BehaviorNames.InertSop)
                    .AsComposite(type, comp => { comp.Echelon = "Team"; comp.AutoCreateChildren = false; })
                    .AsLandUnit(type, arm, Fdp.Core.DisCodes.Country.Other);
            Crew_(TkbEntityTypes.Unit_PolicePatrol, "Police patrol", Hrot.Core.Tkb.UnitArm.Police);
            Crew_(TkbEntityTypes.Unit_FireCrew, "Fire crew", Hrot.Core.Tkb.UnitArm.FireService);
            Crew_(TkbEntityTypes.Unit_AmbulanceCrew, "Ambulance crew", Hrot.Core.Tkb.UnitArm.Medical);
            Crew_(TkbEntityTypes.Unit_NewsCrew, "News crew", Hrot.Core.Tkb.UnitArm.CivilOrganisation);
        }

        /// <summary>
        /// ⭐ <c>CE-4692</c> BL-1 (📄 docs/designs/engineering/DESIGN_Bridge_Laying.md §0, §9 Q-6) — the LAID BRIDGES: walkable-deck static obstacles (Length = the span between the deck
        /// ends, Width = the deck, Height = the deck above the bank; a ramp at each end at the authored 1 : 4). ⚠ PLACEHOLDER figures, said: an assault span of 18 m × 4 m, 1.2 m
        /// above the bank; a floating span of 60 m × 4.5 m, 0.6 m above the bank. Destructible by the obstacle blast law (100 hp per kg at contact): 600 hp, a concrete block's ⇒ the 8 kg demolition charge
        /// at the deck. Q-6 replaces them with sourced values in BL-S3. Cultural-feature DIS kind: the terrain mesh draws the deck (no entity kit for a bridge).
        /// </summary>
        private static void RegisterBridges(TkbDatabase tkbDb)
        {
            // ⭐ CE-4693 (Q-6) — the SOURCED spans (the placeholders were 18 m and 60 m): the Wolverine's 26 m deck; the floating span as long as its longest gap (an
            //   ESTIMATE, said — a laid floating span's ObstacleShape is its river's width, BL-20). The deck heights stay terrain's.
            RegisterBridge(tkbDb, "Assault bridge",  TkbEntityTypes.Obstacle_AssaultBridge,  26f,  4f,   1.2f, maxHealth: 600f);
            RegisterBridge(tkbDb, "Floating bridge", TkbEntityTypes.Obstacle_FloatingBridge, 100f, 4.5f, 0.6f, maxHealth: 600f);
        }

        /// <summary>
        /// ⭐ <c>CE-13027</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.1 DW-9…DW-12, §12.2 slice ①) — the DRONE TEAM POST: ONE static, sided entity (R-4409) — a covered
        /// log-and-earth bunker, 6 × 4 × 2.2 m, antennas on its roof, its crew inside (⛔ no operator entities, DW-22). Static: the vehicle composition with no speed (it never
        /// moves, it is still hit, seen and struck like a body). A brain (its HQ behaviour is behaviors' CE-13085; until then it stands). <see cref="Fdp.Toolkit.Tkb.Domain.DroneHqDto"/>
        /// makes it the drone HQ (launch point, the link's station, the repair delay) — and the DW-4 "drone crew" a strike looks for. ⚠ Design values, not sourced: the
        /// armour of 1 m of log and earth over it (a rifle round does nothing; an RPG or an FPV's warhead on the roof does), 800 hp.
        /// </summary>
        /// <summary>
        /// ⭐ <c>CE-13090</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.11 DW-31) — a LAUNCH PLATFORM: an HQ (<c>Gen.DroneHq</c>) with a stock of
        /// <paramref name="fpvs"/> FPVs and the AUTONOMOUS control model — no seats, the mission goes on when the link is lost, the drone recognises its target (DW-25);
        /// the launch is <c>DroneStrikeGroups.Request</c>, the post's path (DW-28: one path, any platform). ⚠ Design values (the swarm scenarios' numbers, §14.11).
        /// </summary>
        private static void DroneLauncher(TkbDatabase tkbDb, long type, int fpvs, Fdp.Toolkit.Tkb.Domain.DroneHqDto? release = null)
        {
            var t = tkbDb.GetByType(type)!;
            t.AddDescriptor(release ?? new Fdp.Toolkit.Tkb.Domain.DroneHqDto());   // ⭐ CE-19028 — release: out of a hatch, one by one
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneControlDto
            {
                Mode = Fdp.Toolkit.Tkb.Domain.DroneControlMode.Autonomous, Seats = 0,
                OnLinkLost = Fdp.Toolkit.Tkb.Domain.DroneLinkLossPolicy.Continue, Recognition = Fdp.Toolkit.Tkb.Domain.DroneRecognition.Onboard,
            });
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = TkbEntityTypes.Drone_Fpv, Count = fpvs } } });
        }

        private static void DroneTeamPost(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            const long type = TkbEntityTypes.Facility_DroneTeamPost;
            builder
                .DefineVehicle(type, "Drone team post")
                .WithVisual(type, v =>
                {
                    v.SymbolCode = "SFGPUUS--------";   // 2525B ground unit (a team position); the map draws it from its type
                    v.ColorHex = "#5A4A32";             // log and earth
                    v.Scale = 1f;
                })
                .WithPhysics(type, p =>
                {
                    p.Mass = 50_000;
                    p.Length = 6f;
                    p.Width = 4f;
                    p.Height = 2.2f;
                    p.MaxSpeed = 0f;          // ⭐ static: it never moves
                    p.Acceleration = 0f;
                    p.TurnRate = 0f;
                    p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 40; c.ArmorSide = 40; c.ArmorRear = 40; c.ArmorTop = 25;   // ⚠ design: 1 m of log and earth (mm RHA equivalent)
                    c.MaxHealth = 800;
                    c.BlastSusceptibility = 0.5f;
                    c.EyeHeight = 2.5f;      // the crew's periscope / camera at the roof
                    c.SensorRange = 1500;
                })
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            tkbDb.GetByType(type)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto());
            // ⭐ CE-13083 (Drone_War §14.3 DW-22 / DW-23) — its CONTROL MODEL: piloted, three pilot seats, the link from the post, a pilot's 0.4 s + 0.7 s (R-4420), the failsafe on loss
            tkbDb.GetByType(type)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneControlDto { Mode = Fdp.Toolkit.Tkb.Domain.DroneControlMode.Piloted, Seats = 3 });
            // ⭐ CE-13088 (Drone_War §14.10 DW-27) — its STOCK: drones as ammunition, launched as a strike group per request (⚠ design values: six FPVs, two recon)
            tkbDb.GetByType(type)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = TkbEntityTypes.Drone_Fpv, Count = 6 }, new() { Type = TkbEntityTypes.Drone_Recon, Count = 2 } },
            });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5121</c> (docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Ferries_And_Cutter.md) — the LCT car ferry (an open car deck and a bow ramp vehicles drive
        /// off), the cruise ferry Cinderella (a garage and a stern ramp, CE-5112) and a cutter with a twin gun turret aft. Sizes, water lines, the deck, the ramp and the
        /// turret are the note's (x forward, y left, z above the WATER LINE). ⚠ DESIGN values, not sourced: speeds, turn and acceleration, armour, health, sensor range,
        /// crew and seat places, the cutter's twin mount (two barrels as one 25 mm with twice the rate).
        /// </summary>
        private static void FerriesAndCutter(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            const float BoatEngineRange = 600f;   // as Boats()
            static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto Afloat(float length, float beam, float draft, float top) => new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                Length = length, Width = beam, Height = top + draft, BodyCentreZ = (top - draft) * 0.5f,
            };
            static SeatDto Stand(Fdp.Toolkit.Behavior.Components.SeatRole role, float x, float y, float z, long startWith = 0L)
                => new() { Role = role, X = x, Y = y, Z = z, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, StartWith = startWith };

            void Ship(long type, string name, string symbol, string color, byte faction, float maxSpeed, float turnRate, float accel, float draft,
                      float length, float beam, float top, int armour, int health, float eyeHeight, CarrierDefDto carrier)
                => builder.DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = symbol; v.ColorHex = color; v.ShowLabel = true; })
                    .WithHull(type, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = maxSpeed, TurnRateDeg = turnRate, AccelMps2 = accel, DraughtM = draft })
                    .WithBodyGeometry(type, Afloat(length, beam, draft, top))
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = armour; c.ArmorSide = armour; c.ArmorRear = armour; c.ArmorTop = 0;
                        c.MaxHealth = health; c.BlastSusceptibility = 0.3f; c.EyeHeight = eyeHeight; c.SensorRange = 3000;
                    })
                    .WithCarrier(type, carrier)
                    .WithSignatures(type, Heard(BoatEngineRange * 2f, SoundSourceClass.WheeledEngine))
                    .WithFaction(type, faction)
                    .WithBehavior(type)
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));

            // ── the LCT car ferry: 65.6 × 11.4, water line 1.65 above the keel, top 10.55. Draught under NavalClasses.ShipDraughtM (4 m) ⇒ a navmesh boat that can
            //    beach like the LCM (not an open-sea hull: its ramp opens anywhere, not only MOORED). Its bridge house aft; passengers stand under the deck over the aft lane
            var lct = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            lct.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -24f, 0f, 7.0f));
            lct.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -24f, -1.5f, 7.0f));
            foreach (float x in new[] { -16f, -14f, -12f, -10f, -8f })
                foreach (float y in new[] { -2.8f, 2.8f })
                    lct.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y, 0.85f));
            Ship(TkbEntityTypes.Ship_CarFerryLct, "Car ferry (LCT)", "SNSP-----------", "#D8D4C8", 3, 5f, 4f, 0.3f, 1.65f, 65.6f, 11.4f, 10.55f, 10, 6000, 9f, lct);
            // ⭐ its CAR DECK (assets/buildings/lct-cardeck.building.json): z +0.85, x −30 … +23.6, ±3.8 — men stand on it and a jeep rides (CarrySystem / MarkAboard)
            tkbDb.GetByType(TkbEntityTypes.Ship_CarFerryLct)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "lct-cardeck" });
            // ⭐ the BOW RAMP. DownDegrees is measured from VERTICAL (OpeningDto): 105° = 15° below level, the note's "35° from closed" (its closed ramp rises 19.7°);
            //    the lip then lies at (33.0, 0, −1.68) and stops on the ground (C-5)
            tkbDb.GetByType(TkbEntityTypes.Ship_CarFerryLct)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
                    OpenSeconds = 10f, Socket = "Ramp", HingeX = 23.62f, HingeY = 0f, HingeZ = 0.84f, LengthM = 9.75f, WidthM = 7.6f, DownDegrees = 105f } },
            });

            // ── Cinderella (Viking Line): 191 × 29, draught 6.6 (an OPEN-SEA ship), top 44.8; a garage and a stern ramp; a bridge crew of two, passengers in the garage aft
            var cruise = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            cruise.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 70f, 0f, 24f));
            cruise.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 70f, -1.5f, 24f));
            foreach (float x in new[] { -80f, -78f, -76f, -74f, -72f })
                foreach (float y in new[] { -6.9f, 6.9f })
                    cruise.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y, 2.13f));
            Ship(TkbEntityTypes.Ship_CruiseFerry, "Cruise ferry (Cinderella)", "SNSP-----------", "#F2F2F2", 3, 11f, 1.5f, 0.1f, 6.6f, 191f, 29f, 44.8f, 12, 30000, 30f, cruise);
            // ⭐ CE-5112 — its GARAGE (assets/buildings/cinderella-garage.building.json): floor z +2.13, x −90.70 … +40, ±13
            tkbDb.GetByType(TkbEntityTypes.Ship_CruiseFerry)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "cinderella-garage" });
            // ⭐ the STERN RAMP (the note: the IG cut and hinged the transom door). DownDegrees is from VERTICAL: 91° = 0.8° below level, the lip at (−99.82, 0, +1.97) —
            //    on a quay 2 m above the water (sparse-sea-mini's harbour); ⛔ not the IG's 95° (lip +1.34, under that quay), and far inside the note's 97.7° (84° from
            //    closed) past which the door cuts the stern lip. ⚠ closed it is drawn vertical (CE-5122); the model's door leans 13.7° aft
            tkbDb.GetByType(TkbEntityTypes.Ship_CruiseFerry)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, FacingDegrees = 180f, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
                    OpenSeconds = 20f, Socket = "Ramp", HingeX = -90.70f, HingeY = 0f, HingeZ = 2.13f, LengthM = 9.12f, WidthM = 19.3f, DownDegrees = 91f } },
            });

            // ── ⭐ CE-19040 (NOTE_UnrealIg_To_Backend_Damen_LSV) — the DAMEN LSV: 68.7 × 10.2, draught 3.0 (⚠ assumed by the note), top 11.2; a bridge crew of two. Under
            //    NavalClasses.ShipDraughtM ⇒ a navmesh boat; a 60 m ship's speed and turn (the small ship's). Its main deck (assets/buildings/damen-lsv-deck.building.json): z +3.7, x −4 … +18
            var lsv = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            lsv.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -8f, 0f, 9f, TkbEntityTypes.Infantry_Rifleman));
            lsv.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -8f, 1.5f, 9f, TkbEntityTypes.Infantry_Officer));
            Ship(TkbEntityTypes.Ship_DamenLsv, "Landing / support ship (Damen LSV)", "SFSPCU---------", "#7A8086", 1, 8f, 4f, 0.25f, 3.0f, 68.7f, 10.2f, 11.2f, 10, 6000, 10f, lsv);
            tkbDb.GetByType(TkbEntityTypes.Ship_DamenLsv)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "damen-lsv-deck" });
            // ⭐ CE-19038 (DESIGN_Gangway §1a; NOTE_UnrealIg_To_Acro_Lsv_Deck_And_Gangway ②) — her GANGWAY, port side: 5.0 × 1.5 m, 1.7 m down to a 2.0 m quay (it stops where its lip meets the
            //    ground; 112° from vertical = 1.9 m down at most). Its gap in the port rail is the template's
            tkbDb.GetByType(TkbEntityTypes.Ship_DamenLsv)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, FacingDegrees = 90f, Gangway = true, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger },
                    OpenSeconds = 5f, Socket = "Gangway", HingeX = 0f, HingeY = 5.06f, HingeZ = 3.7f, LengthM = 5.0f, WidthM = 1.5f, DownDegrees = 112f } },
            });

            // ── the CUTTER: 26 × 7.5, draught 0.9, top 10.8; a twin gun turret aft, resting and facing AFT, traverse ±150° about astern (30° … 330°), elevation −5 … +60°
            const long cutter = TkbEntityTypes.Ship_Cutter;
            builder.DefineVehicle(cutter, "Coast guard cutter")
                .WithVisual(cutter, v => { v.SymbolCode = "SFSPCP---------"; v.ColorHex = "#E4E6E8"; v.ShowLabel = true; })
                .WithHull(cutter, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 13f, TurnRateDeg = 10f, AccelMps2 = 1f, DraughtM = 0.9f })
                .WithBodyGeometry(cutter, Afloat(26f, 7.5f, 0.9f, 10.8f))
                .WithCombat(cutter, c =>
                {
                    c.ArmorFront = 8; c.ArmorSide = 6; c.ArmorRear = 6; c.ArmorTop = 4;
                    c.MaxHealth = 1500; c.BlastSusceptibility = 0.4f; c.EyeHeight = 6f; c.SensorRange = 4000;
                    c.Weapons.Add(new WeaponMount
                    {
                        // the twin mount as one 25 mm with twice the Bradley's rate; the muzzle on the centre line between the barrels
                        WeaponType = "25mm_M242", Ammunition = 800, Range = 2500, RateOfFire = 400, Penetration = 60, DamagePerHit = 60, DispersionMils = 1.5f, FireOnMove = true,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_25mmApdsT), Category = WeaponCategory.Autocannon, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(3.6f, 0f, 0f),
                    });
                })
                // the note's ring (−8.55, 0, 2.65) and trunnion (−9.40, 0, 3.90) with the guns facing AFT ⇒ 0.85 ahead of the ring in the turret's own frame
                .WithTurrets(cutter, new TurretDto
                {
                    PivotX = -8.55f, PivotY = 0f, PivotZ = 2.65f, TrunnionX = 0.85f, TrunnionZ = 1.25f,
                    TraverseMinDeg = 30f, TraverseMaxDeg = 330f, ElevationMinDeg = -5f, ElevationMaxDeg = 60f,
                    TraverseRateDegPerSec = 40f, ElevationRateDegPerSec = 30f,
                })
                .WithCarrier(cutter, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 3f, 0f, 4.0f, TkbEntityTypes.Infantry_Rifleman),
                        Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 3f, -1f, 4.0f, TkbEntityTypes.Infantry_Officer),
                    },
                })
                .WithSignatures(cutter, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, CannonReport))
                .WithFaction(cutter, 1)
                .WithBehavior(cutter)
                .WithDisType(cutter, Hrot.Core.Tkb.BuiltInDisTypes.Of(cutter));

            // ── ⭐ CE-3908 (NOTE_UnrealIg_To_Backend_Tankers_Feeder_Patrol_Boats) — unreal-ig's five ships. The note's frame is HROT's (x forward, y LEFT, z up, origin
            //    mid-length mid-beam on the water line); its seat z is the HIPS, a Stand seat here is the FEET ⇒ hips − 0.95 (each lands on the deck the note gives).
            //    ⚠ DESIGN values, not sourced: the merchants' bridge seats (the note gives none), armour, health, turn and acceleration; speeds are the class's service
            //    speeds (a tanker ~15 kn, a feeder ~12 kn, a patrol boat ~30 kn). The guns: one M2-class 12.7 mm (Hmg) per mount, the turret ring and trunnion the IG's
            const float Hips = 0.95f;
            var suez = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            suez.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -132f, 0f, 26f));
            suez.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -132f, 1.5f, 26f));
            Ship(TkbEntityTypes.Ship_SuezTanker, "Crude tanker (Suezmax)", "SNSP-----------", "#9E3B32", 3, 7.7f, 0.8f, 0.04f, 14.0f, 322f, 40f, 39.9f, 12, 60000, 28f, suez);
            var vlcc = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            vlcc.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -108f, 0f, 32f));
            vlcc.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -108f, 1.5f, 32f));
            Ship(TkbEntityTypes.Ship_Tanker, "Crude tanker (VLCC)", "SNSP-----------", "#2F4F7A", 3, 7.7f, 0.7f, 0.04f, 19.0f, 303.3f, 49.5f, 49.8f, 12, 60000, 34f, vlcc);
            var feeder = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            feeder.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -22f, 0f, 10.5f));
            feeder.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -22f, 1.5f, 10.5f));
            Ship(TkbEntityTypes.Ship_Coaster, "Container feeder (coaster)", "SNSP-----------", "#3F6E4A", 3, 6.2f, 3f, 0.2f, 5.0f, 64f, 14f, 14.2f, 10, 6000, 12f, feeder);

            void PatrolBoat(long type, string name, float length, float beam, float draft, float top, int health, float eye, TurretDto[] turrets, float[] muzzles,
                            CarrierDefDto crew)
                => builder.DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SFSPCP---------"; v.ColorHex = "#6E767E"; v.ShowLabel = true; })
                    .WithHull(type, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 15.4f, TurnRateDeg = length < 20f ? 15f : 12f, AccelMps2 = length < 20f ? 1.2f : 1f, DraughtM = draft })
                    .WithBodyGeometry(type, Afloat(length, beam, draft, top))
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 6; c.ArmorSide = 6; c.ArmorRear = 6; c.ArmorTop = 4;
                        c.MaxHealth = health; c.BlastSusceptibility = 0.6f; c.EyeHeight = eye; c.SensorRange = 3000;
                        for (int i = 0; i < turrets.Length; i++)
                        {
                            var gun = Hmg("12.7mm_M2");
                            gun.TurretIndex = i;
                            gun.MuzzleOffset = new System.Numerics.Vector3(muzzles[i], 0f, 0f);
                            c.Weapons.Add(gun);
                        }
                    })
                    .WithTurrets(type, turrets)
                    .WithCarrier(type, crew)
                    .WithSignatures(type, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, HmgReport))
                    .WithFaction(type, 1)
                    .WithBehavior(type)
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));

            // the 18 m boat: the bow MG's ring (6.09, 0, 2.90), its bore 0.26 above, the muzzle 1.64 ahead; it cannot fire through its own wheelhouse (±150°)
            PatrolBoat(TkbEntityTypes.Boat_Patrol18, "Patrol boat (18 m)", 18f, 5.5f, 1.72f, 7.4f, 800, 4.0f,
                new[] { new TurretDto { PivotX = 6.09f, PivotZ = 2.90f, TrunnionZ = 0.26f, TraverseMinDeg = -150f, TraverseMaxDeg = 150f,
                                        ElevationMinDeg = -10f, ElevationMaxDeg = 70f, TraverseRateDegPerSec = 90f, ElevationRateDegPerSec = 45f } },
                new[] { 1.64f },
                new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,
                    Seats =
                    {
                        Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 2.08f, 0f, 2.41f - Hips, TkbEntityTypes.Infantry_Rifleman),   // 0 the coxswain, at the helm
                        Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, 4.96f, 0f, 2.97f - Hips, TkbEntityTypes.Infantry_Rifleman),   // 1 the bow gunner, behind the MG
                    },
                });
            // the M21: the shielded bow gun's ring (8.88, 0, 2.61), its bore 0.46 above, the muzzle 1.80 ahead; the aft gun (−8.55, 0, 2.59), bore +0.37, FACING AFT —
            // the cutter's convention: its turret frame turned 180°, traverse ±150° about astern (30° … 330°). ⚠ The aft muzzle (1.6, the Hmg's) is not in the note
            var m21 = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            m21.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 1.25f, 0f, 2.60f - Hips, TkbEntityTypes.Infantry_Rifleman));   // 0 the coxswain
            m21.Seats.Add(Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, 7.90f, 0f, 2.79f - Hips, TkbEntityTypes.Infantry_Rifleman));   // 1 the bow gunner
            var aftGunner = Stand(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, -7.60f, 0f, 2.60f - Hips, TkbEntityTypes.Infantry_Rifleman);
            m21.Seats.Add(aftGunner with { FacingDegrees = 180f });                                                                                  // 2 the aft gunner, facing aft
            PatrolBoat(TkbEntityTypes.Boat_PatrolM21, "Patrol boat (M21)", 22f, 5.4f, 2.22f, 7.7f, 1000, 4.0f,
                new[]
                {
                    new TurretDto { PivotX = 8.88f, PivotZ = 2.61f, TrunnionZ = 0.46f, TraverseMinDeg = -150f, TraverseMaxDeg = 150f,
                                    ElevationMinDeg = -10f, ElevationMaxDeg = 70f, TraverseRateDegPerSec = 90f, ElevationRateDegPerSec = 45f },
                    new TurretDto { PivotX = -8.55f, PivotZ = 2.59f, TrunnionZ = 0.37f, TraverseMinDeg = 30f, TraverseMaxDeg = 330f,
                                    ElevationMinDeg = -10f, ElevationMaxDeg = 70f, TraverseRateDegPerSec = 90f, ElevationRateDegPerSec = 45f },
                },
                new[] { 1.80f, 1.6f },
                m21);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13094</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9 W2, NV-5 / NV-8 / NV-11; the numbers are the IG's kits —
        /// docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Boat_Models.md, so HROT and the picture agree) — the four BOATS.
        /// <para>⭐ The frame: the reference point is the boat's centre in plan AT THE WATER LINE (the IG's origin) — HROT places the entity's position ON the
        /// water surface (NV-5: the naval motion model's HullFloat, next slice). Seats and mounts are the IG's numbers with Y negated (the IG's Y is
        /// starboard, HROT's Y is left). The body box runs from the draft below the water line to the top above it.</para>
        /// <para>⭐ Locomotion <c>Surface</c> (the naval domain): ⛔ no ground physics; nothing moves a boat until the naval motion model exists (only the air
        /// domain asks the model table) — a boat placed today floats where it was put.</para>
        /// <para>⚠ DESIGN values, not sourced: armour, health, sensor range, the engines' audible ranges (a boat's motor uses the <c>WheeledEngine</c>
        /// sound class — no boat class exists yet), the AMOS-like mortar's magazine and reload. The landing craft carries 11 troops, not the IG's 24:
        /// the passenger buffer holds 12 seats (<c>PassengerBuffer.Capacity</c>) — widening it is a recorded-state change, asked separately.</para>
        /// </summary>
        private static void Boats(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            const float BoatEngineRange = 600f;   // ⚠ design: twin diesels / outboards over water carry further than a car on land
            static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto Hull(float length, float beam, float draft, float top) => new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,   // the water line is this body's "ground" (the IG's origin)
                Length = length, Width = beam, Height = top + draft,
                BodyCentreZ = (top - draft) * 0.5f,
            };
            static SeatDto Seat(Fdp.Toolkit.Behavior.Components.SeatRole role, float x, float y, float z, Fdp.Toolkit.Tkb.Domain.SeatPose pose, float facing = 0f, long startWith = 0L)
                => new() { Role = role, X = x, Y = -y, Z = z, Pose = pose, FacingDegrees = facing, StartWith = startWith };
            // ⭐ CE-13178 — the same, for a note that already gives y to the LEFT (the small-boats note)
            static SeatDto AtPort(Fdp.Toolkit.Behavior.Components.SeatRole role, float x, float yLeft, float z, Fdp.Toolkit.Tkb.Domain.SeatPose pose, long startWith = 0L)
                => Seat(role, x, -yLeft, z, pose, startWith: startWith);

            // ── the SWIFT boat (PCF Mk I): 15.4 × 4.5, draft 1.25, mast top 7.35; a twin .50 in the tub over the pilot house (seat 1's), a .50 aft (seat 2's) ──
            builder.DefineVehicle(TkbEntityTypes.Boat_Swift, "Swift boat (PCF)")
                .WithVisual(TkbEntityTypes.Boat_Swift, v => { v.SymbolCode = "SFSPCP---------"; v.ColorHex = "#5C6670"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Boat_Swift, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 13f, TurnRateDeg = 12f, AccelMps2 = 1f, DraughtM = 1.25f })   // ⚠ design values (CE-13094 part 2)
                .WithBodyGeometry(TkbEntityTypes.Boat_Swift, Hull(15.4f, 4.5f, 1.25f, 7.35f))
                .WithCombat(TkbEntityTypes.Boat_Swift, c =>
                {
                    c.ArmorFront = 6; c.ArmorSide = 6; c.ArmorRear = 6; c.ArmorTop = 4;   // ⚠ design: an aluminium hull
                    c.MaxHealth = 700; c.BlastSusceptibility = 0.6f; c.EyeHeight = 3.8f; c.SensorRange = 2500;
                })
                .WithCarrier(TkbEntityTypes.Boat_Swift, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,
                    Seats =
                    {
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 4.61f, 0f, 1.52f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, startWith: TkbEntityTypes.Infantry_Rifleman),            // 0 the pilot house
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, 2.72f, 0f, 3.82f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Rifleman),          // 1 the tub's gunner
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, -4.41f, 0f, 1.93f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, 180f, TkbEntityTypes.Infantry_Rifleman),             // 2 the aft gunner, facing aft
                        // 3 the tub's twin .50 (⚠ one M2 weapon system stands for the twin mount), aimed by seat 1: yaw ±150° from the bow
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true, GunnerFires = true,   // ⭐ CE-13148
                                      StartWith = TkbEntityTypes.WeaponSystem_M2Hmg, X = 3.31f, Y = 0f, Z = 3.57f, TraverseMinDeg = -150f, TraverseMaxDeg = 150f },
                        // 4 the aft .50, aimed by seat 2: yaw ±150° from astern (30° … 330°, through 180)
                        new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 2, NeedsGunner = true, GunnerFires = true,   // ⭐ CE-13148
                                      StartWith = TkbEntityTypes.WeaponSystem_M2Hmg, X = -4.90f, Y = 0f, Z = 1.80f, FacingDegrees = 180f, TraverseMinDeg = 30f, TraverseMaxDeg = 330f },
                    },
                })
                .WithSignatures(TkbEntityTypes.Boat_Swift, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, HmgReport))
                .WithFaction(TkbEntityTypes.Boat_Swift, 1)
                .WithBehavior(TkbEntityTypes.Boat_Swift)
                .WithDisType(TkbEntityTypes.Boat_Swift, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Boat_Swift));
            // ⭐ CE-13147 (Fighting_Aboard §11e A) — its DECK: men stand and walk on it (assets/buildings/swift-deck.building.json); up to 6 riders besides the crew (FA-4)
            tkbDb.GetByType(TkbEntityTypes.Boat_Swift)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "swift-deck" });

            // ── the CB90: 15.8 × 4.4, draft 0.9, top 4.3; a turret (ring at −0.99, 1.51) with twin 120 mm mortar barrels (AMOS-like) ──
            builder.DefineVehicle(TkbEntityTypes.Boat_Cb90, "CB90 combat boat")
                .WithVisual(TkbEntityTypes.Boat_Cb90, v => { v.SymbolCode = "SFSPCP---------"; v.ColorHex = "#4E5A56"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Boat_Cb90, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 20f, TurnRateDeg = 25f, AccelMps2 = 2f, DraughtM = 0.9f })   // ⚠ design values (CE-13094 part 2)
                .WithBodyGeometry(TkbEntityTypes.Boat_Cb90, Hull(15.8f, 4.4f, 0.9f, 4.3f))
                .WithCombat(TkbEntityTypes.Boat_Cb90, c =>
                {
                    c.ArmorFront = 10; c.ArmorSide = 8; c.ArmorRear = 8; c.ArmorTop = 6;   // ⚠ design: an aluminium hull with light protection
                    c.MaxHealth = 900; c.BlastSusceptibility = 0.5f; c.EyeHeight = 3.0f; c.SensorRange = 3000;
                    var mortar = IndirectMount("120mm_AMOS", TkbEntityTypes.Munition_120mmMortarHe, Hrot.Core.Tkb.MunitionTkbCatalog.Mortar120mmHeName,
                                               WeaponCategory.Mortar, IndirectArc.Both, -5f, 85f, rounds: 48, rangeM: 7200f, dispersionMils: 3f, reloadSeconds: 4f);   // ⚠ design: twin barrels, the library's 120 mm reach
                    mortar.TurretIndex = 0;
                    mortar.MuzzleOffset = new System.Numerics.Vector3(2.79f, 0f, 0.33f);   // the IG's muzzle (3.52, 2.38) from its trunnion (0.73, 2.05)
                    c.Weapons.Add(mortar);
                })
                .WithTurrets(TkbEntityTypes.Boat_Cb90, new TurretDto
                {
                    PivotX = -0.99f, PivotY = -0.03f, PivotZ = 1.51f, TrunnionX = 1.72f, TrunnionZ = 0.54f,
                    TraverseMinDeg = -180f, TraverseMaxDeg = 180f, ElevationMinDeg = -5f, ElevationMaxDeg = 85f,
                    TraverseRateDegPerSec = 30f, ElevationRateDegPerSec = 15f,
                })
                .WithCarrier(TkbEntityTypes.Boat_Cb90, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 2.76f, -0.38f, 1.54f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, startWith: TkbEntityTypes.Infantry_Rifleman),
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 2.76f, 0.40f, 1.54f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, startWith: TkbEntityTypes.Infantry_Officer),
                    },
                })
                .WithSignatures(TkbEntityTypes.Boat_Cb90, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, Mortar120Report))
                .WithFaction(TkbEntityTypes.Boat_Cb90, 1)
                .WithBehavior(TkbEntityTypes.Boat_Cb90)
                .WithDisType(TkbEntityTypes.Boat_Cb90, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Boat_Cb90));

            // ── the LANDING CRAFT (LCM): 16.1 × 4.9, draft 1.45, tower 3.6; a coxswain and troops standing in the well; a BOW RAMP (an opening) ──
            var lcm = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            lcm.Seats.Add(Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -5.97f, 0f, 1.70f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Rifleman));
            foreach (float x in new[] { 5.13f, 3.63f, 2.13f })
                foreach (float y in new[] { -1.2f, -0.4f, 0.4f, 1.2f })
                    if (lcm.Seats.Count < Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity)
                        lcm.Seats.Add(Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y, 0.27f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand));   // ⭐ CE-13178: a Stand seat is the FEET (CarrierDefDto SeatPose.Stand) — the IG note's hips 1.22 / 2.65 − 0.95
            builder.DefineVehicle(TkbEntityTypes.Boat_LandingCraft, "Landing craft (LCM)")
                .WithVisual(TkbEntityTypes.Boat_LandingCraft, v => { v.SymbolCode = "SFSPCL---------"; v.ColorHex = "#626B66"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Boat_LandingCraft, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 5f, TurnRateDeg = 8f, AccelMps2 = 0.5f, DraughtM = 1.45f })   // ⚠ design values (CE-13094 part 2)
                .WithBodyGeometry(TkbEntityTypes.Boat_LandingCraft, Hull(16.1f, 4.9f, 1.45f, 3.6f))
                .WithCombat(TkbEntityTypes.Boat_LandingCraft, c =>
                {
                    c.ArmorFront = 12; c.ArmorSide = 8; c.ArmorRear = 8; c.ArmorTop = 0;   // ⚠ design: a steel hull, an open well
                    c.MaxHealth = 1000; c.BlastSusceptibility = 0.5f; c.EyeHeight = 3.8f; c.SensorRange = 2000;
                })
                .WithCarrier(TkbEntityTypes.Boat_LandingCraft, lcm)
                .WithSignatures(TkbEntityTypes.Boat_LandingCraft, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine))
                .WithFaction(TkbEntityTypes.Boat_LandingCraft, 1)
                .WithBehavior(TkbEntityTypes.Boat_LandingCraft)
                .WithDisType(TkbEntityTypes.Boat_LandingCraft, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Boat_LandingCraft));
            // ⭐ the BOW RAMP — an opening (CE-4670 VehicleOpenings, replicated as dtVehicleOpenings 243, Progress 0 … 1): ⛔ no new state or wire field.
            //   A man boarding / leaving a passenger seat opens it (its Roles), or an OpeningRequestEvent; ~8 s to lower (⚠ design). The IG turns its ramp
            //   about the hinge at (7.54, 0, 0.27) by the progress. NV-11's ramp LINK (men walk off over it) is W5's (CE-13097).
            // ⭐ CE-3747 (Vehicles_With_Decks H-1, slice B1) — its troop WELL is a deck men stand and walk on (assets/buildings/lcm-well.building.json)
            tkbDb.GetByType(TkbEntityTypes.Boat_LandingCraft)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "lcm-well" });
            tkbDb.GetByType(TkbEntityTypes.Boat_LandingCraft)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 8f, Socket = "Ramp",
                    // ⭐ CE-3746 — unreal-ig's hinge and 95°; length / width read off the 4.9 m beam
                    HingeX = 7.54f, HingeY = 0f, HingeZ = 0.27f, LengthM = 2.6f, WidthM = 3.4f, DownDegrees = 95f } },
            });

            // ── the SPEEDBOAT: 6.7 × 2.1, draft 0.4, top 1.0; a driver and four seated passengers; civilian (neutral) ──
            builder.DefineVehicle(TkbEntityTypes.Boat_Speed, "Speedboat")
                .WithVisual(TkbEntityTypes.Boat_Speed, v => { v.SymbolCode = "SNSP-----------"; v.ColorHex = "#E8E8E8"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Boat_Speed, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 18f, TurnRateDeg = 30f, AccelMps2 = 2.5f, DraughtM = 0.4f })   // ⚠ design values (CE-13094 part 2)
                .WithBodyGeometry(TkbEntityTypes.Boat_Speed, Hull(6.7f, 2.1f, 0.4f, 1.0f))
                .WithCombat(TkbEntityTypes.Boat_Speed, c =>
                {
                    c.ArmorFront = 1; c.ArmorSide = 1; c.ArmorRear = 1; c.ArmorTop = 0;   // ⚠ design: a glass-fibre hull
                    c.MaxHealth = 200; c.BlastSusceptibility = 1f; c.EyeHeight = 1.4f; c.SensorRange = 1500;
                })
                .WithCarrier(TkbEntityTypes.Boat_Speed, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open,
                    Seats =
                    {
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0.61f, 0.40f, 0.32f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit),
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, 0.61f, -0.40f, 0.32f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit),
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -2.09f, 0.5f, 0.32f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit),
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -2.09f, 0f, 0.32f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit),
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -2.09f, -0.5f, 0.32f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit),
                    },
                })
                .WithSignatures(TkbEntityTypes.Boat_Speed, Heard(400f, SoundSourceClass.WheeledEngine))
                .WithFaction(TkbEntityTypes.Boat_Speed, 3)
                .WithBehavior(TkbEntityTypes.Boat_Speed)
                .WithDisType(TkbEntityTypes.Boat_Speed, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Boat_Speed));

            // ── ⭐ CE-13118 (Small_Boat_Raids SR-2) the ASSAULT RHIB, moved to the real US Navy 7 m boat by CE-13178 (NOTE_UnrealIg_To_Backend_Small_Boats §①, the IG's
            //    DA_Boat_RHIB7): 7.87 × 2.68, draught 0.4, mast top 2.08; a coxswain behind the console, a bow 7.62 mm MG worked by the gunner's seat, 9 troops (one squad).
            //    The note's y is HROT's (left), hence AtPort ──
            var rhib = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            rhib.Seats.Add(AtPort(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -1.25f, 0f, 0.13f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Rifleman));   // 0 the coxswain
            rhib.Seats.Add(AtPort(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, 2.05f, 0f, 0.13f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_MachineGunnerPkm));   // 1 the bow gunner
            // 2 the bow MG's mount point, aimed by seat 1: ±120° from the bow (⭐ no seat is inside the arc: the nearest, the men at x 1.6, bear ±138°)
            rhib.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Pintle, OperatedBy = 1, NeedsGunner = true, GunnerFires = true,   // ⭐ CE-13148
                                         StartWith = TkbEntityTypes.WeaponSystem_PintleMg, X = 2.70f, Y = 0f, Z = 1.05f, TraverseMinDeg = -120f, TraverseMaxDeg = 120f });
            foreach (float x in new[] { 1.60f, 0.60f, -0.40f, -1.40f })   // 3 … 10 the troops astride the tubes, port then starboard
                foreach (float y in new[] { 1.00f, -1.00f })
                    rhib.Seats.Add(AtPort(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, x, y, 0.95f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit));
            rhib.Seats.Add(AtPort(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, -2.35f, 0f, 0.80f, Fdp.Toolkit.Tkb.Domain.SeatPose.Sit));   // 11 the ninth, on the engine box
            builder.DefineVehicle(TkbEntityTypes.Boat_AssaultRhib, "Assault RHIB")
                .WithVisual(TkbEntityTypes.Boat_AssaultRhib, v => { v.SymbolCode = "SFSPCU---------"; v.ColorHex = "#3C4148"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Boat_AssaultRhib, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 17f, TurnRateDeg = 35f, AccelMps2 = 3f, DraughtM = 0.4f })   // ⚠ design values (CE-13178: a real 7 m RHIB makes 30-35 kn)
                .WithBodyGeometry(TkbEntityTypes.Boat_AssaultRhib, Hull(7.87f, 2.68f, 0.4f, 2.08f))
                .WithCombat(TkbEntityTypes.Boat_AssaultRhib, c =>
                {
                    c.ArmorFront = 2; c.ArmorSide = 2; c.ArmorRear = 2; c.ArmorTop = 0;   // ⚠ design: a GRP hull and rubber tubes
                    c.MaxHealth = 300; c.BlastSusceptibility = 1f; c.EyeHeight = 2.0f; c.SensorRange = 1500;
                })
                .WithCarrier(TkbEntityTypes.Boat_AssaultRhib, rhib)
                .WithSignatures(TkbEntityTypes.Boat_AssaultRhib, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, MgReport))
                .WithFaction(TkbEntityTypes.Boat_AssaultRhib, 1)
                .WithBehavior(TkbEntityTypes.Boat_AssaultRhib)
                .WithDisType(TkbEntityTypes.Boat_AssaultRhib, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Boat_AssaultRhib));

            // ── ⭐⭐ CE-13178 (NOTE_UnrealIg_To_Backend_Small_Boats §②) the three SMALL INFLATABLES, unarmed: sizes, water lines and seats are the IG's kits
            //    (DA_Boat_Inflatable / _AssaultBoat / _Zodiac), y to the LEFT. ⚠ DESIGN values, not sourced: speeds (rescue ~8, CRRC ~10, fast RIB ~20 m/s),
            //    turn, acceleration, health, sensor range, faction (the rescue boat neutral) ──
            const Fdp.Toolkit.Behavior.Components.SeatRole Helm = Fdp.Toolkit.Behavior.Components.SeatRole.Driver;
            void SmallBoat(long type, string name, string color, byte faction, Fdp.Toolkit.Tkb.Domain.HullParamsDto hull,
                float length, float beam, float draft, float top, float eye, (float X, float Y, float Z)[] seats, int standingHelm = -1, long helmsman = 0)
            {
                var carrier = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
                for (int i = 0; i < seats.Length; i++)
                    carrier.Seats.Add(AtPort(i == 0 ? Helm : Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, seats[i].X, seats[i].Y, seats[i].Z,
                        i == standingHelm ? Fdp.Toolkit.Tkb.Domain.SeatPose.Stand : Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, startWith: i == 0 ? helmsman : 0));
                builder.DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SFSPCU---------"; v.ColorHex = color; v.ShowLabel = true; })
                    .WithHull(type, hull)
                    .WithBodyGeometry(type, Hull(length, beam, draft, top))
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 1; c.ArmorSide = 1; c.ArmorRear = 1; c.ArmorTop = 0;   // ⚠ design: rubber tubes
                        c.MaxHealth = 150; c.BlastSusceptibility = 1f; c.EyeHeight = eye; c.SensorRange = 1500;
                    })
                    .WithCarrier(type, carrier)
                    .WithSignatures(type, Heard(400f, SoundSourceClass.WheeledEngine))
                    .WithFaction(type, faction)
                    .WithBehavior(type)
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            }

            SmallBoat(TkbEntityTypes.Boat_RescueInflatable, "Rescue inflatable", "#B3322C", 3,
                new() { MaxSpeedMps = 8f, TurnRateDeg = 30f, AccelMps2 = 2f, DraughtM = 0.18f },
                4.90f, 2.42f, 0.18f, 0.98f, 1.2f, new[]
                {
                    (-1.35f, -0.93f, 0.55f), (-1.35f, 0.93f, 0.55f),     // 0 the helmsman by the tiller, 1 across from him
                    (-0.62f, 0.35f, 0.32f), (-0.62f, -0.35f, 0.32f),     // the aft thwart
                    (0.75f, 0.35f, 0.32f), (0.75f, -0.35f, 0.32f),       // the forward thwart
                    (0.05f, 0.93f, 0.55f), (0.05f, -0.93f, 0.55f),       // the tubes amidships
                });
            SmallBoat(TkbEntityTypes.Boat_Crrc, "Combat rubber raiding craft (CRRC)", "#3A3E42", 1,
                new() { MaxSpeedMps = 10f, TurnRateDeg = 35f, AccelMps2 = 2.5f, DraughtM = 0.27f },
                4.02f, 1.80f, 0.27f, 0.58f, 1.0f, new[]
                {
                    (-1.25f, -0.68f, 0.41f), (-1.25f, 0.68f, 0.41f),     // 0 the coxswain by the outboard
                    (-0.40f, 0.68f, 0.41f), (-0.40f, -0.68f, 0.41f),
                    (0.45f, 0.68f, 0.41f), (0.45f, -0.68f, 0.41f),
                    (1.25f, 0.62f, 0.45f), (1.25f, -0.62f, 0.45f),       // forward, where the tubes close in
                }, helmsman: TkbEntityTypes.Infantry_Rifleman);   // ⭐ CE-19048 — with its coxswain, as the RHIB: he brings it back once the others are ashore
            SmallBoat(TkbEntityTypes.Boat_FastRib, "Fast RIB", "#4A4F55", 1,
                new() { MaxSpeedMps = 20f, TurnRateDeg = 35f, AccelMps2 = 3.5f, DraughtM = 0.20f },
                4.66f, 1.68f, 0.20f, 1.18f, 1.6f, new[]
                {
                    (-0.95f, 0f, 0.05f),                                 // 0 the driver, standing behind the console — a Stand seat is his FEET (CarrierDefDto SeatPose.Stand): the note's hips 1.00 − 0.95 = the floor
                    (0.20f, 0f, 0.60f), (0.75f, 0f, 0.60f),              // the jockey seats
                    (-1.45f, 0.25f, 0.44f), (-1.45f, -0.25f, 0.44f),     // the stern bench
                    (1.40f, 0.62f, 0.57f), (1.40f, -0.62f, 0.57f),       // the tubes forward
                }, standingHelm: 0);

            // ── ⭐⭐ CE-3899 (NOTE_UnrealIg_To_Backend_Jet_Ski) the two JET SKIS, civilian, unarmed: the same SmallBoat pattern and frame (origin on the water line, y to the LEFT, a Sit
            //    seat's z the rider's hips). Sizes, water lines (the keel's depth) and the three astride seats are the IG kits'; the top is the grips. ⚠ DESIGN values: ~30 m/s flat
            //    out (a real one makes 60-65 kn), quick to turn and to accelerate; ~10 m/s cruising is a driver's choice, not the craft's ──
            SmallBoat(TkbEntityTypes.Boat_JetSki, "Jet ski", "#C0392B", 3,
                new() { MaxSpeedMps = 30f, TurnRateDeg = 60f, AccelMps2 = 4f, DraughtM = 0.27f },
                3.40f, 1.31f, 0.27f, 0.98f, 1.55f, new[]
                {
                    (-0.35f, 0f, 0.78f),                                 // 0 the driver, astride behind the bars
                    (-0.75f, 0f, 0.83f), (-1.05f, 0f, 0.90f),            // 1, 2 passengers astride (the raised rear saddle)
                });
            SmallBoat(TkbEntityTypes.Boat_JetSki2, "Jet ski (swim platform)", "#2E86C1", 3,
                new() { MaxSpeedMps = 30f, TurnRateDeg = 60f, AccelMps2 = 4f, DraughtM = 0.26f },
                3.30f, 1.24f, 0.26f, 0.86f, 1.50f, new[]
                {
                    (-0.35f, 0f, 0.75f),
                    (-0.70f, 0f, 0.78f), (-1.00f, 0f, 0.81f),
                });

            // ── ⭐⭐ CE-3818 the AIRCRAFT CARRIER (USS Enterprise, CVN-65; NOTE_UnrealIg_To_Backend_Carrier_Deck): 342.3 × 43.3 at the water line, draught 11.0, the hull up to the
            //    flight deck at +19.54 — the body a round meets (the island, mast and overhanging deck are not in it; the island stands on the deck as template walls). A bridge
            //    crew of two in the island. ⚠ Design values (speed ~30 kn, a ~750 m turn, no weapons); the DRAUGHT puts it on the ships' navmesh class ──
            builder.DefineVehicle(TkbEntityTypes.Ship_Carrier, "Aircraft carrier (CVN-65)")
                .WithVisual(TkbEntityTypes.Ship_Carrier, v => { v.SymbolCode = "SFSPCLCV-------"; v.ColorHex = "#6B7075"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Ship_Carrier, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 15.5f, TurnRateDeg = 1.2f, AccelMps2 = 0.15f, DraughtM = 11.0f })
                .WithBodyGeometry(TkbEntityTypes.Ship_Carrier, Hull(342.3f, 43.3f, 11.0f, 19.54f))
                .WithCombat(TkbEntityTypes.Ship_Carrier, c =>
                {
                    c.ArmorFront = 40; c.ArmorSide = 60; c.ArmorRear = 40; c.ArmorTop = 40;   // ⚠ design: a thick steel hull and flight deck
                    c.MaxHealth = 60000; c.BlastSusceptibility = 0.1f; c.EyeHeight = 45f; c.SensorRange = 15000; c.RadarRange = 40000;
                })
                .WithCarrier(TkbEntityTypes.Ship_Carrier, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, -44f, 27f, 40f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Rifleman),      // the island's bridge (Seat() negates y ⇒ HROT y −27, starboard)
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, -42f, 27f, 40f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Officer),
                    },
                })
                .WithSignatures(TkbEntityTypes.Ship_Carrier, Heard(BoatEngineRange * 4f, SoundSourceClass.WheeledEngine))
                .WithFaction(TkbEntityTypes.Ship_Carrier, 1)
                .WithBehavior(TkbEntityTypes.Ship_Carrier)
                .WithDisType(TkbEntityTypes.Ship_Carrier, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Ship_Carrier));
            tkbDb.GetByType(TkbEntityTypes.Ship_Carrier)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "cvn65-flight-deck" });

            // ── ⭐ CE-13116 (Small_Boat_Raids SR-4) the SMALL SHIP: 60 × 9.5, draught 3.0, mast top 16; a bridge crew of two; the raid's RHIBs are its STOCK (CE-13109, behaviors' generic
            //    carrier stock) launched beside the hull — ⚠ design values; the IG's model is CE-13119 ──
            builder.DefineVehicle(TkbEntityTypes.Ship_Small, "Small ship (patrol / support)")
                .WithVisual(TkbEntityTypes.Ship_Small, v => { v.SymbolCode = "SFSPCU---------"; v.ColorHex = "#5A6066"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Ship_Small, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 11f, TurnRateDeg = 4f, AccelMps2 = 0.25f, DraughtM = 3.0f })   // ⚠ design values (SR-4)
                .WithBodyGeometry(TkbEntityTypes.Ship_Small, Hull(60f, 9.5f, 3.0f, 16f))
                .WithCombat(TkbEntityTypes.Ship_Small, c =>
                {
                    c.ArmorFront = 10; c.ArmorSide = 10; c.ArmorRear = 10; c.ArmorTop = 8;   // ⚠ design: a steel hull
                    c.MaxHealth = 6000; c.BlastSusceptibility = 0.3f; c.EyeHeight = 10f; c.SensorRange = 8000;
                })
                .WithCarrier(TkbEntityTypes.Ship_Small, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 12f, 0f, 9f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Rifleman),        // the bridge
                        Seat(Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 12f, 1.5f, 9f, Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, startWith: TkbEntityTypes.Infantry_Officer),
                    },
                })
                .WithSignatures(TkbEntityTypes.Ship_Small, Heard(BoatEngineRange * 2f, SoundSourceClass.WheeledEngine))
                .WithFaction(TkbEntityTypes.Ship_Small, 1)
                .WithBehavior(TkbEntityTypes.Ship_Small)
                .WithDisType(TkbEntityTypes.Ship_Small, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Ship_Small));
            // ⭐ CE-3624 (E6) — its DECKS: the weather deck, a cabin below, the companionway stair (assets/buildings/small-ship-decks.building.json)
            tkbDb.GetByType(TkbEntityTypes.Ship_Small)!.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = "small-ship-decks" });
            // ⭐ CE-13111 (W&B §10.11; behaviors, a cross-lane edit) — its BOATS: the one carrier stock (NV-16, CE-13109) and the launch point (DroneHqs.LaunchPointOf) ahead of the
            //   bow (hull 60 m ⇒ the bow 30 m ahead). ⚠ Design values: four RHIBs; ⏳ the launch point BESIDE the hull (B2) — later
            tkbDb.GetByType(TkbEntityTypes.Ship_Small)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 45f });
            tkbDb.GetByType(TkbEntityTypes.Ship_Small)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneStockDto
            {
                Entries = new() { new() { Type = TkbEntityTypes.Boat_AssaultRhib, Count = 4 } },
            });
        }

        /// <summary>⭐ <c>CE-3613</c> / <c>CE-3617</c> (§7.6a TR-1) — a car on a track: its cabin (a <see cref="Fdp.Toolkit.Terrain.DeckLayoutDto"/>), its track (<see cref="Fdp.Toolkit.Terrain.TrackDto"/>).
        /// ⛔ No TkbMasterDto: never a sided unit in the picker's units.</summary>
        private static TkbTemplate CarTemplate(string name, long type, string cabin, Fdp.Toolkit.Terrain.TrackDto track)
        {
            var t = new TkbTemplate(name, type);
            t.DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(type);
            t.AddDescriptor(new Fdp.Toolkit.Terrain.DeckLayoutDto { Template = cabin });
            t.AddDescriptor(track);
            return t;
        }

        private static TkbTemplate LadderTemplate()
        {
            var t = new TkbTemplate("Ladder", TkbEntityTypes.Obstacle_Ladder);
            t.DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Obstacle_Ladder);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StaticObstacleDto
            {
                Length = 0.5f, Width = 0.6f, Height = 7f, Material = "timber", MaxHealth = 100f, Kind = Fdp.Toolkit.Terrain.ObstacleKind.Ladder,
            });
            return t;
        }

        private static void RegisterBridge(TkbDatabase tkbDb, string name, long type, float span, float width, float deckHeight, float maxHealth)
        {
            var t = new TkbTemplate(name, type);
            t.DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(type);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StaticObstacleDto
            {
                Length = span, Width = width, Height = deckHeight, Material = "steel-plate", MaxHealth = maxHealth, Kind = Fdp.Toolkit.Terrain.ObstacleKind.WalkableDeck,
            });
            tkbDb.Register(t);
        }

        private static void RegisterObstacle(TkbDatabase tkbDb, Fdp.Toolkit.Terrain.ClutterTypes.Type type, long tkbType, float maxHealth)
            => RegisterObstacle(tkbDb, type.Name, tkbType, type.Length, type.Width, type.Height, type.Material, maxHealth);

        private static void RegisterObstacle(TkbDatabase tkbDb, string name, long type, float length, float width, float height, string material,
                                             float maxHealth)
        {
            var t = new TkbTemplate(name, type);
            t.DisType = Hrot.Core.Tkb.BuiltInDisTypes.Of(type);   // ⭐ R-1067 · ⭐ CE-3148 — the TYPE only: ⛔ no TkbMasterDto, which would list an obstacle in the Add Entity picker as a sided unit
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StaticObstacleDto { Length = length, Width = width, Height = height, Material = material, MaxHealth = maxHealth });
            tkbDb.Register(t);
        }

        /// <summary>The PATRIOT launchers' mount — the radar SAM's launcher and fire control (⚠ RadarSam_Launcher stands for PAC-2: 4 missiles, 8 km; its radar is abstracted into the
        /// vehicle). ⭐ CE-13187 — the S-400 launcher uses it too.</summary>
        private static void PatriotLauncher(NedTkbBuilder builder, long type, float turretX, float turretZ, byte faction = 1)
            => builder
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 300; c.BlastSusceptibility = 0.8f; c.EyeHeight = 4f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "RadarSam_Launcher", Ammunition = 4, Range = 8000, RateOfFire = 30,
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.RadarSamLibraryName),
                        AimSeconds = 2f, FireOnMove = false, MuzzleVelocity = 800f,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_RadarSamMissile),
                        Category = WeaponCategory.Sam, TurretIndex = 0, RoundsInFlight = 2, SalvoIntervalS = 2f,
                        MuzzleOffset = new System.Numerics.Vector3(3.0f, 0f, 0.3f),
                    });
                    c.SensorRange = 3000;
                    c.RadarRange = 8000;
                })
                .WithTurrets(type, new TurretDto { PivotX = turretX, PivotZ = turretZ, TrunnionX = 0.4f,
                    ElevationMinDeg = 0f, ElevationMaxDeg = 85f, TraverseRateDegPerSec = 30f, ElevationRateDegPerSec = 20f })
                .WithFaction(type, faction)
                .WithBehavior(type, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine, LauncherReport))
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));

        /// <summary>
        /// ⭐⭐ <c>CE-3816</c> (NOTE_UnrealIg_To_Backend_New_Vehicle_Models; 🔒 user: "tell the HROT about the new models we have so they could extend their entity description") —
        /// the TEN vehicles unreal-ig has models for, each a copy of its nearest existing type: the two tanks (M1 / T-72), the Jaguar (an armoured car), the two Patriot launchers
        /// and the TRM radar truck (the radar SAM), the CH-47 and MH-6 (the UH-60), the RAH-66 (the AH-64) and the Cessna 172 (the C-130's flight, civil). Sizes, pivots and muzzles
        /// are the note's (its frame: the origin on the ground under the middle, so the aircraft are GroundCentre-referenced). Weapons are existing catalog rounds; all other
        /// numbers are design values.
        /// <para>⭐ The box is the BODY a round meets, not the note's overall size (which counts gun barrel, antennas, masts and outriggers): ground vehicles = hull length, width over the
        /// running gear, height to the turret / body roof (public figures). Aircraft follow their kit's convention (the UH-60's, the F-16's): WIDTH = rotor diameter or wing span —
        /// the kit's fuselage is a fraction of it (0.14 utility, 0.07 attack helicopter) and blades never collide — and a helicopter's LENGTH is chosen so the colliding parts
        /// (0.86 of the box) span the note's fuselage length.</para>
        /// </summary>
        private static void DefineIgModelVehicles(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto OnGround(float length, float width, float height, float centreX = 0f) => new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                Length = length, Width = width, Height = height, BodyCentreX = centreX, BodyCentreZ = height * 0.5f,
            };

            // ── the LEOPARD 2 — the M1's figures and weapons (the Rh-120 fires the same 120 mm rounds), the note's size and pivots ──
            builder
                .DefineVehicle(TkbEntityTypes.Tank_Leopard2, "Leopard 2")
                .WithVisual(TkbEntityTypes.Tank_Leopard2, v => { v.SymbolCode = "SFGPUCIZ-------"; v.ColorHex = "#4B5A3A"; v.Scale = 1.2f; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Tank_Leopard2, p =>
                {
                    p.Mass = 62_000; p.Length = 7.72f; p.Width = 3.95f; p.Height = 2.64f;
                    p.MaxSpeed = 20f; p.MaxSpeedRev = 12f; p.Acceleration = 2.5f; p.TurnRate = 15f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Tank_Leopard2, c =>
                {
                    c.ArmorFront = 600; c.ArmorSide = 350; c.ArmorRear = 200; c.ArmorTop = 60; c.ArmorFrontCe = 900; c.ArmorSideCe = 450; c.ArmorBottom = 50;
                    c.MaxHealth = 3000; c.BlastSusceptibility = 0f; c.EyeHeight = 2.7f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "120mm_M256", Ammunition = 42, Range = 3000, RateOfFire = 6, Penetration = 650, DamagePerHit = 1200,
                        Category = WeaponCategory.TankGun, TurretIndex = 0, AimSeconds = 3.5f, DispersionMils = 0.3f,
                        MuzzleOffset = new System.Numerics.Vector3(3.2f, 0f, 0f),
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_120mmApfsds),
                        Loadout = TankLoadout(TkbEntityTypes.Munition_120mmApfsds, 20, 10, 12),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));
                    c.Weapons.Add(SmokeDischargers(tubes: 16, salvos: 2));
                    c.SensorRange = 8000;
                })
                .WithTurrets(TkbEntityTypes.Tank_Leopard2, new TurretDto { PivotX = -0.6f, PivotZ = 1.65f, TrunnionX = 2.2f, TrunnionZ = 0.1f,
                    ElevationMinDeg = -9f, ElevationMaxDeg = 20f, TraverseRateDegPerSec = 40f, ElevationRateDegPerSec = 10f })
                .WithFaction(TkbEntityTypes.Tank_Leopard2, 1)
                .WithBehavior(TkbEntityTypes.Tank_Leopard2, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Tank_Leopard2, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, TankGunReport))
                .WithDisType(TkbEntityTypes.Tank_Leopard2, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tank_Leopard2));

            // ── the T-62A — the T-72's copy, older: thinner armour, a 115 mm (⚠ the 125 mm round stands in: the catalogue has no 115 mm), no smoke dischargers ──
            builder
                .DefineVehicle(TkbEntityTypes.Tank_T62A, "T-62A")
                .WithVisual(TkbEntityTypes.Tank_T62A, v => { v.SymbolCode = "SHGPUCIZ-------"; v.ColorHex = "#8B0000"; v.Scale = 1.1f; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Tank_T62A, p =>
                {
                    p.Mass = 40_000; p.Length = 6.63f; p.Width = 3.25f; p.Height = 2.40f;
                    p.MaxSpeed = 14f; p.MaxSpeedRev = 3f; p.Acceleration = 1.5f; p.TurnRate = 12f;
                    p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Tank_T62A, c =>
                {
                    c.ArmorFront = 350; c.ArmorSide = 150; c.ArmorRear = 100; c.ArmorTop = 30; c.ArmorFrontCe = 350; c.ArmorSideCe = 150; c.ArmorBottom = 30;
                    c.MaxHealth = 2000; c.BlastSusceptibility = 0f; c.EyeHeight = 2.2f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "125mm_2A46", Ammunition = 40, Range = 2500, RateOfFire = 5, Penetration = 450, DamagePerHit = 1000,
                        Category = WeaponCategory.TankGun, TurretIndex = 0, AimSeconds = 4.5f, DispersionMils = 0.5f,
                        MuzzleOffset = new System.Numerics.Vector3(4.5f, 0f, 0f),
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_125mmApfsds),
                        Loadout = TankLoadout(TkbEntityTypes.Munition_125mmApfsds, 18, 10, 12),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));
                    c.SensorRange = 4000;
                })
                .WithTurrets(TkbEntityTypes.Tank_T62A, new TurretDto { PivotX = -1.1f, PivotZ = 1.55f, TrunnionX = 1.3f, TrunnionZ = 0.2f,
                    ElevationMinDeg = -6f, ElevationMaxDeg = 16f, TraverseRateDegPerSec = 18f, ElevationRateDegPerSec = 4f })
                .WithFaction(TkbEntityTypes.Tank_T62A, 2)
                .WithBehavior(TkbEntityTypes.Tank_T62A, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Tank_T62A, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, TankGunReport))
                .WithDisType(TkbEntityTypes.Tank_T62A, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tank_T62A));

            // ── the EBRC JAGUAR 6x6 — a wheeled armoured reconnaissance vehicle: the Bradley's 25 mm stands for its 40 mm CTA, the TOW for its Akeron MP ──
            builder
                .DefineVehicle(TkbEntityTypes.Afv_Jaguar, "EBRC Jaguar")
                .WithVisual(TkbEntityTypes.Afv_Jaguar, v => { v.SymbolCode = "SFGPUCR--------"; v.ColorHex = "#6B6248"; v.Scale = 1.0f; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Afv_Jaguar, p =>
                {
                    p.Mass = 25_000; p.Length = 7.3f; p.Width = 3.5f; p.Height = 3.0f;
                    p.MaxSpeed = 25f; p.MaxSpeedRev = 8f; p.Acceleration = 3f; p.TurnRate = 20f;
                    p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(TkbEntityTypes.Afv_Jaguar, c =>
                {
                    c.ArmorFront = 60; c.ArmorSide = 30; c.ArmorRear = 20; c.ArmorTop = 15; c.ArmorBottom = 20;
                    c.MaxHealth = 500; c.BlastSusceptibility = 0.15f; c.EyeHeight = 3.0f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "25mm_M242", Ammunition = 180, Range = 2500, RateOfFire = 200, Penetration = 100, DamagePerHit = 90, DispersionMils = 0.5f,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_25mmApdsT), Category = WeaponCategory.Autocannon, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(2.6f, 0f, 0f),
                    });
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "TOW_ATGM", Ammunition = 2, Range = 3750, RateOfFire = 2, Penetration = 800, DamagePerHit = 2000,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TowMissile), AimSeconds = 1.5f, Category = WeaponCategory.Atgm, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(0.4f, 1.0f, 0.35f),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.4f, 0.1f)));
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 2));
                    c.SensorRange = 5000;
                })
                .WithTurrets(TkbEntityTypes.Afv_Jaguar, new TurretDto { PivotX = -0.4f, PivotZ = 2.45f, TrunnionX = 2.1f, TrunnionZ = 0.2f,
                    ElevationMinDeg = -10f, ElevationMaxDeg = 45f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 30f })
                .WithFaction(TkbEntityTypes.Afv_Jaguar, 1)
                .WithBehavior(TkbEntityTypes.Afv_Jaguar, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Afv_Jaguar, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine, CannonReport))
                .WithDisType(TkbEntityTypes.Afv_Jaguar, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Afv_Jaguar));

            // ── the PATRIOT launchers (PatriotLauncher, below) ──
            builder
                .DefineVehicle(TkbEntityTypes.AirDefence_PatriotTrailer, "Patriot launcher (trailer)")
                .WithVisual(TkbEntityTypes.AirDefence_PatriotTrailer, v => { v.SymbolCode = "SFGPUCDM-------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithBodyGeometry(TkbEntityTypes.AirDefence_PatriotTrailer, OnGround(10.4f, 2.87f, 3.96f));   // ⛔ no kinematics: a trailer does not drive
            PatriotLauncher(builder, TkbEntityTypes.AirDefence_PatriotTrailer, turretX: -1f, turretZ: 2.5f);
            builder
                .DefineVehicle(TkbEntityTypes.AirDefence_PatriotTruck, "Patriot launcher (MAN truck)")
                .WithVisual(TkbEntityTypes.AirDefence_PatriotTruck, v => { v.SymbolCode = "SFGPUCDM-------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.AirDefence_PatriotTruck, p =>
                {
                    p.Mass = 33_000; p.Length = 15.2f; p.Width = 2.9f; p.Height = 4.0f;
                    p.MaxSpeed = 20f; p.Acceleration = 1.2f; p.TurnRate = 12f; p.Mobility = TerrainMobility.Wheeled;
                });
            PatriotLauncher(builder, TkbEntityTypes.AirDefence_PatriotTruck, turretX: -3f, turretZ: 3.0f);

            // ── the TRM radar truck — a radar set on a truck: no weapon; a long radar (⚠ 40 km against 10 m², a jet's figure) ──
            builder
                .DefineVehicle(TkbEntityTypes.Radar_TrmTruck, "Renault TRM radar truck")
                .WithVisual(TkbEntityTypes.Radar_TrmTruck, v => { v.SymbolCode = "SFGPUUSR-------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Radar_TrmTruck, p =>
                {
                    p.Mass = 18_000; p.Length = 9.14f; p.Width = 2.48f; p.Height = 3.24f;
                    p.MaxSpeed = 20f; p.Acceleration = 1.5f; p.TurnRate = 15f; p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(TkbEntityTypes.Radar_TrmTruck, c =>
                {
                    c.MaxHealth = 250; c.BlastSusceptibility = 0.8f; c.EyeHeight = 8f; c.SensorRange = 3000; c.RadarRange = 40000;
                })
                .WithFaction(TkbEntityTypes.Radar_TrmTruck, 1)
                .WithBehavior(TkbEntityTypes.Radar_TrmTruck)
                .WithSignatures(TkbEntityTypes.Radar_TrmTruck, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                .WithDisType(TkbEntityTypes.Radar_TrmTruck, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Radar_TrmTruck));

            // ── ⭐ CE-5100 — the COASTAL LOOKOUT: a fixed mast with a day / thermal optic that sees to 20 km (the earth and the sea decide what of that it sees); no
            //    ears (a 30 km hearing range would follow from the sensor range) and no weapon ──
            builder
                .DefineVehicle(TkbEntityTypes.Post_CoastalLookout, "Coastal EO lookout (mast)")
                .WithVisual(TkbEntityTypes.Post_CoastalLookout, v => { v.SymbolCode = "SFGPUUS--------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithBodyGeometry(TkbEntityTypes.Post_CoastalLookout, OnGround(1.5f, 1.5f, 4.2f))   // ⛔ no kinematics: it does not drive
                .WithCombat(TkbEntityTypes.Post_CoastalLookout, c =>
                {
                    c.MaxHealth = 100; c.BlastSusceptibility = 0.8f; c.EyeHeight = 4f; c.SensorRange = 20000; c.ThermalRange = 20000;
                })
                .OpticsOnly(TkbEntityTypes.Post_CoastalLookout)
                .HiddenFromPalette(TkbEntityTypes.Post_CoastalLookout)   // ⚠ no photo yet (CE-4967: the picker shows no bare tile) — placed by scenarios
                .WithFaction(TkbEntityTypes.Post_CoastalLookout, 1)
                .WithBehavior(TkbEntityTypes.Post_CoastalLookout)
                .WithDisType(TkbEntityTypes.Post_CoastalLookout, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Post_CoastalLookout));

            // ── the CH-47 CHINOOK — the flying UH-60's figures, heavier; twelve passengers (the buffer's width) inside, a rear ramp ──
            static Fdp.Toolkit.Tkb.Domain.GroundContactPoint Skid(string name, float x, float y)
                => new() { Name = name, X = x, Y = y, Z = 0f, Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Skid };
            var ch47 = OnGround(18.0f, 15.4f, 5.6f, centreX: 1.26f);   // length: the kit's colliding parts are 0.86 of the box ⇒ the 15.5 m fuselage
            //   centreX: the kit's fuselage sits 0.07 of the box aft of its middle: centred on the origin
            ch47.GroundContacts.Add(Wheel("front left",  3.0f,  1.7f, 0f, 0.35f, 0.8f, retractable: false));
            ch47.GroundContacts.Add(Wheel("front right", 3.0f, -1.7f, 0f, 0.35f, 0.8f, retractable: false));
            ch47.GroundContacts.Add(Wheel("rear left",  -4.0f,  1.7f, 0f, 0.35f, 0.8f, retractable: false));
            ch47.GroundContacts.Add(Wheel("rear right", -4.0f, -1.7f, 0f, 0.35f, 0.8f, retractable: false));
            DefineAircraft(builder, TkbEntityTypes.Heli_CH47, "CH-47 Chinook", "SFAPMHC-------", "#56604F",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_CH47), ch47);
            var chinookSeats = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            foreach (float side in new[] { 1f, -1f })
                foreach (float x in new[] { 3.0f, 1.8f, 0.6f, -0.6f, -1.8f, -3.0f })
                    chinookSeats.Seats.Add(new SeatDto { X = x, Y = 0.9f * side, Z = 1.55f, FacingDegrees = -90f * side });
            builder.WithCarrier(TkbEntityTypes.Heli_CH47, chinookSeats);
            builder
                .WithCombat(TkbEntityTypes.Heli_CH47, c =>
                {
                    c.MaxHealth = 1000; c.BlastSusceptibility = 0.8f;
                    c.ArmorFront = 8; c.ArmorSide = 6; c.ArmorRear = 4; c.ArmorTop = 4;
                    c.Weapons.Add(Dispenser(flares: 60, chaff: 60));
                })
                .WithBehavior(TkbEntityTypes.Heli_CH47)
                .WithFlight(TkbEntityTypes.Heli_CH47, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                {
                    MaxSpeedMps = 80f, ClimbMps = 8f, TurnRateDeg = 25f, EnduranceSeconds = 9000f,
                    ContactRadiusM = 1f, BodyRadiusM = 2f, BodyHeightM = 5.6f, HoverHeightM = 30f, TurnRadiusM = 80f, AccelMps2 = 2.5f,
                })
                .WithSignatures(TkbEntityTypes.Heli_CH47, Heard(RotorRange, SoundSourceClass.Rotor))
                .WithRadarCrossSection(TkbEntityTypes.Heli_CH47, 6f);
            // ⭐ its REAR RAMP: the helicopter class's cabin door (opening 2) is this type's ramp — unshaped (no deck layout aboard), so the IG turns it about its own hinge by the progress
            tkbDb.GetByType(TkbEntityTypes.Heli_CH47)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 2, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp,
                    Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, Fdp.Toolkit.Behavior.Components.SeatRole.Gunner }, OpenSeconds = 8f, Socket = "ramp_rear" } },
            });

            // ── the MH-6 LITTLE BIRD — the UH-60 made small and nimble, on skids; six riders on the outboard benches (the doors-off UH-60's way), unarmed ──
            var mh6 = OnGround(8.5f, 8.2f, 3.3f, centreX: 0.6f);   // 0.86 × 8.5 = the 7.3 m fuselage
            mh6.GroundContacts.Add(Skid("skid left front",   1.2f,  0.95f));
            mh6.GroundContacts.Add(Skid("skid left rear",   -0.8f,  0.95f));
            mh6.GroundContacts.Add(Skid("skid right front",  1.2f, -0.95f));
            mh6.GroundContacts.Add(Skid("skid right rear",  -0.8f, -0.95f));
            DefineAircraft(builder, TkbEntityTypes.Heli_MH6, "MH-6 Little Bird", "SFAPMHU-------", "#3F4438",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Heli_MH6), mh6);
            var benches = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            foreach (float side in new[] { 1f, -1f })
                foreach (float x in new[] { 0.9f, 0.3f, -0.3f })
                    benches.Seats.Add(new SeatDto { X = x, Y = 1.0f * side, Z = 0.95f, FacingDegrees = 90f * side, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.SitLegsOut });
            builder
                .WithCarrier(TkbEntityTypes.Heli_MH6, benches)
                .WithCombat(TkbEntityTypes.Heli_MH6, c =>
                {
                    c.MaxHealth = 400; c.BlastSusceptibility = 0.9f;
                    c.ArmorFront = 4; c.ArmorSide = 3; c.ArmorRear = 2; c.ArmorTop = 2;
                    c.Weapons.Add(Dispenser(flares: 30, chaff: 0));
                })
                .WithBehavior(TkbEntityTypes.Heli_MH6)
                .WithFlight(TkbEntityTypes.Heli_MH6, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                {
                    MaxSpeedMps = 75f, ClimbMps = 10f, TurnRateDeg = 45f, EnduranceSeconds = 7200f,
                    ContactRadiusM = 0.5f, BodyRadiusM = 0.8f, BodyHeightM = 2.9f, HoverHeightM = 20f, TurnRadiusM = 30f, AccelMps2 = 4f,
                })
                .WithSignatures(TkbEntityTypes.Heli_MH6, Heard(RotorRange, SoundSourceClass.Rotor))
                .WithRadarCrossSection(TkbEntityTypes.Heli_MH6, 1.5f);

            // ── the RAH-66 COMANCHE — the AH-64's airframe code with its own box, a chin 20 mm (the M61's HEI stands for the XM301) and the rocket pod ──
            var comanche = OnGround(15.3f, 11.9f, 4.3f);   // 0.86 × 15.3 = the 13.2 m fuselage
            comanche.GroundContacts.Add(Wheel("main left",  2.0f,  1.1f, 0f, 0.3f, 0.7f, retractable: true));
            comanche.GroundContacts.Add(Wheel("main right", 2.0f, -1.1f, 0f, 0.3f, 0.7f, retractable: true));
            comanche.GroundContacts.Add(Wheel("tail",      -6.0f,  0f,   0f, 0.18f, 0.5f, retractable: true));
            DefineAttackHelicopter(builder, TkbEntityTypes.Heli_RAH66, "RAH-66 Comanche (attack helicopter)", new WeaponMount
                {
                    WeaponType = "20mm_XM301_chin", Ammunition = 500, Range = 1500, RateOfFire = 750, DispersionMils = 3f,
                    Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryPenetration(Hrot.Core.Tkb.MunitionTkbCatalog.M61HeiLibraryName),
                    DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.M61HeiLibraryName),
                    MagazineSize = 500, ReloadSeconds = 10f, FireOnMove = true, Category = WeaponCategory.Autocannon, TurretIndex = 0,
                    AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_M61Hei), MuzzleOffset = new System.Numerics.Vector3(1.2f, 0f, 0f),
                },
                geometry: comanche,
                turret: new TurretDto
                {
                    PivotX = 4.5f, PivotZ = 1.0f, TrunnionX = 0.2f,
                    TraverseMinDeg = -110f, TraverseMaxDeg = 110f, ElevationMinDeg = -50f, ElevationMaxDeg = 15f,
                    TraverseRateDegPerSec = 120f, ElevationRateDegPerSec = 90f,
                },
                podRockets: 24, podMuzzle: new System.Numerics.Vector3(0.5f, 1.4f, 1.2f));
            builder
                .WithSignatures(TkbEntityTypes.Heli_RAH66, Heard(RotorRange, SoundSourceClass.Rotor, AtgmReport))
                .WithRadarCrossSection(TkbEntityTypes.Heli_RAH66, 0.5f);

            // ── the CESSNA 172 — a civil light aircraft (neutral): no weapon; three passengers beside the abstract pilot; public figures, rounded ──
            var cessna = OnGround(8.28f, 10.31f, 3.08f);
            cessna.GroundContacts.Add(Wheel("nose",        1.6f,  0f,   0f, 0.18f, 0.5f, retractable: false));
            cessna.GroundContacts.Add(Wheel("main left",  -0.2f,  1.2f, 0f, 0.20f, 0.5f, retractable: false));
            cessna.GroundContacts.Add(Wheel("main right", -0.2f, -1.2f, 0f, 0.20f, 0.5f, retractable: false));
            DefineAircraft(builder, TkbEntityTypes.Plane_Cessna172, "Cessna 172", "SNAPCF---------", "#E8E8E8",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Plane_Cessna172), cessna);
            builder
                .WithFaction(TkbEntityTypes.Plane_Cessna172, 3)
                .WithCarrier(TkbEntityTypes.Plane_Cessna172, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats =
                    {
                        new SeatDto { X = 0.6f, Y = -0.3f, Z = 1.3f }, new SeatDto { X = -0.3f, Y = 0.3f, Z = 1.3f }, new SeatDto { X = -0.3f, Y = -0.3f, Z = 1.3f },
                    },
                })
                .WithCombat(TkbEntityTypes.Plane_Cessna172, c => { c.MaxHealth = 150; c.BlastSusceptibility = 1f; c.EyeHeight = 1.9f; c.SensorRange = 3000; })
                .WithBehavior(TkbEntityTypes.Plane_Cessna172, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop)
                .WithFlight(TkbEntityTypes.Plane_Cessna172, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
                {
                    MaxSpeedMps = 70f, CruiseSpeedMps = 62f, StallSpeedMps = 25f, MaxBankDeg = 45f, ClimbMps = 4f, TurnRateDeg = 12f,
                    EnduranceSeconds = 18000f, ContactRadiusM = 1f, BodyRadiusM = 1f, BodyHeightM = 3f, HoverHeightM = 300f,
                    RotateSpeedMps = 30f, ApproachSpeedMps = 33f, GlideDeg = 3f, TakeOffRunM = 300f, LandingRunM = 250f, TaxiSpeedMps = 5f, TurnaroundSeconds = 600f,
                })
                .WithSignatures(TkbEntityTypes.Plane_Cessna172, Heard(RotorRange, SoundSourceClass.Rotor))
                .WithRadarCrossSection(TkbEntityTypes.Plane_Cessna172, 2f);

            // ⭐ CE-19003 — the MB-339 PAN, the display team's jet trainer (neutral, no weapon): the real aircraft's box; public figures, rounded (top 898 km/h, stall 149 km/h, +8 g structural — a display flies to 7.3)
            var mb339 = OnGround(10.97f, 10.86f, 3.99f);
            mb339.GroundContacts.Add(Wheel("nose",        3.2f,  0f,   0f, 0.22f, 0.5f, retractable: true));
            mb339.GroundContacts.Add(Wheel("main left",  -0.7f,  1.2f, 0f, 0.27f, 0.6f, retractable: true));
            mb339.GroundContacts.Add(Wheel("main right", -0.7f, -1.2f, 0f, 0.27f, 0.6f, retractable: true));
            DefineAircraft(builder, TkbEntityTypes.Jet_MB339, "MB-339 PAN", "SNAPMF---------", "#1F4FA8",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Jet_MB339), mb339);
            builder
                .WithFaction(TkbEntityTypes.Jet_MB339, 3)
                .WithCombat(TkbEntityTypes.Jet_MB339, c => { c.MaxHealth = 250; c.BlastSusceptibility = 0.9f; c.EyeHeight = 2.6f; c.SensorRange = 5000; })
                .WithBehavior(TkbEntityTypes.Jet_MB339, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop)
                .WithFlight(TkbEntityTypes.Jet_MB339, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
                {
                    MaxSpeedMps = 245f, CruiseSpeedMps = 165f, StallSpeedMps = 42f, MaxBankDeg = 60f, ClimbMps = 33f, TurnRateDeg = 20f,
                    EnduranceSeconds = 7200f, ContactRadiusM = 1.5f, BodyRadiusM = 1.5f, BodyHeightM = 4f, HoverHeightM = 300f,
                    AccelMps2 = 4f, MaxG = 7.3f, CornerSpeedMps = 115f, DragK = 0.12f, RollRateDeg = 200f,
                    RotateSpeedMps = 50f, ApproachSpeedMps = 56f, GlideDeg = 3f, TakeOffRunM = 500f, LandingRunM = 420f, TaxiSpeedMps = 7f, TurnaroundSeconds = 900f,
                })
                .WithSignatures(TkbEntityTypes.Jet_MB339, Heard(JetRange, SoundSourceClass.Rotor))
                .WithRadarCrossSection(TkbEntityTypes.Jet_MB339, 3f);
        }

        /// <summary>
        /// ⭐ CE-13187 (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — unreal-ig's new models, each a copy of its nearest existing type with the note's size and pivots
        /// (the Su-75 and UH-1Y join the MiG-29's and UH-60's own lists; the P1-SUN is <see cref="DefineFpvDrone"/>). The box is the body a round meets, as
        /// <see cref="DefineIgModelVehicles"/>; a boat's frame has its origin on the water line. All other numbers are design values, not sourced.
        /// <para>⚠ HROT carries no mass for a boat (<c>Gen.Hull</c> has none): the note's USV displacements (V5 1000 kg, V3 1000 kg, Sea Baby 2000 kg) show only in
        /// their draughts. ⭐ The Type 209 submarine is CE-19010's. ⛔ Not registered: the generic submarine, the UUV, the torpedo and the anti-ship missiles (no subsurface motion, no anti-ship munitions), the fictional Pelican.</para>
        /// </summary>
        private static void DefineIgModelBoatsDronesVehicles(NedTkbBuilder builder, TkbDatabase tkbDb)
        {
            const float BoatEngineRange = 600f;   // as Boats()
            static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto OnGround(float length, float width, float height) => new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                Length = length, Width = width, Height = height, BodyCentreZ = height * 0.5f,
            };
            // the boat frame: the origin on the water line; draught below it, top above it
            static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto Afloat(float length, float beam, float draft, float top) => new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre,
                Length = length, Width = beam, Height = top + draft, BodyCentreZ = (top - draft) * 0.5f,
            };

            // ── the USVs: the fast RIB's motion, no crew, driven by radio (UG-4) ──
            void Usv(long type, string name, float length, float beam, float draft, float top, WeaponMount? weapon = null)
                => builder.DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = "SFSPCU---------"; v.ColorHex = "#3A3F44"; v.ShowLabel = true; })
                    .WithHull(type, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 20f, TurnRateDeg = 35f, AccelMps2 = 3.5f, DraughtM = draft })
                    .WithBodyGeometry(type, Afloat(length, beam, draft, top))
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 1; c.ArmorSide = 1; c.ArmorRear = 1; c.ArmorTop = 0;
                        c.MaxHealth = 200; c.BlastSusceptibility = 1f; c.EyeHeight = top; c.SensorRange = 1500;
                        if (weapon is { } mount) c.Weapons.Add(mount);
                    })
                    .WithSignatures(type, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine, weapon is null ? default : AtgmReport))
                    .WithFaction(type, 1)
                    .WithBehavior(type)
                    .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 3000f, FailsafeSeconds = 5f })
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            // a STRIKE USV: one cargo station with its 250 kg charge (CE-19037; was the kamikaze robot's 8 kg)
            void StrikeUsv(long type, string name, float length, float beam, float draft, float top)
            {
                Usv(type, name, length, beam, draft, top);
                builder.WithCarrier(type, new CarrierDefDto
                {
                    Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                    Seats = { new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = MountKinds.Cargo, Stowed = true, Concealed = true, Exposed = false,
                                            StartWith = TkbEntityTypes.WeaponSystem_SeaDroneCharge } },
                });
            }
            StrikeUsv(TkbEntityTypes.Usv_MaguraV5, "Magura V5 USV", 5.73f, 1.50f, 0.28f, 0.71f);   // the note's tops are from the keel: 0.99 / 1.05 / 1.46 less the draught
            StrikeUsv(TkbEntityTypes.Usv_MaguraV3, "Magura V3 USV", 5.51f, 1.52f, 0.26f, 0.79f);
            StrikeUsv(TkbEntityTypes.Usv_SeaBaby, "Sea Baby USV", 6.00f, 2.02f, 0.47f, 0.99f);
            // ⭐ CE-19027 (NOTE_UnrealIg_To_Backend_Magura_V7_And_Fpv_Bay ①) — the V5 with an FPV bay under the foredeck instead of the charge: no seat of any kind, ONE hatch (the
            //   renderer turns its two leaves by the one progress), a drone leaves from the hatch's centre straight up. Id 1: 0 stays free for "no release hatch"
            Usv(TkbEntityTypes.Usv_MaguraV5Carrier, "Magura V5 drone carrier", 5.73f, 1.50f, 0.28f, 0.71f);
            tkbDb.GetByType(TkbEntityTypes.Usv_MaguraV5Carrier)!.AddDescriptor(new CarrierDefDto());   // ⭐ CE-19028 — no seats, but a passenger LIST: its owner is the one who works a vehicle's openings (Embarkation.OwnsVehicle)
            tkbDb.GetByType(TkbEntityTypes.Usv_MaguraV5Carrier)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings = { new Fdp.Toolkit.Tkb.Domain.OpeningDto { Id = 1, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Hatch, OpenSeconds = 3f, HingeX = 1.25f, HingeY = 0f, HingeZ = 0.42f } },
            });
            DroneLauncher(tkbDb, TkbEntityTypes.Usv_MaguraV5Carrier, fpvs: 4,   // ⭐ CE-19028 — two at a time through its hatch (opening 1), 2 s apart
                          release: new Fdp.Toolkit.Tkb.Domain.DroneHqDto { ReleaseOpening = 1, PerLaunch = 2, ReleaseGapSeconds = 2f });
            // ⭐ CE-19027 (the note ②) — the V7: 7.20 × 2.10 m, 3 400 kg ⇒ 0.48 m of draught, the missiles' noses 1.87 m above the keel. ⚠ The real one carries AIM-9 / R-73, which
            //   refuse a ship; the demo's stands with two SURFACE missiles on the same rails (the user, 2026-12-25): the Javelin's round, fire-and-forget, so the boat may turn away at
            //   once. No magazine: two on the rails, no reload. The rails are fixed 8° up; the turret slews the round's aim only (the renderer draws them fixed)
            Usv(TkbEntityTypes.Usv_MaguraV7, "Magura V7 USV", 7.20f, 2.10f, 0.48f, 1.39f, new WeaponMount
            {
                WeaponType = "Javelin_ATGM", Ammunition = 2, Range = 2500, RateOfFire = 12, DamagePerHit = 1500, AimSeconds = 2f, FireOnMove = false,
                AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_JavelinMissile), Category = WeaponCategory.Atgm, TurretIndex = 0,
                MuzzleOffset = new System.Numerics.Vector3(1.5f, 0.36f, 0f),   // the missile's nose: half its 3.0 m ahead of its centre
            });
            builder.WithTurrets(TkbEntityTypes.Usv_MaguraV7, new TurretDto { PivotX = -0.80f, PivotZ = 1.06f,
                TraverseMinDeg = -30f, TraverseMaxDeg = 30f, ElevationMinDeg = -5f, ElevationMaxDeg = 30f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 40f });

            // ── the FRIGATES: the small ship's hull pattern, the published beam, the note's draught and mast top; a bridge crew of two, unarmed ──
            void Frigate(long type, string name, byte faction, float length, float beam, float draft, float top)
                => builder.DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = faction == 1 ? "SFSPCU---------" : "SHSPCU---------"; v.ColorHex = "#6B7075"; v.ShowLabel = true; })
                    .WithHull(type, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 15f, TurnRateDeg = 3f, AccelMps2 = 0.2f, DraughtM = draft })
                    .WithBodyGeometry(type, Afloat(length, beam, draft, top))
                    .WithCombat(type, c =>
                    {
                        c.ArmorFront = 15; c.ArmorSide = 15; c.ArmorRear = 15; c.ArmorTop = 10;
                        c.MaxHealth = 15000; c.BlastSusceptibility = 0.2f; c.EyeHeight = 18f; c.SensorRange = 12000;
                    })
                    .WithCarrier(type, new CarrierDefDto
                    {
                        Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed,
                        Seats =
                        {
                            new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 25f, Z = 12f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, StartWith = TkbEntityTypes.Infantry_Rifleman },
                            new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Commander, X = 25f, Y = -1.5f, Z = 12f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Stand, StartWith = TkbEntityTypes.Infantry_Officer },
                        },
                    })
                    .WithSignatures(type, Heard(BoatEngineRange * 3f, SoundSourceClass.WheeledEngine))
                    .WithFaction(type, faction)
                    .WithBehavior(type)
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            Frigate(TkbEntityTypes.Ship_FrigateFfg7, "Frigate (FFG-7 Oliver Hazard Perry)", 1, 135.6f, 13.7f, 4.7f, 29.8f);
            Frigate(TkbEntityTypes.Ship_FrigateType054A, "Frigate (Type 054A)", 2, 135.5f, 16.0f, 5.2f, 29.0f);

            // ── ⭐ CE-19010 (DESIGN_Undersea_Warfare §10; NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles ②b) — the TYPE 209 SUBMARINE. Its frame is the note's: the origin on the hull's
            //   AXIS, 3.33 m above its foot, 2.54 m under the water line surfaced; the sail's top 8.17 m and the raised masts 14.33 m above it. No seats, no crew men (§10.1). Heard on the
            //   surface only. ⚠ Speed, armour, health and depths are design values ──
            builder.DefineVehicle(TkbEntityTypes.Sub_Type209, "Submarine (Type 209)")
                .WithVisual(TkbEntityTypes.Sub_Type209, v => { v.SymbolCode = "SFUPSCP--------"; v.ColorHex = "#2F3A40"; v.ShowLabel = true; })
                .WithHull(TkbEntityTypes.Sub_Type209, new Fdp.Toolkit.Tkb.Domain.HullParamsDto { MaxSpeedMps = 10f, TurnRateDeg = 3f, AccelMps2 = 0.25f, DraughtM = 5.5f, SinkRateMps = 1f })
                .WithDive(TkbEntityTypes.Sub_Type209, new Fdp.Toolkit.Tkb.Domain.DiveParamsDto { AxisBelowWaterM = 2.54f, PeriscopeDepthM = 10.3f, DeepM = 25f, MaxDepthM = 250f, KeelClearanceM = 5f, MastM = 14.33f })
                .WithBodyGeometry(TkbEntityTypes.Sub_Type209, new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.GroundCentre, Length = 56f, Width = 5.92f, Height = 11.5f, BodyCentreZ = 2.42f,
                })
                .WithCombat(TkbEntityTypes.Sub_Type209, c =>
                {
                    c.ArmorFront = 25; c.ArmorSide = 25; c.ArmorRear = 25; c.ArmorTop = 25;
                    c.MaxHealth = 5000; c.BlastSusceptibility = 0.3f; c.EyeHeight = 9f; c.SensorRange = 8000;
                })
                .WithSignatures(TkbEntityTypes.Sub_Type209, Heard(BoatEngineRange, SoundSourceClass.WheeledEngine))   // on the surface; dived, nobody in the air hears it (SoundEmissionSystem)
                .WithFaction(TkbEntityTypes.Sub_Type209, 2)
                .WithBehavior(TkbEntityTypes.Sub_Type209, Hrot.Map.Definitions.Behavior.BehaviorNames.SubmarineSop)
                .WithDisType(TkbEntityTypes.Sub_Type209, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Sub_Type209));

            // ⭐ CE-19048 (§10 F-7) — its RAIDING CRAFT: the small ship's stock and launch path (CE-13111), created beside the hull while it lies surfaced (DroneHqs.CanLaunch)
            tkbDb.GetByType(TkbEntityTypes.Sub_Type209)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneHqDto { LaunchForwardM = 0f, LaunchSideM = 8f });
            tkbDb.GetByType(TkbEntityTypes.Sub_Type209)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.DroneStockDto { Entries = new() { new() { Type = TkbEntityTypes.Boat_Crrc, Count = 4 } } });

            // ── the SPz PUMA — the Bradley's armour, weapons (the 25 mm stands for the MK30, the TOW for Spike) and six dismounts; the note's size, turret and trunnion ──
            builder
                .DefineVehicle(TkbEntityTypes.IFV_Puma, "SPz Puma IFV")
                .WithVisual(TkbEntityTypes.IFV_Puma, v => { v.IconName = "m2_bradley"; v.SymbolCode = "SFGPUCI--------"; v.ColorHex = "#4B5A3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.IFV_Puma, p =>
                {
                    p.Mass = 31_500; p.Length = 7.60f; p.Width = 4.06f; p.Height = 3.60f;
                    p.MaxSpeed = 18f; p.Acceleration = 3f; p.TurnRate = 20f; p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.IFV_Puma, c =>
                {
                    c.ArmorFront = 100; c.ArmorSide = 60; c.ArmorRear = 40; c.ArmorTop = 30; c.ArmorFrontCe = 150; c.ArmorSideCe = 80; c.ArmorBottom = 25;
                    c.MaxHealth = 500; c.BlastSusceptibility = 0.1f; c.EyeHeight = 3.4f;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "25mm_M242", Ammunition = 300, Range = 2500, RateOfFire = 200, Penetration = 60, DamagePerHit = 60, DispersionMils = 0.5f,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_25mmApdsT), Category = WeaponCategory.Autocannon, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(3.26f, 0f, 0f),
                    });
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "TOW_ATGM", Ammunition = 7, Range = 3750, RateOfFire = 2, Penetration = 800, DamagePerHit = 2000,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_TowMissile), AimSeconds = 1.5f, Category = WeaponCategory.Atgm, TurretIndex = 0,
                        MuzzleOffset = new System.Numerics.Vector3(0.4f, 1.0f, 0.35f),
                    });
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 2));
                    c.SensorRange = 5000;
                })
                .WithTurrets(TkbEntityTypes.IFV_Puma, new TurretDto { PivotX = -1.32f, PivotY = 0.43f, PivotZ = 1.95f, TrunnionX = 0.53f, TrunnionZ = 0.56f,
                    ElevationMinDeg = -10f, ElevationMaxDeg = 60f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 30f })
                .WithFaction(TkbEntityTypes.IFV_Puma, 1)
                .WithCarrier(TkbEntityTypes.IFV_Puma, Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(6))
                .WithBehavior(TkbEntityTypes.IFV_Puma, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.IFV_Puma, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, CannonReport))
                .WithDisType(TkbEntityTypes.IFV_Puma, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.IFV_Puma));
            // ⭐ CE-13418 ⑤ — its REAR RAMP as the IG cut it: opening 0, hinged on its bottom edge (−3.03, 0.53 up), down to the ground at x −4.5 (a 19° slope: 109.8° from upright; the IG's leaf, which leans when
            //   shut, turns 82.5°). The class's unshaped ramp (1) goes. Men walk to its foot and are seated; out, they stand beside it — it has no deck to walk on
            tkbDb.GetByType(TkbEntityTypes.IFV_Puma)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                Openings =
                {
                    new() { Id = 0, Kind = Fdp.Toolkit.Tkb.Domain.OpeningKind.Ramp, Roles = { Fdp.Toolkit.Behavior.Components.SeatRole.Passenger }, OpenSeconds = 4f, Socket = "ramp_rear",
                            HingeX = -3.03f, HingeZ = 0.53f, LengthM = 1.56f, WidthM = 1.8f, DownDegrees = 109.8f, FacingDegrees = 180f },
                    new() { Id = 1, Remove = true },
                },
            });

            // ── ⭐ CE-13418 ⑤ — the VAB, the French 4×4 armoured personnel carrier (5.98 × 2.49 × 2.06 m, 13.8 t): a driver, a commander and ten men on two benches who leave by its two REAR DOORS; unarmed ──
            var vab = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            for (int row = 0; row < 5; row++)   // 0, 2, 4 … on the left bench, 1, 3, 5 … on the right, the nearest to the doors first
                foreach (float y in new[] { 0.65f, -0.65f })
                    vab.Seats.Add(new SeatDto { X = -2.2f + row * 0.55f, Y = y, Z = 1.05f, FacingDegrees = y > 0f ? -90f : 90f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit });
            vab.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 1.55f, Y = 0.55f, Z = 1.20f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit });
            vab.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Commander, X = 1.55f, Y = -0.55f, Z = 1.20f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit });
            builder
                .DefineVehicle(TkbEntityTypes.Apc_Vab, "VAB armoured personnel carrier")
                .WithVisual(TkbEntityTypes.Apc_Vab, v => { v.SymbolCode = "SFGPUCIZ-------"; v.ColorHex = "#4B5A3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Apc_Vab, p =>
                {
                    p.Mass = 13_800; p.Length = 5.98f; p.Width = 2.49f; p.Height = 2.06f;
                    p.MaxSpeed = 25f; p.Acceleration = 2.5f; p.TurnRate = 25f; p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(TkbEntityTypes.Apc_Vab, c =>
                {
                    c.ArmorFront = 15; c.ArmorSide = 10; c.ArmorRear = 10; c.ArmorTop = 6; c.ArmorBottom = 10;
                    c.MaxHealth = 350; c.BlastSusceptibility = 0.3f; c.MobilityKillBelowFraction = 0.6f; c.EyeHeight = 1.9f; c.SensorRange = 1000;
                })
                .WithFaction(TkbEntityTypes.Apc_Vab, 1)
                .WithCarrier(TkbEntityTypes.Apc_Vab, vab)
                .WithBehavior(TkbEntityTypes.Apc_Vab)
                .WithSignatures(TkbEntityTypes.Apc_Vab, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                .WithDisType(TkbEntityTypes.Apc_Vab, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Apc_Vab));
            tkbDb.GetByType(TkbEntityTypes.Apc_Vab)!.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleOpeningsDto
            {
                // the two leaves, one bench's men each, so two get out at a time · the cab's two doors. ⏳ The IG is still cutting its rear doors: the points are the hull's rear and one man's room
                Openings =
                {
                    Hrot.Core.Tkb.VehicleDoors.RearLeaf(0, -2.99f, 0.75f, -3.90f, 0.45f, 1.2f, 0, 2, 4, 6, 8), Hrot.Core.Tkb.VehicleDoors.RearLeaf(1, -2.99f, -0.75f, -3.90f, -0.45f, 1.2f, 1, 3, 5, 7, 9),
                    Hrot.Core.Tkb.VehicleDoors.Side(2, Fdp.Toolkit.Tkb.Domain.DoorName.FrontLeft, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 2.1f, 2.49f, 1.55f, 0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 10),
                    Hrot.Core.Tkb.VehicleDoors.Side(3, Fdp.Toolkit.Tkb.Domain.DoorName.FrontRight, Fdp.Toolkit.Tkb.Domain.BoardingStyle.StepUp, 2.1f, 2.49f, 1.55f, -0.55f, Fdp.Toolkit.Behavior.Components.SeatRole.Commander, 11),
                    new() { Id = 4, Remove = true },   // the class's gunner's hatch: it has no gunner
                },
            });

            // ── the T-72B3 — the T-72's copy under its own DIS; the note's turret ring, trunnion and muzzle (the cage is drawing only) ──
            builder
                .DefineVehicle(TkbEntityTypes.Tank_T72B3, "T-72B3")
                .WithVisual(TkbEntityTypes.Tank_T72B3, v => { v.IconName = "t72"; v.SymbolCode = "SHGPUCIZ-------"; v.ColorHex = "#8B0000"; v.Scale = 1.1f; })
                .WithPhysics(TkbEntityTypes.Tank_T72B3, p =>
                {
                    p.Mass = 46_000; p.Length = 6.90f; p.Width = 3.59f; p.Height = 2.23f;
                    p.MaxSpeed = 17f; p.MaxSpeedRev = 10f; p.Acceleration = 2f; p.TurnRate = 12f; p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Tank_T72B3, c =>
                {
                    c.ArmorFront = 500; c.ArmorSide = 250; c.ArmorRear = 150; c.ArmorTop = 40; c.ArmorFrontCe = 700; c.ArmorSideCe = 350; c.ArmorBottom = 40;
                    c.MaxHealth = 2500; c.BlastSusceptibility = 0f; c.EyeHeight = 2.2f;
                    c.AmmoStowage = new[] { (int)Fdp.Toolkit.Physics.BodyParts.VehiclePart.Hull, (int)Fdp.Toolkit.Physics.BodyParts.VehiclePart.Turret };
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "125mm_2A46", Ammunition = 39, Range = 2800, RateOfFire = 8, Penetration = 600, DamagePerHit = 1100,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_125mmApfsds), Category = WeaponCategory.TankGun, TurretIndex = 0,
                        AimSeconds = 3.5f, DispersionMils = 0.4f, MuzzleOffset = new System.Numerics.Vector3(5.27f, 0f, 0f),
                        Loadout = TankLoadout(TkbEntityTypes.Munition_125mmApfsds, 18, 9, 12),
                    });
                    c.Weapons.Add(Coax(new System.Numerics.Vector3(1.0f, 0.5f, 0.1f)));
                    c.Weapons.Add(SmokeDischargers(tubes: 8, salvos: 1));
                    c.SensorRange = 6000;
                })
                .WithTurrets(TkbEntityTypes.Tank_T72B3, new TurretDto { PivotX = 0f, PivotZ = 1.55f, TrunnionX = 0.80f, TrunnionZ = 0.37f,
                    ElevationMinDeg = -6f, ElevationMaxDeg = 14f, TraverseRateDegPerSec = 24f, ElevationRateDegPerSec = 6f })
                .WithFaction(TkbEntityTypes.Tank_T72B3, 2)
                .WithBehavior(TkbEntityTypes.Tank_T72B3, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Tank_T72B3, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, TankGunReport))
                .WithDisType(TkbEntityTypes.Tank_T72B3, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tank_T72B3));

            // ── the two TRUCKS — the TRM truck without its radar ──
            void Truck(long type, string name, byte faction, float mass, float length, float width, float height)
                => builder
                    .DefineVehicle(type, name)
                    .WithVisual(type, v => { v.SymbolCode = faction == 1 ? "SFGPUUS--------" : "SHGPUUS--------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                    .WithPhysics(type, p =>
                    {
                        p.Mass = mass; p.Length = length; p.Width = width; p.Height = height;
                        p.MaxSpeed = 20f; p.Acceleration = 1.5f; p.TurnRate = 15f; p.Mobility = TerrainMobility.Wheeled;
                    })
                    .WithCombat(type, c => { c.MaxHealth = 250; c.BlastSusceptibility = 0.8f; c.EyeHeight = 2.5f; c.SensorRange = 3000; })
                    .WithFaction(type, faction)
                    .WithBehavior(type)
                    .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                    .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            Truck(TkbEntityTypes.Truck_Eq240, "Dongfeng EQ240 truck", 2, 7_000f, 6.67f, 2.40f, 2.88f);
            Truck(TkbEntityTypes.Truck_HemttTanker, "M978 HEMTT fuel tanker", 1, 17_500f, 10.17f, 2.44f, 2.91f);   // 3.30 in the note is over the mirrors

            // ── GAZ TIGR, FOXHOUND (the HMMWV with an empty roof ring — nothing turns on them) and M-ATV (the RWS HMMWV, its ring at the note's pivot) ──
            void Mrap(long type, string name, byte faction, float mass, float length, float width, float height)
            {
                builder
                    .WithPhysics(type, p =>
                    {
                        p.Mass = mass; p.Length = length; p.Width = width; p.Height = height;
                        p.MaxSpeed = 25f; p.Acceleration = 3.5f; p.TurnRate = 25f; p.Mobility = TerrainMobility.Wheeled;
                    })
                    .WithBodyGeometry(type, OnGround(length, width, height))   // WithPhysics keeps the HMMWV's box; state this one's
                    .WithFaction(type, faction);
            }
            Hmmwv(builder, TkbEntityTypes.Car_GazTigr, "GAZ Tigr", crewed: false);
            Hmmwv(builder, TkbEntityTypes.Mrap_Foxhound, "Foxhound LPPV", crewed: false);
            foreach (long unarmed in new[] { TkbEntityTypes.Car_GazTigr, TkbEntityTypes.Mrap_Foxhound })
                builder.WithCarrier(unarmed, HmmwvSeats(crewed: false, ringWeapon: 0L));
            Mrap(TkbEntityTypes.Car_GazTigr, "GAZ Tigr", 2, 7_000f, 5.70f, 2.40f, 2.90f);             // 2.86 in the note is over the mirrors
            Mrap(TkbEntityTypes.Mrap_Foxhound, "Foxhound LPPV", 1, 7_500f, 5.42f, 2.62f, 2.53f);
            Hmmwv(builder, TkbEntityTypes.Mrap_Matv, "Oshkosh M-ATV", crewed: true, rws: true);
            var matvSeats = RwsSeats(HmmwvSeats(crewed: true, TkbEntityTypes.WeaponSystem_RwsMg));
            for (int i = 0; i < matvSeats.Seats.Count; i++)
            {
                var s = matvSeats.Seats[i];
                if (s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station && s.Accepts == MountKinds.Pintle)
                    matvSeats.Seats[i] = s with { X = -0.60f, Z = 2.60f - WeaponPivotZ };
            }
            builder.WithCarrier(TkbEntityTypes.Mrap_Matv, matvSeats);
            Mrap(TkbEntityTypes.Mrap_Matv, "Oshkosh M-ATV", 1, 14_700f, 6.27f, 2.70f, 2.70f);

            // ── ⭐ CE-19040 (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ④) — the ZSU-23-4 SHILKA: the ZU-23's rounds from four barrels in a turret, its radar. ⚠ 800 rounds/min
            //    stand for 3 400 (the ZU's 400 stand for 2 000): the same share, or every burst would be a hundred rounds in the air
            builder
                .DefineVehicle(TkbEntityTypes.Spaag_Zsu234, "ZSU-23-4 Shilka")
                .WithVisual(TkbEntityTypes.Spaag_Zsu234, v => { v.SymbolCode = "SHGPUCDG-------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Spaag_Zsu234, p =>
                {
                    p.Mass = 19_000; p.Length = 6.54f; p.Width = 2.98f; p.Height = 2.80f;
                    p.MaxSpeed = 14f; p.MaxSpeedRev = 4f; p.Acceleration = 2f; p.TurnRate = 20f; p.Mobility = TerrainMobility.Tracked;
                })
                .WithCombat(TkbEntityTypes.Spaag_Zsu234, c =>
                {
                    c.ArmorFront = 15; c.ArmorSide = 9; c.ArmorRear = 9; c.ArmorTop = 8; c.ArmorBottom = 9;
                    c.MaxHealth = 450; c.BlastSusceptibility = 0.2f; c.EyeHeight = 2.8f; c.SensorRange = 3000; c.RadarRange = 10000;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "4x23mm_2A7", Ammunition = 2000, Range = 2500, RateOfFire = 800,
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.Zu23ApiLibraryName),
                        DispersionMils = 3f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_23mmApi), MuzzleOffset = new System.Numerics.Vector3(1.87f, 0f, 0f),
                        Loadout = new() { (TkbEntityTypes.Munition_23mmApi, 1000), (TkbEntityTypes.Munition_23mmHei, 1000) },
                    });
                })
                .WithTurrets(TkbEntityTypes.Spaag_Zsu234, new TurretDto { PivotX = -0.15f, PivotZ = 1.59f, TrunnionX = 1.50f, TrunnionZ = 0.36f,
                    ElevationMinDeg = -4f, ElevationMaxDeg = 85f, TraverseRateDegPerSec = 70f, ElevationRateDegPerSec = 60f })
                .WithFaction(TkbEntityTypes.Spaag_Zsu234, 2)
                .WithBehavior(TkbEntityTypes.Spaag_Zsu234, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Spaag_Zsu234, Heard(TrackedEngineRange, SoundSourceClass.TrackedEngine, CannonReport))
                .WithDisType(TkbEntityTypes.Spaag_Zsu234, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Spaag_Zsu234));

            // ── the FENNEK: a light armoured scout car with a 40 mm automatic grenade launcher on its roof station (right of centre) ──
            builder
                .DefineVehicle(TkbEntityTypes.Recon_Fennek, "Fennek")
                .WithVisual(TkbEntityTypes.Recon_Fennek, v => { v.SymbolCode = "SFGPUCRV-------"; v.ColorHex = "#4B5A3A"; v.ShowLabel = true; })
                .WithPhysics(TkbEntityTypes.Recon_Fennek, p =>
                {
                    p.Mass = 10_500; p.Length = 5.59f; p.Width = 2.49f; p.Height = 2.40f;
                    p.MaxSpeed = 30f; p.Acceleration = 3f; p.TurnRate = 25f; p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(TkbEntityTypes.Recon_Fennek, c =>
                {
                    c.ArmorFront = 12; c.ArmorSide = 10; c.ArmorRear = 10; c.ArmorTop = 6; c.ArmorBottom = 12;
                    c.MaxHealth = 350; c.BlastSusceptibility = 0.3f; c.EyeHeight = 2.4f; c.SensorRange = 6000;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "40mm_GMG", Ammunition = 96, Range = 1500, RateOfFire = 340, MuzzleVelocity = 240f,
                        Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryPenetration(Hrot.Core.Tkb.MunitionTkbCatalog.Hedp40Name),
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.Hedp40Name),
                        DispersionMils = 3f, MagazineSize = 32, ReloadSeconds = 10f, FireOnMove = true, Category = WeaponCategory.Autocannon, TurretIndex = 0,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_40mmHedp), MuzzleOffset = new System.Numerics.Vector3(0.82f, 0f, 0f),
                    });
                })
                .WithTurrets(TkbEntityTypes.Recon_Fennek, new TurretDto { PivotX = 0.42f, PivotY = -0.63f, PivotZ = 1.90f, TrunnionX = 0.23f, TrunnionZ = 0.30f,
                    ElevationMinDeg = -10f, ElevationMaxDeg = 60f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 40f })
                .WithFaction(TkbEntityTypes.Recon_Fennek, 1)
                .WithBehavior(TkbEntityTypes.Recon_Fennek, Hrot.Map.Definitions.Behavior.BehaviorNames.BasicVehicleSop)
                .WithSignatures(TkbEntityTypes.Recon_Fennek, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine, CannonReport))
                .WithDisType(TkbEntityTypes.Recon_Fennek, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Recon_Fennek));

            // ── the police DEFENDER 110: an unarmed car, a driver and four; the civilian car's soft skin ──
            var police = Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(4);
            // ⭐ CE-13409 — every seat has a place: two in front, three on the bench; ⭐ CE-13418 the front ones and the hips' height as the IG measured them
            foreach (var (seat, sx, sy) in new[] { (0, 0.22f, -0.40f), (1, -0.65f, -0.40f), (2, -0.65f, 0f), (3, -0.65f, 0.40f) })
                police.Seats[seat] = police.Seats[seat] with { X = sx, Y = sy, Z = 1.10f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit };
            police.Seats[0] = police.Seats[0] with { StartWith = TkbEntityTypes.Security_Patrol };   // ⭐ CE-13351 (§19.1) — his partner, a patrol policeman (was a civilian until the type existed, CE-13296)
            police.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 0.22f, Y = 0.40f, Z = 1.10f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit,
                StartWith = TkbEntityTypes.Security_Patrol });
            void Defender(long type, string name, Fdp.Toolkit.Tkb.Domain.CarrierDefDto seats) => builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.SymbolCode = "SNGPEVC--------"; v.ColorHex = "#2A4B8D"; v.ShowLabel = true; })
                .WithPhysics(type, p =>
                {
                    p.Mass = 2_200; p.Length = 4.60f; p.Width = 2.04f; p.Height = 2.28f;
                    p.MaxSpeed = 35f; p.MaxSpeedRev = 6f; p.Acceleration = 3f; p.TurnRate = 35f; p.Mobility = TerrainMobility.Wheeled;
                    p.Preset = CarKinem.Core.VehicleClass.PersonalCar;
                })
                .WithCombat(type, c =>
                {
                    c.ArmorFront = 5; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                    c.MaxHealth = 300; c.BlastSusceptibility = 1f; c.MobilityKillBelowFraction = 0.6f; c.EyeHeight = 1.6f; c.SensorRange = 500;
                })
                .WithCarrier(type, seats)
                .WithFaction(type, 3)
                .WithBehavior(type)
                .WithSignatures(type, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));
            Defender(TkbEntityTypes.Car_DefenderPolice, "Police car (Defender 110)", police);
            // ⭐ CE-13391 (Everyday Calls §15) — the same car with an armed response team aboard: the driver and four
            var armed = Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PassengerSeats(4);
            for (int seat = 0; seat < 4; seat++) armed.Seats[seat] = police.Seats[seat] with { StartWith = TkbEntityTypes.Security_ArmedResponse };
            armed.Seats.Add(police.Seats[4] with { StartWith = TkbEntityTypes.Security_ArmedResponse });
            Defender(TkbEntityTypes.Car_ArmedResponse, "Armed response vehicle", armed);

            // ── ⭐ CE-3902 (DESIGN_Flame_Weapons §9 W-7) — a FIRE ENGINE (a 4×2 pumper, ~9.5 × 2.5 × 3.3 m, ~18 t; a driver and four): its ROOF MONITOR is a
            //    water cannon on a turret (the monitor turns and elevates; 32 m/s, 30 L/s, munition 6082), fired by the ordinary FireAtPoint order; the civilian car's soft skin ──
            //    ⭐ CE-3908 (NOTE_UnrealIg_To_Backend_Fire_Truck) — the IG's Ural AC-40 (6×6, double cab): 7.27 × 2.64 × 2.89; four passengers then the driver at the
            //    model's seats (z = the hips; the note's frame is HROT's: y LEFT, left-hand drive), the monitor's pivot on the cab-roof post (0.98, 0, 2.6)
            var engine = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            //    ⭐ CE-13436 (the user, watching lc-showcase-square: "no firefighters on scene, only the fire truck") — its crew rides with it from its station, as the ambulance's and the police car's do: a
            //    driver, who stays at the pump, and three firefighters. ⛔ Before, no seat had anyone: a fire station's engine drove out EMPTY. The back middle seat stays free
            foreach (var (sx, sy, man) in new[] { (1.18f, -0.49f, TkbEntityTypes.Civilian_Firefighter), (0.25f, 0.49f, TkbEntityTypes.Civilian_Firefighter), (0.25f, -0.49f, TkbEntityTypes.Civilian_Firefighter), (0.25f, 0f, 0L) })
                engine.Seats.Add(new SeatDto { X = sx, Y = sy, Z = 1.74f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, StartWith = man });
            engine.Seats.Add(new SeatDto { Role = Fdp.Toolkit.Behavior.Components.SeatRole.Driver, X = 1.18f, Y = 0.49f, Z = 1.74f, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, StartWith = TkbEntityTypes.Civilian_Firefighter });
            builder
                .DefineVehicle(TkbEntityTypes.Truck_FireEngine, "Fire engine")
                .WithVisual(TkbEntityTypes.Truck_FireEngine, v => { v.SymbolCode = "SNGPEVC--------"; v.ColorHex = "#B22222"; v.ShowLabel = true; v.BodyStyle = nameof(Fdp.Toolkit.Tkb.Domain.CarBodyStyle.FireEngine); })
                .WithPhysics(TkbEntityTypes.Truck_FireEngine, p =>
                {
                    p.Mass = 18_000; p.Length = 7.27f; p.Width = 2.64f; p.Height = 2.89f;
                    p.MaxSpeed = 25f; p.MaxSpeedRev = 5f; p.Acceleration = 1.5f; p.TurnRate = 15f; p.Mobility = TerrainMobility.Wheeled;
                })
                .WithCombat(TkbEntityTypes.Truck_FireEngine, c =>
                {
                    c.ArmorFront = 5; c.ArmorSide = 5; c.ArmorRear = 5; c.ArmorTop = 3;
                    c.MaxHealth = 400; c.BlastSusceptibility = 1f; c.MobilityKillBelowFraction = 0.6f; c.EyeHeight = 2.4f; c.SensorRange = 500;
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "roof monitor", Category = WeaponCategory.WaterCannon, TurretIndex = 0,
                        Ammunition = Hrot.Core.Tkb.CivilianTkbCatalog.HoseShots, MagazineSize = Hrot.Core.Tkb.CivilianTkbCatalog.HoseShots,
                        RateOfFire = Hrot.Core.Tkb.CivilianTkbCatalog.HoseShotsPerMinute,
                        Range = Hrot.Core.Tkb.MunitionTkbCatalog.MonitorStreamMps * Hrot.Core.Tkb.MunitionTkbCatalog.MonitorStreamMps / 9.81f,
                        MuzzleVelocity = Hrot.Core.Tkb.MunitionTkbCatalog.MonitorStreamMps, MuzzleOffset = new System.Numerics.Vector3(0.6f, 0f, 0f),
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_MonitorWater),
                    });
                })
                .WithTurrets(TkbEntityTypes.Truck_FireEngine, new TurretDto { PivotX = 0.98f, PivotZ = 2.6f, TrunnionX = 0.1f,
                    ElevationMinDeg = -15f, ElevationMaxDeg = 75f, TraverseRateDegPerSec = 60f, ElevationRateDegPerSec = 40f })
                .WithCarrier(TkbEntityTypes.Truck_FireEngine, engine)
                .WithFaction(TkbEntityTypes.Truck_FireEngine, 3)
                .WithBehavior(TkbEntityTypes.Truck_FireEngine)   // ⭐ CE-13436 — no fighting vehicle's reflexes, as the ambulance and the police car: 📐 scraped at the scene with its crew aboard, it "pushed through the ambush" and drove 150 m away
                .WithSignatures(TkbEntityTypes.Truck_FireEngine, Heard(WheeledEngineRange, SoundSourceClass.WheeledEngine))
                .WithDisType(TkbEntityTypes.Truck_FireEngine, Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Truck_FireEngine));

            EmergencyServices(builder, tkbDb);

            // ── the S-400 launcher — the Patriot trailer's copy (static, canisters erect; RadarSam_Launcher stands for its missiles) ──
            builder
                .DefineVehicle(TkbEntityTypes.AirDefence_S400, "S-400 launcher (5P85TE2)")
                .WithVisual(TkbEntityTypes.AirDefence_S400, v => { v.SymbolCode = "SHGPUCDM-------"; v.ColorHex = "#5A5E3A"; v.ShowLabel = true; })
                .WithBodyGeometry(TkbEntityTypes.AirDefence_S400, OnGround(18.18f, 4.22f, 8.78f));
            PatriotLauncher(builder, TkbEntityTypes.AirDefence_S400, turretX: -4f, turretZ: 2.5f, faction: 2);

            // ── ORION-E and CHAKLUN — uncrewed fixed-wing aircraft, the Cessna 172's pattern (PlaneSop, radio link); no weapon ──
            void FixedWingUav(long type, string name, byte faction, float length, float span, float height, FlightParamsDto flight, int health, float rcs, float heard)
            {
                var body = OnGround(length, span, height);
                body.GroundContacts.Add(Wheel("nose",        length * 0.2f,  0f,            0f, 0.03f * length, 0.06f * length, retractable: true));
                body.GroundContacts.Add(Wheel("main left",  -length * 0.03f, length * 0.15f, 0f, 0.03f * length, 0.06f * length, retractable: true));
                body.GroundContacts.Add(Wheel("main right", -length * 0.03f, -length * 0.15f, 0f, 0.03f * length, 0.06f * length, retractable: true));
                DefineAircraft(builder, type, name, faction == 1 ? "SFAPMFQ-------" : "SHAPMFQ-------", "#8A929C", Hrot.Core.Tkb.BuiltInDisTypes.Of(type), body);
                builder
                    .WithFaction(type, faction)
                    .WithCombat(type, c => { c.MaxHealth = health; c.BlastSusceptibility = 1f; c.EyeHeight = 0.5f; c.SensorRange = 5000; })
                    .WithBehavior(type, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop)
                    .WithFlight(type, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, flight)
                    .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 5000f, FailsafeSeconds = 5f })
                    .WithSignatures(type, Heard(heard, SoundSourceClass.Rotor))
                    .WithRadarCrossSection(type, rcs);
            }
            FixedWingUav(TkbEntityTypes.Drone_OrionE, "Orion-E UAV", 2, 8.10f, 13.84f, 2.93f, new FlightParamsDto
            {
                MaxSpeedMps = 55f, CruiseSpeedMps = 40f, StallSpeedMps = 25f, MaxBankDeg = 30f, ClimbMps = 4f, TurnRateDeg = 10f,
                EnduranceSeconds = 86400f, ContactRadiusM = 1f, BodyRadiusM = 1f, BodyHeightM = 2.9f, HoverHeightM = 1000f,
                RotateSpeedMps = 30f, ApproachSpeedMps = 33f, GlideDeg = 3f, TakeOffRunM = 500f, LandingRunM = 400f, TaxiSpeedMps = 5f, TurnaroundSeconds = 1800f,
            }, health: 100, rcs: 1f, heard: RotorRange);
            FixedWingUav(TkbEntityTypes.Drone_Chaklun, "Chaklun UAV", 1, 1.40f, 2.50f, 0.30f, new FlightParamsDto
            {
                MaxSpeedMps = 35f, CruiseSpeedMps = 22f, StallSpeedMps = 12f, MaxBankDeg = 45f, ClimbMps = 4f, TurnRateDeg = 20f,
                EnduranceSeconds = 3600f, ContactRadiusM = 0.3f, BodyRadiusM = 0.7f, BodyHeightM = 0.3f, HoverHeightM = 150f,
                RotateSpeedMps = 14f, ApproachSpeedMps = 16f, GlideDeg = 5f, TakeOffRunM = 30f, LandingRunM = 30f, TaxiSpeedMps = 2f, TurnaroundSeconds = 300f,
            }, health: 10, rcs: 0.05f, heard: DroneKinds.ReconHeard);

            // ── the P1-SUN — the FPV drone's copy (it IS its warhead), drawn in its forward-flight attitude ──
            DefineFpvDrone(builder, TkbEntityTypes.Drone_P1Sun, "P1-SUN interceptor drone", faction: 1,
                body: QuadcopterBody(0.40f, 0.37f) with { Width = 0.36f });
            builder.WithRadarCrossSection(TkbEntityTypes.Drone_P1Sun, 0.01f);

            // ── the V-22 (helicopter mode: the nacelles do not tilt) — the CH-47's copy: twelve seats, its armour and flight; width = rotor tip to tip ──
            var v22 = OnGround(20.65f, 25.78f, 7.61f);
            v22.GroundContacts.Add(Wheel("nose",        6.0f,  0f,   0f, 0.3f, 0.8f, retractable: true));
            v22.GroundContacts.Add(Wheel("main left",  -1.0f,  2.3f, 0f, 0.4f, 0.8f, retractable: true));
            v22.GroundContacts.Add(Wheel("main right", -1.0f, -2.3f, 0f, 0.4f, 0.8f, retractable: true));
            DefineAircraft(builder, TkbEntityTypes.Tiltrotor_V22, "V-22 Osprey", "SFAPMHC-------", "#6B7075",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(TkbEntityTypes.Tiltrotor_V22), v22);
            var ospreySeats = new CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            foreach (var s in tkbDb.GetByType(TkbEntityTypes.Heli_CH47)!.GetDescriptor<CarrierDefDto>()!.Seats) ospreySeats.Seats.Add(s);
            builder
                .WithCarrier(TkbEntityTypes.Tiltrotor_V22, ospreySeats)
                .WithCombat(TkbEntityTypes.Tiltrotor_V22, c =>
                {
                    c.MaxHealth = 1000; c.BlastSusceptibility = 0.8f;
                    c.ArmorFront = 8; c.ArmorSide = 6; c.ArmorRear = 4; c.ArmorTop = 4;
                    c.Weapons.Add(Dispenser(flares: 60, chaff: 60));
                })
                .WithBehavior(TkbEntityTypes.Tiltrotor_V22)
                .WithFlight(TkbEntityTypes.Tiltrotor_V22, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                {
                    MaxSpeedMps = 80f, ClimbMps = 8f, TurnRateDeg = 25f, EnduranceSeconds = 9000f,
                    ContactRadiusM = 1f, BodyRadiusM = 2f, BodyHeightM = 7.6f, HoverHeightM = 30f, TurnRadiusM = 80f, AccelMps2 = 2.5f,
                })
                .WithSignatures(TkbEntityTypes.Tiltrotor_V22, Heard(RotorRange, SoundSourceClass.Rotor))
                .WithRadarCrossSection(TkbEntityTypes.Tiltrotor_V22, 6f);
        }

        /// <summary>⭐ CE-1041 — an aircraft: master, visual, DIS, faction and its body geometry — no car kinematics, no brain.</summary>
        /// <summary>
        /// ⭐⭐ M7 (docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md §2) — the FPV DRONE: a Rotorcraft (Motion Domains MD-H, moved by the
        /// Air module's <c>RotorcraftModel</c>), 30 m/s, climbs 8 m/s, a 10-minute battery; a 0.3 m body with 10 hp; its weapon is its
        /// WARHEAD (munition 6016, reach = its contact radius — it does not shoot, it flies into the target: <c>DroneImpactSystem</c>);
        /// heard as rotors (~300 m), sees 1500 m; a brain (its behaviour, <c>FpvAttack</c>, is the behaviour lane's). Hostile.
        /// </summary>
        private static void DefineFpvDrone(NedTkbBuilder builder, long type = TkbEntityTypes.Drone_Fpv, string name = "FPV drone", byte faction = 2,
                                           Fdp.Toolkit.Tkb.Domain.BodyGeometryDto? body = null)
        {
            // ⭐ R-3007 — the drone IS its warhead (meeting something bursts it); it is nimble: 15 m/s² against a helicopter's 3
            var flight = new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = true,
                MaxSpeedMps = DroneKinds.FpvSpeed, HoverHeightM = DroneKinds.FpvCruise, BodyRadiusM = DroneKinds.FpvSize * 0.5f, BodyHeightM = DroneKinds.FpvHeight };   // ⭐ CE-13024
            builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.SymbolCode = faction == 1 ? "SFAPMFQ-------" : "SHAPMFQ-------"; v.ColorHex = "#4A4A4A"; v.Scale = 0.3f; v.ShowLabel = true; })
                .WithFlight(type, LocomotionClass.Rotorcraft, flight)
                // ⭐ CE-7026 (City Battle R-1a) — its four feet: a drone LANDED beside its operator (Airborne 0) can take off on its strike order
                //   (RotorcraftModel takes off only a body with ground contacts; without them a landed drone stayed down for good)
                .WithBodyGeometry(type, body ?? QuadcopterBody(DroneKinds.FpvSize, DroneKinds.FpvHeight))
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 10;
                    c.BlastSusceptibility = 1f;   // ⭐ R-2019 D-M2 (AE3) — a drone: plastic and foam
                    c.EyeHeight = 0.1f;   // the camera on its nose
                    c.SensorRange = DroneKinds.FpvCamera;
                    c.Weapons.Add(new WeaponMount { WeaponType = "FPV_warhead", Ammunition = 1, Range = flight.ContactRadiusM, DamagePerHit = 450,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_FpvWarhead) });   // penetration: the warhead's own (400 mm)
                })
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto
                    { MovingAudibleRange = DroneKinds.FpvHeard, MovingClass = SoundSourceClass.Rotor, MovingBand = SoundBand.High,   // ⭐ CE-13024 — a high whine
                      DetonationAudibleRange = 800f, DetonationClass = SoundSourceClass.Explosion },
                    // ⭐ CE-3579 — spent on its burst: no lasting fire (was the aircraft default's 900 s)
                    Thermal = Fdp.Toolkit.Perception.Signatures.ThermalDefaults.SmallDrone with { FireSeconds = 0f } })
                .WithFaction(type, faction)
                .WithBehavior(type)
                .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 3000f, FailsafeSeconds = 5f })   // ⭐ SD-S2c (D-106) — flyable from a ground station
                .WithMalfunctions(type, DroneMalfunctionKinds())   // ⭐ CE-2509 (drone §10.2, MF-3) — a drone flown from a ground station has the five drone kinds
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // air, 50 = unmanned
        }

        /// <summary>
        /// ⭐ <c>CE-7028</c> (City Battle §11 R-1c) — the RECON quadcopter: the FPV's airframe (30 m/s, nimble, the same four feet) with NO warhead
        /// (it does not burst on impact), a 30-minute battery and a camera that sees 1 500 m. It orbits an area (<c>DroneRecon</c>); as a member of
        /// its drone team's squad its sightings merge into the squad's pool, which the staff SPOTs up (the observer chain, unchanged).
        /// </summary>
        /// <summary>⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §10.2, MF-3) — the malfunctions a drone flown from a ground station HAS
        /// (<c>DroneMalfunctions</c> implements them). Severity: fast drain × 2 … 40; motor failure 0.3 … 0.6 of its thrust lost; wind gust 5 … 15 m/s. A motor failure
        /// lasts until something ends it; the others last what the scenario asks (link / GPS / drain up to 10 min, a gust up to 30 s). Judged by the trainee's
        /// REACTION (MF-4, CE-2510), so no Expected exit.</summary>
        private static Fdp.Toolkit.Tkb.Domain.MalfunctionsDto DroneMalfunctionKinds() => new()
        {
            Kinds =
            {
                new() { Kind = "drone.link-loss", DurationMin = 1f, DurationMax = 600f, Label = "Link loss" },
                new() { Kind = "drone.gps-loss", DurationMin = 1f, DurationMax = 600f, Label = "GPS loss" },
                new() { Kind = "drone.fast-drain", SeverityMin = 2f, SeverityMax = 40f, DurationMin = 1f, DurationMax = 600f, Label = "Fast battery drain" },
                new() { Kind = "drone.motor-failure", SeverityMin = 0.3f, SeverityMax = 0.6f, Label = "Motor failure" },
                new() { Kind = "drone.wind-gust", SeverityMin = 5f, SeverityMax = 15f, DurationMin = 1f, DurationMax = 30f, Label = "Wind gust" },
            },
        };

        private static void DefineReconDrone(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Drone_Recon;
            var flight = new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = false, EnduranceSeconds = 1800f,
                MaxSpeedMps = DroneKinds.ReconSpeed, HoverHeightM = DroneKinds.ReconCruise, BodyRadiusM = DroneKinds.ReconSize * 0.5f, BodyHeightM = DroneKinds.ReconHeight };   // ⭐ CE-13024
            builder
                .DefineVehicle(type, "Recon drone")
                .WithVisual(type, v => { v.SymbolCode = "SFAPMFQR------"; v.ColorHex = "#4A4A4A"; v.Scale = 0.3f; v.ShowLabel = true; })
                .WithFlight(type, LocomotionClass.Rotorcraft, flight)
                .WithBodyGeometry(type, QuadcopterBody(DroneKinds.ReconSize, DroneKinds.ReconHeight))
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 10;
                    c.BlastSusceptibility = 1f;
                    c.EyeHeight = 0.1f;
                    c.SensorRange = DroneKinds.ReconCamera;   // ⭐ CE-13024 — its zoom
                })
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto { MovingAudibleRange = DroneKinds.ReconHeard, MovingClass = SoundSourceClass.Rotor, MovingBand = SoundBand.High },
                    Thermal = Fdp.Toolkit.Perception.Signatures.ThermalDefaults.SmallDrone })   // ⭐ CE-3579 — shot down, its battery burns 30 s, not an aircraft's 900 s
                .WithFaction(type, 1)
                .WithBehavior(type)
                .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 5000f, FailsafeSeconds = 5f })   // ⭐ SD-S2c (D-106) — flyable from a ground station
                .WithMalfunctions(type, DroneMalfunctionKinds())   // ⭐ CE-2509 (drone §10.2, MF-3) — a drone flown from a ground station has the five drone kinds
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // unmanned, 2 = recon (HROT-local)
        }

        /// <summary>⭐ <c>CE-7026</c> / <c>CE-7027</c> / <c>CE-7028</c> — the quadcopters' one airframe body: 0.35 m square, four fixed feet (a
        /// drone landed beside its operator can take off; <c>RotorcraftModel</c> takes off only a body with ground contacts).</summary>
        /// <para>⭐ <c>CE-13024</c> (Drone_War §9.3 DW-6) — SIZED per kind: <paramref name="size"/> square, <paramref name="height"/> tall, the feet at a third of the size in.</para>
        private static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto QuadcopterBody(float size = 0.35f, float height = 0.15f)
        {
            float f = size * 0.34f, z = -height * 0.5f;
            return new()
            {
                ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                Length = size, Width = size, Height = height, BodyCentreZ = 0f,
                GroundContacts =
                {
                    Wheel("foot front left",   f,  f, z, 0.01f, 0.02f, retractable: false),
                    Wheel("foot front right",  f, -f, z, 0.01f, 0.02f, retractable: false),
                    Wheel("foot rear left",   -f,  f, z, 0.01f, 0.02f, retractable: false),
                    Wheel("foot rear right",  -f, -f, z, 0.01f, 0.02f, retractable: false),
                },
            };
        }

        /// <summary>⭐ <c>CE-13024</c> (Drone_War §9.3 DW-6; ⚠ design values from general knowledge, to tune) — the three kinds' own numbers, in one place.</summary>
        internal static class DroneKinds
        {
            // size (m) · height (m) · top speed (m/s) · hover / cruise height (m) · heard to (m) · day camera (m)
            public const float FpvSize = 0.25f, FpvHeight = 0.12f, FpvSpeed = 40f, FpvCruise = 30f, FpvHeard = 400f, FpvCamera = 1500f;
            public const float ReconSize = 0.35f, ReconHeight = 0.15f, ReconSpeed = 20f, ReconCruise = 120f, ReconHeard = 100f, ReconCamera = 3000f;   // zoom ~3 km (L22)
            public const float BomberSize = 1.2f, BomberHeight = 0.4f, BomberSpeed = 15f, BomberCruise = 50f, BomberHeard = 500f, BomberCamera = 1500f;
            /// <summary>The bomber's THERMAL camera: ~1 000 m, 2 K of contrast — it works mostly at night (L78).</summary>
            public const float BomberThermal = 1000f, BomberThermalMinK = 2f;
        }

        /// <summary>
        /// ⭐ <c>CE-7027</c> (City Battle §11 R-1b) — the BOMBER quadcopter: the quadcopter airframe (30 m/s, nimble, four feet) with a DROP RACK of
        /// two M67 grenades (a Bomb mount — the hover drop, <c>AirAttackProfile.HoverDrop</c>: it hovers 30 m over the point, drops one, flies back;
        /// the operator sends it again while it has a grenade left), a 20-minute battery, a 1 500 m camera; it does not burst on impact. Hostile.
        /// </summary>
        private static void DefineBomberDrone(NedTkbBuilder builder)
        {
            const long type = TkbEntityTypes.Drone_Bomber;
            var flight = new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = false, EnduranceSeconds = 1200f,
                MaxSpeedMps = DroneKinds.BomberSpeed, HoverHeightM = DroneKinds.BomberCruise, BodyRadiusM = DroneKinds.BomberSize * 0.5f, BodyHeightM = DroneKinds.BomberHeight };   // ⭐ CE-13024
            builder
                .DefineVehicle(type, "Bomber drone")
                .WithVisual(type, v => { v.SymbolCode = "SHAPMFQ-------"; v.ColorHex = "#4A4A4A"; v.Scale = 0.3f; v.ShowLabel = true; })
                .WithFlight(type, LocomotionClass.Rotorcraft, flight)
                .WithBodyGeometry(type, QuadcopterBody(DroneKinds.BomberSize, DroneKinds.BomberHeight))
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 10;
                    c.BlastSusceptibility = 1f;
                    c.EyeHeight = 0.1f;
                    c.SensorRange = DroneKinds.BomberCamera;
                    c.ThermalRange = DroneKinds.BomberThermal; c.ThermalMinContrastK = DroneKinds.BomberThermalMinK;   // ⭐ CE-13024 — its thermal camera
                    c.Weapons.Add(new WeaponMount { WeaponType = "Grenade drop rack", Ammunition = 2, Range = 200f,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_M67Grenade), Category = WeaponCategory.Bomb });
                })
                .WithSignatures(type, new SignaturesDto { Acoustic = new AcousticSignatureDto   // its grenades heard where they burst (CE-3281)
                    { MovingAudibleRange = DroneKinds.BomberHeard, MovingClass = SoundSourceClass.Rotor, MovingBand = SoundBand.Low,   // ⭐ CE-13024 — a low hum
                      DetonationAudibleRange = 800f, DetonationClass = SoundSourceClass.Explosion },
                    Thermal = Fdp.Toolkit.Perception.Signatures.ThermalDefaults.SmallDrone })   // ⭐ CE-3579 — shot down, its battery burns 30 s
                .WithFaction(type, 2)
                .WithBehavior(type)
                .WithRemoteLink(type, new Fdp.Toolkit.Tkb.Domain.RemoteLinkDto { RangeM = 3000f, FailsafeSeconds = 5f })   // ⭐ SD-S2c (D-106) — flyable from a ground station
                .WithMalfunctions(type, DroneMalfunctionKinds())   // ⭐ CE-2509 (drone §10.2, MF-3) — a drone flown from a ground station has the five drone kinds
                .WithDisType(type, Hrot.Core.Tkb.BuiltInDisTypes.Of(type));   // unmanned, 3 = bomber (HROT-local)
        }

        /// <summary>
        /// ⭐ Air Ops slice 4 (docs/designs/air-attack/DESIGN_Air_Operations.md §6, §8) — an A-10 class attack aircraft: it FLIES (FixedWing:
        /// cruise 150 m/s, never under its 60 m/s stall, banks to 60° ⇒ turns of ~1.3 km), flies routes 300 m over the ground, and drops
        /// four Mk-82s (munition 6022, a Bomb mount) at the Release profile's cue. Public figures, rounded; its gear for the 3-D map (it
        /// does not land in v1). A brain (its behaviour is the behaviour lane's, slice 5). Friendly.
        /// </summary>
        private static void DefineAttackPlane(NedTkbBuilder builder)
        {
            DefineAttackPlane(builder, TkbEntityTypes.Jet_AttackA10, "A-10C Thunderbolt II", "Mk-82 rack", TkbEntityTypes.Munition_Mk82Bomb, 1200f);
            // ⭐ CE-3487 (flame FL-3, N-8) — the same aircraft with a Mk 77 FIREBOMB rack (napalm): one definition, the rack its only difference
            DefineAttackPlane(builder, TkbEntityTypes.Jet_AttackA10Napalm, "A-10C (napalm)", "Mk-77 rack", TkbEntityTypes.Munition_Mk77Firebomb, 0f);
            // SD-S6b (devices sec 3.13d D-118) - the same aircraft with a GBU-12 Paveway II laser-guided bomb rack
            DefineAttackPlane(builder, TkbEntityTypes.Jet_AttackA10Gbu12, "A-10C (GBU-12)", "GBU-12 rack", TkbEntityTypes.Munition_Gbu12Bomb, 1200f);
        }

        /// <summary>The A-10 with its bomb rack of <paramref name="bomb"/> (each variant its own DIS row, BuiltInDisTypes — R-1067).</summary>
        private static void DefineAttackPlane(NedTkbBuilder builder, long type, string name, string rack, long bomb, float bombDamage)
        {
            DefineAircraft(builder, type, name, "SFAPMFA-------", "#7A8076",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(type),
                new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 16.26f, Width = 17.53f, Height = 4.47f,
                    BodyCentreX = 0f, BodyCentreZ = 0.5f,
                    GroundContacts =
                    {
                        Wheel("nose",        4.2f,  0f,    -1.75f, 0.30f, 1.0f, retractable: true),
                        Wheel("main left",  -0.5f,  2.6f,  -1.75f, 0.45f, 1.0f, retractable: true),
                        Wheel("main right", -0.5f, -2.6f,  -1.75f, 0.45f, 1.0f, retractable: true),
                    },
                });
            builder
                .WithFlight(type, Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing, new FlightParamsDto
                {
                    MaxSpeedMps = 200f, CruiseSpeedMps = 150f, StallSpeedMps = 60f, MaxBankDeg = 60f, ClimbMps = 30f, TurnRateDeg = 10f,
                    EnduranceSeconds = 7200f, ContactRadiusM = 2f, BodyRadiusM = 2f, BodyHeightM = 4.5f, HoverHeightM = 300f,
                    // ⭐ CE-13138 (DESIGN_Airfields_And_Runways §12a C4) — Vr 1.15 × and approach 1.3 × its 60 m/s stall; the runs are a combat-loaded A-10's, rounded (⚠ public figures differ by load: ~950 m off, ~750 m down)
                    RotateSpeedMps = 69f, ApproachSpeedMps = 78f, GlideDeg = 3f, TakeOffRunM = 950f, LandingRunM = 750f, TaxiSpeedMps = 10f, TurnaroundSeconds = 600f,
                })
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 600;
                    c.BlastSusceptibility = 0.5f;   // ⭐ R-2019 D-M2 (AE3) — the titanium cockpit tub; wings and engines are soft
                    // ⭐ CE-2185 (R-3028, Air Ops §7c-i) — the titanium "bathtub" survives direct hits up to 23 mm: front · side · rear · top
                    c.ArmorFront = 25; c.ArmorSide = 25; c.ArmorRear = 10; c.ArmorTop = 10;
                    c.EyeHeight = 1f;
                    c.SensorRange = 5000;
                    c.Weapons.Add(new WeaponMount { WeaponType = rack, Ammunition = 4, Range = 3000f, DamagePerHit = bombDamage,
                        AmmoTkb = (Fdp.Core.TkbTypeId)bomb, Category = WeaponCategory.Bomb });
                    // ⭐ Air Ops slice 6a (AW-1, AW-2; §7a) — the GAU-8: FIXED forward in the nose (its arc is a 5° cone round the body's
                    //   forward, so the gun run points the plane), 1150 rounds, ~3900 rounds/min; HEI loaded, the penetrator for armour
                    //   (AmmoChoice, M8). Every round's numbers are the library's (MunitionTkbCatalog); dispersion 5 mils (80 % in ~5 mil).
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "GAU-8 Avenger", Ammunition = 1150, Range = 1200f, RateOfFire = 3900, DispersionMils = 5f,
                        Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryPenetration(Hrot.Core.Tkb.MunitionTkbCatalog.Gau8HeiLibraryName),
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.Gau8HeiLibraryName),
                        Category = WeaponCategory.Autocannon, FixedConeDeg = 5f, FireOnMove = true,
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_Gau8Hei),
                        Loadout = new() { (TkbEntityTypes.Munition_Gau8Hei, 575), (TkbEntityTypes.Munition_Gau8Api, 575) },
                        MuzzleOffset = new System.Numerics.Vector3(7.5f, 0f, -0.6f),
                    });
                    c.Weapons.Add(Dispenser(flares: 120, chaff: 240));   // ⭐ CE-2188 (BS-1 §5.4c) — the LAST mount
                })
                .WithBehavior(type, Hrot.Map.Definitions.Behavior.BehaviorNames.PlaneSop)   // ⭐ CE-13142
                // ⭐ Airborne insertion B-7…B-9 (§7d D-16) — an ejection seat: the pilot (206) leaves from the cockpit (4.5 m ahead of the CG,
                //   1.2 m up — ⚠ estimated from the drawn airframe, the GAU-8 muzzle is at 7.5 m) and ejects on his own at 20 % health
                //   (⚠ a chosen threshold, not a published figure; a behaviour may order it any time).
                .WithEjection(type, new Fdp.Toolkit.Tkb.Domain.EjectionDto
                    { PilotType = TkbEntityTypes.Infantry_Pilot, SeatX = 4.5f, SeatZ = 1.2f, AutoEjectBelowFraction = 0.2f });
        }

        /// <summary>
        /// ⭐ Air Ops slice 6a (docs/designs/air-attack/DESIGN_Air_Operations.md §7a, AW-5) — an AH-64-class ATTACK HELICOPTER: it FLIES like the
        /// doors-off UH-60 (Rotorcraft, a little faster and more agile), carries a chin M134 on a turret (mount 0: ±110°, −60…+11°) and a
        /// fixed-forward Hydra-70 pod (mount 1: 38 rockets, an 8° cone — the pod points where the helicopter points; a held trigger or the
        /// action's round count is the ripple). DIS 1.2.225.20 (attack helicopter) so the air orders resolve. Public figures, rounded;
        /// the crew is the type itself (no seats). A brain (its behaviours are the behaviour lane's, slice 6). Friendly.
        /// </summary>
        private static void DefineAttackHelicopter(NedTkbBuilder builder)
            => DefineAttackHelicopter(builder, TkbEntityTypes.Heli_AH64, "AH-64 Apache (attack helicopter)", new WeaponMount
            {
                WeaponType = "7.62mm_M134_chin", Ammunition = 4000, Range = 1000, RateOfFire = 3000, Penetration = 8, DamagePerHit = 30,
                DispersionMils = 6f, MagazineSize = 4000, ReloadSeconds = 10f, FireOnMove = true, Category = WeaponCategory.MachineGun, TurretIndex = 0,
                AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Ball), TracerAmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_762Tracer), TracerEvery = 5,
                MuzzleOffset = new System.Numerics.Vector3(0.8f, 0f, 0f),
            });

        /// <summary>⭐⭐ <c>CE-3490</c> BA-9 — the flame helicopter's chin weapon: a flame projector on the chin turret throwing the flame TANK's fuel
        /// (<see cref="TkbEntityTypes.Munition_TankFlameFuel"/>, 60 m, 5°) — a pump-fed projector like the tank's, not a man's backpack; 600 shots
        /// at 10 a second (a minute of flame), from the nozzle 0.8 m past the turret.</summary>
        private static WeaponMount FlameChin() => new()
        {
            WeaponType = "chin flame projector", Category = WeaponCategory.Flamethrower, TurretIndex = 0,
            Ammunition = 600, MagazineSize = 600, RateOfFire = 600, Range = Hrot.Core.Tkb.MunitionTkbCatalog.TankFlameReachM, MuzzleVelocity = 40f,
            FireOnMove = true,
            MuzzleOffset = new System.Numerics.Vector3(0.8f, 0f, 0f),
            AmmoTkb = (Fdp.Core.TkbTypeId)TkbEntityTypes.Munition_TankFlameFuel,
        };

        /// <summary>The AH-64 airframe with <paramref name="chin"/> on its chin turret (mount 0) — ⭐ CE-3490 BA-9: shared by the gun ship (406) and the
        /// flame helicopter (412, its own DIS row — R-1067), so the two cannot differ in anything but the chin weapon.</summary>
        private static void DefineAttackHelicopter(NedTkbBuilder builder, long type, string name, WeaponMount chin,
            Fdp.Toolkit.Tkb.Domain.BodyGeometryDto? geometry = null, TurretDto? turret = null, int podRockets = 38, System.Numerics.Vector3? podMuzzle = null)
        {
            geometry ??= Ah64Geometry();
            turret ??= new TurretDto
            {
                PivotX = 4.3f, PivotZ = -1.0f, TrunnionX = 0.2f,          // under the nose
                TraverseMinDeg = -110f, TraverseMaxDeg = 110f, ElevationMinDeg = -60f, ElevationMaxDeg = 11f,
                TraverseRateDegPerSec = 120f, ElevationRateDegPerSec = 90f,
            };
            DefineAircraft(builder, type, name, "SFAPMHA-------", "#56604F",
                Hrot.Core.Tkb.BuiltInDisTypes.Of(type), geometry);
            builder
                .WithFlight(type, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft, new FlightParamsDto
                {
                    MaxSpeedMps = 80f, ClimbMps = 12f, TurnRateDeg = 40f, EnduranceSeconds = 7200f,
                    ContactRadiusM = 1f, BodyRadiusM = 1.2f, BodyHeightM = 3.0f,
                    HoverHeightM = 30f, TurnRadiusM = 50f, AccelMps2 = 4f,
                })
                .WithTurrets(type, turret)
                .WithCombat(type, c =>
                {
                    c.MaxHealth = 800;
                    c.BlastSusceptibility = 0.8f;   // ⭐ R-2019 D-M2 (AE3) — a helicopter's armour covers the crew, not the rotors
                    // ⭐ CE-2185 (R-3028, Air Ops §7c-i) — crew armour against 12.7 mm, critical parts tolerant to 23 mm: front · side · rear · top
                    c.ArmorFront = 20; c.ArmorSide = 15; c.ArmorRear = 8; c.ArmorTop = 8;
                    c.EyeHeight = 1f;
                    c.SensorRange = 6000;
                    c.Weapons.Add(chin);
                    c.Weapons.Add(new WeaponMount
                    {
                        WeaponType = "Hydra-70 pod", Ammunition = podRockets, Range = 4000f, RateOfFire = 300, DispersionMils = 10f,
                        Penetration = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryPenetration(Hrot.Core.Tkb.MunitionTkbCatalog.Hydra70LibraryName),
                        DamagePerHit = Hrot.Core.Tkb.MunitionTkbCatalog.LibraryDamage(Hrot.Core.Tkb.MunitionTkbCatalog.Hydra70LibraryName),
                        Category = WeaponCategory.Rocket, FixedConeDeg = 8f, FireOnMove = true,
                        BoreDownDeg = 6f,   // ⭐ CE-2597 (user: "turn the rockets pods down a bit") — the cone 2° above … 14° below the nose
                        AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_Hydra70Rocket),
                        MuzzleOffset = podMuzzle ?? new System.Numerics.Vector3(0.5f, 1.8f, -0.6f),   // the left stub wing
                    });
                    c.Weapons.Add(Dispenser(flares: 60, chaff: 60));   // ⭐ CE-2188 (BS-1 §5.4c) — the LAST mount
                })
                .WithBehavior(type);
        }

        /// <summary>The AH-64's body (CE-1103): CG-referenced, resting on its wheels.</summary>
        private static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto Ah64Geometry() => new()
        {
            ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
            Length = 17.73f, Width = 14.63f, Height = 3.87f,   // rotors turning; width = main-rotor diameter
            BodyCentreX = -1.5f, BodyCentreZ = 0.6f,             // box bottom = the tyres (−1.33)
            GroundContacts =
            {
                Wheel("main left",  1.8f,  1.0f, -1.33f, 0.32f, 0.8f, retractable: false),
                Wheel("main right", 1.8f, -1.0f, -1.33f, 0.32f, 0.8f, retractable: false),
                Wheel("tail",      -8.6f,  0f,   -1.33f, 0.18f, 0.6f, retractable: false),
            },
        };

        /// <summary>
        /// ⭐⭐ <c>CE-2188</c> / <c>CE-1111</c> (BS-1-DESIGN §5.4c; 🔒 user: "Chaff launcher can be weapon type and slot could be normal one") —
        /// an aircraft's flare / chaff DISPENSER as an ordinary weapon mount: category <see cref="WeaponCategory.Countermeasure"/>, a loadout
        /// of <paramref name="flares"/> flares and <paramref name="chaff"/> chaff (counted, spent and shown like any round), one release
        /// every half second (120 rpm). ⚠ Always the type's LAST mount: mount 0 is a dispenser only when the aircraft has no weapon.
        /// </summary>
        private static WeaponMount Dispenser(int flares, int chaff) => new()
        {
            WeaponType = "Flare / chaff dispenser", Ammunition = flares + chaff, RateOfFire = 120f, FireOnMove = true,
            Category = WeaponCategory.Countermeasure, AmmoTkb = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Munition_Flare),
            Loadout = new() { (TkbEntityTypes.Munition_Flare, flares), (TkbEntityTypes.Munition_Chaff, chaff) },
        };

        /// <summary>The UH-60's body (CE-1041): CG-referenced, resting on its tyres.</summary>
        private static Fdp.Toolkit.Tkb.Domain.BodyGeometryDto Uh60Geometry() => new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto
                {
                    ReferencePoint = Fdp.Toolkit.Tkb.Domain.ReferencePointKind.CentreOfGravity,
                    Length = 19.76f, Width = 16.36f, Height = 5.13f,   // rotors turning; width = main-rotor diameter
                    BodyCentreX = -1.70f, BodyCentreZ = 0.815f,        // box bottom = the tyres (−1.75)
                    GroundContacts =
                    {
                        Wheel("main left",  2.6f,  1.35f, -1.75f, 0.38f, 0.9f, retractable: false),
                        Wheel("main right", 2.6f, -1.35f, -1.75f, 0.38f, 0.9f, retractable: false),
                        Wheel("tail",      -6.2f,  0f,    -1.75f, 0.20f, 0.7f, retractable: false),
                    },
                };

        /// <summary>⭐ CE-1083 — a doors-off Black Hawk's eight door seats: four a side on the cabin floor's edge, facing out, legs over the sill;
        /// ⭐ F4 — then each side's door gunner and door gun (seats 8–11).</summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto DoorSeats()
        {
            var dto = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Open };
            foreach (float side in new[] { 1f, -1f })
                foreach (float x in new[] { 2.4f, 1.8f, 1.2f, 0.6f })
                    dto.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto
                    {
                        X = x, Y = 1.05f * side, Z = -0.85f, FacingDegrees = 90f * side, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.SitLegsOut,
                    });
            // ⭐ Air Ops slice 6a F4 (DESIGN_Air_Operations §7a; Weapon Systems WS-4, W-I) — a door gun each side, forward of the cabin
            //   doors: a gunner seat (it starts with a soldier) and a DOOR station operated by it (it starts with an M134), its arc the
            //   side it faces. Appended after the eight riders (seats 8–11), so a rider's seat index is unchanged; the passenger list is
            //   12 wide for it (🔒 user, 2026-10-14). A door gunner shot ⇒ his gun falls silent (NeedsGunner, WS-3).
            foreach (float side in new[] { 1f, -1f })
            {
                int gunnerSeat = dto.Seats.Count;
                dto.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto
                {
                    Role = Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, StartWith = TkbEntityTypes.Infantry_Rifleman,
                    // ⭐ CE-1106 — in the door like the riders (|Y| 1.05, legs out): at 0.95 his body was inside the fuselage
                    X = 3.0f, Y = 1.05f * side, Z = -0.85f, FacingDegrees = 90f * side, Pose = Fdp.Toolkit.Tkb.Domain.SeatPose.SitLegsOut,
                });
                dto.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto
                {
                    Role = Fdp.Toolkit.Behavior.Components.SeatRole.Station, Accepts = Fdp.Toolkit.Tkb.Domain.MountKinds.Door,
                    OperatedBy = gunnerSeat, NeedsGunner = true, StartWith = TkbEntityTypes.WeaponSystem_M134Minigun,
                    // ⭐ CE-1106 — in front of him. 🔒 User, 2026-10-30: "mounted too high for a gunner sitting on the helicopter floor … the view is
                    //   obstructed by the minigun … placed about 40cm lower" ⇒ Z −0.7 → −1.1: its pivot (0.3 m up) at his lap, below his line of sight
                    X = 3.0f, Y = 1.35f * side, Z = -1.1f, FacingDegrees = 90f * side,
                    TraverseMinDeg = side > 0 ? 20f : -160f, TraverseMaxDeg = side > 0 ? 160f : -20f,
                });
            }
            // ⭐ Airborne insertion B-5 (DESIGN_Airborne_Insertion §2, §4) — a fast rope over each cabin door (index 0 left / +y, 1 right),
            //   hung from the rope arm's end clear of the door gun (|Y| 1.6 > its 1.35) near the cabin roof (+0.4 over the CG); 60 ft
            //   ropes (18.3 m — the short end of the UH-60's 60–90 ft). ⚠ The arm's place is estimated from the drawn fuselage, not a
            //   published figure.
            dto.RopeAnchors.Add(new Fdp.Toolkit.Tkb.Domain.RopeAnchorDto { X = 1.5f, Y = 1.6f, Z = 0.4f });
            dto.RopeAnchors.Add(new Fdp.Toolkit.Tkb.Domain.RopeAnchorDto { X = 1.5f, Y = -1.6f, Z = 0.4f });
            return dto with { RopeLengthM = 18.3f };
        }

        /// <summary>
        /// ⭐ <c>CE-13159</c> (Airborne Insertion §11.8 A1, §11.11) — the C-130H's twelve seats, all FORWARD of the two cargo platforms (which fill the hold from the ramp's hinge, x −5.6, to x 4.1): four along the left wall ahead of
        /// them, eight on the flight-deck platform; its exits (<c>RopeAnchors</c>: 0 left, 1 right) are the para doors' outer faces at the floor.
        /// </summary>
        private static Fdp.Toolkit.Tkb.Domain.CarrierDefDto HerculesSeats()
        {
            const float floor = -1.65f, deck = floor + 1.1f, hips = 0.45f;
            var dto = new Fdp.Toolkit.Tkb.Domain.CarrierDefDto { Exposure = Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed };
            void Seat(float x, float y, float z) => dto.Seats.Add(new Fdp.Toolkit.Tkb.Domain.SeatDto { X = x, Y = y, Z = z + hips, FacingDegrees = y > 0f ? -90f : 90f });
            for (int i = 0; i < 4; i++) Seat(4.5f + 0.55f * i, 1.2f, floor);
            foreach (float y in new[] { 1.2f, -1.2f })
                for (int i = 0; i < 4; i++) Seat(6.9f + 0.65f * i, y, deck);
            foreach (float y in new[] { HerculesDoorY, -HerculesDoorY })
                dto.RopeAnchors.Add(new Fdp.Toolkit.Tkb.Domain.RopeAnchorDto { X = HerculesDoorX, Y = y, Z = floor });
            return dto;
        }

        /// <summary>⚠ PROVISIONAL (unreal-ig measures its model's doors): the para doors' middle, 0.9 m wide with 0.6 m of hull left to the ramp's hinge — the hold template's <c>para_left</c> / <c>para_right</c> say the same.</summary>
        private const float HerculesDoorX = -4.55f, HerculesDoorY = 1.75f;

        private static void DefineAircraft(NedTkbBuilder builder, long type, string name, string symbol, string colour,
                                           DISEntityType dis, Fdp.Toolkit.Tkb.Domain.BodyGeometryDto geometry)
            => builder
                .DefineVehicle(type, name)
                .WithVisual(type, v => { v.SymbolCode = symbol; v.ColorHex = colour; v.ShowLabel = true; })
                .WithFaction(type, 1)
                .WithBodyGeometry(type, geometry)
                .WithDisType(type, dis);

        private static Fdp.Toolkit.Tkb.Domain.GroundContactPoint Wheel(string name, float x, float y, float z, float radius,
                                                                       float strut, bool retractable)
            => new() { Name = name, X = x, Y = y, Z = z, WheelRadius = radius, StrutLength = strut, Retractable = retractable,
                       Kind = Fdp.Toolkit.Tkb.Domain.GroundContactKind.Wheel };
    }
}
