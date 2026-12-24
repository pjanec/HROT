using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13038</c> (V-3, VT-8; 📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md) — a BASE terrain's <b>features</b>, expanded on load. A terrain's <c>world.json</c> may declare, under
    /// <c>hrot.features</c>, the same placed features a scenario stores (a trench, a foxhole, a dugout, a bridge, a wall …): <c>{ "key", "kind", "template", "headingDeg", "pad", "seed", "at":[x,y], "points":[[x,y]…] }</c>
    /// (<c>kind</c> = a <see cref="TerrainFeature"/> name or its number). ⭐ ONE expansion (<see cref="OverlayExpansion.Feature"/> → <see cref="FeatureExpander.OfKind"/>) makes their parts — the V, its boards, a deck, a roof — and the
    /// SAME merge a scenario's overlay goes through (<see cref="TerrainWorldMerge.Merge"/>) lays them on the base: NOTHING EXPANDED IS STORED, the floor of a trench is as much the terrain as the roof of a building.
    /// No <c>hrot.features</c> ⇒ the world itself.
    /// </summary>
    public static class BaseFeatures
    {
        /// <summary>The world file's key under <c>hrot</c>.</summary>
        public const string Key = "features";

        /// <summary>The feature specs <paramref name="geojson"/> declares (empty when none).</summary>
        public static IReadOnlyList<OverlayExpansion.FeatureSpec> SpecsOf(string geojson)
        {
            var list = new List<OverlayExpansion.FeatureSpec>();
            if (JsonNode.Parse(geojson) is not JsonObject root || root["hrot"] is not JsonObject meta || meta[Key] is not JsonArray arr) return list;
            foreach (var n in arr)
            {
                if (n is not JsonObject f) continue;
                string key = (string?)f["key"] ?? throw new ArgumentException("[Terrain] a base feature has no key.");
                byte kind = KindOf(f["kind"] ?? throw new ArgumentException($"[Terrain] base feature '{key}' has no kind."));
                var at = f["at"] == null ? Vector2.Zero : PointOf(f["at"]);
                var pts = new List<Vector2>();
                if (f["points"] is JsonArray pa) foreach (var p in pa) pts.Add(PointOf(p));
                list.Add(new OverlayExpansion.FeatureSpec(key, kind, (string?)f["template"] ?? "", f["headingDeg"] is JsonNode h ? (float)h.GetValue<double>() : 0f,
                    f["pad"] is JsonNode pd ? (float)pd.GetValue<double>() : 0f, f["seed"] is JsonNode sd ? (uint)sd.GetValue<double>() : 0u, at, pts, (string?)f["target"] ?? ""));
            }
            return list;
        }

        /// <summary><paramref name="world"/> with its declared features expanded and merged (the world itself when it declares none).</summary>
        public static TerrainWorld Expand(TerrainWorld world, string geojson, TerrainAssets assets, IEnumerable<string?> recipeRoots)
        {
            var specs = SpecsOf(geojson);
            if (specs.Count == 0) return world;
            var parts = new List<JsonObject>();
            var trenches = OverlayExpansion.TrenchesOf(specs);   // ⭐ CE-6598
            foreach (var s in specs) parts.AddRange(OverlayExpansion.Feature(s, world, assets, recipeRoots, trenches: trenches));
            OverlayExpansion.SortByLabel(parts);
            string doc = OverlayExpansion.WorldDocument(world, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, world.Name, assets, world);   // ⭐ CE-5094 — the base's composed ground
            overlay.AttachOverlayJson(doc);   // ⭐ CE-11128 — the parts' document, read by ScenarioTerrain.PartsOf as a scenario's is
            var merged = TerrainWorldMerge.Merge(world, overlay);
            merged.AttachFeatureWorld(overlay);
            return merged;
        }

        private static Vector2 PointOf(JsonNode? n)
            => n is JsonArray a && a.Count >= 2 ? new Vector2((float)a[0]!.GetValue<double>(), (float)a[1]!.GetValue<double>()) : throw new ArgumentException("[Terrain] a base feature point is not [x, y].");

        private static byte KindOf(JsonNode n)
        {
            if (n is JsonValue v && v.TryGetValue<double>(out var d)) return (byte)d;
            string name = (string?)n ?? "";
            var fi = typeof(TerrainFeature).GetField(name, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.IgnoreCase);
            return fi?.GetRawConstantValue() is byte b ? b : throw new ArgumentException($"[Terrain] base feature kind '{name}' is not a TerrainFeature.");
        }
    }
}
