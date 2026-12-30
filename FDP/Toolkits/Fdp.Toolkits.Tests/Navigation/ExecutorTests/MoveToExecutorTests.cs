using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Core;
using Fbt;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Executors;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests.ExecutorTests
{
    /// <summary>
    /// Unit tests for the refactored CQRS <see cref="MoveToExecutor"/> (MOD1-P1T2).
    /// <para>
    /// The executor is a pure observer of <see cref="NavigationStatus"/>.
    /// It has no physics awareness: no geo conversion, no NavState, no SimTransform reads.
    /// </para>
    /// </summary>
    public class MoveToExecutorTests
    {
        // ── Helpers ──────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Creates a world and an entity equipped for CQRS MoveToExecutor tests.
        /// </summary>
        private static (EntityRepository world, Entity entity, LocomotionChannel channel)
            BuildWorld(Vector2 destination, float arrivalRadius, float speed,
                       uint existingIntentId = 0)
        {
            var world  = NavigationTestWorldFactory.Create();
            var entity = world.CreateEntity();

            world.AddComponent(entity, new NavigationIntent { IntentId = existingIntentId });
            world.AddComponent(entity, new NavigationStatus());
            world.AddComponent(entity, new LocomotionChannel());

            var channel = world.GetComponent<LocomotionChannel>(entity);
            channel.ActiveAction = NavigationConstants.ActionIdMoveTo;

            unsafe
            {
                var p = new MoveToParams
                {
                    Destination   = new Vector3(destination.X, destination.Y, 0f),
                    ArrivalRadius = arrivalRadius,
                    Speed         = speed,
                    LayerMask     = (uint)NavLayerMask.Vehicle,
                    BackendForce  = (byte)NavigationBackend.Navmesh,
                };
                Unsafe.Write(Unsafe.AsPointer(ref channel.Params[0]), p);
            }

            world.SetComponent(entity, channel);
            channel = world.GetComponent<LocomotionChannel>(entity);
            return (world, entity, channel);
        }

        // ── Test 1: OnEnter increments IntentId and writes Intent ────────────────────────────────

        /// <summary>
        /// MOD1-P1T2 T2: <see cref="MoveToExecutor.OnEnter"/> must increment
        /// <see cref="NavigationIntent.IntentId"/>, set Mode to PathToPoint (CE-3026: a MoveTo is PLANNED), and copy the
        /// raw Cartesian destination directly — no geo conversion.
        /// </summary>
        [Fact]
        public void MoveToExecutor_OnEnter_WritesNavigationIntentWithIncrementedId()
        {
            var destination = new Vector2(300f, 150f);
            var (world, entity, channel) = BuildWorld(destination, arrivalRadius: 5f, speed: 15f,
                                                      existingIntentId: 5);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);

            Assert.Equal(6u, intent.IntentId);                        // incremented from 5
            Assert.Equal(NavigationMode.PathToPoint, intent.Mode);    // ⭐ CE-3026 — planned, never straight
            Assert.Equal((uint)NavLayerMask.Vehicle, intent.LayerMask);              // ⭐ rides the intent across the wire
            Assert.Equal((byte)NavigationBackend.Navmesh, intent.BackendForce);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(destination.X, destination.Y, 0f), intent.FinalDestination); // raw Cartesian copy
            Assert.Equal(15f, intent.TargetSpeed);
            Assert.Equal(5f,  intent.ArrivalRadius);
            Assert.Equal(NodeStatus.Running, channel.Status);
        }

        /// <summary>
        /// ⭐⭐ CE-3733 — a move that names NO layer mask carries the man's OWN authored profile (<see cref="NavAgentProfile.PreferredLayerMask"/>) on its intent, so the permission
        /// reaches whichever node plans (📐 lt-trench-climb-out on a split cluster: the profile lives on the brain, the SimHost planned without the climb ⇒ FailedUnreachable);
        /// a move that names one keeps it. 🔴 Red-proof: copy p.LayerMask alone ⇒ the profile's mask is lost.
        /// </summary>
        [Fact]
        public unsafe void CE3733_AMoveWithNoMask_CarriesTheMansOwnProfileMask_AMaskedMoveKeepsItsOwn()
        {
            const uint climb = (uint)NavLayerMask.Infantry | NavLayerSelection.ClimbModifier;
            var (world, entity, channel) = BuildWorld(new Vector2(10f, 0f), 0.5f, 1.5f);
            world.AddComponent(entity, new NavAgentProfile { PreferredLayerMask = climb });
            var p = new MoveToParams { Destination = new Vector3(10f, 0f, 2f), Speed = 1.5f };   // no mask
            MoveToExecutor.WriteIntent(world, entity, in p);
            Assert.Equal(climb, world.GetComponent<NavigationIntent>(entity).LayerMask);
            p.LayerMask = (uint)NavLayerMask.Vehicle;
            MoveToExecutor.WriteIntent(world, entity, in p);
            Assert.Equal((uint)NavLayerMask.Vehicle, world.GetComponent<NavigationIntent>(entity).LayerMask);
        }

        // ── CE-13309 (G1): off the road net — drive our own path onto it, THEN hand over ────────────

        /// <summary>A road along y = 50; a lane takes a vehicle within 10 m.</summary>
        private sealed class RoadAlongY50 : Fdp.Toolkit.Terrain.IRoadNetSnap
        {
            public bool TryRoadStart(Vector2 at, Vector2 toward, out Vector2 road, out float snapMetres)
            {
                snapMetres = 10f;
                road = new Vector2(at.X, 50f);
                return MathF.Abs(at.Y - 50f) > 10f;
            }
        }

        /// <summary>
        /// ⭐ CE-13309 (📄 DESIGN_City_Pattern_Of_Life.md §8.1.1) — an in-traffic move from off the net first goes to the road point on our own path; the Traffic
        /// intent is written only on arrival there (or when that leg fails). On the net it is handed over at once; the far end's drive-on never snaps again.
        /// 🔴 Red-proof: skip the drive-on in WriteIntent ⇒ Mode is Traffic from the bay.
        /// </summary>
        [Fact]
        public unsafe void CE13309_InTrafficFromOffTheNet_DrivesToTheRoadFirst_ThenHandsOver()
        {
            foreach (var legResult in new[] { NavigationResult.Arrived, NavigationResult.FailedUnreachable })
            {
                var (world, entity, channel) = BuildWorld(new Vector2(300f, 60f), arrivalRadius: 8f, speed: 15f);
                var terrain = new Fdp.Toolkit.Terrain.TerrainWorld();
                terrain.AttachRoadNet(new RoadAlongY50());
                world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
                world.SetSingletonManaged(terrain);
                if (!world.IsComponentTypeRegistered<SimTransform>()) world.RegisterComponent<SimTransform>();
                world.AddComponent(entity, new SimTransform { Position = new Vector3(0f, 0f, 0f), Rotation = Quaternion.Identity });
                ref var p = ref Unsafe.AsRef<MoveToParams>(Unsafe.AsPointer(ref channel.Params[0]));
                p.Flags = NavigationConstants.WithRoadUse(0, RoadUse.InTrafficPriority);
                world.SetComponent(entity, channel);
                var executor = new MoveToExecutor();

                executor.OnEnter(entity, ref channel, world);
                var leg = world.GetComponent<NavigationIntent>(entity);
                Assert.Equal(NavigationMode.PathToPoint, leg.Mode);
                Assert.Equal<Vector3>(new Vector3(0f, 50f, 0f), leg.FinalDestination);
                Assert.Equal(5f, leg.ArrivalRadius);   // half the snap radius, so the arrival is near enough a lane

                world.SetComponent(entity, new SimTransform { Position = new Vector3(0f, 48f, 0f), Rotation = Quaternion.Identity });
                world.SetComponent(entity, new NavigationStatus { IntentId = leg.IntentId, Result = legResult });
                executor.Execute(entity, ref channel, world, 0.1f);
                var handed = world.GetComponent<NavigationIntent>(entity);
                Assert.Equal(NodeStatus.Running, channel.Status);
                Assert.Equal(NavigationMode.Traffic, handed.Mode);
                Assert.Equal<Vector3>(new Vector3(300f, 60f, 0f), handed.FinalDestination);
                Assert.True(handed.IntentId > leg.IntentId);

                // the far end (CE-9020) — SUMO ends short, still off the net: our own path to the destination, no second access leg
                world.SetComponent(entity, new SimTransform { Position = new Vector3(200f, 0f, 0f), Rotation = Quaternion.Identity });
                world.SetComponent(entity, new NavigationStatus { IntentId = handed.IntentId, Result = NavigationResult.Arrived });
                executor.Execute(entity, ref channel, world, 0.1f);
                var far = world.GetComponent<NavigationIntent>(entity);
                Assert.Equal(NavigationMode.PathToPoint, far.Mode);
                Assert.Equal<Vector3>(new Vector3(300f, 60f, 0f), far.FinalDestination);

                // on the net: handed over at once
                world.SetComponent(entity, new SimTransform { Position = new Vector3(0f, 55f, 0f), Rotation = Quaternion.Identity });
                executor.OnEnter(entity, ref channel, world);
                Assert.Equal(NavigationMode.Traffic, world.GetComponent<NavigationIntent>(entity).Mode);
            }
        }

        // ── Test 2: Execute returns Success when status is Arrived ────────────────────────────────

        /// <summary>
        /// MOD1-P1T2 T3: When <see cref="NavigationStatus.Result"/> is Arrived and the
        /// intent IDs match, <see cref="MoveToExecutor.Execute"/> must set channel status
        /// to Success.
        /// </summary>
        /// <summary>⭐ AQ93 R-4023 — a move "in traffic" (<see cref="RoadUse.InTraffic"/> in the flags) hands the vehicle to SUMO:
        /// the intent asks <see cref="NavigationMode.Traffic"/>, not a path; any other road use still plans one.</summary>
        [Fact]
        public void MoveToExecutor_InTraffic_AsksTrafficMode_OtherRoadUsesPlan()
        {
            foreach (var (use, mode) in new[] { (Fdp.Toolkit.Navigation.RoadUse.InTraffic, NavigationMode.Traffic), (Fdp.Toolkit.Navigation.RoadUse.InTrafficPriority, NavigationMode.Traffic), (Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, NavigationMode.PathToPoint) })   // ⭐ CE-9000: the escort (beacon on) is handed over too
            {
                var (world, entity, channel) = BuildWorld(new Vector2(300f, 150f), arrivalRadius: 5f, speed: 15f);
                unsafe
                {
                    ref var p = ref Unsafe.AsRef<MoveToParams>(Unsafe.AsPointer(ref channel.Params[0]));
                    p.Flags = (byte)(((int)use << NavigationConstants.FlagShiftRoadUse) & NavigationConstants.FlagMaskRoadUse);
                }

                new MoveToExecutor().OnEnter(entity, ref channel, world);

                Assert.Equal(mode, world.GetComponent<NavigationIntent>(entity).Mode);
            }
        }

        [Fact]
        public void MoveToExecutor_Execute_ReturnsSuccessWhenStatusArrived()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 5);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            // IntentId is now 6 after OnEnter. Set status with matching id.
            var intent = world.GetComponent<NavigationIntent>(entity);
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId = intent.IntentId,
                Result   = NavigationResult.Arrived,
            });

            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Success, channel.Status);
        }

        /// <summary>⭐ <c>CE-9020</c> (mode 1 → 2) — a move handed to the traffic whose traffic leg ARRIVED short of the destination (SUMO took it
        /// only to the nearest road point, or not at all) goes on as our own path (road use stepped down: in-traffic → Prefer, the escort's
        /// priority → kept, on our own path: CE-3918), and the channel keeps Running; a leg that ended within the traffic arrival slack is a real arrival.
        /// 🔴 Red-proof: drop <c>TryDriveOn</c> ⇒ Success 70 m short ⇒ red.</summary>
        [Theory]
        [InlineData(RoadUse.InTraffic, 30f, RoadUse.Prefer)]
        [InlineData(RoadUse.InTrafficPriority, 30f, RoadUse.InTrafficPriority)]   // ⭐ CE-3918 — priority kept: the beacon stays on
        [InlineData(RoadUse.InTraffic, 100f - NavigationConstants.TrafficArrivalSlackMetres + 1f, RoadUse.Unspecified)]   // arrived
        public void CE9020_ATrafficLegThatEndedShort_DrivesOnAsOurOwnPath(RoadUse use, float endedAtX, RoadUse drivesOn)
        {
            var (world, entity, channel) = BuildWorld(new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f);
            unsafe
            {
                ref var p = ref Unsafe.AsRef<MoveToParams>(Unsafe.AsPointer(ref channel.Params[0]));
                p.Flags = NavigationConstants.WithRoadUse(0, use);
            }
            world.AddComponent(entity, new SimTransform { Position = new Vector3(endedAtX, 0f, 0f), Rotation = Quaternion.Identity });
            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);
            uint traffic = world.GetComponent<NavigationIntent>(entity).IntentId;
            world.SetComponent(entity, new NavigationStatus { IntentId = traffic, Result = NavigationResult.Arrived });

            executor.Execute(entity, ref channel, world, 0.016f);

            var intent = world.GetComponent<NavigationIntent>(entity);
            if (drivesOn == RoadUse.Unspecified)
            {
                Assert.Equal(NodeStatus.Success, channel.Status);
                return;
            }
            Assert.Equal(NodeStatus.Running, channel.Status);
            Assert.Equal(traffic + 1, intent.IntentId);
            Assert.Equal(NavigationMode.PathToPoint, intent.Mode);
            Assert.Equal(drivesOn, NavigationConstants.RoadUseOf(intent.Flags));
            Assert.Equal(100.0, (double)intent.FinalDestination.X, 3);
            Assert.Equal(0.0, (double)intent.FinalDestination.Y, 3);

            world.SetComponent(entity, new NavigationStatus { IntentId = intent.IntentId, Result = NavigationResult.Arrived });
            world.GetComponentRW<SimTransform>(entity).Position = new Vector3(98f, 0f, 0f);
            executor.Execute(entity, ref channel, world, 0.016f);
            Assert.Equal(NodeStatus.Success, channel.Status);   // our own leg arrived: the move is done
        }

        // ── Test 3: Execute ignores stale status ──────────────────────────────────────────────────

        /// <summary>
        /// MOD1-P1T2 T4: When <see cref="NavigationStatus.IntentId"/> does not match
        /// <see cref="NavigationIntent.IntentId"/>, the executor must keep Running
        /// (status is stale from a prior command).
        /// </summary>
        [Fact]
        public void MoveToExecutor_Execute_IgnoresStaleStatus()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 5);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);  // IntentId becomes 6

            // Write a status for an OLD intent id (stale).
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId = 3,                               // stale — does not match 6
                Result   = NavigationResult.Arrived,
            });

            // Channel was set to Running by OnEnter. It must stay Running after Execute.
            var statusBefore = channel.Status;
            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Running, channel.Status);
            Assert.Equal(statusBefore, channel.Status);   // unchanged
        }

        // ── Test 4: Execute returns Failure when status is FailedBlocked ──────────────────────────

        /// <summary>
        /// MOD1-P1T2 T5: When <see cref="NavigationStatus.Result"/> is FailedBlocked (or
        /// FailedUnreachable) the executor must set channel status to Failure.
        /// </summary>
        [Fact]
        public void MoveToExecutor_Execute_ReturnsFailureWhenBlocked()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 5);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId = intent.IntentId,
                Result   = NavigationResult.FailedBlocked,
            });

            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Failure, channel.Status);
        }

        // ── Test 5: OnExit clears NavigationIntent ────────────────────────────────────────────────

        /// <summary>
        /// After <see cref="MoveToExecutor.OnExit"/> the entity's
        /// <see cref="NavigationIntent.Mode"/> must be cleared to stop the Muscle layer.
        /// <see cref="NavigationIntent.TargetSpeed"/> must be zeroed.
        /// </summary>
        [Fact]
        public void MoveToExecutor_OnExit_ClearsNavigationIntent()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(50f, 0f), arrivalRadius: 1f, speed: 10f);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            // Verify OnEnter set Mode and speed.
            var intentAfterEnter = world.GetComponent<NavigationIntent>(entity);
            Assert.Equal(NavigationMode.PathToPoint, intentAfterEnter.Mode);
            Assert.Equal(10f, intentAfterEnter.TargetSpeed);

            executor.OnExit(entity, ref channel, world);

            var intentAfterExit = world.GetComponent<NavigationIntent>(entity);
            Assert.Equal(NavigationMode.None, intentAfterExit.Mode);
            Assert.Equal(0f, intentAfterExit.TargetSpeed);
            Assert.Equal(intentAfterEnter.IntentId + 1, intentAfterExit.IntentId);
        }

        // ── Test 6: Execute returns Failure when FailedUnreachable ───────────────────────────────

        [Fact]
        public void MoveToExecutor_Execute_ReturnsFailureWhenUnreachable()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 0);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId = intent.IntentId,
                Result   = NavigationResult.FailedUnreachable,
            });

            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Failure, channel.Status);
        }
        // ── Test 7: RouteHandle defaults to 0 when not provided ──────────────────────────────────

        private static (EntityRepository world, Entity entity, LocomotionChannel channel)
            BuildWorldWithHandle(Vector2 destination, float arrivalRadius, float speed,
                                 int routeHandle, uint existingIntentId = 0)
        {
            var world  = NavigationTestWorldFactory.Create();
            var entity = world.CreateEntity();

            world.AddComponent(entity, new NavigationIntent { IntentId = existingIntentId });
            world.AddComponent(entity, new NavigationStatus());
            world.AddComponent(entity, new LocomotionChannel());

            var channel = world.GetComponent<LocomotionChannel>(entity);
            channel.ActiveAction = NavigationConstants.ActionIdMoveTo;

            unsafe
            {
                var p = new MoveToParams
                {
                    Destination   = new Vector3(destination.X, destination.Y, 0f),
                    ArrivalRadius = arrivalRadius,
                    Speed         = speed,
                    RouteHandle   = routeHandle,
                };
                Unsafe.Write(Unsafe.AsPointer(ref channel.Params[0]), p);
            }

            world.SetComponent(entity, channel);
            channel = world.GetComponent<LocomotionChannel>(entity);
            return (world, entity, channel);
        }

        /// <summary>
        /// DD-Tests-Nav §4.5 row 2: MoveTo_DefaultHandle_IsZero.
        /// When <see cref="MoveToParams.RouteHandle"/> is 0 (fire-and-forget),
        /// <see cref="NavigationIntent.RouteHandle"/> must also be 0 after OnEnter.
        /// </summary>
        [Fact]
        public void MoveToExecutor_OnEnter_DefaultRouteHandle_IsZero()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);
            Assert.Equal(0, intent.RouteHandle);
        }

        // ── Test 8: Explicit RouteHandle is passed through ────────────────────────────────────────

        /// <summary>
        /// DD-Tests-Nav §4.5 row 3: MoveTo_ExplicitHandle_PassedThrough.
        /// When <see cref="MoveToParams.RouteHandle"/> is non-zero, the same value must
        /// appear in <see cref="NavigationIntent.RouteHandle"/> after OnEnter.
        /// </summary>
        [Fact]
        public void MoveToExecutor_OnEnter_ExplicitRouteHandle_PassedThrough()
        {
            const int handle = 42;
            var (world, entity, channel) = BuildWorldWithHandle(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, routeHandle: handle);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);
            Assert.Equal(handle, intent.RouteHandle);
        }

        // ── Test 9: Arrived emits MoveCompletedEvent ──────────────────────────────────────────────

        /// <summary>
        /// When <see cref="NavigationStatus.Result"/> is Arrived, <see cref="MoveToExecutor"/>
        /// must publish <see cref="MoveCompletedEvent"/> with Reason=Arrived and the route handle.
        /// </summary>
        [Fact]
        public void MoveToExecutor_Execute_Arrived_EmitsMoveCompletedEvent()
        {
            const int handle = 7;
            var (world, entity, channel) = BuildWorldWithHandle(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f,
                routeHandle: handle, existingIntentId: 0);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            var intent = world.GetComponent<NavigationIntent>(entity);
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId    = intent.IntentId,
                Result      = NavigationResult.Arrived,
                RouteHandle = handle,
            });

            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Success, channel.Status);

            // Verify the event.
            world.Bus.SwapBuffers();
            var events = world.Bus.Read<MoveCompletedEvent>().ToArray();
            Assert.Single(events);
            Assert.Equal(entity,                   events[0].Target);
            Assert.Equal(NavigationResult.Arrived, events[0].Reason);
            Assert.Equal(handle,                   events[0].RouteHandle);
        }

        // ── Test 10: BTreeInstanceIdBump abandons current move ────────────────────────────────────

        /// <summary>
        /// DD-Tests-Nav §4.5 row 14: BTreeInstanceIdBump_AbandonsCurrentMove.
        /// After OnExit + new OnEnter (new BTree instance), stale <see cref="NavigationStatus"/>
        /// from the prior command must be ignored and the channel must remain Running.
        /// </summary>
        [Fact]
        public void MoveToExecutor_BTreeInstanceIdBump_AbandonsCurrentMove()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(50f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 0);

            var executor = new MoveToExecutor();

            // First BTree instance: OnEnter -> IntentId = 1.
            executor.OnEnter(entity, ref channel, world);
            var firstIntentId = world.GetComponent<NavigationIntent>(entity).IntentId;

            // Simulate Muscle writing a status for the first instance.
            world.SetComponent(entity, new NavigationStatus
            {
                IntentId = firstIntentId,
                Result   = NavigationResult.Arrived,
            });

            // BTree abandons the node: OnExit bumps IntentId to 2.
            executor.OnExit(entity, ref channel, world);

            // Second BTree instance: OnEnter -> IntentId = 3.
            channel = world.GetComponent<LocomotionChannel>(entity);
            channel.ActiveAction = NavigationConstants.ActionIdMoveTo;
            world.SetComponent(entity, channel);
            channel = world.GetComponent<LocomotionChannel>(entity);
            executor.OnEnter(entity, ref channel, world);

            // Status still carries IntentId=1 (stale from first instance).
            // Execute must ignore it and keep Running.
            executor.Execute(entity, ref channel, world, 0.016f);

            Assert.Equal(NodeStatus.Running, channel.Status);
        }

        // ── Test 5: a BRAIN-ONLY entity has no NavigationStatus at all (CE-229) ──────────────────

        /// <summary>
        /// ⭐⭐ <c>CE-229</c> — <b>a missing <see cref="NavigationStatus"/> must keep Running, not throw.</b>
        ///
        /// <para>
        /// 📐 <b>The live crash this reproduces.</b> <c>NavigationStatus</c> is written by the MUSCLE
        /// layer. This executor runs on the BRAIN, so an entity with no muscle tier never has one — a
        /// platoon commander carries <c>NavigationIntent</c> but not <c>NavigationStatus</c>. Giving it a
        /// <c>MoveToLocation</c> mission task made <c>GetComponent</c> throw, the exception escaped
        /// <c>ModuleHostKernel.UpdateInternal</c>, and the entire host process died — measured on the live
        /// editor <c>2026-09-08</c>, <c>"Unhandled exception … Entity Entity(0, v1) missing
        /// NavigationStatus"</c> followed by <c>Aborted</c>.
        /// </para>
        ///
        /// <para>
        /// ⭐ <b>Keeping Running is not a new policy — it is the policy the test above already asserts.</b>
        /// A stale status means "the muscle layer has not caught up"; an absent one is that same condition
        /// one step earlier. <c>HillAttackCommanderNodes</c> already treats a missing
        /// <c>NavigationStatus</c> exactly this way. This executor was the outlier that threw.
        /// </para>
        ///
        /// <para>
        /// ⛔ It must NOT report Success: an absent report is not an arrival, and a behaviour waiting on
        /// this node has to keep waiting. That is the half a bare "does not throw" assertion would miss,
        /// so both are asserted.
        /// </para>
        /// </summary>
        [Fact]
        public void MoveToExecutor_Execute_KeepsRunningWhenTheEntityHasNoNavigationStatus()
        {
            var (world, entity, channel) = BuildWorld(
                new Vector2(100f, 0f), arrivalRadius: 5f, speed: 10f, existingIntentId: 5);

            var executor = new MoveToExecutor();
            executor.OnEnter(entity, ref channel, world);

            // The brain-only shape: NavigationIntent stays (OnEnter wrote it), NavigationStatus is gone
            // because no muscle layer ever reports for this entity.
            world.RemoveComponent<NavigationStatus>(entity);
            Assert.False(world.HasComponent<NavigationStatus>(entity));

            executor.Execute(entity, ref channel, world, 0.016f);   // must not throw

            Assert.Equal(NodeStatus.Running, channel.Status);
        }
    }
}

