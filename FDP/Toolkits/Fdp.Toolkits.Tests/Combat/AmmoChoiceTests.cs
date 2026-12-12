using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐ M8 — the three rounds of a tank gun, for the loadout rails (<c>DESIGN_Missiles_And_Ammo.md</c> §2, §5): APFSDS (kinetic,
    /// 600 mm, 1100), HEAT-MP (shaped charge, 600 mm, 1200, a small area effect), HE-FRAG (kinetic 50 mm, 600, fragments + blast).
    /// </summary>
    internal static class M8Rounds
    {
        public const long Apfsds = 9001, Heat = 9002, He = 9003, TankGunType = 9100;

        public static void Register(TkbDatabase db)
        {
            foreach (var t in Templates()) db.Register(t);
        }

        public static TkbTemplate[] Templates() => new[]
        {
            Round("APFSDS", Apfsds, 600, 1100, null),
            Round("HEAT-MP", Heat, 600, 1200, new WarheadDto
                { Kind = WarheadKind.ShapedCharge, FragmentRadiusM = 5, FragmentPenetrationMm = 15, FragmentDamage = 40 }),
            Round("HE-FRAG", He, 50, 600, new WarheadDto
                { Kind = WarheadKind.HighExplosive, FragmentRadiusM = 15, FragmentPenetrationMm = 15, FragmentDamage = 200,
                  BlastLethalRadiusM = 3, BlastInjuryRadiusM = 8, BlastLethalDamage = 200 }),
        };

        private static TkbTemplate Round(string name, long type, float pen, float damage, WarheadDto? warhead)
        {
            var t = new TkbTemplate(name, type);
            t.AddDescriptor(new AmmoWeaponBallisticsDto { WeaponGuid = 0, PenetrationMm = pen, Damage = damage });
            if (warhead != null) t.AddDescriptor(warhead);
            return t;
        }

        /// <summary>The tank gun: its own round APFSDS (as before M8), and a loadout of all three, APFSDS loaded.</summary>
        public static WeaponMountDto TankGun(bool withLoadout = true) => new()
        {
            AmmoGuid = unchecked((ulong)Apfsds), DamagePerHit = 1100, InitialAmmunition = 40,
            Loadout = withLoadout
                ? new() { new AmmoLoadDto { AmmoGuid = unchecked((ulong)Apfsds), Rounds = 20 },
                          new AmmoLoadDto { AmmoGuid = unchecked((ulong)Heat), Rounds = 10 },
                          new AmmoLoadDto { AmmoGuid = unchecked((ulong)He), Rounds = 10 } }
                : new(),
        };
    }

    /// <summary>
    /// ⭐⭐ M8 (D-I, W-6) — <see cref="AmmoChoice"/>: the weapon brain picks the round with the ONE armour model.
    /// 📄 <c>docs/designs/vehicle-tactics/DESIGN_Missiles_And_Ammo.md</c> §2, §7.
    /// </summary>
    public sealed class AmmoChoiceTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const long Tank = 9201, Man = 9202, Technical = 9203;

        public AmmoChoiceTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<TkbIdentity>();
            _w.RegisterComponent<PhysicsCollider>();
            var db = new TkbDatabase();
            M8Rounds.Register(db);
            db.Register(Target("T-72", Tank, new CombatPlatformDefDto
                { MaxHealth = 2500, ArmorFront = 500, ArmorSide = 250, ArmorRear = 150, ArmorFrontCe = 800 }));
            db.Register(Target("Rifleman", Man, new CombatPlatformDefDto { MaxHealth = 100 }));
            db.Register(Target("Technical", Technical, new CombatPlatformDefDto
                { MaxHealth = 400, ArmorFront = 10, ArmorSide = 10, ArmorRear = 10 }));
            _w.SetSingletonManaged<ITkbDatabase>(db);
        }

        public void Dispose() => _w.Dispose();

        /// <summary>
        /// ⭐⭐ <c>CE-7025</c> (City Battle §5, Indirect Fire IF-5) — a mortar's loadout of HE then SMOKE: <see cref="AmmoChoice.IndexOfKind"/>
        /// finds the smoke entry (none left ⇒ −1); <see cref="AmmoChoice.LoadIndex"/> loads it at the cost of one reload (true while the switch
        /// runs, false once drained), and loading the entry already in the breech costs nothing. ✅ Red-proof: <c>LoadIndex</c> never switching ⇒
        /// the HE stays loaded.
        /// </summary>
        [Fact]
        public void CE7025_AMortarLoadsItsSmoke_ForOneReload_AndFindsNoneWhenSpent()
        {
            const long MortarHe = 9301, MortarSmoke = 9302;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var he = new TkbTemplate("81mm HE", MortarHe); he.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, BlastLethalRadiusM = 5 });
            var smoke = new TkbTemplate("81mm smoke", MortarSmoke); smoke.AddDescriptor(new WarheadDto { Kind = WarheadKind.Smoke, CloudRadiusM = 20, CloudSeconds = 90 });
            db.Register(he); db.Register(smoke);
            _w.RegisterComponent<AmmoLoadout>();
            var mortar = _w.CreateEntity();
            _w.AddComponent(mortar, AmmoLoadout.From(new System.Collections.Generic.List<AmmoLoadDto>
                { new() { AmmoGuid = MortarHe, Rounds = 30 }, new() { AmmoGuid = MortarSmoke, Rounds = 2 } }));
            Assert.Equal(MortarHe, AmmoChoice.LoadedAmmo(_w, mortar));
            Assert.Equal(1, AmmoChoice.IndexOfKind(_w, mortar, WarheadKind.Smoke));
            Assert.False(AmmoChoice.LoadIndex(_w, mortar, 0, 3f));                 // already in the breech: no switch
            Assert.True(AmmoChoice.LoadIndex(_w, mortar, 1, 3f));                  // the switch runs
            Assert.Equal(MortarSmoke, AmmoChoice.LoadedAmmo(_w, mortar));
            Fdp.Toolkit.Behavior.Systems.WeaponDispatcherSystem.DrainSwitch(ref _w.GetComponentRW<AmmoLoadout>(mortar), 3.1f);
            Assert.False(AmmoChoice.LoadIndex(_w, mortar, 1, 3f));                 // switched: it may fire
            _w.GetComponentRW<AmmoLoadout>(mortar).SetRounds(1, 0);
            Assert.Equal(-1, AmmoChoice.IndexOfKind(_w, mortar, WarheadKind.Smoke)); // no smoke left
        }

        /// <summary>
        /// ⭐ <c>CE-11097</c> (§8e D-8) — <see cref="AmmoChoice.LoadGeneralPurpose"/>: the tank gun's HE round is loaded at once (NO reload: <c>SwitchRemaining</c> stays 0, <c>ChosenFor</c> cleared); the round already
        /// loaded is no change; a loadout with no high-explosive round (APFSDS + HEAT only), a spent HE, a shaped charge or a dart never count as general-purpose; a mount with no loadout is false.
        /// 🔴 Mutations: picking the first round whose cost is lowest / the shaped charge ⇒ the HEAT test; setting a reload ⇒ the delay row.
        /// </summary>
        [Fact]
        public void CE11097_LoadGeneralPurpose_LoadsTheBlastRoundAtOnce_AndLeavesAnyOtherLoadoutAlone()
        {
            _w.RegisterComponent<AmmoLoadout>();
            var gun = _w.CreateEntity();
            _w.AddComponent(gun, AmmoLoadout.From(M8Rounds.TankGun().Loadout));
            Assert.Equal(M8Rounds.Apfsds, AmmoChoice.LoadedAmmo(_w, gun));
            _w.GetComponentRW<AmmoLoadout>(gun).ChosenFor = Spawn(Tank, new Vector3(100, 0, 0), 2500, 3f);
            Assert.True(AmmoChoice.LoadGeneralPurpose(_w, gun));
            Assert.Equal(M8Rounds.He, AmmoChoice.LoadedAmmo(_w, gun));
            Assert.Equal(0f, _w.GetComponentRO<AmmoLoadout>(gun).SwitchRemaining);
            Assert.Equal(Entity.Null, _w.GetComponentRO<AmmoLoadout>(gun).ChosenFor);
            Assert.False(AmmoChoice.LoadGeneralPurpose(_w, gun));                    // already loaded: no change

            var noHe = _w.CreateEntity();                                              // APFSDS + HEAT only
            _w.AddComponent(noHe, AmmoLoadout.From(new System.Collections.Generic.List<AmmoLoadDto>
                { new() { AmmoGuid = M8Rounds.Apfsds, Rounds = 20 }, new() { AmmoGuid = M8Rounds.Heat, Rounds = 10 } }));
            Assert.False(AmmoChoice.LoadGeneralPurpose(_w, noHe));
            Assert.Equal(M8Rounds.Apfsds, AmmoChoice.LoadedAmmo(_w, noHe));

            var spent = _w.CreateEntity();                                             // HE listed but none left
            _w.AddComponent(spent, AmmoLoadout.From(M8Rounds.TankGun().Loadout));
            int he = AmmoChoice.IndexOfKind(_w, spent, WarheadKind.HighExplosive);
            _w.GetComponentRW<AmmoLoadout>(spent).SetRounds(he, 0);
            Assert.False(AmmoChoice.LoadGeneralPurpose(_w, spent));
            Assert.Equal(M8Rounds.Apfsds, AmmoChoice.LoadedAmmo(_w, spent));

            var rifle = _w.CreateEntity();
            Assert.False(AmmoChoice.LoadGeneralPurpose(_w, rifle));                    // no loadout
        }

        /// <summary>
        /// ⭐ <c>CE-11100</c> (DD-040 D-4) — <see cref="AmmoChoice.Pick"/>: the named loadout entry is loaded at the cost of ONE reload (true while it runs); an out-of-range index, a spent round, the round already loaded and a
        /// mount with no loadout are ignored (false, nothing changes); the AI's choice is forgotten. 🔴 Mutation: no spent-round guard ⇒ the spent row loads.
        /// </summary>
        [Fact]
        public void CE11100_Pick_LoadsTheNamedRoundForOneReload_AndIgnoresSpentUnknownAndLoaded()
        {
            _w.RegisterComponent<AmmoLoadout>();
            var gun = _w.CreateEntity();
            _w.AddComponent(gun, AmmoLoadout.From(M8Rounds.TankGun().Loadout));          // APFSDS, HEAT-MP, HE-FRAG
            Assert.False(AmmoChoice.Pick(_w, gun, 0, 6f));                              // already loaded
            Assert.True(AmmoChoice.Pick(_w, gun, 2, 6f));                               // HE-FRAG: one reload
            Assert.Equal(M8Rounds.He, AmmoChoice.LoadedAmmo(_w, gun));
            Assert.Equal(6f, _w.GetComponentRO<AmmoLoadout>(gun).SwitchRemaining);
            Assert.Equal(Entity.Null, _w.GetComponentRO<AmmoLoadout>(gun).ChosenFor);
            _w.GetComponentRW<AmmoLoadout>(gun).SwitchRemaining = 0f;
            Assert.False(AmmoChoice.Pick(_w, gun, 3, 6f)); Assert.False(AmmoChoice.Pick(_w, gun, 99, 6f)); Assert.False(AmmoChoice.Pick(_w, gun, -1, 6f));   // unknown
            _w.GetComponentRW<AmmoLoadout>(gun).SetRounds(1, 0);
            Assert.False(AmmoChoice.Pick(_w, gun, 1, 6f));                              // spent
            Assert.Equal((M8Rounds.He, 0f), (AmmoChoice.LoadedAmmo(_w, gun), _w.GetComponentRO<AmmoLoadout>(gun).SwitchRemaining));
            Assert.False(AmmoChoice.Pick(_w, _w.CreateEntity(), 0, 6f));                // no loadout
        }

        private static TkbTemplate Target(string name, long type, CombatPlatformDefDto platform)
        {
            var t = new TkbTemplate(name, type);
            t.AddDescriptor(platform);
            return t;
        }

        private Entity Spawn(long type, Vector3 at, float health, float hull)
        {
            var e = _w.CreateEntity();
            // facing the shooter at the origin (−X): a level shot meets the FRONT
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            _w.AddComponent(e, new Health { Current = health, Max = health });
            _w.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            if (hull > 0f) _w.AddComponent(e, new PhysicsCollider { Radius = 2f, Height = hull });
            return e;
        }

        private string Pick(Entity target)
        {
            var shooter = _w.CreateEntity();
            _w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var load = AmmoLoadout.From(M8Rounds.TankGun().Loadout);
            int best = AmmoChoice.Best(_w, load, M8Rounds.TankGun(), shooter, target);
            return load.AmmoAt(best) switch { M8Rounds.Apfsds => "APFSDS", M8Rounds.Heat => "HEAT", M8Rounds.He => "HE", _ => "?" };
        }

        /// <summary>
        /// ⭐⭐ M8 (D-I) — the tank gun picks APFSDS for a tank (600 mm defeats the 500 mm front; the HEAT jet meets 800 mm of
        /// composite there — the …Ce column — and HE does nothing), HE for a man (every round kills him; the one that also sprays the
        /// room around him wins the tie) and HE for a technical (every round kills it; HE's fragments get through 10 mm, HEAT's
        /// fragments do less).
        /// </summary>
        [Fact]
        public void M8_TheTankGun_PicksApfsdsForATank_HeForMenInABuilding_HeatOrHeForATechnical()
        {
            Assert.Equal("APFSDS", Pick(Spawn(Tank, new Vector3(800, 0, 0), 2500, 2.4f)));
            Assert.Equal("HE", Pick(Spawn(Man, new Vector3(300, 0, 0), 100, 0f)));
            Assert.Equal("HE", Pick(Spawn(Technical, new Vector3(300, 0, 0), 400, 2f)));
        }

        // ── ⭐⭐ CE-2186 (W2, R-2020, DESIGN_Missiles_And_Ammo §2b) — enough, not most ──────────────────────────────────────────────

        private const long He25 = 9301, Apds25 = 9302, Atgm = 9303, Mbt = 9304;

        /// <summary>A 25 mm HE (cost 15), a 25 mm APDS (20) and an ATGM (300, a big blast — so by value alone it wins every tie) on one
        /// mount; <paramref name="costs"/> false ⇒ the same rounds with no cost data.</summary>
        private (AmmoLoadout Load, WeaponMountDto Mount) CostedMount(bool costs = true)
        {
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>()!;
            if (!db.TryGetByType(He25, out _))
            {
                TkbTemplate Round(string name, long type, float pen, float dmg, float cost, WarheadDto? wh)
                {
                    var t = new TkbTemplate(name, type);
                    t.AddDescriptor(new AmmoWeaponBallisticsDto { WeaponGuid = 0, PenetrationMm = pen, Damage = dmg });
                    if (wh != null) t.AddDescriptor(wh);
                    if (costs) t.AddDescriptor(new MunitionCostDto { RelativeCost = cost });
                    return t;
                }
                db.Register(Round("25mm HE", He25, 20, 150, 15, new WarheadDto
                    { Kind = WarheadKind.HighExplosive, FragmentRadiusM = 5, FragmentPenetrationMm = 5, FragmentDamage = 40 }));
                db.Register(Round("25mm APDS", Apds25, 90, 200, 20, null));
                db.Register(Round("ATGM", Atgm, 800, 1500, 300, new WarheadDto
                    { Kind = WarheadKind.ShapedCharge, FragmentRadiusM = 20, FragmentPenetrationMm = 20, FragmentDamage = 300,
                      BlastLethalRadiusM = 6, BlastInjuryRadiusM = 15, BlastLethalDamage = 600 }));
                db.Register(Target("M1", Mbt, new CombatPlatformDefDto
                    { MaxHealth = 3000, ArmorFront = 600, ArmorSide = 350, ArmorRear = 200, ArmorFrontCe = 700 }));
            }
            var mount = new WeaponMountDto
            {
                AmmoGuid = unchecked((ulong)He25), DamagePerHit = 150, InitialAmmunition = 100,
                Loadout = new() { new AmmoLoadDto { AmmoGuid = unchecked((ulong)He25), Rounds = 50 },
                                  new AmmoLoadDto { AmmoGuid = unchecked((ulong)Apds25), Rounds = 50 },
                                  new AmmoLoadDto { AmmoGuid = unchecked((ulong)Atgm), Rounds = 4 } },
            };
            return (AmmoLoadout.From(mount.Loadout), mount);
        }

        private long PickFor(Entity target, int rounds, bool costs = true)
        {
            var (load, mount) = CostedMount(costs);
            var shooter = _w.CreateEntity();
            _w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            return load.AmmoAt(AmmoChoice.Best(_w, load, mount, shooter, target, rounds));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2186</c> — the weapon brain picks the CHEAPEST round that is enough for the burst: a rifleman draws the 25 mm HE (every
        /// round kills him), an M1 the ATGM (nothing cheaper gets through its front), a technical the cheaper 25 mm that kills it in the
        /// burst — never the ATGM. 🔴 Red-proof: the pick by value only ⇒ the rifleman draws the ATGM (its blast wins the area tie-break).
        /// </summary>
        [Fact]
        public void CE2186_TheCheapestRoundThatIsEnough_HeForAMan_TheAtgmForATank_A25mmForATechnical()
        {
            Assert.Equal(He25, PickFor(Spawn(Man, new Vector3(300, 0, 0), 100, 0f), rounds: 3));
            Assert.Equal(Atgm, PickFor(Spawn(Mbt, new Vector3(800, 0, 0), 3000, 2.4f), rounds: 1));
            long technical = PickFor(Spawn(Technical, new Vector3(300, 0, 0), 400, 2f), rounds: 5);
            Assert.NotEqual(Atgm, technical);
            var shooter = _w.CreateEntity();
            _w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            Assert.True(AmmoChoice.Sufficient(_w, CostedMount().Mount, technical, shooter, Spawn(Technical, new Vector3(300, 0, 0), 400, 2f), 5));
        }

        /// <summary>⭐ <c>CE-2186</c> — a loadout whose rounds have no cost data picks exactly as before (by value, then area): the rifleman
        /// draws the ATGM, as the value-only rule always gave him.</summary>
        [Fact]
        public void CE2186_RoundsWithNoCost_PickAsBefore()
        {
            Assert.Equal(Atgm, PickFor(Spawn(Man, new Vector3(300, 0, 0), 100, 0f), rounds: 3, costs: false));
        }

        // ── ⭐⭐ CE-2187 (DESIGN_Missiles_And_Ammo §3c, AD1) — a guided round's target DOMAIN ───────────────────────────────────

        private const long Sam = 9301, GroundAtgm = 9302, Heli = 9303;

        /// <summary>A SAM (Air only) and an ATGM (Ground only), both strong enough to kill anything here, and a helicopter type.</summary>
        private (Entity Shooter, Entity Truck, Entity Helicopter) DomainWorld()
        {
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            foreach (var (name, type, domain) in new[] { ("SAM", Sam, TargetDomain.Air), ("ground ATGM", GroundAtgm, TargetDomain.Ground) })
            {
                var t = new TkbTemplate(name, type);
                t.AddDescriptor(new AmmoWeaponBallisticsDto { WeaponGuid = 0, PenetrationMm = 900, Damage = 3000 });
                t.AddDescriptor(new MissileDto { Guidance = GuidanceKind.InfraRed, SpeedMps = 600, TargetDomain = domain });
                db.Register(t);
            }
            db.Register(Target("helicopter", Heli, new CombatPlatformDefDto { MaxHealth = 800 }));
            _w.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var shooter = _w.CreateEntity();
            _w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var truck = Spawn(Technical, new Vector3(300, 0, 0), 400, 2f);
            var heli = Spawn(Heli, new Vector3(800, 0, 200), 800, 3f);
            _w.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Rotorcraft });
            return (shooter, truck, heli);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2187</c> — a SAM is worth NOTHING against a truck and full value against a helicopter; an ATGM the other way round. The
        /// one gate (<see cref="AmmoChoice.InDomain"/>, inside the value) is what the round choice, the mount ranking and <c>Sufficient</c>
        /// all read. 🔴 Red-proof: without the gate both rounds are worth 1 against both targets.
        /// </summary>
        [Fact]
        public void CE2187_ASamIsWorthNothingAgainstATruck_AnAtgmNothingAgainstAHelicopter()
        {
            var (shooter, truck, heli) = DomainWorld();
            WeaponMountDto Launcher(long ammo) => new() { AmmoGuid = unchecked((ulong)ammo), DamagePerHit = 3000 };
            Assert.Equal(0f, AmmoChoice.ValueOf(_w, Sam, Launcher(Sam), shooter, truck));
            Assert.Equal(1f, AmmoChoice.ValueOf(_w, Sam, Launcher(Sam), shooter, heli), 3);
            Assert.Equal(0f, AmmoChoice.ValueOf(_w, GroundAtgm, Launcher(GroundAtgm), shooter, heli));
            Assert.Equal(1f, AmmoChoice.ValueOf(_w, GroundAtgm, Launcher(GroundAtgm), shooter, truck), 3);
            Assert.False(AmmoChoice.Sufficient(_w, Launcher(Sam), Sam, shooter, truck, 1));
            Assert.True(AmmoChoice.Sufficient(_w, Launcher(Sam), Sam, shooter, heli, 1));
        }

        /// <summary>
        /// ⭐ Airborne insertion B-6 (D-4) — a man coming DOWN (under a canopy, on a rope) is no target for a guided round of either domain —
        /// a Stinger never locks a parachutist, a Javelin never picks him — while a gun's round (Either) still may; the same man on the
        /// ground is a ground target again. ✅ Red-proof: InDomain without the descent branch ⇒ the parachutist reads Air ⇒ the SAM is worth
        /// 1 ⇒ red.
        /// </summary>
        [Fact]
        public void B6_ASamAndAnAtgmAreWorthNothingAgainstAParachutist_AGunsRoundIsNot()
        {
            var (shooter, _, _) = DomainWorld();
            _w.RegisterComponent<Fdp.Toolkit.Motion.Descent>();
            var man = Spawn(Heli, new Vector3(300, 0, 250), 100, 0.4f);
            _w.AddComponent(man, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Pedestrian });
            _w.AddComponent(man, new Fdp.Toolkit.Motion.Descent { Kind = Fdp.Toolkit.Motion.DescentKind.StaticLine, Phase = Fdp.Toolkit.Motion.DescentPhase.Canopy });
            Assert.False(AmmoChoice.InDomain(_w, man, Sam));
            Assert.False(AmmoChoice.InDomain(_w, man, GroundAtgm));
            Assert.True(AmmoChoice.InDomain(_w, man, 0));                                   // a gun's round: no missile, either domain
            Assert.False(Fdp.Toolkit.Motion.Locomotions.IsAircraft(_w, man));
            _w.RemoveComponent<Fdp.Toolkit.Motion.Descent>(man);                            // landed: a man on the ground
            Assert.True(AmmoChoice.InDomain(_w, man, GroundAtgm));
            Assert.False(AmmoChoice.InDomain(_w, man, Sam));
        }

        /// <summary>
        /// ⭐ <c>CE-2187</c> — when the wrong-domain missile is all the unit has (the choice falls back to mount 0 when everything scores 0),
        /// the weapon brain HOLDS (<c>WrongDomain</c>) rather than fire a SAM at a truck. 🔴 Red-proof: without the hold it returns null.
        /// </summary>
        [Fact]
        public void CE2187_TheWeaponBrain_HoldsAWrongDomainMissile()
        {
            var (shooter, truck, heli) = DomainWorld();
            Assert.Equal(Fdp.Toolkit.Behavior.Diagnostics.ActionReason.WrongDomain,
                Executors.AimAndFireExecutor.HoldOf(_w, shooter, truck, null, Sam));
            Assert.Null(Executors.AimAndFireExecutor.HoldOf(_w, shooter, heli, null, Sam));
        }

        /// <summary>⭐ M8 — the value of a round is the expected damage of one hit on the face the shot meets, ÷ the target's maximum
        /// health, capped at 1: the APFSDS on the tank's front does 1100 / 2500; the HEAT does nothing there.</summary>
        [Fact]
        public void M8_TheValue_IsOneRoundsExpectedDamage_OverTheMaximum()
        {
            var shooter = _w.CreateEntity();
            _w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var tank = Spawn(Tank, new Vector3(800, 0, 0), 2500, 2.4f);
            Assert.Equal(1100f / 2500f, AmmoChoice.ValueOf(_w, M8Rounds.Apfsds, M8Rounds.TankGun(), shooter, tank), 3);
            Assert.Equal(0f, AmmoChoice.ValueOf(_w, M8Rounds.Heat, M8Rounds.TankGun(), shooter, tank), 3);
        }

        /// <summary>
        /// ⭐ CE-1079 (docs/DESIGN_Entity_Control.md §8e D-2/D-3) — the operator's <c>F</c>: the breech moves to the next type that has
        /// rounds (an empty one is skipped, it wraps), at the cost of one reload, and forgets the AI's choice; a one-type mount or a
        /// mount with no loadout does not switch.
        /// </summary>
        [Fact]
        public void CE1079_Cycle_MovesToTheNextTypeWithRounds_SkipsAnEmptyOne_AndCostsOneReload()
        {
            using var w = new EntityRepository();
            w.RegisterComponent<AmmoLoadout>();
            var gun = w.CreateEntity();
            var someone = w.CreateEntity();
            w.AddComponent(gun, new AmmoLoadout { Count = 3, Ammo0 = M8Rounds.Apfsds, Rounds0 = 5, Ammo1 = M8Rounds.Heat, Rounds1 = 0,
                                                  Ammo2 = M8Rounds.He, Rounds2 = 4, Loaded = 0, ChosenFor = someone });

            Assert.True(AmmoChoice.Cycle(w, gun, 1, reloadSeconds: 6f));
            var load = w.GetComponentRO<AmmoLoadout>(gun);
            Assert.Equal(2, load.Loaded);                 // HEAT has none: skipped to HE
            Assert.Equal(6f, load.SwitchRemaining, 3);    // one reload
            Assert.True(load.ChosenFor.IsNull);           // an AI that takes over chooses afresh
            Assert.True(AmmoChoice.Switching(w, gun));

            Assert.True(AmmoChoice.Cycle(w, gun, 1, reloadSeconds: 6f));
            Assert.Equal(0, w.GetComponentRO<AmmoLoadout>(gun).Loaded);   // wraps to APFSDS
            Assert.False(AmmoChoice.Cycle(w, gun, 2, reloadSeconds: 6f));  // two steps round a two-type ring: back where it was

            var rifle = w.CreateEntity();
            Assert.False(AmmoChoice.Cycle(w, rifle, 1, 2f));               // no loadout
            w.AddComponent(rifle, new AmmoLoadout { Count = 1, Ammo0 = M8Rounds.Apfsds, Rounds0 = 9 });
            Assert.False(AmmoChoice.Cycle(w, rifle, 1, 2f));               // one type
        }
    }
}
