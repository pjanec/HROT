using System.Globalization;
using System.IO;
using System.Linq;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-4363</c> (L-1, PLAN_Large_Terrain §7.1) — the scale terrain places the shared templates at ANY rotation, kilometres from the
    /// origin. There the float rounding of a wall's length left a sub-millimetre sliver beside an opening, which failed the prism check
    /// ("footprint is degenerate") and the whole terrain refused to load. Every shared template must expand at every such placement.
    /// </summary>
    public class TemplatePlacementTests
    {
        private static readonly string[] Templates =
            { "house-2f", "house-3f", "shop-2f", "courtyard-house", "cqb-house", "office-4f", "market-hall" };

        private static TerrainWorld Place(string template, float x, float y, float rotation)
        {
            var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range");
            string json = string.Format(CultureInfo.InvariantCulture,
                """
                {{"type":"FeatureCollection","hrot":{{"schemaVersion":1,"bounds":[0,0,5500,5500],"groundZ":0}},"features":[
                 {{"type":"Feature","properties":{{"kind":"building","template":"{0}","label":"T","rotation":{3}}},
                  "geometry":{{"type":"Point","coordinates":[{1},{2}]}}}}]}}
                """, template, x, y, rotation);
            return TerrainWorldParser.Parse(json, "scale-test", TerrainAssets.ForFolder(folder));
        }

        [Fact]
        public void CE4363_TheFailingScale1House_Expands()
        {
            var w = Place("house-3f", 4517.91f, 5019.17f, 263.624f);   // scale-1's '7a1f07a2fcff'
            Assert.Single(w.Buildings);
            Assert.NotEmpty(w.Prisms);
        }

        [Fact]
        public void CE4363_EveryTemplate_AtEveryRotation_FarFromTheOrigin_Expands()
        {
            foreach (var t in Templates)
                for (int i = 0; i < 360; i++)
                {
                    float rot = i + 0.624f;
                    var w = Place(t, 4517.91f + i, 5019.17f - i, rot);
                    Assert.True(w.Prisms.Count > 0, $"{t} at {rot}°");
                }
        }

        /// <summary>
        /// ⭐ <c>CE-3700</c> — every SHIPPED template gives the infantry navmesh its headroom: each storey and each walk-through opening (a door; a gap from the floor) is at least
        /// <see cref="TerrainBuildingExpander.PassableHeadroom"/> (2.1 m) high. 📐 The bunker's 1.9 m door was below it and passed only at lucky floor heights (−3.40 / −3.45 / −3.65 m open,
        /// −3.50 / −3.55 / −3.60 m shut). 🔴 Red-proof: the bunker's door back to 1.9 m ⇒ red, naming it.
        /// </summary>
        [Fact]
        public void CE3700_EveryShippedTemplate_GivesTheNavmeshItsHeadroom()
        {
            var dir = Path.Combine(ContentLayout.TryFindSourceTree()!, "assets", "buildings");
            var low = new System.Collections.Generic.List<string>();
            foreach (var file in Directory.GetFiles(dir, "*.building.json"))
            {
                var t = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(file))!.AsObject();
                var storeys = t["storeys"] as System.Text.Json.Nodes.JsonArray;
                if (storeys == null) continue;
                for (int s = 0; s < storeys.Count; s++)
                {
                    float h = storeys[s]!["height"]!.GetValue<float>();
                    if (h < TerrainBuildingExpander.PassableHeadroom - 1e-3f) low.Add($"{Path.GetFileName(file)} storey {s}: {h} m");
                    foreach (var wall in storeys[s]!["walls"] as System.Text.Json.Nodes.JsonArray ?? new System.Text.Json.Nodes.JsonArray())
                        foreach (var o in wall!["openings"] as System.Text.Json.Nodes.JsonArray ?? new System.Text.Json.Nodes.JsonArray())
                        {
                            string kind = o!["kind"]!.GetValue<string>();
                            if (kind == "window") continue;
                            float sill = o["sillZ"]?.GetValue<float>() ?? 0f;
                            if (sill >= 0.4f) continue;
                            float head = o["headZ"]?.GetValue<float>() ?? (kind == "gap" ? h : TerrainBuildingExpander.DoorHead);
                            if (head - sill < TerrainBuildingExpander.PassableHeadroom - 1e-3f) low.Add($"{Path.GetFileName(file)} storey {s} {kind}: {head - sill} m");
                        }
                }
            }
            Assert.True(low.Count == 0, "below the navmesh's headroom: " + string.Join("; ", low));
        }
    }
}
