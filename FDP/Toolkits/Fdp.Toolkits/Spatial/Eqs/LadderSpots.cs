using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13374</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — WHERE A LADDER REACHES A MAN: the windows of the storey he is on (slot 1 = his place) that a ladder of
    /// at most <see cref="EqsSensor.SearchRadius"/> metres, cut to the floor's height (<see cref="LengthFor"/>) and stood on the ground under them, leads into (<see cref="LadderLinks.TryPlaced"/>, the SAME test the climb link is built by, so an answer is climbable
    /// once the ladder stands). A candidate is the ladder's place ON THE WALL LINE at the ground; its heading, toward the wall, travels in <see cref="EqsResult.SignatureToken"/> (the trench queries'
    /// encoding). Solved where the terrain is; the brain reads no wall (R-2037).
    /// </summary>
    public sealed class LadderSpotsGenerator : IEqsGenerator
    {
        /// <summary>The ladder's top may lie this far from the man's own floor (m): his storey, no other.</summary>
        public const float SameFloorM = 1.0f;

        /// <summary>How much longer than the floor's height the ladder is cut (m). ⛔ Never the longest at hand: a ladder leads to the HIGHEST floor within its reach, so 7 m against a two-storey house is a
        /// way onto the ROOF, past the window.</summary>
        public const float OverFloorM = 0.5f;

        /// <summary>The length of the ladder that leads to a floor <paramref name="rise"/> m over its foot.</summary>
        public static float LengthFor(float rise) => rise + OverFloorM;

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            if (!repo.HasSingletonManaged<TerrainWorld>() || repo.GetSingletonManaged<TerrainWorld>() is not { } terrain) return 0;
            if (!EqsContext.TryPoint(in sensor, 1, out var him)) return -1;
            int building = BuildingLayoutCache.BuildingAt(terrain, new Vector2(him.X, him.Y), him.Z);
            if (building < 0) return 0;
            int n = 0;
            for (int i = 0; i < terrain.Panels.Count && n < candidates.Length; i++)
            {
                var panel = terrain.Panels[i];
                if (panel.Building != building) continue;
                for (int o = 0; o < panel.Openings.Count && n < candidates.Length; o++)
                {
                    var opening = panel.Openings[o];
                    if (opening.Kind != TerrainOpeningKind.Window || him.Z < panel.BaseZ - SameFloorM || him.Z > panel.TopZ - SameFloorM) continue;   // his storey: the wall below him ends at his floor
                    var dir = panel.B - panel.A;
                    if (dir.LengthSquared() < 1e-6f) continue;
                    dir = Vector2.Normalize(dir);
                    var at = panel.A + dir * (opening.At + opening.Width * 0.5f);
                    var into = new Vector2(-dir.Y, dir.X);                                              // one side of the wall …
                    if (BuildingLayoutCache.BuildingAt(terrain, at + into, him.Z) != building) into = -into;  // … the one inside
                    if (BuildingLayoutCache.BuildingAt(terrain, at - into, him.Z) >= 0) continue;             // an inner wall, or a neighbour's
                    var foot = at - into * LadderLinks.StandOffM;
                    float ground = terrain.SurfaceZ(foot.X, foot.Y, terrain.Buildings[building].BaseZ + 0.5f);
                    float length = LengthFor(him.Z - ground);
                    if (him.Z - ground < LadderLinks.MinRiseM || length > sensor.SearchRadius) continue;                                 // the ground floor: he walks out
                    var ladder = new TerrainPlacedLadder(new Vector3(at.X, at.Y, ground), MathF.Atan2(into.Y, into.X), length, Entity.Null);
                    if (!LadderLinks.TryPlaced(terrain, ladder, out _, out var top) || MathF.Abs(top.Z - him.Z) > SameFloorM) continue;
                    candidates[n++] = new EqsResult { PositionX = at.X, PositionY = at.Y, PositionZ = ground, SignatureToken = TrenchSections.EncodeHeading(into) };
                }
            }
            return n;
        }
    }

    /// <summary>⭐ <c>CE-13374</c> — THE LADDER'S PLACE under a window of the man's own storey (slot 1), the one nearest him first; <see cref="EqsSensor.SearchRadius"/> = the longest ladder at hand.</summary>
    [EqsTemplate(AssetId)]
    public static class FindLadderSpot
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133740";
        public const uint BlueprintId = 0xD01B5B9Du;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new LadderSpotsGenerator(),
            ScoreCheap    = new IEqsTest[] { new DistanceScoreTest { FromSlot = 1, ScaleMetres = 20f } },
            MaxCandidates = 16,
        };
    }
}
