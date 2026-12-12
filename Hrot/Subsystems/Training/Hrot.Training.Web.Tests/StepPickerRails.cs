using Bunit;
using Hrot.Training.Contracts;
using Hrot.Training.Web.Shared;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;

namespace Hrot.Training.Web.Tests;

/// <summary>W7 — the step picker over the service's content list: search, kind / area / level filters, the grid, the selected entry's What / Skills / Judge, Pick returns the entry.</summary>
public sealed class StepPickerRails : PageRailBase
{
    private async Task<(IRenderedComponent<MudDialogProvider> P, IDialogReference R)> Show(string kind = "scenario", string current = "")
    {
        RenderComponent<MudPopoverProvider>();
        var p = RenderComponent<MudDialogProvider>();
        var content = Demo.ListContentAsync(State.Session!).Result.Value!;
        var svc = Services.GetRequiredService<IDialogService>();
        IDialogReference? r = null;
        await p.InvokeAsync(async () => r = await svc.ShowAsync<StepPickerDialog>("t", new DialogParameters<StepPickerDialog> { { x => x.Content, content }, { x => x.Kind, kind }, { x => x.Current, current } }));
        return (p, r!);
    }

    [Fact]
    public async Task Grid_ListsTheScenarios_WithPathAreaLevelKindAndSkills()
    {
        var (p, _) = await Show();
        var rows = p.FindAll(".pick-row");
        Assert.Equal(3, rows.Count);                                                                        // scenarios only; the course is under Courses
        Assert.Equal("N-5 Night navigation", rows[0].QuerySelector(".pick-title")!.TextContent.Trim());
        Assert.Equal("training/navigation/nav-n5-night-3cp", rows[0].QuerySelector(".pick-path")!.TextContent.Trim());
        Assert.Contains("navigation · 2", rows[0].TextContent);
        Assert.Contains("training", rows[0].TextContent); Assert.Contains("3", rows[0].TextContent);
    }

    [Fact]
    public async Task Search_NarrowsTheGrid_AndTheKindSwitchesToCourses()
    {
        var (p, _) = await Show();
        p.Find(".pick-search input").Input("night");
        Assert.Equal(2, p.FindAll(".pick-row").Count);
        p.Find(".pick-search input").Input("");
        p.Find(".pick-kind select").Change("course");
        Assert.Equal("Drone basic route", p.Find(".pick-row .pick-title").TextContent.Trim());
        p.Find(".pick-level select").Change("2");
        Assert.Empty(p.FindAll(".pick-row"));
        Assert.Contains("Nothing matches", p.Find(".pick-none").TextContent);
    }

    [Fact]
    public async Task SelectingARow_ShowsWhatSkillsAndJudge_AndPickReturnsIt()
    {
        var (p, r) = await Show();
        Assert.True(p.Find("button.dialog-pick").HasAttribute("disabled"));                                 // nothing picked yet
        p.Find(".pick-row[data-path='training/navigation/nav-n5-night-3cp']").Click();
        Assert.Contains("What: three checkpoints after dusk, NVG allowed", p.Find(".pick-detail").TextContent);
        Assert.Contains("Skills: nav.route · nav.pace · nav.map-read", p.Find(".pick-detail").TextContent);
        Assert.Contains("Judge: all three checkpoints in 25 minutes", p.Find(".pick-detail").TextContent);
        p.Find("button.dialog-pick").Click();
        var res = await r.Result;
        Assert.Equal("training/navigation/nav-n5-night-3cp", ((ContentEntry)res!.Data!).Path);
    }
}
