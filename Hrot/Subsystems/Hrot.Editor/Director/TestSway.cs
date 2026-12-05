using System;

namespace Hrot.Editor.Director
{
    /// <summary>
    /// ⭐ B-1 (CE-4801; docs/designs/training/DESIGN_Marksmanship_Training.md §14, B1-2) — the TEST AIM's sway: a bounded, seeded oscillation of the look, a pure
    /// function of the scenario's relative SIM time (the clock every <c>at</c> uses), so a run is repeatable at every thread count.
    /// <c>yaw = A·sin(2π·hz·t + φ1)</c>, <c>pitch = A·sin(2π·hz·1.37·t + φ2)</c>; A in milliradians (1 mrad = 1 mm per metre of range), φ from the seed.
    /// No <see cref="Random"/>, no allocation.
    /// </summary>
    public static class TestSway
    {
        /// <summary>The pitch's frequency over the yaw's — a ratio that is not a whole number, so the path does not close on one line.</summary>
        public const double PitchRatio = 1.37;

        /// <summary>The sway's (yaw, pitch) in RADIANS at <paramref name="rel"/>; (0, 0) when the amplitude is 0.</summary>
        public static (float Yaw, float Pitch) Angles(double rel, float amplitudeMil, float hz, int seed)
        {
            if (!(amplitudeMil > 0f)) return (0f, 0f);
            double a = amplitudeMil * 0.001d, w = 2d * Math.PI * hz * rel;
            return ((float)(a * Math.Sin(w + Phase(seed, 0))), (float)(a * Math.Sin(w * PitchRatio + Phase(seed, 1))));
        }

        /// <summary>A phase in [0, 2π) from the seed — an integer hash (no Random).</summary>
        private static double Phase(int seed, int axis)
        {
            uint x = unchecked((uint)seed * 0x9E3779B9u + (uint)axis * 0x85EBCA6Bu + 0x6A09E667u);
            x ^= x >> 16; x *= 0x7FEB352Du; x ^= x >> 15; x *= 0x846CA68Bu; x ^= x >> 16;
            return x / 4294967296d * (2d * Math.PI);
        }
    }
}
