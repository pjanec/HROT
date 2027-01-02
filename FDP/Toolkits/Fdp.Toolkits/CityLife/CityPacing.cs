using System;
using System.Runtime.CompilerServices;

namespace Fdp.Toolkit.CityLife
{
    /// <summary>⭐ <c>CE-13446</c> — a weight per hour of the day (0–23), PL-5's shape. Authored; <see cref="Flat"/> = every hour 1.</summary>
    [InlineArray(Hours)]
    public struct HourlyCurve
    {
        public const int Hours = 24;
        private float _w;

        /// <summary>Every hour weighs 1 (the default: no rush hour).</summary>
        public static HourlyCurve Flat()
        {
            var c = new HourlyCurve();
            for (int h = 0; h < Hours; h++) c[h] = 1f;
            return c;
        }

        /// <summary>The weight of <paramref name="hour"/> (wrapped into 0–23; a negative weight counts as 0).</summary>
        public readonly float At(int hour) => MathF.Max(0f, this[((hour % Hours) + Hours) % Hours]);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-13446</c> (📄 docs/designs/city-life/DESIGN_City_Director.md §9 — "one shared pure core, CityPacing"; DESIGN_City_Pattern_Of_Life.md §8.5) — THE pacing of every city planner (the
    /// household trips now, the City Director later): a draw that depends ONLY on (seed, count of picks, hour) — the same at any thread count, in any call order and on replay (CD-5) — an hourly curve
    /// that scales a rate, cooldowns and caps. Pure: no state, no allocation; the planner keeps its seed and picks on its own blackboard.
    /// </summary>
    public static class CityPacing
    {
        /// <summary>The draw for pick number <paramref name="picks"/> of <paramref name="seed"/> in <paramref name="hour"/> — a well-mixed 32-bit number.</summary>
        public static uint Draw(uint seed, uint picks, int hour)
        {
            uint h = seed * 0x9E3779B1u ^ (picks + 1u) * 0x85EBCA77u ^ (uint)(hour + 1) * 0xC2B2AE3Du;
            h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; h *= 0x297A2D39u;
            return h ^ h >> 15;
        }

        /// <summary>The same draw as a number in [0, 1).</summary>
        public static float Unit(uint seed, uint picks, int hour) => (Draw(seed, picks, hour) >> 8) * (1f / 16777216f);

        /// <summary>A pick by weight among <paramref name="weights"/> (a non-positive weight is never picked); −1 when none can be.</summary>
        public static int Pick(uint seed, uint picks, int hour, ReadOnlySpan<float> weights)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++) if (weights[i] > 0f) total += weights[i];
            if (total <= 0f) return -1;
            float at = Unit(seed, picks, hour) * total;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0f) continue;
                if (at < weights[i]) return i;
                at -= weights[i];
            }
            for (int i = weights.Length - 1; i >= 0; i--) if (weights[i] > 0f) return i;   // rounding at the very top
            return -1;
        }

        /// <summary>The rate per hour in <paramref name="hour"/>: <paramref name="perHour"/> scaled by the curve's weight there.</summary>
        public static float RateAt(float perHour, in HourlyCurve curve, int hour) => MathF.Max(0f, perHour) * curve.At(hour);

        /// <summary>When the next pick after one at <paramref name="now"/> is due (sim seconds): the mean interval of the hour's rate, jittered by the draw (0.5–1.5 of it); never when the rate is 0.</summary>
        public static double NextDue(double now, float perHour, in HourlyCurve curve, int hour, uint seed, uint picks)
        {
            float rate = RateAt(perHour, curve, hour);
            if (rate <= 0f) return now + 3600.0;   // asked again within the hour: the curve may rise
            return now + 3600.0 / rate * (0.5 + Unit(seed, picks, hour));
        }

        /// <summary>Has a kind last picked at <paramref name="lastAt"/> served its <paramref name="cooldownSeconds"/> (never picked: lastAt &lt; 0)?</summary>
        public static bool Cooled(double now, double lastAt, double cooldownSeconds) => lastAt < 0.0 || now - lastAt >= cooldownSeconds;

        /// <summary>May one more start while <paramref name="count"/> run (a cap of 0 or less refuses all)?</summary>
        public static bool UnderCap(int count, int cap) => count < cap;

        /// <summary>The minute of the day (0–1439) at <paramref name="simSeconds"/> into a scenario that starts at <paramref name="startUtcTicks"/>, shown at <paramref name="utcOffsetMinutes"/>.</summary>
        public static int MinuteOfDay(long startUtcTicks, int utcOffsetMinutes, double simSeconds)
        {
            long ticks = startUtcTicks + (long)(simSeconds * TimeSpan.TicksPerSecond) + utcOffsetMinutes * TimeSpan.TicksPerMinute;
            long day = ticks % TimeSpan.TicksPerDay;
            if (day < 0) day += TimeSpan.TicksPerDay;
            return (int)(day / TimeSpan.TicksPerMinute);
        }

        /// <summary>The hour of the day (0–23) at <paramref name="simSeconds"/> into a scenario that starts at <paramref name="startUtcTicks"/>, shown at <paramref name="utcOffsetMinutes"/>.</summary>
        public static int HourOf(long startUtcTicks, int utcOffsetMinutes, double simSeconds)
        {
            long ticks = startUtcTicks + (long)(simSeconds * TimeSpan.TicksPerSecond) + utcOffsetMinutes * TimeSpan.TicksPerMinute;
            long day = ticks % TimeSpan.TicksPerDay;
            if (day < 0) day += TimeSpan.TicksPerDay;
            return (int)(day / TimeSpan.TicksPerHour);
        }
    }
}
