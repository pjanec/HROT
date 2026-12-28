using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.World;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-5103</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §13.1) — a sparse terrain's 3-D CHUNK SETS: one per inset (its own 1 m grid) and one for the
    /// 20 m outer. The sets TILE the outer's rectangle with no overlap and no crack: each inset's level-0 ground covers its layout (inset ⊕ ring), its collar (its outside)
    /// the band out to the outer's lattice, the outer's chunks everything else — the outer's skipped cells are exactly the inset rectangles ⊕ collar, and the collar meets
    /// the outer's and the inset's vertices exactly. Every object is drawn by exactly one set. A one-grid terrain is ONE set, the geometry itself.
    /// 🔴 Red-proof (compiles): the outer skipping one lattice cell too wide (<c>Collars[i]</c> with <c>Ci0 − 1</c>) ⇒ the skip and the area rows red.
    /// </summary>
    public class SparseTerrainChunkSetsTests
    {
        private static float H(float x, float y) => 50f + (0.01f * x) + (5f * MathF.Sin(y / 50f));

        private static TerrainHeightGrid Grid(Vector2 origin, float cell, int cols, int rows)
        {
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[(r * cols) + c] = H(origin.X + (c * cell), origin.Y + (r * cell));
            return new TerrainHeightGrid(origin, cell, cols, rows, z);
        }

        private static TerrainPrism Box(float x, float y, float s) => new()
        {
            Footprint = new[] { new Vector2(x, y), new Vector2(x + s, y), new Vector2(x + s, y + s), new Vector2(x, y + s) },
            BaseZ = H(x, y), TopZ = H(x, y) + 6f, Triangles = new[] { 0, 1, 2, 0, 2, 3 }, Min = new Vector2(x, y), Max = new Vector2(x + s, y + s),
        };

        /// <summary>Two 200 m insets at 1 m (A at x −300..−100, B at x 200..400) in a 2 km outer at 20 m.</summary>
        private static TerrainWorld Sparse(IReadOnlyList<TerrainPrism>? prisms = null)
        {
            var w = new TerrainWorld
            {
                Name = "sparse-sets", BoundsMin = new Vector2(-1000f), BoundsMax = new Vector2(1000f),
                Prisms = prisms ?? Array.Empty<TerrainPrism>(),
                Insets = new[]
                {
                    new TerrainInset { Name = "a", Min = new Vector2(-300f, -100f), Max = new Vector2(-100f, 100f), Height = Grid(new Vector2(-320f, -120f), 1f, 241, 241) },
                    new TerrainInset { Name = "b", Min = new Vector2(200f, 0f), Max = new Vector2(400f, 200f), Height = Grid(new Vector2(180f, -20f), 1f, 241, 241) },
                },
            };
            w.AttachOuter(new OuterGround(Grid(new Vector2(-1000f), 20f, 101, 101)));
            return w;
        }

        private static string K(Vector3 p) => string.Create(CultureInfo.InvariantCulture, $"{p.X:F3},{p.Y:F3},{p.Z:F3}");

        private static float Area(Vector3 a, Vector3 b, Vector3 c) => MathF.Abs(((b.X - a.X) * (c.Y - a.Y)) - ((c.X - a.X) * (b.Y - a.Y))) * 0.5f;

        private static bool In(Vector2 p, Vector2 min, Vector2 max, float eps = 1e-3f) => p.X >= min.X - eps && p.X <= max.X + eps && p.Y >= min.Y - eps && p.Y <= max.Y + eps;

        [Fact]
        public void CE5103_ASparseTerrain_IsASetPerInsetAndTheOuter_TheyTileTheOuterWithNoOverlapAndNoCrack()
        {
            var w = Sparse();
            ITerrainChunkedGeometry q = new TerrainWorldQuery(w);
            Assert.Equal(3, q.ChunkSetCount);
            Assert.Equal(2, TerrainWorldMesh.OuterChunkSet(w));
            Assert.Same(q, q.ChunkSet(0));
            Assert.Same(q.ChunkSet(1), q.ChunkSet(1));   // made once per query

            var outer = w.Outer!.Grid; var o = outer.Origin; float oc = outer.CellSize;
            var outerLayout = q.ChunkSet(2).Chunks;
            Assert.Equal(20f, outerLayout.Cell);
            Assert.Equal(1280f, outerLayout.ChunkSize);   // 64 cells of 20 m (CE-5103: zones' outer chunk, ported at the unification)
            Assert.Equal(4, outerLayout.Levels);            // 20 · 40 · 80 · 160 m

            // the insets' layouts: inset ⊕ ring (one outer cell), on the inset's own 1 m grid
            var rects = new (Vector2 Min, Vector2 Max)[2];
            for (int i = 0; i < 2; i++)
            {
                var l = q.ChunkSet(i).Chunks;
                Assert.Equal(1f, l.Cell);
                Assert.Equal(256f, l.ChunkSize);
                var s = w.Insets[i];
                rects[i] = (s.Min - new Vector2(oc), s.Max + new Vector2(oc));
                Assert.Equal(rects[i].Min, l.Origin);
            }

            // ① the outer's skipped cells = each inset's rectangle ⊕ collar: the layout + 20 m, out to the outer's 20 m lattice (computed here from first principles)
            var holes = rects.Select(r => (C0: (int)MathF.Floor((r.Min.X - 20f - o.X) / oc), C1: (int)MathF.Ceiling((r.Max.X + 20f - o.X) / oc),
                                          R0: (int)MathF.Floor((r.Min.Y - 20f - o.Y) / oc), R1: (int)MathF.Ceiling((r.Max.Y + 20f - o.Y) / oc))).ToArray();
            int skipped = 0;
            for (int r = 0; r < outer.Rows - 1; r++)
                for (int c = 0; c < outer.Cols - 1; c++)
                {
                    bool want = holes.Any(h => c >= h.C0 && c < h.C1 && r >= h.R0 && r < h.R1);
                    Assert.True(want == TerrainWorldMesh.OuterChunkCellSkipped(w, c, r), $"outer cell ({c}, {r}): skipped {!want}, the collar rule says {want}");
                    if (want) skipped++;
                }
            Assert.Equal(holes.Sum(h => (h.C1 - h.C0) * (h.R1 - h.R0)), skipped);

            // ② each set's ground — and the insets' collars — stay in their own region; together they cover the outer's rectangle exactly once
            double area = 0;
            var outerVerts = new HashSet<string>();
            var insetVerts = new HashSet<string>[2] { new(), new() };
            for (int set = 0; set < 3; set++)
            {
                var g = q.ChunkSet(set); var l = g.Chunks;
                double setArea = 0;
                for (int cy = 0; cy < l.Ny; cy++)
                    for (int cx = 0; cx < l.Nx; cx++)
                    {
                        g.BuildChunk(cx, cy, 0, TerrainChunkPart.ChunkGround, out var v, out var idx, out _, out _);
                        for (int t = 0; t < idx.Length; t += 3)
                        {
                            Vector3 a = v[idx[t]], b = v[idx[t + 1]], c = v[idx[t + 2]];
                            var centre = new Vector2((a.X + b.X + c.X) / 3f, (a.Y + b.Y + c.Y) / 3f);
                            float ta = Area(a, b, c);
                            if (ta < 1e-6f) continue;   // a skirt (vertical)
                            if (set < 2) Assert.True(In(centre, rects[set].Min, rects[set].Max), $"inset {set}'s ground outside its layout at {centre}");
                            else for (int i = 0; i < 2; i++)
                                Assert.False(centre.X > o.X + (holes[i].C0 * oc) && centre.X < o.X + (holes[i].C1 * oc) && centre.Y > o.Y + (holes[i].R0 * oc) && centre.Y < o.Y + (holes[i].R1 * oc),
                                    $"the outer's ground overlaps inset {i}'s collar at {centre}");
                            setArea += ta;
                            foreach (var p in new[] { a, b, c }) (set == 2 ? outerVerts : insetVerts[set]).Add(K(p));
                        }
                    }
                area += setArea;
            }
            for (int i = 0; i < 2; i++)
            {
                q.ChunkSet(i).BuildOutside(out var v, out var idx, out _, out var mats);
                Assert.All(mats, m => Assert.Null(m));   // a collar is plain ground
                var hmin = o + new Vector2(holes[i].C0 * oc, holes[i].R0 * oc); var hmax = o + new Vector2(holes[i].C1 * oc, holes[i].R1 * oc);
                double collar = 0;
                var used = new List<Vector3>();
                for (int t = 0; t < idx.Length; t += 3)
                {
                    Vector3 a = v[idx[t]], b = v[idx[t + 1]], c = v[idx[t + 2]];
                    var centre = new Vector2((a.X + b.X + c.X) / 3f, (a.Y + b.Y + c.Y) / 3f);
                    float ta = Area(a, b, c);
                    if (ta < 1e-6f) continue;   // the skirt down the lattice line (vertical)
                    Assert.True(In(centre, hmin, hmax) && !In(centre, rects[i].Min, rects[i].Max, -1e-3f), $"collar {i}'s triangle outside the band at {centre}");
                    collar += ta;
                    used.Add(a); used.Add(b); used.Add(c);
                }
                Assert.Equal((double)(hmax.X - hmin.X) * (hmax.Y - hmin.Y) - ((double)(rects[i].Max.X - rects[i].Min.X) * (rects[i].Max.Y - rects[i].Min.Y)), collar, 1);
                area += collar;
                // ③ no crack: every collar vertex on its lattice rectangle IS an outer chunk vertex; every one on the layout's edge IS an inset vertex
                foreach (var p in used)
                {
                    bool onLattice = MathF.Abs(p.X - hmin.X) < 1e-3f || MathF.Abs(p.X - hmax.X) < 1e-3f || MathF.Abs(p.Y - hmin.Y) < 1e-3f || MathF.Abs(p.Y - hmax.Y) < 1e-3f;
                    Assert.True(onLattice ? outerVerts.Contains(K(p)) : insetVerts[i].Contains(K(p)), $"collar {i}'s vertex {p} meets no {(onLattice ? "outer" : "inset")} vertex — a crack");
                }
            }
            var span = outer.Max - outer.Origin;
            Assert.Equal((double)span.X * span.Y, area, 0);

            // ⭐ CE-5507 (R-5081) — and the OUTER draws nothing outside its grid: it is the end of the world (⛔ was a 4 km apron round it).
            //   🔴 Red-proof: the apron back round the outer ⇒ triangles here
            q.ChunkSet(2).BuildOutside(out var ov, out var oidx, out _, out _);
            Assert.Empty(oidx);
            Assert.Empty(ov);
        }

        /// <summary>⭐ CE-5103 — every object is drawn by exactly ONE set's chunk: the set that owns its box centre (the inset under it, else the outer).</summary>
        [Fact]
        public void CE5103_EveryObject_IsDrawnByExactlyOneSet_TheOneUnderItsCentre()
        {
            var boxes = new[] { Box(-200f, 0f, 8f), Box(0f, 500f, 8f), Box(300f, 100f, 8f), Box(-318f, -50f, 6f) };   // inset a · the outer · inset b · a's ring
            var w = Sparse(boxes);
            ITerrainChunkedGeometry q = new TerrainWorldQuery(w);
            for (int b = 0; b < boxes.Length; b++)
            {
                var sets = new List<int>();
                for (int set = 0; set < q.ChunkSetCount; set++)
                {
                    var g = q.ChunkSet(set); var l = g.Chunks; int hits = 0;
                    for (int cy = 0; cy < l.Ny; cy++)
                        for (int cx = 0; cx < l.Nx; cx++)
                        {
                            g.BuildChunk(cx, cy, 0, TerrainChunkPart.ChunkObjects, out var v, out var idx, out _, out _);
                            for (int t = 0; t < idx.Length; t += 3)
                            {
                                var c = (v[idx[t]] + v[idx[t + 1]] + v[idx[t + 2]]) / 3f;
                                if (In(new Vector2(c.X, c.Y), boxes[b].Min, boxes[b].Max)) hits++;
                            }
                        }
                    if (hits > 0) sets.Add(set);
                }
                Assert.Equal(new[] { TerrainWorldMesh.ChunkSetOf(w, (boxes[b].Min + boxes[b].Max) * 0.5f) }, sets);
            }
            Assert.Equal(new[] { 0, 2, 1, 0 }, boxes.Select(x => TerrainWorldMesh.ChunkSetOf(w, (x.Min + x.Max) * 0.5f)).ToArray());
        }

        /// <summary>⭐ CE-5103 — a one-grid terrain is ONE chunk set: the geometry itself, its grid the one it always had.</summary>
        [Fact]
        public void CE5103_AOneGridTerrain_IsOneSet_TheGeometryItself()
        {
            var w = new TerrainWorld { Name = "one", BoundsMin = new Vector2(-300f), BoundsMax = new Vector2(300f), Height = Grid(new Vector2(-300f), 2f, 301, 301) };
            ITerrainChunkedGeometry q = new TerrainWorldQuery(w);
            Assert.Equal(1, q.ChunkSetCount);
            Assert.Same(q, q.ChunkSet(0));
            Assert.Equal(-1, TerrainWorldMesh.OuterChunkSet(w));
            Assert.Empty(TerrainWorldMesh.InsetCollars(w));
            Assert.Equal(TerrainWorldMesh.ChunkLayout(w, 0), q.Chunks);
        }
    }
}
