using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// ⭐⭐ <c>CE-13313</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §21.2, PLAN_Living_City SD-5) — WHERE A WALKING WOUNDED GOES: the Point
    /// markers (TKB 8816) whose name starts with <see cref="Prefix"/> within the sensor's radius of the self, nearest first, as ENTITY results (the marker entity,
    /// its position). Nothing labelled in reach ⇒ 0 candidates; no placed self ⇒ −1 (the solver publishes nothing).
    /// <para>⚠ A Point marker has no collider, so the spatial hash never holds it: the query is built inside <see cref="Generate"/> (the solver runs in parallel —
    /// no per-instance cache; the precedent is <see cref="CoverPointsGenerator"/>). Asked once per wounded, never per frame.</para>
    /// </summary>
    public sealed class CollectionPointGenerator : IEqsGenerator
    {
        /// <summary>The Point marker's TKB type — <c>Hrot.Map.Common.TkbEntityTypes.Point</c>, which this assembly cannot see.</summary>
        public const long PointMarkerType = 8816;

        /// <summary>A collection point's name starts with this.</summary>
        public const string Prefix = "CCS";

        /// <inheritdoc/>
        public int Generate(Entity observer, ref EqsSensor sensor, ISimulationView view, Span<EqsResult> candidates)
        {
            if (view is not EntityRepository repo || candidates.Length == 0) return 0;
            var self = EqsContext.Self(repo, observer, sensor);
            if (self.IsNull) return -1;
            var me = repo.GetComponentRO<SimTransform>(self).Position;
            float limit = sensor.SearchRadius * sensor.SearchRadius;
            Span<float> d2s = stackalloc float[candidates.Length];
            Span<char> name = stackalloc char[64];
            int count = 0;
            foreach (var e in repo.Query().With<Fdp.Toolkit.Replication.Components.TkbIdentity>().With<EntityInfo>().With<SimTransform>().Build())
            {
                if ((long)repo.GetComponentRO<Fdp.Toolkit.Replication.Components.TkbIdentity>(e).TkbType != PointMarkerType) continue;
                var at = repo.GetComponentRO<SimTransform>(e).Position;
                float d2 = (at.X - me.X) * (at.X - me.X) + (at.Y - me.Y) * (at.Y - me.Y);
                if (d2 > limit || (count == candidates.Length && d2 >= d2s[count - 1])) continue;
                int length = repo.GetComponentRO<EntityInfo>(e).Name.CopyTo(name);
                if (!((ReadOnlySpan<char>)name[..length]).StartsWith(Prefix, StringComparison.Ordinal)) continue;
                // insertion into the nearest-first list, the farthest falling off a full one
                int i = count < candidates.Length ? count++ : count - 1;
                while (i > 0 && d2s[i - 1] > d2) { d2s[i] = d2s[i - 1]; candidates[i] = candidates[i - 1]; i--; }
                d2s[i] = d2;
                candidates[i] = new EqsResult { EntityId = (long)e.PackedValue, PositionX = at.X, PositionY = at.Y, PositionZ = at.Z };
            }
            return count;
        }
    }

    /// <summary>⭐ <c>CE-13313</c> — THE COLLECTION POINT: the nearest CCS markers round the self (context slot 0), entity results.</summary>
    [EqsTemplate(AssetId)]
    public static class FindCollectionPoint
    {
        public const string AssetId = "5d0a4c1e-7b36-4f0e-9c52-0f6a1e133131";
        public const uint BlueprintId = 0xB316B0C8u;

        public static EqsQueryTemplate Build(IEqsTemplateBuilder b) => new EqsQueryTemplate
        {
            BlueprintId   = BlueprintId,
            Generator     = new CollectionPointGenerator(),
            MaxCandidates = 4,
        };
    }
}
