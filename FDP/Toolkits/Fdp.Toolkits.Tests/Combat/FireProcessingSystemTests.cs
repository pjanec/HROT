using System.Linq;
using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Replication.Components;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// Unit tests for <see cref="FireProcessingSystem"/> after BS1-T007 / PACK-P003 refactor.
    ///
    /// The system now consumes <see cref="WeaponFireIntent"/> carrying local ECS
    /// <see cref="Entity"/> handles (PACK-P003) instead of resolving via NetworkEntityMap.
    /// After spawning the bullet it publishes a <see cref="WeaponFireNotification"/>.
    /// </summary>
    public class FireProcessingSystemTests : IDisposable
    {
        private readonly EntityRepository    _world;
        private readonly FireProcessingSystem _sys;

        public FireProcessingSystemTests()
        {
            _world = new EntityRepository();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<WeaponState>();
            _world.RegisterComponent<BallisticProjectile>();
            _world.RegisterComponent<PhysicsCollider>();
            _world.RegisterComponent<NetworkAuthority>();
            _world.RegisterEvent<WeaponFireIntent>();
            _world.RegisterEvent<WeaponFireNotification>();

            _sys = new FireProcessingSystem();
        }

        public void Dispose()
        {
            _world.Dispose();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private Entity SpawnShooter(Vector3 position, float muzzleVelocity = 800f)
        {
            var entity = _world.CreateEntity();
            _world.AddComponent(entity, new SimTransform { Position = position, Rotation = Quaternion.Identity });
            _world.AddComponent(entity, new WeaponState  { MuzzleVelocity = muzzleVelocity, Ammo = 10 });
            return entity;
        }

        private Entity SpawnShooterNonAuthoritative(Vector3 position, float muzzleVelocity = 800f)
        {
            var entity = _world.CreateEntity();
            _world.AddComponent(entity, new SimTransform { Position = position, Rotation = Quaternion.Identity });
            _world.AddComponent(entity, new WeaponState  { MuzzleVelocity = muzzleVelocity, Ammo = 10 });
            // Remote owner: primary owner ID differs from the local node ID.
            _world.AddComponent(entity, new NetworkAuthority(primaryOwnerId: 2, localNodeId: 1));
            return entity;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = 1e-3f)
            => Assert.True(Vector3.Distance(expected, actual) < tolerance, $"expected {expected}, got {actual}");

        /// <summary>⭐ Buildings §3d P2 (R-217; AQ85 §D's first half) — the shot flies along the SIGHT line: eye height of the
        /// shooter's LOGICAL stance to half the target's collider height (a vehicle), else half its eye height (a soldier).</summary>
        [Fact]
        public void R217_TheShot_FliesFromTheShootersEye_ToTheMiddleOfTheTargetsSilhouette()
        {
            _world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            var shooter = SpawnShooter(new Vector3(0f, 0f, 3f));                                   // on an upper floor
            _world.AddComponent(shooter, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Prone });
            var vehicle = SpawnTarget(new Vector3(50f, 0f, 0f));
            _world.AddComponent(vehicle, new PhysicsCollider { Radius = 2f, Height = 2.4f });

            PublishIntent(shooter, vehicle);
            _sys.Execute(_world, 0.016f);

            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
            {
                var eye = new Vector3(0f, 0f, 3f + Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightProne);
                var dir = Vector3.Normalize(new Vector3(50f, 0f, 1.2f) - eye);
                AssertNear(eye + dir * CombatConstants.MuzzleOffsetMeters, _world.GetComponent<SimTransform>(e).Position);
                AssertNear(dir * 800f, _world.GetComponent<SimVelocity>(e).Linear, 1e-2f);
                return;
            }
            Assert.Fail("No bullet entity found.");
        }

        /// <summary>⭐ T-4 — the fire chain writes the round's record with the inputs it fired with.</summary>
        /// <summary>A 0.9 m sill (a wall) across the line at x ∈ [10, 10.5].</summary>
        private void SillWorld()
        {
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();   // idempotent
            var min = new Vector2(10f, -5f); var max = new Vector2(10.5f, 5f);
            _world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
            {
                BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50),
                Prisms = new[] { new Fdp.Toolkit.Terrain.TerrainPrism
                {
                    Kind = Fdp.Toolkit.Terrain.TerrainPrismKind.Wall,
                    Footprint = new[] { min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y) },
                    BaseZ = 0, TopZ = 0.9f, Min = min, Max = max,
                } },
            });
        }

        private Vector3 FlightOfTheRound()
        {
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
                return Vector3.Normalize(_world.GetComponent<SimVelocity>(e).Linear);
            Assert.Fail("No bullet entity found.");
            return default;
        }

        /// <summary>Where the round aims at <paramref name="x"/>, from a standing eye at the origin: the flight line's height there.</summary>
        private float AimHeightAt(float x)
        {
            var d = FlightOfTheRound();
            return Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding + d.Z / d.X * x;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3136</c> P-2 (D1, revised by the user) — a crouched man behind a 0.5 m-thick CONCRETE sill 0.9 m high: his middle
        /// (0.6 m) is hidden and a round cannot go through, so it aims at the middle of what the shooter SEES — halfway between the
        /// lowest visible height (≈ 0.79 m, where the line clears the sill's far edge) and his top (≈ 1.0 m) ⇒ ≈ 0.89 m.
        /// 🔴 Red-proofs: the original aim (0.6 m) met the concrete (G1); the first P-2 build aimed at his crown (1.0 m) — 🔒 user:
        /// <i>"aiming at highest point meant we wont hit"</i>.
        /// </summary>
        [Fact]
        public void P2_ACrouchedManBehindAConcreteSill_IsAimedAtTheMiddleOfWhatTheShooterSees()
        {
            _world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            SillWorld();
            var shooter = SpawnShooter(Vector3.Zero);                                   // standing eye 1.7 m
            var target  = SpawnTarget(new Vector3(12f, 0f, 0f));
            _world.AddComponent(target, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            float eye = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding;
            float lowestSeen = eye - 0.8f * 12f / 10.5f;                                  // the line just clears (10.5, 0.9)
            float top = 1.0f * Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched;    // BodyProfile's crouched top = the eye (R-246)
            float expected = 0.5f * (lowestSeen + top);
            Assert.InRange(AimHeightAt(12f), expected - 0.01f, expected + 0.01f);   // the visible edge is bisected to ≈ 1 cm
        }

        /// <summary>
        /// ⭐ <c>CE-3136</c> P-2 (D1, revised) — the same man behind a thin WOODEN fence (5 cm of fence-wood ⇒ 3 mm RHA against the
        /// light round's 5 mm): the shooter cannot see his middle, but a round goes through, so it aims at the MIDDLE. 🔒 User:
        /// <i>"if the body is hidden behind a weak penetrable obstacle, we could aim to body center"</i>.
        /// </summary>
        [Fact]
        public void P2_BehindAWeakFence_TheRoundAimsAtTheMiddle_Through_It()
        {
            _world.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            Assert.True(Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.TryGet("fence-wood", out var wood));
            var min = new Vector2(10f, -5f); var max = new Vector2(10.05f, 5f);
            _world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld
            {
                BoundsMin = new Vector2(-50, -50), BoundsMax = new Vector2(50, 50),
                Prisms = new[] { new Fdp.Toolkit.Terrain.TerrainPrism
                {
                    Kind = Fdp.Toolkit.Terrain.TerrainPrismKind.Wall, Material = wood,
                    Footprint = new[] { min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y) },
                    BaseZ = 0, TopZ = 0.9f, Min = min, Max = max,
                } },
            });
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(12f, 0f, 0f));
            _world.AddComponent(target, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = Fdp.Toolkit.Tkb.Domain.StanceId.Crouched });

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            float chest = AimPoint.Middle(_world, target, out _, out _).Z;   // ⭐ CE-2325 — his chest, through the fence
            Assert.Equal(chest, AimHeightAt(12f), 2);
        }

        /// <summary>⭐ <c>CE-3136</c> P-2 — with terrain resident but nothing in the way, the round still aims at the MIDDLE (as-built
        /// refinement of D1: a target in the open keeps today's aim, so existing engagements do not move).</summary>
        [Fact]
        public void P2_ATargetInTheOpen_KeepsTheMiddleAim()
        {
            SillWorld();
            var shooter = SpawnShooter(new Vector3(0f, 20f, 0f));                       // beside the sill, nothing between
            var target  = SpawnTarget(new Vector3(12f, 20f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var eye = new Vector3(0f, 20f, Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding);
            var mid = AimPoint.Middle(_world, target, out _, out _);   // ⭐ CE-2325 — his chest
            AssertNear(Vector3.Normalize(mid - eye), FlightOfTheRound(), 1e-3f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2326</c> (R-3030; Peek and Fire §11.6a) — a blind burst at a REMEMBERED man is aimed as at his body there: last seen
        /// crouched behind the concrete sill, the round aims ⭐ CE-2570 at least <see cref="AimPoint.OverCoverMetres"/> over the sill's top
        /// edge (where his head comes up — 🔒 user, 2026-12-15: "they should keep firing at his exposed position"), ⛔ not the middle of the
        /// thin band that showed (≈ 0.89 m, a hand over the sill: half the rounds struck it — the rule before CE-2570), not his chest, not the
        /// spot; last seen standing in the open, at his chest. A plain point (no stance) still flies to the point.
        /// </summary>
        [Fact]
        public void CE2326_ABlindBurstAtARememberedMan_IsAimedAsAtTheBodyLastSeenThere()
        {
            SillWorld();
            var crouched = (byte)(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched + 1);
            var standing = (byte)(Fdp.Toolkit.Tkb.Domain.StanceId.Standing + 1);
            float eye = Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding;

            Vector3 Fly(Vector3 from, Vector3 spot, byte stance)
            {
                foreach (var e in _world.Query().With<BallisticProjectile>().Build()) _world.DestroyEntity(e);
                var shooter = SpawnShooter(from);
                _world.Bus.Publish(new WeaponFireIntent { Shooter = shooter, AtPoint = true, TargetPoint = spot, BodyStance = stance });
                _world.Bus.SwapBuffers();
                _sys.Execute(_world, 0.016f);
                return FlightOfTheRound();
            }

            // behind the sill, crouched ⇒ over the sill's top edge (CE-2570), never lower than the middle of the band that showed
            var d = Fly(Vector3.Zero, new Vector3(12f, 0f, 0f), crouched);
            float lowestSeen = eye - 0.8f * 12f / 10.5f;
            float top = 1.0f * Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightCrouched;
            float want = System.MathF.Max(0.5f * (lowestSeen + top), lowestSeen + AimPoint.OverCoverMetres);
            Assert.InRange(eye + d.Z / d.X * 12f, want - 0.01f, want + 0.01f);

            // in the open, standing ⇒ his chest
            float chest = AimPoint.Chest(Fdp.Toolkit.Physics.BodyParts.PersonBody.PoseOf(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, armed: true,
                Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, down: false)).Z;
            AssertNear(Vector3.Normalize(new Vector3(12f, 20f, chest) - new Vector3(0f, 20f, eye)), Fly(new Vector3(0f, 20f, 0f), new Vector3(12f, 20f, 0f), standing));

            // a plain point ⇒ the point
            AssertNear(Vector3.Normalize(new Vector3(12f, 20f, 1f) - new Vector3(0f, 20f, eye)), Fly(new Vector3(0f, 20f, 0f), new Vector3(12f, 20f, 1f), 0));
        }

        [Fact]
        public void T4_EveryRound_IsRecordedInTheShotLog_WithItsInputs()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));
            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);
            var shot = Assert.Single(ShotLog.Peek(_world)!.Recent(10));
            Assert.Equal(shooter, shot.Shooter);
            Assert.Equal(target, shot.Target);
            Assert.Equal(ShotOutcome.InFlight, shot.Outcome);
            Assert.Equal(CombatConstants.DefaultBulletDamage, shot.Damage);
            Assert.Contains("unknown munition", shot.PenetrationSource);
            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) Assert.Equal(e, shot.Bullet);
        }

        /// <summary>⭐ Air Ops slice 4 (docs/designs/air-attack/DESIGN_Air_Operations.md §8, A4) — an AIRCRAFT's bomb leaves from the body
        /// with the carrier's velocity plus 1 m/s down and falls (Arc), whatever it was aimed at; a GROUND shooter that is moving keeps
        /// today's round exactly (its muzzle speed along the aim line, nothing of its own velocity).</summary>
        [Fact]
        public void A4_AnAircraftsBomb_KeepsItsVelocity_AGroundShotDoesNot()
        {
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var plane = new Fdp.Interfaces.TkbTemplate("plane", 9405);
            plane.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bomb, AmmoGuid = 9022, InitialAmmunition = 4, DamagePerHit = 1200 } } });
            db.Register(plane);
            var bomb = new Fdp.Interfaces.TkbTemplate("bomb", 9022);
            bomb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto
                { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, Indirect = true, BlastInjuryRadiusM = 20f, BlastLethalRadiusM = 8f, BlastLethalDamage = 1000f });
            db.Register(bomb);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var carrier = new Vector3(150f, 0f, 0f);
            var aircraft = SpawnShooter(new Vector3(0f, 0f, 300f));
            _world.AddComponent(aircraft, new SimVelocity { Linear = carrier });
            _world.AddComponent(aircraft, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.FixedWing });
            _world.AddComponent(aircraft, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(9405) });
            PublishIntent(aircraft, SpawnTarget(new Vector3(900f, 40f, 0f)));
            _sys.Execute(_world, 0.016f);

            var round = Assert.Single(Rounds());
            AssertNear(carrier + new Vector3(0f, 0f, -Fdp.Toolkit.Combat.BombBallistics.EjectMps), _world.GetComponent<SimVelocity>(round).Linear);
            AssertNear(new Vector3(0f, 0f, 300f), _world.GetComponent<SimTransform>(round).Position);   // from the body, not an eye
            Assert.NotEqual(0, _world.GetComponent<BallisticProjectile>(round).Warhead & WarheadRound.Arc);   // it falls
            _world.DestroyEntity(round);

            // a ground shooter on the move: unchanged — its muzzle speed along the aim line
            var truck = SpawnShooter(new Vector3(0f, 0f, 0f));
            _world.AddComponent(truck, new SimVelocity { Linear = new Vector3(0f, 15f, 0f) });
            PublishIntent(truck, SpawnTarget(new Vector3(100f, 0f, 0f)));
            _sys.Execute(_world, 0.016f);
            var shot = Assert.Single(Rounds());
            var v = _world.GetComponent<SimVelocity>(shot).Linear;
            Assert.Equal(800f, v.Length(), 2);
            Assert.True(MathF.Abs(v.Y) < 1e-3f, $"no carrier velocity in a ground shot: {v}");
        }

        /// <summary>
        /// ⭐ Air Ops slice 6a F1 + F3 (docs/designs/air-attack/DESIGN_Air_Operations.md §7a, AW-4; A4 unchanged) — from an aircraft in
        /// flight, the cannon's SHELL leaves at its muzzle speed along the aim plus the carrier's velocity; a Hydra-class ROCKET at its own
        /// 700 m/s along the aim plus the carrier's velocity, UNGUIDED (<see cref="GuidedRoundSystem"/> never turns it); and a ripple of six
        /// scatters round the aim line within the pod's dispersion (10 mils, doubled on the move) — no two rounds on one line.
        /// </summary>
        [Fact]
        public void F3_FromTheAir_TheShellAndTheRocket_KeepTheCarriersVelocity_TheRocketFliesUnguided_ARippleScatters()
        {
            const long Heli = 9406, Rocket = 9025;
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<GuidedRound>();
            _world.RegisterComponent<ShotOrdinal>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var heli = new Fdp.Interfaces.TkbTemplate("heli", Heli);
            heli.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon, MuzzleVelocity = 1000f,
                                                            InitialAmmunition = 100, DamagePerHit = 30 },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Rocket, AmmoGuid = Rocket,
                                                            DispersionMils = 10f, InitialAmmunition = 38, DamagePerHit = 600 },
            } });
            db.Register(heli);
            var rocket = new Fdp.Interfaces.TkbTemplate("rocket", Rocket);
            rocket.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MissileDto { Guidance = Fdp.Toolkit.Tkb.Domain.GuidanceKind.Unguided, SpeedMps = 700f, MaxFlightSeconds = 6f });
            rocket.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto
                { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, BlastLethalRadiusM = 2f, BlastInjuryRadiusM = 6f, BlastLethalDamage = 150f });
            db.Register(rocket);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var carrier = new Vector3(40f, 10f, 0f);
            var aircraft = SpawnShooter(new Vector3(0f, 0f, 100f), muzzleVelocity: 1000f);   // mount 0 fires at its WeaponState's speed
            _world.AddComponent(aircraft, new SimVelocity { Linear = carrier });
            _world.AddComponent(aircraft, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            _world.AddComponent(aircraft, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Heli) });
            var target = SpawnTarget(new Vector3(1500f, 0f, 0f));

            // the shell: its muzzle speed along the aim, plus the carrier
            PublishIntent(aircraft, target, weaponIndex: 0);
            _sys.Execute(_world, 0.016f);
            var shell = Assert.Single(Rounds());
            var vs = _world.GetComponent<SimVelocity>(shell).Linear - carrier;
            Assert.Equal(1000f, vs.Length(), 1);
            Assert.True(vs.X > 990f, $"along the aim: {vs}");
            _world.DestroyEntity(shell);

            // a ripple of six rockets
            var yaws = new System.Collections.Generic.List<float>();
            for (int i = 0; i < 6; i++)
            {
                PublishIntent(aircraft, target, weaponIndex: 1);
                _sys.Execute(_world, 0.016f);
            }
            var rockets = Rounds();
            Assert.Equal(6, rockets.Count);
            float sigma = 10f / 1000f * HitModel.MovingFactor;
            foreach (var r in rockets)
            {
                var own = _world.GetComponent<SimVelocity>(r).Linear - carrier;
                Assert.Equal(700f, own.Length(), 1);                                                   // its own speed …
                Assert.Equal(Fdp.Toolkit.Tkb.Domain.GuidanceKind.Unguided, _world.GetComponent<GuidedRound>(r).Guidance);
                float yaw = MathF.Atan2(own.Y, own.X);                                                 // the aim line is +X (horizontal)
                Assert.InRange(MathF.Abs(yaw), 0f, sigma + 1e-4f);                                    // … within the dispersion
                yaws.Add(yaw);
            }
            Assert.True(System.Linq.Enumerable.Count(System.Linq.Enumerable.Distinct(yaws)) >= 5, "a ripple scatters: no two rounds on one line");

            // unguided: a guidance step leaves every rocket's velocity as it was
            var before = new System.Collections.Generic.Dictionary<Entity, Vector3>();
            foreach (var r in rockets) before[r] = _world.GetComponent<SimVelocity>(r).Linear;
            new GuidedRoundSystem().Execute(_world, 0.5f);
            foreach (var r in rockets) AssertNear(before[r], _world.GetComponent<SimVelocity>(r).Linear);
        }

        /// <summary>
        /// ⭐ <c>CE-2173</c> slice 6d (docs/designs/air-attack/DESIGN_Air_Operations.md §9f; A4, WS-3) — a DOOR GUN on a flying helicopter:
        /// the shooter of the intent is the weapon SYSTEM (an M134 in the 404's door station), which has no locomotion of its own; its round
        /// still leaves at its muzzle speed along the aim PLUS the helicopter's velocity — the carrier is the body it sits in
        /// (<see cref="HitModel.BodyOf"/>, the one WS-3 already aims from). ✅ Red-proof: the A4 rule read from the weapon itself ⇒ the round
        /// leaves at the muzzle speed alone, 70 m/s short along the track.
        /// </summary>
        [Fact]
        public void S6d_ADoorGunOnAFlyingHelicopter_ItsRoundKeepsTheHelicoptersVelocity()
        {
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.RegisterComponent<WeaponSystemParams>(); _world.RegisterComponent<Mountable>();
            _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            var carrier = new Vector3(70f, 0f, 0f);
            var heli = SpawnTarget(new Vector3(0f, 0f, 100f));
            _world.AddComponent(heli, new SimVelocity { Linear = carrier });
            _world.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var m134 = SpawnShooter(new Vector3(3f, 1.35f, 99.3f), muzzleVelocity: 850f);
            _world.AddComponent(m134, new Fdp.Toolkit.Combat.WeaponSystemParams { NeedsOperator = 1 }); _world.AddComponent(m134, new Fdp.Toolkit.Combat.Mountable());
            _world.AddComponent(m134, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = heli, Seat = 9 });
            var target = SpawnTarget(new Vector3(0f, 400f, 0f));   // abeam to the left

            PublishIntent(m134, target);
            _sys.Execute(_world, 0.016f);
            var round = Assert.Single(Rounds());
            var own = _world.GetComponent<SimVelocity>(round).Linear - carrier;
            Assert.Equal(850f, own.Length(), 1);                                        // its own speed along the aim …
            Assert.True(own.Y > 800f, $"towards the target abeam: {own}");             // … which points left, at the target …
            Assert.True(MathF.Abs(own.X) < 1f, $"… so the helicopter's 70 m/s is ALL carrier: {own}");
        }

        /// <summary>
        /// ⭐⭐ Indirect fire IF-1 (I3, I4; DESIGN_Indirect_Fire §3.1, IF-F) — the SimHost flies the brain's fire solution exactly: the intent's
        /// CHARGE (its speed from the round's charge table) on the intent's ARC — no second decision; charge 0 keeps today's arc. A tube's
        /// rounds scatter round the point by the mount's dispersion (azimuth AND range), the SAME on every run (no random source).
        /// ✅ Red-proof: the arc ignoring the intent ⇒ ThrowArc's 60 m/s ⇒ red; dropping the dispersion ⇒ one landing point ⇒ red.
        /// </summary>
        [Fact]
        public void IF1_TheIntentsChargeAndArc_AreFlown_AndATubesRoundsScatter_TheSameEveryRun()
        {
            const long Tube = 9610, Bomb = 9002;
            Vector3[] Fire(int rounds, byte charge, byte high)
            {
                using var w = new EntityRepository();
                w.RegisterComponent<SimTransform>();
                w.RegisterComponent<SimVelocity>();
                w.RegisterComponent<WeaponState>();
                w.RegisterComponent<BallisticProjectile>();
                w.RegisterComponent<PhysicsCollider>();
                w.RegisterComponent<TkbIdentity>();
                w.RegisterComponent<ShotOrdinal>();
                w.RegisterEvent<WeaponFireIntent>();
                w.RegisterEvent<WeaponFireNotification>();
                var db = new Fdp.Toolkit.Tkb.TkbDatabase();
                var tube = new Fdp.Interfaces.TkbTemplate("tube", Tube);
                tube.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Mortar, AmmoGuid = Bomb, InitialAmmunition = 30, DamagePerHit = 100,
                      DispersionMils = 5f, Arc = Fdp.Toolkit.Tkb.Domain.IndirectArc.HighOnly, MuzzleVelocity = 60f } } });
                db.Register(tube);
                var bomb = new Fdp.Interfaces.TkbTemplate("bomb", Bomb);
                bomb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, Indirect = true,
                    BlastInjuryRadiusM = 10f, BlastLethalRadiusM = 3f, BlastLethalDamage = 150f });
                bomb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AmmoWeaponBallisticsDto { ChargeSpeedsMps = new() { 99f, 147f, 183f } });
                db.Register(bomb);
                w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                var shooter = w.CreateEntity();
                w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(shooter, new WeaponState { MuzzleVelocity = 60f, Ammo = 30 });
                w.AddComponent(shooter, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Tube) });
                var sys = new FireProcessingSystem();
                var velocities = new Vector3[rounds];
                for (int i = 0; i < rounds; i++)
                {
                    w.Bus.Publish(new WeaponFireIntent { Shooter = shooter, AtPoint = true, TargetPoint = new Vector3(2000f, 0f, 0f), Charge = charge, HighArc = high });
                    w.Bus.SwapBuffers();
                    sys.Execute(w, 0.016f);
                    foreach (var e in w.Query().With<BallisticProjectile>().Build()) { velocities[i] = w.GetComponent<SimVelocity>(e).Linear; w.DestroyEntity(e); }
                }
                return velocities;
            }

            // the solution flown: charge 3 (183 m/s), high — within the spread of the exact launch
            var first = Fire(8, charge: 3, high: 1);
            foreach (var v in first)
            {
                Assert.InRange(v.Length(), 183f * 0.99f, 183f * 1.01f);
                Assert.True(v.Z > new Vector2(v.X, v.Y).Length(), $"high: {v}");
            }
            // it scatters: no two rounds on one launch, both azimuth (Y) and range (speed) vary, within ±σ
            Assert.Equal(8, System.Linq.Enumerable.Count(System.Linq.Enumerable.Distinct(first)));
            Assert.Contains(first, v => v.Y > 0f);
            Assert.Contains(first, v => v.Y < 0f);
            foreach (var v in first) Assert.InRange(MathF.Abs(MathF.Atan2(v.Y, v.X)), 0f, 0.005f + 1e-4f);
            // the same on every run
            Assert.Equal(first, Fire(8, charge: 3, high: 1));
            // charge 0 = today's arc: ThrowArc at the mount's 60 m/s (high, a launcher)
            Assert.Equal(60f, Fire(1, charge: 0, high: 0)[0].Length(), 0);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3269</c> A-5 (Q94 §4, R-3018, R-2037) — the brain asks the MUSCLE to solve (<see cref="FireSolution.SolveHere"/>, the arc
        /// preference in <c>HighArc</c>): the muscle flies the lowest charge that reaches on its own terrain, and a point out of reach is
        /// REFUSED (<c>TooFar</c>, no round) — the brain no longer solves with the ground. ✅ Red-proof: the muscle ignoring SolveHere (the
        /// old charge path) ⇒ no charge 255 ⇒ ThrowArc's 60 m/s ⇒ red.
        /// </summary>
        [Fact]
        public void CE3269_A5_TheMuscleSolves_TheLowestChargeThatReaches_OrRefusesOutOfReach()
        {
            const long Tube = 9611, Bomb = 9003;
            (Vector3? Round, FireRefusal Refusal) Fire(Vector3 at)
            {
                using var w = new EntityRepository();
                w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<WeaponState>();
                w.RegisterComponent<BallisticProjectile>(); w.RegisterComponent<PhysicsCollider>(); w.RegisterComponent<TkbIdentity>();
                w.RegisterComponent<ShotOrdinal>();
                w.RegisterEvent<WeaponFireIntent>(); w.RegisterEvent<WeaponFireNotification>();
                var db = new Fdp.Toolkit.Tkb.TkbDatabase();
                var tube = new Fdp.Interfaces.TkbTemplate("tube", Tube);
                tube.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                    { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Mortar, AmmoGuid = Bomb, InitialAmmunition = 30, DamagePerHit = 100,
                      Arc = Fdp.Toolkit.Tkb.Domain.IndirectArc.HighOnly, MuzzleVelocity = 60f } } });
                db.Register(tube);
                var bomb = new Fdp.Interfaces.TkbTemplate("bomb", Bomb);
                bomb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.HighExplosive, Indirect = true,
                    BlastInjuryRadiusM = 10f, BlastLethalRadiusM = 3f, BlastLethalDamage = 150f });
                bomb.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AmmoWeaponBallisticsDto { ChargeSpeedsMps = new() { 99f, 147f, 183f } });
                db.Register(bomb);
                w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
                var shooter = w.CreateEntity();
                w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(shooter, new WeaponState { MuzzleVelocity = 60f, Ammo = 30 });
                w.AddComponent(shooter, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Tube) });
                w.Bus.Publish(new WeaponFireIntent { Shooter = shooter, AtPoint = true, TargetPoint = at, RequestId = 7,
                                                     Charge = FireSolution.SolveHere, HighArc = (byte)ArcPreference.Auto });
                w.Bus.SwapBuffers();
                new FireProcessingSystem().Execute(w, 0.016f);
                Vector3? round = null;
                foreach (var e in w.Query().With<BallisticProjectile>().Build()) round = w.GetComponent<SimVelocity>(e).Linear;
                w.Bus.SwapBuffers();
                var answer = System.Linq.Enumerable.Single(w.Bus.Read<WeaponFireNotification>().ToArray());
                Assert.Equal(7u, answer.RequestId);
                return (round, answer.Refusal);
            }

            var reach = Fire(new Vector3(2000f, 0f, 0f));                     // 99 m/s carries ~1 km, 147 m/s ~2.2 km: charge 2
            Assert.NotNull(reach.Round);
            Assert.InRange(reach.Round!.Value.Length(), 147f * 0.99f, 147f * 1.01f);
            Assert.True(reach.Round.Value.Z > new Vector2(reach.Round.Value.X, reach.Round.Value.Y).Length(), "the mount fires high only");

            var far = Fire(new Vector3(5000f, 0f, 0f));                       // beyond 183 m/s's ~3.4 km
            Assert.Null(far.Round);
            Assert.Equal(FireRefusal.TooFar, far.Refusal);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-2, BW-4, BW-6, BW-9) — a BOW (60 m/s, above a throw's 40 that <c>ThrowArc</c> would lob HIGH) shoots the LOW arc: the round leaves at the mount's speed with a
        /// shallow elevation (< 10° at 60 m), it is an ARC round that STICKS and LINGERS (a hand item's 600 s), its munition is SILENT; and at a man walking across at 5 m/s the aim is LED by the arc's own
        /// flight time (the round's line crosses his track ≈ 5 m × t ahead). 🔴 Red-proof: the Bow branch removed ⇒ the HIGH lob (elevation ≈ 85°) ⇒ red; the lead removed ⇒ no lateral ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_ABow_FliesTheLowArc_LedAtAWalker_TheRoundSticksLingersAndIsSilent()
        {
            const long Archer = 9610, Arrow = 9066;
            using var w = new EntityRepository();
            w.RegisterComponent<SimTransform>(); w.RegisterComponent<SimVelocity>(); w.RegisterComponent<WeaponState>();
            w.RegisterComponent<BallisticProjectile>(); w.RegisterComponent<PhysicsCollider>(); w.RegisterComponent<TkbIdentity>();
            w.RegisterComponent<ShotOrdinal>();
            w.RegisterEvent<WeaponFireIntent>(); w.RegisterEvent<WeaponFireNotification>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var archer = new Fdp.Interfaces.TkbTemplate("archer", Archer);
            archer.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Bow, AmmoGuid = Arrow, InitialAmmunition = 20, DamagePerHit = 45, Penetration = 4, MuzzleVelocity = 60f,
                  Range = 60f, Arc = Fdp.Toolkit.Tkb.Domain.IndirectArc.LowOnly, FireOnMove = true } } });
            db.Register(archer);
            var arrow = new Fdp.Interfaces.TkbTemplate("arrow", Arrow);
            arrow.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Kinetic, Indirect = true, Silent = true });
            arrow.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MunitionVisualDto { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Arrow, Length = 0.75f, Sticks = true });
            arrow.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.HandItemDto { LiesSeconds = 600f });
            db.Register(arrow);
            w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            (Vector3 V, byte Bits) Shoot(Vector3 targetAt, Vector3 targetVelocity)
            {
                var shooter = w.CreateEntity();
                w.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                w.AddComponent(shooter, new WeaponState { MuzzleVelocity = 60f, Ammo = 20 });
                w.AddComponent(shooter, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Archer) });
                var target = w.CreateEntity();
                w.AddComponent(target, new SimTransform { Position = targetAt, Rotation = Quaternion.Identity });
                w.AddComponent(target, new SimVelocity { Linear = targetVelocity });
                w.Bus.Publish(new WeaponFireIntent { Shooter = shooter, Target = target, RequestId = 3 });
                w.Bus.SwapBuffers();
                new FireProcessingSystem().Execute(w, 0.016f);
                Vector3 v = default; byte bits = 0;
                foreach (var e in w.Query().With<BallisticProjectile>().Build()) { v = w.GetComponent<SimVelocity>(e).Linear; bits = w.GetComponent<BallisticProjectile>(e).Warhead; w.DestroyEntity(e); }
                w.Bus.SwapBuffers();
                return (v, bits);
            }

            var still = Shoot(new Vector3(60f, 0f, 0f), Vector3.Zero);
            Assert.InRange(still.V.Length(), 59f, 61f);
            float elevation = MathF.Atan2(still.V.Z, new Vector2(still.V.X, still.V.Y).Length()) * 180f / MathF.PI;
            Assert.InRange(elevation, 0f, 12f);                                              // the LOW arc (the high one is ≈ 85°)
            Assert.NotEqual(0, still.Bits & WarheadRound.Arc);
            Assert.NotEqual(0, still.Bits & WarheadRound.Sticks);
            Assert.NotEqual(0, still.Bits & WarheadRound.Lingers);
            Assert.True(Fdp.Toolkit.Combat.Munitions.IsSilent(w, Arrow));

            var walker = Shoot(new Vector3(60f, 0f, 0f), new Vector3(0f, 5f, 0f));
            float flight = 60f / new Vector2(walker.V.X, walker.V.Y).Length();             // ≈ 1 s
            float lateral = walker.V.Y * flight;                                            // where the line crosses x = 60
            Assert.InRange(lateral, 4f, 6.5f);                                              // led ≈ 5 m ahead of a man walking 5 m/s
            Assert.InRange(MathF.Abs(still.V.Y), 0f, 0.5f);                                 // a standing man is not led
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2183</c> (AT2, R-2021, DESIGN_Air_Operations §7c) — a rifleman's round at a helicopter crossing at 60 m/s, 300 m out, is
        /// aimed AHEAD of it by its velocity × the round's flight time (± 1 m, <see cref="TargetLead"/>); a ground vehicle at the same speed
        /// is aimed where it is (unchanged). 🔴 Red-proof: without the lead the round passes where the helicopter WAS — ~23 m behind it.
        /// </summary>
        [Fact]
        public void CE2183_ARoundAtACrossingHelicopter_IsLed_AGroundVehicleIsNot()
        {
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var crossing = new Vector3(0f, 60f, 0f);

            float LateralAtTheTarget(Entity target)
            {
                PublishIntent(SpawnShooter(Vector3.Zero), target);
                _sys.Execute(_world, 0.016f);
                var round = Assert.Single(Rounds());
                var start = _world.GetComponent<SimTransform>(round).Position;
                var v = _world.GetComponent<SimVelocity>(round).Linear;
                float y = start.Y + v.Y / v.X * (300f - start.X);   // where the round's line crosses the target's track
                _world.DestroyEntity(round);
                return y;
            }

            var heli = SpawnTarget(new Vector3(300f, 0f, 60f));
            _world.AddComponent(heli, new SimVelocity { Linear = crossing });
            _world.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            float t = TargetLead.FlightTime(Vector3.Zero, Vector3.Zero, 800f, new Vector3(300f, 0f, 60f), crossing);
            Assert.InRange(LateralAtTheTarget(heli), 60f * t - 1f, 60f * t + 1f);

            var truck = SpawnTarget(new Vector3(300f, 0f, 0f));
            _world.AddComponent(truck, new SimVelocity { Linear = crossing });
            Assert.InRange(LateralAtTheTarget(truck), -0.5f, 0.5f);
        }

        /// <summary>
        /// ⭐ <c>CE-3198</c> (DESIGN_Missiles_And_Ammo §3b) — an NLAW (overfly) fired at a HULL flies the overfly top attack; fired at a
        /// target with no hull (a man) it flies direct (<see cref="GuidedRound.Overfly"/> 0) — the downward charge is the anti-armour mode.
        /// </summary>
        [Fact]
        public void CE3198_AnNlawAtAHull_FliesTheOverfly_AtAManItFliesDirect()
        {
            _world.RegisterComponent<GuidedRound>();
            _world.RegisterComponent<TkbIdentity>();
            const long Launcher = 9500, Nlaw = 9513;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var launcher = new Fdp.Interfaces.TkbTemplate("nlaw gunner", Launcher);
            launcher.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Atgm, AmmoGuid = Nlaw, InitialAmmunition = 2, DamagePerHit = 900, Penetration = 500 } } });
            db.Register(launcher);
            var nlaw = new Fdp.Interfaces.TkbTemplate("nlaw", Nlaw);
            nlaw.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MissileDto
                { Guidance = Fdp.Toolkit.Tkb.Domain.GuidanceKind.FireAndForget, SpeedMps = 200f, MaxFlightSeconds = 5f, MinRangeM = 20f, Overfly = true });
            db.Register(nlaw);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            byte OverflyAt(Entity target)
            {
                var gunner = SpawnShooter(Vector3.Zero, muzzleVelocity: 200f);
                _world.AddComponent(gunner, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Launcher) });
                PublishIntent(gunner, target);
                _sys.Execute(_world, 0.016f);
                var round = Assert.Single(Rounds());
                byte overfly = _world.GetComponent<GuidedRound>(round).Overfly;
                _world.DestroyEntity(round);
                return overfly;
            }

            var tank = SpawnTarget(new Vector3(200f, 0f, 0f));
            _world.AddComponent(tank, new PhysicsCollider { Radius = 2f, Height = 2.4f });
            Assert.Equal(1, OverflyAt(tank));
            Assert.Equal(0, OverflyAt(SpawnTarget(new Vector3(200f, 0f, 0f))));   // no hull: direct
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2189</c> (DESIGN_Missiles_And_Ammo §3c, AD4) — an IR missile launched at a HELICOPTER warns it at launch: one
        /// <see cref="MissileWarningEvent"/> on the helicopter, from the launch point, with its seeker and the flight time (distance /
        /// speed); none for the same missile at a ground target. 🔴 Red-proof: without the publish no warning is ever read.
        /// </summary>
        [Fact]
        public void CE2189_AMissileAtAHelicopter_WarnsIt_NoneAtAGroundTarget()
        {
            _world.RegisterComponent<GuidedRound>();
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.RegisterEvent<MissileWarningEvent>();
            const long Launcher = 9600, Sam = 9630;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var launcher = new Fdp.Interfaces.TkbTemplate("sam gunner", Launcher);
            launcher.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.Sam, AmmoGuid = Sam, InitialAmmunition = 1, DamagePerHit = 400 } } });
            db.Register(launcher);
            var sam = new Fdp.Interfaces.TkbTemplate("sam", Sam);
            sam.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MissileDto
                { Guidance = Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, SpeedMps = 700f, MaxFlightSeconds = 12f, TargetDomain = Fdp.Toolkit.Tkb.Domain.TargetDomain.Air });
            db.Register(sam);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            MissileWarningEvent[] WarningsAt(Entity target)
            {
                var gunner = SpawnShooter(Vector3.Zero, muzzleVelocity: 700f);
                _world.AddComponent(gunner, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Launcher) });
                PublishIntent(gunner, target);
                _sys.Execute(_world, 0.016f);
                _world.Bus.SwapBuffers();
                var read = _world.Bus.Read<MissileWarningEvent>().ToArray();
                foreach (var r in Rounds()) _world.DestroyEntity(r);
                return read;
            }

            var heli = SpawnTarget(new Vector3(1400f, 0f, 300f));
            _world.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            var w = Assert.Single(WarningsAt(heli));
            Assert.Equal(heli, w.Unit);
            Assert.Equal((byte)Fdp.Toolkit.Tkb.Domain.GuidanceKind.InfraRed, w.Seeker);
            Assert.InRange(w.TimeToImpactS, 1.9f, 2.2f);   // ≈ 1430 m / 700 m/s
            Assert.Empty(WarningsAt(SpawnTarget(new Vector3(300f, 0f, 0f))));
        }

        /// <summary>
        /// ⭐ <c>CE-2190</c> (Weapon Systems §5c, AD5) — a ZU-23-2 round (no proximity fuze, no dispersion here) at a helicopter crossing at
        /// 60 m/s, 150 m up and 1 km out, is AIMED AHEAD by AT2's lead so that its straight path passes within the helicopter's 1.5 m body
        /// radius of where the helicopter IS at that moment — it hits by geometry alone. 🔴 Red-proof: unled, it passes ~50 m behind.
        /// </summary>
        [Fact]
        public void CE2190_AZu23RoundAtAHelicopterCrossingAtAKilometre_MeetsIt()
        {
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var heliAt = new Vector3(1000f, 0f, 150f);
            var crossing = new Vector3(0f, 60f, 0f);
            var heli = SpawnTarget(heliAt);
            _world.AddComponent(heli, new SimVelocity { Linear = crossing });
            _world.AddComponent(heli, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
            PublishIntent(SpawnShooter(Vector3.Zero, muzzleVelocity: 1250f), heli);   // the BDC mount's speed (range 2 500 × 0.5)
            _sys.Execute(_world, 0.016f);
            var round = Assert.Single(Rounds());
            var p0 = _world.GetComponent<SimTransform>(round).Position;
            var v = _world.GetComponent<SimVelocity>(round).Linear;
            var aimAt = AimPoint.Middle(_world, heli, out _, out _);
            float closest = float.MaxValue;
            for (float t = 0f; t < 2f; t += 0.0005f)
                closest = MathF.Min(closest, Vector3.Distance(p0 + v * t, aimAt + crossing * t));
            Assert.True(closest <= 1.5f, $"the round passes {closest:0.0} m from the helicopter");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2436</c> AU-7 (A-10a, R-2110) — a SHOTGUN at a hovering drone: one shot is TWELVE rounds through the ordinary ballistics, each on
        /// its own place of the 15-mil pattern around the aim (in BOTH axes — the drone is in the air), each spent at the mount's 60 m; over three
        /// shots at 30 m some pellet's path meets the drone's 0.175 m body within those 60 m — at 80 m none can. A rifle round at the same drone is
        /// deflected UP or down too (the air's 2-D aim error), a round at a man on the ground only across (unchanged).
        /// ✅ Red-proofs: the pellets not spawned ⇒ 1 round ⇒ red; the pattern dropped ⇒ every pellet on one line ⇒ red; the range limit not set ⇒ red;
        /// the air's elevation spread dropped ⇒ the rifle round flies level ⇒ red.
        /// </summary>
        [Fact]
        public void CE2436_AShotgun_FiresTwelvePelletsOverItsPattern_ADroneAt30mIsMet_At80mNot()
        {
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            _world.RegisterComponent<ShotOrdinal>();   // the shots count 1, 2, 3 … (each its own aim and pattern)
            const long Gun = 9700, Rifle = 9701;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var gun = new Fdp.Interfaces.TkbTemplate("shotgun man", Gun);
            gun.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, InitialAmmunition = 40, DamagePerHit = 12, Penetration = 1, MuzzleVelocity = 400f,
                  Range = 60f, DispersionMils = 6f, Pellets = 12, PelletSpreadMils = 15f } } });
            db.Register(gun);
            var rifle = new Fdp.Interfaces.TkbTemplate("rifleman", Rifle);
            rifle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, InitialAmmunition = 40, DamagePerHit = 25, Penetration = 5, MuzzleVelocity = 900f,
                  Range = 300f, DispersionMils = 6f } } });
            db.Register(rifle);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            Entity Drone(Vector3 at)
            {
                var d = SpawnTarget(at);
                _world.AddComponent(d, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Rotorcraft });
                return d;
            }
            int Met(Entity shooter, Entity drone, int shots)
            {
                int met = 0;
                for (int shot = 0; shot < shots; shot++)
                {
                    PublishIntent(shooter, drone);
                    _sys.Execute(_world, 0.016f);
                    var rounds = Rounds();
                    Assert.Equal(12, rounds.Count);
                    var aimAt = AimPoint.Middle(_world, drone, out _, out _);
                    var seen = new System.Collections.Generic.HashSet<Vector3>();
                    foreach (var r in rounds)
                    {
                        var proj = _world.GetComponent<BallisticProjectile>(r);
                        Assert.Equal(60f, proj.RangeLimitM);
                        var p0 = (Vector3)_world.GetComponent<SimTransform>(r).Position;
                        var v = _world.GetComponent<SimVelocity>(r).Linear;
                        seen.Add(Vector3.Normalize(v));
                        float best = float.MaxValue;
                        for (float t = 0f; Vector3.Distance(p0 + v * t, proj.Muzzle) <= proj.RangeLimitM; t += 0.0005f)
                            best = MathF.Min(best, Vector3.Distance(p0 + v * t, aimAt));
                        if (best <= 0.175f) met++;
                        _world.DestroyEntity(r);
                    }
                    Assert.Equal(12, seen.Count);   // twelve directions: the pattern
                }
                return met;
            }

            var man = SpawnShooter(Vector3.Zero, muzzleVelocity: 400f);
            _world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Gun) });
            Assert.True(Met(man, Drone(new Vector3(30f, 0f, 10f)), 3) >= 1, "a pellet meets the drone at 30 m");
            Assert.Equal(0, Met(man, Drone(new Vector3(80f, 0f, 10f)), 3));

            // the 2-D aim error: a rifle round leaves off the aim line's height — at a drone, and ⭐ CE-2566 (R-2171) at a man on the ground too
            //   (⛔ was: only across, every round at the aimed height)
            var rifleman = SpawnShooter(Vector3.Zero, muzzleVelocity: 900f);
            _world.AddComponent(rifleman, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Rifle) });
            float Pitch(Entity target)
            {
                PublishIntent(rifleman, target);
                _sys.Execute(_world, 0.016f);
                var r = Assert.Single(Rounds());
                var p0 = (Vector3)_world.GetComponent<SimTransform>(r).Position;
                var v = Vector3.Normalize(_world.GetComponent<SimVelocity>(r).Linear);
                var aim = Vector3.Normalize(AimPoint.Middle(_world, target, out _, out _) - p0);
                _world.DestroyEntity(r);
                return MathF.Abs(v.Z - aim.Z);
            }
            Assert.True(Pitch(Drone(new Vector3(100f, 0f, 20f))) > 1e-4f, "a round at a drone is spread in height too");
            Assert.True(Pitch(SpawnTarget(new Vector3(100f, 0f, 0f))) > 1e-4f, "a round at a ground target is spread in height too (CE-2566)");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4670</c> (vehicle appearance VA-S5, VA-9) — SMOKE DISCHARGERS fired towards a threat 1 km away: ONE fire is a salvo of six screening grenades
        /// (not refused as out of reach — the aim is pulled in to the fan's centre), each on its own low arc to its own point of a 110° fan centred on the bearing
        /// to the threat, 30 m out on the ground the tank stands on; none is spent by the mount's range (it is where they burst, not a pellet's limit); the
        /// fan is the same on every node (no dispersion draw). 🔴 Red-proof: no fan (every round on the centre) ⇒ one landing point ⇒ red; the range limit kept
        /// ⇒ <c>RangeLimitM</c> 30 ⇒ red.
        /// </summary>
        [Fact]
        public void CE4670_SmokeDischargers_FireAFanOfGrenades_TowardsTheThreat_ThirtyMetresOut()
        {
            const long Tank = 9800, Grenade = 9801;
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<ShotOrdinal>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var tank = new Fdp.Interfaces.TkbTemplate("tank", Tank);
            tank.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmokeDischarger, AmmoGuid = Grenade, InitialAmmunition = 2, MuzzleVelocity = 30f,
                  Range = 30f, Pellets = 6, PelletSpreadMils = 1920f } } });
            db.Register(tank);
            var grenade = new Fdp.Interfaces.TkbTemplate("vehicle smoke grenade", Grenade);
            grenade.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Smoke, Indirect = true, CloudRadiusM = 10f,
                CloudHeightM = 6f, CloudSeconds = 60f, SmokeBlocksInfrared = true });
            db.Register(grenade);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var shooter = SpawnShooter(new Vector3(100f, 200f, 0f), muzzleVelocity: 30f);
            _world.AddComponent(shooter, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(Tank) });

            _world.Bus.Publish(new WeaponFireIntent { Shooter = shooter, AtPoint = true, TargetPoint = new Vector3(1100f, 200f, 0f) });   // the threat due east
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            var rounds = Rounds();
            Assert.Equal(6, rounds.Count);
            var bearings = new System.Collections.Generic.List<float>();
            foreach (var r in rounds)
            {
                Assert.Equal(0f, _world.GetComponent<BallisticProjectile>(r).RangeLimitM);
                var p = (Vector3)_world.GetComponent<SimTransform>(r).Position;
                var v = _world.GetComponent<SimVelocity>(r).Linear;
                float g = CombatConstants.Gravity, t = (v.Z + MathF.Sqrt(v.Z * v.Z + 2f * g * p.Z)) / g;   // lands on z = 0
                var land = new Vector2(p.X + v.X * t - 100f, p.Y + v.Y * t - 200f);
                Assert.InRange(land.Length(), 28.5f, 31.5f);                                                         // 30 m out
                bearings.Add(MathF.Atan2(land.Y, land.X) * 180f / MathF.PI);
            }
            bearings.Sort();
            Assert.InRange(bearings[0], -58f, -52f);                                                                  // ±55° about east
            Assert.InRange(bearings[^1], 52f, 58f);
            for (int i = 1; i < bearings.Count; i++) Assert.InRange(bearings[i] - bearings[i - 1], 19f, 25f);         // evenly: 22° apart
        }

        /// <summary>
        /// ⭐⭐ SD-S7 R-1 (DESIGN_Simulated_Devices §3.13g-R D-193) — a HUMAN-aimed shot (a rifle device, <c>WeaponFireIntent.Human</c>) adds NO spread: every round leaves exactly along
        /// the aim, while the same rifle's AI / operator shots are deflected by its <c>DispersionMils</c>. 🔴 Red-proof: σ not zeroed for Human ⇒ the human rounds spread ⇒ red.
        /// </summary>
        [Fact]
        public void SDS7_AHumanShot_AddsNoSpread_TheSameRiflesOtherShotsDo()
        {
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<ShotOrdinal>();
            const long Rifle = 9711;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var rifle = new Fdp.Interfaces.TkbTemplate("rifleman", Rifle);
            rifle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, InitialAmmunition = 40, DamagePerHit = 25, Penetration = 5, MuzzleVelocity = 900f,
                  Range = 600f, DispersionMils = 6f } } });
            db.Register(rifle);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = SpawnShooter(Vector3.Zero, muzzleVelocity: 900f);
            _world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Rifle });
            _world.GetComponentRW<WeaponState>(man).Ammo = 40;
            var aim = new Vector3(300f, 40f, 1.5f);

            System.Collections.Generic.List<Vector3> Fire(byte human)
            {
                var dirs = new System.Collections.Generic.List<Vector3>();
                for (int i = 0; i < 8; i++)
                {
                    _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = aim, Human = human });
                    _world.Bus.SwapBuffers();
                    _sys.Execute(_world, 0.016f);
                    foreach (var r in Rounds())
                    {
                        var from = (Vector3)_world.GetComponent<SimTransform>(r).Position;
                        dirs.Add(Vector3.Normalize(_world.GetComponent<SimVelocity>(r).Linear));
                        Assert.True(Vector3.Dot(Vector3.Normalize(aim - from), dirs[^1]) > 0.99f, "along the aim, roughly");
                        if (human != 0)
                            Assert.True(Vector3.Distance(Vector3.Normalize(aim - from), dirs[^1]) < 1e-4f, $"a human round leaves exactly along the aim: {dirs[^1]} vs {Vector3.Normalize(aim - from)}");
                        _world.DestroyEntity(r);
                    }
                }
                return dirs;
            }
            var ai = Fire(0);
            Assert.Equal(8, ai.Count);
            Assert.True(new System.Collections.Generic.HashSet<Vector3>(ai).Count > 1, "an AI / operator shot is deflected by the mount's dispersion");
            var human = Fire(1);
            Assert.Equal(8, human.Count);
        }

        /// <summary>
        /// ⭐⭐ SD-S7 R-2 (CE-4784; §3.13g-B2 B2-6, D-199) — a HUMAN round whose ammo states a G7 coefficient is made a POINT-MASS round (<c>Flight</c> 1, its drag factor,
        /// its true velocity = the launch velocity); the SAME rifle's AI round stays <c>Flight</c> 0 with every new field 0 — AI rounds are untouched. 🔴 Red-proof
        /// (compile): the Flight assignment removed ⇒ red.
        /// </summary>
        [Fact]
        public void R2_AHumanRound_WithAG7Profile_IsAPointMassRound_AnAiRoundIsUntouched()
        {
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<ShotOrdinal>();
            const long Rifle = 9712, Ball = 9713;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var ball = new Fdp.Interfaces.TkbTemplate("ball", Ball);
            ball.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AmmoWeaponBallisticsDto { WeaponGuid = 0, G7Bc = 0.151f });
            db.Register(ball);
            var rifle = new Fdp.Interfaces.TkbTemplate("rifleman", Rifle);
            rifle.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms, AmmoGuid = Ball, InitialAmmunition = 40, DamagePerHit = 25, Penetration = 5,
                  MuzzleVelocity = 930f, Range = 600f, DispersionMils = 6f } } });
            db.Register(rifle);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = SpawnShooter(Vector3.Zero, muzzleVelocity: 930f);
            _world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Rifle });
            _world.GetComponentRW<WeaponState>(man).Ammo = 40;
            var aim = new Vector3(300f, 0f, 1.5f);

            BallisticProjectile Fire(byte human)
            {
                _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = aim, Human = human });
                _world.Bus.SwapBuffers();
                _sys.Execute(_world, 0.016f);
                var r = Assert.Single(Rounds());
                var p = _world.GetComponent<BallisticProjectile>(r);
                if (human != 0) Assert.Equal(_world.GetComponent<SimVelocity>(r).Linear, p.TrueVelocity);
                _world.DestroyEntity(r);
                return p;
            }
            var ai = Fire(0);
            Assert.Equal((byte)0, ai.Flight);
            Assert.Equal(0f, ai.DragK);
            Assert.Equal(Vector3.Zero, ai.TrueVelocity);
            var human = Fire(1);
            Assert.Equal((byte)1, human.Flight);
            Assert.Equal(Fdp.Toolkit.Combat.PointMass.DragK(0.151f), human.DragK, 6);
        }

        /// <summary>A gun carrier of one mount of <paramref name="category"/> loading the catalogue's HEAT-MP round (it states a G7 coefficient), with no spread.</summary>
        private Entity CannonShooter(Fdp.Toolkit.Tkb.Domain.WeaponCategory category, float muzzle)
        {
            _world.RegisterComponent<TkbIdentity>();
            const long Gun = 9721;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            var gun = new Fdp.Interfaces.TkbTemplate("test gun carrier", Gun);
            gun.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto
                { Category = category, AmmoGuid = (ulong)Hrot.Map.Common.TkbEntityTypes.Munition_TankHeatMp, InitialAmmunition = 40, DamagePerHit = 100,
                  MuzzleVelocity = muzzle, Range = 3000f } } });
            db.Register(gun);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = SpawnShooter(Vector3.Zero, muzzleVelocity: muzzle);
            _world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)Gun });
            return man;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13341</c> (R-4458) — an AI tank gun's (and autocannon's) round flies the point mass and the gunner aims for its drop: flown by the same
        /// integrator from the muzzle, it passes within 0.5 m of the point 2 000 m away. 🔴 Red-proofs: the superelevation removed ⇒ it falls ~10 m short of the
        /// point; the cannon categories removed from the rule ⇒ a straight round, <c>Flight</c> 0.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WeaponCategory.TankGun)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.WeaponCategory.Autocannon)]
        public void CE13341_AnAiCannonRound_IsAimedForItsDrop_AndPassesThePoint(Fdp.Toolkit.Tkb.Domain.WeaponCategory category)
        {
            var man = CannonShooter(category, 1500f);
            var point = new Vector3(2000f, 0f, 2f);
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = point });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            var round = Assert.Single(Rounds());
            var proj = _world.GetComponent<BallisticProjectile>(round);
            Assert.Equal((byte)1, proj.Flight);
            Vector3 at = (Vector3)_world.GetComponent<SimTransform>(round).Position, prev = at;
            var v = proj.TrueVelocity;
            for (int i = 0; i < 600 && at.X < point.X; i++) { prev = at; at += Fdp.Toolkit.Combat.PointMass.Step(ref v, 1f / 60f, proj.DragK); }
            var crossing = Vector3.Lerp(prev, at, (point.X - prev.X) / (at.X - prev.X));
            Assert.InRange(Vector3.Distance(crossing, point), 0f, 0.5f);
        }

        /// <summary>⭐ <c>CE-13341</c> — small arms stay straight (D-199, narrowed): an AI machine gun's round of the same ammunition is <c>Flight</c> 0.
        /// 🔴 Red-proof: <c>MachineGun</c> added to the cannon rule ⇒ red.</summary>
        [Fact]
        public void CE13341_AnAiMachineGunRound_StaysStraight()
        {
            var man = CannonShooter(Fdp.Toolkit.Tkb.Domain.WeaponCategory.MachineGun, 800f);
            var point = new Vector3(600f, 0f, 2f);
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = point });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            var proj = _world.GetComponent<BallisticProjectile>(Assert.Single(Rounds()));
            Assert.Equal((byte)0, proj.Flight);
            Assert.Equal(0f, proj.DragK);
        }

        private System.Collections.Generic.List<Entity> Rounds()
        {
            var rounds = new System.Collections.Generic.List<Entity>();
            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) rounds.Add(e);
            return rounds;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3232</c> (B-10, docs/DESIGN_Civilians_And_Crowd_Control.md §7.11 LD-3) — a LAID-DOWN mount makes no round, whoever asked:
        /// on the brain's node from his own mask, on any other node from the replicated <see cref="WeaponAmmo"/> bit; taken up, it fires again.
        /// ✅ Red-proof: the FireProcessing gate dropped ⇒ a round is made ⇒ red.
        /// </summary>
        [Fact]
        public void CE3232_ALaidDownMount_MakesNoRound_HereOrAsAReplica_AndTakenUpItFires()
        {
            int Rounds() { int n = 0; foreach (var _ in _world.Query().With<BallisticProjectile>().Build()) n++; return n; }
            var shooter = SpawnShooter(Vector3.Zero);
            var target = SpawnTarget(new Vector3(10f, 0f, 0f));
            Assert.True(Fdp.Toolkit.Combat.WeaponLaying.LayDown(_world, shooter, 0));
            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);
            Assert.Equal(0, Rounds());

            Fdp.Toolkit.Combat.WeaponLaying.LayDown(_world, shooter, 0, down: false);
            _world.Bus.SwapBuffers();
            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);
            Assert.Equal(1, Rounds());

            // a replica (his brain runs elsewhere): the bit arrives in WeaponAmmo
            var replica = SpawnShooter(new Vector3(0f, 5f, 0f));
            _world.RegisterComponent<WeaponAmmo>();
            _world.AddComponent(replica, new WeaponAmmo { Count = 1, LaidDown = 1 });
            _world.Bus.SwapBuffers();
            PublishIntent(replica, target);
            _sys.Execute(_world, 0.016f);
            Assert.Equal(1, Rounds());
        }

        private Entity SpawnTarget(Vector3 position)
        {
            var entity = _world.CreateEntity();
            _world.AddComponent(entity, new SimTransform { Position = position, Rotation = Quaternion.Identity });
            return entity;
        }

        private void PublishIntent(Entity shooter, Entity target, int weaponIndex = 0)
        {
            _world.Bus.Publish(new WeaponFireIntent
            {
                Shooter     = shooter,
                Target      = target,
                WeaponIndex = weaponIndex,
            });
            _world.Bus.SwapBuffers();
        }

        // ── T007 SC-1: WeaponFireIntent spawns bullet + fires notification ──────

        /// <summary>
        /// BS1-T007 SC-1: A <see cref="WeaponFireIntent"/> with both entities alive must
        /// produce exactly one bullet entity with <see cref="BallisticProjectile"/> and
        /// position <see cref="CombatConstants.MuzzleOffsetMeters"/> along the aim line (CE-3059), with the shooter field set correctly.
        /// </summary>
        [Fact]
        public void FireProcessing_SpawnsBulletEntity_WhenWeaponFireIntentReceived()
        {
            var shooterPos = new Vector3(10f, 20f, 0f);
            var shooter    = SpawnShooter(shooterPos);
            var target     = SpawnTarget(new Vector3(20f, 20f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            Entity bulletEntity = default;
            foreach (var e in q)
            {
                bulletCount++;
                bulletEntity = e;
            }

            Assert.Equal(1, bulletCount);

            // ⭐ R-217 — the shot leaves from the shooter's EYE toward the middle of the target's silhouette (default standing soldier)
            var eye = shooterPos + new Vector3(0f, 0f, Fdp.Toolkit.Tkb.Parameters.EngineFallbacks.EyeHeightStanding);
            var aim = AimPoint.Middle(_world, target, out _, out _);   // ⭐ CE-2325 — his chest
            var tf = _world.GetComponent<SimTransform>(bulletEntity);
            AssertNear(eye + Vector3.Normalize(aim - eye) * CombatConstants.MuzzleOffsetMeters, tf.Position);

            var proj = _world.GetComponent<BallisticProjectile>(bulletEntity);
            Assert.Equal(shooter, proj.Shooter);
            Assert.Equal(tf.Position, proj.PreviousPosition);   // the swept ray starts at the muzzle, not inside the shooter's spot
        }

        /// <summary>⭐ <c>CE-4155</c> (SR-82) — a round THROWN BACK keeps its first thrower: the intent's <c>OriginalShooter</c> rides on the spawned
        /// round (a first throw leaves it Null). ✅ Red-proof: the spawn not copying it ⇒ Null ⇒ red.</summary>
        [Fact]
        public void CE4155_AThrownBackRound_CarriesItsFirstThrower_OnTheBullet()
        {
            var shooter = SpawnShooter(new Vector3(10f, 20f, 0f));
            var first   = SpawnShooter(new Vector3(40f, 20f, 0f));
            var target  = SpawnTarget(new Vector3(20f, 20f, 0f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = shooter, Target = target, WeaponIndex = 0, OriginalShooter = first });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Entity bullet = default;
            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) bullet = e;
            var proj = _world.GetComponent<BallisticProjectile>(bullet);
            Assert.Equal((shooter, first), (proj.Shooter, proj.OriginalShooter));
        }

        /// <summary>⭐ CE-3059 — a target closer than twice the muzzle offset: the bullet starts half way, so it is never
        /// spawned past the target (the swept ray would skip it).</summary>
        [Fact]
        public void FireProcessing_PointBlank_BulletStartsHalfWay_CE3059()
        {
            var shooter = SpawnShooter(new Vector3(0f, 0f, 0f));
            var target  = SpawnTarget(new Vector3(1f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
                AssertNear(new Vector3(0.5f, 0f, 0.5f * (1.7f + AimPoint.Middle(_world, target, out _, out _).Z)), _world.GetComponent<SimTransform>(e).Position);   // half way, eye 1.7 → his chest (CE-2325)
        }

        /// <summary>
        /// After spawning the bullet a <see cref="WeaponFireNotification"/> with the correct
        /// shooter and target entity handles must appear on the event bus.
        /// </summary>
        [Fact]
        public void FireProcessing_PublishesWeaponFireNotification_AfterBulletSpawned()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            // Notifications are published to the write buffer; swap to expose them.
            _world.Bus.SwapBuffers();

            var notifications = _world.Bus.Read<WeaponFireNotification>();
            Assert.Equal(1, notifications.Length);
            // PACK-P003: notification carries Entity handles, not network IDs.
            Assert.Equal(shooter, notifications[0].Shooter);
            Assert.Equal(target,  notifications[0].Target);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1111</c> (BS-1-DESIGN §5.4b F1) — the notification carries THE SHOT: the round entity spawned, where it left and how
        /// fast, one round, the sim time — so a viewer draws the shot fired, never the slot's default. 🔴 Red-proof: before F1 the
        /// notification carried only shooter, target and slot (every field below read default).
        /// </summary>
        [Fact]
        public void CE1111_TheNotification_CarriesTheShot()
        {
            _world.SetSingleton(new GlobalTime { TotalTime = 42.0 });
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));
            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();

            var n = Assert.Single(_world.Bus.Read<WeaponFireNotification>().ToArray());
            var round = Entity.Null;
            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) round = e;
            Assert.Equal(round, n.Round);
            AssertNear(_world.GetComponent<SimTransform>(round).Position, n.Origin);
            AssertNear(_world.GetComponent<SimVelocity>(round).Linear, n.Velocity);
            Assert.Equal(1, n.Quantity);
            Assert.Equal(42.0, n.FiredAt, 6);
            Assert.Equal(_world.GetComponent<BallisticProjectile>(round).Ammo, n.AmmoGuid);
        }

        // ── T007 SC-3: Dead entity → skip gracefully ────────────────────────

        /// <summary>
        /// BS1-T007 SC-3: When the shooter entity is destroyed before the system runs
        /// the event must be skipped silently (no bullet, no exception).
        /// </summary>
        [Fact]
        public void FireProcessing_SkipsEvent_WhenShooterEntityDead()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            // Destroy the shooter before the system ticks.
            PublishIntent(shooter, target);
            _world.DestroyEntity(shooter);

            var ex = Record.Exception(() => _sys.Execute(_world, 0.016f));
            Assert.Null(ex);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            foreach (var _ in q) bulletCount++;
            Assert.Equal(0, bulletCount);
        }

        /// <summary>
        /// When the target entity is dead, the system also skips without spawning a bullet.
        /// </summary>
        [Fact]
        public void FireProcessing_SkipsEvent_WhenTargetEntityDead()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _world.DestroyEntity(target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            foreach (var _ in q) bulletCount++;
            Assert.Equal(0, bulletCount);
        }

        // ── Bullet velocity uses muzzle velocity from computed direction ───────

        /// <summary>
        /// Bullet <see cref="SimVelocity.Linear"/> equals <c>direction × MuzzleVelocity</c>
        /// where direction is computed from the shooter-to-target vector.
        /// </summary>
        [Fact]
        public void FireProcessing_SetsBulletVelocity_UsingMuzzleVelocityAndComputedDirection()
        {
            const float muzzleVelocity = 800f;
            var shooter = SpawnShooter(Vector3.Zero, muzzleVelocity);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<SimVelocity>().With<BallisticProjectile>().Build();
            foreach (var e in q)
            {
                var vel = _world.GetComponent<SimVelocity>(e);
                AssertNear(Vector3.Normalize(new Vector3(10f, 0f, AimPoint.Middle(_world, target, out _, out _).Z - 1.7f)) * muzzleVelocity, vel.Linear);   // ⭐ R-217 eye → his chest (CE-2325)
                return;
            }

            Assert.Fail("No bullet entity found.");
        }

        // ── TD-5: Ordering proxy — bullet must exist when notification is consumed ──

        /// <summary>
        /// TD-5 ordering-constraint proxy for BS1-T007:
        /// The <see cref="WeaponFireNotification"/> must be published AFTER the bullet entity
        /// has been created.
        ///
        /// <para>
        /// <b>Behavioral proxy:</b> This test asserts that EVERY <see cref="WeaponFireNotification"/>
        /// consumed after the system runs has a corresponding live <see cref="BallisticProjectile"/>
        /// entity whose <c>Shooter</c> matches the <c>Shooter</c> in the notification.
        /// This would fail if:
        ///   (a) the notification is emitted but bullet creation is removed or skipped,
        ///   (b) the notification <c>Shooter</c> is wrong, or
        ///   (c) the bullet is created after an already-consumed notification.
        /// </para>
        /// </summary>
        [Fact]
        public void FireProcessing_BulletExistsWhenNotificationIsConsumed_OrderingProxy()
        {
            var shooterEntity = SpawnShooter(Vector3.Zero);
            var targetEntity  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooterEntity, targetEntity);
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();

            var notifications = _world.Bus.Read<WeaponFireNotification>();
            Assert.Equal(1, notifications.Length);

            // PACK-P003: notification carries Entity handles directly.
            Assert.Equal(shooterEntity, notifications[0].Shooter);

            var query = _world.Query().With<BallisticProjectile>().Build();
            bool bulletFound = false;
            foreach (var bulletEntity in query)
            {
                var proj = _world.GetComponent<BallisticProjectile>(bulletEntity);
                if (proj.Shooter == shooterEntity)
                {
                    bulletFound = true;
                    break;
                }
            }

            Assert.True(bulletFound,
                "No BallisticProjectile with the expected Shooter was found in the world when " +
                "WeaponFireNotification was consumed.  This indicates the bullet was either not " +
                "created or was created for the wrong shooter.");
        }

        // ── Physics collider ──────────────────────────────────────────────────

        /// <summary>
        /// Bullet <see cref="PhysicsCollider.CollisionLayer"/> and <see cref="PhysicsCollider.Radius"/>
        /// must match the combat constants.
        /// </summary>
        [Fact]
        public void FireProcessing_SetsPhysicsCollider_WithBulletLayer()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<PhysicsCollider>().With<BallisticProjectile>().Build();
            foreach (var e in q)
            {
                var collider = _world.GetComponent<PhysicsCollider>(e);
                Assert.Equal(CombatConstants.BulletCollisionLayer, collider.CollisionLayer);
                Assert.Equal(CombatConstants.BulletColliderRadius, collider.Radius);
                return;
            }

            Assert.Fail("No bullet entity with PhysicsCollider found.");
        }

        // ── CE-198: the Muscle executes the Brain's order, whoever owns the shooter ───
        //
        // These three rails REPLACE TD-6's pair, which asserted the opposite
        // (FireProcessing_SkipsBullet_WhenShooterNotAuthoritative /
        //  FireProcessing_SpawnsBullet_WhenShooterIsAuthoritative).
        //
        // ⚠ WHY THE OLD PAIR STAYED GREEN WHILE THE FEATURE WAS DEAD: both constructed
        //   NetworkAuthority by hand — primaryOwnerId 2 (a KNOWN other owner) and 1 (self).
        //   Production on the Muscle produces NEITHER: EntityMasterIngressTranslator stamps
        //   ghosts with the unknown-owner sentinel primaryOwnerId = -1, so HasAuthority was
        //   false for every combatant and no bullet was ever spawned on any topology.
        //   The shape the suite never built is the shape production always has.

        /// <summary>
        /// ⭐ THE RAIL THAT WOULD HAVE CAUGHT CE-198. A ghost shooter carrying the Muscle's real
        /// production shape — the unknown-owner sentinel <c>PrimaryOwnerId = -1</c> — still spawns
        /// a bullet, because the Muscle executes the shot the Brain ordered.
        /// </summary>
        [Fact]
        public void FireProcessing_SpawnsBullet_ForAGhostShooterWithTheUnknownOwnerSentinel()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            // Exactly what EntityMasterIngressTranslator writes for a ghost on the Muscle.
            _world.AddComponent(shooter, new NetworkAuthority(primaryOwnerId: -1, localNodeId: 1));
            var target = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            foreach (var _ in q) bulletCount++;
            Assert.Equal(1, bulletCount);

            _world.Bus.SwapBuffers();
            Assert.Equal(1, _world.Bus.Read<WeaponFireNotification>().Length);
        }

        /// <summary>
        /// A shooter owned by a DIFFERENT node also fires: the Brain that sent the order is the
        /// owner, and the Muscle that received it is not. Gating on ownership here is what broke
        /// the kill chain — see the comment block in <c>FireProcessingSystem</c>.
        /// </summary>
        [Fact]
        public void FireProcessing_SpawnsBullet_WhenAnotherNodeOwnsTheShooter()
        {
            var shooter = SpawnShooterNonAuthoritative(Vector3.Zero);
            var target  = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(shooter, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            foreach (var _ in q) bulletCount++;
            Assert.Equal(1, bulletCount);
        }

        /// <summary>
        /// The self-owned case (AllInOne / a locally created entity) is unchanged.
        /// </summary>
        [Fact]
        public void FireProcessing_SpawnsBullet_WhenShooterIsAuthoritative()
        {
            var entity = _world.CreateEntity();
            _world.AddComponent(entity, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _world.AddComponent(entity, new WeaponState { MuzzleVelocity = 800f, Ammo = 10 });
            _world.AddComponent(entity, new NetworkAuthority(primaryOwnerId: 1, localNodeId: 1));

            var target = SpawnTarget(new Vector3(10f, 0f, 0f));

            PublishIntent(entity, target);
            _sys.Execute(_world, 0.016f);

            var q = _world.Query().With<BallisticProjectile>().Build();
            int bulletCount = 0;
            foreach (var _ in q) bulletCount++;
            Assert.Equal(1, bulletCount);
        }

        /// <summary>
        /// ⭐ <c>CE-3236</c> (B-14, §7.15 VC-2/VC-7) — a canister fired fresh carries its warhead's burn; one thrown back carries the burn the
        /// intent names (what it had left in the hand). ✅ Red-proof: the intent's burn ignored ⇒ the thrown one burns 90 s again ⇒ red.
        /// </summary>
        [Fact]
        public void CE3236_ACanister_FliesWithItsBurn_AThrownBackOneWithWhatItHadLeft()
        {
            const long Canister = 9601;
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var round = new Fdp.Interfaces.TkbTemplate("test gas canister", Canister);
            round.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WarheadDto { Kind = Fdp.Toolkit.Tkb.Domain.WarheadKind.Irritant, CloudRadiusM = 8f, CloudSeconds = 90f });
            db.Register(round);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var fresh  = SpawnShooter(Vector3.Zero);
            var thrown = SpawnShooter(new Vector3(0, 50, 0));
            var target = SpawnTarget(new Vector3(100, 0, 0));

            _world.Bus.Publish(new WeaponFireIntent { Shooter = fresh,  Target = target, AmmoGuid = Canister });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = thrown, Target = target, AmmoGuid = Canister, BurnSeconds = 33f });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            var burn = new System.Collections.Generic.Dictionary<Entity, (float Burn, bool Vents)>();
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
            {
                var bp = _world.GetComponent<BallisticProjectile>(e);
                burn[bp.Shooter] = (bp.BurnSeconds, (bp.Warhead & WarheadRound.Vents) != 0);
            }
            Assert.Equal((90f, true), burn[fresh]);
            Assert.Equal((33f, true), burn[thrown]);
        }

        /// <summary>
        /// ⭐ <c>CE-3071</c> — the bullet carries the FIRED mount's munition, read from the TKB by the shooter's type and the
        /// request's WeaponIndex (mount 1 = the TOW here). A shooter with no TKB numbers fires an unknown munition: the flat
        /// default damage and penetration 0.
        /// </summary>
        [Fact]
        public void CE3071_TheBullet_CarriesTheFiredMountsMunition()
        {
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t  = new Fdp.Interfaces.TkbTemplate("Bradley", 101);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Penetration = 60,  DamagePerHit = 60 },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Penetration = 800, DamagePerHit = 2000 },
            } });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var bradley = SpawnShooter(Vector3.Zero);
            _world.AddComponent(bradley, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(101) });
            var plain   = SpawnShooter(new Vector3(0, 50, 0));
            var target  = SpawnTarget(new Vector3(100, 0, 0));

            _world.Bus.Publish(new WeaponFireIntent { Shooter = bradley, Target = target, WeaponIndex = 1 });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = plain,   Target = target, WeaponIndex = 0 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            var bullets = new System.Collections.Generic.Dictionary<Entity, BallisticProjectile>();
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
            {
                var bp = _world.GetComponent<BallisticProjectile>(e);
                bullets[bp.Shooter] = bp;
            }
            Assert.Equal(800f,  bullets[bradley].Penetration);
            Assert.Equal(2000f, bullets[bradley].Damage);
            Assert.Equal(0f,    bullets[plain].Penetration);
            Assert.Equal(CombatConstants.DefaultBulletDamage, bullets[plain].Damage);
        }

        /// <summary>
        /// ⭐⭐ M8 (D-I) — a mount with NO loadout fires its one round exactly as before (the intent names none: the mount's
        /// <c>AmmoGuid</c>, penetration and damage); the intent's LOADED round is fired with ITS numbers — HE-FRAG: 50 mm, 600, and its
        /// warhead (the round is an area round).
        /// </summary>
        [Fact]
        public void M8_AMountWithNoLoadout_FiresItsOneRound_AsBefore_AndTheLoadedRound_IsFiredWithItsNumbers()
        {
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            M8Rounds.Register(db);
            var t = new Fdp.Interfaces.TkbTemplate("Tank", M8Rounds.TankGunType);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts = { M8Rounds.TankGun(withLoadout: false) } });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var asBefore = SpawnShooter(Vector3.Zero);
            _world.AddComponent(asBefore, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(M8Rounds.TankGunType) });
            var loaded = SpawnShooter(new Vector3(0, 50, 0));
            _world.AddComponent(loaded, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(M8Rounds.TankGunType) });
            var target = SpawnTarget(new Vector3(100, 0, 0));

            _world.Bus.Publish(new WeaponFireIntent { Shooter = asBefore, Target = target });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = loaded,   Target = target, AmmoGuid = M8Rounds.He });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            var bullets = new System.Collections.Generic.Dictionary<Entity, BallisticProjectile>();
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
            {
                var bp = _world.GetComponent<BallisticProjectile>(e);
                bullets[bp.Shooter] = bp;
            }
            Assert.Equal(M8Rounds.Apfsds, bullets[asBefore].Ammo);
            Assert.Equal(600f,  bullets[asBefore].Penetration);
            Assert.Equal(1100f, bullets[asBefore].Damage);
            Assert.Equal(0, bullets[asBefore].Warhead & WarheadRound.Area);
            Assert.Equal(M8Rounds.He, bullets[loaded].Ammo);
            Assert.Equal(50f,  bullets[loaded].Penetration);
            Assert.Equal(600f, bullets[loaded].Damage);
            Assert.NotEqual(0, bullets[loaded].Warhead & WarheadRound.Area);
        }

        /// <summary>⭐ LR-1 + LR-2 (Hrot docs/DESIGN_Visual_Effects.md §8.5, R-271) — a mount with a tracer MIX fires its tracer munition
        /// one shot in <c>TracerEvery</c>; the tracer round (its munition has a look) becomes a lightweight replicated entity —
        /// <c>TkbIdentity</c> = the munition + <c>LightweightRound</c>; an ordinary ball round gets neither. The mix changes WHAT the round
        /// is, never its damage or penetration (both stay the mount's).</summary>
        [Fact]
        public void LR1_ATracerMixedOneInFive_IsALightweightRound_BallStaysLocal_DamageUnchanged()
        {
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterComponent<LightweightRound>();
            _world.RegisterComponent<ShotOrdinal>();
            const long Ball = 6003, Tracer = 6004;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var rifleman = new Fdp.Interfaces.TkbTemplate("Rifleman", 101);
            rifleman.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Penetration = 5, DamagePerHit = 25, AmmoGuid = Ball, TracerAmmoGuid = Tracer, TracerEvery = 5 },
            } });
            db.Register(rifleman);
            db.Register(new Fdp.Interfaces.TkbTemplate("5.56x45 ball", Ball));
            var tracer = new Fdp.Interfaces.TkbTemplate("5.56x45 tracer", Tracer) { DisType = new DISEntityType { Kind = 2, Domain = 8 } };
            tracer.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MunitionVisualDto { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Bullet, Tracer = true });
            db.Register(tracer);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var shooter = SpawnShooter(Vector3.Zero);
            _world.AddComponent(shooter, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(101) });
            var target = SpawnTarget(new Vector3(100, 0, 0));
            var types = new System.Collections.Generic.List<long>();
            for (int i = 0; i < 10; i++)
            {
                PublishIntent(shooter, target);
                _sys.Execute(_world, 0.016f);
            }
            int lightweight = 0;
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
            {
                var bp = _world.GetComponent<BallisticProjectile>(e);
                types.Add(bp.Ammo);
                Assert.Equal(25f, bp.Damage);
                Assert.Equal(5f, bp.Penetration);
                bool isTracer = bp.Ammo == Tracer;
                Assert.Equal(isTracer, _world.HasComponent<LightweightRound>(e));
                Assert.Equal(isTracer, _world.HasComponent<TkbIdentity>(e));
                if (isTracer)
                {
                    lightweight++;
                    Assert.Equal(Tracer, _world.GetComponent<TkbIdentity>(e).TkbType);
                    Assert.Equal(2, _world.GetDisType(e).Kind);
                }
            }
            Assert.Equal(10, types.Count);
            Assert.Equal(2, lightweight);                                            // shots 5 and 10
            Assert.Equal(8, types.FindAll(t => t == Ball).Count);
        }

        /// <summary>⭐ <c>CE-3089</c> (G7, W5) — the bullet flies at the FIRED mount's muzzle velocity (TKB); mount 0, or a mount that
        /// declares none, keeps the shooter's WeaponState velocity. ✅ Red-proof: read <c>weapon.MuzzleVelocity</c> only ⇒ 800, red.</summary>
        [Fact]
        public void CE3089_TheBullet_FliesAtTheFiredMountsMuzzleVelocity()
        {
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t  = new Fdp.Interfaces.TkbTemplate("Bradley", 101);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
            {
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Penetration = 60,  DamagePerHit = 60 },
                new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { Penetration = 800, DamagePerHit = 2000, MuzzleVelocity = 300f },
            } });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var tow = SpawnShooter(Vector3.Zero, muzzleVelocity: 800f);
            _world.AddComponent(tow, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(101) });
            var gun = SpawnShooter(new Vector3(0, 50, 0), muzzleVelocity: 800f);
            _world.AddComponent(gun, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(101) });
            var target = SpawnTarget(new Vector3(100, 0, 0));

            _world.Bus.Publish(new WeaponFireIntent { Shooter = tow, Target = target, WeaponIndex = 1 });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = gun, Target = target, WeaponIndex = 0 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            var speed = new System.Collections.Generic.Dictionary<Entity, float>();
            foreach (var e in _world.Query().With<BallisticProjectile>().With<SimVelocity>().Build())
                speed[_world.GetComponent<BallisticProjectile>(e).Shooter] = _world.GetComponent<SimVelocity>(e).Linear.Length();
            Assert.Equal(300f, speed[tow], 2);
            Assert.Equal(800f, speed[gun], 2);
        }

        // ── E4 (docs/DESIGN_Visual_Effects.md VE-K, §6b) — the round leaves from the posed barrel ─────────────────────────────

        /// <summary>A tank type with one turret (pivot −0.5, 1.9 m up, trunnion 1.6 m ahead of it) and a 5 m barrel on it; the turret
        /// part is built and its pose set by the caller.</summary>
        private (Entity Tank, Entity Turret) TurretedTank(Vector3 at, float azimuth, float elevation)
        {
            _world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _world.RegisterComponent<Fdp.Toolkit.Replication.Components.PartMetadata>();
            _world.RegisterComponent<TurretPose>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("Tank", 77);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.TurretSuiteDto { Turrets =
                { new Fdp.Toolkit.Tkb.Domain.TurretDto { PivotX = -0.5f, PivotZ = 1.9f, TrunnionX = 1.6f, ElevationMaxDeg = 30f } } });
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
                { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { TurretIndex = 0, MuzzleOffsetX = 5f, MuzzleVelocity = 1500f } } });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var tank = SpawnShooter(at, 1500f);
            _world.AddComponent(tank, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(77) });
            var turret = TurretParts.Ensure(_world, tank, 0);
            _world.SetComponent(turret, new TurretPose { Azimuth = (Fdp.Core.Angle)(azimuth), Elevation = (Fdp.Core.Angle)(elevation) });
            return (tank, turret);
        }

        /// <summary>⭐ E4 — the trunnion-then-pivot posing: turret turned 90° left and the gun 10° up puts the muzzle LEFT of the hull, 5 m
        /// out from a trunnion that itself swung left, and 5·sin 10° up.</summary>
        [Fact]
        public void E4_TheMuzzle_IsTheBarrelTip_PosedByTheTurret()
        {
            var (tank, _) = TurretedTank(new Vector3(100f, 50f, 0f), MathF.PI / 2f, 10f * MathF.PI / 180f);
            Assert.True(Muzzle.TryOf(_world, tank, 0, out var muzzle));
            float reach = 1.6f + 5f * MathF.Cos(10f * MathF.PI / 180f);   // trunnion + the barrel's horizontal reach, from the pivot axis
            AssertNear(new Vector3(100f - 0.5f, 50f + reach, 1.9f + 5f * MathF.Sin(10f * MathF.PI / 180f)), muzzle);

            var rifleman = SpawnShooter(Vector3.Zero);
            Assert.False(Muzzle.TryOf(_world, rifleman, 0, out _));   // no muzzle data: the caller keeps its own answer
        }

        /// <summary>⭐ E4 — the round of a turreted type leaves from that point (the flash and the tracer use the same one), flying to the
        /// target from there; a target closer than twice the barrel's distance keeps today's start (CE-3059's half-way clamp).</summary>
        [Fact]
        public void E4_ATurretedRound_LeavesFromTheBarrel_ButNotPastHalfWay()
        {
            var (tank, _) = TurretedTank(Vector3.Zero, 0f, 0f);
            var far = SpawnTarget(new Vector3(400f, 0f, 0f));
            PublishIntent(tank, far);
            _sys.Execute(_world, 0.016f);
            Assert.True(Muzzle.TryOf(_world, tank, 0, out var barrel));
            Vector3? start = null;
            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) start = _world.GetComponent<SimTransform>(e).Position;
            Assert.NotNull(start);
            AssertNear(barrel, start!.Value);
            AssertNear(new Vector3(6.1f, 0f, 1.9f), barrel);

            foreach (var e in _world.Query().With<BallisticProjectile>().Build()) _world.DestroyEntity(e);
            var close = SpawnTarget(new Vector3(8f, 0f, 0f));   // the muzzle (~6 m from the eye) is past half way to it
            _world.Bus.SwapBuffers();
            PublishIntent(tank, close);
            _sys.Execute(_world, 0.016f);
            foreach (var e in _world.Query().With<BallisticProjectile>().Build())
                Assert.True(Vector3.Distance(_world.GetComponent<SimTransform>(e).Position, barrel) > 1f, "a close target: today's start, not the barrel");
        }
        // ── Q94 A (R-3018) — the muscle answers every request: fired with its id, or refused with the reason ─────────────────

        /// <summary><c>bt-range</c> and the RPG man's type (launcher at (−0.64, −0.73, +0.86)) — the live <c>ua-rpg-window</c> case,
        /// as <c>AimAndFireExecutorTests.RpgManOnBtRange</c> builds it.</summary>
        private Entity RpgManOnBtRange(Vector3 at)
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            _world.SetSingletonManaged(terrain);
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("RPG man", 9218);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
                { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { TurretIndex = -1, MuzzleOffsetX = -0.64f, MuzzleOffsetY = -0.73f, MuzzleOffsetZ = 0.86f, MuzzleVelocity = 115f } } });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = SpawnShooter(at, 115f);
            _world.AddComponent(man, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(9218) });
            return man;
        }

                private int RoundsFlown() { int n = 0; foreach (var _ in _world.Query().With<BallisticProjectile>().Build()) n++; return n; }

        private WeaponFireNotification TheAnswer()
        {
            _world.Bus.SwapBuffers();
            var answers = _world.Bus.Read<WeaponFireNotification>().ToArray();
            Assert.Single(answers);
            return answers[0];
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13337</c> (R-4457) — on the hill-attack ridge an AI TANK GUN at the spot its commander first sees over (y 188: eye 2.5 m clears, the bore
        /// 2.2 m meets the ground past the flat top) is REFUSED <see cref="FireRefusal.Masked"/> — no round into the crest; on the flat top (y 212) the same
        /// shot flies. A RIFLE is not judged by the crest (its own 2 m cover rule only). 🔴 Red-proof: <c>CrestMasked</c> off ⇒ a round flies from y 188.
        /// </summary>
        [Fact]
        public void CE13337_AnAiTankGunBehindTheCrest_IsRefusedMasked_OnTheTopItFires_ARifleIsNotJudged()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "hill-attack-ridge");
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "hill-attack-ridge.world.geojson")),
                "hill-attack-ridge", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            _world.SetSingletonManaged(terrain);
            _world.RegisterComponent<TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Fdp.Interfaces.TkbTemplate Type(string name, long id, Fdp.Toolkit.Tkb.Domain.WeaponCategory cat)
            {
                var t = new Fdp.Interfaces.TkbTemplate(name, id);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.SensorCapabilitiesDto { EyeHeightStanding = 2.5f });
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto { Mounts =
                    { new Fdp.Toolkit.Tkb.Domain.WeaponMountDto { TurretIndex = -1, MuzzleOffsetZ = 2.2f, MuzzleOffsetY = 0f, MuzzleVelocity = 1500f, Category = cat } } });
                db.Register(t);
                return t;
            }
            Type("crest tank", 9301, Fdp.Toolkit.Tkb.Domain.WeaponCategory.TankGun);
            Type("crest rifle", 9302, Fdp.Toolkit.Tkb.Domain.WeaponCategory.SmallArms);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            Entity Shooter(float y, long type)
            {
                var e = SpawnShooter(new Vector3(275f, y, terrain.GroundHeightAt(275f, y)), 1500f);
                _world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
                return e;
            }
            var target = SpawnTarget(new Vector3(275f, 380f, 0f));

            var behind = Shooter(188f, 9301);
            _world.Bus.Publish(new WeaponFireIntent { Shooter = behind, Target = target, RequestId = 21 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(0, RoundsFlown());
            Assert.Equal(FireRefusal.Masked, TheAnswer().Refusal);

            var onTop = Shooter(212f, 9301);
            _world.Bus.Publish(new WeaponFireIntent { Shooter = onTop, Target = target, RequestId = 22 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(1, RoundsFlown());
            Assert.True(TheAnswer().Fired);

            Assert.False(Fdp.Toolkit.Combat.LineOfFire.CrestMasked(_world, Shooter(188f, 9302), 0, new Vector3(275f, 380f, 1f)), "a rifle is not judged by the crest");
            Assert.True(Fdp.Toolkit.Combat.LineOfFire.CrestMasked(_world, behind, 0, new Vector3(275f, 380f, 1f)));
        }

        /// <summary>
        /// ⭐⭐ <c>Q94 A-4</c> (R-3018) — the RPG man at House A's window asks to fire down into his own frame (<c>CE-2218</c>): the MUSCLE,
        /// with the live terrain, refuses — no round, one answer naming request 9 and <see cref="FireRefusal.Masked"/>. The same weapon in
        /// the open fires, and its answer names its request too. 🔴 Red-proof: drop the muscle's <c>MuzzleMasked</c> refusal ⇒ a round flies.
        /// </summary>
        [Fact]
        public void Q94_AMaskedShot_IsRefusedByTheMuscle_AnOpenOne_IsFired_EachAnswerNamesItsRequest()
        {
            var man = RpgManOnBtRange(new Vector3(107.1f, 100.9f, 3f));
            var ifv = SpawnTarget(new Vector3(100.03f, 92.85f, 0.5f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, Target = ifv, RequestId = 9 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            Assert.Equal(0, RoundsFlown());
            var no = TheAnswer();
            Assert.Equal(FireRefusal.Masked, no.Refusal);
            Assert.False(no.Fired);
            Assert.Equal(9u, no.RequestId);
            Assert.Equal(0, no.Quantity);
            Assert.Equal(man, no.Shooter);

            _world.SetComponent(man, new SimTransform { Position = new Vector3(149f, 10f, 0f), Rotation = Quaternion.Identity });
            var open = SpawnTarget(new Vector3(149f, 27f, 0f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, Target = open, RequestId = 10 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);

            Assert.Equal(1, RoundsFlown());
            var yes = TheAnswer();
            Assert.True(yes.Fired);
            Assert.Equal(10u, yes.RequestId);
            Assert.Equal(1, yes.Quantity);
        }

        /// <summary>
        /// ⭐⭐ <c>Q94 A-4</c> (R-3018) — a DIRECT round at a POINT is judged the same way: the RPG man's blind round down into his own
        /// window frame is refused <see cref="FireRefusal.Masked"/> (the brain no longer checks it); the same round at a point across open
        /// ground flies. 🔴 Red-proof: drop the at-point <c>MuzzleMasked</c> refusal ⇒ a round flies from the window.
        /// </summary>
        [Fact]
        public void Q94_AMaskedRoundAtAPoint_IsRefusedByTheMuscle_AnOpenOne_Flies()
        {
            var man = RpgManOnBtRange(new Vector3(107.1f, 100.9f, 3f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = new Vector3(100.03f, 92.85f, 1.49f), RequestId = 11 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(0, RoundsFlown());
            var no = TheAnswer();
            Assert.Equal(FireRefusal.Masked, no.Refusal);
            Assert.Equal(11u, no.RequestId);

            _world.SetComponent(man, new SimTransform { Position = new Vector3(149f, 10f, 0f), Rotation = Quaternion.Identity });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = new Vector3(149f, 27f, 1f), RequestId = 12 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(1, RoundsFlown());
            Assert.True(TheAnswer().Fired);
        }

        /// <summary>A parked van (car-body, 4.5 × 1.8 × 2.2 m) centred at x on the line y = 0 — a static obstacle prism, as the bake makes one.</summary>
        private void CarWorld(float x)
        {
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            var car = Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new Vector3(x, 0f, 0f), 0f, new Fdp.Toolkit.Terrain.ObstacleShape { Length = 4.5f, Width = 1.8f, Height = 2.2f },   // van height: above the test man's eye line (no posture ⇒ the default eye)
                Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("car-body", "t"), "obstacle:1");
            _world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { BoundsMin = new Vector2(-100, -100), BoundsMax = new Vector2(100, 100), Prisms = new[] { car } });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3571</c> (option A) — a BLIND round at a point is refused <see cref="FireRefusal.Masked"/> when its own side's cover stops it — a car whose near
        /// face is 2.25 m out, past <see cref="Fdp.Toolkit.Combat.LineOfFire.MuzzleClearanceM"/> (the measured <c>uf-car-shootout</c> case); the same burst at a
        /// point just behind a car near the TARGET (the far half) flies. 🔴 Red-proof: the at-point branch back on <c>MuzzleMasked</c> ⇒ the first round flies.
        /// ⭐ <c>CE-2584</c> — and a burst 95 m out past a car ~28 m out (a building in <c>pc-defend-house</c>) flies too: that is not his cover. 🔴 Red-proof:
        /// the near-half rule (<c>stopT &lt; 0.5</c>) back ⇒ the third round is held.
        /// </summary>
        [Fact]
        public void CE3571_ABlindRoundStoppedByItsOwnSidesCover_IsRefused_ABurstAtTheEnemysCover_Flies()
        {
            CarWorld(4.5f);   // near face at x 2.25 — 2.25 m from a shooter at the origin, the round from his eye
            var man = SpawnShooter(new Vector3(0f, 0f, 0f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = new Vector3(60f, 0f, 1f), RequestId = 21 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(0, RoundsFlown());
            Assert.Equal(FireRefusal.Masked, TheAnswer().Refusal);

            CarWorld(55f);    // the cover is round the enemy's spot (the far half of the line)
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = new Vector3(60f, 0f, 1f), RequestId = 22 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(1, RoundsFlown());
            Assert.True(TheAnswer().Fired);

            CarWorld(30f);    // ⭐ CE-2584 — something ~28 m out on a 95 m line: the near half, but not his own cover
            _world.Bus.Publish(new WeaponFireIntent { Shooter = man, AtPoint = true, TargetPoint = new Vector3(95f, 0f, 1f), RequestId = 23 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            Assert.Equal(2, RoundsFlown());
            Assert.True(TheAnswer().Fired);
        }

        /// <summary>
        /// ⭐ <c>Q94 A</c> (R-3018) — a request the muscle cannot honour (no weapon yet, a laid-down mount) is ANSWERED with
        /// <see cref="FireRefusal.CannotFire"/>, so the brain's ledger clears its reservation instead of waiting out the timeout.
        /// 🔴 Red-proof: drop the <c>Refuse</c> on either guard ⇒ no answer.
        /// </summary>
        [Fact]
        public void Q94_AShotTheMuscleCannotMake_IsAnsweredCannotFire()
        {
            var unarmed = _world.CreateEntity();
            _world.AddComponent(unarmed, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var target = SpawnTarget(new Vector3(10f, 0f, 0f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = unarmed, Target = target, RequestId = 3 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            var a = TheAnswer();
            Assert.Equal(FireRefusal.CannotFire, a.Refusal);
            Assert.Equal(3u, a.RequestId);

            var laid = SpawnShooter(new Vector3(0f, 5f, 0f));
            Assert.True(Fdp.Toolkit.Combat.WeaponLaying.LayDown(_world, laid, 0));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = laid, Target = target, RequestId = 4 });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            var b = TheAnswer();
            Assert.Equal(FireRefusal.CannotFire, b.Refusal);
            Assert.Equal(4u, b.RequestId);
            Assert.Equal(0, RoundsFlown());
        }

        /// <summary>⭐ <c>CE-11033</c> (R-11013; DESIGN_Weapon_Layers §5l) — the muscle copies the brain's burst stamp from the intent to the notification
        /// (a fired round and a REFUSED one); an intent with none (a player's round) stays 0. ✅ Red-proof: drop the copy ⇒ the stamp reads 0.</summary>
        [Fact]
        public void CE11033_TheMuscleCopiesTheBurstStampFromTheIntentToTheNotification()
        {
            var shooter = SpawnShooter(Vector3.Zero);
            var target = SpawnTarget(new Vector3(40f, 0f, 0f));
            _world.Bus.Publish(new WeaponFireIntent { Shooter = shooter, Target = target, BurstId = 0x1234_0502u, BurstRounds = 3, BurstIndex = 2 });
            _world.Bus.Publish(new WeaponFireIntent { Shooter = shooter, Target = target });   // a player's round: no burst
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var all = _world.Bus.Read<WeaponFireNotification>().ToArray();
            Assert.Equal(2, all.Length);
            Assert.Equal((0x1234_0502u, (byte)3, (byte)2), (all[0].BurstId, all[0].BurstRounds, all[0].BurstIndex));
            Assert.Equal((0u, (byte)0, (byte)0), (all[1].BurstId, all[1].BurstRounds, all[1].BurstIndex));
        }
    }
}
