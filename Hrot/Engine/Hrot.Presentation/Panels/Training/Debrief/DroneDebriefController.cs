using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Motion;
using Hrot.Map.Common.Components;
using ImGuiNET;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.UI.Common.Panels;

/// <summary>
/// ⭐⭐ CE-4851 (DT-5, docs/designs/training/DESIGN_Drone_Operator_Training.md §8 D3, DR-10; mockup <c>drone-training.svg</c> D3) — the DRONE debrief body (kind <c>drone</c>, registered in
/// <see cref="DebriefControllers.Standard"/>; the scenario's <c>training.debrief</c> or its area <c>drone</c> selects it). The station's T6 frame owns the verdict box, the attempt / level lines, What next
/// and the buttons; this is the BODY: a header line, the INDICATOR table (the one reader, <see cref="DebriefIndicators"/>, with the pass mark and ✓ / ✗ as the marksmanship and fire-control debriefs),
/// the two FLIGHT-HISTORY slots (the schematic map and the battery / link curves — ⏳ <b>empty and labelled</b> until behaviors' <c>FlightSegment</c> records exist, §9.6: no path source is invented) and
/// one CARD per malfunction (<see cref="MalfunctionCards"/>, CE-2510: a missed card first, in red; a camera glyph asks for the replay at that moment — the one <see cref="TakeReplay"/>). The malfunctions
/// are read from the LIVE drone the trainee operated — man → station → slot 0, <see cref="Fdp.Toolkit.Behavior.Devices.OperatedDrones"/> (DR-10). Owned by the station adapter like its siblings.
/// ⛔ Allocation-free per frame: every text is built once, in <see cref="Load"/>; no LINQ on the draw path.
/// </summary>
public sealed class DroneDebriefController : IDebriefController
{
    public const string KindName = "drone";

    /// <summary>The slots' words (the flight history waits on <c>FlightSegment</c>, drone design §9.6).</summary>
    public const string FlightSlot = "flight history: not recorded yet", FlightTitle = "Your flight", CurvesTitle = "Battery and link over the run", NoMalfunctions = "No malfunction was injected in this run.";

    // layout in pixels from the body's origin (the mockup's own numbers, its content column at x 16)
    public const float Left = 16f, TableW = 314f, TableRight = 330f, RowH = 21f, TableTop = 40f;
    public const float SlotX = 344f, SlotW = 288f, SlotH = 110f, CurvesH = 58f;

    private static uint Abgr(float r, float g, float b, float a = 1f) => ImGui.ColorConvertFloat4ToU32(new Vector4(r, g, b, a));
    private static uint Hex(uint rgb, float a = 1f) => Abgr(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);
    private static uint FromRgb(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);
    private static readonly uint White = Hex(0xFFFFFF), Sub = Hex(0xC8C8D0), Dim = Hex(0x8A8A96), HeadCol = Hex(0x9FB7D6), RuleCol = Hex(0x4A4A53), BarBg = Hex(0x26262E),
        Green = Hex(0x5BD06A), Red = Hex(0xE65555), SlotBg = Hex(0x16161B), SlotEdge = Hex(0x3A3A46);
    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    /// <summary>⭐ the map's inner margin (px) and the curves' inner margin: the spec the frame rail recomputes the drawn coordinates from.</summary>
    public const float MapMargin = 12f, CurveMargin = 4f;
    /// <summary>The route corridor the kit judges (m): the <c>RouteAdherence</c> measure of <c>macros/training/drone/basic-route</c> authors 10 — drawn as the blue band.</summary>
    public const float CorridorM = 10f;
    private static readonly uint BlueCol = Hex(0x5B8FD6), VioletCol = Hex(0xA07CE0), TealCol = Hex(0x40C7BF), GreenCol = Hex(0x5BD06A), MapBg = Hex(0x2E3A26), MapGrid = Hex(0x3A4630);

    private IReadOnlyList<DebriefIndicator> _indicators = Array.Empty<DebriefIndicator>();
    private MalfunctionCards _cards = new();
    private string _header = "", _runVariant = "run variant: not recorded yet";
    private string[] _indicatorText = Array.Empty<string>();
    private DebriefMalfunction[] _malfunctions = Array.Empty<DebriefMalfunction>();
    private bool _begun;
    // ⭐ CE-4851 — the flight history (behaviors' FlightSegment records + the live tail through THE one reader), built in Begin and again only when the drone's log moved
    private EntityRepository? _world; private Entity _man, _drone; private int _net; private (ushort Segment, byte Count, byte Sealed) _stamp;
    private DebriefAttempt? _attempt; private readonly List<(double t, FlightPoint p)> _hist = new();
    private Vector2[] _path = Array.Empty<Vector2>(), _pathAbs = Array.Empty<Vector2>(), _route = Array.Empty<Vector2>(), _routeAbs = Array.Empty<Vector2>(), _wps = Array.Empty<Vector2>();
    private string[] _wpText = Array.Empty<string>(), _markText = Array.Empty<string>();
    private Vector2[] _marks = Array.Empty<Vector2>(); private uint[] _markCol = Array.Empty<uint>();
    private Vector2 _home, _land; private bool _hasHome, _hasLand; private string _landText = "";
    private float _routeHalfPx;
    private Vector2[] _batt = Array.Empty<Vector2>(), _link = Array.Empty<Vector2>(), _battAbs = Array.Empty<Vector2>(), _linkAbs = Array.Empty<Vector2>();   // x = 0…1 of the run, y = 0…1 of the value (0 bottom)
    private (float A, float B, uint Col)[] _bands = Array.Empty<(float, float, uint)>();
    private float[] _tickX = Array.Empty<float>(); private uint[] _tickCol = Array.Empty<uint>();
    private string _t0Text = "0:00", _t1Text = "0:00";

    // probes: where things were last drawn (a rail reads them)
    public (Vector2 Min, Vector2 Max)[] RowRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();
    /// <summary>The indicator table's columns as last drawn: the bar's left edge and width, the value's left edge, the pass text's right edge (one x), the ✓ / ✗ colour and position.</summary>
    public Vector2[] BarPx { get; private set; } = Array.Empty<Vector2>();
    public float[] ValueX { get; private set; } = Array.Empty<float>();
    public float[] TargetRight { get; private set; } = Array.Empty<float>();
    public uint[] MetColour { get; private set; } = Array.Empty<uint>();
    public Vector2[] MetPx { get; private set; } = Array.Empty<Vector2>();
    /// <summary>The body's origin, the header line, the two empty slots and the card strip as last drawn.</summary>
    public Vector2 Origin { get; private set; }
    public Vector2 HeaderPx { get; private set; }
    public (Vector2 Min, Vector2 Max) FlightSlotRect { get; private set; }
    public (Vector2 Min, Vector2 Max) CurvesSlotRect { get; private set; }
    public (Vector2 Min, Vector2 Max) CardsRect { get; private set; }
    /// <summary>One card's rectangle as the cards part draws it: its top-left is where <c>MalfunctionCards.Draw</c> put the cursor, the stride is <see cref="MalfunctionCards.CardH"/> + gap.</summary>
    public (Vector2 Min, Vector2 Max)[] CardRects { get; private set; } = Array.Empty<(Vector2, Vector2)>();

    /// <summary>⭐ the drawn flight history as last drawn (absolute px): the flown path, the route polyline, the numbered malfunction markers, the landing circle, the battery and link lines, the malfunction bands and the reaction ticks.</summary>
    public IReadOnlyList<Vector2> PathPx => _pathAbs; public IReadOnlyList<Vector2> RoutePx => _routeAbs; public Vector2[] MarkerPx { get; private set; } = Array.Empty<Vector2>();
    public Vector2 LandingPx { get; private set; } public Vector2 HomePx { get; private set; }
    public IReadOnlyList<Vector2> BatteryPx => _battAbs; public IReadOnlyList<Vector2> LinkPx => _linkAbs;
    public (float X0, float X1)[] BandPx { get; private set; } = Array.Empty<(float, float)>(); public float[] TickPx { get; private set; } = Array.Empty<float>();
    public string RunLine => _runVariant;
    /// <summary>How many points of the flown path the map holds (the cue <c>flow(n).debrief.pathPoints</c>).</summary>
    public int PathPoints => _path.Length;

    public string Kind => KindName;
    public bool ShowsHits => true;   // the body takes the "Your hits" block's room: a drone has no hits
    public IReadOnlyList<DebriefIndicator> Indicators => _indicators;
    public IReadOnlyList<MalfunctionCard> Cards => _cards.Cards;
    public string Header => _header;

    /// <summary>Every text the page shows (a rail).</summary>
    public IEnumerable<string> TextsForTest()
    {
        yield return _header; yield return _runVariant; yield return FlightTitle; yield return FlightSlot; yield return CurvesTitle; yield return "Indicators"; yield return "Malfunctions";
        foreach (var t in _indicatorText) yield return t;
        foreach (var d in _indicators) { yield return d.ValueText; yield return d.TargetText; }
        foreach (var c in _cards.Cards) { yield return c.Title; yield return c.Expected; yield return c.You; }
    }

    public void Begin(DebriefRun run)
    {
        var world = run?.World;
        var indicators = world is not null ? DebriefIndicators.Read(world, run!.Man) : Array.Empty<DebriefIndicator>();
        var cards = new MalfunctionCards();
        // DR-10: man → station → slot 0 — the ONE trainee → drone path (the station's ControlledEntities), on the LIVE drone
        var drone = world is not null && run is not null && !run.Man.IsNull && world.IsAlive(run.Man) ? Fdp.Toolkit.Behavior.Devices.OperatedDrones.Of(world, run.Man) : Entity.Null;
        cards.Begin(world, drone, run?.RunStartSim ?? 0d);
        _runStart = run?.RunStartSim ?? 0d;
        _world = world; _man = run?.Man ?? Entity.Null; _drone = drone; _attempt = run?.Attempt;
        _net = world is not null && !drone.IsNull ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, drone) : 0;
        Load(indicators, cards);
    }

    /// <summary>Feeds the page (a rail / <see cref="Begin"/>): builds every text and probe array once.</summary>
    public void Load(IReadOnlyList<DebriefIndicator> indicators, MalfunctionCards cards)
    {
        _indicators = indicators ?? Array.Empty<DebriefIndicator>(); _cards = cards ?? new MalfunctionCards(); _begun = true;
        int n = _indicators.Count;
        _indicatorText = new string[n];
        for (int i = 0; i < n; i++) _indicatorText[i] = _indicators[i].Name;
        RowRects = new (Vector2, Vector2)[n]; BarPx = new Vector2[n]; ValueX = new float[n]; TargetRight = new float[n]; MetColour = new uint[n]; MetPx = new Vector2[n];
        var list = _cards.Cards; int met = 0;
        _malfunctions = new DebriefMalfunction[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c.Met) met++;
            _malfunctions[i] = new DebriefMalfunction(c.Number, c.KindName, c.Verdict.ToString().ToLowerInvariant(), c.Reacted, c.Seconds, c.Title);
        }
        _header = list.Count == 0 ? NoMalfunctions : Inv($"{list.Count} malfunction{(list.Count == 1 ? "" : "s")} · {met} handled to standard");
        CardRects = new (Vector2, Vector2)[list.Count];
        _runVariant = RunLineOf(_attempt);
        BuildFlight();
    }

    /// <summary>The header's run line: the drawn variant (or none), the input and — when set — why the run does not count. Built once.</summary>
    public static string RunLineOf(DebriefAttempt? a)
    {
        if (a is null) return "run: not recorded";
        string line = a.Variant is { } v ? Inv($"run variant {v}") : "no random variant";
        if (a.Input.Length > 0) line += " · input " + a.Input;
        if (a.Uncounted.Length > 0) line += " · does not count: " + a.Uncounted;
        return line;
    }

    private (ushort, byte, byte) StampNow()
    {
        if (_world is null || _drone.IsNull || !_world.IsAlive(_drone) || !_world.IsComponentTypeRegistered<FlightLog>() || !_world.HasComponent<FlightLog>(_drone)) return default;
        ref readonly var l = ref _world.GetComponentRO<FlightLog>(_drone);
        return (l.Segment, l.Count, l.Sealed);
    }

    // ── the flight history ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Reads the history (THE one reader) and builds the map's and the curves' point arrays, texts and probes. Once in <see cref="Load"/>, again only when the drone's log moved.</summary>
    private void BuildFlight()
    {
        _stamp = StampNow();
        _hist.Clear();
        if (_world is not null && _net != 0) FlightLogs.History(_world, _net, _drone, _hist);
        int n = _hist.Count;
        // the route (waypoints in order) — the one rule that names it, Hrot.Core's DroneRoutes
        var wp = new List<Vector2>();
        if (_world is not null && !_man.IsNull && _world.IsAlive(_man) && DroneRoutes.Of(_world, _man) is { IsNull: false } re && ((Fdp.ModuleHost.Abstractions.ISimulationView)_world).GetManagedComponentRO<RoutePlan>(re) is { } plan)
            for (int i = 0; i < plan.Waypoints.Count; i++) wp.Add(new Vector2(plan.Waypoints[i].Position.X, plan.Waypoints[i].Position.Y));
        // the map's frame: the bounds of the path and the route
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        void Grow(float x, float y) { if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y; }
        for (int i = 0; i < n; i++) Grow(_hist[i].p.X, _hist[i].p.Y);
        for (int i = 0; i < wp.Count; i++) Grow(wp[i].X, wp[i].Y);
        bool any = n > 0 || wp.Count > 0;
        float sx = any ? Math.Max(maxX - minX, 1f) : 1f, sy = any ? Math.Max(maxY - minY, 1f) : 1f;
        float iw = SlotW - 2f * MapMargin, ih = SlotH - 2f * MapMargin;
        float scale = Math.Min(iw / sx, ih / sy);
        float offX = MapMargin + (iw - sx * scale) * 0.5f, offY = SlotH - MapMargin - (ih - sy * scale) * 0.5f;   // y grows UP on the map (north), DOWN on screen
        Vector2 Px(float x, float y) => new(offX + (x - minX) * scale, offY - (y - minY) * scale);
        _routeHalfPx = CorridorM * scale;

        _path = new Vector2[n]; _pathAbs = new Vector2[n];
        for (int i = 0; i < n; i++) _path[i] = Px(_hist[i].p.X, _hist[i].p.Y);
        _route = new Vector2[wp.Count]; _routeAbs = new Vector2[wp.Count]; _wpText = new string[wp.Count];
        for (int i = 0; i < wp.Count; i++) { _route[i] = Px(wp[i].X, wp[i].Y); _wpText[i] = Inv($"WP {i + 1}"); }
        _hasHome = n > 0; _home = n > 0 ? _path[0] : default;
        // the landing point: the last touchdown (else the last point), with its error as the landing measure states it
        int land = -1;
        for (int i = n - 1; i >= 0 && land < 0; i--) if ((_hist[i].p.Events & FlightLogs.EvTouchdown) != 0) land = i;
        if (land < 0 && n > 0) land = n - 1;
        _hasLand = land >= 0; _land = land >= 0 ? _path[land] : default;
        string err = "";
        for (int i = 0; i < _indicators.Count; i++) if (_indicators[i].Id == "land") err = " " + _indicators[i].ValueText;
        _landText = "landed" + err;
        // the malfunction markers: a point carrying EvMalfunctionStart, numbered in the order they struck (the cards' own numbers)
        var marks = new List<Vector2>(); var markNo = new List<int>();
        for (int i = 0; i < n; i++) if ((_hist[i].p.Events & FlightLogs.EvMalfunctionStart) != 0) { marks.Add(_path[i]); markNo.Add(marks.Count); }
        _marks = marks.ToArray(); _markCol = new uint[_marks.Length]; _markText = new string[_marks.Length]; MarkerPx = new Vector2[_marks.Length];
        for (int i = 0; i < _marks.Length; i++)
        {
            _markText[i] = Inv($"{markNo[i]}");
            _markCol[i] = Hex(0xE6A23C);
            var cards = _cards.Cards;
            for (int c = 0; c < cards.Count; c++) if (cards[c].Number == markNo[i]) { var v = MalfunctionCards.ColourOf(cards[c]); _markCol[i] = ImGui.ColorConvertFloat4ToU32(v); }
        }

        // the curves: battery and link over the run's time, the malfunction bands (start → end events) and the reaction ticks
        double t0 = n > 0 ? _hist[0].t : 0d, t1 = n > 0 ? _hist[n - 1].t : 1d;
        if (t1 - t0 < 1e-3) t1 = t0 + 1d;
        float X(double t) => (float)((t - t0) / (t1 - t0));
        _batt = new Vector2[n]; _link = new Vector2[n]; _battAbs = new Vector2[n]; _linkAbs = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            var q = _hist[i].p;
            _batt[i] = new Vector2(X(_hist[i].t), q.Battery / 100f);
            _link[i] = new Vector2(X(_hist[i].t), q.Link == FlightLogs.LinkLostByte ? 0f : q.Link / 100f);
        }
        var bands = new List<(float, float, uint)>(); var open = new Queue<int>();
        for (int i = 0; i < n; i++)
        {
            if ((_hist[i].p.Events & FlightLogs.EvMalfunctionStart) != 0) open.Enqueue(i);
            if ((_hist[i].p.Events & FlightLogs.EvMalfunctionEnd) != 0 && open.Count > 0) { int a = open.Dequeue(); bands.Add((X(_hist[a].t), X(_hist[i].t), ColourOfMark(MarkNoOf(a)))); }
        }
        while (open.Count > 0) { int a = open.Dequeue(); bands.Add((X(_hist[a].t), 1f, ColourOfMark(MarkNoOf(a)))); }
        _bands = bands.ToArray(); BandPx = new (float, float)[_bands.Length];
        var ticks = new List<float>(); var tickCol = new List<uint>();
        var cl = _cards.Cards;
        for (int c = 0; c < cl.Count; c++)
            if (cl[c].Reacted && cl[c].ReactedAt >= t0 - 1e-6 && cl[c].ReactedAt <= t1 + 1e-6) { ticks.Add(X(cl[c].ReactedAt)); tickCol.Add(ImGui.ColorConvertFloat4ToU32(MalfunctionCards.ColourOf(cl[c]))); }
        _tickX = ticks.ToArray(); _tickCol = tickCol.ToArray(); TickPx = new float[_tickX.Length];
        _t0Text = MalfunctionCards.Clock(t0 - _runStartForClock()); _t1Text = MalfunctionCards.Clock(t1 - _runStartForClock());

        int MarkNoOf(int pointIndex) { int k = 0; for (int i = 0; i <= pointIndex; i++) if ((_hist[i].p.Events & FlightLogs.EvMalfunctionStart) != 0) k++; return k; }
        uint ColourOfMark(int no) { var c2 = _cards.Cards; for (int c = 0; c < c2.Count; c++) if (c2[c].Number == no) return ImGui.ColorConvertFloat4ToU32(MalfunctionCards.ColourOf(c2[c])); return Hex(0xE6A23C); }
    }

    private double _runStart;
    private double _runStartForClock() => _runStart;

    public double? TakeReplay() => _cards.TakeReplay();

    public DebriefSummary Summary()
        => new("page", Array.Empty<DebriefTargetSummary>(), 0, 0, 0) { Indicators = _indicators is DebriefIndicator[] a ? a : new List<DebriefIndicator>(_indicators).ToArray(), Kind = KindName, Malfunctions = _malfunctions, PathPoints = _path.Length, RunLine = _runVariant };

    private static void Section(ImDrawListPtr dl, ImFontPtr font, Vector2 p, string text, float to)
    {
        dl.AddText(font, 12f, p, HeadCol, text);
        float w = font.CalcTextSizeA(12f, float.MaxValue, 0f, text).X;
        dl.AddLine(new Vector2(p.X + w + 8f, p.Y + 8f), new Vector2(to, p.Y + 8f), RuleCol, 1f);
    }

    private static void Slot(ImDrawListPtr dl, ImFontPtr font, Vector2 min, Vector2 size)
    {
        dl.AddRectFilled(min, min + size, SlotBg, 3f);
        dl.AddRect(min, min + size, SlotEdge, 3f);
        var tw = font.CalcTextSizeA(11f, float.MaxValue, 0f, FlightSlot);
        dl.AddText(font, 11f, min + new Vector2((size.X - tw.X) * 0.5f, (size.Y - tw.Y) * 0.5f), Dim, FlightSlot);
    }

    private static uint Alpha(uint col, uint a) => (col & 0x00FFFFFFu) | (a << 24);

    /// <summary>The map: the route corridor and its waypoints, the flown path, home, the landing point with its error, each malfunction numbered where it struck. Empty = the labelled slot. 0 B: every point and text was built once.</summary>
    private void DrawMap(ImDrawListPtr dl, ImFontPtr font, Vector2 min)
    {
        var size = new Vector2(SlotW, SlotH);
        if (_path.Length == 0 && _route.Length == 0) { Slot(dl, font, min, size); return; }
        dl.AddRectFilled(min, min + size, MapBg, 3f);
        for (int i = 1; i < 5; i++) dl.AddLine(min + new Vector2(0f, i * SlotH / 5f), min + new Vector2(SlotW, i * SlotH / 5f), MapGrid, 0.6f);
        dl.PushClipRect(min, min + size, true);
        for (int i = 0; i < _route.Length; i++) _routeAbs[i] = min + _route[i];
        if (_route.Length > 1)
        {
            dl.AddPolyline(ref _routeAbs[0], _route.Length, Alpha(BlueCol, 0x38), ImDrawFlags.None, Math.Max(2f, 2f * _routeHalfPx));   // the corridor
            dl.AddPolyline(ref _routeAbs[0], _route.Length, BlueCol, ImDrawFlags.None, 1f);
        }
        for (int i = 0; i < _route.Length; i++) dl.AddText(font, 9.5f, _routeAbs[i] + new Vector2(7f, -13f), Dim, _wpText[i]);
        for (int i = 0; i < _path.Length; i++) _pathAbs[i] = min + _path[i];
        if (_path.Length > 1) dl.AddPolyline(ref _pathAbs[0], _path.Length, White, ImDrawFlags.None, 2f);
        if (_hasHome) { HomePx = min + _home; dl.AddText(font, 12f, HomePx + new Vector2(-6f, -7f), Green, Fa.House); dl.AddText(font, 9.5f, HomePx + new Vector2(9f, -2f), Sub, "home"); }
        if (_hasLand) { LandingPx = min + _land; dl.AddCircle(LandingPx, 5f, VioletCol, 0, 2f); dl.AddText(font, 9.5f, LandingPx + new Vector2(8f, 2f), VioletCol, _landText); }
        for (int i = 0; i < _marks.Length; i++)
        {
            var c = min + _marks[i]; MarkerPx[i] = c;
            dl.AddCircleFilled(c, 9f, _markCol[i]); dl.AddCircle(c, 9f, 0xFF000000u, 0, 1f);
            var tw = font.CalcTextSizeA(11f, float.MaxValue, 0f, _markText[i]);
            dl.AddText(font, 11f, c - tw * 0.5f, 0xFF000000u, _markText[i]);
        }
        dl.PopClipRect();
        dl.AddRect(min, min + size, SlotEdge, 3f);
    }

    /// <summary>The curves: battery % and link % over the run, a coloured band per malfunction (start → end), a tick where the reaction landed. Empty = the labelled slot.</summary>
    private void DrawCurves(ImDrawListPtr dl, ImFontPtr font, Vector2 min, Vector2 size)
    {
        if (_batt.Length == 0) { Slot(dl, font, min, size); return; }
        dl.AddRectFilled(min, min + size, SlotBg, 3f);
        float w = size.X - 2f * CurveMargin, h = size.Y - 2f * CurveMargin;
        for (int i = 0; i < _bands.Length; i++)
        {
            float x0 = min.X + CurveMargin + _bands[i].A * w, x1 = min.X + CurveMargin + _bands[i].B * w; BandPx[i] = (x0, x1);
            dl.AddRectFilled(new Vector2(x0, min.Y), new Vector2(Math.Max(x1, x0 + 2f), min.Y + size.Y), Alpha(_bands[i].Col, 0x2E));
        }
        for (int i = 0; i < _batt.Length; i++)
        {
            _battAbs[i] = new Vector2(min.X + CurveMargin + _batt[i].X * w, min.Y + size.Y - CurveMargin - _batt[i].Y * h);
            _linkAbs[i] = new Vector2(min.X + CurveMargin + _link[i].X * w, min.Y + size.Y - CurveMargin - _link[i].Y * h);
        }
        if (_batt.Length > 1) { dl.AddPolyline(ref _battAbs[0], _batt.Length, GreenCol, ImDrawFlags.None, 1.8f); dl.AddPolyline(ref _linkAbs[0], _link.Length, TealCol, ImDrawFlags.None, 1.4f); }
        for (int i = 0; i < _tickX.Length; i++)
        {
            float x = min.X + CurveMargin + _tickX[i] * w; TickPx[i] = x;
            dl.AddLine(new Vector2(x, min.Y), new Vector2(x, min.Y + size.Y), _tickCol[i], 1.6f);
        }
        dl.AddText(font, 9.5f, min + new Vector2(size.X - 112f, 2f), GreenCol, "battery"); dl.AddText(font, 9.5f, min + new Vector2(size.X - 56f, 2f), TealCol, "link");
        dl.AddText(font, 9f, min + new Vector2(2f, size.Y + 1f), Dim, _t0Text);
        float tw = font.CalcTextSizeA(9f, float.MaxValue, 0f, _t1Text).X;
        dl.AddText(font, 9f, min + new Vector2(size.X - tw - 2f, size.Y + 1f), Dim, _t1Text);
        dl.AddRect(min, min + size, SlotEdge, 3f);
    }

    public void Draw(Vector2 size)
    {
        var o = ImGui.GetCursorScreenPos(); var dl = ImGui.GetWindowDrawList(); var font = ImGui.GetFont();
        Origin = o;
        if (!_begun) return;
        if (StampNow() != _stamp) BuildFlight();   // the drone's log moved (a segment sealed / a point added): rebuild; a steady frame compares three fields
        // the header: how many faults were handled, and the run variant (⏳ the attempt record does not carry it yet — DT-5, drone design §9.5)
        HeaderPx = o + new Vector2(Left, 2f);
        dl.AddText(font, 12.5f, HeaderPx, White, _header);
        float hw = font.CalcTextSizeA(12.5f, float.MaxValue, 0f, _header).X;
        dl.AddText(font, 11.5f, HeaderPx + new Vector2(hw + 16f, 1f), Dim, _runVariant);

        // the indicator table (left) · the flight slot (right)
        Section(dl, font, o + new Vector2(Left, TableTop - 20f), "Indicators", o.X + TableRight);
        float iy = TableTop;
        for (int k = 0; k < _indicators.Count; k++)
        {
            var d = _indicators[k];
            dl.AddText(font, 12f, o + new Vector2(22f, iy), FromRgb(d.IconRgb), d.Glyph);
            dl.AddText(font, 11.5f, o + new Vector2(40f, iy), White, _indicatorText[k]);
            var b0 = o + new Vector2(160f, iy + 2f); dl.AddRectFilled(b0, b0 + new Vector2(70f, 10f), BarBg, 2f);
            if (d.Fill > 0f) dl.AddRectFilled(b0, b0 + new Vector2(70f * Math.Clamp(d.Fill, 0f, 1f), 10f), FromRgb(d.BarRgb), 2f);
            dl.AddText(font, 11.5f, o + new Vector2(236f, iy), White, d.ValueText);
            float tw = font.CalcTextSizeA(10f, float.MaxValue, 0f, d.TargetText).X;
            dl.AddText(font, 10f, new Vector2(o.X + TableRight - tw, o.Y + iy + 1f), Dim, d.TargetText);
            uint mc = d.Met ? Green : Red; var mp = o + new Vector2(TableRight + 6f, iy + 1f);
            dl.AddText(font, 10f, mp, mc, d.Met ? Fa.Check : Fa.Xmark);
            RowRects[k] = (o + new Vector2(Left, iy - 2f), o + new Vector2(TableRight + 20f, iy + RowH - 4f)); BarPx[k] = b0; ValueX[k] = o.X + 236f; TargetRight[k] = o.X + TableRight; MetColour[k] = mc; MetPx[k] = mp;
            iy += RowH;
        }
        Section(dl, font, o + new Vector2(SlotX, TableTop - 20f), FlightTitle, o.X + Math.Min(size.X, SlotX + SlotW));
        var flight0 = o + new Vector2(SlotX, TableTop); DrawMap(dl, font, flight0);
        FlightSlotRect = (flight0, flight0 + new Vector2(SlotW, SlotH));

        // the battery / link slot (full width)
        float ty = Math.Max(iy, TableTop + SlotH) + 18f;
        Section(dl, font, o + new Vector2(Left, ty - 4f), CurvesTitle, o.X + size.X - Left);
        var curves0 = o + new Vector2(Left, ty + 12f); var curvesSize = new Vector2(Math.Max(120f, size.X - 2f * Left), CurvesH);
        DrawCurves(dl, font, curves0, curvesSize);
        CurvesSlotRect = (curves0, curves0 + curvesSize);

        // the malfunction cards
        float cy = ty + 12f + CurvesH + 18f;
        Section(dl, font, o + new Vector2(Left, cy), "Malfunctions", o.X + size.X - Left);
        var cards0 = o + new Vector2(Left, cy + 20f);
        float cardsW = Math.Max(120f, size.X - 2f * Left);
        ImGui.SetCursorScreenPos(cards0);
        _cards.Draw(cardsW);
        int n = _cards.Cards.Count;
        for (int i = 0; i < n; i++) CardRects[i] = (cards0 + new Vector2(0f, i * (MalfunctionCards.CardH + MalfunctionCards.CardGap)), cards0 + new Vector2(cardsW, i * (MalfunctionCards.CardH + MalfunctionCards.CardGap) + MalfunctionCards.CardH));
        CardsRect = (cards0, cards0 + new Vector2(cardsW, Math.Max(0f, n * (MalfunctionCards.CardH + MalfunctionCards.CardGap) - MalfunctionCards.CardGap)));
        ImGui.SetCursorScreenPos(new Vector2(o.X, cards0.Y + CardsRect.Max.Y - CardsRect.Min.Y + 8f));
        ImGui.Dummy(new Vector2(1f, 1f));
    }
}
