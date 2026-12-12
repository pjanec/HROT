using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A, R-1064) — the sound types whose TKB sound names a MODEL: each is rendered in memory on ONE worker thread
    /// (<see cref="Variants"/> seeds per model) when the device opens, exactly as <c>SoundSynthesizer</c>'s clips are made; the FRAME thread only
    /// <see cref="Pump"/>s the finished clips into the output (<c>Define</c>) and <see cref="Pick"/>s a variant per play. A clip not ready yet is not defined, so the mixer's play
    /// finds nothing and it is SILENT — no placeholder, no fallback (R-1064). ⛔ No disk cache in this build; <see cref="Timings"/> measures the render so a later slice can tell whether one is needed.
    /// Variant <c>v</c> of type <c>t</c> is the clip key <see cref="ClipKey"/>; variant 0 is the type itself. Everything the frame touches is a plain array / dictionary lookup (zero allocation in a steady frame).
    /// </summary>
    public sealed class SoundModelLibrary : IDisposable
    {
        public const int Variants = 4;
        /// <summary>The clip key of variant <paramref name="variant"/> of a sound type (variant 0 = the type).</summary>
        public const long VariantStride = 1_000_000L;
        public static long ClipKey(long type, int variant) => variant == 0 ? type : type + variant * VariantStride;
        /// <summary>The sound type a (possibly variant) clip key belongs to.</summary>
        public static long TypeOf(long clip) => clip % VariantStride;

        private sealed record Done(string Model, short[][] Clips, string? Failed);

        private readonly Func<string> _folder;
        private readonly Func<string, int, double[]>? _render;
        private readonly ConcurrentQueue<Done> _finished = new();
        private readonly BlockingCollection<string> _work = new();
        private readonly HashSet<string> _requested = new(StringComparer.Ordinal);
        private readonly Dictionary<string, short[][]> _ready = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<long>> _types = new(StringComparer.Ordinal);   // model → the sound types that name it
        private readonly Dictionary<long, int> _defined = new();      // type → how many variants are defined on the current output
        private readonly Dictionary<long, int> _next = new();        // type → the variant the next play takes
        private readonly List<(string Model, string Failure)> _failures = new();
        /// <summary>Rendered clips kept for the process (in memory — ⛔ not a disk cache, R-1064): a second layer or a restarted session of the same process does not render again. Keyed by file path + write time.</summary>
        private static readonly ConcurrentDictionary<string, short[][]> Shared = new(StringComparer.Ordinal);
        private IAudioOutput? _output;
        private Thread? _worker;
        private int _pending;
        private readonly ConcurrentDictionary<string, double> _timings = new(StringComparer.Ordinal);

        /// <param name="folder">Where the model JSON files are (<c>assets/audio/models</c> on the NAS).</param>
        /// <param name="render">Test seam: renders (model, seed) instead of reading the JSON; null ⇒ the real renderer.</param>
        public SoundModelLibrary(Func<string> folder, Func<string, int, double[]>? render = null)
        {
            _folder = folder ?? throw new ArgumentNullException(nameof(folder));
            _render = render;
        }

        /// <summary>The models that failed to render and why (a missing file, a kind this build cannot render) — rails and the log read it.</summary>
        public IReadOnlyList<(string Model, string Failure)> Failures => _failures;

        /// <summary>Milliseconds the worker took per model (all variants) — what decides whether a cache is needed (PM-A's measurement).</summary>
        public IReadOnlyDictionary<string, double> Timings => _timings;

        /// <summary>Models still being rendered.</summary>
        public int Pending => Volatile.Read(ref _pending);

        /// <summary>Names <paramref name="model"/> as what sound <paramref name="type"/> is: starts rendering it (once) and, when it is already rendered, defines it on <paramref name="output"/> at once.
        /// Safe to call again for a new output (the film recorder swaps it): the rendered clips are kept.</summary>
        public void Define(IAudioOutput output, long type, string model)
        {
            if (!ReferenceEquals(output, _output)) { _output = output; _defined.Clear(); }
            if (!_types.TryGetValue(model, out var list)) _types[model] = list = new List<long>();
            if (!list.Contains(type)) list.Add(type);
            if (_ready.TryGetValue(model, out var clips)) Install(output, type, clips);
            else if (_requested.Add(model)) { Interlocked.Increment(ref _pending); Worker(); _work.Add(model); }
        }

        /// <summary>The FRAME thread, once per frame: defines the models the worker has finished since. Allocation-free when nothing finished.</summary>
        public void Pump(IAudioOutput output)
        {
            if (!ReferenceEquals(output, _output)) { _output = output; _defined.Clear(); foreach (var kv in _ready) Reinstall(output, kv.Key, kv.Value); }
            while (_finished.TryDequeue(out var d))
            {
                Interlocked.Decrement(ref _pending);
                if (d.Failed != null) { _failures.Add((d.Model, d.Failed)); continue; }
                _ready[d.Model] = d.Clips;
                Reinstall(output, d.Model, d.Clips);
            }
        }

        /// <summary>The clip to play for one play of <paramref name="type"/>: its next ready variant (round-robin), else the type itself (a type with no model is untouched).</summary>
        public long Pick(long type)
        {
            if (!_defined.TryGetValue(type, out int n) || n <= 1) return type;
            _next.TryGetValue(type, out int v);
            _next[type] = (v + 1) % n;
            return ClipKey(type, v);
        }

        /// <summary>Whether <paramref name="type"/> has its model clips defined on the output.</summary>
        public bool IsReady(long type) => _defined.ContainsKey(type);

        private void Reinstall(IAudioOutput output, string model, short[][] clips)
        {
            if (_types.TryGetValue(model, out var list)) foreach (var t in list) Install(output, t, clips);
        }

        private void Install(IAudioOutput output, long type, short[][] clips)
        {
            if (_defined.ContainsKey(type)) return;
            for (int v = 0; v < clips.Length; v++) output.Define(ClipKey(type, v), clips[v], ModelRenderer.SampleRate);
            _defined[type] = clips.Length;
        }

        // ── the worker ───────────────────────────────────────────────────────────────────────────────────────────────────────

        private void Worker()
        {
            if (_worker != null) return;
            _worker = new Thread(Run) { IsBackground = true, Name = "SoundModelLibrary", Priority = ThreadPriority.BelowNormal };
            _worker.Start();
        }

        private void Run()
        {
            foreach (var model in _work.GetConsumingEnumerable())
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    var clips = new short[Variants][];
                    if (_render != null) for (int v = 0; v < Variants; v++) clips[v] = ModelRenderer.Pcm16(_render(model, v + 1));
                    else
                    {
                        string path = Path.Combine(_folder(), model + ".json");
                        string key = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
                        if (Shared.TryGetValue(key, out var cached)) clips = cached;
                        else
                        {
                            var dto = SoundModelDto.Load(path);
                            for (int v = 0; v < Variants; v++) clips[v] = ModelRenderer.Pcm16(ModelRenderer.Single(dto, v + 1));
                            Shared[key] = clips;
                        }
                    }
                    _timings[model] = sw.Elapsed.TotalMilliseconds;
                    _finished.Enqueue(new Done(model, clips, null));
                }
                catch (Exception e) when (e is IOException or NotSupportedException or System.Text.Json.JsonException or InvalidDataException or UnauthorizedAccessException)
                {
                    _finished.Enqueue(new Done(model, Array.Empty<short[]>(), e.Message));
                }
            }
        }

        /// <summary>Blocks until every requested model is rendered and pumped (rails; never the frame).</summary>
        public bool WaitIdle(IAudioOutput output, int timeoutMs = 60000)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                Pump(output);
                if (Pending == 0) return true;
                Thread.Sleep(5);
            }
            return false;
        }

        public void Dispose() { _work.CompleteAdding(); }
    }
}
