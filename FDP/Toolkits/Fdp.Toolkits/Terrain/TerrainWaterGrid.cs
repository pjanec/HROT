using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-5092</c> (sparse terrain B1 ②, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1) — a terrain's open-water <see cref="WaterGrid"/>:
    /// <see cref="CellM"/> cells over the world's bounds, the depth at a point = its water body's level − the ground (<see cref="TerrainWater"/>), dry outside
    /// every body. ⭐ B1 runs on TODAY's single terrain: open water is what the water polygons hold (the outer sea's <c>SeaMask</c> is B7).
    /// Built once per world on first ask and cached by the world (as <see cref="TerrainWater.Of"/> is) — ⚠ the ask comes from the SERIAL naval phase
    /// (<c>NavalMotionSystem</c>, one order's plan), never a parallel one; moving the build to the load step is B1's follow-up (§17).
    /// </summary>
    public static class TerrainWaterGrid
    {
        /// <summary>The cell edge (m) — §11.1, ≥ the widest half beam.</summary>
        public const float CellM = 50f;
        /// <summary>The sampling step inside a cell (m): a cell's shallowest depth is the least of its samples.</summary>
        public const float SampleM = 10f;

        /// <summary>⭐ <c>CE-5102</c> — how far past an inset the boats' layer reaches: the inset's ring, and at least one grid cell, so that the ring holds
        /// water-grid cell centres for the water portals to sit on.</summary>
        public static float BoatsRingM(TerrainWorld world) => MathF.Max(TerrainWorldMesh.InsetRingMetres(world), CellM);

        private static readonly ConditionalWeakTable<TerrainWorld, WaterGrid> Cache = new();

        /// <summary>⭐ CE-5120 — the grid of <paramref name="world"/> read from a stamped load's saved inputs.</summary>
        public static void Prime(TerrainWorld world, WaterGrid grid) => Cache.AddOrUpdate(world, grid);

        /// <summary>The world's open-water grid (built on first ask).</summary>
        public static WaterGrid Of(TerrainWorld world) => Cache.GetValue(world, static w =>
        {
            var water = TerrainWater.Of(w);
            Vector2 min = w.BoundsMin, max = w.BoundsMax;
            return WaterGrid.Build(min.X, min.Y, max.X, max.Y, CellM, SampleM, (x, y) =>
            {
                var p = new Vector2(x, y);
                if (water.At(p) is not { } body) return null;
                float depth = TerrainWater.LevelOf(w, body) - w.GroundHeightAt(x, y);
                return depth > 0f ? depth : null;
            });
        });
    }
}
