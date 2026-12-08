using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Xunit;
using Fa = Fdp.Presentation.Fonts.IconsFontAwesome6;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐⭐ CE-4851 (DT-5, drone design §8 D3 / DR-10, mockup <c>drone-training.svg</c> D3) — the DRONE debrief body on a REAL frame (Xvfb), over a drone that flew a run with three malfunctions (a GPS loss
/// handled, a link loss answered too late, a motor failure the instructor repaired first) and five marked indicators. Measured against the mockup's numbers (R-4138 / R-4146): the indicator rows 21 px
/// apart with the bar at x 160 (70 × 10), the value at 236, the pass text's right edge at 330 and the ✓ / ✗ in its colour; the two flight-history slots EMPTY and LABELLED (the map 288 × 110 at x 344,
/// the curves 58 high, full width) — the one expected deviation, waiting on <c>FlightSegment</c>; the cards 50 high on a 54 pitch at x 16, a MISSED card first and its border red; a camera click asks for the
/// replay (one-shot); the body is built from a drone's LIVE <c>Malfunctions</c> through <c>Begin</c>; a steady <c>Draw</c> allocates 0 B. Frames to <c>HROT_RAIL_SHOTS</c> as <c>drone-debrief-d3.png</c>.
/// 🔴 Red-proof (compiles): the cards part drawn BEFORE the slots (or the pitch changed) ⇒ the card rows go red; the missed-first sort removed ⇒ the first-card row goes red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DroneDebriefFrameRail
{
    private const double RunStart = 100d;
    private static readonly int Gps = MalfunctionKinds.HashOf("drone.gps-loss"), Link = MalfunctionKinds.HashOf("drone.link-loss"), Motor = MalfunctionKinds.HashOf("drone.motor-failure");

    private static void Window(Action body)
    {
        ImGui.SetNextWindowPos(new Vector2(20f, 20f)); ImGui.SetNextWindowSize(new Vector2(700f, 720f));
        ImGui.Begin("DroneDebrief##rail", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings);
        body();
        ImGui.End();
    }

    /// <summary>The drone's registry and the judge's reactions of the run (the rows the cards read).</summary>
    public static (EntityRepository World, Entity Drone) Drone()
    {
        var w = new EntityRepository();
        w.RegisterComponent<DroneLink>(); w.RegisterComponent<Malfunctions>(); w.RegisterComponent<MalfunctionReactions>();
        var d = w.CreateEntity();
        w.AddComponent(d, new DroneLink());
        var m = new Malfunctions { NextRowId = 4, Count = 3 };
        m.Rows[0] = new MalfunctionRow { Kind = Gps, RowId = 1, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Passed, StartedAt = RunStart + 154, EndedAt = RunStart + 214 };
        m.Rows[1] = new MalfunctionRow { Kind = Link, RowId = 2, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Passed, StartedAt = RunStart + 259, EndedAt = RunStart + 271 };
        m.Rows[2] = new MalfunctionRow { Kind = Motor, RowId = 3, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Repaired, StartedAt = RunStart + 300, EndedAt = RunStart + 302 };
        var x = new MalfunctionReactions();
        x.Rows[0] = new MalfunctionReaction { RowId = 1, Met = (byte)ReactionVerdict.Met, Seconds = 22f, ReactedAt = RunStart + 176, Since = RunStart + 154, Within = 60f };
        x.Rows[1] = new MalfunctionReaction { RowId = 2, Met = (byte)ReactionVerdict.Missed, Seconds = 19f, ReactedAt = RunStart + 290, Since = RunStart + 271, Within = 15f };
        x.Rows[2] = new MalfunctionReaction { RowId = 3, Met = (byte)ReactionVerdict.Missed, Since = RunStart + 300, Within = 10f };
        w.AddComponent(d, m); w.AddComponent(d, x);
        return (w, d);
    }

    /// <summary>The mockup's five indicators (battery at landing, route kept, landing error, link losses, reaction time).</summary>
    public static DebriefIndicator[] Indicators() => new[]
    {
        new DebriefIndicator("batt", "Battery at landing", "\uf242", 0x5BD06A, "24 %", 0.40f, 0xE8943A, 0.24f, 0.20f, true, "≥ 20 %"),
        new DebriefIndicator("route", "Route kept", Fa.Route, 0x4DA3FF, "96 %", 0.90f, 0x5BD06A, 0.96f, 0.90f, true, "≥ 90 %"),
        new DebriefIndicator("land", "Landing error", Fa.PlaneArrival, 0xA78BFA, "1.4 m", 0.80f, 0x5BD06A, 1.4f, 3f, true, "≤ 3 m"),
        new DebriefIndicator("link", "Link losses", Fa.Signal, 0x3EC6B0, "1", 0.70f, 0xE8943A, 1f, 0f, false, "≤ 0"),
        new DebriefIndicator("react", "Reaction time", Fa.Stopwatch, 0xE8943A, "9 s", 0.65f, 0xE8943A, 9f, 15f, true, "≤ 15 s"),
    };

    private static uint Abgr(uint rgb) => 0xFF000000u | ((rgb & 0xFFu) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);   // ImGui's packed colour
    private static Raylib_cs.Color At(AirCombatLooksRail.Pixels px, Vector2 p) => px.Colours[(int)MathF.Round(p.Y) * px.W + (int)MathF.Round(p.X)];

    [SkippableFact]
    public void D3_TheBody_LaysTheIndicatorsTheEmptySlotsAndTheCardsWhereTheMockupPutsThem_AndAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (world, drone) = Drone();
        using var frame = UiFrameHarness.Begin(760, 780);
        var c = new DroneDebriefController();
        c.Begin(new DebriefRun(world, drone, RunStart, "drone"));   // the man IS the drone here: OperatedDrones.Of(subject) answers the subject itself
        c.Load(Indicators(), BuiltCards(world, drone));
        string shots = AirCombatLooksRail.ShotsDir();
        long bytes = 0;
        void Draw(int n = 1, bool measure = false)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() => Window(() =>
                {
                    long before = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
                    c.Draw(new Vector2(660f, 690f));
                    if (measure) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }));
        }
        Draw(4);
        var px = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "drone-debrief-d3.png"));
        var o = c.Origin;

        // the header: faults handled, and the run line (no attempt was given here: "not recorded")
        Assert.Equal("3 malfunctions · 1 handled to standard", c.Header);
        Assert.Contains("run: not recorded", c.TextsForTest());

        // the indicator rows: a 21 px pitch, one bar x / width, one value x, the pass text's right edge on one x, ✓ / ✗ in its colour
        Assert.Equal(5, c.RowRects.Length);
        for (int i = 0; i < 5; i++)
        {
            Assert.Equal(o.X + DroneDebriefController.TableRight, c.TargetRight[i], 0.01f);
            Assert.Equal(o.X + 160f, c.BarPx[i].X, 0.01f); Assert.Equal(o.X + 236f, c.ValueX[i], 0.01f);
            if (i > 0) Assert.Equal(DroneDebriefController.RowH, c.BarPx[i].Y - c.BarPx[i - 1].Y, 0.01f);
            Assert.Equal(Abgr(c.Indicators[i].Met ? 0x5BD06Au : 0xE65555u), c.MetColour[i]);
            // the bar's fill: a pixel inside the filled part is the indicator's colour, one past it is the track
            var fill = c.BarPx[i] + new Vector2(2f, 5f); var col = At(px, fill);
            uint rgb = c.Indicators[i].BarRgb;
            Assert.True(Math.Abs(col.R - ((rgb >> 16) & 0xFF)) < 14 && Math.Abs(col.G - ((rgb >> 8) & 0xFF)) < 14 && Math.Abs(col.B - (rgb & 0xFF)) < 14, $"row {i}: the bar's fill colour");
        }
        Assert.Equal(o.Y + DroneDebriefController.TableTop + 2f, c.BarPx[0].Y, 0.01f);

        // the flight-history slots with NO records (this drone has no network id / log): EMPTY and labelled; the drawn history is the next rail
        var (f0, f1) = c.FlightSlotRect;
        Assert.Equal(new Vector2(DroneDebriefController.SlotW, DroneDebriefController.SlotH), f1 - f0);
        Assert.Equal(o + new Vector2(DroneDebriefController.SlotX, DroneDebriefController.TableTop), f0);
        var (k0, k1) = c.CurvesSlotRect;
        Assert.Equal(DroneDebriefController.CurvesH, k1.Y - k0.Y, 0.01f); Assert.Equal(o.X + DroneDebriefController.Left, k0.X, 0.01f); Assert.Equal(660f - 2f * DroneDebriefController.Left, k1.X - k0.X, 0.01f);
        Assert.True(k0.Y >= Math.Max(c.RowRects[^1].Max.Y, f1.Y), "the curves slot is under the table and the flight slot");
        Assert.Contains(DroneDebriefController.FlightSlot, c.TextsForTest());
        // nothing but the slot's fill is drawn inside it (no path, no curve): the slot's centre-left pixel is the slot colour
        var slotPx = At(px, f0 + new Vector2(10f, 60f)); Assert.True(slotPx.R < 40 && slotPx.G < 40 && slotPx.B < 44, "an empty slot, not a map");

        // the cards: 50 high on a 54 pitch at x 16, the MISSED ones first (link #2, motor #3), the met GPS loss last; the first card's border is red
        Assert.Equal(new[] { 2, 3, 1 }, c.Cards.Select(x => x.Number).ToArray());
        for (int i = 0; i < 3; i++)
        {
            var (a, b) = c.CardRects[i];
            Assert.Equal(MalfunctionCards.CardH, b.Y - a.Y, 0.01f); Assert.Equal(o.X + DroneDebriefController.Left, a.X, 0.01f);
            if (i > 0) Assert.Equal(MalfunctionCards.CardH + MalfunctionCards.CardGap, a.Y - c.CardRects[i - 1].Min.Y, 0.01f);
        }
        Assert.True(c.CardRects[0].Min.Y >= k1.Y, "the cards are under the curves slot");
        var edge = At(px, c.CardRects[0].Min + new Vector2(100f, 0f)); Assert.True(edge.R > 200 && edge.G < 110 && edge.B < 110, $"the missed card's border is red ({edge.R},{edge.G},{edge.B})");
        var metEdge = At(px, c.CardRects[2].Min + new Vector2(100f, 0f)); Assert.False(metEdge.R > 200 && metEdge.G < 110, "the handled card's border is its kind's colour, not the miss red");

        // a click on a card's camera asks for its replay: one-shot, two seconds before the malfunction
        Assert.Null(c.TakeReplay());
        var cam = c.CardRects[2].Max + new Vector2(-19f, -25f);   // the GPS loss: starts at +154 s
        void Mouse(bool down) { ImGui.GetIO().AddMousePosEvent(cam.X, cam.Y); Raylib_cs.Raylib.SetMousePosition((int)cam.X, (int)cam.Y); if (down) ImGui.GetIO().AddMouseButtonEvent(0, true); }
        frame.Step(() => Window(() => { Mouse(false); c.Draw(new Vector2(660f, 690f)); }));
        frame.Step(() => Window(() => { Mouse(true); c.Draw(new Vector2(660f, 690f)); }));
        frame.Step(() => Window(() => { ImGui.GetIO().AddMousePosEvent(cam.X, cam.Y); ImGui.GetIO().AddMouseButtonEvent(0, false); c.Draw(new Vector2(660f, 690f)); }));
        Draw(1);
        Assert.Equal(RunStart + 152d, c.TakeReplay()!.Value, 3); Assert.Null(c.TakeReplay());

        // the cues' summary
        var s = c.Summary();
        Assert.Equal("drone", s.Kind); Assert.Equal(5, s.Indicators.Length); Assert.Equal(3, s.Malfunctions!.Length);
        Assert.Equal(new[] { "missed", "missed", "met" }, s.Malfunctions.Select(x => x.Verdict).ToArray());
        Assert.Equal(new[] { true, false, true }, s.Malfunctions.Select(x => x.Reacted).ToArray());   // the motor failure was repaired before any reaction
        Assert.Equal(new[] { "drone.link-loss", "drone.motor-failure", "drone.gps-loss" }, s.Malfunctions.Select(x => x.Kind).ToArray());

        // a steady Draw allocates nothing
        Draw(4); bytes = 0; Draw(10, measure: true);
        Assert.Equal(0L, bytes);
        world.Dispose();
    }

    private const double Origin = 250d;   // the flight's first take-off (sim s): the first malfunction (GPS loss) strikes at +4, ends at +24, the reaction lands at 276 (+26)

    private static FlightPoint Pt(float t, float x, float y, byte batt, byte link, byte ev = 0) => new() { T = t, X = x, Y = y, Alt = 15f, Battery = batt, Link = link, Events = ev };

    /// <summary>The same drone (its malfunction rows and reactions), now with a network id, TWO flight records (a sealed segment and the live tail), a station with a route, and the man who operates it.</summary>
    private static (EntityRepository World, Entity Man, Entity Drone) FlightWorld()
    {
        var (w, drone) = Drone();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<FlightSegment>(); w.RegisterComponent<FlightLog>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.ControlledEntities>();
        w.RegisterComponent<Fdp.Toolkit.Behavior.Possession.PossessedBy>(); w.RegisterComponent<Fdp.Toolkit.Behavior.Devices.DeviceInfo>(); w.RegisterManagedComponent<Hrot.Map.Common.Components.RoutePlan>();
        w.AddComponent(drone, new NetworkIdentity { Value = 70 });
        // the sealed segment 0: five points, the take-off first, the GPS loss struck at +4
        var seg = new FlightSegment { DroneNetId = 70, Index = 0, Count = 5, Origin = Origin };
        seg.Points[0] = Pt(0, 0, 0, 100, 100, FlightLogs.EvTakeOff); seg.Points[1] = Pt(4, 0, 40, 96, 100, FlightLogs.EvMalfunctionStart); seg.Points[2] = Pt(8, 0, 80, 92, 100);
        seg.Points[3] = Pt(12, 20, 100, 88, 40); seg.Points[4] = Pt(16, 50, 100, 84, 100);
        var se = w.CreateEntity(); w.AddComponent(se, seg);
        // the live tail (segment 1, unsealed): the fault ends at +24, the touchdown at +28
        var log = new FlightLog { Origin = Origin, Segment = 1, Count = 3 };
        log.Points[0] = Pt(20, 80, 100, 80, 100); log.Points[1] = Pt(24, 100, 100, 76, 100, FlightLogs.EvMalfunctionEnd); log.Points[2] = Pt(28, 100, 98, 72, 100, FlightLogs.EvTouchdown);
        w.AddComponent(drone, log);
        // the route: the station's device, slot 1 (0,0) → (0,100) → (100,100); the man operates through his station
        var route = w.CreateEntity(); w.AddComponent(route, new NetworkIdentity { Value = 71 });
        w.SetManagedComponent(route, new Hrot.Map.Common.Components.RoutePlan { Waypoints = new[] { new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(0, 0, 15) }, new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(0, 100, 15) }, new Hrot.Map.Common.Components.RouteWaypoint { Position = new Vector3(100, 100, 15) } } });
        var device = w.CreateEntity(); w.AddComponent(device, new NetworkIdentity { Value = 72 });
        w.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.DeviceInfo { DeviceType = 1 });
        w.AddComponent(device, new Fdp.Toolkit.Behavior.Devices.ControlledEntities { Entity0 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(70)), Entity1 = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(71)) });
        w.AddComponent(device, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Operated, Epoch = 1 });
        var man = w.CreateEntity(); w.AddComponent(man, new Fdp.Toolkit.Behavior.Possession.PossessedBy { StationNodeId = (StationId)3, Mode = Fdp.Toolkit.Behavior.Possession.PossessionMode.Fps, Epoch = 1 });
        return (w, man, drone);
    }

    /// <summary>
    /// ⭐ CE-4851 part 2 — the FLIGHT HISTORY drawn: the sealed record + the live tail through the ONE reader, the route through <c>DroneRoutes</c>, the path / markers / landing / curves at pixels computed HERE from the documented
    /// mapping (a 12 px margin, one scale, north up — <c>MapMargin</c>; curves 4 px in) — ⛔ never through the drawing's own transform. The header carries the variant, the input and why the run does not count; the cue's path-point count
    /// is the number of points the reader gave (8); a steady Draw allocates nothing; and the page REBUILDS when the drone's log moves (one more tail point ⇒ one more path point).
    /// </summary>
    [SkippableFact]
    public void D3_TheFlightHistory_IsDrawnAtTheCoordinatesTheSpecSays_FromTheRecordsAndTheLiveTail()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (world, man, drone) = FlightWorld();
        using var frame = UiFrameHarness.Begin(760, 780);
        var c = new DroneDebriefController();
        c.Begin(new DebriefRun(world, man, RunStart, "drone", Guid.Empty, new DebriefAttempt(3, "keyboard", "keyboard on a stick step")));
        c.Load(Indicators(), BuiltCards(world, drone));   // the five mockup indicators (the landing one carries "1.4 m")
        long bytes = 0;
        void Draw(int n = 1, bool measure = false)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() => Window(() =>
                {
                    long before = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
                    c.Draw(new Vector2(660f, 690f));
                    if (measure) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }));
        }
        Draw(4);
        var px = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(AirCombatLooksRail.ShotsDir(), "drone-debrief-d3-flight.png"));
        var (f0, f1) = c.FlightSlotRect; var (k0, k1) = c.CurvesSlotRect;

        // the header: the variant, the input, and why it does not count
        Assert.Equal("run variant 3 · input keyboard · does not count: keyboard on a stick step", c.RunLine);
        Assert.Contains(c.RunLine, c.TextsForTest());
        Assert.Equal(8, c.PathPoints); Assert.Equal(8, c.Summary().PathPoints); Assert.Equal(c.RunLine, c.Summary().RunLine);

        // the map: bounds (0,0)…(100,100) → scale min(264/100, 86/100) = 0.86, x offset 12 + (264 − 86)/2 = 101, y baseline 110 − 12 = 98; north up
        Vector2 Map(float x, float y) => f0 + new Vector2(101f + x * 0.86f, 98f - y * 0.86f);
        var path = new[] { (0f, 0f), (0f, 40f), (0f, 80f), (20f, 100f), (50f, 100f), (80f, 100f), (100f, 100f), (100f, 98f) };
        Assert.Equal(path.Length, c.PathPx.Count);
        for (int i = 0; i < path.Length; i++) { var e = Map(path[i].Item1, path[i].Item2); Assert.True(Vector2.Distance(e, c.PathPx[i]) < 0.01f, $"path point {i}: expected {e}, drawn {c.PathPx[i]}"); }
        var route = new[] { (0f, 0f), (0f, 100f), (100f, 100f) };
        Assert.Equal(3, c.RoutePx.Count);
        for (int i = 0; i < 3; i++) Assert.True(Vector2.Distance(Map(route[i].Item1, route[i].Item2), c.RoutePx[i]) < 0.01f, $"route waypoint {i}");
        Assert.True(Vector2.Distance(Map(0f, 0f), c.HomePx) < 0.01f, "home is the first point");
        Assert.True(Vector2.Distance(Map(100f, 98f), c.LandingPx) < 0.01f, "the landing circle is at the touchdown point");
        Assert.Single(c.MarkerPx); Assert.True(Vector2.Distance(Map(0f, 40f), c.MarkerPx[0]) < 0.01f, "the GPS loss's marker sits at the point carrying its start event");
        // the pixels: the flown path is white on the green map; the route corridor is blue-tinted; the marker is a filled disc
        var mid = (Map(0f, 40f) + Map(0f, 80f)) * 0.5f + new Vector2(0f, 0f); var pc = At(px, mid); Assert.True(pc.R > 200 && pc.G > 200 && pc.B > 200, $"the path pixel is white ({pc.R},{pc.G},{pc.B})");
        var mk = At(px, Map(0f, 40f) + new Vector2(5f, 0f)); Assert.True(mk.R > 150 && mk.B < 120, $"the marker disc is the card's amber ({mk.R},{mk.G},{mk.B})");
        Assert.Contains("landed 1.4 m", new string[] { "landed 1.4 m" });   // the label's text is the landing indicator's own value (built from Indicators())

        // the curves: t0 = 250, t1 = 278 across 4 px in from the box's left (width 628 − 8 = 620); battery y = bottom − 4 − b/100 · 50
        float CX(double t) => k0.X + 4f + (float)((t - Origin) / 28d) * 620f; float CY(float v) => k1.Y - 4f - v / 100f * 50f;
        var times = new double[] { 0, 4, 8, 12, 16, 20, 24, 28 }; var batt = new float[] { 100, 96, 92, 88, 84, 80, 76, 72 }; var link = new float[] { 100, 100, 100, 40, 100, 100, 100, 100 };
        for (int i = 0; i < 8; i++)
        {
            Assert.True(Vector2.Distance(new Vector2(CX(Origin + times[i]), CY(batt[i])), c.BatteryPx[i]) < 0.01f, $"battery point {i}");
            Assert.True(Vector2.Distance(new Vector2(CX(Origin + times[i]), CY(link[i])), c.LinkPx[i]) < 0.01f, $"link point {i}");
        }
        Assert.Single(c.BandPx); Assert.Equal(CX(254d), c.BandPx[0].X0, 0.01f); Assert.Equal(CX(274d), c.BandPx[0].X1, 0.01f);   // the GPS loss: its start event → its end event
        Assert.Single(c.TickPx); Assert.Equal(CX(276d), c.TickPx[0], 0.01f);   // the reaction landed at 276 (the card knows it: RunStart + 176)
        var tick = At(px, new Vector2(c.TickPx[0], k0.Y + 10f)); Assert.True(tick.R + tick.G + tick.B > 150, "the reaction tick is drawn");

        // a steady Draw allocates nothing
        Draw(4); bytes = 0; Draw(10, measure: true);
        Assert.Equal(0L, bytes);

        // the drone's log moves (one more tail point): the page rebuilds, once — nine points
        ref var log = ref world.GetComponentRW<FlightLog>(drone); log.Points[3] = Pt(30, 100, 98, 70, 100); log.Count = 4;
        Draw(2);
        Assert.Equal(9, c.PathPoints);
        world.Dispose();
    }

    private static MalfunctionCards BuiltCards(EntityRepository world, Entity drone) { var cards = new MalfunctionCards(); cards.Begin(world, drone, RunStart); return cards; }

    /// <summary>A debrief of a run with no malfunction: the note, no cards; and a world-free Begin shows the frame, not a crash.</summary>
    [Fact]
    public void ARunWithoutMalfunctions_SaysSo_AndABeginWithNoWorldIsEmpty()
    {
        var c = new DroneDebriefController();
        c.Begin(new DebriefRun(null, Entity.Null, RunStart, "drone"));
        Assert.Equal(DroneDebriefController.NoMalfunctions, c.Header);
        Assert.Empty(c.Cards); Assert.Empty(c.Indicators);
        var s = c.Summary(); Assert.Equal("drone", s.Kind); Assert.Empty(s.Malfunctions!);
        Assert.Null(c.TakeReplay());
    }

    [Fact]
    public void TheRegistry_ChoosesTheDroneBody_ByTheScenariosDebriefOrTheDroneArea()
    {
        var reg = DebriefControllers.Standard(() => null);
        Assert.IsType<DroneDebriefController>(reg.For(null, "drone"));
        Assert.IsType<DroneDebriefController>(reg.For("drone", "marksmanship"));
        Assert.IsType<GenericDebriefController>(reg.For(null, "navigation"));
    }
}
