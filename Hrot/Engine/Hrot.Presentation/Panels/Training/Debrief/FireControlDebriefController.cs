using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐⭐ CE-4825 FC-S2 (DESIGN_Fire_Control_Training §7 / §7a F7-1…F7-7; mockup <c>mockups/fire-control-debrief.svg</c> F1 / F2) — the FIRE-CONTROL debrief body. States: <b>Page</b> (F1: the verdict box, the indicator table, the RANGE MAP — a top view
/// with range bands, the firing point and every shot where the target was —, a CARD per target, the TIMELINE — a lane per target with its exposure windows and bursts, the stoppage band) → <b>Target(i)</b> (F2: the target's outline with each hit and
/// miss at <c>FaceX / FaceY</c> on its plane, the tracking chart against the pass band, the burst table, <i>Replay this target</i>, Back). A replay is the one-shot <see cref="TakeReplay"/> (a card / a burst row / a timeline click ⇒ its time − 2 s;
/// never before the run's start). Owned by the station adapter like the engagement controller. ⛔ Allocation-free per frame: every text is built once, in <see cref="Load"/>; no LINQ on the draw path.
/// ⚠ Interim (F7-4 / F7-7): no path line on the map, the kind / size of a target from the records, misses labelled over / short / left / right (see <see cref="FireControlDebrief"/>); the station frame's own buttons (Repeat, Watch replay, Next) are the
/// frame's, not drawn here, and the procedure band waits for the console courses (the indicator table carries <i>Procedure order</i>).
/// </summary>
public sealed class FireControlDebriefController : IDebriefController
{
    public const string KindName = "firecontrol";
    public enum View { Page, Target }

    /// <summary>A replay starts this long before the moment (the aim that led to it).</summary>
    public const double LeadSeconds = 2.0;

    /// <summary>The TrackingError measure's default target (mrad): the chart's pass band.</summary>
    public const float PassBandMrad = 15f;

    // layout in pixels from the body's origin (the mockup's own numbers; its screen origin is the body's)
    public const float BodyW = 960f, CardW = 128f, CardH = 150f, CardGap = 6f, CardsLeft = 16f, CardsTop = 452f;
    public const float MapX = 370f, MapY = 98f, MapW = 574f, MapH = 320f;
    public const float LaneX = 56f, LaneW = 888f, LaneH = 22f, LaneTop = 648f;

    private static uint Abgr(float r, float g, float b, float a = 1f) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));
    private static uint Hex(uint rgb, float a = 1f) => Abgr(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
    private static uint FromRgb(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);
    private static readonly uint White = Hex(0xFFFFFF), Sub = Hex(0xC8C8D0), Dim = Hex(0x8A8A96), Ink = Hex(0x0F0F0F), CardBg = Hex(0x1A1A20), RowBg = Hex(0x1C1C22), RowSel = Hex(0x2C3A52), HeadCol = Hex(0x9FB7D8), RuleCol = Hex(0x3A3A46),
        Green = Hex(0x5BD06A), Amber = Hex(0xF2C033), Red = Hex(0xE65555), Grey = Hex(0xA0A0AA), Teal = Hex(0x3EC6B0), Link = Hex(0x6AB0FF), BtnFill = Hex(0x23415F), BtnHot = Hex(0x2E5A86), NoGoBg = Hex(0x3A1E1E), GoBg = Hex(0x1E3A24),
        MapBg = Hex(0x2E3A26), MapEdge = Hex(0x3A3A46), BandCol = Hex(0x4A5A3E), BandText = Hex(0x9AAA8A), LaneBg = Hex(0x16161B), BarBg = Hex(0x26262E), Hull = Hex(0x2A2A32), Wheel = Hex(0x1A1A20), Edge = Hex(0x000000),
        Building = Hex(0x55555F), ChartBg = Hex(0x16161B), HdrBg = Hex(0x2B2F38);
    // a target's colour by index (the mockup's TCOL: blue, blue, teal, teal, orange, violet, grey)
    private static readonly uint[] Palette = { Hex(0x6AB0FF), Hex(0x6AB0FF), Hex(0x3EC6B0), Hex(0x3EC6B0), Hex(0xE8943A), Hex(0xA78BFA), Hex(0x8A8A96), Hex(0xF2C033) };
    private static readonly string[] Numbers = BuildNumbers(100);
    private static string[] BuildNumbers(int n) { var a = new string[n]; for (int i = 0; i < n; i++) a[i] = i.ToString(CultureInfo.InvariantCulture); return a; }
    private static readonly float[] Cols = { 16f, 40f, 100f, 160f, 220f, 290f };
    private static readonly string[] Heads = { "#", "time", "rounds", "range", "aim error", "result" };
    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);
    private static uint Ramp(float t)   // green → orange → red as the share used grows
    {
        t = Math.Clamp(t, 0f, 1f);
        return t < 0.5f ? Mix(0x5BD06A, 0xE8943A, t * 2f) : Mix(0xE8943A, 0xE65555, (t - 0.5f) * 2f);
    }
    private static uint Mix(uint a, uint b, float k)
    {
        float Ch(int sh) => (((a >> sh) & 0xFF) + ((((b >> sh) & 0xFF)) - ((a >> sh) & 0xFF)) * k) / 255f;
        return Abgr(Ch(16), Ch(8), Ch(0));
    }

    private FireControlDebrief _model = FireControlDebrief.Empty;
    private IReadOnlyList<DebriefIndicator> _indicators = Array.Empty<DebriefIndicator>();
    private MalfunctionCards _stoppage = new();
    public IReadOnlyList<DebriefIndicator> Indicators => _indicators;
    private double _runStart;
    private View _view = View.Page;
    private int _target = -1, _selectedBurst = -1;
    private double? _replay, _seekAt;
    private bool _begun;
    private float _scroll;

    // texts, built once at Load
    private string _engaged = "", _endClock = "", _headline = "", _title = "", _reason = "", _totals = "", _noRounds = "", _rangeNote = "";
    private string[] _name = Array.Empty<string>(), _cardSub = Array.Empty<string>(), _cardSub2 = Array.Empty<string>(), _hits = Array.Empty<string>(), _ttfh = Array.Empty<string>(), _expo = Array.Empty<string>(), _cardId = Array.Empty<string>(), _watchId = Array.Empty<string>(),
        _laneId = Array.Empty<string>(), _head2 = Array.Empty<string>(), _planeNote = Array.Empty<string>(), _missNote = Array.Empty<string>(), _expoNote = Array.Empty<string>(), _trackNote = Array.Empty<string>();
    private string[][] _burstTxt = Array.Empty<string[]>(), _burstId = Array.Empty<string[]>(), _shotLabel = Array.Empty<string[]>();
    private string[] _bandLabel = Array.Empty<string>(), _chartA = Array.Empty<string>(), _chartB = Array.Empty<string>();
    private double[] _ta = Array.Empty<double>(), _tb = Array.Empty<double>(); private float[] _ymax = Array.Empty<float>();
    private string[] _yTick1 = Array.Empty<string>(), _yTick2 = Array.Empty<string>(); private string[][] _bandTxt = Array.Empty<string[]>(); private static readonly string PassText = Inv($"pass \u2264 {PassBandMrad:0}");
    private string[] _indicatorText = Array.Empty<string>();

    // the range map's geometry, built once (metres along / across the firing line)
    private float[] _badgeF = Array.Empty<float>(), _badgeL = Array.Empty<float>(); private bool[] _badgeOn = Array.Empty<bool>();
    private float[][] _shotF = Array.Empty<float[]>(), _shotL = Array.Empty<float[]>();
    private float[][] _pathF = Array.Empty<float[]>(), _pathL = Array.Empty<float[]>(); private bool[][] _pathSolid = Array.Empty<bool[]>();
    private float _mapScale = 1f, _bandStep = 100f; private int _bandCount;
    private Vector2[] _poly = new Vector2[1];

    // probes: where things were last drawn (a rail reads them)
    public (Vector2 Min, Vector2 Max)[] CardRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    /// <summary>The card's exposure bar as last drawn (a no-shoot card has none: default).</summary>
    public (Vector2 Min, Vector2 Max)[] CardBarRect { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    public (Vector2 Min, Vector2 Max)[] LaneRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    public (Vector2 Min, Vector2 Max) RangeMapRect { get; private set; }
    public (Vector2 Min, Vector2 Max) ChartRect { get; private set; }
    public (Vector2 Min, Vector2 Max)[] BurstRowRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    /// <summary>The Target view's outline map as last drawn (plane metres → pixels) and its drawn mark positions.</summary>
    public VehicleOutline.OutlineMap OutlineMap { get; private set; }
    public Vector2[] OutlineMarkPx { get; private set; } = Array.Empty<Vector2>();
    public int OutlineMarksDrawn { get; private set; }
    public Vector2[] BadgePx { get; private set; } = Array.Empty<Vector2>();
    /// <summary>The indicator table's columns as last drawn (a rail): the target text's right edge (one x), the ✓ / ✗ colour and its position.</summary>
    public float[] IndicatorTargetRight { get; private set; } = Array.Empty<float>();
    public uint[] IndicatorMetColour { get; private set; } = Array.Empty<uint>();
    public Vector2[] IndicatorMetPx { get; private set; } = Array.Empty<Vector2>();
    public Vector2 FiringPointPx { get; private set; }
    public float MapScale => _mapScale;
    /// <summary>The range map's pixel of shot <paramref name="k"/> of target <paramref name="i"/> (what the map draws it at), for a rail.</summary>
    public Vector2 ShotMapPx(int i, int k) => FiringPointPx0 + new Vector2(_shotL[i][k] * _mapScale, -_shotF[i][k] * _mapScale);
    private Vector2 FiringPointPx0;
    /// <summary>The range map's pixel of path sample <paramref name="k"/> of target <paramref name="i"/> (what the map draws it at), for a rail.</summary>
    public Vector2 PathMapPx(int i, int k) => FiringPointPx0 + new Vector2(_pathL[i][k] * _mapScale, -_pathF[i][k] * _mapScale);
    /// <summary>Whether the path segment <paramref name="k"/> → k+1 of target <paramref name="i"/> is drawn solid (the target was exposed at its midpoint in time) or dotted (hidden).</summary>
    public bool PathSegmentSolid(int i, int k) => _pathSolid[i][k];
    public int PathSamples(int i) => _pathF[i].Length;

    public string Kind => KindName;
    public bool ShowsHits => true;
    public View State => _view;
    public int TargetIndex => _target;
    public FireControlDebrief Model => _model;

    public System.Collections.Generic.IEnumerable<string> TextsForTest()
    {
        foreach (var t in _name) yield return t; foreach (var t in _cardSub) yield return t; foreach (var t in _hits) yield return t; foreach (var t in _ttfh) yield return t; foreach (var t in _expo) yield return t;
        foreach (var t in _head2) yield return t; foreach (var t in _planeNote) yield return t; foreach (var t in _missNote) yield return t; foreach (var t in _expoNote) yield return t; foreach (var t in _trackNote) yield return t;
        foreach (var t in _bandLabel) yield return t; foreach (var t in _indicatorText) yield return t;
        foreach (var row in _burstTxt) foreach (var t in row) yield return t;
        yield return _engaged; yield return _endClock; yield return _headline; yield return _title; yield return _reason; yield return _totals; yield return _rangeNote;
    }

    public void Begin(DebriefRun run)
    {
        _indicators = run?.World is { } w ? DebriefIndicators.Read(w, run.Man) : Array.Empty<DebriefIndicator>();
        _stoppage = new MalfunctionCards();
        if (run?.World is { } sw) _stoppage.Begin(sw, run.Man, run.RunStartSim);
        Load(run?.World is { } world ? FireControlDebrief.FromWorld(world, run.Man, run.RunStartSim, run.Episode) : FireControlDebrief.Empty, run?.RunStartSim ?? 0d);
    }

    /// <summary>Feeds a model (a rail / <see cref="Begin"/>): builds every text and the map's geometry once and returns to the Page.</summary>
    public void Load(FireControlDebrief model, double runStart)
    {
        _model = model ?? FireControlDebrief.Empty; _runStart = runStart; _view = View.Page; _target = -1; _selectedBurst = -1; _replay = null; _seekAt = null; _scroll = 0f; _begun = true;
        var eng = _model.Engagement; var ts = _model.Targets; int n = ts.Count;
        _title = eng.Title; _reason = eng.VerdictReason; _headline = eng.SummaryLine;
        var tot = new System.Text.StringBuilder();
        if (_model.RoundsPerBurst >= 0f) tot.Append(Inv($"rounds per burst {_model.RoundsPerBurst:0.0}"));
        if (_model.ExposureUsedMean >= 0f) { if (tot.Length > 0) tot.Append(" · "); tot.Append(Inv($"exposure used {_model.ExposureUsedMean * 100f:0} %")); }
        if (_model.TrackMeanMrad >= 0f) { if (tot.Length > 0) tot.Append(" · "); tot.Append(Inv($"tracking {_model.TrackMeanMrad:0.0} mrad")); }
        _totals = tot.ToString();
        _indicatorText = new string[_indicators.Count];
        for (int i = 0; i < _indicators.Count; i++) _indicatorText[i] = _indicators[i].Name;
        IndicatorTargetRight = new float[_indicators.Count]; IndicatorMetColour = new uint[_indicators.Count]; IndicatorMetPx = new Vector2[_indicators.Count];
        int engaged = 0, enemies = 0; foreach (var t in ts) if (!t.Card.NoShoot) { enemies++; if (t.Card.Rounds > 0) engaged++; }
        _engaged = Inv($"{engaged} of {enemies} targets engaged"); _endClock = MalfunctionCards.Clock(Math.Max(0d, _model.End - runStart));
        _noRounds = "No round was fired in this run.";
        _rangeNote = "path: solid while the target was exposed, dotted while hidden";

        _name = new string[n]; _cardSub = new string[n]; _cardSub2 = new string[n]; _hits = new string[n]; _ttfh = new string[n]; _expo = new string[n]; _cardId = new string[n]; _watchId = new string[n]; _laneId = new string[n]; _head2 = new string[n];
        _chartA = new string[n]; _chartB = new string[n]; _ta = new double[n]; _tb = new double[n]; _ymax = new float[n]; _yTick1 = new string[n]; _yTick2 = new string[n]; _bandTxt = new string[n][];
        _planeNote = new string[n]; _missNote = new string[n]; _expoNote = new string[n]; _trackNote = new string[n];
        _burstTxt = new string[n][]; _burstId = new string[n][]; _shotLabel = new string[n][];
        CardRects = new (Vector2, Vector2)[n]; CardBarRect = new (Vector2, Vector2)[n]; LaneRects = new (Vector2, Vector2)[n]; BadgePx = new Vector2[n];
        int maxPoly = 2;
        for (int i = 0; i < n; i++)
        {
            var t = ts[i]; var c = t.Card;
            _name[i] = c.Name; _cardId[i] = Inv($"##fc_card{i}"); _watchId[i] = Inv($"##fc_watch{i}"); _laneId[i] = Inv($"##fc_lane{i}");
            string kind = c.NoShoot ? (t.Kind == FcKind.Vehicle ? "No-fire vehicle" : "No-fire target") : t.Kind switch { FcKind.Vehicle => "Vehicle", FcKind.Man => "Man", _ => "Target" };
            _cardSub[i] = c.RangeM >= 0f ? Inv($"{kind} · {c.RangeM:0} m") : kind;
            _cardSub2[i] = t.Windows.Length > 1 ? Inv($"{t.Windows.Length} windows") : "";
            _hits[i] = c.NoShoot ? Inv($"hits {c.Hits}") : c.Rounds > 0 ? Inv($"hits {c.Hits} / {c.Rounds}") : "0 rounds";
            _ttfh[i] = c.FirstHitAt >= 0d ? Inv($"{c.FirstHitAt - c.ExposedAt:0.0} s") : "—";
            _expo[i] = c.NoShoot ? "exposure used —" : t.ExposureUsed >= 0f ? Inv($"exposure used {t.ExposureUsed * 100f:0} %") : "";
            _head2[i] = c.RangeM >= 0f ? Inv($"{c.Name} · {kind} · {c.RangeM:0} m") : Inv($"{c.Name} · {kind}");
            _planeNote[i] = t.SizeKnown ? Inv($"plane {t.PlaneW:0.0} × {t.PlaneH:0.0} m") : "plane size unknown (default box)";
            // the misses by label, once
            var seen = new List<(string L, int N)>();
            foreach (var s in t.Shots) if (!s.Hit) { int k = seen.FindIndex(x => x.L == s.Label); if (k < 0) seen.Add((s.Label, 1)); else seen[k] = (s.Label, seen[k].N + 1); }
            var sb = new System.Text.StringBuilder();
            foreach (var (l, cnt) in seen) { if (sb.Length > 0) sb.Append(" · "); sb.Append(l).Append(cnt > 1 ? Inv($" ×{cnt}") : ""); }
            _missNote[i] = sb.Length > 0 ? sb.ToString() : "no miss";
            double firstWin = t.Windows.Length > 0 ? t.Windows[0].From : c.ExposedAt;
            _expoNote[i] = t.Windows.Length == 0 ? "no exposure window recorded"
                : t.ExposureUsed >= 0f ? Inv($"{t.Windows.Length} exposure window(s) · {t.ExposureUsed * 100f:0} % used before the hit (mean of the closed ones)") : Inv($"{t.Windows.Length} exposure window(s) · none closed yet");
            _trackNote[i] = t.Track.Length > 0 ? Inv($"mean {t.TrackMeanMrad:0.0} mrad over {t.Track.Length} samples (pass ≤ {PassBandMrad:0} mrad)") : "no tracking sampled";
            _burstTxt[i] = new string[t.Bursts.Length * 6]; _burstId[i] = new string[t.Bursts.Length];
            for (int k = 0; k < t.Bursts.Length; k++)
            {
                var b = t.Bursts[k]; int o6 = k * 6;
                _burstTxt[i][o6] = Numbers[Math.Min(k + 1, 99)]; _burstTxt[i][o6 + 1] = Inv($"{b.At - firstWin:0.0} s"); _burstTxt[i][o6 + 2] = Numbers[Math.Min(b.Rounds, 99)];
                _burstTxt[i][o6 + 3] = b.RangeM >= 0f ? Inv($"{b.RangeM:0} m") : "—"; _burstTxt[i][o6 + 4] = b.AimErrMrad >= 0f ? Inv($"{b.AimErrMrad:0.0}") : "—";
                _burstTxt[i][o6 + 5] = b.Hits > 0 ? Inv($"{b.Hits} hit(s)") : FirstMissLabel(t, k);
                _burstId[i][k] = Inv($"##fc_burst{i}_{k}");
            }
            _shotLabel[i] = new string[t.Shots.Length];
            for (int k = 0; k < t.Shots.Length; k++) _shotLabel[i][k] = t.Shots[k].Label;
            if (t.Track.Length > 0)
            {
                double ta = t.Track[0].At, tb = Math.Max(ta + 1d, t.Track[^1].At);
                foreach (var b in t.Bursts) { ta = Math.Min(ta, b.At); tb = Math.Max(tb, b.End); }
                _ta[i] = ta; _tb[i] = tb; _chartA[i] = Inv($"first sight {ta - runStart:0.0} s"); _chartB[i] = Inv($"{tb - runStart:0.0} s");
                float ymax = PassBandMrad * 1.6f; foreach (var smp in t.Track) ymax = MathF.Max(ymax, smp.Mrad * 1.15f);
                ymax = MathF.Ceiling(ymax / 5f) * 5f; _ymax[i] = ymax; _yTick1[i] = Inv($"{ymax * 0.5f:0}"); _yTick2[i] = Inv($"{ymax:0}");
                _bandTxt[i] = new string[t.Bursts.Length]; for (int k = 0; k < t.Bursts.Length; k++) _bandTxt[i][k] = Inv($"burst {k + 1}");
            }
            maxPoly = Math.Max(maxPoly, t.Track.Length);
        }
        _poly = new Vector2[maxPoly];
        BurstRowRects = Array.Empty<(Vector2, Vector2)>();
        OutlineMarkPx = Array.Empty<Vector2>();
        BuildMap();
    }

    private static string FirstMissLabel(FireControlTarget t, int burst)
    {
        foreach (var s in t.Shots) if (s.BurstIndex == burst) return s.Label;
        return "miss";
    }

    /// <summary>The map's geometry: the firing line (firing point → the targets' centroid), each badge and shot as metres along / across it, the scale that fits, and the range bands.</summary>
    private void BuildMap()
    {
        var ts = _model.Targets; int n = ts.Count;
        _badgeF = new float[n]; _badgeL = new float[n]; _badgeOn = new bool[n]; _shotF = new float[n][]; _shotL = new float[n][]; _pathF = new float[n][]; _pathL = new float[n][]; _pathSolid = new bool[n][];
        var fp = _model.FiringPoint; Vector2 dir = new(0f, 1f);
        if (_model.HasFiringPoint)
        {
            Vector2 sum = default; int cnt = 0;
            foreach (var t in ts) if (t.HasPosition) { sum += new Vector2(t.Position.X - fp.X, t.Position.Y - fp.Y); cnt++; }
            if (cnt > 0 && (sum / cnt).LengthSquared() > 1e-6f) dir = Vector2.Normalize(sum / cnt);
        }
        var right = new Vector2(dir.Y, -dir.X);
        float maxF = 10f, maxL = 5f;
        for (int i = 0; i < n; i++)
        {
            var t = ts[i]; _shotF[i] = new float[t.Shots.Length]; _shotL[i] = new float[t.Shots.Length];
            if (t.HasPosition) { var d = new Vector2(t.Position.X - fp.X, t.Position.Y - fp.Y); _badgeF[i] = Vector2.Dot(d, dir); _badgeL[i] = Vector2.Dot(d, right); _badgeOn[i] = true; maxF = MathF.Max(maxF, _badgeF[i]); maxL = MathF.Max(maxL, MathF.Abs(_badgeL[i])); }
            int pn = t.Path.Length; _pathF[i] = new float[pn]; _pathL[i] = new float[pn]; _pathSolid[i] = new bool[Math.Max(0, pn - 1)];
            for (int k = 0; k < pn; k++)
            {
                var d = new Vector2(t.Path[k].X - fp.X, t.Path[k].Y - fp.Y);
                _pathF[i][k] = Vector2.Dot(d, dir); _pathL[i][k] = Vector2.Dot(d, right);
                maxF = MathF.Max(maxF, _pathF[i][k]); maxL = MathF.Max(maxL, MathF.Abs(_pathL[i][k]));
                if (k + 1 < pn) { double tm = (t.Path[k].At + t.Path[k + 1].At) * 0.5; bool on = false; foreach (var w in t.Windows) if (tm >= w.From && tm <= w.To) { on = true; break; } _pathSolid[i][k] = on; }
            }
            for (int k = 0; k < t.Shots.Length; k++)
            {
                var s = t.Shots[k]; var p = s.PlaneOrigin == default ? t.Position : s.PlaneOrigin; var d = new Vector2(p.X - fp.X, p.Y - fp.Y);
                _shotF[i][k] = Vector2.Dot(d, dir); _shotL[i][k] = Vector2.Dot(d, right);
                maxF = MathF.Max(maxF, _shotF[i][k]); maxL = MathF.Max(maxL, MathF.Abs(_shotL[i][k]));
            }
        }
        _mapScale = MathF.Min((MapH - 50f) / maxF, (MapW * 0.5f - 24f) / maxL);
        float[] steps = { 25f, 50f, 100f, 200f, 250f, 400f, 500f, 800f, 1000f, 1500f, 2000f };
        _bandStep = steps[^1]; foreach (var s in steps) if (maxF / s <= 4.01f) { _bandStep = s; break; }
        _bandCount = Math.Max(1, (int)MathF.Ceiling(maxF / _bandStep));
        _bandLabel = new string[_bandCount];
        for (int b = 0; b < _bandCount; b++) _bandLabel[b] = Inv($"{(b + 1) * _bandStep:0} m");
    }

    public double? TakeReplay() { var r = _replay; _replay = null; return r; }

    public DebriefSummary Summary()
    {
        if (!_begun) return DebriefSummary.None;
        var sum = _model.Engagement.Summarise(_view == View.Page ? "page" : "target");
        var figs = sum.Figures!;
        for (int i = 0; i < figs.Length && i < _model.Targets.Count; i++)
        {
            var t = _model.Targets[i];
            figs[i] = figs[i] with { Bursts = t.Bursts.Length, TrackMeanMrad = t.Track.Length > 0 ? t.TrackMeanMrad : -1f, Windows = t.Windows.Length, ExposureUsed = t.ExposureUsed, MarkErrorPx = _view == View.Target && _target == i ? OutlineError(i) : -1f };
        }
        sum = sum with { Kind = KindName, OpenFigure = _view == View.Target ? _target + 1 : null };
        return _seekAt is { } s ? sum with { SeekShotAt = s } : sum;
    }

    /// <summary>The largest distance in pixels between a drawn outline mark and where the plane map puts it (−1 until drawn).</summary>
    private float OutlineError(int i)
    {
        if (OutlineMarksDrawn == 0) return -1f;
        float worst = 0f; var t = _model.Targets[i]; int m = 0;
        for (int k = 0; k < t.Shots.Length && m < OutlineMarkPx.Length; k++)
        {
            if (!t.Shots[k].Placed) continue;
            var e = OutlineMap.ToPx(t.Shots[k].X, t.Shots[k].Y);
            worst = MathF.Max(worst, MathF.Max(MathF.Abs(e.X - OutlineMarkPx[m].X), MathF.Abs(e.Y - OutlineMarkPx[m].Y))); m++;
        }
        return worst;
    }

    // ── navigation (public: a rail / the cue drive the same transitions the clicks do) ──
    public void OpenTarget(int i) { if (i < 0 || i >= _model.Targets.Count) return; _target = i; _view = View.Target; _selectedBurst = -1; OutlineMarksDrawn = 0; OutlineMarkPx = new Vector2[_model.Targets[i].Shots.Length]; }
    public void ToPage() { _view = View.Page; _target = -1; OutlineMarksDrawn = 0; }
    /// <summary>A card's replay: the target's first round − 2 s (else its first exposure window); nothing when it was neither fired at nor shown.</summary>
    public void WatchTarget(int i)
    {
        if (i < 0 || i >= _model.Targets.Count) return; var t = _model.Targets[i];
        if (t.Shots.Length > 0) { _seekAt = t.Shots[0].FiredAt; _replay = Lead(_seekAt.Value); }
        else if (t.Windows.Length > 0) _replay = Lead(t.Windows[0].From);
    }
    /// <summary>A burst row: that burst's first round − 2 s.</summary>
    public void SeekBurst(int k)
    {
        if (_view != View.Target) return; var b = _model.Targets[_target].Bursts; if (k < 0 || k >= b.Length) return;
        _selectedBurst = k; _seekAt = b[k].At; _replay = Lead(b[k].At);
    }
    /// <summary>A click on lane <paramref name="i"/> at sim second <paramref name="at"/>: that moment − 2 s.</summary>
    public void SeekTime(double at) { _seekAt = at; _replay = Lead(at); }
    /// <summary><i>Replay this target</i>: from its first exposure (else its first round) − 2 s.</summary>
    public void ReplayTarget() { if (_view == View.Target) { var t = _model.Targets[_target]; double from = t.Windows.Length > 0 ? t.Windows[0].From : t.Shots.Length > 0 ? t.Shots[0].FiredAt : _runStart; _replay = Lead(from); } }
    private double Lead(double at) => Math.Max(_runStart, at - LeadSeconds);

    // ── drawing ──
    public void Draw(Vector2 size)
    {
        var o = ImGui.GetCursorScreenPos(); var dl = ImGui.GetWindowDrawList();
        if (_model.Targets.Count == 0) { dl.AddText(ImGui.GetFont(), 13f, o + new Vector2(4f, 6f), Sub, "No fire-control engagement was recorded in this run."); return; }
        if (_view == View.Page) DrawPage(dl, o, size); else DrawTarget(dl, o);
    }

    private static void Section(ImDrawListPtr dl, ImFontPtr font, Vector2 p, string text, float to)
    {
        dl.AddText(font, 12f, p, HeadCol, text);
        float w = font.CalcTextSizeA(12f, float.MaxValue, 0f, text).X;
        dl.AddLine(new Vector2(p.X + w + 8f, p.Y + 8f), new Vector2(to, p.Y + 8f), RuleCol, 1f);
    }

    private static void Badge(ImDrawListPtr dl, ImFontPtr font, Vector2 c, string id, uint col, float r = 9f)
    {
        dl.AddCircleFilled(c, r, col); dl.AddCircle(c, r, Edge, 0, 1f);
        var tw = font.CalcTextSizeA(8.5f, float.MaxValue, 0f, id);
        dl.AddText(font, 8.5f, new Vector2(c.X - tw.X * 0.5f, c.Y - tw.Y * 0.5f), Ink, id);
    }

    private static void HitMark(ImDrawListPtr dl, Vector2 p, bool hit, float r = 3.2f)
    {
        if (hit) { dl.AddCircleFilled(p, r, Green); dl.AddCircle(p, r, Edge, 0, 0.8f); }
        else { dl.AddLine(p + new Vector2(-r, -r), p + new Vector2(r, r), Red, 1.6f); dl.AddLine(p + new Vector2(-r, r), p + new Vector2(r, -r), Red, 1.6f); }
    }

    private void DrawPage(ImDrawListPtr dl, Vector2 o, Vector2 size)
    {
        var font = ImGui.GetFont(); var eng = _model.Engagement;
        // the verdict box
        var vb0 = o + new Vector2(16f, 14f);
        dl.AddRectFilled(vb0, vb0 + new Vector2(210f, 56f), eng.NoGo ? NoGoBg : GoBg, 5f);
        dl.AddText(font, 24f, vb0 + new Vector2(12f, 13f), eng.NoGo ? Red : Green, eng.NoGo ? Fa.CircleXmark : Fa.CircleCheck);
        dl.AddText(font, 20f, vb0 + new Vector2(48f, 4f), eng.NoGo ? Red : Green, eng.VerdictWord);
        dl.AddText(font, 11f, vb0 + new Vector2(48f, 32f), Sub, _engaged);
        if (_title.Length > 0) dl.AddText(font, 13f, o + new Vector2(244f, 18f), White, _title);
        dl.AddText(font, 11.5f, o + new Vector2(244f, 38f), Sub, _headline);
        dl.AddText(font, 11.5f, o + new Vector2(244f, 56f), Sub, _reason);

        // the indicator table
        Section(dl, font, o + new Vector2(16f, 90f), "Indicators", o.X + 350f);
        float iy = 108f;
        for (int k = 0; k < _indicators.Count; k++)
        {
            var d = _indicators[k];
            dl.AddText(font, 12f, o + new Vector2(22f, iy), FromRgb(d.IconRgb), d.Glyph);
            dl.AddText(font, 11.5f, o + new Vector2(40f, iy), White, _indicatorText[k]);
            var b0 = o + new Vector2(160f, iy + 2f); dl.AddRectFilled(b0, b0 + new Vector2(70f, 10f), BarBg, 2f);
            if (d.Fill > 0f) dl.AddRectFilled(b0, b0 + new Vector2(70f * Math.Clamp(d.Fill, 0f, 1f), 10f), FromRgb(d.BarRgb), 2f);
            dl.AddText(font, 11.5f, o + new Vector2(236f, iy), White, d.ValueText);
            float tw = font.CalcTextSizeA(10f, float.MaxValue, 0f, d.TargetText).X;
            dl.AddText(font, 10f, new Vector2(o.X + 330f - tw, o.Y + iy + 1f), Dim, d.TargetText);
            uint mc = d.Met ? Green : Red; var mp = o + new Vector2(336f, iy + 1f);   // (iy is the row's offset from the body's origin)
            dl.AddText(font, 10f, mp, mc, d.Met ? Fa.Check : Fa.Xmark);
            IndicatorTargetRight[k] = o.X + 330f; IndicatorMetColour[k] = mc; IndicatorMetPx[k] = mp;
            iy += 21f;
        }
        if (_totals.Length > 0) dl.AddText(font, 10.5f, o + new Vector2(22f, iy + 6f), Sub, _totals);

        DrawMap(dl, font, o);

        // the cards
        int n = _model.Targets.Count;
        Section(dl, font, o + new Vector2(16f, CardsTop - 12f), "Targets — click a card to open it", o.X + BodyW - 16f);
        float stripW = BodyW - 2f * CardsLeft, total = n * (CardW + CardGap) - CardGap;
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
        DrawTimeline(dl, font, o);
    }

    private void DrawMap(ImDrawListPtr dl, ImFontPtr font, Vector2 o)
    {
        var m0 = o + new Vector2(MapX, MapY); var m1 = m0 + new Vector2(MapW, MapH);
        Section(dl, font, o + new Vector2(MapX, MapY - 12f), "The range — your shots", m1.X);
        dl.AddRectFilled(m0, m1, MapBg, 3f); dl.AddRect(m0, m1, MapEdge, 3f);
        RangeMapRect = (m0, m1);
        if (!_model.HasFiringPoint) { dl.AddText(font, 12f, m0 + new Vector2(12f, 14f), Sub, _noRounds); FiringPointPx0 = default; return; }
        var fp = new Vector2(m0.X + MapW * 0.5f, m1.Y - 14f); FiringPointPx = fp; FiringPointPx0 = fp;
        dl.PushClipRect(m0, m1, true);
        for (int b = 0; b < _bandCount; b++)
        {
            float r = (b + 1) * _bandStep * _mapScale;
            dl.AddCircle(fp, r, BandCol, 96, 1f);
            { float lw = font.CalcTextSizeA(9f, float.MaxValue, 0f, _bandLabel[b]).X; dl.AddText(font, 9f, new Vector2(fp.X + r * 0.98f - 4f - lw, fp.Y - r * 0.2f - 13f), BandText, _bandLabel[b]); }
        }
        dl.AddTriangleFilled(new Vector2(fp.X, fp.Y - 9f), new Vector2(fp.X + 8f, fp.Y + 5f), new Vector2(fp.X - 8f, fp.Y + 5f), Green); dl.AddText(font, 9.5f, fp + new Vector2(12f, -6f), Green, "you");
        int n = _model.Targets.Count;
        for (int i = 0; i < n; i++)
        {
            var col = Palette[i % Palette.Length]; var t = _model.Targets[i];
            DrawPath(dl, fp, i, (col & 0x00FFFFFFu) | 0xB0000000u);
            for (int k = 0; k < t.Shots.Length; k++) HitMark(dl, fp + new Vector2(_shotL[i][k] * _mapScale, -_shotF[i][k] * _mapScale), t.Shots[k].Hit);
            if (_badgeOn[i]) { var bp = fp + new Vector2(_badgeL[i] * _mapScale, -_badgeF[i] * _mapScale); BadgePx[i] = bp; Badge(dl, font, bp, t.Id, col); }
        }
        dl.PopClipRect();
        float ly = m1.Y - 6f;
        HitMark(dl, new Vector2(m0.X + 14f, ly - 4f), true); dl.AddText(font, 9.5f, new Vector2(m0.X + 22f, ly - 10f), Sub, "hit");
        HitMark(dl, new Vector2(m0.X + 54f, ly - 4f), false); dl.AddText(font, 9.5f, new Vector2(m0.X + 62f, ly - 10f), Sub, "miss");
        dl.AddText(font, 9f, new Vector2(m0.X + 10f, m0.Y + 6f), Dim, _rangeNote);
    }

    /// <summary>One target's path on the range map: each segment solid while the target was exposed, dotted while hidden (0 B: a dot is a short line step, no list).</summary>
    private void DrawPath(ImDrawListPtr dl, Vector2 fp, int i, uint col)
    {
        var f = _pathF[i]; var l = _pathL[i];
        for (int k = 0; k + 1 < f.Length; k++)
        {
            var a = fp + new Vector2(l[k] * _mapScale, -f[k] * _mapScale); var b = fp + new Vector2(l[k + 1] * _mapScale, -f[k + 1] * _mapScale);
            if (_pathSolid[i][k]) { dl.AddLine(a, b, col, 2f); continue; }
            var d = b - a; float len = d.Length(); if (len < 0.5f) continue;
            var u = d / len;
            for (float x = 0f; x < len; x += DotPitch) dl.AddCircleFilled(a + u * x, 1.1f, col);
        }
    }
    private const float DotPitch = 5f;

    private void DrawCard(ImDrawListPtr dl, ImFontPtr font, int i, Vector2 p)
    {
        var t = _model.Targets[i]; var c = t.Card; var col = Palette[i % Palette.Length];
        var p1 = p + new Vector2(CardW, CardH);
        CardRects[i] = (p, p1);
        dl.AddRectFilled(p, p1, CardBg, 4f); dl.AddRect(p, p1, c.NoShoot && c.Hits > 0 ? Red : MapEdge, 4f, ImDrawFlags.None, 1f);
        Badge(dl, font, p + new Vector2(14f, 14f), t.Id, col);
        dl.AddText(font, 11f, p + new Vector2(30f, 7f), White, _name[i]);
        dl.AddText(font, 12f, p + new Vector2(CardW - 22f, 6f), c.NoShoot ? Grey : col, c.NoShoot ? Fa.Shield : t.Kind == FcKind.Man ? Fa.User : Fa.Car);   // the kind glyph (the mockup's truck / person / shield)
        dl.AddText(font, 10f, p + new Vector2(6f, 32f), Sub, _cardSub[i]);
        if (_cardSub2[i].Length > 0) dl.AddText(font, 10f, p + new Vector2(6f, 44f), Sub, _cardSub2[i]);
        if (t.Kind == FcKind.Man)
        {
            var map = StandardFigure.Draw(dl, p + new Vector2(46f, 58f), p + new Vector2(82f, 108f), back: false);
            _ = map;
        }
        else
        {
            var m = VehicleOutline.Draw(dl, p + new Vector2(24f, 60f), p + new Vector2(104f, 104f), t.PlaneW, t.PlaneH, c.NoShoot ? Grey : col, Hull, Wheel);
            for (int k = 0; k < t.Shots.Length; k++) if (t.Shots[k].Placed) HitMark(dl, m.ToPx(t.Shots[k].X, t.Shots[k].Y), t.Shots[k].Hit, 2.6f);
        }
        dl.AddText(font, 10.5f, p + new Vector2(6f, 108f), White, _hits[i]);
        float tw = font.CalcTextSizeA(10.5f, float.MaxValue, 0f, _ttfh[i]).X;
        dl.AddText(font, 10.5f, new Vector2(p.X + CardW - 6f - tw, p.Y + 108f), Amber, _ttfh[i]);
        if (t.ExposureUsed >= 0f && !c.NoShoot)
        {
            var b0 = p + new Vector2(6f, 123f); dl.AddRectFilled(b0, b0 + new Vector2(CardW - 12f, 6f), BarBg, 2f);
            dl.AddRectFilled(b0, b0 + new Vector2((CardW - 12f) * Math.Clamp(t.ExposureUsed, 0f, 1f), 6f), Ramp(t.ExposureUsed), 2f);
            CardBarRect[i] = (b0, b0 + new Vector2(CardW - 12f, 6f));
        }
        else CardBarRect[i] = default;
        if (_expo[i].Length > 0) dl.AddText(font, 8.5f, p + new Vector2(6f, 133f), Dim, _expo[i]);
        dl.AddText(font, 11f, p + new Vector2(CardW - 22f, CardH - 18f), Teal, Fa.Video);
        ImGui.SetCursorScreenPos(p);
        if (ImGui.InvisibleButton(_cardId[i], new Vector2(CardW, CardH - 40f))) OpenTarget(i);
        ImGui.SetCursorScreenPos(p + new Vector2(CardW - 34f, CardH - 42f));
        if (ImGui.InvisibleButton(_watchId[i], new Vector2(34f, 40f))) WatchTarget(i);
    }

    private void DrawTimeline(ImDrawListPtr dl, ImFontPtr font, Vector2 o)
    {
        int n = _model.Targets.Count; double t0 = _runStart, span = Math.Max(1d, _model.End - t0);
        Section(dl, font, o + new Vector2(16f, LaneTop - 16f), "Timeline — when each target was visible and your bursts (click to replay from there)", o.X + BodyW - 16f);
        float lx0 = o.X + LaneX, lw = LaneW;
        for (int j = 0; j < n; j++)
        {
            var t = _model.Targets[j]; var col = Palette[j % Palette.Length]; float ly = o.Y + LaneTop + j * LaneH;
            Badge(dl, font, new Vector2(o.X + 30f, ly + 8f), t.Id, col, 8f);
            var l0 = new Vector2(lx0, ly + 1f); var l1 = new Vector2(lx0 + lw, ly + 16f);
            dl.AddRectFilled(l0, l1, LaneBg, 2f);
            LaneRects[j] = (l0, l1);
            uint soft = (col & 0x00FFFFFFu) | 0x48000000u;
            for (int w = 0; w < t.Windows.Length; w++)
            {
                float a = (float)((t.Windows[w].From - t0) / span), b = (float)((t.Windows[w].To - t0) / span);
                dl.AddRectFilled(new Vector2(lx0 + lw * a, ly + 1f), new Vector2(lx0 + lw * MathF.Max(b, a + 0.002f), ly + 16f), soft, 2f);
            }
            for (int k = 0; k < t.Bursts.Length; k++)
            {
                float x = lx0 + lw * (float)((t.Bursts[k].At - t0) / span);
                dl.AddRectFilled(new Vector2(x - 2f, ly + 3f), new Vector2(x + 3f, ly + 14f), t.Bursts[k].Hits > 0 ? Green : Red, 1f);
            }
            ImGui.SetCursorScreenPos(l0);
            if (ImGui.InvisibleButton(_laneId[j], l1 - l0))
            {
                float u = Math.Clamp((ImGui.GetIO().MousePos.X - lx0) / lw, 0f, 1f);
                SeekTime(t0 + u * span);
            }
        }
        // the stoppage band: every malfunction of the run across all lanes
        var cards = _stoppage.Cards;
        for (int k = 0; k < cards.Count; k++)
        {
            float a = (float)((cards[k].StartedAt - t0) / span), b = (float)((cards[k].StartedAt + cards[k].Seconds - t0) / span);
            dl.AddRectFilled(new Vector2(lx0 + lw * a, o.Y + LaneTop - 4f), new Vector2(lx0 + lw * MathF.Max(b, a + 0.004f), o.Y + LaneTop + n * LaneH + 2f), (Amber & 0x00FFFFFFu) | 0x30000000u);
        }
        float lgy = o.Y + LaneTop + n * LaneH + 16f;
        dl.AddText(font, 9f, new Vector2(lx0, lgy + 6f), Dim, "0:00");
        float ew = font.CalcTextSizeA(9f, float.MaxValue, 0f, _endClock).X; dl.AddText(font, 9f, new Vector2(lx0 + lw - ew, lgy + 6f), Dim, _endClock);
        dl.AddRectFilled(new Vector2(lx0, lgy - 9f), new Vector2(lx0 + 5f, lgy + 1f), Green); dl.AddText(font, 9.5f, new Vector2(lx0 + 10f, lgy - 9f), Sub, "burst that hit");
        dl.AddRectFilled(new Vector2(lx0 + 100f, lgy - 9f), new Vector2(lx0 + 105f, lgy + 1f), Red); dl.AddText(font, 9.5f, new Vector2(lx0 + 110f, lgy - 9f), Sub, "burst that missed");
        dl.AddRectFilled(new Vector2(lx0 + 220f, lgy - 9f), new Vector2(lx0 + 238f, lgy + 1f), (Teal & 0x00FFFFFFu) | 0x48000000u); dl.AddText(font, 9.5f, new Vector2(lx0 + 244f, lgy - 9f), Sub, "target visible");
    }

    private void DrawTarget(ImDrawListPtr dl, Vector2 o)
    {
        var font = ImGui.GetFont(); int i = _target; var t = _model.Targets[i]; var c = t.Card; var col = Palette[i % Palette.Length];
        const float PW = 450f;
        dl.AddRectFilled(o, o + new Vector2(PW, 30f), HdrBg);
        Badge(dl, font, o + new Vector2(16f, 15f), t.Id, col);
        dl.AddText(font, 12f, o + new Vector2(32f, 8f), White, _head2[i]);
        {   // the header's Back link (the mockup's "‹ Back"), top right
            float bw = font.CalcTextSizeA(12f, float.MaxValue, 0f, "Back").X;
            dl.AddText(font, 12f, o + new Vector2(PW - 16f - bw - 14f, 8f), Link, Fa.ChevronLeft); dl.AddText(font, 12f, o + new Vector2(PW - 10f - bw, 8f), Link, "Back");
            ImGui.SetCursorScreenPos(o + new Vector2(PW - 24f - bw, 0f));
            if (ImGui.InvisibleButton("##fc_backlink", new Vector2(bw + 20f, 30f))) ToPage();
        }
        // the outline with every hit and miss
        Section(dl, font, o + new Vector2(12f, 50f), "Where it was hit", o.X + PW - 12f);
        var a0 = o + new Vector2(110f, 66f); var a1 = o + new Vector2(340f, 176f);
        int marks = 0;
        if (t.Kind == FcKind.Man)
        {
            var map = StandardFigure.Draw(dl, o + new Vector2(170f, 62f), o + new Vector2(280f, 180f), back: false);
            OutlineMap = new VehicleOutline.OutlineMap(map.Origin, map.Scale, a0, a1);
            for (int m = 0; m < c.Marks.Length; m++)
            {
                var (back, pt) = StandardFigure.Place(c.Marks[m].Part, c.Marks[m].Local, c.Marks[m].Face);
                if (back) continue; HitMark(dl, map.ToPx(pt), true, 3.6f);
            }
        }
        else
        {
            var m = VehicleOutline.Draw(dl, a0, a1, t.PlaneW, t.PlaneH, col, Hull, Wheel);
            OutlineMap = m;
            dl.PushClipRect(o + new Vector2(8f, 58f), o + new Vector2(PW - 8f, 182f), true);   // a miss far off the plane is clipped to the panel
            for (int k = 0; k < t.Shots.Length; k++)
            {
                var s = t.Shots[k]; if (!s.Placed) continue;
                var px = m.ToPx(s.X, s.Y);
                if (marks < OutlineMarkPx.Length) OutlineMarkPx[marks] = px; marks++;
                HitMark(dl, px, s.Hit);
                dl.AddText(font, 9f, px + new Vector2(5f, -11f), s.Hit ? Sub : Red, Numbers[Math.Min(s.BurstIndex + 1, 99)]);
            }
            dl.PopClipRect();
        }
        OutlineMarksDrawn = marks;
        dl.AddText(font, 10f, o + new Vector2(12f, 184f), Dim, _planeNote[i]);
        dl.AddText(font, 10.5f, o + new Vector2(12f, 200f), _missNote[i] == "no miss" ? Sub : Amber, _missNote[i]);

        // the tracking chart
        float cx = o.X + 40f, cy = o.Y + 266f, cw = PW - 60f, ch = 150f;
        Section(dl, font, o + new Vector2(12f, 252f), "Tracking error while the trigger was held (mrad)", o.X + PW - 12f);
        dl.AddRectFilled(new Vector2(cx, cy), new Vector2(cx + cw, cy + ch), ChartBg, 3f); dl.AddRect(new Vector2(cx, cy), new Vector2(cx + cw, cy + ch), MapEdge, 3f);
        ChartRect = (new Vector2(cx, cy), new Vector2(cx + cw, cy + ch));
        if (t.Track.Length == 0) dl.AddText(font, 11f, new Vector2(cx + 10f, cy + 10f), Sub, _trackNote[i]);
        else
        {
            float ymax = _ymax[i]; double ta = _ta[i], tb = _tb[i];
            float YV(float v) => cy + ch - Math.Clamp(v, 0f, ymax) / ymax * ch;
            dl.AddRectFilled(new Vector2(cx, YV(PassBandMrad)), new Vector2(cx + cw, cy + ch), (Green & 0x00FFFFFFu) | 0x1A000000u);
            dl.AddLine(new Vector2(cx, YV(PassBandMrad)), new Vector2(cx + cw, YV(PassBandMrad)), Green, 1f);
            for (int k = 0; k < t.Bursts.Length; k++)
            {
                float a = cx + cw * (float)((t.Bursts[k].At - ta) / (tb - ta)), b = cx + cw * (float)((t.Bursts[k].End - ta) / (tb - ta));
                dl.AddRectFilled(new Vector2(a, cy), new Vector2(MathF.Max(b, a + 3f), cy + ch), ((t.Bursts[k].Hits > 0 ? Green : Red) & 0x00FFFFFFu) | 0x22000000u);
                var bc = t.Bursts[k].Hits > 0 ? Green : Red;
                dl.AddText(font, 9f, new Vector2(a + 2f, cy + 3f), bc, _bandTxt[i][k]);
                if (t.Bursts[k].Hits > 0) dl.AddText(font, 8f, new Vector2(a + 2f + font.CalcTextSizeA(9f, float.MaxValue, 0f, _bandTxt[i][k]).X + 3f, cy + 4f), Green, Fa.Check);
            }
            int np = t.Track.Length; if (np > _poly.Length) Array.Resize(ref _poly, np);
            for (int k = 0; k < np; k++) _poly[k] = new Vector2(cx + cw * (float)((t.Track[k].At - ta) / (tb - ta)), YV(t.Track[k].Mrad));
            dl.AddPolyline(ref _poly[0], np, Teal, ImDrawFlags.None, 1.8f);
            dl.AddText(font, 9f, new Vector2(cx + cw - 64f, YV(PassBandMrad) - 12f), Green, PassText);
            dl.AddText(font, 9f, new Vector2(cx - 14f, cy + ch - 10f), Dim, "0");
            dl.AddText(font, 9f, new Vector2(cx - 22f, cy + ch * 0.5f - 5f), Dim, _yTick1[i]);
            dl.AddText(font, 9f, new Vector2(cx - 22f, cy - 1f), Dim, _yTick2[i]);
            dl.AddText(font, 9f, new Vector2(cx, cy + ch + 14f), Dim, _chartA[i]);
            float bw = font.CalcTextSizeA(9f, float.MaxValue, 0f, _chartB[i]).X; dl.AddText(font, 9f, new Vector2(cx + cw - bw, cy + ch + 14f), Dim, _chartB[i]);
        }
        dl.AddText(font, 10f, new Vector2(cx + 80f, cy + ch + 14f), Sub, _trackNote[i]);

        // the burst table
        float by = o.Y + 452f;
        Section(dl, font, new Vector2(o.X + 12f, by), "Bursts", o.X + PW - 12f);
        var cols = Cols; var heads = Heads;
        for (int h = 0; h < 6; h++) dl.AddText(font, 10f, new Vector2(o.X + cols[h], by + 20f), Dim, heads[h]);
        if (BurstRowRects.Length != t.Bursts.Length) BurstRowRects = new (Vector2, Vector2)[t.Bursts.Length];
        for (int k = 0; k < t.Bursts.Length; k++)
        {
            float ry = by + 38f + k * 20f; var r0 = new Vector2(o.X + 8f, ry - 3f); var r1 = new Vector2(o.X + PW - 8f, ry + 15f);
            BurstRowRects[k] = (r0, r1);
            ImGui.SetCursorScreenPos(r0);
            bool click = ImGui.InvisibleButton(_burstId[i][k], r1 - r0);
            if (k == _selectedBurst || ImGui.IsItemHovered()) dl.AddRectFilled(r0, r1, RowSel, 3f);
            int o6 = k * 6;
            for (int h = 0; h < 6; h++) dl.AddText(font, 10.5f, new Vector2(o.X + cols[h], ry), h == 5 ? (t.Bursts[k].Hits > 0 ? Green : Red) : White, _burstTxt[i][o6 + h]);
            dl.AddText(font, 10.5f, new Vector2(o.X + PW - 28f, ry), Teal, Fa.Video);
            if (click) SeekBurst(k);
        }
        float yb = by + 38f + Math.Max(1, t.Bursts.Length) * 20f + 4f;
        dl.AddText(font, 10f, new Vector2(o.X + 16f, yb), Dim, _expoNote[i]);
        if (Button(dl, font, new Vector2(o.X + 12f, yb + 24f), new Vector2(200f, 28f), Fa.Video, "Replay this target", "##fc_replay")) ReplayTarget();
        if (Button(dl, font, new Vector2(o.X + PW - 140f, yb + 24f), new Vector2(128f, 28f), Fa.ChevronLeft, "Back", "##fc_back")) ToPage();
    }

    private static bool Button(ImDrawListPtr dl, ImFontPtr font, Vector2 p, Vector2 size, string glyph, string text, string id)
    {
        ImGui.SetCursorScreenPos(p);
        bool click = ImGui.InvisibleButton(id, size);
        dl.AddRectFilled(p, p + size, ImGui.IsItemHovered() ? BtnHot : BtnFill, 4f);
        float tw = font.CalcTextSizeA(13f, float.MaxValue, 0f, text).X, total = 20f + tw, x = p.X + (size.X - total) * 0.5f;
        dl.AddText(font, 13f, new Vector2(x, p.Y + 6f), Teal, glyph);
        dl.AddText(font, 13f, new Vector2(x + 20f, p.Y + 6f), White, text);
        return click;
    }
}
