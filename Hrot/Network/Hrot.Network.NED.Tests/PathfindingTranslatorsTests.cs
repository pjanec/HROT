using System;
using System.Numerics;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.Core.Collections;
using Fdp.ModuleHost.Abstractions;
using Fdp.Modules.Geographic;
using Fdp.Modules.Geographic.Transforms;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Services;
using Hrot.Network.NED.SimHost;
using Xunit;

namespace Hrot.Network.NED.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3129</c> — the scale-out path request/response wire (a NavigationSolver on another node), without DDS: the four
    /// translators' encode/decode halves. 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §5.2a.
    /// </summary>
    public sealed class PathfindingTranslatorsTests
    {
        private const int BrainNode = 7;

        private static IGeographicTransform Geo() => UtmTransform.AtOrigin(52.52, 13.405, 0.0);

        /// <summary>
        /// The actor's order — forced backend, navmesh layer and road use — crosses the wire. 🔴 Before: the request carried
        /// <c>MobilityProfile</c> only, so a solver on another node planned every request as Auto / all layers / Unspecified.
        /// ⭐ CE-3200 — and the vehicle's turn radius (🔴 before: a solver on another node planned sharp corners).
        /// </summary>
        [Fact]
        public void CE3129_TheOrder_BackendLayerAndRoadUse_CrossesTheWire()
        {
            var geo = Geo();
            var egress = new PathRequestBrainEgressTranslator(participant: null, new NetworkEntityMap(), geo, BrainNode);
            var ingress = new PathRequestSolverIngressTranslator(participant: null, new NetworkEntityMap(), geo);

            var sent = new PathfindingRequestEvent
            {
                RequestId = 42, SourceNodeId = (Fdp.Core.NodeId)(BrainNode), MobilityProfile = 2,
                Start = new Vector3(10f, 20f, 0f), End = new Vector3(110f, 60f, 0f),
                BackendForce = NavigationBackend.NavRoadGraph, NavLayerMask = (int)NavLayerMask.Vehicle, RoadUse = RoadUse.Never,
                TurnRadius = 7.25f,
                KeepAboard = 1,   // ⭐ CE-3813 — a man aboard, the move ordered by nobody above him
            };
            var batch = egress.BuildBatch(new[] { sent });
            Assert.NotNull(batch);

            using var repo = new EntityRepository();
            repo.RegisterEvent<PathfindingRequestEvent>();
            var view = (ISimulationView)repo;
            var cmd = view.GetCommandBuffer();
            ingress.ProcessBatch(batch!.Value, cmd, view);
            ((EntityCommandBuffer)cmd).Playback(repo);
            repo.Bus.SwapBuffers();

            var got = Assert.Single(view.ReadEvents<PathfindingRequestEvent>().ToArray());
            Assert.Equal(42, got.RequestId);
            Assert.Equal(BrainNode, got.SourceNodeId);
            Assert.Equal(NavigationBackend.NavRoadGraph, got.BackendForce);
            Assert.Equal((int)NavLayerMask.Vehicle, got.NavLayerMask);
            Assert.Equal(RoadUse.Never, got.RoadUse);
            Assert.Equal(7.25f, got.TurnRadius);
            Assert.Equal((byte)1, got.KeepAboard);
            Assert.InRange(Vector3.Distance(sent.End, got.End), 0f, 0.05f);
        }

        /// <summary>
        /// Two routes answered to one Brain in one frame both arrive where the solver planned them. 🔴 Before: each route was
        /// encoded relative to its OWN first waypoint while the batch carried the LAST route's, so the first route landed
        /// displaced by the distance between the two starts (here 300 m).
        /// </summary>
        [Fact]
        public void CE3129_TwoRoutesInOneBatch_BothArriveWhereTheSolverPlannedThem()
        {
            var geo = Geo();
            using var solverPool = new TrajectoryPoolManager();
            var routeA = new[] { new Vector3(0f, 0f, 0f), new Vector3(50f, 0f, 0f) };
            var routeB = new[] { new Vector3(300f, 0f, 0f), new Vector3(300f, 80f, 0f), new Vector3(340f, 80f, 0f) };
            solverPool.RegisterTrajectoryWithKey(routeA, 1);
            solverPool.RegisterTrajectoryWithKey(routeB, 2);

            var egress = new PathResponseSolverEgressTranslator(participant: null, new NetworkEntityMap(), geo, solverPool);
            var batches = egress.BuildBatches(new[]
            {
                new PathfindingResultEvent { RequestId = 11, IsReachable = true, RouteHandle = 1, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
                new PathfindingResultEvent { RequestId = 12, IsReachable = true, RouteHandle = 2, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
            });
            var batch = Assert.Single(batches);

            using var repo = new EntityRepository();
            repo.SetSingleton(new PathfindingBatchData
            {
                Results = new NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Allocator.Persistent),
            });
            using var brainPool = new TrajectoryPoolManager();
            var ingress = new PathResponseBrainIngressTranslator(participant: null, new NetworkEntityMap(), geo, brainPool, BrainNode);
            ingress.ProcessBatch(batch, repo);

            ref var results = ref repo.GetSingleton<PathfindingBatchData>();
            AssertRoute(brainPool, results.Results[11], routeA);
            AssertRoute(brainPool, results.Results[12], routeB);
            results.Results.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3729</c> (DESIGN_Link_Traversal; found by the CE-3725 cluster-tier run) — a route's CROSSING KINDS cross the wire with it: the solver's route with a ladder link (its foot
        /// marked Ladder) arrives on the moving node with the same mark on the same waypoint, so the walker begins the climb; a route with no crossing carries none. 🔴 Before: positions only —
        /// on a split cluster a man walked to a ladder's foot and never climbed (and a trench climb never began). Red-proof: the kinds not encoded ⇒ the mark arrives as Walk.
        /// </summary>
        [Fact]
        public void CE3729_ARoutesCrossingKinds_CrossTheWire()
        {
            var geo = Geo();
            using var solverPool = new TrajectoryPoolManager();
            var ladder = new[] { new Vector3(14f, 3f, 0f), new Vector3(8.6f, 3f, 0f), new Vector3(7.4f, 3f, 6f), new Vector3(4f, 3f, 6f) };
            var kinds = new byte[] { 0, (byte)TraversalKind.Ladder, 0, 0 };
            solverPool.RegisterTrajectoryWithKey(ladder, 1, kinds);
            solverPool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(50f, 0f, 0f) }, 2);

            var egress = new PathResponseSolverEgressTranslator(participant: null, new NetworkEntityMap(), geo, solverPool);
            var batch = Assert.Single(egress.BuildBatches(new[]
            {
                new PathfindingResultEvent { RequestId = 21, IsReachable = true, RouteHandle = 1, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
                new PathfindingResultEvent { RequestId = 22, IsReachable = true, RouteHandle = 2, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
            }));

            using var repo = new EntityRepository();
            repo.SetSingleton(new PathfindingBatchData { Results = new NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Allocator.Persistent) });
            using var brainPool = new TrajectoryPoolManager();
            new PathResponseBrainIngressTranslator(participant: null, new NetworkEntityMap(), geo, brainPool, BrainNode).ProcessBatch(batch, repo);
            ref var results = ref repo.GetSingleton<PathfindingBatchData>();
            AssertRoute(brainPool, results.Results[21], ladder);
            Assert.True(brainPool.TryGetTrajectory(results.Results[21].RouteHandle, out var got));
            for (int i = 0; i < kinds.Length; i++) Assert.Equal(kinds[i], got.Waypoints[i].Traversal);
            Assert.True(brainPool.TryGetTrajectory(results.Results[22].RouteHandle, out var plain));
            for (int i = 0; i < plain.Waypoints.Length; i++) Assert.Equal(0, plain.Waypoints[i].Traversal);
            results.Results.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (DESIGN_Swimmers_On_The_Navmesh §1 R3, §9 T5) — THE SWIM PERMISSION AND THE WATER MARK CROSS THE WIRE: a request's <c>MaySwim</c> reaches the remote solver, and a
        /// route's Water marks (each leg's <c>Surface</c>) arrive on the moving node on the same waypoints; a route with none carries none. 🔴 Red-proofs: either field not encoded ⇒ red.
        /// </summary>
        [Fact]
        public void CE3824_MaySwimAndTheWaterMarks_CrossTheWire()
        {
            var geo = Geo();
            var reqOut = new PathRequestBrainEgressTranslator(participant: null, new NetworkEntityMap(), geo, BrainNode);
            var reqIn = new PathRequestSolverIngressTranslator(participant: null, new NetworkEntityMap(), geo);
            var sent = new PathfindingRequestEvent { RequestId = 43, SourceNodeId = (Fdp.Core.NodeId)(BrainNode), Start = new Vector3(1f, 2f, 0f), End = new Vector3(40f, 2f, 0f),
                                                     NavLayerMask = (int)NavLayerMask.Infantry, MaySwim = 1 };
            var reqBatch = reqOut.BuildBatch(new[] { sent });
            using (var solverRepo = new EntityRepository())
            {
                solverRepo.RegisterEvent<PathfindingRequestEvent>();
                var view = (ISimulationView)solverRepo;
                var cmd = view.GetCommandBuffer();
                reqIn.ProcessBatch(reqBatch!.Value, cmd, view);
                ((EntityCommandBuffer)cmd).Playback(solverRepo);
                solverRepo.Bus.SwapBuffers();
                Assert.Equal((byte)1, Assert.Single(view.ReadEvents<PathfindingRequestEvent>().ToArray()).MaySwim);
            }

            using var solverPool = new TrajectoryPoolManager();
            var ford = new[] { new Vector3(-40f, 0f, 0f), new Vector3(-15f, 0f, 0f), new Vector3(15f, 0f, 0f), new Vector3(40f, 0f, 0f) };
            var wet = new byte[] { 0, (byte)SurfaceType.Water, 0, 0 };
            solverPool.RegisterTrajectoryWithKey(ford, 1, null, wet);
            solverPool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(50f, 0f, 0f) }, 2);
            var egress = new PathResponseSolverEgressTranslator(participant: null, new NetworkEntityMap(), geo, solverPool);
            var batch = Assert.Single(egress.BuildBatches(new[]
            {
                new PathfindingResultEvent { RequestId = 31, IsReachable = true, RouteHandle = 1, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
                new PathfindingResultEvent { RequestId = 32, IsReachable = true, RouteHandle = 2, SourceNodeId = (Fdp.Core.NodeId)(BrainNode) },
            }));
            using var repo = new EntityRepository();
            repo.SetSingleton(new PathfindingBatchData { Results = new NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Allocator.Persistent) });
            using var brainPool = new TrajectoryPoolManager();
            new PathResponseBrainIngressTranslator(participant: null, new NetworkEntityMap(), geo, brainPool, BrainNode).ProcessBatch(batch, repo);
            ref var results = ref repo.GetSingleton<PathfindingBatchData>();
            AssertRoute(brainPool, results.Results[31], ford);
            Assert.True(brainPool.TryGetTrajectory(results.Results[31].RouteHandle, out var got));
            for (int i = 0; i < wet.Length; i++) Assert.Equal(wet[i], got.Waypoints[i].Surface);
            for (int i = 0; i < wet.Length; i++) Assert.Equal(0, got.Waypoints[i].Traversal);   // ⛔ the mark is never a crossing kind
            Assert.True(brainPool.TryGetTrajectory(results.Results[32].RouteHandle, out var plain));
            for (int i = 0; i < plain.Waypoints.Length; i++) Assert.Equal(0, plain.Waypoints[i].Surface);
            results.Results.Dispose();
        }

        private static void AssertRoute(TrajectoryPoolManager pool, PathResult result, Vector3[] planned)
        {
            Assert.True(result.IsReachable);
            Assert.True(pool.TryGetTrajectory(result.RouteHandle, out var traj));
            Assert.Equal(planned.Length, traj.Waypoints.Length);
            for (int i = 0; i < planned.Length; i++)
                Assert.True(Vector3.Distance(planned[i], traj.Waypoints[i].Position) < 0.05f,
                    $"waypoint {i}: planned {planned[i]}, arrived at {traj.Waypoints[i].Position}");
        }
    }
}
