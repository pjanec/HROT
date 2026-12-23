using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis3D;
using Hrot.Core.Tkb;
using Raylib_cs;
using Hrot.Map.Common;

namespace Hrot.UI.Common.Audio
{
    /// <summary>The audio layer's state (docs/designs/audio/DESIGN_FPS_Audio.md §1 state diagram).</summary>
    public enum AudioState : byte
    {
        /// <summary>No unit held: nothing runs, the device is never opened.</summary>
        Idle = 0,
        /// <summary>A unit is held and the device plays.</summary>
        Active = 1,
        /// <summary>A unit is held but this machine has no sound device (headless, CI, no card): FPS runs unchanged (AU-6).</summary>
        Silent = 2,
    }

    /// <summary>
    /// ⭐ CE-1120 (docs/designs/audio/DESIGN_FPS_Audio.md AU-3, §1) — the sound of the scene, ONLY while this map host's
    /// <see cref="Map3D.PossessionStation"/> holds a unit (⭐ CE-1137 — or, when the operator turned on Settings ▸ Sound in the 3-D view,
    /// in the 3-D view from the camera): the first time it does, the device opens and every sound type is defined (a file
    /// when its <c>SoundDto</c> names one, else the generated placeholder); the ear is the FPS camera; losing the unit stops every voice.
    /// Attached on every map host by <c>MapInteractionPack.AttachMapLayers</c> beside the station. Keys while in FPS: F6 / F7 volume
    /// down / up, F8 mute, F9 a left-then-right test click (the A0 check of which side is which), F10 the sound panel (↑ ↓ pick master or
    /// a category, ← → change it). The volumes are the operator's (<see cref="AudioSettings"/>, AU-9), loaded on the first possess and
    /// saved on every change.
    /// </summary>
    public sealed class AudioLayer : IMapLayer, IDisposable
    {
        /// <summary>⭐ <c>CE-4089</c> — where sound files named by a <c>SoundDto</c> are looked up: the NAS's <c>assets/audio</c>
        /// (<see cref="Fdp.Toolkit.Orchestration.ContentLayout.AudioAssets"/>; a dev start seeds it from the repository). ⛔ Not beside the executable.</summary>
        public static string AssetFolder => Fdp.Core.EnvVars.Read(Fdp.Core.EnvVars.HrotAudioAssets) is { Length: > 0 } over ? over : Fdp.Toolkit.Orchestration.ContentLayout.AudioAssets(Fdp.Toolkit.Orchestration.ContentLayout.NasRoot);

        /// <summary>⭐ R-1065 — overrides <see cref="AssetFolder"/> (the tests' temp folder; never set in a product run).</summary>
        public const string AudioFolderEnvVar = "HROT_AUDIO_ASSETS";

        private readonly Func<EntityRepository?> _world;
        private readonly Func<ITkbDatabase?> _tkb;
        private readonly Func<Entity> _held;
        private readonly Func<Ear?> _ear;
        private readonly Func<bool> _cameraSound;   // ⭐ CE-1137 — no unit held, yet the operator wants the scene heard from the camera
        private readonly Func<IAudioOutput> _makeOutput;
        private readonly Func<KeyboardKey, bool> _keyPressed;
        private readonly Fdp.Toolkit.Input.KeymapReader _keys;   // ⭐ B-10 K4 (§6g) — the F-keys are the keymap's debug rows (Global, "debug"), read here

        /// <summary>⭐ B-10 K4 — the keyboard (<c>Func&lt;KeyboardKey,bool&gt;</c>: Raylib's, or a rail's) as a device for the keymap's rows; only presses are asked.</summary>
        private sealed class PressedKeys(Func<KeyboardKey, bool> pressed) : Fdp.Toolkit.Input.IChordInput
        {
            public NodeEditor.Primitives.KeyModifiers Modifiers => NodeEditor.Primitives.KeyModifiers.None;
            public bool IsDown(NodeEditor.Primitives.EditorKey source) => false;
            public bool IsPressed(NodeEditor.Primitives.EditorKey source, bool allowRepeat = false)
                => Fdp.Presentation.Input.RaylibKeyCodes.Of(source) is var code && code != 0 && pressed((KeyboardKey)code);
            public float Value(NodeEditor.Primitives.EditorKey source) => 0f;
        }
        private IAudioOutput? _output;
        private EntityRepository? _listening;
        private double _now;
        private bool _verifyWarm;
        private readonly Func<string?> _settingsPath;
        private AudioSettings? _settings;
        private int _panelRow;
        private double _shownUntil;
        private int _testStep;
        private double _testAt;

        /// <param name="held">The unit this station holds (<c>PossessionStation.Unit</c>), Null when none.</param>
        /// <param name="ear">Where the FPS camera is and looks; null when there is no 3-D camera.</param>
        /// <param name="output">Makes the output on the first possess; default: raylib's when a window runs and
        /// <c>HROT_AUDIO</c> is not 0, else <see cref="NullAudioOutput"/> with no device.</param>
        /// <param name="keyPressed">The keyboard; default raylib's while a window runs.</param>
        /// <param name="audioFolder">The audio asset folder: the sounds' WAV files are read from and written to it, the sound models (<c>*.json</c>) are in its <c>models</c> folder; default the NAS's <c>assets/audio</c> (R-1065).</param>
        /// <param name="settingsPath">Where the operator's settings file is; null (the default) keeps them for the process only.</param>
        public AudioLayer(Func<EntityRepository?> world, Func<ITkbDatabase?> tkb, Func<Entity> held, Func<Ear?> ear,
                          Func<IAudioOutput>? output = null, Func<KeyboardKey, bool>? keyPressed = null, Func<string?>? settingsPath = null,
                          Func<bool>? cameraSound = null, Fdp.Toolkit.Input.Keymap? keymap = null, Func<string>? audioFolder = null)
        {
            _cameraSound = cameraSound ?? (() => false);
            _settingsPath = settingsPath ?? (() => null);
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _tkb = tkb ?? throw new ArgumentNullException(nameof(tkb));
            _held = held ?? throw new ArgumentNullException(nameof(held));
            _ear = ear ?? throw new ArgumentNullException(nameof(ear));
            _makeOutput = output ?? DefaultOutput;
            _keyPressed = keyPressed ?? (k => Raylib.IsWindowReady() && global::Fdp.Presentation.Raylib.WindowInput.IsKeyPressed(k));
            _keys = DebugKeys.Reader(keymap ?? Fdp.Toolkit.Input.Keymap.Process, new PressedKeys(_keyPressed));
            Models = new SoundClipLibrary(audioFolder ?? (() => AssetFolder));
            Mixer = new SoundMixer { Models = Models };
            Sources = new SoundSources(tkb, Mixer);
        }

        /// <summary>⭐ CE-1120 — for the station: the layer reads the station's unit and its 3-D camera.</summary>
        public static AudioLayer For(Map3D.PossessionStation station, MapViewSwitch view, Func<EntityRepository?> world, Func<ITkbDatabase?> tkb)
            => new(world, tkb, () => station.InFps ? station.Unit : Entity.Null,
                   () => view.Is3D ? new Ear(view.Camera3D.Eye, view.Camera3D.Forward) : Ear2D(view),
                   settingsPath: AudioSettings.DefaultPath,
                   // ⭐ CE-1137 — Settings ▸ Sound; ⭐ CE-4038 B11 (R-4059) — in the 2-D view too, and a film take's switch over it
                   cameraSound: () => AudioDirector.CameraSound);

        /// <summary>
        /// ⭐ CE-4038 B11 (docs/DESIGN_Film_Director.md §4c, D-14; R-4059) — the 2-D map's ear: at the view's centre, as high as half the visible
        /// width, so a wide view hears only the loud things (the same spatializer, no new rule). The map is north-up (CE-1040): the ear looks
        /// north, so east is to its right.
        /// </summary>
        public static Ear Ear2D(MapViewSwitch view)
        {
            var pose = view.CurrentPose;   // the overhead pose that shows what the 2-D view shows
            float aspect = Raylib.IsWindowReady() && Raylib.GetScreenHeight() > 0 ? Raylib.GetScreenWidth() / (float)Raylib.GetScreenHeight() : 16f / 9f;
            float halfWidth = pose.Distance * MathF.Tan(view.Camera3D.FovyDegrees * MathF.PI / 360f) * aspect;
            return new Ear(pose.LookAt + new Vector3(0f, 0f, halfWidth), Vector3.UnitY);
        }

        private static IAudioOutput DefaultOutput()
            => !SoundVerifyLog.Enabled && EnvVars.Read(EnvVars.HrotAudio) != "0" && Raylib.IsWindowReady()
                ? new RaylibAudioOutput()
                : SoundVerifyLog.Enabled ? new NullAudioOutput { OneShotTicks = 20 } : new NullAudioOutput { Opens = false };   // ⭐ R-4277 — a verify run hears the scene into a recording output

        public string Name => "Sound";
        public int LayerBitIndex => -1;

        public AudioState State { get; private set; }
        public SoundMixer Mixer { get; }
        /// <summary>⭐ PM-A (R-1064) — the sounds that are a measured model: rendered on a worker at device open, silent until ready.</summary>
        public SoundClipLibrary Models { get; }
        public SoundSources Sources { get; }

        /// <summary>The output once made (rails read the null output's record).</summary>
        public IAudioOutput? Output => _output;

        /// <summary>The operator's settings (AU-9) — loaded on the first possess.</summary>
        public AudioSettings Settings => _settings ??= LoadSettings();

        /// <summary>The operator's master volume, 0…1, and mute.</summary>
        public float Volume => Settings.Master;
        public bool Muted => Settings.Muted;

        /// <summary>The sound panel (F10) is open; its selected row (0 master, then each <c>SoundCategory</c>).</summary>
        public bool PanelOpen { get; private set; }
        public int PanelRow => _panelRow;

        public void Update(float dt)
        {
            _now += Math.Max(0f, dt);
            var w = _world();
            var unit = _held();
            // ⭐ CE-1137 — with no unit held, the camera may still listen (Settings ▸ Sound in the 3-D view): no "own" sounds then
            bool camera = (unit.IsNull || w == null || !w.IsAlive(unit)) && (_cameraSound() || SoundVerifyLog.Enabled);   // ⭐ R-4277 — a verify run listens with no unit held
            if (camera) unit = Entity.Null;
            if (w == null || (!camera && (unit.IsNull || !w.IsAlive(unit))))
            {
                if (State != AudioState.Idle) Deactivate();
                return;
            }
            if (State == AudioState.Idle) Activate(w);
            Record(w);
            if (State != AudioState.Active || _output == null || (SoundVerifyLog.Listener ?? _ear()) is not { } ear) return;
            if (SoundVerifyLog.Enabled)
            {
                SoundVerifyLog.SimNow = Fdp.Toolkit.Time.SimClock.TotalTimeOf(w);
                if (!_verifyWarm) { Models.WaitIdle(_output); _verifyWarm = true; }   // ⭐ R-4277 — a verify run hears every sound from its first frame: the clips are made (once, here) before the scene is heard
            }
            Keys();
            ApplySettings();   // ⭐ CE-4038 B11 — POST /audio changes the shared settings; they reach the output on the next frame
            // ⭐ CE-1305 TE-11 (§11v A2) — the director's playback rate rules what is heard; ⛔ not while a film is captured: then every sound is logged at its
            //   natural level and the offline track applies the same rule per pass (a captured frame takes ~0.8 s of wall time, so live hearing means nothing)
            Mixer.Rate = AudioDirector.Recorder != null ? 1d : AudioDirector.Rate ?? 1d;
            Models.Pump(_output);   // ⭐ PM-A — the clips the worker finished since the last frame
            Sources.Collect(w, unit, ear, _now, dt, _output);
            Test(ear);
            Mixer.Update(_output, _now, ear);
            if (SoundVerifyLog.Enabled) SoundVerifyLog.Diagnostics = $"state {State}, shots heard {Sources.ShotsHeard} (queued {SoundEvents.Of(w)?.ShotsQueued}), crashes heard {Sources.CrashesHeard} (queued {SoundEvents.Of(w)?.CrashesQueued}), glass heard {Sources.GlassHeard} (queued {SoundEvents.Of(w)?.GlassesQueued}), recent shots on this world {Hrot.UI.Common.Effects.RecentShots.Of(w)?.Count}, footfalls {Sources.FootfallsHeard}, fires {Sources.FiresHeard}";
        }

        private void Activate(EntityRepository w)
        {
            _output ??= _makeOutput();
            if (!_output.IsOpen && !_output.Open()) { State = AudioState.Silent; return; }
            DefineClips();
            ApplySettings();
            SoundEvents.Listen(w);
            _listening = w;
            State = AudioState.Active;
        }

        /// <summary>
        /// ⭐ CE-4038 B11 (§4c) — while the director captures a film, every sound goes through a <see cref="RecordingAudioOutput"/> into its
        /// <see cref="SoundTrack"/>; with no device (a cloud VM) the scene is still heard by the track, through an output that plays nothing.
        /// </summary>
        private void Record(EntityRepository w)
        {
            if (AudioDirector.Recorder is { } track)
            {
                track.CategoryOf ??= clip => SoundTkbCatalog.SoundOf(_tkb(), SoundClipLibrary.TypeOf(clip))?.Category;   // ⭐ CE-1305 TE-11 — the track's rule needs each cue's kind
                if (_output is RecordingAudioOutput r && ReferenceEquals(r.Track, track)) return;
                if (State == AudioState.Idle) return;
                if (_output != null) Mixer.Clear(_output);
                var inner = _output is RecordingAudioOutput old ? old.Inner : _output;
                if (inner == null || !inner.IsOpen) { inner = new NullAudioOutput(); inner.Open(); }
                _output = new RecordingAudioOutput(inner, track);
                DefineClips();
                ApplySettings();
                if (State == AudioState.Silent) { SoundEvents.Listen(w); _listening = w; State = AudioState.Active; }
            }
            else if (_output is RecordingAudioOutput rec)
            {
                Mixer.Clear(_output);
                _output = rec.Inner;
                if (!_output.IsOpen || _output is NullAudioOutput) { Deactivate(); State = AudioState.Silent; }
            }
        }

        private void Deactivate()
        {
            if (_output != null) Mixer.Clear(_output);
            if (_listening != null) SoundEvents.Release(_listening);
            _listening = null;
            Sources.Reset();
            State = AudioState.Idle;
        }

        /// <summary>⭐ R-1065 — a sound's file name: its TKB sound's name made safe (letters and digits, other runs become one "_").</summary>
        public static string FileNameOf(string soundName)
        {
            var sb = new System.Text.StringBuilder(soundName.Length);
            bool gap = false;
            foreach (char c in soundName)
            {
                if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9') { if (gap && sb.Length > 0) sb.Append('_'); sb.Append(c); gap = false; }
                else gap = true;
            }
            return sb.Length == 0 ? "sound" : sb.ToString();
        }

        /// <summary>
        /// ⭐ R-1065 / R-1064 — every sound the layer plays, ONE path (<see cref="SoundClipLibrary"/>): its file <c>&lt;AssetFolder&gt;/&lt;name&gt;.wav</c> is loaded when it is there and fresh (or hand-placed),
        /// else the sound is rendered on a worker (a model when its TKB sound names one, else its synth sound), written there, and defined; silent until ready. Covers the built-in effects, the animals and the voice lines.
        /// Two sounds with the same name get their type id appended (so the files never collide).
        /// </summary>
        private void DefineClips()
        {
            if (_output == null) return;
            var tkb = _tkb();
            var all = new List<(long Type, string Name, Func<string, SoundClipLibrary.Source> Make)>();
            foreach (var type in SoundTkbCatalog.BuiltIn.Keys)
            {
                var s = SoundTkbCatalog.SoundOf(tkb, type);
                if (s == null) continue;
                if (s.Model.Length > 0) { string m = s.Model; all.Add((type, SoundTkbCatalog.BuiltIn[type].Name, file => SoundClipLibrary.Source.OfModel(file, m))); }
                else if (s.Synth != SoundSynth.None) { var synth = s.Synth; all.Add((type, SoundTkbCatalog.BuiltIn[type].Name, file => SoundClipLibrary.Source.OfSynth(file, synth.ToString(), () => SoundSynthesizer.Make(synth)))); }
            }
            // ⭐ CE-4623 (animals AU-8, AR-7) — the animal sounds 7800-7895
            foreach (var (type, species, line) in AnimalSoundCatalog.All())
            {
                var s = AnimalSoundCatalog.SoundOf(tkb, type);
                if (s == null) continue;
                int sp = species, ln = line;
                if (s.Model.Length > 0) { string m = s.Model; all.Add((type, $"Animal s{sp} l{ln}", file => SoundClipLibrary.Source.OfModel(file, m))); }
                else all.Add((type, $"Animal s{sp} l{ln}", file => SoundClipLibrary.Source.OfSynth(file, $"animal {sp} {ln}", () => SoundSynthesizer.Animal(sp, ln))));
            }
            // ⭐ CE-2372 (AQ105 F) — the voice lines: the words shouted in the speaker's voice
            foreach (var (type, line) in VoiceTkbCatalog.All)
            {
                if (VoiceTkbCatalog.SoundOf(tkb, type) == null) continue;
                var voice = VoiceTkbCatalog.Voices[line.Voice]; string text = line.Text;
                all.Add((type, line.Name, file => SoundClipLibrary.Source.OfSynth(file, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"voice {voice.PitchHz:R} {voice.Formant:R} {text}"),
                    () => SoundSynthesizer.Voice(text, voice.PitchHz, voice.Formant))));
            }
            var count = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var (_, name, _) in all) { string n = FileNameOf(name); count[n] = count.GetValueOrDefault(n) + 1; }
            foreach (var (type, name, make) in all)
            {
                string file = FileNameOf(name);
                if (count[file] > 1) file += "_" + type.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Models.Define(_output, type, make(file));
            }
        }

        private void Keys()
        {
            if (_output == null) return;
            // ⭐ B-10 K1 (CE-4282) — the audio keys are the MAP's: only while the map has the keyboard, so F8 / F9 no longer fire while a
            //   focused graph editor takes them as next-error / breakpoint. (The default reader is raw Raylib; an injected one is a rail's.)
            if (!Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard) return;
            var s = Settings;
            bool changed = false;
            if (_keys.Pressed(DebugKeys.AudioMasterDown)) { s.Master = Step(s.Master, -1); changed = true; }
            if (_keys.Pressed(DebugKeys.AudioMasterUp)) { s.Master = Step(s.Master, +1); s.Muted = false; changed = true; }
            if (_keys.Pressed(DebugKeys.AudioMute)) { s.Muted = !s.Muted; changed = true; }
            if (_keys.Pressed(DebugKeys.AudioTest)) { _testStep = 1; _testAt = _now; }
            if (_keys.Pressed(DebugKeys.AudioPanel)) { PanelOpen = !PanelOpen; _shownUntil = _now + 1.5; }
            if (PanelOpen)
            {
                int rows = 1 + AudioSettings.CategoryCount;
                if (_keys.Pressed(DebugKeys.AudioRowNext)) _panelRow = (_panelRow + 1) % rows;
                if (_keys.Pressed(DebugKeys.AudioRowPrevious)) _panelRow = (_panelRow + rows - 1) % rows;
                int dir = _keys.Pressed(DebugKeys.AudioLevelUp) ? 1 : _keys.Pressed(DebugKeys.AudioLevelDown) ? -1 : 0;
                if (dir != 0)
                {
                    if (_panelRow == 0) { s.Master = Step(s.Master, dir); if (dir > 0) s.Muted = false; }
                    else s.Categories[_panelRow - 1] = Step(s.Categories[_panelRow - 1], dir);
                    changed = true;
                }
            }
            if (!changed) return;
            ApplySettings();
            s.Save(_settingsPath());
            _shownUntil = _now + 1.5;
        }

        private static float Step(float v, int dir) => MathF.Round(Math.Clamp(v + 0.1f * dir, 0f, 1f) * 10f) / 10f;

        private AudioSettings LoadSettings()
        {
            string? path = null;
            try { path = _settingsPath(); } catch (Exception) { }
            return AudioPreferences.For(path);   // ⭐ CE-1137 — one object per file, shared with the Settings menu
        }

        /// <summary>The settings into the output (master, mute) and the mixer (per category).</summary>
        private void ApplySettings()
        {
            var s = Settings;
            if (_output != null) _output.MasterVolume = s.Muted ? 0f : s.Master;
            for (int i = 0; i < Mixer.CategoryVolume.Length && i < s.Categories.Length; i++) Mixer.CategoryVolume[i] = s.Categories[i];
        }

        /// <summary>A0 — a click 90° to the LEFT of the ear, then one to the RIGHT half a second later.</summary>
        private void Test(in Ear ear)
        {
            if (_testStep == 0) return;
            var fwd = new Vector3(ear.Forward.X, ear.Forward.Y, 0f);
            fwd = fwd.LengthSquared() > 1e-6f ? Vector3.Normalize(fwd) : Vector3.UnitY;
            var right = new Vector3(fwd.Y, -fwd.X, 0f);
            if (_testStep == 1)
            {
                Mixer.Request(TkbEntityTypes.Sound_EmptyClick, ear.Position - right * 5f, true, 1f, 1f, SoundTkbCatalog.PriorityOwn, _now, 0.0);
                _testStep = 2;
            }
            else if (_now - _testAt >= 0.5)
            {
                Mixer.Request(TkbEntityTypes.Sound_EmptyClick, ear.Position + right * 5f, true, 1f, 1f, SoundTkbCatalog.PriorityOwn, _now, 0.0);
                _testStep = 0;
            }
        }

        public void Draw(RenderContext ctx) { }

        /// <summary>The volume shown for a moment after a key; the sound panel while it is open.</summary>
        public void DrawOverlay(RenderContext ctx)
        {
            if (State == AudioState.Idle) return;
            if (PanelOpen && State == AudioState.Active) { DrawPanel(); return; }
            if (_now > _shownUntil) return;
            var s = Settings;
            string text = State == AudioState.Silent ? "Sound: no device" : s.Muted ? "Sound: muted" : $"Sound: {(int)MathF.Round(s.Master * 100f)} %";
            Raylib.DrawText(text, 20, 20, 20, Color.RayWhite);
        }

        /// <summary>The panel's rows: master, then each category — "Name  80 %".</summary>
        public System.Collections.Generic.IReadOnlyList<string> PanelRows()
        {
            var s = Settings;
            var rows = new System.Collections.Generic.List<string> { s.Muted ? "Master  muted" : $"Master  {(int)MathF.Round(s.Master * 100f)} %" };
            var names = Enum.GetNames<SoundCategory>();
            for (int i = 0; i < names.Length && i < s.Categories.Length; i++) rows.Add($"{names[i]}  {(int)MathF.Round(s.Categories[i] * 100f)} %");
            return rows;
        }

        private void DrawPanel()
        {
            var rows = PanelRows();
            const int x = 20, y = 20, w = 260, line = 24;
            Raylib.DrawRectangle(x - 8, y - 8, w, line * (rows.Count + 1) + 12, new Color(0, 0, 0, 170));
            Raylib.DrawText("Sound (F10)  arrows change", x, y, 18, Color.LightGray);
            for (int i = 0; i < rows.Count; i++)
                Raylib.DrawText((i == _panelRow ? "> " : "  ") + rows[i], x, y + line * (i + 1), 20, i == _panelRow ? Color.Yellow : Color.RayWhite);
        }

        public bool HandleInput(Vector2 worldPos, MapMouseButton button, bool isPressed) => false;
        public Entity? PickEntity(Vector2 worldPos) => null;

        public void Dispose()
        {
            Deactivate();
            _output?.Dispose();
            _output = null;
        }
    }
}
