using Microsoft.Extensions.DependencyInjection;
using Bunit;
using Hrot.Training.Web.Pages;

namespace Hrot.Training.Web.Tests;

/// <summary>/login — the instructor sign-in (WA-2).</summary>
public sealed class LoginPageRails : PageRailBase
{
    public LoginPageRails() : base(signedIn: false) { }

    [Fact]
    public void Login_WrongPassword_ShowsTheRefusal_AndStaysSignedOut()
    {
        var cut = Page<Login>();
        cut.Find(".login-name input").Input("novak");
        cut.Find(".login-password input").Input("nope");
        cut.Find("button.login-go").Click();
        cut.WaitForAssertion(() => Assert.Equal("Wrong login or password.", cut.Find(".login-error").TextContent.Trim()));
        Assert.Null(State.Session);
    }

    [Fact]
    public void Login_RightPassword_SignsIn_AndOpensTheUnit()
    {
        var cut = Page<Login>();
        cut.Find(".login-name input").Input("novak");
        cut.Find(".login-password input").Input("dev");
        cut.Find("button.login-go").Click();
        cut.WaitForAssertion(() => Assert.NotNull(State.Session));
        Assert.Equal("Sgt. Petr Novák", State.Session!.Name);
        Assert.EndsWith("/units/2nd%20Company", Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().Uri);
    }
}
