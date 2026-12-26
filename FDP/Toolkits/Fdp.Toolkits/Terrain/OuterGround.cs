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

        private System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.Navigation.CrossingLinks.RoadChain>? _roads;

        /// <summary>⭐ <c>CE-5096</c> (B5 ③) — the terrain's road graph as polylines (<c>CrossingLinks.Chains</c>), for the outer mesh's crossing links; null = none
        /// given. It travels with this object, so every copy of the world keeps it.</summary>
        public System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.Navigation.CrossingLinks.RoadChain>? Roads => _roads;

        /// <summary>⭐ <c>CE-5096</c> (B5 ⑤) — the terrain's bridge rows (<c>terrain.json</c>), whose road segments are those of <see cref="Roads"/>: a crossing
        /// link a fallen one carries is closed.</summary>
        public System.Collections.Generic.IReadOnlyList<OverlayBridge>? Bridges { get; private set; }

        /// <summary>Set ONCE, before the world is published (by the folder read).</summary>
        public void AttachRoads(System.Collections.Generic.IReadOnlyList<Fdp.Toolkit.Navigation.CrossingLinks.RoadChain> roads,
                                System.Collections.Generic.IReadOnlyList<OverlayBridge>? bridges = null)
        {
            if (System.Threading.Interlocked.CompareExchange(ref _roads, roads ?? throw new ArgumentNullException(nameof(roads)), null) != null)
                throw new InvalidOperationException("The roads of this outer ground are already attached (set once).");
            Bridges = bridges;
        }

        private System.Collections.Generic.IReadOnlyList<Vector2[]>? _builtUp;

        /// <summary>⭐ <c>CE-5096</c> (B5 ④, G9) — the BUILT-UP areas out on the outer (rings; the buildings no inset holds): the coarse mesh closes them to wheels
        /// off the streets. Null = none. The world file's <c>builtup</c> features.</summary>
        public System.Collections.Generic.IReadOnlyList<Vector2[]>? BuiltUp => _builtUp;

        /// <summary>Set ONCE, before the world is published (by the parser).</summary>
        public void AttachBuiltUp(System.Collections.Generic.IReadOnlyList<Vector2[]> areas)
        {
            if (System.Threading.Interlocked.CompareExchange(ref _builtUp, areas ?? throw new ArgumentNullException(nameof(areas)), null) != null)
                throw new InvalidOperationException("The built-up areas of this outer ground are already attached (set once).");
        }

        /// <summary>⭐ <c>CE-5095</c> (B4 ⑤) — the steepest source slope per outer cell (<c>hrot.outer.steep</c>); null = none written (no cell steeper than a vehicle's limit).</summary>
        public TerrainSteepGrid? Steep { get; private set; }

        /// <summary>Set ONCE, before the world is published (by the parser). Its cells are this grid's.</summary>
        public void AttachSteep(TerrainSteepGrid steep)
        {
            if (Steep != null) throw new InvalidOperationException("The steep grid of this outer ground is already attached (set once).");
            if (steep.Cols != Grid.Cols - 1 || steep.Rows != Grid.Rows - 1 || MathF.Abs(steep.CellSize - Grid.CellSize) > 1e-3f || Vector2.Distance(steep.Origin, Grid.Origin) > 0.01f)
                throw new ArgumentException($"The steep grid ({steep.Cols} × {steep.Rows} cells of {steep.CellSize} m) does not match the outer grid ({Grid.Cols - 1} × {Grid.Rows - 1} of {Grid.CellSize} m).");
            Steep = steep;
        }

        /// <summary>⭐ <c>CE-5098</c> (sparse terrain B7 ①) — the SEA LEVEL round the insets (<c>hrot.outer.seaLevel</c>): the outer ground below it and connected to
        /// the outer's edge is water (<see cref="TerrainWater"/>); NaN = no sea.</summary>
        public float SeaLevel { get; private set; } = float.NaN;

        /// <summary>Set ONCE, before the world is published (by the parser).</summary>
        public void AttachSea(float level)
        {
            if (float.IsFinite(SeaLevel)) throw new InvalidOperationException("The sea level of this outer ground is already attached (set once).");
            if (!float.IsFinite(level)) throw new ArgumentException("A sea level is a finite number.", nameof(level));
            SeaLevel = level;
        }

        /// <summary>The seam's width (m): one outer cell outside the fine rectangle.</summary>
        public float SeamM => Grid.CellSize;

        /// <summary>The outer grid's rectangle.</summary>
        public Vector2 Min => Grid.Origin;
        public Vector2 Max => Grid.Max;

        public bool Covers(float x, float y) => x >= Min.X && x <= Max.X && y >= Min.Y && y <= Max.Y;
    }
}
