using Fdp.Core;
using System.Linq;
using Hrot.Map.Common;
using Hrot.Map.Definitions.Tkb;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Map.Common.Tests
{
    public class NedTkbBuilderCombatTests
    {
        [Fact]
        public void WithCombat_StoresWeaponCapabilitiesDescriptor()
        {
            var template = BuildDatabase().GetByType(TkbEntityTypes.Tank_M1Abrams)!;
            Assert.True(template.HasDescriptor<WeaponCapabilitiesDto>());
        }

        [Fact]
        public void WithCombat_WeaponCapabilities_HasExpectedEffectiveRange()
        {
            var template = BuildDatabase().GetByType(TkbEntityTypes.Tank_M1Abrams)!;
            var dto = template.GetDescriptor<WeaponCapabilitiesDto>()!;
            Assert.Equal(3000f, dto.EffectiveRange);
        }

        [Fact]
        public void WithCombat_WeaponCapabilities_HasExpectedRateOfFire()
        {
            var template = BuildDatabase().GetByType(TkbEntityTypes.Tank_M1Abrams)!;
            var dto = template.GetDescriptor<WeaponCapabilitiesDto>()!;
            Assert.Equal(6f, dto.RateOfFire);
        }

        [Fact]
        public void WithCombat_WeaponCapabilities_HasExpectedMagazineCapacity()
        {
            var template = BuildDatabase().GetByType(TkbEntityTypes.Tank_M1Abrams)!;
            var dto = template.GetDescriptor<WeaponCapabilitiesDto>()!;
            Assert.Equal(42, dto.MagazineCapacity);
        }

        // ── ⭐ Buildings programme Stage 0 — the resolver reports what the catalog's numbers ARE and where they came from;
        //    the numbers themselves are UNCHANGED (📄 docs/DESIGN_Terrain_Combat_Tuning.md §2, §6 T-0). ──────────────

        private static Fdp.Toolkit.Tkb.Parameters.ResolvedParameter Get(long type, string name)
            => System.Linq.Enumerable.Single(
                Fdp.Toolkit.Tkb.Parameters.ParameterResolver.ResolveAll(BuildDatabase().GetByType(type)!), p => p.Name == name);

        [Fact]
        public void Stage0_M1_DerivedNumbersAreGenerated_StatedOnesExplicit_EyesOnEngineFallbacks_ValuesUnchanged()
        {
            const long m1 = TkbEntityTypes.Tank_M1Abrams;
            var health = Get(m1, Fdp.Toolkit.Tkb.Parameters.ParameterNames.MaxHealth);
            Assert.Equal(3000f, health.Value);                                   // 600 mm × 5 — as before Stage 0
            // ⭐ M6 (D-F) — RE-PINNED: the M1 now STATES its health (the same 3000), so it reads Explicit, no longer Generated
            Assert.Equal(Fdp.Toolkit.Tkb.Parameters.ParameterProvenance.Explicit, health.Provenance);

            var mv = Get(m1, "Weapon[0].MuzzleVelocity");
            Assert.Equal(1500f, mv.Value);                                       // range 3000 × 0.5 — as before
            Assert.Equal(Fdp.Toolkit.Tkb.Parameters.ParameterProvenance.Generated, mv.Provenance);

            var dmg = Get(m1, "Weapon[0].DamagePerHit");
            Assert.Equal(1200f, dmg.Value);
            Assert.Equal(Fdp.Toolkit.Tkb.Parameters.ParameterProvenance.Explicit, dmg.Provenance);
            Assert.Equal(650f, Get(m1, "Weapon[0].Penetration").Value);

            // ⭐ M5 — RE-PINNED: the M1 now states where its crew sees from (its sight, 2.5 m), no longer a standing man's 1.7
            var eye = Get(m1, Fdp.Toolkit.Tkb.Parameters.ParameterNames.EyeStanding);
            Assert.Equal(2.5f, eye.Value);
            Assert.Equal(Fdp.Toolkit.Tkb.Parameters.ParameterProvenance.Explicit, eye.Provenance);
        }

        /// <summary>
        /// ⭐⭐ M5 / M6 (DESIGN_Missiles_And_Ammo §5, DESIGN_Armour_Hit_Model §2) — the builder carries the new combat data through:
        /// the tanks' stated health (= the old front × 5, so no fight moves on it), roof and shaped-charge armour, the main gun's
        /// loadout (APFSDS / HEAT-MP / HE, summing to the old ammunition), the coaxial MG on the turret, the TOW's lay time and
        /// every vehicle's eye height.
        /// </summary>
        [Fact]
        public void M5_M6_TheTanks_CarryLoadoutCoaxRoofAndShapedChargeArmour_TheirHealthUnchanged()
        {
            var db = BuildDatabase();
            foreach (var (type, health, top, frontCe, apfsds, eye) in new[]
                     {
                         (TkbEntityTypes.Tank_M1Abrams, 3000f, 60f, 900f, (long)TkbEntityTypes.Munition_120mmApfsds, 2.5f),
                         (TkbEntityTypes.Tank_T72, 2500f, 40f, 700f, (long)TkbEntityTypes.Munition_125mmApfsds, 2.2f),
                     })
            {
                var t = db.GetByType(type)!;
                var p = t.GetDescriptor<CombatPlatformDefDto>()!;
                Assert.Equal(health, p.MaxHealth);
                Assert.Equal(top, p.ArmorTop);
                Assert.Equal(frontCe, p.ArmorFrontCe);
                Assert.Equal(eye, t.GetDescriptor<SensorCapabilitiesDto>()!.EyeHeightStanding);

                var mounts = t.GetDescriptor<WeaponSuiteDto>()!.Mounts;
                Assert.Equal(3, mounts.Count);   // ⭐ CE-4670 (VA-S5) — the gun, the coax, the smoke dischargers (last)
                Assert.Equal(WeaponCategory.SmokeDischarger, mounts[2].Category);
                Assert.Equal(unchecked((ulong)TkbEntityTypes.Munition_VehicleSmokeGrenade), mounts[2].AmmoGuid);
                var gun = mounts[0];
                Assert.Equal(unchecked((ulong)apfsds), gun.AmmoGuid);
                Assert.Equal(gun.InitialAmmunition, System.Linq.Enumerable.Sum(gun.Loadout, l => l.Rounds));   // the same rounds, now sorted
                Assert.Equal(new[] { unchecked((ulong)apfsds), (ulong)TkbEntityTypes.Munition_TankHeatMp, (ulong)TkbEntityTypes.Munition_TankHeFrag },
                             System.Linq.Enumerable.Select(gun.Loadout, l => l.AmmoGuid));

                var coax = mounts[1];
                Assert.Equal(WeaponCategory.MachineGun, coax.Category);
                Assert.Equal(0, coax.TurretIndex);
                Assert.Equal((ulong)TkbEntityTypes.Munition_762Ball, coax.AmmoGuid);
                Assert.Equal(200, coax.MagazineSize);
            }

            var bradley = db.GetByType(TkbEntityTypes.IFV_Bradley)!;
            Assert.Equal(500f, bradley.GetDescriptor<CombatPlatformDefDto>()!.MaxHealth);   // = 100 × 5, stated
            Assert.Equal(1.5f, bradley.GetDescriptor<WeaponSuiteDto>()!.Mounts[1].AimSeconds);   // the TOW's lay
        }

        /// <summary>⭐ <c>CE-3253</c> (BR-8, DA-19) — the two infantry machine gunners carry an LMG as their own mount 0: a MachineGun-category,
        /// belt-fed gun on the M249 / PKM ammunition, a person's body, on their sides. ✅ Red-proof: the M249 back to SmallArms ⇒ red.</summary>
        [Fact]
        public void CE3253_TheInfantryMachineGunners_CarryAnLmg()
        {
            var db = BuildDatabase();
            foreach (var (type, ammo, belt, faction, country) in new[]
                     {
                         (TkbEntityTypes.Infantry_AutomaticRifleman, (ulong)TkbEntityTypes.Munition_556Ball, 200, (byte)1, NedTkbCatalog.UnitedStates),
                         (TkbEntityTypes.Infantry_MachineGunnerPkm, (ulong)TkbEntityTypes.Munition_762Ball, 100, (byte)2, NedTkbCatalog.Russia),
                     })
            {
                var t = db.GetByType(type)!;
                var lmg = t.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
                Assert.Equal((WeaponCategory.MachineGun, ammo, belt), (lmg.Category, lmg.AmmoGuid, lmg.MagazineSize));
                Assert.Equal(CarKinem.Core.VehicleClass.Pedestrian, t.GetDescriptor<VehicleParametersDto>()!.VehicleClass);
                Assert.Equal(country, t.DisType.Country);
                Assert.NotNull(t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.InjuryDefDto>());
            }
        }

        /// <summary>⭐ <c>CE-3254</c> (BR-9, DA-13) — the sniper and the marksmen carry a scoped rifle as mount 0: the design's ≈ 0.3 mil sniper
        /// and ≈ 1 mil DMR spread, a ×4 scope, on their sides. ✅ Red-proof: the M24's scope dropped from the builder's mapping ⇒ red.</summary>
        [Fact]
        public void CE3254_TheSniperAndTheMarksmen_CarryAScopedRifle()
        {
            var db = BuildDatabase();
            foreach (var (type, mils, fov, faction) in new[]
                     {
                         (TkbEntityTypes.Infantry_Sniper, 0.3f, 4f, (byte)1),
                         (TkbEntityTypes.Infantry_Marksman, 1f, 6f, (byte)1),
                         (TkbEntityTypes.Infantry_MarksmanSvd, 1f, 6f, (byte)2),
                     })
            {
                var rifle = db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
                Assert.Equal((mils, 4f, fov, WeaponCategory.SmallArms), (rifle.DispersionMils, rifle.ScopeMagnification, rifle.ScopeFovDegrees, rifle.Category));
            }
        }

        [Fact]
        public void Stage0_Rifleman_HealthGeneratedFromBodyArmour_DamageExplicit()
        {
            const long rifleman = TkbEntityTypes.Infantry_Rifleman;
            Assert.Equal(25f, Get(rifleman, Fdp.Toolkit.Tkb.Parameters.ParameterNames.MaxHealth).Value);   // 5 mm × 5
            Assert.Equal(25f, Get(rifleman, "Weapon[0].DamagePerHit").Value);
            Assert.Equal(Fdp.Toolkit.Tkb.Parameters.ParameterProvenance.Explicit, Get(rifleman, "Weapon[0].DamagePerHit").Provenance);
            Assert.Equal(150f, Get(rifleman, "Weapon[0].MuzzleVelocity").Value);                             // 300 m × 0.5
        }

        /// <summary>
        /// ⭐⭐ M9 (DESIGN_Vehicle_Exposure_Cycle §6, D-K) — the technicals: a pickup that drives like a car (25 m/s, 6 m/s back), no armour
        /// to speak of (5 mm, roof 3), 300 hp and a mobility kill below 60 %, its weapon on a pintle — the HMG all round and up to +70°
        /// (it can fire at a drone) and on the move, the ATGM ±120° and halted for the flight — a 2.2 m eye in the bed, 2 km sight,
        /// heard as a wheeled engine, DIS small wheeled utility vehicle, hostile.
        /// ⭐⭐ WS-4 (W-F, W-I; DESIGN_Weapon_Systems §5) — re-pinned THROUGH THE PRESETS, same numbers: the weapon is no longer the pickup's
        /// type data but the weapon system its bed station starts with (<c>SeatDto.StartWith</c>), its arc that weapon's turret ∩ the
        /// station's limits, its pivot still 1.3 m back and 1.9 m up; and a rifleman starts in the gunner seat (the steer: a gun with
        /// nobody to fire it never fires).
        /// </summary>
        [Fact]
        public void M9_TheTechnicals_APickupWithAPintle_ShootAndScoot()
        {
            var db = BuildDatabase();
            foreach (var (type, elevMax, traverse, category, onTheMove, ammo, pen) in new[]
                     {
                         (TkbEntityTypes.Technical_Hmg, 70f, 180f, WeaponCategory.MachineGun, true, (ulong)TkbEntityTypes.Munition_HmgAp, 0f),
                         (TkbEntityTypes.Technical_Atgm, 20f, 120f, WeaponCategory.Atgm, false, (ulong)TkbEntityTypes.Munition_KornetMissile, 0f),
                         // ⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a) — the other two bed weapons, presets of the same pickup
                         (TkbEntityTypes.Technical_Dshk, 70f, 180f, WeaponCategory.MachineGun, true, (ulong)TkbEntityTypes.Munition_HmgAp, 0f),
                         (TkbEntityTypes.Technical_Minigun, 30f, 180f, WeaponCategory.MachineGun, true, (ulong)TkbEntityTypes.Munition_762Ball, 8f),   // the M134 states its own 8 mm (the door gun's)
                     })
            {
                var t = db.GetByType(type)!;
                var kin = t.GetDescriptor<VehicleParametersDto>()!;
                Assert.Equal(CarKinem.Core.VehicleClass.PersonalCar, kin.VehicleClass);
                Assert.Equal((25f, 6f), (kin.MaxSpeedFwd, kin.MaxSpeedRev));

                var p = t.GetDescriptor<CombatPlatformDefDto>()!;
                Assert.Equal((5f, 5f, 5f, 3f), (p.ArmorFront, p.ArmorSide, p.ArmorRear, p.ArmorTop));
                Assert.Equal((300f, 0.6f), (p.MaxHealth, p.MobilityKillBelowFraction));
                Assert.Null(t.GetDescriptor<WeaponSuiteDto>());   // ⭐ WS-4 — the pickup has no gun of its own

                var seats = t.GetDescriptor<CarrierDefDto>()!.Seats;
                var station = System.Linq.Enumerable.Single(seats, s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station);
                Assert.Equal(TkbEntityTypes.Infantry_Rifleman,
                    System.Linq.Enumerable.Single(seats, s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Gunner).StartWith);
                var gun = db.GetByType(station.StartWith)!;
                Assert.NotNull(gun.GetDescriptor<WeaponSystemDto>());
                var turret = gun.GetDescriptor<TurretSuiteDto>()!.Turrets[0];
                Assert.Equal(elevMax, System.MathF.Min(turret.ElevationMaxDeg, station.ElevationMaxDeg ?? float.MaxValue));
                Assert.Equal(traverse, System.MathF.Min(turret.TraverseMaxDeg, station.TraverseMaxDeg ?? float.MaxValue));
                Assert.Equal(-traverse, System.MathF.Max(turret.TraverseMinDeg, station.TraverseMinDeg ?? float.MinValue));
                Assert.Equal(-1.03f, station.X);                                        // ⭐ CE-19040 — the drawn post (was −1.3)
                Assert.Equal(1.88f, station.Z + turret.PivotZ, 4);

                var weapon = System.Linq.Enumerable.Single(gun.GetDescriptor<WeaponSuiteDto>()!.Mounts);
                Assert.Equal((category, onTheMove, ammo, 0), (weapon.Category, weapon.FireOnMove!.Value, weapon.AmmoGuid, weapon.TurretIndex));
                Assert.Equal(pen, weapon.Penetration);   // 0 = the round's own (the munition template)

                var s = t.GetDescriptor<SensorCapabilitiesDto>()!;
                Assert.Equal((2000f, 2.2f), (s.VisionRange, s.EyeHeightStanding));
                Assert.Equal(SoundSourceClass.WheeledEngine, t.GetDescriptor<SignaturesDto>()!.Acoustic!.MovingClass);
                Assert.Equal((1, 1, 6), (t.DisType.Kind, t.DisType.Domain, t.DisType.Category));
                Assert.Equal(Fdp.Core.ForceId.Hostile, t.GetDescriptor<BehaviorProfileDto>()!.Faction);
            }
        }

        /// <summary>
        /// ⭐⭐ ui handoff P1 (DESIGN_Weapon_Systems §5a) — the patrol HMMWV (102) carries an M2 in its roof ring: its three passenger seats
        /// stay first (0–2, the indices saved scenarios name), then a Gunner seat that starts with a rifleman, EXPOSED while the passengers
        /// stay enclosed, and the ring station it operates — a pintle, all round, NeedsGunner — that starts with an M2 whose pivot ends 2.3 m
        /// up. (Red by construction: the old PassengerSeats(3) has three seats.)
        /// </summary>
        [Fact]
        public void P1_TheHmmwv_CarriesAnM2_InItsRoofRing_ItsPassengerSeatsFirst()
        {
            var db = BuildDatabase();
            var carrier = db.GetByType(TkbEntityTypes.Truck_HMMWV)!.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(Fdp.Toolkit.Behavior.Components.PassengerExposure.Enclosed, carrier.Exposure);
            Assert.Equal(6, carrier.Seats.Count);   // ⭐ 2026-10-31 — + the driver seat (5): a player can drive, shoot or ride
            for (int i = 0; i < 3; i++) Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, carrier.Seats[i].Role);
            var gunner = carrier.Seats[3];
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, TkbEntityTypes.Infantry_Rifleman, (bool?)true),
                         (gunner.Role, gunner.StartWith, gunner.Exposed));
            var ring = carrier.Seats[4];
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Station, MountKinds.Pintle, 3, true, TkbEntityTypes.WeaponSystem_M2Hmg),
                         (ring.Role, ring.Accepts, ring.OperatedBy, ring.NeedsGunner, ring.StartWith));
            Assert.Null(ring.TraverseMinDeg);   // all round: the M2's own pintle limits
            var m2Turret = db.GetByType(TkbEntityTypes.WeaponSystem_M2Hmg)!.GetDescriptor<TurretSuiteDto>()!.Turrets[0];
            Assert.Equal(2.3f, ring.Z + m2Turret.PivotZ, 4);
            var driver = carrier.Seats[5];   // appended: the saved indices 0–4 above are unchanged; empty, so a player can take it
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Driver, 0L), (driver.Role, driver.StartWith));
            Assert.True(ring.Exposed == true, "the roof ring is EXPOSED — enclosed, its M2 was a hidden passenger and never drawn (2026-10-31)");

            // ⭐ 2026-10-31 — the NO-CREW variant (111): the same vehicle, the M2 mounted, the gunner seat empty
            var bare = db.GetByType(TkbEntityTypes.Truck_HMMWV_NoCrew)!;
            Assert.Equal(("HMMWV (M2, crewed)", "HMMWV (M2, no crew)"), (db.GetByType(TkbEntityTypes.Truck_HMMWV)!.Name, bare.Name));
            var bareSeats = bare.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal((6, 0L, TkbEntityTypes.WeaponSystem_M2Hmg), (bareSeats.Count, bareSeats[3].StartWith, bareSeats[4].StartWith));
            var crewed = db.GetByType(TkbEntityTypes.Truck_HMMWV)!.DisType;   // ⭐ R-1067 — the same SISO row, its own Extra (no two types share a DIS)
            Assert.Equal(crewed with { Extra = 0 }, bare.DisType with { Extra = 0 });
            Assert.NotEqual(crewed, bare.DisType);
        }

        /// <summary>
        /// ⭐ 2026-10-31 — every weapon STATION a vehicle shows is exposed: on an enclosed carrier a station seat that does not say so counts as a hidden
        /// passenger and its weapon is never drawn (the HMMWV's M2). Only a station meant to be unseen — stowed or concealed (a car bomb's boot) — may
        /// stay enclosed.
        /// </summary>
        [Fact]
        public void EveryVisibleWeaponStation_IsExposed()
        {
            var db = BuildDatabase();
            var bad = new List<string>();
            foreach (var t in db.GetAll())
            {
                if (t.GetDescriptor<CarrierDefDto>() is not { } c) continue;
                for (int i = 0; i < c.Seats.Count; i++)
                {
                    var seat = c.Seats[i];
                    if (seat.Role != Fdp.Toolkit.Behavior.Components.SeatRole.Station || seat.Stowed || seat.Concealed) continue;
                    // ⭐ Simulated devices S1e-1 — a DEVICE station (Accepts Device only) holds no weapon: the observer HMMWV's rangefinder rides in the cab
                    if (seat.Accepts == MountKinds.Device) continue;
                    bool exposed = seat.Exposed ?? c.Exposure == Fdp.Toolkit.Behavior.Components.PassengerExposure.Open;
                    if (!exposed) bad.Add($"{t.Name} ({t.TkbType}) seat {i}");
                }
            }
            Assert.Empty(bad);
        }

        /// <summary>
        /// ⭐ <c>CE-4146</c> — every built-in mount that fires a BULLET (5.56, 7.62, 9 mm) names its category, so its barrel heat is a rifle's or a
        /// machine gun's (Weapon Layers §5k-1). An untagged mount falls to the single-shot rule (too hot after ~7 rounds, 60 s to cool) — the
        /// three inline rifles of the urban soldiers did, the AssaultRifleman's among them. 🔴 Red-proof: one inline copy back ⇒ red.
        /// </summary>
        [Fact]
        public void CE4146_EveryBulletMount_NamesItsCategory_AndTheAssaultRiflesBarrelLasts150Rounds()
        {
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb();
            var bullets = new HashSet<long> { TkbEntityTypes.Munition_556Ball, TkbEntityTypes.Munition_762Ball,
                                              TkbEntityTypes.Munition_Pistol9mm };
            var bad = new List<string>();
            foreach (var t in tkb.GetAll())
            {
                if (t.GetDescriptor<WeaponSuiteDto>() is not { } suite) continue;
                for (int i = 0; i < suite.Mounts.Count; i++)
                    if (bullets.Contains(unchecked((long)suite.Mounts[i].AmmoGuid))
                        && suite.Mounts[i].Category is not (WeaponCategory.SmallArms or WeaponCategory.MachineGun))
                        bad.Add($"{t.Name} ({t.TkbType}) mount {i}: {suite.Mounts[i].Category}");
            }
            Assert.Empty(bad);

            var assault = tkb.GetAll().Single(t => t.TkbType == TkbEntityTypes.Urban_AssaultRifleman);
            var (perRound, cool) = Fdp.Toolkit.Combat.BarrelHeat.For(assault.GetDescriptor<WeaponSuiteDto>()!.Mounts[0]);
            Assert.Equal(150, (int)System.MathF.Round(1f / perRound));
            Assert.Equal(Fdp.Toolkit.Combat.BarrelHeat.SmallArmsCoolSeconds, cool);
        }

        /// <summary>
        /// ⭐ <c>CE-3233</c> (civilians B-11b, AW-12; §7.13 ST-8/ST-9) — the EXPLOSIVE CHARGE (618) is a charge (never fired) that goes worn,
        /// placed or in a boot; its round (6043) takes its warhead from the library's "8 kg demolition charge" (8 kg: a wider blast than a grenade's);
        /// the civilian car (1002) has one concealed, stowed boot after its four seats. ✅ Red-proof: the library entry renamed ⇒ no warhead ⇒ red.
        /// </summary>
        /// <summary>⭐ CE-4030 — every civilian road vehicle (our civilian car and SUMO's traffic types, AQ93 T1) is a soft skin that can be
        /// hit, as the technical's pickup: a burst damages it, and a SUMO car converted by a hit (AQ93 §15 K7) takes the hit.</summary>
        [Fact]
        public void CE4030_CivilianRoadVehicles_AreSoftSkinsThatCanBeHit()
        {
            var full = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(full);
            foreach (var type in new long[] { TkbEntityTypes.Urban_CivilianCar, TkbEntityTypes.Urban_TrafficHatchback,
                                              TkbEntityTypes.Urban_TrafficVan, TkbEntityTypes.Urban_TrafficBus,
                                              TkbEntityTypes.Urban_TrafficTruck })
            {
                var p = full.GetByType(type)!.GetDescriptor<CombatPlatformDefDto>();
                Assert.NotNull(p);
                Assert.Equal((300f, 0.6f, 5f), (p!.MaxHealth, p.MobilityKillBelowFraction, p.ArmorSide));
            }
        }

        [Fact]
        public void CE3233_TheCharge_IsDetonatedOnly_ItsWarheadIsTheLibrarys_AndTheCarHasABoot()
        {
            var db = BuildDatabase();
            var ws = db.GetByType(TkbEntityTypes.WeaponSystem_ExplosiveCharge)!.GetDescriptor<WeaponSystemDto>()!;
            Assert.True(ws.Charge);
            Assert.Equal(MountKinds.Ground | MountKinds.Carried | MountKinds.Cargo, ws.MountKinds);
            Assert.Equal((ulong)TkbEntityTypes.Munition_ExplosiveCharge,
                db.GetByType(TkbEntityTypes.WeaponSystem_ExplosiveCharge)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].AmmoGuid);

            var full = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(full);
            var charge = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(full, TkbEntityTypes.Munition_ExplosiveCharge).Warhead;
            var grenade = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(full, TkbEntityTypes.Munition_M67Grenade).Warhead;
            Assert.NotNull(charge);
            Assert.True(charge!.BlastLethalRadiusM > grenade!.BlastLethalRadiusM);

            var car = full.GetByType(TkbEntityTypes.Urban_CivilianCar)!.GetDescriptor<CarrierDefDto>()!;
            var boot = car.Seats[^1];
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Station, MountKinds.Cargo, true, true, (bool?)false),
                         (boot.Role, boot.Accepts, boot.Stowed, boot.Concealed, boot.Exposed));
            Assert.Equal(5, car.Seats.Count);
        }

        /// <summary>
        /// ⭐ <c>CE-3233</c> (civilians B-11, AW-6; DESIGN_Civilians_And_Crowd_Control §7.13 ST-7) — the PICK-UP rifle and pistol fire the built-in
        /// soldier's rounds at their STATED muzzle speeds (the range fallback would fly them at 150 / 25 m/s), and the pistol LOOKS like one
        /// (B-7's identification reads it); the rifle looks like a rifle by its category. ✅ Red-proof: the builder ignoring
        /// <c>WeaponMount.MuzzleVelocity</c> ⇒ 150 m/s ⇒ red.
        /// </summary>
        [Fact]
        public void CE3233_ThePickUpRifleAndPistol_FireTheSoldiersRounds_AtTheirOwnSpeed_AndThePistolLooksLikeOne()
        {
            var db = BuildDatabase();
            var rifle = db.GetByType(TkbEntityTypes.WeaponSystem_PickUpRifle)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
            var pistol = db.GetByType(TkbEntityTypes.WeaponSystem_PickUpPistol)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
            Assert.Equal((800f, (ulong)TkbEntityTypes.Munition_556Ball), (rifle.MuzzleVelocity, rifle.AmmoGuid));
            Assert.Equal((360f, (ulong)TkbEntityTypes.Munition_Pistol9mm), (pistol.MuzzleVelocity, pistol.AmmoGuid));
            Assert.Null(rifle.Appearance);
            Assert.Equal(ItemLook.Pistol, pistol.Appearance!.Look);
            Assert.True(db.GetByType(TkbEntityTypes.WeaponSystem_PickUpPistol)!.GetDescriptor<WeaponSystemDto>()!.FireWhileCarried);
        }

        /// <summary>
        /// ⭐⭐ Weapon systems WS-4 (W-F; DESIGN_Weapon_Systems §5) — the catalogue: nine weapon-system types (600–608), each a
        /// <c>Gen.WeaponSystem</c> entity of DIS class 1.1.*.50 with its gun as mount 0; the crew-served ones are manned (a Gunner seat, a
        /// loader's for a two-man weapon) and turret-mounted, the shoulder ones carried and fired carried; the sentry gun is automatic (no
        /// seat, a sensor). Every one has a brain (it holds unless the weapon controls itself, §6). The bare Toyota (106) has a driver, a gunner and one pintle station the gunner operates, empty.
        /// </summary>
        [Fact]
        public void WS4_TheWeaponSystems_AndTheBarePickup()
        {
            var db = BuildDatabase();
            foreach (var (type, kinds, portable, manned, turret, sub) in new[]
                     {
                         (TkbEntityTypes.WeaponSystem_M2Hmg, MountKinds.Ground | MountKinds.Pintle, WeaponPortability.TwoMan, 2, true, (42, 1)),
                         (TkbEntityTypes.WeaponSystem_DshkHmg, MountKinds.Ground | MountKinds.Pintle, WeaponPortability.TwoMan, 2, true, (42, 1)),
                         (TkbEntityTypes.WeaponSystem_M134Minigun, MountKinds.Door | MountKinds.Pintle | MountKinds.Ground, WeaponPortability.Static, 1, true, (42, 2)),
                         (TkbEntityTypes.WeaponSystem_Javelin, MountKinds.Ground | MountKinds.Carried, WeaponPortability.OneMan, 1, false, (43, 1)),
                         (TkbEntityTypes.WeaponSystem_Nlaw, MountKinds.Ground | MountKinds.Carried, WeaponPortability.OneMan, 1, false, (43, 2)),
                         (TkbEntityTypes.WeaponSystem_Law, MountKinds.Carried, WeaponPortability.OneMan, 1, false, (43, 2)),
                         (TkbEntityTypes.WeaponSystem_KornetTripod, MountKinds.Ground | MountKinds.Pintle, WeaponPortability.TwoMan, 2, true, (43, 1)),
                         (TkbEntityTypes.WeaponSystem_TowTripod, MountKinds.Ground | MountKinds.Pintle, WeaponPortability.TwoMan, 2, true, (43, 1)),
                         (TkbEntityTypes.WeaponSystem_SentryGun, MountKinds.Ground | MountKinds.Pintle, WeaponPortability.Static, 0, true, (42, 4)),
                         (TkbEntityTypes.WeaponSystem_PickUpRifle, MountKinds.Ground | MountKinds.Carried, WeaponPortability.OneMan, 1, false, (42, 6)),    // ⭐ CE-3233
                         (TkbEntityTypes.WeaponSystem_PickUpPistol, MountKinds.Ground | MountKinds.Carried, WeaponPortability.OneMan, 1, false, (42, 7)),   // ⭐ CE-3233
                     })
            {
                var t = db.GetByType(type)!;
                var ws = t.GetDescriptor<WeaponSystemDto>()!;
                Assert.Equal((kinds, portable), (ws.MountKinds, ws.Portable));
                Assert.Equal(portable == WeaponPortability.OneMan, ws.FireWhileCarried);
                Assert.Equal((1, 1, sub.Item1, sub.Item2), ((int)t.DisType.Kind, (int)t.DisType.Domain, (int)t.DisType.Category, (int)t.DisType.Subcategory));   // ⭐ R-1067 — 42 gun / 43 launcher (was 50)
                Assert.Single(t.GetDescriptor<WeaponSuiteDto>()!.Mounts);
                Assert.Equal(turret, t.GetDescriptor<TurretSuiteDto>() != null);
                Assert.Equal(manned, t.GetDescriptor<CarrierDefDto>()?.Seats.Count ?? 0);
                Assert.Equal(manned == 0, !ws.NeedsOperator);
                Assert.NotNull(t.GetDescriptor<BehaviorProfileDto>());   // §6 — every one has a brain (it holds unless the weapon controls itself)
                Assert.Equal(manned == 0, t.GetDescriptor<SensorCapabilitiesDto>() != null);   // W-E — only the automatic one sees
            }

            var pickup = db.GetByType(TkbEntityTypes.Pickup_Toyota)!;
            var seats = pickup.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(new[] { Fdp.Toolkit.Behavior.Components.SeatRole.Driver, Fdp.Toolkit.Behavior.Components.SeatRole.Gunner,
                                 Fdp.Toolkit.Behavior.Components.SeatRole.Station }, System.Linq.Enumerable.Select(seats, s => s.Role));
            Assert.Equal((MountKinds.Pintle, 1, true, 0L), (seats[2].Accepts, seats[2].OperatedBy, seats[2].NeedsGunner, seats[2].StartWith));
            Assert.All(seats, s => Assert.Equal(0L, s.StartWith));   // bare
        }

        /// <summary>
        /// ⭐⭐ CE-3203 (DESIGN_Weapon_Systems §5b) — EVERY weapon system type states how it breaks: its presented area (it is EQUIPMENT in a
        /// burst, not a man), its casing (every face), its health and its blast share — and the sophisticated ones (optics, seekers,
        /// electronics: the guided launchers, the sentry) are the fragile ones. ⛔ Before: one helper gave all 13 types 60 health and no
        /// area. A data rail (not red-proved by a mutation: every value is written here).
        /// </summary>
        [Fact]
        public void CE3203_EveryWeaponSystem_StatesHowItBreaks()
        {
            var db = BuildDatabase();
            foreach (var (type, area, casing, health, blast) in new[]
                     {
                         (TkbEntityTypes.WeaponSystem_M2Hmg, 0.35f, 1.5f, 80f, 1f),
                         (TkbEntityTypes.WeaponSystem_DshkHmg, 0.35f, 1.5f, 80f, 1f),
                         (TkbEntityTypes.WeaponSystem_M134Minigun, 0.25f, 1f, 40f, 1f),
                         (TkbEntityTypes.WeaponSystem_Javelin, 0.3f, 0f, 20f, 1f),
                         (TkbEntityTypes.WeaponSystem_Nlaw, 0.15f, 0f, 15f, 1f),
                         (TkbEntityTypes.WeaponSystem_Law, 0.1f, 0f, 10f, 1f),
                         (TkbEntityTypes.WeaponSystem_KornetTripod, 0.35f, 0f, 25f, 1f),
                         (TkbEntityTypes.WeaponSystem_TowTripod, 0.4f, 0f, 25f, 1f),
                         (TkbEntityTypes.WeaponSystem_SentryGun, 0.3f, 1f, 30f, 1f),
                         (TkbEntityTypes.WeaponSystem_Mortar60, 0.2f, 2f, 60f, 1f),
                         (TkbEntityTypes.WeaponSystem_Mortar81, 0.3f, 2f, 80f, 1f),
                         (TkbEntityTypes.WeaponSystem_Mortar120, 0.5f, 2f, 120f, 1f),
                         (TkbEntityTypes.WeaponSystem_Howitzer105, 3.0f, 6f, 400f, 0.5f),
                     })
            {
                var c = db.GetByType(type)!.GetDescriptor<CombatPlatformDefDto>()!;
                Assert.Equal((area, health, blast), (c.PresentedAreaM2, c.MaxHealth, c.BlastSusceptibility));
                Assert.Equal((casing, casing, casing, casing), (c.ArmorFront, c.ArmorSide, c.ArmorRear, c.ArmorTop));
            }
            float Health(long t) => db.GetByType(t)!.GetDescriptor<CombatPlatformDefDto>()!.MaxHealth;
            Assert.True(Health(TkbEntityTypes.WeaponSystem_Javelin) < Health(TkbEntityTypes.WeaponSystem_M2Hmg) / 2f, "a seeker breaks sooner than a receiver");
        }

        /// <summary>
        /// ⭐⭐ M7 (DESIGN_FPV_Drone §2) — TKB type 403, the FPV drone: a Rotorcraft (Gen.Locomotion) with Gen.Flight and NO ground physics,
        /// 10 hp, its weapon = its warhead (munition 6016, reach = its contact radius), heard as rotors, sees 1500 m, DIS air / UAV, hostile.
        /// </summary>
        [Fact]
        public void M7_TheFpvDrone_IsARotorcraftWithAWarhead_NotAGroundVehicle()
        {
            var t = BuildDatabase().GetByType(TkbEntityTypes.Drone_Fpv)!;
            Assert.Equal(LocomotionClass.Rotorcraft, t.GetDescriptor<LocomotionDto>()!.Class);
            Assert.NotNull(t.GetDescriptor<FlightParamsDto>());
            Assert.Null(t.GetDescriptor<VehicleParametersDto>());
            Assert.Equal(10f, t.GetDescriptor<CombatPlatformDefDto>()!.MaxHealth);
            var warhead = System.Linq.Enumerable.Single(t.GetDescriptor<WeaponSuiteDto>()!.Mounts);
            Assert.Equal((ulong)TkbEntityTypes.Munition_FpvWarhead, warhead.AmmoGuid);
            Assert.Equal(t.GetDescriptor<FlightParamsDto>()!.ContactRadiusM, warhead.Range);
            Assert.Equal(SoundSourceClass.Rotor, t.GetDescriptor<SignaturesDto>()!.Acoustic!.MovingClass);
            Assert.Equal(1500f, t.GetDescriptor<SensorCapabilitiesDto>()!.VisionRange);
            Assert.Equal((1, 2, 50), (t.DisType.Kind, t.DisType.Domain, t.DisType.Category));
            Assert.Equal(Fdp.Core.ForceId.Hostile, t.GetDescriptor<BehaviorProfileDto>()!.Faction);
        }

        /// <summary>⭐ CE-3579 (unreal-ig's note) — a destroyed drone does not burn like an aircraft: the FPV (403) is spent on its burst (no lasting fire), the recon (407) and
        /// bomber (408) quadcopters burn their battery 30 s; their heat in flight is still the aircraft's. 📐 A spent FPV burned 900 s, a 1.8 m fire spot.
        /// 🔴 Red-proof: drop the drones' Thermal ⇒ 900 s (the rotorcraft default).</summary>
        [Fact]
        public void CE3579_ADestroyedDrone_BurnsItsBatteryNotAnAircraftsFuel_TheFpvNotAtAll()
        {
            var db = BuildDatabase();
            float Fire(long type) => Fdp.Toolkit.Perception.Signatures.ThermalDefaults.Of(db.GetByType(type))!.FireSeconds;
            Assert.Equal(0f, Fire(TkbEntityTypes.Drone_Fpv));
            Assert.Equal(30f, Fire(TkbEntityTypes.Drone_Recon));
            Assert.Equal(30f, Fire(TkbEntityTypes.Drone_Bomber));
            Assert.Equal(Fdp.Toolkit.Perception.Signatures.ThermalDefaults.For(LocomotionClass.Rotorcraft)!.RunningHeat,
                Fdp.Toolkit.Perception.Signatures.ThermalDefaults.Of(db.GetByType(TkbEntityTypes.Drone_Fpv))!.RunningHeat);   // its heat in flight unchanged
        }

        /// <summary>⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, §6) — the doors-off Black Hawk (404) FLIES routes:
        /// a rotorcraft with <c>Gen.Flight</c> (it holds 30 m over the ground, rounds its corners at 60 m), standing on its three wheels
        /// (what it lands on), still the eight-seat carrier. The plain UH-60 (400) stays a static body.</summary>
        [Fact]
        public void B7_TheDoorsOffBlackHawk_FliesRoutes_OnItsGear()
        {
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Heli_UH60_DoorsOff)!;
            Assert.Equal(LocomotionClass.Rotorcraft, t.GetDescriptor<LocomotionDto>()!.Class);
            var flight = t.GetDescriptor<FlightParamsDto>()!;
            Assert.Equal((30f, 60f, 70f), (flight.HoverHeightM, flight.TurnRadiusM, flight.MaxSpeedMps));
            Assert.Null(t.GetDescriptor<VehicleParametersDto>());                       // not ground physics
            Assert.Equal(3, t.GetDescriptor<BodyGeometryDto>()!.GroundContacts.Count);    // its gear
            var carrier = t.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(12, carrier.Seats.Count);   // ⭐ F4 — 8 riders + 2 door gunners + 2 door stations (the list is 12 wide)
            Assert.Equal(8, System.Linq.Enumerable.Count(carrier.Seats, s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger));
            Assert.NotNull(db.GetByType(TkbEntityTypes.Heli_UH60)!.GetDescriptor<FlightParamsDto>());   // ⭐ CE-18141 — was null: a Move order to it stopped the program
        }

        /// <summary>⭐ Air Ops slice 4 (DESIGN_Air_Operations.md §6, §8) — the attack plane (405) is a FIXED-WING flyer (cruise 150 m/s, stall 60,
        /// bank 60° ⇒ ~1.3 km turns, routes 300 m over the ground) with four Mk-82s on a Bomb mount; the Mk-82 (6022) is an indirect area
        /// warhead (it falls and bursts where it lands).</summary>
        [Fact]
        public void A1_TheAttackPlane_IsAFixedWing_WithFourBombs()
        {
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Jet_AttackA10)!;
            Assert.Equal(LocomotionClass.FixedWing, t.GetDescriptor<LocomotionDto>()!.Class);
            var flight = t.GetDescriptor<FlightParamsDto>()!;
            Assert.Equal((150f, 60f, 60f, 300f), (flight.CruiseSpeedMps, flight.StallSpeedMps, flight.MaxBankDeg, flight.HoverHeightM));
            Assert.Null(t.GetDescriptor<VehicleParametersDto>());
            var bombs = t.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];   // ⭐ Air Ops 6a — the rack stays mount 0; the GAU-8 is mount 1 (F1)
            Assert.Equal((WeaponCategory.Bomb, 4, (ulong)TkbEntityTypes.Munition_Mk82Bomb),
                (bombs.Category, bombs.InitialAmmunition, bombs.AmmoGuid));
            var munitions = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(munitions);
            var mk82 = munitions.GetByType(TkbEntityTypes.Munition_Mk82Bomb)!.GetDescriptor<WarheadDto>()!;
            Assert.True(mk82.Indirect && mk82.HasAreaEffect);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13159</c> (Airborne Insertion §11.11) — the C-130H FLIES (fixed wing, on its gear), has a brain with the planes' standing orders, twelve seats all forward of the two HMMWV platforms, and its two exits stand just outside
        /// the para doors the HOLD template draws (openings 2 and 3), both forward of the ramp's hinge. 🔴 Red-proof: move the doors in the template or here alone ⇒ red.
        /// </summary>
        [Fact]
        public void CE13159_TheHercules_Flies_WithTwelveSeats_AndTwoParaDoors()
        {
            var t = BuildDatabase().GetByType(TkbEntityTypes.Cargo_C130)!;
            Assert.Equal(LocomotionClass.FixedWing, t.GetDescriptor<LocomotionDto>()!.Class);
            var flight = t.GetDescriptor<FlightParamsDto>()!;
            Assert.True(flight.StallSpeedMps * 1.3f <= 67f && flight.RotateSpeedMps > flight.StallSpeedMps, "it can fly the 67 m/s run-in");
            Assert.Equal(3, t.GetDescriptor<BodyGeometryDto>()!.GroundContacts.Count);
            var seats = t.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(12, seats.Seats.Count);
            Assert.All(seats.Seats, s => Assert.True(s.X > 4.2f && s.X < 9.5f && System.Math.Abs(s.Y) < 1.5f, $"a seat at ({s.X}, {s.Y})"));
            var openings = t.GetDescriptor<VehicleOpeningsDto>()!.Openings;
            Assert.Equal(new byte[] { 1, 2, 3 }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(openings, o => o.Id)));
            float hinge = openings[0].HingeX;

            string root = System.AppContext.BaseDirectory;
            while (!System.IO.File.Exists(System.IO.Path.Combine(root, "assets", "buildings", "c130-hold.building.json"))) root = System.IO.Path.GetDirectoryName(root)!;
            using var hold = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(root, "assets", "buildings", "c130-hold.building.json")));
            int doors = 0;
            foreach (var wall in hold.RootElement.GetProperty("storeys")[0].GetProperty("walls").EnumerateArray())
            {
                if (!wall.TryGetProperty("openings", out var ways)) continue;
                foreach (var way in ways.EnumerateArray())
                {
                    float x0 = wall.GetProperty("from")[0].GetSingle(), x1 = wall.GetProperty("to")[0].GetSingle(), y = wall.GetProperty("from")[1].GetSingle();
                    float x = x0 + System.Math.Sign(x1 - x0) * (way.GetProperty("at").GetSingle() + 0.5f * way.GetProperty("width").GetSingle());
                    var exit = seats.RopeAnchors[y > 0f ? 0 : 1];
                    Assert.Equal(y > 0f ? 2 : 3, way.GetProperty("opening").GetInt32());
                    Assert.Equal(x, exit.X, 2);
                    Assert.InRange(System.Math.Abs(exit.Y) - System.Math.Abs(y), 0.05f, 0.3f);
                    Assert.True(x > hinge + 0.45f, "the door is cut into the ramp");
                    doors++;
                }
            }
            Assert.Equal(2, doors);
        }

        /// <summary>
        /// ⭐ <c>CE-3841</c> (DESIGN_Vehicles_In_Water VW-4, §4 ③) — every type in the ONE fording table carries its figure on its <c>Gen.Locomotion</c> (a HMMWV 0.76, a T-62A 1.4, a
        /// pickup 0.7); a ground type the table does not list authors 0 (⇒ the class default at the stamp); every listed type is a ground vehicle the catalogue defines.
        /// 🔴 Red-proof: <c>NedTkbBuilder.WithPhysics</c> drops <c>FordingDepthM</c> ⇒ every listed type reads 0.
        /// </summary>
        [Fact]
        public void CE3841_EveryTypeInTheFordingTable_CarriesItsDepthOnLocomotion()
        {
            var db = BuildDatabase();
            Assert.NotEmpty(VehicleFordingDepths.All);
            foreach (var (type, depth) in VehicleFordingDepths.All)
            {
                var loco = db.GetByType(type)?.GetDescriptor<LocomotionDto>();
                Assert.True(loco != null, $"type {type} is in the fording table but the catalogue defines no Gen.Locomotion for it");
                Assert.True(loco!.Class is LocomotionClass.Wheeled or LocomotionClass.Tracked or LocomotionClass.Amphibious, $"type {type} is {loco.Class}, not a ground vehicle");
                Assert.Equal(depth, loco.FordingDepthM, 3);
            }
            Assert.Equal(0.76f, db.GetByType(TkbEntityTypes.Truck_HMMWV)!.GetDescriptor<LocomotionDto>()!.FordingDepthM, 3);
            Assert.Equal(1.4f, db.GetByType(TkbEntityTypes.Tank_T62A)!.GetDescriptor<LocomotionDto>()!.FordingDepthM, 3);
            // not listed ⇒ the class default: some wheeled type the table does not list (the TRM truck was the example until CE-3878 listed it)
            var unlisted = typeof(TkbEntityTypes).GetFields().Where(f => f.IsLiteral && f.FieldType == typeof(long)).Select(f => (long)f.GetRawConstantValue()!)
                .Where(t => !VehicleFordingDepths.All.ContainsKey(t)).Select(t => db.GetByType(t)?.GetDescriptor<LocomotionDto>())
                .First(l => l is { Class: LocomotionClass.Wheeled });
            Assert.Equal(0f, unlisted!.FordingDepthM);
        }

        /// <summary>
        /// ⭐ <c>CE-3878</c> (DESIGN_Unreal_Ig_Models_To_Types §2 row 1) — every DRIVEN ground type made for unreal-ig's models (CE-3816, CE-13187) has its own fording depth: a 10 t HEMTT
        /// or a radar truck fording only the 0.3 m wheeled default was a data gap. The static launchers (Patriot trailer, S-400) are not driven. 🔴 Red-proof: the HEMTT row removed ⇒ 0.
        /// </summary>
        [Fact]
        public void CE3878_EveryDrivenGroundTypeFromTheIgModels_HasItsOwnFordingDepth()
        {
            var db = BuildDatabase();
            foreach (var type in new[] { TkbEntityTypes.Tank_Leopard2, TkbEntityTypes.Tank_T62A, TkbEntityTypes.Afv_Jaguar, TkbEntityTypes.AirDefence_PatriotTruck, TkbEntityTypes.Radar_TrmTruck,
                                         TkbEntityTypes.IFV_Puma, TkbEntityTypes.Tank_T72B3, TkbEntityTypes.Truck_Eq240, TkbEntityTypes.Truck_HemttTanker, TkbEntityTypes.Car_GazTigr,
                                         TkbEntityTypes.Mrap_Matv, TkbEntityTypes.Mrap_Foxhound })
                Assert.True(db.GetByType(type)!.GetDescriptor<LocomotionDto>()!.FordingDepthM > 0.3f, $"type {type} fords only the class default");
            Assert.Equal(1.22f, db.GetByType(TkbEntityTypes.Truck_HemttTanker)!.GetDescriptor<LocomotionDto>()!.FordingDepthM, 3);
        }

        /// <summary>
        /// ⭐ <c>CE-3908</c> (unreal-ig's NOTE_UnrealIg_To_Backend_Fire_Truck and _Tankers_Feeder_Patrol_Boats; ui's NOTE_Ui_To_Backend_Water_Stream_Drawn) — the types match the
        /// IG's models: the fire engine is the Ural's size, seats its driver where the IG draws him (seat 4, left-hand drive) and turns its monitor on the cab-roof post;
        /// the firefighter's hand line leaves his hands; the five ships exist with their hulls, each its own DIS; each patrol boat's bow gun is a turret at the IG's ring,
        /// and the M21's second gun faces aft. 🔴 Red-proofs: the engine's old box (9.5 m) ⇒ red; the driver's y negated ⇒ red; the M21's aft turret dropped ⇒ red.
        /// </summary>
        [Fact]
        public void CE3908_TheFireEngineTheFirefighterAndTheFiveShips_MatchTheIgModels()
        {
            var db = BuildDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(db);
            var engine = db.GetByType(TkbEntityTypes.Truck_FireEngine)!;
            var body = engine.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal(7.27f, body.Length, 2); Assert.Equal(2.64f, body.Width, 2); Assert.Equal(2.89f, body.Height, 2);
            var seats = engine.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(5, seats.Count);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, seats[4].Role);
            Assert.Equal(new System.Numerics.Vector3(1.18f, 0.49f, 1.74f), new System.Numerics.Vector3(seats[4].X, seats[4].Y, seats[4].Z));
            Assert.Equal(-0.49f, seats[0].Y, 3);   // the front passenger, on the right (CE-13418: the boarding lab's hips)
            var monitor = engine.GetDescriptor<TurretSuiteDto>()!.Turrets[0];
            Assert.Equal(0.98f, monitor.PivotX, 3); Assert.Equal(0f, monitor.PivotY, 3); Assert.Equal(2.6f, monitor.PivotZ, 3);

            var line = db.GetByType(TkbEntityTypes.Civilian_Firefighter)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
            Assert.Equal(0.6f, line.MuzzleOffsetX, 3); Assert.Equal(1.05f, line.MuzzleOffsetZ, 3);

            var dis = new System.Collections.Generic.HashSet<string>();
            foreach (var (type, length, draught) in new[] { (TkbEntityTypes.Ship_SuezTanker, 322f, 14f), (TkbEntityTypes.Ship_Tanker, 303.3f, 19f),
                                                             (TkbEntityTypes.Ship_Coaster, 64f, 5f), (TkbEntityTypes.Boat_Patrol18, 18f, 1.72f),
                                                             (TkbEntityTypes.Boat_PatrolM21, 22f, 2.22f) })
            {
                var t = db.GetByType(type);
                Assert.NotNull(t);
                Assert.Equal(length, t!.GetDescriptor<BodyGeometryDto>()!.Length, 2);
                Assert.Equal(draught, t.GetDescriptor<HullParamsDto>()!.DraughtM, 2);
                Assert.True(dis.Add(t.DisType.ToString()), $"type {type} shares its DIS {t.DisType}");
            }
            foreach (var (type, ringX, ringZ, guns) in new[] { (TkbEntityTypes.Boat_Patrol18, 6.09f, 2.90f, 1), (TkbEntityTypes.Boat_PatrolM21, 8.88f, 2.61f, 2) })
            {
                var t = db.GetByType(type)!;
                var turrets = t.GetDescriptor<TurretSuiteDto>()!.Turrets;
                Assert.Equal(guns, turrets.Count);
                Assert.Equal(ringX, turrets[0].PivotX, 3); Assert.Equal(ringZ, turrets[0].PivotZ, 3);
                var mounts = t.GetDescriptor<WeaponSuiteDto>()!.Mounts;
                Assert.Equal(guns, mounts.Count);
                for (int i = 0; i < guns; i++) { Assert.Equal(i, mounts[i].TurretIndex); Assert.Equal(WeaponCategory.MachineGun, mounts[i].Category); }
            }
            var m21 = db.GetByType(TkbEntityTypes.Boat_PatrolM21)!;
            var aft = m21.GetDescriptor<TurretSuiteDto>()!.Turrets[1];
            Assert.True(aft.PivotX < 0f && aft.TraverseMinDeg > 0f && aft.TraverseMaxDeg > 180f, "the M21's aft gun turns about astern");
            Assert.Equal(180f, m21.GetDescriptor<CarrierDefDto>()!.Seats[2].FacingDegrees, 3);
        }

        /// <summary>⭐ CE-13463 — the IG picks a gun's model by the mount's <c>WeaponType</c>: no shipped mount goes unnamed.
        /// 🔴 Red-proof: the urban <c>Rifle()</c> mount without its name.</summary>
        [Fact]
        public void CE13463_EveryShippedWeaponMount_NamesItsWeapon()
        {
            var unnamed = new System.Collections.Generic.List<string>();
            int mounts = 0;
            foreach (var t in Hrot.Map.Common.HrotEnvironment.CreateTkb().GetAll())
            {
                var suite = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>();
                if (suite == null) continue;
                for (int i = 0; i < suite.Mounts.Count; i++)
                {
                    mounts++;
                    if (string.IsNullOrEmpty(suite.Mounts[i].WeaponType)) unnamed.Add($"{t.TkbType} {t.Name} mount {i} ({suite.Mounts[i].Category}, ammo {suite.Mounts[i].AmmoGuid})");
                }
            }
            Assert.True(mounts > 50, $"{mounts} mounts read");
            Assert.True(unnamed.Count == 0, $"{unnamed.Count} unnamed mounts:\n" + string.Join("\n", unnamed));
        }

        /// <summary>
        /// ⭐ <c>CE-13465</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §17.3c) — the Bell H-13 as unreal-ig measured it: two seats, the pilot on the right inside, a SNIPER on the left in the open door, on a
        /// FIRING seat whose arc is abeam to the left — not the nose, not the tail, not the pilot's side. 🔴 Red-proof: the arc mirrored to the right ⇒ red.
        /// </summary>
        [Fact]
        public void CE13465_TheBellH13_CarriesASniper_InTheOpenLeftDoor()
        {
            var seats = BuildDatabase().GetByType(TkbEntityTypes.Heli_BellH13)!.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(2, seats.Count);
            var (pilot, sniper) = (seats[0], seats[1]);
            Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, pilot.Role);
            Assert.Equal((3.00f, -0.28f, 0.95f), (pilot.X, pilot.Y, pilot.Z));
            Assert.NotEqual(true, pilot.Exposed);
            Assert.Equal(TkbEntityTypes.Infantry_Sniper, sniper.StartWith);
            Assert.Equal((3.00f, 0.28f, 0.95f), (sniper.X, sniper.Y, sniper.Z));
            Assert.Equal(true, sniper.Exposed);
            bool InArc(float deg) => deg >= sniper.TraverseMinDeg && deg <= sniper.TraverseMaxDeg;
            Assert.True(InArc(90f) && InArc(45f) && InArc(135f));
            Assert.False(InArc(0f) || InArc(180f) || InArc(-90f) || InArc(270f));
        }

        /// <summary>
        /// ⭐ <c>CE-13294</c> / <c>CE-13296</c> (docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.1) — the station types carry their service, bay, pad,
        /// stock, launch offsets and (the hospital) beds; the vehicles and helicopters carry their emergency service, a DIS of their own and crew presets that exist;
        /// 166 / 170 / 176 are in SUMO's type list with no random demand. 🔴 Red-proof (compiles): drop the ambulance's paramedic preset ⇒ red.
        /// </summary>
        [Fact]
        public void CE13294_CE13296_TheStationsAndTheEmergencyVehicles_CarryTheirDescriptors()
        {
            var db = BuildDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(db);
            var dis = new System.Collections.Generic.HashSet<string>();

            foreach (var (type, service, pad, stock) in new[]
                     {
                         (TkbEntityTypes.Station_Hospital, EmergencyService.Ambulance, true,  new[] { (TkbEntityTypes.Truck_Ambulance, 4), (TkbEntityTypes.Heli_AirAmbulance, 1) }),
                         (TkbEntityTypes.Station_Fire,     EmergencyService.Fire,      false, new[] { (TkbEntityTypes.Truck_FireEngine, 3) }),
                         (TkbEntityTypes.Station_Police,   EmergencyService.Police,    true,  new[] { (TkbEntityTypes.Car_PoliceCruiser, 4), (TkbEntityTypes.Heli_Police, 1), (TkbEntityTypes.Car_ArmedResponse, 1) }),
                         (TkbEntityTypes.Station_News,     EmergencyService.News,      false, new[] { (TkbEntityTypes.Car_NewsVan, 2), (TkbEntityTypes.Heli_News, 1) }),
                         (TkbEntityTypes.Station_Taxi,     EmergencyService.Taxi,      false, new[] { (TkbEntityTypes.Car_Taxi, 4) }),   // ⭐ CE-13444
                     })
            {
                var t = db.GetByType(type)!;
                var station = t.GetDescriptor<StationDto>()!;
                Assert.Equal(service, station.Service);
                Assert.Equal(pad, station.Pad is { HeightM: > 0f });
                var hq = t.GetDescriptor<DroneHqDto>()!;
                Assert.Equal((station.BayForwardM, station.BayLeftM), (hq.LaunchForwardM, hq.LaunchSideM));   // the launch offsets ARE the bay
                Assert.Equal(stock.Select(s => ((long)s.Item1, s.Item2)),
                             t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.DroneStockDto>()!.Entries.Select(e => (e.Type, e.Count)));
                Assert.Equal(type == TkbEntityTypes.Station_Hospital, t.GetDescriptor<HospitalDto>() is { BedsP1: > 0 });
                Assert.Null(t.GetDescriptor<VehicleParametersDto>());   // ⭐ CE-3920 — a marker: no kinematics, no collider
                Assert.Null(t.GetDescriptor<LocomotionDto>());
                Assert.Null(t.GetDescriptor<CombatPlatformDefDto>());   // ⭐ CE-3920 — no combat platform: the translator would give it a collider
                Assert.Equal(0.6f, t.GetDescriptor<BodyGeometryDto>()!.Length);   // its size only
                Assert.True(dis.Add(t.DisType.ToString()), $"type {type} shares its DIS {t.DisType}");
            }

            foreach (var (type, service, crew) in new[]
                     {
                         (TkbEntityTypes.Truck_Ambulance, EmergencyService.Ambulance, 2), (TkbEntityTypes.Car_NewsVan, EmergencyService.News, 2),
                         (TkbEntityTypes.Car_DefenderPolice, EmergencyService.Police, 2), (TkbEntityTypes.Car_PoliceCruiser, EmergencyService.Police, 2), (TkbEntityTypes.Truck_FireEngine, EmergencyService.Fire, 4),   // ⭐ CE-13436 — was 0: it drove out empty
                         (TkbEntityTypes.Heli_AirAmbulance, EmergencyService.Ambulance, 2), (TkbEntityTypes.Heli_Police, EmergencyService.Police, 2),
                         (TkbEntityTypes.Heli_News, EmergencyService.News, 2), (TkbEntityTypes.Heli_BellH13, EmergencyService.Marksman, 2),
                     })
            {
                var t = db.GetByType(type)!;
                Assert.Equal(service, t.GetDescriptor<EmergencyServiceDto>()!.Service);
                // ⭐ CE-13297 — its beacon group beside the class's lights, on the emergency socket (never the aircraft anti-collision's light_beacon)
                var beacon = Assert.Single(Fdp.Toolkit.Behavior.VehicleLightsCatalog.Of(t), l => l.Kind == Fdp.Toolkit.Tkb.Domain.LightKind.EmergencyBeacon);
                Assert.Equal("light_emergency", beacon.Socket);
                var presets = t.GetDescriptor<CarrierDefDto>()!.Seats.Where(s => s.StartWith != 0).ToList();
                Assert.Equal(crew, presets.Count);
                Assert.All(presets, s => Assert.NotNull(db.GetByType(s.StartWith)));
                if (crew > 0) Assert.Contains(presets, s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Driver);
                // ⭐ CE-13351 (§19.1) — a police CAR is crewed by patrol policemen, never the civil Crew (📐 ir-dispatch: two civilians fled the blast instead of ringing it)
                if (service == EmergencyService.Police && t.GetDescriptor<CarrierDefDto>()!.Seats.Count > 0 && type != TkbEntityTypes.Heli_Police)
                    Assert.All(presets, s => Assert.Equal(TkbEntityTypes.Security_Patrol, s.StartWith));
                Assert.True(dis.Add(t.DisType.ToString()), $"type {type} shares its DIS {t.DisType}");
            }

            foreach (var type in new[] { TkbEntityTypes.Car_DefenderPolice, TkbEntityTypes.Truck_FireEngine, TkbEntityTypes.Truck_Ambulance, TkbEntityTypes.Car_PoliceCruiser })
            {
                var traffic = db.GetByType(type)!.GetDescriptor<Fdp.Toolkit.Traffic.TrafficVehicleDto>()!;
                Assert.Equal(("emergency", 0f), (traffic.VClass, traffic.Weight));
            }
        }

        /// <summary>
        /// ⭐ <c>CE-3924</c> (unreal-ig's NOTE_UnrealIg_To_Backend_City_Models ②A/B/D, ③F) — the ambulance is the IG's size and its openings 0 / 1 are the LEFT / RIGHT rear
        /// leaf (its front doors kept); the city police cruiser is its own type beside the Land Rover; the paramedic is the ambulance's crew; and each emergency ground
        /// vehicle's beacon switches its EmergencyBeacon group's bit in <c>OnMask</c>. 🔴 Red-proof: the two leaves' ids swapped ⇒ red.
        /// </summary>
        [Fact]
        public void CE3924_TheAmbulancesRearDoors_ThePoliceCruiser_TheParamedic_AndTheBeacons()
        {
            var db = BuildDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(db);

            var ambulance = db.GetByType(TkbEntityTypes.Truck_Ambulance)!;
            var body = ambulance.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((5.90f, 2.20f, 2.62f), (body.Length, body.Width, body.Height));
            var openings = Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(ambulance);
            Assert.Equal(new[] { (0, "door_rear_left"), (1, "door_rear_right"), (2, "door_front_left"), (3, "door_front_right") },
                         openings.Select(o => ((int)o.Id, o.Socket!)));
            Assert.All(openings.Take(2), o => Assert.Equal((OpeningKind.Door, Fdp.Toolkit.Behavior.Components.SeatRole.Passenger), (o.Kind, Assert.Single(o.Roles))));
            var crew = ambulance.GetDescriptor<CarrierDefDto>()!.Seats.Where(s => s.StartWith != 0).Select(s => s.StartWith).ToArray();
            Assert.Equal(new[] { TkbEntityTypes.Civilian_Paramedic, TkbEntityTypes.Civilian_Paramedic }, crew);

            var medic = db.GetByType(TkbEntityTypes.Civilian_Paramedic)!;
            Assert.Null(medic.GetDescriptor<WeaponSuiteDto>());
            Assert.Equal(Fdp.Toolkit.Behavior.BehaviorConstants.BrainTierBTree, medic.GetDescriptor<BehaviorProfileDto>()!.BrainTier);
            Assert.NotEqual(db.GetByType(TkbEntityTypes.Civilian_Firefighter)!.DisType, medic.DisType);

            var cruiser = db.GetByType(TkbEntityTypes.Car_PoliceCruiser)!;
            var box = cruiser.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((5.30f, 2.18f, 1.64f), (box.Length, box.Width, box.Height));
            Assert.NotEqual(db.GetByType(TkbEntityTypes.Car_DefenderPolice)!.DisType, cruiser.DisType);

            foreach (var type in new[] { TkbEntityTypes.Car_DefenderPolice, TkbEntityTypes.Truck_FireEngine, TkbEntityTypes.Truck_Ambulance, TkbEntityTypes.Car_PoliceCruiser })
            {
                var lights = Fdp.Toolkit.Behavior.VehicleLightsCatalog.Of(db.GetByType(type)!);
                int group = System.Array.FindIndex(lights, l => l.Kind == LightKind.EmergencyBeacon);
                Assert.True(group >= 0, $"type {type} has no beacon group");
                uint Mask(bool beacon) => Fdp.Toolkit.Behavior.Systems.LightRuleSystem.MaskOf(lights, Fdp.Toolkit.Behavior.Components.LightDiscipline.Normal, dark: false, engine: false, beacon: beacon);
                Assert.Equal((1u << group, 0u), (Mask(true) & (1u << group), Mask(false) & (1u << group)));
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13444</c> (docs/designs/city-life/DESIGN_Taxi_Service.md T-7, T-8) — THE TAXI is the city cruiser's body: the same size, doors and seat places (the passengers' animations fit). Its own are the
        /// colour, one civilian driver, the roof SIGN instead of a beacon. ⛔ It is no emergency vehicle (no service: no siren, no priority), and SUMO never spawns one by itself.
        /// 🔴 Red-proofs: an emergency service given to it ⇒ red · the sign left out ⇒ red · a policeman left in the front seat ⇒ red.
        /// </summary>
        [Fact]
        public void CE13444_TheTaxi_IsTheCruisersBody_WithASignAndACivilianDriver()
        {
            var db = BuildDatabase();
            Hrot.Core.Tkb.CivilianTkbCatalog.RegisterAll(db);
            var taxi = db.GetByType(TkbEntityTypes.Car_Taxi)!;
            var cruiser = db.GetByType(TkbEntityTypes.Car_PoliceCruiser)!;

            var (a, b) = (taxi.GetDescriptor<BodyGeometryDto>()!, cruiser.GetDescriptor<BodyGeometryDto>()!);
            Assert.Equal((b.Length, b.Width, b.Height), (a.Length, a.Width, a.Height));
            Assert.Equal(Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(cruiser).Select(o => (o.Id, o.Socket, o.PointX, o.PointY, o.Style)),
                         Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(taxi).Select(o => (o.Id, o.Socket, o.PointX, o.PointY, o.Style)));
            var seats = taxi.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(cruiser.GetDescriptor<CarrierDefDto>()!.Seats.Select(s => (s.X, s.Y, s.Z)), seats.Select(s => (s.X, s.Y, s.Z)));
            Assert.Equal(new[] { 1, 2, 3 }, Enumerable.Range(0, seats.Count).Where(i => seats[i].Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger).ToArray());   // ⭐ T-6 — a fare sits in the back …
            Assert.True(seats[1].Y < 0f);   // … the kerb side first
            var crew = Assert.Single(seats, s => s.StartWith != 0);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Driver, TkbEntityTypes.Civilian_AdultMale), (crew.Role, crew.StartWith));

            Assert.Null(taxi.GetDescriptor<EmergencyServiceDto>());
            var lights = Fdp.Toolkit.Behavior.VehicleLightsCatalog.Of(taxi);
            Assert.Equal("light_taxi", Assert.Single(lights, l => l.Kind == LightKind.TaxiSign).Socket);
            Assert.DoesNotContain(lights, l => l.Kind == LightKind.EmergencyBeacon);
            Assert.Equal(0f, taxi.GetDescriptor<Fdp.Toolkit.Traffic.TrafficVehicleDto>()!.Weight);
            Assert.NotEqual(cruiser.DisType, taxi.DisType);
            Assert.NotEqual(cruiser.GetDescriptor<VisualDefinitionDto>()!.ColorHex, taxi.GetDescriptor<VisualDefinitionDto>()!.ColorHex);
        }

        /// <summary>
        /// ⭐ <c>CE-3915</c> (user: "shorten the water reach to realistic distances") — the water's best reach (45°, drag-free <c>StreamArc.Reach</c> = v²/g, the arc the IG draws):
        /// a hand line ≈ 25 m, a roof monitor ≈ 60 m — read from the munitions' own TKB warheads (6081 / 6082), the speeds every carrier uses.
        /// 🔴 Red-proof: the hose back at 20 m/s ⇒ 40.8 m ⇒ red.
        /// </summary>
        [Fact]
        public void CE3915_TheWaterReachesRealisticDistances_AHose25mAMonitor60m()
        {
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            float hose = db.GetByType(TkbEntityTypes.Munition_HoseWater)!.GetDescriptor<WarheadDto>()!.StreamSpeedMps;
            float monitor = db.GetByType(TkbEntityTypes.Munition_MonitorWater)!.GetDescriptor<WarheadDto>()!.StreamSpeedMps;
            Assert.InRange(Fdp.Toolkit.Combat.StreamArc.Reach(hose), 24f, 26f);
            Assert.InRange(Fdp.Toolkit.Combat.StreamArc.Reach(monitor), 58f, 62f);
            Assert.Equal(hose, Hrot.Core.Tkb.MunitionTkbCatalog.HoseStreamMps);         // one place: the carriers' mounts read the same constants
            Assert.Equal(monitor, Hrot.Core.Tkb.MunitionTkbCatalog.MonitorStreamMps);
        }

        /// <summary>
        /// ⭐ <c>CE-3856</c> (DESIGN_Vehicles_In_Water A-1) — THE AAV7A1: an AMPHIBIOUS type on TRACKS (the fact apart from the class), afloat at 3.6 m/s, its float depth the class's
        /// 1.1 m, a tracked hull's kinematics preset, 12 seats, its DIS type. 🔴 Red-proofs: <c>WithPhysics</c> drops <c>Tracks</c> ⇒ 0; <c>Amphibious</c> mapped to Wheeled ⇒ the class.
        /// </summary>
        [Fact]
        public void CE3856_TheAav7_IsAnAmphibianOnTracks()
        {
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Amphibian_AAV7A1);
            Assert.NotNull(t);
            var loco = t!.GetDescriptor<LocomotionDto>()!;
            Assert.Equal(LocomotionClass.Amphibious, loco.Class);
            Assert.Equal((byte)1, loco.Tracks);
            Assert.Equal(3.6f, loco.WaterSpeedMps, 3);
            Assert.Equal(1.1f, Fdp.Toolkit.Motion.Locomotions.FordingDepthOf(loco.Class, loco.FordingDepthM), 3);   // ⭐ VW-4 — a floater's figure is its float depth
            Assert.Equal(12, t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>()!.Seats.Count);   // the passenger list's maximum (a spawn refuses more)
            Assert.Equal(CarKinem.Core.VehicleClass.Tank, NedTkbBuilder.MapMobility(TerrainMobility.Amphibious));
            Assert.Null(Fdp.Toolkit.Motion.MotionModelTable.Model(LocomotionClass.Amphibious));   // ⭐ VW-10 — CarKinematics moves it
            Assert.NotNull(t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BehaviorProfileDto>());   // ⭐ CE-3858 — a brain: its orders run
        }

        /// <summary>
        /// ⭐ B8 (M6) / CE-2168 — a NED ground type states its hull SIZE (Body.Geometry, ground-centred) and its locomotion class; a person
        /// does not get a hull. 📐 Without the height every NED hull had collider height 0: no M1 height band, and the blast rule took a
        /// tank for a person (hill-attack-close stalled on HEAT-MP, measured 2026-10-14). Air / naval mobility is not ground physics: it
        /// fails loudly.
        /// </summary>
        [Fact]
        public void B8_ANedHull_StatesItsSizeAndLocomotion_APersonGetsNoHull_AirIsNotGroundPhysics()
        {
            var db = BuildDatabase();
            var m1 = db.GetByType(TkbEntityTypes.Tank_M1Abrams)!;
            var g = m1.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((7.93f, 3.66f, 2.44f, 1.22f), (g.Length, g.Width, g.Height, g.BodyCentreZ));
            Assert.Equal(ReferencePointKind.GroundCentre, g.ReferencePoint);
            Assert.Equal(LocomotionClass.Tracked, m1.GetDescriptor<LocomotionDto>()!.Class);
            Assert.Equal(LocomotionClass.Wheeled, db.GetByType(TkbEntityTypes.Truck_HMMWV)!.GetDescriptor<LocomotionDto>()!.Class);
            var man = db.GetByType(TkbEntityTypes.Infantry_Rifleman)!;
            Assert.Null(man.GetDescriptor<BodyGeometryDto>());
            Assert.Equal(LocomotionClass.Pedestrian, man.GetDescriptor<LocomotionDto>()!.Class);

            var b = new NedTkbBuilder(new TkbDatabase());
            b.DefineVehicle(9500, "a plane on ground physics");
            Assert.Throws<System.NotSupportedException>(() => b.WithPhysics(9500, p => p.Mobility = TerrainMobility.Air));
        }

        /// <summary>
        /// ⭐ Air Ops slice 6a F1 (docs/designs/air-attack/DESIGN_Air_Operations.md §7a, AW-1/AW-2) — the A-10 (405) carries the Mk-82 rack
        /// AND the GAU-8: an Autocannon FIXED forward (no turret) in a 5° nose cone, HEI loaded and an armour-piercing round beside it
        /// (AmmoChoice picks per target). Its rounds' numbers are the library's: the HEI bursts over an area (the "30mm HE" warhead), the
        /// API has no warhead and out-penetrates it; the mount states the HEI's own numbers.
        /// </summary>
        [Fact]
        public void F1_TheAttackPlane_CarriesTheRackAndAFixedForwardGau8_HeiAndAPenetrator()
        {
            var db = BuildDatabase();
            var mounts = db.GetByType(TkbEntityTypes.Jet_AttackA10)!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            Assert.Equal(3, mounts.Count);   // ⭐ CE-2188 (BS-1 §5.4c) — + the flare / chaff dispenser, last
            Assert.Equal(WeaponCategory.Countermeasure, mounts[2].Category);
            Assert.Equal(WeaponCategory.Bomb, mounts[0].Category);
            var gun = mounts[1];
            Assert.Equal((WeaponCategory.Autocannon, -1, 5f, 1150), (gun.Category, gun.TurretIndex, gun.FixedConeDeg, gun.InitialAmmunition));
            Assert.Equal((ulong)TkbEntityTypes.Munition_Gau8Hei, gun.AmmoGuid);
            Assert.Equal(new[] { (ulong)TkbEntityTypes.Munition_Gau8Hei, (ulong)TkbEntityTypes.Munition_Gau8Api },
                System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(gun.Loadout, l => l.AmmoGuid)));

            var munitions = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(munitions);
            var hei = munitions.GetByType(TkbEntityTypes.Munition_Gau8Hei)!;
            var api = munitions.GetByType(TkbEntityTypes.Munition_Gau8Api)!;
            Assert.True(hei.GetDescriptor<WarheadDto>()!.HasAreaEffect);
            Assert.Null(api.GetDescriptor<WarheadDto>());
            float heiPen = hei.GetDescriptor<AmmoWeaponBallisticsDto>()!.PenetrationMm, apiPen = api.GetDescriptor<AmmoWeaponBallisticsDto>()!.PenetrationMm;
            Assert.True(apiPen > 10f * heiPen, $"the penetrator out-penetrates the HEI: {apiPen} vs {heiPen} mm");
            Assert.Equal((heiPen, hei.GetDescriptor<AmmoWeaponBallisticsDto>()!.Damage), (gun.Penetration, gun.DamagePerHit));
            Assert.True(Hrot.Core.Tkb.MunitionTkbCatalog.IsBuiltIn(TkbEntityTypes.Munition_Hydra70Rocket));
        }

        /// <summary>
        /// ⭐ Air Ops slice 6a F2 + F3 (§7a, AW-4/AW-5) — the attack helicopter (406): an air-domain DIS type (1.2.225.20), a Rotorcraft
        /// with its gear; mount 0 a chin M134 on turret 0 (±110°, down to −60°), mount 1 the Hydra pod (a Rocket, fixed forward in an 8°
        /// cone, 38 rounds of munition 6025). The Hydra is UNGUIDED at 700 m/s with an area warhead (the library's "70mm rocket HE").
        /// </summary>
        [Fact]
        public void F2_TheAttackHelicopter_HasAChinMinigunTurret_AndAFixedRocketPod()
        {
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Heli_AH64)!;
            Assert.Equal((byte)1, t.DisType.Kind);
            Assert.Equal(((byte)2, (byte)20), (t.DisType.Domain, t.DisType.Category));
            Assert.Equal(LocomotionClass.Rotorcraft, t.GetDescriptor<LocomotionDto>()!.Class);
            Assert.Null(t.GetDescriptor<VehicleParametersDto>());
            Assert.Equal(3, t.GetDescriptor<BodyGeometryDto>()!.GroundContacts.Count);
            var turret = System.Linq.Enumerable.Single(t.GetDescriptor<TurretSuiteDto>()!.Turrets);
            Assert.Equal((-110f, 110f, -60f), (turret.TraverseMinDeg, turret.TraverseMaxDeg, turret.ElevationMinDeg));
            var mounts = t.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            Assert.Equal((WeaponCategory.MachineGun, 0, 0f), (mounts[0].Category, mounts[0].TurretIndex, mounts[0].FixedConeDeg));
            Assert.Equal((WeaponCategory.Rocket, -1, 8f, 38), (mounts[1].Category, mounts[1].TurretIndex, mounts[1].FixedConeDeg, mounts[1].InitialAmmunition));
            Assert.Equal((ulong)TkbEntityTypes.Munition_Hydra70Rocket, mounts[1].AmmoGuid);

            var munitions = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(munitions);
            var hydra = munitions.GetByType(TkbEntityTypes.Munition_Hydra70Rocket)!;
            var flight = hydra.GetDescriptor<MissileDto>()!;
            Assert.Equal((GuidanceKind.Unguided, 700f), (flight.Guidance, flight.SpeedMps));
            var warhead = hydra.GetDescriptor<WarheadDto>()!;
            Assert.True(warhead.HasAreaEffect && !warhead.Indirect);
            Assert.Equal(1.04f, warhead.ExplosiveKg, 3);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3490</c> BA-9 — the FLAME HELICOPTER (412) is the AH-64 airframe with a flame projector on its chin turret: the same flight, body,
        /// turret, Hydra pod and dispenser as 406 (one definition), its mount 0 a flamethrower firing the flame tank's fuel (60 m), from a nozzle; DIS the
        /// AH-64's with specific 1. 🔴 Red-proof: the chin mount not passed through (the M134 kept) ⇒ red.
        /// </summary>
        [Fact]
        public void CE3490_TheFlameHelicopter_IsTheAh64Airframe_WithAFlameProjectorOnItsChin()
        {
            var db = BuildDatabase();
            var gun = db.GetByType(TkbEntityTypes.Heli_AH64)!;
            var flame = db.GetByType(TkbEntityTypes.Heli_AH64Flame)!;
            Assert.Equal((gun.DisType.Kind, gun.DisType.Domain, gun.DisType.Country, gun.DisType.Category), (flame.DisType.Kind, flame.DisType.Domain, flame.DisType.Country, flame.DisType.Category));
            Assert.Equal((gun.DisType.Subcategory, gun.DisType.Specific, DisCodes.Extra.HrotVariant), (flame.DisType.Subcategory, flame.DisType.Specific, flame.DisType.Extra));   // ⭐ R-1067 — the same AH-64 row, Extra 200 = the flame chin
            Assert.Equal(gun.GetDescriptor<FlightParamsDto>()!.MaxSpeedMps, flame.GetDescriptor<FlightParamsDto>()!.MaxSpeedMps);
            Assert.Equal(LocomotionClass.Rotorcraft, flame.GetDescriptor<LocomotionDto>()!.Class);
            var mounts = flame.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            Assert.Equal(gun.GetDescriptor<WeaponSuiteDto>()!.Mounts.Count, mounts.Count);
            Assert.Equal((WeaponCategory.Flamethrower, 0), (mounts[0].Category, mounts[0].TurretIndex));
            Assert.Equal((ulong)TkbEntityTypes.Munition_TankFlameFuel, mounts[0].AmmoGuid);
            Assert.True(mounts[0].MuzzleOffsetX > 0f, "the jet leaves the nozzle, not the crew's eye");
            Assert.Equal((WeaponCategory.Rocket, (ulong)TkbEntityTypes.Munition_Hydra70Rocket), (mounts[1].Category, mounts[1].AmmoGuid));
            Assert.Equal(WeaponCategory.MachineGun, gun.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].Category);   // the gun ship keeps its M134
        }

        /// <summary>
        /// ⭐ Air Ops slice 6a F2 — the B7 rail for the new type, on ITS catalogue numbers: the attack helicopter on its gear takes a route
        /// off the ground, flies it at its hover height and sets down on its gear at the last Ground waypoint.
        /// </summary>
        [Fact]
        public void F2_B7_TheAttackHelicopter_FliesARoute_FromItsGear_ToItsGear()
        {
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Heli_AH64)!;
            var dto = t.GetDescriptor<FlightParamsDto>()!;
            float rest = -t.GetDescriptor<BodyGeometryDto>()!.GroundContacts[0].Z;

            using var w = new Fdp.Core.EntityRepository();
            w.RegisterComponent<Fdp.Core.SimTransform>();
            w.RegisterComponent<Fdp.Core.SimVelocity>();
            w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            w.RegisterComponent<Fdp.Toolkit.Motion.FlightParams>();
            w.RegisterComponent<Fdp.Toolkit.Motion.FlightState>();
            w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>();
            w.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            w.RegisterComponent<Fdp.Toolkit.Navigation.ManualDrive>();
            w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            w.RegisterComponent<CarKinem.Core.VehicleState>();
            w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var heli = w.CreateEntity();
            w.AddComponent(heli, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(0, 0, rest), Rotation = System.Numerics.Quaternion.Identity });
            w.AddComponent(heli, new Fdp.Core.SimVelocity());
            w.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Rotorcraft });
            w.AddComponent(heli, Fdp.Toolkit.Motion.FlightParams.From(dto));
            w.AddComponent(heli, new Fdp.Toolkit.Motion.FlightState { Airborne = 0 });
            w.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationIntent
                { Mode = Fdp.Toolkit.Navigation.NavigationMode.FollowRoute, IntentId = 1, RouteEntityId = 900 });
            w.AddComponent(heli, new Fdp.Toolkit.Navigation.NavigationStatus());
            w.AddComponent(heli, new Fdp.Toolkit.Combat.Components.Health { Current = 800, Max = 800 });
            w.AddComponent(heli, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(TkbEntityTypes.Heli_AH64) });
            w.SetAuthority<Fdp.Core.SimTransform>(heli, true);

            var routes = new OneRoute();
            routes.Waypoints.AddRange(new[] { Wp(0, 0, Fdp.Toolkit.Navigation.RouteWaypointKind.Ground), Wp(400, 0), Wp(400, 400),
                                              Wp(800, 400, Fdp.Toolkit.Navigation.RouteWaypointKind.Ground) });
            var air = new Fdp.Toolkit.Motion.AirMotionSystem { RouteSource = routes };
            float maxZ = 0f;
            for (int i = 0; i < 60 * 180; i++)
            {
                air.Execute(w, 1f / 60f);
                maxZ = System.MathF.Max(maxZ, w.GetComponent<Fdp.Core.SimTransform>(heli).Position.Z);
                if (w.GetComponent<Fdp.Toolkit.Navigation.NavigationStatus>(heli).Result == Fdp.Toolkit.Navigation.NavigationResult.Arrived) break;
            }
            var end = w.GetComponent<Fdp.Core.SimTransform>(heli).Position;
            var status = w.GetComponent<Fdp.Toolkit.Navigation.NavigationStatus>(heli);
            Assert.Equal((Fdp.Toolkit.Navigation.NavigationResult.Arrived, Fdp.Toolkit.Navigation.NavigationPhase.Landed), (status.Result, status.Phase));
            Assert.True(System.Numerics.Vector2.Distance(new System.Numerics.Vector2(end.X, end.Y), new System.Numerics.Vector2(800, 400)) < 0.5f, $"at {end}");
            Assert.InRange(end.Z, rest - 0.01f, rest + 0.01f);                   // on its gear
            Assert.InRange(maxZ, dto.HoverHeightM - 0.5f, dto.HoverHeightM + 0.5f);   // its hover height over the ground
        }

        /// <summary>
        /// ⭐⭐ Indirect fire IF-1 (I8, IF-G, FM-1; docs/designs/indirect-fire/DESIGN_Indirect_Fire.md §4) — the guns: three mortars (60 mm
        /// one-man, 81 / 120 mm two-man; class Mortar 1.1.*.10, HighOnly 45–85°) and a 105 mm towed howitzer (class TowedArtillery 1.1.*.5,
        /// Both −5–70°, emplaced) — weapon systems crewed through their Gunner seat, each loading its own round; the M109 (class
        /// SelfPropelledArtillery 1.1.225.4, a turret, Both −3–75°, a preset crew of five); the battery (11.1.225.4, three M109s, placed by
        /// hand). No existing type changed: every pre-IF-1 mount still declares no arc.
        /// </summary>
        [Fact]
        public void IF1_TheMortars_TheHowitzers_AndTheBattery()
        {
            var db = BuildDatabase();
            foreach (var (type, cat, sub, portable, seats, category, arc, minEl, maxEl, ammo) in new[]
                     {
                         (TkbEntityTypes.WeaponSystem_Mortar60, 10, 2, WeaponPortability.OneMan, 1, WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, TkbEntityTypes.Munition_60mmMortarHe),
                         (TkbEntityTypes.WeaponSystem_Mortar81, 10, 8, WeaponPortability.TwoMan, 2, WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, TkbEntityTypes.Munition_81mmMortarHe),
                         (TkbEntityTypes.WeaponSystem_Mortar120, 10, 9, WeaponPortability.TwoMan, 2, WeaponCategory.Mortar, IndirectArc.HighOnly, 45f, 85f, TkbEntityTypes.Munition_120mmMortarHe),
                         (TkbEntityTypes.WeaponSystem_Howitzer105, 5, 4, WeaponPortability.Static, 2,   /* ⭐ CE-19040 — + the loader */ WeaponCategory.Howitzer, IndirectArc.Both, -5f, 70f, TkbEntityTypes.Munition_105mmHowitzerHe),
                     })
            {
                var t = db.GetByType(type)!;
                var ws = t.GetDescriptor<WeaponSystemDto>()!;
                Assert.Equal((portable, true), (ws.Portable, ws.NeedsOperator));
                Assert.Equal((1, 1, cat, sub), (t.DisType.Kind, t.DisType.Domain, t.DisType.Category, (int)t.DisType.Subcategory));
                var mount = Assert.Single(t.GetDescriptor<WeaponSuiteDto>()!.Mounts);
                Assert.Equal((category, arc, minEl, maxEl, (ulong)ammo), (mount.Category, mount.Arc, mount.MinElevationDeg, mount.MaxElevationDeg, mount.AmmoGuid));
                Assert.True(mount.DispersionMils > 0f && mount.Range > 0f && mount.FireOnMove != true, $"{t.Name}");
                // ⭐ ui handoff P2 (DESIGN_Indirect_Fire §3.9) — laid by a LAYING turret 0: all round, the mount's elevation window
                Assert.Equal(0, mount.TurretIndex);
                var lay = Assert.Single(t.GetDescriptor<TurretSuiteDto>()!.Turrets);
                Assert.Equal((-180f, 180f, minEl, maxEl), (lay.TraverseMinDeg, lay.TraverseMaxDeg, lay.ElevationMinDeg, lay.ElevationMaxDeg));
                Assert.True(lay.TraverseRateDegPerSec >= 30f && lay.ElevationRateDegPerSec >= 15f, $"{t.Name}: a full lay inside FM-4's 10 s");
                var crew = t.GetDescriptor<CarrierDefDto>()!.Seats;
                Assert.Equal(seats, crew.Count);
                Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Gunner, crew[0].Role);   // a man fires it from its Gunner seat
                Assert.NotNull(t.GetDescriptor<BehaviorProfileDto>());
            }

            var m109 = db.GetByType(TkbEntityTypes.Sph_M109)!;
            Assert.Equal((1, 1, 225, 4), (m109.DisType.Kind, m109.DisType.Domain, (int)m109.DisType.Country, m109.DisType.Category));
            var gun = Assert.Single(m109.GetDescriptor<WeaponSuiteDto>()!.Mounts);
            Assert.Equal((WeaponCategory.Howitzer, IndirectArc.Both, 0, (ulong)TkbEntityTypes.Munition_155mmHowitzerHe),
                         (gun.Category, gun.Arc, gun.TurretIndex, gun.AmmoGuid));
            Assert.NotNull(m109.GetDescriptor<TurretSuiteDto>());
            Assert.Equal(5, System.Linq.Enumerable.Count(m109.GetDescriptor<CarrierDefDto>()!.Seats, s => s.StartWith != 0));   // the preset crew (W-I)
            Assert.NotNull(m109.GetDescriptor<BehaviorProfileDto>());

            var battery = db.GetByType(TkbEntityTypes.Unit_ArtilleryBattery)!;
            Assert.Equal((11, 1, 225, 4), (battery.DisType.Kind, battery.DisType.Domain, (int)battery.DisType.Country, battery.DisType.Category));
            var roster = Assert.Single(battery.GetDescriptor<TkbCompositionDef>()!.Subordinates);
            Assert.Equal((TkbEntityTypes.Sph_M109, 3), (roster.TkbType, roster.Count));

            // no existing type moved: every mount outside the new guns declares no arc (ThrowArc keeps flying it)
            var fresh = new System.Collections.Generic.HashSet<long> { TkbEntityTypes.WeaponSystem_Mortar60, TkbEntityTypes.WeaponSystem_Mortar81,
                TkbEntityTypes.WeaponSystem_Mortar120, TkbEntityTypes.WeaponSystem_Howitzer105, TkbEntityTypes.Sph_M109,
                TkbEntityTypes.WeaponSystem_HowitzerM10,   // ⭐ CE-19040
                TkbEntityTypes.Boat_Cb90 };   // ⭐ CE-13094 — the CB90's turret mortar (AMOS-like) is an indirect gun too
            foreach (var t in db.GetAll())
                if (!fresh.Contains(t.TkbType) && t.GetDescriptor<WeaponSuiteDto>() is { } suite)
                    Assert.All(suite.Mounts, m => Assert.Equal(IndirectArc.Unset, m.Arc));
        }

        /// <summary>⭐ <c>CE-2262</c> SL-0 — the INFANTRY PLATOON: a land unit of the infantry arm at platoon echelon whose roster is three
        /// squad commanders (a composite of composites), with a brain whose standing orders are BasicPlatoonSop (CC-D, CE-2294).</summary>
        [Fact]
        public void CE2262_TheInfantryPlatoon_IsThreeSquads()
        {
            var db = BuildDatabase();
            var platoon = db.GetByType(TkbEntityTypes.Unit_InfantryPlatoon)!;
            var squad = db.GetByType(TkbEntityTypes.Unit_InfantrySquad)!;
            var roster = Assert.Single(platoon.GetDescriptor<TkbCompositionDef>()!.Subordinates);
            Assert.Equal((TkbEntityTypes.Unit_InfantrySquad, 3), (roster.TkbType, roster.Count));
            Assert.Equal("Platoon", platoon.GetDescriptor<TkbCompositionDef>()!.Echelon);
            Assert.Equal((squad.DisType.Kind, squad.DisType.Domain, squad.DisType.Country, squad.DisType.Category),
                         (platoon.DisType.Kind, platoon.DisType.Domain, platoon.DisType.Country, platoon.DisType.Category));   // infantry, one arm
            Assert.NotEqual(squad.DisType.Subcategory, platoon.DisType.Subcategory);                                            // a different echelon
            var brain = platoon.GetDescriptor<BehaviorProfileDto>();
            Assert.NotNull(brain);
            Assert.Equal("BasicPlatoonSop", brain!.DefaultSop);   // ⭐ CE-2294 CC-D
            Assert.Equal("BasicSquadSop", squad.GetDescriptor<BehaviorProfileDto>()!.DefaultSop);   // ⭐ CE-2358 (AQ102 G) — every squad type, by default
        }

        /// <summary>⭐ <c>CE-8318</c> — an ARMED ground vehicle with no SOP authored fights by default: the tanks, the IFV, the crewed HMMWV, every
        /// armed technical and the radar SAM name <c>BasicVehicleSop</c> (the set the stechovice showcase authors by hand). ⛔ What has no gun, or no
        /// crew, stays inert (the bare pickup, the crewless HMMWV); ⛔ and no aircraft — the vehicle SOP's moves are ground moves.
        /// 📐 village-street-fight: the M1 and the T-72 never fired in 300 s. 🔴 Red-proof: drop the default from the tanks.</summary>
        [Fact]
        public void CE8318_AnArmedVehicle_FightsByDefault_TheUnarmedAndTheAircraftDoNot()
        {
            var db = BuildDatabase();
            string? SopOf(long type) => db.GetByType(type)?.GetDescriptor<BehaviorProfileDto>()?.DefaultSop;
            foreach (long t in new[] { TkbEntityTypes.Tank_M1Abrams, TkbEntityTypes.IFV_Bradley, TkbEntityTypes.Tank_T72, TkbEntityTypes.Truck_HMMWV,
                                       TkbEntityTypes.Technical_Hmg, TkbEntityTypes.Technical_Atgm, TkbEntityTypes.Technical_Dshk,
                                       TkbEntityTypes.Technical_Minigun, TkbEntityTypes.Technical_Zu23, TkbEntityTypes.AirDefence_RadarSam })
                Assert.True(SopOf(t) == "BasicVehicleSop", $"type {t}: {SopOf(t) ?? "none"}");
            foreach (long t in new[] { TkbEntityTypes.Pickup_Toyota, TkbEntityTypes.Truck_HMMWV_NoCrew, TkbEntityTypes.Heli_AH64, TkbEntityTypes.Heli_UH60 })
                Assert.True(string.IsNullOrEmpty(SopOf(t)), $"type {t}: {SopOf(t)}");
        }

        /// <summary>⭐ <c>CE-7028</c> — the RECON drone: a rotorcraft with feet, NO weapon (the operator sends it to watch), a 30-minute battery, a
        /// 1 500 m camera, and it does not burst on impact.</summary>
        [Fact]
        public void CE7028_TheReconDrone_HasNoWeapon_ALongBattery_AndFeet()
        {
            var db = BuildDatabase();
            var recon = db.GetByType(TkbEntityTypes.Drone_Recon)!;
            Assert.True(recon.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>() is not { Mounts.Count: > 0 });
            var flight = recon.GetDescriptor<Fdp.Toolkit.Tkb.Domain.FlightParamsDto>()!;
            Assert.Equal(1800f, flight.EnduranceSeconds);
            Assert.False(flight.DetonatesOnImpact);
            Assert.Equal(4, recon.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!.GroundContacts.Count);
        }

        /// <summary>⭐ <c>CE-7027</c> — the BOMBER drone: a rotorcraft with feet and a drop rack (a Bomb mount) of two M67s, a 20-minute battery,
        /// and it does not burst on impact (it drops and comes back).</summary>
        [Fact]
        public void CE7027_TheBomberDrone_CarriesADropRackOfTwoGrenades_AndFeet()
        {
            var db = BuildDatabase();
            var bomber = db.GetByType(TkbEntityTypes.Drone_Bomber)!;
            var mount = Assert.Single(bomber.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>()!.Mounts);
            Assert.Equal(Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb, mount.Category);
            Assert.Equal(2, mount.InitialAmmunition);
            Assert.Equal(TkbEntityTypes.Munition_M67Grenade, (long)mount.AmmoGuid);
            var flight = bomber.GetDescriptor<Fdp.Toolkit.Tkb.Domain.FlightParamsDto>()!;
            Assert.False(flight.DetonatesOnImpact);
            Assert.Equal(1200f, flight.EnduranceSeconds);
            Assert.Equal(4, bomber.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!.GroundContacts.Count);
        }

        /// <summary>⭐ <c>CE-7026</c> / <c>CE-7014</c> (City Battle R-1a, R-2) — the FPV drone has FEET (four ground contacts: a drone landed beside its
        /// operator can take off on its strike order); the jammer type 113 is the crewed HMMWV carrying a 400 m <c>JammerDto</c>, its DIS told apart
        /// from the HMMWV's by its subcategory.</summary>
        [Fact]
        public void CE7026_CE7014_TheFpvHasFeet_TheJammerIsAHmmwvWithA400mBubble()
        {
            var db = BuildDatabase();
            var fpv = db.GetByType(TkbEntityTypes.Drone_Fpv)!;
            Assert.Equal(4, fpv.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BodyGeometryDto>()!.GroundContacts.Count);
            var jammer = db.GetByType(TkbEntityTypes.Ew_DroneJammer)!;
            var hmmwv = db.GetByType(TkbEntityTypes.Truck_HMMWV)!;
            Assert.Equal(400f, jammer.GetDescriptor<Fdp.Toolkit.Tkb.Domain.JammerDto>()!.RadiusM);
            Assert.Null(hmmwv.GetDescriptor<Fdp.Toolkit.Tkb.Domain.JammerDto>());
            Assert.Equal((hmmwv.DisType.Kind, hmmwv.DisType.Domain, hmmwv.DisType.Category), (jammer.DisType.Kind, jammer.DisType.Domain, jammer.DisType.Category));
            Assert.NotEqual(hmmwv.DisType, jammer.DisType);   // ⭐ R-1067 — its own DIS (SISO M1165 + HROT extra 200), no longer a subcategory 9
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3816</c> (NOTE_UnrealIg_To_Backend_New_Vehicle_Models) — the TEN vehicles unreal-ig has models for: each exists with the DIS reported to it, its BODY box (what a round meets), its seats and its
        /// weapons (existing catalog rounds only). 🔴 Red-proof: the CH-47's twelfth seat dropped ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Tank_Leopard2, "1.1.78.1.2.0.0", 7.72f, 3.95f, 2.64f, 0, "120mm_M256,7.62mm_coax,smoke_discharger")]
        [InlineData(TkbEntityTypes.Tank_T62A, "1.1.222.1.4.1.0", 6.63f, 3.25f, 2.40f, 0, "125mm_2A46,7.62mm_coax")]
        [InlineData(TkbEntityTypes.Afv_Jaguar, "1.1.71.2.17.0.0", 7.3f, 3.5f, 3.0f, 0, "25mm_M242,TOW_ATGM,7.62mm_coax,smoke_discharger")]
        [InlineData(TkbEntityTypes.AirDefence_PatriotTrailer, "1.1.225.28.2.2.2", 10.4f, 2.87f, 3.96f, 0, "RadarSam_Launcher")]
        [InlineData(TkbEntityTypes.AirDefence_PatriotTruck, "1.1.78.28.4.2.2", 15.2f, 2.9f, 4.0f, 0, "RadarSam_Launcher")]
        [InlineData(TkbEntityTypes.Radar_TrmTruck, "1.1.71.28.200.0.0", 9.14f, 2.48f, 3.24f, 0, "")]
        [InlineData(TkbEntityTypes.Heli_CH47, "1.2.225.23.1.1.0", 18.0f, 15.4f, 5.6f, 12, "Flare / chaff dispenser")]
        [InlineData(TkbEntityTypes.Heli_MH6, "1.2.225.25.4.1.0", 8.5f, 8.2f, 3.3f, 6, "Flare / chaff dispenser")]
        [InlineData(TkbEntityTypes.Heli_RAH66, "1.2.225.20.4.0.0", 15.3f, 11.9f, 4.3f, 0, "20mm_XM301_chin,Hydra-70 pod,Flare / chaff dispenser")]
        [InlineData(TkbEntityTypes.Plane_Cessna172, "1.2.225.85.11.1.0", 8.28f, 10.31f, 3.08f, 3, "")]
        [InlineData(TkbEntityTypes.Jet_MB339, "1.2.106.40.200.0.0", 10.97f, 10.86f, 3.99f, 0, "")]   // ⭐ CE-19003
        public void CE3816_TheIgModelVehicles_ExistWithTheirDisSizeSeatsAndWeapons(long type, string dis, float length, float width, float height, int seats, string weapons)
        {
            var t = BuildDatabase().GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            var g = t.GetDescriptor<BodyGeometryDto>();
            var v = t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.VehicleParametersDto>();
            var (l, w, h) = g != null ? (g.Length, g.Width, g.Height) : (v!.Length, v.Width, t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CollisionShapeDto>()!.ShapeHeight);
            Assert.Equal((length, width, height), (l, w, h));
            Assert.Equal(seats, t.GetDescriptor<CarrierDefDto>()?.Seats.Count ?? 0);
            Assert.Equal(weapons, string.Join(",", (t.GetDescriptor<WeaponSuiteDto>()?.Mounts ?? new()).Select(m => m.WeaponType)));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3818</c> (NOTE_UnrealIg_To_Backend_Carrier_Deck) — the AIRCRAFT CARRIER: DIS SISO CVN 65 Enterprise; the hull a round meets (342.3 × 43.3, draught 11.0, up to the flight deck
        /// +19.54), moving on the water on the SHIPS' navmesh class, carrying the flight-deck layout. 🔴 Red-proof: the deck layout not added ⇒ red.
        /// </summary>
        [Fact]
        public void CE3818_TheCarrier_ItsHullBox_AndItsFlightDeck()
        {
            var t = BuildDatabase().GetByType(TkbEntityTypes.Ship_Carrier)!;
            Assert.Equal("1.3.225.1.2.1.0", t.DisType.ToString());
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            var h = t.GetDescriptor<HullParamsDto>()!;
            Assert.Equal((342.3f, 43.3f), (g.Length, g.Width));
            Assert.Equal(19.54f, g.BodyCentreZ + g.Height * 0.5f, 2);
            Assert.Equal(11.0f, g.Height * 0.5f - g.BodyCentreZ, 2);
            Assert.Equal(11.0f, h.DraughtM);
            Assert.Equal(Fdp.Toolkit.Navigation.NavLayerMask.Ship, Fdp.Toolkit.Navigation.NavalClasses.LayerFor(h.DraughtM));
            Assert.Equal("cvn65-flight-deck", t.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>()!.Template);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13118</c> / <c>CE-13116</c> (Small_Boat_Raids SR-2, SR-4) — the RAID's two craft: the ASSAULT RHIB (a surface platform, its own DIS, locomotion Surface, ~17 m/s, draught 0.4
        /// as its body's) carries a coxswain, a bow GUNNER whose seat works a CREWED 7.62 mm pintle MG (<c>WeaponSystem_PintleMg</c>: NeedsOperator, a machine gun) and NINE troop seats — one squad —
        /// within the passenger buffer; the SMALL SHIP is ~60 m with a 3 m draught. 🔴 Red-proof: a troop seat dropped ⇒ 8.
        /// </summary>
        [Fact]
        public void CE13118_TheAssaultRhib_AndTheSmallShip_AsTheRaidDesignNamesThem()
        {
            var db = BuildDatabase();
            foreach (long boat in new[] { TkbEntityTypes.Boat_AssaultRhib, TkbEntityTypes.Ship_Small })
            {
                var t = db.GetByType(boat)!;
                Assert.Equal(((byte)1, (byte)3), (t.DisType.Kind, t.DisType.Domain));
                Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
                var h = t.GetDescriptor<HullParamsDto>()!;
                var g = t.GetDescriptor<BodyGeometryDto>()!;
                Assert.Equal(h.DraughtM, g.Height * 0.5f - g.BodyCentreZ, 2);
                Assert.True(t.GetDescriptor<CarrierDefDto>()!.Seats.Count <= Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity);
            }
            var all = new[] { TkbEntityTypes.Boat_Swift, TkbEntityTypes.Boat_Cb90, TkbEntityTypes.Boat_LandingCraft, TkbEntityTypes.Boat_Speed, TkbEntityTypes.Boat_AssaultRhib, TkbEntityTypes.Ship_Small };
            Assert.Equal(all.Length, all.Select(b => db.GetByType(b)!.DisType).Distinct().Count());

            var rhib = db.GetByType(TkbEntityTypes.Boat_AssaultRhib)!;
            Assert.Equal(17f, rhib.GetDescriptor<HullParamsDto>()!.MaxSpeedMps);
            var box = rhib.GetDescriptor<BodyGeometryDto>()!;   // ⭐ CE-13178 — the real 7 m RHIB
            Assert.Equal((7.87f, 2.68f), (box.Length, box.Width));
            Assert.Equal(2.48f, box.Height, 3);
            var seats = rhib.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(9, seats.Count(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger));
            Assert.Single(seats, x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Driver);
            int gunner = seats.FindIndex(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Gunner);
            var station = Assert.Single(seats, x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station);
            Assert.Equal((TkbEntityTypes.WeaponSystem_PintleMg, gunner, true), (station.StartWith, station.OperatedBy, station.NeedsGunner));
            var mg = db.GetByType(TkbEntityTypes.WeaponSystem_PintleMg)!;
            Assert.True(mg.GetDescriptor<WeaponSystemDto>()!.NeedsOperator);
            Assert.Contains(mg.GetDescriptor<WeaponSuiteDto>()!.Mounts, m => m.Category == WeaponCategory.MachineGun && m.WeaponType.StartsWith("7.62", StringComparison.Ordinal));

            var ship = db.GetByType(TkbEntityTypes.Ship_Small)!.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal(60f, ship.Length);
            Assert.Equal(3.0f, db.GetByType(TkbEntityTypes.Ship_Small)!.GetDescriptor<HullParamsDto>()!.DraughtM);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13178</c> (NOTE_UnrealIg_To_Backend_Small_Boats) — the three small inflatables: each a surface platform with its own DIS, the note's box and water line, its
        /// seat count with one helm, no weapons; and the Assault RHIB's seats moved in the SAME order (port is +y). 🔴 Red-proof: a DIS row removed or shared ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Boat_RescueInflatable, "1.3.0.101.3.0.0", 4.90f, 2.42f, 0.18f, 0.98f, 8)]
        [InlineData(TkbEntityTypes.Boat_Crrc, "1.3.225.65.2.0.0", 4.02f, 1.80f, 0.27f, 0.58f, 8)]
        [InlineData(TkbEntityTypes.Boat_FastRib, "1.3.225.65.200.0.0", 4.66f, 1.68f, 0.20f, 1.18f, 7)]
        [InlineData(TkbEntityTypes.Boat_JetSki, "1.3.0.84.200.0.0", 3.40f, 1.31f, 0.27f, 0.98f, 3)]    // ⭐ CE-3899 — the two jet skis (NOTE_UnrealIg_To_Backend_Jet_Ski)
        [InlineData(TkbEntityTypes.Boat_JetSki2, "1.3.0.84.201.0.0", 3.30f, 1.24f, 0.26f, 0.86f, 3)]
        public void CE13178_TheSmallBoats_AsTheIgKitsDescribeThem(long type, string dis, float length, float beam, float draft, float top, int seats)
        {
            var t = BuildDatabase().GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((length, beam), (g.Length, g.Width));
            Assert.Equal(draft, g.Height * 0.5f - g.BodyCentreZ, 3);
            Assert.Equal(top, g.Height * 0.5f + g.BodyCentreZ, 3);
            Assert.Equal(draft, t.GetDescriptor<HullParamsDto>()!.DraughtM, 3);
            var c = t.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(seats, c.Count);
            Assert.Single(c, x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Driver);
            Assert.Empty(t.GetDescriptor<WeaponSuiteDto>()?.Mounts ?? new());
            if (type is TkbEntityTypes.Boat_JetSki or TkbEntityTypes.Boat_JetSki2)   // ⭐ CE-3899 — seat 0 the driver, then two passengers astride behind him, on the centre line, at the kit's hips
            {
                Assert.Equal(Fdp.Toolkit.Behavior.Components.SeatRole.Driver, c[0].Role);
                Assert.All(c, x => Assert.Equal(Fdp.Toolkit.Tkb.Domain.SeatPose.Sit, x.Pose));
                Assert.All(c, x => Assert.Equal(0f, x.Y));
                Assert.True(c[0].X > c[1].X && c[1].X > c[2].X);   // driver forward, passengers aft
                Assert.Equal(type == TkbEntityTypes.Boat_JetSki ? (-0.35f, 0.78f, 0.90f) : (-0.35f, 0.75f, 0.81f), (c[0].X, c[0].Z, c[2].Z));
                Assert.Equal(30f, t.GetDescriptor<HullParamsDto>()!.MaxSpeedMps);
            }

            var rhib = BuildDatabase().GetByType(TkbEntityTypes.Boat_AssaultRhib)!.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(12, rhib.Count);
            Assert.Equal((1.60f, 1.00f, 1.60f, -1.00f), (rhib[3].X, rhib[3].Y, rhib[4].X, rhib[4].Y));
            Assert.Equal((2.70f, 1.05f, -2.35f), (rhib[2].X, rhib[2].Z, rhib[11].X));
        }

        /// <summary>
        /// ⭐ <c>CE-13187</c> (NOTE_UnrealIg_To_Backend_Usvs_Drones_And_Vehicles) — the three strike USVs: a surface platform with its own DIS, the note's box and water line, moving as the
        /// fast RIB, NO crew seat — one concealed cargo station with the explosive charge. ⚠ A boat carries no mass (<c>Gen.Hull</c> has none). 🔴 Red-proof: the charge station dropped ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Usv_MaguraV5, "1.3.260.50.200.0.0", 5.73f, 1.50f, 0.28f, 0.71f)]
        [InlineData(TkbEntityTypes.Usv_MaguraV3, "1.3.260.50.201.0.0", 5.51f, 1.52f, 0.26f, 0.79f)]
        [InlineData(TkbEntityTypes.Usv_SeaBaby, "1.3.260.50.202.0.0", 6.00f, 2.02f, 0.47f, 0.99f)]
        public void CE13187_TheStrikeUsvs_UncrewedBoats_WithACharge(long type, string dis, float length, float beam, float draft, float top)
        {
            var t = BuildDatabase().GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((length, beam), (g.Length, g.Width));
            Assert.Equal(draft, g.Height * 0.5f - g.BodyCentreZ, 3);
            Assert.Equal(top, g.Height * 0.5f + g.BodyCentreZ, 3);
            var h = t.GetDescriptor<HullParamsDto>()!;
            Assert.Equal((draft, 20f), (h.DraughtM, h.MaxSpeedMps));
            var seat = Assert.Single(t.GetDescriptor<CarrierDefDto>()!.Seats);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Station, MountKinds.Cargo, TkbEntityTypes.WeaponSystem_SeaDroneCharge), (seat.Role, seat.Accepts, seat.StartWith));
            // ⭐ CE-19037 — 250 kg, a charge nobody lifts. 🔴 Red-proof: the library entry renamed ⇒ no warhead ⇒ red
            var full = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(full);
            var charge = full.GetByType(TkbEntityTypes.WeaponSystem_SeaDroneCharge)!;
            Assert.Equal((true, WeaponPortability.Static), (charge.GetDescriptor<WeaponSystemDto>()!.Charge, charge.GetDescriptor<WeaponSystemDto>()!.Portable));
            var round = unchecked((long)charge.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].AmmoGuid);
            Assert.Equal(TkbEntityTypes.Munition_SeaDroneCharge, round);
            Assert.Equal(250f, Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(full, round).Warhead!.ExplosiveKg);
        }

        /// <summary>
        /// ⭐ <c>CE-19027</c> (DESIGN_Demo_Sea_Drones_Attack_A_Harbour §3) — the Magura V5 drone carrier: the V5's hull and motion, NO seat (so it may work its own hatch), one hatch at the
        /// note's place, four FPVs flying on their own. 🔴 Red-proof: the hatch's or the stock's line dropped ⇒ red.
        /// </summary>
        [Fact]
        public void CE19027_TheMaguraV5Carrier_AHatchAndFourFpvs_NoSeats()
        {
            Assert.Equal(161L, TkbEntityTypes.Usv_MaguraV5Carrier);   // a permanent wire value
            var db = BuildDatabase();
            var t = db.GetByType(TkbEntityTypes.Usv_MaguraV5Carrier)!;
            var v5 = db.GetByType(TkbEntityTypes.Usv_MaguraV5)!;
            Assert.Equal("1.3.260.50.203.0.0", t.DisType.ToString());
            Assert.Equal(v5.GetDescriptor<HullParamsDto>(), t.GetDescriptor<HullParamsDto>());
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((5.73f, 1.50f), (g.Length, g.Width));
            Assert.Empty(t.GetDescriptor<CarrierDefDto>()?.Seats ?? new());   // no seat; an EMPTY carrier is allowed (CE-19028: its own hatch needs one)
            var hatch = Assert.Single(t.GetDescriptor<VehicleOpeningsDto>()!.Openings);
            Assert.Equal(((byte)1, OpeningKind.Hatch, 3f), (hatch.Id, hatch.Kind, hatch.OpenSeconds));
            Assert.Equal((1.25f, 0f, 0.42f), (hatch.HingeX, hatch.HingeY, hatch.HingeZ));
            Assert.NotNull(t.GetDescriptor<DroneHqDto>());
            Assert.Equal((DroneControlMode.Autonomous, 0), (t.GetDescriptor<DroneControlDto>()!.Mode, t.GetDescriptor<DroneControlDto>()!.Seats));
            var stock = Assert.Single(t.GetDescriptor<DroneStockDto>()!.Entries);
            Assert.Equal((TkbEntityTypes.Drone_Fpv, 4), (stock.Type, stock.Count));
        }

        /// <summary>
        /// ⭐ <c>CE-19027</c> — the Magura V7: the note's hull and water line, two surface missiles on its rails and no reload, no charge, no seats. 🔴 Red-proof: the mount dropped ⇒ red.
        /// </summary>
        [Fact]
        public void CE19027_TheMaguraV7_TwoSurfaceMissilesOnItsRails()
        {
            Assert.Equal(162L, TkbEntityTypes.Usv_MaguraV7);   // a permanent wire value
            var t = BuildDatabase().GetByType(TkbEntityTypes.Usv_MaguraV7)!;
            Assert.Equal("1.3.260.50.204.0.0", t.DisType.ToString());
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((7.20f, 2.10f), (g.Length, g.Width));
            Assert.Equal(0.48f, g.Height * 0.5f - g.BodyCentreZ, 3);
            Assert.Equal(0.48f, t.GetDescriptor<HullParamsDto>()!.DraughtM);
            Assert.Null(t.GetDescriptor<CarrierDefDto>());
            var w = Assert.Single(t.GetDescriptor<WeaponSuiteDto>()!.Mounts);
            Assert.Equal((2, 0, TkbEntityTypes.Munition_JavelinMissile), (w.InitialAmmunition, w.MagazineSize, (long)w.AmmoGuid));
            Assert.Single(t.GetDescriptor<TurretSuiteDto>()!.Turrets);
        }

        /// <summary>
        /// ⭐ <c>CE-19040</c> (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ③ ④, NOTE_UnrealIg_To_Backend_Damen_LSV) — the crews' places at their guns, and the new types: DIS, box, what
        /// turns. 🔴 Red-proof: a gunner's place dropped (he sits at 0, 0, 0) ⇒ red.
        /// </summary>
        [Fact]
        public void CE19040_TheCrewsPlaces_AndTheNewModels()
        {
            var db = BuildDatabase();
            (float, float, SeatPose, float) Seat(long type, int i) { var s = db.GetByType(type)!.GetDescriptor<CarrierDefDto>()!.Seats[i]; return (s.X, s.Y, s.Pose, s.FacingDegrees); }
            Assert.Equal((-0.55f, 0.35f, SeatPose.Kneel, 0f), Seat(TkbEntityTypes.WeaponSystem_Mortar60, 0));
            Assert.Equal((0.30f, -0.50f, SeatPose.Kneel, 90f), Seat(TkbEntityTypes.WeaponSystem_Mortar81, 1));
            Assert.Equal((0.35f, -0.65f, SeatPose.Stand, 90f), Seat(TkbEntityTypes.WeaponSystem_Mortar120, 1));
            Assert.Equal((-0.35f, 0.75f, SeatPose.Stand, 0f), Seat(TkbEntityTypes.WeaponSystem_Howitzer105, 0));
            Assert.Equal((0.31f, 1.00f, SeatPose.Kneel, -90f), Seat(TkbEntityTypes.WeaponSystem_Flak88, 0));
            Assert.Equal((-0.90f, -0.80f, SeatPose.Stand, 90f), Seat(TkbEntityTypes.WeaponSystem_Flak88, 1));
            Assert.Equal((-1.75f, 0f, SeatPose.Stand, 0f), Seat(TkbEntityTypes.Technical_Hmg, 1));
            Assert.Equal(-1.03f, db.GetByType(TkbEntityTypes.Technical_Hmg)!.GetDescriptor<CarrierDefDto>()!.Seats[2].X);

            foreach (var (type, id, dis, length, turrets) in new[]
                     {
                         (TkbEntityTypes.Ship_DamenLsv, 163L, "1.3.153.16.200.0.0", 68.7f, 0),
                         (TkbEntityTypes.Spaag_Zsu234, 164L, "1.1.222.2.202.0.0", 6.54f, 1),
                         (TkbEntityTypes.Recon_Fennek, 165L, "1.1.78.2.201.0.0", 5.59f, 1),
                         (TkbEntityTypes.Car_DefenderPolice, 166L, "1.1.0.81.210.0.0", 4.60f, 0),
                         (TkbEntityTypes.Jet_FA18C, 426L, "1.2.225.1.9.3.0", 17.07f, 0),
                     })
            {
                var t = db.GetByType(type)!;
                Assert.Equal((id, dis), (type, t.DisType.ToString()));
                Assert.Equal(length, t.GetDescriptor<BodyGeometryDto>()!.Length);
                Assert.Equal(turrets, t.GetDescriptor<TurretSuiteDto>()?.Turrets.Count ?? 0);
            }
            Assert.Equal(3.0f, db.GetByType(TkbEntityTypes.Ship_DamenLsv)!.GetDescriptor<HullParamsDto>()!.DraughtM);
            // ⭐ CE-19038 — her gangway, where unreal-ig measured it: port side, 1.7 m down reaches a 2 m quay
            var gangway = Assert.Single(db.GetByType(TkbEntityTypes.Ship_DamenLsv)!.GetDescriptor<VehicleOpeningsDto>()!.Openings);
            Assert.Equal((true, 90f, 0f, 5.06f, 3.7f, 5.0f, 1.5f), (gangway.Gangway, gangway.FacingDegrees, gangway.HingeX, gangway.HingeY, gangway.HingeZ, gangway.LengthM, gangway.WidthM));
            Assert.True(-gangway.LengthM * System.MathF.Cos(gangway.DownDegrees * System.MathF.PI / 180f) >= 1.7f, "its lip reaches the quay");
            Assert.Equal((630L, 631L), (TkbEntityTypes.WeaponSystem_Flak88, TkbEntityTypes.WeaponSystem_HowitzerM10));
            // an un-laid tube stands at its lowest lay, a gun that can lie level lies level
            Assert.Equal(System.MathF.PI / 4f, Fdp.Toolkit.Combat.TurretSlew.RestElevation(db.GetByType(TkbEntityTypes.WeaponSystem_Mortar60)!.GetDescriptor<TurretSuiteDto>()!.Turrets[0]), 4);
            Assert.Equal(0f, Fdp.Toolkit.Combat.TurretSlew.RestElevation(db.GetByType(TkbEntityTypes.WeaponSystem_Flak88)!.GetDescriptor<TurretSuiteDto>()!.Turrets[0]));
        }

        /// <summary>⭐ <c>CE-13187</c> — the two frigates: the published beam, the note's draught and mast top, a bridge crew of two, on the water, each its own DIS.</summary>
        [Theory]
        [InlineData(TkbEntityTypes.Ship_FrigateFfg7, "1.3.225.6.200.0.0", 135.6f, 13.7f, 4.7f, 29.8f)]
        [InlineData(TkbEntityTypes.Ship_FrigateType054A, "1.3.45.6.200.0.0", 135.5f, 16.0f, 5.2f, 29.0f)]
        public void CE13187_TheFrigates_TheirHulls(long type, string dis, float length, float beam, float draft, float top)
        {
            var t = BuildDatabase().GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((length, beam), (g.Length, g.Width));
            Assert.Equal(top, g.Height * 0.5f + g.BodyCentreZ, 3);
            Assert.Equal(draft, t.GetDescriptor<HullParamsDto>()!.DraughtM);
            Assert.Equal(2, t.GetDescriptor<CarrierDefDto>()!.Seats.Count);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5121</c> (NOTE_UnrealIg_To_Backend_Ferries_And_Cutter) — unreal-ig's two ferries and the cutter: each a surface ship with its own DIS, its class, the
        /// note's box and water line; the LCT under the open-sea draught (it beaches, its ramp opens anywhere), Cinderella over it. 🔴 Red-proof: a DIS row removed ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Ship_CarFerryLct, "1.3.120.80.4.0.0", 65.6f, 11.4f, 1.65f, 10.55f, "Ferry")]
        [InlineData(TkbEntityTypes.Ship_CruiseFerry, "1.3.70.80.2.0.0", 191f, 29f, 6.6f, 44.8f, "CruiseFerry")]
        [InlineData(TkbEntityTypes.Ship_Cutter, "1.3.225.7.200.0.0", 26f, 7.5f, 0.9f, 10.8f, "PatrolCraft")]
        public void CE5121_TheFerriesAndTheCutter(long type, string dis, float length, float beam, float draft, float top, string className)
        {
            var t = BuildDatabase().GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            Assert.Equal(className, Hrot.Core.Tkb.EntityClassTable.Default.MostSpecific(t.DisType)!.Name);
            Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((length, beam), (g.Length, g.Width));
            Assert.Equal(top, g.Height * 0.5f + g.BodyCentreZ, 3);
            var h = t.GetDescriptor<HullParamsDto>()!;
            Assert.Equal(draft, h.DraughtM);
            Assert.True(h.MaxSpeedMps > 0f && h.TurnRateDeg > 0f && h.AccelMps2 > 0f);
            Assert.Equal(draft > Fdp.Toolkit.Navigation.NavalClasses.ShipDraughtM, type == TkbEntityTypes.Ship_CruiseFerry);
            Assert.True(t.GetDescriptor<CarrierDefDto>()!.Seats.Count <= Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5121</c> — the LCT's car deck and bow ramp (Cinderella's: <see cref="CE5112_CinderellasGarageAndSternRamp"/>): the ramp at the note's hinge, its lip at (33.0, 0, −1.7) when down
        /// (105° from vertical = the note's 15° below level). 🔴 Red-proof: the ramp or the deck descriptor not added ⇒ red.
        /// </summary>
        [Fact]
        public void CE5121_TheCarFerrysDeckAndRamp()
        {
            var db = BuildDatabase();
            var lct = db.GetByType(TkbEntityTypes.Ship_CarFerryLct)!;
            Assert.Equal("lct-cardeck", lct.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>()!.Template);
            var ramp = Assert.Single(Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(lct));
            Assert.Equal((OpeningKind.Ramp, 23.62f, 0f, 0.84f, 9.75f, 7.6f), (ramp.Kind, ramp.HingeX, ramp.HingeY, ramp.HingeZ, ramp.LengthM, ramp.WidthM));
            float a = ramp.DownDegrees * MathF.PI / 180f;
            Assert.Equal(33.0f, ramp.HingeX + ramp.LengthM * MathF.Sin(a), 1);
            Assert.Equal(-1.68f, ramp.HingeZ + ramp.LengthM * MathF.Cos(a), 1);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5112</c> — Cinderella's garage and STERN ramp: the note's hinge and size, facing aft, the lip on a 2 m quay (91° from vertical), and passenger
        /// seats on the garage floor. 🔴 Red-proof: the ramp's <c>FacingDegrees</c> left 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE5112_CinderellasGarageAndSternRamp()
        {
            var cruise = BuildDatabase().GetByType(TkbEntityTypes.Ship_CruiseFerry)!;
            Assert.Equal("cinderella-garage", cruise.GetDescriptor<Fdp.Toolkit.Terrain.DeckLayoutDto>()!.Template);
            var ramp = Assert.Single(Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.Of(cruise));
            Assert.Equal((OpeningKind.Ramp, 180f, -90.70f, 0f, 2.13f, 9.12f, 19.3f), (ramp.Kind, ramp.FacingDegrees, ramp.HingeX, ramp.HingeY, ramp.HingeZ, ramp.LengthM, ramp.WidthM));
            float a = ramp.DownDegrees * MathF.PI / 180f;
            Assert.InRange(ramp.HingeZ + ramp.LengthM * MathF.Cos(a), 1.9f, 2.05f);            // the lip on the quay
            Assert.True(ramp.DownDegrees <= 97.7f);                                            // past it the door cuts the stern lip
            var passengers = cruise.GetDescriptor<CarrierDefDto>()!.Seats.Where(s => s.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Passenger).ToList();
            Assert.Equal(10, passengers.Count);
            Assert.All(passengers, s => Assert.Equal(2.13f, s.Z));
        }

        /// <summary>⭐ <c>CE-5121</c> — the cutter's twin gun turret aft: the note's ring, ±150° about astern (never forward), at rest facing aft, −5 … +60°.</summary>
        [Fact]
        public void CE5121_TheCuttersTurretFacesAft()
        {
            var t = BuildDatabase().GetByType(TkbEntityTypes.Ship_Cutter)!;
            var turret = Assert.Single(t.GetDescriptor<TurretSuiteDto>()!.Turrets);
            Assert.Equal((-8.55f, 0f, 2.65f), (turret.PivotX, turret.PivotY, turret.PivotZ));
            Assert.Equal(MathF.PI, MathF.Abs(Fdp.Toolkit.Combat.TurretSlew.RestAzimuth(turret)), 3);
            Assert.False(Fdp.Toolkit.Combat.TurretSlew.InArc(turret, 0f, 0f));
            Assert.True(Fdp.Toolkit.Combat.TurretSlew.InArc(turret, -170f * MathF.PI / 180f, 0f));
            Assert.Equal((-5f, 60f), (turret.ElevationMinDeg, turret.ElevationMaxDeg));
            var mount = Assert.Single(t.GetDescriptor<WeaponSuiteDto>()!.Mounts);
            Assert.Equal((WeaponCategory.Autocannon, 0), (mount.Category, mount.TurretIndex));
        }

        /// <summary>
        /// ⭐ <c>CE-13187</c> — the new ground and air models: DIS, the box and its reference point, the seats copied from the source type, the weapons (existing catalog rounds only).
        /// 🔴 Red-proof: the M-ATV's / Tigr's body geometry left as the HMMWV's ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.IFV_Puma, "1.1.78.2.200.0.0", ReferencePointKind.GroundCentre, 7.60f, 4.06f, 3.60f, 6, "25mm_M242,TOW_ATGM,smoke_discharger")]
        [InlineData(TkbEntityTypes.Tank_T72B3, "1.1.222.1.200.0.0", ReferencePointKind.GroundCentre, 6.90f, 3.59f, 2.23f, 0, "125mm_2A46,7.62mm_coax,smoke_discharger")]
        [InlineData(TkbEntityTypes.Truck_Eq240, "1.1.45.7.201.0.0", ReferencePointKind.GroundCentre, 6.67f, 2.40f, 2.88f, 0, "")]
        [InlineData(TkbEntityTypes.Truck_HemttTanker, "1.1.225.7.202.0.0", ReferencePointKind.GroundCentre, 10.17f, 2.44f, 2.91f, 0, "")]
        [InlineData(TkbEntityTypes.Car_GazTigr, "1.1.222.6.200.0.0", ReferencePointKind.GroundCentre, 5.70f, 2.40f, 2.90f, 6, "")]
        [InlineData(TkbEntityTypes.Mrap_Matv, "1.1.225.6.200.0.0", ReferencePointKind.GroundCentre, 6.27f, 2.70f, 2.70f, 7, "")]
        [InlineData(TkbEntityTypes.Mrap_Foxhound, "1.1.224.6.200.0.0", ReferencePointKind.GroundCentre, 5.42f, 2.62f, 2.53f, 6, "")]
        [InlineData(TkbEntityTypes.AirDefence_S400, "1.1.222.28.201.0.0", ReferencePointKind.GroundCentre, 18.18f, 4.22f, 8.78f, 0, "RadarSam_Launcher")]
        [InlineData(TkbEntityTypes.Drone_OrionE, "1.2.222.50.200.0.0", ReferencePointKind.GroundCentre, 8.10f, 13.84f, 2.93f, 0, "")]
        [InlineData(TkbEntityTypes.Drone_Chaklun, "1.2.260.50.203.0.0", ReferencePointKind.GroundCentre, 1.40f, 2.50f, 0.30f, 0, "")]
        [InlineData(TkbEntityTypes.Drone_P1Sun, "1.2.260.50.204.0.0", ReferencePointKind.CentreOfGravity, 0.40f, 0.36f, 0.37f, 0, "FPV_warhead")]
        [InlineData(TkbEntityTypes.Jet_Su75, "1.2.222.1.200.0.0", ReferencePointKind.CentreOfGravity, 17.50f, 11.86f, 4.65f, 0, "GSh-30-1 30mm,R-73 rails,R-77 rails,Flare / chaff dispenser")]
        [InlineData(TkbEntityTypes.Heli_UH1Y, "1.2.225.21.200.0.0", ReferencePointKind.GroundCentre, 16.0f, 14.26f, 5.13f, 12, "Flare / chaff dispenser")]
        [InlineData(TkbEntityTypes.Tiltrotor_V22, "1.2.225.23.200.0.0", ReferencePointKind.GroundCentre, 20.65f, 25.78f, 7.61f, 12, "Flare / chaff dispenser")]
        public void CE13187_TheNewVehiclesAndAircraft_DisBoxSeatsAndWeapons(long type, string dis, ReferencePointKind reference, float length, float width, float height, int seats, string weapons)
        {
            var db = BuildDatabase();
            var t = db.GetByType(type)!;
            Assert.Equal(dis, t.DisType.ToString());
            var g = t.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal(reference, g.ReferencePoint);
            Assert.Equal((length, width, height), (g.Length, g.Width, g.Height));
            Assert.Equal(seats, t.GetDescriptor<CarrierDefDto>()?.Seats.Count ?? 0);
            Assert.Equal(weapons, string.Join(",", (t.GetDescriptor<WeaponSuiteDto>()?.Mounts ?? new()).Select(m => m.WeaponType)));
        }

        /// <summary>⭐ <c>CE-13187</c> — the moving parts and flight: the Puma's turret left of the centre line, the M-ATV's ring at the note's pivot, the flyers fly; no DIS shared.</summary>
        [Fact]
        public void CE13187_TurretsRingsAndFlight()
        {
            var db = BuildDatabase();
            var puma = db.GetByType(TkbEntityTypes.IFV_Puma)!.GetDescriptor<TurretSuiteDto>()!.Turrets[0];
            Assert.Equal((-1.32f, 0.43f, 1.95f), (puma.PivotX, puma.PivotY, puma.PivotZ));
            var ring = Assert.Single(db.GetByType(TkbEntityTypes.Mrap_Matv)!.GetDescriptor<CarrierDefDto>()!.Seats,
                x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station && x.Accepts == MountKinds.Pintle);
            Assert.Equal((-0.60f, 2.30f, TkbEntityTypes.WeaponSystem_RwsMg), (ring.X, MathF.Round(ring.Z, 2), ring.StartWith));
            foreach (long flyer in new[] { TkbEntityTypes.Drone_OrionE, TkbEntityTypes.Drone_Chaklun, TkbEntityTypes.Drone_P1Sun,
                                           TkbEntityTypes.Jet_Su75, TkbEntityTypes.Heli_UH1Y, TkbEntityTypes.Tiltrotor_V22 })
                Assert.NotNull(db.GetByType(flyer)!.GetDescriptor<FlightParamsDto>());
            var all = db.GetAll().Where(t => t.DisType.Value != 0).ToList();
            Assert.Equal(all.Count, all.Select(t => t.DisType.Value).Distinct().Count());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13094</c> (Water_And_Boats W2; unreal-ig's boat note) — the FOUR BOATS as the IG's kits describe them: each a surface platform (DIS 1.3.*,
        /// each its own), locomotion <c>Surface</c> (no ground physics), its hull box from the draft to its top about the water line; the Swift's two .50
        /// stations aimed by seats 1 and 2 (the aft one facing aft, 30°…330°); the CB90's turret mortar; the landing craft's BOW RAMP (a Ramp opening) and
        /// a crew within the passenger buffer; the speedboat neutral with five seats; the IG's Y negated (HROT's Y is left). 🔴 Red-proof: the ramp not added ⇒ red.
        /// </summary>
        [Fact]
        public void CE13094_TheFourBoats_AsTheIgKitsDescribeThem()
        {
            var db = BuildDatabase();
            foreach (long boat in new[] { TkbEntityTypes.Boat_Swift, TkbEntityTypes.Boat_Cb90, TkbEntityTypes.Boat_LandingCraft, TkbEntityTypes.Boat_Speed })
            {
                var t = db.GetByType(boat)!;
                Assert.Equal(((byte)1, (byte)3), (t.DisType.Kind, t.DisType.Domain));
                Assert.Equal(LocomotionClass.Surface, t.GetDescriptor<LocomotionDto>()!.Class);
                Assert.True(t.GetDescriptor<CarrierDefDto>()!.Seats.Count <= Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity);
                // ⭐ part 2 — its hull (speed, rudder, draught): the draught is the body's (the box's bottom below the water line)
                var h = t.GetDescriptor<HullParamsDto>()!;
                var g = t.GetDescriptor<BodyGeometryDto>()!;
                Assert.True(h.MaxSpeedMps > 0f && h.TurnRateDeg > 0f && h.AccelMps2 > 0f);
                Assert.Equal(h.DraughtM, g.Height * 0.5f - g.BodyCentreZ, 2);
            }
            var dis = new[] { TkbEntityTypes.Boat_Swift, TkbEntityTypes.Boat_Cb90, TkbEntityTypes.Boat_LandingCraft, TkbEntityTypes.Boat_Speed }.Select(b => db.GetByType(b)!.DisType).ToList();
            Assert.Equal(4, dis.Distinct().Count());

            var swift = db.GetByType(TkbEntityTypes.Boat_Swift)!;
            var hull = swift.GetDescriptor<BodyGeometryDto>()!;
            Assert.Equal((15.4f, 8.6f), (hull.Length, hull.Height));
            Assert.Equal(-1.25f, hull.BodyCentreZ - hull.Height * 0.5f, 2);   // the box's bottom is the draft below the water line
            var seats = swift.GetDescriptor<CarrierDefDto>()!.Seats;
            var stations = seats.Where(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station).ToList();
            Assert.Equal(2, stations.Count);
            Assert.All(stations, x => Assert.Equal(TkbEntityTypes.WeaponSystem_M2Hmg, x.StartWith));
            Assert.Equal(new[] { 1, 2 }, stations.Select(x => x.OperatedBy).ToArray());
            var aft = stations.Single(x => x.OperatedBy == 2);
            Assert.Equal((180f, 30f, 330f), (aft.FacingDegrees, aft.TraverseMinDeg!.Value, aft.TraverseMaxDeg!.Value));

            var cb90 = db.GetByType(TkbEntityTypes.Boat_Cb90)!;
            Assert.Single(cb90.GetDescriptor<TurretSuiteDto>()!.Turrets);
            Assert.Contains(cb90.GetDescriptor<WeaponSuiteDto>()!.Mounts, m => m.Category == WeaponCategory.Mortar && m.TurretIndex == 0);
            Assert.Equal(-0.38f * -1f, cb90.GetDescriptor<CarrierDefDto>()!.Seats[0].Y, 3);   // the IG's starboard -0.38 ⇒ HROT +0.38 (left)

            var lcm = db.GetByType(TkbEntityTypes.Boat_LandingCraft)!;
            var ramp = Assert.Single(lcm.GetDescriptor<VehicleOpeningsDto>()!.Openings);
            Assert.Equal(OpeningKind.Ramp, ramp.Kind);

            var speed = db.GetByType(TkbEntityTypes.Boat_Speed)!;
            Assert.Equal(5, speed.GetDescriptor<CarrierDefDto>()!.Seats.Count);
            Assert.Equal((byte)84, speed.DisType.Category);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13027</c> (Drone_War §12.1 DW-9, §12.2 slice ①) — the DRONE TEAM POST is ONE static, sided type with a brain: no speed, a 6 × 4 × 2.2 m body that can be
        /// hit (health, armour), a faction, a behaviour profile, its own structure DIS (5.1.0.30.201), and the drone HQ data (<see cref="DroneHqDto"/>: launch point,
        /// repair delay — also its DW-4 "drone crew" role). 🔴 Red-proof: the HQ descriptor not added ⇒ red.
        /// </summary>
        [Fact]
        public void CE13027_TheDroneTeamPost_IsOneStaticSidedBrainedHq()
        {
            var db = BuildDatabase();
            var post = db.GetByType(TkbEntityTypes.Facility_DroneTeamPost)!;
            Assert.Equal("Drone team post", post.Name);
            var hq = post.GetDescriptor<DroneHqDto>();
            Assert.NotNull(hq);
            Assert.True(hq!.LaunchForwardM > 0f && hq.RepairSeconds > 0f);
            Assert.NotNull(post.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BehaviorProfileDto>());
            Assert.Equal((byte)5, post.DisType.Kind);
            Assert.Equal((byte)30, post.DisType.Category);
            Assert.Null(db.GetByType(TkbEntityTypes.Ew_DroneJammer)!.GetDescriptor<DroneHqDto>());   // a jammer is EW, not a drone HQ
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13024</c> (Drone_War §9.3 DW-6) — the three drone KINDS differ (they were one airframe: 0.35 m, 30 m/s, a 1 500 m day camera, heard 300 m): the FPV
        /// small and fast with a high whine; the recon slow and high, heard least, a ~3 km zoom; the bomber big and slow, a low hum, the only THERMAL camera (~1 000 m, 2 K).
        /// 🔴 Red-proof: the bomber's thermal camera not set ⇒ red.
        /// </summary>
        [Fact]
        public void CE13024_TheDroneKinds_DifferInSizeSpeedHeightSoundAndCamera()
        {
            var db = BuildDatabase();
            (float Size, float Speed, float Cruise, float Heard, SoundBand Band, float Day, float Thermal) K(long type)
            {
                var t = db.GetByType(type)!;
                var f = t.GetDescriptor<FlightParamsDto>()!;
                var a = t.GetDescriptor<SignaturesDto>()!.Acoustic!;
                var c = t.GetDescriptor<SensorCapabilitiesDto>()!;
                float thermal = 0f;
                if (c.Sensors != null) foreach (var e in c.Sensors) if (e.Kind == Fdp.Toolkit.Perception.Components.SensorModality.Thermal) thermal = e.Thermal!.Range;
                return (t.GetDescriptor<BodyGeometryDto>()!.Length, f.MaxSpeedMps, f.HoverHeightM, a.MovingAudibleRange, a.MovingBand, c.VisionRange, thermal);
            }
            var fpv = K(TkbEntityTypes.Drone_Fpv); var recon = K(TkbEntityTypes.Drone_Recon); var bomber = K(TkbEntityTypes.Drone_Bomber);
            Assert.True(fpv.Size < recon.Size && recon.Size < bomber.Size);                 // 0.25 · 0.35 · 1.2 m
            Assert.True(fpv.Speed > recon.Speed && recon.Speed > bomber.Speed);              // 40 · 20 · 15 m/s
            Assert.True(recon.Cruise >= 100f && bomber.Cruise >= 30f && bomber.Cruise <= 100f && fpv.Cruise < bomber.Cruise);
            Assert.True(recon.Heard < fpv.Heard && fpv.Heard < bomber.Heard);               // 100 · 400 · 500 m
            Assert.Equal((SoundBand.High, SoundBand.Low), (fpv.Band, bomber.Band));          // a whine, a hum
            Assert.Equal(3000f, recon.Day);
            Assert.Equal((0f, 0f, 1000f), (fpv.Thermal, recon.Thermal, bomber.Thermal));     // only the bomber sees heat
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13067</c> (Combat_Ugv §8 UG-1 / UG-2 / UG-12, R-4421) — the two ROBOTS: 129 / 130 on one tracked 1.5 × 1.0 × 0.8 m body, ~11.5 km/h, a brain, DIS land 50 · 200 /
        /// 201 (class GunUgv / KamikazeUgv); the gun robot's ring holds the 7.62 MG (627: ~700 rounds, ~800 m, −10…+75°) that OPERATES ITSELF from the start (RemoteOperated), the
        /// kamikaze robot's cargo station an explosive charge. 🔴 Red-proof: the gun robot's station without <c>OperatesItself</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE13067_TheTwoRobots_OneBody_TheGunOperatesItself_TheKamikazeCarriesACharge()
        {
            var db = BuildDatabase();
            Assert.Equal((129L, 130L, 627L), (TkbEntityTypes.Ugv_Gun, TkbEntityTypes.Ugv_Kamikaze, TkbEntityTypes.WeaponSystem_UgvMg));   // permanent wire values
            foreach (var (type, sub, cls) in new[] { (TkbEntityTypes.Ugv_Gun, (byte)200, "GunUgv"), (TkbEntityTypes.Ugv_Kamikaze, (byte)201, "KamikazeUgv") })
            {
                var t = db.GetByType(type)!;
                Assert.Equal((1, 1, 50, sub), ((int)t.DisType.Kind, (int)t.DisType.Domain, (int)t.DisType.Category, t.DisType.Subcategory));
                Assert.Equal(cls, Hrot.Core.Tkb.EntityClassTable.Default.MostSpecific(t.DisType)!.Name);
                var body = t.GetDescriptor<VehicleParametersDto>()!;
                Assert.Equal((1.5f, 1.0f), (body.Length, body.Width));
                Assert.InRange(body.MaxSpeedFwd * 3.6f, 10f, 12f);
                Assert.NotNull(t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BehaviorProfileDto>());
                Assert.True(t.GetDescriptor<Fdp.Toolkit.Motion.BatteryDto>()!.EnduranceSeconds > 3600f);   // ⭐ CE-13068 (UG-4) — its battery
                Assert.True(t.GetDescriptor<RemoteLinkDto>()!.RangeM > 0f);                                 // ⭐ CE-13068 — driven by radio, the drone's link
            }
            var ring = Assert.Single(db.GetByType(TkbEntityTypes.Ugv_Gun)!.GetDescriptor<CarrierDefDto>()!.Seats);
            Assert.Equal((TkbEntityTypes.WeaponSystem_UgvMg, true, Hrot.Map.Definitions.Behavior.BehaviorNames.RemoteOperated), (ring.StartWith, ring.OperatesItself, ring.StartTask));
            var cargo = Assert.Single(db.GetByType(TkbEntityTypes.Ugv_Kamikaze)!.GetDescriptor<CarrierDefDto>()!.Seats);
            Assert.Equal((TkbEntityTypes.WeaponSystem_ExplosiveCharge, MountKinds.Cargo), (cargo.StartWith, cargo.Accepts));
            var mg = db.GetByType(TkbEntityTypes.WeaponSystem_UgvMg)!.GetDescriptor<WeaponSuiteDto>()!.Mounts.Single();
            Assert.Equal((700, 800f), (mg.InitialAmmunition, mg.Range));
        }

        /// <summary>
        /// ⭐ <c>CE-13044</c> (Trench_Fighting §6 TF-6) — the HAND JAMMER is device 652: a carried device with a 150 m bubble that starts SILENT; the vehicle jammer (113) keeps
        /// its 400 m and starts on. 🔴 Red-proof: <c>StartsOn</c> left at its default ⇒ red.
        /// </summary>
        [Fact]
        public void CE13044_TheHandJammer_IsASilentCarriedDevice_TheVehicleJammerStartsOn()
        {
            var db = BuildDatabase();
            Assert.Equal(652L, TkbEntityTypes.Device_HandJammer);   // a permanent wire value
            var hand = db.GetByType(TkbEntityTypes.Device_HandJammer)!;
            Assert.NotNull(hand.GetDescriptor<DeviceDefDto>());
            Assert.Equal((150f, false), (hand.GetDescriptor<JammerDto>()!.RadiusM, hand.GetDescriptor<JammerDto>()!.StartsOn));
            var vehicle = db.GetByType(TkbEntityTypes.Ew_DroneJammer)!.GetDescriptor<JammerDto>()!;
            Assert.Equal((400f, true), (vehicle.RadiusM, vehicle.StartsOn));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13090</c> (Drone_War §14.11 DW-31) — the two LAUNCH PLATFORMS: the drone-launcher HMMWV (128, a crewed HMMWV with a brain) and the drone-carrier Black
        /// Hawk (414, it FLIES), each a drone HQ with a stock of FPVs (6 / 4) and the AUTONOMOUS control model (no seats, the mission goes on, onboard recognition); the
        /// post stays piloted. 🔴 Red-proof: the launcher's control model not added ⇒ it reads the post's default (Piloted) ⇒ red.
        /// </summary>
        [Fact]
        public void CE13090_TheLaunchPlatforms_AreAutonomousDroneHqsWithAStock()
        {
            var db = BuildDatabase();
            Assert.Equal((128L, 414L), (TkbEntityTypes.Truck_DroneLauncher, TkbEntityTypes.Heli_UH60_DroneCarrier));   // permanent wire values
            foreach (var (type, fpvs) in new[] { (TkbEntityTypes.Truck_DroneLauncher, 6), (TkbEntityTypes.Heli_UH60_DroneCarrier, 4) })
            {
                var t = db.GetByType(type)!;
                Assert.NotNull(t.GetDescriptor<DroneHqDto>());
                var c = t.GetDescriptor<DroneControlDto>()!;
                Assert.Equal((DroneControlMode.Autonomous, 0, DroneLinkLossPolicy.Continue, DroneRecognition.Onboard), (c.Mode, c.Seats, c.OnLinkLost, c.Recognition));
                var stock = t.GetDescriptor<DroneStockDto>()!;
                Assert.Equal((TkbEntityTypes.Drone_Fpv, fpvs), (stock.Entries.Single().Type, stock.Entries.Single().Count));
                Assert.NotNull(t.GetDescriptor<Fdp.Toolkit.Tkb.Domain.BehaviorProfileDto>());   // a brain: it takes orders
                Assert.Equal((byte)201, t.DisType.Extra);
            }
            Assert.NotNull(db.GetByType(TkbEntityTypes.Heli_UH60_DroneCarrier)!.GetDescriptor<FlightParamsDto>());   // it flies
            Assert.Equal(DroneControlMode.Piloted, db.GetByType(TkbEntityTypes.Facility_DroneTeamPost)!.GetDescriptor<DroneControlDto>()!.Mode);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-2, RS-1 / RS-3 / RV-2 / RV-15 / RV-17; docs/designs/air-attack/DESIGN_Radar_SAM.md §2a) — the radar SAM vehicle as
        /// the ids note fixed it: type 114, DIS 1.1.Russia.28.1, the class <c>AirDefenceVehicle</c> (the key ui maps to a 3-D family); ONE weapon
        /// — four ready missiles on turret 0, a salvo of two 2 s apart, no reload — whose round is the radar SAM missile (6050: radar seeker,
        /// 60° cone, 800 m/s, 18 s, 0.5 km minimum, chaff rejection 0.9, a proximity-fused library warhead, a placeholder look); the launcher
        /// elevates 0–85°; the sight is the mast's and the sensor list carries eyes, ears AND the 8 km radar.
        /// </summary>
        [Fact]
        public void CE4617_TheRadarSamVehicle_IsType114_DisClassLauncherSalvoAndRadar_AndItsMissileIs6050()
        {
            var db = BuildDatabase();
            Assert.Equal(114L, TkbEntityTypes.AirDefence_RadarSam);   // a permanent wire value
            var sam = db.GetByType(TkbEntityTypes.AirDefence_RadarSam)!;
            Assert.Equal((1, 1, NedTkbCatalog.Russia, 28, (int)DisCodes.Hrot.RadarSamSub), ((int)sam.DisType.Kind, (int)sam.DisType.Domain, sam.DisType.Country, (int)sam.DisType.Category, (int)sam.DisType.Subcategory));
            Assert.Equal("AirDefenceVehicle", Hrot.Core.Tkb.EntityClassTable.Default.MostSpecific(sam.DisType)!.Name);

            var mount = Assert.Single(sam.GetDescriptor<WeaponSuiteDto>()!.Mounts);
            Assert.Equal((WeaponCategory.Sam, 0, 4, 2, 2f), (mount.Category, mount.TurretIndex, mount.InitialAmmunition, mount.RoundsInFlight, mount.SalvoIntervalS));
            Assert.Equal(0, mount.MagazineSize);   // no reload
            Assert.Equal(TkbEntityTypes.Munition_RadarSamMissile, unchecked((long)mount.AmmoGuid));
            var turret = Assert.Single(sam.GetDescriptor<TurretSuiteDto>()!.Turrets);
            Assert.Equal((0f, 85f), (turret.ElevationMinDeg, turret.ElevationMaxDeg));

            var sensors = sam.GetDescriptor<SensorCapabilitiesDto>()!;
            Assert.Equal(NedTkbCatalog.RadarSamMastM, sensors.EyeHeightStanding);
            var radar = Assert.Single(sensors.Sensors, e => e.Kind == Fdp.Toolkit.Perception.Components.SensorModality.Radar);
            Assert.Equal(8000f, radar.Radar!.Range);
            Assert.Contains(sensors.Sensors, e => e.Kind == Fdp.Toolkit.Perception.Components.SensorModality.Visual);

            Assert.Equal(6050L, TkbEntityTypes.Munition_RadarSamMissile);   // ⚠ the note's 6047 is the 60 mm smoke (CE-7025)
            var rounds = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(rounds);
            var missileType = rounds.GetByType(TkbEntityTypes.Munition_RadarSamMissile)!;
            Assert.Equal("2.1.222.1.200.0.0", missileType.DisType.ToString());   // anti-air, guided; HROT 200 = the generic radar SAM's missile (R-1067)
            var m = missileType.GetDescriptor<MissileDto>()!;
            Assert.Equal((GuidanceKind.Radar, 800f, 18f, 500f, TargetDomain.Air, 60f, 0.9f),
                         (m.Guidance, m.SpeedMps, m.MaxFlightSeconds, m.MinRangeM, m.TargetDomain, m.SeekerConeDeg, m.ChaffRejection));
            var w = missileType.GetDescriptor<WarheadDto>()!;
            Assert.Equal(FuzeKind.Proximity, w.Fuze);
            Assert.True(w.HasAreaEffect, "the library's fragmentation warhead");
            Assert.NotNull(missileType.GetDescriptor<MunitionVisualDto>());   // the placeholder look ui tunes
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> MC-1 (docs/designs/vehicle-tactics/DESIGN_Motorcycle.md §2a — the ids fixed for BOTH lanes) — the MOTORCYCLE is type 115,
        /// DIS 1.1.*.80.1, class <c>"Motorcycle"</c> (ui's 3-D family key); seat 0 the rider (Driver), seat 1 the pillion with a firing arc that
        /// wraps through the rear (30°…330°), both exposed; the two rider seats are followed by the cargo
        /// PANNIER (<c>CE-4621</c> IM-2, R-3088: a stowed, concealed cargo station, so a parked bomb's charge can ride the bike); its OWN off-road factors (open 0.6 · scrub 0.45 · forest 0.3); SUMO drives it as a
        /// <c>motorcycle</c> with weight 0 (registered, never spawned by SUMO).
        /// </summary>
        [Fact]
        public void CE4621_TheMotorcycle_IsType115_Dis80_ClassMotorcycle_RiderAndAFiringPillion_ItsOwnOffRoadFactors_AndASumoMotorcycle()
        {
            var db = BuildDatabase();
            Assert.Equal(115L, TkbEntityTypes.Motorcycle);   // a permanent wire value
            var bike = db.GetByType(TkbEntityTypes.Motorcycle)!;
            Assert.Equal((1, 1, 80, 0), ((int)bike.DisType.Kind, (int)bike.DisType.Domain, (int)bike.DisType.Category, (int)bike.DisType.Subcategory));
            Assert.Equal("Motorcycle", Hrot.Core.Tkb.EntityClassTable.Default.MostSpecific(bike.DisType)!.Name);

            var seats = bike.GetDescriptor<CarrierDefDto>()!.Seats;
            Assert.Equal(3, seats.Count);
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Station, MountKinds.Cargo, true, true, false),
                         (seats[2].Role, seats[2].Accepts, seats[2].Stowed, seats[2].Concealed, seats[2].Exposed == true));   // the pannier
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Driver, true, true), (seats[0].Role, seats[0].Exposed == true, seats[0].FiresStoppedOnly));
            Assert.Equal((Fdp.Toolkit.Behavior.Components.SeatRole.Passenger, true, 30f, 330f),
                         (seats[1].Role, seats[1].Exposed == true, seats[1].TraverseMinDeg, seats[1].TraverseMaxDeg));

            var p = bike.GetDescriptor<VehicleParametersDto>()!;
            Assert.Equal((28f, 0.6f, 0.45f, 0.3f), (p.MaxSpeedFwd, p.OffRoadOpen, p.OffRoadScrub, p.OffRoadForest));
            var traffic = bike.GetDescriptor<Fdp.Toolkit.Traffic.TrafficVehicleDto>()!;
            Assert.Equal(("motorcycle", 0f), (traffic.VClass, traffic.Weight));

            // ⭐ every OTHER type is unchanged: none authors an off-road factor (0 = 1.0)
            foreach (var t in db.GetAll())
                if (t.TkbType != TkbEntityTypes.Motorcycle && t.GetDescriptor<VehicleParametersDto>() is { } other)
                    Assert.True(other.OffRoadOpen == 0f && other.OffRoadScrub == 0f && other.OffRoadForest == 0f, $"{t.Name} authors an off-road factor");
        }

        /// <summary>⭐ <c>CE-7021</c> (City Battle §11 C-1a) — the INFANTRY COMPANY: a land unit of the infantry arm at company echelon whose roster
        /// is three platoon commanders, a brain with NO standing orders (lane default R-7000: its work is its task).</summary>
        [Fact]
        public void CE7021_TheInfantryCompany_IsThreePlatoons()
        {
            var db = BuildDatabase();
            var company = db.GetByType(TkbEntityTypes.Unit_InfantryCompany)!;
            var platoon = db.GetByType(TkbEntityTypes.Unit_InfantryPlatoon)!;
            var roster = Assert.Single(company.GetDescriptor<TkbCompositionDef>()!.Subordinates);
            Assert.Equal((TkbEntityTypes.Unit_InfantryPlatoon, 3), (roster.TkbType, roster.Count));
            Assert.Equal("Company", company.GetDescriptor<TkbCompositionDef>()!.Echelon);
            Assert.Equal((platoon.DisType.Kind, platoon.DisType.Domain, platoon.DisType.Country, platoon.DisType.Category),
                         (company.DisType.Kind, company.DisType.Domain, company.DisType.Country, company.DisType.Category));
            Assert.NotEqual(platoon.DisType.Subcategory, company.DisType.Subcategory);
            var brain = company.GetDescriptor<BehaviorProfileDto>();
            Assert.NotNull(brain);
            Assert.True(string.IsNullOrEmpty(brain!.DefaultSop));
        }

        /// <summary>
        /// ⭐ R-2019 D-M2 (AE3; DESIGN_Armour_Hit_Model §7.5) — every catalogued VEHICLE that declares a combat platform STATES its blast
        /// susceptibility (none left to the side-armour fallback): the soft skins take it all, the MBTs nothing, the light armour between.
        /// A type with no platform record (the transport aircraft) takes it all by the rule (<c>ArmorModel.BlastSusceptibility</c>); ⭐ BR-15 the
        /// HMMWV now states its own.
        /// </summary>
        [Fact]
        public void AE3_EveryVehicle_StatesItsBlastSusceptibility()
        {
            var db = HrotEnvironment.CreateTkb();
            int vehicles = 0;
            foreach (var t in db.GetAll())
            {
                if (t.DisType.Kind != 1 || t.GetDescriptor<CombatPlatformDefDto>() is not { } p) continue;
                vehicles++;
                Assert.InRange(p.BlastSusceptibility, 0f, 1f);   // stated, not the −1 fallback
            }
            Assert.True(vehicles >= 15, $"only {vehicles} platform types with a combat record");
            float S(long type) => db.GetByType(type)!.GetDescriptor<CombatPlatformDefDto>()!.BlastSusceptibility;
            Assert.Equal(1f, S(TkbEntityTypes.Pickup_Toyota));
            Assert.Equal(1f, S(TkbEntityTypes.Technical_Hmg));
            Assert.Equal(0f, S(TkbEntityTypes.Tank_M1Abrams));
            Assert.Equal(0f, S(TkbEntityTypes.Tank_T72));
            Assert.Equal(0.1f, S(TkbEntityTypes.IFV_Bradley));
            Assert.Equal(0.25f, S(TkbEntityTypes.Sph_M109));
            Assert.Equal(0.3f, S(TkbEntityTypes.Urban_MilitaryApc));
            Assert.Equal(0.8f, S(TkbEntityTypes.Heli_AH64));
            Assert.Equal(0.9f, S(TkbEntityTypes.Truck_HMMWV));   // ⭐ BR-15
            Assert.Equal(-1f, new CombatPlatformDefDto().BlastSusceptibility);   // a TKB file that states none falls back to the side armour
        }

        /// <summary>
        /// ⭐⭐ BR-14 (Urban Battle §4 ②; DESIGN_Thermal_And_Acoustic_Sensing §6 B) — every weapon system that FIRES carries its own report (its
        /// round names the weapon as the shooter, WS-3, so a host's or a man's own firing range never sounds for it): the tubes and guns at a
        /// doctrinal range, HeavyWeapon, each heavier tube louder and a howitzer more than any mortar; the hand weapons as small arms; the
        /// charge (it never fires) none. The SP howitzer's gun is its hull's mount, so the hull carries the report — and its tracks.
        /// </summary>
        [Fact]
        public void BR14_EveryWeaponThatFires_CarriesItsReport_AndTheTubesAreHeardFar()
        {
            var db = HrotEnvironment.CreateTkb();
            AcousticSignatureDto? A(long t) => db.GetByType(t)!.GetDescriptor<SignaturesDto>()?.Acoustic;
            foreach (var t in db.GetAll().Where(t => t.GetDescriptor<WeaponSystemDto>() is { Charge: false }))
            {
                var a = A(t.TkbType);
                Assert.True(a is { FiringAudibleRange: > 0f } && a.FiringClass != SoundSourceClass.Unknown, $"{t.Name} fires unheard");
                // ⭐ CE-3283 / CE-3285 (Q95 A, B3) — and a trained ear can tell its family; its shot has a band
                Assert.True(a!.Family != SoundFamily.Untold, $"{t.Name} has no sound family");
                Assert.True(a.FiringBand != SoundBand.Unset, $"{t.Name}'s shot has no band");
            }
            Assert.Null(A(TkbEntityTypes.WeaponSystem_ExplosiveCharge));
            // ⭐ CE-2628 — but its MUNITION bursts audibly: a charge's carrier states no burst, so the round carries its own (Living City SD-2)
            Assert.True(A(TkbEntityTypes.Munition_ExplosiveCharge) is { DetonationAudibleRange: > 0f, DetonationClass: SoundSourceClass.Explosion }, "a charge bursts unheard");
            Assert.True(A(TkbEntityTypes.Munition_SeaDroneCharge)!.DetonationAudibleRange > A(TkbEntityTypes.Munition_ExplosiveCharge)!.DetonationAudibleRange);
            Assert.Equal(SoundFamily.Mortar, A(TkbEntityTypes.WeaponSystem_Mortar81)!.Family);
            Assert.Equal(SoundFamily.Gun, A(TkbEntityTypes.WeaponSystem_Howitzer105)!.Family);
            Assert.Equal(SoundFamily.Gun, A(TkbEntityTypes.Sph_M109)!.Family);
            Assert.Equal(SoundFamily.AaGun, A(TkbEntityTypes.WeaponSystem_Zu23)!.Family);        // ⭐ Q95: a ZU-23 is not read as a heavy MG
            Assert.Equal(SoundFamily.HeavyMg, A(TkbEntityTypes.WeaponSystem_M2Hmg)!.Family);
            Assert.Equal(SoundFamily.Launcher, A(TkbEntityTypes.WeaponSystem_Javelin)!.Family);
            Assert.Equal(SoundFamily.Rifle, A(TkbEntityTypes.WeaponSystem_PickUpRifle)!.Family);
            Assert.Equal(SoundBand.Low, A(TkbEntityTypes.WeaponSystem_Mortar81)!.FiringBand);

            float R(long t) => A(t)!.FiringAudibleRange;
            // ⭐ CE-3284 (Q95 B1) — the real carries, each inside its sourced band (Sensing §8.5)
            Assert.InRange(R(TkbEntityTypes.WeaponSystem_Mortar60), 4000f, 5000f);                 // 1B19: mortars ≤ 81 mm 4–5 km
            Assert.InRange(R(TkbEntityTypes.WeaponSystem_Mortar81), 4000f, 5000f);
            Assert.InRange(R(TkbEntityTypes.WeaponSystem_Mortar120), 6000f, 8000f);                // ≤ 120 mm 6–8 km
            Assert.InRange(R(TkbEntityTypes.WeaponSystem_Howitzer105), 12000f, 15000f);            // ≤ 105 mm 12–15 km
            Assert.InRange(R(TkbEntityTypes.Sph_M109), 15000f, 20000f);                            // the handoff's 155 mm 15–20 km
            Assert.True(R(TkbEntityTypes.WeaponSystem_Mortar81) > R(TkbEntityTypes.WeaponSystem_Mortar60));
            Assert.True(R(TkbEntityTypes.WeaponSystem_Mortar120) > R(TkbEntityTypes.WeaponSystem_Mortar81));
            Assert.True(R(TkbEntityTypes.WeaponSystem_Howitzer105) > R(TkbEntityTypes.WeaponSystem_Mortar120));   // "a howitzer more"
            Assert.True(R(TkbEntityTypes.Sph_M109) > R(TkbEntityTypes.WeaponSystem_Howitzer105));
            foreach (var t in new[] { TkbEntityTypes.WeaponSystem_Mortar60, TkbEntityTypes.WeaponSystem_Mortar81, TkbEntityTypes.WeaponSystem_Mortar120,
                                      TkbEntityTypes.WeaponSystem_Howitzer105, TkbEntityTypes.Sph_M109 })
                Assert.Equal(SoundSourceClass.HeavyWeapon, A(t)!.FiringClass);
            Assert.Equal(SoundSourceClass.TrackedEngine, A(TkbEntityTypes.Sph_M109)!.MovingClass);
            Assert.Equal(SoundSourceClass.SmallArms, A(TkbEntityTypes.WeaponSystem_PickUpRifle)!.FiringClass);

            // ⭐ CE-3278 — a weapon whose round BURSTS states its burst's carry (the burst is stamped on the shooter); a ball / AP round none
            foreach (var t in new[] { TkbEntityTypes.WeaponSystem_Mortar60, TkbEntityTypes.WeaponSystem_Mortar81, TkbEntityTypes.WeaponSystem_Mortar120,
                                      TkbEntityTypes.WeaponSystem_Howitzer105, TkbEntityTypes.Sph_M109, TkbEntityTypes.WeaponSystem_Javelin,
                                      TkbEntityTypes.WeaponSystem_KornetTripod, TkbEntityTypes.WeaponSystem_Zu23 })
                Assert.True(A(t)!.DetonationAudibleRange > 0f, $"{db.GetByType(t)!.Name}'s burst is unheard");
            Assert.Equal(R(TkbEntityTypes.WeaponSystem_Mortar81), A(TkbEntityTypes.WeaponSystem_Mortar81)!.DetonationAudibleRange);
            Assert.Equal(0f, A(TkbEntityTypes.WeaponSystem_M2Hmg)!.DetonationAudibleRange);
        }

        /// <summary>⭐ <c>CE-5100</c> — the coastal lookout sees to 20 km from 4 m and has no ears (a sound would betray a boat past the horizon).
        /// 🔴 Red-proof: <c>OpticsOnly</c> dropped from its definition ⇒ a 30 km hearing range.</summary>
        [Fact]
        public void CE5100_TheCoastalLookout_SeesFar_AndHearsNothing()
        {
            var t = HrotEnvironment.CreateTkb().GetByType(TkbEntityTypes.Post_CoastalLookout)!;
            var sensing = t.GetDescriptor<SensorCapabilitiesDto>()!;
            Assert.Equal((20000f, 0f, 4f), (sensing.VisionRange, sensing.HearingRange, sensing.EyeHeightStanding));
            Assert.Equal(new[] { Fdp.Toolkit.Perception.Components.SensorModality.Visual, Fdp.Toolkit.Perception.Components.SensorModality.Thermal },
                         sensing.Sensors!.Select(s => s.Kind).ToArray());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3281</c> (user-approved `2026-10-20`; DESIGN_Thermal_And_Acoustic_Sensing §8.6) — NO BUILT-IN TYPE MOVES OR FIRES UNHEARD:
        /// every platform or person in the catalogue every host builds (a weapon system has BR-14's rail; a composite unit has no body) is heard
        /// when it moves; one with a weapon (not a flare dispenser) when it fires; one that drops bombs when they burst (the burst is stamped
        /// on its shooter, CE-3278). 🔴 Red before: the M1, T-72, Bradley, HMMWV, every aircraft and every BDC person were silent to AI ears.
        /// </summary>
        [Fact]
        public void CE3281_EveryBuiltInTypeThatMovesOrFires_IsHeard()
        {
            var db = HrotEnvironment.CreateTkb();
            var silent = new System.Collections.Generic.List<string>();
            int bodies = 0;
            foreach (var t in db.GetAll())
            {
                if (t.DisType.Kind is not (1 or 3) || t.GetDescriptor<WeaponSystemDto>() != null || t.GetDescriptor<TkbCompositionDef>() != null) continue;
                // ⏳ SUMO background traffic: whether hundreds of cars are sound sources is the traffic programme's call (§8.6, asked) · a static
                //   obstacle never moves
                if ((long)t.TkbType is TkbEntityTypes.TrafficCar or TkbEntityTypes.Obstacle_Car or TkbEntityTypes.Post_CoastalLookout) continue;   // ⭐ CE-5100 — a fixed mast never moves and has no weapon
                bodies++;
                var a = t.GetDescriptor<SignaturesDto>()?.Acoustic;
                if (a is not { MovingAudibleRange: > 0f } || a.MovingClass == SoundSourceClass.Unknown) silent.Add($"{t.Name} ({t.TkbType}) moves unheard");
                // a mount that is not a weapon (a flare dispenser) or makes no report: the HANDS (a throw, CE-3248 — a Grenade mount with no round)
                var mounts = t.GetDescriptor<WeaponSuiteDto>()?.Mounts
                    .Where(m => m.Category != WeaponCategory.Countermeasure && !(m.Category == WeaponCategory.Grenade && m.AmmoGuid == 0))
                    // ⭐ CE-3481 — a SILENT munition makes no report and no burst by design (BW-9 / R-3100; a user ruling:
                    //   docs/designs/weapons/DESIGN_Bows_And_Crossbows.md) — arrows, bolts, the thrown hatchet. Only those are exempt.
                    .Where(m => !Fdp.Toolkit.Combat.Munitions.IsSilent(db, unchecked((long)m.AmmoGuid))).ToList();
                // a SHOT is a report; a thrown grenade, a dropped bomb or a warhead (the FPV drone IS its round) is heard when it bursts
                bool Shot(WeaponMountDto m) => m.Category is not (WeaponCategory.Grenade or WeaponCategory.Bomb or WeaponCategory.Unknown);
                if (mounts?.Any(Shot) == true && (a is not { FiringAudibleRange: > 0f } || a.FiringClass == SoundSourceClass.Unknown))
                    silent.Add($"{t.Name} ({t.TkbType}) fires unheard: {string.Join(", ", mounts.Select(m => $"{m.Category}/ammo {m.AmmoGuid}"))}");
                // ⭐ CE-3481 — a KINETIC warhead is a direct hit with nothing to burst (CE-3247: the thrown blades), so no
                //   DetonationAudibleRange is correct for it, not a gap. Keyed on the warhead, so a later kinetic throwable inherits it.
                bool Kinetic(WeaponMountDto m) => db.TryGetByType(unchecked((long)m.AmmoGuid), out var ammo)
                    && ammo?.GetDescriptor<WarheadDto>() is { Kind: WarheadKind.Kinetic };
                if (mounts?.Any(m => !Shot(m) && !Kinetic(m)) == true && a is not { DetonationAudibleRange: > 0f } && a is not { FiringAudibleRange: > 0f })
                    silent.Add($"{t.Name} ({t.TkbType}) bursts unheard: {string.Join(", ", mounts.Select(m => $"{m.Category}/ammo {m.AmmoGuid}"))}");
                if (mounts?.Any(m => m.Category == WeaponCategory.Bomb) == true && a is not { DetonationAudibleRange: > 0f })
                    silent.Add($"{t.Name} ({t.TkbType}) bombs burst unheard");
            }
            Assert.True(bodies >= 20, $"only {bodies} bodies checked");
            Assert.True(silent.Count == 0, string.Join("\n", silent));

            // the figures (§8.6): a tank gun inside the 1B19 gun band, louder than any mortar; aircraft heard further than any ground engine
            AcousticSignatureDto A(long type) => db.GetByType(type)!.GetDescriptor<SignaturesDto>()!.Acoustic!;
            Assert.InRange(A(TkbEntityTypes.Tank_M1Abrams).FiringAudibleRange, 12000f, 15000f);
            Assert.Equal(SoundFamily.Gun, A(TkbEntityTypes.Tank_T72).Family);
            Assert.Equal(SoundSourceClass.TrackedEngine, A(TkbEntityTypes.IFV_Bradley).MovingClass);
            Assert.Equal(SoundSourceClass.Rotor, A(TkbEntityTypes.Heli_AH64).MovingClass);
            Assert.True(A(TkbEntityTypes.Jet_F16).MovingAudibleRange > A(TkbEntityTypes.Heli_UH60).MovingAudibleRange);
            Assert.True(A(TkbEntityTypes.Jet_AttackA10).DetonationAudibleRange >= 10000f);   // its Mk-82s
            Assert.Equal(SoundFamily.Rifle, A(TkbEntityTypes.Infantry_Rifleman).Family);
            Assert.True(A(TkbEntityTypes.Infantry_AutomaticRifleman).FiringAudibleRange > A(TkbEntityTypes.Infantry_Sniper).FiringAudibleRange);   // an LMG louder than a rifle
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3277</c> — the catalogue's INTEGRITY: every type a seat preset (<c>SeatDto.StartWith</c>), a composite's slot
        /// (<c>TkbCompositionDef</c>) or a child blueprint names EXISTS in the catalogue every host builds. 🔴 Red before: the squad's leader
        /// slot and the M109's commander seat named <c>Infantry_Officer</c> (201), which had no template — both spawned nothing.
        /// </summary>
        [Fact]
        public void CE3277_EveryTypeAPresetOrASlotNames_Exists()
        {
            var db = HrotEnvironment.CreateTkb();
            var missing = new System.Collections.Generic.List<string>();
            void Check(Fdp.Interfaces.TkbTemplate owner, long named, string where)
            {
                if (named != 0 && !db.TryGetByType(named, out _)) missing.Add($"{owner.Name} ({owner.TkbType}) {where} names {named}");
            }
            int checkedRefs = 0;
            foreach (var t in db.GetAll())
            {
                if (t.GetDescriptor<CarrierDefDto>() is { } carrier)
                    for (int i = 0; i < carrier.Seats.Count; i++) { Check(t, carrier.Seats[i].StartWith, $"seat {i}"); if (carrier.Seats[i].StartWith != 0) checkedRefs++; }
                if (t.GetDescriptor<TkbCompositionDef>() is { } comp)
                    foreach (var slot in comp.Subordinates) { Check(t, slot.TkbType, $"slot {slot.Designation}"); checkedRefs++; }
                foreach (var child in t.ChildBlueprints) { Check(t, child.ChildTkbType, $"child {child.InstanceId}"); checkedRefs++; }
            }
            Assert.True(checkedRefs >= 20, $"only {checkedRefs} references checked");
            Assert.Empty(missing);
        }

        /// <summary>⭐ <c>CE-3277</c> — the officer (201) is the rifleman's man with binoculars in his pocket.</summary>
        [Fact]
        public void CE3277_TheOfficer_IsARiflemanWithBinoculars()
        {
            var db = HrotEnvironment.CreateTkb();
            var officer = db.GetByType(TkbEntityTypes.Infantry_Officer);
            Assert.NotNull(officer);
            Assert.Equal(3, officer!.DisType.Kind);
            Assert.True(officer.GetDescriptor<PocketItemsDto>() is { Binoculars: true });
            Assert.Null(db.GetByType(TkbEntityTypes.Infantry_Rifleman)!.GetDescriptor<PocketItemsDto>());   // the rifleman carries none
            Assert.Equal(db.GetByType(TkbEntityTypes.Infantry_Rifleman)!.GetDescriptor<VehicleParametersDto>(),
                         officer.GetDescriptor<VehicleParametersDto>());                                      // the same body
        }

        /// <summary>
        /// ⭐ <c>CE-1208</c> (R-265 A, missed in this catalogue) — every BDC PERSON's top speed is a sprint (6 m/s, 2.5 m/s²), as the urban
        /// soldiers' and the pedestrian preset's: the operator's Shift runs at it, the AI's moves ask their own speed under it. 🔴 Red before:
        /// 2.5 m/s "walking", so the run was a walk.
        /// </summary>
        [Fact]
        public void CE1208_EveryBdcPerson_RunsAtASprint()
        {
            var db = HrotEnvironment.CreateTkb();
            int people = 0;
            foreach (var t in db.GetAll())
            {
                if (t.DisType.Kind != 3 || t.GetDescriptor<VehicleParametersDto>() is not { } v || t.TkbType >= 1000) continue;   // BDC lifeforms
                if (v.VehicleClass != CarKinem.Core.VehicleClass.Pedestrian) continue;   // ⭐ CE-4623 — a PERSON is a pedestrian; an animal (Kind 3 too) is not
                people++;
                Assert.True(v.MaxSpeedFwd >= 5f, $"{t.Name} runs at {v.MaxSpeedFwd} m/s");
            }
            Assert.True(people >= 5, $"only {people} BDC people");
            var rifleman = db.GetByType(TkbEntityTypes.Infantry_Rifleman)!.GetDescriptor<VehicleParametersDto>()!;
            Assert.Equal((6f, 2.5f), (rifleman.MaxSpeedFwd, rifleman.MaxAccel));
        }

        /// <summary>
        /// ⭐⭐ BR-15 (Urban Battle §4 ⑧) — the HMMWV can be hit and killed: it declares a light platform; the urban soldier's rifle round
        /// (the ONE hit rule, <c>ArmorModel.HitDamage</c>) does armour-SCALED damage on its side — some, not all; the insurgent's RPG
        /// takes it all at once on any face. Its crewed roof gun firing is pinned by SimHost's P1 rail (the HMMWV row).
        /// </summary>
        [Fact]
        public void BR15_TheHmmwv_IsALightPlatform_ARifleScalesAndAnRpgKills()
        {
            var db = HrotEnvironment.CreateTkb();
            var hmmwv = db.GetByType(TkbEntityTypes.Truck_HMMWV)!.GetDescriptor<CombatPlatformDefDto>();
            Assert.NotNull(hmmwv);
            Assert.True(hmmwv!.MaxHealth > 0f);

            var rifle = db.GetByType(TkbEntityTypes.Urban_InfantrySoldier)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0];
            float side = Fdp.Toolkit.Combat.ArmorModel.HitDamage(rifle.Penetration, rifle.DamagePerHit,
                Fdp.Toolkit.Combat.ArmorModel.ArmourFor(hmmwv, Fdp.Toolkit.Combat.Facing.Side));
            Assert.InRange(side, 0.01f, rifle.DamagePerHit - 0.01f);   // armour-scaled: some, not all

            var rpg = db.GetByType(TkbEntityTypes.Urban_Insurgent)!.GetDescriptor<WeaponSuiteDto>()!.Mounts
                .Single(m => m.AmmoGuid == TkbEntityTypes.Munition_Rpg7Rocket);
            foreach (var face in new[] { Fdp.Toolkit.Combat.Facing.Front, Fdp.Toolkit.Combat.Facing.Side, Fdp.Toolkit.Combat.Facing.Rear, Fdp.Toolkit.Combat.Facing.Top })
                Assert.True(Fdp.Toolkit.Combat.ArmorModel.HitDamage(rpg.Penetration, rpg.DamagePerHit,
                    Fdp.Toolkit.Combat.ArmorModel.ArmourFor(hmmwv, face, Fdp.Toolkit.Combat.Penetrator.ShapedCharge)) >= hmmwv.MaxHealth,
                    $"one RPG on the {face} kills it");
        }

        private sealed class OneRoute : Fdp.Toolkit.Navigation.IRouteSource
        {
            public readonly System.Collections.Generic.List<Fdp.Toolkit.Navigation.NavRouteWaypoint> Waypoints = new();
            public bool TryGetTrajectory(Fdp.Core.EntityRepository repo, int routeNetworkId, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(Fdp.Core.EntityRepository repo, int routeNetworkId, System.Collections.Generic.List<Fdp.Toolkit.Navigation.NavRouteWaypoint> into,
                                    out bool loop, out int version)
            {
                into.Clear(); into.AddRange(Waypoints); loop = false; version = 1;
                return into.Count > 0;
            }
        }

        private static Fdp.Toolkit.Navigation.NavRouteWaypoint Wp(float x, float y,
            Fdp.Toolkit.Navigation.RouteWaypointKind kind = Fdp.Toolkit.Navigation.RouteWaypointKind.Pass)
            => new(new System.Numerics.Vector3(x, y, 0f), 0f, kind, 0f, Fdp.Toolkit.Navigation.RouteHold.None, 0f, 0);

        /// <summary>
        /// ⭐⭐ <c>CE-2182</c> (AT1, R-2021, DESIGN_Air_Operations §7c) — every AIRCRAFT type, built through the production translator set,
        /// carries the combat layer and NOT the round's bit, so a round's mask (everything but its own bit) meets it. 🔴 Red-proof: the
        /// round's bit back on 2 — the combat layer's — ⇒ every flyer ends on the bit a round skips. The flying UH-60 (404) joins with its
        /// combat platform (AT4, CE-2185).
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Drone_Fpv)]
        [InlineData(TkbEntityTypes.Jet_AttackA10)]
        [InlineData(TkbEntityTypes.Heli_AH64)]
        [InlineData(TkbEntityTypes.Heli_UH60_DoorsOff)]   // CE-2185 (AT4)
        public void CE2182_AnAircraft_IsOnTheCombatLayer_SoARoundMeetsIt(long type)
        {
            using var w = new Fdp.Core.EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var e = w.CreateEntity();
            var template = BuildDatabase().GetByType(type)!;
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(w, e, template);

            int layer = w.GetComponentRO<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e).CollisionLayer;
            Assert.NotEqual(0, layer & Fdp.Toolkit.Combat.CombatConstants.CombatCollisionLayer);
            Assert.Equal(0, layer & Fdp.Toolkit.Combat.CombatConstants.BulletCollisionLayer);
            Assert.NotEqual(0, layer & ~Fdp.Toolkit.Combat.CombatConstants.BulletCollisionLayer);   // the round's mask meets it
        }

        /// <summary>
        /// ⭐ <c>CE-3920</c> — a station post is a marker, not an obstacle: built through the production translator set, an ambulance driven through
        /// the post's spot (onto its bay point from behind) is neither stopped nor hurt, and the post is not hurt either. 🔴 Red-proof (compiles):
        /// the station given <c>WithPhysics</c> (and health) again ⇒ the ambulance is put back and both are hurt.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Station_Hospital)]
        [InlineData(TkbEntityTypes.Station_Fire)]
        public void CE3920_AVehicleDrivenThroughAStationPost_IsNeitherStoppedNorHurt(long stationType)
        {
            using var w = new Fdp.Core.EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FramedBuilding>()) w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            if (!w.Bus.IsRegistered<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) w.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            // the kinematics the production hosts register (the translators skip an unregistered component)
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            if (!w.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) w.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            var db = BuildDatabase();
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            Fdp.Core.Entity Spawn(long type, float x)
            {
                var e = w.CreateEntity();
                var template = db.GetByType(type)!;
                foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(w, e, template);
                w.AddComponent(e, new Fdp.Core.SimTransform { Position = new System.Numerics.Vector3(x, 0f, 0f), Rotation = System.Numerics.Quaternion.Identity });
                return e;
            }
            var post = Spawn(stationType, 0f);
            var ambulance = Spawn(TkbEntityTypes.Truck_Ambulance, -5f);   // clear of it (half length 2.95 m)

            Assert.True(Fdp.Toolkit.Motion.Locomotions.IsVehicle(w, ambulance));   // the ambulance is a hull (the rail is not vacuous)

            var contacts = new Fdp.Toolkit.Terrain.FrameContacts();
            contacts.HoldVehicles(w, 0.1f, 1.0);
            contacts.Remember(w);
            var at = new System.Numerics.Vector3(-1f, 0f, 0f);             // into the post's spot
            w.SetComponent(ambulance, new Fdp.Core.SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            contacts.HoldVehicles(w, 0.1f, 1.1);
            w.Bus.SwapBuffers();

            Assert.Equal(at.X, w.GetComponentRO<Fdp.Core.SimTransform>(ambulance).Position.X, 3);   // not put back
            Assert.Equal(0, contacts.VehicleStops);
            Assert.Empty(w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray());
            Assert.False(w.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(post));   // no collision body at all
        }

        /// <summary>
        /// ⭐ <c>CE-2185</c> (AT4, R-2021) — both Black Hawks carry a health through the production translators, so a hit, a blast or a
        /// fragment can down them (before: no combat platform, immune). 🔴 Red-proof: without the catalogue entry neither has Health.
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Heli_UH60)]
        [InlineData(TkbEntityTypes.Heli_UH60_DoorsOff)]
        public void CE2185_ABlackHawk_CarriesHealth(long type)
        {
            using var w = new Fdp.Core.EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var e = w.CreateEntity();
            var template = BuildDatabase().GetByType(type)!;
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(w, e, template);

            Assert.True(w.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e));
            Assert.Equal(800f, w.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e).Max);
        }

        /// <summary>
        /// ⭐ <c>CE-2185</c> (R-3028, Air Ops §7c-i — 🔒 user: "approved") — the aircraft carry the approved armour faces, and what that
        /// means for a hit through the one penetration rule (<c>ArmorModel.PenetrationChance</c>): a rifle round (5 mm) never defeats the
        /// A-10's or AH-64's front, nor the UH-60's front, but defeats the UH-60's rear; the 12.7 mm AP round (25 mm) defeats every face
        /// at least half the time. 🔴 Red-proof: without the faces every round penetrates (0 mm ⇒ chance 1).
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Jet_AttackA10, 25f, 25f, 10f, 10f)]
        [InlineData(TkbEntityTypes.Heli_AH64, 20f, 15f, 8f, 8f)]
        [InlineData(TkbEntityTypes.Heli_UH60, 8f, 6f, 4f, 4f)]
        [InlineData(TkbEntityTypes.Heli_UH60_DoorsOff, 8f, 6f, 4f, 4f)]
        public void CE2185_AnAircraft_CarriesTheApprovedArmour(long type, float front, float side, float rear, float top)
        {
            var platform = BuildDatabase().GetByType(type)!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto>()!;
            Assert.Equal((front, side, rear, top), (platform.ArmorFront, platform.ArmorSide, platform.ArmorRear, platform.ArmorTop));

            const float rifle = 5f, hmgAp = 25f;   // 5.56 mm ball · the 12.7 mm AP round (Hrot.Map.Common.TkbEntityTypes.Munition_HmgAp)
            float Chance(float pen, Fdp.Toolkit.Combat.Facing f)
                => Fdp.Toolkit.Combat.ArmorModel.PenetrationChance(pen, Fdp.Toolkit.Combat.ArmorModel.ArmourFor(platform, f));
            Assert.Equal(0f, Chance(rifle, Fdp.Toolkit.Combat.Facing.Front));
            Assert.True(Chance(hmgAp, Fdp.Toolkit.Combat.Facing.Front) >= 0.49f);   // 25 on 25 mm: (1 − 0.8) / 0.4 = 0.5, in float a hair under
            Assert.True(Chance(hmgAp, Fdp.Toolkit.Combat.Facing.Side) >= 0.49f);
            if (type is TkbEntityTypes.Heli_UH60 or TkbEntityTypes.Heli_UH60_DoorsOff)
                Assert.Equal(1f, Chance(rifle, Fdp.Toolkit.Combat.Facing.Rear));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2188</c> / <c>CE-1111</c> (BS-1-DESIGN §5.4c; 🔒 user: "Chaff launcher can be weapon type and slot could be normal one") —
        /// every crewed aircraft with a brain carries its flares and chaff as an ordinary weapon mount, its LAST one: category
        /// Countermeasure, a loadout of the flare (DIS 8.2.2) and the chaff (8.2.1), a rate of fire. Through the production translators the
        /// UH-60 — whose only mount it is — gets the counts on its own WeaponState and AmmoLoadout, the counter the HUD mirrors.
        /// 🔴 Red-proof: before §5.4c no aircraft had a Countermeasure mount (the counts were a SimHost-only CountermeasureState).
        /// </summary>
        [Theory]
        [InlineData(TkbEntityTypes.Heli_UH60, 30, 30)]
        [InlineData(TkbEntityTypes.Heli_UH60_DoorsOff, 30, 30)]
        [InlineData(TkbEntityTypes.Heli_AH64, 60, 60)]
        [InlineData(TkbEntityTypes.Jet_AttackA10, 120, 240)]
        public void CE2188_ACrewedAircraft_CarriesItsDispenser_AsItsLastWeaponMount(long type, int flares, int chaff)
        {
            var db = BuildDatabase();
            var mounts = db.GetByType(type)!.GetDescriptor<WeaponSuiteDto>()!.Mounts;
            var dispenser = mounts[^1];
            Assert.Equal(WeaponCategory.Countermeasure, dispenser.Category);
            Assert.Equal(1, mounts.Count(m => m.Category == WeaponCategory.Countermeasure));
            Assert.True(dispenser.RateOfFire > 0f);
            Assert.Equal(new[] { ((ulong)TkbEntityTypes.Munition_Flare, flares), ((ulong)TkbEntityTypes.Munition_Chaff, chaff) },
                dispenser.Loadout.Select(l => (l.AmmoGuid, l.Rounds)).ToArray());

            var munitions = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(munitions);
            Assert.Equal(Fdp.Toolkit.Combat.Components.DecoyKind.Flare, Fdp.Toolkit.Combat.Munitions.DecoyOf(munitions, TkbEntityTypes.Munition_Flare));
            Assert.Equal(Fdp.Toolkit.Combat.Components.DecoyKind.Chaff, Fdp.Toolkit.Combat.Munitions.DecoyOf(munitions, TkbEntityTypes.Munition_Chaff));

            if (mounts.Count != 1) return;
            using var w = new Fdp.Core.EntityRepository();
            HrotSharedComponentRegistry.RegisterAll(w);
            // the Brain's weapon components (the Brain registry adds them in production)
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.WeaponState>()) w.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponState>();
            if (!w.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.AmmoLoadout>()) w.RegisterComponent<Fdp.Toolkit.Combat.Components.AmmoLoadout>();
            var e = w.CreateEntity();
            foreach (var t in Hrot.Core.Tkb.TkbTranslatorSet.Base()) t.Inject(w, e, db.GetByType(type)!);
            Assert.Equal(flares + chaff, w.GetComponentRO<Fdp.Toolkit.Combat.Components.WeaponState>(e).Ammo);
            var load = w.GetComponentRO<Fdp.Toolkit.Combat.Components.AmmoLoadout>(e);
            Assert.Equal((flares, chaff), (load.RoundsAt(0), load.RoundsAt(1)));
        }

        /// <summary>
        /// ⭐ <c>CE-2186</c> (W2, R-2020, DESIGN_Missiles_And_Ammo §2c) — every built-in munition carries a relative cost, so the weapon brain's
        /// "cheapest round that is enough" applies to every built-in loadout (a loadout with one uncosted round falls back to the pick by
        /// effect alone). Ordered as the rule says: a rifle round 1, a guided missile or a bomb in the hundreds.
        /// </summary>
        [Fact]
        public void CE2186_EveryBuiltInMunition_HasACost_InTheRulesOrder()
        {
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            var munitions = db.GetAll().Where(t => t.TkbType >= 6001 && t.TkbType < 6100).ToList();
            Assert.NotEmpty(munitions);
            Assert.All(munitions, t => Assert.True((t.GetDescriptor<MunitionCostDto>()?.RelativeCost ?? 0f) > 0f, $"{t.Name} has no cost"));
            float Cost(long type) => db.GetByType(type)!.GetDescriptor<MunitionCostDto>()!.RelativeCost;
            Assert.Equal(1f, Cost(TkbEntityTypes.Munition_556Ball));
            Assert.True(Cost(TkbEntityTypes.Munition_25mmApdsT) < Cost(TkbEntityTypes.Munition_120mmApfsds));
            Assert.True(Cost(TkbEntityTypes.Munition_JavelinMissile) >= 100f);
            Assert.True(Cost(TkbEntityTypes.Munition_Mk82Bomb) >= 100f);
        }

        /// <summary>⭐ <c>CE-3198</c> (DESIGN_Missiles_And_Ammo §3b) — the NLAW flies the OVERFLY top attack (1 m over the roof, the charge
        /// fired down); the Javelin keeps its climb-and-dive (no overfly), so <c>ua-javelin-lock</c> is unchanged.</summary>
        [Fact]
        public void CE3198_TheNlaw_FliesTheOverfly_TheJavelinKeepsItsDive()
        {
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            var nlaw = db.GetByType(TkbEntityTypes.Munition_NlawMissile)!.GetDescriptor<MissileDto>()!;
            Assert.True(nlaw.Overfly);
            Assert.Equal(1f, nlaw.OverflyHeightM);
            var javelin = db.GetByType(TkbEntityTypes.Munition_JavelinMissile)!.GetDescriptor<MissileDto>()!;
            Assert.False(javelin.Overfly);
            Assert.True(javelin.TopAttack);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2187</c> / <c>CE-2190</c> (DESIGN_Missiles_And_Ammo §3c, DESIGN_Weapon_Systems §5c) — the air-defence catalogue: the
        /// Stinger and the Igla are IR, AIR-only, proximity-fused (the Igla more easily decoyed); every ATGM is GROUND-only; the two MANPADS
        /// launchers are carried shoulder weapons of the Sam category that fire carried; the MANPADS gunners start with them in their carry
        /// station; the ZU-23-2 elevates to +90° with an AP / HE-I loadout and rides technical 110's bed.
        /// </summary>
        [Fact]
        public void CE2187_TheAirDefenceCatalogue_MissilesLaunchersGunnersAndTheZu23()
        {
            var munitions = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(munitions);
            MissileDto M(long t) => munitions.GetByType(t)!.GetDescriptor<MissileDto>()!;
            foreach (var sam in new long[] { TkbEntityTypes.Munition_StingerMissile, TkbEntityTypes.Munition_IglaMissile })
            {
                Assert.Equal((GuidanceKind.InfraRed, TargetDomain.Air), (M(sam).Guidance, M(sam).TargetDomain));
                Assert.True(M(sam).SeekerConeDeg > 0f);
                var w = munitions.GetByType(sam)!.GetDescriptor<WarheadDto>()!;
                Assert.Equal(FuzeKind.Proximity, w.Fuze);
                Assert.True(w.ProximityFuzeM > 0f && w.FragmentRadiusM > w.ProximityFuzeM, "the fragments reach past the fuze");
            }
            Assert.True(M(TkbEntityTypes.Munition_IglaMissile).FlareRejection < M(TkbEntityTypes.Munition_StingerMissile).FlareRejection);
            foreach (var atgm in new long[] { TkbEntityTypes.Munition_TowMissile, TkbEntityTypes.Munition_NlawMissile,
                                              TkbEntityTypes.Munition_JavelinMissile, TkbEntityTypes.Munition_KornetMissile })
                Assert.Equal(TargetDomain.Ground, M(atgm).TargetDomain);

            var db = BuildDatabase();
            foreach (var (launcher, gunner) in new[] { (TkbEntityTypes.WeaponSystem_Stinger, TkbEntityTypes.Infantry_StingerGunner),
                                                       (TkbEntityTypes.WeaponSystem_Igla, TkbEntityTypes.Infantry_IglaGunner) })
            {
                var ws = db.GetByType(launcher)!.GetDescriptor<WeaponSystemDto>()!;
                Assert.True(ws.FireWhileCarried && (ws.MountKinds & MountKinds.Carried) != 0);
                Assert.Equal(WeaponCategory.Sam, db.GetByType(launcher)!.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].Category);
                var seats = db.GetByType(gunner)!.GetDescriptor<CarrierDefDto>()!.Seats;
                Assert.Equal(launcher, seats[1].StartWith);   // ⭐ CE-3233 (B-11) — seat 1, his HANDS (the back and hidden stations follow it)
            }
            var zu = db.GetByType(TkbEntityTypes.WeaponSystem_Zu23)!;
            Assert.Equal(90f, zu.GetDescriptor<TurretSuiteDto>()!.Turrets[0].ElevationMaxDeg);
            // ⭐ CE-2190 (AD5) — it elevates onto a helicopter OVERHEAD; the M2 on the same pintle cannot (its +70°)
            float overhead = 88f * System.MathF.PI / 180f;
            Assert.True(Fdp.Toolkit.Combat.TurretSlew.InArc(zu.GetDescriptor<TurretSuiteDto>()!.Turrets[0], 1f, overhead));
            Assert.False(Fdp.Toolkit.Combat.TurretSlew.InArc(db.GetByType(TkbEntityTypes.WeaponSystem_M2Hmg)!.GetDescriptor<TurretSuiteDto>()!.Turrets[0], 1f, overhead));
            Assert.Equal(2, zu.GetDescriptor<WeaponSuiteDto>()!.Mounts[0].Loadout.Count);
            Assert.Contains(db.GetByType(TkbEntityTypes.Technical_Zu23)!.GetDescriptor<CarrierDefDto>()!.Seats, x => x.StartWith == TkbEntityTypes.WeaponSystem_Zu23);
        }

        /// <summary>⭐ Airborne insertion B-5 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §4) — the paratrooper (⭐ CE-12043, user 2026-12-22: was round)
        /// and the SF operator jump under RAM-AIR canopies (every figure the canopy's default); the doors-off Black Hawk carries a fast rope over
        /// each cabin door — left (+y) then right, clear of its door guns — 60 ft long; the plain one (400) carries nobody, so no ropes.</summary>
        [Fact]
        public void B5_TheJumpersCarryTheirCanopies_AndTheDoorsOffBlackHawkItsRopes()
        {
            var db = BuildDatabase();
            Assert.Equal(Fdp.Toolkit.Motion.CanopyKind.RamAir, db.GetByType(TkbEntityTypes.Infantry_Paratrooper)!.GetDescriptor<ParachuteDto>()!.Canopy);
            Assert.Equal(Fdp.Toolkit.Motion.CanopyKind.RamAir, db.GetByType(TkbEntityTypes.Infantry_SfOperator)!.GetDescriptor<ParachuteDto>()!.Canopy);
            foreach (var t in new[] { TkbEntityTypes.Infantry_Paratrooper, TkbEntityTypes.Infantry_SfOperator })
            {
                var tpl = db.GetByType(t)!;
                Assert.NotNull(tpl.GetDescriptor<InjuryDefDto>());
                Assert.Equal((byte)3, tpl.DisType.Kind);                                   // a lifeform: a person target, hit by part
            }
            Assert.Null(db.GetByType(TkbEntityTypes.Infantry_Rifleman)!.GetDescriptor<ParachuteDto>());

            var heli = db.GetByType(TkbEntityTypes.Heli_UH60_DoorsOff)!.GetDescriptor<CarrierDefDto>()!;
            Assert.Equal(2, heli.RopeAnchors.Count);
            Assert.True(heli.RopeAnchors[0].Y > 0f && heli.RopeAnchors[1].Y < 0f);
            var doorGun = heli.Seats.First(x => x.Role == Fdp.Toolkit.Behavior.Components.SeatRole.Station);
            Assert.True(System.Math.Abs(heli.RopeAnchors[0].Y) > System.Math.Abs(doorGun.Y), "the rope hangs outboard of the door gun");
            Assert.Equal(18.3f, heli.RopeLengthM);
            Assert.Null(db.GetByType(TkbEntityTypes.Heli_UH60)!.GetDescriptor<CarrierDefDto>());
            // ⭐ CE-3622 — the C-130 carries (passenger seats to the wire maximum): without a carrier its ramp has no arbiter and never lowers
            Assert.Equal(Fdp.Toolkit.Behavior.Components.PassengerBuffer.Capacity, db.GetByType(TkbEntityTypes.Cargo_C130)!.GetDescriptor<CarrierDefDto>()!.Seats.Count);
        }

        /// <summary>⭐ Airborne insertion B-7 (design §7d) — the A-10 carries an ejection seat for a Pilot (206, a round canopy opening in 1.5 s)
        /// and ejects on its own at 20 % health.</summary>
        [Fact]
        public void B7_TheA10EjectsAPilot_WhoComesDownUnderAQuickRoundCanopy()
        {
            var db = BuildDatabase();
            var ej = db.GetByType(TkbEntityTypes.Jet_AttackA10)!.GetDescriptor<EjectionDto>()!;
            Assert.Equal(TkbEntityTypes.Infantry_Pilot, ej.PilotType);
            Assert.Equal(0.2f, ej.AutoEjectBelowFraction);
            Assert.True(ej.SeatX > 0f, "the cockpit is ahead of the CG");
            var chute = db.GetByType(TkbEntityTypes.Infantry_Pilot)!.GetDescriptor<ParachuteDto>()!;
            Assert.Equal((Fdp.Toolkit.Motion.CanopyKind.Round, 1.5f), (chute.Canopy, chute.OpenSeconds));
        }

        /// <summary>
        /// ⭐ <c>CE-6005</c> (city battle O-2, Peek and Fire §9.10) — the WRECK obstacle type (8819: a car-body box, 600 hp — the 8 kg charge clears
        /// it, CE-6003) and the heavy types that leave one (M1, T-72, Bradley); a light car (the HMMWV) does not. 🔴 Red-proof: drop the Bradley
        /// from the heavy list ⇒ red.
        /// </summary>
        [Fact]
        public void CE6005_TheHeavyTypes_LeaveAWreckObstacle_ALightCarDoesNot()
        {
            var db = BuildDatabase();
            var wreck = db.GetByType(TkbEntityTypes.Obstacle_Wreck).GetDescriptor<StaticObstacleDto>()!;
            Assert.Equal(("car-body", 600f), (wreck.Material, wreck.MaxHealth));
            Assert.Null(db.GetByType(TkbEntityTypes.Obstacle_Wreck).GetDescriptor<TkbMasterDto>());   // never in the Add Entity picker
            foreach (var heavy in new[] { TkbEntityTypes.Tank_M1Abrams, TkbEntityTypes.Tank_T72, TkbEntityTypes.IFV_Bradley })
                Assert.Equal(TkbEntityTypes.Obstacle_Wreck, db.GetByType(heavy).GetDescriptor<WreckObstacleDto>()?.ObstacleType);
            Assert.Null(db.GetByType(TkbEntityTypes.Truck_HMMWV).GetDescriptor<WreckObstacleDto>());
        }

        /// <summary>⭐ CE-13036 — a flat 200 m ground (z 0) for the blast rails.</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld FlatGround(params Fdp.Toolkit.Terrain.TerrainPrism[] prisms)
        {
            int n = 201;
            return new Fdp.Toolkit.Terrain.TerrainWorld { Name = "flat", BoundsMin = new System.Numerics.Vector2(-100f), BoundsMax = new System.Numerics.Vector2(100f), Prisms = prisms,
                Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new System.Numerics.Vector2(-100f), 1f, n, n, new float[n * n]) };
        }

        /// <summary>⭐ CE-3583 — a HEAVY roof as the drone team post will have one (R-4409): a 0.7 m log-earth prism, 2 m over the floor, labelled <c>dugout-roof/…</c> (a CLOSED barrier by its label).</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld HeavyRoofWorld()
        {
            var m = Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("log-earth", "test");
            var min = new System.Numerics.Vector2(-3f, -46f); var max = new System.Numerics.Vector2(3f, -40f);
            return FlatGround(new Fdp.Toolkit.Terrain.TerrainPrism
            {
                Kind = Fdp.Toolkit.Terrain.TerrainPrismKind.Wall, Label = Fdp.Toolkit.Terrain.DitchPresets.DugoutRoofLabel + "/t", Material = m, BaseZ = 2f, TopZ = 2.7f, Min = min, Max = max,
                Footprint = new[] { min, new System.Numerics.Vector2(max.X, min.Y), max, new System.Numerics.Vector2(min.X, max.Y) },
            });
        }

        /// <summary>⭐ CE-13036 — a dugout (a foxhole V + boards + the THIN branch roof) compiled by the ONE expander at (0, −43), heading north, on a flat 200 m ground.</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld ThinDugoutWorld()
        {
            var flat = FlatGround();
            var parts = Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "dg", "dugout", 0f, 0f, 7, new System.Numerics.Vector2(0f, -43f),
                System.Array.Empty<System.Numerics.Vector2>(), flat, new Fdp.Toolkit.Terrain.TerrainAssets(), System.Array.Empty<string?>());
            var doc = new System.Text.Json.Nodes.JsonObject { ["type"] = "FeatureCollection", ["features"] = new System.Text.Json.Nodes.JsonArray(parts.Select(p => (System.Text.Json.Nodes.JsonNode)p.DeepClone()).ToArray()) };
            return Fdp.Toolkit.Terrain.TerrainWorldMerge.Merge(flat, Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>The detonation record of one FPV-warhead burst at <paramref name="burst"/>, with a standing man at <paramref name="man"/> (his own height).</summary>
        private static (Fdp.Toolkit.Combat.DetonationEffect Effect, float Damage) FpvBurstOn(Fdp.Toolkit.Terrain.TerrainWorld terrain, System.Numerics.Vector3 burst, System.Numerics.Vector3 man)
        {
            using var world = new Fdp.Core.EntityRepository();
            world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            world.RegisterComponent<SimTransform>();
            world.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.DetonationNotification>();
            world.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            world.RegisterEvent<Fdp.Toolkit.Terrain.DoorCommandEvent>();
            var db = new TkbDatabase();
            Hrot.Map.Common.HrotEnvironment.RegisterBuiltInTkb(db);
            world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            world.SetSingletonManaged(terrain);
            var e = world.CreateEntity();
            world.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            world.AddComponent(e, new SimTransform { Position = man, Rotation = System.Numerics.Quaternion.Identity });
            world.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing });
            world.Bus.Publish(new Fdp.Toolkit.Combat.Contracts.DetonationNotification { HitX = burst.X, HitY = burst.Y, HitZ = burst.Z, Ammo = TkbEntityTypes.Munition_FpvWarhead });
            world.Bus.SwapBuffers();
            new Fdp.Toolkit.Combat.Systems.AreaEffectSystem().Execute(world, 0.016f);
            world.Bus.SwapBuffers();
            var damage = world.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray().Where(d => d.HitEntity == e).Sum(d => d.TotalDamage);
            var record = Fdp.Toolkit.Combat.DetonationLog.Peek(world)!.Recent(1).Single();
            return (record.Effects.Single(x => x.Entity == e), damage);
        }




        /// <summary>
        /// ⭐⭐ <c>CE-3583</c> (kept for the drone team post, R-4409) — a HEAVY log-earth roof (0.7 m, the <c>dugout-roof</c> label): the real FPV warhead (6016), burst on it, stops every fragment and the closed-barrier blast
        /// (800 mm/m) leaves a man 2 m under it under 1 damage where a man in the open takes 616. 🔴 Red-proofs: the label rule dropped ⇒ the roof is no closed barrier ⇒ shadow 0.3 ⇒ 45 · the blast field dropped ⇒ 65.
        /// </summary>
        [Fact]
        public void CE3583_AnFpvBurstOnAHeavyLogEarthRoof_StopsEveryFragment_AndLeavesTheManUnderItUnhurt()
        {
            var t = HeavyRoofWorld();
            var (under, underDamage) = FpvBurstOn(t, new System.Numerics.Vector3(0f, -43f, 2.8f), new System.Numerics.Vector3(0f, -43f, 0f));
            var (open, openDamage) = FpvBurstOn(t, new System.Numerics.Vector3(20f, 20f, 0.1f), new System.Numerics.Vector3(21f, 20f, 0f));
            Assert.Equal(0f, under.FragmentExposure);
            Assert.Equal(0f, under.FragmentDamage);
            Assert.Contains(Fdp.Toolkit.Terrain.DitchPresets.DugoutRoofLabel, under.ShieldedBy);
            Assert.Equal(1f, under.BlastShadow, 3);
            Assert.True(under.BlastBarrier < 0.01f, $"barrier {under.BlastBarrier}");
            Assert.True(underDamage < 1f, $"the man under the heavy roof took {underDamage}");
            Assert.True(openDamage > 500f * System.Math.Max(underDamage, 0.01f), $"in the open {openDamage}, under the roof {underDamage}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (VT-6, VT-10; R-3130 realism) — the dugout's THIN roof of branches stops NOTHING: the same FPV warhead burst on it reaches the man on the boards 1.5 m below (fragments through it, no closed barrier,
        /// the open-obstacle shadow at most) — he is wounded. Survival is the drone not finding him (its sight: <c>TerrainWorldQueryTests</c>), not the roof. 🔴 Red-proof: the roof a log-earth closed barrier ⇒ he takes under 1.
        /// </summary>
        [Fact]
        public void CE13036_AnFpvBurstOnTheThinBranchRoof_WoundsTheManUnderIt()
        {
            var t = ThinDugoutWorld();
            var (under, underDamage) = FpvBurstOn(t, new System.Numerics.Vector3(0f, -43.3f, 0.1f), new System.Numerics.Vector3(0f, -43f, -1.5f));
            System.Console.WriteLine($"CE13036 measured: on the thin roof: fragExposure {under.FragmentExposure:F2} fragDamage {under.FragmentDamage:F1} barrier {under.BlastBarrier:F3} shadow {under.BlastShadow:F3} blast {under.BlastDamage:F1} total {underDamage:F1}");
            Assert.True(under.FragmentExposure > 0f, "the roof stops no fragment");
            Assert.True(under.BlastBarrier > 0.9f, $"the roof is no closed barrier: {under.BlastBarrier}");
            Assert.True(underDamage >= 25f, $"the man under the thin roof is wounded: {underDamage}");
        }

        private static TkbDatabase BuildDatabase()
        {
            var db = new TkbDatabase();
            NedTkbCatalog.RegisterAll(db);
            return db;
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-3213</c> (R-3011; 🔒 user: "Dis/hla gateway is planned, so dis type for ammo in tkb is desired") — every built-in round
        /// carries its SISO DIS munition type from SISO-REF-010 v37: kind 2 with a SISO munition domain (1 anti-air · 2 anti-armour ·
        /// 8 anti-personnel · 9 battlefield support) and a category (1 guided · 2 ballistic); the decoys stay expendables 8.2.x. Spot checks
        /// pin the entries the catalog names exactly. 🔴 Red-proof: the coarse 2026-10-08 codes put the TOW in domain 9 and the Stinger in 2.
        /// </summary>
        [Fact]
        public void CE3213_EveryBuiltInRound_CarriesItsSisoMunitionType()
        {
            var db = new TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            int rounds = 0;
            foreach (var t in db.GetAll())
            {
                var d = t.DisType;
                if (d.Kind == 8) { Assert.Equal((byte)2, d.Domain); Assert.InRange(d.Category, (byte)1, (byte)2); continue; }
                rounds++;
                Assert.True(d.Kind == 2, $"{t.Name}: kind {d.Kind}");
                Assert.True(d.Domain is 1 or 2 or 8 or 9, $"{t.Name}: domain {d.Domain} is not a SISO munition domain this catalog uses");
                Assert.True(d.Category is 1 or 2 or 3, $"{t.Name}: category {d.Category}");   // ⭐ R-1067 — SISO 3 = fixed (a mine, a demolition charge)
            }
            Assert.True(rounds >= 30, $"only {rounds} rounds");
            string Code(long type) => db.GetByType(type).DisType.ToString();
            Assert.Equal("2.2.225.1.1.3.0", Code(TkbEntityTypes.Munition_TowMissile));        // BGM-71D TOW 2
            Assert.Equal("2.2.225.1.8.0.0", Code(TkbEntityTypes.Munition_JavelinMissile));    // Javelin
            Assert.Equal("2.2.205.1.2.0.0", Code(TkbEntityTypes.Munition_NlawMissile));       // NLAW/MBT-LAW
            Assert.Equal("2.1.225.1.15.0.0", Code(TkbEntityTypes.Munition_StingerMissile));   // Stinger — anti-AIR
            Assert.Equal("2.9.225.2.85.1.0", Code(TkbEntityTypes.Munition_M67Grenade));        // Fragmentation M67
            Assert.Equal("2.8.225.2.1.5.0", Code(TkbEntityTypes.Munition_556Ball));            // M855 (R-1067)
            Assert.Equal("2.2.225.2.3.2.0", Code(TkbEntityTypes.Munition_25mmApdsT));          // M791 APDS-T
            Assert.Equal("8.2.225.2.0.0.0", Code(TkbEntityTypes.Munition_Flare));              // an expendable, a flare (SISO, R-1067)
        }
}
}

