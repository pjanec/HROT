using System;
using System.IO;
using System.Globalization;
using System.Numerics;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Panels;
using Hrot.UI.Common.Rules;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19 T1 / §19a — the trainee station's <b>log-in page in a REAL ImGui frame</b> (Xvfb), over a fake <see cref="ITrainingStation"/>: the mockup's texts, the two
/// fields and the button left-aligned at ONE x and one width (measured, ±1 px), the error box ONLY after a failed try and with the flow's refusal text, the PIN never drawn, nothing drawn in other states, a steady frame at 0 B.
/// The frame is rendered to PNG (<c>HROT_RAIL_SHOTS</c>) for the fidelity check — evidence, never committed.
/// 🔴 Red-proof (compile): the error box drawn unconditionally (<c>ErrorText</c> ignoring <c>_tried</c>) ⇒ <c>NoErrorBeforeAFailedTry</c> step fails.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class TrainingStationScreensFrameRail
{
    private sealed class FakeStation : ITrainingStation
    {
        public StationScreenState State = StationScreenState.Idle; public TrainingStationMode Mode = TrainingStationMode.None; public string Refusal = ""; public string? Answer, Trainee, ShownArea, Chosen, OfferAreaValue, ClosedAndChose; public int Backs, Starts, Closes;
        public bool CanReplayValue, InReviewValue; public string? ReplayReason, ReplayBlocked; public double? WatchedAt, RunStartValue = 12.5; public int BackedCount; public ProgressHistory? HistoryValue; public string? HistoryAreaValue, ShownHistory; public Briefing? BriefingValue; public AttemptPreview? PreviewValue; public StationVerdictView? VerdictValue;
        public AreaOverview[]? AreasValue; public Offer? OfferValue;
        public string? LastId, LastPin; public int LogIns;
        private TrainingFlowView? _view;
        public TrainingFlowView? Snapshot { get { if (_view is null || _view.State != State || _view.Mode != Mode || !ReferenceEquals(_view.LastRefusal, Refusal) || !ReferenceEquals(_view.Verdict, VerdictValue)) _view = new TrainingFlowView(State, Mode, Trainee, Refusal, VerdictValue); return _view; } }
        public AreaOverview[]? Areas => AreasValue; public Offer? Offer => OfferValue; public string? OfferArea => OfferAreaValue; public void ShowArea(string area) => ShownArea = area; public Briefing? Briefing => BriefingValue; public ProgressHistory? History => HistoryValue; public string? HistoryArea => HistoryAreaValue; public void ShowHistory(string area) => ShownHistory = area; public bool CanWatchReplay => CanReplayValue; public string? WatchReplayReason => ReplayReason; public bool InReview => InReviewValue; public double? RunStartSim => RunStartValue;
        public string? WatchReplay(double at) { WatchedAt = at; return ReplayBlocked; } public string? BackToDebrief() { BackedCount++; return null; }
        public AttemptPreview? Preview => PreviewValue; public string? CloseAndChoose(string stepId) { ClosedAndChose = stepId; return null; } public ProgressSnapshot? Progress => null;
        public string? LogIn(string militaryId, string pin) { LastId = militaryId; LastPin = pin; LogIns++; return Answer; }
        // ⭐ trainee §19a.3 — the rack, the picked ids of the last log-in and T4's weapon
        public RackItem[]? RackValue; public RackItem? WeaponValue; public string[]? LastReplicas; public string StationIdValue = "desk-01";
        public RackItem[]? Rack => RackValue; public RackItem? Weapon => WeaponValue; public string? StationId => StationIdValue;
        public string? LogIn(string militaryId, string pin, string[] replicas) { LastReplicas = replicas; return LogIn(militaryId, pin); }
        public int CloseStations; public string? CloseAnswer; public string? CloseStation() { CloseStations++; return CloseAnswer; }
        public string? LogOut() => null; public string? Choose(string stepId) { Chosen = stepId; return null; } public string? Back() { Backs++; return null; } public string? Start() { Starts++; return null; } public string? GiveUp() => null; public string? CloseDebrief() { Closes++; return null; }
    }

    private static string ShotPath(string name)
    {
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-rail-shots");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, name);
    }

    // ── ⭐ CE-2514 (DT-4, drone design §8 D4, mockup drone-training.svg D4) — the controls page ─────────────────────────────────────────────────────────────────────────────

    private sealed class FakePad : Fdp.Toolkit.Vis2D.Abstractions.IInputProvider
    {
        public Vector2 MousePosition => default; public Vector2 MouseDelta => default; public float MouseWheelMove => 0f;
        public bool IsMouseButtonPressed(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false; public bool IsMouseButtonDown(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false; public bool IsMouseButtonReleased(Fdp.Toolkit.Vis2D.Abstractions.MapMouseButton b) => false;
        public bool IsKeyPressed(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false; public bool IsKeyDown(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false; public bool IsKeyReleased(Fdp.Toolkit.Vis2D.Abstractions.MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0; public bool IsMouseCaptured => false; public bool IsKeyboardCaptured => false;
        public bool Connected = true; public string Name = "RadioMaster Pocket"; public float[] Raw = new float[8];
        public bool GamepadAvailable => Connected; public int GamepadAxisCount => Connected ? Raw.Length : 0; public string GamepadName => Name;
        public float GamepadAxisRaw(int index) => Connected && index >= 0 && index < Raw.Length ? Raw[index] : 0f;
    }

    /// <summary>
    /// ⭐ CE-2514 (DT-4, drone design §5, §8 D4; mockup <c>drone-training.svg</c> D4) — the drone CONTROLS PAGE in a REAL ImGui frame: the input chip and its state, the stick mode, BOTH STICKS LIVE (the dot is where the
    /// calibrated stick is), the switch assignments, Calibrate (a first press takes the centres, the sweep takes the ends, the second stores them with a stamp), the keyboard-and-mouse map in its 4 × 2 grid, and the
    /// level-cap notice ONLY while keyboard and mouse is the input in use (Q-4). Measured where the mockup puts each element (the two stick boxes 150 × 150, 230 apart; Done bottom-right); the mode chip's click swaps
    /// the stick labels (Mode 1); a steady frame allocates nothing. PNGs to <c>HROT_RAIL_SHOTS</c> as <c>training-d4-*.png</c>.
    /// 🔴 Red-proof (compile): the notice drawn unconditionally ⇒ the transmitter step goes red; <c>Calibrate</c> storing no stamp ⇒ the calibration step goes red.
    /// </summary>
    [SkippableFact]
    public void D4_TheControlsPage_ShowsBothSticksLive_Calibrates_AndTheKeyboardCapOnlyForTheKeyboard()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        string path = Path.Combine(Path.GetTempPath(), "hrot-d4-" + Guid.NewGuid().ToString("N") + ".json");
        Hrot.UI.Common.Map3D.DroneControlsStore.Path = path; Hrot.UI.Common.Map3D.DroneControlsStore.Reset();
        try
        {
            var st = new FakeStation { State = StationScreenState.Briefing, Trainee = "Pvt. Eva Horáková", OfferAreaValue = "drone",
                BriefingValue = new Briefing(new StepRef("dt-controls", 1, "D-1"), new ScenarioRunStamp("r-1", new ContentRef("training/drone/dt-course-kit", 1, "h")), "Basic flight", "Fly the route.", Array.Empty<IndicatorInfo>(), "Stay in the corridor.", null) };
            var pad = new FakePad();
            using var screens = new TrainingStationScreens(() => st) { ControlsInput = () => pad, ControlsNow = () => "2026-12-08T10:00:00Z" };
            using var frame = UiFrameHarness.Begin(1280, 760);
            void Draw(int n = 3) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
            void Click(Vector2 at)
            {
                void Pos() { ImGui.GetIO().AddMousePosEvent(at.X, at.Y); Raylib_cs.Raylib.SetMousePosition((int)at.X, (int)at.Y); }
                frame.Step(() => { Pos(); screens.Render(); });
                frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, true); screens.Render(); });
                frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, false); screens.Render(); });
                Draw(1);
            }
            Vector2 Mid((Vector2 Min, Vector2 Max) r) => (r.Min + r.Max) / 2f;
            var p = screens.Probe;

            // the briefing of a drone step carries the Controls link; a transmitter never calibrated opens the page by itself, once
            Draw(1);
            Assert.Equal("T4", p.Screen);
            Draw(2);
            Assert.True(screens.ControlsOpen, "a transmitter with no calibration: the page opens by itself");
            screens.CloseControls(); Draw();
            Assert.False(screens.ControlsOpen);
            Draw();
            Assert.False(screens.ControlsOpen, "…and only once");
            Click(Mid(p.CtlControlsLink));
            Assert.True(screens.ControlsOpen, "the Controls link opens it");
            Draw();

            // the page, as the mockup lays it out
            Assert.Equal("D4", p.Screen);
            foreach (var t in new[] { "Input", "Stick mode", "Radio transmitter (USB)", "Mode 2 — throttle left", "LEFT · throttle / yaw", "RIGHT · pitch / roll", "Calibrate",
                                      "Keyboard and mouse — the simplified adapter", "W / S", "A / D", "Q / E", "R / F", "1 2 3", "H", "mouse", "click", "Done" }) Assert.Contains(t, p.Texts);
            Assert.Contains("connected · not calibrated", p.Texts);
            var (l, r) = (p.CtlStick[0], p.CtlStick[1]);
            Assert.InRange(l.Max.X - l.Min.X, 149f, 151f); Assert.InRange(l.Max.Y - l.Min.Y, 149f, 151f);
            Assert.InRange(r.Min.X - l.Min.X, 229f, 231f); Assert.InRange(MathF.Abs(r.Min.Y - l.Min.Y), 0f, 1f);   // two boxes, 230 apart, one row
            Assert.InRange(p.CtlCalibrate.Max.X - p.CtlCalibrate.Min.X, 139f, 141f);
            Assert.True(p.CtlCalibrate.Min.X > r.Max.X, "the switches column is right of the sticks");
            Assert.Equal(4, p.CtlKeyRows);
            Assert.False(p.CtlNoticeShown, "a transmitter flies the manual modes: no level-cap notice");
            Assert.True(p.CtlDone.Min.Y > p.CtlKeyRows * 26f + l.Max.Y, "Done sits under the keyboard map");
            frame.Screenshot(ShotPath("training-d4-transmitter.png"));

            // both sticks LIVE: raw left X 0.5, left up 1 (raw −1), right X −0.5, right up 1 — the dots move by the calibrated amount (the deadzone, then the range)
            Array.Clear(pad.Raw); Draw();
            var rest = (p.CtlDot[0], p.CtlDot[1]);
            Assert.InRange(MathF.Abs(rest.Item1.X - (l.Min.X + 75f)), 0f, 0.5f); Assert.InRange(MathF.Abs(rest.Item1.Y - (l.Min.Y + 75f)), 0f, 0.5f);
            pad.Raw[0] = 0.5f; pad.Raw[1] = -1f; pad.Raw[2] = -0.5f; pad.Raw[3] = 1f; Draw();
            float half = (0.5f - Hrot.UI.Common.Map3D.DroneAxisCalibration.DefaultDeadzone) / (1f - Hrot.UI.Common.Map3D.DroneAxisCalibration.DefaultDeadzone);
            Assert.InRange(p.CtlDot[0].X - (l.Min.X + 75f), half * 65f - 0.6f, half * 65f + 0.6f);   // yaw right
            Assert.InRange((l.Min.Y + 75f) - p.CtlDot[0].Y, 64.4f, 65.6f);                              // throttle full up (the dot's y is up-negative)
            Assert.InRange(p.CtlDot[1].X - (r.Min.X + 75f), -half * 65f - 0.6f, -half * 65f + 0.6f);   // roll left
            Assert.InRange(p.CtlDot[1].Y - (r.Min.Y + 75f), 64.4f, 65.6f);                              // pitch: raw +1 is DOWN (reversed): the dot is under the centre
            Assert.Contains("yaw +0.41 · throttle +1.00", p.Texts);
            frame.Screenshot(ShotPath("training-d4-sticks-live.png"));

            // Mode 1: a click on the mode chip swaps throttle and pitch on the labels and in the readout
            Click(Mid(p.CtlModeChip));
            Draw();
            Assert.Contains("Mode 1 — throttle right", p.Texts); Assert.Contains("LEFT · pitch / yaw", p.Texts); Assert.Contains("RIGHT · throttle / roll", p.Texts);
            Assert.Equal(Hrot.UI.Common.Map3D.DroneStickMode.Mode1, Hrot.UI.Common.Map3D.DroneControlsStore.Current.Mode);
            Assert.Equal(Hrot.UI.Common.Map3D.DroneStickMode.Mode1, Hrot.UI.Common.Map3D.DroneControlSettings.Load(path).Mode);   // saved at once
            frame.Screenshot(ShotPath("training-d4-mode1.png"));
            Click(Mid(p.CtlModeChip)); Draw();
            Assert.Equal(Hrot.UI.Common.Map3D.DroneStickMode.Mode2, Hrot.UI.Common.Map3D.DroneControlsStore.Current.Mode);

            // calibrate: centres at rest, sweep every end, finish ⇒ stored with the stamp; the state line says so
            Array.Clear(pad.Raw); pad.Raw[0] = 0.04f; Draw();
            Click(Mid(p.CtlCalibrate)); Draw(1);
            Assert.True(screens.CalibrationActive);
            Assert.True(p.Texts.Contains(TrainingStationScreens.FinishLabel), string.Join(" | ", p.Texts));
            for (int a = 0; a < 4; a++) foreach (float v in new[] { -0.95f, 0.9f }) { Array.Clear(pad.Raw); pad.Raw[a] = v; Draw(1); }
            Array.Clear(pad.Raw);
            Click(Mid(p.CtlCalibrate));
            Assert.False(screens.CalibrationActive);
            var stored = Hrot.UI.Common.Map3D.DroneControlsStore.Current;
            Assert.Equal("2026-12-08T10:00:00Z", stored.CalibratedUtc);
            Assert.Equal(0.04f, stored.Axes[0].Centre, 3); Assert.Equal(-0.95f, stored.Axes[0].Min, 3); Assert.Equal(0.9f, stored.Axes[3].Max, 3);
            Draw();
            Assert.Contains("Calibrated.", p.Texts);

            // keyboard and mouse as the input in use: the level-cap notice appears (Q-4), with its words
            pad.Connected = false; Draw();
            Assert.True(p.CtlNoticeShown);
            Assert.Contains(Hrot.UI.Common.Map3D.DroneControls.KeyboardCapNotice, p.Texts);
            Assert.Contains("Keyboard and mouse", p.Texts);
            frame.Screenshot(ShotPath("training-d4-keyboard.png"));

            // a steady frame allocates nothing (keyboard, then a transmitter held still)
            Draw(3);
            long delta = -1;
            frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
            Assert.Equal(0L, delta);
            pad.Connected = true; Draw(4);
            frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
            Assert.Equal(0L, delta);

            // Done closes it
            Click(Mid(p.CtlDone));
            Assert.False(screens.ControlsOpen);
            Draw();
            Assert.Equal("T4", p.Screen);
        }
        finally { Hrot.UI.Common.Map3D.DroneControlsStore.Path = Hrot.UI.Common.Map3D.DroneControlSettings.DefaultPath(); Hrot.UI.Common.Map3D.DroneControlsStore.Reset(); try { File.Delete(path); } catch (IOException) { } }
    }

    [SkippableFact]
    public void T1_LogIn_DrawsTheMockupAndTheErrorOnlyAfterAFailedTry()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation();
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }

        // Idle ⇒ T1 drawn, no error box yet — even when the flow carries an OLD refusal (an earlier session's): only a try made HERE shows one
        st.Refusal = "stale: the exercise ended";
        Draw();
        Assert.True(screens.Visible);
        var p = screens.Probe;
        Assert.Equal(StationScreenState.Idle, p.Page);
        foreach (var t in new[] { "Self-training", "Military id", "PIN", "Log in", "Log in with your military id and PIN" }) Assert.Contains(t, p.Texts);
        Assert.False(p.ErrorShown);   // NoErrorBeforeAFailedTry
        var (id, pin, btn) = (p.IdField, p.PinField, p.LogInButton);
        Assert.True(id.Max.X - id.Min.X > 100f);
        Assert.InRange(MathF.Abs(id.Min.X - pin.Min.X), 0f, 1f); Assert.InRange(MathF.Abs(id.Min.X - btn.Min.X), 0f, 1f);
        Assert.InRange(MathF.Abs((id.Max.X - id.Min.X) - (pin.Max.X - pin.Min.X)), 0f, 1f); Assert.InRange(MathF.Abs((id.Max.X - id.Min.X) - (btn.Max.X - btn.Min.X)), 0f, 1f);
        Assert.True(id.Max.Y <= pin.Min.Y && pin.Max.Y <= btn.Min.Y);   // id above PIN above the button
        frame.Screenshot(ShotPath("training-t1-login.png"));
        st.Refusal = "";

        // a failed try: the station refuses ⇒ the error box shows its text; the PIN was sent but is never drawn
        st.Answer = "Wrong PIN — 3 tries left before the account locks for 15 minutes.";
        screens.SetFields("CZ-104-88213", "246810");
        Assert.Equal(st.Answer, screens.Submit());
        Assert.Equal(("CZ-104-88213", "246810"), (st.LastId, st.LastPin));
        Draw();
        Assert.True(p.ErrorShown);
        Assert.Contains(st.Answer, p.Texts);
        Assert.DoesNotContain(p.Texts, t => t.Contains("246810"));
        Assert.True(p.ErrorBox.Min.Y >= btn.Max.Y);
        frame.Screenshot(ShotPath("training-t1-login-error.png"));

        // the flow's own refusal (a service answer arriving later) shows too
        st.Answer = null; st.Refusal = "The account is locked until 14:30.";
        screens.SetFields("CZ-104-88213", "246810");   // the active field re-reads the frame's own edit buffer, so type again just before the try
        Assert.Null(screens.Submit());
        Draw();
        Assert.Contains("The account is locked until 14:30.", p.Texts);

        // a steady frame allocates nothing
        Draw(3);
        long delta = -1;
        frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, delta);

        // another state: nothing drawn
        st.State = StationScreenState.Running;
        Draw();
        Assert.False(screens.Visible);
        Assert.Null(p.Page); Assert.Empty(p.Texts);
        st.State = StationScreenState.Idle; st.Mode = TrainingStationMode.InstructorLed;
        Draw();
        Assert.Null(p.Page);
    }

    /// <summary>
    /// ⭐ CE-4814 ST-6 (§19a.5, mockup T1b <c>training-rack-pick.svg</c>) — T1 carries <c>Close the station</c>: id <c>##ts_close_station</c>, BOTTOM-LEFT of the page (14 px from the left, 18 px from the bottom, 170 × 28 — the mockup),
    /// the grey sign-out icon, drawn whenever T1 draws (with and without a rack, before and after a log-in), a click calls <c>CloseStation</c> on the port once, a refusal shows in the error box, and a steady frame allocates 0 B.
    /// 🔴 Red-proof (compile): the click not calling <c>CloseStation</c> ⇒ the <c>CloseStations</c> assertion fails.
    /// </summary>
    [SkippableFact]
    public void T1_CloseTheStation_SitsBottomLeft_AndAClickClosesThePort()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { RackValue = TheRack() };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw();
        var p = screens.Probe; var b = p.CloseStationButton;
        Assert.Equal("##ts_close_station", TrainingStationScreens.CloseStationButtonId);
        Assert.Contains("Close the station", p.Texts);
        Assert.InRange(b.Min.X, 13f, 15f);                                   // the mockup: 14 px from the left …
        Assert.InRange(760f - b.Max.Y, 17f, 19f);                            // … 18 px from the bottom
        Assert.InRange(b.Max.X - b.Min.X, 169f, 171f); Assert.InRange(b.Max.Y - b.Min.Y, 27f, 29f);
        Assert.True(b.Min.X < p.LogInButton.Min.X && b.Min.Y > p.LogInButton.Max.Y, "bottom-left: left of and below the log-in column");
        frame.Screenshot(ShotPath("training-t1-close-station.png"));

        // a click on the button's centre reaches the port exactly once; the page stays up while the port still has the flow
        float mx = (b.Min.X + b.Max.X) / 2f, my = (b.Min.Y + b.Max.Y) / 2f;
        void Pos() { ImGui.GetIO().AddMousePosEvent(mx, my); Raylib_cs.Raylib.SetMousePosition((int)mx, (int)my); }
        frame.Step(() => { Pos(); screens.Render(); });
        frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, true); screens.Render(); });
        frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, false); screens.Render(); });
        Draw();
        Assert.Equal(1, st.CloseStations);
        // the port refuses (a run is active): its reason shows in the error box
        st.CloseAnswer = "a run is active: finish it before closing the station";
        Assert.Equal(st.CloseAnswer, screens.CloseStation()); Draw();
        Assert.True(p.ErrorShown); Assert.Contains(st.CloseAnswer, p.Texts);
        st.CloseAnswer = null;

        // no rack: still drawn, still bottom-left
        st.RackValue = null; Draw();
        Assert.InRange(p.CloseStationButton.Min.X, 13f, 15f); Assert.InRange(760f - p.CloseStationButton.Max.Y, 17f, 19f);

        // not on a page that is not T1
        st.State = StationScreenState.Running; Draw();
        Assert.Empty(p.Texts);

        // a steady frame allocates nothing
        st.State = StationScreenState.Idle; Draw(4);
        long delta = -1;
        frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, delta);
    }

    private static RackItem[] TheRack() => new[]
    {
        new RackItem("B-V01", "Binoculars (virtual)", "binoculars"), new RackItem("B-V02", "Binoculars 2 (virtual, preset 10x)", "binoculars"), new RackItem("B-V03", "Binoculars 3 (virtual, preset 10x)", "binoculars"),
        new RackItem("R-V01", "Rifle (virtual)", "rifle"), new RackItem("R-V02", "Pistol (virtual)", "pistol"),
    };

    /// <summary>
    /// ⭐ trainee §19a.3 RP-1 (mockup T1b, <c>training-rack-pick.svg</c>) in a real frame: one row per rack replica — the tick box at ONE x, one row height, the kind icon in ITS colour (rifle red · pistol orange · binoculars teal), the name, the id right-aligned
    /// at one x; nothing ticked by default; Log in sends the ticked ids (in rack order) and only them; the ticks start empty again after a session; the Log in button sits under the last row; 0 B steady.
    /// 🔴 Red-proof (compile): Submit sending <c>[]</c> instead of the ticks ⇒ the LastReplicas assertion fails.
    /// </summary>
    [SkippableFact]
    public void T1b_RackPick_ListsTheRack_NothingTickedByDefault_AndLogInSendsTheTicks()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { RackValue = TheRack() };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw();
        var p = screens.Probe;
        Assert.Equal("T1", p.Screen);
        Assert.Equal(5, p.RackCount);
        Assert.Equal("What you hold — desk-01's rack", p.RackHeader);
        for (int i = 0; i < 5; i++) Assert.False(p.Rack[i].Ticked);                                       // ⭐ nothing ticked by default
        // the mockup's alignment: boxes at ONE x with ONE pitch, names at one x, ids right-aligned at one x
        float x0 = p.Rack[0].Box.Min.X, pitch = p.Rack[1].Box.Min.Y - p.Rack[0].Box.Min.Y;
        Assert.InRange(pitch, 27f, 29f);
        for (int i = 0; i < 5; i++)
        {
            Assert.InRange(MathF.Abs(p.Rack[i].Box.Min.X - x0), 0f, 0.5f);
            Assert.InRange(MathF.Abs(p.Rack[i].Box.Min.Y - (p.Rack[0].Box.Min.Y + i * pitch)), 0f, 0.5f);
            Assert.Equal(p.Rack[0].NameX, p.Rack[i].NameX); Assert.Equal(p.Rack[0].IdRight, p.Rack[i].IdRight);
        }
        // the icons are the kind's colour, never monochrome
        Assert.Equal(IndicatorIcons.Rgb("binoculars"), p.Rack[0].IconRgb); Assert.Equal(IndicatorIcons.Rgb("rifle"), p.Rack[3].IconRgb); Assert.Equal(IndicatorIcons.Rgb("pistol"), p.Rack[4].IconRgb);
        Assert.Equal(0xE65555u, p.Rack[3].IconRgb); Assert.Equal(0xF29B38u, p.Rack[4].IconRgb); Assert.Equal(0x3EC6B0u, p.Rack[0].IconRgb);
        Assert.Contains("Rifle (virtual)", p.Texts); Assert.Contains("R-V01", p.Texts);
        Assert.True(p.Rack[4].Box.Max.Y <= p.LogInButton.Min.Y, "the Log in button sits under the last row");
        frame.Screenshot(ShotPath("training-t1b-rack.png"));

        // ticking: by the box's own id (what a ui row clicks)
        screens.TickRack("R-V01", true); screens.TickRack("B-V02", true);
        screens.SetFields("DEV-001", "000000");
        Assert.Null(screens.Submit());
        Assert.Equal(new[] { "B-V02", "R-V01" }, st.LastReplicas);                                          // the ticks, in RACK order
        Draw();
        Assert.True(p.Rack[3].Ticked);
        frame.Screenshot(ShotPath("training-t1b-rack-ticked.png"));

        // the session is over (the station is no longer Idle, then Idle again): a fresh log-in starts with none
        st.State = StationScreenState.Choosing; st.Mode = TrainingStationMode.Self; Draw();
        st.State = StationScreenState.Idle; st.Mode = TrainingStationMode.None; Draw();
        Assert.All(p.Rack.GetRange(0, 5), r => Assert.False(r.Ticked));
        screens.SetFields("DEV-001", "000000"); Assert.Null(screens.Submit()); Assert.Empty(st.LastReplicas!);

        // no rack (no catalogue / station) ⇒ the T1 of before, with the 2-argument path still working
        st.RackValue = null; Draw();
        Assert.Equal(0, p.RackCount);

        // a steady frame allocates nothing
        st.RackValue = TheRack(); Draw(4);
        long delta = -1;
        frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, delta);
    }

    /// <summary>⭐ trainee §19a.3 RP-4 (mockup T4) — the weapon line has two states: the picked replica (kind icon in its colour · name · id, the crosshair note), or the AMBER "none — tick it on the log-in screen" warning with how to fix it.</summary>
    [SkippableFact]
    public void T4_WeaponLine_HasTwoStates()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Briefing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král", BriefingValue = TheBriefing(), OfferValue = TheOffer(), OfferAreaValue = "marksmanship" };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        var p = screens.Probe;
        Draw();
        Assert.Equal("T4", p.Screen);
        Assert.True(p.WeaponNone);                                                                          // nothing picked ⇒ the amber warning
        Assert.Equal("Your weapon: none — tick it on the log-in screen", p.WeaponLine);
        Assert.Contains("log out and back in to pick a replica from the rack", p.Texts);
        Assert.Equal(0xF2C033u, p.WeaponIconRgb);
        frame.Screenshot(ShotPath("training-t4-weapon-none.png"));
        st.WeaponValue = new RackItem("R-V01", "Rifle (virtual)", "rifle"); Draw();
        Assert.False(p.WeaponNone);
        Assert.Equal("Your weapon: Rifle (virtual) · R-V01", p.WeaponLine);
        Assert.Equal(IndicatorIcons.Glyph("rifle"), p.WeaponGlyph); Assert.Equal(0xE65555u, p.WeaponIconRgb);
        Assert.Contains("not connected yet ⇒ the crosshair aims it until the replica is heard", p.Texts);
        Assert.True(p.WeaponRect.Max.Y <= p.StartButton.Min.Y, "the weapon line sits above Start");
        frame.Screenshot(ShotPath("training-t4-weapon-rifle.png"));
        Draw(3);
        long delta = -1;
        frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); delta = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, delta);
    }

    private static StepRef Ref(string id) => new("nav-basic", 1, id);

    private static Offer TheOffer() => new(new[]
    {
        new OfferStep(Ref("M-1"), "Grouping 25 m", "training", 1, StepOpen.Open, null, "4.1 cm", 5),
        new OfferStep(Ref("M-2"), "Known distance 100 m", "training", 1, StepOpen.Open, null, "83 / 100", 2),
        new OfferStep(Ref("M-3"), "Basic check", "rehearsal", 1, StepOpen.Open, null, "GO · 21 Nov", 1),
        new OfferStep(Ref("M-4"), "Field fire 50–300 m", "training", 2, StepOpen.Open, null, null, 0),
        new OfferStep(Ref("M-5"), "Positions", "training", 2, StepOpen.Open, null, null, 0),
        new OfferStep(Ref("M-6"), "Qualification", "rehearsal", 2, StepOpen.Locked, "locked — proficiency in M-4 and M-5 first", null, 0),
    }, new[] { new OfferRecommendation(Ref("M-4"), "weakest skill first") }, false);

    /// <summary>
    /// ⭐ T2 (skill areas) and T3 (the plan of one area) in a real frame, under cs-CZ (numbers invariant): the cards (name, level chip, proficiency bar in THE bar rule's colour, readiness, Next), a Train button per card at ONE x;
    /// Train ⇒ <c>ShowArea</c> and T3 (loading… until the offer arrives); the rows in order with their kind words, a locked row showing its Why and not selectable, the ★ on the recommended row, Open briefing ⇒ <c>Choose</c>; 0 B steady.
    /// 🔴 Red-proof (compile): <c>SelectStep</c> without the locked-row guard ⇒ the locked-row selection assertion fails.
    /// </summary>
    [SkippableFact]
    public void T2_Areas_And_T3_Plan_DrawTheMockup()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var culture = CultureInfo.CurrentCulture; CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
        try
        {
            var st = new FakeStation { State = StationScreenState.Choosing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král" };
            st.AreasValue = new[]
            {
                new AreaOverview("marksmanship", "Marksmanship — rifle", "person-rifle", 1, "Basic", 0.62, Readiness.Nearly, new OfferRecommendation(Ref("M-4"), "weakest skill first")),
                new AreaOverview("observation", "Observation and reporting", "binoculars", 0, "", 0.0, Readiness.NotYet, null),
            };
            using var screens = new TrainingStationScreens(() => st);
            using var frame = UiFrameHarness.Begin(1280, 760);
            void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }

            // ── T2
            Draw();
            var p = screens.Probe;
            Assert.True(screens.Visible);
            Assert.Equal("T2", p.Screen); Assert.Equal(2, p.CardCount);
            Assert.Contains("Your skill areas", p.Texts); Assert.Contains("My progress", p.Texts); Assert.Contains("Pvt. Adam Král", p.Texts);
            var c0 = p.Cards[0]; var c1 = p.Cards[1];
            Assert.Equal("Marksmanship — rifle", c0.Name); Assert.Equal("Level 1 · Basic", c0.Level); Assert.Equal("nearly ready for the next level", c0.Readiness); Assert.Equal("Next: M-4", c0.Next);
            Assert.Equal("not started", c1.Level); Assert.Equal("not ready for the next level", c1.Readiness); Assert.Equal("", c1.Next);
            float f = IndicatorBars.Fill(0.62f, 1f, 0f);
            Assert.Equal(f, c0.Fill, 3); Assert.Equal(IndicatorBars.Ramp(f), c0.BarRgb); Assert.NotEqual(IndicatorBars.Ramp(0f), c0.BarRgb);
            Assert.InRange(MathF.Abs(c0.Train.Min.X - c1.Train.Min.X), 0f, 1f); Assert.InRange(MathF.Abs((c0.Train.Max.X - c0.Train.Min.X) - (c1.Train.Max.X - c1.Train.Min.X)), 0f, 1f);
            Assert.True(c1.Train.Min.Y > c0.Train.Max.Y);
            Assert.DoesNotContain(p.Texts, t => t.Contains(','));   // no decimal commas under cs-CZ
            frame.Screenshot(ShotPath("training-t2-areas.png"));
            long d2 = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d2 = GC.GetAllocatedBytesForCurrentThread() - a; });
            Assert.Equal(0L, d2);

            // ── Train ⇒ ShowArea + T3 (loading until the offer arrives)
            screens.TrainArea("marksmanship");
            Assert.Equal("marksmanship", st.ShownArea);
            Draw();
            Assert.Equal("T3", p.Screen); Assert.Contains("Loading…", p.Texts); Assert.Equal(0, p.RowCount);
            st.OfferValue = TheOffer(); st.OfferAreaValue = "marksmanship";
            Draw();
            Assert.Equal("T3", p.Screen); Assert.Equal(8, p.RowCount);
            Assert.Equal(new[] { "", "M-1", "M-2", "M-3", "", "M-4", "M-5", "M-6" }, System.Linq.Enumerable.Select(p.Rows, r => r.StepId).Take(8));
            Assert.Equal("Level 1 — Basic", p.Texts.Find(t => t.StartsWith("Level 1 —")));
            Assert.Equal(new[] { "Training", "Training", "Rehearsal", "Training", "Training", "Rehearsal" }, System.Linq.Enumerable.Select(p.Rows, r => r.Kind).Where(k => k.Length > 0).Take(6));
            // ⭐ a row's ImGui id is built from its STEP id (the recommender's order moves rows; a scenario names the step, never a position); a level header has none
            foreach (var row in System.Linq.Enumerable.Take(p.Rows, 8)) Assert.Equal(row.Header ? "" : "##ts_step_" + row.StepId, row.ItemId);
            var m1 = p.Rows[1]; var m3 = p.Rows[3]; var m4 = p.Rows[5]; var m6 = p.Rows[7];
            Assert.Equal("4.1 cm · 5 attempts", m1.Result); Assert.Equal("GO · 21 Nov", m3.Result); Assert.Equal("not tried", m4.Result);
            Assert.False(m6.Selectable); Assert.Equal("locked — proficiency in M-4 and M-5 first", m6.Result); Assert.Contains(m6.Result, p.Texts);
            Assert.True(m4.Recommended); Assert.False(m1.Recommended); Assert.False(p.Rows[6].Recommended);
            Assert.Contains("★ recommended: weakest skill first", p.Texts);
            Assert.Equal("M-4", screens.SelectedStep);   // the default: the recommended step
            screens.SelectStep("M-6"); Assert.Equal("M-4", screens.SelectedStep);   // a locked row cannot be selected
            screens.SelectStep("M-5"); Assert.Equal("M-5", screens.SelectedStep);
            Assert.True(m1.Rect.Min.Y < m3.Rect.Min.Y && m3.Rect.Min.Y < m4.Rect.Min.Y && m4.Rect.Min.Y < m6.Rect.Min.Y);
            Assert.True(p.OpenBriefingButton.Min.Y > m6.Rect.Max.Y);
            Assert.DoesNotContain(p.Texts, t => t.Contains(','));
            frame.Screenshot(ShotPath("training-t3-plan.png"));
            long d3 = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d3 = GC.GetAllocatedBytesForCurrentThread() - a; });
            Assert.Equal(0L, d3);

            // ── Open briefing ⇒ Choose(that step)
            Assert.Null(screens.OpenBriefing());
            Assert.Equal("M-5", st.Chosen);

            // ── Back to areas
            screens.BackToAreas(); Draw();
            Assert.Equal("T2", p.Screen);
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }

    private static IndicatorInfo Ind(string id, string name, string icon, string pass, bool hud) => new(id, name, icon, "", 1, 0, pass, hud);

    private static Briefing TheBriefing(string stepId = "M-4", string? gate = null) => new(Ref(stepId), new ScenarioRunStamp("r1", new ContentRef("tests/field-fire", 1, "")), "Field fire 50–300 m",
        "Single silhouettes pop up at 50 to 300 m for 5–10 s each, in a random order. Fire one aimed round at each. You lie prone.",
        new[] { Ind("hits", "Hits", "circle-dot", "14 of 20", false), Ind("react", "Reaction time", "stopwatch", "under 4.0 s", false), Ind("steady", "Steadiness", "hand", "", true) },
        "20 rounds · no time limit · safety on until the range is clear", gate);

    /// <summary>
    /// ⭐ T4 (the briefing) in a real frame: the kind line, title, What, one judged row per indicator with ITS icon and its pass text (or "shown on your HUD"), the rules; a rehearsal says it is a check; a gated step shows its amber
    /// reason and Start is DISABLED; Back / Start reach the port; 0 B steady.
    /// </summary>
    [SkippableFact]
    public void T4_Briefing_DrawsTheJudgedRows_AndTheGate()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Briefing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král", BriefingValue = TheBriefing(), OfferValue = TheOffer(), OfferAreaValue = "marksmanship" };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw();
        var p = screens.Probe;
        Assert.Equal("T4", p.Screen);
        Assert.Contains("Training · Level 2 · M-4", p.Texts); Assert.Contains("Field fire 50–300 m", p.Texts); Assert.Contains(st.BriefingValue!.What, p.Texts); Assert.Contains("How you are judged", p.Texts);
        Assert.Contains("Rules", p.Texts); Assert.Contains(st.BriefingValue.Rules, p.Texts);
        Assert.Equal(3, p.JudgedCount);
        Assert.Equal(new[] { "Hits", "Reaction time", "Steadiness" }, new[] { p.Judged[0].Name, p.Judged[1].Name, p.Judged[2].Name });
        Assert.Equal(new[] { "pass 14 of 20", "pass under 4.0 s", "shown on your HUD" }, new[] { p.Judged[0].Pass, p.Judged[1].Pass, p.Judged[2].Pass });
        Assert.Equal(IndicatorIcons.Glyph("stopwatch"), p.Judged[1].Glyph); Assert.Equal(IndicatorIcons.Rgb("hand"), p.Judged[2].IconRgb);
        Assert.NotEqual(p.Judged[0].IconRgb, p.Judged[1].IconRgb);
        Assert.DoesNotContain("this is a check — no HUD indicators", p.Texts);
        Assert.False(p.GateShown); Assert.False(p.StartDisabled);
        frame.Screenshot(ShotPath("training-t4-briefing.png"));
        long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d);
        screens.GoBack(); screens.StartRun(); Assert.Equal((1, 1), (st.Backs, st.Starts));

        // gated: the amber reason, Start disabled and not sent
        st.BriefingValue = TheBriefing(gate: "locked — finish M-3 first"); Draw();
        Assert.True(p.GateShown); Assert.True(p.StartDisabled); Assert.Contains("locked — finish M-3 first", p.Texts);
        Assert.Equal("locked — finish M-3 first", screens.StartRun()); Assert.Equal(1, st.Starts);

        // a rehearsal: the check line
        st.BriefingValue = TheBriefing("M-3"); Draw();
        Assert.Contains("this is a check — no HUD indicators", p.Texts);
    }

    private static AttemptPreview ThePreview(bool next = true) => new(
        new ProgressSnapshot(new[] { new AreaProgress("marksmanship", 1, new(), 0.55, Readiness.Nearly, null, 0) }),
        new ProgressSnapshot(new[] { new AreaProgress("marksmanship", 1, new(), 0.62, Readiness.Nearly, null, 0) }),
        2, new[] { Ref("M-5") }, next ? new[] { new OfferRecommendation(Ref("M-5"), "steadier holds") } : System.Array.Empty<OfferRecommendation>());

    /// <summary>
    /// ⭐ T6 (the debrief) in a real frame: GO / NO-GO / Aborted as the result, the proficiency change by the bar rule, the level gained and what it unlocked (none for an Aborted run, T-24), the save line,
    /// Repeat → <c>CloseAndChoose(same step)</c>, Next → <c>CloseAndChoose(first recommendation)</c> (disabled with none), Watch replay disabled, Saving ⇒ every button disabled. The debrief body is the existing trainee
    /// debrief (null here: it allocates — existing code), so the 0 B measure is of the page itself.
    /// 🔴 Red-proof (compile): an Aborted run still showing the proficiency change ⇒ the Aborted step fails.
    /// </summary>
    [SkippableFact]
    public void T6_Debrief_DrawsTheVerdict_TheChange_AndTheButtons()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Debriefing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král", BriefingValue = TheBriefing(), PreviewValue = ThePreview(),
            VerdictValue = new StationVerdictView(Outcome.Go, 0.71, false, null) };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw();
        var p = screens.Probe;
        Assert.Equal("T6", p.Screen); Assert.Equal("GO", p.ResultWord);
        Assert.Contains("score 0.71", p.Texts); Assert.Contains("Field fire 50–300 m", p.Texts);
        Assert.True(p.ProficiencyShown); Assert.Equal("Proficiency 0.55 → 0.62 · nearly ready for the next level", p.ProficiencyLine);
        Assert.Equal("Level gained: Level 2", p.LevelLine); Assert.Equal("Unlocked: M-5", p.UnlockedLine); Assert.Equal("M-5 — steadier holds", p.NextLine);
        Assert.Contains("no targets in this course", p.Texts);
        Assert.False(p.RepeatDisabled); Assert.False(p.NextDisabled); Assert.True(p.ReplayDisabled); Assert.False(p.DoneDisabled);
        frame.Screenshot(ShotPath("training-t6-debrief-go.png"));
        long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d);
        screens.Repeat(); Assert.Equal("M-4", st.ClosedAndChose);
        screens.Next(); Assert.Equal("M-5", st.ClosedAndChose);
        screens.Done(); Assert.Equal(1, st.Closes);

        // NO-GO: the same page in red
        st.VerdictValue = new StationVerdictView(Outcome.NoGo, 0.31, false, null); Draw();
        Assert.Equal("NO-GO", p.ResultWord); Assert.True(p.ProficiencyShown);
        frame.Screenshot(ShotPath("training-t6-debrief-nogo.png"));

        // Aborted: NO proficiency change (T-24), no level, no unlock; the next recommendation is still offered
        st.VerdictValue = new StationVerdictView(Outcome.Aborted, 0, false, null); Draw();
        Assert.Equal("Aborted", p.ResultWord); Assert.False(p.ProficiencyShown); Assert.Equal("", p.LevelLine); Assert.Equal("", p.UnlockedLine);
        Assert.DoesNotContain(p.Texts, t => t.StartsWith("Proficiency"));

        // no recommendation ⇒ Next disabled
        st.VerdictValue = new StationVerdictView(Outcome.Go, 0.71, true, "saved, will be sent"); st.PreviewValue = ThePreview(next: false); Draw();
        Assert.True(p.NextDisabled); Assert.False(p.RepeatDisabled); Assert.Equal("saved, will be sent", p.SaveLine);
        Assert.Equal("no recommendation", screens.Next());

        // Saving: "saving…" and every button disabled
        st.State = StationScreenState.Saving; st.PreviewValue = ThePreview(); Draw();
        Assert.Equal("saving…", p.SaveLine); Assert.True(p.RepeatDisabled); Assert.True(p.NextDisabled); Assert.True(p.DoneDisabled);
    }

    private static AttemptPoint[] Pts(params double[] scores)
    {
        var pts = new AttemptPoint[scores.Length];
        for (int i = 0; i < pts.Length; i++) pts[i] = new AttemptPoint(new DateTime(2025, 10, 6, 10, 0, 0, DateTimeKind.Utc).AddDays(i * 3), scores[i] * 10, scores[i], Outcome.Go);
        return pts;
    }

    private static ProgressHistory TheHistory()
    {
        var start = new DateTime(2025, 10, 6, 12, 0, 0, DateTimeKind.Utc);   // a Monday
        var a = new SeriesPoint[9]; var b = new SeriesPoint[9];
        double[] va = { 0.10, 0.20, 0.30, 0.30, 0.40, 0.50, 0.50, 0.60, 0.70 }, vb = { 0.20, 0.24, 0.40, 0.36, 0.48, 0.54, 0.60, 0.64, 0.66 };
        for (int i = 0; i < 9; i++) { a[i] = new SeriesPoint(start.AddDays(7 * i + 2), va[i]); b[i] = new SeriesPoint(start.AddDays(7 * i + 3), vb[i]); }
        return new ProgressHistory(new() { ["navigation.route"] = a, ["navigation.pace"] = b },
            new() { ["hits"] = Pts(0.3, 0.35, 0.4, 0.6, 0.7, 0.8), ["react"] = Pts(0.5, 0.52, 0.48, 0.55, 0.55), ["bias"] = Pts(0.4, 0.42, 0.4) },
            new[] { new LevelPoint(start.AddDays(7 * 6 + 2), 2) });
    }

    /// <summary>
    /// ⭐ T7 (my progress) in a real frame, under cs-CZ: opened from T2's link for the first area (ShowHistory asked), the weekly curve's point count (mean of the skills per week), the dashed READY line at 0.8, a medal at the week
    /// the level was proven, the first and last week labels, one row per indicator with its trend word (improving / steady / too few runs); an empty history says so; Back returns to T2; 0 B steady.
    /// 🔴 Red-proof (compile): the trend's ±5 % band removed (any rise is "improving") ⇒ the steady row fails.
    /// </summary>
    [SkippableFact]
    public void T7_Progress_DrawsTheCurve_TheMedal_AndTheTrends()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var culture = CultureInfo.CurrentCulture; CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
        try
        {
            var st = new FakeStation { State = StationScreenState.Choosing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král",
                AreasValue = new[] { new AreaOverview("marksmanship", "Marksmanship — rifle", "person-rifle", 1, "Basic", 0.62, Readiness.Nearly, null) } };
            using var screens = new TrainingStationScreens(() => st);
            using var frame = UiFrameHarness.Begin(1280, 760);
            void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
            Draw(); var p = screens.Probe;
            Assert.Equal("T2", p.Screen);
            screens.OpenProgress();
            Assert.Equal("marksmanship", st.ShownHistory); Assert.True(screens.ProgressOpen);
            Draw(); Assert.Equal("T7", p.Screen); Assert.Contains("Loading…", p.Texts);
            st.HistoryValue = TheHistory(); st.HistoryAreaValue = "marksmanship";
            Draw();
            Assert.Equal("T7", p.Screen); Assert.Contains("Marksmanship — rifle · progress", p.Texts);
            Assert.Equal(9, p.ChartPoints); Assert.True(p.ReadyLine); Assert.Equal(1, p.MedalCount); Assert.Equal(6, p.MedalWeeks[0]);
            Assert.Contains("Oct 6", p.Texts); Assert.Contains("Dec 1", p.Texts); Assert.Contains("ready for the next level", p.Texts);
            Assert.Equal(3, p.TrendCount);
            Assert.Equal(new[] { "bias", "hits", "react" }, new[] { p.Trends[0].Id, p.Trends[1].Id, p.Trends[2].Id });
            Assert.Equal(new[] { "too few runs", "improving", "steady" }, new[] { p.Trends[0].Trend, p.Trends[1].Trend, p.Trends[2].Trend });
            Assert.Equal("8", p.Trends[1].Latest); Assert.Equal(6, p.Trends[1].SparkPoints);
            Assert.DoesNotContain(p.Texts, t => t.Contains(','));
            frame.Screenshot(ShotPath("training-t7-progress.png"));
            long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
            Assert.Equal(0L, d);

            st.HistoryValue = new ProgressHistory(new(), new(), Array.Empty<LevelPoint>()); Draw();
            Assert.True(p.EmptyShown); Assert.Contains("No runs yet in this area.", p.Texts);

            screens.CloseProgress(); Draw(); Assert.Equal("T2", p.Screen);
            // from T3 the link opens the CURRENT area's page and Back returns to T3
            screens.TrainArea("marksmanship"); st.OfferValue = TheOffer(); st.OfferAreaValue = "marksmanship"; Draw(); Assert.Equal("T3", p.Screen);
            screens.OpenProgress(); Draw(); Assert.Equal("T7", p.Screen); screens.CloseProgress(); Draw(); Assert.Equal("T3", p.Screen);
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }

    /// <summary>
    /// ⭐ §5c U-4 — Watch replay on T6 in a real frame: enabled when the station says it can and the click asks for the run's START; disabled with the station's reason as the tooltip; while the cluster reviews, the T6 page is
    /// NOT drawn — only the small "Reviewing the run" bar with Back to the debrief — and the page returns as it was; 0 B steady.
    /// 🔴 Red-proof (compile): the page still drawn while in review ⇒ the bar-only row goes red.
    /// </summary>
    [SkippableFact]
    public void U4_WatchReplay_IsEnabledWhenItCan_AndTheReviewDrawsOnlyItsBar()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Debriefing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král", BriefingValue = TheBriefing(), PreviewValue = ThePreview(),
            VerdictValue = new StationVerdictView(Outcome.Go, 0.71, false, null), CanReplayValue = true, RunStartValue = 12.5 };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw(); var p = screens.Probe;
        Assert.Equal("T6", p.Screen); Assert.False(p.ReplayDisabled); Assert.Equal("", p.ReplayTip);
        Assert.Null(screens.WatchReplay()); Assert.Equal(12.5, st.WatchedAt);              // the click asks for the run's START
        long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d);

        st.CanReplayValue = false; st.ReplayReason = "this run was not recorded"; Draw();
        Assert.True(p.ReplayDisabled); Assert.Equal("this run was not recorded", p.ReplayTip);

        st.InReviewValue = true; Draw();
        Assert.Equal("T6-review", p.Screen); Assert.Contains("Reviewing the run", p.Texts); Assert.Contains("Back to the debrief", p.Texts);
        Assert.DoesNotContain("GO", p.Texts); Assert.DoesNotContain("Repeat", p.Texts);   // the T6 page is not drawn
        Assert.True(p.BackToDebriefButton.Max.X > p.BackToDebriefButton.Min.X);
        frame.Screenshot(ShotPath("training-t6-review-bar.png"));
        long d2 = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d2 = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d2);
        screens.BackToDebrief(); Assert.Equal(1, st.BackedCount);
        st.InReviewValue = false; Draw();
        Assert.Equal("T6", p.Screen); Assert.Equal("GO", p.ResultWord);                        // the page returns as it was
    }
}
