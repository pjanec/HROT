using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Road;
using CarKinem.Trajectory;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Navigation.Systems
{
    /// <summary>
    /// Simulation-phase system that resolves pending <see cref="PathfindingRequestEvent"/>s
    /// accumulated from the event bus using a node-graph Dijkstra search over the
    /// supplied <see cref="RoadNetworkBlob"/>, or an injected <see cref="INavmeshProvider"/>
    /// / <see cref="IVolumetricPathProvider"/> when the request calls for it.
    ///
    /// <para><b>Execution context:</b> runs inside <see cref="Modules.NavigationSolverModule"/> at
    /// 10 Hz on a background thread (SoD snapshot).  Results are published back as
    /// <see cref="PathfindingResultEvent"/> via <see cref="IEntityCommandBuffer"/> and
    /// materialized on the main thread by <c>PathfindingResultMaterializationSystem</c>.</para>
    ///
    /// <para><b>Empty / default network:</b>
    /// If <see cref="RoadNetworkBlob.Nodes"/> is not created or has no nodes, every
    /// road-graph request returns <see cref="PathfindingResultEvent.IsReachable"/> = <c>false</c>.</para>
    ///
    /// <para><b>Budget:</b> at most <see cref="PathfindingBatchData.DefaultCapacity"/> requests
    /// are processed per tick; excess requests are dropped (oldest-evict ring-buffer semantics).</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.Simulation)]
    [TickMode(TickPolicy.WhenTimeAdvances)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public class PathfindingSolverSystem : IEcsModuleSystem
    {
        /// <summary>
        /// Fallback road graph supplied at construction. ⛔ Not the source of truth — see
        /// <see cref="_activeRoadNetwork"/>. Kept so a caller that never publishes the singleton
        /// (unit rails, a host with a statically supplied graph) behaves exactly as before.
        /// </summary>
        private readonly RoadNetworkBlob        _roadNetwork;

        /// <summary>
        /// ⭐⭐ The graph used by THIS tick, refreshed from the <see cref="ZoneEnvironmentData"/>
        /// singleton at the top of <see cref="Execute"/>.
        /// <para>
        /// ⛔ The blob must NOT be captured once in the constructor: the terrain loader publishes a new
        /// <c>ZoneEnvironmentData</c> when terrain or a zone loads, and a constructor-captured copy makes
        /// that swap reach <c>CarKinematicsSystem</c> (which already re-reads per tick) while silently
        /// doing nothing for pathfinding — vehicles would drive the new roads while routes were still
        /// planned over the old ones, with no error anywhere.
        /// </para>
        /// 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §5.4 (R2).
        /// </summary>
        [Fdp.Core.WorldDerived("road network resolved every Execute from singleton/holder")]
        private RoadNetworkBlob                 _activeRoadNetwork;

        /// <summary>
        /// Optional thread-safe carrier of the current graph, used on execution paths where the ECS
        /// singleton is unreachable (a background module receives a snapshot view, and
        /// <c>ISimulationView</c> has no singleton API). <c>null</c> on hosts that never swap.
        /// </summary>
        private readonly RoadNetworkHolder?     _roadNetworkHolder;

        private readonly TrajectoryPoolManager  _trajectoryPool;
        private readonly INavmeshProvider?      _navmesh;
        private Fdp.Toolkit.Terrain.DoorStates? _doors;   // ⭐ R-219 — this solver tick's view of the doors
        private readonly IVolumetricPathProvider? _volumetric;

        // MobilityProfile byte value for Flying entities (section 5.1).
        private const byte MobilityProfileFlying = 4;
        /// <summary>⭐ CE-3736 (§9d BW-3) — how far (m) a man in the water looks for the bank he walks out on, and an end in the water for the bank he walks in from.</summary>
        public const float BankSearchM = 150f;

        // Maximum waypoints a navmesh / volumetric path may produce per request.
        private const int MaxNavWaypoints = 128;

        /// <summary>⭐ CE-3128 — the ground route planner (reused buffers: one per solver, R-220). CE-2059's "the route ends at
        /// the requested point" is its egress leg.</summary>
        private readonly RoutePlanner _planner = new();
        [Fdp.Core.WorldDerived("scratch reused per request")]
        private readonly List<Vector3> _roundedPoints = new();      // ⭐ CE-3029 — CornerRounding's output, reused per request
        private readonly List<Vector3> _deckPoints = new();         // ⭐ CE-3879 — DeckApproach's output, reused per request
        private readonly List<Vector3> _bayPoints = new();          // ⭐ CE-13446 B-7 — BayTurnIn's output, reused per request
        /// <summary>⭐ CE-13446 — a parking car's roll past its arrival (m): 📐 pl-open-lot, at 1.5 m/s the hull stopped 0.54 m past a path that ended on the bay's centre.</summary>
        private const float BayStopShortM = 0.35f;
        private readonly List<Vector3> _bayPrefix = new(), _bayRounded = new();   // ⭐ CE-13446 B-7 — the path into the aisle, rounded
        private readonly List<byte> _bayRoundedTraversals = new();
        /// <summary>⭐ CE-13446 B-7 — the open-lot bay whose centre <paramref name="end"/> is (within 0.6 m), or null. Few bays: a plain loop, no allocation.</summary>
        private static Fdp.Toolkit.Terrain.TerrainBay? BayAt(Fdp.Toolkit.Terrain.TerrainWorld world, Vector3 end)
        {
            var lots = Fdp.Toolkit.Terrain.OpenLots.Of(world);
            var at = new Vector2(end.X, end.Y);
            for (int l = 0; l < lots.Count; l++)
            {
                var bays = lots[l].Bays;
                for (int b = 0; b < bays.Length; b++)
                    if (Vector2.DistanceSquared(bays[b].Centre, at) < 0.36f) return bays[b];
            }
            return null;
        }
        private readonly List<byte> _deckTraversals = new();
        private readonly List<DeckApproach.Ramp> _deckRamps = new();
        private Fdp.Toolkit.Terrain.TerrainWorld? _deckRampsOf;     // the world _deckRamps was read from (an immutable world: re-read only when it is replaced)
        /// <summary>⭐ CE-3879 — the straight run before a deck's near ramp is the hull's turn radius plus this (m).</summary>
        private const float DeckApproachSlackM = 2f;
        /// <summary>⭐ CE-3879 — an approach point counts as drivable when it projects onto the vehicle's mesh within this (m).</summary>
        private const float DeckApproachOpenM = 1f;

        private List<DeckApproach.Ramp> DeckRampsOf(Fdp.Toolkit.Terrain.TerrainWorld terrain)
        {
            if (!ReferenceEquals(terrain, _deckRampsOf)) { DeckApproach.Of(terrain, _deckRamps); _deckRampsOf = terrain; }
            return _deckRamps;
        }
        [Fdp.Core.WorldDerived("scratch reused per request")]
        private readonly List<byte> _roundedTraversals = new();

        /// <summary>
        /// Initialises the solver with the road network and trajectory pool.
        /// </summary>
        /// <param name="roadNetwork">
        ///   Static road graph. Pass <c>default</c> (empty blob) for maps without roads.
        /// </param>
        /// <param name="trajectoryPool">
        ///   Shared trajectory pool.  Must not be <c>null</c>.
        /// </param>
        /// <param name="navmesh">Optional navmesh provider for ground-based path queries.</param>
        /// <param name="volumetric">Optional volumetric provider for flying entities.</param>
        /// <param name="roadNetworkHolder">
        ///   Optional live carrier of the road graph, for hosts whose execution path cannot reach the
        ///   <c>ZoneEnvironmentData</c> singleton (background/SoD modules). When supplied it is read
        ///   every tick and preferred over <paramref name="roadNetwork"/>.
        /// </param>
        public PathfindingSolverSystem(
            RoadNetworkBlob          roadNetwork,
            TrajectoryPoolManager    trajectoryPool,
            INavmeshProvider?        navmesh     = null,
            IVolumetricPathProvider? volumetric  = null,
            RoadNetworkHolder?       roadNetworkHolder = null)
        {
            _roadNetwork        = roadNetwork;
            _activeRoadNetwork  = roadNetwork;
            _roadNetworkHolder  = roadNetworkHolder;
            _trajectoryPool = trajectoryPool ?? throw new ArgumentNullException(nameof(trajectoryPool));
            _navmesh        = navmesh;
            _volumetric     = volumetric;
        }

        /// <inheritdoc/>
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            // ⭐⭐ R2 — resolve the road graph EVERY tick so a terrain/zone load is observed, instead of
            //   using a blob frozen at construction.
            //
            // ⚠ The order below is forced by a measured constraint, not preference. ISimulationView
            //   exposes NO singleton API; CarKinematicsSystem reads singletons by downcasting the view
            //   to EntityRepository and THROWING when it is not one, which is safe only for a
            //   Synchronous module. This system's own module is SlowBackground (SoD snapshot), so that
            //   downcast legitimately fails there and must degrade, never throw.
            //   📄 DESIGN_Terrain_Zones_And_Assets.md §5.4 — the "a holder becomes necessary" branch.
            if (view is EntityRepository repo && repo.HasSingleton<ZoneEnvironmentData>())
            {
                // Live world, main thread: the swap happens here too, so no reader can be interrupted.
                _activeRoadNetwork = repo.GetSingleton<ZoneEnvironmentData>().RoadNetwork;
                Solve(view, deltaTime);
                return;
            }

            if (_roadNetworkHolder != null)
            {
                // ⭐⭐ C6 — BACKGROUND path: hold a LEASE for the whole traversal. A bare read would give
                //   us a struct of NativeArrays whose memory a concurrent Publish is free to release
                //   mid-walk; the lease keeps the retired generation alive until we are out of it.
                //   ⛔ Do NOT "simplify" this to `_roadNetworkHolder.Current` — that is the use-after-free.
                using var lease = _roadNetworkHolder.Borrow();
                _activeRoadNetwork = lease.Value;
                Solve(view, deltaTime);
                return;
            }

            _activeRoadNetwork = _roadNetwork;   // static host that never publishes
            Solve(view, deltaTime);
        }

        /// <summary>
        /// The tick proper, with <see cref="_activeRoadNetwork"/> already resolved and — on the background
        /// path — pinned by a lease held by the caller for this whole call.
        /// </summary>
        private void Solve(ISimulationView view, float deltaTime)
        {
            // Read all accumulated request events since the last solver tick.
            var requests = view.ReadEvents<PathfindingRequestEvent>();
            _view = view;   // ⭐ CE-16000 — a request in a vehicle's frame names the vehicle

            // ⭐ CE-11076 ② — requests carried from an older timeline (a load, a preview Stop) name entities of a world that is gone
            if (_carriedEpoch != Fdp.ModuleHost.Abstractions.ModuleRunContext.TimelineEpoch)
            {
                _carried.Clear();
                _carriedEpoch = Fdp.ModuleHost.Abstractions.ModuleRunContext.TimelineEpoch;
            }
            if (requests.IsEmpty && _carried.Count == 0) return;

            var cmd = view.GetCommandBuffer();

            // ⭐ R-219 — the doors as THIS view sees them (on a background module: its snapshot), once per solver tick, so every
            //   path in the batch is planned against the same door states — never a live value written mid-batch.
            _doors = Fdp.Toolkit.Terrain.DoorStates.Of(view);
            _terrain = view is EntityRepository terrainRepo && terrainRepo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() ? terrainRepo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>() : null;
            _planner.World = Fdp.Toolkit.World.WorldQuery.Of(view);   // ⭐ CE-1034 H3 — road legs and access points on the real ground
            _planner.Terrain = _terrain;   // ⭐ CE-3845 (VW-13) — the water the road segments cross

            // ⭐⭐ CE-11076 ② — the run's own wall budget (ModuleRunContext, half the host's timeout; 0 on a stepped frame = answer all): the
            //   requests carried from the last run first, then this run's, in order; once the budget is spent the rest is CARRIED to the next run,
            //   never dropped. 📐 stechovice-battle live: one unreachable request cost 80–270 ms (the A* runs to its cap), so an unbounded run timed
            //   out 64 times in 3 min and the host discarded every answer it had made. ⛔ Before: at most DefaultCapacity (256) a tick, the rest dropped.
            double budgetMs = Fdp.ModuleHost.Abstractions.ModuleRunContext.WallBudgetMs;
            long started = budgetMs > 0 ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;

            int answered = 0;
            for (; answered < _carried.Count; answered++)
            {
                if (OverBudget(budgetMs, started)) break;
                Answer(cmd, _carried[answered]);
            }
            if (answered > 0) _carried.RemoveRange(0, answered);

            for (int i = 0; i < requests.Length; i++)
            {
                if (OverBudget(budgetMs, started)) _carried.Add(requests[i]);
                else Answer(cmd, in requests[i]);
            }
        }

        /// <summary>⭐ CE-11076 — requests read but not yet answered, oldest first (grown, never shrunk: no garbage once warm).</summary>
        [Fdp.Core.WorldDerived("requests the solver read and will answer next run; dropped on a new timeline")]
        private readonly List<PathfindingRequestEvent> _carried = new();
        [Fdp.Core.WorldDerived("the timeline the carried requests belong to")]
        private int _carriedEpoch;

        /// <summary>⭐ CE-11076 — requests waiting for the next run (rails, diagnostics).</summary>
        public int CarriedCount => _carried.Count;

        private static bool OverBudget(double budgetMs, long started)
            => budgetMs > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds >= budgetMs;

        private void Answer(Fdp.Interfaces.IEntityCommandBuffer cmd, in PathfindingRequestEvent req)
        {
            // Allocate or echo the route handle.
            int handle = req.RouteHandle == 0
                ? NavigationHandleAllocator.Allocate()
                : req.RouteHandle;

            cmd.PublishEvent(ResolveRequest(in req, handle));
        }

        // ── Backend selection ────────────────────────────────────────────────────

        /// <summary>
        /// ⭐ CE-3128 (§5.2a) — flying goes to the volumetric provider; everything on the ground goes to the ONE route planner,
        /// which takes the road network on COST from the request's <see cref="PathfindingRequestEvent.RoadUse"/> (R-230). ⛔ The
        /// former "both ends within 500 m of a road node ⇒ road graph, one end ⇒ Hybrid" heuristic and the Phase-1 Hybrid (the
        /// road graph end to end, re-tagged) are gone with it.
        /// </summary>
        private PathfindingResultEvent ResolveRequest(in PathfindingRequestEvent req, int handle)
        {
            bool volumetric = req.BackendForce == NavigationBackend.Volumetric
                           || (req.BackendForce == NavigationBackend.Auto && req.MobilityProfile == MobilityProfileFlying);
            if (volumetric && _volumetric != null)
                return SolveVolumetric(in req, handle);
            return SolveGround(in req, handle);
        }

        /// <summary>⭐ CE-3753 — how far above the still water a VEHICLE's start must be to stand on a deck over it (m); at the surface or below it is in the water.</summary>
        private const float DeckClearanceM = Fdp.Toolkit.Terrain.Swim.DeckClearanceM;   // ⭐ CE-3824 — the one value (Swim.InTheWater)

        // ── Ground: navmesh, road graph, or the splice — one planner ─────────────────────

        private Fdp.Toolkit.Terrain.TerrainWorld? _terrain;

        private PathfindingResultEvent SolveGround(in PathfindingRequestEvent req, int handle)
        {
            // ⭐ CE-4391 S-3 (P3-e) — whoever stands inside a COLLAPSED building is a casualty: no path is planned from there (a request still in flight when the building fell
            //   is answered unreachable at once — never a crash on a start polygon that is gone, never a replan loop)
            uint tileSequence = _navmesh is INavmeshTileVersions tiles ? tiles.ChangeSequence : 0u;   // ⭐ CE-4391 S-3 — read BEFORE planning: a swap mid-plan reads as stale, never as fresh
            if (req.FrameId != 0) return SolveInFrame(in req, handle);   // ⭐ CE-16000 — both ends are in a vehicle's frame
            if (_doors?.Damage is { CollapsedCount: > 0 } collapsed && _terrain != null && collapsed.InsideCollapsed(_terrain, req.Start))
                return Unreachable(in req, handle, NavigationBackend.Navmesh, tileSequence);
            if (_doors?.Frames is { Count: > 0 } frames && SolveOnFrame(in req, handle, frames, out var onFrame)) return onFrame;   // ⭐ CE-3620 (E2) — a path inside a moving building
            if (_doors?.Frames is { Count: > 0 } leaving && TryLeaveFrame(in req, handle, leaving, tileSequence, out var left)) return left;   // ⭐ CE-5074 (R-5087) — out of a STOPPED moving building by its cheapest open door
            // ⭐⭐ CE-3812 — and never OVERBOARD by accident: a man on a deck whose move nobody ordered (KeepAboard), sent to a point in the water on no deck (a cover or
            //   spread point computed beside the craft), is not sent through the bank — unreachable, he stays. Ashore, or ORDERED into the water (BW-3), as before.
            //   📐 measured (nv-well-firefight): 4 m beside the LCM's well ⇒ out over the bow and into the sea.
            if (req.KeepAboard != 0 && NavLayerSelection.IsPerson((uint)req.NavLayerMask) && OverboardGoal(_doors?.Frames, req.End))
                return Unreachable(in req, handle, NavigationBackend.Navmesh, tileSequence);
            // ⭐⭐ CE-3736 (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9d BW-3) — A MAN'S PATH MAY BEGIN OR END IN THE WATER: the ground mesh has no water
            //   cells, so the route is planned from the BANK nearest his start (he swims or wades straight to it) and to the bank nearest an end in the water (he
            //   walks in from it — ordered to swim, or to board a boat); the water legs are prepended / appended. The swim rule (Swim) does the rest.
            uint mask = req.NavLayerMask != 0 ? (uint)req.NavLayerMask : 0xFFFFFFFFu;
            // ⭐⭐ CE-3824 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — a PERSON's move that MAY SWIM plans with the shore band's water OPEN (its own include on the
            //   filter); every other request keeps it closed — a mission-plan move takes the bridge. ⭐ The bank splice below still projects with the water CLOSED (it looks for the BANK).
            // ⭐⭐ CE-3842 (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-5a) — and a VEHICLE's ordered move (its mask carries a water band): the order reaches its filter, which opens a ford
            //   its band allows (WaterCrossing.Opens). ⛔ Before, a vehicle's MaySwim was dropped here and a ford order never reached the filter.
            uint planMask = req.MaySwim != 0 && (NavLayerSelection.IsPerson(mask) || NavLayerSelection.BandOf(mask) != 0) ? mask | NavLayerSelection.WaterModifier : mask;
            Vector3 start = req.Start, end = req.End;
            bool swimIn = false, swimOut = false;
            // ⭐ CE-3743 — "a man" by the request's mask (NavLayerSelection.IsPerson), as production builds it: 📐 the MobilityProfile gate never fired live (no writer)
            if (_terrain != null && _navmesh != null && Fdp.Toolkit.Terrain.TerrainWater.Of(_terrain) is { Any: true } water)
            {
                // ⭐ CE-3753 (Vehicles_With_Decks H-12 — "a jeep drives the same two legs") — a START in the water is a man swimming OR anything standing on a deck
                //   over it (a jeep in a landing craft's well): planned from the bank, the leg to it prepended. A boat never asks this planner (its intent is direct).
                var at = new Vector2(start.X, start.Y);
                // ⭐ CE-3824 — a man standing on a DECK over the water plans as before the band existed: by the bank leg when his move may leave the deck, ⛔ never with the water open
                //   (the band's surface lies a hand's breadth under a beached craft's deck: a start snapped onto it walked a man off the deck through its wall — nv-board-and-stand)
                bool onDeck = water.Contains(at) && OnDeckOverWater(water, start);
                if (onDeck) planMask = mask;
                // ⭐⭐ CE-3831 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R7, S-6) — THE SPLICE IS RETIRED INSIDE THE SHORE BAND: a man IN the band's water, or a goal in
                //   it, is planned on the infantry mesh (the band's water is in it — the search picks his landing, a quay by its shore link, a ramp's lip round a cut hull); a move that
                //   may not swim simply finds no way into the water (KeepAboard, a mission-plan move). The bank leg (CE-3736) stays for anything standing on a DECK over the water (a
                //   jeep in a landing craft's well — CE-3753 — or a man whose move may leave the deck) and for water OUTSIDE the band, until S-5 (§8) plans the open sea.
                //   ⛔ SUPERSEDED: S-2's start half and S-3's end half (CE-3826, CE-3829), which kept the splice for a start / end in the band that the mesh did not reach.
                // ⭐⭐ CE-3866 (S-5, §8.2) — a swimmer OUT OF THE BAND (the open sea), or a swim whose goal is out there, is planned by the open-sea legs: a marched leg over
                //   open water (WaterRoute) to the band's entry, the band's plan, and out again. The bank leg stays for a deck over the water and a move that may not swim.
                // ⭐⭐ CE-3874 (A-4) — an amphibian ON a craft's deck over the water with the ramp DOWN leaves by it: a straight leg out over the ramp, then the open sea's legs
                if (onDeck && Floater(mask) && TryDeckExit(water, start, out var off))
                    return SolveOpenSea(in req, handle, water, planMask, off, end, true, water.Contains(new Vector2(end.X, end.Y)) && !InBand(mask, end), tileSequence, off);
                // ⭐⭐ CE-3870 (A-3, VW-12) — and an AMPHIBIAN (band Floats): the same legs, on WaterRoute's Amphibian class (no order needed, VW-6a)
                if (!onDeck && GoesToSea(mask, planMask))
                {
                    bool startOpen = water.Contains(at) && (Floater(mask) || StartsOverWater(in req, water, start)) && !InBand(mask, start);
                    bool endOpen = water.Contains(new Vector2(end.X, end.Y)) && !InBand(mask, end);
                    if (startOpen || endOpen) return SolveOpenSea(in req, handle, water, planMask, start, end, startOpen, endOpen, tileSequence);
                }
                if (water.Contains(at) && StartsOverWater(in req, water, start) && (onDeck || !InBand(mask, start))
                    && _navmesh.ProjectNear(start, BankSearchM, out var outBank, mask)) { start = outBank; swimOut = true; }
                // an END in the water: only a man walks / swims in (ordered to swim, or to board a boat) — a vehicle never drives into the water; inside the band: the mesh
                if (NavLayerSelection.IsPerson((uint)req.NavLayerMask) && water.Contains(new Vector2(end.X, end.Y)) && !InBand(mask, end)
                    && _navmesh.ProjectNear(end, BankSearchM, out var inBank, mask)) { end = inBank; swimIn = true; }
            }
            var query = new RouteQuery(start, end, req.RoadUse, req.BackendForce, planMask);
            var backend = _planner.Plan(in query, in _activeRoadNetwork, _navmesh, _doors, out float distance);
            // ⭐⭐ CE-3866 (§8.2 ③, R8) — a man who may swim whose plan does not reach: two bands with open sea between them — out of the one, over the water, into the other
            if ((backend == null || !Arrives(end)) && GoesToSea(mask, planMask) && !swimIn && !swimOut
                && _terrain != null && _navmesh != null && Fdp.Toolkit.Terrain.TerrainWater.Of(_terrain) is { Any: true } sea)
            {
                if (TrySolveBetweenBands(in req, handle, sea, planMask, start, end, tileSequence, out var between)) return between;
                backend = _planner.Plan(in query, in _activeRoadNetwork, _navmesh, _doors, out distance);   // the probes reused the planner's buffers
            }
            if (backend == null)
            {
                var failed = req.BackendForce == NavigationBackend.NavRoadGraph || _navmesh == null
                    ? NavigationBackend.NavRoadGraph : NavigationBackend.Navmesh;
                return Unreachable(in req, handle, failed, failed == NavigationBackend.NavRoadGraph ? 0u : tileSequence);
            }

            IReadOnlyList<Vector3> points = _planner.Points;
            byte[]? traversals = _planner.TraversalsOrNull();
            // ⭐⭐ CE-3879 (fixes CE-4697; DESIGN_Bridge_Laying §12f row 13) — a vehicle's path over a laid / placed span runs along the deck's axis, with a
            //   straight approach before its near ramp, so the hull is in line before it climbs (the corner rounding below rounds into that approach)
            if (req.TurnRadius > 0f && _terrain != null && _terrain.HasObstacleDecks && DeckRampsOf(_terrain) is { Count: > 0 } ramps)
            {
                uint openMask = query.LayerMask & ~NavLayerSelection.WaterModifier;
                if (DeckApproach.Apply(points, traversals, ramps, req.TurnRadius + DeckApproachSlackM,
                        _navmesh == null ? null : p => _navmesh.ProjectNear(p, DeckApproachOpenM, out _, openMask), _deckPoints, _deckTraversals) > 0)
                {
                    points = _deckPoints;
                    traversals = traversals != null ? _deckTraversals.ToArray() : null;
                }
            }
            // ⭐⭐ CE-3029 / R-3006 (§5.2b) — a vehicle's corners are rounded for its turn radius, here at the one choke point every
            //   ground path passes (NOT inside RoutePlanner: the danger solve plans on it too, §5.2a D7).
            // ⭐ CE-3867 — but never a shallow forder's path through water (band 1, ≤ 0.3 m): his corridor there is about a cell wide, and the arc takes him out of it
            if (req.TurnRadius > 0f && !(NavLayerSelection.BandOf(mask) == 1 && WaterLegs(_terrain, AsArray(points)) != null)
                && CornerRounding.Round(points, traversals, req.TurnRadius, _navmesh, query.LayerMask & ~NavLayerSelection.WaterModifier, _roundedPoints, _roundedTraversals) > 0)   // ⭐ CE-3842 (VW-6b) — rounding never opens vehicle water
            {
                points = _roundedPoints;
                traversals = traversals != null ? _roundedTraversals.ToArray() : null;
                distance = 0f;
                for (int k = 1; k < points.Count; k++)
                    distance += Vector2.Distance(new Vector2(points[k - 1].X, points[k - 1].Y), new Vector2(points[k].X, points[k].Y));
            }
            // ⭐⭐ CE-13446 B-7 (Pattern of Life §8.5 G4; STEER B-7) — a vehicle's path that ENDS IN AN OPEN-LOT BAY ends with the turn-in curve: along the aisle to a set-up point,
            //   one arc at its turn radius onto the bay's axis, straight in. 📐 pl-open-lot: without it the car reached the bay 60–90° off its axis (the approach is 5.5 m out, under a
            //   car's quarter turn). AFTER the corner rounding: 📐 before it, the rounding replaced the set-up and the arc with a 2 m curve at the bay's mouth (live PathTrace). The turn-in's own lead (2r + 2 m of aisle) lets the hull settle along the aisle after whatever corner brings it there.
            if (req.TurnRadius > 0f && _terrain != null && BayAt(_terrain, req.End) is { } bay)
            {
                uint openMask = query.LayerMask & ~NavLayerSelection.WaterModifier;
                if (BayTurnIn.Apply(points, bay.Centre, bay.Axis, Fdp.Toolkit.Terrain.OpenLots.BayDepth, req.TurnRadius,
                        _navmesh == null ? null : p => _navmesh.ProjectNear(p, DeckApproachOpenM, out _, openMask), _bayPoints, Fdp.Toolkit.Terrain.OpenLots.AisleWidth, BayStopShortM) > 0)
                {
                    int kept = 0;
                    while (kept < _bayPoints.Count && kept < points.Count && _bayPoints[kept] == points[kept]) kept++;
                    // ⭐ the corner INTO the aisle rounded (only it: the arc stays as drawn) — 📐 zz one car: turning square onto the aisle the hull overshot 3.6 m past it,
                    //   its progress jumped onto the arc and it cut straight for the bay at 135°
                    int arcStart = kept + 1;   // the lead point is `kept`, the arc begins at the next
                    _bayPrefix.Clear();
                    for (int k = 0; k <= arcStart && k < _bayPoints.Count; k++) _bayPrefix.Add(_bayPoints[k]);
                    if (CornerRounding.Round(_bayPrefix, null, req.TurnRadius, _navmesh, query.LayerMask & ~NavLayerSelection.WaterModifier, _bayRounded, _bayRoundedTraversals) > 0)
                    {
                        for (int k = arcStart + 1; k < _bayPoints.Count; k++) _bayRounded.Add(_bayPoints[k]);
                        _bayPoints.Clear(); _bayPoints.AddRange(_bayRounded);
                        kept = 0;
                        while (kept < _bayPoints.Count && kept < points.Count && _bayPoints[kept] == points[kept]) kept++;
                    }
                    if (traversals != null)
                    {
                        var widened = new byte[_bayPoints.Count];   // the turn-in is driven: Walk = 0
                        System.Array.Copy(traversals, 0, widened, 0, System.Math.Min(kept, traversals.Length));
                        traversals = widened;
                    }
                    Fdp.Core.Logging.FdpLog<PathfindingSolverSystem>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                        $"[Nav] into the bay at ({bay.Centre.X:0.0}, {bay.Centre.Y:0.0}) by the turn-in — set-up ({_bayPoints[kept].X:0.0}, {_bayPoints[kept].Y:0.0}), r {req.TurnRadius:0.0}"));   // cold: once per solve
                    points = _bayPoints;
                    distance = 0f;
                    for (int k = 1; k < points.Count; k++)
                        distance += Vector2.Distance(new Vector2(points[k - 1].X, points[k - 1].Y), new Vector2(points[k].X, points[k].Y));
                }
            }
            int head = swimOut ? 1 : 0, tail = swimIn ? 1 : 0;
            var positions = new Vector3[points.Count + head + tail];
            for (int k = 0; k < points.Count; k++) positions[k + head] = points[k];
            if (swimOut) { positions[0] = req.Start; distance += Vector2.Distance(new Vector2(req.Start.X, req.Start.Y), new Vector2(start.X, start.Y)); }
            if (swimIn) { positions[^1] = req.End; distance += Vector2.Distance(new Vector2(req.End.X, req.End.Y), new Vector2(end.X, end.Y)); }
            if (traversals != null && head + tail > 0)
            {
                var widened = new byte[positions.Length];   // the water legs are walked (swum): Walk = 0
                System.Array.Copy(traversals, 0, widened, head, traversals.Length);
                traversals = widened;
            }
            _trajectoryPool.RegisterTrajectoryWithKey(positions, handle, traversals, WaterLegs(_terrain, positions));   // ⭐ CE-3824 (R4) — each leg's surface: Water where it enters or runs in water

            return new PathfindingResultEvent
            {
                RequestId            = req.RequestId,
                IsReachable          = true,
                TotalDistanceMeters  = distance,
                RouteHandle          = handle,
                SourceNodeId         = req.SourceNodeId,
                NavmeshVersionAtPlan = _navmesh != null && backend != NavigationBackend.NavRoadGraph ? (int)_navmesh.QueryVersion() : 0,
                PrimaryBackend       = backend.Value,
                FailureReason        = NavigationFailureReason.NoFailure,
                TileSequenceAtPlan   = backend == NavigationBackend.NavRoadGraph ? 0u : tileSequence,
            };
        }

        // ── ⭐⭐ CE-3866 (S-5, 📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §8.2 ② ③ ⑩) — the open sea ─────────────────────────────

        /// <summary>The march step (m) along the line to the shore band (§8.2 ②).</summary>
        public const float MarchStepM = 10f;

        /// <summary>How far (m) past the band's first hit the entry point lies.</summary>
        public const float InnerMarginM = 10f;

        /// <summary>⭐ CE-3870 — a vehicle that floats (an amphibian).</summary>
        private static bool Floater(uint mask) => !NavLayerSelection.IsPerson(mask) && NavLayerSelection.BandOf(mask) == WaterCrossing.Floats;

        /// <summary>⭐ CE-3866 / CE-3870 — whether this move may be planned over the open sea: a person whose move may swim, or an amphibian.</summary>
        private static bool GoesToSea(uint mask, uint planMask) => Floater(mask) || (NavLayerSelection.IsPerson(mask) && NavLayerSelection.MaySwim(planMask));

        /// <summary>A plan "arrives" when its last point lies this near (m, in plan) the goal.</summary>
        private const float ArriveToleranceM = 3f;

        private readonly WaterRouteScratch _waterScratch = new();
        private readonly List<Vector2> _waterPoints = new();
        private readonly List<Vector3> _open = new();

        private static Vector3[] AsArray(IReadOnlyList<Vector3> points)
        {
            var a = new Vector3[points.Count];
            for (int i = 0; i < a.Length; i++) a[i] = points[i];
            return a;
        }

        private bool Arrives(Vector3 goal)
            => _planner.Points.Count > 0 && Vector2.Distance(Flat(_planner.Points[^1]), Flat(goal)) <= ArriveToleranceM;

        private static Vector2 Flat(Vector3 p) => new(p.X, p.Y);

        private bool BandPlanReaches(Vector3 from, Vector3 to, uint mask, RoadUse roadUse, NavigationBackend force)
        {
            var q = new RouteQuery(from, to, roadUse, force, mask);
            return _planner.Plan(in q, in _activeRoadNetwork, _navmesh, _doors, out _) != null && Arrives(to);
        }

        /// <summary>
        /// ⭐ §8.2 ② — marched from <paramref name="from"/> (out of the band) toward <paramref name="toward"/> every <see cref="MarchStepM"/>: the first point on the band (then
        /// <see cref="InnerMarginM"/> further along) from which the band's plan reaches <paramref name="mustReach"/>; a band that does not is passed (an island, a headland).
        /// </summary>
        private bool MarchToBand(Vector3 from, Vector3 toward, Vector3 mustReach, uint mask, Fdp.Toolkit.Terrain.TerrainWater water,
                                 in PathfindingRequestEvent req, out Vector3 entry)
        {
            entry = default;
            var a = Flat(from); var d = Flat(toward) - a;
            float len = d.Length();
            if (len < 0.01f) return false;
            d /= len;
            bool skipping = false;
            for (float s = 0f; s <= len; s += MarchStepM)
            {
                var p = a + d * s;
                float level = water.LevelAt(_terrain!, p);
                var at = new Vector3(p.X, p.Y, float.IsNaN(level) ? toward.Z : level);
                bool on = InBand(mask, at);
                if (!on) { skipping = false; continue; }
                if (skipping) continue;
                var inner = p + d * InnerMarginM;
                var q = new Vector3(inner.X, inner.Y, at.Z);
                if (!InBand(mask, q)) q = at;
                if (_navmesh!.ProjectNear(q, OnBandSnapM, out var onMesh, BandProbeMask(mask))) q = onMesh;
                if (BandPlanReaches(q, mustReach, mask, req.RoadUse, req.BackendForce)) { entry = q; return true; }
                skipping = true;
            }
            return false;
        }

        /// <summary>⭐ §8.2 ⑩ — a leg over open water by terrain's <see cref="WaterRoute"/> (the one open-sea planner; a swimmer: no draught; an amphibian: <see cref="NavalClasses"/>.Amphibian), appended to <see cref="_open"/> without its
        /// first point; no route (both ends already in the same cell, or none) ⇒ the straight leg.</summary>
        private void AppendWaterLeg(Vector3 from, Vector3 to, uint mask, Fdp.Toolkit.Terrain.TerrainWater water)
        {
            float draught = Floater(mask) ? NavalClasses.AmphibianDraughtM : 0f, clearance = Floater(mask) ? NavalClasses.AmphibianClearanceM : 0f;
            if (WaterRoute.Plan(Fdp.Toolkit.Terrain.TerrainWaterGrid.Of(_terrain!), Flat(from), Flat(to), draught, clearance, _waterScratch, _waterPoints))
                for (int i = 1; i + 1 < _waterPoints.Count; i++)
                {
                    float level = water.LevelAt(_terrain!, _waterPoints[i]);
                    _open.Add(new Vector3(_waterPoints[i].X, _waterPoints[i].Y, float.IsNaN(level) ? from.Z : level));
                }
            _open.Add(to);
        }

        /// <summary>⭐ §8.2 ① ② ③ — a start and / or an end out of the band. Start out: open leg → the band's entry that reaches the goal → the band plan. Goal out: the band plan
        /// → the band's exit (marched from the goal back) → open leg. Both out, or no band reaches: one open leg, start to end.</summary>
        private PathfindingResultEvent SolveOpenSea(in PathfindingRequestEvent req, int handle, Fdp.Toolkit.Terrain.TerrainWater water, uint mask,
                                                    Vector3 start, Vector3 end, bool startOpen, bool endOpen, uint tileSequence, Vector3? deckExit = null)
        {
            _open.Clear();
            _open.Add(req.Start);
            var from = req.Start;
            if (deckExit is { } out0) { _open.Add(out0); from = out0; }   // ⭐ CE-3874 — out over the ramp first
            if (startOpen && !endOpen && MarchToBand(start, end, end, mask, water, in req, out var entry))
            {
                AppendWaterLeg(from, entry, mask, water);
                if (BandPlanReaches(entry, end, mask, req.RoadUse, req.BackendForce))
                    for (int i = 1; i < _planner.Points.Count; i++) _open.Add(_planner.Points[i]);
            }
            else if (endOpen && !startOpen && MarchToBand(end, start, start, mask, water, in req, out var exit)
                     && BandPlanReaches(start, exit, mask, req.RoadUse, req.BackendForce))
            {
                _open.Clear();
                for (int i = 0; i < _planner.Points.Count; i++) _open.Add(_planner.Points[i]);
                AppendWaterLeg(_open[^1], end, mask, water);
            }
            else AppendWaterLeg(from, end, mask, water);
            return AnswerOpen(in req, handle, tileSequence);
        }

        /// <summary>⭐ CE-3874 (A-4) — how far (m) past the craft's forward-most piece the leg off its deck ends (past a lowered bow ramp's lip).</summary>
        private const float DeckExitMarginM = 5f;

        /// <summary>⭐ CE-3874 (A-4) — the point straight out of the BOW of the craft whose floor <paramref name="start"/> stands on, on the water, on its centre line; false: on no such deck.
        /// ⚠ The bow only (the LCM, the one craft a vehicle drives off at sea). The ramp's state is not asked here (the solver's snapshot carries none): a raised ramp holds the
        /// hull at the step, as any closed barrier.</summary>
        private bool TryDeckExit(Fdp.Toolkit.Terrain.TerrainWater water, Vector3 start, out Vector3 exit)
        {
            exit = default;
            if (_doors?.Frames is not { Count: > 0 } decks) return false;
            int i = Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, start, FrameFloorToleranceM);
            if (i < 0) return false;
            ref readonly var f = ref decks[i];
            var p = f.ToWorld(new Vector3(f.Pieces.Max.X + DeckExitMarginM, 0f, 0f));
            float level = water.LevelAt(_terrain!, new Vector2(p.X, p.Y));
            if (float.IsNaN(level)) return false;
            exit = new Vector3(p.X, p.Y, level);
            return true;
        }

        /// <summary>⭐ §8.2 ③ (R8) — two bands with open sea between: the goal's band entry marched from the goal, the start band's exit from the start.</summary>
        private bool TrySolveBetweenBands(in PathfindingRequestEvent req, int handle, Fdp.Toolkit.Terrain.TerrainWater water, uint mask,
                                          Vector3 start, Vector3 end, uint tileSequence, out PathfindingResultEvent result)
        {
            result = default;
            // the goal's band, entered from the start's side: marched from the start toward the goal over the sea
            var a = Flat(start); var d = Flat(end) - a;
            float len = d.Length();
            if (len < 2f * MarchStepM) return false;
            d /= len;
            // the start band's last point on the line (the exit), then over the open water to the first band that reaches the goal
            Vector3 exit = start; bool wasOn = false, left = false; float s;
            for (s = 0f; s <= len; s += MarchStepM)
            {
                var p = a + d * s;
                float level = water.LevelAt(_terrain!, p);
                if (float.IsNaN(level)) { if (wasOn) wasOn = false; continue; }   // land: keep going
                var at = new Vector3(p.X, p.Y, level);
                if (InBand(mask, at)) { exit = at; wasOn = true; }
                else if (wasOn && BandPlanReaches(start, exit, mask, req.RoadUse, req.BackendForce)) { left = true; break; }
                else wasOn = false;
            }
            if (!left) return false;
            var out1 = new Vector3(a.X + d.X * (s + MarchStepM), a.Y + d.Y * (s + MarchStepM), exit.Z);
            if (!MarchToBand(out1, end, end, mask, water, in req, out var entry)) return false;
            if (!BandPlanReaches(start, exit, mask, req.RoadUse, req.BackendForce)) return false;
            _open.Clear();
            for (int i = 0; i < _planner.Points.Count; i++) _open.Add(_planner.Points[i]);
            AppendWaterLeg(_open[^1], entry, mask, water);
            if (!BandPlanReaches(entry, end, mask, req.RoadUse, req.BackendForce)) return false;
            for (int i = 1; i < _planner.Points.Count; i++) _open.Add(_planner.Points[i]);
            result = AnswerOpen(in req, handle, tileSequence);
            return true;
        }

        private PathfindingResultEvent AnswerOpen(in PathfindingRequestEvent req, int handle, uint tileSequence)
        {
            var positions = _open.ToArray();
            float distance = 0f;
            for (int k = 1; k < positions.Length; k++) distance += Vector2.Distance(Flat(positions[k - 1]), Flat(positions[k]));
            _trajectoryPool.RegisterTrajectoryWithKey(positions, handle, null, WaterLegs(_terrain, positions));
            return new PathfindingResultEvent
            {
                RequestId            = req.RequestId,
                IsReachable          = true,
                TotalDistanceMeters  = distance,
                RouteHandle          = handle,
                SourceNodeId         = req.SourceNodeId,
                NavmeshVersionAtPlan = _navmesh != null ? (int)_navmesh.QueryVersion() : 0,
                PrimaryBackend       = NavigationBackend.Navmesh,
                FailureReason        = NavigationFailureReason.NoFailure,
                TileSequenceAtPlan   = tileSequence,
            };
        }

        /// <summary>⭐ CE-3826 — how near (m) a swimmer's start must lie to the band's water mesh for him to be planned on it (the design's <c>BandSnapM</c>, §8.2 ①).</summary>
        public const float OnBandSnapM = 2f;

        /// <summary>⭐ CE-3824 — the step along a leg (m) at which <see cref="WaterLegs"/> looks for water.</summary>
        public const float WaterSampleM = 1f;

        /// <summary>⭐ CE-3848 — how far over the still level (m) a leg may run and still be IN the water (a swimmer's path rides the surface, a bed leg's chord a little above it); a deck or a bridge is higher.</summary>
        public const float WaterLegClearanceM = 1.0f;   // ⭐ CE-3850 — 1.0 (was 0.5): a bed leg's navmesh chord rides up to ~0.6 m over the level; a bridge's deck is higher

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R4, §9 T5) — THE WATER MARK: per waypoint, the surface of the leg from it to the next —
        /// <see cref="SurfaceType.Water"/> when any point of the leg (both ends, and every <see cref="WaterSampleM"/> between) is under water, shallow, wading or swimming; null when no leg is (the
        /// common case: no allocation beyond the path's own). The walker's entry rule passes a step on a leg marked Water (a ford, an island hop). ⛔ Not a <c>TraversalKind</c>.
        /// </summary>
        internal static byte[]? WaterLegs(Fdp.Toolkit.Terrain.TerrainWorld? terrain, Vector3[] positions)
        {
            if (terrain == null || Fdp.Toolkit.Terrain.TerrainWater.Of(terrain) is not { Any: true } water) return null;
            byte[]? marks = null;
            for (int i = 0; i + 1 < positions.Length; i++)
            {
                var a = new Vector2(positions[i].X, positions[i].Y); var b = new Vector2(positions[i + 1].X, positions[i + 1].Y);
                float len = Vector2.Distance(a, b);
                int n = Math.Clamp((int)MathF.Ceiling(len / WaterSampleM), 1, 4096);
                for (int k = 0; k <= n; k++)
                {
                    var at = Vector2.Lerp(a, b, (float)k / n);
                    if (water.At(at) is not { } body) continue;
                    // ⭐⭐ CE-3848 — and the leg is DOWN in it there, not over it on a deck or a bridge (📌 vf-convoy-takes-bridge: a bridge's deck leg was marked Water, and a truck that
                    //   drifted off the deck at its foot took the mark as a ford order and drove into the river beside it)
                    float z = positions[i].Z + (positions[i + 1].Z - positions[i].Z) * ((float)k / n);
                    float level = Fdp.Toolkit.Terrain.TerrainWater.LevelOf(terrain, body);
                    // ⚠ CE-3850 — a leg's height between its vertices is the navmesh's chord, not the ground (📐 vf-truck-ford-ordered: a ford's bed leg ran 0.6 m over the level-0
                    //   water); ⛔ tried "near the bed" too (1.5 m): a deck's end over the shallow bank read as wet and a truck crowded off it was let into the river (vf-convoy)
                    // ⭐ CE-3864 (found by sp-outer-ford) — but a leg whose BOTH ends stand on the ground, with no deck there, runs ON the ground into that water polygon, whatever its
                    //   height: an imported ford road is kept 0.4 … 1.3 m over the level, its 5 m leg at the polygon's edge (z 61.3 → 61.0, level 60) was unmarked and the walker refused the step
                    if (float.IsFinite(level) && z > level + WaterLegClearanceM
                        && !(OnGroundAt(terrain, positions[i]) && OnGroundAt(terrain, positions[i + 1]) && float.IsNaN(terrain.DeckSurfaceAt(at.X, at.Y, null)))) continue;
                    (marks ??= new byte[positions.Length])[i] = (byte)SurfaceType.Water;
                    break;
                }
            }
            return marks;
        }

        private static bool OnGroundAt(Fdp.Toolkit.Terrain.TerrainWorld terrain, Vector3 p) => MathF.Abs(p.Z - terrain.GroundHeightAt(p.X, p.Y)) <= 0.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §9 T2) — does a request whose start lies over water start with the water's bank leg (the CE-3736 splice)?
        /// A PERSON: when he is IN the water — no higher than its level + <see cref="DeckClearanceM"/> and on no craft's floor (<see cref="Fdp.Toolkit.Terrain.Swim.InTheWater"/>; ⛔ the 2-D test walked a
        /// man standing on a deck over the open sea overboard) — or when he stands on a deck over it and his move may leave the deck (<see cref="PathfindingRequestEvent.KeepAboard"/> 0: ordered,
        /// or not aboard — the CE-3753 deck rule, so a beached craft's men still go ashore). A man kept aboard on a deck: never. A VEHICLE: only ON a deck above it (it never swims, CE-3753).
        /// </summary>
        private bool StartsOverWater(in PathfindingRequestEvent req, Fdp.Toolkit.Terrain.TerrainWater water, Vector3 start)
        {
            bool onDeck = OnDeckOverWater(water, start);
            if (!NavLayerSelection.IsPerson((uint)req.NavLayerMask)) return onDeck;
            return !onDeck || req.KeepAboard == 0;
        }

        /// <summary>⭐⭐ CE-3831 (R7) — does <paramref name="p"/> lie on the SHORE BAND's water (a person's mask: the band's water is in the infantry mesh within <see cref="OnBandSnapM"/>)? Asked with the
        /// water OPEN whatever the move may do: it tells WHERE the band is, never whether he may enter it (the plan's own mask says that).</summary>
        private bool InBand(uint mask, Vector3 p)
            => (NavLayerSelection.IsPerson(mask) || NavLayerSelection.BandOf(mask) != 0)
               && _navmesh!.ProjectNear(p, OnBandSnapM, out var q, BandProbeMask(mask))
               && Vector2.Distance(new Vector2(q.X, q.Y), new Vector2(p.X, p.Y)) <= OnBandSnapM;

        /// <summary>⭐ CE-3842 (VW-5a) — the mask that asks WHERE the band's water is on the layer <paramref name="mask"/> names: a person's with the water open; a vehicle's with EVERY vehicle-water
        /// area open (the floater's band, <see cref="WaterCrossing.Floats"/>, and the order) — it tells where the water mesh is, never whether this mover may enter it.</summary>
        internal static uint BandProbeMask(uint mask)
            => NavLayerSelection.IsPerson(mask) ? mask | NavLayerSelection.WaterModifier
             : (mask & ~NavLayerSelection.BandMask) | NavLayerSelection.BandBits(WaterCrossing.Floats) | NavLayerSelection.WaterModifier;

        /// <summary>⭐ CE-3824 (§9 T2) — <paramref name="start"/> (over water) stands on a deck: above the still level + <see cref="DeckClearanceM"/>, or on a moving building's floor.</summary>
        private bool OnDeckOverWater(Fdp.Toolkit.Terrain.TerrainWater water, Vector3 start)
            => start.Z > water.LevelAt(_terrain!, new Vector2(start.X, start.Y)) + DeckClearanceM
               || (_doors?.Frames is { Count: > 0 } decks && Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, start, FrameFloorToleranceM) >= 0);

        /// <summary>⭐ CE-3620 (E2) — the navmeshes of moving buildings' templates (null: none composed — a path aboard is then the straight traced walk).</summary>
        public IFrameNavmeshes? FrameNavmeshes { get; set; }

        /// <summary>How far outside a template's box a point still counts as inside its frame (m).</summary>
        private const float FrameBoxMarginM = 0.5f;

        /// <summary>
        /// ⭐⭐ CE-3620 (E2; design §7.4b) — a request whose start AND end are inside ONE moving building is planned on that template's navmesh in the FRAME's
        /// coordinates (its own doors), and registered as a frame path (the pool re-poses its world points each tick). The mesh still baking ⇒ the straight walk
        /// (the step trace guards it, §7.4). Boarding / leaving (one end outside) is not this planner's (E4). False: not a request inside one frame.
        /// </summary>
        private bool SolveOnFrame(in PathfindingRequestEvent req, int handle, Fdp.Toolkit.Terrain.FramePoses frames, out PathfindingResultEvent result)
        {
            result = default;
            // ⭐ CE-3620 — MEN only: the template mesh is baked for men; a vehicle aboard is E5 (CE-3623). 📐 a jeep in the LCM's well got an infantry path and never left (nv-landing-craft-jeep)
            if (!NavLayerSelection.IsPerson((uint)req.NavLayerMask)) return false;
            for (int i = 0; i < frames.Count; i++)
            {
                ref readonly var f = ref frames[i];
                // ⭐ CE-3620 — only a template that OPTS IN (`pathsAboard`, a closed hull): 📐 the LCM's well is open at the bow (the ramp is the pose's — and this solver's
                //   snapshot cannot even see it: no TKB there), and an under-fire trooper's cover move walked over the bow into the sea (nv-well-firefight R2). ⏳ CE-3785
                if (f.Pieces == null || !f.Pieces.PathsAboard) continue;
                var ls = f.ToLocal(req.Start); var le = f.ToLocal(req.End);
                if (!InBox(ls, f.Pieces) || !InBox(le, f.Pieces)) continue;
                uint mask = req.NavLayerMask != 0 ? (uint)req.NavLayerMask : 0xFFFFFFFFu;
                var mesh = FrameNavmeshes?.For(f.Pieces);
                // ⭐⭐ CE-3785 — "aboard" is ON THE DECK'S MESH, not merely inside the box: a request whose start or goal a man cannot STAND on aboard is not the frame's —
                //   the world plans it as any other (an open sea answers unreachable; a ramp, a beach, a quay answers as they always did). 📐 Before, Detour snapped such a
                //   goal onto the deck's edge: a trooper's cover goal 0.4 m past the LCM's open bow sent him into the sea (nv-well-firefight R2); ⛔ answering it unreachable
                //   ON the frame instead (the first cut) left a man at the ramp's foot unable to step aside onto the ramp (the ramp is the pose's, not the template mesh's),
                //   and the jeep driving off stalled behind him (nv-landing-craft-jeep F1).
                // ⭐⭐ CE-3812 — a move WHOLLY ABOARD stays aboard: the mesh is eroded by a man's radius, so a man standing on the deck against a gunwale (and a goal there)
                //   lies off it though he is plainly aboard. Both ends on THIS frame's own floor ⇒ the frame's (Detour snaps them onto the mesh). 📐 measured: a man at
                //   local y 2.22 (the LCM's mesh ends at 1.8) asked to step 0.75 m was planned by the WORLD, spliced through the bank, and walked into the sea.
                if (mesh != null && !(OnFrameFloor(frames, i, req.Start) && OnFrameFloor(frames, i, req.End))
                    && (!OnFrameMesh(mesh, le, mask) || !OnFrameMesh(mesh, ls, mask))) continue;
                result = PlanOnFrame(in req, handle, in f, ls, le);   // ⭐ CE-16000 — the one frame planner (shared with SolveInFrame)
                return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-16000</c> (📄 docs/designs/naval/DESIGN_Fighting_Aboard.md §11e B) — a request whose ends are given in ONE vehicle's frame: planned on its template's mesh when both lie inside the
        /// template's box, else ONE straight leg (stepping in or out through a door, traced against the walls by the walker's own step), registered as a frame path either way. The vehicle gone ⇒
        /// unreachable.
        /// </summary>
        private PathfindingResultEvent SolveInFrame(in PathfindingRequestEvent req, int handle)
        {
            if (_doors?.Frames is { Count: > 0 } frames && _view is EntityRepository repo)
            {
                int i = frames.IndexOf(new Fdp.Toolkit.Replication.EntityRef(req.FrameId).Resolve(repo));
                if (i >= 0 && frames[i].Pieces != null) return PlanOnFrame(in req, handle, in frames[i], req.Start, req.End);
            }
            return Unreachable(in req, handle, NavigationBackend.Navmesh, 0u);
        }

        private ISimulationView? _view;

        /// <summary>⭐ CE-5123 (Vehicles_With_Decks §5n) — a VEHICLE boarding a craft crosses what lies before its ramp: a leg from outside the frame over a water polygon is marked Water (the entry an ordered ford
        /// has, CE-3848), so the ground mover lets it into the wash — never deeper than its fording depth. 📐 nv-ferry-jeep-drives-on: without it the jeep stood at the water's edge before the lowered ramp.</summary>
        private byte[]? BoardingWater(in Fdp.Toolkit.Terrain.FramePose f, Vector3[] local)
        {
            if (_terrain == null || Fdp.Toolkit.Terrain.TerrainWater.Of(_terrain) is not { Any: true } water) return null;
            byte[]? marks = null;
            for (int i = 0; i + 1 < local.Length; i++)
            {
                if (InBox(local[i], f.Pieces) && InBox(local[i + 1], f.Pieces)) continue;   // on the deck
                var a = f.ToWorld(local[i]); var b = f.ToWorld(local[i + 1]);
                int n = Math.Clamp((int)MathF.Ceiling(Vector3.Distance(a, b) / WaterSampleM), 1, 4096);
                for (int k = 0; k <= n; k++)
                {
                    var p = Vector3.Lerp(a, b, (float)k / n);
                    if (!water.Contains(new Vector2(p.X, p.Y))) continue;
                    (marks ??= new byte[local.Length])[i] = (byte)SurfaceType.Water;
                    break;
                }
            }
            return marks;
        }

        /// <summary>One path in a vehicle's frame, from <paramref name="ls"/> to <paramref name="le"/> (local), registered as a frame path (re-posed each tick).</summary>
        private PathfindingResultEvent PlanOnFrame(in PathfindingRequestEvent req, int handle, in Fdp.Toolkit.Terrain.FramePose f, Vector3 ls, Vector3 le)
        {
            uint mask = req.NavLayerMask != 0 ? (uint)req.NavLayerMask : 0xFFFFFFFFu;
            Vector3[] local;
            byte[]? traversals = null;
            float distance;
            // ⭐ CE-5123 — the template's mesh is baked for MEN: a vehicle on a deck goes straight, traced against the frame's walls
            var mesh = f.Pieces.PathsAboard && NavLayerSelection.IsPerson((uint)req.NavLayerMask) && InBox(ls, f.Pieces) && InBox(le, f.Pieces) ? FrameNavmeshes?.For(f.Pieces) : null;
            var query = new RouteQuery(ls, le, RoadUse.Never, NavigationBackend.Navmesh, mask);
            if (mesh != null && _planner.Plan(in query, in _emptyRoads, mesh, f.Doors, out distance) != null)
            {
                var pts = _planner.Points;
                local = new Vector3[pts.Count];
                for (int k = 0; k < pts.Count; k++) local[k] = pts[k];
                traversals = _planner.TraversalsOrNull();
            }
            else if (mesh != null) return Unreachable(in req, handle, NavigationBackend.Navmesh, 0u);   // baked, and no way there
            else
            {
                local = new[] { ls, le };   // still baking (or none composed): the straight walk, traced against the frame's walls
                distance = Vector2.Distance(new Vector2(ls.X, ls.Y), new Vector2(le.X, le.Y));
            }
            if (local.Length < 2) local = new[] { ls, le };
            _trajectoryPool.RegisterFrameTrajectory(local, handle, f.Entity, in f, traversals, NavLayerSelection.IsPerson((uint)req.NavLayerMask) ? null : BoardingWater(in f, local));
            return new PathfindingResultEvent
            {
                RequestId = req.RequestId, IsReachable = true, TotalDistanceMeters = distance, RouteHandle = handle, SourceNodeId = req.SourceNodeId,
                NavmeshVersionAtPlan = 0, PrimaryBackend = NavigationBackend.Navmesh, FailureReason = NavigationFailureReason.NoFailure,
                TileSequenceAtPlan = 0u,   // the world's tiles do not concern a frame path: never replanned for a world rebake
            };
        }
        private static readonly RoadNetworkBlob _emptyRoads = default;

        /// <summary>⭐ CE-3812 — a point in the water that is on no deck. ⭐ CE-3813 — the mover's being aboard is the request's <c>KeepAboard</c>, never re-read here: a solver
        /// on another node may hold no vehicle poses (<paramref name="frames"/> null or empty), and the rule is the same there.</summary>
        private bool OverboardGoal(Fdp.Toolkit.Terrain.FramePoses? frames, Vector3 end)
        {
            if (_terrain == null || Fdp.Toolkit.Terrain.TerrainWater.Of(_terrain) is not { Any: true } water) return false;
            return water.Contains(new Vector2(end.X, end.Y))
                && (frames is not { Count: > 0 } decks || Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(decks, end, FrameFloorToleranceM) < 0);
        }

        /// <summary>⭐ CE-3812 — how far (m, vertically) a point may lie from frame <paramref name="index"/>'s floor and still be ON it (a move's points are deck heights).</summary>
        // ── ⭐⭐ CE-5074 (R-5087; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6c) — leaving a moving building ─────────────

        /// <summary>A frame slower than this (m/s) has STOPPED: a man may plan his way out of it.</summary>
        public const float FrameStoppedMps = 0.1f;
        /// <summary>How far (m) either side of a doorway the inner and outer points lie.</summary>
        public const float DoorwayStepM = 0.8f;

        private readonly List<Vector3> _leaveFrame = new(), _bestFrame = new(), _bestWorld = new();
        private readonly List<byte> _leaveFrameTrav = new(), _bestFrameTrav = new(), _bestWorldTrav = new();
        private readonly List<Vector2> _leaveCorners = new(), _cw = new(), _ccw = new();
        private readonly List<(Vector2 Centre, float Sill, int Panel, bool Open)> _ways = new();
        /// <summary>How far (m) outside a building's box the way round it keeps.</summary>
        public const float AroundBoxMarginM = 1.0f;

        /// <summary>⭐ <c>CE-5074</c> — the corners (frame coordinates, the box grown by <see cref="AroundBoxMarginM"/>) a man walks past from <paramref name="o"/> (just outside a door) until
        /// <paramref name="g"/> is in clear view of the box: the shorter of the two ways round; none when the line to the goal already clears it.</summary>
        private void AroundBox(Vector2 o, Vector2 g, Fdp.Toolkit.Terrain.FramePieces box, List<Vector2> corners, out float length)
        {
            corners.Clear(); length = 0f;
            float m = AroundBoxMarginM;
            Vector2 lo = new(box.Min.X, box.Min.Y), hi = new(box.Max.X, box.Max.Y);
            if (!Blocks(o, g, lo, hi)) return;
            Span<Vector2> c = stackalloc Vector2[] { new(lo.X - m, lo.Y - m), new(hi.X + m, lo.Y - m), new(hi.X + m, hi.Y + m), new(lo.X - m, hi.Y + m) };
            float lenCw = Walk(o, g, c, lo, hi, +1, _cw), lenCcw = Walk(o, g, c, lo, hi, -1, _ccw);
            var pick = lenCw <= lenCcw ? _cw : _ccw;
            corners.AddRange(pick); length = MathF.Min(lenCw, lenCcw);

            static float Walk(Vector2 o, Vector2 g, Span<Vector2> c, Vector2 lo, Vector2 hi, int step, List<Vector2> into)
            {
                into.Clear();
                int k = 0; float best = float.MaxValue;
                for (int i = 0; i < 4; i++) if (!Blocks(o, c[i], lo, hi) && Vector2.Distance(o, c[i]) < best) { best = Vector2.Distance(o, c[i]); k = i; }
                // start from the corner nearest the door that the door can see, then go round in the given direction until the goal is in view
                var at = o; float len = 0f;
                for (int n = 0; n < 4; n++)
                {
                    var p = c[(k + 4 + n * step) % 4];
                    len += Vector2.Distance(at, p); into.Add(p); at = p;
                    if (!Blocks(at, g, lo, hi)) return len + Vector2.Distance(at, g);
                }
                return float.MaxValue;
            }
        }

        /// <summary>Does the segment a→b pass through the box (shrunk a hair so a walk along its grown edge does not count)?</summary>
        private static bool Blocks(Vector2 a, Vector2 b, Vector2 lo, Vector2 hi)
        {
            const int N = 64;
            for (int i = 1; i < N; i++)
            {
                var p = Vector2.Lerp(a, b, (float)i / N);
                if (p.X > lo.X + 0.05f && p.X < hi.X - 0.05f && p.Y > lo.Y + 0.05f && p.Y < hi.Y - 0.05f) return true;
            }
            return false;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5074</c> (R-5087) — a MAN standing on a moving building's floor (a <c>pathsAboard</c> template) sent to a goal OFF it: while the building has STOPPED
        /// (<see cref="FrameStoppedMps"/>) his path is the frame-mesh leg to the inside of its cheapest OPEN doorway, posed into the world once (the frame is still), then the
        /// world's path from just outside it — one ordinary world path. Moving, or every door shut ⇒ unreachable: he stays. ⛔ A move that must keep him aboard (KeepAboard)
        /// never leaves. False: not such a request (the old routes answer it).
        /// </summary>
        private bool TryLeaveFrame(in PathfindingRequestEvent req, int handle, Fdp.Toolkit.Terrain.FramePoses frames, uint tileSequence, out PathfindingResultEvent result)
        {
            result = default;
            if (req.KeepAboard != 0 || _navmesh == null || !NavLayerSelection.IsPerson((uint)req.NavLayerMask)) return false;
            int i = Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(frames, req.Start, FrameFloorToleranceM);
            if (i < 0) return false;
            ref readonly var f = ref frames[i];
            // ⭐ a template that is not a closed hull (`pathsAboard`) keeps the routes it always had (the LCM's open well: its bank and its ramp)
            if (f.Pieces == null || !f.Pieces.PathsAboard || InBox(f.ToLocal(req.End), f.Pieces)) return false;
            var mesh = FrameNavmeshes?.For(f.Pieces);
            if (mesh == null) return false;
            if (f.Velocity.LengthSquared() > FrameStoppedMps * FrameStoppedMps) { result = Unreachable(in req, handle, NavigationBackend.Navmesh, tileSequence); return true; }
            uint mask = req.NavLayerMask != 0 ? (uint)req.NavLayerMask : 0xFFFFFFFFu;
            var ls = f.ToLocal(req.Start); var le = f.ToLocal(req.End);
            var local = f.Pieces.Local;
            float best = float.MaxValue;
            // the ways out: every DOOR of the template (open or shut, by its state) and every GAP in a wall (a doorway with no door, always open — the train car's sides)
            _ways.Clear();
            for (int k = 0; k < local.Doors.Count; k++)
            {
                var d = local.Doors[k];
                if (d.Panel < 0 || d.Panel >= local.Panels.Count) continue;
                var state = f.Doors != null && k < f.Doors.Count ? f.Doors[k] : d.Initial;
                _ways.Add((d.Center, d.SillZ, d.Panel, state is Fdp.Toolkit.Terrain.TerrainDoorState.Open or Fdp.Toolkit.Terrain.TerrainDoorState.Destroyed));
            }
            for (int pi = 0; pi < local.Panels.Count; pi++)
            {
                var pn = local.Panels[pi]; var ab = pn.B - pn.A; float len = ab.Length();
                if (len < 1e-3f) continue;
                for (int oi = 0; oi < pn.Openings.Count; oi++)
                    if (pn.Openings[oi] is { Kind: Fdp.Toolkit.Terrain.TerrainOpeningKind.Gap } o) _ways.Add((pn.A + ab / len * (o.At + o.Width * 0.5f), o.SillZ, pi, true));
            }
            bool anyOut = false, anyOpenOut = false;
            for (int k = 0; k < _ways.Count; k++)
            {
                var (centre, sill, panelIndex, open) = _ways[k];
                var panel = local.Panels[panelIndex];
                var along = panel.B - panel.A;
                if (along.LengthSquared() < 1e-6f) continue;
                along = Vector2.Normalize(along);
                var n = new Vector2(-along.Y, along.X) * DoorwayStepM;
                var p0 = new Vector3(centre + n, sill); var p1 = new Vector3(centre - n, sill);
                bool in0 = InBox(p0, f.Pieces) && OnFrameMesh(mesh, p0, mask), in1 = InBox(p1, f.Pieces) && OnFrameMesh(mesh, p1, mask);
                if (in0 == in1) continue;   // a door between two rooms aboard (or both outside): not a way out
                anyOut = true;
                if (!open) continue;
                anyOpenOut = true;
                var inner = in0 ? p0 : p1; var outerLocal = in0 ? p1 : p0;
                var q1 = new RouteQuery(ls, inner, RoadUse.Never, NavigationBackend.Navmesh, mask);
                if (_planner.Plan(in q1, in _emptyRoads, mesh, f.Doors, out float d1) == null || !NearXY(_planner.Points, inner)) continue;
                Copy(_planner.Points, _planner.TraversalsOrNull(), _leaveFrame, _leaveFrameTrav);
                // ⭐ the world's mesh does not know the building: round its outline first (the shorter way past its corners) until the goal is in clear view of it
                AroundBox(new Vector2(outerLocal.X, outerLocal.Y), new Vector2(le.X, le.Y), f.Pieces, _leaveCorners, out float around);
                _leaveFrame.Add(outerLocal); _leaveFrameTrav.Add(0);
                for (int c = 0; c < _leaveCorners.Count; c++) { _leaveFrame.Add(new Vector3(_leaveCorners[c], outerLocal.Z)); _leaveFrameTrav.Add(0); }
                var from = f.ToWorld(_leaveFrame[^1]);
                var q2 = new RouteQuery(from, req.End, req.RoadUse, NavigationBackend.Navmesh, mask);
                if (_planner.Plan(in q2, in _activeRoadNetwork, _navmesh, _doors, out float d2) == null || !Arrives(req.End)) continue;
                float total = d1 + 2f * DoorwayStepM + around + d2;
                if (total >= best) continue;
                best = total;
                Copy(_planner.Points, _planner.TraversalsOrNull(), _bestWorld, _bestWorldTrav);
                Copy(_leaveFrame, _leaveFrameTrav.ToArray(), _bestFrame, _bestFrameTrav);
            }
            // every way out SHUT ⇒ he stays (R-5087); ways out open but none planned ⇒ the routes the building always had; no way out at all ⇒ the same
            if (best == float.MaxValue)
            {
                if (anyOut && !anyOpenOut) { result = Unreachable(in req, handle, NavigationBackend.Navmesh, tileSequence); return true; }
                return false;
            }
            var positions = new Vector3[_bestFrame.Count + _bestWorld.Count];
            var traversals = new byte[positions.Length];
            for (int k = 0; k < _bestFrame.Count; k++) { positions[k] = f.ToWorld(_bestFrame[k]); traversals[k] = _bestFrameTrav[k]; }
            for (int k = 0; k < _bestWorld.Count; k++) { positions[_bestFrame.Count + k] = _bestWorld[k]; traversals[_bestFrame.Count + k] = _bestWorldTrav[k]; }
            _trajectoryPool.RegisterTrajectoryWithKey(positions, handle, traversals, WaterLegs(_terrain, positions));
            result = new PathfindingResultEvent
            {
                RequestId = req.RequestId, IsReachable = true, TotalDistanceMeters = best, RouteHandle = handle, SourceNodeId = req.SourceNodeId,
                NavmeshVersionAtPlan = (int)_navmesh.QueryVersion(), PrimaryBackend = NavigationBackend.Navmesh, FailureReason = NavigationFailureReason.NoFailure,
                TileSequenceAtPlan = tileSequence,
            };
            return true;

            static bool NearXY(IReadOnlyList<Vector3> pts, Vector3 to)
                => pts.Count > 0 && Vector2.Distance(new Vector2(pts[^1].X, pts[^1].Y), new Vector2(to.X, to.Y)) <= FrameGoalToleranceM + 0.25f;
            static void Copy(IReadOnlyList<Vector3> pts, byte[]? trav, List<Vector3> to, List<byte> toTrav)
            {
                to.Clear(); toTrav.Clear();
                for (int k = 0; k < pts.Count; k++) { to.Add(pts[k]); toTrav.Add(trav != null && k < trav.Length ? trav[k] : (byte)0); }
            }
        }

        private const float FrameFloorToleranceM = 0.3f;

        private static bool OnFrameFloor(Fdp.Toolkit.Terrain.FramePoses frames, int index, Vector3 world)
            => Fdp.Toolkit.Terrain.TerrainWorld.FloorFrameAt(frames, world, FrameFloorToleranceM) == index;

        /// <summary>⭐ CE-3785 — how far (m, horizontally) a goal aboard may lie from the deck's mesh and still be stood on: a man's radius.</summary>
        public const float FrameGoalToleranceM = 0.35f;

        /// <summary>⭐ CE-3785 — is <paramref name="local"/> (frame coordinates) a point a man stands on: its projection onto the frame's mesh within <see cref="FrameGoalToleranceM"/>.</summary>
        private static bool OnFrameMesh(INavmeshProvider mesh, Vector3 local, uint mask)
            => mesh.ProjectToNavmesh(local, out var on, mask) && Vector2.Distance(new Vector2(on.X, on.Y), new Vector2(local.X, local.Y)) <= FrameGoalToleranceM;

        private static bool InBox(Vector3 p, Fdp.Toolkit.Terrain.FramePieces pieces)
            => p.X >= pieces.Min.X - FrameBoxMarginM && p.X <= pieces.Max.X + FrameBoxMarginM && p.Y >= pieces.Min.Y - FrameBoxMarginM && p.Y <= pieces.Max.Y + FrameBoxMarginM
               && p.Z >= pieces.Min.Z - FrameBoxMarginM && p.Z <= pieces.Max.Z + FrameBoxMarginM;

        // ── Volumetric backend ─────────────────────────────────────────────────────

        private unsafe PathfindingResultEvent SolveVolumetric(in PathfindingRequestEvent req, int handle)
        {
            var buf = stackalloc NavWaypoint[MaxNavWaypoints];
            var span = new Span<NavWaypoint>(buf, MaxNavWaypoints);

            int count = _volumetric!.PlanPath(req.Start, req.End, span);

            if (count < 2)
                return Unreachable(in req, handle, NavigationBackend.Volumetric);

            var positions = new Vector3[count];
            float totalDist = 0f;
            for (int k = 0; k < count; k++)
            {
                positions[k] = span[k].Position;
                if (k > 0)
                    totalDist += Vector2.Distance(
                        new Vector2(positions[k - 1].X, positions[k - 1].Y),
                        new Vector2(positions[k].X, positions[k].Y));
            }

            _trajectoryPool.RegisterTrajectoryWithKey(positions, handle);

            return new PathfindingResultEvent
            {
                RequestId           = req.RequestId,
                IsReachable         = true,
                TotalDistanceMeters = totalDist,
                RouteHandle         = handle,
                SourceNodeId        = req.SourceNodeId,
                PrimaryBackend      = NavigationBackend.Volumetric,
                FailureReason       = NavigationFailureReason.NoFailure,
            };
        }

        // ── Shared utilities ──────────────────────────────────────────────────────

        private static PathfindingResultEvent Unreachable(
            in PathfindingRequestEvent req,
            int handle,
            NavigationBackend backend,
            uint tileSequence = 0u) =>
            new PathfindingResultEvent
            {
                RequestId           = req.RequestId,
                IsReachable         = false,
                TotalDistanceMeters = 0f,
                RouteHandle         = handle,
                SourceNodeId        = req.SourceNodeId,
                PrimaryBackend      = backend,
                FailureReason       = NavigationFailureReason.Unreachable,
                // ⭐ CE-2527 — the mesh it failed ON (CE-4674 re-plans a failure only when the mesh changed after it). 🔴 Left 0, every unreachable
                //   ground move on a mesh that had ever changed was re-planned once at once — twice the solves, and the brain read the re-plan as
                //   "blocked" and re-sent the move every tick (pc-defend-house's fall-back, 90 s)
                TileSequenceAtPlan  = tileSequence,
            };
    }
}
