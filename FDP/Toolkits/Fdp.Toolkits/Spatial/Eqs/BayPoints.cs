using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ <c>CE-13446</c> G4 (📄 docs/designs/city-life/DESIGN_City_Pattern_Of_Life.md §8.3 pl-open-lot ②, §8.5) — THE ASKER'S OWN GRANTED BAY as two points, for the park move:
    /// <see cref="ApproachTag"/> the bay's approach in the aisle, in line with the bay, and <see cref="CentreTag"/> the bay's centre (where it stops). No granted bay (its
    /// <see cref="BayGrant"/> is not <see cref="BayResult.Granted"/>) ⇒ none. ⭐ R-3151: the bay's place is a terrain fact — it reaches the brain by EQS, never by the brain
    /// reading the lots.
    /// </summary>
    public sealed class BayPointsGenerator : IEqsGenerator
    {
        /// <summary>The <see cref="EqsResult.EntityId"/> of the approach point.</summary>
        public const int ApproachTag = 1;
        /// <summary>The <see cref="EqsResult.EntityId"/> of the bay's centre.</summary>
        public const int CentreTag = 2;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length < 2) return 0;
            var car = EqsContext.Self(view, observer, sensor);   // ⭐ the ASKER (a child sensor's observer is the sensor, its parent the car)
            if (car.IsNull || !repo.IsComponentTypeRegistered<BayGrant>() || !repo.HasComponent<BayGrant>(car)) return 0;
            var grant = repo.GetComponentRO<BayGrant>(car);
            if (grant.Result != BayResult.Granted) return 0;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } world) return 0;
            var lots = OpenLots.Of(world);
            if (grant.Lot < 0 || grant.Lot >= lots.Count) return 0;
            var bays = lots[grant.Lot].Bays;
            if (grant.Bay < 0 || grant.Bay >= bays.Length) return 0;
            var bay = bays[grant.Bay];
            candidates[0] = new EqsResult { EntityId = ApproachTag, PositionX = bay.Approach.X, PositionY = bay.Approach.Y, PositionZ = world.GroundHeightAt(bay.Approach.X, bay.Approach.Y), Score = 2f };
            candidates[1] = new EqsResult { EntityId = CentreTag, PositionX = bay.Centre.X, PositionY = bay.Centre.Y, PositionZ = world.GroundHeightAt(bay.Centre.X, bay.Centre.Y), Score = 1f };
            return 2;
        }
    }

    /// <summary>⭐ <c>CE-13446</c> G4 — WHERE IS MY BAY (<see cref="BayPointsGenerator"/>): its approach and its centre.</summary>
    [EqsTemplate(AssetId)]
    public static class MyBayPoints
    {
        public const string AssetId = "8b3f1d62-2c4e-4a7b-9e15-3d7a0c134460";
        public const uint BlueprintId = 0xC5726C4Au;   // EqsTemplateRegistry.BlueprintIdOf(AssetId), pinned by BayGrantSystemTests

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate { BlueprintId = BlueprintId, Generator = new BayPointsGenerator(), MaxCandidates = 2 };
    }
}
