using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13g D-175 / D-181; user, 2026-11-28: "the muscle node itself handles the aiming at moving targets so the
    /// brain just needs to send correct instruction there") - THE MUSCLE'S AIM MODES on a turret's <see cref="WeaponTask"/>: <see cref="AimModes.Led"/> aims where a moving target WILL BE when
    /// the round arrives (<see cref="LeadAim"/>), <see cref="AimModes.Middle"/> (every AI order) at its middle as before, <see cref="AimModes.Line"/> along a sight line, ranged by the
    /// muscle's one <c>SightTrace</c> (or held), the point laid from the barrel's own pivot. The order's mode reaches the round on the fire intent; what a round inherits from its carrier is
    /// <see cref="Inherited"/> (zero on the ground). The device and the brain know no ammunition: they send the order only.
    /// </summary>
    public sealed class AimModeTests : IDisposable
    {
        private const float Deg = MathF.PI / 180f;
        private const float Dt = 1f / 60f;
        private const float MuzzleSpeed = 1000f;
        private readonly EntityRepository _world = new();
        private readonly WeaponTaskDispatcherSystem _muscle = new();

        public AimModeTests()
        {
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<PartMetadata>();
            _world.RegisterComponent<TurretPose>();
            _world.RegisterComponent<WeaponTask>();
            _world.RegisterComponent<WeaponTaskStatus>();
            _world.RegisterComponent<WeaponMuscleState>();
            _world.RegisterComponent<TkbIdentity>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.WeaponFireIntent>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new TkbTemplate("Gun", 1);
            t.AddDescriptor(new TurretSuiteDto { Turrets = { new TurretDto { PivotZ = 2f, TraverseRateDegPerSec = 90f, ElevationRateDegPerSec = 60f, ElevationMinDeg = -10f, ElevationMaxDeg = 30f } } });
            t.AddDescriptor(new WeaponSuiteDto { Mounts = { new WeaponMountDto { Category = WeaponCategory.MachineGun, TurretIndex = 0, MuzzleVelocity = MuzzleSpeed } } });
            db.Register(t);
            _world.SetSingletonManaged<ITkbDatabase>(db);
        }

        public void Dispose() => _world.Dispose();

        private (Entity Hull, Entity Turret) Gun()
        {
            var hull = _world.CreateEntity();
            _world.AddComponent(hull, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _world.AddComponent(hull, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)1 });
            return (hull, TurretParts.Ensure(_world, hull, 0));
        }

        private Entity Mover(Vector3 at, Vector3 velocity)
        {
            var e = _world.CreateEntity();
            _world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _world.AddComponent(e, new SimVelocity { Linear = velocity });
            return e;
        }

        private void Run(int frames) { for (int i = 0; i < frames; i++) _muscle.Execute(_world, Dt); }
        private TurretPose Pose(Entity turret) => _world.GetComponentRO<TurretPose>(turret);
        private WeaponTaskStatus Status(Entity turret) => _world.GetComponentRO<WeaponTaskStatus>(turret);

        /// <summary>
        /// D-175 - LED: the turret lays on where a crossing target will be, the order's mode the only difference from MIDDLE (a 1 000 m/s round at a man 1 000 m away crossing at 30 m/s is ~1.7 deg
        /// ahead of him); the aim in use rides the status for the HUD, rounded to 1 m. A target that stands still is not led; MIDDLE is today's aim.
        /// Red-proof (compiles): <c>Led</c> in the dispatcher dropped ==> LED reads like MIDDLE ==> red.
        /// </summary>
        [Fact]
        public void SDS4c_Led_AimsWhereACrossingTargetWillBe_MiddleAtTheTarget_AStillOneIsNotLed()
        {
            float Azimuth(byte mode, Vector3 velocity, out WeaponTaskStatus status)
            {
                var (_, turret) = Gun();
                var target = Mover(new Vector3(1000f, 0f, 0f), velocity);
                _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, Target = target, AimMode = mode, Epoch = 1 });
                Run(60 * 3);
                status = Status(turret);
                return Pose(turret).Azimuth / Deg;
            }

            float middle = Azimuth(AimModes.Middle, new Vector3(0f, 30f, 0f), out var sm);
            float led = Azimuth(AimModes.Led, new Vector3(0f, 30f, 0f), out var sl);
            float still = Azimuth(AimModes.Led, Vector3.Zero, out var ss);
            Assert.InRange(middle, -0.1f, 0.1f);                      // at the target's middle: dead ahead
            Assert.InRange(led, 1.4f, 2.0f);                          // ~ atan(30 m / 1 000 m) ahead of him
            Assert.InRange(still, -0.1f, 0.1f);                       // nothing to lead
            Assert.Equal(WeaponTaskState.OnTarget, sl.State);
            Assert.Equal(default, sm.AimPoint);                       // MIDDLE reports no aim (every AI order, unchanged)
            Assert.InRange(sl.AimPoint.Y, 25f, 40f);                  // the aim in use: the lead, in metres, whole
            Assert.Equal(MathF.Round(sl.AimPoint.Y), sl.AimPoint.Y);
        }

        /// <summary>
        /// D-175 - the lead function is ONE (<see cref="LeadAim.For"/>): equal to <see cref="TargetLead.Point"/> for a crossing target at the round's speed, the middle for MIDDLE, the middle
        /// with no velocity known, and the shooter's own velocity enters only when it flies (<see cref="Inherited.Velocity"/>: zero on the ground).
        /// Red-proof (compiles): the shooter's velocity taken from SimVelocity regardless of domain ==> the ground case is not zero ==> red.
        /// </summary>
        [Fact]
        public void SDS4c_LeadAim_IsTheOnePredictor_AndAGroundShooterInheritsNothing()
        {
            var (hull, _) = Gun();
            _world.SetComponent(hull, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            _world.AddComponent(hull, new SimVelocity { Linear = new Vector3(12f, 0f, 0f) });   // the truck drives at 12 m/s
            var target = Mover(new Vector3(800f, 0f, 0f), new Vector3(0f, 20f, 0f));
            var middle = new Vector3(800f, 0f, 1f);
            var origin = new Vector3(0f, 0f, 2f);
            var led = LeadAim.For(_world, hull, target, 0, 0L, origin, middle, 0f, AimModes.Led);
            Assert.Equal(TargetLead.Point(origin, Vector3.Zero, MuzzleSpeed, middle, new Vector3(0f, 20f, 0f)), led);   // a ground shooter's own motion is NOT in the lead
            Assert.Equal(Vector3.Zero, Inherited.Velocity(_world, hull));
            Assert.Equal(middle, LeadAim.For(_world, hull, target, 0, 0L, origin, middle, 0f, AimModes.Middle));
            Assert.Equal(middle, LeadAim.For(_world, hull, Entity.Null, 0, 0L, origin, middle, 0f, AimModes.Led));
            var still = Mover(new Vector3(800f, 0f, 0f), Vector3.Zero);
            Assert.Equal(middle, LeadAim.For(_world, hull, still, 0, 0L, origin, middle, 0f, AimModes.Led));
        }

        /// <summary>
        /// D-181 - LINE: no target; the muscle ranges the line with the one SightTrace (a wall 300 m out stops it: MeasuredRange 300) and lays the point at that range; a HELD range
        /// (RangeM &gt; 0) is aimed at whatever the line meets; an order with no direction fails.
        /// Red-proof (compiles): the trace skipped (always the miss range) ==> MeasuredRange 0 ==> red.
        /// </summary>
        [Fact]
        public void SDS4c_Line_IsRangedByTheMuscle_OrHeld_AndLaidAtThatPoint()
        {
            _world.SetSingletonManaged(TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 6, "thickness": 0.5 }, "geometry": { "type": "LineString", "coordinates": [[300,-200],[300,200]] } } ] }
            """));
            var (_, turret) = Gun();
            _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitX, Epoch = 1 });
            Run(60);
            var s = Status(turret);
            Assert.Equal(WeaponTaskState.OnTarget, s.State);
            Assert.InRange(s.MeasuredRange, 295f, 305f);                       // the wall
            Assert.InRange(s.AimPoint.X, 295f, 305f);

            _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitX, RangeM = 150f, Epoch = 2 });
            Run(60);
            s = Status(turret);
            Assert.InRange(s.MeasuredRange, 295f, 305f);                       // live range under the cross (D-181 panel 32 UNDER CROSS + re-lase)
            Assert.InRange(s.AimPoint.X, 145f, 155f);                          // held: aimed at 150 m, not at the wall

            _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.Zero, Epoch = 3 });
            Run(2);
            Assert.Equal(WeaponTaskState.Failed, Status(turret).State);
        }

        /// <summary>
        /// D-174 - TRACK's candidate: the muscle names (by NETWORK ID, on the status) the body its sight line meets first - the same trace that ranges the line - also when the range is HELD (the aim point
        /// stays at the held range, the cross is still on the body); a line that meets no body names none, so TRACK finds nothing.
        /// Red-proof (compiles): <c>SightHit</c> not written by the dispatcher ==> 0 ==> red.
        /// </summary>
        [Fact]
        public void SDS4d_Line_NamesTheBodyItMet_ByNetworkId_AlsoWhenHeld_AndNothingOnAMiss()
        {
            _world.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            _world.RegisterComponent<NetworkIdentity>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 20f, 1000, Fdp.Core.Collections.Allocator.Persistent, originX: -1000f, originY: -1000f);
            try
            {
                grid.Clear();
                var body = _world.CreateEntity();
                _world.AddComponent(body, new SimTransform { Position = new Vector3(200f, 0f, 0f), Rotation = Quaternion.Identity });
                _world.AddComponent(body, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 1f, Height = 10f, CollisionLayer = 1 });
                _world.AddComponent(body, new NetworkIdentity { Value = 4242 });
                grid.Add(body, new Vector2(200f, 0f));
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                var (_, turret) = Gun();

                _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitX, Epoch = 1 });
                Run(5);
                Assert.Equal(4242, Status(turret).SightHit);
                Assert.InRange(Status(turret).MeasuredRange, 197f, 201f);

                _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitX, RangeM = 90f, Epoch = 2 });
                Run(5);
                Assert.InRange(Status(turret).AimPoint.X, 88f, 92f);               // held: aimed at 90 m
                Assert.InRange(Status(turret).MeasuredRange, 197f, 201f);          // live range under the cross stays on the body
                Assert.Equal(4242, Status(turret).SightHit);                       // the cross is still on the body

                _world.AddOrSet(turret, new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitY, Epoch = 3 });
                Run(5);
                Assert.Equal(0, Status(turret).SightHit);                          // nothing on this line
            }
            finally { grid.Dispose(); }
        }

        /// <summary>
        /// D-181 - a LINE swung round (the operator turns the sight) is the SAME order: the pose follows with no new epoch and the rounds fired so far keep counting; the gun lays at the
        /// ranged point (the pose points where the line meets, not along the line).
        /// </summary>
        [Fact]
        public void SDS4c_Line_AimedAtTheRangedPoint_NotAlongTheLine_FromTheBarrelsOwnPivot()
        {
            _world.SetSingletonManaged(TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 6, "thickness": 0.5 }, "geometry": { "type": "LineString", "coordinates": [[40,-200],[40,200]] } } ] }
            """));
            var (_, turret) = Gun();
            // a line from the sight head 1.5 m to the LEFT of the barrel's pivot would, parallel to it, miss the point the wall holds by 1.5 m at 40 m: ~2.1 deg
            var order = new WeaponTask { Mode = WeaponTaskMode.Track, AimMode = AimModes.Line, Direction = Vector3.UnitX, Epoch = 1 };
            _world.AddOrSet(turret, order);
            Run(60);
            Assert.InRange(Pose(turret).Azimuth / Deg, -0.1f, 0.1f);           // sight and barrel on one axis here: straight
            order.Direction = Vector3.Normalize(new Vector3(1f, 0.05f, 0f));
            _world.AddOrSet(turret, order);                                    // the same epoch: the sight swung
            Run(60);
            Assert.Equal(1u, Status(turret).Epoch);
            Assert.InRange(Pose(turret).Azimuth / Deg, 2.5f, 3.2f);            // atan(0.05) = 2.86 deg, followed
        }

        /// <summary>
        /// D-175 - Engage carries the order's mode to the round: a LED order's fire intent names the TARGET and <c>AimMode = Led</c> (the fire system leads it with the same function), a LINE
        /// order fires AT THE POINT the muscle ranged; a MIDDLE order (the AI) carries 0.
        /// Red-proof (compiles): <c>AimMode</c> dropped from the intent ==> the round is aimed at the middle ==> red.
        /// </summary>
        [Fact]
        public void SDS4c_Engage_CarriesTheModeToTheRound_ALineFiresAtItsRangedPoint()
        {
            Fdp.Toolkit.Combat.Events.WeaponFireIntent? First(WeaponTask order, Func<Entity, Entity> target)
            {
                var (hull, turret) = Gun();
                order.Target = target(hull);
                _world.AddOrSet(turret, order);
                for (int f = 0; f < 60 * 4; f++)
                {
                    _muscle.Execute(_world, Dt);
                    _world.Bus.SwapBuffers();
                    foreach (ref readonly var shot in _world.Bus.Read<Fdp.Toolkit.Combat.Events.WeaponFireIntent>())
                        if (shot.Shooter == hull) return shot;
                }
                return null;
            }

            var led = First(new WeaponTask { Mode = WeaponTaskMode.Engage, AimMode = AimModes.Led, RoundsGranted = 1, CooldownSeconds = 0.2f, Epoch = 1 },
                            _ => Mover(new Vector3(500f, 0f, 0f), new Vector3(0f, 20f, 0f)));
            Assert.NotNull(led);
            Assert.False(led!.Value.AtPoint);
            Assert.Equal(AimModes.Led, led.Value.AimMode);
            Assert.False(led.Value.Target.IsNull);

            var middle = First(new WeaponTask { Mode = WeaponTaskMode.Engage, AimMode = AimModes.Middle, RoundsGranted = 1, CooldownSeconds = 0.2f, Epoch = 1 },
                               _ => Mover(new Vector3(500f, 0f, 0f), new Vector3(0f, 20f, 0f)));
            Assert.Equal(AimModes.Middle, middle!.Value.AimMode);

            var line = First(new WeaponTask { Mode = WeaponTaskMode.Engage, AimMode = AimModes.Line, Direction = Vector3.UnitX, RangeM = 220f, RoundsGranted = 1, CooldownSeconds = 0.2f, Epoch = 1 },
                             _ => Entity.Null);
            Assert.NotNull(line);
            Assert.True(line!.Value.AtPoint);
            Assert.InRange(line.Value.TargetPoint.X, 215f, 225f);              // the ranged point, not the (zero) order point
        }
    }
}
