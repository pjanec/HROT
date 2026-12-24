using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-5093</c> (sparse terrain B2 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §2.1, §12, §15.1) — the COARSE ground round a terrain's fine
    /// rectangle: one height grid (20 m on land, 50 m at sea) whose posts near the rectangle already carry the BLEND RING (baked at import, §12). Attached once
    /// to the world (<see cref="TerrainWorld.AttachOuter"/>); the world composes it into <see cref="TerrainWorld.GroundHeightAt(float, float)"/>: the fine grid
    /// inside the rectangle, ONE outer cell of seam blending the fine edge into the outer, the outer grid beyond, <see cref="BeyondGround"/> past the outer.
    /// ⭐ One code path: a flat or SUMO-lattice outer source is turned into a grid before it is attached (§15.1).
    /// </summary>
    public sealed class OuterGround
    {
        public TerrainHeightGrid Grid { get; }

        public OuterGround(TerrainHeightGrid grid) => Grid = grid ?? throw new ArgumentNullException(nameof(grid));

        /// <summary>The seam's width (m): one outer cell outside the fine rectangle.</summary>
        public float SeamM => Grid.CellSize;

        /// <summary>The outer grid's rectangle.</summary>
        public Vector2 Min => Grid.Origin;
        public Vector2 Max => Grid.Max;

        public bool Covers(float x, float y) => x >= Min.X && x <= Max.X && y >= Min.Y && y <= Max.Y;
    }
}
