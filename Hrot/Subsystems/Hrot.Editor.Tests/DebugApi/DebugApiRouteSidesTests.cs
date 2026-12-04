using System;
using System.Net.Http;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Replication.Services;
using Hrot.Editor.DebugApi;
using Hrot.Presentation.DebugApi;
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

    /// <summary>
    /// ⭐⭐ CE-5050 — a route that READS THE WORLD runs on the main thread (sim side, between two ticks), never on the HTTP listener's thread. 📐 These eight
    /// answered from the listener thread while the tick ran: a split cluster's verify poll of <c>/combat/shots</c> killed SimHost in
    /// <c>QueryCandidateIndex.Build</c> (5 of 8 runs), and a tight <c>/terrain/query</c> loop did the same to the headless editor. ⭐ Proven over a REAL
    /// host: with the main-thread queue NOT drained, none of them answers; drained, each does.
    /// 🔴 Red-proof: <c>/combat/shots</c> back to <c>Task.FromResult</c> ⇒ it answers without a drain ⇒ red.
    /// </summary>
    [Theory(Timeout = 60_000)]
    [InlineData("/combat/shots?last=5")]
    [InlineData("/combat/detonations")]
    [InlineData("/terrain/levels?x=0&y=0")]
    [InlineData("/terrain/query?from=0,0,1&to=10,0,1")]
    [InlineData("/doors")]
    [InlineData("/perception/los?observer=1&target=2")]
    [InlineData("/perception/hearing?listener=1")]
    [InlineData("/world/info")]
    public async Task CE5050_AWorldReadingRoute_WaitsForTheMainThread(string route)
    {
        using var world = new EntityRepository();
        var map = new NetworkEntityMap();
        var dispatcher = new PerspectiveScopedDispatcher(
            new[] { new SubsystemDebugProvider("SimHost", "Scenario", world: () => world, entityMap: () => map) },
            currentPerspective: () => "Scenario", acksPending: null);
        var service = new DebugApiService(dispatcher);
        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDispatcher(dispatcher);
        host.AttachService(service);
        host.Start();
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        var request = client.GetAsync($"http://localhost:{port}{route}");
        await Task.WhenAny(request, Task.Delay(400)).ConfigureAwait(false);
        Assert.False(request.IsCompleted, $"{route} answered before the main thread drained its queue — it ran on the HTTP thread");
        var (status, _) = await DebugApiTestHost.Send(queue, request).ConfigureAwait(false);
        Assert.True((int)status is >= 200 and < 600, $"{route} answered {(int)status}");   // the answer itself (a 404 / 501 on this bare world) is not the point
    }
}
