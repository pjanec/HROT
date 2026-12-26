using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Terrain;
using static Fdp.Toolkit.Terrain.WaterCells;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1, §4 ②) — THE SHORE BAND'S WATER, a second geometry source of the INFANTRY layer only:
/// the water within <see cref="BandM"/> of a water polygon's edge that borders LAND (⛔ never the map's edge), wherever it is deeper than 0 — the water's surface at its still
/// level (<see cref="TerrainWater.LevelOf(TerrainWorld, TerrainSurface)"/>, the surface the boats' layers bake, <see cref="WaterTileTriangles"/>). ⭐ It fills EXACTLY the ground
/// cells the water cut out of the ground mesh (<see cref="TerrainWorldMesh.GroundCells"/>), so bank and water meet with no gap; a cell whose bed lies AT OR ABOVE the level
/// (<see cref="TerrainWater.DepthAt"/> is 0 there) is GROUND in shape — the dry rim and islets of a carved bed, its own quad at the bed's heights (⛔ never a water surface under it) —
/// stamped <see cref="NavDoorways.ShallowArea"/> so it stays closed to a move that may not swim, as every cell under a water polygon was before (<see cref="RimVolume"/>); a body with no
/// carved bed at all (water drawn on flat ground) stays cut, as before. The depth classes are stamped as areas
/// (<see cref="Volumes"/>, the minefield precedent: geometry cut into convex pieces, never convex volumes over a depth field): <see cref="NavDoorways.ShallowArea"/> ≤ 0.5 m,
/// <see cref="NavDoorways.WadeArea"/> to 1.2 m, <see cref="NavDoorways.SwimArea"/> deeper. Closed unless the move MAY SWIM (<see cref="DoorAwareQueryFilter.WithWater"/>).
/// Bake time only — allocation is fine here; every query is a pure function of the terrain, the same on every node.
/// </summary>
public static class BandWater
{
    /// <summary>⭐ §4 ② — the band's width (m) from a shore (a soldier without his pack swims a few hundred metres; a channel up to 600 m is crossed in one search).</summary>
    public const float BandM = ShoreBand.BandM;   // ⭐ CE-3844 — the band's own (WaterCells.cs)

    /// <summary>The cell (m) of the shore-distance field: the band's edge is this coarse (the field is exact distance between cell centres).</summary>
    public const float FieldCellM = ShoreBand.FieldCellM;

    /// <summary>How far below / above the still level an area volume reaches (m): the water's own spans and nothing else (the bank is cut out of these cells).</summary>
    public const float VolumeHalfHeightM = 0.5f;

    /// <summary>The depth class of <paramref name="depth"/> (m, &gt; 0): <see cref="NavDoorways.ShallowArea"/>, <see cref="NavDoorways.WadeArea"/> or <see cref="NavDoorways.SwimArea"/>.</summary>
    public static int AreaOf(float depth) => depth <= Swim.WadeDepthM ? NavDoorways.ShallowArea : depth <= Swim.DeepM ? NavDoorways.WadeArea : NavDoorways.SwimArea;

    /// <summary>The band's water as an infantry-only tile source (<see cref="RecastNavmeshBaker.InfantryExtra"/>); null when the world has no band water.</summary>
    public static ITileTriangles? Source(TerrainWorld world)
    {
        var band = ShoreBand.Of(world);
        return band.Empty ? null : new BandWaterTriangles(world, band);
    }

    /// <summary>
    /// The band water's depth classes as area volumes in RECAST space: the cells of <see cref="Source"/> that hold water (depth &gt; 0), each class merged into rectangles
    /// (runs along a row, grown over the rows that repeat them), spanning the level ± <see cref="VolumeHalfHeightM"/>. Stamped after the woods and craters, before the minefields
    /// (which clip against them — <see cref="NavDoorways.Minefields(TerrainWorld, IReadOnlyList{NavDoorways.Volume}, IReadOnlyList{NavDoorways.Volume}, IReadOnlyList{NavDoorways.Volume})"/>).
    /// </summary>
    public static IReadOnlyList<NavDoorways.Volume> Volumes(TerrainWorld world)
    {
        // ⭐ a pure function of the water, the ground and the solids: kept per (surfaces, height grid, solids) — a rebake of the same world (O-7 A, an obstacle bake that kept
        //   them) does not pay it again. 📐 coast: 2 370 volumes, ~1-4 s.
        // ⛔ keyed on the TERRAIN's solids only (a signature of the prisms that are not dynamic obstacles): an obstacle bake's derived world (a new prism list every rebake) hits
        //   the same entry, and its obstacles never cut the band (R5 — the carve is S-3's own loop, never the obstacle bake's)
        var bySurfaces = VolumeCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatKey, _ => new Dictionary<long, IReadOnlyList<NavDoorways.Volume>>());
        long key = SolidsSignature(world);
        lock (byHeight)
        {
            if (byHeight.TryGetValue(key, out var hit)) return hit;
            var built = BuildVolumes(world);
            byHeight[key] = built;
            return built;
        }
    }

    private static readonly object FlatKey = new();
    private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>> VolumeCache = new();

    /// <summary>The identity of the world's terrain solids (its prisms that are not dynamic obstacles), order-sensitive.</summary>
    /// <summary>⭐ CE-5120 — the volumes of <paramref name="world"/> as a stamped load saved them: the cache <see cref="Volumes"/> answers from.</summary>
    internal static void Prime(TerrainWorld world, IReadOnlyList<NavDoorways.Volume> volumes)
    {
        var bySurfaces = VolumeCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, Dictionary<long, IReadOnlyList<NavDoorways.Volume>>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatKey, _ => new Dictionary<long, IReadOnlyList<NavDoorways.Volume>>());
        lock (byHeight) byHeight[SolidsSignature(world)] = volumes;
    }

    private static long SolidsSignature(TerrainWorld world)
    {
        unchecked
        {
            long h = 1469598103934665603L;
            foreach (var p in world.Prisms)
            {
                if (IsObstacle(p)) continue;
                h = (h ^ RuntimeHelpers.GetHashCode(p)) * 1099511628211L;
            }
            return h;
        }
    }

    private static IReadOnlyList<NavDoorways.Volume> BuildVolumes(TerrainWorld world)
    {
        var band = ShoreBand.Of(world);
        if (band.Empty) return Array.Empty<NavDoorways.Volume>();
        var water = TerrainWater.Of(world);
        var solids = SolidsIn(world, band.Min, band.Max);
        var list = new List<NavDoorways.Volume>();
        // ⭐ CE-5096 — part by part: a sparse terrain's fine ground is its insets' (the outer's water is the coarse mesh's)
        foreach (var part in TerrainWorldMesh.FineGroundCells(world)) VolumesOf(world, water, band, solids, part, list);
        return list;
    }

    private static void VolumesOf(TerrainWorld world, TerrainWater water, ShoreBand band, List<TerrainPrism> solids,
                                  (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) part, List<NavDoorways.Volume> list)
    {
        var (min, max, cell, nx, ny) = part;
        int ix0 = Math.Max(0, (int)MathF.Floor((band.Min.X - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((band.Max.X - min.X) / cell));
        int iy0 = Math.Max(0, (int)MathF.Floor((band.Min.Y - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((band.Max.Y - min.Y) / cell));
        if (ix0 > ix1 || iy0 > iy1) return;
        // open rectangles: (first column, last column, area, level) → first row
        var open = new Dictionary<(int C0, int C1, int Area, float Level), int>();
        var seen = new Dictionary<(int C0, int C1, int Area, float Level), int>();
        void Close((int C0, int C1, int Area, float Level) k, int row0, int row1)
        {
            float x0 = min.X + k.C0 * cell, x1 = MathF.Min(min.X + (k.C1 + 1) * cell, max.X);
            float y0 = min.Y + row0 * cell, y1 = MathF.Min(min.Y + (row1 + 1) * cell, max.Y);
            float lo = k.Level - VolumeHalfHeightM, hi = k.Level + VolumeHalfHeightM;
            list.Add(new NavDoorways.Volume(-1, new[] { x0, k.Level, y0, x1, k.Level, y0, x1, k.Level, y1, x0, k.Level, y1 }, lo, hi) { Area = k.Area, Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry });   // ⭐ CE-3844 (VW-3) — the infantry layer's water only
        }
        var rowSolids = new List<TerrainPrism>();
        for (int iy = iy0; iy <= iy1 + 1; iy++)
        {
            Fdp.Core.LoadProgress.ReportDetail("navmesh band water", iy - iy0, iy1 - iy0 + 1);   // ⭐ CE-2603 — per row: a load must report within the 5 s heartbeat
            seen.Clear();
            if (iy <= iy1)
            {
                // ⭐⭐ CE-3835 — the solids that can stand over THIS row only (one scan of the list per row, not one per cell), and the load's heartbeat per row:
                //   📐 city-battle (its river, ~4 000 solids): 6.5 s inside here without a progress report, and the editor was ejected on a heartbeat timeout
                //   ("the preview did not start": sam-site, rs-transit-react)
                Fdp.Core.LoadProgress.Report();
                float ry0 = min.Y + iy * cell, ry1 = MathF.Min(ry0 + cell, max.Y);
                rowSolids.Clear();
                foreach (var pr in solids) if (pr.Max.Y >= ry0 && pr.Min.Y <= ry1) rowSolids.Add(pr);
                int runStart = -1, runArea = 0; float runLevel = 0f;
                for (int ix = ix0; ix <= ix1 + 1; ix++)
                {
                    int area = 0; float level = 0f, depth = 0f;
                    var kind = ix <= ix1 ? CellOf(world, water, band, rowSolids, min, max, cell, ix, iy, out level, out depth) : Cell.None;
                    if (kind == Cell.Water) area = AreaOf(depth);
                    else if (kind == Cell.Rim) list.Add(RimVolume(world, min, max, cell, ix, iy));   // its own height: one volume per cell
                    if (runStart >= 0 && (area != runArea || level != runLevel))
                    {
                        seen[(runStart, ix - 1, runArea, runLevel)] = 0;
                        runStart = -1;
                    }
                    if (area != 0 && runStart < 0) { runStart = ix; runArea = area; runLevel = level; }
                }
            }
            // close every open rectangle this row does not repeat; open the new runs
            List<(int, int, int, float)>? done = null;
            foreach (var kv in open)
                if (!seen.ContainsKey(kv.Key)) (done ??= new List<(int, int, int, float)>()).Add(kv.Key);
            if (done != null)
                foreach (var k in done) { Close(k, open[k], iy - 1); open.Remove(k); }
            foreach (var k in seen.Keys)
                if (!open.ContainsKey(k)) open[k] = iy;
        }
    }

    /// <summary>⭐ CE-3824 — is <paramref name="p"/> (engine x, y) water of the shore band (inside it, deeper than 0)? The same cells the bake uses.</summary>
    public static bool IsBandWater(TerrainWorld world, Vector2 p)
    {
        var band = ShoreBand.Of(world);
        if (band.Empty || !band.Contains(p)) return false;
        var water = TerrainWater.Of(world);
        return water.At(p) != null && water.DepthAt(world, p) > 0f;
    }

    /// <summary>
    /// ⭐ CE-3824 — a RIM cell's area volume: <see cref="NavDoorways.ShallowArea"/> over the cell's own bed heights (± 0.3 m) — the dry rim of a carved bed is walked like the shallows (×1),
    /// and ⛔ like every cell under a water polygon before the band existed it stays CLOSED to a move that may not swim (an unordered man, a kept man aboard a beached craft never steps
    /// onto it — 📐 nv-board-and-stand: rim ground open to all pulled the deck's standers off a beached craft); a ford reaches the bank across it.
    /// </summary>
    private static NavDoorways.Volume RimVolume(TerrainWorld world, Vector2 min, Vector2 max, float cell, int ix, int iy)
    {
        float x0 = min.X + ix * cell, y0 = min.Y + iy * cell;
        float x1 = MathF.Min(x0 + cell, max.X), y1 = MathF.Min(y0 + cell, max.Y);
        float h00 = world.GroundHeightAt(x0, y0), h10 = world.GroundHeightAt(x1, y0), h11 = world.GroundHeightAt(x1, y1), h01 = world.GroundHeightAt(x0, y1);
        float lo = MathF.Min(MathF.Min(h00, h10), MathF.Min(h11, h01)) - 0.3f, hi = MathF.Max(MathF.Max(h00, h10), MathF.Max(h11, h01)) + 0.3f;
        return new NavDoorways.Volume(-1, new[] { x0, lo, y0, x1, lo, y0, x1, lo, y1, x0, lo, y1 }, lo, hi) { Area = NavDoorways.ShallowArea, Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry };   // ⭐ CE-3844 (VW-3)
    }

    /// <summary>The band's water as triangles (the infantry layer's second source), on the ground mesh's own cells.</summary>
    private sealed class BandWaterTriangles : ITileTriangles
    {
        private readonly TerrainWorld _world;
        private readonly ShoreBand _band;
        private readonly TerrainWater _water;

        public BandWaterTriangles(TerrainWorld world, ShoreBand band) { _world = world; _band = band; _water = TerrainWater.Of(world); }

        public bool TryGetBounds(out RcVec3f min, out RcVec3f max)
        {
            min = new RcVec3f(_band.Min.X, -1000f, _band.Min.Y);
            max = new RcVec3f(_band.Max.X, 1000f, _band.Max.Y);
            return !_band.Empty;
        }

        public void Gather(float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
        {
            if (x1 < _band.Min.X || x0 > _band.Max.X || z1 < _band.Min.Y || z0 > _band.Max.Y) return;
            var parts = TerrainWorldMesh.FineGroundCells(_world);
            for (int i = 0; i < parts.Count; i++) Gather(parts[i], x0, z0, x1, z1, verts, indices);
        }

        private void Gather((Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) part, float x0, float z0, float x1, float z1, List<float> verts, List<int> indices)
        {
            var (min, max, cell, nx, ny) = part;
            int ix0 = Math.Max(0, (int)MathF.Floor((x0 - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((x1 - min.X) / cell));
            int iy0 = Math.Max(0, (int)MathF.Floor((z0 - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((z1 - min.Y) / cell));
            if (ix0 > ix1 || iy0 > iy1) return;
            var solids = SolidsIn(_world, new Vector2(x0, z0), new Vector2(x1, z1));
            for (int iy = iy0; iy <= iy1; iy++)
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    var kind = CellOf(_world, _water, _band, solids, min, max, cell, ix, iy, out float level, out _);
                    if (kind == Cell.None) continue;
                    float ax = min.X + ix * cell, ay = min.Y + iy * cell;
                    float bx = MathF.Min(ax + cell, max.X), by = MathF.Min(ay + cell, max.Y);
                    int b = verts.Count / 3;
                    if (kind == Cell.Water)
                    {
                        // the water's surface, flat at the body's level (Recast space: x east, y up, z north; wound up-facing as WaterTileTriangles)
                        verts.Add(ax); verts.Add(level); verts.Add(ay);
                        verts.Add(bx); verts.Add(level); verts.Add(ay);
                        verts.Add(bx); verts.Add(level); verts.Add(by);
                        verts.Add(ax); verts.Add(level); verts.Add(by);
                    }
                    else
                    {
                        // ⭐ the dry rim / an islet of a carved bed is GROUND: the ground's own quad at the bed's heights, plain walkable area
                        verts.Add(ax); verts.Add(_world.GroundHeightAt(ax, ay)); verts.Add(ay);
                        verts.Add(bx); verts.Add(_world.GroundHeightAt(bx, ay)); verts.Add(ay);
                        verts.Add(bx); verts.Add(_world.GroundHeightAt(bx, by)); verts.Add(by);
                        verts.Add(ax); verts.Add(_world.GroundHeightAt(ax, by)); verts.Add(by);
                    }
                    indices.Add(b); indices.Add(b + 2); indices.Add(b + 1);
                    indices.Add(b); indices.Add(b + 3); indices.Add(b + 2);
                }
        }
    }
}
