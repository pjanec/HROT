using Microsoft.Extensions.DependencyInjection;
using Bunit;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>W1 — a unit's overview, as the mockup draws it: the LEVELS card and the trainee grid.</summary>
public sealed class UnitPageRails : PageRailBase
{
    private IRenderedComponent<UnitPage> Open()
    {
        var cut = Page<UnitPage>(p => p.Add(x => x.Unit, "2nd Company"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".levels-card")));
        return cut;
    }

    [Fact]
    public void Title_NamesTheUnitAndTheArea()
    {
        Assert.Equal("2nd Company · Marksmanship — rifle", Open().Find(".page-title").TextContent.Trim());
    }

    [Fact]
    public void LevelsCard_ShowsTheDistribution_TheMean_AndItsTrend()
    {
        var cut = Open();
        var segs = cut.FindAll(".levels-seg").Select(s => (s.GetAttribute("data-level"), s.TextContent.Trim())).ToArray();
        Assert.Equal(new[] { ("1", "14"), ("2", "9"), ("3", "3"), ("4", "1"), ("0", "5") }, segs);   // Basic · Qualified · Advanced · Expert · none
        Assert.Equal(new[] { "none", "Basic", "Qualified", "Advanced", "Expert" }, cut.FindAll(".levels-key").Select(k => k.TextContent.Trim()).ToArray());
        Assert.Equal("mean proficiency 0.61 ▲ +0.04 in 4 weeks", cut.Find(".levels-mean").TextContent.Trim());
    }

    [Fact]
    public void Grid_HasTheColumnsAndTheFiveTrainees_WithTheirFigures()
    {
        var cut = Open();
        var heads = cut.FindAll(".trainee-grid th").Select(h => h.TextContent.Trim()).Where(t => t.Length > 0).ToArray();
        Assert.Equal(new[] { "Trainee", "Level", "Proficiency", "Trend", "Last" }, new[] { "Trainee", "Level", "Proficiency", "Trend", "Last" }.Where(n => heads.Any(h => h.StartsWith(n))).ToArray());   // a sortable header carries a sort-order digit
        var rows = cut.FindAll(".trainee-grid tbody tr");
        Assert.Equal(5, rows.Count);
        Assert.Contains("Pvt. Adam Král", rows[0].TextContent);
        Assert.Equal("Basic", rows[0].QuerySelector(".cell-level")!.TextContent.Trim());
        Assert.Equal("0.68", rows[0].QuerySelector(".prof-bar")!.GetAttribute("aria-valuenow"));
        Assert.Equal("today", rows[0].QuerySelector(".cell-last")!.TextContent.Trim());
        Assert.Equal("2 d", rows[1].QuerySelector(".cell-last")!.TextContent.Trim());
        Assert.Equal("Qualified", rows[1].QuerySelector(".cell-level")!.TextContent.Trim());
        Assert.Equal("never", rows[4].QuerySelector(".cell-last")!.TextContent.Trim());
        Assert.Equal("—", rows[4].QuerySelector(".cell-level")!.TextContent.Trim());
        Assert.All(rows, r => Assert.NotNull(r.QuerySelector("svg.sparkline")));
    }

    [Fact]
    public void Grid_FlagsTheFallingAndTheStalled_Only()
    {
        var chips = Open().FindAll(".trainee-grid tbody tr").Select(r => r.QuerySelector(".chip-flag")?.TextContent.Trim()).ToArray();
        Assert.Equal(new string?[] { null, null, "falling", "stalled", null }, chips);
    }

    [Fact]
    public void ARow_OpensTheTraineesPage()
    {
        var cut = Open();
        cut.FindAll(".trainee-grid tbody tr")[0].Click();
        Assert.EndsWith("/trainees/adam-kral", Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri);
    }

    [Fact]
    public void AUnitOutsideTheScope_ShowsTheRefusal()
    {
        var cut = Page<UnitPage>(p => p.Add(x => x.Unit, "3rd Company"));
        cut.WaitForAssertion(() => Assert.Contains("outside your units", cut.Find(".page-error").TextContent));
        Assert.Empty(cut.FindAll(".levels-card"));
    }
}
