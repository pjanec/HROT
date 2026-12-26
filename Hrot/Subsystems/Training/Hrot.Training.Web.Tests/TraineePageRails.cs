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

    // ── ⭐ CE-3567 W8 / W9 — the Plans card (assign / unassign) and the PLANS tab (the station's offer, release a step) ──

    [Fact]
    public void PlansCard_ShowsAChipPerAssignedPlan_AndUnassignCallsTheService()
    {
        var cut = Open();
        var chips = cut.FindAll(".plans-card .plan-chip");
        Assert.Equal(new[] { "Checkpoint navigation — basic", "Marksmanship — rifle, basic" }, chips.Select(c => c.TextContent.Trim()).ToArray());
        cut.Find(".plans-card .plan-chip[data-plan=nav-basic] .mud-chip-close-button").Click();
        cut.WaitForAssertion(() => Assert.Contains("assign adam-kral nav-basic False", Demo.Calls));
    }

    [Fact]
    public void PlansCard_AddOffersOnlyThePlansNotYetAssigned_AndAddsThePicked()
    {
        var cut = Open();
        var options = cut.FindAll(".plan-add-select option").Select(o => o.GetAttribute("value")).Where(v => v!.Length > 0).ToArray();
        Assert.Equal(new[] { "dr-basic", "fc-courses" }, options);                                         // not the two assigned, not the retired one
        Assert.True(cut.Find("button.plan-add").HasAttribute("disabled"));
        cut.Find(".plan-add-select select").Change("dr-basic");
        cut.Find("button.plan-add").Click();
        cut.WaitForAssertion(() => Assert.Contains("assign adam-kral dr-basic True", Demo.Calls));
    }

    [Fact]
    public void PlansTab_ShowsTheStationsOffer_EveryStepWithItsStateAndReason()
    {
        var cut = Open();
        Assert.Equal("Checkpoint navigation — basic · v3", cut.Find(".planprog-card .font-weight-bold").TextContent.Trim());
        Assert.Equal("recommended next: N-4", cut.Find(".plan-recommended").TextContent.Trim());
        var rows = cut.FindAll(".planprog-card .pstep-row");
        Assert.Equal(5, rows.Count);
        Assert.Contains("passed", rows[0].QuerySelector(".pstep-state")!.TextContent);
        Assert.StartsWith("open", rows[2].QuerySelector(".pstep-state")!.TextContent.Trim());
        Assert.StartsWith("locked", rows[3].QuerySelector(".pstep-state")!.TextContent.Trim());
        Assert.Contains("Pass N-4 first.", rows[4].QuerySelector(".pstep-state")!.TextContent);
    }

    /// <summary>⭐ CE-6652 — every plan row names its step id, so a reason like "Pass N-4 first." points at a row. A title that already starts with the id is not doubled.</summary>
    [Fact]
    public void CE6652_APlanRow_NamesItsStepId()
    {
        Demo.BareStepTitles = true;
        var cut = Open();
        var titles = cut.FindAll(".planprog-card .pstep-row").Select(r => (Step: r.GetAttribute("data-step")!, Title: r.QuerySelector(".pstep-title")!.TextContent.Trim())).ToList();
        Assert.All(titles, t => Assert.StartsWith(t.Step, t.Title));
        Assert.All(titles, t => Assert.DoesNotContain(t.Step + " · " + t.Step, t.Title));
    }

    [Fact]
    public void PlansTab_ReleaseStep_IsOnShutStepsOnly_AndOffersReleasingTheLevel()
    {
        var cut = Open();
        var rows = cut.FindAll(".planprog-card .pstep-row");
        Assert.Equal(new[] { false, false, false, true, true }, rows.Select(r => r.QuerySelector("button.release-step") is not null).ToArray());   // passed and open steps need no release
        Assert.Contains("Level 2 held: no", cut.Find(".plan-level-line").TextContent);
        Assert.Contains("Release level 2", cut.Find(".release-plan-level").TextContent);
    }

    [Fact]
    public void PlansTab_ReleaseStep_OpensTheDialog_AndTheReasonIsRequired()
    {
        var cut = Open();
        cut.FindAll(".planprog-card button.release-step")[0].Click();
        DialogHost.WaitForAssertion(() => Assert.NotEmpty(DialogHost.FindAll(".relstep-reason")));
        Assert.True(DialogHost.Find("button.dialog-release-step").HasAttribute("disabled"));
        DialogHost.Find(".relstep-reason input").Input("passed the same course on the live range 9 Dec");
        DialogHost.Find("button.dialog-release-step").Click();
        cut.WaitForAssertion(() => Assert.Contains("releaseStep adam-kral nav-basic N-4 passed the same course on the live range 9 Dec", Demo.Calls));
    }
}
