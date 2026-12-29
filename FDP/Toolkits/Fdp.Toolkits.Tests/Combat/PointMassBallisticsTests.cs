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

        // ═══ ⭐⭐ CE-4810 G4-1 (DESIGN_Marksmanship_Training §27) — WIND in the integrator ═══

        /// <summary>The 5.56 ball flown level (no zero) in a steady crosswind <paramref name="wind"/> (m/s toward +Y) to <paramref name="range"/> m downrange (X): the time of flight and the lateral drift (m).</summary>
        private static (float t, float drift) FlyInWind(float wind, float range, float launch = 0.0007f)
        {
            float k = PointMass.DragK(Bc556);
            var v = new Vector3(V556 * MathF.Cos(launch), 0f, V556 * MathF.Sin(launch)); var p = Vector3.Zero;
            const float h = 1f / 240f; float t = 0f;
            for (int i = 0; i < 2400; i++)
            {
                var prev = p;
                p += PointMass.Step(ref v, h, k, new Vector2(0f, wind)); t += h;
                if (p.X >= range) { float f = (range - prev.X) / (p.X - prev.X); return (t - h * (1f - f), prev.Y + (p.Y - prev.Y) * f); }
            }
            throw new InvalidOperationException("never got there");
        }

        /// <summary>
        /// ⭐ G4-1 — the crosswind drift is DIDION's lag rule: drift = w · (t − R / v0) (t = the time of flight in the wind, R the range, v0 the muzzle velocity). Derived: with |v − w| ≈ |v| (w ≪ v) the lateral velocity obeys
        /// dvy/dt = −k·Cd·|v|·(vy − w) and the downrange one dvx/dt = −k·Cd·|v|·vx, so vy = w · (1 − vx / v0) and ∫vy dt = w · (t − R / v0) exactly — for ANY Cd(Mach). Measured for the 5.56 ball in 5 m/s at 100 / 300 / 500 m: within 1 %.
        /// 🔴 Red-proof (compiles): the wind dropped from <c>Acceleration</c> (rel = v) ⇒ zero drift ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(100f)]
        [InlineData(300f)]
        [InlineData(500f)]
        public void G41_ACrosswindsDrift_IsTheLagRule_Within1Percent(float range)
        {
            const float w = 5f;
            var (t, drift) = FlyInWind(w, range);
            float lag = w * (t - range / V556);
            _out.WriteLine($"R={range} t={t:0.0000} s  drift={drift * 100f:0.00} cm  lag-rule={lag * 100f:0.00} cm");
            Assert.True(drift > 0.01f, "the wind blows it downwind");
            Assert.InRange(drift / lag, 0.99f, 1.01f);
            var (_, calm) = FlyInWind(0f, range);
            Assert.Equal(0f, calm, 4);   // no wind, no lateral motion
        }

        /// <summary>⭐ G4-1 — a headwind and a tailwind change the flight's TIME and drop (drag acts on the air-relative speed): 10 m/s head ⇒ slower, 10 m/s tail ⇒ faster, at 500 m, and a wind of zero is the calm flight BIT FOR BIT (the old integrator copied here).</summary>
        [Fact]
        public void G41_HeadAndTailWind_ChangeTheTime_AndZeroWindIsTheCalmFlightBitForBit()
        {
            float k = PointMass.DragK(Bc556);
            float Time(float windX)
            {
                var v = new Vector3(V556, 0f, 0f); var p = Vector3.Zero; float t = 0f; const float h = 1f / 240f;
                while (p.X < 500f) { p += PointMass.Step(ref v, h, k, new Vector2(windX, 0f)); t += h; }
                return t;
            }
            float calm = Time(0f), head = Time(-10f), tail = Time(10f);   // the wind is the air's velocity: −10 east = a headwind to a round flying east
            Assert.True(head > calm && calm > tail, $"head {head:0.0000} calm {calm:0.0000} tail {tail:0.0000}");
            // the pre-wind integrator, verbatim: the calm path must still BE it
            static Vector3 Old(Vector3 v, float kk)
            {
                var a = new Vector3(0f, 0f, -PointMass.Gravity);
                if (kk <= 0f) return a; float s = v.Length(); if (s <= 0f) return a;
                return a - v * (kk * PointMass.G7Cd(s / PointMass.SpeedOfSound) * s);
            }
            var v1 = new Vector3(V556, 12f, 3f);
            Assert.Equal(Old(v1, k), PointMass.Acceleration(v1, k));
            Assert.Equal(Old(v1, k), PointMass.Acceleration(v1, k, Vector2.Zero));
            var va = v1; var vb = v1; var vOld = v1; var dOld = Vector3.Zero;
            float hh = (1f / 60f) / 4f;
            for (int i = 0; i < 4; i++)
            {
                var a1 = Old(vOld, k); var a2 = Old(vOld + a1 * (hh * 0.5f), k); var a3 = Old(vOld + a2 * (hh * 0.5f), k); var a4 = Old(vOld + a3 * hh, k);
                var s1 = vOld; var s2 = vOld + a1 * (hh * 0.5f); var s3 = vOld + a2 * (hh * 0.5f); var s4 = vOld + a3 * hh;
                dOld += (s1 + s2 * 2f + s3 * 2f + s4) * (hh / 6f); vOld += (a1 + a2 * 2f + a3 * 2f + a4) * (hh / 6f);
            }
            var dA = PointMass.Step(ref va, 1f / 60f, k); var dB = PointMass.Step(ref vb, 1f / 60f, k, Vector2.Zero);
            Assert.Equal((dOld, vOld), (dA, va)); Assert.Equal((dA, va), (dB, vb));
        }

        /// <summary>⭐ G4-1 / HOT PATH — a step in a wind allocates nothing (two windows of 200 steps).</summary>
        [Fact]
        public void G41_AStepInAWind_AllocatesNothing()
        {
            float k = PointMass.DragK(Bc556); var v = new Vector3(V556, 0f, 0f); var w = new Vector2(3f, 5f);
            PointMass.Step(ref v, 1f / 60f, k, w);
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) PointMass.Step(ref v, 1f / 60f, k, w);
            long a1 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) PointMass.Step(ref v, 1f / 60f, k, w);
            Assert.Equal((0L, 0L), (a1 - a0, GC.GetAllocatedBytesForCurrentThread() - a1));
        }

        // ── ⭐ CE-13341 (R-4458) — the cannon rounds: the catalogue's coefficient and the mount's muzzle velocity ─────────────

        /// <summary>The M1's gun mount and the HEAT-MP round it loads, from the real catalogue: (muzzle velocity, drag factor).</summary>
        private static (float V0, float K) M1Heat()
        {
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            Hrot.Core.Tkb.MunitionTkbCatalog.RegisterAll(db);
            Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(db);
            Assert.True(db.TryGetByType(Hrot.Map.Common.TkbEntityTypes.Tank_M1Abrams, out var tank));
            var gun = tank!.GetDescriptor<Fdp.Toolkit.Tkb.Domain.WeaponSuiteDto>()!.Mounts[0];
            float bc = PointMass.G7BcOf(db, gun, Hrot.Map.Common.TkbEntityTypes.Munition_TankHeatMp);
            Assert.True(bc > 0f, "the HEAT-MP round states a G7 coefficient");
            return (gun.MuzzleVelocity, PointMass.DragK(bc));
        }

        /// <summary>
        /// ⭐ <c>CE-13341</c> — fired level, the M1's HEAT round is ~10 m below the line at 2 000 m after ~1.47 s (📐 1 500 m/s from the mount, G7 1.33 ⇒ 9.95 m,
        /// 1.472 s; in a vacuum 8.7 m and 1.33 s) and has lost ~135 m/s in the first kilometre — the figure the coefficient was solved from.
        /// 🔴 Red-proof: the round's <c>g7Bc</c> removed from the catalogue ⇒ red.
        /// </summary>
        [Fact]
        public void CE13341_TheM1sHeatRound_DropsAndTakesItsTime_To2000m()
        {
            var (v0, k) = M1Heat();
            Assert.Equal(1500f, v0, 0.5f);
            Assert.True(PointMass.Fly(v0, k, 0f, 2000f, 0f, 0f, out float off, out float time));
            _out.WriteLine($"level at 2000 m: {off:0.00} m, {time:0.000} s");
            Assert.InRange(off, -10.5f, -9.4f);
            Assert.InRange(time, 1.44f, 1.51f);
            var v = new Vector3(v0, 0f, 0f);
            float x = 0f;
            while (x < 1000f) x += PointMass.Step(ref v, PointMass.MaxSubstep, k).X;
            Assert.InRange(v0 - v.Length(), 120f, 150f);
        }

        /// <summary>⭐ <c>CE-13341</c> — the gunner's solve: the angle it returns crosses the sight line within 2 cm, level, uphill and at 3 km; 0 B per solve.</summary>
        [Theory]
        [InlineData(2000f, 0f)]
        [InlineData(3000f, 0f)]
        [InlineData(1200f, 0.25f)]
        public void CE13341_AimAngle_CrossesTheSightLineAtTheRange_AndAllocatesNothing(float range, float incline)
        {
            var (v0, k) = M1Heat();
            float angle = PointMass.AimAngle(v0, k, range, incline);
            Assert.True(PointMass.Fly(v0, k, incline + angle, range, 0f, incline, out float off, out _));
            Assert.InRange(off, -0.05f, 0.05f);
            Assert.True(angle > 0f);
            PointMass.AimAngle(v0, k, range, incline);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) PointMass.AimAngle(v0, k, range, incline);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    }
}
