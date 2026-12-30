using System.Threading;
#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// <see cref="INavmeshProvider"/> backed by DotRecast baked navmeshes.
/// Drop-in replacement for <c>FakeNavmeshProvider</c>.
///
/// <para>
/// ⭐ <b>Coordinate convention — Z-up API, Y-up inside</b> (R-182, DESIGN_Terrain_World W7).
/// Every <see cref="Vector3"/> in and out of this class is in the engine's space: X east, Y north, Z up.
/// DotRecast (and the baked <c>DtNavMesh</c>) are Y-up (X east, Y up, Z north), so each public method converts
/// its inputs with <see cref="ToRcVec"/> and its outputs with <see cref="ToVector3"/> — <c>(x, y, z)</c> engine
/// ⇄ <c>(x, z, y)</c> Recast. Callers never swizzle. The baked meshes themselves stay in Recast space
/// (<see cref="ISceneGeometrySource"/> triangles are Recast-space input), and <see cref="TryGetNavMesh"/> hands out the raw
/// Recast-space mesh for <see cref="DotRecastDtCrowdProvider"/>, which does its own conversion.
/// </para>
///
/// <para>
/// <b>Registration.</b>
/// Register as the <see cref="INavmeshProvider"/> managed singleton:
/// <code>repo.SetSingletonManaged&lt;INavmeshProvider&gt;(provider);</code>
/// </para>
/// <para>⭐ <b>No <c>[ComponentId]</c> of its own</b> (CE-3206): id 212 is the <see cref="INavmeshProvider"/> slot. The
/// class used to repeat it, so an assembly scan registering every attributed type bound 212 to whichever it met first.</para>
/// </summary>
public sealed class DotRecastNavmeshProvider : INavmeshProvider, INavmeshDebugGeometry, INavmeshTileKeys
{
    /// <summary>⭐ CE-4391 S-3 — the tile edge of the bake this provider holds (0 = unknown).</summary>
    public float TileMetres { get; init; }

    /// <summary>⭐ CE-4391 S-3 — each tile's content key (empty when the bake kept none).</summary>
    public IReadOnlyDictionary<long, ulong> TileKeys { get; init; } = new Dictionary<long, ulong>();

    // ── Search half-extents (metres) for FindNearestPoly ─────────────────────

    /// <summary>
    /// Half-extents used for nearest-polygon search around a query point.
    /// Generous enough to snap a point slightly above the mesh surface.
    /// </summary>
    private static readonly RcVec3f SearchExtents = new(2f, 4f, 2f);
    // ⭐ CE-3829 — "is the goal ON a hull": the hull polygon under it, within this box and this far across (m)
    private static readonly RcVec3f GoalHullExtents = new(1f, 4f, 1f);
    private const float GoalOnHullM = 0.5f;


    // ── Per-layer state ──────────────────────────────────────────────────────

    private sealed class LayerState : IDisposable
    {
        public DtNavMesh         NavMesh { get; }
        /// <summary>⭐ Stage 5c — judges doorway polygons by the doors as the terrain authored them; a query passing its view's DoorStates gets a per-call filter (R-219).</summary>
        public DoorAwareQueryFilter Filter { get; }

        // ⭐ CE-2122 — ONE QUERY PER THREAD. DtNavMeshQuery keeps its node pool / open list as instance state, so the EQS module
        //   and the NavigationSolver module (two background threads, one provider) corrupted it when they shared one instance:
        //   "Operations that change non-concurrent collections must have exclusive access" in DtNodePool.GetNode, swallowed by the
        //   module host (14 faults in one --mode all run, behaviors' measurement). The mesh itself is read-only after the bake and
        //   is shared; only the scratch query is per thread. No lock — the two modules keep running in parallel.
        private readonly ThreadLocal<DtNavMeshQuery> _query;
        public DtNavMeshQuery Query => _query.Value!;

        // ⭐ R-220 — the filter a query judged by its CALLER's doors uses: one working copy per thread (the same reason as the query),
        //   re-pointed per call, so a per-tick query allocates no filter.
        private readonly ThreadLocal<DoorAwareQueryFilter> _working;

        public LayerState(DtNavMesh mesh, DoorAwareQueryFilter? filter = null)
        {
            NavMesh  = mesh;
            Filter   = filter ?? new DoorAwareQueryFilter(new Dictionary<long, int>(), null, canOpenDoors: true);
            _query   = new ThreadLocal<DtNavMeshQuery>(() => new DtNavMeshQuery(mesh));
            var shared = Filter;
            _working = new ThreadLocal<DoorAwareQueryFilter>(() => shared.WorkingCopy());
            // ⭐ CE-4369 (R-4190 Q-T2) — the same doors priced for a TRACKED mover: woods open, at a high cost
            TrackedFilter = Filter.WithWoodsCost(DoorAwareQueryFilter.TrackedWoodsCost);
            var tracked = TrackedFilter;
            _workingTracked = new ThreadLocal<DoorAwareQueryFilter>(() => tracked.WorkingCopy());
            JumpFilter = Filter.WithJump();
            ClimbFilter = Filter.WithClimb();   // ⭐ CE-13037 (V-2)
            var climb = ClimbFilter;
            _workingClimb = new ThreadLocal<DoorAwareQueryFilter>(() => climb.WorkingCopy());
            var jump = JumpFilter;
            _workingJump = new ThreadLocal<DoorAwareQueryFilter>(() => jump.WorkingCopy());
        }

        /// <summary>⭐ CE-4623 AB-6 — the filter for a jumper (a mask carrying <see cref="NavLayerSelection.JumpModifier"/>): the jump links are open to it.</summary>
        public DoorAwareQueryFilter JumpFilter { get; }
        /// <summary>⭐ CE-13037 (V-2) — the filter that opens the CLIMB links (a mover carrying <see cref="NavLayerSelection.ClimbModifier"/>).</summary>
        public DoorAwareQueryFilter ClimbFilter { get; }
        private readonly ThreadLocal<DoorAwareQueryFilter> _workingClimb;
        private readonly ThreadLocal<DoorAwareQueryFilter> _workingJump;

        /// <summary>⭐ CE-4369 — the filter for a tracked mover (a query whose mask carries <see cref="NavLayerSelection.TrackedModifier"/>).</summary>
        public DoorAwareQueryFilter TrackedFilter { get; }
        private readonly ThreadLocal<DoorAwareQueryFilter> _workingTracked;

        /// <summary>The filter judging by <paramref name="doors"/> (R-219); null = the doors as authored (the shared filter).</summary>
        public DoorAwareQueryFilter FilterFor(DoorStates? doors) => doors == null ? Filter : _working.Value!.JudgeBy(doors);

        /// <summary>⭐ CE-4369 — the same, for a tracked mover when <paramref name="tracked"/>.</summary>
        public DoorAwareQueryFilter FilterFor(DoorStates? doors, bool tracked)
            => !tracked ? FilterFor(doors) : doors == null ? TrackedFilter : _workingTracked.Value!.JudgeBy(doors);

        // ⭐ CE-3721 — one filter per combination of open link families (Jump 2 | Climb 4 | Ladder 8), made on the first ask, and its per-thread working copy
        // ⭐ CE-3615 — 32: one slot per combination of the FIVE link families (Jump · Climb · Ladder · Lift; Walk never opened here)
        // ⭐ CE-3824 — 64: one more bit (WaterBit) for a move that MAY SWIM — the water is its own include field, composed with the link families
        private readonly DoorAwareQueryFilter?[] _byLinks = new DoorAwareQueryFilter?[64];
        private readonly ThreadLocal<DoorAwareQueryFilter>?[] _workingByLinks = new ThreadLocal<DoorAwareQueryFilter>?[64];
        private const int WaterBit = 32;   // above every NavPolyFlags link family (Jump 2 · Climb 4 · Ladder 8 · Lift 16); ⛔ not Shore (32): the slot index is ours
        private DoorAwareQueryFilter MakeLinksFilter(int links)
        {
            lock (_byLinks)
            {
                if (_byLinks[links] is { } made) return made;
                var f = Filter.WithLinks(links & (WaterBit - 1));
                if ((links & WaterBit) != 0) f = f.WithWater();   // ⭐ CE-3824
                _workingByLinks[links] = new ThreadLocal<DoorAwareQueryFilter>(() => f.WorkingCopy());
                Volatile.Write(ref _byLinks[links], f);
                return f;
            }
        }

        // ⭐ CE-4621 MC-2a — one filter per quantised forest factor (NavLayerSelection's bits 9…12), made on the first ask, and its per-thread working copy
        private readonly DoorAwareQueryFilter?[] _byWoodsFactor = new DoorAwareQueryFilter?[16];
        private readonly ThreadLocal<DoorAwareQueryFilter>?[] _workingByWoodsFactor = new ThreadLocal<DoorAwareQueryFilter>?[16];

        /// <summary>⭐ CE-4621 MC-2a — the filter for a request's mask: a mover TYPE's authored forest factor (its bits) prices the woods at 1 / factor;
        /// else the tracked rule; else the shared filter. Allocation-free after each factor's first ask.</summary>
        public DoorAwareQueryFilter FilterFor(DoorStates? doors, uint layerMask)
        {
            // ⭐ CE-4624 MS-T3 — the mover's SIDE rides in the mask (NavLayerSelection.SideBits): every working copy is judged by the doors AND that side's minefield knowledge
            byte side = NavLayerSelection.SidePlus1Of(layerMask);
            // ⭐ CE-4623 AB-6 — a JUMPER (always on the infantry layer, never tracked, no woods factor): the filter that includes the jump links
            // ⭐ CE-3721 — the link families the mask OPENS (Jump for a jumper, Climb for a man allowed to climb — CE-13037 —, Ladder for every person): one filter per combination
            int links = NavLayerSelection.LinkFlagsOf(layerMask);
            bool water = NavLayerSelection.MaySwim(layerMask);   // ⭐⭐ CE-3824 (R3) — the move MAY SWIM: the band's water opens (its own include, composed with the links)
            int band = NavLayerSelection.BandOf(layerMask);      // ⭐⭐ CE-3842 (VW-5) — a vehicle's water band
            uint q = (layerMask & NavLayerSelection.WoodsFactorMask) >> NavLayerSelection.WoodsFactorShift;
            if (links != 0 || water || band != 0)
            {
                // ⭐⭐ CE-3842 (DESIGN_Vehicles_In_Water VW-6c) — ONE filter per COMPOSED key (link families × water × band × tracked × woods factor), so a vehicle's band, its order, its
                //   woods factor and its tracked modifier all reach one filter. ⛔ SUPERSEDED: a links / water mask took Filter.WithLinks — the plain filter — and dropped the woods
                //   factor and the tracked rule the moment an order or a band was added. Lock-free on first ask (the woods-factor shape); allocation-free after.
                int key = ComposedKey(links, water, band, (layerMask & NavLayerSelection.TrackedModifier) != 0, q);
                var cache = Volatile.Read(ref _composed);
                var composed = cache?.Filters[key] ?? MakeComposedFilter(key, links, water, band, (layerMask & NavLayerSelection.TrackedModifier) != 0, q, layerMask);
                return doors == null ? composed : Volatile.Read(ref _composed)!.Working[key]!.Value!.JudgeBy(doors, side);
            }
            if (q == 0)
            {
                if (doors == null) return (layerMask & NavLayerSelection.TrackedModifier) != 0 ? TrackedFilter : Filter;
                return ((layerMask & NavLayerSelection.TrackedModifier) != 0 ? _workingTracked : _working).Value!.JudgeBy(doors, side);
            }
            var shared = Volatile.Read(ref _byWoodsFactor[q]) ?? MakeWoodsFactorFilter(q, layerMask);
            return doors == null ? shared : _workingByWoodsFactor[q]!.Value!.JudgeBy(doors, side);
        }

        /// <summary>
        /// ⭐⭐ CE-3829 (R5) — the filter for a query that MAY SWIM and whose goal lies ON a cut hull: <see cref="FilterFor(DoorStates?, uint)"/>'s, as this thread's working copy, with
        /// <paramref name="hull"/>'s cut open (<see cref="DoorAwareQueryFilter.BoardHull"/>). Allocation-free after the combination's first ask.
        /// </summary>
        public DoorAwareQueryFilter BoardingFilter(DoorStates? doors, uint layerMask, int hull)
        {
            int links = NavLayerSelection.LinkFlagsOf(layerMask) | WaterBit;
            if (Volatile.Read(ref _byLinks[links]) == null) MakeLinksFilter(links);
            return _workingByLinks[links]!.Value!.JudgeBy(doors, NavLayerSelection.SidePlus1Of(layerMask)).BoardHull(hull);
        }

        // ⭐⭐ CE-3842 (VW-6c) — the composed filters: key = links (Jump 2 · Climb 4 · Ladder 8 · Lift 16, shifted down one) | water << 4 | band << 5 | tracked << 8 | woods factor << 9 — 8 192 slots,
        //   the arrays made on the first composed ask (most layer states — every hull-carve snapshot — never need one)
        // ⚠ ONE object holding both arrays, published by one CompareExchange: two separately published arrays let a second maker see the first and not the second (📐 an NRE in
        //   RecastNavmeshFactoryTests.P1, queries racing a rebake)
        private sealed class ComposedCache
        {
            public readonly DoorAwareQueryFilter?[] Filters = new DoorAwareQueryFilter?[ComposedSlots];
            public readonly ThreadLocal<DoorAwareQueryFilter>?[] Working = new ThreadLocal<DoorAwareQueryFilter>?[ComposedSlots];
        }
        private ComposedCache? _composed;
        private const int ComposedSlots = 1 << 13;

        /// <summary>⭐ CE-3842 (VW-6c) — the composed cache key of a mask's parts.</summary>
        internal static int ComposedKey(int links, bool water, int band, bool tracked, uint woodsFactor)
            => ((links >> 1) & 0xF) | (water ? 1 << 4 : 0) | ((band & 0x7) << 5) | (tracked ? 1 << 8 : 0) | (int)((woodsFactor & 0xF) << 9);

        // ⚠ its own method (no closure in FilterFor — CE-3427's 0 B rail)
        private DoorAwareQueryFilter MakeComposedFilter(int key, int links, bool water, int band, bool tracked, uint q, uint layerMask)
        {
            var cache = Volatile.Read(ref _composed);
            if (cache == null) { Interlocked.CompareExchange(ref _composed, new ComposedCache(), null); cache = Volatile.Read(ref _composed)!; }
            // the woods first (a type's authored factor wins over the tracked rule, as FilterFor's plain path), then the link families, the water, the band
            var made = q != 0 ? Filter.WithWoodsCost(NavLayerSelection.WoodsCostOf(layerMask)) : tracked ? TrackedFilter : Filter;
            if (links != 0) made = made.WithLinks(links);
            if (water) made = made.WithWater();
            if (band != 0) made = made.WithFording(band).WithFords();   // ⭐⭐ CE-3853 (R-3134) — and the outer mesh's FORD links, gated by the same band (PassFilter: WaterCrossing.OpensRoadFordArea)
            // ⚠ the working copy FIRST, then the shared filter: a reader that sees the shared one always finds its working copy (two racing makers build the same filter)
            var built = made;
            Interlocked.CompareExchange(ref cache.Working[key], new ThreadLocal<DoorAwareQueryFilter>(() => built.WorkingCopy()), null);
            return Interlocked.CompareExchange(ref cache.Filters[key], made, null) ?? made;
        }

        // ⚠ its own method: a lambda capturing a local of FilterFor would allocate its closure on EVERY call (C# hoists it to the method scope) —
        //   measured, 24 B per warm path-cost query (CE-3427's 0 B rail)
        private DoorAwareQueryFilter MakeWoodsFactorFilter(uint q, uint layerMask)
        {
            var made = Filter.WithWoodsCost(NavLayerSelection.WoodsCostOf(layerMask));
            var shared = Interlocked.CompareExchange(ref _byWoodsFactor[q], made, null) ?? made;
            Interlocked.CompareExchange(ref _workingByWoodsFactor[q], new ThreadLocal<DoorAwareQueryFilter>(() => shared.WorkingCopy()), null);
            return shared;
        }

        // ⭐ CE-3133 — the polygons for the map's Navmesh layer, built on the first ask: a snapshot never changes, so neither does this.
        private NavmeshDebugMesh? _debug;
        public NavmeshDebugMesh DebugMesh(NavLayerMask layer, uint version)
        {
            var built = Volatile.Read(ref _debug);
            if (built != null) return built;
            built = ExportDebugMesh(NavMesh, Filter, layer, version);
            return Interlocked.CompareExchange(ref _debug, built, null) ?? built;
        }

        // ⚠ Deliberately NOT disposing the ThreadLocal: a swapped-out snapshot may still be mid-query on a background module
        //   (P1); a disposed ThreadLocal would throw there. The old queries are collected with the snapshot.
        public void Dispose() { /* DotRecast meshes have no unmanaged resources */ }
    }

    // ── Fields ───────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐ Navigation v2 §14 P1 (R-218) — ONE immutable snapshot of every layer's mesh + filter, behind a single field. A query reads it
    /// ONCE (<see cref="Current"/>) and uses only that object; a change builds a NEW snapshot and swaps the field (<see cref="Rebake"/>,
    /// later P2's tile rebuilder). ⇒ the navmesh can change at runtime and an in-flight query on another thread (CE-2122) finishes on the
    /// old snapshot, untouched. ⛔ Never mutate a snapshot's dictionary or mesh after it is published.
    /// </summary>
    private sealed class Snapshot
    {
        public readonly IReadOnlyDictionary<NavLayerMask, LayerState> Layers;
        public readonly uint Version;
        // ⭐ R-220 — the same layers as arrays, in the dictionary's order: a query walks these (an interface foreach boxes its enumerator)
        public readonly NavLayerMask[] Masks;
        public readonly LayerState[] States;
        public Snapshot(IReadOnlyDictionary<NavLayerMask, LayerState> layers, uint version)
        {
            Layers = layers; Version = version;
            Masks = new NavLayerMask[layers.Count]; States = new LayerState[layers.Count];
            int i = 0;
            foreach (var kv in layers) { Masks[i] = kv.Key; States[i] = kv.Value; i++; }
        }
    }

    // ⭐ R-220 — per-THREAD scratch for the path queries (two background modules query one provider, CE-2122): a per-tick query
    //   allocates nothing. Never handed out — each is filled and read within one call on its own thread.
    private const int MaxPolys = 128;
    [ThreadStatic] private static long[]? t_polyPath;
    [ThreadStatic] private static DtStraightPath[]? t_straight;
    [ThreadStatic] private static NavWaypoint[]? t_waypoints;
    [ThreadStatic] private static long[]? t_refs;
    [ThreadStatic] private static long[]? t_parents;
    [ThreadStatic] private static float[]? t_costs;
    [ThreadStatic] private static NearestPolyQuery? t_nearest;

    /// <summary>
    /// ⭐ R-220 — DotRecast's <c>FindNearestPoly</c> allocates a <c>DtFindNearestPolyQuery</c> per call; this is the same search
    /// (its <c>Process</c> rule, verbatim) as a reusable per-thread object, run through the public <c>QueryPolygons</c>.
    /// </summary>
    private sealed class NearestPolyQuery : IDtPolyQuery
    {
        private DtNavMeshQuery _query = null!;
        private RcVec3f _center;
        private float _nearestDistanceSqr;
        public long NearestRef;
        public RcVec3f NearestPt;

        public NearestPolyQuery Reset(DtNavMeshQuery query, RcVec3f center)
        {
            _query = query; _center = center;
            _nearestDistanceSqr = float.MaxValue; NearestRef = 0; NearestPt = center;
            return this;
        }

        public void Process(DtMeshTile tile, ReadOnlySpan<int> polys, ReadOnlySpan<long> refs, int count)
        {
            for (int i = 0; i < count; i++)
            {
                long r = refs[i];
                _query.ClosestPointOnPoly(r, _center, out var closest, out bool overPoly);
                var diff = RcVec3f.Subtract(_center, closest);
                float d;
                if (overPoly)
                {
                    d = MathF.Abs(diff.Y) - tile.data.header.walkableClimb;
                    d = d > 0f ? d * d : 0f;
                }
                else d = diff.LengthSquared();
                if (d < _nearestDistanceSqr) { NearestPt = closest; _nearestDistanceSqr = d; NearestRef = r; }
            }
        }
    }

    /// <summary>⭐ R-220 — <c>FindNearestPoly</c> without its per-call allocation.</summary>
    private static DtStatus FindNearestPoly(DtNavMeshQuery query, RcVec3f center, IDtQueryFilter filter, out long nearestRef, out RcVec3f nearestPt)
        => FindNearestPoly(query, center, SearchExtents, filter, out nearestRef, out nearestPt);

    private static DtStatus FindNearestPoly(DtNavMeshQuery query, RcVec3f center, RcVec3f extents, IDtQueryFilter filter, out long nearestRef, out RcVec3f nearestPt)
    {
        var q = (t_nearest ??= new NearestPolyQuery()).Reset(query, center);
        var status = query.QueryPolygons(center, extents, filter, q);
        nearestRef = status.Failed() ? 0 : q.NearestRef;
        nearestPt  = status.Failed() ? center : q.NearestPt;
        return status;
    }

    private Snapshot _snapshot = new(new Dictionary<NavLayerMask, LayerState>(), 0);

    /// <summary>The published snapshot — read it ONCE per query.</summary>
    private Snapshot Current => Volatile.Read(ref _snapshot);

    /// <summary>⭐ CE-4624 (rails, diagnostics) — the filter a query of <paramref name="layerMask"/> judged by <paramref name="doors"/> uses on the first layer the mask names; null when no such layer.</summary>
    public DoorAwareQueryFilter? FilterFor(DoorStates? doors, uint layerMask)
    {
        var s = Current;
        for (int i = 0; i < s.Masks.Length; i++)
            if (((uint)s.Masks[i] & layerMask) != 0) return s.States[i].FilterFor(doors, layerMask);
        return null;
    }

    // ── Construction ─────────────────────────────────────────────────────────

    /// <summary>
    /// Constructs an empty provider.  Call <see cref="Rebake"/> to load meshes.
    /// </summary>
    public DotRecastNavmeshProvider() { }

    /// <summary>⭐ <c>CE-5096</c> — the longest corridor (polygons) a path query returns: its mesh's recipe's (<see cref="NavmeshBakeSettings.MaxPath"/>).</summary>
    public int MaxPath { get; init; } = NavmeshBakeSettings.Default.MaxPath;

    /// <summary>⭐ <c>CE-5096</c> — the most corners (waypoints) a path of this provider keeps; the outer mesh's is its recipe's <see cref="NavmeshBakeSettings.MaxPath"/>.</summary>
    public int MaxStraight { get; init; } = 256;

    /// <summary>⭐ <c>CE-5096</c> — a path with more corners than <see cref="MaxStraight"/> is reported INCOMPLETE, never as a shorter whole one (the outer mesh's).</summary>
    public bool TruncationIsPartial { get; init; }

    private DtStraightPath[] StraightBuffer() => t_straight is { } b && b.Length >= MaxStraight ? b : (t_straight = new DtStraightPath[MaxStraight]);
    private NavWaypoint[] WaypointBuffer() => t_waypoints is { } b && b.Length >= MaxStraight ? b : (t_waypoints = new NavWaypoint[MaxStraight]);

    /// <summary>⭐ <c>CE-5096</c> (B5 ③) — the crossing links of this mesh, by user id − <see cref="CrossingLinks.FirstUserId"/>: a path that takes one follows its road.</summary>
    public IReadOnlyList<CrossingLinks.Crossing>? Crossings { get; }

    /// <summary>⭐ <c>CE-5096</c> — when set (the outer mesh's), every path corner takes its height from the ground: the coarse mesh is metres off at a cliff edge.
    /// A crossing's road points carry their own (deck) heights.</summary>
    public Func<float, float, float>? HeightAt { get; init; }

    private Vector3 Corner(RcVec3f p)
    {
        var v = ToVector3(p);
        return HeightAt == null ? v : new Vector3(v.X, v.Y, HeightAt(v.X, v.Y));
    }

    /// <summary>The crossing a straight-path corner enters by, when it is one's off-mesh start.</summary>
    private CrossingLinks.Crossing? CrossingAt(DtNavMesh nav, in DtStraightPath corner)
    {
        if (Crossings == null || (corner.flags & DtStraightPathFlags.DT_STRAIGHTPATH_OFFMESH_CONNECTION) == 0 || corner.refs == 0) return null;
        nav.GetTileAndPolyByRefUnsafe(corner.refs, out var tile, out var poly);
        if (poly == null || (poly.flags & (Fdp.Toolkit.Navigation.NavPolyFlags.Cross | Fdp.Toolkit.Navigation.NavPolyFlags.Ford)) == 0) return null;
        int i = tile.data.offMeshCons[poly.index - tile.data.header.offMeshBase].userId - CrossingLinks.FirstUserId;
        return (uint)i < (uint)Crossings.Count ? Crossings[i] : null;
    }

    /// <summary>⭐ <c>CE-5096</c> — does the mesh hold one of the mask's layers?</summary>
    internal bool HasLayer(uint layerMask)
    {
        var snap = Current;
        for (int i = 0; i < snap.Masks.Length; i++) if (((uint)snap.Masks[i] & layerMask) != 0) return true;
        return false;
    }

    // ⭐ R-220 — per-thread scratch, grown to the largest provider's cap on this thread
    private long[] CorridorBuffer() => t_polyPath is { } b && b.Length >= MaxPath ? b : (t_polyPath = new long[MaxPath]);

    /// <summary>
    /// Constructs a provider from a pre-baked set of navmeshes (one per layer bit).
    /// </summary>
    /// <param name="meshes">Map from single-bit <see cref="NavLayerMask"/> to its <see cref="DtNavMesh"/>.</param>
    public DotRecastNavmeshProvider(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes)
    {
        var layers = new Dictionary<NavLayerMask, LayerState>();
        foreach (var kv in meshes)
            layers[kv.Key] = new LayerState(kv.Value);
        _snapshot = new Snapshot(layers, 1);
    }

    /// <summary>
    /// ⭐ Buildings Stage 5c — a provider over meshes baked with <paramref name="doorways"/>: each layer maps its doorway polygons to
    /// their doors and judges them through a <see cref="DoorAwareQueryFilter"/> — by the caller's <see cref="DoorStates"/> when a query
    /// passes one (R-219), else by the doors as <paramref name="world"/> authored them.
    /// The Infantry layer may use a closed door (at a cost); every other layer never uses a doorway (§3j "5c" N2).
    /// </summary>
    public DotRecastNavmeshProvider(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes, Fdp.Toolkit.Terrain.TerrainWorld world,
        IReadOnlyList<NavDoorways.Volume> doorways)
        => _snapshot = new Snapshot(DoorAwareLayers(meshes, world, doorways, null, null), 1);

    /// <summary>⭐ <c>CE-5096</c> — a second mesh of one world (the sparse terrain's outer): its under-fire cost builders take their own (domain, layer) slots, so they
    /// never replace the fine mesh's.</summary>
    internal DotRecastNavmeshProvider(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes, Fdp.Toolkit.Terrain.TerrainWorld world, string domain,
        IReadOnlyList<CrossingLinks.Crossing>? crossings = null)
    {
        _underFireDomain = domain;
        Crossings = crossings;
        _snapshot = new Snapshot(DoorAwareLayers(meshes, world, Array.Empty<NavDoorways.Volume>(), domain, crossings), 1);
    }

    private readonly string? _underFireDomain;

    /// <summary>
    /// ⭐⭐ CE-3829 (📄 DESIGN_Swimmers_On_The_Navmesh §1 R5, §4 ①) — a provider equal to <paramref name="from"/> but for ONE layer: <paramref name="layer"/> answers from
    /// <paramref name="mesh"/> (the hull carve's copy-on-write mesh), its doorways and minefields mapped as a bake maps them, and its hull polygons → hulls (<see cref="NavDoorways.HullPolys"/>).
    /// Every other layer's state is SHARED with <paramref name="from"/> (immutable: R-218). <paramref name="from"/> is left exactly as it was. ⚠ The under-fire cost builder of the new mesh is
    /// registered by <see cref="RegisterUnderFire"/> — on the frame thread, when it is published (UnderFireSight runs in the serial pre-pass).
    /// </summary>
    internal DotRecastNavmeshProvider(DotRecastNavmeshProvider from, NavLayerMask layer, DtNavMesh mesh, Fdp.Toolkit.Terrain.TerrainWorld world,
        IReadOnlyList<NavDoorways.Volume> doorways, IReadOnlyList<NavDoorways.Volume> hulls, IReadOnlyDictionary<long, ulong> tileKeys)
    {
        var old = from.Current;
        var layers = new Dictionary<NavLayerMask, LayerState>(old.Layers.Count);
        foreach (var kv in old.Layers) layers[kv.Key] = kv.Value;
        var doorPolys = NavDoorways.DoorPolys(mesh, doorways);
        var filter = new DoorAwareQueryFilter(doorPolys, DoorStates.Authored(world), canOpenDoors: layer == NavLayerMask.Infantry,
            NavDoorways.MinefieldPolys(mesh, world), NavDoorways.CountArea(mesh, NavDoorways.TrenchArea)) { GarageDoors = NavDoorways.GarageDoors(world) }   // ⭐ CE-13292
            .WithHulls(NavDoorways.HullPolys(mesh, hulls));
        layers[layer] = new LayerState(mesh, filter);
        _snapshot = new Snapshot(layers, unchecked(old.Version + 1));
        TileMetres = from.TileMetres;
        MaxPath = from.MaxPath;
        TileKeys = tileKeys;
        _carved = (layer, doorPolys, world);
    }

    private readonly (NavLayerMask Layer, IReadOnlyDictionary<long, int> DoorPolys, Fdp.Toolkit.Terrain.TerrainWorld World)? _carved;

    /// <summary>⭐ CE-3829 — registers the carved layer's under-fire cost builder (the bake's <c>DoorAwareLayers</c> step), on the frame thread when this provider is published.</summary>
    internal void RegisterUnderFire()
    {
        if (_carved is not { } c || !Current.Layers.TryGetValue(c.Layer, out var ls)) return;
        Fdp.Toolkit.Terrain.UnderFireSight.RegisterCostBuilder(c.World, c.Layer, new UnderFirePolyMap(ls.NavMesh, c.DoorPolys));
    }

    /// <summary>⭐ CE-3829 — the Detour mesh of <paramref name="layer"/> in the published snapshot (the hull carve copies its tiles), or null.</summary>
    internal DtNavMesh? MeshOf(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.NavMesh : null;

    /// <summary>⭐ CE-3829 — how many hull polygons <paramref name="layer"/>'s filter knows (a rail reads it).</summary>
    public int HullPolyCount(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.Filter.HullPolyCount : 0;

    private static Dictionary<NavLayerMask, LayerState> DoorAwareLayers(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes,
        Fdp.Toolkit.Terrain.TerrainWorld world, IReadOnlyList<NavDoorways.Volume> doorways, string? domain, IReadOnlyList<CrossingLinks.Crossing>? crossings)
    {
        var layers = new Dictionary<NavLayerMask, LayerState>();
        foreach (var kv in meshes)
        {
            var doorPolys = NavDoorways.DoorPolys(kv.Value, doorways);
            layers[kv.Key] = new LayerState(kv.Value, new DoorAwareQueryFilter(
                doorPolys, DoorStates.Authored(world), canOpenDoors: kv.Key == NavLayerMask.Infantry,
                NavDoorways.MinefieldPolys(kv.Value, world),   // ⭐ CE-4624 MS-T3 — the minefield polygons → (field, cells, lane), priced per side
                NavDoorways.CountArea(kv.Value, NavDoorways.TrenchArea))   // ⭐ CE-13016 (TR-3) — trenches ⇒ infantry prices them below 1 and scales its heuristic
            { CrossingMap = crossings == null ? null : NavDoorways.CrossingPolys(kv.Value, crossings), GarageDoors = NavDoorways.GarageDoors(world) });   // ⭐ CE-13292 — the doorways a vehicle uses
            // ⭐ CE-2468 UF-5 (K4) — the mesh's route cost under fire, built per side by the serial sight pass (UnderFireSight), keyed by this layer's door-poly map
            Fdp.Toolkit.Terrain.UnderFireSight.RegisterCostBuilder(world, domain == null ? kv.Key : (domain, kv.Key), new UnderFirePolyMap(kv.Value, doorPolys));   // ⭐ CE-5096 — (domain, layer)
        }
        return layers;
    }

    /// <summary>⭐ Stage 5c — how many polygons of <paramref name="layer"/> are doorway polygons (a rail reads it).</summary>
    public int DoorPolyCount(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.Filter.DoorPolyCount : 0;

    /// <summary>⭐ CE-4624 MS-T3 — how many polygons of <paramref name="layer"/> belong to a minefield (a rail reads it).</summary>
    public int MinefieldPolyCount(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.Filter.MinefieldPolyCount : 0;

    /// <summary>⭐ CE-13016 — how many polygons of <paramref name="layer"/> are trench floors (a rail reads it).</summary>
    public int TrenchPolyCount(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.Filter.TrenchPolyCount : 0;

    /// <summary>⭐ CE-4624 MS-T3 — the minefield polygon map of <paramref name="layer"/> (a rail reads it), or null.</summary>
    public MinefieldPolyMap? MinefieldPolys(NavLayerMask layer) => Current.Layers.TryGetValue(layer, out var ls) ? ls.Filter.Minefields : null;

    // ── ⭐ CE-3133 — debug geometry for the map's Navmesh layer (docs/DESIGN_Terrain_Combat_Tuning.md §5c) ──────────

    /// <inheritdoc/>
    public NavmeshDebugMesh? DebugMesh(NavLayerMask layer)
    {
        var snapshot = Current;
        return snapshot.Layers.TryGetValue(layer, out var ls) ? ls.DebugMesh(layer, snapshot.Version) : null;
    }

    /// <summary>Every polygon of every tile (off-mesh links skipped), Y-up → engine Z-up, each with its door (−1 for ground).</summary>
    private static NavmeshDebugMesh ExportDebugMesh(DtNavMesh mesh, DoorAwareQueryFilter filter, NavLayerMask layer, uint version)
    {
        var vertices = new List<Vector3>();
        var start = new List<int> { 0 };
        var doors = new List<int>();
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            var data = tile.data;
            long baseRef = mesh.GetPolyRefBase(tile);
            for (int p = 0; p < data.header.polyCount; p++)
            {
                var poly = data.polys[p];
                if (poly.GetPolyType() == DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION) continue;
                for (int j = 0; j < poly.vertCount; j++)
                {
                    int v = poly.verts[j] * 3;
                    vertices.Add(ToVector3(new RcVec3f(data.verts[v], data.verts[v + 1], data.verts[v + 2])));
                }
                start.Add(vertices.Count);
                doors.Add(filter.DoorOf(baseRef | (long)p));
            }
        }
        return new NavmeshDebugMesh(layer, version, vertices.ToArray(), start.ToArray(), doors.ToArray());
    }

    // ── NavMesh access (for DotRecastDtCrowdProvider construction) ───────────

    /// <summary>
    /// Returns the raw <see cref="DtNavMesh"/> for the given single-bit
    /// <paramref name="layer"/>, if it was supplied at construction or via
    /// <see cref="Rebake"/>.
    /// </summary>
    /// <param name="layer">Single-bit <see cref="NavLayerMask"/> (e.g. <c>NavLayerMask.Infantry</c>).</param>
    /// <param name="navMesh">The baked mesh, or <c>null</c> if the layer was not baked.</param>
    /// <returns>True when the layer is present.</returns>
    public bool TryGetNavMesh(NavLayerMask layer, out DtNavMesh? navMesh)
    {
        if (Current.Layers.TryGetValue(layer, out var ls))
        {
            navMesh = ls.NavMesh;
            return true;
        }
        navMesh = null;
        return false;
    }

    // ── Rebake ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Replaces all navmeshes with a new baked set and increments <see cref="QueryVersion"/>. ⭐ P1 (R-218): safe while other threads
    /// query — they finish on the snapshot they already hold. Concurrent CALLS of Rebake are last-writer-wins (one writer expected).
    /// <para>⚠ The new layers carry the plain filter; the door-aware rebake is the overload taking the world (P2, <see cref="RecastNavmeshFactory.Rebake"/>).</para>
    /// </summary>
    public void Rebake(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes)
    {
        // ⭐ P1 — build a NEW snapshot and swap it in; the old one is left to the queries still holding it (and the GC).
        var layers = new Dictionary<NavLayerMask, LayerState>();
        foreach (var kv in meshes)
            layers[kv.Key] = new LayerState(kv.Value);
        Volatile.Write(ref _snapshot, new Snapshot(layers, unchecked(Current.Version + 1)));
    }

    /// <summary>
    /// ⭐ R-218 P2 — the door-aware rebake: like <see cref="Rebake(IReadOnlyDictionary{NavLayerMask, DtNavMesh})"/>, with each layer's
    /// doorway polygons mapped to their doors (Stage 5c). <see cref="RecastNavmeshFactory.Rebake"/> calls it after a touched-tile bake.
    /// </summary>
    public void Rebake(IReadOnlyDictionary<NavLayerMask, DtNavMesh> meshes, Fdp.Toolkit.Terrain.TerrainWorld world,
        IReadOnlyList<NavDoorways.Volume> doorways)
        => Volatile.Write(ref _snapshot, new Snapshot(DoorAwareLayers(meshes, world, doorways, _underFireDomain, Crossings), unchecked(Current.Version + 1)));

    // ── INavmeshProvider ─────────────────────────────────────────────────────

    /// <inheritdoc/>
    public bool IsWalkable(Vector3 position, uint layerMask = 0xFFFFFFFF)
        => TryFindNearestPoly(position, layerMask, out _, out _);

    /// <inheritdoc/>
    /// <inheritdoc/>
    public bool ProjectNear(Vector3 position, float radius, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
    {
        var rc = ToRcVec(position);
        var extents = new RcVec3f(radius, MathF.Max(SearchExtents.Y, radius * 0.5f), radius);
        var snap = Current;
        for (int li = 0; li < snap.States.Length; li++)
        {
            if (((uint)snap.Masks[li] & layerMask) == 0) continue;
            var ls = snap.States[li];
            var status = FindNearestPoly(ls.Query, rc, extents, PositionFilter(ls, layerMask), out long r, out RcVec3f np);   // ⭐ CE-3824
            if (status.Succeeded() && r != 0) { snapped = ToVector3(np); return true; }
        }
        snapped = position;
        return false;
    }

    public bool ProjectToNavmesh(Vector3 position, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
    {
        if (TryFindNearestPoly(position, layerMask, out var layer, out var nearestPt))
        {
            // nearestPt is already the closest point on the mesh surface.
            snapped = ToVector3(nearestPt);
            return true;
        }
        snapped = position;
        return false;
    }

    /// <inheritdoc/>
    public int SampleNavmeshPoints(Vector3 center, float radius, Span<Vector3> results, uint layerMask = 0xFFFFFFFF)
    {
        long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
        int n = SampleNavmeshPointsCore(center, radius, results, layerMask);
        Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Sample, t0);
        return n;
    }

    // ⭐ CE-3427 — the navmesh's cost per query kind (docs/DESIGN_Scale_Rig.md §6)
    /// <summary>⭐ CE-3914 — is this corridor polygon an off-mesh link (a jump, climb, ladder, lift, shore crossing)?</summary>
    private static bool IsOffMesh(DtNavMesh nav, long polyRef)
    {
        if (polyRef == 0) return false;
        nav.GetTileAndPolyByRefUnsafe(polyRef, out _, out var poly);
        return poly != null && poly.GetPolyType() == 1;   // DT_POLYTYPE_OFFMESH_CONNECTION
    }

    /// <summary>⭐ CE-3720 / CE-3721 — the crossing kind of the off-mesh connection <paramref name="linkRef"/>, from its flag: a CLIMB (an earthwork's edge,
    /// <c>ClimbLinks</c>), a LADDER (<c>LadderLinks</c>), else a jump.</summary>
    private static TraversalKind LinkKindOf(DtNavMesh nav, long linkRef)
    {
        if (linkRef == 0) return TraversalKind.Jump;
        nav.GetTileAndPolyByRefUnsafe(linkRef, out _, out var poly);
        if (poly == null) return TraversalKind.Jump;
        if ((poly.flags & (Fdp.Toolkit.Navigation.NavPolyFlags.Cross | Fdp.Toolkit.Navigation.NavPolyFlags.Ford)) != 0) return TraversalKind.Walk;   // ⭐ CE-5096 — a crossing is road, not a jump
        if ((poly.flags & Fdp.Toolkit.Navigation.NavPolyFlags.Climb) != 0) return TraversalKind.Climb;
        if ((poly.flags & Fdp.Toolkit.Navigation.NavPolyFlags.Ladder) != 0) return TraversalKind.Ladder;
        if ((poly.flags & Fdp.Toolkit.Navigation.NavPolyFlags.Lift) != 0) return TraversalKind.Lift;   // ⭐ CE-3615
        if ((poly.flags & Fdp.Toolkit.Navigation.NavPolyFlags.Shore) != 0) return TraversalKind.OverSide;   // ⭐ CE-3826 — a shore link: up out of the water / down into it, the OverSide crossing
        return TraversalKind.Jump;
    }

    private static readonly int S_Sample = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.SampleNavmeshPoints");
    private static readonly int S_PathCosts = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PathCosts");
    private static readonly int S_PlanPath = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath");
    private static readonly int S_Nearest = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.NearestPoly");
    private static readonly int S_CirclePolys = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PathCosts.polysSearched (count)");
    private static readonly int S_CircleFallbacks = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PathCosts.fallbackPoints (count)");
    private static readonly int S_Iterations = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath.nodes (count)");
    private static readonly int S_Capped = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath.cappedSearches (count)");
    private static readonly int S_FindPath = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath.FindPath (A*)");
    private static readonly int S_Polys = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath.corridorPolys (count)");
    private static readonly int S_Truncated = Fdp.Toolkit.Diagnostics.QueryTimings.Slot("nav.PlanPath.truncatedAtMaxPath (count)");

    private int SampleNavmeshPointsCore(Vector3 center, float radius, Span<Vector3> results, uint layerMask)
    {
        if (results.IsEmpty) return 0;

        int count = 0;
        var rc    = ToRcVec(center);

        var refs    = t_refs    ??= new long[MaxPolys];    // ⭐ R-220 — per-thread scratch
        var parents = t_parents ??= new long[MaxPolys];
        var costs   = t_costs   ??= new float[MaxPolys];

        var snap = Current;   // ⭐ P1 — one snapshot for the whole query
        for (int li = 0; li < snap.States.Length; li++)
        {
            if (((uint)snap.Masks[li] & layerMask) == 0) continue;
            var ls = snap.States[li];

            // FindPolysAroundCircle gives all polygons within radius.
            ls.Query.FindPolysAroundCircle(
                startRef:     FindNearestPolyRef(ls, rc, layerMask),
                centerPos:    rc,
                radius:       radius,
                filter:       PositionFilter(ls, layerMask),   // ⭐ CE-3824
                resultRef:    refs.AsSpan(),
                resultParent: parents.AsSpan(),
                resultCost:   costs.AsSpan(),
                resultCount:  out int polyCount,
                maxResult:    MaxPolys);

            for (int i = 0; i < polyCount && count < results.Length; i++)
            {
                var center3 = ls.NavMesh.GetPolyCenter(refs[i]);
                results[count++] = ToVector3(center3);
            }
        }
        return count;
    }

    /// <inheritdoc/>
    public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => PathExists(from, to, layerMask, null);

    /// <inheritdoc/>
    public bool PathExists(Vector3 from, Vector3 to, uint layerMask, DoorStates? doors)
    {
        // ⭐ Stage 5c — a PARTIAL path (the search reached only the polygon nearest an unreachable goal) is NOT a path. Before
        //   doors could be locked it was rare (an island); a locked doorway makes it the normal answer for "into that room".
        var buf = WaypointBuffer();   // ⭐ R-220 — per-thread scratch
        return PlanPathCore(from, to, buf.AsSpan(0, 2), layerMask, doors, out bool complete) > 0 && complete;   // completeness is the poly path's
    }

    /// <inheritdoc/>
    public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => PathCost(from, to, layerMask, null);

    /// <inheritdoc/>
    public float PathCost(Vector3 from, Vector3 to, uint layerMask, DoorStates? doors)
    {
        var buf = WaypointBuffer();   // ⭐ R-220 — per-thread scratch
        int n   = PlanPathCore(from, to, buf.AsSpan(), layerMask, doors, out bool complete);
        if (n == 0 || !complete) return float.MaxValue;   // ⭐ Stage 5c — the contract: no (complete) path ⇒ MaxValue
        if (n == 1) return 0f;

        float cost = 0f;
        for (int i = 1; i < n; i++)
        {
            var d = buf[i].Position - buf[i - 1].Position;
            cost += d.Length();
        }
        return cost;
    }

    // ⭐ CE-3279 (b) — per-thread scratch for the one-search batch (R-220: no allocation once warm)
    private const int MaxCirclePolys = 65536;
    [ThreadStatic] private static CircleSearch? t_search;
    [ThreadStatic] private static long[]? t_goals;
    private long _pathCostFallbacks;

    /// <summary>⭐ CE-3279 — points <see cref="PathCosts"/> answered with a full path because its search ran out of room (diagnostics, rails).</summary>
    public long PathCostFallbacks => Interlocked.Read(ref _pathCostFallbacks);

    /// <summary>
    /// ⭐⭐ <c>CE-3279</c> (b) — ONE search from <paramref name="from"/> (<c>FindPolysAroundCircle</c>, a Dijkstra over the polygons
    /// within <paramref name="reach"/>) answers every point: the search tree's corridor to the polygon the point stands on, straightened
    /// exactly as <see cref="PlanPath(Vector3, Vector3, Span{NavWaypoint}, uint, DoorStates?)"/> straightens an A* corridor. 📐 Live on demo-city an
    /// A* per point cost 3.3 ms, 0.85 s of an EQS solve. ⚠ The search's corridor can differ from A*'s where two routes cost
    /// nearly the same, and a point reached only by a detour outside
    /// <paramref name="reach"/> reads as no path. When the search outgrows its buffer, the points it left unanswered get a full path.
    /// Returns the polygons searched (a full path counted as <see cref="FallbackPolygons"/>) — the EQS budget counts it (CE-3279 (c)).
    /// 📐 <see cref="MaxCirclePolys"/>: a flank 1.1 km away searched 9 587 polygons of demo-city (8 192 overflowed into full paths).
    /// </summary>
    public int PathCosts(Vector3 from, ReadOnlySpan<Vector3> to, Span<float> costs, float reach, uint layerMask, DoorStates? doors)
    {
        long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
        long b0 = Fdp.Toolkit.Diagnostics.QueryTimings.Bytes();
        long fallbacks = PathCostFallbacks;
        int n = PathCostsCore(from, to, costs, reach, layerMask, doors);
        Fdp.Toolkit.Diagnostics.QueryTimings.End(S_PathCosts, t0, b0);
        Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_CirclePolys, n);
        Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_CircleFallbacks, PathCostFallbacks - fallbacks);
        return n;
    }

    private int PathCostsCore(Vector3 from, ReadOnlySpan<Vector3> to, Span<float> costs, float reach, uint layerMask, DoorStates? doors)
    {
        costs[..to.Length].Fill(float.MaxValue);
        if (to.IsEmpty) return 0;
        int searched = 0;

        var search  = t_search ??= new CircleSearch(MaxCirclePolys);   // ⭐ CE-3427 — reused per thread: no garbage per query
        var goals   = t_goals is { } gl && gl.Length >= to.Length ? gl : (t_goals = new long[Math.Max(64, to.Length)]);
        var corridor = CorridorBuffer();             // ⭐ R-220 — the same per-thread scratch PlanPath uses
        var straight = StraightBuffer();
        int open = to.Length;
        bool overflow = false;
        var start = ToRcVec(from);

        var snap = Current;   // ⭐ P1 — one snapshot for the whole query
        for (int li = 0; li < snap.States.Length && open > 0; li++)
        {
            if (((uint)snap.Masks[li] & layerMask) == 0) continue;
            var ls = snap.States[li];
            var filter = ls.FilterFor(doors, (uint)layerMask);   // ⭐ R-219 — the caller's doors; CE-4369 the mover's woods
            var query = ls.Query;
            var startStatus = FindNearestPoly(query, start, filter, out long startRef, out _);
            if (startStatus.Failed() || startRef == 0) continue;

            // ⭐ CE-3427 — the goal polygons FIRST, so the search can stop once every one is settled (it flooded the whole reach before)
            for (int c = 0; c < to.Length; c++)
            {
                goals[c] = 0;
                if (costs[c] != float.MaxValue) continue;   // answered on an earlier layer
                var st = FindNearestPoly(query, ToRcVec(to[c]), filter, out long r, out _);
                if (!st.Failed()) goals[c] = r;
            }
            if (!search.Run(ls.NavMesh, startRef, start, reach, filter, goals.AsSpan(0, to.Length))) overflow = true;
            searched += search.Count;

            for (int c = 0; c < to.Length; c++)
            {
                if (costs[c] != float.MaxValue || goals[c] == 0) continue;
                int node = search.NodeOf(goals[c]);
                if (!search.Settled(node)) continue;
                var end = ToRcVec(to[c]);

                // the corridor the search reached the goal by (its parents back to the start), then straightened as PlanPath does
                int len = 0;
                for (int k = node; k >= 0 && len < MaxPath; k = search.Parent[k]) corridor[len++] = search.Refs[k];
                if (len == MaxPath) { overflow = true; continue; }   // left to the full path below
                corridor.AsSpan(0, len).Reverse();
                var ss = query.FindStraightPath(start, end, corridor.AsSpan(0, len), len, straight.AsSpan(), out int sc, MaxStraight,
                    DtStraightPathOptions.DT_STRAIGHTPATH_AREA_CROSSINGS);
                if (ss.Failed() || sc == 0) continue;
                float d = 0f;
                for (int i = 1; i < sc; i++) d += CrossingAt(ls.NavMesh, in straight[i - 1]) is { } road ? road.Length : RcVec3f.Distance(straight[i - 1].pos, straight[i].pos);   // ⭐ CE-5096
                costs[c] = d;
                open--;
            }
        }

        if (!overflow || open == 0) return searched;
        for (int c = 0; c < to.Length; c++)
        {
            if (costs[c] != float.MaxValue) continue;
            costs[c] = PathCost(from, to[c], layerMask, doors);
            Interlocked.Increment(ref _pathCostFallbacks);
            searched += FallbackPolygons;
        }
        return searched;
    }

    /// <summary>⭐ CE-3279 (c) — what a full path in place of the batch is counted as (polygons): 📐 one cost ~37 ms on demo-city.</summary>
    private const int FallbackPolygons = 8192;

    /// <inheritdoc/>
    public uint QueryVersion() => Current.Version;

    /// <inheritdoc/>
    public int PlanPath(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF)
        => PlanPathCore(from, to, waypoints, layerMask, null, out _);   // a partial path is still returned — the agent goes as near as it can

    /// <inheritdoc/>
    public int PlanPath(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask, DoorStates? doors)
        => PlanPathCore(from, to, waypoints, layerMask, doors, out _);

    /// <param name="complete">False when the polygon path stops short of the goal's polygon (DotRecast's partial result).</param>
    /// <param name="doors">⭐ R-219 — the caller's door states; null = the doors as the terrain authored them.</param>
    internal int PlanPathCore(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask, DoorStates? doors, out bool complete)
    {
        long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
        long b0 = Fdp.Toolkit.Diagnostics.QueryTimings.Bytes();
        int n = PlanPathTimed(from, to, waypoints, layerMask, doors, out complete);
        Fdp.Toolkit.Diagnostics.QueryTimings.End(S_PlanPath, t0, b0);
        return n;
    }

    /// <summary>
    /// ⭐ <c>CE-3427</c> — the most polygons one A* may expand before it answers with the best PARTIAL path it has (the polygon nearest the
    /// goal, <c>complete = false</c> — what an unreachable goal answers anyway). 📐 DotRecast's node pool has NO limit, so a search toward a goal
    /// it cannot reach expanded the whole connected mesh: on scale-1 (106 260 tiles) one path took up to 21.6 s and the solver made 5.5 MB of
    /// garbage a frame. A reachable path of the same corridor is unchanged below the cap (rail).
    /// </summary>
    public const int MaxSearchIterations = 20_000;

    /// <summary>⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §4 ③) — the A* expansions of THIS thread's last bounded search (against <see cref="MaxSearchIterations"/>): the rail reads a 600 m crossing's.</summary>
    [ThreadStatic] public static int LastSearchIterations;

    /// <summary>
    /// The A* toward <paramref name="endRef"/>, capped at <paramref name="maxIterations"/> expansions: ⭐ <c>CE-3427</c> — on THIS thread's
    /// <see cref="CircleSearch"/> (Detour's <c>FindPath</c> rules on reused arrays; DotRecast's node pool allocated 88 B per node per query),
    /// so it allocates nothing once warm. The corridor is written from the start (at most <paramref name="maxPath"/> polygons); when the goal
    /// was not reached it ends at the polygon nearest the goal (a partial result, as Detour's).
    /// </summary>
    public static DtStatus FindPathBounded(DtNavMeshQuery query, long startRef, long endRef, RcVec3f startPos, RcVec3f endPos,
        IDtQueryFilter filter, Span<long> path, out int pathCount, int maxPath, int maxIterations = MaxSearchIterations)
    {
        pathCount = 0;
        var search = t_search ??= new CircleSearch(MaxCirclePolys);
        float hScale = filter is DoorAwareQueryFilter daf ? daf.HeuristicScale : 1f;   // ⭐ CE-13016 (TR-3) — admissible under a factor below 1
        int last = search.RunAStar(query.GetAttachedNavMesh(), startRef, startPos, endRef, endPos, filter, maxIterations, out bool reached, out bool capped, hScale);
        LastSearchIterations = search.LastIterations;   // ⭐ CE-3824
        if (last < 0) return DtStatus.DT_FAILURE;
        Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Iterations, search.Count);
        if (capped) Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Capped, 1);   // the cap answered: a partial path
        int length = 0;
        for (int k = last; k >= 0; k = search.Parent[k]) length++;
        int at = length - 1;
        for (int k = last; k >= 0; k = search.Parent[k], at--)
            if (at < maxPath) path[at] = search.Refs[k];   // from the start; a corridor longer than maxPath keeps its first maxPath
        pathCount = Math.Min(length, maxPath);
        return reached ? DtStatus.DT_SUCCESS : DtStatus.DT_PARTIAL_RESULT;
    }

    private int PlanPathTimed(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask, DoorStates? doors, out bool complete)
    {
        complete = false;
        if (waypoints.Length < 2) return 0;

        var polyPathBuf = CorridorBuffer();             // ⭐ R-220 — per-thread scratch
        var straightBuf = StraightBuffer();

        // Try each matching layer; use the first that finds a complete path.
        var snap = Current;   // ⭐ P1 — one snapshot for the whole query
        for (int li = 0; li < snap.States.Length; li++)
        {
            if (((uint)snap.Masks[li] & layerMask) == 0) continue;
            var ls = snap.States[li];
            var filter = ls.FilterFor(doors, (uint)layerMask);   // ⭐ R-219 — judged by the caller's doors (R-220: this thread's working copy, no allocation); CE-4369 the mover's woods

            var startPos = ToRcVec(from);
            var endPos   = ToRcVec(to);

            // Find start and end polys.
            var startStatus = FindNearestPoly(ls.Query, startPos, filter, out long startRef, out _);
            var endStatus   = FindNearestPoly(ls.Query, endPos,   filter, out long endRef,   out _);
            // ⭐⭐ CE-3829 (R5) — a goal ON a cut hull (its side, a ladder, the deck over the water): this query boards THAT hull — its cut opens for it alone, at a price that keeps the route
            //   round the hull to the nearest way in (DESIGN_Swimmers_On_The_Navmesh §1 R5: "that request's filter ignores its own goal's cut")
            if (ls.Filter.HullPolyCount > 0 && NavLayerSelection.MaySwim(layerMask))
            {
                var any = ls.BoardingFilter(doors, (uint)layerMask, DoorAwareQueryFilter.AnyHull);
                FindNearestPoly(ls.Query, endPos, GoalHullExtents, any, out long goalRef, out RcVec3f goalPt);
                int hull = goalRef != 0 ? any.HullOf(goalRef) : -1;
                if (hull >= 0 && MathF.Abs(goalPt.X - endPos.X) + MathF.Abs(goalPt.Z - endPos.Z) < GoalOnHullM)
                {
                    filter = ls.BoardingFilter(doors, (uint)layerMask, hull);
                    startStatus = FindNearestPoly(ls.Query, startPos, filter, out startRef, out _);
                    endStatus = FindNearestPoly(ls.Query, endPos, filter, out endRef, out _);
                }
                else any.BoardHull(-1);
            }

            if (startStatus.Failed() || startRef == 0) continue;
            if (endStatus.Failed()   || endRef   == 0) continue;

            // Polygon path.
            long tf = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();   // ⭐ CE-3427 — the A* alone
            var pathStatus = FindPathBounded(ls.Query, startRef, endRef, startPos, endPos, filter, polyPathBuf.AsSpan(), out int pathCount, MaxPath);
            Fdp.Toolkit.Diagnostics.QueryTimings.End(S_FindPath, tf);
            Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Polys, pathCount);
            if (pathCount >= MaxPath) Fdp.Toolkit.Diagnostics.QueryTimings.Add(S_Truncated, 1);   // the corridor hit MaxPath: a partial path

            if (pathStatus.Failed() || pathCount == 0) continue;

            // Straight path (the actual waypoints along the corridor).
            var straightStatus = ls.Query.FindStraightPath(
                startPos, endPos,
                polyPathBuf.AsSpan(0, pathCount),
                pathCount,
                straightBuf.AsSpan(),
                out int straightCount,
                MaxStraight,
                // ⭐ CE-3111 (live) — a vertex where the AREA changes (a doorway's own area, 5c), not at every polygon edge: the
                //   fine tiles over a building cut a corner into 10 cm segments, and the mover's tangent-following overshot them
                //   (bt-doors: the Visitor ran 1.4 m inside the house wall and passed the back door's mark out of reach).
                //   ⛔ SUPERSEDED: DT_STRAIGHTPATH_ALL_CROSSINGS (5c), which the door mark never needed.
                DtStraightPathOptions.DT_STRAIGHTPATH_AREA_CROSSINGS);

            if (straightStatus.Failed() || straightCount == 0) continue;

            complete = polyPathBuf[pathCount - 1] == endRef;
            if (TruncationIsPartial && (straightStatus.Value & DtStatus.DT_BUFFER_TOO_SMALL.Value) != 0) complete = false;   // ⭐ CE-5096 — more corners than the buffer
            int count = 0, taken = 0;
            for (; taken < straightCount && count < waypoints.Length; taken++)
            {
                var corner = Corner(straightBuf[taken].pos);
                waypoints[count++] = new NavWaypoint
                {
                    Position  = corner,
                    // ⭐ Stage 5c — a corner on a doorway polygon is a door crossing (N4: carried to the agent in 5d)
                    // ⭐ CE-4623 AB-6 — a point where the corridor takes an off-mesh JUMP link is a jump waypoint
                    // ⭐ CE-13062 (V-trench VT-11) — and one whose link is a CLIMB (an earthwork's edge, NavPolyFlags.Climb) is a climb waypoint: the walker runs the climb there
                    Traversal = filter.DoorOf(straightBuf[taken].refs) >= 0 ? TraversalKind.Door
                        : (straightBuf[taken].flags & DtStraightPathFlags.DT_STRAIGHTPATH_OFFMESH_CONNECTION) != 0
                            ? LinkKindOf(ls.NavMesh, straightBuf[taken].refs) : TraversalKind.Walk,
                };
                // ⭐ CE-3914 — a start ON an off-mesh link's own start: Detour merges the link point into the start and keeps only the START flag, so the
                //   corridor's first step being the link is the one trace left. 📐 front-trench-exit e=33 (behaviors' note): the Climb mark was lost and the man
                //   stood at the wall's foot. Only when Detour did NOT emit the link point itself (else the start would be marked though the link is further on).
                if (taken == 0 && waypoints[0].Traversal == TraversalKind.Walk && pathCount > 1 && IsOffMesh(ls.NavMesh, polyPathBuf[1])
                    && (straightCount < 2 || (straightBuf[1].flags & DtStraightPathFlags.DT_STRAIGHTPATH_OFFMESH_CONNECTION) == 0))
                    waypoints[0] = waypoints[0] with { Traversal = LinkKindOf(ls.NavMesh, polyPathBuf[1]) };
                // ⭐⭐ CE-5096 (B5 ③) — a crossing is driven along its ROAD: its points between the ends, from the end the path came in by
                if (CrossingAt(ls.NavMesh, in straightBuf[taken]) is { } crossing)
                {
                    var road = crossing.Path;
                    bool forward = Vector2.DistanceSquared(new(road[0].X, road[0].Y), new(corner.X, corner.Y)) <= Vector2.DistanceSquared(new(road[^1].X, road[^1].Y), new(corner.X, corner.Y));
                    for (int k = 1; k + 1 < road.Length && count < waypoints.Length; k++)
                        waypoints[count++] = new NavWaypoint { Position = road[forward ? k : road.Length - 1 - k], Traversal = TraversalKind.Walk };
                }
            }
            // a buffer of the provider's own size that still could not hold the road is a truncated path (a caller's short span is its own business)
            if (TruncationIsPartial && waypoints.Length >= MaxStraight && taken < straightCount) complete = false;
            return count;
        }
        return 0;
    }

    // ── Private helpers ──────────────────────────────────────────────────────

    /// <summary>
    /// Tries to find the nearest polygon to <paramref name="position"/> in any layer
    /// matching <paramref name="layerMask"/>.
    /// Returns true and sets <paramref name="layerState"/> + <paramref name="nearestPt"/>
    /// on success.
    /// </summary>
    private bool TryFindNearestPoly(
        Vector3             position,
        uint                layerMask,
        out LayerState?     layerState,
        out RcVec3f         nearestPt)
    {
        long t0 = Fdp.Toolkit.Diagnostics.QueryTimings.Begin();
        bool ok = TryFindNearestPolyCore(position, layerMask, out layerState, out nearestPt);
        Fdp.Toolkit.Diagnostics.QueryTimings.End(S_Nearest, t0);
        return ok;
    }

    private bool TryFindNearestPolyCore(Vector3 position, uint layerMask, out LayerState? layerState, out RcVec3f nearestPt)
    {
        var rc = ToRcVec(position);

        var snap = Current;   // ⭐ P1 — one snapshot for the whole query
        for (int li = 0; li < snap.States.Length; li++)
        {
            if (((uint)snap.Masks[li] & layerMask) == 0) continue;
            var ls = snap.States[li];

            var status = FindNearestPoly(ls.Query, rc, PositionFilter(ls, layerMask), out long nearestRef, out RcVec3f np);   // ⭐ CE-3824

            if (status.Succeeded() && nearestRef != 0)
            {
                layerState = ls;
                nearestPt  = np;
                return true;
            }
        }

        layerState = null;
        nearestPt  = rc;
        return false;
    }

    /// <summary>
    /// Returns the nearest polygon reference or 0 if not found.
    /// Used internally for sampling.
    /// </summary>
    private static long FindNearestPolyRef(LayerState ls, RcVec3f pos, uint layerMask = 0u)
    {
        FindNearestPoly(ls.Query, pos, PositionFilter(ls, layerMask), out long r, out _);
        return r;
    }

    /// <summary>
    /// ⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — the filter a POSITION query (is it walkable, project onto the mesh, sample round a point) uses: the layer's own
    /// (the shore band's water closed — what EQS, placement and cover ask with) unless the mask MAY SWIM, then the mask's (the water open). ⛔ No other modifier changes a position query (as before).
    /// </summary>
    private static DoorAwareQueryFilter PositionFilter(LayerState ls, uint layerMask)
        => NavLayerSelection.MaySwim(layerMask) ? ls.FilterFor(null, layerMask) : ls.Filter;

    // ── Coordinate helpers ───────────────────────────────────────────────────

    /// <summary>
    /// Engine (Z-up: X east, Y north, Z up) → DotRecast (Y-up: X east, Y up, Z north): <c>(x, y, z) → (x, z, y)</c>.
    /// The ONLY place an input leaves the engine's coordinate system.
    /// </summary>
    private static RcVec3f ToRcVec(Vector3 v) => new(v.X, v.Z, v.Y);

    /// <summary>
    /// DotRecast (Y-up) → engine (Z-up): <c>(x, y, z) → (x, z, y)</c>. The ONLY place an output enters the engine's
    /// coordinate system.
    /// </summary>
    private static Vector3 ToVector3(RcVec3f v) => new(v.X, v.Z, v.Y);
}
