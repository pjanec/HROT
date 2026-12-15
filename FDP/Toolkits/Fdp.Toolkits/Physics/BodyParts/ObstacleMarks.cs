using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>
    /// ⭐⭐ <c>CE-11117</c> (docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md §17; the obstacles-as-terrain design stays as it is, R-243 / CE-3136 P-7a) — a round that ENTERS a static
    /// obstacle's prism (a parked car: the bullet narrow phase skips it, the TERRAIN carries the round through its material) also leaves a
    /// <see cref="HitMarks"/> entry on the obstacle's entity when that entity has a vehicle kit. ⛔ The round's ballistics are untouched: only a mark is written.
    /// The rule: the kit's OWN part test along the round's segment (<see cref="BodyPartRay.TryHit"/>, the one a moving vehicle gets); when the kit is smaller than the obstacle's prism and the
    /// segment misses every kit box, the kit box NEAREST the crossing point takes the mark, the point clamped into that box. ⭐ Called from <see cref="BallisticsSystem"/> (a serial
    /// system, like <see cref="Fdp.Toolkit.Physics.Systems.HitResolutionSystem"/>, which writes person / vehicle marks the same way). No allocation: a per-thread posed-box buffer.
    /// </summary>
    public static class ObstacleMarks
    {
        [ThreadStatic] private static BodyBox[]? t_boxes;

        /// <summary>
        /// Marks the obstacle of entity index <paramref name="obstacleIndex"/> for a round that flew <paramref name="from"/> → <paramref name="to"/> and entered its prism at
        /// <paramref name="entry"/>. Returns true when a mark was written. Nothing happens for an obstacle that is gone, or has no kit (a barrier, a block).
        /// </summary>
        public static bool Strike(EntityRepository repo, int obstacleIndex, Vector3 from, Vector3 to, Vector3 entry, HitMarkKind kind)
        {
            if (obstacleIndex < 0 || !repo.IsComponentTypeRegistered<StaticObstacle>()) return false;
            var e = repo.GetEntityByIndex(obstacleIndex);
            if (e.IsNull || !repo.IsAlive(e) || !repo.HasComponent<StaticObstacle>(e) || !repo.HasComponent<SimTransform>(e)) return false;
            if (VehicleBody.Of(repo, e) is not { } shape) return false;
            var boxes = t_boxes ??= new BodyBox[VehicleBody.MaxBoxes];
            var tf = BodyPartHit.Placed(in repo.GetComponentRO<SimTransform>(e));   // a zero / non-finite rotation is unturned
            if (BodyPartRay.TryHit(repo, e, from, to, boxes, out var hit, out _))
            {
                HitMarksWriter.Mark(repo, e, hit.Part, hit.LocalPoint, (byte)hit.Face, kind, hit.Box, hit.Dir);
                return true;
            }
            // the kit is smaller than the obstacle's prism: the box nearest the crossing, the point clamped into it
            var size = VehicleBody.SizeOf(repo, e, shape);
            int nb = VehicleBody.Pose(shape, size, 0f, shape.Kit.RestElevation, 1f, boxes);
            if (nb <= 0) return false;
            var toBody = Quaternion.Inverse((Quaternion)tf.Rotation);
            var lp = Vector3.Transform(entry - tf.Position, toBody);
            var travel = Vector3.Transform(to - from, toBody);
            int best = -1; float bestD = float.MaxValue; Vector3 bestClamped = default;
            for (int i = 0; i < nb; i++)
            {
                ref readonly var bx = ref boxes[i];
                var pp = Vector3.Transform(lp - bx.Centre, Quaternion.Inverse(bx.Rotation));
                var c = new Vector3(System.Math.Clamp(pp.X, -bx.Half.X, bx.Half.X), System.Math.Clamp(pp.Y, -bx.Half.Y, bx.Half.Y), System.Math.Clamp(pp.Z, -bx.Half.Z, bx.Half.Z));
                float d = Vector3.DistanceSquared(pp, c);
                if (d < bestD) { bestD = d; best = i; bestClamped = c; }
            }
            if (best < 0) return false;
            var box = boxes[best];
            var unit = new Vector3(Div(bestClamped.X, box.Half.X), Div(bestClamped.Y, box.Half.Y), Div(bestClamped.Z, box.Half.Z)) * 0.5f;
            var travelBody = travel;
            if (box.FaceYaw != 0f) travel = Vector3.Transform(travel, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -box.FaceYaw));
            byte part = VehicleBody.PartOf(shape, box.Part, unit);
            HitMarksWriter.Mark(repo, e, part, unit, (byte)BodyPartHit.ArcFaceOf(travel), kind, (byte)(best + 1), Vector3.Transform(travelBody, Quaternion.Inverse(box.Rotation)));
            return true;
        }

        private static float Div(float a, float b) => b > 1e-6f ? a / b : 0f;
    }
}
