using System;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using CarKinem.Road;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ CE-3914 — a man whose start sits ON a climb link's foot keeps the link's Climb mark. 📌 behaviors' note (front-trench-exit, CE-13206 B): two men
    /// in their bays, ordered out over the lip, got a path whose wall step was a plain Walk point, and stood at the foot until FailedBlocked. 📐 The bake was
    /// right (the step IS the off-mesh Climb link); the mark was lost in assembly — e=33 inside Detour's straight path (the link point merged into the start,
    /// START flag only), e=3 in <see cref="RoutePlanner"/> (the link point 1 cm from the start merged by <c>RoadGraphRouter.Append</c>, its mark dropped).
    /// The same zig-zag V trench as the scenario, on flat ground.
    /// </summary>
    public class TrenchClimbMarkTests
    {
        private static readonly (Vector3 From, Vector3 To)[] Men =
        {
            (new Vector3(622.63f, 102.17f, 0.5f), new Vector3(621.43f, 103.96f, 2f)),   // e=3: the link point 1 cm from the start
            (new Vector3(633.87f, 109.67f, 0.5f), new Vector3(633.92f, 112.29f, 2f)),   // e=33: the start snapped onto the link's own foot
        };

        private static Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider Trench()
        {
            int n = 161; var h = new float[n * n]; Array.Fill(h, 2.0f);
            var baseW = new TerrainWorld { Name = "b", BoundsMin = new Vector2(540f, 40f), BoundsMax = new Vector2(700f, 200f), Height = new TerrainHeightGrid(new Vector2(540f, 40f), 1f, n, n, h) };
            var line = new[] { new Vector2(590, 100), new Vector2(605, 110), new Vector2(620, 100), new Vector2(635, 110), new Vector2(650, 100) };
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "t", "ditch", 0f, 0f, 3, line[0], line, baseW, new TerrainAssets(), Array.Empty<string?>());
            var doc = new System.Text.Json.Nodes.JsonObject { ["type"] = "FeatureCollection", ["features"] = new System.Text.Json.Nodes.JsonArray(parts.Select(f => (System.Text.Json.Nodes.JsonNode)f.DeepClone()).ToArray()) };
            var world = TerrainWorldMerge.Merge(baseW, TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
            return (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
        }

        private const uint Mask = (uint)NavLayerMask.Infantry | NavLayerSelection.ClimbModifier;

        [Fact]
        public void CE3914_AManOnAClimbLinksFoot_KeepsItsClimbMark_InTheProvider_AndInTheRoute()
        {
            var nav = Trench();
            var w = new NavWaypoint[256];
            var planner = new RoutePlanner();
            for (int m = 0; m < Men.Length; m++)
            {
                var (from, to) = Men[m];
                int k = nav.PlanPath(from, to, w.AsSpan(), Mask);
                Assert.True(k >= 2, $"man {m}: no path");
                bool climb = false; for (int i = 0; i < k; i++) climb |= w[i].Traversal == TraversalKind.Climb;
                Assert.True(climb, $"man {m}: the provider's path lost the Climb mark");

                var got = planner.Plan(new RouteQuery(from, to, RoadUse.Neutral, NavigationBackend.Navmesh, Mask), default(RoadNetworkBlob), nav, null, out _);
                Assert.NotNull(got);
                var marks = planner.TraversalsOrNull();
                Assert.True(marks != null && marks.Contains((byte)TraversalKind.Climb), $"man {m}: the route lost the Climb mark");
            }
        }
    }
}
