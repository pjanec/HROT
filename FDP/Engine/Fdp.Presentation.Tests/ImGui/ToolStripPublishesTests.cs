using System;
using System.Linq;
using Fdp.Presentation.WindowManager;
using Xunit;

namespace Fdp.Presentation.Tests;

/// <summary>
/// ⭐⭐ <b><c>CE-18110</c></b> — a tool strip publishes what it drew, so a walk can enumerate its tiles and tell
/// whether a tool is ARMED.
/// 📌 Found walking T91 (<c>CE-13261</c>): the Terrain strip opened and could even be driven blind by ImGui path,
/// but <c>GET /panels/terrain_tools</c> answered <i>"instrumented but has published no model"</i> — so the walk
/// could not read the Earthworks family, nor confirm the Runway pick had armed.
/// ⭐ The model is built by the BASE <see cref="ToolStripWindow"/>, so every strip gains it by construction rather
/// than each host remembering to wire one (CLAUDE.md "shared and unified").
/// ⚠ Sits beside <see cref="ToolStripLayoutTests"/>, the strip's own suite (T-1).
/// </summary>
public class ToolStripPublishesTests
{
    /// <summary>⭐ The record is the contract a walk reads — and the rectangle is what it CLICKS.</summary>
    [Fact]
    public void ATileCarriesItsLabelLitStateAndRectangle()
    {
        var tile = new ToolStripTileViewModel("##ts_earthworks", "Earthworks", Lit: true, HasFamily: true, 10f, 20f, 40f, 46f)
        {
            Members = new[] { "Runway", "Ditch", "Berm" },
        };
        Assert.Equal("Earthworks", tile.Label);
        Assert.True(tile.Lit);
        Assert.Equal((10f, 20f, 40f, 46f), (tile.X, tile.Y, tile.X2, tile.Y2));
        Assert.Contains("Runway", tile.Members);
    }

    /// <summary>
    /// ⭐⭐ <b>The ▾ bar has its OWN rectangle.</b> 📌 Measured on the Terrain strip: clicking just right of the
    /// tile (<c>x2 + 6</c>) does NOT open the family — the bar is a separate hit zone, so it publishes its own rect.
    /// </summary>
    [Fact]
    public void AFamilyTilePublishesTheBarThatOpensIt()
    {
        var tile = new ToolStripTileViewModel("##ts_earthworks", "Earthworks", false, true, 661, 183, 675, 209)
        {
            Members = new[] { "Runway" },
            BarX = 676, BarY = 183, BarX2 = 684, BarY2 = 209,
        };
        Assert.NotEqual(tile.X2, tile.BarX);
        Assert.Equal((676f, 183f, 684f, 209f), (tile.BarX, tile.BarY, tile.BarX2, tile.BarY2));
    }

    /// <summary>⭐ A plain tile has no family and offers no members — the walk clicks it directly.</summary>
    [Fact]
    public void APlainTileOffersNoMembers()
    {
        var tile = new ToolStripTileViewModel("##ts_select", "Select", Lit: false, HasFamily: false, 0f, 0f, 30f, 26f);
        Assert.False(tile.HasFamily);
        Assert.Empty(tile.Members);
    }

    /// <summary>
    /// ⭐⭐⭐ The question the walk could not answer: <b>is a tool armed?</b> It is on the strip's own model now, so
    /// an arming is CONFIRMED rather than inferred from whether an entity happened to appear.
    /// </summary>
    [Fact]
    public void TheStripSaysWhetherAToolIsArmed()
    {
        var vm = new ToolStripPanelViewModel("terrain_tools", "tool-strip", "Terrain", AnyToolArmed: true,
            "Row", new[] { new ToolStripTileViewModel("##ts_earthworks", "Earthworks", true, true, 1, 2, 3, 4) });
        Assert.True(vm.AnyToolArmed);
        Assert.Equal("terrain_tools", vm.PanelId);
        Assert.Equal("tool-strip", vm.PanelKind);
        Assert.Single(vm.Tiles);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>The rows of an OPEN family.</b> Picking a member means clicking inside a transient ImGui popup that
    /// the host does not even list among its windows — so the walk needs the ROW's own rectangle. 📌 This is the
    /// same recipe that beat the combo on the Home runway view (CE-18109's note).
    /// </summary>
    [Fact]
    public void AnOpenFamilyPublishesItsRowsWithRectangles()
    {
        var vm = new ToolStripPanelViewModel("terrain_tools", "tool-strip", "Terrain", false, "Row",
            Array.Empty<ToolStripTileViewModel>())
        {
            OpenRows = new[]
            {
                new ToolStripRowViewModel("Earthworks", "Ditch", false, 10, 100, 200, 118),
                new ToolStripRowViewModel("Earthworks", "Runway", true, 10, 118, 200, 136),
            },
        };
        Assert.Equal(2, vm.OpenRows.Count);
        var runway = vm.OpenRows.Single(r => r.Label == "Runway");
        Assert.True(runway.Chosen);
        Assert.Equal("Earthworks", runway.Owner);
        Assert.Equal((10f, 118f, 200f, 136f), (runway.X, runway.Y, runway.X2, runway.Y2));
    }

    /// <summary>⭐ With no family open the list is empty — ⛔ never null, so a reader need not special-case it.</summary>
    [Fact]
    public void WithNoFamilyOpenTheRowsAreEmpty()
    {
        var vm = new ToolStripPanelViewModel("terrain_tools", "tool-strip", "Terrain", false, "Row",
            Array.Empty<ToolStripTileViewModel>());
        Assert.NotNull(vm.OpenRows);
        Assert.Empty(vm.OpenRows);
    }

    /// <summary>⭐ The dump is what <c>GET /panels</c> serves. ⚠ Its keys are camel-cased (that trap cost a red
    /// first time round on the Home runway view's rail).</summary>
    [Fact]
    public void TheDumpCarriesTheTilesAndTheArmedFlag()
    {
        var vm = new ToolStripPanelViewModel("terrain_tools", "tool-strip", "Terrain", false, "Row",
            new[] { new ToolStripTileViewModel("##ts_walls", "Walls", false, true, 5, 6, 7, 8) { Members = new[] { "Wall" } } });
        var json = vm.Dump()!.ToJsonString();
        Assert.Contains("\"anyToolArmed\"", json);
        Assert.Contains("\"tiles\"", json);
        Assert.Contains("\"Walls\"", json);
        Assert.Contains("\"members\"", json);
    }
}
