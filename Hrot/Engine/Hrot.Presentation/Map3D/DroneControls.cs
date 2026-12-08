using System;
using System.Globalization;
using System.Text.Json;
using Fdp.Toolkit.Vis2D.Abstractions;
using NodeEditor.Core.IO;

namespace Hrot.UI.Common.Map3D
{
    /// <summary>Which stick does what: Mode 2 (the default) left = throttle / yaw, right = pitch / roll; Mode 1 left = pitch / yaw, right = throttle / roll.</summary>
    public enum DroneStickMode { Mode2 = 2, Mode1 = 1 }

    /// <summary>The input the trainee flies with — what <c>Input</c> records on the attempt (drone design §5, §9.5): the lowercase word is the wire / record value.</summary>
    public enum DroneInputKind { Keyboard, Gamepad, Joystick }

    /// <summary>The station's input CHOICE on the D4 page: Auto picks the best attached (a transmitter, else a pad, else keyboard and mouse).</summary>
    public enum DroneInputChoice { Auto, Keyboard, Gamepad, Joystick }

    /// <summary>
    /// ⭐ CE-2514 (DT-4, docs/designs/training/DESIGN_Drone_Operator_Training.md §5, §8 D4) — ONE controller axis of the transmitter / pad as the calibration page records it: WHICH
    /// hardware axis (by index), its centre and the two ends it reaches, whether it is reversed, and the deadzone round the centre. <see cref="Apply"/> turns the raw value into
    /// the −1 … +1 stick position the flight reads (0 inside the deadzone, the rest rescaled so the edge of the deadzone is 0 and the end is 1 — each side by ITS OWN range, so a stick
    /// whose centre is off or whose ends are not ±1 still reaches both ends). Pure, 0 B.
    /// </summary>
    public sealed record DroneAxisCalibration
    {
        public int Index { get; init; }
        public bool Invert { get; init; }
        public float Min { get; init; } = -1f;
        public float Centre { get; init; }
        public float Max { get; init; } = 1f;
        public float Deadzone { get; init; } = DefaultDeadzone;

        /// <summary>The deadzone of an uncalibrated axis (the keymap reader's one pad deadzone, <c>KeymapReader.PadDeadzone</c>).</summary>
        public const float DefaultDeadzone = 0.15f;

        public float Apply(float raw)
        {
            float v = raw - Centre;
            float range = v >= 0f ? Max - Centre : Centre - Min;
            if (range < 1e-3f) return 0f;
            float n = Math.Clamp(v / range, -1f, 1f);
            float dz = Math.Clamp(Deadzone, 0f, 0.9f), a = MathF.Abs(n);
            n = a <= dz ? 0f : MathF.Sign(n) * (a - dz) / (1f - dz);
            return Invert ? -n : n;
        }
    }

    /// <summary>
    /// ⭐ CE-2514 (DT-4, drone design §5, §8 D4) — what the D4 controls page sets, per STATION (one file per machine in the user folder, beside <c>audio.json</c> and <c>map-layers.json</c>,
    /// <see cref="UserFiles"/>): the input choice, the stick mode and the four stick axes with their calibration. Axis order: left X, left up, right X, right up.
    /// </summary>
    public sealed record DroneControlSettings
    {
        public const string FileName = "drone-controls.json";

        public DroneStickMode Mode { get; init; } = DroneStickMode.Mode2;
        public DroneInputChoice Choice { get; init; } = DroneInputChoice.Auto;
        /// <summary>Left X, left up, right X, right up — the hardware axis each is read from. Up is negative on the OS's pads, so the default reverses the two Y axes.</summary>
        public DroneAxisCalibration[] Axes { get; init; } = DefaultAxes();
        /// <summary>When the calibration page last stored a result (null = never: the page opens by itself for a new transmitter).</summary>
        public string? CalibratedUtc { get; init; }

        public static DroneAxisCalibration[] DefaultAxes() => new[]
        {
            new DroneAxisCalibration { Index = 0 }, new DroneAxisCalibration { Index = 1, Invert = true },
            new DroneAxisCalibration { Index = 2 }, new DroneAxisCalibration { Index = 3, Invert = true },
        };

        /// <summary>A fresh default each time (its <see cref="Axes"/> array is mutable: a shared one would let one edit change every default).</summary>
        public static DroneControlSettings Default => new();

        private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNameCaseInsensitive = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

        public string ToJson() => JsonSerializer.Serialize(this, Json);

        /// <summary>The settings of <paramref name="json"/>; the defaults when it is empty, unreadable or not four axes (a bad file must never stop a station).</summary>
        public static DroneControlSettings FromJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return Default;
            try
            {
                var s = JsonSerializer.Deserialize<DroneControlSettings>(json, Json);
                return s is { Axes.Length: 4 } ? s : Default;
            }
            catch (Exception) { return Default; }
        }

        public static string? DefaultPath() => UserFiles.TryPathOf(FileName);

        public static DroneControlSettings Load(string? path)
        {
            if (string.IsNullOrEmpty(path)) return Default;
            try { return FromJson(SafeTextFile.TryRead(path)); } catch (Exception) { return Default; }
        }

        public bool Save(string? path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            try { return SafeTextFile.TryWrite(path, ToJson()); } catch (Exception) { return false; }
        }
    }

    /// <summary>
    /// ⭐⭐ CE-2514 (DT-4, drone design §5, §8 D4, Q-4) — the drone station's PURE control rules: the stick mode's mapping of the four calibrated stick positions onto the flight's four
    /// axes (<see cref="Sticks"/>), the input actually in use (<see cref="Effective"/>), the keyboard's level cap and the words the page and the flow show for it. ONE implementation for the
    /// virtual panel's read, the D4 page and the station's training flow. 0 B (index loops, spans).
    /// </summary>
    public static class DroneControls
    {
        /// <summary>The flight's axes in the order the device wire carries them (<c>DroneStationChannels</c>): yaw, throttle, roll, pitch.</summary>
        public const int Yaw = 0, Throttle = 1, Roll = 2, Pitch = 3;

        /// <summary>The words of the keyboard cap — the D4 notice (mockup D4) and the briefing's refusal.</summary>
        public const string KeyboardCapNotice = "Keyboard and mouse fly the ASSISTED modes only — up to Level 2 (assisted); the manual rows need sticks.";

        /// <summary>The wire / record word of <paramref name="kind"/>: <c>keyboard</c> · <c>gamepad</c> · <c>joystick</c>.</summary>
        public static string Word(DroneInputKind kind) => kind switch { DroneInputKind.Keyboard => "keyboard", DroneInputKind.Gamepad => "gamepad", _ => "joystick" };

        /// <summary>The kind a record's word names; null when it names none.</summary>
        public static DroneInputKind? Parse(string? word) => word?.Trim().ToLowerInvariant() switch
        {
            "keyboard" => DroneInputKind.Keyboard, "gamepad" => DroneInputKind.Gamepad, "joystick" => DroneInputKind.Joystick, _ => null,
        };

        /// <summary>Whether the controller looks like an RC transmitter / joystick rather than a gamepad: more axes than a pad's six, or a name that says so.</summary>
        public static bool IsTransmitter(string? name, int axisCount)
        {
            if (axisCount > 6) return true;
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var hint in TransmitterNames) if (name.Contains(hint, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static readonly string[] TransmitterNames = { "joystick", "transmitter", "radiomaster", "frsky", "taranis", "jumper", "flysky", "spektrum", "interlink", "realflight", "simulator", "t.flight", "opentx", "edgetx" };

        /// <summary>The input the trainee flies with now: his choice when it is attached, else (Auto, or the chosen one is missing) the best that is. Keyboard and mouse is always there.</summary>
        public static DroneInputKind Effective(DroneControlSettings settings, IInputProvider? input)
        {
            bool pad = input is { GamepadAvailable: true };
            bool transmitter = pad && IsTransmitter(input!.GamepadName, input.GamepadAxisCount);
            return settings.Choice switch
            {
                DroneInputChoice.Keyboard => DroneInputKind.Keyboard,
                DroneInputChoice.Gamepad => pad ? DroneInputKind.Gamepad : DroneInputKind.Keyboard,
                DroneInputChoice.Joystick => pad ? DroneInputKind.Joystick : DroneInputKind.Keyboard,
                _ => !pad ? DroneInputKind.Keyboard : transmitter ? DroneInputKind.Joystick : DroneInputKind.Gamepad,
            };
        }

        /// <summary>The scenario header's marker (<c>training.mode</c>) of a step flown in the MANUAL (ATTI) mode; absent or any other word = assisted (POS).</summary>
        public const string ManualMode = "manual";

        /// <summary>Whether a step of the drone area flown in the manual mode (<paramref name="manual"/>) may be offered to a run of <paramref name="kind"/> (Q-4, drone design §3: keyboard and mouse reach
        /// level 2 in the ASSISTED modes only — the manual-mode rows of level 2 and above need sticks). The cap keys on the MODE, never on the level: an assisted level-2 step is open to the keyboard.
        /// The ONE rule the flow refuses by and the page explains.</summary>
        public static bool Allows(DroneInputKind kind, bool manual) => kind != DroneInputKind.Keyboard || !manual;

        /// <summary>Whether the scenario header JSON (<c>header.training.mode</c>) marks a manual-mode step; false for anything else, including unreadable text.</summary>
        public static bool IsManualHeader(ReadOnlySpan<byte> scenarioJson)
        {
            try
            {
                using var doc = JsonDocument.Parse(scenarioJson.ToArray());
                return doc.RootElement.TryGetProperty("header", out var h) && h.ValueKind == JsonValueKind.Object && h.TryGetProperty("training", out var t) && t.ValueKind == JsonValueKind.Object
                    && t.TryGetProperty("mode", out var m) && m.ValueKind == JsonValueKind.String && string.Equals(m.GetString(), ManualMode, StringComparison.OrdinalIgnoreCase);
            }
            catch (JsonException) { return false; }
        }

        /// <summary>
        /// The four calibrated stick positions of the pad / transmitter in <paramref name="input"/> mapped by <paramref name="settings"/>'s mode onto <paramref name="flight"/> (yaw, throttle, roll,
        /// pitch — <see cref="Yaw"/> …; at least 4 long): Mode 2 left X yaw / left up throttle / right X roll / right up pitch; Mode 1 left up pitch / right up throttle. Zeros when no pad.
        /// </summary>
        public static void Sticks(DroneControlSettings settings, IInputProvider? input, Span<float> flight)
        {
            if (input is not { GamepadAvailable: true }) { flight[..4].Clear(); return; }
            Span<float> pos = stackalloc float[4];
            for (int i = 0; i < 4; i++) pos[i] = settings.Axes[i].Apply(input.GamepadAxisRaw(settings.Axes[i].Index));
            Map(settings.Mode, pos, flight);
        }

        /// <summary>The stick MODE alone: left X, left up, right X, right up (calibrated, −1 … +1) → yaw, throttle, roll, pitch.</summary>
        public static void Map(DroneStickMode mode, ReadOnlySpan<float> pos, Span<float> flight)
        {
            flight[Yaw] = pos[0];
            flight[Roll] = pos[2];
            if (mode == DroneStickMode.Mode2) { flight[Throttle] = pos[1]; flight[Pitch] = pos[3]; }
            else { flight[Pitch] = pos[1]; flight[Throttle] = pos[3]; }
        }

        /// <summary>The label the page shows for a mode: <c>Mode 2 — throttle left</c>.</summary>
        public static string ModeLabel(DroneStickMode mode) => mode == DroneStickMode.Mode2 ? "Mode 2 — throttle left" : "Mode 1 — throttle right";

        /// <summary>The label the page shows for an input choice.</summary>
        public static string KindLabel(DroneInputKind kind) => kind switch
        {
            DroneInputKind.Keyboard => "Keyboard and mouse", DroneInputKind.Gamepad => "Gamepad", _ => "Radio transmitter (USB)",
        };

        /// <summary>A stick axis value as the page prints it: sign and two decimals, a decimal POINT whatever the culture (R-4221).</summary>
        public static string Signed(float v) => v.ToString("+0.00;-0.00;+0.00", CultureInfo.InvariantCulture);
    }
}

namespace Hrot.UI.Common.Map3D
{
    /// <summary>
    /// ⭐ CE-2514 (DT-4) — THE station's drone controls, loaded once from the user file and replaced when the D4 page stores a result (saved at once). The one owner: the virtual panel reads
    /// <see cref="Current"/> (when <see cref="Version"/> moves), the page writes it, the training flow's input word comes from it. <see cref="Path"/> is settable for rails.
    /// </summary>
    public static class DroneControlsStore
    {
        private static DroneControlSettings? _current;
        /// <summary>Where the file is (null = none: nothing is saved). Defaults to the user folder's file.</summary>
        public static string? Path { get; set; } = DroneControlSettings.DefaultPath();
        /// <summary>Moves every time <see cref="Store"/> replaces the settings.</summary>
        public static int Version { get; private set; }

        public static DroneControlSettings Current => _current ??= DroneControlSettings.Load(Path);

        /// <summary>Replaces the settings and saves them (a failed save is ignored — a station must never stop for a preferences file).</summary>
        public static void Store(DroneControlSettings settings) { _current = settings; Version++; settings.Save(Path); }

        /// <summary>The input the station reads (the possession station sets it each frame it has one); null ⇒ the window's own provider once there is a window.</summary>
        public static Fdp.Toolkit.Vis2D.Abstractions.IInputProvider? Provider { get; set; }
        private static Fdp.Toolkit.Vis2D.Abstractions.IInputProvider? _own;

        public static Fdp.Toolkit.Vis2D.Abstractions.IInputProvider? InputSource()
            => Provider ?? (Raylib_cs.Raylib.IsWindowReady() ? _own ??= new Fdp.Toolkit.Vis2D.Defaults.RaylibInputProvider() : null);

        /// <summary>The input the trainee flies with NOW (<see cref="DroneControls.Effective"/> of <see cref="Current"/> and the provider); null when it cannot be told (Auto, and no input source yet — the
        /// training flow then does not gate: it never refuses on a guess).</summary>
        public static DroneInputKind? InUse
        {
            get
            {
                var src = InputSource();
                if (src is null && Current.Choice == DroneInputChoice.Auto) return null;
                return DroneControls.Effective(Current, src);
            }
        }

        /// <summary><see cref="InUse"/> as its record word (<c>keyboard</c> · <c>gamepad</c> · <c>joystick</c>), empty when unknown.</summary>
        public static string InUseWord => InUse is { } k ? DroneControls.Word(k) : "";

        /// <summary>Forgets what was loaded (rails; the next read loads from <see cref="Path"/>).</summary>
        public static void Reset() { _current = null; Version++; }
    }
}
