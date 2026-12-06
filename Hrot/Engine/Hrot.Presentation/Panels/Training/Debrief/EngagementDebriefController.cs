using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a E9-1…E9-7; mockups T11 / T12 of <c>marksmanship-engagement-lanes.svg</c>) — the ENGAGEMENT debrief body. States: <b>Overview</b> (T11: the verdict box, one CARD per figure —
/// icon, name, outcome chip, the STANDARD figure's FRONT with the hits numbered in firing order, range, hits / rounds, the stopwatch to his first hit, <i>watch</i> — and the indicator line) → <b>Figure(i)</b> (T12: front and back,
/// "Rounds at him" with a seek per row, the timings, <i>Watch from exposure</i>, <i>Back to enemies</i>). A replay is the one-shot <see cref="TakeReplay"/> (a card: his first round − 2 s; a row: its FiredAt − 2 s; from exposure:
/// his ExposedAt; never before the run's start). Owned by the station adapter like the marksmanship controller, so a review leaves its state alone. ⛔ Allocation-free per frame: every text is built once, in <see cref="Load"/>.
/// <c>Begin(run)</c> has no world reader yet (backend's E-1): it loads the empty model.
/// </summary>
public sealed class EngagementDebriefController : IDebriefController
{
    public const string KindName = "engagement";
    public enum View { Overview, Figure }

    /// <summary>A replay starts this long before the round (the aim that led to it).</summary>
    public const double LeadSeconds = 2.0;

    // layout, in pixels from the body's origin (the mockup's own numbers)
    public const float CardW = 154f, CardH = 300f, CardGap = 8f, CardsLeft = 16f, CardsTop = 68f;

    private static uint Abgr(float r, float g, float b, float a = 1f) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));
    private static uint Hex(uint rgb, float a = 1f) => Abgr(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
    // the mockup's colours (scripts/mockup_kit.py C.*)
    private static readonly uint White = Hex(0xFFFFFF), Sub = Hex(0xC8C8D0), Dim = Hex(0x8A8A96), Ink = Hex(0x0F0F0F), CardBg = Hex(0x2B2F38), RowBg = Hex(0x1C1C22), RowSel = Hex(0x2C3A52), HeadCol = Hex(0x9FB7D8), RuleCol = Hex(0x4A4A55),
        Green = Hex(0x5BD06A), Amber = Hex(0xF2C033), Red = Hex(0xE65555), Grey = Hex(0xA0A0AA), Link = Hex(0x6AB0FF), Teal = Hex(0x3EC6B0), BtnFill = Hex(0x23415F), BtnHot = Hex(0x2E5A86),
        NoGoBg = Hex(0x3A1E1E), GoBg = Hex(0x1E3A24), GreyChip = Hex(0x55555F), MarkEdge = Hex(0x000000);
    /// <summary>The stopwatch's colour of meaning (a time = amber, the HUD's table) and the hand's (steadiness = teal).</summary>
    private static readonly uint WatchCol = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("stopwatch")), HandCol = FromRgb(Hrot.UI.Common.Rules.IndicatorIcons.Rgb("hand"));
    private static uint FromRgb(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);
    private static readonly string GStopwatch = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("stopwatch"), GHand = Hrot.UI.Common.Rules.IndicatorIcons.Glyph("hand");
    private static readonly string[] Numbers = BuildNumbers(100);
    private static string[] BuildNumbers(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(CultureInfo.InvariantCulture); return a; }
    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    private EngagementDebrief _model = EngagementDebrief.Empty;
    private IReadOnlyList<DebriefIndicator> _indicators = Array.Empty<DebriefIndicator>();
    /// <summary>The indicators read from the world at <see cref="Begin"/> (E-2's measures, marked by the macro); empty when it has none.</summary>
    public IReadOnlyList<DebriefIndicator> Indicators => _indicators;
    /// <summary>The overview's last line: <c>Indicators: first-round hits 50 % · rounds per enemy down 2.7 · …</c> from <see cref="Indicators"/>, else the model's own.</summary>
    public string IndicatorLine { get; private set; } = "";
    private static string LineOf(IReadOnlyList<DebriefIndicator> inds)
    {
        var sb = new System.Text.StringBuilder("Indicators: ");
        for (int i = 0; i < inds.Count; i++) { if (i > 0) sb.Append(" · "); sb.Append(inds[i].Name).Append(' ').Append(inds[i].ValueText); }
        return sb.ToString();
    }
    private double _runStart;
    private View _view = View.Overview;
    private int _figure, _selectedRow = -1;
    private double? _replay, _seekShotAt;
    private bool _begun;
    private float _scroll;

    // texts, built once at Load
    private string[] _name = Array.Empty<string>(), _chip = Array.Empty<string>(), _range = Array.Empty<string>(), _hits = Array.Empty<string>(), _first = Array.Empty<string>(), _cardId = Array.Empty<string>(), _watchId = Array.Empty<string>();
    private uint[] _chipCol = Array.Empty<uint>();
    private string[][] _rowTime = Array.Empty<string[]>(), _rowId = Array.Empty<string[]>();
    private string[] _figTitle = Array.Empty<string>(), _timings = Array.Empty<string>(), _steady = Array.Empty<string>();
    private const string NoneNote = "No engagement was recorded in this run.";

    // the probe: where each mark was last drawn, and by which map
    private Vector2[][] _markPx = Array.Empty<Vector2[]>();
    private bool[][] _markDrawn = Array.Empty<bool[]>();
    private StandardFigure.FigureMap[] _frontMap = Array.Empty<StandardFigure.FigureMap>(), _backMap = Array.Empty<StandardFigure.FigureMap>();
    private bool[] _mapDrawn = Array.Empty<bool>(), _backDrawn = Array.Empty<bool>();
    /// <summary>The cards' rectangles as last drawn (min, max), for a rail: one height, one y.</summary>
    public (Vector2 Min, Vector2 Max)[] CardRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    /// <summary>The outcome chips' rectangles and fills as last drawn (a card without a chip: both zero).</summary>
    public (Vector2 Min, Vector2 Max)[] ChipRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    public uint[] ChipFill { get; private set; } = Array.Empty<uint>();
    /// <summary>The Figure view's two figure maps (front, back) as last drawn.</summary>
    public StandardFigure.FigureMap FigureFrontMap { get; private set; }
    public StandardFigure.FigureMap FigureBackMap { get; private set; }

    /// <summary>The map the card of figure <paramref name="i"/> drew its FRONT figure with (a rail).</summary>
    public StandardFigure.FigureMap FigureCardMap(int i) => _frontMap[i];
    /// <summary>Every text the controller draws from a built string (a rail asserts them culture-invariant).</summary>
    public System.Collections.Generic.IEnumerable<string> TextsForTest()
    {
        foreach (var t in _name) yield return t; foreach (var t in _chip) yield return t; foreach (var t in _range) yield return t; foreach (var t in _hits) yield return t; foreach (var t in _first) yield return t;
        foreach (var t in _figTitle) yield return t; foreach (var t in _timings) yield return t; foreach (var t in _steady) yield return t; foreach (var row in _rowTime) foreach (var t in row) yield return t;
        yield return _model.SummaryLine; yield return IndicatorLine; yield return _model.VerdictReason; yield return _model.Title;
    }

    public string Kind => KindName;
    public bool ShowsHits => true;
    public View State => _view;
    public int FigureIndex => _figure;
    public EngagementDebrief Model => _model;

    public void Begin(DebriefRun run)
    {
        // no figure reader yet (backend's E-1, §9a E9-7): the empty model; a hand-made model arrives through Load. ⭐ The INDICATORS are real (E-2): read ONCE here through the shared reader (marksmanship's), and the
        // overview's last line lists them; a world with no marked engagement measure keeps the model's own line.
        _indicators = run?.World is { } w ? DebriefIndicators.Read(w, run.Man) : Array.Empty<DebriefIndicator>();
        Load(run?.World is { } world ? EngagementDebrief.FromWorld(world, run.Man, run.RunStartSim, run.Episode) : EngagementDebrief.Empty, run?.RunStartSim ?? 0d);   // ⭐ §24: the figure rows + the decided records, read AFTER the course's stop
    }

    /// <summary>Feeds a model (a rail / the later <c>FromWorld</c>): builds every text once and returns to the Overview.</summary>
    public void Load(EngagementDebrief model, double runStart)
    {
        _model = model ?? EngagementDebrief.Empty; _runStart = runStart;
        IndicatorLine = _indicators.Count > 0 ? LineOf(_indicators) : _model.IndicatorLine; _view = View.Overview; _figure = 0; _selectedRow = -1; _replay = null; _seekShotAt = null; _scroll = 0f; _begun = true;
        var f = _model.Figures; int n = f.Count;
        _name = new string[n]; _chip = new string[n]; _range = new string[n]; _hits = new string[n]; _first = new string[n]; _cardId = new string[n]; _watchId = new string[n]; _chipCol = new uint[n];
        _rowTime = new string[n][]; _rowId = new string[n][]; _figTitle = new string[n]; _timings = new string[n]; _steady = new string[n];
        _markPx = new Vector2[n][]; _markDrawn = new bool[n][]; _frontMap = new StandardFigure.FigureMap[n]; _backMap = new StandardFigure.FigureMap[n]; _mapDrawn = new bool[n]; _backDrawn = new bool[n];
        CardRects = new (Vector2, Vector2)[n]; ChipRects = new (Vector2, Vector2)[n]; ChipFill = new uint[n];
        for (int i = 0; i < n; i++)
        {
            var x = f[i];
            _name[i] = x.Name;
            (_chip[i], _chipCol[i]) = ChipOf(x);
            _range[i] = x.RangeM >= 0f ? Inv($"range {x.RangeM:0} m") : "range —";
            _hits[i] = x.NoShoot ? Inv($"hits {x.Hits}") : Inv($"hits {x.Hits} / {x.Rounds}");
            _first[i] = x.FirstHitAt >= 0d ? Inv($"first hit {x.FirstHitAt - x.ExposedAt:0.0} s") : "first hit —";
            _cardId[i] = Inv($"##eng_card{i}"); _watchId[i] = Inv($"##eng_watch{i}");
            _rowTime[i] = new string[x.Shots.Length]; _rowId[i] = new string[x.Shots.Length];
            for (int k = 0; k < x.Shots.Length; k++) { _rowTime[i][k] = Inv($"{x.Shots[k].FiredAt - x.ExposedAt:0.0} s"); _rowId[i][k] = Inv($"##eng_row{i}_{k}"); }
            _figTitle[i] = x.RangeM < 0f ? (x.Kind is { Length: > 0 } k0 ? Inv($"{x.Name} · {k0}") : x.Name) : (x.Kind is { Length: > 0 } kind ? Inv($"{x.Name} · {kind} · {x.RangeM:0} m") : Inv($"{x.Name} · {x.RangeM:0} m"));
            string t = Inv($"exposed at {x.ExposedAt - runStart:0.0} s");
            if (x.Shots.Length > 0) t += Inv($" · first shot {x.FirstShotAt - x.ExposedAt:0.0} s");
            if (x.Outcome == EngagementOutcome.Down) t += Inv($" · down at {x.LastHitAt - x.ExposedAt:0.0} s");
            _timings[i] = t;
            _steady[i] = x.Shots.Length > 0 && x.Shots[0].Steadiness >= 0f ? Inv($"steadiness before shot 1: {x.Shots[0].Steadiness:0.0} mil") : "";
            _markPx[i] = new Vector2[x.Marks.Length]; _markDrawn[i] = new bool[x.Marks.Length];
        }
        Sync();
    }

    private static (string Text, uint Col) ChipOf(EngagementFigure x) => x.NoShoot
        ? ("no-shoot", x.Hits > 0 ? Red : GreyChip)
        : x.Outcome switch { EngagementOutcome.Down => ("down", Green), EngagementOutcome.Hit => ("hit", Amber), _ => ("", 0u) };

    public double? TakeReplay() { var r = _replay; _replay = null; return r; }

    public DebriefSummary Summary()
    {
        if (!_begun) return DebriefSummary.None;
        var sum = _model.Summarise(StateName());
        var figs = sum.Figures!;
        for (int i = 0; i < figs.Length; i++)
        {
            float worst = -1f; var f = _model.Figures[i];
            for (int m = 0; m < f.Marks.Length; m++)
            {
                if (!_markDrawn[i][m]) continue;
                // the INDEPENDENT mapping: StandardFigure.Place, through the transform the figure of that view was drawn with
                var (back, pt) = StandardFigure.Place(f.Marks[m].Part, f.Marks[m].Local, f.Marks[m].Face);
                var map = back ? _backMap[i] : _frontMap[i];
                var e = map.ToPx(pt);
                worst = MathF.Max(worst, MathF.Max(MathF.Abs(e.X - _markPx[i][m].X), MathF.Abs(e.Y - _markPx[i][m].Y)));
            }
            figs[i] = figs[i] with { MarkErrorPx = worst };
        }
        sum = sum with { Kind = KindName, OpenFigure = _view == View.Figure ? _figure + 1 : null };
        return _seekShotAt is { } ssa ? sum with { SeekShotAt = ssa } : sum;
    }
    private string StateName() => _view == View.Overview ? "overview" : "figure";

    // ── navigation (public: a rail / the cue drive the same transitions the clicks do) ──
    public void OpenFigure(int i) { if (i < 0 || i >= _model.Figures.Count) return; _figure = i; _view = View.Figure; _selectedRow = -1; Sync(); }
    public void ToOverview() { _view = View.Overview; Sync(); }
    /// <summary>A card's <i>watch</i>: his first round − 2 s (never before the run's start); nothing when he was never fired at.</summary>
    public void WatchCard(int i) { if (i >= 0 && i < _model.Figures.Count && _model.Figures[i].Shots.Length > 0) { _seekShotAt = _model.Figures[i].FirstShotAt; _replay = Lead(_seekShotAt.Value); } }
    /// <summary>A round's row: that round's FiredAt − 2 s.</summary>
    public void SeekRow(int k)
    {
        if (_view != View.Figure) return;
        var shots = _model.Figures[_figure].Shots; if (k < 0 || k >= shots.Length) return;
        _selectedRow = k; _seekShotAt = shots[k].FiredAt; _replay = Lead(shots[k].FiredAt);
    }
    /// <summary><i>Watch from exposure</i>: his ExposedAt (never before the run's start).</summary>
    public void WatchFromExposure() { if (_view == View.Figure) _replay = Math.Max(_runStart, _model.Figures[_figure].ExposedAt); }
    private double Lead(double at) => Math.Max(_runStart, at - LeadSeconds);
    private void Sync() { for (int i = 0; i < _markDrawn.Length; i++) Array.Clear(_markDrawn[i]); }

    // ── drawing ──
    public void Draw(Vector2 size)
    {
        var o = ImGui.GetCursorScreenPos();
        var dl = ImGui.GetWindowDrawList();
        if (_model.Figures.Count == 0) { dl.AddText(ImGui.GetFont(), 13f, o + new Vector2(4f, 6f), Sub, NoneNote); return; }
        if (_view == View.Overview) DrawOverview(dl, o, size); else DrawFigure(dl, o, size);
    }

    /// <summary>A hit mark: a dot with its number (red on a no-shoot figure, white on an enemy).</summary>
    private static void DrawMark(ImDrawListPtr dl, ImFontPtr font, Vector2 at, float r, bool noShoot, int order)
    {
        dl.AddCircleFilled(at, r, noShoot ? Red : White); dl.AddCircle(at, r, MarkEdge, 0, 1f);
        dl.AddText(font, 10f, at + new Vector2(r + 1.5f, -r - 7f), White, Numbers[Math.Min(order, 99)]);
    }

    private void DrawMarks(ImDrawListPtr dl, ImFontPtr font, int fi, bool back, StandardFigure.FigureMap map, float r)
    {
        var f = _model.Figures[fi];
        for (int m = 0; m < f.Marks.Length; m++)
        {
            var mk = f.Marks[m];
            var (isBack, pt) = StandardFigure.Place(mk.Part, mk.Local, mk.Face);
            if (isBack != back) continue;
            var px = map.ToPx(pt);
            _markPx[fi][m] = px; _markDrawn[fi][m] = true;
            DrawMark(dl, font, px, r, f.NoShoot, mk.Order);
        }
    }

    private void DrawOverview(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont();
        // the verdict box (a no-shoot failure first) and the headline
        var vb0 = o + new Vector2(16f, 10f);
        dl.AddRectFilled(vb0, vb0 + new Vector2(200f, 44f), _model.NoGo ? NoGoBg : GoBg, 5f);
        dl.AddText(font, 16f, vb0 + new Vector2(10f, 13f), _model.NoGo ? Red : Green, _model.NoGo ? Fa.CircleXmark : Fa.CircleCheck);
        dl.AddText(font, 16f, vb0 + new Vector2(38f, 3f), _model.NoGo ? Red : Green, _model.VerdictWord);
        dl.AddText(font, 10.5f, vb0 + new Vector2(38f, 24f), Sub, _model.VerdictReason);
        if (_model.Title.Length > 0) dl.AddText(font, 12.5f, o + new Vector2(232f, 14f), White, _model.Title);
        dl.AddText(font, 11.5f, o + new Vector2(232f, 32f), Sub, _model.SummaryLine);

        // the strip of cards, scrolled by the wheel when there are more than fit
        int n = _model.Figures.Count;
        float stripW = MathF.Max(CardW, size.X - 2f * CardsLeft), total = n * (CardW + CardGap) - CardGap;
        var strip0 = o + new Vector2(CardsLeft, CardsTop); var strip1 = strip0 + new Vector2(stripW, CardH);
        var io = ImGui.GetIO();
        if (total > stripW && io.MousePos.X >= strip0.X && io.MousePos.X <= strip1.X && io.MousePos.Y >= strip0.Y && io.MousePos.Y <= strip1.Y && io.MouseWheel != 0f && ImGui.IsWindowHovered())
            _scroll = Math.Clamp(_scroll - io.MouseWheel * 60f, 0f, total - stripW);
        dl.PushClipRect(strip0, strip1, true);
        for (int i = 0; i < n; i++)
        {
            float x = strip0.X + i * (CardW + CardGap) - _scroll;
            if (x + CardW < strip0.X || x > strip1.X) { CardRects[i] = default; continue; }
            DrawCard(dl, font, i, new Vector2(x, strip0.Y));
        }
        dl.PopClipRect();
        dl.AddText(font, 11f, o + new Vector2(CardsLeft, CardsTop + CardH + 12f), Sub, IndicatorLine);
    }

    private void DrawCard(ImDrawListPtr dl, ImFontPtr font, int i, Vector2 p)
    {
        var f = _model.Figures[i];
        var p1 = p + new Vector2(CardW, CardH);
        CardRects[i] = (p, p1);
        dl.AddRectFilled(p, p1, CardBg, 5f);
        if (f.NoShoot && f.Hits > 0) dl.AddRect(p, p1, Red, 5f, ImDrawFlags.None, 1.6f);
        dl.AddText(font, 12.5f, p + new Vector2(10f, 8f), f.NoShoot ? Green : Red, Fa.User);
        dl.AddText(font, 12.5f, p + new Vector2(30f, 8f), White, _name[i]);
        if (_chip[i].Length > 0)
        {
            float tw = font.CalcTextSizeA(11f, float.MaxValue, 0f, _chip[i]).X, cw = tw + 18f;
            var c0 = p + new Vector2(CardW - 8f - cw, 9f); var c1 = c0 + new Vector2(cw, 17f);
            dl.AddRectFilled(c0, c1, _chipCol[i], 8f);
            dl.AddText(font, 11f, new Vector2(c0.X + 9f, c0.Y + 2f), Ink, _chip[i]);
            ChipRects[i] = (c0, c1); ChipFill[i] = _chipCol[i];
        }
        else { ChipRects[i] = default; ChipFill[i] = 0u; }
        // the standard figure, FRONT, with the marks of the front view numbered in firing order
        var map = StandardFigure.Draw(dl, p + new Vector2(27f, 36f), p + new Vector2(127f, 193f), back: false);
        _frontMap[i] = map; _mapDrawn[i] = true;
        DrawMarks(dl, font, i, back: false, map, 3.6f);
        float lw = font.CalcTextSizeA(10f, float.MaxValue, 0f, "front").X;
        dl.AddText(font, 10f, new Vector2(p.X + CardW * 0.5f - lw * 0.5f, p.Y + 198f), Dim, "front");
        dl.AddText(font, 11f, p + new Vector2(10f, 224f), Sub, _range[i]);
        float hw = font.CalcTextSizeA(11f, float.MaxValue, 0f, _hits[i]).X;
        dl.AddText(font, 11f, new Vector2(p.X + CardW - 10f - hw, p.Y + 224f), Sub, _hits[i]);
        dl.AddText(font, 11f, p + new Vector2(10f, 244f), WatchCol, GStopwatch);
        dl.AddText(font, 11f, p + new Vector2(26f, 244f), Sub, _first[i]);
        dl.AddText(font, 11f, p + new Vector2(10f, 268f), Teal, Fa.Video);
        dl.AddText(font, 11f, p + new Vector2(28f, 268f), Link, "watch");
        // the clicks: the card (everything above the watch row) opens its figure; the watch row replays
        ImGui.SetCursorScreenPos(p);
        if (ImGui.InvisibleButton(_cardId[i], new Vector2(CardW, 258f))) OpenFigure(i);
        ImGui.SetCursorScreenPos(p + new Vector2(0f, 260f));
        if (ImGui.InvisibleButton(_watchId[i], new Vector2(CardW, 34f))) WatchCard(i);
    }

    private void DrawFigure(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont();
        var f = _model.Figures[_figure]; int fi = _figure;
        dl.AddText(font, 14f, o + new Vector2(16f, 12f), f.NoShoot ? Green : Red, Fa.User);
        dl.AddText(font, 14f, o + new Vector2(38f, 12f), White, _figTitle[fi]);
        if (_chip[fi].Length > 0)
        {
            float tw = font.CalcTextSizeA(14f, float.MaxValue, 0f, _figTitle[fi]).X, cw = font.CalcTextSizeA(11f, float.MaxValue, 0f, _chip[fi]).X + 18f;
            var c0 = o + new Vector2(38f + tw + 14f, 11f); var c1 = c0 + new Vector2(cw, 17f);
            dl.AddRectFilled(c0, c1, _chipCol[fi], 8f);
            dl.AddText(font, 11f, new Vector2(c0.X + 9f, c0.Y + 2f), Ink, _chip[fi]);
        }
        // the figure, FRONT and BACK
        var fm = StandardFigure.Draw(dl, o + new Vector2(10f, 78f), o + new Vector2(170f, 335f), back: false);
        var bm = StandardFigure.Draw(dl, o + new Vector2(170f, 78f), o + new Vector2(330f, 335f), back: true);
        _frontMap[fi] = fm; _backMap[fi] = bm; _mapDrawn[fi] = true; _backDrawn[fi] = true; FigureFrontMap = fm; FigureBackMap = bm;
        DrawMarks(dl, font, fi, back: false, fm, 4.2f); DrawMarks(dl, font, fi, back: true, bm, 4.2f);
        float w1 = font.CalcTextSizeA(10f, float.MaxValue, 0f, "front").X, w2 = font.CalcTextSizeA(10f, float.MaxValue, 0f, "back").X;
        dl.AddText(font, 10f, new Vector2(o.X + 90f - w1 * 0.5f, o.Y + 350f), Dim, "front");
        dl.AddText(font, 10f, new Vector2(o.X + 250f - w2 * 0.5f, o.Y + 350f), Dim, "back");

        // Rounds at him
        float rx = o.X + 350f;
        dl.AddText(font, 13f, new Vector2(rx, o.Y + 68f), HeadCol, "Rounds at him");
        float hw = font.CalcTextSizeA(13f, float.MaxValue, 0f, "Rounds at him").X;
        dl.AddLine(new Vector2(rx + hw + 8f, o.Y + 78f), new Vector2(rx + 314f, o.Y + 78f), RuleCol, 1f);
        for (int k = 0; k < f.Shots.Length; k++)
        {
            float ry = o.Y + 96f + k * 30f;
            var r0 = new Vector2(rx, ry); var r1 = r0 + new Vector2(314f, 26f);
            ImGui.SetCursorScreenPos(r0);
            bool click = ImGui.InvisibleButton(_rowId[fi][k], new Vector2(314f, 26f));
            bool hot = ImGui.IsItemHovered();
            dl.AddRectFilled(r0, r1, k == _selectedRow || hot ? RowSel : RowBg, 3f);
            var s = f.Shots[k];
            dl.AddText(font, 12f, new Vector2(rx + 10f, ry + 5f), Amber, Numbers[Math.Min(s.Order, 99)]);
            dl.AddText(font, 11.5f, new Vector2(rx + 30f, ry + 6f), Sub, _rowTime[fi][k]);
            dl.AddText(font, 11.5f, new Vector2(rx + 80f, ry + 6f), White, s.Where);
            dl.AddText(font, 11.5f, new Vector2(rx + 260f, ry + 6f), s.Hit ? Green : Grey, s.Hit ? "hit" : "miss");
            dl.AddText(font, 11.5f, new Vector2(rx + 292f, ry + 6f), Teal, Fa.Video);   // the seek (DAR) icon
            if (click) SeekRow(k);
        }
        // Timings
        float ty = o.Y + 236f;
        dl.AddText(font, 13f, new Vector2(rx, ty), HeadCol, "Timings");
        float tw2 = font.CalcTextSizeA(13f, float.MaxValue, 0f, "Timings").X;
        dl.AddLine(new Vector2(rx + tw2 + 8f, ty + 10f), new Vector2(rx + 314f, ty + 10f), RuleCol, 1f);
        dl.AddText(font, 11.5f, new Vector2(rx + 10f, ty + 24f), Sub, _timings[fi]);
        if (_steady[fi].Length > 0)
        {
            dl.AddText(font, 11.5f, new Vector2(rx + 10f, ty + 46f), HandCol, GHand);
            dl.AddText(font, 11.5f, new Vector2(rx + 30f, ty + 46f), Sub, _steady[fi]);
        }
        // the buttons
        if (Button(dl, font, new Vector2(rx, o.Y + 408f), new Vector2(150f, 28f), Fa.Video, "Watch from exposure", "##eng_exposure")) WatchFromExposure();
        if (Button(dl, font, new Vector2(rx + 160f, o.Y + 408f), new Vector2(150f, 28f), Fa.ArrowRight, "Back to enemies", "##eng_back")) ToOverview();
    }

    private static bool Button(ImDrawListPtr dl, ImFontPtr font, Vector2 p, Vector2 size, string glyph, string text, string id)
    {
        ImGui.SetCursorScreenPos(p);
        bool click = ImGui.InvisibleButton(id, size);
        dl.AddRectFilled(p, p + size, ImGui.IsItemHovered() ? BtnHot : BtnFill, 4f);
        float tw = font.CalcTextSizeA(13f, float.MaxValue, 0f, text).X, total = 20f + tw;
        float x = p.X + (size.X - total) * 0.5f;
        dl.AddText(font, 13f, new Vector2(x, p.Y + 6f), Teal, glyph);
        dl.AddText(font, 13f, new Vector2(x + 20f, p.Y + 6f), White, text);
        return click;
    }
}
