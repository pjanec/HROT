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
    }
}
