using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-3601 / CE-3602</c> (underground stage B; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §3, §6) — the CORRIDOR: a one-storey, one-room building template generated along a segment (rotated to its heading, two long
    /// walls, an end wall only where the end is under the ground) and placed as a BURIED building (<c>"buried": true</c>, an explicit floor, <c>mouths</c> = its open ends). A tunnel is a polyline of such corridors, the side dugout a stepped chain of them
    /// ending in a room; ⛔ no new piece kind — the volume per storey, the ground rule and the cut are stage A's.
    /// </summary>
    public static partial class FeatureExpander
    {
        /// <summary>The Ground-feature templates of a tunnel: <c>tunnel-infantry</c> / <c>tunnel-vehicle</c>, with an optional suffix <c>-open</c> (both ends open: a trench face or a pit), <c>-open-a</c> / <c>-open-b</c> (the first / last point's end).</summary>
        public const string TunnelPrefix = "tunnel-";

        /// <summary>The infantry tunnel (1.2 m clear × 2.1 m: the 2.1 m is <see cref="TerrainBuildingExpander.PassableHeadroom"/>, CE-3700) and the vehicle tunnel (4.2 m clear × 3.5 m: the vehicle navmesh layer's agent radius is 1.8 m and a 4.0 m clear tunnel measured NO route (erosion by cells), 4.2 m routes). The widths are CLEAR; the footprint is wider by the walls' thickness (walls are centred on its edges).</summary>
        public const float InfantryTunnelWidth = 1.2f, VehicleTunnelWidth = 4.2f, VehicleTunnelHeight = 3.5f, CorridorWallThickness = 0.3f;

        /// <summary>The material of a corridor's walls.</summary>
        public const string CorridorMaterial = "log-earth";

        /// <summary>One corridor box: centreline <paramref name="A"/>→<paramref name="B"/>, <paramref name="Width"/>, floor, headroom, which ends have a wall, its label.</summary>
        internal readonly record struct CorridorSeg(Vector2 A, Vector2 B, float Width, float FloorZ, float Headroom, bool WallA, bool WallB, string Label);

        /// <summary>⭐ How far beyond <see cref="TerrainBuildingExpander.MouthLength"/> an OPEN end's earth cover is not demanded: the bank that rises from the pit's or trench's floor to the cover over the ceiling at 45° (half the width + the headroom + the cover).</summary>
        internal static float MouthRamp(float footprintWidth, float headroom) => footprintWidth * 0.5f + headroom + TerrainBuildingExpander.MinEarthCover;

        /// <summary>The building feature of one corridor (a point feature + inline template), its open ends listed as <c>mouths</c>.</summary>
        internal static JsonObject Corridor(CorridorSeg s)
        {
            float clear = s.Width; s = s with { Width = clear + CorridorWallThickness };
            var d = s.B - s.A; float len = d.Length();
            if (len < 0.05f) throw new ArgumentException($"[Terrain] corridor '{s.Label}' has no length.");
            d /= len; var perp = new Vector2(-d.Y, d.X);
            float rot = MathF.Atan2(d.Y, d.X) * 180f / MathF.PI;
            var origin = s.A - perp * (s.Width * 0.5f);
            var walls = new JsonArray
            {
                Wall(0, 0, len, 0), Wall(len, s.Width, 0, s.Width),
            };
            if (s.WallA) walls.Add(Wall(0, s.Width, 0, 0));
            if (s.WallB) walls.Add(Wall(len, 0, len, s.Width));
            var template = new JsonObject
            {
                ["name"] = s.Label, ["material"] = CorridorMaterial, ["roof"] = "none",
                ["footprint"] = new JsonArray(P(0, 0), P(len, 0), P(len, s.Width), P(0, s.Width)),
                ["storeys"] = new JsonArray(new JsonObject { ["height"] = Round(s.Headroom), ["walls"] = walls }),
            };
            var mouths = new JsonArray();
            if (!s.WallA) mouths.Add(new JsonArray(Round(s.A.X), Round(s.A.Y), Round(MouthRamp(s.Width, s.Headroom))));
            if (!s.WallB) mouths.Add(new JsonArray(Round(s.B.X), Round(s.B.Y), Round(MouthRamp(s.Width, s.Headroom))));
            return Feature(new JsonObject { ["kind"] = "building", ["label"] = s.Label, ["name"] = "", ["baseZ"] = Round(s.FloorZ), ["buried"] = true, ["rotation"] = Round(rot), ["mouths"] = mouths, ["building"] = template },
                           new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(origin.X), Round(origin.Y)) });

            JsonObject Wall(float x0, float y0, float x1, float y1) => new() { ["from"] = P(x0, y0), ["to"] = P(x1, y1), ["thickness"] = CorridorWallThickness };
            static JsonArray P(float x, float y) => new(Round(x), Round(y));
        }

        /// <summary>
        /// ⭐ <c>CE-3601</c> (B1) — a TUNNEL along <paramref name="points"/>: Ground template <c>tunnel-infantry</c> (1.2 × 2.1 m) or <c>tunnel-vehicle</c> (4.2 m clear × 3.5 m); <paramref name="pad"/> = how far its CEILING lies under the LOWEST ground along the
        /// line (default <see cref="TerrainBuildingExpander.MinEarthCover"/>, 1 m). One floor for the whole line. Each end whose natural ground is above the ceiling (it is under the ground) gets an END WALL; an end that meets air (the ground at it at or
        /// below the ceiling: a hillside, a pit) stays OPEN, and the suffixes <c>-open</c> / <c>-open-a</c> / <c>-open-b</c> force one open (a trench face is carved by a ground shape the expander cannot see). Straight segments, one corridor each,
        /// end to end: a bend is two boxes meeting at a corner (no junction piece yet: the outer corner is earth).
        /// </summary>
        private static IReadOnlyList<JsonObject> Tunnel(string key, string template, IReadOnlyList<Vector2> points, float pad, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a tunnel needs at least two points (got {points.Count}).");
            string spec = template.Substring(TunnelPrefix.Length);
            bool openA = false, openB = false;
            foreach (var suffix in new[] { "-open-a", "-open-b", "-open" })
                if (spec.EndsWith(suffix, StringComparison.Ordinal)) { spec = spec.Substring(0, spec.Length - suffix.Length); openA = suffix != "-open-b"; openB = suffix != "-open-a"; break; }
            float width, headroom;
            if (spec == "infantry") { width = InfantryTunnelWidth; headroom = TerrainBuildingExpander.PassableHeadroom; }
            else if (spec == "vehicle") { width = VehicleTunnelWidth; headroom = VehicleTunnelHeight; }
            else throw new ArgumentException($"[Terrain] {where}: tunnel preset '{spec}' is infantry or vehicle.");
            float lowest = float.PositiveInfinity;
            for (int i = 0; i + 1 < points.Count; i++)
            {
                var d = points[i + 1] - points[i]; float segLen = d.Length(); if (segLen < 1e-3f) continue; d /= segLen;
                var n = new Vector2(-d.Y, d.X) * (width * 0.5f);
                // the mouth zone (MouthLength + the bank's ramp) of each END of the line is not measured: a tunnel meeting a pit or a trench is sized by the ground it lies UNDER, never by the air it opens into
                float trim = TerrainBuildingExpander.MouthLength + MouthRamp(width + CorridorWallThickness, headroom);
                var a = points[i] + d * (i == 0 ? MathF.Min(trim, segLen * 0.5f) : 0f);
                var b = points[i + 1] - d * (i + 2 == points.Count ? MathF.Min(trim, segLen * 0.5f) : 0f);
                lowest = MathF.Min(lowest, baseWorld.Height?.LowestUnder(new[] { a - n, b - n, b + n, a + n }) ?? baseWorld.GroundZ);
            }
            float cover = pad > 0f ? pad : TerrainBuildingExpander.MinEarthCover;
            float ceiling = lowest - cover, floor = Round(ceiling - headroom);
            bool EndUnder(Vector2 p) => baseWorld.GroundHeightAt(p.X, p.Y) > ceiling + 1e-3f;
            var parts = new List<JsonObject>();
            for (int i = 0; i + 1 < points.Count; i++)
            {
                bool wallA = i == 0 ? EndUnder(points[0]) && !openA : false, wallB = i + 2 == points.Count ? EndUnder(points[^1]) && !openB : false;
                parts.Add(Corridor(new CorridorSeg(points[i], points[i + 1], width, floor, headroom, wallA, wallB, key + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture))));
            }
            return parts;
        }
    }
}
