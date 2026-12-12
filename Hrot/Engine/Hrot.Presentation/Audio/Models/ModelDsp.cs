using System;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A) — the small DSP kit the model renderer needs, ours (no library): a radix-2 FFT,
    /// a Butterworth BAND-PASS as biquad sections, the DRIVE (soft saturation to a target crest factor) and the 1/3-octave band analysis the rails
    /// compare against <c>scripts/audio/render_model.py</c>'s numbers. Pure, allocation only where it returns a new array. ⛔ Never on the frame:
    /// this runs on the model library's worker.
    /// </summary>
    public static class ModelDsp
    {
        public const int SampleRate = 48000;

        /// <summary>One second-order section, direct form II transposed (b0, b1, b2, a1, a2; a0 = 1).</summary>
        public readonly record struct Biquad(double B0, double B1, double B2, double A1, double A2);

        // ── FFT ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>In-place radix-2 FFT; the length must be a power of two.</summary>
        public static void Fft(double[] re, double[] im)
        {
            int n = re.Length;
            if (n == 0 || (n & (n - 1)) != 0 || im.Length != n) throw new ArgumentException("the FFT length must be a power of two");
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double ang = -2.0 * Math.PI / len, wr = Math.Cos(ang), wi = Math.Sin(ang);
                for (int i = 0; i < n; i += len)
                {
                    double cr = 1.0, ci = 0.0;
                    for (int k = 0; k < len / 2; k++)
                    {
                        int a = i + k, b = i + k + len / 2;
                        double xr = re[b] * cr - im[b] * ci, xi = re[b] * ci + im[b] * cr;
                        re[b] = re[a] - xr; im[b] = im[a] - xi;
                        re[a] += xr; im[a] += xi;
                        double t = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = t;
                    }
                }
            }
        }

        // ── Butterworth band-pass ────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// A Butterworth band-pass of <paramref name="order"/> (scipy's <c>butter(order, [lo, hi], "band")</c>: 2·order poles, so <paramref name="order"/> sections) between
        /// <paramref name="lo"/> and <paramref name="hi"/> Hz at <paramref name="fs"/>, by the bilinear transform. The gain is NOT normalised — the renderer
        /// scales each band's noise to unit rms.
        /// </summary>
        public static Biquad[] ButterBandpass(int order, double lo, double hi, double fs)
        {
            double wl = 2 * fs * Math.Tan(Math.PI * lo / fs), wh = 2 * fs * Math.Tan(Math.PI * hi / fs);
            double w0 = Math.Sqrt(wl * wh), bw = wh - wl;
            var sos = new Biquad[order];
            int n = 0;
            for (int k = 0; k < order; k++)
            {
                double ang = Math.PI * (2 * k + order + 1) / (2.0 * order);   // the left-half-plane prototype poles
                var p = new System.Numerics.Complex(Math.Cos(ang), Math.Sin(ang));
                var half = p * bw / 2;
                var root = System.Numerics.Complex.Sqrt(half * half - w0 * w0);
                foreach (var s in new[] { half + root, half - root })
                {
                    var z = (2 * fs + s) / (2 * fs - s);
                    if (z.Imaginary > 1e-12 && n < order) sos[n++] = new Biquad(1, 0, -1, -2 * z.Real, z.Real * z.Real + z.Imaginary * z.Imaginary);
                }
            }
            if (n != order) throw new InvalidOperationException("band-pass poles did not pair up");
            return sos;
        }

        /// <summary>⭐ PM-F — <see cref="ButterBandpass"/> with unit gain at the band's centre, as scipy's <c>butter</c> delivers it: for a filter whose OUTPUT LEVEL matters (the pops are calibrated against the bed's energy in a band), not just its shape.</summary>
        public static Biquad[] ButterBandpassUnity(int order, double lo, double hi, double fs)
        {
            var sos = ButterBandpass(order, lo, hi, fs);
            double wl = 2 * fs * Math.Tan(Math.PI * lo / fs), wh = 2 * fs * Math.Tan(Math.PI * hi / fs);
            double w = 2 * Math.Atan(Math.Sqrt(wl * wh) / (2 * fs));   // the analog centre, as a digital frequency
            var z1 = System.Numerics.Complex.FromPolarCoordinates(1, -w); var z2 = z1 * z1;
            double gain = 1;
            foreach (var s in sos)
                gain *= (s.B0 + s.B1 * z1 + s.B2 * z2).Magnitude / (System.Numerics.Complex.One + s.A1 * z1 + s.A2 * z2).Magnitude;
            var o = (Biquad[])sos.Clone();
            o[0] = new Biquad(sos[0].B0 / gain, sos[0].B1 / gain, sos[0].B2 / gain, sos[0].A1, sos[0].A2);
            return o;
        }

        /// <summary>Filters <paramref name="x"/> in place through the cascade.</summary>
        public static void Filter(Biquad[] sos, double[] x)
        {
            foreach (var s in sos)
            {
                double z1 = 0, z2 = 0;
                for (int i = 0; i < x.Length; i++)
                {
                    double v = x[i], y = s.B0 * v + z1;
                    z1 = s.B1 * v - s.A1 * y + z2;
                    z2 = s.B2 * v - s.A2 * y;
                    x[i] = y;
                }
            }
        }

        // ── one-pole / second-order helpers (the engine and jet renderers) ────────────────────────────────────────────────────

        /// <summary>scipy's <c>butter(1, fc, fs=fs)</c>: a one-pole low-pass (bilinear).</summary>
        public static Biquad OnePoleLowpass(double fc, double fs)
        {
            double k = Math.Tan(Math.PI * fc / fs);
            return new Biquad(k / (1 + k), k / (1 + k), 0, (k - 1) / (k + 1), 0);
        }

        /// <summary>scipy's <c>butter(2, fc, "high", fs=fs)</c>: a second-order Butterworth high-pass.</summary>
        public static Biquad Highpass2(double fc, double fs)
        {
            double k = Math.Tan(Math.PI * fc / fs), q = 1.0 / Math.Sqrt(2.0), norm = 1.0 / (1 + k / q + k * k);
            return new Biquad(norm, -2 * norm, norm, 2 * (k * k - 1) * norm, (1 - k / q + k * k) * norm);
        }

        /// <summary>The next power of two ≥ <paramref name="n"/>.</summary>
        public static int NextPow2(int n) { int p = 1; while (p < n) p <<= 1; return p; }

        /// <summary>Inverse of <see cref="Fft"/> (in place): conjugate, forward, conjugate, divide by N.</summary>
        public static void Ifft(double[] re, double[] im)
        {
            for (int i = 0; i < im.Length; i++) im[i] = -im[i];
            Fft(re, im);
            double inv = 1.0 / re.Length;
            for (int i = 0; i < re.Length; i++) { re[i] *= inv; im[i] = -im[i] * inv; }
        }

        // ── drive ────────────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>The sample index of a shot's onset (render_model's <c>v2.onset</c>): the first 1 ms level within 10 dB of the peak, then the first sample past a quarter of the peak in the 20 ms around it.</summary>
        public static int Onset(double[] x, int start, int sr)
        {
            int ms = sr / 1000, n = (x.Length - start) / ms;
            if (n <= 0) return 0;
            var e = new double[n];
            double max = double.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                double s = 0;
                for (int k = 0; k < ms; k++) { double v = x[start + i * ms + k]; s += v * v; }
                e[i] = 10 * Math.Log10(s / ms + 1e-16);
                if (e[i] > max) max = e[i];
            }
            int first = 0;
            for (int i = 0; i < n; i++) if (e[i] - max > -10) { first = i; break; }
            int a = Math.Max(0, (first - 10) * ms), end = Math.Min(x.Length - start, a + 20 * ms);
            double wmax = 0;
            for (int i = a; i < end; i++) wmax = Math.Max(wmax, Math.Abs(x[start + i]));
            for (int i = a; i < end; i++) if (Math.Abs(x[start + i]) > 0.25 * wmax) return a + (i - a);
            return a;
        }

        /// <summary>The crest factor (dB) of the 0.5 s after the onset (render_model's <c>drive.crest</c>).</summary>
        public static double Crest(double[] y, int sr)
        {
            int pad = sr / 20;
            var p = new double[pad + y.Length];
            Array.Copy(y, 0, p, pad, y.Length);
            int o = Math.Max(0, Onset(p, 0, sr) - pad), len = Math.Min(sr / 2, y.Length - o);
            double peak = 0, sum = 0;
            for (int i = 0; i < len; i++) { double v = y[o + i]; peak = Math.Max(peak, Math.Abs(v)); sum += v * v; }
            return 20 * Math.Log10(peak / Math.Sqrt(sum / Math.Max(1, len) + 1e-12));
        }

        /// <summary>Soft saturation <c>tanh(k·x)/tanh(k)</c>, k found so the result has <paramref name="targetCrestDb"/>; peaks at 0.89 (render_model's <c>drive.drive</c>).</summary>
        public static double[] Drive(double[] y, int sr, double targetCrestDb)
        {
            double peak = 0;
            foreach (var v in y) peak = Math.Max(peak, Math.Abs(v));
            var x = new double[y.Length];
            for (int i = 0; i < x.Length; i++) x[i] = y[i] / peak;
            var z = new double[x.Length];
            double lo = 0.01, hi = 60.0, k = 1;
            for (int it = 0; it < 30; it++)
            {
                k = Math.Sqrt(lo * hi);
                Saturate(x, z, k);
                if (Crest(z, sr) > targetCrestDb) lo = k; else hi = k;
            }
            Saturate(x, z, k);
            for (int i = 0; i < z.Length; i++) z[i] *= 0.89;
            return z;
        }

        private static void Saturate(double[] x, double[] z, double k)
        {
            double d = Math.Tanh(k);
            for (int i = 0; i < x.Length; i++) z[i] = Math.Tanh(k * x[i]) / d;
        }

        // ── band analysis ────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>The analysis' band centres: the models' own 1/3-octave grid <c>25·2^(k/3)</c>, k = 0…29.</summary>
        public static double BandCentre(int k) => 25.0 * Math.Pow(2.0, k / 3.0);

        public const int BandCount = 30, FrameSize = 4096, FrameHop = 2048;

        /// <summary>
        /// The mean POWER per 1/3-octave band per frame (Hann 4096, hop 2048, bins [f·2^-1/6, f·2^1/6)), full-scale 1.0 = a sine of amplitude 1: <c>[frame][band]</c>. ⭐ The same definition
        /// as <c>scripts/audio/render_model.py --bands</c>, so a rail compares a C# render with the Python golden number for number; bands narrower than two bins read 0.
        /// </summary>
        public static double[][] BandPower(double[] x, int sr)
        {
            int frames = Math.Max(1, (x.Length - FrameSize) / FrameHop + 1);
            var win = new double[FrameSize];
            double wsum = 0;
            for (int i = 0; i < FrameSize; i++) { win[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / FrameSize); wsum += win[i]; }
            var re = new double[FrameSize]; var im = new double[FrameSize];
            var result = new double[frames][];
            double binHz = (double)sr / FrameSize;
            for (int f = 0; f < frames; f++)
            {
                for (int i = 0; i < FrameSize; i++) { int idx = f * FrameHop + i; re[i] = idx < x.Length ? x[idx] * win[i] : 0; im[i] = 0; }
                Fft(re, im);
                var band = new double[BandCount];
                for (int b = 0; b < BandCount; b++)
                {
                    double c = BandCentre(b), lo = c * Math.Pow(2, -1.0 / 6), hi = c * Math.Pow(2, 1.0 / 6);
                    int k0 = (int)Math.Ceiling(lo / binHz), k1 = (int)Math.Ceiling(hi / binHz);   // [lo, hi)
                    if (k1 - k0 < 2 || k1 > FrameSize / 2) continue;
                    double s = 0;
                    for (int k = k0; k < k1; k++) s += re[k] * re[k] + im[k] * im[k];
                    band[b] = 2 * s / (wsum * wsum);   // the band's power, a sine of amplitude 1 = 0.5
                }
                result[f] = band;
            }
            return result;
        }
    }
}
