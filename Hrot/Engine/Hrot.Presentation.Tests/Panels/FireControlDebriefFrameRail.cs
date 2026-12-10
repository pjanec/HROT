using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.ScenarioRules;
using Hrot.UI.Common.Rules;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4825 FC-S2 (DESIGN_Fire_Control_Training §7 / F7-6, mockup <c>fire-control-debrief.svg</c> F1 / F2) — the fire-control debrief body on a REAL frame (Xvfb): F1 (the verdict box, the range map, a card per target, a timeline lane per target)
/// and F2 (a mover opened: its outline with the hits and misses at <c>FaceX / FaceY</c>, the tracking chart, the burst table). Measured, not eyeballed (R-4138): the range map is 574 × 320 at the mockup's offset, the cards share one y / height / width / gap,
/// the timeline lanes share one x / width / height and a 22 px pitch, a badge's pixel is its target's colour, a shot's pixel on the map is green (hit) or red (miss) where the map's own transform puts it, the outline's marks are at the plane map's
/// pixels (the hit green, the miss red); a steady <c>Draw</c> allocates 0 B in both views; the frames go to <c>HROT_RAIL_SHOTS</c> as <c>fire-control-f1.png</c> / <c>fire-control-f2.png</c>, never committed.
/// 🔴 Red-proof (compiles): the map's y drawn with <c>+</c> instead of <c>−</c> for a shot's forward distance ⇒ the shot-pixel row goes red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class FireControlDebriefFrameRail
{
    private const double RunStart = 100d;

    private static void Window(Action body)
    {
        ImGui.SetNextWindowPos(new Vector2(20f, 20f)); ImGui.SetNextWindowSize(new Vector2(1000f, 960f));
        ImGui.Begin("FireControl##rail", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground);
        body();
        ImGui.End();
    }

    private static (int R, int G, int B) Rgb(uint rgb) => ((int)((rgb >> 16) & 0xFF), (int)((rgb >> 8) & 0xFF), (int)(rgb & 0xFF));
    private static bool Near(Raylib_cs.Color c, (int R, int G, int B) e, int tol = 10) => Math.Abs(c.R - e.R) <= tol && Math.Abs(c.G - e.G) <= tol && Math.Abs(c.B - e.B) <= tol;

    /// <summary>The mockup's course in miniature: two static vehicles, two movers (a tracking ring), a fleeting one (two windows), a man on a window panel and a no-fire vehicle never fired at; shots spread over 400 … 1000 m.</summary>
    /// <summary>The fleeting target's path (world metres): exposed 60–66 and 72–77 s, so the segments at 66–72 s are hidden (dotted).</summary>
    internal static readonly (double At, float X, float Y)[] FleetingPath = { (RunStart + 60, -300f, 700f), (RunStart + 63, -250f, 700f), (RunStart + 66, -200f, 700f), (RunStart + 69, -150f, 700f), (RunStart + 72, -100f, 700f), (RunStart + 75, -50f, 700f), (RunStart + 78, 0f, 700f) };

    public static FireControlDebrief SampleModel() => Sample().Model;

    /// <summary>The same course with REAL marked measures in the world (the table of F1): four measures of the man, each with its target and score — lower-is-better ones (tracking, bursts) and higher-is-better (hit ratio, procedure).</summary>
    public static (FireControlDebrief Model, EntityRepository World, Entity Man) Sample()
    {
        var (w, man, g1, _) = FireControlDebriefTests.World(); double t = RunStart;
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<ObjectiveStatus>(); w.RegisterComponent<ObjectiveLinks>(); w.RegisterComponent<EntityInfo>();
        w.AddComponent(man, new NetworkIdentity(1)); w.AddComponent(man, new EntityInfo { Name = new FixedString64("trainee"), ForceId = ForceId.Friend });
        var marks = IndicatorMarks.Of(w);
        void Measure(int id, string title, float value, float target, float score, IndicatorMark mark)
        {
            var e = w.CreateEntity(); w.AddComponent(e, new NetworkIdentity(50 + id));
            w.AddComponent(e, new ObjectiveStatus { Title = new FixedString64(title), Kind = new FixedString32("Sample"), Role = ObjectiveRole.Measure, State = ObjectiveState.Active, Owner = ForceId.Friend, Scored = 1, Value = value, Target = target, Score = score });
            w.AddComponent(e, new ObjectiveLinks { Parent = new EntityRef(0), Subject = new EntityRef(1) });
            marks.Seed(e, mark);
        }
        Measure(1, "Hit ratio", 0.71f, 0.6f, 1f, new IndicatorMark("hit", "Hit ratio", "crosshairs", "ratio", 1f, 0f, true));
        Measure(2, "Tracking error", 23.9f, 15f, 0.63f, new IndicatorMark("track", "Tracking error", "arrows-up-down-left-right", "mrad", 5f, 40f, true));
        Measure(3, "Burst discipline", 1.6f, 5f, 1f, new IndicatorMark("burst", "Burst discipline", "fire", "rds", 3f, 8f, true));
        Measure(4, "Procedure order", 0.83f, 1f, 0.83f, new IndicatorMark("proc", "Procedure order", "list-check", "ratio", 1f, 0f, true));
        var t1 = FireControlDebriefTests.Row(w, "Truck 1", false, default, new[] { t + 2, }, new[] { t + 20 }, vehicle: true, path: new[] { (t + 1, -40f, 400f) });
        var t2 = FireControlDebriefTests.Row(w, "Truck 2", false, default, new[] { t + 10 }, new[] { t + 30 }, vehicle: true, path: new[] { (t + 1, 110f, 800f) });
        var mrad = new float[24]; for (int i = 0; i < mrad.Length; i++) mrad[i] = 40f - i * 1.4f;
        var t3 = FireControlDebriefTests.Row(w, "Mover 20", false, default, new[] { t + 30 }, new[] { t + 52 }, mrad, t + 36d, vehicle: true, path: new[] { (t + 28, -200f, 600f), (t + 34, -150f, 600f), (t + 40, -100f, 600f), (t + 46, -50f, 600f), (t + 52, 0f, 600f) });
        var t4 = FireControlDebriefTests.Row(w, "Mover 35", false, default, new[] { t + 50 }, new[] { t + 78 }, mrad, t + 56d, vehicle: true, path: new[] { (t + 49, 240f, 900f), (t + 56, 210f, 900f), (t + 64, 150f, 900f), (t + 78, 120f, 900f) });
        var t5 = FireControlDebriefTests.Row(w, "Fleeting", false, default, new[] { t + 60, t + 72 }, new[] { t + 66, t + 77 }, vehicle: true, path: FleetingPath);
        var w1 = FireControlDebriefTests.Row(w, "Window B2", false, default, new[] { t + 80 }, new[] { t + 97 }, path: new[] { (t + 80, 260f, 1000f) });
        var n1 = FireControlDebriefTests.Row(w, "No-fire", true, default, new[] { t + 5 }, new[] { t + 95 }, vehicle: true, path: new[] { (t + 5, 0f, 500f) });
        void At(Entity f, double dt, bool hit, byte part, float xm, float ym, float lat, float fwd, int fx = 0, int fy = 0)
            => FireControlDebriefTests.Shot(w, man, f, t + dt, hit, g1, part, xm, ym, faceXmm: fx, faceYmm: fy, origin: new Vector3(lat, fwd, 1f), planeWmm: (short)(f == t3 ? 4000 : 4500), planeHmm: (short)(f == t3 ? 1800 : 2000));
        At(t1, 5.0, true, AimedShot.NoPart, 0.4f, 0.2f, -40f, 400f); At(t1, 5.1, true, AimedShot.NoPart, -0.6f, -0.1f, -40f, 400f);
        At(t2, 14.0, true, AimedShot.NoPart, 0.9f, 0.5f, 110f, 800f); At(t2, 14.1, false, AimedShot.NoPart, 0, 0, 110f, 800f, 2600, 300); At(t2, 14.2, true, AimedShot.NoPart, -0.3f, 0.4f, 110f, 800f);
        At(t3, 36.0, false, AimedShot.NoPart, 0, 0, -150f, 600f, -3200, 200); At(t3, 36.1, true, AimedShot.NoPart, 0.2f, 0.1f, -120f, 600f); At(t3, 40.0, true, AimedShot.NoPart, 0.5f, -0.2f, -60f, 600f); At(t3, 40.1, true, AimedShot.NoPart, 0.1f, 0.3f, -50f, 600f);
        At(t4, 56.0, false, AimedShot.NoPart, 0, 0, 220f, 900f, 3600, -900); At(t4, 56.1, false, AimedShot.NoPart, 0, 0, 200f, 900f, 3000, 1300); At(t4, 62.0, true, AimedShot.NoPart, -0.2f, 0.2f, 160f, 900f);
        At(t5, 62.0, true, AimedShot.NoPart, 0.1f, 0.1f, -260f, 700f); At(t5, 74.0, false, AimedShot.NoPart, 0, 0, -220f, 700f, 1000, 100);
        At(w1, 85.0, true, 4, 0f, 0f, 260f, 1000f); At(w1, 88.0, false, 0xFF, 0, 0, 250f, 1000f, 600, 50);
        foreach (var f in new[] { t1, t2, t3, t4, t5, w1, n1 }) w.DestroyEntity(f);
        return (FireControlDebrief.FromWorld(w, man, RunStart, default, "Movers 2 · Qualification · attempt 1"), w, man);
    }

    [SkippableFact]
    public void F1AndF2_LayoutIsTheMockups_MarksAreWhereTheMapsPutThem_AndEveryViewAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (model, world, man) = Sample();
        Assert.Equal(7, model.Targets.Count);
        var c = new FireControlDebriefController(); c.Begin(new DebriefRun(world, man, RunStart, "firecontrol")); model = c.Model;
        string shots = AirCombatLooksRail.ShotsDir();
        using var frame = UiFrameHarness.Begin(1040, 1000);
        long bytes = 0;
        void Draw(int n = 1, bool measure = false)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() => Window(() =>
                {
                    long before = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
                    c.Draw(new Vector2(960f, 940f));
                    if (measure) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }));
        }

        // ── F1 ──
        Draw(4);
        Assert.Equal(FireControlDebriefController.View.Page, c.State);
        var px = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "fire-control-f1.png"));
        var o = c.CardRects[0].Min - new Vector2(FireControlDebriefController.CardsLeft, FireControlDebriefController.CardsTop);      // the body's origin, from the first card
        // the range map: the mockup's size at the mockup's offset
        var (m0, m1) = c.RangeMapRect;
        Assert.Equal(new Vector2(FireControlDebriefController.MapW, FireControlDebriefController.MapH), m1 - m0);
        Assert.Equal(o + new Vector2(FireControlDebriefController.MapX, FireControlDebriefController.MapY), m0);
        // the cards: one y, one height, one width, one gap
        for (int i = 0; i < 7; i++)
        {
            var (a, b) = c.CardRects[i];
            Assert.Equal(FireControlDebriefController.CardH, b.Y - a.Y, 0.01f); Assert.Equal(FireControlDebriefController.CardW, b.X - a.X, 0.01f); Assert.Equal(c.CardRects[0].Min.Y, a.Y, 0.01f);
            if (i > 0) Assert.Equal(FireControlDebriefController.CardGap, a.X - c.CardRects[i - 1].Max.X, 0.01f);
        }
        // the timeline lanes: one x, one width, one height, a 22 px pitch
        for (int i = 0; i < 7; i++)
        {
            var (a, b) = c.LaneRects[i];
            Assert.Equal(FireControlDebriefController.LaneW, b.X - a.X, 0.01f); Assert.Equal(15f, b.Y - a.Y, 0.01f); Assert.Equal(c.LaneRects[0].Min.X, a.X, 0.01f);
            if (i > 0) Assert.Equal(FireControlDebriefController.LaneH, a.Y - c.LaneRects[i - 1].Min.Y, 0.01f);
        }
        Assert.Equal(o.X + FireControlDebriefController.LaneX, c.LaneRects[0].Min.X, 0.01f);
        // the firing point is at the map's foot, centred; a badge's pixel (inside its disc, off the text) is its target's colour; a shot's pixel is its colour
        Assert.Equal(m0.X + FireControlDebriefController.MapW * 0.5f, c.FiringPointPx.X, 0.01f); Assert.Equal(m1.Y - 14f, c.FiringPointPx.Y, 0.01f);
        uint[] palette = { 0x6AB0FF, 0x6AB0FF, 0x3EC6B0, 0x3EC6B0, 0xE8943A, 0xA78BFA, 0x8A8A96 };
        for (int i = 0; i < 7; i++)   // the no-fire vehicle was never fired at: its position is its path (CE-4828)
        {
            var bp = c.BadgePx[i];
            var col = px.Colours[(int)MathF.Round(bp.Y - 7f) * px.W + (int)MathF.Round(bp.X)];
            Assert.True(Near(col, Rgb(palette[i])), $"badge {i}: {col.R},{col.G},{col.B}");
        }
        for (int i = 0; i < 6; i++)
            for (int k = 0; k < model.Targets[i].Shots.Length; k++)
            {
                var e = c.ShotMapPx(i, k); var col = px.Colours[(int)MathF.Round(e.Y) * px.W + (int)MathF.Round(e.X)];
                // a shot lying on a badge or another shot is not a clean read: judge only the isolated ones
                bool clean = true;
                for (int j = 0; j < 7 && clean; j++) { if (Vector2.Distance(c.BadgePx[j], e) < 13f) clean = false; for (int q = 0; q < model.Targets[j].Shots.Length && clean; q++) if ((j != i || q != k) && Vector2.Distance(c.ShotMapPx(j, q), e) < 8f) clean = false; }
                if (!clean) continue;
                if (model.Targets[i].Shots[k].Hit) Assert.True(Near(col, Rgb(0x5BD06A), 16), $"hit {i}/{k} at {e}: {col.R},{col.G},{col.B}");
                else Assert.True(col.R > 200 && col.G < 130 && col.B < 130, $"miss {i}/{k} at {e}: {col.R},{col.G},{col.B}");
            }
        // the PATHS (F7-4): each sample's pixel from coordinates computed here (the firing point is the origin; the firing line runs to the targets' centroid), solid where exposed, dotted where hidden
        {
            var pos = new[] { (-40f, 400f), (110f, 800f), (-95f, 600f), (193.3333f, 900f), (-240f, 700f), (255f, 1000f), (0f, 500f) };    // each target's badge position (the mean origin of its rounds; the no-fire one's path end), by hand
            Vector2 sum = default; foreach (var (px0, py0) in pos) sum += new Vector2(px0, py0);
            var dir = Vector2.Normalize(sum / pos.Length); var right = new Vector2(dir.Y, -dir.X);
            int solidSeen = 0, dottedSeen = 0;
            for (int i = 0; i < 7; i++)
            {
                var pt = model.Targets[i];
                Assert.Equal(c.PathSamples(i), pt.Path.Length);
                for (int k = 0; k < pt.Path.Length; k++)
                {
                    var d = new Vector2(pt.Path[k].X, pt.Path[k].Y);
                    var want = c.FiringPointPx + new Vector2(Vector2.Dot(d, right), -Vector2.Dot(d, dir)) * c.MapScale;
                    Assert.True(Vector2.Distance(want, c.PathMapPx(i, k)) < 0.01f, $"path {i}/{k}: {want} vs {c.PathMapPx(i, k)}");
                }
                for (int k = 0; k + 1 < pt.Path.Length; k++)
                {
                    double tm = (pt.Path[k].At + pt.Path[k + 1].At) * 0.5; bool exposed = pt.Windows.Any(w => tm >= w.From && tm <= w.To);
                    Assert.Equal(exposed, c.PathSegmentSolid(i, k));
                    var a = c.PathMapPx(i, k); var b = c.PathMapPx(i, k + 1); float len = Vector2.Distance(a, b); if (len < 9f) continue;
                    var u = (b - a) / len; var n = new Vector2(-u.Y, u.X);
                    bool Busy(Vector2 q) { for (int j = 0; j < 7; j++) { if (Vector2.Distance(c.BadgePx[j], q) < 14f) return true; for (int s = 0; s < model.Targets[j].Shots.Length; s++) if (Vector2.Distance(c.ShotMapPx(j, s), q) < 8f) return true; } return false; }
                    Raylib_cs.Color At(Vector2 q) => px.Colours[(int)MathF.Round(q.Y) * px.W + (int)MathF.Round(q.X)];
                    bool Differs(Raylib_cs.Color x, Raylib_cs.Color y) => Math.Abs(x.R - y.R) + Math.Abs(x.G - y.G) + Math.Abs(x.B - y.B) > 30;
                    if (exposed)
                    {
                        var mid = (a + b) * 0.5f; if (Busy(mid)) continue;
                        Assert.True(Differs(At(mid), At(mid + n * 9f)), $"solid path {i}/{k} is not drawn"); solidSeen++;
                    }
                    else
                    {
                        var dot = a + u * 5f; var gap = a + u * 2.5f; if (Busy(dot) || Busy(gap)) continue;
                        Assert.True(Differs(At(dot), At(gap)), $"dotted path {i}/{k}: no dot at its pitch"); dottedSeen++;
                    }
                }
            }
            Assert.True(solidSeen >= 1 && dottedSeen >= 1, $"solid {solidSeen}, dotted {dottedSeen} segments checked");
        }
        // the indicator table (mockup F1): four real measures, the target column right-aligned at ONE x, the ✓ / ✗ in the meaning's colour (reached green, not reached red) and drawn there
        Assert.Equal(4, c.Indicators.Count);
        Assert.Equal(new[] { true, false, true, false }, c.Indicators.Select(i => i.Met));
        Assert.Equal(new[] { "\u2265 60 %", "\u2264 15 mrad", "\u2264 5 rds", "\u2265 100 %" }, c.Indicators.Select(i => i.TargetText));
        Assert.All(c.IndicatorTargetRight, x => Assert.Equal(o.X + 330f, x, 0.01f));
        for (int k = 0; k < 4; k++)
        {
            uint want = c.Indicators[k].Met ? 0x5BD06Au : 0xE65555u; Assert.Equal(want, ((c.IndicatorMetColour[k] & 0xFFu) << 16) | (c.IndicatorMetColour[k] & 0xFF00u) | ((c.IndicatorMetColour[k] >> 16) & 0xFFu));
            int hits = 0; var mp = c.IndicatorMetPx[k];
            for (int yy = 0; yy < 14; yy++) for (int xx = 0; xx < 14; xx++) { var col = px.Colours[(int)(mp.Y + yy) * px.W + (int)(mp.X + xx)]; if (Near(col, Rgb(want), 40)) hits++; }
            Assert.True(hits >= 6, $"indicator {k}: the {(c.Indicators[k].Met ? "check" : "cross")} is not drawn in its colour ({hits} px)");
        }
        for (int k = 1; k < 4; k++) Assert.Equal(21f, c.IndicatorMetPx[k].Y - c.IndicatorMetPx[k - 1].Y, 0.01f);
        // the cards: the first-hit time reads with its unit and decimal (the replay icon sits on the row BELOW it), the no-fire card shows no exposure bar
        var ttfh = c.TextsForTest().Where(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^\d+\.\d s$")).ToArray();
        Assert.True(ttfh.Length >= 5, string.Join("|", ttfh));
        int nf = model.Targets.ToList().FindIndex(x => x.Card.NoShoot);
        Assert.Equal(default, c.CardBarRect[nf]); Assert.NotEqual(default, c.CardBarRect[0]);
        Assert.Contains("exposure used \u2014", c.TextsForTest());
        { var (cb0, _) = c.CardRects[0]; int amber = 0; for (int yy = 106; yy < 120; yy++) for (int xx = 70; xx < 124; xx++) { var pc = px.Colours[(int)(cb0.Y + yy) * px.W + (int)(cb0.X + xx)]; if (pc.R > 180 && pc.G > 130 && pc.B < 110) amber++; } Assert.True(amber >= 10, $"the first-hit time is not drawn whole ({amber} amber px)"); }
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                 // ⭐ HOT PATH — F1, 0 B

        // ── F2: a mover opened ──
        int mv = model.Targets.ToList().FindIndex(x => x.Card.Name == "Mover 20"), man5 = model.Targets.ToList().FindIndex(x => x.Card.Name == "Window B2");
        c.OpenTarget(mv);
        Draw(4);
        Assert.Equal(FireControlDebriefController.View.Target, c.State);
        var px2 = AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "fire-control-f2.png"));
        var t = model.Targets[mv];
        Assert.Equal(4, t.Shots.Length); Assert.Equal(4, c.OutlineMarksDrawn);
        Assert.InRange(c.Summary().Figures![mv].MarkErrorPx, 0f, 0.5f);
        var om = c.OutlineMap;
        Assert.Equal((4.0f, 1.8f), (t.PlaneW, t.PlaneH)); Assert.True(t.SizeKnown); Assert.Equal(FcKind.Vehicle, t.Kind);       // from the record (4000 × 1800 mm), the figure is gone
        Assert.Equal(4.0f / 1.8f, (om.Max.X - om.Min.X) / (om.Max.Y - om.Min.Y), 3);                                          // the outline's drawn box is the plane's shape
        for (int k = 0; k < t.Shots.Length; k++)
        {
            // the INDEPENDENT mapping: the plane's centre is the middle of the fitted box, x to the right, y UP (a smaller pixel y), the scale the box's width over the plane's
            float sc = (om.Max.X - om.Min.X) / t.PlaneW; var mid = (om.Min + om.Max) * 0.5f;
            var e = new Vector2(mid.X + t.Shots[k].X * sc, mid.Y - t.Shots[k].Y * sc);
            var col = px2.Colours[(int)MathF.Round(e.Y) * px2.W + (int)MathF.Round(e.X)];
            if (t.Shots[k].Hit) Assert.True(Near(col, Rgb(0x5BD06A), 16), $"F2 hit {k}: {col.R},{col.G},{col.B}"); else Assert.True(col.R > 200 && col.G < 130 && col.B < 130, $"F2 miss {k}: {col.R},{col.G},{col.B}");
        }
        // the chart is the mockup's size; the burst rows are one under another at 20 px
        Assert.Equal(new Vector2(390f, 150f), c.ChartRect.Max - c.ChartRect.Min);
        Assert.True(c.BurstRowRects.Length >= 2);
        for (int k = 1; k < c.BurstRowRects.Length; k++) Assert.Equal(20f, c.BurstRowRects[k].Min.Y - c.BurstRowRects[k - 1].Min.Y, 0.01f);
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                 // ⭐ F2, 0 B
        // a man opened: the standard figure, 0 B too
        c.OpenTarget(man5); Draw(4); bytes = 0; Draw(20, measure: true); Assert.Equal(0L, bytes);
        c.ToPage(); Draw(3);
        Assert.Equal(FireControlDebriefController.View.Page, c.State);
    }
}
