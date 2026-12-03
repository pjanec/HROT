using Hrot.Training.Station;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Runner;
using Hrot.Editor.DebugApi;
using Xunit;

namespace Hrot.Editor.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TrainingEditorCollection { public const string Name = "TrainingEditor"; }

/// <summary>
/// One real headless editor, started through the ONE host start (so the NAS is seeded, §22) with its debug API on a free port — shared by the CE-4722 rails.
/// The routes run on the main thread, so every call pumps the editor's frames meanwhile.
/// </summary>
public sealed class TrainingEditorFixture : IDisposable
{
    public EditorSubsystem Editor { get; } = new();
    public int Port { get; } = DebugApiTestHost.FreePort();
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(120) };

    public TrainingEditorFixture()
    {
        string? before = Environment.GetEnvironmentVariable("HROT_DEBUG_API_PORT");
        Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", Port.ToString());
        try { new SubsystemOrchestrator(new ISubsystem[] { Editor }, new RunnerOptions { Headless = true }).Initialize(); }
        finally { Environment.SetEnvironmentVariable("HROT_DEBUG_API_PORT", before); }
    }

    public (System.Net.HttpStatusCode Status, string Body) Call(string method, string path, string json = "{}")
    {
        var task = method == "GET"
            ? _client.GetAsync($"http://localhost:{Port}{path}")
            : _client.PostAsync($"http://localhost:{Port}{path}", new StringContent(json, System.Text.Encoding.UTF8, "application/json"));
        var until = DateTime.UtcNow.AddSeconds(90);
        while (!task.IsCompleted && DateTime.UtcNow < until) { Editor.Update(0.016f); System.Threading.Thread.Sleep(1); }
        Assert.True(task.IsCompleted, $"{method} {path} did not answer in 90 s");
        var response = task.GetAwaiter().GetResult();
        return (response.StatusCode, response.Content.ReadAsStringAsync().GetAwaiter().GetResult());
    }

    public (System.Net.HttpStatusCode Status, JsonNode Body) Json(string method, string path, string json = "{}")
    {
        var (status, body) = Call(method, path, json);
        var parsed = JsonNode.Parse(body)!;
        return (status, parsed["data"] ?? parsed);   // the host's envelope is {ok, data, error}
    }

    public void Dispose() { try { Editor.Shutdown(); } finally { _client.Dispose(); } }
}

/// <summary>
/// ⭐ CE-4722 (DESIGN_Training_Data_And_Rules §24) — the editor owns ONE embedded training service; its debug routes read the store and move ONLY the
/// service's clock. 🔴 Red-proofs: the clock route ignoring <c>addHours</c> ⇒ <c>TrainingClock_MovesOnlyTheServiceClock</c>; the editor not passing
/// <c>training:</c> to its debug service ⇒ <c>EditorPassesItsTrainingHost</c>.
/// </summary>
[Collection(TrainingEditorCollection.Name)]
public sealed class TheTrainingRoutesTests : IClassFixture<TrainingEditorFixture>
{
    private readonly TrainingEditorFixture _f;
    public TheTrainingRoutesTests(TrainingEditorFixture f) => _f = f;

    private static JsonNode Data(string body) { var n = JsonNode.Parse(body)!; return n["data"] ?? n; }

    private static readonly string[] Routes =
    {
        "/training/clock", "/training/store/trainees", "/training/store/trainee", "/training/store/plans", "/training/store/progress",
    };

    [Fact(Timeout = 180_000)]
    public void TrainingRoutes_ListedInHelp()
    {
        foreach (var (m, p) in new[] { ("GET", "/training/clock"), ("POST", "/training/clock"), ("GET", "/training/store/trainees"), ("GET", "/training/store/trainee"),
                                       ("GET", "/training/store/plans"), ("GET", "/training/store/progress") })
            Assert.True(DebugApiRouteDocs.ByRoute.ContainsKey((m, p)), $"{m} {p} has no RouteDoc");
        Assert.Contains(DebugApiHost.EnumerateRouteTemplates(), r => r.Method == "POST" && r.Template == "/training/clock");

        var (status, help) = _f.Call("GET", "/help");
        Assert.Equal(System.Net.HttpStatusCode.OK, status);
        foreach (string route in Routes) Assert.Contains(route, help);
        Assert.Contains("addHours", help);
    }

    [Fact(Timeout = 180_000)]
    public void TrainingClock_MovesOnlyTheServiceClock()
    {
        var host = _f.Editor.TrainingHost!;
        double SimTime() => _f.Editor.TimeControllerForTest!.GetCurrentState().TotalTime;
        double sim0 = SimTime();
        Assert.Equal(sim0, SimTime());   // the editor's sim is idle: a stable baseline to compare against

        var before = _f.Json("GET", "/training/clock");
        Assert.Equal(System.Net.HttpStatusCode.OK, before.Status);
        Assert.InRange(before.Body["offsetSeconds"]!.GetValue<double>(), -1, 1);

        var moved = _f.Json("POST", "/training/clock", "{\"addHours\": 25}");
        Assert.Equal(System.Net.HttpStatusCode.OK, moved.Status);
        Assert.InRange(moved.Body["offsetSeconds"]!.GetValue<double>(), 25 * 3600 - 1, 25 * 3600 + 1);
        Assert.InRange((host.Clock.UtcNow - DateTime.UtcNow).TotalHours, 24.99, 25.01);               // the SERVICE's clock moved…
        Assert.Equal(sim0, SimTime());                                                                 // …and the world's sim time did not

        // an absolute time; both keys, none and nonsense are refused
        var absolute = _f.Json("POST", "/training/clock", "{\"utc\": \"2030-01-01T00:00:00Z\"}");
        Assert.Equal(System.Net.HttpStatusCode.OK, absolute.Status);
        Assert.InRange((host.Clock.UtcNow - new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds, 0, 30);
        Assert.StartsWith("2030-01-01T00:00:", absolute.Body["utc"]!.GetValue<string>());
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("POST", "/training/clock", "{\"utc\": \"2030-01-01T00:00:00Z\", \"addHours\": 1}").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("POST", "/training/clock", "{}").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("POST", "/training/clock", "{\"utc\": \"soon\"}").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("POST", "/training/clock", "{\"addHours\": \"many\"}").Status);
        Assert.Equal(sim0, SimTime());

        host.Clock.Add(-host.Clock.Offset);   // leave the shared editor's service clock on the system's
    }

    [Fact(Timeout = 180_000)]
    public void TrainingStoreView_NeverShowsACredential()
    {
        string nas = ContentLayout.NasRoot;
        string credFile = Path.Combine(nas, "training", "private", "credentials", "trainee", "dev-trainee-1.json");
        Assert.True(File.Exists(credFile), "the host start seeds the dev credentials, so there is something to hide: " + credFile);
        string hash = JsonNode.Parse(File.ReadAllText(credFile))!["hash"]!.GetValue<string>();
        string salt = JsonNode.Parse(File.ReadAllText(credFile))!["salt"]!.GetValue<string>();

        var answers = new[]
        {
            _f.Call("GET", "/training/store/trainees"), _f.Call("GET", "/training/store/trainee?key=dev-trainee-1"), _f.Call("GET", "/training/store/plans"),
            _f.Call("GET", "/training/store/progress?key=dev-trainee-1"), _f.Call("GET", "/training/store/trainee?key=dev-trainee-3"),
        };
        Assert.All(answers, a => Assert.Equal(System.Net.HttpStatusCode.OK, a.Status));
        foreach (var (_, body) in answers)
        {
            Assert.DoesNotMatch(new Regex("\"(salt|hash|passwordHash|secretHash|pin|iterations|algorithm|failedAttempts|lockedUntil)\"\\s*:", RegexOptions.IgnoreCase), body);
            Assert.DoesNotContain(hash, body);
            Assert.DoesNotContain(salt, body);
        }

        // and the view shows what it should: the seeded roster, the plan, a computed progress
        var trainees = Data(answers[0].Body)["trainees"]!.AsArray().Select(t => t!["key"]!.GetValue<string>()).ToArray();
        Assert.Contains("dev-trainee-1", trainees); Assert.Contains("dev-trainee-3", trainees);
        Assert.Contains(Data(answers[2].Body)["plans"]!.AsArray(), p => p!["id"]!.GetValue<string>() == "nav-basic");
        Assert.NotNull(Data(answers[3].Body)["progress"]!["areas"]);
        Assert.Equal("dev-trainee-1", Data(answers[1].Body)["trainee"]!["key"]!.GetValue<string>());

        Assert.Equal(System.Net.HttpStatusCode.NotFound, _f.Call("GET", "/training/store/trainee?key=nobody-here").Status);
        Assert.Equal(System.Net.HttpStatusCode.NotFound, _f.Call("GET", "/training/store/progress?key=nobody-here").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("GET", "/training/store/trainee").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("GET", "/training/store/trainee?key=..%2Fx").Status);   // a path escape is refused, not read
    }

    /// <summary>
    /// ⭐ CE-4722 (§24 ED-2) — the forwarding rail: the debug service the EDITOR composes holds the editor's own training host (a production caller that HAS a
    /// dependency must pass it). Asserted on the CONSTRUCTED service of a real headless editor, and through its route.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void EditorPassesItsTrainingHost()
    {
        var editorHost = _f.Editor.TrainingHost;
        Assert.NotNull(editorHost);
        var service = _f.Editor.DebugApiServiceForTest;
        Assert.NotNull(service);
        Assert.Same(editorHost, service!.TrainingHostInUse);
        Assert.Equal(System.Net.HttpStatusCode.OK, _f.Call("GET", "/training/clock").Status);   // not "training is not hosted here"
    }

    /// <summary>⭐ CE-4730 — the editor's training service knows the INSTALLER'S stations and replicas: its host's catalogue is the files' (seeded from
    /// <c>training/stations.json</c> + <c>equipment/replicas.json</c>), never the empty in-memory one. 🔴 Mutation: the editor not passing <c>stations:</c> ⇒ red.</summary>
    [Fact(Timeout = 180_000)]
    public void EditorTrainingServiceKnowsTheInstallersStations()
    {
        var host = _f.Editor.TrainingHost!;
        Assert.IsType<Hrot.Training.FileStationCatalog>(host.Equipment);
        Assert.NotNull(host.Stations.Station("desk-01"));
        Assert.Equal("cabin", host.Stations.Station("cabin-1")!.Kind);
        Assert.Equal(641L, host.Stations.Replica("B-V01")!.DeviceType);
    }

    /// <summary>⭐ CE-4732 — the forwarding rail (a production caller that HAS a dependency must pass it): the editor's COMPOSED deploy server holds the editor's
    /// training gate, and that gate's service is the editor's own training host — so a trainee request is checked against the service the station checked in with.
    /// 🔴 Mutation: the bootstrapper not passing <c>training:</c> to the pack ⇒ the processor's gate is null ⇒ red.</summary>
    [Fact(Timeout = 180_000)]
    public void EditorDeployServerAsksItsTrainingService()
    {
        var pack = _f.Editor.CapabilitiesForTest.OfType<Hrot.Gameplay.GameplayServerPack>().Single();
        Assert.NotNull(pack.Processor);
        Assert.Same(_f.Editor.TrainingGate, pack.Processor!.Training);
        Assert.Same(_f.Editor.TrainingCompositionForTest!.Gate, pack.Processor.Training);   // ⭐ CE-4815 C-1 — the gate is the ONE TrainingComposition's (asserted on the constructed pack)
        Assert.Same(_f.Editor.TrainingSlotForTest, _f.Editor.TrainingCompositionForTest.Slot);   // … and the editor's slot is the composition's
        Assert.Same(_f.Editor.TrainingHost!.Service, pack.Processor.Training!.Service);
    }

    private void PumpUntil(Func<bool> done, string what)
    {
        long until = Environment.TickCount64 + 60_000;
        while (!done()) { Assert.True(Environment.TickCount64 < until, "timed out: " + what); _f.Editor.Update(0.016f); System.Threading.Thread.Sleep(2); }
    }

    /// <summary>
    /// ⭐ CE-4726c (§34 FC-1) — each <c>/training/*</c> flow route runs the station's own <see cref="Hrot.Training.Station.TrainingFlow"/> (D-1): the flow object the SEATS hold moves, the
    /// route's answer is the flow's snapshot, and a refusal is a 409 with the flow's words. 🔴 Red-proof: a route that answers without calling the flow ⇒ the flow stays Idle ⇒ red.
    /// </summary>
    [Fact(Timeout = 180_000)]
    public void TrainingRoutes_DriveTheFlow()
    {
        // an unbound station has no flow: 409 naming the bind route
        var unbound = _f.Call("GET", "/training/state?station=3");
        Assert.Equal(System.Net.HttpStatusCode.Conflict, unbound.Status);
        Assert.Contains("/training/station", unbound.Body);

        Assert.Equal(System.Net.HttpStatusCode.OK, _f.Call("POST", "/training/station", "{\"n\":1,\"id\":\"desk-01\"}").Status);
        var flow = _f.Editor.TrainingSeats.FlowOf(1);
        Assert.Equal("Idle", _f.Json("GET", "/training/state?station=1").Body["state"]!.GetValue<string>());

        // a step before a login is refused by the flow, as a button would be
        Assert.Equal(System.Net.HttpStatusCode.Conflict, _f.Call("POST", "/training/start", "{\"station\":1}").Status);
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, _f.Call("POST", "/training/login", "{\"station\":1}").Status);

        var login = _f.Json("POST", "/training/login", "{\"station\":1,\"militaryId\":\"DEV-001\",\"pin\":\"000000\"}");
        Assert.Equal(System.Net.HttpStatusCode.OK, login.Status);
        PumpUntil(() => flow.State == Hrot.Training.Station.TrainingFlowState.Choosing, "logged in through the route");   // the flow moved, not just the answer
        Assert.Equal("Choosing", _f.Json("GET", "/training/state?station=1").Body["state"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(_f.Json("GET", "/training/state").Body["trainee"]?.GetValue<string>()));   // station defaults to 1

        var chosen = _f.Json("POST", "/training/choose", "{\"station\":1,\"step\":\"N-1\"}");
        Assert.Equal(System.Net.HttpStatusCode.OK, chosen.Status);
        PumpUntil(() => flow.State == Hrot.Training.Station.TrainingFlowState.Briefing, "the briefing through the route");
        Assert.Equal("N-1", _f.Json("GET", "/training/state?station=1").Body["step"]!.GetValue<string>());
        Assert.Equal(System.Net.HttpStatusCode.Conflict, _f.Call("POST", "/training/choose", "{\"station\":1,\"step\":\"N-2\"}").Status);   // not in Choosing any more

        Assert.Equal(System.Net.HttpStatusCode.OK, _f.Call("POST", "/training/back", "{\"station\":1}").Status);
        Assert.Equal(Hrot.Training.Station.TrainingFlowState.Choosing, flow.State);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, _f.Call("POST", "/training/choose", "{\"station\":1,\"step\":\"no-such-step\"}").Status);

        Assert.Equal(System.Net.HttpStatusCode.OK, _f.Call("POST", "/training/logout", "{\"station\":1}").Status);
        PumpUntil(() => flow.State == Hrot.Training.Station.TrainingFlowState.Idle, "logged out through the route");
    }
}
