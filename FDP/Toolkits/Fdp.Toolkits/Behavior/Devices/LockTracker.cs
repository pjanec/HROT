using System;
using System.Numerics;
using Fdp.Toolkit.World;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// Simulated devices SD-S4d (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13g D-174 / D-180) - THE ONE LOCK TRACKER, pure: what a unit's TRACK does once it has designated a target. The lock is HELD while
    /// the sight sees the target (inside its field, and the line to it not blocked) and DROPPED to LOST after the type's <c>LockLossSeconds</c> unseen; a unit whose sight follows its lock (the RWS's slaved camera)
    /// turns toward it at <see cref="SlewDegPerSec"/> - so a target that crosses faster than the camera can follow, or is hidden, is lost the way a real tracker loses it. No state of its own: the caller (the device)
    /// keeps <see cref="FireControl.LockState"/> and the unseen clock in its memory, on SIM time (a pause stands them still, D-180). 0 B.
    /// </summary>
    public static class LockTracker
    {
        /// <summary><see cref="FireControl.LockState"/>: nothing held.</summary>
        public const byte Search = 0;
        /// <summary><see cref="FireControl.LockState"/>: a target is held.</summary>
        public const byte Tracking = 1;
        /// <summary><see cref="FireControl.LockState"/>: the target was unseen for too long - nothing is held; a new TRACK is needed.</summary>
        public const byte Lost = 2;

        /// <summary>How fast the sight head follows its lock (degrees per second) - faster than the operator's stick (the tracker is the drive's servo).</summary>
        public const float SlewDegPerSec = 60f;

        /// <summary>The height above a target's reference point the tracker looks at (m): the middle of a man or a light vehicle. The muscle's own aim (<c>AimPoint.Middle</c>) is the weapon's; this is the sight's.</summary>
        public const float MidHeightM = 1f;

        private const float Deg = MathF.PI / 180f;

        /// <summary>
        /// Is <paramref name="target"/> seen from <paramref name="eye"/> by a sight looking along <paramref name="lineOfSight"/> (a unit vector) with a field of <paramref name="fovDegrees"/>: inside the half-angle, and
        /// <paramref name="world"/>'s sight line to it not blocked (null world = no terrain: only the field counts).
        /// </summary>
        public static bool Sees(Vector3 eye, Vector3 lineOfSight, float fovDegrees, Vector3 target, IWorldQuery? world)
        {
            var to = target - eye;
            float d = to.Length();
            if (d < 0.5f) return true;   // on top of the sight: nothing to be out of the field of
            if (lineOfSight.LengthSquared() < 0.25f) return false;
            float cos = Vector3.Dot(Vector3.Normalize(lineOfSight), to / d);
            if (cos < MathF.Cos(0.5f * fovDegrees * Deg)) return false;
            return world == null || !world.SightBlocked(eye, target);
        }

        /// <summary>
        /// One step of a HELD lock: <paramref name="unseen"/> (sim s the target has been out of sight) is cleared while it is <paramref name="seen"/>, else grows by <paramref name="dt"/>; once it reaches
        /// <paramref name="lossSeconds"/> the lock is <see cref="Lost"/>. A paused frame (dt 0) changes nothing, so the loss clock stands still across a pause (D-180).
        /// </summary>
        public static byte Step(ref float unseen, bool seen, float dt, float lossSeconds)
        {
            if (seen) { unseen = 0f; return Tracking; }
            unseen += dt;
            return unseen >= lossSeconds ? Lost : Tracking;
        }

        /// <summary>
        /// Turns a sight line (<paramref name="az"/> counter-clockwise from +x, <paramref name="el"/> up, radians) toward <paramref name="to"/> by at most <see cref="SlewDegPerSec"/> x <paramref name="dt"/> on
        /// each axis. Returns true when it points at it.
        /// </summary>
        public static bool Slew(ref float az, ref float el, Vector3 to, float dt)
        {
            if (to.LengthSquared() < 1e-6f) return true;
            to = Vector3.Normalize(to);
            float wantAz = MathF.Atan2(to.Y, to.X), wantEl = MathF.Asin(Math.Clamp(to.Z, -1f, 1f));
            float step = SlewDegPerSec * Deg * MathF.Max(0f, dt);
            float dAz = Wrap(wantAz - az), dEl = wantEl - el;
            az = Wrap(az + Math.Clamp(dAz, -step, step));
            el += Math.Clamp(dEl, -step, step);
            return MathF.Abs(dAz) <= step && MathF.Abs(dEl) <= step;
        }

        private static float Wrap(float a)
        {
            while (a > MathF.PI) a -= 2f * MathF.PI;
            while (a <= -MathF.PI) a += 2f * MathF.PI;
            return a;
        }
    }
}
