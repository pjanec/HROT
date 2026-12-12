using Bunit;
using Hrot.Training.Web.Shared;

namespace Hrot.Training.Web.Tests;

/// <summary>The shell of every page: the app bar names the instructor, the drawer lists Units · Trainees · Scenarios, with Plans and Audit shown disabled (§37 WA-2).</summary>
public sealed class LayoutRails : PageRailBase
{
    private IRenderedFragment Shell() => RenderComponent<MainLayout>(p => p.Add(l => l.Body, "<p class=\"body\">page</p>"));

    [Fact]
    public void AppBar_NamesTheInstructor_AndTheDrawerListsThePages()
    {
        var cut = Shell();
        Assert.Equal("HROT Training", cut.Find(".app-title").TextContent.Trim());
        Assert.Equal("Sgt. Petr Novák · Instructor", cut.Find(".app-who").TextContent.Trim());
        var links = cut.FindAll(".app-drawer .mud-nav-link").Select(l => l.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "Units", "Trainees", "Scenarios", "Plans", "Audit" }, links);
        var disabled = cut.FindAll(".app-drawer .mud-nav-link-disabled").Select(l => l.TextContent.Trim()).ToArray();
        Assert.Empty(disabled);   // ⭐ CE-3567 PE-1 / PE-15 — Plans and Audit are enabled
    }

    [Fact]
    public void SignedOut_NoDrawer_NoName()
    {
        State.SignOut();
        var cut = Shell();
        Assert.Empty(cut.FindAll(".app-drawer"));
        Assert.Empty(cut.FindAll(".app-who"));
    }
}
