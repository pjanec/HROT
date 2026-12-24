using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>What a scenario part is (the world file's feature kinds, expanded): gateway DD-036 §3.2.</summary>
    public enum ScenarioPartKind : byte { Wall = 1, Fence, Water, Forest, Scrub, Open, Slab, Ramp, Building, Tree, RemovedBuilding, Buried, /* ⭐ CE-13133 */ Paved }

    /// <summary>
    /// ⭐ <c>CE-11074</c> (gateway DD-036 P-1 / P-2) — one EXPANDED part of a scenario's own terrain, as the world file carries it, typed: <paramref name="Label"/> is its stable key (<c>&lt;entity guid&gt;/&lt;i&gt;</c>,
    /// the key a breach record names); <paramref name="Points"/> a line's vertices, a ring, a slab's corners (Z = above the ground when <paramref name="GroundRelative"/>) or a tree's point.
    /// </summary>
    public sealed record ScenarioPart(string Label, ScenarioPartKind Kind, Vector3[] Points, bool GroundRelative, float Height, float Thickness, float BaseZ, int Floors, string Material,
                                      string Template, string Structure, float Density, float Canopy, float WaterLevel, string Target);

    /// <summary>⭐ <c>CE-11074</c> (DD-036 P-5 / P-9) — one tile of RESOLVED ground heights (and the dug soil, <see cref="GroundPatches.SoilOf"/>) on the terrain's own grid: <c>Heights[row * Columns + col]</c>.</summary>
    public sealed record ScenarioHeightPatch(string PatchId, float OriginX, float OriginY, float Cell, int Columns, int Rows, float[] Heights, byte[] Soil);

    /// <summary>
    /// ⭐⭐ <c>CE-11074</c> (gateway DD-036 P-4, P-5; R-157 — one rule per derived fact) — what a scenario ADDS to its terrain, stated once for every client of HROT's world: its parts (<see cref="PartsOf"/>) and the
    /// ground its shapes reshaped (<see cref="HeightPatches"/>). Both read the overlay the merged world kept beside the merge (<see cref="TerrainWorld.OverlayWorld"/>): the compiled overlay (the scenario's
    /// saved features) and the editor's live overlay arrive through the SAME merge, so they cannot disagree. A world without an overlay has none.
    /// </summary>
    public static class ScenarioTerrain
    {
        /// <summary>The widest a height patch tile is, in samples.</summary>
        public const int MaxTile = 64;

        /// <summary>The scenario's parts, and the parts of the base terrain's own features (CE-11128), in label order (empty when there are neither). Water carries <see cref="TerrainWater.LevelOf(TerrainWorld, Vector2[])"/> of the MERGED world; houses come from the overlay world's buildings (their resolved footprint).</summary>
        public static IReadOnlyList<ScenarioPart> PartsOf(TerrainWorld merged)
        {
            var parts = new List<ScenarioPart>();
            // ⭐ CE-11128 (gateway R-175) — a BASE terrain's own features (a trench, a roof, a net) are the same feature as a scenario's: their parts travel here too. ⛔ Not the base
            //   features' houses nor their removals — the terrain export already holds the base's buildings as loaded.
            var baseFeatures = merged.FeatureWorld;
            if (baseFeatures != null) AddParts(baseFeatures, merged, parts, baseTerrain: true);
            var overlay = merged.OverlayWorld;
            if (overlay == null || ReferenceEquals(overlay, baseFeatures)) { AddBuried(merged, parts); parts.Sort((a, c) => string.CompareOrdinal(a.Label, c.Label)); return parts; }
            AddParts(overlay, merged, parts, baseTerrain: false);
            foreach (var b in overlay.Buildings)
            {
                if (b.Structure || b.Footprint.Length < 3) continue;   // a bridge is its slab and ramps; a footprint-less record draws nothing
                float top = b.StoreyZ.Count > 0 ? b.StoreyZ[^1] : b.BaseZ;
                parts.Add(new ScenarioPart(b.Label, ScenarioPartKind.Building, Ring3(b.Footprint, 0f), false, MathF.Max(0f, top - b.BaseZ), 0f, b.BaseZ, b.Storeys, "", b.Template ?? "", "", 0f, 0f, 0f, ""));
            }
            AddBuried(merged, parts);
            parts.Sort((a, c) => string.CompareOrdinal(a.Label, c.Label));
            return parts;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3708</c> (📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §8.1; unreal-ig CE-11130) — the WALLS, openings, floors and stairs of every building the scenario's overlay and the base terrain's own placed
        /// features (<see cref="TerrainWorld.FeatureWorld"/>, gateway R-175) add, read from the MERGED world (<see cref="BuildingRecords.Of"/>) so each panel's rank is the one damage records use. ⭐ A client builds a tunnel, a dugout or a post
        /// from these instead of the <see cref="ScenarioPartKind.Building"/> part's extruded footprint. In label order; empty when the world adds no building. ⛔ Load / re-bake time only.
        /// </summary>
        public static IReadOnlyList<BuildingRecord> BuildingsOf(TerrainWorld merged)
        {
            if (merged == null) throw new ArgumentNullException(nameof(merged));
            var labels = new HashSet<string>(StringComparer.Ordinal);
            if (merged.FeatureWorld is { } fw) foreach (var b in fw.Buildings) if (!b.Structure) labels.Add(b.Label);
            if (merged.OverlayWorld is { } ow) foreach (var b in ow.Buildings) if (!b.Structure) labels.Add(b.Label);
            var list = new List<BuildingRecord>();
            if (labels.Count == 0) return list;
            for (int g = 0; g < merged.Buildings.Count; g++)
                if (labels.Contains(merged.Buildings[g].Label)) list.Add(BuildingRecords.Of(merged, g));
            list.Sort((a, c) => string.CompareOrdinal(a.Label, c.Label));
            return list;
        }

        /// <summary>
        /// ⭐ <c>CE-3600</c> (underground A8) — one <see cref="ScenarioPartKind.Buried"/> part per buried volume of the merged world (the base's and the scenario's): label <c>&lt;building&gt;/buried/&lt;storey&gt;</c>, <c>Points</c> the footprint ring at the
        /// FLOOR, <c>BaseZ</c> the floor, <c>Height</c> floor→ceiling. A client that draws the terrain's landscape (the IG) cuts it where the ground lies inside the volume and draws the interior; the building itself travels as ever.
        /// </summary>
        private static void AddBuried(TerrainWorld merged, List<ScenarioPart> parts)
        {
            foreach (var v in merged.Buried)
                parts.Add(new ScenarioPart(v.Label + "/buried/" + v.Storey.ToString(System.Globalization.CultureInfo.InvariantCulture), ScenarioPartKind.Buried, Ring3(v.Footprint, v.FloorZ), false, v.CeilingZ - v.FloorZ, 0f, v.FloorZ, 1, "", "", "", 0f, 0f, 0f, ""));
        }

        private static void AddParts(TerrainWorld overlay, TerrainWorld merged, List<ScenarioPart> parts, bool baseTerrain)
        {
            if (overlay.OverlayJson is { } json && JsonNode.Parse(json) is JsonObject doc && doc["features"] is JsonArray features)
                foreach (var node in features)
                    if (node is JsonObject f && PartOf(f, merged) is { } part && !(baseTerrain && part.Kind == ScenarioPartKind.RemovedBuilding)) parts.Add(part);
        }

        private static ScenarioPart? PartOf(JsonObject f, TerrainWorld merged)
        {
            if (f["properties"] is not JsonObject p || f["geometry"] is not JsonObject g) return null;
            string kind = (string?)p["kind"] ?? "", label = (string?)p["label"] ?? "";
            if (label.Length == 0) return null;
            string material = (string?)p["material"] ?? "";
            float Num(string key, float fallback = 0f) => p[key] is JsonValue v && v.TryGetValue<float>(out var n) ? n : fallback;
            var coords = g["coordinates"];
            switch (kind)
            {
                case "wall": case "fence":
                    return new ScenarioPart(label, kind == "wall" ? ScenarioPartKind.Wall : ScenarioPartKind.Fence, Line(coords), false, Num("height"), Num("thickness"), 0f, 0, material, "", "", 0f, 0f, 0f, "");
                case "surface":
                {
                    string surface = (string?)p["surface"] ?? "";
                    var ring = Ring(coords);
                    var k = surface switch { "water" => ScenarioPartKind.Water, "forest" => ScenarioPartKind.Forest, "scrub" => ScenarioPartKind.Scrub, "open" => ScenarioPartKind.Open, "paved" => ScenarioPartKind.Paved, _ => (ScenarioPartKind)0 };
                    if (k == 0) return null;
                    float level = k == ScenarioPartKind.Water ? TerrainWater.LevelOf(merged, Flat(ring)) : 0f;
                    return new ScenarioPart(label, k, ring, false, 0f, 0f, 0f, 0, "", "", "", Num("density", TerrainWoods.DefaultDensity), Num("canopy", TerrainWoods.DefaultCanopy), level, "");
                }
                case "slab": case "ramp":
                    return new ScenarioPart(label, kind == "slab" ? ScenarioPartKind.Slab : ScenarioPartKind.Ramp, Ring(coords), (string?)p["zRef"] == "ground", 0f, 0f, 0f, 0, material, "", (string?)p["structure"] ?? "", 0f, 0f, 0f, "");   // ⭐ CE-11126 — its material (a trench's "boards")
                case "tree":
                    return new ScenarioPart(label, ScenarioPartKind.Tree, Line(coords), false, 0f, 0f, 0f, 0, "", "", "", 0f, 0f, 0f, "");
                case "prism":   // clutter: an extruded footprint (DD-036 P-7)
                    return new ScenarioPart(label, ScenarioPartKind.Building, Ring(coords), false, Num("height"), 0f, Num("baseZ"), 0, material, "", "", 0f, 0f, 0f, "");   // ⭐ CE-11126 — its explicit baseZ (a net canopy 4.5 m up, a roof on the ground); 0 when the prism has none, as before
                case "remove":
                    return new ScenarioPart(label, ScenarioPartKind.RemovedBuilding, g["type"]?.ToString() == "Polygon" ? Ring(coords) : Array.Empty<Vector3>(), false, 0f, 0f, 0f, 0, "", "", "", 0f, 0f, 0f, (string?)p["target"] ?? "");
                default:
                    return null;   // building (the overlay world's records, above) · ground (patches) · corridor
            }
        }

        private static Vector2[] Flat(Vector3[] ring)
        {
            int n = ring.Length;
            var r = new Vector2[n];
            for (int i = 0; i < n; i++) r[i] = new Vector2(ring[i].X, ring[i].Y);
            return r;
        }

        private static Vector3[] Ring3(Vector2[] ring, float z)
        {
            var r = new Vector3[ring.Length];
            for (int i = 0; i < r.Length; i++) r[i] = new Vector3(ring[i], z);
            return r;
        }

        private static Vector3[] Line(JsonNode? coords)
        {
            if (coords is not JsonArray a || a.Count == 0) return Array.Empty<Vector3>();
            if (a[0] is JsonValue) return new[] { Pt(a) };   // a Point
            var r = new Vector3[a.Count];
            for (int i = 0; i < r.Length; i++) r[i] = Pt((JsonArray)a[i]!);
            return r;
        }

        private static Vector3[] Ring(JsonNode? coords)
        {
            if (coords is not JsonArray a || a.Count == 0 || a[0] is not JsonArray ring) return Array.Empty<Vector3>();
            int n = ring.Count;
            if (n > 1 && Pt((JsonArray)ring[0]!) == Pt((JsonArray)ring[n - 1]!)) n--;   // GeoJSON closes the ring; the part does not
            var r = new Vector3[n];
            for (int i = 0; i < n; i++) r[i] = Pt((JsonArray)ring[i]!);
            return r;
        }

        private static Vector3 Pt(JsonArray c) => new(c[0]!.GetValue<float>(), c[1]!.GetValue<float>(), c.Count > 2 ? c[2]!.GetValue<float>() : 0f);

        /// <summary>
        /// The ground the scenario's OWN shapes reshaped, as the merged world resolves it: for each shape (draw order) the rectangle of its polygon plus its skirt, cut into tiles of at most
        /// <see cref="MaxTile"/> × <see cref="MaxTile"/> samples on the terrain's grid, with the merged heights (⛔ without any baked crater — <see cref="TerrainWorld.SimHeight"/>) and the dug soil (<see cref="GroundPatches.SoilOf"/>). Empty when the overlay shapes nothing or the
        /// world has no height grid. ⛔ Never the shapes themselves: their skirt, order and pad rules stay HROT's (R-157).
        /// </summary>
        public static IReadOnlyList<ScenarioHeightPatch> HeightPatches(TerrainWorld merged)
        {
            var list = new List<ScenarioHeightPatch>();
            var overlay = merged.OverlayWorld;
            if (merged.Insets.Count == 0 || overlay == null || ReferenceEquals(overlay, merged.FeatureWorld) || overlay.GroundShapes.Count == 0) return list;   // ⭐ CE-11128 — a base terrain's own carved ground is in its export, never a patch
            var shapes = new List<GroundShape>(overlay.GroundShapes);
            shapes.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.Label, b.Label));
            foreach (var s in shapes)
            {
                // ⭐ CE-11112 — the ground WITHOUT baked craters (a crater travels only as GroundDamage, never twice); ⭐ CE-5094 — the grid of the inset the shape carves
                if (merged.InsetUnder(s.Polygon) is not { } inset) continue;
                var grid = inset.SimHeight;
                float cell = grid.CellSize; var origin = grid.Origin;
                var (min, max) = GroundShapes.Box(s.Polygon);
                float skirt = GroundShapes.SkirtOf(s, grid);
                int c0 = Math.Max(0, (int)MathF.Floor((min.X - skirt - origin.X) / cell)), r0 = Math.Max(0, (int)MathF.Floor((min.Y - skirt - origin.Y) / cell));
                int c1 = Math.Min(grid.Cols - 1, (int)MathF.Ceiling((max.X + skirt - origin.X) / cell)), r1 = Math.Min(grid.Rows - 1, (int)MathF.Ceiling((max.Y + skirt - origin.Y) / cell));
                if (c1 < c0 || r1 < r0) continue;
                int tile = 0;
                for (int tr = r0; tr <= r1; tr += MaxTile)
                    for (int tc = c0; tc <= c1; tc += MaxTile)
                    {
                        int cols = Math.Min(MaxTile, c1 - tc + 1), rows = Math.Min(MaxTile, r1 - tr + 1);
                        var h = new float[cols * rows]; var soil = new byte[cols * rows];
                        for (int r = 0; r < rows; r++)
                            for (int c = 0; c < cols; c++)
                            {
                                h[r * cols + c] = grid[tc + c, tr + r];
                                soil[r * cols + c] = GroundPatches.SoilOf(merged, origin.X + (tc + c) * cell, origin.Y + (tr + r) * cell);
                            }
                        list.Add(new ScenarioHeightPatch($"{s.Label}#{tile++}", origin.X + tc * cell, origin.Y + tr * cell, cell, cols, rows, h, soil));
                    }
            }
            return list;
        }
    }
}
