using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-2, VW-3) — THE VEHICLE LAYER'S WATER: a second geometry source of the VEHICLE layer only (<see cref="RecastNavmeshBaker.VehicleExtra"/>) —
/// the ground's own quads at the BED's heights in every band cell that holds carved water or a carved bed's rim (<see cref="WaterCells.CellOf"/>, the same cells the infantry band fills;
/// ⛔ never the water's surface: the man swims at it, the vehicle's wheels are on the bed) — and its areas by depth (<see cref="WaterCrossing.AreaOf"/>: fords 16…21, deep 22, brooks 23…25),
/// as volumes marking the vehicle layer only (<see cref="NavDoorways.Volume.Layers"/>), each spanning its cells' bed − 0.3 … max(bed, level) + 0.5. Closed to every filter but a fording one
/// (<see cref="DoorAwareQueryFilter.WithFording"/>). A body with no carved bed stays cut (as for a swimmer). Bake time only; a pure function of the terrain.
/// </summary>
public static class VehicleWater
{
    /// <summary>The ground key of a world with no height data (<see cref="TerrainWorld.GroundKey"/> null) — as <c>BandWater</c>'s.</summary>
    private static readonly object FlatGroundKey = new();

    /// <summary>How far below the bed / above max(bed, level) a vehicle-water volume reaches (m).</summary>
    public const float BelowBedM = 0.3f, AboveM = 0.5f;

    /// <summary>The band's bed as a vehicle-only tile source; null when the world has no band water.</summary>
    public static ITileTriangles? Source(TerrainWorld world)
    {
        var band = ShoreBand.Of(world);
        return band.Empty ? null : new BedTriangles(world, band);
    }

    /// <summary>
    /// The vehicle layer's water areas as volumes in RECAST space, marking the VEHICLE layer only: per row, runs of cells of one area; a run repeated by the next row grows into a
    /// rectangle, its height span the union of its cells' (bed − <see cref="BelowBedM"/> … max(bed, level) + <see cref="AboveM"/>). Stamped before the minefields (which clip against them).
    /// </summary>
    public static IReadOnlyList<NavDoorways.Volume> Volumes(TerrainWorld world)
    {
        var bySurfaces = VolumeCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatGroundKey, _ => new Dictionary<long, IReadOnlyList<NavDoorways.Volume>>());
        long key = SolidsSignature(world);
        lock (byHeight)
        {
            if (byHeight.TryGetValue(key, out var hit)) return hit;
            var built = Build(world);
            byHeight[key] = built;
            return built;
        }
    }

    private static readonly object FlatKey = new();
    private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>> VolumeCache = new();

    /// <summary>⭐ CE-5120 — the volumes of <paramref name="world"/> as a stamped load saved them: the cache <see cref="Volumes"/> answers from.</summary>
    internal static void Prime(TerrainWorld world, IReadOnlyList<NavDoorways.Volume> volumes)
    {
        var bySurfaces = VolumeCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatGroundKey, _ => new Dictionary<long, IReadOnlyList<NavDoorways.Volume>>());
        lock (byHeight) byHeight[SolidsSignature(world)] = volumes;
    }

    private static long SolidsSignature(TerrainWorld world)
    {
        unchecked
        {
            long h = 1469598103934665603L;
            foreach (var p in world.Prisms) { if (WaterCells.IsObstacle(p)) continue; h = (h ^ RuntimeHelpers.GetHashCode(p)) * 1099511628211L; }
            return h;
        }
    }

    /// <summary>⭐ CE-3844 — the vehicle area of one band cell (Water or Rim), or 0 when the cell holds none.</summary>
    public static int AreaOfCell(TerrainWorld world, TerrainWater water, ShoreBand band, List<TerrainPrism> solids, Vector2 min, Vector2 max, float cell, int ix, int iy,
                                 out float lo, out float hi)
    {
        lo = hi = 0f;
        var kind = WaterCells.CellOf(world, water, band, solids, min, max, cell, ix, iy, out float level, out float depth);
        if (kind == WaterCells.Cell.None) return 0;
        float x0 = min.X + ix * cell, y0 = min.Y + iy * cell, x1 = MathF.Min(x0 + cell, max.X), y1 = MathF.Min(y0 + cell, max.Y);
        float b00 = world.GroundHeightAt(x0, y0), b10 = world.GroundHeightAt(x1, y0), b11 = world.GroundHeightAt(x1, y1), b01 = world.GroundHeightAt(x0, y1);
        float bedLo = MathF.Min(MathF.Min(b00, b10), MathF.Min(b11, b01)), bedHi = MathF.Max(MathF.Max(b00, b10), MathF.Max(b11, b01));
        lo = bedLo - BelowBedM;
        hi = MathF.Max(bedHi, level) + AboveM;   // a rim higher than level + 0.5 is still covered (review #5)
        var body = water.At(new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f));
        bool brook = WaterBodies.Of(world).IsBrook(body);
        // ⭐ CE-3852 — a WATER cell is as deep as its DEEPEST corner, not its centre: a narrow body laid at an angle to the 1 m cells (coast's 5 m brook) has rows whose
        //   centres all miss its deep middle, and a shallower band read there would open gaps a vehicle too shallow for the water could be planned through
        float deepest = kind == WaterCells.Cell.Rim ? 0f : MathF.Max(depth, level - bedLo);
        return WaterCrossing.AreaOf(deepest, brook);   // a rim cell is band 1 of its kind
    }

    private static IReadOnlyList<NavDoorways.Volume> Build(TerrainWorld world)
    {
        var band = ShoreBand.Of(world);
        if (band.Empty) return Array.Empty<NavDoorways.Volume>();
        var water = TerrainWater.Of(world);
        _ = WaterBodies.Of(world);   // built here, at the bake (VW-7: never lazily mid-tick)
        var solids = WaterCells.SolidsIn(world, band.Min, band.Max);
        var list = new List<NavDoorways.Volume>();
        foreach (var part in WaterCells.Parts(world)) VolumesOf(world, water, band, solids, part, list);   // ⭐ CE-5096 (zones) — part by part
        return list;
    }

    private static void VolumesOf(TerrainWorld world, TerrainWater water, ShoreBand band, List<TerrainPrism> solids,
                                  (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) part, List<NavDoorways.Volume> list)
    {
        var (min, max, cell, nx, ny) = part;
        int ix0 = Math.Max(0, (int)MathF.Floor((band.Min.X - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((band.Max.X - min.X) / cell));
        int iy0 = Math.Max(0, (int)MathF.Floor((band.Min.Y - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((band.Max.Y - min.Y) / cell));
        if (ix0 > ix1 || iy0 > iy1) return;
        var open = new Dictionary<(int C0, int C1, int Area), (int Row0, float Lo, float Hi)>();
        var seen = new Dictionary<(int C0, int C1, int Area), (float Lo, float Hi)>();
        void Close((int C0, int C1, int Area) k, int row0, int row1, float lo, float hi)
        {
            float x0 = min.X + k.C0 * cell, x1 = MathF.Min(min.X + (k.C1 + 1) * cell, max.X);
            float y0 = min.Y + row0 * cell, y1 = MathF.Min(min.Y + (row1 + 1) * cell, max.Y);
            list.Add(new NavDoorways.Volume(-1, new[] { x0, lo, y0, x1, lo, y0, x1, lo, y1, x0, lo, y1 }, lo, hi) { Area = k.Area, Layers = NavLayerMask.Vehicle });
        }
        var rowSolids = new List<TerrainPrism>();
        for (int iy = iy0; iy <= iy1 + 1; iy++)
        {
            Fdp.Core.LoadProgress.ReportDetail("navmesh vehicle water", iy - iy0, iy1 - iy0 + 1);   // per row: a load reports within the heartbeat (CE-2603, CE-3835)
            seen.Clear();
            if (iy <= iy1)
            {
                float ry0 = min.Y + iy * cell, ry1 = MathF.Min(ry0 + cell, max.Y);
                rowSolids.Clear();
                foreach (var pr in solids) if (pr.Max.Y >= ry0 && pr.Min.Y <= ry1) rowSolids.Add(pr);
                int runStart = -1, runArea = 0; float runLo = 0f, runHi = 0f;
                for (int ix = ix0; ix <= ix1 + 1; ix++)
                {
                    float lo = 0f, hi = 0f;
                    int area = ix <= ix1 ? AreaOfCell(world, water, band, rowSolids, min, max, cell, ix, iy, out lo, out hi) : 0;
                    if (runStart >= 0 && area != runArea) { seen[(runStart, ix - 1, runArea)] = (runLo, runHi); runStart = -1; }
                    if (area != 0)
                    {
                        if (runStart < 0) { runStart = ix; runArea = area; runLo = lo; runHi = hi; }
                        else { runLo = MathF.Min(runLo, lo); runHi = MathF.Max(runHi, hi); }
                    }
                }
            }
            List<(int, int, int)>? done = null;
            foreach (var kv in open) if (!seen.ContainsKey(kv.Key)) (done ??= new List<(int, int, int)>()).Add(kv.Key);
            if (done != null) foreach (var k in done) { var o = open[k]; Close(k, o.Row0, iy - 1, o.Lo, o.Hi); open.Remove(k); }
            foreach (var (k, span) in seen)
                open[k] = open.TryGetValue(k, out var o) ? (o.Row0, MathF.Min(o.Lo, span.Lo), MathF.Max(o.Hi, span.Hi)) : (iy, span.Lo, span.Hi);
        }
    }

    /// <summary>The band's bed as triangles (the vehicle layer's second source), on the ground mesh's own cells: the ground's quad at the bed's heights.</summary>
    private sealed class BedTriangles : ITileTriangles
    {
        private readonly TerrainWorld _world;
        private readonly ShoreBand _band;
        private readonly TerrainWater _water;

        public BedTriangles(TerrainWorld world, ShoreBand band) { _world = world; _band = band; _water = TerrainWater.Of(world); }

        public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
        {
            min = new RcVec3f(_band.Min.X, -1000f, _band.Min.Y);
            max = new RcVec3f(_band.Max.X, 1000f, _band.Max.Y);
            return !_band.Empty;
        }

        public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
        {
            if (x1 < _band.Min.X || x0 > _band.Max.X || z1 < _band.Min.Y || z0 > _band.Max.Y) return;
            var parts = WaterCells.Parts(_world);   // ⭐ CE-5096 (zones) — part by part
            for (int i = 0; i < parts.Length; i++) Gather(parts[i], x0, z0, x1, z1, verts, indices);
        }

        private void Gather((Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) part, float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
        {
            var (min, max, cell, nx, ny) = part;
            int ix0 = Math.Max(0, (int)MathF.Floor((x0 - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((x1 - min.X) / cell));
            int iy0 = Math.Max(0, (int)MathF.Floor((z0 - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((z1 - min.Y) / cell));
            if (ix0 > ix1 || iy0 > iy1) return;
            var solids = WaterCells.SolidsIn(_world, new Vector2(x0, z0), new Vector2(x1, z1));
            for (int iy = iy0; iy <= iy1; iy++)
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    if (WaterCells.CellOf(_world, _water, _band, solids, min, max, cell, ix, iy, out _, out _) == WaterCells.Cell.None) continue;
                    float ax = min.X + ix * cell, ay = min.Y + iy * cell;
                    float bx = MathF.Min(ax + cell, max.X), by = MathF.Min(ay + cell, max.Y);
                    int b = verts.Count / 3;
                    verts.Add(ax); verts.Add(_world.GroundHeightAt(ax, ay)); verts.Add(ay);
                    verts.Add(bx); verts.Add(_world.GroundHeightAt(bx, ay)); verts.Add(ay);
                    verts.Add(bx); verts.Add(_world.GroundHeightAt(bx, by)); verts.Add(by);
                    verts.Add(ax); verts.Add(_world.GroundHeightAt(ax, by)); verts.Add(by);
                    indices.Add(b); indices.Add(b + 2); indices.Add(b + 1);
                    indices.Add(b); indices.Add(b + 3); indices.Add(b + 2);
                }
        }
    }
}
