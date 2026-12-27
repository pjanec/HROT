using System;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-13092</c> / <c>CE-13093</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the bed profile, the stored level and depth, and THE water
    /// surface function (🔴 red-proof: waves let onto a river ⇒ the 1 m river moves ⇒ red): still at sea state 0, the same answer twice on two worlds, waves only on the sea and a lake, never past the stated height,
    /// dying out on a beach.
    /// </summary>
    public sealed class WaterSurfaceTests
    {
        /// <summary>Flat ground at 0: a SEA (level 2, stored) over x 0…400, a RIVER (no level stored ⇒ the bank rule) over x 500…520, a RIVER 1 m deep
        /// (level 1, stored) over x 600…620, y 0…400.</summary>
        private const string World = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[0,400],[0,0]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","label":"river 1"},
              "geometry":{"type":"Polygon","coordinates":[[[500,0],[520,0],[520,400],[500,400],[500,0]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":1,"label":"river 2"},
              "geometry":{"type":"Polygon","coordinates":[[[600,0],[620,0],[620,400],[600,400],[600,0]]]}}]}
            """;

        private static TerrainWorld Parse() => TerrainWorldParser.Parse(World);

        /// <summary>
        /// ⭐ <c>CE-5502</c> — the banded test of a long water ring answers exactly as <see cref="PolygonMath.Contains"/>, at random points and at points level with vertices.
        /// 🔴 Red-proof: an edge registered only in its lower band ⇒ they differ.
        /// </summary>
        [Fact]
        public void CE5502_ALongRingsBandedTest_AnswersAsTheWholeRingTest()
        {
            var rnd = new Random(7);
            var ring = new Vector2[900];
            for (int i = 0; i < ring.Length; i++)   // a jagged coast round (0, 0), quantised so many vertices share a Y
            {
                double a = i * 2 * Math.PI / ring.Length, r = 300 + 120 * Math.Sin(7 * a) + rnd.Next(-40, 40);
                ring[i] = new Vector2(MathF.Round((float)(r * Math.Cos(a))), MathF.Round((float)(r * Math.Sin(a))));
            }
            var bands = new TerrainWater.EdgeBands(ring);
            int inside = 0;
            for (int k = 0; k < 20000; k++)
            {
                var p = k % 2 == 0 ? new Vector2(rnd.Next(-500, 500), ring[rnd.Next(ring.Length)].Y)
                                   : new Vector2((float)(rnd.NextDouble() * 1000 - 500), (float)(rnd.NextDouble() * 1000 - 500));
                bool whole = PolygonMath.Contains(ring, p);
                Assert.True(whole == bands.Contains(p), $"at {p}: the ring says {whole}");
                if (whole) inside++;
            }
            Assert.InRange(inside, 1000, 19000);   // the points are on both sides
        }

        [Fact]
        public void CE13092_TheBedProfile_FallsAtTheKindsSlope_ToItsDeepest_AnAuthoredValueWins()
        {
            Assert.Equal(1f, WaterBed.DepthAt(WaterBed.River, float.NaN, float.NaN, 3f), 3);       // a river: 1 : 3
            Assert.Equal(3f, WaterBed.DepthAt(WaterBed.River, float.NaN, float.NaN, 30f), 3);      // … to 3 m
            Assert.Equal(0.25f, WaterBed.DepthAt(WaterBed.Sea, float.NaN, float.NaN, 10f), 3);     // a sea: 1 : 40 (a beach)
            Assert.Equal(30f, WaterBed.DepthAt(WaterBed.Sea, float.NaN, float.NaN, 5000f), 3);
            Assert.Equal(0.5f, WaterBed.DepthAt(WaterBed.River, 0.5f, float.NaN, 30f), 3);         // an authored depth (a ford)
            Assert.Equal(1.2f, WaterBed.DepthAt(WaterBed.Pond, float.NaN, 1f, 1.2f), 3);          // an authored slope (1 : 1) …
            Assert.Equal(1.5f, WaterBed.DepthAt(WaterBed.Pond, float.NaN, 1f, 5f), 3);            // … still to the pond's 1.5 m
            Assert.Equal(0f, WaterBed.DepthAt(null, float.NaN, float.NaN, 0f));                    // at the shore
            Assert.Equal(WaterBed.River, WaterBed.KindOf(null, "river 3"));                         // an older file: the label's first word
            Assert.Equal(WaterBed.Sea, WaterBed.KindOf("sea", "water 0"));
            Assert.Null(WaterBed.KindOf(null, "water 0"));
        }

        /// <summary>
        /// ⭐ <c>CE-2602</c> (terrain's cove review) — the gunboat's on-water filter keeps a point only where the water is DEEP enough, and LIFTS it to the water's
        /// surface (the generator placed it on the bed, so a sight test after it looked from under the water). 🔴 Red-proofs: the depth check dropped ⇒ the 2 m
        /// sea passes a 2.5 m floor; the lift dropped ⇒ the point stays at the bed (0).
        /// </summary>
        [Fact]
        public void CE2602_OnWater_KeepsOnlyDeepEnoughWater_AndLiftsThePointToTheSurface()
        {
            using var repo = new Fdp.Core.EntityRepository();
            repo.SetSingletonManaged(Parse());
            var sensor = default(Fdp.Toolkit.Spatial.Eqs.EqsSensor);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> c = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[]
            {
                new() { PositionX = 200f, PositionY = 200f, PositionZ = 0f },   // the sea's middle: 2 m deep, far from every shore
                new() { PositionX = 610f, PositionY = 200f, PositionZ = 0f },   // the 1 m river: too near its banks
            };
            new Fdp.Toolkit.Spatial.Eqs.OnWaterTest().ExecuteBatch(default, ref sensor, repo, c);
            Assert.Equal(0L, c[0].EntityId);                       // ★ kept …
            Assert.Equal(2f, c[0].PositionZ, 3);                   // ★ … and on the SURFACE (level 2), not the bed
            Assert.Equal(-1L, c[1].EntityId);
            Span<Fdp.Toolkit.Spatial.Eqs.EqsResult> deep = stackalloc Fdp.Toolkit.Spatial.Eqs.EqsResult[] { new() { PositionX = 200f, PositionY = 200f } };
            new Fdp.Toolkit.Spatial.Eqs.OnWaterTest { MinDepthMetres = 2.5f }.ExecuteBatch(default, ref sensor, repo, deep);
            Assert.Equal(-1L, deep[0].EntityId);                   // ★ 2 m is not 2.5: refused (a dry island, depth 0, the same way)
        }

        [Fact]
        public void CE13092_TheStoredLevel_IsTheLevel_TheDepthIsLevelMinusTheGround()
        {
            var w = Parse();
            var water = TerrainWater.Of(w);
            var sea = water.At(new Vector2(200, 200))!;
            Assert.Equal(WaterBed.Sea, sea.WaterKind);
            Assert.Equal(2f, water.LevelAt(w, new Vector2(200, 200)), 3);                  // the stored level, not the bank rule (−0.15)
            Assert.Equal(2f, water.DepthAt(w, new Vector2(200, 200)), 3);                  // over flat ground at 0
            Assert.Equal(WaterBed.River, water.At(new Vector2(510, 10))!.WaterKind);       // the label's kind
            Assert.Equal(-TerrainWater.BelowBank, water.LevelAt(w, new Vector2(510, 10)), 3);   // no level stored ⇒ the old bank rule
            Assert.Equal(0f, water.DepthAt(w, new Vector2(510, 10)));                       // ⇒ no depth (the measured state of every old import)
            Assert.True(float.IsNaN(water.LevelAt(w, new Vector2(450, 10))));               // dry land
            Assert.Equal(0f, water.DepthAt(w, new Vector2(450, 10)));
        }

        [Fact]
        public void CE13093_AtSeaStateZero_TheSurfaceIsTheStillLevel_Exactly()
        {
            var w = Parse();
            for (double t = 0; t < 30; t += 1.7)
                Assert.Equal(2f, WaterSurface.HeightAt(w, default, 123.4f, 210.9f, t));
            Assert.True(float.IsNaN(WaterSurface.HeightAt(w, new SeaState(2f, 6f, 90f), 450f, 10f, 3.0)));   // dry land
        }

        [Fact]
        public void CE13093_TheSurface_IsAPureFunction_TheSameOnTwoWorlds_AndTwice()
        {
            var sea = new SeaState(2f, 6f, 250f);
            var a = Parse(); var b = Parse();
            for (int i = 0; i < 50; i++)
            {
                float x = 10f + i * 7.3f, y = 30f + i * 5.1f; double t = i * 0.37;
                float ha = WaterSurface.HeightAt(a, sea, x, y, t);
                Assert.Equal(ha, WaterSurface.HeightAt(b, sea, x, y, t));   // another node's world
                Assert.Equal(ha, WaterSurface.HeightAt(a, sea, x, y, t));   // replay
            }
        }

        [Fact]
        public void CE13093_WavesMoveTheSea_WithinTheStatedHeight_ARiverStaysFlat_AndTheyDieOnTheBeach()
        {
            var w = Parse();
            var sea = new SeaState(1.5f, 5f, 0f);
            float lo = float.MaxValue, hi = float.MinValue;
            for (double t = 0; t < 60; t += 0.05)
            {
                float h = WaterSurface.HeightAt(w, sea, 200f, 200f, t);
                lo = MathF.Min(lo, h); hi = MathF.Max(hi, h);
                Assert.Equal(1f, WaterSurface.HeightAt(w, sea, 610f, 200f, t));   // a river 1 m deep: flat (currents are later)
            }
            Assert.True(hi - lo > 0.5f, $"the sea moved {hi - lo:0.00} m");
            Assert.True(hi - lo <= 1.5f + 1e-3f, $"crest to trough {hi - lo:0.00} m, the stated height 1.5 m");
            Assert.Equal(0f, WaterSurface.WaveAt(sea, 0f, 200f, 200f, 3.3));                  // no depth: no wave (a beach)
            Assert.True(MathF.Abs(WaterSurface.WaveAt(sea, 0.3f, 200f, 200f, 3.3)) <= 0.1f * 0.75f + 1e-4f);   // 10 % of the way in: a tenth of it at most
        }

        /// <summary>
        /// ⭐ <c>CE-5098</c> — a sparse world: a 1.2 km outer (20 m posts) whose south half lies 10 m below a sea level of 0, a hollow just as deep inland round
        /// (300, 300), and one 200 m inset at the origin (1 m posts, the same ground).
        /// </summary>
        internal static TerrainWorld SparseSea(string features = "")
        {
            static float Ground(float x, float y) => y < 0f || Vector2.Distance(new Vector2(x, y), new Vector2(300f, 300f)) <= 60f ? -10f : 5f;
            static TerrainHeightGrid Grid(float x0, float cell, int posts)
            {
                var z = new float[posts * posts];
                for (int r = 0; r < posts; r++) for (int c = 0; c < posts; c++) z[r * posts + c] = Ground(x0 + c * cell, x0 + r * cell);
                return new TerrainHeightGrid(new Vector2(x0), cell, posts, posts, z);
            }
            var surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[" + features + "]}", "sparse-sea").Surfaces;
            var world = new TerrainWorld
            {
                Name = "sparse-sea", BoundsMin = new Vector2(-600f), BoundsMax = new Vector2(600f), Surfaces = surfaces,
                Insets = new[] { new TerrainInset { Name = "harbour", Min = new Vector2(-100f), Max = new Vector2(100f), Height = Grid(-120f, 1f, 241) } },
            };
            var outer = new OuterGround(Grid(-600f, 20f, 61));
            outer.AttachSea(0f);
            world.AttachOuter(outer);
            return world;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5098</c> (sparse terrain B7 ①) — the OUTER sea is water with no polygon: contains, depth, level, the sea's kind, the open-water route; an
        /// inland hollow below sea level is dry, and so is an inset where it has no polygon.
        /// 🔴 Red-proofs: no flood (every low cell is sea) ⇒ the hollow is wet; the inset not excluded; <c>Overlaps</c> without the sea.
        /// </summary>
        [Fact]
        public void CE5098_TheOuterSea_IsWater_AndAnInlandHollowIsDry()
        {
            var world = SparseSea();
            var water = TerrainWater.Of(world);
            var sea = new Vector2(-400f, -400f); var hollow = new Vector2(300f, 300f);
            Assert.True(water.Any);
            Assert.True(water.Contains(sea));
            Assert.Equal(10f, water.DepthAt(world, sea), 3);
            Assert.Equal(0f, water.LevelAt(world, sea), 3);
            Assert.Equal(WaterBed.Sea, water.At(sea)!.WaterKind);
            Assert.False(water.Contains(hollow), "an inland hollow below sea level is dry");
            Assert.False(water.Contains(new Vector2(-400f, 300f)), "land");
            Assert.False(water.Contains(new Vector2(50f, -50f)), "an inset's water is its polygons");
            Assert.True(water.Overlaps(new Vector2(-420f, -420f), new Vector2(-400f, -400f)));
            Assert.True(water.Overlaps(new Vector2(-420f, -10f), new Vector2(-400f, 30f)), "a cell the shore crosses");
            Assert.False(water.Overlaps(new Vector2(290f, 290f), new Vector2(310f, 310f)));
            Assert.False(water.Overlaps(new Vector2(-420f, 100f), new Vector2(-400f, 120f)));
            Assert.False(water.Overlaps(new Vector2(20f, -60f), new Vector2(40f, -40f)), "wholly inside the inset");
            Assert.Same(water, TerrainWater.Of(world));

            var grid = TerrainWaterGrid.Of(world);
            var scratch = new Fdp.Toolkit.Navigation.WaterRouteScratch();
            var points = new System.Collections.Generic.List<Vector2>();
            Assert.True(Fdp.Toolkit.Navigation.WaterRoute.Plan(grid, sea, new Vector2(400f, -400f), 4f, 6f, scratch, points), "a route on the outer sea");
            Assert.False(Fdp.Toolkit.Navigation.WaterRoute.Plan(grid, sea, hollow, 1f, 2f, scratch, points), "no route into the hollow");
        }

        /// <summary>
        /// ⭐ <c>CE-5098</c> — the fine ground soup: nothing under the outer sea in an inset's ring (no polygon there), the dry ring kept.
        /// 🔴 Red-proof: the sea's clip dropped ⇒ seabed in the ring.
        /// </summary>
        [Fact]
        public void CE5098_TheFineGround_IsCutUnderTheOuterSea()
        {
            var world = SparseSea();
            var v = new System.Collections.Generic.List<System.Numerics.Vector3>(); var t = new System.Collections.Generic.List<int>();
            TerrainWorldMesh.BuildRegion(world, new Vector2(-600f), new Vector2(600f), v, t);
            Assert.NotEmpty(t);
            bool ringDry = false;
            foreach (int i in t)
            {
                var p = v[i];
                bool inset = MathF.Abs(p.X) <= 100f && MathF.Abs(p.Y) <= 100f;
                if (!inset && p.Y < -25f) Assert.True(p.Z >= -0.01f, $"ground under the sea in the ring at {p}");
                ringDry |= !inset && p.Y > 100f;
            }
            Assert.True(ringDry, "the dry ring is ground");

        }

        /// <summary>
        /// ⭐ <c>CE-5119</c> — the ground of a region of a 40 km SEA costs what the region needs, not what the sea covers: the water triangles are binned on a
        /// bin's first ask. ⛔ Filed up front every 32 m bin of the sea got a list (~1.5 M lists, > 100 MB). 🔴 Red-proof: the bins filled eagerly ⇒ over budget.
        /// </summary>
        [Fact]
        public void CE5119_ARegionOfAHugeSea_AllocatesForTheRegion_NotTheSea()
        {
            var surfaces = TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[{"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0},"geometry":{"type":"Polygon","coordinates":[[[-20000,-20000],[20000,-20000],[20000,19900],[-20000,19900],[-20000,-20000]]]}}]}""", "sea").Surfaces;
            var world = new TerrainWorld { Name = "huge-sea", BoundsMin = new Vector2(-20000f), BoundsMax = new Vector2(20000f), Surfaces = surfaces };
            var v = new System.Collections.Generic.List<System.Numerics.Vector3>(); var t = new System.Collections.Generic.List<int>();
            long before = GC.GetAllocatedBytesForCurrentThread();
            TerrainWorldMesh.BuildRegion(world, new Vector2(-200f, 19800f), new Vector2(200f, 20000f), v, t);
            long spent = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.NotEmpty(t);
            Assert.True(spent < 90_000_000, $"{spent / 1_000_000} MB for a 400 x 200 m region");
        }

        [Fact]
        public void CE13093_ASeaStateWithNoPeriod_GetsOneThatSuitsItsHeight()
        {
            var s = new SeaState(2f, 0f, 0f);
            Assert.True(s.HasWaves);
            Assert.Equal(3.86f * MathF.Sqrt(2f), s.PeriodS, 3);
            Assert.False(new SeaState(0f, 5f, 0f).HasWaves);
        }
    }
}
