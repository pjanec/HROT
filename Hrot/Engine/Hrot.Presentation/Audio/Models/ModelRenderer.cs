using System;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A) — renders a MODEL into a clip: the C# port of <c>scripts/audio/render_model.py</c>'s <c>single</c> path
    /// (param_single.to_v2 → texture.apply → v2.render → drive). Pure and deterministic per seed; the noise is random, so a clip matches the Python reference in its
    /// SHAPE (band levels over time), not sample for sample (PM-8). ⛔ Never on the frame — the library calls it on its worker.
    /// </summary>
    public static partial class ModelRenderer
    {
        public const int SampleRate = ModelDsp.SampleRate;

        /// <summary>⭐ R-1065 — the sidecar key's part for rendered model clips: bump it on ANY change to the DSP (this renderer, <see cref="ModelDsp"/>) so every written model WAV is rendered again.</summary>
        public const int RendererVersion = 1;

        /// <summary>A small deterministic normal generator (splitmix64 + Box-Muller).</summary>
        private struct Rng
        {
            private ulong _s;
            private double _spare; private bool _has;
            public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; _has = false; _spare = 0; }
            public double Uniform()
            {
                _s += 0x9E3779B97F4A7C15UL;
                ulong z = _s; z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL; z ^= z >> 31;
                return ((z >> 11) + 0.5) / 9007199254740992.0;
            }
            public double Normal()
            {
                if (_has) { _has = false; return _spare; }
                double u = Uniform(), v = Uniform(), r = Math.Sqrt(-2.0 * Math.Log(u));
                _spare = r * Math.Sin(2 * Math.PI * v); _has = true;
                return r * Math.Cos(2 * Math.PI * v);
            }
        }

        /// <summary>One variant of a <c>single</c> model, as float samples (peak 0.89) at 48 kHz.</summary>
        public static double[] Single(SoundModelDto m, int seed)
        {
            if (m.Unsupported is { } why) throw new NotSupportedException(why);
            int bands = m.F.Length, att = m.PreMs + m.AttMs, nEnv = m.NEnv, step = m.StepMs;
            // the level tables (param_single.to_v2): knots + echo bumps, in dB, on the model's own time grid
            var tt = new double[att + nEnv];
            for (int i = 0; i < att; i++) tt[i] = i + 0.5;
            for (int j = 0; j < nEnv; j++) tt[att + j] = att + (double)j * step;
            var level = new double[bands][];
            for (int b = 0; b < bands; b++) level[b] = Levels(m.Bands[b], m.KnotsMs, tt);
            if (m.Texture is { } tex) ApplyTexture(level, att, nEnv, tex, seed);

            // v2.render: noise per band × the level curve × a random flicker, summed
            int n = (int)((att + (double)nEnv * step) / 1000.0 * SampleRate);
            var rng = new Rng((ulong)seed);
            var outp = new double[n];
            var z = new double[n + 4096];
            var g = new double[n];
            for (int b = 0; b < bands; b++)
            {
                // the level at every sample (linear in dB between the table's points; the ends hold)
                var lv = level[b]; int seg = 0;
                for (int i = 0; i < n; i++)
                {
                    double t = (double)i / SampleRate * 1000.0;
                    while (seg < tt.Length - 2 && t > tt[seg + 1]) seg++;
                    double v = t <= tt[0] ? lv[0] : t >= tt[^1] ? lv[^1] : lv[seg] + (lv[seg + 1] - lv[seg]) * (t - tt[seg]) / (tt[seg + 1] - tt[seg]);
                    g[i] = v;
                }
                double jit = rng.Normal() * 0.7;
                for (int i = 0; i < n; i++) g[i] += jit;
                if (m.Rough[b] > 0.2)
                {
                    int kn = n / 48 + 2;
                    var k = new double[kn];
                    for (int i = 0; i < kn; i++) k[i] = rng.Normal();
                    var sm = new double[kn];
                    for (int i = 0; i < kn; i++) sm[i] = ((i > 0 ? k[i - 1] : 0) + k[i] + (i + 1 < kn ? k[i + 1] : 0)) / 3.0;
                    double mean = 0; foreach (var v in sm) mean += v; mean /= kn;
                    double var_ = 0; foreach (var v in sm) var_ += (v - mean) * (v - mean);
                    double sd = Math.Sqrt(var_ / kn) + 1e-9;
                    for (int i = 0; i < kn; i++) sm[i] /= sd;
                    double r = m.Rough[b];
                    for (int i = 0; i < n; i++)
                    {
                        double pos = i / 48.0; int i0 = (int)pos; double fr = pos - i0;
                        g[i] += (sm[i0] + (sm[Math.Min(i0 + 1, kn - 1)] - sm[i0]) * fr) * r;
                    }
                }
                double f = m.F[b];
                var sos = ModelDsp.ButterBandpass(3, f * Math.Pow(2, -1.0 / 6), Math.Min(f * Math.Pow(2, 1.0 / 6), SampleRate / 2 * 0.95), SampleRate);
                for (int i = 0; i < z.Length; i++) z[i] = rng.Normal();
                ModelDsp.Filter(sos, z);
                double ss = 0;
                for (int i = 0; i < n; i++) ss += z[4096 + i] * z[4096 + i];
                double norm = 1.0 / Math.Sqrt(ss / n);
                const double Ln10Over20 = 0.11512925464970229;
                for (int i = 0; i < n; i++) outp[i] += z[4096 + i] * norm * Math.Exp(g[i] * Ln10Over20);
            }
            // trim the silent end, normalise, then the drive
            double max = 0; foreach (var v in outp) max = Math.Max(max, Math.Abs(v));
            int last = n - 1;
            while (last > 0 && Math.Abs(outp[last]) <= max * 1e-3) last--;
            var y = new double[last + 1];
            Array.Copy(outp, y, y.Length);
            if (m.Rings is { Length: > 0 } rings)
            {
                // the modal part (glass, metal): decaying sines over the band noise at the measured balance, then the drive sets the whole (render_model.py: y / 0.89 * noise_peak + rings.render)
                double pk = 0; foreach (var v in y) pk = Math.Max(pk, Math.Abs(v));
                double k = m.NoisePeak / (pk + 1e-12);
                for (int i = 0; i < y.Length; i++) y[i] *= k;
                AddRings(y, rings, seed);
            }
            return ModelDsp.Drive(y, SampleRate, m.CrestDb);
        }

        /// <summary>rings.render: per ring a decaying sine (a fresh phase and a ±1 % detune per variant), 0.5 ms attack.</summary>
        private static void AddRings(double[] y, ModelRingDto[] rings, int seed)
        {
            var rng = new Rng((ulong)(seed + 977));
            foreach (var g in rings)
            {
                double f = g.F * (1 + (rng.Uniform() * 2 - 1) * 0.01), t0 = Math.Max(0, g.T0Ms / 1000), tau = g.TauMs / 1000, phase = rng.Uniform() * 2 * Math.PI;
                int first = (int)Math.Ceiling(t0 * SampleRate);
                for (int i = Math.Max(0, first); i < y.Length; i++)
                {
                    double tt = (double)i / SampleRate - t0;
                    if (tt > tau * 25) break;   // below −200 dB
                    y[i] += g.Amp * Math.Exp(-tt / tau) * Math.Min(1.0, tt / 0.0005) * Math.Sin(2 * Math.PI * f * tt + phase);
                }
            }
        }

        /// <summary>param_single.env_of: the knot curve (interpolated in dB) plus the echo bumps (time, level, half-width), as dB per table time.</summary>
        private static double[] Levels(double[] p, double[] knots, double[] t)
        {
            int kn = knots.Length;
            var r = new double[t.Length];
            for (int i = 0; i < t.Length; i++)
            {
                double x = t[i], b;
                if (x <= knots[0]) b = p[0];
                else if (x >= knots[kn - 1]) b = p[kn - 1];
                else
                {
                    int s = 0; while (s < kn - 2 && x > knots[s + 1]) s++;
                    b = p[s] + (p[s + 1] - p[s]) * (x - knots[s]) / (knots[s + 1] - knots[s]);
                }
                double pw = Math.Pow(10, b / 10);
                for (int j = kn; j + 2 < p.Length; j += 3)
                {
                    double tb = p[j], lb = p[j + 1], wb = Math.Max(p[j + 2], 3);
                    double d = (x - tb) / wb;
                    pw += Math.Pow(10, (lb - d * d * 6) / 10);
                }
                r[i] = 10 * Math.Log10(pw);
            }
            return r;
        }

        /// <summary>texture.apply: the slow swings added to the 10 ms part of every band's curve (a common one by each band's loading, an independent one per band).</summary>
        private static void ApplyTexture(double[][] level, int att, int nEnv, ModelTextureDto t, int seed)
        {
            var rng = new Rng((ulong)(seed + 313));
            double[] Lp(double tau, int len)
            {
                double a = Math.Exp(-10.0 / Math.Max(tau, 10)), acc = 0;
                var y = new double[len];
                for (int i = 0; i < len; i++) { acc = a * acc + rng.Normal(); y[i] = acc; }
                double mean = 0; foreach (var v in y) mean += v; mean /= len;
                double var_ = 0; foreach (var v in y) var_ += (v - mean) * (v - mean);
                double sd = Math.Sqrt(var_ / len); if (sd < 1e-12) sd = 1;
                for (int i = 0; i < len; i++) y[i] /= sd;
                return y;
            }
            var c = Lp(t.TauMs, nEnv);
            for (int b = 0; b < level.Length; b++)
            {
                var ind = Lp(t.IndTauMs, nEnv);
                double load = b < t.LoadDb.Length ? t.LoadDb[b] : 0, id = b < t.IndDb.Length ? t.IndDb[b] : 0;
                for (int j = 0; j < nEnv; j++) level[b][att + j] += load * c[j] + id * ind[j];
            }
        }

        // ── automatic fire (PM-B) ────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>The round variants of an automatic weapon (PM-5); one more clip, the TAIL, follows them.</summary>
        public const int AutoRounds = 6;

        /// <summary>param.round_env: one round's level (dB) at <paramref name="t"/> ms — a rise to a peak, a fast then a slow decay, one bump (the second click).</summary>
        private static double RoundEnv(double[] p, double t)
        {
            double pre = p[0], tp = p[1], lp = p[2], s1 = p[3], tk = p[4], s2 = p[5], tb = p[6], lb = p[7], wb = p[8];
            double up = lp - 60 * Math.Clamp((tp - t) / Math.Max(tp - pre + 1e-3, 0.3), 0, 1);
            double dn = t < tk ? lp - s1 * (t - tp) : lp - s1 * (tk - tp) - s2 * (t - tk);
            double b = (t - tb) / Math.Max(wb, 0.5);
            return 10 * Math.Log10(Math.Pow(10, (t < tp ? up : dn) / 10) + Math.Pow(10, (lb - b * b * 6) / 10));
        }

        /// <summary>param.tail_env: the decay after the last round, <paramref name="t"/> ms after the round window ends, plus one bump (the echo).</summary>
        private static double TailEnv(double[] q, double t)
        {
            double l0 = q[0], s = q[1], tb = q[2], lb = q[3], wb = q[4];
            double b = (t - tb) / Math.Max(wb, 5);
            return 10 * Math.Log10(Math.Pow(10, (l0 - s * t) / 10) + Math.Pow(10, (lb - b * b * 6) / 10));
        }

        private static double Interp(double t, double[] xs, double[] ys)
        {
            if (t <= xs[0]) return ys[0];
            if (t >= xs[^1]) return ys[^1];
            int lo = 0, hi = xs.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (xs[mid] <= t) lo = mid; else hi = mid; }
            return ys[lo] + (ys[hi] - ys[lo]) * (t - xs[lo]) / (xs[hi] - xs[lo]);
        }

        /// <summary>The unscaled render of one round (<paramref name="tail"/> false: W + 40 ms, its decay running on under the next round) or of the TAIL (the table from 2·W ms — where the layer starts it, twice the spacing after the last shot — to its end).</summary>
        private static double[] AutoRaw(SoundModelDto m, int seed, bool tail)
        {
            int w = m.W, bands = m.F.Length, step = m.TailStepMs;
            double startMs = tail ? 2.0 * w : 0.0, endMs = tail ? w + (double)m.NTail * step : w + 40.0;
            int n = Math.Max(1, (int)((endMs - startMs) / 1000.0 * SampleRate));
            var rng = new Rng((ulong)seed * 7919UL + (tail ? 104729UL : 0UL));
            var outp = new double[n]; var z = new double[n + 4096]; var g = new double[n];
            var rx = new double[w]; for (int k = 0; k < w; k++) rx[k] = k + 0.5;
            var tx = new double[w + m.NTail]; var ry = new double[w]; var ty = new double[w + m.NTail];
            for (int b = 0; b < bands; b++)
            {
                for (int k = 0; k < w; k++) { ry[k] = RoundEnv(m.Round[b], k + 0.5); tx[k] = k + 0.5; ty[k] = ry[k]; }
                if (tail) for (int i = 0; i < m.NTail; i++) { tx[w + i] = w + (double)i * step + 0.5; ty[w + i] = TailEnv(m.Tail[b], i * 10.0 + 5); }
                for (int i = 0; i < n; i++)
                {
                    double t = startMs + (double)i / SampleRate * 1000.0;
                    g[i] = tail ? Interp(t, tx, ty) : t < w ? Interp(t, rx, ry) : ry[w - 1] - (t - w) * 0.5;
                }
                double jit = rng.Normal() * 0.7;
                for (int i = 0; i < n; i++) g[i] += jit;
                double r = Math.Min(m.Rough[b], 4.0);
                if (r > 0.2)
                {
                    int kn = n / 48 + 2; var k0 = new double[kn]; var sm = new double[kn];
                    for (int i = 0; i < kn; i++) k0[i] = rng.Normal();
                    for (int i = 0; i < kn; i++) sm[i] = ((i > 0 ? k0[i - 1] : 0) + k0[i] + (i + 1 < kn ? k0[i + 1] : 0)) / 3.0;
                    double mean = 0; foreach (var v in sm) mean += v; mean /= kn;
                    double var_ = 0; foreach (var v in sm) var_ += (v - mean) * (v - mean);
                    double sd = Math.Sqrt(var_ / kn) + 1e-9;
                    for (int i = 0; i < n; i++)
                    {
                        double pos = i / 48.0; int i0 = (int)pos; double fr = pos - i0;
                        g[i] += ((sm[i0] + (sm[Math.Min(i0 + 1, kn - 1)] - sm[i0]) * fr) / sd) * r;
                    }
                }
                double f = m.F[b];
                var sos = ModelDsp.ButterBandpass(3, f * Math.Pow(2, -1.0 / 6), Math.Min(f * Math.Pow(2, 1.0 / 6), SampleRate / 2 * 0.95), SampleRate);
                for (int i = 0; i < z.Length; i++) z[i] = rng.Normal();
                ModelDsp.Filter(sos, z);
                double ss = 0; for (int i = 0; i < n; i++) ss += z[4096 + i] * z[4096 + i];
                double norm = 1.0 / Math.Sqrt(ss / n);
                for (int i = 0; i < n; i++) outp[i] += z[4096 + i] * norm * Math.Exp(g[i] * 0.11512925464970229);
            }
            return outp;
        }

        /// <summary>One variant of an automatic weapon's ROUND (seed 1…6), peak ≈ 0.8 — every variant and the tail share one scale, so their levels stay in the model's proportion.</summary>
        public static double[] AutoRound(SoundModelDto m, int seed) => Scaled(m, AutoRaw(m, seed, false), false);

        /// <summary>The TAIL clip (the decay and echo after the last round), on the same scale as the rounds.</summary>
        public static double[] AutoTail(SoundModelDto m, int seed) => Scaled(m, AutoRaw(m, seed, true), true);

        private static double[] Scaled(SoundModelDto m, double[] raw, bool trim)
        {
            double ref_ = 0; foreach (var v in AutoRaw(m, 1, false)) ref_ = Math.Max(ref_, Math.Abs(v));
            double k = 0.8 / Math.Max(ref_, 1e-9);
            int last = raw.Length - 1;
            if (trim) { while (last > 0 && Math.Abs(raw[last]) * k <= 0.8e-3) last--; }
            var y = new double[last + 1];
            for (int i = 0; i < y.Length; i++) y[i] = raw[i] * k;
            return y;
        }

        /// <summary>16-bit PCM of a rendered clip.</summary>
        public static short[] Pcm16(double[] y)
        {
            var s = new short[y.Length];
            for (int i = 0; i < s.Length; i++) s[i] = (short)Math.Clamp((int)Math.Round(y[i] * 32767.0), short.MinValue, short.MaxValue);
            return s;
        }
    }
}
