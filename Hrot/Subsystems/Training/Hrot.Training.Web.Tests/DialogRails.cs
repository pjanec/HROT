using Microsoft.Extensions.DependencyInjection;
using Bunit;
using Hrot.Training.Web.Shared;
using MudBlazor;

namespace Hrot.Training.Web.Tests;

/// <summary>W3 — the instructor's forms: new trainee (validated by the SHARED TraineeRules in the browser), reset PIN (shown once), release a level (a required reason).</summary>
public sealed class DialogRails : PageRailBase
{
    private IRenderedComponent<MudDialogProvider> Provider()
    {
        RenderComponent<MudPopoverProvider>();
        return RenderComponent<MudDialogProvider>();
    }

    private async Task<IDialogReference> Show<T>(IRenderedComponent<MudDialogProvider> p, DialogParameters<T> args) where T : Microsoft.AspNetCore.Components.ComponentBase
    {
        var svc = Services.GetRequiredService<IDialogService>();
        IDialogReference? r = null;
        await p.InvokeAsync(async () => r = await svc.ShowAsync<T>("t", args));
        return r!;
    }

    [Fact]
    public async Task NewTrainee_IsValidatedByTheSharedRules_AsYouType_AndCreates()
    {
        var p = Provider();
        await Show(p, new DialogParameters<NewTraineeDialog> { { x => x.Unit, "2nd Company" } });
        Assert.True(p.Find("button.dialog-create").HasAttribute("disabled"));                           // nothing typed
        p.Find(".f-military input").Input("x!");
        p.Find(".f-first input").Input("Ondřej");
        p.Find(".f-last input").Input("Veselý");
        Assert.Contains(p.FindAll(".problem"), e => e.TextContent == Hrot.Training.Contracts.TraineeRules.Validate(new(("x!"), "Ondřej", null, "Veselý", "2nd Company"))[0]);   // the SAME sentence the service would refuse with
        Assert.True(p.Find("button.dialog-create").HasAttribute("disabled"));
        p.Find(".f-military input").Input("CZ-104-88290");
        Assert.Empty(p.FindAll(".problem"));
        Assert.False(p.Find("button.dialog-create").HasAttribute("disabled"));
        Assert.Equal("2nd Company", p.Find(".f-unit input").GetAttribute("value"));                     // the unit page's unit is prefilled
        p.Find("button.dialog-create").Click();
        p.WaitForAssertion(() => Assert.Contains("create CZ-104-88290", Demo.Calls));
    }

    [Fact]
    public async Task ResetPin_ShowsTheNewPinOnce()
    {
        var p = Provider();
        await Show(p, new DialogParameters<ResetPinDialog> { { x => x.Key, "tomas-simek" }, { x => x.Name, "Pvt. Tomáš Šimek" } });
        Assert.Equal("Pvt. Tomáš Šimek", p.Find(".pin-who").TextContent.Trim());
        Assert.Empty(p.FindAll(".pin-value"));                                                          // nothing shown before the reset
        p.Find("button.dialog-reset").Click();
        p.WaitForAssertion(() => Assert.Equal("481037", p.Find(".pin-value").TextContent.Trim()));
        Assert.Equal(new[] { "pin tomas-simek" }, Demo.Calls);
        p.Find("button.dialog-done").Click();
        p.WaitForAssertion(() => Assert.Empty(p.FindAll(".pin-value")));                                // closed: the PIN is gone from the page
    }

    [Fact]
    public async Task Release_RequiresAReason_AndNamesTheLevel()
    {
        var p = Provider();
        await Show(p, new DialogParameters<ReleaseDialog>
        {
            { x => x.Key, "eva-mala" }, { x => x.Name, "Cpl. Eva Malá" }, { x => x.Area, "marksmanship" }, { x => x.AreaName, "Marksmanship" }, { x => x.Held, 2 },
            { x => x.Levels, new Dictionary<int, string> { [1] = "Basic", [2] = "Qualified", [3] = "Advanced", [4] = "Expert" } },
        });
        Assert.Equal("Cpl. Eva Malá · Marksmanship", p.Find(".rel-who").TextContent.Trim());
        Assert.True(p.Find("button.dialog-release").HasAttribute("disabled"));                          // no reason ⇒ no release
        p.Find(".rel-reason input").Input("qualified at the live range 12 Nov");
        Assert.False(p.Find("button.dialog-release").HasAttribute("disabled"));
        p.Find("button.dialog-release").Click();
        p.WaitForAssertion(() => Assert.Equal(new[] { "release eva-mala marksmanship 3 qualified at the live range 12 Nov" }, Demo.Calls));   // the first level ABOVE the one held
    }

    // ── ⭐ CE-3567 — new plan, the plan pick of a new trainee, release a step ──

    [Fact]
    public async Task NewPlan_NeedsAnIdAndAName_AndCreatesTheDraft()
    {
        SignInAdmin();
        var p = Provider();
        await Show(p, new DialogParameters<NewPlanDialog>());
        Assert.True(p.Find("button.dialog-create").HasAttribute("disabled"));
        p.Find(".f-plan-id input").Input("nav-adv");
        p.Find(".f-plan-name input").Input("Checkpoint navigation — advanced");
        Assert.False(p.Find("button.dialog-create").HasAttribute("disabled"));
        p.Find("button.dialog-create").Click();
        p.WaitForAssertion(() => Assert.Contains("createPlan nav-adv Checkpoint navigation — advanced", Demo.Calls));
    }

    [Fact]
    public async Task NewTrainee_OffersTheAssignablePlans_AsAMultiSelect()
    {
        var p = Provider();
        await Show(p, new DialogParameters<NewTraineeDialog> { { x => x.Unit, "2nd Company" } });
        p.WaitForAssertion(() => Assert.Equal(4, p.FindAll(".plan-pick").Count));
        Assert.Contains("Drone operator — basic", p.Find(".f-plans").TextContent);
        Assert.DoesNotContain("test lane", p.Find(".f-plans").TextContent);                               // a retired plan cannot be assigned
    }

    [Fact]
    public async Task ReleaseStep_RequiresAReason_AndNamesThePlanAndTheStep()
    {
        var p = Provider();
        await Show(p, new DialogParameters<ReleaseStepDialog> { { x => x.Key, "adam-kral" }, { x => x.Name, "Pvt. Adam Král" }, { x => x.Plan, "nav-basic" }, { x => x.Step, "N-4" }, { x => x.StepTitle, "N-4 qualification" } });
        Assert.Equal("Pvt. Adam Král · N-4 qualification", p.Find(".relstep-who").TextContent.Trim());
        Assert.True(p.Find("button.dialog-release-step").HasAttribute("disabled"));
        p.Find(".relstep-reason input").Input("live range");
        p.Find("button.dialog-release-step").Click();
        p.WaitForAssertion(() => Assert.Equal(new[] { "releaseStep adam-kral nav-basic N-4 live range" }, Demo.Calls));
    }
}
