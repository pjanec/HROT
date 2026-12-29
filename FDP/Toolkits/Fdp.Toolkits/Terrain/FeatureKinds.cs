using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ T-2 (CE-4429, docs/DESIGN_Terrain_Authoring.md §18g) — the kinds of a <see cref="TerrainFeature"/> beyond the house, as parts the ONE world parser already reads: <c>wall</c> / <c>fence</c> (a hedge is a wall of the
    /// <c>hedge</c> material), <c>surface</c> forest / scrub / water, <c>tree</c>, <c>prism</c> (clutter), <c>slab</c> + <c>ramp</c> under one <c>"structure"</c> (a bridge) and the area SCATTER. Pure and deterministic like the rest of
    /// the expander: coordinates in millimetres, a scatter draws from its own seed. A part's label is <c>&lt;key&gt;/&lt;i&gt;</c>.
    /// </summary>
    public static partial class FeatureExpander
    {
        public const float DefaultWallHeight = 2.0f, DefaultFenceHeight = 1.6f, DefaultHedgeHeight = 1.5f, HedgeThickness = 0.8f;
        public const float DefaultBridgeWidth = 4.0f, BridgeDeckHeight = DeckGeometry.AuthoredDeckHeight, BridgeRampLength = DeckGeometry.AuthoredRampLength;
        public const int MaxScatterItems = 2000;
        public const float DefaultRowSpacing = 8f;
        public const int DefaultGroupCount = 10;

        /// <summary>
        /// The parts of ONE feature of <paramref name="kind"/>. <paramref name="points"/> are WORLD coordinates (the entity's position plus its polyline's relative vertices) for the line and area kinds; <paramref name="at"/> is the
        /// entity's position (a house, a tree, a clutter item). <paramref name="template"/>, <paramref name="pad"/> and <paramref name="seed"/> mean what <see cref="TerrainFeature"/> says per kind.
        /// </summary>
        public static IReadOnlyList<JsonObject> OfKind(byte kind, string key, string template, float headingDeg, float pad, uint seed, Vector2 at, IReadOnlyList<Vector2> points,
                                                       TerrainWorld baseWorld, TerrainAssets assets, IEnumerable<string?> recipeRoots, string? target = null, IUniqueBuildings? unique = null,
                                                       IReadOnlyList<IReadOnlyList<Vector2>>? trenches = null)
        {
            string where = $"feature '{key}'";
            switch (kind)
            {
                case TerrainFeature.House:
                    return new[] { House(baseWorld, assets, template, at, headingDeg, pad, key, target) };   // ⭐ CE-13305 — a Target on a house NAMES its building (a station's @Key)
                case TerrainFeature.Wall:
                {
                    string material = template.Length > 0 ? template : TerrainMaterialLibrary.DefaultMaterial;
                    return new[] { Line("wall", key, material, pad > 0 ? pad : DefaultWallHeight, WallThicknessOf(material), points, where) };
                }
                case TerrainFeature.Fence when template.StartsWith(NettingTemplate, StringComparison.Ordinal):
                    return Netting(key, points, NettingWidthOf(template), pad > 0f ? pad : NetHeight, baseWorld, where);   // ⭐ CE-13021 (NR-2) — a line of 10 m bays
                case TerrainFeature.Fence:
                    return new[] { Line("fence", key, template.Length > 0 ? template : TerrainMaterialLibrary.DefaultFenceMaterial, pad > 0 ? pad : DefaultFenceHeight, 0f, points, where) };
                case TerrainFeature.Hedge:
                    return new[] { Line("wall", key, template.Length > 0 ? template : "hedge", pad > 0 ? pad : DefaultHedgeHeight, HedgeThickness, points, where) };
                case TerrainFeature.Wood:
                {
                    var wood = Area("forest", key + "/0", points, pad > 0 ? pad : (float?)null, where);
                    if (template == BurntLook) wood["properties"]!["look"] = BurntLook;   // ⭐ CE-6577 — the wood's Look (its Template)
                    return new[] { wood };
                }
                case TerrainFeature.Scrub:
                    return new[] { Area("scrub", key + "/0", points, null, where) };
                case TerrainFeature.Lane:
                    return new[] { Area("open", key + "/0", points, null, where) };
                case TerrainFeature.Water:
                    return new[] { Area("water", key + "/0", points, null, where) };
                case TerrainFeature.Tree:
                    return new[] { Tree(key + "/0", at) };
                case TerrainFeature.Clutter:
                    return new[] { Clutter(key + "/0", ClutterTypes.Get(template, where), at, headingDeg) };
                case TerrainFeature.Bridge:
                    return Bridge(key, points, pad > 0 ? pad : DefaultBridgeWidth, template, baseWorld, where);
                case TerrainFeature.Scatter:
                    return Scatter(key, TerrainRecipe.Find(template, recipeRoots), seed, pad, points, baseWorld, where);
                case TerrainFeature.Row:
                    return Row(key, points, pad > 0f ? pad : DefaultRowSpacing, baseWorld, where);
                case TerrainFeature.Group:
                    return Group(key, points, pad > 0f ? (int)pad : DefaultGroupCount, seed, baseWorld, where);
                case TerrainFeature.Ground when template == DitchPresets.SideDugout:
                    return SideDugout(key, at, headingDeg, baseWorld, where);   // ⭐ CE-3602 (B2) — the side dugout: stepped buried boxes and a room (UndergroundFeatures.cs); ⛔ SUPERSEDES CE-3590's carve + thin roof
                case TerrainFeature.Ground when template == UndergroundPostTemplate || template == UndergroundPostZigzag:
                    return UndergroundPost(key, template, pad, at, headingDeg, baseWorld, assets, where);   // ⭐ CE-3603 (B3) — two buried storeys + a shaft and a stair hut on the surface
                case TerrainFeature.Ground when template == UndergroundGarageTemplate:
                    return UndergroundGarage(key, pad, at, headingDeg, baseWorld, assets, where);   // ⭐ CE-13303 — a buried deck + an open vehicle-ramp shaft
                case TerrainFeature.Ground when template.StartsWith(TunnelPrefix, StringComparison.Ordinal):
                    return Tunnel(key, template, points, pad, baseWorld, where, trenches);   // ⭐ CE-3601 (B1) — a corridor of buried boxes along a line
                case TerrainFeature.Ground when template == DitchPresets.BuriedRoom:
                    return BuriedRoom(key, pad, at, headingDeg, baseWorld, assets, where);   // ⭐ CE-3593 (A1) — a BURIED building: one room under the ground, the ground over it untouched
                case TerrainFeature.Ground when template == DitchPresets.Bunker:
                    return Bunker(key, pad, at, headingDeg, baseWorld, assets, where);   // ⭐ CE-13045 (VS-1, TF-11) — a sunk one-room building + its heavy roof: parts, a room, a door
                case TerrainFeature.Ground when template == DitchPresets.Dugout:
                    return Dugout(key, pad, seed, at, headingDeg, baseWorld, where);   // ⭐ CE-13020 / CE-13036 (VT-6) — handled BEFORE GroundShapes.ModeOf: "dugout" is a pick, not a mode
                case TerrainFeature.Ground when template == "ditch":
                    return TrenchV(key, points, pad > 0f ? pad : DitchPresets.VDepth, seed, baseWorld, where);   // ⭐ CE-13036 (V-1, VT-1/2) — a trench for people is a V with a board floor
                case TerrainFeature.Ground when template == "foxhole":
                    return FoxholeV(key, "foxhole", at, headingDeg, pad > 0f ? pad : DitchPresets.VDepth, seed, baseWorld, where);   // ⭐ CE-13036 (VT-5)
                case TerrainFeature.Ground when DitchPresets.Of(template) is { } preset:
                    return new[] { Ditch(key + "/0", template, pad > 0f ? pad : preset.Depth, preset.Width, seed, at, headingDeg, points, where) };   // ⭐ CE-4593 (P-6)
                case TerrainFeature.Ground:
                    return new[] { Ground(key + "/0", template, pad, seed, points, where) };
                case TerrainFeature.Runway:
                    return Runway(key, points, pad, seed, baseWorld, where);   // ⭐ CE-13133 (AF-16)
                case TerrainFeature.Edit:
                    return Edit(key, template, target ?? "", baseWorld, where, at, unique);   // ⭐ CE-5025 BE-1, CE-5029 BE-3
                default:
                    throw new ArgumentException($"[Terrain] {where}: unknown feature kind {kind}.");
            }
        }

        /// <summary>
        /// ⭐ <c>CE-11069</c> (docs/designs/engineering/DESIGN_Breachable_Obstacle_Walls.md §8 V-4) — the thickness (m) a WALL feature of <paramref name="material"/> is built with: a sandbag wall
        /// 0.6 m, a concrete barrier line 0.4 m; any other material 0 = the parser's default (0.3 m), as before. ⭐ It is what a contact breach weighs (strength = resistance × thickness × height):
        /// a 1 m sandbag wall is 100 × 0.6 × 1 = 60 — above a ramming car's 40, so a car is held and a tank / an IFV breaks it. No struct field: the recorded <see cref="TerrainFeature"/> layout is unchanged.
        /// </summary>
        public static float WallThicknessOf(string material) => material switch
        {
            "sandbags" => SandbagWallThickness,
            "concrete" => ConcreteWallThickness,
            _ => 0f,
        };

        /// <summary>⭐ CE-6577 — a wood's burnt Look: an authored wood's <see cref="TerrainFeature.Template"/>, the world file's <c>look</c> (CE-12023); empty = summer.</summary>
        public const string BurntLook = "burnt";

        public const float SandbagWallThickness = 0.6f, ConcreteWallThickness = 0.4f;

        /// <summary>True for the kinds that carry a shape (a polyline beside the component): they are the line and area kinds.</summary>
        public static bool NeedsShape(byte kind) => kind is TerrainFeature.Wall or TerrainFeature.Fence or TerrainFeature.Hedge or TerrainFeature.Wood or TerrainFeature.Scrub or TerrainFeature.Water or TerrainFeature.Lane
                                                       or TerrainFeature.Bridge or TerrainFeature.Scatter or TerrainFeature.Ground or TerrainFeature.Row or TerrainFeature.Group or TerrainFeature.Runway;

        /// <summary>True when <paramref name="kind"/> is one this expander knows (the others are ignored by a caller, as before).</summary>
        public static bool IsKnown(byte kind) => kind is >= TerrainFeature.House and <= TerrainFeature.Runway;

        /// <summary>The draw order of an edit's levelled ground: above every authored shape (a removed footprint is levelled whatever was drawn there before).</summary>
        public const uint EditGroundOrder = uint.MaxValue;

        /// <summary>
        /// ⭐⭐ <c>CE-5025</c> BE-1 (📄 docs/DESIGN_Terrain_Base_Edits.md D-2, D-3) — an EDIT of the baked-in building <paramref name="target"/>. <c>remove</c>: a <c>"remove"</c> part (the merge drops the
        /// building — its record with its parts, or its solid block) and a <c>level</c> ground part over its footprint at its floor height (🔒 user: "removed building leaves bare flattened
        /// ground"; no longer an island once it is gone). A target the base does not have: the remove part alone (the merge warns), no ground change.
        /// </summary>
        private static IReadOnlyList<JsonObject> Edit(string key, string action, string target, TerrainWorld baseWorld, string where, Vector2 at = default, IUniqueBuildings? unique = null)
        {
            // ⭐ CE-5029 BE-3 (D-6, D-7) — MAKE ENTERABLE / ADD DOOR: the base building is removed and the generator's house stands on its footprint (≥ 1 door; "door": at the
            //   edit's own position). ⛔ Without a generator, or when no house fits, NOTHING is removed (the user keeps the building) and the host is told.
            if (action is "enterable" or "door")
            {
                if (target.Length == 0) throw new ArgumentException($"[Terrain] {where}: an edit names no building (Target).");
                if (!BaseFootprint(baseWorld, target, out var fp, out float floor) ) { Fdp.Core.Logging.FdpLog<TerrainRecipe>.Warn($"[Terrain] {where}: building '{target}' is not in the base — nothing to {action}."); return Array.Empty<JsonObject>(); }
                if (unique == null) { Fdp.Core.Logging.FdpLog<TerrainRecipe>.Warn($"[Terrain] {where}: this host has no house generator — '{target}' stays as it is."); return Array.Empty<JsonObject>(); }
                var house = unique.FromFootprint(fp, floor, BaseHeight(baseWorld, target, floor), action == "door" ? at : null);
                if (house == null) { Fdp.Core.Logging.FdpLog<TerrainRecipe>.Warn($"[Terrain] {where}: no enterable house fits '{target}' (no stair) — it stays as it is."); return Array.Empty<JsonObject>(); }
                var template = (JsonObject)JsonNode.Parse(house.TemplateJson)!;
                template["name"] = key + "/1";
                var remove = Feature(new JsonObject { ["kind"] = "remove", ["target"] = target, ["label"] = key + "/0" },
                                     new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(fp)) });
                var building = Feature(new JsonObject { ["kind"] = "building", ["label"] = key + "/1", ["baseZ"] = floor, ["building"] = template },
                                       new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(house.Origin.X, house.Origin.Y) });
                return new[] { remove, Ground(key + "/2", "level", floor, EditGroundOrder, fp, where), building };
            }
            if (target.Length == 0) throw new ArgumentException($"[Terrain] {where}: an edit names no building (Target).");
            if (action.Length == 0 || action == "remove")
            {
                // the remove part covers the footprint, so the live bake's dirty rectangle is the building's (a part's box is its geometry's)
                bool found = BaseFootprint(baseWorld, target, out var footprint, out float floorZ);
                var geometry = found ? new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(footprint)) } : new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(0.0, 0.0) };
                var remove = Feature(new JsonObject { ["kind"] = "remove", ["target"] = target, ["label"] = key + "/0" }, geometry);
                if (!found) return new[] { remove };
                return new[] { remove, Ground(key + "/1", "level", floorZ, EditGroundOrder, footprint, where) };
            }
            throw new ArgumentException($"[Terrain] {where}: unknown building edit '{action}' (remove, enterable, door).");
        }

        /// <summary>
        /// ⭐ <c>CE-5030</c> BE-4 (D-5, the terrain pick) — the label of the BAKED building at <paramref name="at"/> (world metres): a building record whose footprint holds the point
        /// (a placed overlay house is not baked — its label carries a <c>/</c>), else a solid block prism's; null when none stands there.
        /// </summary>
        public static string? BaseBuildingAt(TerrainWorld world, Vector2 at)
        {
            foreach (var b in world.Buildings)
                if (b.Footprint.Length >= 3 && !b.Label.Contains('/') && PolygonMath.Contains(b.Footprint, at)) return b.Label;
            foreach (var p in world.Prisms)
                if (p.Kind == TerrainPrismKind.Building && p.Building < 0 && p.Panel < 0 && p.Label is { } l && !l.Contains('/')
                    && at.X >= p.Min.X && at.X <= p.Max.X && at.Y >= p.Min.Y && at.Y <= p.Max.Y && PolygonMath.Contains(p.Footprint, at)) return l;
            return null;
        }

        /// <summary>⭐ CE-5029 — how tall the base building <paramref name="label"/> stands above its floor: its pieces' highest top (a record's walls, or a solid block).</summary>
        public static float BaseHeight(TerrainWorld world, string label, float floorZ)
        {
            int b = -1;
            for (int i = 0; i < world.Buildings.Count; i++) if (world.Buildings[i].Label == label) { b = i; break; }
            float top = floorZ;
            foreach (var p in world.Prisms)
                if ((b >= 0 && p.Building == b) || (b < 0 && p.Building < 0 && p.Panel < 0 && p.Kind == TerrainPrismKind.Building && p.Label == label)) top = MathF.Max(top, p.TopZ);
            return MathF.Max(top - floorZ, 3f);
        }

        /// <summary>The footprint and floor height of the base building <paramref name="label"/>: a building record, else a solid block prism of that label (its outer ring).</summary>
        public static bool BaseFootprint(TerrainWorld world, string label, out Vector2[] footprint, out float floorZ)
        {
            foreach (var b in world.Buildings)
                if (b.Label == label && b.Footprint.Length >= 3) { footprint = b.Footprint; floorZ = b.BaseZ; return true; }
            foreach (var p in world.Prisms)
                if (p.Kind == TerrainPrismKind.Building && p.Building < 0 && p.Panel < 0 && p.Label == label && p.Footprint.Length >= 3) { footprint = p.Footprint; floorZ = p.BaseZ; return true; }
            footprint = Array.Empty<Vector2>(); floorZ = 0f;
            return false;
        }

        // ── lines ─────────────────────────────────────────────────────────────────────────────────────────────────

        private static JsonObject Line(string partKind, string key, string material, float height, float thickness, IReadOnlyList<Vector2> points, string where)
            => LineLabelled(partKind, key + "/0", material, height, thickness, points, where);

        private static JsonObject LineLabelled(string partKind, string label, string material, float height, float thickness, IReadOnlyList<Vector2> points, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a line feature needs at least two points (got {points.Count}).");
            var props = new JsonObject { ["kind"] = partKind, ["material"] = material, ["height"] = Round(height), ["label"] = label };
            if (thickness > 0f) props["thickness"] = Round(thickness);
            var coords = new JsonArray();
            foreach (var p in points) coords.Add(new JsonArray(Round(p.X), Round(p.Y)));
            return Feature(props, new JsonObject { ["type"] = "LineString", ["coordinates"] = coords });
        }

        // ── areas ─────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>⭐ CE-4592 (P-5, G-14) — a ground shape's part: <c>{"kind":"ground","mode":…,"value":…,"order":…}</c> over its polygon.</summary>
        private static JsonObject Ground(string label, string mode, float value, uint order, IReadOnlyList<Vector2> points, string where)
        {
            if (points.Count < 3) throw new ArgumentException($"[Terrain] {where}: a ground shape needs at least three points (got {points.Count}).");
            GroundShapes.ModeOf(mode, where);   // an unknown mode fails here, at the compile, naming the feature
            var props = new JsonObject { ["kind"] = "ground", ["mode"] = mode.Length == 0 ? "raise" : mode, ["value"] = Round(value), ["order"] = order, ["label"] = label };
            return Feature(props, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(points)) });
        }

        /// <summary>⭐ CE-4593 (P-6, G-26, G-36) — a ditch's part: its line (a ditch) or a foxhole's rectangle at its click and heading, with its depth and width.</summary>
        private static JsonObject Ditch(string label, string mode, float depth, float width, uint order, Vector2 at, float headingDeg, IReadOnlyList<Vector2> points, string where)
        {
            var props = new JsonObject { ["kind"] = "ground", ["mode"] = mode, ["value"] = Round(depth), ["width"] = Round(width), ["order"] = order, ["label"] = label };
            if (mode == "foxhole")
            {
                float a = headingDeg * MathF.PI / 180f;
                var d = new Vector2(MathF.Sin(a), MathF.Cos(a)) * (DitchPresets.FoxholeLength * 0.5f);   // heading 0 = north
                var line = new[] { at - d, at + d };
                var coords = new JsonArray(); foreach (var p in line) coords.Add(new JsonArray(Round(p.X), Round(p.Y)));
                return Feature(props, new JsonObject { ["type"] = "LineString", ["coordinates"] = coords });
            }
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a ditch needs at least two points (got {points.Count}).");
            var c2 = new JsonArray(); foreach (var p in points) c2.Add(new JsonArray(Round(p.X), Round(p.Y)));
            return Feature(props, new JsonObject { ["type"] = "LineString", ["coordinates"] = c2 });
        }

        // ── ⭐ CE-13036 (V-1; docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md) — earthworks for people: the V and its board floor ─────────────────────────────────────

        /// <summary>One V ground part along a centreline: <c>"mode": "v"</c>, its depth, <c>obstacle</c> closing it to vehicles (a trench), one union <c>group</c> per feature (the deeper wins).</summary>
        private static JsonObject VPart(string label, string group, IReadOnlyList<Vector2> line, float depth, bool obstacle, uint order)
        {
            var coords = new JsonArray(); foreach (var p in line) coords.Add(new JsonArray(Round(p.X), Round(p.Y)));
            var props = new JsonObject { ["kind"] = "ground", ["mode"] = "v", ["value"] = Round(depth), ["order"] = order, ["label"] = label, ["group"] = group, ["obstacle"] = obstacle };
            return Feature(props, new JsonObject { ["type"] = "LineString", ["coordinates"] = coords });
        }

        /// <summary>
        /// ⭐ <c>CE-13036</c> (VT-2) — the BOARD FLOOR along <paramref name="line"/>: per segment a <c>slab</c> walkable <see cref="DitchPresets.BoardWidth"/> wide, its four corners ABSOLUTE at the natural ground
        /// under them minus <see cref="DitchPresets.BoardDepth"/> (the base world's ground — an overlay's own parse has none; the CE-13020 lesson), joint ends overlapping by half a board. A walkable terrain part like a bridge's
        /// deck: the soldier stands, walks and fires from it; never stored (VT-8) — expanded from the feature every time.
        /// </summary>
        private static IEnumerable<JsonObject> Boards(string key, IReadOnlyList<Vector2> line, TerrainWorld baseWorld)
        {
            int piece = 0;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                var a = line[i]; var b = line[i + 1]; var d = b - a; float len = d.Length(); if (len < 1e-3f) continue;
                d /= len;
                var n = new Vector2(-d.Y, d.X) * (DitchPresets.BoardWidth * 0.5f);
                // ⭐ CE-13056 — a board is a PLANE through its four corners: one slab per whole segment left a long run hanging off the 1.5 m under the ground of a rolling terrain; boards of ≤ BoardPieceM follow it
                int pieces = Math.Max(1, (int)MathF.Ceiling(len / DitchPresets.BoardPieceM));
                for (int j = 0; j < pieces; j++)
                {
                    var pa = a + d * (len * j / pieces); var pb = a + d * (len * (j + 1) / pieces);
                    var a2 = (i > 0 || j > 0) ? pa - d * (DitchPresets.BoardWidth * 0.5f) : pa; var b2 = (i + 2 < line.Count || j + 1 < pieces) ? pb + d * (DitchPresets.BoardWidth * 0.5f) : pb;
                    var ring = new[] { a2 + n, a2 - n, b2 - n, b2 + n };
                    var coords = new JsonArray();
                    foreach (var p in ring.Append(ring[0])) coords.Add(new JsonArray(Round(p.X), Round(p.Y), Round(baseWorld.GroundHeightAt(p.X, p.Y) - DitchPresets.BoardDepth)));
                    var props = new JsonObject { ["kind"] = "slab", ["material"] = DitchPresets.BoardMaterial, ["label"] = key + "/boards/" + piece++ };   // ⭐ CE-11126 — named so an image generator draws boards, not a bridge
                    yield return Feature(props, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(coords) });
                }
                if (i > 0)
                {
                    // ⭐ CE-13056 — the JOINT: at an interior vertex the two rectangles leave a wedge on the OUTSIDE of the bend (a walker stepping there, hint z + 0.6, finds no board and drops to the V's bottom 2.5 m under them) — a 12-gon of the board's width fills it
                    var joint = new JsonArray(); float r = DitchPresets.BoardWidth * 0.5f / MathF.Cos(MathF.PI / 12f);
                    for (int k = 0; k <= 12; k++)
                    {
                        float t = (k % 12) * MathF.PI / 6f + MathF.PI / 12f; var p = a + new Vector2(MathF.Cos(t), MathF.Sin(t)) * r;
                        joint.Add(new JsonArray(Round(p.X), Round(p.Y), Round(baseWorld.GroundHeightAt(p.X, p.Y) - DitchPresets.BoardDepth)));
                    }
                    yield return Feature(new JsonObject { ["kind"] = "slab", ["material"] = DitchPresets.BoardMaterial, ["label"] = key + "/boards/j" + i }, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(joint) });
                }
            }
        }

        /// <summary>⭐ <c>CE-13036</c> (VT-1, VT-2) — a TRENCH: the V along the polyline (an obstacle to vehicles) + its board floor.</summary>
        private static IReadOnlyList<JsonObject> TrenchV(string key, IReadOnlyList<Vector2> points, float depth, uint seed, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a trench needs at least two points (got {points.Count}).");
            var parts = new List<JsonObject> { VPart(key + "/0", key + "/v", points, depth, obstacle: true, seed) };
            parts.AddRange(Boards(key, points, baseWorld));
            return parts;
        }

        /// <summary>⭐ <c>CE-13036</c> (VT-5) — a FOXHOLE: a V along a <see cref="DitchPresets.FoxholeVLength"/> m segment centred on <paramref name="at"/> along the heading (no vehicle obstacle: its walls close it) + a board floor.</summary>
        private static List<JsonObject> FoxholeV(string key, string kind, Vector2 at, float headingDeg, float depth, uint seed, TerrainWorld baseWorld, string where)
        {
            float a = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(a), MathF.Cos(a));   // heading 0 = north
            var line = new[] { at - dir * (DitchPresets.FoxholeVLength * 0.5f), at + dir * (DitchPresets.FoxholeVLength * 0.5f) };
            var parts = new List<JsonObject> { VPart(key + "/0", key + "/v", line, depth, obstacle: false, seed) };
            parts.AddRange(Boards(key, line, baseWorld));
            return parts;
        }

        /// <summary>
        /// ⭐ <c>CE-13036</c> (VT-6; supersedes CE-13020's ramp + shelter + log-earth roof) — a DUGOUT: a foxhole V at <paramref name="at"/> and <paramref name="headingDeg"/> with a THIN ROOF of branches over part of it:
        /// a SCREEN prism (<see cref="DitchPresets.DugoutRoofThickness"/>, material <c>branches</c>: sight ≈ 0.1, ≈ 5 mm/m, stops nothing) laid on the natural ground over u ∈ [<see cref="DitchPresets.DugoutRoofU0"/>,
        /// <see cref="DitchPresets.DugoutRoofU1"/>] × v ± <see cref="DitchPresets.DugoutRoofHalfWidth"/> of the hole's frame, <c>baseZ</c> explicit (the lowest natural ground under it).
        /// </summary>
        private static IReadOnlyList<JsonObject> Dugout(string key, float pad, uint seed, Vector2 at, float headingDeg, TerrainWorld baseWorld, string where)
        {
            var parts = FoxholeV(key, "dugout", at, headingDeg, pad > 0f ? pad : DitchPresets.VDepth, seed, baseWorld, where);
            float a = headingDeg * MathF.PI / 180f;
            var dir = new Vector2(MathF.Sin(a), MathF.Cos(a)); var side = new Vector2(dir.Y, -dir.X);
            Vector2 P(float u, float v) => at + dir * u + side * v;
            var ring = new[] { P(DitchPresets.DugoutRoofU0, -DitchPresets.DugoutRoofHalfWidth), P(DitchPresets.DugoutRoofU1, -DitchPresets.DugoutRoofHalfWidth), P(DitchPresets.DugoutRoofU1, DitchPresets.DugoutRoofHalfWidth), P(DitchPresets.DugoutRoofU0, DitchPresets.DugoutRoofHalfWidth) };
            float baseZ = float.PositiveInfinity; var centre = Vector2.Zero;
            foreach (var c in ring) { baseZ = MathF.Min(baseZ, baseWorld.GroundHeightAt(c.X, c.Y)); centre += c * 0.25f; }
            baseZ = MathF.Min(baseZ, baseWorld.GroundHeightAt(centre.X, centre.Y));
            var props = new JsonObject { ["kind"] = "prism", ["material"] = DitchPresets.DugoutRoofMaterial, ["height"] = Round(DitchPresets.DugoutRoofThickness), ["baseZ"] = Round(baseZ), ["label"] = DitchPresets.DugoutThinRoofLabel + "/" + key };
            parts.Add(Feature(props, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(ring)) }));
            return parts;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3593</c> (underground stage A1; 📄 DESIGN_Buried_Buildings_And_Moving_Rooms §3, as built) — a BURIED building: the bunker's room (<see cref="DitchPresets.BunkerTemplate"/>) with <c>"buried": true</c>, its floor
        /// <paramref name="pad"/> m (default <see cref="DitchPresets.BuriedDepth"/>) BELOW THE LOWEST GROUND over its footprint — an explicit <c>baseZ</c>, no pad, ⛔ no ground shape (the height grid is never dug). The earth over it is
        /// solid except inside its volume (<see cref="TerrainWorld.InEarth"/>); a room with less than <see cref="TerrainBuildingExpander.MinEarthCover"/> m over its ceiling is refused at the parse, naming the shortfall.
        /// The door wall faces <paramref name="headingDeg"/> (compass, 0 = north), as the bunker's.
        /// </summary>
        private static IReadOnlyList<JsonObject> BuriedRoom(string key, float pad, Vector2 at, float headingDeg, TerrainWorld baseWorld, TerrainAssets assets, string where)
        {
            var template = assets.LoadTemplate(DitchPresets.BunkerTemplate, where);
            var local = TerrainBuildingExpander.LocalFootprint(template, $"template '{DitchPresets.BunkerTemplate}'");
            var lmin = new Vector2(float.MaxValue); var lmax = new Vector2(float.MinValue);
            foreach (var q in local) { lmin = Vector2.Min(lmin, q); lmax = Vector2.Max(lmax, q); }
            var mid = (lmin + lmax) * 0.5f;
            float rot = 180f - headingDeg;
            float r = rot * MathF.PI / 180f, c = MathF.Cos(r), s = MathF.Sin(r);
            var origin = at - new Vector2(mid.X * c - mid.Y * s, mid.X * s + mid.Y * c);
            var footprint = new Vector2[local.Length];
            for (int i = 0; i < local.Length; i++) footprint[i] = origin + new Vector2(local[i].X * c - local[i].Y * s, local[i].X * s + local[i].Y * c);
            float ground = baseWorld.LowestGroundUnder(footprint);   // ⭐ CE-5094
            float baseZ = Round(ground - (pad > 0f ? pad : DitchPresets.BuriedDepth));
            var building = Feature(new JsonObject { ["kind"] = "building", ["template"] = DitchPresets.BunkerTemplate, ["rotation"] = Round(rot), ["label"] = key + "/0", ["name"] = "",
                                                    ["baseZ"] = baseZ, ["buried"] = true },
                                   new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(origin.X), Round(origin.Y)) });
            // the APPROACH: a board slab at the floor from just inside the doorway out (the bunker's): the way in over the mouth, whatever the ground there does
            var size = lmax - lmin;
            var door = new Vector2(MathF.Sin(headingDeg * MathF.PI / 180f), MathF.Cos(headingDeg * MathF.PI / 180f));
            float inner = size.Y * 0.5f - 0.3f, outer = size.Y * 0.5f + DitchPresets.BunkerApproachLength;
            var ring = OrientedBox.Ring(at + door * ((inner + outer) * 0.5f), MathF.Atan2(door.Y, door.X), outer - inner, DitchPresets.BunkerApproachWidth);
            var coords = new JsonArray();
            foreach (var p in ring.Append(ring[0])) coords.Add(new JsonArray(Round(p.X), Round(p.Y), baseZ));
            var approach = Feature(new JsonObject { ["kind"] = "slab", ["material"] = DitchPresets.BoardMaterial, ["label"] = key + "/boards/approach" },
                                   new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(coords) });
            return new[] { building, approach };
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13045</c> (📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §14 VS-1, §14.4; TF-11) — a BUNKER centred on <paramref name="at"/>, its DOOR facing <paramref name="headingDeg"/>
        /// (compass, 0 = north — the earthworks' convention, the dugout's): ① the <see cref="DitchPresets.BunkerTemplate"/> building (one room, a door on its south wall) turned so that wall faces
        /// the heading, its base <paramref name="pad"/> (default <see cref="DitchPresets.BoardDepth"/>) below the LOWEST ground under it, on a pad at that base (the merge digs the pit — CE-4597's one
        /// pad rule); ② a <c>log-earth</c> roof prism <see cref="DitchPresets.BunkerRoofThickness"/> thick on the room's top, <see cref="DitchPresets.BunkerRoofMargin"/> past its walls, labelled
        /// <c>dugout-roof/&lt;key&gt;</c> (a closed barrier); ③ its APPROACH — a board slab at the floor from inside the doorway <see cref="DitchPresets.BunkerApproachLength"/> out: the boards' continuation into a
        /// trench whose line runs within that of the door wall. All are features ⇒ the gateway's parts, the 3-D map and the room survey read them with no new path.
        /// </summary>
        private static IReadOnlyList<JsonObject> Bunker(string key, float pad, Vector2 at, float headingDeg, TerrainWorld baseWorld, TerrainAssets assets, string where)
        {
            var template = assets.LoadTemplate(DitchPresets.BunkerTemplate, where);
            var local = TerrainBuildingExpander.LocalFootprint(template, $"template '{DitchPresets.BunkerTemplate}'");
            var lmin = new Vector2(float.MaxValue); var lmax = new Vector2(float.MinValue);
            foreach (var q in local) { lmin = Vector2.Min(lmin, q); lmax = Vector2.Max(lmax, q); }
            var mid = (lmin + lmax) * 0.5f; var size = lmax - lmin;
            float rot = 180f - headingDeg;   // the template's door wall faces local −Y; turned by rot (anticlockwise from east) it faces the compass heading
            float r = rot * MathF.PI / 180f, c = MathF.Cos(r), s = MathF.Sin(r);
            var origin = at - new Vector2(mid.X * c - mid.Y * s, mid.X * s + mid.Y * c);
            var footprint = new Vector2[local.Length];
            for (int i = 0; i < local.Length; i++) footprint[i] = origin + new Vector2(local[i].X * c - local[i].Y * s, local[i].X * s + local[i].Y * c);
            float ground = baseWorld.LowestGroundUnder(footprint);   // ⭐ CE-5094
            float baseZ = Round(ground - (pad > 0f ? pad : DitchPresets.BoardDepth));
            var building = Feature(new JsonObject { ["kind"] = "building", ["template"] = DitchPresets.BunkerTemplate, ["rotation"] = Round(rot), ["label"] = key + "/0", ["name"] = "",
                                                    ["baseZ"] = baseZ, ["pad"] = baseZ },
                                   new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(origin.X), Round(origin.Y)) });
            float storey = 0f;
            if (template["storeys"] is JsonArray storeys) foreach (var st in storeys) storey += st?["height"]?.GetValue<float>() ?? 0f;
            var roofRing = OrientedBox.Ring(at, r, size.X + 2f * DitchPresets.BunkerRoofMargin, size.Y + 2f * DitchPresets.BunkerRoofMargin);
            var roof = Feature(new JsonObject { ["kind"] = "prism", ["material"] = "log-earth", ["height"] = Round(DitchPresets.BunkerRoofThickness), ["baseZ"] = Round(baseZ + storey),
                                                ["label"] = DitchPresets.DugoutRoofLabel + "/" + key },
                               new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(roofRing)) });
            // ⭐ the APPROACH: a BOARD slab at the floor from the door out over the V's side (📐 measured: levelled ground does not survive the V carved on top of it, and the V's side is too
            //   steep to walk) — the trench's own floor material, so it is the boards' continuation into the doorway
            var door = new Vector2(MathF.Sin(headingDeg * MathF.PI / 180f), MathF.Cos(headingDeg * MathF.PI / 180f));
            float inner = size.Y * 0.5f - 0.3f, outer = size.Y * 0.5f + DitchPresets.BunkerApproachLength;   // from just inside the doorway out
            var ring = OrientedBox.Ring(at + door * ((inner + outer) * 0.5f), MathF.Atan2(door.Y, door.X), outer - inner, DitchPresets.BunkerApproachWidth);
            var coords = new JsonArray();
            foreach (var p in ring.Append(ring[0])) coords.Add(new JsonArray(Round(p.X), Round(p.Y), baseZ));
            var approach = Feature(new JsonObject { ["kind"] = "slab", ["material"] = DitchPresets.BoardMaterial, ["label"] = key + "/boards/approach" },
                                   new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(coords) });
            // ⭐ and the GROUND over it levelled at the floor (the edits' level part): where the V's side rises above the floor before the pit begins, the slab would run under earth —
            //   📐 measured, a walker stopped at the door wall (the navmesh routed through). Where the V cuts deeper than the floor the slab is the surface; where the earth stood above it, gone.
            var dig = Ground(key + "/3", "level", baseZ, EditGroundOrder,
                             OrientedBox.Ring(at + door * ((inner + outer) * 0.5f), MathF.Atan2(door.Y, door.X), outer - inner, DitchPresets.BunkerApproachDigWidth), where);
            return new[] { building, roof, approach, dig };
        }

        // ── ⭐ CE-13021 (NR-2; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3) — the anti-drone NET ──────────────────────────────────────────────────

        /// <summary>The template of a netting line: <c>netting</c> (7 m wide) or <c>netting:&lt;width m&gt;</c>.</summary>
        public const string NettingTemplate = "netting";
        /// <summary>A net's canopy height over the lowest ground of its bay (m), the canopy's and a curtain's thickness (m), a bay's length (m), the default width (m), its material.</summary>
        public const float NetHeight = 4.5f, NetThickness = 0.1f, NetBay = 10f, NetWidth = 7f;
        public const string NetMaterial = "anti-drone-net";

        /// <summary>The width a <c>netting[:w]</c> template asks for (7 m by default).</summary>
        public static float NettingWidthOf(string template)
            => template.Length > NettingTemplate.Length + 1 && template[NettingTemplate.Length] == ':'
               && float.TryParse(template.AsSpan(NettingTemplate.Length + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float w) && w > 1f ? w : NetWidth;

        /// <summary>
        /// ⭐ <c>CE-13021</c> (NR-2) — a NETTING line laid as <see cref="NetBay"/> m bays along <paramref name="points"/>. Each bay is a canopy prism (<see cref="NetThickness"/> thick, <paramref name="height"/> over the LOWEST natural
        /// ground under the bay, <c>baseZ</c> explicit — an overlay's own parse has no ground, the CE-13020 lesson) plus a curtain prism each side from that ground up to the canopy. Labels <c>&lt;key&gt;/&lt;bay&gt;/canopy</c>,
        /// <c>…/curtain-l</c>, <c>…/curtain-r</c>: the bay (<c>&lt;key&gt;/&lt;bay&gt;</c>) is the unit that tears (NR-5).
        /// </summary>
        private static IReadOnlyList<JsonObject> Netting(string key, IReadOnlyList<Vector2> points, float width, float height, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a netting line needs at least two points (got {points.Count}).");
            var parts = new List<JsonObject>();
            float total = 0f;
            for (int i = 0; i + 1 < points.Count; i++) total += Vector2.Distance(points[i], points[i + 1]);
            if (total < 1f) throw new ArgumentException($"[Terrain] {where}: a netting line's points are the same place.");
            int bays = Math.Max(1, (int)MathF.Ceiling(total / NetBay - 1e-3f));
            Vector2 At(float s)
            {
                for (int i = 0; i + 1 < points.Count; i++)
                {
                    float len = Vector2.Distance(points[i], points[i + 1]);
                    if (s <= len || i + 2 == points.Count) return Vector2.Lerp(points[i], points[i + 1], len > 0f ? Math.Clamp(s / len, 0f, 1f) : 0f);
                    s -= len;
                }
                return points[^1];
            }
            for (int b = 0; b < bays; b++)
            {
                var a = At(total * b / bays); var c = At(total * (b + 1) / bays);
                var d = c - a; float len = d.Length(); if (len < 1e-3f) continue;
                d /= len;
                var n = new Vector2(-d.Y, d.X);
                float half = width * 0.5f;
                var canopy = new[] { a - n * half, c - n * half, c + n * half, a + n * half };
                var left = new[] { a + n * half, c + n * half, c + n * (half - NetThickness), a + n * (half - NetThickness) };
                var right = new[] { a - n * half, c - n * half, c - n * (half - NetThickness), a - n * (half - NetThickness) };
                float ground = float.PositiveInfinity;
                foreach (var ring in new[] { canopy, left, right })
                    foreach (var q in ring) ground = MathF.Min(ground, baseWorld.GroundHeightAt(q.X, q.Y));
                ground = MathF.Min(ground, baseWorld.GroundHeightAt((a.X + c.X) * 0.5f, (a.Y + c.Y) * 0.5f));
                JsonObject Prism(string label, Vector2[] ring, float baseZ, float h)
                    => Feature(new JsonObject { ["kind"] = "prism", ["material"] = NetMaterial, ["height"] = Round(h), ["baseZ"] = Round(baseZ), ["label"] = label },
                               new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(ring)) });
                string bay = key + "/" + b;
                parts.Add(Prism(bay + "/canopy", canopy, ground + height, NetThickness));
                parts.Add(Prism(bay + "/curtain-l", left, ground, height + NetThickness));
                parts.Add(Prism(bay + "/curtain-r", right, ground, height + NetThickness));
            }
            return parts;
        }

        private static JsonObject Area(string surface, string label, IReadOnlyList<Vector2> points, float? density, string where)
        {
            if (points.Count < 3) throw new ArgumentException($"[Terrain] {where}: an area feature needs at least three points (got {points.Count}).");
            var props = new JsonObject { ["kind"] = "surface", ["surface"] = surface, ["label"] = label };
            if (density is float d) props["density"] = Round(d);
            return Feature(props, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(points)) });
        }

        /// <summary>A closed GeoJSON ring, counter-clockwise (the parser's winding), rounded to millimetres.</summary>
        private static JsonArray Ring(IReadOnlyList<Vector2> points)
        {
            var ring = points.Select(p => new Vector2(Round(p.X), Round(p.Y))).ToList();
            if (ring.Count > 1 && ring[0] == ring[^1]) ring.RemoveAt(ring.Count - 1);
            if (PolygonMath.SignedArea2(ring) < 0f) ring.Reverse();
            var coords = new JsonArray();
            foreach (var p in ring) coords.Add(new JsonArray(p.X, p.Y));
            coords.Add(new JsonArray(ring[0].X, ring[0].Y));
            return coords;
        }

        // ── points ────────────────────────────────────────────────────────────────────────────────────────────────

        private static JsonObject Tree(string label, Vector2 at)
            => Feature(new JsonObject { ["kind"] = "tree", ["label"] = label }, new JsonObject { ["type"] = "Point", ["coordinates"] = new JsonArray(Round(at.X), Round(at.Y)) });

        private static JsonObject Clutter(string label, ClutterTypes.Type type, Vector2 at, float headingDeg)
        {
            var ring = OrientedBox.Ring(at, headingDeg * MathF.PI / 180f, type.Length, type.Width);   // ⭐ CE-13046 — the one oriented box (a fallen log's too)
            // ⭐ T-3 — the type and the turn ride along (the parser ignores them): an Unpack of a block makes a Clutter feature of the same type from them
            var props = new JsonObject { ["kind"] = "prism", ["material"] = type.Material, ["height"] = Round(type.Height), ["label"] = label, ["clutter"] = type.Id, ["heading"] = Round(headingDeg) };
            return Feature(props, new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(Ring(ring)) });
        }

        // ── bridge ────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// A bridge from the first to the last point (the banks): a deck SLAB <see cref="BridgeDeckHeight"/> above the ground under it, <paramref name="width"/> wide, and a RAMP at each end
        /// (<see cref="BridgeRampLength"/> long, its outer foot buried at the ground), all under ONE <c>"structure": "&lt;key&gt;"</c> — a collapsible building with no panels (O-2). The ground under the deck may be water: the deck is
        /// walkable, the water cuts the ground only.
        /// </summary>
        /// <summary>⭐ CE-5072 — a bridge's template that gives its pier COUNT: <c>piers:N</c>.</summary>
        public const string PierCountTemplate = "piers:";

        /// <summary>
        /// ⭐ <c>CE-5059</c> — the labels (sorted, each once) of the base buildings an authored bridge from <paramref name="a"/> to <paramref name="b"/> would land on:
        /// its deck or a ramp (the ONE <see cref="DeckGeometry"/>) overlaps the footprint, so the house's walls stand on it. A structure (another deck) has no walls and
        /// is not one. No base ⇒ empty.
        /// </summary>
        public static IReadOnlyList<string> BridgeLandsOn(TerrainWorld? baseWorld, Vector2 a, Vector2 b, float width)
            => LandsOn(baseWorld, DeckGeometry.Build(a, b, width, BridgeDeckHeight, BridgeRampLength));

        private static IReadOnlyList<string> LandsOn(TerrainWorld? baseWorld, DeckGeometry.Part[] deck)
        {
            if (baseWorld == null) return Array.Empty<string>();
            var quads = new Vector2[deck.Length][];
            for (int k = 0; k < deck.Length; k++) quads[k] = new[] { deck[k][0].At, deck[k][1].At, deck[k][2].At, deck[k][3].At };
            var labels = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var house in baseWorld.Buildings)
                if (!house.Structure && house.Footprint.Length >= 3 && Overlaps(quads, house.Footprint)) labels.Add(house.Label);
            foreach (var p in baseWorld.Prisms)   // a solid block: a whole building with no record (BaseFootprint's rule)
                if (p.Kind == TerrainPrismKind.Building && p.Building < 0 && p.Panel < 0 && p.Footprint.Length >= 3 && Overlaps(quads, p.Footprint)) labels.Add(p.Label ?? "");
            return labels.ToList();

            static bool Overlaps(Vector2[][] quads, Vector2[] ring)
            {
                foreach (var q in quads)
                {
                    foreach (var c in q) if (InRing(ring, c)) return true;
                    foreach (var v in ring) if (InRing(q, v)) return true;
                    // two shapes crossing like a plus sign have no corner inside each other
                    for (int i = 0; i < q.Length; i++)
                        for (int j = 0; j < ring.Length; j++)
                            if (Cross(q[i], q[(i + 1) % q.Length], ring[j], ring[(j + 1) % ring.Length])) return true;
                }
                return false;
            }
            static bool Cross(Vector2 a0, Vector2 a1, Vector2 b0, Vector2 b1)
            {
                static float Side(Vector2 o, Vector2 d, Vector2 p) => (d.X - o.X) * (p.Y - o.Y) - (d.Y - o.Y) * (p.X - o.X);
                return Side(a0, a1, b0) * Side(a0, a1, b1) < 0f && Side(b0, b1, a0) * Side(b0, b1, a1) < 0f;
            }
        }

        /// <summary>Whether <paramref name="p"/> lies inside the plan ring (even-odd).</summary>
        private static bool InRing(Vector2[] ring, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
                if ((ring[i].Y > p.Y) != (ring[j].Y > p.Y) && p.X < (ring[j].X - ring[i].X) * (p.Y - ring[i].Y) / (ring[j].Y - ring[i].Y) + ring[i].X) inside = !inside;
            return inside;
        }

        private static IReadOnlyList<JsonObject> Bridge(string key, IReadOnlyList<Vector2> points, float width, string template, TerrainWorld? baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a bridge needs two points (the banks).");
            var a = points[0]; var b = points[^1];
            if ((b - a).Length() < 1f) throw new ArgumentException($"[Terrain] {where}: a bridge's two points are the same place.");
            // ⭐ CE-4692 BL-4 — the ONE deck geometry (DeckGeometry), shared with the laid bridge's bake; this only writes its parts as features
            JsonArray Ring(DeckGeometry.Part q)
            {
                var ring = new JsonArray();
                for (int i = 0; i < 4; i++) ring.Add(new JsonArray(Round(q[i].At.X), Round(q[i].At.Y), Round(q[i].Above)));
                ring.Add(new JsonArray(Round(q[0].At.X), Round(q[0].At.Y), Round(q[0].Above)));
                return ring;
            }
            JsonObject Part(string kind, string label, JsonArray ring)
                => Feature(new JsonObject { ["kind"] = kind, ["zRef"] = "ground", ["structure"] = key, ["label"] = label },
                           new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(ring) });
            var q = DeckGeometry.Build(a, b, width, BridgeDeckHeight, BridgeRampLength);
            var parts = new List<JsonObject> { Part("slab", key + "/0", Ring(q[0])), Part("ramp", key + "/1", Ring(q[1])), Part("ramp", key + "/2", Ring(q[2])) };
            foreach (var house in LandsOn(baseWorld, q))   // ⭐ CE-5059 — said, never removed: the author decides
                Fdp.Core.Logging.FdpLog<TerrainRecipe>.Warn($"[Terrain] {where}: bridge '{key}' lands on base building '{house}' — its walls stand on the deck or a ramp and close the road over it. Remove the building with a base edit (Remove) or move the bridge (CE-5059).");
            // ⭐⭐ CE-5072 (DESIGN_Terrain_OSM_Bridges §9 P-4, P-7) — its PIERS, by the one rule (DeckGeometry.Piers): the polyline's INTERIOR points are its exact piers (drawn
            //   bank → pier → … → bank), else its template `piers:N` a count, else the shared default by length. The deck runs straight from bank to bank, 1.5 m over each
            //   (the slab's corners are ground-relative at its ends). Kept off the base's houses and its road corridors. ⛔ no structure: a pier stands when its deck falls.
            float Ground(Vector2 p) => baseWorld?.GroundHeightAt(p.X, p.Y) ?? 0f;
            float gA = Ground(a), gB = Ground(b), len = Vector2.Distance(a, b);
            float ZAt(float s) => gA + (gB - gA) * Math.Clamp(s / len, 0f, 1f) + BridgeDeckHeight;
            var spec = points.Count > 2
                ? new DeckGeometry.PierSpec(Exact: points.Skip(1).Take(points.Count - 2).Select(p => new DeckGeometry.PierPlace(p)).ToList())
                : template.StartsWith(PierCountTemplate, StringComparison.Ordinal) && int.TryParse(template.AsSpan(PierCountTemplate.Length), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int count)
                    ? new DeckGeometry.PierSpec(Count: count) : DeckGeometry.PierSpec.Default;
            bool Blocked(Vector2[] fp)
            {
                if (baseWorld == null) return false;
                foreach (var pr in baseWorld.Prisms)
                {
                    if (pr.Kind != TerrainPrismKind.Building || pr.Footprint.Length < 3) continue;
                    foreach (var c in fp) if (InRing(pr.Footprint, c)) return true;
                    foreach (var v in pr.Footprint) if (InRing(fp, v)) return true;
                }
                foreach (var rc in baseWorld.RoadCorridors)
                    for (int i = 0; i + 1 < rc.Line.Length; i++)
                        foreach (var c in fp) if (SegmentDistance(c, rc.Line[i], rc.Line[i + 1]) < rc.HalfWidth) return true;
                return false;
            }
            var piers = DeckGeometry.Piers(new[] { a, b }, width, ZAt, Ground, spec, Blocked);
            for (int k = 0; k < piers.Count; k++)
            {
                var pr = piers[k];
                var ring = new JsonArray();
                for (int c = 0; c <= 4; c++) ring.Add(new JsonArray(Round(pr.Footprint[c % 4].X), Round(pr.Footprint[c % 4].Y)));
                parts.Add(Feature(new JsonObject { ["kind"] = "prism", ["material"] = "concrete", ["height"] = Round(pr.TopZ - pr.BaseZ), ["baseZ"] = Round(pr.BaseZ), ["label"] = key + "/pier/" + k.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                                  new JsonObject { ["type"] = "Polygon", ["coordinates"] = new JsonArray(ring) }));
            }
            return parts;

            static float SegmentDistance(Vector2 p, Vector2 s0, Vector2 s1)
            {
                var d = s1 - s0; float l2 = d.LengthSquared();
                float t = l2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - s0, d) / l2, 0f, 1f) : 0f;
                return Vector2.Distance(p, s0 + d * t);
            }
        }

        // ── row and group of lone trees (CE-5007) ─────────────────────────────────────────────────────────────────

        /// <summary>⭐ CE-5007 — lone trees every <paramref name="spacing"/> metres along the polyline (<see cref="LinePlacesSpaced"/>), the first half a spacing in; labels <c>&lt;key&gt;/&lt;i&gt;</c>.</summary>
        private static IReadOnlyList<JsonObject> Row(string key, IReadOnlyList<Vector2> points, float spacing, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 2) throw new ArgumentException($"[Terrain] {where}: a row needs a line of at least two points.");
            var parts = new List<JsonObject>();
            foreach (var (p, _) in LinePlacesSpaced(points, spacing, MaxScatterItems))
            {
                var at = new Vector2(Round(p.X), Round(p.Y));
                if (!InWater(baseWorld, at, new[] { at })) parts.Add(Tree($"{key}/{parts.Count}", at));   // out of the base's water, like the scatter and the group
            }
            return parts;
        }

        /// <summary>⭐ CE-5007 — <paramref name="count"/> lone trees inside the polygon, out of the base's water, from <paramref name="seed"/> (the scatter's <see cref="AreaSampler"/>); a place not found is skipped.</summary>
        private static IReadOnlyList<JsonObject> Group(string key, IReadOnlyList<Vector2> points, int count, uint seed, TerrainWorld baseWorld, string where)
        {
            if (points.Count < 3) throw new ArgumentException($"[Terrain] {where}: a group needs an area of at least three points.");
            var sampler = new AreaSampler(points);
            var rng = new Rng(seed);
            var parts = new List<JsonObject>();
            for (int n = 0, want = Math.Min(count, MaxScatterItems); n < want; n++)
                if (sampler.Next(ref rng, baseWorld) is Vector2 at) parts.Add(Tree($"{key}/{parts.Count}", at));
            return parts;
        }

        // ── scatter ───────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// ⭐ G-4 — an AREA scattered with a recipe's items, ONE entity (R-4199 B-2): <c>area / 100 · density</c> items (the feature's <paramref name="pad"/> when given, else the recipe's), each a clutter prism, a tree or a bush
        /// (a small scrub patch) drawn by weight and placed inside the polygon (and out of the base's water), from the feature's seed — the same inputs are the same bytes. Capped at <see cref="MaxScatterItems"/>.
        /// </summary>
        private static IReadOnlyList<JsonObject> Scatter(string key, TerrainRecipe recipe, uint seed, float pad, IReadOnlyList<Vector2> points, TerrainWorld baseWorld, string where)
        {
            if (recipe.Scatter.Count == 0) throw new ArgumentException($"[Terrain] {where}: recipe '{recipe.Id}' has no 'scatter' section.");
            if (points.Count < 3) throw new ArgumentException($"[Terrain] {where}: a scatter needs an area of at least three points.");
            var sampler = new AreaSampler(points);
            float area = sampler.Area;
            float density = pad > 0f ? pad : recipe.ScatterDensity;
            int want = (int)MathF.Min(MaxScatterItems, MathF.Round(area / 100f * density));
            float total = recipe.Scatter.Sum(i => i.Weight);
            var rng = new Rng(seed);
            var features = new List<JsonObject>();
            for (int n = 0; n < want; n++)
            {
                float t = rng.NextFloat() * total;
                var item = recipe.Scatter[^1];
                foreach (var it in recipe.Scatter) { if ((t -= it.Weight) < 0f) { item = it; break; } }
                // a place inside the area and out of the water; the draws are made whether or not it is found, so the sequence does not depend on the base
                Vector2? place = sampler.Next(ref rng, baseWorld);
                float heading = Round(rng.NextFloat() * 360f), bush = 0.6f + rng.NextFloat() * 0.6f;
                if (place is not Vector2 at) continue;
                string label = $"{key}/{features.Count}";
                switch (item.Kind)
                {
                    case "clutter": features.Add(Clutter(label, ClutterTypes.Get(item.Type, where), at, heading)); break;
                    case "tree": features.Add(Tree(label, at)); break;
                    default:   // a bush: a small scrub octagon
                    {
                        var ring = new Vector2[8];
                        for (int k = 0; k < 8; k++) { float ang = k * MathF.PI / 4f; ring[k] = new Vector2(at.X + bush * MathF.Cos(ang), at.Y + bush * MathF.Sin(ang)); }
                        features.Add(Area("scrub", label, ring, null, where));
                        break;
                    }
                }
            }
            return features;
        }
    }
}
