using System;
using Fdp.Core;
using Fdp.Diagnostics.Contracts.Panels;
using Hrot.Editor.AiShared.Shell;
using Hrot.UI.Common.AddEntity;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Shell;

/// <summary>
/// ⭐⭐ <b><c>CE-18105</c></b> — the <b>Home runway</b> Details view publishes its view model.
/// 📌 Found by T89's walk (<c>docs/presentation/tutorials/TUTORIAL_T89_Pilots_And_Radars.md</c> §3 take 89.2): with an
/// aircraft genuinely selected the view rendered and <c>GET /panels</c> returned <c>fields: NULL</c>, so a walk could
/// read nothing — and <c>details.homerunway</c> is where a return-to-base is authored, which <b>blocks T91</b>
/// (<c>CE-13261</c>) at its central lesson.
/// ⚠ <b>Why it is railed HERE and not in the runway feature's own suite</b> (T-1 would put it in
/// <c>Hrot.Presentation.Tests/Map2D/TheRunwayAuthoringTests.cs</c>): that project does <b>not reference</b>
/// <c>Hrot.Editor.AiShared</c>, so the view type is not visible from it. ⭐ This sits beside
/// <c>TerrainFeatureDetailsViewTests</c>, the sibling Details-view suite in the view's own project.
/// </summary>
[Collection(Hrot.Editor.AiShared.Tests.PanelSnapshotTestCollection.Name)]
public sealed class HomeRunwayDetailsViewPublishesTests
{
    private static HomeRunwayDetailsView View() => new(() => new EntityRepository());

    /// <summary>⭐ The view publishes under the id the panel API serves, so <c>GET /panels/&lt;id&gt;</c> finds it.</summary>
    [Fact]
    public void ItPublishesUnderTheViewId()
    {
        var vm = View().SimulateDraw("scenario_details");
        Assert.Equal("scenario_details/details.homerunway", vm.PanelId);
        Assert.Equal(HomeRunwayDetailsViewDescriptor.ViewId, vm.PanelKind);
    }

    /// <summary>
    /// ⭐⭐⭐ <b>The distinction the walk could not make.</b> A unit with no home runway (a tank, a man) still gets a
    /// published model saying <c>Applies: false</c> — ⛔ so "this unit has no home runway" is no longer
    /// indistinguishable from "this view published nothing".
    /// </summary>
    [Fact]
    public void ItPublishesEvenWhenItDoesNotApply()
    {
        var vm = View().SimulateDraw("scenario_details", applies: false, hasTarget: true);
        Assert.False(vm.Applies);
        Assert.True(vm.HasTarget);
        Assert.Null(vm.Preview);
        Assert.False(vm.IsSet);
        Assert.Empty(vm.Rows);
    }

    /// <summary>⭐ With nothing selected the view still reports itself, with <c>HasTarget</c> false.</summary>
    [Fact]
    public void ItPublishesWithNoTarget()
    {
        var vm = View().SimulateDraw("scenario_details", applies: false, hasTarget: false);
        Assert.False(vm.HasTarget);
        Assert.False(vm.Applies);
    }

    /// <summary>
    /// ⭐⭐ When it DOES apply, the closed pick's text is published — that is the aircraft's current home, the one
    /// reading T91's walk needs. ⚠ A fresh view has made no choice, so it reads <c>HomeRunwayOps.None</c>.
    /// </summary>
    [Fact]
    public void ItPublishesTheClosedPicksText()
    {
        var vm = View().SimulateDraw("scenario_details", applies: true, hasTarget: true);
        Assert.True(vm.Applies);
        Assert.Equal(HomeRunwayOps.None, vm.Preview);
        Assert.False(vm.Open);
        Assert.Empty(vm.Rows);   // the rows exist only while the pick is open
    }

    /// <summary>⭐ The dump is what <c>GET /panels</c> serves — it must carry the fields a walk reads.
    /// ⚠ <b>The dump camel-cases its keys</b> (<c>panelId</c>, not <c>PanelId</c>): a reader that assumes the record's
    /// own casing finds nothing. 📌 This rail caught exactly that mistake in its first run — and it is the same trap
    /// that made a scenario's <c>Header</c> read as absent during T91 (see that tutorial's §3).</summary>
    [Fact]
    public void TheDumpCarriesTheFieldsAWalkReads()
    {
        var json = View().SimulateDraw("scenario_details").Dump()!.ToJsonString();
        Assert.Contains("\"applies\"", json);
        Assert.Contains("\"preview\"", json);
        Assert.Contains("\"rows\"", json);
        Assert.Contains("\"pickX\"", json);
    }
}
