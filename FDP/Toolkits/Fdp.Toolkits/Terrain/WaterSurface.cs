using System;
using System.Numerics;
using Fdp.Toolkit.Weather;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐ <c>CE-13093</c> (NV-4, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the sea state a scenario's weather states: the significant wave
    /// height (crest to trough), the period and the direction the waves come FROM. <c>default</c> = flat water. Read from the replicated weather
    /// (<see cref="WeatherConditions"/>), so every node — the SimHost that moves a hull, the editor and the IG that draw the water — has the same one.
    /// </summary>
    public readonly struct SeaState
    {
        /// <summary>The significant wave height, m (0 = flat).</summary>
        public readonly float HeightM;
        /// <summary>The period, s (always &gt; 0 when there are waves).</summary>
        public readonly float PeriodS;
        /// <summary>The direction the waves come from, compass degrees (0 = from the north).</summary>
        public readonly float FromDeg;

        public SeaState(float heightM, float periodS, float fromDeg)
        {
            HeightM = float.IsFinite(heightM) ? MathF.Max(0f, heightM) : 0f;
            // a period that suits the height when none is stated (a fully developed sea: T ≈ 3.86 √H)
            PeriodS = periodS > 0f && float.IsFinite(periodS) ? periodS : (HeightM > 0f ? 3.86f * MathF.Sqrt(HeightM) : 0f);
            FromDeg = float.IsFinite(fromDeg) ? fromDeg : 0f;
        }

        /// <summary>Whether the water moves at all.</summary>
        public bool HasWaves => HeightM > 0f && PeriodS > 0f;

        /// <summary>The sea state <paramref name="weather"/> states (its <see cref="WeatherConditions.WaveHeightM"/>, period and direction).</summary>
        public static SeaState Of(in WeatherConditions weather) => new(weather.WaveHeightM, weather.WavePeriodS, weather.WaveFromDeg);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-13093</c> (NV-3 / NV-4 / NV-5, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — THE height of the water's surface at a point and
    /// a time: the body's still level (<see cref="TerrainWater.LevelOf(TerrainWorld, TerrainSurface)"/>) plus a wave term from the <see cref="SeaState"/>.
    /// ⭐ PURE: no state, the same answer on every node and in replay for the same (x, y, t) and sea state — so every floating thing and swimmer is
    /// placed by it on the SimHost, and the editor's and the IG's drawn water agree by construction. Allocation-free.
    /// 🔒 User, <c>2026-12-20</c>: <i>"the movement model can ask at any time what is the height of the water surface at given point, and use that height in
    /// a similar manner like ground clamping for ground vehicles"</i>.
    /// </summary>
    public static class WaterSurface
    {
        /// <summary>Waves die out over the last metres of depth (m): a wave dies on a beach.</summary>
        public const float ShoalMetres = 3f;

        /// <summary>The standard gravity (m/s²) of the deep-water dispersion.</summary>
        private const double G = 9.80665;

        // three trains: off the main direction (deg), a period factor, a share of the amplitude (sums to 1), a fixed phase
        private static readonly float[] TurnDeg = { 0f, 25f, -25f };
        private static readonly float[] PeriodFactor = { 1f, 0.75f, 1.3f };
        private static readonly float[] Share = { 0.6f, 0.25f, 0.15f };
        private static readonly double[] Phase = { 0.0, 2.1, 4.4 };

        /// <summary>
        /// The water's surface at (<paramref name="x"/>, <paramref name="y"/>) at sim time <paramref name="t"/> (s): the still level, plus the waves on the
        /// SEA and on a LAKE (a river and a pond stay flat — currents are later, NV-14); NaN on dry land.
        /// </summary>
        public static float HeightAt(TerrainWorld world, in SeaState sea, float x, float y, double t)
        {
            var p = new Vector2(x, y);
            if (TerrainWater.Of(world).At(p) is not { } body) return float.NaN;
            float level = TerrainWater.LevelOf(world, body);
            if (!sea.HasWaves || body.WaterKind is not (WaterBed.Sea or WaterBed.Lake)) return level;
            float depth = MathF.Max(0f, level - TerrainWater.BedAt(world, p));
            return level + WaveAt(sea, depth, x, y, t);
        }

        /// <summary>
        /// The wave term (m, about the still level) at a point of water <paramref name="depth"/> deep: three trains travelling AWAY from the sea state's
        /// direction (and ±25° off it), periods T, 0.75 T, 1.3 T, amplitudes 0.6 / 0.25 / 0.15 of half the wave height, deep-water wave numbers
        /// (k = ω² / g); damped to 0 over the last <see cref="ShoalMetres"/> of depth. ⭐ The crest-to-trough span never exceeds the stated height.
        /// </summary>
        public static float WaveAt(in SeaState sea, float depth, float x, float y, double t)
        {
            if (!sea.HasWaves) return 0f;
            float shoal = Math.Clamp(depth / ShoalMetres, 0f, 1f);
            if (shoal <= 0f) return 0f;
            double half = sea.HeightM * 0.5;
            double sum = 0;
            for (int i = 0; i < 3; i++)
            {
                // travelling TOWARD from + 180°; compass: 0 = north (+y), clockwise ⇒ a direction (sin θ, cos θ)
                double toward = (sea.FromDeg + 180.0 + TurnDeg[i]) * Math.PI / 180.0;
                double dx = Math.Sin(toward), dy = Math.Cos(toward);
                double omega = 2.0 * Math.PI / (sea.PeriodS * PeriodFactor[i]);
                double k = omega * omega / G;
                sum += Share[i] * half * Math.Sin(k * (dx * x + dy * y) - omega * t + Phase[i]);
            }
            return (float)(sum * shoal);
        }
    }
}
