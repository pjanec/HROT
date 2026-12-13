using System;
using System.Runtime.CompilerServices;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md PM-F — the <c>burst</c> kind (a flamethrower firing): render_model.py's <c>burst</c> path — the ignition (a <c>single</c> model), then the held
    /// texture (an <c>engine</c> model) cross-faded in, then the cut-off (a fade at <c>cutoff_db_per_s</c>). <see cref="BurstWhole"/> is the reference sequence (the rail compares it with the Python numbers);
    /// the PLAYBACK uses its three parts as three clips — the ignition when the jet lights, the hold as a loop while it is lit, the cut-off when it goes out — because how long the jet burns is the sim's.
    /// </summary>
    public static partial class ModelRenderer
    {
        public const int BurstParts = 3;
        public const int BurstIgnition = 0, BurstHold = 1, BurstCutoff = 2;
        private const double CutoffSeconds = 0.8;

        private sealed class IgBox { public double[] Ig = Array.Empty<double>(); }
        private static readonly ConditionalWeakTable<SoundModelDto, IgBox> IgCache = new();

        /// <summary>The ignition single of a burst model (cached: its three parts all need it).</summary>
        private static double[] Ignition(SoundModelDto m, int seed)
        {
            var box = IgCache.GetValue(m, _ => new IgBox());
            lock (box) { if (box.Ig.Length == 0) box.Ig = Single(m.Ignition!, seed); return box.Ig; }
        }

        private static double RmsOf(double[] y, int n) { double s = 0; for (int i = 0; i < n; i++) s += y[i] * y[i]; return Math.Sqrt(s / Math.Max(1, n)) + 1e-12; }

        /// <summary>render_model's burst: ignition, the held texture, the cut-off, as ONE clip of <paramref name="secs"/> seconds of jet plus the 0.8 s cut-off (peak as it comes: the ignition is at 0.89).</summary>
        public static double[] BurstWhole(SoundModelDto m, double secs, int seed)
        {
            if (m.Unsupported is { } why) throw new NotSupportedException(why);
            var ig = Single(m.Ignition!, seed);
            int n = (int)(secs * SampleRate), xf = (int)(m.XfadeS * SampleRate), a = (int)(m.IgnS * SampleRate);
            var h = EngineRaw(m.Hold!, Math.Max(secs - m.IgnS, 0.5) + m.XfadeS + 1.0, seed);
            double k = RmsOf(ig, Math.Min(a, ig.Length)) / RmsOf(h, h.Length) * Math.Pow(10, m.HoldDb / 20);
            var y = new double[n + SampleRate];
            for (int i = 0; i < y.Length && i < ig.Length; i++)
            {
                double w = i < a - xf ? 1 : i < a ? 1.0 - (double)(i - (a - xf)) / Math.Max(1, xf - 1) : 0;
                y[i] += ig[i] * w;
            }
            int start = a - xf, len = Math.Min(h.Length, y.Length - start);
            for (int i = 0; i < len; i++) y[start + i] += h[i] * k * (i < xf ? (double)i / Math.Max(1, xf - 1) : 1);
            for (int i = 0; i < y.Length; i++) { double t = (double)i / SampleRate - secs; if (t > 0) y[i] *= Math.Pow(10, m.CutoffDbPerS * t / 20); }
            var o = new double[n + (int)(CutoffSeconds * SampleRate)];
            Array.Copy(y, o, Math.Min(o.Length, y.Length));
            return o;
        }

        /// <summary>One part of a burst model as a playable clip: 0 the ignition (its end fading as the hold takes over), 1 the held jet (a seamless loop at the ignition's loudness less <c>hold_db</c>), 2 the cut-off (the jet fading at <c>cutoff_db_per_s</c>).</summary>
        public static double[] BurstPart(SoundModelDto m, int part, int seed)
        {
            if (m.Unsupported is { } why) throw new NotSupportedException(why);
            var ig = Ignition(m, seed);
            int xf = (int)(m.XfadeS * SampleRate), a = Math.Min((int)(m.IgnS * SampleRate), ig.Length);
            if (part == BurstIgnition)
            {
                var o = new double[a];
                for (int i = 0; i < a; i++) o[i] = ig[i] * (i < a - xf ? 1 : 1.0 - (double)(i - (a - xf)) / Math.Max(1, xf - 1));
                return o;
            }
            var loop = EngineLoop(m.Hold!, seed);
            double k = RmsOf(ig, a) / RmsOf(loop, loop.Length) * Math.Pow(10, m.HoldDb / 20);
            if (part == BurstHold)
            {
                var o = new double[loop.Length];
                for (int i = 0; i < o.Length; i++) o[i] = loop[i] * k;
                return o;
            }
            int len = (int)(CutoffSeconds * SampleRate), ramp = SampleRate / 50;
            var c = new double[len];
            for (int i = 0; i < len; i++)
            {
                double t = (double)i / SampleRate;
                c[i] = loop[i] * k * Math.Pow(10, m.CutoffDbPerS * t / 20) * (i >= len - ramp ? (double)(len - 1 - i) / ramp : 1);
            }
            return c;
        }
    }
}
