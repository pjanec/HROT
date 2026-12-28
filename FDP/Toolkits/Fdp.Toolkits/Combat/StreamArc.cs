using System;
using System.Numerics;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ <c>CE-3901</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9 W-3 / W-4) — THE stream law: a jet thrown at <c>speed</c> falls on a gravity arc (no drag).
    /// <see cref="Launch"/> picks the LOW solution that reaches the aim point (beyond reach: the 45° arc, which falls short); <see cref="Point"/> walks it;
    /// <see cref="Landing"/> traces it in <see cref="Segments"/> pieces until a wall / the ground stops it (the caller's line test) or it reaches the aim. ONE law for
    /// water (where it lands) and for a flame munition with a stream speed (its tube, <see cref="InTube"/>). Pure: no allocation.
    /// </summary>
    public static class StreamArc
    {
        public const float Gravity = 9.81f;
        /// <summary>The pieces an arc is traced in (each a straight line the caller tests).</summary>
        public const int Segments = 12;

        /// <summary>The farthest a stream thrown at <paramref name="speed"/> reaches on level ground (m): v² / g.</summary>
        public static float Reach(float speed) => speed * speed / Gravity;

        /// <summary>
        /// The launch velocity that throws a stream at <paramref name="speed"/> from <paramref name="origin"/> onto <paramref name="aim"/> (the low arc), and the flight
        /// time to it. False when the aim is beyond reach: then the 45° arc toward it (it falls short) and the time it takes to come back to the origin's height.
        /// </summary>
        public static bool Launch(Vector3 origin, Vector3 aim, float speed, out Vector3 velocity, out float time)
        {
            var flat = new Vector2(aim.X - origin.X, aim.Y - origin.Y);
            float d = flat.Length(), h = aim.Z - origin.Z;
            var dir = d > 1e-4f ? flat / d : Vector2.UnitX;
            float v2 = speed * speed;
            float disc = v2 * v2 - Gravity * (Gravity * d * d + 2f * h * v2);
            if (speed <= 0f) { velocity = Vector3.Zero; time = 0f; return false; }
            if (d < 1e-3f)
            {
                velocity = new Vector3(0f, 0f, h >= 0f ? speed : -speed);
                time = MathF.Abs(h) / speed;
                return v2 >= 2f * Gravity * MathF.Max(h, 0f);
            }
            float tanTheta, cos, sin;
            bool reaches = disc >= 0f;
            if (reaches) tanTheta = (v2 - MathF.Sqrt(disc)) / (Gravity * d);
            else tanTheta = 1f;   // 45°: the farthest it goes
            cos = 1f / MathF.Sqrt(1f + tanTheta * tanTheta);
            sin = tanTheta * cos;
            velocity = new Vector3(dir.X * speed * cos, dir.Y * speed * cos, speed * sin);
            float vx = speed * cos;
            time = reaches ? d / vx : 2f * speed * sin / Gravity;
            return reaches;
        }

        /// <summary>Where the stream is <paramref name="t"/> seconds after it left <paramref name="origin"/>.</summary>
        public static Vector3 Point(Vector3 origin, Vector3 velocity, float t)
            => origin + velocity * t + new Vector3(0f, 0f, -0.5f * Gravity * t * t);

        /// <summary>
        /// Traces the arc in <see cref="Segments"/> pieces; <paramref name="clear"/>(a, b) says whether the piece a→b is free (a wall, the ground). Returns the point
        /// where the stream comes down — the start of the first blocked piece, else the arc's end — and the distance travelled along the arc to it.
        /// </summary>
        public static Vector3 Landing<TLine>(Vector3 origin, Vector3 velocity, float time, ref TLine clear, out float along) where TLine : struct, ILine
            => Landing(origin, velocity, time, ref clear, out along, out _);

        /// <inheritdoc cref="Landing{TLine}(Vector3, Vector3, float, ref TLine, out float)"/>
        /// <summary>⭐ §9.7 V-1 — as above, also how many of the <see cref="Segments"/> pieces were flown before it came down (a renderer draws the arc that far).</summary>
        public static Vector3 Landing<TLine>(Vector3 origin, Vector3 velocity, float time, ref TLine clear, out float along, out int pieces) where TLine : struct, ILine
        {
            along = 0f;
            pieces = 0;
            var a = origin;
            for (int i = 1; i <= Segments; i++)
            {
                var b = Point(origin, velocity, time * i / Segments);
                if (!clear.Clear(a, b)) return a;
                along += Vector3.Distance(a, b);
                pieces = i;
                a = b;
            }
            return a;
        }

        /// <summary>A line test the arc asks of each piece (a struct, so the trace allocates nothing).</summary>
        public interface ILine { bool Clear(Vector3 a, Vector3 b); }

        /// <summary>
        /// ⭐ W-4 — is <paramref name="point"/> inside the stream's TUBE: within <c>tan(halfAngle)</c> × the distance along the arc of the nearest arc piece (a flame on
        /// the arc spreads as its cone does), before <paramref name="time"/>?
        /// </summary>
        public static bool InTube(Vector3 origin, Vector3 velocity, float time, float halfAngleRad, Vector3 point) => InTube(origin, velocity, time, halfAngleRad, point, out _);

        /// <inheritdoc cref="InTube(Vector3, Vector3, float, float, Vector3)"/>
        /// <summary>⭐ CE-3909 — as above, also the stream's point nearest <paramref name="point"/> (a caller checks nothing solid stands between them).</summary>
        public static bool InTube(Vector3 origin, Vector3 velocity, float time, float halfAngleRad, Vector3 point, out Vector3 at)
            => InTube(origin, velocity, time, halfAngleRad, point, float.PositiveInfinity, out at);

        /// <summary>⭐ CE-3909 — as above, the tube's radius at most <paramref name="maxRadius"/> (a liquid stream stays a rod; it spreads where it lands — the splash).</summary>
        public static bool InTube(Vector3 origin, Vector3 velocity, float time, float halfAngleRad, Vector3 point, float maxRadius, out Vector3 at)
        {
            at = origin;
            float spread = MathF.Tan(halfAngleRad), along = 0f;
            var a = origin;
            for (int i = 1; i <= Segments; i++)
            {
                var b = Point(origin, velocity, time * i / Segments);
                var ab = b - a;
                float len2 = ab.LengthSquared();
                float k = len2 > 1e-8f ? Math.Clamp(Vector3.Dot(point - a, ab) / len2, 0f, 1f) : 0f;
                float len = MathF.Sqrt(len2);
                var nearest = a + ab * k;
                float r = MathF.Min(MathF.Max(0.3f, spread * (along + len * k)), maxRadius);
                if (Vector3.DistanceSquared(point, nearest) <= r * r) { at = nearest; return true; }
                along += len;
                a = b;
            }
            return false;
        }
    }
}
