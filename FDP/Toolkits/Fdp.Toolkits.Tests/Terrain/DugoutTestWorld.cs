using System;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ CE-13036 (V-1; docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md) — the ONE earthwork world the V rails share (a test helper, not a suite): a flat 200 m ground <c>groundZ</c> up with a DUGOUT (a foxhole V, its boards and
    /// the thin branch roof) at <see cref="At"/> heading north, or a TRENCH V along any polyline, compiled by the ONE expander and merged.</summary>
    public static class DugoutTestWorld
    {
        public static readonly Vector2 At = new(0f, -40f);

        public static TerrainWorld Flat(float z = 0f)
        {
            int n = 201;
            var heights = new float[n * n];
            Array.Fill(heights, z);
            return new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, heights) };
        }

        /// <summary>The compile of a dugout feature (the ONE expander): its parts.</summary>
        public static System.Collections.Generic.IReadOnlyList<JsonObject> Parts(float heading = 0f, float pad = 0f, float groundZ = 0f, Vector2? at = null)
            => FeatureExpander.OfKind(TerrainFeature.Ground, "dg", "dugout", heading, pad, 7, at ?? At, Array.Empty<Vector2>(), Flat(groundZ), new TerrainAssets(), Array.Empty<string?>());

        /// <summary>The compile of a trench (template <c>ditch</c>) along <paramref name="line"/>.</summary>
        public static System.Collections.Generic.IReadOnlyList<JsonObject> TrenchParts(float groundZ, params Vector2[] line)
            => FeatureExpander.OfKind(TerrainFeature.Ground, "tr", "ditch", 0f, 0f, 3, line[0], line, Flat(groundZ), new TerrainAssets(), Array.Empty<string?>());

        public static TerrainWorld MergeParts(float groundZ, System.Collections.Generic.IEnumerable<JsonObject> parts)
        {
            var doc = new JsonObject { ["type"] = "FeatureCollection", ["features"] = new JsonArray(parts.Select(f => (JsonNode)f.DeepClone()).ToArray()) };
            return TerrainWorldMerge.Merge(Flat(groundZ), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>The flat world with the dugout merged in (the V carved, the boards laid, the thin roof present).</summary>
        public static TerrainWorld Merged() => MergeParts(0f, Parts());
        public static TerrainWorld MergedOn(float groundZ) => MergeParts(groundZ, Parts(0f, 0f, groundZ));
        public static TerrainWorld MergedAt(Vector2 at, float groundZ = 0f) => MergeParts(groundZ, Parts(0f, 0f, groundZ, at));

        /// <summary>The flat world with a TRENCH V along <paramref name="line"/> merged in.</summary>
        public static TerrainWorld Trench(float groundZ, params Vector2[] line) => MergeParts(groundZ, TrenchParts(groundZ, line));
    }
}
