using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-5094</c> (sparse terrain B3 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §2) — one FINE part of a terrain's ground: a rectangle with its own
    /// height grid (and the bare grid + crater cache the obstacle bake keeps beside it). Outside every inset the ground is the <see cref="OuterGround"/> (or flat,
    /// or the beyond). An immutable value: a world that changes an inset builds a new one.
    /// <para>⭐ A terrain that names no insets has ONE, built from its <c>Height</c>: the <see cref="Whole"/> inset. Its rectangle is ALWAYS its world's own ground
    /// rectangle (a copier that widens the bounds widens it too) and it answers for every point, exactly as the one grid always did (clamped at its edge).</para>
    /// </summary>
    public sealed class TerrainInset
    {
        /// <summary>Its name (the layout's; <c>"main"</c> for a terrain that names none).</summary>
        public string Name { get; init; } = "main";

        /// <summary>Its rectangle (for the <see cref="Whole"/> inset: its world's ground rectangle — the world re-homes it).</summary>
        public Vector2 Min { get; init; }
        public Vector2 Max { get; init; }

        /// <summary>Its relief — with any craters the obstacle bake laid in (a CACHE: navmesh, mesh and every reader with no view read it).</summary>
        public TerrainHeightGrid Height { get; init; } = null!;

        /// <summary>⭐ <c>CE-4591</c> — the relief WITHOUT the baked craters (null = <see cref="Height"/> holds none).</summary>
        public TerrainHeightGrid? BareHeight { get; init; }

        /// <summary>The terrain's ONE inset when it names none: it answers for every point (see the class remarks).</summary>
        public bool Whole { get; init; }

        /// <summary>⭐ <c>CE-4591</c> — the grid the simulation's ground starts from: <see cref="BareHeight"/>, else <see cref="Height"/>.</summary>
        public TerrainHeightGrid SimHeight => BareHeight ?? Height;

        /// <summary>The fine grid's cell (m).</summary>
        public float Cell => Height.CellSize;

        /// <summary>Is (x, y) inside its rectangle (edges included)?</summary>
        public bool InRect(float x, float y) => x >= Min.X && x <= Max.X && y >= Min.Y && y <= Max.Y;

        /// <summary>The distance from (x, y) to its rectangle (0 inside).</summary>
        public float DistanceTo(float x, float y)
        {
            float dx = MathF.Max(0f, MathF.Max(Min.X - x, x - Max.X)), dy = MathF.Max(0f, MathF.Max(Min.Y - y, y - Max.Y));
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>The same inset with its grids replaced (a bake, a merge) — name, rectangle and <see cref="Whole"/> kept.</summary>
        public TerrainInset With(TerrainHeightGrid height, TerrainHeightGrid? bare)
            => new() { Name = Name, Min = Min, Max = Max, Whole = Whole, Height = height, BareHeight = bare };

        internal TerrainInset Rehomed(Vector2 min, Vector2 max)
            => new() { Name = Name, Min = min, Max = max, Whole = Whole, Height = Height, BareHeight = BareHeight };
    }
}
