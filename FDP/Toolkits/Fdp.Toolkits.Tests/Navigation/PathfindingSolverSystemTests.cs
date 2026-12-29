using System;
using System.Numerics;
using CarKinem.Road;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.BTreeNodes;
using Fdp.Toolkit.Navigation.Modules;
using Fdp.Toolkit.Navigation.Systems;
using Moq;
using Fdp.ModuleHost.Abstractions;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests
{
    /// <summary>
    /// Unit tests for <see cref="PathfindingSolverSystem"/> and
    /// <see cref="NavigationSolverModule"/> (MOD1-P6T7).
    /// Tests use the full event pipeline: publish PathfindingRequestEvent, swap, solve,
    /// playback, swap, materialize -- then check the ring buffer slot.
    /// </summary>
    public sealed class PathfindingSolverSystemTests : IDisposable
    {
        private readonly EntityRepository _world;

        public PathfindingSolverSystemTests()
        {
            _world = new EntityRepository();

            // Register the events consumed by the solver and materialization system.
            _world.RegisterEvent<PathfindingRequestEvent>();
            _world.RegisterEvent<PathfindingResultEvent>();

            var batch = new PathfindingBatchData
            {
                Results = new NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Allocator.Persistent),
            };
            _world.SetSingleton(batch);
        }

        public void Dispose()
        {
            if (!_world.HasSingleton<PathfindingBatchData>()) return;
            ref var b = ref _world.GetSingleton<PathfindingBatchData>();
            if (b.Results.IsCreated) b.Results.Dispose();
        }

        // ── Helpers ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Runs the full event pipeline: swap (requests now readable) -> solve -> playback
        /// -> swap (results now readable) -> materialize.
        /// Returns the ring buffer result for <paramref name="requestId"/>.
        /// </summary>
        private PathResult RunSolverPipeline(PathfindingSolverSystem solver, long requestId, float dt = 0f)
        {
            var view = (ISimulationView)_world;
            _world.Bus.SwapBuffers();
            solver.Execute(view, dt);
            var ecb = (EntityCommandBuffer)view.GetCommandBuffer();
            ecb.Playback(_world);
            _world.Bus.SwapBuffers();
            new PathfindingResultMaterializationSystem().Execute(view, dt);

            int slot = (int)((uint)requestId % (uint)PathfindingBatchData.DefaultCapacity);
            return _world.GetSingleton<PathfindingBatchData>().Results[slot];
        }

        // ── CE-3620 (E2): a path inside a moving building ──────────────────────────

        private static Fdp.Toolkit.Terrain.TerrainWorld FrameTerrain()
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "e2", assets);
        }

        private Entity FrameOn(Fdp.Toolkit.Terrain.TerrainWorld t, Vector3 at, float yawDeg)
        {
            _world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _world.SetSingletonManaged(t);
            var f = _world.CreateEntity();
            _world.AddComponent(f, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("house-2f") });
            _world.AddComponent(f, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawDeg * MathF.PI / 180f) });
            return f;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3620</c> (E2 ①; design §7.4b) — a request whose start (the ground floor) and end (the upper floor) are both inside a MOVING building — `house-2f`
        /// carried as a frame, turned 30° — is planned on the TEMPLATE's navmesh (baked once), up its stairs: reachable, a frame path in the pool, its world points
        /// inside the building's turned box, climbing to the upper floor. 🔴 Red-proofs: the frame routing dropped ⇒ no world navmesh, unreachable; the frame path
        /// registered as a world one ⇒ not a frame trajectory.
        /// </summary>
        [Fact]
        public void CE3620_APathBetweenTheDecksOfAMovingBuilding_IsPlannedOnItsTemplateMesh()
        {
            var t = FrameTerrain();
            var at = new Vector3(200f, 100f, 0f);
            var frame = FrameOn(t, at, 30f);
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 30f * MathF.PI / 180f);
            Vector3 W(Vector3 local) => at + Vector3.Transform(local, q);
            var pool = new TrajectoryPoolManager();
            var meshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes();
            var solver = new PathfindingSolverSystem(default, pool) { FrameNavmeshes = meshes };
            long id = PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: W(new Vector3(2f, 2f, 0.3f)), to: W(new Vector3(2f, 6f, 3.3f)),
                navLayerMask: (int)((uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier));   // a man
            var r = RunSolverPipeline(solver, id);
            Assert.True(r.IsReachable, "a path between the decks of the moving building");
            Assert.Equal(1, meshes.Bakes);
            Assert.True(pool.IsFrameTrajectory(r.RouteHandle, out var on) && on == frame);
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var traj));
            Assert.True(traj.Waypoints.Length > 2, "up the stairs, not a straight line");
            float top = float.MinValue;
            for (int i = 0; i < traj.Waypoints.Length; i++)
            {
                var local = Vector3.Transform(traj.Waypoints[i].Position - at, Quaternion.Conjugate(q));
                Assert.InRange(local.X, -0.6f, 10.6f); Assert.InRange(local.Y, -0.6f, 8.6f);   // inside the turned house (10 x 8 m)
                top = MathF.Max(top, traj.Waypoints[i].Position.Z);
            }
            Assert.True(top > 2.5f, $"the path reaches the upper floor (top {top:0.00})");
            pool.Dispose();
        }

        // ── CE-5074 (R-5087): leaving a moving building for a goal outside it ──────────────────────────

        private (Fdp.Toolkit.Terrain.TerrainWorld World, Fdp.Toolkit.Terrain.FramePieces House, INavmeshProvider Nav) LeaveFrameSetup(Vector3 at, Vector3? velocity)
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            var t = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[160,60,250,150],"groundZ":0},"features":[]}""", "e4", assets);
            var frame = FrameOn(t, at, 0f);
            if (velocity is { } v)
            {
                _world.RegisterComponent<SimVelocity>();
                _world.AddComponent(frame, new SimVelocity { Linear = v });
            }
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Infantry }.Build(t)!;
            return (t, Fdp.Toolkit.Terrain.FramePieces.Of(assets, "house-2f"), nav);
        }

        private PathResult LeaveFrame(Vector3 at, Vector3? velocity, Vector3 goalLocal, out TrajectoryPoolManager pool, out Fdp.Toolkit.Terrain.FramePieces house)
        {
            var (_, h, nav) = LeaveFrameSetup(at, velocity);
            house = h;
            pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), pool, nav) { FrameNavmeshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes() };
            long id = PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: at + new Vector3(2f, 2f, 0.3f), to: at + goalLocal,
                navLayerMask: (int)((uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier));   // a man on the ground floor
            return RunSolverPipeline(solver, id);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5074</c> (R-5087; design §7.6c) — a man on the ground floor of a STOPPED moving building (`house-2f` carried as a frame) sent to a goal 12 m outside it
        /// beyond its shut FRONT door: one WORLD path that leaves by the OPEN back door — every leg that crosses the house's outline crosses it within a doorway of an open
        /// door. 🔴 Red-proof: the exit step dropped ⇒ the world plans straight through the walls (a crossing far from any open door).
        /// </summary>
        [Fact]
        public void CE5074_AManInAStoppedMovingBuilding_LeavesByAnOpenDoor_ForAGoalOutside()
        {
            var at = new Vector3(200f, 100f, 0f);
            var r = LeaveFrame(at, null, new Vector3(5f, -12f, 0f), out var pool, out var house);
            Assert.True(r.IsReachable, "a way out of the stopped building");
            Assert.False(pool.IsFrameTrajectory(r.RouteHandle, out _), "a world path: the frame is still, its leg posed once");
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var traj));
            var doors = house.Local.Doors; int crossings = 0;
            for (int i = 0; i + 1 < traj.Waypoints.Length; i++)
            {
                var a = traj.Waypoints[i].Position - at; var b = traj.Waypoints[i + 1].Position - at;
                for (int k = 0; k <= 50; k++)
                {
                    var p = Vector3.Lerp(a, b, k / 50f); var q = Vector3.Lerp(a, b, (k + 1) / 50f);
                    if (Inside(p) == Inside(q) || k == 50) continue;
                    crossings++;
                    float near = float.MaxValue;
                    for (int d = 0; d < doors.Count; d++)
                        if (doors[d].Initial == Fdp.Toolkit.Terrain.TerrainDoorState.Open)
                            near = MathF.Min(near, Vector2.Distance(doors[d].Center, new Vector2(p.X, p.Y)));
                    Assert.True(near < 1.2f, $"leg {i} crosses the house's wall {near:0.00} m from the nearest OPEN door");
                }
            }
            Assert.True(crossings >= 1, "the path leaves the house");
            pool.Dispose();

            bool Inside(Vector3 l) => l.X > house.Min.X + 0.05f && l.X < house.Max.X - 0.05f && l.Y > house.Min.Y + 0.05f && l.Y < house.Max.Y - 0.05f;
        }

        /// <summary>⭐ <c>CE-5074</c> (R-5087) — the same building MOVING (2 m/s): no way out is planned — unreachable, the man stays aboard.
        /// 🔴 Red-proof: the stopped test dropped ⇒ reachable.</summary>
        [Fact]
        public void CE5074_AManInAMovingBuilding_DoesNotLeaveIt()
        {
            var at = new Vector3(200f, 100f, 0f);
            var r = LeaveFrame(at, new Vector3(2f, 0f, 0f), new Vector3(5f, -12f, 0f), out var pool, out _);
            Assert.False(r.IsReachable, "no leaving a moving building");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16000</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e B) — a goal IN A VEHICLE's frame: ① <c>NavigationDestination</c> puts it at the vehicle's pose NOW (it moved 8 m and turned
        /// 90° since the order); ② the request carries both ends LOCAL, so a path planned after the vehicle moved on is still planned inside it and is a frame path; ③ an end outside the template's box
        /// (one step out of a door) is one straight leg, not "unreachable". 🔴 Red-proof: the request built from the world points ⇒ ② no frame path.
        /// </summary>
        [Fact]
        public void CE16000_AGoalInAVehiclesFrame_IsPlannedInItsFrame_WhereverTheVehicleHasGotTo()
        {
            var t = FrameTerrain();
            var at = new Vector3(200f, 100f, 0f);
            var frame = FrameOn(t, at, 30f);
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) _world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            if (_world.HasComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>(frame)) _world.SetComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
            else _world.AddComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4242 });
            var man = _world.CreateEntity();
            var q0 = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 30f * MathF.PI / 180f);
            var start = new Vector3(2f, 2f, 0.3f); var goal = new Vector3(2f, 6f, 3.3f);
            var from = at + Vector3.Transform(start, q0);
            var intent = new NavigationIntent { Mode = NavigationMode.PathToPoint, RouteEntityId = 4242, FinalDestination = goal, IntentId = 1, LayerMask = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier };
            var req = PathRequests.FromIntent(_world, man, in intent, from);
            Assert.Equal(4242, req.FrameId);
            Assert.True(Vector3.Distance(start, req.Start) < 1e-3f && Vector3.Distance(goal, req.End) < 1e-3f, $"both ends local: {req.Start} {req.End}");

            var moved = new Vector3(208f, 100f, 0f); var q1 = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 120f * MathF.PI / 180f);
            _world.SetComponent(frame, new SimTransform { Position = moved, Rotation = q1 });
            Assert.True(Vector3.Distance(moved + Vector3.Transform(goal, q1), NavigationDestination.Of(_world, man, in intent)) < 1e-3f, "the goal rides the vehicle");

            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool) { FrameNavmeshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes() };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            Assert.True(r.IsReachable && pool.IsFrameTrajectory(r.RouteHandle, out var on) && on == frame, "planned in the vehicle after it moved");
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var traj) && traj.Waypoints.Length > 2, "up its stairs");

            var step = req; step.RequestId = req.RequestId + 1; step.End = new Vector3(2f, -2f, 0f);
            _world.Bus.Publish(step);
            var o = RunSolverPipeline(solver, step.RequestId);
            Assert.True(o.IsReachable && pool.TryGetTrajectory(o.RouteHandle, out var leg) && leg.Waypoints.Length == 2, "one straight leg out");

            // ⭐ CE-5123 — a VEHICLE goes straight: the template's mesh is a man's (its stairs, its door widths). 🔴 Red-proof: the person test dropped ⇒ the way round
            var jeep = req; jeep.RequestId = req.RequestId + 2; jeep.NavLayerMask = (int)NavLayerMask.Vehicle;
            _world.Bus.Publish(jeep);
            var j = RunSolverPipeline(solver, jeep.RequestId);
            Assert.True(j.IsReachable && pool.TryGetTrajectory(j.RouteHandle, out var straight) && straight.Waypoints.Length == 2, "a vehicle on a deck: one straight leg");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5123</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5n) — A VEHICLE BOARDING ACROSS THE WASH: its straight leg from the beach into the craft's frame crosses a strip of sea, and is
        /// marked Water (the ground mover then lets it in, to its fording depth); a leg wholly aboard is not, nor a man's. 🔴 Red-proof: the mark dropped ⇒ the first row (the jeep stood at the water's edge).
        /// </summary>
        [Fact]
        public void CE5123_AVehiclesLegAboard_OverTheWash_IsMarkedWater()
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            var t = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-500,-500,500,500],\"groundZ\":0},\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0.2},"
                + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[150,85],[250,85],[250,95],[150,95],[150,85]]]}}]}", "wash", assets);
            var frame = FrameOn(t, new Vector3(200f, 100f, 0f), 0f);
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Replication.Components.NetworkIdentity>()) _world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            _world.AddComponent(frame, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 5123 });
            using var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool);
            byte First(long id, uint mask, Vector3 from)
            {
                _world.Bus.Publish(new PathfindingRequestEvent { RequestId = id, FrameId = 5123, Start = from, End = new Vector3(2f, 4f, 0.3f), NavLayerMask = (int)mask });
                var r = RunSolverPipeline(solver, id);
                Assert.True(r.IsReachable && pool.TryGetTrajectory(r.RouteHandle, out _));
                pool.TryGetTrajectory(r.RouteHandle, out var path);
                return path.Waypoints[0].Surface;
            }
            Assert.Equal((byte)SurfaceType.Water, First(1, (uint)NavLayerMask.Vehicle, new Vector3(2f, -20f, 0f)));
            Assert.NotEqual((byte)SurfaceType.Water, First(2, (uint)NavLayerMask.Vehicle, new Vector3(2f, 1f, 0.3f)));
            Assert.NotEqual((byte)SurfaceType.Water, First(3, (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier, new Vector3(2f, -20f, 0f)));
        }

        /// <summary>
        /// ⭐ <c>CE-3620</c> — frame paths are an OPT-IN of the template (`pathsAboard`): a man's request inside a template that does not opt in (`shed` carried as a frame)
        /// is NOT planned on its mesh — no frame path, no bake. ⭐ CE-3785: the rail uses `shed` (the LCM's well is to opt in once its jeep scenario is understood).
        /// 🔴 Red-proof: the opt-in check dropped ⇒ a frame path.
        /// </summary>
        [Fact]
        public void CE3620_ATemplateThatDoesNotOptIn_GetsNoPathsAboard()
        {
            var t = FrameTerrain();
            var at = new Vector3(-100f, 40f, 0f);
            _world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _world.SetSingletonManaged(t);
            var f = _world.CreateEntity();
            _world.AddComponent(f, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("shed") });
            _world.AddComponent(f, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            var pool = new TrajectoryPoolManager();
            var meshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes();
            var solver = new PathfindingSolverSystem(default, pool) { FrameNavmeshes = meshes };
            long id = PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: at + new Vector3(1f, 1f, 0.3f), to: at + new Vector3(2.5f, 2f, 0.3f),
                navLayerMask: (int)((uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier));
            var r = RunSolverPipeline(solver, id);
            Assert.False(r.IsReachable && pool.IsFrameTrajectory(r.RouteHandle, out _), "a template that does not opt in gets no frame path");
            Assert.Equal(0, meshes.Bakes);
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3785</c> (Buried_And_Moving §7.4b) — a goal a man cannot STAND on aboard is UNREACHABLE on a frame, as on the world's mesh: in `house-2f` carried as a frame (it opts
        /// in), a goal on its ground floor ⇒ a frame path; a goal 0.4 m OUTSIDE its wall (inside the frame box's margin) ⇒ not the frame's — never a frame path (the world plans it, as any other). 📐 Before, Detour snapped such a goal onto the
        /// nearest deck edge and the walker's last leg went on to it — with the LCM opted in, a trooper under fire stepped over its open bow into the sea (nv-well-firefight R2, 90 s).
        /// ⏳ the LCM itself opts in once its jeep scenario is understood. 🔴 Red-proof: the stand-on check dropped ⇒ a frame path to the outside goal.
        /// </summary>
        [Fact]
        public void CE3785_AGoalNobodyCanStandOnAboard_IsNotTheFramesToPlan()
        {
            var t = FrameTerrain();
            var at = new Vector3(-100f, 40f, 0f);
            var frame = FrameOn(t, at, 0f);
            var pool = new TrajectoryPoolManager();
            var meshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes();
            var solver = new PathfindingSolverSystem(default, pool) { FrameNavmeshes = meshes };
            int mask = (int)((uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier);
            var inside = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: at + new Vector3(2f, 2f, 0.3f), to: at + new Vector3(4f, 3f, 0.3f), navLayerMask: mask));
            Assert.True(inside.IsReachable && pool.IsFrameTrajectory(inside.RouteHandle, out var on) && on == frame, "a goal on its floor: a frame path");
            var outside = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, entityIndex: 2, from: at + new Vector3(2f, 2f, 0.3f), to: at + new Vector3(2f, -0.4f, 0.3f), navLayerMask: mask));
            Assert.False(outside.IsReachable && pool.IsFrameTrajectory(outside.RouteHandle, out _), "0.4 m outside its wall is not aboard: never a frame path (the world plans it)");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3620</c> (E2 ②, the pool half) — a frame path follows its building: after the frame TURNS 90° (and moves), <c>PoseFrameTrajectories</c> puts every
        /// world waypoint at the new pose of its frame-local point, and the XY arc length a walker's progress is measured on is unchanged. 🔴 Red-proof: the re-pose
        /// skipped ⇒ the points stay where the frame was.
        /// </summary>
        [Fact]
        public void CE3620_AFramePath_IsReposedWithItsBuilding_AndKeepsItsLength()
        {
            var t = FrameTerrain();
            var frame = FrameOn(t, new Vector3(50f, 0f, 0f), 0f);
            var pool = new TrajectoryPoolManager();
            var local = new[] { new Vector3(1f, 1f, 0.3f), new Vector3(6f, 1f, 0.3f), new Vector3(6f, 5f, 0.3f) };
            var frames = Fdp.Toolkit.Terrain.DoorStates.Of(_world, t).Frames!;
            pool.RegisterFrameTrajectory(local, 7, frame, in frames[0]);
            Assert.True(pool.TryGetTrajectory(7, out var before));
            float length = before.TotalLength;
            _world.Tick();
            var to = new Vector3(80f, 20f, 0f); var q = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);
            _world.SetComponent(frame, new SimTransform { Position = to, Rotation = q });
            pool.PoseFrameTrajectories(Fdp.Toolkit.Terrain.DoorStates.Of(_world, t).Frames);
            Assert.True(pool.TryGetTrajectory(7, out var after));
            for (int i = 0; i < local.Length; i++)
                Assert.True(Vector3.Distance(after.Waypoints[i].Position, to + Vector3.Transform(local[i], q)) < 1e-3f, $"waypoint {i} rides the building");
            Assert.Equal(length, after.Waypoints[local.Length - 1].CumulativeDistance, 3);
            pool.Dispose();
        }

        // ── Test 1: route found ───────────────────────────────────────────────────

        [Fact]
        public void PathfindingSolverSystem_WritesRouteHandle()
        {
            // Arrange -- two-node road network: node 0 at origin, node 1 at (100,0).
            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);

            var pool      = new TrajectoryPoolManager();
            long requestId = PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));
            var system    = new PathfindingSolverSystem(roadNet, pool);

            // Act
            var r = RunSolverPipeline(system, requestId);

            // Assert
            Assert.True(r.IsReachable);
            Assert.True(r.RouteHandle >= 0);

            // Cleanup
            roadNet.Dispose();
            pool.Dispose();
        }

        // ── CE-2059: a road route ends at the requested point ──────────────────────

        /// <summary>
        /// ⭐ <c>CE-2059</c> — a road route ENDS AT THE REQUESTED POINT: the nodes, then a connector to <c>req.End</c>.
        /// 🔴 Red before: the trajectory ended at the road node nearest the destination, and the vehicle reported
        /// <c>Arrived</c> there (measured live 14.8 m out on a 5 m arrival radius). A destination ON the last node adds no
        /// zero-length segment. ⭐ CE-3128 D4 — the road leg is now sampled along the segment's curve, so the waypoint COUNT is no
        /// longer the node count; the claim is unchanged: the route ends at the requested point, at the right length, with no
        /// zero-length segment anywhere.
        /// </summary>
        [Theory]
        [InlineData(100f, 14f, 114f)]   // 14 m off the last node: a connector is appended
        [InlineData(100f,  0f, 100f)]   // on the last node: none
        public void CE2059_ARoadRoute_EndsAtTheRequestedPoint(float endX, float endY, float expectedLength)
        {
            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);
            var pool    = new TrajectoryPoolManager();

            long requestId = PathfindingBatchHelper.RequestPath(_world, entityIndex: 1, from: Vector3.Zero, to: new Vector3(endX, endY, 0f));
            var r = RunSolverPipeline(new PathfindingSolverSystem(roadNet, pool), requestId);

            Assert.True(r.IsReachable);
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var traj));
            Assert.True(traj.Waypoints.Length >= 2);
            for (int i = 1; i < traj.Waypoints.Length; i++)
                Assert.True(Vector3.Distance(traj.Waypoints[i - 1].Position, traj.Waypoints[i].Position) > 0.05f,
                    $"zero-length segment at waypoint {i}");
            var last = traj.Waypoints[traj.Waypoints.Length - 1].Position;
            Assert.Equal(endX, last.X, 3);
            Assert.Equal(endY, last.Y, 3);
            Assert.Equal(expectedLength, traj.TotalLength, 1);

            roadNet.Dispose();
            pool.Dispose();
        }

        // ── ⭐ CE-4391 S-3 (P3-e) — nobody standing inside a collapsed building is given a path ───────────────────

        /// <summary>
        /// A request that started INSIDE a collapsed building's footprint (its man is a casualty; the request was still in flight when the building fell) is answered unreachable at once — no
        /// throw, no path — while one from outside the footprint is planned as before. 🔴 Red-proof: drop the <c>InsideCollapsed</c> test in <c>SolveGround</c> ⇒ the inside request is planned.
        /// </summary>
        [Fact]
        public void P3e_ARequestFromInsideACollapsedBuilding_IsAnsweredUnreachable_OneFromOutsideIsPlanned()
        {
            var terrain = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{ \"type\": \"FeatureCollection\", \"features\": [ { \"type\": \"Feature\", \"properties\": { \"kind\": \"building\", \"label\": \"H\", \"building\": { \"footprint\": [[0,0],[10,0],[10,8],[0,8]], "
                + "\"storeys\": [ { \"height\": 3, \"walls\": [ { \"from\": [0,0], \"to\": [10,0] }, { \"from\": [10,0], \"to\": [10,8] }, { \"from\": [10,8], \"to\": [0,8] }, { \"from\": [0,8], \"to\": [0,0] } ] } ] } }, "
                + "\"geometry\": { \"type\": \"Point\", \"coordinates\": [20, 20] } } ] }", "range");
            _world.RegisterComponent<Fdp.Toolkit.Terrain.BuildingDamage>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _world.SetSingletonManaged(terrain);
            var damage = _world.CreateEntity();
            _world.AddComponent(damage, new Fdp.Toolkit.Terrain.BuildingDamage { Building = 0, Collapsed = 1 });
            _world.SetManagedComponent(damage, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = "range/H" });

            Assert.Equal(1, Fdp.Toolkit.Terrain.DoorStates.Of(_world)?.Damage?.CollapsedCount);
            var pool = new TrajectoryPoolManager();
            var navmesh = new SwitchableNavmeshProvider();   // before any bake: straight lines, everywhere walkable — a planned path is reachable
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), pool, navmesh);
            bool Reachable(int entityIndex, Vector3 from)
            {
                long id = PathfindingBatchHelper.RequestPath(_world, entityIndex, from, to: new Vector3(40f, 40f, 0f));
                return RunSolverPipeline(solver, id).IsReachable;   // one request a run: the ring slot is the request's low bits
            }
            Assert.False(Reachable(7, new Vector3(25f, 24f, 0.5f)));
            Assert.True(Reachable(8, new Vector3(25f, 10f, 0f)));
        }

        /// <summary>⭐ CE-3736 — a mesh walkable everywhere but the water (y below 20): its nearest walkable point to a point in the water is the bank (y 20).</summary>
        private sealed class ShoreNavmesh : INavmeshProvider
        {
            private readonly SwitchableNavmeshProvider _inner = new();
            public bool IsWalkable(Vector3 p, uint m = 0xFFFFFFFF) => p.Y >= 20f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 s, uint m = 0xFFFFFFFF) { s = p.Y >= 20f ? p : new Vector3(p.X, 20f, 0f); return true; }
            public bool ProjectNear(Vector3 p, float r, out Vector3 s, uint m = 0xFFFFFFFF) { s = new Vector3(p.X, MathF.Max(p.Y, 20f), 0f); return p.Y >= 20f - r; }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> o, uint m = 0xFFFFFFFF) => _inner.SampleNavmeshPoints(c, r, o, m);
            public bool PathExists(Vector3 a, Vector3 b, uint m = 0xFFFFFFFF) => a.Y >= 20f && b.Y >= 20f;
            public float PathCost(Vector3 a, Vector3 b, uint m = 0xFFFFFFFF) => PathExists(a, b, m) ? Vector3.Distance(a, b) : float.PositiveInfinity;
            public uint QueryVersion() => 1;
            public int PlanPath(Vector3 a, Vector3 b, Span<NavWaypoint> w, uint m = 0xFFFFFFFF) => PathExists(a, b, m) ? _inner.PlanPath(a, b, w, m) : 0;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3736</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d BW-3) — A MAN'S PATH MAY BEGIN OR END IN THE WATER: from the sea (y 5) to land (y 40) it is
        /// reachable, starts at the man in the water and runs to the BANK (y 20) first; from land to a point in the water it ends there, through the bank; a VEHICLE's
        /// request from the water is not spliced (no bank leg — the mesh rules it). 🔴 Red-proof: the splice dropped ⇒ the infantry request is unreachable.
        /// ⭐ CE-3743 — the requests carry the MASK production gives (no hand-set MobilityProfile — 📐 nothing writes it, so the old gate never fired live).
        /// </summary>
        [Fact]
        public void CE3736_AMansPath_MayBeginOrEndInTheWater_ThroughTheNearestBank()
        {
            // ⭐ CE-3743 — a person's request as production builds it: the mask NavLayerSelection.For gives a Pedestrian (Infantry + the person mark), no MobilityProfile
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,20],[-40,20],[-40,-40]]]}}]}""", "sea"));
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), pool, new ShoreNavmesh());
            Vector3[] Points(PathResult r)
            {
                Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
                var pts = new Vector3[t.Waypoints.Length];
                for (int i = 0; i < pts.Length; i++) pts[i] = t.Waypoints[i].Position;
                return pts;
            }

            var outOf = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, 11, new Vector3(0f, 5f, 2f), new Vector3(0f, 40f, 0f), navLayerMask: Person));
            Assert.True(outOf.IsReachable);
            var a = Points(outOf);
            Assert.Equal(5f, a[0].Y, 3);                     // from the man in the water
            Assert.Equal(20f, a[1].Y, 3);                    // straight to the bank
            Assert.Equal(40f, a[^1].Y, 3);

            var into = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, 12, new Vector3(0f, 40f, 0f), new Vector3(0f, 5f, 2f), navLayerMask: Person));
            Assert.True(into.IsReachable);
            var b = Points(into);
            Assert.Equal(5f, b[^1].Y, 3);                    // ends in the water (ordered to swim / to a boat)
            Assert.Equal(20f, b[^2].Y, 3);                   // through the bank

            var car = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, 13, new Vector3(0f, 5f, 2f), new Vector3(0f, 40f, 0f), navLayerMask: (int)NavLayerMask.Vehicle));
            Assert.False(car.IsReachable);                   // a vehicle does not swim

            // ⭐ CE-3753 (Vehicles_With_Decks H-12) — a vehicle standing on a DECK over the water (above it: a jeep in a landing craft's well) drives the same two legs
            var jeep = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, 14, new Vector3(0f, 5f, 2.3f), new Vector3(0f, 40f, 0f), navLayerMask: (int)NavLayerMask.Vehicle));
            Assert.True(jeep.IsReachable);
            var c = Points(jeep);
            Assert.Equal(5f, c[0].Y, 3);                     // from the deck
            Assert.Equal(20f, c[1].Y, 3);                    // to the bank
            var carInto = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, 15, new Vector3(0f, 40f, 0f), new Vector3(0f, 5f, 2.3f), navLayerMask: (int)NavLayerMask.Vehicle));
            Assert.False(carInto.IsReachable);               // it never drives INTO the water
        }

        // ── ⭐⭐ CE-3824 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3 / R4, §9 T2, §5 S-1) ─────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5a) — THE SOLVER LETS A VEHICLE'S ORDER THROUGH: a truck of band 5 ORDERED to ford (<c>MaySwim</c> 1) crosses a
        /// 0.75 m ford that spans the whole way; the same truck unordered, and a vehicle with no band ordered, find no way. 🔴 Red-proof: <c>planMask</c> person-only (as before) ⇒ the ordered truck
        /// is unreachable — its order never reached the filter.
        /// </summary>
        [Theory]
        [InlineData(5, 1, true)]
        [InlineData(5, 0, false)]
        [InlineData(0, 1, false)]
        public void CE3842_AVehiclesFordOrder_ReachesItsFilter(int band, byte maySwim, bool reachable)
        {
            var nav = Fdp.Toolkits.Tests.Navigation.Recast.VehicleWaterFilterTests.Stripe(Fdp.Toolkit.Navigation.WaterCrossing.Ford1Area + 2);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            int mask = (int)NavLayerMask.Vehicle | (int)NavLayerSelection.BandBits(band);
            var req = new PathfindingRequestEvent { RequestId = ((long)(70 + band + maySwim) << 32) | 1, Start = new Vector3(5f, 10f, 0f), End = new Vector3(55f, 10f, 0f), NavLayerMask = mask, MaySwim = maySwim };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            // ⚠ a vehicle that may not cross still "drives as near as it can" (CE-13007 VG-5: a partial corridor to the bank) — the claim is WHERE the path ends
            float endX = r.IsReachable && pool.TryGetTrajectory(r.RouteHandle, out var t) ? t.Waypoints[t.Waypoints.Length - 1].Position.X : float.NaN;
            Assert.Equal(reachable, r.IsReachable && endX > 54f);
            if (!reachable && r.IsReachable) Assert.True(endX < 31f, $"stopped at the ford's edge, not across it (x {endX:0.0})");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (R3, R4) — WHAT WAS ORDERED OPENS THE WATER: on a real mesh with the shore band's water (a 30 m river, its south end at y −120), a man's move across it that may
        /// NOT swim (a mission plan: <c>MaySwim</c> 0) goes round the river's end and never enters the water; the same move that MAY swim (a ford order) swims straight across — and its path is
        /// MARKED Water on the leg that enters it (the walker's entry rule reads the mark). 🔴 Red-proofs: the solver's water include dropped ⇒ the ford goes round; the filter's water test
        /// dropped ⇒ the mission plan swims; the marks dropped ⇒ no Water leg.
        /// </summary>
        [Fact]
        public void CE3824_AMissionPlanMove_GoesRound_AFordOrderSwims_ItsWaterLegMarked()
        {
            var (terrain, nav) = Fdp.Toolkits.Tests.Navigation.Recast.NavalLayerTests.River();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var water = Fdp.Toolkit.Terrain.TerrainWater.Of(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            (PathResult R, CustomTrajectory T) Ask(int id, byte maySwim)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = new Vector3(-40f, 0.5f, 0f), End = new Vector3(40f, 0.5f, 0f), NavLayerMask = Person, MaySwim = maySwim };
                _world.Bus.Publish(req);
                var r = RunSolverPipeline(solver, req.RequestId);
                Assert.True(r.IsReachable, $"MaySwim {maySwim}: unreachable");
                Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
                return (r, t);
            }
            string Dump(CustomTrajectory t) { var sb = new System.Text.StringBuilder(); for (int i = 0; i < t.Waypoints.Length; i++) sb.Append(System.FormattableString.Invariant($"({t.Waypoints[i].Position.X:0.0},{t.Waypoints[i].Position.Y:0.0},{t.Waypoints[i].Position.Z:0.00}) ")); return sb.ToString(); }
            float Deepest(Vector3 a, Vector3 b)
            {
                float d = 0f;
                for (int k = 0; k <= 200; k++) { var p = Vector3.Lerp(a, b, k / 200f); d = MathF.Max(d, water.DepthAt(terrain, new Vector2(p.X, p.Y))); }
                return d;
            }
            bool Wet(Vector3 a, Vector3 b) => Deepest(a, b) > 0f;

            var (plan, round) = Ask(41, 0);
            float south = float.MaxValue;
            for (int i = 0; i < round.Waypoints.Length; i++)
            {
                south = MathF.Min(south, round.Waypoints[i].Position.Y);
                // ⚠ measured: Recast's contour simplification (edgeMaxError 1.3 m) lets a corner of the land's polygons reach ~0.9 m over the river's edge, so a path round the river's end
                //   may graze its shallowest rim (≈ 0.08 m) — and is marked Water there (the walker passes it). ⛔ Never wading or swimming water: that is what "never enters the water" means.
                if (i + 1 < round.Waypoints.Length)
                    Assert.True(Deepest(round.Waypoints[i].Position, round.Waypoints[i + 1].Position) < Fdp.Toolkit.Terrain.Swim.WadeDepthM * 0.5f, $"the mission plan's leg {i} enters the water: {Dump(round)}");
            }
            Assert.True(south < -118f, $"it went round the river's end (south to y {south:0.0})");

            var (ford, across) = Ask(42, 1);
            Assert.True(ford.TotalDistanceMeters < 100f, $"the ford swims straight over ({ford.TotalDistanceMeters:0.0} m)");
            bool marked = false;
            for (int i = 0; i + 1 < across.Waypoints.Length; i++)
                if (Wet(across.Waypoints[i].Position, across.Waypoints[i + 1].Position))
                {
                    Assert.True(across.Waypoints[i].Surface == (byte)SurfaceType.Water, $"the ford's leg {i} is not marked Water: {Dump(across)}");
                    marked = true;
                }
            Assert.True(marked, "the ford's path enters the water — and says so");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3826</c> (R2, R7) — A SWIMMER ON THE BAND'S WATER IS PLANNED ON THE MESH: a man in the river (his request MAY swim — he is in it) sent to the top of its 1.65 m quay gets a path
        /// from where he swims, up the quay by a shore link (a waypoint marked OverSide) — ⛔ not the bank leg to the quay's foot, where the wall stopped him. 🔴 Red-proof: the on-band test
        /// dropped ⇒ spliced to the nearest bank, no shore link on the path.
        /// </summary>
        [Fact]
        public void CE3826_ASwimmerOnTheBand_IsPlannedOnTheMesh_UpTheQuayByAShoreLink()
        {
            var (terrain, nav) = Fdp.Toolkits.Tests.Navigation.Recast.NavalLayerTests.Quay();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            var req = new PathfindingRequestEvent { RequestId = (61L << 32) | 1, Start = new Vector3(8.5f, 0.5f, -0.15f), End = new Vector3(30.5f, 0.5f, 1.5f), NavLayerMask = Person, MaySwim = 1 };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            Assert.True(r.IsReachable);
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
            bool climb = false;
            for (int i = 0; i < t.Waypoints.Length; i++) climb |= t.Waypoints[i].Traversal == (byte)TraversalKind.OverSide;
            Assert.True(climb, "up the quay by a shore link");
            Assert.True(Vector2.Distance(new Vector2(t.Waypoints[^1].Position.X, t.Waypoints[^1].Position.Y), new Vector2(30.5f, 0.5f)) < 1f, "to the quay top");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3829</c> (S-3, R7 for the END) — A SWIMMER'S GOAL ON THE BAND'S WATER IS PLANNED ON THE MESH: a man in the river sent 60 m up it (a goal in the water — a ramp's lip, a ladder's
        /// foot) swims (and wades its shallow edge) there — ⛔ not to the nearest land (the islet in his way) and back. 🔴 Red-proof: the end's on-band test dropped ⇒ the end spliced to the islet,
        /// waypoints ashore (z 0.4).
        /// </summary>
        [Fact]
        public void CE3829_ASwimmersGoalOnTheBand_IsPlannedOnTheMesh_NeverByTheBank()
        {
            var (terrain, nav) = Fdp.Toolkits.Tests.Navigation.Recast.NavalLayerTests.River();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            var req = new PathfindingRequestEvent { RequestId = (62L << 32) | 1, Start = new Vector3(0.5f, 0.5f, -0.15f), End = new Vector3(0.5f, 60.5f, -0.15f), NavLayerMask = Person, MaySwim = 1 };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            Assert.True(r.IsReachable);
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
            float highest = float.MinValue;
            for (int i = 0; i < t.Waypoints.Length; i++) highest = MathF.Max(highest, t.Waypoints[i].Position.Z);
            Assert.True(highest < 0.2f, System.FormattableString.Invariant($"in the water all the way — never by the nearest land (the islet 0.3 m above the level) and back (highest waypoint z {highest:0.00})"));
            Assert.True(Vector2.Distance(new Vector2(t.Waypoints[^1].Position.X, t.Waypoints[^1].Position.Y), new Vector2(0.5f, 60.5f)) < 1f, "to his goal");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3831</c> (S-6, R7) — INSIDE THE SHORE BAND THE SPLICE IS GONE: in the river (all of it the band's water), a man in it whose move may NOT swim is no longer led to the bank —
        /// he finds no way (a man in the water may always swim, so this asks only what the splice used to do); the same move that may swim lands by the mesh. From land to a goal in the river, a
        /// move that may not swim — a kept man (<c>KeepAboard</c>) — finds NO path into the water (⛔ the end splice gave it one: to the bank, then the water leg); one that may swim does.
        /// The splice outside the band and for a jeep on a deck: <c>CE3736_*</c>. 🔴 Red-proofs: the start's band test dropped ⇒ spliced, reachable; the end's ⇒ the kept man's path into the water.
        /// </summary>
        [Fact]
        public void CE3831_InsideTheBand_TheSpliceIsGone_AMoveThatMayNotSwim_FindsNoWayIntoTheWater()
        {
            var (terrain, nav) = Fdp.Toolkits.Tests.Navigation.Recast.NavalLayerTests.River();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            PathResult Ask(int id, Vector3 from, Vector3 to, byte maySwim, byte keep = 0)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = from, End = to, NavLayerMask = Person, MaySwim = maySwim, KeepAboard = keep };
                _world.Bus.Publish(req);
                return RunSolverPipeline(solver, req.RequestId);
            }
            var inRiver = new Vector3(0.5f, 0.5f, -0.15f); var ashore = new Vector3(60.5f, 0.5f, 0f);
            Assert.False(Ask(71, inRiver, ashore, 0).IsReachable, "in the band's water, no bank leg any more");
            Assert.True(Ask(72, inRiver, ashore, 1).IsReachable, "… he lands by the mesh");
            Assert.False(Ask(73, ashore, inRiver, 0, keep: 1).IsReachable, "a kept man: no path into the water");
            Assert.False(Ask(75, ashore, inRiver, 0).IsReachable, "nor any move that may not swim (a mission plan)");
            var swim = Ask(74, ashore, inRiver, 1);
            Assert.True(swim.IsReachable, "one that may swim: into the water by the mesh");
            Assert.True(pool.TryGetTrajectory(swim.RouteHandle, out var t));
            Assert.True(Vector2.Distance(new Vector2(t.Waypoints[^1].Position.X, t.Waypoints[^1].Position.Y), new Vector2(0.5f, 0.5f)) < 1f, "to his goal in the water");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (§9 T2) — A MAN ON A DECK OVER THE WATER IS NEVER WALKED OVERBOARD: standing on a deck (0.5 m over the sea), kept aboard (nobody ordered the move), his move ashore
        /// is NOT planned through the bank — unreachable, he stays; a move he may make off the deck (ordered: <c>KeepAboard</c> 0) and a man IN the water (at the surface) still are.
        /// 🔴 Red-proof: the 2-D "in the water" test back ⇒ the kept man is spliced overboard.
        /// </summary>
        [Fact]
        public void CE3824_AManOnADeckOverTheWater_IsNeverWalkedOverboard()
        {
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,20],[-40,20],[-40,-40]]]}}]}""", "sea"));
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), pool, new ShoreNavmesh());
            PathResult Ask(int id, float z, byte keep)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = new Vector3(0f, 5f, z), End = new Vector3(0f, 40f, 0f), NavLayerMask = Person, KeepAboard = keep };
                _world.Bus.Publish(req);
                return RunSolverPipeline(solver, req.RequestId);
            }
            Assert.False(Ask(51, 2.5f, 1).IsReachable, "on a deck, kept aboard: never through the bank into the sea");
            Assert.True(Ask(52, 2.5f, 0).IsReachable, "on a deck, ordered off it: by the bank, as before");
            Assert.True(Ask(53, 2.0f, 1).IsReachable, "in the water (at its surface): he swims to the bank");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (R3) — MAY SWIM COMES FROM WHAT WAS ORDERED, NEVER FROM WHO ORDERED IT: the brain marks the intent for ③ a goal in the water and ① / ② a move carrying
        /// <see cref="NavLayerSelection.WaterModifier"/> (a ford order; an embark onto a vessel in the water — <see cref="Fdp.Toolkit.Behavior.Embarkation.BoardingWaterMask"/>), not for a
        /// superior's order to land; the modifier is not left on the intent's mask; ④ the request builder adds a man IN the water now (not one on a deck over it).
        /// 🔴 Red-proofs: <c>MaySwimOf</c> reading the origin ⇒ the superior's land move is marked; ④ dropped ⇒ the swimmer's request is not.
        /// </summary>
        [Fact]
        public void CE3824_MaySwim_ComesFromWhatWasOrdered_NeverWhoOrderedIt()
        {
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,20],[-40,20],[-40,-40]]]}}]}""", "sea"));
            if (!_world.IsComponentTypeRegistered<NavigationIntent>()) _world.RegisterComponent<NavigationIntent>();
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>()) _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
            if (!_world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _world.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!_world.IsComponentTypeRegistered<SimTransform>()) _world.RegisterComponent<SimTransform>();
            var man = _world.CreateEntity();
            _world.AddComponent(man, new NavigationIntent());
            _world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.BehaviorState { Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior });
            _world.AddComponent(man, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.Pedestrian });
            byte Marked(Vector3 to, uint mask = 0u)
            {
                Fdp.Toolkit.Navigation.Executors.MoveToExecutor.WriteIntent(_world, man, new MoveToParams { Destination = to, LayerMask = mask });
                Assert.Equal(0u, _world.GetComponent<NavigationIntent>(man).LayerMask & NavLayerSelection.WaterModifier);
                return _world.GetComponent<NavigationIntent>(man).MaySwim;
            }
            Assert.Equal((byte)0, Marked(new Vector3(0f, 40f, 0f)));                                    // a superior's move ashore: the bridge
            Assert.Equal((byte)1, Marked(new Vector3(0f, 5f, 0f)));                                     // ③ a goal in the water
            Assert.Equal((byte)1, Marked(new Vector3(0f, 40f, 0f), NavLayerSelection.WaterModifier));    // ① a ford order
            _world.SetComponent(man, new Fdp.Toolkit.Behavior.Components.BehaviorState { Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Sop });
            Assert.Equal((byte)1, Marked(new Vector3(0f, 5f, 0f)));                                     // ③ whoever gave it

            var dry = new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(0f, 40f, 0f), IntentId = 9 };
            Assert.Equal((byte)1, PathRequests.FromIntent(_world, man, in dry, new Vector3(0f, 5f, 2.0f)).MaySwim);    // ④ in the water now
            Assert.Equal((byte)0, PathRequests.FromIntent(_world, man, in dry, new Vector3(0f, 5f, 2.6f)).MaySwim);    // on a deck over it: not
            Assert.Equal((byte)0, PathRequests.FromIntent(_world, man, in dry, new Vector3(0f, 30f, 0f)).MaySwim);     // ashore

            // ② a boarding: a vessel in the water opens it, one on land does not
            var boat = _world.CreateEntity();
            _world.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 5f, 2f), Rotation = Quaternion.Identity });
            Assert.Equal(NavLayerSelection.WaterModifier, Fdp.Toolkit.Behavior.Embarkation.BoardingWaterMask(_world, boat));
            _world.SetComponent(boat, new SimTransform { Position = new Vector3(0f, 30f, 0f), Rotation = Quaternion.Identity });
            Assert.Equal(0u, Fdp.Toolkit.Behavior.Embarkation.BoardingWaterMask(_world, boat));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3848</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5 ③ ④) — A VEHICLE'S PERMISSION: ③ a goal IN the water opens it for a person and a floater only — a truck's goal
        /// in the river does not (a mis-placed goal never opens a ford), an amphibian's does; a ford order still does. ④ a truck ON THE BED of a water cell may plan through the water (it is already
        /// in); the same truck 1 m over the bed (a bridge, a deck) or on the bank may not. 🔴 Red-proofs: ③'s class gate dropped ⇒ the truck's wet goal is marked; ④'s vehicle arm dropped ⇒ the truck in
        /// the ford is not.
        /// </summary>
        [Fact]
        public void CE3848_AVehiclesPermission_AGoalInWaterIsNotAnOrder_ButBeingInItIs()
        {
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(global::CarKinem.Tests.Systems.VehicleFordingStepTests.River());
            if (!_world.IsComponentTypeRegistered<NavigationIntent>()) _world.RegisterComponent<NavigationIntent>();
            if (!_world.IsComponentTypeRegistered<global::CarKinem.Core.VehicleParams>()) _world.RegisterComponent<global::CarKinem.Core.VehicleParams>();
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) _world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            Entity Mover(global::CarKinem.Core.VehicleClass vc, Fdp.Toolkit.Tkb.Domain.LocomotionClass lc)
            {
                var e = _world.CreateEntity();
                _world.AddComponent(e, new NavigationIntent());
                _world.AddComponent(e, new global::CarKinem.Core.VehicleParams { Class = vc });
                _world.AddComponent(e, new Fdp.Toolkit.Motion.Locomotion { Class = lc, FordingDepthM = 1.2f });
                return e;
            }
            var truck = Mover(global::CarKinem.Core.VehicleClass.Truck, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled);
            var amphibian = Mover(global::CarKinem.Core.VehicleClass.Truck, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious);
            var man = Mover(global::CarKinem.Core.VehicleClass.Pedestrian, Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian);
            byte Marked(Entity who, Vector3 to, uint mask = 0u)
            {
                Fdp.Toolkit.Navigation.Executors.MoveToExecutor.WriteIntent(_world, who, new MoveToParams { Destination = to, LayerMask = mask });
                return _world.GetComponent<NavigationIntent>(who).MaySwim;
            }
            var wet = new Vector3(0f, 16f, 0f);
            Assert.Equal((byte)0, Marked(truck, wet));                                                     // ③ a truck's goal in the river: no ford
            Assert.Equal((byte)1, Marked(amphibian, wet));                                                 // ③ a floater's: yes
            Assert.Equal((byte)1, Marked(man, wet));                                                       // ③ a person's: as before
            Assert.Equal((byte)1, Marked(truck, new Vector3(0f, 60f, 0f), NavLayerSelection.WaterModifier));   // ① a ford order
            var ashore = new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(0f, 60f, 0f), IntentId = 9 };
            Assert.Equal((byte)1, PathRequests.FromIntent(_world, truck, in ashore, new Vector3(0f, 16f, -1.05f)).MaySwim);   // ④ on the bed in the ford
            Assert.Equal((byte)0, PathRequests.FromIntent(_world, truck, in ashore, new Vector3(0f, 16f, 0.2f)).MaySwim);     // over it (a bridge): not
            Assert.Equal((byte)0, PathRequests.FromIntent(_world, truck, in ashore, new Vector3(0f, 5f, 0f)).MaySwim);        // on the bank: not
            Assert.Equal((byte)0, PathRequests.FromIntent(_world, truck, in ashore, new Vector3(0f, 10.2f, -0.07f)).MaySwim); // on the bank's top inside the polygon, over the level (a rim / dry cell): not (📌 vf-convoy-takes-bridge)
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3848</c> — THE WATER MARK IS FOR A LEG DOWN IN THE WATER, NOT OVER IT: across the river (y 10…43, level −0.15) a leg on the bed is marked Water, a leg on a bridge's deck
        /// (z 1.2) is not — and a leg that ends on the water's surface (a swimmer's) still is. 📌 vf-convoy-takes-bridge: the deck leg was marked, and a truck that drifted off the bridge's foot took it
        /// as a ford order. 🔴 Red-proof: the height test dropped ⇒ the deck leg is marked.
        /// </summary>
        [Fact]
        public void CE3848_TheWaterMark_IsForALegDownInTheWater_NotOverItOnADeck()
        {
            var river = global::CarKinem.Tests.Systems.VehicleFordingStepTests.River();
            var bed = PathfindingSolverSystem.WaterLegs(river, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 25f, -1.7f), new Vector3(0f, 50f, 0f) });
            Assert.True(bed != null && bed[0] == (byte)SurfaceType.Water && bed[1] == (byte)SurfaceType.Water, "the bed's legs are marked");
            var deck = PathfindingSolverSystem.WaterLegs(river, new[] { new Vector3(0f, 0f, 2.0f), new Vector3(0f, 50f, 2.0f) });   // a deck 2 m up (coast's scenario bridge)
            Assert.True(deck == null || deck[0] != (byte)SurfaceType.Water, "the deck's leg is not");
            var swim = PathfindingSolverSystem.WaterLegs(river, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 25f, -0.15f) });
            Assert.True(swim != null && swim[0] == (byte)SurfaceType.Water, "a leg ending on the surface is");
            // ⭐ CE-3850 — a bed leg whose chord rides 0.6 m over the level (the navmesh's height between two bank-toe vertices) is still in the water: near the bed
            var chord = PathfindingSolverSystem.WaterLegs(river, new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 14f, 0.45f), new Vector3(0f, 38f, 0.45f), new Vector3(0f, 50f, 0f) });
            Assert.True(chord != null && chord[1] == (byte)SurfaceType.Water, "a bed leg riding the navmesh's chord is");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3864</c> — A FORD ROAD'S LEGS ARE WET FROM THE POLYGON'S EDGE: the imported land-mini's ford road is kept over its river (ground 61.3 at the edge, 60.4 in the
        /// middle, level 60), sampled every 5 m — the leg that enters the polygon (z 61.6 → 61.3) is over level + 1, unmarked the walker refused the step onto the dry road
        /// (sp-outer-ford: the man FailedBlocked at x 2784). A leg that runs ON the ground into the polygon is marked; one over it on a deck stays unmarked (CE3848_*).
        /// 🔴 Red-proof: the on-the-ground exception removed ⇒ the entering leg is unmarked.
        /// </summary>
        [Fact]
        public void CE3864_AFordRoadsEnteringLeg_IsMarkedWater_ThoughItRunsHigh()
        {
            const int n = 41; var o = new Vector2(-20f);
            var z = new float[n * n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++) z[r * n + c] = 60.4f + 1.2f * MathF.Min(1f, MathF.Abs(o.X + c) / 20f);
            var surfaces = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":60,"label":"river 0"},"geometry":{"type":"Polygon","coordinates":[[[-15,-20],[15,-20],[15,20],[-15,20],[-15,-20]]]}}]}""", "river").Surfaces;
            var ford = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "ford-road", BoundsMin = o, BoundsMax = -o, Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(o, 1f, n, n, z), Surfaces = surfaces };
            var path = new[] { -20f, -15.4f, -10.4f, -5.4f }.Select(x => new Vector3(x, 0f, 60.4f + 1.2f * MathF.Abs(x) / 20f)).ToArray();
            var marks = PathfindingSolverSystem.WaterLegs(ford, path);
            Assert.True(marks != null && marks[1] == (byte)SurfaceType.Water, "the entering leg (-15.4 → -10.4) is wet");
        }

        /// <summary>A shore: land west of x 100 (ground 1 m), the sea east of it to x 900 (level 0, bed −5) — the shore band ends at x 400; past it is open sea.</summary>
        private static (Fdp.Toolkit.Terrain.TerrainWorld, INavmeshProvider) OpenSeaShore(int eastLandFrom = int.MaxValue, bool beach = false)
        {
            const int nx = 901, ny = 101;
            var z = new float[nx * ny];
            for (int r = 0; r < ny; r++)
                for (int c = 0; c < nx; c++) z[r * nx + c] = c <= 100 || c >= eastLandFrom ? 1f : beach && c < 140 ? 1f - 6f * (c - 100) / 40f : -5f;   // land to the water's edge (a 1 m bank)
            int e = Math.Min(900, eastLandFrom);
            var surfaces = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0,\"label\":\"sea 0\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[100,0],["
                + FormattableString.Invariant($"{e},0],[{e},100],[100,100],[100,0]]]}}}}]}}"), "sea").Surfaces;
            var world = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "open-sea", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(nx - 1, ny - 1),
                Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(Vector2.Zero, 1f, nx, ny, z), Surfaces = surfaces };
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = beach ? NavLayerMask.Vehicle : NavLayerMask.Infantry, NavalDraughtM = 0f, ShipDraughtM = 0f }.Build(world)!;
            return (world, nav);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3866</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ① ② ③, §8.4 rails ① ②) — THE OPEN SEA: a man 700 m out gets a water leg to the band's entry and the
        /// band's plan ashore; a swim whose goal is out there goes by the band out, then over the water; both ends out is one leg. Every leg over water is marked. A move that may not swim
        /// is not sent out. 🔴 Red-proofs: the open-sea branch dropped ⇒ unreachable from 700 m (no bank within 150 m); the march dropped ⇒ no band plan (no landing on the mesh).
        /// </summary>
        [Fact]
        public void CE3866_AManInTheOpenSea_SwimsToTheBandAndLands_AndOut()
        {
            var (terrain, nav) = OpenSeaShore();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            (PathResult R, CustomTrajectory T) Ask(int id, Vector3 from, Vector3 to, byte maySwim)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = from, End = to, NavLayerMask = Person, MaySwim = maySwim };
                _world.Bus.Publish(req);
                var r = RunSolverPipeline(solver, req.RequestId);
                pool.TryGetTrajectory(r.RouteHandle, out var t);
                return (r, t);
            }
            var sea = new Vector3(800f, 50f, 0f); var ashore = new Vector3(50f, 50f, 1f);

            var (home, t1) = Ask(81, sea, ashore, 1);
            Assert.True(home.IsReachable, "from 700 m out");
            Assert.InRange(home.TotalDistanceMeters, 720f, 800f);
            Assert.True(Vector2.Distance(new Vector2(t1.Waypoints[^1].Position.X, t1.Waypoints[^1].Position.Y), new Vector2(50f, 50f)) < 2f, "ashore");
            Assert.Equal((byte)SurfaceType.Water, t1.Waypoints[0].Surface);
            bool onMesh = false;   // a landing by the band's mesh: waypoints between the entry and the shore
            for (int i = 0; i < t1.Waypoints.Length; i++) onMesh |= t1.Waypoints[i].Position.X is > 150f and < 400f;
            Assert.True(onMesh, "through the band's entry: " + string.Join(" ", Enumerable.Range(0, t1.Waypoints.Length).Select(i => System.FormattableString.Invariant($"({t1.Waypoints[i].Position.X:0},{t1.Waypoints[i].Position.Y:0},{t1.Waypoints[i].Position.Z:0.0})"))));

            var (out1, t2) = Ask(82, ashore, sea, 1);
            Assert.True(out1.IsReachable, "out to the sea");
            Assert.True(Vector2.Distance(new Vector2(t2.Waypoints[^1].Position.X, t2.Waypoints[^1].Position.Y), new Vector2(800f, 50f)) < 1f, "to the goal");

            var (across, t3) = Ask(83, new Vector3(700f, 20f, 0f), sea, 1);
            Assert.True(across.IsReachable && t3.Waypoints.Length >= 2);
            Assert.InRange(across.TotalDistanceMeters, 100f, 120f);

            var (no, _) = Ask(84, ashore, sea, 0);
            Assert.False(no.IsReachable, "a move that may not swim does not go to sea");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3866</c> (§8.2 ③, R8) — A CHANNEL WIDER THAN TWO BANDS: land both sides, 750 m of water, 150 m of open sea between the bands — a swim goes out through one band,
        /// over the open water and in through the other. 🔴 Red-proof: the between-bands fallback dropped ⇒ unreachable.
        /// </summary>
        [Fact]
        public void CE3866_ASwimBetweenTwoBands_GoesOverTheOpenSea()
        {
            var (terrain, nav) = OpenSeaShore(eastLandFrom: 850);
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            var req = new PathfindingRequestEvent { RequestId = (85L << 32) | 1, Start = new Vector3(50f, 50f, 1f), End = new Vector3(880f, 50f, 1f), NavLayerMask = Person, MaySwim = 1 };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            Assert.True(r.IsReachable);
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
            Assert.InRange(r.TotalDistanceMeters, 820f, 900f);
            Assert.True(Vector2.Distance(new Vector2(t.Waypoints[^1].Position.X, t.Waypoints[^1].Position.Y), new Vector2(880f, 50f)) < 2f, "ashore on the far side");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3870</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-12, A-3) — AN AMPHIBIAN AT SEA: 700 m out it gets a water leg to the band's entry and the vehicle
        /// mesh ashore, without an order; a tank there gets nothing. 🔴 Red-proof: the floater left out of the open-sea branch ⇒ unreachable.
        /// </summary>
        [Fact]
        public void CE3870_AnAmphibianInTheOpenSea_SwimsToTheBandAndDrivesAshore()
        {
            var (terrain, nav) = OpenSeaShore(beach: true);
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            (PathResult R, CustomTrajectory T) Ask(int id, int band)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = new Vector3(800f, 50f, -1.1f), End = new Vector3(40f, 50f, 1f),
                                                        NavLayerMask = (int)((uint)NavLayerMask.Vehicle | NavLayerSelection.BandBits(band)) };
                _world.Bus.Publish(req);
                var r = RunSolverPipeline(solver, req.RequestId);
                pool.TryGetTrajectory(r.RouteHandle, out var t);
                return (r, t);
            }
            var (amphibian, t1) = Ask(91, WaterCrossing.Floats);
            Assert.True(amphibian.IsReachable, "from 700 m out");
            Assert.True(Vector2.Distance(new Vector2(t1.Waypoints[^1].Position.X, t1.Waypoints[^1].Position.Y), new Vector2(40f, 50f)) < 3f, "ashore");
            Assert.Equal((byte)SurfaceType.Water, t1.Waypoints[0].Surface);
            var (tank, _) = Ask(92, 5);
            Assert.False(tank.IsReachable, "a tank does not swim in from the sea");
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3874</c> (A-4) — AN AMPHIBIAN ON A CRAFT'S DECK AT SEA IS PLANNED OFF IT BY THE BOW: in the landing craft's well 700 m out, its route runs straight out past the bow
        /// (frame x ≈ 12.5), over the open water and ashore. 🔴 Red-proof: the deck exit dropped ⇒ unreachable.
        /// </summary>
        [Fact]
        public void CE3874_AnAmphibianOnADeckAtSea_LeavesByTheBow()
        {
            var (terrain, nav) = OpenSeaShore(beach: true);
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(terrain);
            _world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            var craft = _world.CreateEntity();
            _world.AddComponent(craft, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("lcm-well") });
            _world.AddComponent(craft, new SimTransform { Position = new Vector3(800f, 50f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });   // bow west, to the shore
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, nav);
            var req = new PathfindingRequestEvent { RequestId = (95L << 32) | 1, Start = new Vector3(799f, 50f, 0.27f), End = new Vector3(40f, 50f, 1f),
                                                    NavLayerMask = (int)((uint)NavLayerMask.Vehicle | NavLayerSelection.BandBits(WaterCrossing.Floats)) };
            _world.Bus.Publish(req);
            var r = RunSolverPipeline(solver, req.RequestId);
            Assert.True(r.IsReachable, "off the deck and ashore");
            Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var t));
            Assert.InRange(t.Waypoints[1].Position.X, 780f, 789f);   // out past the bow, on the water
            Assert.InRange(t.Waypoints[1].Position.Y, 49.5f, 50.5f);
            pool.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3812</c> (§9d) — A MOVE WHOLLY ABOARD STAYS ABOARD: a man standing in the landing craft's well over the sea, against its gunwale (off the eroded deck
        /// mesh), moved 0.75 m in the well is planned ON THE FRAME — never a world path through the bank into the sea (📌 nv-board-from-deep-water: a man walked off
        /// 60 s after boarding). Both ways (from and to the gunwale). A goal past the open bow is still not the frame's. 🔴 Red-proof: the floor rule dropped ⇒ a
        /// bank leg.
        /// </summary>
        [Fact]
        public void CE3812_AMoveWhollyAboard_IsPlannedOnTheFrame_NeverThroughTheBank()
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(
                Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            var t = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-100,-100,100,100],"groundZ":-2},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,20],[-40,20],[-40,-40]]]}}]}""", "sea", assets);
            _world.RegisterComponent<Fdp.Toolkit.Terrain.FramedBuilding>();
            _world.RegisterComponent<SimTransform>();
            _world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            _world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _world.SetSingletonManaged(t);
            var craft = _world.CreateEntity();
            _world.AddComponent(craft, new Fdp.Toolkit.Terrain.FramedBuilding { Template = new FixedString32("lcm-well") });
            _world.AddComponent(craft, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool, new ShoreNavmesh()) { FrameNavmeshes = new Fdp.Toolkit.Navigation.Recast.RecastFrameNavmeshes() };
            const int Person = (int)NavLayerMask.Infantry | (int)NavLayerSelection.LadderModifier;
            var gunwale = new Vector3(-0.1f, 2.22f, 0.27f); var inWell = new Vector3(-0.05f, 1.47f, 0.27f);
            int n = 0;
            foreach (var (from, to) in new[] { (gunwale, inWell), (inWell, gunwale), (inWell, inWell + new Vector3(2f, -1f, 0f)) })
            {
                var r = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, entityIndex: 20 + n++, from: from, to: to, navLayerMask: Person));
                Assert.True(r.IsReachable && pool.IsFrameTrajectory(r.RouteHandle, out var on) && on == craft, $"{from} -> {to}: not planned on the craft");
                Assert.True(pool.TryGetTrajectory(r.RouteHandle, out var traj));
                for (int k = 0; k < traj.Waypoints.Length; k++) Assert.True(traj.Waypoints[k].Position.Y < 3f, $"{from} -> {to}: a leg goes to the bank ({traj.Waypoints[k].Position})");
            }
            var past = RunSolverPipeline(solver, PathfindingBatchHelper.RequestPath(_world, entityIndex: 30, from: inWell, to: new Vector3(8.2f, 0f, 0.27f), navLayerMask: Person));
            Assert.False(past.IsReachable && pool.IsFrameTrajectory(past.RouteHandle, out _), "past the open bow is not aboard");
            // ⭐ a point in the water 4 m beside the craft: a move nobody ordered stays aboard (unreachable), never through the bank (nv-well-firefight R2);
            //   an ORDERED one (BW-3) and one ashore are planned as before
            var overboard = new Vector3(0f, 4f, -0.7f);
            PathResult Ask(int id, Vector3 to, byte keep)
            {
                var req = new PathfindingRequestEvent { RequestId = ((long)id << 32) | 1, Start = inWell, End = to, NavLayerMask = Person, KeepAboard = keep, RouteHandle = 0 };
                _world.Bus.Publish(req);
                return RunSolverPipeline(solver, req.RequestId);
            }
            Assert.False(Ask(31, overboard, 1).IsReachable, "overboard, not ordered: he stays");
            Assert.True(Ask(32, overboard, 0).IsReachable, "ordered into the water");
            // ⭐ CE-3824 (DESIGN_Swimmers_On_The_Navmesh §9 T2) — ashore from a deck over the sea, kept aboard: NOT by way of the sea (⛔ SUPERSEDED: "ashore" was reachable — the splice walked
            //   him off the deck through 18 m of deep water, the T2 defect); ordered off the deck, it is
            Assert.False(Ask(33, new Vector3(0f, 40f, 0f), 1).IsReachable, "ashore, kept aboard: never through the sea");
            Assert.True(Ask(36, new Vector3(0f, 40f, 0f), 0).IsReachable, "ashore, ordered");

            // ⭐ CE-3813 — a solver that holds no vehicle poses (a scale-out node) applies the same rule to a marked request
            _world.DestroyEntity(craft);
            _world.Tick();
            Assert.False(Ask(34, overboard, 1).IsReachable, "no frames here: still never overboard");
            Assert.False(Ask(35, new Vector3(0f, 40f, 0f), 1).IsReachable, "ashore, kept aboard: never through the sea (CE-3824 T2 — his z says he is on a deck)");
            Assert.True(Ask(37, new Vector3(0f, 40f, 0f), 0).IsReachable, "ashore, ordered");

            // ⭐ CE-3814 — the BRAIN marks the move (its behaviour's origin), and the request builder reads the mark on a node with NO BehaviorState (a muscle)
            if (!_world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>()) _world.RegisterComponent<Fdp.Toolkit.Terrain.Aboard>();
            var man = _world.CreateEntity();
            _world.AddComponent(man, new Fdp.Toolkit.Terrain.Aboard());
            var intent = new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = overboard, IntentId = 1 };
            Assert.False(_world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.BehaviorState>(), "this world is a muscle's: no BehaviorState");
            Assert.Equal(1, PathRequests.FromIntent(_world, man, in intent, inWell).KeepAboard);   // unmarked: kept aboard
            intent.OrderedOffDeck = 1;
            Assert.Equal(0, PathRequests.FromIntent(_world, man, in intent, inWell).KeepAboard);   // ordered: he may go

            // … and the brain writes the mark for an order only
            _world.RegisterComponent<Fdp.Toolkit.Behavior.Components.BehaviorState>();
            if (!_world.IsComponentTypeRegistered<NavigationIntent>()) _world.RegisterComponent<NavigationIntent>();
            _world.AddComponent(man, new NavigationIntent());
            _world.AddComponent(man, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            foreach (var (origin, mark) in new[] { (Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior, 1), (Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Sop, 0),
                                                   (Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Operator, 1), (Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Reaction, 0) })
            {
                _world.SetComponent(man, new Fdp.Toolkit.Behavior.Components.BehaviorState { Origin = origin });
                Fdp.Toolkit.Navigation.Executors.MoveToExecutor.WriteIntent(_world, man, new MoveToParams { Destination = overboard });
                Assert.Equal((byte)mark, _world.GetComponent<NavigationIntent>(man).OrderedOffDeck);
            }
            pool.Dispose();
        }

        /// <summary>The tile sequence a navmesh reports.</summary>
        private sealed class SequencedNavmesh : INavmeshProvider, INavmeshTileVersions
        {
            private readonly SwitchableNavmeshProvider _inner = new();
            public uint Sequence = 7;
            public bool Blocked;   // ⭐ CE-2527 — no path anywhere
            public float TileMetres => 24f;
            public uint ChangeSequence => Sequence;
            public uint TileVersion(int tileX, int tileZ) => 0u;
            public bool IsWalkable(Vector3 p, uint m = 0xFFFFFFFF) => _inner.IsWalkable(p, m);
            public bool ProjectToNavmesh(Vector3 p, out Vector3 s, uint m = 0xFFFFFFFF) => _inner.ProjectToNavmesh(p, out s, m);
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> o, uint m = 0xFFFFFFFF) => _inner.SampleNavmeshPoints(c, r, o, m);
            public bool PathExists(Vector3 a, Vector3 b, uint m = 0xFFFFFFFF) => !Blocked && _inner.PathExists(a, b, m);
            public float PathCost(Vector3 a, Vector3 b, uint m = 0xFFFFFFFF) => Blocked ? float.PositiveInfinity : _inner.PathCost(a, b, m);
            public uint QueryVersion() => 1;
            public int PlanPath(Vector3 a, Vector3 b, Span<NavWaypoint> w, uint m = 0xFFFFFFFF) => Blocked ? 0 : _inner.PlanPath(a, b, w, m);
        }

        /// <summary>
        /// ⭐ P3-a/b — the tile change sequence read BEFORE a path is planned travels solver → <c>PathfindingResultEvent.TileSequenceAtPlan</c> → the mover's <c>NavigationCorridorMuscle.TileSequence</c>
        /// (what the stale-path check compares). 🔴 Red-proof: have the solver write 0 ⇒ the corridor's stamp is 0 (never judged by tile).
        /// </summary>
        [Fact]
        public void P3b_ThePlanTimeTileSequence_ReachesTheMoversCorridor()
        {
            _world.RegisterComponent<NavigationIntent>();
            _world.RegisterComponent<NavigationCorridorMuscle>();
            var mover = _world.CreateEntity();
            _world.AddComponent(mover, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1 });
            var navmesh = new SequencedNavmesh { Sequence = 7 };
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), new TrajectoryPoolManager(), navmesh);
            long id = PathfindingBatchHelper.RequestPath(_world, mover.Index, from: new Vector3(1f, 1f, 0f), to: new Vector3(30f, 30f, 0f));
            var r = RunSolverPipeline(solver, id);
            Assert.True(r.IsReachable);
            Assert.Equal(7u, _world.GetComponentRO<NavigationCorridorMuscle>(mover).TileSequence);
        }

        /// <summary>
        /// ⭐ <c>CE-2527</c> — an UNREACHABLE answer carries the tile sequence it was planned on too, so CE-4674's "re-plan once when the mesh changed
        /// after the failure" does not fire on every failure. 🔴 It was 0: on a mesh that had ever changed every unreachable move was re-planned at
        /// once (pc-defend-house: the fall-back re-sent every tick). Red-proof: the sequence dropped from the unreachable answer ⇒ 0.
        /// </summary>
        [Fact]
        public void CE2527_AnUnreachableAnswer_CarriesThePlanTimeTileSequence()
        {
            _world.RegisterComponent<NavigationIntent>();
            var mover = _world.CreateEntity();
            _world.AddComponent(mover, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 1 });
            if (!_world.IsComponentTypeRegistered<NavigationStatus>()) _world.RegisterComponent<NavigationStatus>();
            _world.AddComponent(mover, new NavigationStatus { IntentId = 1, Result = NavigationResult.InProgress });
            var navmesh = new SequencedNavmesh { Sequence = 7, Blocked = true };
            var solver = new PathfindingSolverSystem(default(RoadNetworkBlob), new TrajectoryPoolManager(), navmesh);
            long id = PathfindingBatchHelper.RequestPath(_world, mover.Index, from: new Vector3(1f, 1f, 0f), to: new Vector3(30f, 30f, 0f));
            var r = RunSolverPipeline(solver, id);
            Assert.False(r.IsReachable);
            var status = _world.GetComponentRO<NavigationStatus>(mover);
            Assert.Equal(NavigationResult.FailedUnreachable, status.Result);
            Assert.Equal(7u, status.NavmeshVersionObserved);   // the mesh it failed on — not 0 (which every later sequence reads as "changed since")
        }

        // ── Test 2: empty network -> unreachable ──────────────────────────────────

        [Fact]
        public void PathfindingSolverSystem_WritesUnreachable_WhenNoPath()
        {
            // Arrange -- empty (default) road network has no nodes.
            var pool      = new TrajectoryPoolManager();
            long requestId = PathfindingBatchHelper.RequestPath(_world, entityIndex: 2, from: Vector3.Zero, to: new Vector3(500f, 500f, 0f));
            var system    = new PathfindingSolverSystem(default(RoadNetworkBlob), pool);

            // Act
            var r = RunSolverPipeline(system, requestId);

            // Assert
            Assert.False(r.IsReachable);

            pool.Dispose();
        }

        // ── Test 3: NavigationSolverModule registers materialization system ───────

        [Fact]
        public void NavigationSolverModule_RegistersMaterializationSystem()
        {
            // Arrange
            // B3: the pool is required — the module must share the node's pool, never default one.
            using var pool   = new TrajectoryPoolManager();
            var module       = new NavigationSolverModule(default(RoadNetworkBlob), pool);
            var mockRegistry = new Mock<ISystemRegistry>();

            // Act
            module.RegisterSystems(mockRegistry.Object);

            // Assert
            mockRegistry.Verify(r => r.RegisterSystem(It.IsAny<PathfindingResultMaterializationSystem>()), Times.Once);
        }

        // ── Test 4: SourceNodeId propagation ─────────────────────────────────────

        [Fact]
        public void PathfindingSolverSystem_PropagatesSourceNodeId_ToResult()
        {
            // Arrange -- two-node network so the solver can find a route.
            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);

            var pool      = new TrajectoryPoolManager();
            long requestId = PathfindingBatchHelper.RequestPath(_world, entityIndex: 3, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f), sourceNodeId: 5);
            var system    = new PathfindingSolverSystem(roadNet, pool);

            // Act
            var r = RunSolverPipeline(system, requestId);

            // Assert
            Assert.Equal(5, r.SourceNodeId);

            roadNet.Dispose();
            pool.Dispose();
        }

        // ── Test 5: SourceNodeId on unreachable path ──────────────────────────────

        [Fact]
        public void PathfindingSolverSystem_PropagatesSourceNodeId_WhenUnreachable()
        {
            var pool      = new TrajectoryPoolManager();
            long requestId = PathfindingBatchHelper.RequestPath(_world, entityIndex: 4, from: Vector3.Zero, to: new Vector3(500f, 500f, 0f), sourceNodeId: 99);
            var system    = new PathfindingSolverSystem(default(RoadNetworkBlob), pool);

            // Act
            var r = RunSolverPipeline(system, requestId);

            // Assert
            Assert.False(r.IsReachable);
            Assert.Equal(99, r.SourceNodeId);

            pool.Dispose();
        }

        // ── Test 6 (A3 / R2): the road graph is re-read from the singleton EVERY tick ─────────────
        //
        // ⭐⭐ THE DEFECT THIS PINS: the solver used to capture the blob in its constructor
        //    (`private readonly RoadNetworkBlob _roadNetwork`). The terrain loader publishes a NEW
        //    ZoneEnvironmentData when terrain or a zone loads, and CarKinematicsSystem already re-reads
        //    that singleton per tick — so a swap reached the DRIVING code and silently did nothing for
        //    PATH PLANNING. Vehicles would follow the new roads while routes were still planned over the
        //    old graph, with no exception and nothing in a log.
        //
        // ⛔ RED-PROOF SHAPE: revert Execute's refresh to use the constructor blob and this fails —
        //    the post-swap request comes back IsReachable=false, exactly as before the swap.
        // 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §5.4 (R2), §4 second red box.

        [Fact]
        public void PathfindingSolverSystem_ObservesARoadNetworkPublishedAfterConstruction()
        {
            var pool = new TrajectoryPoolManager();

            // Constructed with an EMPTY graph — nothing reachable, as Test 2 establishes.
            var system = new PathfindingSolverSystem(default(RoadNetworkBlob), pool);

            long beforeId = PathfindingBatchHelper.RequestPath(
                _world, entityIndex: 7, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));
            Assert.False(RunSolverPipeline(system, beforeId).IsReachable);

            // ── the swap: a terrain/zone load publishes the road graph AFTER construction ──
            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);
            _world.SetSingleton(new ZoneEnvironmentData { RoadNetwork = roadNet });

            // The SAME solver instance must now plan over the new graph.
            long afterId = PathfindingBatchHelper.RequestPath(
                _world, entityIndex: 8, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));
            var after = RunSolverPipeline(system, afterId);

            Assert.True(after.IsReachable,
                "the solver must re-read ZoneEnvironmentData per tick; a constructor-captured blob "
              + "makes a terrain/zone load invisible to path planning");
            Assert.True(after.RouteHandle >= 0);

            roadNet.Dispose();
            pool.Dispose();
        }

        // Test 6b: with NO singleton published, the constructor blob is still honoured — the fallback
        // must not regress the hosts that supply a graph statically and never publish one.
        [Fact]
        public void PathfindingSolverSystem_FallsBackToTheConstructorBlob_WhenNoSingletonExists()
        {
            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);

            Assert.False(_world.HasSingleton<ZoneEnvironmentData>(),
                "Precondition: no ZoneEnvironmentData singleton");

            var pool   = new TrajectoryPoolManager();
            var system = new PathfindingSolverSystem(roadNet, pool);

            long requestId = PathfindingBatchHelper.RequestPath(
                _world, entityIndex: 9, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));

            Assert.True(RunSolverPipeline(system, requestId).IsReachable);

            roadNet.Dispose();
            pool.Dispose();
        }

        // Test 6c: the HOLDER path — the channel a BACKGROUND module must use.
        //
        // ⚠ NavigationSolverModule is SlowBackground ⇒ DataStrategy.SoD, so its Tick receives a snapshot
        //    and ISimulationView has NO singleton API at all. The singleton read in Test 6 is therefore
        //    unavailable on that path, and a RoadNetworkHolder carries the swap instead. This asserts the
        //    holder is honoured and, crucially, that a LATER publish is picked up by the SAME instance.
        [Fact]
        public void PathfindingSolverSystem_ObservesAGraphPublishedThroughTheHolder()
        {
            var pool   = new TrajectoryPoolManager();
            var holder = new RoadNetworkHolder();   // starts empty

            var system = new PathfindingSolverSystem(
                default(RoadNetworkBlob), pool, roadNetworkHolder: holder);

            long beforeId = PathfindingBatchHelper.RequestPath(
                _world, entityIndex: 10, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));
            Assert.False(RunSolverPipeline(system, beforeId).IsReachable);

            var builder = new RoadNetworkBuilder();
            builder.AddNode(new Vector2(0f, 0f));
            builder.AddNode(new Vector2(100f, 0f));
            builder.AddSegment(
                new Vector2(0f, 0f),   new Vector2(50f, 0f),
                new Vector2(100f, 0f), new Vector2(50f, 0f),
                startNodeIdx: 0, endNodeIdx: 1);
            var roadNet = builder.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);

            // ⚠ takeOwnership:false — this test disposes roadNet itself below. RoadNetworkBlob is a
            //   STRUCT, so letting the holder own it too would double-free the native arrays.
            holder.Publish(roadNet, takeOwnership: false);

            long afterId = PathfindingBatchHelper.RequestPath(
                _world, entityIndex: 11, from: Vector3.Zero, to: new Vector3(100f, 0f, 0f));
            Assert.True(RunSolverPipeline(system, afterId).IsReachable,
                "a graph published through the holder must be visible to the next tick");

            roadNet.Dispose();
            pool.Dispose();
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-11076</c> ② — a run over its wall budget CARRIES the requests it did not reach to the next run, which answers them first; with no
        /// budget (a stepped run, R-3035) every request is answered at once; a new timeline (a load) drops what was carried. 📐 stechovice-battle live:
        /// one unreachable request cost 80–270 ms and the host discarded the whole timed-out run. 🔴 Red-proof: answer every request whatever the
        /// budget (drop the <c>OverBudget</c> test) ⇒ nothing is carried ⇒ red; carry without answering the carried first ⇒ the second run answers 0 ⇒ red.
        /// </summary>
        [Fdp.Testing.FlakyFact("CE-3783: a wall-clock budget - red 1 of 3 back-to-back runs on one binary"), Trait("Category", "Flaky")]
        public void CE11076_ARunOverItsBudget_CarriesTheRest_AndTheNextRunAnswersThem()
        {
            using var pool = new TrajectoryPoolManager();
            var solver = new PathfindingSolverSystem(default, pool);
            int Run(double budgetMs, int epoch)
            {
                using var _ = ModuleRunContext.Enter(budgetMs, epoch);
                _world.Bus.SwapBuffers();
                solver.Execute(_world, 0.1f);
                ((EntityCommandBuffer)((ISimulationView)_world).GetCommandBuffer()).Playback(_world);
                _world.Bus.SwapBuffers();
                return _world.Bus.Read<PathfindingResultEvent>().Length;
            }
            for (int i = 0; i < 5; i++) _world.Bus.Publish(new PathfindingRequestEvent { RequestId = ((long)i << 32) | 1, End = new Vector3(10f, 0f, 0f) });

            Assert.Equal(0, Run(budgetMs: 1e-9, epoch: 0));        // the budget is spent before the first: all five carried, none dropped
            Assert.Equal(5, solver.CarriedCount);
            Assert.Equal(5, Run(budgetMs: 0, epoch: 0));           // no budget (stepped): the carried five answered
            Assert.Equal(0, solver.CarriedCount);

            for (int i = 0; i < 3; i++) _world.Bus.Publish(new PathfindingRequestEvent { RequestId = ((long)i << 32) | 2 });
            Assert.Equal(0, Run(budgetMs: 1e-9, epoch: 0));
            Assert.Equal(3, solver.CarriedCount);
            Assert.Equal(0, Run(budgetMs: 0, epoch: 1));           // a new timeline: the carried requests are about a world that is gone
            Assert.Equal(0, solver.CarriedCount);
        }
    }
}
