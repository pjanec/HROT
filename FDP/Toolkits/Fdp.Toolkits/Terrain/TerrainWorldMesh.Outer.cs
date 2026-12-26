using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    public static partial class TerrainWorldMesh
    {
        /// <summary>
        /// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ②, DESIGN_Sparse_Terrain_Build §16 "The soup") — the OUTER soup's triangles over [<paramref name="min"/>, <paramref name="max"/>]:
        /// the outer posts at their own cell (the ring already baked into them), two triangles per cell, in the grid's one fixed order (row by row) — a tile's
        /// content never depends on how it is asked for. A cell is CUT (no triangles):
        /// <list type="bullet">
        /// <item>under an inset's INTERIOR (the cell lies wholly inside the inset's rectangle) — the route cannot run "outer alone" over a village; a cell across an inset's
        /// edge stays, so the ring lies on both meshes (the portals);</item>
        /// <item>where ANY water polygon OVERLAPS it (<see cref="TerrainWater.Overlaps"/>) — ⛔ not only where its centre is wet: a 15 m brook would leak through 20 m posts.</item>
        /// </list>
        /// ⏳ The STEEP cut (B4 ⑤'s <c>steepest</c> byte) and the outer decks (D8) as slabs are not here yet. A superset, as <see cref="BuildRegion"/>: the caller keeps what
        /// its own test admits.
        /// </summary>
        public static void BuildOuterRegion(TerrainWorld world, Vector2 min, Vector2 max, List<Vector3> v, List<int> t)
        {
            if (world.Outer is not { } outer) return;
            var g = outer.Grid; var cuts = OuterCuts.For(world);
            float cell = g.CellSize; var o = g.Origin;
            int c0 = Math.Max(0, (int)MathF.Floor((min.X - o.X) / cell) - 1), c1 = Math.Min(g.Cols - 2, (int)MathF.Floor((max.X - o.X) / cell) + 1);
            int r0 = Math.Max(0, (int)MathF.Floor((min.Y - o.Y) / cell) - 1), r1 = Math.Min(g.Rows - 2, (int)MathF.Floor((max.Y - o.Y) / cell) + 1);
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    if (cuts.Cut[r * (g.Cols - 1) + c]) continue;
                    float x0 = o.X + c * cell, y0 = o.Y + r * cell, x1 = x0 + cell, y1 = y0 + cell;
                    int b = v.Count;
                    v.Add(new Vector3(x0, y0, g[c, r])); v.Add(new Vector3(x1, y0, g[c + 1, r]));
                    v.Add(new Vector3(x1, y1, g[c + 1, r + 1])); v.Add(new Vector3(x0, y1, g[c, r + 1]));
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                    t.Add(b); t.Add(b + 2); t.Add(b + 3);
                }
        }

        /// <summary>⭐ CE-5096 — the outer soup's extent and height range (no outer: <paramref name="any"/> false).</summary>
        public static (Vector2 Min, Vector2 Max) OuterExtent(TerrainWorld world, out float zLo, out float zHi, out bool any)
        {
            zLo = zHi = 0f; any = false;
            if (world.Outer is not { } outer) return (Vector2.Zero, Vector2.Zero);
            zLo = outer.Grid.MinZ; zHi = outer.Grid.MaxZ; any = true;
            return (outer.Min, outer.Max);
        }

        /// <summary>⭐ CE-5096 — is outer cell (<paramref name="c"/>, <paramref name="r"/>) cut (an inset's interior, or water)? For rails and the crossing links.</summary>
        public static bool OuterCellCut(TerrainWorld world, int c, int r)
        {
            var g = world.Outer?.Grid ?? throw new InvalidOperationException($"Terrain '{world.Name}' has no outer ground.");
            return OuterCuts.For(world).Cut[r * (g.Cols - 1) + c];
        }

        /// <summary>⭐ CE-5120 — every outer cell's cut bit, row by row (built on first ask): saved beside a navmesh stamp and primed by <see cref="PrimeOuterCuts"/>.</summary>
        public static bool[] OuterCutMask(TerrainWorld world) => OuterCuts.For(world).Cut;

        /// <summary>⭐ CE-5120 — the mask a stamped load read: nothing computes it again (📐 40 km land at 20 m, 4 M cells: ~15 s).</summary>
        public static void PrimeOuterCuts(TerrainWorld world, bool[] cut) => OuterCuts.Prime(world, cut);

        /// <summary>The outer cells' cut mask, built once per world (a ConditionalWeakTable, as every per-world soup index).</summary>
        private sealed class OuterCuts
        {
            private static readonly ConditionalWeakTable<TerrainWorld, OuterCuts> Memo = new();
            public static OuterCuts For(TerrainWorld world) => Memo.GetValue(world, w => new OuterCuts(w));
            public readonly bool[] Cut;

            public static void Prime(TerrainWorld world, bool[] cut) => Memo.AddOrUpdate(world, new OuterCuts(cut));
            private OuterCuts(bool[] cut) => Cut = cut;

            private OuterCuts(TerrainWorld world)
            {
                var g = world.Outer!.Grid; float cell = g.CellSize; var o = g.Origin;
                int cols = g.Cols - 1, rows = g.Rows - 1;
                Cut = new bool[cols * rows];
                var water = TerrainWater.Of(world);
                var insets = world.Insets;
                var steep = world.Outer.Steep;
                // ⭐ CE-5120 — by rows in parallel: a pure function of the world, and on a 40 km sea 640 k cells against the water took ~25 s on one core, silent
                //   to the load (a stamped load reaches it first, for the outer crossings)
                int done = 0;
                var cuts = Cut;
                System.Threading.Tasks.Parallel.For(0, rows, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, r =>
                {
                    for (int c = 0; c < cols; c++)
                    {
                        var mn = new Vector2(o.X + c * cell, o.Y + r * cell); var mx = mn + new Vector2(cell);
                        bool cut = false;
                        for (int i = 0; i < insets.Count && !cut; i++)
                        {
                            var s = insets[i];
                            if (!s.Whole && mn.X >= s.Min.X && mx.X <= s.Max.X && mn.Y >= s.Min.Y && mx.Y <= s.Max.Y) cut = true;
                        }
                        if (!cut && water.Any && water.Overlaps(mn, mx)) cut = true;
                        if (!cut && steep != null && steep[c, r] > TerrainSteepGrid.InfantryCutDegrees) cut = true;   // ⭐ CE-5095 — a cliff the posts hide
                        cuts[r * cols + c] = cut;
                        if ((c & 255) == 255) Fdp.Core.LoadProgress.Report();   // ⭐ CE-5135 — inside a row too: a row against much water on busy cores is not instant
                    }
                    Fdp.Core.LoadProgress.ReportDetail("outer cells", System.Threading.Interlocked.Increment(ref done), rows);   // ⭐ CE-2417 — one per row of the outer
                });
            }
        }
    }
}
