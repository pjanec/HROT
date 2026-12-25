using System;
using System.Globalization;
using System.Numerics;
using CarKinem.Road;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Navigation.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3845</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-13, §9 V-6) — THE ROAD GRAPH THROUGH A ROAD FORD: a road runs straight through a carved river (0.4 m over its
    /// surface at the middle), a detour round the river's end is ~2.5× longer. A vehicle whose band does not reach the ford's depth is routed round; one whose band does crosses WITHOUT an order
    /// (VW-13's lean, a brook's rule — <see cref="WaterCrossing.RoadFordWithoutOrder"/>); a floater crosses; a road carried over the river (a bridge) is dry to everyone.
    /// </summary>
    public sealed class RoadFordTests
    {
        private const float Level = -0.15f;

        /// <summary>Flat land at 0 (0…400, 1 m cells), a river x 185…215 from y 80 north, its bed 0.55 m down (0.4 m deep) with 1 : 6 banks; level −0.15.</summary>
        internal static TerrainWorld RiverWorld()
        {
            const int N = 401; var o = Vector2.Zero; var z = new float[N * N];
            for (int i = 0; i < z.Length; i++)
            {
                float x = i % N, y = i / N, d = MathF.Min(x - 185f, 215f - x);
                if (y >= 80f && d > 0f) z[i] = -0.55f * MathF.Min(1f, d / 3.3f);
            }
            string F(float v) => v.ToString(CultureInfo.InvariantCulture);
            string json = "{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":" + F(Level) + "},"
                        + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[185,80],[215,80],[215,400],[185,400],[185,80]]]}}]}";
            return new TerrainWorld { Name = "roadford", BoundsMin = o, BoundsMax = new Vector2(N - 1), Height = new TerrainHeightGrid(o, 1f, N, N, z), Surfaces = TerrainWorldParser.Parse(json, "roadford").Surfaces };
        }

        /// <summary>A (100,200) → B (195,200) → C (205,200) → D (300,200) straight through the river; the detour A → E (100,40) → F (300,40) → D. <paramref name="bridge"/> carries B and C 2 m up.</summary>
        internal static RoadNetworkBlob Roads(bool bridge)
        {
            var b = new RoadNetworkBuilder();
            Vector2 A = new(100, 200), B = new(195, 200), C = new(205, 200), D = new(300, 200), E = new(100, 40), Fp = new(300, 40);
            b.AddNode(A); b.AddNode(B, bridge ? 2f : 0f); b.AddNode(C, bridge ? 2f : 0f); b.AddNode(D); b.AddNode(E); b.AddNode(Fp);
            void Seg(Vector2 p, Vector2 q, int i, int j) => b.AddSegment(p, q - p, q, q - p, startNodeIdx: i, endNodeIdx: j);
            Seg(A, B, 0, 1); Seg(B, C, 1, 2); Seg(C, D, 2, 3); Seg(A, E, 0, 4); Seg(E, Fp, 4, 5); Seg(Fp, D, 5, 3);
            return b.Build(cellSize: 20f, gridWidth: 21, gridHeight: 21);
        }

        private static float Route(TerrainWorld w, in RoadNetworkBlob roads, int band, bool mayEnter)
        {
            var entry = RoadGraphRouter.NearestAccess(roads, new Vector2(110, 200), 20f);
            var exit = RoadGraphRouter.NearestAccess(roads, new Vector2(290, 200), 20f);
            var router = new RoadGraphRouter();
            Assert.True(router.Route(roads, entry, exit, out float metres, null, 0, RoadWater.For(roads, w), band, mayEnter), "no road route at all");
            return metres;
        }

        /// <summary>
        /// The table first: the three river segments cross water, the land ones none; the ford is 0.4 m over the road's surface at the middle. Then the routes: band 1 (0.3 m — a car) round,
        /// band 2 (0.5 m — a pickup) straight through with no order, band 0 round, a floater through; ordered or not the same (VW-13's lean). 🔴 Red-proof: the router ignores the water
        /// table ⇒ the car drives through the ford.
        /// </summary>
        [Theory]
        [InlineData(1, false, false)]
        [InlineData(1, true, false)]
        [InlineData(2, false, true)]
        [InlineData(0, true, false)]
        [InlineData(7, false, true)]
        public void CE3845_ARoadFord_IsCrossedByABandDeepEnough_WithoutAnOrder(int band, bool mayEnter, bool through)
        {
            var w = RiverWorld();
            var roads = Roads(bridge: false);
            var water = RoadWater.For(roads, w);
            Assert.Equal(3, water.WetSegments);
            Assert.InRange(water.DepthOf(1), 0.35f, 0.45f);
            Assert.True(float.IsNaN(water.DepthOf(4)), "the detour is dry");
            float metres = Route(w, roads, band, mayEnter);
            if (through) Assert.InRange(metres, 170f, 200f); else Assert.True(metres > 400f, $"{metres:0} m — it went through the ford");
        }

        /// <summary>A road CARRIED over the river (its nodes 2 m up — a bridge) is clear of the water: dry, and the car takes it. 🔴 Red-proof: the road line's height ignored (the bed read) ⇒ the
        /// bridge reads as a 0.4 m ford ⇒ the car is sent round.</summary>
        [Fact]
        public void CE3845_ABridgeOverTheRiver_IsDry_TheCarTakesIt()
        {
            var w = RiverWorld();
            var roads = Roads(bridge: true);
            Assert.Equal(0, RoadWater.For(roads, w).WetSegments);
            Assert.InRange(Route(w, roads, band: 1, mayEnter: false), 170f, 200f);
        }
    }
}
