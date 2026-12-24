using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐ <c>CE-13121</c> (📄 docs/designs/naval/DESIGN_Small_Boat_Raids.md §7a, SR-8) — a FILTER for points a boat can lie at: a candidate is kept only when it is under
    /// authored water (<see cref="TerrainWater"/>, the one answer — CE-4695), at least <see cref="ShoreMetres"/> from dry ground on every side (four samples at that
    /// distance), so a hull is not put on the beach, and ⭐ CE-2602 deep enough (<see cref="MinDepthMetres"/>); a kept candidate is lifted to the water's SURFACE. No terrain, or a terrain with no water ⇒ every candidate is rejected (a boat has nowhere to be). No allocation.
    /// </summary>
    public sealed class OnWaterTest : IEqsTest
    {
        /// <summary>How far (m) a kept point lies from dry ground at least — a hull's half-length and some.</summary>
        public float ShoreMetres { get; set; } = 15f;
        /// <summary>⭐ <c>CE-2602</c> ② — the least water depth (m) a kept point needs: a gunboat's draught and some (the Swift 1.25 m). 📐 terrain's cove review:
        /// <see cref="TerrainWater.Contains"/> is true on a DRY island inside a water area (depth 0), so the lagoon's island was "water".</summary>
        public float MinDepthMetres { get; set; } = 1.5f;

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
                var at = new Vector2(c.PositionX, c.PositionY);
                if (water == null || !water.Any || !Afloat(water, at, ShoreMetres) || water.DepthAt(terrain!, at) < MinDepthMetres) { c.EntityId = -1; continue; }
                // ⭐ CE-2602 ① — the candidate stands on the WATER, not the bed: the generator placed it on the ground (the carved sea bed), so a sight test
                //   after this one looked from bed + an eye, often under water. ⚠ So this test runs FIRST in an on-water template.
                float level = water.LevelAt(terrain!, at);
                if (!float.IsNaN(level)) c.PositionZ = level;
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
            // ⭐ CE-2602 — on the water FIRST (it lifts the candidate to the surface), then the sight test from there
            FilterCheap     = new IEqsTest[] { new OnWaterTest(), new CheapLineOfSightTest { ContextSlotIndex = 1, Viewer = EqsLosViewer.Candidate, Require = EqsLosRequire.Visible } },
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
            // ⭐ CE-2602 — on the water FIRST (it lifts the candidate to the surface), then the sight test from there
            FilterCheap     = new IEqsTest[] { new OnWaterTest(), new CheapLineOfSightTest { ContextSlotIndex = 1, Viewer = EqsLosViewer.Candidate, Require = EqsLosRequire.Visible } },
            ScoreCheap      = new IEqsTest[] { new DistanceScoreTest { FromSlot = 0 } },
            MaxCandidates   = 96,
        };
    }
}
