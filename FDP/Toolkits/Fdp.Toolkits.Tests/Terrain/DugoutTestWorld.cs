using System;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ CE-13020 (MF-1c; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §4c-2) — the ONE dugout world the feature's rails share (a test helper, not a suite): a flat 200 m world with a dugout
    /// at <see cref="At"/>, heading north (0, toward the enemy): the fighting hole centred on it, the shelter BEHIND it along −Y (<see cref="ShelterCentre"/>), the roof over the shelter.</summary>
    public static class DugoutTestWorld
    {
        public static readonly Vector2 At = new(0f, -40f);
        public static readonly Vector2 ShelterCentre = new(0f, -43.25f);   // the click is the fighting hole's centre (u 4.5); the shelter floor is u 0…2.5 behind it (−Y)

        /// <summary>The click's place along the heading from the shelter floor's back edge (m) — <c>DitchPresets.DugoutClickU</c>.</summary>
        public const float ClickU = DitchPresets.DugoutClickU;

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

        /// <summary>The flat world with the dugout merged in (ground carved, roof prism present).</summary>
        public static TerrainWorld Merged(params JsonObject[] extra) => MergedOn(0f, extra);

        /// <summary>The dugout clicked at <paramref name="at"/> instead (the grid's alignments).</summary>
        public static TerrainWorld MergedAt(Vector2 at, float groundZ = 0f)
        {
            var doc = new JsonObject { ["type"] = "FeatureCollection", ["features"] = new JsonArray(Parts(0f, 0f, groundZ, at).Select(f => (JsonNode)f.DeepClone()).ToArray()) };
            return TerrainWorldMerge.Merge(Flat(groundZ), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>The same on a flat world <paramref name="groundZ"/> metres up (a terrain is rarely at 0).</summary>
        public static TerrainWorld MergedOn(float groundZ, params JsonObject[] extra)
        {
            var doc = new JsonObject { ["type"] = "FeatureCollection", ["features"] = new JsonArray(Parts(0f, 0f, groundZ).Concat(extra).Select(f => (JsonNode)f.DeepClone()).ToArray()) };
            return TerrainWorldMerge.Merge(Flat(groundZ), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }
    }
}
