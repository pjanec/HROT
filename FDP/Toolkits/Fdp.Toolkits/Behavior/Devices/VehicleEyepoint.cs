using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4751 (DESIGN_Simulated_Devices §3v-C SV-1; training stations TST-11 / E-60) — THE rule for where a vehicle seat's EYE is in the world: the hull's pose composed with the seat's place and facing
    /// (the TKB's <see cref="SeatDto"/> — the world keeps roles and the places of STATION seats only), plus the eye's height above the place. A FUNCTION of the recorded hull pose and static seat data:
    /// nothing is stored, so a replay gets the same view by construction. 0 B (a list index loop, no allocation).
    /// <para>Eyes: <c>seat</c> — seated <see cref="SitEyeHeight"/> above the place (the place is the hips), standing <see cref="StandEyeHeight"/> (the place is the feet); <c>hatch</c> — <see cref="StandEyeHeight"/>: stood up through the hatch.</para>
    /// </summary>
    public static class VehicleEyepoint
    {
        public const float SitEyeHeight = 0.75f, StandEyeHeight = 1.65f;

        /// <summary>The eye height above a seat's place for <paramref name="eye"/> (<c>seat</c> | <c>hatch</c>); false for any other name.</summary>
        public static bool TryEyeHeight(SeatPose pose, string eye, out float height)
        {
            height = 0f;
            switch (eye)
            {
                case "seat": height = pose == SeatPose.Stand ? StandEyeHeight : SitEyeHeight; return true;
                case "hatch": height = StandEyeHeight; return true;
                default: return false;
            }
        }

        /// <summary>The world pose of the eye of <paramref name="vehicle"/>'s first seat of <paramref name="role"/> in <paramref name="seats"/> (its TKB type's); false when the vehicle has no pose, no such seat or the eye is unknown.</summary>
        public static bool TryWorld(EntityRepository world, Entity vehicle, IReadOnlyList<SeatDto> seats, SeatRole role, string eye, out Vector3 position, out Quaternion rotation)
        {
            position = default; rotation = Quaternion.Identity;
            if (vehicle.IsNull || !world.IsAlive(vehicle) || !world.HasComponent<SimTransform>(vehicle)) return false;
            for (int i = 0; i < seats.Count; i++)
            {
                var seat = seats[i];
                if (seat.Role != role || !TryEyeHeight(seat.Pose, eye, out float height)) continue;
                ref readonly var hull = ref world.GetComponentRO<SimTransform>(vehicle);
                position = hull.Position + Vector3.Transform(new Vector3(seat.X, seat.Y, seat.Z + height), hull.Rotation);
                rotation = hull.Rotation * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, seat.FacingDegrees * (MathF.PI / 180f));
                return true;
            }
            return false;
        }
    }
}
