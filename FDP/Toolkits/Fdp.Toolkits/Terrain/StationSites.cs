using System;
using Fdp.Core;
using Fdp.Toolkit.Scenario;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-13294</c> (D-3; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.1) — THE link of a station entity to its terrain building: the
    /// entity's scenario <c>@Key</c> (<see cref="RefKey"/>) equals the building placement's <c>label</c>. ⛔ No component of its own. One place, for the launch
    /// (CE-13295) and anything else that asks which building a station is. Allocates a string: call it on an event, not every frame.
    /// </summary>
    public static class StationSites
    {
        /// <summary>The index in <see cref="TerrainWorld.Buildings"/> of the building labelled <paramref name="label"/>, or −1.</summary>
        public static int BuildingByLabel(TerrainWorld world, string label)
        {
            if (string.IsNullOrEmpty(label)) return -1;
            var buildings = world.Buildings;
            for (int i = 0; i < buildings.Count; i++)
                if (string.Equals(buildings[i].Label, label, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>The building of <paramref name="station"/> (its <c>@Key</c> = the building's label) in the loaded terrain; false with −1 when it has no key,
        /// no terrain is loaded or no building carries that label.</summary>
        public static bool TryBuildingOf(EntityRepository repo, Entity station, out int building)
        {
            building = -1;
            if (station.IsNull || !repo.IsAlive(station) || !repo.IsComponentTypeRegistered<RefKey>() || !repo.HasComponent<RefKey>(station)
                || !repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return false;
            building = BuildingByLabel(world, repo.GetComponentRO<RefKey>(station).Value.ToString());
            return building >= 0;
        }
    }
}
