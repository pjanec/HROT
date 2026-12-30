using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-3922</c> (R-3151, R-2037; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §19.2) — ONE point: the asking station's roof pad
    /// (<c>StationDto.Pad</c>, a local point), its height the surface under it asked FROM FAR ABOVE (the rule a rotorcraft lands by). Every point-pattern
    /// generator places at the anchor's height, which for a station on the ground is the street, not the roof. No result: the type has no pad.
    /// </summary>
    public sealed class PadSurfaceGenerator : IEqsGenerator, ITkbAwareTest
    {
        /// <summary>How far above the station the roof is searched for (m).</summary>
        public const float SearchM = 1000f;

        /// <summary>The TKB (the solver's snapshot carries none: the host injects the live world's, <see cref="BeyondThreatRangeTest.InjectTkb"/>).</summary>
        public Func<ITkbDatabase?>? Tkb { get; set; }

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            var station = EqsContext.Self(view, observer, sensor);
            if (station.IsNull) return -1;   // not arrived on this node yet
            var db = Tkb != null ? Tkb() : view is EntityRepository r && r.HasSingletonManaged<ITkbDatabase>() ? r.GetSingletonManaged<ITkbDatabase>() : null;
            if (candidates.Length == 0 || !CombatTkb.TryGetTemplate(view, db, station, out var t) || t.GetDescriptor<StationDto>()?.Pad is not { } pad) return 0;
            var at = DroneHqs.LaunchPointOf(view.GetComponentRO<SimTransform>(station), pad.ForwardM, pad.LeftM);
            float surface = Fdp.Toolkit.World.WorldQuery.Of(view)?.SurfaceZ(at.X, at.Y, at.Z + SearchM) ?? at.Z;
            candidates[0] = new EqsResult { EntityId = 0, PositionX = at.X, PositionY = at.Y, PositionZ = surface };
            return 1;
        }
    }

    /// <summary>⭐ <c>CE-3922</c> — WHAT STANDS UNDER THIS STATION'S PAD: one point, the pad at the height of the surface there (<see cref="PadSurfaceGenerator"/>). The asker is context slot 0.</summary>
    [EqsTemplate(AssetId)]
    public static class FindPadSurface
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e13f0a3";
        public const uint BlueprintId = 0xBB397CAFu;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new PadSurfaceGenerator(),
            MaxCandidates = 1,
        };
    }
}
