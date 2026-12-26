using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-5102</c> (sparse terrain B7 ②, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1, §19.8) — the WATER PORTALS of a sparse terrain for one
    /// boats' layer and hull: every open cell of the water grid in an inset's ring (outside the inset) whose centre lies on the layer — ⛔ no merging into runs
    /// (measured: one portal per run detours every boat). With them the mask the open-water leg plans on: the hull's open cells with every cell inside an inset
    /// closed (the boats' layer owns that water; a 50 m cell cannot hold a breakwater or a quay). Built on first ask per (navmesh, its version, hull).
    /// </summary>
    internal static class NavalPortals
    {
        public sealed class Set
        {
            public readonly Vector3[] OnLayer;
            public readonly int[] Cells;
            public readonly bool[] Open;
            public Set(Vector3[] onLayer, int[] cells, bool[] open) { OnLayer = onLayer; Cells = cells; Open = open; }
        }

        private sealed class ForMesh
        {
            public readonly Dictionary<(uint Version, uint Layer, float Draught, float Clearance), Set> Sets = new();
        }

        private static readonly ConditionalWeakTable<INavmeshProvider, ConditionalWeakTable<TerrainWorld, ForMesh>> Cache = new();

        /// <summary>Is (x, y) inside an inset of a sparse terrain, or within <paramref name="margin"/> of one? False on any other terrain.</summary>
        public static bool InInset(TerrainWorld world, float x, float y, float margin)
        {
            if (world.Outer == null) return false;
            var insets = world.Insets;
            for (int i = 0; i < insets.Count; i++)
            {
                var s = insets[i];
                if (!s.Whole && x >= s.Min.X - margin && x <= s.Max.X + margin && y >= s.Min.Y - margin && y <= s.Max.Y + margin) return true;
            }
            return false;
        }

        public static Set Of(TerrainWorld world, INavmeshProvider navmesh, uint layer, float draughtM, float clearanceM)
        {
            var forMesh = Cache.GetValue(navmesh, static _ => new ConditionalWeakTable<TerrainWorld, ForMesh>()).GetValue(world, static _ => new ForMesh());
            var key = (navmesh.QueryVersion(), layer, draughtM, clearanceM);
            lock (forMesh)
            {
                if (!forMesh.Sets.TryGetValue(key, out var set))
                {
                    forMesh.Sets.Clear();
                    forMesh.Sets[key] = set = Build(world, navmesh, layer, draughtM, clearanceM);
                }
                return set;
            }
        }

        private static Set Build(TerrainWorld world, INavmeshProvider navmesh, uint layer, float draughtM, float clearanceM)
        {
            var grid = TerrainWaterGrid.Of(world);
            var water = TerrainWater.Of(world);
            var open = (bool[])grid.OpenMask(draughtM, clearanceM).Clone();
            float ring = TerrainWaterGrid.BoatsRingM(world);
            var onLayer = new List<Vector3>(); var cells = new List<int>();
            var insets = world.Insets;
            for (int i = 0; i < insets.Count; i++)
            {
                var s = insets[i];
                if (s.Whole) continue;
                int c0 = Math.Max(0, (int)MathF.Floor((s.Min.X - ring - grid.OriginX) / grid.CellM)), c1 = Math.Min(grid.Cols - 1, (int)MathF.Floor((s.Max.X + ring - grid.OriginX) / grid.CellM));
                int r0 = Math.Max(0, (int)MathF.Floor((s.Min.Y - ring - grid.OriginY) / grid.CellM)), r1 = Math.Min(grid.Rows - 1, (int)MathF.Floor((s.Max.Y + ring - grid.OriginY) / grid.CellM));
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        var p = grid.Centre(c, r);
                        int k = r * grid.Cols + c;
                        if (InInset(world, p.X, p.Y, 0f)) { open[k] = false; continue; }
                        if (!open[k]) continue;
                        float z = water.LevelAt(world, p);
                        var at = new Vector3(p, float.IsNaN(z) ? 0f : z);
                        if (!navmesh.ProjectNear(at, 4f, out var snapped, layer) || Vector2.Distance(new Vector2(snapped.X, snapped.Y), p) > 2f) continue;
                        onLayer.Add(snapped); cells.Add(k);
                    }
            }
            return new Set(onLayer.ToArray(), cells.ToArray(), open);
        }
    }
}
