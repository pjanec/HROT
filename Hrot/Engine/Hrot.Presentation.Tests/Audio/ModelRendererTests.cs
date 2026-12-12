using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Fdp.Core;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.UI.Common.Audio;
using Xunit;
using Xunit.Abstractions;

namespace Hrot.Presentation.Tests.Audio;

/// <summary>
/// ⭐ docs/designs/audio/DESIGN_Procedural_Sound_Models.md PM-A / PM-8 / R-1064 — the C# port of the model renderer against the Python reference's numbers: the 1/3-octave band levels
/// over time of single_tank_gun, single_expl_c4 and single_rifle_m4 (≤ 3 dB median per band, length ± 5 %); the library's plumbing (a model type is silent until its worker has rendered it, then
/// plays a variant; a sound with no model keeps its Synth sound); the frame-side define / pick path allocates nothing in a steady frame; the DSP kit. Every number-printing / parsing rail runs under cs-CZ too.
/// 🔴 Red-proofs (each a compiling mutation): the model's band table skipped (a flat level) ⇒ <c>BandLevels</c>; <c>Pump</c> not defining the finished clips ⇒ <c>TheModelTypePlaysItsClip…</c>; <c>Pick</c> allocating ⇒ <c>…ZeroAllocation</c>.
/// </summary>
public sealed class ModelRendererTests
{
    private readonly ITestOutputHelper _out;
    public ModelRendererTests(ITestOutputHelper output) => _out = output;

    private static void Under(string culture, Action a)
    {
        var old = CultureInfo.CurrentCulture; var oldUi = CultureInfo.CurrentUICulture;
        try { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture); a(); }
        finally { CultureInfo.CurrentCulture = old; CultureInfo.CurrentUICulture = oldUi; }
    }

    private sealed record Golden(int Samples, double[][] PowerDb);

    private static Golden LoadGolden(string model)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Audio", "Goldens", model + ".bands.json")));
        var r = doc.RootElement;
        var samples = r.GetProperty("samples").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        var power = r.GetProperty("power_db").EnumerateArray().Select(f => f.EnumerateArray().Select(x => x.GetDouble()).ToArray()).ToArray();
        return new Golden((int)samples.Average(), power);
    }

    /// <summary>The C# render of variants 1…4 (the golden's seeds) as the mean band power per frame in dB — the same quantity the Python dump holds — and the mean length.</summary>
    private static (double[][] Db, int Samples) Measure(string model, int variants = 12)
    {
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), model + ".json"));
        var ps = new List<double[][]>(); var lengths = new List<int>();
        for (int s = 1; s <= variants; s++) { var y = ModelRenderer.Single(dto, s); lengths.Add(y.Length); ps.Add(ModelDsp.BandPower(y, ModelDsp.SampleRate)); }
        int n = ps.Min(p => p.Length);
        var db = new double[n][];
        for (int f = 0; f < n; f++)
        {
            db[f] = new double[ModelDsp.BandCount];
            for (int b = 0; b < ModelDsp.BandCount; b++) db[f][b] = 10 * Math.Log10(ps.Average(p => p[f][b]) + 1e-12);
        }
        return (db, (int)lengths.Average());
    }

    /// <summary>PM-8: per band, the median over the frames that matter (within 40 dB of the band's own peak) of |C# − Python| in dB; bands narrower than two analysis bins are not measured.</summary>
    private static double[] MedianDiffPerBand(double[][] cs, double[][] py)
    {
        int n = Math.Min(cs.Length, py.Length);
        var result = new List<double>();
        for (int b = 0; b < ModelDsp.BandCount; b++)
        {
            double peak = Enumerable.Range(0, n).Max(f => py[f][b]);
            if (peak < -100) continue;   // a band the analysis cannot resolve (reads 0 → -120 dB)
            var d = new List<double>();
            for (int f = 0; f < n; f++) if (py[f][b] >= peak - 40) d.Add(Math.Abs(cs[f][b] - py[f][b]));
            d.Sort();
            result.Add(d.Count == 0 ? 0 : d[d.Count / 2]);
        }
        return result.ToArray();
    }

    [Theory]
    [InlineData("single_tank_gun", "en-US")]
    [InlineData("single_expl_c4", "en-US")]
    [InlineData("single_rifle_m4", "en-US")]
    [InlineData("single_rifle_m4", "cs-CZ")]
    public void BandLevels_MatchThePythonReference_WithinThreeDbMedian_AndTheLengthWithinFivePercent(string model, string culture) =>
        Under(culture, () =>
        {
            var g = LoadGolden(model);
            var (db, samples) = Measure(model);
            var diffs = MedianDiffPerBand(db, g.PowerDb);
            Assert.NotEmpty(diffs);
            _out.WriteLine($"{model} [{culture}]: median |Δ| per band (dB) = {string.Join(' ', diffs.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}; length {samples} vs {g.Samples}");
            Assert.All(diffs, d => Assert.InRange(d, 0.0, 3.0));
            Assert.InRange((double)samples / g.Samples, 0.95, 1.05);
        });

    [Fact]
    public void ADifferentModelIsMeasurablyDifferent_SoTheBandRailCanFail()
    {
        // the rail has teeth: the tank gun's numbers against the rifle's golden are far outside 3 dB
        var (db, _) = Measure("single_tank_gun", 1);
        var diffs = MedianDiffPerBand(db, LoadGolden("single_rifle_m4").PowerDb);
        Assert.Contains(diffs, d => d > 3.0);
    }

    [Fact]
    public void ARender_IsDeterministicPerSeed_AndVariantsDiffer()
    {
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), "single_rifle_m4.json"));
        var a = ModelRenderer.Single(dto, 1); var b = ModelRenderer.Single(dto, 1); var c = ModelRenderer.Single(dto, 2);
        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
        Assert.InRange(a.Max(Math.Abs), 0.88, 0.90);   // the drive's peak
    }

    // ── the DSP kit ──────────────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Fft_FindsASine_AndTheBandPassPassesItsBandAndNotTheOthers()
    {
        int n = 4096; var re = new double[n]; var im = new double[n];
        for (int i = 0; i < n; i++) re[i] = Math.Sin(2 * Math.PI * 100 * i / n);   // 100 cycles per frame
        ModelDsp.Fft(re, im);
        int peak = Enumerable.Range(0, n / 2).OrderByDescending(k => re[k] * re[k] + im[k] * im[k]).First();
        Assert.Equal(100, peak);
        Assert.Throws<ArgumentException>(() => ModelDsp.Fft(new double[100], new double[100]));

        double Gain(double f)
        {
            var sos = ModelDsp.ButterBandpass(3, 1000 * Math.Pow(2, -1.0 / 6), 1000 * Math.Pow(2, 1.0 / 6), 48000);
            var x = new double[48000];
            for (int i = 0; i < x.Length; i++) x[i] = Math.Sin(2 * Math.PI * f * i / 48000);
            ModelDsp.Filter(sos, x);
            return Math.Sqrt(x.Skip(24000).Average(v => v * v)) * Math.Sqrt(2);
        }
        double centre = Gain(1000);
        Assert.True(Gain(250) < centre * 0.01 && Gain(4000) < centre * 0.01, "off-band tones are cut");
        Assert.True(Gain(1000 * Math.Pow(2, -1.0 / 6)) is > 0.0 && Math.Abs(20 * Math.Log10(Gain(1000 * Math.Pow(2, 1.0 / 6)) / centre) + 3.0) < 0.5, "−3 dB at the band edge");
    }

    [Fact]
    public void TheModelJson_IsParsedWithTheInvariantCulture_UnderCsCz()
    {
        Under("cs-CZ", () =>
        {
            var dto = SoundModelDto.Parse("""{"kind":"single","pre_ms":5,"step_ms":10,"att_ms":20,"n_env":3,"knots_ms":[0,4.5],"bands":[[-1.5,-2.25]],"rough":[0.5],"f":[1000.5],"crest_db":9.25}""");
            Assert.Equal((4.5, -2.25, 1000.5, 9.25), (dto.KnotsMs[1], dto.Bands[0][1], dto.F[0], dto.CrestDb));
            Assert.Null(dto.Unsupported);
        });
        Assert.NotNull(SoundModelDto.Parse("""{"kind":"auto","f":[],"bands":[],"rough":[]}""").Unsupported);
    }

    [Fact]
    public void EveryShippedSingleModelThatHasNoRings_Parses_AndTheRingedOnesSayTheyAreNotBuiltYet()
    {
        foreach (var file in Directory.GetFiles(ModelFixtures.Folder(), "single_*.json"))
        {
            var dto = SoundModelDto.Load(file);
            string n = Path.GetFileName(file);
            bool rings = n.Contains("foot_metal") || n.Contains("foot_glass") || n.Contains("glass_break");
            Assert.Equal(rings, dto.Unsupported != null);
        }
    }

    // ── the library (R-1064) ─────────────────────────────────────────────────────────────────────────────────────────────────

    private static double[] Blip(string model, int seed) => Enumerable.Range(0, 4800).Select(i => 0.5 * Math.Sin(i * 0.05 * (seed + 1))).ToArray();

    [Fact]
    public void TheModelTypePlaysItsClip_OnlyOnceRendered_SilentBefore_AndTheVariantsTakeTurns()
    {
        var output = new NullAudioOutput(); output.Open();
        using var gate = new System.Threading.ManualResetEventSlim();
        using var lib = new SoundClipLibrary(() => "", (m, s) => { gate.Wait(); return Blip(m, s); });
        lib.Define(output, 7301, SoundClipLibrary.Source.OfModel("m4", "m4"));
        lib.Pump(output);
        Assert.False(output.Has(7301));                                    // not ready ⇒ NOT defined ⇒ the mixer's play finds nothing: silent (R-1064)
        Assert.Equal(-1, output.Play(7301, 1f, 0f, 1f));
        Assert.Equal(7301, lib.Pick(7301));                                // nothing to pick yet
        gate.Set();
        Assert.True(lib.WaitIdle(output));
        Assert.True(output.Has(7301));
        for (int v = 0; v < SoundClipLibrary.Variants; v++) Assert.True(output.Has(SoundClipLibrary.ClipKey(7301, v)));
        Assert.Equal(new long[] { 7301, SoundClipLibrary.ClipKey(7301, 1), SoundClipLibrary.ClipKey(7301, 2), SoundClipLibrary.ClipKey(7301, 3), 7301 }, Enumerable.Range(0, 5).Select(_ => lib.Pick(7301)).ToArray());
        Assert.Equal(7302, lib.Pick(7302));                                // a type with no model is untouched
        Assert.Equal(4800, output.SampleCount(7301));
    }

    [Fact]
    public void ARenderThatFails_IsReportedNotHidden_AndLeavesTheTypeSilent()
    {
        var output = new NullAudioOutput(); output.Open();
        using var lib = new SoundClipLibrary(() => "/no/such/folder");
        lib.Define(output, 7301, SoundClipLibrary.Source.OfModel("nothing", "nothing"));
        Assert.True(lib.WaitIdle(output));
        Assert.False(output.Has(7301));
        Assert.Contains(lib.Failures, f => f.Type == 7301);
    }

    [Fact]
    public void TheLayer_DefinesModelTypesFromTheirModel_AndEveryOtherTypeFromItsSynth()
    {
        // the shipped catalogue: the single-shot types name a model, the rest do not (R-1064: the sound IS its model, else its Synth sound)
        long[] models = { SoundTkbCatalog.ShotSmall, SoundTkbCatalog.ShotMedium, SoundTkbCatalog.ShotLarge, SoundTkbCatalog.ExplosionSmall, SoundTkbCatalog.ExplosionMedium, SoundTkbCatalog.ExplosionLarge, SoundTkbCatalog.ExplosionHuge,
            SoundTkbCatalog.Burst, SoundTkbCatalog.BurstRifleAk, SoundTkbCatalog.BurstMgM240, SoundTkbCatalog.BurstMgHeavy, SoundTkbCatalog.BurstSmg, SoundTkbCatalog.BurstAutocannon,
            SoundTkbCatalog.WheeledEngine, SoundTkbCatalog.TrackedEngine, SoundTkbCatalog.Rotor, SoundTkbCatalog.Jet, SoundTkbCatalog.WheeledRun, SoundTkbCatalog.TrackedRun, SoundTkbCatalog.RotorRun, SoundTkbCatalog.JetCruise, SoundTkbCatalog.JetFull, SoundTkbCatalog.Crash, SoundTkbCatalog.CrashRubble };
        foreach (var (type, (_, sound)) in SoundTkbCatalog.BuiltIn)
            Assert.Equal(models.Contains(type), sound.Model.Length > 0);
        foreach (var t in models)
            Assert.True(File.Exists(Path.Combine(ModelFixtures.Folder(), SoundTkbCatalog.BuiltIn[t].Sound.Model + ".json")), $"{t}'s model exists");
    }

    [Fact]
    public void TheMixer_PlaysTheModelClipOnceItIsRendered_NullOutputRecordsIt_AndSynthTypesAreUnchanged()
    {
        var output = new NullAudioOutput(); output.Open();
        using var lib = new SoundClipLibrary(() => "", Blip);
        var mixer = new Hrot.UI.Common.Audio.SoundMixer { Models = lib };
        var ear = new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY);
        output.Define(7302, new short[100], 22050);                         // a Synth type, defined at once
        lib.Define(output, 7301, SoundClipLibrary.Source.OfModel("m4", "m4"));
        mixer.Request(7301, System.Numerics.Vector3.Zero, false, 1f, 1f, 5, 0, 0);
        mixer.Request(7302, System.Numerics.Vector3.Zero, false, 1f, 1f, 5, 0, 0);
        mixer.Update(output, 0, ear);
        Assert.DoesNotContain(output.Played, v => v.Clip == 7301);          // the model is not ready: silent
        Assert.Contains(output.Played, v => v.Clip == 7302);
        Assert.True(lib.WaitIdle(output));
        mixer.Request(7301, System.Numerics.Vector3.Zero, false, 1f, 1f, 5, 1, 0);
        mixer.Request(7301, System.Numerics.Vector3.Zero, false, 1f, 1f, 5, 1, 0);
        mixer.Update(output, 1, ear);
        Assert.Equal(new long[] { 7301, SoundClipLibrary.ClipKey(7301, 1) }, output.Played.Where(v => v.Clip != 7302).Select(v => v.Clip).ToArray());   // the model clip, then its next variant
    }

    [Fact]
    public void AFrameWithNothingNewToDefine_AllocatesNothing_InPumpAndPick()
    {
        var output = new NullAudioOutput(); output.Open();
        using var lib = new SoundClipLibrary(() => "", Blip);
        lib.Define(output, 7301, SoundClipLibrary.Source.OfModel("m4", "m4"));
        Assert.True(lib.WaitIdle(output));
        for (int i = 0; i < 64; i++) { lib.Pump(output); lib.Pick(7301); lib.Pick(7302); }   // warm
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = 0;
        for (int i = 0; i < 1000; i++) { lib.Pump(output); sum += lib.Pick(7301) + lib.Pick(7302); }
        long delta = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(sum != 0);
        Assert.Equal(0L, delta);
    }

    // ── the workers (parallel across cores) ───────────────────────────────────────────────────────────────────────────────────

    private sealed class CaptureOutput : IAudioOutput
    {
        public readonly Dictionary<long, short[]> Clips = new();
        public bool Open() => true;
        public bool IsOpen => true;
        public void Define(long clip, short[] samples, int sampleRate) => Clips[clip] = samples;
        public bool DefineFile(long clip, string path) => false;
        public bool Has(long clip) => Clips.ContainsKey(clip);
        public int Play(long clip, float gain, float pan, float pitch) => -1;
        public int Loop(long clip, float gain, float pan, float pitch) => -1;
        public void Set(int voice, float gain, float pan, float pitch) { }
        public bool IsPlaying(int voice) => false;
        public void Stop(int voice) { }
        public void StopAll() { }
        public void Tick() { }
        public float MasterVolume { get; set; } = 1f;
        public void Dispose() { }
    }

    [Fact]
    public void TheWorkersShareTheJobs_AndTheClipsAreTheSameAsOneThreadRenders()
    {
        var one = new CaptureOutput(); var many = new CaptureOutput();
        string da = ModelFixtures.FreshAudioFolder("single_rifle_m4", "single_pistol"), db = ModelFixtures.FreshAudioFolder("single_rifle_m4", "single_pistol");
        using (var a = new SoundClipLibrary(() => da) { Workers = 1 })
        using (var b = new SoundClipLibrary(() => db) { Workers = 3 })
        {
            long t = 1;
            foreach (var m in new[] { "single_rifle_m4", "single_pistol" }) { a.Define(one, t, SoundClipLibrary.Source.OfModel(m, m)); b.Define(many, t, SoundClipLibrary.Source.OfModel(m, m)); t++; }
            Assert.True(a.WaitIdle(one) && b.WaitIdle(many));
        }
        Assert.Equal(8, many.Clips.Count);
        foreach (var kv in one.Clips) Assert.Equal(kv.Value, many.Clips[kv.Key]);   // same seeds, same samples, whatever thread rendered them
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), "single_pistol.json"));
        Assert.Equal(ModelRenderer.Pcm16(ModelRenderer.Single(dto, 3)), many.Clips[SoundClipLibrary.ClipKey(2, 2)]);   // variant 2 = seed 3
    }

    [Fact]
    public void SeveralModelsAndVariants_RenderOnMoreThanOneThread_AtOnce()
    {
        var ids = new System.Collections.Concurrent.ConcurrentDictionary<int, bool>();
        var output = new CaptureOutput();
        using var lib = new SoundClipLibrary(() => "", (m, s) => { ids[Environment.CurrentManagedThreadId] = true; System.Threading.Thread.Sleep(30); return Blip(m, s); }) { Workers = 3 };
        for (int i = 0; i < 4; i++) lib.Define(output, 100 + i, SoundClipLibrary.Source.OfModel("m" + i, "m" + i));
        Assert.True(lib.WaitIdle(output));
        Assert.True(ids.Count > 1, $"{ids.Count} render thread(s)");
        Assert.Equal(16, output.Clips.Count);
    }

    // ── the clip files (R-1065): the generated file IS the cache ────────────────────────────────────────────────────────────────

    private sealed class FileRig : IDisposable
    {
        public readonly string Folder = ModelFixtures.FreshAudioFolder("single_rifle_m4", "single_pistol");
        public (CaptureOutput Out, int Rendered, int Loaded, SoundClipLibrary Lib) Start(int rendererVersion = ModelRenderer.RendererVersion, int synthVersion = SoundSynthesizer.SynthVersion, bool synth = false)
        {
            var o = new CaptureOutput();
            var lib = new SoundClipLibrary(() => Folder) { RendererVersion = rendererVersion, SynthVersion = synthVersion };
            lib.Define(o, 1, SoundClipLibrary.Source.OfModel("rifle", "single_rifle_m4"));
            lib.Define(o, 2, SoundClipLibrary.Source.OfModel("pistol", "single_pistol"));
            if (synth) lib.Define(o, 3, SoundClipLibrary.Source.OfSynth("Sound_reload", "Reload", () => SoundSynthesizer.Make(SoundSynth.Reload)));
            Assert.True(lib.WaitIdle(o));
            lib.Dispose();
            return (o, lib.Rendered, lib.Loaded, lib);
        }
        public string File_(string name) => Path.Combine(Folder, name);
        public void Dispose() { try { Directory.Delete(Folder, true); } catch (IOException) { } }
    }

    [Fact]
    public void ColdStart_WritesTheWavFilesAndTheirKeys_WarmStart_RendersNothing_AndTheClipsAreTheSame()
    {
        using var rig = new FileRig();
        var (cold, r1, l1, _) = rig.Start(synth: true);
        Assert.Equal((9, 0), (r1, l1));                                    // 2 models × 4 variants + 1 synth sound rendered
        foreach (var f in new[] { "rifle_v1", "rifle_v4", "pistol_v2", "Sound_reload" })
        {
            Assert.True(File.Exists(rig.File_(f + ".wav")), f);
            Assert.StartsWith(f.StartsWith("Sound") ? "synth s" : "model ", File.ReadAllText(rig.File_(f + ".wav.key")));
        }
        Assert.Empty(Directory.GetFiles(rig.Folder, "*.tmp"));
        var (warm, r2, l2, _) = rig.Start(synth: true);
        Assert.Equal((0, 9), (r2, l2));                                    // warm: everything read from the files, nothing rendered
        foreach (var kv in cold.Clips) Assert.Equal(kv.Value, warm.Clips[kv.Key]);
        Assert.Equal(ModelRenderer.SampleRate, WavRate(rig.File_("rifle_v1.wav")));
        Assert.Equal(SoundSynthesizer.SampleRate, WavRate(rig.File_("Sound_reload.wav")));
    }

    private static int WavRate(string path) => BitConverter.ToInt32(File.ReadAllBytes(path), 24);

    [Fact]
    public void AChangedModelJson_RendersThatModelAgain_AndNoOtherOne()
    {
        using var rig = new FileRig();
        rig.Start();
        string json = Path.Combine(rig.Folder, "models", "single_rifle_m4.json");
        File.WriteAllText(json, File.ReadAllText(json).Replace("\"crest_db\":13.3", "\"crest_db\":12.0"));
        Assert.Contains("\"crest_db\":12.0", File.ReadAllText(json));
        var (_, rendered, loaded, _) = rig.Start();
        Assert.Equal((4, 4), (rendered, loaded));                          // the M4 again, the pistol from its files
    }

    [Fact]
    public void ABumpedRendererVersion_RendersEveryModelAgain_AndABumpedSynthVersionEverySynthSound()
    {
        using var rig = new FileRig();
        rig.Start(synth: true);
        var (_, r1, l1, _) = rig.Start(rendererVersion: ModelRenderer.RendererVersion + 1, synth: true);
        Assert.Equal((8, 1), (r1, l1));                                    // both models re-rendered; the synth sound untouched
        var (_, r2, l2, _) = rig.Start(rendererVersion: ModelRenderer.RendererVersion + 1, synthVersion: SoundSynthesizer.SynthVersion + 1, synth: true);
        Assert.Equal((1, 8), (r2, l2));                                    // now only the synth sound
    }

    [Fact]
    public void AHandPlacedWavWithoutAKey_IsLoadedAsIs_NeverOverwritten_NorRenderedAgain()
    {
        using var rig = new FileRig();
        var mine = Enumerable.Range(0, 2000).Select(i => (short)(8000 * Math.Sin(i * 0.1))).ToArray();
        byte[] wav = SoundSynthesizer.Wav(mine, 44100);
        File.WriteAllBytes(rig.File_("rifle_v2.wav"), wav);                // a person's file for ONE variant, no .key beside it
        File.WriteAllBytes(rig.File_("pistol.wav"), wav);                  // and one recording that replaces a whole model sound
        var (o, rendered, loaded, _) = rig.Start();
        Assert.Equal(wav, File.ReadAllBytes(rig.File_("rifle_v2.wav")));
        Assert.Equal(wav, File.ReadAllBytes(rig.File_("pistol.wav")));
        Assert.False(File.Exists(rig.File_("rifle_v2.wav.key")) || File.Exists(rig.File_("pistol.wav.key")));
        Assert.Equal(mine, o.Clips[SoundClipLibrary.ClipKey(1, 1)]);       // variant 2 of the rifle is the person's samples
        Assert.Equal(mine, o.Clips[2]);                                    // the pistol is that one recording …
        Assert.False(o.Clips.ContainsKey(SoundClipLibrary.ClipKey(2, 1))); // … and has no rendered variants
        Assert.Equal((3, 2), (rendered, loaded));                          // the rifle's other 3 variants rendered; the two hand-placed files loaded
    }

    [Fact]
    public void ACorruptKeyedWav_IsRenderedAgain_ACorruptHandPlacedOne_IsLeftAlone()
    {
        using var rig = new FileRig();
        var (first, _, _, _) = rig.Start();
        File.WriteAllBytes(rig.File_("rifle_v1.wav"), File.ReadAllBytes(rig.File_("rifle_v1.wav")).Take(100).ToArray());   // short, keyed
        File.WriteAllBytes(rig.File_("rifle_v2.wav"), new byte[] { 1, 2, 3 });                                             // not a WAV, keyed
        File.WriteAllBytes(rig.File_("pistol_v1.wav"), new byte[] { 9, 9, 9 });                                            // not a WAV …
        File.Delete(rig.File_("pistol_v1.wav.key"));                                                                       // … and a person's (no key)
        var (second, rendered, loaded, _) = rig.Start();
        Assert.Equal(2, rendered);                                          // the two damaged keyed files
        Assert.Equal(first.Clips[1], second.Clips[1]);                      // re-rendered = the same clip as before, not the damaged file
        Assert.Equal(new byte[] { 9, 9, 9 }, File.ReadAllBytes(rig.File_("pistol_v1.wav")));   // never overwritten
        Assert.False(second.Clips.ContainsKey(2));                          // and, unreadable, silent
        Assert.Equal(6, loaded);
    }

    [Fact]
    public void TheLayer_WritesEveryBuiltInAnimalAndVoiceSound_AsANamedWav_WithUniqueNames()
    {
        Assert.Equal("Sound_shot_small", AudioLayer.FileNameOf("Sound: shot small"));
        Assert.Equal("Voice_X_Contact_left", AudioLayer.FileNameOf("Voice: X Contact left!"));
        string dir = ModelFixtures.AudioFolder();
        var (world, tkb) = AudioTests.World();
        var layer = new AudioLayer(() => world, () => tkb, () => AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero), () => new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY), () => new NullAudioOutput(), audioFolder: () => dir);
        layer.Update(0.016f);
        Assert.True(layer.Models.WaitIdle(layer.Output!));
        Assert.Empty(layer.Models.Failures);
        var wavs = Directory.GetFiles(dir, "*.wav");
        int modelFiles = SoundTkbCatalog.BuiltIn.Values.Where(b => b.Sound.Model.Length > 0).Sum(b => SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), b.Sound.Model + ".json")).Kind == "auto" ? ModelRenderer.AutoRounds + 1 : SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), b.Sound.Model + ".json")).Kind == "single" ? SoundClipLibrary.Variants : 1);
        int animalFiles = Hrot.Core.Tkb.AnimalSoundCatalog.All().Sum(a => Hrot.Core.Tkb.AnimalSoundCatalog.ModelOf(a.Species, a.Line) is { Length: > 0 } m ? SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), m + ".json")).Calls.Length : 1);   // PM-D: a voice model = one file per call
        int expected = SoundTkbCatalog.BuiltIn.Values.Count(b => b.Sound.Model.Length == 0) + modelFiles + animalFiles + Hrot.Core.Tkb.VoiceTkbCatalog.All.Count;   // a single model: 4 variant files; an automatic one: 6 rounds + a tail
        Assert.Equal(expected, wavs.Length);
        Assert.Equal(wavs.Length, Directory.GetFiles(dir, "*.wav.key").Length);
        Assert.Equal(wavs.Length, wavs.Select(Path.GetFileName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void ColdVersusWarmStart_IsMeasured_ForEveryClipTheLayerMakes()
    {
        string dir = ModelFixtures.FreshAudioFolder();   // models/ exists, empty
        foreach (var f in Directory.GetFiles(ModelFixtures.Folder(), "*.json")) File.Copy(f, Path.Combine(dir, "models", Path.GetFileName(f)));
        try
        {
            double Start(out int rendered, out int loaded, out int files)
            {
                var (world, tkb) = AudioTests.World();
                var layer = new AudioLayer(() => world, () => tkb, () => AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero), () => new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY), () => new NullAudioOutput(), audioFolder: () => dir);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                layer.Update(0.016f);
                Assert.True(layer.Models.WaitIdle(layer.Output!, 600000));
                sw.Stop();
                rendered = layer.Models.Rendered; loaded = layer.Models.Loaded; files = Directory.GetFiles(dir, "*.wav").Length;
                layer.Models.Dispose();
                return sw.Elapsed.TotalMilliseconds;
            }
            double cold = Start(out int r1, out int l1, out int f1), warm = Start(out int r2, out int l2, out int f2);
            _out.WriteLine($"START (this build is {(IsDebug ? "Debug" : "Release")}, {Environment.ProcessorCount} cores, {SoundClipLibrary_Workers} workers): COLD {cold:0} ms rendering {r1} clips, writing {f1} files; WARM {warm:0} ms loading {l2} files, rendering {r2}; {new FileInfo(Directory.GetFiles(dir, "*.wav")[0]).Directory!.GetFiles("*.wav").Sum(x => x.Length) / 1048576.0:0.0} MB on disk");
            Assert.Equal(0, r2);
            Assert.Equal(f1, l2);
        }
        finally { try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    private static int SoundClipLibrary_Workers => Math.Max(1, Environment.ProcessorCount - 1);
#if DEBUG
    private const bool IsDebug = true;
#else
    private const bool IsDebug = false;
#endif

    // ── automatic fire (PM-B, PM-5, PM-9) ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The playback's own picture of a burst: <paramref name="rounds"/> round clips one spacing apart, the tail where the layer starts it (twice the spacing after the last round) — mixed, peak 0.89.</summary>
    private static double[] AssembleBurst(SoundModelDto dto, int rounds, int salt)
    {
        int w = dto.W, sr = ModelRenderer.SampleRate;
        var tail = ModelRenderer.AutoTail(dto, salt + 1);
        int tailAt = (rounds - 1) * w * sr / 1000 + 2 * w * sr / 1000;
        var mix = new double[tailAt + tail.Length];
        for (int k = 0; k < rounds; k++)
        {
            var r = ModelRenderer.AutoRound(dto, salt * rounds + k + 1);
            int at = k * w * sr / 1000;
            for (int i = 0; i < r.Length && at + i < mix.Length; i++) mix[at + i] += r[i];
        }
        for (int i = 0; i < tail.Length; i++) mix[tailAt + i] += tail[i];
        double peak = mix.Max(Math.Abs);
        for (int i = 0; i < mix.Length; i++) mix[i] = mix[i] / peak * 0.89;
        return mix;
    }

    [Fact]
    public void AutoMg_BandLevels_MatchThePythonReference_WithinThreeDbMedian_AndTheLengthWithinFivePercent()
    {
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), "auto_mg_m240.json"));
        var g = LoadGolden("auto_mg_m240");
        var ps = new List<double[][]>(); var lengths = new List<int>();
        for (int s = 0; s < 12; s++) { var y = AssembleBurst(dto, 8, s); lengths.Add(y.Length); ps.Add(ModelDsp.BandPower(y, ModelDsp.SampleRate)); }
        int n = ps.Min(p => p.Length);
        var db = new double[n][];
        for (int f = 0; f < n; f++) { db[f] = new double[ModelDsp.BandCount]; for (int b = 0; b < ModelDsp.BandCount; b++) db[f][b] = 10 * Math.Log10(ps.Average(p => p[f][b]) + 1e-12); }
        var diffs = MedianDiffPerBand(db, g.PowerDb);
        _out.WriteLine($"auto_mg_m240: median |Δ| per band (dB) = {string.Join(' ', diffs.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}; length {(int)lengths.Average()} vs {g.Samples}");
        Assert.All(diffs, d => Assert.InRange(d, 0.0, 3.0));
        Assert.InRange(lengths.Average() / g.Samples, 0.95, 1.05);
    }

    [Fact]
    public void TheAutoModels_AreRendered_AsSixRoundsAndATail_OnTheSharedScale()
    {
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), "auto_rifle_m4.json"));
        Assert.Null(dto.Unsupported);
        var r1 = ModelRenderer.AutoRound(dto, 1); var r2 = ModelRenderer.AutoRound(dto, 2); var tail = ModelRenderer.AutoTail(dto, 1);
        Assert.Equal(r1, ModelRenderer.AutoRound(dto, 1));
        Assert.NotEqual(r1, r2);
        Assert.Equal((dto.W + 40) * 48, r1.Length);                                // a round is one spacing and its decay
        Assert.InRange(r1.Max(Math.Abs), 0.7, 1.0);
        Assert.True(tail.Max(Math.Abs) < r1.Max(Math.Abs) * 0.5, "the tail is far below the round");
        Assert.NotEmpty(tail);
        var mg = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), "auto_mg_m240.json"));
        Assert.True(ModelRenderer.AutoTail(mg, 1).Length > 48 * 100, "an MG's tail is the decay after its rounds (over 100 ms)");
    }

    private static (AudioLayer Layer, NullAudioOutput Out, Fdp.Core.EntityRepository World, Fdp.Core.Entity[] Guns) Gunnery(int guns)
    {
        var (world, tkb) = AudioTests.World();
        var me = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero);
        var shooters = Enumerable.Range(0, guns).Select(i => AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, new System.Numerics.Vector3(20f + 5 * i, 0f, 0f))).ToArray();
        var layer = new AudioLayer(() => world, () => tkb, () => me, () => new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY), () => new NullAudioOutput { OneShotTicks = 100000 });
        layer.Update(0.016f);
        var output = (NullAudioOutput)layer.Output!;
        Assert.True(layer.Models.WaitIdle(output), "the sounds were made");
        layer.Update(0.016f);
        return (layer, output, world, shooters);
    }

    private static void FireAuto(Fdp.Core.EntityRepository world, Fdp.Core.Entity shooter) =>
        SoundEvents.Of(world)!.Add(new SoundEvents.Shot(shooter, 0, System.Numerics.Vector3.UnitX * 20f, 0, 25f, true, 0));

    private static bool IsRound(NullAudioOutput.Voice v) => SoundClipLibrary.TypeOf(v.Clip) == SoundTkbCatalog.Burst && v.Clip != SoundClipLibrary.TailKey(SoundTkbCatalog.Burst);
    private static bool IsTail(NullAudioOutput.Voice v) => v.Clip == SoundClipLibrary.TailKey(SoundTkbCatalog.Burst);

    [Fact]
    public void TenShotEvents_PlayTenRounds_AndOneTailAfterTheGap()
    {
        var (layer, output, world, guns) = Gunnery(1);
        Assert.True(layer.Models.SpacingOf(SoundTkbCatalog.Burst) > 0f, "the burst sound is a model with a spacing");
        for (int k = 0; k < 10; k++) { FireAuto(world, guns[0]); layer.Update(0.12f); }
        layer.Update(0.1f);                                                 // the last round's sound is still travelling (20 m: 58 ms)
        Assert.Equal(10, output.Played.Count(IsRound));
        Assert.Empty(output.Played.Where(IsTail));                          // still firing: no tail
        Assert.True(output.Played.Where(IsRound).Select(v => v.Clip).Distinct().Count() > 1, "the round variants take turns");
        for (int k = 0; k < 8; k++) layer.Update(0.12f);                    // the gap: the rounds stop
        Assert.Equal(1, output.Played.Count(IsTail));                       // ONE tail …
        for (int k = 0; k < 8; k++) layer.Update(0.12f);
        Assert.Equal(1, output.Played.Count(IsTail));                       // … and never again
        Assert.Equal(10, output.Played.Count(IsRound));
        FireAuto(world, guns[0]); layer.Update(0.12f);                      // firing again starts rounds again, and a new tail later
        for (int k = 0; k < 8; k++) layer.Update(0.12f);
        Assert.Equal((11, 2), (output.Played.Count(IsRound), output.Played.Count(IsTail)));
    }

    [Fact]
    public void ThreeMachineGuns_KeepAtMostThreeRoundVoices_OnePerShooter()
    {
        var (layer, output, world, guns) = Gunnery(3);
        int most = 0;
        for (int k = 0; k < 30; k++)
        {
            foreach (var g in guns) FireAuto(world, g);
            layer.Update(0.12f);
            most = Math.Max(most, output.Played.Count(v => IsRound(v) && v.Playing));
        }
        layer.Update(0.1f);
        Assert.Equal(90, output.Played.Count(IsRound));                     // every round was played …
        Assert.InRange(most, 1, 3);                                         // … on at most one voice per gun (PM-9)
    }

    [Fact]
    public void AutomaticFire_AllocatesNothingBeyondAPlainShot_RoundsAndTailsIncluded()
    {
        var (layer, _, world, guns) = Gunnery(3);
        var quiet = new CaptureOutput();
        var ear = new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY);
        double now = 100;
        // bursts of 3 frames from each gun, then 7 frames of silence (the tail is requested in them): the rounds AND the tails are in the measurement
        long Frames(int bursts, bool auto)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int c = 0; c < bursts; c++)
                for (int i = 0; i < 10; i++)
                {
                    now += 0.12;
                    if (i < 3) foreach (var g in guns) SoundEvents.Of(world)!.Add(new SoundEvents.Shot(g, 0, System.Numerics.Vector3.UnitX * 20f, 0, 25f, auto, 0));
                    layer.Sources.Collect(world, Fdp.Core.Entity.Null, ear, now, 0.12f, quiet);
                    layer.Mixer.Clear(quiet);                               // no voice is started: only what the SOURCES allocate is measured
                }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Frames(40, false); Frames(40, true);                                // warm: the lists and dictionaries have their size
        long auto = Frames(60, true), plain = Frames(60, false);
        Assert.True(auto <= plain, $"automatic fire allocated {auto - plain} bytes more than plain shots over 60 bursts of 3 guns");
    }

    // ── engines and the jet (PM-C, PM-6, PM-7) ───────────────────────────────────────────────────────────────────────────────

    private static double[] LoopOf(string model, int seed = 1) => ModelRenderer.EngineLoop(SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), model + ".json")), seed);

    [Fact]
    public void EngineHeliRun_BandLevels_MatchThePythonReference_WithinThreeDbMedian()
    {
        var g = LoadGolden("engine_heli_run");
        var ps = new List<double[][]>();
        for (int s = 1; s <= 6; s++) ps.Add(ModelDsp.BandPower(LoopOf("engine_heli_run", s), ModelDsp.SampleRate));
        int n = ps.Min(p => p.Length);
        var db = new double[n][];
        for (int f = 0; f < n; f++) { db[f] = new double[ModelDsp.BandCount]; for (int b = 0; b < ModelDsp.BandCount; b++) db[f][b] = 10 * Math.Log10(ps.Average(p => p[f][b]) + 1e-12); }
        var diffs = MedianDiffPerBand(db, g.PowerDb);
        _out.WriteLine($"engine_heli_run: median |Δ| per band (dB) = {string.Join(' ', diffs.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}");
        Assert.All(diffs, d => Assert.InRange(d, 0.0, 3.0));
    }

    /// <summary>The strongest rate of the broadband level's fluctuation within ±10 % of <paramref name="expectedHz"/> (a Hann-windowed FFT of the 1 kHz level, parabolic peak), and how far it stands above the median of the 3–120 Hz spectrum (dB).</summary>
    private static (double Hz, double AboveMedianDb) Rhythm(double[] x, double expectedHz)
    {
        int ms = ModelDsp.SampleRate / 1000, n = x.Length / ms, size = 8192;
        var re = new double[size]; var im = new double[size];
        var env = new double[n]; double mean = 0;
        for (int i = 0; i < n; i++) { double a = 0; for (int k = 0; k < ms; k++) a += Math.Abs(x[i * ms + k]); env[i] = a / ms; mean += env[i]; }
        mean /= n;
        for (int i = 0; i < n && i < size; i++) re[i] = (env[i] - mean) * (0.5 - 0.5 * Math.Cos(2 * Math.PI * i / n));
        ModelDsp.Fft(re, im);
        double bin = 1000.0 / size; var pw = new double[size / 2];
        for (int k = 0; k < pw.Length; k++) pw[k] = re[k] * re[k] + im[k] * im[k];
        int lo = (int)(expectedHz * 0.9 / bin), hi = (int)(expectedHz * 1.1 / bin), pk = lo;
        for (int k = lo; k <= hi; k++) if (pw[k] > pw[pk]) pk = k;
        double a0 = Math.Log(pw[pk - 1] + 1e-30), a1 = Math.Log(pw[pk] + 1e-30), a2 = Math.Log(pw[pk + 1] + 1e-30);
        double off = 0.5 * (a0 - a2) / (a0 - 2 * a1 + a2);
        var band = new List<double>(); for (int k = (int)(3 / bin); k < (int)(120 / bin); k++) band.Add(pw[k]);
        band.Sort();
        return ((pk + off) * bin, 10 * Math.Log10(pw[pk] / band[band.Count / 2]));
    }

    [Theory]
    [InlineData("engine_heli_run")]
    [InlineData("engine_prop_plane")]
    public void TheRhythmOfAnEngine_IsTheModelsWithinTwoPercent_AndStandsOutOfTheNoise(string model)
    {
        var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), model + ".json"));
        Assert.NotNull(dto.Periodic);
        var (hz, above) = Rhythm(LoopOf(model), dto.Periodic!.F);
        _out.WriteLine($"{model}: rhythm {hz:0.00} Hz vs the model's {dto.Periodic.F:0.00} Hz, {above:0.0} dB above the median");
        Assert.InRange(Math.Abs(hz - dto.Periodic.F) / dto.Periodic.F, 0.0, 0.02);
        Assert.True(above > 10, $"the rhythm is {above:0.0} dB above the median of the modulation spectrum");
    }

    private static double WindowDb(double[] x, int from, int len) { double s = 0; for (int i = from; i < from + len; i++) s += x[i] * x[i]; return 10 * Math.Log10(s / len + 1e-20); }

    [Theory]
    [InlineData("engine_heli_run")]
    [InlineData("engine_tank_idle")]
    [InlineData("engine_car_run")]
    [InlineData("jet_idle")]
    [InlineData("jet_cruise")]
    [InlineData("jet_full")]
    public void ALoop_HasNoStepOfMoreThanOneDbAtTheWrap(string model)
    {
        var y = LoopOf(model);
        Assert.Equal(ModelRenderer.LoopSeconds * ModelRenderer.SampleRate, y.Length);
        Assert.InRange(y.Max(Math.Abs), 0.88, 0.90);
        int w = ModelRenderer.SampleRate / 5;                                  // 200 ms either side of the wrap
        double step = Math.Abs(WindowDb(y, y.Length - w, w) - WindowDb(y, 0, w));
        // and no click: the first and last samples are as close as two neighbouring samples are
        double neighbour = Enumerable.Range(1, 2000).Select(i => Math.Abs(y[i] - y[i - 1])).Max();
        _out.WriteLine($"{model}: level step at the wrap {step:0.00} dB, sample step {Math.Abs(y[0] - y[^1]):0.000} (largest neighbouring step in the first 2000 samples {neighbour:0.000})");
        Assert.True(step <= 1.0, $"{model}: the wrap steps {step:0.00} dB");
        Assert.True(Math.Abs(y[0] - y[^1]) <= Math.Max(neighbour * 3, 0.05), $"{model}: a click at the wrap");
    }

    [Fact]
    public void TheLayers_AreCrossFadedByTheSpeedShare_WithEqualPower_AnEngineIdleThenRun_AJetIdleCruiseFull()
    {
        Assert.Equal(new[] { SoundTkbCatalog.TrackedEngine, SoundTkbCatalog.TrackedRun }, SoundTkbCatalog.LayersOf(SoundTkbCatalog.TrackedEngine));
        Assert.Equal(new[] { SoundTkbCatalog.Jet, SoundTkbCatalog.JetCruise, SoundTkbCatalog.JetFull }, SoundTkbCatalog.LayersOf(SoundTkbCatalog.Jet));
        Assert.Null(SoundTkbCatalog.LayersOf(SoundTkbCatalog.Footsteps));
        foreach (int layers in new[] { 2, 3 })
            for (float level = 0f; level <= 1.0001f; level += 0.05f)
            {
                double power = Enumerable.Range(0, layers).Sum(i => Math.Pow(SoundTkbCatalog.LayerWeight(layers, i, level), 2));
                Assert.InRange(power, 0.999, 1.001);                           // equal power: the mix does not dip between two loops
            }
        Assert.Equal((1f, 0f), (SoundTkbCatalog.LayerWeight(2, 0, 0f), SoundTkbCatalog.LayerWeight(2, 1, 0f)));
        Assert.Equal((0f, 1f), (SoundTkbCatalog.LayerWeight(2, 0, 1f), SoundTkbCatalog.LayerWeight(2, 1, 1f)));
        Assert.Equal((0f, 1f, 0f), (SoundTkbCatalog.LayerWeight(3, 0, 0.5f), SoundTkbCatalog.LayerWeight(3, 1, 0.5f), SoundTkbCatalog.LayerWeight(3, 2, 0.5f)));   // the jet at half speed is its cruise loop
        Assert.True(SoundTkbCatalog.LayerWeight(3, 0, 0.25f) > 0f && SoundTkbCatalog.LayerWeight(3, 2, 0.25f) == 0f);
    }

    [Fact]
    public void AMover_HoldsItsIdleAndRunLoopsTogether_TheIdleLoudAtACrawl_TheRunLoudFlatOut()
    {
        var (world, tkb) = AudioTests.World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var me = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero);
        var tank = AudioTests.Unit(world, TkbEntityTypes.Tank_T72, new System.Numerics.Vector3(-60f, 0f, 0f));
        world.AddComponent(tank, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        var (layer, output) = AudioTests.Listening(world, tkb, me);
        float Gain(long clip) => output.Looping.Where(v => v.Clip == clip).Select(v => v.Gain).DefaultIfEmpty(0f).Max();
        for (int i = 0; i < 40; i++) { AudioTests.Move(world, tank, new System.Numerics.Vector3(0.016f, 0f, 0f)); layer.Update(0.016f); }   // 1 m/s
        float idleSlow = Gain(SoundTkbCatalog.TrackedEngine), runSlow = Gain(SoundTkbCatalog.TrackedRun);
        for (int i = 0; i < 40; i++) { AudioTests.Move(world, tank, new System.Numerics.Vector3(0.16f, 0f, 0f)); layer.Update(0.016f); }    // 10 m/s
        float idleFast = Gain(SoundTkbCatalog.TrackedEngine), runFast = Gain(SoundTkbCatalog.TrackedRun);
        _out.WriteLine($"tracked: 1 m/s idle {idleSlow:0.000} run {runSlow:0.000}; 10 m/s idle {idleFast:0.000} run {runFast:0.000}");
        Assert.True(idleSlow > runSlow && runSlow > 0f, "at a crawl the idle loop dominates, the run loop is just coming in");
        Assert.True(runFast > idleFast * 5f, "flat out the run loop dominates");
        Assert.True(idleFast < idleSlow && runFast > runSlow);
        Assert.Equal(2, output.Looping.Count(v => v.Clip is SoundTkbCatalog.TrackedEngine or SoundTkbCatalog.TrackedRun));   // one voice per layer
    }

    private sealed class QuietOutput : IAudioOutput
    {
        private int _next = 1;
        public bool Open() => true;
        public bool IsOpen => true;
        public void Define(long clip, short[] samples, int sampleRate) { }
        public bool DefineFile(long clip, string path) => false;
        public bool Has(long clip) => true;
        public int Play(long clip, float gain, float pan, float pitch) => _next++;
        public int Loop(long clip, float gain, float pan, float pitch) => _next++;
        public void Set(int voice, float gain, float pan, float pitch) { }
        public bool IsPlaying(int voice) => true;
        public void Stop(int voice) { }
        public void StopAll() { }
        public void Tick() { }
        public float MasterVolume { get; set; } = 1f;
        public void Dispose() { }
    }

    [Fact]
    public void AMovingEngine_AllocatesNothingInASteadyFrame()
    {
        var (world, tkb) = AudioTests.World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var me = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero);
        var tank = AudioTests.Unit(world, TkbEntityTypes.Tank_T72, new System.Numerics.Vector3(-60f, 0f, 0f));
        world.AddComponent(tank, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        var sources = new SoundSources(() => tkb, new SoundMixer());
        var quiet = new QuietOutput();
        var ear = new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY);
        SoundEvents.Listen(world);
        double now = 0;
        long Frames(int n, bool move)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < n; i++)
            {
                now += 0.016;
                if (move) AudioTests.Move(world, tank, new System.Numerics.Vector3((i / 60) % 2 == 0 ? 0.16f : -0.16f, 0f, 0f));   // 10 m/s, back and forth
                sources.Collect(world, Fdp.Core.Entity.Null, ear, now, 0.016f, quiet);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Frames(300, true);                                                       // warm: the searches, dictionaries and loops have their size
        long moving = Frames(600, true);
        Assert.True(sources.MoversHeard > 0, "the tank's engine is held");
        long idleFrames = Frames(600, false);
        _out.WriteLine($"600 frames with a moving tank: {moving} B; standing: {idleFrames} B");
        Assert.True(moving == 0L, $"{moving} bytes over 600 frames of a moving engine ({idleFrames} standing)");
    }

    [Fact]
    public void EveryShippedEngineAndJetModel_Renders_AsASixSecondLoop()
    {
        foreach (var name in new[] { "engine_car_idle", "engine_car_run", "engine_tank_idle", "engine_tank_run", "engine_heli_idle", "engine_heli_run", "engine_truck_idle", "engine_truck_run", "engine_prop_plane", "rubble_rattle_1", "engine_fire_crackle", "jet_idle", "jet_cruise", "jet_full" })
        {
            var dto = SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), name + ".json"));
            Assert.Null(dto.Unsupported);
            var y = ModelRenderer.EngineLoop(dto, 1);
            Assert.Equal(ModelRenderer.LoopSeconds * ModelRenderer.SampleRate, y.Length);
            Assert.All(y, v => Assert.True(double.IsFinite(v), name));
            Assert.Equal(y, ModelRenderer.EngineLoop(dto, 1));                   // deterministic per seed
        }
    }

    // ── the hot path: a steady frame of the whole layer (R-2084) ──────────────────────────────────────────────────────────────

    /// <summary>An output that allocates nothing and lets one-shots end (odd ids live 60 plays; loops, even ids, never) — so the mixer's own steady-state work is what a rail measures.</summary>
    private sealed class LiveOutput : IAudioOutput
    {
        private int _next = 2;
        public bool Open() => true;
        public bool IsOpen => true;
        public void Define(long clip, short[] samples, int sampleRate) { }
        public bool DefineFile(long clip, string path) => false;
        public bool Has(long clip) => true;
        public int Play(long clip, float gain, float pan, float pitch) { _next += 2; return _next - 1; }
        public int Loop(long clip, float gain, float pan, float pitch) { _next += 2; return _next; }
        public void Set(int voice, float gain, float pan, float pitch) { }
        public bool IsPlaying(int voice) => voice % 2 == 0 || _next - voice < 120;
        public void Stop(int voice) { }
        public void StopAll() { }
        public void Tick() { }
        public float MasterVolume { get; set; } = 1f;
        public void Dispose() { }
    }

    [Fact]
    public void ASteadyFrameOfTheLayer_WithShotsAndEnginesPlaying_AllocatesNothing()
    {
        var (world, tkb) = AudioTests.World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var me = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero);
        var tank = AudioTests.Unit(world, TkbEntityTypes.Tank_T72, new System.Numerics.Vector3(-60f, 0f, 0f));
        world.AddComponent(tank, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        var guns = Enumerable.Range(0, 4).Select(i => AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, new System.Numerics.Vector3(20f + 5 * i, 10f, 0f))).ToArray();
        var layer = new AudioLayer(() => world, () => tkb, () => me, () => new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY), () => new LiveOutput());
        layer.Update(0.016f);
        Assert.True(layer.Models.WaitIdle(layer.Output!), "the sounds were made");
        int frame = 0;
        long Frames(int n)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < n; i++, frame++)
            {
                AudioTests.Move(world, tank, new System.Numerics.Vector3((frame / 60) % 2 == 0 ? 0.16f : -0.16f, 0f, 0f));   // 10 m/s, back and forth
                var ev = SoundEvents.Of(world)!;
                for (int g = 0; g < guns.Length; g++)
                    if (frame % 7 == g) ev.Add(new SoundEvents.Shot(guns[g], 0, System.Numerics.Vector3.UnitX * 25f, 0, 25f, g % 2 == 0, 0));   // two automatic guns, two semi-automatic: rounds, tails, shots
                layer.Update(0.016f);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
        Frames(600);                                                        // warm: pools, lists and dictionaries have their size; the first plays, tails and loops have happened
        long bytes = Frames(900);
        Assert.True(layer.Mixer.Started > 50 && layer.Sources.MoversHeard > 0, $"shots played ({layer.Mixer.Started}) and the engine is held");
        Assert.True(bytes == 0L, $"{bytes} bytes over 900 steady frames of layer.Update (≈ {bytes / 900.0:0.0} per frame)");
    }

    // ── PM-D: the animals' voices ─────────────────────────────────────────────────────────────────────────────────────────

    private static SoundModelDto VoiceDto(string model) => SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), model + ".json"));

    /// <summary>The model's calls one after another with the Python reference's 0.25 s of silence after each (its dump holds the whole concatenation).</summary>
    private static double[] AllCalls(SoundModelDto dto, int seed)
    {
        var all = new List<double>();
        for (int c = 0; c < ModelRenderer.VoiceCalls(dto); c++) { all.AddRange(ModelRenderer.Voice(dto, c, seed)); all.AddRange(new double[12000]); }
        return all.ToArray();
    }

    [Theory]
    [InlineData("voice_dog_big")]
    [InlineData("voice_cow")]
    public void AVoice_BandLevels_MatchThePythonReference_WithinThreeDbMedian(string model)
    {
        var g = LoadGolden(model);
        var dto = VoiceDto(model);
        var ps = new List<double[][]>();
        for (int s = 1; s <= 6; s++) ps.Add(ModelDsp.BandPower(AllCalls(dto, s), ModelDsp.SampleRate));
        int n = ps.Min(p => p.Length);
        var db = new double[n][];
        for (int f = 0; f < n; f++) { db[f] = new double[ModelDsp.BandCount]; for (int b = 0; b < ModelDsp.BandCount; b++) db[f][b] = 10 * Math.Log10(ps.Average(p => p[f][b]) + 1e-12); }
        var diffs = MedianDiffPerBand(db, g.PowerDb);
        _out.WriteLine($"{model}: median |Δ| per band (dB) = {string.Join(' ', diffs.Select(x => x.ToString("0.0", CultureInfo.InvariantCulture)))}; {n} frames vs {g.PowerDb.Length}");
        Assert.NotEmpty(diffs);
        Assert.All(diffs, d => Assert.InRange(d, 0.0, 3.0));
        Assert.InRange((double)n / g.PowerDb.Length, 0.97, 1.03);
    }

    /// <summary>The pitch of a rendered call per 10 ms frame, from the autocorrelation of 40 ms of the 48 kHz clip (0 = unvoiced / not found).</summary>
    private static double[] MeasuredF0(double[] y, int frames)
    {
        var f = new double[frames]; const int Sr = ModelDsp.SampleRate, Win = 1920;
        for (int i = 0; i < frames; i++)
        {
            int centre = (i * 160 + 240) * 3, start = centre - Win / 2;
            if (start < 0 || start + Win > y.Length) continue;
            int lo = Sr / 1000, hi = Sr / 60; double best = 0; int bl = 0; double r0 = 0;
            for (int k = 0; k < Win; k++) r0 += y[start + k] * y[start + k];
            if (r0 < 1e-9) continue;
            int top = Math.Min(hi, Win - 201);
            var rr = new double[top + 2];
            for (int lag = lo; lag <= top; lag++)
            {
                double r = 0; for (int k = 0; k + lag < Win; k++) r += y[start + k] * y[start + k + lag];
                rr[lag] = r * Win / (Win - lag);
                if (rr[lag] > best) best = rr[lag];
            }
            // the SHORTEST lag whose peak is within 15 % of the best (the first period, never its multiples)
            for (int lag = lo + 1; lag < top; lag++)
                if (rr[lag] >= 0.85 * best && rr[lag] >= rr[lag - 1] && rr[lag] >= rr[lag + 1]) { bl = lag; break; }
            if (bl > 0 && best > 0.3 * r0) f[i] = (double)Sr / bl;
        }
        return f;
    }

    [Theory]
    [InlineData("voice_cow", 0)]
    [InlineData("voice_dog_big", 0)]
    public void AVoice_FollowsItsModelsPitchContour_WithinFivePercent(string model, int call)
    {
        var dto = VoiceDto(model);
        var frames = dto.Calls[call];
        var errs = new List<double>(); int voiced = 0, found = 0;
        for (int seed = 1; seed <= 3; seed++)
        {
            var y = ModelRenderer.Voice(dto, call, seed);
            var f = MeasuredF0(y, frames.Length);
            for (int i = 4; i < frames.Length - 4; i++)
            {
                // the frames the model itself calls clearly voiced and loud enough to have a pitch
                if (frames[i].V < 0.8 || frames[i].F0 <= 0 || frames[i].L < frames.Max(x => x.L) - 25) continue;
                // ... and where the contour is steady: the analysis of a bark jumps by an octave between frames (112 → 516 Hz in two), which no autocorrelation of the output can follow
                if (Math.Abs(frames[i - 1].F0 / frames[i].F0 - 1) > 0.1 || Math.Abs(frames[i + 1].F0 / frames[i].F0 - 1) > 0.1) continue;
                voiced++;
                if (f[i] <= 0) continue;
                found++; errs.Add(Math.Abs(f[i] - frames[i].F0) / frames[i].F0);
            }
        }
        errs.Sort();
        double median = errs[errs.Count / 2];
        _out.WriteLine($"{model} call {call}: {voiced} voiced frames, {found} with a measured pitch; median |Δf0|/f0 {median * 100:0.0} %, 80th percentile {errs[errs.Count * 4 / 5] * 100:0.0} %");
        Assert.True(found > voiced * 0.6, "the pitch is measurable in most voiced frames");
        Assert.True(median < 0.05, $"median pitch error {median * 100:0.0} %");
        Assert.True(errs[errs.Count * 4 / 5] < 0.05, "four frames in five within 5 %");
    }

    [Fact]
    public void AVoiceModel_IsOneClipPerCall_DeterministicPerSeed_AndTheCallsDiffer()
    {
        var dto = VoiceDto("voice_dog_big");
        Assert.Equal(3, ModelRenderer.VoiceCalls(dto));
        Assert.Equal(ModelRenderer.Voice(dto, 0, 1), ModelRenderer.Voice(dto, 0, 1));
        Assert.NotEqual(ModelRenderer.Voice(dto, 0, 1), ModelRenderer.Voice(dto, 0, 2));
        Assert.NotEqual(ModelRenderer.Voice(dto, 0, 1).Length, ModelRenderer.Voice(dto, 1, 1).Length);
        foreach (var model in new[] { "voice_cow", "voice_crow", "voice_dog_big", "voice_dog_small", "voice_duck", "voice_goose", "voice_pig_grunt", "voice_pig_squeal", "voice_raven", "voice_rooster" })
        {
            var d = VoiceDto(model);
            for (int c = 0; c < ModelRenderer.VoiceCalls(d); c++)
            {
                var y = ModelRenderer.Voice(d, c, 1);
                double peak = y.Max(Math.Abs);
                Assert.InRange(peak, 0.7, 0.95);
                Assert.True(y.Length > 4800 && y.Length < 48000 * 4, $"{model} call {c}: {y.Length} samples");
                Assert.All(y, v => Assert.False(double.IsNaN(v)));
            }
        }
    }

    [Fact]
    public void TheAnimalCalls_AreTheirSpeciesModel_AndASpeciesWithoutOneKeepsItsSynthSound()
    {
        string Model(Fdp.Toolkit.Animals.AnimalSpecies sp, int line) => Hrot.Core.Tkb.AnimalSoundCatalog.SoundOf(null, Hrot.Core.Tkb.AnimalSoundCatalog.TypeOf((int)sp, line))!.Model;
        Assert.Equal("voice_cow", Model(Fdp.Toolkit.Animals.AnimalSpecies.Cattle, 0));
        Assert.Equal("voice_dog_big", Model(Fdp.Toolkit.Animals.AnimalSpecies.Dog, 2));
        Assert.Equal("voice_dog_small", Model(Fdp.Toolkit.Animals.AnimalSpecies.HuntingDog, 2));
        Assert.Equal("voice_crow", Model(Fdp.Toolkit.Animals.AnimalSpecies.Bird, 0));
        Assert.Equal("voice_raven", Model(Fdp.Toolkit.Animals.AnimalSpecies.BirdFlock, 1));
        Assert.Equal("voice_rooster", Model(Fdp.Toolkit.Animals.AnimalSpecies.Hen, 0));
        Assert.Equal("voice_duck", Model(Fdp.Toolkit.Animals.AnimalSpecies.Duck, 0));
        Assert.Equal("voice_pig_grunt", Model(Fdp.Toolkit.Animals.AnimalSpecies.Pig, 0));
        Assert.Equal("voice_pig_squeal", Model(Fdp.Toolkit.Animals.AnimalSpecies.Pig, 1));
        Assert.Equal("voice_pig_squeal", Model(Fdp.Toolkit.Animals.AnimalSpecies.Pig, 2));
        // the movement lines (hooves, wings) and the species with no recording keep the Synth sound
        Assert.Equal("", Model(Fdp.Toolkit.Animals.AnimalSpecies.Cattle, Hrot.Core.Tkb.AnimalSoundCatalog.HoovesWalk));
        Assert.Equal("", Model(Fdp.Toolkit.Animals.AnimalSpecies.Sheep, 0));
        Assert.Equal("", Model(Fdp.Toolkit.Animals.AnimalSpecies.Cat, 0));
        foreach (var (type, sp, line) in Hrot.Core.Tkb.AnimalSoundCatalog.All())
        {
            var s = Hrot.Core.Tkb.AnimalSoundCatalog.SoundOf(null, type)!;
            Assert.Equal(Hrot.Core.Tkb.AnimalSoundCatalog.ModelOf(sp, line), s.Model);
            if (s.Model.Length > 0) Assert.True(File.Exists(Path.Combine(ModelFixtures.Folder(), s.Model + ".json")), s.Model);
            else Assert.Equal(SoundSynth.Animal, s.Synth);
        }
    }

    [Fact]
    public void AnAnimalCall_PlaysOneCallPerRequest_TheCallsRoundRobin_WithAPitchJitter()
    {
        var output = new NullAudioOutput(); output.Open();
        string dir = ModelFixtures.FreshAudioFolder("voice_dog_big");
        using var lib = new SoundClipLibrary(() => dir);
        lib.Define(output, 7800, SoundClipLibrary.Source.OfModel("Animal s0 l0", "voice_dog_big"));
        Assert.True(lib.WaitIdle(output));
        var mixer = new Hrot.UI.Common.Audio.SoundMixer { Models = lib };
        var ear = new Ear(System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitY);
        for (int i = 0; i < 6; i++) { mixer.Request(7800, System.Numerics.Vector3.UnitX * 5, true, 1f, 1f + 0.01f * i, 2, i * 0.01, 0); mixer.Update(output, i * 0.01, ear); }
        var played = output.Played.Where(v => v.Clip % 1_000_000 == 7800).ToList();
        Assert.Equal(6, played.Count);
        Assert.Equal(3, played.Select(v => v.Clip).Distinct().Count());     // the dog's 3 calls
    }

    // ── PM-E: the crash is two clips ──────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void ACrash_StartsTheWallAtPitch092_AndTheRubbleAtSixTenthsOfItsLevel_InTheSameFrame()
    {
        var (world, tkb) = AudioTests.World();
        world.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
        var me = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, System.Numerics.Vector3.Zero);
        var tank = AudioTests.Unit(world, TkbEntityTypes.Infantry_Rifleman, new System.Numerics.Vector3(30f, 0f, 0f));
        var (layer, output) = AudioTests.Listening(world, tkb, me);
        world.Bus.Publish(new Fdp.Toolkit.Terrain.ContactBreachEvent { Vehicle = tank, Kind = (byte)Fdp.Toolkit.Terrain.ContactBreachKind.Broke, X = 31f, Y = 0f, Z = 0.5f, Progress = 0f });
        world.Bus.SwapBuffers();
        new Hrot.UI.Common.Effects.EffectSpawnSystem().Execute(world, 0.016f);
        ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetCommandBuffer()).Playback(world);
        int before = output.Played.Count;
        layer.Update(0.016f);
        layer.Update(0.2f);
        var started = output.Played.Skip(before).ToList();
        var wall = Assert.Single(started, v => v.Clip % 1_000_000 == SoundTkbCatalog.Crash);
        var rubble = Assert.Single(started, v => v.Clip % 1_000_000 == SoundTkbCatalog.CrashRubble);
        _out.WriteLine($"wall pitch {wall.Pitch:0.000} gain {wall.Gain:0.000}; rubble pitch {rubble.Pitch:0.000} gain {rubble.Gain:0.000}");
        Assert.Equal(0.92, wall.Pitch / rubble.Pitch, 3);   // the mixer's own factor (distance, rate) is common to both
        Assert.Equal(0.6, rubble.Gain / wall.Gain, 2);
        Assert.Equal(output.Played.IndexOf(wall) + 1, output.Played.IndexOf(rubble));   // started back to back, in the same Update
    }

    // ── the measurement (PM-A: does start-up need a disk cache?) ─────────────────────────────────────────────────────────────

    [Fact]
    public void RenderTime_IsMeasured_ForTheThreeRailModels_AndTheWholeSet()
    {
        var dir = ModelFixtures.Folder();
        long total = 0; int rendered = 0, skipped = 0; var per = new List<string>();
        foreach (var file in Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            var dto = SoundModelDto.Load(file);
            if (dto.Unsupported != null || dto.Kind != "single") { skipped++; continue; }
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int s = 1; s <= SoundClipLibrary.Variants; s++) ModelRenderer.Single(dto, s);
            sw.Stop();
            total += sw.ElapsedMilliseconds; rendered++;
            string name = Path.GetFileNameWithoutExtension(file);
            if (name is "single_tank_gun" or "single_expl_c4" or "single_rifle_m4") per.Add($"{name} {sw.ElapsedMilliseconds} ms (4 variants)");
        }
        _out.WriteLine($"RENDER TIME: {string.Join("; ", per)}; all {rendered} supported single models x 4 variants = {total} ms ({skipped} models of other kinds / with rings not rendered yet)");
        Assert.True(rendered > 20);
    }
}
