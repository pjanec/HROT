using System.Numerics;
using System.Runtime.CompilerServices;
using CarKinem.Core;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Fake;
using Fdp.Toolkit.Navigation.Systems;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests
{
    /// <summary>
    /// Layer-1 tests for <see cref="NavigationIntentBridgeSystem"/> LocomotionChannel
    /// action routing (BATCH-03 T2).
    /// </summary>
    public sealed class NavigationIntentBridgePipelineTests
    {
        private readonly EntityRepository _repo;
        private readonly TrajectoryPoolManager _pool;
        private readonly NavigationIntentBridgeSystem _system;
        private readonly ISimulationView _view;

        public NavigationIntentBridgePipelineTests()
        {
            _repo   = NavigationTestWorldFactory.Create();
            _pool   = new TrajectoryPoolManager();
            _system = new NavigationIntentBridgeSystem(_pool);
            _view   = (ISimulationView)_repo;

            _repo.RegisterEvent<PathfindingRequestEvent>();
        }

        /// <summary>⭐ CE-3026 — what MoveToExecutor writes (and what crosses the wire to SimHost on a cluster).</summary>
        private static NavigationIntent PathToPoint(uint id, Vector3 dest, uint layerMask = 0) => new NavigationIntent
        {
            Mode = NavigationMode.PathToPoint, IntentId = id, FinalDestination = dest,
            ArrivalRadius = 1f, TargetSpeed = 5f, LayerMask = layerMask,
        };

        // ── Test 1: a PathToPoint intent publishes exactly one PathfindingRequestEvent ─

        [Fact]
        public void MoveTo_PublishesExactlyOnePathRequest()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(10f, 20f, 0f)));

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(1, events.Length);
            Assert.Equal(10f, events[0].End.X);
            Assert.Equal(20f, events[0].End.Y);
            // ⭐ No straight-line start while the path is being planned.
            Assert.Equal(KinematicsMode.None, _repo.GetComponent<NavState>(entity).Mode);
            // ⭐ CE-3176 — and None alone did not mean "wait": CarKinematicsSystem drives Mode None like Direct whenever it has a
            //   speed, so this rail stayed green while the vehicle drove straight at its goal. The wait holds at speed 0.
            Assert.Equal(0f, _repo.GetComponent<NavState>(entity).TargetSpeed);
        }

        /// <summary>⭐ CE-3176 (Navigation_Design_v2_0.md §3.1: "wait, no straight start") — a vehicle given a MoveTo does not move
        /// while its path is pending (the muscle runs every frame meanwhile), and drives at the REQUESTED speed once the path comes
        /// back.</summary>
        [Fact]
        public void CE3176_APendingMoveTo_HoldsItsGround_ThenFollowsThePathAtTheRequestedSpeed()
        {
            _repo.RegisterComponent<VehicleState>();
            _repo.RegisterComponent<VehicleParams>();
            _repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            _repo.RegisterEvent<PathfindingResultEvent>();
            _repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1f });
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero, Rotation = SimMath.FacingNorth });
            _repo.SetAuthority<SimTransform>(entity, true);
            _repo.AddComponent(entity, new SimVelocity());
            _repo.AddComponent(entity, new VehicleState());
            _repo.AddComponent(entity, new VehicleParams
            {
                WheelBase = 2.7f, MaxSpeedFwd = 30f, MaxAccel = 3f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                LookaheadTimeMin = 2f, LookaheadTimeMax = 10f, AccelGain = 2.0f, AvoidanceRadius = 2.5f,
            });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(0f, 100f, 0f)));

            var grid = new global::CarKinem.Systems.SpatialHashSystem();
            var kinematics = new global::CarKinem.Systems.CarKinematicsSystem(_pool);
            void Muscle() { grid.Execute(_repo, 0.016f); kinematics.Execute(_repo, 0.016f); }
            _system.Execute(_repo, 0.016f);
            _repo.Bus.SwapBuffers();
            long asked = _view.ReadEvents<PathfindingRequestEvent>()[0].RequestId;   // ⭐ CE-2581 — the answer must be to THIS request
            for (int i = 0; i < 30; i++) Muscle();   // the solver has not answered yet
            Assert.InRange(((System.Numerics.Vector3)_repo.GetComponent<SimTransform>(entity).Position).Length(), 0f, 0.01f);
            Assert.Equal(0, _repo.GetComponent<NavState>(entity).HasArrived);

            _pool.RegisterTrajectoryWithKey(new[] { new Vector2(0f, 0f), new Vector2(0f, 100f) }, 7);
            _repo.Bus.Publish(new PathfindingResultEvent
            {
                RequestId = asked, IsReachable = true, RouteHandle = 7, TotalDistanceMeters = 100f,
            });
            _repo.Bus.SwapBuffers();
            new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathResponseSystem(
                new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathRegistry(_pool)).Execute(_repo, 0.016f);

            var nav = _repo.GetComponent<NavState>(entity);
            Assert.Equal((KinematicsMode.CustomTrajectory, 7, 5f), (nav.Mode, nav.TrajectoryId, nav.TargetSpeed));
            for (int i = 0; i < 30; i++) Muscle();
            Assert.True(_repo.GetComponent<SimTransform>(entity).Position.Y > 0.05f, "drives once the path is in");
        }

        /// <summary>⭐ CE-2245 — a MoveTo STOPPED while its path is pending stays stopped when the late path comes back: the answer
        /// must not revive the cancelled move (measured on a cluster: a casualty crawling 2 m along the walk he was shot out of).</summary>
        [Fact]
        public void CE2245_AMoveToStoppedWhileItsPathIsPending_StaysStopped_WhenThePathArrives()
        {
            _repo.RegisterComponent<VehicleState>();
            _repo.RegisterComponent<VehicleParams>();
            _repo.RegisterComponent<global::CarKinem.Spatial.SpatialGridData>();
            _repo.RegisterEvent<PathfindingResultEvent>();
            _repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1f });
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero, Rotation = SimMath.FacingNorth });
            _repo.SetAuthority<SimTransform>(entity, true);
            _repo.AddComponent(entity, new SimVelocity());
            _repo.AddComponent(entity, new VehicleState());
            _repo.AddComponent(entity, new VehicleParams
            {
                WheelBase = 2.7f, MaxSpeedFwd = 30f, MaxAccel = 3f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                LookaheadTimeMin = 2f, LookaheadTimeMax = 10f, AccelGain = 2.0f, AvoidanceRadius = 2.5f,
            });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(0f, 100f, 0f)));
            _system.Execute(_repo, 0.016f);

            var stop = _repo.GetComponent<NavigationIntent>(entity);
            stop.IntentId = 2;
            stop.Mode = NavigationMode.None;
            stop.TargetSpeed = 0f;
            _repo.SetComponent(entity, stop);
            _system.Execute(_repo, 0.016f);

            _pool.RegisterTrajectoryWithKey(new[] { new Vector2(0f, 0f), new Vector2(0f, 100f) }, 7);
            _repo.Bus.Publish(new PathfindingResultEvent
            {
                RequestId = ((long)entity.Index << 32) | 1L, IsReachable = true, RouteHandle = 7, TotalDistanceMeters = 100f,
            });
            _repo.Bus.SwapBuffers();
            new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathResponseSystem(
                new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathRegistry(_pool)).Execute(_repo, 0.016f);

            Assert.Equal(KinematicsMode.None, _repo.GetComponent<NavState>(entity).Mode);
            var grid = new global::CarKinem.Systems.SpatialHashSystem();
            var kinematics = new global::CarKinem.Systems.CarKinematicsSystem(_pool);
            for (int i = 0; i < 30; i++) { grid.Execute(_repo, 0.016f); kinematics.Execute(_repo, 0.016f); }
            Assert.InRange(((System.Numerics.Vector3)_repo.GetComponent<SimTransform>(entity).Position).Length(), 0f, 0.01f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2581</c> — a LATE answer for an OLDER move is not put on the newer one: a man given move 1 (to where he will stand) and then
        /// move 2 (15 m on) before move 1's path came back keeps waiting for move 2's own path — move 1's answer (a path ending at his feet) installs
        /// nothing and reports nothing (neither following nor unreachable); move 2's answer installs. 📌 Measured (of-platoon-attack, a probe): 48 of
        /// 794 answers landed on a newer move, and the follower latched arrival on the old path's first frame — the new move "Arrived" without a step.
        /// ⭐ And a RE-ASK of move 2 carries move 2's id, so its answer still installs after the re-ask. 🔴 Red-proofs: the stale check dropped ⇒ move 1's
        /// path is installed; the id by the world version (per request) ⇒ the re-ask's id differs.
        /// </summary>
        [Fact]
        public void CE2581_ALateAnswerForAnOlderMove_IsNotPutOnTheNewMove_ItsOwnAnswerIs()
        {
            _repo.RegisterEvent<PathfindingResultEvent>();
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(0f, 0.5f, 0f)));   // move 1: where he (about) stands
            _system.Execute(_repo, 0.016f);
            _repo.Bus.SwapBuffers();
            long first = _view.ReadEvents<PathfindingRequestEvent>()[0].RequestId;

            _repo.Tick();                                                              // a later frame
            _repo.SetComponent(entity, PathToPoint(2, new Vector3(0f, 15f, 0f)));     // move 2: 15 m on, before move 1's answer
            _system.Execute(_repo, 0.016f);
            _repo.Bus.SwapBuffers();
            long second = _view.ReadEvents<PathfindingRequestEvent>()[0].RequestId;
            Assert.NotEqual(first, second);
            // ⭐ a RE-ASK of move 2 while it waits (CE-11076) is the same move ⇒ the same id, so move 2's first answer still counts after it
            //   (📐 a per-request id made every answer of a busy solver stale: of-platoon-attack's men stood 60 s)
            _repo.Tick();
            Assert.Equal(second, PathRequests.FromIntent(_repo, entity, _repo.GetComponent<NavigationIntent>(entity), Vector3.Zero).RequestId);

            _repo.SetSingleton(new PathfindingBatchData { Results = new Fdp.Core.Collections.NativeArray<PathResult>(PathfindingBatchData.DefaultCapacity, Fdp.Core.Collections.Allocator.Persistent) });
            var install = new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathResponseSystem(new Fdp.Toolkit.Navigation.EngineBacked.EngineBackedPathRegistry(_pool));
            var materialize = new Fdp.Toolkit.Navigation.Systems.PathfindingResultMaterializationSystem();
            void Answer(long request, int handle, bool reachable)
            {
                _repo.Bus.Publish(new PathfindingResultEvent { RequestId = request, IsReachable = reachable, RouteHandle = handle, TotalDistanceMeters = 0.5f });
                _repo.Bus.SwapBuffers();
                install.Execute(_repo, 0.016f);
                materialize.Execute(_repo, 0.016f);
            }
            _pool.RegisterTrajectoryWithKey(new[] { new Vector2(0f, 0f), new Vector2(0f, 0.5f) }, 7);    // move 1's path: ends at his feet
            Answer(first, 7, reachable: true);
            Assert.Equal((KinematicsMode.None, 0), (_repo.GetComponent<NavState>(entity).Mode, _repo.GetComponent<NavState>(entity).TrajectoryId));   // still waiting for move 2's path
            Answer(first, 0, reachable: false);                                                              // a late "unreachable" for move 1
            Assert.Equal(NavigationResult.InProgress, _repo.GetComponent<NavigationStatus>(entity).Result);  // move 2 is not failed by it

            _pool.RegisterTrajectoryWithKey(new[] { new Vector2(0f, 0f), new Vector2(0f, 15f) }, 8);     // move 2's own path
            Answer(second, 8, reachable: true);
            Assert.Equal((KinematicsMode.CustomTrajectory, 8), (_repo.GetComponent<NavState>(entity).Mode, _repo.GetComponent<NavState>(entity).TrajectoryId));
            _repo.GetSingleton<PathfindingBatchData>().Results.Dispose();
        }

        /// <summary>⭐ <c>CE-2445</c> (RM-2, R-2129; docs/designs/vehicle-tactics/DESIGN_Checkpoint_And_Ramming.md §5b) — a RAMMING hull's move whose end is inside
        /// the 50 m run-in is driven STRAIGHT (no path request, <c>Direct</c>): it meets a weak barrier instead of steering round it. The same move 200 m out
        /// is planned; with the order OFF (or no order) it is planned. ✅ Red-proof: the run-in rule dropped ⇒ red.</summary>
        [Theory]
        [InlineData(30f, (byte)1, true)]
        [InlineData(200f, (byte)1, false)]
        [InlineData(30f, (byte)0, false)]
        public void CE2445_ARammingHull_InsideItsRunIn_DrivesStraight_ElsePlans(float metres, byte active, bool straight)
        {
            if (!_repo.IsComponentTypeRegistered<global::CarKinem.Core.RamOrder>()) _repo.RegisterComponent<global::CarKinem.Core.RamOrder>();
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, new global::CarKinem.Core.RamOrder { Active = active });
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(metres, 0f, 0f)));

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            Assert.Equal(straight ? 0 : 1, _view.ReadEvents<PathfindingRequestEvent>().Length);
            Assert.Equal(straight ? KinematicsMode.Direct : KinematicsMode.None, _repo.GetComponent<NavState>(entity).Mode);
            if (straight) Assert.Equal(5f, _repo.GetComponent<NavState>(entity).TargetSpeed);   // it drives at once, at the move's speed
        }

        /// <summary>⭐ CE-3026 — DirectPoint means STRAIGHT: no path request, the vehicle drives at once.</summary>
        [Fact]
        public void DirectPoint_DrivesStraight_PublishesNoPathRequest()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            var intent = PathToPoint(1, new Vector3(10f, 20f, 0f));
            intent.Mode = NavigationMode.DirectPoint;
            _repo.AddComponent(entity, intent);

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            Assert.Equal(0, _view.ReadEvents<PathfindingRequestEvent>().Length);
            Assert.Equal(KinematicsMode.Direct, _repo.GetComponent<NavState>(entity).Mode);
        }

        /// <summary>⭐ CE-3026 — the Brain's LocomotionChannel no longer drives the bridge: a MoveTo on the channel ALONE
        /// (no intent) plans nothing. On a cluster the channel never reaches this node (R-180), so planning from it was an
        /// editor-only path.</summary>
        [Fact]
        public void MoveTo_OnTheChannelAlone_IsNotPlanned()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            var ch = new LocomotionChannel { ActiveAction = NavigationConstants.ActionIdMoveTo, ActionInstanceId = 1 };
            unsafe
            {
                LocomotionChannel* pCh = &ch;
                *(MoveToParams*)pCh->Params = new MoveToParams { Destination = new Vector3(10f, 20f, 0f), Speed = 5f };
            }
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            Assert.Equal(0, _view.ReadEvents<PathfindingRequestEvent>().Length);
        }

        /// <summary>⭐ CE-3026 — the explicit layer and backend ride the intent (they used to ride only the channel).</summary>
        [Fact]
        public void PathToPoint_CarriesExplicitLayerAndBackend()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            var intent = PathToPoint(1, new Vector3(10f, 20f, 0f), (uint)NavLayerMask.Naval);
            intent.BackendForce = (byte)NavigationBackend.Navmesh;
            intent.RouteHandle  = 7;
            _repo.AddComponent(entity, intent);

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(1, events.Length);
            Assert.Equal((int)NavLayerMask.Naval, events[0].NavLayerMask);
            Assert.Equal(NavigationBackend.Navmesh, events[0].BackendForce);
            Assert.Equal(7, events[0].RouteHandle);
        }

        // ── The layer a request plans on (live run 2026-10-03) ───────────────────────

        /// <summary>
        /// 🔴 Found by the 2026-10-03 live run: every request left with <c>NavLayerMask = 0</c> ("all layers"), and the
        /// provider took the FIRST layer that found a path — the infantry mesh — so a tank hugged a building at infantry
        /// clearance. ⭐ A MoveTo with no explicit mask now plans on Vehicle for a <see cref="VehicleState"/> entity and on
        /// Infantry otherwise (design: one bit, defaulting from the agent profile).
        /// </summary>
        [Theory]
        [InlineData(true,  NavLayerMask.Vehicle)]
        [InlineData(false, NavLayerMask.Infantry)]
        public void MoveTo_WithNoExplicitLayer_PlansOnTheEntitysOwnLayer(bool isVehicle, NavLayerMask expected)
        {
            if (!_repo.IsComponentTypeRegistered<VehicleState>()) _repo.RegisterComponent<VehicleState>();
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            if (isVehicle) _repo.AddComponent(entity, new VehicleState());

            _repo.AddComponent(entity, PathToPoint(1, new Vector3(10f, 20f, 0f)));

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(1, events.Length);
            Assert.Equal((int)expected, events[0].NavLayerMask);
        }

        /// <summary>The rule's precedence: an explicit mask wins, then the agent profile's preferred layer, then the kind.</summary>
        [Fact]
        public void NavLayerSelection_Precedence_ExplicitThenProfileThenKind()
        {
            if (!_repo.IsComponentTypeRegistered<VehicleState>()) _repo.RegisterComponent<VehicleState>();
            if (!_repo.IsComponentTypeRegistered<NavAgentProfile>()) _repo.RegisterComponent<NavAgentProfile>();
            var e = _repo.CreateEntity();
            _repo.AddComponent(e, new VehicleState());
            Assert.Equal(NavLayerMask.Vehicle, NavLayerSelection.For(_repo, e, 0));
            _repo.AddComponent(e, new NavAgentProfile { PreferredLayerMask = (uint)NavLayerMask.Naval });
            Assert.Equal(NavLayerMask.Naval, NavLayerSelection.For(_repo, e, 0));
            Assert.Equal(NavLayerMask.Infantry, NavLayerSelection.For(_repo, e, (uint)NavLayerMask.Infantry));
        }

        /// <summary>
        /// ⭐⭐ CE-3112 (🔒 user, 2026-10-08: "Approved, go with class mapping") — the kind is the TKB's locomotion CLASS on
        /// <see cref="VehicleParams"/>, not the presence of <see cref="VehicleState"/>: SimHost infantry carries both, and the old
        /// rule planned every soldier on the 1.8 m vehicle mesh (no doorway admitted it — the bt-doors live run).
        /// </summary>
        [Fact]
        public void NavLayerSelection_MapsTheLocomotionClass_ASoldierWithVehicleStateIsInfantry()
        {
            if (!_repo.IsComponentTypeRegistered<VehicleState>()) _repo.RegisterComponent<VehicleState>();
            if (!_repo.IsComponentTypeRegistered<VehicleParams>()) _repo.RegisterComponent<VehicleParams>();
            var soldier = _repo.CreateEntity();
            _repo.AddComponent(soldier, new VehicleState());
            _repo.AddComponent(soldier, new VehicleParams { Class = VehicleClass.Pedestrian });
            Assert.Equal((NavLayerMask)((uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier), NavLayerSelection.For(_repo, soldier, 0));   // ⭐ CE-3721 — a person may take ladders (LT-4)

            foreach (var cls in new[] { VehicleClass.PersonalCar, VehicleClass.Truck, VehicleClass.Tank })
            {
                var v = _repo.CreateEntity();
                _repo.AddComponent(v, new VehicleState());
                _repo.AddComponent(v, new VehicleParams { Class = cls });
                // ⭐ CE-4369 — a tracked class (Tank) plans on the same vehicle layer, carrying the tracked modifier (woods priced, not closed)
                // ⭐ CE-3842 (DESIGN_Vehicles_In_Water VW-5) — and its WATER BAND from the class's fording default (no Locomotion here: wheeled 0.3 ⇒ band 1, tracked 1.0 ⇒ band 4)
                var expected = cls == VehicleClass.Tank
                    ? (NavLayerMask)((uint)NavLayerMask.Vehicle | NavLayerSelection.TrackedModifier | NavLayerSelection.BandBits(4)) : (NavLayerMask)((uint)NavLayerMask.Vehicle | NavLayerSelection.BandBits(1));
                Assert.Equal(expected, NavLayerSelection.For(_repo, v, 0));
            }
            Assert.Equal(NavLayerMask.Vehicle, NavLayerSelection.For(_repo, soldier, (uint)NavLayerMask.Vehicle));   // an explicit order still wins
        }

        // ── Test 2: PlanRoute carries the Brain-allocated RouteHandle ──────────────

        [Fact]
        public void PlanRoute_PublishesRequestWithBrainHandle()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationIntent { RouteHandle = 99 });
            _repo.AddComponent(entity, new NavigationStatus());

            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdPlanRoute,
                ActionInstanceId = 1,
            };
            unsafe
            {
                LocomotionChannel* pCh = &ch;
                *(PlanRouteParams*)pCh->Params = new PlanRouteParams
                {
                    Destination = new Vector3(5f, 5f, 0f),
                };
            }
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(1, events.Length);
            Assert.Equal(99, events[0].RouteHandle);
        }

        // ── Test 3: FollowPath with unknown handle writes FailedInvalidHandle ──────

        [Fact]
        public void FollowPath_UnknownHandle_SetsFailedInvalidHandle()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());

            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdFollowPath,
                ActionInstanceId = 1,
            };
            unsafe
            {
                LocomotionChannel* pCh = &ch;
                *(FollowPathParams*)pCh->Params = new FollowPathParams
                {
                    RouteHandle = 42,
                };
            }
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            var status = _repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(NavigationResult.FailedInvalidHandle, status.Result);
        }

        // ── Test 4: Same IntentId on consecutive ticks → no new event ─────────────

        [Fact]
        public void IdempotencyOnUnchangedIntentId()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, PathToPoint(1, new Vector3(1f, 1f, 0f)));

            // First tick: should publish event.
            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();
            // Drain the first-tick event so it does not bleed into the second read.
            _view.ReadEvents<PathfindingRequestEvent>();

            // Second tick: IntentId unchanged (even with the intent re-written) — bridge must NOT publish again.
            _repo.Tick();
            _repo.SetComponent(entity, PathToPoint(1, new Vector3(1f, 1f, 0f)));
            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events2 = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(0, events2.Length);
        }
    }

    // ── Crowd-side tests for NavigationIntentBridgeSystem (DD-Tests-Nav §4.3) ─────

    public sealed class NavigationIntentBridgeCrowdTests : IDisposable
    {
        private readonly EntityRepository _repo;
        private readonly FakeDtCrowdProvider _crowd;
        private readonly TrajectoryPoolManager _pool;
        private readonly NavigationIntentBridgeSystem _system;
        private readonly ISimulationView _view;

        public NavigationIntentBridgeCrowdTests()
        {
            _repo   = NavigationTestWorldFactory.Create();
            _repo.RegisterComponent<VehicleState>();
            _repo.RegisterEvent<PathfindingRequestEvent>();
            _crowd  = new FakeDtCrowdProvider();
            _pool   = new TrajectoryPoolManager();
            _system = new NavigationIntentBridgeSystem(_pool, _crowd);
            _view   = (ISimulationView)_repo;
        }

        public void Dispose() => _repo.Dispose();

        /// <summary>⭐ CE-3026 — a MoveTo reaches the vehicle side as a PathToPoint intent (what MoveToExecutor writes).</summary>
        private static NavigationIntent MoveToIntent(uint intentId, Vector2 dest, float speed = 5f) => new NavigationIntent
        {
            Mode             = NavigationMode.PathToPoint,
            IntentId         = intentId,
            FinalDestination = new Vector3(dest.X, dest.Y, 0f),
            ArrivalRadius    = 1f,
            TargetSpeed      = speed,
        };

        // ── Test 1: Humanoid MoveTo adds CrowdAgent tag ───────────────────────────

        [Fact]
        public void Humanoid_MoveTo_TagsCrowdAgent()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, MoveToIntent(1, new Vector2(10f, 0f)));

            _system.Execute(_repo, 0f);

            Assert.True(_repo.HasComponent<CrowdAgent>(entity),
                "Humanoid MoveTo should add CrowdAgent tag");
        }

        // ── Test 2: Humanoid MoveTo registers with crowd provider ─────────────────

        [Fact]
        public void Humanoid_MoveTo_RegistersWithCrowdProvider()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, MoveToIntent(1, new Vector2(10f, 0f)));

            _system.Execute(_repo, 0f);

            var api = (IFakeDtCrowdProviderTestApi)_crowd;
            Assert.Contains(entity.Index, api.RegisteredEntityIndices);
        }

        // ── Test 4: Wheeled MoveTo does NOT add CrowdAgent tag ────────────────────

        [Fact]
        public void Wheeled_MoveTo_NoCrowdTag()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, default(VehicleState)); // marks entity as wheeled
            _repo.AddComponent(entity, new NavState());
            _repo.AddComponent(entity, MoveToIntent(1, new Vector2(10f, 0f)));

            _system.Execute(_repo, 0f);

            Assert.False(_repo.HasComponent<CrowdAgent>(entity),
                "Wheeled MoveTo must not add CrowdAgent");
        }

        // ── Test 6: FollowRoute does NOT register with crowd ──────────────────────

        [Fact]
        public void FollowRoute_AnyMobility_NoCrowdTag()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdFollowRoute,
                ActionInstanceId = 1,
            };
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            Assert.False(_repo.HasComponent<CrowdAgent>(entity),
                "FollowRoute must not add CrowdAgent");
            var api = (IFakeDtCrowdProviderTestApi)_crowd;
            Assert.Empty(api.RegisteredEntityIndices);
        }

        // ── Test 7: PlanRoute does NOT register with crowd ────────────────────────

        [Fact]
        public unsafe void PlanRoute_NoFollowingStarted_NoCrowdRegistration()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdPlanRoute,
                ActionInstanceId = 1,
            };
            LocomotionChannel* pCh = &ch;
            *(PlanRouteParams*)pCh->Params = new PlanRouteParams { Destination = new Vector3(5f, 5f, 0f) };
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            Assert.False(_repo.HasComponent<CrowdAgent>(entity));
            var api = (IFakeDtCrowdProviderTestApi)_crowd;
            Assert.Empty(api.RegisteredEntityIndices);
        }

        // ── Test 9: FollowPath with valid pool handle does not fail ───────────────

        [Fact]
        public unsafe void FollowPath_LooksUpHandleInMusclePool_StartsFollowing()
        {
            // Pre-populate the trajectory pool with handle 42.
            _pool.RegisterTrajectoryWithKey(
                new Vector2[] { Vector2.Zero, Vector2.One }, key: 42);

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdFollowPath,
                ActionInstanceId = 1,
            };
            LocomotionChannel* pCh = &ch;
            *(FollowPathParams*)pCh->Params = new FollowPathParams { RouteHandle = 42 };
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            // With a valid handle, no FailedInvalidHandle should be written.
            var status = _repo.GetComponent<NavigationStatus>(entity);
            Assert.NotEqual(NavigationResult.FailedInvalidHandle, status.Result);
        }

        // ── Test 13: ReleasePath removes the handle from the trajectory pool ──────

        [Fact]
        public unsafe void ReleasePath_FreesMusclePoolEntry()
        {
            _pool.RegisterTrajectoryWithKey(
                new Vector2[] { Vector2.Zero, Vector2.One }, key: 77);

            Assert.True(_pool.TryGetTrajectory(77, out _));

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationCorridorMuscle());
            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdReleasePath,
                ActionInstanceId = 1,
            };
            LocomotionChannel* pCh = &ch;
            *(ReleasePathParams*)pCh->Params = new ReleasePathParams { RouteHandle = 77 };
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            Assert.False(_pool.TryGetTrajectory(77, out _),
                "ReleasePath should remove handle 77 from the trajectory pool");
        }

        // ── Test 14: ReleasePath does NOT halt movement ───────────────────────────

        [Fact]
        public unsafe void ReleasePath_DoesNotStopMovement()
        {
            _pool.RegisterTrajectoryWithKey(
                new Vector2[] { Vector2.Zero, Vector2.One }, key: 88);

            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationIntent { Mode = NavigationMode.DirectPoint });
            _repo.AddComponent(entity, new NavState { Mode = KinematicsMode.Direct, TargetSpeed = 5f });
            _repo.AddComponent(entity, new NavigationCorridorMuscle());
            var ch = new LocomotionChannel
            {
                ActiveAction     = NavigationConstants.ActionIdReleasePath,
                ActionInstanceId = 1,
            };
            LocomotionChannel* pCh = &ch;
            *(ReleasePathParams*)pCh->Params = new ReleasePathParams { RouteHandle = 88 };
            _repo.AddComponent(entity, ch);

            _system.Execute(_repo, 0f);

            // NavState.Mode must still be Direct — release does not stop movement.
            var nav = _repo.GetComponent<NavState>(entity);
            Assert.Equal(KinematicsMode.Direct, nav.Mode);
        }

        // ── Test 15: Changed IntentId triggers re-routing ────────────────

        [Fact]
        public void IntentIdChange_TriggersRouting()
        {
            var entity = _repo.CreateEntity();
            _repo.AddComponent(entity, new SimTransform { Position = Vector3.Zero });
            _repo.AddComponent(entity, new NavigationStatus());
            _repo.AddComponent(entity, MoveToIntent(1, new Vector2(10f, 0f)));

            // First tick publishes one event.
            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();
            _view.ReadEvents<PathfindingRequestEvent>(); // drain first event

            // Change IntentId to trigger new routing on second tick.
            _repo.Tick();
            _repo.SetComponent(entity, MoveToIntent(2, new Vector2(20f, 0f)));

            _system.Execute(_repo, 0f);
            _repo.Bus.SwapBuffers();

            var events = _view.ReadEvents<PathfindingRequestEvent>();
            Assert.Equal(1, events.Length);
        }
    }
}
