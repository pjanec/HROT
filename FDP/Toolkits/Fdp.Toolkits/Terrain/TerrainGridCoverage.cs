using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Toolkit.Perception;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <b>W9 — where the spatial grids sit for a terrain, and whether it fits</b> (docs/DESIGN_Terrain_World.md §4.4).
    /// <para>⭐ CE-3018: the grids REBASE to the resident terrain (<see cref="SpatialGridFit"/>), so this reports the FITTED
    /// placement. ⛔ SUPERSEDED: <i>"the grids are fixed at composition; this warns every grid the world leaves"</i>.
    /// <see cref="Problems"/> stays as the loud check — it can only fire if a fit is impossible.</para>
    /// </summary>
    public static class TerrainGridCoverage
    {
        /// <summary>The perception grid's placement for <paramref name="world"/> (null ⇒ the composition default).</summary>
        public static GridGeometry PerceptionGrid(TerrainWorld? world) => SpatialGridFit.For(
            Vector2.Zero, PerceptionConstants.LocalGridWidth, PerceptionConstants.LocalGridHeight,
            PerceptionConstants.LocalGridCellSize, world, SpatialHashConstants.MaxGridSide, SpatialHashConstants.MaxGridSide);

        /// <summary>The collider (avoidance) grid's placement for <paramref name="world"/>.</summary>
        public static GridGeometry ColliderGrid(TerrainWorld? world) => SpatialGridFit.For(
            new Vector2(SpatialHashConstants.OriginX, SpatialHashConstants.OriginY),
            SpatialHashConstants.GridWidth, SpatialHashConstants.GridHeight, SpatialHashConstants.CellSizeMeters, world,
            SpatialHashConstants.MaxGridSide, SpatialHashConstants.MaxGridSide);

        /// <summary>One line per grid that, even fitted, leaves part of the world uncovered; empty when both cover it.</summary>
        public static IReadOnlyList<string> Problems(TerrainWorld world)
        {
            var problems = new List<string>();
            Check("perception", PerceptionGrid(world), world, problems);
            Check("collider", ColliderGrid(world), world, problems);
            return problems;
        }

        /// <summary>A one-line description of both placements, for the commit log.</summary>
        public static string Describe(TerrainWorld world)
        {
            var p = PerceptionGrid(world);
            var c = ColliderGrid(world);
            return $"perception grid origin ({p.OriginX},{p.OriginY}) cell {p.CellSize:0.##} m, {p.Width}x{p.Height}; "
                 + $"collider grid origin ({c.OriginX},{c.OriginY}) cell {c.CellSize:0.##} m, {c.Width}x{c.Height}";
        }

        private static void Check(string name, GridGeometry g, TerrainWorld world, List<string> problems)
        {
            var min = new Vector2(g.OriginX, g.OriginY);
            var max = min + new Vector2(g.Width * g.CellSize, g.Height * g.CellSize);
            if (!SpatialGridFit.Covered(world, out var lo, out var hi)) return;   // empty world
            if (lo.X >= min.X && lo.Y >= min.Y && hi.X <= max.X && hi.Y <= max.Y) return;
            problems.Add(
                $"terrain bounds (and the ground beyond, CE-1959) [{lo.X},{lo.Y}]..[{hi.X},{hi.Y}] leave the "
              + $"fitted {name} grid [{min.X},{min.Y}]..[{max.X},{max.Y}] — entities outside it are invisible "
              + $"to {(name == "perception" ? "sight" : "collision avoidance")} (CE-3018).");
        }
    }
}
