using System;
using System.Collections.Generic;
using System.Numerics;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ R-4277 (docs/DESIGN_Scenario_Regression.md §3, the <c>audio</c> cue) — what a scenario's checks read of the SOUND: every sound the mixer STARTED (a one-shot played, a loop begun), as its sound TYPE, which
    /// source made its clip (a measured <b>model</b> or the <b>synth</b>), whether it is a loop, its gain and the sim time. The verify run turns it on (<see cref="Begin"/>) when a scenario's checks hold an
    /// <c>audio</c> cue; then the map's <see cref="AudioLayer"/> listens WITHOUT a held unit or a device — from the checks' fixed <see cref="Listener"/>, into a <see cref="NullAudioOutput"/> — so the headless
    /// machine still hears the scene. Off by default: a product run costs one boolean per start. Process-wide, as <see cref="AudioDirector"/> is: one window, one verify run.
    /// </summary>
    public static class SoundVerifyLog
    {
        public readonly record struct Play(double SimTime, long Type, bool Model, bool Loop, float Gain);

        private static readonly object Gate = new();
        private static readonly List<Play> Plays = new();

        public static bool Enabled { get; private set; }
        /// <summary>Where the checks listen from (null = the map's own ear).</summary>
        public static Ear? Listener { get; private set; }
        /// <summary>The sim time the layer last saw (the layer sets it each frame while enabled).</summary>
        public static double SimNow { get; set; }
        /// <summary>One line of the layer's own counters, printed with the totals (the layer sets it each frame while enabled).</summary>
        public static string Diagnostics { get; set; } = "";

        public static void Begin(Vector3? listener)
        {
            lock (Gate) { Plays.Clear(); Listener = listener is { } l ? new Ear(l, Vector3.UnitY) : null; Enabled = true; }
        }

        public static void End()
        {
            lock (Gate)
            {
                if (Enabled) Console.WriteLine($"[audio-log] {Diagnostics}");
                if (Enabled && Plays.Count > 0)   // the run's log gets the totals, so a scenario author reads what played without guessing
                {
                    var by = new SortedDictionary<(long, bool, bool), (int N, double First)>();
                    foreach (var p in Plays) { var k = (p.Type, p.Model, p.Loop); by[k] = by.TryGetValue(k, out var v) ? (v.N + 1, v.First) : (1, p.SimTime); }
                    foreach (var (k, v) in by) Console.WriteLine($"[audio-log] sound {k.Item1} {(k.Item2 ? "model" : "synth")}{(k.Item3 ? " loop" : "")}: {v.N} start(s), first at {v.First:0.00} s");
                }
                Enabled = false; Listener = null; Plays.Clear();
            }
        }

        public static void Record(long type, bool model, bool loop, float gain)
        {
            if (!Enabled) return;
            lock (Gate) { if (Plays.Count < 100000) Plays.Add(new Play(SimNow, type, model, loop, gain)); }
        }

        /// <summary>How many plays of <paramref name="type"/> (0 = any type) started, by <paramref name="source"/> (<c>model</c>, <c>synth</c>, null = either), from <paramref name="since"/> sim seconds on.</summary>
        public static int Count(long type, string? source, double since = double.NegativeInfinity)
        {
            lock (Gate)
            {
                int n = 0;
                foreach (var p in Plays)
                    if (p.SimTime >= since && (type == 0 || p.Type == type) && (source == null || (source == "model") == p.Model)) n++;
                return n;
            }
        }

        /// <summary>The sim time of the first start of <paramref name="type"/> (by <paramref name="source"/>), or null.</summary>
        public static double? FirstAt(long type, string? source)
        {
            lock (Gate) { foreach (var p in Plays) if ((type == 0 || p.Type == type) && (source == null || (source == "model") == p.Model)) return p.SimTime; return null; }
        }
    }
}
