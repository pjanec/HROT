using System;
using System.IO;
using System.Numerics;
using CarKinem.Road;
using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Services;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ CE-4864 (unreal-ig note §5, "roads as plain grass") — measured in the editor: <c>cqb-village</c> declares NO road network (its description: "no road network: the demos are on foot"), yet loaded after <c>test-town</c> the 3-D map drew test-town's
    /// road strip across it — <c>TerrainResidency.Commit</c> published a graph only when the new terrain HAD one, so the previous terrain's graph stayed in the holder (and in <c>ZoneEnvironmentData</c>). A terrain with no road network now retires the old one.
    /// 🔴 Mutation: the <c>else</c> branch of that publish removed ⇒ the holder still holds test-town's graph after the second commit ⇒ red.
    /// </summary>
    public sealed class TerrainRoadResidencyTests : IDisposable
    {
        private readonly EntityRepository _world = new();
        private readonly string _staging = Path.Combine(Path.GetTempPath(), "p4864-" + Guid.NewGuid().ToString("N"));

        public TerrainRoadResidencyTests() { SimHostComponentRegistry.RegisterAll(_world); Directory.CreateDirectory(_staging); }
        public void Dispose() { _world.Dispose(); try { Directory.Delete(_staging, true); } catch { } }

        private static TerrainWorld Flat(string name)
        {
            int n = 11;
            return new TerrainWorld { Name = name, BoundsMin = Vector2.Zero, BoundsMax = new Vector2(10f, 10f), Height = new TerrainHeightGrid(Vector2.Zero, 1f, n, n, new float[n * n]) };
        }

        private static RoadNetworkBlob Road()
        {
            var b = new RoadNetworkBuilder();
            b.AddNode(new Vector2(0f, 0f)); b.AddNode(new Vector2(200f, 0f));
            b.AddSegment(new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(200f, 0f), new Vector2(100f, 0f), startNodeIdx: 0, endNodeIdx: 1);
            return b.Build(cellSize: 20f, gridWidth: 10, gridHeight: 10);
        }

        [Fact]
        public void ATerrainWithNoRoadNetwork_RetiresThePreviousTerrainsGraph()
        {
            var holder = new RoadNetworkHolder();
            var residency = new TerrainResidency(_staging, holder);
            residency.Commit(_world, new TerrainResidency.Staged { Definition = new TerrainDefinition { Name = "test-town" }, World = Flat("test-town"), TerrainName = "test-town", RoadNetwork = Road(), HasRoadNetwork = true });
            Assert.True(holder.Current.Nodes.IsCreated);
            Assert.Equal(2, holder.Current.Nodes.Length);                         // test-town's road is published

            residency.Commit(_world, new TerrainResidency.Staged { Definition = new TerrainDefinition { Name = "cqb-village" }, World = Flat("cqb-village"), TerrainName = "cqb-village" });
            Assert.False(holder.Current.Nodes.IsCreated);                          // cqb-village has none: nothing is drawn or routed on
        }
    }
}
