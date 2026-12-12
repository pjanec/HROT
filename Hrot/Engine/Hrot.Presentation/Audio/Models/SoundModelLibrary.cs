using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §1 (PM-A, R-1064) — the sound types whose TKB sound names a MODEL: each is rendered in memory on worker threads (one per core but one, the variants and models share them)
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
        private readonly HashSet<string> _requested = new(StringComparer.Ordinal);
        private readonly Dictionary<string, short[][]> _ready = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<long>> _types = new(StringComparer.Ordinal);   // model → the sound types that name it
        private readonly Dictionary<long, int> _defined = new();      // type → how many variants are defined on the current output
        private readonly Dictionary<long, int> _next = new();        // type → the variant the next play takes
        private readonly List<(string Model, string Failure)> _failures = new();
        /// <summary>Rendered clips kept for the process (in memory — ⛔ not a disk cache, R-1064): a second layer or a restarted session of the same process does not render again. Keyed by file path + write time.</summary>
        private static readonly ConcurrentDictionary<string, short[][]> Shared = new(StringComparer.Ordinal);
        private IAudioOutput? _output;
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

        /// <summary>CPU milliseconds the workers spent per model (all variants, summed over threads) — what decides whether a cache is needed (PM-A's measurement).</summary>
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
            else if (_requested.Add(model)) { Interlocked.Increment(ref _pending); Start(model); }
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

        // ── the workers ──────────────────────────────────────────────────────────────────────────────────────────────────────

        /// <summary>One model being rendered: its <see cref="Variants"/> clips are separate jobs, so the cores share them.</summary>
        private sealed class ModelJob
        {
            public string Name = "";
            public readonly short[][] Clips = new short[Variants][];
            public int Remaining = Variants;
            public string? Failed;
            public long CpuTicks;
            public Lazy<SoundModelDto> Dto = null!;
            public string Path = "", Key = "";
        }

        private BlockingCollection<(ModelJob Job, int Variant)>? _jobs;
        private Thread[]? _threads;

        /// <summary>How many worker threads render: one per core but one (the frame keeps a core), at least one.</summary>
        public static int WorkerCount => Math.Max(1, Environment.ProcessorCount - 1);

        /// <summary>The worker count this library uses (tests set it before the first <see cref="Define"/>).</summary>
        public int Workers { get; set; } = WorkerCount;

        /// <summary>Whether finished clips are kept for the whole process (default); rails that measure rendering turn it off.</summary>
        public bool SharedCache { get; set; } = true;

        private void Start(string model)
        {
            if (_threads == null)
            {
                _jobs = new BlockingCollection<(ModelJob, int)>();
                _threads = new Thread[Workers];
                for (int i = 0; i < _threads.Length; i++)
                {
                    _threads[i] = new Thread(Run) { IsBackground = true, Name = "SoundModelLibrary-" + i, Priority = ThreadPriority.BelowNormal };
                    _threads[i].Start();
                }
            }
            var job = new ModelJob { Name = model };
            if (_render == null)
            {
                job.Path = Path.Combine(_folder(), model + ".json");
                job.Key = job.Path + "|" + File.GetLastWriteTimeUtc(job.Path).Ticks;
                if (SharedCache && Shared.TryGetValue(job.Key, out var cached)) { _finished.Enqueue(new Done(model, cached, null)); return; }
                job.Dto = new Lazy<SoundModelDto>(() => SoundModelDto.Load(job.Path), LazyThreadSafetyMode.ExecutionAndPublication);
            }
            for (int v = 0; v < Variants; v++) _jobs!.Add((job, v));
        }

        private void Run()
        {
            foreach (var (job, v) in _jobs!.GetConsumingEnumerable())
            {
                try
                {
                    var sw = Stopwatch.StartNew();
                    job.Clips[v] = ModelRenderer.Pcm16(_render != null ? _render(job.Name, v + 1) : ModelRenderer.Single(job.Dto.Value, v + 1));
                    Interlocked.Add(ref job.CpuTicks, sw.ElapsedTicks);
                }
                catch (Exception e) when (e is IOException or NotSupportedException or System.Text.Json.JsonException or InvalidDataException or UnauthorizedAccessException)
                {
                    job.Failed ??= e.Message;
                }
                if (Interlocked.Decrement(ref job.Remaining) != 0) continue;
                _timings[job.Name] = job.CpuTicks * 1000.0 / Stopwatch.Frequency;
                if (SharedCache && job.Failed == null && job.Key.Length > 0) Shared[job.Key] = job.Clips;
                _finished.Enqueue(job.Failed != null ? new Done(job.Name, Array.Empty<short[]>(), job.Failed) : new Done(job.Name, job.Clips, null));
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

        public void Dispose() { _jobs?.CompleteAdding(); }
    }
}
