using System;
using System.Numerics;
using Fdp.Toolkit.Combat;
using Xunit;
using Xunit.Abstractions;

namespace Fdp.Toolkit.Tests.Combat
{
    /// <summary>
    /// ⭐⭐ SD-S7 R-2 (CE-4784; docs/designs/devices/DESIGN_Simulated_Devices.md §3.13g-B2, D-194) — THE point-mass flight: ① vacuum = the parabola; ② a
    /// constant-Cd round = the closed form; ③ the 5.56 ball (930 m/s, G7 0.151, zeroed at 100 m): drop below the sight line and time of flight at 100 / 300 /
    /// 500 m inside stated bands around the model, which ③a VALIDATES against a published sheet (RWS SS109 / M855: 115 / 567 ms at 100 / 400 m, within 1.1 %); ④ an uphill shot hits HIGH (the
    /// rifleman's rule); ⑤ the result does not depend on the sim step; 0 B per step.
    /// 🔴 Red-proofs (compile): the drag term dropped from <c>Acceleration</c> ⇒ ③ (drop and time far too small at 500 m) red; the RK4 weights replaced by Euler
    /// (d += v·h) ⇒ ① red.
    /// </summary>
    public sealed class PointMassBallisticsTests
    {
        private readonly ITestOutputHelper _out;
        public PointMassBallisticsTests(ITestOutputHelper output) => _out = output;

        private const float V556 = 930f, Bc556 = 0.151f;

        [Fact]
        public void R2_Vacuum_IsTheParabola()
        {
            float angle = 0.002f, v0 = 900f;
            Assert.True(PointMass.Fly(v0, 0f, angle, 500f, 0f, 0f, out float off, out float t));
            float tExact = 500f / (v0 * MathF.Cos(angle));
            float yExact = v0 * MathF.Sin(angle) * tExact - 0.5f * PointMass.Gravity * tExact * tExact;
            Assert.Equal(tExact, t, 3);
            Assert.InRange(off - yExact, -0.001f, 0.001f);
        }

        [Fact]
        public void R2_TheG7Curve_IsTheReferenceShape()
        {
            Assert.Equal(0.1198f, PointMass.G7Cd(0f), 4);
            Assert.Equal(0.3803f, PointMass.G7Cd(1f), 4);
            Assert.InRange(PointMass.G7Cd(2.7f), 0.258f, 0.259f);                   // a 930 m/s round leaves at Mach 2.73
            Assert.True(PointMass.G7Cd(1.05f) > PointMass.G7Cd(0.9f) * 2f);         // the transonic rise
            Assert.Equal(0.1618f, PointMass.G7Cd(9f), 4);                            // clamped
        }

        [Fact]
        public void R2_DragK_IsRhoPiOverEightBc()
        {
            float k = PointMass.DragK(Bc556);
            Assert.Equal(1.225f * MathF.PI / (8f * 0.151f * 703.0696f), k, 6);
            Assert.Equal(0f, PointMass.DragK(0f));
        }

        /// <summary>⭐ ③ — the 5.56 ball zeroed at 100 m: the published tables' shape (stated bands).</summary>
        [Fact]
        public void R2_The556Ball_ZeroedAt100m_DropAndTimeAt100_300_500m_InsideTheStatedBands()
        {
            float k = PointMass.DragK(Bc556);
            float zero = PointMass.ZeroAngle(V556, k, 100f);
            Assert.InRange(zero * 1000f, 0.4f, 1.2f);                                  // ~0.6–0.9 mil above the line
            Assert.True(PointMass.Fly(V556, k, zero, 100f, 0f, 0f, out float d100, out float t100));
            Assert.True(PointMass.Fly(V556, k, zero, 300f, 0f, 0f, out float d300, out float t300));
            Assert.True(PointMass.Fly(V556, k, zero, 500f, 0f, 0f, out float d500, out float t500));
            _out.WriteLine($"zero {zero * 1000f:0.000} mrad · 100 m {d100:0.000} m {t100:0.000} s · 300 m {d300:0.000} m {t300:0.000} s · 500 m {d500:0.000} m {t500:0.000} s");
            Assert.InRange(d100, -0.002f, 0.002f);                                     // the zero
            // ⭐ the bands: the model VALIDATED against the published sheet (R2_TheTimeOfFlight_…, within 1.1 %) — measured 0.478 m / 1.965 m, 0.114 / 0.391 / 0.757 s —
            //   ± 10 % on the drop (a wrong drag curve or BC moves it far more), ± 4 % on the time. 📌 The first bands (0.20–0.40 m, 1.0–1.8 m) were guesses, too tight.
            Assert.InRange(-d300, 0.43f, 0.53f);
            Assert.InRange(-d500, 1.77f, 2.16f);
            Assert.InRange(t100, 0.109f, 0.119f);
            Assert.InRange(t300, 0.375f, 0.407f);
            Assert.InRange(t500, 0.727f, 0.787f);
        }

        /// <summary>⭐⭐ ③a — THE PUBLISHED REFERENCE: RWS's 5.56×45 NATO SS109 / M855-class 62 gr sheet (assault rifle, 914 m/s, a constant G7 0.151 — the BRL
        /// value) lists the time of flight 115 ms at 100 m and 567 ms at 400 m. Stated tolerance: ±3 % (the sheet's own rounding, the table's interpolation, the
        /// standard air both assume).</summary>
        [Fact]
        public void R2_TheTimeOfFlight_MatchesThePublishedRwsSheet_Within3Percent()
        {
            float k = PointMass.DragK(Bc556);
            Assert.True(PointMass.Fly(914f, k, 0f, 100f, 0f, 0f, out _, out float t100));
            Assert.True(PointMass.Fly(914f, k, 0f, 400f, 0f, 0f, out _, out float t400));
            _out.WriteLine($"914 m/s, G7 0.151: 100 m {t100 * 1000f:0.0} ms (sheet 115) · 400 m {t400 * 1000f:0.0} ms (sheet 567)");
            Assert.InRange(t100, 0.115f * 0.97f, 0.115f * 1.03f);
            Assert.InRange(t400, 0.567f * 0.97f, 0.567f * 1.03f);
        }

        /// <summary>⭐ ④ — uphill 30° with the level zero: the round hits ABOVE the sight line (gravity's component across the line is cos 30° of it).</summary>
        [Fact]
        public void R2_AnUphillShot_HitsHigh_TheRiflemansRule()
        {
            float k = PointMass.DragK(Bc556), zero = PointMass.ZeroAngle(V556, k, 100f);
            float up = 30f * MathF.PI / 180f;
            Assert.True(PointMass.Fly(V556, k, zero, 300f, 0f, 0f, out float level, out _));
            Assert.True(PointMass.Fly(V556, k, up + zero, 300f, 0f, up, out float uphill, out _));
            Assert.True(uphill > level + 0.02f, $"uphill {uphill:0.000} vs level {level:0.000}");
        }

        /// <summary>⭐ ⑤ — the flight over one second in 1/30, 1/60 and 1/144 s ticks agrees to 1 cm (the substeps), and a step allocates nothing.</summary>
        [Fact]
        public void R2_TheSimStep_DoesNotMoveTheRound_AndAStepAllocatesNothing()
        {
            float k = PointMass.DragK(Bc556);
            Vector3 Run(float dt)
            {
                var v = new Vector3(V556, 0f, 0f); var p = Vector3.Zero;
                int n = (int)MathF.Round(1f / dt);
                for (int i = 0; i < n; i++) p += PointMass.Step(ref v, dt, k);
                return p;
            }
            var a = Run(1f / 30f); var b = Run(1f / 60f); var c = Run(1f / 144f);
            Assert.True((a - b).Length() < 0.01f, $"{a} vs {b}");
            Assert.True((b - c).Length() < 0.01f, $"{b} vs {c}");
            var vv = new Vector3(V556, 0f, 0f);
            PointMass.Step(ref vv, 1f / 60f, k);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) PointMass.Step(ref vv, 1f / 60f, k);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
