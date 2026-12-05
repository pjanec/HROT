using System;
using System.Collections.Generic;
using System.Text.Json;
using Fdp.Toolkit.Input;
using NodeEditor.Core.IO;
using NodeEditor.Primitives;

namespace Hrot.UI.Common.Controls
{
    /// <summary>⭐ CE-2514 (drone design §9.8 DT4-4) — one pad axis's calibration: the raw value at each end of its travel and at rest. Defaults are the ideal pad (−1 … +1, 0 at rest).</summary>
    public sealed class AxisCalibration
    {
        public float Min { get; set; } = -1f;
        public float Centre { get; set; }
        public float Max { get; set; } = 1f;

        /// <summary>The ideal pad: nothing to do.</summary>
        public bool IsIdentity => Min == -1f && Centre == 0f && Max == 1f;

        /// <summary>Maps a raw value: <see cref="Min"/> → −1, <see cref="Centre"/> → 0, <see cref="Max"/> → +1, piecewise linear, clamped. A span that collapsed (a bad file) reads as the raw value.</summary>
        public float Apply(float raw)
        {
            if (IsIdentity) return raw;
            if (raw >= Centre)
            {
                float span = Max - Centre;
                return span < 1e-3f ? raw : MathF.Min(1f, (raw - Centre) / span);
            }
            float down = Centre - Min;
            return down < 1e-3f ? raw : MathF.Max(-1f, (raw - Centre) / down);
        }

        internal AxisCalibration Normalised()
        {
            if (!float.IsFinite(Min) || !float.IsFinite(Centre) || !float.IsFinite(Max) || !(Min < Centre && Centre < Max)) { Min = -1f; Centre = 0f; Max = 1f; }   // a calibration that is not in order is none
            return this;
        }
    }

    /// <summary>⭐ CE-2514 — the calibration of the four sticks (the triggers read as they are).</summary>
    public sealed class PadCalibration
    {
        public AxisCalibration LeftX { get; set; } = new();
        public AxisCalibration LeftY { get; set; } = new();
        public AxisCalibration RightX { get; set; } = new();
        public AxisCalibration RightY { get; set; } = new();

        /// <summary>The calibration of a pad axis, or null (a trigger: none).</summary>
        public AxisCalibration? Of(EditorKey key) => key switch
        {
            EditorKey.PadLeftX => LeftX, EditorKey.PadLeftY => LeftY, EditorKey.PadRightX => RightX, EditorKey.PadRightY => RightY, _ => null,
        };

        internal PadCalibration Normalised()
        {
            LeftX = (LeftX ?? new()).Normalised(); LeftY = (LeftY ?? new()).Normalised(); RightX = (RightX ?? new()).Normalised(); RightY = (RightY ?? new()).Normalised();
            return this;
        }
    }

    /// <summary>
    /// ⭐ CE-2514 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.8 DT4-4) — the OPERATOR's control settings: the RC stick mode (1 or 2) and the pad's calibration. Kept per user in <c>controls.json</c> (the
    /// <see cref="Audio.AudioSettings"/> pattern: never in a scenario, a missing or bad file gives the defaults, a failed save is ignored). ONE instance per file per process (<see cref="ControlPreferences"/>); the host that
    /// owns the keymap readers hands it to each as their <see cref="KeymapReader.PadCalibration"/>, and the drone station's virtual panel reads <see cref="StickMode"/>.
    /// </summary>
    public sealed class ControlSettings : IPadCalibration
    {
        public const string FileName = "controls.json";

        /// <summary>The RC stick mode: 2 (the default — left stick yaw / throttle, right stick roll / pitch) or 1 (throttle and pitch swapped).</summary>
        public int StickMode { get; set; } = 2;

        public PadCalibration PadCalibration { get; set; } = new();

        /// <inheritdoc/>
        public float Calibrate(EditorKey padAxis, float raw) => PadCalibration.Of(padAxis) is { } c ? c.Apply(raw) : raw;

        /// <summary>Where this user's file is (the folder is created).</summary>
        public static string DefaultPath() => UserFiles.PathOf(FileName);

        /// <summary>The settings in <paramref name="path"/>, else the defaults; null path ⇒ the defaults.</summary>
        public static ControlSettings Load(string? path)
        {
            var s = new ControlSettings();
            try
            {
                if (SafeTextFile.TryRead(path) is { } text
                    && JsonSerializer.Deserialize<ControlSettings>(text, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed) is { } read) s = read;
            }
            catch (Exception) { s = new ControlSettings(); }
            return s.Normalised();
        }

        /// <summary>Writes the settings; false (and nothing thrown) when it cannot. A null path saves nothing.</summary>
        public bool Save(string? path)
        {
            if (path == null) return false;
            try { return SafeTextFile.TryWrite(path, JsonSerializer.Serialize(this, Fdp.Core.Serialization.FdpJsonOptionsRegistry.Indented)); }
            catch (Exception) { return false; }
        }

        /// <summary>Forgets the calibration (every axis the ideal pad).</summary>
        public void ResetCalibration() => PadCalibration = new PadCalibration();

        private ControlSettings Normalised()
        {
            StickMode = StickMode == 1 ? 1 : 2;
            PadCalibration = (PadCalibration ?? new PadCalibration()).Normalised();
            return this;
        }
    }

    /// <summary>⭐ CE-2514 — ONE <see cref="ControlSettings"/> per file for the whole process (the <see cref="Audio.AudioPreferences"/> pattern): the station, every keymap reader and the Controls window share it.</summary>
    public static class ControlPreferences
    {
        private static readonly Dictionary<string, ControlSettings> ByPath = new();
        private static readonly object Gate = new();

        /// <summary>The settings in <paramref name="path"/> (loaded once); a null path ⇒ a fresh default object (tests).</summary>
        public static ControlSettings For(string? path)
        {
            if (path == null) return ControlSettings.Load(null);
            lock (Gate)
            {
                if (!ByPath.TryGetValue(path, out var s)) ByPath[path] = s = ControlSettings.Load(path);
                return s;
            }
        }

        /// <summary>The operator's settings — the default per-user file (the defaults when there is none to be had).</summary>
        public static ControlSettings Shared => For(SafeDefaultPath());

        /// <summary>Saves <paramref name="settings"/> to the default per-user file (ignored on failure).</summary>
        public static bool SaveShared(ControlSettings settings) => settings.Save(SafeDefaultPath());

        private static string? SafeDefaultPath()
        {
            try { return ControlSettings.DefaultPath(); } catch (Exception) { return null; }
        }
    }
}
