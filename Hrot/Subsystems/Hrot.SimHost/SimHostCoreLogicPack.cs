using System;
using System.Collections.Generic;
using CarKinem.Formation;
using CarKinem.Road;
using CarKinem.Trajectory;
using Fdp.Toolkit.CarKinem.Modules;
using Fdp.Toolkit.Combat.Modules;
using Fdp.Toolkit.Navigation.Systems;
using Fdp.Toolkit.Replication.Services;
using Hrot.Common.Systems;
using Hrot.SimHost.Modules;
using Hrot.SimHost.Systems;
using Hrot.SimHost.Systems.Routing;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost;

namespace Hrot.SimHost
{
    /// <summary>
    /// Composite <see cref="IEcsModule"/> that groups the four Muscle-tier simulation
    /// modules into a single named unit for use by the HROT Editor composition root and
    /// the Feature Switch (Phase 5 / PACK2-C001).
    ///
    /// <para><b>Contained modules (in registration order):</b></para>
    /// <list type="number">
    ///   <item><see cref="CombatModule"/> — fire processing, raycast, hit-resolution, damage</item>
    ///   <item><see cref="DamageAssessmentModule"/> — detonation → damage-assessed event</item>
    ///   <item>Navigation bridge systems — NavigationIntent → NavState, route sync, authoring, context</item>
    ///   <item><see cref="GroundKinematicsModule"/> — spatial hash, formation, vehicle physics, nav execution</item>
    /// </list>
    ///
    /// <para><b>Registration pattern:</b> the contained sub-modules expose phase-typed
    /// <c>IReadOnlyList&lt;IEcsModuleSystem&gt;</c> array properties (<c>InputSystems</c>,
    /// <c>SimulationSystems</c>, <c>PostSimulationSystems</c>).  Wrap those lists in
    /// <c>TogglableInputGroup</c>, <c>TogglableSimulationGroup</c>, and
    /// <c>TogglablePostSimulationGroup</c> at the composition root.</para>
    ///
    /// <para><b>Execution order:</b> matches the production order used by
    /// <see cref="SimulationLogicModule"/> for the <c>MuscleGround</c> role.</para>
    /// </summary>
    [TickMode(TickPolicy.WhenTimeAdvances)]
    public sealed class SimHostCoreLogicPack : IEcsModule, IDisposable
    {
        /// <inheritdoc/>
        public string Name => "SimHostCoreLogicPack";

        /// <inheritdoc/>
        public ExecutionPolicy Policy => ExecutionPolicy.Synchronous();

        // ── Sub-modules ───────────────────────────────────────────────────────
        private readonly CombatModule                _combatModule;
        private readonly DamageAssessmentModule      _damageAssessmentModule;
        private readonly GroundKinematicsModule      _groundKinematicsModule;

        /// <summary>
        /// ⭐ <c>CE-3702</c> — the ONE "the terrain is still settling" predicate every host's paused clamp shares: true while the editor's live overlay has not committed its first bake (<c>StaticObstacleBakery.AwaitsLiveOverlay</c>, allocation-free);
        /// false on every host with no live overlay, so the hosts agree by construction.
        /// </summary>
        public static readonly Func<Fdp.Core.EntityRepository, bool> TerrainSettling = repo =>
            repo.HasSingletonManaged<Hrot.Map.Common.Services.StaticObstacleBakery>() && repo.GetSingletonManaged<Hrot.Map.Common.Services.StaticObstacleBakery>() is { } b && b.AwaitsLiveOverlay(repo);

        /// <summary>The composed ground-kinematics module (a rail reads its clamp's predicate).</summary>
        public GroundKinematicsModule GroundKinematics => _groundKinematicsModule;
        // ⭐ CE-2171 / Air Ops slice 2 — ONE route source for the ground bridge and the air model: a route order names the route entity
        private readonly Hrot.Map.Common.Components.HrotRouteSource _routes = new();
        private readonly Fdp.Toolkit.Motion.AirMotionModule _airMotionModule;   // ⭐ M7 — after the motion
        private readonly Fdp.Toolkit.Motion.NavalMotionModule _navalMotionModule;   // ⭐ CE-13094 part 2 — the boats
        private readonly NetworkEntityMap            _entityMap;

        // ── Navigation bridge systems ─────────────────────────────────────────
        private readonly NavigationIntentBridgeSystem _navIntentBridge;
        private readonly RouteTrajectorySyncSystem    _routeTrajSync;
        private readonly PersonalRouteAuthoringSystem _personalRouteAuthoring;

        // CE-221: UnitHierarchySystem and EqsResultUpdateSystem moved OUT of this pack. They are
        // cross-role infrastructure (no role selects them), contributed once per node by
        // CoreInfrastructureCapabilities.UnitHierarchy / EqsResultUpdateCapability.

        // ── Public accessors (mirroring SimulationLogicModule) ────────────────

        /// <summary>Shared trajectory pool (forwarded from GroundKinematicsModule).</summary>
        public TrajectoryPoolManager TrajectoryPool => _groundKinematicsModule.TrajectoryPool;

        /// <summary>Shared formation-template manager (forwarded from GroundKinematicsModule).</summary>
        public FormationTemplateManager FormationTemplates => _groundKinematicsModule.FormationTemplates;

        /// <summary>Systems to wrap in TogglableInputGroup.</summary>
        [field: Fdp.Core.NotState("system list assembled once in ctor")]
        public IReadOnlyList<IEcsModuleSystem> InputSystems { get; }

        /// <summary>Systems to wrap in TogglableSimulationGroup.</summary>
        [field: Fdp.Core.NotState("system list assembled once in ctor")]
        public IReadOnlyList<IEcsModuleSystem> SimulationSystems { get; }

        /// <summary>Systems to wrap in TogglablePostSimulationGroup.</summary>
        [field: Fdp.Core.NotState("system list assembled once in ctor")]
        public IReadOnlyList<IEcsModuleSystem> PostSimulationSystems { get; }

        // ── Constructor ───────────────────────────────────────────────────────

        /// <summary>
        /// Creates the Muscle-tier logic pack with the dependencies required by
        /// the contained sub-modules.
        /// </summary>
        /// <param name="entityMap">
        /// Shared network entity map injected into <see cref="CombatModule"/>
        /// (<c>FireProcessingSystem</c> resolves <c>WeaponFireIntent</c> network IDs
        /// from this map).
        /// </param>
        /// <param name="roadNetwork">
        /// Road-network blob forwarded to <see cref="GroundKinematicsModule"/>.
        /// A default (empty) blob is valid for tests and maps without roads.
        /// </param>
        /// <param name="trajectoryPool">
        /// Optional shared trajectory pool.  A new pool is lazily allocated by
        /// <see cref="GroundKinematicsModule"/> when <c>null</c>.
        /// </param>
        /// <param name="formationTemplateManager">
        /// Optional formation-template manager.  A new manager (with default templates)
        /// is lazily allocated by <see cref="GroundKinematicsModule"/> when <c>null</c>.
        /// </param>
        public SimHostCoreLogicPack(
            NetworkEntityMap                           entityMap,
            RoadNetworkBlob                            roadNetwork              = default,
            TrajectoryPoolManager?                     trajectoryPool           = null,
            FormationTemplateManager?                  formationTemplateManager = null)
        {
            _entityMap              = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _combatModule           = new CombatModule();
            _damageAssessmentModule = new DamageAssessmentModule();
            _groundKinematicsModule = new GroundKinematicsModule(
                roadNetwork,
                trajectoryPool,
                formationTemplateManager,
                TerrainSettling);   // ⭐ CE-3702 — ONE predicate for every host
            _airMotionModule        = new Fdp.Toolkit.Motion.AirMotionModule(_routes, new Fdp.Toolkit.Motion.DroneImpactSystem());   // ⭐ M7 + Air Ops slice 2
            _navalMotionModule      = new Fdp.Toolkit.Motion.NavalMotionModule(_routes, _groundKinematicsModule.Vessels);   // ⭐ CE-5087 — boats sail FollowRoute and berth at Moor waypoints

            // Navigation bridge systems
            _navIntentBridge        = new NavigationIntentBridgeSystem { RouteSource = _routes };   // ⭐ CE-2171
            _routeTrajSync          = new RouteTrajectorySyncSystem(_groundKinematicsModule.TrajectoryPool);
            _personalRouteAuthoring = new PersonalRouteAuthoringSystem();


            // Phase arrays
            var inputList   = new List<IEcsModuleSystem>();
            var simList     = new List<IEcsModuleSystem>();
            var postSimList = new List<IEcsModuleSystem>();

            foreach (var s in _combatModule.InputSystems)  inputList.Add(s);
            inputList.Add(_personalRouteAuthoring);

            foreach (var s in _damageAssessmentModule.SimulationSystems) simList.Add(s);
            simList.Add(_navIntentBridge);
            simList.Add(_routeTrajSync);
            foreach (var s in _groundKinematicsModule.SimulationSystems) simList.Add(s);
            simList.Add(new Fdp.Toolkit.Motion.DroneBatterySystem(gateOnAuthority: true));   // ⭐ CE-13077 (R-4) — the battery is the motion node's model: drained where the drone moves
            // ⭐ CE-4624 (MS-T1) — the mine trigger runs AFTER the ground movers moved (it tests each owned body's step from its last position to this one)
            simList.Add(new Fdp.Toolkit.Terrain.MineTriggerSystem());
            // ⭐ CE-13445 Q4 (C-4) — the open-lot bay grants: the muscle's serial step is the one writer of the bay table, answers in entity-id order
            simList.Add(new Fdp.Toolkit.Terrain.BayGrantSystem());
            // CE-221: UnitHierarchySystem + EqsResultUpdateSystem were appended here.

            foreach (var s in _combatModule.PostSimulationSystems)             postSimList.Add(s);
            foreach (var s in _groundKinematicsModule.PostSimulationSystems)   postSimList.Add(s);
            // ⭐ CE-2168 (Motion Domains MD-B) — the AIR domain beside the ground one, on every host this pack runs on (SimHost, the
            //   editor's Muscle): it moves the bodies whose Locomotion is an air class.
            foreach (var s in _airMotionModule.PostSimulationSystems)          postSimList.Add(s);
            // ⭐ CE-13077 (Drone_War §13.9b; user: the radio and the battery are the muscle's models) — after the air motion: the pose of THIS frame; each writes only the drones
            //   whose position this node owns (the Muscle group)
            postSimList.Add(new Fdp.Toolkit.Motion.RadioLinkSystem());
            // ⭐ CE-13094 part 2 (MD-B) — the NAVAL domain: the bodies whose Locomotion is Surface, floated on WaterSurface
            foreach (var s in _navalMotionModule.PostSimulationSystems)        postSimList.Add(s);
            // ⭐ CE-3613 (underground stage D, §7.6a) — the TRACK domain: lift and train cars (a TrackDto type: the Muscle owns them); the riders are carried after it (CarrySystem)
            postSimList.Add(new Fdp.Toolkit.Terrain.TrackMotionSystem());

            InputSystems          = inputList;
            SimulationSystems     = simList;
            PostSimulationSystems = postSimList;
        }

        // ── IEcsModule ────────────────────────────────────────────────────────

        /// <summary>
        /// No systems are registered through <see cref="ISystemRegistry"/> in this pack.
        /// </summary>
        public void RegisterSystems(ISystemRegistry registry) { }

        /// <summary>
        /// No per-frame work is executed directly in this pack.
        /// </summary>
        public void Tick(ISimulationView view, float deltaTime) { }

        /// <summary>
        /// Frees the trajectory pool and formation templates, when this pack's kinematics module
        /// allocated them.
        /// </summary>
        /// <remarks>
        /// <para><b><c>B3</c> — this closes a real gap.</b> <c>TrajectoryPoolManager</c> holds
        /// <c>Allocator.Persistent</c> native arrays and is <see cref="IDisposable"/>, but before this
        /// nothing in production disposed one, anywhere. This pack is the right owner because it is the
        /// only production construction site of <see cref="GroundKinematicsModule"/>, and it has a real
        /// caller: <c>ModuleHostKernel</c> disposes registered modules that implement
        /// <see cref="IDisposable"/> on teardown.</para>
        ///
        /// <para>The kinematics module frees the pool only if it allocated it — a pool handed to this
        /// pack's constructor belongs to whoever passed it and is merely borrowed. Safe to call twice.</para>
        /// </remarks>
        public void Dispose() => _groundKinematicsModule.Dispose();
    }
}
