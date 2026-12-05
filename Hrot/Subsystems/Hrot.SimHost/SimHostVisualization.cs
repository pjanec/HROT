using System;
using System.Collections.Generic;
using System.Numerics;
using ImGuiNET;
using Raylib_cs;
using Fdp.Core;
using Hrot.Core.Network;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Vis2D;
using EcsNavigationIntent = Fdp.Toolkit.Navigation.NavigationIntent;
using EcsNavigationMode = Fdp.Toolkit.Navigation.NavigationMode;
using Fdp.Toolkit.Vis2D.Components;
using FdpEntityInspectorPanel = Fdp.Presentation.Panels.EntityInspectorPanel;
using FdpEventBrowserPanel = Fdp.Presentation.Panels.EventBrowserPanel;
using FdpRepositoryAdapter = Fdp.Presentation.Adapters.RepositoryAdapter;
using FdpInspectorState = Fdp.Presentation.Abstractions.InspectorState;
using Fdp.Presentation.Utils;
using Fdp.Toolkit.Vis2D.Layers;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Diagnostics.Gizmos.Events;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.Presentation.Facades;
using Hrot.UI.Common.Menus;
using CarKinem.Commands;
using CarKinem.Core;
using CarKinem.Trajectory;
using Fdp.Core.Diagnostics;
using Fdp.ModuleHost;
using Hrot.UI.Common.Facades;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Utilities;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Hrot.Map.Common.Events;
using Fdp.Toolkit.NetworkSpawning;
using Hrot.SimHost.UI;
using Hrot.ScenarioEditor.Systems;

namespace Hrot.SimHost
{
    /// <summary>
    /// Self-contained graphical visualization layer for the SimHost subsystem.
    ///
    /// <para>Lifecycle (called by <see cref="Hrot.ClusterRunner.Services.SimHostSubsystem"/>):
    /// <list type="number">
    ///   <item><see cref="Initialize"/> — create canvas, layers, tools and UI once.</item>
    ///   <item><see cref="Update"/> — process input, advance tool state, update scenario.</item>
    ///   <item><see cref="DrawWorld"/> — render map canvas (2-D world, Raylib only).</item>
    ///   <item><see cref="DrawUI"/> — render ImGui panels (called inside rlImGui.Begin/End).</item>
    ///   <item><see cref="Dispose"/> — release unmanaged resources.</item>
    /// </list>
    /// </para>
    /// </summary>
    public sealed class SimHostVisualization : IDisposable
    {
        // ── Core ECS refs ─────────────────────────────────────────────────────
        private EntityRepository?   _repo;
        private ModuleHostKernel?   _kernel;

        // ── Visualization ─────────────────────────────────────────────────────
        private MapCanvas?              _map;
        /// <summary>⭐ CE-1289 — the map canvas (the status bar's cursor section reads its reading); null until the map is built.</summary>
        public MapCanvas?               Canvas => _map;
        // ⭐⭐⭐ UXI-11 S-3b — SimHost is NOT SPECIAL (user ruling, 2026-09-20). It holds the SAME view
        //    over the SAME ECS truth as the editor, CGF, IG and ReplayBrowser.
        // 🔴 It used to hold TWO extra stores: SimHostSelectionManager (a HashSet) reached through
        //    SimHostInspectorAdapter, plus _fdpInspectorState — while SelectionInteractionSystem wrote
        //    the SelectionState component and a hand-written callback tried to keep them agreeing.
        //    ⚠ Hrot.Editor.AiShared/Shell/IEntitySelectionSource.cs named that adapter as "the defect"
        //    in its own header. Both types are DELETED.
        private Hrot.ScenarioEditor.Selection.EcsSelectionState? _selection;

        /// <summary>Phase 5: ECS system for selection/delete interactions.</summary>
        private SelectionInteractionSystem? _selectionSystem;

        // ── UI ────────────────────────────────────────────────────────────────
        private SimHostMainUI?         _ui;
        private SimHostScenarioManager? _scenario;

        // ── FDP framework panels (Task 16) ─────────────────────────────────────
        private FdpEntityInspectorPanel              _fdpEntityInspector = new();
        private FdpEventBrowserPanel                 _fdpEventBrowser    = null!;
        private FdpRepositoryAdapter?                _fdpRepoAdapter;
        private FdpInspectorState       _fdpInspectorState  = new();
        private uint                    _fdpFrameCount;
        private MapPickBroker?   _mapPickBroker;

        /// <summary>When set, the Window Manager renders these panels; DrawUI skips them.</summary>
        private bool _panelsWindowManaged;

        // ── Mission control (right-click navigate via behavior) ───────────────
        private ISimHostMissionSender? _missionSender;

        private long _worldPosDescriptorId;
        private bool _initialized;

        // ── Gizmo debug overlay (GZ032) ───────────────────────────────────────
        private DebugPrimitiveBuffer? _gizmoBuffer;        // On-demand gizmo activation (EntityRotatorGizmo, etc.).
        private Fdp.Toolkit.Diagnostics.Gizmos.Systems.DataDrivenGizmoSystem? _gizmoSystem;

        /// <summary>⭐ <c>UXI-07</c> — the host's ONE tool arbiter; see the <c>Initialize</c> parameter.</summary>
        private Hrot.ScenarioEditor.Tools.ToolController? _toolController;
        private Fdp.Toolkit.Diagnostics.Gizmos.Systems.GlobalGizmoManager? _globalGizmoManager;
        private DebugGizmoLayer? _gizmoLayer;

        /// <summary>⭐ <c>CE-3354</c> ③ — this window's 3-D map build (null before the layers are attached, or headless): what the node's load chain polls when the master's map-in-load set names the node.</summary>
        public Fdp.Toolkit.Vis3D.Map3DBuild? Map3D { get; private set; }
        private Fdp.Core.FdpEventBus? _interactionBus;

        // ── Public access (tests / other subsystems) ──────────────────────────
        public Fdp.Toolkit.Vis2D.Abstractions.ISelectionState? Selection => _selection;

        /// <summary>Returns the map camera or <see langword="null"/> when not initialized.</summary>
        public MapCamera? GetMapCamera() => _map?.Camera;

        // ── Window-manager panel accessors ────────────────────────────────────
        /// <summary>The SimHost controls UI (simulation + spawn panels).</summary>
        public SimHostMainUI?            UI                 => _ui;
        /// <summary>Getter for the ECS repository (available after Initialize).</summary>
        public EntityRepository?         GetRepo()          => _repo;
        /// <summary>Getter for the module host kernel (available after Initialize).</summary>
        public ModuleHostKernel?         GetKernel()        => _kernel;
        /// <summary>Getter for the scenario manager (available after Initialize).</summary>
        public SimHostScenarioManager?   GetScenario()      => _scenario;
        /// <summary>The FDP entity inspector panel.</summary>
        public FdpEntityInspectorPanel   FdpEntityInspector => _fdpEntityInspector;
        /// <summary>The FDP event browser panel.</summary>
        public FdpEventBrowserPanel      FdpEventBrowser    => _fdpEventBrowser;
        /// <summary>Getter for the FDP repository adapter (available after first DrawUI call).</summary>
        public FdpRepositoryAdapter?     GetFdpRepoAdapter() => _fdpRepoAdapter;
        /// <summary>The FDP inspector state.</summary>
        public FdpInspectorState         FdpInspectorState  => _fdpInspectorState;
        /// <summary>Map-pick bridge for component-editor map picking (available after Initialize).</summary>
        public MapPickBroker?     GetMapPickBroker()  => _mapPickBroker;

        /// <summary>⭐ CE-3169 — the pick under <see cref="GetMapPickBroker"/>, also the map menu orders' follow-up picks.</summary>
        public Hrot.UI.Common.Facades.IMapPickService? MapPick { get; private set; }
        /// <summary>Gizmo primitive buffer (non-null after Initialize). Exposed for sharing with SimHostApp kernel systems.</summary>
        public DebugPrimitiveBuffer?     GizmoBuffer         => _gizmoBuffer;

        /// <summary>
        /// Signals that panels have been registered with a Window Manager.
        /// After this call <see cref="DrawUI"/> only renders popups.
        /// </summary>
        public void SetPanelsWindowManaged() => _panelsWindowManaged = true;

        /// <summary>⭐⭐ CE-1243 MB-4 — this host's map menus join the ONE menu bar as a contributor bound to <paramref name="perspective"/>.</summary>
        public void RegisterMainMenu(Fdp.Presentation.WindowManager.GlobalMenuRegistry menu, string perspective)
            => Hrot.ScenarioEditor.Map.MapInteractionPack.RegisterMainMenu(menu, "simhost/map-menus", perspective,
                   () => _gizmoLayer?.ConsumeMainMenu(), () => _interactionBus);

        // ── Lifecycle ─────────────────────────────────────────────────────────

        /// <summary>
        /// Wires the visualization to a fully-initialised ECS world.
        /// Must be called after the kernel is initialized and road/trajectory data
        /// are available (i.e. after <c>SimulationLogicModule.RegisterSystems</c>).
        /// </summary>
        /// <summary>⭐ CE-4148 — the node's feature gate (the host sets it before <see cref="Initialize"/>): the station's hud.* features.</summary>
        public Func<Fdp.ModuleHost.IFeatureGate?>? FeatureGate { get; init; }

        /// <summary>⭐ CE-4771 — the node's own station (<c>HrotNodeContext.OwnStation</c>), for the map's interactive station (a body-less cabin seat).</summary>
        public Func<Fdp.Core.StationId?>? OwnStation { get; init; }

        public void Initialize(
            EntityRepository        repo,
            ModuleHostKernel        kernel,
            CarKinem.Road.RoadNetworkBlob road,
            TrajectoryPoolManager    trajectoryPool,
            CarKinem.Formation.FormationTemplateManager formationTemplates,
            ISimHostMissionSender missionSender,
            IDiagnosticEventHistoryService eventHistoryService,
            Hrot.Common.EntityCreation.EntityCreation creation,   // ⭐ CE-259ax — the scenario manager's spawners ask it (RequestEntityCreation)
            int                     localNodeId = 0,
            long                    worldPosDescriptorId = 0,
            DebugPrimitiveBuffer?   gizmoBuffer = null,
            Fdp.Toolkit.Diagnostics.Gizmos.Systems.DataDrivenGizmoSystem? gizmoSystem = null,
            Fdp.Core.FdpEventBus? interactionBus = null,
            // ⭐⭐⭐ CE-254 — THE HOST'S OWN, KERNEL-SCHEDULED manager. See the assignment below for why
            //   constructing one here was wrong. Optional so the fallback keeps every existing caller
            //   compiling; ⛔ but a host that HAS one must pass it.
            Fdp.Toolkit.Diagnostics.Gizmos.Systems.GlobalGizmoManager? globalGizmoManager = null,
            // ⭐⭐⭐ UXI-07 step 3b — the host's ONE tool arbiter (MapInteraction.Tools), so this panel's
            //   context menu ACTIVATES the shared tool instead of hand-rolling it. Same contract as
            //   globalGizmoManager above: optional to keep callers compiling, ⛔ but a host that HAS one
            //   must pass it (the silent-default rule).
            Hrot.ScenarioEditor.Tools.ToolController? toolController = null,
            // ⭐⭐⭐ UXI-11 — the PACK's selection view and gesture system. ⚠ Optional only so existing
            //   test callers compile; ⛔ a host that HAS them must pass them, and SimHostApp does —
            //   two instances would mean two selections over one world.
            Hrot.ScenarioEditor.Selection.EcsSelectionState? mapSelection = null,
            Hrot.ScenarioEditor.Systems.SelectionInteractionSystem? selectionInteraction = null)
        {
            _repo                 = repo         ?? throw new ArgumentNullException(nameof(repo));
            _kernel               = kernel        ?? throw new ArgumentNullException(nameof(kernel));
            _missionSender        = missionSender ?? throw new ArgumentNullException(nameof(missionSender));
            _worldPosDescriptorId = worldPosDescriptorId;
            _gizmoSystem          = gizmoSystem;
            _toolController       = toolController;

            // ── Selection & inspector ─────────────────────────────────────────
            // ⭐⭐⭐ UXI-11 — the SHARED view over the SelectionState component, and the SHARED
            //    request/notify pair. ⛔ Same three lines as every other host: a host that has a world
            //    has no business inventing its own selection.
            // ⭐⭐⭐ UXI-11 — THE SELECTION COMES FROM THE SHARED PACK. 🔒 User, 2026-09-20: "unify
            //    across host also the bootstrap code as far as possible, including this entity
            //    selection stuff." 📐 This window used to build its own EcsSelectionState AND its own
            //    SelectionInteractionSystem; MapInteractionPack.Build now constructs both, for all five
            //    hosts, and SimHostApp schedules the request/notify pair on the kernel.
            // ⚠ The fallback exists for test callers that construct this window directly. ⛔ It is NOT
            //   a production path: SimHostApp always passes the pack's instances, and passing none in
            //   production would give this window a second selection over the same world.
            _selection = mapSelection ?? new Hrot.ScenarioEditor.Selection.EcsSelectionState(repo);
            _fdpEntityInspector.Selection = _selection;
            _fdpEntityInspector.RequestSelectionChange = req => repo.Bus.PublishManaged(req);
            _fdpRepoAdapter   = new FdpRepositoryAdapter(repo);
            _fdpEventBrowser = new FdpEventBrowserPanel(eventHistoryService);

            // Task 47: register context menu handlers for the FDP entity inspector.
            _fdpEntityInspector.RegisterContextMenuHandler(new LambdaEntityContextMenuHandler((entity, builder) =>
            {
                // ⭐ CE-1134 — "Center on entity" / "Select entity" moved into the map's entity menu, which now heads this menu on
                //   every host (MapEntityMenuHandler, DiagnosticsWindowsBundle): Center View works in 3-D too, and Properties… joins.
                builder.AddSeparator();
                builder.AddItem("Delete entity", () =>
                {
                    if (_repo!.IsAlive(entity))
                    {
                        if (_repo.HasComponent<NetworkIdentity>(entity))
                        {
                            ref readonly var netId = ref _repo.GetComponentRO<NetworkIdentity>(entity);
                            _repo.Bus.PublishManaged(new DestroyEntityCommand
                            {
                                NetworkId = netId.Value,
                                Reason    = "inspector-deleted"
                            });
                        }
                        else
                        {
                            _repo.DestroyEntity(entity);
                        }

                        if (_selection!.IsSelected(entity))
                        {
                            // ⚠ Reading the view is what a surface is FOR; only WRITING is reserved.
                            _repo.Bus.PublishManaged(new Fdp.Toolkit.Vis2D.Abstractions.SelectionChangeRequest
                            {
                                Entities = new[] { entity },
                                Mode     = Fdp.Toolkit.Vis2D.Abstractions.SelectionChangeMode.Remove,
                                Reason   = "SimHost.DeleteEntity",
                            });
                        }
                    }
                });

                // ⛔⛔ CE-253 — THE GUARD MUST INCLUDE THE GIZMO SYSTEM, NOT JUST THE COMPONENT.
                //
                // 📌 This item's body is three null-forgiving `_gizmoSystem!` calls, and _gizmoSystem is
                //    an OPTIONAL Initialize parameter (:157). SimHost passes it (SimHostApp.cs:569); the
                //    Stride mode-2 node does NOT, because it composes no gizmo registry. ⇒ on that host
                //    the item was OFFERED and threw a NullReferenceException the moment it was clicked.
                //
                // ⭐ Ruling 49 — a host that cannot service a command must not present it. Guarding on
                //    the CAPABILITY as well as the component is what makes the offer honest.
                //
                // ⚠ Zero behaviour change for SimHost, which supplies the system: the added conjunct is
                //    true there. ⇒ this removes a crash on one host and nothing on the other.
                //
                // ⛔ NOT the whole story: gating it means mode 2 has no entity rotation at all. That is
                //    the honest state, not the desired one — supplying a real DataDrivenGizmoSystem
                //    there needs a populated GizmoRegistry on the node, which is composition work with
                //    its own blast radius. Tracked as CE-254 rather than faked here.
                // ⭐⭐⭐ UXI-07 step 3b — ACTIVATE the shared Rotate tool; do not rebuild it.
                // 🔴 This body was a verbatim copy of the shared arm (deactivate, EntityRotatorGizmo,
                //    EntityWriteRouter) — one of FIVE `D′` instances measured 2026-09-09. ⇒ deleted.
                // ⭐ Going through the controller also makes the tool MODAL here for the first time: it
                //    cancels whatever held focus in the OTHER arbiter, which a direct ActivateGizmo cannot.
                // ⚠ The offer is still gated on the CAPABILITY as well as the component (ruling 49) — the
                //    mode-2 node has no gizmo system, and offering a command it cannot run is the defect
                //    CE-254 recorded. ⛔ Gating on _toolController too would HIDE the item where the
                //    arbiter was simply not passed; that is a wiring bug and must report, not vanish.
                if (_repo!.HasComponent<SimTransform>(entity) && _gizmoSystem != null)
                    builder.AddItem("Rotate entity", () =>
                    {
                        if (_map == null) return;
                        if (_toolController == null)
                        {
                            Fdp.Core.Logging.FdpLog<SimHostVisualization>.Info(
                                "[Tools] 'Rotate entity' did nothing — this host wired no ToolController "
                              + "(pass MapInteraction.Tools to SimHostVisualization.Initialize).");
                            return;
                        }
                        _toolController.Activate(Hrot.ScenarioEditor.Tools.ScenarioToolIds.Rotate, entity);
                    });
            }));

            // ── Scenario manager ──────────────────────────────────────────────
            _scenario = new SimHostScenarioManager(repo, road, trajectoryPool, formationTemplates, creation, localNodeId: localNodeId);

            // ── UI ────────────────────────────────────────────────────────────
            _ui = new SimHostMainUI();

            // ── Entity query (vehicles) ───────────────────────────────────────
            // (removed in Phase 5; EntityDragGizmo owns drag/move logic)

            // ── Map canvas & layers ───────────────────────────────────────────
            _map       = new MapCanvas();
            _map.AddResource(trajectoryPool);

            // ⭐ CE-3124 — the road network is RoadNetworkGizmo now (a reflected gizmo, every host whose world holds the terrain's
            //   ZoneEnvironmentData). ⚠ The old layer drew THIS boot-time blob (NodeConfiguration.RoadNetworkBlobPath), which no
            //   config in the repo sets — it never drew terrain roads at all.

            // ⭐ CE-3123 — the authored-route half of the old SimHostTrajectoryLayer is AuthoredRouteGizmo now (a reflected
            //   gizmo on every host); its followed-trajectory half became PlannedPathGizmo (CE-3117).

            // Gizmo debug overlay (GZ032).
            _gizmoBuffer = gizmoBuffer ?? new DebugPrimitiveBuffer();
            // ⛔⛔⛔ CE-254 — THIS USED TO CONSTRUCT ITS OWN MANAGER UNCONDITIONALLY, AND NOTHING EVER
            //    TICKED IT.
            //
            // 📐 GlobalGizmoManager is an IEcsModuleSystem with [UpdateInPhase(PostSimulation)] — it only
            //    runs if a host SCHEDULES it. The instance built here was never registered on any kernel:
            //    its only use was the CanvasMapPickAdapter below. ⇒ the modal picker gizmos that back
            //    [MapPickable] field editing could never draw and never receive routed events.
            //
            // 📐 And this host HAS a real one: SimHostApp:405 takes mapInteraction.GlobalManager from the
            //    pack, and SimHostApp:470-480 schedules the pack's gizmoGroup through
            //    GizmoInteractionModule. ⇒ the ticked manager existed all along and the pick adapter was
            //    handed a different, dead one.
            //
            // ⭐ IG (IgApplication.cs:507) and CGF (CgfSubsystem.cs:1552) both hand CanvasMapPickAdapter
            //    the PACK's manager. This is the only host that does not.
            //
            // ⛔⛔⛔ AND YET SimHost STILL DOES NOT PASS ONE — deliberately, and this is the whole point
            //    of the note. 📐 MEASURED 2026-09-09 on hill-attack-close: passing the pack's manager
            //    here BREAKS THE SCENARIO. Without it 1007 dies t=34 and 1006 t=44 (the standing
            //    baseline); with it, twice, either both hostiles stall at hp=25 for 140+ s or they take
            //    no damage at all. ⇒ ⭐ the seam is correct and the WIRING is not safe yet: making the
            //    pick adapter use a LIVE manager activates gizmo/input paths that were dead on this
            //    host, which is the two-arbiter exclusivity ground (docs/UX/UX_Feature_Tool_Model.md).
            //    ⛔ Fixing map picking by breaking the scenario is not a fix. See SimHostApp's call.
            //
            // ⚠ The `??` fallback keeps a host with no pack compiling and behaving as before — notably
            //    the Stride mode-2 node, which composes no MapInteractionPack at all and reports that
            //    absence out loud rather than pretending picking works (CE-253/CE-254 warning there).
            //
            // 🔎 Found by the "H - ui" session reading source; verified here against SimHostApp's own
            //    wiring before acting. ⚠ Interactive confirmation (actually clicking a [MapPickable]
            //    field on SimHost) is still OUTSTANDING — this changes which manager is wired, and that
            //    wiring is now identical to the two hosts where picking is known to work.
            _globalGizmoManager = globalGizmoManager
                ?? new Fdp.Toolkit.Diagnostics.Gizmos.Systems.GlobalGizmoManager(_gizmoBuffer!);
            // ⭐ §6.7 — the world IS passed now, for ONE reader: PickEntity resolves a picked anchor's
            //   network id to an Entity. ⚠ NOT a revival of R3's deleted `view` parameter, which was
            //   stored nowhere. See DebugGizmoLayer._world.
            // ⭐ CE-1033 — the shared attach (gizmo layer + draw buffer + the 3-D mode), the same on every host.
            var mapLayers = Hrot.ScenarioEditor.Map.MapInteractionPack.AttachMapLayers(
                _map, _gizmoBuffer, interactionBus ?? repo.Bus, () => _repo, featureGate: FeatureGate, ownStation: OwnStation);   // ⭐ CE-4771
            _gizmoLayer = mapLayers.GizmoLayer;
            Map3D = mapLayers.Map3D;   // ⭐ CE-3354 ③
            _interactionBus = interactionBus;

            // ── Interaction ───────────────────────────────────────────────────
            // Phase 5: entity selection via SelectionInteractionSystem;
            // entity drag via EntityDragGizmo registered in DataDrivenGizmoSystem.
            // ⭐⭐⭐ UXI-11 — the PACK's gesture system. ⚠ Fallback for direct test construction only.
            _selectionSystem = selectionInteraction
                ?? new SelectionInteractionSystem(repo, interactionBus ?? repo.Bus);

            // ⭐⭐⭐ UXI-11 — the hand-written "sync selection to the manager and the FDP inspector"
            //    callback is GONE. 🔴 It fired for a MAP click and nothing else, so selecting from the
            //    inspector list or the context menu left the map and the trajectory layer behind.
            //    ⭐ SelectionNotificationSystem now points the inspector at whatever the selection
            //    became, for every cause, and there is no second store left to sync.

            // 🔒 UXI-07 step 4b — a pick SUSPENDS the active tool instead of arming beside it.
            _mapPickBroker = new MapPickBroker(
                MapPick = new CanvasMapPickAdapter(
                    _map, repo,
                    globalGizmoManager: _globalGizmoManager,
                    tools: () => _toolController));

            // Seed a small initial scenario so the window isn't empty
            //_scenario.SpawnFastOne();

            _initialized = true;
        }

        /// <summary>
        /// Processes a right-click interaction for a single entity using brain-aware routing.
        ///
        /// <list type="bullet">
        ///   <item><b>Brain-dead</b> (<c>BehaviorState</c> absent or
        ///         <c>ActiveBehaviorHash == BehaviorIds.None</c>): talks directly to the
        ///         muscle layer via <paramref name="setDestination"/> / <paramref name="addWaypoint"/>.</item>
        ///   <item><b>Brain-active</b> (<c>ActiveBehaviorHash != BehaviorIds.None</c>): sends a
        ///         <c>CMD_REPLACE_MISSION</c> via <paramref name="missionWriter"/>. The task
        ///         includes a <c>BehaviorFinished</c> trigger so <c>MissionDirectorSystem</c>
        ///         can advance and ultimately clear the behavior when the plan exhausts.</item>
        /// </list>
        ///
        /// Extracted from the <c>OnWorldClick</c> lambda for unit-test accessibility.
        /// </summary>
        internal static void HandleRightClickForEntity(
            EntityRepository repo,
            Entity entity,
            Vector2 pos,
            bool shift,
            TrajectoryInterpolation interp,
            Action<Entity, Vector2, TrajectoryInterpolation> setDestination,
            Action<Entity, Vector2, TrajectoryInterpolation> addWaypoint,
            ISimHostMissionSender? missionSender)
        {
            // Determine if the entity has an active (non-zero) behavior.
            bool brainActive = repo.HasComponent<BehaviorState>(entity)
                && repo.GetComponent<BehaviorState>(entity).ActiveBehaviorHash != BehaviorIds.None;

            if (!brainActive)
            {
                // Brain-dead path: bypass the mission machinery.
                if (shift)
                    addWaypoint(entity, pos, interp);
                else
                {
                    // TODO: TargetSpeed and ArrivalRadius should eventually be configurable.
                    EcsNavigationIntent intent = repo.HasComponent<EcsNavigationIntent>(entity)
                        ? repo.GetComponent<EcsNavigationIntent>(entity)
                        : new EcsNavigationIntent();
                    intent.IntentId++;
                    intent.Mode = EcsNavigationMode.DirectPoint;
                    intent.FinalDestination = new Vector3(pos.X, pos.Y, 0f);
                    intent.TargetSpeed = 15f;
                    intent.ArrivalRadius = 3.0f;
                    if (repo.HasComponent<EcsNavigationIntent>(entity))
                        repo.SetComponent(entity, intent);
                    else
                        repo.AddComponent(entity, intent);
                }
                return;
            }

            // Brain-active path: route through the mission pipeline.
            // Shift is not yet supported for brain-active entities — behaves like plain click.
            if (!repo.HasComponent<NetworkIdentity>(entity)) return;

            ref readonly var netId = ref repo.GetComponentRO<NetworkIdentity>(entity);

            float speed = repo.HasComponent<VehicleParams>(entity)
                ? repo.GetComponent<VehicleParams>(entity).MaxSpeedFwd * 0.8f
                : 15f;

            missionSender?.SendNavigateToPoint(netId.Value, pos, speed, 3.0f);
        }

        /// <summary>Advances input, tool state, and roaming AI each frame.</summary>
        public void Update(float dt)
        {
            if (!_initialized || _repo == null || _map == null || _ui == null) return;

            // Time-scale forwarding
            if (_kernel != null)
                _kernel.GetTimeController().SetTimeScale(_ui.TimeScale);

            _scenario?.Update();
            _map.Update(dt);
            // ⚠ SelectionInteractionSystem is still ticked by hand here (pre-existing); the shared
            //   request/notify pair is on the KERNEL, like every other ECS node.
            _selectionSystem?.Tick(dt);

            _fdpFrameCount++;
        }

        /// <summary>Renders the 2-D map canvas.  Must be called inside Raylib BeginDrawing.</summary>
        public void DrawWorld()
        {
            if (!_initialized || _map == null) return;
            _map.Draw();
        }

        /// <summary>Renders ImGui panels.  Must be called inside rlImGui.Begin/End.</summary>
        public void DrawUI()
        {
            if (!_initialized || _repo == null || _kernel == null) return;

            // Render the context menu popup via the gizmo layer's ContextMenuAdapter.
            _gizmoLayer?.DrawContextMenu();
            _gizmoLayer?.DrawStructInspector();

            // ⭐ CE-1243 — the map's menus are a contributor of the one menu bar (RegisterMainMenu).

            // When panels are Window Manager managed, skip rendering them here.
            if (!_panelsWindowManaged && _ui != null)
                _ui.Render(_repo, _kernel, _scenario!);

            // NOTE: The old SimHost-specific perspective toggle toolbar has been removed.
            // Map perspective switching is now handled by the Window Manager's perspective
            // switcher (radio buttons in the main menu bar), which fires OnPerspectiveChanged
            // → PerspectiveCoordinatorSystem.SwitchMapOwner().

            if (!_panelsWindowManaged)
            {
                SimHostPanelColors.Push();
                _fdpEntityInspector.Draw(_fdpRepoAdapter!, _fdpInspectorState, "SimHost Entity Inspector");
                SimHostPanelColors.Pop();

                SimHostPanelColors.Push();
                _fdpEventBrowser.Draw("SimHost Event Browser");
                SimHostPanelColors.Pop();
            }
        }

        public void Dispose()
        {
            // EntityQuery is managed by EntityRepository; no dispose needed.
            _initialized = false;
        }

    }
}
