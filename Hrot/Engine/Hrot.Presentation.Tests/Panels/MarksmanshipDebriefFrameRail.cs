using System;
using System.IO;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.Map3D;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ U-2 (docs/designs/training/DESIGN_Marksmanship_Training.md §5e U2-5, mockup T9) — the marksmanship debrief body on a REAL frame (Xvfb): a 10-ring face with three holes. The holes' pixel centres lie where the face's own rectangle puts FaceX / FaceY
/// (an INDEPENDENT mapping: from the rectangle's corners and the face's Width × Height, not from the controller's scale), ± 2 px, and the pixel under each is the hole's dark fill; a click on a hole opens its shot card; the Overview, the target view and the
/// shot card each draw 0 B once warm. The PNGs go to <c>HROT_RAIL_SHOTS</c> as <c>debrief-*.png</c>, never committed.
/// 🔴 Red-proof (compiles): the hole's y drawn as <c>+YMm</c> instead of <c>−YMm</c> in the controller ⇒ the hole-position row goes red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class MarksmanshipDebriefFrameRail
{
    private static (EntityRepository W, Entity Man) World()
    {
        var w = new EntityRepository();
        w.RegisterComponent<SimTransform>(); w.RegisterComponent<TkbIdentity>(); w.RegisterComponent<AimedShot>(); w.RegisterComponent<EntityInfo>();
        w.SetSingleton(new GlobalTime { TotalTime = 0d, DeltaTime = 1f / 60f });
        w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(Map3DTests.BuiltIn());
        var face = w.CreateEntity();
        w.AddComponent(face, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
        w.AddComponent(face, new TkbIdentity { TkbType = (TkbTypeId)2023 });
        w.AddComponent(face, new EntityInfo { Name = "Lane 1" });
        var man = w.CreateEntity();
        short[,] holes = { { 0, 0 }, { 60, 40 }, { -80, -30 } };   // mm: the centre, up-right, down-left
        for (int i = 0; i < 3; i++)
        {
            var s = new AimedShot { Man = man, Target = face, FiredAt = (SimInstant)(5.0 + i), FaceX = holes[i, 0], FaceY = holes[i, 1], Outcome = AimedShotOutcome.Hit, Score = (short)(10 - i), Zone = 0, ReactionTime = -1f, Steadiness = 0.4f };
            for (int k = 0; k < 15; k++) s.AddPoint((holes[i, 0] + (k - 7) * 6) * 0.001f, (holes[i, 1] + (k - 7) * 3) * 0.001f, false);
            var e = w.CreateEntity(); w.AddComponent(e, s);
        }
        return (w, man);
    }

    private static void Pos(ImGuiIOPtr io, Vector2 p) { io.AddMousePosEvent(p.X, p.Y); Raylib.SetMousePosition((int)MathF.Round(p.X), (int)MathF.Round(p.Y)); }

    private static void Window(Action body)
    {
        ImGui.SetNextWindowPos(new Vector2(20f, 20f)); ImGui.SetNextWindowSize(new Vector2(900f, 640f));
        ImGui.Begin("Debrief##rail", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        body();
        ImGui.End();
    }

    [SkippableFact]
    public void TheHoles_AreWhereTheFaceRectanglePutsFaceXY_TheShotCardOpensOnAClick_AndEveryViewAllocatesNothing()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var (w, man) = World();
        TargetFacePictures.Reset();
        var c = new MarksmanshipDebriefController();
        c.Begin(new DebriefRun(w, man, 0d, "marksmanship"));
        var shots = AirCombatLooksRail.ShotsDir();
        using var frame = UiFrameHarness.Begin(960, 700);
        long bytes = 0;
        void Draw(int n = 1, bool measure = false)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() => Window(() =>
                {
                    long before = measure ? GC.GetAllocatedBytesForCurrentThread() : 0;
                    c.Draw(new Vector2(880f, 600f));
                    if (measure) bytes += GC.GetAllocatedBytesForCurrentThread() - before;
                }));
        }

        // the Overview first: the table and the target strip
        Draw(4);
        Assert.Equal(MarksmanshipDebriefController.View.Overview, c.State);
        AirCombatLooksRail.ScreenOf(frame, () => Draw());
        frame.Screenshot(Path.Combine(shots, "debrief-overview.png"));
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                   // ⭐ HOT PATH — the Overview, 0 B

        // the target view in BOTH views: the default fit on the group (zoomed) and the whole face — three holes at FaceX / FaceY, ± 2 px
        c.OpenTarget(0);
        var tp = c.Probe.Targets[0];
        var face = c.Model.Targets[0].Face!;
        float zoomedScale = 0f;
        foreach (bool whole in new[] { false, true })
        {
            c.SetWholeFace(whole);
            Draw(4);
            Assert.Equal(!whole, tp.Zoomed);
            var (p0, p1) = tp.FaceRect; var (v0, v1) = tp.ViewRect;
            Assert.True(p1.X - p0.X > 100f && p1.Y - p0.Y > 100f, "the face picture has a size");
            Assert.Equal(face.Width / face.Height, (p1.X - p0.X) / (p1.Y - p0.Y), 0.01f);              // the picture keeps the face's proportions in either view
            if (!whole) zoomedScale = tp.PixelsPerMetre; else Assert.True(zoomedScale > 2f * tp.PixelsPerMetre, $"the group fit ({zoomedScale:0}) is much closer than the whole face ({tp.PixelsPerMetre:0}) px/m");
            var px = AirCombatLooksRail.ScreenOf(frame, () => Draw());
            for (int k = 0; k < 3; k++)
            {
                var s = c.Model.Targets[0].Shots[k];
                // the INDEPENDENT mapping: the face's own rectangle, its centre the face's origin, x right, y up
                float ex = p0.X + (s.XMm * 0.001f / face.Width + 0.5f) * (p1.X - p0.X), ey = p0.Y + (0.5f - s.YMm * 0.001f / face.Height) * (p1.Y - p0.Y);
                Assert.InRange(MathF.Abs(tp.HolePx[k].X - ex), 0f, 2f);
                Assert.InRange(MathF.Abs(tp.HolePx[k].Y - ey), 0f, 2f);
                Assert.True(ex > v0.X && ex < v1.X && ey > v0.Y && ey < v1.Y, $"hole {k + 1} ({ex:0},{ey:0}) is inside the window in the {(whole ? "whole-face" : "zoomed")} view");
                var col = px.Colours[(int)MathF.Round(ey) * px.W + (int)MathF.Round(ex)];              // the pixel under the hole's mapped centre is its dark fill
                Assert.True(col.R < 70 && col.G < 70 && col.B < 70, $"{(whole ? "whole" : "zoomed")}: hole {k + 1} at ({ex:0},{ey:0}): pixel {col.R},{col.G},{col.B}");
            }
            frame.Screenshot(Path.Combine(shots, whole ? "debrief-target-whole.png" : "debrief-target.png"));
            bytes = 0; Draw(20, measure: true);
            Assert.Equal(0L, bytes);                                                                   // ⭐ the target view (this fit), 0 B
        }
        // ⭐ the target view draws the SHARP texture (≥ 4× the 3-D one for a 1 m face), uploaded by the view itself; the overview alone never loads it
        int type = c.Model.Targets[0].Type;
        Assert.True(TargetFacePictures.DebriefLoaded(type), "the target view uploaded the debrief texture");
        Assert.True(face.Width <= 1.28f && face.Height <= 1.28f, "the rail's face is the ~1 m one");
        var sharp = TargetFacePictures.DebriefTextureOf(type, face); var small = TargetFacePictures.TextureOf(type, face);
        Assert.True(sharp.Width >= 4 * small.Width - 4, $"debrief texture {sharp.Width} px vs 3-D {small.Width} px");
        Assert.True(sharp.Width <= 2048 && sharp.Height <= 2048);
        c.SetWholeFace(false);
        Draw(3);
        var h2src = tp;

        // Show aim: the traces under the holes
        c.OpenTarget(0);
        Draw(2);
        // a click on hole 2 opens its shot card
        var h2 = h2src.HolePx[1];
        frame.Step(() => Window(() => { Pos(ImGui.GetIO(), h2); c.Draw(new Vector2(880f, 600f)); }));
        frame.Step(() => Window(() => { Pos(ImGui.GetIO(), h2); ImGui.GetIO().AddMouseButtonEvent(0, true); c.Draw(new Vector2(880f, 600f)); }));
        frame.Step(() => Window(() => { Pos(ImGui.GetIO(), h2); ImGui.GetIO().AddMouseButtonEvent(0, false); c.Draw(new Vector2(880f, 600f)); }));
        Draw(3);
        Assert.Equal((MarksmanshipDebriefController.View.ShotCard, 1), (c.State, c.ShotIndex));
        frame.Screenshot(Path.Combine(shots, "debrief-card.png"));
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                   // ⭐ the shot card, 0 B

        // Show aim with the card closed: the traces (and their legend) under the holes — 0 B too
        c.CloseShot(); c.SetShowAim(true);
        Draw(4);
        frame.Screenshot(Path.Combine(shots, "debrief-aim.png"));
        bytes = 0; Draw(20, measure: true);
        Assert.Equal(0L, bytes);                                                                   // ⭐ Show aim, 0 B
    }
}
