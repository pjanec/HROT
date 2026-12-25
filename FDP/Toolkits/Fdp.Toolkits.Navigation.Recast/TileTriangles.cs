using System;
using System.Collections.Generic;
using System.Numerics;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐ <c>CE-4366</c> (L-4, docs/DESIGN_Scale_Rig.md §5) — where the navmesh bake gets a tile's triangles: in Recast space (x east, y up,
/// z north), wound as the baker expects. <see cref="Gather"/> may return MORE than the tile needs (the baker keeps exactly what the
/// whole-mesh binning kept) but must return them in the source's one fixed order, so a tile's content — and its cache key — never
/// depends on how it was asked for.
/// </summary>
public interface ITileTriangles
{
    /// <summary>The extent of every vertex (the tile grid is laid over it); false when there is no triangle at all.</summary>
    bool TryGetBounds(out RcVec3f min, out RcVec3f max);

    /// <summary>Appends the triangles that can reach the x/z rectangle [x0, z0]–[x1, z1] (vertices xyz, three indices per triangle).</summary>
    void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices);

    /// <summary>
    /// ⭐ <c>CE-5094</c> (sparse terrain B3 ②) — the x/z rectangles the triangles lie in, when they lie in a few separate places (a terrain's insets): the bake
    /// visits only the tiles that meet one. Null (the default) = the whole bounds, as always.
    /// </summary>
    IReadOnlyList<(float X0, float Z0, float X1, float Z1)>? Regions => null;
}

/// <summary>A triangle soup in memory (the small inputs: tests, the flat harness ground) — binned once on the tile grid.</summary>
public sealed class ArrayTileTriangles : ITileTriangles
{
    private readonly float[] _v;
    private readonly int[] _i;
    private readonly float _bin;
    private readonly Dictionary<(int, int), List<int>> _bins = new();

    public ArrayTileTriangles(float[] verts, int[] indices, float binMetres)
    {
        _v = verts ?? throw new ArgumentNullException(nameof(verts));
        _i = indices ?? throw new ArgumentNullException(nameof(indices));
        _bin = binMetres;
        for (int t = 0; t + 2 < _i.Length; t += 3)
        {
            Box(t, out float x0, out float z0, out float x1, out float z1);
            for (int z = (int)MathF.Floor(z0 / _bin); z <= (int)MathF.Floor(z1 / _bin); z++)
                for (int x = (int)MathF.Floor(x0 / _bin); x <= (int)MathF.Floor(x1 / _bin); x++)
                {
                    if (!_bins.TryGetValue((x, z), out var l)) _bins[(x, z)] = l = new List<int>();
                    l.Add(t);
                }
        }
    }

    private void Box(int t, out float x0, out float z0, out float x1, out float z1)
    {
        x0 = z0 = float.MaxValue; x1 = z1 = float.MinValue;
        for (int k = 0; k < 3; k++)
        {
            int b = _i[t + k] * 3;
            x0 = MathF.Min(x0, _v[b]); x1 = MathF.Max(x1, _v[b]);
            z0 = MathF.Min(z0, _v[b + 2]); z1 = MathF.Max(z1, _v[b + 2]);
        }
    }

    public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
    {
        // every vertex, as RcSampleInputGeomProvider measured it for the whole-mesh bake
        min = new RcVec3f(float.MaxValue, float.MaxValue, float.MaxValue);
        max = new RcVec3f(float.MinValue, float.MinValue, float.MinValue);
        for (int k = 0; k + 2 < _v.Length; k += 3)
        {
            min = RcVec3f.Min(min, new RcVec3f(_v[k], _v[k + 1], _v[k + 2]));
            max = RcVec3f.Max(max, new RcVec3f(_v[k], _v[k + 1], _v[k + 2]));
        }
        return _i.Length > 0;
    }

    public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
    {
        var set = new SortedSet<int>();
        for (int z = (int)MathF.Floor(z0 / _bin) - 1; z <= (int)MathF.Floor(z1 / _bin) + 1; z++)
            for (int x = (int)MathF.Floor(x0 / _bin) - 1; x <= (int)MathF.Floor(x1 / _bin) + 1; x++)
                if (_bins.TryGetValue((x, z), out var l)) foreach (int t in l) set.Add(t);
        foreach (int t in set)
            for (int k = 0; k < 3; k++)
            {
                int b = _i[t + k] * 3;
                indices.Add(verts.Count / 3);
                verts.Add(_v[b]); verts.Add(_v[b + 1]); verts.Add(_v[b + 2]);
            }
    }
}

/// <summary>
/// A terrain world as a tile source: each rectangle built on demand by <see cref="TerrainWorldMesh.BuildRegion"/> (the same pieces, the
/// same order as the whole soup) and swizzled into Recast space as <see cref="TerrainWorldGeometrySource"/> does.
/// </summary>
public sealed class TerrainTileTriangles : ITileTriangles
{
    private readonly TerrainWorld _world;
    public TerrainTileTriangles(TerrainWorld world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
    {
        var (gmin, gmax) = TerrainWorldMesh.SoupExtent(_world, out float zLo, out float zHi, out bool any);
        min = new RcVec3f(gmin.X, zLo, gmin.Y);
        max = new RcVec3f(gmax.X, zHi, gmax.Y);
        return any;
    }

    /// <summary>⭐ CE-5094 (B3 ②) — a terrain with insets: each inset ⊕ its ring, with every prism and walkable box beside (null = a terrain with none).</summary>
    public IReadOnlyList<(float X0, float Z0, float X1, float Z1)>? Regions
    {
        get
        {
            if (TerrainWorldMesh.FineRegions(_world) is not { } fine) return null;
            var list = new List<(float, float, float, float)>(fine.Count + _world.Prisms.Count + _world.Walkables.Count);
            foreach (var (mn, mx) in fine) list.Add((mn.X, mn.Y, mx.X, mx.Y));
            foreach (var p in _world.Prisms) list.Add((p.Min.X, p.Min.Y, p.Max.X, p.Max.Y));      // a piece out on the outer still bakes where it stands
            foreach (var w in _world.Walkables) list.Add((w.Min.X, w.Min.Y, w.Max.X, w.Max.Y));
            return list;
        }
    }

    // ⭐ the warm-load gather (zones → terrain handoff item 1): the region's buffers, one pair per worker thread, reused tile after tile (grown, never shrunk)
    [ThreadStatic] private static List<Vector3>? _v;
    [ThreadStatic] private static List<int>? _t;

    public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
    {
        var v = _v ??= new List<Vector3>(); var t = _t ??= new List<int>();
        v.Clear(); t.Clear();
        TerrainWorldMesh.BuildRegion(_world, new Vector2(x0, z0), new Vector2(x1, z1), v, t);
        int baseV = verts.Count / 3;
        for (int i = 0; i < v.Count; i++) { var p = v[i]; verts.Add(p.X); verts.Add(p.Z); verts.Add(p.Y); }   // east, up, north
        for (int k = 0; k + 2 < t.Count; k += 3)
        {
            indices.Add(baseV + t[k]);
            indices.Add(baseV + t[k + 2]);   // re-wind: the swizzle mirrored the triangle
            indices.Add(baseV + t[k + 1]);
        }
    }
}

/// <summary>
/// ⭐⭐ <c>CE-13092</c> (NV-8, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the BOATS' bake geometry: the water's SURFACE (each body at its still level,
/// <see cref="TerrainWater.LevelOf(TerrainWorld, TerrainSurface)"/>) wherever the water is at least <see cref="DraughtM"/> deep (<see cref="TerrainWater.DepthAt"/>) — a
/// <see cref="CellMetres"/> grid on the world's origin, one quad per wet cell, in the grid's one fixed order (a tile's content never depends on how it is asked for).
/// ⛔ Never the ground: the ground mesh cuts the water out, so a <see cref="NavLayerMask.Naval"/> layer baked from it had nothing to float on.
/// </summary>
public sealed class WaterTileTriangles : ITileTriangles
{
    /// <summary>The grid's cell (m) — fine enough for a 15 m wide river to keep a channel after the Naval layer's 1 m erosion.</summary>
    public const float CellMetres = 2f;

    private readonly TerrainWorld _world;
    private readonly TerrainWater _water;

    // ⭐ CE-5098 — a sparse terrain's boats' layer lies over its insets (⊕ their ring) only; null = everywhere the water is
    private readonly (float X0, float Z0, float X1, float Z1)[]? _regions;

    /// <summary>
    /// ⭐⭐ <c>CE-5098</c> (sparse terrain B7 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §5) — the rectangles of the insets (each ⊕ its ring, at least a water-grid cell: <see cref="TerrainWaterGrid.BoatsRingM"/>) that
    /// hold water, when the terrain has an outer ground: the boats' layers exist there only; out on the outer a boat plans on the open-water route
    /// (<c>WaterRoute</c>). Null on a dense terrain.
    /// </summary>
    public IReadOnlyList<(float X0, float Z0, float X1, float Z1)>? Regions => _regions;

    /// <summary>The least depth a cell keeps (m) — the draught of the hulls this layer serves.</summary>
    public float DraughtM { get; }

    public WaterTileTriangles(TerrainWorld world, float draughtM)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _water = TerrainWater.Of(world);
        DraughtM = draughtM;
        var insets = world.Insets;
        if (world.Outer == null || insets.Count == 0 || insets[0].Whole) return;
        float ring = TerrainWaterGrid.BoatsRingM(world);
        var list = new List<(float, float, float, float)>(insets.Count);
        foreach (var s in insets)
        {
            Vector2 min = s.Min - new Vector2(ring), max = s.Max + new Vector2(ring);
            if (_water.Overlaps(min, max)) list.Add((min.X, min.Y, max.X, max.Y));
        }
        _regions = list.ToArray();
    }

    public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
    {
        min = max = default;
        if (!_water.Any) return false;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue, lo = float.MaxValue, hi = float.MinValue;
        foreach (var s in _world.Surfaces)
        {
            if (s.Type != TerrainSurfaceType.Water || s.Polygon.Length < 3) continue;
            float level = TerrainWater.LevelOf(_world, s);
            if (!float.IsFinite(level)) continue;
            x0 = MathF.Min(x0, s.Min.X); y0 = MathF.Min(y0, s.Min.Y); x1 = MathF.Max(x1, s.Max.X); y1 = MathF.Max(y1, s.Max.Y);
            lo = MathF.Min(lo, level); hi = MathF.Max(hi, level);
        }
        if (_regions != null)
        {
            // ⭐ CE-5098 — the union of each region clipped to the water's box; the outer sea has no polygon, so a region it reaches counts whole
            float seaLevel = _world.Outer!.SeaLevel;
            float rx0 = float.MaxValue, ry0 = float.MaxValue, rx1 = float.MinValue, ry1 = float.MinValue;
            bool sea = float.IsFinite(seaLevel);
            if (sea) { lo = MathF.Min(lo, seaLevel); hi = MathF.Max(hi, seaLevel); }
            foreach (var r in _regions)
            {
                float a = sea ? r.X0 : MathF.Max(r.X0, x0), b = sea ? r.Z0 : MathF.Max(r.Z0, y0), c = sea ? r.X1 : MathF.Min(r.X1, x1), d = sea ? r.Z1 : MathF.Min(r.Z1, y1);
                if (a > c || b > d) continue;
                rx0 = MathF.Min(rx0, a); ry0 = MathF.Min(ry0, b); rx1 = MathF.Max(rx1, c); ry1 = MathF.Max(ry1, d);
            }
            (x0, y0, x1, y1) = (rx0, ry0, rx1, ry1);
        }
        if (x0 > x1 || lo > hi) return false;
        min = new RcVec3f(x0, lo - 1f, y0);
        max = new RcVec3f(x1, hi + 1f, y1);
        return true;
    }

    public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
    {
        int c0 = (int)MathF.Floor(x0 / CellMetres), c1 = (int)MathF.Ceiling(x1 / CellMetres);
        int r0 = (int)MathF.Floor(z0 / CellMetres), r1 = (int)MathF.Ceiling(z1 / CellMetres);
        // ⭐ CE-5071 (DESIGN_Terrain_OSM_Bridges §9 P-5) — the SOLIDS in this tile (a bridge's piers, anything standing in the water): a cell they overlap is no water
        //   for a boat — the layer goes round them (⛔ before, a pier in a river did not stop a boat: the bake saw only water)
        var solids = new List<Fdp.Toolkit.Terrain.TerrainPrism>();
        foreach (var pr in _world.Prisms)
            if (pr.Footprint.Length >= 3 && pr.Max.X >= c0 * CellMetres && pr.Min.X <= c1 * CellMetres && pr.Max.Y >= r0 * CellMetres && pr.Min.Y <= r1 * CellMetres)
                solids.Add(pr);
        for (int r = r0; r < r1; r++)
            for (int c = c0; c < c1; c++)
            {
                float ax = c * CellMetres, ay = r * CellMetres, bx = ax + CellMetres, by = ay + CellMetres;
                var centre = new Vector2(ax + CellMetres * 0.5f, ay + CellMetres * 0.5f);
                if (_regions != null && !InRegion(centre)) continue;
                if (_water.At(centre) is not { } body) continue;
                if (_water.DepthAt(_world, centre) < DraughtM) continue;
                float level = TerrainWater.LevelOf(_world, body);
                if (UnderSolid(solids, ax, ay, bx, by, level)) continue;
                int b = verts.Count / 3;
                // Recast space (x east, y up, z north); wound as TerrainTileTriangles leaves its triangles (up-facing)
                verts.Add(ax); verts.Add(level); verts.Add(ay);
                verts.Add(bx); verts.Add(level); verts.Add(ay);
                verts.Add(bx); verts.Add(level); verts.Add(by);
                verts.Add(ax); verts.Add(level); verts.Add(by);
                indices.Add(b); indices.Add(b + 2); indices.Add(b + 1);
                indices.Add(b); indices.Add(b + 3); indices.Add(b + 2);
            }
    }

    private bool InRegion(Vector2 p)
    {
        foreach (var r in _regions!)
            if (p.X >= r.X0 && p.X <= r.X1 && p.Y >= r.Z0 && p.Y <= r.Z1) return true;
        return false;
    }

    /// <summary>⭐ CE-5071 — whether a solid standing out of the water (its foot below the level, its top above it) overlaps the cell [ax, bx] × [ay, by] — a footprint
    /// corner in the cell, a cell corner in the footprint, or an edge crossing it (a 1.4 m pier is narrower than the 2 m cell: a centre test would miss it).</summary>
    internal static bool UnderSolid(List<Fdp.Toolkit.Terrain.TerrainPrism> solids, float ax, float ay, float bx, float by, float level)
    {
        foreach (var pr in solids)
        {
            if (pr.TopZ <= level || pr.BaseZ >= level || pr.Max.X < ax || pr.Min.X > bx || pr.Max.Y < ay || pr.Min.Y > by) continue;
            var fp = pr.Footprint;
            foreach (var v in fp) if (v.X >= ax && v.X <= bx && v.Y >= ay && v.Y <= by) return true;
            if (Inside(fp, new Vector2(ax, ay)) || Inside(fp, new Vector2(bx, ay)) || Inside(fp, new Vector2(bx, by)) || Inside(fp, new Vector2(ax, by))) return true;
            for (int i = 0; i < fp.Length; i++)
            {
                var a = fp[i]; var b = fp[(i + 1) % fp.Length];
                if (Cross(a, b, new Vector2(ax, ay), new Vector2(bx, ay)) || Cross(a, b, new Vector2(bx, ay), new Vector2(bx, by))
                    || Cross(a, b, new Vector2(bx, by), new Vector2(ax, by)) || Cross(a, b, new Vector2(ax, by), new Vector2(ax, ay))) return true;
            }
        }
        return false;

        static bool Inside(Vector2[] ring, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                if ((ring[i].Y > p.Y) != (ring[j].Y > p.Y) && p.X < (ring[j].X - ring[i].X) * (p.Y - ring[i].Y) / (ring[j].Y - ring[i].Y) + ring[i].X) inside = !inside;
            return inside;
        }
        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float K(Vector2 u, Vector2 v) => u.X * v.Y - u.Y * v.X;
            float d1 = K(b - a, c - a), d2 = K(b - a, d - a), d3 = K(d - c, a - c), d4 = K(d - c, b - c);
            return (d1 > 0) != (d2 > 0) && (d3 > 0) != (d4 > 0);
        }
    }
}
