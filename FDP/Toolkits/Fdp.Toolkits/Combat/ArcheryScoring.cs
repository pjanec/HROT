using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ <c>CE-4649</c> (bows BW-11, docs/designs/weapons/DESIGN_Bows_And_Crossbows.md) — the ring an arrow scores on an archery target (<see cref="ArcheryTargetDto"/>): the distance of
    /// the hit from the scoring face's centre, in rings of <c>RingWidthM</c>. ⭐ The ONE rule (the contest scenario, a rail and any future game-score hook call it).
    /// ⚠ The target is a PROP with no body parts, so the hit's place is the round's STRIKE point on the target (the detonation's hit point) — not a <c>HitMarks</c> entry.
    /// </summary>
    public static class ArcheryScoring
    {
        /// <summary>The ring of a hit <paramref name="distanceM"/> from the centre of <paramref name="face"/>: <c>Rings</c> at the centre, one less per ring width, 0 beyond the rim (a miss on the boss).</summary>
        public static int RingOf(float distanceM, ArcheryTargetDto face)
        {
            if (distanceM < 0f || face.RingWidthM <= 0f || face.Rings <= 0) return 0;
            int ring = face.Rings - (int)MathF.Floor(distanceM / face.RingWidthM);
            return Math.Max(0, ring);
        }

        /// <summary>The scoring face's centre in the world: the target's position, <see cref="ArcheryTargetDto.FaceCentreZ"/> up.</summary>
        public static Vector3 CentreOf(Vector3 targetPosition, ArcheryTargetDto face) => targetPosition + new Vector3(0f, 0f, face.FaceCentreZ);

        /// <summary>The scoring face of <paramref name="target"/>'s type, or null when it is no archery target (or its type is unknown).</summary>
        public static ArcheryTargetDto? FaceOf(EntityRepository world, Entity target)
            => CombatTkb.TryGetTemplate(world, target, out var t) ? t.GetDescriptor<ArcheryTargetDto>() : null;

        /// <summary>The ring an arrow striking <paramref name="target"/> at <paramref name="hit"/> scores; −1 when the target is no archery target.</summary>
        public static int RingAt(EntityRepository world, Entity target, Vector3 hit) => RingAt(world, target, hit, Vector3.Zero);

        /// <summary>⭐ As <see cref="RingAt(EntityRepository, Entity, Vector3)"/>, the offset measured ACROSS the arrow's flight (<paramref name="travel"/>, any length; zero = unknown, the straight distance): the strike point sits on the
        /// front of the prop's body, in front of its position, and that depth is no miss — only the offset in the face's own plane is. 📌 measured: a dead-centre arrow struck 0.57 m in front of the target's origin and scored ring 0.
        /// ⭐ B-2 (CE-4798, B2-4): routed to <see cref="TargetScoring"/>, the ONE rule — the rings are ten circles of the shorthand's <see cref="TargetScoring.FromArchery"/>, in the plane through the prop's origin; the bullet is a point.</summary>
        public static int RingAt(EntityRepository world, Entity target, Vector3 hit, Vector3 travel) => RingAt(world, target, hit, travel, 0f);

        /// <summary>⭐ B-2 — as above with the bullet's RADIUS (<see cref="TargetScoring.BulletRadiusM"/>): a ring is hit when the bullet's EDGE touches it (the line-cutter rule, B2-3).</summary>
        public static int RingAt(EntityRepository world, Entity target, Vector3 hit, Vector3 travel, float radiusM)
        {
            if (target.IsNull || !world.IsAlive(target) || !world.HasComponent<SimTransform>(target)) return -1;
            if (FaceOf(world, target) is null) return -1;   // the shorthand marks an archery target; a silhouette has no ring
            if (travel.LengthSquared() <= 1e-8f)   // the legacy 3-argument form: no flight known ⇒ the straight distance from the centre (a rail, the old callers), the rings ten circles of the shorthand
            {
                var face = TargetScoring.FaceOf(world, target, out _);
                if (face is null) return -1;
                float d = (hit - CentreOf(world.GetComponentRO<SimTransform>(target).Position, FaceOf(world, target)!)).Length();
                return TargetScoring.ZoneAt(face, d, 0f, radiusM, out int zi) && zi >= 0 && face.Zones[zi].Score > 0 ? face.Zones[zi].Score : 0;
            }
            var r = TargetScoring.ScoreAt(world, target, hit, travel, radiusM);
            return r.HasFace && r.Score > 0 ? r.Score : 0;
        }
    }
}
