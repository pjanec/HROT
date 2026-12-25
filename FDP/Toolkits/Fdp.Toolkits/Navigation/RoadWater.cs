using System;
using System.Numerics;
using CarKinem.Road;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3845</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-13, §9 V-6) — WHERE THE ROAD GRAPH RUNS THROUGH WATER: per segment, the deepest water its line crosses (m; ≤ 0 = a carved
    /// bed's dry rim — a road's kept posts above the level; NaN = dry), sampled every <see cref="SampleM"/> along its curve by the ONE water-cell rule (<see cref="WaterCells.CellAt"/>, VW-14 — the
    /// planner and the step agree). The road router closes a water segment unless <see cref="WaterCrossing.OpensRoadFord"/> opens it for this mover.
    /// <para>⭐ Per THREAD and built ONCE per (graph, terrain) — the <see cref="RoadGraphIndex"/> precedent: a solver's worker reads it lock-free; rebuilt only for another graph or another terrain.</para>
    /// </summary>
    public sealed class RoadWater
    {
        /// <summary>The step along a segment at which water is looked for (m).</summary>
        public const float SampleM = 2f;

        /// <summary>A road line this far over the water's level is clear of it (a bridge, an embankment): dry (m).</summary>
        public const float ClearM = 0.5f;

        private float[] _depth = Array.Empty<float>(), _from = Array.Empty<float>(), _to = Array.Empty<float>();
        private IntPtr _segments; private int _m = -1; private object? _surfaces, _height;

        [ThreadStatic] private static RoadWater? t_water;

        /// <summary>The table of <paramref name="roads"/> over <paramref name="world"/> on this thread.</summary>
        public static RoadWater For(in RoadNetworkBlob roads, TerrainWorld world) => (t_water ??= new RoadWater()).Ensure(roads, world);

        /// <summary>The deepest water segment <paramref name="s"/> crosses (m), NaN when it crosses none.</summary>
        public float DepthOf(int s) => s >= 0 && s < _depth.Length ? _depth[s] : float.NaN;

        /// <summary>Does the stretch [<paramref name="a"/>, <paramref name="b"/>] metres along segment <paramref name="s"/> meet its water (a sample step's margin)?</summary>
        public bool Meets(int s, float a, float b)
        {
            if (s < 0 || s >= _depth.Length || float.IsNaN(_depth[s])) return false;
            float lo = MathF.Min(a, b), hi = MathF.Max(a, b);
            return hi >= _from[s] - SampleM && lo <= _to[s] + SampleM;
        }

        /// <summary>How many segments cross water (a rail reads it).</summary>
        public int WetSegments { get { int n = 0; foreach (var d in _depth) if (!float.IsNaN(d)) n++; return n; } }

        /// <summary>
        /// ⭐⭐ <c>CE-3853</c> (R-3134) — the deepest water along a road run given as its own polyline (an outer mesh's Ford link: <c>CrossingLinks</c>), m (0 when none): the V-6 rule — a sample every
        /// <see cref="SampleM"/>, the level of the water body there over the ROAD's own height (the path's), a stretch more than <see cref="ClearM"/> above the level dry. The outer has no fine
        /// ground cells, so the body is the water polygon (<see cref="TerrainWater.At"/>), not <see cref="WaterCells.CellAt"/>.
        /// </summary>
        public static float DeepestAlong(TerrainWorld world, Vector3[] path)
        {
            var water = TerrainWater.Of(world);
            float deepest = 0f;
            if (!water.Any) return deepest;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                var a = path[i]; var b = path[i + 1];
                int steps = Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y)) / SampleM));
                for (int k = 0; k <= steps; k++)
                {
                    var p = Vector3.Lerp(a, b, (float)k / steps);
                    if (water.At(new Vector2(p.X, p.Y)) is not { } body) continue;
                    float level = TerrainWater.LevelOf(world, body);
                    if (!float.IsFinite(level) || p.Z > level + ClearM) continue;
                    deepest = MathF.Max(deepest, level - p.Z);
                }
            }
            return deepest;
        }

        private unsafe RoadWater Ensure(in RoadNetworkBlob roads, TerrainWorld world)
        {
            int m = roads.Segments.Length;
            var segsAt = m > 0 ? (IntPtr)System.Runtime.CompilerServices.Unsafe.AsPointer(ref roads.Segments[0]) : IntPtr.Zero;
            if (m == _m && segsAt == _segments && ReferenceEquals(_surfaces, world.Surfaces) && ReferenceEquals(_height, world.GroundKey)) return this;
            var depth = new float[m]; var from = new float[m]; var to = new float[m];
            bool anyWater = TerrainWater.Of(world).Any;
            for (int s = 0; s < m; s++)
            {
                depth[s] = float.NaN; from[s] = float.MaxValue; to[s] = float.MinValue;
                if (!anyWater) continue;
                var seg = roads.Segments[s];
                int steps = Math.Max(1, (int)MathF.Ceiling(seg.Length / SampleM));
                for (int k = 0; k <= steps; k++)
                {
                    float along = seg.Length * k / steps;
                    var (p, _, _) = RoadGraphNavigator.SampleRoadSegment(seg, along);
                    var cell = WaterCells.CellAt(world, p, out float level, out _);
                    if (cell == WaterCells.Cell.None) continue;
                    // ⭐ the ROAD's own line, not the bed: a bridge (its nodes carried above the ground) or an embankment standing clear of the water is dry; a road ford's kept posts are the
                    //   surface a vehicle drives — its depth is the level over THAT surface (≤ 0: dry, the rim's band 1)
                    float roadZ = RoadHeights.Nominal(roads, s, along, p, world.GroundHeightAt);
                    if (roadZ > level + ClearM) continue;
                    float here = MathF.Max(0f, level - roadZ);
                    depth[s] = float.IsNaN(depth[s]) ? here : MathF.Max(depth[s], here);
                    from[s] = MathF.Min(from[s], along); to[s] = MathF.Max(to[s], along);
                }
            }
            _depth = depth; _from = from; _to = to; _m = m; _segments = segsAt; _surfaces = world.Surfaces; _height = world.GroundKey;
            return this;
        }
    }
}
