using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>⭐ <c>CE-13445</c> Q5 — one parking bay of an open lot: its centre, the way a parked car FACES (nose in, from the aisle), and the point in the aisle a car comes in from.</summary>
    public readonly record struct TerrainBay(Vector2 Centre, Vector2 Axis, Vector2 Approach);

    /// <summary>⭐ <c>CE-13445</c> Q5 — an open (seen from outside) parking lot: the surface it is and its bays, in a fixed order (the bay number is the index).</summary>
    public sealed class TerrainOpenLot
    {
        public int Surface { get; init; }
        public string? Label { get; init; }
        public Vector2 Centre { get; init; }
        public TerrainBay[] Bays { get; init; } = Array.Empty<TerrainBay>();
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13445</c> Q5 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.4 Q5, §8.2; the coordinator's answer `2027-01-01`; PL-2: found from the map, never authored) — THE open lots: a
    /// <see cref="TerrainSurface"/> tagged <see cref="ParkingTag"/> (OSM's own tag) is one, and its bays are DERIVED: rows of <see cref="BayWidth"/> × <see cref="BayDepth"/> along its longest edge, each row
    /// of bays followed by a <see cref="AisleWidth"/> aisle (bay · aisle · bay, repeated), a bay kept only when it lies wholly in the lot. Derived once per world (cached); the same world ⇒ the same bays on
    /// every node. ⛔ Occupancy is not here — it is the muscle's bay table (only allocated resource, C-4).
    /// </summary>
    public static class OpenLots
    {
        public const string ParkingTag = "amenity=parking";
        public const float BayWidth = 2.5f, BayDepth = 5f, AisleWidth = 6f;

        private static readonly ConditionalWeakTable<TerrainWorld, TerrainOpenLot[]> Cache = new();

        /// <summary>The world's open lots (cached; a first call per world allocates).</summary>
        public static IReadOnlyList<TerrainOpenLot> Of(TerrainWorld world) => Cache.GetValue(world, Derive);

        private static TerrainOpenLot[] Derive(TerrainWorld world)
        {
            var lots = new List<TerrainOpenLot>();
            for (int i = 0; i < world.Surfaces.Count; i++)
            {
                var s = world.Surfaces[i];
                if (!string.Equals(s.Tag, ParkingTag, StringComparison.Ordinal) || s.Polygon.Length < 3) continue;
                lots.Add(new TerrainOpenLot { Surface = i, Label = s.Label, Centre = (s.Min + s.Max) * 0.5f, Bays = BaysOf(s.Polygon) });
            }
            return lots.ToArray();
        }

        /// <summary>The bays of the lot <paramref name="polygon"/> (see the type).</summary>
        public static TerrainBay[] BaysOf(Vector2[] polygon)
        {
            int n = polygon.Length;
            if (n > 1 && polygon[0] == polygon[n - 1]) n--;   // a closed ring
            int longest = 0; float best = -1f;
            for (int i = 0; i < n; i++)
            {
                float l = Vector2.DistanceSquared(polygon[i], polygon[(i + 1) % n]);
                if (l > best + 1e-4f) { best = l; longest = i; }
            }
            var a = polygon[longest];
            var u = Vector2.Normalize(polygon[(longest + 1) % n] - a);
            var v = new Vector2(-u.Y, u.X);
            var centroid = Vector2.Zero;
            for (int i = 0; i < n; i++) centroid += polygon[i];
            centroid /= n;
            if (Vector2.Dot(centroid - a, v) < 0f) v = -v;   // v points INTO the lot from its longest edge
            float u0 = float.MaxValue, u1 = float.MinValue, v1 = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                var d = polygon[i] - a;
                u0 = MathF.Min(u0, Vector2.Dot(d, u)); u1 = MathF.Max(u1, Vector2.Dot(d, u)); v1 = MathF.Max(v1, Vector2.Dot(d, v));
            }
            var bays = new List<TerrainBay>();
            // ⭐ the strip pattern across the lot: [bay row, faces back toward the edge] [aisle] [bay row, faces away] then again — every bay row touches an aisle
            float at = 0f;
            for (int row = 0; at + BayDepth <= v1 + 1e-3f; row++)
            {
                bool before = row % 2 == 0;   // a row BEFORE its aisle (toward the longest edge) or after it
                float mid = at + BayDepth * 0.5f;
                var axis = before ? -v : v;   // nose in: from the aisle into the bay
                float aisleMid = before ? at + BayDepth + AisleWidth * 0.5f : at - AisleWidth * 0.5f;
                if (before && at + BayDepth + AisleWidth > v1 + 1e-3f) break;   // no room for its aisle: no car could reach it
                for (float x = u0; x + BayWidth <= u1 + 1e-3f; x += BayWidth)
                {
                    var c = a + u * (x + BayWidth * 0.5f) + v * mid;
                    if (!Inside(polygon, c, u, v)) continue;
                    bays.Add(new TerrainBay(c, axis, a + u * (x + BayWidth * 0.5f) + v * aisleMid));
                }
                at += before ? BayDepth + AisleWidth : BayDepth;
            }
            return bays.ToArray();
        }

        private static bool Inside(Vector2[] polygon, Vector2 c, Vector2 u, Vector2 v)
        {
            float hw = BayWidth * 0.5f - 0.01f, hd = BayDepth * 0.5f - 0.01f;
            return PolygonMath.Contains(polygon, c + u * hw + v * hd) && PolygonMath.Contains(polygon, c - u * hw + v * hd)
                && PolygonMath.Contains(polygon, c + u * hw - v * hd) && PolygonMath.Contains(polygon, c - u * hw - v * hd);
        }
    }
}
