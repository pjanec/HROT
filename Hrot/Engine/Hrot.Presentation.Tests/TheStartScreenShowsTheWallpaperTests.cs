using System;
using System.IO;
using System.Linq;
using Fdp.Presentation.Icons;
using Fdp.Presentation.WindowManager;
using Hrot.Editor.UiFrameRail;
using ImGuiNET;
using Raylib_cs;
using Xunit;
using WM = Fdp.Presentation.WindowManager.WindowManager;

namespace Hrot.Presentation.Tests;

/// <summary>
/// ⭐ <c>CE-4112</c> (AQ108 §2.6) — the Start surface draws the HROT wallpaper UNDER its menu: a REAL frame with the REAL <see cref="StartSurfaceWindow"/>; pixels near the window's corners equal the decoded
/// wallpaper's pixels through the SAME cover math, and the menu's text is still on top. (The pure cover rail and the embedded-resource rail live in the Start suite, <c>StartGateTests</c> in Fdp.Presentation.Tests; the
/// pixel rail needs the GL frame harness, which only this assembly references.)
/// 🔴 Mutations: <c>DrawWallpaper</c> not called ⇒ the corner cells red; <c>Math.Max</c> → <c>Math.Min</c> in <c>Cover</c> ⇒ red; the menu band / text not drawn after the image ⇒ the text cell reds.
/// </summary>
[Collection(ImGuiTestCollection.Name)]
public sealed class TheStartScreenShowsTheWallpaperTests
{
    [SkippableFact]
    public void CE4112_TheStartSurface_DrawsTheWallpaperUnderItsMenu()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin();
        var wm = new WM(new IconAtlas(nint.Zero, 1, 1, 16f));
        wm.GlobalMenu.RegisterItem("File/Open Scenario", () => { }, allowedInIdle: true);
        var surface = new StartSurfaceWindow(wm.GlobalMenu, () => StartVariant.Actions, () => wm.StatusBar.Height);
        wm.RegisterWindow(surface);
        wm.SwitchPerspective(WM.StartPerspectiveName);
        Assert.True(wm.IsStartShowing);

        System.Numerics.Vector2 pos = default, size = default;
        frame.StepN(4, () => { wm.Render(); var vp = ImGui.GetMainViewport(); pos = vp.WorkPos; size = vp.WorkSize; });

        var wall = Raylib.LoadImageFromMemory(".png", EmbeddedAtlasResources.GetWallpaperPngBytes());
        var shot = Raylib.LoadImageFromScreen();
        try
        {
            var c = StartSurfaceWindow.Cover(size.X, size.Y, wall.Width, wall.Height);
            int near(Color a, Color b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
            // points near the window corners / edges (the status bar covers the bottom strip), away from the centred menu band
            foreach (var (lx, ly) in new[] { (10f, 10f), (size.X - 12f, 12f), (size.X * 0.12f, size.Y * 0.75f), (size.X * 0.9f, size.Y * 0.75f) })
            {
                float u = c.U0 + lx / size.X * (c.U1 - c.U0), v = c.V0 + ly / size.Y * (c.V1 - c.V0);
                var expect = Raylib.GetImageColor(wall, (int)(u * wall.Width), (int)(v * wall.Height));
                var got = Raylib.GetImageColor(shot, (int)(pos.X + lx), (int)(pos.Y + ly));
                Assert.True(near(expect, got) <= 40, $"corner ({lx:0},{ly:0}): wallpaper {expect.R},{expect.G},{expect.B} vs drawn {got.R},{got.G},{got.B}");
            }

            // the menu is still on top: the white title / button text is drawn over the band
            int white = 0;
            for (int y = (int)(pos.Y + size.Y * 0.3f); y < pos.Y + size.Y * 0.7f; y++)
                for (int x = (int)(size.X * 0.35f); x < size.X * 0.65f; x++)
                { var p = Raylib.GetImageColor(shot, x, y); if (p.R > 235 && p.G > 235 && p.B > 235) white++; }
            // ⭐ CE-4814 S-3 re-baseline: the harness draws with the PRODUCT font (Roboto, anti-aliased): the same menu text has 31 pixels above 235 where the built-in bitmap font had >= 40 — text is still drawn over the band (the wallpaper alone has none).
            Assert.True(white >= 20, $"the menu text is drawn over the wallpaper ({white} near-white pixels; the product font's thin strokes: was >= 40 with the built-in font)");

            // ⭐ 2026-10-30 (user: "seem off center" · "the transparency need to be much less") — the panel is centred on the SURFACE (both axes, ±1.5 px) and
            //   opaque enough that the wallpaper does not show through its padding (the arrow under it is bright)
            var (pmin, pmax) = surface.PanelRect;
            Assert.InRange((pmin.X + pmax.X) / 2f - (pos.X + size.X / 2f), -1.5f, 1.5f);
            Assert.True(wm.StatusBar.Height > 0f, "the status bar is drawn here, so the centring must account for it");
            Assert.InRange((pmin.Y + pmax.Y) / 2f - (pos.Y + (size.Y - wm.StatusBar.Height) / 2f), -1.5f, 1.5f);   // centred on the VISIBLE area
            foreach (var (px, py) in new[] { (pmin.X + 12f, pmax.Y - 5f), (pmax.X - 12f, pmin.Y + 5f), (pmin.X + 5f, (pmin.Y + pmax.Y) / 2f) })
            {
                var p = Raylib.GetImageColor(shot, (int)px, (int)py);
                Assert.True(Math.Max(p.R, Math.Max(p.G, p.B)) <= 40, $"the panel at ({px:0},{py:0}) lets the wallpaper through: {p.R},{p.G},{p.B}");
            }

            string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-start");
            Directory.CreateDirectory(dir);
            frame.Screenshot(Path.Combine(dir, "ce4112-start.png"));
        }
        finally { Raylib.UnloadImage(wall); Raylib.UnloadImage(shot); }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-6545</c> — the Start screen shows no toolbar, so what makes the door BUSY must be drawn ON it: a REAL frame with the REAL surface and the run choice's overlay — a running unsaved check shows its Cancel under the panel
    /// (on screen), a pending confirmation is drawn as its modal, and the toast says why a click was refused. ⛔ Before this a question or a check left standing at Start was invisible and every Recent click was swallowed.
    /// 🔴 Mutations: the surface not calling its overlay ⇒ the Cancel rect stays empty and <c>PopupShown</c> stays false ⇒ red; <c>RunBusyView</c> without the check arm ⇒ the rect cell reds.
    /// </summary>
    [SkippableFact]
    public void CE6545_TheStartSurface_DrawsTheRunningCheck_ThePendingQuestion_AndTheToast()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin();
        var chk = RunChoiceRig.WithCheckRound(Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit);
        var choice = chk.Choice;
        choice.Door!.Open("a-scenario");                                            // the check round starts and nobody answers
        choice.Door.Open("b-scenario");                                             // … a second move is refused ⇒ the toast
        choice.Confirm("Question", "an answer is wanted", "Cancel", new Hrot.UI.Common.RunMode.RunModeConfirmation.Button("Go", null));
        Assert.True(choice.IsCheckingUnsaved);

        var wm = new WM(new IconAtlas(nint.Zero, 1, 1, 16f));
        wm.GlobalMenu.RegisterItem("File/Open Scenario", () => { }, allowedInIdle: true);
        var surface = new StartSurfaceWindow(wm.GlobalMenu, () => StartVariant.Actions, () => wm.StatusBar.Height,
            overlay: () => Hrot.UI.Common.RunMode.RunBusyView.Draw(choice, inline: false));
        wm.RegisterWindow(surface);
        wm.SwitchPerspective(WM.StartPerspectiveName);

        System.Numerics.Vector2 pos = default, size = default;
        frame.StepN(4, () => { wm.Render(); var vp = ImGui.GetMainViewport(); pos = vp.WorkPos; size = vp.WorkSize; });

        var (cmin, cmax) = Hrot.UI.Common.RunMode.RunBusyView.CheckingCancelRect;
        Assert.True(cmax.X > cmin.X && cmax.Y > cmin.Y, "the check's Cancel is drawn on the Start screen");
        Assert.True(cmin.X >= pos.X && cmax.X <= pos.X + size.X && cmin.Y >= surface.PanelRect.Max.Y && cmax.Y <= pos.Y + size.Y, $"the Cancel is on screen, under the panel: {cmin}..{cmax}, panel bottom {surface.PanelRect.Max.Y}");
        Assert.True(choice.Pending!.PopupShown, "the pending question is drawn as its modal");
        Assert.True(choice.Pending!.RenderedFrame >= 0, "… and its modal RENDERED (CE-6590: PopupShown only says an open was asked for)");
        Assert.Equal(Hrot.UI.Common.RunMode.ScenarioDoor.BusyCheckingText, choice.Toast?.Title);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4962</c> (V-2, LC-35) — <i>Recent ▸ Edit</i> of a scenario with an autosave: the recovery question is ON SCREEN at Start (its modal is drawn by the surface's overlay), nothing opens until it is answered, a second click while it
    /// waits SAYS why (the one toast), and <i>Recover</i> then opens the scenario with the recovery flag. ⛔ LC-35 before CE-6545: the question was asked where Start draws nothing, so the open waited unseen and every click was swallowed.
    /// 🔴 Mutations: the surface not calling its overlay ⇒ <c>PopupShown</c> stays false; <c>Admit</c>'s busy return without the Notify ⇒ the toast cell is null; <c>OfferRecovery</c> opening at once ⇒ <c>Pending</c> null.
    /// </summary>
    [SkippableFact]
    public void CE4962_RecentEdit_WithAnAutosave_ShowsTheRecoveryQuestionAtStart_ThenOpens()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin();
        var rig = RunChoiceRig.With(Fdp.Toolkit.Orchestration.ClusterState.Idle, withDoor: true, inventoryScenario: null);
        var choice = rig.Choice;
        var door = choice.Door!;
        var at = new DateTime(2026, 11, 8, 14, 41, 0, DateTimeKind.Utc);
        door.AutosaveOf = _ => new Fdp.Toolkit.Orchestration.AutosaveFiles.Status(true, at, false, "autosave.json");
        rig.Bus.PublishManaged(new Fdp.Toolkit.Orchestration.AssetInventoryUpdateEvent { LocalScenarios = new[] { "alpha" } });
        rig.Bus.SwapBuffers(); rig.View.Update(); rig.F.Update(); rig.Bus.SwapBuffers();
        var store = new NodeEditor.UI.Picker.RecentStore();
        store.Push("recent.Scenario", "key:alpha");
        var rows = new Hrot.UI.Common.RunMode.StartRecentRows(choice, store, "recent.Scenario", n => "key:" + n, () => Hrot.Common.Infrastructure.Seat.Author);

        var wm = new WM(new IconAtlas(nint.Zero, 1, 1, 16f));
        wm.GlobalMenu.RegisterItem("File/Open Scenario", () => { }, allowedInIdle: true);
        var surface = new StartSurfaceWindow(wm.GlobalMenu, () => StartVariant.Actions, () => wm.StatusBar.Height,
            overlay: () => Hrot.UI.Common.RunMode.RunBusyView.Draw(choice, inline: false));
        wm.RegisterWindow(surface);
        wm.SwitchPerspective(WM.StartPerspectiveName);

        var row = Assert.Single(rows.Rows());
        row.Edit.Invoke();                                                           // the click on Recent ▸ Edit
        var q = Assert.IsType<Hrot.UI.Common.RunMode.RunModeConfirmation>(choice.Pending);
        Assert.Equal(Hrot.UI.Common.RunMode.ScenarioDoor.RecoverText(at), q.Text);
        Assert.Empty(((RunChoiceRig.FakeControl)rig.C).Calls);                      // nothing opened yet
        frame.StepN(4, () => wm.Render());
        Assert.True(q.PopupShown, "the recovery question is drawn at Start");

        row.Edit.Invoke();                                                           // a second click while it waits: not silent
        Assert.Equal(Hrot.UI.Common.RunMode.ScenarioDoor.BusyQuestionText, choice.Toast?.Title);
        Assert.Empty(((RunChoiceRig.FakeControl)rig.C).Calls);

        q.Resolve(q.Buttons[0]);                                                     // Recover
        Assert.Equal(new[] { "OpenForEdit:alpha::recover=True" }, ((RunChoiceRig.FakeControl)rig.C).Calls);
        Assert.Null(choice.Pending);
    }

    /// <summary>⭐ CE-3414 (AQ108 §0 D31; storyboard panel ①) — with Recent rows the surface is TWO columns (the actions left; the heading and one box per scenario right): a REAL frame — the panel is still centred on the surface, holds both columns, and the rows draw their
    /// three buttons (the glyph, the label; a disabled one greyed). Renders <c>ce3414-start-recent.png</c> under <c>HROT_RAIL_SHOTS</c> (no PNG in git).
    /// 🔴 Mutation: the rows not passed to the model ⇒ the single-column panel ⇒ the width assert fails.</summary>
    [SkippableFact]
    public void CE3414_TheStartSurface_DrawsTheRecentListInASecondColumn()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        using var frame = UiFrameHarness.Begin();
        var wm = new WM(new IconAtlas(nint.Zero, 1, 1, 16f));
        wm.GlobalMenu.RegisterItem("File/New Scenario", () => { }, allowedInIdle: true);
        wm.GlobalMenu.RegisterItem("File/Open Scenario", () => { }, allowedInIdle: true);
        wm.GlobalMenu.RegisterItem("File/Open Recording", () => { }, allowedInIdle: true);
        static StartSurfaceWindow.StartButton B(string label, bool on, string? why = null, string glyph = "\uf111", System.Numerics.Vector4? c = null)
            => new(label, on, () => { }, why, new NodeEditor.Core.Widgets.IconGlyph(glyph, c ?? new System.Numerics.Vector4(0.9f, 0.3f, 0.3f, 1f)));
        var rows = new[]
        {
            new StartSurfaceWindow.StartRecentRow("Night attack", "Live · just now", B("Live", true), B("Edit", true, null, "\uf304", new(0.95f, 0.75f, 0.2f, 1f)), B("AAR", true, null, "\uf04b", new(0.3f, 0.6f, 1f, 1f)), JustRun: true, Hint: "Night attack > AAR = the replay of the latest run, at its start"),
            new StartSurfaceWindow.StartRecentRow("Bridgehead", "never run", B("Live", true), B("Edit", false, "editing needs an author seat", "\uf304"), B("AAR", false, "never run", "\uf04b")),
        };
        var surface = new StartSurfaceWindow(wm.GlobalMenu, () => StartVariant.Actions, () => wm.StatusBar.Height, recent: () => rows);
        wm.RegisterWindow(surface);
        wm.SwitchPerspective(WM.StartPerspectiveName);

        System.Numerics.Vector2 pos = default, size = default;
        frame.StepN(4, () => { wm.Render(); var vp = ImGui.GetMainViewport(); pos = vp.WorkPos; size = vp.WorkSize; });
        var (pmin, pmax) = surface.PanelRect;
        Assert.True(pmax.X - pmin.X > 700f, $"the panel holds the action column AND the Recent column ({pmax.X - pmin.X:0} px)");
        Assert.InRange((pmin.X + pmax.X) / 2f - (pos.X + size.X / 2f), -1.5f, 1.5f);
        Assert.Equal(2, surface.Model().RecentRows.Count);

        // ⭐ storyboard ① / ⑧ fidelity, MEASURED: a LARGE title; the three actions stacked at one x and one width (+ About); no sentence under the title; the just-run row highlighted
        float body = ImGui.GetTextLineHeight();
        var (tmin, tmax) = surface.TitleRect;
        Assert.True(tmax.Y - tmin.Y >= body * 1.5f, $"the HROT title is large ({tmax.Y - tmin.Y:0} px beside {body:0} px body text)");
        var actions = surface.ActionRects;
        Assert.Equal(4, actions.Count);                                              // New · Open scenario · Open recording · (About)
        Assert.All(actions, a => Assert.InRange(a.Min.X - actions[0].Min.X, -0.5f, 0.5f));
        Assert.All(actions, a => Assert.InRange(a.Max.X - actions[0].Max.X, -0.5f, 0.5f));
        Assert.True(actions[0].Max.Y < actions[1].Min.Y && actions[1].Max.Y < actions[2].Min.Y, "the actions are stacked");
        Assert.True(actions[0].Max.X < surface.RecentRowRects[0].Min.X, "the Recent column is right of the actions");
        var shot = Raylib.LoadImageFromScreen();
        try
        {
            var hi = Raylib.GetImageColor(shot, (int)(surface.RecentRowRects[0].Min.X + 140), (int)(surface.RecentRowRects[0].Max.Y - 4));
            var lo = Raylib.GetImageColor(shot, (int)(surface.RecentRowRects[1].Min.X + 140), (int)(surface.RecentRowRects[1].Max.Y - 4));
            Assert.True(hi.R > lo.R + 20, $"the just-run row's box is lighter ({hi.R} vs {lo.R})");
        }
        finally { Raylib.UnloadImage(shot); }
        string dir = Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } d ? d : Path.Combine(Path.GetTempPath(), "hrot-start");
        Directory.CreateDirectory(dir);
        frame.Screenshot(Path.Combine(dir, "ce3414-start-recent.png"));
    }
}
