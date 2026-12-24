using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-4365</c> (L-3, docs/DESIGN_Terrain_Height.md §9) — the large height store: the tiles answer every post exactly, the binary
    /// store round-trips bit for bit, a terrain read from a <c>.heights</c> answers <c>GroundHeightAt</c> exactly as the same terrain from its
    /// <c>.asc</c>, and the resampler interpolates and fills NODATA.
    /// </summary>
    public class HeightStoreTests
    {
        private static float F(int c, int r) => 450f + 0.37f * c - 0.21f * r + 3f * MathF.Sin(c * 0.1f) * MathF.Cos(r * 0.07f);

        [Fact]
        public void CE4365_TheTiles_AnswerEveryPost_AcrossTileEdges()
        {
            const int cols = 300, rows = 700;   // neither a multiple of the tile: partial tiles east and north
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[r * cols + c] = F(c, r);
            var g = new TerrainHeightGrid(new Vector2(-10f, 5f), 2f, cols, rows, z);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    Assert.Equal(z[r * cols + c], g[c, r]);
            Assert.Equal(z.Min(), g.MinZ);
            Assert.Equal(z.Max(), g.MaxZ);
            Assert.Equal(2, g.Tiles.TilesX);
            Assert.Equal(3, g.Tiles.TilesY);
        }

        [Fact]
        public void CE4365_TheStore_RoundTripsBitForBit()
        {
            const int cols = 513, rows = 260;
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[r * cols + c] = F(c, r);
            var g = new TerrainHeightGrid(new Vector2(12.5f, -7f), 1f, cols, rows, z);
            using var ms = new MemoryStream();
            g.WriteStore(ms);
            ms.Position = 0;
            var back = TerrainHeightGrid.ReadStore(ms, "mem");
            Assert.Equal(g.Origin, back.Origin);
            Assert.Equal(g.CellSize, back.CellSize);
            Assert.Equal((g.Cols, g.Rows), (back.Cols, back.Rows));
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) Assert.Equal(g[c, r], back[c, r]);
            Assert.Equal(g.MinZ, back.MinZ);
            Assert.Equal(g.MaxZ, back.MaxZ);
        }

        [Fact]
        public void CE4365_ATruncatedOrForeignStore_IsRefusedByName()
        {
            var g = new TerrainHeightGrid(Vector2.Zero, 1f, 3, 3, new float[9]);
            using var ms = new MemoryStream();
            g.WriteStore(ms);
            var cut = new MemoryStream(ms.ToArray(), 0, (int)ms.Length - 10);
            Assert.Contains("truncated", Assert.Throws<InvalidDataException>(() => TerrainHeightGrid.ReadStore(cut, "cut.heights")).Message);
            var junk = new MemoryStream(new byte[64]);
            Assert.Contains("junk.heights", Assert.Throws<InvalidDataException>(() => TerrainHeightGrid.ReadStore(junk, "junk.heights")).Message);
        }

        /// <summary>An ESRI ASCII grid terrain (the format a small hand-made terrain may still use) read twice: its own .asc, and the same grid as a .heights store — GroundHeightAt
        /// and the ground trace agree everywhere (the store changes no caller). ⭐ CE-11123 (R-11027): every SHIPPED terrain is now a store (basic-desert, highway-rest and air-range
        /// were the last .asc ones), so the .asc side is a synthetic ridge-and-wadi relief of basic-desert's old shape (61 × 61 at 10 m).</summary>
        [Fact]
        public void CE4365_ATerrainFromItsStore_AnswersAsFromItsAsc()
        {
            const int n = 61;
            var asc = new System.Text.StringBuilder($"ncols {n}\nnrows {n}\nxllcenter 0\nyllcenter 0\ncellsize 10\nNODATA_value -9999\n");
            for (int row = 0; row < n; row++)
            {
                float y = (n - 1 - row) * 10f;   // north row first
                var cells = new string[n];
                for (int c = 0; c < n; c++)
                {
                    float x = c * 10f;
                    float h = 10f * MathF.Max(0f, 1f - MathF.Abs(y - 210f) / 50f) * MathF.Max(0f, 1f - MathF.Max(MathF.Max(230f - x, 0f), MathF.Max(x - 320f, 0f)) / 50f) - 3f * MathF.Max(0f, 1f - MathF.Abs(x - 520f) / 25f);
                    cells[c] = h.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                }
                asc.Append(string.Join(' ', cells)).Append('\n');
            }

            const string worldText = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[0,0,600,600],\"groundZ\":0,\"heightGrid\":\"relief.height.asc\"},\"features\":[]}";
            var ascAssets = new TerrainAssets { ReadFile = f => f == "relief.height.asc" ? asc.ToString() : null };
            var fromAsc = TerrainWorldParser.Parse(worldText, "relief", ascAssets);
            Assert.NotNull(fromAsc.Grid());

            using var store = new MemoryStream();
            fromAsc.Grid()!.WriteStore(store);
            byte[] bytes = store.ToArray();
            var storeAssets = new TerrainAssets { OpenFile = f => f == "relief.heights" ? new MemoryStream(bytes) : null };
            string storeWorld = worldText.Replace("relief.height.asc", "relief.heights");
            Assert.NotEqual(worldText, storeWorld);
            var fromStore = TerrainWorldParser.Parse(storeWorld, "relief", storeAssets);

            var rng = new Random(4365);
            var lo = fromAsc.BoundsMin; var hi = fromAsc.BoundsMax;
            for (int i = 0; i < 5000; i++)
            {
                float x = lo.X + (float)rng.NextDouble() * (hi.X - lo.X), y = lo.Y + (float)rng.NextDouble() * (hi.Y - lo.Y);
                Assert.Equal(fromAsc.GroundHeightAt(x, y), fromStore.GroundHeightAt(x, y));
                var a = new Vector3(x, y, fromAsc.GroundHeightAt(x, y) + 1.7f);
                float x2 = lo.X + (float)rng.NextDouble() * (hi.X - lo.X), y2 = lo.Y + (float)rng.NextDouble() * (hi.Y - lo.Y);
                var b = new Vector3(x2, y2, fromAsc.GroundHeightAt(x2, y2) + 1.7f);
                Assert.Equal(fromAsc.Grid().Crosses(a, b), fromStore.Grid()!.Crosses(a, b));
            }
        }

        [Fact]
        public void CE4365_TheResampler_Interpolates_AndFillsNoData()
        {
            // a 0.5 m source raster (north row first) of z = 100 + x + 2y over [0, 10] × [0, 10]; a NODATA block at the east edge
            const int n = 21; const float noData = -9999f;
            var src = new float[n * n];
            for (int row = 0; row < n; row++)
                for (int c = 0; c < n; c++)
                {
                    double x = c * 0.5, y = 10 - row * 0.5;
                    src[row * n + c] = (float)(100 + x + 2 * y);
                }
            for (int row = 8; row < 13; row++) for (int c = 17; c < n; c++) src[row * n + c] = noData;
            var z = TerrainHeightGrid.Resample(src, n, n, 0, 10, 0.5, 0.5, noData, 0, 0, 11, 11, 1.0, out long filled);
            Assert.Equal(100f + 3 + 2 * 4, z[4 * 11 + 3], 3);          // (3, 4): a plane is reproduced exactly
            Assert.Equal(100f + 5 + 2 * 1.0f, z[1 * 11 + 5], 3);
            Assert.True(filled > 0);
            Assert.DoesNotContain(z, v => v == noData || v == 0f);       // no cliff: every filled post took a real height
            Assert.InRange(z[5 * 11 + 10], 100f, 140f);
        }


        // ── CE-4596 (P-0; docs/DESIGN_Ground_Patches_And_Road_Blockage.md §9.1 V-5) — a patch copies only the tiles it touches ─────────

        private static TerrainHeightGrid Grid(int cols, int rows)
        {
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[r * cols + c] = F(c, r);
            return new TerrainHeightGrid(new Vector2(-10f, 5f), 1f, cols, rows, z);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4596</c> (V-5) — a crater-sized patch (30 × 30 posts) inside ONE tile copies that tile only: every other tile is the very same
        /// array as before; the patched posts answer the patch, the rest the old heights; the old grid is unchanged. 🔴 Red-proof: clone every tile in
        /// <c>TerrainHeightTiles.Patched</c> ⇒ the "shares" assertion fails.
        /// </summary>
        [Fact]
        public void CE4596_APatch_CopiesOnlyTheTilesItTouches_AndLeavesTheOldGridAlone()
        {
            var g = Grid(700, 600);   // 3 × 3 tiles, partial east and north
            var p = g.Patched(300, 300, 329, 329, (c, r, z) => z - 5f);   // inside tile (1, 1)
            for (int ty = 0; ty < g.Tiles.TilesY; ty++)
                for (int tx = 0; tx < g.Tiles.TilesX; tx++)
                    Assert.Equal(tx != 1 || ty != 1, p.Tiles.SharesTile(g.Tiles, tx, ty));
            Assert.Equal(F(310, 310) - 5f, p[310, 310]);
            Assert.Equal(F(310, 310), g[310, 310]);       // the old grid is untouched (immutable)
            Assert.Equal(F(299, 310), p[299, 310]);       // just outside the patch
            Assert.Equal(F(330, 329), p[330, 329]);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-4596</c> (V-5) — after patches across tile and block edges, at the grid's north-east corner, and one that LOWERS the highest
        /// post, every block maximum (the sight skip) and the MinZ / MaxZ equal a fresh grid built from the same posts; a patch on the last column
        /// also rewrites the padding that repeats it. 🔴 Red-proof: skip the block recompute in the patched constructor ⇒ the block assertion fails;
        /// keep the old MaxZ ⇒ the lowered-peak assertion fails.
        /// </summary>
        [Fact]
        public void CE4596_APatchedGrid_HasTheBlocksAndRangeOfAFreshOne()
        {
            var g = Grid(700, 600);
            int peakC = 0, peakR = 0; float peak = float.MinValue;
            for (int r = 0; r < 600; r++) for (int c = 0; c < 700; c++) if (g[c, r] > peak) { peak = g[c, r]; peakC = c; peakR = r; }
            var p = g.Patched(250, 240, 270, 275, (c, r, z) => z + 40f)              // across a tile edge (256) and block edges
                     .Patched(690, 590, 699, 599, (c, r, z) => z - 30f)              // the north-east corner
                     .Patched(peakC - 2, peakR - 2, peakC + 2, peakR + 2, (c, r, z) => -100f)   // lower the highest post (and below the lowest)
                     .Patched(512, 0, 512, 0, (c, r, z) => z);                        // a single post on a tile edge, unchanged
            var z2 = new float[700 * 600];
            for (int r = 0; r < 600; r++) for (int c = 0; c < 700; c++) z2[r * 700 + c] = p[c, r];
            var fresh = new TerrainHeightGrid(g.Origin, g.CellSize, 700, 600, z2);
            Assert.Equal(fresh.MinZ, p.MinZ);
            Assert.Equal(fresh.MaxZ, p.MaxZ);
            Assert.True(p.MaxZ < peak, "the lowered peak no longer counts");
            var (bx, by) = p.BlockCount;
            for (int y = 0; y < by; y++) for (int x = 0; x < bx; x++) Assert.Equal(fresh.BlockMaximum(x, y), p.BlockMaximum(x, y));
            Assert.Equal(p[699, 599], p.Tiles[767, 767]);   // the padding past the north-east edge repeats the patched edge post
            Assert.Equal(p.Sample(-10f + 695.5f, 5f + 595.5f), fresh.Sample(-10f + 695.5f, 5f + 595.5f));
        }

        /// <summary>⭐ <c>CE-4596</c> (R-2084) — reading a patched grid allocates nothing (the per-frame ground height of every mover).</summary>
        [Fact]
        public void CE4596_ReadingAPatchedGrid_AllocatesNothing()
        {
            var p = Grid(700, 600).Patched(100, 100, 400, 400, (c, r, z) => z + 1f);
            float sink = 0f;
            void Run() { for (int i = 0; i < 2000; i++) sink += p.Sample(-10f + (i * 7) % 690, 5f + (i * 13) % 590) + p[(i * 3) % 700, (i * 5) % 600]; }
            Run();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int k = 0; k < 20; k++) Run();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
            Assert.NotEqual(0f, sink);
        }


        /// <summary>
        /// ⭐⭐ <c>CE-4403</c> (G-1, G-6) — THE ground-patch rule has two entry points and one answer: two overlapping pads on a slope applied in place to the posts
        /// (the importer) and through the copy-on-write grid (runtime) give the same heights, in either order (each only lowers: the minimum), never above the
        /// natural ground. 🔴 Red-proof: let <c>GroundPatches.Target</c> fill (drop the <c>z &lt;= patch.Z</c> guard) ⇒ the "never above" assertion fails.
        /// </summary>
        [Fact]
        public void CE4403_TheGroundPatchRule_OneAnswer_InPlace_OrCopyOnWrite_InAnyOrder()
        {
            const int cols = 300, rows = 280;
            var z = new float[cols * rows];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) z[r * cols + c] = 20f + 0.15f * c - 0.05f * r;
            var g = new TerrainHeightGrid(Vector2.Zero, 1f, cols, rows, z);
            var a = GroundPatches.PadOf(new[] { new Vector2(100, 100), new Vector2(120, 100), new Vector2(120, 112), new Vector2(100, 112) }, 30f, (x, y) => g.Sample(x, y));
            var b = GroundPatches.PadOf(new[] { new Vector2(118, 104), new Vector2(130, 104), new Vector2(130, 116), new Vector2(118, 116) }, 32f, (x, y) => g.Sample(x, y));
            var inPlace = (float[])z.Clone();
            Assert.True(GroundPatches.ApplyTo(inPlace, cols, rows, Vector2.Zero, 1f, new[] { a, b }) > 0);
            var ab = GroundPatches.Apply(g, new[] { a, b });
            var ba = GroundPatches.Apply(g, new[] { b, a });
            for (int r = 80; r < 140; r++)
                for (int c = 80; c < 160; c++)
                {
                    Assert.Equal(inPlace[r * cols + c], ab[c, r]);
                    Assert.Equal(ab[c, r], ba[c, r]);
                    Assert.True(ab[c, r] <= z[r * cols + c] + 1e-6f);
                }
            Assert.Equal(30f, ab[110, 106], 3);
            Assert.True(ab.Tiles.SharesTile(g.Tiles, 0, 1) || g.Tiles.TilesY < 2);   // a far tile is shared
        }
    
        /// <summary>
        /// ⭐ CE-5093 (sparse terrain B2 ③, DESIGN_Sparse_Terrain_Build §12, D4) — a world file whose <c>hrot.outer.heightGrid</c> names a store loads with that
        /// OUTER ground attached: inside the bounds the fine grid, out beyond the seam the outer's heights; a missing store or a non-store name fails LOUDLY.
        /// 🔴 Red-proof: the parser not reading hrot.outer ⇒ no outer, the ground out there is the default hills.
        /// </summary>
        [Fact]
        public void CE5093_AWorldFileNamesItsOuter_AndLoadsWithIt()
        {
            int n = 61; var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = 40f + 0.05f * (-600f + c * 20f);
            using var ms = new MemoryStream();
            new TerrainHeightGrid(new System.Numerics.Vector2(-600f, -600f), 20f, n, n, z).WriteStore(ms);
            byte[] bytes = ms.ToArray();
            var assets = new TerrainAssets { OpenFile = f => f == "t.outer.heights" ? new MemoryStream(bytes) : null };
            const string world = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":2,\"bounds\":[0,0,100,100],\"groundZ\":5,\"outer\":{\"heightGrid\":\"t.outer.heights\"}},\"features\":[]}";
            var w = TerrainWorldParser.Parse(world, "t", assets);
            Assert.NotNull(w.Outer);
            Assert.Equal(5f, w.GroundHeightAt(50f, 50f), 3);                        // inside: the world's own ground
            Assert.Equal(40f + 0.05f * -400f, w.GroundHeightAt(-400f, 50f), 2);       // out on the outer: its heights
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world, "t", new TerrainAssets { OpenFile = _ => null }));
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world.Replace("t.outer.heights", "t.outer.asc"), "t", assets));
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world.Replace("\"schemaVersion\":2", "\"schemaVersion\":1"), "t", assets));   // ⭐ CE-5094 — a sparse world says 2
        }

        private static byte[] Store(float x0, float y0, float cell, int n, Func<float, float, float> z)
        {
            var h = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) h[r * n + c] = z(x0 + c * cell, y0 + r * cell);
            using var ms = new MemoryStream();
            new TerrainHeightGrid(new System.Numerics.Vector2(x0, y0), cell, n, n, h).WriteStore(ms);
            return ms.ToArray();
        }

        /// <summary>
        /// ⭐ CE-5094 (sparse terrain B4, §12, D4) — a world file whose <c>hrot.insets</c> names two stores and whose <c>hrot.outer</c> names a third loads as a SPARSE
        /// terrain: each inset's rectangle is its store's extent, each answers its own ground, the outer lies between, a piece with no base stands on the inset under
        /// it, and the bounds hold every inset. A world saying schemaVersion 1, naming a heightGrid too, or naming one inset twice fails LOUDLY.
        /// 🔴 Red-proof: the parser not reading hrot.insets ⇒ a flat terrain, no insets.
        /// </summary>
        [Fact]
        public void CE5094_AWorldFileNamesItsInsets_AndLoadsAsASparseTerrain()
        {
            var files = new Dictionary<string, byte[]>
            {
                ["s.village.heights"] = Store(0f, 0f, 1f, 201, (x, y) => 12f),
                ["s.farm.heights"] = Store(1000f, 0f, 2f, 101, (x, y) => 20f + 0.01f * (x - 1000f)),
                ["s.outer.heights"] = Store(-1000f, -1000f, 20f, 161, (x, y) => 3f),
            };
            var assets = new TerrainAssets { OpenFile = f => files.TryGetValue(f, out var b) ? new MemoryStream(b) : null };
            const string world = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":2,\"bounds\":[-1000,-1000,2200,2200],\"groundZ\":0,"
                + "\"outer\":{\"heightGrid\":\"s.outer.heights\"},\"insets\":[{\"name\":\"village\",\"heightGrid\":\"s.village.heights\"},{\"name\":\"farm\",\"heightGrid\":\"s.farm.heights\"}]},"
                + "\"features\":[{\"type\":\"Feature\",\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[1100,100],[1110,100],[1110,110],[1100,110],[1100,100]]]},\"properties\":{\"kind\":\"prism\",\"height\":3,\"label\":\"hut\"}}]}";
            var w = TerrainWorldParser.Parse(world, "s", assets);
            Assert.Equal(new[] { "village", "farm" }, w.Insets.Select(i => i.Name).ToArray());
            Assert.Equal(new System.Numerics.Vector2(1000f, 0f), w.Insets[1].Min);
            Assert.Equal(new System.Numerics.Vector2(1200f, 200f), w.Insets[1].Max);
            Assert.Equal(12f, w.GroundHeightAt(100f, 100f), 3);
            Assert.Equal(21f, w.GroundHeightAt(1100f, 100f), 3);
            Assert.Equal(3f, w.GroundHeightAt(600f, 600f), 3);
            Assert.Equal(21f, w.Prisms.Single(p => p.Label == "hut").BaseZ, 1);            // stands on the farm's ground
            Assert.True(w.BoundsMax.X >= 1200f);
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world.Replace("\"schemaVersion\":2", "\"schemaVersion\":1"), "s", assets));
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world.Replace("\"groundZ\":0,", "\"groundZ\":0,\"heightGrid\":\"s.outer.heights\","), "s", assets));
            Assert.ThrowsAny<ArgumentException>(() => TerrainWorldParser.Parse(world.Replace("\"name\":\"farm\"", "\"name\":\"village\""), "s", assets));
        }
}
}
