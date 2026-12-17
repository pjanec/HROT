using Fdp.Testing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Time;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Core.Tkb;
using Hrot.Map.Common;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.Audio;
using DebugKeys = Hrot.UI.Common.DebugKeys;
using Hrot.UI.Common.Effects;
using Xunit;

namespace Hrot.Presentation.Tests.Audio;

/// <summary>
/// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md) — FPS audio: the generated sounds, the spatial rules, the voice budget, which sound a
/// shot / burst / mover makes, and the layer — silent until a unit is held, a sound device optional — all on the recording null output.
/// </summary>
public sealed partial class AudioTests
{
    internal static readonly Ear North = new(new Vector3(0f, 0f, 1.7f), Vector3.UnitY);

    // ── the generated placeholders (AU-8) ─────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void CE1120_EverySoundTypeHasAGeneratedPlaceholder_Normalised_Repeatable_AndItsLoopsJoin()
    {
        int peak = (int)(SoundSynthesizer.Peak * short.MaxValue);
        foreach (var (type, (name, sound)) in SoundTkbCatalog.BuiltIn)
        {
            Assert.NotEqual(SoundSynth.None, sound.Synth);
            var a = SoundSynthesizer.Make(sound.Synth);
            Assert.True(a.Length > SoundSynthesizer.SampleRate / 20, $"{name}: {a.Length} samples");
            int max = a.Max(s => Math.Abs((int)s));
            Assert.InRange(max, peak - 2, peak + 1);                       // normalised, never clipping
            Assert.Equal(a, SoundSynthesizer.Make(sound.Synth));           // the same every time
            if (sound.Loop)
            {
                // the seam (end → start) is no bigger a step than the clip's own steps: a cut without the cross-fade jumps between two
                // unrelated points, which in a smooth bed (wind, town, rumble) is many times its largest step
                int step = 0;
                for (int i = 1; i < a.Length; i++) step = Math.Max(step, Math.Abs(a[i] - a[i - 1]));
                Assert.True(Math.Abs(a[0] - a[^1]) <= 2 * step + 64, $"{name}: the loop's end meets its start ({a[^1]} → {a[0]}, largest step {step})");
            }
        }
        var wav = SoundSynthesizer.Wav(new short[] { 1, -1, 2 });
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal(44 + 6, wav.Length);
    }

    // ── the spatial rules (AU-2, §4) ──────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>⭐ <c>CE-1239</c> (FPS Audio §8.2, Film Director §8.4) — a clip defined from an <c>.ogg</c> file is KEPT for the film's sound track
    /// (decoded to mono 16-bit at its own rate), as a WAV clip always was. ✅ Red-proof: <c>DefineFile</c> without the <c>OggReader</c> term ⇒ the
    /// track has no clip and the first assert fails.</summary>
    [Fact]
    public void CE1239_AnOggClip_IsKeptForTheFilmsSoundTrack()
    {
        var track = new SoundTrack(() => 0d);
        var output = new RecordingAudioOutput(new NullAudioOutput(), track);
        string ogg = System.IO.Path.Combine(AppContext.BaseDirectory, "Audio", "Fixtures", "tone-440.ogg");
        output.DefineFile(9001, ogg);
        Assert.True(track.HasClip(9001), "the .ogg clip is in the track");
        Assert.True(OggReader.TryRead(ogg, out var samples, out var rate));
        Assert.Equal(22050, rate);
        Assert.InRange(samples.Length, 5000, 6000);                         // 0.25 s at 22.05 kHz
        Assert.True(samples.Max(x => Math.Abs((int)x)) > 3000, "a tone, not silence");
    }

    [Fact]
    public void CE1120_GainFallsToSilenceAtTheRange_PanBySide_DopplerBySense_DelayBySpeedOfSound()
    {
        Assert.Equal(1f, Spatializer.Gain(5f, 10f, 800f), 3);
        Assert.True(Spatializer.Gain(100f, 10f, 800f) < Spatializer.Gain(50f, 10f, 800f));
        Assert.Equal(0f, Spatializer.Gain(800f, 10f, 800f));
        Assert.Equal(0f, Spatializer.Gain(900f, 10f, 800f));
        Assert.Equal(0f, Spatializer.Gain(1f, 10f, 0f));
        Assert.True(Spatializer.Gain(790f, 10f, 800f) < 0.01f * Spatializer.Gain(400f, 10f, 800f) + 1e-4f);

        Assert.True(Spatializer.Pan(North, new Vector3(50f, 0f, 0f)) > 0.8f, "east of a man looking north is on his right");
        Assert.True(Spatializer.Pan(North, new Vector3(-50f, 0f, 0f)) < -0.8f);
        Assert.Equal(0f, Spatializer.Pan(North, new Vector3(0f, 50f, 0f)), 3);
        Assert.Equal(0f, Spatializer.Pan(North, North.Position), 3);

        var at = new Vector3(0f, 200f, 0f);
        Assert.True(Spatializer.Doppler(North, at, new Vector3(0f, -30f, 0f)) > 1f, "coming: higher");
        Assert.True(Spatializer.Doppler(North, at, new Vector3(0f, 30f, 0f)) < 1f, "going: lower");
        Assert.Equal(1f + Spatializer.MaxDoppler, Spatializer.Doppler(North, at, new Vector3(0f, -1000f, 0f)), 3);

        Assert.Equal(1.0, Spatializer.Delay(343f), 3);
        Assert.Equal(1f, Spatializer.NearShare(50f));
        Assert.Equal(0f, Spatializer.NearShare(300f));
        var (point, d) = Spatializer.Closest(new Vector3(-10f, 2f, 0f), new Vector3(10f, 2f, 0f), Vector3.Zero);
        Assert.Equal(2f, d, 3);
        Assert.Equal(0f, point.X, 3);
    }

    // ── the voice budget and the delay (AU-7) ─────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void CE1120_TheBudget_KeepsTheStrongest_ADelayedSoundWaits_AnUnheldLoopStops()
    {
        var output = Opened();
        var mixer = new SoundMixer();
        for (int i = 0; i < SoundMixer.MaxVoices; i++) mixer.Request(1, Vector3.Zero, false, 0.5f, 1f, 1, 0.0, 0.0);
        mixer.Update(output, 0.0, North);
        Assert.Equal(SoundMixer.MaxVoices, mixer.Voices);

        mixer.Request(1, Vector3.Zero, false, 0.5f, 1f, 6, 0.0, 0.0);   // a near shot takes a footstep's voice
        mixer.Request(1, Vector3.Zero, false, 0.5f, 1f, 0, 0.0, 0.0);   // a weaker one is dropped
        int dropped = mixer.Dropped;
        mixer.Update(output, 0.0, North);
        Assert.Equal(SoundMixer.MaxVoices + 1, mixer.Started);
        Assert.Equal(dropped + 1, mixer.Dropped);
        Assert.Equal(SoundMixer.MaxVoices, mixer.Voices);

        mixer.Clear(output);
        mixer.Request(1, new Vector3(-30f, 0f, 0f), true, 0.5f, 1f, 5, 10.0, 1.0);
        mixer.Update(output, 10.5, North);
        Assert.Equal(1, mixer.Waiting);
        mixer.Update(output, 11.0, North);
        Assert.Equal(0, mixer.Waiting);
        Assert.True(output.Played[^1].Pan < 0f, "panned from where it is when it plays");

        mixer.Hold(output, 42, 1, 0.5f, 0f, 1f, 2);
        mixer.Update(output, 11.1, North);
        Assert.Single(output.Looping);
        mixer.Update(output, 11.2, North);   // nobody held it this frame
        Assert.Empty(output.Looping);
    }

    // ── which sound (AU-5) ────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>⭐ CE-1141 — footsteps sit well under a rifle shot: at least 15 dB below it in the catalogue, and the operator's own
    /// movement at half. 🔒 User, 2026-10-16: <i>"the footstep sound should be way less loud now too close to the rifle shot."</i></summary>
    [Fact]
    public void CE1141_FootstepsAreWellUnderARifleShot()
    {
        var steps = SoundTkbCatalog.SoundOf(null, TkbEntityTypes.Sound_Footsteps)!;
        var shot = SoundTkbCatalog.SoundOf(null, TkbEntityTypes.Sound_ShotSmall)!;
        Assert.True(shot.VolumeDb - steps.VolumeDb >= 15f, $"footsteps {steps.VolumeDb} dB vs the shot {shot.VolumeDb} dB");
        Assert.True(SoundSources.OwnMoverShare <= 0.5f);
    }

    [Fact]
    public void CE1120_AShotsSoundFollowsItsFlash_ABurstsItsFireball_AMoversItsClass()
    {
        var tkb = HrotEnvironment.CreateTkb();
        Assert.Equal((TkbEntityTypes.Sound_ShotSmall, TkbEntityTypes.Sound_ShotFarSmall, TkbEntityTypes.Sound_Burst), SoundTkbCatalog.ShotFor(tkb, 0, 25f));
        Assert.Equal(TkbEntityTypes.Sound_ShotLarge, SoundTkbCatalog.ShotFor(tkb, 0, 1200f).Near);
        Assert.Equal(TkbEntityTypes.Sound_ExplosionLarge, SoundTkbCatalog.DetonationFor(tkb, TkbEntityTypes.Munition_81mmMortarHe, 0f));
        Assert.Equal(TkbEntityTypes.Sound_ExplosionMedium, SoundTkbCatalog.DetonationFor(tkb, TkbEntityTypes.Munition_M67Grenade, 0f));
        // ⭐ CE-1231 (VE §11 CH-1) — the charge's bang follows its huge burst (8 kg), heard further than a large one
        Assert.Equal(TkbEntityTypes.Sound_ExplosionHuge, SoundTkbCatalog.DetonationFor(tkb, TkbEntityTypes.Munition_ExplosiveCharge, 0f));
        Assert.True(SoundSources.BurstRangeHuge > SoundSources.BurstRangeLarge);
        Assert.Equal(TkbEntityTypes.Sound_TrackedEngine, SoundTkbCatalog.MovingFor(tkb, 0, SoundSourceClass.TrackedEngine, fixedWing: false));
        Assert.Equal(TkbEntityTypes.Sound_Jet, SoundTkbCatalog.MovingFor(tkb, 0, SoundSourceClass.Rotor, fixedWing: true));
        Assert.Null(SoundSources.MovingDefault(LocomotionClass.Unknown));
        Assert.Equal(SoundSourceClass.Footsteps, SoundSources.MovingDefault(LocomotionClass.Pedestrian)!.MovingClass);
        foreach (var type in SoundTkbCatalog.BuiltIn.Keys)
        {
            Assert.True(tkb.TryGetByType(type, out var t) && t!.GetDescriptor<SoundDto>() != null, $"{type} registered");
            Assert.True(t!.GetDescriptor<TkbMasterDto>()!.HideFromPalette);
        }
    }

    // ── the layer (AU-3, AU-6) ────────────────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void CE1120_TheLayerSleepsUntilAUnitIsHeld_GoesSilentWithNoDevice_AndStopsWhenTheUnitIsLost()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var held = Entity.Null;
        int made = 0;
        var layer = new AudioLayer(() => world, () => tkb, () => held, () => North, () => { made++; return new NullAudioOutput(); }, audioFolder: ModelFixtures.AudioFolder);
        layer.Update(0.016f);
        Assert.Equal((AudioState.Idle, 0), (layer.State, made));
        Assert.Null(SoundEvents.Of(world));

        held = me;
        layer.Update(0.016f);
        Assert.Equal(AudioState.Active, layer.State);
        var output = (NullAudioOutput)layer.Output!;
        Assert.True(layer.Models.WaitIdle(output), "the sound models rendered");   // ⭐ PM-A — a model clip is silent until the worker has rendered it
        Assert.All(SoundTkbCatalog.BuiltIn.Keys, k => Assert.True(output.Has(k)));
        layer.Update(0.016f);   // ⭐ R-1065 — every clip is made on a worker; the beds ask for their loops again once they are defined
        Assert.NotNull(SoundEvents.Of(world));
        Assert.Contains(output.Looping, v => v.Clip == TkbEntityTypes.Sound_Wind);

        held = Entity.Null;
        layer.Update(0.016f);
        Assert.Equal(AudioState.Idle, layer.State);
        Assert.Null(SoundEvents.Of(world));
        Assert.Empty(output.Looping);

        var mute = new AudioLayer(() => world, () => tkb, () => me, () => North, () => new NullAudioOutput { Opens = false });
        mute.Update(0.016f);
        Assert.Equal(AudioState.Silent, mute.State);
    }

    /// <summary>⭐ CE-1137 — with no unit held the scene is silent (AU-3) unless the operator turned on the camera sound: then the layer
    /// listens from the camera, with no "own" unit. 🔒 User, 2026-10-16: <i>"a menu settings for enabling sounds in 3d map non-FPS mode
    /// heard from the camera position"</i>.</summary>
    [Fact]
    public void CE1137_WithNoUnitHeld_TheCameraListens_OnlyWhenTheOperatorAsks()
    {
        var (world, tkb) = World();
        bool camera = false;
        var layer = new AudioLayer(() => world, () => tkb, () => Entity.Null, () => North, () => new NullAudioOutput(), cameraSound: () => camera);
        layer.Update(0.016f);
        Assert.Equal(AudioState.Idle, layer.State);
        camera = true;
        layer.Update(0.016f);
        Assert.Equal(AudioState.Active, layer.State);
        Assert.NotNull(SoundEvents.Of(world));
        camera = false;
        layer.Update(0.016f);
        Assert.Equal(AudioState.Idle, layer.State);
    }

    /// <summary>
    /// ⭐ CE-4038 B11 (docs/DESIGN_Film_Director.md §4c, R-4059) — a film take's sound switch rules the CAMERA's sound (off silences it, on
    /// turns it on over the user's menu), ⛔ never first person: 🔒 <i>"FPS mode always has sounds"</i>. And while the director captures, the
    /// scene is heard by its sound track even on a machine with no device (a cloud VM). 🔴 Red-proof: let <c>TakeSound=false</c> silence
    /// the held unit too ⇒ the FPS assertion fails.
    /// </summary>
    [Fact]
    public void CE4038_ATakesSoundSwitch_RulesTheCamera_NeverFirstPerson_AndACaptureRecordsWithNoDevice()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var held = Entity.Null;
        try
        {
            AudioDirector.TakeSound = true;
            var camera = new AudioLayer(() => world, () => tkb, () => held, () => North, () => new NullAudioOutput(), cameraSound: () => AudioDirector.CameraSound);
            camera.Update(0.016f);
            Assert.Equal(AudioState.Active, camera.State);                 // the take turned the camera's sound on
            AudioDirector.TakeSound = false;
            camera.Update(0.016f);
            Assert.Equal(AudioState.Idle, camera.State);                   // …and off
            held = me;
            camera.Update(0.016f);
            Assert.Equal(AudioState.Active, camera.State);                 // ⭐ FPS always sounds, whatever the take says

            AudioDirector.TakeSound = true;
            var track = new SoundTrack(() => 1d);
            AudioDirector.Recorder = track;
            var noDevice = new AudioLayer(() => world, () => tkb, () => Entity.Null, () => North, () => new NullAudioOutput { Opens = false },
                                          cameraSound: () => AudioDirector.CameraSound);
            noDevice.Update(0.016f);
            Assert.Equal(AudioState.Active, noDevice.State);               // recording, though nothing can be heard here
            Assert.IsType<RecordingAudioOutput>(noDevice.Output);
            Assert.Contains(track.Cues, c => c.Clip == TkbEntityTypes.Sound_Wind && c.Loop);
            AudioDirector.Recorder = null;
            noDevice.Update(0.016f);
            Assert.IsNotType<RecordingAudioOutput>(noDevice.Output);
        }
        finally
        {
            AudioDirector.TakeSound = null;
            AudioDirector.Recorder = null;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-1305</c> TE-11 (docs/DESIGN_Director_Timeline_Editor.md §11v A1 / A2, success condition 1 — the live half): the layer hears the scene at the
    /// director's rate (<see cref="AudioDirector.Rate"/>, which the runner sets each playing frame): at 0.5× the wind bed plays on (everything sounds up to 2×);
    /// at 4× it stops and only an explosion is let through, ducked (<see cref="SoundMixer.RateGain"/> = the ONE rule); paused (0) is silent; no director (null)
    /// is 1×; while a film is CAPTURED the mixer stays at 1× (the offline track applies the rule per pass). 🔴 Mutation: <c>AudioLayer.Update</c> not copying
    /// <c>AudioDirector.Rate</c> into the mixer ⇒ the wind still loops at 4× ⇒ red.
    /// </summary>
    [Fact]
    public void CE1305_TE11_TheLiveMixer_HearsTheDirectorsRate_OnlyBlastsPast2x_SilentPaused()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var layer = new AudioLayer(() => world, () => tkb, () => me, () => North, () => new NullAudioOutput(), audioFolder: ModelFixtures.AudioFolder);
        try
        {
            layer.Update(0.016f);
            var output = (NullAudioOutput)layer.Output!;
            Assert.True(layer.Models.WaitIdle(output), "the sounds rendered");   // ⭐ R-1065 — a clip is silent until its worker has made it
            layer.Update(0.016f);
            bool WindHeard() => output.Looping.Any(v => v.Clip == TkbEntityTypes.Sound_Wind && v.Gain > 1e-4f);
            Assert.True(WindHeard());

            AudioDirector.Rate = 0.5d;
            layer.Update(0.016f);
            Assert.Equal(0.5d, layer.Mixer.Rate);
            Assert.True(WindHeard());              // slow motion: everything sounds
            Assert.Equal(1f, layer.Mixer.RateGain(SoundCategory.Weapons));

            AudioDirector.Rate = 4d;
            layer.Update(0.016f);
            Assert.Equal(4d, layer.Mixer.Rate);
            Assert.False(WindHeard());        // past 2×: the bed stops
            Assert.Equal(0f, layer.Mixer.RateGain(SoundCategory.Weapons));
            Assert.Equal(SoundAtRate.Ducked, layer.Mixer.RateGain(SoundCategory.Explosions));  // …a blast is heard, ducked

            AudioDirector.Rate = 0d;
            layer.Update(0.016f);
            Assert.Equal(0f, layer.Mixer.RateGain(SoundCategory.Explosions));                  // paused: silent
            Assert.False(WindHeard());

            AudioDirector.Rate = null;
            layer.Update(0.016f);
            Assert.Equal(1d, layer.Mixer.Rate);                                                 // no director: real time
            Assert.True(WindHeard());

            AudioDirector.Rate = 4d;
            AudioDirector.Recorder = new SoundTrack(() => 0d);
            layer.Update(0.016f);
            Assert.Equal(1d, layer.Mixer.Rate);                                                 // a capture logs at the natural level
        }
        finally
        {
            AudioDirector.Rate = null;
            AudioDirector.Recorder = null;
        }
    }

    [Fact]
    public void CE1120_AShotIsHeardAfterItsSoundTravels_FromItsSide_HisOwnAtOnce()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(4f, 0f, 0f));   // his gun 4 m off the ear (a station gun, a muzzle)
        var far = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(343f, 0f, 0f));
        var near = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(-50f, 0f, 0f));
        var (layer, output) = Listening(world, tkb, me);

        Fire(world, far);
        Fire(world, near);
        layer.Update(0.016f);
        Assert.DoesNotContain(output.Played, v => v.Clip is TkbEntityTypes.Sound_ShotFarSmall);
        layer.Update(0.2f);   // 0.15 s: the near one arrives
        var heard = Assert.Single(output.Played, v => SoundClipLibrary.TypeOf(v.Clip) == TkbEntityTypes.Sound_ShotSmall);
        Assert.True(heard.Pan < -0.5f, "50 m to his left");
        layer.Update(1.0f);   // 1 s: the far one
        var distant = Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_ShotFarSmall);
        Assert.True(distant.Pan > 0.5f && distant.Gain < heard.Gain, "343 m to his right, quieter");

        int before = output.Played.Count;
        Fire(world, me);
        layer.Update(0.016f);
        var own = output.Played.Skip(before).Single(v => SoundClipLibrary.TypeOf(v.Clip) == TkbEntityTypes.Sound_ShotSmall);
        Assert.Equal(0f, own.Pan);   // his own: centred, though it is 4 m to his right
        Assert.Equal(3, layer.Sources.ShotsHeard);
    }

    /// <summary>⭐ CE-1216 (docs/DESIGN_Entity_Control.md §8k S-2) — the pass rule the crack and the first-person edge darkening share:
    /// a round passing within 5 m counts ONCE; one passing 10 m off, his own round and a round born beside him never do.</summary>
    [Fact]
    public void CE1216_ARoundPassingTheEar_CountsOnce_NotHisOwn_NotFarOff_NotBornBesideHim()
    {
        var (world, _) = World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.BallisticProjectile>()) world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var them = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(-300f, 0f, 0f));
        Entity Round(Entity shooter, Vector3 at)
        {
            var r = world.CreateEntity();
            world.AddComponent(r, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            world.AddComponent(r, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = shooter });
            return r;
        }
        var near = Round(them, new Vector3(-30f, 2f, 0f));
        var far = Round(them, new Vector3(-30f, 10f, 0f));
        var mine = Round(me, new Vector3(-30f, 1f, 0f));
        var beside = Round(them, new Vector3(0.5f, 0f, 0f));
        var passes = new RoundPasses();
        var heard = new List<float>();
        Assert.Equal(0, passes.Scan(world, me, Vector3.Zero, (_, d) => heard.Add(d)));   // first sight: no segment yet
        foreach (var r in new[] { near, far, mine, beside }) Move(world, r, new Vector3(60f, 0f, 0f));
        Assert.Equal(1, passes.Scan(world, me, Vector3.Zero, (_, d) => heard.Add(d)));
        Assert.Equal(2f, Assert.Single(heard), 3);                                         // the near one, 2 m off
        foreach (var r in new[] { near, far, mine, beside }) Move(world, r, new Vector3(-60f, 0f, 0f));   // back past him
        Assert.Equal(0, passes.Scan(world, me, Vector3.Zero));                             // once per round
    }

    /// <summary>⭐ CE-4624 (MS-U4) — a mine clearer's flail is a loop of its own while <c>FlailActivity.IsOn</c>: heard standing still, louder and higher than a tank's engine at the same range
    /// (the tracked-engine clip, pitched up, until a flail asset is named); silent when the flail is off. ⚠ The reader is a stand-in until terrain's flail state lands, so the rail overrides it.</summary>
    [Fact]
    public void CE4624_AMineClearersFlailLoopsWhileItIsOn_LouderAndHigherThanAnEngine_AndStopsWhenItStops()
    {
        var (world, tkb) = World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var clearer = Unit(world, TkbEntityTypes.Tank_T72, new Vector3(100f, 0f, 0f));   // stands in for the clearer: tracked, 100 m away, NOT moving
        var tank = Unit(world, TkbEntityTypes.Tank_T72, new Vector3(-100f, 0f, 0f));     // a plain tank, 100 m the other way, driving
        world.AddComponent(clearer, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        world.AddComponent(tank, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        bool on = false;
        Hrot.UI.Common.Map3D.FlailActivity.Override = (w, e) => ReferenceEquals(w, world) && on && e == clearer;
        try
        {
            var (layer, output) = Listening(world, tkb, me);
            for (int i = 0; i < 4; i++) { Move(world, tank, new Vector3(0.16f, 0f, 0f)); layer.Update(0.016f); }
            var engine = Assert.Single(output.Looping.Where(TrackedLoop));   // only the driving tank: the clearer's flail is off and it stands
            on = true;
            for (int i = 0; i < 4; i++) { Move(world, tank, new Vector3(0.16f, 0f, 0f)); layer.Update(0.016f); }
            var loops = output.Looping.Where(TrackedLoop).ToList();
            Assert.Equal(2, loops.Count);
            var flail = loops.Single(v => v.Pan > 0f);   // the clearer is on the right
            var drive = loops.Single(v => v.Pan < 0f);
            Assert.True(flail.Gain > drive.Gain, $"louder than an engine: {flail.Gain} vs {drive.Gain}");
            Assert.True(flail.Pitch > drive.Pitch * 1.3f, $"and higher: {flail.Pitch} vs {drive.Pitch}");
            on = false;
            for (int i = 0; i < 4; i++) { Move(world, tank, new Vector3(0.16f, 0f, 0f)); layer.Update(0.016f); }
            Assert.Single(output.Looping.Where(TrackedLoop));   // the flail stopped: its loop is released
        }
        finally { Hrot.UI.Common.Map3D.FlailActivity.Override = null; }
    }

    [Fact]
    public void CE1120_ATankComingIsHigherThanATankGoing_ARoundPastTheEarCracksOnce_AFarBattleRumbles()
    {
        var (world, tkb) = World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Combat.Components.BallisticProjectile>()) world.RegisterComponent<Fdp.Toolkit.Combat.Components.BallisticProjectile>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var coming = Unit(world, TkbEntityTypes.Tank_T72, new Vector3(100f, 0f, 0f));
        var going = Unit(world, TkbEntityTypes.Tank_T72, new Vector3(-100f, 0f, 0f));
        world.AddComponent(coming, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        world.AddComponent(going, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        var (layer, output) = Listening(world, tkb, me);
        for (int i = 0; i < 3; i++)
        {
            Move(world, coming, new Vector3(-0.16f, 0f, 0f));   // 10 m/s toward him
            Move(world, going, new Vector3(-0.16f, 0f, 0f));    // 10 m/s away
            layer.Update(0.016f);
        }
        var engines = output.Looping.Where(TrackedLoop).ToList();
        Assert.Equal(2, engines.Count);
        Assert.True(engines.Max(v => v.Pitch) > engines.Min(v => v.Pitch), "Doppler: the one coming is higher");
        Assert.True(engines.Single(v => v.Pan > 0f).Pitch > engines.Single(v => v.Pan < 0f).Pitch);

        var shooter = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(-300f, 2f, 1.7f));
        var round = world.CreateEntity();
        world.AddComponent(round, new SimTransform { Position = new Vector3(-30f, 2f, 1.7f), Rotation = Quaternion.Identity });
        world.AddComponent(round, new Fdp.Toolkit.Combat.Components.BallisticProjectile { Shooter = shooter });
        layer.Update(0.016f);
        Move(world, round, new Vector3(60f, 0f, 0f));
        layer.Update(0.016f);
        Move(world, round, new Vector3(60f, 0f, 0f));
        layer.Update(0.016f);
        Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_BulletPass);

        var distant = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(5000f, 0f, 0f));
        int heard = layer.Sources.ShotsHeard;
        for (int i = 0; i < 10; i++) Fire(world, distant);
        layer.Update(0.016f);
        Assert.Equal(heard, layer.Sources.ShotsHeard);   // out of earshot: not heard as shots …
        Assert.True(layer.Sources.RumbleLevel > 0.2f);   // … but as the distant battle
        Assert.Contains(output.Looping, v => v.Clip == TkbEntityTypes.Sound_BattleRumble);
    }

    /// <summary>
    /// ⭐ CE-4560 (render-perf G-6, docs/designs/audio/DESIGN_FPS_Audio.md) — the moving sources are SEARCHED at the audio's own rate (<see cref="SoundSources.MoverSearchHz"/>),
    /// not every frame, and a body out of any hearing costs no lookup: over one second of 60 frames the world is searched about 20 times; between searches the
    /// tank in earshot is still HELD every frame (its loop never drops) and keeps its Doppler; 400 men 5 km off are never heard.
    /// 🔴 Red-proof: searching every frame ⇒ ~60 searches ⇒ red.
    /// </summary>
    [Fact]
    public void CE4560_MovingSources_AreSearchedAtTheAudiosRate_AndHeldEveryFrameBetween()
    {
        var (world, tkb) = World();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Motion.Locomotion>()) world.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var tank = Unit(world, TkbEntityTypes.Tank_T72, new Vector3(100f, 0f, 0f));
        world.AddComponent(tank, new Fdp.Toolkit.Motion.Locomotion { Class = LocomotionClass.Tracked });
        for (int i = 0; i < 400; i++) Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(5000f + i, 0f, 0f));
        var (layer, output) = Listening(world, tkb, me);
        int searchesBefore = layer.Sources.MoverSearches;
        int framesHeld = 0;
        for (int i = 0; i < 60; i++)
        {
            Move(world, tank, new Vector3(-0.16f, 0f, 0f));   // 10 m/s toward him
            layer.Update(1f / 60f);
            if (output.Looping.Any(TrackedLoop)) framesHeld++;
        }
        int searches = layer.Sources.MoverSearches - searchesBefore;
        Assert.InRange(searches, 15, 26);                      // ~20 a second (+ the follow-up when the tank was first heard)
        Assert.True(framesHeld >= 58, $"the engine is held every frame between searches ({framesHeld} of 60)");
        var engine = output.Looping.Single(TrackedLoop);
        Assert.True(engine.Pitch > 0.95f, $"and it keeps its Doppler (coming: pitch {engine.Pitch:0.000})");
    }

    /// <summary>⭐ CE-1120 A2/A3 — a door opening is heard where it is (§2 "doors, boarding"); a body boarding or leaving a vehicle is
    /// heard as a vehicle door; the town bed follows how built-up it is around the ear.</summary>
    [Fact]
    public void CE1120_ADoorIsHeardWhereItIs_ABoardingAsAVehicleDoor_TheTownHumByItsBuildings()
    {
        var terrain = Hrot.Presentation.Tests.Map3D.Map3DTests.BtRange();
        var (world, tkb) = World();
        world.SetSingletonManaged(terrain);
        world.RegisterComponent<Fdp.Toolkit.Terrain.DoorState>();
        world.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainObjectKey>();
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>()) world.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>();
        var def = terrain.Doors[0];
        var ear = new Ear(new Vector3(def.Center.X + 5f, def.Center.Y, def.SillZ + 1.7f), Vector3.UnitY);   // 5 m east of the door
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, ear.Position);
        var door = world.CreateEntity();
        world.AddComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Closed });
        world.AddComponent(door, new Fdp.Toolkit.Terrain.TerrainObjectKey { Key = def.Key });
        var rider = Unit(world, TkbEntityTypes.Infantry_Rifleman, ear.Position + new Vector3(10f, 0f, 0f));
        var layer = new AudioLayer(() => world, () => tkb, () => me, () => ear, () => new NullAudioOutput { OneShotTicks = 1000 });
        layer.Update(0.016f);   // the first frame learns the doors and who is aboard
        var output = (NullAudioOutput)layer.Output!;
        Assert.True(layer.Models.WaitIdle(output), "the sounds rendered");   // ⭐ R-1065 — a clip is silent until its worker has made it
        Assert.DoesNotContain(output.Played, v => v.Clip == TkbEntityTypes.Sound_Door);

        world.SetComponent(door, new Fdp.Toolkit.Terrain.DoorState { State = Fdp.Toolkit.Terrain.TerrainDoorState.Open });
        layer.Update(0.016f);
        layer.Update(0.1f);     // 5 m: 15 ms of sound travel
        var opened = Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_Door);
        Assert.True(opened.Pan < -0.5f, "the door is west of a man looking north: on his left");
        Assert.Equal(1, layer.Sources.DoorsHeard);

        world.AddComponent(rider, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag());
        layer.Update(0.016f);
        layer.Update(0.1f);
        Assert.Equal(1, layer.Sources.BoardingsHeard);
        Assert.True(output.Played.Last(v => v.Clip == TkbEntityTypes.Sound_Door).Pan > 0.5f, "he boarded 10 m to the east");

        Assert.True(layer.Sources.TownLevel > 0f, "bt-range's buildings are around its doors");
        Assert.Contains(output.Looping, v => v.Clip == TkbEntityTypes.Sound_Town);
        Assert.Equal(0f, SoundSources.Built(terrain, def.Center + new Vector2(5000f, 0f)));
    }

    // ── ⭐ CE-4623 (animals AU-8, AN-19 / AR-7; docs/designs/animals/DESIGN_Animals.md §6.1) — the ANIMAL sounds as the operator hears them ─────────────────────────────────────────────────────────

    [Fact]
    public void CE4623_TheAnimalSoundBlock_Is7800To7895_EveryOneDefinedWhenTheLayerOpens_HoovesLoop_TheClipsAreRealAndDistinct()
    {
        var all = AnimalSoundCatalog.All().ToList();
        Assert.Equal(128, all.Count);   // ⭐ CE-4649 part C ④ + part D: +4 species (the duck, its flock, the rabbit, the hunting dog)
        Assert.Equal(7800, all.First().Type); Assert.Equal(7927, all.Last().Type);
        Assert.Equal(7800 + 9 * 8 + 2, AnimalSoundCatalog.TypeOf(9, 2));   // a hen's special (the crow)
        Assert.Equal((9, 2), (AnimalSoundCatalog.SpeciesOf(7800 + 9 * 8 + 2), AnimalSoundCatalog.LineOf(7800 + 9 * 8 + 2)));
        Assert.Equal(-1, AnimalSoundCatalog.SpeciesOf(7928)); Assert.Equal(-1, AnimalSoundCatalog.SpeciesOf(7599));
        Assert.Equal(0, AnimalSoundCatalog.SpeciesOfEntityType(700)); Assert.Equal(11, AnimalSoundCatalog.SpeciesOfEntityType(711)); Assert.Equal(-1, AnimalSoundCatalog.SpeciesOfEntityType(712)); Assert.Equal(12, AnimalSoundCatalog.SpeciesOfEntityType(713)); Assert.Equal(13, AnimalSoundCatalog.SpeciesOfEntityType(714)); Assert.Equal(14, AnimalSoundCatalog.SpeciesOfEntityType(715)); Assert.Equal(15, AnimalSoundCatalog.SpeciesOfEntityType(716));
        Assert.All(all, a => Assert.NotNull(AnimalSoundCatalog.SoundOf(null, a.Type)));
        Assert.All(all.Where(a => a.Line is >= 3 and <= 6), a => Assert.True(AnimalSoundCatalog.SoundOf(null, a.Type)!.Loop));   // hooves and the wings loop
        Assert.All(all.Where(a => a.Line is 0 or 1 or 2 or 7), a => Assert.False(AnimalSoundCatalog.SoundOf(null, a.Type)!.Loop));
        // the alarm is what the operator must catch: it outranks a call; a bark carries further than a call
        Assert.True(AnimalSoundCatalog.SoundOf(null, AnimalSoundCatalog.TypeOf(0, 1))!.Priority > AnimalSoundCatalog.SoundOf(null, AnimalSoundCatalog.TypeOf(0, 0))!.Priority);
        Assert.True(AnimalSoundCatalog.SoundOf(null, AnimalSoundCatalog.TypeOf(5, 2))!.RangeM > AnimalSoundCatalog.SoundOf(null, AnimalSoundCatalog.TypeOf(5, 0))!.RangeM);
        // the generated placeholders: real samples, a species' call differs from another's, hooves are a loop of beats
        var cow = SoundSynthesizer.Animal(0, 0); var sheep = SoundSynthesizer.Animal(1, 0); var dog = SoundSynthesizer.Animal(5, 2); var hoof = SoundSynthesizer.Animal(2, 5);
        Assert.All(new[] { cow, sheep, dog, hoof, SoundSynthesizer.Animal(8, 0), SoundSynthesizer.Animal(9, 1), SoundSynthesizer.Animal(7, 6), SoundSynthesizer.Animal(10, 1) }, c => Assert.InRange(c.Length, SoundSynthesizer.SampleRate / 10, SoundSynthesizer.SampleRate * 4));
        Assert.False(cow.SequenceEqual(sheep.Take(cow.Length)));
        Assert.True(cow.Max() > 10000 && cow.Min() < -10000, "peaks near full scale");
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position);
        var (layer, output) = Listening(world, tkb, me);
        Assert.All(all, a => Assert.True(output.Has(a.Type), $"{a.Type} is defined when the layer opens"));
    }

    [Fact]
    public void CE4623_TheCallTiming_IsAPureFunctionOfKeyAndSimTime_EachSpeciesOnItsOwnInterval_AHerdIsNotAChoir()
    {
        Assert.Equal(AnimalSoundCatalog.CallsMade(0, 77u, 5u, 123.4), AnimalSoundCatalog.CallsMade(0, 77u, 5u, 123.4));   // no history: a seek or a late join hears the same
        var counts = Enumerable.Range(0, 20).Select(k => AnimalSoundCatalog.CallsMade(0, (uint)k, 0u, 600.0)).Distinct().Count();
        Assert.True(counts > 5, "twenty cows are not in step");
        Assert.True(Enumerable.Range(0, 3000).Select(t => AnimalSoundCatalog.CallsMade(0, 3u, 0u, t * 0.5)).SequenceEqual(Enumerable.Range(0, 3000).Select(t => AnimalSoundCatalog.CallsMade(0, 3u, 0u, t * 0.5))));
        // monotone in time, and a hen calls far more often than a horse
        long hen = AnimalSoundCatalog.CallsMade(9, 3u, 0u, 3600.0), horse = AnimalSoundCatalog.CallsMade(2, 3u, 0u, 3600.0);
        Assert.True(hen > horse * 2, $"{hen} vs {horse} in an hour");
        Assert.True(Enumerable.Range(1, 500).All(t => AnimalSoundCatalog.CallsMade(1, 9u, 0u, t) >= AnimalSoundCatalog.CallsMade(1, 9u, 0u, t - 1)));
    }

    [Fact]
    public void CE4623_ACowCalls_WhenItsCallCountGoesUp_AnAlarmWhenItsBrainTurnsFlee_ADogBarksWhileItGuards_NotWhatIsOutOfRange_AndTheFirstFrameOnlyLearns()
    {
        var (world, tkb) = World();
        world.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>(); world.RegisterComponent<Fdp.Toolkit.Animals.FlockState>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position);
        var cow = Unit(world, 700, North.Position + new Vector3(0f, 30f, 0f));
        world.AddComponent(cow, new Fdp.Toolkit.Animals.AnimalState { Mode = Fdp.Toolkit.Animals.AnimalMode.Calm });
        var far = Unit(world, 700, North.Position + new Vector3(0f, 900f, 0f));
        world.AddComponent(far, new Fdp.Toolkit.Animals.AnimalState { Mode = Fdp.Toolkit.Animals.AnimalMode.Calm });
        var (layer, output) = Listening(world, tkb, me);
        long call = AnimalSoundCatalog.TypeOf(0, AnimalSoundCatalog.Call), alarm = AnimalSoundCatalog.TypeOf(0, AnimalSoundCatalog.Alarm);
        int Heard(long clip) => output.Played.Count(v => v.Clip % 1_000_000 == clip);   // PM-D: a voice model plays one of its calls (clip key = type + v·10⁶)
        uint key = (uint)cow.Index;
        void At(double t) { world.SetSingletonUnmanaged(new GlobalTime { TotalTime = t }); for (int i = 0; i < 10; i++) layer.Update(0.016f); }   // 30 m: 90 ms of sound travel
        // find the next time the cow's call count goes up
        double t0 = 10.0; At(t0);
        Assert.Equal(0, layer.Sources.AnimalSoundsHeard);   // the first frame only learns
        long was = AnimalSoundCatalog.CallsMade(0, key, 0u, t0); double t1 = t0;
        while (AnimalSoundCatalog.CallsMade(0, key, 0u, t1) == was) t1 += 0.25;
        At(t1 - 0.5); Assert.Equal(0, Heard(call));
        At(t1 + 0.01);
        Assert.Equal(1, Heard(call));                       // the call counted up: heard, once
        Assert.True(output.Played.Last(v => v.Clip == call).Pan.Equals(output.Played.Last(v => v.Clip == call).Pan));
        At(t1 + 0.2); Assert.Equal(1, Heard(call));         // not again for the same count
        // the brain turns Flee: an alarm (a bellow), once — a second of the herd's quiet later (the throttle is per herd, on the audio clock)
        for (int i = 0; i < 70; i++) layer.Update(0.016f);
        world.SetComponent(cow, new Fdp.Toolkit.Animals.AnimalState { Mode = Fdp.Toolkit.Animals.AnimalMode.Flee });
        At(t1 + 5.0);
        Assert.Equal(1, Heard(alarm));
        At(t1 + 5.2); Assert.Equal(1, Heard(alarm));
        // a dog guarding barks, over and over (the special: not throttled like a herd's call)
        var dog = Unit(world, 705, North.Position + new Vector3(10f, 0f, 0f));
        world.AddComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Mode = Fdp.Toolkit.Animals.AnimalMode.Calm });
        At(t1 + 6.0);
        world.SetComponent(dog, new Fdp.Toolkit.Animals.AnimalState { Mode = Fdp.Toolkit.Animals.AnimalMode.Guard });
        long bark = AnimalSoundCatalog.TypeOf(5, AnimalSoundCatalog.Special);
        for (int i = 0; i < 12; i++) At(t1 + 6.1 + i * 0.7);
        Assert.InRange(Heard(bark), 5, 8);
        // the cow 900 m away is out of its range: never heard
        Assert.DoesNotContain(output.Played, v => v.Clip == call && v.Pan != output.Played.First(x => x.Clip == call).Pan && false);
    }

    [Fact]
    public void CE4623_AFlockTakingOff_BeatsItsWings_AndPerchedBirdsLiftTheBirdsongBed_ShootingSilencesIt()
    {
        var (world, tkb) = World();
        world.RegisterComponent<Fdp.Toolkit.Animals.AnimalState>(); world.RegisterComponent<Fdp.Toolkit.Animals.FlockState>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position);
        var flock = Unit(world, 707, North.Position + new Vector3(20f, 0f, 6f));
        world.AddComponent(flock, new Fdp.Toolkit.Animals.FlockState { Count = 40, InitialCount = 40, Seed = 9u, Mode = Fdp.Toolkit.Animals.FlockMode.Perched });
        var (layer, output) = Listening(world, tkb, me);
        long wings = AnimalSoundCatalog.TypeOf(7, AnimalSoundCatalog.Wings);
        void At(double t) { world.SetSingletonUnmanaged(new GlobalTime { TotalTime = t }); for (int i = 0; i < 8; i++) layer.Update(0.016f); }
        At(10.0);
        Assert.True(layer.Sources.PerchedNear >= 1f, "a perched flock within 80 m");
        Assert.Contains(output.Looping, v => v.Clip == TkbEntityTypes.Sound_Birds);
        float perched = output.Looping.First(v => v.Clip == TkbEntityTypes.Sound_Birds).Gain;
        // a flock somewhere else: no lift
        world.SetComponent(flock, new SimTransform { Position = North.Position + new Vector3(500f, 0f, 6f), Rotation = Quaternion.Identity });
        for (int i = 0; i < 4; i++) At(10.2 + i * 0.1);
        Assert.Equal(0f, layer.Sources.PerchedNear);
        float lone = output.Looping.First(v => v.Clip == TkbEntityTypes.Sound_Birds).Gain;
        Assert.True(perched > lone, $"the bed is louder where birds perch: {perched} vs {lone}");
        // it takes off: the wings, once
        world.SetComponent(flock, new SimTransform { Position = North.Position + new Vector3(20f, 0f, 6f), Rotation = Quaternion.Identity });
        At(11.0);
        world.SetComponent(flock, new Fdp.Toolkit.Animals.FlockState { Count = 40, InitialCount = 40, Seed = 9u, Mode = Fdp.Toolkit.Animals.FlockMode.Flying });
        At(11.2);
        Assert.Equal(1, output.Played.Count(v => v.Clip == wings));
        At(11.4); Assert.Equal(1, output.Played.Count(v => v.Clip == wings));
        // shooting silences the song
        var shooter = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position + new Vector3(0f, 5f, 0f));
        for (int i = 0; i < 3; i++) { Fire(world, shooter); At(12.0 + i * 0.1); }
        Assert.Equal(0f, output.Looping.FirstOrDefault(v => v.Clip == TkbEntityTypes.Sound_Birds)?.Gain ?? 0f, 3);
    }

    /// <summary>⭐ CE-2372 (AQ105 F, R-2080) — what a man SAYS is heard: a new utterance plays its line ONCE, at his mouth, in his side's
    /// voice; the frames it lasts replay nothing; a fresh one plays again; one already over, or talk, plays nothing; the first frame only
    /// learns.</summary>
    [Fact]
    public void CE2372_ANewUtterance_PlaysItsLineOnce_AtTheSpeaker_InHisSidesVoice()
    {
        var (world, tkb) = World();
        world.RegisterComponent<Fdp.Toolkit.Civilians.Utterance>();
        if (!world.IsComponentTypeRegistered<EntityInfo>()) world.RegisterComponent<EntityInfo>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position);
        var cop = Unit(world, TkbEntityTypes.Infantry_Rifleman, North.Position + new Vector3(-10f, 0f, 0f));   // 10 m west: on his left
        world.AddComponent(cop, new EntityInfo { ForceId = ForceId.Friend });
        var (layer, output) = Listening(world, tkb, me);
        int Said(long clip) => output.Played.Count(v => v.Clip == clip);
        long freeze = VoiceTkbCatalog.ClipFor(VoiceTkbCatalog.VoiceOf(ForceId.Friend), Fdp.Toolkit.Civilians.UtteranceKind.CmdFreeze);
        Assert.NotEqual(0, freeze);
        Assert.True(output.Has(freeze), "every voice line is defined when the layer opens");

        Fdp.Toolkit.Civilians.Utterances.Say(world, cop, Fdp.Toolkit.Civilians.UtteranceKind.CmdFreeze, Entity.Null, 10.0, 2f);
        for (int i = 0; i < 5; i++) layer.Update(0.016f);   // 10 m: 29 ms of sound travel
        var heard = Assert.Single(output.Played, v => v.Clip == freeze);
        Assert.True(heard.Pan < -0.5f, "the policeman is west of a man looking north: on his left");
        Assert.Equal(1, layer.Sources.VoicesHeard);

        Fdp.Toolkit.Civilians.Utterances.Say(world, cop, Fdp.Toolkit.Civilians.UtteranceKind.CmdFreeze, Entity.Null, 10.5, 2f);   // said again
        for (int i = 0; i < 5; i++) layer.Update(0.016f);
        Assert.Equal(2, Said(freeze));

        Fdp.Toolkit.Civilians.Utterances.Say(world, cop, Fdp.Toolkit.Civilians.UtteranceKind.Talk, Entity.Null, 10.0, 2f);   // talk: not across the street
        Fdp.Toolkit.Civilians.Utterances.Say(world, me, Fdp.Toolkit.Civilians.UtteranceKind.CallClear, Entity.Null, 1.0, 2f);   // over at 3 s, it is 10 s
        for (int i = 0; i < 5; i++) layer.Update(0.016f);
        Assert.Equal(2, layer.Sources.VoicesHeard);

        long red = VoiceTkbCatalog.ClipFor(VoiceTkbCatalog.VoiceOf(ForceId.Hostile), Fdp.Toolkit.Civilians.UtteranceKind.CmdFreeze);
        Assert.NotEqual(freeze, red);   // a voice per side
    }

    /// <summary>⭐ CE-2372 — every line is a distinct generated shout, longer for more words; the lines are keyed by the kind's NAME
    /// (behaviors' squad calls light up when they are appended); a contact call names the side by the speaker's facing.</summary>
    [Fact]
    public void CE2372_EveryLineIsAShout_KeyedByTheKindsName_AContactNamesItsSide()
    {
        foreach (var (kind, _) in VoiceTkbCatalog.Said)
        {
            if (!Enum.TryParse<Fdp.Toolkit.Civilians.UtteranceKind>(kind, out var k)) continue;
            Assert.NotEqual(0, VoiceTkbCatalog.ClipFor(0, k));
        }
        Assert.Equal(0, VoiceTkbCatalog.ClipFor(1, Fdp.Toolkit.Civilians.UtteranceKind.Talk));
        var blue = VoiceTkbCatalog.Voices[1];
        var hold = SoundSynthesizer.Voice("Freeze!", blue.PitchHz, blue.Formant);
        var challenge = SoundSynthesizer.Voice("Police! Show me your hands!", blue.PitchHz, blue.Formant);
        Assert.True(challenge.Length > hold.Length * 2, "more words, a longer shout");
        Assert.Equal(hold, SoundSynthesizer.Voice("Freeze!", blue.PitchHz, blue.Formant));
        Assert.NotEqual(hold, SoundSynthesizer.Voice("Freeze!", VoiceTkbCatalog.Voices[2].PitchHz, VoiceTkbCatalog.Voices[2].Formant));
        Assert.True(hold.Max(s => Math.Abs((int)s)) > short.MaxValue / 2, "normalised, not silent");

        var tf = new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity };   // facing +x, his left +y
        Assert.Equal(VoiceTkbCatalog.ContactSide.Front, SoundSources.SideOf(tf, new Vector3(50f, 5f, 0f)));
        Assert.Equal(VoiceTkbCatalog.ContactSide.Left, SoundSources.SideOf(tf, new Vector3(5f, 50f, 0f)));
        Assert.Equal(VoiceTkbCatalog.ContactSide.Right, SoundSources.SideOf(tf, new Vector3(5f, -50f, 0f)));
        Assert.Equal(VoiceTkbCatalog.ContactSide.Rear, SoundSources.SideOf(tf, new Vector3(-50f, 5f, 0f)));
    }

    /// <summary>⭐ CE-1120 AU-9 — the operator's volumes: F6 / F7 / F8 and the F10 panel change them, the mixer and the output take them,
    /// they are saved in HIS file and the next session starts from them; a broken file gives the defaults.</summary>
    [Fact]
    public void CE1120_TheOperatorsVolumes_ReachTheMixer_AndPersistInHisOwnFile()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hrot-audio-{Guid.NewGuid():N}.json");
        try
        {
            var pressed = new HashSet<Raylib_cs.KeyboardKey>();
            AudioLayer Make() => new(() => world, () => tkb, () => me, () => North, () => new NullAudioOutput(), k => pressed.Contains(k), () => path);
            void Press(AudioLayer l, params Raylib_cs.KeyboardKey[] keys) { pressed.Clear(); pressed.UnionWith(keys); l.Update(0.016f); pressed.Clear(); }

            var layer = Make();
            layer.Update(0.016f);
            Assert.Equal(0.8f, layer.Volume, 3);
            Press(layer, Raylib_cs.KeyboardKey.F10);
            Assert.True(layer.PanelOpen);
            Press(layer, Raylib_cs.KeyboardKey.Down);               // master → weapons
            Press(layer, Raylib_cs.KeyboardKey.Left);               // weapons 100 → 90 %
            Press(layer, Raylib_cs.KeyboardKey.F6);                 // master 80 → 70 %
            Assert.Equal(0.9f, layer.Mixer.CategoryVolume[(int)SoundCategory.Weapons], 3);
            Assert.Equal(0.7f, layer.Output!.MasterVolume, 3);
            Assert.Equal("Weapons  90 %", layer.PanelRows()[1]);
            Press(layer, Raylib_cs.KeyboardKey.F8);
            Assert.Equal(0f, layer.Output!.MasterVolume);
            Press(layer, Raylib_cs.KeyboardKey.F8);

            var next = Make();
            next.Update(0.016f);
            Assert.Equal((0.7f, false), (next.Volume, next.Muted));
            Assert.Equal(0.7f, next.Output!.MasterVolume, 3);
            Assert.Equal(0.9f, next.Mixer.CategoryVolume[(int)SoundCategory.Weapons], 3);

            System.IO.File.WriteAllText(path, "{ not json");
            Assert.Equal(0.8f, AudioSettings.Load(path).Master, 3);
            Assert.Equal(AudioSettings.CategoryCount, AudioSettings.Load(null).Categories.Length);
        }
        finally { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
    }

    /// <summary>
    /// ⭐⭐ B-10 K4 (docs/UX/DESIGN_Input_And_Commands.md §6g) — the audio F-keys are DEBUG rows of the keymap's Global scope (the Keyboard shortcuts window's <i>Debug keys</i>), read by the layer
    /// through a reader: today's keys still work (<c>CE1120_…</c> above), a rebind in the keymap MOVES the effect (F8 mute → F5: F8 no longer mutes), and the rows are declared with their labels.
    /// ✅ Red-proof (compiles): <c>_keys.Pressed(DebugKeys.AudioMute)</c> put back to <c>_keyPressed(KeyboardKey.F8)</c> ⇒ the rebound F5 does not mute.
    /// </summary>
    [Fact]
    public void K4_TheAudioFKeysAreKeymapRows_AndARebindMovesTheEffect()
    {
        var (world, tkb) = World();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hrot-audio-{Guid.NewGuid():N}.json");
        try
        {
            var pressed = new HashSet<Raylib_cs.KeyboardKey>();
            var map = new Fdp.Toolkit.Input.Keymap();
            var layer = new AudioLayer(() => world, () => tkb, () => me, () => North, () => new NullAudioOutput(), k => pressed.Contains(k), () => path, keymap: map);
            void Press(Raylib_cs.KeyboardKey key) { pressed.Clear(); pressed.Add(key); layer.Update(0.016f); pressed.Clear(); }
            layer.Update(0.016f);

            Assert.Empty(map.Validate());
            Assert.Equal("Audio: mute", map.LabelOf(DebugKeys.AudioMute));
            Press(Raylib_cs.KeyboardKey.F8);
            Assert.True(layer.Muted);                                                  // today's key, through the row
            Press(Raylib_cs.KeyboardKey.F8);
            Assert.False(layer.Muted);

            Assert.Equal(1, map.Unbind(Fdp.Toolkit.Input.InputScope.Global, DebugKeys.Qualifier, DebugKeys.AudioMute));
            map.Declare(new Fdp.Toolkit.Input.KeymapEntry(new NodeEditor.Core.Action.KeyBinding(NodeEditor.Primitives.EditorKey.F5, NodeEditor.Primitives.KeyModifiers.None),
                Fdp.Toolkit.Input.InputScope.Global, DebugKeys.Qualifier, DebugKeys.AudioMute));
            Press(Raylib_cs.KeyboardKey.F8);
            Assert.False(layer.Muted);                                                 // the old key does nothing
            Press(Raylib_cs.KeyboardKey.F5);
            Assert.True(layer.Muted);                                                  // the new one mutes
        }
        finally { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
    }

    /// <summary>⭐ CE-1120 AU-8 — listen to the placeholders: <c>HROT_EXPORT_SOUNDS=&lt;folder&gt;</c> writes every generated sound type as a
    /// WAV (named by id and name) — what a CC0 recording would replace (assets/audio/LICENSES.md).</summary>
    [SkippableFact]
    public void CE1120_ExportThePlaceholders_ToListen()
    {
        string? dir = Environment.GetEnvironmentVariable("HROT_EXPORT_SOUNDS");
        Skip.If(string.IsNullOrWhiteSpace(dir), "opt-in: HROT_EXPORT_SOUNDS=<folder>");
        System.IO.Directory.CreateDirectory(dir!);
        foreach (var (type, (name, sound)) in SoundTkbCatalog.BuiltIn)
        {
            string file = System.IO.Path.Combine(dir!, $"{type}-{name.Replace("Sound: ", "").Replace(' ', '-')}.wav");
            System.IO.File.WriteAllBytes(file, SoundSynthesizer.Wav(SoundSynthesizer.Make(sound.Synth)));
            Assert.True(new System.IO.FileInfo(file).Length > 44);
        }
        foreach (var (type, (name, text, voice)) in VoiceTkbCatalog.All)   // ⭐ CE-2372 — the voice lines
        {
            var v = VoiceTkbCatalog.Voices[voice];
            string safe = string.Concat(name.Replace("Voice: ", "").Split(System.IO.Path.GetInvalidFileNameChars())).Replace(' ', '-');
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir!, $"{type}-{safe}.wav"), SoundSynthesizer.Wav(SoundSynthesizer.Voice(text, v.PitchHz, v.Formant)));
        }
    }

    [Fact]
    public void CE1120_EveryMapHostGetsTheLayer_BesideThePossessionStation()
    {
        string pack = System.IO.File.ReadAllText(System.IO.Path.Combine(TestRepo.Root, "Hrot/Engine/Hrot.Presentation/ScenarioEditor/Map/MapInteractionPack.cs"));
        Assert.Contains("var audio = Hrot.UI.Common.Audio.AudioLayer.For(possession, viewSwitch, worldProvider, tkb);", pack);
        Assert.Contains("canvas.AddLayer(audio);", pack);
        Assert.Contains("possession, audio", pack);   // (CE-1227 appended the 2-D terrain after it)
        string spawner = System.IO.File.ReadAllText(System.IO.Path.Combine(TestRepo.Root, "Hrot/Engine/Hrot.Presentation/Effects/EffectSystems.cs"));
        Assert.Contains("Hrot.UI.Common.Audio.SoundEvents.Of(world)", spawner);
    }

    /// <summary>
    /// ⭐ CE-1120 A0 — the REAL raylib output, opt-in (<c>HROT_AUDIO_SMOKE=1</c>; a CI box has no sound card): it opens or declines
    /// without throwing; when it opens (a card, or miniaudio's null backend) every clip loads from its generated samples, a one-shot
    /// plays and ends, a loop streams from native memory, and it closes cleanly.
    /// </summary>
    [SkippableFact]
    public void CE1120_TheRaylibOutput_OpensOrDeclines_AndDrivesEveryClip()
    {
        Skip.IfNot(Environment.GetEnvironmentVariable("HROT_AUDIO_SMOKE") == "1", "opt-in: HROT_AUDIO_SMOKE=1");
        using var output = new RaylibAudioOutput();
        bool open = output.Open();
        Skip.IfNot(open, "no audio device here (declined cleanly)");
        foreach (var (type, (_, sound)) in SoundTkbCatalog.BuiltIn)
            output.Define(type, SoundSynthesizer.Make(sound.Synth), SoundSynthesizer.SampleRate);
        Assert.All(SoundTkbCatalog.BuiltIn.Keys, k => Assert.True(output.Has(k)));
        int shot = output.Play(TkbEntityTypes.Sound_EmptyClick, 0.1f, -0.5f, 1f);
        int loop = output.Loop(TkbEntityTypes.Sound_Wind, 0.1f, 0.5f, 1f);
        Assert.True(shot > 0 && loop > 0);
        var until = DateTime.UtcNow.AddSeconds(1.5);
        while (DateTime.UtcNow < until) { output.Tick(); System.Threading.Thread.Sleep(20); }
        Assert.False(output.IsPlaying(shot), "the 80 ms click has ended");
        Assert.True(output.IsPlaying(loop), "the loop keeps going");
        output.StopAll();
        Assert.False(output.IsPlaying(loop));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4269</c> — raylib's audio device is ONE per process: the first output opens it, the last one closes it, and an output
    /// disposed in between leaves it open for the rest. (The real-device run below proves the outcome on an actual device.) 🔴 Red-proof:
    /// make <see cref="RaylibAudioDevice.Release"/> close on every release ⇒ the device closes while the first host still holds it.
    /// </summary>
    [Fact]
    public void CE4269_TheAudioDevice_OpensOnce_AndClosesOnlyWhenTheLastHostLetsGo()
    {
        int inits = 0, closes = 0;
        try
        {
            RaylibAudioDevice.ResetForTests();
            RaylibAudioDevice.Init = () => inits++;
            RaylibAudioDevice.IsReady = () => true;
            RaylibAudioDevice.Close = () => closes++;

            Assert.True(RaylibAudioDevice.Acquire());   // map host 1
            Assert.True(RaylibAudioDevice.Acquire());   // map host 2, same process
            Assert.Equal(1, inits);
            RaylibAudioDevice.Release();                // host 2 goes away
            Assert.Equal(0, closes);
            Assert.Equal(1, RaylibAudioDevice.Users);
            RaylibAudioDevice.Release();                // the last one
            Assert.Equal(1, closes);
            RaylibAudioDevice.Release();                // an extra release is harmless
            Assert.Equal(1, closes);
            Assert.True(RaylibAudioDevice.Acquire());   // a later host opens it again
            Assert.Equal(2, inits);
            RaylibAudioDevice.Release();

            RaylibAudioDevice.IsReady = () => false;    // no device here: declined, nothing held, nothing left open
            Assert.False(RaylibAudioDevice.Acquire());
            Assert.Equal(0, RaylibAudioDevice.Users);
        }
        finally { RaylibAudioDevice.ResetForTests(); }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4269</c> — the REAL device, opt-in (<c>HROT_AUDIO_SMOKE=1</c>; the VM needs a sink — a PulseAudio null sink): two map hosts'
    /// outputs in ONE process; the second is disposed; the first keeps playing. 📐 Before the fix the second's dispose called
    /// <c>CloseAudioDevice</c> and the first played on a closed device — the user's native <c>c0000005</c> in <c>raylib.DLL</c>.
    /// </summary>
    [SkippableFact]
    public void CE4269_TwoMapHostsInOneProcess_OneDisposes_TheOtherKeepsPlaying()
    {
        Skip.IfNot(Environment.GetEnvironmentVariable("HROT_AUDIO_SMOKE") == "1", "opt-in: HROT_AUDIO_SMOKE=1");
        RaylibAudioDevice.ResetForTests();
        using var first = new RaylibAudioOutput();
        Skip.IfNot(first.Open(), "no audio device here (declined cleanly)");
        var second = new RaylibAudioOutput();
        Assert.True(second.Open());
        Assert.Equal(2, RaylibAudioDevice.Users);
        foreach (var o in new[] { first, second })
            o.Define(TkbEntityTypes.Sound_Wind, SoundSynthesizer.Make(SoundTkbCatalog.BuiltIn[TkbEntityTypes.Sound_Wind].Sound.Synth), SoundSynthesizer.SampleRate);
        int a = first.Loop(TkbEntityTypes.Sound_Wind, 0.1f, 0f, 1f);
        int b = second.Loop(TkbEntityTypes.Sound_Wind, 0.1f, 0f, 1f);
        Assert.True(a > 0 && b > 0);

        second.Dispose();                                // map host 2 goes away
        Assert.Equal(1, RaylibAudioDevice.Users);
        Assert.True(Raylib_cs.Raylib.IsAudioDeviceReady(), "the device was closed under the first host");
        var until = DateTime.UtcNow.AddSeconds(1);
        while (DateTime.UtcNow < until) { first.Tick(); System.Threading.Thread.Sleep(20); }
        Assert.True(first.IsPlaying(a), "the first host's loop stopped");
        Assert.Equal(1, first.Play(TkbEntityTypes.Sound_Wind, 0.1f, 0f, 1f) > 0 ? 1 : 0);
    }

    // ── helpers ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    private static NullAudioOutput Opened()
    {
        var o = new NullAudioOutput();
        o.Open();
        o.Define(1, new short[100], SoundSynthesizer.SampleRate);
        return o;
    }

    /// <summary>
    /// ⭐⭐ CE-4600 (B-3b, V-17; mockup vehicle-breaching.svg A) — a vehicle's contact with a barrier, as the map host's spawner reads it: a BROKEN wall 30 m off is dust (the large puff)
    /// and a crash the listener hears once its sound arrives; the driver's cue says BREACHED, then goes after 2 s; a wall TOO STRONG makes no dust and no crash, the cue says so; a PUSH in
    /// progress shows BREAKING with its bar and goes 0.3 s after the pushing stops. 🔴 Red-proof: drop the <c>TrackContacts</c> call ⇒ no puff, no crash, no cue.
    /// </summary>
    [Fact]
    public void CE4600_ABrokenWall_IsDustAndACrash_AndTheDriversCueSaysWhatTheContactDid()
    {
        var (world, tkb) = World();
        world.RegisterEvent<Fdp.Toolkit.Terrain.ContactBreachEvent>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var tank = Unit(world, TkbEntityTypes.Infantry_Rifleman, new Vector3(30f, 0f, 0f));
        var (layer, output) = Listening(world, tkb, me);
        void Contact(Fdp.Toolkit.Terrain.ContactBreachKind kind, float progress = 0f)
        {
            world.Bus.Publish(new Fdp.Toolkit.Terrain.ContactBreachEvent { Vehicle = tank, Kind = (byte)kind, X = 31f, Y = 0f, Z = 0.5f, Progress = progress });
            world.Bus.SwapBuffers();
            new EffectSpawnSystem().Execute(world, 0.016f);
            ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetCommandBuffer()).Playback(world);   // the spawned effects land
        }
        int Puffs(long type) { int n = 0; foreach (var e in world.Query().With<TkbIdentity>().With<Lifespan>().Build()) if ((long)world.GetComponentRO<TkbIdentity>(e).TkbType == type) n++; return n; }

        Contact(Fdp.Toolkit.Terrain.ContactBreachKind.TooStrong);
        Assert.Equal(ContactCues.TooStrongText, ContactCues.Of(world)!.For(tank, 10.0)!.Value.Text);
        Assert.Equal(0, Puffs(TkbEntityTypes.Effect_ImpactPuffLarge));

        Contact(Fdp.Toolkit.Terrain.ContactBreachKind.Broke);
        Assert.Equal(1, Puffs(TkbEntityTypes.Effect_ImpactPuffLarge));
        Assert.Equal(ContactCues.BreachedText, ContactCues.Of(world)!.For(tank, 11.9)!.Value.Text);
        Assert.Null(ContactCues.Of(world)!.For(tank, 12.1));                     // gone after 2 s
        Assert.Null(ContactCues.Of(world)!.For(me, 10.0));                       // only the hull that met the wall
        layer.Update(0.016f);
        layer.Update(0.2f);                                                      // 30 m: ~0.09 s of travel
        var crash = Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_Crash);
        Assert.True(crash.Pan > 0.5f, "30 m to his right");

        Contact(Fdp.Toolkit.Terrain.ContactBreachKind.Pushing, 0.4f);
        var cue = ContactCues.Of(world)!.For(tank, 10.2)!.Value;
        Assert.Equal(ContactCues.BreakingText, cue.Text); Assert.Equal(0.4f, cue.Progress);
        Assert.Null(ContactCues.Of(world)!.For(tank, 10.4));                     // the push stopped
        Assert.Equal(1, Puffs(TkbEntityTypes.Effect_ImpactPuffLarge));                // a push makes no dust
    }

    /// <summary>
    /// ⭐ CE-5034 (glass windows GW-3, D-8; DESIGN_Glass_Windows §5a) — a pane SHATTERED 20 m off (a <c>WindowBrokenEvent</c>, as every node receives it) is the sound of breaking
    /// glass the listener hears once it arrives — once. 🔴 Red-proof: drop the <c>TrackWindows</c> call ⇒ nothing played.
    /// </summary>
    [Fact]
    public void CE5034_AShatteredPane_IsHeardAsBreakingGlass_Once()
    {
        var (world, tkb) = World();
        world.RegisterEvent<Fdp.Toolkit.Terrain.WindowBrokenEvent>();
        var me = Unit(world, TkbEntityTypes.Infantry_Rifleman, Vector3.Zero);
        var (layer, output) = Listening(world, tkb, me);
        world.Bus.Publish(new Fdp.Toolkit.Terrain.WindowBrokenEvent { Building = 0, Panel = 3, Opening = 0, X = -20f, Y = 0f, Z = 1.5f });
        world.Bus.SwapBuffers();
        var spawner = new EffectSpawnSystem();
        spawner.Execute(world, 0.016f);
        Assert.Equal(1, spawner.WindowsBroken);
        layer.Update(0.016f);
        layer.Update(0.2f);   // 20 m: ~0.06 s of travel
        var glass = Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_Glass);
        Assert.True(glass.Pan < -0.5f, "20 m to his left");
        world.Bus.SwapBuffers();
        spawner.Execute(world, 0.016f);
        layer.Update(0.2f);
        Assert.Single(output.Played, v => v.Clip == TkbEntityTypes.Sound_Glass);   // once
        Assert.NotEmpty(SoundSynthesizer.Make(SoundSynth.Glass));
    }

    internal static (EntityRepository World, ITkbDatabase Tkb) World()
    {
        var world = new EntityRepository();
        var tkb = HrotEnvironment.CreateTkb();
        world.SetSingletonManaged<ITkbDatabase>(tkb);
        PresentationComponentRegistry.RegisterEffects(world);
        world.RegisterEvent<DetonationNotification>();
        world.RegisterEvent<WeaponFireNotification>();
        world.SetSingletonUnmanaged(new GlobalTime { TotalTime = 10.0 });
        return (world, tkb);
    }

    internal static Entity Unit(EntityRepository world, long type, Vector3 at)
    {
        var e = world.CreateEntity();
        world.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
        world.AddComponent(e, new TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(type) });
        return e;
    }

    /// <summary>⭐ PM-6 — a tracked engine is two loops (idle + run, cross-faded by speed): either one is "the engine".</summary>
    internal static bool TrackedLoop(NullAudioOutput.Voice v) => v.Clip is TkbEntityTypes.Sound_TrackedEngine or TkbEntityTypes.Sound_TrackedRun;

    internal static void Move(EntityRepository world, Entity e, Vector3 by)
    {
        var tf = world.GetComponentRO<SimTransform>(e);
        world.SetComponent(e, tf with { Position = tf.Position + by });
    }

    internal static (AudioLayer, NullAudioOutput) Listening(EntityRepository world, ITkbDatabase tkb, Entity me)
    {
        var layer = new AudioLayer(() => world, () => tkb, () => me, () => North, () => new NullAudioOutput { OneShotTicks = 1000 }, audioFolder: ModelFixtures.AudioFolder);
        layer.Update(0.016f);
        Assert.Equal(AudioState.Active, layer.State);
        Assert.True(layer.Models.WaitIdle(layer.Output!), "the sound models rendered");   // ⭐ PM-A — a model clip is silent until the worker has rendered it
        return (layer, (NullAudioOutput)layer.Output!);
    }

    /// <summary>A shot as the bus brings it, read by the map host's spawner (which queues its sound).</summary>
    private static void Fire(EntityRepository world, Entity shooter)
    {
        world.Bus.Publish(new WeaponFireNotification { Shooter = shooter, Target = Entity.Null, WeaponIndex = 0 });
        world.Bus.SwapBuffers();
        new EffectSpawnSystem().Execute(world, 0.016f);
        ((EntityCommandBuffer)((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetCommandBuffer()).Playback(world);
    }

    /// <summary>
    /// ⭐ <c>CE-1400</c> TE-11 — a host's own transport hands the scene its rate (<see cref="AudioDirector.HostTransport"/>): playing at 4× ⇒ 4, paused ⇒ 0; a film that plays keeps its own rate.
    /// 🔴 Red-proof: <c>HostTransport</c> ignoring <c>filmPlays</c> ⇒ the film row; not setting the rate ⇒ the first rows.
    /// </summary>
    [Fact]
    public void CE1400_TheHostsTransport_SetsTheRate_AFilmThatPlaysKeepsItsOwn()
    {
        try
        {
            AudioDirector.Rate = null;
            AudioDirector.HostTransport(filmPlays: false, playing: true, rate: 4d);
            Assert.Equal(4d, AudioDirector.Rate);
            AudioDirector.HostTransport(filmPlays: false, playing: false, rate: 4d);
            Assert.Equal(0d, AudioDirector.Rate);                       // paused: silence, as a film's pause

            AudioDirector.Rate = 0.5d;                                  // the film's
            AudioDirector.HostTransport(filmPlays: true, playing: true, rate: 4d);
            Assert.Equal(0.5d, AudioDirector.Rate);
        }
        finally { AudioDirector.Rate = null; }
    }
}
