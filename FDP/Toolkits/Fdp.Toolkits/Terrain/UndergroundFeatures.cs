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

        /// <summary>One corridor box: centreline <paramref name="A"/>→<paramref name="B"/>, <paramref name="Width"/> (clear), floor, headroom, which ends have a wall, its label; <paramref name="DoorA"/> &gt; 0 = a DOOR of that width (open, 2.1 m) in the wall at A (a room's doorway); <paramref name="Mouths"/> overrides the open ends' mouths (x, y, extra radius); <paramref name="Bare"/> = no walls at all (a STEP in the trench's own wall: a floor and a volume, so the V's flank is cut over it, nothing stands above the ground).</summary>
        internal readonly record struct CorridorSeg(Vector2 A, Vector2 B, float Width, float FloorZ, float Headroom, bool WallA, bool WallB, string Label, float DoorA = 0f, IReadOnlyList<Vector3>? Mouths = null, bool Bare = false);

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
            var walls = new JsonArray();
            if (!s.Bare) { walls.Add(Wall(0, 0, len, 0)); walls.Add(Wall(len, s.Width, 0, s.Width)); }
            if (s.WallA)
            {
                var wa = Wall(0, s.Width, 0, 0);
                if (s.DoorA > 0f) wa["openings"] = new JsonArray(new JsonObject { ["kind"] = "door", ["at"] = Round((s.Width - s.DoorA) * 0.5f), ["width"] = Round(s.DoorA), ["doorId"] = "d", ["initial"] = "open", ["headZ"] = Round(s.Headroom) });
                walls.Add(wa);
            }
            if (s.WallB) walls.Add(Wall(len, 0, len, s.Width));
            var template = new JsonObject
            {
                ["name"] = s.Label, ["material"] = CorridorMaterial, ["roof"] = "none",
                ["footprint"] = new JsonArray(P(0, 0), P(len, 0), P(len, s.Width), P(0, s.Width)),
                ["storeys"] = new JsonArray(new JsonObject { ["height"] = Round(s.Headroom), ["walls"] = walls }),
            };
            var mouths = new JsonArray();
            if (s.Mouths != null) foreach (var m in s.Mouths) mouths.Add(new JsonArray(Round(m.X), Round(m.Y), Round(m.Z)));
            else
            {
                if (!s.WallA) mouths.Add(new JsonArray(Round(s.A.X), Round(s.A.Y), Round(MouthRamp(s.Width, s.Headroom))));
                if (!s.WallB) mouths.Add(new JsonArray(Round(s.B.X), Round(s.B.Y), Round(MouthRamp(s.Width, s.Headroom))));
            }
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

        /// <summary>The side dugout's measures (m): the passage's CLEAR width and the length of each of its four stepped boxes; the room's clear width (along the trench) and length (away from it); the steps down from the boards (two 0.35 m, then 0.3 m ones: each under the infantry navmesh's 0.4 m climb).</summary>
        public const float DugoutPassageWidth = 1.0f, DugoutBoxLength = 0.5f, DugoutRoomWidth = 4.0f, DugoutRoomLength = 3.0f;

        /// <summary>
        /// ⭐⭐ <c>CE-3602</c> (underground stage B2; 📄 DESIGN_Buried_Buildings_And_Moving_Rooms §6 AS BUILT) — the SIDE DUGOUT, rebuilt as BURIED corridor buildings (no carve, no thin roof): <paramref name="at"/> is a point ON a trench's line, <paramref name="headingDeg"/> the side it goes (compass, 0 = north).
        /// From the boards' edge: a chain of four 0.5 m boxes stepping down from the boards (natural −1.5) to −1.85, −2.2 (the MOUTH: 2.1 m under a lintel at −0.1), −2.5, −2.8, then the ROOM 4 × 3 m, floor −3.1, ceiling −1.0 (1 m of earth over), <c>log-earth</c> walls, a DOOR (open) in its trench-side wall.
        /// The ground over and around is untouched — the trench's V wall is cut where a box's band meets it (stage A's ground clip). Heights relative to the natural ground AT <paramref name="at"/>.
        /// </summary>
        private static IReadOnlyList<JsonObject> SideDugout(string key, Vector2 at, float headingDeg, TerrainWorld baseWorld, string where)
        {
            float a = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));
            float ground = baseWorld.GroundHeightAt(at.X, at.Y), boards = ground - DitchPresets.BoardDepth, h = TerrainBuildingExpander.PassableHeadroom;
            float u0 = DitchPresets.BoardWidth * 0.5f;
            var mouth = new Vector3(at.X + dir.X * u0, at.Y + dir.Y * u0, 1.0f);   // the passage's cover is waived within 3 m of where the boards end (MouthLength 2 + 1)
            var floors = new[] { boards - 0.35f, boards - 0.70f, ground - 2.5f, ground - 2.8f };
            var parts = new List<JsonObject>();
            for (int i = 0; i < floors.Length; i++)   // the first box is a bare STEP in the V's flank (its top is above the ground: no walls to stand over the rim); the rest are walled
                parts.Add(Corridor(new CorridorSeg(at + dir * (u0 + i * DugoutBoxLength), at + dir * (u0 + (i + 1) * DugoutBoxLength), DugoutPassageWidth, Round(floors[i]), h, false, false, key + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), 0f, new[] { mouth }, Bare: i == 0)));
            float r0 = u0 + floors.Length * DugoutBoxLength;
            parts.Add(Corridor(new CorridorSeg(at + dir * r0, at + dir * (r0 + DugoutRoomLength + CorridorWallThickness), DugoutRoomWidth, Round(ground - 3.1f), h, true, true, key + "/room", DugoutPassageWidth, Array.Empty<Vector3>())));
            return parts;
        }
    }
}
