using Bunit;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>W6 — the plan editor: version chips, the action row (Admin only), settings, the parts-and-steps tree, a step's form (id fixed once it has attempts), the unlock rule form, the problems of the draft.</summary>
public sealed class PlanEditorRails : PageRailBase
{
    private IRenderedComponent<PlanEditor> Open(bool admin = true)
    {
        if (admin) SignInAdmin();
        var cut = Page<PlanEditor>(p => p.Add(x => x.Id, "nav-basic"));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".settings-card")));
        return cut;
    }

    [Fact]
    public void Head_ShowsThePublishedVersionAndTheDraftTime()
    {
        var cut = Open();
        Assert.Equal("Checkpoint navigation — basic", cut.Find(".page-title").TextContent.Trim());
        Assert.Equal("v3 published", cut.Find(".chip-published").TextContent.Trim());
        Assert.StartsWith("draft ·", cut.Find(".chip-draft").TextContent.Trim());
    }

    [Fact]
    public void Admin_SeesTheFourActions_Instructor_SeesNone()
    {
        var cut = Open();
        foreach (var c in new[] { "act-save", "act-publish", "act-discard", "act-retire" }) Assert.Single(cut.FindAll("button." + c));
        Assert.Equal("Retire plan", cut.Find("button.act-retire").TextContent.Trim());
        Assert.True(cut.Find("button.act-save").HasAttribute("disabled"));                                  // nothing edited yet

        var ins = new PlanEditorInstructor().Open();
        Assert.Empty(ins.FindAll(".plan-actions"));
        Assert.Empty(ins.FindAll(".tree-tools"));                                                           // no move / remove handles
        Assert.Empty(ins.FindAll(".add-part"));
        Assert.NotEmpty(ins.FindAll(".tree-step"));                                                         // but the plan is readable
    }

    [Fact]
    public void Settings_ShowTheRecommenderPolicy()
    {
        var cut = Open();
        Assert.Equal("in-order", cut.Find(".set-policy select").GetAttribute("value"));
        Assert.Equal("ready", cut.Find(".set-rehearsal select").GetAttribute("value"));
        Assert.Equal("3", cut.Find(".set-suggest input").GetAttribute("value"));
        Assert.Equal("21", cut.Find(".set-stale input").GetAttribute("value"));
    }

    [Fact]
    public void Tree_ListsPartsAndSteps_EachWithItsUnlockInWords()
    {
        var cut = Open();
        var parts = cut.FindAll(".tree-part");
        Assert.Equal(new[] { "Level 1", "Level 2" }, parts.Select(x => x.QuerySelector(".tree-name")!.TextContent.Trim()).ToArray());
        Assert.Equal("always", parts[0].QuerySelector(".tree-sub")!.TextContent.Trim());
        Assert.Equal("level 1 held", parts[1].QuerySelector(".tree-sub")!.TextContent.Trim());
        var steps = cut.FindAll(".tree-step");
        Assert.True(steps.Count >= 4);
        Assert.Contains("N-1", steps[0].QuerySelector(".tree-name")!.TextContent);
        Assert.Equal("always", steps[0].QuerySelector(".tree-sub")!.TextContent.Trim());
    }

    [Fact]
    public void StepWithAttempts_HasAFixedId_AndItsUnlockAsRuleRows()
    {
        var cut = Open();
        cut.Find(".tree-step[data-step=N-4]").Click();
        Assert.Contains("id fixed: it has 31 attempts", cut.Find(".id-locked").TextContent);
        Assert.True(cut.Find(".step-id input").HasAttribute("disabled"));
        Assert.NotEmpty(cut.FindAll(".rule-row"));                                                          // "Unlocks when … any of" + its rows
        Assert.Equal("anyOf", cut.Find(".rule-combinator select").GetAttribute("value"));
        Assert.Single(cut.FindAll("button.content-change"));
        Assert.Single(cut.FindAll("button.rule-edit-json"));
    }

    [Fact]
    public void Problems_ListErrorsAndWarnings_AsTheServiceChecked()
    {
        var cut = Open();
        var rows = cut.FindAll(".problem-row");
        Assert.Equal(3, rows.Count);
        Assert.Equal(2, cut.FindAll(".problem-error").Count);
        Assert.Single(cut.FindAll(".problem-warning"));
        Assert.Contains("N-5: scenario training/navigation/nav-n5-night was not found.", rows[0].TextContent);
        Assert.Contains("Removing N-2 drops 12 attempts of 9 trainees from their progress.", rows[2].TextContent);
        Assert.Equal("Publish needs no errors", cut.Find(".problems-note").TextContent.Trim());
    }

    [Fact]
    public void Publish_WithErrors_IsRefusedAndTheRefusalShows()
    {
        var cut = Open();
        cut.Find("button.act-publish").Click();
        cut.WaitForAssertion(() => Assert.Contains("The draft has 2 errors", cut.Find(".page-error").TextContent));
        Assert.Contains("publish nav-basic v3", Demo.Calls);
    }

    [Fact]
    public void EditingTheName_EnablesSaveDraft_AndSavingSendsTheDraft()
    {
        var cut = Open();
        cut.Find(".set-name input").Input("Checkpoint navigation — basic (2)");
        Assert.False(cut.Find("button.act-save").HasAttribute("disabled"));
        cut.Find("button.act-save").Click();
        cut.WaitForAssertion(() => Assert.Contains(Demo.Calls, c => c.StartsWith("saveDraft nav-basic")));
    }

    [Fact]
    public void DiscardAndRetire_CallTheService()
    {
        var cut = Open();
        cut.Find("button.act-discard").Click();
        cut.WaitForAssertion(() => Assert.Contains("discard nav-basic", Demo.Calls));
        cut.Find("button.act-retire").Click();
        cut.WaitForAssertion(() => Assert.Contains("retire nav-basic True", Demo.Calls));
    }

    private sealed class PlanEditorInstructor : PageRailBase
    {
        public IRenderedComponent<PlanEditor> Open() { var c = Page<PlanEditor>(p => p.Add(x => x.Id, "nav-basic")); c.WaitForAssertion(() => Assert.NotEmpty(c.FindAll(".settings-card"))); return c; }
    }
}
