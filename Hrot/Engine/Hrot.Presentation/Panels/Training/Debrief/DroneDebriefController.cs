using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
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

    private IReadOnlyList<DebriefIndicator> _indicators = Array.Empty<DebriefIndicator>();
    private MalfunctionCards _cards = new();
    private string _header = "", _runVariant = "run variant: not recorded yet";
    private string[] _indicatorText = Array.Empty<string>();
    private DebriefMalfunction[] _malfunctions = Array.Empty<DebriefMalfunction>();
    private bool _begun;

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
    }

    public double? TakeReplay() => _cards.TakeReplay();

    public DebriefSummary Summary()
        => new("page", Array.Empty<DebriefTargetSummary>(), 0, 0, 0) { Indicators = _indicators is DebriefIndicator[] a ? a : new List<DebriefIndicator>(_indicators).ToArray(), Kind = KindName, Malfunctions = _malfunctions };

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

    public void Draw(Vector2 size)
    {
        var o = ImGui.GetCursorScreenPos(); var dl = ImGui.GetWindowDrawList(); var font = ImGui.GetFont();
        Origin = o;
        if (!_begun) return;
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
        var flight0 = o + new Vector2(SlotX, TableTop); Slot(dl, font, flight0, new Vector2(SlotW, SlotH));
        FlightSlotRect = (flight0, flight0 + new Vector2(SlotW, SlotH));

        // the battery / link slot (full width)
        float ty = Math.Max(iy, TableTop + SlotH) + 18f;
        Section(dl, font, o + new Vector2(Left, ty - 4f), CurvesTitle, o.X + size.X - Left);
        var curves0 = o + new Vector2(Left, ty + 12f); var curvesSize = new Vector2(Math.Max(120f, size.X - 2f * Left), CurvesH);
        Slot(dl, font, curves0, curvesSize);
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
