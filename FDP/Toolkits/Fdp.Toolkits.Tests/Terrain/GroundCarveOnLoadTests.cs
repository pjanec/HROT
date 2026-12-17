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
    }
}
