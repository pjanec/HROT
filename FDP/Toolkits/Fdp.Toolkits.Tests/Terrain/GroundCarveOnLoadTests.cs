using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-11122</c> (R-11028; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md) — a BASE terrain's own <c>ground</c> features are carved into its ground when HROT loads it (<see cref="TerrainFolderWorld.ReadWorld"/>, the step
    /// every consumer of a base load passes: the node's <c>TerrainResidency.Prepare</c>, the editor, the importer, <c>hrot-ig-export</c>), by the rule a scenario overlay's shapes use; a terrain with no shapes loads the exact grid it
    /// always did; an overlay merged on top carves ITS shapes once and never re-applies the base's. 🔴 Mutations: the base not carved on load; carved twice.
    /// </summary>
    public class GroundCarveOnLoadTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "carve-" + Guid.NewGuid().ToString("N"));

        public void Dispose() { try { Directory.Delete(_folder, true); } catch (IOException) { } }

        private const string Hole = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"ground\",\"mode\":\"lower\",\"value\":1.5,\"label\":\"hole\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[18,18],[22,18],[22,22],[18,22],[18,18]]]}}";
        private const string OverlayHole = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"ground\",\"mode\":\"lower\",\"value\":1.0,\"label\":\"ov\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[48,48],[52,48],[52,52],[48,52],[48,48]]]}}";

        private static string World(string features) => "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,80,80],\"groundZ\":5},\"features\":[" + features + "]}";

        /// <summary>A terrain folder (terrain.json + its world file) holding <paramref name="features"/>.</summary>
        private string Folder(string features)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, "terrain.json"), "{\"schemaVersion\":2,\"origin\":{\"lat\":52.52,\"lon\":13.405,\"alt\":0.0},\"name\":\"carve\",\"world\":\"carve.world.geojson\"}");
            File.WriteAllText(Path.Combine(_folder, "carve.world.geojson"), World(features));
            return _folder;
        }

        private static TerrainWorld Load(string folder)
        {
            string def = Path.Combine(folder, "terrain.json");
            var d = TerrainFolderWorld.ReadDefinition(def);
            return TerrainFolderWorld.ReadWorld(def, d, d.Name)!;
        }

        [Fact]
        public void ABaseTerrainsOwnFoxhole_IsCarvedWhenItLoads()
        {
            var w = Load(Folder(Hole));
            Assert.Single(w.GroundShapes);                               // still named for the navmesh / soil
            Assert.Equal(5f - 1.5f, w.GroundHeightAt(20f, 20f), 3);      // the centre: ground - depth
            Assert.Equal(5f, w.GroundHeightAt(60f, 60f), 3);             // away from it: unchanged
            Assert.NotNull(w.Height);                                    // a flat terrain got the carve grid (1 m)
            Assert.Equal(1f, w.Height!.CellSize);
        }

        [Fact]
        public void ATerrainWithNoShapes_LoadsTheGridItAlwaysDid()
        {
            var w = Load(Folder(string.Empty));
            Assert.Null(w.Height);                                       // flat, no shapes: still no grid (the same as before)
            Assert.Equal(5f, w.GroundHeightAt(20f, 20f));
            var plain = TerrainWorldParser.Parse(World(string.Empty), "carve", TerrainAssets.None, null, carveOwnGround: false);
            Assert.Null(plain.Height);
        }

        [Fact]
        public void ABaseFoxhole_AndAnOverlaysDitch_AreEachCarvedOnce()
        {
            var @base = Load(Folder(Hole));
            var overlay = TerrainWorldParser.Parse(World(OverlayHole), "carve/overlay", TerrainAssets.None, @base.Height);
            var merged = TerrainWorldMerge.Merge(@base, overlay);
            Assert.Equal(5f - 1.5f, merged.GroundHeightAt(20f, 20f), 3);   // the base's hole: once (a second cut would be 2.0 deep or more)
            Assert.Equal(5f - 1.0f, merged.GroundHeightAt(50f, 50f), 3);   // the overlay's: once, on top
            Assert.Equal(2, merged.GroundShapes.Count);                    // both stay named
        }

        [Fact]
        public void TheBaseGround_IsTheSameWhetherOrNotAnOverlayIsMergedOnTop_WhereTheOverlayDoesNotReach()
        {
            var @base = Load(Folder(Hole));
            var merged = TerrainWorldMerge.Merge(@base, TerrainWorldParser.Parse(World(OverlayHole), "carve/overlay", TerrainAssets.None, @base.Height));
            for (float x = 10f; x <= 30f; x += 0.5f)
                for (float y = 10f; y <= 30f; y += 0.5f)
                    Assert.Equal(@base.GroundHeightAt(x, y), merged.GroundHeightAt(x, y));
        }

        /// <summary>
        /// ⭐ <c>CE-12021</c> — the shape carve's BUCKET CULL changes no post: many shapes (ditch strips, raises, lowers, overlapping, spread over many
        /// 64 m buckets) and houses on sloped ground give exactly the answer of the brute-force rule (every shape's <c>Weight</c> at every post, every
        /// house tested) the carve had before. 🔴 Mutation: a shape bucketed by its box WITHOUT its skirt (its banks cut off at the bucket edge).
        /// </summary>
        [Fact]
        public void CE12021_TheBucketCull_GivesTheBruteForceCarve_AtEveryPost()
        {
            const int n = 301; var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = 10f + 0.02f * c + 0.01f * r;
            var grid = new TerrainHeightGrid(Vector2.Zero, 1f, n, n, z);
            var rnd = new Random(12021);
            var shapes = new System.Collections.Generic.List<GroundShape>();
            for (int k = 0; k < 40; k++)
            {
                var a = new Vector2(rnd.Next(10, 290), rnd.Next(10, 290)); var b = a + new Vector2(rnd.Next(-120, 120), rnd.Next(-120, 120));
                foreach (var q in DitchPresets.Strip(new[] { a, b }, k % 2 == 0 ? 2f : 4f))
                    shapes.Add(new GroundShape(GroundShapeMode.Ditch, q, k % 2 == 0 ? 1.5f : 2f, (uint)(k % 3), "d" + k) { Obstacle = true });
            }
            for (int k = 0; k < 12; k++)
            {
                float x = rnd.Next(20, 270), y = rnd.Next(20, 270), w = rnd.Next(4, 25);
                shapes.Add(new GroundShape(k % 2 == 0 ? GroundShapeMode.Raise : GroundShapeMode.Lower, new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + w), new Vector2(x, y + w) }, 1.2f, (uint)(k % 4), "a" + k));
            }
            var islands = new System.Collections.Generic.List<Vector2[]>();
            for (int k = 0; k < 15; k++) { float x = rnd.Next(10, 280), y = rnd.Next(10, 280); islands.Add(new[] { new Vector2(x, y), new Vector2(x + 9, y), new Vector2(x + 9, y + 7), new Vector2(x, y + 7) }); }

            var culled = GroundShapes.Apply(grid, shapes, islands)!;

            // the brute force: the rule as it was (every shape, every house, at every post), in draw order
            var ordered = shapes.OrderBy(s => s.Order).ThenBy(s => s.Label, StringComparer.Ordinal).ToList();
            var skirts = ordered.Select(s => GroundShapes.SkirtOf(s, grid)).ToArray();
            int mismatches = 0; float worst = 0f;
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    var p = new Vector2(c, r); float natural = grid[c, r], h = natural;
                    bool island = islands.Any(f => PolygonMath.Contains(f, p) || GroundShapes.DistanceTo(f, p) <= GroundShapes.IslandMargin);
                    if (!island)
                        for (int i = 0; i < ordered.Count; i++)
                        {
                            float w = GroundShapes.Weight(ordered[i].Polygon, p, skirts[i]);
                            if (w > 0f) h += (GroundShapes.Target(ordered[i], natural) - h) * w;
                        }
                    float d = MathF.Abs(h - culled[c, r]);
                    if (d > 1e-5f) { mismatches++; worst = MathF.Max(worst, d); }
                }
            Assert.True(mismatches == 0, $"{mismatches} posts differ from the brute-force carve (worst {worst} m)");
            int changed = 0;
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) if (MathF.Abs(culled[c, r] - grid[c, r]) > 0.1f) changed++;
            Assert.True(changed > 5000, $"the carve changed only {changed} posts");   // the comparison is about a real carve, not an untouched grid
        }
    
        // ── ⭐⭐ CE-13038 (V-3, VT-8; 📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md) — a base terrain's FEATURES expanded on load, nothing stored ──────────────────

        private const string BaseFeaturesJson =
            "\"features\":[{\"key\":\"tr\",\"kind\":\"ground\",\"template\":\"ditch\",\"points\":[[20,40],[40,40]]},"
          + "{\"key\":\"br\",\"kind\":\"bridge\",\"points\":[[60,10],[60,30]]}]";

        private string FolderWithFeatures(string hrotFeatures)
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllText(Path.Combine(_folder, "terrain.json"), "{\"schemaVersion\":2,\"origin\":{\"lat\":52.52,\"lon\":13.405,\"alt\":0.0},\"name\":\"carve\",\"world\":\"carve.world.geojson\"}");
            File.WriteAllText(Path.Combine(_folder, "carve.world.geojson"),
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,80,80],\"groundZ\":5" + (hrotFeatures.Length > 0 ? "," + hrotFeatures : "") + "},\"features\":[]}");
            return _folder;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13038</c> (VT-8) — a base terrain that DECLARES a trench and a bridge (<c>hrot.features</c>, the placed-feature form a scenario stores) has, once loaded, the trench's V in its ground (−4 m at the line), its BOARDS (a
        /// walkable slab 1.5 m under the natural ground) and the bridge's deck over the flat ground; the SAME world with no declaration has none of them; the file stores no part (no slab / ramp / V record in it).
        /// 🔴 Red-proofs: <c>ReadWorld</c> not calling <c>BaseFeatures.Expand</c> ⇒ no boards, no deck · the boards left out of the trench's expansion ⇒ no boards.
        /// </summary>
        [Fact]
        public void CE13038_ABaseTerrainsDeclaredTrenchAndBridge_AreExpandedOnLoad_BoardsAndDeckExist_NothingStored()
        {
            var w = Load(FolderWithFeatures(BaseFeaturesJson));
            string text = File.ReadAllText(Path.Combine(_folder, "carve.world.geojson"));
            Assert.Contains("\"ditch\"", text, StringComparison.Ordinal);               // the declaration is what the file holds
            Assert.Equal(5f - 4f, w.GroundHeightAt(30f, 40f), 2);                        // the V, 4 m under the natural 5
            Assert.Equal(5f, w.GroundHeightAt(30f, 43f), 2);                             // natural beside it
            Assert.Equal(5f - 1.5f, w.SurfaceZ(30f, 40f, 5f + 2.8f), 2);                 // the boards, 1.5 m under the natural ground
            Assert.True(w.SurfaceZ(60f, 20f, 5f + 3f) > 5.4f, "the bridge's deck stands over the ground");
            Assert.Contains(w.GroundShapes, g => g.Mode == GroundShapeMode.V && g.Obstacle);
            // the same terrain, nothing declared
            var bare = Load(FolderWithFeatures(string.Empty));
            Assert.Equal(5f, bare.SurfaceZ(30f, 40f, 5f + 2.8f), 2);
            Assert.Equal(5f, bare.SurfaceZ(60f, 20f, 5f + 3f), 2);
            // nothing expanded is stored: the file holds the two declarations and no part
            Assert.DoesNotContain("slab", text, StringComparison.Ordinal);
            Assert.DoesNotContain("ramp", text, StringComparison.Ordinal);
        }

        /// <summary>
        /// ⭐ <c>CE-11128</c> (gateway R-175) — a base terrain's own trench is the same feature as a scenario's, so its PARTS reach an image generator the same way: <see cref="ScenarioTerrain.PartsOf"/> of the loaded
        /// terrain lists the trench's boards (material <c>boards</c>, 1.5 m under the natural ground) and the bridge's deck; they stay listed once a scenario is merged on top (beside the scenario's own part), and the
        /// base's carved ground is NOT sent as a height patch (it is in the terrain export). 🔴 Red-proof: <c>BaseFeatures.Expand</c> not attaching its world ⇒ no base part.
        /// </summary>
        [Fact]
        public void CE11128_ABaseTerrainsOwnTrench_ItsPartsAreListedLikeAScenarios_AlsoUnderAScenario()
        {
            var w = Load(FolderWithFeatures(BaseFeaturesJson));
            var parts = ScenarioTerrain.PartsOf(w);
            var boards = parts.Where(p => p.Label.StartsWith("tr/boards/", StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(boards);
            Assert.All(boards, b => { Assert.Equal(ScenarioPartKind.Slab, b.Kind); Assert.Equal("boards", b.Material); Assert.All(b.Points, q => Assert.Equal(5f - 1.5f, q.Z, 2)); });
            Assert.Contains(parts, p => p.Label.StartsWith("br/", StringComparison.Ordinal) && p.Kind == ScenarioPartKind.Slab);
            Assert.Empty(ScenarioTerrain.HeightPatches(w));

            // a scenario merged on top: its own wall AND the base's boards
            string wall = "{\"type\":\"Feature\",\"properties\":{\"kind\":\"wall\",\"label\":\"sc/0\",\"height\":2,\"thickness\":0.3,\"material\":\"brick\"},\"geometry\":{\"type\":\"LineString\",\"coordinates\":[[10,70],[30,70]]}}";
            string doc = "{\"type\":\"FeatureCollection\",\"features\":[" + wall + "]}";
            var overlay = TerrainWorldParser.Parse(doc, "carve", new TerrainAssets(), w.Height);
            overlay.AttachOverlayJson(doc);
            var merged = TerrainWorldMerge.Merge(w, overlay);
            var both = ScenarioTerrain.PartsOf(merged);
            Assert.Contains(both, p => p.Label == "sc/0" && p.Kind == ScenarioPartKind.Wall);
            Assert.Equal(boards.Count, both.Count(p => p.Label.StartsWith("tr/boards/", StringComparison.Ordinal)));
            Assert.Equal(both.Count, both.Select(p => p.Label).Distinct().Count());

            // a terrain with nothing declared lists nothing
            Assert.Empty(ScenarioTerrain.PartsOf(Load(FolderWithFeatures(string.Empty))));
        }
}
}
