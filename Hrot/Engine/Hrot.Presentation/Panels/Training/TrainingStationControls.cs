using System;
using System.Globalization;
using System.Numerics;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Map3D;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐⭐ CE-2514 (DT-4, docs/designs/training/DESIGN_Drone_Operator_Training.md §5, §8 D4, mockup <c>drone-training.svg</c> panel D4) — THE CONTROLS PAGE of the drone station: which input is used and its state,
/// the stick mode, BOTH STICKS LIVE (the calibrated positions, read through the one input seam), the calibration (<c>Calibrate</c> takes the centre, then the ends the trainee sweeps), reversal and
/// deadzone, the switch assignments, the keyboard-and-mouse map and the level-cap notice (Q-4). It edits <see cref="DroneControlsStore"/> — saved at once, per station — and reads nothing else of
/// the world, so it draws the same on every host. Opened from the briefing of a drone step (<see cref="OpenControls"/>), and by itself when a transmitter is plugged in that was never calibrated.
/// 🔴 Red-proof: the rail's mutations (see <c>DroneControlsPageFrameRail</c>).
/// </summary>
public sealed partial class TrainingStationScreens
{
    private bool _controlsOpen, _ctlAutoShown;
    private const string GKeyboard = "\uf11c", GCaretDown = "\uf0d7";   // FontAwesome keyboard, caret-down (the UI font merges the whole PUA)
    private readonly DroneCalibration _calib = new();
    private readonly string[] _axisIds = { "##ts_ax0", "##ts_ax1", "##ts_ax2", "##ts_ax3" }, _revIds = { "##ts_rev0", "##ts_rev1", "##ts_rev2", "##ts_rev3" };
    private string _calibNote = "";

    /// <summary>The words of the page (the mockup's), rails and the scenario read them.</summary>
    public const string ControlsHeading = "Controls — drone station", CalibrateLabel = "Calibrate", FinishLabel = "Finish calibration", DoneLabel = "Done", ControlsLinkLabel = "Controls", NoPad = "no pad or transmitter connected — keyboard and mouse";

    /// <summary>The pad / transmitter the page reads (null ⇒ the provider the stations share, <see cref="DroneControlsStore.InputSource"/>); a rail supplies its own.</summary>
    public Func<IInputProvider?>? ControlsInput { get; set; }

    /// <summary>The time stamp a finished calibration stores (UTC, round-trip format); a rail supplies its own.</summary>
    public Func<string> ControlsNow { get; set; } = () => DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public bool ControlsOpen => _controlsOpen;
    public bool CalibrationActive => _calib.Active;

    public void OpenControls() => _controlsOpen = true;

    /// <summary>Done: a calibration still under way is dropped (nothing half-captured is stored).</summary>
    public void CloseControls() { if (_calib.Active) _calib.Cancel(); _controlsOpen = false; }

    private IInputProvider? Pad() => ControlsInput?.Invoke() ?? DroneControlsStore.InputSource();

    /// <summary>The Calibrate button: the first press takes the centres (sticks at rest) and starts the sweep, the second stores the result. Null when it began / stored, else why not.</summary>
    public string? ToggleCalibration()
    {
        var pad = Pad();
        if (!_calib.Active)
        {
            if (pad is not { GamepadAvailable: true }) return NoPad;
            _calib.Begin(DroneControlsStore.Current, pad);
            _calibNote = "Centre the sticks, then move each one to all four ends.";
            return null;
        }
        int missing = _calib.NotSwept;
        DroneControlsStore.Store(_calib.Finish(DroneControlsStore.Current, ControlsNow()));
        _calibNote = missing == 0 ? "Calibrated." : $"Calibrated — {missing} stick end{(missing == 1 ? "" : "s")} not reached (kept as before).";
        return null;
    }

    private const string LeftLabel2 = "LEFT · throttle / yaw", LeftLabel1 = "LEFT · pitch / yaw", RightLabel2 = "RIGHT · pitch / roll", RightLabel1 = "RIGHT · throttle / roll";
    private static readonly string[] LeftM2 = { "yaw", "throttle" }, RightM2 = { "roll", "pitch" }, LeftM1 = { "yaw", "pitch" }, RightM1 = { "roll", "throttle" };
    private static readonly string[,] Switches = { { "ARM", "B · 1" }, { "TAKEOFF", "X · 2 · T" }, { "LAND", "Y · 3 · L" }, { "RTH", "LB · H" } };
    private const string CalibrateId = Fa.Sliders + "  " + CalibrateLabel + "##ts_ctl_calib", FinishId = Fa.Sliders + "  " + FinishLabel + "##ts_ctl_calib", CtlDoneId = Fa.Check + "  " + DoneLabel + "##ts_ctl_done";
    // text built when the value changes, never per frame (the hot-path rule): the stick readouts, the axis labels, the state line
    private readonly string[] _valText = { "", "" }; private readonly long[] _valKey = { long.MinValue, long.MinValue };
    private readonly string[] _axisText = new string[4]; private readonly int[] _axisKey = { -1, -1, -1, -1 };
    private string _stateText = ""; private string? _stateUtc; private DroneInputKind? _stateKind; private long _stateMinute = -1;
    private static readonly string[] KeyCaps = { "W / S", "A / D", "Q / E", "R / F", "1 2 3", "H", "mouse", "click" };
    private static readonly string[] KeyMeanings = { "forward / back", "left / right", "turn", "climb / descend", "modes (arm · take off · land)", "return home", "camera tilt (right button)", "OSD buttons" };

    private void DrawControls(ITrainingStation st, TrainingFlowView view)
    {
        if (!BeginPage()) return;
        var vp = ImGui.GetMainViewport(); var dl = ImGui.GetWindowDrawList(); _font = ImGui.GetFont();
        Probe.Page = view.State; Probe.Screen = "D4";
        DrawTitleBar(st, dl, vp, view);
        float w = MathF.Min(PageW, vp.Size.X - 16f), x0 = vp.Pos.X + (vp.Size.X - w) / 2f, top = vp.Pos.Y + TitleH + 8f;
        var settings = DroneControlsStore.Current; var pad = Pad();
        var kind = DroneControls.Effective(settings, pad);
        if (_calib.Active) _calib.Sample(pad!);

        // ── Input: the chip and its state ──
        Txt_(dl, 12f, x0 + 16f, top + 14f, Sub, "Input"); Say("Input");
        string kindText = DroneControls.KindLabel(kind);
        float chipW = ImGui.CalcTextSize(kindText).X * (12f / ImGui.GetFontSize()) + 56f;
        ChipButton(dl, "##ts_ctl_input", x0 + 70f, top + 6f, chipW, kindText, Fa.Gamepad, Green, out bool inputClick);
        Probe.CtlInputChip = (new Vector2(x0 + 70f, top + 6f), new Vector2(x0 + 70f + chipW, top + 6f + 26f));
        if (inputClick) ImGui.OpenPopup("##ts_ctl_input_pick");
        InputPopup(settings);
        long minute = Environment.TickCount64 / 60000L;
        if (_stateKind != kind || !ReferenceEquals(_stateUtc, settings.CalibratedUtc) || _stateMinute != minute)
        {
            _stateKind = kind; _stateUtc = settings.CalibratedUtc; _stateMinute = minute;
            _stateText = kind == DroneInputKind.Keyboard ? NoPad : "connected" + (settings.CalibratedUtc is { } cu ? " · calibrated " + CalibratedAgo(cu) : " · not calibrated");
        }
        string state = _stateText;
        dl.AddText(new Vector2(x0 + 78f + chipW, top + 11f), U32(kind == DroneInputKind.Keyboard ? Sub : Green), kind == DroneInputKind.Keyboard ? GKeyboard : Fa.CircleCheck);
        Txt_(dl, 11.5f, x0 + 98f + chipW, top + 12f, Sub, state); Say(state);
        Probe.CtlStatus = state;

        // ── Stick mode ──
        Txt_(dl, 12f, x0 + 16f, top + 46f, Sub, "Stick mode"); Say("Stick mode");
        string modeText = DroneControls.ModeLabel(settings.Mode);
        float modeW = ImGui.CalcTextSize(modeText).X * (12f / ImGui.GetFontSize()) + 36f;
        ChipButton(dl, "##ts_ctl_mode", x0 + 100f, top + 38f, modeW, modeText, null, Txt, out bool modeClick);
        Probe.CtlModeChip = (new Vector2(x0 + 100f, top + 38f), new Vector2(x0 + 100f + modeW, top + 38f + 26f));
        if (modeClick) DroneControlsStore.Store(settings with { Mode = settings.Mode == DroneStickMode.Mode2 ? DroneStickMode.Mode1 : DroneStickMode.Mode2 });
        settings = DroneControlsStore.Current;

        // ── both sticks live ──
        Span<float> pos = stackalloc float[4], flight = stackalloc float[4];
        for (int i = 0; i < 4; i++) pos[i] = pad is { GamepadAvailable: true } ? settings.Axes[i].Apply(pad.GamepadAxisRaw(settings.Axes[i].Index)) : 0f;
        DroneControls.Map(settings.Mode, pos, flight);
        bool m2 = settings.Mode == DroneStickMode.Mode2;
        string[] left = m2 ? LeftM2 : LeftM1, right = m2 ? RightM2 : RightM1;
        for (int s = 0; s < 2; s++)
        {
            float gx = x0 + 60f + s * 230f, gy = top + 76f;
            dl.AddRectFilled(new Vector2(gx, gy), new Vector2(gx + 150f, gy + 150f), U32(new Vector4(0.086f, 0.086f, 0.106f, 1f)), 6f);
            dl.AddRect(new Vector2(gx, gy), new Vector2(gx + 150f, gy + 150f), U32(new Vector4(0.29f, 0.29f, 0.33f, 1f)), 6f);
            dl.AddLine(new Vector2(gx + 75f, gy + 8f), new Vector2(gx + 75f, gy + 142f), U32(new Vector4(0.227f, 0.227f, 0.267f, 1f)));
            dl.AddLine(new Vector2(gx + 8f, gy + 75f), new Vector2(gx + 142f, gy + 75f), U32(new Vector4(0.227f, 0.227f, 0.267f, 1f)));
            float dx = pos[s * 2], dy = pos[s * 2 + 1];
            var dot = new Vector2(gx + 75f + dx * 65f, gy + 75f - dy * 65f);
            dl.AddCircleFilled(dot, 9f, U32(Blue)); dl.AddCircle(dot, 9f, U32(Txt), 0, 1.4f);
            Probe.CtlStick[s] = (new Vector2(gx, gy), new Vector2(gx + 150f, gy + 150f)); Probe.CtlDot[s] = dot;
            string label = s == 0 ? (m2 ? LeftLabel2 : LeftLabel1) : (m2 ? RightLabel2 : RightLabel1);
            DrawCentred(dl, _font, 11.5f, gx + 75f, gy + 158f, Txt, label); Say(label);
            long vk = ((long)MathF.Round(dx * 100f) + 200L) * 1000L + ((long)MathF.Round(dy * 100f) + 200L) + (m2 ? 0L : 1_000_000L);
            if (_valKey[s] != vk) { _valKey[s] = vk; _valText[s] = $"{(s == 0 ? left[0] : right[0])} {DroneControls.Signed(dx)} · {(s == 0 ? left[1] : right[1])} {DroneControls.Signed(dy)}"; }
            string vals = _valText[s];
            DrawCentred(dl, _font, 10.5f, gx + 75f, gy + 174f, Note, vals); Say(vals);
            // the axis each direction reads (a click moves it to the next hardware axis) and its reversal — small controls under the values
            for (int a = 0; a < 2; a++)
            {
                int ai = s * 2 + a; float bx = gx + 8f + a * 72f, by = gy + 190f;
                var cal = settings.Axes[ai];
                ImGui.SetCursorScreenPos(new Vector2(bx, by));
                if (ImGui.InvisibleButton(_axisIds[ai], new Vector2(34f, 16f)) && pad is { GamepadAxisCount: > 0 } p)
                    DroneControlsStore.Store(settings with { Axes = WithAxis(settings, ai, cal with { Index = (cal.Index + 1) % Math.Max(1, p.GamepadAxisCount) }) });
                if (_axisKey[ai] != cal.Index) { _axisKey[ai] = cal.Index; _axisText[ai] = (a == 0 ? "X " : "Y ") + "#" + cal.Index.ToString(CultureInfo.InvariantCulture); }
                Txt_(dl, 10f, bx, by + 2f, Sub, _axisText[ai]);
                ImGui.SetCursorScreenPos(new Vector2(bx + 36f, by));
                if (ImGui.InvisibleButton(_revIds[ai], new Vector2(30f, 16f))) DroneControlsStore.Store(settings with { Axes = WithAxis(settings, ai, cal with { Invert = !cal.Invert }) });
                dl.AddRect(new Vector2(bx + 36f, by + 2f), new Vector2(bx + 48f, by + 14f), U32(Sub), 2f);
                if (cal.Invert) dl.AddText(new Vector2(bx + 38f, by + 1f), U32(Green), Fa.Check);
                Txt_(dl, 9.5f, bx + 50f, by + 3f, Note, "rev");
            }
            settings = DroneControlsStore.Current;
        }

        // ── the switches (the station's buttons and where they are) and Calibrate ──
        float sx0 = x0 + 520f;
        SepText(dl, sx0 - 4f, top + 76f, x0 + w - 16f, "Switches");
        for (int i = 0; i < 4; i++)
        {
            float ry = top + 98f + i * 22f;
            Txt_(dl, 11f, sx0, ry, Sub, Switches[i, 0]); Txt_(dl, 11f, x0 + w - 20f - ImGui.CalcTextSize(Switches[i, 1]).X * (11f / ImGui.GetFontSize()), ry, Txt, Switches[i, 1]);
        }
        bool active = _calib.Active;
        ImGui.SetCursorScreenPos(new Vector2(sx0, top + 190f));
        if (PrimaryButton(active ? FinishId : CalibrateId, new Vector2(sx0, top + 190f), 140f, 28f)) ToggleCalibration();
        Probe.CtlCalibrate = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say(active ? FinishLabel : CalibrateLabel);
        if (_calibNote.Length > 0) { Wrapped(dl, 10.5f, sx0, top + 222f, x0 + w - 16f - sx0, active ? Amber : Sub, _calibNote); Say(_calibNote); }
        float dz = settings.Axes[0].Deadzone;
        ImGui.SetCursorScreenPos(new Vector2(sx0, top + 256f)); ImGui.SetNextItemWidth(80f);
        if (ImGui.SliderFloat("##ts_ctl_dz", ref dz, 0f, 0.4f, "dz %.2f"))
        {
            var axes = (DroneAxisCalibration[])settings.Axes.Clone();
            for (int i = 0; i < 4; i++) axes[i] = axes[i] with { Deadzone = dz };
            DroneControlsStore.Store(settings with { Axes = axes });
        }
        Txt_(dl, 10f, sx0 + 88f, top + 258f, Note, "deadzone");

        // ── the keyboard-and-mouse map ──
        float ky0 = top + 300f;
        SepText(dl, x0 + 16f, ky0, x0 + w - 16f, "Keyboard and mouse — the simplified adapter");
        for (int i = 0; i < KeyCaps.Length; i++)
        {
            float kx = x0 + 26f + (i % 2) * 320f, ky = ky0 + 20f + (i / 2) * 26f;
            float kw = ImGui.CalcTextSize(KeyCaps[i]).X * (11.5f / ImGui.GetFontSize()) + 14f;
            dl.AddRectFilled(new Vector2(kx, ky), new Vector2(kx + kw, ky + 20f), U32(new Vector4(0.165f, 0.165f, 0.2f, 1f)), 3f);
            dl.AddRect(new Vector2(kx, ky), new Vector2(kx + kw, ky + 20f), U32(new Vector4(0.333f, 0.333f, 0.373f, 1f)), 3f);
            Txt_(dl, 11.5f, kx + 7f, ky + 3f, Txt, KeyCaps[i]); Txt_(dl, 11f, kx + kw + 10f, ky + 3f, Sub, KeyMeanings[i]);
            Say(KeyCaps[i]); Say(KeyMeanings[i]);
        }
        Probe.CtlKeyRows = (KeyCaps.Length + 1) / 2;

        // ── the level cap (Q-4): shown while keyboard and mouse is the input in use ──
        float ny = ky0 + 20f + Probe.CtlKeyRows * 26f + 6f;
        Probe.CtlNoticeShown = kind == DroneInputKind.Keyboard;
        if (Probe.CtlNoticeShown)
        {
            dl.AddRectFilled(new Vector2(x0 + 16f, ny), new Vector2(x0 + w - 16f, ny + 30f), U32(new Vector4(0.227f, 0.18f, 0.063f, 1f)), 3f);
            dl.AddRect(new Vector2(x0 + 16f, ny), new Vector2(x0 + w - 16f, ny + 30f), U32(Amber), 3f);
            dl.AddText(new Vector2(x0 + 26f, ny + 8f), U32(Amber), Fa.CircleInfo);
            Txt_(dl, 11f, x0 + 46f, ny + 8f, Amber, DroneControls.KeyboardCapNotice); Say(DroneControls.KeyboardCapNotice);
            Probe.CtlNotice = (new Vector2(x0 + 16f, ny), new Vector2(x0 + w - 16f, ny + 30f));
        }
        if (PrimaryButton(CtlDoneId, new Vector2(x0 + w - 136f, ny + 44f), 120f, 28f)) CloseControls();
        Probe.CtlDone = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say(DoneLabel);
        EndPage();
    }

    private static DroneAxisCalibration[] WithAxis(DroneControlSettings s, int i, DroneAxisCalibration a)
    {
        var axes = (DroneAxisCalibration[])s.Axes.Clone(); axes[i] = a; return axes;
    }

    /// <summary>"3 days ago" from the stored stamp; the stamp itself when it does not read.</summary>
    private static string CalibratedAgo(string utc)
    {
        if (!DateTime.TryParse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var at)) return utc;
        var d = DateTime.UtcNow - at;
        return d.TotalMinutes < 2 ? "just now" : d.TotalHours < 2 ? $"{(int)d.TotalMinutes} min ago" : d.TotalDays < 2 ? $"{(int)d.TotalHours} h ago" : $"{(int)d.TotalDays} days ago";
    }

    private void InputPopup(DroneControlSettings settings)
    {
        if (!ImGui.BeginPopup("##ts_ctl_input_pick")) return;
        foreach (var (choice, label) in new[] { (DroneInputChoice.Auto, "Automatic (the best attached)"), (DroneInputChoice.Joystick, "Radio transmitter (USB)"), (DroneInputChoice.Gamepad, "Gamepad"), (DroneInputChoice.Keyboard, "Keyboard and mouse") })
            if (ImGui.Selectable(label, settings.Choice == choice)) DroneControlsStore.Store(settings with { Choice = choice });
        ImGui.EndPopup();
    }

    /// <summary>A pill button with an optional glyph and a drop arrow (the mockup's chip with <c>arrow=True</c>).</summary>
    private void ChipButton(ImDrawListPtr dl, string id, float x, float y, float w, string text, string? glyph, Vector4 glyphCol, out bool clicked)
    {
        ImGui.SetCursorScreenPos(new Vector2(x, y));
        clicked = ImGui.InvisibleButton(id, new Vector2(w, 26f));
        bool hot = ImGui.IsItemHovered();
        dl.AddRectFilled(new Vector2(x, y), new Vector2(x + w, y + 26f), U32(hot ? BtnGreyHot : BtnGrey), 13f);
        float tx = x + 12f;
        if (glyph is not null) { dl.AddText(new Vector2(tx, y + 6f), U32(glyphCol), glyph); tx += 20f; }
        Txt_(dl, 12f, tx, y + 6f, Txt, text); Say(text);
        dl.AddText(new Vector2(x + w - 18f, y + 6f), U32(Sub), GCaretDown);
    }
}
