using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.World;
using Fdp.Toolkit.Tkb;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.MuscleCharacter.Animation.Components;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// ⭐⭐ Buildings programme Stage 6 (<c>CE-1032</c>, R-225 W-11) — the area effect, with numbers written here: posture behind a low
    /// wall (W-6′), a vehicle shielding a soldier (W-6′ entities), a roof burst sparing the floor below (W-7′ closed barriers), the
    /// diffraction shadow (W-7′), a breached door (W-9), and what gets NO area effect (a kinetic round, a remote detonation, the struck
    /// entity). The warheads are the reference library's (M67, 81 mm) — through the same resolver the system uses.
    /// 📄 docs/DESIGN_Building_Interiors.md §3k.
    /// </summary>
    public sealed class AreaEffectSystemTests : IDisposable
    {
        private const long Grenade = 6001, Mortar = 6002, Ball = 6003;
        private readonly EntityRepository _w;
        private readonly AreaEffectSystem _sys = new();

        public AreaEffectSystemTests()
        {
            _w = NewWorld();
            var db = new TkbDatabase();
            db.Register(new TkbTemplate("M67 grenade", Grenade) { DisType = new DISEntityType { Kind = 2 } });
            db.Register(new TkbTemplate("81mm mortar HE", Mortar) { DisType = new DISEntityType { Kind = 2 } });
            db.Register(new TkbTemplate("5.56x45 ball", Ball));
            _w.SetSingletonManaged<ITkbDatabase>(db);
        }

        /// <summary>A world with this suite's component types (a replayed world registers the recording's types the same way).</summary>
        private static EntityRepository NewWorld()
        {
            var _w = new EntityRepository();
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<PhysicsCollider>();
            _w.RegisterComponent<StanceIntent>();
            _w.RegisterComponent<DoorState>();
            _w.RegisterManagedComponent<TerrainObjectKey>();
            _w.RegisterEvent<DetonationNotification>();
            _w.RegisterEvent<DamageAssessedEvent>();
            _w.RegisterEvent<DoorCommandEvent>();
            return _w;
        }

        public void Dispose() => _w.Dispose();

        // ── fixtures ─────────────────────────────────────────────────────────────────────────

        private Entity Soldier(float x, float y, float z = 0f, StanceId stance = StanceId.Standing)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, z), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = 100f, Max = 100f });
            _w.AddComponent(e, new StanceIntent { TargetStance = stance });
            return e;
        }

        private (DetonationRecord Record, float[] Damage) Burst(long ammo, Vector3 at, params Entity[] targets)
            => Burst(ammo, at, Entity.Null, false, targets);

        private (DetonationRecord Record, float[] Damage) Burst(long ammo, Vector3 at, Entity struck, bool remote, params Entity[] targets)
        {
            _w.Bus.Publish(new DetonationNotification { Target = struck, HitX = at.X, HitY = at.Y, HitZ = at.Z, Ammo = ammo, IsRemote = remote });
            _w.Bus.SwapBuffers();
            long before = DetonationLog.Peek(_w)?.Count ?? 0;
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var events = _w.Bus.Read<DamageAssessedEvent>().ToArray();
            var log = DetonationLog.Peek(_w);
            var record = log != null && log.Count > before ? log.Recent(1).Single() : null!;
            return (record, targets.Select(t => events.Where(d => d.HitEntity == t).Sum(d => d.TotalDamage)).ToArray());
        }

        private static TerrainPrism Wall(Vector2 min, Vector2 max, float height) => new()
        {
            Kind = TerrainPrismKind.Wall,
            Footprint = new[] { min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y) },
            BaseZ = 0, TopZ = height, Min = min, Max = max,
        };

        // ── W-6′ — fragments by body point, behind a low wall ────────────────────────────────

        [Fact]
        public void W11_BehindAHalfMetreWall_AStandingManIsExposed_AProneManIsNot()
        {
            _w.SetSingletonManaged(new TerrainWorld
            {
                BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50),
                Prisms = new[] { Wall(new Vector2(-10, 4), new Vector2(10, 4.3f), 0.5f) },
            });
            var standing = Soldier(-1, 6);
            var prone = Soldier(1, 6, stance: StanceId.Prone);
            var (rec, damage) = Burst(Grenade, new Vector3(0, 0, 0.1f), standing, prone);

            var s = rec.Effects.Single(x => x.Entity == standing);
            var p = rec.Effects.Single(x => x.Entity == prone);
            Assert.True(s.FragmentExposure >= 0.5f, $"standing exposure {s.FragmentExposure}");   // the chest and head clear the wall
            Assert.True(p.FragmentExposure <= 0.1f, $"prone exposure {p.FragmentExposure}");      // both prone points are behind it
            Assert.Equal("Prone", p.Stance);
            Assert.Equal(2, p.BodyPoints);
            Assert.True(damage[0] > 10f * Math.Max(damage[1], 0.1f), $"standing {damage[0]} vs prone {damage[1]}");
            Assert.Equal("reference library: M67 grenade", rec.WarheadSource[..30]);

            // ⭐ CE-3117 — one ray per body point rated, in target order, for the map: the prone man's rays end in the wall (an
            //   obstacle at its near face, y = 4) and carry almost nothing; the standing man's head ray is clear.
            Assert.Equal(rec.Effects.Sum(x => x.BodyPoints), rec.Rays.Count);
            var proneRays = rec.Rays.Where(r => MathF.Abs(r.To.X - 1f) < 0.01f).ToList();
            Assert.Equal(2, proneRays.Count);
            Assert.All(proneRays, r =>
            {
                Assert.NotNull(r.StopAt);
                Assert.InRange(r.StopAt!.Value.Y, 3.9f, 4.4f);
                Assert.True(r.Transmission < 0.1f, $"prone ray transmission {r.Transmission}");
            });
            var head = rec.Rays.Where(r => MathF.Abs(r.To.X + 1f) < 0.01f).OrderBy(r => r.To.Z).Last();
            Assert.Null(head.StopAt);
            Assert.Equal(1f, head.Transmission);
            Assert.Equal(new Vector3(1, 6, 0), p.At);
        }

        /// <summary>
        /// ⭐ <c>CE-3237</c> (civilians B-15, DS-1) — every damage event a burst makes names who FIRED it (the notification's shooter);
        /// a burst with no shooter says unknown. ✅ Red-proof: the whole-body publish without <c>Source</c> ⇒ Null ⇒ red.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-4584</c> (AQ101 §R C, R-4227) — <b>a shell burst is fire</b>: a calm man 6 m from an 81 mm burst gets ONE near miss (the
        /// <see cref="NearMissEvent"/> the brain senses) and is stamped <see cref="UnderFire"/>, as a passing round does; 40 m off (outside 2 × the
        /// blast injury radius) nothing; the man the round STRUCK is hit, not near-missed. A civilian in range takes the same edge into
        /// <c>CivilianFearSystem</c> through <c>NearMissSensingSystem</c> — no civilian code of its own. 🔴 Red-proof: the near-miss call in
        /// <c>Assess</c> removed ⇒ no event, no stamp.
        /// </summary>
        [Fact]
        public void CE4584_ABurst_IsANearMiss_Within2xItsInjuryRadius_AndFrightensACivilianTheSameWay()
        {
            _w.RegisterEvent<NearMissEvent>();
            _w.RegisterComponent<UnderFire>();
            _w.RegisterEvent<Fdp.Toolkit.Perception.Events.SensorChangedEvent>();
            _w.RegisterEvent<Fdp.Toolkit.Perception.Events.SoundContactEvent>();
            _w.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            _w.RegisterComponent<Fdp.Toolkit.Creatures.Fear>(); _w.RegisterComponent<Fdp.Toolkit.Creatures.Home>(); _w.RegisterComponent<Fdp.Toolkit.Creatures.GroupMember>();   // ⭐ CE-4628 — his mind's shared parts
            _w.RegisterComponent<EffectState>();
            var radius = 2f * Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(_w.GetSingletonManaged<ITkbDatabase>(), Mortar).Warhead!.BlastInjuryRadiusM;
            Assert.InRange(radius, 6.5f, 39f);   // the rail's two distances sit either side of it

            var near = Soldier(6, 0);
            var far = Soldier(40, 0);
            var struck = Soldier(0.5f, 0);
            var civilian = Soldier(-6, 0);
            Fdp.Toolkit.Civilians.CivilianMind.Ensure(_w, civilian);   // ⭐ CE-4628 — CivilianState + Fear + Home + GroupMember

            _w.Bus.Publish(new DetonationNotification { Target = struck, HitX = 0f, HitY = 0f, HitZ = 0.1f, Ammo = Mortar });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetCommandBuffer()).Playback(_w);
            _w.Bus.SwapBuffers();
            var misses = _w.Bus.Read<NearMissEvent>().ToArray();

            Assert.Single(misses, m => m.Unit == near);
            Assert.True(_w.HasComponent<UnderFire>(near), "a burst 6 m off spoils his aim");
            Assert.DoesNotContain(misses, m => m.Unit == far);
            Assert.False(_w.HasComponent<UnderFire>(far), $"40 m is outside 2 × the injury radius ({radius:0.0} m)");
            Assert.DoesNotContain(misses, m => m.Unit == struck);   // a hit, not a near miss
            Assert.Single(misses, m => m.Unit == civilian);

            new Fdp.Toolkit.Perception.Systems.NearMissSensingSystem().Execute(_w, 0.016f);   // the brain's sense, as for a bullet
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetCommandBuffer()).Playback(_w);
            _w.SetSimulationTime(_w.SimulationTime + 0.1f);
            _w.Bus.SwapBuffers();
            new Fdp.Toolkit.Civilians.CivilianFearSystem().Execute(_w, 0.1f);
            Assert.True(_w.GetComponentRO<Fdp.Toolkit.Creatures.Fear>(civilian).Value > 0f, "the civilian is frightened by the same edge");
        }

        [Fact]
        public void CE3237_ABurst_NamesWhoFiredIt()
        {
            var thrower = Soldier(-30, 0);
            var near = Soldier(3, 0);
            _w.Bus.Publish(new DetonationNotification { Shooter = thrower, HitX = 0f, HitY = 0f, HitZ = 0.1f, Ammo = Grenade });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var onNear = _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.HitEntity == near).ToArray();
            Assert.NotEmpty(onNear);
            Assert.All(onNear, d => Assert.Equal(thrower, d.Source));

            var (_, _) = Burst(Grenade, new Vector3(0, 0, 0.1f), near);   // no shooter
            Assert.All(_w.Bus.Read<DamageAssessedEvent>().ToArray(), d => Assert.True(d.Source.IsNull));
        }

        /// <summary>
        /// ⭐ <c>CE-4155</c> (SR-82; §10.10) — a burst of a RETHROWN round makes damage whose <c>Source</c> is the last thrower and whose
        /// <c>OriginalSource</c> is the first; a first throw leaves <c>OriginalSource</c> Null (= the same). ✅ Red-proof: the whole-body publish without
        /// <c>OriginalSource</c> ⇒ Null ⇒ red.
        /// </summary>
        [Fact]
        public void CE4155_ARethrownBurst_NamesTheLastThrower_AndTheFirst()
        {
            var last = Soldier(-30, 0); var first = Soldier(-40, 0);
            var near = Soldier(3, 0);
            _w.Bus.Publish(new DetonationNotification { Shooter = last, OriginalShooter = first, HitX = 0f, HitY = 0f, HitZ = 0.1f, Ammo = Grenade });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var onNear = _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.HitEntity == near).ToArray();
            Assert.NotEmpty(onNear);
            Assert.All(onNear, d => Assert.Equal((last, first), (d.Source, d.OriginalSource)));

            Burst(Grenade, new Vector3(0, 0, 0.1f), near);   // no shooter at all
            Assert.All(_w.Bus.Read<DamageAssessedEvent>().ToArray(), d => Assert.True(d.OriginalSource.IsNull));
        }

        // ── W-6′ — a vehicle between the burst and a soldier stops the fragments ────────────

        [Fact]
        public void W11_AVehicleBetween_ShieldsTheSoldierBehindIt_NotTheOneBeside()
        {
            var car = _w.CreateEntity();
            _w.AddComponent(car, new SimTransform { Position = new Vector3(0, 4, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(car, new PhysicsCollider { Radius = 2f, Height = 2.5f });
            var hidden = Soldier(0, 8);
            var open = Soldier(6, 6);
            var (rec, damage) = Burst(Grenade, new Vector3(0, 0, 0.1f), hidden, open);

            Assert.Equal(0f, rec.Effects.Single(x => x.Entity == hidden).FragmentExposure);
            Assert.StartsWith("entity #", rec.Effects.Single(x => x.Entity == hidden).ShieldedBy);
            // ⭐ CE-3117 — a ray a collider stops ends at the point of the ray nearest that collider (the car's centre, y = 4; a ray
            //   that climbs to the head passes nearest a little short of it).
            Assert.All(rec.Rays.Where(r => MathF.Abs(r.To.Y - 8f) < 0.01f), r =>
            {
                Assert.Equal(0f, r.Transmission);
                Assert.InRange(r.StopAt!.Value.Y, 3.5f, 4.1f);
            });
            Assert.Equal(1f, rec.Effects.Single(x => x.Entity == open).FragmentExposure);
            Assert.Equal(0f, damage[0]);    // 8 m: beyond the M67's blast, and every fragment line ends in the car
            Assert.True(damage[1] > 20f, $"open {damage[1]}");
        }

        // ── ⭐ M1 (DESIGN_Armour_Hit_Model §3) — a burst ABOVE a hull meets its roof ─────────────

        /// <summary>
        /// ⭐ M1 — a grenade bursting just ABOVE a hull meets its thin roof (0.3 mm: the fragments defeat it); the same grenade
        /// bursting beside it meets the 50 mm side (they cannot). ⛔ Before M1 the face was horizontal, so a roof burst read the
        /// side (or the front, straight above).
        /// </summary>
        [Fact]
        public void M1_ABurstAboveAHull_MeetsItsRoof()
        {
            const long Hull = 777;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var t = new TkbTemplate("roof test hull", Hull);
            t.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000, ArmorFront = 50, ArmorSide = 50, ArmorRear = 50, ArmorTop = 0.3f });
            db.Register(t);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var hull = _w.CreateEntity();
            _w.AddComponent(hull, new SimTransform { Position = new Vector3(0, 4, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(hull, new PhysicsCollider { Radius = 2f, Height = 2.5f });
            _w.AddComponent(hull, new Health { Current = 1000f, Max = 1000f });
            _w.AddComponent(hull, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Hull) });

            var (above, dAbove) = Burst(Grenade, new Vector3(0.3f, 4, 3.0f), hull);
            var (beside, dBeside) = Burst(Grenade, new Vector3(3.0f, 4, 0.1f), hull);
            Assert.Equal(1f, above.Effects.Single(x => x.Entity == hull).FragmentArmourChance);
            Assert.True(dAbove[0] > 0f, $"above {dAbove[0]}");
            Assert.Equal(0f, beside.Effects.Single(x => x.Entity == hull).FragmentArmourChance);
            Assert.Equal(0f, dBeside[0]);
        }

        /// <summary>
        /// ⭐ <c>CE-13339</c> — a burst that HURTS a hull puts it under fire (<see cref="UnderFire"/>): that stamp is how the crew's smoke reflex tells a hit
        /// from a bump. A hull the burst cannot hurt (its armour stops the fragments) is not stamped. 🔴 Red-proof: the stamp removed ⇒ the thin hull has no UnderFire.
        /// </summary>
        [Fact]
        public void CE13339_ABurstThatHurtsAHull_PutsItUnderFire_AnUnhurtHullIsNot()
        {
            const long Thin = 790, Thick = 791;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var thin = new TkbTemplate("thin hull", Thin);
            thin.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000, ArmorFront = 0.3f, ArmorSide = 0.3f, ArmorRear = 0.3f, ArmorTop = 0.3f });
            db.Register(thin);
            var thick = new TkbTemplate("thick hull", Thick);
            thick.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 1000, ArmorFront = 500, ArmorSide = 500, ArmorRear = 500, ArmorTop = 500 });
            db.Register(thick);
            if (!_w.IsComponentTypeRegistered<UnderFire>()) _w.RegisterComponent<UnderFire>();
            var a = Hull(Thin, 0f, 4f, 1000f, 2f, 2.5f);
            var (_, dThin) = Burst(Grenade, new Vector3(3.0f, 4, 0.1f), a);
            Assert.True(dThin[0] > 0f, $"the thin hull is hurt ({dThin[0]})");
            Assert.True(_w.HasComponent<UnderFire>(a), "a hull a burst hurt is under fire");
            var b = Hull(Thick, 0f, 40f, 1000f, 2f, 2.5f);
            var (_, dThick) = Burst(Grenade, new Vector3(3.0f, 40, 0.1f), b);
            Assert.Equal(0f, dThick[0]);
            Assert.False(_w.HasComponent<UnderFire>(b), "a hull the burst could not hurt is not");
        }

        // ── ⭐ R-2019 (D-M1 + D-M2; DESIGN_Armour_Hit_Model §7.5) — area effects against vehicles ──────────────

        private const long Bomb = 6020, Pickup = 778, Mbt = 779;

        private Entity Hull(long type, float x, float y, float health, float radius, float height)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new PhysicsCollider { Radius = radius, Height = height });
            _w.AddComponent(e, new Health { Current = health, Max = health });
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2187</c> (DESIGN_Missiles_And_Ammo §3c, AD2) — a SAM's proximity burst does its damage by the fragment law alone: the
        /// Stinger's warhead (the library's <c>"Stinger warhead"</c>) bursting 4 m from a UH-60-class helicopter 300 m up hurts it badly,
        /// the same burst 20 m off much less — so a missile seduced by a flare (bursting at the flare) spares the aircraft by GEOMETRY.
        /// </summary>
        [Fact]
        public void CE2187_AStingerBurstFourMetresFromAHelicopter_HurtsIt_TwentyMetresOff_FarLess()
        {
            const long Stinger = 6030, Helicopter = 780;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            db.Register(new TkbTemplate("Stinger warhead", Stinger) { DisType = new DISEntityType { Kind = 2 } });
            var heliType = new TkbTemplate("burst test helicopter", Helicopter);
            heliType.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 800, BlastSusceptibility = 0.8f });
            db.Register(heliType);
            var near = Hull(Helicopter, 0f, 0f, 800f, 4f, 3f);
            var far = Hull(Helicopter, 200f, 0f, 800f, 4f, 3f);
            _w.GetComponentRW<SimTransform>(near).Position = new Vector3(0f, 0f, 300f);
            _w.GetComponentRW<SimTransform>(far).Position = new Vector3(200f, 0f, 300f);
            var (_, nearDamage) = Burst(Stinger, new Vector3(0f, 4f + 4f, 301.5f), near);   // 4 m outside its 4 m radius
            var (_, farDamage) = Burst(Stinger, new Vector3(200f, 24f, 301.5f), far);       // 20 m outside it
            Assert.True(nearDamage[0] >= 150f, $"4 m from the hull: {nearDamage[0]:0} of 800");
            Assert.True(farDamage[0] < nearDamage[0] / 3f, $"20 m off: {farDamage[0]:0} against {nearDamage[0]:0}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4617</c> (B-2, RS-2a; docs/designs/air-attack/DESIGN_Radar_SAM.md) — an aircraft BEYOND the terrain's edge is still hurt by
        /// a SAM's proximity burst: the radar SAM's warhead (the library's <c>"Radar SAM warhead"</c>) bursting 4 m outside a helicopter that
        /// flies 2 km past a 100 m terrain hurts it as badly as over the terrain — the exposure trace answers the world's own edge rule, and
        /// the victims come from a full query, never the terrain's grid. 🔴 Red-proof: the burst 40 m off ⇒ far less (the law, not a constant).
        /// </summary>
        [Fact]
        public void CE4617_ARadarSamBurst_HurtsAnAircraftBeyondTheTerrain_AsMuchAsOverIt()
        {
            const long RadarSam = 6050, Helicopter = 781;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            db.Register(new TkbTemplate("Radar SAM warhead", RadarSam) { DisType = new DISEntityType { Kind = 2 } });
            var heliType = new TkbTemplate("burst test helicopter", Helicopter);
            heliType.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 800, BlastSusceptibility = 0.8f });
            db.Register(heliType);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50) });
            var over = Hull(Helicopter, 0f, 0f, 800f, 4f, 3f);
            var beyond = Hull(Helicopter, 2000f, 0f, 800f, 4f, 3f);
            var off = Hull(Helicopter, 2400f, 0f, 800f, 4f, 3f);
            _w.GetComponentRW<SimTransform>(over).Position = new Vector3(0f, 0f, 300f);
            _w.GetComponentRW<SimTransform>(beyond).Position = new Vector3(2000f, 0f, 300f);
            _w.GetComponentRW<SimTransform>(off).Position = new Vector3(2400f, 0f, 300f);
            var (_, overDamage) = Burst(RadarSam, new Vector3(0f, 8f, 301.5f), over);
            var (_, beyondDamage) = Burst(RadarSam, new Vector3(2000f, 8f, 301.5f), beyond);
            var (_, offDamage) = Burst(RadarSam, new Vector3(2400f, 44f, 301.5f), off);
            Assert.True(overDamage[0] >= 150f, $"over the terrain, 4 m from the hull: {overDamage[0]:0} of 800");
            Assert.True(beyondDamage[0] >= overDamage[0] * 0.9f, $"beyond the terrain: {beyondDamage[0]:0} against {overDamage[0]:0} over it");
            Assert.True(offDamage[0] < beyondDamage[0] / 3f, $"40 m off: {offDamage[0]:0} against {beyondDamage[0]:0}");
        }

        private void VehicleTypes()
        {
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            db.Register(new TkbTemplate("Mk-82 bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } });
            var pickup = new TkbTemplate("blast test pickup", Pickup);
            pickup.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 300, ArmorFront = 5, ArmorSide = 5, ArmorRear = 5, ArmorTop = 3, BlastSusceptibility = 1f });
            db.Register(pickup);
            var mbt = new TkbTemplate("blast test MBT", Mbt);
            mbt.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 3000, ArmorFront = 600, ArmorSide = 350, ArmorRear = 200, ArmorTop = 60, BlastSusceptibility = 0f });
            db.Register(mbt);
        }

        /// <summary>
        /// ⭐⭐ R-2019 (AE1 + AE2, acceptance ①–③) — a Mk-82 bursting 20 m from a pickup in the open WRECKS it (its 16 g fragments go through
        /// the 5 mm sheet, and the blast reaches the hull); the same pickup 20 m away BEHIND a building takes no fragments and only the blast
        /// the walls pass (the closed-barrier rule a person gets); an MBT 15 m away takes nothing — no blast (susceptibility 0) and fragments
        /// that cannot pass 350 mm. ⛔ Before: the pickup took 0 (one 0.5 g fragment ≈ 2.4 mm against 5 mm; blast skipped every hull).
        /// ✅ Red-proof: blast back to "personnel only" ⇒ the open pickup's BlastDamage 0 ⇒ red; the fragment mass back to 0.5 g ⇒ its
        /// FragmentArmourChance 0 ⇒ red.
        /// </summary>
        [Fact]
        public void AE2_AMk82_WrecksAPickupInTheOpen_LessBehindABuilding_AndLeavesAnMbtUnhurt()
        {
            VehicleTypes();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(OneStoreyHouse, "range"));   // the house spans x 20–30, y 20–28
            var open = Hull(Pickup, 45f, 12f, 300f, 2f, 1.9f);
            var behind = Hull(Pickup, 25f, 32f, 300f, 2f, 1.9f);
            var tank = Hull(Mbt, 25f, -3f, 3000f, 3f, 2.4f);
            var (rec, damage) = Burst(Bomb, new Vector3(25f, 12f, 0.1f), open, behind, tank);

            var o = rec.Effects.Single(x => x.Entity == open);
            var b = rec.Effects.Single(x => x.Entity == behind);
            var t = rec.Effects.Single(x => x.Entity == tank);
            Assert.Equal(1f, o.FragmentArmourChance);                 // AE1: the bomb's fragments defeat the 5 mm sheet
            Assert.True(o.BlastDamage > 30f, $"open blast {o.BlastDamage}");   // AE2: the blast reaches a hull (0.4 of 150 at 20 m)
            Assert.True(damage[0] >= 300f, $"the open pickup took {damage[0]} of 300");
            Assert.Equal(1f, o.BlastSusceptibility);

            Assert.Equal(0f, b.FragmentExposure);                     // the house stops the fragments
            Assert.True(b.BlastBarrier < 0.1f, $"barrier {b.BlastBarrier}");   // the walls pass a few per cent of the blast
            Assert.True(b.BlastDamage < 0.2f * o.BlastDamage, $"behind {b.BlastDamage} vs open {o.BlastDamage}");
            Assert.True(damage[1] < damage[0]);

            Assert.Equal(0f, t.BlastSusceptibility);
            Assert.Equal(0f, t.BlastDamage);
            Assert.Equal(0f, t.FragmentArmourChance);                 // 13.6 mm fragments against 350 mm
            Assert.Equal(0f, damage[2]);
        }

        /// <summary>
        /// ⭐⭐ AE5 (HANDOFF_Behaviors_To_Backend_Fragments_On_Hulls; DESIGN_Armour_Hit_Model §7.7) — a hull counts the fragments that STRIKE
        /// it, each one round's damage: a pickup in the open 20 m from a Mk-82 is still destroyed; one at 120 m is HOLED, not destroyed
        /// (health left, above the 60 % mobility kill); an MBT is unhurt. The live measurement had 1 253 at 121 m (the person dose).
        /// ✅ Red-proof (run): the hull rule removed (the dose for every target) ⇒ the far pickup takes &gt; 300 ⇒ red.
        /// </summary>
        [Fact]
        public void AE5_AMk82_DestroysAPickupAt20m_OnlyHolesOneAt120m_AndLeavesAnMbtUnhurt()
        {
            VehicleTypes();
            var near = Hull(Pickup, 20f, 0f, 300f, 2.65f, 1.9f);
            var far = Hull(Pickup, 0f, 120f, 300f, 2.65f, 1.9f);
            var tank = Hull(Mbt, -20f, 0f, 3000f, 3f, 2.4f);
            var (rec, damage) = Burst(Bomb, new Vector3(0f, 0f, 0.1f), near, far, tank);

            Assert.True(damage[0] >= 300f, $"the near pickup took {damage[0]} of 300");
            Assert.True(damage[1] > 0f && damage[1] < 120f, $"the far pickup took {damage[1]}: holed, not destroyed, still mobile (60 % of 300)");
            Assert.Equal(0f, damage[2]);
            var f = rec.Effects.Single(x => x.Entity == far);
            Assert.Equal(1f, f.FragmentArmourChance);   // the fragments still defeat 5 mm — fewer of them strike
        }

        // ── ⭐⭐ CE-3203 (Building Interiors §3k.1, W-6″) — ONE fragment law, checked against the published radii ──────────

        /// <summary>
        /// ⭐⭐ CE-3203 — the numbers a SOLDIER takes are realistic: for every fragmenting round of the reference library, a standing man in
        /// the open takes a killing dose at the round's published LETHAL radius, a wounding one at its CASUALTY radius, and next to nothing at
        /// twice that; a prone man takes far less than a standing one. 🔒 User: <i>"No unrealistic numbers for soldier hitting."</i>
        /// ⛔ Before (the dose): the Mk-82's man took 1 253 at 121 m and a 155 mm's man ≈ 0 inside its 100 m casualty radius (the linear fade).
        /// The radii are public figures (FM 3-09 / FM 3-22.90 / TM 43-0001-28 class tables, rounded); a man has 100 health.
        /// ✅ Red-proof (run): a man takes a bullet's per-hit damage (no wound law) ⇒ 10 of 11 rounds fall below 30 at their lethal radius
        /// ⇒ red; a man back on the old dose ⇒ all 11 red. ⚠ The drag alone is NOT pinned here: removing it moves a man by ≤ 40 % inside
        /// twice the casualty radius, which the bands allow (measured).
        /// </summary>
        [Theory]
        [InlineData("M67 grenade", 5f, 15f)]
        [InlineData("60mm mortar HE", 15f, 28f)]
        [InlineData("81mm mortar HE", 25f, 38f)]
        [InlineData("120mm mortar HE", 40f, 75f)]
        [InlineData("105mm howitzer HE", 30f, 55f)]
        [InlineData("155mm howitzer HE", 50f, 100f)]
        [InlineData("Mk-82 bomb", 60f, 150f)]
        [InlineData("70mm rocket HE", 15f, 45f)]
        [InlineData("125mm HE-frag", 25f, 55f)]
        [InlineData("PG-7V HEAT", 2f, 5f)]   // ⭐ a shaped charge fragments only its share of the body (before: 1 014 at 5 m)
        public void W6pp_AStandingMan_IsHitAsThePublishedRadiiSay(string round, float lethalM, float casualtyM)
        {
            Assert.True(Fdp.Toolkit.Tkb.Reference.ReferenceLibrary.Shared.TryGetAmmo(round, out var ammo));
            var w = ammo.Warhead!.Dto;
            Assert.True(w.FragmentCount > 0f && w.FragmentWoundDamage > 0f && w.FragmentDragM > 0f, $"{round}: the law's inputs");
            float Man(float r, Fdp.Toolkit.Tkb.Domain.StanceId stance = Fdp.Toolkit.Tkb.Domain.StanceId.Standing)
                => AreaEffect.Fragments(w, AreaEffect.FragmentTarget.Person, AreaEffect.PersonArea(stance), r, 0f, 1f)!.Value.Damage;

            Assert.True(Man(lethalM) >= 30f, $"{round}: a man at the lethal radius {lethalM} m took {Man(lethalM):0.#}");
            Assert.InRange(Man(casualtyM), 5f, 60f);
            Assert.True(Man(2f * casualtyM) < 10f, $"{round}: a man at {2f * casualtyM} m took {Man(2f * casualtyM):0.#}");
            Assert.True(Man(casualtyM, Fdp.Toolkit.Tkb.Domain.StanceId.Prone) < 0.3f * Man(casualtyM), $"{round}: prone vs standing");
            // the hazard radius is where a standing man's expected damage falls below 1 — beyond it, nothing
            Assert.InRange(Man(w.FragmentRadiusM - 0.5f), 0.9f, 2f);
            Assert.Equal(0f, Man(w.FragmentRadiusM + 0.1f));
        }

        /// <summary>
        /// ⭐⭐ CE-3203 — the live case the user flagged, through the system: a soldier standing in the open 121 m from a Mk-82 is WOUNDED,
        /// not shredded (the dose gave 1 253); one 20 m away is killed. ✅ Red-proof (run): the person on the dose ⇒ the far man &gt; 100 ⇒ red.
        /// </summary>
        [Fact]
        public void W6pp_AMk82_KillsAManAt20m_OnlyWoundsOneAt121m()
        {
            VehicleTypes();
            var near = Soldier(20f, 0f);
            var far = Soldier(0f, 121f);
            var (rec, damage) = Burst(Bomb, new Vector3(0f, 0f, 0.1f), near, far);
            Assert.True(damage[0] >= 100f, $"the man at 20 m took {damage[0]}");
            Assert.InRange(damage[1], 1f, 60f);
            var f = rec.Effects.Single(x => x.Entity == far);
            Assert.Equal(AreaEffect.FragmentTarget.Person, f.Target);
            Assert.InRange(f.FragmentHits, 0.05f, 1.5f);   // a man that far is struck by about one fragment
        }

        // ── ⭐⭐ CE-3203 (DESIGN_Weapon_Systems §5b) — a weapon is broken by fragments and blast, configured per type ─────────

        private const long WsM2 = 600, WsJavelin = 603;

        /// <summary>The two weapon types, as NedTkbCatalog states them (§5b): area m², casing mm, health.</summary>
        private void WeaponTypes()
        {
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var m2 = new TkbTemplate("break test M2", WsM2);
            m2.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 80, ArmorFront = 1.5f, ArmorSide = 1.5f, ArmorRear = 1.5f, ArmorTop = 1.5f,
                                                        PresentedAreaM2 = 0.35f, BlastSusceptibility = 1f });
            db.Register(m2);
            var jav = new TkbTemplate("break test Javelin", WsJavelin);
            jav.AddDescriptor(new CombatPlatformDefDto { MaxHealth = 20, PresentedAreaM2 = 0.3f, BlastSusceptibility = 1f });
            db.Register(jav);
        }

        private Entity Weapon(long type, float x, float y, float health)
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Health { Current = health, Max = health });
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }

        /// <summary>
        /// ⭐⭐ CE-3203 — 🔒 User: <i>"maybe it is pretty easy to break a weapon with a shrapnel hit or blast (especially the sophisticated
        /// ones but likely also the dumb yet fragile mechanical ones)."</i> An 81 mm bomb 10 m away BREAKS a Javelin's command launch unit
        /// (no casing, 20 health — one fragment) but only damages an M2 beside it (a steel receiver, 80 health); a grenade bursting 3 m
        /// from the M2 breaks it too (its blast and a cloud of fragments); a Mk-82 121 m away leaves the M2 working. Each is struck as
        /// EQUIPMENT (its own area), not as a man.
        /// ✅ Red-proof (run): the stated area ignored (weapons hit as a man) ⇒ the M2 at 10 m takes the man's dose ⇒ destroyed ⇒ red.
        /// </summary>
        [Fact]
        public void W6pp_AShellBreaksAJavelinBesideAnM2_ThatOnlyAGrenadeAtThreeMetresBreaks()
        {
            WeaponTypes();
            var m2 = Weapon(WsM2, 10f, 0f, 80f);
            var jav = Weapon(WsJavelin, -10f, 0f, 20f);
            var (rec, damage) = Burst(Mortar, new Vector3(0f, 0f, 0.1f), m2, jav);
            Assert.Equal(AreaEffect.FragmentTarget.Equipment, rec.Effects.Single(x => x.Entity == m2).Target);
            Assert.True(damage[0] > 5f && damage[0] < 80f, $"the M2 at 10 m from an 81 mm took {damage[0]} of 80: damaged, not broken");
            Assert.True(damage[1] >= 20f, $"the Javelin at 10 m took {damage[1]} of 20: broken");

            var close = Weapon(WsM2, 3f, 30f, 80f);
            var (_, dGrenade) = Burst(Grenade, new Vector3(0f, 30f, 0.1f), close);
            Assert.True(dGrenade[0] >= 80f, $"the M2 3 m from a grenade took {dGrenade[0]} of 80");

            VehicleTypes();
            var far = Weapon(WsM2, 0f, 221f, 80f);
            var (_, dBomb) = Burst(Bomb, new Vector3(0f, 100f, 0.1f), far);
            Assert.True(dBomb[0] < 10f, $"the M2 121 m from a Mk-82 took {dBomb[0]} of 80");
        }

        /// <summary>
        /// ⭐ <c>CE-3203</c> C4 (DESIGN_Weapon_Systems §5b) — a Javelin CARRIED on a soldier's back is struck when he is: the soldier types
        /// declare <see cref="Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier"/> (an OPEN carrier — NedTkbCatalog's rifleman, the urban
        /// catalogue's soldiers), so the carry station is an exposed seat and the boarded weapon's <c>IsEmbarkedTag.Exposed</c> is 1 —
        /// <c>PhysicalPresence.IsHidden</c> does not hide it. The same 81 mm at 10 m that breaks a Javelin on the ground breaks it on his back.
        /// </summary>
        [Fact]
        public void CE3203_C4_AJavelinCarriedOnASoldiersBack_IsStruckWithHim()
        {
            WeaponTypes();
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.CarrierSeats>();
            var soldier = Soldier(10f, 0f);
            _w.AddComponent(soldier, Fdp.Toolkit.Behavior.Translators.CarrierTkbTranslator.Seats(Fdp.Toolkit.Tkb.Domain.CarrierDefDto.PersonCarrier()));
            var jav = Weapon(WsJavelin, 10f, 0f, 20f);   // carried: where he is
            Fdp.Toolkit.Behavior.Embarkation.Board(_w, jav, soldier, seat: 1);   // seat 1 = his carry station

            Assert.Equal(1, _w.GetComponentRO<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(jav).Exposed);
            Assert.False(Fdp.Toolkit.Perception.PhysicalPresence.IsHidden(_w, jav));
            var (rec, damage) = Burst(Mortar, new Vector3(0f, 0f, 0.1f), soldier, jav);
            Assert.Equal(AreaEffect.FragmentTarget.Equipment, rec.Effects.Single(x => x.Entity == jav).Target);
            Assert.True(damage[1] >= 20f, $"the carried Javelin 10 m from an 81 mm took {damage[1]} of 20: broken, as on the ground");
            Assert.True(damage[0] > 0f, "and the man carrying it is hit");
        }

        // ── W-7′ — a roof burst spares the floor below (closed barrier), not the man on the roof ──

        [Fact]
        public void W11_AMortarOnTheRoof_SparesTheRoomBelow()
        {
            _w.SetSingletonManaged(TerrainWorldParser.Parse(OneStoreyHouse, "range"));
            var below = Soldier(25, 24, 0);
            var onRoof = Soldier(27, 24, 3);
            var (rec, damage) = Burst(Mortar, new Vector3(25, 24, 3f + AreaEffect.BurstStandOffMetres), below, onRoof);

            var b = rec.Effects.Single(x => x.Entity == below);
            Assert.True(b.BlastBarrier < 0.1f, $"barrier {b.BlastBarrier}");   // 0.2 m of concrete ≈ 5 %
            Assert.Equal(0f, b.FragmentExposure);                               // a fragment does not go through a slab
            Assert.True(damage[0] < 15f, $"below {damage[0]}");
            Assert.True(damage[1] > 100f, $"on the roof {damage[1]}");
        }

        // ── W-7′ — the diffraction shadow behind a wall taller than the target ───────────────

        [Fact]
        public void W11_BehindATallWall_TheBlastIsShadowed_AndRecoversFurtherBack()
        {
            Assert.Equal(AreaEffect.ShadowFloor, AreaEffect.ShadowFactor(2f, 0f));
            Assert.Equal(1f, AreaEffect.ShadowFactor(2f, 6f));
            Assert.InRange(AreaEffect.ShadowFactor(2f, 3f), 0.6f, 0.7f);

            _w.SetSingletonManaged(new TerrainWorld
            {
                BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50),
                Prisms = new[] { Wall(new Vector2(-10, 1.5f), new Vector2(10, 1.8f), 2.0f) },
            });
            var close = Soldier(0, 2.2f, stance: StanceId.Crouched);
            var (rec, damage) = Burst(Mortar, new Vector3(0, 0, 0.1f), close);
            var c = rec.Effects.Single();
            Assert.InRange(c.BlastShadow, AreaEffect.ShadowFloor, 0.5f);       // right behind a 2 m wall
            Assert.Equal(0f, c.FragmentExposure);                               // fragments do not bend
            Assert.True(damage[0] > 0f, "a close, large burst still hurts a hidden target");
        }

        // ── W-9 — a door in the lethal radius with a clear line is breached ─────────────────

        [Fact]
        public void W11_ALockedDoorBesideTheBurst_IsBreached()
        {
            _w.SetSingletonManaged(TerrainWorldParser.Parse(OneStoreyHouse, "range"));
            var door = _w.CreateEntity();
            _w.AddComponent(door, new DoorState { State = TerrainDoorState.Locked });
            _w.SetManagedComponent(door, new TerrainObjectKey { Key = "range/R/front" });

            var (rec, _) = Burst(Mortar, new Vector3(25, 19, 0.1f));
            Assert.Equal(new[] { "range/R/front" }, rec.DoorsBreached);
            var cmd = _w.Bus.Read<DoorCommandEvent>().ToArray();
            Assert.Contains(cmd, c => c.Door == door && c.Verb == DoorVerb.Breach);
        }

        // ── what gets NO area effect ─────────────────────────────────────────────────────────

        [Fact]
        public void W11_AKineticRound_AndARemoteDetonation_GetNoAreaEffect_TheStruckEntityIsInTheBurst()
        {
            var a = Soldier(1, 1);
            var b = Soldier(2, 0);
            Assert.Null(Burst(Ball, Vector3.Zero, a).Record);                      // no warhead
            Assert.Null(Burst(0, Vector3.Zero, a).Record);                         // unknown munition
            Assert.Null(Burst(Grenade, Vector3.Zero, Entity.Null, true, a).Record); // remote: its node assessed it
            var (rec, damage) = Burst(Grenade, new Vector3(1, 1, 0.5f), a, false, a, b);
            var struck = rec.Effects.Single(x => x.Entity == a);                    // at the burst, and never its own cover
            Assert.Equal(1f, struck.FragmentExposure);
            Assert.True(damage[0] > damage[1] && damage[1] > 0f, $"struck {damage[0]}, beside {damage[1]}");
        }

        private const string OneStoreyHouse = """
            {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,60,60],"groundZ":0},"features":[
              {"type":"Feature","properties":{"kind":"building","label":"R","doors":{"front":"locked"},"building":{
                 "footprint":[[0,0],[10,0],[10,8],[0,8]],
                 "storeys":[{"height":3,"walls":[
                      {"from":[0,0],"to":[10,0],"openings":[{"kind":"door","at":4.4,"width":1.2,"doorId":"front"}]},
                      {"from":[10,0],"to":[10,8]},{"from":[10,8],"to":[0,8]},{"from":[0,8],"to":[0,0]}]}]}},
               "geometry":{"type":"Point","coordinates":[20,20]}}]}
            """;

        // ── CE-3117 — what the map draws is RECORDED state (R-226) ───────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-3117</c> (R-226) — a burst reaches the map through the RECORDER: the mirror copies it into the
        /// <see cref="DetonationTraces"/> singleton with a write that MOVES its version, so a delta frame after a keyframe that had no
        /// burst carries it, and a world restored from the two holds the burst, its rays and its sim time. ⛔ Writing through the ref
        /// <c>GetSingletonUnmanaged</c> returns would leave the version alone and this rail red: the delta would carry nothing.
        /// </summary>
        [Fact]
        public void CE3117_ABurst_ReachesARestoredWorld_ThroughAKeyframeAndADelta()
        {
            _w.SetSingletonUnmanaged(new GlobalTime { TotalTime = 12.5 });
            using var k0 = new System.IO.MemoryStream();
            var recorder = new Fdp.Core.FlightRecorder.RecorderSystem();
            using (var w = new System.IO.BinaryWriter(k0, System.Text.Encoding.UTF8, leaveOpen: true)) recorder.RecordKeyframe(_w, w, 0L);
            uint since = _w.GlobalVersion;
            _w.Tick();

            var hidden = Soldier(0, 8);
            var car = _w.CreateEntity();
            _w.AddComponent(car, new SimTransform { Position = new Vector3(0, 4, 0), Rotation = Quaternion.Identity });
            _w.AddComponent(car, new PhysicsCollider { Radius = 2f, Height = 2.5f });
            var (rec, _) = Burst(Grenade, new Vector3(0, 0, 0.1f), hidden);
            CombatTraceSystem.MirrorDetonations(_w, DetonationLog.Peek(_w)!, 12.5);
            using var d1 = new System.IO.MemoryStream();
            using (var w = new System.IO.BinaryWriter(d1, System.Text.Encoding.UTF8, leaveOpen: true)) recorder.RecordDeltaFrame(_w, since, w, 0L);

            using var restored = NewWorld();
            var playback = new Fdp.Core.FlightRecorder.PlaybackSystem();
            k0.Position = 0; d1.Position = 0;
            using (var r = new System.IO.BinaryReader(k0)) playback.ApplyFrame(restored, r);
            Assert.False(restored.HasSingletonUnmanaged<DetonationTraces>() && restored.GetSingletonUnmanaged<DetonationTraces>().Count > 0,
                "the keyframe was taken before the burst");
            using (var r = new System.IO.BinaryReader(d1)) playback.ApplyFrame(restored, r);

            Assert.True(restored.HasSingletonUnmanaged<DetonationTraces>(), "the delta carried the traces");
            var t = restored.GetSingletonUnmanaged<DetonationTraces>();
            Assert.Equal(1, t.Count);
            var burst = t.SlotsRO()[0];
            Assert.Equal(12.5, burst.Time);
            Assert.Equal(new Vector3(0, 0, 0.1f), burst.Burst);
            Assert.Equal(rec.FragmentRadius, burst.FragmentRadius);
            Assert.Equal(Math.Min(rec.Rays.Count, DetonationTraces.RaysPerBurst), burst.RayCount);
            Assert.All(burst.RaysRO().ToArray(), ray => Assert.Equal(1, ray.HasStop));   // every line to the hidden man ends in the car
            Assert.Equal(12.5, restored.GetSingletonUnmanaged<GlobalTime>().TotalTime);    // the clock the gizmo ages it against
        }

        /// <summary>
        /// ⭐ <c>CE-3117</c> — a shot is mirrored while it flies (dashed on the map, no end) and its end is mirrored when it ends;
        /// a mirror with nothing new adds nothing.
        /// </summary>
        [Fact]
        public void CE3117_AShot_IsTracedInFlight_ThenItsEnd_AndAnIdleMirrorAddsNothing()
        {
            var log = ShotLog.For(_w);
            var shot = log.Add(new ShotRecord { Muzzle = new Vector3(0, 0, 1.5f), Aim = new Vector3(0, 50, 1.5f) });
            CombatTraceSystem.MirrorShots(_w, log, 3.0);
            var flying = _w.GetSingletonUnmanaged<ShotTraces>().SlotsRO()[0];
            Assert.Equal(ShotOutcome.InFlight, flying.Outcome);
            Assert.Equal(0, flying.HasEnd);
            Assert.Equal(new Vector3(0, 50, 1.5f), flying.End);

            ShotLog.End(shot, ShotOutcome.Hit, 7u, new Vector3(0, 20, 1.4f));
            CombatTraceSystem.MirrorShots(_w, log, 3.1);
            var hit = _w.GetSingletonUnmanaged<ShotTraces>().SlotsRO()[0];
            Assert.Equal(ShotOutcome.Hit, hit.Outcome);
            Assert.Equal(1, hit.HasEnd);
            Assert.Equal(new Vector3(0, 20, 1.4f), hit.End);
            Assert.Equal(3.0, hit.Time);   // stamped when it was fired, not when it ended

            CombatTraceSystem.MirrorShots(_w, log, 3.2);   // nothing new: no second slot
            Assert.Equal(1, _w.GetSingletonUnmanaged<ShotTraces>().Count);
            Assert.Equal(1L, _w.GetSingletonUnmanaged<ShotTraces>().NextSeq);
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c (R-271) — a passenger inside an ENCLOSED vehicle at the burst takes no blast (the hull takes it,
        /// and if the vehicle dies the passenger dies with it); one on an OPEN cabin is hit like anyone. 📄 DESIGN_Entity_Interactions §7.2a.</summary>
        [Fact]
        public void CE3110_I2c_ABlast_SparesAnEnclosedPassenger_NotAnExposedOne()
        {
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var enclosed = Soldier(10f, 10f);
            _w.AddComponent(enclosed, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { Exposed = 0 });
            var exposed = Soldier(10.5f, 10f);
            _w.AddComponent(exposed, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { Exposed = 1 });

            var (_, damage) = Burst(Grenade, new Vector3(10f, 11f, 0f), enclosed, exposed);

            Assert.Equal(0f, damage[0]);
            Assert.True(damage[1] > 0f, "an exposed passenger is hit like anyone");
        }
    
        // ── ⭐⭐ CE-3212 (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md §10 S3) — fragments land on the parts ───────────

        private const long SmallFrag = 6900, SoldierType = 6901, CivilianType = 6902;

        /// <summary>A grenade-like warhead whose fragments carry 3.5 mm of penetration (a 5 mm vest defeats them: ArmorModel's ramp starts at 0.8 × the armour), no drag.</summary>
        private void RegisterS3Types()
        {
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var frag = new TkbTemplate("S3 test frag", SmallFrag) { DisType = new DISEntityType { Kind = 2 } };
            frag.AddDescriptor(new WarheadDto { Kind = WarheadKind.Fragmentation, ExplosiveKg = 0.2f, FragmentRadiusM = 30f, FragmentCount = 800f,
                                                FragmentHitDamage = 5f, FragmentWoundDamage = 20f, FragmentPenetrationMm = 3.5f });
            db.Register(frag);
            db.Register(new TkbTemplate("S3 soldier", SoldierType) { DisType = new DISEntityType { Kind = 3, Domain = 1, Category = DisCodes.LifeFormCategory.Army } });
            db.Register(new TkbTemplate("S3 civilian", CivilianType) { DisType = new DISEntityType { Kind = 3, Domain = 1 } });
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.TkbIdentity>())
                _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
        }

        private Entity Typed(long type, float x, float y)
        {
            var e = Soldier(x, y);
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
            return e;
        }

        /// <summary>The fragment damage events <paramref name="e"/> took in the last burst, by part (255 = whole body).</summary>
        private System.Collections.Generic.Dictionary<byte, float> PartsOf(Entity e)
            => _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.HitEntity == e)
                 .GroupBy(d => d.HasBodyPart != 0 ? d.BodyPart : (byte)255).ToDictionary(g => g.Key, g => g.Sum(d => d.TotalDamage));

        /// <summary>
        /// ⭐⭐ <c>CE-3212</c> (S3-1, S3-3, S3-4) — an UNARMOURED man takes exactly the calibrated law's total (hits × per-hit × exposure),
        /// now as one event PER PART — the head, the torso and the limbs all struck by a burst to his side.
        /// </summary>
        [Fact]
        public void CE3212_AnUnarmouredMan_TakesTheLawsTotal_SpreadOverHisParts()
        {
            RegisterS3Types();
            var man = Typed(CivilianType, 5, 0);
            var (rec, damage) = Burst(SmallFrag, new Vector3(0, 0, 0.1f), man);
            var fx = rec.Effects.Single(x => x.Entity == man);
            var (w, _, _) = Fdp.Toolkit.Tkb.Parameters.ParameterResolver.Warhead(_w.GetSingletonManaged<ITkbDatabase>(), SmallFrag);
            float expected = fx.FragmentHits * AreaEffect.FragmentHit(w!, AreaEffect.FragmentTarget.Person, fx.Distance).Damage * fx.FragmentExposure;
            Assert.True(expected > 1f, $"the burst should hurt him: {expected}");
            Assert.Equal(expected, damage[0], 2);
            var parts = PartsOf(man);
            Assert.DoesNotContain((byte)255, parts.Keys);   // no blast, so every event names its part
            Assert.True(parts.Count >= 8, $"parts struck: {string.Join(",", parts.Keys)}");
            Assert.True(parts[Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso] > parts[Fdp.Toolkit.Physics.BodyParts.PersonPart.ForearmL],
                "his torso presents more than a forearm");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3212</c> (S3-2) — a SOLDIER's vest (5 mm, the Soldier profile) stops 3.5 mm fragments on his torso; a civilian beside him
        /// takes them. His limbs, open, take the same as hers. 🔴 Red-proof: the whole-body law gave both the same.
        /// </summary>
        [Fact]
        public void CE3212_TheVest_StopsFragmentsOnTheTorso_TheLimbsAreOpen()
        {
            RegisterS3Types();
            var soldier = Typed(SoldierType, 5, 0.3f);
            var civilian = Typed(CivilianType, 5, -0.3f);
            var (_, damage) = Burst(SmallFrag, new Vector3(-10, 0, 1.2f), soldier, civilian);   // from behind them, level with the vest
            var s = PartsOf(soldier);
            var c = PartsOf(civilian);
            Assert.True(damage[0] < damage[1], $"soldier {damage[0]} vs civilian {damage[1]}");
            Assert.False(s.ContainsKey(Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso));   // the vest's rear plate
            Assert.True(c[Fdp.Toolkit.Physics.BodyParts.PersonPart.Torso] > 0f);
            Assert.Equal(c[Fdp.Toolkit.Physics.BodyParts.PersonPart.ThighL], s[Fdp.Toolkit.Physics.BodyParts.PersonPart.ThighL], 1);
        }

        /// <summary>
        /// ⭐ <c>CE-3219</c> (civilians B-1, CV-6; DESIGN_Civilians_And_Crowd_Control §7.3) — a STUN burst stuns a man near it (no damage), for
        /// less the farther he stands, and nobody past its reach.
        /// </summary>
        [Fact]
        public void CE3219_AStunBurst_StunsTheNearMan_LongerThanTheFarOne_AndNobodyBeyond()
        {
            const long StunGrenade = 6041;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var stun = new TkbTemplate("stun grenade", StunGrenade) { DisType = new DISEntityType { Kind = 2 } };
            stun.AddDescriptor(new WarheadDto { Kind = WarheadKind.Stun, BlastLethalRadiusM = 1f, BlastInjuryRadiusM = 10f, EffectSeconds = 8f });
            db.Register(stun);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50) });
            var near = Soldier(2, 0);
            var far = Soldier(7, 0);
            var beyond = Soldier(20, 0);

            _w.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = StunGrenade });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var hits = _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.Effect == HitEffect.Stun).ToArray();

            float Seconds(Entity e) => hits.Where(d => d.HitEntity == e).Sum(d => d.EffectSeconds);
            Assert.True(Seconds(near) > Seconds(far), $"near {Seconds(near)} s, far {Seconds(far)} s");
            Assert.True(Seconds(far) > 0f, "a man inside the reach is stunned");
            Assert.Equal(0f, Seconds(beyond));
            Assert.All(hits, d => Assert.Equal(0f, d.TotalDamage));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3930</c> (unreal-ig's blast-knockdown note; 🔒 user 2026-12-30) — A LETHAL BURST THROWS THE MEN NEAR IT DOWN: inside the knockdown ring (default 2 × the
        /// blast injury radius) a man is knocked down (<see cref="HitEffect.Push"/>) longer the closer, never shorter than the shocked rise; beyond it nobody; a STUN
        /// burst throws nobody (it stuns). 🔴 Red-proofs (compiling): the knockdown step out ⇒ nobody down · the rise floor dropped ⇒ the far man under 5 s.
        /// </summary>
        [Fact]
        public void CE3930_ALethalBurst_KnocksTheMenNearItDown_LongerTheCloser_NeverUnderTheShockedRise()
        {
            const long Bomb = 6091, Stun = 6092;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var bomb = new TkbTemplate("test bomb", Bomb) { DisType = new DISEntityType { Kind = 2 } };
            bomb.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, ExplosiveKg = 2f, BlastLethalRadiusM = 2f, BlastInjuryRadiusM = 6f, BlastLethalDamage = 100f });
            db.Register(bomb);
            var stun = new TkbTemplate("test stun", Stun) { DisType = new DISEntityType { Kind = 2 } };
            stun.AddDescriptor(new WarheadDto { Kind = WarheadKind.Stun, ExplosiveKg = 0.2f, BlastLethalRadiusM = 1f, BlastInjuryRadiusM = 6f, EffectSeconds = 5f });
            db.Register(stun);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50) });
            var near = Soldier(4, 0);      // inside the injury radius: hurt, and down
            var mid = Soldier(9, 0);       // beyond the injury radius, inside 2 × it: unhurt, and down
            var beyond = Soldier(14, 0);   // past the ring

            SimDuration Down(long ammo, Entity e)
            {
                _w.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = ammo });
                _w.Bus.SwapBuffers();
                _sys.Execute(_w, 0.016f);
                _w.Bus.SwapBuffers();
                var pushes = _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.Effect == HitEffect.Push && d.HitEntity == e).ToArray();
                return pushes.Length == 0 ? default : pushes.Max(d => d.EffectSeconds);
            }
            var (n, m, b) = (Down(Bomb, near), Down(Bomb, mid), Down(Bomb, beyond));
            Assert.True(n > m, $"near {(double)n} s, mid {(double)m} s");
            Assert.True((double)m >= AreaEffectSystem.ShockRiseSeconds - 1e-3, $"the far man still gets the whole shocked rise: {(double)m} s");
            Assert.Equal(0.0, (double)b);
            Assert.Equal(0.0, (double)Down(Stun, near));   // ⛔ a stun burst stuns; it throws nobody

            // ⭐ and unsteady after the rise: stunned UnsteadySeconds past his knockdown
            _w.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0.1f, Ammo = Bomb });
            _w.Bus.SwapBuffers(); _sys.Execute(_w, 0.016f); _w.Bus.SwapBuffers();
            var onMid = _w.Bus.Read<DamageAssessedEvent>().ToArray().Where(d => d.HitEntity == mid).ToArray();
            double push = onMid.Where(d => d.Effect == HitEffect.Push).Max(d => (double)d.EffectSeconds);
            double stunned = onMid.Where(d => d.Effect == HitEffect.Stun).Max(d => (double)d.EffectSeconds);
            Assert.Equal(push + AreaEffectSystem.UnsteadySeconds, stunned, 3);
        }

        /// <summary>⭐ <c>CE-4654</c> D-3 (user 2026-11-18: the trigger man is MAIMED, not killed) — an AP mine's burst leaves the man standing on it
        /// at 0.75 of his incapacitation line, the damage on his two shins; a man 3 m off still gets the ordinary blast. 📐 Before: the
        /// whole-body blast killed him (mf-strike-and-halt, Health 0).</summary>
        [Fact]
        public void CE4654_AnApMine_MaimsTheManOnIt_HisLegs_Alive_AndTheManNearbyGetsTheOrdinaryBlast()
        {
            long Ap = Fdp.Toolkit.Terrain.Minefields.MunitionAntiPersonnel;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var mine = new TkbTemplate("AP mine", Ap) { DisType = new DISEntityType { Kind = 2 } };
            mine.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, ExplosiveKg = 0.2f, BlastLethalDamage = 400f, BlastLethalRadiusM = 1.5f, BlastInjuryRadiusM = 6f });
            db.Register(mine);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50) });
            var onIt = Soldier(0.3f, 0f);
            var near = Soldier(3f, 0f);

            _w.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0f, Ammo = Ap });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var hits = _w.Bus.Read<DamageAssessedEvent>().ToArray();

            var his = hits.Where(d => d.HitEntity == onIt).ToArray();
            Assert.Equal(100f - 0.75f * 30f, his.Sum(d => d.TotalDamage), 3);   // left at 22.5: under the 30 % line, alive
            Assert.All(his, d => Assert.True(d.HasBodyPart == 1 && (d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinL || d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinR), $"part {d.BodyPart}"));
            Assert.True(hits.Where(d => d.HitEntity == near).Sum(d => d.TotalDamage) > 0f, "the man nearby: the ordinary blast");
        }

        /// <summary>⭐ <c>CE-4654</c> D-3, terrain's review #2 — an ENCLOSED passenger nearer the burst than the man on the mine is never taken for
        /// the trigger man (a body inside a hull never stood on it): the man on the mine is still maimed. 🔴 Red-proof: no hidden skip in
        /// <c>TriggerManOf</c> ⇒ the passenger is "maimed" and the man on the mine gets the ordinary blast.</summary>
        [Fact]
        public void CE4654_AnEnclosedPassenger_NearerTheBurst_IsNotTheTriggerMan()
        {
            var aboard = Soldier(0.1f, 0f);
            var onIt = Soldier(0.4f, 0f);
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            _w.AddComponent(aboard, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { Exposed = 0 });
            Assert.Equal(onIt, AreaEffectSystem.TriggerManOf(_w, Vector3.Zero));
        }

        /// <summary>⭐ <c>CE-4654</c> D-3 (behaviors' answer #1) — the burst NAMES its trigger man (<c>DetonationNotification.TriggeredBy</c>, filled by the mine
        /// trigger): HE is maimed even when another man stands nearer the mine, and the nearer one gets the ordinary blast. 🔴 Red-proof: the area effect
        /// ignoring <c>TriggeredBy</c> (the nearest-person guess) ⇒ the nearer man is maimed ⇒ red.</summary>
        [Fact]
        public void CE4654_TheNamedTriggerMan_IsMaimed_NotTheManNearerTheMine()
        {
            long Ap = Fdp.Toolkit.Terrain.Minefields.MunitionAntiPersonnel;
            var db = (TkbDatabase)_w.GetSingletonManaged<ITkbDatabase>();
            var mine = new TkbTemplate("AP mine", Ap) { DisType = new DISEntityType { Kind = 2 } };
            mine.AddDescriptor(new WarheadDto { Kind = WarheadKind.HighExplosive, ExplosiveKg = 0.2f, BlastLethalDamage = 400f, BlastLethalRadiusM = 1.5f, BlastInjuryRadiusM = 6f });
            db.Register(mine);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50) });
            var nearer = Soldier(0.1f, 0f);
            var stepper = Soldier(0.6f, 0f);

            _w.Bus.Publish(new DetonationNotification { HitX = 0, HitY = 0, HitZ = 0f, Ammo = Ap, TriggeredBy = stepper });
            _w.Bus.SwapBuffers();
            _sys.Execute(_w, 0.016f);
            _w.Bus.SwapBuffers();
            var hits = _w.Bus.Read<DamageAssessedEvent>().ToArray();

            var his = hits.Where(d => d.HitEntity == stepper).ToArray();
            Assert.Equal(100f - 0.75f * 30f, his.Sum(d => d.TotalDamage), 3);
            Assert.All(his, d => Assert.True(d.HasBodyPart == 1 && (d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinL || d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinR), $"part {d.BodyPart}"));
            Assert.DoesNotContain(hits.Where(d => d.HitEntity == nearer), d => d.HasBodyPart == 1 && (d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinL || d.BodyPart == Fdp.Toolkit.Physics.BodyParts.PersonPart.ShinR) && d.TotalDamage == 100f - 0.75f * 30f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3583</c> / <c>CE-13020</c> — what a closed barrier weighs against a BLAST is the crossing's fragment resistance UNLESS its material names a <c>blastResistanceMmRhaPerM</c>: every material of the shared
        /// library without the field gives the number it always did, bit for bit; <c>log-earth</c> (the dugout roof) gives 800 mm per metre of path, so 0.7 m leaves e^(−5.6) of the blast.
        /// 🔴 Red-proof: the field ignored ⇒ log-earth = its 84 mm fragment loss ⇒ 0.43 transmitted; the field applied to every material ⇒ a plain one changes.
        /// </summary>
        [Fact]
        public void CE3583_TheBlastResistanceOfAClosedBarrier_IsItsFragmentResistance_UnlessTheMaterialSaysOtherwise()
        {
            var lib = TerrainMaterialLibrary.Shared;
            int plain = 0;
            foreach (var name in new[] { "concrete", "brick", "timber", "sandbags", "door-wood", "earth-berm", "glass", "steel" })
            {
                if (!lib.TryGet(name, out var m)) continue;
                var c = new TraceCrossing(0.5f, 0.3f, m.ResistanceMmRhaPerMetre * 0.3f, 3f, true, "panel", "x", name, "B", 0);
                Assert.Null(m.BlastResistanceMmRhaPerMetre);
                Assert.Equal(c.Loss, AreaEffect.BlastResistanceOf(c));                                            // bit-identical
                Assert.Equal(AreaEffect.BarrierTransmission(c.Loss), AreaEffect.ClosedBarrierTransmission(new System.Collections.Generic.List<TraceCrossing> { c }));
                plain++;
            }
            Assert.True(plain >= 3, "the library's plain materials were checked");
            Assert.True(lib.TryGet("log-earth", out var roof));
            Assert.Equal(120f, roof.ResistanceMmRhaPerMetre);            // fragments: like timber
            var r = new TraceCrossing(0.5f, 0.7f, 120f * 0.7f, 0.7f, true, "wall", "dugout-roof/x", "log-earth", null, 0);
            Assert.Equal(800f * 0.7f, AreaEffect.BlastResistanceOf(r), 3);
            Assert.True(AreaEffect.BarrierTransmission(AreaEffect.BlastResistanceOf(r)) < 0.005f);
            // an OPEN crossing is never a closed barrier, whatever its material says
            Assert.Equal(1f, AreaEffect.ClosedBarrierTransmission(new System.Collections.Generic.List<TraceCrossing> { r with { ClosedBarrier = false } }));
        }
}
}
