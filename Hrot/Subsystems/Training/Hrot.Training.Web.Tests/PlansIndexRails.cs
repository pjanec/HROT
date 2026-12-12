using Bunit;
using Hrot.Training.Web.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Hrot.Training.Web.Tests;

/// <summary>W5 — the plans grid: name and id, version, steps, trainees, the status chips (draft · N problems · newer installed · retired), Show retired, New plan for an Admin only, a row opens the editor.</summary>
public sealed class PlansIndexRails : PageRailBase
{
    private IRenderedComponent<PlansIndex> Open()
    {
        var cut = Page<PlansIndex>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".plans-grid tbody tr")));
        return cut;
    }

    [Fact]
    public void Grid_ListsEveryPlan_WithVersionStepsAndTrainees()
    {
        var rows = Open().FindAll(".plans-grid tbody tr");
        Assert.Equal(4, rows.Count);
        Assert.Equal("Checkpoint navigation — basic", rows[0].QuerySelector(".plan-name")!.TextContent.Trim());
        Assert.Equal("nav-basic", rows[0].QuerySelector(".plan-id")!.TextContent.Trim());
        Assert.Equal(("v3", "4", "18"), (rows[0].QuerySelector(".plan-version")!.TextContent.Trim(), rows[0].QuerySelector(".plan-steps")!.TextContent.Trim(), rows[0].QuerySelector(".plan-trainees")!.TextContent.Trim()));
        Assert.Equal(("v2", "12", "27"), (rows[1].QuerySelector(".plan-version")!.TextContent.Trim(), rows[1].QuerySelector(".plan-steps")!.TextContent.Trim(), rows[1].QuerySelector(".plan-trainees")!.TextContent.Trim()));
    }

    [Fact]
    public void Status_ShowsDraft_Problems_NewerInstalled_AndNothingForAHealthyPlan()
    {
        var rows = Open().FindAll(".plans-grid tbody tr");
        Assert.Equal("draft", rows[0].QuerySelector(".chip-draft")!.TextContent.Trim());
        Assert.Empty(rows[1].QuerySelectorAll(".mud-chip"));                                               // mk-basic: nothing needs attention
        Assert.Equal("2 problems", rows[2].QuerySelector(".chip-problems")!.TextContent.Trim());
        Assert.Equal("newer installed", rows[3].QuerySelector(".chip-installed")!.TextContent.Trim());
    }

    [Fact]
    public void Retired_AreHiddenUntilAsked_AndGreyed()
    {
        var cut = Open();
        Assert.Empty(cut.FindAll(".chip-retired"));
        cut.Find(".show-retired input").Change(true);
        cut.WaitForAssertion(() => Assert.Equal(5, cut.FindAll(".plans-grid tbody tr").Count));
        Assert.Equal("retired", cut.Find(".chip-retired").TextContent.Trim());
        Assert.Equal("5 plans", cut.Find(".plans-count").TextContent.Trim());
    }

    [Fact]
    public void NewPlan_IsForAnAdminOnly()
    {
        Assert.Empty(Open().FindAll("button.new-plan"));                                                   // Sgt. Novák (Instructor): the grid, read-only
        var admin = new PlansIndexAdmin();
        Assert.Single(admin.Open().FindAll("button.new-plan"));
    }

    [Fact]
    public void ARow_OpensTheEditor()
    {
        var cut = Open();
        cut.FindAll(".plans-grid tbody tr")[0].Click();
        Assert.EndsWith("/plans/nav-basic", Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri);
    }

    private sealed class PlansIndexAdmin : PageRailBase
    {
        public PlansIndexAdmin() : base(false) => SignInAdmin();
        public IRenderedComponent<PlansIndex> Open() { var c = Page<PlansIndex>(); c.WaitForAssertion(() => Assert.NotEmpty(c.FindAll(".plans-grid tbody tr"))); return c; }
    }
}
