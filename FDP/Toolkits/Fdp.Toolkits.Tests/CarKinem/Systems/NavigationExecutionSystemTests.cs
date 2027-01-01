using System.Numerics;
using CarKinem.Core;
using CarKinem.Systems;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Xunit;

using NavMode   = Fdp.Toolkit.Navigation.NavigationMode;
using NavResult = Fdp.Toolkit.Navigation.NavigationResult;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// Unit tests for <see cref="NavigationExecutionSystem"/> (MOD1-P1T4).
    /// Verifies the CQRS Muscle-layer status writer: arrival detection, frustration
    /// detection, and per-intent-id reset logic.
    /// </summary>
    public class NavigationExecutionSystemTests
    {
        /// <summary>⭐ CE-11057 — the frames at this file's 0.016 s step that reach the watchdog's 2 s rule (it decides in seconds, not frames).</summary>
        private static readonly int FrustrationFrames = (int)System.MathF.Ceiling(NavigationExecutionSystem.FrustrationLimitSeconds / 0.016f);

        // ── Helpers ──────────────────────────────────────────────────────────────────────────────

        private static EntityRepository CreateWorld()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<NavigationIntent>();
            repo.RegisterComponent<NavigationStatus>();
            repo.RegisterComponent<FrustrationTicks>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });
            return repo;
        }

        private static Entity AddNavigatingEntity(
            EntityRepository repo,
            Vector2 position,
            Vector2 destination,
            float arrivalRadius,
            float velocityX = 0f,
            float velocityY = 0f,
            uint intentId   = 1)
        {
            var entity = repo.CreateEntity();

            repo.AddComponent(entity, new SimTransform
            {
                Position = new Vector3(position.X, position.Y, 0f),
                Rotation = Quaternion.Identity,
            });
            repo.AddComponent(entity, new SimVelocity
            {
                Linear = new Vector3(velocityX, velocityY, 0f),
            });
            repo.AddComponent(entity, new NavigationIntent
            {
                Mode             = NavMode.DirectPoint,
                FinalDestination = new Vector3(destination.X, destination.Y, 0f),
                ArrivalRadius    = arrivalRadius,
                TargetSpeed      = 15f,
                IntentId         = intentId,
            });
            repo.AddComponent(entity, new NavigationStatus
            {
                IntentId = intentId,   // matching → no reset on first tick
                Result   = NavResult.InProgress,
            });
            repo.AddComponent(entity, new FrustrationTicks { Ticks = 0 });
            return entity;
        }

        // ── Test 1: Arrival ───────────────────────────────────────────────────────────────────────

        /// <summary>
        /// MOD1-P1T4 T1: When the entity's XY position is within <c>ArrivalRadius</c> of the
        /// target, <see cref="NavigationStatus.Result"/> must become
        /// <see cref="NavigationResult.Arrived"/>.
        /// </summary>
        [Fact]
        public void NavigationExecution_WritesArrivedWhenEntityReachesTarget()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            // Entity is placed 3 m from target; radius is 5 m → within threshold.
            var entity = AddNavigatingEntity(repo,
                position:     new Vector2(97f, 0f),
                destination:  new Vector2(100f, 0f),
                arrivalRadius: 5f,
                velocityX:    0f);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(NavResult.Arrived, status.Result);
        }

        // ── Test 2: Frustration / stuck ───────────────────────────────────────────────────────────

        /// <summary>
        /// MOD1-P1T4 T2: When the entity's speed stays below
        /// <see cref="NavigationExecutionSystem.FrustrationSpeedThreshold"/> for more than
        /// <see cref="NavigationExecutionSystem.FrustrationTickLimit"/> ticks,
        /// the status must become <see cref="NavigationResult.FailedBlocked"/>.
        /// </summary>
        [Fact]
        public void NavigationExecution_WritesFailedWhenEntityStuck()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            // Entity at origin; destination far away; speed = 0 → stuck every tick.
            var entity = AddNavigatingEntity(repo,
                position:     Vector2.Zero,
                destination:  new Vector2(1000f, 0f),
                arrivalRadius: 5f,
                velocityX:    0f);

            // Run FrustrationTickLimit + 2 ticks.
            NavigationResult? lastResult = null;
            for (int i = 0; i <= FrustrationFrames + 1; i++)
            {
                system.Execute(repo, 0.016f);
                lastResult = repo.GetComponent<NavigationStatus>(entity).Result;
                if (lastResult == NavResult.FailedBlocked)
                    break;
            }

            Assert.Equal(NavResult.FailedBlocked, lastResult);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11057</c> — the frustration rule is the design's 2 SECONDS (Navigation v2 N2), whatever the frame: at a live ~7.5 ms step a mover held
        /// under the speed rule for 1.5 s is NOT blocked (it was at 120 frames = 0.9 s), and it is after ~2 s; at the fixed 1/60 s step it still trips on
        /// frame 121, as before. 📌 <c>fl-napalm-strike</c> live: the Late Man squeezing past a parked car was failed Blocked in under a second.
        /// 🔴 Red-proof: the guard back on <c>Ticks &gt; FrustrationTickLimit</c> ⇒ blocked at 0.9 s ⇒ red.
        /// </summary>
        [Fact]
        public void CE11057_TheFrustrationRule_IsTwoSeconds_AtAnyStep()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();
            var live = AddNavigatingEntity(repo, position: Vector2.Zero, destination: new Vector2(1000f, 0f), arrivalRadius: 5f, velocityX: 0f, intentId: 1);
            const float LiveDt = 0.0075f;
            for (int i = 0; i < 200; i++) system.Execute(repo, LiveDt);                         // 1.5 s
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(live).Result);
            for (int i = 0; i < 80; i++) system.Execute(repo, LiveDt);                          // 2.1 s
            Assert.Equal(NavResult.FailedBlocked, repo.GetComponent<NavigationStatus>(live).Result);

            using var fixedRepo = CreateWorld();
            var fixedStep = AddNavigatingEntity(fixedRepo, position: Vector2.Zero, destination: new Vector2(1000f, 0f), arrivalRadius: 5f, velocityX: 0f, intentId: 1);
            int frame = 0;
            while (fixedRepo.GetComponent<NavigationStatus>(fixedStep).Result == NavResult.InProgress && frame < 500) { system.Execute(fixedRepo, 1f / 60f); frame++; }
            Assert.Equal(NavigationExecutionSystem.FrustrationTickLimit + 1, frame);           // the same frame as the frame count gave
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11076</c> ③ — a point move WAITING for its first path (the bridge holds it: mode None, speed 0, no trajectory) is not frustrated: at 2.5 s
        /// it is still InProgress (it was <c>FailedBlocked</c> at 2 s — 📌 stechovice-battle live, every vehicle move whose answer the timed-out solver lost);
        /// it re-asks the solver every <see cref="NavigationExecutionSystem.PathRetrySeconds"/>; it fails (unreachable, logged as no answer) only after
        /// <see cref="NavigationExecutionSystem.PathWaitLimitSeconds"/>. Once it HAS a path, standing still is blocked after 2 s as before.
        /// 🔴 Red-proof: drop the <c>AwaitingPath</c> branch ⇒ FailedBlocked at 2 s ⇒ red; drop the re-ask ⇒ 0 retries ⇒ red.
        /// </summary>
        [Fact]
        public void CE11076_AMoveWaitingForItsFirstPath_IsNotBlocked_ItReAsks_AndFailsOnlyAtTheLimit()
        {
            using var repo = CreateWorldWithNavState();
            repo.RegisterEvent<PathfindingRequestEvent>();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            var system = new NavigationExecutionSystem();
            var e = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f);
            var intent = repo.GetComponent<NavigationIntent>(e);
            intent.Mode = NavMode.PathToPoint;
            repo.SetComponent(e, intent);
            repo.SetComponent(e, new SimVelocity());                                       // standing, as the bridge holds it
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.None, TrajectoryId = 0 });
            const float Dt = 1f / 60f;

            for (int i = 0; i < 150; i++) system.Execute(repo, Dt);                          // 2.5 s
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(e).Result);
            Assert.Equal(0L, system.PathRetries);
            for (int i = 0; i < 60; i++) system.Execute(repo, Dt);                           // 3.5 s: one re-ask
            Assert.Equal(1L, system.PathRetries);
            for (int i = 0; i < 60 * 26; i++) system.Execute(repo, Dt);                      // 29.5 s
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(e).Result);
            Assert.Equal(9L, system.PathRetries);
            for (int i = 0; i < 60; i++) system.Execute(repo, Dt);                           // 30.5 s
            Assert.Equal(NavResult.FailedUnreachable, repo.GetComponent<NavigationStatus>(e).Result);

            // with a path, the speed rule is the old one
            var moving = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f, intentId: 7);
            var mi = repo.GetComponent<NavigationIntent>(moving); mi.Mode = NavMode.PathToPoint; repo.SetComponent(moving, mi);
            repo.SetComponent(moving, new SimVelocity());
            repo.SetComponent(moving, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 5 });
            for (int i = 0; i < 130; i++) system.Execute(repo, Dt);
            Assert.Equal(NavResult.FailedBlocked, repo.GetComponent<NavigationStatus>(moving).Result);
        }

        /// <summary>
        /// ⭐ CE-5040 — a move COMMANDED slow (0.2 m/s, detector pace) walking at 0.18 m/s is not frustrated: the threshold is half its own target speed; the same
        /// move standing still still fails blocked. ✅ Red-proof: the fixed threshold back ⇒ the slow walker fails ⇒ red.
        /// </summary>
        [Fact]
        public void CE5040_AMoveCommandedSlow_WalkingAtItsPace_IsNotBlocked_StoppedItStillIs()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();
            var walker = AddNavigatingEntity(repo, position: Vector2.Zero, destination: new Vector2(1000f, 0f), arrivalRadius: 0.5f, velocityX: 0.18f, intentId: 1);
            var stopped = AddNavigatingEntity(repo, position: new Vector2(0f, 50f), destination: new Vector2(1000f, 50f), arrivalRadius: 0.5f, velocityX: 0f, intentId: 2);
            foreach (var e in new[] { walker, stopped })
            {
                var intent = repo.GetComponent<NavigationIntent>(e);
                intent.TargetSpeed = 0.2f;
                repo.SetComponent(e, intent);
            }
            for (int i = 0; i <= NavigationExecutionSystem.FrustrationTickLimit * 3; i++) system.Execute(repo, 0.016f);
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(walker).Result);
            Assert.Equal(0, repo.GetComponent<FrustrationTicks>(walker).Ticks);
            Assert.Equal(NavResult.FailedBlocked, repo.GetComponent<NavigationStatus>(stopped).Result);
            Assert.Equal(0.1f, NavigationExecutionSystem.FrustrationSpeedFor(new NavigationIntent { TargetSpeed = 0.2f }), 4);
            Assert.Equal(NavigationExecutionSystem.FrustrationSpeedThreshold, NavigationExecutionSystem.FrustrationSpeedFor(new NavigationIntent { TargetSpeed = 15f }));
        }

        // ── Test 3: Intent ID mismatch resets status ──────────────────────────────────────────────

        /// <summary>
        /// MOD1-P1T4 T3: When <see cref="NavigationStatus.IntentId"/> differs from
        /// <see cref="NavigationIntent.IntentId"/>, the system must reinitialise the status
        /// to <see cref="NavigationResult.InProgress"/> with the new intent ID.
        /// </summary>
        [Fact]
        public void NavigationExecution_IntentIdMismatch_ResetsOnNewCommand()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            // Entity at origin far from destination.
            var entity = AddNavigatingEntity(repo,
                position:     Vector2.Zero,
                destination:  new Vector2(500f, 0f),
                arrivalRadius: 5f,
                intentId:     3);   // intent ID = 3

            // Simulate that the Brain issued a new command by bumping the intent ID.
            var intent = repo.GetComponent<NavigationIntent>(entity);
            intent.IntentId = 7;    // new intent
            intent.FinalDestination = new Vector3(100f, 0f, 0f);
            repo.SetComponent(entity, intent);

            // Status still carries old intent id (3) — mismatch.
            var beforeStatus = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(3u, beforeStatus.IntentId);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(7u, status.IntentId);
            Assert.Equal(NavResult.InProgress, status.Result);
        }

        // ── Test 4: Inactive intent is skipped ────────────────────────────────────────────────────

        /// <summary>
        /// When <see cref="NavigationIntent.Mode"/> is <see cref="NavigationMode.None"/>,
        /// the system must leave <see cref="NavigationStatus"/> untouched.
        /// </summary>
        [Fact]
        public void NavigationExecution_SkipsInactiveIntents()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            var entity = AddNavigatingEntity(repo,
                position:     Vector2.Zero,
                destination:  new Vector2(100f, 0f),
                arrivalRadius: 5f);

            // Clear the mode to None → inactive.
            var intent = repo.GetComponent<NavigationIntent>(entity);
            intent.Mode = NavMode.None;
            repo.SetComponent(entity, intent);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            // Status should remain InProgress (unchanged).
            Assert.Equal(NavResult.InProgress, status.Result);
        }

        // ── Test 5: FrustrationTicks component increments (CT-MOD1-A) ────────────────────────────

        /// <summary>
        /// CT-MOD1-A: <see cref="FrustrationTicks.Ticks"/> must increment each tick when the
        /// entity is stuck (speed below threshold).  The internal dictionary
        /// <c>_frustrationTicks</c> must not exist (proven by the field not being present on
        /// the system type).
        /// </summary>
        [Fact]
        public void FrustrationTicks_ComponentIncrementsEachStuckTick()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            var entity = AddNavigatingEntity(repo,
                position:     Vector2.Zero,
                destination:  new Vector2(500f, 0f),
                arrivalRadius: 2f,
                velocityX:    0f);  // stuck — speed = 0

            // Run 3 ticks.
            system.Execute(repo, 0.016f);
            system.Execute(repo, 0.016f);
            system.Execute(repo, 0.016f);

            var ticks = repo.GetComponent<FrustrationTicks>(entity).Ticks;
            Assert.Equal(3, ticks);

            // Verify dictionary field does not exist on the system type (CT-MOD1-A requirement).
            var dictField = typeof(NavigationExecutionSystem).GetField(
                "_frustrationTicks",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.Null(dictField);
        }

        // ── PACK-N002: ProgressS mirroring from NavState ──────────────────────

        private static EntityRepository CreateWorldWithNavState()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<NavigationIntent>();
            repo.RegisterComponent<NavigationStatus>();
            repo.RegisterComponent<FrustrationTicks>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<NavState>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });
            return repo;
        }

        private static Entity AddNavigatingEntityWithNavState(
            EntityRepository repo,
            float navStateProgressS,
            float statusProgressS = 0f,
            uint intentId = 1)
        {
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform { Position = new System.Numerics.Vector3(0f, 0f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            repo.AddComponent(entity, new SimVelocity { Linear = new System.Numerics.Vector3(5f, 0f, 0f) });
            repo.AddComponent(entity, new NavigationIntent
            {
                Mode             = NavMode.FollowRoute,
                FinalDestination = new Vector3(1000f, 0f, 0f),
                ArrivalRadius    = 5f,
                TargetSpeed      = 15f,
                IntentId         = intentId,
            });
            repo.AddComponent(entity, new NavigationStatus
            {
                IntentId  = intentId,
                Result    = NavResult.InProgress,
                ProgressS = statusProgressS,
            });
            repo.AddComponent(entity, new FrustrationTicks { Ticks = 0 });
            repo.AddComponent(entity, new NavState { ProgressS = navStateProgressS });
            return entity;
        }

        /// <summary>
        /// PACK-N002 SC-1: After a tick, <see cref="NavigationStatus.ProgressS"/> must equal
        /// <see cref="NavState.ProgressS"/> on the same entity.
        /// </summary>
        [Fact]
        public void NavigationExecution_MapsProgressS_FromNavState()
        {
            using var repo = CreateWorldWithNavState();
            var system = new NavigationExecutionSystem();

            var entity = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0.73f, statusProgressS: 0f);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(0.73f, status.ProgressS, precision: 4);
        }

        /// <summary>
        /// PACK-N002 SC-2: When <see cref="NavState.ProgressS"/> is 0, the output
        /// <see cref="NavigationStatus.ProgressS"/> must also be 0 (not left at any prior value).
        /// </summary>
        [Fact]
        public void NavigationExecution_ZeroProgressS_Passthrough()
        {
            using var repo = CreateWorldWithNavState();
            var system = new NavigationExecutionSystem();

            // Pre-seed a non-zero ProgressS on status to verify it gets overwritten with 0.
            var entity = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f, statusProgressS: 0.5f);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(0f, status.ProgressS, precision: 4);
        }

        /// <summary>
        /// PACK-N002 SC-3: After the tick, existing <see cref="NavigationStatus.IntentId"/>
        /// and <see cref="NavigationStatus.Result"/> must retain their pre-tick values
        /// (mapping ProgressS must not accidentally zero other fields).
        /// </summary>
        [Fact]
        public void NavigationExecution_PreservesExistingFields_WhenProgressSMapped()
        {
            using var repo = CreateWorldWithNavState();
            var system = new NavigationExecutionSystem();

            const uint expectedIntentId = 7u;
            var entity = AddNavigatingEntityWithNavState(
                repo, navStateProgressS: 0.3f, intentId: expectedIntentId);

            system.Execute(repo, 0.016f);

            var status = repo.GetComponent<NavigationStatus>(entity);
            Assert.Equal(expectedIntentId, status.IntentId);
            Assert.Equal(NavResult.InProgress, status.Result);
            Assert.Equal(0.3f, status.ProgressS, precision: 4);
        }

        // ── OFX-018: ReplanTimeBudget stops replanning when elapsed >= budget ────

        /// <summary>
        /// OFX-018: When <see cref="NavigationIntent.ReplanTimeBudget"/> is set to a small
        /// positive value, replanning must stop once the cumulative stuck time exceeds the
        /// budget — even when the replan count is still below <see cref="NavigationIntent.MaxReplans"/>.
        /// </summary>
        [Fact]
        public void ReplanTimeBudget_ExceededBeforeCountLimit_CausesFailedBlocked()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();

            byte allowReplanFlag = (byte)(1 << NavigationConstants.FlagBitAllowReplan);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new SimTransform
            {
                Position = new System.Numerics.Vector3(0f, 0f, 0f),
                Rotation = System.Numerics.Quaternion.Identity,
            });
            // velocity = 0 → always stuck
            repo.AddComponent(entity, new SimVelocity { Linear = System.Numerics.Vector3.Zero });
            repo.AddComponent(entity, new NavigationIntent
            {
                Mode             = NavMode.DirectPoint,
                FinalDestination = new System.Numerics.Vector3(1000f, 0f, 0f),
                ArrivalRadius    = 2f,
                TargetSpeed      = 15f,
                IntentId         = 1u,
                Flags            = allowReplanFlag,
                // High count limit: without time-budget this would allow many replans.
                MaxReplans       = 10,
                // Small budget: will be exceeded by the time FrustrationTickLimit fires.
                ReplanTimeBudget = 0.01f,
            });
            repo.AddComponent(entity, new NavigationStatus
            {
                IntentId = 1u,
                Result   = NavResult.InProgress,
            });
            repo.AddComponent(entity, new FrustrationTicks { Ticks = 0 });

            // Run enough ticks for the frustration guard to fire.
            // dt = 0.016f; after FrustrationTickLimit + 2 ticks the guard fires.
            // ElapsedSinceFirstReplan = (FrustrationTickLimit + 2) * 0.016 >> 0.01 budget.
            NavigationResult? lastResult = null;
            for (int i = 0; i <= FrustrationFrames + 2; i++)
            {
                system.Execute(repo, 0.016f);
                lastResult = repo.GetComponent<NavigationStatus>(entity).Result;
                if (lastResult == NavResult.FailedBlocked)
                    break;
            }

            var finalStatus = repo.GetComponent<NavigationStatus>(entity);
            // Entity should fail.
            Assert.Equal(NavResult.FailedBlocked, finalStatus.Result);
            // The time-budget guard prevented any actual replan from occurring.
            Assert.Equal(0, finalStatus.ReplanCount);
        }

        /// <summary>
        /// ⭐ Buildings 5d-3 — a DELIBERATE hold (<see cref="NavState.IsBlocked"/>, the agent waiting at a door it is opening) is not being
        /// stuck: however long it lasts it neither fails the move nor counts toward a replan; the count starts from zero when it ends.
        /// </summary>
        [Theory]
        [InlineData(NavMode.PathToPoint)]
        [InlineData(NavMode.DirectPoint)]
        public void CE167_APointMoveToWhereTheBodyAlreadyStands_Arrives_NeverFailsBlocked(NavMode mode)
        {
            // 📌 hill-attack (2026-11-19): a tank 3.9 m from its baseline slot (radius 5) got a move there; the drive never started, the kinematics
            //   never latched HasArrived, and the speed watchdog failed it as blocked ⇒ the platoon waited on it for good.
            using var repo = CreateWorldWithNavState();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            repo.RegisterEvent<MoveBlockedEvent>();
            var system = new NavigationExecutionSystem();
            var entity = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f);
            repo.SetComponent(entity, new SimVelocity { Linear = Vector3.Zero });
            var intent = repo.GetComponent<NavigationIntent>(entity);
            intent.Mode = mode; intent.FinalDestination = new Vector3(3f, 2f, 0f);   // 3.6 m away, radius 5
            repo.SetComponent(entity, intent);

            for (int i = 0; i <= FrustrationFrames + 2; i++) system.Execute(repo, 0.016f);

            Assert.Equal(NavResult.Arrived, repo.GetComponent<NavigationStatus>(entity).Result);
        }

        /// <summary>⭐ CE-167 — the counterpart: a body standing OUTSIDE the radius has not arrived (the watchdog still fails it), and a body
        /// MOVING through the radius is left to the kinematics' own latch (no early Arrived mid-drive).</summary>
        [Fact]
        public void CE167_StandingOutsideTheRadius_OrMovingInside_IsNotAnArrival()
        {
            using var repo = CreateWorldWithNavState();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            repo.RegisterEvent<MoveBlockedEvent>();
            var system = new NavigationExecutionSystem();

            var outside = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f);
            repo.SetComponent(outside, new SimVelocity { Linear = Vector3.Zero });
            var a = repo.GetComponent<NavigationIntent>(outside); a.Mode = NavMode.PathToPoint; a.FinalDestination = new Vector3(6f, 0f, 0f); repo.SetComponent(outside, a);

            var moving = AddNavigatingEntityWithNavState(repo, navStateProgressS: 0f, intentId: 2);
            var b = repo.GetComponent<NavigationIntent>(moving); b.Mode = NavMode.PathToPoint; b.FinalDestination = new Vector3(3f, 0f, 0f); repo.SetComponent(moving, b);

            system.Execute(repo, 0.016f);
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(outside).Result);
            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(moving).Result);
        }

        [Fact]
        public void Stage5d_AHoldAtADoor_IsNotFrustration()
        {
            using var repo = CreateWorldWithNavState();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            var system = new NavigationExecutionSystem();
            var entity = AddNavigatingEntityWithNavState(repo, navStateProgressS: 10f);
            repo.SetComponent(entity, new SimVelocity { Linear = Vector3.Zero });            // standing still…
            var nav = repo.GetComponent<NavState>(entity); nav.IsBlocked = 1; repo.SetComponent(entity, nav);   // …on purpose

            for (int i = 0; i <= NavigationExecutionSystem.FrustrationTickLimit * 3; i++) system.Execute(repo, 0.016f);

            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(entity).Result);
            Assert.Equal(0, repo.GetComponent<FrustrationTicks>(entity).Ticks);

            nav.IsBlocked = 0; repo.SetComponent(entity, nav);                               // released, still standing: counts again
            system.Execute(repo, 0.016f);
            Assert.Equal(1, repo.GetComponent<FrustrationTicks>(entity).Ticks);
        }
        /// <summary>
        /// ⭐ <c>CE-9019</c> — a body SUMO DRIVES (<see cref="KinematicsMode.Traffic"/>) standing in SUMO's queue (a red light, a breakdown ahead) is not
        /// stuck: however long it stands it neither fails the move nor counts; once our own kinematics drive it again, standing counts.
        /// 🔴 Red-proof: drop the Traffic skip ⇒ FailedBlocked (📌 cv-blocked-road: 6 s behind a broken truck, the shadow still driving).
        /// </summary>
        [Fact]
        public void CE9019_ABodySumoDrives_StandingInItsQueue_IsNotStuck()
        {
            using var repo = CreateWorldWithNavState();
            repo.RegisterEvent<MoveStartedEvent>();
            repo.RegisterEvent<MoveCompletedEvent>();
            var system = new NavigationExecutionSystem();
            var entity = AddNavigatingEntityWithNavState(repo, navStateProgressS: 10f);
            repo.SetComponent(entity, new SimVelocity { Linear = Vector3.Zero });
            var nav = repo.GetComponent<NavState>(entity); nav.Mode = KinematicsMode.Traffic; repo.SetComponent(entity, nav);

            for (int i = 0; i <= NavigationExecutionSystem.FrustrationTickLimit * 3; i++) system.Execute(repo, 0.016f);

            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(entity).Result);
            Assert.Equal(0, repo.GetComponent<FrustrationTicks>(entity).Ticks);

            nav.Mode = KinematicsMode.Direct; repo.SetComponent(entity, nav);              // ours again, still standing: counts
            system.Execute(repo, 0.016f);
            Assert.Equal(1, repo.GetComponent<FrustrationTicks>(entity).Ticks);
        }
        /// <summary>⭐⭐ <c>CE-13434</c> — a vehicle that gives way has tried everything to get round what holds it and has stood on: its move is blocked, and whoever ordered it learns so. One that only waits (a queue, a barrier), or has
        /// not stood long since, waits on. 📌 drone's T119 note: 100 s at speed 0, "in progress". 🔴 Red-proofs: the exemption unconditional ⇒ row 1 · its tries or its time not asked ⇒ rows 2, 3.</summary>
        [Theory]
        [InlineData(3, 25f, true)]
        [InlineData(0, 25f, false)]
        [InlineData(3, 1f, false)]
        public void CE13434_AVehicleThatHasTriedItAll_IsBlocked(byte tries, float waited, bool blocked)
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();
            var entity = AddNavigatingEntity(repo, position: new Vector2(0f, 0f), destination: new Vector2(100f, 0f), arrivalRadius: 5f, velocityX: 0f);
            repo.SetComponent(entity, new FrustrationTicks { YieldingToAnimal = 1, YieldingSeconds = (Fdp.Core.SimDuration)waited, Recoveries = tries });
            for (int i = 0; i < FrustrationFrames + 5; i++) system.Execute(repo, 0.016f);
            Assert.Equal(blocked ? NavResult.FailedBlocked : NavResult.InProgress, repo.GetComponent<NavigationStatus>(entity).Result);
        }

        /// <summary>
        /// ⭐ <c>CE-3286</c> (R-3025; Motion Domains §5f) — a hull BACKING OUT of a wall (<see cref="FrustrationTicks.RecoverDir"/> ≠ 0) is not stuck:
        /// standing still well past <see cref="NavigationExecutionSystem.FrustrationTickLimit"/>, it stays <c>InProgress</c> — no replan, no
        /// <c>FailedBlocked</c> — and its counts stay clear. 🔴 Red-proof: drop the <c>RecoverDir</c> skip ⇒ <c>FailedBlocked</c>.
        /// </summary>
        [Fact]
        public void CE3286_AHullBackingOutOfAWall_IsNotStuck()
        {
            using var repo = CreateWorld();
            var system = new NavigationExecutionSystem();
            var entity = AddNavigatingEntity(repo, position: Vector2.Zero, destination: new Vector2(1000f, 0f), arrivalRadius: 5f, velocityX: 0f);
            repo.SetComponent(entity, new FrustrationTicks { RecoverDir = -1, RecoverSteer = 1 });

            for (int i = 0; i <= NavigationExecutionSystem.FrustrationTickLimit * 2; i++)
                system.Execute(repo, 0.016f);

            Assert.Equal(NavResult.InProgress, repo.GetComponent<NavigationStatus>(entity).Result);
            var ft = repo.GetComponent<FrustrationTicks>(entity);
            Assert.Equal(0, ft.Ticks);
            Assert.Equal(-1, ft.RecoverDir);   // the watchdog leaves the recovery alone
        }
    }
}
