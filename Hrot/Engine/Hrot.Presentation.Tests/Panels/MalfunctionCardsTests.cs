using System;
using System.Globalization;
using System.Numerics;
using Fdp.Toolkit.Malfunctions;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-2510 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.3 MD-8, mockup drone-training.svg D3 "Malfunctions") — the FIRST shared debrief part, from hand-made rows (no
/// world): one card per malfunction of the run — its headline, when, how long, the standard and what the trainee did, ✓ / ✗ — a MISSED card leads, the rest in the order they struck;
/// the camera asks for a replay 2 s before it struck (never before the run). 🔴 Red-proof (compiles): the sort taking the met cards first ⇒ the order rail goes red.
/// </summary>
[Collection(ImGuiTestCollection.Name)]
public sealed class MalfunctionCardsTests
{
    private const double RunStart = 100d;
    private static readonly int Gps = MalfunctionKinds.HashOf("drone.gps-loss"), Link = MalfunctionKinds.HashOf("drone.link-loss"), Motor = MalfunctionKinds.HashOf("drone.motor-failure"),
                                Gust = MalfunctionKinds.HashOf("drone.wind-gust");

    /// <summary>A GPS loss at 2:34 answered in 22 s (met); a link loss at 4:19 for 12 s, control re-taken 19 s after it came back (late); a motor failure the instructor repaired first;
    /// a gust still pending when the run ended; and one row from BEFORE the run (not this run's).</summary>
    private static (Malfunctions, MalfunctionReactions) Rows()
    {
        var m = new Malfunctions { NextRowId = 6, Count = 5 };
        m.Rows[0] = new MalfunctionRow { Kind = Link, RowId = 2, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Passed, StartedAt = RunStart + 259, EndedAt = RunStart + 271 };
        m.Rows[1] = new MalfunctionRow { Kind = Gps, RowId = 1, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Passed, StartedAt = RunStart + 154, EndedAt = RunStart + 214 };
        m.Rows[2] = new MalfunctionRow { Kind = Motor, RowId = 3, State = MalfunctionState.Ended, EndedBy = MalfunctionExit.Repaired, StartedAt = RunStart + 300, EndedAt = RunStart + 302 };
        m.Rows[3] = new MalfunctionRow { Kind = Gust, RowId = 4, State = MalfunctionState.Active, StartedAt = RunStart + 320 };
        m.Rows[4] = new MalfunctionRow { Kind = Gps, RowId = 5, State = MalfunctionState.Ended, StartedAt = RunStart - 50, EndedAt = RunStart - 40 };
        var x = new MalfunctionReactions();
        x.Rows[0] = new MalfunctionReaction { RowId = 1, Met = (byte)ReactionVerdict.Met, Seconds = 22f, ReactedAt = RunStart + 176, Since = RunStart + 154, Within = 60f };
        x.Rows[1] = new MalfunctionReaction { RowId = 2, Met = (byte)ReactionVerdict.Missed, Seconds = 19f, ReactedAt = RunStart + 290, Since = RunStart + 271, Within = 15f };
        x.Rows[2] = new MalfunctionReaction { RowId = 3, Met = (byte)ReactionVerdict.Missed, Since = RunStart + 300, Within = 10f };
        x.Rows[3] = new MalfunctionReaction { RowId = 4, Met = (byte)ReactionVerdict.Pending, Within = 5f };
        return (m, x);
    }

    [Fact]
    public void ACardPerMalfunctionOfTheRun_TheMissedLead_InTheOrderTheyStruck()
    {
        var (m, x) = Rows();
        var cards = MalfunctionCards.Build(in m, in x, RunStart);
        Assert.Equal(4, cards.Length);   // the row from before the run is not this run's
        // missed / pending first (link #2, motor #3, gust #4), then the met GPS loss #1
        Assert.Equal(new[] { 2, 3, 4, 1 }, Array.ConvertAll(cards, c => c.Number));
        Assert.Equal(new[] { false, false, false, true }, Array.ConvertAll(cards, c => c.Met));
    }

    [Fact]
    public void EachCard_SaysWhenHowLong_TheStandard_AndWhatHeDid()
    {
        var (m, x) = Rows();
        var cards = MalfunctionCards.Build(in m, in x, RunStart);
        var gps = Array.Find(cards, c => c.Number == 1)!;
        Assert.Equal("#1  GPS LOST · 2:34 · 60 s", gps.Title);
        Assert.Equal("expected: fly in ATTI by eye and land within 60 s (no RTH without GPS)", gps.Expected);
        Assert.Equal("you: brought it down 22 s after it struck ✓", gps.You);
        var link = Array.Find(cards, c => c.Number == 2)!;
        Assert.Equal("#2  LINK LOST · 4:19 · 12 s", link.Title);
        Assert.Equal("you: re-took control 19 s after the link came back — too late ✗", link.You);
        Assert.Equal("you: the instructor ended it before a reaction ✗", Array.Find(cards, c => c.Number == 3)!.You);
        Assert.Equal("you: no reaction before the run ended ✗", Array.Find(cards, c => c.Number == 4)!.You);
        // the camera: 2 s before it struck, never before the run
        Assert.Equal(RunStart + 152, gps.ReplayAt);
        Assert.Equal(MalfunctionCards.ColourOf(link), NodeEditor.Core.Widgets.IconPalette.Error);   // missed: red
        Assert.Equal(MalfunctionCards.ColourOf(gps), NodeEditor.Core.Widgets.Icons.Get("malfunction/gps-loss").Color);   // its kind's colour (the one icon map)
    }

    /// <summary>The texts are language-neutral (R-4221): the same under cs-CZ.</summary>
    [Fact]
    public void TheTexts_AreTheSame_UnderCsCz()
    {
        var was = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
            var (m, x) = Rows();
            var gps = Array.Find(MalfunctionCards.Build(in m, in x, RunStart), c => c.Number == 1)!;
            Assert.Equal("#1  GPS LOST · 2:34 · 60 s", gps.Title);
        }
        finally { CultureInfo.CurrentCulture = was; }
    }

    /// <summary>Drawn in a headless ImGui frame: every card draws, nothing asks a replay until clicked, and a steady frame allocates nothing (R-2084).</summary>
    [Fact]
    public void TheCards_Draw_AndASteadyFrameAllocatesNothing()
    {
        var (m, x) = Rows();
        var part = new MalfunctionCards();
        using var fixture = new ImGuiTestFixture();
        // a world-free Begin: the rows as the drone's registry would hold them
        var w = new Fdp.Core.EntityRepository();
        w.RegisterComponent<Malfunctions>();
        w.RegisterComponent<MalfunctionReactions>();
        var drone = w.CreateEntity();
        w.AddComponent(drone, m);
        w.AddComponent(drone, x);
        part.Begin(w, drone, RunStart);
        Assert.Equal(4, part.Cards.Count);
        long before = 0;
        for (int f = 0; f < 3; f++)
        {
            if (f == 2) before = GC.GetAllocatedBytesForCurrentThread();
            fixture.NewFrame();
            ImGui.Begin("test_cards", ImGuiWindowFlags.NoSavedSettings);
            part.Draw(600f);
            ImGui.End();
            fixture.Render();
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Null(part.TakeReplay());
        w.Dispose();
    }
}
