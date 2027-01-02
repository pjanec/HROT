using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using CarKinem.Road;
using CarKinem.Spatial;
using CarKinem.Systems;
using CarKinem.Trajectory;
using Fdp.Core;
using Xunit;

namespace CarKinem.Tests.Systems
{
    public class CarKinematicsSystemTests
    {
        /// <summary>
        /// W8 (docs/DESIGN_Terrain_World.md §7.1, R-182) — the movement model sets the vehicle's Z from the
        /// terrain world as it computes the position: driving north up a ramp (z 0→3 over y 0→10) raises it,
        /// with no separate ground-clamp step.
        /// </summary>
        [Fact]
        public void Vehicle_OnARamp_TakesItsZFromTheTerrainWorld_W8()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"ramp"},
                 "geometry":{"type":"Polygon","coordinates":[[[0,0,0],[20,0,0],[20,10,3],[0,10,3],[0,0,0]]]}}]}
                """));

            var spatialSystem = new SpatialHashSystem();
            var kinematicsSystem = new CarKinematicsSystem(new TrajectoryPoolManager());

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new VehicleState { Speed = 10f });
            // ⭐ starts on the flat at the ramp FOOT and drives up it — each frame's rise is far inside the
            // 0.6 m step reach, so the surface tracks the ramp (a vehicle placed mid-ramp at Z=0 is below it).
            repo.AddComponent(entity, new SimTransform { Position = new Vector3(10, 0.5f, 0.15f), Rotation = SimMath.FacingNorth });
            repo.SetAuthority<SimTransform>(entity, true);
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(0, 10, 0) });
            repo.AddComponent(entity, new VehicleParams
            {
                WheelBase = 2.7f, MaxSpeedFwd = 30f, MaxAccel = 3f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                LookaheadTimeMin = 2f, LookaheadTimeMax = 10f, AccelGain = 2.0f, AvoidanceRadius = 2.5f,
            });
            repo.AddComponent(entity, new NavState { Mode = KinematicsMode.None });

            for (int i = 0; i < 30; i++)
            {
                spatialSystem.Execute(repo, 0.016f);
                kinematicsSystem.Execute(repo, 0.016f);
            }

            var pos = repo.GetComponent<SimTransform>(entity).Position;
            Assert.True(pos.Y > 4f && pos.Y < 10f, $"vehicle should be mid-ramp, Y={pos.Y}");
            Assert.InRange(pos.Z, 3f * pos.Y / 10f - 0.05f, 3f * pos.Y / 10f + 0.05f);   // on the ramp surface
            Assert.True(repo.GetComponent<SimVelocity>(entity).Linear.Z > 0f, "climbing ⇒ positive vertical velocity");
        }

        // ── ⭐ CE-1034 H1 — the ground has height (R-248); the clamping flag decides who is held to it (R-249) ──

        private static (EntityRepository Repo, Entity E) OnTheSlope(Vector3 start, Vector3 velocity, bool registerClamp = false,
            Fdp.Toolkit.Terrain.TerrainWorld? world = null, Quaternion? facing = null)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            if (registerClamp) repo.RegisterComponent<Fdp.Modules.Geographic.Components.GroundClampingConfig>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world ?? Fdp.Toolkit.Terrain.Tests.SlopeFixture.World());
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState { Speed = velocity.Length() });
            repo.AddComponent(e, new SimTransform { Position = start, Rotation = facing ?? SimMath.FacingNorth });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity { Linear = velocity });
            repo.AddComponent(e, new VehicleParams
            {
                WheelBase = 2.7f, MaxSpeedFwd = 30f, MaxAccel = 3f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                LookaheadTimeMin = 2f, LookaheadTimeMax = 10f, AccelGain = 2.0f, AvoidanceRadius = 2.5f,
            });
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.None });
            return (repo, e);
        }

        private static void Drive(EntityRepository repo, int frames)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < frames; i++) { spatial.Execute(repo, 0.016f); kin.Execute(repo, 0.016f); }
        }

        [Fact]
        public void H1_AVehicleDrivingUpAHill_TakesItsZFromTheHeightGrid()
        {
            var (repo, e) = OnTheSlope(new Vector3(100, 20, Fdp.Toolkit.Terrain.Tests.SlopeFixture.Rise * 20), new Vector3(0, 10, 0));
            Drive(repo, 60);
            var pos = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(pos.Y > 24f, $"the vehicle must have moved uphill, Y={pos.Y}");
            Assert.Equal(Fdp.Toolkit.Terrain.Tests.SlopeFixture.Rise * pos.Y, pos.Z, 2);   // on the hillside, not on a flat bed
            repo.Dispose();
        }

        // ── ⭐ CE-1034 H5d — on highway-rest: a car on the local road drives up the ramp and over the deck; one on the highway passes
        //   under it — both by the movement model's own SurfaceZ, no navmesh (TH-J) ──

        [Fact]
        public void H5d_ACarOnTheLocalRoad_ClimbsTheRampAndCrossesTheDeck_OverTheHighway()
        {
            var w = Fdp.Toolkit.Terrain.Tests.TerrainHeightTests.HighwayRest();
            var (repo, e) = OnTheSlope(new Vector3(200, 70, w.GroundHeightAt(200, 70)), new Vector3(0, 10, 0), world: w);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(200, 230, 0), TargetSpeed = 10f, ArrivalRadius = 3f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float? zOverHighway = null;
            for (int i = 0; i < 1200 && repo.GetComponent<SimTransform>(e).Position.Y < 190f; i++)
            {
                spatial.Execute(repo, 0.016f); kin.Execute(repo, 0.016f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                if (zOverHighway == null && p.Y >= 150f) zOverHighway = p.Z;
            }
            Assert.NotNull(zOverHighway);
            Assert.InRange(zOverHighway!.Value, w.GroundHeightAt(200, 150) + 5.6f, w.GroundHeightAt(200, 150) + 6.4f);   // on the deck
            repo.Dispose();
        }

        [Fact]
        public void H5d_ACarOnTheHighway_PassesUnderTheDeck_OnTheGround()
        {
            var w = Fdp.Toolkit.Terrain.Tests.TerrainHeightTests.HighwayRest();
            var east = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0f);
            var (repo, e) = OnTheSlope(new Vector3(140, 150, w.GroundHeightAt(140, 150)), new Vector3(10, 0, 0), world: w, facing: east);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(300, 150, 0), TargetSpeed = 10f, ArrivalRadius = 3f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float? zUnderDeck = null;
            for (int i = 0; i < 1200 && repo.GetComponent<SimTransform>(e).Position.X < 260f; i++)
            {
                spatial.Execute(repo, 0.016f); kin.Execute(repo, 0.016f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                if (zUnderDeck == null && p.X >= 200f) zUnderDeck = p.Z;
            }
            Assert.NotNull(zUnderDeck);
            Assert.Equal(w.GroundHeightAt(200, 150), zUnderDeck!.Value, 1);   // under the bridge, on the highway
            repo.Dispose();
        }

        [Fact]
        public void H1_ClampingOff_KeepsTheAltitude_ClampingOnOrAbsent_Grounds_R249()
        {
            var (repo, e) = OnTheSlope(new Vector3(100, 50, 80f), new Vector3(0, 10, 0), registerClamp: true);
            repo.AddComponent(e, new Fdp.Modules.Geographic.Components.GroundClampingConfig { Mode = Fdp.Modules.Geographic.EClampingMode.ForceOff });
            Drive(repo, 30);
            Assert.Equal(80f, repo.GetComponent<SimTransform>(e).Position.Z, 3);   // an aircraft keeps its altitude
            repo.Dispose();

            var (repo2, e2) = OnTheSlope(new Vector3(100, 50, Fdp.Toolkit.Terrain.Tests.SlopeFixture.Rise * 50 + 0.1f), new Vector3(0, 10, 0), registerClamp: true);
            repo2.AddComponent(e2, new Fdp.Modules.Geographic.Components.GroundClampingConfig { Mode = Fdp.Modules.Geographic.EClampingMode.ForceOn });
            Drive(repo2, 30);
            var p2 = repo2.GetComponent<SimTransform>(e2).Position;
            Assert.Equal(Fdp.Toolkit.Terrain.Tests.SlopeFixture.Rise * p2.Y, p2.Z, 2);
            repo2.Dispose();
        }

        [Fact]
        public void System_UpdatesVehiclePosition()
        {
            // Setup
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            // Also need SimTransform and SimVelocity for CarKinematics
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            
            // Register GlobalTime for DeltaTime
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.016f, TimeScale = 1.0f });

            var roadNetwork = new RoadNetworkBuilder().Build(5f, 40, 40);
            var trajectoryPool = new TrajectoryPoolManager();
            
            var spatialSystem = new SpatialHashSystem();
            var kinematicsSystem = new CarKinematicsSystem(trajectoryPool);
            
            // Create vehicle
            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new VehicleState
            {
                Speed = 10f
            });
            // SimTransform: Position (0,0), Forward East (1,0) -> Rotation -PI/2? No, let's use Rotation Identity (North/Y)
            // If VehicleState Forward was (1,0) (East), we should use SimTransform appropriately.
            // Let's test with Forward=North (0,1) -> Yaw=PI/2 -> rotation=PI/2.
            // Or simpler: Yaw=0 -> North (0,1).
            // Let's assume North for simplicity (0,1,0).
            // Yaw=0 -> Rotation Identity -> North? 
            // Wait, previous investigation suggested Yaw=0 -> North.
            repo.AddComponent(entity, new SimTransform { 
                Position = Vector3.Zero, 
                Rotation = SimMath.FacingNorth
            });
            repo.SetAuthority<SimTransform>(entity, true); // mark as locally-owned so WithOwned filter passes
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(0, 10, 0) }); // North at 10 m/s
            
            repo.AddComponent(entity, new VehicleParams
            {
                WheelBase = 2.7f,
                MaxSpeedFwd = 30f,
                MaxAccel = 3f,
                MaxDecel = 6f,
                MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                LookaheadTimeMin = 2f,
                LookaheadTimeMax = 10f,
                AccelGain = 2.0f,
                AvoidanceRadius = 2.5f
            });
            
            repo.AddComponent(entity, new NavState
            {
                Mode = KinematicsMode.None
            });
            
            Vector3 initialPos = repo.GetComponent<SimTransform>(entity).Position;
            
            // Update systems
            spatialSystem.Execute(repo, 0.016f);
            kinematicsSystem.Execute(repo, 0.016f);
            
            // Verify singleton exists
            Assert.True(repo.HasSingleton<SpatialGridData>());
            
            Vector3 finalPos = repo.GetComponent<SimTransform>(entity).Position;
            
            // Vehicle should have moved (speed = 10 m/s, dt = 0.016 -> 0.16m move)
            // Moving North (Y+)
            Assert.NotEqual(initialPos, finalPos);
            Assert.True(finalPos.Y > initialPos.Y, "Should move North (Positive Y)");
            Assert.Equal(0.16f, finalPos.Y, precision: 2);
            
            // Cleanup
            roadNetwork.Dispose();
            trajectoryPool.Dispose();
            repo.Dispose();
        }

        [Fact]
        public void System_AvoidanceMovesVehicle()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            // Register Sim components
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();

            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.1f, TimeScale = 1.0f });

            var roadNetwork = new RoadNetworkBuilder().Build(5f, 40, 40);
            var trajectoryPool = new TrajectoryPoolManager();
            var spatialSystem = new SpatialHashSystem();
            var kinematicsSystem = new CarKinematicsSystem(trajectoryPool);

            // Create Entity A moving East at (0,0) with Speed 5.
            // East -> Yaw=-PI/2? Or X-Forward?
            // If SimTransform is Y-Forward, to face East (+X), we need -90 deg rotation.
            // Yaw = -PI/2.
            var entA = repo.CreateEntity();
            repo.AddComponent(entA, new VehicleState { Speed = 5f });
            repo.AddComponent(entA, new SimTransform { 
                Position = Vector3.Zero,
                Rotation = SimMath.FacingEast
            });
            repo.AddComponent(entA, new SimVelocity { Linear = new Vector3(5, 0, 0) });

            repo.AddComponent(entA, new NavState { Mode = KinematicsMode.None }); // Move straight
            repo.AddComponent(entA, new VehicleParams { 
                WheelBase = 2.0f, MaxSpeedFwd=10f, MaxAccel=10f, MaxDecel=10f, MaxSteerAngle=(Fdp.Core.Angle)(1f), 
                LookaheadTimeMin=1f, LookaheadTimeMax=2f, AccelGain=1f, AvoidanceRadius=2.0f
            });
            repo.SetAuthority<SimTransform>(entA, true); // mark as locally-owned so WithOwned filter passes

            // Create Entity B at (2, 0) stationary (Blocking path)
            var entB = repo.CreateEntity();
            repo.AddComponent(entB, new VehicleState { Speed = 0f });
            repo.AddComponent(entB, new SimTransform { 
                Position = new Vector3(2, 0, 0),
                Rotation = SimMath.FacingEast
            });
            repo.AddComponent(entB, new SimVelocity { Linear = Vector3.Zero });

            repo.AddComponent(entB, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(entB, new VehicleParams { AvoidanceRadius=2.0f });

            Vector3 before = repo.GetComponent<SimTransform>(entA).Position;

            // Run update
            spatialSystem.Execute(repo, 0.1f);
            kinematicsSystem.Execute(repo, 0.1f); // A should steer or decelerate/avoid

            Vector3 after = repo.GetComponent<SimTransform>(entA).Position;

            Assert.True(Vector3.Distance(before, after) > 0.01f,
                $"Vehicle did not move. before={before}, after={after}");

            roadNetwork.Dispose();
            trajectoryPool.Dispose();
            repo.Dispose();
        }

        [Fact]
        public void System_FollowsTrajectory()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            // Register Sim components
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();

            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 0.1f, TimeScale = 1.0f });

            var roadNetwork = new RoadNetworkBuilder().Build(5f, 40, 40);
            var trajectoryPool = new TrajectoryPoolManager();
            // Create a simple trajectory: (0,0) to (100,0) (East)
            int trajId = trajectoryPool.RegisterTrajectory(new[] { new Vector2(0,0), new Vector2(100,0) });

            var spatialSystem = new SpatialHashSystem();
            var kinematicsSystem = new CarKinematicsSystem(trajectoryPool);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new VehicleState { Speed = 10f });
            // Start at (0,0) facing East (-PI/2)
            repo.AddComponent(entity, new SimTransform { 
                Position = Vector3.Zero,
                Rotation = SimMath.FacingEast
            });
            repo.SetAuthority<SimTransform>(entity, true); // mark as locally-owned so WithOwned filter passes
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(10, 0, 0) });
            
            repo.AddComponent(entity, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = trajId, ProgressS = 0f });
            repo.AddComponent(entity, new VehicleParams { 
                WheelBase = 2.0f, MaxSpeedFwd=20f, MaxAccel=10f, MaxDecel=10f, MaxSteerAngle=(Fdp.Core.Angle)(1f), 
                LookaheadTimeMin=1f, LookaheadTimeMax=2f, AccelGain=1f, AvoidanceRadius=2.0f 
            });

            // Update
            spatialSystem.Execute(repo, 0.1f); // Build grid
            kinematicsSystem.Execute(repo, 0.1f);

            // Check ProgressS increased
            var nav = repo.GetComponent<NavState>(entity);
            // Expected progress: 10m/s * 0.1s = 1.0m (approx, assuming constant speed)
            Assert.True(nav.ProgressS > 0.5f, "Progress should advance");

            // Cleanup
            roadNetwork.Dispose();
            trajectoryPool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// CE-167 / the overshoot the user observed in the editor: a vehicle driving to a
        /// point must brake on the APPROACH, not only once it is already inside
        /// <c>ArrivalRadius</c>.
        ///
        /// <para>
        /// Before the approach-braking cap, <c>targetSpeed</c> was a step function of
        /// distance — full <c>NavState.TargetSpeed</c> right up to the radius, then 0 — so a
        /// tank at 15 m/s with <c>MaxDecel</c> 4 m/s² needed v²/2a = 28 m to stop with 5 m
        /// left, and coasted ~20 m past the destination. That is what made the cluster
        /// report <c>NavigationStatus.Arrived</c> at 20–21 m with an <c>ArrivalRadius</c>
        /// of 5: a REAL arrival followed by an overshoot, never a false one.
        /// </para>
        ///
        /// <para>
        /// Design basis: <c>.dev/_DONE/demos-1/FDP-demos-all.md:605/636</c> —
        /// "braking friction correctly halts the vehicle exactly at the destination
        /// coordinate without ... overshooting".
        /// </para>
        /// </summary>
        [Fact]
        public void VehicleBrakesOnApproachAndStopsNearTheDestination_WithoutOvershooting()
        {
            const float ArrivalRadius = 5f;
            const float MaxDecel      = 4f;
            const float CruiseSpeed   = 15f;
            const float Dt            = 1f / 60f;

            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = Dt, TimeScale = 1.0f });

            var roadNetwork     = new RoadNetworkBuilder().Build(5f, 40, 40);
            var trajectoryPool  = new TrajectoryPoolManager();
            var spatialSystem   = new SpatialHashSystem();
            var kinematicsSystem = new CarKinematicsSystem(trajectoryPool);

            // Tank at the origin already at cruise speed, facing the destination (North).
            var destination = new Vector3(0f, 200f, 0f);

            var entity = repo.CreateEntity();
            repo.AddComponent(entity, new VehicleState { Speed = CruiseSpeed });
            repo.AddComponent(entity, new SimTransform
            {
                Position = Vector3.Zero,
                Rotation = SimMath.FacingNorth
            });
            repo.SetAuthority<SimTransform>(entity, true);
            repo.AddComponent(entity, new SimVelocity { Linear = new Vector3(0, CruiseSpeed, 0) });
            repo.AddComponent(entity, new VehicleParams
            {
                // The Tank preset's shape: enough decel to stop on a point if it is commanded early.
                WheelBase        = 4.758f,
                MaxSpeedFwd      = 20f,
                MaxAccel         = 2.5f,
                MaxDecel         = MaxDecel,
                MaxSteerAngle    = (Fdp.Core.Angle)(0.8f),
                MaxLatAccel      = 6f,
                LookaheadTimeMin = 0.8f,
                LookaheadTimeMax = 2.5f,
                AccelGain        = 1.8f,
                AvoidanceRadius  = 2.5f
            });
            repo.AddComponent(entity, new NavState
            {
                Mode             = KinematicsMode.Direct,
                FinalDestination = destination,
                ArrivalRadius    = ArrivalRadius,
                TargetSpeed      = CruiseSpeed
            });

            // Drive for 40 simulated seconds — far more than the ~15 s the 200 m leg needs.
            float closestApproach = float.MaxValue;
            for (int i = 0; i < (int)(40f / Dt); i++)
            {
                spatialSystem.Execute(repo, Dt);
                kinematicsSystem.Execute(repo, Dt);

                var p = repo.GetComponent<SimTransform>(entity).Position;
                closestApproach = MathF.Min(closestApproach, Vector3.Distance(p, destination));
            }

            var finalPos   = repo.GetComponent<SimTransform>(entity).Position;
            var finalNav   = repo.GetComponent<NavState>(entity);
            var finalState = repo.GetComponent<VehicleState>(entity);
            float finalDistance = Vector3.Distance(finalPos, destination);

            // It must actually get there — a cap that simply freezes the vehicle also
            // "does not overshoot", so pin the arrival first.
            Assert.Equal(1, finalNav.HasArrived);
            Assert.True(closestApproach <= ArrivalRadius,
                $"Vehicle must reach the destination. Closest approach was {closestApproach:F1} m " +
                $"against an ArrivalRadius of {ArrivalRadius} m.");

            // And it must come to rest, not orbit.
            Assert.True(MathF.Abs(finalState.Speed) < 0.5f,
                $"Vehicle must be stopped after arriving; speed was {finalState.Speed:F2} m/s.");

            // The defect: it used to settle ~20 m out. Without approach braking a vehicle
            // that latches HasArrived at 5 m while doing 15 m/s coasts v²/2a = 28 m further.
            Assert.True(finalDistance <= ArrivalRadius,
                $"Vehicle must come to rest INSIDE the arrival radius, not coast past it. " +
                $"Final distance {finalDistance:F1} m against an ArrivalRadius of {ArrivalRadius} m " +
                $"(pos {finalPos}, destination {destination}). A distance near 20 m is the " +
                $"pre-fix step-function behaviour: full cruise speed until the radius, then brake.");

            roadNetwork.Dispose();
            trajectoryPool.Dispose();
            repo.Dispose();
        }
    
        // ── CE-2059 / CE-2060: a planned path is driven at the requested speed and stops at its end ──────────────

        private static (EntityRepository repo, Entity e, TrajectoryPoolManager pool) TrajectoryWorld(float targetSpeed, float startSpeed, Quaternion? facing = null,
            float startY = 0f, VehicleParams? vehicle = null)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });

            var pool = new TrajectoryPoolManager();
            // ⭐ The solver's registration: a flat 10 m/s per waypoint (TrajectoryPoolManager.RegisterTrajectoryWithKey).
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(100f, 0f, 0f) }, 7);

            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState { Speed = startSpeed });
            repo.AddComponent(e, new SimTransform { Position = new Vector3(0f, startY, 0f), Rotation = facing ?? SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(startSpeed, 0, 0) });
            repo.AddComponent(e, vehicle ?? new VehicleParams
            {
                WheelBase = 4.758f, MaxSpeedFwd = 20f, MaxAccel = 2.5f, MaxDecel = 4f, MaxSteerAngle = (Fdp.Core.Angle)(0.8f),
                MaxLatAccel = 6f, LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f, AvoidanceRadius = 2.5f,
            });
            repo.AddComponent(e, new NavState
            {
                Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 7, ProgressS = 0f,
                TargetSpeed = targetSpeed, ArrivalRadius = 5f, FinalDestination = new Vector3(100f, 0f, 0f),
            });
            return (repo, e, pool);
        }

        /// <summary>
        /// ⭐ <c>CE-2060</c> — a path is driven at the move's requested speed (<c>NavState.TargetSpeed</c>), not the solver's flat
        /// 10 m/s; 0 means uncapped. 🔴 Red before: measured live 10.0 m/s for a requested 5.
        /// </summary>
        [Theory]
        [InlineData(5f, 5.2f)]
        [InlineData(0f, 10.2f)]
        public void CE2060_APath_IsDrivenAtTheRequestedSpeed(float targetSpeed, float maxAllowed)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed, startSpeed: 0f);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 6 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, maxAllowed - 1.5f, maxAllowed);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18079</c> (DESIGN_Motion_Domains §5m) — at a SPEED-UP a body keeps its line and its speed: a tank (10 m/s) and a man (6 m/s) starting 3 m
        /// off a straight path, stepped at 0.4 s and 0.8 s (8× at 20 and 10 frames a second), close onto it and run at the requested speed, never weaving.
        /// 📌 tutorial T62: at 8× a tank made 5.3 m/s with ±3 m/s sideways, a man 3.4. 📐 Measured before the fix: the tank 5.49 m/s at 0.4 s, 4.57 at 0.8 s
        /// (3.5 m off its path); the man 5.43 and 2.24. 🔴 Red-proof: <see cref="CarKinematicsSystem.MaxMotionStepSeconds"/> past the step (no substeps) ⇒ every row red.
        /// ⭐ (tutorial, 2026-12-28) — and the REPORTED SimVelocity stays at the requested speed (≤ 3 % over): tutorial read 16.5 m/s on a 10 m/s tank at 8× in
        /// <c>tut-62-the-big-map</c>; on a straight path the substeps do not produce it (measured green) — the lead is elsewhere (turns, another writer).
        /// </summary>
        [Theory]
        [InlineData(VehicleClass.Tank, 10f, 0.4f)]
        [InlineData(VehicleClass.Tank, 10f, 0.8f)]
        [InlineData(VehicleClass.Pedestrian, 6f, 0.4f)]
        [InlineData(VehicleClass.Pedestrian, 6f, 0.8f)]
        public void CE18079_AtASpeedUp_ABodyOffItsPath_ClosesOntoIt_AndKeepsItsSpeed(VehicleClass cls, float speed, float dt)
        {
            var (repo, e, pool) = SpeedUpWorld(cls, speed, dt);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float t = 0f, x0 = 0f, t0 = -1f, maxLat = 0f, maxOff = 0f, maxSpd = 0f;
            while (t < 60f)
            {
                spatial.Execute(repo, dt); kin.Execute(repo, dt); t += dt;
                var tf = repo.GetComponent<SimTransform>(e);
                if (t < 20f) continue;
                if (t0 < 0f) { t0 = t; x0 = tf.Position.X; }
                maxLat = MathF.Max(maxLat, MathF.Abs(repo.GetComponent<SimVelocity>(e).Linear.Y));
                maxOff = MathF.Max(maxOff, MathF.Abs(tf.Position.Y));
                maxSpd = MathF.Max(maxSpd, repo.GetComponent<SimVelocity>(e).Linear.Length());
            }
            Assert.True(maxSpd <= 1.03f * speed, $"{cls} at {dt} s steps reports SimVelocity {maxSpd:0.00} m/s of {speed}");
            float mean = (repo.GetComponent<SimTransform>(e).Position.X - x0) / (t - t0);
            Assert.True(mean >= 0.97f * speed, $"{cls} at {dt} s steps made {mean:0.00} m/s of {speed}");
            Assert.True(maxLat < 0.1f, $"{cls} at {dt} s steps weaves: sideways {maxLat:0.00} m/s");
            Assert.True(maxOff < 0.1f, $"{cls} at {dt} s steps runs {maxOff:0.00} m off its path");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3913</c> (tutorial: at 8× a 10 m/s tank's SimVelocity read 16.5, max 19.6, while it covered ground at 10.2) — on a TURNING path (a zig-zag, a
        /// corner every 60 m) the REPORTED SimVelocity stays near the requested speed at 1×-sized and 8×-sized steps (1/60, 0.133, 0.4 s).
        /// </summary>
        [Theory]
        [InlineData(1f / 60f)]
        [InlineData(0.1333f)]
        [InlineData(0.4f)]
        public void CE3913_OnATurningPath_TheReportedSpeedStaysNearTheRequested(float dt)
        {
            var path = new Vector3[25];
            for (int i = 0; i < path.Length; i++) path[i] = new Vector3(i * 60f, (i % 2 == 0) ? 0f : 25f, 0f);
            var (repo, e, pool) = SpeedUpWorld(VehicleClass.Tank, 10f, dt, off: 0f, path: path);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float t = 0f, maxSpd = 0f, maxZ = 0f;
            while (t < 90f)
            {
                spatial.Execute(repo, dt); kin.Execute(repo, dt); t += dt;
                if (t < 5f) continue;
                var v = repo.GetComponent<SimVelocity>(e).Linear;
                maxSpd = MathF.Max(maxSpd, v.Length());
                maxZ = MathF.Max(maxZ, MathF.Abs(v.Z));
            }
            pool.Dispose(); repo.Dispose();
            Assert.True(maxSpd <= 1.1f * 10f, $"at {dt} s steps the reported speed reached {maxSpd:0.00} m/s of 10 (|vz| max {maxZ:0.00})");
        }

        /// <summary>⭐ <c>CE-18079</c> — the substeps: none at a normal frame, equal ones of at most 0.1 s, never more than 8 (a longer tick takes longer substeps).</summary>
        [Theory]
        [InlineData(1f / 60f, 1)]
        [InlineData(0.1f, 1)]
        [InlineData(0.1001f, 2)]
        [InlineData(0.4f, 4)]
        [InlineData(0.8f, 8)]
        [InlineData(3f, 8)]
        public void CE18079_ATick_IsCutIntoSubstepsOfAtMostATenth_AndAtMostEight(float dt, int n)
            => Assert.Equal(n, CarKinematicsSystem.MotionSubsteps(dt));

        /// <summary>⭐ <c>CE-18079</c> (R-2084) — the substeps cost no allocation: a steady move at 0.4 s steps allocates no more per frame than at 1/60 s.</summary>
        [Fact]
        public void CE18079_TheSubsteps_AllocateNothing()
        {
            long PerFrame(float dt)
            {
                var (repo, e, pool) = SpeedUpWorld(VehicleClass.Tank, 10f, dt, off: 0f);
                var spatial = new SpatialHashSystem();
                var kin = new CarKinematicsSystem(pool) { ForceSerial = true };
                for (int i = 0; i < 40; i++) { spatial.Execute(repo, dt); kin.Execute(repo, dt); }
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) kin.Execute(repo, dt);
                long per = (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
                pool.Dispose(); repo.Dispose();
                return per;
            }
            long plain = PerFrame(1f / 60f), sub = PerFrame(0.4f);
            Assert.True(sub <= plain, $"4 substeps allocate {sub} B per frame vs {plain} B in one step");
        }

        private static (EntityRepository Repo, Entity E, TrajectoryPoolManager Pool) SpeedUpWorld(VehicleClass cls, float speed, float dt, float off = 3f, Vector3[]? path = null)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = dt, TimeScale = 1f });
            var pool = new TrajectoryPoolManager();
            path ??= new[] { new Vector3(0f, 0f, 0f), new Vector3(3000f, 0f, 0f) };
            pool.RegisterTrajectoryWithKey(path, 7);
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState { Speed = speed });
            repo.AddComponent(e, new SimTransform { Position = new Vector3(0f, off, 0f), Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity { Linear = new Vector3(speed, 0f, 0f) });
            repo.AddComponent(e, VehiclePresets.GetPreset(cls));
            repo.AddComponent(e, new NavState
            {
                Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 7, TargetSpeed = speed, ArrivalRadius = 5f, FinalDestination = path[^1],
            });
            return (repo, e, pool);
        }

        /// <summary>
        /// ⭐ <c>CE-4369</c> (L-7, R-4190 Q-T2) — a TRACKED hull in a wood crawls at ≈ 10 km/h; outside the wood it drives the path's
        /// 10 m/s, and a wheeled one is not capped (it never plans into a wood — the navmesh refuses it).
        /// </summary>
        [Theory]
        [InlineData(VehicleClass.Tank, true, 2.0f, 2.9f)]
        [InlineData(VehicleClass.Tank, false, 8.5f, 10.2f)]
        [InlineData(VehicleClass.Truck, true, 8.5f, 10.2f)]
        public void CE4369_ATrackedHull_CrawlsThroughAWood(VehicleClass cls, bool wood, float min, float max)
        {
            var (repo, e, pool) = TrajectoryWorld(0f, startSpeed: 0f, vehicle: new VehicleParams
            {
                Class = cls, WheelBase = 4.758f, MaxSpeedFwd = 20f, MaxAccel = 2.5f, MaxDecel = 4f, MaxSteerAngle = (Fdp.Core.Angle)(0.8f),
                MaxLatAccel = 6f, LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f, AvoidanceRadius = 2.5f,
            });
            string forest = wood ? """,{"type":"Feature","properties":{"kind":"surface","surface":"forest"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[200,-50],[200,50],[-50,50],[-50,-50]]]}}""" : "";
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-100,-100,300,100],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"surface","surface":"water"},"geometry":{"type":"Polygon","coordinates":[[[280,80],[290,80],[290,90],[280,90],[280,80]]]}}FOREST]}"""
                .Replace("FOREST", forest), "w"));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 6 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, min, max);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4621</c> MC-2 (DESIGN_Motorcycle §2, M-1 acceptance) — a TYPE with authored off-road factors (the motorcycle: open 0.6 ·
        /// scrub 0.45 · forest 0.3) drives each ground class at that factor of its top speed (10 m/s here, the path's speed): 6 on open
        /// ground, 4.5 in scrub, 3 in a wood; the same type with NO factors (every type before CE-4621) is unchanged at 10.
        /// 🔴 Mutation: the factor block in <c>UpdateVehicle</c> removed ⇒ every factored row drives 10 ⇒ red.
        /// </summary>
        [Theory]
        [InlineData("open",   true,  5.6f, 6.1f)]
        [InlineData("scrub",  true,  4.1f, 4.6f)]
        [InlineData("forest", true,  2.7f, 3.1f)]
        [InlineData("open",   false, 9.4f, 10.2f)]
        [InlineData("forest", false, 9.4f, 10.2f)]
        public void CE4621_AFactoredType_DrivesEachGroundClassAtItsFactor_AnUnfactoredOneIsUnchanged(string ground, bool factored, float min, float max)
        {
            var (repo, e, pool) = TrajectoryWorld(0f, startSpeed: 0f, vehicle: new VehicleParams
            {
                Class = VehicleClass.PersonalCar, WheelBase = 1.4f, MaxSpeedFwd = 10f, MaxAccel = 4.5f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                MaxLatAccel = 6f, LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f, AvoidanceRadius = 1f,
                OffRoadOpen = factored ? 0.6f : 0f, OffRoadScrub = factored ? 0.45f : 0f, OffRoadForest = factored ? 0.3f : 0f,
            });
            string surface = ground == "open" ? "water" : ground;   // open ground: no surface under the path (a far water pond makes the grid)
            string coords = ground == "open" ? "[[280,80],[290,80],[290,90],[280,90],[280,80]]" : "[[-50,-50],[200,-50],[200,50],[-50,50],[-50,-50]]";
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-100,-100,300,100],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"surface","surface":"SURF"},"geometry":{"type":"Polygon","coordinates":[COORDS]}},{"type":"Feature","properties":{"kind":"surface","surface":"scrub"},"geometry":{"type":"Polygon","coordinates":[[[260,60],[270,60],[270,70],[260,70],[260,60]]]}}]}"""
                .Replace("SURF", surface).Replace("COORDS", coords), "w"));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 6 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, min, max);
            Assert.Equal(factored, kin.SurfaceGrid != null);   // the grid is built only when a factored type moves
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4623</c> AB-2 (Animals AR-1) — a COW sent along a path at a right angle to it turns WHILE it moves (it steers round, the legged
        /// preset), never the person's turn-on-the-spot: by the time it faces its path it has walked several metres. 🔴 Red-proof: treat the
        /// Quadruped as a person in the steering (<c>person</c>) ⇒ it pivots in place ⇒ red.
        /// </summary>
        [Fact]
        public void CE4623_ACow_TurnsWhileItMoves_NeverOnTheSpot()
        {
            var north = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);   // its path runs east: a quarter turn to make
            var (repo, e, pool) = TrajectoryWorld(6f, startSpeed: 0f, facing: north, vehicle: VehiclePresets.GetPreset(VehicleClass.Quadruped));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var start = repo.GetComponent<SimTransform>(e).Position;
            float movedWhenFacing = -1f;
            for (int i = 0; i < 20 * 60 && movedWhenFacing < 0f; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e);
                var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                if (fwd.X > MathF.Cos(30f * MathF.PI / 180f)) movedWhenFacing = Vector3.Distance(start, tf.Position);
            }
            Assert.True(movedWhenFacing > 0.5f, $"a cow turns while it walks (moved {movedWhenFacing:F1} m by the time it faced its path)");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-4621</c> MC-2 (R-2084) — reading the surface grid costs nothing per frame: a factored body's steady move allocates 0 B.
        /// </summary>
        [Fact]
        public void CE4621_TheOffRoadFactor_AllocatesNothingPerSteadyFrame()
        {
            var (repo, e, pool) = TrajectoryWorld(0f, startSpeed: 0f, vehicle: new VehicleParams
            {
                Class = VehicleClass.PersonalCar, WheelBase = 1.4f, MaxSpeedFwd = 10f, MaxAccel = 4.5f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                MaxLatAccel = 6f, LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f, AvoidanceRadius = 1f,
                OffRoadOpen = 0.6f, OffRoadScrub = 0.45f, OffRoadForest = 0.3f,
            });
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-100,-100,300,100],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"surface","surface":"forest"},"geometry":{"type":"Polygon","coordinates":[[[-50,-50],[200,-50],[200,50],[-50,50],[-50,-50]]]}}]}""", "w"));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool) { ForceSerial = true };
            for (int i = 0; i < 120; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) kin.Execute(repo, 1f / 60f);
            long perFrame = (GC.GetAllocatedBytesForCurrentThread() - before) / 60;
            Assert.NotNull(kin.SurfaceGrid);
            // the integrator's own baseline (the query build) is measured by its existing rails; the factor adds nothing on top of it
            var plain = TrajectoryWorld(0f, startSpeed: 0f, vehicle: new VehicleParams
            {
                Class = VehicleClass.PersonalCar, WheelBase = 1.4f, MaxSpeedFwd = 10f, MaxAccel = 4.5f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)(0.6f),
                MaxLatAccel = 6f, LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f, AvoidanceRadius = 1f,
            });
            var kin2 = new CarKinematicsSystem(plain.Item3) { ForceSerial = true };
            for (int i = 0; i < 120; i++) { spatial.Execute(plain.Item1, 1f / 60f); kin2.Execute(plain.Item1, 1f / 60f); }
            long b2 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) kin2.Execute(plain.Item1, 1f / 60f);
            long plainPerFrame = (GC.GetAllocatedBytesForCurrentThread() - b2) / 60;
            Assert.True(perFrame <= plainPerFrame, $"the off-road factor adds allocation per frame: {perFrame} B vs {plainPerFrame} B without it");
            plain.Item3.Dispose(); plain.Item1.Dispose();
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>AQ88</c> A/B (R-265) — a PERSON can run, and his stance caps how fast: asked 5 m/s on a path, the pedestrian preset
        /// (a 6 m/s sprint) runs ≈ 5 upright, 3 crouched (× 0.5) and 1.2 prone (× 0.2) — Nav §11's ratios on the LOGICAL stance.
        /// 🔴 Red before: the preset capped every person at 2.0 m/s, and the stance changed nothing.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, 5.0f)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, 3.0f)]
        [InlineData(Fdp.Toolkit.Tkb.Domain.StanceId.Prone,    1.2f)]
        public void AQ88_APerson_Runs_AndHisStanceCapsHowFast(Fdp.Toolkit.Tkb.Domain.StanceId stance, float expected)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent { TargetStance = stance });
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, expected - 0.25f, expected + 0.05f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-1082</c> (Injury slice I-b; docs/DESIGN_Map_3D_Mode.md §6m C-2) — a WOUNDED person moves at his type's
        /// <c>WoundedSpeedFactor</c> beside the stance: it scales the 6 m/s sprint (the cap), so asked 5 m/s he makes 6 × 0.6 = 3.6; healthy ⇒ 5
        /// (the asked speed); an unset factor (0) ⇒ 5.
        /// 🔒 User, 2026-10-14: "when soldier is wounded his motion pattern could be degraded" — the 0.6 approved.
        /// </summary>
        [Theory]
        [InlineData(100f, 0.6f, 5.0f)]
        [InlineData(50f,  0.6f, 3.6f)]
        [InlineData(50f,  0f,   5.0f)]
        public void CE1082_AWoundedPerson_MovesAtHisTypesWoundedSpeed(float health, float factor, float expected)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f, WoundedSpeedFactor = factor });
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, expected - 0.25f, expected + 0.05f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2152</c> C-a (R-2011 C8) — a person carrying a casualty is slowed by the carry factor, dragging by the drag factor, beside
        /// the stance (the same 6 m/s sprint: × 0.5 carried ⇒ 3, × 0.3 dragged ⇒ 1.8; carrying nobody ⇒ 5, the path's speed).
        /// ✅ Red-proof: CarKinematicsSystem without the CarryLoad factor ⇒ he drags at full speed ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Behavior.Components.CarryMode.Seated,  false, 5.0f)]
        [InlineData(Fdp.Toolkit.Behavior.Components.CarryMode.Carried, true,  3.0f)]
        [InlineData(Fdp.Toolkit.Behavior.Components.CarryMode.Dragged, true,  1.8f)]
        public void CE2152_APersonCarrier_IsSlowedByWhatHeCarries(Fdp.Toolkit.Behavior.Components.CarryMode mode, bool loaded, float expected)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            repo.AddComponent(e, new Fdp.Toolkit.Behavior.Components.PersonCarrier
                { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f, DragBehindMetres = 1f });
            var buffer = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            if (loaded)
            {
                buffer.Passengers[0] = repo.CreateEntity();
                buffer.SetMode(0, mode);
                buffer.Count = 1;
            }
            repo.AddComponent(e, buffer);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, expected - 0.25f, expected + 0.05f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-8341</c> (T-a, R-2017 T3) — a person carrying a WEAPON is slowed by the weapon's own <c>Mountable.CarrySpeedFactor</c> (the 6 m/s sprint × 0.6 ⇒ 3.6), and the move phase
        /// reads that factor on ANOTHER entity (the load) — declared as a stable read, so under <c>HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1</c> it does not throw.
        /// 🔴 Red before (split <c>dt-flight-log</c>, read check on): <c>ParallelReadCheck: a read of Mountable on entity 6 while processing 5</c> from <c>CarryLoad.Factor</c>.
        /// </summary>
        [Fact]
        public void CE8341_APersonCarryingAWeapon_IsSlowedByItsFactor_AndTheReadIsDeclared()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PersonCarrier>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Mountable>();
            repo.AddComponent(e, new Fdp.Toolkit.Behavior.Components.PersonCarrier { CarrySpeedFactor = 0.5f, DragSpeedFactor = 0.3f, DragBehindMetres = 1f });
            var weapon = repo.CreateEntity();
            repo.AddComponent(weapon, new Fdp.Toolkit.Combat.Mountable { CarrySpeedFactor = 0.6f });
            var buffer = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            buffer.Passengers[0] = weapon;
            buffer.SetMode(0, Fdp.Toolkit.Behavior.Components.CarryMode.Carried);
            buffer.Count = 1;
            repo.AddComponent(e, buffer);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float top = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.InRange(top, 3.6f - 0.25f, 3.6f + 0.05f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2059</c> — a vehicle on a one-shot path brakes on the approach and comes to rest within the arrival radius of
        /// the path's end — the same standard as Direct mode's rail above (the speed controller's lag is the residue).
        /// 🔴 Red before: it commanded 0 only at the end and rolled on (measured live 11 m past the end node).
        /// </summary>
        [Fact]
        public void CE2059_APath_BrakesToItsEnd_WithoutOvershooting()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 10f, startSpeed: 10f);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float farthest = 0f;
            for (int i = 0; i < 40 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                farthest = MathF.Max(farthest, repo.GetComponent<SimTransform>(e).Position.X);
            }
            var nav = repo.GetComponent<NavState>(e);
            Assert.Equal(1, nav.HasArrived);
            Assert.True(farthest <= 105f, $"overshot the path's end at x=100 to x={farthest:F1} (arrival radius 5 m)");
            Assert.True(repo.GetComponent<VehicleState>(e).Speed < 0.5f);
            pool.Dispose();
            repo.Dispose();
        }
    
        /// <summary>
        /// ⭐ <c>CE-2198</c> (behaviors handoff ①, live <c>ua-tank-corner</c>) — a TANK sent 37 m at its top speed (20 m/s, braking 4 m/s²) with
        /// a 2 m arrival radius stops within it, on a path (the move a <c>LocomotionMoveTo</c> issues) and driven direct — never its ~26 m
        /// braking distance past the point (measured live: 9 m, then 26 m past, inside a building).
        /// </summary>
        [Theory]
        [InlineData(KinematicsMode.CustomTrajectory)]
        [InlineData(KinematicsMode.Direct)]
        public void CE2198_ATankSentAShortWayAtItsTopSpeed_StopsWithinItsArrivalRadius(KinematicsMode mode)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 20f, startSpeed: 0f);
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(37f, 0f, 0f) }, 8);
            var nav0 = repo.GetComponent<NavState>(e);
            nav0.Mode = mode;
            nav0.TrajectoryId = 8;
            nav0.ArrivalRadius = 2f;
            nav0.FinalDestination = new Vector3(37f, 0f, 0f);
            repo.SetComponent(e, nav0);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float farthest = 0f, top = 0f;
            for (int i = 0; i < 30 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                farthest = MathF.Max(farthest, repo.GetComponent<SimTransform>(e).Position.X);
                top = MathF.Max(top, repo.GetComponent<VehicleState>(e).Speed);
            }
            Assert.Equal(1, repo.GetComponent<NavState>(e).HasArrived);
            Assert.True(farthest <= 37f + 2f, $"{mode}: overshot x=37 to x={farthest:F1} (top {top:F1} m/s; arrival radius 2 m)");
            var end = repo.GetComponent<SimTransform>(e).Position.X;
            Assert.True(MathF.Abs(end - 37f) <= 2f, $"{mode}: came to rest at x={end:F1}");   // 🔴 measured: arrived, then drove off to x=440
            Assert.True(repo.GetComponent<VehicleState>(e).Speed < 0.5f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2206</c> (behaviors handoff, live <c>ua-javelin-lock</c>) — an M1 sent 2.3 m to its LEFT (inside its ~6.6 m turning circle)
        /// arrives within its 2 m radius, on a path and driven direct: it drives on, turns back round and comes to the point, in a bounded
        /// excursion — never orbiting it (measured live: 60 s round a ~5 m circle, the move never ended).
        /// </summary>
        [Theory]
        [InlineData(KinematicsMode.CustomTrajectory)]
        [InlineData(KinematicsMode.Direct)]
        public void CE2206_AHullSentToAPointInsideItsTurningCircle_Arrives(KinematicsMode mode)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f);
            var point = new Vector3(0.5f, 2.3f, 0f);
            Assert.True(CarKinematicsSystem.InsideTurningCircle(repo.GetComponent<VehicleParams>(e), Vector2.Zero, Vector2.UnitX, new Vector2(point.X, point.Y)));
            pool.RegisterTrajectoryWithKey(new[] { Vector3.Zero, point }, 9);
            var nav0 = repo.GetComponent<NavState>(e);
            nav0.Mode = mode;
            nav0.TrajectoryId = 9;
            nav0.ArrivalRadius = 2f;
            nav0.FinalDestination = point;
            repo.SetComponent(e, nav0);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float farthest = 0f;
            int arrivedAt = -1;
            for (int i = 0; i < 60 * 60 && arrivedAt < 0; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                farthest = MathF.Max(farthest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(point.X, point.Y)));
                if (repo.GetComponent<NavState>(e).HasArrived == 1) arrivedAt = i;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(arrivedAt >= 0, $"{mode}: never arrived in 60 s — at ({end.X:F1}, {end.Y:F1}), farthest {farthest:F1} m");
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(point.X, point.Y)) <= 2.5f, $"{mode}: arrived at ({end.X:F1}, {end.Y:F1})");
            Assert.True(farthest < 30f, $"{mode}: an excursion of {farthest:F1} m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2198</c> (behaviors handoff ②, live <c>ua-tank-corner</c>) — a ground vehicle driven at a building's wall STOPS at it: inside
        /// the solid footprint the surface sampler offers only the roof, and the hull was lifted onto the 15 m roof. ✅ Red-proof: the mover
        /// without the wall rule ⇒ z = 12 ⇒ red.
        /// </summary>
        [Fact]
        public void CE2198_AVehicleDrivenAtABuilding_StopsAtItsWall_NeverOnItsRoof()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 10f, startSpeed: 0f);
            const string wall = "\"walls\":[{\"from\":[0,0],\"to\":[20,0]},{\"from\":[20,0],\"to\":[20,20]},{\"from\":[20,20],\"to\":[0,20]},{\"from\":[0,20],\"to\":[0,0]}]";
            string storey = "{\"height\":3," + wall + "}";
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"R\",\"building\":{\"footprint\":[[0,0],[20,0],[20,20],[0,20]]," +
                "\"storeys\":[" + storey + "," + storey + "," + storey + "," + storey + "]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[30,-10]}}]}"));
            var nav0 = repo.GetComponent<NavState>(e);
            nav0.Mode = KinematicsMode.Direct;
            nav0.ArrivalRadius = 2f;
            nav0.FinalDestination = new Vector3(45f, 0f, 0f);   // inside the building
            repo.SetComponent(e, nav0);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float topZ = 0f, farthest = 0f;
            for (int i = 0; i < 20 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                topZ = MathF.Max(topZ, p.Z);
                farthest = MathF.Max(farthest, p.X);
            }
            Assert.True(topZ < 0.5f, $"lifted to z={topZ:F1}");
            Assert.True(farthest <= 30.5f, $"inside the building at x={farthest:F1}");
            pool.Dispose();
            repo.Dispose();
        }

        // ── CE-3286 (R-3025; docs/designs/motion-models/DESIGN_Motion_Domains.md §5f) — a hull never enters a building; a held one backs out ──

        /// <summary>A 60 × 30 m solid block (test-town's form: a building polygon with a height) whose south wall runs along y = 10.</summary>
        private const string BlockWorld =
            "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
            "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"height\":15,\"label\":\"Block\"}," +
            "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,10],[60,10],[60,40],[0,40],[0,10]]]}}]}";

        /// <summary>
        /// The tank preset (7.0 × 3.5 m, turn radius ~6.3 m) at <paramref name="start"/> facing <paramref name="facing"/>, on a path through
        /// <paramref name="path"/> (or driven direct to its last point), beside <see cref="BlockWorld"/>; with the watchdog's
        /// <see cref="FrustrationTicks"/> (the recovery's state) unless <paramref name="recovery"/> is off.
        /// </summary>
        private static (EntityRepository Repo, Entity E, TrajectoryPoolManager Pool) HullWorld(Vector2 start, Quaternion facing, Vector3[] path,
            KinematicsMode mode = KinematicsMode.CustomTrajectory, float arrivalRadius = 2f, float startSpeed = 0f, bool recovery = true,
            Fdp.Toolkit.Terrain.TerrainWorld? world = null)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: startSpeed, facing: facing, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world ?? Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(BlockWorld));
            if (recovery)
            {
                repo.RegisterComponent<FrustrationTicks>();
                repo.AddComponent(e, new FrustrationTicks());
            }
            var tf = repo.GetComponent<SimTransform>(e);
            tf.Position = new Vector3(start.X, start.Y, 0f);
            repo.SetComponent(e, tf);
            repo.SetComponent(e, new SimVelocity { Linear = new Vector3(Vector2.Transform(Vector2.UnitX, facing) * startSpeed, 0f) });
            pool.RegisterTrajectoryWithKey(path, 11);
            var nav = repo.GetComponent<NavState>(e);
            nav.Mode = mode;
            nav.TrajectoryId = 11;
            nav.ArrivalRadius = arrivalRadius;
            nav.FinalDestination = path[^1];
            repo.SetComponent(e, nav);
            return (repo, e, pool);
        }

        /// <summary>How deep (m) the hull's deepest corner stands inside the block (0 = none inside).</summary>
        private static float CornerDepth(EntityRepository repo, Entity e)
        {
            var p = repo.GetComponent<VehicleParams>(e);
            var tf = repo.GetComponent<SimTransform>(e);
            var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
            var c = new Vector2(tf.Position.X, tf.Position.Y);
            float deepest = 0f;
            foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
            {
                var k = CarKinem.Controllers.HullClearance.Corner(c, f, a * p.Length * 0.5f, b * p.Width * 0.5f);
                if (k.X > 0f && k.X < 60f && k.Y > 10f && k.Y < 40f) deepest = MathF.Max(deepest, MathF.Min(k.Y - 10f, MathF.Min(k.X, 60f - k.X)));
            }
            return deepest;
        }

        private static readonly Quaternion FacingNorth = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f);

        /// <summary>
        /// ⭐⭐ <c>CE-3286</c> A — a tank driven NOSE-FIRST at a wall stops with its nose AT the wall: no corner ever inside. 📌 Live
        /// <c>ua-tank-corner</c>: the centre-only guard (CE-2198) let the front half stand in the block. No recovery here — the guard alone.
        /// 🔴 Red-proof: trace the centre only ⇒ the nose 3.5 m deep.
        /// </summary>
        [Fact]
        public void CE3286_AHullDrivenNoseFirstAtAWall_StopsWithNoCornerInside()
        {
            var (repo, e, pool) = HullWorld(new Vector2(30f, -15f), FacingNorth, new[] { new Vector3(30f, -15f, 0f), new Vector3(30f, 25f, 0f) },
                                            mode: KinematicsMode.Direct, recovery: false);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float deepest = 0f, northmost = float.MinValue;
            for (int i = 0; i < 15 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                northmost = MathF.Max(northmost, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            Assert.True(northmost >= 10f - 3.5f - 0.6f, $"stopped short of the wall: the centre reached y={northmost:F2}");   // it drove up to it
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3286</c> B, the "smart" half (R-3025) — a tank STANDING nose to the wall (0.3 m off it) on a new path west along the wall:
        /// its way on is not clear (a left turn at full lock carries the nose into the block), so it BACKS OUT before it touches the wall, then
        /// drives its path and arrives — never touching the wall, never a corner inside. 📌 Live <c>ua-technical-scoot</c>: held 207 s.
        /// 🔴 Red-proofs: no recovery ⇒ never arrives (held); a fixed 1 m back-up instead of the rollout ⇒ it touches the wall again.
        /// </summary>
        [Fact]
        public void CE3286_AHullStandingNoseToAWall_BacksOutFirst_ThenDrivesItsPathAlongTheWall()
        {
            var start = new Vector2(30f, 10f - 3.5f - 0.3f);
            var (repo, e, pool) = HullWorld(start, FacingNorth,
                new[] { new Vector3(start.X, start.Y, 0f), new Vector3(20f, 3f, 0f), new Vector3(-30f, 3f, 0f) });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float deepest = 0f, slowest = 0f;
            bool touched = false;
            int arrivedAt = -1;
            for (int i = 0; i < 60 * 60 && arrivedAt < 0; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                slowest = MathF.Min(slowest, repo.GetComponent<VehicleState>(e).Speed);
                touched |= repo.GetComponent<FrustrationTicks>(e).WallHeldSeconds > 0f;
                if (repo.GetComponent<NavState>(e).HasArrived == 1) arrivedAt = i;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(arrivedAt >= 0, $"never arrived in 60 s — at ({end.X:F1}, {end.Y:F1}), recoveries {repo.GetComponent<FrustrationTicks>(e).Recoveries}");
            Assert.True(slowest < -0.5f, $"it never backed (slowest {slowest:F2} m/s)");
            Assert.False(touched, "it touched the wall — the recovery ended before its way on was clear");
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3286</c> B, the reactive half — a tank already ROLLING north at 2 m/s with its nose 0.3 m off the wall, on a path that
        /// turns west along it, is HELD at the wall (its left turn carries the nose in), backs out and drives on to the path's end, held ONCE —
        /// never back in the same situation. 📌 Live <c>ua-tank-corner</c>: four more moves were issued and each was held again.
        /// 🔴 Red-proof: no recovery ⇒ held for good.
        /// </summary>
        [Fact]
        public void CE3286_AHullHeldAtAWall_BacksOut_AndDrivesOn_HeldOnlyOnce()
        {
            var start = new Vector2(30f, 10f - 3.5f - 0.3f);
            var (repo, e, pool) = HullWorld(start, FacingNorth,
                new[] { new Vector3(start.X, start.Y, 0f), new Vector3(30f, 7f, 0f), new Vector3(-30f, 4f, 0f) }, startSpeed: 2f);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float deepest = 0f;
            int holds = 0, arrivedAt = -1;
            bool wasHeld = false;
            for (int i = 0; i < 60 * 60 && arrivedAt < 0; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                bool isHeld = repo.GetComponent<FrustrationTicks>(e).WallHeldSeconds > 0f;
                if (isHeld && !wasHeld) holds++;
                wasHeld = isHeld;
                if (repo.GetComponent<NavState>(e).HasArrived == 1) arrivedAt = i;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(arrivedAt >= 0, $"never arrived in 60 s — at ({end.X:F1}, {end.Y:F1}), recoveries {repo.GetComponent<FrustrationTicks>(e).Recoveries}");
            Assert.True(holds <= 1, $"held at the wall {holds} times — it drove back into the same situation");
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-18116</c> (user, `2026-12-30`: <i>"maybe the car stuck recovery code is too dumb?"</i>) — a car whose PATH runs too close round a building's corner is held there, backs
        /// out, SWINGS WIDE past the corner and arrives. 📌 lc-showcase-square: a police car drove into one shop corner five times in 40 s, in a street 21.6 m wide; these six stood for good.
        /// 🔴 Red-proofs: <c>WideAt</c> = 0 · the progress not taken back (<c>Rewound</c>) · the try held at once counted ⇒ rows red.
        /// </summary>
        [Theory]
        [InlineData(1.2f, 0f, 5f)]
        [InlineData(1.2f, 1f, 5f)]
        [InlineData(1.2f, 1f, 10f)]
        [InlineData(1.5f, 1f, 5f)]
        [InlineData(1.5f, 1f, 10f)]
        [InlineData(1.8f, 1f, 5f)]
        public void CE18116_ACarOnAPathTooCloseRoundACorner_SwingsWide_AndArrives(float offTheWall, float turnsEarly, float speed)
        {
            var south = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 4.6f; car.Width = 2.04f;   // the police Defender's hull
            var (repo, e, pool) = HullWorld(new Vector2(-offTheWall, 34f), south,
                new[] { new Vector3(-offTheWall, 34f, 0f), new Vector3(-offTheWall, 10f + turnsEarly, 0f), new Vector3(30f, -20f, 0f) }, startSpeed: 5f);
            repo.SetComponent(e, car);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = speed; repo.SetComponent(e, nav);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float deepest = 0f;
            bool held = false;
            int arrivedAt = -1;
            for (int i = 0; i < 30 * 60 && arrivedAt < 0; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                held |= repo.GetComponent<FrustrationTicks>(e).WallHeldSeconds > 0f;
                if (repo.GetComponent<NavState>(e).HasArrived == 1) arrivedAt = i;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            // ⭐ CE-18130 — at 5 m/s it now rounds this corner without being held at all (its turn is taken gentler while its tail would swing in); the faster ones are still held
            if (speed > 5f) Assert.True(held, "the corner never held it — the case proves nothing");
            Assert.True(arrivedAt >= 0, $"never arrived in 30 s — at ({end.X:F1}, {end.Y:F1}), recoveries {repo.GetComponent<FrustrationTicks>(e).Recoveries}");
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-5052</c> — a hull TURNING beside a building's convex corner never swings its long side onto it: 📐 live (Stechovice) a recovery reversing
        /// while turning put a house's corner ~1 m inside an M1's left-rear quarter, between the traced corners, and held it there both ways for good.
        /// A hull whose side already crosses the wall may still turn back out.
        /// </summary>
        [Fact]
        public void CE5052_APivotBesideACorner_IsRefused_ATurnBackOut_IsNot()
        {
            string world = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"height\":8,\"label\":\"Diamond\"}," +
                "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[0,0],[-4.24,4.24],[-8.49,0],[-4.24,-4.24],[0,0]]]}}]}";
            var q = new Fdp.Toolkit.Terrain.TerrainWorldQuery(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(world));
            const float L = 7.93f, W = 3.66f;
            var at = new Vector2(W * 0.5f + 0.1f, 2.7f);   // the left side 0.1 m east of the house's east corner, which lies 2.7 m behind the centre
            static Vector2 Turned(float deg) { float r = -deg * MathF.PI / 180f; return new Vector2(-MathF.Sin(r), MathF.Cos(r)); }   // clockwise from north: the tail swings west
            Assert.False(CarKinem.Controllers.HullClearance.StepBlocked(q, at, Vector2.UnitY, 0f, at + new Vector2(0f, 0.5f), Vector2.UnitY, 0f, L, W));   // straight on: free
            foreach (float deg in new[] { 6f, 10f })
                Assert.True(CarKinem.Controllers.HullClearance.StepBlocked(q, at, Vector2.UnitY, 0f, at, Turned(deg), 0f, L, W), $"a {deg}° pivot swung the side onto the corner");
            Assert.False(CarKinem.Controllers.HullClearance.StepBlocked(q, at, Turned(10f), 0f, at, Turned(6f), 0f, L, W));   // already across: turning back out is free

            // ⭐ the live house's case: WALL PANELS (here a garden wall's east end at x 80, y 10) — the side 0.2 m east of its end
            var g = new Fdp.Toolkit.Terrain.TerrainWorldQuery(GardenWall(2.0f));
            var by = new Vector2(80f + 0.2f + W * 0.5f, 10f + 2.7f);
            Assert.False(CarKinem.Controllers.HullClearance.StepBlocked(g, by, Vector2.UnitY, 0f, by + new Vector2(0f, 0.5f), Vector2.UnitY, 0f, L, W));
            foreach (float deg in new[] { 10f, 15f })
                Assert.True(CarKinem.Controllers.HullClearance.StepBlocked(g, by, Vector2.UnitY, 0f, by, Turned(deg), 0f, L, W), $"a {deg}° pivot swung the side onto the wall's end");
        }

        /// <summary>
        /// ⭐ <c>CE-3286</c> — a point beside the wall that the hull's centre cannot reach (the live hide 2.25 m off the L-Block, a 7 m hull
        /// arriving nose-first, here with a 1 m radius) is REACHED when the nose meets the wall — not a hold to back out of. 🔴 Red-proof:
        /// drop the rule ⇒ never arrives.
        /// </summary>
        [Fact]
        public void CE3286_APointBesideTheWall_IsReached_WhenTheNoseMeetsTheWall()
        {
            var (repo, e, pool) = HullWorld(new Vector2(30f, -15f), FacingNorth,
                new[] { new Vector3(30f, -15f, 0f), new Vector3(30f, 7.75f, 0f) }, arrivalRadius: 1f);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            int arrivedAt = -1;
            float deepest = 0f;
            for (int i = 0; i < 30 * 60 && arrivedAt < 0; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                if (repo.GetComponent<NavState>(e).HasArrived == 1) arrivedAt = i;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(arrivedAt >= 0, $"never arrived — at ({end.X:F1}, {end.Y:F1})");
            Assert.InRange(end.Y, 10f - 3.5f - 0.6f, 10f - 3.5f + 0.05f);   // the nose at the wall
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>A height-grid hillside (the ground model of basic-desert's ridge): flat to y = 0, then rising 0.3 m per metre (the
        /// hill attack's ridge is 0.1–0.31).</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld Hillside()
        {
            var sb = new System.Text.StringBuilder("ncols 21\nnrows 21\nxllcenter -100\nyllcenter -100\ncellsize 10\nNODATA_value -9999\n");
            for (int row = 0; row < 21; row++)
            {
                float y = -100f + (20 - row) * 10f;
                string z = (MathF.Max(0f, y) * 0.3f).ToString(System.Globalization.CultureInfo.InvariantCulture);
                for (int c = 0; c < 21; c++) sb.Append(z).Append(c < 20 ? " " : "\n");
            }
            string grid = sb.ToString();
            const string geojson = "{ \"type\": \"FeatureCollection\", \"hrot\": { \"schemaVersion\": 1, \"bounds\": [-100, -100, 100, 100], "
                + "\"groundZ\": 0, \"heightGrid\": \"hill.height.asc\" }, \"features\": [] }";
            return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(geojson, "hill", new Fdp.Toolkit.Terrain.TerrainAssets { ReadFile = n => n == "hill.height.asc" ? grid : null });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4041</c> — a tank drives UP A HILLSIDE it can climb (0.3 m/m on a height grid, far under <see cref="CarKinematicsSystem.VehicleMaxClimbSlope"/>):
        /// it is never held. 📌 ua-hill-attack: each corner's rise was read against the hull CENTRE's height, so at the ramp's foot a corner
        /// half a hull ahead (L/2 × slope above the centre) "rose like a wall" past 0.5 m — every tank was held there and backed out again.
        /// 🔴 Red-proof: the rise against the centre's height ⇒ held at the foot.
        /// </summary>
        [Fact]
        public void CE4041_AHullDrivesUpARampItCanClimb_NeverHeld()
        {
            var (repo, e, pool) = HullWorld(new Vector2(30f, -15f), FacingNorth, new[] { new Vector3(30f, -15f, 0f), new Vector3(30f, 25f, 7.5f) },
                                            mode: KinematicsMode.Direct, recovery: false, world: Hillside());
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 20 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(end.Y > 20f, $"held on the ramp at y={end.Y:F1} (z {end.Z:F2})");
            Assert.InRange(end.Z, 0.3f * end.Y - 0.1f, 0.3f * end.Y + 0.1f);   // on the ramp surface
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3286</c> — a hull LEFT half inside a block (spawned there, or by the old centre-only guard) is not walled in: its nose 1.5 m
        /// in, sent south, it drives out. 🔴 Red-proof: block a corner whose surface already rose ⇒ it never moves.
        /// </summary>
        [Fact]
        public void CE3286_AHullLeftHalfInsideABlock_CanDriveOut()
        {
            var start = new Vector2(30f, 10f - 3.5f + 1.5f);
            var (repo, e, pool) = HullWorld(start, FacingNorth,
                new[] { new Vector3(start.X, start.Y, 0f), new Vector3(30f, -30f, 0f) }, recovery: false);
            var nav = repo.GetComponent<NavState>(e);
            nav.ReverseAllowed = 1;   // it backs straight out (a forward turn would swing the nose further in)
            repo.SetComponent(e, nav);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 20 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(end.Y < start.Y - 10f, $"walled in: still at y={end.Y:F1} (started {start.Y:F1})");
            Assert.True(CornerDepth(repo, e) <= 0.05f, "still inside");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3286</c> — a hull HELD at the wall while it steers for a point off to its side keeps its HEADING: the refused step is
        /// refused whole, so no corner rotates in. 📌 Live: held hulls' headings crept ~1°/s (the one tick of speed the controller gives
        /// before the hold zeroes it), sweeping a corner into the block. No recovery — the guard alone. 🔴 Red-proof: keep the position, let
        /// the heading turn ⇒ it creeps while held.
        /// </summary>
        [Fact]
        public void CE3286_AHeldHull_KeepsItsHeading()
        {
            // 6 m beside its path (x = 30, north into the block) and 9 m from the wall: it is still turning onto the path when the nose meets
            // the wall, so the follower keeps steering while held
            var (repo, e, pool) = HullWorld(new Vector2(24f, 1f), FacingNorth, new[] { new Vector3(30f, -20f, 0f), new Vector3(30f, 30f, 0f) },
                                            recovery: false);
            var nav0 = repo.GetComponent<NavState>(e);
            nav0.ProgressS = 21f;
            repo.SetComponent(e, nav0);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float? heldYaw = null;
            float creep = 0f, deepest = 0f;
            for (int i = 0; i < 20 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
                float yaw = YawOf(repo, e);
                bool standing = MathF.Abs(repo.GetComponent<VehicleState>(e).Speed) < 1e-4f && i > 60;
                if (standing && heldYaw is null) heldYaw = yaw;
                if (standing && heldYaw is float h) creep = MathF.Max(creep, MathF.Abs(MathF.IEEERemainder(yaw - h, 2f * MathF.PI)));
            }
            Assert.NotNull(heldYaw);   // it reached the wall and was held
            Assert.True(creep < 0.01f, $"the heading crept {creep * 180f / MathF.PI:F1}° while held");
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3287</c> (R-3026; Motion Domains §5g; user: <i>"I have seen destroyed vehicle still moving, maybe being pushed by people
        /// coming close"</i> · <i>"parked vehicles should not be pushed either"</i>) — a WRECK, and a PARKED live tank, with no move, beside
        /// which a man stands 4 m off, are not moved: avoidance's separation push (inside twice the avoidance radius, 10 m for the tank)
        /// drives only a vehicle that is driving. 📐 Measured red before: the wreck was pushed ~10 m. 🔴 Red-proof: push a vehicle with no
        /// wanted speed ⇒ both move.
        /// </summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(3000f)]
        public void CE3287_AWreck_OrAParkedVehicle_IsNotPushedByAManBesideIt(float health)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 0f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            var nav = repo.GetComponent<NavState>(e);
            nav.Mode = KinematicsMode.None;
            nav.TargetSpeed = 0f;
            repo.SetComponent(e, nav);
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 3000f });
            Stander(repo, new Vector3(0f, 4f, 0f));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var p = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(new Vector2(p.X, p.Y).Length() < 0.05f, $"the wreck was pushed to ({p.X:F2}, {p.Y:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3287</c> — a WRECK whose move the brain has not ended yet (CE-3091 runs on the brain, a frame or more later) does not drive
        /// it: on a path at 5 m/s with Health 0 it stays put. 🔴 Red-proof: drop the wreck test ⇒ it drives the path.
        /// </summary>
        [Fact]
        public void CE3287_AWreck_DoesNotDriveTheMoveItStillHas()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 3000f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 5 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var p = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(new Vector2(p.X, p.Y).Length() < 0.05f, $"the wreck drove to ({p.X:F2}, {p.Y:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>A man whose Health is <paramref name="health"/> of 100, incapacitated below 30 %, wounded below 60 %.</summary>
        private static void Hurt(EntityRepository repo, Entity e, float health)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>())
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.InjuryThresholds>())
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.InjuryThresholds>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = health, Max = 100f });
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2321</c> (R-3027) — a MAN DOWN (dead, or incapacitated) is neither pushed nor turned by a man standing 0.6 m north of
        /// him; the same man fit (the control) is pushed off and turned away — which proves the encounter is close enough to matter.
        /// 📌 Live: a lying body was shoved and turned to face away from whoever came close. 🔴 Red-proof: drop the down test ⇒ he moves.
        /// </summary>
        [Theory]
        [InlineData(0f, false, false)]    // dead
        [InlineData(20f, false, false)]   // incapacitated
        [InlineData(45f, true, false)]    // ⭐ CE-18124 — a wounded CIVILIAN, on his feet, waiting for the medic. 🔴 Red-proof: waitsHurt false ⇒ he steps aside
        [InlineData(45f, false, true)]    // ⭐ CE-13388 — a wounded SOLDIER still gives way (📐 bc-room-clear's blue-on-blue). 🔴 Red-proof: the civilian gate dropped ⇒ he holds ⇒ red
        [InlineData(100f, false, true)]   // fit — the control
        public void CE2321_AManDown_IsNotPushedNorTurned_ByAManBesideHim(float health, bool civilian, bool moves)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 0f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            if (civilian) repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
            var nav = repo.GetComponent<NavState>(e);
            nav.Mode = KinematicsMode.None;
            nav.TargetSpeed = 0f;
            repo.SetComponent(e, nav);
            Hurt(repo, e, health);
            Stander(repo, new Vector3(0f, 0.6f, 0f));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 5 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var p = repo.GetComponent<SimTransform>(e).Position;
            float moved = new Vector2(p.X, p.Y).Length(), turned = MathF.Abs(YawOf(repo, e));
            if (moves)
                Assert.True(moved > 0.1f && turned > 0.2f, $"the fit man was not pushed ({moved:F2} m, {turned:F2} rad) — this proves nothing");
            else
                Assert.True(moved < 0.01f && turned < 0.01f, $"the man down was pushed {moved:F2} m and turned {turned:F2} rad");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-13378</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — a man walking up to the one he fights gets within an arm's reach (1.5 m), and in a brawl the other holds his
        /// ground (a policeman gives way a step); two men not fighting keep their distance as before. 🔴 Red-proof: the brawlers' exemption dropped ⇒ the standing man is pushed away and never reached.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Civilians.CivilianMode.Brawl, Fdp.Toolkit.Civilians.CivilianMode.Brawl, true)]
        [InlineData(Fdp.Toolkit.Civilians.CivilianMode.Riot, Fdp.Toolkit.Civilians.CivilianMode.None, true)]   // ⭐ CE-15052 — a rioter at a policeman (📐 ua-civ-melee). 🔴 Red-proof: the rule dropped
        [InlineData(Fdp.Toolkit.Civilians.CivilianMode.Routine, Fdp.Toolkit.Civilians.CivilianMode.Routine, false)]
        [InlineData(Fdp.Toolkit.Civilians.CivilianMode.None, Fdp.Toolkit.Civilians.CivilianMode.Casualty, true, true)]   // ⭐ CE-15056 — a medic at the hurt man he has taken (📐 T119). 🔴 Red-proof: either half of the rule dropped
        public void CE13378_AManWalksUpToTheOneHeFights_WithinReach(Fdp.Toolkit.Civilians.CivilianMode walks, Fdp.Toolkit.Civilians.CivilianMode standing, bool fighting, bool medic = false)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var pool = new TrajectoryPoolManager();
            Entity Man(float x, Fdp.Toolkit.Civilians.CivilianMode mode)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState());
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = SimMath.FacingEast });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new SimVelocity());
                var body = VehiclePresets.GetPreset(VehicleClass.Pedestrian);
                if (mode == Fdp.Toolkit.Civilians.CivilianMode.None) body.AvoidanceRadius = Fdp.Toolkit.Tkb.Domain.VehicleParametersDto.CloseOrderAvoidanceRadius;   // of the forces: he stands in close order (CE-2336)
                repo.AddComponent(e, body);
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
                repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
                repo.AddComponent(e, new Fdp.Toolkit.Creatures.Demeanour { Mode = mode });
                return e;
            }
            var walker = Man(0f, walks);
            var stands = Man(4f, standing);
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(4f, 0f, 0f) }, 100);
            repo.AddComponent(walker, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 100, TargetSpeed = 1.4f, ArrivalRadius = 1f, FinalDestination = new Vector3(4f, 0f, 0f) });
            repo.AddComponent(stands, new NavState());
            if (medic)
            {
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>();
                repo.AddComponent(walker, new Fdp.Toolkit.Combat.Components.CasualtyClaim { Casualty = (long)stands.PackedValue, Until = 1000 });
                repo.SetComponent(walker, VehiclePresets.GetPreset(VehicleClass.Pedestrian));   // ⭐ a paramedic keeps a civilian's distance (0.8 m), not the forces'
            }
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue;
            for (int i = 0; i < 8 * 60; i++)
            {
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) { repo.Tick(); repo.CaptureLastTick(); }   // as the kernel does before the phase
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                nearest = MathF.Min(nearest, Vector3.Distance(repo.GetComponent<SimTransform>(walker).Position, repo.GetComponent<SimTransform>(stands).Position));
            }
            float pushed = MathF.Abs(repo.GetComponent<SimTransform>(stands).Position.X - 4f);
            if (fighting)
            {
                Assert.True(nearest < Fdp.Toolkit.Combat.Melee.ReachMetres, $"nearest {nearest:0.00} m");
                if (standing == Fdp.Toolkit.Civilians.CivilianMode.Brawl || medic) Assert.True(pushed < 0.6f, $"pushed {pushed:0.00} m");
            }
            else Assert.True(nearest > Fdp.Toolkit.Combat.Melee.ReachMetres, $"nearest {nearest:0.00} m");
        }

        /// <summary>⭐⭐ <c>CE-13472</c> — a prisoner in CUFFS is led by the arm: the man holding him walks, and he walks level with him, within 1 m, though he started behind; the two do not push each other apart.
        /// A man merely detained is not led: he stands. 🔴 Red-proof: <c>LedByTheArm</c> returning false ⇒ row 1.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13472_APrisonerInCuffs_WalksBesideTheManLeadingHim(bool cuffed)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Civilians.Custody>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var pool = new TrajectoryPoolManager();
            Entity Man(Vector3 at, float speed)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState());
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = SimMath.FacingEast });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new SimVelocity());
                repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
                repo.AddComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(100f, 0f, 0f), TargetSpeed = speed, ArrivalRadius = 0.5f });
                return e;
            }
            var officer = Man(Vector3.Zero, 1.4f);
            var prisoner = Man(new Vector3(-1.5f, 0.3f, 0f), 0f);
            repo.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Detained = 1, Restrained = cuffed ? (byte)1 : (byte)0, HeldBy = officer });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float farthest = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) { repo.Tick(); repo.CaptureLastTick(); }   // as the kernel does before the phase
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                if (i > 4 * 60) farthest = MathF.Max(farthest, Vector3.Distance(repo.GetComponent<SimTransform>(officer).Position, repo.GetComponent<SimTransform>(prisoner).Position));
            }
            float walked = repo.GetComponent<SimTransform>(officer).Position.X;
            Assert.True(walked > 10f, $"the officer walked {walked:0.0} m — this proves nothing");
            if (cuffed) Assert.True(farthest < 1f, $"{farthest:0.00} m from the man leading him");
            else Assert.True(farthest > 5f, $"a man not in cuffs was led ({farthest:0.00} m)");
        }

        /// <summary>⭐⭐ <c>CE-13379</c> — a dog that ATTACKS runs up to its man, within a bite (1.5 m), though he stands where it is going; a calm one keeps its distance. 📐 s6-dog-attack: it went round him
        /// 2 to 3 m off for good. 🔴 Red-proof: the attacking animal left out of <c>goesForAMan</c> ⇒ row 1.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13379_AnAttackingDog_ReachesItsMan(bool attacks)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>(); repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var pool = new TrajectoryPoolManager();
            Entity Body(float x, VehicleParams body, float radius)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState()); repo.AddComponent(e, new SimVelocity()); repo.AddComponent(e, body);
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, 0f, 0f), Rotation = SimMath.FacingEast });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = radius, CollisionLayer = 1 });
                return e;
            }
            var man = Body(8f, VehiclePresets.GetPreset(VehicleClass.Pedestrian), 0.4f); repo.AddComponent(man, new NavState());
            var dog = Body(0f, new VehicleParams { Class = VehicleClass.Quadruped, Length = 0.9f, Width = 0.3f, WheelBase = 0.54f, MaxSpeedFwd = 12f, MaxAccel = 4f, MaxDecel = 6f, MaxSteerAngle = (Fdp.Core.Angle)0.9f, MaxSteerRate = 2.5f,
                MaxLatAccel = 5f, AvoidanceRadius = 1.5f, LookaheadTimeMin = 0.4f, LookaheadTimeMax = 1.5f, AccelGain = 2.5f }, 0.45f);
            repo.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Flags = attacks ? Fdp.Toolkit.Animals.AnimalFlags.Dangerous : 0 });
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(8f, 0f, 0f) }, 100);
            repo.AddComponent(dog, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 100, TargetSpeed = 7f, ArrivalRadius = 0.5f, FinalDestination = new Vector3(8f, 0f, 0f) });
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue;
            for (int i = 0; i < 6 * 60; i++)
            {
                if (Fdp.Core.ParallelReadCheck.HasDeclarations) { repo.Tick(); repo.CaptureLastTick(); }
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                nearest = MathF.Min(nearest, Vector3.Distance(repo.GetComponent<SimTransform>(dog).Position, repo.GetComponent<SimTransform>(man).Position));
            }
            pool.Dispose(); repo.Dispose();
            if (attacks) Assert.True(nearest < Fdp.Toolkit.Combat.Melee.ReachMetres, $"nearest {nearest:0.00} m"); else Assert.True(nearest > 0.8f, $"nearest {nearest:0.00} m");
        }

        /// <summary>
        /// ⭐ <c>CE-13406</c> — two people sitting side by side (0.6 m apart) stay where they sit; the same two standing push each other apart. 🔴 Red-proof: the
        /// seated exemption removed.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13406_TwoSeatedSideBySide_ArePushedNowhere(bool seated)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var pool = new TrajectoryPoolManager();
            var pair = new Entity[2];
            for (int k = 0; k < 2; k++)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState());
                repo.AddComponent(e, new SimTransform { Position = new Vector3(0f, 0.6f * k, 0f), Rotation = SimMath.FacingEast });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new SimVelocity());
                repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(e, new NavState());
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
                if (seated) Fdp.Toolkit.Combat.Gestures.Set(repo, e, k == 0 ? Fdp.Toolkit.Combat.GestureKind.Sitting : Fdp.Toolkit.Combat.GestureKind.SittingTalking);
                pair[k] = e;
            }
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 20 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            float apart = Vector3.Distance(repo.GetComponent<SimTransform>(pair[0]).Position.AsVector3, repo.GetComponent<SimTransform>(pair[1]).Position.AsVector3);
            if (seated) Assert.InRange(apart, 0.55f, 0.65f);
            else Assert.True(apart > 1f, $"standing, they keep their personal space: {apart:F2} m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-13480</c> — a civilian's last step onto his place beside a seated neighbour (0.6 m) goes straight there: avoidance walked him round and he sat up
        /// to a metre off the bench. 🔴 Red-proof: the <c>stepsOnto</c> exemption removed.
        /// </summary>
        [Fact]
        public void CE13480_TheLastStepOntoAPlaceBesideASeatedMan_GoesStraightThere()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var pool = new TrajectoryPoolManager();
            Entity Man(Vector3 at, Quaternion facing, NavState nav)
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState());
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = facing });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new SimVelocity());
                repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(e, nav);
                repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
                return e;
            }
            var neighbour = Man(new Vector3(0f, 0f, 0f), SimMath.FacingEast, new NavState());
            Fdp.Toolkit.Combat.Gestures.Set(repo, neighbour, Fdp.Toolkit.Combat.GestureKind.Sitting);
            var place = new Vector3(0f, 0.6f, 0f);
            var walker = Man(new Vector3(0.7f, 0.6f, 0f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI),
                             new NavState { Mode = KinematicsMode.Direct, TargetSpeed = 1.2f, ArrivalRadius = 0.15f, FinalDestination = place });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 4 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            float off = Vector3.Distance(repo.GetComponent<SimTransform>(walker).Position.AsVector3, place);
            pool.Dispose();
            repo.Dispose();
            Assert.True(off <= 0.2f, $"{off:F2} m from his place");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13376</c> (S6 design §5.3; STEER_Coordinator_To_Terrain_Contact_Rule_Go) — a crowd of 100 sent through ONE 3 m gap in a wall presses at it; the CIVILIAN
        /// contact rule keeps every two bodies at least <see cref="CarKinematicsSystem.ContactDistanceM"/> − 0.1 m apart (📐 0.46 m, and the flow a real crowd's: 1.79 people per metre
        /// per second). The same crowd WITHOUT the civilian marker overlaps (📐 two at 0.00 m, 2 221 frames with a pair under 0.3 m) — which proves it presses. 🔴 Red-proof: drop
        /// the push ⇒ the civilians overlap too. ⚠ In the open, or twelve at a 1.2 m gap, avoidance alone keeps them ≥ 0.7 m apart: only a real press shows it.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13376_ACrowdPressingThroughAGate_NeverOverlapsPastATenthOfAMetre_WhenCivilian(bool civilians)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();   // the spatial grid holds only bodies with a collider (as every real person has)
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-80,-80,80,80],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"wall","height":3,"thickness":0.4,"material":"brick"},"geometry":{"type":"LineString","coordinates":[[5,-40],[5,-1.5]]}},""" +
                """{"type":"Feature","properties":{"kind":"wall","height":3,"thickness":0.4,"material":"brick"},"geometry":{"type":"LineString","coordinates":[[5,1.5],[5,40]]}}]}""", "gate"));
            var pool = new TrajectoryPoolManager();
            var crowd = new Entity[100];
            for (int k = 0; k < crowd.Length; k++)
            {
                float x = -1f - (k / 10) * 1.5f, y = (k % 10 - 4.5f) * 1.5f;
                var goal = new Vector3(20f, (k % 10 - 4.5f) * 2f, 0f);
                pool.RegisterTrajectoryWithKey(new[] { new Vector3(x, y, 0f), new Vector3(4f, 0f, 0f), new Vector3(6f, 0f, 0f), goal }, 100 + k);   // the planned path goes through the gap
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleState());
                repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = SimMath.FacingEast });
                repo.SetAuthority<SimTransform>(e, true);
                repo.AddComponent(e, new SimVelocity());
                repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                repo.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 100 + k, TargetSpeed = 3f, ArrivalRadius = 1f, FinalDestination = goal });
                repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
                if (civilians) repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
                crowd[k] = e;
            }
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue;
            for (int i = 0; i < 30 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                for (int a = 0; a < crowd.Length; a++)
                {
                    var pa = repo.GetComponent<SimTransform>(crowd[a]).Position;
                    for (int b = a + 1; b < crowd.Length; b++)
                    {
                        var pb = repo.GetComponent<SimTransform>(crowd[b]).Position;
                        closest = MathF.Min(closest, Vector2.Distance(new Vector2(pa.X, pa.Y), new Vector2(pb.X, pb.Y)));
                    }
                }
            }
            if (civilians)
                Assert.True(closest >= CarKinematicsSystem.ContactDistanceM - 0.1f, $"two of the civilians came {closest:F2} m apart (bodies touch at {CarKinematicsSystem.ContactDistanceM} m)");
            else
                Assert.True(closest < CarKinematicsSystem.ContactDistanceM - 0.1f, $"without the rule they stayed {closest:F2} m apart — the rail proves nothing");
            pool.Dispose();
            repo.Dispose();
        }

    /// <summary>CE-13376 / CE-13408's press: 100 people sent through ONE 3 m gap in a wall at x = 5; the closest two ever came, and the most ever within 1 m of (4.2, 0).</summary>
    private static (float closest, int peak) GatePress(bool civilians, Fdp.Toolkit.Civilians.CivilianMode mode, float seconds = 30f)
    {
        var repo = new EntityRepository();
        repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
        repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
        repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
        repo.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
        repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
        repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
        repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-80,-80,80,80],"groundZ":0},"features":[""" +
            """{"type":"Feature","properties":{"kind":"wall","height":3,"thickness":0.4,"material":"brick"},"geometry":{"type":"LineString","coordinates":[[5,-40],[5,-1.5]]}},""" +
            """{"type":"Feature","properties":{"kind":"wall","height":3,"thickness":0.4,"material":"brick"},"geometry":{"type":"LineString","coordinates":[[5,1.5],[5,40]]}}]}""", "gate"));
        var pool = new TrajectoryPoolManager();
        var crowd = new Entity[100];
        for (int k = 0; k < crowd.Length; k++)
        {
            float x = -1f - (k / 10) * 1.5f, y = (k % 10 - 4.5f) * 1.5f;
            var goal = new Vector3(20f, (k % 10 - 4.5f) * 2f, 0f);
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(x, y, 0f), new Vector3(4f, 0f, 0f), new Vector3(6f, 0f, 0f), goal }, 100 + k);   // the planned path goes through the gap
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            repo.AddComponent(e, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity());
            repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 100 + k, TargetSpeed = 3f, ArrivalRadius = 1f, FinalDestination = goal });
            repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            if (civilians) { repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState()); repo.AddComponent(e, new Fdp.Toolkit.Creatures.Demeanour { Mode = mode }); }
            crowd[k] = e;
        }
        var spatial = new SpatialHashSystem();
        var kin = new CarKinematicsSystem(pool);
        float closest = float.MaxValue; int peak = 0;
        for (int i = 0; i < (int)(seconds * 60); i++)
        {
            spatial.Execute(repo, 1f / 60f);
            kin.Execute(repo, 1f / 60f);
            int near = 0;
            for (int a = 0; a < crowd.Length; a++)
            {
                var pa = repo.GetComponent<SimTransform>(crowd[a]).Position;
                if (Vector2.Distance(new Vector2(pa.X, pa.Y), new Vector2(4.2f, 0f)) <= 1f) near++;
                for (int b = a + 1; b < crowd.Length; b++)
                {
                    var pb = repo.GetComponent<SimTransform>(crowd[b]).Position;
                    closest = MathF.Min(closest, Vector2.Distance(new Vector2(pa.X, pa.Y), new Vector2(pb.X, pb.Y)));
                }
            }
            peak = Math.Max(peak, near);
        }
        pool.Dispose();
        repo.Dispose();
        return (closest, peak);
    }

    /// <summary>
    /// ⭐ <c>CE-13408</c> (NOTE_Coordinator_To_Terrain_Conversation_Spacing) — two people TALKING stand at the conversation's distance (1.0–1.3 m), not at the
    /// calm stranger's 1.6 m: a man keeps no personal space from his own <see cref="Fdp.Toolkit.Civilians.Partner"/>. Two strangers standing at the same
    /// 1.15 m are pushed further apart — which proves the shell is what the partner skips. 🔴 Red-proof: the partner not skipped ⇒ the partners are pushed apart like strangers.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CE13408_TwoPeopleTalking_StandAtTheConversationsDistance_StrangersKeepTheirSpace(bool partners)
    {
        var repo = new EntityRepository();
        repo.RegisterComponent<VehicleState>(); repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<SimVelocity>();
        repo.RegisterComponent<VehicleParams>(); repo.RegisterComponent<NavState>(); repo.RegisterComponent<SpatialGridData>();
        repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
        repo.RegisterComponent<Fdp.Toolkit.Civilians.Partner>();
        repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
        repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
        var pool = new TrajectoryPoolManager();
        Entity Man(Vector3 at)
        {
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            repo.AddComponent(e, new SimTransform { Position = at, Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity());
            repo.AddComponent(e, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.None });   // standing, talking
            repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
            return e;
        }
        // ⭐ CE-13468 WB-2 — two who STAND no longer push each other, so the space is proved by one walking past the other at the conversation's distance
        var a = Man(new Vector3(-4f, 1.15f, 0f));
        var b = Man(new Vector3(0f, 0f, 0f));
        repo.SetComponent(a, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(4f, 1.15f, 0f), TargetSpeed = 1.4f, ArrivalRadius = 0.2f });
        if (partners) { Fdp.Toolkit.Civilians.Partners.Set(repo, a, b); Fdp.Toolkit.Civilians.Partners.Set(repo, b, a); }
        var spatial = new SpatialHashSystem();
        var kin = new CarKinematicsSystem(pool);
        float apart = float.MaxValue;
        for (int i = 0; i < 8 * 60; i++)
        {
            spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
            var pa = repo.GetComponent<SimTransform>(a).Position; var pb = repo.GetComponent<SimTransform>(b).Position;
            apart = MathF.Min(apart, Vector2.Distance(new Vector2(pa.X, pa.Y), new Vector2(pb.X, pb.Y)));
        }
        if (partners) Assert.InRange(apart, 1.0f, 1.3f);
        else Assert.True(apart > 1.35f, $"a stranger passed {apart:F2} m off — the rail proves nothing");
        pool.Dispose();
        repo.Dispose();
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13408</c> (S6 design §5.4) — a PANICKING crowd presses at the gate (personal space gone: only the body-contact rule keeps them apart), a CALM one keeps its
    /// space; bodies never pass through each other in either. 📐 The most people ever within 1 m of the gap's inside (3.14 m², part of it wall): panic 14 (4.5 p/m²), protest 8, calm 3. 🔒 A real crush is 5–7
    /// people/m². 🔴 Red-proof: personal space not by mode ⇒ the panic peak falls to the calm one.
    /// </summary>
    [Fact]
    public void CE13408_APanickingCrowdPresses_ACalmOneKeepsItsSpace_NeitherPassesThroughABody()
    {
        var panic = GatePress(true, Fdp.Toolkit.Civilians.CivilianMode.Panic);
        var calm = GatePress(true, Fdp.Toolkit.Civilians.CivilianMode.Routine);
        Assert.True(panic.closest >= CarKinematicsSystem.ContactDistanceM - 0.1f, $"in the panic two came {panic.closest:F2} m apart");
        Assert.True(calm.closest >= CarKinematicsSystem.ContactDistanceM - 0.1f, $"calm, two came {calm.closest:F2} m apart");
        Assert.True(panic.peak >= 2 * calm.peak && panic.peak >= 9, $"the panic pressed {panic.peak} within 1 m (calm {calm.peak}) — a crush is 16-22 there");
    }

        /// <summary>
        /// ⭐ <c>CE-2321</c> — an incapacitated man whose move the brain has not ended yet does not walk it. 🔴 Red-proof: drop the down
        /// test from the target speed ⇒ he walks the path.
        /// </summary>
        [Fact]
        public void CE2321_AManDown_DoesNotWalkTheMoveHeStillHas()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Hurt(repo, e, 20f);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 3 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var p = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(new Vector2(p.X, p.Y).Length() < 0.01f, $"the man down walked to ({p.X:F2}, {p.Y:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2321</c> — and a WALKER still steps round a man lying on his path (the man down is an obstacle, not a ghost).
        /// 🔴 Red-proof: no avoidance at all ⇒ the walker walks over him. ⭐ <c>CE-3573</c> — an INCAPACITATED (alive) man: a DEAD one is walked over
        /// (<see cref="CE3573_AWalker_WalksStraightOverADeadBody"/>).
        /// </summary>
        [Fact]
        public void CE2321_AWalker_StillStepsRoundAManDown()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var lying = Stander(repo, new Vector3(5f, 0.1f, 0f));
            Hurt(repo, lying, 20f);   // incapacitated
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                var q = repo.GetComponent<SimTransform>(lying).Position;
                closest = MathF.Min(closest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(q.X, q.Y)));
            }
            var at = repo.GetComponent<SimTransform>(lying).Position;
            Assert.True(closest > 0.3f, $"the walker came within {closest:F2} m of the man down — over him");
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(5f, 0.1f)) < 0.01f, "the man down was pushed");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3573</c> — a DEAD body is no obstacle: a walker whose path crosses it walks straight over it in a corridor with room to go round
        /// (and the body stays where it fell). 🔒 User, 2026-12-15: dead bodies blocked soldiers and congested narrow places. 🔴 Red-proof: drop the
        /// dead skip ⇒ he walks round (closest > 0.3 m).
        /// </summary>
        [Fact]
        public void CE3573_AWalker_WalksStraightOverADeadBody()
        {
            var preset = VehiclePresets.GetPreset(VehicleClass.Pedestrian);
            preset.AvoidanceRadius = 0.3f;
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: preset);
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new Corridor(2f));   // room to walk round
            var body = Stander(repo, new Vector3(5f, 0f, 0f));
            Hurt(repo, body, 0f);   // dead
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue, x = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                x = p.X;
                closest = MathF.Min(closest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(5f, 0f)));
            }
            Assert.True(x > 7f, $"the walker never got past the body (x {x:F2})");
            Assert.True(closest < 0.15f, $"he went {closest:F2} m round the dead body — it still blocks");
            var at = repo.GetComponent<SimTransform>(body).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(5f, 0f)) < 0.01f, "the body was pushed");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>A corridor along x: the walkable mesh is |y| ≤ <c>half</c>; off it projects onto its edge, as Recast's nearest-poly does.</summary>
        private sealed class Corridor : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            private readonly float _half;
            public Corridor(float half) => _half = half;
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => MathF.Abs(p.Y) <= _half;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
            {
                snapped = new Vector3(p.X, Math.Clamp(p.Y, -_half, _half), p.Z);
                return true;
            }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        /// <summary>
        /// ⭐ AQ99 C (R-2065) — a man down in a corridor too narrow to pass him (a doorway's mesh) is STEPPED OVER: a soldier (close order,
        /// 0.3 m) walking the corridor gets past him; in a corridor wide enough he still walks ROUND him (R-3027 — the control: he never
        /// comes over him). 🔴 Red-proof: drop the step-over ⇒ the narrow walker never passes the body.
        /// </summary>
        [Theory]
        [InlineData(0.3f, true)]    // the walkable strip is 0.6 m: no way round
        [InlineData(2.0f, false)]   // a 4 m corridor: room to walk round
        public void AQ99C_AManDown_IsSteppedOver_OnlyWhereThereIsNoWayRound(float half, bool over)
        {
            var preset = VehiclePresets.GetPreset(VehicleClass.Pedestrian);
            preset.AvoidanceRadius = 0.3f;
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: preset);
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new Corridor(half));
            var lying = Stander(repo, new Vector3(5f, 0f, 0f));
            Hurt(repo, lying, 20f);   // ⭐ CE-3573 — an incapacitated (alive) man: a dead one is no obstacle at all
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue, x = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                x = p.X;
                closest = MathF.Min(closest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(5f, 0f)));
            }
            Assert.True(x > 7f, $"the walker never got past the man down (x {x:F2}, corridor ±{half})");
            if (over) Assert.True(closest < 0.3f, $"he passed {closest:F2} m from him — round, not over: the narrow case proves nothing");
            else Assert.True(closest > 0.3f, $"he came within {closest:F2} m — over him, where there was room to walk round");
            var at = repo.GetComponent<SimTransform>(lying).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(5f, 0f)) < 0.01f, "the man down was pushed");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3287</c> — and a DRIVING vehicle still steers round a man in its way: a tank on its path past a man 1 m off the line bends
        /// away from him (avoidance kept where it belongs — on a vehicle that drives). 🔴 Red-proof: no avoidance at all ⇒ it runs straight.
        /// </summary>
        [Fact]
        public void CE3287_ADrivingVehicle_StillSteersRoundAMan()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 5f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            Stander(repo, new Vector3(25f, 1f, 0f));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float swerve = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                swerve = MathF.Min(swerve, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            Assert.True(swerve < -0.3f, $"it ran straight past the man (least y {swerve:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4622</c> K-2 (Checkpoint RM-2, KV-6) — a hull on a RAM order does not give way to its TARGET, nor to anyone when the target is a CROWD: the tank of
        /// CE-3287 passes a man 1 m off its line — it bends away with no order, and with the order switched off; it runs straight at him when he is its target, or when
        /// it rams a crowd. 🔴 Red-proof: drop the target skip in the avoidance ⇒ the "target" row swerves.
        /// </summary>
        [Theory]
        [InlineData(0, true)]    // no order
        [InlineData(1, false)]   // he is the target
        [InlineData(2, false)]   // a crowd
        [InlineData(3, true)]    // the order switched off
        public void CE4622_K2_ARammingHull_DoesNotSteerRoundItsTarget_NorRoundACrowd(int order, bool swerves)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 5f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            var man = Stander(repo, new Vector3(25f, 1f, 0f));
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
            repo.AddComponent(man, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 4622 });
            repo.RegisterComponent<RamOrder>();
            if (order != 0)
                repo.AddComponent(e, new RamOrder
                {
                    Active = order == 3 ? (byte)0 : (byte)1, Crowd = order == 2 ? (byte)1 : (byte)0,
                    Target = order == 1 ? new Fdp.Toolkit.Replication.EntityRef(4622) : default,
                });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float swerve = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                swerve = MathF.Min(swerve, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            Assert.Equal(swerves, swerve < -0.3f);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4622</c> K-3 (Checkpoint CP-3, KV-2) — a disabled RAMMING car COASTS: a destroyed hull at 10 m/s with an active ram order loses only the rolling
        /// resistance (0.7 m/s² — about 9.3 m/s after 1 s), so a bomber still covers ground; the same hull with no order (any stopped vehicle) brakes. 🔴 Red-proof:
        /// the coast dropped ⇒ the ramming hull brakes like the other ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE4622_K3_ADisabledRammingCar_Coasts_AnyOtherBrakes(bool ramming)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 10f, startSpeed: 10f, vehicle: VehiclePresets.GetPreset(VehicleClass.PersonalCar));
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>()) repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 300f });   // destroyed
            repo.RegisterComponent<RamOrder>();
            if (ramming) repo.AddComponent(e, new RamOrder { Active = 1, Crowd = 1 });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            float v = repo.GetComponent<VehicleState>(e).Speed;
            if (ramming) Assert.InRange(v, 10f - CarKinematicsSystem.CoastDecel - 0.15f, 10f - CarKinematicsSystem.CoastDecel + 0.15f);
            else Assert.True(v < 10f - 2f, $"a stopped vehicle brakes: {v:F2} m/s after 1 s");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3286</c> — a box with no way out is BOUNDED: a tank sent INTO the block (its destination inside it) is held, backs out
        /// <see cref="CarKinem.Controllers.HullRecovery.MaxRecoveries"/> times and then stays the watchdog's (it never enters, never loops).
        /// </summary>
        [Fact]
        public void CE3286_AHullWithNoWayOn_TriesABoundedNumberOfTimes()
        {
            var (repo, e, pool) = HullWorld(new Vector2(30f, -10f), FacingNorth,
                new[] { new Vector3(30f, -10f, 0f), new Vector3(30f, 25f, 0f) }, mode: KinematicsMode.Direct, startSpeed: 3f);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float deepest = 0f;
            for (int i = 0; i < 90 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                deepest = MathF.Max(deepest, CornerDepth(repo, e));
            }
            var ft = repo.GetComponent<FrustrationTicks>(e);
            Assert.Equal(CarKinem.Controllers.HullRecovery.MaxRecoveries, ft.Recoveries);
            Assert.Equal(0, ft.RecoverDir);
            Assert.True(deepest <= 0.05f, $"a corner stood {deepest:F2} m inside the block");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3128</c> — a path of two COINCIDENT points (a move to where the unit already stands) arrives, and the unit's
        /// position stays finite. 🔴 Measured in the ua-danger-crossing-bp twin: the end-of-path heading normalised the zero last
        /// segment and the rifleman's position became NaN.
        /// </summary>
        [Fact]
        public void CE3128_APathOfTwoCoincidentPoints_Arrives_AndThePositionStaysFinite()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f);
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 0f, 0f) }, 7);
            var nav0 = repo.GetComponent<NavState>(e);
            nav0.FinalDestination = Vector3.Zero;
            repo.SetComponent(e, nav0);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                Assert.True(float.IsFinite(p.X) && float.IsFinite(p.Y), $"position became {p} at tick {i}");
            }
            Assert.Equal(1, repo.GetComponent<NavState>(e).HasArrived);
            var (pos, tangent, _) = pool.SampleTrajectory(7, 1f);
            Assert.True(float.IsFinite(tangent.X) && float.IsFinite(tangent.Y) && float.IsFinite(pos.X));
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2059</c> — a vehicle that must TURN AROUND to start its path still ends at the path's end. 🔴 Measured live
        /// (`--mode all`, the Return leg): progress is integrated from speed, so the U-turn counted as progress along the path
        /// and the vehicle "arrived" 23 m short of home. Arrival is now confirmed by POSITION: a vehicle whose progress says
        /// "end" but which is outside the arrival radius homes on the end point.
        /// </summary>
        [Fact]
        public void CE2059_AVehicleThatMustTurnAround_StillEndsAtThePathsEnd()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 0f, facing: SimMath.FromYaw(0.75f * MathF.PI));   // facing north-west, away from the path (as the live Return leg)
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var p = repo.GetComponent<SimTransform>(e).Position;
            Assert.Equal(1, repo.GetComponent<NavState>(e).HasArrived);
            float d = Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(100f, 0f));
            Assert.True(d <= 5f, $"came to rest {d:F1} m from the path's end (100, 0) at ({p.X:F1}, {p.Y:F1}); arrival radius 5 m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3145</c> (R-247) — A PERSON TURNS ON THE SPOT, then walks: a walker facing WEST, his path going EAST, turns where
        /// he stands (never more than 5 cm from it) in about half a second, then walks the path. 📐 The car model it replaces walked a
        /// half-circle forward first — on <c>bt-window-duel</c> that carried A 0.5 m east into House A's open stairwell. 🔴 Red-proof:
        /// route the walker through <c>BicycleModel</c> again and he swings ≈ 0.3 m west before coming round.
        /// </summary>
        [Fact]
        public void CE3145_APerson_TurnsOnTheSpot_ThenWalks()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI),
                vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float wander = 0f, turnedAt = -1f;
            for (int i = 0; i < 20 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e);
                var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                if (turnedAt < 0f)
                {
                    wander = MathF.Max(wander, new Vector2(tf.Position.X, tf.Position.Y).Length());
                    if (fwd.X > MathF.Cos(MathF.PI / 6f)) turnedAt = (i + 1) / 60f;
                }
            }
            Assert.True(turnedAt > 0f && turnedAt <= 0.7f, $"turned round in {turnedAt:F2} s");
            Assert.True(wander <= 0.05f, $"moved {wander:F2} m while turning — a person turns where he stands");
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X > 15f, "then walked the path");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4695</c> (backend, cross-lane — user "fix yourself") — NOTHING ON THE GROUND WADES INTO A RIVER FROM DRY GROUND (a man, and a tank — 📌 bl-floating-bridge): sent straight across a river (water y 10–20)
        /// he stops at the bank and never stands in it; on dry ground the same route is walked to its end. 📌 bl-assault-crossing (measured live): crowded off a laid
        /// bridge's ramp, a rifleman slid along the deck's side over the river bed. 🔴 Red-proof: drop the rule in <c>FinishMove</c> ⇒ he walks the river bed to y 30.
        /// </summary>
        [Theory]
        [InlineData(true, VehicleClass.Pedestrian)]
        [InlineData(false, VehicleClass.Pedestrian)]
        [InlineData(true, VehicleClass.Tank)]
        [InlineData(false, VehicleClass.Tank)]
        public void CE4695_APerson_NeverWadesIntoARiver_FromDryGround(bool river, VehicleClass cls)
        {
            string water = river
                ? """,{"type":"Feature","properties":{"kind":"surface","surface":"water"},"geometry":{"type":"Polygon","coordinates":[[[-20,10],[20,10],[20,20],[-20,20],[-20,10]]]}}"""
                : "";
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"forest"},"geometry":{"type":"Polygon","coordinates":[[[40,40],[45,40],[45,45],[40,45],[40,40]]]}}""" + water + "]}", "river");
            var route = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 30f, 0f) };
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI / 2f),
                vehicle: VehiclePresets.GetPreset(cls));
            pool.RegisterTrajectoryWithKey(route, 9);
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = route[0];
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 9;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float furthest = 0f;
            for (int i = 0; i < 25 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                furthest = MathF.Max(furthest, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            if (river) Assert.True(furthest < 10f, $"{cls} waded into the river (y {furthest:F2})");
            else Assert.True(furthest > 29f, $"on dry ground the route is walked (y {furthest:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3826</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R2) — A SWIMMER CLIMBS OUT ONTO THE QUAY BY THE SHORE LINK: his path from mid-river to the 1.65 m quay top
        /// (planned on the real mesh, its link waypoint marked <see cref="Fdp.Toolkit.Navigation.TraversalKind.OverSide"/>) is walked — he swims to the link, climbs out over it (the OverSide
        /// crossing, hands busy), and walks on to the top. 🔴 Red-proof: OverSide not a man's crossing ⇒ he stays in the water at the wall.
        /// </summary>
        [Fact]
        public void CE3826_ASwimmerClimbsOutOntoTheQuay_ByTheShoreLink()
        {
            var (world, nav) = Fdp.Toolkits.Tests.Navigation.Recast.NavalLayerTests.Quay();
            var wp = new Fdp.Toolkit.Navigation.NavWaypoint[128];
            int n = nav.PlanPath(new Vector3(8.5f, 0.5f, -0.15f), new Vector3(30.5f, 0.5f, 1.5f), wp, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry
                | Fdp.Toolkit.Navigation.NavLayerSelection.LadderModifier | Fdp.Toolkit.Navigation.NavLayerSelection.WaterModifier);
            Assert.True(n >= 2);
            var route = new Vector3[n]; var kinds = new byte[n];
            for (int i = 0; i < n; i++) { route[i] = wp[i].Position; kinds[i] = (byte)wp[i].Traversal; }
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FacingEast, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            void Reg<T>() where T : unmanaged { if (!repo.IsComponentTypeRegistered<T>()) repo.RegisterComponent<T>(); }
            Reg<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(); Reg<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(); Reg<Fdp.Toolkit.Navigation.LinkTraversal>();
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>()) repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>();
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent>()) repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent>();
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            pool.RegisterTrajectoryWithKey(route, 9, kinds);
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = route[0];
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 9;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            bool climbed = false;
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                climbed |= repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(e) && repo.GetComponent<Fdp.Toolkit.Navigation.LinkTraversal>(e).Kind == Fdp.Toolkit.Navigation.TraversalKind.OverSide;
            }
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(climbed, "he climbed out over the shore link");
            Assert.True(at.X > 29f && MathF.Abs(at.Z - 1.5f) < 0.3f, $"on the quay top, at ({at.X:F1}, {at.Y:F1}, {at.Z:F2})");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R4) — A LEG MARKED WATER IS WADED: the same man as CE-4695's, sent across the same river (y 10–20) to dry
        /// land beyond it, whose path marks the leg into it <c>Surface</c> Water (a ford order's path) walks in, crosses and comes out at the far side; an unmarked path still stops at the bank
        /// (CE-4695's own rail). 🔴 Red-proof: <c>OnWaterLeg</c> ⇒ false ⇒ he stops at the bank.
        /// </summary>
        [Fact]
        public void CE3824_ALegMarkedWater_IsWaded_AcrossTheRiver()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water"},"geometry":{"type":"Polygon","coordinates":[[[-20,10],[20,10],[20,20],[-20,20],[-20,10]]]}}]}""", "river");
            var route = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 30f, 0f) };
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI / 2f), vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            pool.RegisterTrajectoryWithKey(route, 9, null, new byte[] { (byte)Fdp.Toolkit.Navigation.SurfaceType.Water, 0 });
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = route[0];
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 9;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 40 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            float y = repo.GetComponent<SimTransform>(e).Position.Y;
            Assert.True(y > 29f, $"waded the river to y {y:F2}");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13095</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §5, §9c; NV-1) — A MAN OUT OF HIS DEPTH SWIMS: put in a sea 2 m deep (level 2 over ground 0,
        /// y 0…20) and sent north to dry land, he swims at no more than 0.7 m/s ON the surface (z 2) with his stance marked Swimming and his hands busy (no fire), then
        /// stands up in the 0.9 m shallows and WADES (on the bed, ≤ 1 m/s, unmarked — user: "he should stand up when the depth allows for it and be wading"), then walks out onto the land. 🔴 Red-proofs: the swim rule dropped ⇒ he walks the bed at 2 m/s; the flag never written ⇒ no Swimming.
        /// </summary>
        [Fact]
        public void CE13095_AManOutOfHisDepth_Swims_OnTheSurface_SlowAndUnarmed_ThenWalksOut()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-20,0],[20,0],[20,20],[-20,20],[-20,0]]]}},""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":0.9,"label":"shallows 1"},"geometry":{"type":"Polygon","coordinates":[[[-20,20],[20,20],[20,25],[-20,25],[-20,20]]]}}]}""", "sea");
            var route = new[] { new Vector3(0f, 5f, 2f), new Vector3(0f, 30f, 0f) };
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI / 2f),
                vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            pool.RegisterTrajectoryWithKey(route, 9);
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = route[0];
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 9;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            int swamFrames = 0, wadeFrames = 0;
            float lastY = 5f;
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var at = repo.GetComponent<SimTransform>(e).Position;
                if (at.Y < 19.5f && at.Y > 5.5f)
                {
                    Assert.Equal(2f, at.Z, 3);                                                                           // on the surface, not the bed
                    Assert.True(at.Y - lastY <= Fdp.Toolkit.Terrain.Swim.SpeedMps / 60f + 1e-4f, $"swam {(at.Y - lastY) * 60f:F2} m/s");
                    Assert.Equal((byte)1, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).Swimming);
                    Assert.False(Fdp.Toolkit.Navigation.LinkTraversals.HandsFree(repo, e));                             // no weapon
                    swamFrames++;
                }
                if (at.Y > 20.5f && at.Y < 24.5f)   // ⭐ the shallows (0.9 m): he STANDS UP and wades — on the bed, slowed, not swimming, hands free
                {
                    Assert.Equal(0f, at.Z, 3);
                    Assert.Equal((byte)0, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).Swimming);
                    Assert.True(at.Y - lastY <= Fdp.Toolkit.Terrain.Swim.WadeSpeedMps / 60f + 1e-4f, $"waded {(at.Y - lastY) * 60f:F2} m/s");
                    Assert.True(Fdp.Toolkit.Navigation.LinkTraversals.HandsFree(repo, e));
                    wadeFrames++;
                }
                lastY = at.Y;
            }
            Assert.True(swamFrames > 60 * 15, $"swam only {swamFrames} frames");
            Assert.True(wadeFrames > 60 * 3, $"waded only {wadeFrames} frames");
            Assert.True(repo.GetComponent<SimTransform>(e).Position.Y > 29f, $"walked out to y {repo.GetComponent<SimTransform>(e).Position.Y:F2}");
            Assert.Equal((byte)0, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).Swimming);
            Assert.True(Fdp.Toolkit.Navigation.LinkTraversals.HandsFree(repo, e));
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3736</c> (§9d BW-3) — ORDERED INTO THE WATER, HE GOES IN: a man on dry ground whose move ENDS in a 2 m sea (y 10–20) walks in, swims and
        /// reaches his point (CE-4695 still stops one whose move ends on the far bank — its own rail). 🔴 Red-proof: the exception dropped ⇒ he stops at the bank.
        /// </summary>
        [Fact]
        public void CE3736_AManOrderedIntoTheWater_WalksIn_AndSwimsToHisPoint()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-20,10],[20,10],[20,20],[-20,20],[-20,10]]]}}]}""", "sea");
            var route = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 10f, 0f), new Vector3(0f, 15f, 2f) };
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI / 2f), vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            void Reg<T>() where T : unmanaged { if (!repo.IsComponentTypeRegistered<T>()) repo.RegisterComponent<T>(); }
            Reg<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(); Reg<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            pool.RegisterTrajectoryWithKey(route, 9);
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 9;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            bool swam = false;
            for (int i = 0; i < 30 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                swam |= repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(e).Swimming != 0;
            }
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(at.Y > 14f, $"went in to y {at.Y:F2}");
            Assert.True(swam, "swam");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3735</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d BW-1 / BW-2) — OUT OF A BOAT, OVER THE SIDE: a man leaving a boat (a Surface body) in a
        /// 2 m sea toward a point north (the boat faces east ⇒ its LEFT side) is not set down standing beside the hull: he starts an <c>OverSide</c> crossing from his
        /// seat to the water line on the north side; the walker's step plays it (~1.5 s, hands busy); at its end he is in the water, out of his depth, SWIMMING on the
        /// surface. 🔴 Red-proofs: the boat test dropped ⇒ no crossing (set down at the column); the side rule dropped ⇒ he enters on the south side.
        /// </summary>
        [Fact]
        public void CE3735_OutOfABoat_HeGoesOverTheSide_IntoTheWater_OnTheTargetsSide_AndSwims()
        {
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,50,50],"groundZ":0},"features":[""" +
                """{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},"geometry":{"type":"Polygon","coordinates":[[[-40,-40],[40,-40],[40,40],[-40,40],[-40,-40]]]}}]}""", "sea");
            var (repo, man, pool) = TrajectoryWorld(targetSpeed: 0f, startSpeed: 0f, facing: SimMath.FacingEast, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            void Reg<T>() where T : unmanaged { if (!repo.IsComponentTypeRegistered<T>()) repo.RegisterComponent<T>(); }
            Reg<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(); Reg<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            Reg<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(); Reg<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            Reg<Fdp.Toolkit.Motion.Locomotion>(); Reg<Fdp.Toolkit.Behavior.Components.ActorCapabilityState>(); Reg<Fdp.Toolkit.Navigation.LinkTraversal>();
            if (!repo.Bus.IsRegistered<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>()) repo.RegisterEvent<Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent>();   // the crossing's end
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceStatus());
            repo.AddComponent(man, new Hrot.MuscleCharacter.Animation.Components.StanceIntent());
            var boat = repo.CreateEntity();
            repo.AddComponent(boat, new SimTransform { Position = new Vector3(0f, 10f, 2f), Rotation = Quaternion.Identity });   // bow east
            repo.AddComponent(boat, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Surface });
            repo.AddComponent(boat, new Fdp.Toolkit.Behavior.Components.PassengerBuffer());
            Assert.Equal(Fdp.Toolkit.Behavior.EmbarkResult.Applied, Fdp.Toolkit.Behavior.Embarkation.TryEmbark(repo, man, boat));
            var seat = new Vector3(0f, 10f, 2.8f);
            repo.GetComponentRW<SimTransform>(man).Position = seat;

            Assert.True(Fdp.Toolkit.Behavior.Embarkation.Disembark(repo, man, boat, target: new Vector3(0f, 35f, 0f)));
            var c = repo.GetComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man);
            Assert.Equal(Fdp.Toolkit.Navigation.TraversalKind.OverSide, c.Kind);
            Assert.Equal(seat, (Vector3)c.From);
            Assert.True(c.To.Y > 10.5f, $"enters on the north side (target's), y {c.To.Y:F2}");
            Assert.Equal(2f, c.To.Z, 3);                                                                     // at the water line
            Assert.False(Fdp.Toolkit.Navigation.LinkTraversals.HandsFree(repo, man));

            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 60 * 3; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.False(repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(man));                    // over
            var at = repo.GetComponent<SimTransform>(man).Position;
            Assert.True(at.Y > 10.5f, $"in the water on the north side, y {at.Y:F2}");
            Assert.Equal(2f, at.Z, 3);                                                                       // on the surface
            Assert.Equal((byte)1, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).Swimming);
            // ⭐ CE-3743 — over the side is not a trench climb: his stance request is handed back (un-acked), so he is not left crouched through the swim and the walk out
            Assert.Equal(uint.MaxValue, repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(man).AckVersion);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3145</c> — A PERSON ON THE REAL HOUSE: from House A's upstairs window (107.1, 100.9, 3) along the route the navmesh
        /// plans to the ground-floor east window (109.1, 103.6, 0) — east past the stairwell's edge (5 cm away), north, down the stairs —
        /// he arrives downstairs and never drops more than a step (`HumanGait.MaxStepDown`) in one frame; and sent STRAIGHT across the stairwell he never falls
        /// (the ledge rule). 📐 Measured in-process before: the car-sized 1 m lookahead cut the corner over the hole and A fell 3 m.
        /// 🔴 Red-proof: restore the vehicle lookahead and drop the ledge rule — the route run falls at the corner (≈ 108.1, 101.0).
        /// </summary>
        [Theory]
        [InlineData("route")]
        [InlineData("across")]
        public void CE3145_APerson_DownTheStairs_NeverFallsThroughTheStairwell(string run)
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Directory.GetFiles(folder, "*.world.geojson")[0]),
                "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));

            // the navmesh's own route (measured: RecastNavmeshFactory over bt-range, Infantry), or a straight line over the hole
            var route = run == "route"
                ? new[] { new Vector3(107.10f, 100.90f, 3.00f), new Vector3(107.40f, 100.80f, 3.20f), new Vector3(108.75f, 100.95f, 3.20f),
                          new Vector3(108.75f, 105.45f, 3.20f), new Vector3(108.15f, 105.45f, 2.80f), new Vector3(108.15f, 104.10f, 2.00f),
                          new Vector3(108.30f, 101.85f, 0.60f), new Vector3(108.90f, 101.85f, 0.20f), new Vector3(109.10f, 103.60f, 0.00f) }
                : new[] { new Vector3(107.10f, 100.90f, 3.00f), new Vector3(108.00f, 103.50f, 3.00f) };
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f, facing: SimMath.FacingEast,
                vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            pool.RegisterTrajectoryWithKey(route, 8);
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = route[0];
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.TrajectoryId = 8;
            nav0.FinalDestination = route[^1];
            nav0.ArrivalRadius = 0.5f;
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);

            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float worstDrop = 0f, lowest = float.MaxValue, lastZ = route[0].Z;
            string trace = "";
            for (int i = 0; i < 30 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                float z = repo.GetComponent<SimTransform>(e).Position.Z;
                worstDrop = MathF.Max(worstDrop, lastZ - z);
                lowest = MathF.Min(lowest, z);
                lastZ = z;
                if (i % 60 == 0)
                {
                    var n = repo.GetComponent<NavState>(e);
                    var st = repo.GetComponent<VehicleState>(e);
                    trace += $" t{i / 60}:({repo.GetComponent<SimTransform>(e).Position.X:F2},{repo.GetComponent<SimTransform>(e).Position.Y:F2},{z:F2}) v{st.Speed:F2} s{n.ProgressS:F1} arr{n.HasArrived}";
                }
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(worstDrop <= CarKinem.Controllers.HumanGait.MaxStepDown, $"{run}: dropped {worstDrop:F2} m in one frame (ended at {end})");   // a step off the stair's side (0.5 m) is fine; a storey is not
            if (run == "route")
                Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(109.1f, 103.6f)) <= 0.8f && end.Z < 0.5f,
                    $"walked down the stairs to the east window; ended at {end};{trace}");
            else
                Assert.True(lowest > 2.5f, $"stayed on the upper floor at the stairwell's edge; lowest z {lowest:F2}, ended at {end}");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-3145</c> — a NEGATIVE or zero step (📐 the cluster hands one: the in-process duel crashed the mover with
        /// <c>Math.Clamp(min &gt; max)</c>) turns nothing and never throws.</summary>
        [Theory]
        [InlineData(-1f / 60f)]
        [InlineData(0f)]
        public void CE3145_HumanGait_ANonPositiveStep_TurnsNothing(float dt)
        {
            var pos = Vector2.Zero;
            var fwd = Vector2.UnitX;
            var state = new VehicleState();
            float yaw = CarKinem.Controllers.HumanGait.Integrate(ref pos, ref fwd, ref state, -Vector2.UnitX, moving: true, accel: 0f, dt);
            Assert.Equal(Vector2.UnitX, fwd);
            Assert.Equal(0f, yaw);
        }

        /// <summary>
        /// ⭐ Buildings 5d-3 — <see cref="NavState.IsBlocked"/> ("obstacle ahead", designed in FDP.Toolkit.CarKinem.md and never read before):
        /// the mover brakes to a stop where it is, KEEPS its path and progress, and drives on along the same path when it clears.
        /// </summary>
        [Fact]
        public void Stage5d_IsBlocked_StopsOnThePath_KeepsIt_AndDrivesOnWhenCleared()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 2f, startSpeed: 0f);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            void Run(float seconds) { for (int i = 0; i < (int)(seconds * 60); i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); } }

            Run(3f);
            float before = repo.GetComponent<NavState>(e).ProgressS;
            Assert.True(before > 2f, $"should have started along the path ({before:F2} m)");

            var nav = repo.GetComponent<NavState>(e); nav.IsBlocked = 1; repo.SetComponent(e, nav);
            Run(2f);
            float braked = repo.GetComponent<NavState>(e).ProgressS;
            Run(3f);
            var held = repo.GetComponent<NavState>(e);
            Assert.True(repo.GetComponent<VehicleState>(e).Speed < 0.05f, "a held agent stands still");
            Assert.Equal(braked, held.ProgressS, 2);                                    // no progress while held
            Assert.Equal(7, held.TrajectoryId);                                          // the path is kept
            Assert.Equal(KinematicsMode.CustomTrajectory, held.Mode);

            held.IsBlocked = 0; repo.SetComponent(e, held);
            Run(3f);
            Assert.True(repo.GetComponent<NavState>(e).ProgressS > braked + 2f, "drives on along the same path");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3115</c> — a mover OFF its path closes onto it (pure pursuit on the PATH, 📄 FDP.Toolkit.CarKinem.md). 🔴 Red
        /// before: it steered along the path's tangent, so it drove the whole path parallel to it at the starting offset — live on
        /// bt-doors a walker ran 1.4 m off, through House A's wall, and passed a closed door out of reach.
        /// </summary>
        [Theory]
        [InlineData("car", 3.0f)]
        [InlineData("walker", 1.5f)]
        public void CE3115_AMoverOffItsPath_ClosesOntoIt(string who, float offset)
        {
            var walker = who == "walker";
            var p = walker ? VehiclePresets.GetPreset(VehicleClass.Pedestrian) : (VehicleParams?)null;
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: walker ? 1.5f : 5f, startSpeed: 0f, startY: offset, vehicle: p);
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float worstLate = 0f;
            for (int i = 0; i < 40 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var pos = repo.GetComponent<SimTransform>(e).Position;
                if (pos.X > (walker ? 10f : 40f) && pos.X < 90f) worstLate = MathF.Max(worstLate, MathF.Abs(pos.Y));
            }
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X > (walker ? 30f : 60f), "it travelled along the path");
            Assert.True(worstLate < 0.3f, $"{who} still {worstLate:F2} m off its path after closing (started {offset} m off)");
            pool.Dispose();
            repo.Dispose();
        }
    
        // ── ⭐ CE-3173 (M-1..M-3, docs/DESIGN_Entity_Control.md §6, §8b) — KinematicsMode.Manual: the operator drives the body ──

        private static (EntityRepository Repo, Entity E) ManualWorld(VehicleClass cls, Fdp.Toolkit.Navigation.ManualDrive? drive)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<VehicleState>();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<SimVelocity>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<NavState>();
            repo.RegisterComponent<SpatialGridData>();
            repo.RegisterComponent<Fdp.Toolkit.Navigation.ManualDrive>();
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f });
            var e = repo.CreateEntity();
            repo.AddComponent(e, new VehicleState());
            repo.AddComponent(e, new SimTransform { Position = Vector3.Zero, Rotation = SimMath.FromYaw(0f) });   // facing +X
            repo.SetAuthority<SimTransform>(e, true);
            repo.AddComponent(e, new SimVelocity());
            var p = VehiclePresets.GetPreset(cls);
            if (cls != VehicleClass.Pedestrian) { p.MaxSpeedRev = 5f; p.MaxSteerRate = 1f; }
            repo.AddComponent(e, p);
            repo.AddComponent(e, new NavState { Mode = KinematicsMode.Manual });
            if (drive is { } d) repo.AddComponent(e, d);
            return (repo, e);
        }

        /// <summary>The smallest turning radius <paramref name="p"/> may drive at <paramref name="speed"/>: full lock (L / tan δ) or v² / a, whichever is wider.</summary>
        private static float MinRadius(in VehicleParams p, float speed)
            => MathF.Max(p.WheelBase / MathF.Tan(p.MaxSteerAngle), speed * speed / p.MaxLatAccel);

        /// <summary>Steps the kinematics frame by frame and returns the tightest radius / allowed-radius ratio seen above 3 m/s, and the top speed.</summary>
        private static (float WorstRatio, float TopSpeed) TurnAgainstTheLimit(EntityRepository repo, Entity e, float seconds, TrajectoryPoolManager? pool = null)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool ?? new TrajectoryPoolManager());
            var p = repo.GetComponent<VehicleParams>(e);
            float worst = float.MaxValue, top = 0f;
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                float v = MathF.Abs(repo.GetComponent<VehicleState>(e).Speed);
                float w = MathF.Abs(repo.GetComponent<SimVelocity>(e).Angular.Z);
                top = MathF.Max(top, v);
                if (v < 3f || w < 1e-4f) continue;
                worst = MathF.Min(worst, v / w / MinRadius(in p, v));
            }
            return (worst, top);
        }

        /// <summary>
        /// ⭐ CE-4345 — a POSSESSED vehicle on full lock and full throttle: at every speed its turning radius is at least the type's minimum for that
        /// speed — full lock's L / tan δ when slow, v² / a_lat when fast (it turns wide at speed, as tightly as ever at a crawl). 🔴 Mutation: no
        /// steer limit in the integrator ⇒ full lock at 20+ m/s ⇒ a radius far under v² / a ⇒ red.
        /// </summary>
        [Fact]
        public void CE4345_APossessedVehicle_TurnsWiderAtSpeed_NeverUnderTheTypesMinimumRadius()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Steer = 1f });
            var (worst, top) = TurnAgainstTheLimit(repo, e, 12f);
            Assert.True(top > 12f, $"anti-vacuity: the car must reach speed (top {top:0.0} m/s)");
            Assert.True(worst >= 0.97f, $"the radius fell to {worst:0.00}× the type's minimum for its speed");
        }

        /// <summary>
        /// ⭐ CE-4345 — the AI drives through the SAME integrator: a car at 18 m/s told to follow a path at right angles to its heading turns no
        /// tighter than v² / a_lat (it used to slew to full lock at once, the cornering-speed cap only braking it afterwards). 🔴 Same mutation ⇒ red.
        /// </summary>
        [Fact]
        public void CE4345_AnAiVehicle_TurnsWiderAtSpeed_NeverUnderTheTypesMinimumRadius()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 18f, startSpeed: 18f, facing: FacingNorth, startY: -40f);
            var (worst, top) = TurnAgainstTheLimit(repo, e, 4f, pool);
            Assert.True(top > 15f, $"anti-vacuity: it turns at speed (top {top:0.0} m/s)");
            Assert.True(worst >= 0.97f, $"the radius fell to {worst:0.00}× the type's minimum for its speed");
        }

        private static void Run(EntityRepository repo, float seconds)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
        }

        private static float YawOf(EntityRepository repo, Entity e)
        {
            var f = Vector3.Transform(Vector3.UnitX, repo.GetComponent<SimTransform>(e).Rotation);
            return MathF.Atan2(f.Y, f.X);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3574</c> (R-3027) — a POSSESSED man down (dead or incapacitated) lies where he fell: the operator's full forward and a turn move him
        /// nowhere; the same man fit (the control) walks and turns. 🔒 User, 2026-12-15: "a dead body can still be moved when possessed by player".
        /// 🔴 Red-proof: drop the down test on the manual branch ⇒ the dead man walks.
        /// </summary>
        [Theory]
        [InlineData(0f, false)]    // dead
        [InlineData(20f, false)]   // incapacitated
        [InlineData(100f, true)]   // fit — the control
        public void CE3574_APossessedManDown_IgnoresTheOperator(float health, bool moves)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = MathF.PI / 2f });
            Hurt(repo, e, health);
            Run(repo, 2f);
            var pos = repo.GetComponent<SimTransform>(e).Position;
            float moved = new Vector2(pos.X, pos.Y).Length();
            if (moves) Assert.True(moved > 0.5f, $"the fit man did not walk ({moved:F2} m)");
            else
            {
                Assert.True(moved < 0.01f, $"a man down walked {moved:F2} m under the operator");
                Assert.InRange(YawOf(repo, e), -0.01f, 0.01f);   // nor turned
            }
            repo.Dispose();
        }

        [Fact]
        public void CE3173_APerson_Strafes_SidewaysAtSixtyPercent_WithoutTurning()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Lateral = 1f, Yaw = 0f });
            float top = repo.GetComponent<VehicleParams>(e).MaxSpeedFwd;
            Run(repo, 2f);
            var pos = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(pos.Y > 0.5f, $"moved left (+Y): {pos}");
            Assert.InRange(MathF.Abs(pos.X), 0f, 0.05f);                                  // no forward drift
            Assert.InRange(YawOf(repo, e), -0.01f, 0.01f);                               // still facing +X
            Assert.InRange(repo.GetComponent<SimVelocity>(e).Linear.Y, 0.6f * top - 0.05f, 0.6f * top + 0.05f);
            repo.Dispose();
        }

        [Fact]
        public void CE3173_APerson_TurnsOnTheSpot_ToTheAskedYaw_AndWalksBackSlower()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Yaw = MathF.PI / 2f });
            Run(repo, 0.5f);
            Assert.InRange(YawOf(repo, e), MathF.PI / 2f - 0.01f, MathF.PI / 2f + 0.01f);
            Assert.InRange(new Vector2(repo.GetComponent<SimTransform>(e).Position.X, repo.GetComponent<SimTransform>(e).Position.Y).Length(), 0f, 0.001f);

            float top = repo.GetComponent<VehicleParams>(e).MaxSpeedFwd;
            repo.SetComponent(e, new Fdp.Toolkit.Navigation.ManualDrive { Forward = -1f, Yaw = MathF.PI / 2f });
            Run(repo, 2f);
            Assert.True(repo.GetComponent<SimTransform>(e).Position.Y < -0.5f, "backwards, away from where he faces");
            Assert.InRange(repo.GetComponent<VehicleState>(e).Speed, -0.6f * top - 0.05f, -0.6f * top + 0.05f);   // signed speed
            repo.Dispose();
        }

        [Fact]
        public void CE3173_AVehicle_Steers_ThenBrakesAndReverses()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Steer = 0.5f });
            Run(repo, 3f);
            Assert.True(repo.GetComponent<VehicleState>(e).Speed > 1f, "throttle moves it");
            Assert.True(YawOf(repo, e) > 0.1f, "steering left turns it left");

            repo.SetComponent(e, new Fdp.Toolkit.Navigation.ManualDrive { Forward = -1f });
            Run(repo, 8f);
            var state = repo.GetComponent<VehicleState>(e);
            Assert.True(state.Speed < -0.5f, $"held back it brakes, then reverses: speed {state.Speed}");
            var v = repo.GetComponent<SimVelocity>(e).Linear;
            var fwd = Vector3.Transform(Vector3.UnitX, repo.GetComponent<SimTransform>(e).Rotation);
            Assert.True(Vector3.Dot(v, fwd) < 0f, "moving backwards");
            repo.Dispose();
        }

        // ── ⭐ CE-4747 (training stations §19 TST-10) — the drive's BRAKE and GEAR ──

        /// <summary>Drives a car up to <paramref name="speed"/> m/s straight ahead, then releases the throttle (returns the run-up distance).</summary>
        private static void RunUpTo(EntityRepository repo, Entity e, float speed)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < 60 * 30 && repo.GetComponent<VehicleState>(e).Speed < speed; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.True(repo.GetComponent<VehicleState>(e).Speed >= speed - 0.5f, "anti-vacuity: the car reaches the run-up speed");
        }

        /// <summary>Full brake from 10 m/s (throttle released) stops within the model's distance v² / (2 · MaxDecel) (plus one step), and stays stopped — never rolling back.
        /// 🔴 Mutation: the brake not read ⇒ the car only coasts at a quarter of MaxDecel ⇒ ~4× the distance ⇒ red.</summary>
        [Fact]
        public void CE4747_FullBrakeFrom10MetresPerSecond_StopsWithinTheModelsDistance()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f });
            RunUpTo(repo, e, 10f);
            float v0 = repo.GetComponent<VehicleState>(e).Speed;
            var start = repo.GetComponent<SimTransform>(e).Position;
            var p = repo.GetComponent<VehicleParams>(e);
            repo.SetComponent(e, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 0f, Brake = 1f });
            Run(repo, 6f);
            var end = repo.GetComponent<SimTransform>(e).Position;
            float travelled = new Vector2((float)(end.X - start.X), (float)(end.Y - start.Y)).Length();
            float model = v0 * v0 / (2f * p.MaxDecel) + v0 / 60f;
            Assert.Equal(0f, repo.GetComponent<VehicleState>(e).Speed, 3);
            Assert.True(travelled <= model, $"stopped in {travelled:0.00} m; the model's distance from {v0:0.0} m/s is {model:0.00} m");
            Assert.True(travelled >= 0.6f * (model - v0 / 60f), $"anti-vacuity: a real stop, not a teleport — the coasting drag adds a quarter of MaxDecel to the brake, so ~0.8× the brake-only distance ({travelled:0.00} m)");
        }

        /// <summary>The brake against full throttle in automatic: the car still slows (brake + drive), and standing with the brake held it does not creep forward. 🔴 Mutation: the
        /// standing hold dropped ⇒ the car creeps ⇒ red.</summary>
        [Fact]
        public void CE4747_TheBrakeHeld_StandingAgainstAGentleThrottle_KeepsTheCarStill()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 0.2f, Brake = 1f });
            Run(repo, 3f);
            Assert.Equal(0f, repo.GetComponent<VehicleState>(e).Speed, 3);
        }

        /// <summary>Reverse gear with a POSITIVE throttle moves the car backward; a forward gear with the same throttle moves it forward; neutral coasts (no drive); gear 0 is today's drive.
        /// 🔴 Mutation: the gear ignored ⇒ reverse moves forward ⇒ red.</summary>
        [Fact]
        public void CE4747_ReverseGear_MovesBackward_ForwardGearForward_NeutralNotAtAll()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Gear = Fdp.Toolkit.Navigation.ManualDrive.GearReverse });
            Run(repo, 3f);
            Assert.True(repo.GetComponent<VehicleState>(e).Speed < -0.5f, $"reverse gear: speed {repo.GetComponent<VehicleState>(e).Speed}");
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X < -0.5f, "backward along its facing (+X)");

            var (fw, f) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Gear = 1 });
            Run(fw, 3f);
            Assert.True(fw.GetComponent<VehicleState>(f).Speed > 1f);

            var (nw, n) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Gear = Fdp.Toolkit.Navigation.ManualDrive.GearNeutral });
            Run(nw, 3f);
            Assert.Equal(0f, nw.GetComponent<VehicleState>(n).Speed, 3);
            repo.Dispose(); fw.Dispose(); nw.Dispose();
        }

        [Fact]
        public void CE3173_ManualWithNoDriveYet_HoldsStill()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, drive: null);
            Run(repo, 1f);
            Assert.Equal<System.Numerics.Vector3>(Vector3.Zero, repo.GetComponent<SimTransform>(e).Position);
            repo.Dispose();
        }

        // ── ⭐ CE-3181 (M-5, docs/DESIGN_Entity_Control.md §6) — a manual person never leaves the walkable navmesh ──

        /// <summary>The walkable mesh is x ≤ 5. <c>clamp</c>: off it projects to the nearest mesh point, as Recast's nearest-poly
        /// does (the wall case); otherwise off it has no projection at all, as a blocked polygon in the fake navmesh.</summary>
        private sealed class WallAtFive : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            private readonly bool _clamp;
            public WallAtFive(bool clamp) => _clamp = clamp;
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => p.X <= 5f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
            {
                if (p.X <= 5f) { snapped = p; return true; }
                snapped = _clamp ? new Vector3(5f, p.Y, p.Z) : p;
                return _clamp;
            }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        [Fact]
        public void CE3181_APersonWalkingIntoAWall_SlidesAlongIt_NeverThrough()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian,
                new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = MathF.PI / 4f });   // north-east, into the wall
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new WallAtFive(clamp: true));
            Run(repo, 7f);                                                     // ~1 m/s at 45°: the wall is reached, then followed
            var atWall = repo.GetComponent<SimTransform>(e).Position;
            Run(repo, 4f);
            var pos = repo.GetComponent<SimTransform>(e).Position;
            Assert.InRange(pos.X, 4.9f, 5f + CarKinem.Controllers.ManualMotion.OnMeshTolerance);   // at the wall, not through it
            Assert.True(pos.Y > atWall.Y + 1.5f, $"slid along the wall (+Y): {atWall} -> {pos}");  // kept moving where the mesh allows
            repo.Dispose();
        }

        [Fact]
        public void CE3181_AStepWithNoMeshUnderIt_IsRefused_AndABodyAlreadyOffTheMesh_MovesFreely()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = 0f });
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new WallAtFive(clamp: false));
            Run(repo, 10f);
            Assert.InRange(repo.GetComponent<SimTransform>(e).Position.X, 4.8f, 5f);   // stopped at the edge
            repo.Dispose();

            (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = 0f });
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new WallAtFive(clamp: false));
            var tf = repo.GetComponent<SimTransform>(e);
            tf.Position = new Vector3(10f, 0f, 0f);                                     // spawned off the mesh
            repo.SetComponent(e, tf);
            Run(repo, 1f);
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X > 10.5f, "not trapped where it already stood");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-1208</c> (Entity Control §8b; R-265) — the operator's WALK is his type's walk, not half his run: Gait 0 runs at the top
        /// (the pedestrian preset's 6 m/s sprint), Gait 1 walks at <c>HumanGait.WalkSpeed</c> (1.5) when the type states none, at the
        /// type's own <c>WalkSpeed</c> when it does, and never above the run. 🔴 Red before: Gait 1 = top × 0.5 (3 m/s here).
        /// </summary>
        [Theory]
        [InlineData(0, 0f, 6.0f)]     // run: the top
        [InlineData(1, 0f, 1.5f)]     // walk: the engine's default
        [InlineData(1, 1.2f, 1.2f)]   // walk: the type's own
        [InlineData(1, 9f, 6.0f)]     // a walk stated above the run is held to the run
        public void CE1208_TheOperatorsWalk_IsHisTypesWalk_AndHisRunIsHisTop(byte gait, float typeWalk, float expected)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = 0f, Gait = gait });
            var p = repo.GetComponent<VehicleParams>(e);
            p.WalkSpeed = typeWalk;
            repo.SetComponent(e, p);
            Run(repo, 5f);
            var v = repo.GetComponent<SimVelocity>(e).Linear;
            Assert.Equal(expected, new Vector2(v.X, v.Y).Length(), 1);
            repo.Dispose();
        }

        // ── ⭐ CE-2304 (Navigation v2 §3.4a) — seven men inside one house: avoidance across storeys, and through walls ──

        // ── ⭐⭐ CE-13468 (Motion_Domains §5o) — a CIVILIAN walks like a person in a street; a soldier as before ──────────────

        private static void Civilian(EntityRepository repo, Entity e, bool civilian)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>()) repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            if (civilian) repo.AddComponent(e, new Fdp.Toolkit.Civilians.CivilianState());
        }

        private static float Degrees(float radians) => radians * 180f / MathF.PI;

        private static float Turned(float from, float to) => MathF.Abs(MathF.IEEERemainder(to - from, 2f * MathF.PI));

        private static float SpeedOf(EntityRepository repo, Entity e)
        {
            var v = repo.GetComponent<SimVelocity>(e).Linear;
            return new Vector2(v.X, v.Y).Length();
        }

        /// <summary>The fastest he turned in any one frame of <paramref name="seconds"/> (degrees per second).</summary>
        private static float FastestTurn(EntityRepository repo, Entity e, float seconds)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float worst = 0f;
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                float was = YawOf(repo, e);
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                worst = MathF.Max(worst, Degrees(Turned(was, YawOf(repo, e))) * 60f);
            }
            return worst;
        }

        /// <summary>⭐⭐ <c>CE-13468</c> WB-1 — sent behind him, or aiming behind him, a civilian turns at most 150°/s; a soldier still at 360°/s.
        /// 🔴 Red-proof: <c>CivilianTurnRate</c> not passed (walking, or the facing step) ⇒ 360°/s.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]   // the facing step (a look or an aim)
        public void CE13468_ACivilianTurnsAtAHumanRate_ASoldierAsBefore(bool aiming)
        {
            float Rate(bool civilian)
            {
                var (repo, e) = aiming ? AimedStander(new Vector3(-20f, 0.5f, 1f)) : ManualWorld(VehicleClass.Pedestrian, null);
                if (!aiming) repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-6f, 0.1f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.1f });
                Civilian(repo, e, civilian);
                float worst = FastestTurn(repo, e, 2f);
                repo.Dispose();
                return worst;
            }
            Assert.InRange(Rate(civilian: true), 100f, 151f);
            Assert.InRange(Rate(civilian: false), 300f, 361f);
        }

        /// <summary>A PASSAGE 1.5 m wide (|y| ≤ 0.75) along x; an off-mesh point projects straight back onto its edge.</summary>
        private sealed class Passage : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => MathF.Abs(p.Y) <= 0.75f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF) { snapped = new Vector3(p.X, Math.Clamp(p.Y, -0.75f, 0.75f), p.Z); return true; }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        /// <summary>⭐⭐ R-4485 (CE-13468 DONE WHEN ⑥; supersedes WB-2) — PEOPLE ARE NOT STATIC PILLARS: a man STANDING in a 1.5 m passage lets a walker through — the walker passes
        /// within 10 s; the stander steps aside at most 1 m, his heading turned at most 30°, in ONE step (never back and forth); nobody coming, he stands still.
        /// 🔴 Red-proof: the stander yields to nobody (the old WB-2) ⇒ the walker is held; he turns to walk his dodge ⇒ his heading swings.</summary>
        [Theory]
        [InlineData(true)]    // he faces the side he steps to
        [InlineData(false)]   // he faces away from it: a slant, never a step straight back (W1)
        public void R4485_AManStandingInAPassage_StepsAsideWithoutTurning_AndTheWalkerPasses(bool facingHisSide)
        {
            var (repo, walker, pool) = TrajectoryWorld(targetSpeed: 1.4f, startSpeed: 1.4f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Civilian(repo, walker, true);
            var stander = Stander(repo, new Vector3(5f, 0.1f, 0f));
            repo.SetComponent(stander, new SimTransform { Position = new Vector3(5f, 0.1f, 0f), Rotation = SimMath.FromYaw(facingHisSide ? MathF.PI / 2f : -MathF.PI / 2f) });   // standing across the passage; north of the walker's line, he steps north
            repo.AddComponent(stander, new Fdp.Toolkit.Civilians.CivilianState());
            repo.SetAuthority<SimTransform>(stander, true);   // his own motion is simulated here
            repo.AddComponent(walker, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });   // a body the grid sees (Stander registered the type)
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new Passage());
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float yaw0 = YawOf(repo, stander), turned = 0f, moved = 0f, passedAt = -1f;
            int steps = 0; bool stepping = false; float backed = 0f;
            for (int i = 0; i < 12 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var sp = repo.GetComponent<SimTransform>(stander).Position;
                moved = MathF.Max(moved, Vector2.Distance(new Vector2(sp.X, sp.Y), new Vector2(5f, 0.1f)));
                turned = MathF.Max(turned, Degrees(Turned(yaw0, YawOf(repo, stander))));
                bool now = SpeedOf(repo, stander) > 0.01f;
                var sv = repo.GetComponent<SimVelocity>(stander).Linear;
                if (sv.X * sv.X + sv.Y * sv.Y > 0.09f) backed = MathF.Max(backed, Degrees(Turned(YawOf(repo, stander), MathF.Atan2(sv.Y, sv.X))));
                if (now && !stepping) steps++;
                stepping = now;
                if (passedAt < 0f && repo.GetComponent<SimTransform>(walker).Position.X > 7f) passedAt = i / 60f;
            }
            float standerSpeed = SpeedOf(repo, stander);
            pool.Dispose();
            repo.Dispose();
            Assert.True(passedAt is >= 0f and <= 10f, $"the walker was held: past him at {passedAt:F1} s (−1: never)");
            Assert.True(moved is > 0.05f and <= 1.0f, $"the stander stepped {moved:F2} m aside (he must yield, at most 1 m)");
            Assert.True(turned <= 30f, $"the stander turned {turned:F0}°");
            Assert.True(backed <= 120f, $"the stander stepped {backed:F0}° off his facing (backing)");
            Assert.True(steps == 1, $"the stander stepped {steps} times (one step per pass)");
            Assert.True(standerSpeed == 0f, $"the walker gone, the stander still moves at {standerSpeed:F2} m/s");
        }

        /// <summary>⭐⭐ <c>CE-13468</c> WB-3 — told to stand, a civilian is still within a third of a second of creeping, and then exactly still.
        /// 🔴 Red-proof: the snap dropped ⇒ the controller's tail (over a second below 0.3 m/s).</summary>
        [Fact]
        public void CE13468_ACivilianStopping_Stops_WithNoCreep()
        {
            (int Creeping, float End) Stop(bool civilian)
            {
                var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.4f, startSpeed: 1.4f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
                Civilian(repo, e, civilian);
                var spatial = new SpatialHashSystem();
                var kin = new CarKinematicsSystem(pool);
                for (int i = 0; i < 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
                var nav = repo.GetComponent<NavState>(e); nav.Mode = KinematicsMode.None; nav.TargetSpeed = 0f; repo.SetComponent(e, nav);
                int creeping = 0;
                for (int i = 0; i < 3 * 60; i++)
                {
                    spatial.Execute(repo, 1f / 60f);
                    kin.Execute(repo, 1f / 60f);
                    float v = SpeedOf(repo, e);
                    if (v > 0.01f && v < 0.3f) creeping++;
                }
                float end = SpeedOf(repo, e);
                pool.Dispose();
                repo.Dispose();
                return (creeping, end);
            }
            var civil = Stop(civilian: true);
            Assert.True(civil.Creeping <= 18 && civil.End == 0f, $"{civil.Creeping} frames of creep, ending at {civil.End:F3} m/s");
            Assert.True(Stop(civilian: false).Creeping > 18, "the soldier's stop has no tail - this proves nothing");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13468</c> WB-4 — a civilian setting off through a knot of standing people: never faster than he wants to walk, never swinging more than 75° in half a
        /// second, and walking within a second and a half. 🔴 Red-proofs: the cap dropped ⇒ faster than 1.4 · the ease dropped ⇒ he swings · the speed left to the
        /// proportional controller alone ⇒ he creeps.
        /// </summary>
        [Fact]
        public void CE13468_AWalkingCivilian_IsBentByOthers_NeverKicked_AndDoesNotCreep()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.4f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Civilian(repo, e, true);
            foreach (var at in new[] { new Vector3(1.4f, 0.5f, 0f), new Vector3(3f, -0.5f, 0f), new Vector3(4.5f, 0.6f, 0f), new Vector3(6f, -0.4f, 0f), new Vector3(7.5f, 0.3f, 0f) })
                Stander(repo, at);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var yaw = new float[10 * 60];
            float fastest = 0f, swing = 0f, atSecondAndAHalf = 0f;
            for (int i = 0; i < yaw.Length; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                yaw[i] = YawOf(repo, e);
                fastest = MathF.Max(fastest, SpeedOf(repo, e));
                if (i >= 30) swing = MathF.Max(swing, Degrees(Turned(yaw[i - 30], yaw[i])));
                if (i == 89) atSecondAndAHalf = SpeedOf(repo, e);
            }
            float got = repo.GetComponent<SimTransform>(e).Position.X;
            Assert.True(fastest <= 1.41f, $"kicked to {fastest:F2} m/s");
            Assert.True(swing <= 75.5f, $"swung {swing:F0}° in half a second");
            Assert.True(atSecondAndAHalf > 0.55f, $"creeping at {atSecondAndAHalf:F2} m/s after 1.5 s");
            Assert.True(got > 5.5f, $"he did not get through: x {got:F1} m after 10 s");
            pool.Dispose();
            repo.Dispose();

            // and a man running straight at him: the dodge the avoidance asks for is big and lasts, his own speed still bounds it
            (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.4f, startSpeed: 1.4f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Civilian(repo, e, true);
            var from = new Vector3(6f, 0.1f, 0f);
            var runner = Stander(repo, from);
            repo.SetComponent(runner, new SimTransform { Position = from, Rotation = SimMath.FromYaw(MathF.PI) });
            repo.SetAuthority<SimTransform>(runner, true);
            repo.SetComponent(runner, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-8f, 0.1f, 0f), TargetSpeed = 3f, ArrivalRadius = 0.1f });
            spatial = new SpatialHashSystem();
            kin = new CarKinematicsSystem(pool);
            fastest = 0f;
            for (int i = 0; i < 8 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); fastest = MathF.Max(fastest, SpeedOf(repo, e)); }
            Assert.True(fastest <= 1.41f, $"kicked to {fastest:F2} m/s by a man running at him");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>⭐⭐ <c>CE-13468</c> (§5o.1, W2) — a civilian whose way is shut (a 0.9 m gap between standing people) WAITS: walking or standing, never creeping
        /// under 0.3 m/s for a second; with a way round (one man dead ahead) he still walks round and on.
        /// 🔴 Red-proof: the wait dropped ⇒ he presses into the gap at 0.19 m/s for 7 s (the ease averaging a dodge that flips sides every tick).</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13468_AWalkerWhoseWayIsShut_Waits_NeverCreeps(bool shut)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.2f, startSpeed: 1.2f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Civilian(repo, e, true);
            if (shut) { for (int k = -4; k <= 4; k++) if (k != 0) Stander(repo, new Vector3(3f, k * 0.45f, 0f)); }
            else Stander(repo, new Vector3(3f, 0f, 0f));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            int creep = 0, longest = 0;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                float v = SpeedOf(repo, e);
                creep = v > 0.01f && v < CarKinem.Controllers.HumanGait.StopSnapMps ? creep + 1 : 0;
                longest = Math.Max(longest, creep);
            }
            Assert.True(longest < 60, $"crept under {CarKinem.Controllers.HumanGait.StopSnapMps} m/s for {longest / 60f:F2} s");
            if (!shut) Assert.True(repo.GetComponent<SimTransform>(e).Position.X > 5f, $"he did not get round: x {repo.GetComponent<SimTransform>(e).Position.X:F1} m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>⭐⭐ <c>CE-13468</c> WB-5 — sent a metre behind him, a civilian turns and walks it; a soldier backs into it as before (CE-2528).
        /// 🔴 Red-proof: the civilian condition dropped from the short step ⇒ he backs, facing east.</summary>
        [Fact]
        public void CE13468_ACivilianDoesNotBackIntoASpotBehindHim()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-1f, 0.05f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.1f });
            Civilian(repo, e, true);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float worst = 0f, furthest = 0f, facedAway = 0f;
            for (int i = 0; i < 3 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var v = repo.GetComponent<SimVelocity>(e).Linear;
                if (new Vector2(v.X, v.Y).Length() > 0.05f) worst = MathF.Max(worst, Degrees(Turned(YawOf(repo, e), MathF.Atan2(v.Y, v.X))));
                furthest = MathF.Min(furthest, repo.GetComponent<SimTransform>(e).Position.X);
                facedAway = MathF.Max(facedAway, Degrees(MathF.Abs(YawOf(repo, e))));
            }
            Assert.True(worst <= 120f, $"he walked {worst:F0}° off his heading");
            // within 90° of the spot it is a side step again (the short step), so he need not come all the way round
            Assert.True(furthest < -0.5f && facedAway >= 80f, $"he turned {facedAway:F0}° and got to x {furthest:F2}");
            repo.Dispose();
        }

        /// <summary>A man standing still at <paramref name="at"/>, in the collider hash (as every person is).</summary>
        private static Entity Stander(EntityRepository repo, Vector3 at)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var n = repo.CreateEntity();
            repo.AddComponent(n, new VehicleState());
            repo.AddComponent(n, new SimTransform { Position = at, Rotation = SimMath.FacingEast });
            repo.AddComponent(n, new SimVelocity());
            repo.AddComponent(n, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(n, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(n, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            return n;
        }

        /// <summary>
        /// ⭐ <c>CE-2304</c> — a man on ANOTHER STOREY is not avoided: the walker passes over the man standing in the room below without
        /// a swerve; the same man on his own floor makes him give way (which proves the encounter is close enough to matter).
        /// ✅ Red-proof: drop the storey test in <c>ApplyCollisionAvoidance</c> ⇒ the walker swerves for the man below.
        /// </summary>
        [Theory]
        [InlineData(-3f, false)]
        [InlineData(0f, true)]
        public void CE2304_AWalker_GivesWayToAManOnHisFloor_NeverToOneOnTheFloorBelow(float dz, bool givesWay)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            Stander(repo, new Vector3(4f, 0.3f, dz));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float worst = 0f;
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                worst = MathF.Max(worst, MathF.Abs(repo.GetComponent<SimTransform>(e).Position.Y));
            }
            float x = repo.GetComponent<SimTransform>(e).Position.X;
            if (givesWay) Assert.True(worst > 0.2f || x < 6f, $"a man on his own floor in his way changed nothing: swerve {worst:F2} m, at x {x:F2}");
            else Assert.True(x > 6f && worst < 0.05f, $"the man on the floor below held him up: swerve {worst:F2} m, at x {x:F2}");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>The walkable mesh is y ≤ 0.5 (a wall along the path's north side); off it projects onto the wall, as Recast's nearest-poly does.</summary>
        private sealed class WallNorthOfThePath : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => p.Y <= 0.5f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
            {
                snapped = p.Y <= 0.5f ? p : new Vector3(p.X, 0.5f, p.Z);
                return true;
            }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        /// <summary>
        /// ⭐ <c>CE-2304</c> — a walker the men beside him push off his path is never pushed THROUGH A WALL: his step stays on the walkable
        /// mesh (CE-3181's rule, now for an AI walker too). 📌 Live: a rifleman ended 1 m outside the house he was posted in.
        /// ✅ Red-proof: drop the <c>KeepOnNavmesh</c> call on the autonomous step ⇒ he ends north of the wall.
        /// </summary>
        [Fact]
        public void CE2304_AWalkerPushedByTheMenBesideHim_StaysInsideTheWall()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new WallNorthOfThePath());
            for (float x = 2f; x <= 9f; x += 0.7f) Stander(repo, new Vector3(x, -0.6f, 0f));   // a file of men along his south side
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float north = float.MinValue;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                north = MathF.Max(north, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            Assert.True(north > 0.3f, $"the men beside him pushed him north ({north:F2} m) — else this proves nothing");
            Assert.True(north <= 0.5f + CarKinem.Controllers.ManualMotion.OnMeshTolerance, $"pushed {north:F2} m north, through the wall at 0.5 m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2304</c> (N3) — a walker shoved by the men beside him is never pushed THROUGH A BUILDING'S WALL, even with no navmesh to
        /// hold him: his bent step is traced against closed barriers like a vehicle's (CE-2198). 📌 Live a rifleman with no move at all
        /// was shoved 1.3 m out through a house's wall — the navmesh stops a body radius short of the wall, so in that margin he was free.
        /// ✅ Red-proof: drop the <c>bentWalker</c> trace ⇒ he ends inside the wall line.
        /// </summary>
        [Fact]
        public void CE2304_AWalkerShovedAtABuildingsWall_NeverGoesThroughIt()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            const string walls = "\"walls\":[{\"from\":[0,0],\"to\":[30,0]},{\"from\":[30,0],\"to\":[30,10]},{\"from\":[30,10],\"to\":[0,10]},{\"from\":[0,10],\"to\":[0,0]}]";
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(   // a house whose south wall runs 0.5 m north of his path
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[30,0],[30,10],[0,10]]," +
                "\"storeys\":[{\"height\":3," + walls + "}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[-5,0.5]}}]}"));
            for (float x = 2f; x <= 9f; x += 0.6f) Stander(repo, new Vector3(x, -0.45f, 0f));   // a file of men pressing him north
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float north = float.MinValue;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                north = MathF.Max(north, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            Assert.True(north > 0.2f, $"the men beside him pushed him north ({north:F2} m) — else this proves nothing");
            Assert.True(north < 0.5f, $"pushed {north:F2} m north, through the wall at 0.5 m");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13469</c> (the user, live, lc-showcase-dog-attack: people <i>"left the house through its side wall"</i>) — a man who STANDS inside (no move of his own) and is nudged at the wall is never let through it, nor
        /// does the speed of the nudge carry him out. 🔴 Red-proof: the path-step fallback taken with no path ⇒ he brakes across the wall.
        /// </summary>
        [Theory]
        [InlineData(0.5f, true)]
        [InlineData(1.1f, true)]
        [InlineData(2f, true)]
        [InlineData(1.1f, false)]   // whoever nudged him is gone: nobody bends his step any more, he only rolls out
        public void CE13469_AStandingManNudgedAtAWall_NeverCoastsThroughIt(float speed, bool pressed)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 0f, startSpeed: speed, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            const string walls = "\"walls\":[{\"from\":[0,0],\"to\":[30,0]},{\"from\":[30,0],\"to\":[30,10]},{\"from\":[30,10],\"to\":[0,10]},{\"from\":[0,10],\"to\":[0,0]}]";
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[30,0],[30,10],[0,10]]," +
                "\"storeys\":[{\"height\":3," + walls + "}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[-5,0.5]}}]}"));
            // he stands 0.25 m inside the south wall's middle line, heading at it, with the speed of a nudge; the man behind him presses on
            repo.SetComponent(e, new SimTransform { Position = new Vector3(5f, 0.75f, 0f), Rotation = SimMath.FromYaw(-MathF.PI / 2f) });
            repo.SetComponent(e, new SimVelocity { Linear = new Vector3(0f, -speed, 0f) });
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.None });
            if (pressed) Stander(repo, new Vector3(5.05f, 1.15f, 0f));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float south = float.MaxValue;
            for (int i = 0; i < 5 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                south = MathF.Min(south, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            pool.Dispose(); repo.Dispose();
            Assert.True(south < 0.74f, System.FormattableString.Invariant($"nothing moved him ({south:F2}) — else this proves nothing"));
            Assert.True(south > 0.5f, System.FormattableString.Invariant($"he went through the wall at y 0.5: {south:F2}"));
        }

        /// <summary>
        /// ⭐ <c>CE-2450</c> (behaviors' note: a man inside a house held still on a short planned path) — a walker whose step avoidance bends INTO a
        /// building's wall takes his PATH's step instead (the CE-6014 rule for a hull, now for a person): he walks on along his path, never through the
        /// wall. 📌 Live (<c>pc-defend-house</c>): a rifleman 0.38 m from his path, beside a wall, was refused every step for minutes — speed 0 with
        /// acceleration asked, turning on the spot — while his neighbour walked 14 m. 🔴 Red-proof: without the path-step retry he stands at the wall.
        /// </summary>
        [Fact]
        public void CE2450_AWalkerAvoidanceBendsIntoAWall_TakesHisPathsStep_AndWalksOn()
        {
            var (openEast, _) = WalkPastAFileOfMen(house: false);
            var (houseEast, north) = WalkPastAFileOfMen(house: true);
            Assert.True(openEast > 1.5f, $"without the house the men only slow him ({openEast:F2} m in 10 s) — else this proves nothing");
            Assert.True(north < 0.5f, $"pushed {north:F2} m north, through the wall at 0.5 m");
            Assert.True(houseEast > 0.6f * openEast, $"he stood at the wall: {houseEast:F2} m along his path in 10 s (in the open: {openEast:F2} m)");
        }

        /// <summary>
        /// ⭐ <c>CE-18078</c> (tutorial: a man on foot stops at a parked car and gives up) — a walker whose path runs at a parked car walks ROUND it, whether
        /// the car stands dead on his line or a little to one side, and never through it. 📌 fl-napalm-strike on the 1 m terrain: his path ran exactly through the
        /// car's centre, his avoidance (scaled by his own speed) went slack as he slowed, nothing chose a side, and he stood at the car for 90 s (0.3 m off his line —
        /// the old 10 m grid's snap — he slid past). 🔴 Red-proof: avoidance by his own speed only ⇒ the centred case stalls ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(0.3f)]
        [InlineData(-0.3f)]
        public void CE18078_AWalkerWalksRoundAParkedCar_EvenDeadOnHisLine(float carY)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var car = repo.CreateEntity();
            repo.AddComponent(car, new VehicleState());
            repo.AddComponent(car, new SimTransform { Position = new Vector3(40f, carY, 0f), Rotation = SimMath.FromYaw(MathF.PI / 2f) });   // across his path, as fl-napalm-strike's
            repo.AddComponent(car, new SimVelocity());
            repo.AddComponent(car, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(car, VehiclePresets.GetPreset(VehicleClass.PersonalCar));
            repo.AddComponent(car, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.4f, CollisionLayer = 1 });
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue;
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                closest = MathF.Min(closest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(40f, carY)));
            }
            var at = repo.GetComponent<SimTransform>(e).Position;
            pool.Dispose(); repo.Dispose();
            Assert.True(at.X > 60f, System.FormattableString.Invariant($"he stood at the car (x 40): at ({at.X:F2}, {at.Y:F2})"));
            Assert.True(closest > 0.9f, System.FormattableString.Invariant($"he walked through the car: {closest:F2} m from its centre"));
        }

        /// <summary>A NARROW walkable strip (|y| ≤ 0.2, a stair's walkable mesh once a body radius is eroded off it); an off-strip point projects
        /// to the strip's centre VERTEX at or behind it (whole metres) — as Recast's nearest point on a stair's coarse poly does (the path's corner).</summary>
        private sealed class NarrowStrip : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => MathF.Abs(p.Y) <= 0.2f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
            {
                snapped = MathF.Abs(p.Y) <= 0.2f ? p : new Vector3(MathF.Floor(p.X), 0f, p.Z);
                return true;
            }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2552</c> (R-2164) — TWO walkers side by side on one path along a NARROW walkable strip (mirror-image, 0.3 m apart, as on OBJ's stair)
        /// both walk on: avoidance pushes them apart off the strip, the on-mesh guard slides each back to the corner behind him, and then his PATH step is
        /// taken instead. 📐 pc-defend-house: two riflemen side by side on OBJ's 1 m stair were slid back to their path corners every other tick and stood
        /// there the whole run. 🔴 Red-proof: without the slid-back test each is put back every tick and makes almost no way.
        /// </summary>
        [Fact]
        public void CE2552_TwoWalkersSideBySideOnANarrowStrip_BothWalkOn()
        {
            // both already walking up it (as on the stair), so each faces his way
            var (repo, a, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 1.5f, startY: 0.15f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var b = repo.CreateEntity();   // his mirror image on the same path
            repo.AddComponent(b, new VehicleState { Speed = 1.5f });
            repo.AddComponent(b, new SimTransform { Position = new Vector3(0f, -0.15f, 0f), Rotation = SimMath.FacingEast });
            repo.SetAuthority<SimTransform>(b, true);
            repo.AddComponent(b, new SimVelocity { Linear = new Vector3(1.5f, 0f, 0f) });
            repo.AddComponent(b, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.AddComponent(b, repo.GetComponent<NavState>(a));
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            foreach (var w in new[] { a, b })   // bodies the spatial grid sees, so each gives way to the other
                repo.AddComponent(w, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new NarrowStrip());
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float worst = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                worst = MathF.Max(worst, MathF.Max(MathF.Abs(repo.GetComponent<SimTransform>(a).Position.Y), MathF.Abs(repo.GetComponent<SimTransform>(b).Position.Y)));
            }
            float ax = repo.GetComponent<SimTransform>(a).Position.X, bx = repo.GetComponent<SimTransform>(b).Position.X;
            pool.Dispose();
            repo.Dispose();
            Assert.True(ax > 4f && bx > 4f, $"they stood on the strip: {ax:F2} m and {bx:F2} m along the path in 10 s (1.5 m/s asked)");
            Assert.True(worst <= 0.2f + CarKinem.Controllers.ManualMotion.OnMeshTolerance + 0.1f, $"they left the strip by {worst:F2} m");
        }

        /// <summary>⭐ CE-2557 — a mesh that ENDS at x = 2 (a stair's side, as the query at his height sees it): a point beyond projects far away, so
        /// the on-mesh guard has no slide and holds the step where he stands.</summary>
        private sealed class MeshEndsAtTwo : Fdp.Toolkit.Navigation.INavmeshProvider
        {
            public bool IsWalkable(Vector3 p, uint layerMask = 0xFFFFFFFF) => p.X <= 2f;
            public bool ProjectToNavmesh(Vector3 p, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
            {
                snapped = p.X <= 2f ? p : new Vector3(-10f, 0f, p.Z);
                return true;
            }
            public int SampleNavmeshPoints(Vector3 c, float r, Span<Vector3> results, uint layerMask = 0xFFFFFFFF) => 0;
            public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => false;
            public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => float.PositiveInfinity;
            public uint QueryVersion() => 0;
            public int PlanPath(Vector3 from, Vector3 to, Span<Fdp.Toolkit.Navigation.NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => 0;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2557</c> (R-2165) — a walker whose PATH leaves the mesh query's reach (📐 bt-window-duel: House A's path steps off the stair's SIDE at
        /// (108.3, 101.85, z 0.6) onto the floor 0.4 m below) walks on even while avoidance bends his step: the guard holds the bent step where he stands
        /// (no slide), CE-2552 takes his PATH step, and a path step the guard would also hold is taken as it is. 📌 Live the window man stood there at
        /// speed 3 for the rest of the run (at base, without CE-2552's fallback, at the stair's top corner). 🔴 Red-proof: with CE-2552's `&lt; 0` (only a
        /// slide BACK refused) he stops at the mesh's end.
        /// </summary>
        [Fact]
        public void CE2557_AWalkerWhosePathLeavesTheMesh_WalksOnWhileBent()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 1.5f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>())
                repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            for (float x = 0.5f; x <= 8f; x += 0.6f) Stander(repo, new Vector3(x, -0.6f, 0f));   // a file of men beside him, so avoidance bends every step
            repo.SetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>(new MeshEndsAtTwo());
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            float x2 = repo.GetComponent<SimTransform>(e).Position.X;
            pool.Dispose();
            repo.Dispose();
            Assert.True(x2 > 4f, $"he stood where his path leaves the mesh: {x2:F2} m along it in 10 s (1.5 m/s asked)");
        }

        /// <summary>CE-2450's walk: 10 s on his path east along a file of men 0.45 m to his south; the house's south wall (when present) 0.5 m to his north.</summary>
        private (float East, float North) WalkPastAFileOfMen(bool house)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            if (house)
            {
                const string walls = "\"walls\":[{\"from\":[0,0],\"to\":[30,0]},{\"from\":[30,0],\"to\":[30,10]},{\"from\":[30,10],\"to\":[0,10]},{\"from\":[0,10],\"to\":[0,0]}]";
                repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
                repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                    "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                    "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[30,0],[30,10],[0,10]]," +
                    "\"storeys\":[{\"height\":3," + walls + "}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[-5,0.5]}}]}"));
            }
            for (float x = 1f; x <= 25f; x += 0.6f) Stander(repo, new Vector3(x, -0.45f, 0f));
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            float north = float.MinValue;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                north = MathF.Max(north, repo.GetComponent<SimTransform>(e).Position.Y);
            }
            float east = repo.GetComponent<SimTransform>(e).Position.X;
            pool.Dispose();
            repo.Dispose();
            return (east, north);
        }

        /// <summary>⭐ AQ104 I (R-2079; behaviors' handoff item 1) — a person ARRIVES only on the destination's level. 📐 Peek and Fire
        /// §12.7: the attacker stood on the ground floor under the window man (z 3) and was "arrived" for 160 s — arrival was 2-D. ⭐ The
        /// same point on his own floor still arrives (the control); on a path and driven direct.</summary>
        [Theory]
        [InlineData(KinematicsMode.CustomTrajectory, 3f, false)]
        [InlineData(KinematicsMode.CustomTrajectory, 0f, true)]
        [InlineData(KinematicsMode.Direct, 3f, false)]
        [InlineData(KinematicsMode.Direct, 0f, true)]
        public void AQ104I_APersonUnderTheirDestination_OnAnotherFloor_HasNotArrived(KinematicsMode mode, float destZ, bool arrives)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            const string walls = "\"walls\":[{\"from\":[0,0],\"to\":[10,0]},{\"from\":[10,0],\"to\":[10,10]},{\"from\":[10,10],\"to\":[0,10]},{\"from\":[0,10],\"to\":[0,0]}]";
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(   // a two-storey house, a slab at z 3
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[10,0],[10,10],[0,10]]," +
                "\"storeys\":[{\"height\":3," + walls + "},{\"height\":3," + walls + "}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[-5,0.5]}}]}"));
            var at = new Vector3(5f, 5f, 0f);
            var dest = new Vector3(5f, 5.2f, destZ);
            pool.RegisterTrajectoryWithKey(new[] { at, dest }, 8);   // the planner's short move: the two points as asked
            ref var tf0 = ref repo.GetComponentRW<SimTransform>(e);
            tf0.Position = at;
            ref var nav0 = ref repo.GetComponentRW<NavState>(e);
            nav0.Mode = mode;
            nav0.TrajectoryId = 8;
            nav0.FinalDestination = dest;
            nav0.ArrivalRadius = 0.5f;
            var spatial = new SpatialHashSystem();
            var kin     = new CarKinematicsSystem(pool);
            for (int i = 0; i < 3 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(end.Z < 0.5f, $"{mode}: still on the ground floor (z {end.Z:F2}) — else this proves nothing");
            Assert.Equal(arrives ? 1 : 0, repo.GetComponent<NavState>(e).HasArrived);
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-3110</c> I-2c (R-271) — kinematics does not drive an EMBARKED entity (the carry owns its transform): the same
        /// moving body that advances when free stays exactly where the carry left it once it carries <c>IsEmbarkedTag</c>.</summary>
        [Fact]
        public void CE3110_I2c_AnEmbarkedBody_IsNotDrivenByKinematics()
        {
            var (free, f) = OnTheSlope(new Vector3(10, 2, 0), new Vector3(0, 10, 0));
            Drive(free, 10);
            Assert.True(free.GetComponent<SimTransform>(f).Position.Y > 2.5f, "control: a free body moves");

            var (aboard, a) = OnTheSlope(new Vector3(10, 2, 0), new Vector3(0, 10, 0));
            aboard.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
            aboard.AddComponent(a, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
            Drive(aboard, 10);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(10, 2, 0), aboard.GetComponent<SimTransform>(a).Position);
        }

        // ── ⭐ CE-2167 (V5, docs/designs/vehicle-tactics/DESIGN_Vehicle_Exposure_Cycle.md §5) — an AI vehicle can REVERSE ────────────

        /// <summary>
        /// ⭐⭐ <c>CE-2167</c> (V5) — an AI tank given a point straight BEHIND it, reverse allowed, backs to it and keeps facing the way it
        /// faced (out of a firing position into the hide). 🔴 Red-proof: <c>BicycleModel</c> clamped speed at 0 — the kinematics asked
        /// for reverse and the tank stood still.
        /// </summary>
        [Fact]
        public void V5_AnAiTank_ReversesToAPointBehindIt_FacingUnchanged()
        {
            var (repo, e) = ManualWorld(VehicleClass.Tank, null);
            repo.SetComponent(e, new NavState
            {
                Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-20f, 0f, 0f), TargetSpeed = 6f, ArrivalRadius = 1.5f,
                ReverseAllowed = 1,
            });
            Run(repo, 15f);
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(at.X < -17f, $"it backed to the point: x {at.X:F1}");
            Assert.InRange(MathF.Abs(at.Y), 0f, 0.5f);
            Assert.InRange(MathF.Abs(YawOf(repo, e)), 0f, 2f * MathF.PI / 180f);   // still facing east
            Assert.Equal(1, repo.GetComponent<NavState>(e).HasArrived);
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-2167</c> (V5) — backing ALONG a path counts as progress (it froze: the forward vector points against the
        /// tangent while reversing), so a reversing vehicle reaches the end of its path.</summary>
        [Fact]
        public void V5_ReversingAlongAPath_MakesProgress()
        {
            var tank = VehiclePresets.GetPreset(VehicleClass.Tank);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 6f, startSpeed: 0f, facing: SimMath.FromYaw(MathF.PI), vehicle: tank);
            var nav = repo.GetComponent<NavState>(e);
            nav.ReverseAllowed = 1;
            repo.SetComponent(e, nav);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 10 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(at.X > 30f, $"it backed east along the path: x {at.X:F1}");
            Assert.True(repo.GetComponent<NavState>(e).ProgressS > 25f, $"progress {repo.GetComponent<NavState>(e).ProgressS:F1}");
            Assert.InRange(MathF.Abs(MathF.Abs(YawOf(repo, e)) - MathF.PI), 0f, 5f * MathF.PI / 180f);   // still facing west
            pool.Dispose();
            repo.Dispose();
        }

        // ── ⭐ CE-3195 (R-3003, docs/DESIGN_Weapon_Layers.md W-14b–e) — an AIMED person turns his body to the aim ─────────────

        /// <summary>A standing person facing EAST, aimed (his weapon brain's posture) at <paramref name="aimAt"/>.</summary>
        private static (EntityRepository Repo, Entity E) AimedStander(Vector3 aimAt)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.None });
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture
                { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = aimAt });
            return (repo, e);
        }

        private static float Off(EntityRepository repo, Entity e, float bearing)
            => MathF.Abs(CarKinem.Controllers.HumanGait.SignedAngle(
                new Vector2(MathF.Cos(YawOf(repo, e)), MathF.Sin(YawOf(repo, e))), new Vector2(MathF.Cos(bearing), MathF.Sin(bearing))));

        /// <summary>
        /// ⭐⭐ <c>CE-3195</c> (W-14c/e) — a STANDING soldier aimed at a point BEHIND him snaps round at the full turn rate until it is
        /// inside his twist (≈ 0.3 s for 105°), then the body follows smoothly: still well off after a further 0.3 s, within 10° after
        /// 3 s. He does not move. 🔴 Red-proof: before CE-3195 <c>HumanGait</c> turned a person only while he walked — he never turned.
        /// </summary>
        [Fact]
        public void CE3195_AStandingAimedPerson_SnapsInsideHisTwist_ThenAlignsSmoothly()
        {
            var (repo, e) = AimedStander(new Vector3(-20f, 0f, 1f));
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float inside = -1f;
            for (int i = 0; i < 60 && inside < 0f; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                if (Off(repo, e, MathF.PI) <= CarKinem.Controllers.HumanGait.MaxAimTwist + 0.01f) inside = (i + 1) / 60f;
            }
            Assert.InRange(inside, 0.2f, 0.4f);
            Run(repo, 0.3f);
            Assert.True(Off(repo, e, MathF.PI) > 0.5f, $"a smooth follow, not a snap: {Off(repo, e, MathF.PI) * 180f / MathF.PI:F0}° off after 0.3 s more");
            Run(repo, 3f);
            Assert.True(Off(repo, e, MathF.PI) < 10f * MathF.PI / 180f, $"aligned: {Off(repo, e, MathF.PI) * 180f / MathF.PI:F1}° off");
            Assert.True(new Vector2(repo.GetComponent<SimTransform>(e).Position.X, repo.GetComponent<SimTransform>(e).Position.Y).Length() < 0.01f);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-2528</c> (part 2) — a man who neither aims nor looks, sent to a spot 0.6 m BEHIND him (a step into cover), backs into it
        /// still facing east; sent 6 m behind him he turns round and walks, as before. 📐 uf-car-shootout: the 0.3 m step into cover swung a
        /// man 120–180° away from the enemy and back every 2 s. 🔴 Red-proof: the short-step rule off ⇒ he turns ~180° for the step.
        /// </summary>
        [Fact]
        public void CE2528_AShortStep_KeepsTheFacing_ALongMoveTurns()
        {
            static (EntityRepository, Entity) Walker(float behindM)
            {
                var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
                repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-behindM, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.1f });
                return (repo, e);
            }
            var (near, n) = Walker(0.6f);
            Run(near, 1.5f);
            Assert.True(Off(near, n, 0f) < 10f * MathF.PI / 180f, $"a step: still facing east, {Off(near, n, 0f) * 180f / MathF.PI:F0}° off");
            Assert.True(near.GetComponent<SimTransform>(n).Position.X < -0.3f, $"and he moved back: x {near.GetComponent<SimTransform>(n).Position.X:F2}");
            near.Dispose();
            var (far, f) = Walker(6f);
            Run(far, 1.5f);
            Assert.True(Off(far, f, MathF.PI) < 30f * MathF.PI / 180f, $"a walk: he turned round, {Off(far, f, MathF.PI) * 180f / MathF.PI:F0}° off west");
            far.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2163</c> — a soldier who stands and FIRES does not walk backwards. Every frame a fresh round leaves his muzzle 1 m in
        /// front of him at 800 m/s (as <c>FireProcessingSystem</c> spawns it: a collider, so the ballistics can carry it). After 3 s of
        /// fire he is where he stood. 🔴 Red-proof: with rounds in the collider hash (before CE-2163) the avoidance shell shoved him
        /// back on every shot — live, a man who only suppressed crept ~5 m a minute away from the enemy.
        /// </summary>
        [Fact]
        public void CE2163_AStandingSoldier_WhoFires_IsNotPushedBackByHisOwnRounds()
        {
            var (repo, e) = AimedStander(new Vector3(20f, 0f, 1f));   // aimed ahead (east), the way he faces
            repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
            repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.4f, CollisionLayer = 1 });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            Entity round = Entity.Null;
            for (int i = 0; i < 180; i++)
            {
                if (!round.IsNull) repo.DestroyEntity(round);
                round = repo.CreateEntity();
                repo.AddComponent(round, new SimTransform { Position = new Vector3(1f, 0f, 1.4f), Rotation = Quaternion.Identity });
                repo.AddComponent(round, new SimVelocity { Linear = new Vector3(800f, 0f, 0f) });
                repo.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = e });
                repo.AddComponent(round, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.05f, CollisionLayer = Fdp.Toolkit.Combat.CombatConstants.BulletCollisionLayer });
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
            }
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(new Vector2(at.X, at.Y).Length() < 0.01f, $"he moved {at.X:F2} m along his facing while firing");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3575</c> (R-3129) — a man WATCHING east (a look, no aim) sent 3 m BEHIND him backs there still facing east; sent 8 m he turns and walks;
        /// and hit or nearly missed a moment ago he turns and runs even for 3 m (for cover the quick way). 📐 pc-defend-house: a man watching north-east
        /// walked south, then swung back, > 120° each way. 🔴 Red-proof: the look-step rule off ⇒ he turns ~180° for the 3 m move.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-3575</c> (behaviors' bisect: pc-defend-house's window man) — "short" is the WALK: a point 3 m behind him that his PATH reaches by a
        /// 15 m detour (round a wall, up a stair) is walked facing the way, not backed. 📐 Measured: judged by the straight line, men backed up and
        /// down staircases (one stuck at z 3.6) and a window post was reached late. 🔴 Red-proof: the straight line again ⇒ he backs (faces his look).
        /// </summary>
        [Fact]
        public void CE3575_AShortHopReachedByALongWalk_IsWalked_NotBacked()
        {
            var pool = new TrajectoryPoolManager();
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            pool.RegisterTrajectoryWithKey(new[] { new Vector2(0f, 0f), new Vector2(0f, 6f), new Vector2(-3f, 6f), new Vector2(-3f, 0f) }, 41);   // 15 m round
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 41, FinalDestination = new Vector3(-3f, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.3f });
            repo.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            repo.AddComponent(e, new Fdp.Toolkit.Perception.Look.LookState { Target = new Vector3(30f, 0f, 0f), HasTarget = 1 });   // watching east
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 90; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.True(Off(repo, e, MathF.PI / 2f) < 30f * MathF.PI / 180f, $"he should walk his path north, facing it: {Off(repo, e, MathF.PI / 2f) * 180f / MathF.PI:F0}° off north");
            repo.Dispose(); pool.Dispose();
        }

        [Theory]
        [InlineData(3f, false, true)]    // a short move: he backs, facing his look
        [InlineData(8f, false, false)]   // a long move: he turns and walks
        [InlineData(3f, true, false)]    // under fire: he turns and runs
        public void CE3575_AManWatching_BacksAShortMoveFacingHisLook(float behindM, bool underFire, bool keepsFacing)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(-behindM, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.1f });
            repo.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            repo.AddComponent(e, new Fdp.Toolkit.Perception.Look.LookState { Target = new Vector3(30f, 0f, 0f), HasTarget = 1 });   // watching east
            if (underFire)
            {
                repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1.0f, TotalTime = 10.0 });
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.UnderFire>();
                repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.UnderFire { LastTime = (SimInstant)9.9 });
            }
            float worst = 0f;
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < 90; i++)   // 1.5 s, under way
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                worst = MathF.Max(worst, Off(repo, e, 0f));
            }
            float x = repo.GetComponent<SimTransform>(e).Position.X;
            Assert.True(x < -0.3f, $"he moved back: x {x:F2}");
            if (keepsFacing) Assert.True(worst < 15f * MathF.PI / 180f, $"he turned {worst * 180f / MathF.PI:F0}° off his look for a {behindM} m move");
            else Assert.True(Off(repo, e, MathF.PI) < 30f * MathF.PI / 180f, $"he should have turned round to go: {Off(repo, e, MathF.PI) * 180f / MathF.PI:F0}° off west");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3252</c> (LD-C, R-2049) — a STANDING man told to look 90° to his left turns his BODY to it with the aim's lag (W-14):
        /// a lasting look ends with him facing it. While he AIMS the other way, the aim wins and the look turns nothing.
        /// ✅ Red-proof: drop the <c>lookingPerson</c> branch ⇒ he never turns.
        /// </summary>
        [Fact]
        public void CE3252_AStandingPersonWithALook_TurnsHisBodyToIt_ButTheAimWins()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.None });
            repo.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            repo.AddComponent(e, new Fdp.Toolkit.Perception.Look.LookState { Target = new Vector3(0f, 20f, 0f), HasTarget = 1 });
            Run(repo, 4f);
            Assert.True(Off(repo, e, MathF.PI / 2f) < 10f * MathF.PI / 180f, $"faces the look: {Off(repo, e, MathF.PI / 2f) * 180f / MathF.PI:F1}° off");
            Assert.True(new Vector2(repo.GetComponent<SimTransform>(e).Position.X, repo.GetComponent<SimTransform>(e).Position.Y).Length() < 0.01f);

            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture
                { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(20f, 0f, 1f) });   // east
            Run(repo, 4f);
            Assert.True(Off(repo, e, 0f) < 10f * MathF.PI / 180f, $"the aim wins: {Off(repo, e, 0f) * 180f / MathF.PI:F1}° off east");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3568</c> (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-6) — the facing order of a man LYING by a <c>ProneLie</c>: the AIM wins; else the yaw he
        /// lies along (the muscle turned his lie along a wall) — ⛔ NOT the look, which would turn his body back through the wall; with no active lie the look applies again.
        /// ✅ Red-proof: the lie rung dropped ⇒ he turns to the look (north) instead of lying south.
        /// </summary>
        [Fact]
        public void CE3568_ProneLie_BeatsLook_NotAim()
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.None });
            repo.RegisterComponent<Fdp.Toolkit.Perception.Look.LookState>();
            repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.ProneLie>();
            repo.AddComponent(e, new Fdp.Toolkit.Perception.Look.LookState { Target = new Vector3(0f, 20f, 0f), HasTarget = 1 });   // the look: north
            repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.ProneLie { Active = 1, Yaw = new Angle(-MathF.PI / 2f) });   // the lie: south
            Run(repo, 4f);
            Assert.True(Off(repo, e, -MathF.PI / 2f) < 10f * MathF.PI / 180f, $"he lies along his lie, not the look: {Off(repo, e, -MathF.PI / 2f) * 180f / MathF.PI:F1}° off south");

            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture
                { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(20f, 0f, 1f) });   // east
            Run(repo, 4f);
            Assert.True(Off(repo, e, 0f) < 10f * MathF.PI / 180f, $"the aim wins over the lie: {Off(repo, e, 0f) * 180f / MathF.PI:F1}° off east");

            repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(e).Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.AtEase;
            repo.GetComponentRW<Hrot.MuscleCharacter.Animation.Components.ProneLie>(e).Active = 0;
            Run(repo, 4f);
            Assert.True(Off(repo, e, MathF.PI / 2f) < 10f * MathF.PI / 180f, "no active lie: the look turns him again");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3568</c> HOT PATH — the lie rung adds NO allocation to a steady frame: the pose writer stepping a man lying by an active <c>ProneLie</c> allocates exactly
        /// what it allocates for the same man with none (measured on this thread, after a warm-up) — and that is 0 bytes.
        /// </summary>
        [Fact]
        public void CE3568_ProneLieFacing_AllocatesNothingInASteadyFrame()
        {
            long Steady(bool withLie)
            {
                var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
                repo.SetComponent(e, new NavState { Mode = KinematicsMode.None });
                repo.RegisterComponent<Hrot.MuscleCharacter.Animation.Components.ProneLie>();
                if (withLie) repo.AddComponent(e, new Hrot.MuscleCharacter.Animation.Components.ProneLie { Active = 1, Yaw = new Angle(0f) });
                var spatial = new SpatialHashSystem();
                var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
                for (int i = 0; i < 240; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }   // warm: facing settled, caches built
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
                long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                repo.Dispose();
                return bytes;
            }
            long without = Steady(false), with = Steady(true);
            Assert.Equal(without, with);   // the rung costs nothing
            // and a steady frame allocates nothing — ⚠ except under the strict world guard (HROT_WORLD_GUARD=1), whose own per-frame bookkeeping allocates (measured 56 B / frame, with or without the lie)
            if (Environment.GetEnvironmentVariable("HROT_WORLD_GUARD") != "1") Assert.Equal(0L, with);
        }

        /// <summary>⭐ <c>CE-3255</c> (BR-2; DESIGN_Building_Clearing CB-6) — a STUNNED soldier on his path stands still until the stun ends,
        /// then walks on (path and progress kept). ✅ Red-proof: drop the stun line in <c>CarKinematicsSystem</c> ⇒ he walks while stunned.</summary>
        [Fact]
        public void CE3255_AStunnedSoldier_StandsStill_UntilTheStunEnds()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Fdp.Toolkit.Combat.EffectState>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.EffectState { StunnedUntil = (SimInstant)(Fdp.Toolkit.Combat.HitModel.Now(repo) + 1000.0) });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            void RunFor(float seconds) { for (int i = 0; i < (int)(seconds * 60); i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); } }

            var start = repo.GetComponent<SimTransform>(e).Position;
            RunFor(3f);
            Assert.True(Vector3.Distance(start, repo.GetComponent<SimTransform>(e).Position) < 0.05f, "stunned, he stood");

            repo.GetComponentRW<Fdp.Toolkit.Combat.EffectState>(e).StunnedUntil = (SimInstant)0.0;
            RunFor(3f);
            Assert.True(Vector3.Distance(start, repo.GetComponent<SimTransform>(e).Position) > 1f, "the stun over, he walks on");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-3195</c> (W-14c) — a BRIEF aim inside the twist barely turns him (a snap shot), and when the posture is no
        /// longer Aimed he stops turning.</summary>
        [Fact]
        public void CE3195_ABriefAimInsideTheTwist_BarelyTurnsHim()
        {
            float bearing = 60f * MathF.PI / 180f;
            var (repo, e) = AimedStander(new Vector3(20f * MathF.Cos(bearing), 20f * MathF.Sin(bearing), 1f));
            Run(repo, 0.3f);
            float turned = YawOf(repo, e);
            Assert.InRange(turned, 0.05f, 0.35f);   // ≈ 26 % of 60°
            repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(e).Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready;
            Run(repo, 1f);
            Assert.InRange(YawOf(repo, e), turned - 0.001f, turned + 0.001f);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3195</c> (W-14d) — a soldier WALKING his path EAST while aimed at a target WEST of him keeps his path, turns to face
        /// the target and BACK-PEDALS at <c>ManualMotion.BackAndStrafeFactor</c> of his speed; the aim lifted, he turns on the spot and
        /// walks on facing his way (R-247). 🔴 Red-proof: before CE-3195 he walked on facing east — firing behind his back.
        /// </summary>
        [Fact]
        public void CE3195_AnAimedPersonOnAPath_KeepsHisWay_FacesTheTarget_AndBackPedals()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 1.5f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.WeaponPosture>();
            repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.WeaponPosture
                { Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Aimed, Point = new Vector3(-50f, 0f, 1f) });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            void RunFor(float seconds) { for (int i = 0; i < (int)(seconds * 60); i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); } }

            RunFor(4f);
            var tf = repo.GetComponent<SimTransform>(e);
            Assert.True(tf.Position.X > 2f, $"kept his way east: {tf.Position}");
            Assert.True(Off(repo, e, MathF.PI) < 15f * MathF.PI / 180f, $"faces the target: {Off(repo, e, MathF.PI) * 180f / MathF.PI:F0}° off");
            float vx = repo.GetComponent<SimVelocity>(e).Linear.X;
            Assert.InRange(vx, 0.6f * 1.5f - 0.1f, 0.6f * 1.5f + 0.1f);   // back-pedalling at 60 %

            repo.GetComponentRW<Fdp.Toolkit.Combat.Components.WeaponPosture>(e).Kind = Fdp.Toolkit.Combat.Components.WeaponPostureKind.Ready;
            RunFor(2f);
            Assert.True(Off(repo, e, 0f) < 15f * MathF.PI / 180f, "the aim lifted, he faces his way again");
            Assert.InRange(repo.GetComponent<SimVelocity>(e).Linear.X, 1.4f, 1.6f);
            pool.Dispose();
            repo.Dispose();
        }
    
        // ── ⭐ CE-3029 (Navigation v2 §5.2b, R-3006) — a vehicle's corners are rounded for its turn radius ──

        /// <summary>The tt-nav-los Bradley (scenario VehicleParams): WheelBase 3.93, MaxSteer 0.8 (R = 3.8 m), a slow steer rate.</summary>
        private static VehicleParams Bradley() => new()
        {
            Class = VehicleClass.Tank, Length = 6.55f, Width = 3.6f, WheelBase = 3.93f, MaxSpeedFwd = 18f, MaxSpeedRev = 8f, MaxAccel = 3f,
            MaxDecel = 4f, MaxSteerAngle = (Fdp.Core.Angle)(0.8f), MaxSteerRate = 0.34906584f, MaxLatAccel = 6f, AvoidanceRadius = 5f,
            LookaheadTimeMin = 0.8f, LookaheadTimeMax = 2.5f, AccelGain = 1.8f,
        };

        /// <summary>
        /// Drives <paramref name="vehicle"/> along a 90° left corner planned the way Detour plans it — the vertex V = (60, 0) ON the eroded
        /// mesh corner, the building's corner <c>clearance</c> inside it along the bisector — and returns the closest the vehicle's centre
        /// came to the building corner. <paramref name="round"/> rounds the path with <see cref="Fdp.Toolkit.Navigation.CornerRounding"/>.
        /// </summary>
        private static (float Closest, Vector3 End) DriveCorner(VehicleParams vehicle, bool round, float speed, float clearance = 1.8f, float radius = 0f)
        {
            var planned = new[] { new Vector3(0f, 0f, 0f), new Vector3(60f, 0f, 0f), new Vector3(60f, 60f, 0f) };
            var points = new System.Collections.Generic.List<Vector3>(planned);
            if (round)
            {
                var outPts = new System.Collections.Generic.List<Vector3>();
                var outTrav = new System.Collections.Generic.List<byte>();
                Fdp.Toolkit.Navigation.CornerRounding.Round(planned, null,
                    radius > 0f ? radius : Fdp.Toolkit.Navigation.CornerRounding.TurnRadius(vehicle.WheelBase, vehicle.MaxSteerAngle), null, 0xFFFFFFFFu, outPts, outTrav);
                points = outPts;
            }
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: speed, startSpeed: 0f, vehicle: vehicle);
            pool.RegisterTrajectoryWithKey(points.ToArray(), 8);
            ref var nav = ref repo.GetComponentRW<NavState>(e);
            nav.TrajectoryId = 8; nav.FinalDestination = planned[^1];
            var corner = new Vector2(60f, 0f) + Vector2.Normalize(new Vector2(-1f, 1f)) * clearance;
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue;
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                closest = MathF.Min(closest, Vector2.Distance(new Vector2(p.X, p.Y), corner));
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            pool.Dispose();
            repo.Dispose();
            return (closest, end);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3029</c> (§5.2b C3 + C7) — the Bradley drives a 90° corner whose building sits 1.8 m inside the planned vertex.
        /// Rounded for its turn radius and followed with the chord-capped lookahead, it keeps (nearly) the clearance the plan had.
        /// 📐 Measured: today's sharp corner 1.22–1.44 m; rounded with the uncapped lookahead 0.47–0.68 m (WORSE — the lookahead
        /// starts the turn early and drives inside any arc); rounded + capped 1.65–1.81 m.
        /// </summary>
        [Theory]
        [InlineData(3f, 1.6f)]
        [InlineData(5f, 1.75f)]
        [InlineData(8f, 1.75f)]
        public void CE3029_ARoundedCorner_IsDrivenWithItsClearance(float speed, float atLeast)
        {
            var (closest, end) = DriveCorner(Bradley(), round: true, speed: speed);
            Assert.True(closest >= atLeast, $"at {speed} m/s the Bradley came {closest:F2} m from the building corner (planned 1.8)");
            Assert.True(end.Y > 55f && MathF.Abs(end.X - 60f) < 3f, $"it reached the end of the path ({end})");
        }

        /// <summary>⭐ C7 — the cap shortens the lookahead across a curve, never along a straight (CE-3115's two wheelbases stand).</summary>
        [Fact]
        public void CE3029_TheLookahead_ShrinksAcrossACurve_NotAlongAStraight()
        {
            using var pool = new TrajectoryPoolManager();
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0, 0, 0), new Vector3(100, 0, 0) }, 1);
            var outPts = new System.Collections.Generic.List<Vector3>(); var outTrav = new System.Collections.Generic.List<byte>();
            Fdp.Toolkit.Navigation.CornerRounding.Round(new[] { new Vector3(0, 0, 0), new Vector3(60, 0, 0), new Vector3(60, 60, 0) },
                null, 3.8f, null, 0xFFFFFFFFu, outPts, outTrav);
            pool.RegisterTrajectoryWithKey(outPts.ToArray(), 2);
            Assert.Equal(7.86f, CarKinematicsSystem.CapLookaheadByChord(pool, 1, 10f, 7.86f, 1.965f), 3);
            float onCurve = CarKinematicsSystem.CapLookaheadByChord(pool, 2, 56f, 7.86f, 1.965f);
            Assert.True(onCurve < 4f, $"across the corner the lookahead stays {onCurve:F2} m");
        }

        // ── CE-4598 (B-1; docs/DESIGN_Vehicle_Breaching.md §7 V-1, V-4, V-5, V-14, D-2, D-4) — the hull sees every wall ──

        /// <summary>A free wall (a garden wall, a fence) along y = 10 from x = −20 to 80: <paramref name="kind"/> "wall" or "fence".</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld GardenWall(float height, string kind = "wall", string material = "brick", float thickness = 0.3f)
            => Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"" + kind + "\",\"label\":\"garden\",\"height\":" +
                height.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"thickness\":" +
                thickness.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"material\":\"" + material + "\"}," +
                "\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[-20,10],[80,10]]}}]}");

        /// <summary>The northmost corner (y) and the highest Z an AI tank driven north at the free wall reaches in 15 s.</summary>
        private static (float NorthCorner, float TopZ) DriveAtTheWall(Fdp.Toolkit.Terrain.TerrainWorld world)
        {
            var (repo, e, pool) = HullWorld(new Vector2(30f, -15f), FacingNorth, new[] { new Vector3(30f, -15f, 0f), new Vector3(30f, 25f, 0f) },
                                            mode: KinematicsMode.Direct, recovery: false, world: world);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float north = float.MinValue, topZ = 0f;
            for (int i = 0; i < 15 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                north = MathF.Max(north, NorthCorner(repo, e));
                topZ = MathF.Max(topZ, repo.GetComponent<SimTransform>(e).Position.Z);
            }
            pool.Dispose();
            repo.Dispose();
            return (north, topZ);
        }

        /// <summary>The y of the hull's northmost corner.</summary>
        private static float NorthCorner(EntityRepository repo, Entity e)
        {
            var p = repo.GetComponent<VehicleParams>(e);
            var tf = repo.GetComponent<SimTransform>(e);
            var f = Vector3.Transform(Vector3.UnitX, tf.Rotation);
            var fwd = Vector2.Normalize(new Vector2(f.X, f.Y));
            var c = new Vector2(tf.Position.X, tf.Position.Y);
            float north = float.MinValue;
            foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
                north = MathF.Max(north, CarKinem.Controllers.HullClearance.Corner(c, fwd, a * p.Length * 0.5f, b * p.Width * 0.5f).Y);
            return north;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4598</c> (B-1, V-1, D-2) — an AI tank driven at a garden wall, a fence and a hedge-high wall is HELD at it: no corner ever
        /// past the wall. 📌 The user's observation: every hull drove through every garden wall — the guard's barrier was the blast meaning
        /// (a panel WITH a building), blind to free walls. 🔴 Red-proof: trace the guard with <c>TracePurpose.Fire</c> again ⇒ the tank drives
        /// through all three (the corner reaches y ≈ 28).
        /// </summary>
        [Theory]
        [InlineData(1.0f, "wall", "brick", 0.3f)]     // a brick garden wall
        [InlineData(1.6f, "fence", "fence-wood", 0.05f)]   // a fence
        [InlineData(1.5f, "wall", "brick", 0.6f)]     // hedge-high
        public void CE4598_AnAiHull_IsHeldAtAFreeWall_NeverThroughIt(float height, string kind, string material, float thickness)
        {
            var (north, _) = DriveAtTheWall(GardenWall(height, kind, material, thickness));
            Assert.True(north <= 10f - thickness / 2f + 0.05f, $"a corner reached y={north:F2} — through the {kind} at y=10");
            Assert.True(north >= 10f - thickness / 2f - 0.8f, $"stopped short: the nose reached only y={north:F2}");   // it drove up to it
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4598</c> (B-1, D-4) — a LOW garden wall (0.4 m, under the 0.5 m step a hull climbs) is MET, never climbed: the hull stays on
        /// the ground and never crosses it. 🔴 Red-proof: let <c>HullSurfaceZ</c> consider a panel's top ⇒ the tank stands on the wall
        /// (z 0.4) and drives on over it; drop the hull band (<c>QueryHull</c>'s top + band) ⇒ the 0.5 m probe line runs over the wall.
        /// </summary>
        [Fact]
        public void CE4598_ALowGardenWall_IsMet_NeverClimbed()
        {
            var (north, topZ) = DriveAtTheWall(GardenWall(0.4f));
            Assert.True(topZ < 0.05f, $"the hull climbed onto the wall: z={topZ:F2}");
            Assert.True(north <= 10f - 0.15f + 0.05f, $"a corner reached y={north:F2} — over the 0.4 m wall");
        }

        /// <summary>
        /// ⭐⭐ <c>R-4280</c> (R-5000 changed — <i>"vehicles should be able to cross the 10cm curb"</i>) — a tank drives over a 10 cm edging (a wall
        /// panel lower than <c>HullTrace.MinPanelHeightM</c>) and stays on the ground. 🔴 Red-proof: drop the kerb skip in <c>QueryFireCore</c> ⇒ held at y ≈ 10.
        /// </summary>
        [Fact]
        public void R4280_ATank_DrivesOverATenCentimetreKerb()
        {
            var (north, topZ) = DriveAtTheWall(GardenWall(0.1f, thickness: 0.15f));
            Assert.True(north > 14f, $"held at the kerb: the nose reached only y={north:F2}");
            Assert.True(topZ < 0.05f, $"the hull stood on the kerb: z={topZ:F2}");
        }

        /// <summary>
        /// ⭐⭐ <c>R-4280</c> — a possessed CAR drives over a 10 cm kerb; the same car is still held by a 1 m garden wall (the possessed-car rail below).
        /// 🔴 Red-proof: as above.
        /// </summary>
        [Theory]
        [InlineData(0.1f, true)]
        [InlineData(1.0f, false)]
        public void R4280_APossessedCar_CrossesAKerb_ButNotAGardenWall(float height, bool crosses)
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f });
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"edge\",\"height\":" + height.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                ",\"thickness\":0.15,\"material\":\"concrete\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[15,-20],[15,20]]}}]}"));
            float east = float.MinValue;
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var p = repo.GetComponent<VehicleParams>(e);
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                east = MathF.Max(east, repo.GetComponent<SimTransform>(e).Position.X + p.Length * 0.5f);
            }
            repo.Dispose();
            if (crosses) Assert.True(east > 20f, $"held at the {height} m kerb: nose x={east:F2}");
            else Assert.True(east <= 15f - 0.075f + 0.05f, $"through the {height} m wall: nose x={east:F2}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4598</c> (B-1, V-1, acceptance §7.5 item 11) — a POSSESSED wheeled vehicle at full throttle into a garden wall is held at it
        /// too (the operator's drive goes through the same guard). 📌 The user saw exactly this one drive through. 🔴 Red-proof: as above.
        /// </summary>
        [Fact]
        public void CE4598_APossessedCar_AtFullThrottle_IsHeldAtAGardenWall()
        {
            var (repo, e) = ManualWorld(VehicleClass.PersonalCar, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f });
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"garden\",\"height\":1.0,\"thickness\":0.3,\"material\":\"brick\"}," +
                "\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[15,-20],[15,20]]}}]}"));
            float east = float.MinValue;
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var p = repo.GetComponent<VehicleParams>(e);
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                east = MathF.Max(east, repo.GetComponent<SimTransform>(e).Position.X + p.Length * 0.5f);
            }
            Assert.True(east <= 15f - 0.15f + 0.05f, $"the nose reached x={east:F2} — through the wall at x=15");
            Assert.True(east >= 15f - 0.15f - 1.5f, $"never reached the wall: nose x={east:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4598</c> (B-1, V-5, acceptance §7.5 item 13) — a tank driven at a BUILDING wall straight through a Passage breach (its own
        /// bump, B-D4) is still held outside: a hull never enters a building. 🔴 Red-proof: trace the guard with <c>TracePurpose.Fire</c> ⇒ it
        /// drives in through the breach (the fire purpose skips breached crossings).
        /// </summary>
        [Fact]
        public void CE4598_ATankAtABuildingBreach_StaysOut()
        {
            var w = Fdp.Toolkit.Terrain.Tests.BreachFixtures.House();   // the brick house: south wall x 20..30 at y = 20
            int south = Fdp.Toolkit.Terrain.Tests.BreachFixtures.SouthWall(w);
            var (repo, e, pool) = HullWorld(new Vector2(25f, 5f), FacingNorth, new[] { new Vector3(25f, 5f, 0f), new Vector3(25f, 26f, 0f) },
                                            mode: KinematicsMode.Direct, recovery: false, world: w);
            repo.RegisterComponent<Fdp.Toolkit.Terrain.BuildingDamage>();
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
            Fdp.Toolkit.Terrain.Tests.BreachFixtures.Damage(repo, w, 0,
                new Fdp.Toolkit.Terrain.WallBreach(south, 0.5f, 9.5f, 0f, 3f, Fdp.Toolkit.Terrain.BreachKind.Passage));   // the whole wall open
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float north = float.MinValue;
            for (int i = 0; i < 15 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                north = MathF.Max(north, NorthCorner(repo, e));
            }
            Assert.True(north <= 20f - 0.15f + 0.05f, $"a corner reached y={north:F2} — inside the house through its breach");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4598</c> (B-1, V-4, V-14; acceptance §7.5 item 15) — the break gate: only a hull on the Manual branch, held by a LIVE Fps
        /// possession, outside a replay. A RELEASED hull keeps its <c>ManualDrive</c> (<c>Possession.LetGoOfManual</c>) and may not break; a
        /// rider holds his own body, not the hull; a replay re-decides nothing. 🔴 Red-proof: gate on <c>HasComponent&lt;ManualDrive&gt;</c>
        /// ⇒ the released row passes; drop the replay test ⇒ the replay row passes.
        /// </summary>
        [Fact]
        public void CE4598_TheBreakGate_IsALivePlayerDriving_OnTheManualBranch_NeverInAReplay()
        {
            var (repo, e) = ManualWorld(VehicleClass.Tank, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f });
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
            bool May() => CarKem_MayBreak(repo, e);

            Assert.False(May());                                                              // Manual, ManualDrive kept, nobody holds it (released)
            repo.AddComponent(e, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            Assert.True(May());                                                               // a player drives it
            repo.SetComponent(e, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Riding, Epoch = 2 });
            Assert.False(May());                                                              // a rider: not the hull's controls
            repo.SetComponent(e, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 3 });
            var nav = repo.GetComponent<NavState>(e); nav.Mode = KinematicsMode.Direct; repo.SetComponent(e, nav);
            Assert.False(May());                                                              // an autonomous move (the AI corner)
            nav.Mode = KinematicsMode.Manual; repo.SetComponent(e, nav);
            Fdp.Toolkit.Replay.ReplayState.Enter(repo);
            Assert.False(May());                                                              // a replay
            Fdp.Toolkit.Replay.ReplayState.Leave(repo);
            Assert.True(May());
            repo.RemoveComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(e);
            Assert.False(May());                                                              // released again
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4622</c> K-2 (Checkpoint RM-5, amends Breaching B-D1) — an AI hull (an autonomous move, nobody holds it) may break a barrier ONLY while it carries an ACTIVE
        /// <c>RamOrder</c>; switched off it may not; never in a replay. 🔴 Red-proof: drop the RamOrder test from <c>HullBreakGate.MayBreak</c> ⇒ the ramming row is false.
        /// </summary>
        [Fact]
        public void CE4622_K2_ARamOrder_OpensTheBreakGate_ToAnAiHull_NeverInAReplay()
        {
            var (repo, e) = ManualWorld(VehicleClass.Tank, null);
            var nav = repo.GetComponent<NavState>(e); nav.Mode = KinematicsMode.Direct; repo.SetComponent(e, nav);   // an autonomous move
            repo.RegisterComponent<RamOrder>();
            bool May() => CarKem_MayBreak(repo, e);
            Assert.False(May());                                                              // no order
            repo.AddComponent(e, new RamOrder { Active = 1, Crowd = 1 });
            Assert.True(May());                                                               // ramming
            Fdp.Toolkit.Replay.ReplayState.Enter(repo);
            Assert.False(May());                                                              // a replay
            Fdp.Toolkit.Replay.ReplayState.Leave(repo);
            repo.SetComponent(e, new RamOrder { Active = 0, Crowd = 1 });
            Assert.False(May());                                                              // the order switched off
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6014</c> (found by CE-4598 B-1) — avoidance never steers a hull INTO a wall: a tank driving its path east past a man 1 m off its
        /// line, a garden wall 0.2 m beyond its other side, keeps its path (the swerve that would hit the wall is dropped) and drives on — never held,
        /// no corner past the wall. 📌 RoadblockBlastScenarioTests' IFV swerved round a man down and through a wall; with B-1 it was held there for
        /// good. 🔴 Red-proof: drop the fallback to the path step ⇒ the tank stops at the wall (it never passes x = 60).
        /// </summary>
        [Fact]
        public void CE6014_AvoidanceNeverSteersAHullIntoAWall_TheTankKeepsItsPath()
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 5f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"garden\",\"height\":1.0,\"thickness\":0.3,\"material\":\"brick\"}," +
                "\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[-10,-2.1],[110,-2.1]]}}]}"));
            Stander(repo, new Vector3(25f, 1f, 0f));   // the man the tank swerves south for (CE3287_ADrivingVehicle_StillSteersRoundAMan)
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            var p = repo.GetComponent<VehicleParams>(e);
            float east = float.MinValue, south = float.MaxValue;
            for (int i = 0; i < 25 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e);
                east = MathF.Max(east, tf.Position.X);
                var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var fwd = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
                    south = MathF.Min(south, CarKinem.Controllers.HullClearance.Corner(new Vector2(tf.Position.X, tf.Position.Y), fwd, a * p.Length * 0.5f, b * p.Width * 0.5f).Y);
            }
            Assert.True(east > 60f, $"held at the wall: it reached only x={east:F1}");
            Assert.True(south >= -1.95f - 0.05f, $"a corner reached y={south:F2} — through the wall's face at -1.95");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6014</c> — a vehicle does not swerve for a man DOWN who lies clear of its hull's way (2.3 m off its line, the tank 3.5 m wide):
        /// it drives straight past; the same man STANDING there is still given way to, and a man down IN its way still makes it swerve.
        /// 📌 RoadblockBlastScenarioTests: the IFV swerved 7 m round a body at the gate's jamb into the wall. 🔴 Red-proof: drop the
        /// <c>InHullsWay</c> skip ⇒ the down row swerves like the standing one.
        /// </summary>
        [Theory]
        [InlineData(-2.3f, 0f, false)]    // down, clear of the hull: no swerve
        [InlineData(-2.3f, 100f, true)]   // the same man standing: give way (⭐ CE-13461: as far as he needs; 2.6 m off he needs nothing)
        [InlineData(0.5f, 0f, true)]      // down in its way: swerve round him
        public void CE6014_AVehicle_SwervesForAManDown_OnlyWhenHeLiesInItsWay(float manY, float health, bool swerves)
        {
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 5f, startSpeed: 5f, vehicle: VehiclePresets.GetPreset(VehicleClass.Tank));
            var man = Stander(repo, new Vector3(25f, manY, 0f));
            Hurt(repo, man, health);
            Hurt(repo, e, 100f);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float most = 0f;
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                most = MathF.Max(most, MathF.Abs(repo.GetComponent<SimTransform>(e).Position.Y));
            }
            if (swerves) Assert.True(most > 0.3f, $"it ran straight past the man (most {most:F2} m off the line)");
            else Assert.True(most < 0.1f, $"it swerved {most:F2} m for a man down clear of its way");
            pool.Dispose();
            repo.Dispose();
        }

        // ── CE-4600 (B-3; docs/DESIGN_Vehicle_Breaching.md §3.2, §6, §7.5, D-3, V-3, V-9) — a player's vehicle breaks weak barriers ──

        /// <summary>
        /// A possessed vehicle (Manual, held by a live Fps station) of <paramref name="cls"/> and <paramref name="massKg"/> at (0, 0) facing +X, a world with
        /// <paramref name="geojsonFeatures"/>, the breach and cue events registered. The TKB template carries the mass.
        /// </summary>
        private static (EntityRepository Repo, Entity E) Possessed(VehicleClass cls, float massKg, float throttle, string geojsonFeatures)
        {
            CarKinem.Controllers.ContactBreach.Reset();
            var (repo, e) = ManualWorld(cls, new Fdp.Toolkit.Navigation.ManualDrive { Forward = throttle });
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>();
            repo.AddComponent(e, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (Fdp.Core.StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9001 });
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("breaker", 9001);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.VehicleParametersDto { Mass = massKg });
            db.Register(t);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            repo.RegisterEvent<Fdp.Toolkit.Terrain.BuildingDamageEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Terrain.SolidCollapseEvent>();   // ⭐ CE-11116
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" + geojsonFeatures + "]}"));
            return (repo, e);
        }

        private const string BrickGardenWallAtX15 = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"garden\",\"height\":1.0,\"thickness\":0.3,\"material\":\"brick\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[15,-20],[15,20]]}}";

        /// <summary>Runs <paramref name="seconds"/>, collecting every breach and cue event; returns the farthest the nose reached (x) and the lowest speed after it first moved.</summary>
        private static (float Nose, List<Fdp.Toolkit.Terrain.BuildingDamageEvent> Breaches, List<Fdp.Toolkit.Terrain.ContactBreachEvent> Cues) DriveInto(EntityRepository repo, Entity e, float seconds)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var p = repo.GetComponent<VehicleParams>(e);
            float nose = float.MinValue;
            var breaches = new List<Fdp.Toolkit.Terrain.BuildingDamageEvent>(); var cues = new List<Fdp.Toolkit.Terrain.ContactBreachEvent>();
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                breaches.AddRange(repo.Bus.Read<Fdp.Toolkit.Terrain.BuildingDamageEvent>().ToArray());
                cues.AddRange(repo.Bus.Read<Fdp.Toolkit.Terrain.ContactBreachEvent>().ToArray());
                nose = MathF.Max(nose, repo.GetComponent<SimTransform>(e).Position.X + p.Length * 0.5f);
            }
            return (nose, breaches, cues);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4600</c> (acceptance §6 item 2, §7.5 item 12) — a possessed 60 t TANK at full throttle into a 1 m brick garden wall BREAKS it and drives on THROUGH:
        /// one breach on the wall, a Passage from its base to its top, at least the drive-through width (V-9), and the nose well past the wall; the break costs speed
        /// but never zeroes it. 🔴 Red-proof: return false from <c>ContactBreach.OnContact</c> ⇒ held at the wall, no breach.
        /// </summary>
        [Fact]
        public void CE4600_APossessedTank_BreaksAGardenWall_AndDrivesThrough()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, BrickGardenWallAtX15);
            var (nose, breaches, cues) = DriveInto(repo, e, 8f);
            var b = Assert.Single(breaches);
            Assert.Equal((byte)Fdp.Toolkit.Terrain.BreachKind.Passage, b.Kind);
            Assert.True(b.To - b.From >= 4.2f - 1e-3f, $"the cut is {b.To - b.From:F2} m — narrower than a vehicle drives through");
            Assert.Equal(0f, b.Bottom, 3); Assert.Equal(1f, b.Top, 3);
            Assert.True(nose > 15f + 3f, $"the tank stopped at the wall: nose x={nose:F2}");
            Assert.Contains(cues, c => c.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke);
            Assert.Equal(e, b.Shooter);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4600</c> (acceptance §6 item 2's slow half, item 3) — the same tank CREEPING (0.9 m/s, a light throttle — no ram, no push) stops at the wall and breaks
        /// nothing; a possessed CAR at full throttle stops too and is told the wall is TOO STRONG. 🔴 Red-proof: drop the minimum ram speed ⇒ the creeping tank breaks it.
        /// </summary>
        [Fact]
        public void CE4600_ACreepingTank_AndAPossessedCar_StopAtTheWall()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 0.06f, BrickGardenWallAtX15);
            var (nose, breaches, _) = DriveInto(repo, e, 12f);
            Assert.Empty(breaches);
            Assert.True(nose <= 15f - 0.15f + 0.05f, $"the creeping tank went through: nose x={nose:F2}");
            repo.Dispose();

            var (car, c) = Possessed(VehicleClass.PersonalCar, 1500f, 1f, BrickGardenWallAtX15);
            var (carNose, carBreaches, cues) = DriveInto(car, c, 8f);
            Assert.Empty(carBreaches);
            Assert.True(carNose <= 15f - 0.15f + 0.05f, $"the car went through: nose x={carNose:F2}");
            Assert.Single(cues, q => q.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong);   // once, not every tick of contact
            car.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4600</c> (D-3, V-8; acceptance §7.5 item 12) — a tank RESTING against the wall (0.1 m off its face) at full throttle never reaches a ram speed, but
        /// the PUSH breaks it: the push cue's bar first, then the break after the row's push seconds, then it drives through. 🔴 Red-proof: drop the push branch ⇒ held for good.
        /// </summary>
        [Fact]
        public void CE4600_ATankRestingAgainstAWall_BreaksItByPush()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, BrickGardenWallAtX15);
            var tf = repo.GetComponent<SimTransform>(e);
            float half = repo.GetComponent<VehicleParams>(e).Length * 0.5f;
            tf.Position = new Vector3(15f - 0.15f - 0.1f - half, 0f, 0f);
            repo.SetComponent(e, tf);
            var (nose, breaches, cues) = DriveInto(repo, e, 8f);
            Assert.Contains(cues, c => c.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Pushing);
            Assert.Single(breaches);
            Assert.True(nose > 15f + 2f, $"pushed but not through: nose x={nose:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4600</c> (B-D4, V-5; acceptance §6 item 4) — a possessed tank at speed into a BUILDING wall opens a door-sized Passage (1.2 m wide, 2.2 m high, from the
        /// floor) and is held OUTSIDE — it never enters; an IFV (25 t) is told the building is too strong. 🔴 Red-proof: treat a building panel like a small barrier
        /// ⇒ the tank drives into the house.
        /// </summary>
        [Fact]
        public void CE4600_ATankBumpsABuildingWallOpen_ButNeverEnters()
        {
            const string House = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[10,0],[10,10],[0,10]]," +
                "\"storeys\":[{\"height\":3,\"walls\":[{\"from\":[0,0],\"to\":[10,0],\"thickness\":0.3,\"material\":\"brick\"},{\"from\":[10,0],\"to\":[10,10],\"thickness\":0.3,\"material\":\"brick\"}," +
                "{\"from\":[10,10],\"to\":[0,10],\"thickness\":0.3,\"material\":\"brick\"},{\"from\":[0,10],\"to\":[0,0],\"thickness\":0.3,\"material\":\"brick\"}]}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[15,-5]}}";
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, House);
            var (nose, breaches, cues) = DriveInto(repo, e, 8f);
            var b = Assert.Single(breaches);
            Assert.Equal((byte)Fdp.Toolkit.Terrain.BreachKind.Passage, b.Kind);
            Assert.Equal(1.2f, b.To - b.From, 2);
            Assert.Equal(2.2f, b.Top - b.Bottom, 2);
            Assert.True(nose <= 15f - 0.15f + 0.05f, $"the tank entered the house: nose x={nose:F2}");
            Assert.Contains(cues, c => c.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Bumped);
            repo.Dispose();

            var (ifv, i) = Possessed(VehicleClass.Tank, 25000f, 1f, House);
            var (_, ifvBreaches, ifvCues) = DriveInto(ifv, i, 6f);
            Assert.Empty(ifvBreaches);
            Assert.Contains(ifvCues, c => c.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong);
            ifv.Dispose();
        }

        // ── ⭐⭐ CE-11116 (R-11025, P-5; docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md §4.2) — a hull through a SOLID building (a garage, a shed) ──

        private static string SolidAtX15(float length, float width) =>
            "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"shed\",\"height\":2.5,\"material\":\"concrete\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[15," + (-width / 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[" +
            (15 + length).ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + (-width / 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[" + (15 + length).ToString(System.Globalization.CultureInfo.InvariantCulture) + "," +
            (width / 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[15," + (width / 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + "],[15," + (-width / 2).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]]]}}";

        private static (float Nose, float Speed, List<Fdp.Toolkit.Terrain.SolidCollapseEvent> Collapsed, List<Fdp.Toolkit.Terrain.ContactBreachEvent> Cues) DriveIntoSolid(EntityRepository repo, Entity e, float seconds)
        {
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var p = repo.GetComponent<VehicleParams>(e);
            float nose = float.MinValue, speed = 0f;
            var collapsed = new List<Fdp.Toolkit.Terrain.SolidCollapseEvent>(); var cues = new List<Fdp.Toolkit.Terrain.ContactBreachEvent>();
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                collapsed.AddRange(repo.Bus.Read<Fdp.Toolkit.Terrain.SolidCollapseEvent>().ToArray());
                cues.AddRange(repo.Bus.Read<Fdp.Toolkit.Terrain.ContactBreachEvent>().ToArray());
                nose = MathF.Max(nose, repo.GetComponent<SimTransform>(e).Position.X + p.Length * 0.5f);
                speed = repo.GetComponent<VehicleState>(e).Speed;
            }
            return (nose, speed, collapsed, cues);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11116</c> (P-5) — a possessed 60 t TANK at speed into a 9 m² solid SHED collapses it (one <see cref="Fdp.Toolkit.Terrain.SolidCollapseEvent"/>, cause Ram, its key the shed's centre,
        /// the blast point the hull's) and drives on THROUGH it; a 25 t IFV (no <c>solids</c> row) and a possessed CAR are held and told it is too strong; and a 60 m² solid is beyond even the tank's
        /// <c>solidsMaxAreaM2</c> (40). 🔴 Red-proof: the row's <c>solids</c> flag ignored ⇒ the IFV collapses it too; the area limit ignored ⇒ the 60 m² solid collapses.
        /// </summary>
        [Fact]
        public void CE11116_ATankCollapsesAShed_AndDrivesThrough_AnIfvACarAndAHugeSolidAreHeld()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, SolidAtX15(3f, 3f));
            var (nose, speed, collapsed, cues) = DriveIntoSolid(repo, e, 8f);
            var c = Assert.Single(collapsed);
            Assert.Equal(1650, c.X);   // the box centre in cm: x = 16.5
            Assert.Equal(0, c.Y);
            Assert.Equal((byte)Fdp.Toolkit.Terrain.BreachCause.Ram, c.Cause);
            Assert.Equal(e, c.By);
            Assert.True(nose > 15f + 3f + 1f, $"the tank stopped at the shed: nose x={nose:F2}");
            Assert.True(speed > 0f, "a break costs speed, never all of it");
            Assert.Contains(cues, q => q.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke);
            repo.Dispose();

            var (ifv, i) = Possessed(VehicleClass.Tank, 25000f, 1f, SolidAtX15(3f, 3f));
            var (ifvNose, _, ifvCollapsed, ifvCues) = DriveIntoSolid(ifv, i, 6f);
            Assert.Empty(ifvCollapsed);
            Assert.True(ifvNose <= 15f + 0.1f, $"the IFV went into the shed: nose x={ifvNose:F2}");
            Assert.Contains(ifvCues, q => q.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong);
            ifv.Dispose();

            var (car, ci) = Possessed(VehicleClass.PersonalCar, 1500f, 1f, SolidAtX15(3f, 3f));
            var (_, _, carCollapsed, _) = DriveIntoSolid(car, ci, 6f);
            Assert.Empty(carCollapsed);
            car.Dispose();

            var (huge, hi) = Possessed(VehicleClass.Tank, 60000f, 1f, SolidAtX15(10f, 6f));
            var (hugeNose, _, hugeCollapsed, hugeCues) = DriveIntoSolid(huge, hi, 6f);
            Assert.Empty(hugeCollapsed);
            Assert.True(hugeNose <= 15f + 0.1f, $"the tank went into a 60 m2 solid: nose x={hugeNose:F2}");
            Assert.Contains(hugeCues, q => q.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong);
            huge.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11110</c> — a possessed tank driving EAST into a lone trunk 1.2 m off its centreline fells it (D-6), and the crown falls ALONG ITS TRAVEL (yaw ≈ 0),
        /// not from the hull to the trunk (≈ 22° here). 🔴 Red-proof: the yaw from the hull's centre to the trunk ⇒ ~0.38 rad.
        /// </summary>
        [Fact]
        public void CE11110_ATankFellsATrunk_ItsCrownFallsAlongTheTravel()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, "{\"type\":\"Feature\",\"properties\":{\"kind\":\"tree\",\"label\":\"oak\"},\"geometry\":{\"type\":\"Point\",\"coordinates\":[15,1.2]}}");
            repo.RegisterEvent<Fdp.Toolkit.Terrain.TreeFellEvent>();
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var felled = new List<Fdp.Toolkit.Terrain.TreeFellEvent>();
            for (int i = 0; i < 6 * 60 && felled.Count == 0; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); repo.Bus.SwapBuffers();
                felled.AddRange(repo.Bus.Read<Fdp.Toolkit.Terrain.TreeFellEvent>().ToArray());
            }
            var ev = Assert.Single(felled);
            Assert.Equal((1500, 120), (ev.X, ev.Y));
            Assert.Equal(e, ev.By);
            Assert.True(MathF.Abs(ev.FallYaw) < 10f * MathF.PI / 180f, $"the crown falls along the tank's travel (east): yaw {ev.FallYaw:F3}");
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-11116</c> — the contact table: the tank and the bulldozer rows collapse a solid up to 40 m² and keep 60 % of the speed; the IFV row and the wheeled rows do not.</summary>
        [Fact]
        public void CE11116_TheContactTable_GivesTheTankAndTheBulldozerTheSolidsRow()
        {
            var t = Fdp.Toolkit.Terrain.ContactBreachTable.Shared;
            var tank = t.For(tracked: true, 60000f)!;
            Assert.True(tank.Solids); Assert.Equal(40f, tank.SolidsMaxAreaM2); Assert.Equal(0.6f, tank.SpeedKept);
            var dozer = t.For(tracked: true, 40000f, false, new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = Fdp.Core.DisCodes.LandCategory.ArmoredUtilityVehicle, Subcategory = Fdp.Core.DisCodes.Engineer.BulldozerSub })!;
            Assert.Equal("bulldozer", dozer.Name); Assert.True(dozer.Solids); Assert.Equal(40f, dozer.SolidsMaxAreaM2);
            Assert.False(t.For(tracked: true, 25000f)!.Solids); Assert.Equal(40f, t.For(tracked: true, 25000f)!.SolidsMaxAreaM2);   // the IFV would fit by area: the FLAG is what holds it
            Assert.Null(t.For(tracked: false, 12000f));
        }

        private const string HouseAtX15 = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[10,0],[10,10],[0,10]]," +
            "\"storeys\":[{\"height\":3,\"walls\":[{\"from\":[0,0],\"to\":[10,0],\"thickness\":0.3,\"material\":\"brick\"},{\"from\":[10,0],\"to\":[10,10],\"thickness\":0.3,\"material\":\"brick\"}," +
            "{\"from\":[10,10],\"to\":[0,10],\"thickness\":0.3,\"material\":\"brick\"},{\"from\":[0,10],\"to\":[0,0],\"thickness\":0.3,\"material\":\"brick\"}]}]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[15,-5]}}";

        /// <summary>The world y where a breach's middle lies on its panel.</summary>
        private static float BreachMiddleY(EntityRepository repo, in Fdp.Toolkit.Terrain.BuildingDamageEvent b)
        {
            var p = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!.Panels[b.Panel];
            var dir = Vector2.Normalize(p.B - p.A);
            return (p.A + dir * ((b.From + b.To) * 0.5f)).Y;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4629</c> ① — a possessed BULLDOZER (its own row, DIS 1.1.*.3.22 — SISO D9R, R-1067 — a blade) at speed into a BUILDING wall opens a BLADE-WIDE passage (its 4.3 m blade +
        /// the cut margin each side) of the wall's FULL height (3 m), centred on the hull — and is still held outside (B-D4, R-3025). A TANK's bump stays door-sized
        /// (1.2 × 2.2 m) but is centred on the hull too (it used to sit on the contact corner). 🔴 Red-proof: drop the <c>blade</c> branch in <c>ContactBreach.OnContact</c>
        /// ⇒ the dozer opens 1.2 × 2.2 m; centre on <c>hit.At</c> again ⇒ the tank's hole sits ~1.6 m off the hull's centreline.
        /// </summary>
        [Fact]
        public void CE4629_ABulldozerBumpsABuildingWall_BladeWideFullHeightCentred_AndATanksBumpIsCentredToo()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 49000f, 1f, HouseAtX15);
            ref var vp = ref repo.GetComponentRW<VehicleParams>(e); vp.Width = 4.3f; vp.Length = 8f;
            repo.SetDisType(e, new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = Fdp.Core.DisCodes.LandCategory.ArmoredUtilityVehicle, Subcategory = Fdp.Core.DisCodes.Engineer.BulldozerSub });
            var (nose, breaches, _) = DriveInto(repo, e, 8f);
            Assert.NotEmpty(breaches);
            float wide = 0f; foreach (var b in breaches) { wide += b.To - b.From; Assert.Equal(3f, b.Top - b.Bottom, 2); }
            Assert.True(wide >= 4.3f + 1f - 0.01f, $"the dozer's hole is {wide:F2} m wide — not the blade's");
            Assert.Equal(0f, BreachMiddleY(repo, breaches[0]), 1);
            Assert.True(nose <= 15f - 0.15f + 0.05f, $"the dozer entered the house: nose x={nose:F2}");
            repo.Dispose();

            var (tank, t) = Possessed(VehicleClass.Tank, 60000f, 1f, HouseAtX15);
            ref var tp = ref tank.GetComponentRW<VehicleParams>(t); tp.Width = 3.6f;
            var (_, tb, _) = DriveInto(tank, t, 8f);
            var one = Assert.Single(tb);
            Assert.Equal(1.2f, one.To - one.From, 2);
            Assert.Equal(0f, BreachMiddleY(tank, one), 1);
            tank.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11054</c> — every contact breach carries its CAUSE, measured through the real contact rule: a tank at speed into a free garden wall is a RAM; the same tank RESTING against it and broken by the
        /// held full-throttle push is a PUSH; a tank's bump on a BUILDING wall is a RAM (a building is only ever rammed or bladed, D-3); a bulldozer's blade on a building is a BLADE. Each event names the hull
        /// as its shooter (the record turns it into the network id).
        /// 🔴 Red-proof: drop the <c>cause</c> argument of <c>ContactBreach.Event</c> ⇒ every row Unknown; classify the held push by <c>breaks</c> after the push branch ⇒ the push row says Ram; pass Ram to the
        /// blade cut ⇒ the dozer row says Ram.
        /// </summary>
        [Fact]
        public void CE11054_EveryContactBreach_CarriesItsCause_RamPushAndBlade()
        {
            static void All(List<Fdp.Toolkit.Terrain.BuildingDamageEvent> breaches, Entity e, Fdp.Toolkit.Terrain.BreachCause cause)
            {
                Assert.NotEmpty(breaches);
                Assert.All(breaches, b => { Assert.Equal((byte)cause, b.Cause); Assert.Equal(e, b.Shooter); Assert.Equal(0f, b.ExplosiveKg); });
            }

            var (rammer, r) = Possessed(VehicleClass.Tank, 60000f, 1f, BrickGardenWallAtX15);   // at speed into a free wall
            All(DriveInto(rammer, r, 8f).Breaches, r, Fdp.Toolkit.Terrain.BreachCause.Ram);
            rammer.Dispose();

            var (pusher, p) = Possessed(VehicleClass.Tank, 60000f, 1f, BrickGardenWallAtX15);   // resting against it: only the held push breaks it
            var tf = pusher.GetComponent<SimTransform>(p);
            tf.Position = new Vector3(15f - 0.15f - 0.1f - pusher.GetComponent<VehicleParams>(p).Length * 0.5f, 0f, 0f);
            pusher.SetComponent(p, tf);
            All(DriveInto(pusher, p, 8f).Breaches, p, Fdp.Toolkit.Terrain.BreachCause.Push);
            pusher.Dispose();

            var (tank, t) = Possessed(VehicleClass.Tank, 60000f, 1f, HouseAtX15);   // a building's bump
            All(DriveInto(tank, t, 8f).Breaches, t, Fdp.Toolkit.Terrain.BreachCause.Ram);
            tank.Dispose();

            var (dozer, d) = Possessed(VehicleClass.Tank, 49000f, 1f, HouseAtX15);   // a bulldozer's blade on a building
            ref var vp = ref dozer.GetComponentRW<VehicleParams>(d); vp.Width = 4.3f; vp.Length = 8f;
            dozer.SetDisType(d, new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = Fdp.Core.DisCodes.LandCategory.ArmoredUtilityVehicle, Subcategory = Fdp.Core.DisCodes.Engineer.BulldozerSub });
            All(DriveInto(dozer, d, 8f).Breaches, d, Fdp.Toolkit.Terrain.BreachCause.Blade);
            dozer.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-4629</c> (R-2084) — a bulldozer HELD at a building wall after its bump runs the contact rule every frame (its row matched by DIS type): steady frames
        /// allocate 0 B — possessed or not, dozer row or tank row. 📐 It caught a pre-existing 40 B a frame: <c>ContactBreachTable.For</c>'s foreach over the <c>IReadOnlyList</c> interface (CE-4600). 🔴 Red-proof: that foreach again ⇒ 2400 B over 60 frames.
        /// </summary>
        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void CE4629_ABulldozerHeldAtAWall_AllocatesNothing_PerSteadyFrame(bool dozer, bool possessed)
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 49000f, 1f, HouseAtX15);
            ref var vp = ref repo.GetComponentRW<VehicleParams>(e); vp.Width = 4.3f; vp.Length = 8f;
            if (dozer) repo.SetDisType(e, new Fdp.Core.DISEntityType { Kind = 1, Domain = 1, Country = 225, Category = Fdp.Core.DisCodes.LandCategory.ArmoredUtilityVehicle, Subcategory = Fdp.Core.DisCodes.Engineer.BulldozerSub });
            if (!possessed) repo.RemoveComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(e);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < 8 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); repo.Bus.SwapBuffers(); }   // bumped, held, the grace run out
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 60; i++) kin.Execute(repo, 1f / 60f);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X + 4f <= 15f - 0.15f + 0.05f, "held at the wall");
            Assert.Equal(0L, bytes);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3452</c> (P1, the bug queue; 📌 live <c>ua-moto-parked-bomb</c>) — a vehicle whose path STARTS with a short join segment pointing away from
        /// its heading (here 2 m back and south onto the lane, then 80 m east along it) drives on along the lane and its progress follows it: it never turns
        /// back to the path's start, and the no-progress watchdog has nothing to see. 🔴 Red-proof: drop the <c>PathProgress.OnPathAhead</c> line ⇒ progress
        /// stays ~0 while it drives east, and it loops back west.
        /// </summary>
        [Theory]
        [InlineData(VehicleClass.Truck)]
        [InlineData(VehicleClass.PersonalCar)]
        public void CE3452_APathStartingAtAnAngle_IsFollowedAlongTheLane_NeverBackToItsStart(VehicleClass cls)
        {
            var (repo, e, pool) = TrajectoryWorld(10f, startSpeed: 0f, vehicle: VehiclePresets.GetPreset(cls));
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(-1.5f, -1f, 0f), new Vector3(0f, -1.5f, 0f), new Vector3(80f, -1.5f, 0f) }, 13);
            var nav = repo.GetComponent<NavState>(e);
            nav.TrajectoryId = 13; nav.FinalDestination = new Vector3(80f, -1.5f, 0f); nav.ArrivalRadius = 3f;
            repo.SetComponent(e, nav);
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(pool);
            float farthest = 0f, turnedBack = 0f;
            for (int i = 0; i < 12 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                float x = repo.GetComponent<SimTransform>(e).Position.X;
                farthest = MathF.Max(farthest, x);
                turnedBack = MathF.Max(turnedBack, farthest - x);
            }
            var end = repo.GetComponent<NavState>(e);
            Assert.True(turnedBack < 3f, $"{cls}: it turned back {turnedBack:F1} m toward the path's start");
            Assert.True(end.ProgressS > 50f && farthest > 50f, $"{cls}: progress {end.ProgressS:F1} at x {farthest:F1}");
            pool.Dispose();
            repo.Dispose();
        }

        /// <summary>A cow (Quadruped) at (0, 0) facing +X, driven forward (a running animal), its <see cref="Fdp.Toolkit.Animals.AnimalState"/> in
        /// <paramref name="mode"/> at <paramref name="band"/>, its species breaking fences when <paramref name="breaks"/>.</summary>
        private static (EntityRepository Repo, Entity E) RunningAnimal(bool breaks, Fdp.Toolkit.Animals.AnimalMode mode, byte band, string geojsonFeatures, bool jumps = false)
        {
            CarKinem.Controllers.ContactBreach.Reset();
            var (repo, e) = ManualWorld(VehicleClass.Quadruped, new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f });
            repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            repo.AddComponent(e, new Fdp.Toolkit.Animals.AnimalState { Mode = mode, FearBand = band });   // ⭐ CE-4628 — the species is the TKB type's; the band stays (§10b)
            repo.RegisterComponent<Fdp.Toolkit.Creatures.Fear>();
            repo.AddComponent(e, new Fdp.Toolkit.Creatures.Fear { Value = band >= 3 ? 0.9f : 0f });
            repo.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)700 });
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("Cattle", 700);
            t.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.AnimalTemperamentDto { Species = 0, Breaks = breaks, Jumps = jumps, FleeSpeed = 9f });
            db.Register(t);
            repo.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            repo.RegisterEvent<Fdp.Toolkit.Terrain.BuildingDamageEvent>();
            repo.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":[" + geojsonFeatures + "]}"));
            return (repo, e);
        }

        private static string FenceAtX15(string material, float thickness, float height)
            => "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"f\",\"height\":" + height.ToString(System.Globalization.CultureInfo.InvariantCulture) +
               ",\"thickness\":" + thickness.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"material\":\"" + material + "\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[15,-20],[15,20]]}}";

        /// <summary>
        /// ⭐⭐ <c>CE-4623</c> AB-7 (Animals AR-5) — the PANIC BREACH: a panicked cow (a species that breaks fences, fleeing in panic) running into a wire
        /// fence or a wooden one BREAKS it through the ONE contact rule (its "panicked-animal" row) and runs on through — a breach and a Broke cue (the break
        /// sound); a brick garden wall or a hedge holds it; a CALM cow, or a panicked SHEEP (it does not break fences), is held at the wire.
        /// 🔴 Red-proof: the animal arm dropped from the guard's gate ⇒ the panicked cow is held at the wire.
        /// </summary>
        [Theory]
        [InlineData("fence-chainlink", 0.01f, 1.5f, true, Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, true)]
        [InlineData("fence-wood", 0.05f, 1.2f, true, Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, true)]
        [InlineData("brick", 0.3f, 1.0f, true, Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, false)]
        [InlineData("hedge", 0.6f, 1.5f, true, Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, false)]
        [InlineData("fence-chainlink", 0.01f, 1.5f, true, Fdp.Toolkit.Animals.AnimalMode.Calm, (byte)0, false)]
        [InlineData("fence-chainlink", 0.01f, 1.5f, false, Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, false)]
        public void CE4623_APanickedHerd_BreaksASmallFence_NeverAWall(string material, float thickness, float height, bool species, Fdp.Toolkit.Animals.AnimalMode mode, byte band, bool breaks)
        {
            var (repo, e) = RunningAnimal(species, mode, band, FenceAtX15(material, thickness, height));
            var (nose, breaches, cues) = DriveInto(repo, e, 8f);
            Assert.Equal(breaks, breaches.Count > 0);
            if (breaks)
            {
                Assert.True(nose > 15f + 3f, $"it ran on through: nose x={nose:F2}");
                Assert.Contains(cues, c => c.Kind == (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke);
            }
            else Assert.True(nose <= 15f - thickness * 0.5f + 0.05f, $"held with its whole body short of the barrier (CE-1958): nose x={nose:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4623</c> AB-6 — a JUMPING animal (a horse: its temperament Jumps) walking into a FREE fence up to <c>JumpLinks.MaxHeightM</c> (1.2 m) CLEARS it — no hold,
        /// no breach; a cow (Jumps false) is held at the same fence; a horse is held by a wall above 1.2 m and by a building's wall.
        /// 🔴 Red-proof: drop the AB-6 jump arm from the barrier gate (CarKinematicsSystem) ⇒ the horse is held at the 1 m fence.
        /// </summary>
        [Theory]
        [InlineData("fence-wood", 0.05f, 1.0f, true, true)]
        [InlineData("fence-wood", 0.05f, 1.2f, true, true)]
        [InlineData("fence-wood", 0.05f, 1.0f, false, false)]
        [InlineData("brick", 0.3f, 2.0f, true, false)]
        public void CE4623_AJumpingHorse_ClearsALowFence_ACowIsHeld_AHighWallHoldsBoth(string material, float thickness, float height, bool jumps, bool clears)
        {
            var (repo, e) = RunningAnimal(false, Fdp.Toolkit.Animals.AnimalMode.Calm, 0, FenceAtX15(material, thickness, height), jumps);
            var (nose, breaches, _) = DriveInto(repo, e, 8f);
            Assert.Empty(breaches);   // it cleared the fence, it did not break it
            if (clears) Assert.True(nose > 15f + 3f, $"it cleared the fence: nose x={nose:F2}");
            else Assert.True(nose <= 15f - thickness * 0.5f + 0.05f, $"held with its whole body short of the barrier (CE-1958): nose x={nose:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4623</c> AB-10 (AR-5) — the STAMPEDE: an AI-driven cow whose planned flight goes NORTH (round the fence, as the navmesh plans it),
        /// frightened from the WEST, in panic, runs STRAIGHT east away from the fright — into the wooden fence at x = 15, breaking it and running on;
        /// the same cow calm follows its path north and never comes near the fence. 🔴 Red-proof: no stampede arm in the autonomous drive ⇒ the
        /// panicked cow follows its path north, no breach.
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Animals.AnimalMode.Flee, (byte)3, true)]
        [InlineData(Fdp.Toolkit.Animals.AnimalMode.Calm, (byte)0, false)]
        public void CE4623_APanickedAiCow_StampedesStraightAway_ThroughTheFence_ACalmOneFollowsItsPath(Fdp.Toolkit.Animals.AnimalMode mode, byte band, bool stampedes)
        {
            var (repo, e) = RunningAnimal(true, mode, band, FenceAtX15("fence-wood", 0.05f, 1.2f));
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(0f, 40f, 0f), TargetSpeed = 3f, ArrivalRadius = 3f });
            repo.GetComponentRW<Fdp.Toolkit.Creatures.Fear>(e) = new Fdp.Toolkit.Creatures.Fear { Value = band >= 3 ? 0.9f : 0f, FrightFrom = new Vector3(-20f, 0f, 0f), HasFrightFrom = 1 };
            var (nose, breaches, _) = DriveInto(repo, e, 8f);
            var at = repo.GetComponent<SimTransform>(e).Position;
            if (stampedes)
            {
                Assert.NotEmpty(breaches);
                Assert.True(nose > 15f + 3f, $"it ran east through the fence: nose x={nose:F2}");
            }
            else
            {
                Assert.Empty(breaches);
                Assert.True(nose < 5f && at.Y > 20f, $"it followed its path north: at ({at.X:F1}, {at.Y:F1})");
            }
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1958</c> (the user, from the editor: "pigs stuck in the fence — half the body each side, never gets out") — an AI animal standing nose to a
        /// brick pen wall with its way on BEHIND it turns on the spot and walks there, and at no frame does any corner of its body cross the wall's face.
        /// 🔴 Red-proofs: no turn on the spot (CarKinematicsSystem's held branch) ⇒ held facing the wall for good, never arrives; the centre-only trace
        /// (HasHull for the corners) ⇒ walked at the wall it stands 1.1 m through.
        /// </summary>
        [Fact]
        public void CE1958_AnAnimalNoseToAWall_TurnsOnTheSpot_AndWalksAway_NeverPartlyThroughIt()
        {
            var (repo, e) = RunningAnimal(false, Fdp.Toolkit.Animals.AnimalMode.Calm, 0, FenceAtX15("brick", 0.25f, 1.0f));
            repo.RemoveComponent<Fdp.Toolkit.Navigation.ManualDrive>(e);
            var p = repo.GetComponent<VehicleParams>(e);
            float face = 15f - 0.125f;
            var tf = repo.GetComponent<SimTransform>(e);
            tf.Position = new Vector3(face - p.Length * 0.5f - 0.05f, 0f, 0f);   // its nose 5 cm off the wall, facing it
            repo.SetComponent(e, tf);
            // first it is sent THROUGH the wall: it walks up to it and stops with its whole body short of the face
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(30f, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 1f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float deepest = float.MinValue;
            void Frame()
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                var t = repo.GetComponent<SimTransform>(e);
                var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
                var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
                    deepest = MathF.Max(deepest, CarKinem.Controllers.HullClearance.Corner(new Vector2(t.Position.X, t.Position.Y), f, a * p.Length * 0.5f, b * p.Width * 0.5f).X);
            }
            for (int i = 0; i < 3 * 60; i++) Frame();
            Assert.True(deepest <= face + 0.02f, $"a corner reached x={deepest:F2} (the wall's face at {face:F3})");
            // then its way on is BEHIND it: it turns on the spot and walks there
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(0f, 0f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 1f });
            for (int i = 0; i < 20 * 60; i++) Frame();
            var at = repo.GetComponent<SimTransform>(e).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), Vector2.Zero) < 3f, $"it turned and walked away: at ({at.X:F1}, {at.Y:F1})");
            Assert.True(deepest <= face + 0.02f, $"a corner reached x={deepest:F2} while it turned (the wall's face at {face:F3})");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3471</c> (a pig walked through its pen's brick wall, farm-under-fire) — a point that starts EXACTLY ON a wall's face, or inside it, may move
        /// out but never deeper: on farm-under-fire's 0.25 m brick wall (y = 10 here, its face 9.875), a step north from the face is held, a step from just inside
        /// back south is free, a step along the face is free. 📐 The cause: a mover held at a wall restarts from rest, its steps shrink, and a float32 coordinate
        /// lands EXACTLY on the face; the guard then read the T = 0 crossing as "already inside" and let it through. 🔴 Red-proof: <c>Deepens</c> returning false ⇒
        /// the step north from the face passes ⇒ red.
        /// </summary>
        [Fact]
        public void CE3471_APointOnAWallsFace_MayLeaveIt_NeverGoDeeper()
        {
            var q = new Fdp.Toolkit.Terrain.TerrainWorldQuery(GardenWall(1.0f, thickness: 0.25f));
            const float face = 9.875f;
            bool Blocked(Vector2 from, Vector2 to) => CarKinem.Controllers.HullClearance.StepBarrier(q, from, Vector2.UnitY, 0f, to, Vector2.UnitY, 0f, 0f, 0f, out _);
            Assert.True(Blocked(new Vector2(30f, face), new Vector2(30f, face + 0.0035f)), "a step north from ON the face went into the wall");
            Assert.True(Blocked(new Vector2(30f, face), new Vector2(30.003f, face + 0.0018f)), "an oblique step from ON the face went into the wall");
            Assert.True(Blocked(new Vector2(30f, 9.95f), new Vector2(30f, 10.05f)), "a point inside walked on toward the far side");
            Assert.False(Blocked(new Vector2(30f, 9.9f), new Vector2(30f, 9.8f)), "a point just inside could not step back out");
            Assert.False(Blocked(new Vector2(30f, face - 0.001f), new Vector2(31f, face - 0.001f)), "a step along the face was held");
            Assert.True(Blocked(new Vector2(30f, face - 0.005f), new Vector2(30f, face + 0.0035f)), "a step from 5 mm short into the wall passed");   // the old rule still holds
        }

        /// <summary>
        /// ⭐ <c>CE-3471</c> — the same in the kinematics, the long way: an AI pig sent THROUGH a 0.25 m brick wall pushes at it for 60 s (held, restarting from rest
        /// every frame, as farm-under-fire's pig did) and at no frame does its centre or any corner of its body pass the wall's face. ⚠ A GUARD, not a
        /// reproduction: measured green with the CE-3471 fix off too (this approach never lands a point exactly on the face) — the face rail above is the red-proof.
        /// </summary>
        [Fact]
        public void CE3471_APigPushingAtABrickWallForAMinute_NeverPassesItsFace()
        {
            var (repo, e) = RunningAnimal(false, Fdp.Toolkit.Animals.AnimalMode.Calm, 0, FenceAtX15("brick", 0.25f, 1.0f));
            repo.RemoveComponent<Fdp.Toolkit.Navigation.ManualDrive>(e);
            var p = repo.GetComponent<VehicleParams>(e);
            float face = 15f - 0.125f;
            var tf = repo.GetComponent<SimTransform>(e);
            tf.Position = new Vector3(face - p.Length * 0.5f - 0.3f, 3f, 0f);
            tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 0.5f);   // oblique, as the pig's path met its wall
            repo.SetComponent(e, tf);
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(40f, 20f, 0f), TargetSpeed = 0.6f, ArrivalRadius = 1f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float deepest = float.MinValue;
            for (int i = 0; i < 60 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                var t = repo.GetComponent<SimTransform>(e);
                var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
                var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                deepest = MathF.Max(deepest, t.Position.X);
                foreach (var (a, b) in new[] { (1f, 1f), (1f, -1f), (-1f, 1f), (-1f, -1f) })
                    deepest = MathF.Max(deepest, CarKinem.Controllers.HullClearance.Corner(new Vector2(t.Position.X, t.Position.Y), f, a * p.Length * 0.5f, b * p.Width * 0.5f).X);
            }
            Assert.True(deepest <= face + 0.02f, $"a point of the pig reached x={deepest:F3} (the wall's face at {face:F3})");
            repo.Dispose();
        }

        /// <summary>⭐ <c>CE-4623</c> AB-7 — the animal row is for a panicked animal ONLY: a possessed CAR at full throttle into the same wire fence a
        /// panicked cow breaks still breaks nothing (wheeled vehicles break nothing, B-3). 🔴 Red-proof: let any vehicle take an animal row ⇒ red.</summary>
        [Fact]
        public void CE4623_APossessedCar_StillBreaksNoWireFence()
        {
            var (repo, e) = Possessed(VehicleClass.PersonalCar, 1500f, 1f, FenceAtX15("fence-chainlink", 0.01f, 1.5f));
            var (_, breaches, _) = DriveInto(repo, e, 8f);
            Assert.Empty(breaches);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-4600</c> (B-D3) — an IFV (25 t) breaks a hedge and a wooden fence but a brick garden wall is too strong for it (strength = resistance × thickness × height).
        /// </summary>
        [Theory]
        [InlineData("hedge", 0.6f, 1.5f, true)]
        [InlineData("fence-wood", 0.05f, 1.6f, true)]
        [InlineData("brick", 0.3f, 1.0f, false)]
        public void CE4600_AnIfv_BreaksHedgesAndFences_NotABrickWall(string material, float thickness, float height, bool breaks)
        {
            string wall = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"w\",\"height\":" + height.ToString(System.Globalization.CultureInfo.InvariantCulture) +
                ",\"thickness\":" + thickness.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"material\":\"" + material + "\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[15,-20],[15,20]]}}";
            var (repo, e) = Possessed(VehicleClass.Tank, 25000f, 1f, wall);
            var (_, breaches, _) = DriveInto(repo, e, 8f);
            Assert.Equal(breaks, breaches.Count > 0);
            repo.Dispose();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4600</c> (B-D3; acceptance §6 item 3) — a possessed IFV (25 t) into a SANDBAG wall (a static obstacle, baked into the terrain as its box) crushes it:
        /// ONE damage of the obstacle's whole Health through the ONE obstacle-damage path (its owner removes it), and the IFV drives on over the ground — not onto the
        /// bags' top. 🔴 Red-proof: name no obstacle in <c>ContactBreach.Identify</c> ⇒ held, no damage.
        /// </summary>
        [Fact]
        public void CE4600_AnIfv_CrushesASandbagWall_ThroughTheObstacleDamagePath()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 25000f, 1f, "");
            repo.RegisterComponent<Fdp.Toolkit.Terrain.StaticObstacle>();
            repo.RegisterComponent<Fdp.Toolkit.Terrain.ObstacleShape>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            var bags = repo.CreateEntity();
            var shape = new Fdp.Toolkit.Terrain.ObstacleShape { Length = 8f, Width = 1f, Height = 1f };
            repo.AddComponent(bags, new SimTransform { Position = new Vector3(15f, 0f, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
            repo.AddComponent(bags, new Fdp.Toolkit.Terrain.StaticObstacle { Material = new FixedString32("sandbags") });
            repo.AddComponent(bags, shape);
            repo.AddComponent(bags, new Fdp.Toolkit.Combat.Components.Health { Current = 300f, Max = 300f });
            var world = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!;
            var prism = Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(new Vector3(15f, 0f, 0f), MathF.PI / 2f, shape,
                Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get("sandbags", "t"), Fdp.Toolkit.Terrain.TerrainObstacles.LabelPrefix + bags.Index);
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainObstacles.With(world, new[] { prism }));

            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var damage = new List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            float nose = float.MinValue, topZ = 0f;
            var p = repo.GetComponent<VehicleParams>(e);
            for (int i = 0; i < 8 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f);
                kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                damage.AddRange(repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray());
                var at = repo.GetComponent<SimTransform>(e).Position;
                nose = MathF.Max(nose, at.X + p.Length * 0.5f); topZ = MathF.Max(topZ, at.Z);
            }
            var d = Assert.Single(damage);
            Assert.Equal(bags, d.HitEntity);
            Assert.True(d.TotalDamage >= 300f);
            Assert.True(nose > 15f + 2f, $"held at the bags: nose x={nose:F2}");
            Assert.True(topZ < 0.05f, $"the IFV climbed onto the bags: z={topZ:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ CE-4594 item 3 — the members of an obstacle ROW as the spawn gives them: each of obstacle type <paramref name="box"/> (the ONE <c>ClutterTypes</c> table the TKB obstacle types are built from) gets the components the TKB translator injects
        /// (<c>ObstacleTkbTranslator.Inject</c> over a <c>StaticObstacleDto</c> of that box with <paramref name="maxHealth"/> — the catalog's value; ⚠ this project is FDP-level and cannot reference the Hrot catalog, so the dto is built here from the same entries), a
        /// <c>PlacementGroup</c>, and its baked prism. The row is laid ACROSS the line x = <paramref name="x"/>, tight (end to end), from y = <paramref name="y0"/>, <paramref name="count"/> members facing along the line.
        /// </summary>
        private static List<Entity> ObstacleRow(EntityRepository repo, Fdp.Toolkit.Terrain.ClutterTypes.Type box, float maxHealth, float x, float y0, int count, uint group)
        {
            repo.RegisterComponent<Fdp.Toolkit.Terrain.StaticObstacle>();
            repo.RegisterComponent<Fdp.Toolkit.Terrain.ObstacleShape>();
            repo.RegisterComponent<Fdp.Toolkit.Terrain.PlacementGroup>();
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            var template = new Fdp.Interfaces.TkbTemplate(box.Name, 9100);
            template.AddDescriptor(new Fdp.Toolkit.Tkb.Domain.StaticObstacleDto { Length = box.Length, Width = box.Width, Height = box.Height, Material = box.Material, MaxHealth = maxHealth });
            var members = new List<Entity>(); var prisms = new List<Fdp.Toolkit.Terrain.TerrainPrism>();
            for (int i = 0; i < count; i++)
            {
                var at = new Vector3(x, y0 + box.Length * (i + 0.5f), 0f);
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
                repo.AddComponent(e, new Fdp.Toolkit.Terrain.PlacementGroup { Id = group });
                new Fdp.Toolkit.Terrain.ObstacleTkbTranslator().Inject(repo, e, template);
                members.Add(e);
                prisms.Add(Fdp.Toolkit.Terrain.TerrainObstacles.PrismOf(at, MathF.PI / 2f, repo.GetComponent<Fdp.Toolkit.Terrain.ObstacleShape>(e),
                    Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared.Get(box.Material, "t"), Fdp.Toolkit.Terrain.TerrainObstacles.LabelPrefix + e.Index));
            }
            var world = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!;
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainObstacles.With(world, prisms));
            return members;
        }

        /// <summary>Drives the possessed hull for <paramref name="seconds"/> and returns the obstacle damage events and the hull's farthest nose x.</summary>
        private static (List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent> Damage, float Nose) DriveCollectingDamage(EntityRepository repo, Entity e, float seconds)
        {
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            var damage = new List<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>(); var p = repo.GetComponent<VehicleParams>(e); float nose = float.MinValue;
            for (int i = 0; i < (int)(seconds * 60); i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                damage.AddRange(repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>().ToArray());
                nose = MathF.Max(nose, repo.GetComponent<SimTransform>(e).Position.X + p.Length * 0.5f);
            }
            return (damage, nose);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4594</c> item 3 (B-3) — a TANK (60 t) driving into the END member of a row of four concrete blocks (8 m of 1 m-thick blocks across its way, one <c>PlacementGroup</c>, the components the TKB translator gives the type) crushes THAT member through the same
        /// obstacle-damage path as the sandbag wall — ONE damage of its whole Health (600) naming that member, its owner removes it — and the other three stand with full Health. Concrete is strength 1500 (1500 mm/m × 1 m × 1 m) against the tank row's 2000.
        /// The hull is offset so only the row's end member is in its path (its half-width 1.8 m). 🔴 Red-proof: name no obstacle in <c>ContactBreach.Identify</c> ⇒ held, no damage ⇒ red.
        /// </summary>
        [Fact]
        public void CE4594_ATank_CrushesOneMemberOfAConcreteRow_ThroughTheObstacleDamagePath_TheOthersStand()
        {
            var (repo, e) = Possessed(VehicleClass.Tank, 60000f, 1f, "");
            float hw = repo.GetComponent<VehicleParams>(e).Width * 0.5f;
            var row = ObstacleRow(repo, Fdp.Toolkit.Terrain.ClutterTypes.ConcreteBlock, 600f, 15f, 2f, 4, 91u);   // members span y 2…10; the hull is offset below it
            // the hull's upper edge at y = 2.5: it clips ONLY the first member (y 2…4) by half a metre
            var at = repo.GetComponent<SimTransform>(e); at.Position = new Vector3(0f, 2.5f - hw, 0f); repo.SetComponent(e, at);
            var (damage, nose) = DriveCollectingDamage(repo, e, 8f);
            var d = Assert.Single(damage);
            Assert.Equal(row[0], d.HitEntity);
            Assert.True(d.TotalDamage >= 600f, $"the member's whole Health: {d.TotalDamage}");
            for (int i = 1; i < 4; i++) Assert.Equal(600f, repo.GetComponent<Fdp.Toolkit.Combat.Components.Health>(row[i]).Current);
            Assert.True(nose > 15f + 1f, $"the hull went through where the member stood: nose x={nose:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-4594</c> item 3 (B-3, MEASURED) — which obstacle materials a hull breaks, for each of the obstacle types (strength = the material's resistance × the box's short side × its height, against the hull row's limit): a TANK (60 t, limit 2000) breaks ALL
        /// (concrete block 1500, jersey barrier 720, guard booth 374, car 324, crate 60, sandbag wall 60, the barrels); an IFV (25 t, limit 150) breaks the sandbag wall, the crate and EVERY BARREL — a concrete block, a jersey barrier, a booth and a car are TooStrong for it.
        /// ⭐ CE-3473 (user 2026-11-18) — a barrel's FILL: the empty drum 2.7 (was a solid steel box, 540), water-filled 65, sand-filled 86.
        /// 🔴 Red-proof: the tank row's limit lowered to 1000 ⇒ the concrete block holds ⇒ red.
        /// </summary>
        [Theory]
        [InlineData("Car", 60000f, true)] [InlineData("Sandbag wall", 60000f, true)] [InlineData("Concrete block", 60000f, true)] [InlineData("Crate", 60000f, true)]
        [InlineData("Barrel", 60000f, true)] [InlineData("Jersey barrier", 60000f, true)] [InlineData("Guard booth", 60000f, true)]
        [InlineData("Car", 25000f, false)] [InlineData("Sandbag wall", 25000f, true)] [InlineData("Concrete block", 25000f, false)] [InlineData("Crate", 25000f, true)]
        [InlineData("Barrel", 25000f, true)] [InlineData("Jersey barrier", 25000f, false)] [InlineData("Guard booth", 25000f, false)]
        [InlineData("Barrel, water-filled", 60000f, true)] [InlineData("Barrel, sand-filled", 60000f, true)] [InlineData("Barrel, water-filled", 25000f, true)] [InlineData("Barrel, sand-filled", 25000f, true)]
        public void CE4594_WhatAHullBreaks_ByTheMaterialTable_ForEachObstacleType(string type, float massKg, bool breaks)
        {
            var box = ObstacleBox(type);
            var (repo, e) = Possessed(VehicleClass.Tank, massKg, 1f, "");
            var row = ObstacleRow(repo, box, 100f, 15f, -box.Length * 0.5f, 1, 92u);   // one member across the hull's centre line
            var (damage, _) = DriveCollectingDamage(repo, e, 8f);
            Assert.Equal(breaks, damage.Count > 0);
            if (breaks) Assert.Equal(row[0], damage[0].HitEntity);
            repo.Dispose();
        }

        /// <summary>The obstacle box of <paramref name="name"/>: the generated clutter's, or a filled barrel (an obstacle type only — CE-3473).</summary>
        private static Fdp.Toolkit.Terrain.ClutterTypes.Type ObstacleBox(string name)
            => name == Fdp.Toolkit.Terrain.ClutterTypes.BarrelWater.Name ? Fdp.Toolkit.Terrain.ClutterTypes.BarrelWater
             : name == Fdp.Toolkit.Terrain.ClutterTypes.BarrelSand.Name ? Fdp.Toolkit.Terrain.ClutterTypes.BarrelSand
             : Fdp.Toolkit.Terrain.ClutterTypes.All.Single(t => t.Name == name);

        /// <summary>
        /// ⭐⭐ <c>CE-3473</c> (Checkpoint RM-5; user 2026-11-18: <i>"follow your lean; also realistic bullet stopping power (if barrel is full of liquid, it might be a serious/resistive
        /// obstacle for both the ramming car as well as for bullets"</i>) — a WHEELED CAR (1.5 t) on a RAM ORDER breaks an EMPTY drum by driving into it, and is HELD by a water- or
        /// sand-filled one; the same car WITHOUT the order breaks nothing (a car takes no breach row — Breaching B-D1). 📌 Found by <c>cp-ram-barrier</c>: no row took a wheeled hull, and
        /// the drum was a solid steel box (540) — its old pass was the car going round the row. 🔴 Red-proof: drop the <c>ramming-car</c> row ⇒ the empty drum holds the ramming car.
        /// </summary>
        [Theory]
        [InlineData("Barrel", true, true)]
        [InlineData("Barrel, water-filled", true, false)]
        [InlineData("Barrel, sand-filled", true, false)]
        [InlineData("Barrel", false, false)]
        public void CE3473_ARammingCar_BreaksAnEmptyDrum_IsHeldByAFilledOne(string type, bool ramming, bool breaks)
        {
            var (repo, e) = Possessed(VehicleClass.PersonalCar, 1500f, 1f, "");
            repo.RegisterComponent<CarKinem.Core.RamOrder>();
            if (ramming) repo.AddComponent(e, new CarKinem.Core.RamOrder { Active = 1 });
            var box = ObstacleBox(type);
            var row = ObstacleRow(repo, box, 100f, 15f, -box.Length * 0.5f, 1, 93u);   // one drum across the car's centre line
            var (damage, nose) = DriveCollectingDamage(repo, e, 8f);
            Assert.Equal(breaks, damage.Count > 0);
            if (breaks) { Assert.Equal(row[0], damage[0].HitEntity); Assert.True(nose > 16f, $"through the drum: nose x={nose:F2}"); }
            else Assert.True(nose < 15f, $"held at the drum: nose x={nose:F2}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-5082</c> (B-D2 for a small obstacle) — 📐 <c>cp-ram-barrier</c>, measured: a ramming car at 7.5 m/s drove onto a drum obliquely and its corner met the drum's SIDE
        /// face (normal (0, 1)); by that face it counted 2.2 m/s — under the 4 m/s ram — and was held. Toward the drum's centre it counts its closing speed and breaks it; a car passing
        /// BESIDE the drum (the drum off to its side, moving along it) still counts nothing. 🔴 Red-proof: the face's speed only ⇒ the oblique ram is held.
        /// </summary>
        [Fact]
        public void CE5082_ARammingCarDrivingOntoADrumObliquely_BreaksIt_OnePassingBesideItDoesNot()
        {
            var (repo, e) = Possessed(VehicleClass.PersonalCar, 1500f, 1f, "");
            repo.RegisterComponent<CarKinem.Core.RamOrder>();
            repo.AddComponent(e, new CarKinem.Core.RamOrder { Active = 1 });
            var drum = ObstacleRow(repo, ObstacleBox("Barrel"), 100f, 100f, 15f, 1, 94u)[0];
            var world = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!;
            int piece = world.Prisms.Count - 1;
            var centre = (world.Prisms[piece].Min + world.Prisms[piece].Max) * 0.5f;
            var hull = repo.GetComponentRO<VehicleParams>(e);

            CarKinem.Controllers.ContactBreach.Reset();
            var oblique = new CarKinem.Controllers.BarrierHit(false, piece, centre + new Vector2(0f, 0.3f), new Vector2(0f, 1f));   // its corner on the drum's north face
            bool broke = CarKinem.Controllers.ContactBreach.OnContact(repo, e, world, in hull, in oblique, centre + new Vector2(-2.0f, 0.9f), Vector2.Normalize(new Vector2(7.16f, -2.24f)),
                                                                       0f, new Vector2(7.16f, -2.24f), 1f, 1f / 60f, out _);
            Assert.True(broke, "driving ONTO the drum at 7.5 m/s breaks it, whatever face the corner meets");

            CarKinem.Controllers.ContactBreach.Reset();
            var scrape = new CarKinem.Controllers.BarrierHit(false, piece, centre + new Vector2(0f, 0.3f), new Vector2(0f, 1f));
            bool scraped = CarKinem.Controllers.ContactBreach.OnContact(repo, e, world, in hull, in scrape, centre + new Vector2(0f, 1.25f), Vector2.UnitX,
                                                                         0f, new Vector2(7.5f, 0f), 1f, 1f / 60f, out _);
            Assert.False(scraped, "passing BESIDE it (moving along it) is no ram (B-D2)");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-3452</c> — the progress resync takes a point ahead only on a segment the vehicle TRAVELS along: on a U-turn path (east 6 m, back west 3 m south)
        /// a vehicle near the return leg but heading NORTH (across it, turning) keeps its progress; heading WEST (along the return leg) it takes the point there.
        /// 📌 Found by <c>ua-technical-scoot</c>: the jump skipped the technical's turn at its scoot point. 🔴 Red-proof: drop the travel test ⇒ the north case jumps.
        /// </summary>
        [Fact]
        public void CE3452_TheProgressResync_NeverJumpsOntoALegItCrosses()
        {
            var wps = new[] { new Vector3(0f, 0f, 0f), new Vector3(6f, 0f, 0f), new Vector3(6f, -3f, 0f), new Vector3(0f, -3f, 0f) };
            var pool = new TrajectoryPoolManager();
            int id = pool.RegisterTrajectory(wps, new[] { 5f, 5f, 5f, 5f });
            Assert.True(pool.TryGetTrajectory(id, out var traj));
            var near = new Vector2(3f, -2.5f);   // beside the return leg (y = -3), 6 m + 3 m + 3 m = s 12 along it
            Assert.Equal(1f, CarKinem.Controllers.PathProgress.OnPathAhead(in traj, 1f, near, 15f, new Vector2(0f, 1f)));              // crossing it
            Assert.Equal(12f, CarKinem.Controllers.PathProgress.OnPathAhead(in traj, 1f, near, 15f, new Vector2(-1f, 0f)), 1);         // along it
        }

        /// <summary>A calm animal body standing at <paramref name="at"/> (a cow: a Quadruped, in the collider hash, carrying <c>AnimalState</c>).</summary>
        private static Entity Cow(EntityRepository repo, Vector3 at)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>()) repo.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>();
            var n = repo.CreateEntity();
            repo.AddComponent(n, new VehicleState());
            repo.AddComponent(n, new SimTransform { Position = at, Rotation = SimMath.FacingEast });
            repo.AddComponent(n, new SimVelocity());
            repo.AddComponent(n, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(n, VehiclePresets.GetPreset(VehicleClass.Quadruped));
            repo.AddComponent(n, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 0.6f, CollisionLayer = 1 });
            repo.AddComponent(n, new Fdp.Toolkit.Animals.AnimalState());
            return n;
        }

        /// <summary>⭐ <c>CE-18117</c> — a STANDING CAR on its line, parked for the rail (no AnimalState, so only the vehicle arm can see it).</summary>
        /// <summary>⭐ <c>CE-13461</c> — the vehicle under test has a body, as every real one: it is in the spatial grid and finds ITSELF among its neighbours.</summary>
        private static void InTheGrid(EntityRepository repo, Entity e)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            if (!repo.HasComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>(e)) repo.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 2.9f, CollisionLayer = 1 });
        }

        private static Entity StandingCar(EntityRepository repo, Vector3 at)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Physics.Components.PhysicsCollider>()) repo.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var n = repo.CreateEntity();
            repo.AddComponent(n, new VehicleState());
            repo.AddComponent(n, new SimTransform { Position = at, Rotation = SimMath.FacingEast });
            repo.AddComponent(n, new SimVelocity());
            repo.AddComponent(n, new NavState { Mode = KinematicsMode.None });
            repo.AddComponent(n, VehiclePresets.GetPreset(VehicleClass.PersonalCar));
            repo.AddComponent(n, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 1.2f, CollisionLayer = 1 });
            return n;
        }

        /// <summary>A street along x, its house fronts at y = ±<paramref name="half"/>.</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld Street(float half)
        {
            string h = half.ToString(System.Globalization.CultureInfo.InvariantCulture);
            string Side(string near, string far) => "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"height\":8,\"label\":\"S" + near + "\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-40," + near + "],[90," + near + "],[90," + far + "],[-40," + far + "],[-40," + near + "]]]}}";
            return Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,200,100],\"groundZ\":0},\"features\":["
                + Side(h, "30") + "," + Side("-30", "-" + h) + "]}");
        }

        /// <summary>⭐⭐ <c>CE-18130</c> — 📌 lc-showcase-square: a police car stands along a house front, its nose 4° off it, its tail 3 cm from it, and its way turns off into the street. It turns out as gently as its tail allows.
        /// With a man standing in front of its nose it does not drive at him. 🔴 Red-proof: the gentler steps not tried ⇒ row 1 (it stands there for good).</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE18130_ACarBesideAWall_TurnsOutAsItsTailAllows(bool manAhead)
        {
            const float yaw = -4f * MathF.PI / 180f;
            var at = new Vector2(0f, 3.79f);
            var (repo, e, pool) = HullWorld(at, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw),
                new[] { new Vector3(at, 0f), new Vector3(3f, 1.8f, 0f), new Vector3(8f, -2f, 0f), new Vector3(60f, -2f, 0f) }, world: Street(5f));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 4.6f; car.Width = 2.04f;
            repo.SetComponent(e, car);
            var man = new Vector2(3.4f, 3.6f);
            if (manAhead) repo.SetComponent(StandingCar(repo, new Vector3(man, 0f)), VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 12 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation);
                var d = man - new Vector2(t.Position.X, t.Position.Y); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.3f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.02f);
                nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" ({t.Position.X:F1},{t.Position.Y:F1})"));
            }
            float x = repo.GetComponent<SimTransform>(e).Position.X;
            repo.Dispose();
            if (manAhead) Assert.True(nearest > 0.3f, $"it came {nearest:F2} m to the man:{log}");
            else Assert.True(x > 20f, $"it is still at x {x:F1}:{log}");
        }

        /// <summary>A police car (4.6 × 2.04 m) drives x −20 → 60 along a street at 10 m/s; another stands at (20, <paramref name="parkedY"/>). Answers where it ended, the least gap between the two boxes'
        /// centres it allowed as "touched", and the slowest it went backwards.</summary>
        private static (bool Arrived, bool Touched, float EndX, float Slowest, string Log, float Farthest) DrivePastParked(float half, float parkedY, bool queueing = false, float seconds = 40f, float? blockedAtX = null, (int Health, int Aboard)? other = null)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-20f, 0f), Quaternion.Identity, new[] { new Vector3(-20f, 0f, 0f), new Vector3(60f, 0f, 0f) }, startSpeed: 10f, world: Street(half));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 4.6f; car.Width = 2.04f;
            repo.SetComponent(e, car);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 10f; repo.SetComponent(e, nav);
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var parked = StandingCar(repo, new Vector3(20f, parkedY, 0f));
            repo.SetComponent(parked, car);
            repo.AddComponent(parked, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = queueing ? Fdp.Toolkit.Navigation.NavigationMode.DirectPoint : Fdp.Toolkit.Navigation.NavigationMode.None });
            repo.AddComponent(parked, new Fdp.Toolkit.Navigation.NavigationStatus { Result = Fdp.Toolkit.Navigation.NavigationResult.InProgress });
            if (other is { } o)
            {
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>(); repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>();
                repo.AddComponent(parked, new Fdp.Toolkit.Combat.Components.Health { Current = o.Health, Max = 300 });
                repo.AddComponent(parked, new Fdp.Toolkit.Behavior.Components.PassengerBuffer { Count = (byte)o.Aboard });
            }
            if (blockedAtX is { } bx)
                foreach (float y in new[] { -4f, 0f, 4f }) repo.SetComponent(StandingCar(repo, new Vector3(bx, y, 0f)), car);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            var hull = new CarKinem.Controllers.ParkedHull(new Vector2(20f, parkedY), Vector2.UnitX, 2.3f, 1.02f);
            bool touched = false; float slowest = 0f, farthest = float.MinValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < seconds * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e);
                var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var at = new Vector2(tf.Position.X, tf.Position.Y);
                bool now = hull.Overlaps(at, Vector2.Normalize(new Vector2(f3.X, f3.Y)), car.Length, car.Width);
                if (now && !touched) log.Insert(0, System.FormattableString.Invariant($" TOUCHED {i / 60f:F1}s ({at.X:F2},{at.Y:F2}) heading {MathF.Atan2(f3.Y, f3.X) * 57.3f:F0}° v {repo.GetComponent<VehicleState>(e).Speed:F1} dir {repo.GetComponent<FrustrationTicks>(e).RecoverDir}"));
                touched |= now;
                slowest = MathF.Min(slowest, repo.GetComponent<VehicleState>(e).Speed);
                farthest = MathF.Max(farthest, at.X);
                if (i % 60 == 0) log.Append($" {i / 60}s({at.X:F1},{at.Y:F1})");
                if (repo.GetComponent<NavState>(e).HasArrived == 1) break;
            }
            var end = repo.GetComponent<SimTransform>(e).Position;
            bool arrived = repo.GetComponent<NavState>(e).HasArrived == 1;
            pool.Dispose(); repo.Dispose();
            return (arrived, touched, end.X, slowest, log.ToString(), farthest);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13369</c> (Motion Domains §5f.3) — a car behind one PARKED on its line goes round it, in the open and in a street down to 8 m between the house fronts, and never touches it.
        /// 📌 ir-dispatch: the called-in ambulance stood behind the police car on its stand for good. 🔴 Red-proofs: no going round ⇒ all red · the rehearsal blind to the parked one ⇒ touched ·
        /// avoidance left on beside it, or the first try on full lock ⇒ the narrow rows red.
        /// </summary>
        [Theory]
        [InlineData(12f, 0f)]
        [InlineData(6f, 0f)]
        [InlineData(5f, 0f)]
        [InlineData(5f, 1.5f)]
        [InlineData(5f, -1.5f)]
        [InlineData(4f, 0f)]
        public void CE13369_ACarBehindAParkedOne_GoesRoundIt_AndTouchesNothing(float half, float parkedY)
        {
            var r = DrivePastParked(half, parkedY);
            Assert.False(r.Touched, "it touched the parked car:" + r.Log);
            Assert.True(r.Arrived, "it never got past it:" + r.Log);
        }

        /// <summary>⭐ <c>CE-13369</c> — the street is shut farther on: it still passes the first parked car, finds the rest in its way (and may back up again looking for one) and touches nothing. 📌 ir-dispatch: a junction full of abandoned cars. 🔴 Red-proof: the way
        /// beyond the parked one asked for as well ⇒ it never leaves the first.</summary>
        [Fact]
        public void CE13369_BlockedFartherOn_ItStillPassesTheFirst()
        {
            var r = DrivePastParked(6f, 0f, blockedAtX: 34f);
            Assert.False(r.Touched, "it touched the parked car:" + r.Log);
            Assert.True(r.Farthest is > 25f and < 32f, $"it got to x={r.Farthest:F1}:" + r.Log);
        }

        /// <summary>
        /// ⭐ <c>CE-13369</c> — 📌 ir-dispatch as it stood: the ambulance's path runs down the middle of the street (y 149.6), the police car stands 2.8 m beside it, abandoned cars fill the far lane; the free
        /// side is nearly 6 m off the PATH. 🔴 Red-proof: the shift for a parked one capped at 4 m ⇒ it never gets past.
        /// </summary>
        [Fact]
        public void CE13369_TheFreeSideIsFarOffThePath_ItStillGoesRound()
        {
            var west = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
            // the block world keeps the walls out of it: everything below y = 10
            var (repo, e, pool) = HullWorld(new Vector2(40f, -34f), west, new[] { new Vector3(40f, -34f, 0f), new Vector3(8f, -30.4f, 0f), new Vector3(-40f, -30.4f, 0f) }, startSpeed: 5f);
            var amb = VehiclePresets.GetPreset(VehicleClass.PersonalCar); amb.Length = 5.9f; amb.Width = 2.2f;
            repo.SetComponent(e, amb);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            var boxes = new System.Collections.Generic.List<CarKinem.Controllers.ParkedHull>();
            foreach (var (x, y, l, w) in new[] { (-10f, -33.2f, 5.3f, 2.18f), (-2.6f, -28.2f, 4.5f, 2f), (-9.2f, -28.2f, 3.7f, 1.66f) })   // the police car, two abandoned ones
            {
                var c = StandingCar(repo, new Vector3(x, y, 0f)); var v = amb; v.Length = l; v.Width = w; repo.SetComponent(c, v);
                boxes.Add(new CarKinem.Controllers.ParkedHull(new Vector2(x, y), Vector2.UnitX, l * 0.5f, w * 0.5f));
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            bool touched = false; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 45 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation); var at = new Vector2(tf.Position.X, tf.Position.Y);
                foreach (var b in boxes) touched |= b.Overlaps(at, Vector2.Normalize(new Vector2(f3.X, f3.Y)), amb.Length, amb.Width);
                if (i % 60 == 0) log.Append($" {i / 60}s({at.X:F1},{at.Y:F1})");
            }
            float x2 = repo.GetComponent<SimTransform>(e).Position.X;
            pool.Dispose(); repo.Dispose();
            Assert.False(touched, "it touched a parked car:" + log);
            Assert.True(x2 < -30f, $"it never got past: x={x2:F1}" + log);
        }

        /// <summary>
        /// ⭐ <c>CE-13369</c> — 📌 ir-incident-medics: the ambulance stands 25 cm beside an abandoned car and its way turns off to the OTHER side at once: its tail swings into the car. It pulls out without
        /// touching it and gets where it goes. 🔴 Red-proof: the guard only after a parked one was passed ⇒ it touches.
        /// </summary>
        [Fact]
        public void CE13369_SettingOffBesideAParkedCar_ItsTailDoesNotSwingIntoIt()
        {
            var west = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
            // it faces west; the car stands on its left (south); it turns right (north)
            var (repo, e, pool) = HullWorld(new Vector2(0f, -40f), west, new[] { new Vector3(0f, -40f, 0f), new Vector3(-4f, -36f, 0f), new Vector3(-5f, -30f, 0f), new Vector3(-5f, -14f, 0f) });
            var amb = VehiclePresets.GetPreset(VehicleClass.PersonalCar); amb.Length = 5.9f; amb.Width = 2.2f;
            repo.SetComponent(e, amb);
            var parked = StandingCar(repo, new Vector3(2.4f, -42.35f, 0f));
            var car = amb; car.Length = 4.5f; car.Width = 2f; repo.SetComponent(parked, car);
            var box = new CarKinem.Controllers.ParkedHull(new Vector2(2.4f, -42.35f), Vector2.UnitX, 2.25f, 1f);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            bool touched = false; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation); var at = new Vector2(tf.Position.X, tf.Position.Y);
                touched |= box.Overlaps(at, Vector2.Normalize(new Vector2(f3.X, f3.Y)), amb.Length, amb.Width);
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({at.X:F1},{at.Y:F1} {MathF.Atan2(f3.Y, f3.X) * 57.3f:F0}°)"));
            }
            bool arrived = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.False(touched, "its tail touched the parked car:" + log);
            Assert.True(arrived, "it never got there:" + log);
        }

        /// <summary>⭐ <c>CE-13369</c> — no room between the house fronts (6 m): it stays behind the parked car and never pushes into it. 🔴 Red-proof: the cow nudge given to vehicles again ⇒ touched.</summary>
        [Fact]
        public void CE13369_NoRoomToPass_ItStaysBehind_AndNeverPushes()
        {
            var r = DrivePastParked(3f, 0f, seconds: 60f);
            Assert.False(r.Touched, "it pushed into the parked car:" + r.Log);
            Assert.True(r.EndX < 17f, "past a parked car it had no room for:" + r.Log);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13438</c> (Motion Domains §5f.3) — an ambulance behind a parked car in a 10 m street has to back before it can go round; a man on foot stands or walks up behind it. It never backs over him: it waits, and goes once he
        /// has left. 📐 lc-showcase-square, the user's run, 357-360 s: backing at 2 m/s it ran over the paramedic who followed it. 🔴 Red-proof: the look behind dropped ⇒ rows 1 and 3 run him over.
        /// </summary>
        [Theory]
        [InlineData(3f, 0f, false, false)]
        [InlineData(3f, 0f, true, true)]
        [InlineData(9f, 1.4f, false, true)]   // it has backed far enough by then
        public void CE13438_BackingOut_ItNeverRunsOverAManBehindIt(float behind, float walksAt, bool leaves, bool arrives)
        {
            var (repo, e, pool) = HullWorld(new Vector2(4f, 0f), Quaternion.Identity, new[] { new Vector3(4f, 0f, 0f), new Vector3(60f, 0f, 0f) }, world: Street(5f));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var parked = StandingCar(repo, new Vector3(14f, 0f, 0f)); repo.SetComponent(parked, car);
            var man = StandingCar(repo, new Vector3(4f - 2.95f - behind, 0f, 0f)); repo.SetComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue, at = 4f - 2.95f - behind; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 50 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick();
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                if (leaves && i == 6 * 60) at = -60f;
                var d = new Vector2(at, 0f) - new Vector2(t.Position.X, t.Position.Y);
                float gap = MathF.Abs(Vector2.Dot(d, f)) - 2.95f;
                bool walks = walksAt > 0f && gap > 0.6f && i > 2 * 60;   // he follows it, up to its doors
                if (walks) at += walksAt / 60f;
                repo.SetComponent(man, new SimTransform { Position = new Vector3(at, 0f, 0f), Rotation = Quaternion.Identity });
                repo.SetComponent(man, new SimVelocity { Linear = new Vector3(walks ? walksAt : 0f, 0f, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                t = repo.GetComponent<SimTransform>(e); f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                d = new Vector2(at, 0f) - new Vector2(t.Position.X, t.Position.Y);
                float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({t.Position.X:F1},{t.Position.Y:F1} man {at:F1})"));
            }
            bool arrived = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(nearest > 0.3f, $"it came {nearest:F2} m to the man:" + log);
            Assert.True(arrived == arrives, $"arrived {arrived}:" + log);
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — a vehicle driving along its lane drives STRAIGHT past what stands beside it: a car parked in the next lane (3.2 m aside), one parked askew there with room to spare, a man on the kerb. 📐 lc-showcase-armed-response:
        /// each service vehicle swung 5 m out at 41° round the patrol car in the next lane and back. 🔴 Red-proof: what stands beside its way not asked ⇒ every row.</summary>
        [Theory]
        [InlineData(false, 3.2f, 0f)]
        [InlineData(false, -3.2f, 180f)]
        [InlineData(false, 4.2f, 90f)]
        [InlineData(true, 2.2f, 0f)]
        public void CE13461_WhatStandsBesideItsWay_IsPassedStraight(bool person, float aside, float turned)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-30f, -40f), Quaternion.Identity, new[] { new Vector3(-30f, -40f, 0f), new Vector3(40f, -40f, 0f) }, startSpeed: 8f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            InTheGrid(repo, e);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            var n = StandingCar(repo, new Vector3(0f, -40f + aside, 0f));
            repo.SetComponent(n, new SimTransform { Position = new Vector3(0f, -40f + aside, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, turned * MathF.PI / 180f) });
            if (person) repo.SetComponent(n, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float off = 0f, swing = 0f;
            for (int i = 0; i < 20 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
                off = MathF.Max(off, MathF.Abs(t.Position.Y + 40f)); swing = MathF.Max(swing, MathF.Abs(MathF.Atan2(f.Y, f.X)) * 57.3f);
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there, "it never got there");
            Assert.True(off < 0.2f && swing < 5f, System.FormattableString.Invariant($"it swung {off:F1} m out, {swing:F0} degrees"));
        }

        /// <summary>⭐⭐ <c>CE-13485</c> (ship found it, <c>pl-open-lot</c>) — a car creeping into its bay past the one parked in the next moves over by what it needs (📐 1.4 m, 2.3 m without the fix): it is not pushed off its bay. 🔴 Red-proof: the wide swing at a crawl also beside a
        /// parked car ⇒ every row.</summary>
        [Theory]
        [InlineData(2.2f)]
        [InlineData(2.3f)]
        [InlineData(-2.3f)]
        public void CE13485_CreepingPastAParkedCar_ItMovesOverByWhatItNeeds(float aside)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-12f, -40f), Quaternion.Identity, new[] { new Vector3(-12f, -40f, 0f), new Vector3(12f, -40f, 0f) }, startSpeed: 1.5f);
            InTheGrid(repo, e);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 1.5f; repo.SetComponent(e, nav);
            StandingCar(repo, new Vector3(0f, -40f + aside, 0f));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float off = 0f, swing = 0f;
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation);
                off = MathF.Max(off, MathF.Abs(t.Position.Y + 40f)); swing = MathF.Max(swing, MathF.Abs(MathF.Atan2(f.Y, f.X)) * 57.3f);
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there && off < 1.7f, System.FormattableString.Invariant($"there {there}, it swung {off:F2} m out, {swing:F1} degrees"));
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — the scene at 68 s of lc-showcase-armed-response: a patrol car parked in the next lane, one officer stepped out 0.8 m into this one, he sets off along the street as the car comes, the other officer on the far side. The car moves
        /// over ONCE and comes back once: its heading changes side no more than that, by less than 20°. 🔴 Red-proof: the line not shifted (<c>AsideOfPeople</c> = 0) ⇒ the avoidance swings it.</summary>
        [Theory]
        [InlineData(0f, 0f, 4f)]
        [InlineData(2.4f, 0f, 4f)]
        [InlineData(2f, -1.3f, 4.6f)]   // he sets off slantwise toward its lane as it comes up beside him
        [InlineData(2f, -1.3f, 4.9f)]
        public void CE13461_PastOfficersGettingOut_ItMovesOverOnce(float walks, float across, float from)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-40f, -40f), Quaternion.Identity, new[] { new Vector3(-40f, -40f, 0f), new Vector3(50f, -40f, 0f) }, startSpeed: 8f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            InTheGrid(repo, e);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            StandingCar(repo, new Vector3(0f, -36.8f, 0f));
            var at = new[] { new Vector2(0.4f, -39.2f), new Vector2(0.4f, -34.6f) };
            var men = new Entity[2];
            for (int m = 0; m < 2; m++) { men[m] = StandingCar(repo, new Vector3(at[m], 0f)); repo.SetComponent(men[m], VehiclePresets.GetPreset(VehicleClass.Pedestrian)); }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float most = 0f, off = 0f, nearest = float.MaxValue; int changes = 0, side = 0; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 30 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                for (int m = 0; m < 2; m++)
                {
                    bool goes = walks > 0f && i > from * 60f && at[m].Y > -44f;
                    if (goes) at[m] += new Vector2(walks, across) / 60f;
                    repo.SetComponent(men[m], new SimTransform { Position = new Vector3(at[m], 0f), Rotation = Quaternion.Identity }); repo.SetComponent(men[m], new SimVelocity { Linear = goes ? new Vector3(walks, across, 0f) : Vector3.Zero });
                }
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = new Vector2(f3.X, f3.Y);
                float yaw = MathF.Atan2(f.Y, f.X) * 57.3f; most = MathF.Max(most, MathF.Abs(yaw)); off = MathF.Max(off, MathF.Abs(t.Position.Y + 40f));
                int s = yaw > 4f ? 1 : yaw < -4f ? -1 : 0; if (s != 0 && s != side) { changes++; side = s; }
                var d = at[0] - new Vector2(t.Position.X, t.Position.Y);
                float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {t.Position.X:F0},{t.Position.Y + 40f:F1},{yaw:F0}"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            string what = System.FormattableString.Invariant($"{changes} sides, {most:F0} degrees, {off:F1} m out, {nearest:F2} m from him:") + log;
            Assert.True(there, what);
            Assert.True(nearest > 0.4f, what);
            Assert.True(changes <= 2 && most < 20f && off < 2.5f, what);
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — tut-119 at 69 s: two onlookers stand in the one free lane beside a wreck, a wall on the other side. For an ambulance with its beacon lit they make way as it comes: it never stands longer than a second and gets past, touching nobody.
        /// 🔴 Red-proof: the beacon not asked ⇒ it stands there for three seconds first.</summary>
        [Fact]
        public void CE13461_OnlookersMakeWay_ForABeacon_AsItComes()
        {
            var (repo, e, pool) = HullWorld(new Vector2(-30f, -40f), Quaternion.Identity, new[] { new Vector3(-30f, -40f, 0f), new Vector3(40f, -40f, 0f) }, startSpeed: 6f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car); InTheGrid(repo, e);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>(); repo.AddComponent(e, new Fdp.Toolkit.Behavior.Components.VehicleLights { Emergency = Fdp.Toolkit.Behavior.Components.VehicleLights.BeaconBit });
            repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            StandingCar(repo, new Vector3(0f, -43.7f, 0f)); StandingCar(repo, new Vector3(0f, -36.3f, 0f));   // no room to go round them
            var crowd = new Entity[2];
            for (int k = 0; k < 2; k++)
            {
                crowd[k] = StandingCar(repo, new Vector3(-4f - 1.3f * k, -40.3f + 0.7f * k, 0f));
                repo.SetComponent(crowd[k], VehiclePresets.GetPreset(VehicleClass.Pedestrian)); repo.SetAuthority<SimTransform>(crowd[k], true);
                repo.AddComponent(crowd[k], new EntityInfo { ForceId = ForceId.Neutral }); repo.AddComponent(crowd[k], new Fdp.Toolkit.Civilians.CivilianState());
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue, stood = 0f; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                if (MathF.Abs(repo.GetComponent<VehicleState>(e).Speed) < 0.3f && t.Position.X < 30f) stood += 1f / 60f;
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X:F1},{t.Position.Y + 40f:F1} v{repo.GetComponent<VehicleState>(e).Speed:F1} | {repo.GetComponent<SimTransform>(crowd[0]).Position.Y + 40f:F1} {repo.GetComponent<SimTransform>(crowd[1]).Position.Y + 40f:F1})"));
                foreach (var who in crowd)
                {
                    var mp = repo.GetComponent<SimTransform>(who).Position; var d = new Vector2(mp.X - t.Position.X, mp.Y - t.Position.Y);
                    float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                    nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                }
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there && stood < 1f && nearest > 0.1f, System.FormattableString.Invariant($"there {there}, stood {stood:F1} s, {nearest:F2} m from them:") + log);
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — a car coming the other way in the next lane (3.2 m aside) is passed straight; one that cuts across into its lane is still given way to. 🔴 Red-proofs: oncoming not asked ⇒ row 1 · what it crosses not asked ⇒ row 2.</summary>
        [Theory]
        [InlineData(0f, true)]
        [InlineData(-2f, false)]
        public void CE13461_AnOncomingCarInItsOwnLane_IsNoReasonToSwerve(float across, bool straight)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-30f, -40f), Quaternion.Identity, new[] { new Vector3(-30f, -40f, 0f), new Vector3(40f, -40f, 0f) }, startSpeed: 8f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            InTheGrid(repo, e);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            var n = StandingCar(repo, new Vector3(30f, -36.8f, 0f));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float off = 0f;
            for (int i = 0; i < 5 * 60; i++)
            {
                float x = 30f - 8f * i / 60f, y = -36.8f;   // the second one is about to cut in: still in its lane, moving across
                repo.SetComponent(n, new SimTransform { Position = new Vector3(x, y, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
                repo.SetComponent(n, new SimVelocity { Linear = new Vector3(-8f, across, 0f) });
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                off = MathF.Max(off, MathF.Abs(repo.GetComponent<SimTransform>(e).Position.Y + 40f));
            }
            pool.Dispose(); repo.Dispose();
            if (straight) Assert.True(off < 0.2f, $"it swerved {off:F2} m");
            else Assert.True(off > 0.3f, $"it did not give way ({off:F2} m)");
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — a man who stands 0.8 m into its lane: it goes round him, touches him not, and swings no wider than that takes (3.5 m and 39° before). 🔴 Red-proof: the push of the avoidance taken whole ⇒ too wide.</summary>
        [Theory]
        [InlineData(0.8f, 0f)]
        [InlineData(-0.8f, 0f)]
        [InlineData(0.8f, 1.5f)]   // he walks on along the street as it comes
        public void CE13461_AManHalfInItsLane_IsPassedWithNoMoreThanNeeded(float aside, float walks)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-30f, -40f), Quaternion.Identity, new[] { new Vector3(-30f, -40f, 0f), new Vector3(40f, -40f, 0f) }, startSpeed: 8f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            InTheGrid(repo, e);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            var man = new Vector2(0f, -40f + aside);
            var him = StandingCar(repo, new Vector3(man, 0f));
            repo.SetComponent(him, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float off = 0f, swing = 0f, nearest = float.MaxValue;
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                if (walks > 0f) { man.X += walks / 60f; repo.SetComponent(him, new SimTransform { Position = new Vector3(man, 0f), Rotation = Quaternion.Identity }); repo.SetComponent(him, new SimVelocity { Linear = new Vector3(walks, 0f, 0f) }); }
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = new Vector2(f3.X, f3.Y);
                off = MathF.Max(off, MathF.Abs(t.Position.Y + 40f)); swing = MathF.Max(swing, MathF.Abs(MathF.Atan2(f.Y, f.X)) * 57.3f);
                var d = man - new Vector2(t.Position.X, t.Position.Y);
                float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there, "it never got there");
            Assert.True(nearest > 0.3f, System.FormattableString.Invariant($"it passed {nearest:F2} m from him ({off:F1} m out, {swing:F0} degrees)"));
            Assert.True(off < 2.5f && swing < 27f, System.FormattableString.Invariant($"it swung {off:F1} m out, {swing:F0} degrees ({nearest:F2} m from him)"));
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — the same from a stand, its path ROUNDED as the solver rounds it (📐 1633 at 286 s: facing south, its lane 4.3 m to the north, bound west; mirrored east here): 100° round, never the 260° the other way. 🔴 Red-proof: the side its
        /// first metre lies on taken for the side it goes.</summary>
        [Theory]
        [InlineData(-98f, 4.3f)]
        [InlineData(-102f, 4.3f)]
        [InlineData(-90f, 4.3f)]
        [InlineData(-80f, 4.3f)]
        [InlineData(98f, -4.3f)]
        [InlineData(85f, -4.3f)]
        public void CE13461_ARoundedWayBehindIt_IsTurnedToTheShortWay(float facing, float laneY)
        {
            const float X = 0f, Y = -40f;
            var pts = new System.Collections.Generic.List<Vector3>(); var kinds = new System.Collections.Generic.List<byte>();
            float r = 4.2f; int n = 8;   // the arc the solver puts there
            pts.Add(new Vector3(X, Y, 0f));
            for (int i = 0; i <= n; i++) { float a = i * MathF.PI * 0.5f / n; pts.Add(new Vector3(X + r - r * MathF.Cos(a), Y + MathF.Sign(laneY) * (MathF.Abs(laneY) - r + r * MathF.Sin(a)), 0f)); }
            pts.Add(new Vector3(X + 60f, Y + laneY, 0f));
            var (repo, e, pool) = HullWorld(new Vector2(X, Y), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, facing * MathF.PI / 180f), pts.ToArray());
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            repo.SetComponent(e, car);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float turned = 0f, most = 0f, least = 0f; float last = facing * MathF.PI / 180f; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation); float yaw = MathF.Atan2(f.Y, f.X);
                turned += MathF.IEEERemainder(yaw - last, 2f * MathF.PI); last = yaw; most = MathF.Max(most, turned); least = MathF.Min(least, turned);
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X:F1},{t.Position.Y:F1} {yaw * 57.3f:F0}° s{repo.GetComponent<NavState>(e).ProgressS:F1})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True((most - least) * 57.3f < 180f, $"it turned through {(most - least) * 57.3f:F0}°:" + log);
            Assert.True(there, "it never got there:" + log);
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — 1643 at 333 s: back from going round a parked ambulance, 2.5 m beside its path and 7 m before its end, the path stepping aside to its stand between: it runs in to the end without a circle. ⚠ Not red without the farther aim (the
        /// passing over of what it cannot reach saves it here); the aim itself is railed below.</summary>
        [Theory]
        [InlineData(4f, -76f)]
        [InlineData(4f, -90f)]
        [InlineData(4.5f, -103f)]
        [InlineData(3f, -82f)]
        public void CE13461_BesideItsPath_ItAimsFartherAhead(float beside, float facing)
        {
            var (repo, e, pool) = HullWorld(new Vector2(beside, -33.5f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, facing * MathF.PI / 180f), new[] { new Vector3(0f, -26f, 0f), new Vector3(0f, -36.5f, 0f), new Vector3(1.5f, -39f, 0f), new Vector3(2.1f, -46f, 0f) }, startSpeed: 6f);
            var nav0 = repo.GetComponent<NavState>(e); nav0.ProgressS = 7.5f; nav0.TargetSpeed = 6f; repo.SetComponent(e, nav0);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            repo.SetComponent(e, car); InTheGrid(repo, e);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float turned = 0f, most = 0f, least = 0f, last = facing * MathF.PI / 180f; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation); float yaw = MathF.Atan2(f.Y, f.X);
                turned += MathF.IEEERemainder(yaw - last, 2f * MathF.PI); last = yaw; most = MathF.Max(most, turned); least = MathF.Min(least, turned);
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X:F1},{t.Position.Y:F1} {yaw * 57.3f:F0}° s{repo.GetComponent<NavState>(e).ProgressS:F1})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there && (most - least) * 57.3f < 90f, $"there {there}, it turned through {(most - least) * 57.3f:F0}°:" + log);
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — 1633 at 381 s: inside the bend on the way out of the hospital's yard, its path round it: one turn to the left and out, no dive at the path and back. 🔴 Red-proof: the aim counted from the progress alone ⇒ both rows.</summary>
        [Theory]
        [InlineData(167.1f, 439.6f, -163f, 8.6f, 15.4f)]
        [InlineData(150.6f, 429.4f, -114f, 7.5f, 35.5f)]
        public void CE13461_InsideTheBend_ItJoinsItsPathInOneTurn(float x, float y, float facing, float speed, float s)
        {
            var o = new Vector2(160f, 460f);   // clear of the small world's wall
            Vector3 P(float px, float py) => new(px - o.X, py - o.Y, 0f);
            var (repo, e, pool) = HullWorld(new Vector2(x, y) - o, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, facing * MathF.PI / 180f), new[] {
                P(173.1f, 450.3f), P(144.7f, 439.9f), P(143.6f, 439.4f), P(142.8f, 438.7f), P(142f, 437.7f), P(141.6f, 436.7f), P(141.3f, 435.6f), P(141.3f, 434.4f), P(142f, 429.1f), P(142f, 407.8f), P(140.7f, 399.6f), P(140.6f, 398.4f),
                P(140.8f, 397.2f), P(141.3f, 396.1f), P(142.1f, 395.2f), P(143f, 394.4f), P(144.1f, 393.9f), P(145.3f, 393.6f), P(146.5f, 393.7f), P(157.8f, 395.2f), P(191.9f, 395.2f), P(195f, 395.2f) }, startSpeed: speed);
            var nav0 = repo.GetComponent<NavState>(e); nav0.ProgressS = s; nav0.TargetSpeed = 10f; repo.SetComponent(e, nav0);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            repo.SetComponent(e, car); InTheGrid(repo, e);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float last = facing * MathF.PI / 180f, right = 0f, most = 0f; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation); float yaw = MathF.Atan2(f.Y, f.X);
                float d = MathF.IEEERemainder(yaw - last, 2f * MathF.PI) * 57.3f; last = yaw;
                right = d < -0.01f ? right - d : d > 0.01f ? 0f : right; most = MathF.Max(most, right);   // how far it turns to the right in one go
                if (i % 15 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X + o.X:F1},{t.Position.Y + o.Y:F1} {yaw * 57.3f:F0}° s{repo.GetComponent<NavState>(e).ProgressS:F1})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(there && most < 30f, System.FormattableString.Invariant($"there {there}, it turned {most:F0}° to the right:") + log);
        }

        /// <summary>⭐⭐ <c>CE-3947</c> / <c>CE-13461</c> — a point beside it that no turn reaches is passed over on a street, also a sloping one (5%); never where the path goes down a ramp (15%), nor when it lies on another level. 🔴 Red-proofs: the grade not asked ⇒ row 3 · the
        /// level not asked ⇒ row 4.</summary>
        [Theory]
        [InlineData(0f, 0f, true)]
        [InlineData(0.05f, 0f, true)]
        [InlineData(0.15f, 0f, false)]
        [InlineData(0f, -4f, false)]
        public void CE3947_ARamp_IsDrivenAsPlanned_NothingOfItPassedOver(float grade, float level, bool passed)
        {
            using var pool = new TrajectoryPoolManager();
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, level), new Vector3(0f, 4f, level), new Vector3(60f, 4f, level - 60f * grade) }, 5);
            var nav = new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 5, TargetSpeed = 5f, FinalDestination = new Vector3(60f, 4f, 0f) };
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            float a = -61f * MathF.PI / 180f;
            Assert.Equal(passed, CarKinem.Controllers.HullClearance.PastTheUnreachable(null, pool, in nav, in car, 0f, 3f, Vector2.Zero, new Vector2(MathF.Cos(a), MathF.Sin(a)), 0f) > 0f);
        }

        /// <summary>⭐⭐ <c>CE-13461</c> — at a bend a vehicle ON its path aims near (the corner is followed closely, CE-3029); 2.5 m beside it, at least its full lookahead on. 🔴 Red-proof: no farther aim off the path ⇒ row 2.</summary>
        [Theory]
        [InlineData(0.3f, false)]
        [InlineData(2.5f, true)]
        [InlineData(-4f, true)]
        public void CE13461_OffItsPath_TheAimIsFartherOn(float beside, bool far)
        {
            using var pool = new TrajectoryPoolManager();
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(10f, 0f, 0f), new Vector3(10f, 30f, 0f) }, 5);
            var nav = new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 5, TargetSpeed = 6f, ProgressS = 9f };
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f;
            var at = new Vector2(9f, beside);
            var aim = CarKinem.Controllers.HullClearance.AimPoint(pool, in nav, in car, true, 9f, 6f, at);
            float on = aim.X < 9.99f ? aim.X - 9f : 1f + aim.Y;   // metres of path ahead of it
            Assert.Equal(far, on >= CarKinematicsSystem.PathLookahead(in car, 6f) - 0.01f);
        }

        /// <summary>⭐ <c>CE-13461</c> — what is never passed over: on open ground the progress goes on past the unreachable point; with a pond on the straight way there, or with the path's own leg in water or over a link, it stays.
        /// 🔴 Red-proofs: the water on the way not asked ⇒ the pond · the legs' marks not asked ⇒ the last two.</summary>
        [Theory]
        [InlineData(false, 0, 0, true)]
        [InlineData(true, 0, 0, false)]
        [InlineData(false, 3, 0, false)]
        [InlineData(false, 0, 3, false)]
        public void CE13461_WaterAndLinks_AreNeverPassedOver(bool pond, int surface, int traversal, bool passed)
        {
            const int N = 101; var z = new float[N * N]; var o = new Vector2(-50f);
            for (int i = 0; i < z.Length; i++) { float x = o.X + i % N, y = o.Y + i / N; z[i] = pond && x is >= 3f and <= 7f && y is >= -2f and <= 2.5f ? -1f : 0f; }
            string water = pond ? "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":-0.1},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[3,-2],[7,-2],[7,2.5],[3,2.5],[3,-2]]]}}" : "";
            var world = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "pond", BoundsMin = o, BoundsMax = o + new Vector2(N - 1), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(o, 1f, N, N, z),
                                                               Surfaces = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[" + water + "]}", "pond").Surfaces };
            using var pool = new TrajectoryPoolManager();
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 4f, 0f), new Vector3(60f, 4f, 0f) }, 5, new byte[] { 0, (byte)traversal, 0 }, new byte[] { 0, (byte)surface, 0 });
            var nav = new NavState { Mode = KinematicsMode.CustomTrajectory, TrajectoryId = 5, TargetSpeed = 5f, FinalDestination = new Vector3(60f, 4f, 0f) };
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            float a = -61f * MathF.PI / 180f;
            float s = CarKinem.Controllers.HullClearance.PastTheUnreachable(new Fdp.Toolkit.Terrain.TerrainWorldQuery(world), pool, in nav, in car, 0f, 3f, Vector2.Zero, new Vector2(MathF.Cos(a), MathF.Sin(a)), 0f);
            Assert.Equal(passed, s > 0f);
        }

        /// <summary>⭐⭐⭐ <c>CE-13461</c> — taken out of the traffic askew in a junction, the lane its path joins beside or behind it, a vehicle turns onto it the short way: it never turns through more than 180° and gets there. 📐 <c>lc-showcase-armed-response</c>,
        /// 1638 at 158 s (row 1, its own numbers) and 1633 at 209 s: full circles about the middle of the crossroads. 🔴 Red-proof: the unreachable point not passed over ⇒ it circles.</summary>
        [Theory]
        [InlineData(-61f, 4f, 0f)]     // off to the left, its path first goes back to the lane: turns left
        [InlineData(-31f, 5.7f, -2f)]
        [InlineData(61f, -4f, 0f)]     // the mirror: turns right
        [InlineData(90f, -5f, 0f)]
        [InlineData(103f, -4.8f, 0f)]  // 1633 at 295 s (mirrored): the way starts straight behind it and goes off to its right
        [InlineData(-103f, 4.8f, 0f)]
        public void CE13461_ItsPathStartsInsideItsTurningCircle_ItTurnsOntoItTheShortWay(float facing, float laneY, float joinX)
        {
            const float X = 0f, Y = -40f;
            var (repo, e, pool) = HullWorld(new Vector2(X, Y), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, facing * MathF.PI / 180f),
                new[] { new Vector3(X, Y, 0f), new Vector3(X + joinX, Y + laneY, 0f), new Vector3(X + 60f, Y + laneY, 0f) }, startSpeed: 3f);
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f; car.WheelBase = 3f; car.MaxSteerAngle = (Fdp.Core.Angle)0.6f;
            repo.SetComponent(e, car);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float turned = 0f, most = 0f, least = 0f; float last = facing * MathF.PI / 180f; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f = Vector3.Transform(Vector3.UnitX, t.Rotation); float yaw = MathF.Atan2(f.Y, f.X);
                turned += MathF.IEEERemainder(yaw - last, 2f * MathF.PI); last = yaw; most = MathF.Max(most, turned); least = MathF.Min(least, turned);
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X:F1},{t.Position.Y:F1} {yaw * 57.3f:F0}° s{repo.GetComponent<NavState>(e).ProgressS:F1})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True((most - least) * 57.3f < 180f, $"it turned through {(most - least) * 57.3f:F0}°:" + log);
            Assert.True(there, "it never got there:" + log);
        }

        /// <summary>⭐⭐⭐ <c>CE-13434</c> — a hurt man lies 2.3 m before its nose (he steps aside for nobody), its way turns off to the left at once: it gets away and touches nobody. 📐 tut-119 as it stood at 190 s: a way was found, and the
        /// 3 m it keeps to a man straight ahead held it for good. 🔴 Red-proof: those 3 m kept on the way round ⇒ it stands there.</summary>
        [Fact]
        public void CE13434_AHurtManLiesBeforeIt_ItTurnsOffBeforeHim()
        {
            var (repo, e, pool) = HullWorld(new Vector2(0f, -30f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 17f * MathF.PI / 180f), new[] { new Vector3(0f, -30f, 0f), new Vector3(0f, -12f, 0f) });
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var f0 = new Vector2(MathF.Cos(17f * MathF.PI / 180f), MathF.Sin(17f * MathF.PI / 180f));
            var man = new Vector2(0f, -30f) + f0 * 5.2f + new Vector2(f0.Y, -f0.X) * 0.4f;
            repo.SetComponent(StandingCar(repo, new Vector3(man, 0f)), VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 60 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                var d = man - new Vector2(t.Position.X, t.Position.Y);
                float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                var ft = repo.GetComponent<FrustrationTicks>(e);
                if (i % 120 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({t.Position.X:F1},{t.Position.Y:F1} {MathF.Atan2(f.Y, f.X) * 57.3f:F0}° r{ft.Recoveries} d{ft.RecoverDir} y{(float)ft.YieldingSeconds:F0} p{ft.PastParkedM:F0})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(nearest > 0.1f, $"it came {nearest:F2} m to him:" + log);
            Assert.True(there, "it never got away:" + log);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> — drone's T119 note: the loaded ambulance has a house close on its right, people who do not move about its left side and its front, and has to go to a place behind it on the left. It backs out, goes
        /// round them and gets there; nobody is touched. 🔴 Red-proof: nobody steps aside ⇒ rows 2, 3 stand there for good.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void CE13434_BoxedInByAHouseAndOnlookers_ItBacksOut_AndGetsAway(int where)
        {
            var west = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
            // the block is the house: everything north of y = 10. It faces west, the house 1.3 m to its right
            var (repo, e, pool) = HullWorld(new Vector2(30f, 7.6f), west, new[] { new Vector3(30f, 7.6f, 0f), new Vector3(36f, -9f, 0f) });
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var people = where switch
            {
                0 => new[] { new Vector2(28f, 5.6f), new Vector2(31.5f, 5.4f), new Vector2(25f, 6.5f) },
                1 => new[] { new Vector2(27.2f, 6.2f), new Vector2(24f, 7.6f), new Vector2(29f, 4f) },
                _ => new[] { new Vector2(30f, 6.1f), new Vector2(26f, 8.2f) },
            };
            repo.RegisterComponent<Fdp.Toolkit.Civilians.CivilianState>();
            var crowd = new Entity[people.Length];
            for (int k = 0; k < people.Length; k++)   // onlookers, as the town has them: they move when they must
            {
                crowd[k] = StandingCar(repo, new Vector3(people[k], 0f));
                repo.SetComponent(crowd[k], VehiclePresets.GetPreset(VehicleClass.Pedestrian)); repo.SetAuthority<SimTransform>(crowd[k], true);
                repo.AddComponent(crowd[k], new EntityInfo { ForceId = ForceId.Neutral }); repo.AddComponent(crowd[k], new Fdp.Toolkit.Civilians.CivilianState());
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 90 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                foreach (var who in crowd)
                {
                    var mp = repo.GetComponent<SimTransform>(who).Position;
                    var d = new Vector2(mp.X, mp.Y) - new Vector2(t.Position.X, t.Position.Y);
                    float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                    nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                }
                var ft = repo.GetComponent<FrustrationTicks>(e);
                if (i % 120 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({t.Position.X:F1},{t.Position.Y:F1} {MathF.Atan2(f.Y, f.X) * 57.3f:F0}° r{ft.Recoveries} d{ft.RecoverDir} y{(float)ft.YieldingSeconds:F0})"));
            }
            bool there = repo.GetComponent<NavState>(e).HasArrived != 0;
            pool.Dispose(); repo.Dispose();
            Assert.True(nearest > 0.05f, $"it came {nearest:F2} m to somebody:" + log);
            Assert.True(there, "it never got away:" + log);
        }

        /// <summary>⭐⭐ <c>CE-13454</c> — somebody stands beside its front corner, clear of its straight way: it sets off past him. 📐 tut-119: such an onlooker held the loaded ambulance for good. 🔴 Red-proof: everybody ahead of its
        /// CENTRE counted ⇒ red.</summary>
        [Fact]
        public void CE13454_AManBesideItsFrontCorner_DoesNotHoldIt()
        {
            var (repo, e, pool) = HullWorld(new Vector2(0f, 0f), Quaternion.Identity, new[] { new Vector3(0f, 0f, 0f), new Vector3(60f, 0f, 0f) }, world: Street(6.4f));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var m = StandingCar(repo, new Vector3(2.5f, 1.4f, 0f)); repo.SetComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            for (int i = 0; i < 20 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++) { repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            float x = repo.GetComponent<SimTransform>(e).Position.X;
            pool.Dispose(); repo.Dispose();
            Assert.True(x > 50f, $"it stands at {x:F1}");
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13454</c> — a civilian vehicle ARRIVES, forward, and somebody stands in its path: on its line or beside it, in the open and between house fronts, one man or three abreast. It never touches him.
        /// 📌 ship's NOTE, pl-witness 105 s: an emergency vehicle driving in ran over an onlooker.
        /// </summary>
        [Theory]
        [InlineData(6.4f, 0f, 10f, 1)]
        [InlineData(6.4f, 0.6f, 10f, 1)]
        [InlineData(6.4f, 1.2f, 10f, 1)]
        [InlineData(4f, 0f, 10f, 1)]
        [InlineData(4f, 0.8f, 6f, 1)]
        [InlineData(3f, 0f, 6f, 1)]
        [InlineData(6.4f, 0f, 6f, 3)]
        [InlineData(4f, 0f, 10f, 3)]
        public void CE13454_Arriving_ItNeverRunsOverAManStandingInItsPath(float half, float manY, float speed, int men)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-20f, 0f), Quaternion.Identity, new[] { new Vector3(-20f, 0f, 0f), new Vector3(60f, 0f, 0f) }, startSpeed: speed, world: Street(half));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = speed; repo.SetComponent(e, nav);
            var at = new Vector2[men];
            for (int k = 0; k < men; k++)
            {
                at[k] = new Vector2(20f, manY + (k - (men - 1) * 0.5f) * 1.2f);
                var m = StandingCar(repo, new Vector3(at[k], 0f)); repo.SetComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 30 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                foreach (var a in at)
                {
                    var d = a - new Vector2(t.Position.X, t.Position.Y);
                    float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                    nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                }
                if (i % 30 == 0) log.Append(System.FormattableString.Invariant($" {i / 60f:F1}s({t.Position.X:F1},{t.Position.Y:F1} v{repo.GetComponent<VehicleState>(e).Speed:F1})"));
            }
            pool.Dispose(); repo.Dispose();
            Assert.True(nearest > 0.1f, $"it came {nearest:F2} m to a man:" + log);
        }

        /// <summary>⭐⭐ <c>CE-13438</c> — and driving on slowly past a parked one it does not run over a man who stands beyond it, in its way round.</summary>
        [Theory]
        [InlineData(20f, 3.5f)]
        [InlineData(23f, 3f)]
        [InlineData(26f, 1f)]
        [InlineData(40f, 0f)]
        public void CE13438_GoingRoundAParkedCar_ItNeverRunsOverAManStandingThere(float manX, float manY)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-10f, 0f), Quaternion.Identity, new[] { new Vector3(-10f, 0f, 0f), new Vector3(60f, 0f, 0f) }, startSpeed: 8f, world: Street(5f));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(e, car);
            repo.RegisterComponent<EntityInfo>(); repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var parked = StandingCar(repo, new Vector3(14f, 0f, 0f)); repo.SetComponent(parked, car);
            foreach (float side in new[] { 1f, -1f })
            {
                if (manY == 0f && side < 0f) break;
                var m = StandingCar(repo, new Vector3(manX, side * manY, 0f)); repo.SetComponent(m, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                repo.Tick(); spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                foreach (float side in new[] { 1f, -1f })
                {
                    var d = new Vector2(manX, side * manY) - new Vector2(t.Position.X, t.Position.Y);
                    float lx = MathF.Max(0f, MathF.Abs(Vector2.Dot(d, f)) - 2.95f), ly = MathF.Max(0f, MathF.Abs(d.X * f.Y - d.Y * f.X) - 1.1f);
                    nearest = MathF.Min(nearest, MathF.Sqrt(lx * lx + ly * ly));
                }
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s({t.Position.X:F1},{t.Position.Y:F1})"));
            }
            pool.Dispose(); repo.Dispose();
            Assert.True(nearest > 0.1f, $"it came {nearest:F2} m to a man:" + log);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> (Motion Domains §5f.3) — two cars on their own drives meet nose to nose in one lane of a street, standing or driving: one of them gives way and goes round, both get where they go, neither touches
        /// the other. 📌 The user, watching lc-showcase-square: the emergency vehicles "pile up … and never get free". Each was on its own drive, so neither was "parked" and both waited for good.
        /// 🔴 Red-proofs: the mutual block not told from a queue ⇒ all red · the one that waits drives on while the other is still before its nose ⇒ touched.
        /// </summary>
        [Theory]
        [InlineData(6.4f, 10f, 0f)]
        [InlineData(5f, 10f, 0f)]
        [InlineData(6.4f, 10f, 1.2f)]
        [InlineData(6.4f, 60f, 0f)]
        [InlineData(6.4f, 60f, 1.2f)]
        [InlineData(6.4f, 60f, 1.95f)]
        [InlineData(6.4f, 60f, 2.6f)]
        public void CE13434_TwoCarsNoseToNose_OneGivesWay_AndBothGetPast(float half, float apart, float beside)
        {
            float from = -0.5f * apart, to = 0.5f * apart, speed = apart > 20f ? 8f : 0f;
            var (repo, a, pool) = HullWorld(new Vector2(from, 0f), Quaternion.Identity, new[] { new Vector3(from, 0f, 0f), new Vector3(60f, 0f, 0f) }, startSpeed: speed, world: Street(half));
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.Length = 5.9f; car.Width = 2.2f;
            repo.SetComponent(a, car);
            repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationIntent>(); repo.RegisterComponent<Fdp.Toolkit.Navigation.NavigationStatus>();
            var nav = repo.GetComponent<NavState>(a); nav.TargetSpeed = 8f; repo.SetComponent(a, nav);
            var b = StandingCar(repo, new Vector3(to, beside, 0f));
            var west = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI);
            repo.SetComponent(b, car);
            repo.SetComponent(b, new SimTransform { Position = new Vector3(to, beside, 0f), Rotation = west });
            repo.SetComponent(b, new SimVelocity { Linear = new Vector3(-speed, 0f, 0f) });
            repo.SetComponent(b, new VehicleState { Speed = speed });
            repo.SetAuthority<SimTransform>(b, true);
            repo.AddComponent(b, new FrustrationTicks());
            repo.AddComponent(a, new Fdp.Toolkit.Physics.Components.PhysicsCollider { Radius = 1.2f, CollisionLayer = 1 });   // in the spatial hash: b sees it
            pool.RegisterTrajectoryWithKey(new[] { new Vector3(to, beside, 0f), new Vector3(-35f, beside, 0f) }, 12);
            nav.TrajectoryId = 12; nav.FinalDestination = new Vector3(-35f, beside, 0f); repo.SetComponent(b, nav);
            foreach (var e in new[] { a, b })
            {
                repo.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationIntent { Mode = Fdp.Toolkit.Navigation.NavigationMode.PathToPoint });
                repo.AddComponent(e, new Fdp.Toolkit.Navigation.NavigationStatus { Result = Fdp.Toolkit.Navigation.NavigationResult.InProgress });
            }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            bool touched = false; var log = new System.Text.StringBuilder();
            (Vector2 At, Vector2 Fwd) Pose(Entity e) { var t = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, t.Rotation); return (new Vector2(t.Position.X, t.Position.Y), Vector2.Normalize(new Vector2(f3.X, f3.Y))); }
            bool There(Entity e) => repo.GetComponent<NavState>(e).HasArrived != 0;
            int i = 0;
            for (; i < 60 * 60 && !(There(a) && There(b)); i++)
            {
                repo.Tick();   // the tick-start view each reads the other from is this tick's
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var (pa, fa) = Pose(a); var (pb, fb) = Pose(b);
                touched |= new CarKinem.Controllers.ParkedHull(pb, fb, 0.5f * car.Length, 0.5f * car.Width).Overlaps(pa, fa, car.Length, car.Width);
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" {i / 60}s(a {pa.X:F1},{pa.Y:F1} b {pb.X:F1},{pb.Y:F1}{(touched ? " TOUCHED" : "")})"));
            }
            bool both = There(a) && There(b);
            pool.Dispose(); repo.Dispose();
            Assert.False(touched, "they touched:" + log);
            Assert.True(both, "they never got past each other:" + log);
        }

        /// <summary>⭐ <c>CE-13369</c> — the car ahead is still on its own drive (a queue, a barrier): it waits behind it, room or not. 🔴 Red-proof: parked = standing ⇒ it overtakes the queue.</summary>
        [Fact]
        public void CE13369_ACarWaitingInItsOwnDrive_IsNotOvertaken()
        {
            var r = DrivePastParked(6f, 0f, queueing: true);
            Assert.True(!r.Touched && !r.Arrived && r.EndX < 17f && r.Slowest > -0.2f, "it did not wait its turn:" + r.Log);
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — the same, but the car ahead is a wreck its driver has left, its order still on: it is gone round. Undamaged and empty (most vehicles carry no modelled crew), or damaged with its driver in
        /// it: it is waited for. 📌 drone's NOTE, tut-119: the loaded ambulance stood behind the pickup that had rammed the other car for good. 🔴 Red-proofs: the rule dropped ⇒ row 1 · its damage or its crew not asked ⇒ rows 2, 3.</summary>
        [Theory]
        [InlineData(210, 0, true)]
        [InlineData(300, 0, false)]
        [InlineData(210, 1, false)]
        public void CE13434_AWreckItsDriverLeft_IsNoQueue(int health, int aboard, bool passes)
        {
            var r = DrivePastParked(6f, 0f, queueing: true, other: (health, aboard));
            Assert.False(r.Touched, "it touched it:" + r.Log);
            Assert.True(r.Arrived == passes, $"arrived {r.Arrived}:" + r.Log);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-18117</c> (R-4465; coordinator steer `2026-12-30`, ship owns it) — A VEHICLE STOPS BEHIND ONE STANDING ON ITS PATH, and is not slowed
        /// by one beside the lane. 📌 One defect in three places: the 2nd police car into the 1st (`ir-incident-medics` ~97 s), the ambulance into the
        /// standing police car (`ir-dispatch`), three police cars and an ambulance at 10 m/s (`lc-showcase-square`).
        /// ⭐ It rides in <c>CE-3457</c>'s own scan and envelope — an obstacle ahead is an obstacle ahead, animal or hull.
        /// 🔴 Red-proof: the vehicle arm removed ⇒ it drives through the standing car at speed.
        /// ⚠ NO animals in this world, deliberately: it also pins the widened gate (`_animals` alone made the brake vanish where there is no livestock).
        /// </summary>
        [Fact]
        public void CE18117_ACar_StopsBehindOneStandingOnItsPath_AndIsNotSlowedByOneBeside()
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 10f, startSpeed: 10f, vehicle: car);
            StandingCar(repo, new Vector3(45f, 0f, 0f));                               // on the line
            StandingCar(repo, new Vector3(20f, car.Width * 0.5f + 4f, 0f));            // beside it: passed at speed
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue, speedPastBeside = 0f; string info = "";
            for (int i = 0; i < 12 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var at = repo.GetComponent<SimTransform>(e).Position;
                float d = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(45f, 0f));
                if (d < closest) { closest = d; info = $"at ({at.X:F2},{at.Y:F2}) speed {repo.GetComponent<VehicleState>(e).Speed:F2} t {i / 60f:F2}"; }
                if (MathF.Abs(at.X - 20f) < 0.5f) speedPastBeside = repo.GetComponent<VehicleState>(e).Speed;
            }
            Assert.True(speedPastBeside > 7f, $"the car BESIDE the lane slowed it: {speedPastBeside:F2} m/s");
            Assert.True(closest > car.Length * 0.5f + 1.5f, $"⛔ it drove into the standing car: closest {closest:F2} m {info}");
            Assert.True(MathF.Abs(repo.GetComponent<VehicleState>(e).Speed) < 0.5f, $"it stands behind it: {repo.GetComponent<VehicleState>(e).Speed:F2} m/s {info}");
            repo.Dispose();
        }

        /// <summary>⭐⭐ <c>CE-18128</c> — an ambulance at 10 m/s on a line another stands beside, turned: its centre 3.1 m off the line, its tail in the lane. It brakes, goes round it and never touches it.
        /// Turned along the line at the same place it is clear of the lane: the one driving goes by without braking (the avoidance alone takes it to 7 m/s). 📐 lc-showcase-square, 365 s: into it at 10 m/s, 320 hp to 42, both.
        /// 🔴 Red-proof: the other judged by its centre alone ⇒ row 1 (touched).</summary>
        [Theory]
        [InlineData(45f, true)]
        [InlineData(135f, true)]
        [InlineData(0f, false)]
        public void CE18128_AStandingVehicleTurnedIntoTheLane_IsBrakedFor(float yawDeg, bool brakes)
        {
            var (repo, e, pool) = HullWorld(new Vector2(-20f, 0f), Quaternion.Identity, new[] { new Vector3(-20f, 0f, 0f), new Vector3(60f, 0f, 0f) }, startSpeed: 10f, world: Street(9f));
            var van = VehiclePresets.GetPreset(VehicleClass.PersonalCar); van.Length = 5.9f; van.Width = 2.2f;
            repo.SetComponent(e, van);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 10f; repo.SetComponent(e, nav);
            float yaw = yawDeg * MathF.PI / 180f;
            var at = new Vector2(20f, 3.1f);
            var other = StandingCar(repo, new Vector3(at, 0f));
            repo.SetComponent(other, van);
            repo.SetComponent(other, new SimTransform { Position = new Vector3(at, 0f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            var hull = new CarKinem.Controllers.ParkedHull(at, new Vector2(MathF.Cos(yaw), MathF.Sin(yaw)), 2.95f, 1.1f);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            bool touched = false; float slowest = float.MaxValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var p = new Vector2(tf.Position.X, tf.Position.Y); float v = repo.GetComponent<VehicleState>(e).Speed;
                bool now = hull.Overlaps(p, Vector2.Normalize(new Vector2(f3.X, f3.Y)), van.Length, van.Width);
                if (now && !touched) log.Append(System.FormattableString.Invariant($" TOUCHED at {i / 60f:F1}s ({p.X:F1},{p.Y:F1}) v {v:F1}"));
                touched |= now;
                if (p.X < 20f) slowest = MathF.Min(slowest, v);
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" ({p.X:F1},{p.Y:F1})"));
            }
            bool arrived = repo.GetComponent<NavState>(e).HasArrived == 1;
            pool.Dispose(); repo.Dispose();
            Assert.False(touched, "it touched the standing one:" + log);
            Assert.True(arrived, "it never got past it:" + log);
            if (brakes) Assert.True(slowest < 2f, $"it never braked, slowest {slowest:F1} m/s:" + log);
            else Assert.True(slowest > 5f, $"it slowed to {slowest:F1} m/s for one clear of the lane:" + log);
        }

        /// <summary>⭐⭐ <c>CE-18128</c> — a car at 10 m/s behind one driving 3 m/s the same way slows and follows it, never touching it; one coming the other way beside it does not slow it.
        /// 🔴 Red-proofs: <c>FollowSpeed</c> not asked ⇒ it drives into it · its direction test dropped ⇒ the oncoming one slows it.</summary>
        [Theory]
        [InlineData(3f, 0f, true)]
        [InlineData(-3f, 1.9f, false)]
        public void CE18128_ACar_FollowsASlowerOneAhead_NotOneComingTheOtherWay(float otherSpeed, float otherY, bool follows)
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 10f, startSpeed: 10f, vehicle: car);
            var other = StandingCar(repo, new Vector3(30f, otherY, 0f));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float gap = float.MaxValue, slowest = float.MaxValue;
            for (int i = 0; i < 6 * 60; i++)
            {
                var o = repo.GetComponent<SimTransform>(other); o.Position = new Vector3(30f + otherSpeed * i / 60f, otherY, 0f); repo.SetComponent(other, o);   // it is driven by the test
                repo.SetComponent(other, new SimVelocity { Linear = new Vector3(otherSpeed, 0f, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                float ahead = 30f + otherSpeed * i / 60f - repo.GetComponent<SimTransform>(e).Position.X;
                if (ahead > 0f) { gap = MathF.Min(gap, ahead - car.Length); if (ahead > car.Length + 1f) slowest = MathF.Min(slowest, repo.GetComponent<VehicleState>(e).Speed); }
            }
            float speed = repo.GetComponent<VehicleState>(e).Speed;
            repo.Dispose();
            if (follows) { Assert.True(gap > 0.5f, $"it came {gap:F2} m to it"); Assert.InRange(speed, 2f, 5f); }
            else Assert.True(slowest > 7f, $"the oncoming car slowed it to {slowest:F1} m/s");
        }

        /// <summary>⭐⭐ <c>CE-18128</c> — a civilian car standing at the kerb lets one that comes past at 8 m/s across its way pass first, then pulls out; one driving away from it does not hold it.
        /// 🔴 Red-proof: <c>PassesFirst</c> answers false ⇒ row 1 (they meet).</summary>
        [Theory]
        [InlineData(-1f, true)]
        [InlineData(1f, false)]
        public void CE18128_ACarPullingOut_LetsTheOnePassingGoFirst(float toward, bool waits)
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 6f, startSpeed: 0f, vehicle: car);
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var other = StandingCar(repo, new Vector3(5f, 0f, 0f));
            var south = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            bool met = false; float at1s = 0f;
            for (int i = 0; i < 6 * 60; i++)
            {
                float y = toward < 0f ? 16f - 8f * i / 60f : 6f + 8f * i / 60f;
                repo.SetComponent(other, new SimTransform { Position = new Vector3(5f, y, 0f), Rotation = south });
                repo.SetComponent(other, new SimVelocity { Linear = new Vector3(0f, 8f * toward, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                met |= new CarKinem.Controllers.ParkedHull(new Vector2(5f, y), -Vector2.UnitY, car.Length * 0.5f, car.Width * 0.5f).Overlaps(new Vector2(p.X, p.Y), Vector2.UnitX, car.Length, car.Width);
                if (i == 60) at1s = p.X;
            }
            float end = repo.GetComponent<SimTransform>(e).Position.X;
            repo.Dispose();
            Assert.False(met, "they met");
            Assert.True(end > 10f, $"it pulls out in the end (x {end:F1})");
            if (waits) Assert.True(at1s < 0.3f, $"it waits (x {at1s:F2} after 1 s)"); else Assert.True(at1s > 0.3f, $"nothing holds it (x {at1s:F2} after 1 s)");
        }

        /// <summary>⭐⭐⭐ <c>CE-18128</c> — giving way is never undone by the avoidance: close behind a car at a walk, the avoidance's push (a speed of its own, 10 m/s and more) must not drive it on.
        /// 📐 <c>ir-dispatch</c>, 102 s: ordered to brake, the ambulance sped up from 3 to 5 m/s into the one ahead. 🔴 Red-proof: <c>yieldCap</c> not set ⇒ it speeds up.</summary>
        [Fact]
        public void CE18128_TheAvoidance_NeverUndoesTheGiveWay()
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar); car.AvoidanceRadius = 4f;
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 12f, startSpeed: 1f, vehicle: car);
            var lead = StandingCar(repo, Vector3.Zero);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float fastest = 0f;
            for (int i = 0; i < 40; i++)   // later it has swung out beside it and may pass
            {
                repo.SetComponent(lead, new SimTransform { Position = new Vector3(car.Length + 2f + i / 60f, 0.6f, 0f), Rotation = SimMath.FacingEast });
                repo.SetComponent(lead, new SimVelocity { Linear = new Vector3(1f, 0f, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                fastest = MathF.Max(fastest, repo.GetComponent<VehicleState>(e).Speed);
            }
            repo.Dispose();
            Assert.True(fastest < 2f, $"it sped up to {fastest:F1} m/s behind one at 1 m/s");
        }

        /// <summary>⭐ <c>CE-18128</c> — a stream of cars across its way that never ends: it waits a few seconds, then edges out. 🔴 Red-proof: PatienceSeconds 1e9 ⇒ it stands there for good.</summary>
        [Fact]
        public void CE18128_AStreamThatNeverEnds_HoldsItAFewSecondsOnly()
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 6f, startSpeed: 0f, vehicle: car);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(BlockWorld));
            repo.RegisterComponent<FrustrationTicks>(); repo.AddComponent(e, new FrustrationTicks());
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var other = StandingCar(repo, new Vector3(5f, 0f, 0f));
            var south = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2f);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float at3 = 0f, at12 = 0f;
            for (int i = 0; i < 12 * 60; i++)
            {
                float y = 16f - 8f * (i / 60f % 1.5f);   // the next one follows 12 m behind
                repo.SetComponent(other, new SimTransform { Position = new Vector3(5f, y, 0f), Rotation = south });
                repo.SetComponent(other, new SimVelocity { Linear = new Vector3(0f, -8f, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                at12 = repo.GetComponent<SimTransform>(e).Position.X;
                if (i == 3 * 60) at3 = at12;
            }
            repo.Dispose();
            Assert.True(at3 < 0.5f, $"it waits (x {at3:F2} after 3 s)");
            Assert.True(at12 > 3f, $"and edges out (x {at12:F2} after 12 s)");
        }

        /// <summary>⭐⭐ <c>CE-18137</c> — an ambulance ordered off while a man stands at its rear doors stands until he has stepped clear, then drives; a man beside it does not hold it, nor does a man aboard.
        /// 📐 lc-showcase-square, 317 s: it drove off over the paramedic who had just loaded it. 🔴 Red-proof: <c>SomeoneAtIt</c> not asked ⇒ row 1.</summary>
        [Theory]
        [InlineData(-2.44f, 0.45f, false, true)]
        [InlineData(-1f, 2.5f, false, false)]
        [InlineData(-2.44f, 0.45f, true, false)]
        public void CE18137_AnAmbulance_DoesNotSetOff_WithAManAtItsDoors(float along, float side, bool aboard, bool waits)
        {
            var van = VehiclePresets.GetPreset(VehicleClass.PersonalCar); van.Length = 5.9f; van.Width = 2.2f;
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 8f, startSpeed: 0f, vehicle: van);
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            float x0 = repo.GetComponent<SimTransform>(e).Position.X, y0 = repo.GetComponent<SimTransform>(e).Position.Y;
            var man = StandingCar(repo, new Vector3(x0 + along, y0 + side, 0f)); repo.SetComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            if (aboard) { repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(); repo.AddComponent(man, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = e }); }
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            void Drive(float seconds) { for (int i = 0; i < seconds * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); } }
            Drive(8f);
            float moved = repo.GetComponent<SimTransform>(e).Position.X - x0;
            repo.SetComponent(man, new SimTransform { Position = new Vector3(x0 + along - 2f, y0 + side, 0f), Rotation = SimMath.FacingEast });   // he steps clear
            Drive(4f);
            float then = repo.GetComponent<SimTransform>(e).Position.X - x0;
            repo.Dispose();
            if (waits) Assert.True(moved < 0.05f, $"it moved {moved:F2} m with a man at its doors"); else Assert.True(moved > 5f, $"it moved {moved:F1} m only");
            Assert.True(then > 5f, $"and it drives on once he is clear ({then:F1} m)");
        }

        /// <summary>⭐⭐ <c>CE-18137</c> — an ambulance turns off to its left while a man stands beside its right rear: it pulls straight on until its tail is past him, then turns; it never touches him.
        /// 📐 lc-showcase-square, 322 s: its tail swung over the paramedic. 🔴 Red-proof: <c>SwingsOverSomeone</c> not asked ⇒ red.</summary>
        [Theory]
        [InlineData(-2.7f, -1.4f)]
        [InlineData(-1.5f, -1.4f)]
        public void CE18137_ATurningAmbulance_DoesNotSwingItsTailOverAMan(float along, float side)
        {
            var (repo, e, pool) = HullWorld(Vector2.Zero, Quaternion.Identity, new[] { Vector3.Zero, new Vector3(3f, 5f, 0f), new Vector3(0f, 14f, 0f), new Vector3(0f, 24f, 0f) }, world: Street(90f));
            var van = VehiclePresets.GetPreset(VehicleClass.PersonalCar); van.Length = 5.9f; van.Width = 2.2f; van.WheelBase = 3.54f;
            repo.SetComponent(e, van);
            var nav = repo.GetComponent<NavState>(e); nav.TargetSpeed = 8f; repo.SetComponent(e, nav);
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            repo.AddComponent(e, new EntityInfo { ForceId = ForceId.Neutral });
            var at = new Vector2(along, side);
            var man = StandingCar(repo, new Vector3(at, 0f)); repo.SetComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool); float deepest = float.MinValue; var log = new System.Text.StringBuilder();
            for (int i = 0; i < 40 * 60 && repo.GetComponent<NavState>(e).HasArrived == 0; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var tf = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var d = at - new Vector2(tf.Position.X, tf.Position.Y); var f = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                deepest = MathF.Max(deepest, MathF.Min(2.95f - MathF.Abs(Vector2.Dot(d, f)), 1.1f - MathF.Abs(d.X * f.Y - d.Y * f.X)));
                if (i % 60 == 0) log.Append(System.FormattableString.Invariant($" ({tf.Position.X:F1},{tf.Position.Y:F1})"));
            }
            bool arrived = repo.GetComponent<NavState>(e).HasArrived == 1;
            pool.Dispose(); repo.Dispose();
            Assert.True(deepest < -0.2f, $"it moved within {-deepest:F2} m of him:" + log);
            Assert.True(arrived, "drives on: it never got away:" + log);
        }

        /// <summary>⭐⭐ <c>CE-18127</c> — a civilian car stands for a man walking across its lane and drives on once he is over; a man walking along beside it does not stop it; a combat vehicle does not yield.
        /// 🔴 Red-proofs: <c>PersonCrossing</c> not asked ⇒ row 1 · its side test dropped ⇒ row 2 · the civilian test dropped ⇒ row 3.</summary>
        [Theory]
        [InlineData(1, true, true)]
        [InlineData(1, false, false)]
        [InlineData(0, true, false)]
        public void CE18127_ACivilianCar_StandsForAManCrossing(int neutral, bool crosses, bool yields)
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 8f, startSpeed: 8f, vehicle: car);
            if (!repo.IsComponentTypeRegistered<EntityInfo>()) repo.RegisterComponent<EntityInfo>();
            repo.AddComponent(e, new EntityInfo { ForceId = neutral != 0 ? ForceId.Neutral : ForceId.Friend });
            var man = StandingCar(repo, new Vector3(25f, 0f, 0f)); repo.SetComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float nearest = float.MaxValue, slowest = float.MaxValue;
            for (int i = 0; i < 10 * 60; i++)
            {
                float t = i / 60f;
                var at = crosses ? new Vector3(25f, -5f + 1.4f * t, 0f) : new Vector3(25f + 1.4f * t, -4f, 0f);
                var o = repo.GetComponent<SimTransform>(man); o.Position = at; repo.SetComponent(man, o);
                repo.SetComponent(man, new SimVelocity { Linear = crosses ? new Vector3(0f, 1.4f, 0f) : new Vector3(1.4f, 0f, 0f) });
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var p = repo.GetComponent<SimTransform>(e).Position;
                nearest = MathF.Min(nearest, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(at.X, at.Y)));
                if (p.X < 25f) slowest = MathF.Min(slowest, repo.GetComponent<VehicleState>(e).Speed);
            }
            float end = repo.GetComponent<SimTransform>(e).Position.X;
            repo.Dispose();
            if (yields) { Assert.True(slowest < 1f, $"it slowed to {slowest:F1} m/s only"); Assert.True(nearest > car.Length * 0.5f + 0.3f, $"{nearest:F2} m from him"); Assert.True(end > 30f, $"and drives on (x {end:F1})"); }
            else Assert.True(slowest > 4f, $"it slowed to {slowest:F1} m/s");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3457</c> (P5, the bug queue; Animals AR-17) — a car driving its path at 8 m/s YIELDS to a cow standing in its lane: it slows and stands
        /// short of it (never touches it), and drives on once the cow has moved off; a cow BESIDE the lane does not slow it. 📌 Before, a vehicle drove at
        /// full speed into a herd (ua-animal-herd-road: only the herd's own fear cleared the lane). 🔴 Red-proof: drop the yield cap ⇒ the car runs into the cow.
        /// </summary>
        [Fact]
        public void CE3457_ACar_YieldsToACowInItsLane_DrivesOnWhenItHasGone_NeverSlowsForOneBeside()
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 8f, startSpeed: 8f, vehicle: car);
            var cow = Cow(repo, new Vector3(40f, 0f, 0f));
            var beside = Cow(repo, new Vector3(20f, car.Width * 0.5f + 3f, 0f));   // off the lane: passed at speed
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool);
            float closest = float.MaxValue, speedPastBeside = 0f; string closestInfo = "";
            for (int i = 0; i < 10 * 60; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                var at = repo.GetComponent<SimTransform>(e).Position;
                float dNow = Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(40f, 0f));
                if (dNow < closest) { closest = dNow; closestInfo = $"at ({at.X:F2},{at.Y:F2}) speed {repo.GetComponent<VehicleState>(e).Speed:F2} t {i / 60f:F2}"; }
                if (MathF.Abs(at.X - 20f) < 0.5f) speedPastBeside = repo.GetComponent<VehicleState>(e).Speed;
            }
            Assert.True(speedPastBeside > 6f, $"the cow beside the lane slowed it: {speedPastBeside:F2} m/s");
            Assert.True(closest > car.Length * 0.5f + 1.5f, $"it came {closest:F2} m from the cow (its half-length {car.Length * 0.5f:F2}) {closestInfo}");
            Assert.True(MathF.Abs(repo.GetComponent<VehicleState>(e).Speed) < 0.3f, "it stands for the cow");
            var moved = repo.GetComponent<SimTransform>(cow); moved.Position = new Vector3(40f, 15f, 0f); repo.SetComponent(cow, moved);   // the cow wanders off
            for (int i = 0; i < 8 * 60; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X > 55f, $"it drove on: x={repo.GetComponent<SimTransform>(e).Position.X:F1}");
            repo.Dispose();
        }

        /// <summary>
        /// ⭐ <c>CE-18059</c> (decided by the coordinator, `2026-12-26`) — A COW THAT NEVER LEAVES: the car yields (stands short of it) for <c>NudgeAfterSeconds</c>, then NUDGES on at a
        /// walk (≤ 1 m/s, whatever its avoidance asks); it steers round the cow or <see cref="Fdp.Toolkit.Motion.VehicleImpactSystem"/> pushes it aside — never over it, no strike, no crush — and drives on past it.
        /// 🔴 Red-proof: the nudge removed ⇒ it stands for ever (x stays short of the cow).
        /// </summary>
        [Fact]
        public void CE18059_ACarYieldingToACowThatNeverLeaves_NudgesOnAtAWalk_AndPushesItAsideUnhurt()
        {
            var car = VehiclePresets.GetPreset(VehicleClass.PersonalCar);
            var (repo, e, pool) = TrajectoryWorld(targetSpeed: 8f, startSpeed: 8f, vehicle: car);
            repo.RegisterComponent<FrustrationTicks>();
            repo.AddComponent(e, new FrustrationTicks());
            repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            repo.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            var cow = Cow(repo, new Vector3(40f, 0f, 0f));
            repo.AddComponent(cow, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            repo.SetAuthority<SimTransform>(cow, true);
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(pool); var impact = new Fdp.Toolkit.Motion.VehicleImpactSystem();
            float fastestNudging = 0f; int hits = 0, overlapped = 0; float standAt7 = -1f;
            for (int i = 0; i < 30 * 60; i++)
            {
                var gt = repo.GetSingletonUnmanaged<GlobalTime>(); gt.TotalTime = i / 60.0; gt.DeltaTime = 1f / 60f; repo.SetSingletonUnmanaged(gt);
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); impact.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers(); foreach (var _ in repo.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) hits++;
                var ft = repo.GetComponent<FrustrationTicks>(e);
                if (i == 7 * 60) standAt7 = MathF.Abs(repo.GetComponent<VehicleState>(e).Speed);
                if (ft.YieldingToAnimal != 0 && (float)ft.YieldingSeconds >= CarKinematicsSystem.NudgeAfterSeconds) fastestNudging = MathF.Max(fastestNudging, MathF.Abs(repo.GetComponent<VehicleState>(e).Speed));
                var ct = repo.GetComponent<SimTransform>(e); var f3 = Vector3.Transform(Vector3.UnitX, (Quaternion)ct.Rotation); var fw = Vector2.Normalize(new Vector2(f3.X, f3.Y));
                var rel = new Vector2(repo.GetComponent<SimTransform>(cow).Position.X - ct.Position.X, repo.GetComponent<SimTransform>(cow).Position.Y - ct.Position.Y);
                if (MathF.Abs(Vector2.Dot(rel, fw)) < car.Length * 0.5f && MathF.Abs(rel.X * fw.Y - rel.Y * fw.X) < car.Width * 0.5f) overlapped++;
            }
            Assert.True(standAt7 >= 0f && standAt7 < 0.3f, $"it first stands for the cow: {standAt7:F2} m/s at 7 s");
            Assert.True(fastestNudging > 0.3f && fastestNudging <= CarKinematicsSystem.NudgeMps + 0.05f, $"then nudges at a walk: {fastestNudging:F2} m/s");
            Assert.True(repo.GetComponent<SimTransform>(e).Position.X > 46f, $"and drives on past it: x={repo.GetComponent<SimTransform>(e).Position.X:F1}");
            Assert.Equal(0, overlapped);   // never over the cow: pushed aside or steered round
            Assert.Equal(0, hits);         // no strike, no crush
            Assert.Equal(100f, repo.GetComponent<Fdp.Toolkit.Combat.Components.Health>(cow).Current);
            repo.Dispose();
        }

        // ── ⭐⭐ CE-13003 (MF-1a SL-1…SL-3, D-1; 📄 docs/DESIGN_Terrain_Height.md §10) — a man feels the grade: Tobler's speed, a scramble, never above 45° ──

        /// <summary>A 1 m grid, flat for y ≤ 0 and rising northwards at <paramref name="degrees"/> beyond (z = tan θ · y).</summary>
        private static Fdp.Toolkit.Terrain.TerrainWorld Incline(float degrees)
        {
            int n = 201; var h = new float[n * n]; float tan = MathF.Tan(degrees * MathF.PI / 180f);
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) h[r * n + c] = MathF.Max(0f, r - 100f) * tan;
            return new Fdp.Toolkit.Terrain.TerrainWorld { Name = "incline", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f),
                Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(-100f), 1f, n, n, h) };
        }

        /// <summary>A man at (0, <paramref name="startY"/>) on <paramref name="world"/>'s ground, sent north at <paramref name="speed"/>; walks <paramref name="seconds"/>, returns where he got.</summary>
        private static Vector3 WalkNorth(Fdp.Toolkit.Terrain.TerrainWorld world, float startY, float speed, float seconds, bool manual = false)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, manual ? new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f, Yaw = MathF.PI / 2f } : null);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            repo.SetComponent(e, new SimTransform { Position = new Vector3(0f, startY, world.GroundHeightAt(0f, startY)), Rotation = SimMath.FacingNorth });
            if (!manual) repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(0f, 90f, 0f), TargetSpeed = speed, ArrivalRadius = 0.3f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            int frames = (int)(seconds * 60f);
            for (int i = 0; i < frames; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            var at = repo.GetComponent<SimTransform>(e).Position;
            repo.Dispose();
            return at;
        }

        /// <summary>⭐ SL-1 — Tobler, relative to the flat: fastest a touch downhill, 0.54 at 10°, 0.20 at 25°, the scramble floor from 35°; never above the wanted speed.</summary>
        [Fact]
        public void CE13003_SlopeSpeed_IsTobler_RelativeToTheFlat_FlooredAtTheScramble()
        {
            static float G(float deg) => MathF.Tan(deg * MathF.PI / 180f);
            Assert.Equal(2f, global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, 0f), 3);
            Assert.Equal(2f, global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(-2.9f)), 3);                // the fastest grade: no faster than wanted
            Assert.InRange(global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(10f)) / 2f, 0.50f, 0.58f);
            Assert.InRange(global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(25f)) / 2f, 0.18f, 0.22f);
            Assert.True(global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(-25f)) < global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(-10f)));   // a steep descent is slower too
            Assert.Equal(global::CarKinem.Controllers.HumanGait.ScrambleSpeed, global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, G(40f)), 3);
            Assert.Equal(0.2f, global::CarKinem.Controllers.HumanGait.SlopeSpeed(0.2f, G(40f)), 3);               // a slower wish is kept
            Assert.False(global::CarKinem.Controllers.HumanGait.SteeperThanWalkable(G(44f)));
            Assert.True(global::CarKinem.Controllers.HumanGait.SteeperThanWalkable(G(46f)));
        }

        /// <summary>
        /// ⭐ SL-1/SL-2 — up a 20° hill a man sent at 2 m/s keeps Tobler's share (~0.3), and on the flat all of it. 📐 PROBES_Trench_Slope Q2: 2.0 m/s on 0° and 25°.
        /// 🔴 Red-proof: no SlopeSpeed in the person's target ⇒ he climbs ~2 m/s.
        /// </summary>
        [Fact]
        public void CE13003_AManSentUpA20DegreeHill_KeepsToblersShare_OnTheFlatAllOfIt()
        {
            var flat = WalkNorth(Incline(20f), -60f, 2f, 10f);
            Assert.InRange(flat.Y - -60f, 17f, 20.5f);                               // ~2 m/s on the flat
            var hill = WalkNorth(Incline(20f), 5f, 2f, 10f);
            float speed = (hill.Y - 5f) / 10f;
            float tobler = global::CarKinem.Controllers.HumanGait.SlopeSpeed(2f, MathF.Tan(20f * MathF.PI / 180f));
            Assert.InRange(speed, tobler * 0.85f, tobler * 1.1f);
            Assert.Equal(hill.Y * MathF.Tan(20f * MathF.PI / 180f), hill.Z, 1);      // on the hillside
        }

        /// <summary>
        /// ⭐ SL-1/SL-3 — a 40° bank is scrambled at 0.3 m/s; a 50° one is never climbed: he stops at its foot — sent by the AI or driven by an operator (FinishMove, CE-3173).
        /// 🔴 Red-proof: no slope rule in FinishMove ⇒ he walks up the 50° bank.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13003_A40DegreeBankIsScrambled_A50DegreeOneNeverClimbed(bool manual)
        {
            var scramble = WalkNorth(Incline(40f), 2f, 2f, 10f, manual);
            Assert.InRange(scramble.Y - 2f, 2f, 3.5f);                               // ~0.3 m/s up 40°
            var wall = WalkNorth(Incline(50f), -3f, 2f, 10f, manual);
            Assert.InRange(wall.Y, -1f, 0.6f);                                       // at the foot of the 50° slope
            Assert.True(wall.Z < 0.6f, $"he must not climb it: z {wall.Z:F2}");
        }

        /// <summary>⭐ SL-3 — a man already on ground steeper than 45° (spawned there) may step DOWN off it: the rule never pins him. 🔴 Red-proof: drop the
        /// downhill clause ⇒ he stands on the 50° slope for good.</summary>
        [Fact]
        public void CE13003_AManOnSteepGround_MayStepOffIt()
        {
            var w = Incline(50f);
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(w);
            repo.SetComponent(e, new SimTransform { Position = new Vector3(0f, 3f, w.GroundHeightAt(0f, 3f)), Rotation = SimMath.FromYaw(-MathF.PI / 2f) });
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(0f, -10f, 0f), TargetSpeed = 1.5f, ArrivalRadius = 0.3f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < 1500; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            Assert.True(repo.GetComponent<SimTransform>(e).Position.Y < 0f, $"he came down: y {repo.GetComponent<SimTransform>(e).Position.Y:F2}");
            repo.Dispose();
        }

        // ── ⭐⭐ CE-13004…13006 / CE-13011 (MF-1 B-2 VG-3/VG-4, B-2a VG-6; 📄 docs/DESIGN_Terrain_Height.md §10.1) — a hull feels the grade and rests on the ground ──

        /// <summary>A <paramref name="cls"/> hull at (0, <paramref name="startY"/>) on <paramref name="world"/>, sent north at <paramref name="speed"/> (or driven
        /// full ahead by an operator); after <paramref name="seconds"/> returns where it is and its pitch / roll (degrees, from its rotation).</summary>
        private static (Vector3 At, float PitchDeg, float RollDeg, float MaxPitchStepDeg) DriveNorth(Fdp.Toolkit.Terrain.TerrainWorld world, VehicleClass cls,
            float startY, float speed, float seconds, bool manual = false, float maxClimb = 0f)
        {
            var (repo, e) = ManualWorld(cls, manual ? new Fdp.Toolkit.Navigation.ManualDrive { Forward = 1f } : null);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            var p = repo.GetComponent<VehicleParams>(e); p.MaxClimbDegrees = maxClimb; repo.SetComponent(e, p);
            repo.SetComponent(e, new SimTransform { Position = new Vector3(0f, startY, world.GroundHeightAt(0f, startY)), Rotation = SimMath.FacingNorth });
            if (!manual) repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(0f, 95f, 0f), TargetSpeed = speed, ArrivalRadius = 1f });
            var spatial = new SpatialHashSystem();
            var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            float lastPitch = 0f, maxStep = 0f;
            int frames = (int)(seconds * 60f);
            for (int i = 0; i < frames; i++)
            {
                spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f);
                float pitchNow = MathF.Asin(Math.Clamp(Vector3.Transform(Vector3.UnitX, repo.GetComponent<SimTransform>(e).Rotation).Z, -1f, 1f));
                if (i > 0) maxStep = MathF.Max(maxStep, MathF.Abs(pitchNow - lastPitch));
                lastPitch = pitchNow;
            }
            var tf = repo.GetComponent<SimTransform>(e);
            var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation); var l3 = Vector3.Transform(Vector3.UnitY, tf.Rotation);
            float pitch = MathF.Asin(Math.Clamp(f3.Z, -1f, 1f));
            float roll = MathF.Asin(Math.Clamp(l3.Z / MathF.Cos(pitch), -1f, 1f));
            repo.Dispose();
            const float D = 180f / MathF.PI;
            return (tf.Position, pitch * D, roll * D, maxStep * D);
        }

        /// <summary>⭐ VG-2/VG-3 — the grade table: by class (tank 30, truck 25, car 20, bus 15), authored wins; the speed falls with sin θ to a crawl at the rating.</summary>
        [Fact]
        public void CE13005_TheGradeTable_ByClassAuthoredWins_SpeedFallsToACrawl()
        {
            Assert.Equal(30f, global::CarKinem.Controllers.VehicleGrade.ClimbOf(VehiclePresets.GetPreset(VehicleClass.Tank)));
            Assert.Equal(25f, global::CarKinem.Controllers.VehicleGrade.ClimbOf(VehiclePresets.GetPreset(VehicleClass.Truck)));
            Assert.Equal(20f, global::CarKinem.Controllers.VehicleGrade.ClimbOf(VehiclePresets.GetPreset(VehicleClass.PersonalCar)));
            Assert.Equal(15f, global::CarKinem.Controllers.VehicleGrade.ClimbOf(VehiclePresets.GetPreset(VehicleClass.Bus)));
            var authored = VehiclePresets.GetPreset(VehicleClass.PersonalCar); authored.MaxClimbDegrees = 27f;
            Assert.Equal(27f, global::CarKinem.Controllers.VehicleGrade.ClimbOf(authored));
            static float G(float deg) => MathF.Tan(deg * MathF.PI / 180f);
            Assert.Equal(1f, global::CarKinem.Controllers.VehicleGrade.SpeedFactor(0f, 30f), 3);
            Assert.InRange(global::CarKinem.Controllers.VehicleGrade.SpeedFactor(G(19f), 30f), 0.33f, 0.37f);     // the probe's M1 on 19°: 1 − sin19/sin30
            Assert.Equal(global::CarKinem.Controllers.VehicleGrade.Crawl, global::CarKinem.Controllers.VehicleGrade.SpeedFactor(G(30f), 30f), 3);
            Assert.True(global::CarKinem.Controllers.VehicleGrade.SpeedFactor(G(-20f), 30f) < 1f && global::CarKinem.Controllers.VehicleGrade.SpeedFactor(G(-20f), 30f) >= global::CarKinem.Controllers.VehicleGrade.DescentFloor);
            Assert.True(global::CarKinem.Controllers.VehicleGrade.Beyond(G(26f), 25f));
            Assert.False(global::CarKinem.Controllers.VehicleGrade.Beyond(G(-40f), 25f));                        // downhill is never "beyond"
        }

        /// <summary>⭐ VG-3 — a tank sent at 8 m/s up 19° keeps ~1/3 of it (8 m/s on the flat). 📐 PROBES_Trench_Slope Q3: 7.9–8.0 m/s on 15–19°.
        /// 🔴 Red-proof: no SpeedFactor in the hull's target ⇒ 8 m/s up the hill. ⭐ CE-13013 — the same for an OPERATOR on full throttle (the engine does not
        /// know who drives); 🔴 no grade on his top speeds ⇒ the hill run keeps the flat's speed.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13004_ATankSentUp19Degrees_KeepsAThird_OnTheFlatAll(bool manual)
        {
            var flat = DriveNorth(Incline(19f), VehicleClass.Tank, -80f, 8f, 6f, manual);
            var hill = DriveNorth(Incline(19f), VehicleClass.Tank, 5f, 8f, 6f, manual);
            float flatSpeed = (flat.At.Y + 80f) / 6f, hillSpeed = (hill.At.Y - 5f) / 6f;
            Assert.True(flatSpeed > 5f, $"flat {flatSpeed:F2} m/s");
            // ⚠ an operator starts from a standstill on full throttle: the flat run spends its 6 s accelerating (its mean is under the top) while the
            //   hill's slowed cap is reached early ⇒ his ratio reads higher (📐 0.58); with no grade on his top speeds both runs accelerate alike (≈ 1)
            Assert.InRange(hillSpeed / flatSpeed, 0.2f, manual ? 0.7f : 0.5f);
        }

        /// <summary>
        /// ⭐ VG-4 (CE-13006) — a car (20°) never climbs 25°, sent by the AI or driven full ahead by an operator; a tank (30°) does. 🔴 Red-proof: no limit in
        /// FinishMove ⇒ the car drives up the 25° slope.
        /// </summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void CE13006_ACarNeverClimbsPastItsGrade_OnOrOffAPath_ATankDoes(bool manual)
        {
            var car = DriveNorth(Incline(25f), VehicleClass.PersonalCar, -12f, 6f, 12f, manual);
            Assert.True(car.At.Z < 1.5f, $"the car must stop at the foot: z {car.At.Z:F2}, y {car.At.Y:F1}");
            var tank = DriveNorth(Incline(25f), VehicleClass.Tank, -12f, 6f, 20f, manual);
            Assert.True(tank.At.Z > 3f, $"the tank climbs 25°: z {tank.At.Z:F2}");
        }

        /// <summary>
        /// ⭐ VG-6 (CE-13011) — on a 15° hill a hull pitches with the ground (within 2°), on the flat it stays level, and its pitch never steps faster than
        /// HullTiltRadPerS. 🔴 Red-proof: heading-only rotation ⇒ pitch 0 on the hill.
        /// </summary>
        [Fact]
        public void CE13011_AHullPitchesWithTheGround_LevelOnTheFlat_EasedLikeASuspension()
        {
            var hill = DriveNorth(Incline(15f), VehicleClass.Tank, 10f, 2f, 4f);
            Assert.InRange(hill.PitchDeg, 13f, 17f);
            Assert.InRange(MathF.Abs(hill.RollDeg), 0f, 1f);
            Assert.True(hill.MaxPitchStepDeg <= CarKinematicsSystem.HullTiltRadPerS * 180f / MathF.PI / 60f + 0.01f, $"pitch stepped {hill.MaxPitchStepDeg:F3}° in a frame");
            var flat = DriveNorth(Incline(15f), VehicleClass.Tank, -80f, 2f, 4f);
            Assert.InRange(flat.PitchDeg, -0.5f, 0.5f);
        }

        private static bool CarKem_MayBreak(EntityRepository repo, Entity e)
            => CarKinem.Controllers.HullBreakGate.MayBreak(repo, e, repo.GetComponent<NavState>(e));
    
        /// <summary>
        /// ⭐⭐ <c>CE-3589</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14.4 B-6) — a man walking off a trench's boards through a BUNKER's door (CE-13045: its approach boards, the
        /// dug floor) is not held on the threshold by CE-13003's slope rule: there the V's side lies ≤ 0.15 m under his boards (he reads "on the ground") and the grade sampled ±0.5 m
        /// across it is ~70°, but his step is LEVEL — it climbs nothing. 🔴 Red-proof: the refusal reading the CENTRED grade (as before) ⇒ he stops at y 0.94 (measured: the door wall at 1.0).
        /// </summary>
        [Theory]
        [InlineData(0f)]
        [InlineData(0.2f)]
        public void CE3589_AWalkerOffTheBoardsThroughABunkersDoor_IsNotHeldOnTheThreshold(float x0)
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "solid-yard"));
            int n = 201; var h = new float[n * n]; Array.Fill(h, 2f);
            var flat = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(-100f), 1f, n, n, h) };
            var trench = Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, new Vector2(-30, 0), new[] { new Vector2(-30, 0), new Vector2(30, 0) }, flat, assets, Array.Empty<string?>());
            var bunker = Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "bk", Fdp.Toolkit.Terrain.DitchPresets.Bunker, 180f, 0f, 1, new Vector2(0, 2.7f), new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = Fdp.Toolkit.Terrain.OverlayExpansion.WorldDocument(flat, trench.Concat(bunker).ToList()).ToJsonString();
            var ov = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(doc, flat.Name, assets, flat); ov.AttachOverlayJson(doc);
            var world = Fdp.Toolkit.Terrain.TerrainWorldMerge.Merge(flat, ov);
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            repo.SetComponent(e, new SimTransform { Position = new Vector3(x0, 0f, 0.5f), Rotation = SimMath.FacingNorth });   // on the boards (ground 2.0, boards 0.5)
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = new Vector3(x0, 3.5f, 0.5f), TargetSpeed = 1.5f, ArrivalRadius = 0.2f });
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < 240; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            var at = repo.GetComponent<SimTransform>(e).Position;
            repo.Dispose();
            Assert.True(at.Y > 2f, $"he walks in onto the bunker's floor (the door wall's inner face at 1.4): {at}");
            Assert.InRange(at.Z, 0.45f, 0.6f);
        }
        /// <summary>
        /// ⭐⭐ <c>CE-2636</c> (📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md VT-2 / §10 VT-16; Trench Fighting §5a) — a man ON a V trench's BOARDS walks along them, round a
        /// bend: the boards are a slab floor, and CE-13003's 45° rule read the heightfield UNDER them (the V's cut). 📐 front-trench-defend's geometry, moved to the origin: the zig-zag
        /// (−15,−10) → (0,0) → (15,−10), man 0's bay 8 m short of the bend (6.66,−4.44) and his post past it (−4.7,−3.1) — he read GroundGrade.Ahead −2.15 and never moved
        /// (860 refusals in 15 s). 🔴 Red-proof: the boards exemption dropped ⇒ he stays in his bay.
        /// </summary>
        [Fact]
        public void CE2636_AManOnATrenchsBoards_WalksRoundTheBend()
        {
            var assets = Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "solid-yard"));
            int n = 201; var h = new float[n * n]; Array.Fill(h, 2f);
            var flat = new Fdp.Toolkit.Terrain.TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(-100f), 1f, n, n, h) };
            var trench = Fdp.Toolkit.Terrain.FeatureExpander.OfKind(Fdp.Toolkit.Terrain.TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, new Vector2(-15, -10), new[] { new Vector2(-15, -10), new Vector2(0, 0), new Vector2(15, -10) }, flat, assets, Array.Empty<string?>());
            string doc = Fdp.Toolkit.Terrain.OverlayExpansion.WorldDocument(flat, trench.ToList()).ToJsonString();
            var ov = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(doc, flat.Name, assets, flat); ov.AttachOverlayJson(doc);
            var world = Fdp.Toolkit.Terrain.TerrainWorldMerge.Merge(flat, ov);
            var bay = new Vector2(6.66f, -4.44f);
            var start = new Vector3(bay, Fdp.Toolkit.Terrain.FightingPositions.BoardZ(world, bay));
            // the path a navmesh gives along the trench: his bay → the bend → his post (the boards' centre line); the walker follows each leg straight
            var bend = new Vector3(0f, 0f, Fdp.Toolkit.Terrain.FightingPositions.BoardZ(world, Vector2.Zero));
            var mid = WalkIn(world, start, bend, ticks: 600).Position;
            Assert.True(Vector2.Distance(new Vector2(mid.X, mid.Y), Vector2.Zero) < 0.6f, $"he walks the boards from his bay to the bend: {mid} (from {start})");
            Assert.InRange(mid.Z, bend.Z - 0.15f, bend.Z + 0.15f);   // on the boards, never in the V's slot
            var post = new Vector3(-4.7f, -3.1f, Fdp.Toolkit.Terrain.FightingPositions.BoardZ(world, new Vector2(-4.7f, -3.1f)));
            var at = WalkIn(world, new Vector3(mid.X, mid.Y, mid.Z), post, ticks: 600).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(post.X, post.Y)) < 0.6f, $"and on round it to his post: {at}");
            Assert.InRange(at.Z, post.Z - 0.15f, post.Z + 0.15f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13417</c> — a man at a STAIRWELL'S CORNER walks on round it, along the ledge, never freezing and never dropping: House A (bt-range,
        /// house-2f), the upper floor, from the hole's corner (108.5, 101.09) — where the route turns 0.09 m off the hole — straight toward the south window's
        /// frame (106.25, 100.5) through the 1 m strip. 📐 ia-area-defend (traced): every straight step from there clipped the hole and the ledge rule
        /// (CE-3145) held him, FailedBlocked, for the whole watch. 🔴 Red-proof: no slide ⇒ he stays at (108.5, 101.1).
        /// </summary>
        [Fact]
        public void CE13417_AManAtAStairwellCorner_SlidesAlongTheLedge_ToTheWindow_NeverDrops()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            var world = Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")), "bt-range", Fdp.Toolkit.Terrain.TerrainAssets.ForFolder(folder));
            var to = new Vector3(106.25f, 100.5f, 3f);
            var at = WalkIn(world, new Vector3(108.5f, 101.09f, 3f), to, ticks: 400).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y)) < 0.6f, $"he walks on round the corner to the window: {at}");
            Assert.InRange(at.Z, 2.9f, 3.1f);   // on the upper floor, never down the stairwell
            // ⭐ and a step straight INTO the hole is still refused: he stays on the edge
            var into = WalkIn(world, new Vector3(108.3f, 100.8f, 3f), new Vector3(108.0f, 103.5f, 3f), ticks: 300).Position;
            Assert.InRange(into.Z, 2.9f, 3.1f);
        }

        // ── ⭐⭐ CE-3595 (underground stage A3; DESIGN_Buried_Buildings_And_Moving_Rooms §4) — a man in the earth rule's world: a buried room, a tunnel under a river ──────────

        private static SimTransform WalkIn(Fdp.Toolkit.Terrain.TerrainWorld world, Vector3 from, Vector3 to, int ticks = 360, float speed = 1.5f)
        {
            var (repo, e) = ManualWorld(VehicleClass.Pedestrian, null);
            repo.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            repo.SetSingletonManaged(world);
            repo.SetComponent(e, new SimTransform { Position = from, Rotation = SimMath.FacingNorth });
            repo.SetComponent(e, new NavState { Mode = KinematicsMode.Direct, FinalDestination = to, TargetSpeed = speed, ArrivalRadius = 0.2f });
            var spatial = new SpatialHashSystem(); var kin = new CarKinematicsSystem(new TrajectoryPoolManager());
            for (int i = 0; i < ticks; i++) { spatial.Execute(repo, 1f / 60f); kin.Execute(repo, 1f / 60f); }
            var at = repo.GetComponent<SimTransform>(e);
            repo.Dispose();
            return at;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3595</c> A3 ① — a man walks from the PIT (a trench's stand-in) through the open doorway of a room buried under the ground to its floor, level with the pit (the CE-3589 shape): the ground at the mouth is steeper than 45° over his feet and lies INSIDE the room's volume,
        /// so neither the slope rule (<c>GroundGrade.OnGround</c>) may hold him on the threshold nor the ground be his floor (<c>SurfaceZCore</c>). ③ and a man on the ground above the room stays on the surface (his floor is the ground, not the room).
        /// 🔴 Red-proofs: <c>OnGround</c> ignoring the volume ⇒ he stops at the threshold · the ground a candidate inside the volume ⇒ he is lifted onto the ramping ground.
        /// </summary>
        [Fact]
        public void CE3595_AManWalksThroughABuriedRoomsDoorway_NotHeldOnTheThreshold_AndTheGroundAboveIsHisFloorThere()
        {
            var (world, _) = Fdp.Toolkit.Terrain.Tests.BuriedTestWorld.Build();
            float doorX = world.Doors[0].Center.X;
            var at = WalkIn(world, new Vector3(doorX, 5f, -3.5f), new Vector3(doorX, -0.5f, -3.51f));
            Assert.True(at.Position.Y < 0.7f, $"he walks in through the doorway onto the room floor: {at.Position} door {world.Doors[0].Center} vol {world.Buried[0].Min}-{world.Buried[0].Max} g(0,1.9)={world.GroundHeightAt(0f, 1.9f)} g(0,2.2)={world.GroundHeightAt(0f, 2.2f)}");
            Assert.InRange(at.Position.Z, -3.6f, -3.4f);
            Assert.Equal(0f, world.SurfaceZ(doorX, -0.5f, 0f), 2);   // ③ on the ground over the room: the ground is his floor
        }

        /// <summary>
        /// ⭐ <c>CE-3595</c> A3 ② — a man in a TUNNEL under a river walks through: the river step refuses a step from dry ground into a river footprint at the ground (<c>CE-4695</c>); a man inside a buried volume under it is not wading.
        /// 🔴 Red-proof: the river step ignoring the volume ⇒ he is stopped at the bank (y ≈ −3).
        /// </summary>
        [Fact]
        public void CE3595_AManInATunnelUnderARiver_WalksThrough()
        {
            var tunnel = new[] { new Vector2(-2, -12), new Vector2(2, -12), new Vector2(2, 12), new Vector2(-2, 12) };
            var floor = new[] { new Vector3(-2, -12, -3f), new Vector3(2, -12, -3f), new Vector3(2, 12, -3f), new Vector3(-2, 12, -3f) };
            var river = new Fdp.Toolkit.Terrain.TerrainSurface { Type = Fdp.Toolkit.Terrain.TerrainSurfaceType.Water, Polygon = new[] { new Vector2(-30, -3), new Vector2(30, -3), new Vector2(30, 3), new Vector2(-30, 3) }, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new Vector2(-30, -3), Max = new Vector2(30, 3) };
            int n = 61; var h = new float[n * n];
            var world = new Fdp.Toolkit.Terrain.TerrainWorld
            {
                Name = "river", BoundsMin = new Vector2(-30f), BoundsMax = new Vector2(30f), Height = new Fdp.Toolkit.Terrain.TerrainHeightGrid(new Vector2(-30f), 1f, n, n, h),
                Surfaces = new[] { river },
                Walkables = new[] { new Fdp.Toolkit.Terrain.TerrainWalkable { Kind = Fdp.Toolkit.Terrain.TerrainWalkableKind.Slab, Vertices = floor, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new Vector2(-2, -12), Max = new Vector2(2, 12), MinZ = -3f, MaxZ = -3f } },
                Buried = new[] { Fdp.Toolkit.Terrain.BuriedVolume.Make(tunnel, -3f, -0.5f, 0, "tunnel", 0) },
            };
            var at = WalkIn(world, new Vector3(0f, -9f, -3f), new Vector3(0f, 9f, -3f), ticks: 600, speed: 2f);
            Assert.True(at.Position.Y > 8f, $"he walks the tunnel under the river to the far end: {at.Position}");
            Assert.InRange(at.Position.Z, -3.1f, -2.9f);
        }

}
}
