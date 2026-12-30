using Fdp.Core;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    public sealed class StationSitesTests
    {
        /// <summary>⭐ <c>CE-13294</c> (D-3, Urban Incident §19.1) — a station entity's <c>@Key</c> = its building's label resolves that building; an unknown key,
        /// no key and no terrain do not. 🔴 Red-proof (compiles): match the key against the building's Name instead of its Label ⇒ red.</summary>
        [Fact]
        public void CE13294_AStationResolvesItsBuildingByLabel()
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<RefKey>();
            var hospital = repo.CreateEntity();
            repo.AddComponent(hospital, new RefKey("hospital-1"));
            var lost = repo.CreateEntity();
            repo.AddComponent(lost, new RefKey("nowhere"));
            var unkeyed = repo.CreateEntity();

            Assert.False(StationSites.TryBuildingOf(repo, hospital, out _));   // no terrain loaded
            repo.SetSingletonManaged(new TerrainWorld
            {
                Buildings = new[]
                {
                    new TerrainBuilding { Label = "house-7", Name = "hospital-1" },
                    new TerrainBuilding { Label = "hospital-1", Name = "City Hospital" },
                },
            });

            Assert.True(StationSites.TryBuildingOf(repo, hospital, out int b));
            Assert.Equal(1, b);
            Assert.False(StationSites.TryBuildingOf(repo, lost, out b));
            Assert.Equal(-1, b);
            Assert.False(StationSites.TryBuildingOf(repo, unkeyed, out _));
        }

        /// <summary>⭐ <c>CE-13305</c> — a PLACED house whose <see cref="TerrainFeature.Target"/> is set expands to a building LABELLED by it (the station's key); without one the label is
        /// <c>&lt;key&gt;/0</c> as before. 🔴 Red-proof (compiles): <c>OfKind</c> not passing the target to <c>House</c> ⇒ red.</summary>
        [Fact]
        public void CE13305_APlacedHouseWithATarget_IsLabelledByIt()
        {
            var flat = new TerrainWorld { Name = "f", BoundsMin = new System.Numerics.Vector2(-50f), BoundsMax = new System.Numerics.Vector2(50f), Height = new TerrainHeightGrid(new System.Numerics.Vector2(-50f), 1f, 101, 101, new float[101 * 101]) };
            string Label(string target) => OverlayExpansion.Label(FeatureExpander.OfKind(TerrainFeature.House, "g", "hospital", 0f, 0f, 1, System.Numerics.Vector2.Zero, System.Array.Empty<System.Numerics.Vector2>(),
                flat, BuriedTestWorld.Assets(), System.Array.Empty<string?>(), target)[0]);

            Assert.Equal("hospital-1", Label("hospital-1"));
            Assert.Equal("g/0", Label(""));
        }
    }
}
