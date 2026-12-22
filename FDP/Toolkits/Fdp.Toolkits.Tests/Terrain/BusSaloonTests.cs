using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-3756</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §5j) — the bus saloon opts in to paths aboard: a man walks from inside the front door
    /// along the aisle to the rear row on the template's own mesh. 🔴 Red-proof: the template without <c>pathsAboard</c> ⇒ the opt-in row.
    /// </summary>
    public class BusSaloonTests
    {
        private static TerrainAssets Assets() => TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));

        [Fact]
        public void CE3756_AManWalksFromInsideTheFrontDoorToTheRearRow_BetweenTheWheelArches()
        {
            var pieces = FramePieces.Of(Assets(), "bus-saloon");
            Assert.True(pieces.PathsAboard);
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { Layers = Fdp.Toolkit.Navigation.NavLayerMask.Infantry, TileCache = null }.Build(pieces.NavWorld)!;
            var front = pieces.Local.Doors.OrderByDescending(d => d.Center.X).First();
            float cost = nav.PathCost(new Vector3(front.Center.X, -0.5f, 0.37f), new Vector3(-4.8f, 0f, 0.37f), (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(cost > 8f && cost < 14f, $"front door to the rear row along the aisle: cost {cost}");
        }
    }
}
