using System;
using System.Globalization;
using System.Numerics;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Rules;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ §19 T4 (the briefing, flow state Briefing) and T6 (the debrief, Debriefing / Saving). T4 draws the station's <c>Briefing</c>; T6 draws the verdict, the proficiency change (the port's <c>Preview</c>) and — SS-5 — WRAPS the
/// existing <see cref="Hrot.Presentation.Windows.TraineeDebriefWindow"/> for the body (the cards, the not-observed rows, the moments): nothing is rebuilt here. The texts are built once per data change.
/// </summary>
public sealed partial class TrainingStationScreens
{
    private const string BackId = "Back##ts_b4", StartId = Fa.Play + "  Start##ts_start", RepeatId = Fa.Repeat + "  Repeat##ts_repeat", ReplayId = Fa.Video + "  Watch replay##ts_replay", DoneId = "Done##ts_done";
    private const string ReplayTip = "replay of a training run comes later", CheckLine = "this is a check — no HUD indicators", NoTargets = "no targets in this course";
    private static readonly Vector4 GoBox = new(0.118f, 0.227f, 0.141f, 1f), NoGoBox = new(0.227f, 0.102f, 0.102f, 1f), AbortBox = new(0.16f, 0.16f, 0.19f, 1f), GoCol = new(0.357f, 0.816f, 0.416f, 1f), Grey = new(0.6f, 0.6f, 0.65f, 1f);

    // ── the click paths (the buttons call these; rails call them too — ImGui input is not simulated) ──

    /// <summary>T4 Back: the port's <c>Back</c>.</summary>
    public string? GoBack() => _station()?.Back();
    /// <summary>T4 Start: the port's <c>Start</c> (a gated step is refused by the flow as well).</summary>
    public string? StartRun() => _brief is { Gate.Length: > 0 } ? _brief.Gate : _station()?.Start();
    /// <summary>T6 Repeat: close, then choose the same step.</summary>
    public string? Repeat() => _db is { RepeatStep.Length: > 0 } d ? _station()?.CloseAndChoose(d.RepeatStep) : "no step to repeat";
    /// <summary>T6 Next: close, then choose the recommender's first pick.</summary>
    public string? Next() => _db is { NextStep.Length: > 0 } d ? _station()?.CloseAndChoose(d.NextStep) : "no recommendation";
    /// <summary>T6 Watch replay: the cluster's review of the run from its start (the station never builds a replay of its own, T-45). Null when asked, else why not.</summary>
    /// <summary>⭐ U-2 — the port's answer to the last replay a debrief controller asked for (null = accepted); rails read it.</summary>
    private string? _replayAsk;
    public string? LastControllerReplayRefusal => _replayAsk;

    public string? WatchReplay() => _station() is { } st ? st.WatchReplay(st.RunStartSim ?? 0d) : "no station";
    /// <summary>The review bar's Back to the debrief.</summary>
    public string? BackToDebrief() => _station()?.BackToDebrief();
    /// <summary>T6 Done: close the debrief (the flow saves, unloads, returns to the plan).</summary>
    public string? Done() => _station()?.CloseDebrief();

    // ── the review bar (U-4): while the cluster shows the review, the T6 page yields — only this small bar is drawn ──
    private const string ReviewingText = "Reviewing the run", BackToDebriefId = Fa.ArrowRight + "  Back to the debrief##ts_backdebrief";

    private void DrawReviewBar(ITrainingStation st)
    {
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(new Vector2(vp.Pos.X + vp.Size.X / 2f, vp.Pos.Y + P(8f)), ImGuiCond.Always, new Vector2(0.5f, 0f));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, TitleBg);
        bool open = ImGui.Begin("##mt_training_station_review", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoNavFocus);
        ImGui.PopStyleColor();
        if (!open) { ImGui.End(); return; }
        Probe.Screen = "T6-review"; Probe.Page = null;
        ImGui.TextUnformatted(ReviewingText); Say(ReviewingText);
        ImGui.SameLine();
        if (ImGui.Button(BackToDebriefId)) BackToDebrief();
        Probe.BackToDebriefButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Back to the debrief");
        ImGui.End();
    }

    // ── the run bar (CE-6685): while his run is going the screens yield to the 3-D view — only this small Give up at the top right ──
    private const string GiveUpId = Fa.Xmark + "  Give up##ts_giveup", ConfirmId = Fa.Check + "  Yes, give up##ts_giveup_yes", KeepId = "Keep going##ts_giveup_no";
    private bool _confirmGiveUp;

    private void DrawRunBar(ITrainingStation st)
    {
        var vp = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(new Vector2(vp.Pos.X + vp.Size.X - P(8f), vp.Pos.Y + P(8f)), ImGuiCond.Always, new Vector2(1f, 0f));
        ImGui.PushStyleColor(ImGuiCol.WindowBg, TitleBg);
        bool open = ImGui.Begin("##mt_training_station_run", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoNavFocus | ImGuiWindowFlags.NoFocusOnAppearing);
        ImGui.PopStyleColor();
        if (!open) { ImGui.End(); return; }
        Probe.Screen = "T5";
        if (!_confirmGiveUp)
        {
            if (ImGui.Button(GiveUpId)) _confirmGiveUp = true;
            Probe.GiveUpButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Give up");
        }
        else
        {
            if (ImGui.Button(ConfirmId)) { st.GiveUp(); _confirmGiveUp = false; }
            Probe.GiveUpButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Yes, give up");
            ImGui.SameLine();
            if (ImGui.Button(KeepId)) _confirmGiveUp = false;
            Say("Keep going");
        }
        ImGui.End();
    }

    // ── T4 ───────────────────────────────────────────────────────────────────────────────────

    private sealed class BriefModel { public string Kind = "", Title = "", What = "", Rules = "", Gate = ""; public bool Rehearsal; public string[] Names = Array.Empty<string>(), Pass = Array.Empty<string>(), Glyphs = Array.Empty<string>(); public uint[] Rgb = Array.Empty<uint>(); }
    private BriefModel? _brief; private Briefing? _briefFor; private Offer? _briefOffer;

    private void RefreshBrief(ITrainingStation st, Briefing b)
    {
        var offer = st.Offer;
        if (ReferenceEquals(b, _briefFor) && ReferenceEquals(offer, _briefOffer) && _brief is not null) return;
        _briefFor = b; _briefOffer = offer;
        OfferStep? step = null;
        if (offer is not null) foreach (var s in offer.Steps) if (s.Step.Step == b.Step.Step) { step = s; break; }
        bool rehearsal = step is not null && string.Equals(step.Kind, "rehearsal", StringComparison.OrdinalIgnoreCase);
        string kind = step is null ? b.Step.Step : (rehearsal ? "Rehearsal" : "Training") + " · Level " + step.Level.ToString(CultureInfo.InvariantCulture) + " · " + b.Step.Step;
        int n = b.Indicators.Length;
        var m = new BriefModel { Kind = kind, Title = b.Title, What = b.What, Rules = b.Rules, Gate = b.GateReason ?? "", Rehearsal = rehearsal, Names = new string[n], Pass = new string[n], Glyphs = new string[n], Rgb = new uint[n] };
        for (int i = 0; i < n; i++)
        {
            var ind = b.Indicators[i];
            m.Names[i] = ind.Name; m.Glyphs[i] = IndicatorIcons.Glyph(ind.Icon); m.Rgb[i] = IndicatorIcons.Rgb(ind.Icon);
            m.Pass[i] = ind.Pass.Length > 0 ? "pass " + ind.Pass : ind.Hud ? "shown on your HUD" : "";
        }
        _brief = m; _briefRehearsal = rehearsal; _briefKindRgb = rehearsal ? 0xF2C033u : 0x5AA9FFu; _briefKindGlyph = rehearsal ? Fa.ClipboardCheck : Fa.GraduationCap;
    }
    private bool _briefRehearsal; private uint _briefKindRgb; private string _briefKindGlyph = Fa.GraduationCap;

    private RackItem? _weaponSrc; private bool _weaponKnown, _wNone; private string _wLine = "", _wNote = "", _wGlyph = ""; private uint _wRgb;
    private void RefreshWeapon(RackItem? w)
    {
        if (_weaponKnown && ReferenceEquals(w, _weaponSrc)) return;
        _weaponKnown = true; _weaponSrc = w; _wNone = w is null;
        if (w is null) { _wLine = "Your weapon: none — tick it on the log-in screen"; _wNote = "log out and back in to pick a replica from the rack"; _wGlyph = Fa.TriangleExclamation; _wRgb = 0xF2C033; return; }
        _wLine = "Your weapon: " + w.Name + " · " + w.Id; _wNote = "not connected yet ⇒ the crosshair aims it until the replica is heard"; _wGlyph = IndicatorIcons.Glyph(w.Kind); _wRgb = IndicatorIcons.Rgb(w.Kind);
    }

    private JudgedRowProbe JudgedProbe(int i) { while (Probe.Judged.Count <= i) Probe.Judged.Add(new JudgedRowProbe()); return Probe.Judged[i]; }

    private void SepText(ImDrawListPtr dl, float x, float y, float xEnd, string text)
    {
        Txt_(dl, P(12f), x, y, Info, text); Say(text);
        float tw = ImGui.CalcTextSize(text).X * (P(12f) / ImGui.GetFontSize());
        dl.AddLine(new Vector2(x + tw + P(8f), y + P(8f)), new Vector2(xEnd, y + P(8f)), U32(new Vector4(0.29f, 0.29f, 0.33f, 1f)));
    }

    /// <summary>Wrapped text at (x, y); returns its height.</summary>
    private float Wrapped(ImDrawListPtr dl, float size, float x, float y, float width, Vector4 col, string text)
    {
        dl.AddText(_font, size, new Vector2(x, y), U32(col), text, width);
        return _font.CalcTextSizeA(size, float.MaxValue, width, text).Y;
    }

    private void DrawBriefing(ITrainingStation st, TrainingFlowView view)
    {
        if (!BeginPage()) return;
        var vp = ImGui.GetMainViewport(); var dl = ImGui.GetWindowDrawList(); _font = ImGui.GetFont();
        Probe.Page = StationScreenState.Briefing; Probe.Screen = "T4";
        DrawTitleBar(st, dl, vp, view);
        if (st.Briefing is not { } b) { Txt_(dl, P(13f), vp.Pos.X + P(24f), vp.Pos.Y + P(44f), Sub, "Loading…"); Say("Loading…"); EndPage(); return; }
        RefreshBrief(st, b);
        var m = _brief!;
        float w = MathF.Min(P(PageW), vp.Size.X - P(16f)), x0 = vp.Pos.X + (vp.Size.X - w) / 2f, top = vp.Pos.Y + P(TitleH) + P(8f);
        // the scenario's picture: a framed PLACEHOLDER — the editor has no reusable preview.jpg drawer in this assembly (no new image loader here)
        dl.AddRectFilled(new Vector2(x0 + P(16f), top + P(14f)), new Vector2(x0 + P(256f), top + P(149f)), U32(new Vector4(0.169f, 0.2f, 0.141f, 1f)));
        dl.AddRect(new Vector2(x0 + P(16f), top + P(14f)), new Vector2(x0 + P(256f), top + P(149f)), U32(new Vector4(0.23f, 0.23f, 0.27f, 1f)));
        Txt_(dl, P(10f), x0 + P(136f) - P(25f), top + P(130f), Note, "preview.jpg");
        float tx = x0 + P(272f), tw = x0 + w - P(16f) - tx;
        TxtU(dl, P(13f), tx, top + P(16f), _briefKindRgb, _briefKindGlyph);
        Txt_(dl, P(12f), tx + P(20f), top + P(17f), Info, m.Kind); Say(m.Kind);
        Txt_(dl, P(17f), tx, top + P(38f), Txt, m.Title); Say(m.Title);
        Wrapped(dl, P(12f), tx, top + P(64f), tw, Sub, m.What); Say(m.What);
        SepText(dl, x0 + P(16f), top + P(160f), x0 + w - P(16f), "How you are judged");
        float jy = top + P(184f);
        for (int i = 0; i < m.Names.Length; i++)
        {
            TxtU(dl, P(13f), x0 + P(24f), jy, m.Rgb[i], m.Glyphs[i]);
            Txt_(dl, P(12.5f), x0 + P(46f), jy, Txt, m.Names[i]); Txt_(dl, P(12f), x0 + P(200f), jy, Sub, m.Pass[i]);
            Say(m.Names[i]); if (m.Pass[i].Length > 0) Say(m.Pass[i]);
            var pj = JudgedProbe(i); pj.Glyph = m.Glyphs[i]; pj.IconRgb = m.Rgb[i]; pj.Name = m.Names[i]; pj.Pass = m.Pass[i];
            jy += P(22f);
        }
        Probe.JudgedCount = m.Names.Length;
        if (m.Rehearsal) { Txt_(dl, P(11.5f), x0 + P(24f), jy, Note, CheckLine); Say(CheckLine); jy += P(20f); }
        jy += P(8f);
        SepText(dl, x0 + P(16f), jy, x0 + w - P(16f), "Rules"); jy += P(26f);
        jy += Wrapped(dl, P(12f), x0 + P(24f), jy, w - P(48f), Sub, m.Rules) + P(6f); Say(m.Rules);
        Probe.GateShown = m.Gate.Length > 0;
        if (m.Gate.Length > 0)
        {
            dl.AddText(new Vector2(x0 + P(24f), jy), U32(Amber), Fa.TriangleExclamation);
            jy += Wrapped(dl, P(12f), x0 + P(44f), jy, w - P(68f), Amber, m.Gate) + P(6f); Say(m.Gate);
        }
        // ⭐ trainee §19a.3 RP-4 — the weapon line: the replica he ticked at log-in (kind icon · name · id, and where the crosshair stands in), else the amber warning
        RefreshWeapon(st.Weapon);
        jy += P(4f);
        Probe.WeaponLine = _wLine; Probe.WeaponNote = _wNote; Probe.WeaponNone = _wNone; Probe.WeaponGlyph = _wGlyph; Probe.WeaponIconRgb = _wRgb;
        if (_wNone) dl.AddText(new Vector2(x0 + P(24f), jy), U32(Amber), Fa.TriangleExclamation); else TxtU(dl, P(13f), x0 + P(24f), jy, _wRgb, _wGlyph);
        Txt_(dl, P(12f), x0 + P(44f), jy, _wNone ? Amber : Txt, _wLine); Say(_wLine);
        Txt_(dl, P(10.5f), x0 + P(44f), jy + P(18f), Note, _wNote); Say(_wNote);
        Probe.WeaponRect = (new Vector2(x0 + P(24f), jy), new Vector2(x0 + w - P(24f), jy + P(34f)));
        jy += P(38f);
        float by = MathF.Max(jy + P(20f), top + P(330f));
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(16f), by));
        if (ImGui.Button(BackId, new Vector2(P(120f), P(28f)))) GoBack();
        Probe.BackButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Back");
        bool gated = m.Gate.Length > 0;
        if (gated) ImGui.BeginDisabled();
        if (PrimaryButton(StartId, new Vector2(x0 + w - P(196f), by), P(180f), P(28f))) StartRun();
        if (gated) ImGui.EndDisabled();
        Probe.StartButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Probe.StartDisabled = gated; Say("Start");
        EndPage();
    }

    // ── T6 ───────────────────────────────────────────────────────────────────────────────────

    private sealed class DebriefModel
    {
        public string Word = "", Glyph = "", Score = "", Title = "", Proficiency = "", Level = "", Unlocked = "", Next = "", NextStep = "", RepeatStep = "";
        public Vector4 Box, Col; public float Fill; public uint BarRgb; public bool ShowProficiency;
    }
    private DebriefModel? _db; private StationVerdictView? _dbVerdict; private AttemptPreview? _dbPreview; private Briefing? _dbBrief; private string? _dbArea;

    private static string F2(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);

    private void RefreshDebrief(ITrainingStation st, StationVerdictView v)
    {
        var preview = st.Preview; var brief = st.Briefing;
        if (_db is not null && ReferenceEquals(v, _dbVerdict) && ReferenceEquals(preview, _dbPreview) && ReferenceEquals(brief, _dbBrief) && _dbArea == _area) return;
        _dbVerdict = v; _dbPreview = preview; _dbBrief = brief; _dbArea = _area;
        var m = new DebriefModel { Title = brief?.Title ?? "", RepeatStep = brief?.Step.Step ?? "" };
        switch (v.Outcome)
        {
            case Outcome.Go: m.Word = "GO"; m.Glyph = Fa.CircleCheck; m.Col = GoCol; m.Box = GoBox; break;
            case Outcome.NoGo: m.Word = "NO-GO"; m.Glyph = Fa.CircleXmark; m.Col = Err; m.Box = NoGoBox; break;
            default: m.Word = v.Outcome == Outcome.Aborted ? "Aborted" : "Abandoned"; m.Glyph = Fa.CircleMinus; m.Col = Grey; m.Box = AbortBox; break;
        }
        m.Score = v.Outcome is Outcome.Aborted or Outcome.Abandoned ? "no score" : "score " + F2(v.Score);
        // T-24: an Aborted run shows NO proficiency change
        if (preview is not null && v.Outcome is Outcome.Go or Outcome.NoGo)
        {
            AreaProgress? before = Pick(preview.Before, _area, preview.After), after = Pick(preview.After, before?.Area ?? _area, null);
            if (before is not null && after is not null)
            {
                m.ShowProficiency = true;
                m.Proficiency = "Proficiency " + F2(before.Proficiency) + " → " + F2(after.Proficiency) + " · " + (after.Readiness switch { Readiness.Ready => "ready for the next level", Readiness.Nearly => "nearly ready for the next level", _ => "not ready for the next level" });
                m.Fill = IndicatorBars.Fill((float)after.Proficiency, 1f, 0f); m.BarRgb = IndicatorBars.Ramp(m.Fill);
            }
            if (preview.NewLevel is { } lv) m.Level = "Level gained: Level " + lv.ToString(CultureInfo.InvariantCulture);
            if (preview.Unlocked.Length > 0)
            {
                var sb = new System.Text.StringBuilder("Unlocked: ");
                for (int i = 0; i < preview.Unlocked.Length; i++) { if (i > 0) sb.Append(", "); sb.Append(preview.Unlocked[i].Step); }
                m.Unlocked = sb.ToString();
            }
        }
        if (preview is { Next.Length: > 0 }) { var n = preview.Next[0]; m.NextStep = n.Step.Step; m.Next = n.Step.Step + " — " + n.Reason; }
        _db = m;
    }

    /// <summary>The area the attempt was for: the one the trainee opened (T3), else the one whose proficiency moved most between the two snapshots.</summary>
    private static AreaProgress? Pick(ProgressSnapshot snap, string? area, ProgressSnapshot? other)
    {
        if (area is not null) foreach (var a in snap.Areas) if (a.Area == area) return a;
        if (other is null) return snap.Areas.Length > 0 ? snap.Areas[0] : null;
        AreaProgress? best = null; double gap = -1;
        foreach (var a in snap.Areas) foreach (var b in other.Areas) if (a.Area == b.Area && Math.Abs(b.Proficiency - a.Proficiency) > gap) { gap = Math.Abs(b.Proficiency - a.Proficiency); best = a; }
        return best;
    }

    private void DrawDebrief(ITrainingStation st, TrainingFlowView view)
    {
        if (!BeginPage()) return;
        var vp = ImGui.GetMainViewport(); var dl = ImGui.GetWindowDrawList(); _font = ImGui.GetFont();
        Probe.Page = view.State == StationScreenState.Saving ? StationScreenState.Saving : StationScreenState.Debriefing; Probe.Screen = "T6";
        DrawTitleBar(st, dl, vp, view);
        if (view.Verdict is not { } verdict) { Txt_(dl, P(13f), vp.Pos.X + P(24f), vp.Pos.Y + P(44f), Sub, "Loading…"); Say("Loading…"); EndPage(); return; }
        RefreshDebrief(st, verdict);
        var m = _db!; bool saving = view.State == StationScreenState.Saving;
        float w = MathF.Min(P(PageW), vp.Size.X - P(16f)), x0 = vp.Pos.X + (vp.Size.X - w) / 2f, top = vp.Pos.Y + P(TitleH) + P(8f), bottom = vp.Pos.Y + vp.Size.Y - P(16f);

        // the result
        dl.AddRectFilled(new Vector2(x0 + P(16f), top + P(12f)), new Vector2(x0 + P(226f), top + P(68f)), U32(m.Box), P(5f));
        dl.AddText(_font, P(26f), new Vector2(x0 + P(28f), top + P(24f)), U32(m.Col), m.Glyph);
        Txt_(dl, P(20f), x0 + P(64f), top + P(14f), m.Col, m.Word); Say(m.Word); Probe.ResultWord = m.Word;
        Txt_(dl, P(12f), x0 + P(64f), top + P(44f), Sub, m.Score); Say(m.Score);
        string save = saving ? "saving…" : verdict.SaveNote ?? (verdict.Recorded ? "saved" : "");
        Probe.SaveLine = save; if (save.Length > 0) { Txt_(dl, P(11.5f), x0 + P(16f), top + P(74f), Sub, save); Say(save); }
        // the title line, the proficiency change (bar by THE bar rule), a level gained, what it unlocked
        float hy = top + P(14f);
        if (m.Title.Length > 0) { Txt_(dl, P(13f), x0 + P(244f), hy, Txt, m.Title); Say(m.Title); hy += P(22f); }
        Probe.ProficiencyShown = m.ShowProficiency; Probe.ProficiencyLine = m.Proficiency;
        if (m.ShowProficiency)
        {
            Txt_(dl, P(12f), x0 + P(244f), hy, Sub, m.Proficiency); Say(m.Proficiency); hy += P(18f);
            dl.AddRectFilled(new Vector2(x0 + P(244f), hy), new Vector2(x0 + P(354f), hy + P(11f)), U32(BarBg), P(2f));
            if (m.Fill > 0f) dl.AddRectFilled(new Vector2(x0 + P(244f), hy), new Vector2(x0 + P(244f) + P(110f) * m.Fill, hy + P(11f)), Abgr(m.BarRgb), P(2f));
            hy += P(18f);
        }
        Probe.LevelLine = m.Level; Probe.UnlockedLine = m.Unlocked;
        if (m.Level.Length > 0) { Txt_(dl, P(12f), x0 + P(244f), hy, GoCol, m.Level); Say(m.Level); hy += P(18f); }
        if (m.Unlocked.Length > 0) { Txt_(dl, P(12f), x0 + P(244f), hy, Info, m.Unlocked); Say(m.Unlocked); hy += P(18f); }

        // the bottom block (fixed from the page's end): targets note · what next · buttons
        float by = bottom - P(30f), nextY = by - P(46f), targY = nextY - P(54f);
        var controller = st.Debrief;   // ⭐ U-2 — the adapter's debrief controller (null ⇒ the old body)
        bool controllerShowsHits = controller?.ShowsHits == true;
        float bodyTop = top + P(118f), bodyH = MathF.Max(P(60f), (controllerShowsHits ? nextY : targY) - bodyTop - P(8f));   // a controller that draws the hits takes the "Your hits" block's room too
        // the body: the existing trainee debrief, wrapped (SS-5)
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(16f), bodyTop));
        ImGui.BeginChild("##ts_debrief_body", new Vector2(w - P(32f), bodyH), ImGuiChildFlags.Borders, ImGuiWindowFlags.None);
        // ⭐ U-2 (§5e) — the body is the adapter's debrief CONTROLLER when it has one (kept through a review); a replay it asked for goes through the port's WatchReplay. No controller ⇒ the old generic body, unchanged.
        if (controller is not null)
        {
            controller.Draw(new Vector2(w - P(48f), bodyH - P(16f)));
            if (controller.TakeReplay() is { } at) _replayAsk = st.WatchReplay(at);
        }
        else _debriefBody?.Invoke()?.DrawContent();
        ImGui.EndChild();
        dl = ImGui.GetWindowDrawList();
        if (!controllerShowsHits) { SepText(dl, x0 + P(16f), targY, x0 + w - P(16f), "Your hits"); Txt_(dl, P(11.5f), x0 + P(24f), targY + P(20f), Note, NoTargets); Say(NoTargets); }
        SepText(dl, x0 + P(16f), nextY, x0 + w - P(16f), "What next");
        Probe.NextLine = m.Next;
        if (m.Next.Length > 0) { dl.AddText(new Vector2(x0 + P(24f), nextY + P(18f)), U32(Amber), Fa.Star); Txt_(dl, P(12f), x0 + P(42f), nextY + P(18f), Txt, m.Next); Say(m.Next); }

        // Repeat · Watch replay · Done · Next — the last three-and-one of the mockup; Done is the plain close
        bool noRepeat = saving || m.RepeatStep.Length == 0, noNext = saving || m.NextStep.Length == 0;
        Probe.RepeatDisabled = noRepeat; Probe.ReplayDisabled = saving || !st.CanWatchReplay; Probe.NextDisabled = noNext; Probe.DoneDisabled = saving;
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(16f), by));
        if (noRepeat) ImGui.BeginDisabled();
        if (ImGui.Button(RepeatId, new Vector2(P(110f), P(28f)))) Repeat();
        if (noRepeat) ImGui.EndDisabled();
        Probe.RepeatButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Repeat");
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(134f), by));
        bool canReplay = !saving && st.CanWatchReplay;
        if (!canReplay) ImGui.BeginDisabled();
        if (ImGui.Button(ReplayId, new Vector2(P(140f), P(28f)))) WatchReplay();
        if (!canReplay) ImGui.EndDisabled();
        string replayTip = canReplay ? "" : st.WatchReplayReason ?? ReplayTip;
        Probe.ReplayTip = replayTip;
        if (!canReplay && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(replayTip);
        Probe.ReplayButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Watch replay");
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(282f), by));
        if (saving) ImGui.BeginDisabled();
        if (ImGui.Button(DoneId, new Vector2(P(90f), P(28f)))) Done();
        if (saving) ImGui.EndDisabled();
        Probe.DoneButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Done");
        if (noNext) ImGui.BeginDisabled();
        if (PrimaryButton(NextLabel(m), new Vector2(x0 + w - P(196f), by), P(180f), P(28f))) Next();
        if (noNext) ImGui.EndDisabled();
        Probe.NextButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Next");
        EndPage();
    }

    private string _nextLabelFor = "", _nextLabel = Fa.ArrowRight + "  Next##ts_next";
    private string NextLabel(DebriefModel m)
    {
        if (m.NextStep != _nextLabelFor) { _nextLabelFor = m.NextStep; _nextLabel = Fa.ArrowRight + (m.NextStep.Length > 0 ? "  Next: " + m.NextStep : "  Next") + "##ts_next"; }
        return _nextLabel;
    }
}
