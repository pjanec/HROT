using Bunit;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>W2 — a trainee's page: the area card, the REHEARSAL card with its gate reason, the weekly chart with the ready line, the attempts grid.</summary>
public sealed class TraineePageRails : PageRailBase
{
    private IRenderedComponent<TraineeDetail> Open()
    {
        var cut = Page<TraineeDetail>(p => p.Add(x => x.Key, "adam-kral"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".attempts-card")));
        return cut;
    }

    [Fact]
    public void Title_NamesTheTraineeHisIdAndUnit() =>
        Assert.Equal("Pvt. Adam Král · CZ-104-88213 · 2nd Coy", Open().Find(".page-title").TextContent.Trim());

    [Fact]
    public void AreaCard_ShowsLevelProficiencyAndReadiness()
    {
        var cut = Open();
        Assert.Equal("Marksmanship — rifle", cut.Find(".area-card .font-weight-bold").TextContent.Trim());
        Assert.Equal("Level 1 · Basic", cut.Find(".chip-level").TextContent.Trim());
        Assert.Equal("proficiency 0.68 · nearly ready", cut.Find(".area-prof").TextContent.Trim());
    }

    [Fact]
    public void RehearsalCard_SaysWhyTheNextOneIsNotOpen()
    {
        var cut = Open();
        Assert.Equal("Rehearsal", cut.Find(".rehearsal-card .font-weight-bold").TextContent.Trim());
        Assert.Contains("cool-down 5 h", cut.Find(".rehearsal-gate").TextContent);
        Assert.Contains("1 more training run", cut.Find(".rehearsal-gate").TextContent);
    }

    [Fact]
    public void WeeklyChart_IsDrawn_WithTheReadyLine()
    {
        var cut = Open();
        Assert.Equal("Proficiency (weekly)", cut.Find(".weekly-card .font-weight-bold").TextContent.Trim());
        Assert.NotEmpty(cut.FindAll(".weekly-chart svg"));
        Assert.Equal("ready 0.80", cut.Find(".ready-line").TextContent.Trim());
    }

    [Fact]
    public void AttemptsGrid_ListsNewestFirst_WithKindResultAndScore()
    {
        var cut = Open();
        var rows = cut.FindAll(".attempts-grid tbody tr");
        Assert.Equal(3, rows.Count);
        Assert.Contains("M-4", rows[0].TextContent); Assert.Equal("GO", rows[0].QuerySelector(".chip-result")!.TextContent.Trim()); Assert.Contains("71", rows[0].TextContent); Assert.Contains("Training", rows[0].TextContent);
        Assert.Contains("M-6", rows[1].TextContent); Assert.Equal("NO-GO", rows[1].QuerySelector(".chip-result")!.TextContent.Trim()); Assert.Contains("52", rows[1].TextContent); Assert.Contains("Rehearsal", rows[1].TextContent);
        Assert.Equal("NO-GO", rows[2].QuerySelector(".chip-result")!.TextContent.Trim()); Assert.Contains("58", rows[2].TextContent);
        Assert.Equal("26 Nov 10:00", rows[0].QuerySelector("td")!.TextContent.Trim());   // UTC, invariant: "26 Nov", never a locale's month name or order
    }

    [Fact]
    public void UnknownTrainee_ShowsTheRefusal()
    {
        var cut = Page<TraineeDetail>(p => p.Add(x => x.Key, "nobody"));
        cut.WaitForAssertion(() => Assert.Contains("There is no trainee", cut.Find(".page-error").TextContent));
    }
}
