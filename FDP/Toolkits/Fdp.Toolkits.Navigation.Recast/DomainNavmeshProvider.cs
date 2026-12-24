#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>Which of a sparse terrain's meshes a point lies on.</summary>
public enum NavDomain : byte
{
    /// <summary>Inside an inset's rectangle: the fine mesh.</summary>
    Inset,
    /// <summary>Within the ring round an inset: both meshes.</summary>
    Ring,
    /// <summary>Everywhere else: the coarse outer mesh.</summary>
    Outer,
}

/// <summary>
/// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ②, B6 ① point routing; 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.2) — ONE navmesh over a sparse terrain:
/// the FINE mesh over each inset and its ring, the coarse OUTER mesh everywhere else. Every query is routed by where its points lie, so its callers stay as they are.
/// Made by <see cref="RecastNavmeshFactory"/> for a world with an outer — every host that builds a navmesh gets it by construction.
/// <list type="bullet">
/// <item>A position query asks the point's mesh; in a ring BOTH, and the nearer snap answers. ⛔ Fine-first was wrong (CE-5097): the fine mesh stops an agent
/// radius inside the ring's outer edge and its search box still reaches a point there, so a walker coming in from the outer read "off the mesh" and was held.</item>
/// <item>A path query with both ends on ONE mesh (the same inset, or both outside every inset's interior) is that mesh's. Ends on different meshes are joined
/// through the ring PORTALS (B6 ②, the other half of this class).</item>
/// <item>Every point the outer mesh returns takes its height from the ground: the coarse mesh is metres off at a cliff edge (§19.1). A crossing link's road points
/// stand on their deck (<see cref="CrossingLinks"/>).</item>
/// <item>A mask with no land layer (a boat's) asks the fine provider, which holds the water layers as before (B7 moves them).</item>
/// </list>
/// <para>⚠ Path and position queries allocate nothing once warm (per-thread scratch), as the providers it wraps.</para>
/// </summary>
public sealed partial class DomainNavmeshProvider : INavmeshProvider, INavmeshDebugGeometry, INavmeshTileKeys
{
    private const uint Land = (uint)(NavLayerMask.Infantry | NavLayerMask.Vehicle);
    /// <summary>The widest spacing of the outer's sample lattice (m).</summary>
    private const float SampleSpacingM = 25f;

    private readonly TerrainWorld _world;
    private readonly float _ring;

    /// <summary>The fine mesh (insets ⊕ rings, and the water layers); null when nothing there is walkable.</summary>
    public DotRecastNavmeshProvider? Fine { get; }
    /// <summary>The coarse mesh over the outer ground; null when nothing there is walkable.</summary>
    public DotRecastNavmeshProvider? Outer { get; }

    public DomainNavmeshProvider(DotRecastNavmeshProvider? fine, DotRecastNavmeshProvider? outer, TerrainWorld world)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _ring = TerrainWorldMesh.InsetRingMetres(world);
        Fine = fine; Outer = outer;
        BuildPortals();
    }

    // ── the domain of a point ────────────────────────────────────────────────────────────────

    /// <summary>The inset whose rectangle or ring holds the point (−1: none), and whether the outer mesh serves it.</summary>
    private void Locate(Vector3 p, out int inset, out bool outer)
    {
        var insets = _world.Insets;
        int ring = -1;
        for (int i = 0; i < insets.Count; i++)
        {
            var s = insets[i];
            if (s.InRect(p.X, p.Y)) { inset = i; outer = false; return; }
            if (ring < 0 && s.DistanceTo(p.X, p.Y) <= _ring) ring = i;
        }
        inset = ring; outer = true;
    }

    /// <summary>Where <paramref name="position"/> lies.</summary>
    public NavDomain DomainOf(Vector3 position)
    {
        Locate(position, out int inset, out bool outer);
        return !outer ? NavDomain.Inset : inset >= 0 ? NavDomain.Ring : NavDomain.Outer;
    }

    /// <summary>The mesh a path between two points is planned on, and the second to try when the first has no complete path (both ends in one ring).</summary>
    private void Pick(Vector3 from, Vector3 to, uint mask, out DotRecastNavmeshProvider? first, out DotRecastNavmeshProvider? second)
    {
        second = null;
        if ((mask & Land) == 0) { first = Fine; return; }
        Locate(from, out int a, out bool aOuter); Locate(to, out int b, out bool bOuter);
        bool fine = a >= 0 && a == b && Fine != null, outer = aOuter && bOuter && Outer != null;
        if (outer) outer = OuterSnap(from, SnapAcrossM, near: false, mask, out _) && OuterSnap(to, SnapAcrossM, near: false, mask, out _);
        first = fine ? Fine : outer ? Outer : null;
        if (fine && outer) second = Outer;
    }

    private Vector3 OnGround(Vector3 p) => new(p.X, p.Y, _world.GroundHeightAt(p.X, p.Y));

    /// <summary>The fine provider's own search half-width (m): how far across a point may snap and still be "on" the mesh.</summary>
    private const float SnapAcrossM = 2f;

    /// <summary>
    /// The nearest outer point within <paramref name="across"/> metres, on the ground. ⛔ The distance is checked here: Detour's nearest-polygon search accepts any
    /// polygon whose BOUNDING BOX meets the search box, and the coarse mesh's polygons are huge — 📐 land-mini: 901 of 1 029 river-centre points read as walkable
    /// while no polygon lies over the river.
    /// </summary>
    private bool OuterSnap(Vector3 position, float across, bool near, uint layerMask, out Vector3 snapped)
    {
        snapped = position;
        if (Outer == null || !(near ? Outer.ProjectNear(position, across, out var on, layerMask) : Outer.ProjectToNavmesh(position, out on, layerMask))) return false;
        float dx = on.X - position.X, dy = on.Y - position.Y;
        if (dx * dx + dy * dy > across * across) return false;
        snapped = OnGround(on);
        return true;
    }

    // ── position queries ─────────────────────────────────────────────────────────────────────

    public bool IsWalkable(Vector3 position, uint layerMask = 0xFFFFFFFF)
    {
        if ((layerMask & Land) == 0) return Fine?.IsWalkable(position, layerMask) ?? false;
        Locate(position, out int inset, out bool outer);
        if (inset >= 0 && Fine != null && Fine.IsWalkable(position, layerMask)) return true;
        return outer && OuterSnap(position, SnapAcrossM, near: false, layerMask, out _);
    }

    public bool ProjectToNavmesh(Vector3 position, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
    {
        snapped = position;
        if ((layerMask & Land) == 0) return Fine != null && Fine.ProjectToNavmesh(position, out snapped, layerMask);
        Locate(position, out int inset, out bool outer);
        bool fine = false;
        if (inset >= 0 && Fine != null) fine = Fine.ProjectToNavmesh(position, out snapped, layerMask);
        if (fine && (!outer || Across(position, snapped) <= OnIt)) return true;
        if (outer && OuterSnap(position, SnapAcrossM, near: false, layerMask, out var on) && (!fine || Across(position, on) < Across(position, snapped))) { snapped = on; return true; }
        if (fine) return true;
        snapped = position;
        return false;
    }

    /// <summary>How near across a snap is for the point to be ON that mesh, so the other one need not be asked (m).</summary>
    private const float OnIt = 0.01f;

    public bool ProjectNear(Vector3 position, float radius, out Vector3 snapped, uint layerMask = 0xFFFFFFFF)
    {
        snapped = position;
        if ((layerMask & Land) == 0) return Fine != null && Fine.ProjectNear(position, radius, out snapped, layerMask);
        Locate(position, out int inset, out bool outer);
        bool fine = false;
        if (inset >= 0 && Fine != null) fine = Fine.ProjectNear(position, radius, out snapped, layerMask);
        if (fine && (!outer || Across(position, snapped) <= OnIt)) return true;
        if (outer && OuterSnap(position, radius, near: true, layerMask, out var on) && (!fine || Across(position, on) < Across(position, snapped))) { snapped = on; return true; }
        if (fine) return true;
        snapped = position;
        return false;
    }

    /// <summary>⭐ Is there a mesh of one of the mask's layers where the point lies (§11.2)?</summary>
    public bool HasMeshAt(Vector3 position, uint layerMask = 0xFFFFFFFF)
    {
        if ((layerMask & Land) == 0) return Fine?.HasLayer(layerMask) ?? false;
        Locate(position, out int inset, out bool outer);
        return (inset >= 0 && (Fine?.HasLayer(layerMask) ?? false)) || (outer && (Outer?.HasLayer(layerMask) ?? false));
    }

    public int SampleNavmeshPoints(Vector3 center, float radius, Span<Vector3> results, uint layerMask = 0xFFFFFFFF)
    {
        if (results.IsEmpty) return 0;
        if ((layerMask & Land) == 0) return Fine?.SampleNavmeshPoints(center, radius, results, layerMask) ?? 0;
        bool reachesFine = false, wholly = false;
        var insets = _world.Insets;
        for (int i = 0; i < insets.Count; i++)
        {
            var s = insets[i];
            if (s.DistanceTo(center.X, center.Y) <= radius + _ring) reachesFine = true;
            if (center.X - radius >= s.Min.X - _ring && center.X + radius <= s.Max.X + _ring && center.Y - radius >= s.Min.Y - _ring && center.Y + radius <= s.Max.Y + _ring) wholly = true;
        }
        if (wholly && Fine != null) return Fine.SampleNavmeshPoints(center, radius, results, layerMask);
        if (!reachesFine) return SampleOuter(center, radius, results, layerMask);
        // a disc across a ring: both, the fine keeping at most half the slots
        int n = Fine?.SampleNavmeshPoints(center, radius, results[..Math.Max(1, results.Length / 2)], layerMask) ?? 0;
        return n + SampleOuter(center, radius, results[n..], layerMask);
    }

    /// <summary>A lattice over the disc (spacing min(radius / 3, 25 m)), strided EVENLY so a short span still covers it, each point snapped on the outer mesh.</summary>
    private int SampleOuter(Vector3 center, float radius, Span<Vector3> results, uint layerMask)
    {
        if (Outer == null || results.IsEmpty || !(radius > 0f)) return 0;
        float step = MathF.Min(radius / 3f, SampleSpacingM);
        int k = (int)(radius / step);
        int total = 0;
        for (int j = -k; j <= k; j++)
            for (int i = -k; i <= k; i++)
                if (OnLattice(center, radius, step, i, j)) total++;
        int take = Math.Min(total, results.Length), chosen = 0, at = 0, written = 0;
        for (int j = -k; j <= k && chosen < take; j++)
            for (int i = -k; i <= k && chosen < take; i++)
            {
                if (!OnLattice(center, radius, step, i, j)) continue;
                if (at++ != (int)((long)chosen * total / take)) continue;
                chosen++;
                if (OuterSnap(OnGround(new Vector3(center.X + i * step, center.Y + j * step, 0f)), SnapAcrossM, near: false, layerMask, out var on)) results[written++] = on;
            }
        return written;
    }

    // a lattice point of the disc that the outer serves (inside an inset's rectangle the fine mesh does)
    private bool OnLattice(Vector3 center, float radius, float step, int i, int j)
    {
        float dx = i * step, dy = j * step;
        if (dx * dx + dy * dy > radius * radius) return false;
        var insets = _world.Insets;
        for (int s = 0; s < insets.Count; s++)
            if (insets[s].InRect(center.X + dx, center.Y + dy)) return false;
        return true;
    }

    // ── path queries ─────────────────────────────────────────────────────────────────────────

    public bool PathExists(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => PathExists(from, to, layerMask, null);

    public bool PathExists(Vector3 from, Vector3 to, uint layerMask, DoorStates? doors)
    {
        if (Joins(from, to, layerMask)) { Joined(from, to, layerMask, doors, out bool whole); return whole; }
        Pick(from, to, layerMask, out var first, out var second);
        return first != null && (first.PathExists(from, to, layerMask, doors) || (second != null && second.PathExists(from, to, layerMask, doors)));
    }

    public float PathCost(Vector3 from, Vector3 to, uint layerMask = 0xFFFFFFFF) => PathCost(from, to, layerMask, null);

    public float PathCost(Vector3 from, Vector3 to, uint layerMask, DoorStates? doors)
    {
        if (Joins(from, to, layerMask))
        {
            var route = Joined(from, to, layerMask, doors, out bool whole);
            return whole ? Length(route) : float.MaxValue;
        }
        Pick(from, to, layerMask, out var first, out var second);
        if (first == null) return float.MaxValue;
        float cost = first.PathCost(from, to, layerMask, doors);
        return cost == float.MaxValue && second != null ? second.PathCost(from, to, layerMask, doors) : cost;
    }

    [ThreadStatic] private static Vector3[]? t_to;
    [ThreadStatic] private static float[]? t_cost;
    [ThreadStatic] private static int[]? t_index;

    public int PathCosts(Vector3 from, ReadOnlySpan<Vector3> to, Span<float> costs, float reach, uint layerMask, DoorStates? doors)
    {
        costs[..to.Length].Fill(float.MaxValue);
        if (to.IsEmpty) return 0;
        if (t_to == null || t_to.Length < to.Length) { int size = Math.Max(64, to.Length); t_to = new Vector3[size]; t_cost = new float[size]; t_index = new int[size]; }
        int searched = 0;
        // the fine batch, then the outer: the outer's own targets, and a ring target the fine mesh could not reach
        for (int pass = 0; pass < 2; pass++)
        {
            var mesh = pass == 0 ? Fine : Outer;
            if (mesh == null) continue;
            int n = 0;
            for (int i = 0; i < to.Length; i++)
            {
                if (costs[i] != float.MaxValue) continue;
                Pick(from, to[i], layerMask, out var first, out var second);
                if (!ReferenceEquals(first, mesh) && !ReferenceEquals(second, mesh)) continue;
                t_to[n] = to[i]; t_index![n] = i; n++;
            }
            if (n == 0) continue;
            searched += Math.Max(0, mesh.PathCosts(from, t_to.AsSpan(0, n), t_cost!.AsSpan(0, n), reach, layerMask, doors));
            for (int i = 0; i < n; i++) costs[t_index![i]] = t_cost![i];
        }
        return searched + JoinedCosts(from, to, costs, reach, layerMask, doors);
    }

    public int PlanPath(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask = 0xFFFFFFFF) => PlanPath(from, to, waypoints, layerMask, null);

    public int PlanPath(Vector3 from, Vector3 to, Span<NavWaypoint> waypoints, uint layerMask, DoorStates? doors)
    {
        if (Joins(from, to, layerMask))
        {
            var route = Joined(from, to, layerMask, doors, out _);   // truncated by a short span: the caller's own business, as on one mesh
            if (waypoints.Length < 2) return 0;
            int k = Math.Min(route.Length, waypoints.Length);
            route[..k].CopyTo(waypoints);
            return k;
        }
        Pick(from, to, layerMask, out var first, out var second);
        if (first == null) return 0;
        int n = first.PlanPathCore(from, to, waypoints, layerMask, doors, out bool complete);
        if (!complete && second != null)
        {
            int m = second.PlanPathCore(from, to, waypoints, layerMask, doors, out bool whole);
            if (whole) n = m;
            else n = first.PlanPathCore(from, to, waypoints, layerMask, doors, out _);   // the second found none either: the first's partial stands
        }
        return n;   // the outer provider puts its corners on the ground itself (a crossing's road points stand on their deck)
    }

    // ── versions, tiles, drawing ─────────────────────────────────────────────────────────────

    /// <summary>Moves when either mesh is replaced.</summary>
    public uint QueryVersion() => unchecked((Fine?.QueryVersion() ?? 0u) + (Outer?.QueryVersion() ?? 0u));

    /// <summary>The fine tile grid; the outer's is <see cref="Coarse"/> (its own tile edge and keys).</summary>
    public float TileMetres => Fine?.TileMetres ?? 0f;
    public IReadOnlyDictionary<long, ulong> TileKeys => Fine?.TileKeys ?? NoKeys;
    public INavmeshTileKeys? Coarse => Outer;
    private static readonly IReadOnlyDictionary<long, ulong> NoKeys = new Dictionary<long, ulong>();

    private readonly Dictionary<NavLayerMask, (uint Version, NavmeshDebugMesh? Mesh)> _debug = new();

    /// <summary>The layer's polygons of both meshes as one drawing; the same object until a mesh changes.</summary>
    public NavmeshDebugMesh? DebugMesh(NavLayerMask layer)
    {
        uint version = QueryVersion();
        lock (_debug)
        {
            if (_debug.TryGetValue(layer, out var hit) && hit.Version == version) return hit.Mesh;
            var a = Fine?.DebugMesh(layer); var b = Outer?.DebugMesh(layer);
            var mesh = a == null ? b : b == null ? a : Joined(a, b, version);
            _debug[layer] = (version, mesh);
            return mesh;
        }
    }

    private static NavmeshDebugMesh Joined(NavmeshDebugMesh a, NavmeshDebugMesh b, uint version)
    {
        var vertices = new Vector3[a.Vertices.Length + b.Vertices.Length];
        a.Vertices.CopyTo(vertices, 0); b.Vertices.CopyTo(vertices, a.Vertices.Length);
        var start = new int[a.PolyCount + b.PolyCount + 1];
        a.PolyStart.CopyTo(start, 0);
        for (int i = 0; i <= b.PolyCount; i++) start[a.PolyCount + i] = a.Vertices.Length + b.PolyStart[i];
        var doors = new int[a.PolyCount + b.PolyCount];
        a.DoorIndex.CopyTo(doors, 0); b.DoorIndex.CopyTo(doors, a.PolyCount);
        return new NavmeshDebugMesh(a.Layer, version, vertices, start, doors);
    }
}
