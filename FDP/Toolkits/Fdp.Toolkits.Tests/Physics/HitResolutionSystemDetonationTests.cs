using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Systems;
using Xunit;

namespace Fdp.Toolkit.Physics.Tests
{
    /// <summary>
    /// Tests for <see cref="HitResolutionSystem"/> focused on the PACK-P003 requirement:
    /// bullet impacts must emit both a <see cref="HitEvent"/> and a
    /// <see cref="DetonationNotification"/> with local ECS <see cref="Entity"/> handles;
    /// LOS-check rays must emit neither.
    ///
    /// <b>PACK-P003:</b> <see cref="HitResolutionSystem"/> no longer requires
    /// <see cref="Fdp.Toolkit.Replication.Services.NetworkEntityMap"/> — it always emits
    /// <see cref="DetonationNotification"/> with local ECS handles.
    /// </summary>
    public class HitResolutionSystemDetonationTests : IDisposable
    {
        private readonly EntityRepository    _world;
        private readonly HitResolutionSystem _sys;

        public HitResolutionSystemDetonationTests()
        {
            _world = PhysicsTestWorldFactory.Create();

            // Register DetonationNotification for PACK-P003 paths.
            _world.RegisterEvent<DetonationNotification>();

            // PACK-P003: no-arg constructor — no NetworkEntityMap needed.
            _sys = new HitResolutionSystem();
        }

        public void Dispose()
        {
            PhysicsTestWorldFactory.DisposeBatch(_world);
        }

        // ── SC-1: Bullet hit → HitEvent AND DetonationNotification ───────────

        /// <summary>
        /// PACK-P003 SC-1: A bullet-ray hit must publish both <see cref="HitEvent"/> and
        /// <see cref="DetonationNotification"/> with the correct local ECS entity handles
        /// and world-space hit position.
        /// </summary>
        [Fact]
        public void BulletHit_EmitsBothHitEvent_AndDetonationNotification()
        {
            // Arrange
            const int bulletIdx = 7;

            var hitEntity     = _world.CreateEntity();
            var shooterEntity = _world.CreateEntity();

            // Build the ray: start at (0,0,0), end at (10,0,0), hit at T=0.5 -> world pos (5,0,0).
            var rayStart = new Vector3(0f, 0f, 0f);
            var rayEnd   = new Vector3(10f, 0f, 0f);

            _world.Bus.Publish(new RaycastResultEvent
            {
                Hit = new RaycastHit
                {
                    HasHit       = 1,
                    RayId        = PhysicsConstants.PackBulletRayId(bulletIdx),
                    HitEntity    = hitEntity,
                    IgnoreEntity = shooterEntity,  // BallisticsSystem sets IgnoreEntity = bullet's Shooter
                    Start        = rayStart,
                    End          = rayEnd,
                    T            = 0.5f,
                }
            });
            _world.Bus.SwapBuffers();

            // Act
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();

            // Assert — HitEvent still published
            var hitEvents = _world.Bus.Read<HitEvent>();
            Assert.Equal(1, hitEvents.Length);
            Assert.Equal(hitEntity, hitEvents[0].HitEntity);

            // Assert — DetonationNotification also published with Entity handles
            var detonations = _world.Bus.Read<DetonationNotification>();
            Assert.Equal(1, detonations.Length);

            var det = detonations[0];
            // PACK-P003: Entity handles, not network IDs.
            Assert.Equal(hitEntity,     det.Target);
            Assert.Equal(shooterEntity, det.Shooter);

            // Hit position = rayStart + 0.5f * (rayEnd - rayStart) = (5, 0, 0)
            Assert.Equal(5f, det.HitX, precision: 4);
            Assert.Equal(0f, det.HitY, precision: 4);
            Assert.Equal(0f, det.HitZ, precision: 4);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-5, R-3099) — an ARROW / a BOLT (a round whose look <c>Sticks</c>) that strikes a PART writes a <c>HitMarks</c> entry of kind <c>Arrow</c> / <c>Bolt</c> (the
        /// viewer draws the shaft out of the part, kept when he falls); an ordinary bullet writes <c>Bullet</c>; a hit with NO part (an animal is a plain cylinder, R-3099) writes NO mark at all.
        /// 🔴 Red-proof: the mark kind fixed at Bullet ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_AnArrowOnAPart_WritesAnArrowMark_ABoltABoltMark_ABulletABulletMark_NoPartNoMark()
        {
            const long Arrow = 9066, Bolt = 9067, Ball = 9001;
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            _world.RegisterComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            foreach (var (id, bolt) in new[] { (Arrow, false), (Bolt, true) })
            {
                var t = new Fdp.Interfaces.TkbTemplate("round" + id, id);
                t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MunitionVisualDto { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Arrow, Sticks = true, Bolt = bolt });
                db.Register(t);
            }
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            Fdp.Toolkit.Physics.BodyParts.HitMarkKind MarkOf(long ammo, byte hasPart)
            {
                var bullet = _world.CreateEntity();
                _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Damage = 45f, Penetration = 4f, Ammo = ammo });
                var man = _world.CreateEntity();
                _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
                {
                    HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = man, Start = new Vector3(0, 0, 1.6f), End = new Vector3(10, 0, 1.6f),
                    T = 0.5f, HasBodyPart = hasPart, BodyPart = 4, Face = 1, LocalPoint = new Vector3(0.5f, 0f, 0.1f),
                } });
                _world.Bus.SwapBuffers();
                _sys.Execute(_world, 0.016f);
                _world.Bus.SwapBuffers();
                if (!_world.HasComponent<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man)) return 0;
                Assert.True(_world.GetComponentRO<Fdp.Toolkit.Physics.BodyParts.HitMarks>(man).TryGet(0, out _, out _, out _, out var kind));
                return kind;
            }

            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Arrow, MarkOf(Arrow, 1));
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bolt, MarkOf(Bolt, 1));
            Assert.Equal(Fdp.Toolkit.Physics.BodyParts.HitMarkKind.Bullet, MarkOf(Ball, 1));
            Assert.Equal((Fdp.Toolkit.Physics.BodyParts.HitMarkKind)0, MarkOf(Arrow, 0));   // an animal (no part box): the arrow wounds it, no mark
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> PART C ③ (AN-20b) — a round into a FLOCK (ONE entity drawn as N birds): a chance PER DRAWN BIRD it passes (<c>FlockHits</c>) — a hit lowers the flock's count by ONE, requests ONE dead lone bird
        /// at the strike (the flock's <c>LoneType</c>), consumes the round (TearDown) and publishes NO damage (no HitEvent, no detonation: the flock's own health is never the target); a miss lets the round fly on (not torn
        /// down). The roll is deterministic (flock, count, round): the same rounds give the same birds, and the steady roll allocates nothing. 🔴 Red-proof: the flock branch removed ⇒ the flock entity takes the round's
        /// damage and no bird is counted ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_ARoundIntoAFlock_HitsAtMostOneBird_ConsumesTheRound_ADeadBirdIsRequested_AndFlockHealthIsUntouched()
        {
            const long Duck = 713;
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            _world.RegisterComponent<Fdp.Toolkit.Animals.FlockState>();
            _world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _world.RegisterManagedEvent<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var lone = new Fdp.Interfaces.TkbTemplate("Duck", Duck); lone.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.CombatPlatformDefDto { MaxHealth = 6f }); db.Register(lone);
            var flockT = new Fdp.Interfaces.TkbTemplate("DuckFlock", 714); flockT.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = 13, LoneType = Duck }); db.Register(flockT);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var flock = _world.CreateEntity();
            _world.AddComponent(flock, new SimTransform { Position = new Vector3(0, 0, 25f), Rotation = Quaternion.Identity });
            _world.AddComponent(flock, new PhysicsCollider { Radius = 3f, Height = 1f, CollisionLayer = 1 });
            _world.AddComponent(flock, new Fdp.Toolkit.Combat.Components.Health { Current = 40f, Max = 40f });
            _world.AddComponent(flock, new Fdp.Toolkit.Animals.FlockState { Count = 40, InitialCount = 40 });
            _world.AddComponent(flock, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)714 });

            int expected = 0, count = 40;
            var bullets = new Entity[40];
            for (int i = 0; i < bullets.Length; i++)
            {
                var b = bullets[i] = _world.CreateEntity();
                _world.AddComponent(b, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Damage = 45f });
                long key = PhysicsConstants.PackBulletRayId(b.Index);
                float passed = Fdp.Toolkit.Animals.FlockHits.BirdsPassed(count, 3f, new Vector3(0, 0, 25f), new Vector3(-10, 0, 25f), new Vector3(10, 0, 25f));
                if (Fdp.Toolkit.Animals.FlockHits.Roll(flock, count, key) < Fdp.Toolkit.Animals.FlockHits.Chance(passed)) { expected++; count--; }
                _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
                {
                    HasHit = 1, RayId = key, HitEntity = flock, Start = new Vector3(-10, 0, 25f), End = new Vector3(10, 0, 25f), T = 0.5f,
                } });
            }
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            _world.FlushCommandBuffers();

            Assert.InRange(expected, 1, 39);                                        // a flock of 40 through its middle: most rounds hit a bird, not all
            Assert.Equal(40 - expected, _world.GetComponentRO<Fdp.Toolkit.Animals.FlockState>(flock).Count);
            Assert.Equal(40f, _world.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(flock).Current);   // the flock itself is never the target
            Assert.Equal(0, _world.Bus.Read<HitEvent>().Length);
            Assert.Equal(0, _world.Bus.Read<DetonationNotification>().Length);
            int requested = 0;
            foreach (var r in ((Fdp.ModuleHost.Abstractions.ISimulationView)_world).ReadManagedEvents<Fdp.Toolkit.NetworkSpawning.Events.EntityCreationRequest>())
            {
                requested++;
                Assert.Equal((Fdp.Core.TkbTypeId)Duck, r.TkbType);
                Assert.Contains(r.InitialComponents!, c => c is Fdp.Toolkit.Combat.Components.Health { Current: 0f, Max: 6f });
            }
            Assert.Equal(expected, requested);                                      // one dead bird per bird hit
            int consumed = 0;
            foreach (var b in bullets) if (_world.GetLifecycleState(b) == EntityLifecycle.TearDown) consumed++;
            Assert.Equal(expected, consumed);                                       // a hit consumes the round; a miss flies on

            // the steady roll allocates nothing
            var from = new Vector3(-10, 0, 25f); var to = new Vector3(10, 0, 25f);
            float sink = 0f;
            for (int i = 0; i < 100; i++) sink += Fdp.Toolkit.Animals.FlockHits.Chance(Fdp.Toolkit.Animals.FlockHits.BirdsPassed(30, 3f, new Vector3(0, 0, 25f), from, to)) + Fdp.Toolkit.Animals.FlockHits.Roll(flock, 30, i);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) sink += Fdp.Toolkit.Animals.FlockHits.Chance(Fdp.Toolkit.Animals.FlockHits.BirdsPassed(30, 3f, new Vector3(0, 0, 25f), from, to)) + Fdp.Toolkit.Animals.FlockHits.Roll(flock, 30, i);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sink > 0f);
        }

        /// <summary>
        /// ⭐ <c>CE-4649</c> (bows BW-11) — the RING an arrow scores: the distance of the strike from the scoring face's centre (a prop's position + FaceCentreZ), 10 rings of 6 cm
        /// (10 at the centre … 1 at the rim, 0 beyond), read from the prop's TKB <c>ArcheryTargetDto</c>; a prop with none is no target (−1). 🔴 Red-proof: ring width halved ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_TheRingOfAnArrow_IsTheDistanceFromTheFacesCentre_10To1_0BeyondTheRim()
        {
            const long Target = 9500, Crate = 9501;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("target", Target);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ArcheryTargetDto());
            db.Register(t);
            db.Register(new Fdp.Interfaces.TkbTemplate("crate", Crate));
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            Entity Make(long type)
            {
                var e = _world.CreateEntity();
                _world.AddComponent(e, new SimTransform { Position = new Vector3(50f, 5f, 0f), Rotation = Quaternion.Identity });
                _world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                return e;
            }
            var target = Make(Target);
            var centre = new Vector3(50f, 5f, 1.0f);
            Assert.Equal(10, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre));
            Assert.Equal(10, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre + new Vector3(0f, 0.059f, 0f)));
            Assert.Equal(9, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre + new Vector3(0f, 0.061f, 0f)));
            Assert.Equal(5, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre + new Vector3(0f, 0f, 0.31f)));
            Assert.Equal(1, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre + new Vector3(0.55f, 0f, 0f)));
            Assert.Equal(0, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, target, centre + new Vector3(0f, 0.7f, 0f)));   // beyond the rim: a miss on the boss
            Assert.Equal(-1, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, Make(Crate), centre));
        }

        /// <summary>
        /// ⭐ B-3 (CE-4799, B3-3) — a bullet's strike names its ROUND: <c>DetonationNotification.Round</c> is the projectile entity that hit (the exact join to the shot's AimedShot record, even in a burst).
        /// 🔴 Red-proof: <c>Round</c> not set ⇒ Null ⇒ red.
        /// </summary>
        [Fact]
        public void B3_ABulletStrike_NamesItsRound()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var bullet = _world.CreateEntity();
            _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Damage = 5f, Penetration = 5f });
            var target = _world.CreateEntity();
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = target, Start = new Vector3(0, 0, 1f), End = new Vector3(10, 0, 1f), T = 0.5f,
            } });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var det = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(bullet, det.Round);
            Assert.False(det.Round.IsNull);
        }

        // ── ⭐ B-2 (CE-4798; DESIGN_Marksmanship_Training §15) — the SCORING FACE: one rule for the archery rings and the silhouettes ───────────────────────────────────

        private static Fdp.Toolkit.Tkb.Domain.ScoringFaceDto Face(params Fdp.Toolkit.Tkb.Domain.ScoringZoneDto[] zones)
            => new() { FaceCentreZ = 1.0f, Width = 1.0f, Height = 1.0f, Zones = new System.Collections.Generic.List<Fdp.Toolkit.Tkb.Domain.ScoringZoneDto>(zones) };

        private static Fdp.Toolkit.Tkb.Domain.ScoringZoneDto Z(Fdp.Toolkit.Tkb.Domain.ZoneShape shape, float cx, float cy, float sx, float sy, int score, params float[] pts)
            => new() { Name = "z" + score, Shape = shape, CentreX = cx, CentreY = cy, SizeX = sx, SizeY = sy, Score = score, Points = new System.Collections.Generic.List<float>(pts) };

        /// <summary>
        /// ⭐ B2-3 — a zone is hit when the bullet's EDGE touches it: each shape is tested grown by the radius; the first zone in order wins; on the face but in no zone ⇒ −1 (score 0); off the face ⇒ false.
        /// 🔴 Red-proof: the circle's test ignoring the radius ⇒ the "just outside by less than the radius" rows go red.
        /// </summary>
        [Fact]
        public void B2_ZoneAt_PerShape_TheBulletsEdgeCounts_InnerFirst_OffTheFaceIsNone()
        {
            const float R = 0.003f;
            var circle = Face(Z(Fdp.Toolkit.Tkb.Domain.ZoneShape.Circle, 0, 0, 0.1f, 0, 10), Z(Fdp.Toolkit.Tkb.Domain.ZoneShape.Circle, 0, 0, 0.2f, 0, 5));
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0.1f + R - 0.0005f, 0f, R, out int zi)); Assert.Equal(0, zi);   // the edge touches the 10 line
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0.1f + R + 0.0005f, 0f, R, out zi)); Assert.Equal(1, zi);   // just past it: the next zone
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0.1f + R - 0.0005f, 0f, 0f, out zi)); Assert.Equal(1, zi);   // a point there is outside the 10
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0.45f, 0f, R, out zi)); Assert.Equal(-1, zi);             // on the face, in no zone
            Assert.False(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0.55f, 0f, R, out zi)); Assert.Equal(-1, zi);            // off the face (half-width 0.5)
            Assert.False(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(circle, 0f, -0.51f, R, out zi));                                 // off the face below
            var ellipse = Face(Z(Fdp.Toolkit.Tkb.Domain.ZoneShape.Ellipse, 0, 0, 0.2f, 0.1f, 8));
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(ellipse, 0f, 0.1f + R - 0.0005f, R, out zi)); Assert.Equal(0, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(ellipse, 0f, 0.1f + R + 0.0005f, R, out zi)); Assert.Equal(-1, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(ellipse, 0.2f + R - 0.0005f, 0f, R, out zi)); Assert.Equal(0, zi);
            var rect = Face(Z(Fdp.Toolkit.Tkb.Domain.ZoneShape.Rect, 0, 0, 0.2f, 0.1f, 6));
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(rect, 0.2f + R - 0.0005f, 0.05f, R, out zi)); Assert.Equal(0, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(rect, 0.2f + R + 0.0005f, 0.05f, R, out zi)); Assert.Equal(-1, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(rect, 0.2f + 0.0025f, 0.1f + 0.0025f, R, out zi)); Assert.Equal(-1, zi);   // the corner is ROUNDED: 3.5 mm diagonal > R
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(rect, 0.2f + 0.002f, 0.1f + 0.002f, R, out zi)); Assert.Equal(0, zi);
            var tri = Face(Z(Fdp.Toolkit.Tkb.Domain.ZoneShape.Polygon, 0, 0, 0, 0, 4, 0f, 0.2f, -0.2f, -0.1f, 0.2f, -0.1f));   // a triangle: apex up
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(tri, 0f, 0f, 0f, out zi)); Assert.Equal(0, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(tri, 0f, -0.1f - R + 0.0005f, R, out zi)); Assert.Equal(0, zi);       // the base edge, grown
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(tri, 0f, -0.1f - R - 0.0005f, R, out zi)); Assert.Equal(-1, zi);
            Assert.True(Fdp.Toolkit.Combat.TargetScoring.ZoneAt(tri, 0.15f, 0.15f, 0f, out zi)); Assert.Equal(-1, zi);                // beside the apex
        }

        /// <summary>The prop's yaw turns the face: x is always the SHOOTER's right (world cross(up, n)), y up; and the strike is the round's LINE meeting the plane — an oblique round is measured on it, not on the box front.</summary>
        [Fact]
        public void B2_StrikeOnFace_OnATurnedTarget_XIsTheShootersRight_AndTheLineMeetsThePlane()
        {
            var pos = new Vector3(100f, 50f, 0f);
            foreach (float yawDeg in new[] { 0f, 90f, 180f, 270f, 37f })
            {
                var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawDeg * MathF.PI / 180f);
                var n = Vector3.Transform(Vector3.UnitX, q);                        // the outward normal: local +X
                var right = Vector3.Cross(Vector3.UnitZ, n);                        // as the shooter standing out along n, facing the target, sees it
                var centre = pos + n * 0.15f + new Vector3(0f, 0f, 1.2f);           // the plane at the front (Length / 2 = 0.15)
                Fdp.Toolkit.Combat.TargetScoring.StrikeOnFace(pos, q, 0.15f, 1.2f, centre + right * 0.2f + new Vector3(0f, 0f, 0.1f), Vector3.Zero, out float x, out float y);
                Assert.Equal(0.2f, x, 3); Assert.Equal(0.1f, y, 3);
                // a round arriving 30 deg off the normal, struck 5 cm IN FRONT of the plane: its line meets the plane 5·tan30 = 28.9 mm further along its travel
                var travel = Vector3.Transform(-n, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 30f * MathF.PI / 180f));
                var front = centre + n * 0.05f;
                Fdp.Toolkit.Combat.TargetScoring.StrikeOnFace(pos, q, 0.15f, 1.2f, front, travel * 3f, out x, out y);
                Assert.Equal(MathF.Abs(0.05f * MathF.Tan(30f * MathF.PI / 180f)), MathF.Abs(x), 3); Assert.Equal(0f, y, 3);
            }
            // a target facing +x (n = +x): the shooter stands out at +x looking -x, so his right is world +y
            Fdp.Toolkit.Combat.TargetScoring.StrikeOnFace(pos, Quaternion.Identity, 0.15f, 1.2f, new Vector3(100.15f, 50.1f, 1.2f), Vector3.Zero, out float fx, out _);
            Assert.Equal(0.1f, fx, 3);
        }

        /// <summary>B2-4 — the shorthand BECOMES ten circles: the same ring as the old <c>RingOf</c> at every distance of a sweep (along either axis; beyond the rim 0); an arrow's radius may move a borderline ring — only there.</summary>
        [Fact]
        public void B2_FromArchery_EqualsTheOldRingOf_OnASweepOfDistances_AndTheEdgeRuleOnlyMovesBorderlines()
        {
            var a = new Fdp.Toolkit.Tkb.Domain.ArcheryTargetDto();
            var face = Fdp.Toolkit.Combat.TargetScoring.FromArchery(a);
            Assert.Equal(10, face.Zones.Count);
            for (float d = 0f; d < 0.9f; d += 0.0013f)
            {
                int old = Fdp.Toolkit.Combat.ArcheryScoring.RingOf(d, a);
                Fdp.Toolkit.Combat.TargetScoring.ZoneAt(face, d <= 0.6f ? d : 0.7f, 0f, 0f, out int z);   // on the rim's axis; beyond the face the old rule says 0
                int now = z >= 0 ? face.Zones[z].Score : 0;
                if (d % a.RingWidthM > 1e-4f && a.RingWidthM - d % a.RingWidthM > 1e-4f) Assert.Equal(old, now);
                Fdp.Toolkit.Combat.TargetScoring.ZoneAt(face, 0f, d <= 0.6f ? d : 0.7f, 0f, out z);
                Assert.Equal(old, z >= 0 ? face.Zones[z].Score : 0);
            }
            // an arrow (4 mm radius): 3 mm inside the 10 line scores 10 either way; 3 mm OUTSIDE it scores 10 with the edge rule, 9 as a point
            Fdp.Toolkit.Combat.TargetScoring.ZoneAt(face, 0.063f, 0f, 0.004f, out int e); Assert.Equal(10, face.Zones[e].Score);
            Fdp.Toolkit.Combat.TargetScoring.ZoneAt(face, 0.063f, 0f, 0f, out e); Assert.Equal(9, face.Zones[e].Score);
        }

        /// <summary>The whole rule on a prop with a ScoringFaceDto: the strike on the face, its zone and score; the archery shorthand and a silhouette score by one routine; a hit off the face is none; a prop with no face has none.
        /// ⭐ Allocates nothing per call (the shorthand is cached per descriptor).</summary>
        [Fact]
        public void B2_ScoreAt_OnAFacedProp_OnTheShorthand_OffTheFace_AndAllocatesNothing()
        {
            const long Sil = 9610, Arch = 9611, Crate = 9612;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var sil = new Fdp.Interfaces.TkbTemplate("sil", Sil);
            sil.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 0.3f, Width = 0.7f, Height = 1.7f });
            sil.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ScoringFaceDto
            {
                FaceCentreZ = 1.0f, Width = 0.5f, Height = 1.0f,
                Zones = { new Fdp.Toolkit.Tkb.Domain.ScoringZoneDto { Name = "chest", Shape = Fdp.Toolkit.Tkb.Domain.ZoneShape.Circle, CentreY = 0.2f, SizeX = 0.08f, Score = 10 },
                          new Fdp.Toolkit.Tkb.Domain.ScoringZoneDto { Name = "body", Shape = Fdp.Toolkit.Tkb.Domain.ZoneShape.Rect, SizeX = 0.2f, SizeY = 0.4f, Score = 5 } },
            });
            db.Register(sil);
            var arch = new Fdp.Interfaces.TkbTemplate("arch", Arch);
            arch.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.BodyGeometryDto { Length = 0.3f, Width = 1.2f, Height = 1.4f });
            arch.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.ArcheryTargetDto());
            db.Register(arch);
            db.Register(new Fdp.Interfaces.TkbTemplate("crate", Crate));
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _world.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            Entity Make(long type, float yawDeg)
            {
                var e = _world.CreateEntity();
                _world.AddComponent(e, new SimTransform { Position = new Vector3(50f, 5f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawDeg * MathF.PI / 180f) });
                _world.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)type });
                return e;
            }
            var s = Make(Sil, 180f);                                   // turned to face a shooter at -x: n = -x, the plane at x = 50 - 0.15; the shooter's right is world -y
            var centre = new Vector3(49.85f, 5f, 1.0f);
            var travel = new Vector3(40f, 0f, 0f);
            var r = Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre + new Vector3(0f, -0.03f, 0.2f), travel, 0.003f);
            Assert.True(r.HasFace && r.OnFace); Assert.Equal("chest", r.ZoneName); Assert.Equal(10, r.Score);
            Assert.Equal(0.03f, r.X, 3); Assert.Equal(0.2f, r.Y, 3);   // 3 cm to the shooter's right (world -y), 20 cm up
            r = Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre + new Vector3(0f, 0.15f, -0.3f), travel, 0.003f);
            Assert.Equal("body", r.ZoneName); Assert.Equal(5, r.Score);
            r = Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre + new Vector3(0f, 0.24f, 0f), travel, 0.003f);   // 24 cm to the left: off the 25 cm-wide... on the face edge? 0.24 < 0.25: on the face, in no zone
            Assert.True(r.OnFace); Assert.Equal(-1, r.Zone); Assert.Equal("", r.ZoneName); Assert.Equal(0, r.Score);
            r = Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre + new Vector3(0f, 0.30f, 0f), travel, 0.003f);   // off the face
            Assert.True(r.HasFace); Assert.False(r.OnFace); Assert.Null(r.ZoneName);
            Assert.False(Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, Make(Crate, 0f), centre, travel, 0f).HasFace);
            var a = Make(Arch, 180f);
            r = Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, a, new Vector3(50f, 5f, 1.0f) + new Vector3(-0.15f, 0.059f, 0f), travel, 0f);   // struck on the front (0.15 in front of the origin): the old rule's plane through the origin
            Assert.Equal(10, r.Score);
            Assert.Equal(10, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, a, new Vector3(49.85f, 5.059f, 1.0f), travel));
            Assert.Equal(-1, Fdp.Toolkit.Combat.ArcheryScoring.RingAt(_world, s, centre, travel));   // a silhouette has no ring
            // 0 B per call
            int sink = 0;
            for (int i = 0; i < 50; i++) sink += Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre, travel, 0.003f).Score + Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, a, centre, travel, 0.003f).Score;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) sink += Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, s, centre, travel, 0.003f).Score + Fdp.Toolkit.Combat.TargetScoring.ScoreAt(_world, a, centre, travel, 0.003f).Score;
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.True(sink > 0);
        }

        // ── ⭐ Buildings §3d P2 (R-217): the walls crossed BEFORE the struck unit, on this segment ─────────────

        /// <summary>A wooden fence (0.05 m, 3 mm RHA) at x = 5 on the segment (0,0,1.6) → (10,0,1.6). A unit struck at x = 4 (before it)
        /// takes the round as it left the muzzle; one struck at x = 8 (beyond it) takes what got through: rifle 5 mm vs 3 mm passes
        /// with chance 1 (full damage) but arrives with 2 mm; a 2.6 mm round passes with chance 0.17 ⇒ 17 % of its damage.</summary>
        [Theory]
        [InlineData(0.4f, 5f,   5f,   25f)]     // before the fence
        [InlineData(0.8f, 5f,   2f,   25f)]     // beyond: chance 1, penetration − 3
        [InlineData(0.8f, 2.6f, 1e-3f, 4.1667f)]  // beyond: 2.6/3 = 0.867 ⇒ chance (0.867 − 0.8)/0.4 = 0.1667 ⇒ 25 × 0.1667; spent, not unknown
        public void R217_AStruckUnit_TakesTheRoundAsItArrived_FencesBeforeItCount_FencesBehindItDoNot(float t, float pen, float expectPen, float expectDamage)
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "fence", "height": 2 }, "geometry": { "type": "LineString", "coordinates": [[5,-5],[5,5]] } } ] }
            """));
            var bullet = _world.CreateEntity();
            _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Damage = 25f, Penetration = pen });
            var unit = _world.CreateEntity();
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = unit,
                Start = new Vector3(0, 0, 1.6f), End = new Vector3(10, 0, 1.6f), T = t,
            } });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var det = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(expectPen, det.Penetration, 3);
            Assert.Equal(expectDamage, det.Damage, 2);
        }

        // ── ⭐ M1 (DESIGN_Armour_Hit_Model §3): the way the round was travelling rides on the detonation ─────────────

        /// <summary>
        /// ⭐ M1 — a hit carries the round's TRAVEL: the swept segment (straight, or an arc's descending last segment), and for a
        /// zero-length first segment the line from the muzzle. All three 0 means "unknown" to the damage step.
        /// </summary>
        [Theory]
        [InlineData(0f, 0f, 1.6f,   10f, 0f, 1.6f,   10f, 0f, 0f)]      // a straight round
        [InlineData(0f, 0f, 20f,    3f, 0f, 16f,     3f, 0f, -4f)]      // an arc's last segment, descending
        [InlineData(5f, 0f, 1.6f,   5f, 0f, 1.6f,    5f, 0f, -0.4f)]    // zero-length: from the muzzle (0,0,2) to the hit (5,0,1.6)
        public void M1_HitResolution_CarriesTheTravelDirection(float sx, float sy, float sz, float ex, float ey, float ez, float tx, float ty, float tz)
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var bullet = _world.CreateEntity();
            _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile
                { Damage = 25f, Penetration = 5f, Muzzle = new Vector3(0, 0, 2f), TerrainFlags = 1 });
            var unit = _world.CreateEntity();
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = unit,
                Start = new Vector3(sx, sy, sz), End = new Vector3(ex, ey, ez), T = 0.5f,
            } });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var det = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(tx, det.TravelX, 3);
            Assert.Equal(ty, det.TravelY, 3);
            Assert.Equal(tz, det.TravelZ, 3);
        }

        // ── SC-2: LOS hit → no DetonationNotification ────────────────────────

        /// <summary>
        /// PACK-P003 SC-2: A LOS-check ray (bit 63 == 0) must NOT produce a
        /// <see cref="DetonationNotification"/>.
        /// </summary>
        [Fact]
        public void LosHit_DoesNotEmitDetonationNotification()
        {
            var observer = _world.CreateEntity();
            var target   = _world.CreateEntity();

            _world.Bus.Publish(new RaycastResultEvent
            {
                Hit = new RaycastHit
                {
                    HasHit   = 1,
                    RayId    = PhysicsConstants.PackLosRayId(observer.Index, target.Index),
                    Observer = observer,
                    Target   = target,
                    T        = 0.3f,
                }
            });
            _world.Bus.SwapBuffers();

            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();

            var detonations = _world.Bus.Read<DetonationNotification>();
            Assert.Equal(0, detonations.Length);
        }

        // ── SC-3: Always emits (no-arg constructor, offline scenario) ─────────

        /// <summary>
        /// PACK-P003 SC-3: <see cref="HitResolutionSystem"/> constructed with no
        /// arguments must always emit <see cref="DetonationNotification"/> for bullet
        /// impacts. In offline contexts the event goes unconsumed — this test verifies
        /// the event is published and carries the correct local Entity handles.
        /// </summary>
        [Fact]
        public void BulletHit_WithNoArgConstructor_AlwaysEmitsDetonationNotification()
        {
            var hitEntity     = _world.CreateEntity();
            var shooterEntity = _world.CreateEntity();

            _world.Bus.Publish(new RaycastResultEvent
            {
                Hit = new RaycastHit
                {
                    HasHit       = 1,
                    RayId        = PhysicsConstants.PackBulletRayId(hitEntity.Index),
                    HitEntity    = hitEntity,
                    IgnoreEntity = shooterEntity,
                    Start        = Vector3.Zero,
                    End          = new Vector3(5f, 0f, 0f),
                    T            = 1f,
                }
            });
            _world.Bus.SwapBuffers();

            var ex = Record.Exception(() =>
            {
                _sys.Execute(_world, 0.016f);
                _world.Bus.SwapBuffers();
            });
            Assert.Null(ex);

            var detonations = _world.Bus.Read<DetonationNotification>();
            Assert.Equal(1, detonations.Length);
            // Entity handles carried directly — no network-ID lookup needed.
            Assert.Equal(hitEntity,     detonations[0].Target);
            Assert.Equal(shooterEntity, detonations[0].Shooter);
        }

        /// <summary>
        /// ⭐ <c>CE-3071</c> — the detonation carries the BULLET's munition (the fired mount's penetration and damage), so the
        /// damage step knows what struck. A bullet with no numbers reaches it as an unknown munition (0, 0 here — no bullet).
        /// </summary>
        [Fact]
        public void CE3071_ABulletHit_CarriesTheBulletsMunition_IntoTheDetonation()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var hitEntity = _world.CreateEntity();
            var shooter   = _world.CreateEntity();
            var bullet    = _world.CreateEntity();
            _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = shooter, Damage = 1100, Penetration = 600 });

            _world.Bus.Publish(new RaycastResultEvent
            {
                Hit = new RaycastHit
                {
                    HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = hitEntity,
                    IgnoreEntity = shooter, Start = Vector3.Zero, End = new Vector3(10, 0, 0), T = 0.5f,
                }
            });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();

            var det = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal(600f,  det.Penetration);
            Assert.Equal(1100f, det.Damage);
        }
    
        // ── ⭐⭐ CE-2204 — a round hits ONCE, and a late result never lands on the round that took its slot ─────────────────────────

        private void Result(long rayId, Entity hitEntity, Entity shooter)
            => _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit
            {
                HasHit = 1, RayId = rayId, HitEntity = hitEntity, IgnoreEntity = shooter, Start = Vector3.Zero, End = new Vector3(10, 0, 0), T = 0.5f,
            } });

        private DetonationNotification[] Resolve()
        {
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            return _world.Bus.Read<DetonationNotification>().ToArray();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2204</c> — a rifle round's late raycast result (its round already spent and destroyed) resolves AFTER a tank's new HE
        /// round took the rifle round's entity slot: it must be dropped — never a hit by the HE round, with the HE round's numbers, on the
        /// tank that fired it. 🔴 Red before: the RayId carried the index only, so the result resolved against the HE round (live
        /// ua-tank-ammo: "the tank hit its own hull").
        /// </summary>
        [Fact]
        public void CE2204_ALateResult_ForADeadRound_NeverLandsOnTheRoundThatTookItsSlot()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var tank = _world.CreateEntity();
            var rifleman = _world.CreateEntity();
            var rifleRound = _world.CreateEntity();
            _world.AddComponent(rifleRound, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = rifleman, Damage = 25, Penetration = 5 });
            long rayId = PhysicsConstants.PackBulletRayId(rifleRound);
            _world.DestroyEntity(rifleRound);
            var he = _world.CreateEntity();
            Assert.Equal(rifleRound.Index, he.Index);   // the slot is reused (the condition the live run hit)
            _world.AddComponent(he, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = tank, Damage = 600, Penetration = 50 });

            Result(rayId, tank, rifleman);
            Assert.Empty(Resolve());
            Assert.Equal(EntityLifecycle.Active, _world.GetLifecycleState(he));   // the HE round flies on
        }

        /// <summary>⭐ <c>CE-2204</c> — two segments of one round crossing the same body (they often do) resolve as ONE hit, in the same
        /// frame and in the next (the round torn down by the first).</summary>
        [Fact]
        public void CE2204_ARound_HitsOnce_ThoughTwoOfItsSegmentsCrossTheBody()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var target = _world.CreateEntity();
            var shooter = _world.CreateEntity();
            var round = _world.CreateEntity();
            _world.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = shooter, Damage = 25, Penetration = 5 });
            long rayId = PhysicsConstants.PackBulletRayId(round);
            Result(rayId, target, shooter);
            Result(rayId, target, shooter);
            Assert.Single(Resolve());
            Result(rayId, target, shooter);   // the next frame: the round is torn down
            Assert.Empty(Resolve());
        }

        /// <summary>⭐ CE-3533 (marksmanship §26 D-2) — the strike ECHOES its shot: a round's <c>RequestId</c> and <c>BurstIndex</c> (copied from its fire) come out on the
        /// <see cref="DetonationNotification"/>, so a node with no copy of the round joins it to the shot. 🔴 Red-proof (compiles): not copying <c>bp.RequestId</c> ⇒ 0 ⇒ red.</summary>
        [Fact]
        public void CE3533_TheStrike_EchoesTheRoundsShot()
        {
            _world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            var bullet = _world.CreateEntity();
            _world.AddComponent(bullet, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Damage = 45f, Penetration = 4f, RequestId = 77, BurstIndex = 3 });
            var man = _world.CreateEntity();
            _world.Bus.Publish(new RaycastResultEvent { Hit = new RaycastHit { HasHit = 1, RayId = PhysicsConstants.PackBulletRayId(bullet.Index), HitEntity = man, Start = Vector3.Zero, End = new Vector3(10, 0, 0), T = 0.5f } });
            _world.Bus.SwapBuffers();
            _sys.Execute(_world, 0.016f);
            _world.Bus.SwapBuffers();
            var d = Assert.Single(_world.Bus.Read<DetonationNotification>().ToArray());
            Assert.Equal((77u, (byte)3), (d.RequestId, d.BurstIndex));
        }
    }
}
