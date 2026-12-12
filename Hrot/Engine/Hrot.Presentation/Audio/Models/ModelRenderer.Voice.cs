using System;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md PM-D — the <c>voice</c> kind: the C# port of <c>scripts/audio/voice.py</c>'s <c>render_call</c> + <c>eq_apply</c> and of render_model.py's voice path
    /// (per 10 ms frame a level, a pitch f0, a voicing and the vocal tract as 18 line spectral frequencies; glottal pulses with jitter / shimmer mixed with noise by the voicing, an all-pole filter whose
    /// coefficients are interpolated in LSF per frame, the animal's 1/3-octave EQ, 16 kHz → 48 kHz). A model holds several calls; ONE clip is ONE call (a play = one call, the calls round-robin).
    /// Same shape as the Python numbers, not the same samples (PM-8).
    /// </summary>
    public static partial class ModelRenderer
    {
        private const int VoiceFs = 16000, VoiceHop = 160, VoiceWin = 480, VoiceOrder = 18;
        private static readonly double[] EqCentres = MakeEqCentres();
        private static double[] MakeEqCentres() { var c = new double[22]; for (int i = 0; i < 22; i++) c[i] = 50.0 * Math.Pow(2, i / 3.0); return c; }

        /// <summary>How many calls (clips) a voice model has.</summary>
        public static int VoiceCalls(SoundModelDto m) => m.Calls.Length;

        /// <summary>One call of a voice model at 48 kHz, peak 0.89 (the Python reference peaks each call at 1 before the whole is set to 0.89). The seed of call <c>i</c> is <c>seed + i</c>, as render_model.py has it.</summary>
        public static double[] Voice(SoundModelDto m, int call, int seed)
        {
            if (m.Unsupported is { } why) throw new NotSupportedException(why);
            var y = VoiceCall(m.Calls[call], seed + call, m.RoughScalar);
            if (m.EqDb.Length == EqCentres.Length) y = EqApply(y, m.EqDb);
            double max = 0; foreach (var v in y) max = Math.Max(max, Math.Abs(v));
            double k = 1.0 / (max + 1e-9);
            for (int i = 0; i < y.Length; i++) y[i] *= k;
            var up = Resample3(y);
            double peak = 0; foreach (var v in up) peak = Math.Max(peak, Math.Abs(v));
            double scale = 0.89 / (peak + 1e-9);   // the resampling overshoots a little: the clip is set to 0.89 AFTER it
            for (int i = 0; i < up.Length; i++) up[i] *= scale;
            return up;
        }

        private static double[] VoiceCall(ModelVoiceFrameDto[] fr, int seed, double rough)
        {
            const double Jitter = 0.01, Shimmer = 0.08;
            int nf = fr.Length, n = nf * VoiceHop + VoiceWin;
            var rng = new Rng((ulong)seed);
            var tf = new double[nf]; for (int i = 0; i < nf; i++) tf[i] = i * VoiceHop + VoiceWin / 2.0;
            var L = new double[nf]; var V = new double[nf]; var F0 = new double[nf];
            for (int i = 0; i < nf; i++) { L[i] = fr[i].L; V[i] = fr[i].V; F0[i] = fr[i].F0; }
            var v = Interp(n, tf, V);
            int good = 0; for (int i = 0; i < nf; i++) if (F0[i] > 0) good++;
            double[] f0;
            if (good > 0)
            {
                var tg = new double[good]; var fg = new double[good]; int q = 0;
                for (int i = 0; i < nf; i++) if (F0[i] > 0) { tg[q] = tf[i]; fg[q] = F0[i]; q++; }
                f0 = Interp(n, tg, fg);
            }
            else { f0 = new double[n]; Array.Fill(f0, 200.0); }

            // glottal pulses: one per period, the period jittered; each a short derivative of a raised cosine
            var src = new double[n];
            int pos = 0;
            while (pos < n)
            {
                double T = VoiceFs / f0[pos] * (1 + Jitter * rng.Normal()); T = Math.Max(T, 4);
                if (rough > 0 && rng.Uniform() < rough) { double u = rng.Uniform(); T *= u < 1.0 / 3 ? 0.5 : u < 2.0 / 3 ? 1.5 : 2.0; }
                int p = Math.Max(4, (int)(T * 0.45));
                double a = 1 + Shimmer * rng.Normal();
                int e = Math.Min(n, pos + p);
                for (int k = 0; pos + k < e; k++) { double ph = 2 * Math.PI * k / p; src[pos + k] += a * -Math.Sin(ph) * (0.5 - 0.5 * Math.Cos(ph)); }
                pos += (int)T;
            }
            double ms = 0; foreach (var s in src) ms += s * s;
            double norm = 1.0 / (Math.Sqrt(ms / n) + 1e-9);
            var exc = new double[n];
            for (int i = 0; i < n; i++)
            {
                double vv = Math.Pow(Math.Clamp(v[i], 0, 1), 1.5);
                exc[i] = Math.Sqrt(vv) * src[i] * norm + Math.Sqrt(1 - vv) * rng.Normal();
            }

            // the all-pole filter, its coefficients interpolated in LSF per hop (direct form II transposed, the state carried across hops as scipy's zi)
            var outp = new double[n]; var z = new double[VoiceOrder]; var lsf = new double[VoiceOrder]; var a_ = new double[VoiceOrder + 1];
            for (int s = 0; s + VoiceHop <= n; s += VoiceHop)
            {
                double c = (s + VoiceHop / 2.0 - VoiceWin / 2.0) / VoiceHop;
                int j = (int)Math.Clamp(Math.Floor(c), 0, nf - 1), j2 = Math.Min(j + 1, nf - 1); double w = Math.Clamp(c - j, 0, 1);
                for (int k = 0; k < VoiceOrder; k++) lsf[k] = (1 - w) * fr[j].Lsf[k] + w * fr[j2].Lsf[k];
                LsfToA(lsf, a_);
                for (int i = s; i < s + VoiceHop; i++)
                {
                    double y = exc[i] + z[0];
                    for (int k = 0; k < VoiceOrder - 1; k++) z[k] = z[k + 1] - a_[k + 1] * y;
                    z[VoiceOrder - 1] = -a_[VoiceOrder] * y;
                    outp[i] = y;
                }
            }
            double prev = 0;
            for (int i = 0; i < n; i++) { prev = outp[i] + 0.9 * prev; outp[i] = prev; }   // undo the pre-emphasis

            // the level: each hop's measured level matched to the frame's, smoothed over three hops
            int m = n / VoiceHop;
            var d = new double[m];
            for (int h = 0; h < m; h++)
            {
                double e = 0; for (int i = 0; i < VoiceHop; i++) e += outp[h * VoiceHop + i] * outp[h * VoiceHop + i];
                double cur = 10 * Math.Log10(e / VoiceHop + 1e-12);
                d[h] = Interp1(h * VoiceHop + VoiceHop / 2.0, tf, L) - cur;
            }
            var g = new double[m];
            for (int h = 0; h < m; h++) g[h] = ((h > 0 ? d[h - 1] : 0) + d[h] + (h + 1 < m ? d[h + 1] : 0)) / 3.0;
            var th = new double[m]; for (int h = 0; h < m; h++) th[h] = h * VoiceHop + VoiceHop / 2.0;
            var res = new double[m * VoiceHop];
            var gi = Interp(res.Length, th, g);
            for (int i = 0; i < res.Length; i++) res[i] = outp[i] * Math.Pow(10, gi[i] / 20);
            int ramp = (int)(0.005 * VoiceFs);
            for (int i = 0; i < ramp && i < res.Length; i++) { double r = (double)i / (ramp - 1); res[i] *= r; res[res.Length - 1 - i] *= r; }
            return res;
        }

        /// <summary>np.interp on an increasing grid: the value at <paramref name="x"/> (the ends hold).</summary>
        private static double Interp1(double x, double[] xp, double[] fp)
        {
            if (xp.Length == 1 || x <= xp[0]) return fp[0];
            if (x >= xp[^1]) return fp[^1];
            int lo = 0, hi = xp.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) >> 1; if (xp[mid] <= x) lo = mid; else hi = mid; }
            return fp[lo] + (fp[hi] - fp[lo]) * (x - xp[lo]) / (xp[hi] - xp[lo]);
        }

        private static double[] Interp(int n, double[] xp, double[] fp)
        {
            var r = new double[n]; int seg = 0;
            for (int i = 0; i < n; i++)
            {
                if (xp.Length == 1 || i <= xp[0]) { r[i] = fp[0]; continue; }
                if (i >= xp[^1]) { r[i] = fp[^1]; continue; }
                while (seg < xp.Length - 2 && i > xp[seg + 1]) seg++;
                r[i] = fp[seg] + (fp[seg + 1] - fp[seg]) * (i - xp[seg]) / (xp[seg + 1] - xp[seg]);
            }
            return r;
        }

        /// <summary>voice.lsf2a: the LPC polynomial of sorted line spectral frequencies (the P and Q polynomials, each times its trivial root).</summary>
        private static void LsfToA(double[] w, double[] a)
        {
            Array.Sort(w);
            var P = new double[VoiceOrder + 3]; var Q = new double[VoiceOrder + 3]; P[0] = 1; Q[0] = 1; int lp = 1, lq = 1;
            for (int i = 0; i < w.Length; i++)
            {
                double c1 = -2 * Math.Cos(w[i]);
                if (i % 2 == 0) Mul3(P, ref lp, c1); else Mul3(Q, ref lq, c1);
            }
            var p = new double[lp + 1]; var q = new double[lq + 1];
            for (int i = 0; i < lp; i++) { p[i] += P[i]; p[i + 1] += P[i]; }       // P * (1 + z^-1)
            for (int i = 0; i < lq; i++) { q[i] += Q[i]; q[i + 1] -= Q[i]; }       // Q * (1 - z^-1)
            for (int i = 0; i <= w.Length; i++) a[i] = (p[i] + q[i]) / 2;
        }

        private static void Mul3(double[] poly, ref int len, double c1)
        {
            var r = new double[len + 2];
            for (int i = 0; i < len; i++) { r[i] += poly[i]; r[i + 1] += poly[i] * c1; r[i + 2] += poly[i]; }
            len += 2; Array.Copy(r, poly, len);
        }

        /// <summary>voice.eq_apply: the call through the species' 1/3-octave gain curve (zero phase; the FFT is padded to a power of two).</summary>
        private static double[] EqApply(double[] y, double[] eq)
        {
            int n = y.Length, size = ModelDsp.NextPow2(n);
            var re = new double[size]; var im = new double[size];
            Array.Copy(y, re, n);
            ModelDsp.Fft(re, im);
            var lg = new double[EqCentres.Length]; for (int i = 0; i < lg.Length; i++) lg[i] = Math.Log2(EqCentres[i]);
            for (int k = 0; k <= size / 2; k++)
            {
                double f = (double)k * VoiceFs / size;
                double gain = Math.Pow(10, Interp1(Math.Log2(Math.Max(f, 1)), lg, eq) / 20);
                re[k] *= gain; im[k] *= gain;
                if (k > 0 && k < size / 2) { re[size - k] *= gain; im[size - k] *= gain; }
            }
            ModelDsp.Ifft(re, im);
            var r = new double[n]; Array.Copy(re, r, n);
            return r;
        }

        private static double[]? _upTaps;

        /// <summary>scipy <c>resample_poly(x, 3, 1)</c>: zero-stuff, a Kaiser(5) low-pass of 61 taps at 1/3 of the Nyquist, the group delay removed.</summary>
        private static double[] Resample3(double[] x)
        {
            const int Up = 3, Half = 30, Taps = 2 * Half + 1;
            var h = _upTaps;
            if (h == null)
            {
                h = new double[Taps]; double sum = 0;
                for (int i = 0; i < Taps; i++)
                {
                    double t = i - Half, c = 1.0 / 3.0;
                    double sinc = t == 0 ? 1 : Math.Sin(Math.PI * c * t) / (Math.PI * c * t);
                    double r = t / Half;
                    double kaiser = BesselI0(5.0 * Math.Sqrt(Math.Max(0, 1 - r * r))) / BesselI0(5.0);
                    h[i] = c * sinc * kaiser; sum += h[i];
                }
                for (int i = 0; i < Taps; i++) h[i] = h[i] / sum * Up;
                _upTaps = h;
            }
            var y = new double[x.Length * Up];
            for (int m = 0; m < y.Length; m++)
            {
                double acc = 0;
                for (int j = 0; j < Taps; j++)
                {
                    int q = m + Half - j;
                    if (q < 0 || q % Up != 0) continue;
                    int idx = q / Up; if (idx >= x.Length) continue;
                    acc += h[j] * x[idx];
                }
                y[m] = acc;
            }
            return y;
        }

        private static double BesselI0(double x)
        {
            double s = 1, t = 1, q = x * x / 4;
            for (int k = 1; k < 60; k++) { t *= q / ((double)k * k); s += t; if (t < 1e-16 * s) break; }
            return s;
        }
    }
}
