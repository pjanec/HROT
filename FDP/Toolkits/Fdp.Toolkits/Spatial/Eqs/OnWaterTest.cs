using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ <c>CE-13121</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-8) — a FILTER for points a boat can lie at: a candidate is kept only when it is under
    /// authored water (<see cref="TerrainWater"/>, the one answer — CE-4695) and at least <see cref="ShoreMetres"/> from dry ground on every side (four samples at that
    /// distance), so a hull is not put on the beach. No terrain, or a terrain with no water ⇒ every candidate is rejected (a boat has nowhere to be). No allocation.
    /// </summary>
    public sealed class OnWaterTest : IEqsTest
    {
        /// <summary>How far (m) a kept point lies from dry ground at least — a hull's half-length and some.</summary>
        public float ShoreMetres { get; set; } = 15f;

        /// <inheritdoc/>
        public EqsTestPhase Phase => EqsTestPhase.FilterExpensive;

        /// <inheritdoc/>
        public void ExecuteBatch(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var terrain = view is EntityRepository repo && repo.HasSingletonManaged<TerrainWorld>() ? repo.GetSingletonManaged<TerrainWorld>() : null;
            var water = terrain != null ? TerrainWater.Of(terrain) : null;
            for (int i = 0; i < candidates.Length; i++)
            {
                ref var c = ref candidates[i];
                if (c.EntityId == -1L) continue;
                if (water == null || !water.Any || !Afloat(water, new Vector2(c.PositionX, c.PositionY), ShoreMetres)) c.EntityId = -1;
            }
        }

        /// <summary>True when <paramref name="p"/> and four points <paramref name="shore"/> round it are all under water.</summary>
        public static bool Afloat(TerrainWater water, Vector2 p, float shore)
            => water.Contains(p)
               && water.Contains(p + new Vector2(shore, 0f)) && water.Contains(p - new Vector2(shore, 0f))
               && water.Contains(p + new Vector2(0f, shore)) && water.Contains(p - new Vector2(0f, shore));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13121</c> (Small Boat Raids §7a, SR-8) — FIND A GUNBOAT STATION: rings round the TARGET (context point, slot 1) from 300 m out to the sensor's search
    /// radius (1 000 m asked), kept on WATER (<see cref="OnWaterTest"/>) and SEEING the target (<see cref="CheapLineOfSightTest"/>, from the candidate), nearest the boat
    /// (slot 0) first. The brain never reads the water itself (R-2037 / R-4405).
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindGunboatStation
    {
        public const string AssetId = "6c1b3f0e-2a64-4c5e-9d7f-13121a5e0b01";
        public const uint BlueprintId = 0x13121B0Au;
        /// <summary>The ring band (m) round the target — SR-8's 300–1 000 m.</summary>
        public const float InnerMetres = 300f, OuterMetres = 1000f;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new DonutGenerator { AnchorSlot = 1, Rings = 4, PointsPerRing = 24, InnerFraction = InnerMetres / OuterMetres },
            FilterCheap     = new IEqsTest[] { new CheapLineOfSightTest { ContextSlotIndex = 1, Viewer = EqsLosViewer.Candidate, Require = EqsLosRequire.Visible } },
            FilterExpensive = new IEqsTest[] { new OnWaterTest() },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 0 } },
            MaxCandidates   = 96,
        };
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13123</c> (Small Boat Raids SR-10) — FIND THE FIRING PASS's water: rings round the TARGET (context point, slot 1) from <see cref="InnerMetres"/> out to
    /// the stand-off ring's inner edge (300 m, <see cref="FindGunboatStation.InnerMetres"/>), kept on WATER and SEEING the target, nearest the boat (slot 0) first. The
    /// support-by-fire asks it only when <see cref="FindGunboatStation"/> found nothing: the pass runs between two of these points, past the target, at speed.
    /// </summary>
    [EqsTemplate(AssetId)]
    public static class FindGunRunWater
    {
        public const string AssetId = "6c1b3f0e-2a64-4c5e-9d7f-13123a5e0b02";
        public const uint BlueprintId = 0x13123B0Au;
        /// <summary>The ring band (m) round the target: close in, up to the stand-off ring.</summary>
        public const float InnerMetres = 40f, OuterMetres = FindGunboatStation.InnerMetres;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId     = BlueprintId,
            Generator       = new DonutGenerator { AnchorSlot = 1, Rings = 4, PointsPerRing = 24, InnerFraction = InnerMetres / OuterMetres },
            FilterCheap     = new IEqsTest[] { new CheapLineOfSightTest { ContextSlotIndex = 1, Viewer = EqsLosViewer.Candidate, Require = EqsLosRequire.Visible } },
            FilterExpensive = new IEqsTest[] { new OnWaterTest() },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 0 } },
            MaxCandidates   = 96,
        };
    }
}
