using System;
using System.IO;
using System.Numerics;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>⭐ CE-3593 (underground stage A) — the one test world of the ground rule's rails: a flat 0 m terrain, a PIT (a trench's stand-in) against a buried room's open door, the room itself (the bunker's template, buried).</summary>
    public static class BuriedTestWorld
    {
        public static TerrainAssets Assets()
            => TerrainAssets.ForFolder(Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "solid-yard"));

        /// <summary>
        /// A flat 0 m world with a PIT (z <paramref name="pitZ"/>) north of the room: posts x −3…3, y 2…8 (even coordinates: the 2 m soup's cell corners are pit posts, the pit floor is flat in the navmesh) — the pit's air touches the room's door wall (y = 2); the room (footprint x −2…2, y −1…2) is centred at (0, 0.5). The room (the bunker's 4 × 3 m, door to the NORTH) is buried at
        /// 0.01 m under the LOWEST ground over its footprint — which includes the pit's edge, the mouth — so the floor sits at the pit's level (the CE-3589 shape: a level step through the doorway over ground that is steeper than 45° beside his feet).
        /// </summary>
        public static (TerrainWorld World, TerrainWorld NoRoom) Build(float pitZ = -3.5f, float depth = 0.01f)
        {
            int n = 41; var h = new float[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = -20 + i, y = -20 + j; h[j * n + i] = (x >= -3 && x <= 3 && y >= 2 && y <= 8) ? pitZ : 0f; }
            var flat = new TerrainWorld { Name = "buried", BoundsMin = new Vector2(-20f), BoundsMax = new Vector2(20f), Height = new TerrainHeightGrid(new Vector2(-20f), 1f, n, n, h) };
            var assets = Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "br", DitchPresets.BuriedRoom, 0f, depth, 1, new Vector2(0f, 0.5f), new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return (TerrainWorldMerge.Merge(flat, overlay), flat);
        }
    }
}
