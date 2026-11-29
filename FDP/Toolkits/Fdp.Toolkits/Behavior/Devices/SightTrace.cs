using System;
using System.Collections.Generic;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Physics.BodyParts;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Physics.Math;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// Simulated devices SD-S4c (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.8 LS-12 / LS-15, sec 3.13g D-181) - THE ONE SIGHT TRACE: what a line from a point meets first - the
    /// terrain (<see cref="IWorldQuery.Trace"/> for <see cref="TracePurpose.Fire"/>: the ground, a wall, a roof; a wood's crossing is no surface) or a body (the entity grid along the line,
    /// then each candidate's parts - the test a round makes - else its collider's cylinder) - nearest first. FACTORED OUT of <see cref="LaserSpotSystem"/> so the laser rangefinder and the weapon's
    /// own ranging (an RWS aimed along its sight line, <c>WeaponTask.AimMode = Line</c>) cannot differ: one trace, two callers. Synchronous, never the ray-cast events (those are solved only
    /// when time advances). <paramref name="source"/> is the entity the line leaves from - the device, or the weapon: it, the group it rides with (its carrier, his ride, the other stations
    /// of that carrier) and every device are never met. 0 B per call (the candidate and box buffers are on the stack; the caller owns the crossings scratch).
    /// </summary>
    public static class SightTrace
    {
        /// <summary>The broad phase's candidate buffer per line.</summary>
        public const int MaxCandidates = 512;

        /// <summary>
        /// The first thing the segment <paramref name="origin"/> to <paramref name="end"/> meets: true with <paramref name="t"/> in [0, 1] along it (and the body, null on terrain, and its part,
        /// -1 for none); false when nothing is met within it. <paramref name="terrain"/> may be null (no terrain: bodies only).
        /// </summary>
        public static bool Trace(EntityRepository repo, IWorldQuery? terrain, Entity source, Vector3 origin, Vector3 end, List<TraceCrossing> crossings,
                                 out float t, out Entity entity, out int part)
        {
            float bestT = float.MaxValue;
            Entity bestEntity = Entity.Null;
            int bestPart = -1;

            // (1) the terrain - the first solid crossing (the ground, a wall, a roof); a wood's crossing only stops a share of rounds and is no surface
            if (terrain != null)
            {
                terrain.Trace(origin, end, TracePurpose.Fire, crossings);
                for (int i = 0; i < crossings.Count; i++)
                {
                    var c = crossings[i];
                    if (c.Kind == Fdp.Toolkit.Terrain.TerrainWorld.WoodsKind) continue;
                    if (c.T >= 0f && c.T < bestT) bestT = c.T;
                    break;
                }
            }

            // (2) the bodies - the entity grid along the line, then each candidate's parts (the round's test) or its collider
            if (repo.HasSingleton<SpatialGridData>())
            {
                var gridData = repo.GetSingleton<SpatialGridData>();
                if (repo.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>()) VehicleBody.Prime(repo.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>());   // the pad covers every type's body (as the round's)
                float pad = gridData.MaxRadius > 0f
                    ? MathF.Max(MathF.Max(gridData.MaxRadius, PersonBody.MaxBoundRadius + Fdp.Toolkit.Combat.Leans.MaxShift), VehicleBody.MaxBoundRadius)
                    : Fdp.Toolkit.Physics.PhysicsConstants.QueryExpansionRadius;
                Span<(Entity entity, Vector2 pos)> candidates = stackalloc (Entity, Vector2)[MaxCandidates];
                Span<BodyBox> boxes = stackalloc BodyBox[VehicleBody.MaxBoxes];
                int n = gridData.Grid.QuerySegment(new Vector2(origin.X, origin.Y), new Vector2(end.X, end.Y), pad, candidates, out _);
                for (int j = 0; j < n; j++)
                {
                    var c = candidates[j].entity;
                    if (c == source || !repo.IsAlive(c) || !repo.HasComponent<SimTransform>(c)) continue;
                    if (RidesAlong(repo, source, c) || DeviceMarker.IsDevice(repo, c)) continue;   // never its own carrier, his ride, nor another device
                    if (Fdp.Toolkit.Combat.Items.IsMountable(repo, c) && Embarked(repo, c)) continue;   // carried / mounted gear is met through its carrier
                    float ct;
                    int cpart = -1;
                    if (BodyPartRay.TryHit(repo, c, origin, end, boxes, out var hit, out bool hasParts)) { ct = hit.T; cpart = hit.Part; }
                    else if (hasParts) continue;   // between his arm and his chest
                    else if (!ColliderHit(repo, c, origin, end, out ct)) continue;
                    if (ct < bestT) { bestT = ct; bestEntity = c; bestPart = cpart; }
                }
            }

            t = bestT;
            entity = bestEntity;
            part = bestPart;
            return bestT <= 1f;
        }

        /// <summary>A body with no parts: its collider's cylinder (feet ... feet + height; a height of 0 = the circle at any height).</summary>
        private static bool ColliderHit(EntityRepository repo, Entity c, Vector3 a, Vector3 b, out float t)
        {
            t = 0f;
            if (!repo.HasComponent<PhysicsCollider>(c)) return false;
            ref readonly var col = ref repo.GetComponentRO<PhysicsCollider>(c);
            if (col.Radius <= 0f) return false;
            var p = repo.GetComponentRO<SimTransform>(c).Position;
            if (!Intersection2D.SegmentInCircle(new Vector2(a.X, a.Y), new Vector2(b.X, b.Y), new Vector2(p.X, p.Y), col.Radius, out float tIn, out float tOut)) return false;
            if (col.Height <= 0f) { t = tIn; return true; }
            // the part of [tIn, tOut] inside the height band
            float za = a.Z, dz = b.Z - a.Z, low = p.Z, high = p.Z + col.Height;
            if (MathF.Abs(dz) < 1e-9f) { if (za < low || za > high) return false; t = tIn; return true; }
            float t0 = (low - za) / dz, t1 = (high - za) / dz;
            if (t0 > t1) (t0, t1) = (t1, t0);
            float s = MathF.Max(tIn, t0), e = MathF.Min(tOut, t1);
            if (s > e) return false;
            t = s;
            return true;
        }

        private static bool Embarked(EntityRepository repo, Entity e)
            => repo.IsComponentTypeRegistered<IsEmbarkedTag>() && repo.HasComponent<IsEmbarkedTag>(e);

        private static Entity HostOf(EntityRepository repo, Entity e)
            => Embarked(repo, e) ? repo.GetComponentRO<IsEmbarkedTag>(e).VehicleEntity : Entity.Null;

        /// <summary>
        /// <paramref name="c"/> moves with <paramref name="source"/>: one of its hosts (the man carrying it, the vehicle he rides - up to four levels), or something riding one of those
        /// hosts (his fellow passengers, the vehicle's other stations). The line leaves from inside that group.
        /// </summary>
        private static bool RidesAlong(EntityRepository repo, Entity source, Entity c)
        {
            var cHost = HostOf(repo, c);
            var h = HostOf(repo, source);
            for (int depth = 0; depth < 4 && !h.IsNull; depth++)
            {
                if (c == h || cHost == h) return true;
                h = HostOf(repo, h);
            }
            return false;
        }
    }
}
