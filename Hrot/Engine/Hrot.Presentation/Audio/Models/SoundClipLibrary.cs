using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Hrot.UI.Common.Audio
{
    /// <summary>
    /// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md §3 R-1064 + R-1065 — where EVERY clip of the audio layer comes from, one path for all: a sound's FILE is <c>&lt;audio folder&gt;/&lt;sound name&gt;.wav</c>
    /// (a model: one per variant, <c>&lt;name&gt;_v&lt;n&gt;.wav</c>, plus <c>&lt;name&gt;_tail.wav</c> for automatic fire). Present ⇒ loaded; absent ⇒ RENDERED on the worker threads (a model by <see cref="ModelRenderer"/>, any other sound by its synth),
    /// written as a 16-bit mono WAV (a temp file, then an atomic rename — the NAS is shared by nodes) together with a sidecar <c>&lt;file&gt;.key</c> naming what made it (model JSON hash + <see cref="ModelRenderer.RendererVersion"/>;
    /// a synth sound: <see cref="SoundSynthesizer.SynthVersion"/> + its parameters) — then defined. A stale key ⇒ re-rendered; a file with NO key was put there by a person and is used as is, ⛔ never overwritten.
    /// The FRAME thread only <see cref="Pump"/>s finished clips into the output and <see cref="Pick"/>s a variant per play: a clip not ready is not defined, so it is silent. Disk reads, WAV decoding, rendering and writing all
    /// happen on the workers (one per core but one); only a WAV the fast decoder cannot read (not 16-bit PCM) is handed to <see cref="IAudioOutput.DefineFile"/> on the frame.
    /// Variant <c>v</c> of type <c>t</c> is the clip key <see cref="ClipKey"/> (variant 0 = the type itself); the tail of an automatic weapon is <see cref="TailKey"/>.
    /// </summary>
    public sealed class SoundClipLibrary : IDisposable
    {
        public const int Variants = 4;
        /// <summary>The clip key of variant <paramref name="variant"/> of a sound type (variant 0 = the type).</summary>
        public const long VariantStride = 1_000_000L;
        public static long ClipKey(long type, int variant) => variant == 0 ? type : type + variant * VariantStride;
        /// <summary>The clip key of the TAIL clip of an automatic weapon's sound type.</summary>
        public static long TailKey(long type) => type + 9 * VariantStride;
        /// <summary>The sound type a (possibly variant / tail) clip key belongs to.</summary>
        public static long TypeOf(long clip) => clip % VariantStride;

        /// <summary>What a sound type is made from: a model (<see cref="Model"/>) or a synth function (<see cref="Synth"/>), under the file name <see cref="Name"/>.</summary>
        public sealed class Source
        {
            public string Name = "";
            public string? Model;
            public Func<short[]>? Synth;
            public int SynthRate = SoundSynthesizer.SampleRate;
            /// <summary>What the synth sound is made of (enum, species, text…) — part of the sidecar key.</summary>
            public string SynthKey = "";
            public static Source OfModel(string fileName, string model) => new() { Name = fileName, Model = model };
            public static Source OfSynth(string fileName, string key, Func<short[]> make, int rate = SoundSynthesizer.SampleRate) => new() { Name = fileName, Synth = make, SynthKey = key, SynthRate = rate };
        }

        /// <summary>One sound's clips once all are ready: samples (or, for an exotic hand-placed WAV, its path for <c>DefineFile</c>), rates, how many are round-robin variants and whether the last is a tail.</summary>
        private sealed class Ready
        {
            public short[]?[] Clips = Array.Empty<short[]>();
            public int[] Rates = Array.Empty<int>();
            public string?[] Paths = Array.Empty<string?>();
            public int Rounds;
            public bool HasTail;
            public float SpacingS;
        }

        private sealed record Done(long Type, Ready? Ready, string? Failed);

        private sealed class Job
        {
            public long Type;
            public Source Src = null!;
            public Ready Result = new();
            public int Remaining;
            public string? Failed;
            public long CpuTicks;
            public string ModelHash = "";
            public SoundModelDto? Dto;
            /// <summary>PM-F — a sound of SEVERAL models (the footstep takes, the glass breaks): one clip per model; and the part of a burst model a sound is ("name:ignition|hold|cutoff").</summary>
            public SoundModelDto[]? Dtos;
            public int Part = -1;
        }

        private readonly Func<string> _folder;
        private readonly Func<string, int, double[]>? _render;
        private readonly ConcurrentQueue<Done> _finished = new();
        private readonly Dictionary<long, Source> _sources = new();
        private readonly Dictionary<long, Ready> _ready = new();
        private readonly Dictionary<long, int> _defined = new();      // type → how many round-robin variants are defined on the current output
        private readonly Dictionary<long, int> _next = new();         // type → the variant the next play takes
        private readonly Dictionary<long, float> _spacing = new();    // type → an automatic weapon's round spacing (s)
        private readonly List<(long Type, string Failure)> _failures = new();
        private readonly ConcurrentDictionary<string, double> _timings = new(StringComparer.Ordinal);
        private IAudioOutput? _output;
        private int _pending, _rendered, _loaded;
        private BlockingCollection<Action>? _work;
        private Thread[]? _threads;

        /// <param name="folder">The audio asset folder (<c>AudioLayer.AssetFolder</c>): the clips' WAV files go here, the model JSON files are in its <c>models</c> sub-folder.</param>
        /// <param name="render">Test seam: renders (model, seed) instead of reading the JSON; the files are then not used.</param>
        public SoundClipLibrary(Func<string> folder, Func<string, int, double[]>? render = null)
        {
            _folder = folder ?? throw new ArgumentNullException(nameof(folder));
            _render = render;
        }

        /// <summary>The sounds that could not be made and why (a missing model, a kind this build cannot render, an unreadable hand-placed file) — rails and the log read it.</summary>
        public IReadOnlyList<(long Type, string Failure)> Failures => _failures;

        /// <summary>CPU milliseconds the workers spent per sound file name (all its clips) — what the measurement reads.</summary>
        public IReadOnlyDictionary<string, double> Timings => _timings;

        /// <summary>Sounds still being made.</summary>
        public int Pending => Volatile.Read(ref _pending);

        /// <summary>How many clips (files) were rendered / loaded from the disk so far — the cold / warm start rails count them.</summary>
        public int Rendered => Volatile.Read(ref _rendered);
        public int Loaded => Volatile.Read(ref _loaded);

        /// <summary>How many worker threads (one per core but one, at least one); set before the first <see cref="Define"/>.</summary>
        public int Workers { get; set; } = Math.Max(1, Environment.ProcessorCount - 1);

        /// <summary>The renderer version in the sidecar key (default <see cref="ModelRenderer.RendererVersion"/>); a rail sets another to see the re-render.</summary>
        public int RendererVersion { get; set; } = ModelRenderer.RendererVersion;

        /// <summary>The synth version in the sidecar key (default <see cref="SoundSynthesizer.SynthVersion"/>).</summary>
        public int SynthVersion { get; set; } = SoundSynthesizer.SynthVersion;

        /// <summary>The seconds between an automatic weapon's rounds (0 when unknown / not automatic) — the layer ends a burst when no shot came for twice this.</summary>
        public float SpacingOf(long type) => _spacing.TryGetValue(type, out var s) ? s : 0f;

        /// <summary>Makes <paramref name="source"/> what sound <paramref name="type"/> is: starts making it (once) and, when it is already made, defines it on <paramref name="output"/> at once.
        /// Safe to call again for a new output (the film recorder swaps it): the clips are kept.</summary>
        public void Define(IAudioOutput output, long type, Source source)
        {
            if (!ReferenceEquals(output, _output)) { _output = output; _defined.Clear(); }
            if (_ready.TryGetValue(type, out var ready)) { Install(output, type, ready); return; }
            if (!_sources.TryAdd(type, source)) return;
            Interlocked.Increment(ref _pending);
            Enqueue(() => Prepare(type, source));
        }

        /// <summary>The FRAME thread, once per frame: defines the sounds the workers have finished since. Allocation-free when nothing finished.</summary>
        public void Pump(IAudioOutput output)
        {
            if (!ReferenceEquals(output, _output)) { _output = output; _defined.Clear(); foreach (var kv in _ready) Install(output, kv.Key, kv.Value); }
            while (_finished.TryDequeue(out var d))
            {
                Interlocked.Decrement(ref _pending);
                if (d.Failed != null || d.Ready == null) { _failures.Add((d.Type, d.Failed ?? "no clip")); continue; }
                _ready[d.Type] = d.Ready;
                Install(output, d.Type, d.Ready);
            }
        }

        /// <summary>The clip to play for one play of <paramref name="type"/>: its next ready variant (round-robin), else the type itself (a type with no variants is untouched).</summary>
        public long Pick(long type)
        {
            if (!_defined.TryGetValue(type, out int n) || n <= 1) return type;
            _next.TryGetValue(type, out int v);
            _next[type] = (v + 1) % n;
            return ClipKey(type, v);
        }

        /// <summary>Whether <paramref name="type"/> has its clips defined on the output.</summary>
        public bool IsReady(long type) => _defined.ContainsKey(type);

        /// <summary>⭐ R-4277 — whether the sound of <paramref name="type"/> is made from a measured model (false: a synth sound, or no such sound).</summary>
        public bool IsModel(long type) => _sources.TryGetValue(type, out var s) && s.Model != null;

        private void Install(IAudioOutput output, long type, Ready r)
        {
            if (_defined.ContainsKey(type)) return;
            for (int i = 0; i < r.Clips.Length; i++)
            {
                long key = r.HasTail && i == r.Clips.Length - 1 ? TailKey(type) : ClipKey(type, i);
                if (r.Clips[i] is { } samples) output.Define(key, samples, r.Rates[i]);
                else if (r.Paths[i] is { } path) output.DefineFile(key, path);   // a hand-placed WAV the fast decoder cannot read: the output's own loader
            }
            _defined[type] = r.Rounds;
            if (r.SpacingS > 0f) _spacing[type] = r.SpacingS;
        }

        // ── the workers ──────────────────────────────────────────────────────────────────────────────────────────────────────

        private void Enqueue(Action a)
        {
            if (_threads == null)
            {
                _work = new BlockingCollection<Action>();
                _threads = new Thread[Workers];
                for (int i = 0; i < _threads.Length; i++)
                {
                    _threads[i] = new Thread(() => { foreach (var w in _work.GetConsumingEnumerable()) w(); }) { IsBackground = true, Name = "SoundClipLibrary-" + i, Priority = ThreadPriority.BelowNormal };
                    _threads[i].Start();
                }
            }
            _work!.Add(a);
        }

        private static bool IsMakeError(Exception e) => e is IOException or NotSupportedException or System.Text.Json.JsonException or InvalidDataException or UnauthorizedAccessException or ArgumentException;

        /// <summary>The first job of a sound: what files does it need? (a model's JSON is read here, a synth sound is one file).</summary>
        private void Prepare(long type, Source src)
        {
            var job = new Job { Type = type, Src = src };
            try
            {
                string dir = _render != null ? "" : _folder();
                if (src.Model == null) { Begin(job, 1, 0, false); Enqueue(() => Variant(job, 0)); return; }
                // a model sound a person replaced with ONE recording: <name>.wav without a key is the sound
                string whole = Path.Combine(dir, src.Name + ".wav");
                if (_render == null && File.Exists(whole) && !File.Exists(whole + ".key")) { Begin(job, 1, 0, false); job.Remaining = 1; Enqueue(() => HandPlaced(job, 0, whole)); return; }
                if (_render != null) { Begin(job, Variants, Variants, false); for (int v = 0; v < Variants; v++) { int i = v; Enqueue(() => Variant(job, i)); } return; }
                // PM-F: "a,b,c" = several models, one clip each (the takes); "name:part" = one part of a burst model
                var names = src.Model.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var raw = new List<byte>(); var dtos = new SoundModelDto[names.Length];
                for (int n = 0; n < names.Length; n++)
                {
                    string name = names[n]; int colon = name.IndexOf(':');
                    if (colon >= 0) { job.Part = name[(colon + 1)..] switch { "ignition" => ModelRenderer.BurstIgnition, "hold" => ModelRenderer.BurstHold, "cutoff" => ModelRenderer.BurstCutoff, _ => throw new InvalidDataException("unknown burst part " + name) }; name = name[..colon]; }
                    var bytes = File.ReadAllBytes(Path.Combine(dir, "models", name + ".json"));
                    raw.AddRange(bytes);
                    dtos[n] = SoundModelDto.Parse(Encoding.UTF8.GetString(bytes));
                    if (dtos[n].Unsupported is { } why1) throw new NotSupportedException(why1);
                }
                job.ModelHash = Convert.ToHexString(SHA256.HashData(raw.ToArray()), 0, 8).ToLowerInvariant();
                job.Dto = dtos[0];
                if (names.Length > 1) { job.Dtos = dtos; Begin(job, names.Length, names.Length, false); for (int v = 0; v < names.Length; v++) { int i = v; Enqueue(() => Variant(job, i)); } return; }
                int rounds = job.Dto.Kind switch { "auto" => ModelRenderer.AutoRounds, "single" => Variants, "voice" => ModelRenderer.VoiceCalls(job.Dto), _ => 1 }; bool tail = job.Dto.Kind == "auto";   // a loop (engine, jet) or a burst's part is ONE clip
                Begin(job, rounds + (tail ? 1 : 0), rounds, tail);
                job.Result.SpacingS = job.Dto.Kind == "auto" ? (float)job.Dto.Spacing : 0f;
                for (int v = 0; v < job.Result.Clips.Length; v++) { int i = v; Enqueue(() => Variant(job, i)); }
            }
            catch (Exception e) when (IsMakeError(e)) { _finished.Enqueue(new Done(type, null, src.Name + ": " + e.Message)); }
        }

        private static void Begin(Job job, int clips, int rounds, bool tail)
        {
            job.Result.Clips = new short[clips][]; job.Result.Rates = new int[clips]; job.Result.Paths = new string?[clips];
            job.Result.Rounds = rounds == 0 ? 1 : rounds; job.Result.HasTail = tail; job.Remaining = clips;
        }

        private string FileOf(Job job, int index)
        {
            string stem = job.Src.Model == null ? job.Src.Name
                : job.Result.HasTail && index == job.Result.Clips.Length - 1 ? job.Src.Name + "_tail" : job.Src.Name + "_v" + (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Path.Combine(_folder(), stem + ".wav");
        }

        private string KeyOf(Job job) => job.Src.Model != null ? $"model {job.ModelHash} r{RendererVersion}" : $"synth s{SynthVersion} {job.Src.SynthKey}";

        private void HandPlaced(Job job, int index, string path)
        {
            try
            {
                if (WavReader.TryRead(path, out var samples, out var rate)) { job.Result.Clips[index] = samples; job.Result.Rates[index] = rate; Interlocked.Increment(ref _loaded); }
                else if (File.Exists(path)) { job.Result.Paths[index] = path; Interlocked.Increment(ref _loaded); }   // not 16-bit PCM: the output's loader reads it
            }
            catch (Exception e) when (IsMakeError(e)) { job.Failed ??= path + ": " + e.Message; }
            Finish(job);
        }

        private void Variant(Job job, int index)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                if (_render != null)
                {
                    job.Result.Clips[index] = ModelRenderer.Pcm16(_render(job.Src.Model!, index + 1)); job.Result.Rates[index] = ModelRenderer.SampleRate;
                    Interlocked.Increment(ref _rendered);
                }
                else MakeFile(job, index);
                Interlocked.Add(ref job.CpuTicks, sw.ElapsedTicks);
            }
            catch (Exception e) when (IsMakeError(e)) { job.Failed ??= job.Src.Name + ": " + e.Message; }
            Finish(job);
        }

        /// <summary>The R-1065 rule for one file: a fresh keyed file is loaded; a hand-placed one (no key) is used as is; an absent, stale or damaged keyed one is rendered and written.</summary>
        private void MakeFile(Job job, int index)
        {
            string path = FileOf(job, index), keyPath = path + ".key", want = KeyOf(job);
            if (File.Exists(path))
            {
                bool keyed = File.Exists(keyPath);
                if (!keyed) { HandPlacedInto(job, index, path); return; }          // a person's file: never overwritten, never re-rendered
                if (string.Equals(ReadKey(keyPath), want, StringComparison.Ordinal) && WavReader.TryRead(path, out var samples, out var rate))
                {
                    job.Result.Clips[index] = samples; job.Result.Rates[index] = rate; Interlocked.Increment(ref _loaded); return;   // fresh
                }
                // stale key, or a keyed file that cannot be read (corrupt): render again
            }
            var made = Render(job, index, out int outRate);
            WriteAtomic(path, SoundSynthesizer.Wav(made, outRate));
            WriteAtomic(keyPath, Encoding.UTF8.GetBytes(want));
            job.Result.Clips[index] = made; job.Result.Rates[index] = outRate;
            Interlocked.Increment(ref _rendered);
        }

        private void HandPlacedInto(Job job, int index, string path)
        {
            if (WavReader.TryRead(path, out var samples, out var rate)) { job.Result.Clips[index] = samples; job.Result.Rates[index] = rate; }
            else job.Result.Paths[index] = path;   // the output's own loader (an exotic WAV); if it cannot read it either, the sound is silent
            Interlocked.Increment(ref _loaded);
        }

        private static string? ReadKey(string keyPath) { try { return File.ReadAllText(keyPath).Trim(); } catch (IOException) { return null; } }

        private short[] Render(Job job, int index, out int rate)
        {
            if (job.Src.Model == null) { rate = job.Src.SynthRate; return job.Src.Synth!(); }
            rate = ModelRenderer.SampleRate;
            var dto = job.Dtos != null ? job.Dtos[index] : job.Dto!;
            if (job.Dtos != null) return ModelRenderer.Pcm16(dto.Kind == "voice" ? ModelRenderer.Voice(dto, 0, 1) : ModelRenderer.Single(dto, 1));   // a take: seed 1
            if (dto.Kind == "burst") return ModelRenderer.Pcm16(ModelRenderer.BurstPart(dto, Math.Max(0, job.Part), 1));
            if (dto.Kind == "auto")
                return ModelRenderer.Pcm16(job.Result.HasTail && index == job.Result.Clips.Length - 1 ? ModelRenderer.AutoTail(dto, 1) : ModelRenderer.AutoRound(dto, index + 1));
            if (dto.Kind == "voice") return ModelRenderer.Pcm16(ModelRenderer.Voice(dto, index, 1));
            if (dto.Kind is "engine" or "jet") return ModelRenderer.Pcm16(ModelRenderer.EngineLoop(dto, 1));
            return ModelRenderer.Pcm16(ModelRenderer.Single(dto, index + 1));
        }

        private static void WriteAtomic(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(tmp, bytes);
            File.Move(tmp, path, overwrite: true);   // atomic: another node sees the old file or the whole new one
        }

        private void Finish(Job job)
        {
            if (Interlocked.Decrement(ref job.Remaining) != 0) return;
            _timings[job.Src.Name] = job.CpuTicks * 1000.0 / Stopwatch.Frequency;
            _finished.Enqueue(job.Failed != null ? new Done(job.Type, null, job.Failed) : new Done(job.Type, job.Result, null));
        }

        /// <summary>Blocks until every requested sound is made and pumped (rails; never the frame).</summary>
        public bool WaitIdle(IAudioOutput output, int timeoutMs = 120000)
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

        public void Dispose() { _work?.CompleteAdding(); }
    }
}
