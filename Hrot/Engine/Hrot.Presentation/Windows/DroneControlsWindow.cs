using System.Globalization;
using System.Numerics;
using Fdp.Presentation.WindowManager;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Controls;
using ImGuiNET;
using NodeEditor.Primitives;

namespace Hrot.Presentation.Windows;

/// <summary>
/// ⭐ CE-2514 (drone design §9.8 DT4-4) — the pad CALIBRATION capture, no ImGui: while it runs it keeps the lowest and highest raw value each of the four sticks reached (the operator "moves both sticks to every corner"); <see cref="Finish"/> —
/// the sticks let go — takes the current raw values as the centres and writes <see cref="AxisCalibration"/>s into the settings. An axis that did not move across a usable span (&lt; 0.5) keeps the ideal pad. 0 B per fed frame.
/// </summary>
public sealed class CalibrationCapture
{
    /// <summary>The smallest travel (raw units) an axis must show for its calibration to be taken.</summary>
    public const float MinTravel = 0.5f;

    private readonly float[] _min = new float[4], _max = new float[4], _raw = new float[4];

    public bool Active { get; private set; }

    /// <summary>The raw values of the last <see cref="Feed"/> (LeftX, LeftY, RightX, RightY).</summary>
    public float Raw(int axis) => _raw[axis];
    public float Lowest(int axis) => _min[axis];
    public float Highest(int axis) => _max[axis];

    /// <summary>Starts a capture: nothing has been seen yet.</summary>
    public void Begin()
    {
        Active = true;
        for (int i = 0; i < 4; i++) { _min[i] = float.MaxValue; _max[i] = float.MinValue; _raw[i] = 0f; }
    }

    /// <summary>Stops without writing anything.</summary>
    public void Cancel() => Active = false;

    /// <summary>One frame of raw pad values (LeftX, LeftY, RightX, RightY).</summary>
    public void Feed(float lx, float ly, float rx, float ry)
    {
        if (!Active) return;
        _raw[0] = lx; _raw[1] = ly; _raw[2] = rx; _raw[3] = ry;
        for (int i = 0; i < 4; i++) { if (_raw[i] < _min[i]) _min[i] = _raw[i]; if (_raw[i] > _max[i]) _max[i] = _raw[i]; }
    }

    /// <summary>Takes the capture into <paramref name="settings"/> (the sticks are at rest now: their raw values are the centres) and stops. Returns how many axes were calibrated.</summary>
    public int Finish(ControlSettings settings)
    {
        int taken = 0;
        for (int i = 0; i < 4; i++)
        {
            var target = i switch { 0 => settings.PadCalibration.LeftX, 1 => settings.PadCalibration.LeftY, 2 => settings.PadCalibration.RightX, _ => settings.PadCalibration.RightY };
            float min = MathF.Min(_min[i], _raw[i]), max = MathF.Max(_max[i], _raw[i]), centre = _raw[i];
            if (!(max - min >= MinTravel) || !(min < centre && centre < max)) continue;   // not moved (or never seen): the ideal pad stays
            target.Min = min; target.Centre = centre; target.Max = max;
            taken++;
        }
        Active = false;
        return taken;
    }
}

/// <summary>
/// ⭐⭐ CE-2514 (drone design §9.8 DT4-7; mockup <c>docs/designs/training/mockups/drone-training.svg</c> panel D4) — <b>View ▸ Settings ▸ Controls…</b>: the drone controls page. Which input is used and its state · the RC stick mode (Mode 1 / Mode 2) ·
/// BOTH STICKS LIVE (after the calibration and the one deadzone — what the station would receive) with their axis values · the switch assignments (the pad's buttons → the station's) · <i>Calibrate</i> (move both sticks to every corner, let go, <i>Done</i> —
/// saved) · the keyboard map · the level-cap notice. Everything the operator changes is saved to <c>controls.json</c> at once (<see cref="ControlPreferences.SaveShared"/>); the window owns no setting.
/// Layout is MEASURED by a frame rail: the labels share one x, the controls another; <see cref="Items"/> records each item's rectangle every frame.
/// </summary>
public sealed class DroneControlsWindow : ManagedWindow
{
    public const string WindowId = "shell_drone_controls";
    public const string CapNotice = "Keyboard and mouse: level 2, assisted modes only";
    /// <summary>The x of every row's label and of every row's control, inside the client area (px).</summary>
    public const float LabelX = 16f, ControlX = 130f;
    /// <summary>The two stick boxes (px): their size and the x of each, the y gap below the rows.</summary>
    public const float StickBox = 150f, LeftStickX = 60f, RightStickX = 290f;
    /// <summary>The switches column's x (px).</summary>
    public const float SwitchesX = 520f;

    private readonly ControlSettings _settings;
    private readonly Func<IInputProvider?> _input;
    private readonly Action<ControlSettings> _save;
    private readonly CalibrationCapture _capture = new();
    private string _note = "";

    /// <summary>Each drawn item's name and rectangle (screen px) this frame — what the frame rail measures (grown, never shrunk).</summary>
    public readonly List<(string Name, Vector2 Min, Vector2 Max)> Items = new();

    /// <param name="settings">The operator's settings (the process's one).</param>
    /// <param name="input">The input provider the pad is read from (null ⇒ no pad: the keyboard).</param>
    /// <param name="save">How a change is saved (the default file); a rail passes its own.</param>
    public DroneControlsWindow(ControlSettings settings, Func<IInputProvider?> input, Action<ControlSettings>? save = null) : base(WindowId, "Drone controls", "any", WindowScope.Global)
    {
        _settings = settings;
        _input = input;
        _save = save ?? (s => ControlPreferences.SaveShared(s));
        IsOpen = false;
        ShowInMenu = false;
    }

    /// <summary>Opens (and raises) the window.</summary>
    public void Show() => IsOpen = true;

    public ControlSettings Settings => _settings;
    public CalibrationCapture Capture => _capture;
    public string NoteText => _note;

    /// <summary>What the window says about the input: the device and its state.</summary>
    public string InputText => _input()?.GamepadAvailable == true ? "Gamepad / radio transmitter" : "Keyboard and mouse";
    public string InputState => _input()?.GamepadAvailable == true ? (IsCalibrated ? "connected · calibrated" : "connected · not calibrated") : "no gamepad found";
    public bool IsCalibrated => !_settings.PadCalibration.LeftX.IsIdentity || !_settings.PadCalibration.LeftY.IsIdentity || !_settings.PadCalibration.RightX.IsIdentity || !_settings.PadCalibration.RightY.IsIdentity;

    /// <summary>Sets the stick mode (1 or 2) and saves it.</summary>
    public void SetStickMode(int mode)
    {
        _settings.StickMode = mode == 1 ? 1 : 2;
        _save(_settings);
    }

    /// <summary>The two sticks as the station receives them (after the calibration and the deadzone): x right, y up (+1 = stick up).</summary>
    public (Vector2 Left, Vector2 Right) Sticks()
    {
        var input = _input();
        if (input == null) return (Vector2.Zero, Vector2.Zero);
        float One(EditorKey key, MapGamepadAxis axis, float sign) => sign * KeymapReader.ApplyDeadzone(_settings.Calibrate(key, input.GamepadAxis(axis)));
        return (new Vector2(One(EditorKey.PadLeftX, MapGamepadAxis.LeftX, 1f), One(EditorKey.PadLeftY, MapGamepadAxis.LeftY, -1f)),
                new Vector2(One(EditorKey.PadRightX, MapGamepadAxis.RightX, 1f), One(EditorKey.PadRightY, MapGamepadAxis.RightY, -1f)));
    }

    /// <summary>The axis names of the left and the right stick in the chosen mode: (x, up).</summary>
    public ((string X, string Up) Left, (string X, string Up) Right) AxisNames()
        => _settings.StickMode == 1 ? (("yaw", "pitch"), ("roll", "throttle")) : (("yaw", "throttle"), ("roll", "pitch"));

    /// <summary>The switch assignments: the pad button, what it does on the station.</summary>
    public static readonly (string Pad, string Function)[] Switches =
    {
        ("A", "power"), ("B", "arm"), ("X", "take off"), ("Y", "land"), ("LB", "return home"), ("RB", "camera tilt up"),
    };

    /// <summary>The keyboard map: the keys and what they do (the drone station's defaults — a rebind shows in Keyboard shortcuts…).</summary>
    public static readonly (string Keys, string Function)[] KeyMap =
    {
        ("W / S", "forward / back"), ("A / D", "left / right"), ("Q / E", "turn left / right"), ("R / F", "climb / descend"),
        ("P", "power"), ("Enter", "arm"), ("T / L", "take off / land"), ("H", "return home"),
    };

    /// <summary>Draws the body into the ImGui window the caller has begun (a frame rail's seam — the manager calls <c>Render</c>).</summary>
    public void DrawInto() => DrawClientArea();

    protected override void BeforeBegin() => ImGui.SetNextWindowSize(new Vector2(700f, 500f), ImGuiCond.FirstUseEver);

    private void Note(string name) => Items.Add((name, ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));

    private void Label(string text, float y)
    {
        ImGui.SetCursorPos(new Vector2(LabelX, y + 3f));
        ImGui.TextDisabled(text);
        Note("label:" + text);
    }

    protected override void DrawClientArea()
    {
        Items.Clear();
        var input = _input();
        if (_capture.Active)
        {
            if (input != null) _capture.Feed(input.GamepadAxis(MapGamepadAxis.LeftX), input.GamepadAxis(MapGamepadAxis.LeftY), input.GamepadAxis(MapGamepadAxis.RightX), input.GamepadAxis(MapGamepadAxis.RightY));
        }
        var origin = ImGui.GetCursorPos();
        float top = origin.Y;
        bool pad = input?.GamepadAvailable == true;

        // ── Input · state ───────────────────────────────────────────────────────────────────────────────
        Label("Input", top);
        ImGui.SetCursorPos(new Vector2(ControlX, top + 3f));
        ImGui.TextColored(pad ? new Vector4(0.30f, 0.80f, 0.45f, 1f) : new Vector4(0.80f, 0.80f, 0.85f, 1f), InputText);
        Note("input");
        ImGui.SameLine(ControlX + 220f);
        ImGui.TextDisabled(InputState);
        Note("input-state");

        // ── Stick mode ──────────────────────────────────────────────────────────────────────────────────
        float row2 = top + 30f;
        Label("Stick mode", row2);
        for (int mode = 1; mode <= 2; mode++)
        {
            ImGui.SetCursorPos(new Vector2(ControlX + (mode - 1) * 190f, row2));
            bool on = _settings.StickMode == mode;
            if (on) ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
            if (ImGui.Button(mode == 1 ? "Mode 1 — throttle right" : "Mode 2 — throttle left", new Vector2(180f, 0f)) && !on) SetStickMode(mode);
            if (on) ImGui.PopStyleColor();
            Note("mode-" + mode.ToString(CultureInfo.InvariantCulture));
        }

        // ── the two sticks, live ────────────────────────────────────────────────────────────────────────
        float sy = row2 + 34f;
        var (left, right) = Sticks();
        var names = AxisNames();
        var dl = ImGui.GetWindowDrawList();
        var win = ImGui.GetWindowPos() - new Vector2(ImGui.GetScrollX(), ImGui.GetScrollY());
        for (int i = 0; i < 2; i++)
        {
            float gx = (i == 0 ? LeftStickX : RightStickX);
            var v = i == 0 ? left : right;
            var (xn, un) = i == 0 ? names.Left : names.Right;
            ImGui.SetCursorPos(new Vector2(gx, sy));
            ImGui.InvisibleButton("##stick" + i.ToString(CultureInfo.InvariantCulture), new Vector2(StickBox, StickBox));
            Note(i == 0 ? "stick-left" : "stick-right");
            var min = ImGui.GetItemRectMin();
            var c = min + new Vector2(StickBox / 2f);
            dl.AddRectFilled(min, min + new Vector2(StickBox), 0xFF1B1616u, 6f);
            dl.AddRect(min, min + new Vector2(StickBox), 0xFF4A4444u, 6f);
            dl.AddLine(c + new Vector2(0, -StickBox / 2f + 8f), c + new Vector2(0, StickBox / 2f - 8f), 0xFF44443Au);
            dl.AddLine(c + new Vector2(-StickBox / 2f + 8f, 0), c + new Vector2(StickBox / 2f - 8f, 0), 0xFF44443Au);
            dl.AddCircleFilled(c + new Vector2(v.X * 65f, -v.Y * 65f), 9f, 0xFFEB9A4Au);   // the stick (x right, y up)
            dl.AddCircle(c + new Vector2(v.X * 65f, -v.Y * 65f), 9f, 0xFFFFFFFFu, 0, 1.4f);
            ImGui.SetCursorPos(new Vector2(gx, sy + StickBox + 6f));
            ImGui.TextUnformatted(i == 0 ? "LEFT" : "RIGHT");
            Note(i == 0 ? "stick-left-title" : "stick-right-title");
            ImGui.SetCursorPos(new Vector2(gx, sy + StickBox + 24f));
            ImGui.TextDisabled($"{xn} {v.X.ToString("+0.00;-0.00;+0.00", CultureInfo.InvariantCulture)} · {un} {v.Y.ToString("+0.00;-0.00;+0.00", CultureInfo.InvariantCulture)}");
            Note(i == 0 ? "stick-left-values" : "stick-right-values");
        }

        // ── Switches · Calibrate ─────────────────────────────────────────────────────────────────────────
        ImGui.SetCursorPos(new Vector2(SwitchesX, sy));
        ImGui.SeparatorText("Switches");
        Note("switches-title");
        for (int i = 0; i < Switches.Length; i++)
        {
            float ry = sy + 24f + i * 22f;
            ImGui.SetCursorPos(new Vector2(SwitchesX, ry));
            ImGui.TextColored(new Vector4(0.45f, 0.70f, 0.95f, 1f), Switches[i].Pad);
            Note("switch-pad-" + i.ToString(CultureInfo.InvariantCulture));
            ImGui.SetCursorPos(new Vector2(SwitchesX + 36f, ry));
            ImGui.TextDisabled(Switches[i].Function);
            Note("switch-fn-" + i.ToString(CultureInfo.InvariantCulture));
        }
        float cy = sy + 24f + Switches.Length * 22f + 12f;
        ImGui.SetCursorPos(new Vector2(SwitchesX, cy));
        if (!_capture.Active)
        {
            if (ImGui.Button("Calibrate", new Vector2(140f, 0f))) { _capture.Begin(); _note = "Move both sticks to every corner, let them go, then press Done."; }
            Note("calibrate");
            ImGui.SameLine();
            if (ImGui.Button("Reset", new Vector2(60f, 0f))) { _settings.ResetCalibration(); _save(_settings); _note = "Calibration cleared."; }
            Note("calibrate-reset");
        }
        else
        {
            if (ImGui.Button("Done", new Vector2(140f, 0f)))
            {
                int taken = _capture.Finish(_settings);
                if (taken > 0) _save(_settings);
                _note = taken > 0 ? $"Calibrated {taken} stick axis(es) and saved." : "No stick travelled far enough: nothing changed.";
            }
            Note("calibrate-done");
            ImGui.SameLine();
            if (ImGui.Button("Cancel", new Vector2(60f, 0f))) { _capture.Cancel(); _note = ""; }
            Note("calibrate-cancel");
        }
        if (_note.Length > 0)
        {
            ImGui.SetCursorPos(new Vector2(SwitchesX, cy + 28f));
            ImGui.PushTextWrapPos(ImGui.GetWindowWidth() - 12f);
            ImGui.TextDisabled(_note);
            ImGui.PopTextWrapPos();
            Note("calibrate-note");
        }

        // ── Keyboard and mouse ──────────────────────────────────────────────────────────────────────────
        float ky = sy + StickBox + 52f;
        ImGui.SetCursorPos(new Vector2(LabelX, ky));
        ImGui.SeparatorText("Keyboard and mouse — the simplified adapter");
        Note("keys-title");
        for (int i = 0; i < KeyMap.Length; i++)
        {
            float kx = LabelX + 10f + (i % 2) * 320f, kyy = ky + 24f + (i / 2) * 24f;
            ImGui.SetCursorPos(new Vector2(kx, kyy));
            ImGui.TextColored(new Vector4(0.85f, 0.85f, 0.90f, 1f), KeyMap[i].Keys);
            Note("key-" + i.ToString(CultureInfo.InvariantCulture));
            ImGui.SetCursorPos(new Vector2(kx + 90f, kyy));
            ImGui.TextDisabled(KeyMap[i].Function);
            Note("key-fn-" + i.ToString(CultureInfo.InvariantCulture));
        }

        // ── the level-cap notice ────────────────────────────────────────────────────────────────────────
        float ny = ky + 24f + (KeyMap.Length / 2) * 24f + 8f;
        ImGui.SetCursorPos(new Vector2(LabelX, ny));
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.95f, 0.75f, 0.30f, 1f));
        ImGui.TextUnformatted("(i)  " + CapNotice);
        ImGui.PopStyleColor();
        Note("cap-notice");

        ImGui.SetCursorPos(new Vector2(ImGui.GetWindowWidth() - 140f, ny + 34f));
        if (ImGui.Button("Done##controls", new Vector2(120f, 0f))) { if (_capture.Active) _capture.Cancel(); IsOpen = false; }
        Note("done");
    }
}
