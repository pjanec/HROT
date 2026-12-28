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
        public string? DevHintValue; public string? DevAccountsHint => DevHintValue;   // ⭐ CE-3566
        public RackItem[]? Rack => RackValue; public RackItem? Weapon => WeaponValue; public string? StationId => StationIdValue;
        public string? LogIn(string militaryId, string pin, string[] replicas) { LastReplicas = replicas; return LogIn(militaryId, pin); }
        public int CloseStations; public string? CloseAnswer; public string? CloseStation() { CloseStations++; return CloseAnswer; }
        public string? LogOut() => null; public string? Choose(string stepId) { Chosen = stepId; return null; } public string? Back() { Backs++; return null; } public string? Start() { Starts++; return null; } public bool CanGiveUpValue; public bool CanGiveUp => CanGiveUpValue; public int GiveUps; public string? GiveUp() { GiveUps++; return null; } public string? CloseDebrief() { Closes++; return null; }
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

    /// <summary>
    /// The station pages follow the UI scale: the log-in page drawn at a larger default font grows its column (fields, button) by the same factor — it no longer stays at the mockup's pixel size while the rest of the UI grows.
    /// 🔴 Mutation: <c>P(px) =&gt; px</c> ⇒ the widths stay put and this reds.
    /// </summary>
    [SkippableFact]
    public void T1_LogIn_FollowsTheUiScale()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation();
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        var io = ImGui.GetIO(); float saved = io.FontGlobalScale;
        try
        {
            io.FontGlobalScale = 1f;
            for (int i = 0; i < 4; i++) frame.Step(screens.Render);
            float w1 = screens.Probe.IdField.Max.X - screens.Probe.IdField.Min.X, b1 = screens.Probe.LogInButton.Max.X - screens.Probe.LogInButton.Min.X, f1 = 0f;
            frame.Step(() => { f1 = ImGui.GetFontSize(); screens.Render(); });
            io.FontGlobalScale = 1.5f;
            for (int i = 0; i < 4; i++) frame.Step(screens.Render);
            float w2 = screens.Probe.IdField.Max.X - screens.Probe.IdField.Min.X, b2 = screens.Probe.LogInButton.Max.X - screens.Probe.LogInButton.Min.X, f2 = 0f;
            frame.Step(() => { f2 = ImGui.GetFontSize(); screens.Render(); });
            float k = f2 / f1;
            Assert.InRange(k, 1.4f, 1.6f);   // the font really grew (the premise)
            Assert.InRange(MathF.Abs(w2 - w1 * k), 0f, 2f);
            Assert.InRange(MathF.Abs(b2 - b1 * k), 0f, 2f);
        }
        finally { io.FontGlobalScale = saved; }
    }

    /// <summary>
    /// ⭐ CE-3566 (training §49 DM-1, mockup T1c <c>training-dev-accounts.svg</c>) — T1 names the DEV accounts and their PIN at the bottom centre, on "Close the station"'s line (the form does not move),
    /// with the info icon; nothing when the port has no hint (a site's real roster). 🔴 Mutation: the draw not reading the port ⇒ the hint row reds.
    /// </summary>
    [SkippableFact]
    public void T1_DevAccountsHint_SitsBottomCentre_AndOnlyWithDevAccounts()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation();
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        Draw();
        var p = screens.Probe;
        Assert.Equal("", p.DevHint);                                           // no dev roster: nothing
        var idBefore = p.IdField;

        st.DevHintValue = "Development accounts: DEMO-001 · DEMO-002 · DEV-001 · DEV-002 — PIN 000000";
        Draw();
        Assert.Equal(st.DevHintValue, p.DevHint);
        Assert.Contains(st.DevHintValue, p.Texts);
        float cx = (p.DevHintRect.Min.X + p.DevHintRect.Max.X) * 0.5f;
        Assert.InRange(cx, 640f - 12f, 640f + 12f);                             // centred
        float hintMid = (p.DevHintRect.Min.Y + p.DevHintRect.Max.Y) * 0.5f, closeMid = (p.CloseStationButton.Min.Y + p.CloseStationButton.Max.Y) * 0.5f;
        Assert.InRange(hintMid, closeMid - 2f, closeMid + 2f);                  // on Close the station's line
        Assert.Equal(idBefore, p.IdField);                                      // the form did not move
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "t1-dev-accounts.png"));   // the fidelity look (no PNG in git)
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

    /// <summary>
    /// ⭐ CE-6683 — real plan titles and lock reasons are long: on T3 the title stays left of the result column and the result inside its row (they drew over each other).
    /// 🔴 Mutation: <c>Fit</c> returning the text unchanged ⇒ both asserts red.
    /// </summary>
    [SkippableFact]
    public void CE6683_T3_LongTitleAndReason_DoNotOverlap()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        const string title = "navigation N-2 (rehearsal, level 1) on test-town: the same three checkpoints in order", why = "Needs one of the Same Three checkpoints steps at 0.80 (now 0.45). Needs Pace too.";
        var st = new FakeStation { State = StationScreenState.Choosing, Mode = TrainingStationMode.Self, Trainee = "Pvt. Adam Král" };
        st.OfferValue = new Offer(new[] { new OfferStep(Ref("N-2"), title, "rehearsal", 1, StepOpen.Locked, why, null, 0) }, System.Array.Empty<OfferRecommendation>(), false);
        st.OfferAreaValue = "marksmanship";
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        screens.TrainArea("marksmanship");
        for (int i = 0; i < 4; i++) frame.Step(screens.Render);
        var row = screens.Probe.Rows[1];
        Assert.Equal("N-2", row.StepId);
        Assert.True(row.TitleRight <= row.ResultLeft, $"title ends {row.TitleRight}, result starts {row.ResultLeft}");
        Assert.True(row.ResultRight <= row.RowRight, $"result ends {row.ResultRight}, row ends {row.RowRight}");
        Assert.Equal(title, row.Title);   // the probe keeps the whole text (the tooltip shows it)
        frame.Screenshot(ShotPath("training-t3-long.png"));
        long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d);
    }

    /// <summary>
    /// ⭐ CE-6684 — a window that appears after the station page (the editor's Start surface, back after a refused load) took the focus and covered the page: the trainee saw the Start screen and never the refusal.
    /// 🔴 Mutation: <c>BeginPage</c> without the <c>SetWindowFocus</c> ⇒ the page is not focused.
    /// </summary>
    [SkippableFact]
    public void CE6684_AWindowAppearingLater_DoesNotCoverTheStationPage()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Choosing, Mode = TrainingStationMode.Self };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        for (int i = 0; i < 3; i++) frame.Step(screens.Render);
        void Both()
        {
            screens.Render();
            var vp = ImGui.GetMainViewport();
            ImGui.SetNextWindowPos(vp.Pos); ImGui.SetNextWindowSize(vp.Size);
            ImGui.Begin("Start##rail_start", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoSavedSettings);   // appears now: ImGui focuses it
            ImGui.End();
        }
        for (int i = 0; i < 4; i++) frame.Step(Both);
        Assert.True(screens.Probe.Focused);
    }

    /// <summary>
    /// ⭐ CE-6685 (mockup T5) — while his self-training run can be ended by hand, a <b>Give up</b> button stands at the top right; one click only asks, a second ("Yes, give up") reaches the port once.
    /// Nothing is drawn when the port says no. 🔴 Mutation: the first click calling <c>GiveUp</c> ⇒ the count after one click reds.
    /// </summary>
    [SkippableFact]
    public void CE6685_Running_GiveUpAsksThenReachesThePortOnce()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var st = new FakeStation { State = StationScreenState.Running, Mode = TrainingStationMode.Self };
        using var screens = new TrainingStationScreens(() => st);
        using var frame = UiFrameHarness.Begin(1280, 760);
        void Draw(int n = 4) { for (int i = 0; i < n; i++) frame.Step(screens.Render); }
        void Click((Vector2 Min, Vector2 Max) r)
        {
            float mx = (r.Min.X + r.Max.X) / 2f, my = (r.Min.Y + r.Max.Y) / 2f;
            void Pos() { ImGui.GetIO().AddMousePosEvent(mx, my); Raylib_cs.Raylib.SetMousePosition((int)mx, (int)my); }
            frame.Step(() => { Pos(); screens.Render(); });
            frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, true); screens.Render(); });
            frame.Step(() => { Pos(); ImGui.GetIO().AddMouseButtonEvent(0, false); screens.Render(); });
            Draw(8);
        }
        Draw();
        Assert.Empty(screens.Probe.Texts);   // the port says no: nothing
        st.CanGiveUpValue = true; Draw();
        var p = screens.Probe;
        Assert.Contains("Give up", p.Texts);
        Assert.True(p.GiveUpButton.Max.X > 1200f && p.GiveUpButton.Min.Y < 60f, "top right");
        frame.Screenshot(ShotPath("training-t5-giveup.png"));
        Click(p.GiveUpButton);
        Assert.Equal(0, st.GiveUps);
        Assert.Contains("Yes, give up", p.Texts); Assert.Contains("Keep going", p.Texts);
        frame.Screenshot(ShotPath("training-t5-giveup-confirm.png"));
        Click(p.GiveUpButton);
        Assert.Equal(1, st.GiveUps);
        Draw(3);
        long d = -1; frame.Step(() => { long a = GC.GetAllocatedBytesForCurrentThread(); screens.Render(); d = GC.GetAllocatedBytesForCurrentThread() - a; });
        Assert.Equal(0L, d);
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
