using System;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §4 PM-C — the LOOP kinds: engines (a texture: per 1/3-octave band a power, a log-envelope made of a periodic pulse at the measured rhythm + a shared and an own random swing with measured
    /// modulation spectra, plus steady tones; optional sparse pops = a fire's crackle) — the C# port of <c>scripts/audio/engine_texture.py</c> + <c>pops.py</c>; and the jet (<c>jet.py</c>: mixing noise, crackle, fan, buzz-saw, whine) rendered as
    /// <c>jet_loops.py</c>'s loop. Every loop's tail is cross-faded (equal power) into its head, so it repeats with no step at the wrap. Random, deterministic per seed; ⛔ never on the frame.
    /// </summary>
    public static partial class ModelRenderer
    {
        public const int LoopSeconds = 6;
        public const double LoopFadeSeconds = 0.5;
        private const int ER = 1000;   // the texture envelopes' rate (Hz)

        private static double[] LowpassNoise(ref Rng rng, int n, double fc, double fs)
        {
            var x = new double[n];
            for (int i = 0; i < n; i++) x[i] = rng.Normal();
            ModelDsp.Filter(new[] { ModelDsp.OnePoleLowpass(fc, fs) }, x);
            Normalise(x);
            return x;
        }

        private static void Normalise(double[] x)
        {
            double mean = 0; foreach (var v in x) mean += v; mean /= x.Length;
            double var_ = 0; foreach (var v in x) var_ += (v - mean) * (v - mean);
            double sd = Math.Sqrt(var_ / x.Length) + 1e-12;
            for (int i = 0; i < x.Length; i++) x[i] /= sd;
        }

        /// <summary>engine_texture.gp: a zero-mean signal at <see cref="ER"/> whose modulation power per rate bin equals <paramref name="spec"/> (random phase, spectral shaping through an FFT of the next power of two).</summary>
        private static double[] ModulationSignal(double[] spec, int n, double[] edges, ref Rng rng)
        {
            int size = ModelDsp.NextPow2(n);
            var re = new double[size]; var im = new double[size];
            double total = 0; foreach (var p in spec) total += p;
            if (total <= 0) return new double[n];
            for (int k = 0; k <= size / 2; k++)
            {
                double fr = (double)k * ER / size, g = 0;
                for (int b = 0; b < spec.Length; b++) if (fr >= edges[b] && fr < edges[b + 1]) { g = Math.Sqrt(spec[b] / (edges[b + 1] - edges[b])); break; }
                if (k == 0 || k == size / 2) { re[k] = rng.Normal() * g; continue; }
                re[k] = rng.Normal() * g; im[k] = rng.Normal() * g;
                re[size - k] = re[k]; im[size - k] = -im[k];
            }
            ModelDsp.Ifft(re, im);
            var y = new double[n];
            Array.Copy(re, y, n);
            Normalise(y);
            double sc = Math.Sqrt(total);
            for (int i = 0; i < n; i++) y[i] *= sc;
            return y;
        }

        private static double Rms(double[] x) { double s = 0; foreach (var v in x) s += v * v; return Math.Sqrt(s / Math.Max(1, x.Length)); }

        private static ModelDsp.Biquad[] BandOf(double f) =>
            ModelDsp.ButterBandpass(3, f * Math.Pow(2, -1.0 / 6), Math.Min(f * Math.Pow(2, 1.0 / 6), SampleRate / 2 * 0.95), SampleRate);

        /// <summary>engine_texture.render (+ pops.render): the engine texture for <paramref name="secs"/> seconds, unnormalised.</summary>
        private static double[] EngineRaw(SoundModelDto m, double secs, int seed)
        {
            int n = (int)(secs * SampleRate), ne = (int)(secs * ER) + 2;
            var rng = new Rng((ulong)seed * 6700417UL + 11UL);
            var edges = new double[17];
            for (int i = 0; i <= 16; i++) edges[i] = m.MbLo * Math.Pow(250.0 / m.MbLo, i / 16.0);
            var c = ModulationSignal(m.CommonSpec, ne, edges, ref rng); Normalise(c);
            var outp = new double[n];
            double[]? ph = null; double[][]? shape = null;
            if (m.Periodic is { } p)
            {
                var drift = LowpassNoise(ref rng, ne, 1.0, ER);
                ph = new double[ne]; double acc = 0;
                for (int i = 0; i < ne; i++) { acc += 2 * Math.PI * p.F * (1 + p.Wander * drift[i]) / ER; ph[i] = acc; }
                shape = p.Shape;
            }
            var l = new double[ne]; var z = new double[n];
            for (int b = 0; b < 30; b++)
            {
                var own = ModulationSignal(m.OwnSpec[b], ne, edges, ref rng);
                for (int i = 0; i < ne; i++)
                {
                    l[i] = m.Load_[b] * c[i] + own[i];
                    if (ph != null)
                    {
                        double pos = (ph[i] % (2 * Math.PI)) / (2 * Math.PI) * 32.0; int i0 = (int)pos; double fr = pos - i0;
                        double a0 = shape![b][i0 % 32], a1 = shape[b][(i0 + 1) % 32];
                        l[i] += a0 + (a1 - a0) * fr;
                    }
                }
                for (int i = 0; i < n; i++) z[i] = rng.Normal();
                ModelDsp.Filter(BandOf(25.0 * Math.Pow(2, b / 3.0)), z);
                double ss = 0;
                for (int i = 0; i < n; i++)
                {
                    double pos = (double)i / SampleRate * ER; int i0 = Math.Min((int)pos, ne - 2); double fr = Math.Min(pos - i0, 1.0);
                    double g = l[i0] + (l[i0 + 1] - l[i0]) * fr;
                    z[i] *= Math.Exp(g * 0.05756462732485115);   // 10^(g/20)
                    ss += z[i] * z[i];
                }
                double k = Math.Pow(10, m.Levels[b] / 20) / Math.Sqrt(ss / n + 1e-30);
                for (int i = 0; i < n; i++) outp[i] += z[i] * k;
            }
            foreach (var t in m.Tones)
            {
                double f0 = t[0], lv = t[1], w = t[2];
                var tone = new double[n];
                for (int i = 0; i < n; i++) tone[i] = rng.Normal();
                ModelDsp.Filter(ModelDsp.ButterBandpass(2, Math.Max(5, f0 - w / 2), f0 + w / 2, SampleRate), tone);
                double k = Math.Pow(10, lv / 20) / Math.Sqrt(Rms(tone) * Rms(tone));
                for (int i = 0; i < n; i++) outp[i] += tone[i] * k;
            }
            return m.Pops != null ? Pops(m.Pops, outp, seed) : outp;
        }

        // pops.py
        private static ModelDsp.Biquad[] BandUnity(double f) =>
            ModelDsp.ButterBandpassUnity(3, f * Math.Pow(2, -1.0 / 6), Math.Min(f * Math.Pow(2, 1.0 / 6), SampleRate / 2 * 0.95), SampleRate);

        private static readonly ModelDsp.Biquad[] PopsHp = ModelDsp.ButterBandpassUnity(4, 1000, 12000, SampleRate);

        private static double[] Pops(ModelPopsDto p, double[] bed, int seed)
        {
            var rng = new Rng((ulong)(seed + 4111) * 15485863UL);
            int len = bed.Length, n = (int)(0.04 * SampleRate);
            var hpBed = (double[])bed.Clone(); ModelDsp.Filter(PopsHp, hpBed);
            double refRms = Rms(hpBed);
            var shape = new double[n];
            for (int b = 0; b < 30; b++)
            {
                if (p.SpecDb[b] <= -40) continue;
                var x = new double[n]; for (int i = 0; i < n; i++) x[i] = rng.Normal();
                ModelDsp.Filter(BandUnity(25.0 * Math.Pow(2, b / 3.0)), x);
                double g = Math.Pow(10, p.SpecDb[b] / 20);
                for (int i = 0; i < n; i++) shape[i] += x[i] * g;
            }
            var y = new double[len];
            double t = 0;
            var tmp = new double[n]; var hb = new double[n];
            while (true)
            {
                t += -Math.Log(rng.Uniform()) / p.RateHz;
                int at = (int)(t * SampleRate);
                if (at >= len - n) break;
                double exc = Math.Min(rng.Normal() * p.ExcessDb[1] + p.ExcessDb[0], p.ExcessMaxDb + 3);
                double dec = Math.Max(1.0, rng.Normal() * p.DecayMs[1] + p.DecayMs[0]) / 1000;
                int shift = (int)(rng.Uniform() * n) % n;
                for (int i = 0; i < n; i++)
                {
                    double tt = (double)i / SampleRate, env = Math.Exp(-tt / (dec / 2.3)) * Math.Min(1, tt / 0.0003);
                    tmp[i] = shape[(i - shift + n) % n] * env;
                    hb[i] = tmp[i];
                }
                ModelDsp.Filter(PopsHp, hb);
                double pk = 0;
                for (int i = 0; i < n; i++)
                {
                    double s = 0; int cnt = 0;
                    for (int k = Math.Max(0, i - 24); k < Math.Min(n, i + 24); k++) { s += hb[k] * hb[k]; cnt++; }
                    pk = Math.Max(pk, s / 48.0);
                }
                double scale = 1.0 / (Math.Sqrt(pk) + 1e-12) * refRms * Math.Pow(10, exc / 20);
                for (int i = 0; i < n; i++) y[at + i] += tmp[i] * scale;
            }
            if (p.BandGainDb is { } bg)
            {
                var z = new double[len];
                for (int b = 0; b < 30; b++)
                {
                    if (bg[b] < 0.05) continue;
                    var sos = BandUnity(25.0 * Math.Pow(2, b / 3.0));
                    var yb = (double[])y.Clone(); ModelDsp.Filter(sos, yb);
                    var bb = (double[])bed.Clone(); ModelDsp.Filter(sos, bb);
                    double eb = Rms(bb) * Rms(bb), k = Math.Sqrt(eb * (Math.Pow(10, bg[b] / 10) - 1) / (Rms(yb) * Rms(yb) + 1e-30));
                    for (int i = 0; i < len; i++) z[i] += yb[i] * k;
                }
                y = z;
            }
            else if (p.GainDb is { } gd)
            {
                var hy = (double[])y.Clone(); ModelDsp.Filter(PopsHp, hy);
                double k = Math.Sqrt(Rms(hpBed) * Rms(hpBed) * (Math.Pow(10, gd / 10) - 1) / (Rms(hy) * Rms(hy) + 1e-30));
                for (int i = 0; i < len; i++) y[i] *= k;
            }
            var o = new double[len];
            for (int i = 0; i < len; i++) o[i] = bed[i] + y[i];
            return o;
        }

        /// <summary>A seamless loop of an engine model: <see cref="LoopSeconds"/> long, its tail cross-faded into its head over <see cref="LoopFadeSeconds"/>, peak 0.89.</summary>
        public static double[] EngineLoop(SoundModelDto m, int seed)
        {
            if (m.Unsupported is { } why) throw new NotSupportedException(why);
            return m.Kind == "jet" ? JetLoop(m, seed) : Loop(EngineRaw(m, LoopSeconds + LoopFadeSeconds, seed));
        }

        private static double WindowDb(double[] x, int from, int len) { double s = 0; for (int i = from; i < from + len; i++) s += x[i] * x[i]; return 10 * Math.Log10(s / len + 1e-20); }

        /// <summary>Cross-fades the last <see cref="LoopFadeSeconds"/> (the extra tail) into the head — jet_loops.loop — and normalises the peak to 0.89.</summary>
        private static double[] Loop(double[] raw)
        {
            int n = (int)(LoopSeconds * SampleRate), xf = (int)(LoopFadeSeconds * SampleRate);
            var outp = new double[n];
            Array.Copy(raw, outp, n);
            for (int i = 0; i < xf; i++)
            {
                double a = (double)i / (xf - 1);
                outp[i] = raw[i] * Math.Sqrt(a) + raw[n + i] * Math.Sqrt(1 - a);
            }
            // the level at the wrap: a texture swings, so the head can start louder or quieter than the tail ends; the head is brought to the tail's level and eased back over a second (at most ±6 dB),
            // so the loop repeats with no step in level (the 200 ms windows either side of the wrap agree within a fraction of a dB)
            int w = SampleRate / 5, ease = SampleRate;
            double headDb = WindowDb(outp, 0, w), tailDb = WindowDb(outp, n - w, w), delta = Math.Clamp(tailDb - headDb, -6, 6);
            for (int i = 0; i < ease; i++) outp[i] *= Math.Pow(10, delta * (0.5 + 0.5 * Math.Cos(Math.PI * i / ease)) / 20);
            double peak = 0; foreach (var v in outp) peak = Math.Max(peak, Math.Abs(v));
            for (int i = 0; i < n; i++) outp[i] = outp[i] / peak * 0.89;
            return outp;
        }

        // ── the jet (jet.py) ─────────────────────────────────────────────────────────────────────────────────────────────────

        private static double[] Shaped(int n, ref Rng rng, double fpk, double loDbDec, double hiDbDec)
        {
            int size = ModelDsp.NextPow2(n);
            var re = new double[size]; var im = new double[size];
            for (int k = 0; k <= size / 2; k++)
            {
                double f = (double)k * SampleRate / size, x = Math.Max(f, 1) / fpk;
                double db = x < 1 ? loDbDec * Math.Log10(x) : -hiDbDec * Math.Log10(x);
                if (f < 15) db = -60;
                double g = Math.Pow(10, db / 20);
                if (k == 0 || k == size / 2) { re[k] = rng.Normal() * g; continue; }
                re[k] = rng.Normal() * g; im[k] = rng.Normal() * g; re[size - k] = re[k]; im[size - k] = -im[k];
            }
            ModelDsp.Ifft(re, im);
            var y = new double[n]; Array.Copy(re, y, n); Normalise(y);
            return y;
        }

        private static double[] Tones(int n, ref Rng rng, double[] freqs, double[] amps, double wander, double flutterDb)
        {
            var outp = new double[n];
            var sl = LowpassNoise(ref rng, n, 0.7, SampleRate);
            for (int t = 0; t < freqs.Length; t++)
            {
                var fl = LowpassNoise(ref rng, n, 4.0, SampleRate);
                double acc = rng.Uniform() * 2 * Math.PI;
                for (int i = 0; i < n; i++)
                {
                    acc += 2 * Math.PI * freqs[t] * (1 + wander * sl[i]) / SampleRate;
                    outp[i] += amps[t] * Math.Sin(acc) * Math.Exp(flutterDb * fl[i] * 0.11512925464970229);
                }
            }
            return outp;
        }

        private static double[] Crackle(int n, ref Rng rng, double rate, double[] env)
        {
            var imp = new double[n];
            for (int i = 0; i < n; i++)
            {
                double p = Math.Clamp(rate * env[i] / SampleRate, 0, 1);
                if (rng.Uniform() < p)
                    imp[i] = Math.Pow(10, rng.Normal() * 6.0 / 20) * (rng.Uniform() - 0.15 < 0 ? -1 : 1);
            }
            int kl = (int)(4 * 0.6 / 1000 * SampleRate);
            var ker = new double[kl];
            for (int k = 0; k < kl; k++) { double kt = (double)k / SampleRate * 1000; ker[k] = (1 - Math.Exp(-kt / 0.08)) * Math.Exp(-kt / 0.6); }
            var y = new double[n];
            for (int i = 0; i < n; i++) if (imp[i] != 0) for (int k = 0; k < kl && i + k < n; k++) y[i + k] += imp[i] * ker[k];
            ModelDsp.Filter(new[] { ModelDsp.Highpass2(300, SampleRate) }, y);
            Normalise(y);
            return y;
        }

        private static double Dir(string comp, double th, double level) => Math.Max(comp switch
        {
            "roar" => level - 0.5 * Math.Pow((th - 150) / 28, 2) * 6,
            "hiss" => level - 3 * Math.Pow(Math.Cos(th * Math.PI / 180), 2),
            "rumble" => level,
            "crackle" => level - 0.5 * Math.Pow((th - 135) / 30, 2) * 6,
            "fan" => level - 0.5 * Math.Pow((th - 40) / 35, 2) * 6,
            "buzzsaw" => level - 0.5 * Math.Pow((th - 35) / 30, 2) * 6,
            _ => level - 0.5 * Math.Pow((th - 50) / 45, 2) * 6,   // whine
        }, -80);

        /// <summary>jet_loops.loop: the engine heard from <paramref name="thetaDeg"/> (60° off the nose), as a seamless loop.</summary>
        private static double[] JetLoop(SoundModelDto m, int seed, double thetaDeg = 60)
        {
            var P = m.Jet!;
            double secs = LoopSeconds + LoopFadeSeconds; int n = (int)(secs * SampleRate);
            var rng = new Rng((ulong)seed * 2654435761UL + 5UL);
            var slow = LowpassNoise(ref rng, n, 0.5, SampleRate);
            var env = new double[n]; var env2 = new double[n];
            for (int i = 0; i < n; i++) { env[i] = Math.Pow(10, P.RoarSwingDb * slow[i] / 20); env2[i] = env[i] * env[i]; }
            var roar = Shaped(n, ref rng, P.LssHz, 15, 22); var hiss = Shaped(n, ref rng, P.FssHz, 10, 13); var rumble = Shaped(n, ref rng, 40, 6, 25);
            for (int i = 0; i < n; i++) { roar[i] *= env[i]; hiss[i] *= env[i]; }
            var crackle = P.CrackleRate > 0 ? Crackle(n, ref rng, P.CrackleRate, env2) : new double[n];
            double bpf = P.N1Hz * P.FanBlades;
            var fan = Tones(n, ref rng, new[] { bpf, 2 * bpf, 3 * bpf }, new[] { 1, 0.5, 0.25 }, 0.003, 1.5);
            double[] buzz;
            if (P.Buzzsaw > 0)
            {
                var orders = new double[36]; var amps = new double[36];
                for (int i = 0; i < 36; i++) { orders[i] = (4 + i) * P.N1Hz; amps[i] = Math.Exp(rng.Normal() * 0.7) / Math.Sqrt(4 + i); }
                buzz = Tones(n, ref rng, orders, amps, 0.001, 2.5);
            }
            else buzz = new double[n];
            var whine = Tones(n, ref rng, new[] { P.HpcHz, P.HpcHz * 1.997 }, new[] { 1, 0.3 }, 0.002, 2);
            var comps = new (string Name, double[] Y)[] { ("roar", roar), ("hiss", hiss), ("rumble", rumble), ("crackle", crackle), ("fan", fan), ("buzzsaw", buzz), ("whine", whine) };
            var y = new double[n];
            foreach (var (name, v) in comps)
            {
                Normalise(v);
                if (Rms(v) < 1e-9) continue;
                double g = Math.Pow(10, Dir(name, thetaDeg, P.Levels[name]) / 20);
                for (int i = 0; i < n; i++) y[i] += v[i] * g;
            }
            return Loop(y);
        }
    }
}
