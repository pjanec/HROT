using System;
using System.Numerics;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13154</c> / <c>CE-13155</c> (📄 docs/designs/airborne/DESIGN_Airborne_Insertion.md §10.9) — the arithmetic of a RAM-AIR canopy: can a route still be flown, and the turn and brakes of the landing pattern. Everything
    /// is solved in the AIR the canopy flies in: over the time left that air moves by wind × time, so the landing point is a point fixed in it, and a headwind stronger than the canopy, a height far too great or too small are all one
    /// distance to fly against one distance the height gives. Pure and allocation-free; <see cref="ParachuteModel"/> applies it.
    /// </summary>
    public static class CanopyFlight
    {
        /// <summary>The pattern's legs, by the height each uses (m): downwind from <see cref="PatternM"/>, base from <see cref="BaseM"/>, final from <see cref="FinalM"/>.</summary>
        public const float PatternM = 300f, BaseM = 130f, FinalM = 80f;
        /// <summary>The brakes the pattern is planned at: room to fly faster and slower.</summary>
        public const float PlanBrakes = 0.3f;
        /// <summary>He steers for the point this far ahead on the pattern (m of air); from here down he only holds his heading and trims.</summary>
        public const float LeadM = 25f, StraightInM = 60f;
        /// <summary>A waypoint counts as passed within this (m).</summary>
        public const float PassM = 50f;
        /// <summary>The share of the time his height gives that a route may use: what a turn, a gust and the opening cost.</summary>
        public const float UsableShare = 0.92f;

        public static float Speed(ParachuteDto p, float brakes) => p.ForwardMps * (1f - 0.6f * brakes);
        public static float Sink(ParachuteDto p, float brakes) => MathF.Max(0.1f, p.SinkMps * (1f - (1f - p.BrakeSinkFactor) * brakes));

        /// <summary>The time (s) a canopy flying <paramref name="speed"/> through air that moves with <paramref name="wind"/> needs for the ground leg <paramref name="leg"/>; <see cref="float.PositiveInfinity"/>: never.</summary>
        public static float LegSeconds(Vector2 leg, Vector2 wind, float speed)
        {
            // |leg − wind·t| = speed·t
            float d2 = leg.LengthSquared();
            if (d2 < 1e-4f) return 0f;
            float a = speed * speed - wind.LengthSquared(), b = Vector2.Dot(leg, wind);
            if (MathF.Abs(a) < 0.01f) return b > 0f ? d2 / (2f * b) : float.PositiveInfinity;
            float disc = b * b + a * d2;
            if (disc < 0f || (a < 0f && b <= 0f)) return float.PositiveInfinity;
            return (MathF.Sqrt(disc) - b) / a;
        }

        /// <summary>The heading (radians) that makes good the ground leg <paramref name="leg"/>; one the wind does not allow is flown straight at.</summary>
        public static float Heading(Vector2 leg, Vector2 wind, float speed)
        {
            float t = LegSeconds(leg, wind, speed);
            var air = float.IsInfinity(t) || t < 0.01f ? leg : leg / t - wind;
            return MathF.Atan2(air.Y, air.X);
        }

        /// <summary>
        /// The turn (−1…1) and the brakes (0…1) that bring him from <paramref name="height"/> above it onto <paramref name="target"/>, facing the wind: too high ⇒ a spiral over it; else the pattern — downwind beside it, base, final —
        /// joined wherever his height still allows; too low ⇒ straight in.
        /// </summary>
        /// <param name="mean">The wind between him and the ground, on average.</param>
        public static (float Turn, float Brakes) Land(Vector2 pos, float psi, Vector2 target, float height, Vector2 mean, ParachuteDto p)
        {
            float h = MathF.Max(height, 0f);
            var up = Upwind(mean);
            var side = PatternSide(mean);
            float glide = Speed(p, PlanBrakes) / Sink(p, PlanBrakes);
            float have = h * glide;                                                    // the air he can fly through, at the planned brakes
            var at = pos - target + mean * (h / Sink(p, PlanBrakes));                  // where he is, seen from where the landing point will be in this air
            float full = PatternM * glide;

            if (have <= StraightInM) return Final(pos, psi, target, h, mean, up, side, p);

            var entry = Pattern(full, glide, up, side);
            if (Vector2.Distance(at, entry) + full <= have)
                return at.Length() > ParachuteModel.SpiralRadiusM ? (Steer(Angle(-at), psi), PlanBrakes) : (ParachuteModel.SpiralTurn, PlanBrakes);   // ⭐ CE-13157 — at the pattern's brakes: one sink rate from here to the ground, so a man who joins the pattern first is not caught up by the man above him

            // the farthest point back on the pattern he can still reach and fly on from, a little ahead of him
            for (float s = MathF.Min(full, have - LeadM); s > 0f; s -= 10f)
            {
                var to = Pattern(s, glide, up, side) - at;
                float spare = have - to.Length() - s;
                if (spare >= -2f) return (Steer(Angle(to), psi), Math.Clamp(PlanBrakes + spare / 40f, 0f, 1f));
            }
            return Final(pos, psi, target, h, mean, up, side, p);
        }

        /// <summary>He lands facing the wind; in still air east, always the same way.</summary>
        private static Vector2 Upwind(Vector2 mean) => mean.LengthSquared() > 0.25f ? -Vector2.Normalize(mean) : Vector2.UnitX;

        /// <summary>The side of the landing point his pattern is flown on: he comes in on the base leg FROM there. ⭐ CE-13157 — a team's later men take their lanes on this side, so that being behind and being beside add up.</summary>
        public static Vector2 PatternSide(Vector2 mean) { var up = Upwind(mean); return new Vector2(-up.Y, up.X); }

        /// <summary>Straight at the point, the brakes trimmed so that the glide ends on it.</summary>
        private static (float, float) Final(Vector2 pos, float psi, Vector2 target, float h, Vector2 mean, Vector2 up, Vector2 side, ParachuteDto p)
        {
            Vector2 Left(float b) => target - pos - mean * (h / Sink(p, b));           // what is left to fly, in this air
            float lo = 0f, hi = 1f;
            for (int i = 0; i < 10; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (Vector2.Dot(Left(mid), up) < 0f || Left(mid).Length() < Speed(p, mid) * h / Sink(p, mid)) lo = mid; else hi = mid;
            }
            float brakes = 0.5f * (lo + hi);
            var to = Left(brakes);
            // close in he keeps facing the wind and only leans toward the line: a turn here would swing him under it
            float along = Vector2.Dot(to, up), across = Vector2.Dot(to, side);
            var head = h * p.ForwardMps / MathF.Max(p.SinkMps, 0.1f) <= StraightInM * 1.5f && MathF.Abs(across) < StraightInM
                ? up + side * Math.Clamp(across / MathF.Max(MathF.Abs(along), 15f), -0.5f, 0.5f) : to;
            return (Steer(Angle(head), psi), brakes);
        }

        /// <summary>The pattern's point <paramref name="s"/> metres of air before touchdown, seen from the touchdown.</summary>
        private static Vector2 Pattern(float s, float glide, Vector2 up, Vector2 side)
        {
            float final = FinalM * glide, turn = BaseM * glide;
            if (s <= final) return -up * s;
            if (s <= turn) return -up * final + side * (s - final);
            return -up * final + side * (turn - final) + up * (s - turn);
        }

        private static float Angle(Vector2 v) => MathF.Atan2(v.Y, v.X);
        internal static float Steer(float want, float psi) => Math.Clamp(MathF.IEEERemainder(want - psi, 2f * MathF.PI) * 1.5f, -1f, 1f);
    }
}
