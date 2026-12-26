using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    public static partial class TerrainWorldMesh
    {
        /// <summary>⭐ CE-4377 (DESIGN_Map_3D_Mode §6ai T-4) — the material tags of the drawn trees (presentation only: no prism, no sight or fire).</summary>
        public const string CrownMaterial = "tree-crown", CrownDarkMaterial = "tree-crown-dark", TrunkMaterial = "tree-trunk", CanopyMaterial = "canopy";

        /// <summary>⭐ CE-6577 — a burnt wood's trunk: the bark in the scorched shade (black).</summary>
        public const string BurntTrunkMaterial = TrunkMaterial + ScorchedSuffix;
        /// <summary>⭐ CE-6577 — a burnt tree's bare trunk as a share of the tree's height (a living one's reaches 0.55, its crown the rest).</summary>
        public const float BurntTrunkShare = 0.8f;

        /// <summary>T-1 — a lone tree's crown centre and radius as shares of its trunk height.</summary>
        public const float CrownCentreShare = 0.72f, CrownRadiusShare = 0.3f;

        /// <summary>
        /// ⭐ CE-4377 (§6ai T-1 … T-3) — one chunk's trees. <paramref name="near"/>: every lone tree's crown + one tree (a 4-sided trunk and a crown) per
        /// <c>density × cell area</c> of each wood cell whose centre lies in the chunk, placed by a hash of the cell. Far: the lone crowns + the wood as a CANOPY sheet
        /// (corners at the ground + the cell's canopy) with walls down to the crown base where the neighbour cell is not wood. Deterministic.
        /// </summary>
        public static void BuildChunkTrees(TerrainWorld world, int cx, int cy, bool near, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
            => BuildChunkTrees(world, 0, cx, cy, near, v, t, g);

        /// <summary>⭐ <c>CE-5103</c> (DESIGN_Sparse_Terrain_Build §13.1) — <see cref="BuildChunkTrees(TerrainWorld, int, int, bool, List{Vector3}, List{int}, List{TerrainTriangleTag})"/> of chunk set
        /// <paramref name="set"/>: a wood cell is drawn by the chunk of the set that OWNS its centre (one set per point), so the outer's chunks over an inset draw none of its trees.</summary>
        public static void BuildChunkTrees(TerrainWorld world, int set, int cx, int cy, bool near, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            var ch = ChunkSets.For(world).Sets[set];
            int k = (cy * ch.Layout.Nx) + cx;
            if ((uint)k >= (uint)ch.Prisms.Length) return;
            foreach (int p in ch.Prisms[k])
            {
                var pr = world.Prisms[p];
                if (pr.Kind != TerrainPrismKind.Tree) continue;
                float h = pr.TopZ - pr.BaseZ;
                var c = (pr.Min + pr.Max) * 0.5f;
                AddCrown(new Vector3(c, pr.BaseZ + (CrownCentreShare * h)), CrownRadiusShare * h, Hash(p, 0, 7) < 0.5f ? CrownMaterial : CrownDarkMaterial, v, t, g);
            }
            if (world.Woods is not { } woods) return;

            var min = ch.Layout.ChunkMin(cx, cy); var max = ch.Layout.ChunkMax(cx, cy);
            float cell = TerrainWoods.Cell;
            var o = woods.Origin;
            int c0 = Math.Max(0, (int)MathF.Ceiling(((min.X - o.X) / cell) - 0.5f)), c1 = Math.Min(woods.Columns - 1, (int)MathF.Ceiling(((max.X - o.X) / cell) - 0.5f) - 1);
            int r0 = Math.Max(0, (int)MathF.Ceiling(((min.Y - o.Y) / cell) - 0.5f)), r1 = Math.Min(woods.Rows - 1, (int)MathF.Ceiling(((max.Y - o.Y) / cell) - 0.5f) - 1);
            if (near) { AddPolygonTrees(world, ch, o, cell, min, max, burntOnly: false, v, t, g); return; }
            AddPolygonTrees(world, ch, o, cell, min, max, burntOnly: true, v, t, g);   // ⭐ CE-6577 — a burnt wood has no canopy to stand for it far off: its bare trunks are drawn
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    var (density, canopy) = woods.CellAt(c, r);
                    if (density <= 0f || canopy <= 0f || woods.BurntAt(c, r)) continue;
                    float x0 = o.X + (c * cell), y0 = o.Y + (r * cell);
                    if (!ch.Owns(new Vector2(x0 + (cell * 0.5f), y0 + (cell * 0.5f)))) continue;   // ⭐ CE-5103 — another set draws it
                    AddCanopyCell(world, woods, c, r, x0, y0, cell, canopy, v, t, g);
                }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-1968</c> (the user, `2026-11-17`: "the trees land ~10 m off the polygon, partly outside it") — the NEAR trees of every forest polygon that reaches the
        /// chunk, planted INSIDE THE POLYGON: on the woods' world-aligned 25 m cells (the same per-cell hash and density), every cell the polygon's box overlaps whose centre lies
        /// in the chunk (one chunk owns a cell), each candidate kept only when the polygon contains it and no LATER forest polygon does (the last listed wins, as in the grid).
        /// ⛔ Was: a whole 25 m cell planted wherever the cell's CENTRE fell inside the polygon ⇒ trees up to ~12.5 m beyond the edge and bare strips inside it. The SIMULATION's
        /// woods stay per cell (sight, fire, the navmesh — R-4190 T-2), and so does the far canopy sheet; only the drawn trees follow the drawn polygon.
        /// </summary>
        private static void AddPolygonTrees(TerrainWorld world, Chunks ch, Vector2 o, float cell, Vector2 min, Vector2 max, bool burntOnly, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            var surfaces = world.Surfaces;
            for (int si = 0; si < surfaces.Count; si++)
            {
                var s = surfaces[si];
                bool burnt = s.Look == TerrainWoodLook.Burnt;
                if (s.Type != TerrainSurfaceType.Forest || s.Density <= 0f || s.Canopy <= 0f || (burntOnly && !burnt)) continue;
                int c0 = (int)MathF.Floor((s.Min.X - o.X) / cell), c1 = (int)MathF.Floor((s.Max.X - o.X) / cell);
                int r0 = (int)MathF.Floor((s.Min.Y - o.Y) / cell), r1 = (int)MathF.Floor((s.Max.Y - o.Y) / cell);
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        float x0 = o.X + (c * cell), y0 = o.Y + (r * cell);
                        float mx = x0 + (cell * 0.5f), my = y0 + (cell * 0.5f);
                        if (mx < min.X || mx >= max.X || my < min.Y || my >= max.Y) continue;   // the chunk that holds the cell's centre owns it
                        if (!ch.Owns(new Vector2(mx, my))) continue;   // ⭐ CE-5103 — and the chunk SET that owns the point
                        int n = (int)MathF.Round(s.Density * cell * cell / 10000f);
                        for (int i = 0; i < n; i++)
                        {
                            float x = x0 + (cell * (0.08f + (0.84f * Hash(c, r, (i * 3) + 1))));
                            float y = y0 + (cell * (0.08f + (0.84f * Hash(c, r, (i * 3) + 2))));
                            var at = new Vector2(x, y);
                            if (!PolygonMath.Contains(s.Polygon, at) || LaterForestHolds(surfaces, si, at)) continue;
                            float h = s.Canopy * (0.8f + (0.4f * Hash(c, r, (i * 3) + 3)));
                            float z = world.GroundHeightAt(x, y);
                            if (burnt) { AddTrunk(new Vector3(x, y, z), 0.18f, h * BurntTrunkShare, BurntTrunkMaterial, v, t, g); continue; }   // ⭐ CE-6577 — no crown
                            AddTrunk(new Vector3(x, y, z), 0.18f, h * 0.55f, TrunkMaterial, v, t, g);
                            AddCrown(new Vector3(x, y, z + (0.68f * h)), 0.3f * h, Hash(c, r, (i * 3) + 4) < 0.5f ? CrownMaterial : CrownDarkMaterial, v, t, g);
                        }
                    }
            }
        }

        private static bool LaterForestHolds(IReadOnlyList<TerrainSurface> surfaces, int after, Vector2 at)
        {
            for (int k = after + 1; k < surfaces.Count; k++)
            {
                var s = surfaces[k];
                if (s.Type == TerrainSurfaceType.Forest && at.X >= s.Min.X && at.X <= s.Max.X && at.Y >= s.Min.Y && at.Y <= s.Max.Y && PolygonMath.Contains(s.Polygon, at)) return true;
            }
            return false;
        }

        private static void AddCanopyCell(TerrainWorld world, TerrainWoods woods, int c, int r, float x0, float y0, float cell, float canopy,
                                          List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            float x1 = x0 + cell, y1 = y0 + cell;
            Vector3 Top(float x, float y) => new(x, y, world.GroundHeightAt(x, y) + canopy);
            Vector3 Base(float x, float y) => new(x, y, world.GroundHeightAt(x, y) + (canopy * TerrainWoods.CrownBase));
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Roof, CanopyMaterial);
            int b = v.Count;
            v.Add(Top(x0, y0)); v.Add(Top(x1, y0)); v.Add(Top(x1, y1)); v.Add(Top(x0, y1));
            AddUp(v, t, b, b + 1, b + 2); AddUp(v, t, b, b + 2, b + 3);
            g.Add(tag); g.Add(tag);
            // the wood's edge: a wall from the crown base to the canopy where the neighbour is open
            if (Open(woods, c - 1, r)) Edge(Base(x0, y1), Base(x0, y0), Top(x0, y0), Top(x0, y1), v, t, g);
            if (Open(woods, c + 1, r)) Edge(Base(x1, y0), Base(x1, y1), Top(x1, y1), Top(x1, y0), v, t, g);
            if (Open(woods, c, r - 1)) Edge(Base(x0, y0), Base(x1, y0), Top(x1, y0), Top(x0, y0), v, t, g);
            if (Open(woods, c, r + 1)) Edge(Base(x1, y1), Base(x0, y1), Top(x0, y1), Top(x1, y1), v, t, g);
        }

        /// <summary>A neighbour with no canopy to join: no wood, or a burnt one (CE-6577).</summary>
        private static bool Open(TerrainWoods woods, int c, int r) => woods.CellAt(c, r).Density <= 0f || woods.BurntAt(c, r);

        private static void Edge(Vector3 a, Vector3 b, Vector3 c, Vector3 d, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Wall, CanopyMaterial);
            g.Add(tag); g.Add(tag);
        }

        /// <summary>T-1 — a 16-triangle crown: an apex, two rings of four (the lower turned 45°), a bottom point; slightly taller than wide.</summary>
        private static void AddCrown(Vector3 centre, float radius, string material, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            int b = v.Count;
            v.Add(centre + new Vector3(0f, 0f, radius * 1.15f));                       // apex
            for (int i = 0; i < 4; i++) { float a = i * MathF.PI / 2f; v.Add(centre + new Vector3(MathF.Cos(a) * radius * 0.9f, MathF.Sin(a) * radius * 0.9f, radius * 0.35f)); }
            for (int i = 0; i < 4; i++) { float a = (i * MathF.PI / 2f) + (MathF.PI / 4f); v.Add(centre + new Vector3(MathF.Cos(a) * radius, MathF.Sin(a) * radius, -radius * 0.25f)); }
            v.Add(centre + new Vector3(0f, 0f, -radius * 0.8f));                        // bottom
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Wall, material);
            for (int i = 0; i < 4; i++)
            {
                int u0 = b + 1 + i, u1 = b + 1 + ((i + 1) % 4), l0 = b + 5 + i, lm = b + 5 + ((i + 3) % 4);
                Out(v, t, centre, b, u0, u1); g.Add(tag);                                // apex fan
                Out(v, t, centre, u0, l0, u1); g.Add(tag);                               // the band
                Out(v, t, centre, u0, lm, l0); g.Add(tag);
                Out(v, t, centre, b + 9, b + 5 + ((i + 1) % 4), l0); g.Add(tag);         // bottom fan
            }
        }

        /// <summary>A 4-sided trunk (8 triangles, no caps).</summary>
        private static void AddTrunk(Vector3 foot, float radius, float height, string material, List<Vector3> v, List<int> t, List<TerrainTriangleTag> g)
        {
            var tag = new TerrainTriangleTag(TerrainTriangleKind.Wall, material);
            for (int i = 0; i < 4; i++)
            {
                float a0 = i * MathF.PI / 2f, a1 = (i + 1) * MathF.PI / 2f;
                var p0 = foot + new Vector3(MathF.Cos(a0) * radius, MathF.Sin(a0) * radius, 0f);
                var p1 = foot + new Vector3(MathF.Cos(a1) * radius, MathF.Sin(a1) * radius, 0f);
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p1 + new Vector3(0, 0, height)); v.Add(p0 + new Vector3(0, 0, height));
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
                g.Add(tag); g.Add(tag);
            }
        }

        /// <summary>Adds the triangle wound so its normal points AWAY from <paramref name="centre"/>.</summary>
        private static void Out(List<Vector3> v, List<int> t, Vector3 centre, int i0, int i1, int i2)
        {
            var n = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
            var mid = (v[i0] + v[i1] + v[i2]) / 3f;
            t.Add(i0);
            if (Vector3.Dot(n, mid - centre) >= 0f) { t.Add(i1); t.Add(i2); } else { t.Add(i2); t.Add(i1); }
        }

        /// <summary>A deterministic 0…1 from three integers (the placement never changes between builds).</summary>
        private static float Hash(int a, int b, int c)
        {
            unchecked
            {
                uint h = (uint)a * 73856093u ^ (uint)b * 19349663u ^ (uint)c * 83492791u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }
    }
}
