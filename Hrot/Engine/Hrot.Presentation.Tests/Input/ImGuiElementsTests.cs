using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Presentation.Raylib;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Input;

/// <summary>
/// ⭐⭐ CE-1994 / TI-2 §7.2 option A (docs/DESIGN_Simulated_User_Input.md) — an ImGui widget by its ID PATH, activated by ImGui itself (<c>igActivateItemByID</c>),
/// in a real (headless) ImGui context. ⭐ Settles the three "measure before building" rows: activation WITHOUT <c>NavEnableKeyboard</c>; a CHILD window's seed;
/// <c>##</c> / <c>###</c> labels — and an integer <c>PushID</c> scope. 🔴 Red-proof (compiles): <c>Resolve</c> seeding the label with 0 instead of the window's id ⇒ red.
/// </summary>
public sealed class ImGuiElementsTests
{
    private static int Frame(Func<string, bool> button)
    {
        int hits = 0;
        ImGui.NewFrame();
        ImGui.Begin("Props###props");
        if (button("Apply")) hits |= 1;
        if (button("Delete##row")) hits |= 2;
        ImGui.PushID(3);
        if (button("Edit")) hits |= 4;
        ImGui.PopID();
        ImGui.BeginChild("inner", new Vector2(200, 100));
        if (button("Go")) hits |= 8;
        ImGui.EndChild();
        bool open = true;
        if (ImGui.Checkbox("Snap", ref open)) hits |= 16;
        ImGui.End();
        ImGui.Render();
        return hits;
    }

    [Theory]
    [InlineData("Props###props/Apply", 1)]
    [InlineData("Props###props/Delete##row", 2)]
    [InlineData("Props###props/#3/Edit", 4)]
    [InlineData("Props###props/inner/Go", 8)]
    [InlineData("Props###props/Snap", 16)]
    public void APath_IsActivatedByImGuiOnTheNextFrame_WithoutKeyboardNavigation(string path, int expected)
    {
        var ctx = ImGui.CreateContext();
        ImGui.SetCurrentContext(ctx);
        try
        {
            var io = ImGui.GetIO();
            io.DisplaySize = new Vector2(1024, 768);
            io.DeltaTime = 1f / 60f;
            io.Fonts.AddFontDefault();
            io.Fonts.Build();
            Assert.Equal(ImGuiConfigFlags.None, io.ConfigFlags & ImGuiConfigFlags.NavEnableKeyboard);   // ⭐ nav OFF, as in the product
            Func<string, bool> button = l => ImGui.Button(l);
            Assert.Equal(0, Frame(button));
            Assert.Equal(0, Frame(button));                       // the windows exist now
            var (r, error) = ImGuiElements.Activate(path);
            Assert.True(r.HasValue, error);
            int hits = 0;
            for (int i = 0; i < 3 && hits == 0; i++) hits = Frame(button);
            Assert.Equal(expected, hits);
            Assert.Equal(0, Frame(button));                       // once, not held
        }
        finally { ImGui.DestroyContext(ctx); }
    }

    [Fact]
    public void AnUnknownWindow_IsRefused_WithAReason()
    {
        var ctx = ImGui.CreateContext();
        ImGui.SetCurrentContext(ctx);
        try
        {
            var io = ImGui.GetIO();
            io.DisplaySize = new Vector2(800, 600);
            io.Fonts.AddFontDefault(); io.Fonts.Build();
            ImGui.NewFrame(); ImGui.Render();
            var (r, error) = ImGuiElements.Activate("Nope/Apply");
            Assert.Null(r);
            Assert.Contains("No ImGui window named 'Nope'", error);
        }
        finally { ImGui.DestroyContext(ctx); }
    }

    // ── CE-18003 (§7.2a) — a scope that CONTAINS a slash: segments express it, a path cannot ───────
    // 📌 Found walking T8a: a picker FOLDER row is PushID(fullPath) + TreeNodeEx("##row"), and a nested
    //    folder's path is "A/B" — which Resolve(string) splits into two scopes, hashing something else.

    [Fact]
    public void CE18003_AScopeContainingASlash_IsOneScopeInSegments_AndTheStringFormCannotSayIt()
    {
        var ctx = ImGui.CreateContext();
        ImGui.SetCurrentContext(ctx);
        try
        {
            var io = ImGui.GetIO();
            io.DisplaySize = new Vector2(1024, 768);
            io.DeltaTime = 1f / 60f;
            io.Fonts.AddFontDefault(); io.Fonts.Build();

            int hits = 0;
            for (int frame = 0; frame < 3; frame++)
            {
                ImGui.NewFrame();
                ImGui.Begin("Picker###picker");
                ImGui.PushID("A/B");                       // ⭐ exactly what a nested picker folder does
                if (ImGui.Button("##row")) hits++;
                ImGui.PopID();
                ImGui.End();
                ImGui.Render();

                if (frame == 1)
                {
                    // ⛔ the string form: split on '/' ⇒ scopes "A" then "B" ⇒ a DIFFERENT id, so nothing is activated
                    var (byPath, _) = ImGuiElements.Resolve("Picker###picker/A/B/##row");
                    // ⭐ the segment form: "A/B" stays ONE scope, as PushID hashed it
                    var (bySegments, segError) = ImGuiElements.Resolve(
                        new[] { "Picker###picker", "A/B", "##row" });

                    Assert.True(bySegments.HasValue, segError);
                    Assert.True(byPath.HasValue);
                    Assert.NotEqual(byPath!.Value.Id, bySegments!.Value.Id);   // 🔴 the whole defect, in one line

                    ImGuiElements.Activate(new[] { "Picker###picker", "A/B", "##row" });
                }
            }

            Assert.Equal(1, hits);   // ⭐ the segment form really pressed it
        }
        finally { ImGui.DestroyContext(ctx); }
    }

    // ── CE-18000 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the miss NAMES the open windows ──────
    // 📌 Found walking tutorial T8a: `focus {"window":"New Scenario"}` 404'd for five frames while the picker
    //    was open as `New Scenario##picker`, and the only way to learn the `##picker` suffix was to read
    //    PickerWindow.cs — which the ai-debug-http skill forbids. §7.2 had PROMISED a 404 naming the windows.

    [Fact]
    public void CE18000_AWindowMiss_NamesTheOpenWindows_AndWhereEachCameFrom()
    {
        ImGuiElements.ClearWindowNameSources();
        try
        {
            ImGuiElements.AddWindowNameSource(() => new[]
            {
                new ImGuiElements.WindowName("New Scenario##picker", "asset picker"),
                new ImGuiElements.WindowName("Properties###properties", "managed window"),
            });
            var miss = ImGuiElements.WindowMiss("New Scenario");

            Assert.Contains("No ImGui window named 'New Scenario'", miss);
            Assert.Contains("New Scenario##picker", miss);      // ⭐ the name the caller actually needed
            Assert.Contains("asset picker", miss);              // ⭐ and WHERE it came from
            Assert.Contains("Properties###properties", miss);
            Assert.Contains("BEST EFFORT", miss);               // ⛔ never read as "these are all the windows"
        }
        finally { ImGuiElements.ClearWindowNameSources(); }
    }

    [Fact]
    public void CE18000_ASourceThatThrows_IsSkipped_AndDoesNotBlindTheRest()
    {
        ImGuiElements.ClearWindowNameSources();
        try
        {
            ImGuiElements.AddWindowNameSource(() => throw new InvalidOperationException("a host mid-teardown"));
            ImGuiElements.AddWindowNameSource(() => new[] { new ImGuiElements.WindowName("Properties###properties", "managed window") });

            var names = ImGuiElements.AddressableWindows();

            Assert.Single(names);
            Assert.Equal("Properties###properties", names[0].Name);
        }
        finally { ImGuiElements.ClearWindowNameSources(); }
    }

    [Fact]
    public void CE18000_WithNoSource_TheMissSaysSo_RatherThanImplyingNothingIsOpen()
    {
        ImGuiElements.ClearWindowNameSources();
        var miss = ImGuiElements.WindowMiss("New Scenario");

        Assert.Contains("No open window is reported", miss);
        Assert.Contains("Title###id", miss);        // ⭐ the conventions, so the caller is not left guessing
        Assert.Contains("Title##picker", miss);
    }

    [Fact]
    public void CE18000_TheSameSource_IsNotRegisteredTwice()
    {
        ImGuiElements.ClearWindowNameSources();
        try
        {
            Func<IEnumerable<ImGuiElements.WindowName>> source =
                () => new[] { new ImGuiElements.WindowName("Properties###properties", "managed window") };
            ImGuiElements.AddWindowNameSource(source);
            ImGuiElements.AddWindowNameSource(source);

            Assert.Single(ImGuiElements.AddressableWindows());   // ⛔ a host built twice must not double the list
        }
        finally { ImGuiElements.ClearWindowNameSources(); }
    }

    private static IntPtr Context(Vector2 size)
    {
        var ctx = ImGui.CreateContext();
        ImGui.SetCurrentContext(ctx);
        var io = ImGui.GetIO();
        io.DisplaySize = size;
        io.DeltaTime = 1f / 60f;
        io.Fonts.AddFontDefault();
        io.Fonts.Build();
        return ctx;
    }

    /// <summary>⭐ §10 / R-2 — the window ImGui hovers at a point, by NAME (ImGui's own <c>FindHoveredWindowEx</c>; the <c>Name</c> offset measured here), and
    /// "a panel covers the map here" = a hovered window that is not the dock-space host. 🔴 Red-proof (compiles): the name read at offset 0 ⇒ garbage ⇒ red.</summary>
    [Fact]
    public void TheWindowAtAPoint_IsNamed_AndTheDockSpaceHostIsNotAPanel()
    {
        var ctx = Context(new Vector2(1000, 800));
        try
        {
            void Frame()
            {
                ImGui.NewFrame();
                ImGui.SetNextWindowPos(Vector2.Zero); ImGui.SetNextWindowSize(new Vector2(1000, 800));
                ImGui.Begin(ImGuiElements.DockSpaceHost, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoBringToFrontOnFocus);
                ImGui.End();
                ImGui.SetNextWindowPos(new Vector2(600, 500)); ImGui.SetNextWindowSize(new Vector2(300, 200));
                ImGui.Begin("Timeline");
                ImGui.Text("x");
                ImGui.End();
                ImGui.Render();
            }
            Frame(); Frame();
            Assert.Equal("Timeline", ImGuiElements.WindowAt(new Vector2(700, 600)));
            Assert.Equal("Timeline", ImGuiElements.PanelOver(new Vector2(700, 600)));
            Assert.Equal(ImGuiElements.DockSpaceHost, ImGuiElements.WindowAt(new Vector2(100, 100)));
            Assert.Null(ImGuiElements.PanelOver(new Vector2(100, 100)));   // ⭐ the map's area: no panel
        }
        finally { ImGui.DestroyContext(ctx); }
    }

    /// <summary>⭐ §10 — the map's right-click menu is MACHINE-READABLE: its open items with labels, action ids, enabled and rectangles, as it drew them; a click
    /// at an item's centre fires that item's action — the menu's own click. 🔴 Red-proof (compiles): the item recorded before <c>MenuItem</c> ⇒ the rectangle is
    /// the previous item's ⇒ the click fires the wrong action ⇒ red.</summary>
    [Fact]
    public void TheMapMenu_ListsItsDrawnItems_AndAClickAtAnItemsCentreFiresIt()
    {
        var ctx = Context(new Vector2(1000, 800));
        try
        {
            var menu = new GizmoMap.Presentation.ContextMenuAdapter();
            int fired = -1;
            var io = ImGui.GetIO();
            void Frame() { ImGui.NewFrame(); menu.DrawScheduled((_, a) => fired = a); ImGui.Render(); }
            Frame();
            io.AddMousePosEvent(300, 300);
            menu.Schedule(7, "[{\"id\":11,\"label\":\"Select\"},{\"separator\":true},{\"id\":12,\"label\":\"Possess (FPS)\",\"shortcut\":\"P\"},{\"id\":13,\"label\":\"Delete\",\"enabled\":false}]");
            Frame(); Frame();
            Assert.True(menu.IsOpen);
            Assert.Equal(new[] { "Select", "Possess (FPS)", "Delete" }, System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(menu.OpenItems, i => i.Label)));
            var possess = menu.OpenItems[1];
            Assert.Equal(12, possess.ActionId);
            Assert.False(menu.OpenItems[2].Enabled);
            var c = (possess.Min + possess.Max) * 0.5f;
            io.AddMousePosEvent(c.X, c.Y); Frame();
            io.AddMouseButtonEvent(0, true); Frame();
            io.AddMouseButtonEvent(0, false); Frame();
            Assert.Equal(12, fired);
            Frame();
            Assert.False(menu.IsOpen);
        }
        finally { ImGui.DestroyContext(ctx); }
    }

    /// <summary>⭐ CE-6592 ⑤ (ui; the tutorial lane's question) — a SUBMENU header (the empty ground's <i>Add Entity ▸</i>) is listed as a drawn item (Submenu, action −1);
    /// a click at its centre opens it, and its items are then listed and fire like any leaf. 🔴 Red-proof (compiles): the header not recorded ⇒ only
    /// "Measurement Tool" is listed ⇒ red.</summary>
    [Fact]
    public void CE6592_TheMapMenusSubmenuHeader_IsListed_AndOpensToItsItems()
    {
        var ctx = Context(new Vector2(1000, 800));
        try
        {
            var menu = new GizmoMap.Presentation.ContextMenuAdapter();
            int fired = -1;
            var io = ImGui.GetIO();
            void Frame() { ImGui.NewFrame(); menu.DrawScheduled((_, a) => fired = a); ImGui.Render(); }
            Frame();
            io.AddMousePosEvent(300, 300);
            menu.Schedule(7, "[{\"label\":\"Add Entity\",\"children\":[{\"id\":21,\"label\":\"Friendly...\"},{\"id\":22,\"label\":\"Hostile...\"}]},{\"id\":31,\"label\":\"Measurement Tool\"}]");
            Frame(); Frame();
            var header = System.Linq.Enumerable.Single(menu.OpenItems, i => i.Label == "Add Entity");
            Assert.True(header.Submenu);
            Assert.Equal(-1, header.ActionId);
            var c = (header.Min + header.Max) * 0.5f;
            io.AddMousePosEvent(c.X, c.Y); Frame(); Frame();
            io.AddMouseButtonEvent(0, true); Frame();
            io.AddMouseButtonEvent(0, false); Frame(); Frame();
            var friendly = System.Linq.Enumerable.Single(menu.OpenItems, i => i.Label == "Friendly...");
            var f = (friendly.Min + friendly.Max) * 0.5f;
            io.AddMousePosEvent(f.X, f.Y); Frame();
            io.AddMouseButtonEvent(0, true); Frame();
            io.AddMouseButtonEvent(0, false); Frame();
            Assert.Equal(21, fired);
        }
        finally { ImGui.DestroyContext(ctx); }
    }
}
