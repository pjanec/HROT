using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat.Contracts; // DEBT-031: HitEvent moved from Fdp.Core
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Combat.Systems;
using Fdp.Toolkit.Physics;
using Fdp.Toolkit.Physics.Components;
using Xunit;

namespace Fdp.Toolkit.Combat.Tests
{
    /// <summary>
    /// Unit tests for <see cref="BallisticsSystem"/> (BCS-P5-T4, second half).
    /// Tests isolate the system by seeding <see cref="BallisticProjectile"/> components
    /// directly, running the system, and asserting post-run state.
    /// BallisticsSystem now publishes <see cref="RaycastRequestEvent"/> via the cmd buffer
    /// instead of writing to <see cref="RaycastBatchData.Requests"/> directly.
    /// </summary>
    public class BallisticsSystemTests : IDisposable
    {
        private readonly EntityRepository _world;
        private readonly BallisticsSystem _sys;

        public BallisticsSystemTests()
        {
            _world = new EntityRepository();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<SimVelocity>();
            _world.RegisterComponent<BallisticProjectile>();
            _world.RegisterComponent<PhysicsCollider>();
            _world.RegisterEvent<HitEvent>();
            _world.RegisterEvent<RaycastRequestEvent>();

            // Initialise GlobalTime singleton so CurrentTick reads are valid.
            _world.SetSingleton(new GlobalTime { FrameNumber = 0, TimeScale = 1f });

            _sys = new BallisticsSystem();
        }

        public void Dispose()
        {
            _world.Dispose();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        /// <summary>Sets the world's simulated tick via the GlobalTime singleton.</summary>
        private void SetCurrentTick(uint tick)
        {
            _world.SetSingleton(new GlobalTime { FrameNumber = tick, TotalTime = tick / (double)GuidedRound.TicksPerSecond, TimeScale = 1f });   // ⭐ CE-3539 — a 60 Hz node: frame n is n/60 s
        }

        /// <summary>
        /// ⭐ CE-3539 — a bullet's lifetime is SIM seconds (2 s), never frames: on a node that ticks 240 Hz (📐 the headless SimHost) 121 frames are 0.5 s and the round still flies; at 2 s
        /// it is gone. 📌 dv-rws-point on the split: every RWS round expired ~220 m out, short of the truck at 600 m. 🔴 Red-proof: the lifetime counted in frames ⇒ gone at frame 121.
        /// </summary>
        [Fact]
        public void CE3539_ABulletsLifetime_IsSimSeconds_NotFrames_OnANodeThatTicksFaster()
        {
            var bullet = SpawnBullet(new Vector3(1f, 0f, 0f), spawnTick: 0);
            _world.SetSingleton(new GlobalTime { FrameNumber = 121, TotalTime = 121 / 240.0, TimeScale = 1f });
            _sys.Execute(_world, 1f / 240f);
            Assert.True(_world.IsAlive(bullet), "121 frames at 240 Hz are 0.5 s: a bullet lives 2 s");
            _world.SetSingleton(new GlobalTime { FrameNumber = 481, TotalTime = 481 / 240.0, TimeScale = 1f });
            _sys.Execute(_world, 1f / 240f);
            Assert.False(_world.IsAlive(bullet), "past 2 s of sim time it is spent");
        }

        /// <summary>
        /// ⭐⭐ SD-S7 R-2 (CE-4784; §3.13g-B2 B2-2 / B2-3) — a POINT-MASS round (<c>Flight</c> 1): each tick the system hands the position owner the tick's MEAN velocity
        /// (<c>PointMass.Step</c>'s Δpos / dt) and keeps the true end velocity on the round; a <c>Flight</c> 0 round's velocity is never touched; 0 B per tick.
        /// 🔴 Red-proof (compile): the point-mass branch removed ⇒ the velocity unchanged ⇒ red.
        /// </summary>
        [Fact]
        public void R2_APointMassRound_GetsTheTicksMeanVelocity_AStraightRoundIsUntouched()
        {
            const float dt = 1f / 60f;
            float k = Fdp.Toolkit.Combat.PointMass.DragK(0.151f);
            var v0 = new Vector3(930f, 0f, 0f);
            var pm = SpawnBullet(Vector3.Zero, 0);
            ref var proj = ref _world.GetComponentRW<BallisticProjectile>(pm);
            proj.Flight = 1; proj.DragK = k; proj.TrueVelocity = v0;
            _world.GetComponentRW<SimVelocity>(pm).Linear = v0;
            var straight = SpawnBullet(new Vector3(0f, 50f, 0f), 0);
            _sys.Execute(_world, dt);
            var vEnd = v0;
            var d = Fdp.Toolkit.Combat.PointMass.Step(ref vEnd, dt, k);
            Assert.Equal(d / dt, _world.GetComponent<SimVelocity>(pm).Linear);
            Assert.Equal(vEnd, _world.GetComponent<BallisticProjectile>(pm).TrueVelocity);
            Assert.True(_world.GetComponent<SimVelocity>(pm).Linear.Z < 0f, "it falls");
            Assert.True(_world.GetComponent<SimVelocity>(pm).Linear.X < 930f, "drag slows it");
            Assert.Equal(new Vector3(100f, 0f, 0f), _world.GetComponent<SimVelocity>(straight).Linear);
        }

        /// <summary>
        /// ⭐ CE-3543 (DESIGN_Marksmanship_Training §26) — a point-mass round's LONG tick is cast along its ARC, not its chord: a 59 ms tick (📐 a first shot's stall) is cast in
        /// ⌈dt·60⌉ = 4 contiguous pieces whose joints are the RK4 flight's own points, from the segment's start to where the position owner put the round; its middle joint stands
        /// ~4 mm ABOVE the chord (g·dt²/8 — the chord hit a face 23 m out 2.7 mm low: mk-sway phase 1 outside its ±2.5 mm box). A 1/60 s tick stays ONE segment (a 60 Hz run unchanged).
        /// 🔴 Red-proof: the arc branch never taken ⇒ one segment ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0.059f, 4)]
        [InlineData(1f / 60f, 1)]
        public void CE3543_APointMassRoundsLongTick_IsCastAlongItsArc_AShortOneStaysOneSegment(float dt, int pieces)
        {
            float k = Fdp.Toolkit.Combat.PointMass.DragK(0.151f);
            var v0 = new Vector3(930f, 0f, 0f);
            var start = new Vector3(0f, 0f, 1.7f);
            var pm = SpawnBullet(start, 0, previousPosition: start);
            ref var proj = ref _world.GetComponentRW<BallisticProjectile>(pm);
            proj.Flight = 1; proj.DragK = k; proj.TrueVelocity = v0;
            _world.GetComponentRW<SimVelocity>(pm).Linear = v0;
            SetCurrentTick(1);
            _sys.Execute(_world, dt);   // the long tick: the step (its mean velocity), the arc kept
            ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            var end = start + _world.GetComponent<SimVelocity>(pm).Linear * dt;   // LinearKinematicsSystem's move
            _world.GetComponentRW<SimTransform>(pm).Position = end;
            SetCurrentTick(2);
            _sys.Execute(_world, 1f / 60f);   // casts the long tick's segment
            ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            var rays = _world.Bus.Read<RaycastRequestEvent>().ToArray();
            Assert.Equal(pieces, rays.Length);
            Assert.Equal(start, rays[0].Start);
            Assert.Equal(end, rays[^1].End);
            for (int i = 1; i < rays.Length; i++) Assert.Equal(rays[i - 1].End, rays[i].Start);
            if (pieces == 1) return;
            var v = v0; float h = dt / pieces;
            var joint = start + Fdp.Toolkit.Combat.PointMass.Step(ref v, h, k);
            joint += Fdp.Toolkit.Combat.PointMass.Step(ref v, h, k);
            Assert.True(Vector3.Distance(joint, rays[1].End) < 1e-4f, $"the joints are the flight's own points: {rays[1].End} vs {joint}");
            float f = (joint.X - start.X) / (end.X - start.X);
            float chordZ = start.Z + f * (end.Z - start.Z);
            Assert.True(rays[1].End.Z - chordZ > 0.003f, $"the arc stands above the chord: {rays[1].End.Z - chordZ:F5} m");
        }

        /// <summary>
        /// Spawns a bullet entity at the given position with the specified spawn tick and shooter.
        /// </summary>
        private Entity SpawnBullet(Vector3 position, uint spawnTick, Entity shooter = default,
                                   Vector3 previousPosition = default)
        {
            var bullet = _world.CreateEntity();
            _world.AddComponent(bullet, new SimTransform { Position = position, Rotation = Quaternion.Identity });
            _world.AddComponent(bullet, new SimVelocity  { Linear = new Vector3(100f, 0f, 0f), Angular = Vector3.Zero });
            _world.AddComponent(bullet, new BallisticProjectile
            {
                Shooter          = shooter,
                PreviousPosition = previousPosition,
                Damage           = CombatConstants.DefaultBulletDamage,
                SpawnTick        = spawnTick,
            });
            return bullet;
        }

        /// <summary>
        /// Runs the system, flushes the cmd buffer, and swaps buffers so that the
        /// published <see cref="RaycastRequestEvent"/>s become readable.
        /// Returns a snapshot array of the published events.
        /// </summary>
        private RaycastRequestEvent[] RunAndReadEvents()
        {
            ISimulationView view = _world;
            _sys.Execute(view, 0.016f);
            ((EntityCommandBuffer)view.GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            var span = _world.Bus.Read<RaycastRequestEvent>();
            var arr  = new RaycastRequestEvent[span.Length];
            span.CopyTo(arr);
            return arr;
        }

        /// <summary>
        /// ⭐ M4 (DESIGN_Missiles_And_Ammo §3) — a GUIDED round lives its flight (<see cref="GuidedRound.LifetimeTicks"/>, from
        /// <c>MissileDto.MaxFlightSeconds</c>), not a bullet's 2 s: at tick 121 a bullet is gone and the missile still flies; past its own
        /// lifetime it goes too. ⛔ A 2 km TOW vanished mid-flight.
        /// </summary>
        [Fact]
        public void M4_AGuidedRound_LivesItsFlight_NotTwoSeconds()
        {
            _world.RegisterComponent<GuidedRound>();
            SetCurrentTick(0);
            var bullet  = SpawnBullet(new Vector3(5f, 0f, 0f), spawnTick: 0);
            var missile = SpawnBullet(new Vector3(5f, 9f, 0f), spawnTick: 0);
            _world.AddComponent(missile, new GuidedRound { LifetimeTicks = 20 * 60 });

            SetCurrentTick(121);
            RunAndReadEvents();
            Assert.False(_world.IsAlive(bullet));
            Assert.True(_world.IsAlive(missile));

            SetCurrentTick(20 * 60 + 1);
            RunAndReadEvents();
            Assert.False(_world.IsAlive(missile));
        }

        /// <summary>
        /// ⭐ <c>CE-2436</c> AU-7 (A-10a) — a shotgun PELLET is spent past its range (<see cref="BallisticProjectile.RangeLimitM"/>): 59 m from its
        /// muzzle it still flies, 61 m out it is gone; a round with no limit at the same place flies on. ✅ Red-proof: the range test dropped ⇒ the
        /// pellet lives on ⇒ red.
        /// </summary>
        [Fact]
        public void CE2436_APellet_IsSpentPastItsRange_ARoundWithNoLimitFliesOn()
        {
            SetCurrentTick(5);
            Entity Round(float x, float limit)
            {
                var e = SpawnBullet(new Vector3(x, 0f, 0f), spawnTick: 0);
                ref var p = ref _world.GetComponentRW<BallisticProjectile>(e);
                p.Muzzle = Vector3.Zero; p.RangeLimitM = limit;
                return e;
            }
            var near = Round(59f, 60f);
            var far = Round(61f, 60f);
            var rifle = Round(61f, 0f);
            RunAndReadEvents();
            Assert.True(_world.IsAlive(near));
            Assert.False(_world.IsAlive(far));
            Assert.True(_world.IsAlive(rifle));
        }

        // ── Test 1 ────────────────────────────────────────────────────────────

        /// <summary>
        /// Two live bullet entities must each publish one <see cref="RaycastRequestEvent"/>.
        /// </summary>
        [Fact]
        public void Ballistics_SubmitsRaycastRequest_ForEachLiveBullet()
        {
            SetCurrentTick(0);
            SpawnBullet(new Vector3(5f,  0f, 0f), spawnTick: 0);
            SpawnBullet(new Vector3(10f, 0f, 0f), spawnTick: 0);

            var events = RunAndReadEvents();
            Assert.Equal(2, events.Length);
        }

        // ── Test 2 ────────────────────────────────────────────────────────────

        /// <summary>
        /// After the system runs, <see cref="BallisticProjectile.PreviousPosition"/> must
        /// equal the bullet's <see cref="SimTransform.Position"/> at the time of the run.
        /// </summary>
        [Fact]
        public void Ballistics_UpdatesPreviousPosition_AfterRequest()
        {
            SetCurrentTick(0);
            var currentPos = new Vector3(5f, 0f, 0f);
            var bullet = SpawnBullet(currentPos, spawnTick: 0, previousPosition: Vector3.Zero);

            _sys.Execute(_world, 0.016f);

            var proj = _world.GetComponent<BallisticProjectile>(bullet);
            Assert.Equal<System.Numerics.Vector3>(currentPos, proj.PreviousPosition);
        }

        // ── Test 3 ────────────────────────────────────────────────────────────

        /// <summary>
        /// A bullet whose <c>CurrentTick - SpawnTick >= BulletLifetimeTicks</c> must be
        /// destroyed (<see cref="EntityRepository.IsAlive"/> returns false).
        /// </summary>
        [Fact]
        public void Ballistics_DestroysEntity_WhenLifetimeExpired()
        {
            // SpawnTick=0, CurrentTick=121 -> age = 121 >= BulletLifetimeTicks(120) -> destroy.
            SetCurrentTick(121);
            var bullet = SpawnBullet(new Vector3(1f, 0f, 0f), spawnTick: 0);

            _sys.Execute(_world, 0.016f);

            Assert.False(_world.IsAlive(bullet), "Bullet entity should have been destroyed after lifetime expired.");
        }

        /// <summary>⭐ Indirect fire IF-1 (I5) — an ARC round lives its own flight + 10 s: a 90 s high-angle round is still flying at 70 s (the
        /// flat 60 s killed it in the air) and is gone after its lifetime. ✅ Red-proof: without the ArcLifetimeTicks read ⇒ gone at 60 s ⇒ red.</summary>
        [Fact]
        public void IF1_AnArcRound_LivesItsTimeOfFlight_NotAFlat60s()
        {
            uint life = FireProcessingSystem.ArcLifetimeTicks(Vector3.Zero, new Vector3(15000f, 0f, 0f),
                new Vector3(0f, 0f, 441.45f));   // straight up and down: ~90 s
            Assert.InRange(life / GuidedRound.TicksPerSecond, 99f, 101f);
            var round = SpawnBullet(new Vector3(1f, 0f, 500f), spawnTick: 0);
            ref var proj = ref _world.GetComponentRW<BallisticProjectile>(round);
            proj.Warhead = WarheadRound.Arc;
            proj.ArcLifetimeTicks = life;
            SetCurrentTick(70 * 60);
            _sys.Execute(_world, 0.016f);
            Assert.True(_world.IsAlive(round), "a 90 s shell is still in the air at 70 s");
            SetCurrentTick(life + 1);
            _sys.Execute(_world, 0.016f);
            Assert.False(_world.IsAlive(round));
            Assert.Equal(CombatConstants.ArcRoundLifetimeTicks, FireProcessingSystem.ArcLifetimeTicks(Vector3.Zero, new Vector3(20f, 0f, 0f), new Vector3(10f, 0f, 10f)));   // never shorter
        }

        // ── Test 4 ────────────────────────────────────────────────────────────

        /// <summary>
        /// An expired bullet must NOT publish a <see cref="RaycastRequestEvent"/> — it is
        /// destroyed before the event is published.
        /// </summary>
        [Fact]
        public void Ballistics_DoesNotSubmitRaycast_WhenLifetimeExpired()
        {
            SetCurrentTick(121);
            SpawnBullet(new Vector3(1f, 0f, 0f), spawnTick: 0);

            var events = RunAndReadEvents();
            Assert.Equal(0, events.Length);
        }

        // ── Test 5 ────────────────────────────────────────────────────────────

        /// <summary>
        /// The <see cref="RaycastRequestEvent.IgnoreEntity"/> field must be set to
        /// <see cref="BallisticProjectile.Shooter"/> to prevent self-hits.
        /// </summary>
        [Fact]
        public void Ballistics_IgnoresShooter_InRaycastRequest()
        {
            SetCurrentTick(0);

            var shooter = _world.CreateEntity();
            _world.AddComponent(shooter, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });

            SpawnBullet(new Vector3(5f, 0f, 0f), spawnTick: 0, shooter: shooter);

            var events = RunAndReadEvents();
            Assert.Equal(1, events.Length);
            Assert.Equal(shooter, events[0].IgnoreEntity);
        }

        // ── CE-3064 (R-206) — near misses ─────────────────────────────────────

        /// <summary>
        /// ⭐ <c>CE-3064</c> — a round passing within <see cref="CombatConstants.NearMissRadius"/> of a unit of ANOTHER side reports
        /// one <see cref="Fdp.Toolkit.Combat.Events.NearMissEvent"/> per pass; the shooter's own side, the shooter and units
        /// farther than the radius report none.
        /// </summary>
        [Fact]
        public void ARoundPassingClose_ReportsOneNearMiss_ForAnotherSideOnly_CE3064()
        {
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.NearMissEvent>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 5f, 100, Fdp.Core.Collections.Allocator.Persistent);
            try
            {
                grid.Clear();
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                Entity Unit(Vector2 at, ForceId force)
                {
                    var e = _world.CreateEntity();
                    _world.AddComponent(e, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.Identity });
                    _world.AddComponent(e, new EntityInfo { ForceId = force });
                    grid.Add(e, at);
                    return e;
                }
                var shooter = Unit(new Vector2(0f, 0f), ForceId.Friend);
                var enemyNear = Unit(new Vector2(30f, 2f), ForceId.Hostile);    // 2 m off the line
                var enemyFar  = Unit(new Vector2(30f, 8f), ForceId.Hostile);    // 8 m off
                var friendNear = Unit(new Vector2(25f, 1f), ForceId.Friend);    // own side

                var bullet = SpawnBullet(new Vector3(40f, 0f, 0f), 0, shooter, previousPosition: new Vector3(10f, 0f, 0f));
                _world.GetComponentRW<BallisticProjectile>(bullet).Muzzle = new Vector3(0.5f, 0f, 1.4f);   // ⭐ CE-3262 — where it left the barrel
                _sys.Execute(_world, 0.016f);
                ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
                _world.Bus.SwapBuffers();
                var events = _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>();
                Assert.Equal(1, events.Length);
                Assert.Equal(enemyNear, events[0].Unit);
                Assert.Equal(30f, events[0].X, 2);
                // ⭐ CE-3262 (DA-14) — the round's ORIGIN rides it (the muzzle), not the shooter. ✅ Red-proof: origin not set ⇒ red.
                Assert.True(events[0].HasOrigin);
                Assert.Equal((0.5f, 0f, 1.4f), (events[0].OriginX, events[0].OriginY, events[0].OriginZ));

                // The same round still near the same unit next tick ⇒ not reported again.
                ref var tf = ref _world.GetComponentRW<SimTransform>(bullet);
                tf.Position = new Vector3(42f, 0f, 0f);
                ref var p = ref _world.GetComponentRW<BallisticProjectile>(bullet);
                p.PreviousPosition = new Vector3(29f, 0f, 0f);
                _sys.Execute(_world, 0.016f);
                ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
                _world.Bus.SwapBuffers();
                Assert.Equal(0, _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>().Length);
                _ = enemyFar; _ = friendNear;
            }
            finally { grid.Dispose(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4652</c> — ONE near miss per man per pass, whatever the frame boundaries: two men 1.5 m apart beside the round's path, the
        /// tick boundary falling BETWEEN them. 📐 Before: the one <c>LastNearMiss</c> slot flipped between the two and the clamp to the segment's
        /// end reported a man the round had not reached yet ⇒ the first man was reported TWICE (and a team of four more often, the count moving with
        /// the frame rate) ⇒ regulars broke under fire meant to leave them standing (<c>ts-fire-discipline</c>). 🔴 Red-proof: the old clamped
        /// test ⇒ the first man gets 2.
        /// </summary>
        [Fact]
        public void CE4652_TwoMenCloseTogether_EachGetOneNearMissPerPass_AcrossATickBoundary()
        {
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.NearMissEvent>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 5f, 100, Fdp.Core.Collections.Allocator.Persistent);
            try
            {
                grid.Clear();
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                Entity Unit(Vector2 at, ForceId force)
                {
                    var e = _world.CreateEntity();
                    _world.AddComponent(e, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.Identity });
                    _world.AddComponent(e, new EntityInfo { ForceId = force });
                    grid.Add(e, at);
                    return e;
                }
                var shooter = Unit(new Vector2(0f, 0f), ForceId.Friend);
                var first  = Unit(new Vector2(30f, 1f), ForceId.Hostile);
                var second = Unit(new Vector2(31.5f, 1f), ForceId.Hostile);
                var bullet = SpawnBullet(new Vector3(30.5f, 0f, 0f), 0, shooter, previousPosition: new Vector3(10f, 0f, 0f));

                int a = 0, b = 0;
                void Tick()
                {
                    _sys.Execute(_world, 0.016f);
                    ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
                    _world.Bus.SwapBuffers();
                    foreach (var ev in _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>())
                    { if (ev.Unit == first) a++; else if (ev.Unit == second) b++; }
                }
                Tick();                                                                   // 10 → 30.5: the boundary between the two
                ref var tf = ref _world.GetComponentRW<SimTransform>(bullet);
                tf.Position = new Vector3(51f, 0f, 0f);
                _world.GetComponentRW<BallisticProjectile>(bullet).PreviousPosition = new Vector3(30.5f, 0f, 0f);
                Tick();                                                                   // 30.5 → 51
                Assert.Equal(1, a);
                Assert.Equal(1, b);
            }
            finally { grid.Dispose(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3548</c> — a round's LAST segment still near-misses the man just beyond its end: the round lands (or strikes the man beside him) 1 m
        /// short of his closest approach and never flies another tick. 📐 Before: CE-4652's UNCLAMPED test dropped him (his projection lies past the segment)
        /// ⇒ <c>archer-ambush</c>'s patrol never halted under the arrows. 🔴 Red-proof: the unclamped test ⇒ 0.
        /// </summary>
        [Fact]
        public void CE3548_ARoundWhoseFlightEndsJustShortOfAMan_StillNearMissesHim_Once()
        {
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.NearMissEvent>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 5f, 100, Fdp.Core.Collections.Allocator.Persistent);
            try
            {
                grid.Clear();
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                Entity Unit(Vector2 at, ForceId force)
                {
                    var e = _world.CreateEntity();
                    _world.AddComponent(e, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.Identity });
                    _world.AddComponent(e, new EntityInfo { ForceId = force });
                    grid.Add(e, at);
                    return e;
                }
                var shooter = Unit(new Vector2(0f, 0f), ForceId.Friend);
                var man = Unit(new Vector2(31.5f, 1f), ForceId.Hostile);   // 1 m past the round's last position, 1 m beside its line
                SpawnBullet(new Vector3(30.5f, 0f, 0f), 0, shooter, previousPosition: new Vector3(10f, 0f, 0f));

                int n = 0;
                for (int k = 0; k < 2; k++)   // the round stays where it ended (it landed): a second tick has a zero-length segment
                {
                    _sys.Execute(_world, 0.016f);
                    ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
                    _world.Bus.SwapBuffers();
                    foreach (var ev in _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>()) if (ev.Unit == man) n++;
                }
                Assert.Equal(1, n);
            }
            finally { grid.Dispose(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2564</c> (R-2169) — a near miss is what flies AROUND the man, judged in 3-D at his eye: a rifle round stopped by the
        /// concrete wall he stands behind is NOT one (1.6 m from where it struck, but through the wall); a man beside its path on the SAME side
        /// is; and a round passing 6 m BELOW a man (a roof, an upper floor) is not. 🔒 User, 2026-12-14: <i>"near miss is everything that
        /// actually flies around you … the guys are pinned by the bullets hitting the other side of the wall"</i>.
        /// 🔴 Red-proof: the flat 2-D test alone ⇒ the man behind the wall and the man above are near-missed ⇒ red.
        /// </summary>
        [Fact]
        public void CE2564_ARoundStoppedByTheWallHeIsBehind_IsNoNearMiss_NorOneFarBelowHim_OneBesideHimInTheOpenOrOverHisHeadIs()
        {
            SeedTerrain();   // a 2 m concrete wall along y = 10, x 0..10
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.NearMissEvent>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 5f, 100, Fdp.Core.Collections.Allocator.Persistent);
            try
            {
                grid.Clear();
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                Entity Unit(Vector3 at, ForceId force)
                {
                    var e = _world.CreateEntity();
                    _world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                    _world.AddComponent(e, new EntityInfo { ForceId = force });
                    grid.Add(e, new Vector2(at.X, at.Y));
                    return e;
                }
                var shooter = Unit(new Vector3(5f, -50f, 0f), ForceId.Friend);
                var behindWall = Unit(new Vector3(5.5f, 11.2f, 0f), ForceId.Hostile);   // 1.3 m past where the round strikes, the wall between
                var beside = Unit(new Vector3(6.5f, 7f, 0f), ForceId.Hostile);         // 1.5 m beside its path, in the open
                var round = SpawnRound(new Vector3(5f, 0f, 1.6f), new Vector3(5f, 15f, 1.6f), damage: 25f, penetration: 5f);   // a rifle round
                _world.GetComponentRW<BallisticProjectile>(round).Shooter = shooter;

                RunAndReadEvents();
                var hit = _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>().ToArray();
                Assert.Contains(hit, e => e.Unit == beside);
                Assert.DoesNotContain(hit, e => e.Unit == behindWall);

                // a man 6 m ABOVE a round's path (a roof): the flat test calls it 0.5 m — he hears nothing close
                var onTheRoof = Unit(new Vector3(30.5f, 60f, 6f), ForceId.Hostile);
                var low = SpawnRound(new Vector3(30f, 50f, 0.5f), new Vector3(30f, 70f, 0.5f), damage: 25f, penetration: 5f);
                _world.GetComponentRW<BallisticProjectile>(low).Shooter = shooter;
                SetCurrentTick(1);
                RunAndReadEvents();
                Assert.DoesNotContain(_world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>().ToArray(), e => e.Unit == onTheRoof);

                // ⭐ the flat 3 m is still the reach: a round 3.7 m up, 2.5 m to his side (ts-fire-discipline's gunner) cracks over him —
                //   📐 a 3-D sphere at his eye called it 3.2 m and lost him
                var underTheCrack = Unit(new Vector3(72.5f, 60f, 0f), ForceId.Hostile);
                var high = SpawnRound(new Vector3(70f, 50f, 3.7f), new Vector3(70f, 70f, 3.7f), damage: 25f, penetration: 5f);
                _world.GetComponentRW<BallisticProjectile>(high).Shooter = shooter;
                SetCurrentTick(2);
                RunAndReadEvents();
                Assert.Contains(_world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>().ToArray(), e => e.Unit == underTheCrack);
            }
            finally { grid.Dispose(); }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5068</c> B (user 2026-12-20: rounds striking a man's cover count as fired on, not as a near miss) — the round stopped by the
        /// concrete wall a man stands behind tells HIM he is shot at (<c>FiredOn</c>, once) and is still no near miss (R-2169: it does not pin
        /// him); the man beside its path in the open gets the near miss and no <c>FiredOn</c>. 📐 tut-4b: 63 rounds on a grenadier's wall raised
        /// nothing, so his squad never knew it was under fire. 🔴 Red-proof: no FiredOn branch ⇒ the man behind the wall gets nothing ⇒ red.
        /// </summary>
        [Fact]
        public void CE5068_ARoundOnTheCoverHeIsBehind_TellsHimHeIsFiredOn_StillNoNearMiss()
        {
            SeedTerrain();   // a 2 m concrete wall along y = 10, x 0..10
            _world.RegisterComponent<EntityInfo>();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Events.NearMissEvent>();
            if (!_world.Bus.IsRegistered<Fdp.Toolkit.Perception.Events.SensorChangedEvent>()) _world.RegisterEvent<Fdp.Toolkit.Perception.Events.SensorChangedEvent>();
            var grid = global::CarKinem.Spatial.SpatialHashGrid.Create(100, 100, 5f, 100, Fdp.Core.Collections.Allocator.Persistent);
            try
            {
                grid.Clear();
                _world.SetSingleton(new global::CarKinem.Spatial.SpatialGridData { Grid = grid });
                Entity Unit(Vector3 at, ForceId force)
                {
                    var e = _world.CreateEntity();
                    _world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
                    _world.AddComponent(e, new EntityInfo { ForceId = force });
                    grid.Add(e, new Vector2(at.X, at.Y));
                    return e;
                }
                var shooter = Unit(new Vector3(5f, -50f, 0f), ForceId.Friend);
                var behindWall = Unit(new Vector3(5.5f, 11.2f, 0f), ForceId.Hostile);
                var beside = Unit(new Vector3(6.5f, 7f, 0f), ForceId.Hostile);
                var round = SpawnRound(new Vector3(5f, 0f, 1.6f), new Vector3(5f, 15f, 1.6f), damage: 25f, penetration: 5f);
                _world.GetComponentRW<BallisticProjectile>(round).Shooter = shooter;

                RunAndReadEvents();
                var misses = _world.Bus.Read<Fdp.Toolkit.Combat.Events.NearMissEvent>().ToArray();
                var senses = _world.Bus.Read<Fdp.Toolkit.Perception.Events.SensorChangedEvent>().ToArray();
                Assert.DoesNotContain(misses, e => e.Unit == behindWall);   // R-2169 stands
                Assert.Single(senses, e => e.Unit == behindWall && e.What == Fdp.Toolkit.Perception.Events.SensorChange.FiredOn);
                Assert.Contains(misses, e => e.Unit == beside);
                Assert.DoesNotContain(senses, e => e.Unit == beside && e.What == Fdp.Toolkit.Perception.Events.SensorChange.FiredOn);
            }
            finally { grid.Dispose(); }
        }

        // ── ⭐ Buildings §3d P2 (R-217) — rounds through the terrain ─────────────────────────────────────────────

        /// <summary>A concrete wall at y = 10 (0.2 m), two wooden fences at y = 20 and y = 30 (0.05 m — 3 mm RHA each), a chain-link
        /// fence at y = 40; everything 2 m high.</summary>
        private void SeedTerrain()
            => _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "wall", "height": 2, "thickness": 0.2, "material": "concrete" }, "geometry": { "type": "LineString", "coordinates": [[0,10],[10,10]] } },
              { "type": "Feature", "properties": { "kind": "fence", "height": 2 }, "geometry": { "type": "LineString", "coordinates": [[20,20],[30,20]] } },
              { "type": "Feature", "properties": { "kind": "fence", "height": 2 }, "geometry": { "type": "LineString", "coordinates": [[20,30],[30,30]] } },
              { "type": "Feature", "properties": { "kind": "fence", "height": 2, "material": "fence-chainlink" }, "geometry": { "type": "LineString", "coordinates": [[40,40],[50,40]] } } ] }
            """));

        private Entity SpawnRound(Vector3 from, Vector3 to, float damage, float penetration)
        {
            var bullet = SpawnBullet(to, 0, previousPosition: from);
            ref var p = ref _world.GetComponentRW<BallisticProjectile>(bullet);
            p.Damage = damage;
            p.Penetration = penetration;
            return bullet;
        }

        private Fdp.Toolkit.Combat.Contracts.RoundImpactNotification[] Impacts()
            => _world.Bus.Read<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>().ToArray();

        /// <summary>
        /// ⭐⭐ CE-1128 (docs/DESIGN_Visual_Effects.md §10 IM-2, IM-4) — a round MARKS every surface it meets: a fence it passes on BOTH
        /// sides (the entry facing the shooter, the exit facing away — R-217 already lets it go on), then the fence that stops it, each with
        /// the face's normal. 🔒 User, 2026-10-16: <i>"Every surface pierced should get a decal and particle effect on the entry side (maybe
        /// also in the exit side…)"</i>.
        /// </summary>
        [Fact]
        public void CE1128_AFenceIsMarkedOnBothSides_TheFenceThatStopsTheRound_OnItsNearFace_EachWithItsNormal()
        {
            SeedTerrain();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
            var round = SpawnRound(new Vector3(25, 15, 1.6f), new Vector3(25, 25, 1.6f), damage: 25f, penetration: 5f);

            RunAndReadEvents();
            var through = Impacts();
            Assert.Equal(2, through.Length);
            Assert.Equal((byte)ImpactKind.Entry, through[0].Kind);
            Assert.InRange(through[0].Y, 19.965f, 19.985f);
            Assert.Equal(new Vector3(0, -1, 0), new Vector3(through[0].NormalX, through[0].NormalY, through[0].NormalZ));   // faces the shooter
            Assert.Equal((byte)ImpactKind.Exit, through[1].Kind);
            Assert.InRange(through[1].Y, 20.015f, 20.035f);
            Assert.Equal(new Vector3(0, 1, 0), new Vector3(through[1].NormalX, through[1].NormalY, through[1].NormalZ));    // faces away
            Assert.True(through[1].TravelY > 0f);

            ref var tf = ref _world.GetComponentRW<SimTransform>(round);
            tf.Position = new Vector3(25, 35, 1.6f);
            SetCurrentTick(1);
            RunAndReadEvents();
            var stop = Assert.Single(Impacts());
            Assert.Equal((byte)ImpactKind.Stop, stop.Kind);
            Assert.InRange(stop.Y, 29.965f, 29.985f);
            Assert.Equal(-1f, stop.NormalY, 3);
        }

        /// <summary>
        /// ⭐ CE-1128 (IM-2) — a bullet aimed at the GROUND stops there and marks it, facing up. ⛔ The fire query does not count flat ground,
        /// so it flew on below it until it expired: nothing could be marked. A WARHEAD round's stop is NOT marked (its burst draws it — IM-5).
        /// </summary>
        [Fact]
        public void CE1128_ABulletAimedAtTheGround_StopsThereAndMarksIt_FacingUp_AWarheadRoundsStopIsLeftToItsBurst()
        {
            SeedTerrain();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
            var round = SpawnRound(new Vector3(60, 60, 1.6f), new Vector3(60, 70, -1.6f), damage: 25f, penetration: 5f);

            var req = Assert.Single(RunAndReadEvents());
            Assert.Equal(0f, req.End.Z, 3);                                         // the raycast ends at the ground
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(round).StoppedTick);
            var mark = Assert.Single(Impacts());
            Assert.Equal((byte)ImpactKind.Stop, mark.Kind);
            Assert.InRange(mark.Y, 64.99f, 65.01f);
            Assert.Equal(1f, mark.NormalZ, 3);

            var shell = SpawnRound(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f), damage: 25f, penetration: 5f);
            _world.GetComponentRW<BallisticProjectile>(shell).Warhead = WarheadRound.Area;
            SetCurrentTick(1);
            RunAndReadEvents();
            Assert.DoesNotContain(Impacts(), i => i.Kind == (byte)ImpactKind.Stop && i.Y < 11f);   // stopped by the wall: its burst draws
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3744</c> (behaviors' NOTE_Behaviors_To_Backend_Grazing_Rocket_Under_The_Ground) — a round GRAZING into a RISE stops where it enters the slope: the ground rises at 5°
        /// from y 50; a segment descending ~1° from (60, 45, 0.9) to (60, 85, 0.2) — its end under the rise, its start BELOW the ground at the end's xy (the old test's blind spot) — stops
        /// at y ≈ 57.7 on the slope, a bullet and a warhead round alike. 🔴 Red-proof: the end-only test ⇒ it flies on inside the earth.
        /// </summary>
        [Fact]
        public void CE3744_ARoundGrazingIntoARise_StopsOnTheSlope_NotInsideIt()
        {
            const int n = 121;
            var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = MathF.Max(0f, (y - 50) * MathF.Tan(5f * MathF.PI / 180f));
            _world.SetSingletonManaged(new Fdp.Toolkit.Terrain.TerrainWorld { Name = "rise", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(120f),
                                                                              Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(Vector2.Zero, 1f, n, n, h) });
            var bullet = SpawnRound(new Vector3(60, 45, 0.9f), new Vector3(60, 85, 0.2f), damage: 25f, penetration: 5f);
            var shell = SpawnRound(new Vector3(70, 45, 0.9f), new Vector3(70, 85, 0.2f), damage: 25f, penetration: 5f);
            _world.GetComponentRW<BallisticProjectile>(shell).Warhead = WarheadRound.Area;
            RunAndReadEvents();
            foreach (var r in new[] { bullet, shell })
            {
                Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(r).StoppedTick);
                var at = _world.GetComponent<SimTransform>(r).Position;
                Assert.InRange(at.Y, 56.5f, 59f);                                                        // on the slope's face, not 85 m in the earth
                Assert.InRange(at.Z - MathF.Max(0f, (at.Y - 50f) * MathF.Tan(5f * MathF.PI / 180f)), -0.3f, 0.3f);   // at the ground there
            }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3425</c> — <see cref="Fdp.Toolkit.World.IWorldQuery.GroundEntry"/>'s skip (a 16-sample piece above <c>GroundCeiling</c> is not sampled) gives the PLAIN 1 m march's answer,
        /// bit for bit: 4 000 random segments over hilly ground (grazing, descending into it, starting under it, far above it) — the same hit and the same <c>t</c> as the march written out here;
        /// and the bound is real (a segment 1.5 m over flat ground has a ceiling under it). 🔴 Red-proof (compiles): <c>HighestIn</c> returning its lowest block ⇒ a hill is skipped ⇒ red.
        /// </summary>
        [Fact]
        public void CE3425_GroundEntrysSkip_GivesThePlainMarchsAnswer()
        {
            const int n = 201;
            var h = new float[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) h[y * n + x] = y < 40 ? 0f : 3f * MathF.Sin(x * 0.11f) * MathF.Cos(y * 0.07f) + 2f * MathF.Sin(y * 0.031f + 1f);
            var world = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "hills", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(200f), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(Vector2.Zero, 1f, n, n, h) };
            Fdp.Toolkit.World.IWorldQuery q = new Fdp.Toolkit.Terrain.TerrainWorldQuery(world);
            Assert.True(q.GroundCeiling(new Vector3(5, 5, 1.5f), new Vector3(35, 30, 1.5f)) < 1.5f);   // flat ground: the bound lets the march skip
            var rng = new Random(3425);
            int hits = 0;
            for (int k = 0; k < 4000; k++)
            {
                var a = new Vector3(rng.NextSingle() * 200f, rng.NextSingle() * 200f, -4f + rng.NextSingle() * 14f);
                var b = a + new Vector3(rng.NextSingle() * 120f - 60f, rng.NextSingle() * 120f - 60f, rng.NextSingle() * 10f - 7f);
                bool got = q.GroundEntry(a, b, out float t);
                bool want = PlainMarch(q, a, b, out float tw);
                Assert.Equal(want, got);
                Assert.Equal(tw, t);
                if (got) hits++;
            }
            Assert.InRange(hits, 200, 3800);   // the sample holds both answers
        }

        /// <summary>CE-3744's march as it was before CE-3425's skip: every 1 m, then 12 bisections.</summary>
        private static bool PlainMarch(Fdp.Toolkit.World.IWorldQuery w, Vector3 from, Vector3 to, out float t)
        {
            t = 1f;
            if (w.InEarth(from)) return false;
            int n = Math.Max(1, (int)MathF.Ceiling(Vector3.Distance(from, to) / 1f));
            float prev = 0f;
            for (int i = 1; i <= n; i++)
            {
                float s = (float)i / n;
                if (!w.InEarth(Vector3.Lerp(from, to, s))) { prev = s; continue; }
                float lo = prev, hi = s;
                for (int k = 0; k < 12; k++) { float mid = (lo + hi) * 0.5f; var m = Vector3.Lerp(from, to, mid); if (m.Z < w.GroundHeightAt(m.X, m.Y) && !w.InVolume(m)) hi = mid; else lo = mid; }
                t = lo;
                return true;
            }
            return false;
        }

        // a lake 2 m deep over flat ground (the ground under the water is its bed): level 2, ground 0
        private void Lake()
            => _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
                  {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":2,"label":"lake"},
                   "geometry":{"type":"Polygon","coordinates":[[[-50,-50],[50,-50],[50,50],[-50,50],[-50,-50]]]}}]}
                """, "lake"));

        /// <summary>
        /// ⭐⭐ <c>CE-3769</c> (unreal-ig's NOTE Rounds_Into_Water) — a rifle round fired DOWN into a lake splashes AT the surface (an Entry impact, material Water, normal up —
        /// what the IG draws a splash from) and stops within <see cref="BallisticsSystem.WaterStopM"/> under it — ⛔ never at the bed 2 m down, never a Soil puff there;
        /// a warhead round bursts at the surface. 🔴 Red-proof: the water arm dropped ⇒ it flies to the bed, a Soil stop at z 0 ⇒ red.
        /// </summary>
        [Fact]
        public void CE3769_ARoundIntoALake_SplashesAtTheSurface_AndStopsJustUnderIt_AShellBurstsOnIt()
        {
            Lake();
            _world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
            var round = SpawnRound(new Vector3(0, -6, 5f), new Vector3(0, 6, -1f), damage: 25f, penetration: 5f);
            var shell = SpawnRound(new Vector3(10, -6, 5f), new Vector3(10, 6, -1f), damage: 25f, penetration: 5f);
            _world.GetComponentRW<BallisticProjectile>(shell).Warhead = WarheadRound.Area;
            RunAndReadEvents();

            var hits = Impacts();
            var splash = Assert.Single(hits);
            Assert.Equal((byte)ImpactKind.Entry, splash.Kind);
            Assert.Equal((byte)ImpactMaterial.Water, splash.Material);
            Assert.InRange(splash.Z, 1.98f, 2.02f);                       // AT the surface (level 2)
            Assert.Equal(1f, splash.NormalZ, 3);
            Assert.DoesNotContain(hits, h => h.Material == (byte)ImpactMaterial.Soil);
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(round).StoppedTick);
            var at = _world.GetComponent<SimTransform>(round).Position;
            Assert.InRange(at.Z, 2f - BallisticsSystem.WaterStopM, 1.99f);   // spent within a metre of water, never on the bed (z 0)

            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(shell).StoppedTick);
            Assert.InRange(_world.GetComponent<SimTransform>(shell).Position.Z, 1.9f, 2.3f);   // its burst point: on the surface, not the bed
        }

        [Fact]
        public void R217_AConcreteWall_EndsTheSegmentAtTheWall_FreezesTheRound_AndRemovesItAfterTheGrace()
        {
            SeedTerrain();
            var round = SpawnRound(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f), damage: 25f, penetration: 5f);   // a rifle round

            var req = Assert.Single(RunAndReadEvents());
            Assert.Equal(9.9f, req.End.Y, 3);                      // ⭐ the raycast stops at the wall's face — no unit beyond it is struck
            var p = _world.GetComponent<BallisticProjectile>(round);
            Assert.NotEqual(0u, p.StoppedTick);
            Assert.Equal(9.9f, _world.GetComponent<SimTransform>(round).Position.Y, 3);    // frozen at the wall
            Assert.Equal(Vector3.Zero, _world.GetComponent<SimVelocity>(round).Linear);
            Assert.Equal(25f, p.Damage);                           // the muzzle values are never rewritten

            // ⭐ kept for the grace (its segments' raycasts take three ticks to resolve) — no further raycasts — then removed
            for (uint t = 1; t < CombatConstants.StoppedRoundGraceTicks; t++)
            {
                SetCurrentTick(t);
                Assert.Empty(RunAndReadEvents());
                Assert.True(_world.IsAlive(round), $"removed at tick {t}, inside the grace");
            }
            SetCurrentTick(CombatConstants.StoppedRoundGraceTicks + 1);
            RunAndReadEvents();
            Assert.False(_world.IsAlive(round));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-4) — an ARROW (a round whose look <c>Sticks</c>) that stops in a WALL keeps its POSE: not flat, not at the surface — its rotation takes +X onto its flight
        /// direction, its point is pushed a THIRD of its length (0.75 m ⇒ 0.25 m) into the wall along the flight, and after the grace it LIES (<c>Landed</c>) for its 600 s instead of going.
        /// 🔴 Red-proof: no <c>Stick</c> call ⇒ the rotation stays identity and the point stays at the surface ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_AnArrowStoppedByAWall_KeepsItsFlightRotation_ThirdOfItsLengthIn_AndLies()
        {
            SeedTerrain();
            const long Arrow = 9066;
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("arrow", Arrow);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.MunitionVisualDto { Shape = Fdp.Toolkit.Tkb.Domain.MunitionShape.Arrow, Length = 0.75f, Diameter = 0.008f, Sticks = true });
            db.Register(t);
            _world.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var round = SpawnRound(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f), damage: 45f, penetration: 4f);
            ref var p = ref _world.GetComponentRW<BallisticProjectile>(round);
            p.Ammo = Arrow; p.Warhead = (byte)(WarheadRound.Sticks | WarheadRound.Lingers | WarheadRound.Arc); p.FuzeRemaining = 600f;

            RunAndReadEvents();
            var at = _world.GetComponent<SimTransform>(round);
            var nose = Vector3.Transform(Vector3.UnitX, at.Rotation);
            Assert.Equal(1f, nose.Y, 3);                                     // along its flight (+Y), not flat-yawed from a seed
            Assert.Equal(9.9f + 0.75f / 3f, at.Position.Y, 3);               // a third of its length into the wall
            Assert.Equal(1.6f, at.Position.Z, 3);

            for (uint tick = 1; tick <= CombatConstants.StoppedRoundGraceTicks + 1; tick++) { SetCurrentTick(tick); RunAndReadEvents(); }
            Assert.True(_world.IsAlive(round));
            Assert.NotEqual(0, _world.GetComponent<BallisticProjectile>(round).Warhead & WarheadRound.Landed);   // it lies, its 600 s
            Assert.Equal(1, _sys.LyingCount);
            Assert.Equal(1f, Vector3.Transform(Vector3.UnitX, _world.GetComponent<SimTransform>(round).Rotation).Y, 3);   // and keeps the pose
        }

        /// <summary>⭐ <c>CE-4649</c> (BW-4) — the rotation helper: +X onto any direction (the shortest turn), also straight down / straight back.</summary>
        [Fact]
        public void CE4649_AlongX_TurnsTheShaftOntoTheFlight()
        {
            foreach (var d in new[] { Vector3.UnitY, -Vector3.UnitX, -Vector3.UnitZ, Vector3.Normalize(new Vector3(1f, 2f, -0.5f)), Vector3.UnitX })
                Assert.True(Vector3.Distance(Vector3.Transform(Vector3.UnitX, BallisticsSystem.AlongX(d)), d) < 1e-4f, d.ToString());
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4649</c> (bows BW-4) — the CAP, for EVERY lying round: at most <see cref="BallisticsSystem.LyingCap"/> (256) lie on a node; the 257th that lands removes the OLDEST, and a
        /// steady stream of more allocates NOTHING (R-2084). 🔴 Red-proof: no removal of the oldest ⇒ 257 alive ⇒ red.
        /// </summary>
        [Fact]
        public void CE4649_TheLyingCap_257thRemovesTheOldest_AndAllocatesNothing()
        {
            var lying = new Entity[BallisticsSystem.LyingCap + 40];
            for (int i = 0; i < lying.Length; i++)
            {
                lying[i] = SpawnBullet(new Vector3(i, 0, 0), 0);
                _world.GetComponentRW<BallisticProjectile>(lying[i]).Warhead = (byte)(WarheadRound.Landed | WarheadRound.Lingers);
            }
            for (int i = 0; i < BallisticsSystem.LyingCap; i++) _sys.NoteLying(_world, lying[i]);
            Assert.Equal(BallisticsSystem.LyingCap, _sys.LyingCount);
            Assert.True(_world.IsAlive(lying[0]));

            _sys.NoteLying(_world, lying[BallisticsSystem.LyingCap]);          // the 257th
            Assert.False(_world.IsAlive(lying[0]));                             // the oldest is gone
            Assert.True(_world.IsAlive(lying[1]));
            Assert.True(_world.IsAlive(lying[BallisticsSystem.LyingCap]));
            Assert.Equal(BallisticsSystem.LyingCap, _sys.LyingCount);

            for (int i = 1; i <= 5; i++) _sys.NoteLying(_world, lying[BallisticsSystem.LyingCap + i]);   // warm
            // ⭐ behaviors' NOTE (NearMiss_And_LyingCap ②): under the strict guards a destroy is recorded in the PROCESS-WIDE AccessTrace, whose buffer grows
            //   with what the earlier tests recorded — a one-off growth (4 496 B, measured) landed in the one window 2 runs in 3. ⇒ three windows; the cheapest
            //   must be 0 (a growth lands in at most one; a real per-call allocation makes every window non-zero)
            long cheapest = long.MaxValue;
            int next = 6;
            for (int w = 0; w < 3; w++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int n = 0; n < 11; n++, next++) _sys.NoteLying(_world, lying[BallisticsSystem.LyingCap + next]);
                cheapest = Math.Min(cheapest, GC.GetAllocatedBytesForCurrentThread() - before);
            }
            Assert.Equal(0L, cheapest);
            for (; next < 40; next++) _sys.NoteLying(_world, lying[BallisticsSystem.LyingCap + next]);   // every spawned round noted
            int alive = 0; foreach (var e in lying) if (_world.IsAlive(e)) alive++;
            Assert.Equal(BallisticsSystem.LyingCap, alive);
        }

        [Fact]
        public void R217_AWoodenFence_PassesARifleRound_TheFrontIsReduced_TheMuzzleValuesAreNot_TheSecondFenceStopsIt()
        {
            SeedTerrain();
            var round = SpawnRound(new Vector3(25, 15, 1.6f), new Vector3(25, 25, 1.6f), damage: 25f, penetration: 5f);

            var req = Assert.Single(RunAndReadEvents());
            Assert.Equal(25f, req.End.Y, 3);                       // passes: 5 mm vs 3 mm ⇒ chance 1
            var p = _world.GetComponent<BallisticProjectile>(round);
            Assert.Equal(25f, p.Damage);                           // ⚠ the muzzle values: a hit carries from the muzzle, whenever it resolves
            Assert.Equal(5f, p.Penetration);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(25, 15, 1.6f), p.Muzzle);
            Assert.Equal(25f, p.FrontDamage, 3);
            Assert.Equal(2f, p.FrontPenetration, 3);               // 5 − 3
            Assert.Equal(0u, p.StoppedTick);

            // next segment through the second fence: 2 mm vs 3 mm ⇒ pen/armour 0.67 < 0.8 ⇒ stopped
            ref var tf = ref _world.GetComponentRW<SimTransform>(round);
            tf.Position = new Vector3(25, 35, 1.6f);
            SetCurrentTick(1);
            var req2 = Assert.Single(RunAndReadEvents());
            Assert.Equal(29.975f, req2.End.Y, 3);
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(round).StoppedTick);
        }

        [Fact]
        public void R217_AnUnknownRound_ThroughChainLink_KeepsFullDamage_AndStaysUnknown_OverTheWallNothingHappens()
        {
            SeedTerrain();
            var through = SpawnRound(new Vector3(45, 35, 1.6f), new Vector3(45, 45, 1.6f), damage: 25f, penetration: 0f);
            var over    = SpawnRound(new Vector3(5, 0, 2.5f), new Vector3(5, 15, 2.5f), damage: 25f, penetration: 5f);
            var reqs = RunAndReadEvents();
            Assert.Equal(2, reqs.Length);
            var a = _world.GetComponent<BallisticProjectile>(through);
            Assert.Equal(0u, a.StoppedTick);
            Assert.Equal(25f, a.FrontDamage, 3);                   // 5 mm (the unknown-round fallback) vs 0.025 mm ⇒ chance 1
            Assert.Equal(0f, a.FrontPenetration);                  // still unknown ⇒ still ignores armour
            var b = _world.GetComponent<BallisticProjectile>(over);
            Assert.Equal(0u, b.StoppedTick);
            Assert.Equal(5f, b.FrontPenetration);
        }

        [Fact]
        public void R217_Cross_IsTheArmourRamp_DamageTimesChance_ASpentKnownRoundKeepsATracePositivePenetration()
        {
            float dmg = 100f, pen = 330f;                          // vs 300: ratio 1.1 ⇒ chance 0.75
            Assert.True(TerrainPenetration.Cross(300f, ref dmg, ref pen));
            Assert.Equal(75f, dmg, 3);
            Assert.Equal(30f, pen, 3);

            dmg = 100f; pen = 270f;                                // ratio 0.9 ⇒ chance 0.25, pen − 300 < 0 ⇒ spent, NOT unknown
            Assert.True(TerrainPenetration.Cross(300f, ref dmg, ref pen));
            Assert.Equal(25f, dmg, 3);
            Assert.Equal(TerrainPenetration.SpentPenetrationMm, pen);

            dmg = 100f; pen = 230f;                                // ratio 0.77 ⇒ stopped, values untouched
            Assert.False(TerrainPenetration.Cross(300f, ref dmg, ref pen));
            Assert.Equal(100f, dmg);
        }

        [Fact]
        public void R217_NoTerrainResident_BehavesAsBefore()
        {
            var round = SpawnRound(new Vector3(5, 0, 1.6f), new Vector3(5, 15, 1.6f), damage: 25f, penetration: 5f);
            var req = Assert.Single(RunAndReadEvents());
            Assert.Equal(15f, req.End.Y);
            Assert.Equal(0u, _world.GetComponent<BallisticProjectile>(round).StoppedTick);
            Assert.Equal(0, _world.GetComponent<BallisticProjectile>(round).TerrainFlags);   // untouched without terrain
        }

        /// <summary>The scenario's global weather: ONE steady wind toward <paramref name="toward"/> at every height (the same World Environment a scenario authors).</summary>
        private void Wind(Vector2 toward)
        {
            _world.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
            _world.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
            var env = _world.CreateEntity();
            _world.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks });
            _world.AddComponent(env, Fdp.Toolkit.Weather.WeatherConditions.SteadyWind(toward));
        }

        /// <summary>
        /// ⭐⭐ CE-4810 G4-1 (DESIGN_Marksmanship_Training §27) — a point-mass round flies in the scenario's WIND: the tick's mean velocity is <c>PointMass.Step(…, wind)</c>'s, the wind kept on the round (<c>ArcWind</c>), and the NEXT tick's
        /// long-tick raycast re-flies the SAME air — the arc's joint is the wind-flown flight's own point (a 59 ms tick: 4 pieces), not the calm one 3 mm away. A round in no weather flies calm (the existing rails). Derived: 5 m/s toward +Y,
        /// the 5.56 ball: over 59 ms the lateral velocity grows by 5·(1 − vx/v0) ≈ 5·0.0066 = 0.033 m/s ⇒ ~1 mm lateral at the end — the joint must carry it, to 1e-4 m.
        /// 🔴 Red-proof (compiles): the cast arc re-flown calm (<c>arcWind</c> dropped) ⇒ the joint misses the wind-flown point ⇒ red.
        /// </summary>
        [Fact]
        public void G41_APointMassRound_FliesInTheWind_AndItsLongTickRayFollowsTheSameAir()
        {
            const float dt = 0.059f; var wind = new Vector2(0f, 5f);
            Wind(wind);
            float k = Fdp.Toolkit.Combat.PointMass.DragK(0.151f);
            var v0 = new Vector3(930f, 0f, 0f); var start = new Vector3(0f, 0f, 1.7f);
            var pm = SpawnBullet(start, 0, previousPosition: start);
            ref var proj = ref _world.GetComponentRW<BallisticProjectile>(pm);
            proj.Flight = 1; proj.DragK = k; proj.TrueVelocity = v0;
            _world.GetComponentRW<SimVelocity>(pm).Linear = v0;
            SetCurrentTick(1);
            _sys.Execute(_world, dt);
            ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            wind = _world.GetComponent<BallisticProjectile>(pm).ArcWind;   // what the field read (SteadyWind's float trig: 4e-7 east of the 5 m/s north)
            Assert.True(Vector2.Distance(wind, new Vector2(0f, 5f)) < 1e-5f, $"the round was handed the scenario's wind: {wind}");
            var vWind = v0; var d = Fdp.Toolkit.Combat.PointMass.Step(ref vWind, dt, k, wind);
            Assert.Equal(d / dt, _world.GetComponent<SimVelocity>(pm).Linear);
            Assert.Equal(vWind, _world.GetComponent<BallisticProjectile>(pm).TrueVelocity);
            Assert.True(_world.GetComponent<SimVelocity>(pm).Linear.Y > 0f, "downwind");
            var end = start + _world.GetComponent<SimVelocity>(pm).Linear * dt;
            _world.GetComponentRW<SimTransform>(pm).Position = end;
            SetCurrentTick(2);
            _sys.Execute(_world, 1f / 60f);
            ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
            _world.Bus.SwapBuffers();
            var rays = _world.Bus.Read<RaycastRequestEvent>().ToArray();
            Assert.Equal(4, rays.Length);
            var v = v0; float h = dt / 4f;
            var joint = start + Fdp.Toolkit.Combat.PointMass.Step(ref v, h, k, wind);
            joint += Fdp.Toolkit.Combat.PointMass.Step(ref v, h, k, wind);
            Assert.True(Vector3.Distance(joint, rays[1].End) < 1e-5f, $"the ray follows the wind-flown arc: {rays[1].End} vs {joint}");
            var vc = v0; var calm = start + Fdp.Toolkit.Combat.PointMass.Step(ref vc, h, k); calm += Fdp.Toolkit.Combat.PointMass.Step(ref vc, h, k);
            Assert.True(Vector3.Distance(calm, joint) > 1e-4f, "(the calm joint is a different point — the rail can tell them apart)");
        }

        // ── ⭐⭐ CE-3594 (underground stage A2; DESIGN_Buried_Buildings_And_Moving_Rooms §4) — a round meets EARTH, not the ground's height ─────────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-3594</c> A2 ①②④ — a room buried under flat ground, a pit against its open door (<see cref="Fdp.Toolkit.Terrain.Tests.BuriedTestWorld"/>): ① a round fired from the pit through the doorway FLIES ON 3 m into the room (it did not, or
        /// it stopped at the mouth: the ground there is over its head); ② a round fired UP inside the room stops at its earth ceiling (z −1.51); ④ a round fired sideways from the pit into the earth beside the doorway stops at the earth's face.
        /// 🔴 Red-proof: the old ground test (<c>HasBuried</c> false) ⇒ ② flies on through the earth (it needed the START above the ground).
        /// </summary>
        [Fact]
        public void CE3594_ARound_FliesIntoATunnelMouth_StopsAtItsEarthCeiling_AndAtTheEarthBesideTheDoorway()
        {
            _world.RegisterEvent<Fdp.Toolkit.Combat.Contracts.RoundImpactNotification>();
            var (w, _) = Fdp.Toolkit.Terrain.Tests.BuriedTestWorld.Build();
            _world.SetSingletonManaged(w);
            float eye = w.Buried[0].FloorZ + 1.0f;   // −2.51
            var inward = SpawnRound(new Vector3(0, 5f, eye), new Vector3(0, -0.5f, eye), damage: 25f, penetration: 5f);
            var req = Assert.Single(RunAndReadEvents());
            Assert.Equal(0u, _world.GetComponent<BallisticProjectile>(inward).StoppedTick);          // ① it flew the whole way: through the pit, the doorway, 2.5 m into the room
            Assert.Equal(-0.5f, req.End.Y, 2);

            SetCurrentTick(1);
            var up = SpawnRound(new Vector3(0, -0.5f, eye), new Vector3(0, -0.5f, 3f), damage: 25f, penetration: 5f);
            RunAndReadEvents();
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(up).StoppedTick);          // ② it stopped
            Assert.InRange(_world.GetComponent<SimTransform>(up).Position.Z, w.Buried[0].CeilingZ - 0.1f, w.Buried[0].CeilingZ + 0.01f);

            SetCurrentTick(2);
            var side = SpawnRound(new Vector3(0, 5f, eye), new Vector3(4f, 5f, eye), damage: 25f, penetration: 5f);
            RunAndReadEvents();
            Assert.NotEqual(0u, _world.GetComponent<BallisticProjectile>(side).StoppedTick);        // ④ into the earth beside the pit
            Assert.InRange(_world.GetComponent<SimTransform>(side).Position.X, 3.0f, 3.5f);
        }
    }
}
