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
        public static TerrainChunkLayout ChunkLayout(TerrainWorld world) => ChunkLayout(world, 0);

        /// <summary>
        /// ⭐⭐ <c>CE-5103</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §13.1) — how many CHUNK SETS the world is drawn in: ONE for a one-grid or flat terrain (exactly the grid
        /// above); a sparse terrain one per inset (its layout <see cref="GroundLayouts"/>, its own cell) and then one for the OUTER ground (at the outer's cell), whose chunks skip
        /// the cells under each inset's collar (<see cref="InsetCollars"/>).
        /// </summary>
        public static int ChunkSetCount(TerrainWorld world) => ChunkSets.For(world).Sets.Length;

        /// <summary>⭐ <c>CE-5103</c> — the chunk grid of set <paramref name="set"/>.</summary>
        public static TerrainChunkLayout ChunkLayout(TerrainWorld world, int set) => ChunkSets.For(world).Sets[set].Layout;

        /// <summary>⭐ <c>CE-5103</c> — the index of the OUTER's chunk set, −1 when the world has none (a one-grid terrain, or insets with no outer).</summary>
        public static int OuterChunkSet(TerrainWorld world) => ChunkSets.For(world).Outer;

        /// <summary>
        /// ⭐ <c>CE-5103</c> — each inset's COLLAR on the outer's lattice, in OUTER cell indices (cell (c, r) spans <c>origin + (c, r)·cell</c>): the apron's rule
        /// (<see cref="ApronLatticeOf(Vector2, Vector2, float, float)"/>, extent 0) round the inset's layout — its rectangle plus 20 m, out to the outer's lattice. The outer's
        /// chunks skip <c>[Ci0, Ci1) × [Cj0, Cj1)</c>; the inset's outside zips its fine edge to that rectangle. Empty without an outer.
        /// </summary>
        public static IReadOnlyList<ApronLattice> InsetCollars(TerrainWorld world) => ChunkSets.For(world).Collars;

        /// <summary>⭐ <c>CE-5103</c> — is outer cell (<paramref name="c"/>, <paramref name="r"/>) left out of the outer's chunks (under an inset's collar)?</summary>
        public static bool OuterChunkCellSkipped(TerrainWorld world, int c, int r) => ChunkSets.For(world) is { Outer: >= 0 } cs && cs.Sets[cs.Outer].Skipped(c, r);

        /// <summary>⭐ <c>CE-5103</c> — the chunk set that OWNS a point (a piece's box centre, a wood cell's centre): the first inset whose layout holds it, else the outer.</summary>
        public static int ChunkSetOf(TerrainWorld world, Vector2 p) => ChunkSets.For(world).OwnerOf(p);

        /// <summary>
        /// ⭐ CE-3423 — one chunk's GROUND at <paramref name="level"/>: level 0 = the soup's own cells (<c>AddGroundCell</c>, the same cut and forest tag); a coarser level
        /// samples the height at cell × 2^level and cuts only under water (L-3). Every chunk hangs a skirt down its interior edges (L-4), tagged as ground with
        /// <see cref="SkirtMaterial"/>, so two levels side by side leave no crack.
        /// </summary>
        public static void BuildChunkGround(TerrainWorld world, int cx, int cy, int level, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
            => BuildChunkGround(world, 0, cx, cy, level, v, t, g);

        /// <summary>
        /// ⭐ <c>CE-5103</c> — <see cref="BuildChunkGround(TerrainWorld, int, int, int, List{Vector3}, List{int}, List{TerrainTriangleTag})"/> of chunk set <paramref name="set"/>, on that
        /// set's ground grid. The OUTER's chunks leave out the cells under each inset's collar (a coarse block that meets one is laid as its level-0 cells); an INSET hangs its
        /// skirt on its outer edges too, where its coarse levels meet the fine collar.
        /// </summary>
        public static void BuildChunkGround(TerrainWorld world, int set, int cx, int cy, int level, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            var ch = ChunkSets.For(world).Sets[set];
            var ix = RegionIndex.For(world);
            var (gmin, gmax, cell, nx, ny) = ch.Ground;
            int per = ch.CellsPerChunk;
            int x0 = cx * per, y0 = cy * per, x1 = Math.Min(nx, x0 + per), y1 = Math.Min(ny, y0 + per);
            if (x0 >= x1 || y0 >= y1) return;
            level = Math.Clamp(level, 0, ch.Layout.Levels - 1);
            if (level == 0)
            {
                for (int iy = y0; iy < y1; iy++)
                    for (int jx = x0; jx < x1; jx++)
                        if (!ch.Skipped(jx, iy)) AddGroundCell(world, gmin, gmax, cell, jx, iy, ix.Bins, v, t, g);
            }
            else
            {
                int step = 1 << level;
                for (int iy = y0; iy < y1; iy += step)
                    for (int jx = x0; jx < x1; jx += step)
                    {
                        int sx = Math.Min(step, x1 - jx), sy = Math.Min(step, y1 - iy);
                        if (ch.BlockSkipped(jx, iy, sx, sy))
                        {
                            for (int r = iy; r < iy + sy; r++)
                                for (int c = jx; c < jx + sx; c++)
                                    if (!ch.Skipped(c, r)) AddGroundCell(world, gmin, gmax, cell, c, r, ix.Bins, v, t, g);
                        }
                        else AddCoarseCell(world, gmin, gmax, cell, jx, iy, sx, sy, ix.Bins, v, t, g);
                    }
            }
            AddSkirts(world, ch, gmin, gmax, cell, x0, y0, x1, y1, 1 << level, nx, ny, v, t, g);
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

        /// <summary>L-4 — a strip down each INTERIOR edge of the chunk (not the terrain's outer edge, where the apron meets it), sampled at the level's step.
        /// ⭐ CE-5103 — an inset's chunk hangs one on its outer edges too (the collar meets it there); the outer's hangs none beside a cell it leaves out.</summary>
        private static void AddSkirts(TerrainWorld world, Chunks ch, Vector2 min, Vector2 max, float cell, int x0, int y0, int x1, int y1, int step, int nx, int ny,
                                      List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            float depth = (2 * step * cell) + 1f;
            float X(int i) => MathF.Min(min.X + (i * cell), max.X);
            float Y(int i) => MathF.Min(min.Y + (i * cell), max.Y);
            bool all = ch.EdgeSkirts;
            if (x0 > 0 || all) for (int i = y0; i < y1; i += step) if (!ch.Skipped(x0, i)) Skirt(world, new Vector2(X(x0), Y(i)), new Vector2(X(x0), Y(Math.Min(i + step, y1))), depth, v, t, g);
            if (x1 < nx || all) for (int i = y0; i < y1; i += step) if (!ch.Skipped(x1 - 1, i)) Skirt(world, new Vector2(X(x1), Y(i)), new Vector2(X(x1), Y(Math.Min(i + step, y1))), depth, v, t, g);
            if (y0 > 0 || all) for (int i = x0; i < x1; i += step) if (!ch.Skipped(i, y0)) Skirt(world, new Vector2(X(i), Y(y0)), new Vector2(X(Math.Min(i + step, x1)), Y(y0)), depth, v, t, g);
            if (y1 < ny || all) for (int i = x0; i < x1; i += step) if (!ch.Skipped(i, y1 - 1)) Skirt(world, new Vector2(X(i), Y(y1)), new Vector2(X(Math.Min(i + step, x1)), Y(y1)), depth, v, t, g);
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
        public static void BuildChunkObjects(TerrainWorld world, int cx, int cy, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, out int waterTriangles)
            => BuildChunkObjects(world, cx, cy, null, v, t, g, out waterTriangles);

        /// <summary>
        /// ⭐ <c>CE-4392</c> (DESIGN_Map_3D_Mode §6aj X-1 / X-2) — the chunk's objects as <paramref name="damage"/> leaves them (null = none, the plain build): a collapsed building's
        /// pieces skipped and its rubble drawn as a HEAP (<see cref="AddHeap"/>) in the chunk of the mound's centre; a breached panel re-cut (<see cref="DamagedBuildings.RecutPanel"/>) in
        /// the chunk of the panel's midpoint. ⛔ The world is not changed.
        /// </summary>
        public static void BuildChunkObjects(TerrainWorld world, int cx, int cy, BuildingDamageTable? damage, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, out int waterTriangles)
            => BuildChunkObjects(world, 0, cx, cy, damage, v, t, g, out waterTriangles);

        /// <summary>⭐ <c>CE-5103</c> — the objects of a chunk of set <paramref name="set"/>: each piece is drawn by the ONE set that owns its centre (<see cref="ChunkSetOf"/>).</summary>
        public static void BuildChunkObjects(TerrainWorld world, int set, int cx, int cy, BuildingDamageTable? damage, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g, out int waterTriangles)
        {
            var ch = ChunkSets.For(world).Sets[set];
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
            // ⭐ CE-6646 — the water IN this chunk: each polygon filed here clipped to the chunk's rectangle (a sea polygon spans many chunks; filed whole under its
            // centre's chunk it vanished whenever that one chunk was culled), and the outer sea (no polygon, CE-5098) per block, on the outer's set
            var (rmin, rmax) = ch.ClipRect(cx, cy);
            var scratch = new List<Vector2>(8);
            foreach (int s in ch.Water[k]) AppendWaterClipped(world, world.Surfaces[s], rmin, rmax, v, t, scratch);
            if (ch.HasHoles) AppendOuterSea(world, ch, cx, cy, v, t);
            waterTriangles = (t.Count - before) / 3;
        }

        /// <summary>
        /// ⭐ <c>CE-6646</c> (DESIGN_Sparse_Terrain_Build §13 "water") — <see cref="AppendWater"/>'s triangles clipped to [<paramref name="min"/>, <paramref name="max"/>]
        /// (Sutherland–Hodgman per triangle, fanned), at the same ONE level and wound up. A chunk on the grid's border has its outward side at infinity, so water beyond
        /// the grid is still drawn, once.
        /// </summary>
        public static void AppendWaterClipped(TerrainWorld world, TerrainSurface s, Vector2 min, Vector2 max, List<Vector3> v, List<int> idx, List<Vector2> scratch)
        {
            if (s.Type != TerrainSurfaceType.Water || s.Polygon.Length < 3) return;
            if (s.Max.X <= min.X || s.Min.X >= max.X || s.Max.Y <= min.Y || s.Min.Y >= max.Y) return;
            if (s.Min.X >= min.X && s.Max.X <= max.X && s.Min.Y >= min.Y && s.Max.Y <= max.Y) { AppendWater(world, s, v, idx); return; }   // wholly inside: as before
            float level = TerrainWater.LevelOf(world, s);
            var poly = s.Polygon; var tris = s.Triangles;
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                Vector2 a = poly[tris[i]], b = poly[tris[i + 1]], c = poly[tris[i + 2]];
                if (MathF.Max(a.X, MathF.Max(b.X, c.X)) <= min.X || MathF.Min(a.X, MathF.Min(b.X, c.X)) >= max.X
                    || MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) <= min.Y || MathF.Min(a.Y, MathF.Min(b.Y, c.Y)) >= max.Y) continue;
                scratch.Clear(); scratch.Add(a); scratch.Add(b); scratch.Add(c);
                ClipAxis(scratch, 0, min.X, true); ClipAxis(scratch, 0, max.X, false);
                ClipAxis(scratch, 1, min.Y, true); ClipAxis(scratch, 1, max.Y, false);
                if (scratch.Count < 3) continue;
                int b0 = v.Count;
                for (int q = 0; q < scratch.Count; q++) v.Add(new Vector3(scratch[q], level));
                for (int q = 1; q + 1 < scratch.Count; q++)
                {
                    int i0 = b0, i1 = b0 + q, i2 = b0 + q + 1;
                    float z = ((v[i1].X - v[i0].X) * (v[i2].Y - v[i0].Y)) - ((v[i2].X - v[i0].X) * (v[i1].Y - v[i0].Y));
                    if (MathF.Abs(z) < 1e-6f) continue;
                    idx.Add(i0); idx.Add(z > 0f ? i1 : i2); idx.Add(z > 0f ? i2 : i1);
                }
            }
        }

        /// <summary>One Sutherland–Hodgman pass: keeps the side of the line <c>p[axis] = at</c> that is ≥ (<paramref name="keepAbove"/>) or ≤ it. In place.</summary>
        private static void ClipAxis(List<Vector2> pts, int axis, float at, bool keepAbove)
        {
            if (float.IsInfinity(at) || pts.Count == 0) return;
            int n = pts.Count;
            Span<Vector2> src = stackalloc Vector2[n];
            for (int i = 0; i < n; i++) src[i] = pts[i];
            pts.Clear();
            for (int i = 0; i < n; i++)
            {
                Vector2 p = src[i], q = src[(i + 1) % n];
                float dp = (axis == 0 ? p.X : p.Y) - at, dq = (axis == 0 ? q.X : q.Y) - at;
                if (!keepAbove) { dp = -dp; dq = -dq; }
                if (dp >= 0f) pts.Add(p);
                if ((dp >= 0f) != (dq >= 0f)) pts.Add(p + ((q - p) * (dp / (dp - dq))));
            }
        }

        /// <summary>⭐ CE-5103 / CE-6646 — the outer SEA (water with no polygon, CE-5098): flat water at its level over each 8 × 8-cell block of the outer chunk it reaches
        /// (the soup already cuts the ground under it). Ported from zones' first build at the CE-5103 unification.</summary>
        private static void AppendOuterSea(TerrainWorld world, Chunks ch, int cx, int cy, List<Vector3> v, List<int> t)
        {
            var water = TerrainWater.Of(world);
            const int Block = 8;
            var (gmin, gmax, cell, nx, ny) = ch.Ground;
            int x0 = cx * ch.CellsPerChunk, y0 = cy * ch.CellsPerChunk, x1 = Math.Min(nx, x0 + ch.CellsPerChunk), y1 = Math.Min(ny, y0 + ch.CellsPerChunk);
            for (int y = y0; y < y1; y += Block)
                for (int x = x0; x < x1; x += Block)
                {
                    var min = gmin + (new Vector2(x, y) * cell);
                    var max = Vector2.Min(gmax, Vector2.Min(gmin + (new Vector2(x1, y1) * cell), min + new Vector2(Block * cell)));
                    if (!water.SeaOverlaps(min, max, out float level)) continue;
                    int b = v.Count;
                    v.Add(new Vector3(min.X, min.Y, level)); v.Add(new Vector3(max.X, min.Y, level)); v.Add(new Vector3(max.X, max.Y, level)); v.Add(new Vector3(min.X, max.Y, level));
                    t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                }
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
        public static IReadOnlyList<int> ChunksOfBuilding(TerrainWorld world, int building) => ChunksOfBuilding(world, 0, building);

        /// <summary>⭐ <c>CE-5103</c> — the chunks of set <paramref name="set"/> that show building <paramref name="building"/> (a building on a set's edge shows in both sets).</summary>
        public static IReadOnlyList<int> ChunksOfBuilding(TerrainWorld world, int set, int building) => ChunkSets.For(world).Sets[set].OfBuilding(world, building);

        /// <summary>
        /// ⭐⭐ <c>CE-5103</c> — what set <paramref name="set"/> draws OUTSIDE its chunk grid: a one-grid terrain the apron (<see cref="BuildApron"/>, unchanged); an INSET the collar
        /// zipping its fine edge to the outer's lattice (<see cref="InsetCollars"/>) — no crack, no overlap with the outer's chunks; ⭐ CE-5507 (R-5081) the OUTER nothing: it is
        /// the end of the world (⛔ before: a 4 km apron round the outer grid).
        /// An inset of a world with no outer has nothing outside it.
        /// </summary>
        public static void BuildChunkOutside(TerrainWorld world, int set, out Vector3[] verts, out int[] indices)
        {
            var cs = ChunkSets.For(world);
            if (cs.Sets.Length == 1) { BuildApron(world, out verts, out indices); return; }
            var ch = cs.Sets[set];
            if (set == cs.Outer) { verts = Array.Empty<Vector3>(); indices = Array.Empty<int>(); return; }
            if (world.Outer is not { } outer) { verts = Array.Empty<Vector3>(); indices = Array.Empty<int>(); return; }
            ApronAround(world, ch.Ground, 0f, outer.Grid.CellSize, outer.Grid.Origin, collarOnly: true, out verts, out indices);
            // ⭐ CE-5103 (from zones' build) — a skirt down the collar's lattice line: the outer's COARSER levels beside it (up to 8 cells) have fewer vertices on that
            // line than the collar's zip, so without one a hairline of sky shows along it from afar
            var col = cs.Collars[set]; var o = outer.Grid.Origin; float c = outer.Grid.CellSize;
            var v = new List<Vector3>(verts); var t = new List<int>(indices); var g = new List<TerrainTriangleTag>();
            float depth = (16f * c) + 1f;
            Vector2 L(int i, int j) => o + new Vector2(i * c, j * c);
            for (int i = col.Ci0; i < col.Ci1; i++) { Skirt(world, L(i, col.Cj0), L(i + 1, col.Cj0), depth, v, t, g); Skirt(world, L(i, col.Cj1), L(i + 1, col.Cj1), depth, v, t, g); }
            for (int j = col.Cj0; j < col.Cj1; j++) { Skirt(world, L(col.Ci0, j), L(col.Ci0, j + 1), depth, v, t, g); Skirt(world, L(col.Ci1, j), L(col.Ci1, j + 1), depth, v, t, g); }
            verts = v.ToArray(); indices = t.ToArray();
        }

        /// <summary>
        /// ⭐ CE-5103 (§13.1) — a world's CHUNK SETS (one for a one-grid terrain; a sparse one: each inset, then the outer) and which set owns which piece, built once per world.
        /// ⭐ A one-grid terrain's single set is exactly CE-3423's grid: the same layout, the same pieces in the same order.
        /// </summary>
        private sealed class ChunkSets
        {
            /// <summary>⭐ CE-5103 — the outer set's chunk edge in cells.</summary>
            private const int OuterCellsPerChunk = 64;

            private static readonly ConditionalWeakTable<TerrainWorld, ChunkSets> Memo = new();
            public static ChunkSets For(TerrainWorld world) => Memo.GetValue(world, w => new ChunkSets(w));

            public readonly Chunks[] Sets;
            public readonly int Outer = -1;
            public readonly ApronLattice[] Collars = Array.Empty<ApronLattice>();
            private readonly (Vector2 Min, Vector2 Max)[] _insets = Array.Empty<(Vector2, Vector2)>();

            private ChunkSets(TerrainWorld world)
            {
                var layouts = RegionIndex.For(world).Layouts;
                var (_, _) = SoupExtent(world, out float zLo, out float zHi, out bool any);
                if (!any) { zLo = 0f; zHi = 0f; }
                var insets = world.Insets;
                if (insets.Count == 0 || insets[0].Whole) Sets = new[] { new Chunks(this, 0, layouts[0], edgeSkirts: false, holes: null, zLo, zHi) };
                else
                {
                    var outer = world.Outer;
                    if (outer != null) { zLo = MathF.Min(zLo, outer.Grid.MinZ); zHi = MathF.Max(zHi, outer.Grid.MaxZ); }
                    int n = layouts.Count;
                    Sets = new Chunks[n + (outer != null ? 1 : 0)];
                    _insets = new (Vector2, Vector2)[n];
                    for (int i = 0; i < n; i++) { Sets[i] = new Chunks(this, i, layouts[i], edgeSkirts: true, holes: null, zLo, zHi); _insets[i] = (layouts[i].Min, layouts[i].Max); }
                    if (outer != null)
                    {
                        var gr = outer.Grid; var o = gr.Origin; float c = gr.CellSize;
                        Collars = new ApronLattice[n];
                        for (int i = 0; i < n; i++) Collars[i] = ApronLatticeOf(layouts[i].Min - o, layouts[i].Max - o, 0f, c);
                        Outer = n;
                        // ⭐ CE-5103 (zones' measured point, ported at the unification) — the outer's chunks are 64 cells (1.28 km at 20 m) with levels up to 8 cells:
                        // at round(256 / cell) a 40 km outer is ~24 000 chunks (~3 meshes each, every one walked by the draw), a 20 km one at 50 m 6 400
                        Sets[n] = new Chunks(this, n, (o, gr.Max, c, gr.Cols - 1, gr.Rows - 1), edgeSkirts: false, holes: Collars, zLo, zHi, OuterCellsPerChunk, float.MaxValue);
                    }
                }
                for (int k = 0; k < world.Prisms.Count; k++)
                    if (IsDrawn(world.Prisms[k])) File(world.Prisms[k].Min, world.Prisms[k].Max, k, 0);   // ⭐ CE-4656 — never a self-drawn entity's box
                for (int k = 0; k < world.Walkables.Count; k++) File(world.Walkables[k].Min, world.Walkables[k].Max, k, 1);
                for (int k = 0; k < world.Surfaces.Count; k++)
                    if (world.Surfaces[k].Type == TerrainSurfaceType.Water) File(world.Surfaces[k].Min, world.Surfaces[k].Max, k, 2);
            }

            private void File(Vector2 min, Vector2 max, int k, int list)
            {
                var s = Sets[OwnerOf((min + max) * 0.5f)];
                if (list == 2) { s.FileWater(min, max, k); return; }
                int chunk = s.Of(min, max);
                (list == 0 ? s.Prisms : s.Walkables)[chunk].Add(k);
            }

            /// <summary>The set owning point <paramref name="p"/>: the first inset whose layout holds it (min inclusive, max exclusive), else the outer, else the nearest inset.</summary>
            public int OwnerOf(Vector2 p)
            {
                if (Sets.Length == 1) return 0;
                var ins = _insets;
                for (int i = 0; i < ins.Length; i++)
                    if (p.X >= ins[i].Min.X && p.X < ins[i].Max.X && p.Y >= ins[i].Min.Y && p.Y < ins[i].Max.Y) return i;
                if (Outer >= 0) return Outer;
                int best = 0; float bd = float.MaxValue;
                for (int i = 0; i < ins.Length; i++)
                {
                    var q = Vector2.Clamp(p, ins[i].Min, ins[i].Max);
                    float d = Vector2.DistanceSquared(p, q);
                    if (d < bd) { bd = d; best = i; }
                }
                return best;
            }
        }

        /// <summary>⭐ CE-3423 — ONE chunk grid (⭐ CE-5103: of one chunk set) and which pieces belong to which chunk (their box centre).</summary>
        private sealed class Chunks
        {
            public static Chunks For(TerrainWorld world) => ChunkSets.For(world).Sets[0];

            private readonly ChunkSets _sets;
            public readonly int Set;
            public readonly TerrainChunkLayout Layout;
            public readonly int CellsPerChunk;
            /// <summary>⭐ CE-5103 — this set's ground grid (the soup's for a one-grid terrain; an inset's ⊕ ring; the outer grid's cells).</summary>
            public readonly (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) Ground;
            /// <summary>⭐ CE-5103 — an inset's chunks hang skirts on its outer edges too.</summary>
            public readonly bool EdgeSkirts;
            private readonly ApronLattice[]? _holes;
            public readonly List<int>[] Prisms, Walkables, Water;

            public Chunks(ChunkSets sets, int set, (Vector2 Min, Vector2 Max, float Cell, int Nx, int Ny) ground, bool edgeSkirts, ApronLattice[]? holes, float zLo, float zHi,
                          int cellsPerChunk = 0, float maxLevelCell = MaxLevelCell)
            {
                _sets = sets; Set = set; Ground = ground; EdgeSkirts = edgeSkirts; _holes = holes;
                var (gmin, _, cell, nx, ny) = ground;
                CellsPerChunk = cellsPerChunk > 0 ? cellsPerChunk : Math.Max(1, (int)MathF.Round(TargetChunkSize / cell));
                int cnx = (nx + CellsPerChunk - 1) / CellsPerChunk, cny = (ny + CellsPerChunk - 1) / CellsPerChunk;
                int levels = 1;
                while (levels < 4 && cell * (1 << levels) <= maxLevelCell + 1e-3f && (1 << levels) <= CellsPerChunk) levels++;
                Layout = new TerrainChunkLayout(gmin, CellsPerChunk * cell, cell, cnx, cny, levels, zLo, zHi);
                int n = cnx * cny;
                Prisms = New(n); Walkables = New(n); Water = New(n);
            }

            private static List<int>[] New(int n) { var a = new List<int>[n]; for (int i = 0; i < n; i++) a[i] = new List<int>(); return a; }

            /// <summary>⭐ CE-5103 — ground cell (<paramref name="c"/>, <paramref name="r"/>) of this set is left out (the outer's, under an inset's collar). 0 B.</summary>
            public bool Skipped(int c, int r)
            {
                var h = _holes;
                if (h == null) return false;
                for (int i = 0; i < h.Length; i++) if (c >= h[i].Ci0 && c < h[i].Ci1 && r >= h[i].Cj0 && r < h[i].Cj1) return true;
                return false;
            }

            /// <summary>⭐ CE-5103 — a block of cells meets a left-out cell.</summary>
            public bool BlockSkipped(int c, int r, int sx, int sy)
            {
                var h = _holes;
                if (h == null) return false;
                for (int i = 0; i < h.Length; i++) if (c < h[i].Ci1 && c + sx > h[i].Ci0 && r < h[i].Cj1 && r + sy > h[i].Cj0) return true;
                return false;
            }

            /// <summary>⭐ CE-5103 — this set owns point <paramref name="p"/> (always, for a one-set world).</summary>
            public bool Owns(Vector2 p) => _sets.OwnerOf(p) == Set;

            /// <summary>The chunk holding a box's centre (the damage drawing's owner rule, CE-4392) — ⭐ CE-5103: −1 when another set owns the centre.</summary>
            public int ChunkOf(Vector2 min, Vector2 max) => Owns((min + max) * 0.5f) ? Of(min, max) : -1;

            /// <summary>⭐ CE-4392 X-3 — the chunks holding a piece of building <paramref name="b"/> (its prisms, walkables, its panels' midpoints, its rubble's centre), built once per world.</summary>
            public IReadOnlyList<int> OfBuilding(TerrainWorld world, int b)
            {
                lock (_byBuildingLock)
                {
                    if (_byBuilding == null)
                    {
                        var map = new Dictionary<int, List<int>>();
                        void Add(int building, int chunk) { if (building < 0 || chunk < 0) return; if (!map.TryGetValue(building, out var l)) map[building] = l = new List<int>(2); if (!l.Contains(chunk)) l.Add(chunk); }
                        // ⭐ CE-4599 (V-16) — by WALL GROUP: a free-wall line's pieces and panels are found like a building's, so its breach redraws its chunks
                        for (int k = 0; k < Prisms.Length; k++)
                        {
                            foreach (int p in Prisms[k]) { var pr = world.Prisms[p]; Add(pr.Panel >= 0 ? WallGroups.Of(world, pr.Panel) : pr.Building, k); }
                            foreach (int w in Walkables[k]) Add(world.Walkables[w].Building, k);
                        }
                        for (int pi = 0; pi < world.Panels.Count; pi++) { var mid = (world.Panels[pi].A + world.Panels[pi].B) * 0.5f; Add(WallGroups.Of(world, pi), ChunkOf(mid, mid)); }
                        for (int bi = 0; bi < world.Buildings.Count; bi++)
                        {
                            var fp = world.Buildings[bi].Footprint;
                            var min = new Vector2(float.MaxValue); var max = new Vector2(float.MinValue);
                            foreach (var q in fp) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
                            if (fp.Length > 0) Add(bi, ChunkOf(min, max));
                        }
                        _byBuilding = map;
                    }
                    return _byBuilding.TryGetValue(b, out var r) ? r : (IReadOnlyList<int>)System.Array.Empty<int>();
                }
            }
            private readonly object _byBuildingLock = new();
            private Dictionary<int, List<int>>? _byBuilding;

            /// <summary>Whether this set leaves cells out (the outer's, under the insets' collars) — the set that also draws the outer sea.</summary>
            public bool HasHoles => _holes != null;

            /// <summary>⭐ <c>CE-6646</c> — a water surface is filed in EVERY chunk its box meets (each draws its own clipped piece, <see cref="AppendWaterClipped"/>).</summary>
            public void FileWater(Vector2 min, Vector2 max, int k)
            {
                var o = Layout.Origin; float size = Layout.ChunkSize;
                int x0 = Math.Clamp((int)MathF.Floor((min.X - o.X) / size), 0, Layout.Nx - 1), x1 = Math.Clamp((int)MathF.Floor((max.X - o.X) / size), 0, Layout.Nx - 1);
                int y0 = Math.Clamp((int)MathF.Floor((min.Y - o.Y) / size), 0, Layout.Ny - 1), y1 = Math.Clamp((int)MathF.Floor((max.Y - o.Y) / size), 0, Layout.Ny - 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) Water[(y * Layout.Nx) + x].Add(k);
            }

            /// <summary>⭐ CE-6646 — the rectangle a chunk clips its water to: the chunk's own, its sides on the grid's border pushed to infinity.</summary>
            public (Vector2 Min, Vector2 Max) ClipRect(int cx, int cy)
            {
                var min = Layout.ChunkMin(cx, cy); var max = Layout.ChunkMax(cx, cy);
                if (cx == 0) min.X = float.NegativeInfinity;
                if (cy == 0) min.Y = float.NegativeInfinity;
                if (cx == Layout.Nx - 1) max.X = float.PositiveInfinity;
                if (cy == Layout.Ny - 1) max.Y = float.PositiveInfinity;
                return (min, max);
            }

            /// <summary>The chunk holding a box's centre (clamped: a piece outside the grid belongs to the nearest edge chunk).</summary>
            public int Of(Vector2 min, Vector2 max)
            {
                var c = (min + max) * 0.5f;
                int x = Math.Clamp((int)MathF.Floor((c.X - Layout.Origin.X) / Layout.ChunkSize), 0, Layout.Nx - 1);
                int y = Math.Clamp((int)MathF.Floor((c.Y - Layout.Origin.Y) / Layout.ChunkSize), 0, Layout.Ny - 1);
                return (y * Layout.Nx) + x;
            }
        }
    }
}
