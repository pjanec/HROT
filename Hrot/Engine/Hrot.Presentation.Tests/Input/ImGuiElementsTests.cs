using System;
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
}
