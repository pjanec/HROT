using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Controllers;
using CarKinem.Core;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Physics.Components;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>⭐⭐ <c>CE-16047</c> (docs/designs/motion-models/DESIGN_Motion_Domains.md §5n) — a person on foot goes round a vehicle that stands.</summary>
    public class StandingHullTests
    {
        private const float L = 7f, W = 3f, Dt = 1f / 30f;
        private readonly EntityRepository _w = new();
        private readonly TrajectoryPoolManager _paths = new();
        private readonly SpatialHashSystem _grid = new();
        private readonly CarKinematicsSystem _kin;

        public StandingHullTests()
        {
            _kin = new CarKinematicsSystem(_paths);
            _w.RegisterComponent<VehicleState>(); _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<VehicleParams>();
            _w.RegisterComponent<NavState>(); _w.RegisterComponent<SpatialGridData>(); _w.RegisterComponent<PhysicsCollider>(); _w.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _w.SetSingletonUnmanaged(new GlobalTime { DeltaTime = Dt, TimeScale = 1f });
        }

        private Entity Car(Vector2 at, float yaw = 0f, float speed = 0f)
        {
            var e = _w.CreateEntity();
            var fwd = new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0);
            _w.AddComponent(e, new SimTransform { Position = new Vector3(at, 0), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            _w.AddComponent(e, new SimVelocity { Linear = fwd * speed });
            _w.AddComponent(e, new VehicleState { Speed = speed });
            _w.AddComponent(e, new VehicleParams { Class = VehicleClass.PersonalCar, Length = L, Width = W, WheelBase = 2.7f, AvoidanceRadius = 2f, MaxSpeedFwd = 20f, MaxAccel = 3f, MaxDecel = 6f });
            _w.AddComponent(e, new PhysicsCollider { Radius = 3f });
            return e;
        }

        private Entity Man(params Vector2[] path)
        {
            var e = _w.CreateEntity();
            var d = Vector2.Normalize(path[1] - path[0]);
            _w.AddComponent(e, new SimTransform { Position = new Vector3(path[0], 0), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(d.Y, d.X)) });
            _w.SetAuthority<SimTransform>(e, true);
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new VehicleState());
            _w.AddComponent(e, new VehicleParams { Class = VehicleClass.Pedestrian, Length = 0.5f, Width = 0.5f, MaxSpeedFwd = 1.5f, MaxAccel = 3f, MaxDecel = 4f, AccelGain = 2f, MaxLatAccel = 3f, AvoidanceRadius = 0.5f,
                                                    LookaheadTimeMin = 0.5f, LookaheadTimeMax = 1f, WheelBase = 0.5f });
            var pts = Array.ConvertAll(path, p => new Vector3(p, 0));
            int id = _paths.RegisterTrajectory(pts, null, false, TrajectoryInterpolation.Linear);
            _w.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = id, TargetSpeed = 1.5f, FinalDestination = pts[^1], ArrivalRadius = 0.5f });
            return e;
        }

        /// <summary>Walks him; the deepest he was inside any of the hulls (m, 0 = never) and whether he got there.</summary>
        private (float Deepest, bool There) Walk(Entity man, Vector2 goal, float seconds, params Entity[] hulls)
        {
            float deepest = 0f;
            for (float t = 0f; t < seconds; t += Dt)
            {
                _grid.Execute(_w, Dt); _kin.Execute(_w, Dt);
                var p = At(man);
                foreach (var h in hulls)
                {
                    var q = _w.GetComponentRO<SimTransform>(h);
                    var l = Vector3.Transform(new Vector3(p, 0) - q.Position.AsVector3, Quaternion.Conjugate(q.Rotation));
                    deepest = MathF.Max(deepest, MathF.Min(L / 2 - MathF.Abs(l.X), W / 2 - MathF.Abs(l.Y)));
                }
                if (Vector2.Distance(p, goal) < 0.7f) return (deepest, true);
            }
            return (deepest, false);
        }

        private Vector2 At(Entity e) { var p = _w.GetComponentRO<SimTransform>(e).Position; return new Vector2(p.X, p.Y); }

        /// <summary>★ Straight through it, along it, at a slant, bent inside it: never through the hull, and he gets there. 🔴 Red-proof: <c>RoundStanding</c> false ⇒ every row red.</summary>
        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(0f, 0.9f)]
        [InlineData(1.5708f, 0f)]
        [InlineData(1.5708f, -2f)]
        [InlineData(0.6f, 0.5f)]
        [InlineData(2.4f, -0.5f)]
        public void CE16047_HeGoesRoundAStandingVehicle_AndGetsThere(float yaw, float aside)
        {
            var car = Car(new Vector2(60, 50), yaw);
            var goal = new Vector2(75, 50 + aside);
            var (deep, there) = Walk(Man(new Vector2(45, 50 + aside), goal), goal, 60f, car);
            Assert.True(there, "he never got there");
            Assert.True(deep < 0.05f, $"{deep:0.00} m inside the hull");
        }

        /// <summary>★ A path with a corner INSIDE the hull.</summary>
        [Fact]
        public void CE16047_APathThatBendsInsideTheHull_IsWalkedRoundIt()
        {
            var car = Car(new Vector2(60, 50));
            var goal = new Vector2(61, 62);
            var (deep, there) = Walk(Man(new Vector2(45, 50), new Vector2(60.5f, 50.3f), goal), goal, 60f, car);
            Assert.True(there); Assert.True(deep < 0.05f, $"{deep:0.00} m inside");
        }

        /// <summary>⭐⭐ <c>CE-13470</c> (lc-showcase-traffic-accident: bearers with a dying man stood 200 s where two crashed cars touch) — cars bumper to bumper are ONE obstacle: he goes round the lot by the shortest way, wherever
        /// his path meets them. 🔴 Red-proof: each car by itself ⇒ he turns back and forth where they touch.</summary>
        [Theory]
        [InlineData(4.5f, 1f, 2)]
        [InlineData(2.5f, 6f, 2)]
        [InlineData(3.6f, 3.5f, 2)]
        [InlineData(10f, 4f, 3)]
        public void CE13470_CarsBumperToBumper_AreGoneRoundAsOne(float fromX, float toX, int cars)
        {
            var hulls = new Entity[cars];
            for (int i = 0; i < cars; i++) hulls[i] = Car(new Vector2(i * 7.1f, i == 1 ? 0.6f : 0f));
            Vector2 goal = new(toX, 6f);
            var man = Man(new Vector2(fromX, -5f), goal);
            var (deepest, there) = Walk(man, goal, 60f, hulls);
            Assert.True(there, $"he never got there: {At(man)}");
            Assert.True(deepest < 0.05f, $"{deepest:0.00} m inside a car");
        }

        /// <summary>★ A row of cars parked nose to tail, 1.2 m between them: round or between, never through one.</summary>
        [Fact]
        public void CE16047_ARowOfParkedCars_IsNotWalkedThrough()
        {
            var a = Car(new Vector2(60, 50), MathF.PI / 2); var b = Car(new Vector2(60, 50 + L + 1.2f), MathF.PI / 2); var c = Car(new Vector2(60, 50 - L - 1.2f), MathF.PI / 2);
            var goal = new Vector2(75, 51);
            var (deep, there) = Walk(Man(new Vector2(45, 51), goal), goal, 60f, a, b, c);
            Assert.True(there); Assert.True(deep < 0.05f, $"{deep:0.00} m inside");
        }

        /// <summary>★ His goal right beside the hull (a door, cover behind it) is reached; one INSIDE it is walked to as before.</summary>
        [Fact]
        public void CE16047_AGoalBesideTheHull_IsReached_AndOneInsideItIsWalkedTo()
        {
            var car = Car(new Vector2(60, 50));
            var beside = new Vector2(60, 50 + W / 2 + 0.4f);
            var man = Man(new Vector2(60, 40), beside);
            var (deep, there) = Walk(man, beside, 60f, car);
            Assert.True(there); Assert.True(deep < 0.05f, $"{deep:0.00} m inside");
            _w.DestroyEntity(man);
            var inside = new Vector2(60, 50);
            Span<Vector2> path = stackalloc Vector2[] { new(60, 46), inside };
            Assert.False(HullRound.Steer(Standing(), path[0], 0f, path, new Side(_ => true), out _));
        }

        private readonly struct Side : HullRound.IGround
        {
            private readonly Func<Vector2, bool> _ok;
            public Side(Func<Vector2, bool> ok) => _ok = ok;
            public bool Walkable(Vector2 at) => _ok(at);
        }

        private ReadOnlySpan<VesselBox> Standing() { var t = new VesselBoxes(); t.FillStanding(_w, 0.6f); return t.Boxes; }

        /// <summary>★ A wall on the near side: he takes the far one. Walls on both: as before. ⛔ A moving vehicle, one with a deck, one on another level: not his to go round.</summary>
        [Fact]
        public void CE16047_AClosedSideIsNotTaken_AndOnlyAPlainStandingHullCounts()
        {
            var car = Car(new Vector2(60, 50));
            Span<Vector2> path = stackalloc Vector2[] { new(52, 50.5f), new(70, 50.5f) };
            Assert.True(HullRound.Steer(Standing(), path[0], 0f, path, new Side(_ => true), out var to)); Assert.True(to.Y > 50f);             // ★ the nearer side
            Assert.True(HullRound.Steer(Standing(), path[0], 0f, path, new Side(p => p.Y < 50f), out to)); Assert.True(to.Y < 50f);            // ★ closed there: the other
            Span<Vector2> across = stackalloc Vector2[] { new(62, 45), new(62, 56) };                                                             // the car's side is ahead, its front end is nearer
            Assert.True(HullRound.Steer(Standing(), across[0], 0f, across, new Side(_ => true), out to)); Assert.True(to.X > 62f);
            Assert.True(HullRound.Steer(Standing(), across[0], 0f, across, new Side(p => p.X < 63.5f || MathF.Abs(p.Y - 50f) > 0.5f), out to)); Assert.True(to.X < 60f);   // ★ a wall built up to that end
            Assert.False(HullRound.Steer(Standing(), path[0], 0f, path, new Side(_ => false), out _));                                         // ★ no way: as before
            Assert.False(HullRound.Steer(Standing(), path[0], 4f, path, new Side(_ => true), out _));                                          // ★ a bridge over it
            _w.GetComponentRW<VehicleState>(car).Speed = 3f;
            Assert.Equal(0, Standing().Length);                                                                                                // ★ it drives
            _w.GetComponentRW<VehicleState>(car).Speed = 0f;
            Assert.Equal(1, Standing().Length);
            _w.AddComponent(car, new Fdp.Toolkit.Terrain.FramedBuilding());
            Assert.Equal(0, Standing().Length);                                                                                                // ★ men walk in it
        }

        /// <summary>★ 0 B over a steady frame: 60 walkers among 40 standing vehicles (R-2084).</summary>
        [Fact]
        public void CE16047_NoAllocation_WithACrowdAmongParkedCars()
        {
            for (int i = 0; i < 40; i++) Car(new Vector2(20 + 12 * (i % 10), 20 + 9 * (i / 10)), 0.3f * i);
            var boxes = Standing().ToArray();
            var table = new VesselBoxes();
            table.FillStanding(_w, 0.6f);
            Span<Vector2> path = stackalloc Vector2[2];
            var open = new AlwaysOpen();
            long before = 0;
            int turned = 0;
            for (int round = 0; round < 3; round++)
            {
                before = GC.GetAllocatedBytesForCurrentThread();
                table.FillStanding(_w, 0.6f);
                for (int m = 0; m < 60; m++)
                {
                    path[0] = new Vector2(10 + 2 * m, 15 + m % 30); path[1] = path[0] + new Vector2(25, 6);
                    if (HullRound.Steer(table.Boxes, path[0], 0f, path, in open, out _)) turned++;
                }
                before = GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Assert.True(turned > 0);
            Assert.Equal(0, before);
        }

        private readonly struct AlwaysOpen : HullRound.IGround { public bool Walkable(Vector2 at) => true; }
    }
}
