using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Physics.Components;

namespace Fdp.Toolkit.Physics.BodyParts
{
    /// <summary>The frame a placed hit mark's metre point is in: the one the struck part MOVES with (gateway DD-039 section 10, P-8b).</summary>
    public enum MarkFrame : byte
    {
        /// <summary>No metre point: a person's marks follow his animated parts by the part-box point (P-8c); or a part the plan does not have.</summary>
        Unknown = 0,
        /// <summary>The body's own frame: x forward, y left, z up (the <c>SimTransform</c> frame), origin at the entity's position (its reference point, on the ground), as <see cref="VehicleBody.Pose(VehicleShape, Vector3, float, float, Span{BodyBox})"/> poses the kit.</summary>
        Body = 1,
        /// <summary>The turret's frame at ZERO traverse: the body's axes, origin on the turret's pivot (the point the turret turns about, on the ground plane). Turn the point by the traverse about Z to place it.</summary>
        Turret = 2,
        /// <summary>The gun's frame at zero traverse and ZERO elevation: the body's axes, origin on the gun's trunnion.</summary>
        Gun = 3,
    }

    /// <summary>One hit mark placed on its body plan (<see cref="HitMarkPlace.Of"/>): the plan the struck entity has (<see cref="BodyPlan.None"/> = no known plan), the part id in THAT plan, the frame and the point in metres in it.</summary>
    public readonly record struct HitMarkPlacement(BodyPlan Plan, byte Part, MarkFrame Frame, Vector3 Metres, Vector3 Dir = default);   // ⭐ CE-11119 — Dir: the round's travel in THIS frame (unit; zero = unknown)

    /// <summary>
    /// ⭐⭐ <c>CE-11113</c> (gateway DD-039 section 10, P-8; R-157) — ONE rule that says what a recorded hit mark MEANS: from the struck entity (its body plan, found as the ray test finds it: a person, else
    /// <see cref="VehicleBody.Of(EntityRepository, Entity)"/>) and the ring's (part, point in the part's unit box) → the plan the part belongs to, the frame it moves with and the point in METRES in that frame,
    /// from the part geometry the hit test and the 3-D map share (<see cref="VehicleBody.Placed"/>, <see cref="VehicleBody.PartTransform"/>, <see cref="VehicleBody.BoxOf"/>) — never a copy.
    /// <para>The ring stores the point in the unit box of the box the ray ENTERED (−0.5 … 0.5 of its extent, in the box's own axes, turned with the turret at the moment of the hit) and, since CE-11113, WHICH box
    /// (the kit part index + 1, <see cref="HitMarks.BoxOf"/>): the mark is placed in THAT box. Only when the ordinal is unknown (0: an older sender, a mark with no box) or inconsistent with the part, the LARGEST box of the part is taken. The engine's mark is in the main hull box's unit box (its engine third is the part, not a box of its own): the metres are
    /// from that WHOLE box. Metres are posed at zero traverse and zero elevation (a weapon system fully deployed), so a turret mark does not move when the turret later turns.</para>
    /// Called only when a ring's <c>NextSeq</c> moved; no LINQ.
    /// </summary>
    public static class HitMarkPlace
    {
        /// <summary>Places the mark (<paramref name="part"/>, <paramref name="local"/>) on <paramref name="body"/>.</summary>
        public static HitMarkPlacement Of(EntityRepository world, Entity body, byte part, Vector3 local, byte ordinal = 0, Vector3 dirBox = default)
        {
            if (!world.IsAlive(body)) return default;
            if (PhysicsColliderReaders.IsPerson(world, body))
                return new HitMarkPlacement(BodyPlan.Person, part < PersonPart.Count ? part : PersonPart.None, MarkFrame.Unknown, default);
            if (VehicleBody.Of(world, body) is not { } shape) return default;
            int count = shape.Plan switch
            {
                BodyPlan.TrackedVehicle or BodyPlan.WheeledVehicle or BodyPlan.Watercraft => VehiclePart.Count,   // ⭐ CE-3751 — a boat
                BodyPlan.WeaponSystem => WeaponPart.Count,
                BodyPlan.Rotorcraft or BodyPlan.FixedWing => AircraftPart.Count,
                _ => 0,
            };
            if (count == 0 || part >= count) return default;
            return Place(shape, VehicleBody.SizeOf(world, body, shape), part, local, ordinal, dirBox);
        }

        /// <summary>The placement of a mark on a vehicle <paramref name="shape"/> of <paramref name="size"/> (the pure form the rails call).</summary>
        public static HitMarkPlacement Place(VehicleShape shape, Vector3 size, byte part, Vector3 local, byte ordinal = 0, Vector3 dirBox = default)
        {
            var (parts, pivotF, trunnionF) = VehicleBody.Placed(shape, size);
            var toBody = Matrix4x4.CreateTranslation(shape.KitToBody);
            bool vehicle = shape.Plan is BodyPlan.TrackedVehicle or BodyPlan.WheeledVehicle or BodyPlan.Watercraft;
            int best = Recorded(parts, shape, vehicle, part, ordinal);   // ⭐ the box the round entered, when the ring says (kit part index + 1)
            float bestVolume = -1f;
            for (int i = 0; best < 0 && i < parts.Length; i++)
            {
                var p = parts[i];
                bool engineBox = p.EngineBox && shape.EngineEnd != EngineEnd.None;
                // a vehicle's Engine mark is the engine box's; its Hull mark is any hull box, the engine box too (the rest of it)
                bool wanted = vehicle && part == VehiclePart.Engine ? engineBox : p.Part == part;
                if (!wanted) continue;
                var box = VehicleBody.BoxOf(p.Part, p.Shape, VehicleBody.PartTransform(p, size, pivotF, trunnionF, 0f, 0f) * toBody);
                float volume = box.Half.X * box.Half.Y * box.Half.Z;
                if (volume > bestVolume) { bestVolume = volume; best = i; }
            }
            if (best < 0) return new HitMarkPlacement(shape.Plan, part, MarkFrame.Unknown, default);
            var chosen = parts[best];
            var b = VehicleBody.BoxOf(chosen.Part, chosen.Shape, VehicleBody.PartTransform(chosen, size, pivotF, trunnionF, 0f, 0f) * toBody);
            var inBox = new Vector3(local.X * 2f * b.Half.X, local.Y * 2f * b.Half.Y, local.Z * 2f * b.Half.Z);
            var body = b.Centre + Vector3.Transform(inBox, b.Rotation);
            var turretOrigin = new Vector3(pivotF.X * size.X, pivotF.Y * size.Y, 0f) + shape.KitToBody;
            var trunnion = new Vector3(trunnionF.X * size.X, 0f, trunnionF.Y * size.Z) + shape.KitToBody;
            // ⭐ CE-11119 — the round's travel (the ring keeps it in the struck BOX's axes) in the mark's frame: the box's own rotation at zero traverse / elevation, as the point's
            var dir = dirBox == Vector3.Zero ? default : Vector3.Normalize(Vector3.Transform(dirBox, b.Rotation));
            return chosen.Role switch
            {
                KitRole.Turret => new HitMarkPlacement(shape.Plan, part, MarkFrame.Turret, body - turretOrigin, dir),
                KitRole.Gun => new HitMarkPlacement(shape.Plan, part, MarkFrame.Gun, body - trunnion, dir),
                _ => new HitMarkPlacement(shape.Plan, part, MarkFrame.Body, body, dir),
            };
        }

        /// <summary>The kit part index the ring's box ordinal names when it is consistent with the mark's part (the part id, the engine box for an Engine mark); else -1 (unknown: the largest box of the part is used).</summary>
        private static int Recorded(VehicleKitPart[] parts, VehicleShape shape, bool vehicle, byte part, byte box)
        {
            int i = box - 1;
            if (box == 0 || i >= parts.Length) return -1;
            var p = parts[i];
            bool ok = vehicle && part == VehiclePart.Engine ? p.EngineBox && shape.EngineEnd != EngineEnd.None : p.Part == part;
            return ok ? i : -1;
        }

        /// <summary>The box (in the frame the mark is in, at zero traverse / elevation) the metre point of mark (<paramref name="part"/>, ·) lies in: its centre, half extents and rotation, as <see cref="Place"/> uses them. For the rails.</summary>
        public static bool TryBoxOf(VehicleShape shape, Vector3 size, byte part, out BodyBox box, out MarkFrame frame, out Vector3 frameOrigin, byte ordinal = 0)
        {
            box = default; frame = MarkFrame.Unknown; frameOrigin = default;
            var (parts, pivotF, trunnionF) = VehicleBody.Placed(shape, size);
            var toBody = Matrix4x4.CreateTranslation(shape.KitToBody);
            bool vehicle = shape.Plan is BodyPlan.TrackedVehicle or BodyPlan.WheeledVehicle or BodyPlan.Watercraft;
            float bestVolume = -1f; int best = Recorded(parts, shape, vehicle, part, ordinal);
            if (best >= 0) box = VehicleBody.BoxOf(parts[best].Part, parts[best].Shape, VehicleBody.PartTransform(parts[best], size, pivotF, trunnionF, 0f, 0f) * toBody);
            for (int i = 0; best < 0 && i < parts.Length; i++)
            {
                var p = parts[i];
                bool wanted = vehicle && part == VehiclePart.Engine ? p.EngineBox && shape.EngineEnd != EngineEnd.None : p.Part == part;
                if (!wanted) continue;
                var b = VehicleBody.BoxOf(p.Part, p.Shape, VehicleBody.PartTransform(p, size, pivotF, trunnionF, 0f, 0f) * toBody);
                float v = b.Half.X * b.Half.Y * b.Half.Z;
                if (v > bestVolume) { bestVolume = v; best = i; box = b; }
            }
            if (best < 0) return false;
            var chosen = parts[best];
            frame = chosen.Role switch { KitRole.Turret => MarkFrame.Turret, KitRole.Gun => MarkFrame.Gun, _ => MarkFrame.Body };
            frameOrigin = frame switch
            {
                MarkFrame.Turret => new Vector3(pivotF.X * size.X, pivotF.Y * size.Y, 0f) + shape.KitToBody,
                MarkFrame.Gun => new Vector3(trunnionF.X * size.X, 0f, trunnionF.Y * size.Z) + shape.KitToBody,
                _ => default,
            };
            return true;
        }
    }
}
