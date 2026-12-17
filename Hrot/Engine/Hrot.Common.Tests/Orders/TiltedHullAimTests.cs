using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Common.Orders;
using Xunit;

namespace Hrot.Common.Tests.Orders
{
    /// <summary>
    /// ⭐⭐ <c>CE-13011</c> (MF-1 B-2a VG-7; 📄 docs/DESIGN_Terrain_Height.md §10.1; user <c>2026-12-17</c>: <i>"What about aiming the tank turret to a target if the tank is not
    /// sitting horizontally?"</i>) — on a hull that rests on a slope, the gun's angles are the HULL's (<see cref="BallisticAim.AnglesOf"/>), so its round still goes to the
    /// target, and a gunner's arc (<see cref="SeatSwitch.Clamp"/>) is met at the hull-frame angle, where the gun meets it.
    /// </summary>
    public class TiltedHullAimTests
    {
        private const float D = MathF.PI / 180f;

        private static SimTransform Hull(float yawDeg, float pitchDeg, float rollDeg)
            => new() { Position = new Vector3(100f, 50f, 20f), Rotation = BodyGeometry.Rotation(yawDeg * D, new RestingPose(0f, (Angle)(pitchDeg * D), (Angle)(rollDeg * D))) };

        /// <summary>A tank pitched 15° and rolled 10°: the hull-frame angles to a target 500 m off its bow, turned back by the hull (what <c>Muzzle</c> fires along), point at
        /// the target — and they differ from the horizon's angles by the tilt (so a level-frame aim would miss). 🔴 Red-proof: solve without undoing the hull rotation ⇒ off by ~15°.</summary>
        [Fact]
        public void ATankPitched15AndRolled10_PutsItsRoundOnATarget500mOffItsBow()
        {
            var hull = Hull(20f, 15f, 10f);
            var target = hull.Position + new Vector3(MathF.Cos(20f * D), MathF.Sin(20f * D), 0f) * 500f;
            var dir = Vector3.Normalize(target - hull.Position);
            var (az, el) = BallisticAim.AnglesOf(in hull, dir);
            var fired = Vector3.Transform(new Vector3(MathF.Cos(el) * MathF.Cos(az), MathF.Cos(el) * MathF.Sin(az), MathF.Sin(el)), hull.Rotation);
            float miss = Vector3.Distance(hull.Position + fired * 500f, target);
            Assert.True(miss < 0.05f, $"the round passes {miss:F3} m from the target");
            Assert.InRange(el / D, -16f, -14f);   // the gun lays ~15° DOWN in the hull's frame to hit a target on the level — the tilt, undone
        }

        /// <summary>
        /// A gunner's arc (elevation −10…+20°) on a hull pitched 15° nose up: looking level is −15° in the hull's frame, so the look is held at the arc's −10° — a world pitch
        /// of +5°; inside the arc the look is untouched. 🔴 Red-proof: the old clamp (elevation off the horizon) ⇒ the level look passes unchanged.
        /// </summary>
        [Fact]
        public void AGunnersArc_IsMetAtTheHullFrameAngle_OnAPitchedHull()
        {
            var hull = Hull(0f, 15f, 0f);
            var gun = new StationSeat { HasArc = 1, TraverseMin = (Angle)(-30f * D), TraverseMax = (Angle)(30f * D), ElevationMin = (Angle)(-10f * D), ElevationMax = (Angle)(20f * D) };
            var (yaw, pitch) = SeatSwitch.Clamp(in gun, in hull, 0f, 0f);
            Assert.InRange(pitch / D, 4.5f, 5.5f);
            Assert.InRange(yaw / D, -0.5f, 0.5f);
            var inside = SeatSwitch.Clamp(in gun, in hull, 10f * D, 20f * D);   // 5° up in the hull's frame, 10° right of the bow: inside
            Assert.Equal(10f * D, inside.Yaw, 5);
            Assert.Equal(20f * D, inside.Pitch, 5);
        }
    }
}
