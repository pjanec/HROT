using Hrot.Editor.DebugApi;
using Xunit;

namespace Hrot.Editor.Tests.DebugApi;

/// <summary>
/// ⭐ N-8 (DebugApiRouteSides) — which thread a route runs on in the threaded editor. ⭐ CE-1994 (R-1, docs/DESIGN_Simulated_User_Input.md §6): every <c>/ui</c> route is
/// UI-side — it reads the window's input frame, the first-person station and ImGui, all the UI thread's; on the sim worker it would read them off-thread.
/// 🔴 Red-proof (compiles): <c>"/ui"</c> removed from <c>UiPrefixes</c> ⇒ red.
/// </summary>
public sealed class DebugApiRouteSidesTests
{
    [Theory]
    [InlineData("/ui/input")]
    [InlineData("/ui/hud")]
    [InlineData("/ui/hud/click")]
    [InlineData("/ui/hud/key")]
    [InlineData("/ui/imgui/activate")]
    [InlineData("/view/sensor")]
    public void TheUiRoutes_RunOnTheUiThread(string template) => Assert.True(DebugApiRouteSides.IsUiSide(template));

    [Theory]
    [InlineData("/uix")]
    [InlineData("/entities")]
    [InlineData("/sim/play")]
    public void OtherRoutes_StayOnTheSimSide(string template) => Assert.False(DebugApiRouteSides.IsUiSide(template));

    [Theory]
    [InlineData("P", 80)]
    [InlineData("b", 66)]
    [InlineData("7", 55)]
    [InlineData("Shift", 340)]
    [InlineData("Esc", 256)]
    [InlineData("F3", 292)]
    [InlineData("LeftControl", 341)]
    public void AKeyName_IsRaylibsCode(string name, int code) => Assert.Equal(code, DebugApiService.KeyCode(name));

    [Fact]
    public void AnUnknownKeyName_IsNull() => Assert.Null(DebugApiService.KeyCode("Banana"));
}
