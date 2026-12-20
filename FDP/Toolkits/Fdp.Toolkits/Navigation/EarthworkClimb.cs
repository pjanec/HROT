using System;
using System.Numerics;
using Fdp.Core;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐⭐ <c>CE-13062</c> (📄 docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md §9 VT-11, VT-17; behaviors' NOTE "The AI Climb" A1–A6) — a man
    /// CROSSING an earthwork's edge on a climb link: out of a trench (up, ~2.5 s, rolling over the lip on elbows and knees) or into one (down, ~1 s,
    /// sitting on the lip and sliding). The ONE traversal for the AI's path and (later) the player's Space.
    /// <para>⭐ While it is on him the walker's step moves him only along it (<c>CarKinematicsSystem</c>), LOW — the stance system holds him crouched
    /// (<c>StanceTransitionSystem</c>) — and his move stays Running; at its end he is ON the mesh at the link's far end and takes the stance the brain
    /// REQUESTED (<c>StanceIntent</c>, un-acknowledged at the start): ⛔ the body reads no threat (user, R-2177).</para>
    /// <para>⭐ Interrupted only by his going down (death, a knock-down); a new move order waits for the end. Recorded and unmanaged, so a replay and
    /// every thread count see the same climb (A6).</para>
    /// </summary>
    [ComponentId(GlobalComponentIds.EarthworkClimb)]
    [DataPolicy(DataPolicy.Default)]
    public struct EarthworkClimb
    {
        /// <summary>Where the climb starts (the link's near end, at his feet).</summary>
        public Vector3 From;
        /// <summary>Where it ends (the link's far end, on the mesh).</summary>
        public Vector3 To;
        /// <summary>Seconds spent on it so far.</summary>
        public float Elapsed;
        /// <summary>Its length (s): <see cref="EarthworkClimbs.UpSeconds"/> out, <see cref="EarthworkClimbs.DownSeconds"/> in.</summary>
        public float Duration;
        /// <summary>The trajectory he followed when it began, and the progress (m along it) at the link's far end — his move resumes there.</summary>
        public int TrajectoryId;
        /// <inheritdoc cref="TrajectoryId"/>
        public float ProgressAtEnd;
        /// <summary>1 once the stance has been set low (the first step); 0 before.</summary>
        public byte Started;
    }

    /// <summary>⭐ <c>CE-13062</c> — the climb's rules: its times, where he is along it, when one may begin.</summary>
    public static class EarthworkClimbs
    {
        /// <summary>Out of a trench (up): he pushes up and rolls over the lip (VT-11, VT-17).</summary>
        public const float UpSeconds = 2.5f;
        /// <summary>Into a trench (down): he sits on the lip and slides (VT-11).</summary>
        public const float DownSeconds = 1.0f;
        /// <summary>How close (m, horizontally) to a climb waypoint a walker begins the climb.</summary>
        public const float StartReachM = 0.6f;

        /// <summary>A new climb from <paramref name="from"/> to <paramref name="to"/>: up when the far end is higher.</summary>
        public static EarthworkClimb Begin(Vector3 from, Vector3 to, int trajectoryId, float progressAtEnd)
            => new()
            {
                From = from, To = to, TrajectoryId = trajectoryId, ProgressAtEnd = progressAtEnd,
                Duration = to.Z > from.Z ? UpSeconds : DownSeconds,
            };

        /// <summary>
        /// Where he is <paramref name="t"/> (0…1) along the climb. UP: he RISES over the first 70 % close to the wall (a quarter of the way across),
        /// then rolls over onto the ground. DOWN: he slides — across and down together, falling faster at the end.
        /// </summary>
        public static Vector3 At(in EarthworkClimb c, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            var a = new Vector2(c.From.X, c.From.Y); var b = new Vector2(c.To.X, c.To.Y);
            if (c.To.Z > c.From.Z)
            {
                const float Rise = 0.7f;
                float across = t < Rise ? 0.25f * (t / Rise) : 0.25f + 0.75f * ((t - Rise) / (1f - Rise));
                float up = MathF.Min(1f, t / Rise);
                var xy = Vector2.Lerp(a, b, across);
                return new Vector3(xy, c.From.Z + (c.To.Z - c.From.Z) * up);
            }
            var p = Vector2.Lerp(a, b, t);
            return new Vector3(p, c.From.Z + (c.To.Z - c.From.Z) * t * t);
        }
    }
}
