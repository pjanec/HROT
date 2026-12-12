using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>W4 — a scenario's statistics: pass rate, the score histogram with the pass line, the most often failed indicators, the pass-rate trend.</summary>
public sealed class ScenarioPageRails : PageRailBase
{
    private IRenderedComponent<ScenarioPage> Open()
    {
        var cut = Page<ScenarioPage>(p => p.Add(x => x.Plan, "marksmanship").Add(x => x.Step, "M-6"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".passrate-card")));
        return cut;
    }

    [Fact]
    public void Title_NamesTheScenario() => Assert.Equal("M-6 Qualification · Rehearsal · Level 2", Open().Find(".page-title").TextContent.Trim());

    [Fact]
    public void PassRate_ShowsThePercentAndTheCount()
    {
        var cut = Open();
        Assert.Equal("58 %", cut.Find(".passrate-value").TextContent.Trim());
        Assert.Equal("of 43", cut.Find(".passrate-of").TextContent.Trim());
    }

    [Fact]
    public void Histogram_HasTenBars_WithThePassLine_AndGreenAbovePass()
    {
        var cut = Open();
        var bars = cut.FindAll(".hist-bar");
        Assert.Equal(10, bars.Count);
        Assert.Equal(new[] { "1", "1", "2", "2", "4", "8", "9", "8", "5", "3" }, bars.Select(b => b.GetAttribute("data-count")).ToArray());
        Assert.Equal(6, bars.Count(b => b.ClassList.Contains("hist-fail")));                                // the first six buckets are below the pass line
        Assert.Equal(4, bars.Count(b => b.ClassList.Contains("hist-pass")));
        Assert.Equal("pass", cut.Find(".hist-passline").TextContent.Trim());
    }

    [Fact]
    public void MostOftenFailed_RanksTheIndicators_WithIconsAndPercentages()
    {
        var rows = Open().FindAll(".failed-row");
        Assert.Equal(new[] { "Hits at 250–300 m", "Reaction time", "Steadiness (standing)", "Miss bias low-left" }, rows.Select(r => r.QuerySelector(".failed-name")!.TextContent.Trim()).ToArray());
        Assert.Equal(new[] { "62 %", "31 %", "24 %", "18 %" }, rows.Select(r => r.QuerySelector(".failed-pct")!.TextContent.Trim()).ToArray());
        Assert.All(rows, r => Assert.NotNull(r.QuerySelector("svg.failed-icon")));
    }

    [Fact]
    public void Trend_IsDrawn() => Assert.NotNull(Open().Find(".trend-card svg.sparkline polyline"));

    [Fact]
    public void UnknownStep_ShowsTheRefusal()
    {
        var cut = Page<ScenarioPage>(p => p.Add(x => x.Plan, "marksmanship").Add(x => x.Step, "M-99"));
        cut.WaitForAssertion(() => Assert.Contains("There is no step", cut.Find(".page-error").TextContent));
    }

    // ── ⭐ CE-3567 W8 — the Scenarios page picks a plan and a step instead of typing ids ──

    [Fact]
    public void ScenariosIndex_PicksThePlanThenTheStep_AndOpenNeedsBoth()
    {
        var cut = Page<Hrot.Training.Web.Pages.ScenariosIndex>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".s-plan option")));
        var plans = cut.FindAll(".s-plan option").Select(o => o.GetAttribute("value")).Where(v => v!.Length > 0).ToArray();
        Assert.Contains("nav-basic", plans); Assert.Contains("mk-basic", plans);
        Assert.Equal(new[] { "" }, cut.FindAll(".s-step option").Select(o => o.GetAttribute("value")).ToArray());     // no steps before a plan
        Assert.True(cut.Find("button.s-open").HasAttribute("disabled"));
        cut.Find(".s-plan select").Change("nav-basic");
        cut.WaitForAssertion(() => Assert.True(cut.FindAll(".s-step option").Count > 1));
        Assert.Equal("N-1", cut.FindAll(".s-step option")[1].GetAttribute("value"));
        cut.Find(".s-step select").Change("N-3");
        Assert.False(cut.Find("button.s-open").HasAttribute("disabled"));
        cut.Find("button.s-open").Click();
        Assert.EndsWith("/scenarios/nav-basic/N-3", Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri);
    }
}
