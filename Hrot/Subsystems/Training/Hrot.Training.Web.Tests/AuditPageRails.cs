using Bunit;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>W10 — the Audit page: filters (from / to / kind / by) and the event grid — when, by whom, the action as a chip, the subject; a reason on hover.</summary>
public sealed class AuditPageRails : PageRailBase
{
    private IRenderedComponent<AuditPage> Open()
    {
        SignInAdmin();
        var cut = Page<AuditPage>();
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".audit-row")));
        return cut;
    }

    [Fact]
    public void Grid_ListsTheEventsNewestFirst_WithWhoActionAndSubject()
    {
        var rows = Open().FindAll(".audit-row");
        Assert.Equal(6, rows.Count);
        Assert.Equal("horakova", rows[0].QuerySelector(".audit-by")!.TextContent.Trim());
        Assert.Equal("plan published", rows[0].QuerySelector(".chip-action")!.TextContent.Trim());
        Assert.Equal("nav-basic v4", rows[0].QuerySelector(".audit-subject")!.TextContent.Trim());
        Assert.Equal("step released", rows[1].QuerySelector(".chip-action")!.TextContent.Trim());
        Assert.Equal("adam-kral · marksmanship · N-4", rows[1].QuerySelector(".audit-subject")!.TextContent.Trim());
        Assert.Equal("PIN reset", rows[2].QuerySelector(".chip-action")!.TextContent.Trim());
        Assert.Equal("plan retired", rows[5].QuerySelector(".chip-action")!.TextContent.Trim());
    }

    [Fact]
    public void ARelease_ShowsItsReasonOnHover()
    {
        var rows = Open().FindAll(".audit-row");
        Assert.Equal("passed the same course on the live range 9 Dec", rows[1].GetAttribute("title"));
        Assert.True(string.IsNullOrEmpty(rows[0].GetAttribute("title")));
    }

    [Fact]
    public void KindAndByFilters_NarrowTheGrid()
    {
        var cut = Open();
        cut.Find(".f-kind select").Change("release");
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll(".audit-row")));
        cut.Find(".f-kind select").Change("");
        cut.WaitForAssertion(() => Assert.Equal(6, cut.FindAll(".audit-row").Count));
        cut.Find(".f-by select").Change("horakova");
        cut.WaitForAssertion(() => Assert.Equal(2, cut.FindAll(".audit-row").Count));
    }
}
