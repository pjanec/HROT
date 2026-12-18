using System;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ CE-13021 (docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-3) — the ONE netted-road world the feature's rails share (a test helper, not a suite): a flat 200 m ground <see cref="GroundZ"/> metres up with a
    /// 100 m <c>netting</c> line along y = 0 from x = −50 to 50 (7 m wide, so |y| ≤ 3.5), compiled by the ONE expander and merged.</summary>
    public static class NetTestWorld
    {
        public const float GroundZ = 2f;

        public static System.Collections.Generic.IReadOnlyList<JsonObject> Parts(string template = "netting")
            => FeatureExpander.OfKind(TerrainFeature.Fence, "nt", template, 0f, 0f, 1, new Vector2(-50f, 0f), new[] { new Vector2(-50f, 0f), new Vector2(50f, 0f) },
                                      DugoutTestWorld.Flat(GroundZ), new TerrainAssets(), Array.Empty<string?>());

        public static TerrainWorld Merged()
        {
            var doc = new JsonObject { ["type"] = "FeatureCollection", ["features"] = new JsonArray(Parts().Select(f => (JsonNode)f.DeepClone()).ToArray()) };
            return TerrainWorldMerge.Merge(DugoutTestWorld.Flat(GroundZ), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }
    }
}
