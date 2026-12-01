using System;
using System.IO;
using System.Numerics;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Panels;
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
        public StationScreenState State = StationScreenState.Idle; public TrainingStationMode Mode = TrainingStationMode.None; public string Refusal = ""; public string? Answer;
        public string? LastId, LastPin; public int LogIns;
        private TrainingFlowView? _view;
        public TrainingFlowView? Snapshot { get { if (_view is null || _view.State != State || _view.Mode != Mode || !ReferenceEquals(_view.LastRefusal, Refusal)) _view = new TrainingFlowView(State, Mode, null, Refusal, null); return _view; } }
        public AreaOverview[]? Areas => null; public Offer? Offer => null; public Briefing? Briefing => null; public ProgressSnapshot? Progress => null;
        public string? LogIn(string militaryId, string pin) { LastId = militaryId; LastPin = pin; LogIns++; return Answer; }
        public string? LogOut() => null; public string? Choose(string stepId) => null; public string? Back() => null; public string? Start() => null; public string? GiveUp() => null; public string? CloseDebrief() => null;
    }

    private static string ShotPath(string name)
    {
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-rail-shots");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, name);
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
}
