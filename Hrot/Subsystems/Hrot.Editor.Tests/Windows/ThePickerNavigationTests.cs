using System;
using System.Collections.Generic;
using System.Linq;
using Hrot.Editor.AiShared.Browser;
using Hrot.Editor.UiFrameRail;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Editor.Tests.Windows;

/// <summary>
/// ⭐ CE-6694 (DESIGN_Content_Layout §6b, mockup <c>UX/picker-current-visual.svg</c>) — the Open picker is easy to navigate: a folder is ONE alphabetical list (favourites and recents no
/// longer form blocks), <i>Recent</i> is a closed folder row on top, the picker opens on the current asset with its path unfolded and the row in view, and the folders a user left open
/// stay open. 🔴 Red-proofs (compiling): <c>sortLeaves: false</c> ⇒ the order row red · Recent drawn as rows ⇒ the folder row red · the open folders not stored ⇒ the reopen red.
/// Renders <c>ce6694-picker.png</c>. Skips without a display (xvfb-run -a).
/// </summary>
[Collection(PanelSnapshotTestCollection.Name)]
public sealed class ThePickerNavigationTests
{
    private sealed class NoIcons : IIconProvider { public bool TryGet(string key, out IconHandle handle) { handle = default; return false; } }

    private static PickerEntry E(string name, string? category) => new(name, name, "", category, null, null, null);

    private static readonly string[] Squads = { "ua-universal-soldier", "ia-attack-order-live", "ua-revive", "ua-posture", "ua-ambush" };

    private static List<PickerEntry> Entries()
    {
        var list = new List<PickerEntry>();
        foreach (var n in Squads) list.Add(E(n, "demos/infantry-and-squads"));
        for (int i = 0; i < 60; i++) list.Add(E($"aa-filler-{i:00}", "demos/infantry-and-squads"));   // siblings above the current one: it is only in view if scrolled to
        list.Add(E("showcase-crossfire", "showcases"));
        list.Add(E("my-first", AssetPickerSource.MyScenarios));
        return list;
    }

    private static PickerRequest Request(string? initial = null, Func<PickerEntry, bool>? fallback = null) => new()
    {
        ContextKey = "t.nav", Title = "Open Asset", Layout = PickerLayout.Tree, ItemsProvider = Entries,
        FolderOrder = AssetPickerLauncher.ScenarioFolderOrder, InitialSelectionId = initial, RecentFallback = fallback,
    };

    [SkippableFact]
    public void CE6694_OneAlphabeticalList_ARecentFolder_OpenOnTheCurrentScenario_AndFoldersRemembered()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var registry = new PickerRegistry { Recent = new RecentStore() };
        registry.SetServices(new NoIcons(), new NodeEditor.Core.DefaultTheme());
        registry.Recent.Push("t.nav", "ua-universal-soldier");
        registry.Recent.Push("t.nav", "ua-revive");          // the newest
        using var frame = UiFrameHarness.Begin(900, 600);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Frames(int n) { for (int i = 0; i < n; i++) frame.Step(registry.DrawFrame); }

        registry.OpenPicker(Request("ua-posture"), _ => { });
        Frames(5);
        var rows = registry.TreeRows();
        Assert.Equal((true, "Recent", 0), (rows[0].IsFolder, rows[0].Label, rows[0].Depth));                    // Recent is a folder row, first
        Assert.DoesNotContain(rows, r => !r.IsFolder && r.Depth == 1);                                         // ... and closed
        var squads = rows.Where(r => !r.IsFolder && r.Depth == 2 && Squads.Contains(r.Label)).Select(r => r.Label).ToArray();
        Assert.Equal(Squads.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToArray(), squads);              // one alphabetical list: no recent block
        var current = rows.Single(r => !r.IsFolder && r.Label == "ua-posture");                                // the path is unfolded
        Assert.InRange(current.Rect.Y, 100f, 540f);                                                            // and the row is in view (the tree child of a 520 px window at 60)
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) { System.IO.Directory.CreateDirectory(dir); frame.Screenshot(System.IO.Path.Combine(dir, "ce6694-picker.png")); }

        // the Recent folder opened by the user: the newest first
        registry.ExpandFolder("Recent");
        Frames(3);
        var recent = registry.TreeRows().SkipWhile(r => r.Label != "Recent").Skip(1).TakeWhile(r => !r.IsFolder).Select(r => r.Label).ToArray();
        Assert.Equal(new[] { "ua-revive", "ua-universal-soldier" }, recent);

        // a steady frame of the open tree allocates nothing beyond the window itself (the same window over an empty list)
        long Steady() { Frames(3); return UiFrameHarness.LeastOfThreeWindows(() =>
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) frame.Step(registry.DrawFrame);
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }) / 20; }
        long withTree = Steady();
        registry.OpenPicker(new PickerRequest { ContextKey = "t.empty", Title = "Open Asset", Layout = PickerLayout.Tree, ItemsProvider = () => new List<PickerEntry>() }, _ => { });
        long window = Steady();
        Assert.True(withTree <= window, $"the tree allocates: {withTree} B a frame against the empty window's {window}");

        // the folders stay open the next time
        registry.OpenPicker(Request(), _ => { });
        Frames(4);
        Assert.Contains(registry.TreeRows(), r => !r.IsFolder && r.Label == "ia-attack-order-live");           // demos/infantry-and-squads still open
        Assert.Contains(registry.TreeRows(), r => !r.IsFolder && r.Label == "ua-revive" && r.Depth == 1);      // Recent too

        // nothing current ⇒ the newest recent of the kind
        registry.OpenPicker(Request("not-listed", e => e.Name.StartsWith("ua-universal", StringComparison.Ordinal)), _ => { });
        Frames(4);
        Assert.Equal("ua-universal-soldier", registry.CurrentChoice()?.Name);
    }
}
