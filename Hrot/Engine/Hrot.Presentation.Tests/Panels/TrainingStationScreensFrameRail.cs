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
        public StationScreenState State = StationScreenState.Idle; public TrainingStationMode Mode = TrainingStationMode.None; public string Refusal = ""; public string? Answer, Trainee, ShownArea, Chosen, OfferAreaValue;
        public AreaOverview[]? AreasValue; public Offer? OfferValue;
        public string? LastId, LastPin; public int LogIns;
        private TrainingFlowView? _view;
        public TrainingFlowView? Snapshot { get { if (_view is null || _view.State != State || _view.Mode != Mode || !ReferenceEquals(_view.LastRefusal, Refusal)) _view = new TrainingFlowView(State, Mode, Trainee, Refusal, null); return _view; } }
        public AreaOverview[]? Areas => AreasValue; public Offer? Offer => OfferValue; public string? OfferArea => OfferAreaValue; public void ShowArea(string area) => ShownArea = area; public Briefing? Briefing => null; public ProgressSnapshot? Progress => null;
        public string? LogIn(string militaryId, string pin) { LastId = militaryId; LastPin = pin; LogIns++; return Answer; }
        public string? LogOut() => null; public string? Choose(string stepId) { Chosen = stepId; return null; } public string? Back() => null; public string? Start() => null; public string? GiveUp() => null; public string? CloseDebrief() => null;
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
}
