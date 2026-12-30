using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-11121</c> (📄 docs/designs/IG/DESIGN_IG_Export_Tool.md §5) — <see cref="GroundExport"/>: HROT's ground as a core (the terrain's bounds on a fine grid) and a band (the apron's coarse lattice beyond it) for an external image
    /// generator. On the REAL <c>basic-desert</c> (stored at 1 m since CE-11123; a synthetic 10 m grid stands for a coarse terrain): the core is 1 m and every post is the world's own <c>GroundHeightAt</c>; a carved ground (a foxhole an overlay merged onto a flat terrain) is in the core; the band's lattice
    /// is the apron's, its posts under the core are skipped and hold the core's EDGE heights (no crack), its other posts are the world's ground. 🔴 Mutations: the band's skip-the-core dropped; the core at the stored cell
    /// instead of ≤ 1 m; the collar's margin dropped.
    /// </summary>
    public class GroundExportTests
    {
        private static TerrainWorld Load(string name)
        {
            var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), name);
            string def = Path.Combine(folder, "terrain.json");
            var definition = TerrainFolderWorld.ReadDefinition(def);
            return TerrainFolderWorld.ReadWorld(def, definition, definition.Name ?? name)!;
        }

        private static readonly Lazy<TerrainWorld> Desert = new(() => Load("basic-desert"));

        [Fact]
        public void TheCore_OfATerrainStoredAt10m_Is1m_AndEveryPostIsTheWorldsOwnGround()
        {
            // ⭐ CE-11123 (R-11027): every SHIPPED terrain is stored at 1 m now, so the 10 m terrain is built in code (a coarse hand-made terrain the loader still accepts)
            const int n = 61;
            var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = 3f * MathF.Sin(c * 0.3f) * MathF.Cos(r * 0.2f);
            var coarse = new TerrainWorld { Name = "coarse", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(600f, 600f), Height = new TerrainHeightGrid(Vector2.Zero, 10f, n, n, z) };
            AssertCoreIsTheWorldsGround(coarse, 601);
            Assert.Equal(1f, Desert.Value.Grid()!.CellSize);           // the shipped basic-desert is stored at 1 m
            AssertCoreIsTheWorldsGround(Desert.Value, 601);
            // a terrain stored FINER than the request keeps its own cell
            Assert.Equal(0.5f, GroundExport.CoreCellOf(new TerrainWorld { Height = new TerrainHeightGrid(Vector2.Zero, 0.5f, 3, 3, new float[9]) }, 1f));
            Assert.Equal(1f, GroundExport.CoreCellOf(new TerrainWorld(), 1f));   // a flat terrain: the request
        }

        private static void AssertCoreIsTheWorldsGround(TerrainWorld w, int posts)
        {
            var core = GroundExport.Core(w, 1f);
            Assert.Equal(1f, core.Cell);                         // min(1 m, the stored cell)
            Assert.Equal(posts, core.Cols); Assert.Equal(posts, core.Rows);
            Assert.Equal(w.BoundsMin, core.Origin);
            int bad = 0;
            for (int r = 0; r < core.Rows; r++)
                for (int c = 0; c < core.Cols; c++)
                    if (core.Tiles[c, r] != w.GroundHeightAt(core.X(c), core.Y(r))) bad++;
            Assert.Equal(0, bad);
        }

        /// <summary>A flat terrain with a FOXHOLE (a <c>ground</c> shape of an overlay merged the way a node merges it): the core at 1 m holds the hole; the same terrain unmerged does not.</summary>
        [Fact]
        public void ACarvedGround_AppearsInTheCore_AtOneMetre()
        {
            const string Flat = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,40,40],\"groundZ\":5},\"features\":[]}";
            const string Hole = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,40,40],\"groundZ\":5},\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"ground\",\"mode\":\"lower\",\"value\":1.5},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[18,18],[22,18],[22,22],[18,22],[18,18]]]}}]}";
            var @base = TerrainWorldParser.Parse(Flat, "flat");
            var merged = TerrainWorldMerge.Merge(@base, TerrainWorldParser.Parse(Hole, "flat"));
            var plain = GroundExport.Core(@base, 1f);
            var carved = GroundExport.Core(merged, 1f);
            Assert.Equal(1f, carved.Cell);
            int at = 20;
            Assert.Equal(5f, plain.Tiles[at, at]);
            Assert.True(carved.Tiles[at, at] < 5f - 1f, $"the core's post at the hole's centre is {carved.Tiles[at, at]}");
            Assert.Equal(5f, carved.Tiles[2, 2]);   // away from the hole
            for (int r = 0; r < carved.Rows; r++)
                for (int c = 0; c < carved.Cols; c++)
                    Assert.Equal(merged.GroundHeightAt(carved.X(c), carved.Y(r)), carved.Tiles[c, r]);
        }

        [Fact]
        public void TheBand_IsTheAprons40mLattice_PostsUnderTheCoreHoldTheCoresEdgeHeight_TheRestIsTheWorldsGround()
        {
            var w = Desert.Value;
            var core = GroundExport.Core(w, 1f);
            var band = GroundExport.Band(w, 40f, 800f);
            var lat = TerrainWorldMesh.ApronLatticeOf(w, 800f);
            Assert.Equal(40f, band.Cell);
            Assert.Equal(new Vector2(lat.Gi0 * 40f, lat.Gj0 * 40f), band.Origin);
            Assert.Equal((lat.Gi1 - lat.Gi0 + 1, lat.Gj1 - lat.Gj0 + 1), (band.Cols, band.Rows));
            // the collar's margin: its outer lattice lines lie 20..60 m clear of the terrain (the apron's rule)
            Assert.InRange(w.BoundsMin.X - lat.Ci0 * 40f, 20f, 60f); Assert.InRange(lat.Ci1 * 40f - w.BoundsMax.X, 20f, 60f);
            Assert.InRange(w.BoundsMin.Y - lat.Cj0 * 40f, 20f, 60f); Assert.InRange(lat.Cj1 * 40f - w.BoundsMax.Y, 20f, 60f);
            int skipped = 0, real = 0;
            for (int r = 0; r < band.Rows; r++)
                for (int c = 0; c < band.Cols; c++)
                {
                    int i = lat.Gi0 + c, j = lat.Gj0 + r;
                    float x = band.X(c), y = band.Y(r);
                    if (GroundExport.IsSkipped(lat, i, j))
                    {
                        skipped++;
                        // the core's EDGE height: the core post at the nearest point of the terrain's bounds
                        float ex = Math.Clamp(x, w.BoundsMin.X, w.BoundsMax.X), ey = Math.Clamp(y, w.BoundsMin.Y, w.BoundsMax.Y);
                        int cc = (int)MathF.Round((ex - core.Origin.X) / core.Cell), cr = (int)MathF.Round((ey - core.Origin.Y) / core.Cell);
                        Assert.Equal(core.Tiles[cc, cr], band.Tiles[c, r]);
                    }
                    else { real++; Assert.Equal(w.GroundHeightAt(x, y), band.Tiles[c, r]); }
                }

            Assert.Equal((lat.Ci1 - lat.Ci0 - 1) * (lat.Cj1 - lat.Cj0 - 1), skipped);
            Assert.True(real > skipped);
        }

        /// <summary>On a SLOPED terrain: every skipped post holds the ground at the nearest point of the terrain's bounds (the core's edge height); the ground beyond the edge is NOT the edge's, so the rule is what puts the edge height there.</summary>
        [Fact]
        public void TheBand_OnASlopedTerrain_HoldsTheEdgeHeightUnderTheCore_NotTheInteriorGround()
        {
            const int N = 41;   // 200 m at 5 m, z = 0.2 * x
            var z = new float[N * N];
            for (int r = 0; r < N; r++) for (int c = 0; c < N; c++) z[r * N + c] = 0.2f * c * 5f;
            var w = new TerrainWorld { Name = "slope", BoundsMin = new Vector2(10f, 10f), BoundsMax = new Vector2(210f, 210f), Height = new TerrainHeightGrid(new Vector2(10f, 10f), 5f, N, N, z) };   // offset bounds: lattice lines fall in the 20..60 m margin
            var band = GroundExport.Band(w, 40f, 400f);
            var lat = TerrainWorldMesh.ApronLatticeOf(w, 400f);
            // posts inside the collar rectangle but OUTSIDE the terrain hold the edge height at the nearest bounds point, every one
            int skippedOutside = 0;
            for (int r = 0; r < band.Rows; r++)
                for (int c = 0; c < band.Cols; c++)
                {
                    int i = lat.Gi0 + c, j = lat.Gj0 + r;
                    if (!GroundExport.IsSkipped(lat, i, j)) continue;
                    float x = band.X(c), y = band.Y(r);
                    float ex = Math.Clamp(x, 10f, 210f), ey = Math.Clamp(y, 10f, 210f);
                    Assert.Equal(w.GroundHeightAt(ex, ey), band.Tiles[c, r]);
                    if (x != ex || y != ey) skippedOutside++;
                }

            Assert.True(skippedOutside > 0);
            Assert.NotEqual(w.GroundHeightAt(210f, 90f), w.GroundHeightAt(250f, 90f));   // the ground out there is not the edge's: the rule is what puts the edge height under the collar
        }

        [Fact]
        public void TheExport_IsDeterministic_AndTheManifestNamesTheStores()
        {
            var w = Desert.Value;
            byte[] Bytes(GroundExport.Part p) { using var ms = new MemoryStream(); p.Write(ms); return ms.ToArray(); }
            Assert.Equal(Bytes(GroundExport.Core(w, 1f)), Bytes(GroundExport.Core(w, 1f)));
            Assert.Equal(Bytes(GroundExport.Band(w, 40f, 800f)), Bytes(GroundExport.Band(w, 40f, 800f)));
            var core = GroundExport.Core(w, 1f); var band = GroundExport.Band(w, 40f, 800f);
            string json = GroundExport.Manifest(w, core, band, 800f, "abc123");
            Assert.Equal(json, GroundExport.Manifest(w, core, band, 800f, "abc123"));
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            Assert.Equal("basic-desert", root.GetProperty("terrain").GetString());
            Assert.Equal("abc123", root.GetProperty("commit").GetString());
            Assert.Equal(1.0, root.GetProperty("core").GetProperty("cell").GetDouble());
            Assert.Equal(601, root.GetProperty("core").GetProperty("cols").GetInt32());
            Assert.Equal(40.0, root.GetProperty("band").GetProperty("cell").GetDouble());
            // the heights round-trip through the HRTH v1 store the clients already read
            using var s = new MemoryStream(Bytes(core));
            var back = TerrainHeightTiles.Read(s, "core", out var origin, out float cell);
            Assert.Equal((core.Origin, core.Cell, core.Cols, core.Rows), (origin, cell, back.Cols, back.Rows));
            Assert.Equal(core.Tiles[300, 300], back[300, 300]);
        }

        // A 400 m square, 10 m posts: the south under a sea (-30 m), the north edge land (+10 m); the field beyond it (a SUMO net's ground) stands at +20 m.
        private static TerrainWorld Shore(bool sea)
        {
            const int n = 41;
            var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = sea && r * 10 < 300 ? -30f : 10f;
            var surfaces = !sea ? Array.Empty<TerrainSurface>() : TerrainWorldParser.Parse(
                """{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0},"geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,290],[0,290],[0,0]]]}}]}""", "shore").Surfaces;
            var w = new TerrainWorld { Name = "shore", BoundsMin = Vector2.Zero, BoundsMax = new Vector2(400f), Surfaces = surfaces, Height = new TerrainHeightGrid(Vector2.Zero, 10f, n, n, z) };
            w.AttachBeyond(new BeyondGround((x, y) => 20f, new[] { new Vector2(100, 100), new Vector2(200, 100), new Vector2(200, 200), new Vector2(100, 200) }));
            return w;
        }

        /// <summary>
        /// ⭐ <c>CE-5505</c> — beyond a sea edge the band is the sea bed (the edge's own depth, never a rise toward the field or into hills), and the manifest names the
        /// sea level; beyond the land edge it is as with no sea. 🔴 Red-proof: <c>BeyondGround.HeightAt</c> ignoring the sea level ⇒ band posts off the sea edge stand above it.
        /// </summary>
        [Fact]
        public void CE5505_BeyondASeaEdge_TheBandIsTheSeaBed_AndTheManifestNamesTheSeaLevel()
        {
            var w = Shore(sea: true);
            var core = GroundExport.Core(w, 1f);
            var band = GroundExport.Band(w, 40f, 800f);
            var dry = GroundExport.Band(Shore(sea: false), 40f, 800f);
            int sea = 0, land = 0;
            for (int r = 0; r < band.Rows; r++)
                for (int c = 0; c < band.Cols; c++)
                {
                    float x = band.X(c), y = band.Y(r), h = band.Tiles[c, r];
                    if (Math.Clamp(y, 0f, 400f) < 290f) { Assert.True(h == -30f, $"({x}, {y}): {h} off a sea edge"); sea++; }
                    else if (y > 500f && x > 0f && x < 400f) { Assert.Equal(dry.Tiles[c, r], h); land++; }   // off the land edge: as with no sea
                }
            Assert.True(sea > 100 && land > 20, $"{sea} sea posts, {land} land posts");
            using var doc = JsonDocument.Parse(GroundExport.Manifest(w, core, band, 800f, "abc"));
            Assert.Equal(0.0, doc.RootElement.GetProperty("band").GetProperty("seaLevel").GetDouble());
        }

        /// <summary>⭐ <c>CE-5505</c> — a terrain with no sea: every post beyond it is the ground as it was (edge, the field's pull, the hills), and the manifest names no sea level.</summary>
        [Fact]
        public void CE5505_ALandTerrainsBand_IsUnchanged()
        {
            var w = Shore(sea: false);
            var band = GroundExport.Band(w, 40f, 800f);
            var beyond = w.Beyond!;
            int checkedPosts = 0;
            for (int r = 0; r < band.Rows; r++)
                for (int c = 0; c < band.Cols; c++)
                {
                    float x = band.X(c), y = band.Y(r), cx = Math.Clamp(x, 0f, 400f), cy = Math.Clamp(y, 0f, 400f), d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    if (d == 0f) continue;
                    float level = 10f + (20f - 10f) * BeyondGround.Ramp(d);
                    Assert.Equal(level + BeyondGround.Hills(x, y) * BeyondGround.Ramp(d) * BeyondGround.Ramp(beyond.DistanceToField(x, y)), band.Tiles[c, r]);
                    checkedPosts++;
                }
            Assert.True(checkedPosts > 500);
            Assert.DoesNotContain("seaLevel", GroundExport.Manifest(w, GroundExport.Core(w, 1f), band, 800f, "abc"));
        }

        /// <summary>
        /// ⭐ <c>CE-5506</c> — a runway in a terrain folder, read the way a node reads it: the surfaces export holds HROT's own expansion, <c>paved</c> surfaces along the
        /// whole centreline carrying the runway's key and width. 🔴 Red-proof: the parser not keeping a surface's label ⇒ no paved surface names its runway.
        /// </summary>
        [Fact]
        public void CE5506_TheSurfacesExport_CarriesTheExpandedRunwayAsPaved()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ce5506-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "w.world.geojson"),
                    """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,2000,400],"groundZ":0,"features":[{"key":"runway-0","kind":"Runway","pad":45,"points":[[200,200],[1800,200]]}]},"features":[{"type":"Feature","properties":{"kind":"surface","surface":"sand","label":"beach"},"geometry":{"type":"Polygon","coordinates":[[[0,0],[50,0],[50,50],[0,0]]]}}]}""");
                File.WriteAllText(Path.Combine(dir, "terrain.json"), """{"schemaVersion":1,"name":"strip","world":"w.world.geojson"}""");
                string def = Path.Combine(dir, "terrain.json");
                var w = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "strip")!;

                using var ms = new MemoryStream();
                SurfaceExport.Write(ms, w, "abc");
                using var doc = JsonDocument.Parse(ms.ToArray());
                var features = doc.RootElement.GetProperty("features").EnumerateArray().ToList();
                Assert.Contains(features, f => f.GetProperty("properties").GetProperty("kind").GetString() == "sand" && f.GetProperty("properties").GetProperty("label").GetString() == "beach");
                var paved = features.Where(f => f.GetProperty("properties").GetProperty("kind").GetString() == "paved").ToList();
                Assert.All(paved, f => Assert.Equal(45.0, f.GetProperty("properties").GetProperty("runwayWidth").GetDouble()));
                var rings = paved.Select(f => f.GetProperty("geometry").GetProperty("coordinates")[0].EnumerateArray().Select(q => new Vector2(q[0].GetSingle(), q[1].GetSingle())).ToArray()).ToList();
                for (float x = 201f; x < 1800f; x += 50f) Assert.Contains(rings, r => PolygonMath.Contains(r, new Vector2(x, 200f)));
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
