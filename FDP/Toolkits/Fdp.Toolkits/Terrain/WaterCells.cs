using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-2, VW-14) — THE WATER'S CELLS, one rule for every reader: which ground cell of the shore band holds water
    /// (<see cref="Cell.Water"/>, its level and depth) or a carved bed's dry rim (<see cref="Cell.Rim"/>). The infantry band's surface (<c>BandWater</c>), the vehicle layer's bed
    /// (<c>VehicleWater</c>) and the vehicle's step (<see cref="IsWaterCell"/>, V-4) read THIS, so the planner and the mover agree by construction. Moved from <c>BandWater</c> (CE-3824) unchanged.
    /// Pure functions of the terrain; allocation-free except the per-tile solid list a bake builds.
    /// </summary>
    public static class WaterCells
    {
    /// <summary>What one ground cell of the band holds.</summary>
    public enum Cell : byte { None, Water, Rim }


        /// <summary>⭐ CE-3844 (VW-14) — the ground cell under <paramref name="p"/> (engine x, y) holds band water or a carved bed's rim: exactly the cell the bakes cut and refill.
        /// ⚠ Reads the terrain's solids per call (a cell under a solid standing out of the water is no water) — a bake builds the list once per tile (<see cref="CellOf"/>).</summary>
        public static Cell CellAt(TerrainWorld world, Vector2 p, out float level, out float depth)
        {
            level = 0f; depth = 0f;
            var band = ShoreBand.Of(world);
            if (band.Empty) return Cell.None;
            // ⭐ CE-5096 (merged from zones) — the fine ground part by part (a sparse terrain: one per inset ⊕ ring); the part holding p
            var parts = Parts(world);
            for (int i = 0; i < parts.Length; i++)
            {
                var (min, max, cell, nx, ny) = parts[i];
                int ix = (int)MathF.Floor((p.X - min.X) / cell), iy = (int)MathF.Floor((p.Y - min.Y) / cell);
                if (ix < 0 || iy < 0 || ix >= nx || iy >= ny) continue;
                // ⭐ CE-3847 — allocation-free (the vehicle's step asks every tick): the world's prisms scanned in place, the obstacles skipped (never a solid of the band — R5)
                return CellOf(world, TerrainWater.Of(world), band, world.Prisms, min, max, cell, ix, iy, out level, out depth, skipObstacles: true);
            }
            return Cell.None;
        }

        /// <summary>⭐ CE-5096 — <see cref="TerrainWorldMesh.FineGroundCells"/>, kept per ground (the step asks it every tick: no allocation on a hit).</summary>
        public static (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)[] Parts(TerrainWorld world)
            => PartsCache.TryGetValue(world.GroundKey ?? world.Surfaces, out var hit) ? hit : BuildParts(world);

        private static (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)[] BuildParts(TerrainWorld world)
            => PartsCache.GetValue(world.GroundKey ?? world.Surfaces, _ => System.Linq.Enumerable.ToArray(TerrainWorldMesh.FineGroundCells(world)));

        private static readonly ConditionalWeakTable<object, (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny)[]> PartsCache = new();


        /// <summary>⭐ CE-3844 (VW-14) — is <paramref name="p"/> water to a vehicle: its ground cell is band water or a carved bed's rim (<see cref="CellAt"/>)?</summary>
        public static bool IsWaterCell(TerrainWorld world, Vector2 p) => CellAt(world, p, out _, out _) != Cell.None;

        /// <summary>⭐ CE-3848 — is a body at <paramref name="p"/>, height <paramref name="z"/>, IN the water: a WATER cell (never a rim — the dry top of a carved bank) whose surface is over
        /// it. <paramref name="depth"/> = the cell's depth. 📌 vf-convoy-takes-bridge: a truck on a rim cell at a bridge's foot read as "in the water", planned a ford and drove into the river.</summary>
        public static bool IsWetAt(TerrainWorld world, Vector2 p, float z, out float depth)
        {
            bool wet = CellAt(world, p, out float level, out depth) == Cell.Water && z < level;
            if (!wet) depth = 0f;
            return wet;
        }

    /// <summary>
    /// One ground cell of the band (its centre in a water polygon, inside the band, not under a solid standing out of the water): <see cref="Cell.Water"/> where the bed lies below the
    /// level (its body's level and the depth at its centre); <see cref="Cell.Rim"/> where the bed lies at or above it in a body whose bed IS carved (<see cref="Carved"/>) — the dry rim
    /// and islets of a carved bed are GROUND (TerrainWater.DepthAt is 0 there), and they join the bank to the water; ⛔ never a water surface under them. A body with no carved bed at all
    /// (water drawn on flat ground — no depth anywhere) stays as the ground mesh left it: cut, impassable.
    /// </summary>
    public static Cell CellOf(TerrainWorld world, TerrainWater water, ShoreBand band, List<TerrainPrism> solids, Vector2 min, Vector2 max, float cell, int ix, int iy,
                               out float level, out float depth)
        => CellOf(world, water, band, (IReadOnlyList<TerrainPrism>)solids, min, max, cell, ix, iy, out level, out depth, skipObstacles: false);

    /// <summary>⭐ CE-3847 — the same over any prism list; <paramref name="skipObstacles"/>: the list is the world's own (unfiltered) — obstacles and degenerate footprints are skipped in place.</summary>
    public static Cell CellOf(TerrainWorld world, TerrainWater water, ShoreBand band, IReadOnlyList<TerrainPrism> solids, Vector2 min, Vector2 max, float cell, int ix, int iy,
                               out float level, out float depth, bool skipObstacles)
    {
        level = 0f; depth = 0f;
        float x0 = min.X + ix * cell, y0 = min.Y + iy * cell;
        float x1 = MathF.Min(x0 + cell, max.X), y1 = MathF.Min(y0 + cell, max.Y);
        var centre = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        if (!band.Contains(centre) || water.At(centre) is not { } body) return Cell.None;   // the band first: one array read
        level = TerrainWater.LevelOf(world, body);
        if (!float.IsFinite(level)) return Cell.None;
        if (UnderSolid(solids, x0, y0, x1, y1, level, skipObstacles)) return Cell.None;
        depth = level - TerrainWater.BedAt(world, centre);
        if (depth > 0f) return Cell.Water;
        return Carved(world, body) ? Cell.Rim : Cell.None;
    }

    /// <summary>⭐ CE-3824 — does <paramref name="body"/> have a carved bed (somewhere under it the ground lies below its level, sampled on the ground's cells)? Kept per (surfaces, height grid).</summary>
    public static bool Carved(TerrainWorld world, TerrainSurface body)
    {
        var bySurfaces = CarvedCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, ConditionalWeakTable<TerrainSurface, object>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatGroundKey, _ => new ConditionalWeakTable<TerrainSurface, object>());   // ⭐ terrain: keyed on the GROUND (a copy that changed nothing hits)
        if (byHeight.TryGetValue(body, out var known)) return (bool)known;   // ⭐ CE-3847 — no closure on a hit (the step asks every tick)
        return CarvedMiss(world, body, byHeight);
    }

    // ⚠ its own method: a lambda capturing a parameter of Carved would allocate its display class on every call, hit or miss
    private static bool CarvedMiss(TerrainWorld world, TerrainSurface body, ConditionalWeakTable<TerrainSurface, object> byHeight)
        => (bool)byHeight.GetValue(body, b => IsCarved(world, b));

    private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ConditionalWeakTable<object, ConditionalWeakTable<TerrainSurface, object>>> CarvedCache = new();
    /// <summary>The ground key of a world with no height data (<see cref="TerrainWorld.GroundKey"/> null) — flat worlds share it, as <c>BandWater</c>'s.</summary>
    private static readonly object FlatGroundKey = new();

    private static object IsCarved(TerrainWorld world, TerrainSurface body)
    {
        float level = TerrainWater.LevelOf(world, body);
        if (!float.IsFinite(level)) return false;
        foreach (var (min, max, cell, nx, ny) in Parts(world))   // ⭐ CE-5096 (zones) — part by part
        {
            int ix0 = Math.Max(0, (int)MathF.Floor((body.Min.X - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((body.Max.X - min.X) / cell));
            int iy0 = Math.Max(0, (int)MathF.Floor((body.Min.Y - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((body.Max.Y - min.Y) / cell));
            for (int iy = iy0; iy <= iy1; iy++)
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    var c = new Vector2(min.X + (ix + 0.5f) * cell, min.Y + (iy + 0.5f) * cell);
                    if (level - TerrainWater.BedAt(world, c) > 0f && PolygonMath.Contains(body.Polygon, c)) return true;
                }
        }
        return false;
    }

    public static List<TerrainPrism> SolidsIn(TerrainWorld world, Vector2 a, Vector2 b)
    {
        var solids = new List<TerrainPrism>();
        foreach (var pr in world.Prisms)
            if (pr.Footprint.Length >= 3 && !IsObstacle(pr) && pr.Max.X >= a.X && pr.Min.X <= b.X && pr.Max.Y >= a.Y && pr.Min.Y <= b.Y) solids.Add(pr);
        return solids;
    }

    /// <summary>A dynamic obstacle's prism (the obstacle bake's, <see cref="TerrainObstacles.LabelPrefix"/>) — never a solid of the band (R5: a vessel is cut by S-3's own loop).</summary>
    public static bool IsObstacle(TerrainPrism p) => p.Label != null && p.Label.StartsWith(TerrainObstacles.LabelPrefix, StringComparison.Ordinal);

    /// <summary>⭐ CE-5071 — whether a solid standing out of the water (its foot below the level, its top above it) overlaps the cell [ax, bx] × [ay, by] — a footprint
    /// corner in the cell, a cell corner in the footprint, or an edge crossing it (a 1.4 m pier is narrower than the 2 m cell: a centre test would miss it).</summary>
    public static bool UnderSolid(List<TerrainPrism> solids, float ax, float ay, float bx, float by, float level) => UnderSolid(solids, ax, ay, bx, by, level, false);

    /// <summary>⭐ CE-3847 — the same over any list, indexed (allocation-free); <paramref name="skipObstacles"/> skips dynamic obstacles and degenerate footprints in place.</summary>
    public static bool UnderSolid(IReadOnlyList<TerrainPrism> solids, float ax, float ay, float bx, float by, float level, bool skipObstacles)
    {
        for (int si = 0; si < solids.Count; si++)
        {
            var pr = solids[si];
            if (pr.TopZ <= level || pr.BaseZ >= level || pr.Max.X < ax || pr.Min.X > bx || pr.Max.Y < ay || pr.Min.Y > by) continue;
            if (skipObstacles && (pr.Footprint.Length < 3 || IsObstacle(pr))) continue;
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
        private static readonly object FlatKey = new();
    }

    /// <summary>
    /// ⭐ CE-3824 (R1) — WHERE the band lies: the exact distance (between <see cref="FieldCellM"/> cell centres) from every LAND cell — a cell inside the world's bounds whose
    /// centre is under no water — over the water's box grown by <see cref="BandM"/>. ⛔ The map's edge is never a shore: outside the world's bounds there is no cell, so nothing seeds
    /// from it. Built once per surface list (as <see cref="TerrainWater"/>); a query allocates nothing.
    /// </summary>
    public sealed class ShoreBand
    {
        private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ShoreBand> Cache = new();

        /// <summary>⭐ §4 ② (Swimmers) — the band's width (m) from a shore.</summary>
        public const float BandM = 300f;

        /// <summary>The cell (m) of the shore-distance field.</summary>
        public const float FieldCellM = 4f;

        /// <summary>The band of <paramref name="world"/>'s water (built on first ask, shared by every world with the same surfaces).</summary>
        public static ShoreBand Of(TerrainWorld world) => Cache.TryGetValue(world.Surfaces, out var hit) ? hit : Build(world);   // ⭐ CE-3847 — no closure on a hit (the lambda lives in Build: a capture in this method would allocate its display class on EVERY call)

        private static ShoreBand Build(TerrainWorld world) => Cache.GetValue(world.Surfaces, _ => new ShoreBand(world));

        private readonly Vector2 _origin;
        private readonly int _nx, _ny;
        private readonly float[] _distance;   // m from the nearest land cell centre; +∞ when none within reach

        /// <summary>The field's box (engine x, y): the water's box grown by the band, inside the world.</summary>
        public Vector2 Min { get; }
        public Vector2 Max { get; }
        /// <summary>True when the world has no water (or no land): no band.</summary>
        public bool Empty { get; }

        private ShoreBand(TerrainWorld world)
        {
            var water = TerrainWater.Of(world);
            _distance = Array.Empty<float>();
            if (!water.Any) { Empty = true; return; }
            float wx0 = float.MaxValue, wy0 = float.MaxValue, wx1 = float.MinValue, wy1 = float.MinValue;
            foreach (var s in world.Surfaces)
            {
                if (s.Type != TerrainSurfaceType.Water || s.Polygon.Length < 3) continue;
                wx0 = MathF.Min(wx0, s.Min.X); wy0 = MathF.Min(wy0, s.Min.Y); wx1 = MathF.Max(wx1, s.Max.X); wy1 = MathF.Max(wy1, s.Max.Y);
            }
            var lo = Vector2.Max(new Vector2(wx0 - BandM, wy0 - BandM), world.BoundsMin);
            var hi = Vector2.Min(new Vector2(wx1 + BandM, wy1 + BandM), world.BoundsMax);
            if (lo.X >= hi.X || lo.Y >= hi.Y) { Empty = true; return; }
            _origin = lo;
            _nx = Math.Max(1, (int)MathF.Ceiling((hi.X - lo.X) / FieldCellM));
            _ny = Math.Max(1, (int)MathF.Ceiling((hi.Y - lo.Y) / FieldCellM));
            Min = lo; Max = hi;
            // squared distance (in cells²) by the exact separable transform (Felzenszwalb & Huttenlocher): 0 on land, "far" elsewhere
            const double Far = 1e12;
            var f = new double[_nx * _ny];
            bool anyLand = false;
            for (int y = 0; y < _ny; y++)
            {
                Fdp.Core.LoadProgress.Report();   // ⭐ CE-2603 — per row (a water lookup per cell): a load must report within the 5 s heartbeat
                for (int x = 0; x < _nx; x++)
                {
                    var c = new Vector2(lo.X + (x + 0.5f) * FieldCellM, lo.Y + (y + 0.5f) * FieldCellM);
                    bool land = c.X <= world.BoundsMax.X && c.Y <= world.BoundsMax.Y && !water.Contains(c);
                    f[y * _nx + x] = land ? 0d : Far;
                    anyLand |= land;
                }
            }
            if (!anyLand) { Empty = true; return; }
            int n = Math.Max(_nx, _ny);
            var line = new double[n]; var outLine = new double[n]; var v = new int[n]; var z = new double[n + 1];
            for (int x = 0; x < _nx; x++)
            {
                for (int y = 0; y < _ny; y++) line[y] = f[y * _nx + x];
                Edt1D(line, _ny, outLine, v, z);
                for (int y = 0; y < _ny; y++) f[y * _nx + x] = outLine[y];
            }
            for (int y = 0; y < _ny; y++)
            {
                for (int x = 0; x < _nx; x++) line[x] = f[y * _nx + x];
                Edt1D(line, _nx, outLine, v, z);
                for (int x = 0; x < _nx; x++) f[y * _nx + x] = outLine[x];
            }
            _distance = new float[_nx * _ny];
            for (int i = 0; i < f.Length; i++) _distance[i] = f[i] >= Far * 0.5 ? float.PositiveInfinity : (float)(Math.Sqrt(f[i]) * FieldCellM);
        }

        /// <summary>The distance (m) from <paramref name="p"/>'s field cell to the nearest shore; +∞ outside the field.</summary>
        public float ShoreDistance(Vector2 p)
        {
            if (Empty) return float.PositiveInfinity;
            int x = (int)MathF.Floor((p.X - _origin.X) / FieldCellM), y = (int)MathF.Floor((p.Y - _origin.Y) / FieldCellM);
            if (x < 0 || y < 0 || x >= _nx || y >= _ny) return float.PositiveInfinity;
            return _distance[y * _nx + x];
        }

        /// <summary>Is <paramref name="p"/> within <see cref="BandM"/> of a shore?</summary>
        public bool Contains(Vector2 p) => ShoreDistance(p) <= BandM;

        /// <summary>The 1-D squared-distance transform of <paramref name="f"/> (length <paramref name="n"/>) into <paramref name="d"/> — the lower envelope of parabolas.</summary>
        private static void Edt1D(double[] f, int n, double[] d, int[] v, double[] z)
        {
            int k = 0;
            v[0] = 0; z[0] = double.NegativeInfinity; z[1] = double.PositiveInfinity;
            for (int q = 1; q < n; q++)
            {
                double s = ((f[q] + (double)q * q) - (f[v[k]] + (double)v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
                while (s <= z[k])
                {
                    k--;
                    s = ((f[q] + (double)q * q) - (f[v[k]] + (double)v[k] * v[k])) / (2.0 * q - 2.0 * v[k]);
                }
                k++;
                v[k] = q; z[k] = s; z[k + 1] = double.PositiveInfinity;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                double dq = q - v[k];
                d[q] = dq * dq + f[v[k]];
            }
        }
    }
}
