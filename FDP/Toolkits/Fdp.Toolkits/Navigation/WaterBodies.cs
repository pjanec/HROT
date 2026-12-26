using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-7) — which water bodies are BROOKS, decided ONCE per surface list (immutable after; ⛔ never memoised lazily
    /// in the step or mid-query — the bake and the walker's serial pre-pass build it first, CLAUDE.md parallel rules, D-26). A brook is a body of kind <see cref="WaterCrossing.StreamKind"/>
    /// (terrain's stream import, CE-5105) no deeper than <see cref="WaterCrossing.BrookMaxDepthM"/>; a body with NO kind (an old terrain) falls back to the geometric test — its REACH GROUP
    /// (the bodies with no kind whose polygons touch within <see cref="TouchM"/>) narrower than <see cref="WaterCrossing.BrookMaxWidthM"/> by 2·ΣA / ΣP and no deeper than the brook depth.
    /// </summary>
    public sealed class WaterBodies
    {
        /// <summary>How near two polygons of one kind must come to be one reach group (m).</summary>
        public const float TouchM = 1f;

        private static readonly ConditionalWeakTable<IReadOnlyList<TerrainSurface>, WaterBodies> Cache = new();
        private readonly HashSet<TerrainSurface> _brooks = new(ReferenceEqualityComparer.Instance);

        /// <summary>The table of <paramref name="world"/>'s water (built on first ask, shared by every world with the same surfaces — ask at load / bake / the serial pre-pass).</summary>
        public static WaterBodies Of(TerrainWorld world) => Cache.TryGetValue(world.Surfaces, out var hit) ? hit : Build(world);   // no closure on a hit (the capture lives in Build)

        private static WaterBodies Build(TerrainWorld world) => Cache.GetValue(world.Surfaces, _ => new WaterBodies(world));

        /// <summary>Is <paramref name="body"/> a brook?</summary>
        public bool IsBrook(TerrainSurface? body) => body != null && _brooks.Contains(body);

        /// <summary>How many bodies are brooks (a rail reads it).</summary>
        public int BrookCount => _brooks.Count;

        private WaterBodies(TerrainWorld world)
        {
            var bodies = new List<TerrainSurface>();
            foreach (var s in world.Surfaces) if (s.Type == TerrainSurfaceType.Water && s.Polygon.Length >= 3) bodies.Add(s);
            // the kinded: a stream is a brook when shallow enough
            var untyped = new List<TerrainSurface>();
            foreach (var b in bodies)
            {
                if (string.Equals(b.WaterKind, WaterCrossing.StreamKind, StringComparison.Ordinal)) { if (MaxDepth(world, b) <= WaterCrossing.BrookMaxDepthM + 1e-3f) _brooks.Add(b); }
                else if (string.IsNullOrEmpty(b.WaterKind)) untyped.Add(b);
            }
            // the fallback: reach groups of bodies with no kind (union–find over touching polygons)
            int n = untyped.Count;
            var parent = new int[n];
            for (int i = 0; i < n; i++) parent[i] = i;
            int Find(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (Touch(untyped[i], untyped[j])) parent[Find(i)] = Find(j);
            var groups = new Dictionary<int, List<TerrainSurface>>();
            for (int i = 0; i < n; i++) { int r = Find(i); if (!groups.TryGetValue(r, out var g)) groups[r] = g = new List<TerrainSurface>(); g.Add(untyped[i]); }
            foreach (var g in groups.Values)
            {
                double area = 0, perimeter = 0;
                foreach (var b in g) { area += Math.Abs(PolygonArea(b.Polygon)); perimeter += OuterPerimeter(b, g); }   // the UNION's outline: an edge shared by two reaches is inside the river
                double width = perimeter > 0 ? 2 * area / perimeter : 0;
                if (width >= WaterCrossing.BrookMaxWidthM) continue;
                float deepest = 0f;
                foreach (var b in g) deepest = MathF.Max(deepest, MaxDepth(world, b));
                if (deepest > WaterCrossing.BrookMaxDepthM + 1e-3f) continue;
                foreach (var b in g) _brooks.Add(b);
            }
        }

        /// <summary>The body's deepest wet point, sampled on the ground's cells inside it (m).</summary>
        private static float MaxDepth(TerrainWorld world, TerrainSurface body)
        {
            float level = TerrainWater.LevelOf(world, body);
            if (!float.IsFinite(level)) return 0f;
            float deepest = 0f;
            foreach (var (min, max, cell, nx, ny) in Fdp.Toolkit.Terrain.WaterCells.Parts(world))   // ⭐ CE-5096 (zones) — part by part
            {
                int ix0 = Math.Max(0, (int)MathF.Floor((body.Min.X - min.X) / cell)), ix1 = Math.Min(nx - 1, (int)MathF.Floor((body.Max.X - min.X) / cell));
                int iy0 = Math.Max(0, (int)MathF.Floor((body.Min.Y - min.Y) / cell)), iy1 = Math.Min(ny - 1, (int)MathF.Floor((body.Max.Y - min.Y) / cell));
                for (int iy = iy0; iy <= iy1; iy++)
                    for (int ix = ix0; ix <= ix1; ix++)
                    {
                        var c = new Vector2(min.X + (ix + 0.5f) * cell, min.Y + (iy + 0.5f) * cell);
                        if (!PolygonMath.Contains(body.Polygon, c)) continue;
                        deepest = MathF.Max(deepest, level - world.GroundHeightAt(c.X, c.Y));
                    }
            }
            return deepest;
        }

        private static bool Touch(TerrainSurface a, TerrainSurface b)
        {
            if (a.Max.X + TouchM < b.Min.X || b.Max.X + TouchM < a.Min.X || a.Max.Y + TouchM < b.Min.Y || b.Max.Y + TouchM < a.Min.Y) return false;
            foreach (var p in a.Polygon) if (DistanceToRing(b.Polygon, p) <= TouchM) return true;
            foreach (var p in b.Polygon) if (DistanceToRing(a.Polygon, p) <= TouchM) return true;
            return false;
        }

        private static float DistanceToRing(Vector2[] ring, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < ring.Length; i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % ring.Length]; var ab = b - a;
                float t = ab.LengthSquared() > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0f, 1f) : 0f;
                best = MathF.Min(best, Vector2.Distance(p, a + t * ab));
            }
            return best;
        }

        private static double PolygonArea(Vector2[] r) { double s = 0; for (int i = 0; i < r.Length; i++) { var a = r[i]; var b = r[(i + 1) % r.Length]; s += (double)a.X * b.Y - (double)b.X * a.Y; } return s / 2; }
        /// <summary>The length of <paramref name="body"/>'s outline NOT lying on another member of its group (sampled every metre; a shared edge is within <see cref="TouchM"/> of the neighbour's).</summary>
        private static double OuterPerimeter(TerrainSurface body, List<TerrainSurface> group)
        {
            var r = body.Polygon; double s = 0;
            for (int i = 0; i < r.Length; i++)
            {
                var a = r[i]; var b = r[(i + 1) % r.Length]; float len = Vector2.Distance(a, b);
                int steps = Math.Max(1, (int)MathF.Ceiling(len));
                for (int k = 0; k < steps; k++)
                {
                    var mid = Vector2.Lerp(a, b, (k + 0.5f) / steps);
                    bool shared = false;
                    foreach (var o in group) if (!ReferenceEquals(o, body) && DistanceToRing(o.Polygon, mid) <= TouchM * 0.5f) { shared = true; break; }
                    if (!shared) s += len / steps;
                }
            }
            return s;
        }
    }
}
