using Hrot.UI.Common.Rules;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Presentation.WindowManager;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>What the station page drew on the last frame — the texts and the rects the rails measure (⭐ R-4138: layout is MEASURED). Reused every frame.</summary>
public sealed class TrainingStationProbe
{
    public readonly List<string> Texts = new(24);
    public StationScreenState? Page;
    public bool Focused;   // CE-6684
    public (Vector2 Min, Vector2 Max) IdField, PinField, LogInButton, ErrorBox;
    /// <summary>⭐ CE-4814 ST-6 — T1's "Close the station" button (bottom-left); drawn whenever T1 draws.</summary>
    public (Vector2 Min, Vector2 Max) CloseStationButton;
    /// <summary>⭐ CE-3566 (training §49 DM-1) — T1's dev-account hint as drawn (bottom centre); empty when the host's roster has no dev trainee.</summary>
    public string DevHint = ""; public (Vector2 Min, Vector2 Max) DevHintRect;
    /// <summary>⭐ RP-1 — the T1 rack rows as drawn (id, tick box rectangle, kind icon + colour, name, ticked), reused each frame; <see cref="RackCount"/> of them.</summary>
    public readonly List<RackRowProbe> Rack = new(16); public int RackCount; public string RackHeader = "";
    /// <summary>⭐ RP-4 — T4's weapon line: its text, whether it is the amber "none" warning, the icon (a picked replica) and where the line sits.</summary>
    public string WeaponLine = "", WeaponNote = "", WeaponGlyph = ""; public bool WeaponNone; public uint WeaponIconRgb; public (Vector2 Min, Vector2 Max) WeaponRect;
    public bool ErrorShown;
    /// <summary>Which page drew: "T1" (log in), "T2" (skill areas), "T3" (one area's plan); null = none.</summary>
    public string? Screen;
    public readonly List<AreaCardProbe> Cards = new(8); public int CardCount;
    public readonly List<StepRowProbe> Rows = new(48); public int RowCount;
    // T7
    public readonly List<TrendRowProbe> Trends = new(8); public int TrendCount, ChartPoints, MedalCount; public readonly List<int> MedalWeeks = new(4); public bool ReadyLine, EmptyShown; public float ReadyY;
    public (Vector2 Min, Vector2 Max) OpenBriefingButton, BackButton, ProgressLink, ListRect, GiveUpButton;
    // T4
    public readonly List<JudgedRowProbe> Judged = new(8); public int JudgedCount; public bool StartDisabled, GateShown; public (Vector2 Min, Vector2 Max) StartButton;
    // T6
    public string ResultWord = "", ProficiencyLine = "", LevelLine = "", UnlockedLine = "", NextLine = "", SaveLine = ""; public bool ProficiencyShown;
    public (Vector2 Min, Vector2 Max) RepeatButton, ReplayButton, NextButton, DoneButton; public string ReplayTip = ""; public (Vector2 Min, Vector2 Max) BackToDebriefButton; public bool RepeatDisabled, ReplayDisabled, NextDisabled, DoneDisabled;
}

/// <summary>One rack row of T1 as drawn: its tick box, kind icon (glyph + colour), name and id.</summary>
public sealed class RackRowProbe { public string Id = "", Name = "", Glyph = ""; public uint IconRgb; public bool Ticked; public (Vector2 Min, Vector2 Max) Box; public float IconX, NameX, IdRight, Height; }

/// <summary>One skill-area card of T2 as drawn.</summary>
public sealed class AreaCardProbe { public string Area = "", Name = "", Level = "", Next = "", Readiness = ""; public float Fill; public uint BarRgb; public (Vector2 Min, Vector2 Max) Train; }

/// <summary>One judged-indicator row of T4: its icon (glyph + colour), name and pass text.</summary>
public sealed class JudgedRowProbe { public string Glyph = "", Name = "", Pass = ""; public uint IconRgb; }

/// <summary>One row of T3 as drawn (a level header has an empty <see cref="StepId"/>).</summary>
public sealed class StepRowProbe { public string ItemId = "", StepId = "", Kind = "", Title = "", Result = ""; public bool Header, Recommended, Selectable, Selected; public (Vector2 Min, Vector2 Max) Rect; public float TitleRight, ResultLeft, ResultRight, RowRight; }

/// <summary>
/// ⭐ 📄 docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19 / §19a — the trainee station's pages: a full-viewport page chosen by the flow's state, drawn through <see cref="ITrainingStation"/>.
/// A status-bar section registered ONCE per process (the deploy screen's recipe). ⛔ No training logic here: every value is the station's snapshot / a read of the service; a click is a verb.
/// This build: <b>T1 · log in</b> only (mockup: <c>docs/designs/training/mockups/training-self-training.svg</c>); other states draw nothing yet.
/// Hot path: allocation-free in the steady state (cached strings, native text buffers, the probe's lists reused).
/// </summary>
public sealed partial class TrainingStationScreens : IDisposable
{
    public const string SectionId = "training_station";

    // the mockup's words (scripts/gen-training-mockups.py, T1)
    public const string StationTitle = "HROT · Trainee station", Heading = "Self-training", SubHeading = "Log in with your military id and PIN", IdLabel = "Military id", PinLabel = "PIN", LogInLabel = "Log in";
    // FontAwesome glyphs (the UI font merges the whole PUA): person-rifle, id-card, key, arrow-right, triangle-exclamation
    private const string GRifle = "", GIdCard = "", GKey = "", GArrow = "", GWarn = "";
    private const string LogInButtonId = "  Log in##ts_login";
    /// <summary>⭐ CE-4814 ST-6 (§19a.5, mockup T1b) — the way back to the editor's Start surface; the ImGui id the scenario rows click.</summary>
    public const string CloseStationLabel = "Close the station", CloseStationButtonId = "##ts_close_station";
    private static readonly Vector4 BtnGrey = new(0.137f, 0.255f, 0.373f, 1f), BtnGreyHot = new(0.19f, 0.32f, 0.45f, 1f), BtnGreyDown = new(0.10f, 0.20f, 0.30f, 1f), GlyphGrey = new(0.627f, 0.627f, 0.667f, 1f);
    private const float CloseW = 170f, CloseH = 28f, CloseLeft = 14f, CloseBottom = 18f;   // the mockup: 14 px from the left, 18 px from the bottom
    private const int BufLen = 64;

    // colours of meaning (mockup_kit C.*): the page, the title bar, the primary button, the error row; blue = who/what, amber = the secret, red = the warning
    private static readonly Vector4 PageBg = new(0.059f, 0.059f, 0.059f, 1f), TitleBg = new(0.161f, 0.290f, 0.478f, 1f), Txt = new(1f, 1f, 1f, 1f), Sub = new(0.784f, 0.784f, 0.816f, 1f),
        Blue = new(0.353f, 0.663f, 1f, 1f), Amber = new(0.949f, 0.753f, 0.200f, 1f), Err = new(0.902f, 0.333f, 0.333f, 1f), ErrRow = new(0.227f, 0.102f, 0.102f, 1f),
        BtnPrimary = new(0.200f, 0.412f, 0.678f, 1f), BtnPrimaryHot = new(0.26f, 0.48f, 0.76f, 1f), BtnPrimaryDown = new(0.16f, 0.34f, 0.60f, 1f);

    private const float ColW = 280f, TitleH = 26f;

    private readonly Func<ITrainingStation?> _station;
    private readonly Func<Hrot.Presentation.Windows.TraineeDebriefWindow?>? _debriefBody;   // SS-5: the existing trainee debrief, wrapped
    private readonly IntPtr _idBuf = Marshal.AllocHGlobal(BufLen), _pinBuf = Marshal.AllocHGlobal(BufLen);
    private bool _tried;            // a log-in was tried on this page: only then does the error box show
    private string? _verbRefusal;   // the station's own answer to the last try (null = it accepted)
    private bool _focusId = true;
    private string? _area;          // T3: the area whose plan is open (null = T2, the areas)
    // ⭐ trainee §19a.3 RP-1 — the rack list of T1: the rack it was built for, one tick and one item id per row, the header text; built when the rack changes, never per frame
    private RackItem[]? _rackSrc; private bool[] _rackTick = Array.Empty<bool>(); private string[] _rackItemId = Array.Empty<string>(); private string _rackHeader = "";
    private const string RackHint = "tick what is in your hands", RackNone = "None ticked ⇒ you hold no device; the briefing (T4) warns.";
    private const float RackRowH = 28f, RackW = 380f;   // the rack column is wider than the fields: a long replica name and its id share a row

    /// <summary>The page's scale this frame: the live default font over the 100% UI size, so every pixel constant of the mockup grows with the user's UI scale (DPI × setting) exactly as the text ImGui draws does. 1 at 100%.</summary>
    private float _s = 1f;
    private float P(float px) => px * _s;

    private static float ReadScale()
    {
        float f = ImGui.GetFontSize();
        return f <= 0f ? 1f : Math.Clamp(f / Fdp.Presentation.Fonts.EditorFontService.BaseUiPx, 0.5f, 3f);
    }

    public TrainingStationScreens(Func<ITrainingStation?> station, Func<Hrot.Presentation.Windows.TraineeDebriefWindow?>? debriefBody = null)
    {
        _station = station ?? throw new ArgumentNullException(nameof(station)); _debriefBody = debriefBody;
        Clear(_idBuf); Clear(_pinBuf);
    }

    /// <summary>Registers it on <paramref name="bar"/> (drawn every frame — which is what drives it).</summary>
    public static TrainingStationScreens Register(StatusBarManager bar, Func<ITrainingStation?> station, Func<Hrot.Presentation.Windows.TraineeDebriefWindow?>? debriefBody = null)
    {
        var screens = new TrainingStationScreens(station, debriefBody);
        bar.RegisterSection(SectionId, 3, screens.Render);
        return screens;
    }

    /// <summary>What the last <see cref="Render"/> drew (rails read it).</summary>
    public TrainingStationProbe Probe { get; } = new();

    /// <summary>Whether the log-in page draws this frame — the rule: a station whose flow is Idle and not instructor-led.</summary>
    public bool Visible => _station()?.Snapshot is { State: StationScreenState.Idle, Mode: not TrainingStationMode.InstructorLed } or { State: StationScreenState.Choosing or StationScreenState.Briefing or StationScreenState.Debriefing or StationScreenState.Saving };

    /// <summary>The text the error box shows now (the station's answer to the try, else the flow's refusal); empty before a failed try.</summary>
    public string ErrorText(TrainingFlowView view) => !_tried ? "" : _verbRefusal ?? view.LastRefusal;

    /// <summary>Types into the fields as a person would (rails; ImGui input is not simulated).</summary>
    public void SetFields(string militaryId, string pin) { Write(_idBuf, militaryId); Write(_pinBuf, pin); }

    /// <summary>Submits what the fields hold: the one path the button and Enter share. Null when the station accepted, else why not.</summary>
    public string? Submit()
    {
        if (_station() is not { } st) return "no station";
        string id = Marshal.PtrToStringUTF8(_idBuf) ?? "", pin = Marshal.PtrToStringUTF8(_pinBuf) ?? "";
        _tried = true;
        _verbRefusal = id.Trim().Length == 0 ? "Enter your military id." : st.LogIn(id.Trim(), pin, TickedRack());
        Clear(_pinBuf);   // the PIN is never kept on screen after a try
        return _verbRefusal;
    }

    /// <summary>The rack ids ticked now, in rack order (a user action: allocating is fine).</summary>
    public string[] TickedRack()
    {
        if (_rackSrc is null) return Array.Empty<string>();
        var list = new List<string>();
        for (int i = 0; i < _rackSrc.Length && i < _rackTick.Length; i++) if (_rackTick[i]) list.Add(_rackSrc[i].Id);
        return list.ToArray();
    }

    /// <summary>Ticks (or unticks) a rack replica as a click on its box would (rails).</summary>
    public void TickRack(string id, bool on) { if (_rackSrc is null) return; for (int i = 0; i < _rackSrc.Length; i++) if (_rackSrc[i].Id == id) _rackTick[i] = on; }

    private void SyncRack(ITrainingStation? st)
    {
        var rack = st?.Rack;
        if (ReferenceEquals(rack, _rackSrc)) return;
        _rackSrc = rack; int n = rack?.Length ?? 0;
        _rackTick = new bool[n]; _rackItemId = new string[n];
        for (int i = 0; i < n; i++) _rackItemId[i] = "##ts_rack_" + rack![i].Id;
        _rackHeader = "What you hold — " + (st?.StationId ?? "this station") + "'s rack";
        while (Probe.Rack.Count < n) Probe.Rack.Add(new RackRowProbe());
    }

    private static uint Rgb32(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);

    /// <summary>Called each frame inside an active ImGui frame.</summary>
    public void Render()
    {
        _s = ReadScale();
        Probe.Texts.Clear(); Probe.Page = null; Probe.Screen = null; Probe.ErrorShown = false; Probe.CardCount = 0; Probe.RowCount = 0; Probe.JudgedCount = 0;
        var st = _station();
        var view = st?.Snapshot;
        if (view is null) { _tried = false; _verbRefusal = null; _focusId = true; return; }   // ⭐ ST-6 — the station is closed: its next opening starts clean
        SyncRack(st);
        if (view.State != StationScreenState.Idle) { _tried = false; _verbRefusal = null; _focusId = true; if (_rackTick.Length > 0) Array.Clear(_rackTick); }   // ⭐ RP-2 — the ticks are the SESSION's: a fresh log-in starts with none
        else { _area = null; _progress = false; }   // logged out: the next trainee starts at the areas
        if (view.State == StationScreenState.Idle && view.Mode != TrainingStationMode.InstructorLed) DrawLogIn(view);
        else if (view.State == StationScreenState.Choosing) { if (_progress) DrawProgress(st!, view); else DrawChoosing(st!, view); }
        else if (view.State == StationScreenState.Briefing) DrawBriefing(st!, view);
        else if (view.State is StationScreenState.Debriefing or StationScreenState.Saving) { if (st!.InReview) DrawReviewBar(st); else DrawDebrief(st, view); }
        else if (view.Mode == TrainingStationMode.Self && st!.CanGiveUp) DrawRunBar(st);
        if (view.State is not (StationScreenState.Running or StationScreenState.OnSite)) _confirmGiveUp = false;
    }

    private void DrawLogIn(TrainingFlowView view)
    {
        var vp = ImGui.GetMainViewport();
        bool open = BeginPage();
        if (!open) return;
        Probe.Page = StationScreenState.Idle; Probe.Screen = "T1";
        var dl = ImGui.GetWindowDrawList();
        float cx = vp.Pos.X + vp.Size.X / 2f;

        // the station title bar
        dl.AddRectFilled(vp.Pos, new Vector2(vp.Pos.X + vp.Size.X, vp.Pos.Y + P(TitleH)), ImGui.ColorConvertFloat4ToU32(TitleBg));
        dl.AddText(new Vector2(vp.Pos.X + P(8f), vp.Pos.Y + P(6f)), U32(Txt), GRifle);
        dl.AddText(new Vector2(vp.Pos.X + P(28f), vp.Pos.Y + P(5f)), U32(Txt), StationTitle); Say(StationTitle);

        // the page, centred: 300 px of content (icon … button) + the error box when there is one
        int rackN = _rackSrc?.Length ?? 0;
        float rackH = rackN > 0 ? P(46f) + rackN * P(RackRowH) : 0f;   // ⭐ RP-1 — the rack list under the PIN (the header, then a row each)
        float top = vp.Pos.Y + P(TitleH) + MathF.Max(P(24f), (vp.Size.Y - P(TitleH) - P(330f) - rackH) / 2f);
        var font = ImGui.GetFont();
        DrawCentred(dl, font, P(44f), cx, top, Blue, GRifle);
        DrawCentred(dl, font, P(20f), cx, top + P(66f), Txt, Heading); Say(Heading);
        DrawCentred(dl, font, P(12f), cx, top + P(96f), Sub, SubHeading); Say(SubHeading);

        float fx = cx - P(ColW) / 2f;
        dl.AddText(new Vector2(fx, top + P(126f)), U32(Blue), GIdCard);
        dl.AddText(new Vector2(fx + P(20f), top + P(126f)), U32(Txt), IdLabel); Say(IdLabel);
        ImGui.SetCursorScreenPos(new Vector2(fx, top + P(146f)));
        ImGui.SetNextItemWidth(P(ColW));
        if (_focusId) { ImGui.SetKeyboardFocusHere(); _focusId = false; }
        bool enterId = ImGui.InputText("##ts_id", _idBuf, BufLen, ImGuiInputTextFlags.EnterReturnsTrue);
        Probe.IdField = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());

        dl.AddText(new Vector2(fx, top + P(180f)), U32(Amber), GKey);
        dl.AddText(new Vector2(fx + P(20f), top + P(180f)), U32(Txt), PinLabel); Say(PinLabel);
        ImGui.SetCursorScreenPos(new Vector2(fx, top + P(200f)));
        ImGui.SetNextItemWidth(P(ColW));
        bool enterPin = ImGui.InputText("##ts_pin", _pinBuf, BufLen, ImGuiInputTextFlags.Password | ImGuiInputTextFlags.EnterReturnsTrue);   // masked: the PIN is never drawn
        Probe.PinField = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());

        // ⭐ RP-1 — "What you hold — <station>'s rack": a tick, the kind icon in its colour, the name, the id right-aligned; nothing ticked by default
        float by = top + P(238f);
        Probe.RackCount = rackN;
        if (rackN > 0)
        {
            float rx = cx - P(RackW) / 2f;
            dl.AddText(new Vector2(rx, top + P(244f)), U32(Txt), _rackHeader); Say(_rackHeader); Probe.RackHeader = _rackHeader;
            float hw = ImGui.CalcTextSize(RackHint).X; dl.AddText(new Vector2(rx + P(RackW) - hw, top + P(262f)), U32(Sub), RackHint);
            float ry = top + P(282f);
            for (int i = 0; i < rackN; i++)
            {
                var item = _rackSrc![i]; var rp = Probe.Rack[i];
                ImGui.SetCursorScreenPos(new Vector2(rx, ry));
                ImGui.Checkbox(_rackItemId[i], ref _rackTick[i]);
                rp.Box = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); rp.Id = item.Id; rp.Name = item.Name; rp.Ticked = _rackTick[i];
                rp.Glyph = IndicatorIcons.Glyph(item.Kind); rp.IconRgb = IndicatorIcons.Rgb(item.Kind);
                float cy = (rp.Box.Min.Y + rp.Box.Max.Y) * 0.5f, th = ImGui.GetFontSize();
                rp.IconX = rx + P(28f); rp.NameX = rx + P(52f); rp.Height = P(RackRowH);
                dl.AddText(new Vector2(rp.IconX, cy - th * 0.5f), U32(new Vector4(((rp.IconRgb >> 16) & 0xFF) / 255f, ((rp.IconRgb >> 8) & 0xFF) / 255f, (rp.IconRgb & 0xFF) / 255f, 1f)), rp.Glyph);
                dl.AddText(new Vector2(rp.NameX, cy - th * 0.5f), U32(Txt), item.Name); Say(item.Name);
                float iw = ImGui.CalcTextSize(item.Id).X; rp.IdRight = rx + P(RackW);
                dl.AddText(new Vector2(rx + P(RackW) - iw, cy - th * 0.5f), U32(Sub), item.Id); Say(item.Id);
                ry += P(RackRowH);
            }
            by = ry + P(8f);
        }
        ImGui.SetCursorScreenPos(new Vector2(fx, by));
        ImGui.PushStyleColor(ImGuiCol.Button, BtnPrimary); ImGui.PushStyleColor(ImGuiCol.ButtonHovered, BtnPrimaryHot); ImGui.PushStyleColor(ImGuiCol.ButtonActive, BtnPrimaryDown);
        bool click = ImGui.Button(LogInButtonId, new Vector2(P(ColW), P(30f)));
        ImGui.PopStyleColor(3);
        Probe.LogInButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say(LogInLabel);
        if (click || enterId || enterPin) { Submit(); _focusId = false; }
        if (rackN > 0) { dl.AddText(new Vector2(fx, by + P(38f)), U32(Sub), RackNone); Say(RackNone); }
        DrawCloseStation(dl, vp);
        DrawDevHint(dl, vp);

        // the error box — ONLY after a failed try: the flow's refusal text (tries left / locked until)
        string err = ErrorText(view);
        if (err.Length > 0)
        {
            float tw = P(ColW) - P(36f), th = ImGui.CalcTextSize(err, false, tw).Y;
            float ey = by + P(42f) + (rackN > 0 ? P(18f) : 0f);
            var min = new Vector2(fx, ey); var max = new Vector2(fx + P(ColW), ey + MathF.Max(P(40f), th + P(20f)));
            dl.AddRectFilled(min, max, U32(ErrRow), P(3f));
            dl.AddText(new Vector2(min.X + P(8f), min.Y + P(8f)), U32(Err), GWarn);
            ImGui.SetCursorScreenPos(new Vector2(min.X + P(28f), min.Y + P(8f)));
            ImGui.PushTextWrapPos(min.X + P(28f) + tw);
            ImGui.TextUnformatted(err);
            ImGui.PopTextWrapPos();
            Probe.ErrorBox = (min, max); Probe.ErrorShown = true; Say(err);
        }
        EndPage();
    }

    /// <summary>⭐ CE-4814 ST-6 — "Close the station", bottom-left of T1: grey sign-out icon + label; a click asks the station to close (a refusal shows in the error box). Allocation-free (constant strings).</summary>
    private void DrawCloseStation(ImDrawListPtr dl, ImGuiViewportPtr vp)
    {
        var pos = new Vector2(vp.Pos.X + P(CloseLeft), vp.Pos.Y + vp.Size.Y - P(CloseBottom) - P(CloseH));
        ImGui.SetCursorScreenPos(pos);
        ImGui.PushStyleColor(ImGuiCol.Button, BtnGrey); ImGui.PushStyleColor(ImGuiCol.ButtonHovered, BtnGreyHot); ImGui.PushStyleColor(ImGuiCol.ButtonActive, BtnGreyDown);
        bool click = ImGui.Button(CloseStationButtonId, new Vector2(P(CloseW), P(CloseH)));
        ImGui.PopStyleColor(3);
        var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
        Probe.CloseStationButton = (min, max);
        float th = ImGui.GetFontSize(), cy = (min.Y + max.Y) * 0.5f - th * 0.5f;
        dl.AddText(new Vector2(min.X + P(12f), cy), U32(GlyphGrey), Fa.RightFromBracket);
        dl.AddText(new Vector2(min.X + P(32f), cy), U32(Txt), CloseStationLabel); Say(CloseStationLabel);
        if (click) CloseStation();
    }

    /// <summary>⭐ CE-3566 (training §49 DM-1) — the dev accounts and their PIN, bottom centre on "Close the station"'s line (it never moves the form); nothing when the host's roster has no dev trainee.
    /// The text is the station's (cached by the core — no store read per frame).</summary>
    private void DrawDevHint(ImDrawListPtr dl, ImGuiViewportPtr vp)
    {
        Probe.DevHint = "";
        if (_station()?.DevAccountsHint is not { Length: > 0 } hint) return;
        float th = ImGui.GetFontSize(), tw = ImGui.CalcTextSize(hint).X;
        float y = vp.Pos.Y + vp.Size.Y - P(CloseBottom) - P(CloseH) * 0.5f - th * 0.5f;
        float x = vp.Pos.X + (vp.Size.X - tw) * 0.5f + P(10f);
        dl.AddText(new Vector2(x - P(20f), y), U32(Blue), Fa.CircleInfo);
        dl.AddText(new Vector2(x, y), U32(Sub), hint); Say(hint);
        Probe.DevHint = hint; Probe.DevHintRect = (new Vector2(x - P(20f), y), new Vector2(x + tw, y + th));
    }

    /// <summary>Asks the station to close (the one path the button and rails share). Null when accepted, else why not (kept as the station's answer, shown in the error box).</summary>
    public string? CloseStation()
    {
        if (_station() is not { } st) return "no station";
        _tried = true;
        _verbRefusal = st.CloseStation();
        return _verbRefusal;
    }

    /// <summary>The full-viewport page window (one per frame); false = collapsed (already ended). Pair with <see cref="EndPage"/>.</summary>
    private bool BeginPage()
    {
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(vp.Pos);
        ImGui.SetNextWindowSize(vp.Size);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, PageBg);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        bool open = ImGui.Begin("##mt_training_station", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoNavFocus);
        ImGui.PopStyleVar(2);
        if (!open) { EndPage(); return false; }
        // ⭐ CE-6684: the page is the whole screen. A window that appears later (the editor's Start surface, back after a refused load) takes focus and draws over it;
        // take the focus back unless a popup (a combo, a tooltip's modal) holds it.
        if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopup)) ImGui.SetWindowFocus();
        Probe.Focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        return true;
    }

    private static void EndPage() { ImGui.End(); ImGui.PopStyleColor(); }

    private void Say(string text) => Probe.Texts.Add(text);

    private static uint U32(Vector4 c) => ImGui.ColorConvertFloat4ToU32(c);

    private static void DrawCentred(ImDrawListPtr dl, ImFontPtr font, float size, float cx, float y, Vector4 col, string text)
    {
        float w = ImGui.CalcTextSize(text).X * (size / ImGui.GetFontSize());
        dl.AddText(font, size, new Vector2(cx - w / 2f, y), U32(col), text);
    }

    private static unsafe void Clear(IntPtr buf) { new Span<byte>((void*)buf, BufLen).Clear(); }

    private static unsafe void Write(IntPtr buf, string text)
    {
        Clear(buf);
        if (text.Length > 20) text = text.Substring(0, 20);   // ≤ 60 bytes: the buffer's own limit
        System.Text.Encoding.UTF8.GetBytes(text, new Span<byte>((void*)buf, BufLen - 1));
    }

    public void Dispose() { Marshal.FreeHGlobal(_idBuf); Marshal.FreeHGlobal(_pinBuf); }
}
