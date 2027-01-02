using System;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using CarKinem.Avoidance;
using CarKinem.Controllers;
using CarKinem.Core;
using CarKinem.Formation;
using CarKinem.Road;
using CarKinem.Spatial;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace CarKinem.Systems
{
    /// <summary>
    /// Main vehicle physics system.
    /// Runs in parallel for all vehicles.
    /// </summary>
    [UpdateInPhase(SystemPhase.PostSimulation)]
    // [UpdateAfter(typeof(SpatialHashSystem))] -- ordering maintained by array position in GroundKinematicsModule.
    // [UpdateAfter(typeof(FormationTargetSystem))] -- ordering maintained by array position in GroundKinematicsModule.
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public class CarKinematicsSystem : IEcsModuleSystem
    {
        /// <summary>⭐ 5d-3 — below this speed (m/s) a held entity (<see cref="NavState.IsBlocked"/>) is standing.</summary>
        public const float HeldStopSpeed = 0.05f;

        private readonly TrajectoryPoolManager _trajectoryPool;
        
        public CarKinematicsSystem(TrajectoryPoolManager trajectoryPool)
        {
            _trajectoryPool = trajectoryPool;
            if (EnablePerformanceLogging)
                _perfStopwatch = new System.Diagnostics.Stopwatch();
        }

        [Fdp.Core.WorldDerived("wall-clock perf timing / silence timer; no sim decisions")]
        private System.Diagnostics.Stopwatch? _perfStopwatch;
        [Fdp.Core.WorldDerived("perf-log accumulator, diagnostic only")]
        private double _totalUpdateTime = 0;
        [Fdp.Core.WorldDerived("perf-log frame counter, diagnostic only")]
        private int _updateCount = 0;
        
        [field: Fdp.Core.NotState("config property, default false, never written by system")]
        public bool EnablePerformanceLogging { get; set; } = false;
        
        /// <summary>
        /// For testing/debugging purposes.
        /// </summary>
        [field: Fdp.Core.NotState("config property, default false, never written by system")]
        public bool ForceSerial { get; set; } = false;

        public void Execute(ISimulationView view, float deltaTime)
        {
            if (view is not EntityRepository repo)
                throw new InvalidOperationException(
                    $"{nameof(CarKinematicsSystem)} requires direct EntityRepository access " +
                    $"and cannot run on a read-only snapshot ({view.GetType().Name}).");

            _perfStopwatch?.Restart();

            float dt = deltaTime;

            // Read road network from ZoneEnvironmentData singleton (empty blob when no zone loaded).
            // Never return early on absence -- non-road vehicle physics must always run.
            var roadNetwork = repo.HasSingleton<ZoneEnvironmentData>()
                ? repo.GetSingleton<ZoneEnvironmentData>().RoadNetwork
                : default; // empty blob -- safe for non-road scenarios
            
            // ⭐ W8 (docs/DESIGN_Terrain_World.md §7.1) — the terrain world the movement model stands on. Read
            //   once per tick; SurfaceZ is read-only, so the parallel update may share it. Null = flat world.
            _terrain = Fdp.Toolkit.World.WorldQuery.Of(repo);   // ⭐ CE-1035 Q2 — the movement model asks the world query
            // ⭐ CE-4369 (L-7, R-4190 Q-T2) — the woods grid, read once per tick (immutable; the parallel update only reads it)
            _woods = repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() && repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is { } woodsWorld ? woodsWorld.Woods : null;
            // ⭐ CE-4600 (B-3) — the terrain the contact rule names barriers in (read once per tick; the parallel update only reads it)
            _terrainWorld = repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
            // ⭐ CE-3607 (C3; design §7.3) — the moving buildings AT THE TICK'S START (the frames move after the walkers): read once here, only read by the parallel move
            _frames = (_terrain as Fdp.Toolkit.Terrain.TerrainWorldQuery)?.Doors?.Frames;
            _trajectoryPool.PoseFrameTrajectories(_frames);   // ⭐ CE-3620 (E2) — a path on a moving building: its world points from the frame's tick-start pose (serial, before the move)
            _aboard = repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>();
            _momentum = repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.FrameMomentum>();   // ⭐ CE-3763 ②
            // ⭐ CE-16015 — the once-per-pair refusal latch names entities of the world it was logged in
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(repo, ref _epoch)) _tooDeepLogged.Clear();
            // ⭐ CE-13062 (V-trench VT-11) — the earthwork climb: registered ⇒ a walker's path may cross a climb link; the stance it holds him in
            _climbs = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.LinkTraversal>();
            _boarding.Clear();
            if (_climbs)   // ⭐ CE-13409 — the vehicles a man is getting into or out of: built here (serial), only read in the parallel update
                foreach (var man in repo.Query().With<Fdp.Toolkit.Navigation.LinkTraversal>().Build())
                    if (repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(man) is { Kind: Fdp.Toolkit.Navigation.TraversalKind.EnterVehicle or Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle } door)
                        _boarding.Add(door.Vehicle);
            _waiting.Clear();
            bool lights = repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.VehicleLights>();
            if (repo.IsComponentTypeRegistered<FrustrationTicks>() && repo.IsComponentTypeRegistered<EntityInfo>())   // ⭐ CE-13434 — the civilian vehicles people hold up: built here (serial), only read in the parallel update
                foreach (var v in repo.Query().With<FrustrationTicks>().With<VehicleParams>().With<SimTransform>().Build())
                {
                    ref readonly var held = ref repo.GetComponentRO<FrustrationTicks>(v);
                    bool beacon = lights && repo.HasComponent<Fdp.Toolkit.Behavior.Components.VehicleLights>(v) && repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.VehicleLights>(v).Beacon;   // ⭐ CE-13461 — for a beacon people make way as it comes
                    bool comes = beacon && repo.HasComponent<VehicleState>(v) && MathF.Abs(repo.GetComponentRO<VehicleState>(v).Speed) > 1f;
                    if ((held.YieldingToAnimal == 0 && !comes) || (!beacon && (float)held.YieldingSeconds < StepAsideAfterSeconds) || !HasHull(repo, v) || !IsCivil(repo, v)) continue;
                    var at = repo.GetComponentRO<SimTransform>(v).Position;
                    _waiting.Add((HullOf(repo, v, new Vector2(at.X, at.Y)), at.Z, beacon ? StepAsideForBeaconM : StepAsideAheadM));
                }
            if (_climbs) _lifts.Refresh(repo, _terrainWorld);   // ⭐ CE-3616 (underground D4) — the lift cars the riders read: built here (serial), never in the parallel step
            if (_climbs && _terrainWorld != null) Fdp.Toolkit.Navigation.ClimbReach.LinksOf(_terrainWorld);   // ⭐ CE-13062 (VT-12) — the player's climb links, built here (serial), never lazily in the parallel move
            _stances = repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceStatus>() && repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.StanceIntent>();
            _water = _terrainWorld != null ? Fdp.Toolkit.Terrain.TerrainWater.Of(_terrainWorld) : null;
            if (_water is { Any: true }) { _ = Fdp.Toolkit.Terrain.ShoreBand.Of(_terrainWorld!); _ = Fdp.Toolkit.Navigation.WaterBodies.Of(_terrainWorld!); }   // ⭐ CE-3847 — built here (serial), never lazily in the parallel step (VW-7, D-26)   // ⭐ CE-4695 (built once per surface list; read-only in the parallel update)
            // ⭐ CE-13095 — a swimmer rides the water's surface: the sea state and the sim time, read once per tick (the parallel update only reads them)
            if (_water is { Any: true })
            {
                _sea = Fdp.Toolkit.Terrain.SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(repo, out _));
                _seaTime = repo.HasSingleton<GlobalTime>() ? repo.GetSingleton<GlobalTime>().TotalTime : 0d;
                Vessels.Fill(repo, _water);   // ⭐ CE-3866 (§8.2 ⑧) — the vessel boxes, ONCE per tick in this serial pre-pass; the parallel move only reads them
            }
            else Vessels.Clear();
            Standing.FillStanding(repo, VehicleStandingMps);   // ⭐ CE-16047 (§5n) — the land vehicles that stand, ONCE per tick in this serial pre-pass; the walkers only read them
            // ⭐ CE-1034 H1 (R-249) — an entity's runtime ground-clamping flag decides whether the movement model holds it to the
            //   surface; no flag = clamped, as before. Read once per tick: the parallel update only reads it.
            _clampFlags = repo.IsComponentTypeRegistered<Fdp.Modules.Geographic.Components.GroundClampingConfig>();
            // ⭐ CE-3286 — a held hull's recovery keeps its state on the watchdog's component; a world without it does not recover
            _recovery = repo.IsComponentTypeRegistered<FrustrationTicks>();
            // ⭐ CE-3287 — a wreck (Health ≤ 0) is not driven; a world without Health has none
            _health = repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>();
            _convoy = repo.IsComponentTypeRegistered<CarKinem.Convoy.ConvoyTrail>();   // ⭐ CE-9001 (C-6)
            _animals = repo.IsComponentTypeRegistered<Fdp.Toolkit.Animals.AnimalState>();   // ⭐ CE-3457 — a world without animals never looks
            _civilians = repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.CivilianState>();   // ⭐ CE-13376 — a world without civilians never pushes
            _vehicleYield = repo.IsComponentTypeRegistered<VehicleParams>();                 // ⭐ CE-18117 — but a world with VEHICLES always brakes for one standing ahead

            // Read spatial grid from singleton (Data-Oriented dependency)
            if (!repo.HasSingleton<SpatialGridData>()) return;
            
            var gridData = repo.GetSingleton<SpatialGridData>();
            var spatialGrid = gridData.Grid;
            
            // Get all vehicles (owned only -- skip ghost entities to enforce split-authority)
            var query = MovedBodies(repo);

            // ⭐ CE-4621 MC-2 (MV-4) — the surface-class grid, built HERE in the serial pre-pass, once per terrain + road network, and only once a
            //   type with authored off-road factors moves (a scenario without one never pays the build); the parallel move only reads it.
            PrepareSurfaceGrid(repo, query, in roadNetwork);
            
            // We use FDP Kernel's optimized ForEachParallel which handles load balancing
            // and avoids allocations.
            
            if (ForceSerial)
            {
                // Zero-allocation standard iteration
                t_ctx = null;   // ⭐ CE-3607 — serial: structural changes go straight to the world
                foreach (var entity in query)
                {
                    UpdateVehicle(repo, entity, dt, spatialGrid, roadNetwork);
                }
            }
            else
            {
                // ⭐⭐ N-15 (CE-4477) — the per-entity phase (ParallelEntities, the per-entity rule): each body moves itself, and its NEIGHBOURS'
                //   position and velocity — written by this same loop — are read from the tick-start view (declared). ⛔ Was ForEachParallel with
                //   live neighbour reads: whether a neighbour had already moved this tick depended on the thread schedule ⇒ the stepped editor run
                //   was repeatable at 1 thread and not at 2 (measured: two 2-thread runs, every other phase serial, differed in VehicleState /
                //   SimTransform / SimVelocity). Batches by index, effects merged in batch order: the same answer at any thread count.
                DeclareNeighbourReads();
                Fdp.Core.Jobs.ParallelEntities.Run(repo, query, new MoveJob { System = this, Repo = repo, Dt = dt, Grid = spatialGrid, Road = roadNetwork });
            }

            if (EnablePerformanceLogging && _perfStopwatch != null)
            {
                _perfStopwatch.Stop();
                _totalUpdateTime += _perfStopwatch.Elapsed.TotalMilliseconds;
                _updateCount++;
                
                if (_updateCount % 60 == 0)  // Log every 60 frames
                {
                    double avgMs = _totalUpdateTime / _updateCount;
                    int vehicleCount = query.Count();
                    double usPerVehicle = vehicleCount > 0 ? (avgMs * 1000 / vehicleCount) : 0;
                    
                    Console.WriteLine($"[CarKinematics] Avg: {avgMs:F2} ms, Vehicles: {vehicleCount}, μs/vehicle: {usPerVehicle:F2}");
                }
            }
        }
        
        [Fdp.Core.WorldDerived("static declare-once latch (component declaration), no effect on outcome")]
        private static bool s_declared;

        /// <summary>⭐ N-15 — what the avoidance reads on OTHER bodies that this loop also writes: served from the tick-start view (declared once,
        /// before the first parallel run — the kernel then takes the view before every dispatch).</summary>
        private static void DeclareNeighbourReads()
        {
            if (s_declared) return;
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<SimTransform>();
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<SimVelocity>();
            // ⭐ CE-3623 ② — the carrier chain above a deck (MayBoard); ⭐ CE-3759 (found by bus-stand-and-sit under HROT_READ_CHECK=1; the read is CE-3748's) — whether a
            //   neighbour stands in my frame, or I in his: every walker's own step writes his Aboard here
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Creatures.Demeanour>();   // ⭐ CE-13378 — is the man beside him the one he fights? (written by the crowd step and the brains, never in the walk)
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Combat.Components.CasualtyClaim>();   // ⭐ CE-15056 — is the man beside him the medic who has taken him? (written by the medic's brain, never in the walk)
            Fdp.Core.ParallelReadCheck.DeclareUnmanaged<Fdp.Toolkit.Terrain.Aboard>();
            s_declared = true;
        }

        /// <summary>⭐ N-15 — one body's move as a per-entity job.</summary>
        private struct MoveJob : Fdp.Core.Jobs.IEntityBatchJob, Fdp.Core.Jobs.IStableReads
        {
            public CarKinematicsSystem System;
            public EntityRepository Repo;
            public float Dt;
            public SpatialHashGrid Grid;
            public RoadNetworkBlob Road;
            public void Execute(Entity e, int index, Fdp.Core.Jobs.BatchContext ctx) { t_ctx = ctx; System.UpdateVehicle(Repo, e, Dt, Grid, Road); }
            public void ApplyDeferred(EntityRepository repo, in Fdp.Core.Jobs.Deferred d) { }
            // what the avoidance reads on a neighbour that nothing writes while bodies move: is he a person, is he still in the fight
            public void DeclareStableReads(Fdp.Core.Jobs.PhaseReadSet reads) => reads
                .Unmanaged<VehicleParams>()
                // ⭐ CE-3623 ② — the carrier chain's seats (Riding.CarrierOf): written by the serial embarkation, never in this phase
                .Unmanaged<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()
                .Unmanaged<Fdp.Toolkit.Combat.Components.Health>()
                .Unmanaged<Fdp.Toolkit.Combat.Components.InjuryThresholds>()
                // ⭐ CE-8341 — a carried weapon's CarrySpeedFactor (CarryLoad.Factor reads the LOAD's Mountable): written only at spawn (the TKB translators), never in this phase
                .Unmanaged<Fdp.Toolkit.Combat.Mountable>()
                // ⭐ CE-8341 — a RAM order's target resolved by its network id (RamOrder.Target.Resolve): set at spawn / by the serial ingress, never in this phase
                .Unmanaged<Fdp.Toolkit.Replication.Components.NetworkIdentity>()
                // ⭐ CE-3457 — a car yields to an animal: is the neighbour one (AnimalState) — written by the animals' own systems, never in this phase (CE-3868, found under HROT_READ_CHECK=1)
                .Unmanaged<Fdp.Toolkit.Animals.AnimalState>()
                // ⭐ CE-13369 — is the vehicle standing ahead PARKED or only waiting in its own drive: its intent (the brain's) and the watchdog's answer, both written before this phase
                .Unmanaged<Fdp.Toolkit.Navigation.NavigationIntent>()
                .Unmanaged<Fdp.Toolkit.Navigation.NavigationStatus>()
                // ⭐ CE-13472 — is the neighbour my prisoner: written by CustodySystem, a serial step, never in this phase
                .Unmanaged<Fdp.Toolkit.Civilians.Custody>()
                // ⭐ CE-13434 — is anybody aboard the damaged vehicle ahead: written by the serial embarkation, never in this phase
                .Unmanaged<Fdp.Toolkit.Behavior.Components.PassengerBuffer>()
                // ⭐ CE-13438 — is the person behind a backing hull an enemy (Foes): his side is set at spawn and by serial systems, never in this phase
                .Unmanaged<EntityInfo>()
                // ⭐ CE-3616 — a lift's rider reads his CAR's place and phase: written only by TrackMotionSystem, a serial system after this phase
                .Unmanaged<Fdp.Toolkit.Terrain.Track>()
                .Unmanaged<Fdp.Toolkit.Terrain.TrackState>();
        }

        // THREAD-SAFE: Method operates on unique entity and uses read-only shared data
        /// <summary>The terrain world for this tick (W8), or null on a flat / terrain-less world.</summary>
        private Fdp.Toolkit.World.IWorldQuery? _terrain;
        /// <summary>⭐ CE-13011 (B-2a VG-6) — how fast a hull's pitch and roll follow the ground (rad/s, 30°/s): a suspension's lag, so the 1 m grid never shakes it.</summary>
        public const float HullTiltRadPerS = 30f * MathF.PI / 180f;
        private Fdp.Toolkit.Terrain.TerrainWoods? _woods;
        private Fdp.Toolkit.Terrain.TerrainWorld? _terrainWorld;
        /// <summary>⭐ CE-3607 — the view's moving buildings at the tick's start (null = none), and whether the world registers <see cref="Fdp.Toolkit.Terrain.Aboard"/>.</summary>
        private Fdp.Toolkit.Terrain.FramePoses? _frames;
        [Fdp.Core.FrameScratch("set at the top of every tick before any step reads it")]
        private bool _aboard;
        [Fdp.Core.FrameScratch("set at the top of every tick before any step reads them")]
        private bool _climbs, _stances;
        /// <summary>⭐ CE-3607 — the batch this thread's body belongs to (its command buffer takes the <see cref="Fdp.Toolkit.Terrain.Aboard"/> add / remove); null = serial.</summary>
        [Fdp.Core.FrameScratch("the batch being run on this thread: set by each batch, null on the serial path")]
        [ThreadStatic] private static Fdp.Core.Jobs.BatchContext? t_ctx;
        /// <summary>⭐ CE-4695 — the terrain's water (<see cref="Fdp.Toolkit.Terrain.TerrainWater"/>), taken with <see cref="_terrainWorld"/>.</summary>
        private Fdp.Toolkit.Terrain.TerrainWater? _water;
        [Fdp.Core.FrameScratch("the sea this tick, set before the step whenever the terrain has water; read only there")]
        private Fdp.Toolkit.Terrain.SeaState _sea;   // ⭐ CE-13095
        [Fdp.Core.FrameScratch("this tick's sim time for the sea, set with the sea state")]
        private double _seaTime;
        // ⭐ CE-4621 MC-2 — the surface-class grid and what it was built from (the terrain world, the road network's segment count)
        private Fdp.Toolkit.Terrain.SurfaceClassGrid? _surface;
        private Fdp.Toolkit.Terrain.TerrainWorld? _surfaceWorld;
        [Fdp.Core.WorldDerived("road-count stamp of the cached road surface: rebuilt from world on mismatch (CarKinematics.cs:187)")]
        private int _surfaceRoads = -1;
        [Fdp.Core.WorldDerived("built-flag of the lazily built road surface cache: reset when roads change")]
        private bool _surfaceBuilt;

        /// <summary>⭐ CE-4621 MC-2 — the grid this tick's moves read (null: none built — no factored type, or no terrain and no roads).</summary>
        internal Fdp.Toolkit.Terrain.SurfaceClassGrid? SurfaceGrid => _surface;

        private void PrepareSurfaceGrid(EntityRepository repo, EntityQuery query, in RoadNetworkBlob roads)
        {
            int roadCount = roads.Segments.IsCreated ? roads.Segments.Length : 0;
            if (!ReferenceEquals(_surfaceWorld, _terrainWorld) || _surfaceRoads != roadCount)
            {
                _surfaceWorld = _terrainWorld; _surfaceRoads = roadCount; _surface = null; _surfaceBuilt = false;
            }
            if (_surfaceBuilt) return;
            bool needed = false;
            foreach (var e in query)
                if (Fdp.Toolkit.Terrain.OffRoad.Authored(in repo.GetComponentRO<VehicleParams>(e))) { needed = true; break; }
            if (!needed) return;
            _surface = Fdp.Toolkit.Terrain.GroundSurfaces.Of(repo);   // ⭐ CE-1987 (R-1058) — the ONE grid of the world, shared with the thermal sensor's background
            _surfaceBuilt = true;
        }
        [Fdp.Core.NotState("set once in Initialize from component registration")]
        private bool _clampFlags;
        [Fdp.Core.NotState("set once in Initialize from component registration")]
        private bool _recovery;
        [Fdp.Core.NotState("set once in Initialize from component registration")]
        private bool _health;
        [Fdp.Core.NotState("registration test read once per tick: is CivilianState registered (CE-13376)")]
        private bool _civilians;
        [Fdp.Core.NotState("registration test read once at construction: is ConvoyTrail registered")]
        private bool _convoy;
        [Fdp.Core.NotState("registration test read once at construction: is AnimalState registered")]
        private bool _animals;
        /// <summary>⭐ <c>CE-18117</c> — a world that has vehicles at all: they brake for one standing ahead whether or not it has animals.</summary>
        private bool _vehicleYield;

        /// <summary>⭐ R-249 — whether the movement model puts <paramref name="entity"/> on the surface: its ground-clamping flag, else yes.</summary>
        private bool Clamped(EntityRepository repo, Entity entity) => IsClamped(repo, entity, _clampFlags);

        /// <summary>Is this body held to the surface? No <c>GroundClampingConfig</c> table or none on it = yes (CE-1034 H1).</summary>
        internal static bool IsClamped(EntityRepository repo, Entity entity, bool clampFlags)
            => !clampFlags || !repo.HasComponent<Fdp.Modules.Geographic.Components.GroundClampingConfig>(entity)
               || repo.GetComponentRO<Fdp.Modules.Geographic.Components.GroundClampingConfig>(entity).IsClampingActive;

        /// <summary>
        /// The bodies the movement model moves — and ⭐ CE-3293 the ones <see cref="GroundClampWhilePausedSystem"/> holds to the
        /// surface while paused: owned (ghosts are another node's), not carried, not descending.
        /// </summary>
        internal static EntityQuery MovedBodies(EntityRepository repo) => repo.Query()
            .With<VehicleState>()
            .With<SimTransform>()
            .WithOwned<SimTransform>()
            .With<SimVelocity>()
            .With<VehicleParams>()
            .With<NavState>()
            // ⭐ CE-3110 I-2c (R-271) — a passenger is CARRIED (EmbarkedStateSystem writes its transform from the vehicle's on the
            //   position owner); driving it here would fight the carry every frame and let a possessed passenger walk out of the hull.
            .Without<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()
            // ⭐ airborne insertion D-3 — a man coming down a rope or under a canopy is moved by his descent model (AirMotionSystem);
            //   driving and ground-clamping him here would pull him out of the sky
            .Without<Fdp.Toolkit.Motion.Descent>()
            .Build();

        /// <summary>⭐⭐ CE-3753 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md H-5, S4) — A CARRIER NEVER STANDS ON, RIDES OR IS TRACED BY ITS OWN LAYOUT: while
        /// a vehicle with a <see cref="Fdp.Toolkit.Terrain.FramedBuilding"/> takes its step, every frame reader skips the frame it carries
        /// (<see cref="Fdp.Toolkit.Terrain.TerrainWorld.Asker"/>). 📐 Measured before: a truck carrying the LCM's well climbed onto its own deck on its first frame.</summary>
        /// <summary>⭐⭐ CE-18079 (DESIGN_Motion_Domains §5m) — the longest step (s) one body's motion is integrated over. A longer tick (a speed-up, a slow frame: the
        /// dynamic sim step is the wall frame × the time scale, uncapped — <c>MasterSyncController.cs:223</c>) is cut into equal substeps of at most this. 📐 Measured: the
        /// path followers hold their line and speed up to 0.2 s and fall into a weave from 0.4 s (a tank 3 m off its path: 10 → 5.5 m/s); this is half the stable step.</summary>
        public const float MaxMotionStepSeconds = 0.1f;
        /// <summary>⭐ CE-18079 — at most this many substeps per tick (the cost bound: a longer tick takes longer substeps, never more of them — no spiral under overload).</summary>
        public const int MaxMotionSubsteps = 8;
        /// <summary>⭐ CE-18079 — set by a substep that changed the body's structure or started a follow-up (a crossing begun, aboard marked, momentum dropped, a contact
        /// breach): the change lands after the phase, so the tick's remaining substeps are not run on a body that does not show it yet.</summary>
        [ThreadStatic] private static bool t_lastSubstep;

        /// <summary>⭐ CE-18079 — the substeps a tick of <paramref name="dt"/> is cut into (1 for a step of at most <see cref="MaxMotionStepSeconds"/>).</summary>
        public static int MotionSubsteps(float dt) => dt > MaxMotionStepSeconds ? Math.Min((int)MathF.Ceiling(dt / MaxMotionStepSeconds - 1e-4f), MaxMotionSubsteps) : 1;

        private void UpdateVehicle(EntityRepository repo, Entity entity, float dt, SpatialHashGrid spatialGrid,
            RoadNetworkBlob roadNetwork)
        {
            // ⭐⭐ CE-18079 (§5m) — a long tick is integrated in substeps, so every follower (pursuit, a walker's aim, the door funnel, avoidance) sees the
            //   step it was tuned for, at any speed-up. A crossing (a climb, a lift) keeps its one step: its own model owns its pace and its structure.
            int n = MotionSubsteps(dt);
            if (n > 1 && _climbs && repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity)) n = 1;
            if (n == 1) { UpdateVehicleOnce(repo, entity, dt, spatialGrid, roadNetwork); return; }
            float h = dt / n;
            t_lastSubstep = false;
            for (int i = 0; i < n; i++)
            {
                UpdateVehicleOnce(repo, entity, h, spatialGrid, roadNetwork);
                if (t_lastSubstep) break;   // a structural change is pending: the rest of the tick waits for it (the next tick)
            }
            t_lastSubstep = false;
        }

        private void UpdateVehicleOnce(EntityRepository repo, Entity entity, float dt, SpatialHashGrid spatialGrid,
            RoadNetworkBlob roadNetwork)
        {
            bool carrier = _frames != null && _frames.Count > 0 && repo.HasComponent<Fdp.Toolkit.Terrain.FramedBuilding>(entity);
            if (!carrier) { UpdateVehicleCore(repo, entity, dt, spatialGrid, roadNetwork); return; }
            var before = Fdp.Toolkit.Terrain.TerrainWorld.Asker;
            Fdp.Toolkit.Terrain.TerrainWorld.Asker = entity;
            try { UpdateVehicleCore(repo, entity, dt, spatialGrid, roadNetwork); }
            finally { Fdp.Toolkit.Terrain.TerrainWorld.Asker = before; }
        }

        private void UpdateVehicleCore(EntityRepository repo, Entity entity, float dt, SpatialHashGrid spatialGrid,
            RoadNetworkBlob roadNetwork)
        {
            var state = repo.GetComponent<VehicleState>(entity);
            var tf = repo.GetComponent<SimTransform>(entity);
            var vel = repo.GetComponent<SimVelocity>(entity);
            var @params = repo.GetComponent<VehicleParams>(entity);
            var nav = repo.GetComponent<NavState>(entity);
            // ⭐ AQ88 B (R-265) — a person's top speed depends on his LOGICAL stance (Nav §11 ratios): crouched runs at half, prone
            //   crawls at a fifth. A local copy — the component is not written back.
            //   ⭐ CE-2152 (R-2011 C8) — and a casualty on his shoulder or in tow slows him by the carry / drag factor (CarryLoad).
            if (@params.Class == VehicleClass.Pedestrian)
            {
                float slowed = Hrot.MuscleCharacter.Animation.Components.StanceSpeed.Factor(
                    Hrot.MuscleCharacter.Animation.Components.LogicalStance.Of(repo, entity))
                    * Fdp.Toolkit.Behavior.CarryLoad.Factor(repo, entity)
                    // ⭐ CE-1082 (Injury slice I-b) — and a WOUNDED man limps along at his type's WoundedSpeedFactor (0.6)
                    * (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() ? Fdp.Toolkit.Combat.Injury.SpeedFactor(repo, entity) : 1f);
                @params.WalkSpeed    = HumanGait.WalkOf(in @params) * slowed;   // ⭐ CE-1208 — his walk slows as his run does
                @params.MaxSpeedFwd *= slowed;
            }
            // ⭐ CE-4369 (L-7, R-4190 Q-T2) — a TRACKED hull in a wood crawls: its top speed is capped (the path cost keeps it out unless
            //   the wood is the way; a wheeled one never plans in). Density first: the class rule runs only inside a wood.
            else if (_woods != null && _woods.DensityAt(tf.Position.X, tf.Position.Y) > 0f
                     && Fdp.Toolkit.Motion.Locomotions.HasTracks(repo, entity))   // ⭐ CE-3856 (VW-11a) — the running gear
            {
                @params.MaxSpeedFwd = @params.MaxSpeedFwd > 0f
                    ? MathF.Min(@params.MaxSpeedFwd, Fdp.Toolkit.Terrain.TerrainWoods.TrackedSpeedCap) : Fdp.Toolkit.Terrain.TerrainWoods.TrackedSpeedCap;
            }
            // ⭐⭐ CE-4621 MC-2 (MV-3, MV-4) — this TYPE's off-road factor on the ground under it (one array index); off the road its curvature limit is
            //   the dirt's grip too. A type with no authored factor never reaches the grid (unchanged); a local copy — the component is not written back.
            if (_surface != null && @params.Class != VehicleClass.Pedestrian && Fdp.Toolkit.Terrain.OffRoad.Authored(in @params))
            {
                var ground = _surface.ClassAt(tf.Position.X, tf.Position.Y);
                if (ground != Fdp.Toolkit.Terrain.GroundClass.Road)
                {
                    @params.MaxSpeedFwd *= Fdp.Toolkit.Terrain.OffRoad.Factor(in @params, ground);
                    @params.MaxLatAccel = MathF.Min(@params.MaxLatAccel > 0f ? @params.MaxLatAccel : float.MaxValue, Fdp.Toolkit.Terrain.OffRoad.GripG * 9.81f);
                }
            }
            
            // Input conversion (bridge from SimTransform to 2D locals)
            Vector2 pos2D = new Vector2(tf.Position.X, tf.Position.Y);
            // X-forward convention (Model Space Front=X)
            Vector3 fwd3D = Vector3.Transform(Vector3.UnitX, tf.Rotation); 
            Vector2 fwd2D = new Vector2(fwd3D.X, fwd3D.Y);
            if (fwd2D.LengthSquared() < 0.0001f) fwd2D = Vector2.UnitX;
            else fwd2D = Vector2.Normalize(fwd2D);

            // ⭐ CE-13161 (HD-5) — a vehicle still lashed to its airdrop platform stands where it landed, whoever drives it
            if (@params.Class != VehicleClass.Pedestrian && Fdp.Toolkit.Motion.CargoRig.Holds(repo, entity))
            {
                state.Speed = 0f;
                if (vel.Linear != Vector3.Zero) { vel.Linear = Vector3.Zero; repo.SetComponent(entity, vel); }
                if (_frames != null) MarkAboard(repo, entity, tf.Position, MathF.Atan2(fwd2D.Y, fwd2D.X));   // it still rides the hold it stands in (CarrySystem moves what is Aboard)
                return;
            }

            // ⭐ CE-13409 (Vehicle Appearance §6h DB-4) — nobody drives off with a man half in the door
            if (@params.Class != VehicleClass.Pedestrian && _boarding.Count != 0 && _boarding.Contains(entity))
            {
                // ⭐ CE-13470 — stored: 📐 held at its door a car kept the 0.39 m/s it had rolled at, and crept on with it when the man was out
                if (state.Speed != 0f) { state.Speed = 0f; state.Accel = 0f; repo.SetComponent(entity, state); }
                if (vel.Linear != Vector3.Zero) { vel.Linear = Vector3.Zero; repo.SetComponent(entity, vel); }
                return;
            }

            // ⭐ AQ93 R-4023 — SUMO drives this body: TrafficShadowFollowSystem writes its pose from the shadow car. Nothing to integrate.
            if (nav.Mode == KinematicsMode.Traffic) return;

            // ⭐⭐ CE-3720 / CE-13062 (DESIGN_Link_Traversal LT-2; V-trench VT-11, VT-17; behaviors' A1–A6) — a man CROSSING a link (a trench edge, a ladder) is moved by the crossing alone (low, his move
            //   Running), until he is on the mesh at the link's far end; one whose path reaches a climb link begins one (it lands after the phase: he waits
            //   this tick at the lip). ⛔ Before: the path crossed the link and the body stopped at the lip (the ledge and 45° rules held it).
            if (_climbs && @params.Class == VehicleClass.Pedestrian)
            {
                if (repo.HasComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity)) { StepClimb(repo, entity, ref tf, ref vel, ref nav, dt); return; }
                if (nav.Mode == KinematicsMode.CustomTrajectory && (!_health || Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))   // ⛔ a man down never begins one (measured: a dead man at the mark began a new climb every tick)
                    && TryBeginClimb(repo, entity, in nav, tf.Position, StepReachM(in @params, in nav, dt)))
                {
                    vel.Linear = Vector3.Zero;
                    repo.SetComponent(entity, vel);
                    return;
                }
            }

            // ⭐⭐ CE-3173 (M-1..M-3, docs/DESIGN_Entity_Control.md §8b) — an OPERATOR drives this body: ManualDrive's axes, through
            //   their own integrators (ManualMotion) — the autonomous models below are untouched. No ManualDrive yet ⇒ it holds still.
            if (nav.Mode == KinematicsMode.Manual)
            {
                // ⭐⭐ CE-3574 (R-3027; Motion Domains §5h) — a man (or an animal) DOWN lies where he fell even when an operator holds him: the operator's
                //   axes are ignored. 🔒 User, 2026-12-15: "a dead body can still be moved when possessed by player". 📌 The manual branch ran before
                //   CE-2321's down rule, so it never applied here
                if (_health && (@params.Class == VehicleClass.Pedestrian || @params.Class == VehicleClass.Quadruped)
                    && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))
                {
                    state.Speed = 0f;
                    FinishMove(repo, entity, ref state, ref nav, ref tf, ref vel, pos2D, fwd2D, Vector2.Zero, 0f, @params.Class == VehicleClass.Pedestrian, dt, hull: @params);
                    return;
                }
                bool hasDrive = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.ManualDrive>()
                                && repo.HasComponent<Fdp.Toolkit.Navigation.ManualDrive>(entity);
                var drive = hasDrive ? repo.GetComponentRO<Fdp.Toolkit.Navigation.ManualDrive>(entity) : default;
                // ⭐ CE-4623 AB-5 (AR-10) — a BOLTING horse: its fear overrides the rider for a while (full gallop, away from the fright)
                if (@params.Class == VehicleClass.Quadruped && Fdp.Toolkit.Animals.AnimalFear.BoltDrive(repo, entity, pos2D, fwd2D, ref drive)) hasDrive = true;
                bool walker = @params.Class == VehicleClass.Pedestrian;
                Vector2 planar;
                float turnRate;
                if (walker)
                {
                    planar = new Vector2(vel.Linear.X, vel.Linear.Y);
                    float yawTo = hasDrive ? drive.Yaw : MathF.Atan2(fwd2D.Y, fwd2D.X);
                    // ⭐ CE-1208 — Gait 1 WALKS at his type's walk (HumanGait.WalkOf, scaled above), never above his run; Gait 0 RUNS at
                    //   the type's top (R-265). Was a hard-coded half of the top: a BDC rifleman ran 2.5 and walked 1.25.
                    float top = drive.Gait == 1 ? MathF.Min(@params.WalkSpeed, @params.MaxSpeedFwd) : @params.MaxSpeedFwd;
                    // ⭐ CE-13003 (SL-1) — an operator's man feels the grade too: his top speed is Tobler's share for the way he asks to go, on the ground
                    if (_terrain != null && (drive.Forward != 0f || drive.Lateral != 0f) && GroundGrade.OnGround(_terrain, pos2D, tf.Position.Z))
                    {
                        var ahead = new Vector2(MathF.Cos(yawTo), MathF.Sin(yawTo));
                        var asked = ahead * drive.Forward + new Vector2(-ahead.Y, ahead.X) * drive.Lateral;
                        if (asked.LengthSquared() > 1e-6f) top = HumanGait.SlopeSpeed(top, GroundGrade.Along(_terrain, pos2D, Vector2.Normalize(asked)));
                    }
                    // ⭐⭐ CE-13062 / CE-3726 (V-trench VT-12; DESIGN_Link_Traversal LT-9) — UP = Space: the operator's man asks to climb (Vertical, ui's CE-13063) and an upward climb
                    //   link is in reach by THE rule the HUD's hint asks (ClimbReach.TryFindUp — never a second reach rule) ⇒ he begins the SAME crossing the AI's path does
                    //   (LinkTraversals.Begin → StepClimb above, low, over the lip). No link in reach ⇒ the key does nothing.
                    if (hasDrive && drive.Vertical > 0.5f && TryBeginOperatorClimb(repo, entity, tf.Position, new Vector2(MathF.Cos(yawTo), MathF.Sin(yawTo))))
                    {
                        vel.Linear = Vector3.Zero;
                        repo.SetComponent(entity, vel);
                        return;
                    }
                    var before = pos2D;
                    turnRate = ManualMotion.Person(ref pos2D, ref fwd2D, ref planar, ref state, drive.Forward, drive.Lateral, yawTo,
                        top, MathF.Max(@params.MaxAccel, HumanGait.StopDecel), dt);
                    // ⭐ CE-3181 (M-5) — never off the walkable mesh: slide along it, or stop. The navmesh is this host's world singleton
                    //   (EngineBackedNavigationModule); a host without one walks freely, as before.
                    // ⭐⭐ CE-13062 (V-trench VT-13) — DOWN = walking: his step goes TOWARD a downward climb link in reach (ClimbReach.TryFindDown, the mirror of the hint's rule — its foot is the
                    //   lip, the mesh's edge) ⇒ he goes down it by the one climb — no key, no refusal
                    if (pos2D != before && TryBeginOperatorDrop(repo, entity, tf.Position, pos2D - before))
                    {
                        pos2D = before;
                        vel.Linear = Vector3.Zero;
                        repo.SetComponent(entity, vel);
                        return;
                    }
                    if (repo.HasSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()
                        && ManualMotion.KeepOnNavmesh(repo.GetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()!,
                            (uint)Fdp.Toolkit.Navigation.NavLayerSelection.For(repo, entity, MoveMask(repo, entity)), before, ref pos2D, tf.Position.Z))
                        planar = (pos2D - before) / dt;
                }
                else
                {
                    // ⭐⭐ CE-13013 — an OPERATOR's hull feels the grade too: the engine does not know who drives, so his top speeds take the AI's fall
                    //   (HullGradeFactor — ONE rule), forward for the nose's way, reverse for the tail's. 📌 Was: the throttle's full speed on any grade
                    var graded = @params;
                    if (HullGrade(in @params, pos2D, fwd2D, tf.Position.Z, out float grade, out float climb))
                    {
                        graded.MaxSpeedFwd *= VehicleGrade.SpeedFactor(grade, climb);
                        graded.MaxSpeedRev *= VehicleGrade.SpeedFactor(-grade, climb);
                    }
                    turnRate = ManualMotion.Vehicle(ref pos2D, ref fwd2D, ref state, in graded, drive.Forward, drive.Steer, dt, drive.Brake, drive.Gear);   // ⭐ CE-4747 — + brake and gear (0 / 0 = as before)
                    planar = fwd2D * state.Speed;
                }
                FinishMove(repo, entity, ref state, ref nav, ref tf, ref vel, pos2D, fwd2D, planar, turnRate, walker, dt, hull: @params);
                return;
            }

            // ⭐⭐ CE-3286 (R-3025; Motion Domains §5f) — A HELD HULL BACKS OUT. The recovery's state is the watchdog's (FrustrationTicks);
            //   a hull with a size, on a move it is driving, over a world with walls. ⭐ The "smart" half: a STANDING START on a new move is
            //   checked first — a hull parked nose to a wall whose way on is not clear backs out before it touches it.
            // ⭐⭐ CE-3287 (R-3026; Motion Domains §5g) — a WRECK has no driver: no move, no recovery, no push (📐 one man 4 m off pushed a
            //   destroyed M1 ~10 m). Belt and braces with CE-3091, which ends the move on the brain at death.
            bool wreck = _health && @params.Class != VehicleClass.Pedestrian && @params.Class != VehicleClass.Quadruped   // ⭐ CE-4623 (AB-2): a dead animal is a body, no wreck
                         && Fdp.Toolkit.Combat.CombatLife.IsDestroyed(repo, entity);
            // ⭐⭐ CE-2321 (R-3027; Motion Domains §5h) — a MAN DOWN (incapacitated or dead) lies where he fell: no move, no push, no turn.
            //   📌 Live: whoever came close pushed and turned a lying body. He moves only carried or dragged (embarked, so not driven here);
            //   others still walk round him.
            bool down = _health && (@params.Class == VehicleClass.Pedestrian || @params.Class == VehicleClass.Quadruped)   // ⭐ CE-4623 (AB-2): an animal down lies still too
                        && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity);
            bool recoverable = !wreck && _recovery && _terrain != null && HullClearance.HasHull(in @params) && HullRecovery.Driving(in nav)
                               && repo.HasComponent<FrustrationTicks>(entity);
            FrustrationTicks ft = recoverable ? repo.GetComponent<FrustrationTicks>(entity) : default;
            if (recoverable)
            {
                if (ft.RecoverDir == 0 && MathF.Abs(state.Speed) < HullRecovery.StandingSpeed && ft.CheckedMoveKey != HullRecovery.MoveKey(in nav))
                {
                    ft.CheckedMoveKey = HullRecovery.MoveKey(in nav);
                    ft.PastParkedM = 0f;
                    if (ft.Recoveries < HullRecovery.MaxRecoveries && !HullClearance.WayOnClear(_terrain!, _trajectoryPool, in nav, in @params, pos2D, fwd2D, tf.Position.Z))
                        HullRecovery.Begin(ref ft, -1, fwd2D, AimOf(in nav, in @params, pos2D, state.Speed) - pos2D);
                    repo.SetComponent(entity, ft);
                }
                if (ft.RecoverDir != 0)
                {
                    DriveRecovery(repo, entity, ref state, ref nav, ref tf, ref vel, in @params, ref ft, pos2D, fwd2D, dt, spatialGrid);
                    return;
                }
            }

            // Determine target (position, heading, speed) based on navigation mode
            Vector2 targetPos;
            Vector2 targetHeading;
            float targetSpeed;
            // The direction along which motion counts as PROGRESS (CE-2059): the path tangent on a trajectory, which since
            // CE-3115 is no longer the steering heading.
            Vector2? progressTangent = null;
            bool doorTurn = false;   // ⭐ CE-4040 — walking the door funnel (his turn at a doorway)
            
            switch (nav.Mode)
            {
                case KinematicsMode.RoadGraph:
                    // This updates nav state internal phase/progress, so we pass by ref
                    (targetPos, targetHeading, targetSpeed) = RoadGraphNavigator.UpdateRoadGraphNavigation(
                        ref nav, pos2D, roadNetwork);
                    break;
                    
                case KinematicsMode.CustomTrajectory:
                    (targetPos, targetHeading, targetSpeed) = SampleCustomTrajectory(ref nav, in @params, pos2D, fwd2D, state.Speed, tf.Position.Z);
                    progressTangent = targetHeading;
                    // ⭐⭐ CE-3850 (R-3130: a truck slows for a sharp turn) — the speed the turns AHEAD allow, braking in time (the one curvature rule: v ≤ √(a_lat · r))
                    if (@params.Class != VehicleClass.Pedestrian && targetSpeed > 0f) targetSpeed = MathF.Min(targetSpeed, TurnAheadSpeed(in nav, in @params, state.Speed));
                    // ⭐ CE-3115 — PURE PURSUIT ON THE PATH (📄 FDP.Toolkit.CarKinem.md "Pure Pursuit — geometric path-following
                    //   using lookahead points"): steer at the path point a lookahead ahead of the progress, so a sideways error —
                    //   a cut corner, an avoidance swerve — closes. ⛔ It steered along the path's TANGENT there, so any drift
                    //   stayed for good: live on bt-doors a walker ran 1.4 m off its path, through House A's wall, and passed a
                    //   closed door out of reach. The same "parallel driving" the Formation branch below already fixes.
                    //   ⚠ Not on the end-of-path homing leg (already aimed at the end point) or when standing.
                    if (targetSpeed > 0f && nav.HasArrived == 0
                        && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var pursued)
                        && (pursued.IsLooped != 0 || nav.ProgressS < pursued.TotalLength - 0.1f))
                    {
                        // ⭐ CE-4040 — a PERSON in reach of a door on his path, not yet through it, walks the DOOR FUNNEL (onto the
                        //   doorway's axis, then straight through) instead of cutting to the next corner past the jamb
                        if (@params.Class == VehicleClass.Pedestrian && TryDoorFunnel(repo, in pursued, in nav, tf.Position, out var doorAim)
                            && Vector2.DistanceSquared(doorAim, pos2D) > 1e-4f)
                        {
                            targetHeading = Vector2.Normalize(doorAim - pos2D);
                            targetPos = doorAim;
                            doorTurn = nav.IsBlocked == 0;
                            break;
                        }
                        // ⭐ CE-3145 (R-247) — a PERSON closes onto his path but never looks past the next corner (HumanGait.Aim)
                        if (@params.Class == VehicleClass.Pedestrian && HumanGait.Aim(in pursued, ref nav.ProgressS, pos2D, out var corner))
                        {
                            var toCorner = corner - pos2D;
                            if (toCorner.LengthSquared() > 1e-4f)
                            {
                                targetHeading = Vector2.Normalize(toCorner);
                                targetPos = corner;
                            }
                            break;
                        }
                        if (HullClearance.HasHull(in @params))   // ⭐ CE-13461 — a point of its path no forward turn reaches is passed over
                            nav.ProgressS = HullClearance.PastTheUnreachable(_terrain, _trajectoryPool, in nav, in @params, nav.ProgressS, state.Speed, pos2D, fwd2D, tf.Position.Z);
                        // ⭐ CE-3029 (§5.2b C7) — …but never across a curve: the lookahead shrinks until the path to it is nearly straight
                        float ld = CapLookaheadByChord(_trajectoryPool, nav.TrajectoryId, nav.ProgressS, PathLookahead(in @params, state.Speed),
                                                       MathF.Max(MinPathLookaheadMetres, @params.WheelBase * ChordCapFloorWheelBases));
                        if (HullClearance.HasHull(in @params))
                            ld = MathF.Max(ld, LookaheadOffPath(_trajectoryPool, nav.TrajectoryId, nav.ProgressS, in @params, state.Speed, pos2D, HullRecovery.WideAt(in ft, in nav, nav.ProgressS)));
                        var (ahead, aheadDir, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, nav.ProgressS + ld);
                        var aheadAt = HullClearance.Shifted(new Vector2(ahead.X, ahead.Y), aheadDir, HullRecovery.WideAt(in ft, in nav, nav.ProgressS));   // ⭐ CE-18116 — wide of the corner that held it
                        if (HullClearance.HasHull(in @params) && MathF.Abs(state.Speed) > 1f)   // ⭐ CE-13461 — round the people on its line, on one side
                            aheadAt = HullClearance.Shifted(aheadAt, aheadDir, AsideOfPeople(repo, entity, in nav, in @params, pos2D, tf.Position.Z, aheadDir, spatialGrid));
                        var toAhead = aheadAt - pos2D;
                        if (toAhead.LengthSquared() > 1e-4f)
                        {
                            targetHeading = Vector2.Normalize(toAhead);
                            targetPos = aheadAt;
                        }
                    }
                    break;
                    
                case KinematicsMode.Formation:
                    (targetPos, targetHeading, targetSpeed) = GetFormationTarget(repo, entity);

                    // Drive towards the slot if not reached
                    // This prevents "parallel driving" where vehicle maintains offset but never closes the gap
                    float distToSlot = Vector2.Distance(pos2D, targetPos);
                    if (distToSlot > 2.0f)
                    {
                        // Steer towards slot
                        targetHeading = Vector2.Normalize(targetPos - pos2D);
                        
                        // Catch up speed (P-controller)
                        targetSpeed += distToSlot * 0.5f; // Reduced gain to avoid overshooting
                        targetSpeed = MathF.Min(targetSpeed, @params.MaxSpeedFwd);
                    }
                    break;
                    
                case KinematicsMode.Column:
                    // ⭐ CE-9001 (C-4) — a road-convoy follower: ConvoyFollowSystem put a point ON the lead's trail a lookahead ahead and the speed
                    //   (the gap controller's, 0 at the minimum gap). Steer to the point at exactly that speed — no catch-up boost (Formation's).
                    {
                        var (colPos, colDir, colSpeed) = GetFormationTarget(repo, entity);
                        targetPos = colPos;
                        var toPoint = colPos - pos2D;
                        targetHeading = toPoint.LengthSquared() > 0.04f ? Vector2.Normalize(toPoint) : (colDir.LengthSquared() > 1e-6f ? Vector2.Normalize(colDir) : fwd2D);
                        targetSpeed = MathF.Min(colSpeed, @params.MaxSpeedFwd);
                    }
                    break;

                case KinematicsMode.Direct:
                case KinematicsMode.None:
                default:
                    // If we have a destination and we are not in a specific mode, drive to point.
                    // Steering is 2D-projected (§0.2): project the 3D destination to XY.
                    Vector2 navDestXY = new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y);
                    if (nav.HasArrived == 0 && nav.TargetSpeed > 0 && Vector2.DistanceSquared(pos2D, navDestXY) > nav.ArrivalRadius * nav.ArrivalRadius)
                    {
                         Vector2 toDest = navDestXY - pos2D;
                         targetHeading = Vector2.Normalize(toDest);
                         targetPos = pos2D + targetHeading; // Look ahead

                         // Approach braking. Without this, targetSpeed is a STEP function of
                         // distance — full cruise until inside ArrivalRadius, then 0 — so the
                         // vehicle commits to cruise speed with only ArrivalRadius left in which
                         // to shed it. At 15 m/s with MaxDecel 4 m/s² the stopping distance is
                         // v²/2a = 28 m against a 5 m radius, i.e. a ~23 m overshoot.
                         // Cap the target by the braking envelope that still stops on the point:
                         //     v_max(d) = sqrt(2 · MaxDecel · (d − ArrivalRadius))
                         // Design basis: FDP/Docs/projects/toolkits/FDP.Toolkit.CarKinem.md
                         // §"Speed Controller" (MaxBraking is a control input, not just a clamp)
                         // and .dev/_DONE/demos-1/FDP-demos-all.md:605/636, whose acceptance is
                         // "halts ... without overshooting the objective".
                         // MaxDecel <= 0 means the profile is unknown (a default-constructed
                         // VehicleParams — see CE-103); cap nothing rather than freeze the vehicle.
                         targetSpeed = nav.TargetSpeed;
                         // ⭐ CE-2198 — the envelope less the controller's lag (StoppingSpeed)
                         targetSpeed = MathF.Min(targetSpeed, StoppingSpeed(in @params, toDest.Length() - nav.ArrivalRadius, state.Speed));
                         // ⭐ CE-2206 — a point inside the hull's turning circle: drive on straight until it is not, then turn to it
                         if (@params.Class != VehicleClass.Pedestrian && InsideTurningCircle(in @params, pos2D, fwd2D, navDestXY))
                         {
                             targetHeading = fwd2D;
                             targetPos = pos2D + fwd2D;
                             targetSpeed = MathF.Min(nav.TargetSpeed, TurnClearanceSpeed);
                         }
                    }
                    else
                    {
                        // Idle / Arrived
                        targetPos = pos2D;
                        targetHeading = fwd2D;
                        targetSpeed = 0f;
                        // Only mark as arrived when the entity was actively navigating (TargetSpeed > 0).
                        // Static entities (TargetSpeed == 0) must not receive HasArrived=1 on spawn —
                        // that would falsely trigger arrival signals for entities with zero velocity.
                        // ⭐ AQ104 I (R-2079) — a person under the point, on another floor, has not arrived: he stands, and the
                        //   move's owner sends him again (a re-plan takes the stairs)
                        if (nav.TargetSpeed > 0 && (nav.HasArrived != 0 || OnLevelOf(in @params, tf.Position, nav.FinalDestination)))
                            nav.HasArrived = 1;
                    }
                    break;
            }
            
            // ⭐ Buildings 5d-3 — NavState.IsBlocked, "obstacle ahead" (📄 FDP.Toolkit.CarKinem.md, designed and until now never
            //   read): the entity brakes to a stop where it is and KEEPS its path and progress; it drives on when the flag clears.
            //   Set today only by the door passage system while a door ahead is being opened.
            if (nav.IsBlocked != 0) targetSpeed = 0f;
            // ⭐ CE-9001 (C-6) — a road-convoy LEAD under our own driving slows while its column is stretched (ConvoyLeadSystem's cap); string stability
            if (_convoy && nav.Mode != KinematicsMode.Column && repo.HasComponent<CarKinem.Convoy.ConvoyTrail>(entity))
            {
                float cap = repo.GetComponentRO<CarKinem.Convoy.ConvoyTrail>(entity).SpeedCapFactor;
                if (cap < 1f) targetSpeed = MathF.Min(targetSpeed, cap * @params.MaxSpeedFwd);
            }
            if (wreck || down) targetSpeed = 0f;   // ⭐ CE-3287 / CE-2321 — it brakes and stays
            // ⭐ CE-3255 (BR-2; DESIGN_Building_Clearing CB-6) — a STUNNED person of any class stands where he is until the stun ends (his path
            //   and progress kept, as for a blocked one); before, only the civilian code read the stun.
            if ((@params.Class == VehicleClass.Pedestrian || @params.Class == VehicleClass.Quadruped) && Fdp.Toolkit.Combat.Effects.IsDown(repo, entity)) targetSpeed = 0f;   // ⭐ CE-4623: a stunned animal stands too · ⭐ CE-2571 (HS-5): a knocked-down man lies still
            // ⭐ CE-4623 AB-10 (AR-5) — a STAMPEDE: a panicked fence-breaker runs straight away from the fright, not round its path (the fence it
            //   meets is the panic breach's, below); its path and progress are kept for when the panic ends
            else if (@params.Class == VehicleClass.Quadruped && !wreck && !down && !Fdp.Toolkit.Replay.ReplayState.IsActive(repo)
                     && Fdp.Toolkit.Animals.AnimalFear.Stampede(repo, entity, pos2D, out var stampede, out float stampedeSpeed))
            {
                targetPos = pos2D + stampede * 10f;
                targetHeading = stampede;
                targetSpeed = MathF.Min(stampedeSpeed, @params.MaxSpeedFwd);
                progressTangent = null;
            }
            // ⭐ CE-13472 — a prisoner LED BY THE ARM goes with the man who leads him, at his side, not along a route of his own (📐 re-planned every 1.5 s to where the other would be, he was 1.3 to 2.9 m off).
            //   His own route is kept for when he is out of arm's reach of him, and for the last steps when the other stands
            else if (@params.Class == VehicleClass.Pedestrian && !down && !Fdp.Toolkit.Replay.ReplayState.IsActive(repo) && LedByTheArm(repo, entity, tf.Position, out var led))
            {
                targetSpeed = MathF.Min(led.Length(), @params.MaxSpeedFwd);
                targetHeading = targetSpeed > 1e-3f ? Vector2.Normalize(led) : fwd2D;
                targetPos = pos2D + targetHeading;
                progressTangent = null;
            }

            // ⭐⭐ CE-3749 (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md H-12, underground §7.4) — OFF THE DECK = A BEHAVIOUR STEP: a man standing in a frame
            //   whose ramp is DOWN, his way leading off its bow, walks to the ramp's FOOT first (through the middle of the bow, never into a gunwale), then on his
            //   path. No navmesh link can reach a moving frame (R11), and the path solver runs on a snapshot with no ramp in it.
            if (@params.Class == VehicleClass.Pedestrian && !down && targetSpeed > 0f && _frames != null && _frames.Count > 0
                && RampLeg(repo, entity, tf.Position, targetPos, out var rampLeg, out bool rampWaits))
            {
                if (rampWaits) targetSpeed = 0f;
                else { targetHeading = Vector2.Normalize(rampLeg - pos2D); targetPos = rampLeg; }
                progressTangent = null;
            }

            // ⭐⭐ CE-16047 (§5n) — A VEHICLE THAT STANDS IS GONE ROUND: it is not in the walking mesh, and avoidance keeps off its middle only. His path stays; what he heads for now moves aside.
            //   The way aside is the way on: it counts as progress. 📐 hv-squad-rear-ramp: a squad sent on past the Puma it had got out of walked through its hull
            if (@params.Class == VehicleClass.Pedestrian && !down && !doorTurn && targetSpeed > 0f && Standing.Count > 0
                && RoundStanding(repo, entity, in nav, pos2D, tf.Position.Z, targetPos, out var round) && Vector2.DistanceSquared(round, pos2D) > 1e-4f)
            {
                targetPos = round;
                targetHeading = Vector2.Normalize(round - pos2D);
                progressTangent = null;
            }

            // ⭐⭐ CE-3801 (Water_And_Boats §9d) — and ONTO it from the water: where the lowered ramp's lip is above a wading man (or he is out of his depth), he climbs onto
            //   it by the ONE over-the-side crossing, then walks up.
            if (_climbs && @params.Class == VehicleClass.Pedestrian && !down && targetSpeed > 0f && _frames != null && _frames.Count > 0
                && (TryBeginRampClimb(repo, entity, tf.Position, targetPos)
                    || TryBeginSideClimb(repo, entity, tf.Position, targetPos)))   // ⭐ CE-16032 — and over her SIDE where she has no ramp (§6b)
            {
                vel.Linear = Vector3.Zero;
                repo.SetComponent(entity, vel);
                return;
            }

            // ⭐⭐ CE-3195 (R-3003, docs/DESIGN_Weapon_Layers.md W-14b–e) — an AIMED person (his weapon brain's replicated WeaponPosture)
            //   turns his body to the aim — snapping beyond his twist, smoothly inside it — and moves along his way independently of
            //   it (sidestep, back-pedal), instead of walking where he faces. 📌 He used to fire at a target behind his back.
            bool aimedPerson = false;
            Vector2 toAim = default;
            Vector2 movedBefore = new Vector2(vel.Linear.X, vel.Linear.Y);
            if (@params.Class == VehicleClass.Pedestrian && !down
                && Fdp.Toolkit.Combat.WeaponPostureOf.TryAimPoint(repo, entity, out var aimAt))
            {
                toAim = new Vector2(aimAt.X - pos2D.X, aimAt.Y - pos2D.Y);
                aimedPerson = toAim.LengthSquared() > 0.01f;
            }

            // ⭐ CE-3252 (LD-C, R-2049) — a STANDING person with a look and no aim turns his body to it (the W-14 lag — a lasting look
            //   ends with the body facing it; the head leads, LookFollowSystem). ⛔ Walking he keeps his way: the head only glances.
            //   The aim wins by construction — this is only reached when he does not aim.
            bool lookingPerson = false;
            // ⭐⭐ CE-3568 (docs/designs/behaviours/DESIGN_Prone_Clearance.md PC-6) — a man LYING by a ProneLie (the muscle turned his lie along a wall) faces the yaw he lies
            //   along: BELOW the aim (an aiming man faces his aim — the muscle only pushed him back), ABOVE the look (the look rung would undo the turn, and his body would
            //   swing back through the wall; the head still follows the look, LookFollowSystem). Same gait path as the look: he stands still, turns smoothly.
            if (!aimedPerson && !down && @params.Class == VehicleClass.Pedestrian && targetSpeed <= 0.01f
                && repo.IsComponentTypeRegistered<Hrot.MuscleCharacter.Animation.Components.ProneLie>()
                && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.ProneLie>(entity))
            {
                ref readonly var lie = ref repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.ProneLie>(entity);
                if (lie.Active != 0)
                {
                    float lieYaw = lie.Yaw.Radians;
                    toAim = new Vector2(MathF.Cos(lieYaw), MathF.Sin(lieYaw)) * 10f;
                    lookingPerson = true;
                }
            }
            if (!aimedPerson && !lookingPerson && !down && @params.Class == VehicleClass.Pedestrian && targetSpeed <= 0.01f
                && repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Look.LookState>()
                && repo.HasComponent<Fdp.Toolkit.Perception.Look.LookState>(entity))
            {
                ref readonly var look = ref repo.GetComponentRO<Fdp.Toolkit.Perception.Look.LookState>(entity);
                if (look.HasTarget != 0)
                {
                    toAim = new Vector2(look.Target.X - pos2D.X, look.Target.Y - pos2D.Y);
                    lookingPerson = toAim.LengthSquared() > 0.01f;
                }
            }

            // ⭐⭐ CE-3575 (R-3129) — a man WATCHING something (a look, no aim) whose move ends within HumanGait.LookStepMetres keeps facing it and
            //   backs or sidesteps there (the aimed gait, W-14d), instead of turning his back to walk and swinging round again when he stops.
            //   🔒 User, 2026-12-15: "Yes" (backend's proposal: up to 5 m, not when running for cover under fire). Hit or nearly missed within
            //   LookStepUnderFireSeconds ⇒ he turns and runs. 📐 pc-defend-house: a man watching north-east walked south, then swung back (> 120° each way)
            bool lookStep = false;
            // ⭐⭐ CE-3575 (behaviors' bisect of pc-defend-house's window row) — "short" is the WALK, on his own floor: the path left to walk
            //   (≤ LookStepMetres) and the same level (OnLevelOf, arrival's own test). 📐 Measured: judged by the straight line, a window post 2.2 m
            //   away but one floor up was backed into up the stairs at 60 % (posted at 14 s), and a man backing down a staircase stuck at z 3.6
            //   (toGo frozen); 2 777 of 15 447 look-step frames were floor changes
            if (!aimedPerson && !lookingPerson && !down && @params.Class == VehicleClass.Pedestrian && targetSpeed > 0.01f && nav.HasArrived == 0
                && WalkLeft(in nav, pos2D) <= HumanGait.LookStepMetres && OnLevelOf(in @params, tf.Position, nav.FinalDestination)
                && repo.IsComponentTypeRegistered<Fdp.Toolkit.Perception.Look.LookState>()
                && repo.HasComponent<Fdp.Toolkit.Perception.Look.LookState>(entity)
                && !(repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.UnderFire>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.UnderFire>(entity)
                     && Fdp.Toolkit.Time.SimClock.TotalTimeOf(repo) - repo.GetComponentRO<Fdp.Toolkit.Combat.Components.UnderFire>(entity).LastTime < HumanGait.LookStepUnderFireSeconds))
            {
                ref readonly var look = ref repo.GetComponentRO<Fdp.Toolkit.Perception.Look.LookState>(entity);
                if (look.HasTarget != 0)
                {
                    toAim = new Vector2(look.Target.X - pos2D.X, look.Target.Y - pos2D.Y);
                    lookStep = toAim.LengthSquared() > 0.01f;
                }
            }

            // ⭐ CE-2528 (part 2) — a SHORT step keeps the body's facing: a person who neither aims nor looks and whose move ends within
            //   HumanGait.ShortStepMetres of him side-steps or backs into it (the aimed gait, faced where he already faces) instead of turning
            //   round to walk it. 📐 uf-car-shootout: a 0.3 m step into cover swung a man 120–180° away from the enemy and back, every 2 s.
            bool shortStep = false;
            // ⭐ CE-13468 (Motion_Domains §5o) — a CIVILIAN walks like a person in a street: WB-1…WB-5 below. A soldier's gait is unchanged (R-247, W-14).
            bool civilian = _civilians && @params.Class == VehicleClass.Pedestrian && repo.HasComponent<Fdp.Toolkit.Civilians.CivilianState>(entity);
            float gaitTurnRate = civilian ? HumanGait.CivilianTurnRate : HumanGait.TurnRate;   // ⭐ WB-1
            if (!aimedPerson && !lookingPerson && !lookStep && !down && @params.Class == VehicleClass.Pedestrian && targetSpeed > 0.01f && nav.HasArrived == 0
                && Vector2.DistanceSquared(pos2D, new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y)) <= HumanGait.ShortStepMetres * HumanGait.ShortStepMetres
                && fwd2D.LengthSquared() > 1e-6f
                // ⭐ CE-13468 WB-5 — a civilian does not back into a spot behind him (the soldier's step into cover): he turns and walks there
                && (!civilian || Vector2.Dot(fwd2D, new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y) - pos2D) >= 0f))
            {
                toAim = fwd2D * 10f;
                shortStep = true;
            }
            bool standAside = false;   // ⭐ R-4485 (CE-13468) — a standing civilian stepping out of a passer's way: the facing gait, no turn
            bool facingMove = aimedPerson || shortStep || lookStep;   // ⭐ CE-2528 — the gait that moves off the heading (W-14d), aimed or stepping · CE-3575 or watching

            // Calculate desired velocity
            // ⭐⭐ CE-3457 (P5, the bug queue; Animals AR-17) — a DRIVING vehicle YIELDS to an animal in its way: it slows so it can stop short of the
            //   first animal body ahead in its hull's lane (a cow on the road, a dog in the street), and stands until it moves off. Never a walker, an
            //   animal, a possessed hull (the player decides) or a rammer (RM-2). 📌 Before, a convoy drove at 6 m/s into a herd and only the herd's own
            //   fear cleared the lane (ua-animal-herd-road).
            float yieldCap = float.MaxValue;   // ⭐⭐ CE-18128 — the speed the give-way allows: never faster, whatever the avoidance asks (📐 ir-dispatch: ordered to brake, it sped up from 3 to 5 m/s into the one ahead)
            bool nudging = false;   // ⭐ CE-18059 — at a walk past an animal that would not leave: never faster, whatever the avoidance asks
            // ⭐⭐ CE-18117 — the gate is no longer "_animals": the same scan now also brakes for a VEHICLE STANDING ahead, which must not depend on the
            //   world having livestock. ⛔ `_animals` alone made the brake vanish in every world without animals — `lc-showcase-square` included, the very
            //   scenario where three police cars and an ambulance hit a standing car.
            if ((_animals || _vehicleYield) && targetSpeed > 0f && !down && @params.Class != VehicleClass.Pedestrian && @params.Class != VehicleClass.Quadruped
                && nav.Mode != KinematicsMode.Manual && !RamOrder.On(repo, entity, out _))
            {
                float yieldSpeed = AnimalYieldSpeed(repo, entity, pos2D, state.Speed < 0f ? -fwd2D : fwd2D, targetSpeed, spatialGrid, in @params,
                    recoverable && HullRecovery.Passing(in ft, in nav), out bool forAnimal);
                byte yielding = yieldSpeed < targetSpeed ? (byte)1 : (byte)0;
                // ⭐⭐ CE-18059 (decided by the coordinator, `2026-12-26`) — an animal that never leaves: after NudgeAfterSeconds of yielding the vehicle NUDGES on at a walk
                //   (how drivers move livestock); VehicleImpactSystem pushes the animal aside, never strikes or crushes it. ⛔ Before: it waited for ever (the watchdog exempts the yield)
                bool frustration = _recovery && repo.HasComponent<FrustrationTicks>(entity);
                // ⭐ CE-13369 — animals only: a car is not pushed aside, it is gone round (below)
                if (yielding != 0 && forAnimal && frustration && (float)repo.GetComponentRO<FrustrationTicks>(entity).YieldingSeconds >= NudgeAfterSeconds)
                {
                    yieldSpeed = MathF.Max(yieldSpeed, MathF.Min(NudgeMps, targetSpeed));
                    nudging = true;
                }
                targetSpeed = MathF.Min(targetSpeed, yieldSpeed);
                if (yielding != 0) yieldCap = yieldSpeed;
                if (frustration)
                {
                    ref readonly var yt = ref repo.GetComponentRO<FrustrationTicks>(entity);
                    float was = (float)yt.YieldingSeconds, now2 = yielding != 0 ? was + dt : MathF.Abs(state.Speed) < PullOutBelowMps ? was : 0f;   // ⭐ CE-18128 — a gap too short to pull out into does not start the wait anew
                    if (yt.YieldingToAnimal != yielding || was != now2)
                    {
                        ref var rw = ref repo.GetComponentRW<FrustrationTicks>(entity);   // the watchdog's exemption and the yield's clock (its own entity)
                        rw.YieldingToAnimal = yielding;
                        rw.YieldingSeconds = (SimDuration)now2;
                    }
                }
                if (recoverable && nav.Mode == KinematicsMode.CustomTrajectory && (ft.BehindParkedSeconds != 0f || yielding != 0 && !forAnimal))
                    GoRound(repo, entity, in nav, in @params, pos2D, fwd2D, tf.Position.Z, state.Speed, yielding != 0 && !forAnimal, dt, spatialGrid);
                if (recoverable && frustration) ft = repo.GetComponent<FrustrationTicks>(entity);   // what this block wrote: the hold below stores the whole component
            }
            Vector2 desiredVelocity = targetHeading * targetSpeed;
            
            // Apply collision avoidance
            // ⭐⭐ CE-3287 (R-3026) — avoidance bends a DRIVING vehicle's own motion round others; a vehicle with no wanted speed (parked,
            //   arrived, held, a wreck) has none, and is not pushed — people walk round it (a person's avoidance is untouched).
            //   ⭐ CE-2321 — nor is a man down: avoidance turned him to face away from whoever came close.
            // ⭐ CE-4040 — the walker whose TURN it is at a doorway (DoorPassageSystem holds the rest) does not give way: the
            //   others stand waiting round the door, and giving way to them pushed him off the doorway's axis for good (a deadlock)
            // ⭐ CE-13369 — nor does a hull going round a parked one on the way it rehearsed: bent off it, it met the parked one or the wall it had cleared
            // ⭐ CE-18124 — nor does a WOUNDED man who stands and waits: 📐 at the collection point he stepped aside for every medic who came to treat him, three of them after him for 150 s
            //   ⭐ CE-13388 — a wounded CIVILIAN only (CE-18124's case: ir-incident-medics' walking casualties): a wounded SOLDIER on his feet in a fight
            //   still steps out of his mates' way. 📐 bc-room-clear: holding his place in the doorway, a team-mate's burst went through him — "no Blue
            //   round hits a Blue man" red from CE-18124's merge on (bisected); with this gate green again
            bool waitsHurt = _health && civilian && targetSpeed <= 0f
                             && Fdp.Toolkit.Combat.Injury.StateOf(repo, entity) == Fdp.Toolkit.Combat.InjuryState.Wounded;
            // ⭐ CE-13406 (ui, cross-lane into terrain's CE-13408) — nor does a person SITTING on a bench: places are 0.6 m apart, and two neighbours pushed themselves to 2.75 m.
            //   The others still walk round him; only his own avoidance is off.
            bool seated = targetSpeed <= 0f && @params.Class == VehicleClass.Pedestrian
                          && Fdp.Toolkit.Combat.Gestures.Of(repo, entity) is Fdp.Toolkit.Combat.GestureKind.Sitting or Fdp.Toolkit.Combat.GestureKind.SittingTalking;
            // ⭐ CE-13480 (ui, cross-lane) — nor does a civilian taking the LAST step onto an exact place (a move with an arrival radius this small): beside a
            //   seated neighbour the avoidance walked him round and round, and he sat up to a metre off the bench
            bool stepsOnto = civilian && @params.Class == VehicleClass.Pedestrian && nav.ArrivalRadius > 0f && nav.ArrivalRadius <= ExactPlaceRadiusM
                             && Vector2.DistanceSquared(pos2D, new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y)) <= ExactPlaceStepM * ExactPlaceStepM;
            // ⭐⭐ CE-13434 — and a civilian who stands in the way of a civilian vehicle that has waited for him steps aside
            if (_waiting.Count != 0 && targetSpeed <= 0f && !down && !waitsHurt && !seated && StepsAside(repo, entity, pos2D, tf.Position.Z, in @params, out var aside)) { desiredVelocity = aside; gaitTurnRate = HumanGait.TurnRate; }   // ⭐ CE-13468 — out of a vehicle's way he turns as fast as he can
            // ⭐⭐ R-4485 (CE-13468; supersedes WB-2 "a standing civilian ignores other people") — PEOPLE ARE NOT STATIC PILLARS: a standing civilian YIELDS to whoever is
            //   COMING at him (a person walking, a vehicle on the move — the avoidance's own time-to-collision gate picks who would hit him), never to a body that only
            //   stands by (overlap is the contact rule's, R-5088). The step is below: at a walking pace, his facing kept. Once the other has passed he is no longer on a
            //   collision course, so he stands again — no step back, no reaction every tick (the hysteresis is the passer's going, not a timer).
            bool comingOnly = civilian && targetSpeed <= 0f;
            Vector2 avoidanceVelocity = (@params.Class != VehicleClass.Pedestrian && targetSpeed <= 0f) || down || waitsHurt || seated || stepsOnto || doorTurn || (recoverable && HullRecovery.Passing(in ft, in nav))
                ? desiredVelocity
                : ApplyCollisionAvoidance(desiredVelocity, pos2D, tf.Position.Z, facingMove ? movedBefore : fwd2D * state.Speed,
                                          spatialGrid, @params, repo, entity, comingOnly);
            // ⭐⭐ R-4485 — his yield is a SIDE-STEP: at StandAsideMps, facing where he faced (the facing gait, as a short step), then WB-3 stands him again. ⛔ Never a turn to
            //   face each push — the erratic turning was the fault, not the avoidance (the user). A vehicle that waited for him (CE-13434) is the step-aside's own.
            if (GaitTrace.On && comingOnly) GaitTrace.Raw = avoidanceVelocity;   // ⛔ TEMP CE-13468 trace
            if (comingOnly && desiredVelocity == Vector2.Zero && !down && !waitsHurt && !seated && fwd2D.LengthSquared() > 1e-6f
                && avoidanceVelocity.LengthSquared() >= HumanGait.StopSnapMps * HumanGait.StopSnapMps)
            {
                // ⭐ OUT OF HIS LINE, not ahead of him: the step is across the nearest comer's way, on the side the dodge chose (📐 the raw dodge alone backed the stander 1.4 m
                //   down the passage in front of the walker)
                var across = AcrossTheComer(repo, entity, pos2D, avoidanceVelocity, spatialGrid, out bool clearOfLine);
                if (clearOfLine) avoidanceVelocity = Vector2.Zero;
                else
                {
                    var stepWay = across.LengthSquared() > 1e-6f ? across : Vector2.Normalize(avoidanceVelocity);
                    // ⭐ never a step BACK: a side behind him is stepped to on a slant, at most StepAsideMaxOffRad off his facing (📐 city-life Park crowd 12: a side 125° behind
                    //   him, the facing gait's backing pace made it a 2.5 s walk backwards — W1 red at 6 s)
                    float off = HumanGait.SignedAngle(fwd2D, stepWay);
                    if (MathF.Abs(off) > HumanGait.StepAsideMaxOffRad)
                    {
                        float a = MathF.CopySign(HumanGait.StepAsideMaxOffRad, off), c = MathF.Cos(a), sn = MathF.Sin(a);
                        var f = Vector2.Normalize(fwd2D);
                        stepWay = new Vector2(f.X * c - f.Y * sn, f.X * sn + f.Y * c);
                    }
                    avoidanceVelocity = stepWay * HumanGait.StandAsideMps;
                    toAim = fwd2D * 10f;
                    standAside = facingMove = true;
                }
            }
            // ⭐ CE-13468 (W1) — a civilian on a SHORT step whose dodge points more than StepAsideMaxOffRad behind him STOPS: he does not walk backwards away from
            //   somebody. 📐 crowd-panic Concertgoer 90 — in the east gate's jam the dodge flipped east / west-south-west every 0.2 s and carried him 150° off his heading.
            //   ⛔ Not a slant (tried): a dodge straight back, slanted, sidled a man up to a stranger at his destination (CE13378's control, 1.46 m — inside arm's reach);
            //   ⛔ nor "a bent walk under 0.3 m/s stands" (tried): its brake overshot into the same reach
            if (civilian && shortStep && fwd2D.LengthSquared() > 1e-6f && avoidanceVelocity.LengthSquared() > 1e-6f
                && MathF.Abs(HumanGait.SignedAngle(fwd2D, avoidanceVelocity)) > HumanGait.StepAsideMaxOffRad)
                avoidanceVelocity = Vector2.Zero;
            // ⭐ CE-13468 WB-4 — a walking civilian's dodge is never faster than he wants to walk, and eases in from the velocity he had (no 6 m/s kick on and off)
            bool easedCivilian = civilian && targetSpeed > 0f && avoidanceVelocity != desiredVelocity;
            if (easedCivilian)
            {
                float dodge = avoidanceVelocity.Length();
                if (dodge > targetSpeed) avoidanceVelocity *= targetSpeed / dodge;
                // ⭐ CE-13468 (§5o.1, W2) — a dodge that all but cancels his walk is a WAIT, not a creep. Walking, he stops when the EASED dodge falls under
                //   StopSnapMps (WB-3 then stops him). Stopped, he sets off again only when the way opens: straight on if the dodge's FORWARD part allows it,
                //   else toward the (un-eased) dodge itself, which the gait turns him to first (SpeedTarget: nobody walks 30° off his heading). In a crowd the
                //   raw dodge can flip ±1 m/s sideways every tick, which the ease averages into a ~0.2 m/s press into the bodies; flipping, it never stays within
                //   30° of him, so he stands.
                //   📐 city-life Park crowd 5 / crowd-panic Concertgoer 58 crept at 0.06–0.08 m/s for seconds; a 0.9 m gap between two standers, 0.19 m/s for 7 s
                Vector2 raw = avoidanceVelocity;
                float ahead = Vector2.Dot(avoidanceVelocity, desiredVelocity) / MathF.Max(desiredVelocity.Length(), 1e-6f);
                avoidanceVelocity = movedBefore + (avoidanceVelocity - movedBefore) * MathF.Min(1f, MathF.Max(dt, 0f) / HumanGait.AvoidEaseSeconds);
                bool wasWalking = movedBefore.LengthSquared() >= HumanGait.StopSnapMps * HumanGait.StopSnapMps;
                if (GaitTrace.On) { GaitTrace.Raw = raw; GaitTrace.Ahead = ahead; GaitTrace.Walking = wasWalking; }   // ⛔ TEMP CE-13468 trace
                if (wasWalking) { if (avoidanceVelocity.LengthSquared() < HumanGait.StopSnapMps * HumanGait.StopSnapMps) avoidanceVelocity = Vector2.Zero; }
                else avoidanceVelocity = raw.LengthSquared() < HumanGait.StopSnapMps * HumanGait.StopSnapMps ? Vector2.Zero : raw;   // ⭐ stopped: the dodge itself, his accel the ramp (📐 city-life Park crowd 4: eased from rest, a flipping dodge held him at 0.05 m/s for 2 s)
            }
            
            // Speed control
            float targetSpeedAfterAvoidance = avoidanceVelocity.Length();
            if (nudging && targetSpeedAfterAvoidance > NudgeMps) { avoidanceVelocity *= NudgeMps / targetSpeedAfterAvoidance; targetSpeedAfterAvoidance = NudgeMps; }   // ⭐ CE-18059
            if (targetSpeedAfterAvoidance > yieldCap) { avoidanceVelocity *= yieldCap / targetSpeedAfterAvoidance; targetSpeedAfterAvoidance = yieldCap; }
            float speedSign = 1f;

            if (nav.ReverseAllowed == 1 && targetSpeedAfterAvoidance > 0.01f)
            {
                if (Vector2.Dot(fwd2D, targetHeading) < 0f)
                {
                    speedSign = -1f;
                }
            }

            // ⭐ CE-3145 (R-247) — a PERSON turns on the spot and walks where he faces (HumanGait); a vehicle steers.
            bool person = @params.Class == VehicleClass.Pedestrian;

            // Pure Pursuit steering
            float steerAngle = person ? 0f : PurePursuitController.CalculateSteering(
                pos2D,
                fwd2D,
                avoidanceVelocity,
                state.Speed,
                @params.WheelBase,
                @params.LookaheadTimeMin,
                @params.LookaheadTimeMax,
                @params.MaxSteerAngle,
                speedSign < 0f);

            // Cornering speed limit
            // ⭐ CE-4345 — the inverse of the integrator's steer limit (BicycleModel.SteerLimit), one relation for both: R = L / tan δ, v ≤ √(a·R)
            float maxCorneringSpeed = MathF.Abs(steerAngle) > 0.01f
                ? BicycleModel.MaxCorneringSpeed(steerAngle, @params.WheelBase, @params.MaxLatAccel)
                : float.MaxValue;

            float finalTargetSpeed = MathF.Min(targetSpeedAfterAvoidance, maxCorneringSpeed) * speedSign;
            // ⭐⭐ CE-13004 (MF-1 B-2 VG-3; 📄 docs/DESIGN_Terrain_Height.md §10.1) — a HULL's speed falls with the grade under it (the plane of its four corners,
            //   B-2a's pose: one reading), toward a crawl at its type's rating. 📐 PROBES_Trench_Slope Q3: an M1 and a technical kept 8 m/s on 19°.
            if (!person) finalTargetSpeed *= HullGradeFactor(in @params, pos2D, fwd2D, tf.Position.Z, speedSign);
            // ⭐⭐ CE-13003 (MF-1a SL-1/SL-2; 📄 docs/DESIGN_Terrain_Height.md §10) — a person ON THE GROUND keeps Tobler's share of his speed for the grade
            //   along his travel (a stair, a floor, a roof is never a grade). 📐 PROBES_Trench_Slope Q2: 2.0 m/s on the flat, on 25° and on a 45° berm flank.
            bool onGround = person && _terrain != null && GroundGrade.OnGround(_terrain, pos2D, tf.Position.Z);
            Vector2 groundAt = pos2D;
            if (person)
            {
                finalTargetSpeed = facingMove
                    ? targetSpeedAfterAvoidance * HumanGait.FacingSpeedFactor(fwd2D, avoidanceVelocity)   // ⭐ CE-3195 W-14d — no turn-first
                    : HumanGait.SpeedTarget(fwd2D, avoidanceVelocity, targetSpeedAfterAvoidance);   // far off ⇒ turn first
                if (onGround && avoidanceVelocity.LengthSquared() > 1e-6f)
                    finalTargetSpeed = HumanGait.SlopeSpeed(finalTargetSpeed, GroundGrade.Along(_terrain!, groundAt, Vector2.Normalize(avoidanceVelocity)));
            }

            if (finalTargetSpeed < 0f)
                finalTargetSpeed = MathF.Max(finalTargetSpeed, -@params.MaxSpeedRev);
            else
                finalTargetSpeed = MathF.Min(finalTargetSpeed, @params.MaxSpeedFwd);
            
            // ⭐ CE-4622 K-3 (Checkpoint CP-3, KV-2) — a RAMMING hull whose engine is dead (a Mobility wound) or that is destroyed COASTS: nobody
            //   brakes it, it rolls on at the rolling resistance's deceleration (a bomber does not stop for a dead engine). Any other stopped vehicle brakes.
            bool coast = !person && RamOrder.On(repo, entity, out _)
                         && (wreck || (_health && Fdp.Toolkit.Physics.BodyParts.Wounds.Has(repo, entity, Fdp.Toolkit.Tkb.Domain.WoundEffect.Mobility)));
            if (coast) finalTargetSpeed = MathF.Min(finalTargetSpeed, MathF.Max(0f, state.Speed));   // never driven on
            float accel = SpeedController.CalculateAcceleration(
                state.Speed,
                finalTargetSpeed,
                @params.AccelGain,
                @params.MaxAccel,
                coast ? CoastDecel : person ? MathF.Max(@params.MaxDecel, HumanGait.StopDecel) : @params.MaxDecel);
            // ⭐ CE-13468 WB-4 — the eased velocity IS the filter: his speed follows it within his limits. ⛔ Through the proportional controller as well, the two lags
            //   made a ~7 s one, and a man starting in a crowd crept
            if (easedCivilian && dt > 0f)
                accel = Math.Clamp((finalTargetSpeed - state.Speed) / dt, -MathF.Max(@params.MaxDecel, HumanGait.StopDecel), @params.MaxAccel);
            
            // Integrate: a person's gait, else the bicycle model
            Vector2 stepFrom = pos2D;
            float yawRate;
            Vector2 planarOut = default;
            bool bent = avoidanceVelocity != desiredVelocity;
            Vector2 pos0 = pos2D, fwd0 = fwd2D; var state0 = state;
            // ⭐ CE-2450 / CE-2552 — THE person's PATH step (the give-way dropped): from where he stood, at the PATH's speed target too (the bent one may
            //   say "turn first" and hold him at ~0) — one rule, used for a bent step into a wall (CE-2450) and one the on-mesh guard slid back (CE-2552)
            float PathStep(ref Vector2 p, ref Vector2 f, ref VehicleState st, out Vector2 planar)
            {
                p = pos0; f = fwd0; st = state0;
                float pathSpeed = desiredVelocity.Length();
                float pathTarget = facingMove ? pathSpeed * HumanGait.FacingSpeedFactor(fwd0, desiredVelocity)
                                               : HumanGait.SpeedTarget(fwd0, desiredVelocity, pathSpeed);
                pathTarget = MathF.Min(pathTarget, @params.MaxSpeedFwd > 0f ? @params.MaxSpeedFwd : float.MaxValue);
                if (onGround && desiredVelocity.LengthSquared() > 1e-6f)   // ⭐ CE-13003 — the path's step feels the same grade
                    pathTarget = HumanGait.SlopeSpeed(pathTarget, GroundGrade.Along(_terrain!, groundAt, Vector2.Normalize(desiredVelocity)));
                float pathAccel = SpeedController.CalculateAcceleration(state0.Speed, pathTarget, @params.AccelGain, @params.MaxAccel,
                                                                        MathF.Max(@params.MaxDecel, HumanGait.StopDecel));
                return IntegratePerson(ref p, ref f, ref st, out planar, desiredVelocity, movedBefore, toAim,
                                       aimedPerson || lookingPerson || shortStep || lookStep, pathSpeed, pathAccel, dt, gaitTurnRate);
            }
            if (person)
            {
                yawRate = IntegratePerson(ref pos2D, ref fwd2D, ref state, out planarOut, avoidanceVelocity, movedBefore, toAim,
                                          aimedPerson || lookingPerson || shortStep || lookStep || standAside, targetSpeedAfterAvoidance, accel, dt, gaitTurnRate);
                // ⭐⭐ CE-2450 (CE-6014's rule for a hull, now for a PERSON) — AVOIDANCE NEVER WALKS A MAN INTO A WALL: when avoidance bent his
                //   step and the bent step crosses a closed barrier, his PATH's step is taken instead (the give-way is dropped for this tick).
                //   📌 Live (pc-defend-house): a rifleman 0.38 m off his path beside a wall had every bent step refused below (FinishMove's
                //   bentWalker trace) — speed 0, turning on the spot — for minutes, while his neighbour walked on.
                // ⭐ CE-13469 — a standing man still rolling out a nudge is traced too, though nobody bends his step any more: 📐 in a shop's doorway he slid on into the door's jamb
                if ((bent || desiredVelocity.LengthSquared() < 1e-4f && state.Speed > 0.01f) && _terrain != null && dt > 0f
                    && CrossesClosedBarrier(stepFrom, tf.Position.Z, pos2D, _terrain.SurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z)))
                {
                    yawRate = PathStep(ref pos2D, ref fwd2D, ref state, out planarOut);
                    bent = false;
                    // ⭐⭐ CE-13469 (the user, live: "… then left the house through its side wall") — a man with no way of his own has no path to step along: that step is the nudge's speed running out, and it ran
                    //   out THROUGH the wall, traced by nobody (bent is false now). 📐 lc-showcase-dog-attack: a passer-by sheltering in a shop, nudged by another, braked 1.1 → 0.3 m/s across its side wall. He stops at it
                    if (desiredVelocity.LengthSquared() < 1e-4f && CrossesClosedBarrier(stepFrom, tf.Position.Z, pos2D, _terrain.SurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z)))
                    {
                        pos2D = stepFrom; state.Speed = 0f; planarOut = default;
                    }
                }
                // ⭐⭐ CE-13376 (R-5088 / STEER_Coordinator_To_Terrain_Contact_Rule_Go; S6 design §5.3) — a CIVILIAN never walks INTO a body: his new position is pushed
                //   back by half its overlap with every person within ContactDistanceM of where they stood at the tick's start (they do the same from their side), so a
                //   crowd at a gate presses and queues instead of passing through itself. 📐 Before: 4.6 people/(m·s) through a 3 m gate (a real crowd ~1.3–1.9).
                //   ⛔ Never through a wall: a push that crosses a closed barrier is dropped. Soldiers keep today's avoidance (not decided for them).
                if (dt > 0f && civilian)
                {
                    var pushed = ContactPush(pos2D, tf.Position.Z, entity, spatialGrid, repo);
                    if (pushed != pos2D && (_terrain == null || !CrossesClosedBarrier(pos2D, tf.Position.Z, pushed, _terrain.SurfaceZ(pushed.X, pushed.Y, tf.Position.Z))))
                        pos2D = pushed;
                }
            }
            else
            {
                yawRate = BicycleModel.Integrate(ref pos2D, ref fwd2D, ref state, steerAngle, accel, dt, @params.WheelBase,
                    nav.ReverseAllowed == 1 ? @params.MaxSpeedRev : 0f,   // ⭐ CE-2167 (V5) — reverse when allowed
                    @params.MaxSpeedFwd > 0f ? @params.MaxSpeedFwd : float.MaxValue,   // 0 = an unknown profile (CE-103): no cap
                    @params.MaxLatAccel);   // ⭐ CE-4345 — the turn falls with speed
                // ⭐⭐ CE-6014 (found by CE-4598 B-1; 📄 docs/DESIGN_Vehicle_Breaching.md §7.8) — AVOIDANCE NEVER STEERS A HULL INTO A WALL: when
                //   avoidance bent this step and the bent step is one the hull guard would hold, the PATH's step is taken instead (the swerve is
                //   dropped for this tick). 📌 RoadblockBlastScenarioTests: an IFV swerved round a man down 4 m off its line and crossed a 3 m
                //   wall beside the gate; once the guard saw free walls (B-1) it was held there, swerved again after every back-out, and never
                //   arrived. Only a step avoidance bent pays the extra trace.
                if (avoidanceVelocity != desiredVelocity && _terrain != null && HullClearance.HasHull(in @params) && dt > 0f)
                {
                    var from = new Vector2(tf.Position.X, tf.Position.Y);
                    var facing = FacingOf(tf.Rotation);
                    // the swerve is judged a short way AHEAD (a second at this speed, ≥ 2 m), not one step: a step at a time the hull turns
                    // toward the wall long before a single step meets it, and then no step — the path's either — gets it out
                    float ahead = MathF.Max(MathF.Abs(state.Speed) * SwerveLookaheadSeconds, SwerveLookaheadMinM) * (state.Speed < 0f ? -1f : 1f);
                    var bentAhead = pos2D + fwd2D * ahead;
                    float zBent = _terrain.HullSurfaceZ(bentAhead.X, bentAhead.Y, tf.Position.Z);
                    if (HullClearance.StepBlocked(_terrain, from, facing, tf.Position.Z, bentAhead, fwd2D, zBent, @params.Length, @params.Width))
                    {
                        float pathSteer = PurePursuitController.CalculateSteering(pos0, fwd0, desiredVelocity, state0.Speed, @params.WheelBase,
                            @params.LookaheadTimeMin, @params.LookaheadTimeMax, @params.MaxSteerAngle, speedSign < 0f);
                        var pathPos = pos0; var pathFwd = fwd0; var pathState = state0;
                        float pathYaw = BicycleModel.Integrate(ref pathPos, ref pathFwd, ref pathState, pathSteer, accel, dt, @params.WheelBase,
                            nav.ReverseAllowed == 1 ? @params.MaxSpeedRev : 0f,
                            @params.MaxSpeedFwd > 0f ? @params.MaxSpeedFwd : float.MaxValue,
                            @params.MaxLatAccel);
                        float zPath = _terrain.HullSurfaceZ(pathPos.X, pathPos.Y, tf.Position.Z);
                        if (!HullClearance.StepBlocked(_terrain, from, facing, tf.Position.Z, pathPos, pathFwd, zPath, @params.Length, @params.Width))
                        {
                            pos2D = pathPos; fwd2D = pathFwd; state = pathState; yawRate = pathYaw;
                        }
                    }
                }
            }

            // ⭐⭐ CE-18130 — A TURN WHOSE TAIL WOULD SWING INTO THE WALL BESIDE IT IS TAKEN GENTLER: half the steer, a quarter, then straight on; the first that is free. ⛔ Was: the guard held it, and backing
            //   ran its tail into the same wall. 📐 lc-showcase-square: a police car 20 cm beside a shop front stood 100 s with the street ahead of it free. A nose at a wall has no free step: held as before
            // ⭐⭐ CE-18137 — and so is one whose tail would swing over SOMEBODY beside it (a civilian vehicle); no free step: it stands
            bool slowTurn = !person && recoverable && dt > 0f && speedSign > 0f && MathF.Abs(steerAngle) > TailSwingSteerRad && MathF.Abs(state0.Speed) < TailSwingMaxMps;
            bool heldBySomeone = false;   // ⭐ CE-13434 — no step it can take misses him: it backs out, as from a wall
            bool atSomeone = slowTurn && IsCivil(repo, entity) && SwingsOverSomeone(repo, entity, pos0, fwd0, pos2D, fwd2D, in @params, spatialGrid);
            if (slowTurn && (atSomeone || _terrain != null
                && HullClearance.StepBlocked(_terrain, pos0, fwd0, tf.Position.Z, pos2D, fwd2D, _terrain.HullSurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z), @params.Length, @params.Width)))
            {
                bool gentler = false;
                // ⛔ never at a person: the turn it gives up may be the one round a man
                for (int k = PersonBeforeNose(repo, entity, pos0, fwd0, in @params, spatialGrid) ? 3 : 0; k < 3; k++)
                {
                    var gp = pos0; var gf = fwd0; var gs = state0;
                    float gentle = k == 0 ? steerAngle * 0.5f : k == 1 ? steerAngle * 0.25f : 0f;
                    float gy = BicycleModel.Integrate(ref gp, ref gf, ref gs, gentle, accel, dt, @params.WheelBase, 0f, @params.MaxSpeedFwd > 0f ? @params.MaxSpeedFwd : float.MaxValue, @params.MaxLatAccel);
                    if (gs.Speed <= 0f || _terrain != null && HullClearance.StepBlocked(_terrain, pos0, fwd0, tf.Position.Z, gp, gf, _terrain.HullSurfaceZ(gp.X, gp.Y, tf.Position.Z), @params.Length, @params.Width)) continue;
                    if (atSomeone && SwingsOverSomeone(repo, entity, pos0, fwd0, gp, gf, in @params, spatialGrid)) continue;
                    pos2D = gp; fwd2D = gf; state = gs; yawRate = gy; gentler = true;
                    break;
                }
                if (atSomeone && !gentler) { pos2D = pos0; fwd2D = fwd0; state.Speed = 0f; yawRate = 0f; heldBySomeone = true; }
            }

            // ⭐ CE-2304 — an AI WALKER's step stays on the walkable mesh too (CE-3181's rule for an operator's, ManualMotion.KeepOnNavmesh):
            //   his path is on the mesh, but avoidance pushes him off it, and with nothing to stop it, through a wall. 📌 Live in
            //   sq-defend-house a rifleman ended 1 m outside the house he was posted in. Only a step avoidance bent is checked — the
            //   path-following step stays on the path (CE-3115, CE-3145), and that keeps the navmesh queries off the open-ground walkers.
            // ⭐⭐ CE-2552 (R-2164) — and when the guard SLIDES HIM BACK along his path, his PATH's step is taken instead (CE-2450's give-way drop): off the
            //   mesh, the guard's slide is the mesh's nearest point, and on a narrow strip (a stair's walkable mesh, once a body radius is eroded off it)
            //   that point is the path's own corner BEHIND him. The path step follows the corridor; it too is never slid back. 📐 pc-defend-house: two
            //   riflemen side by side on OBJ's 1 m stair were pushed apart off its strip and slid back to their path corners every other tick, and stood
            //   there the whole run (the guard off, both climbed in 8 s). ⛔ Tried and dropped (each turned village-street-mg-flank and pc-corridor-fight
            //   red): the path step for EVERY bent step leaving the mesh, and a bent step held where he was.
            // ⭐ CE-2557 (R-2165) — and a path step the guard would HOLD (no slide within reach) is taken as it is when his PATH itself leaves the
            //   mesh at his height (its target point is off it — a path off a stair's SIDE onto the floor below); ⛔ any held path step (tried): on
            //   CE-2552's strip it walked the men off it. 📐 bt-window-duel: the window man's path steps off House A's stair side at z 0.6 onto the floor 0.4 m below;
            //   bent by avoidance, every step was held there and he stood at speed 3 for the rest of the run.
            Vector2? keptPlanar = null;
            if (person && dt > 0f && bent
                && !(_aboard && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity))   // ⭐ CE-3824 — the WORLD mesh is not the floor of a man aboard a moving building (the band's water and rim lie under a beached craft's deck); its walls are traced (CE-3607)
                && repo.HasSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>())
            {
                var navmesh = repo.GetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()!;
                uint navLayer = (uint)Fdp.Toolkit.Navigation.NavLayerSelection.For(repo, entity, MoveMask(repo, entity));   // ⭐ CE-13062 (A2) — the move's own mask
                var attempted = pos2D;
                if (ManualMotion.KeepOnNavmesh(navmesh, navLayer, stepFrom, ref pos2D, tf.Position.Z))
                {
                    // slid back, or no way along his path at all — on a step that went his way (⛔ any step: village-street-mg-flank's assault red)
                    if (Vector2.Dot(pos2D - stepFrom, targetHeading) <= 0f && Vector2.Dot(attempted - stepFrom, targetHeading) > 0f)
                    {
                        yawRate = PathStep(ref pos2D, ref fwd2D, ref state, out planarOut);
                        var path = pos2D;
                        if (ManualMotion.KeepOnNavmesh(navmesh, navLayer, stepFrom, ref pos2D, tf.Position.Z))
                        {
                            float along = Vector2.Dot(pos2D - stepFrom, targetHeading);
                            // the path step is never slid back; nor HELD where his path itself leaves the mesh at his height (CE-2557)
                            if (along < 0f || (along <= 0f && !ManualMotion.IsOnMesh(navmesh, navLayer, targetPos, tf.Position.Z))) pos2D = path;
                        }
                    }
                    keptPlanar = (pos2D - stepFrom) / dt;
                    // ⭐ CE-13468 (the coordinator's answer 2) — a CIVILIAN whose dodge the guard turned into a slide along the wall turns to the slide (at his rate)
                    //   and walks it, instead of sliding on facing the wall. 📐 crowd-panic Concertgoer 128: facing −133°, slid east for 2 s (W1). A soldier as before.
                    if (civilian && keptPlanar.Value.LengthSquared() > HumanGait.StopSnapMps * HumanGait.StopSnapMps)
                    {
                        fwd2D = fwd0;
                        yawRate = HumanGait.FacingTurn(ref fwd2D, keptPlanar.Value, dt, gaitTurnRate) / dt;
                    }
                }
            }

            if (nav.ReverseAllowed == 0 && state.Speed < 0f)
            {
                state.Speed = 0f;
            }

            // ⭐ 5d-3 — the speed controller is proportional, so a held entity's speed only DECAYS towards 0 and it creeps on;
            //   held means standing, so the last crawl is cut.
            if (nav.IsBlocked != 0 && MathF.Abs(state.Speed) < HeldStopSpeed)
            {
                state.Speed = 0f;
            }

            // ⭐ CE-13468 WB-3 — standing is standing: a civilian told to stop, all but stopped, stops (and writes no velocity)
            if (civilian && finalTargetSpeed == 0f && state.Speed < HumanGait.StopSnapMps)
            {
                state.Speed = 0f;
                keptPlanar = null;
            }

            // Update progress (for trajectory/road modes)
            if (nav.Mode == KinematicsMode.CustomTrajectory)
            {
                // ⭐ CE-2059 — only the motion ALONG the path is progress (targetHeading is the path tangent here); a turn
                //   or a sideways drift no longer counts. ⚠ Not for the homing leg's direct heading, which is not a tangent —
                //   progress is already at the end there.
                // ⭐ CE-3145 — a person's progress is his position projected on the segment he walks (HumanGait.Progress)
                if (person && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var walked) && walked.IsLooped == 0)
                    nav.ProgressS = HumanGait.Progress(in walked, nav.ProgressS, pos2D);
                else
                {
                    // ⭐ CE-2167 (V5) — the way it MOVES, not the way it faces: a vehicle backing along its path makes progress too
                    //   (it froze: the forward vector points against the tangent while reversing).
                    var travel = state.Speed < 0f ? -fwd2D : fwd2D;
                    float along = MathF.Max(0f, Vector2.Dot(travel, progressTangent ?? targetHeading));
                    nav.ProgressS += MathF.Abs(state.Speed) * dt * along;
                    // ⭐ CE-3452 — a vehicle MOVING but heading more than ~75° off the tangent at its progress gains (almost) nothing by the tangent: then its
                    //   progress is the point of the path it is ON, ahead within the lookahead (a path starting at an angle to its heading). Only then — in a
                    //   corner the tangent still gains, and an early jump would move the aim point and cut it (the CE-3029 clearance rails)
                    if (along < PathProgress.StuckAlong && MathF.Abs(state.Speed) > PathProgress.StuckSpeed
                        && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var driven))
                        nav.ProgressS = PathProgress.OnPathAhead(in driven, nav.ProgressS, pos2D, MathF.Max(PathLookahead(in @params, MathF.Abs(state.Speed)), 5f), travel);
                }
            }
            else if (nav.Mode == KinematicsMode.RoadGraph)
            {
                nav.ProgressS += state.Speed * dt;
            }
            
            // ⭐ CE-13369 — a hull that has had to do with a parked vehicle on this move is guarded against the vehicles about it as against a wall: turning back into the lane its TAIL swept the parked one, and
            //   the brake looks only ahead. And one that TURNS at a manoeuvring speed: 📐 ir-incident-medics' ambulance set off 20 cm beside an abandoned car, its tail swung into it at 3 m/s, and the
            //   knock killed the man aboard. Every other vehicle pays nothing; one ordered to ram is not held
            bool bumped = false;
            bool guarded = recoverable && (ft.PastParkedM > 0f || MathF.Abs(state.SteerAngle) > TailSwingSteerRad && MathF.Abs(state.Speed) < TailSwingMaxMps)
                           && !RamOrder.On(repo, entity, out _);
            Span<ParkedHull> about = guarded ? stackalloc ParkedHull[MaxParked] : default;
            if (guarded)
            {
                about = about[..StandingAbout(repo, entity, pos0, tf.Position.Z, spatialGrid, about)];
                bumped = Bumps(about, in @params, pos0, fwd0, pos2D, fwd2D);
                if (bumped) { pos2D = pos0; fwd2D = fwd0; state.Speed = 0f; yawRate = 0f; }
            }
            if (GaitTrace.On && person) GaitTrace.Line(repo, entity, dt, targetSpeed, desiredVelocity, avoidanceVelocity, fwd0, fwd2D, state.Speed, aimedPerson, lookingPerson, shortStep, lookStep, bent, keptPlanar.HasValue, pos0, pos2D);   // ⛔ TEMP CE-13468 trace
            bool held = FinishMove(repo, entity, ref state, ref nav, ref tf, ref vel, pos2D, fwd2D,
                keptPlanar ?? (facingMove ? (state.Speed > 0f ? planarOut : Vector2.Zero) : fwd2D * state.Speed), yawRate, person, dt,
                bentWalker: person && bent, hull: @params) || bumped || heldBySomeone;

            // ⭐⭐ CE-3286 — the wall held this hull: at its move's end it has ARRIVED (the nose met the wall); else, held HoldSeconds, it backs out
            if (recoverable)
            {
                var at = new Vector2(tf.Position.X, tf.Position.Y);
                var facing = FacingOf(tf.Rotation);
                if (!held)
                {
                    if (ft.WallHeldSeconds != 0f) { ft.WallHeldSeconds = 0f; repo.SetComponent(entity, ft); }
                    return;
                }
                bool forward = finalTargetSpeed >= 0f;
                var toEnd = HullClearance.EndPoint(_trajectoryPool, in nav, nav.Mode == KinematicsMode.CustomTrajectory) - at;
                float tol = nav.ArrivalRadius > 0f ? nav.ArrivalRadius : DefaultTrajectoryArrivalRadius;
                // ⭐ CE-3947 — and on the end's LEVEL: 📐 nav-turn-into-ramp — over an underground deck the car's nose met a wall 1.2 m from the end, on the ground
                //   above it, and was "arrived"; off its level the wall is the stall guard's (a replan from here), never an arrival
                if (forward && toEnd.Length() <= @params.Length * 0.5f + tol && Vector2.Dot(facing, toEnd) > 0f
                    && OnLevelOf(in @params, tf.Position, HullClearance.EndPoint3(_trajectoryPool, in nav, nav.Mode == KinematicsMode.CustomTrajectory)))
                {
                    nav.HasArrived = 1;   // a point beside a wall is reached when the nose meets the wall
                    repo.SetComponent(entity, nav);
                    ft.WallHeldSeconds = 0f;
                }
                else
                {
                    if (heldBySomeone) { ft.YieldingToAnimal = 1; ft.YieldingSeconds = (SimDuration)((float)ft.YieldingSeconds + dt); }   // ⭐ CE-13434 — it waits for him: he steps aside, and the watchdog does not fail the move meanwhile
                    ft.WallHeldSeconds += dt;
                    if (ft.WallHeldSeconds >= HullRecovery.HoldSeconds && ft.Recoveries < HullRecovery.MaxRecoveries)
                    {
                        // ⭐ CE-13369 — held by the vehicle BESIDE it: straight on past it first, and turn when the tail is clear, as a driver pulls out; the next try is straight back
                        ft.PastParkedM = bumped ? @params.Length : 0f;
                        if (bumped) ft.StraightNext = 1;
                        bool pullOut = bumped && (ft.Recoveries & 1) == 0;
                        HullRecovery.Begin(ref ft, (sbyte)(forward == pullOut ? 1 : -1), facing, AimOf(in nav, in @params, at, state.Speed) - at);
                    }
                }
                repo.SetComponent(entity, ft);
            }
        }

        /// <summary>Two sides of a fight: each has one, neither is neutral, and they differ.</summary>
        private static bool Foes(EntityRepository repo, Entity a, Entity b)
            => repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(a) && repo.HasComponent<EntityInfo>(b)
               && repo.GetComponentRO<EntityInfo>(a).ForceId is var x && repo.GetComponentRO<EntityInfo>(b).ForceId is var y && x != y && x != ForceId.Neutral && y != ForceId.Neutral;

        /// <summary>A vehicle of the civilians: the emergency services' too.</summary>
        private static bool IsCivil(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(e) && repo.GetComponentRO<EntityInfo>(e).ForceId == ForceId.Neutral;

        /// <summary>⭐ <c>CE-18137</c> — the room (m) a turning hull's side and tail keep to somebody beside it: his own half width.</summary>
        private const float SwingClearM = 0.35f;

        /// <summary>
        /// ⭐⭐ <c>CE-18137</c> — does this step swing the hull's side or tail (all behind its front quarter; the nose has its own rules) over a living person on the ground — further over him than it was?
        /// 📐 lc-showcase-square, 322 s: the ambulance waited until the paramedic had stepped out of its outline, then turned hard away, and its tail swung over him. 0 B.
        /// </summary>
        private static bool SwingsOverSomeone(EntityRepository repo, Entity self, Vector2 pos0, Vector2 fwd0, Vector2 pos, Vector2 fwd, in VehicleParams p, SpatialHashGrid grid)
        {
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(pos0, p.Length * 0.5f + 2f, near);
            for (int i = 0; i < n; i++)
            {
                var (other, at) = near[i];
                if (other.IsNull || other == self) continue;
                float now = Depth(at, pos, fwd, in p);
                if (now <= 0f || now <= Depth(at, pos0, fwd0, in p) + 1e-4f || Vector2.Dot(at - pos, fwd) > 0.25f * p.Length) continue;
                if (!repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian) continue;
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) continue;
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(other)
                    && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(other).Current <= 0f) continue;
                return true;
            }
            return false;

            // how far inside the hull's outline, widened by his half width, he is (m; <= 0: outside)
            static float Depth(Vector2 at, Vector2 c, Vector2 f, in VehicleParams p)
            {
                var d = at - c;
                return MathF.Min(0.5f * p.Length + SwingClearM - MathF.Abs(Vector2.Dot(d, f)), 0.5f * p.Width + SwingClearM - MathF.Abs(d.X * f.Y - d.Y * f.X));
            }
        }

        /// <summary>⭐ <c>CE-13438</c> — how long (s) a try to back out waits for a person in its way before it is given up.</summary>
        public const float PersonBehindSeconds = 8f;

        /// <summary>⭐ <c>CE-18130</c> — how far before its nose a hull giving up its turn looks for a person (m).</summary>
        private const float NoseClearM = 2.5f;

        /// <summary>⭐ <c>CE-18130</c> — is there a person on foot within <see cref="NoseClearM"/> before this hull's nose? 0 B.</summary>
        private static bool PersonBeforeNose(EntityRepository repo, Entity self, Vector2 at, Vector2 facing, in VehicleParams p, SpatialHashGrid grid, bool living = false)
        {
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(at, p.Length * 0.5f + NoseClearM + 1f, near);
            for (int i = 0; i < n; i++)
            {
                var (other, where) = near[i];
                if (other.IsNull || other == self || !repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian) continue;
                if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) continue;
                if (living && repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(other)
                    && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(other).Current <= 0f) continue;
                if (living && Foes(repo, self, other)) continue;   // ⭐ CE-13438 — a tank does not wait for the enemy behind it
                var to = where - at;
                float along = Vector2.Dot(to, facing);
                if (along > 0f && along < p.Length * 0.5f + NoseClearM && MathF.Abs(to.X * facing.Y - to.Y * facing.X) < 0.5f * p.Width + CrossingSideM) return true;
            }
            return false;
        }

        /// <summary>⭐ CE-3286 — the point the follower steers at from <paramref name="at"/> (the path's lookahead, else the destination).</summary>
        private Vector2 AimOf(in NavState nav, in VehicleParams p, Vector2 at, float speed)
            => HullClearance.AimPoint(_trajectoryPool, in nav, in p,
                nav.Mode == KinematicsMode.CustomTrajectory && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out _), nav.ProgressS,
                MathF.Max(MathF.Abs(speed), nav.TargetSpeed), at);

        /// <summary>
        /// ⭐⭐ <c>CE-3286</c> (R-3025; Motion Domains §5f) — one tick of a recovery try: drive against the held motion at
        /// <see cref="HullRecovery.SpeedMps"/> on full lock (the bicycle model, guarded like any step); every
        /// <see cref="HullRecovery.CheckEveryM"/> ask <see cref="HullClearance.WayOnClear"/> — clear ends the try and the path is driven on. Held
        /// (blocked behind) or <see cref="HullRecovery.MaxHullLengths"/> driven also ends it; the next try steers the other way.
        /// </summary>
        private void DriveRecovery(EntityRepository repo, Entity entity, ref VehicleState state, ref NavState nav, ref SimTransform tf,
            ref SimVelocity vel, in VehicleParams p, ref FrustrationTicks ft, Vector2 pos2D, Vector2 fwd2D, float dt, SpatialHashGrid grid)
        {
            // ⭐ CE-13369 — the vehicles standing about: it backs into none of them, and its way on is judged against them as against the walls
            Span<ParkedHull> parked = stackalloc ParkedHull[MaxParked];
            parked = parked[..StandingAbout(repo, entity, pos2D, tf.Position.Z, grid, parked, people: IsCivil(repo, entity))];
            Vector2 pos0 = pos2D, fwd0 = fwd2D;
            float target = HullRecovery.Speed(in p, ft.RecoverDir);
            // ⭐⭐⭐ CE-13438 — somebody on foot behind it (before it, pulling out): it stands until he is clear, and gives this try up when he stays. ⛔ Was: a try looked at walls and vehicles only. 📐 The user's run of
            //   lc-showcase-square, 357-360 s: an ambulance backing at 2 m/s ran over the paramedic who followed it, and kept backing
            bool someone = PersonBeforeNose(repo, entity, pos2D, fwd2D * ft.RecoverDir, in p, grid, living: true);
            ft.YieldingSeconds = (SimDuration)(someone ? (float)ft.YieldingSeconds + dt : 0f);
            if (someone)
            {
                target = 0f;
                if (MathF.Abs(state.Speed) < HullRecovery.StandingSpeed) state.Speed = 0f;
            }
            float accel = SpeedController.CalculateAcceleration(state.Speed, target, p.AccelGain, p.MaxAccel, p.MaxDecel);
            float steer = ft.RecoverSteer * p.MaxSteerAngle;
            var before = pos2D;
            float yawRate = BicycleModel.Integrate(ref pos2D, ref fwd2D, ref state, steer, accel, dt, p.WheelBase,
                ft.RecoverDir < 0 ? HullRecovery.SpeedMps : 0f, p.MaxSpeedFwd > 0f ? p.MaxSpeedFwd : float.MaxValue, p.MaxLatAccel);
            bool bumps = Bumps(parked, in p, pos0, fwd0, pos2D, fwd2D);
            if (bumps) { pos2D = pos0; fwd2D = fwd0; state.Speed = 0f; yawRate = 0f; }
            bool held = FinishMove(repo, entity, ref state, ref nav, ref tf, ref vel, pos2D, fwd2D, fwd2D * state.Speed, yawRate, false, dt, hull: p) || bumps;
            var at = new Vector2(tf.Position.X, tf.Position.Y);
            ft.RecoverMetres += Vector2.Distance(before, at);
            var back = HullRecovery.Rewound(in nav, in ft);   // ⭐ CE-18116 — where it stands on its path now
            bool over = held || ft.RecoverMetres >= HullRecovery.MaxHullLengths * p.Length || someone && (float)ft.YieldingSeconds >= PersonBehindSeconds;
            bool clear = false;
            if (!over && ft.RecoverMetres - ft.RecoverCheckedMetres >= HullRecovery.CheckEveryM)
            {
                ft.RecoverCheckedMetres = ft.RecoverMetres;
                over = clear = HullRecovery.FindWayOn(_terrain!, _trajectoryPool, in back, in p, ref ft, at, FacingOf(tf.Rotation), tf.Position.Z, parked);
            }
            // ⭐ CE-13369 — no more room to back: the tight way round, if there is one
            if (over && !clear && ft.PastParkedM > 0f)
                clear = HullRecovery.FindWayOn(_terrain!, _trajectoryPool, in back, in p, ref ft, at, FacingOf(tf.Rotation), tf.Position.Z, parked, tight: true);
            if (over)
            {
                if (back.ProgressS != nav.ProgressS) { nav.ProgressS = back.ProgressS; ft.BestProgressS = MathF.Min(ft.BestProgressS, nav.ProgressS); repo.SetComponent(entity, nav); }
                HullRecovery.End(ref ft, clear);
            }
            repo.SetComponent(entity, ft);
        }

        /// <summary>⭐ CE-2304 (N3) / CE-2450 — does a walker's step from <paramref name="from"/> to <paramref name="to"/> cross a CLOSED barrier (a building's
        /// wall, a closed door — R-252's meaning) at hull-probe height? The ONE trace both the step's path-retry and the final refusal use. 0 B (a reused buffer).</summary>
        private bool CrossesClosedBarrier(Vector2 from, float fromZ, Vector2 to, float toZ)
        {
            if (_terrain == null || Vector2.DistanceSquared(from, to) <= 1e-8f) return false;
            var crossings = t_crossings ??= new System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>();
            _terrain.Trace(new Vector3(from, fromZ + HullProbeM), new Vector3(to, toZ + HullProbeM), Fdp.Toolkit.World.TracePurpose.Fire, crossings);
            for (int k = 0; k < crossings.Count; k++) if (crossings[k].ClosedBarrier) return true;
            return false;
        }

        /// <summary>⭐ CE-19039 — a man waits for a raised gangway this near its inner end (m), at a point this far inside the hinge (m).</summary>
        private const float GangwayWaitM = 1.6f, GangwayInsideM = 1.2f;

        /// <summary>
        /// ⭐⭐ CE-3749 (H-12) — the next point of a man LEAVING a frame over its lowered ramp: the middle of the bow while he is still in the well beside it, then the
        /// ramp's foot (its lip and a step on, on the ground); none when he is not aboard a frame with a ramp down, his way does not lead off its bow, or he is
        /// already past the hinge. 0 B.
        /// </summary>
        private bool RampLeg(EntityRepository repo, Entity entity, Vector3 at, Vector2 target, out Vector2 leg, out bool waits)
        {
            leg = default; waits = false;
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() || !repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)) return false;
            var frame = repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(entity).Frame.Resolve(repo);
            int i = frame.IsNull ? -1 : _frames!.IndexOf(frame);
            if (i < 0) return false;
            ref readonly var f = ref _frames![i];
            var me = f.ToLocal(at);
            var goal = f.ToLocal(new Vector3(target, at.Z));
            if (f.RampDown == 0)
            {
                // ⭐⭐ CE-19039 (DESIGN_Gangway G-5, G-6) — his way leads off a ship whose GANGWAY is still up, and she lies at a quay: he goes to it and waits there (it comes down by itself), never at the rail.
                //   ⛔ Over water (no quay) nothing waits: a man ordered overboard goes as before. The frame's tick-start pose and the terrain only: no other body is read
                if (f.RampOn == 0 || f.RampGangway == 0 || f.RampAlong(goal) <= 0f || f.RampAlong(me) > 0.1f || _water is not { Any: true } sea || _terrainWorld == null) return false;
                var foot = f.ToWorld(f.RampHinge + (f.RampLength + 0.35f) * new Vector3(f.RampDirX, f.RampDirY, 0f));
                if (sea.Contains(new Vector2(foot.X, foot.Y))) return false;
                var inner = f.ToWorld(f.RampHinge - GangwayInsideM * new Vector3(f.RampDirX, f.RampDirY, 0f));
                leg = new Vector2(inner.X, inner.Y);
                waits = Vector2.Distance(leg, new Vector2(at.X, at.Y)) <= GangwayWaitM;
                return true;
            }
            // ⭐ CE-3785 — measured along the way the ramp opens (forward for the LCM's bow, aft for a cargo aircraft's rear ramp)
            // ⭐ CE-19038 — a GANGWAY (1.5 m wide) is walked down its middle to the foot; on a wide ramp his own way takes over once he is on it
            float leaves = f.RampGangway != 0 ? f.RampLength * f.RampSin : 0.2f;
            if (f.RampAlong(goal) <= 0f || f.RampAlong(me) >= leaves) return false;   // his way is not over the ramp's edge, or he is on the ramp already
            if (f.RampAlong(me) >= 0.2f && f.RampAlong(goal) <= f.RampAlong(me)) return false;   // on it and going UP: his own way
            float half = f.RampWidth * 0.5f - 0.4f;
            var outward = new Vector3(f.RampDirX, f.RampDirY, 0f);
            Vector3 next = MathF.Abs(f.RampSide(me)) > half && f.RampAlong(me) < -0.3f
                ? new Vector3(f.RampHinge.X - 0.3f * f.RampDirX, f.RampHinge.Y - 0.3f * f.RampDirY, me.Z)        // into the middle of the ramp's edge first
                : f.RampHinge + f.RampLength * f.RampOut(f.RampSin, f.RampCos) + outward * Fdp.Toolkit.Behavior.VehicleOpeningsCatalog.StepOffM;   // the foot
            var w = f.ToWorld(next);
            leg = new Vector2(w.X, w.Y);
            return true;
        }

        /// <summary>⭐⭐ <c>CE-16032</c> (📄 docs/designs/naval/DESIGN_Piracy_And_Ship_Defence.md §6b) — how far above his feet a man can haul himself over a
        /// vessel's side unaided (m): a low gunwale, not a ship's freeboard. ⚠ A hooked boarding ladder's 6–9 m (§1) is the NEXT slice, which sources the
        /// reach from the boarder's kit; until then a real merchant's side refuses him, which is correct and is not yet the pirate scenario.</summary>
        private const float OwnReachM = 1.8f;   // ⭐ CE-16041 (Q116 §3b) — a man's OWN haul-over; a carried ladder beats it (CarryReach.Of)

        /// <summary>⭐ <c>CE-16032</c> — how far above his feet the deck is LOOKED FOR (m), which must exceed any hull a scenario can float: an empty
        /// container ship's freeboard is 15 m+ (§1). ⛔ Never the reach — see <see cref="TryBeginSideClimb"/>; a probe bounded by the reach makes the
        /// freeboard refusal unreachable.</summary>
        private const float FreeboardProbeM = 25f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-16032</c> (📄 DESIGN_Piracy_And_Ship_Defence §6b, route ②) — A MAN IN THE WATER BESIDE A VESSEL'S SIDE climbs over it onto her DECK when he
        /// cannot just wade up and her side is within his reach. The same one water-to-craft crossing the ramp climb uses
        /// (<see cref="Fdp.Toolkit.Navigation.TraversalKind.OverSide"/>), to a point on the frame's own floor instead of on its ramp — so he ends up WALKING
        /// aboard, never seated.
        /// <para>⭐ The deck is asked of the frame's OWN local world (<see cref="Fdp.Toolkit.Terrain.FramePieces.Local"/>, the general surface query the ramp
        /// climb never needed); off the deck it answers the scratch ground <see cref="Fdp.Toolkit.Terrain.FramePieces.GroundDepth"/> below, which is how
        /// "no deck here" is told from "deck here".</para>
        /// <para>⛔⛔ <b>MUSCLE, NOT BRAIN</b> (user, 2026-12-27; <c>R-2037</c>, and the ramp climb's own rule): this takes NO decision to board. It fires only
        /// where the man's OWN TARGET — set by the brain — already lies on her deck. ⇒ a climb for a man whose target is not aboard would be a defect.</para>
        /// <para>⭐ The two refusals ARE the design: under a step he wades up; over his reach (his own, or his LADDER's — CE-16041) her freeboard beats him (§6b, P2).</para>
        /// Own entity only; 0 B.
        /// </summary>
        private bool TryBeginSideClimb(EntityRepository repo, Entity entity, Vector3 at, Vector2 target)
        {
            if (_water is not { Any: true } water || (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))) return false;
            var p = new Vector2(at.X, at.Y);
            if (!water.Contains(p) || at.Z > water.LevelAt(_terrainWorld!, p) + RampClimbDryM) return false;   // dry: his own step takes a side as it is
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)) return false;
            const float NoDeck = -Fdp.Toolkit.Terrain.FramePieces.GroundDepth * 0.5f;   // anything under this is the scratch ground, not a floor
            float reach = Fdp.Toolkit.Behavior.CarryReach.Of(repo, entity, OwnReachM);   // ⭐ CE-16041 — his own haul-over, or his LADDER's; ⭐ ONCE, not per frame (R-2084)
            for (int i = 0; i < _frames!.Count; i++)
            {
                ref readonly var f = ref _frames[i];
                // ⭐⭐ the search box must be WIDER than the reach, or it — not the freeboard rule — would decide: a deck further above him
                //   than this margin would be skipped before the reach is ever asked. 📌 Measured 2026-12-27: with a flat 2 m margin the
                //   freeboard guard was UNREACHABLE and its rail passed for the wrong reason (the red-proof caught it).
                if (!f.BoxHolds(at, reach + 1f)) continue;
                if (f.RampDown != 0 && f.RampSin >= 0.2f) continue;   // ⭐ a lowered ramp is the RAMP climb's case (CE-3801) — one mechanism per situation
                var me = f.ToLocal(at);
                // ⛔⛔ CE-16039 (user, 2026-12-28, watching the Unreal render: "they started their climb visually at least 1 meter
                //   far from the side of the ship ... walking, floating in the air") — HE MUST BE AT HER SIDE TO BEGIN. The box test
                //   above is WIDE on purpose (it must exceed the reach, or the reach could never decide — §6b AS BUILT ①), but it is
                //   about WHICH FRAME to consider, never about where a climb may START. Those are two different questions and the
                //   first build conflated them, so a crossing could begin 2.8 m out and he crossed that gap through the air.
                //   ⭐ The distance to her side in PLAN, against LinkTraversals.StartReachM (0.6 m) — the SAME constant CE-3801's
                //   ramp climb uses for exactly this ("from in FRONT of the lip", :1274). The walker brings him the rest of the way.
                float dx = MathF.Max(MathF.Max(f.Pieces.Min.X - me.X, me.X - f.Pieces.Max.X), 0f);
                float dy = MathF.Max(MathF.Max(f.Pieces.Min.Y - me.Y, me.Y - f.Pieces.Max.Y), 0f);
                if (dx * dx + dy * dy > Fdp.Toolkit.Navigation.LinkTraversals.StartReachM * Fdp.Toolkit.Navigation.LinkTraversals.StartReachM) continue;
                var goal = f.ToLocal(new Vector3(target, at.Z));
                // ⛔⛔ THE HINT MUST NOT BE THE REACH. 📌 Measured 2026-12-27 by the red-proof: with the hint at me.Z + the reach, a deck
                //   ABOVE his reach is simply NOT FOUND (SurfaceZ answers the scratch ground), so the "no deck here" branch refused him and the
                //   freeboard guard below was DEAD CODE — removing it changed nothing and the rail still passed. ⭐ Probe well above any hull, and
                //   let the REACH decide, so the refusal is the freeboard rule the design states and not an accident of a probe hint.
                float deck = f.Pieces.Local.SurfaceZ(goal.X, goal.Y, me.Z + FreeboardProbeM);
                if (deck < NoDeck) continue;                          // ⛔ his way does not lead onto her: the BRAIN did not send him aboard
                float rise = deck - me.Z;
                if (rise <= Fdp.Toolkit.Terrain.TerrainWorld.StepHeight) return false;   // he wades up; no crossing
                if (rise > reach) continue;                  // ⛔ FREEBOARD refuses him (§6b, P2)
                var onto = new Vector3(goal.X, goal.Y, deck);
                if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(Fdp.Toolkit.Navigation.TraversalKind.OverSide, at, f.ToWorld(onto), 0, 0f) is not { } crossing) return false;
                t_lastSubstep = true;
                if (t_ctx is { } c) c.Commands.AddComponent(entity, in crossing);
                else repo.AddComponent(entity, crossing);
                return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3801</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d) — A MAN IN THE WATER AT A LOWERED RAMP'S LIP, going aboard over it, CLIMBS onto it when he cannot
        /// just walk up: the lip is more than a step (<see cref="Fdp.Toolkit.Terrain.TerrainWorld.StepHeight"/>) above his feet, or he is out of his depth (swimming). The
        /// crossing is <see cref="Fdp.Toolkit.Navigation.TraversalKind.OverSide"/> (the one water-to-craft climb) from where he is to just inside the lip on the ramp; his own
        /// step then walks up. His way is "over the ramp" when the point he is heading for lies inward of the lip and no wider than the ramp. Own entity only; 0 B.
        /// </summary>
        private bool TryBeginRampClimb(EntityRepository repo, Entity entity, Vector3 at, Vector2 target)
        {
            if (_water is not { Any: true } water || (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))) return false;
            var p = new Vector2(at.X, at.Y);
            if (!water.Contains(p) || at.Z > water.LevelAt(_terrainWorld!, p) + RampClimbDryM) return false;   // dry: the walker's step takes a ramp as it is
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.Aboard>() && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)) return false;
            for (int i = 0; i < _frames!.Count; i++)
            {
                ref readonly var f = ref _frames[i];
                if (f.RampDown == 0 || f.RampSin < 0.2f || !f.BoxHolds(at, 2f)) continue;
                float lip = f.RampLength * f.RampSin, half = f.RampWidth * 0.5f;
                var me = f.ToLocal(at);
                float along = f.RampAlong(me), side = f.RampSide(me);
                if (along > lip + Fdp.Toolkit.Navigation.LinkTraversals.StartReachM || along < lip - RampClimbUnderM || MathF.Abs(side) > half) continue;   // from in FRONT of the lip: from under the slab the climb would rise through it
                var goal = f.ToLocal(new Vector3(target, at.Z));
                if (f.RampAlong(goal) >= along - 0.2f || f.RampAlong(goal) > lip || MathF.Abs(f.RampSide(goal)) > half + 0.5f) continue;   // his way does not lead up it
                if (f.RampFloorAt(me, out float on) && MathF.Abs(me.Z - on) <= AboardFloorTolerance * 3f) continue;   // already on it (a climb just ended: he walks on)
                float lipZ = f.ToWorld(f.RampHinge + f.RampLength * f.RampOut(f.RampSin, f.RampCos)).Z;
                if (lipZ - at.Z <= Fdp.Toolkit.Terrain.TerrainWorld.StepHeight && !Fdp.Toolkit.Terrain.Swim.Deep(_terrainWorld!, water, p)) return false;   // he walks up
                float s = MathF.Max(lip - RampClimbInM, 0.1f);
                float across = Math.Clamp(side, -(half - RampClimbInM), half - RampClimbInM);
                var onto = f.RampHinge + new Vector3(f.RampDirX, f.RampDirY, 0f) * s + f.RampAcross * across;
                onto.Z = f.RampHinge.Z + s / f.RampSin * f.RampCos;
                if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(Fdp.Toolkit.Navigation.TraversalKind.OverSide, at, f.ToWorld(onto), 0, 0f) is not { } crossing) return false;
                t_lastSubstep = true;   // ⭐ CE-18079
                if (t_ctx is { } c) c.Commands.AddComponent(entity, in crossing);
                else repo.AddComponent(entity, crossing);
                return true;
            }
            return false;
        }

        /// <summary>⭐ CE-3801 — how far in from a ramp's lip (and from its sides) a man climbing onto it ends (m); how far in under the lip he may start (m — beyond it the climb would rise through the slab); and the height over the water above which he is dry (m).</summary>
        public const float RampClimbInM = 0.45f, RampClimbUnderM = 0.15f, RampClimbDryM = 0.3f;

        /// <summary>⭐ CE-3762 — true when the floor at <paramref name="z"/> lies more than <see cref="Fdp.Toolkit.Terrain.Swim.DeepM"/> under the water's surface here.</summary>
        private bool Submerged(Vector2 at, float z)
        {
            float surface = Fdp.Toolkit.Terrain.WaterSurface.HeightAt(_terrainWorld!, _sea, at.X, at.Y, _seaTime);
            return !float.IsNaN(surface) && surface - z > Fdp.Toolkit.Terrain.Swim.DeepM;
        }

        /// <summary>One step of a PERSON's gait toward <paramref name="velocity"/> — facing an aim (CE-3195 W-14d/e) or walking where he faces (CE-3145).</summary>
        private static float IntegratePerson(ref Vector2 pos2D, ref Vector2 fwd2D, ref VehicleState state, out Vector2 planarOut, Vector2 velocity,
                                             Vector2 movedBefore, Vector2 toAim, bool facingAim, float speed, float accel, float dt, float turnRate)
        {
            planarOut = default;
            if (facingAim)
            {
                // ⭐ CE-3195 W-14d/e — the way he goes (or, stopping, the way he was going), the body turned to the aim
                Vector2 travel = velocity.LengthSquared() > 1e-6f ? Vector2.Normalize(velocity)
                               : movedBefore.LengthSquared() > 1e-6f ? Vector2.Normalize(movedBefore) : fwd2D;
                return HumanGait.IntegrateFacing(ref pos2D, ref fwd2D, ref state, travel, Vector2.Normalize(toAim), accel, dt, out planarOut, turnRate);
            }
            return HumanGait.Integrate(ref pos2D, ref fwd2D, ref state, velocity, speed > 0.01f, accel, dt, turnRate);
        }

        /// <summary>
        /// The output of a step, shared by the autonomous and the ⭐ CE-3173 manual integrators: the surface under the body, the
        /// ledge rule, the pose and the velocity (<paramref name="planar"/> — a manual person's carries his strafe). Returns whether a WALL
        /// held the step (⭐ CE-3286 — the recovery's trigger); <paramref name="hull"/> is the vehicle's, for its corners.
        /// </summary>
        /// <summary>⭐⭐ CE-13004 (MF-1 B-2 VG-3; 📄 docs/DESIGN_Terrain_Height.md §10.1) — the share of its speed a HULL keeps on the grade under it (the plane of its
        /// four corners, B-2a's pose: one reading), toward a crawl at its type's rating; <paramref name="sign"/> +1 driving nose-first, -1 tail-first. 1 with no
        /// hull, no climb rating or no terrain. 📐 PROBES_Trench_Slope Q3: an M1 and a technical kept 8 m/s on 19°. ⭐ CE-13013 — the ONE rule for the AI's
        /// target speed and an operator's top speeds alike.</summary>
        private float HullGradeFactor(in VehicleParams p, Vector2 pos2D, Vector2 fwd2D, float z, float sign)
            => HullGrade(in p, pos2D, fwd2D, z, out float grade, out float climb) ? VehicleGrade.SpeedFactor(sign * grade, climb) : 1f;

        /// <summary>The grade (rise over run, nose-up positive) under a hull and its type's climb rating; false with no hull, no rating or no terrain.</summary>
        private bool HullGrade(in VehicleParams p, Vector2 pos2D, Vector2 fwd2D, float z, out float grade, out float climb)
        {
            grade = 0f;
            climb = VehicleGrade.ClimbOf(in p);
            if (climb <= 0f || _terrain == null || !HullClearance.HasHull(in p)) return false;
            var under = Fdp.Toolkit.Tkb.Domain.BodyGeometry.HullPose(p.Length, p.Width, pos2D, MathF.Atan2(fwd2D.Y, fwd2D.X), _terrain, z);
            grade = MathF.Tan(under.Pitch);
            return true;
        }

        /// <summary>⭐ <c>CE-13062</c> (A2) — the layer mask of the body's CURRENT move (<c>NavigationIntent.LayerMask</c>, which carries a move's
        /// <c>ClimbModifier</c>), 0 ⇒ his own default: every walker check during a move asks with the move's own mask, never a per-entity default.</summary>
        private static uint MoveMask(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>() && repo.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e) ? repo.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(e).LayerMask : 0u;

        /// <summary>⭐ CE-3824 — how far ahead of / behind his progress (m) a leg marked Water still counts as the one he is stepping on (the walker's progress lags his body a little).</summary>
        private const float WaterLegReachM = 2f;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R4) — is the leg of his path he is stepping on marked <see cref="Fdp.Toolkit.Navigation.SurfaceType.Water"/>
        /// (the planner's mark: the leg enters or runs in water)? Reads his own trajectory in the pool; allocation-free.
        /// </summary>
        /// <summary>
        /// ⭐ CE-3857 (VW-10) — an amphibian's z afloat at (x, y): the water line (<see cref="Fdp.Toolkit.Motion.HullFloat.Place"/> over its length and beam) less its float depth, when that
        /// is ABOVE the bed (the water deeper than its float depth); false on the bed. <paramref name="waterSpeed"/> = its speed afloat. Allocation-free.
        /// </summary>
        private bool AfloatZ(EntityRepository repo, Entity entity, in VehicleParams hull, Vector2 at, Vector2 fwd, out float z, out float waterSpeed)
        {
            z = 0f; waterSpeed = Fdp.Toolkit.Motion.Locomotions.DefaultWaterSpeedMps;
            float floatDepth = Fdp.Toolkit.Motion.Locomotions.FordingDepthM(repo, entity);
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>() && repo.HasComponent<Fdp.Toolkit.Motion.Locomotion>(entity))
            {
                ref readonly var l = ref repo.GetComponentRO<Fdp.Toolkit.Motion.Locomotion>(entity);
                waterSpeed = Fdp.Toolkit.Motion.Locomotions.WaterSpeedOf(l.Class, l.WaterSpeedMps);
            }
            float yaw = MathF.Atan2(fwd.Y, fwd.X);
            if (!Fdp.Toolkit.Motion.HullFloat.Place(_terrainWorld!, _sea, at.X, at.Y, yaw, hull.Length, hull.Width, _seaTime, out float line, out _, out _)) return false;
            z = line - floatDepth;
            return z > _terrainWorld!.GroundHeightAt(at.X, at.Y) + 1e-3f;
        }

        /// <summary>⭐ CE-3866 — the vessel boxes of this tick (the one owner; a ship's step reads them too — terrain OS-R8).</summary>
        public Fdp.Toolkit.Navigation.VesselBoxes Vessels { get; } = new();

        /// <summary>⭐ CE-16047 (§5n) — the land vehicles that stand, this tick: what a person on foot goes round.</summary>
        public Fdp.Toolkit.Navigation.VesselBoxes Standing { get; } = new();

        /// <summary>⭐ CE-16047 — the walking mesh of one walker, as <see cref="HullRound"/> asks it.</summary>
        private readonly struct WalkingGround : HullRound.IGround
        {
            private readonly Fdp.Toolkit.Navigation.INavmeshProvider? _mesh;
            private readonly uint _layer;
            private readonly float _z;
            public WalkingGround(Fdp.Toolkit.Navigation.INavmeshProvider? mesh, uint layer, float z) { _mesh = mesh; _layer = layer; _z = z; }
            public bool Walkable(Vector2 at) => _mesh == null || ManualMotion.IsOnMesh(_mesh, _layer, at, _z);
        }

        /// <summary>⭐ CE-16047 — how many points of his path, and how much of it (m), are looked at for a standing hull (longer than any hull is long).</summary>
        private const int RoundPathPoints = 12;
        private const float RoundPathM = 30f;
        /// <summary>How many standing hulls about him are looked at, and how far off (m).</summary>
        private const int RoundHulls = 24;
        private const float RoundHullsM = 25f;

        /// <summary>⭐⭐ <c>CE-16047</c> (§5n) — the point he heads for now when a standing vehicle is in his way. ⛔ Not a man aboard something. 0 B.</summary>
        private bool RoundStanding(EntityRepository repo, Entity self, in NavState nav, Vector2 here, float z, Vector2 targetPos, out Vector2 to)
        {
            to = default;
            // ⭐ only the hulls about him: everything after this looks at each of them many times. 📐 300 walkers among 200 parked cars: 12.4 ms a tick over the whole table, 4.0 over these (2.5 with no hull standing; Debug, one thread)
            var all = Standing.Boxes;
            int count = 0;
            for (int i = 0; i < all.Length && count == 0; i++)
            {
                float reach = HullRound.LookM + all[i].HalfLength + all[i].HalfWidth + 2f;
                if (Vector2.DistanceSquared(all[i].Centre, here) < reach * reach) count = 1;
            }
            if (count == 0) return false;
            Span<Fdp.Toolkit.Navigation.VesselBox> near = stackalloc Fdp.Toolkit.Navigation.VesselBox[RoundHulls];
            count = 0;
            for (int i = 0; i < all.Length && count < RoundHulls; i++)
                if (Vector2.DistanceSquared(all[i].Centre, here) < RoundHullsM * RoundHullsM) near[count++] = all[i];
            ReadOnlySpan<Fdp.Toolkit.Navigation.VesselBox> boxes = near[..count];
            if (_aboard && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(self)) return false;
            Span<Vector2> path = stackalloc Vector2[RoundPathPoints];
            int n = 0;
            if (nav.Mode == KinematicsMode.CustomTrajectory && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj) && traj.IsLooped == 0 && nav.ProgressS < traj.TotalLength - 0.1f)
            {
                var (at, _, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, nav.ProgressS);
                path[n++] = new Vector2(at.X, at.Y);
                for (int i = 0; i < traj.Waypoints.Length && n < RoundPathPoints; i++)
                {
                    if (traj.Waypoints[i].CumulativeDistance <= nav.ProgressS + 0.01f) continue;
                    path[n++] = new Vector2(traj.Waypoints[i].Position.X, traj.Waypoints[i].Position.Y);
                    if (traj.Waypoints[i].CumulativeDistance > nav.ProgressS + RoundPathM) break;
                }
            }
            else
            {
                path[n++] = here;
                path[n++] = nav.Mode is KinematicsMode.Direct or KinematicsMode.None ? new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y) : targetPos;
            }
            var mesh = repo.HasSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>() ? repo.GetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>() : null;
            var ground = new WalkingGround(mesh, mesh == null ? 0u : (uint)Fdp.Toolkit.Navigation.NavLayerSelection.For(repo, self, MoveMask(repo, self)), z);
            if (HullRound.Steer(boxes, here, z, path[..n], in ground, out to)) return true;
            // his path is clear, but he stands beside it (pushed, or back from a way round): nor is the step back onto it taken through a hull
            path[0] = here; path[1] = targetPos;
            return HullRound.Steer(boxes, here, z, path[..2], in ground, out to);
        }

        /// <summary>⭐ CE-3866 — a swimmer's half size and the room he keeps off a hull (m, §8.2 ⑤).</summary>
        private const float SwimmerHalfM = 0.3f, SwimmerPadM = 1f;

        /// <summary>⭐ CE-3870 — the room an amphibian keeps off a hull, and how far out it sets a corner for its turn (m).</summary>
        private const float AmphibianPadM = 1.5f, AmphibianTurnOutM = 2f;

        /// <summary>⭐ CE-3866 (§8.2 ⑪) — open water for a swimmer: under a water body (his depth does not matter — he wades the shallows).</summary>
        private readonly struct SwimWater : Fdp.Toolkit.Navigation.IOpenWater
        {
            private readonly Fdp.Toolkit.Terrain.TerrainWater? _water;
            public SwimWater(Fdp.Toolkit.Terrain.TerrainWater? water) => _water = water;
            public bool IsOpen(Vector2 p) => _water != null && _water.Contains(p);
        }

        /// <summary>⭐ CE-3866 — the next point of his path ahead of him (the end of the leg he swims).</summary>
        private bool TryNextPathPoint(in NavState nav, Vector2 here, out Vector2 point)
        {
            point = default;
            if (!_trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj)) return false;
            var wps = traj.Waypoints;
            for (int i = 0; i < wps.Length; i++)
            {
                if (wps[i].CumulativeDistance <= nav.ProgressS + 0.5f && i + 1 < wps.Length) continue;
                point = new Vector2(wps[i].Position.X, wps[i].Position.Y);
                return (point - here).LengthSquared() > 1e-2f;
            }
            return false;
        }

        /// <summary>⭐ CE-3867 — a vehicle fording no deeper than this (m) keeps to its path in water (the motorcycle, a car, a UGV).</summary>
        private const float ShallowForderM = 0.5f;

        private static readonly float[] s_pathStepsM = { 1f, 2f, -1f, -3f };

        /// <summary>⭐ CE-3867 — the walking pace (m/s) a vehicle regains its path at in water.</summary>
        private const float WaterRecoverMps = 1.0f;

        /// <summary>⭐ CE-3867 — one step from <paramref name="from"/> toward his path a little ahead (1 m, then 2 m past his progress), when that step is dry or no deeper than
        /// <paramref name="limit"/>. Own trajectory only; allocation-free.</summary>
        private bool TryPathStepInWater(in NavState nav, Vector2 from, float dt, float limit, out Vector2 to, out Vector2 along)
        {
            to = from; along = default;
            if (dt <= 0f || nav.Mode != KinematicsMode.CustomTrajectory || !_trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj)) return false;
            foreach (float ahead in s_pathStepsM)   // ahead first; else back along the path he came, to line up again
            {
                var (p, _, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, Math.Clamp(nav.ProgressS + ahead, 0f, traj.TotalLength));
                var d = new Vector2(p.X, p.Y) - from;
                float len = d.Length();
                if (len < 0.05f) continue;
                along = d / len;
                to = from + along * MathF.Min(len, WaterRecoverMps * dt);
                if (!Fdp.Toolkit.Terrain.WaterCells.IsWetAt(_terrainWorld!, to, _terrainWorld!.GroundHeightAt(to.X, to.Y), out float depth) || depth <= limit + 1e-3f) return true;
            }
            to = from;
            return false;
        }

        private bool OnWaterLeg(in NavState nav)
        {
            if (!_trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj)) return false;   // as TryBeginClimb: the path he follows, whatever drives his step
            var wps = traj.Waypoints;
            for (int i = 0; i + 1 < wps.Length; i++)
            {
                if (wps[i + 1].CumulativeDistance < nav.ProgressS - WaterLegReachM) continue;
                if (wps[i].CumulativeDistance > nav.ProgressS + WaterLegReachM) break;
                if (wps[i].Surface == (byte)Fdp.Toolkit.Navigation.SurfaceType.Water) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐ <c>CE-13062</c> (A1) — his path's next CLIMB mark is within <see cref="Fdp.Toolkit.Navigation.LinkTraversals.StartReachM"/>: the climb
        /// from that point to the next (the link's far end) is ADDED with its value (the batch's command buffer, or the world when serial). Own entity only.
        /// </summary>
        /// <summary>⭐ <c>CE-3734</c> — how far one step of <paramref name="dt"/> can carry a man, with margin: twice the faster of his top speed and his move's speed (📐 a 1 s step carried
        /// him 2.4 m at a 1.2 m/s cap — the integrator's catch-up). At 60 Hz it is ~0.2 m, inside the usual 0.6 m reach.</summary>
        private static float StepReachM(in VehicleParams p, in NavState nav, float dt) => 2f * MathF.Max(MathF.Max(p.MaxSpeedFwd, nav.TargetSpeed), 0f) * MathF.Max(dt, 0f);

        /// <param name="stepReachM">⭐ <c>CE-3734</c> — how far THIS step can carry him (his top speed × dt): a link start nearer than that is in reach too, and the crossing begins AT the link's
        /// start (the step would have carried him there). 📐 Measured on the split cluster (lt-trench-climb-out): the SimHost's walker steps at ~5 Hz with 1 s hitches; the step that took
        /// the order moved him 2.5 m — past the link start (reach 0.6 m) — and the next walked him up the V's 45° side STANDING (z 1.11 for ~3 s), never climbing. At 60 Hz (the editor) a step
        /// is ~0.03 m, so nothing changes there.</param>
        /// <summary>⭐ <c>CE-13206</c> (A) — a man who has made no progress this long (s, the watchdog's <c>FrustrationTicks.SlowSeconds</c>) begins a climb whose mark lies within
        /// <see cref="StuckReachM"/> ahead, from where he stands. Under the watchdog's 2 s, so it acts before the move is failed "blocked".</summary>
        public const float StuckBeginSeconds = 0.5f;
        /// <summary>⭐ <c>CE-13206</c> (A) — how far ahead (m, horizontally) a stuck man's climb mark may lie (📐 front-trench-exit: 0.63–0.78 m).</summary>
        public const float StuckReachM = 1.0f;

        private bool TryBeginClimb(EntityRepository repo, Entity entity, in NavState nav, Vector3 at, float stepReachM = 0f)
        {
            if (!_trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj)) return false;
            var wps = traj.Waypoints;
            var here = new Vector2(at.X, at.Y);
            // ⭐ CE-13206 (A) — he has made no progress for StuckBeginSeconds (the watchdog's own slow clock): a climb mark just ahead is begun from where he stands
            bool stuck = _recovery && repo.HasComponent<FrustrationTicks>(entity) && repo.GetComponentRO<FrustrationTicks>(entity).SlowSeconds >= StuckBeginSeconds;
            for (int i = 0; i + 1 < wps.Length; i++)
            {
                if (wps[i].CumulativeDistance < nav.ProgressS - 2f) continue;
                if (wps[i].CumulativeDistance > nav.ProgressS + 4f) break;
                var kind = (Fdp.Toolkit.Navigation.TraversalKind)wps[i].Traversal;
                if (!Fdp.Toolkit.Navigation.LinkTraversals.IsMansCrossing(kind)) continue;   // the kinds a man crosses (a Jump link is the animals', crossed inline — LT-11); ⭐ CE-3724 the one test
                float toLink = Vector2.Distance(here, new Vector2(wps[i].Position.X, wps[i].Position.Y));
                // ⭐ CE-3734 — a big step would carry him past it: only a mark still AHEAD on his path and at his level (⛔ never the one he has just crossed — 📐 measured on the cluster:
                //   the far end of a climb lies 1.3 m from its mark, so the reach re-began the same climb from the top every tick); a lift waits for its car: never
                bool reachThisStep = kind != Fdp.Toolkit.Navigation.TraversalKind.Lift && toLink <= stepReachM
                                     && wps[i].CumulativeDistance >= nav.ProgressS - 0.01f && MathF.Abs(wps[i].Position.Z - at.Z) < Fdp.Toolkit.Navigation.LinkTraversals.StartLevelM;
                // ⭐⭐ CE-13206 (A, user-approved `2026-12-27`) — STUCK short of a mark still ahead, at his level, within StuckReachM: the climb begins from where he stands.
                //   📐 front-trench-exit (walker probe, 90–100 s): three men in their bays held the climb-out move with the climb mark 0.63–0.78 m ahead; the walker never
                //   covered the last 0.1–0.2 m (progress 0.00–0.11 m in 10 s), so the climb never began and the watchdog failed the move "blocked" again and again
                bool reachStuck = stuck && kind != Fdp.Toolkit.Navigation.TraversalKind.Lift && toLink <= StuckReachM
                                  && wps[i].CumulativeDistance >= nav.ProgressS - 0.01f && MathF.Abs(wps[i].Position.Z - at.Z) < Fdp.Toolkit.Navigation.LinkTraversals.StartLevelM;
                if (toLink > Fdp.Toolkit.Navigation.LinkTraversals.StartReachM && !reachThisStep && !reachStuck) continue;
                // ⭐ CE-3616 — a LIFT link's two ends stand one over the other (the same x, y and the same distance along the path, which is measured flat): its mark is in reach only at
                //   HIS level. 📐 Measured (LiftTests): out at the top landing, the link's foot 6 m below read as "in reach" and a new ride began, and failed, every tick.
                if (kind == Fdp.Toolkit.Navigation.TraversalKind.Lift && MathF.Abs(wps[i].Position.Z - at.Z) > LiftLevelM) continue;
                if (kind == Fdp.Toolkit.Navigation.TraversalKind.Ladder && PlacedLadderGone(repo, wps[i].Position, wps[i + 1].Position)) continue;   // ⭐ CE-3723 — its ladder was taken away: he does not climb air
                // ⭐ CE-3734 — begun from beyond the usual reach (a big step), the crossing starts AT the link's start, at his own level: the step would have walked him there first
                var start = toLink <= Fdp.Toolkit.Navigation.LinkTraversals.StartReachM || reachStuck ? at : new Vector3(wps[i].Position.X, wps[i].Position.Y, at.Z);
                if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(kind, start, wps[i + 1].Position, nav.TrajectoryId, wps[i + 1].CumulativeDistance) is not { } crossing) continue;
                var started = new Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent { Target = entity, LinkWorldPos = wps[i].Position, TraversalKind = kind };
                t_lastSubstep = true;   // ⭐ CE-18079
            if (t_ctx is { } c) { c.Commands.AddComponent(entity, in crossing); c.Commands.PublishEvent(in started); }
                else { repo.AddComponent(entity, crossing); repo.Bus.Publish(started); }
                return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13062</c> / <c>CE-3726</c> (VT-12, LT-9) — an OPERATOR's man asked to climb: the upward climb link in reach by <see cref="Fdp.Toolkit.Navigation.ClimbReach.TryFindUp"/>
        /// (the HUD's rule), crossed by the one climb (<see cref="Fdp.Toolkit.Navigation.LinkTraversals.Begin"/>) from where he stands to the link's far end. No trajectory (he resumes
        /// manual control at the top). Own entity only; the links were built in the serial pre-pass.
        /// </summary>
        private bool TryBeginOperatorClimb(EntityRepository repo, Entity entity, Vector3 at, Vector2 facing)
        {
            if (!_climbs || _terrainWorld == null || (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))) return false;
            if (!Fdp.Toolkit.Navigation.ClimbReach.TryFindUp(_terrainWorld, at, facing, out var link)) return false;
            var to = new Vector3(link.X1, link.Z1, link.Y1);   // Recast (Y up) → Hrot (z up)
            if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(Fdp.Toolkit.Navigation.TraversalKind.Climb, at, to, 0, 0f) is not { } crossing) return false;
            var started = new Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent { Target = entity, LinkWorldPos = new Vector3(link.X0, link.Z0, link.Y0), TraversalKind = Fdp.Toolkit.Navigation.TraversalKind.Climb };
            t_lastSubstep = true;   // ⭐ CE-18079
            if (t_ctx is { } c) { c.Commands.AddComponent(entity, in crossing); c.Commands.PublishEvent(in started); }
            else { repo.AddComponent(entity, crossing); repo.Bus.Publish(started); }
            return true;
        }

        /// <summary>⭐ <c>CE-13062</c> (VT-13) — an operator's step held at a lip toward a downward climb link in reach (<see cref="Fdp.Toolkit.Navigation.ClimbReach.TryFindDown"/>): he goes down it
        /// by the one climb. Own entity only.</summary>
        private bool TryBeginOperatorDrop(EntityRepository repo, Entity entity, Vector3 at, Vector2 step)
        {
            if (!_climbs || _terrainWorld == null || (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))) return false;
            if (!Fdp.Toolkit.Navigation.ClimbReach.TryFindDown(_terrainWorld, at, step, out var link)) return false;
            var to = new Vector3(link.X1, link.Z1, link.Y1);
            if (Fdp.Toolkit.Navigation.LinkTraversals.Begin(Fdp.Toolkit.Navigation.TraversalKind.Climb, at, to, 0, 0f) is not { } crossing) return false;
            var started = new Fdp.Toolkit.Navigation.OffMeshTraversalStartedEvent { Target = entity, LinkWorldPos = new Vector3(link.X0, link.Z0, link.Y0), TraversalKind = Fdp.Toolkit.Navigation.TraversalKind.Climb };
            t_lastSubstep = true;   // ⭐ CE-18079
            if (t_ctx is { } c) { c.Commands.AddComponent(entity, in crossing); c.Commands.PublishEvent(in started); }
            else { repo.AddComponent(entity, crossing); repo.Bus.Publish(started); }
            return true;
        }

        /// <summary>
        /// ⭐ <c>CE-3723</c> (DESIGN_Link_Traversal LT-12 B) — is the link from <paramref name="from"/> to <paramref name="to"/> a PLACED ladder whose entity is no longer standing (removed or destroyed, its rebake not committed
        /// yet)? Then nobody begins it: the move waits at its foot, the watchdog re-plans, and the committed bake has no link there. A template ladder (part of a building) is never gone this way.
        /// Read-only over the committed world's list and the entity table, no allocation.
        /// </summary>
        private bool PlacedLadderGone(EntityRepository repo, Vector3 from, Vector3 to)
        {
            var placed = _terrainWorld?.PlacedLadders;
            if (placed == null || placed.Count == 0) return false;
            for (int k = 0; k < placed.Count; k++)
            {
                var p = placed[k];
                var at = new Vector2(p.At.X, p.At.Y);
                // the link's ends lie 0.6 m either side of the ladder's place on the wall line: either end (up or down) within a metre of it names this ladder
                if (Vector2.Distance(at, new Vector2(from.X, from.Y)) > 1f && Vector2.Distance(at, new Vector2(to.X, to.Y)) > 1f) continue;
                return !repo.IsAlive(p.Entity) || repo.GetLifecycleState(p.Entity) != Fdp.Core.EntityLifecycle.Active;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13062</c> (A1, A3–A5; VT-11, VT-17) — one tick of the climb: he moves along it (<see cref="Fdp.Toolkit.Navigation.LinkTraversals.At"/>),
        /// facing across, LOW (the first tick sets his stance crouched and un-acknowledges his stance request, so the stance system gives him the REQUESTED
        /// one once the climb is over — the body reads no threat); at its end he stands on the link's far end, his move resumes there (the same trajectory:
        /// its progress; a new order: from where he is) and the climb is removed. ⭐ Only his going down ends it early (A5): he stays where he is.
        /// </summary>
        private void StepClimb(EntityRepository repo, Entity entity, ref SimTransform tf, ref SimVelocity vel, ref NavState nav, float dt)
        {
            var c = repo.GetComponentRO<Fdp.Toolkit.Navigation.LinkTraversal>(entity);
            if (c.Kind == Fdp.Toolkit.Navigation.TraversalKind.Lift) { StepLift(repo, entity, c, ref tf, ref vel, ref nav, dt); return; }   // ⭐ CE-3616 — the ride waits on the car
            if (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity))
            {
                EndClimb(repo, entity, c.Kind, success: false);   // A5 / LT-5 — down on it: he stays where he is
                if (c.Kind == Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle) { tf.Position = c.To; repo.SetComponent(entity, tf); }   // ⭐ CE-13409 — half out of a car: he falls out of the door, never hangs at the seat's height
                vel.Linear = Vector3.Zero;
                repo.SetComponent(entity, vel);
                return;
            }
            if (c.Phase == 0 && _stances && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(entity))
            {
                ref var st = ref repo.GetComponentRW<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(entity);
                st.CurrentStance = Fdp.Toolkit.Navigation.LinkTraversals.Of(c.Kind)?.Posture ?? Fdp.Toolkit.Tkb.Domain.StanceId.Crouched;   // the profile's posture: LOW on a climb, upright on a ladder (LT-3)
                // the request applies again after the climb — ⭐ only one the brain MADE (Version > 0): with none (a move that carries no stance) he stays in the
                //   crossing's low posture. 📐 Measured (unreal-ig's NOTE_UnrealIg_To_Backend_Climb_Out_Low, lt-trench-climb-out): Version 0 un-acked to uint.Max made
                //   the stance system apply the DEFAULT intent (Standing) as if asked — a man climbed out and stood up on the lip; VT-17: "the REQUESTED stance".
                //   ⭐ CE-3743 — that is the TRENCH CLIMB's rule (VT-17: stay low on top); every other crossing (over a boat's side, a ladder) hands back to
                //   the intent as before — 📐 unreal-ig measured a man over a speedboat's side staying crouched through the swim, the wade and the walk out
                if (repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(entity)
                    && repo.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(entity).Version is var asked
                    && (asked > 0 || c.Kind != Fdp.Toolkit.Navigation.TraversalKind.Climb))
                    st.AckVersion = asked - 1;
            }
            var was = tf.Position.AsVector3;
            bool done = Fdp.Toolkit.Navigation.LinkTraversals.Advance(ref c, dt, out var pos, out var facing);   // ⭐ CE-3724 — the ONE step (the crowd's too); facing across the link, on a ladder toward the rungs
            tf.Position = pos;
            tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(facing.Y, facing.X));
            vel.Linear = dt > 0f ? (pos - was) / dt : Vector3.Zero;
            vel.Angular = Vector3.Zero;
            repo.SetComponent(entity, tf);
            repo.SetComponent(entity, vel);
            if (done)
            {
                EndClimb(repo, entity, c.Kind, success: true);
                // ⭐ CE-3801 — a climb onto a frame's floor: aboard the SAME tick it ends (else for one tick he is neither climbing nor aboard, and an idle ramp closes under him)
                if (c.Kind == Fdp.Toolkit.Navigation.TraversalKind.OverSide && _aboard && _frames != null)
                    MarkAboard(repo, entity, tf.Position, MathF.Atan2(facing.Y, facing.X));
                if (nav.Mode == KinematicsMode.CustomTrajectory && nav.TrajectoryId == c.TrajectoryId && nav.ProgressS < c.ProgressAtEnd)
                {
                    nav.ProgressS = c.ProgressAtEnd;   // A3 — the same move goes on from the link's far end
                    repo.SetComponent(entity, nav);
                }
                return;
            }
            repo.SetComponent(entity, c);
        }

        /// <summary>⭐ CE-3616 — a lift link's mark is in reach only within this height of him (m): a storey is ~3 m.</summary>
        public const float LiftLevelM = 1.2f;

        [Fdp.Core.FrameScratch("cleared and filled in the serial pre-pass")]
        private readonly System.Collections.Generic.HashSet<Entity> _boarding = new();   // ⭐ CE-13409
        private readonly System.Collections.Generic.List<(ParkedHull Hull, float Z, float Ahead)> _waiting = new();   // ⭐ CE-13434

        [Fdp.Core.WorldDerived("the lift cars as the riders see them: rebuilt in the serial pre-pass when the world or the cars change")]
        private readonly Fdp.Toolkit.Navigation.LiftRide.Table _lifts = new();

        /// <summary>
        /// ⭐⭐ <c>CE-3616</c> (underground D4, §7.6a TR-6; 📄 <see cref="Fdp.Toolkit.Navigation.LiftRide"/>) — one tick of a LIFT RIDE on his own body: wait at the landing calling the car ·
        /// walk in once it stands open at his stop (Aboard added WITH its value; his stop called) · ride (the carry moves him; nothing written) · walk out at the far landing (Aboard
        /// removed), where his move resumes. A man down on it ends it where he is (LT-5). ⛔ He never writes the car: calls are events.
        /// </summary>
        private void StepLift(EntityRepository repo, Entity entity, Fdp.Toolkit.Navigation.LinkTraversal c, ref SimTransform tf, ref SimVelocity vel, ref NavState nav, float dt)
        {
            if ((_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, entity)) || !_lifts.TryFind(c.From, c.To, out var car, out int from, out int to)
                || !repo.IsAlive(car.Entity) || !repo.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.TrackState>())
            {
                if (c.Phase != Fdp.Toolkit.Navigation.LiftRide.Ride) EndClimb(repo, entity, c.Kind, success: false);   // no car serves this link (gone): he stays where he is
                return;
            }
            bool hasState = repo.HasComponent<Fdp.Toolkit.Terrain.TrackState>(car.Entity);
            var st = hasState ? repo.GetComponentRO<Fdp.Toolkit.Terrain.TrackState>(car.Entity) : default;
            float before = c.Elapsed;
            c.Elapsed += dt;
            bool recall = (int)(before / Fdp.Toolkit.Navigation.LiftRide.RecallSeconds) != (int)(c.Elapsed / Fdp.Toolkit.Navigation.LiftRide.RecallSeconds) || before == 0f;
            var pos = tf.Position.AsVector3;
            var door = Fdp.Toolkit.Terrain.TrackStops.Forward(car.Yaw);
            Vector2 facing = -door;   // facing the shaft
            switch (c.Phase)
            {
                case Fdp.Toolkit.Navigation.LiftRide.Wait:
                    // ⭐ CE-3616 LT-5 for a lift (behaviors' answer ②): a NEW ORDER (his path is no longer the one the ride began from — a new move, or a stop) ENDS A WAIT
                    //   at once: he has not boarded, so he stays on the landing and the order plans from there. Once he has entered, it waits for the end (as every crossing).
                    if (nav.TrajectoryId != c.TrajectoryId) { EndClimb(repo, entity, c.Kind, success: false); return; }
                    if (recall) Call(repo, car.Entity, (byte)from);
                    if (hasState && Fdp.Toolkit.Navigation.LiftRide.OpenAt(in st, from)) { c.Phase = Fdp.Toolkit.Navigation.LiftRide.Enter; c.Elapsed = 0f; }
                    break;
                case Fdp.Toolkit.Navigation.LiftRide.Enter:
                {
                    if (!hasState || st.At != from) { c.Phase = Fdp.Toolkit.Navigation.LiftRide.Wait; break; }   // it went without him: wait again
                    if (Fdp.Toolkit.Navigation.LiftRide.WalkToward(ref pos, car.Stops[from], dt, out facing))
                    {
                        var aboard = new Fdp.Toolkit.Terrain.Aboard { Frame = Fdp.Toolkit.Replication.EntityRef.Of(repo, car.Entity), Local = Vector3.Zero, LocalYaw = 0f };   // the cabin's middle, facing its door
                        if (repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)) repo.SetComponent(entity, aboard);
                        else if (t_ctx is { } cx) cx.Commands.AddComponent(entity, in aboard);
                        else repo.AddComponent(entity, aboard);
                        Call(repo, car.Entity, (byte)to);
                        c.Phase = Fdp.Toolkit.Navigation.LiftRide.Ride; c.Elapsed = 0f;
                        facing = door;
                    }
                    break;
                }
                case Fdp.Toolkit.Navigation.LiftRide.Ride:
                    if (recall) Call(repo, car.Entity, (byte)to);
                    if (hasState && Fdp.Toolkit.Navigation.LiftRide.OpenAt(in st, to))
                    {
                        c.Phase = Fdp.Toolkit.Navigation.LiftRide.Exit; c.Elapsed = 0f;
                        if (repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity))
                        {
                            if (t_ctx is { } cx) cx.Commands.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(entity); else repo.RemoveComponent<Fdp.Toolkit.Terrain.Aboard>(entity);
                        }
                    }
                    repo.SetComponent(entity, c);
                    return;   // ⛔ he rides: the carry places him (nothing written here)
                case Fdp.Toolkit.Navigation.LiftRide.Exit:
                    if (Fdp.Toolkit.Navigation.LiftRide.WalkToward(ref pos, c.To, dt, out facing))
                    {
                        Commit(ref tf, ref vel, pos, facing, dt, repo, entity);
                        EndClimb(repo, entity, c.Kind, success: true);
                        if (nav.Mode == KinematicsMode.CustomTrajectory && nav.TrajectoryId == c.TrajectoryId && nav.ProgressS < c.ProgressAtEnd)
                        {
                            nav.ProgressS = c.ProgressAtEnd;   // the same move goes on from the far landing
                            repo.SetComponent(entity, nav);
                        }
                        return;
                    }
                    break;
            }
            Commit(ref tf, ref vel, pos, facing, dt, repo, entity);
            repo.SetComponent(entity, c);

            static void Commit(ref SimTransform tf, ref SimVelocity vel, Vector3 pos, Vector2 facing, float dt, EntityRepository repo, Entity entity)
            {
                var was = tf.Position.AsVector3;
                tf.Position = pos;
                tf.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.Atan2(facing.Y, facing.X));
                vel.Linear = dt > 0f ? (pos - was) / dt : Vector3.Zero;
                vel.Angular = Vector3.Zero;
                repo.SetComponent(entity, tf);
                repo.SetComponent(entity, vel);
            }

            static void Call(EntityRepository repo, Entity car, byte stop)
            {
                var call = new Fdp.Toolkit.Terrain.TrackCallEvent { Car = car, Stop = stop };
                if (t_ctx is { } cx) cx.Commands.PublishEvent(in call);
                else if (repo.Bus.IsRegistered<Fdp.Toolkit.Terrain.TrackCallEvent>()) repo.Bus.Publish(call);
            }
        }

        /// <summary>⭐ CE-13062 — the crossing ends: removed, and <see cref="Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent"/> published (LT-6; <paramref name="success"/>
        /// false when he went down on it).</summary>
        private static void EndClimb(EntityRepository repo, Entity entity, Fdp.Toolkit.Navigation.TraversalKind kind, bool success)
        {
            var ended = new Fdp.Toolkit.Navigation.OffMeshTraversalEndedEvent { Target = entity, Kind = kind, Success = success ? (byte)1 : (byte)0 };
            t_lastSubstep = true;   // ⭐ CE-18079
            if (t_ctx is { } ctx) { ctx.Commands.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity); ctx.Commands.PublishEvent(in ended); }
            else { repo.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(entity); repo.Bus.Publish(ended); }
        }

        /// <summary>⭐ VT-14 — a drop (m) larger than this, inside a V to below its boards, is the slot: the step puts him on the boards instead.</summary>
        public const float SlotDropM = 0.25f;

        /// <summary>⭐ CE-13106 — how far over a landing the rescue looks for a buried room's air (m): a man standing in a room (the side dugout's steps) is never in the slot.</summary>
        public const float SlotRoomProbeM = 1.0f;

        /// <summary>
        /// ⭐⭐ VT-14 — the walker's slot rule, one function: a person's step from <paramref name="fromZ"/> that lands at <paramref name="landingZ"/> more than
        /// <see cref="SlotDropM"/> lower, inside a V earthwork, below its boards, ON THE V's GROUND ⇒ <paramref name="onBoards"/> (the nearest board point) instead.
        /// ⭐ CE-13106 — only on the GROUND (<see cref="GroundGrade.OnGround"/>) and NOT standing in a buried room's air (<see cref="SlotRoomProbeM"/> over the landing): the side dugout's first two
        /// steps are BUILT floors cut 0.35 / 0.70 m under the boards in the V's wall, and a man going down them is not falling into the slot (📐 coordinator:
        /// <c>front-side-dugout</c> row (1) red once the rescue lifted him back). No query ⇒ the old rule (any landing).
        /// </summary>
        public static bool TrySlotRescue(Fdp.Toolkit.Terrain.TerrainWorld world, Fdp.Toolkit.World.IWorldQuery? query, Vector2 at, float fromZ, float landingZ, out Vector3 onBoards)
        {
            onBoards = default;
            if (landingZ >= fromZ - SlotDropM) return false;
            if (!Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint(world, at, out onBoards) || landingZ >= onBoards.Z - SlotDropM) return false;
            // ⭐ CE-13106 — ⛔ "on the ground" alone was not enough: 📐 he trips it on the first notch step's EDGE (y 100.52, landing 0.15) where the V's floor lies 0.06–0.11 under it —
            //   within the floor tolerance, and the ground point is UNDER the step's box, not in it. ⭐ The decisive fact: he stands INSIDE a buried room's air (a point at his waist is in a volume)
            return query == null || (GroundGrade.OnGround(query, at, landingZ) && !query.InVolume(new Vector3(at, landingZ + SlotRoomProbeM)));
        }

        /// <summary>
        /// ⭐ <c>CE-2636</c> — a person at <paramref name="at"/> with feet at <paramref name="z"/> stands ON a V trench's boards: inside the V, within its boards' width
        /// (<see cref="Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint"/> answers his own spot) and at the boards' height (<see cref="HumanGait.OnFloorTolerance"/>).
        /// The ground-slope rule does not apply there: the boards are a floor, the heightfield under them the V's cut. Loops only, no allocation.
        /// </summary>
        /// <summary>
        /// ⭐⭐ <c>CE-13417</c> — the part of a step refused by the ledge rule (CE-3145) that he may still take: the step's X part alone or its Y part alone,
        /// the LONGER of those whose floor lies within <see cref="HumanGait.MaxStepDown"/> of his own AND that brings him closer to <paramref name="goal"/>
        /// (by at least <see cref="LedgeSlideGain"/> of the part's length). False when none does (he stays, and the move can fail and be planned again).
        /// 📐 village-street-fight: without the goal test a prone man at a terrace edge crept ~1 mm/s AWAY from his spot for 20 s+ — never stopped, so the
        /// stuck watchdog never fired, and he lay in the open (CE-8322). No allocation.
        /// </summary>
        internal static bool LedgeSlide(Fdp.Toolkit.World.IWorldQuery terrain, Vector2 here, Vector2 to, float z, Vector2 goal, out Vector2 slid, out float slidZ)
        {
            slid = here; slidZ = z;
            var step = to - here;
            float best = 0f;
            for (int axis = 0; axis < 2; axis++)
            {
                var at = axis == 0 ? new Vector2(to.X, here.Y) : new Vector2(here.X, to.Y);
                float part = axis == 0 ? MathF.Abs(step.X) : MathF.Abs(step.Y);
                if (part <= best || part < 1e-4f) continue;
                float floor = terrain.SurfaceZ(at.X, at.Y, z);
                if (floor < z - HumanGait.MaxStepDown || floor > z + HumanGait.MaxStepDown) continue;
                if (Vector2.Distance(here, goal) - Vector2.Distance(at, goal) < LedgeSlideGain * part) continue;   // it must take him toward his spot
                best = part; slid = at; slidZ = floor;
            }
            return best > 0f;
        }

        /// <summary>⭐ <c>CE-13417</c> — a ledge slide must bring him this share of its length closer to his move's end (0.25 at a stairwell corner beside his window).</summary>
        public const float LedgeSlideGain = 0.1f;

        internal static bool OnTrenchBoards(Fdp.Toolkit.Terrain.TerrainWorld world, Vector2 at, float z)
            => Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint(world, at, out var b)
               && Vector2.DistanceSquared(new Vector2(b.X, b.Y), at) < 0.05f * 0.05f
               && MathF.Abs(b.Z - z) <= HumanGait.OnFloorTolerance;

        /// <summary>⭐ How close to a frame's deck a body must stand to be aboard it (m): the floor tolerance of a man's step.</summary>
        public const float AboardFloorTolerance = 0.05f;

        /// <summary>
        /// ⭐⭐ <c>CE-3607</c> (C3; design §7.2) — the body's OWN step decides whether it is <see cref="Fdp.Toolkit.Terrain.Aboard"/>: standing on a frame's floor
        /// (at the frame's tick-start pose) ⇒ aboard, with its place and heading in the frame — ADDED WITH THAT VALUE through the batch's command buffer
        /// (⛔ never added and then written), updated in place while it stays; on the world's floor ⇒ removed. Writes only its own entity.
        /// </summary>
        private void MarkAboard(EntityRepository repo, Entity entity, Vector3 at, float yaw)
        {
            // ⭐ CE-14006 — the ONE marker, shared with the air step (Fdp.Toolkit.Terrain.AboardMarking): a walker's feet ARE his position,
            //   so he is probed where he stands. ⛔ Not a second copy: an aircraft on a carrier's deck must be marked by this same rule.
            // ⭐ CE-18079 — boarding or leaving a frame adds / removes Aboard (and may add FrameMomentum) through the batch's buffer: the tick's last substep
            if (_aboard && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity) != (_frames != null && Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(_frames, at, AboardFloorTolerance) >= 0))
                t_lastSubstep = true;
            Fdp.Toolkit.Terrain.AboardMarking.Mark(repo, entity, _frames, at, yaw, AboardFloorTolerance, t_ctx);
        }

        /// <summary>⭐ CE-4040 / CE-3796 — the door funnel's aim (world XY) for a man at <paramref name="at"/> in reach of a door on his path (the terrain's, or a
        /// moving building's own), not yet through it.</summary>
        private bool TryDoorFunnel(EntityRepository repo, in CustomTrajectory path, in NavState nav, Vector3 at, out Vector2 aim)
        {
            aim = default;
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() || repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() is not { } terrain
                || !DoorSpace.TryOf(_trajectoryPool, nav.TrajectoryId, terrain, _frames, out var space)) return false;
            var local = space.Local(at);
            var here = new Vector2(local.X, local.Y);
            if (DoorPassageSystem.DoorToPass(path, nav.ProgressS, in space, here, out var from) is not int door
                || Vector2.Distance(here, space.World.Doors[door].Center) > Fdp.Toolkit.Terrain.DoorRules.ReachMetres
                || !Fdp.Toolkit.Terrain.DoorApproach.Funnel(space.World, door, from, here, out var localAim)) return false;   // ⭐ CE-2259 — his side is where his path comes from
            var world = space.ToWorld(new Vector3(localAim, local.Z));
            aim = new Vector2(world.X, world.Y);
            return true;
        }

        private bool _momentum;

        /// <summary>A man's waist over his feet (m): where a wall stops the speed he kept off a frame.</summary>
        public const float MomentumWaistM = 0.9f;

        /// <summary>
        /// ⭐⭐ <c>CE-3763</c> ② (R-4446; Vehicles_With_Decks §5o) — the speed a man KEPT stepping off a moving frame (<see cref="Fdp.Toolkit.Terrain.FrameMomentum"/>), added to this step's
        /// place, fading linearly to nothing by its <c>Until</c>; then the component goes (through the batch's buffer). ⛔ Never through a wall: the drift is cut where
        /// <see cref="Fdp.Toolkit.Terrain.TerrainWorld.SegmentBlocked"/> at his waist stops it; a manual man's drift must stay on the walkable mesh (the CE-3181 rule). Aboard
        /// again ⇒ the frame carries him and the drift ends. Writes only his own entity. 0 B.
        /// </summary>
        private Vector2 Drift(EntityRepository repo, Entity entity, in SimTransform tf, in NavState nav, Vector2 pos2D, float dt)
        {
            var m = repo.GetComponentRO<Fdp.Toolkit.Terrain.FrameMomentum>(entity);
            double now = repo.HasSingletonUnmanaged<GlobalTime>() ? repo.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : repo.SimulationTime;
            double left = (double)m.Until - now;
            if (left <= 0d || (_aboard && repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(entity)))
            {
                t_lastSubstep = true;   // ⭐ CE-18079
                if (t_ctx is { } c) c.Commands.RemoveComponent<Fdp.Toolkit.Terrain.FrameMomentum>(entity); else repo.RemoveComponent<Fdp.Toolkit.Terrain.FrameMomentum>(entity);
                return pos2D;
            }
            float fade = (float)Math.Clamp(left / Fdp.Toolkit.Terrain.AboardMarking.MomentumFadeSeconds, 0d, 1d);
            var to = pos2D + m.Velocity * (fade * MathF.Max(dt, 0f));
            if (_terrainWorld != null && _terrainWorld.SegmentBlocked(new Vector3(pos2D, tf.Position.Z + MomentumWaistM), new Vector3(to, tf.Position.Z + MomentumWaistM))) return pos2D;
            if (nav.Mode == KinematicsMode.Manual && repo.HasSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()
                && !ManualMotion.IsOnMesh(repo.GetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()!, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry, to, tf.Position.Z)) return pos2D;
            return to;
        }

        private static bool IsAboard(EntityRepository repo, Entity body, Entity frame)
            => repo.HasComponent<Fdp.Toolkit.Terrain.Aboard>(body) && repo.GetComponentRO<Fdp.Toolkit.Terrain.Aboard>(body).Frame.Resolve(repo) == frame;

        /// <summary>⭐ CE-3623 ② — the refusals already logged (body, carrier): one line each, never per tick.</summary>
        [Fdp.Core.WorldDerived("log-once latch, no effect on outcome")]
        private readonly System.Collections.Concurrent.ConcurrentDictionary<(Entity, Entity), byte> _tooDeepLogged = new();
        private int _epoch;

        private bool FinishMove(EntityRepository repo, Entity entity, ref VehicleState state, ref NavState nav,
            ref SimTransform tf, ref SimVelocity vel, Vector2 pos2D, Vector2 fwd2D, Vector2 planar, float yawRate, bool person, float dt,
            bool bentWalker = false, in VehicleParams hull = default)
        {
            bool held = false;
            bool crushing = false;   // ⭐ CE-13011 — this step broke through an obstacle whose box still stands
            if (person && _momentum && repo.HasComponent<Fdp.Toolkit.Terrain.FrameMomentum>(entity)) pos2D = Drift(repo, entity, in tf, in nav, pos2D, dt);   // ⭐ CE-3763 ② — before his ground
            // Output conversion
            // ⭐⭐ W8 (R-182) — the movement model itself puts the vehicle on the surface under it: the
            //   ground, a roof, or the floor nearest its current Z (a garage deck). There is NO separate
            //   ground-clamp step. Without a terrain world the Z is kept, as before.
            // ⭐ CE-4598 (B-1, D-4) — a HULL's surface never includes a wall panel's top: a vehicle meets a low garden wall, never drives onto it
            float z = _terrain != null && Clamped(repo, entity)
                ? (person ? _terrain.SurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z) : _terrain.HullSurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z))
                : tf.Position.Z;
            // ⭐⭐ CE-13095 (Water_And_Boats §5, NV-1) — A MAN OUT OF HIS DEPTH SWIMS (Swim.Deep): his step is held to swim speed, he rides the water's surface
            //   (WaterSurface.HeightAt — the waves too), and his stance says so (Swimming — no weapon, the IG's swim clip). Shallower he wades on the bed as before.
            //   ⛔ Entering is unchanged: CE-4695 below still keeps a walker from wading in from dry ground (he is in the water only where he was put, or thrown).
            byte swimming = 0;
            bool afloat = false;   // ⭐ CE-3858 — an amphibian placed on the water this step: its rise off the bed is not a wall
            // ⭐⭐ CE-3747 (Vehicles_With_Decks H-4 / C-8, S3) — DEPTH IS MEASURED FROM WHAT HE STANDS ON: he swims or wades only on the BED (CE-4695's floor test:
            //   z within OnFloorTolerance of the ground, not in a volume) — a man on a boat's deck over the sea, or on a bridge's deck over a river, is DRY.
            //   ⛔ Before, depth was read under his x, y only and he fell through the boat into the sea the first tick he stood aboard.
            bool inVolume = _terrainWorld != null && _terrainWorld.InVolume(new Vector3(pos2D.X, pos2D.Y, z));   // a tunnel, a room under the ground: dry
            bool onBed = _terrainWorld != null && z <= _terrainWorld.GroundHeightAt(pos2D.X, pos2D.Y) + HumanGait.OnFloorTolerance && !inVolume;
            // ⭐⭐ CE-3762 (Vehicles_With_Decks, NV-10) — and a man whose FLOOR is more than his depth under the water's surface (a sinking deck, a flooded pier) swims too:
            //   off that floor his Aboard ends (MarkAboard finds no deck under him at the surface)
            if (person && _water is { Any: true } swimWater && swimWater.Contains(pos2D)
                && (onBed ? Fdp.Toolkit.Terrain.Swim.Deep(_terrainWorld!, swimWater, pos2D) : !inVolume && Submerged(pos2D, z)))   // ⭐ CE-3762 — never in a tunnel under the water (CE-3595)
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                var step = pos2D - here;
                float most = Fdp.Toolkit.Terrain.Swim.SpeedMps * dt;
                if (step.LengthSquared() > most * most)
                {
                    pos2D = here + step * (most / step.Length());
                    planar = Vector2.Normalize(step) * Fdp.Toolkit.Terrain.Swim.SpeedMps;
                }
                state.Speed = MathF.Min(state.Speed, Fdp.Toolkit.Terrain.Swim.SpeedMps);
                // ⭐⭐ CE-3866 (§8.2 ⑤) — A HULL ACROSS HIS LINE: a swimmer on a leg marked Water rounds it (OpenWaterSteer, the one open-water detour, ships' too)
                if (Vessels.Count > 0 && dt > 0f && OnWaterLeg(in nav) && TryNextPathPoint(in nav, here, out var ahead2))
                {
                    var mover = new Fdp.Toolkit.Navigation.Mover { Position = here, Speed = Fdp.Toolkit.Terrain.Swim.SpeedMps, HalfLength = SwimmerHalfM, HalfWidth = SwimmerHalfM,
                                                                    Pad = SwimmerPadM, Self = entity,
                                                                    Goal = new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y), HasGoal = true };
                    var detour = Fdp.Toolkit.Navigation.OpenWaterDetour.SideOfMotion(ahead2 - here, new Vector2(vel.Linear.X, vel.Linear.Y));
                    var at = Fdp.Toolkit.Navigation.OpenWaterSteer.Heading(in mover, ahead2, Vessels, ref detour, new SwimWater(_water));
                    if (detour.Active && (at - here).LengthSquared() > 1e-4f)
                    {
                        var dir = Vector2.Normalize(at - here);
                        pos2D = here + dir * most;
                        planar = dir * Fdp.Toolkit.Terrain.Swim.SpeedMps;
                        fwd2D = dir;
                    }
                }
                float surface = Fdp.Toolkit.Terrain.WaterSurface.HeightAt(_terrainWorld!, _sea, pos2D.X, pos2D.Y, _seaTime);
                if (!float.IsNaN(surface)) { z = surface; swimming = 1; }
            }
            // ⭐⭐ CE-3857 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-10, A-2) — AN AMPHIBIAN AFLOAT: where the water over the bed is deeper than its float depth it rides the
            //   surface — z = the water line (HullFloat.Place: bow, stern, port, starboard — the waves too) less its float depth — at no more than its water speed; shallower it drives on
            //   the bed as any hull. Continuous by construction: at the float depth the water line less the float depth IS the bed. Its plan is the vehicle layer's (band 7), never NavalMotionModel.
            else if (!person && _water is { Any: true } floatWater && !inVolume && floatWater.Contains(pos2D) && _terrainWorld != null
                     && Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious
                     && AfloatZ(repo, entity, in hull, pos2D, fwd2D, out float afloatZ, out float waterSpeed)
                     && z < afloatZ)   // ⭐ CE-3874 — only where what is under it lies BELOW the float position: on a craft's deck or ramp it drives the deck, never drops to the water line
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                var step = pos2D - here;
                float most = waterSpeed * dt;
                if (step.LengthSquared() > most * most)
                {
                    pos2D = here + step * (most / step.Length());
                    planar = Vector2.Normalize(step) * waterSpeed;
                    AfloatZ(repo, entity, in hull, pos2D, fwd2D, out afloatZ, out _);
                }
                // ⭐⭐ CE-3870 (A-3) — a hull across its line: the ONE open-water detour, as a swimmer's (§8.2 ⑤) — a moored boat over the bed is never driven through
                if (Vessels.Count > 0 && dt > 0f && OnWaterLeg(in nav) && TryNextPathPoint(in nav, here, out var ahead3))
                {
                    var mover = new Fdp.Toolkit.Navigation.Mover { Position = here, Speed = waterSpeed, HalfLength = 0.5f * hull.Length, HalfWidth = 0.5f * hull.Width,
                                                                    Pad = AmphibianPadM, TurnRadius = AmphibianTurnOutM, Self = entity,
                                                                    Goal = new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y), HasGoal = true };
                    var detour = Fdp.Toolkit.Navigation.OpenWaterDetour.SideOfMotion(ahead3 - here, new Vector2(vel.Linear.X, vel.Linear.Y));
                    var head = Fdp.Toolkit.Navigation.OpenWaterSteer.Heading(in mover, ahead3, Vessels, ref detour, new SwimWater(_water));
                    if (detour.Active && (head - here).LengthSquared() > 1e-4f)
                    {
                        var dir = Vector2.Normalize(head - here);
                        pos2D = here + dir * most;
                        planar = dir * waterSpeed;
                        fwd2D = dir;
                        AfloatZ(repo, entity, in hull, pos2D, fwd2D, out afloatZ, out _);
                    }
                }
                if (MathF.Abs(state.Speed) > waterSpeed) state.Speed = MathF.CopySign(waterSpeed, state.Speed);
                z = afloatZ;
                afloat = true;
            }
            // ⭐ CE-13095 — and in water up to his depth he WADES (user: out of a boat onto a beach, or swimming in, he stands up and wades): on the bed, slowed
            else if (person && onBed && _water is { Any: true } wadeWater && Fdp.Toolkit.Terrain.Swim.Wading(_terrainWorld!, wadeWater, pos2D))
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                var step = pos2D - here;
                float most = Fdp.Toolkit.Terrain.Swim.WadeSpeedMps * dt;
                if (step.LengthSquared() > most * most)
                {
                    pos2D = here + step * (most / step.Length());
                    planar = Vector2.Normalize(step) * Fdp.Toolkit.Terrain.Swim.WadeSpeedMps;
                    z = _terrain != null && Clamped(repo, entity) ? _terrain.SurfaceZ(pos2D.X, pos2D.Y, tf.Position.Z) : z;
                }
                state.Speed = MathF.Min(state.Speed, Fdp.Toolkit.Terrain.Swim.WadeSpeedMps);
            }
            // ⭐ CE-3145 (R-247) — A PERSON NEVER STEPS OFF A LEDGE: standing on a floor, a step whose floor is more than
            //   HumanGait.MaxStepDown lower is not taken (he stays, stopped). Stairs and ramps descend in small steps, so they pass.
            //   📐 bt-window-duel: the path skirts House A's stairwell by 5 cm and a cut corner dropped A 3 m to the ground floor.
            if ((person || hull.Class == VehicleClass.Quadruped) && _terrain != null && z < tf.Position.Z - HumanGait.MaxStepDown)
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                if (MathF.Abs(_terrain.SurfaceZ(here.X, here.Y, tf.Position.Z) - tf.Position.Z) <= HumanGait.OnFloorTolerance)
                {
                    // ⭐⭐ CE-13417 — he SLIDES along the ledge rather than freezing at it: of the step's two axis parts, the longer one that stays on his floor
                    //   (within MaxStepDown) is taken. 📐 ia-area-defend (traced): the route turned round House A's stairwell corner 0.09 m off the hole (the
                    //   infantry mesh is not pulled in at a drop), every straight step from there clipped the hole's corner, and the guard stood FailedBlocked
                    //   at the mouth of the 1 m strip for the whole watch — never reaching his window. A man at a stairwell corner sidesteps; he never drops.
                    if (LedgeSlide(_terrain, here, pos2D, tf.Position.Z, new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y), out var slid, out float slidZ))
                    {
                        pos2D = slid;
                        z = slidZ;
                    }
                    else
                    {
                        pos2D = here;
                        z = tf.Position.Z;
                        state.Speed = 0f;
                        planar = Vector2.Zero;
                    }
                }
            }
            // ⭐⭐ VT-14 (📄 DESIGN_Earthworks_V_Trench §9; backend `2026-12-21`) — A PERSON NEVER DROPS INTO A V's SLOT: a step that would take him down
            //   more than SlotDropM inside a V earthwork to below its boards puts him on the NEAREST BOARD POINT instead. 📐 Found by behaviors (front-trench-occupy):
            //   a man who climbed in stepped 0.1 m off the 1 m boards' edge (a 0.48 m drop, inside MaxStepDown) and stood on the V's floor for good.
            if (person && _terrainWorld != null && TrySlotRescue(_terrainWorld, _terrain, pos2D, tf.Position.Z, z, out var onBoards))
            {
                pos2D = new Vector2(onBoards.X, onBoards.Y);
                z = onBoards.Z;
            }
            // ⭐⭐ CE-13003 (MF-1a SL-3; 📄 docs/DESIGN_Terrain_Height.md §10) — A PERSON NEVER GOES ONTO GROUND STEEPER THAN HumanGait.MaxSlopeDegrees (45°): a
            //   step on the ground whose grade along it is steeper than that is not taken — except DOWNHILL by a man already standing on such ground (he may
            //   get off it; ⛔ "steeper than where he stands" (tried): a slope steepening a little per step was climbed, and a uniform one pinned him by float noise), — the ledge rule's shape. Here, so the manual (possessed) step meets it too (CE-3173). Stairs, ramps, floors: not ground, untouched.
            if (person && _terrain != null && dt > 0f)
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                var step = pos2D - here;
                if (step.LengthSquared() > 1e-8f && GroundGrade.OnGround(_terrain, here, tf.Position.Z) && GroundGrade.OnGround(_terrain, pos2D, z)
                    // ⭐ CE-5132 — not on a craft's ramp or deck lying a few cm over the ground: that is a floor. 📐 os-carrier-loads: on the Cinderella's lip, 3 cm over the quay, the rule read the quay's face
                    //   half a metre ahead and every marine stopped 0.4 m before the edge
                    && !(_frames is { Count: > 0 } floors && Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(floors, new Vector3(pos2D, z), AboardFloorTolerance) >= 0)
                    // ⭐⭐ CE-2636 — nor on a V trench's BOARDS (a slab floor, V-Trench VT-2; "no slot", §10 VT-16): the heightfield under them is the V's cut. 📐 front-trench-defend:
                    //   a man on the boards stepping along them read GroundGrade.Ahead −2.15 (65°) — the V below — 860 refusals in 15 s, every man authored in the trench frozen
                    && !(_terrainWorld != null && OnTrenchBoards(_terrainWorld, here, tf.Position.Z) && OnTrenchBoards(_terrainWorld, pos2D, z)))
                {
                    var dir = Vector2.Normalize(step);
                    // ⭐ CE-3589 — the grade of the ground he steps ONTO: AHEAD of the new point (a forward difference). 📐 measured: the centred grade (±0.5 m) read the V's cut
                    //   BEHIND a man stepping off a bunker's approach boards onto its dug floor (~70°) and held him on the threshold; the cliff he walks away from is not ground he climbs
                    float ahead = GroundGrade.Ahead(_terrain, pos2D, dir);
                    if (HumanGait.SteeperThanWalkable(ahead) && !(z < tf.Position.Z && HumanGait.SteeperThanWalkable(GroundGrade.Along(_terrain, here, dir))))
                    {
                        pos2D = here;
                        z = tf.Position.Z;
                        state.Speed = 0f;
                        planar = Vector2.Zero;
                    }
                }
            }
            // ⭐ CE-4695 — NOTHING ON THE GROUND WADES INTO A RIVER FROM DRY GROUND (a man, an animal, a hull — nothing here floats): there is no water model
            //   (DESIGN_Bridge_Laying Q-3), so only the navmesh kept a mover out of the water, and one off it was free. 📌 bl-assault-crossing (measured live):
            //   crowded off a laid bridge's ramp, a rifleman slid along the deck's side over the river bed (x pinned at the deck's edge, z 0); 📌 bl-floating-bridge:
            //   a tank drove into the river beside the deck. A step from dry ground to a point under water whose floor is the BED (not a deck over it) is not
            //   taken — the ledge rule's shape; on a deck, or already in the water (it may come out), it is.
            if (_terrainWorld != null && _water is { Any: true } water)
            {
                var from = new Vector2(tf.Position.X, tf.Position.Y);
                // ⭐ CE-3736 (§9d BW-3) — except a MAN whose move ENDS in the water: ordered to swim, or to board a boat — he wades in (the swim rule takes over)
                // ⭐⭐ CE-3824 (DESIGN_Swimmers_On_The_Navmesh §1 R4) — or a man whose PATH is marked to enter the water here (a ford, an island hop: the leg he walks is marked Water by the planner)
                bool ordered = person ? water.Contains(new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y)) || OnWaterLeg(in nav)
                             : OnWaterLeg(in nav);   // ⭐ CE-3848 — a VEHICLE on a leg the planner marked Water (a ford it was ordered, VW-6) is past the polygon rule too
                // ⭐⭐ CE-3847 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-9, VW-14) — a VEHICLE in water by the ONE cell rule (WaterCells, the bake's own): ① ENTRY — a step from a dry cell
                //   into a water cell is taken when its leg is marked Water (the planner opened a ford) or the cell is a BROOK, and the depth there is within its fording depth (a floater: always);
                //   ② EVERY step inside — never deeper than max(its fording depth, the depth where it is) (a floater: no limit). ③ The speed in water: ≤ 4 m/s up to half its depth, ≤ 2 m/s deeper.
                //   Water with no carved bed (no such cell) keeps the polygon rule below (CE-4695).
                bool vehicleWater = false;
                if (!person && z <= _terrainWorld.GroundHeightAt(pos2D.X, pos2D.Y) + HumanGait.OnFloorTolerance && !_terrainWorld.InVolume(new Vector3(pos2D.X, pos2D.Y, z)))
                {
                    // ⚠ only a WATER cell whose surface is over the body counts (📌 vf-convoy-takes-bridge: a rim cell — the dry top of a carved bank — or a bridge's ramp
                    //   at the bank's height is dry ground; counting it held every truck at the bridge's foot)
                    bool wetNext = Fdp.Toolkit.Terrain.WaterCells.IsWetAt(_terrainWorld, pos2D, z, out float dNext);
                    bool wetHere = Fdp.Toolkit.Terrain.WaterCells.IsWetAt(_terrainWorld, from, tf.Position.Z, out float dHere);
                    if (wetNext || wetHere)
                    {
                        vehicleWater = true;
                        float depthNext = dNext, depthHere = dHere;
                        float fording = Fdp.Toolkit.Motion.Locomotions.FordingDepthM(repo, entity);
                        bool floats = Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious;
                        bool refuse = false;
                        if (wetNext && !wetHere)
                            refuse = !(OnWaterLeg(in nav) || Fdp.Toolkit.Navigation.WaterBodies.Of(_terrainWorld).IsBrook(water.At(pos2D))) || (!floats && depthNext > fording);   // ① entry
                        else if (wetNext)
                            refuse = !floats && depthNext > MathF.Max(fording, depthHere) + 1e-3f;   // ② inside: never deeper
                        // ⭐⭐ CE-3867 — A SHALLOW FORDER KEEPS TO HIS PATH IN WATER, at walking pace: his allowed corridor there is about a cell wide, and the follower's corner cut left it
                        //   (coast's brook: the motorcycle 1 m west of its path, every further step deeper than 0.3 m; with no reverse he stood in the water for good). Any vehicle whose step is
                        //   refused takes the path's own step instead too
                        if ((refuse || (!floats && fording <= ShallowForderM && OnWaterLeg(in nav))) && TryPathStepInWater(in nav, from, dt, MathF.Max(fording, depthHere), out var onPath, out var along))
                        {
                            pos2D = onPath;
                            z = _terrainWorld.GroundHeightAt(pos2D.X, pos2D.Y);
                            fwd2D = along;
                            yawRate = 0f;
                            state.Speed = WaterRecoverMps;
                            planar = along * WaterRecoverMps;
                        }
                        else if (refuse)
                        {
                            pos2D = from;
                            z = tf.Position.Z;
                            state.Speed = 0f;
                            planar = Vector2.Zero;
                        }
                        else if (!floats)
                        {
                            // ③ the speed in water (the deeper of the two cells): a bow wave swamps the engine above ~8 km/h in deep fording
                            float cap = Fdp.Toolkit.Navigation.WaterCrossing.SpeedCapMps(MathF.Max(depthNext, depthHere), fording);
                            var step = pos2D - from; float len = step.Length();
                            if (dt > 0f && len > cap * dt) { pos2D = from + step * (cap * dt / len); z = _terrainWorld.GroundHeightAt(pos2D.X, pos2D.Y); }
                            if (MathF.Abs(state.Speed) > cap) state.Speed = MathF.CopySign(cap, state.Speed);
                        }
                    }
                }
                // ⭐ CE-3847 (VW-14) — a vehicle in a BROOK with no wet cell under it (narrower than a cell) is on plain ground, as the mesh has it (a brook is always passable). ⚠ CE-3848:
                //   only a brook — a river's dry rim keeps the polygon rule (📌 vf-convoy-takes-bridge: without it a truck that drifted off a bridge's foot drove down the bank)
                bool cellless = !person && !vehicleWater && water.At(pos2D) is { } wetBody && Fdp.Toolkit.Navigation.WaterBodies.Of(_terrainWorld).IsBrook(wetBody);
                if (!ordered && !vehicleWater && !cellless && water.Contains(pos2D) && !water.Contains(from)
                    && (swimming != 0 || z <= _terrainWorld.GroundHeightAt(pos2D.X, pos2D.Y) + HumanGait.OnFloorTolerance)   // ⭐ CE-3736 — a step that would make him SWIM counts too: his z is the surface then, not the bed (without it a man pushed off a deck into deep water swam away — CE-4695's case)
                    && !_terrainWorld.InVolume(new Vector3(pos2D.X, pos2D.Y, z)))   // ⭐ CE-3593 (A3) — a man inside a buried volume (a tunnel under the river) is under it, not wading into it
                {
                    pos2D = from;
                    z = tf.Position.Z;
                    state.Speed = 0f;
                    planar = Vector2.Zero;
                    swimming = 0;
                }
            }
            // ⭐ CE-13095 — his stance says whether he swims (after the entry rule: a refused step leaves him dry)
            if (person && _stances && repo.HasComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(entity))
            {
                ref var stance = ref repo.GetComponentRW<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(entity);
                if (stance.Swimming != swimming) stance.Swimming = swimming;
            }
            // ⭐ CE-2198 — A VEHICLE NEVER ENTERS A BUILDING: a step whose hull-height line crosses a CLOSED BARRIER (a building's wall, a
            //   closed door — R-252's meaning, never a geometry type), or that rises like a wall (steeper than VehicleMaxClimbSlope and
            //   taller than VehicleMaxStepM — inside a solid footprint the sampler offers only the roof), is not taken: it stops there.
            // ⭐ CE-2304 (N3) — and A PERSON IS NEVER PUSHED THROUGH ONE: a walker's step that avoidance bent is traced against closed
            //   barriers the same way (only the barrier test — a stair rises like a wall). The navmesh rule above it cannot hold him
            //   alone: the mesh stops a body radius short of every wall, and a man pushed into that margin is "off the mesh" and free.
            //   📌 Live in sq-defend-house a rifleman with no move at all was shoved 1.3 m out through the south wall at 3 m/s.
            // ⭐⭐ CE-3286 (R-3025; Motion Domains §5f) — and the VEHICLE is its HULL, not its centre: the step is traced for the four corners
            //   and the centre (HullClearance.StepBlocked; a corner already inside may move out), and a refused step keeps the HEADING too.
            //   📌 Live: the centre-only trace let the front half of a tank and of a technical stand inside a building, and the heading crept
            //   ~1°/s while held, sweeping corners in.
            // ⭐ CE-3607 (C3; design §7.4) — and EVERY step of a man near a MOVING building is traced (not only a bent one): no navmesh holds him off its walls
            bool nearFrame = person && _frames != null && Fdp.Toolkit.Terrain.TerrainWorld.NearAFrame(_frames, tf.Position, new Vector3(pos2D, z));
            if ((!person || bentWalker || nearFrame) && _terrain != null)
            {
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                float rise = z - tf.Position.Z;
                // ⭐ CE-3858 — ⛔ not for a hull the WATER lifted this step (an amphibian put in on the bed rises to its float line: 📐 am-river-swim — every step read as a wall,
                //   the move ended FailedBlocked at progress 0)
                bool wall = !person && !afloat && rise > VehicleMaxStepM && rise > VehicleMaxClimbSlope * Vector2.Distance(here, pos2D);
                Vector2 hereFwd = fwd2D;
                var barrier = wall && Vector2.DistanceSquared(here, pos2D) > 1e-8f
                    ? new CarKinem.Controllers.BarrierHit(true, -1, pos2D, Vector2.Normalize(here - pos2D)) : default;   // ⭐ CE-4600 — the centre rose into a solid piece
                if (!wall && person && Vector2.DistanceSquared(here, pos2D) > 1e-8f)
                {
                    wall = CrossesClosedBarrier(here, tf.Position.Z, pos2D, z);
                    // ⭐⭐ CE-3793 — near a MOVING building his step is traced at HEAD height too, against its walls, shut doors and closed ramp: a frame's shell stands on
                    //   its floor, above the ground under it, and a knee-height line passes beneath. 📐 Measured (mb-c130-board, the ramp shut): all four riflemen walked
                    //   UNDER the C-130's 0.88 m belly — the knee line ran under the closed ramp's hinge and the cargo floor. Upright or not, a man fits under neither.
                    if (!wall && nearFrame)
                        wall = Fdp.Toolkit.Terrain.TerrainWorld.FramesBlock(_frames!, new Vector3(here, tf.Position.Z + HeadProbeM), new Vector3(pos2D, z + HeadProbeM));
                    // ⭐⭐ CE-3871 — and LOW for a man on the BED beside a craft (wading, or standing under its side): the hull below its deck is under his knee line, so he walked
                    //   into the bow through the hull side (📐 nv-board-and-stand: a bed 2 cm higher than before, Boarder 5 at (301.6, 699), z −0.25; the probe at z + 0.4)
                    if (!wall && nearFrame && onBed)
                        wall = Fdp.Toolkit.Terrain.TerrainWorld.FramesBlock(_frames!, new Vector3(here, tf.Position.Z + LowProbeM), new Vector3(pos2D, z + LowProbeM));
                }
                else if (!wall && !person)
                {
                    hereFwd = FacingOf(tf.Rotation);
                    bool sized = HullClearance.HasBody(in hull);   // ⭐ CE-1958 — an animal by its body too (HasHull leaves it out: no backing)
                    wall = HullClearance.StepBarrier(_terrain, here, hereFwd, tf.Position.Z, pos2D, fwd2D, z,
                                                     sized ? hull.Length : 0f, sized ? hull.Width : 0f, out barrier,
                                                     sized && _water is { Any: true } && Fdp.Toolkit.Motion.Locomotions.Of(repo, entity) == Fdp.Toolkit.Tkb.Domain.LocomotionClass.Amphibious ? _water : null);
                }
                // ⭐ CE-4623 AB-6 — a JUMPER (a horse; a temperament that Jumps) clears a LOW FREE wall / fence (≤ JumpLinks.MaxHeightM) where it stands: not held, no break,
                //   no speed lost (the arc is the presentation's). Any other animal, a building's wall and a taller one hold as before. Not in a replay (as the breach).
                if (wall && !person && _terrainWorld != null && hull.Class == VehicleClass.Quadruped
                    && !Fdp.Toolkit.Replay.ReplayState.IsActive(repo)
                    && Fdp.Toolkit.Animals.AnimalFear.JumpsOver(repo, entity, _terrainWorld, in barrier, tf.Position.Z))
                {
                    wall = false;
                    if (barrier.Rise) z = MathF.Min(z, _terrain.GroundHeightAt(pos2D.X, pos2D.Y));   // the fence's top is not the ground it lands on
                }
                // ⭐⭐ CE-4600 (B-3; 📄 docs/DESIGN_Vehicle_Breaching.md §3.2) — a hull a PLAYER drives (the B-1 gate: the Manual branch, a live possession, no replay)
                //   meets a barrier: the contact rule decides — a small one broken lets the step go on at a speed loss; a building's bump or a too strong one holds it
                // ⭐ CE-4623 AB-7 (Animals AR-5) — and a PANICKED big animal (a herd in flight) through the same rule, its own row: a small fence, never a wall
                if (wall && !person && _terrainWorld != null
                    && ((HullClearance.HasHull(in hull) && HullBreakGate.MayBreak(repo, entity, in nav))
                        || (hull.Class == VehicleClass.Quadruped && !Fdp.Toolkit.Replay.ReplayState.IsActive(repo) && Fdp.Toolkit.Animals.AnimalFear.PanicBreaks(repo, entity))))
                {
                    float throttle = repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.ManualDrive>() && repo.HasComponent<Fdp.Toolkit.Navigation.ManualDrive>(entity)
                        && nav.Mode == KinematicsMode.Manual
                        ? repo.GetComponentRO<Fdp.Toolkit.Navigation.ManualDrive>(entity).Forward
                        : RamOrder.On(repo, entity, out _) ? 1f : 0f;   // ⭐ CE-4622 K-2 (RM-5) — a ramming AI hull PUSHES (full throttle in contact)
                    var stepVelocity = dt > 0f ? (pos2D - here) / dt : planar;
                    if (ContactBreach.OnContact(repo, entity, _terrainWorld, in hull, in barrier, here, FacingOf(tf.Rotation), tf.Position.Z, stepVelocity, throttle, dt, out float kept))
                    {
                        t_lastSubstep = true;   // ⭐ CE-18079 — the breach lands after the phase (a follow-up): the tick's last substep
                        wall = false;
                        state.Speed *= kept;
                        planar *= kept;
                        // a crushed obstacle's box stays in the world until it is removed and rebaked: its top is not the hull's ground
                        if (barrier.Rise) z = MathF.Min(z, _terrain.GroundHeightAt(pos2D.X, pos2D.Y));
                        crushing = true;   // ⭐ CE-13011 — nor is it under a corner: the hull is not lifted onto it (found by CE4600's rail)
                    }
                }
                // ⭐⭐ CE-3623 ② (design §7.9) — THE BOARDING CAP ON FOOT: a step that would put a body NOT already aboard it onto a frame it may not board (a 5th carrier,
                //   Riding.MayBoard) is refused like a closed barrier. A body already aboard is never thrown off.
                if (!wall && _aboard && _frames is { Count: > 0 } decks
                    && Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, new Vector3(pos2D, z), AboardFloorTolerance) is >= 0 and var onto
                    && !Fdp.Toolkit.Behavior.Riding.MayBoard(repo, decks[onto].Entity) && !IsAboard(repo, entity, decks[onto].Entity))
                {
                    wall = true;
                    if (_tooDeepLogged.TryAdd((entity, decks[onto].Entity), 0)) Console.WriteLine(Fdp.Toolkit.Behavior.Riding.TooDeepMessage(entity, decks[onto].Entity));
                }
                if (wall)
                {
                    pos2D = here;
                    z = tf.Position.Z;
                    state.Speed = 0f;
                    planar = Vector2.Zero;
                    if (!person) { fwd2D = hereFwd; yawRate = 0f; }
                    held = true;
                    // ⭐ CE-1958 — an AI animal held at a wall TURNS ON THE SPOT toward where it is going (it has no reverse and turns only while it
                    //   walks, so facing a fence with its way on behind it, it stood there for good). Never a possessed one (its rider steers it).
                    if (!person && hull.Class == VehicleClass.Quadruped && nav.Mode != KinematicsMode.Manual && HullClearance.HasBody(in hull))
                    {
                        var aim = AimOf(in nav, in hull, here, 0f) - here;
                        if (aim.LengthSquared() > 1e-4f
                            && HullClearance.TurnInPlace(_terrain, here, hereFwd, tf.Position.Z, Vector2.Normalize(aim), hull.Length, hull.Width,
                                                         AnimalPivotRadPerS * dt, out var turnedAt, out var turnedFwd))
                        {
                            pos2D = turnedAt;
                            fwd2D = turnedFwd;
                        }
                    }
                }
            }
            // ⭐⭐ CE-13005 / CE-13006 / CE-13011 (MF-1 B-2 VG-4, B-2a VG-6; 📄 docs/DESIGN_Terrain_Height.md §10.1) — A HULL RESTS ON THE GROUND UNDER ITS FOUR
            //   CORNERS and NEVER CLIMBS PAST ITS TYPE'S GRADE: the step's pose (BodyGeometry.HullPose — the same plane fit as a parked aircraft) pitching up beyond
            //   the rating is held like a wall (every step passes here: the AI path, manual drive, formation slots, avoidance, evade); otherwise the centre sits on
            //   the corners' plane when that is higher (a hull bridges a ditch) and the hull eases its pitch and roll toward the plane (HullTiltRadPerS — the
            //   1 m grid must not shake it). People and animals stay upright.
            bool tilted = false;
            float tiltPitch = 0f, tiltRoll = 0f;
            if (!person && _terrain != null && HullClearance.HasHull(in hull) && Clamped(repo, entity))
            {
                float climb = VehicleGrade.ClimbOf(in hull);
                var here = new Vector2(tf.Position.X, tf.Position.Y);
                var pose = Fdp.Toolkit.Tkb.Domain.BodyGeometry.HullPose(hull.Length, hull.Width, pos2D, MathF.Atan2(fwd2D.Y, fwd2D.X), _terrain, tf.Position.Z);
                var moved = pos2D - here;
                float travel = Vector2.Dot(moved, fwd2D) >= 0f ? 1f : -1f;
                if (!held && moved.LengthSquared() > 1e-8f && pose.Z > tf.Position.Z && VehicleGrade.Beyond(travel * MathF.Tan(pose.Pitch), climb))
                {
                    pos2D = here; fwd2D = FacingOf(tf.Rotation); yawRate = 0f;
                    z = tf.Position.Z;
                    state.Speed = 0f;
                    planar = Vector2.Zero;
                    held = true;
                    pose = Fdp.Toolkit.Tkb.Domain.BodyGeometry.HullPose(hull.Length, hull.Width, here, MathF.Atan2(fwd2D.Y, fwd2D.X), _terrain, tf.Position.Z);
                }
                else if (!crushing) z = MathF.Max(z, pose.Z);
                // the tilt the hull had (read back from its rotation — yaw · pitch · roll), eased toward the plane
                var f3 = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var l3 = Vector3.Transform(Vector3.UnitY, tf.Rotation);
                float pitchWas = MathF.Asin(Math.Clamp(f3.Z, -1f, 1f));
                float rollWas = MathF.Asin(Math.Clamp(l3.Z / MathF.Max(MathF.Cos(pitchWas), 1e-3f), -1f, 1f));
                float most = HullTiltRadPerS * MathF.Max(dt, 0f);
                float wantPitch = crushing ? pitchWas : (float)pose.Pitch, wantRoll = crushing ? rollWas : (float)pose.Roll;   // crushing: the box is not its ground
                tiltPitch = pitchWas + Math.Clamp(wantPitch - pitchWas, -most, most);
                tiltRoll = rollWas + Math.Clamp(wantRoll - rollWas, -most, most);
                tilted = true;
            }

            float dz = z - tf.Position.Z;
            tf.Position = new Vector3(pos2D.X, pos2D.Y, z);
            float yaw = MathF.Atan2(fwd2D.Y, fwd2D.X);
            if (_aboard && (person || _frames != null)) MarkAboard(repo, entity, tf.Position, yaw);   // ⭐ CE-3607 (C3)
            
            // X-forward, Y-left, Z-up convention.
            // Yaw is rotation around Z. 
            // We use CreateFromAxisAngle directly because CreateFromYawPitchRoll uses Y-axis for Yaw.
            tf.Rotation = tilted
                ? Fdp.Toolkit.Tkb.Domain.BodyGeometry.Rotation(yaw, new Fdp.Toolkit.Tkb.Domain.RestingPose(0f, (Fdp.Core.Angle)(tiltPitch), (Fdp.Core.Angle)(tiltRoll)))
                : Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);

            vel.Linear = new Vector3(planar.X, planar.Y, dt > 0f ? dz / dt : 0f);
            vel.Angular = new Vector3(0, 0, yawRate); // Yaw rate around Z

            // Write back state
            repo.SetComponent(entity, state);
            repo.SetComponent(entity, nav);
            repo.SetComponent(entity, tf);
            repo.SetComponent(entity, vel);
            return held;
        }

        /// <summary>The 2-D facing of a rotation (X-forward).</summary>
        private static Vector2 FacingOf(Quaternion rotation)
        {
            var f3 = Vector3.Transform(Vector3.UnitX, rotation);
            var f = new Vector2(f3.X, f3.Y);
            return f.LengthSquared() < 0.0001f ? Vector2.UnitX : Vector2.Normalize(f);
        }

        /// <summary>⭐ <c>CE-3575</c> — how far he still has to WALK: what is left of his path (a trajectory's length past his progress), else the
        /// straight line to the destination. ⛔ Not the straight line when a path exists — a point beside him can be a long way round (a stair, a wall).</summary>
        private float WalkLeft(in NavState nav, Vector2 pos2D)
        {
            if (nav.Mode == KinematicsMode.CustomTrajectory && _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj) && traj.IsLooped == 0)
                return MathF.Max(0f, traj.TotalLength - nav.ProgressS);
            return Vector2.Distance(pos2D, new Vector2(nav.FinalDestination.X, nav.FinalDestination.Y));
        }

        /// <summary>⭐ AQ104 I (R-2079) — a PERSON arrives only on the destination's level (<see cref="Fdp.Toolkit.World.Levels.Same"/>):
        /// arrival is judged in 2-D, and a man standing under a point one floor up was "arrived" (Peek and Fire §12.7, 160 s). A vehicle
        /// keeps the 2-D rule — ⛔ SUPERSEDED for a vehicle by CE-3947 below.
        /// ⭐⭐ <c>CE-3947</c> (Pattern of Life §8.5) — a VEHICLE too arrives only on the end's level: 📐 a car facing along the road turned wide past an underground ramp's mouth,
        /// followed the path's x/y across the ground OVER the deck and "arrived" there (nav-turn-into-ramp). Now it stands at that spot; the stall guard
        /// (<see cref="NavigationExecutionSystem"/>) replans from where it stands, and the new path enters the ramp from its own pose.</summary>
        private bool OnLevelOf(in VehicleParams @params, Vector3 at, Vector3 destination)
            => Fdp.Toolkit.World.Levels.Same(_terrain, at, destination);   // ⭐ CE-4623: a cat indoors arrives on its floor · ⭐ CE-3947: a car on its deck

        /// <summary>⭐ CE-3850 — the step (m) at which the path ahead is read for its turns, and the window (m) a turn's radius is judged over.</summary>
        private const float TurnAheadStepM = 1f, TurnAheadWindowM = 4f;

        /// <summary>⭐ CE-3850 — the crawl a hull keeps into a turn tighter than it can make (it turns as tight as it can, slowly).</summary>
        private const float TurnAheadCrawlMps = 2f;

        /// <summary>
        /// ⭐⭐ <c>CE-3850</c> (R-3130) — THE SPEED THE TURNS AHEAD ALLOW: the path ahead of the progress, read every <see cref="TurnAheadStepM"/> as far as this hull needs to stop
        /// (plus a window); over each <see cref="TurnAheadWindowM"/> its heading change gives a radius r and a turn speed √(<c>MaxLatAccel</c> · r) — never below a crawl — reached by
        /// braking at <c>MaxDecel</c> over the distance to it: v ≤ √(v_turn² + 2·d·s). The SAME relation the steer limit uses (<c>BicycleModel.MaxCorneringSpeed</c>), read ahead.
        /// Allocation-free (samples only).
        /// </summary>
        private float TurnAheadSpeed(in NavState nav, in VehicleParams p, float speedNow)
        {
            if (p.MaxLatAccel <= 0f || p.MaxDecel <= 0f || !_trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj) || traj.IsLooped != 0) return float.MaxValue;
            float v = MathF.Max(MathF.Abs(speedNow), 1f);
            float reach = v * v / (2f * p.MaxDecel) + TurnAheadWindowM * 2f;
            float s0 = nav.ProgressS, sEnd = MathF.Min(traj.TotalLength, s0 + reach);
            float best = float.MaxValue;
            for (float s = s0; s + TurnAheadWindowM <= sEnd; s += TurnAheadStepM)
            {
                var (_, h0, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, s);
                var (_, h1, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, s + TurnAheadWindowM);
                if (h0.LengthSquared() < 1e-6f || h1.LengthSquared() < 1e-6f) continue;
                float dTheta = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(h0), Vector2.Normalize(h1)), -1f, 1f));
                if (dTheta < 0.05f) continue;
                float r = TurnAheadWindowM / dTheta;
                float vTurn = MathF.Max(TurnAheadCrawlMps, MathF.Sqrt(p.MaxLatAccel * r));
                float allowed = MathF.Sqrt(vTurn * vTurn + 2f * p.MaxDecel * MathF.Max(0f, s - s0));
                if (allowed < best) best = allowed;
            }
            return best;
        }

        private (Vector2 pos, Vector2 heading, float speed) SampleCustomTrajectory(ref NavState nav, in VehicleParams @params, Vector2 pos2D,
                                                                               Vector2 fwd2D, float speedNow, float posZ)
        {
            // Check if we reached the end of the trajectory
            bool haveTraj = _trajectoryPool.TryGetTrajectory(nav.TrajectoryId, out var traj);
            if (haveTraj)
            {
                if (traj.IsLooped == 0 && nav.ProgressS >= traj.TotalLength - 0.1f && traj.Waypoints.Length > 0) // 10cm tolerance
                {
                    // ⭐ CE-2059 — arrival is confirmed by POSITION. Progress is dead-reckoned, so it can run ahead of the
                    //   vehicle (a turn-around at the start counted as progress: measured live, "arrived" 23 m short of home).
                    //   Outside the arrival radius the vehicle HOMES on the end point, braking by the real distance.
                    var endWp   = traj.Waypoints[traj.Waypoints.Length - 1];
                    var endXY   = new Vector2(endWp.Position.X, endWp.Position.Y);
                    float tol   = nav.ArrivalRadius > 0f ? nav.ArrivalRadius : DefaultTrajectoryArrivalRadius;
                    float toEnd = Vector2.Distance(pos2D, endXY);
                    // ⭐⭐ CE-2198 — homing is for a vehicle that has NOT arrived yet (progress ran ahead). 🔴 Once arrived it rolled past the
                    //   radius on its lag, homing re-engaged on a point now BEHIND it, at a speed capped only by the distance — which it
                    //   could not turn to, so the distance grew and it drove off at full speed (measured: 37 m sent, 440 m driven).
                    if (toEnd > tol && nav.HasArrived == 0)
                    {
                        Vector2 dir   = (endXY - pos2D) / toEnd;
                        float homing  = nav.TargetSpeed > 0f ? nav.TargetSpeed : MathF.Max(endWp.DesiredSpeed, TrajectoryEndCrawlSpeed);
                        homing = MathF.Min(homing, MathF.Max(StoppingSpeed(in @params, toEnd - tol, speedNow), TrajectoryEndCrawlSpeed));
                        // ⭐ CE-2198 — the end BEHIND the hull: creep while it turns, never speed away from it
                        if (Vector2.Dot(dir, fwd2D) < 0f) homing = MathF.Min(homing, TrajectoryEndCrawlSpeed);
                        // ⭐ CE-2206 — the end inside the hull's turning circle: drive on straight until it is not, then turn to it
                        if (@params.Class != VehicleClass.Pedestrian && InsideTurningCircle(in @params, pos2D, fwd2D, endXY))
                            return (pos2D + fwd2D, fwd2D, MathF.Min(nav.TargetSpeed > 0f ? nav.TargetSpeed : TurnClearanceSpeed, TurnClearanceSpeed));
                        return (pos2D + dir, dir, homing);
                    }
                    // ⭐ AQ104 I — at the end's map position but on another floor: not arrived; he stands until the move is sent again
                    if (nav.HasArrived == 0 && !OnLevelOf(in @params, new Vector3(pos2D, posZ), endWp.Position))
                        return (pos2D, fwd2D, 0f);

                    nav.HasArrived = 1;
                    // Provide the last waypoint position/tangent but 0 speed
                    {
                         var last = traj.Waypoints[traj.Waypoints.Length - 1];
                         // Keep current heading (via last tangent) to avoid spinning
                         // Steering is 2D-projected (§0.2); the carried trajectory Z is not fed here.
                         Vector2 lastXY = new Vector2(last.Position.X, last.Position.Y);
                         return (lastXY, TrajectoryPoolManager.EndTangent(traj.Waypoints), 0f);
                    }
                }
            }

            // SampleTrajectory returns the 3D position; project to XY for steering. The trajectory
            // Z is carried for fidelity/replication but does NOT drive vehicle dynamics: the vehicle's Z is
            // set by THIS system from the terrain world's surface (W8, docs/DESIGN_Terrain_World.md).
            var (pos, tangent, speed) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, nav.ProgressS);

            // ⭐ CE-2060 — the move's requested speed CAPS the path's own speed (a solver path is registered at a flat
            //   10 m/s). NavState.TargetSpeed is the intent's, set by NavigationIntentBridgeSystem for PathToPoint and
            //   FollowRoute; 0 means "no cap — drive the trajectory's speeds". Navigation design §3.1 (CE-2059/2060).
            if (nav.TargetSpeed > 0f)
                speed = MathF.Min(speed, nav.TargetSpeed);

            // ⭐ CE-2059 — brake on approach to the END of a one-shot trajectory, with the same envelope Direct mode uses
            //   (v_max = sqrt(2·MaxDecel·d)); it stopped dead at the end and rolled 11 m past it. A small crawl floor keeps
            //   ProgressS reaching the end. MaxDecel <= 0 is an unknown profile (CE-103): cap nothing.
            if (haveTraj && @params.MaxDecel > 0f && traj.IsLooped == 0 && traj.Waypoints.Length > 0)
            {
                var endWp2      = traj.Waypoints[traj.Waypoints.Length - 1];
                float straight  = Vector2.Distance(pos2D, new Vector2(endWp2.Position.X, endWp2.Position.Y));
                // ⭐ the larger of the two: progress that ran ahead must not brake the vehicle early.
                float remaining = MathF.Max(MathF.Max(0f, traj.TotalLength - nav.ProgressS), straight);
                float approach  = MathF.Max(StoppingSpeed(in @params, remaining, speedNow), TrajectoryEndCrawlSpeed);   // ⭐ CE-2198 — less the lag
                speed = MathF.Min(speed, approach);
            }
            return (new Vector2(pos.X, pos.Y), tangent, speed);
        }

        /// <summary>The nearest a path lookahead point may be (m) — a walker turns within it.</summary>
        public const float MinPathLookaheadMetres = 1.0f;

        /// <summary>
        /// ⭐ CE-3115 — how far ahead on its path a mover aims (m): at least <see cref="MinPathLookaheadMetres"/> and two wheelbases
        /// (a vehicle cannot close a nearer point), growing with speed by <see cref="VehicleParams.LookaheadTimeMin"/> seconds.
        /// A walker at 1.5 m/s aims 1 m ahead; a car at 15 m/s 7.5 m.
        /// </summary>
        /// <summary>⭐ CE-3029 (Navigation v2 §5.2b C7) — the most the path between a vehicle and its lookahead point may bow away from
        /// the straight chord to it (m). Measured: a lookahead longer than the curve it looks across starts the turn early and drives
        /// inside it (a rounded R 3.8 m corner cut to 0.47 m of a 1.8 m clearance); capped at 0.1 m it holds 1.65–1.81 m.</summary>
        public const float PathChordTolerance = 0.1f;

        /// <summary>⭐ CE-3029 — the cap never shortens the lookahead below this many wheelbases (nor <see cref="MinPathLookaheadMetres"/>).</summary>
        public const float ChordCapFloorWheelBases = 0.5f;

        /// <summary>
        /// ⭐⭐ CE-3029 (§5.2b C7) — shrink a vehicle's lookahead <paramref name="ld"/> (by ¾ steps, never below <paramref name="floor"/>)
        /// until the path between progress <paramref name="s"/> and <paramref name="s"/> + ld stays within <paramref name="tolerance"/>
        /// of the straight chord between them (sampled at the quarter points). A straight path keeps the full lookahead (CE-3115's
        /// two wheelbases); a curve gets one short enough to follow it.
        /// </summary>
        public static float CapLookaheadByChord(TrajectoryPoolManager pool, int id, float s, float ld, float floor, float tolerance = PathChordTolerance)
        {
            if (ld <= floor) return ld;
            var (p0, _, _) = pool.SampleTrajectory(id, s);
            var a = new Vector2(p0.X, p0.Y);
            for (int k = 0; k < 8; k++)
            {
                var (pe, _, _) = pool.SampleTrajectory(id, s + ld);
                var b = new Vector2(pe.X, pe.Y);
                float dev = 0f;
                for (int q = 1; q <= 3; q++)
                {
                    var (pm, _, _) = pool.SampleTrajectory(id, s + ld * q * 0.25f);
                    dev = MathF.Max(dev, DistanceToSegment(new Vector2(pm.X, pm.Y), a, b));
                }
                if (dev <= tolerance) return ld;
                ld *= 0.75f;
                if (ld <= floor) return floor;
            }
            return ld;
        }

        /// <summary>⭐ <c>CE-13461</c> — how far beside its path (m) a vehicle looks farther ahead for it, and how many times that distance.</summary>
        public const float OffPathM = 1f, OffPathLookahead = 2.5f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13461</c> — the farther a vehicle is beside its path, the farther ahead on it it aims: 0 within <see cref="OffPathM"/> (the chord cap rules: a corner is followed closely), else at least its full lookahead and
        /// <see cref="OffPathLookahead"/> times its distance. 📐 1643 at 333 s: 2.5 m beside its path the cap let it aim 1.5 m ahead — a point no hull can turn to: it missed it and drove a full circle about it. <paramref name="wide"/> = the offset
        /// it drives at on purpose. 0 B.
        /// </summary>
        public static float LookaheadOffPath(TrajectoryPoolManager pool, int id, float s, in VehicleParams p, float speed, Vector2 at, float wide)
        {
            var (on, along, _) = pool.SampleTrajectory(id, s);
            if (along.LengthSquared() < 1e-6f) return 0f;
            var d = Vector2.Normalize(along);
            float off = MathF.Abs(d.X * (at.Y - on.Y) - d.Y * (at.X - on.X) - wide);
            if (off <= OffPathM) return 0f;
            float far = MathF.Max(PathLookahead(in p, speed), OffPathLookahead * off);
            // ⭐ counted from the point of the path it is BESIDE: cutting inside a bend its progress falls behind, and the aim slid back towards it (📐 1633 at 385 s, out of the hospital's yard: 7 m behind, it dived at its path, over it and back: 57° one way, 58° the other)
            if (wide == 0f && pool.TryGetTrajectory(id, out var traj) && traj.IsLooped == 0)
            {
                float beside = PathProgress.NearestAhead(in traj, s, at, far, out float near);
                far = beside - s + MathF.Max(PathLookahead(in p, speed), OffPathLookahead * near);
            }
            return HullClearance.RampNear(pool, id, s, s + far) ? 0f : far;   // ⭐ CE-3947 — a ramp's mouth is met as planned
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float l2 = ab.LengthSquared();
            if (l2 < 1e-8f) return Vector2.Distance(p, a);
            float t = Math.Clamp(Vector2.Dot(p - a, ab) / l2, 0f, 1f);
            return Vector2.Distance(p, a + ab * t);
        }

        public static float PathLookahead(in VehicleParams p, float speed)
            => p.Class == VehicleClass.Pedestrian
                ? MathF.Max(HumanGait.MinPathLookahead, MathF.Abs(speed) * HumanGait.PathLookaheadSeconds)   // ⭐ CE-3145 — a person tracks his path
                : MathF.Max(MathF.Max(MinPathLookaheadMetres, 2f * p.WheelBase), MathF.Abs(speed) * p.LookaheadTimeMin);

        /// <summary>⭐ CE-2059 — the slowest a vehicle approaches a trajectory's end, so the braking envelope (which tends to
        /// 0 at the end) still lets it get there.</summary>
        private const float TrajectoryEndCrawlSpeed = 0.5f;

        /// <summary>⭐ <c>CE-2206</c> — how fast a hull drives straight on to bring a point out of its turning circle (m/s).</summary>
        internal const float TurnClearanceSpeed = 2f;

        /// <summary>
        /// ⭐⭐ <c>CE-2206</c> (docs/designs/motion-models/DESIGN_Motion_Domains.md §5c) — is <paramref name="point"/> inside either of the hull's
        /// smallest turning circles (radius WheelBase / sin MaxSteerAngle, the bicycle model's)? No forward arc reaches such a point: pure
        /// pursuit at full lock circles it for ever (📐 live ua-javelin-lock: an M1 sent 2.3 m to a cover point orbited it 60 s). Driving on
        /// straight moves the circles off it; once it is outside both, one arc of radius ≥ the smallest reaches it.
        /// </summary>
        internal static bool InsideTurningCircle(in VehicleParams p, Vector2 pos, Vector2 fwd, Vector2 point)
        {
            if (p.WheelBase <= 0f || p.MaxSteerAngle <= 0f) return false;
            float r = p.WheelBase / MathF.Sin(MathF.Min(p.MaxSteerAngle, 1.5f));
            var left = new Vector2(-fwd.Y, fwd.X) * r;
            return Vector2.DistanceSquared(point, pos + left) < r * r || Vector2.DistanceSquared(point, pos - left) < r * r;
        }

        /// <summary>
        /// ⭐ <c>CE-2198</c> — the speed that still stops <paramref name="distance"/> ahead: the braking envelope sqrt(2·MaxDecel·d), with
        /// the speed controller's LAG taken off the distance first — a proportional controller (<c>AccelGain</c>) follows a braking ramp
        /// late, so the vehicle carries ~v / gain metres more than the envelope promises. 🔴 Without it a tank sent 37 m at 20 m/s met its
        /// end point at 5.4 m/s and rolled past the 2 m arrival radius. MaxDecel ≤ 0 (an unknown profile, CE-103) caps nothing.
        /// </summary>
        internal static float StoppingSpeed(in VehicleParams p, float distance, float currentSpeed)
        {
            if (p.MaxDecel <= 0f) return float.MaxValue;
            float lag = p.AccelGain > 0f ? MathF.Abs(currentSpeed) / p.AccelGain : 0f;
            return MathF.Sqrt(2f * p.MaxDecel * MathF.Max(0f, distance - lag));
        }

        /// <summary>⭐ <c>CE-2198</c> — a ground vehicle never climbs a WALL: a step up of more than this (m), or steeper than
        /// <see cref="VehicleMaxClimbSlope"/>, is not taken (it stops there). 🔴 Inside a building's footprint the surface sampler offers
        /// only the roof (the footprint is solid), and a tank that overshot into a building was lifted onto its 15 m roof.</summary>
        public const float VehicleMaxStepM = 0.5f, VehicleMaxClimbSlope = 1.0f;

        /// <summary>⭐ CE-1958 — how fast an animal held at a wall turns on the spot (rad/s): a quarter turn in about a second.</summary>
        public const float AnimalPivotRadPerS = 1.5f;

        /// <summary>⭐ <c>CE-6014</c> — how far ahead an avoidance swerve is checked against the hull guard: this many seconds at the current
        /// speed, at least <see cref="SwerveLookaheadMinM"/>.</summary>
        public const float SwerveLookaheadSeconds = 1f, SwerveLookaheadMinM = 2f;

        /// <summary>⭐ <c>CE-2198</c> — the height above its wheels a vehicle's step is traced at (m): below a window's sill, so a wall with a
        /// window is still a wall.</summary>
        public const float HullProbeM = 0.5f;
        /// <summary>⭐ CE-3793 — the height above his feet at which a man's step near a moving building is traced a second time (his head): a frame's shell
        /// stands on its floor, above the knee-height <see cref="HullProbeM"/> line.</summary>
        public const float HeadProbeM = 1.5f;
        /// <summary>⭐ CE-3871 — the low line a man's step on the BED is traced at beside a moving building (a hull's side under its deck).</summary>
        public const float LowProbeM = 0.4f;

        /// <summary>⭐ CE-3286 — one list PER THREAD: the update runs ForEachParallel (the single shared list since CE-2198 was a latent race).</summary>
        [Fdp.Core.WorldDerived("thread-static scratch list for trace results")]
        [ThreadStatic] private static System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>? t_crossings;

        /// <summary>⭐ CE-2059 — the arrival tolerance at a trajectory's end when the move set no <c>ArrivalRadius</c>.</summary>
        private const float DefaultTrajectoryArrivalRadius = 2f;
        
        private (Vector2 pos, Vector2 heading, float speed) GetFormationTarget(EntityRepository repo, Entity entity)
        {
            if (!repo.HasComponent<FormationTarget>(entity))
            {
                var tf = repo.GetComponent<SimTransform>(entity);
                var pos2D = new Vector2(tf.Position.X, tf.Position.Y);
                var fwd3D = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                return (pos2D, new Vector2(fwd3D.X, fwd3D.Y), 0f);
            }
            
            var target = repo.GetComponent<FormationTarget>(entity);
            return (target.TargetPosition, target.TargetHeading, target.TargetSpeed);
        }
        
        /// <summary>
        /// ⭐ <c>CE-2304</c> — a neighbour more than this far above or below is on another storey (or under a deck) and is not
        /// avoided: the spatial grid is 2-D, so before this a man upstairs was pushed by the men in the room below him. 📌 Live in
        /// <c>sq-defend-house</c> (seven men posted on two storeys of one house) four of seven never reached their posts.
        /// A stair step is well inside it, so two men on one stair still give way.
        /// </summary>
        public const float AvoidanceStoreyGapM = 1.5f;

        /// <summary>⭐ <c>CE-13480</c> — a move ending within this radius puts a person ON a place (a bench seat); within <see cref="ExactPlaceStepM"/> of it he steers for it alone.</summary>
        public const float ExactPlaceRadiusM = 0.2f, ExactPlaceStepM = 1.2f;

        /// <summary>⭐ <c>CE-13376</c> — the distance (m) at which two people's bodies touch — body size (CE-13408: a crush presses to it).</summary>
        public const float ContactDistanceM = 0.4f;   // ⭐ CE-13408 — body size (was 0.5: a crush measured 3.8 p/m², real 5–7)

        /// <summary>⭐ <c>CE-13408</c> — a crowd's personal-space radius (m; two people keep twice it): 📐 protest crowds stand at 2–4 people/m² (spacing ~0.5–0.75 m).</summary>
        public const float CrowdPersonalSpaceM = 0.35f;
        /// <summary>⭐ <c>CE-13408</c> — a panicking man's: none beyond his body (twice it is <see cref="ContactDistanceM"/>) — a crush presses at 5–7 people/m².</summary>
        public const float PanicPersonalSpaceM = ContactDistanceM * 0.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-13408</c> (S6 design §5.4) — the avoidance radius a mover keeps (its personal space): the type's <see cref="VehicleParams.AvoidanceRadius"/>, except a
        /// CIVILIAN in a crowd (<see cref="Fdp.Toolkit.Civilians.CivilianMode.Protest"/> · <c>Riot</c> · <c>Dispersing</c>: <see cref="CrowdPersonalSpaceM"/>) or in flight
        /// (<c>Panic</c> · <c>Shelter</c>: <see cref="PanicPersonalSpaceM"/>), never more than the type's. Everyone else — every soldier — keeps the type's.
        /// </summary>
        public static float PersonalSpaceM(in VehicleParams @params, Fdp.Toolkit.Civilians.CivilianMode mode) => mode switch
        {
            Fdp.Toolkit.Civilians.CivilianMode.Panic or Fdp.Toolkit.Civilians.CivilianMode.Shelter => MathF.Min(@params.AvoidanceRadius, PanicPersonalSpaceM),
            Fdp.Toolkit.Civilians.CivilianMode.Protest or Fdp.Toolkit.Civilians.CivilianMode.Riot or Fdp.Toolkit.Civilians.CivilianMode.Dispersing
                => MathF.Min(@params.AvoidanceRadius, CrowdPersonalSpaceM),
            _ => @params.AvoidanceRadius,
        };

        /// <summary>
        /// ⭐⭐ <c>CE-13376</c> (S6 design §5.3) — <paramref name="at"/> pushed back by HALF its overlap with each live person within <see cref="ContactDistanceM"/> of where that person
        /// stood at the tick's start (the spatial grid). Half, because the other one does the same from his side (a symmetric, per-entity correction: he moves only himself).
        /// Dead bodies are walked over (CE-3573), a man riding is not in the street, another storey is not a neighbour. 0 B.
        /// </summary>
        private Vector2 ContactPush(Vector2 at, float z, Entity self, SpatialHashGrid grid, EntityRepository repo)
        {
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(at, ContactDistanceM, near);
            var push = Vector2.Zero;
            for (int i = 0; i < n; i++)
            {
                var (other, p) = near[i];
                if (other.IsNull || other == self) continue;
                if (!Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, other)) continue;
                if (repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) continue;
                if (_health && Fdp.Toolkit.Combat.Injury.StateOf(repo, other) == Fdp.Toolkit.Combat.InjuryState.Dead) continue;
                if (repo.HasComponent<SimTransform>(other) && MathF.Abs(repo.GetComponentRO<SimTransform>(other).Position.Z - z) > AvoidanceStoreyGapM) continue;
                var rel = at - p; float d = rel.Length();
                if (d >= ContactDistanceM) continue;
                var dir = d > 1e-4f ? rel / d : new Vector2(MathF.Cos(self.Index * 2.399963f), MathF.Sin(self.Index * 2.399963f));   // exactly on top: a fixed side per man
                push += dir * ((ContactDistanceM - d) * 0.5f);
            }
            return at + push;
        }

        /// <summary>
        /// ⭐ AQ99 C (R-2065) — no way round a man down at <paramref name="down"/>: on NEITHER side of him, across the walker's way, does
        /// the walkable mesh hold the strip a walker needs to pass him (<paramref name="clear"/> — his own hard shell — and half of it). A
        /// host without a navmesh answers false (there is always room in the open), so R-3027's walk-round stands there.
        /// </summary>
        private static bool NoWayRound(EntityRepository repo, Entity self, Vector2 down, Vector2 selfPos, float z, Vector2 preferredVel, float clear)
        {
            if (!repo.HasSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()) return false;
            var mesh = repo.GetSingletonManaged<Fdp.Toolkit.Navigation.INavmeshProvider>()!;
            uint layer = (uint)Fdp.Toolkit.Navigation.NavLayerSelection.For(repo, self, MoveMask(repo, self));   // ⭐ CE-13062 (A2)
            Vector2 way = preferredVel.LengthSquared() > 1e-6f ? preferredVel : down - selfPos;
            if (way.LengthSquared() < 1e-6f) return false;
            way = Vector2.Normalize(way);
            var side = new Vector2(-way.Y, way.X);
            for (int s = -1; s <= 1; s += 2)
                if (ManualMotion.IsOnMesh(mesh, layer, down + side * (s * clear * 0.5f), z) && ManualMotion.IsOnMesh(mesh, layer, down + side * (s * clear), z))
                    return false;
            return true;
        }

        // THREAD-SAFE: Read-only access to neighbors, writes only to local stack vars
        /// <summary>⭐ <c>CE-6014</c> — the clearance (m) beyond a hull's half-width within which a man down still counts as in its way.</summary>
        public const float ManDownHullMarginM = 0.5f;

        /// <summary>
        /// ⭐ <c>CE-6014</c> — does a man down at <paramref name="man"/> lie in the hull's way: ahead of it along <paramref name="way"/> (or beside its
        /// body) and within half its width + <see cref="ManDownHullMarginM"/> of the line it drives? No way (standing) ⇒ yes (avoid as before).
        /// </summary>
        internal static bool InHullsWay(Vector2 man, Vector2 self, Vector2 way, in VehicleParams p)
        {
            if (way.LengthSquared() < 1e-6f) return true;
            var dir = Vector2.Normalize(way);
            var to = man - self;
            float along = Vector2.Dot(to, dir);
            if (along < -p.Length * 0.5f) return false;   // behind the hull
            float side = MathF.Abs(to.X * dir.Y - to.Y * dir.X);
            return side <= p.Width * 0.5f + ManDownHullMarginM;
        }

        /// <summary>⭐ <c>CE-13461</c> — the room (m) between a hull's side and one standing beside its way at which it drives straight on: a vehicle, a living person.</summary>
        public const float StandsBesideMarginM = 0.5f, PersonBesideMarginM = 0.7f;

        /// <summary>⭐⭐ <c>CE-13461</c> — <paramref name="other"/> stands still, and the hull driving along <paramref name="way"/> passes it with <see cref="StandsBesideMarginM"/> to spare (a vehicle as it is turned; a person by his body). 0 B.</summary>
        private static bool StandsBesideTheWay(EntityRepository repo, Entity other, Vector2 at, Vector2 self, Vector2 way, in VehicleParams p)
        {
            if (way.LengthSquared() < 1e-6f) return false;
            var dir = Vector2.Normalize(way);
            if (!Stands(repo, other) && !Oncoming(repo, other, dir)) return false;
            var to = at - self;
            return MathF.Abs(to.X * dir.Y - to.Y * dir.X) >= p.Width * 0.5f + BesideReach(repo, other, at, self, way);
        }

        /// <summary>⭐ <c>CE-13461</c> — a vehicle coming the other way: on its own side, with room, it is no reason to swerve (📐 1643 at 317 s: 4 m out and back for a car 1 m clear in the opposite lane). One that cuts across needs more room by what it crosses in a second.</summary>
        private static bool Oncoming(EntityRepository repo, Entity other, Vector2 dir)
        {
            if (!repo.HasComponent<SimVelocity>(other) || Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, other)) return false;
            var v = repo.GetComponentRO<SimVelocity>(other).Linear;
            return v.X * dir.X + v.Y * dir.Y < 0f;
        }

        /// <summary>A vehicle that stands; a person who stands or WALKS (📐 the officer set off as the car came past him, and the whole push was back).</summary>
        private static bool Stands(EntityRepository repo, Entity other)
        {
            if (!repo.HasComponent<SimVelocity>(other)) return false;
            float most = Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, other) ? WalkerMps : VehicleStandingMps;
            return repo.GetComponentRO<SimVelocity>(other).Linear.LengthSquared() <= most * most;
        }

        /// <summary>⭐ <c>CE-13461</c> — a person no faster than this (m/s) is passed like one who stands; the room he takes grows by what he walks across the way in a second.</summary>
        public const float WalkerMps = 3f;

        /// <summary>⭐ <c>CE-13461</c> — how far from its centre <paramref name="other"/> and the room kept beside it reach across <paramref name="way"/> (m).</summary>
        private static float BesideReach(EntityRepository repo, Entity other, Vector2 at, Vector2 self, Vector2 way)
        {
            var dir = way.LengthSquared() < 1e-6f ? Vector2.UnitX : Vector2.Normalize(way);
            float reach = PersonHalfM + PersonBesideMarginM;
            if (repo.HasComponent<VehicleParams>(other) && repo.HasComponent<SimTransform>(other) && HullClearance.HasBody(in repo.GetComponentRO<VehicleParams>(other)))
            {
                var hull = HullOf(repo, other, at);
                reach = hull.HalfLength * MathF.Abs(hull.Fwd.X * dir.Y - hull.Fwd.Y * dir.X) + hull.HalfWidth * MathF.Abs(Vector2.Dot(hull.Fwd, dir)) + StandsBesideMarginM;
            }
            if (repo.HasComponent<SimVelocity>(other)) { var v = repo.GetComponentRO<SimVelocity>(other).Linear; float off = dir.X * (at.Y - self.Y) - dir.Y * (at.X - self.X), across = dir.X * v.Y - dir.Y * v.X; if (off * across < 0f) reach += MathF.Abs(across); }   // what it crosses TOWARD the way in a second; one who steps off it needs none
            return reach;
        }

        /// <summary>⭐ <c>CE-13461</c> — from how far (m) a vehicle moves over for a person on its line, over how much of that it does, and the most it moves (beyond it, it brakes instead).</summary>
        public const float AsideFromM = 18f, AsideOverM = 9f, AsideMostM = 3.5f;
        /// <summary>⭐ <c>CE-13461</c> — a person moving across the way faster than this (m/s) is crossing it.</summary>
        public const float CrossingMps = 0.5f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13461</c> — how far to the LEFT of its path (m; negative = right) a vehicle drives to pass the people standing or walking on its line: one side for all of them, chosen once by where the first stands from the PATH (not from
        /// its own heading, which swings as it passes), coming in over <see cref="AsideOverM"/> and going out behind him. 📐 <c>lc-showcase-armed-response</c>, 68 s: the avoidance decided afresh each tick and the wheel went from lock to lock four times.
        /// 0 = nobody, a bend, or no room (a standing vehicle or a wall there): the brake and the avoidance do as before. 0 B.
        /// </summary>
        private float AsideOfPeople(EntityRepository repo, Entity self, in NavState nav, in VehicleParams p, Vector2 pos, float z, Vector2 dir, SpatialHashGrid grid)
        {
            if (dir.LengthSquared() < 1e-6f || RamOrder.On(repo, self, out _)) return 0f;
            dir = Vector2.Normalize(dir);
            var (on, _, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, nav.ProgressS);
            var (_, later, _) = _trajectoryPool.SampleTrajectory(nav.TrajectoryId, nav.ProgressS + AsideOverM);
            if (Vector2.Dot(later, dir) < 0.95f * later.Length()) return 0f;
            var line = new Vector2(on.X, on.Y);
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[48];
            int n = grid.QueryNeighbors(pos, AsideFromM, near);
            Span<(float left, float clear)> people = stackalloc (float, float)[n];
            int count = 0; float first = float.MaxValue, firstLeft = 0f, firstClear = 0f, back = -0.5f * p.Length - 3f;
            for (int i = 0; i < n; i++)
            {
                var (e, at) = near[i];
                if (e.IsNull || e == self || !Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, e) || !Stands(repo, e)) continue;
                if (repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(e) || Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, e, self)) continue;
                if (repo.HasComponent<SimTransform>(e) && MathF.Abs(repo.GetComponentRO<SimTransform>(e).Position.Z - z) > AvoidanceStoreyGapM) continue;
                float along = Vector2.Dot(at - pos, dir);
                if (along < back || along > AsideFromM) continue;
                var v = repo.GetComponentRO<SimVelocity>(e).Linear;
                bool crosses = MathF.Abs(v.X * dir.Y - v.Y * dir.X) > CrossingMps;
                if (crosses && along > 0.5f * p.Length) continue;   // one who CROSSES before it is waited for, never slipped round (CE-18127); one beside it is still passed
                var off = at - line;
                float left = dir.X * off.Y - dir.Y * off.X, clear = p.Width * 0.5f + (crosses ? PersonHalfM + PersonBesideMarginM + 0.5f : BesideReach(repo, e, at, line, dir));
                if (_health && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, e) && MathF.Abs(left) > p.Width * 0.5f + ManDownHullMarginM) continue;   // CE-6014 — one who lies clear of its hull needs no more room
                people[count++] = (left, clear);
                if (MathF.Abs(left) < clear && along < first) { first = along; firstLeft = left; firstClear = clear; }
            }
            if (first == float.MaxValue) return 0f;
            float side = firstLeft > 0.2f ? -1f : 1f, aside = firstLeft + side * firstClear;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < count; i++)
                    if (MathF.Abs(people[i].left - aside) < people[i].clear - 0.01f) aside = people[i].left + side * people[i].clear;
            if (MathF.Abs(aside) > AsideMostM) return 0f;
            var there = new Vector2(-dir.Y, dir.X) * aside;
            for (int i = 0; i < n; i++)   // no standing vehicle beside him
            {
                var (e, at) = near[i];
                if (e.IsNull || e == self || Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, e) || !Stands(repo, e)) continue;
                float along = Vector2.Dot(at - pos, dir);
                if (along < 0f || along > AsideFromM) continue;
                var off = at - line - there;
                if (MathF.Abs(off.X * dir.Y - off.Y * dir.X) < p.Width * 0.5f + BesideReach(repo, e, at, line, dir) - StandsBesideMarginM + 0.2f) return 0f;
            }
            float share = first >= 0f ? Math.Clamp((AsideFromM - first) / AsideOverM, 0f, 1f) : Math.Clamp((first - back) / 3f, 0f, 1f);
            if (_terrain != null && !HullClearance.LaneClear(_terrain, pos, line + there + dir * (Vector2.Dot(pos - line, dir) + MathF.Max(first, 0f) + 0.5f * p.Length), z, in p)) return 0f;
            return aside * share;
        }

        /// <summary>⭐ <c>CE-13461</c> — from this speed (m/s) a swing is kept within need; creeping among PEOPLE it gives them all the room it can, beside parked vehicles never (📐 CE-13485: a car turning into its bay was pushed off it by the one in the next) (📐 CE-13434's boxed-in ambulance: at 1 m/s its flank brushed an onlooker).</summary>
        public const float SteadyFromMps = 2.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-13461</c> — a vehicle going round what STANDS in its way turns no farther off it than clears that: to the side the avoidance chose, by the angle that brings its flank past by the time its nose is there. 📐 <c>lc-showcase-armed-response</c>,
        /// 68 s: an officer had stepped 0.8 m into its lane; 1.5 m to the side would do, the push of the avoidance (made for movers) swung the car 39° and 3.5 m out, then back. 0 B.
        /// </summary>
        private static Vector2 NoWiderThanNeeded(Vector2 answer, Vector2 wanted, Vector2 self, in VehicleParams p, ReadOnlySpan<(Vector2 at, float reach)> standing)
        {
            float speed = answer.Length();
            if (speed < 0.1f || wanted.LengthSquared() < 1e-4f) return answer;
            if (speed > wanted.Length()) { answer *= wanted.Length() / speed; speed = wanted.Length(); }   // never faster for it (📐 10.5 m/s past an officer, 10 asked)
            var dir = Vector2.Normalize(wanted);
            float turn = VectorMath.SignedAngle(dir, answer / speed), side = turn >= 0f ? 1f : -1f, need = 0f;
            foreach (var (at, reach) in standing)
            {
                var to = at - self;
                float along = Vector2.Dot(to, dir), left = dir.X * to.Y - dir.Y * to.X;
                if (along < -p.Length * 0.5f) continue;
                float shift = p.Width * 0.5f + reach + side * left;   // how far to that side its line must move
                if (shift > 0f) need = MathF.Max(need, MathF.Atan2(shift, MathF.Max(0.75f * p.Length, along - p.Length * 0.25f)));
            }
            if (MathF.Abs(turn) <= need) return answer;
            float c = MathF.Cos(need), s = side * MathF.Sin(need);
            return new Vector2(dir.X * c - dir.Y * s, dir.X * s + dir.Y * c) * speed;
        }

        /// <summary>⭐ <c>CE-3457</c> — the gap (m) a yielding vehicle keeps between its nose and an animal in its way.</summary>
        /// <summary>⭐⭐ <c>CE-18117</c> (R-4465, coordinator steer `2026-12-30`: ship owns it) — room left before a vehicle STANDING on the line (m, nose
        /// to its centre), how far beside the lane one still blocks it, and the speed below which a vehicle counts as STANDING (m/s).
        /// 📌 One defect in three places: the 2nd police car into the 1st (`ir-incident-medics` ~97 s), the ambulance into the standing police car
        /// (`ir-dispatch`), three police cars and an ambulance at 10 m/s (`lc-showcase-square`).
        /// ⚠ STANDING only — a queue of MOVING traffic stays SUMO's, exactly as <c>CE-13364</c> says of wrecks.</summary>
        public const float VehicleYieldGapM = 4f, VehicleYieldSideM = 1.4f, VehicleStandingMps = 0.6f;

        public const float AnimalYieldGapM = 3f;
        /// <summary>⭐ <c>CE-3457</c> — an animal counts as IN the hull's way within its half-width plus this (m): a cow's half-width and a driver's margin.</summary>
        public const float AnimalYieldSideM = 1.2f;

        /// <summary>
        /// ⭐ <c>CE-3457</c> — the speed at which this vehicle can still stop <see cref="AnimalYieldGapM"/> short of the nearest ANIMAL ahead in its lane
        /// (<paramref name="travel"/>, unit): √(2 · its braking · the gap) — <paramref name="cap"/> when no animal is in its way. Looks as far as it needs to
        /// stop from <paramref name="cap"/> (≤ 40 m). The neighbours come from the spatial grid (tick-start positions); an animal is a body carrying
        /// <c>AnimalState</c> (a presence read). 0 B: a stack span.
        /// </summary>
        internal static float AnimalYieldSpeed(EntityRepository repo, Entity self, Vector2 pos, Vector2 travel, float cap, SpatialHashGrid grid, in VehicleParams p,
                                                bool passing, out bool forAnimal)
        {
            forAnimal = false;
            // half the hull's braking: the speed controller follows the cap with a lag, and a planned stop at full braking overran the gap
            //   (📌 the rail: a car planned at 4 m/s² stood with its nose ON the cow)
            float decel = 0.5f * (p.MaxDecel > 0.1f ? p.MaxDecel : 4f);
            float reach = MathF.Min(40f, p.Length * 0.5f + AnimalYieldGapM + cap * cap / (2f * decel) + 2f);
            bool civil = repo.IsComponentTypeRegistered<EntityInfo>() && repo.HasComponent<EntityInfo>(self) && repo.GetComponentRO<EntityInfo>(self).ForceId == ForceId.Neutral;
            // ⭐ CE-18128 — a driver waits for those who pass, but not for ever: 📐 a police car stood 25 s at a street corner for a stream of people and cars, and the two men it came for bled out
            float waited = repo.IsComponentTypeRegistered<FrustrationTicks>() && repo.HasComponent<FrustrationTicks>(self) ? (float)repo.GetComponentRO<FrustrationTicks>(self).YieldingSeconds : 0f;
            bool patienceOver = civil && waited >= PatienceSeconds;
            if (civil && repo.HasComponent<VehicleState>(self) && MathF.Abs(repo.GetComponentRO<VehicleState>(self).Speed) < PullOutBelowMps) reach = MathF.Max(reach, PullOutLookM);   // ⭐ CE-18128 — who comes past?
            bool stands = civil && repo.HasComponent<VehicleState>(self) && MathF.Abs(repo.GetComponentRO<VehicleState>(self).Speed) < VehicleStandingMps;
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(pos, reach, near);
            float best = cap;
            for (int i = 0; i < n; i++)
            {
                var (other, at) = near[i];
                if (other.IsNull || other == self) continue;
                // ⭐⭐ CE-18137 — it stands and somebody stands at it, within its outline: it does not set off before he has stepped clear (no patience: nobody stays there)
                //   ⭐ CE-13434 — but one who stays BESIDE it for AtItPatienceSeconds is no longer waited for: driving straight on it does not touch him
                if (stands && SomeoneAtIt(repo, other, at, pos, travel, in p)
                    && !(waited >= AtItPatienceSeconds && MathF.Abs((at - pos).X * travel.Y - (at - pos).Y * travel.X) > 0.5f * p.Width)) { best = 0f; forAnimal = false; continue; }
                // ⭐⭐ CE-13438 — on its way round a parked one the avoidance is off, so nothing steers it round a man who STANDS there: it stops short of him
                //   ⭐ CE-13434 — judged by the bodies as they are, at a crawl beside him, as a parked car is (FreeAhead): the way it rehearsed misses him. 📐 tut-119: a hurt man lay 2.3 m before its nose, its way out turned off
                //   before him, and the 3 m it keeps when it drives straight held it there for good
                if (passing && StandsInTheWay(repo, self, other, at, pos, travel, in p, out _))
                {
                    float free2 = Vector2.Dot(at - pos, travel) - 0.5f * p.Length - PersonHalfM;
                    float may2 = free2 < NoseGapM - PersonHalfM ? 0f : MathF.Max(PassingCrawlMps, MathF.Sqrt(2f * decel * MathF.Max(0f, free2 - AnimalYieldGapM)));
                    if (may2 < best) { best = may2; forAnimal = false; }
                    continue;
                }
                if (civil && PersonCrossing(repo, other, at, pos, travel, in p, out float toHim))
                {
                    float mayPass = toHim < 0.5f ? 0f : MathF.Sqrt(2f * decel * toHim);
                    if (patienceOver && toHim > 0f) mayPass = MathF.Max(mayPass, EdgeOnMps);   // it edges on: people let it through
                    if (mayPass < best) { best = mayPass; forAnimal = false; }
                    continue;
                }
                // ⭐⭐⭐ CE-13454 — and for one who STANDS (or lies) in its path: it slows as it comes, which gives the avoidance the time to take it round him; no room: it stands short of him, and after PatienceSeconds edges on,
                //   never nearer than NoseGapM. ⛔ Was: steered round only. 📐 The rail, an 8 m street: at 10 m/s it ran over him
                if (civil && StandsInTheWay(repo, self, other, at, pos, travel, in p, out float toHim2))
                {
                    float nose = toHim2 <= 0f ? Vector2.Dot(at - pos, travel) - 0.5f * p.Length : float.MaxValue;
                    float slow = toHim2 > 0.25f ? MathF.Max(PassingCrawlMps, MathF.Sqrt(2f * decel * toHim2)) : patienceOver && nose > NoseGapM ? EdgeOnMps : 0f;
                    if (slow < best) { best = slow; forAnimal = false; }
                    continue;
                }
                // ⭐⭐⭐ CE-18117 — THE SAME YIELD, for a VEHICLE STANDING on his line. ⭐ It rides in THIS scan — one `QueryNeighbors`, no second pass —
                //   and reuses CE-3457's envelope: an obstacle ahead is an obstacle ahead, animal or hull. ⇒ no new braking model.
                // ⭐ EVERY vehicle, not only the emergency ones: this is the MUSCLE, so no host or behaviour can lack it.
                bool animal = Fdp.Toolkit.Animals.Animals.IsAnimal(repo, other);
                bool stopped = !animal && IsStandingVehicle(repo, other);
                if (!animal && LeavesItRoom(repo, self, other, at, pos, travel, in p)) { best = 0f; forAnimal = false; continue; }   // ⭐ CE-13434
                if (!animal && !stopped)
                {
                    float follow = FollowSpeed(repo, other, at, pos, travel, decel, in p);
                    if (follow < best) { best = follow; forAnimal = false; }
                    float meet = MeetSpeed(repo, other, at, pos, travel, decel, in p);   // ⭐ CE-13434
                    if (meet < best) { best = meet; forAnimal = false; }
                    float hold = patienceOver ? EdgeOnMps : 0f;
                    if (best > hold && civil && PassesFirst(repo, self, other, at, pos, travel, in p)) { best = hold; forAnimal = false; }
                    continue;
                }
                var to = at - pos;
                float along = Vector2.Dot(to, travel);
                if (along <= 0f) continue;                                                       // behind the nose's line
                float side = animal ? AnimalYieldSideM : ReachesAside(repo, other, at, travel);
                // ⭐ CE-18117 — the room counts the OTHER hull's half-length too. 🔒 Tutorial measured a TOUCH as it stopped (`ir-dispatch`: the ambulance
                //   320 → 317.7 hp, the police car 300 → 295.8) because the gap was measured to the other's CENTRE ⇒ a long vehicle ahead left none.
                float room = animal ? AnimalYieldGapM
                                    : VehicleYieldGapM + (repo.IsComponentTypeRegistered<VehicleParams>() && repo.HasComponent<VehicleParams>(other)
                                        ? repo.GetComponentRO<VehicleParams>(other).Length * 0.5f : 0f);
                if (MathF.Abs(to.X * travel.Y - to.Y * travel.X) > p.Width * 0.5f + side) continue;   // beside the lane
                float gap = along - p.Length * 0.5f - room;
                float may = gap < 0.5f ? 0f : MathF.Sqrt(2f * decel * gap);   // inside the gap: stand
                // ⭐ CE-13369 — on its way round: judged by the two hulls as they are, not by the lane's margin, and at a crawl while it is still turning out
                if (stopped && passing && HasHull(repo, other)) may = FreeAhead(repo, other, at, pos, travel, in p) is var free && free > 0f ? MathF.Max(PassingCrawlMps, MathF.Sqrt(2f * decel * MathF.Max(0f, free - 0.5f))) : 0f;
                if (may < best) { best = may; forAnimal = animal; }
            }
            return best;
        }

        /// <summary>⭐ <c>CE-18128</c> — the room kept to a vehicle DRIVING ahead (m, bumper to bumper), and how far beside the line of its own hull one still counts as ahead (m).</summary>
        public const float FollowGapM = 2f, FollowSideM = 0.2f;

        /// <summary>
        /// ⭐⭐ <c>CE-18128</c> — how fast this vehicle may drive behind <paramref name="other"/>, a vehicle DRIVING ahead of it the same way: fast enough to slow to the other's speed in the gap,
        /// √(v² + 2·braking·gap). <see cref="float.MaxValue"/> = it is not ahead, or comes the other way. 📐 The brake of CE-18117 saw standing vehicles only: called in together, the second ambulance
        /// drove into the first (<c>ir-dispatch</c>, 108 s: 320 hp to 268). 0 B.
        /// </summary>
        private static float FollowSpeed(EntityRepository repo, Entity other, Vector2 at, Vector2 pos, Vector2 travel, float decel, in VehicleParams p)
        {
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || !HasHull(repo, other)
                || !repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(other)) return float.MaxValue;
            var to = at - pos;
            float along = Vector2.Dot(to, travel);
            if (along <= 0f) return float.MaxValue;
            ref readonly var o = ref repo.GetComponentRO<VehicleParams>(other);
            if (MathF.Abs(to.X * travel.Y - to.Y * travel.X) > 0.5f * (p.Width + o.Width) + FollowSideM) return float.MaxValue;
            var v3 = repo.GetComponentRO<SimVelocity>(other).Linear;
            float lead = v3.X * travel.X + v3.Y * travel.Y;
            if (lead < 0.7f * MathF.Sqrt(v3.X * v3.X + v3.Y * v3.Y)) return float.MaxValue;   // across, or the other way: not a vehicle to follow
            float gap = along - 0.5f * (p.Length + o.Length) - FollowGapM;
            return gap <= 0f ? 0.8f * lead : MathF.Sqrt(lead * lead + 2f * decel * gap);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> — how fast this vehicle may drive toward <paramref name="other"/>, a DRIVING vehicle whose body is in its lane ahead: each stops within its half of the room between them, so they stand
        /// apart (and one then goes round, <see cref="MutualBlock"/>). One that stands does not set off while another is still right before its nose. <see cref="float.MaxValue"/> = not in its way, or going its way.
        /// 📌 The user, watching lc-showcase-square: the emergency vehicles "crash into each other and never get free": nothing braked for one that comes the other way. 0 B.
        /// </summary>
        private static float MeetSpeed(EntityRepository repo, Entity other, Vector2 at, Vector2 pos, Vector2 travel, float decel, in VehicleParams p)
        {
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || !HasHull(repo, other) || !repo.HasComponent<SimTransform>(other)
                || !repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(other)) return float.MaxValue;
            var to = at - pos;
            float along = Vector2.Dot(to, travel);
            if (along <= 0f) return float.MaxValue;
            var v3 = repo.GetComponentRO<SimVelocity>(other).Linear;
            float v = MathF.Sqrt(v3.X * v3.X + v3.Y * v3.Y), lead = v3.X * travel.X + v3.Y * travel.Y;
            if (lead >= 0.7f * v) return float.MaxValue;   // it goes the same way: FollowSpeed's
            var hull = HullOf(repo, other, at);
            float across = MathF.Abs(hull.Fwd.X * travel.Y - hull.Fwd.Y * travel.X), with = MathF.Abs(Vector2.Dot(hull.Fwd, travel));
            // two that would only brush each other are the avoidance's: each bends a little (CE-18128's rail: one coming the other way 14 cm into the lane slows nobody)
            if (MathF.Abs(to.X * travel.Y - to.Y * travel.X) > 0.5f * p.Width + hull.HalfLength * across + hull.HalfWidth * with - BrushM) return float.MaxValue;
            float gap = along - 0.5f * p.Length - (hull.HalfLength * with + hull.HalfWidth * across) - VehicleYieldGapM;
            bool oncoming = lead <= -0.7f * v;
            if (!oncoming && gap > 0f) return float.MaxValue;   // it crosses farther on: it is gone by then
            if (oncoming) gap -= VehicleYieldGapM;   // both roll on a little as they brake
            return gap <= 0f ? 0f : MathF.Sqrt(2f * decel * 0.5f * gap);
        }

        /// <summary>⭐ <c>CE-13434</c> — the room (in its own lengths) one of two nose to nose leaves the other to back out and swing round in: as far as a try backs, and the gap (centre to centre).</summary>
        public const float MeetRoomLengths = 4f;

        /// <summary>⭐ <c>CE-13434</c> — two vehicles that overlap by less than this (m) as they meet steer clear of each other without stopping.</summary>
        public const float BrushM = 0.3f;

        /// <summary>⭐ <c>CE-13434</c> — a civilian vehicle waits this long (s) for people standing in its way, then goes round them as round a parked car, backing out first if it must; and this long for one who stands at its side.</summary>
        public const float RoundPeopleSeconds = 6f, AtItPatienceSeconds = 10f;
        private const float PeopleAboutM = 15f, PersonHalfM = 0.3f;

        /// <summary>⭐ <c>CE-13434</c> — a civilian vehicle has waited this long (s) for those about it before they step aside; how far before its nose and beside it they do (m), and how fast (m/s).</summary>
        public const float StepAsideAfterSeconds = 3f, StepAsideAheadM = 5f, StepAsideBesideM = 1.6f, StepAsideMps = 1.2f;
        /// <summary>⭐⭐ <c>CE-13461</c> — for a vehicle with its BEACON lit they do at once, as it comes, this far (m) before its nose. 📐 tut-119: two onlookers stood in the one free lane beside the wrecks; the ambulance braked, stood,
        /// and had taken that for its stand, 18 m short, before they moved: the medic could not get the man aboard.</summary>
        public const float StepAsideForBeaconM = 14f;

        /// <summary>
        /// ⭐⭐ <c>CE-13434</c> — onlookers make way: this civilian stands on his feet, his hands free (he treats nobody, he is not on the phone), within the way of a civilian vehicle that has waited
        /// <see cref="StepAsideAfterSeconds"/>; he steps straight away from its line. 📌 drone's T119 note: two onlookers and a driver stood about the loaded ambulance and it never left. Reads the list built before the parallel
        /// phase. 0 B.
        /// </summary>
        private bool StepsAside(EntityRepository repo, Entity self, Vector2 pos, float z, in VehicleParams p, out Vector2 velocity)
        {
            velocity = default;
            if (p.Class != VehicleClass.Pedestrian || !_civilians || !repo.HasComponent<Fdp.Toolkit.Civilians.CivilianState>(self)
                || Fdp.Toolkit.Combat.Gestures.Of(repo, self) is Fdp.Toolkit.Combat.GestureKind.Treating or Fdp.Toolkit.Combat.GestureKind.PhoneCall or Fdp.Toolkit.Combat.GestureKind.HandsUp) return false;
            for (int i = 0; i < _waiting.Count; i++)
            {
                var (hull, at, ahead) = _waiting[i];
                if (MathF.Abs(at - z) > AvoidanceStoreyGapM) continue;
                var to = pos - hull.At;
                float along = Vector2.Dot(to, hull.Fwd), side = hull.Fwd.X * to.Y - hull.Fwd.Y * to.X;
                if (along < -hull.HalfLength - 1f || along > hull.HalfLength + ahead || MathF.Abs(side) > hull.HalfWidth + StepAsideBesideM) continue;
                velocity = new Vector2(-hull.Fwd.Y, hull.Fwd.X) * (side >= 0f ? StepAsideMps : -StepAsideMps);
                return true;
            }
            return false;
        }

        /// <summary>A living person, no enemy, on foot and standing.</summary>
        private static bool StandsOnFoot(EntityRepository repo, Entity self, Entity other)
        {
            if (!repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(other)
                && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(other).Current <= 0f) return false;
            return !Foes(repo, self, other);
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — the nearest person standing in this vehicle's path (<see cref="StandsInTheWay"/>); <paramref name="past"/> = how far on the hull is past him, tail and all (m). 📌 drone's T119 note: with
        /// onlookers about it and a house beside it, the way out was backwards first, and the loaded ambulance never tried it. 0 B.</summary>
        private static bool PersonAhead(EntityRepository repo, Entity self, Vector2 pos, Vector2 travel, SpatialHashGrid grid, in VehicleParams p, out float past)
        {
            past = 0f;
            float first = float.MaxValue;
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(pos, p.Length * 0.5f + VehicleYieldGapM + 4f, near);
            for (int i = 0; i < n; i++)
            {
                var (other, at) = near[i];
                if (other.IsNull || other == self || !StandsInTheWay(repo, self, other, at, pos, travel, in p, out _)) continue;
                first = MathF.Min(first, Vector2.Dot(at - pos, travel));
            }
            if (first == float.MaxValue) return false;
            past = first + 0.5f * p.Length + PersonHalfM + 2f * ParkedMarginM;
            return true;
        }

        /// <summary>⭐ <c>CE-13434</c> — the one of two that waits goes round after all when the other has not managed it for this long (s).</summary>
        public const float MutualPatienceSeconds = 20f;

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> — this vehicle stands nose to nose with <paramref name="other"/>, which has to get round it (<see cref="MutualBlock"/>): it keeps its place while the other backs out and swings round, for
        /// <see cref="MutualPatienceSeconds"/> at most. 📐 The rail in a 10 m street: creeping after it, it took the room the other needed. 0 B.
        /// </summary>
        private static bool LeavesItRoom(EntityRepository repo, Entity self, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p)
        {
            if (self.Index > other.Index || !repo.HasComponent<VehicleState>(self) || MathF.Abs(repo.GetComponentRO<VehicleState>(self).Speed) >= PullOutBelowMps) return false;
            if (!repo.IsComponentTypeRegistered<FrustrationTicks>() || !repo.HasComponent<FrustrationTicks>(self) || repo.GetComponentRO<FrustrationTicks>(self).YieldingToAnimal == 0
                || (float)repo.GetComponentRO<FrustrationTicks>(self).YieldingSeconds >= MutualPatienceSeconds) return false;
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || !HasHull(repo, other) || !repo.HasComponent<SimTransform>(other)) return false;
            var hull = HullOf(repo, other, at);
            if (Vector2.Dot(hull.Fwd, travel) > -0.7f) return false;
            var to = at - pos;
            float along = Vector2.Dot(to, travel);
            return along > 0f && along < MeetRoomLengths * p.Length && MathF.Abs(to.X * travel.Y - to.Y * travel.X) <= 0.5f * p.Width + ReachesAside(repo, other, at, travel) && !IsParked(repo, other);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-13434</c> — <paramref name="other"/> stands on its own drive, but it stands for THIS vehicle: each is before the other's nose, so neither would ever drive on. One of them (the one created later; a rule
        /// both see alike) treats the other as parked and goes round it; the other waits, and tries itself after <see cref="MutualPatienceSeconds"/>. In a queue the one behind is not before the other's nose: it waits its
        /// turn as ever. 0 B.
        /// </summary>
        private static bool MutualBlock(EntityRepository repo, Entity self, Entity other, Vector2 pos, in VehicleParams p)
        {
            if (!repo.HasComponent<SimTransform>(other) || !repo.HasComponent<SimTransform>(self)) return false;
            var t = repo.GetComponentRO<SimTransform>(other);
            var o = HullOf(repo, other, new Vector2(t.Position.X, t.Position.Y));
            var me = FacingOf(repo.GetComponentRO<SimTransform>(self).Rotation);
            var to = pos - o.At;
            float along = Vector2.Dot(to, o.Fwd);
            float across = MathF.Abs(me.X * o.Fwd.Y - me.Y * o.Fwd.X), with = MathF.Abs(Vector2.Dot(me, o.Fwd));
            if (along <= 0f || along - o.HalfLength - 0.5f * (p.Length * with + p.Width * across) > 2f * VehicleYieldGapM) return false;
            if (MathF.Abs(to.X * o.Fwd.Y - to.Y * o.Fwd.X) > o.HalfWidth + MathF.Max(VehicleYieldSideM, 0.5f * (p.Length * across + p.Width * with) + FollowSideM)) return false;
            return self.Index > other.Index
                || repo.IsComponentTypeRegistered<FrustrationTicks>() && repo.HasComponent<FrustrationTicks>(self) && (float)repo.GetComponentRO<FrustrationTicks>(self).YieldingSeconds >= MutualPatienceSeconds;
        }

        /// <summary>⭐ <c>CE-18128</c> — a vehicle slower than this (m/s) is pulling out; the speed it is read to pull out at (m/s); how far ahead both are read (s); the other counts from this speed on (m/s).</summary>
        public const float PullOutBelowMps = 1f, PullOutMps = 3f, PassSeconds = 2.5f, PassingFromMps = 2f, PullOutLookM = 30f;

        /// <summary>
        /// ⭐⭐ <c>CE-18128</c> — this civilian vehicle is about to pull out and <paramref name="other"/>, driving, would meet it within <see cref="PassSeconds"/>: the other passes first.
        /// ⛔ Only one that stands gives way, so two that drive never wait for each other. 📐 <c>ir-dispatch</c>, 102 s: the ambulance waiting at the scene's edge pulled out in front of the one
        /// coming past it. 0 B.
        /// </summary>
        private static bool PassesFirst(EntityRepository repo, Entity self, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p)
        {
            if (!repo.HasComponent<VehicleState>(self) || MathF.Abs(repo.GetComponentRO<VehicleState>(self).Speed) >= PullOutBelowMps) return false;
            if (!repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(other) || !HasHull(repo, other) || !repo.HasComponent<SimTransform>(other)) return false;
            var v3 = repo.GetComponentRO<SimVelocity>(other).Linear;
            var v = new Vector2(v3.X, v3.Y);
            if (v.LengthSquared() < PassingFromMps * PassingFromMps) return false;
            var hull = HullOf(repo, other, at);
            for (float t = 0.25f; t <= PassSeconds; t += 0.25f)
                if ((hull with { At = at + v * t }).Overlaps(pos + travel * (PullOutMps * t), travel, p.Length + 1f, p.Width + 1f)) return true;
            return false;
        }

        /// <summary>⭐ <c>CE-18128</c> — how long (s) a civilian vehicle gives way to a stream before it edges on.</summary>
        public const float PatienceSeconds = 4f;

        /// <summary>⭐ <c>CE-18128</c> — how fast it edges on then (m/s): under <see cref="VehicleStandingMps"/>, so the ones that drive read it as standing in their way and brake.</summary>
        public const float EdgeOnMps = 0.5f;

        /// <summary>⭐ <c>CE-18127</c> — how far beside its hull a man on foot is still in a vehicle's way (m), how far ahead it reads his step (s), and the room it stops short of him (m).</summary>
        public const float CrossingSideM = 0.5f, CrossingAheadSeconds = 1.5f, CrossingGapM = 1.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-18127</c> — a man WALKS into the lane of a civilian vehicle (the traffic, the emergency services; ⛔ never a combat vehicle's rule): in it now, or in it within
        /// <see cref="CrossingAheadSeconds"/> at his step. <paramref name="gap"/> = how far it may drive before it must stand. One who STANDS is steered round, as before.
        /// 📐 <c>lc-showcase-square</c>, 284 s: an ambulance on its own way ran over a paramedic crossing the street. 0 B.
        /// </summary>
        private static bool PersonCrossing(EntityRepository repo, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p, out float gap)
        {
            gap = float.MaxValue;
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian
                || !repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(other)) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) return false;
            var to = at - pos;
            float along = Vector2.Dot(to, travel);
            if (along <= 0f) return false;
            var v3 = repo.GetComponentRO<SimVelocity>(other).Linear;
            if (v3.X * v3.X + v3.Y * v3.Y < 0.09f) return false;                                // he stands
            float side = to.X * travel.Y - to.Y * travel.X, step = v3.X * travel.Y - v3.Y * travel.X;
            float reach = 0.5f * p.Width + CrossingSideM, beside = MathF.Abs(side);
            float closing = side * step < 0f ? MathF.Abs(step) * CrossingAheadSeconds : 0f;     // toward the lane
            if (beside > reach && beside - closing > reach) return false;
            gap = MathF.Max(0f, along - 0.5f * p.Length - CrossingGapM);
            return true;
        }

        /// <summary>⭐ <c>CE-13454</c> — a vehicle edging toward somebody who will not move stops with this much room before its nose (m).</summary>
        public const float NoseGapM = 0.8f;

        /// <summary>⭐⭐ <c>CE-13438</c> — a living person on foot, no enemy, stands before this hull within its width; <paramref name="gap"/> = how far it may drive before it must stand (m). 0 B.</summary>
        private static bool StandsInTheWay(EntityRepository repo, Entity self, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p, out float gap)
        {
            gap = float.MaxValue;
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(other)
                && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(other).Current <= 0f) return false;
            if (Foes(repo, self, other)) return false;
            var to = at - pos;
            float along = Vector2.Dot(to, travel);
            // ⭐ before its NOSE: one beside its front corner is passed (its turns have their own rule, CE-18137). 📐 tut-119: an onlooker 1.4 m beside the line, level with the cab, held the loaded ambulance for good
            if (along <= 0f || MathF.Abs(to.X * travel.Y - to.Y * travel.X) > 0.5f * p.Width + (along > 0.5f * p.Length - AtItM ? SwingClearM : 0.5f * AtItM + 0.05f)) return false;
            gap = MathF.Max(0f, along - 0.5f * p.Length - AnimalYieldGapM);   // it rolls on about 1.5 m as it brakes
            return true;
        }

        /// <summary>⭐ <c>CE-18137</c> — how far (m) outside a standing vehicle's outline somebody still stands AT it.</summary>
        private const float AtItM = 0.2f;

        /// <summary>
        /// ⭐⭐ <c>CE-18137</c> — <paramref name="other"/> is a person on his feet, not aboard, within this vehicle's outline (at its doors). 📐 lc-showcase-square, 317 s: a paramedic laid a hurt man in
        /// through the rear doors, the ambulance had its casualty and drove off that instant, over him. ⛔ A man DOWN there does not hold it: nobody would ever step clear. 0 B.
        /// </summary>
        private static bool SomeoneAtIt(EntityRepository repo, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p)
        {
            var to = at - pos;
            if (MathF.Abs(Vector2.Dot(to, travel)) > 0.5f * p.Length + AtItM || MathF.Abs(to.X * travel.Y - to.Y * travel.X) > 0.5f * p.Width + AtItM) return false;
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(other) || repo.GetComponentRO<VehicleParams>(other).Class != VehicleClass.Pedestrian) return false;
            if (repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(other)) return false;
            return !repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() || !Fdp.Toolkit.Combat.Injury.IsIncapacitated(repo, other);
        }

        /// <summary>⭐⭐ <c>CE-18117</c> — <paramref name="e"/> is a VEHICLE and it is STANDING (under <see cref="VehicleStandingMps"/>). ⛔ Not a person,
        /// not an animal: it carries <c>VehicleParams</c>. ⚠ A vehicle with no <c>SimVelocity</c> is standing by definition. 0 B, no LINQ: the hot path.</summary>
        internal static bool IsStandingVehicle(EntityRepository repo, Entity e)
        {
            if (!repo.IsComponentTypeRegistered<VehicleParams>() || !repo.HasComponent<VehicleParams>(e)) return false;
            // ⛔⛔ CE-18117 — IT MUST BE A HULL. 🔒 Found by TUTORIAL (NOTE_Tutorial_To_Ship_Your_Brake_Stops_For_Standing_Men): a PERSON carries
            //   `VehicleParams` too (`Class = Pedestrian`), and so does an animal (`Quadruped`) ⇒ my first version braked for any MAN STANDING near the
            //   line instead of steering past him, and reddened `CE6014_AvoidanceNeverSteersAHullIntoAWall_TheTankKeepsItsPath` (the tank held at x=19.5).
            // ⭐ `HullClearance.HasHull` is the existing test and leaves out both classes — ⛔ a man is for the avoidance, never for this brake.
            if (!HasHull(repo, e)) return false;
            if (!repo.IsComponentTypeRegistered<SimVelocity>() || !repo.HasComponent<SimVelocity>(e)) return true;
            return repo.GetComponentRO<SimVelocity>(e).Linear.Length() < VehicleStandingMps;
        }

        /// <summary>⭐ <c>CE-13369</c> — how many standing vehicles about are looked at, how far (m), the crawl of a hull turning out round one (m/s), and the most it does beside one.</summary>
        private const int MaxParked = 16;

        /// <summary>⭐ <c>CE-13369</c> — a hull steering more than this (rad) below this speed (m/s) swings its tail out: guarded against the vehicles standing beside it.</summary>
        private const float TailSwingSteerRad = 0.08f, TailSwingMaxMps = 6f;
        private const float ParkedReachM = 30f;
        /// <summary>⭐ <c>CE-13369</c> — the room kept to a parked vehicle on every side of it, beside the hull's own <see cref="HullRecovery.WayOnMarginM"/> (m): a door, a mirror, the drive that is not the rehearsal.</summary>
        private const float ParkedMarginM = 0.2f;
        public const float PassingCrawlMps = 1f;

        /// <summary>⭐ <c>CE-13369</c> — how far this hull can drive straight on before it touches <paramref name="other"/> (m, its own box widened by 0.1 m a side; 0 = it all but touches, 40 = past it).</summary>
        private static float FreeAhead(EntityRepository repo, Entity other, Vector2 at, Vector2 pos, Vector2 travel, in VehicleParams p)
        {
            var hull = HullOf(repo, other, at);
            for (float d = 0f; d <= 6f; d += 0.25f)
                if (hull.Overlaps(pos + travel * d, travel, p.Length + 0.2f, p.Width + 0.2f)) return d;
            return 40f;
        }

        /// <summary>A vehicle's body: ⚠ a person and an animal carry <see cref="VehicleParams"/> too.</summary>
        private static bool HasHull(EntityRepository repo, Entity e) => HullClearance.HasHull(in repo.GetComponentRO<VehicleParams>(e));

        /// <summary>⭐⭐ <c>CE-18128</c> — how far from its centre a STANDING vehicle reaches to the side of the line <paramref name="travel"/> (m): as it is turned, and <see cref="FollowSideM"/> more; never
        /// under <see cref="VehicleYieldSideM"/>. 📐 lc-showcase-square, 365 s: one stood at 45°, its centre 3.1 m off the line and its tail a metre in the lane; judged by its centre it was "beside the lane"
        /// and an ambulance drove into it at 10 m/s. 0 B.</summary>
        private static float ReachesAside(EntityRepository repo, Entity other, Vector2 at, Vector2 travel)
        {
            if (!repo.HasComponent<SimTransform>(other)) return VehicleYieldSideM;
            var hull = HullOf(repo, other, at);
            float along = MathF.Abs(Vector2.Dot(hull.Fwd, travel)), across = MathF.Abs(hull.Fwd.X * travel.Y - hull.Fwd.Y * travel.X);
            return MathF.Max(VehicleYieldSideM, hull.HalfLength * across + hull.HalfWidth * along + FollowSideM);
        }

        private static ParkedHull HullOf(EntityRepository repo, Entity e, Vector2 at)
        {
            ref readonly var v = ref repo.GetComponentRO<VehicleParams>(e);
            return new ParkedHull(at, FacingOf(repo.GetComponentRO<SimTransform>(e).Rotation), v.Length * 0.5f, v.Width * 0.5f);
        }

        /// <summary>⭐ <c>CE-13369</c> — the vehicles standing within <see cref="ParkedReachM"/> on this storey, as boxes. 0 B: stack spans.</summary>
        private static int StandingAbout(EntityRepository repo, Entity self, Vector2 pos, float z, SpatialHashGrid grid, Span<ParkedHull> into, bool people = false)
        {
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[64];
            int n = grid.QueryNeighbors(pos, ParkedReachM, near), k = 0;
            for (int i = 0; i < n && k < into.Length; i++)
            {
                var (other, at) = near[i];
                if (people && other != self && !other.IsNull && Vector2.DistanceSquared(at, pos) < PeopleAboutM * PeopleAboutM && StandsOnFoot(repo, self, other))
                {
                    into[k++] = new ParkedHull(at, Vector2.UnitX, PersonHalfM + ParkedMarginM, PersonHalfM + ParkedMarginM);   // ⭐ CE-13434
                    continue;
                }
                if (other.IsNull || other == self || !IsStandingVehicle(repo, other) || !HasHull(repo, other) || !repo.HasComponent<SimTransform>(other)) continue;
                if (MathF.Abs(repo.GetComponentRO<SimTransform>(other).Position.Z - z) > AvoidanceStoreyGapM) continue;
                var box = HullOf(repo, other, at);
                into[k++] = box with { HalfLength = box.HalfLength + ParkedMarginM, HalfWidth = box.HalfWidth + ParkedMarginM };
            }
            return k;
        }

        /// <summary>⭐ <c>CE-13369</c> — does this step put the hull into a vehicle standing about? The bodies themselves with 5 cm to spare (the margin of the boxes taken off again: inside the margin
        /// it would be free to go on into the other); one already touching may move away.</summary>
        private static bool Bumps(ReadOnlySpan<ParkedHull> parked, in VehicleParams p, Vector2 pos0, Vector2 fwd0, Vector2 pos, Vector2 fwd)
        {
            float l = p.Length - 2f * ParkedMarginM + 0.1f, w = p.Width - 2f * ParkedMarginM + 0.1f;
            return parked.Length > 0 && ParkedHull.AnyOverlaps(parked, pos, fwd, l, w) && !ParkedHull.AnyOverlaps(parked, pos0, fwd0, l, w);
        }

        /// <summary>⭐ <c>CE-13369</c> — PARKED: standing, and not on a drive of its own (an order still in progress: it waits in a queue, at a barrier, for a cow, and will go on).</summary>
        internal static bool IsParked(EntityRepository repo, Entity e)
        {
            if (!IsStandingVehicle(repo, e)) return false;
            if (LeftDamaged(repo, e)) return true;   // ⭐ CE-13434
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationIntent>() || !repo.HasComponent<Fdp.Toolkit.Navigation.NavigationIntent>(e)
                || repo.GetComponentRO<Fdp.Toolkit.Navigation.NavigationIntent>(e).Mode == Fdp.Toolkit.Navigation.NavigationMode.None) return true;
            return repo.IsComponentTypeRegistered<Fdp.Toolkit.Navigation.NavigationStatus>() && repo.HasComponent<Fdp.Toolkit.Navigation.NavigationStatus>(e)
                   && repo.GetComponentRO<Fdp.Toolkit.Navigation.NavigationStatus>(e).Result != Fdp.Toolkit.Navigation.NavigationResult.InProgress;
        }

        /// <summary>⭐⭐ <c>CE-13434</c> — damaged, and nobody is aboard: it drives nowhere, whatever order it still holds. 📐 tut-119: the pickup that had rammed the other car, its driver out, still held its move; the loaded
        /// ambulance stood behind it as behind a queue, for good. ⛔ Not the empty seats alone: most vehicles carry no modelled crew. 0 B.</summary>
        private static bool LeftDamaged(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.Health>() && repo.HasComponent<Fdp.Toolkit.Combat.Components.Health>(e)
               && repo.GetComponentRO<Fdp.Toolkit.Combat.Components.Health>(e) is var h && h.Current < h.Max
               && repo.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.PassengerBuffer>() && repo.HasComponent<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e)
               && repo.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(e).Count == 0;

        /// <summary>
        /// ⭐⭐ <c>CE-13369</c> (Motion Domains §5f.3) — a vehicle that has stood <see cref="HullRecovery.GoRoundAfterSeconds"/> behind one PARKED on its line goes round it: the recovery's own search
        /// (<see cref="HullRecovery.FindWayOn"/>, now against the standing vehicles as well as the walls) from where it stands, else it backs out first. No way: it stays behind it.
        /// </summary>
        private void GoRound(EntityRepository repo, Entity entity, in NavState nav, in VehicleParams p, Vector2 pos, Vector2 fwd, float z, float speed, bool behind, float dt, SpatialHashGrid grid)
        {
            ref var ft = ref repo.GetComponentRW<FrustrationTicks>(entity);
            if (!behind || MathF.Abs(speed) > VehicleStandingMps) { ft.BehindParkedSeconds = 0f; return; }
            ft.BehindParkedSeconds += dt;
            if (ft.BehindParkedSeconds < HullRecovery.GoRoundAfterSeconds) return;
            ft.BehindParkedSeconds = HullRecovery.GoRoundAfterSeconds - HullRecovery.LookAgainSeconds;
            if (ft.Recoveries >= HullRecovery.MaxRecoveries) return;
            if (!ParkedAhead(repo, entity, pos, fwd, grid, in p, out float past)
                && !((float)ft.YieldingSeconds >= RoundPeopleSeconds && IsCivil(repo, entity) && PersonAhead(repo, entity, pos, fwd, grid, in p, out past))) return;   // ⭐ CE-13434
            Span<ParkedHull> parked = stackalloc ParkedHull[MaxParked];
            parked = parked[..StandingAbout(repo, entity, pos, z, grid, parked, people: IsCivil(repo, entity))];
            ft.PastParkedM = past;
            ft.RecoverMetres = 0f;
            if (!HullRecovery.FindWayOn(_terrain!, _trajectoryPool, in nav, in p, ref ft, pos, fwd, z, parked))
            {
                ft.StraightNext = 1;   // straight back first, as a driver does: on full lock its tail met the house front of a 10 m street
                HullRecovery.Begin(ref ft, -1, fwd, AimOf(in nav, in p, pos, speed) - pos);
            }
            ft.BehindParkedSeconds = 0f;
        }

        /// <summary>⭐ <c>CE-13369</c> — the nearest vehicle standing in the lane ahead, if it is PARKED; <paramref name="past"/> = how far on the hull is past it, tail and all (m).</summary>
        private static bool ParkedAhead(EntityRepository repo, Entity self, Vector2 pos, Vector2 travel, SpatialHashGrid grid, in VehicleParams p, out float past)
        {
            past = 0f;
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[32];
            int n = grid.QueryNeighbors(pos, p.Length * 0.5f + VehicleYieldGapM + 4f, near);
            float first = float.MaxValue;
            Entity ahead = Entity.Null;
            for (int i = 0; i < n; i++)
            {
                var (other, at) = near[i];
                if (other.IsNull || other == self || !IsStandingVehicle(repo, other) || !HasHull(repo, other)) continue;
                var to = at - pos;
                float along = Vector2.Dot(to, travel);
                if (along <= 0f || along >= first || MathF.Abs(to.X * travel.Y - to.Y * travel.X) > p.Width * 0.5f + ReachesAside(repo, other, at, travel)) continue;
                first = along; ahead = other;
            }
            if (ahead.IsNull || !(IsParked(repo, ahead) || MutualBlock(repo, self, ahead, pos, in p))) return false;
            past = first + 0.5f * (repo.GetComponentRO<VehicleParams>(ahead).Length + p.Length) + 2f * ParkedMarginM;   // its tail clear of the other's nose
            return true;
        }

        /// <summary>⭐ <c>CE-18059</c> — after this long (s) yielding to an animal that has not left, a vehicle nudges on at <see cref="NudgeMps"/> (a walk).</summary>
        public const float NudgeAfterSeconds = 8f, NudgeMps = 1f;

        /// <summary>⭐ <c>CE-4622</c> K-3 (KV-2) — a coasting hull's deceleration (m/s²): rolling resistance, no brakes.</summary>
        public const float CoastDecel = 0.7f;

        /// <summary>⭐ <c>CE-15052</c> — a person this near (m) to where a rioter is going is the man he goes for.</summary>
        public const float GoesForHimM = 1f;

        /// <summary>⭐ <c>CE-13378</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — what a civilian is doing, as every node sees him (the replicated <c>Demeanour</c>).</summary>
        private static Fdp.Toolkit.Civilians.CivilianMode MoodOf(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<Fdp.Toolkit.Creatures.Demeanour>() && Fdp.Toolkit.Creatures.Demeanours.Of(repo, e, out var seems) ? seems.Mode : default;

        /// <summary>⭐ <c>CE-15056</c> — the man this medic has taken (his own live <c>CasualtyClaim</c>), or Null.</summary>
        private static Entity PatientOf(EntityRepository repo, Entity self)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.CasualtyClaim>() || !repo.HasComponent<Fdp.Toolkit.Combat.Components.CasualtyClaim>(self)) return Entity.Null;
            ref readonly var claim = ref repo.GetComponentRO<Fdp.Toolkit.Combat.Components.CasualtyClaim>(self);
            return claim.Casualty != 0 && claim.Until > repo.SimulationTime ? new Entity((ulong)claim.Casualty) : Entity.Null;
        }

        /// <summary>⭐ <c>CE-13472</c> — the man who holds <paramref name="self"/> in cuffs, or Null.</summary>
        private static Entity HolderOf(EntityRepository repo, Entity self)
        {
            if (!repo.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Custody>() || !repo.HasComponent<Fdp.Toolkit.Civilians.Custody>(self)) return Entity.Null;
            ref readonly var c = ref repo.GetComponentRO<Fdp.Toolkit.Civilians.Custody>(self);
            return c.Restrained != 0 ? c.HeldBy : Entity.Null;
        }

        /// <summary>⭐ <c>CE-13472</c> — how far off his escort's shoulder a prisoner walks (m), how near he must be to be led (m), and the fastest he is pulled along (m/s).</summary>
        public const float LedBesideM = 0.7f, LedReachM = 4f, LedFastestMps = 2.2f;

        /// <summary>⭐ <c>CE-13472</c> — the velocity of a prisoner in cuffs while the man holding him WALKS within <see cref="LedReachM"/>: that man's own, and toward his place beside him, on the side he is on.
        /// ⚠ <see cref="Fdp.Toolkit.Civilians.Custody.HeldBy"/> is not on the wire: on a node that does not apply custody he walks his own route beside him (<c>HeldBehavior</c>).</summary>
        private static bool LedByTheArm(EntityRepository repo, Entity self, in WorldPoint me, out Vector2 velocity)
        {
            velocity = default;
            var holder = HolderOf(repo, self);
            if (holder.IsNull || !repo.IsAlive(holder) || !repo.HasComponent<SimTransform>(holder) || !repo.HasComponent<SimVelocity>(holder)
                || repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(holder)) return false;
            var at = repo.GetComponentRO<SimTransform>(holder).Position;
            var linear = repo.GetComponentRO<SimVelocity>(holder).Linear;
            var his = new Vector2(linear.X, linear.Y);
            var off = new Vector2((float)(me.X - at.X), (float)(me.Y - at.Y));
            float speed = his.Length();
            if (speed < 0.25f || off.Length() > LedReachM || MathF.Abs((float)(me.Z - at.Z)) > AvoidanceStoreyGapM) return false;
            var right = new Vector2(his.Y, -his.X) / speed;
            velocity = his + (right * (Vector2.Dot(off, right) >= 0f ? LedBesideM : -LedBesideM) - off);   // his place, reached in about a second
            float v = velocity.Length();
            if (v > LedFastestMps) velocity *= LedFastestMps / v;
            return true;
        }

        /// <summary>⭐ <c>CE-13468</c> — a vehicle on the move, even at a crawl (above this, m/s), is one a standing civilian steps out of the way of.
        /// ⛔ Not the traffic's <see cref="VehicleStandingMps"/> (0.6): the ambulance squeezing past onlookers crawls below it.</summary>
        private const float VehicleCreepingMps = 0.1f;
        /// <summary>⭐ R-4485 (CE-13468) — who a STANDING civilian yields to: a vehicle moving above <see cref="VehicleCreepingMps"/>, a person or an animal walking
        /// (above <see cref="HumanGait.StopSnapMps"/>). Never one who only stands: bodies standing together are the contact rule's (R-5088).</summary>
        private static bool Coming(EntityRepository repo, Entity e)
        {
            if (e.IsNull || !repo.HasComponent<VehicleParams>(e) || !repo.HasComponent<SimVelocity>(e)) return false;
            float floor = repo.GetComponentRO<VehicleParams>(e).Class is VehicleClass.Pedestrian or VehicleClass.Quadruped ? HumanGait.StopSnapMps : VehicleCreepingMps;
            var v = repo.GetComponentRO<SimVelocity>(e).Linear;
            return v.X * v.X + v.Y * v.Y > floor * floor;
        }

        /// <summary>⭐ R-4485 (CE-13468) — the unit direction across the way of the nearest person or vehicle COMING at a standing man (within 3 m), on the side
        /// <paramref name="dodge"/> points to; zero with nobody coming, or when he already stands <see cref="HumanGait.ClearOfLineM"/> off the comer's line (<paramref name="clear"/>).</summary>
        private static Vector2 AcrossTheComer(EntityRepository repo, Entity self, Vector2 at, Vector2 dodge, SpatialHashGrid grid, out bool clear)
        {
            clear = false;
            Span<(Entity, Vector2)> near = stackalloc (Entity, Vector2)[16];
            int n = grid.QueryNeighbors(at, 3f, near);
            float best = float.MaxValue; Vector2 way = Vector2.Zero, from = Vector2.Zero;
            for (int i = 0; i < n; i++)
            {
                var (other, p) = near[i];
                if (other == self || !Coming(repo, other)) continue;
                float d = Vector2.DistanceSquared(at, p);
                if (d >= best) continue;
                var v = repo.GetComponentRO<SimVelocity>(other).Linear;
                best = d; way = new Vector2(v.X, v.Y); from = p;
            }
            if (best == float.MaxValue || way.LengthSquared() < 1e-6f) return Vector2.Zero;
            var side = Vector2.Normalize(new Vector2(-way.Y, way.X));
            if (MathF.Abs(Vector2.Dot(at - from, side)) >= HumanGait.ClearOfLineM) { clear = true; return Vector2.Zero; }   // out of his line already: he stands (one step per pass)
            float pick = Vector2.Dot(dodge, side);
            if (MathF.Abs(pick) < 1e-3f) pick = Vector2.Dot(at - from, side);   // dead on his line: the side he already stands on
            return pick >= 0f ? side : -side;
        }

        private Vector2 ApplyCollisionAvoidance(Vector2 preferredVel, Vector2 selfPos, float selfZ,
            Vector2 selfVel, SpatialHashGrid spatialGrid, VehicleParams @params, EntityRepository repo, Entity self, bool comingOnly = false)
        {
            // ⭐⭐ CE-13408 (S6 design §5.4) — a CIVILIAN's personal space follows what he is doing: a calm walker keeps today's shell (1.6 m between two), a
            //   protest / riot crowd stands closer, a panicking man keeps none (only the body-contact rule, CE-13376, keeps bodies apart). A soldier has no civilian
            //   mode ⇒ unchanged by construction (🔒 user: trenches, rooms and stairs).
            var mood = @params.Class == VehicleClass.Pedestrian ? MoodOf(repo, self) : default;
            float space = PersonalSpaceM(in @params, mood);
            // ⭐ CE-13408 (NOTE_Coordinator_To_Terrain_Conversation_Spacing) — the man he TALKS to is no stranger: personal space is not kept from him (the
            //   conversation places its two at 1.0–1.3 m, CE-13405); body contact (CE-13376) still keeps their bodies apart. Only his own Partner is read.
            var partner = @params.Class == VehicleClass.Pedestrian ? Fdp.Toolkit.Civilians.Partners.Of(repo, self) : Entity.Null;
            // ⭐ CE-15056 — nor does a medic keep his distance from the man he has taken: 📐 T119, he circled a crouching casualty 1.6–1.9 m off for 80 s (his reach is 1.6 m)
            var patient = @params.Class == VehicleClass.Pedestrian ? PatientOf(repo, self) : Entity.Null;
            var holder = @params.Class == VehicleClass.Pedestrian ? HolderOf(repo, self) : Entity.Null;   // ⭐ CE-13472
            // Query neighbors within avoidance radius
            Span<(Entity, Vector2)> neighbors = stackalloc (Entity, Vector2)[32];
            int count = spatialGrid.QueryNeighbors(selfPos, space * 2.5f, neighbors);
            
            if (count == 0)
                return preferredVel;
            
            // Convert to (pos, vel) format for RVO
            Span<(Vector2 pos, Vector2 vel)> neighborData = stackalloc (Vector2, Vector2)[count];
            // ⭐ CE-4622 K-2 (Checkpoint RM-2, KV-6) — a hull on a RAM order does not give way to its target — to no person at all when the target is a crowd
            RamOrder ramOrder = default;
            bool ram = @params.Class != VehicleClass.Pedestrian && RamOrder.On(repo, self, out ramOrder);
            Entity ramTarget = ram && !ramOrder.Target.IsNone ? ramOrder.Target.Resolve(repo) : Entity.Null;
            bool brawls = mood == Fdp.Toolkit.Civilians.CivilianMode.Brawl;   // ⭐ CE-13378
            // ⭐ CE-15052 — a rioter walks AT a man to hit him
            // ⭐ CE-13379 — nor does an animal that attacks: 📐 s6-dog-attack, a stray went round its man 2 to 3 m off for good (it bites within 1.5 m)
            bool goesForAMan = (mood == Fdp.Toolkit.Civilians.CivilianMode.Riot || Fdp.Toolkit.Animals.Animals.IsDangerous(repo, self)) && repo.HasComponent<NavState>(self);
            var goal = goesForAMan ? repo.GetComponentRO<NavState>(self).FinalDestination : default;
            // ⭐ CE-3110 I-2c (R-271) — an EMBARKED neighbour rides inside some hull (an exposed passenger stays in the collider hash so it
            //   can be seen and hit): avoiding the hull covers it, and avoiding it too would make a vehicle swerve around its own riders.
            int k = 0;
            Span<(Vector2 at, float reach)> standing = stackalloc (Vector2, float)[count];   // ⭐ CE-13461
            bool allStand = true, people = false;   // ⭐ CE-13485 (ship's) — somebody on foot is among what stands there
            for (int i = 0; i < count; i++)
            {
                var (neighborEntity, pos) = neighbors[i];
                if (neighborEntity == self) continue;   // ⭐ CE-13461 — the grid holds the asker too: moving, it was "a neighbour that does not stand" and no swing was ever kept within need
                if (!neighborEntity.IsNull && repo.HasComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(neighborEntity)) continue;
                if (comingOnly && !Coming(repo, neighborEntity)) continue;   // ⭐ R-4485 (CE-13468)
                // ⭐ CE-3748 (Vehicles_With_Decks C-1) — never avoid the frame he stands in (its centre point would push him off its deck), nor a hull the men standing on it
                if (!neighborEntity.IsNull && (Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, self, neighborEntity) || Fdp.Toolkit.Behavior.Riding.CarriedBy(repo, neighborEntity, self))) continue;
                if (ram && !neighborEntity.IsNull && (neighborEntity == ramTarget
                    || (ramOrder.Crowd != 0 && Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, neighborEntity)))) continue;
                if (!partner.IsNull && neighborEntity == partner) continue;   // ⭐ CE-13408 — his conversation partner (above)
                if (!patient.IsNull && neighborEntity == patient || mood == Fdp.Toolkit.Civilians.CivilianMode.Casualty && !neighborEntity.IsNull && PatientOf(repo, neighborEntity) == self) continue;   // ⭐ CE-15056 — and the hurt man does not step back from his medic
                // ⭐ CE-13472 — nor do a prisoner in cuffs and the man leading him by the arm, either way: 📐 he followed 2 m behind (street fight, the user live)
                if (!neighborEntity.IsNull && @params.Class == VehicleClass.Pedestrian && (neighborEntity == holder || HolderOf(repo, neighborEntity) == self)) continue;
                // ⭐ CE-13378 — two men in a fight do not keep their distance: 📐 the 1.6 m two civilians keep is more than an arm's reach (1.5 m), so the one walking up pushed the other away for good
                if (brawls && !neighborEntity.IsNull && MoodOf(repo, neighborEntity) == Fdp.Toolkit.Civilians.CivilianMode.Brawl) continue;
                // ⭐ CE-15052 — nor does a rioter keep his distance from the man who stands where he is going: 📐 ua-civ-melee, he circled the policeman 1.6 m off for good
                if (goesForAMan && !neighborEntity.IsNull && Vector2.Distance(pos, new Vector2(goal.X, goal.Y)) < GoesForHimM
                    && Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, neighborEntity)) continue;
                // ⭐ CE-2304 — another storey is not a neighbour
                if (!neighborEntity.IsNull && repo.HasComponent<SimTransform>(neighborEntity)
                    && MathF.Abs(repo.GetComponentRO<SimTransform>(neighborEntity).Position.Z - selfZ) > AvoidanceStoreyGapM) continue;
                // ⭐⭐ CE-3573 — a DEAD body is no obstacle to a walker: he walks over it, room or not. 🔒 User, 2026-12-15: "the dead bodies should not
                //   be considered movement obstacles, they are now blocking the movement of soldiers, in narrow places this creates congestion".
                //   A man down and ALIVE (incapacitated) keeps the rule below. Vehicles keep theirs (CE-6014).
                if (@params.Class == VehicleClass.Pedestrian && _health && !neighborEntity.IsNull
                    && Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, neighborEntity)
                    && Fdp.Toolkit.Combat.Injury.StateOf(repo, neighborEntity) == Fdp.Toolkit.Combat.InjuryState.Dead) continue;
                // ⭐⭐ AQ99 C (R-2065; Motion Domains §5h) — a MAN DOWN is walked round where there is room (R-3027) and STEPPED OVER
                //   where there is not: a walker skips him as a neighbour when the walkable mesh beside him holds no way past on either
                //   side (a doorway, a narrow corridor). 📌 bc-room-clear: one body 0.9 m inside room A's door walled it off for every man
                //   behind him. With no navmesh the walker always walks round, as before.
                if (@params.Class == VehicleClass.Pedestrian && _health && !neighborEntity.IsNull
                    && Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, neighborEntity)
                    && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, neighborEntity)
                    && NoWayRound(repo, self, pos, selfPos, selfZ, preferredVel, @params.AvoidanceRadius * 2f)) continue;
                // ⭐⭐ CE-6014 (found by CE-4598 B-1) — a VEHICLE swerves for a man down only when he lies in its hull's way: a body does not
                //   move, so reactive avoidance (made for movers) has nothing to give way to unless the hull would run over him. 📌
                //   RoadblockBlastScenarioTests: the charge man's body lay at the gate's jamb, 2 m clear of the IFV's hull on its path; the
                //   IFV swerved 7 m north round him into the wall beside the 6 m gate (before B-1 straight THROUGH the concrete).
                if (@params.Class != VehicleClass.Pedestrian && _health && !neighborEntity.IsNull
                    && Fdp.Toolkit.Physics.Components.PhysicsColliderReaders.IsPerson(repo, neighborEntity)
                    && !Fdp.Toolkit.Combat.Injury.IsInTheFight(repo, neighborEntity)
                    && !InHullsWay(pos, selfPos, preferredVel, in @params)) continue;
                // ⭐⭐⭐ CE-13461 — nor for anything else that STANDS beside its way: a parked vehicle, a man on the kerb. 📐 lc-showcase-armed-response: every service vehicle that passed the patrol car parked in the next lane (3.2 m aside,
                //   1 m clear) swung 5 m out at 41° and back — "snake movements (likely trying to avoid something what was not standing in its way)" (the user)
                if (@params.Class != VehicleClass.Pedestrian && !neighborEntity.IsNull && StandsBesideTheWay(repo, neighborEntity, pos, selfPos, preferredVel, in @params)) continue;
                
                if (allStand && @params.Class != VehicleClass.Pedestrian)   // ⭐ CE-13461
                {
                    allStand = !neighborEntity.IsNull && Stands(repo, neighborEntity)
                               && !(repo.HasComponent<VehicleParams>(neighborEntity) && repo.GetComponentRO<VehicleParams>(neighborEntity).Class == VehicleClass.Quadruped);   // an animal: nudged past, as CE-18059 has it
                    if (allStand) people |= !HasHull(repo, neighborEntity);
                    if (allStand) standing[k] = (pos, BesideReach(repo, neighborEntity, pos, selfPos, preferredVel));
                }
                // neighborEntity is a full Entity handle (Index + Generation) — no reconstruction needed.
                // Check if entity is valid and has SimVelocity (universal)
                if (!neighborEntity.IsNull && repo.HasComponent<SimVelocity>(neighborEntity))
                {
                    var neighborVel3D = repo.GetComponent<SimVelocity>(neighborEntity).Linear;
                    neighborData[k++] = (pos, new Vector2(neighborVel3D.X, neighborVel3D.Y));
                }
                else if (!neighborEntity.IsNull && repo.HasComponent<VehicleState>(neighborEntity))
                {
                    // Fallback for legacy (should not happen after migration) but keeping logic just in case
                    // But VehicleState no longer has Forward/Speed combined vector easily available?
                    // Ideally we rely on SimVelocity.
                    // If no SimVelocity, assume static.
                    neighborData[k++] = (pos, Vector2.Zero);
                }
                else
                {
                    // Fallback to stationary if entity is invalid
                    neighborData[k++] = (pos, Vector2.Zero);
                }
            }
            
            if (k == 0) return preferredVel;
            var answer = RVOAvoidance.ApplyAvoidance(
                preferredVel, selfPos, selfVel, neighborData.Slice(0, k),
                space, @params.MaxSpeedFwd,
                byIntent: @params.Class == VehicleClass.Pedestrian);   // ⭐ CE-18078 — a walker held up still steps round (vehicles as before)
            return allStand && @params.Class != VehicleClass.Pedestrian && (!people || selfVel.LengthSquared() > SteadyFromMps * SteadyFromMps) ? NoWiderThanNeeded(answer, preferredVel, selfPos, in @params, standing.Slice(0, k)) : answer;
        }
    }
}
