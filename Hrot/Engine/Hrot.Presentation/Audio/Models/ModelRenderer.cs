using System;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A) — renders a MODEL into a clip: the C# port of <c>scripts/audio/render_model.py</c>'s <c>single</c> path
    /// (param_single.to_v2 → texture.apply → v2.render → drive). Pure and deterministic per seed; the noise is random, so a clip matches the Python reference in its
    /// SHAPE (band levels over time), not sample for sample (PM-8). ⛔ Never on the frame — the library calls it on its worker.
    /// </summary>
    public static class ModelRenderer
    {
        public const int SampleRate = ModelDsp.SampleRate;

        /// <summary>A small deterministic normal generator (splitmix64 + Box-Muller).</summary>
        private struct Rng
        {
            private ulong _s;
            private double _spare; private bool _has;
            public Rng(ulong seed) { _s = seed * 0x9E3779B97F4A7C15UL + 0x1234567UL; _has = false; _spare = 0; }
            private double Uniform()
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
            return ModelDsp.Drive(y, SampleRate, m.CrestDb);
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

        /// <summary>16-bit PCM of a rendered clip.</summary>
        public static short[] Pcm16(double[] y)
        {
            var s = new short[y.Length];
            for (int i = 0; i < s.Length; i++) s[i] = (short)Math.Clamp((int)Math.Round(y[i] * 32767.0), short.MinValue, short.MaxValue);
            return s;
        }
    }
}
