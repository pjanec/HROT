using System;
using System.IO;
using System.Numerics;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4817 D-1 (DESIGN_Marksmanship_Training §9a, mockup T11 / T12 of <c>marksmanship-engagement-lanes.svg</c>) — the engagement debrief body on a REAL frame (Xvfb): T11 (the verdict box, the four cards) and T12 (Enemy 2: front and back,
/// the rounds, the timings). Measured, not eyeballed (R-4138): every drawn mark is where <c>StandardFigure.Place</c> puts it through the figure's draw transform (<c>MarkErrorPx</c> ≤ 2) and the pixel under it is its colour; the cards have ONE
/// height at ONE y; the chips' fills are the outcome's (down green · hit amber · no-shoot red); a steady <c>Draw</c> allocates 0 B in both views; digits are culture-invariant. The frames go to <c>HROT_RAIL_SHOTS</c> as <c>engagement-t11.png</c> /
/// <c>engagement-t12.png</c>, never committed. 🔴 Red-proof (compiles): the mark's y drawn with <c>+</c> instead of the figure map's <c>−</c> ⇒ the mark-error row goes red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class EngagementDebriefFrameRail
{
    private static void Window(Action body)
    {
        ImGui.SetNextWindowPos(new Vector2(20f, 20f)); ImGui.SetNextWindowSize(new Vector2(720f, 470f));
        ImGui.Begin("Engagement##rail", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);
        body();
        ImGui.End();
    }

    private static uint Abgr(uint rgb) => ImGui.ColorConvertFloat4ToU32(new Vector4(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f));

    [SkippableFact]
    public void T11AndT12_MarksAreWhereTheFigureTablePutsThem_CardsAlign_ChipsAreTheOutcomes_AndEveryViewAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (rows, figs) = EngagementDebriefTests.Rows();
        var model = EngagementDebrief.Build(rows, figs, EngagementDebriefTests.RunStart, "Compound clearance · Expert · M-10 · attempt 2");
        var c = new EngagementDebriefController();
        c.Load(model, EngagementDebriefTests.RunStart);
        string shots = AirCombatLooksRail.ShotsDir();
        using var frame = UiFrameHarness.Begin(780, 520);
        long bytes = 0;
        void Draw(int n = 1, bool measure = false)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() => Window(() =>
                {
                    long before = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
                    c.Draw(new Vector2(700f, 450f));
                    if (measure) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }));
        }

        // ── T11 ──
        Draw(4);
        Assert.Equal(EngagementDebriefController.View.Overview, c.State);
        var px = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "engagement-t11.png"));
        // the cards: one height, one y, one gap
        Assert.Equal(4, c.CardRects.Length);
        for (int i = 0; i < 4; i++)
        {
            var (a, b) = c.CardRects[i];
            Assert.Equal(EngagementDebriefController.CardH, b.Y - a.Y, 0.01f); Assert.Equal(EngagementDebriefController.CardW, b.X - a.X, 0.01f);
            Assert.Equal(c.CardRects[0].Min.Y, a.Y, 0.01f);
            if (i > 0) Assert.Equal(EngagementDebriefController.CardGap, a.X - c.CardRects[i - 1].Max.X, 0.01f);
        }
        // the chips by outcome: down green · down green · hit amber · the civilian's no-shoot RED (a no-shoot figure that was hit)
        uint[] want = { Abgr(0x5BD06A), Abgr(0x5BD06A), Abgr(0xF2C033), Abgr(0xE65555) };
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(want[i], c.ChipFill[i]);
            var (a, b) = c.ChipRects[i]; Assert.True(b.X > a.X + 20f && Math.Abs(b.Y - a.Y - 17f) < 0.01f, "a chip is 17 px high");
            var col = px.Colours[(int)MathF.Round((a.Y + b.Y) * 0.5f) * px.W + (int)MathF.Round(a.X + 5f)];
            uint rgb = want[i]; int er = (int)(rgb & 0xFF), eg = (int)((rgb >> 8) & 0xFF), eb = (int)((rgb >> 16) & 0xFF);
            Assert.True(Math.Abs(col.R - er) < 8 && Math.Abs(col.G - eg) < 8 && Math.Abs(col.B - eb) < 8, $"chip {i}: pixel {col.R},{col.G},{col.B} vs {er},{eg},{eb}");
        }
        // the marks: where Place puts them (the independent mapping), ≤ 2 px, and the pixel under each is white (an enemy) or red (a no-shoot figure)
        var s = c.Summary();
        Assert.All(s.Figures!, f => Assert.InRange(f.MarkErrorPx, 0f, 2f));
        for (int i = 0; i < 4; i++)
        {
            var f = model.Figures[i];
            for (int m = 0; m < f.Marks.Length; m++)
            {
                var (back, pt) = StandardFigure.Place(f.Marks[m].Part, f.Marks[m].Local, f.Marks[m].Face);
                if (back) continue;   // the card shows the FRONT only
                var e = c.FigureCardMap(i).ToPx(pt);
                var col = px.Colours[(int)MathF.Round(e.Y) * px.W + (int)MathF.Round(e.X)];
                if (f.NoShoot) Assert.True(col.R > 200 && col.G < 120 && col.B < 120, $"civilian mark {m}: {col.R},{col.G},{col.B}");
                else Assert.True(col.R > 200 && col.G > 200 && col.B > 200, $"enemy {i} mark {m}: {col.R},{col.G},{col.B}");
            }
        }
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                 // ⭐ HOT PATH — T11, 0 B

        // ── T12: Enemy 2, front and back ──
        c.OpenFigure(1);
        Draw(4);
        Assert.Equal(EngagementDebriefController.View.Figure, c.State);
        var px2 = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "engagement-t12.png"));
        var f2 = c.Summary().Figures![1];
        Assert.Equal("Enemy 2", f2.Name); Assert.InRange(f2.MarkErrorPx, 0f, 2f);
        Assert.True(c.FigureBackMap.Scale > 100f && Math.Abs(c.FigureFrontMap.Scale - c.FigureBackMap.Scale) < 0.001f);   // both views at ONE scale, the mockup's ~150 px/m
        var fig2 = model.Figures[1];
        int front = 0, back2 = 0;
        for (int m = 0; m < fig2.Marks.Length; m++)
        {
            var (back, pt) = StandardFigure.Place(fig2.Marks[m].Part, fig2.Marks[m].Local, fig2.Marks[m].Face);
            var e = (back ? c.FigureBackMap : c.FigureFrontMap).ToPx(pt);
            var col = px2.Colours[(int)MathF.Round(e.Y) * px2.W + (int)MathF.Round(e.X)];
            Assert.True(col.R > 200 && col.G > 200 && col.B > 200, $"T12 mark {m}: {col.R},{col.G},{col.B}");
            if (back) back2++; else front++;
        }
        Assert.Equal((2, 1), (front, back2));   // two on the front, the upper arm R round on the BACK (the mockup's 1 and 3 front, 4 back)
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                 // ⭐ T12, 0 B

        // a click on a card opens its figure; Back to enemies returns
        c.ToOverview(); Draw(3);
        var (k0, k1) = c.CardRects[2]; var mid = (k0 + k1) * 0.5f;
        void Pos(Vector2 p) { ImGui.GetIO().AddMousePosEvent(p.X, p.Y); Raylib_cs.Raylib.SetMousePosition((int)MathF.Round(p.X), (int)MathF.Round(p.Y)); }
        frame.Step(() => Window(() => { Pos(mid); c.Draw(new Vector2(700f, 450f)); }));
        frame.Step(() => Window(() => { Pos(mid); ImGui.GetIO().AddMouseButtonEvent(0, true); c.Draw(new Vector2(700f, 450f)); }));
        frame.Step(() => Window(() => { Pos(mid); ImGui.GetIO().AddMouseButtonEvent(0, false); c.Draw(new Vector2(700f, 450f)); }));
        Draw(3);
        Assert.Equal((EngagementDebriefController.View.Figure, 2), (c.State, c.FigureIndex));
        Draw(1); Assert.Equal(3, c.Summary().Figures![2].Rounds);
        // the texts are culture-invariant: no decimal commas anywhere in what is drawn
        foreach (var t in c.TextsForTest()) Assert.DoesNotContain(',', t);
    }
}
