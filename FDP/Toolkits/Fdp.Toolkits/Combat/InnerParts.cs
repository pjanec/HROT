using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Physics.BodyParts;

namespace Fdp.Toolkit.Combat
{
    /// <summary>One part a round strikes on its way inside a vehicle: the part, where, the face it entered, and what the round has LEFT there.</summary>
    public readonly record struct InnerHit(byte Part, Vector3 At, Facing Face, float Damage, float Penetration);

    /// <summary>
    /// ⭐⭐ <c>CE-3751</c> slice 2 / <c>CE-3791</c> (📄 docs/designs/naval/DESIGN_Vehicles_With_Decks.md §3d-1) — THE ONE WALK of a round past a vehicle's hull: from where it crossed the hull,
    /// along its way, every part box it enters (the engine, the fuel, a magazine — never the hull's own boxes: the hull hit is that), ONE hit per part id, nearest first, each with what the
    /// round has left there. Two callers, one rule: a round through a vehicle's LAYOUT (<c>BallisticsSystem</c>: the inner walls weaken it by the terrain carry, a wall it cannot pass ends it)
    /// and a round on a watercraft's HULL BOX with no layout (<c>HitResolutionSystem</c>: the hull's armour already crossed, nothing between the boxes). Allocation-free (stack spans).
    /// </summary>
    public static class InnerParts
    {
        /// <summary>How far past the hull a round is followed for the parts inside, at most (m) — a ship's beam.</summary>
        public const float ReachM = 40f;

        /// <summary>
        /// Walks the round from <paramref name="at"/> (where it crossed the hull) along <paramref name="dir"/> and fills <paramref name="into"/> (at least <see cref="PartDamage.MaxParts"/> long).
        /// </summary>
        /// <param name="terrain">The world to carry it through (a vehicle's layout), carried from <paramref name="start"/> — or null: nothing between the boxes, the round keeps
        /// <paramref name="damage"/> / <paramref name="penetration"/> (the values PAST the hull).</param>
        /// <returns>How many parts it strikes.</returns>
        public static int Walk(EntityRepository repo, Entity body, Vector3 start, Vector3 at, Vector3 dir, float damage, float penetration,
                               Fdp.Toolkit.World.IWorldQuery? terrain, Span<InnerHit> into)
        {
            if (dir.LengthSquared() < 1e-10f || !repo.IsAlive(body) || !repo.HasComponent<SimTransform>(body)
                || VehicleBody.Of(repo, body) is not { } shape) return 0;
            dir = Vector3.Normalize(dir);
            var far = at + dir * ReachM;
            if (terrain != null)
            {
                float d0 = damage, p0 = penetration;   // where the round ends inside: the first wall it cannot pass, else ReachM on
                if (TerrainPenetration.Carry(terrain, start, far, ref d0, ref p0, out float stopT)) far = Vector3.Lerp(start, far, stopT);
            }
            var tf = BodyPartHit.Placed(repo.GetComponentRO<SimTransform>(body));
            Span<BodyBox> boxes = stackalloc BodyBox[VehicleBody.MaxBoxes];
            int nb = VehicleBody.Pose(shape, VehicleBody.SizeOf(repo, body, shape), 0f, shape.Kit.RestElevation, boxes);
            Span<BodyPartHitResult> entries = stackalloc BodyPartHitResult[VehicleBody.MaxBoxes];
            int ne = BodyPartHit.Entries(boxes[..nb], tf.Position, tf.Rotation, at, far, entries);
            int n = 0;
            for (int i = 0; i < ne && n < into.Length; i++)
            {
                var e = entries[i];
                byte part = VehicleBody.PartOf(shape, e.Part, e.LocalPoint);
                if (part == VehiclePart.Hull) continue;
                bool seen = false;
                for (int k = 0; k < n; k++) if (into[k].Part == part) { seen = true; break; }
                if (seen) continue;   // one hit per PART (two fuel tanks on one line are one Fuel hit)
                var hitAt = Vector3.Lerp(at, far, e.T);
                float dmg = damage, pen = penetration;
                if (terrain != null && TerrainPenetration.Carry(terrain, start, hitAt, ref dmg, ref pen, out _)) break;   // stopped before this box: nothing beyond
                into[n++] = new InnerHit(part, hitAt, e.Face, dmg, pen);
            }
            return n;
        }
    }
}
