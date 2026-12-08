using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Malfunctions;
using Fdp.Toolkit.Motion;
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

        // the header: faults handled, the run variant not recorded yet
        Assert.Equal("3 malfunctions · 1 handled to standard", c.Header);
        Assert.Contains("run variant: not recorded yet", c.TextsForTest());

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

        // the flight-history slots: EMPTY and labelled — the expected deviation (waits on FlightSegment)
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
