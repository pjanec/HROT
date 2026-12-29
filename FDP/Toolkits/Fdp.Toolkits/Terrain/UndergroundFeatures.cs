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
        /// <summary>The Ground-feature templates of a tunnel: <c>tunnel-infantry</c> / <c>tunnel-vehicle</c>, with an optional suffix <c>-open</c> (both ends open: a trench face or a pit), <c>-open-a</c> / <c>-open-b</c> (the first / last point's end); ⭐ CE-3722 an infantry tunnel also <c>-shaft</c> (= <c>-shaft-b</c>, the last point's end) / <c>-shaft-a</c>: that end rises in a ladder shaft to the ground (after an <c>-open-*</c> suffix for the other end).</summary>
        public const string TunnelPrefix = "tunnel-";

        /// <summary>The infantry tunnel (1.2 m clear × 2.1 m: the 2.1 m is <see cref="TerrainBuildingExpander.PassableHeadroom"/>, CE-3700) and the vehicle tunnel (4.2 m clear × 3.5 m: the vehicle navmesh layer's agent radius is 1.8 m and a 4.0 m clear tunnel measured NO route (erosion by cells), 4.2 m routes). The widths are CLEAR; the footprint is wider by the walls' thickness (walls are centred on its edges).</summary>
        public const float InfantryTunnelWidth = 1.2f, VehicleTunnelWidth = 4.2f, VehicleTunnelHeight = 3.5f, CorridorWallThickness = 0.3f;

        /// <summary>⭐ CE-3703 — the sharpest turn a tunnel takes at one point (radians, 90°): a sharper corner's mitre reaches far down its legs; round it with a second point.</summary>
        public const float MaxTunnelTurn = MathF.PI * 0.5f;

        /// <summary>The material of a corridor's walls.</summary>
        public const string CorridorMaterial = "log-earth";

        /// <summary>One corridor box: centreline <paramref name="A"/>→<paramref name="B"/>, <paramref name="Width"/> (clear), floor, headroom, which ends have a wall, its label; <paramref name="DoorA"/> &gt; 0 = a DOOR of that width (open, 2.1 m) in the wall at A (a room's doorway); <paramref name="Mouths"/> overrides the open ends' mouths (x, y, extra radius); <paramref name="Bare"/> = no walls at all (a STEP in the trench's own wall: a floor and a volume, so the V's flank is cut over it, nothing stands above the ground); <paramref name="TurnA"/> / <paramref name="TurnB"/> = the signed turn (radians, + = left) of the line at A / B: the end is MITRED on the bisector (CE-3703), so two legs meet with no overlap, no gap and no wall across the passage.</summary>
        internal readonly record struct CorridorSeg(Vector2 A, Vector2 B, float Width, float FloorZ, float Headroom, bool WallA, bool WallB, string Label, float DoorA = 0f, IReadOnlyList<Vector3>? Mouths = null, bool Bare = false, float TurnA = 0f, float TurnB = 0f);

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
            // ⭐ CE-3703 — a mitred end: x at lateral offset o (from the centreline, + = left) is o·tan(turn/2) in from a square end at A, out at B
            float ta = MathF.Tan(s.TurnA * 0.5f), tb = MathF.Tan(s.TurnB * 0.5f), hw = s.Width * 0.5f;
            float xa0 = -hw * ta, xaW = hw * ta, xb0 = len + hw * tb, xbW = len - hw * tb;
            if (MathF.Min(xb0 - xa0, xbW - xaW) < 0.05f) throw new ArgumentException(FormattableString.Invariant($"[Terrain] corridor '{s.Label}' is too short for its bends ({len:0.##} m)."));
            var walls = new JsonArray();
            if (!s.Bare) { walls.Add(Wall(xa0, 0, xb0, 0)); walls.Add(Wall(xbW, s.Width, xaW, s.Width)); }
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
                ["footprint"] = new JsonArray(P(xa0, 0), P(xb0, 0), P(xbW, s.Width), P(xaW, s.Width)),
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
        /// end to end, MITRED at each bend on its bisector (CE-3703; at most <see cref="MaxTunnelTurn"/> per point).
        /// </summary>
        private static IReadOnlyList<JsonObject> Tunnel(string key, string template, IReadOnlyList<Vector2> points, float pad, TerrainWorld baseWorld, string where,
                                                        IReadOnlyList<IReadOnlyList<Vector2>>? trenches = null)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a tunnel needs at least two points (got {points.Count}).");
            string spec = template.Substring(TunnelPrefix.Length);
            bool openA = false, openB = false, shaftA = false, shaftB = false;
            // ⭐ CE-3722 (DESIGN_Link_Traversal §4a, §5) — "-shaft" / "-shaft-b" (the last point's end) or "-shaft-a" (the first): that end rises in a SHAFT with a LADDER up to the ground
            foreach (var suffix in new[] { "-shaft-a", "-shaft-b", "-shaft" })
                if (spec.EndsWith(suffix, StringComparison.Ordinal)) { spec = spec.Substring(0, spec.Length - suffix.Length); shaftA = suffix == "-shaft-a"; shaftB = !shaftA; break; }
            foreach (var suffix in new[] { "-open-a", "-open-b", "-open" })
                if (spec.EndsWith(suffix, StringComparison.Ordinal)) { spec = spec.Substring(0, spec.Length - suffix.Length); openA = suffix != "-open-b"; openB = suffix != "-open-a"; break; }
            float width, headroom;
            if (spec == "infantry") { width = InfantryTunnelWidth; headroom = TerrainBuildingExpander.PassableHeadroom; }
            else if (spec == "vehicle") { width = VehicleTunnelWidth; headroom = VehicleTunnelHeight; }
            else throw new ArgumentException($"[Terrain] {where}: tunnel preset '{spec}' is infantry or vehicle.");
            if ((shaftA || shaftB) && spec != "infantry") throw new ArgumentException($"[Terrain] {where}: a ladder shaft ends an INFANTRY tunnel only (a vehicle does not climb a ladder).");
            if ((shaftA && openA) || (shaftB && openB)) throw new ArgumentException($"[Terrain] {where}: a tunnel end is open or a shaft, not both.");
            float lowest = float.PositiveInfinity;
            for (int i = 0; i + 1 < points.Count; i++)
            {
                var d = points[i + 1] - points[i]; float segLen = d.Length(); if (segLen < 1e-3f) continue; d /= segLen;
                var n = new Vector2(-d.Y, d.X) * (width * 0.5f);
                // the mouth zone (MouthLength + the bank's ramp) of each END of the line is not measured: a tunnel meeting a pit or a trench is sized by the ground it lies UNDER, never by the air it opens into
                float trim = TerrainBuildingExpander.MouthLength + MouthRamp(width + CorridorWallThickness, headroom);
                var a = points[i] + d * (i == 0 ? MathF.Min(trim, segLen * 0.5f) : 0f);
                var b = points[i + 1] - d * (i + 2 == points.Count ? MathF.Min(trim, segLen * 0.5f) : 0f);
                lowest = MathF.Min(lowest, baseWorld.LowestGroundUnder(new[] { a - n, b - n, b + n, a + n }));
            }
            float cover = pad > 0f ? pad : TerrainBuildingExpander.MinEarthCover;
            float ceiling = lowest - cover, floor = Round(ceiling - headroom);
            bool EndUnder(Vector2 p) => baseWorld.GroundHeightAt(p.X, p.Y) > ceiling + 1e-3f;
            // ⭐ CE-3703 — the turn at each inner point: the two legs are mitred on its bisector (a square-ended box per leg put one leg's wall across the other's passage)
            var turn = new float[points.Count];
            for (int i = 1; i + 1 < points.Count; i++)
            {
                var d0 = Vector2.Normalize(points[i] - points[i - 1]); var d1 = Vector2.Normalize(points[i + 1] - points[i]);
                turn[i] = MathF.Atan2(d0.X * d1.Y - d0.Y * d1.X, Vector2.Dot(d0, d1));
                if (MathF.Abs(turn[i]) > MaxTunnelTurn + 1e-3f)
                    throw new ArgumentException(FormattableString.Invariant($"[Terrain] {where}: a tunnel turns at most {MaxTunnelTurn * 180f / MathF.PI:0}° at a point (point {i} turns {MathF.Abs(turn[i]) * 180f / MathF.PI:0}°) — add a point to round the corner."));
            }
            var parts = new List<JsonObject>();
            // ⭐ CE-6598 — an INFANTRY end inside a V trench opens at the trench's BOARDS: steps down from them to the tunnel's floor, and the tunnel starts at their foot
            var from = points[0]; var to = points[^1];
            bool boardsA = spec == "infantry" && !shaftA && TrenchSteps(parts, key + "/steps-a", ref from, points[1], floor, width, headroom, baseWorld, trenches, where);
            bool boardsB = spec == "infantry" && !shaftB && TrenchSteps(parts, key + "/steps-b", ref to, points[^2], floor, width, headroom, baseWorld, trenches, where);
            for (int i = 0; i + 1 < points.Count; i++)
            {
                bool wallA = i == 0 ? EndUnder(points[0]) && !openA && !shaftA && !boardsA : false, wallB = i + 2 == points.Count ? EndUnder(points[^1]) && !openB && !shaftB && !boardsB : false;
                parts.Add(Corridor(new CorridorSeg(i == 0 ? from : points[i], i + 2 == points.Count ? to : points[i + 1], width, floor, headroom, wallA, wallB, key + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), TurnA: turn[i], TurnB: turn[i + 1])));
            }
            if (shaftA) parts.Add(Shaft(key + "/shaft-a", points[0], Vector2.Normalize(points[0] - points[1]), floor, baseWorld));
            if (shaftB) parts.Add(Shaft(key + "/shaft-b", points[^1], Vector2.Normalize(points[^1] - points[^2]), floor, baseWorld));
            return parts;
        }

        /// <summary>The height of one step from a trench's boards down to a tunnel floor (m; the infantry navmesh climbs 0.4) and its tread (m).</summary>
        public const float TrenchStepRise = 0.35f, TrenchStepTread = 0.5f;

        /// <summary>
        /// ⭐⭐ <c>CE-6598</c> (📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §3.1) — <paramref name="end"/> (a tunnel's end, going on toward <paramref name="next"/>) inside a V trench: stepped boxes
        /// (the side dugout's shape) go from the edge of the BOARD floor down to <paramref name="floor"/>, and <paramref name="end"/> moves to their foot. The stairs begin where the tunnel's line leaves the boards — across
        /// the trench at their edge, along it past their end. False (nothing changed) when the end is in no trench, or the boards are not above the floor.
        /// </summary>
        private static bool TrenchSteps(List<JsonObject> parts, string label, ref Vector2 end, Vector2 next, float floor, float width, float headroom, TerrainWorld baseWorld,
                                        IReadOnlyList<IReadOnlyList<Vector2>>? trenches, string where)
        {
            var line = TrenchAt(end, baseWorld, trenches, out bool carved);
            if (line == null) return false;
            var dir = next - end; float len = dir.Length(); if (len < 1e-3f) return false;
            dir /= len;
            float u = 0f;
            while (u < len && OnBoards(line, end + dir * u)) u += 0.05f;
            var top = end + dir * u;
            float boards = carved ? FightingPositions.BoardZ(baseWorld, end) : baseWorld.GroundHeightAt(end.X, end.Y) - DitchPresets.BoardDepth;
            float rise = boards - floor;
            if (rise < TrenchStepRise) return false;
            int n = (int)MathF.Ceiling(rise / TrenchStepRise) - 1;   // the last drop is onto the tunnel's own floor
            if (u + n * TrenchStepTread + 0.5f > len)
                throw new ArgumentException(FormattableString.Invariant($"[Terrain] {where}: the tunnel is too short to step {rise:0.#} m down from the trench's boards — run it at least {u + n * TrenchStepTread + 0.5f:0.#} m into the bank."));
            var mouth = new Vector3(top.X, top.Y, MouthRamp(width + CorridorWallThickness, headroom));
            float prev = boards;
            for (int i = 0; i < n; i++)
            {
                float step = Round(boards - rise * (i + 1) / (n + 1)), ceiling = MathF.Max(prev, step) + headroom;
                var a = top + dir * (i * TrenchStepTread);
                bool bare = ceiling > baseWorld.GroundHeightAt(a.X, a.Y) - 0.05f;   // over the ground: a step in the open cut, no walls to stand above it
                parts.Add(Corridor(new CorridorSeg(a, a + dir * TrenchStepTread, width, step, ceiling - step, false, false, label + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), 0f, new[] { mouth }, Bare: bare)));
                prev = step;
            }
            end = top + dir * (n * TrenchStepTread);
            return true;
        }

        /// <summary>The trench <paramref name="p"/> stands in (within <see cref="GroundShapes.VHalfWidth"/> of its line): one of the composition's (<paramref name="trenches"/>) or the base world's carved V
        /// (<paramref name="carved"/>); null when none.</summary>
        private static IReadOnlyList<Vector2>? TrenchAt(Vector2 p, TerrainWorld baseWorld, IReadOnlyList<IReadOnlyList<Vector2>>? trenches, out bool carved)
        {
            carved = false;
            if (trenches != null)
                foreach (var t in trenches)
                    if (DistanceTo(t, p) <= GroundShapes.VHalfWidth) return t;
            foreach (var shape in baseWorld.GroundShapes)
                if (shape.Mode == GroundShapeMode.V && shape.Polygon.Length >= 2 && DistanceTo(shape.Polygon, p) <= GroundShapes.VHalfWidth) { carved = true; return shape.Polygon; }
            return null;
        }

        /// <summary>Is <paramref name="p"/> over the board floor of the trench <paramref name="line"/>: within half a board of one of its segments, between the segment's ends (the boards stop at the line's ends).</summary>
        private static bool OnBoards(IReadOnlyList<Vector2> line, Vector2 p)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i]; var d = line[i + 1] - a; float len = d.Length(); if (len < 1e-3f) continue;
                d /= len;
                float along = Vector2.Dot(p - a, d);
                if (along >= -0.01f && along <= len + 0.01f && MathF.Abs(Vector2.Dot(p - a, new Vector2(-d.Y, d.X))) <= DitchPresets.BoardWidth * 0.5f) return true;
            }
            return false;
        }

        private static float DistanceTo(IReadOnlyList<Vector2> line, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i]; var d = line[i + 1] - a; float len = d.Length(); if (len < 1e-3f) continue;
                d /= len;
                best = MathF.Min(best, Vector2.Distance(p, a + d * Math.Clamp(Vector2.Dot(p - a, d), 0f, len)));
            }
            return best;
        }

        /// <summary>⭐ CE-3722 — the ladder shaft's CLEAR size (m, square): room at its foot for the 0.6 m stand-off and a man turning off the tunnel.</summary>
        public const float ShaftClear = 1.5f;

        /// <summary>
        /// ⭐ <c>CE-3722</c> (DESIGN_Link_Traversal §4a A, §5) — the SHAFT at a tunnel's end <paramref name="end"/>, going on along <paramref name="dir"/>: one corridor box <see cref="ShaftClear"/> square, no wall toward the tunnel, its floor the tunnel's
        /// and its ceiling the HIGHEST ground under it and at the ladder's top (so the buried volume reaches the ground and the ground there is no floor: the hole is open to the sky, stage A's rule), its earth-cover rule waived (it is the mouth).
        /// A TEMPLATE LADDER (<see cref="Fdp.Toolkit.Navigation.LadderLinks"/>) on its far wall's middle, the climber facing it: the foot 0.6 m in on the shaft's floor, the top 0.6 m out on the ground beyond.
        /// ⚠ On a slope the top is the highest of that ground: where the ground beyond is lower, the link's top hangs over it.
        /// </summary>
        private static JsonObject Shaft(string label, Vector2 end, Vector2 dir, float floor, TerrainWorld baseWorld)
        {
            float wide = ShaftClear + CorridorWallThickness, len = ShaftClear + CorridorWallThickness * 0.5f;   // walls centred on the footprint's edges; the far wall's inner face ShaftClear from the tunnel's end
            var perp = new Vector2(-dir.Y, dir.X);
            var top = end + dir * (len + Fdp.Toolkit.Navigation.LadderLinks.StandOffM);
            float rim = MathF.Max(HighestUnder(baseWorld, end - perp * (wide * 0.5f), dir, perp, len, wide), baseWorld.GroundHeightAt(top.X, top.Y));
            var centre = end + dir * (len * 0.5f);
            var feature = Corridor(new CorridorSeg(end, end + dir * len, ShaftClear, floor, Round(rim - floor), false, true, label, 0f, new[] { new Vector3(centre.X, centre.Y, wide) }));
            var building = (JsonObject)feature["properties"]!["building"]!;
            building["ladders"] = new JsonArray(new JsonObject { ["at"] = new JsonArray(Round(len), Round(wide * 0.5f)), ["facing"] = 0, ["from"] = 0, ["to"] = "roof" });
            return feature;
        }

        /// <summary>The side dugout's measures (m): the passage's CLEAR width and the length of each stepped box past the doorway; the room's clear width (along the trench) and length (away from it).
        /// ⭐ CE-3706 — the passage is 1.2 m (was 1.0): after the navmesh's 0.3 m agent erosion a 1.0 m passage keeps ~0.4 m, and on a trench DIAGONAL to the grid its walls rasterise as a voxel
        /// staircase that shut it (📐 no route past the doorway at 10° / 33°); 1.2 m routes at every heading — the same rule as the underground post's stair (<see cref="PostStairWidth"/>, CE-3707).</summary>
        public const float DugoutPassageWidth = 1.2f, DugoutBoxLength = 0.5f, DugoutRoomWidth = 4.0f, DugoutRoomLength = 3.0f;

        /// <summary>
        /// ⭐⭐ <c>CE-3602</c> (underground stage B2; 📄 DESIGN_Buried_Buildings_And_Moving_Rooms §6.1 AS BUILT) — the SIDE DUGOUT, rebuilt as BURIED corridor buildings (no carve, no thin roof): <paramref name="at"/> is a point ON a trench's line, <paramref name="headingDeg"/> the side it goes (compass, 0 = north).
        /// From the boards' edge (natural −1.5): two 0.35 m steps down IN THE NOTCH cut in the V's wall (open to the sky: −1.85, then −2.2), the DOORWAY at the V's top edge (floor −2.2, the earth's lintel at −0.1), three 0.3 m steps down inside (−2.5, −2.8, −3.1), then the ROOM 4 × 3 m,
        /// floor −3.1, ceiling −1.0 (1 m of earth over), <c>log-earth</c> walls, a DOOR (open) in its trench-side wall. ⭐ CE-3704 — every box's ceiling is 2.1 m over the HIGHER of its own floor and the previous box's: a man stepping DOWN under a ceiling has
        /// it over the step he comes from (📐 measured: a −1.85 step straight under the −0.1 lintel left 1.75 m, and the navmesh joined the two only at lucky voxel heights). The ground over and around is untouched; heights relative to the natural ground AT <paramref name="at"/>.
        /// </summary>
        private static IReadOnlyList<JsonObject> SideDugout(string key, Vector2 at, float headingDeg, TerrainWorld baseWorld, string where)
        {
            float a = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));
            float ground = baseWorld.GroundHeightAt(at.X, at.Y), boards = ground - DitchPresets.BoardDepth, h = TerrainBuildingExpander.PassableHeadroom;
            float u0 = DitchPresets.BoardWidth * 0.5f, tread = (GroundShapes.VHalfWidth - u0) * 0.5f;
            var mouth = new Vector3(at.X + dir.X * u0, at.Y + dir.Y * u0, 1.0f);   // the passage's cover is waived within 3 m of where the boards end (MouthLength 2 + 1)
            var boxes = new (float Len, float Floor)[]
            {
                (tread, boards - 0.35f), (tread, boards - 0.70f),                       // the two steps in the V's notch, open to the sky
                (DugoutBoxLength, ground - 2.2f),                                       // the DOORWAY: 2.1 m under the lintel at −0.1
                (DugoutBoxLength, ground - 2.5f), (DugoutBoxLength, ground - 2.8f), (DugoutBoxLength, ground - 3.1f),   // down inside; the last at the room's floor, so its door is crossed level
            };
            var parts = new List<JsonObject>();
            float u = u0, prev = boards;
            for (int i = 0; i < boxes.Length; i++)
            {
                float floor = Round(boxes[i].Floor), ceiling = MathF.Max(prev, floor) + h;
                bool bare = ceiling > ground - 0.05f;   // its top above the ground: a step in the open notch, no walls to stand over the rim
                parts.Add(Corridor(new CorridorSeg(at + dir * u, at + dir * (u + boxes[i].Len), DugoutPassageWidth, floor, ceiling - floor, false, false, key + "/" + i.ToString(System.Globalization.CultureInfo.InvariantCulture), 0f, new[] { mouth }, Bare: bare)));
                u += boxes[i].Len; prev = floor;
            }
            parts.Add(Corridor(new CorridorSeg(at + dir * u, at + dir * (u + DugoutRoomLength + CorridorWallThickness), DugoutRoomWidth, Round(ground - 3.1f), h, true, true, key + "/room", DugoutPassageWidth, Array.Empty<Vector3>())));
            return parts;
        }

        /// <summary>⭐ CE-3603 — the underground post's Ground templates: <c>underground-post</c> (a straight shaft) and <c>underground-post-zigzag</c> (two flights and a landing at half height: half the length).</summary>
        public const string UndergroundPostTemplate = "underground-post", UndergroundPostZigzag = "underground-post-zigzag";

        /// <summary>⭐ CE-3603 — the entrance's measures (m, °): the stair's slope (under the 45° people limit), the landing at its foot and at its top, the entrance's CLEAR width, the hut's storey and the step up into it.</summary>
        public const float PostStairSlopeDeg = 35f, PostFootLanding = 1.2f, PostTopLanding = 1.2f, PostEntranceWidth = 2.7f, PostHutHeight = 2.4f, PostHutStep = 0.15f;

        /// <summary>⭐ CE-3707 — the stair width (m): 1.2, as the tunnel's clear width. 📐 Measured: a 1.0 m stair between the hut floor's ledges had no route at (33.55, 41.2) on 2.05 m ground (it keeps ~0.4 m after the navmesh's 0.3 m agent erosion); 1.2 m routes at every tested position off a tile seam (a seam is CE-3709).</summary>
        public const float PostStairWidth = 1.2f;

        /// <summary>
        /// ⭐⭐ <c>CE-3603</c> (underground stage B3; 📄 DESIGN_Buried_Buildings_And_Moving_Rooms §6.2) — the UNDERGROUND POST centred on <paramref name="at"/>, its entrance toward <paramref name="headingDeg"/> (compass, 0 = north): ① the
        /// <see cref="UndergroundPostTemplate"/> template (two buried storeys), its upper ceiling <paramref name="pad"/> (default <see cref="TerrainBuildingExpander.MinEarthCover"/>) under the LOWEST ground over it; ② the ENTRANCE against its
        /// door wall, generated to the rise: storey 0 the SHAFT (one flight; <c>-zigzag</c>: two flights side by side and a landing at half height — the CE-4379 switch-back), storey 1 the HUT on the surface (floor <see cref="PostHutStep"/>
        /// over the HIGHEST ground under it, the stairwell open, a door, a flat roof). Both are BURIED placements (⛔ no pad, no sunken ring — D-4); the shaft needs no earth over it because the hut rises out of the ground (the CE-3603 cover rule).
        /// </summary>
        private static IReadOnlyList<JsonObject> UndergroundPost(string key, string templateName, float pad, Vector2 at, float headingDeg, TerrainWorld baseWorld, TerrainAssets assets, string where)
        {
            bool zigzag = templateName == UndergroundPostZigzag;
            var template = assets.LoadTemplate(UndergroundPostTemplate, where);
            var local = TerrainBuildingExpander.LocalFootprint(template, $"template '{UndergroundPostTemplate}'");
            var lmin = new Vector2(float.MaxValue); var lmax = new Vector2(float.MinValue);
            foreach (var q in local) { lmin = Vector2.Min(lmin, q); lmax = Vector2.Max(lmax, q); }
            var mid = (lmin + lmax) * 0.5f; var size = lmax - lmin;
            float hd = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(hd), MathF.Cos(hd)); var perp = new Vector2(-dir.Y, dir.X);
            float rot = MathF.Atan2(dir.Y, dir.X) * 180f / MathF.PI;   // the template's +x (its entrance wall) along the heading
            float c = MathF.Cos(rot * MathF.PI / 180f), s = MathF.Sin(rot * MathF.PI / 180f);
            Vector2 R(Vector2 q) => new(q.X * c - q.Y * s, q.X * s + q.Y * c);
            var origin = at - R(mid);
            var footprint = new Vector2[local.Length];
            for (int i = 0; i < local.Length; i++) footprint[i] = origin + R(local[i]);
            float total = 0f, last = 0f;
            if (template["storeys"] is JsonArray sts) foreach (var st in sts) { last = st?["height"]?.GetValue<float>() ?? 0f; total += last; }
            float lowest = baseWorld.LowestGroundUnder(footprint);
            float baseZ = Round(lowest - (pad > 0f ? pad : TerrainBuildingExpander.MinEarthCover) - total), upperFloor = Round(baseZ + total - last);
            var parts = new List<JsonObject>
            {
                Feature(new JsonObject { ["kind"] = "building", ["template"] = UndergroundPostTemplate, ["rotation"] = Round(rot), ["label"] = key + "/post", ["name"] = "", ["baseZ"] = baseZ, ["buried"] = true },
                        new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(origin.X), Round(origin.Y)) }),
            };

            // ── the ENTRANCE: local x along the heading from the post's door wall, y across (0 … W; the post's door on its centreline) ──
            float W = PostEntranceWidth + CorridorWallThickness, ym = W * 0.5f, tan = MathF.Tan(PostStairSlopeDeg * MathF.PI / 180f);
            var eo = at + dir * (lmax.X - mid.X) - perp * ym;   // the entrance's local origin (its right-hand corner on the door wall)
            float Len(float rise) => zigzag ? PostFootLanding + rise / tan * 0.5f + PostTopLanding : PostFootLanding + rise / tan + PostTopLanding;
            float hutFloor = float.NegativeInfinity;
            for (int pass = 0; pass < 3; pass++)   // the hut stands on the HIGHEST ground under the entrance, whose length depends on the rise: settle it (the ground only ever raises it)
            {
                float rise0 = pass == 0 ? lowest + PostHutStep - upperFloor : hutFloor - upperFloor;
                hutFloor = MathF.Max(hutFloor, Round(HighestUnder(baseWorld, eo, dir, perp, Len(rise0), W) + PostHutStep));
            }
            float rise = hutFloor - upperFloor, run = rise / tan, len = Len(rise), F = PostFootLanding;
            JsonArray P(float x, float y) => new(Round(x), Round(y));
            JsonArray Box(float x0, float y0, float x1, float y1) => new(P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1));
            JsonObject Wall(float x0, float y0, float x1, float y1, JsonArray? openings = null)
            {
                var w = new JsonObject { ["from"] = P(x0, y0), ["to"] = P(x1, y1), ["thickness"] = CorridorWallThickness };
                if (openings != null) w["openings"] = openings;
                return w;
            }
            JsonArray Door(float along, string id) => new(new JsonObject { ["kind"] = "door", ["at"] = Round(along), ["width"] = 1.0f, ["doorId"] = id, ["initial"] = "open" });
            var shaft = new JsonObject { ["height"] = Round(rise), ["walls"] = new JsonArray(Wall(0, 0, len, 0), Wall(len, 0, len, W), Wall(len, W, 0, W)) };   // ⛔ no wall on the post's side: the post's door wall is it
            var hut = new JsonObject { ["height"] = Round(PostHutHeight) };
            if (!zigzag)
            {
                float hs = PostStairWidth * 0.5f;
                shaft["stairs"] = new JsonArray(new JsonObject { ["from"] = P(F, ym), ["to"] = P(F + run, ym), ["width"] = PostStairWidth });
                hut["floor"] = new JsonArray(Box(0, 0, len, ym - hs), Box(0, ym + hs, len, W), Box(0, ym - hs, F, ym + hs), Box(F + run, ym - hs, len, ym + hs));   // the stairwell open
                hut["walls"] = new JsonArray(Wall(0, 0, len, 0), Wall(len, 0, len, W, Door(ym - 0.5f, "hut")), Wall(len, W, 0, W), Wall(0, W, 0, 0));
            }
            else
            {
                float ya = ym - PostStairWidth * 0.5f - 0.05f, yb = ym + PostStairWidth * 0.5f + 0.05f, half = run * 0.5f;   // two lanes of PostStairWidth, 0.1 m apart
                shaft["stairs"] = new JsonArray(
                    new JsonObject { ["from"] = P(F, ya), ["to"] = P(F + half, ya), ["width"] = PostStairWidth, ["toRise"] = Round(rise * 0.5f) },
                    new JsonObject { ["from"] = P(F + half, yb), ["to"] = P(F, yb), ["width"] = PostStairWidth, ["fromRise"] = Round(rise * 0.5f) });
                shaft["landings"] = new JsonArray(new JsonObject { ["rise"] = Round(rise * 0.5f), ["ring"] = new JsonArray(Box(F + half, 0, len, W)) });
                hut["floor"] = new JsonArray(Box(0, 0, F, W));   // only over the foot landing: over the flights and the landing a man would have under 2.1 m
                hut["walls"] = new JsonArray(Wall(0, 0, len, 0), Wall(len, 0, len, W), Wall(len, W, 0, W), Wall(0, W, 0, 0, Door(W - yb - 0.5f, "hut")));
            }
            var entrance = new JsonObject
            {
                ["name"] = key + "/entrance", ["material"] = CorridorMaterial,
                ["footprint"] = Box(0, 0, len, W),
                ["storeys"] = new JsonArray(shaft, hut),
                ["roof"] = new JsonArray(Box(0, 0, len, W)),   // as RINGS: a buried placement takes no "flat" roof (its lid is the earth, CE-3596) — the hut stands over the ground and has its own
            };
            parts.Add(Feature(new JsonObject { ["kind"] = "building", ["label"] = key + "/entrance", ["name"] = "", ["baseZ"] = upperFloor, ["buried"] = true, ["rotation"] = Round(rot), ["building"] = entrance },
                              new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(eo.X), Round(eo.Y)) }));
            return parts;
        }

        /// <summary>⭐ CE-13303 — the underground garage's Ground template (and its buried deck's building template).</summary>
        public const string UndergroundGarageTemplate = "underground-garage";

        /// <summary>⭐ CE-13303 — the ramp shaft's measures: its outer width (the deck's gap), the ramp's width, the landing at its foot, its slope (°; the vehicle layer climbs under 12).</summary>
        public const float GarageShaftWidth = 6f, GarageRampWidth = 5f, GarageFootLanding = 1f, GarageRampSlopeDeg = 10f;

        /// <summary>
        /// ⭐⭐ <c>CE-13303</c> (Living City S1; 📄 docs/designs/city-life/DESIGN_Living_Town.md §2) — the UNDERGROUND GARAGE centred on <paramref name="at"/>, its entrance toward <paramref name="headingDeg"/>: ① the
        /// <see cref="UndergroundGarageTemplate"/> deck (one buried storey), its ceiling <paramref name="pad"/> (default <see cref="TerrainBuildingExpander.MinEarthCover"/>) under the lowest ground over it; ② the RAMP
        /// SHAFT against its +x wall's gap: two side walls, open at the top, a vehicle ramp from the deck's floor up to the ground. It is a buried placement whose volume reaches just over the ground, so the
        /// ground over it is AIR (the open cut); its whole footprint is a mouth (no earth is demanded over an open shaft).
        /// </summary>
        private static IReadOnlyList<JsonObject> UndergroundGarage(string key, float pad, Vector2 at, float headingDeg, TerrainWorld baseWorld, TerrainAssets assets, string where)
        {
            var template = assets.LoadTemplate(UndergroundGarageTemplate, where);
            var local = TerrainBuildingExpander.LocalFootprint(template, $"template '{UndergroundGarageTemplate}'");
            var lmin = new Vector2(float.MaxValue); var lmax = new Vector2(float.MinValue);
            foreach (var q in local) { lmin = Vector2.Min(lmin, q); lmax = Vector2.Max(lmax, q); }
            var mid = (lmin + lmax) * 0.5f;
            float hd = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(hd), MathF.Cos(hd)); var perp = new Vector2(-dir.Y, dir.X);
            float rot = MathF.Atan2(dir.Y, dir.X) * 180f / MathF.PI;   // the template's +x (its gap) along the heading
            float c = MathF.Cos(rot * MathF.PI / 180f), s = MathF.Sin(rot * MathF.PI / 180f);
            Vector2 R(Vector2 q) => new(q.X * c - q.Y * s, q.X * s + q.Y * c);
            var origin = at - R(mid);
            var footprint = new Vector2[local.Length];
            for (int i = 0; i < local.Length; i++) footprint[i] = origin + R(local[i]);
            float height = template["storeys"] is JsonArray sts && sts.Count > 0 ? sts[0]?["height"]?.GetValue<float>() ?? 3f : 3f;
            float lowest = baseWorld.LowestGroundUnder(footprint);
            float floor = Round(lowest - (pad > 0f ? pad : TerrainBuildingExpander.MinEarthCover) - height);

            // ── the SHAFT: local x from the deck's +x wall outward, y across (the gap is centred on the deck's centreline) ──
            float W = GarageShaftWidth, ym = W * 0.5f, tan = MathF.Tan(GarageRampSlopeDeg * MathF.PI / 180f), F = GarageFootLanding;
            var eo = at + dir * (lmax.X - mid.X) - perp * ym;
            float top = lowest, run = 0f, len = 0f;
            for (int pass = 0; pass < 3; pass++)   // the ramp's top meets the ground at its own far end, whose distance depends on the rise: settle it
            {
                run = (top - floor) / tan; len = F + run;
                var end = eo + dir * len + perp * ym;
                top = Round(baseWorld.GroundHeightAt(end.X, end.Y));
            }
            float ceiling = HighestUnder(baseWorld, eo, dir, perp, len, W) + 0.1f;   // just over the ground: the ground over the shaft is air
            JsonArray P(float x, float y) => new(Round(x), Round(y));
            JsonObject Wall(float x0, float y0, float x1, float y1) => new() { ["from"] = P(x0, y0), ["to"] = P(x1, y1), ["thickness"] = CorridorWallThickness };
            var shaft = new JsonObject
            {
                ["name"] = key + "/ramp", ["material"] = CorridorMaterial, ["roof"] = "none",
                ["footprint"] = new JsonArray(P(0, 0), P(len, 0), P(len, W), P(0, W)),
                ["storeys"] = new JsonArray(new JsonObject
                {
                    ["height"] = Round(ceiling - floor),
                    ["walls"] = new JsonArray(Wall(0, 0, len, 0), Wall(len, W, 0, W)),   // open toward the deck and at the top
                    ["vehicleRamps"] = new JsonArray(new JsonObject { ["from"] = P(F, ym), ["to"] = P(len, ym), ["width"] = GarageRampWidth, ["toRise"] = Round(top - floor) }),
                }),
            };
            var centre = eo + dir * (len * 0.5f) + perp * ym;
            var mouths = new JsonArray(new JsonArray(Round(centre.X), Round(centre.Y), Round(MathF.Sqrt(len * len + W * W) * 0.5f)));
            return new List<JsonObject>
            {
                Feature(new JsonObject { ["kind"] = "building", ["template"] = UndergroundGarageTemplate, ["rotation"] = Round(rot), ["label"] = key + "/garage", ["name"] = "", ["baseZ"] = floor, ["buried"] = true },
                        new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(origin.X), Round(origin.Y)) }),
                Feature(new JsonObject { ["kind"] = "building", ["label"] = key + "/ramp", ["name"] = "", ["baseZ"] = floor, ["buried"] = true, ["rotation"] = Round(rot), ["mouths"] = mouths, ["building"] = shaft },
                        new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(eo.X), Round(eo.Y)) }),
            };
        }

        /// <summary>The highest natural ground under the box from <paramref name="o"/> along <paramref name="x"/> (<paramref name="len"/>) and <paramref name="y"/> (<paramref name="width"/>), sampled every 0.5 m and at its corners.</summary>
        private static float HighestUnder(TerrainWorld w, Vector2 o, Vector2 x, Vector2 y, float len, float width)
        {
            float hi = float.NegativeInfinity;
            int nx = Math.Max(1, (int)MathF.Ceiling(len / 0.5f)), ny = Math.Max(1, (int)MathF.Ceiling(width / 0.5f));
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    var p = o + x * (len * i / nx) + y * (width * j / ny);
                    hi = MathF.Max(hi, w.GroundHeightAt(p.X, p.Y));
                }
            return hi;
        }
    }
}
