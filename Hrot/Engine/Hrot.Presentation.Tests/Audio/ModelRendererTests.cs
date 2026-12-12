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
            SoundTkbCatalog.Burst, SoundTkbCatalog.BurstRifleAk, SoundTkbCatalog.BurstMgM240, SoundTkbCatalog.BurstMgHeavy, SoundTkbCatalog.BurstSmg, SoundTkbCatalog.BurstAutocannon };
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
        int modelFiles = SoundTkbCatalog.BuiltIn.Values.Where(b => b.Sound.Model.Length > 0).Sum(b => SoundModelDto.Load(Path.Combine(ModelFixtures.Folder(), b.Sound.Model + ".json")).Kind == "auto" ? ModelRenderer.AutoRounds + 1 : SoundClipLibrary.Variants);
        int expected = SoundTkbCatalog.BuiltIn.Values.Count(b => b.Sound.Model.Length == 0) + modelFiles + Hrot.Core.Tkb.AnimalSoundCatalog.Count + Hrot.Core.Tkb.VoiceTkbCatalog.All.Count;   // a single model: 4 variant files; an automatic one: 6 rounds + a tail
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
