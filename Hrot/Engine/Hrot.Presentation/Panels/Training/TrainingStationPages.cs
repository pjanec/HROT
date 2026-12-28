using System;
using System.Globalization;
using System.Numerics;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Rules;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐ §19 T2 (skill areas) and T3 (the plan of one area) — both shown while the flow is Choosing; which one is SCREEN-LOCAL (<c>_area</c>): T2 is the home after log-in, Train on a card opens T3 of that area
/// (and asks the station for that area's offer), Back to areas returns. Everything shown is the station's data (areas, offer); the card and row TEXTS are built once per data change, never per frame.
/// </summary>
public sealed partial class TrainingStationScreens
{
    private static readonly string[] TrainIds = MakeIds(Fa.ArrowRight + "  Train##ts_train", 16);   // ⭐ a T3 row's id is built from its STEP id (##ts_step_<id>, once per offer change): the recommender's order moves rows
    private const string BriefingButtonId = Fa.BookOpen + "  Open briefing##ts_brief", BackButtonId = "Back to areas##ts_back", NoteDefault = "★ recommended: the next step whose unlock you meet, weakest skill first";
    private const float PageW = 680f;
    private static readonly Vector4 Section = new(0.110f, 0.204f, 0.310f, 1f), BarBg = new(0.149f, 0.149f, 0.180f, 1f), Info = new(0.416f, 0.690f, 1f, 1f), Green = new(0.357f, 0.816f, 0.416f, 1f), Dis = new(0.5f, 0.5f, 0.5f, 1f),
        Note = new(0.541f, 0.541f, 0.588f, 1f), RecRow = new(0.173f, 0.227f, 0.322f, 1f), Chip = new(0.059f, 0.059f, 0.059f, 1f);

    private ImFontPtr _font;
    private string? _sel, _openRefusal;

    // ── the texts, built when the data changes ──────────────────────────────────────────────
    private sealed class CardModel { public string Area = "", Name = "", Glyph = "", Level = "", Ready = "", Next = ""; public uint IconRgb; public float Fill; public uint BarRgb; public string NextFit = ""; public float FitFor = -1f; }
    private sealed class RowModel
    {
        public bool Header, Recommended, Selectable; public string ItemId = "", StepId = "", Text = "", Glyph = "", KindGlyph = "", Kind = "", Title = "", Result = "", ResultGlyph = ""; public uint Rgb, KindRgb, ResultRgb;
        public StepRef Step = default!;
        public string TitleFit = "", ResultFit = ""; public float FitFor = -1f;   // ⭐ CE-6683: the two columns' texts cut to their width, once per data change / UI scale
    }
    private CardModel[] _cards = Array.Empty<CardModel>(); private AreaOverview[]? _cardsFor; private string? _cardsOfferArea; private Offer? _cardsOffer;
    private RowModel[] _rows = Array.Empty<RowModel>(); private Offer? _rowsFor; private AreaOverview[]? _rowsAreas; private string? _rowsArea; private string _note = NoteDefault;

    private static string[] MakeIds(string prefix, int n)
    {
        var a = new string[n];
        for (int i = 0; i < n; i++) a[i] = prefix + i.ToString(CultureInfo.InvariantCulture);
        return a;
    }

    private static uint Abgr(uint rgb, uint alpha = 0xFF) => (alpha << 24) | ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF);

    // ── the click paths (the buttons call these; rails call them too — ImGui input is not simulated) ──

    /// <summary>Train on an area's card: T3 of that area, and the station reads its offer.</summary>
    public void TrainArea(string area) { _area = area; _sel = null; _openRefusal = null; _station()?.ShowArea(area); }

    /// <summary>Back to the areas (T2).</summary>
    public void BackToAreas() { _area = null; _sel = null; _openRefusal = null; }

    /// <summary>Selects a step row (a locked one cannot be selected).</summary>
    public void SelectStep(string stepId)
    {
        foreach (var r in _rows) if (!r.Header && r.StepId == stepId && !r.Selectable) return;   // a locked / gated step is never the selection
        _sel = stepId; _openRefusal = null;
    }

    /// <summary>The step row selected on T3 (null = none).</summary>
    public string? SelectedStep => _sel;

    /// <summary>Open briefing for the selected step: the station's <c>Choose</c>. Null when accepted, else why not.</summary>
    public string? OpenBriefing()
    {
        if (_sel is not { } id || _station() is not { } st) return "no step selected";
        return _openRefusal = st.Choose(id);
    }

    // ── the page ─────────────────────────────────────────────────────────────────────────────

    private void DrawChoosing(ITrainingStation st, TrainingFlowView view)
    {
        if (!BeginPage()) return;
        var vp = ImGui.GetMainViewport(); var dl = ImGui.GetWindowDrawList(); _font = ImGui.GetFont();
        Probe.Page = StationScreenState.Choosing;
        DrawTitleBar(st, dl, vp, view);
        float w = MathF.Min(P(PageW), vp.Size.X - P(16f)), x0 = vp.Pos.X + (vp.Size.X - w) / 2f, top = vp.Pos.Y + P(TitleH) + P(8f);
        if (_area is null) DrawAreas(st, dl, x0, w, top); else DrawArea(st, view, dl, x0, w, top);
        EndPage();
    }

    private void DrawTitleBar(ITrainingStation st, ImDrawListPtr dl, ImGuiViewportPtr vp, TrainingFlowView view)
    {
        dl.AddRectFilled(vp.Pos, new Vector2(vp.Pos.X + vp.Size.X, vp.Pos.Y + P(TitleH)), U32(TitleBg));
        dl.AddText(new Vector2(vp.Pos.X + P(8f), vp.Pos.Y + P(6f)), U32(Txt), Fa.PersonRifle);
        dl.AddText(new Vector2(vp.Pos.X + P(28f), vp.Pos.Y + P(5f)), U32(Txt), StationTitle); Say(StationTitle);
        float right = vp.Pos.X + vp.Size.X - P(8f);
        ImGui.SetCursorScreenPos(new Vector2(right - P(20f), vp.Pos.Y + P(3f)));
        if (ImGui.InvisibleButton("##ts_logout", new Vector2(P(20f), P(20f)))) st.LogOut();
        dl.AddText(new Vector2(right - P(18f), vp.Pos.Y + P(6f)), U32(ImGui.IsItemHovered() ? Txt : Sub), Fa.RightFromBracket);
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("Log out");
        if (view.Trainee is { Length: > 0 } who)
        {
            float tw = ImGui.CalcTextSize(who).X;
            dl.AddText(new Vector2(right - P(28f) - tw, vp.Pos.Y + P(5f)), U32(Sub), who);
            dl.AddText(new Vector2(right - P(28f) - tw - P(20f), vp.Pos.Y + P(6f)), U32(Blue), Fa.User); Say(who);
        }
    }

    private const float TitleColumnEnd = 340f;   // the mockup's result-glyph x: the title column ends here

    /// <summary>The width <paramref name="text"/> takes at <paramref name="size"/> px.</summary>
    private static float Width(string text, float size) => ImGui.CalcTextSize(text).X * (size / ImGui.GetFontSize());

    /// <summary><paramref name="text"/> itself when it fits <paramref name="max"/> px, else its longest head that fits with "…" (called on a data change only — it allocates).</summary>
    private static string Fit(string text, float max, float size)
    {
        if (text.Length == 0 || Width(text, size) <= max) return text;
        int lo = 0, hi = text.Length;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (Width(text.Substring(0, mid) + "…", size) <= max) lo = mid; else hi = mid - 1;
        }
        return text.Substring(0, lo).TrimEnd() + "…";
    }

    private void Txt_(ImDrawListPtr dl, float size, float x, float y, Vector4 col, string text) => dl.AddText(_font, size, new Vector2(x, y), U32(col), text);
    private void TxtU(ImDrawListPtr dl, float size, float x, float y, uint rgb, string text) => dl.AddText(_font, size, new Vector2(x, y), Abgr(rgb), text);

    private bool PrimaryButton(string id, Vector2 pos, float w, float h)
    {
        ImGui.SetCursorScreenPos(pos);
        ImGui.PushStyleColor(ImGuiCol.Button, BtnPrimary); ImGui.PushStyleColor(ImGuiCol.ButtonHovered, BtnPrimaryHot); ImGui.PushStyleColor(ImGuiCol.ButtonActive, BtnPrimaryDown);
        bool click = ImGui.Button(id, new Vector2(w, h));
        ImGui.PopStyleColor(3);
        return click;
    }

    /// <summary>The level chip (mockup <c>chip(x, y, label, "#0F0F0F", GREEN)</c>): a FILLED pill, near-black text.</summary>
    private void ChipAt(ImDrawListPtr dl, float x, float y, string text, Vector4 fill)
    {
        float tw = ImGui.CalcTextSize(text).X * (P(11.5f) / ImGui.GetFontSize());
        dl.AddRectFilled(new Vector2(x, y), new Vector2(x + tw + P(14f), y + P(18f)), U32(fill), P(9f));
        Txt_(dl, P(11.5f), x + P(7f), y + P(3f), Chip, text);
    }

    // ── T2 ───────────────────────────────────────────────────────────────────────────────────

    private void RefreshCards(ITrainingStation st)
    {
        var areas = st.Areas; var offer = st.Offer; var offerArea = st.OfferArea;
        if (ReferenceEquals(areas, _cardsFor) && ReferenceEquals(offer, _cardsOffer) && offerArea == _cardsOfferArea) return;
        _cardsFor = areas; _cardsOffer = offer; _cardsOfferArea = offerArea;
        if (areas is null) { _cards = Array.Empty<CardModel>(); return; }
        var list = new CardModel[areas.Length];
        for (int i = 0; i < areas.Length; i++)
        {
            var a = areas[i];
            string next = "";
            if (a.Next is { } n)
            {
                string? title = null;
                if (offer is not null && offerArea == a.Area) foreach (var s in offer.Steps) if (s.Step.Step == n.Step.Step) { title = s.Title; break; }
                next = "Next: " + (title is null ? n.Step.Step : title + " (" + n.Step.Step + ")");
            }
            float fill = IndicatorBars.Fill((float)a.Proficiency, 1f, 0f);
            list[i] = new CardModel
            {
                Area = a.Area, Name = a.Name, Glyph = IndicatorIcons.Glyph(a.Icon), IconRgb = IndicatorIcons.Rgb(a.Icon),
                Level = a.LevelHeld > 0 ? "Level " + a.LevelHeld.ToString(CultureInfo.InvariantCulture) + " · " + a.LevelName : "not started",
                Ready = a.Readiness switch { Readiness.Ready => "ready for the next level", Readiness.Nearly => "nearly ready for the next level", _ => "not ready for the next level" },
                Next = next, Fill = fill, BarRgb = IndicatorBars.Ramp(fill),
            };
        }
        _cards = list;
    }

    private AreaCardProbe CardProbe(int i) { while (Probe.Cards.Count <= i) Probe.Cards.Add(new AreaCardProbe()); return Probe.Cards[i]; }

    private void DrawAreas(ITrainingStation st, ImDrawListPtr dl, float x0, float w, float top)
    {
        Probe.Screen = "T2";
        Txt_(dl, P(16f), x0 + P(16f), top + P(8f), Txt, "Your skill areas"); Say("Your skill areas");
        RefreshCards(st);
        float cy = top + P(46f);
        if (st.Areas is null) { Txt_(dl, P(13f), x0 + P(16f), cy, Sub, "Loading…"); Say("Loading…"); }
        for (int i = 0; i < _cards.Length; i++)
        {
            var c = _cards[i];
            dl.AddRectFilled(new Vector2(x0 + P(16f), cy), new Vector2(x0 + w - P(16f), cy + P(86f)), U32(Section), P(5f));
            TxtU(dl, P(26f), x0 + P(30f), cy + P(14f), c.IconRgb, c.Glyph);
            Txt_(dl, P(15f), x0 + P(72f), cy + P(12f), Txt, c.Name); Say(c.Name);
            ChipAt(dl, x0 + P(72f), cy + P(32f), c.Level, Green); Say(c.Level);
            Txt_(dl, P(11.5f), x0 + P(72f), cy + P(62f), Sub, "Proficiency"); Say("Proficiency");
            dl.AddRectFilled(new Vector2(x0 + P(150f), cy + P(62f)), new Vector2(x0 + P(330f), cy + P(74f)), U32(BarBg), P(2f));
            if (c.Fill > 0f) dl.AddRectFilled(new Vector2(x0 + P(150f), cy + P(62f)), new Vector2(x0 + P(150f) + P(180f) * c.Fill, cy + P(74f)), Abgr(c.BarRgb), P(2f));
            Txt_(dl, P(11.5f), x0 + P(340f), cy + P(62f), Sub, c.Ready); Say(c.Ready);
            if (c.Next.Length > 0)
            {
                dl.AddText(new Vector2(x0 + w - P(258f), cy + P(14f)), U32(Amber), Fa.Star);
                if (c.FitFor != P(1f)) { c.FitFor = P(1f); c.NextFit = Fit(c.Next, P(240f - 24f), P(12f)); }
                Txt_(dl, P(12f), x0 + w - P(240f), cy + P(14f), Txt, c.NextFit); Say(c.Next);
            }
            if (PrimaryButton(TrainIds[Math.Min(i, TrainIds.Length - 1)], new Vector2(x0 + w - P(136f), cy + P(52f)), P(112f), P(26f))) TrainArea(c.Area);
            var pc = CardProbe(i); pc.Area = c.Area; pc.Name = c.Name; pc.Level = c.Level; pc.Next = c.Next; pc.Readiness = c.Ready; pc.Fill = c.Fill; pc.BarRgb = c.BarRgb;
            pc.Train = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Train");
            cy += P(94f);
        }
        Probe.CardCount = _cards.Length;
        // "My progress" (T7) — the link is drawn; the page comes later
        ImGui.SetCursorScreenPos(new Vector2(x0 + P(16f), cy + P(4f)));
        if (ImGui.InvisibleButton("##ts_progress", new Vector2(P(120f), P(20f)))) OpenProgress();
        Probe.ProgressLink = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        dl.AddText(new Vector2(x0 + P(16f), cy + P(6f)), U32(Blue), Fa.ChartLine);
        Txt_(dl, P(12.5f), x0 + P(36f), cy + P(6f), Info, "My progress"); Say("My progress");
    }

    // ── T3 ───────────────────────────────────────────────────────────────────────────────────

    private void RefreshRows(Offer offer, string area, AreaOverview? overview)
    {
        var areas = _cardsFor;
        if (ReferenceEquals(offer, _rowsFor) && area == _rowsArea && ReferenceEquals(areas, _rowsAreas)) return;
        _rowsFor = offer; _rowsArea = area; _rowsAreas = areas;
        var list = new System.Collections.Generic.List<RowModel>(offer.Steps.Length + 4);
        int level = int.MinValue;
        foreach (var s in offer.Steps)
        {
            if (s.Level != level)
            {
                level = s.Level; bool anyOpen = false;
                foreach (var t in offer.Steps) if (t.Level == level && t.Open == StepOpen.Open) { anyOpen = true; break; }
                string text = "Level " + level.ToString(CultureInfo.InvariantCulture) + (overview is { } o && o.LevelHeld == level && o.LevelName.Length > 0 ? " — " + o.LevelName : "");
                list.Add(new RowModel { Header = true, Text = text, Glyph = anyOpen ? Fa.LockOpen : Fa.Lock, Rgb = anyOpen ? 0x5BD06Au : 0x808080u });
            }
            bool rehearsal = string.Equals(s.Kind, "rehearsal", StringComparison.OrdinalIgnoreCase), open = s.Open == StepOpen.Open, go = open && s.Best is { } b && b.StartsWith("GO", StringComparison.Ordinal);
            string result = !open ? s.Why ?? "locked" : s.Attempts == 0 || s.Best is null ? "not tried"
                : go ? s.Best! : s.Best + " · " + s.Attempts.ToString(CultureInfo.InvariantCulture) + (s.Attempts == 1 ? " attempt" : " attempts");
            bool rec = false;
            foreach (var r in offer.Recommended) if (r.Step.Step == s.Step.Step && r.Step.Plan == s.Step.Plan) rec = true;
            list.Add(new RowModel
            {
                StepId = s.Step.Step, ItemId = "##ts_step_" + s.Step.Step, Step = s.Step, Title = s.Title, Selectable = open, Recommended = rec,
                KindGlyph = rehearsal ? Fa.ClipboardCheck : Fa.GraduationCap, Kind = rehearsal ? "Rehearsal" : "Training", KindRgb = rehearsal ? 0xF2C033u : 0x5AA9FFu,
                Result = result, ResultRgb = !open ? 0x808080u : go ? 0x5BD06Au : s.Attempts == 0 ? 0x8A8A96u : 0xC8C8D0u, ResultGlyph = !open ? Fa.Lock : go ? Fa.CircleCheck : "",
            });
        }
        _rows = list.ToArray();
        _note = offer.Recommended.Length > 0 ? "★ recommended: " + offer.Recommended[0].Reason : NoteDefault;
        // the default selection: the recommended step, else the first open one
        if (_sel is null || Array.FindIndex(_rows, r => r.StepId == _sel && r.Selectable) < 0)
        {
            _sel = null;
            foreach (var r in _rows) if (r.Selectable && r.Recommended) { _sel = r.StepId; break; }
            if (_sel is null) foreach (var r in _rows) if (r.Selectable) { _sel = r.StepId; break; }
        }
    }

    private StepRowProbe RowProbe(int i) { while (Probe.Rows.Count <= i) Probe.Rows.Add(new StepRowProbe()); return Probe.Rows[i]; }

    private void DrawArea(ITrainingStation st, TrainingFlowView view, ImDrawListPtr dl, float x0, float w, float top)
    {
        Probe.Screen = "T3";
        RefreshCards(st);
        CardModel? card = null; AreaOverview? overview = null;
        foreach (var c in _cards) if (c.Area == _area) card = c;
        if (_cardsFor is { } areas) foreach (var a in areas) if (a.Area == _area) overview = a;
        string name = card?.Name ?? _area!;
        TxtU(dl, P(16f), x0 + P(16f), top + P(8f), card?.IconRgb ?? 0xA0A0AA, card?.Glyph ?? Fa.CircleDot);
        Txt_(dl, P(16f), x0 + P(40f), top + P(8f), Txt, name); Say(name);
        float nw = ImGui.CalcTextSize(name).X * (P(16f) / ImGui.GetFontSize());
        if (card is not null) { ChipAt(dl, x0 + P(52f) + nw, top + P(8f), card.Level, Green); Say(card.Level); }
        ImGui.SetCursorScreenPos(new Vector2(x0 + w - P(16f) - P(130f) - P(106f), top + P(6f)));
        if (ImGui.Button(Fa.ChartLine + "  My progress##ts_prog3", new Vector2(P(100f), P(24f)))) OpenProgress();
        Probe.ProgressLink = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SetCursorScreenPos(new Vector2(x0 + w - P(16f) - P(130f), top + P(6f)));
        if (ImGui.Button(BackButtonId, new Vector2(P(130f), P(24f)))) BackToAreas();
        Probe.BackButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Back to areas");

        float ry = top + P(44f);
        if (st.OfferArea != _area || st.Offer is not { } offer || _area is null)
        {
            Txt_(dl, P(13f), x0 + P(16f), ry, Sub, "Loading…"); Say("Loading…");
            return;
        }
        RefreshRows(offer, _area, overview);
        // the step list scrolls between the header and the Open-briefing row: a long plan never runs off the page
        var vp = ImGui.GetMainViewport();
        float listH = MathF.Max(P(90f), vp.Pos.Y + vp.Size.Y - ry - P(120f));
        ImGui.SetCursorScreenPos(new Vector2(x0, ry));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
        ImGui.BeginChild("##ts_steps", new Vector2(w, listH), ImGuiChildFlags.None, ImGuiWindowFlags.NoBackground);
        ImGui.PopStyleColor();
        dl = ImGui.GetWindowDrawList();
        float listTop = ry;
        int n = 0;
        for (int i = 0; i < _rows.Length; i++)
        {
            var r = _rows[i]; var p = RowProbe(n++);
            p.Header = r.Header; p.StepId = r.StepId; p.ItemId = r.Header ? "" : r.ItemId; p.Title = r.Title; p.Kind = r.Kind; p.Result = r.Result; p.Recommended = r.Recommended; p.Selectable = r.Selectable; p.Selected = false;
            if (r.Header)
            {
                dl.AddRectFilled(new Vector2(x0 + P(16f), ry), new Vector2(x0 + w - P(16f), ry + P(22f)), U32(Section), P(2f));
                TxtU(dl, P(12f), x0 + P(24f), ry + P(4f), r.Rgb, r.Glyph);
                Txt_(dl, P(12.5f), x0 + P(44f), ry + P(4f), Txt, r.Text); Say(r.Text);
                p.Rect = (new Vector2(x0 + P(16f), ry), new Vector2(x0 + w - P(16f), ry + P(22f)));
                ry += P(26f); continue;
            }
            bool sel = r.StepId == _sel; p.Selected = sel;
            if (r.Recommended) dl.AddRectFilled(new Vector2(x0 + P(16f), ry - P(2f)), new Vector2(x0 + w - P(16f), ry + P(22f)), U32(RecRow), P(2f));
            ImGui.SetCursorScreenPos(new Vector2(x0 + P(16f), ry - P(2f)));
            if (ImGui.Selectable(r.ItemId, sel, r.Selectable ? ImGuiSelectableFlags.None : ImGuiSelectableFlags.Disabled, new Vector2(w - P(32f), P(24f)))) SelectStep(r.StepId);
            if (r.Selectable && ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left)) { SelectStep(r.StepId); OpenBriefing(); }
            p.Rect = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            Txt_(dl, P(11.5f), x0 + P(34f), ry + P(3f), Dis, r.StepId); Say(r.StepId);
            TxtU(dl, P(12f), x0 + P(72f), ry + P(3f), r.KindRgb, r.KindGlyph); TxtU(dl, P(11.5f), x0 + P(90f), ry + P(3f), r.KindRgb, r.Kind); Say(r.Kind);
            // ⭐ CE-6683: the step's title and its result / lock reason each stay inside their own column (real titles and reasons are long and drew over each other); hover shows the whole text
            float scale = P(1f);
            if (r.FitFor != scale)
            {
                r.FitFor = scale;
                r.TitleFit = Fit(r.Title, P(TitleColumnEnd - 8f - 170f), P(13f));
                r.ResultFit = Fit(r.Result, w - P(44f) - P(358f), P(11.5f));
            }
            if ((!ReferenceEquals(r.TitleFit, r.Title) || !ReferenceEquals(r.ResultFit, r.Result)) && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(r.Title + "\n" + r.Result);
            Txt_(dl, P(13f), x0 + P(170f), ry + P(2f), r.Selectable ? Txt : Dis, r.TitleFit); Say(r.Title);
            if (r.ResultGlyph.Length > 0) TxtU(dl, P(12f), x0 + P(TitleColumnEnd), ry + P(3f), r.ResultRgb, r.ResultGlyph);
            TxtU(dl, P(11.5f), x0 + P(358f), ry + P(3f), r.ResultRgb, r.ResultFit); Say(r.Result);
            p.TitleRight = x0 + P(170f) + Width(r.TitleFit, P(13f)); p.ResultLeft = x0 + P(TitleColumnEnd); p.ResultRight = x0 + P(358f) + Width(r.ResultFit, P(11.5f)); p.RowRight = x0 + w - P(40f);
            if (r.Recommended) dl.AddText(new Vector2(x0 + w - P(40f), ry + P(3f)), U32(Amber), Fa.Star);
            ry += P(25f);
        }
        Probe.RowCount = n;
        ImGui.SetCursorScreenPos(new Vector2(x0, ry)); ImGui.Dummy(new Vector2(1f, 1f));   // the content's end: what the child scrolls over
        ImGui.EndChild();
        dl = ImGui.GetWindowDrawList();
        ry = listTop + listH;
        Probe.ListRect = (new Vector2(x0, listTop), new Vector2(x0 + w, listTop + listH));
        Txt_(dl, P(11f), x0 + P(16f), ry + P(8f), Note, _note); Say(_note);
        string? why = _openRefusal ?? (view.LastRefusal.Length > 0 ? view.LastRefusal : null);
        if (why is not null) { dl.AddText(new Vector2(x0 + P(16f), ry + P(26f)), U32(Err), Fa.TriangleExclamation); Txt_(dl, P(12f), x0 + P(36f), ry + P(26f), Txt, why); Say(why); }
        bool canOpen = _sel is not null;
        if (!canOpen) ImGui.BeginDisabled();
        if (PrimaryButton(BriefingButtonId, new Vector2(x0 + w - P(196f), ry + P(44f)), P(180f), P(28f))) OpenBriefing();
        if (!canOpen) ImGui.EndDisabled();
        Probe.OpenBriefingButton = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax()); Say("Open briefing");
    }
}
