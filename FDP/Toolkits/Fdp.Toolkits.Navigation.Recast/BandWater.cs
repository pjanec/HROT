using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using DotRecast.Core.Numerics;
using Fdp.Toolkit.Terrain;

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
    public const float BandM = 300f;

    /// <summary>The cell (m) of the shore-distance field: the band's edge is this coarse (the field is exact distance between cell centres).</summary>
    public const float FieldCellM = 4f;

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

    /// <summary>A dynamic obstacle's prism (the obstacle bake's, <see cref="TerrainObstacles.LabelPrefix"/>) — never a solid of the band (R5: a vessel is cut by S-3's own loop).</summary>
    private static bool IsObstacle(TerrainPrism p) => p.Label != null && p.Label.StartsWith(TerrainObstacles.LabelPrefix, StringComparison.Ordinal);

    /// <summary>The identity of the world's terrain solids (its prisms that are not dynamic obstacles), order-sensitive.</summary>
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
            list.Add(new NavDoorways.Volume(-1, new[] { x0, k.Level, y0, x1, k.Level, y0, x1, k.Level, y1, x0, k.Level, y1 }, lo, hi) { Area = k.Area });
        }
        var rowSolids = new List<TerrainPrism>();
        for (int iy = iy0; iy <= iy1 + 1; iy++)
        {
            Fdp.Core.LoadProgress.Report();   // ⭐ CE-2603 — per row: a load must report within the 5 s heartbeat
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

    /// <summary>What one ground cell of the band holds.</summary>
    private enum Cell : byte { None, Water, Rim }

    /// <summary>
    /// One ground cell of the band (its centre in a water polygon, inside the band, not under a solid standing out of the water): <see cref="Cell.Water"/> where the bed lies below the
    /// level (its body's level and the depth at its centre); <see cref="Cell.Rim"/> where the bed lies at or above it in a body whose bed IS carved (<see cref="Carved"/>) — the dry rim
    /// and islets of a carved bed are GROUND (TerrainWater.DepthAt is 0 there), and they join the bank to the water; ⛔ never a water surface under them. A body with no carved bed at all
    /// (water drawn on flat ground — no depth anywhere) stays as the ground mesh left it: cut, impassable.
    /// </summary>
    private static Cell CellOf(TerrainWorld world, TerrainWater water, ShoreBand band, List<TerrainPrism> solids, Vector2 min, Vector2 max, float cell, int ix, int iy,
                               out float level, out float depth)
    {
        level = 0f; depth = 0f;
        float x0 = min.X + ix * cell, y0 = min.Y + iy * cell;
        float x1 = MathF.Min(x0 + cell, max.X), y1 = MathF.Min(y0 + cell, max.Y);
        var centre = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        if (!band.Contains(centre) || water.At(centre) is not { } body) return Cell.None;   // the band first: one array read
        level = TerrainWater.LevelOf(world, body);
        if (!float.IsFinite(level)) return Cell.None;
        if (WaterTileTriangles.UnderSolid(solids, x0, y0, x1, y1, level)) return Cell.None;
        depth = level - TerrainWater.BedAt(world, centre);
        if (depth > 0f) return Cell.Water;
        return Carved(world, body) ? Cell.Rim : Cell.None;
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
        return new NavDoorways.Volume(-1, new[] { x0, lo, y0, x1, lo, y0, x1, lo, y1, x0, lo, y1 }, lo, hi) { Area = NavDoorways.ShallowArea };
    }

    /// <summary>⭐ CE-3824 — does <paramref name="body"/> have a carved bed (somewhere under it the ground lies below its level, sampled on the ground's cells)? Kept per (surfaces, height grid).</summary>
    private static bool Carved(TerrainWorld world, TerrainSurface body)
    {
        var bySurfaces = CarvedCache.GetValue(world.Surfaces, _ => new ConditionalWeakTable<object, ConditionalWeakTable<TerrainSurface, object>>());
        var byHeight = bySurfaces.GetValue(world.GroundKey ?? FlatKey, _ => new ConditionalWeakTable<TerrainSurface, object>());
        return (bool)byHeight.GetValue(body, b => IsCarved(world, b));
    }

    private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ConditionalWeakTable<object, ConditionalWeakTable<TerrainSurface, object>>> CarvedCache = new();

    private static object IsCarved(TerrainWorld world, TerrainSurface body)
    {
        float level = TerrainWater.LevelOf(world, body);
        if (!float.IsFinite(level)) return false;
        foreach (var (min, max, cell, nx, ny) in TerrainWorldMesh.FineGroundCells(world))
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

    private static List<TerrainPrism> SolidsIn(TerrainWorld world, Vector2 a, Vector2 b)
    {
        var solids = new List<TerrainPrism>();
        foreach (var pr in world.Prisms)
            if (pr.Footprint.Length >= 3 && !IsObstacle(pr) && pr.Max.X >= a.X && pr.Min.X <= b.X && pr.Max.Y >= a.Y && pr.Min.Y <= b.Y) solids.Add(pr);
        return solids;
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

    /// <summary>
    /// ⭐ CE-3824 (R1) — WHERE the band lies: the exact distance (between <see cref="FieldCellM"/> cell centres) from every LAND cell — a cell inside the world's bounds whose
    /// centre is under no water — over the water's box grown by <see cref="BandM"/>. ⛔ The map's edge is never a shore: outside the world's bounds there is no cell, so nothing seeds
    /// from it. Built once per surface list (as <see cref="TerrainWater"/>); a query allocates nothing.
    /// </summary>
    public sealed class ShoreBand
    {
        private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, ShoreBand> Cache = new();

        /// <summary>The band of <paramref name="world"/>'s water (built on first ask, shared by every world with the same surfaces).</summary>
        public static ShoreBand Of(TerrainWorld world) => Cache.GetValue(world.Surfaces, _ => new ShoreBand(world));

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
