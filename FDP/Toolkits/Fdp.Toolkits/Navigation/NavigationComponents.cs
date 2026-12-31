using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

// DB-MOD1-23: NavigationIntent and NavigationStatus moved from Fdp.Core/CoreComponents/NavigationComponents.cs
// into this thin contracts assembly so that both FDP.Toolkit.Navigation and FDP.Toolkit.CarKinem can
// reference them without creating a circular assembly dependency.

namespace Fdp.Toolkit.Navigation
{
    // ── Engine-side enums ────────────────────────────────────────────────────
    /// <summary>
    /// Engine-side navigation mode.  Carried by <see cref="NavigationIntent"/>
    /// and written by <c>MoveToExecutor</c> on the Brain side.
    /// </summary>
    /// <remarks>
    /// <c>None = 0</c> means the component is inactive.  A zero-initialised
    /// <see cref="NavigationIntent"/> struct is therefore always idle by default.
    /// </remarks>
    public enum NavigationMode : byte
    {
        /// <summary>No active navigation command (idle / not yet assigned).</summary>
        None = 0,

        /// <summary>Drive directly to <see cref="NavigationIntent.FinalDestination"/>.</summary>
        DirectPoint = 1,

        /// <summary>Follow a pre-computed route.</summary>
        FollowRoute = 2,

        /// <summary>Join and maintain a formation slot.</summary>
        JoinFormation = 3,

        /// <summary>Navigate to a target road-graph node using the road network.</summary>
        RoadGraph = 4,
        /// <summary>
        /// ⭐ CE-3026 — FIND A PATH to <see cref="NavigationIntent.FinalDestination"/> (the vehicle side's solver), then
        /// follow it. ⛔ No straight-line fallback: no path ⇒ <c>NavigationStatus.Result = FailedUnreachable</c>.
        /// Written by <c>MoveToExecutor</c>; <see cref="DirectPoint"/> keeps meaning "drive straight".
        /// </summary>
        PathToPoint = 5,

        /// <summary>⭐ CE-3173 (M-1, docs/DESIGN_Entity_Control.md §8b) — the operator drives the body through <c>ManualDrive</c>;
        /// entered ONCE (the bridge applies an intent only on an IntentId change), the axes then flow every frame.</summary>
        Manual = 6,

        /// <summary>⭐ AQ93 R-4023 (§14 G1) — hand the body to SUMO: a shadow car <c>hrot:&lt;networkId&gt;</c> drives it to
        /// <see cref="NavigationIntent.FinalDestination"/> on SUMO's roads and the body FOLLOWS it; ownership never moves. Ends
        /// <c>Arrived</c> when the shadow arrives near the destination.</summary>
        Traffic = 7,

        /// <summary>⭐ CE-10000 (air lane, AC-2; docs/designs/air-attack/DESIGN_Air_Combat.md §3) — a FIGHTER flies its brain's
        /// <c>AirCombatSteer</c> every frame (<c>FixedWingModel.Fight</c>): a 3-D manoeuvre at its own position, against the target's live
        /// one. Entered once (an IntentId bump); the steer then flows. Wire <c>NAV_AIR_COMBAT</c> = 8 (both <c>MapMode</c>s).</summary>
        AirCombat = 8,

        /// <summary>⭐ <c>CE-13076</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13, DW-16) — a FLYER goes INDOORS to
        /// <see cref="NavigationIntent.FinalDestination"/> (a room's look point): the motion node plans room to room through the building's open ways
        /// (<c>IndoorFlight</c> — an open door, a gap, a window with no pane or a broken one, a stair, a breach) and flies them slowly, hovering there.
        /// The brain names only the point (it reads the survey, R-2037). No way ⇒ <c>FailedUnreachable</c>. Wire <c>NAV_INDOOR</c> = 9.</summary>
        FlyIndoors = 9,

        /// <summary>⭐⭐ <c>CE-13137</c> (docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §12b R-1, §16c) — a PLANE lands: on the runway and end <see cref="NavigationIntent.RunwayEnd"/> names (none ⇒ the nearest
        /// runway, into the wind), then taxis to <see cref="NavigationIntent.FinalDestination"/> (a parking spot; not on a pad ⇒ a free one of the landing end). Wire <c>NAV_LAND</c> = 10.</summary>
        Land = 10,

        /// <summary>⭐ <c>CE-13163</c> (docs/designs/airborne/DESIGN_Airborne_Insertion.md §11.13) — a plane's DROP RUN: flown as <see cref="PathToPoint"/>, reported as <see cref="NavigationPhase.Dropping"/>, so everything keyed on that phase knows the
        /// green light is near. Wire <c>NAV_DROP_RUN</c> = 11.</summary>
        DropRun = 11,
    }

    /// <summary>
    /// Engine-side navigation result.  Carried by <see cref="NavigationStatus"/>
    /// and written by the Muscle layer (<c>NavigationExecutionSystem</c>).
    /// </summary>
    /// <remarks>
    /// <c>InProgress = 0</c> means the command is actively being executed.
    /// A zero-initialised <see cref="NavigationStatus"/> is therefore always
    /// in-progress by default, matching the uninitialised state.
    /// </remarks>
    public enum NavigationResult : byte
    {
        /// <summary>Command received and execution ongoing.</summary>
        InProgress = 0,

        /// <summary>Entity arrived within <see cref="NavigationIntent.ArrivalRadius"/>.</summary>
        Arrived = 1,

        /// <summary>Execution failed — entity is blocked and cannot progress.</summary>
        FailedBlocked = 2,

        /// <summary>Execution failed — destination is unreachable.</summary>
        FailedUnreachable = 3,

        /// <summary>Path found and route handle allocated; executor may transition to FollowPath.</summary>
        PathFound = 4,

        /// <summary>Solver could not find any path to the destination.</summary>
        NoPath = 5,

        /// <summary>Execution failed — the requested navmesh layer is not loaded.</summary>
        FailedNoLayer = 6,

        /// <summary>Execution failed — the supplied route handle is invalid or expired.</summary>
        FailedInvalidHandle = 7,
    }

    /// <summary>
    /// Execution phase of the active navigation command, written by the Muscle tier.
    /// </summary>
    public enum NavigationPhase : byte
    {
        /// <summary>No active command (idle).</summary>
        Idle = 0,

        /// <summary>Path request sent to solver; awaiting reply.</summary>
        AwaitingPath = 1,

        /// <summary>Path received; entity is following the corridor.</summary>
        Following = 2,

        /// <summary>Paused at a waypoint, awaiting traversal action (e.g., door open).</summary>
        AwaitingTraversal = 3,

        /// <summary>Destination reached; command finalised.</summary>
        Completed = 4,

        // ⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5) — an aircraft on a route; appended (the wire carries a byte).
        /// <summary>Climbing off the ground to the route.</summary>
        TakingOff = 5,
        /// <summary>Descending onto a Ground waypoint.</summary>
        Landing = 6,
        /// <summary>On its gear at a Ground waypoint (a timed hold, or the end of the route).</summary>
        Landed = 7,
        /// <summary>Holding at an <c>Unload</c> waypoint until its Brain releases it (<c>NavigationIntent.ReleaseHold</c>).</summary>
        Unloading = 8,
        /// <summary>Holding at a <c>Pickup</c> waypoint until its Brain releases it.</summary>
        Loading = 9,

        // ⭐ Airborne insertion B-3 (docs/designs/airborne/DESIGN_Airborne_Insertion.md D-7) — appended.
        /// <summary>Hovering at a <c>Rope</c> waypoint, ropes down, until its Brain releases it (nobody aboard, nobody on the ropes).</summary>
        Roping = 10,
        /// <summary>Flying the DZ leg from a <c>Drop</c> waypoint until its Brain releases it (nobody aboard).</summary>
        Dropping = 11,

        // ⭐ CE-13094 part 2 (docs/designs/naval/DESIGN_Water_And_Boats.md NV-8) — appended.
        /// <summary>A boat whose bow met water shallower than its draught (or dry land) on its way: stopped, the order failed (<c>FailedBlocked</c>).</summary>
        Aground = 12,

        // ⭐ CE-13135 / CE-13136 (docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16c) — appended.
        /// <summary>A plane rolling on its gear between its parking spot and the runway.</summary>
        Taxiing = 13,
        /// <summary>A plane waiting for its Brain to give it the runway (<c>NavigationIntent.ReleaseHold</c>): short of the strip before a take-off, or orbiting at the approach gate.</summary>
        AwaitingClearance = 14,

        // ⭐ CE-13154 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §10.9, AB-2) — appended.
        /// <summary>A man under a canopy whose height no longer carries him round his whole route: the remaining waypoints are dropped, he goes straight for the landing point.</summary>
        RouteCut = 15,
    }

    /// <summary>
    /// How an agent traverses the segment leading to a waypoint.
    /// </summary>
    public enum TraversalKind : byte
    {
        /// <summary>Standard ground locomotion.</summary>
        Walk = 0,

        /// <summary>Agent must jump to reach the waypoint.</summary>
        Jump = 1,

        /// <summary>Agent climbs a ladder or wall section.</summary>
        Climb = 2,

        /// <summary>Agent passes through a door or gate.</summary>
        Door = 3,

        /// <summary>Agent uses aerial locomotion.</summary>
        Fly = 4,

        /// <summary>⭐ CE-13062 (DESIGN_Link_Traversal LT-4) — a LADDER (a building's outer wall to its roof, a shaft): up or down, upright, facing the rungs.</summary>
        Ladder = 5,

        /// <summary>⭐ CE-13062 (LT-11) — over a low wall (a man's vault; the animals' jump stays inline for now).</summary>
        Vault = 6,

        /// <summary>⭐ CE-13062 (LT-10) — a lift's ride between stops (stage D of the moving buildings).</summary>
        Lift = 7,

        /// <summary>⭐ CE-3735 (Water_And_Boats §9d BW-1) — over a boat's side: from a seat down to the water beside the hull, or up from the water to the deck.</summary>
        OverSide = 8,

        /// <summary>⭐ CE-13409 (Vehicle Appearance §6h) — into a vehicle through its door: from where he stands at it to his seat.</summary>
        EnterVehicle = 9,

        /// <summary>⭐ CE-13409 — out of a vehicle through its door: from his seat to the ground beside it.</summary>
        ExitVehicle = 10,
    }

    /// <summary>
    /// Surface type at a waypoint.
    /// </summary>
    public enum SurfaceType : byte
    {
        /// <summary>No specific surface type (generic ground).</summary>
        Generic = 0,

        /// <summary>Paved road.</summary>
        Road = 1,

        /// <summary>Natural terrain (grass, dirt, sand, etc.).</summary>
        Terrain = 2,

        /// <summary>Water surface or underwater.</summary>
        Water = 3,

        /// <summary>Indoor flooring.</summary>
        Indoor = 4,
    }

    /// <summary>
    /// ⭐ <c>CE-3128</c> (R-230) — how much an actor WANTS the road network for one order. The navmesh covers the roads too, so
    /// this is a choice, not a capability: a sneaking unit never uses the roads, a convoy over distance strongly prefers them.
    /// The planner compares walking direct with navmesh → road → navmesh, the road metres weighted by the factor below, and
    /// takes the cheaper. 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §5.2a D1/D3.
    /// </summary>
    public enum RoadUse : byte
    {
        /// <summary>Not set by the order: a vehicle ⇒ <see cref="Prefer"/>, anything else ⇒ <see cref="Neutral"/> (<c>PathRequests.ResolveRoadUse</c>). ⚠ Not "Default" (an IDL keyword) nor "Auto" (IDL enum members share one scope with NavigationBackend.Auto) — this enum is generated into IDL.</summary>
        Unspecified = 0,
        /// <summary>Never use the road network (sneaking, staying off the obvious lines).</summary>
        Never = 1,
        /// <summary>Road metres cost the same as any other: the road wins only when it is genuinely shorter.</summary>
        Neutral = 2,
        /// <summary>Road metres count half.</summary>
        Prefer = 3,
        /// <summary>Road metres count a quarter (a convoy over distance).</summary>
        StronglyPrefer = 4,
        /// <summary>⭐ AQ93 R-4023 — drive IN THE CIVILIAN TRAFFIC: the vehicle is handed to SUMO (a shadow car on SUMO's roads, its
        /// lights and queues) and follows it to the destination; ownership never moves. <c>MoveToExecutor</c> asks
        /// <see cref="NavigationMode.Traffic"/> instead of planning a path.</summary>
        InTraffic = 5,
        /// <summary>⭐ CE-9000 (C-1, R-9000; docs/designs/vehicle-tactics/DESIGN_Road_Convoy.md) — <see cref="InTraffic"/> with its BEACON AND SIREN ON: a convoy's
        /// escort. SUMO drives it as a priority vehicle (blue light: cars ahead give way; red ignored once at the front; approaching junction foes ignored — upstream H17, purely additive); until H17 is synced it is
        /// handed over as an ordinary car.</summary>
        InTrafficPriority = 6,
        /// <summary>⭐ R-11018 — THE NAVMESH FIRST: walk the navmesh; the roads are priced only when the navmesh has no path (or the map has
        /// none), then as <see cref="Neutral"/>. A soldier's default when the order does not say (<c>PathRequests.ResolveRoadUse</c>) — so an
        /// ordinary move never pays a road route. ⚠ APPENDED, and the last value the 3-bit flag field (<c>FlagMaskRoadUse</c>) can carry.</summary>
        NavmeshFirst = 7,
    }

    /// <summary>
    /// Pathfinding backend used to compute a route.
    /// </summary>
    public enum NavigationBackend : byte
    {
        /// <summary>System selects the most appropriate backend automatically.</summary>
        Auto = 0,

        /// <summary>Road-graph Dijkstra over <c>RoadNetworkBlob</c>.</summary>
        NavRoadGraph = 1,

        /// <summary>Navmesh A* via <see cref="INavmeshProvider"/>.</summary>
        Navmesh = 2,

        /// <summary>Hybrid: road-graph for macro routing, navmesh for local correction.</summary>
        Hybrid = 3,

        /// <summary>3-D volumetric pathfinding for aerial/sub-surface agents via <c>IVolumetricPathProvider</c>.</summary>
        Volumetric = 4,

        /// <summary>⭐ <c>CE-13078</c> — a flyer INSIDE buildings: the MoveTo executor writes <see cref="NavigationMode.FlyIndoors"/> (CE-13076: room to room
        /// through open ways, the motion node plans it) and never sends this value on.</summary>
        FlyerIndoors = 5,

        /// <summary>⭐ <c>CE-13142</c> — a PLANE's landing: the MoveTo executor writes <see cref="NavigationMode.Land"/> (the destination is the parking spot, zero = none chosen) and never sends this value on.</summary>
        AirfieldLanding = 6,

        /// <summary>⭐ <c>CE-13163</c> — a plane's drop run: the MoveTo executor writes <see cref="NavigationMode.DropRun"/>.</summary>
        AirdropRun = 7,
    }

    /// <summary>
    /// Reason a pathfinding request failed.  <see cref="NoFailure"/> when the path succeeded.
    /// </summary>
    public enum NavigationFailureReason : byte
    {
        /// <summary>No failure; path was found successfully.</summary>
        NoFailure = 0,

        /// <summary>Destination is not reachable from the origin.</summary>
        Unreachable = 1,

        /// <summary>Solver budget was exceeded before a path was found.</summary>
        Timeout = 2,

        /// <summary>The supplied route handle is invalid or expired.</summary>
        InvalidHandle = 3,

        /// <summary>The backend provider returned an error.</summary>
        ProviderError = 4,
    }

    // ── ECS component structs ────────────────────────────────────────────────

    /// <summary>
    /// CQRS <em>command</em> component — owned by the Brain node.
    /// Written by <c>MoveToExecutor.OnEnter</c>; consumed by the Muscle layer.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <see cref="FinalDestination"/> is a Cartesian <see cref="Vector3"/> (metres, Sim Z-up;
    /// 3D promotion P3D-302). Altitude is carried for fidelity/translators; vehicle steering
    /// remains 2D-projected (§0.2). Geographic conversion is the translator's responsibility,
    /// never the executor's.
    /// </para>
    /// <para>
    /// <see cref="Mode"/> defaults to <see cref="NavigationMode.None"/> for a
    /// zero-initialised struct, so an entity without an active command is
    /// always idle.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavigationIntent)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐⭐ CE-168 (user 2026-12-21: "In scenario, we certainly doesn't want to save derived data"; R-136; DESIGN_Entity_State_Sourcing §3) —
                                          //   runtime (the current move; CE-170 / CE-172): never saved, and ignored in an old file on load. Still recorded and snapshotted. ⛔ was: Default (CE-3299 D7)
    public struct NavigationIntent
    {
        /// <summary>Active navigation mode; <see cref="NavigationMode.None"/> = inactive.</summary>
        public NavigationMode Mode;

        /// <summary>
        /// Behavioural flags for the active navigation command.
        /// Bit 0: AllowReplan. Bit 4: AutoSendPathOnReplan.
        /// Copied from <see cref="MoveToParams.Flags"/> by <c>MoveToExecutor</c>.
        /// </summary>
        public byte Flags;

        /// <summary>
        /// Maximum internal Muscle replans for this command (0 = use
        /// <see cref="NavigationConstants.DefaultMaxReplans"/>).
        /// Copied from <see cref="MoveToParams.MaxReplans"/> by <c>MoveToExecutor</c>.
        /// </summary>
        public byte MaxReplans;

        /// <summary>
        /// When 1, the muscle tier is allowed to drive in reverse to reach the destination.
        /// Written by <c>MoveToExecutor.OnEnter</c> from <see cref="MoveToParams.ReverseAllowed"/>
        /// and applied to <c>NavState.ReverseAllowed</c> by <c>NavigationIntentBridgeSystem</c>.
        /// </summary>
        public byte ReverseAllowed;

        /// <summary>
        /// ⭐⭐ <c>CE-3814</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d) — 1: this move was ORDERED by a superior or an operator, so a man aboard a craft may
        /// leave its deck for the water (an ordered swim). 0 (the default — a SOP's, a reaction's, or an intent nothing marked): he is kept aboard. Written by the BRAIN
        /// (<c>MoveToExecutor.OrderedOffDeckOf</c>), where the behaviour's origin is known; read by <c>PathRequests</c> on whichever node plans. ⭐ In the padding before
        /// <see cref="FinalDestination"/> (the struct's size is unchanged); appended to the DDS descriptor.
        /// </summary>
        public byte OrderedOffDeck;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — 1: this move MAY SWIM — the shore band's water opens to its path. Written by the BRAIN
        /// (<c>MoveToExecutor.MaySwimOf</c>) ONLY when ① the order is an explicit swim / ford order or ② an embark onto a vessel in the water (both say so with
        /// <see cref="NavLayerSelection.WaterModifier"/> on the move's mask), or ③ its goal is IN the water; ④ a man IN the water now is added by <c>PathRequests</c> from his position.
        /// ⛔ Never derived from the order's origin (a mission-plan platoon takes the bridge). ⭐ In the padding before <see cref="FinalDestination"/> (the struct's size is
        /// unchanged); appended to the DDS descriptor (the <see cref="OrderedOffDeck"/> path).
        /// </summary>
        public byte MaySwim;

        /// <summary>Target position in FDP Cartesian metres (Sim Z-up; Z carried, steering 2D-projected).</summary>
        public WorldPoint FinalDestination;

        /// <summary>Desired travel speed (m/s).</summary>
        public float TargetSpeed;

        /// <summary>Distance from <see cref="FinalDestination"/> that counts as arrival (metres).</summary>
        public float ArrivalRadius;

        /// <summary>
        /// Monotonically incremented per new navigation order.
        /// The Muscle layer echoes this value in <see cref="NavigationStatus.IntentId"/>
        /// to allow the Brain to detect stale status reports.
        /// </summary>
        /// <remarks>
        /// <para>
        /// <b>Monotonic-id contract:</b> every call to <c>OnEnter</c> or <c>OnExit</c> in
        /// any navigation executor increments this field before writing the component back.
        /// The increment is also the mechanism used by <c>FollowRouteExecutor</c> to signal
        /// a <em>loop reset</em>: when the route finishes and <c>IsLooped != 0</c>, the
        /// executor increments <c>IntentId</c> again (without changing any other field).
        /// <c>NavigationIntentBridgeSystem</c> detects the new id and resets
        /// <c>NavState.ProgressS</c> to 0, restarting the route from the beginning.
        /// <c>NavigationExecutionSystem</c> detects the new id and resets the
        /// <c>NavigationStatus</c> to <see cref="NavigationResult.InProgress"/>, so the
        /// executor does not see the stale <c>Arrived</c> result from the previous lap.
        /// </para>
        /// <para>
        /// The id wraps at <c>uint.MaxValue + 1 == 0</c> (unchecked arithmetic).  Id 0 is
        /// intentionally valid; the system only checks <em>equality with the last applied
        /// value</em>, so a wrap-around reset is handled correctly.
        /// </para>
        /// </remarks>
        public uint IntentId;

        // BS1-T019: Road-graph target (used when Mode == NavigationMode.RoadGraph).
        /// <summary>Target road-graph node index; populated by <c>FollowRoadGraphExecutor</c>.</summary>
        public int TargetNodeId;

        // BS1-T020: Follow-route fields (used when Mode == NavigationMode.FollowRoute).
        /// <summary>Trajectory pool ID; populated by <c>FollowRouteExecutor</c>.</summary>
        public int TrajectoryId;

        /// <summary>
        /// Route handle allocated by the nav subsystem v2 solver.
        /// 0 = no handle (fire-and-forget mode). Written by <c>MoveToExecutor</c> from
        /// <see cref="MoveToParams.RouteHandle"/> and by <c>PlanRouteExecutor</c>.
        /// </summary>
        public int RouteHandle;

        /// <summary>
        /// Maximum wall-clock time (seconds) the entity is allowed to spend replanning
        /// for this intent. 0 = no time limit (rely on <see cref="MaxReplans"/> only).
        /// Checked by <c>NavigationExecutionSystem</c> before issuing each replan.
        /// Set by <c>MoveToExecutor.OnEnter</c>; defaults to 0 (unlimited).
        /// </summary>
        public float ReplanTimeBudget;

        /// <summary>
        /// ⭐ CE-3026 — the navmesh layer to plan on (copied from <c>MoveToParams.LayerMask</c>); 0 ⇒ the entity's own
        /// layer (<c>NavLayerSelection</c>). Carried so a MoveTo on the vehicle side keeps what the Brain asked for.
        /// </summary>
        public uint LayerMask;

        /// <summary>⭐ CE-3026 — force a backend (0 Auto, 1 NavMesh, 2 RoadGraph, 3 Volumetric), from <c>MoveToParams.BackendForce</c>.</summary>
        public byte BackendForce;

        /// <summary>⭐ Air Ops slice 2 — the Brain releases the aircraft's current Unload / Pickup hold (<see cref="NavigationConstants.FlagBitReleaseHold"/>).</summary>
        public bool ReleaseHold
        {
            readonly get => (Flags & (1 << NavigationConstants.FlagBitReleaseHold)) != 0;
            set => Flags = value ? (byte)(Flags | (1 << NavigationConstants.FlagBitReleaseHold))
                                 : (byte)(Flags & ~(1 << NavigationConstants.FlagBitReleaseHold));
        }

        /// <summary>⭐ CE-3128 — the order's road use, packed in <see cref="Flags"/> bits 5–7 (<see cref="NavigationConstants.FlagShiftRoadUse"/>).</summary>
        public RoadUse RoadUse
        {
            readonly get => NavigationConstants.RoadUseOf(Flags);
            set => Flags = NavigationConstants.WithRoadUse(Flags, value);
        }

        /// <summary>⭐ CE-1035 Q0b — true when <see cref="FinalDestination"/>'s Z is NOT given; read it through
        /// <see cref="NavigationDestination.Of"/>, never directly.</summary>
        public readonly bool OnSurface => (Flags & (1 << NavigationConstants.FlagBitDestinationOnSurface)) != 0;

        /// <summary>
        /// ⭐⭐ <c>CE-2171</c> / Air Ops B1 (DESIGN_Air_Operations §5) — the ROUTE ENTITY a <see cref="NavigationMode.FollowRoute"/> follows,
        /// by its network id (appended; on the wire). The motion side resolves its OWN compiled path from it (<see cref="IRouteSource"/>):
        /// <see cref="TrajectoryId"/> is a LOCAL pool index that never crosses the wire, so on a split cluster it is 0 and the route was
        /// never driven. 0 = none (the local <see cref="TrajectoryId"/> alone, as before).
        /// </summary>
        public int RouteEntityId;

        // ⭐ private + a property (the FieldDump precedent): a public field on this dumped component would move every golden that prints an intent
        private WorldPoint _runwayEnd;

        /// <summary>
        /// ⭐⭐ <c>CE-13136</c> / <c>CE-13137</c> (AF-18; DESIGN_Airfields_And_Runways §16c) — the THRESHOLD the plane starts its take-off roll at, or lands over: it names the runway (within 5 m) and its end at once (appended; on the
        /// wire). (0, 0, 0) = none: the motion node picks the runway and the end, and waits for nobody. Named ⇒ the plane holds for the runway until <see cref="ReleaseHold"/>.
        /// </summary>
        public WorldPoint RunwayEnd { readonly get => _runwayEnd; set => _runwayEnd = value; }
    }

    /// <summary>
    /// CQRS <em>status</em> component — owned by the Muscle node.
    /// Written by <c>NavigationExecutionSystem</c>; observed by <c>MoveToExecutor.Execute</c>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavigationStatus)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct NavigationStatus
    {
        /// <summary>
        /// Echoes the <see cref="NavigationIntent.IntentId"/> being executed.
        /// When <c>IntentId != intent.IntentId</c> the status is stale and must be ignored.
        /// </summary>
        public uint IntentId;

        /// <summary>
        /// Current result of the active navigation command.
        /// Defaults to <see cref="NavigationResult.InProgress"/> for a zero-initialised struct.
        /// </summary>
        public NavigationResult Result;

        /// <summary>
        /// Arc-length progress along the active route (metres from start).
        /// Mirrors <c>NavState.ProgressS</c> written by the Muscle tier so Brain-only nodes
        /// can read route progress via the CQRS feedback channel without querying NavState.
        /// Populated by <c>NavigationExecutionSystem</c>; mapped to the wire by
        /// <c>NavigationStatusEgressTranslator</c> and <c>NavigationStatusIngressTranslator</c>.
        /// </summary>
        public float ProgressS;

        /// <summary>Current execution phase; written by the Muscle tier.</summary>
        public NavigationPhase Phase;

        /// <summary>
        /// The traversal kind of the off-mesh link currently being traversed.
        /// Walk = 0 (no active off-mesh traversal).
        /// Written by <c>OffMeshLinkDetectionSystem</c>.
        /// </summary>
        public TraversalKind CurrentTraversalKind;

        /// <summary>Result code from the most recent failure (InProgress when no failure has occurred).</summary>
        public NavigationResult LastFailureReason;

        /// <summary>Number of times the path has been replanned for the current intent.</summary>
        public ushort ReplanCount;

        /// <summary>Route handle currently being followed; 0 = none.</summary>
        public int RouteHandle;

        /// <summary>Estimated time to arrival (seconds); 0 = unknown.</summary>
        public float EstimatedTimeRemaining;

        /// <summary>Navmesh version observed when the current path was planned.</summary>
        public uint NavmeshVersionObserved;
    }

    // ── Nav subsystem v2 component structs (NAV-P0-T5) ───────────────────────

    /// <summary>
    /// Agent locomotion profile used by the nav solver to select the correct navmesh layer
    /// and compute physically plausible paths.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavAgentProfile)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct NavAgentProfile
    {
        /// <summary>Bitfield of navmesh layers this agent can traverse. 0xFFFFFFFF = all layers.</summary>
        public uint PreferredLayerMask;

        /// <summary>Physical radius of the agent capsule (metres). Used for corridor clearance checks.</summary>
        public float AgentRadius;

        /// <summary>Physical height of the agent capsule (metres).</summary>
        public float AgentHeight;

        /// <summary>Maximum traversable slope angle in degrees.</summary>
        public float MaxSlopeDeg;

        /// <summary>
        /// Locomotion profile: 0 = Wheeled/Ground (default), 4 = Flying (routes via volumetric provider).
        /// </summary>
        public byte MobilityProfile;
    }

    /// <summary>
    /// Muscle-owned runtime state for the active navigation corridor.
    /// Destroyed and recreated each time a new route handle is accepted.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavigationCorridorMuscle)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct NavigationCorridorMuscle
    {
        /// <summary>Handle to the active route in the path registry. 0 = no active route.</summary>
        public int RouteHandle;

        /// <summary>Navmesh version when the current path was planned.</summary>
        public uint NavmeshVersion;

        /// <summary>⭐ <c>CE-4391</c> S-3 (P3-a/b) — the navmesh's tile change sequence this path was planned at (and last checked against); 0 = never judged by tile.
        /// <c>NavigationExecutionSystem</c> compares it to the live sequence each frame — one integer compare — and walks the path's remaining tiles only when it moved.</summary>
        public uint TileSequence { readonly get => _tileSequence; set => _tileSequence = value; }
        // ⚠ private on purpose: the entity dump (and so every scenario golden) lists PUBLIC FIELDS, and a new public field moved 68 goldens (measured, S-5); the bytes are the same either way
        private uint _tileSequence;

        /// <summary>Index of the segment the agent is currently traversing.</summary>
        public int CurrentSegmentIndex;

        /// <summary>Total number of segments in the active path.</summary>
        public int TotalSegmentCount;

        /// <summary>Total arc-length of the planned path (metres).</summary>
        public float TotalDistance;

        /// <summary>Primary backend that produced this path (0=NavMesh, 1=RoadGraph, 2=Volumetric).</summary>
        public byte PrimaryBackend;

        /// <summary>Internal corridor flags (reserved for Muscle use).</summary>
        public byte Flags;

        // 2 bytes of explicit padding.
        private byte _pad0;
        private byte _pad1;
    }

    /// <summary>
    /// A single waypoint in a <see cref="NavigationCorridorPreview"/> buffer.
    /// </summary>
    /// <remarks><b>Size:</b> Vector3 (12) + byte (1) + byte (1) + 2 pad = 16 bytes.</remarks>
    [StructLayout(LayoutKind.Sequential)]
    public struct PreviewWaypoint
    {
        /// <summary>World-space position of the waypoint.</summary>
        public Fdp.Core.WorldPoint Position;   // ⭐ S0 item 8 — a world place (the nested scan found it)

        /// <summary>How the agent traverses the edge leading to this waypoint.</summary>
        public TraversalKind Traversal;

        /// <summary>Surface type at this waypoint.</summary>
        public SurfaceType Surface;

        // 2 bytes of explicit padding.
        private byte _pad0;
        private byte _pad1;
    }

    /// <summary>
    /// Brain-readable look-ahead view of the first 8 waypoints in the active corridor.
    /// Updated by the Muscle tier whenever the corridor advances.
    /// </summary>
    /// <remarks>
    /// <b>Size:</b> uint (4) + int (4) + int (4) + int (4) = 16 bytes header
    /// + 8 x <see cref="PreviewWaypoint"/> (8 x 16 = 128 bytes) = 144 bytes total.
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavigationCorridorPreview)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct NavigationCorridorPreview
    {
        /// <summary>Incremented each time this buffer is refreshed; allows Brain to detect staleness.</summary>
        public uint PreviewVersion;

        /// <summary>Number of valid entries in W0..W7 (0–8).</summary>
        public int WaypointCount;

        /// <summary>Global segment index corresponding to W0 (for stitching into the full corridor).</summary>
        public int GlobalSegmentStart;

        // 4 bytes of explicit padding.
        private int _pad;

        /// <summary>Waypoint 0 (nearest to current position).</summary>
        public PreviewWaypoint W0;
        /// <summary>Waypoint 1.</summary>
        public PreviewWaypoint W1;
        /// <summary>Waypoint 2.</summary>
        public PreviewWaypoint W2;
        /// <summary>Waypoint 3.</summary>
        public PreviewWaypoint W3;
        /// <summary>Waypoint 4.</summary>
        public PreviewWaypoint W4;
        /// <summary>Waypoint 5.</summary>
        public PreviewWaypoint W5;
        /// <summary>Waypoint 6.</summary>
        public PreviewWaypoint W6;
        /// <summary>Waypoint 7 (furthest look-ahead).</summary>
        public PreviewWaypoint W7;
    }

    /// <summary>
    /// Holds a snapshot of full waypoint data fetched from the path registry by
    /// <c>FetchPathDetailsParams</c>. Written by the Muscle tier; read by Brain nodes
    /// that need more than the 8-waypoint preview.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavigationPathDetailsBuffer)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct NavigationPathDetailsBuffer
    {
        /// <summary>Route handle this buffer corresponds to.</summary>
        public int RouteHandle;

        /// <summary>Replan count at the time of the fetch (for staleness detection).</summary>
        public ushort ReplanCountAtFetch;

        /// <summary>Total number of waypoints in the fetched path.</summary>
        public ushort WaypointCount;

        /// <summary>Total arc-length of the fetched path (metres).</summary>
        public float TotalDistance;
    }

    /// <summary>
    /// Tag component indicating this entity is managed by the Detour crowd simulation.
    /// Presence of this component opts the entity into crowd-avoidance updates.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CrowdAgent)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct CrowdAgent
    {
    }
}
