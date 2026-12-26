using System;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ WL-2 (docs/DESIGN_Weapon_Layers.md §5c, W-8, W-9) — a turret's limits and slew, pure arithmetic on <see cref="TurretPose"/>
    /// (radians) against its <see cref="TurretDto"/> (degrees). A full-circle traverse (−180…180) turns the short way round; a limited
    /// arc slews inside it and never through its dead zone.
    /// </summary>
    public static class TurretSlew
    {
        private const float Deg = MathF.PI / 180f;

        /// <summary>Both angles within this of the aim count as on target (0.5°).</summary>
        public const float OnTargetTolerance = 0.5f * Deg;

        /// <summary>True when the turret traverses all round.</summary>
        public static bool IsFullCircle(TurretDto t) => t.TraverseMaxDeg - t.TraverseMinDeg >= 359.9f;

        /// <summary>⭐ <c>CE-5121</c> — an arc that crosses straight astern is written with <c>TraverseMaxDeg</c> above 180, counter-clockwise from the minimum (the seats'
        /// convention, <c>WeaponSystems.InTraverse</c>: the cutter's aft turret is 30° … 330°). Every other arc is a plain interval inside ±180°.</summary>
        private static bool CrossesAstern(TurretDto t) => t.TraverseMaxDeg > 180f;

        /// <summary>The azimuth <paramref name="az"/> measured from the middle of an arc that crosses astern, and that arc's half width (radians).</summary>
        private static float FromArcMiddle(TurretDto t, float az, out float middle, out float half)
        {
            middle = (t.TraverseMinDeg + t.TraverseMaxDeg) * 0.5f * Deg;
            half = (t.TraverseMaxDeg - t.TraverseMinDeg) * 0.5f * Deg;
            return Wrap(az - middle);
        }

        /// <summary>True when the azimuth alone is inside the turret's traverse.</summary>
        public static bool AzimuthInArc(TurretDto t, float azimuth)
        {
            if (IsFullCircle(t)) return true;
            if (CrossesAstern(t))
            {
                float rel = FromArcMiddle(t, azimuth, out _, out float half);
                return MathF.Abs(rel) <= half + 1e-5f;
            }
            float az = Wrap(azimuth);
            return az >= t.TraverseMinDeg * Deg - 1e-5f && az <= t.TraverseMaxDeg * Deg + 1e-5f;
        }

        /// <summary>⭐ <c>CE-5121</c> — where a turret rests (and is built): forward, or the middle of its arc when forward is outside it (the cutter's: astern).</summary>
        public static float RestAzimuth(TurretDto t)
            => AzimuthInArc(t, 0f) ? 0f : Wrap((t.TraverseMinDeg + t.TraverseMaxDeg) * 0.5f * Deg);

        /// <summary>⭐ <c>CE-19040</c> (NOTE_UnrealIg_To_Backend_Crew_Served_Weapons ⑤ 2) — the elevation a turret is built at: level, or the nearest it can go when level is outside its window
        /// (a mortar's 45°: an un-laid tube stands on its bipod, never lies flat).</summary>
        public static float RestElevation(TurretDto t) => Math.Clamp(0f, t.ElevationMinDeg, Math.Max(t.ElevationMinDeg, t.ElevationMaxDeg)) * Deg;

        /// <summary>True when the turret can point at (<paramref name="azimuth"/>, <paramref name="elevation"/>).</summary>
        public static bool InArc(TurretDto t, float azimuth, float elevation)
        {
            if (elevation < t.ElevationMinDeg * Deg - 1e-5f || elevation > t.ElevationMaxDeg * Deg + 1e-5f) return false;
            return AzimuthInArc(t, azimuth);
        }

        /// <summary>
        /// One step of <paramref name="dt"/> seconds from <paramref name="pose"/> toward (<paramref name="azimuth"/>,
        /// <paramref name="elevation"/>) at the turret's rates, the result kept inside its limits.
        /// </summary>
        public static TurretPose Step(TurretPose pose, float azimuth, float elevation, TurretDto t, float dt)
        {
            float maxAz = MathF.Max(0f, t.TraverseRateDegPerSec) * Deg * dt;
            float maxEl = MathF.Max(0f, t.ElevationRateDegPerSec) * Deg * dt;
            float elGoal = ElevationGoal(elevation, t);
            float azDelta = AzimuthDelta(pose, azimuth, t, out float azNow);

            return new TurretPose
            {
                Azimuth = (Fdp.Core.Angle)(Wrap(azNow + Math.Clamp(azDelta, -maxAz, maxAz))),
                Elevation = (Fdp.Core.Angle)(pose.Elevation + Math.Clamp(elGoal - pose.Elevation, -maxEl, maxEl)),
            };
        }

        /// <summary>
        /// ⭐ <c>CE-1109</c> (DESIGN_Indirect_Fire FM-4) — the seconds <see cref="Step"/> needs from <paramref name="pose"/> to be on
        /// (<paramref name="azimuth"/>, <paramref name="elevation"/>): <see cref="Step"/>'s own arithmetic in closed form — both axes slew
        /// together, so the slower axis decides; the same short way round / inside-the-arc rule; done once within
        /// <see cref="OnTargetTolerance"/>, as <see cref="OnTarget"/> reads it. An axis already there costs 0; one that must move at a rate
        /// of 0 never arrives (+∞).
        /// </summary>
        public static float SecondsTo(TurretPose pose, float azimuth, float elevation, TurretDto t)
        {
            float az = AxisSeconds(MathF.Abs(AzimuthDelta(pose, azimuth, t, out _)), t.TraverseRateDegPerSec);
            float el = AxisSeconds(MathF.Abs(ElevationGoal(elevation, t) - pose.Elevation), t.ElevationRateDegPerSec);
            return MathF.Max(az, el);
        }

        private static float AxisSeconds(float delta, float rateDegPerSec)
            => delta <= OnTargetTolerance ? 0f : rateDegPerSec <= 0f ? float.PositiveInfinity : (delta - OnTargetTolerance) / (rateDegPerSec * Deg);

        private static float ElevationGoal(float elevation, TurretDto t) => Math.Clamp(elevation, t.ElevationMinDeg * Deg, t.ElevationMaxDeg * Deg);

        /// <summary>The azimuth still to turn from <paramref name="pose"/>: the short way round all round, else inside the arc (never
        /// through its dead zone). <paramref name="azNow"/> is the pose's azimuth as the slew starts from it.</summary>
        private static float AzimuthDelta(TurretPose pose, float azimuth, TurretDto t, out float azNow)
        {
            if (IsFullCircle(t))
            {
                azNow = Wrap(pose.Azimuth);
                return Wrap(azimuth - azNow);            // the short way round
            }
            if (CrossesAstern(t))
            {
                float now = Math.Clamp(FromArcMiddle(t, pose.Azimuth, out float middle, out float half), -half, half);
                azNow = Wrap(middle + now);
                return Math.Clamp(Wrap(azimuth - middle), -half, half) - now;   // inside the arc: never through the dead zone ahead
            }
            float lo = t.TraverseMinDeg * Deg, hi = t.TraverseMaxDeg * Deg;
            azNow = Math.Clamp(Wrap(pose.Azimuth), lo, hi);
            return Math.Clamp(Wrap(azimuth), lo, hi) - azNow;   // inside the arc: never through the dead zone
        }

        /// <summary>
        /// ⭐ <c>CE-1307</c> (docs/DESIGN_Weapon_Layers.md W-8b) — the nearest pose the turret CAN take to (<paramref name="azimuth"/>,
        /// <paramref name="elevation"/>): the elevation held inside its limits, the azimuth inside its traverse (the nearer end of the arc).
        /// For the OPERATOR's aim only — a brain's out-of-arc aim still fails (W-8).
        /// </summary>
        public static (float Azimuth, float Elevation) ClampToArc(TurretDto t, float azimuth, float elevation)
        {
            float el = ElevationGoal(elevation, t);
            if (IsFullCircle(t)) return (Wrap(azimuth), el);
            float lo = t.TraverseMinDeg * Deg, hi = t.TraverseMaxDeg * Deg, az = Wrap(azimuth);
            if (AzimuthInArc(t, az)) return (az, el);
            return (Wrap(MathF.Abs(Wrap(az - lo)) <= MathF.Abs(Wrap(az - hi)) ? lo : hi), el);
        }

        /// <summary>True when <paramref name="pose"/> is within <see cref="OnTargetTolerance"/> of the aim on both angles.</summary>
        public static bool OnTarget(TurretPose pose, float azimuth, float elevation)
            => MathF.Abs(Wrap(azimuth - pose.Azimuth)) <= OnTargetTolerance && MathF.Abs(elevation - pose.Elevation) <= OnTargetTolerance;

        /// <summary>An angle into (−π, π].</summary>
        public static float Wrap(float a)
        {
            a %= 2f * MathF.PI;
            if (a <= -MathF.PI) a += 2f * MathF.PI;
            else if (a > MathF.PI) a -= 2f * MathF.PI;
            return a;
        }
    }
}
