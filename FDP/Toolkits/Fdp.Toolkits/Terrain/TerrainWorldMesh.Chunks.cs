using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Terrain
{
    public static partial class TerrainWorldMesh
    {
        /// <summary>⭐ CE-3423 L-1 — the chunk side the grid aims at (m); the real side is a whole number of ground cells.</summary>
        public const float TargetChunkSize = 256f;

        /// <summary>⭐ CE-3423 L-2 — the coarsest ground cell a level may have (m).</summary>
        public const float MaxLevelCell = 16f;

        /// <summary>
        /// ⭐ CE-3423 (docs/DESIGN_Map_3D_Mode.md §6ah L-1, L-2) — the chunk grid over the ground layout: a chunk is a whole number of the soup's ground cells, so its level 0
        /// is exactly the soup's cells there. Levels while the coarse cell stays ≤ <see cref="MaxLevelCell"/> (at least one).
        /// </summary>
        public static TerrainChunkLayout ChunkLayout(TerrainWorld world, int set = 0) => Chunks.For(world, set).Layout;

        /// <summary>⭐ <c>CE-5103</c> (sparse terrain B3 step 5, DESIGN_Sparse_Terrain_Build §13) — how many chunk sets a terrain is drawn as: ONE for a one-grid or flat terrain
        /// (exactly as before); for a terrain with insets the OUTER first (at its own cell, the insets' collars left out of it), then one per inset (at its cell).</summary>
        public static int ChunkSetCount(TerrainWorld world) => Chunks.All(world).Length;

        /// <summary>
        /// ⭐ CE-3423 — one chunk's GROUND at <paramref name="level"/>: level 0 = the soup's own cells (<c>AddGroundCell</c>, the same cut and forest tag); a coarser level
        /// samples the height at cell × 2^level and cuts only under water (L-3). Every chunk hangs a skirt down its interior edges (L-4), tagged as ground with
        /// <see cref="SkirtMaterial"/>, so two levels side by side leave no crack.
        /// </summary>
        public static void BuildChunkGround(TerrainWorld world, int cx, int cy, int level, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, int set = 0)
        {
            var ch = Chunks.For(world, set);
            var ix = RegionIndex.For(world);
            var (gmin, gmax, cell, nx, ny) = (ch.Min, ch.Max, ch.Cell, ch.Nx, ch.Ny);
            int per = ch.CellsPerChunk;
            int x0 = cx * per, y0 = cy * per, x1 = Math.Min(nx, x0 + per), y1 = Math.Min(ny, y0 + per);
            if (x0 >= x1 || y0 >= y1) return;
            level = Math.Clamp(level, 0, ch.Layout.Levels - 1);
            if (level == 0)
            {
                for (int iy = y0; iy < y1; iy++)
                    for (int jx = x0; jx < x1; jx++)
                        if (!ch.InHole(jx, iy)) AddGroundCell(world, gmin, gmax, cell, jx, iy, ix.Bins, v, t, g);
            }
            else
            {
                int step = 1 << level;
                for (int iy = y0; iy < y1; iy += step)
                    for (int jx = x0; jx < x1; jx += step)
                    {
                        int sx = Math.Min(step, x1 - jx), sy = Math.Min(step, y1 - iy);
                        if (!ch.MeetsHole(jx, iy, sx, sy)) { AddCoarseCell(world, gmin, gmax, cell, jx, iy, sx, sy, ix.Bins, v, t, g); continue; }
                        // ⭐ CE-5103 — a block an inset's collar cuts: its remaining cells at full resolution, skirted round the block so no crack shows against its coarse neighbours
                        int before = t.Count;
                        for (int y = iy; y < iy + sy; y++)
                            for (int x = jx; x < jx + sx; x++)
                                if (!ch.InHole(x, y)) AddGroundCell(world, gmin, gmax, cell, x, y, ix.Bins, v, t, g);
                        if (t.Count != before) SkirtRect(world, gmin, gmax, cell, jx, iy, jx + sx, iy + sy, v, t, g);
                    }
            }
            // ⭐ CE-5103 — an inset's set also skirts its own outer edges (its collar zips every fine vertex; a coarse level has fewer)
            AddSkirts(world, gmin, gmax, cell, x0, y0, x1, y1, 1 << level, ch.Collar != null ? -1 : nx, ch.Collar != null ? -1 : ny, v, t, g);
        }

        /// <summary>The material tag of a chunk's skirt (ground, never seen from above).</summary>
        public const string SkirtMaterial = "skirt";

        private static void AddCoarseCell(TerrainWorld world, Vector2 min, Vector2 max, float cell, int ix, int iy, int sx, int sy, GroundBins bins,
                                          List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            float x0 = min.X + (ix * cell), y0 = min.Y + (iy * cell);
            float x1 = MathF.Min(min.X + ((ix + sx) * cell), max.X), y1 = MathF.Min(min.Y + ((iy + sy) * cell), max.Y);
            var centre = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            if (bins.InWater(centre)) return;
            int b = v.Count;
            v.Add(new Vector3(x0, y0, world.GroundHeightAt(x0, y0)));
            v.Add(new Vector3(x1, y0, world.GroundHeightAt(x1, y0)));
            v.Add(new Vector3(x1, y1, world.GroundHeightAt(x1, y1)));
            v.Add(new Vector3(x0, y1, world.GroundHeightAt(x0, y1)));
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Ground, bins.GroundMaterialAt(centre));
            g.Add(tag); g.Add(tag);
        }

        /// <summary>L-4 — a strip down each INTERIOR edge of the chunk (not the terrain's outer edge, where the apron meets it), sampled at the level's step.</summary>
        private static void AddSkirts(TerrainWorld world, Vector2 min, Vector2 max, float cell, int x0, int y0, int x1, int y1, int step, int nx, int ny,
                                      List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            float depth = (2 * step * cell) + 1f;
            float X(int i) => MathF.Min(min.X + (i * cell), max.X);
            float Y(int i) => MathF.Min(min.Y + (i * cell), max.Y);
            bool all = nx < 0;   // ⭐ CE-5103 — every edge, the set's outer ones included
            if (all) { nx = int.MaxValue; ny = int.MaxValue; SkirtRect(world, min, max, cell, x0, y0, x1, y1, v, t, g, step); return; }
            if (x0 > 0) for (int i = y0; i < y1; i += step) Skirt(world, new Vector2(X(x0), Y(i)), new Vector2(X(x0), Y(Math.Min(i + step, y1))), depth, v, t, g);
            if (x1 < nx) for (int i = y0; i < y1; i += step) Skirt(world, new Vector2(X(x1), Y(i)), new Vector2(X(x1), Y(Math.Min(i + step, y1))), depth, v, t, g);
            if (y0 > 0) for (int i = x0; i < x1; i += step) Skirt(world, new Vector2(X(i), Y(y0)), new Vector2(X(Math.Min(i + step, x1)), Y(y0)), depth, v, t, g);
            if (y1 < ny) for (int i = x0; i < x1; i += step) Skirt(world, new Vector2(X(i), Y(y1)), new Vector2(X(Math.Min(i + step, x1)), Y(y1)), depth, v, t, g);
        }

        /// <summary>A skirt down all four edges of the cells [x0, x1) × [y0, y1), sampled every <paramref name="step"/> cells.</summary>
        private static void SkirtRect(TerrainWorld world, Vector2 min, Vector2 max, float cell, int x0, int y0, int x1, int y1,
                                      List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, int step = 1)
        {
            float depth = (2 * Math.Max(step, 4) * cell) + 1f;
            float X(int i) => MathF.Min(min.X + (i * cell), max.X);
            float Y(int i) => MathF.Min(min.Y + (i * cell), max.Y);
            for (int i = y0; i < y1; i += step)
            {
                int j = Math.Min(i + step, y1);
                Skirt(world, new Vector2(X(x0), Y(i)), new Vector2(X(x0), Y(j)), depth, v, t, g);
                Skirt(world, new Vector2(X(x1), Y(i)), new Vector2(X(x1), Y(j)), depth, v, t, g);
            }
            for (int i = x0; i < x1; i += step)
            {
                int j = Math.Min(i + step, x1);
                Skirt(world, new Vector2(X(i), Y(y0)), new Vector2(X(j), Y(y0)), depth, v, t, g);
                Skirt(world, new Vector2(X(i), Y(y1)), new Vector2(X(j), Y(y1)), depth, v, t, g);
            }
        }

        private static void Skirt(TerrainWorld world, Vector2 a, Vector2 c, float depth, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            float za = world.GroundHeightAt(a.X, a.Y), zc = world.GroundHeightAt(c.X, c.Y);
            int b = v.Count;
            v.Add(new Vector3(a, za)); v.Add(new Vector3(c, zc)); v.Add(new Vector3(c, zc - depth)); v.Add(new Vector3(a, za - depth));
            t.Add(b); t.Add(b + 1); t.Add(b + 2);
            t.Add(b); t.Add(b + 2); t.Add(b + 3);
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Ground, SkirtMaterial);
            g.Add(tag); g.Add(tag);
        }

        /// <summary>
        /// ⭐ CE-3423 L-5 — what stands in one chunk: the prisms, walkables and water surfaces whose box CENTRE lies in it (each drawn once, by the soup's own builders).
        /// Water is appended last, as flat triangles (<see cref="AppendWater"/>); <paramref name="waterTriangles"/> = how many of the triangles at the end are water.
        /// </summary>
        public static void BuildChunkObjects(TerrainWorld world, int cx, int cy, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, out int waterTriangles, int set = 0)
            => BuildChunkObjects(world, cx, cy, null, v, t, g, out waterTriangles, set);

        /// <summary>
        /// ⭐ <c>CE-4392</c> (DESIGN_Map_3D_Mode §6aj X-1 / X-2) — the chunk's objects as <paramref name="damage"/> leaves them (null = none, the plain build): a collapsed building's
        /// pieces skipped and its rubble drawn as a HEAP (<see cref="AddHeap"/>) in the chunk of the mound's centre; a breached panel re-cut (<see cref="DamagedBuildings.RecutPanel"/>) in
        /// the chunk of the panel's midpoint. ⛔ The world is not changed.
        /// </summary>
        public static void BuildChunkObjects(TerrainWorld world, int cx, int cy, BuildingDamageTable? damage, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, out int waterTriangles, int set = 0)
        {
            var ch = Chunks.For(world, set);
            int k = (cy * ch.Layout.Nx) + cx;
            waterTriangles = 0;
            if ((uint)k >= (uint)ch.Prisms.Length) return;
            foreach (int p in ch.Prisms[k])
            {
                var prism = world.Prisms[p];
                if (damage != null && !DamagedBuildings.Keeps(prism, damage)) continue;
                if (IsRoofCap(prism)) AddGable(prism, v, t, g);   // ⭐ CE-4377 §6ai R-1 — a pitched roof drawn as one (the cap stays the world's for sight and fire)
                else
                {
                    AddPrism(prism, v, t, g);
                    if (HasPaintedWindows(prism)) AddPaintedWindows(prism, v, t, g);   // ⭐ a solid building's windows, painted on (presentation only)
                }
            }
            if (damage != null)
            {
                var panels = new List<int>();
                DamagedBuildings.BreachedPanels(damage, panels);
                var pieces = new List<TerrainPrism>();
                foreach (int pi in panels)
                {
                    if ((uint)pi >= (uint)world.Panels.Count || !DamagedBuildings.IsRecut(world, damage, pi)) continue;
                    var panel = world.Panels[pi];
                    var mid = (panel.A + panel.B) * 0.5f;
                    if (ch.ChunkOf(mid, mid) != k) continue;
                    pieces.Clear();
                    DamagedBuildings.RecutPanel(world, damage, pi, pieces);
                    foreach (var piece in pieces) AddPrism(piece, v, t, g);
                    foreach (var breach in damage.BreachesOf(pi))
                    {
                        AddScorch(panel, breach, v, t, g);      // ⭐ X-7 — the soot round each breach
                        AddBrokenRim(panel, breach, v, t, g);   // ⭐ X-8 — its rim broken: bricks reaching in, bricks gone
                    }
                }
                foreach (int b in damage.CollapsedBuildings)
                {
                    if ((uint)b >= (uint)world.Buildings.Count) continue;
                    foreach (var rubble in BuildingDamageTable.PiecesOf(world, b))   // ⭐ CE-3438 — the mound clipped to land
                        if (ch.ChunkOf(rubble.Min, rubble.Max) == k) AddHeap(rubble, v, t, g);
                }
            }
            // ⭐ CE-4591 (P-4, V-11) — a crater's soot, drawn while its record exists (the baked world carries the craters it laid in), in the chunk of its centre
            if (world.HeightCraters is { } craters)
                for (int i = 0; i < craters.Count; i++)
                    if (ch.ChunkOf(craters[i].Centre, craters[i].Centre) == k) AddCraterScorch(world, craters[i], v, t, g);
            foreach (int w in ch.Walkables[k])
                if (!world.Walkables[w].DrawnByEntity && (damage == null || DamagedBuildings.Keeps(world.Walkables[w], damage))) AddWalkable(world.Walkables[w], v, t, g);
            int before = t.Count;
            foreach (int s in ch.Water[k]) AppendWater(world, world.Surfaces[s], v, t);
            if (ch.Holes != null) AppendOuterSea(world, ch, cx, cy, v, t);
            waterTriangles = (t.Count - before) / 3;
        }

        /// <summary>
        /// ⭐ <c>CE-6571</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3e) — the INTERIOR of a vehicle's layout (<paramref name="local"/> = <see cref="FramePieces.Local"/>):
        /// only the pieces the vehicle's model does NOT draw — no <c>merged</c> wall panel (its prisms are not <see cref="TerrainPrism.DrawnByEntity"/>, the panel carries the mark),
        /// no merged floor / roof, and ⛔ no ground (the frame's scratch ground is not part of the vehicle). Under <paramref name="damage"/> a breached inner panel is re-cut, as a
        /// building's (<see cref="DamagedBuildings"/>). The same <c>AddPrism</c> / <c>AddWalkable</c> as the terrain's — one mesher.
        /// </summary>
        public static void BuildInterior(TerrainWorld local, BuildingDamageTable? damage, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            foreach (var prism in local.Prisms)
            {
                if (!IsDrawn(prism) || IsMergedPanel(local, prism.Panel) || (damage != null && !DamagedBuildings.Keeps(prism, damage))) continue;
                AddPrism(prism, v, t, g);
            }
            if (damage != null)
            {
                var panels = new List<int>();
                DamagedBuildings.BreachedPanels(damage, panels);
                var pieces = new List<TerrainPrism>();
                foreach (int pi in panels)
                {
                    if ((uint)pi >= (uint)local.Panels.Count || IsMergedPanel(local, pi) || !DamagedBuildings.IsRecut(local, damage, pi)) continue;
                    pieces.Clear();
                    DamagedBuildings.RecutPanel(local, damage, pi, pieces);
                    foreach (var piece in pieces) AddPrism(piece, v, t, g);
                    foreach (var breach in damage.BreachesOf(pi))
                    {
                        AddScorch(local.Panels[pi], breach, v, t, g);
                        AddBrokenRim(local.Panels[pi], breach, v, t, g);
                    }
                }
            }
            foreach (var w in local.Walkables)
                if (!w.DrawnByEntity && (damage == null || DamagedBuildings.Keeps(w, damage))) AddWalkable(w, v, t, g);
        }

        private static bool IsMergedPanel(TerrainWorld world, int panel) => panel >= 0 && world.Panels[panel].Merged;

        /// <summary>
        /// ⭐ CE-1033 S4 (moved here by CE-3423 so the whole build and the chunks share it) — a water surface as flat triangles at the lowest ground height round its edge,
        /// a little below the bank, wound up (+Z).
        /// </summary>
        public static void AppendWater(TerrainWorld world, TerrainSurface s, List<Vector3> v, List<int> idx)
        {
            if (s.Type != TerrainSurfaceType.Water || s.Polygon.Length < 3) return;
            float level = TerrainWater.LevelOf(world, s);   // ⭐ CE-11074 (DD-036 P-3) — the ONE level, shared with the gateway's water part
            int b = v.Count;
            foreach (var p in s.Polygon) v.Add(new Vector3(p, level));
            for (int i = 0; i + 2 < s.Triangles.Length; i += 3)
            {
                int i0 = b + s.Triangles[i], i1 = b + s.Triangles[i + 1], i2 = b + s.Triangles[i + 2];
                bool up = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]).Z >= 0f;
                idx.Add(i0); idx.Add(up ? i1 : i2); idx.Add(up ? i2 : i1);
            }
        }

        /// <summary>⭐ CE-4392 X-3 — the chunk indices (<c>cy · Nx + cx</c>) whose objects show building <paramref name="building"/>.</summary>
        public static IReadOnlyList<int> ChunksOfBuilding(TerrainWorld world, int building, int set = 0) => Chunks.For(world, set).OfBuilding(world, building);

        /// <summary>⭐ CE-5103 — the outer SEA (water with no polygon, CE-5098): flat water at its level over each block of the outer chunk it reaches.</summary>
        private static void AppendOuterSea(TerrainWorld world, Chunks ch, int cx, int cy, List<Vector3> v, List<int> t)
        {
            var water = TerrainWater.Of(world);
            const int Block = 8;
            int x0 = cx * ch.CellsPerChunk, y0 = cy * ch.CellsPerChunk, x1 = Math.Min(ch.Nx, x0 + ch.CellsPerChunk), y1 = Math.Min(ch.Ny, y0 + ch.CellsPerChunk);
            for (int y = y0; y < y1; y += Block)
                for (int x = x0; x < x1; x += Block)
                {
                    var min = ch.Min + new Vector2(x, y) * ch.Cell;
                    var max = Vector2.Min(ch.Max, min + new Vector2(Block * ch.Cell));
                    if (!water.SeaOverlaps(min, max, out float level)) continue;
                    int b = v.Count;
                    v.Add(new Vector3(min.X, min.Y, level)); v.Add(new Vector3(max.X, min.Y, level)); v.Add(new Vector3(max.X, max.Y, level)); v.Add(new Vector3(min.X, max.Y, level));
                    t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                }
        }

        /// <summary>⭐ CE-3423 — one chunk grid of a world and which pieces belong to which chunk (their box centre), built once per world. ⭐ CE-5103 — one per chunk SET
        /// (<see cref="ChunkSetCount"/>): a one-grid terrain has exactly one; a terrain with insets has the outer's (with the insets' collars as holes) and one per inset
        /// (<see cref="GroundLayouts"/>, the soup's own). A piece belongs to the set whose ground it stands on: the first inset layout holding its centre, else the outer.</summary>
        private sealed class Chunks
        {
            /// <summary>The outer set's chunk edge in cells (20 m ⇒ 1.28 km: a 40 km outer is ~1 000 chunks, not ~24 000).</summary>
            private const int OuterCellsPerChunk = 64;

            private static readonly ConditionalWeakTable<TerrainWorld, Chunks[]> Memo = new();
            public static Chunks[] All(TerrainWorld world) => Memo.GetValue(world, Build);
            public static Chunks For(TerrainWorld world, int set = 0) => All(world)[set];

            public readonly TerrainChunkLayout Layout;
            public readonly int CellsPerChunk, Nx, Ny;
            public readonly Vector2 Min, Max;
            public readonly float Cell;
            public readonly List<int>[] Prisms, Walkables, Water;
            /// <summary>The outer set's holes: the cell rectangles [X0, X1) × [Y0, Y1) the insets and their collars cover. Null on every other set.</summary>
            public readonly (int X0, int Y0, int X1, int Y1)[]? Holes;
            /// <summary>An inset set's collar: the outer lattice rectangle it zips its edge out to (null without an outer, and on the outer set).</summary>
            public readonly (Vector2 Origin, float Cell, int I0, int I1, int J0, int J1)? Collar;
            private readonly (Vector2 Min, Vector2 Max)[]? _insets;   // every inset layout, for ownership (null: one set)
            private readonly int _set;                                // this set's inset (−1 = the outer, or the only set)

            private static Chunks[] Build(TerrainWorld world)
            {
                var insets = world.Insets;
                if (insets.Count == 0 || insets[0].Whole)
                {
                    var (min, max, cell, nx, ny) = RegionIndex.For(world).Layout;
                    return new[] { new Chunks(world, min, max, cell, nx, ny, Math.Max(1, (int)MathF.Round(TargetChunkSize / cell)), MaxLevelCell, null, null, -1, null) };
                }
                var layouts = RegionIndex.For(world).Layouts;
                var rects = new (Vector2, Vector2)[layouts.Count];
                for (int i = 0; i < layouts.Count; i++) rects[i] = (layouts[i].Min, layouts[i].Max);
                var list = new List<Chunks>(layouts.Count + 1);
                var collars = new (Vector2 Origin, float Cell, int I0, int I1, int J0, int J1)?[layouts.Count];
                if (world.Outer is { } outer)
                {
                    var g = outer.Grid; float c = g.CellSize; int onx = g.Cols - 1, ony = g.Rows - 1;
                    var holes = new (int, int, int, int)[layouts.Count];
                    for (int i = 0; i < layouts.Count; i++)
                    {
                        // ⭐ the apron's own collar rule (§13), on the OUTER's lattice
                        var lat = ApronLatticeOf(layouts[i].Min - g.Origin, layouts[i].Max - g.Origin, 0f, c);
                        int i0 = Math.Clamp(lat.Ci0, 0, onx), i1 = Math.Clamp(lat.Ci1, 0, onx), j0 = Math.Clamp(lat.Cj0, 0, ony), j1 = Math.Clamp(lat.Cj1, 0, ony);
                        holes[i] = (i0, j0, i1, j1);
                        collars[i] = (g.Origin, c, i0, i1, j0, j1);
                    }
                    list.Add(new Chunks(world, g.Origin, g.Origin + new Vector2(onx * c, ony * c), c, onx, ony, OuterCellsPerChunk, float.MaxValue, holes, null, -1, rects));
                }
                for (int i = 0; i < layouts.Count; i++)
                {
                    var (min, max, cell, nx, ny) = layouts[i];
                    list.Add(new Chunks(world, min, max, cell, nx, ny, Math.Max(1, (int)MathF.Round(TargetChunkSize / cell)), MaxLevelCell, null, collars[i], i, rects));
                }
                return list.ToArray();
            }

            private Chunks(TerrainWorld world, Vector2 gmin, Vector2 gmax, float cell, int nx, int ny, int per, float maxLevelCell,
                           (int, int, int, int)[]? holes, (Vector2, float, int, int, int, int)? collar, int set, (Vector2, Vector2)[]? insets)
            {
                Min = gmin; Max = gmax; Cell = cell; Nx = nx; Ny = ny; CellsPerChunk = per; Holes = holes; Collar = collar; _set = set; _insets = insets;
                int cnx = (nx + CellsPerChunk - 1) / CellsPerChunk, cny = (ny + CellsPerChunk - 1) / CellsPerChunk;
                int levels = 1;
                while (levels < 4 && cell * (1 << levels) <= maxLevelCell + 1e-3f && (1 << levels) <= CellsPerChunk) levels++;
                var (_, _) = SoupExtent(world, out float zLo, out float zHi, out bool any);
                if (!any) { zLo = 0f; zHi = 0f; }
                if (holes != null && world.Outer is { } o) { zLo = MathF.Min(zLo, o.Grid.MinZ); zHi = MathF.Max(zHi, o.Grid.MaxZ); }
                Layout = new TerrainChunkLayout(gmin, CellsPerChunk * cell, cell, cnx, cny, levels, zLo, zHi);
                int n = cnx * cny;
                Prisms = New(n); Walkables = New(n); Water = New(n);
                void File(List<int>[] into, Vector2 min, Vector2 max, int k) { int c = ChunkOf(min, max); if (c >= 0) into[c].Add(k); }
                for (int k = 0; k < world.Prisms.Count; k++)
                    if (IsDrawn(world.Prisms[k])) File(Prisms, world.Prisms[k].Min, world.Prisms[k].Max, k);   // ⭐ CE-4656 — never a self-drawn entity's box
                for (int k = 0; k < world.Walkables.Count; k++) File(Walkables, world.Walkables[k].Min, world.Walkables[k].Max, k);
                for (int k = 0; k < world.Surfaces.Count; k++)
                    if (world.Surfaces[k].Type == TerrainSurfaceType.Water) File(Water, world.Surfaces[k].Min, world.Surfaces[k].Max, k);
            }

            public bool InHole(int x, int y)
            {
                if (Holes is not { } holes) return false;
                foreach (var h in holes) if (x >= h.X0 && x < h.X1 && y >= h.Y0 && y < h.Y1) return true;
                return false;
            }

            public bool MeetsHole(int x, int y, int sx, int sy)
            {
                if (Holes is not { } holes) return false;
                foreach (var h in holes) if (x < h.X1 && x + sx > h.X0 && y < h.Y1 && y + sy > h.Y0) return true;
                return false;
            }

            /// <summary>Does the ground at <paramref name="p"/> belong to this set?</summary>
            public bool Owns(Vector2 p)
            {
                if (_insets == null) return true;
                for (int i = 0; i < _insets.Length; i++)
                    if (p.X >= _insets[i].Min.X && p.X < _insets[i].Max.X && p.Y >= _insets[i].Min.Y && p.Y < _insets[i].Max.Y) return i == _set;
                return _set < 0;
            }

            /// <summary>The chunk holding a box's centre (the damage drawing's owner rule, CE-4392); −1 when another set owns it.</summary>
            public int ChunkOf(Vector2 min, Vector2 max) => Owns((min + max) * 0.5f) ? Of(min, max) : -1;

            private static List<int>[] New(int n) { var a = new List<int>[n]; for (int i = 0; i < n; i++) a[i] = new List<int>(); return a; }

            /// <summary>⭐ CE-4392 X-3 — the chunks holding a piece of building <paramref name="b"/> (its prisms, walkables, its panels' midpoints, its rubble's centre), built once per world.</summary>
            public IReadOnlyList<int> OfBuilding(TerrainWorld world, int b)
            {
                lock (_byBuildingLock)
                {
                    if (_byBuilding == null)
                    {
                        var map = new Dictionary<int, List<int>>();
                        void Add(int building, int chunk) { if (building < 0) return; if (!map.TryGetValue(building, out var l)) map[building] = l = new List<int>(2); if (!l.Contains(chunk)) l.Add(chunk); }
                        // ⭐ CE-4599 (V-16) — by WALL GROUP: a free-wall line's pieces and panels are found like a building's, so its breach redraws its chunks
                        for (int k = 0; k < Prisms.Length; k++)
                        {
                            foreach (int p in Prisms[k]) { var pr = world.Prisms[p]; Add(pr.Panel >= 0 ? WallGroups.Of(world, pr.Panel) : pr.Building, k); }
                            foreach (int w in Walkables[k]) Add(world.Walkables[w].Building, k);
                        }
                        for (int pi = 0; pi < world.Panels.Count; pi++) { var mid = (world.Panels[pi].A + world.Panels[pi].B) * 0.5f; if (Owns(mid)) Add(WallGroups.Of(world, pi), Of(mid, mid)); }
                        for (int bi = 0; bi < world.Buildings.Count; bi++)
                        {
                            var fp = world.Buildings[bi].Footprint;
                            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                            foreach (var q in fp) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
                            if (fp.Length > 0 && ChunkOf(min, max) is int at && at >= 0) Add(bi, at);
                        }
                        _byBuilding = map;
                    }
                    return _byBuilding.TryGetValue(b, out var r) ? r : (IReadOnlyList<int>)System.Array.Empty<int>();
                }
            }
            private readonly object _byBuildingLock = new();
            private Dictionary<int, List<int>>? _byBuilding;

            /// <summary>The chunk holding a box's centre (clamped: a piece outside the grid belongs to the nearest edge chunk).</summary>
            private int Of(Vector2 min, Vector2 max)
            {
                var c = (min + max) * 0.5f;
                int x = Math.Clamp((int)MathF.Floor((c.X - Layout.Origin.X) / Layout.ChunkSize), 0, Layout.Nx - 1);
                int y = Math.Clamp((int)MathF.Floor((c.Y - Layout.Origin.Y) / Layout.ChunkSize), 0, Layout.Ny - 1);
                return (y * Layout.Nx) + x;
            }
        }
    }
}
