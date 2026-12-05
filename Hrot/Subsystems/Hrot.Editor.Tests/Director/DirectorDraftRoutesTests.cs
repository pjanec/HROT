using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.ReplayBrowser.Timeline;
using Hrot.Editor.DebugApi;
using Hrot.UI.Common.Map3D.Director;
using Xunit;

namespace Hrot.Editor.Tests.Director;

/// <summary>
/// ⭐ <c>CE-4059</c> P3 (docs/DESIGN_Director_Timeline_Editor.md §11q D4) — the editor's <c>/director/moments</c> and <c>/director/draft</c>, over a REAL
/// <see cref="DebugApiHost"/> on a loopback port (the <c>DebugApiFoundationTests</c> pattern: the host binds, the main-thread queue is drained by the test). The
/// routes call the pack's <see cref="DirectorDrafts"/> — here one over a hand-built index (Alpha shoots Bravo at 10 s, a hit 0.8 s later) and a session of its own.
/// </summary>
public sealed class DirectorDraftRoutesTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "ce4059-" + Guid.NewGuid().ToString("N"));
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(10) };

    public void Dispose()
    {
        _client.Dispose();
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    private sealed class Host : IDirectorHost
    {
        public Host(TakeStore takes) => Takes = takes;
        public EntityRepository? World => null;
        public void LoadScenario(string scenario) { }
        public bool IsOperatingEdit => true;
        public int? EntityCount => null;
        public bool InPreview => false;
        public void EnterPreview(bool startPaused) { }
        public void ExitPreview() { }
        public bool Paused => true;
        public void Pause() { }
        public void StepBy(float seconds) { }
        public double SimTime => 0d;
        public double WallNow => 0d;
        public void Hold(double seconds) { }
        public string? BehaviourName(int hash) => null;
        public TakeStore Takes { get; }
    }

    private sealed class NoCinema : ICinema
    {
        public void Enter() { }
        public void Exit() { }
        public bool Active => false;
        public void Card(string? text) { }
        public void Caption(string? text) { }
    }

    private sealed class NoLayers : ILayerOverride
    {
        public void Apply(IReadOnlyList<string> on, IReadOnlyList<string> off) { }
        public void Clear() { }
    }

    private static TimelineIndex ShotIndex()
    {
        const int frames = 251;
        var lanes = new Dictionary<string, SharedList<TimelineEvent>>
        {
            ["combat.shot"] = new(new[] { new TimelineEvent(100, "combat.shot", 1, 2, 0f, 0f, 1f) }),
            ["combat.hit"] = new(new[] { new TimelineEvent(108, "combat.hit", 2, 0, 0f, 0f, 0f) }),
        };
        var positions = new PositionTrack(new Dictionary<int, PositionSample[]>
        {
            [1] = Enumerable.Range(0, frames / 5 + 1).Select(i => new PositionSample(i * 5, i, 0f, 0f, 0f)).ToArray(),
            [2] = Enumerable.Range(0, frames / 5 + 1).Select(i => new PositionSample(i * 5, 60f, i, 0f, MathF.PI / 2)).ToArray(),
        });
        return new TimelineIndex(lanes, new SharedList<long>(Enumerable.Range(0, frames).Select(f => (long)f * 1_000_000).ToArray()), frames, frames, null,
                                 new SharedList<double>(Enumerable.Range(0, frames).Select(f => f * 0.1).ToArray()), positions);
    }

    /// <summary>Sends the request and drains the main-thread queue until it is answered (the editor's frame does this).</summary>
    /// <summary>
    /// ⭐ <c>CE-4059</c> P3 (§11q D4, success condition 5): <c>GET /director/moments</c> lists the shown index's moments (the shot, the hit merged into it: one, named
    /// Alpha → Bravo); <c>POST /director/draft {lane, eventIndex}</c> OPENS the drafter's take in the session (a new unsaved take <c>draft</c> of the shown scenario,
    /// the replay's reverse angle a key of the replay) and answers its JSON; a second draft while it is unsaved is 409; <c>recording=</c> is refused (the Replay
    /// Browser's); no event named is 400. 🔴 Mutation: <c>DirectorDraft</c> answering without opening (the <c>drafts.Draft</c> call replaced by
    /// <c>Drafter.Draft</c>) ⇒ the session has no open take ⇒ red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE4059_P3_TheEditorsDraftRoutes_ListTheMoments_AndOpenTheDraft()
    {
        var store = new TakeStore(() => _root, () => null);
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers());
        var session = new DirectorTakeSession(() => store, () => runner, () => null);
        var index = ShotIndex();
        var drafts = new DirectorDrafts(() => index, id => id switch { 1 => "Alpha", 2 => "Bravo", _ => null }, _ => SubjectKind.Vehicle, () => "s-a", session);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, drafts);
        // the "not ready" gate opens with a service attached (a world-less one: the director routes do not use it)
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";

        var (status, body) = await DebugApiTestHost.Send(queue, _client.GetAsync(url + "/director/moments"));
        Assert.Equal(HttpStatusCode.OK, status);
        var data = body["data"]!;
        Assert.Equal("s-a", data["scenario"]!.GetValue<string>());
        var moment = Assert.Single(data["moments"]!.AsArray())!;
        Assert.Equal(("combat.shot", 0, "Alpha", "Bravo"), (moment["lane"]!.GetValue<string>(), moment["eventIndex"]!.GetValue<int>(),
                                                            moment["actorName"]!.GetValue<string>(), moment["subjectName"]!.GetValue<string>()));

        StringContent Json(string s) => new(s, Encoding.UTF8, "application/json");
        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/draft", Json("""{"lane":"combat.shot","eventIndex":0}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        data = body["data"]!;
        Assert.Equal(("s-a", "draft", true, false), (data["scenario"]!.GetValue<string>(), data["take"]!.GetValue<string>(),
                                                     data["opened"]!.GetValue<bool>(), data["saved"]!.GetValue<bool>()));
        var open = session.Editor!;
        Assert.NotNull(open);
        Assert.Equal(("s-a", "draft"), (open.Take.Scenario, open.Take.Name));
        Assert.True(open.Dirty);
        Assert.Equal(TakeJson.WriteTake(open.Take).ToJsonString(), data["json"]!.ToJsonString());
        Assert.Contains(open.Take.Keys, k => k.Segment == Drafter.ReplaySegmentId);
        Assert.False(File.Exists(store.TakePath("s-a", "draft")));

        (status, _) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/draft", Json("""{"lane":"combat.hit","eventIndex":0}""")));
        Assert.Equal(HttpStatusCode.Conflict, status);                                                  // the open draft is unsaved
        Assert.Same(open, session.Editor);
        (status, _) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/draft", Json("""{"recording":"x.fdp","lane":"combat.shot","eventIndex":0}""")));
        Assert.Equal(HttpStatusCode.BadRequest, status);
        (status, _) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/draft", Json("""{"lane":"combat.shot"}""")));
        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    /// <summary>
    /// ⭐ <c>CE-4059</c> P3 (docs/DESIGN_Director_Timeline_Editor.md §11r R1, R2; success condition 2) — on the EDITOR (a host that opens no recordings and
    /// cannot seek) <c>recording=</c> is refused with the ONE message on every director route that takes it (play, draft, moments, stills), and
    /// <c>POST /director/stills</c> without it is refused because the source cannot seek — while <c>plan: true</c> still answers the plan.
    /// 🔴 Mutation: <c>DebugApiService.OpensRecordingFiles</c> answering true ⇒ the editor hands the path to <c>EnterReplay</c>, which answers ITS refusal
    /// ("Only the Replay Browser opens recording files by path…") ⇒ the message is not <see cref="DebugApiHost.RecordingRefused"/> — red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE4059_P3_OnTheEditor_RecordingIsRefused_OnEveryDirectorRoute_AndStillsNeedASourceThatSeeks()
    {
        var store = new TakeStore(() => _root, () => null);
        store.Save(new Take { Scenario = "s-a", Name = "main", Keys = new[] { new CameraKey { At = new AtExpr(1d), Camera = new CameraSpec { Distance = 20f } } },
                              EndAt = new AtExpr(4d) });
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers());
        var session = new DirectorTakeSession(() => store, () => runner, () => null);
        var drafts = new DirectorDrafts(() => ShotIndex(), _ => null, _ => SubjectKind.Vehicle, () => "s-a", session);
        var stills = new DirectorStills(runner, sink: null, canSeek: () => false);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, drafts, stills);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";
        StringContent Json(string s) => new(s, Encoding.UTF8, "application/json");

        foreach (var call in new Func<Task<HttpResponseMessage>>[]
                 {
                     () => _client.PostAsync(url + "/director/play", Json("""{"recording":"/x/node_1.fdp","take":"main"}""")),
                     () => _client.PostAsync(url + "/director/draft", Json("""{"recording":"/x/node_1.fdp","lane":"combat.shot","eventIndex":0}""")),
                     () => _client.GetAsync(url + "/director/moments?recording=/x/node_1.fdp"),
                     () => _client.PostAsync(url + "/director/stills", Json("""{"recording":"/x/node_1.fdp","take":"main","times":[1]}""")),
                 })
        {
            var (status, body) = await DebugApiTestHost.Send(queue, call());
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.Equal(DebugApiHost.RecordingRefused, body["error"]!.GetValue<string>());
        }
        Assert.Null(session.Editor);                                                         // nothing was drafted
        Assert.Equal(DirectorPhase.Idle, runner.Phase);                                     // nothing played

        var (s2, b2) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/stills", Json("""{"scenario":"s-a","take":"main","times":[1,2]}""")));
        Assert.Equal(HttpStatusCode.BadRequest, s2);
        Assert.Equal(DirectorStills.CannotSeek, b2["error"]!.GetValue<string>());
        (s2, b2) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/stills", Json("""{"scenario":"s-a","take":"main","everyKey":true,"plan":true}""")));
        Assert.True(s2 == HttpStatusCode.OK, b2.ToJsonString());
        Assert.Equal(1d, Assert.Single(b2["data"]!["planned"]!.AsArray())!["sourceTime"]!.GetValue<double>());
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1304</c> P4 (docs/DESIGN_Director_Timeline_Editor.md §11s D5, D6; success condition 4) — <c>POST /director/promote {take, scenario?, overwrite?}</c> COPIES a
    /// recording's take (the store beside the recording) into the scenario's own takes: a bake made for the scenario file as it is now is KEPT (the file byte for
    /// byte); one made for another version is DROPPED (the rest equal); a second promote of the same name is 409 and <c>overwrite:true</c> replaces it; a take
    /// that does not exist is 404; a host whose takes ARE the scenario's (the editor: no scenarios store) answers 400.
    /// 🔴 Mutation: <c>TakePromotion.Copy</c> ignoring an existing scenario take (the <c>exists &amp;&amp; !overwrite</c> refusal removed) ⇒ the second promote answers 200 ⇒ red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE1304_P4_Promote_CopiesTheRecordingsTake_RefusesAnOverwrite_UnlessAsked()
    {
        string recordingDir = Path.Combine(_root, "exercise"), scenarios = Path.Combine(_root, "scenarios");
        Directory.CreateDirectory(Path.Combine(scenarios, "s-a"));
        File.WriteAllText(Path.Combine(scenarios, "s-a", "scenario.json"), """{"name":"s-a"}""");
        var scenarioStore = new TakeStore(() => scenarios, () => null);
        string hash = scenarioStore.ScenarioHash("s-a");
        var recording = new TakeStore(() => recordingDir, () => null, _ => hash);
        Take Adjusted(string name, string bakeHash, double cut) => new()
        {
            Scenario = "s-a", Name = name,
            Anchors = new Dictionary<string, AnchorSpec> { ["shot:Alpha#1"] = new() { On = "shot", By = "Alpha", N = 1 } },
            Keys = new[] { new CameraKey { At = new AtExpr(cut, "shot:Alpha#1"), Camera = new CameraSpec { LookAt = new System.Numerics.Vector3(1, 2, 0), Distance = 20f } } },
            EndAt = new AtExpr(6d),
            Baked = new BakedAnchors { Times = new Dictionary<string, double> { ["shot:Alpha#1"] = 2.0 }, TickHz = 60, ScenarioHash = bakeHash },
        };
        recording.Save(Adjusted("main", hash, 0.5));
        recording.Save(Adjusted("old", "made-for-another-version", 0.5));
        var runner = new DirectorRunner(new Host(recording), new NoCinema(), new NoLayers());
        var promotion = new TakePromotion(() => recording, () => scenarioStore, () => "s-a");

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, recording, () => null, promotion: promotion);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";
        StringContent Json(string s) => new(s, Encoding.UTF8, "application/json");

        var (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"main"}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.Equal(("kept", false), (body["data"]!["bake"]!.GetValue<string>(), body["data"]!["overwrote"]!.GetValue<bool>()));
        Assert.Equal(File.ReadAllBytes(recording.TakePath("s-a", "main")), File.ReadAllBytes(scenarioStore.TakePath("s-a", "main")));   // a copy

        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"old","scenario":"s-a"}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.Equal("dropped", body["data"]!["bake"]!.GetValue<string>());
        var source = recording.Load("s-a", "old").Value!;
        var copied = scenarioStore.Load("s-a", "old").Value!;
        Assert.Null(copied.Baked);
        Assert.Equal(TakeJson.WriteTake(source with { Baked = null }).ToJsonString(), TakeJson.WriteTake(copied).ToJsonString());   // equal but the bake

        recording.Save(Adjusted("main", hash, 0.9));   // adjusted again on the recording
        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"main"}""")));
        Assert.True(status == HttpStatusCode.Conflict, body.ToJsonString());
        Assert.Equal(0.5, scenarioStore.Load("s-a", "main").Value!.Keys[0].At.Offset, 6);                // untouched
        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"main","overwrite":true}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.True(body["data"]!["overwrote"]!.GetValue<bool>());
        Assert.Equal(0.9, scenarioStore.Load("s-a", "main").Value!.Keys[0].At.Offset, 6);                // replaced

        (status, _) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"nope"}""")));
        Assert.Equal(HttpStatusCode.NotFound, status);
        (status, _) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{}""")));
        Assert.Equal(HttpStatusCode.BadRequest, status);

        // the editor's kind of host: its takes ARE the scenario's — nothing to promote to
        host.AttachDirector(runner, scenarioStore, () => null, promotion: new TakePromotion(() => scenarioStore, null));
        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/promote", Json("""{"take":"main","scenario":"s-a"}""")));
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Contains("nothing to promote to", body["error"]!.GetValue<string>());
    }

    /// <summary>A sink that writes nothing (the routes' rail never plays a frame).</summary>
    private sealed class NullSink : IFrameSink
    {
        public Task Frame(string path, int width, int height, int supersample, SubtitleFrame? subtitle) => Task.CompletedTask;
        public Task Card(string path, int width, int height, string text) => Task.CompletedTask;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1306</c> R4 (docs/DESIGN_Director_Timeline_Editor.md §11u D3–D7; success condition 3) — the render queue over HTTP on the EDITOR's kind of host:
    /// <c>POST /director/renders {scenario, take, capture}</c> queues r1 (its size and rate as asked); <c>{renders:[…]}</c> queues several in one call, a stills job
    /// refused in <c>refused[]</c> (the editor cannot seek) and the movie beside it queued; <c>recording=</c> is refused with the ONE message; <c>GET</c> lists
    /// them in order; <c>DELETE /director/renders/r2</c> cancels the queued r2 (a second DELETE is 409, an unknown id 404); once r1 holds the director
    /// <c>POST /director/play</c> answers 409. 🔴 Mutation: the DELETE route answering the queue without calling <c>Cancel</c> ⇒ r2 still queued ⇒ red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE1306_TheRenderRoutes_Queue_List_AndCancel()
    {
        var store = new TakeStore(() => _root, () => null);
        store.Save(new Take { Scenario = "s-a", Name = "main", Keys = new[] { new CameraKey { At = new AtExpr(1d), Camera = new CameraSpec { LookAt = new System.Numerics.Vector3(1, 2, 0), Distance = 20f } } },
                              EndAt = new AtExpr(4d) });
        var sink = new NullSink();
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers(), sink);
        var stills = new DirectorStills(runner, sink, canSeek: () => false);
        var renders = new DirectorRenders(runner, stills, sink, () => false, () => store, () => "s-a");

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, stills: stills, renders: renders);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";
        StringContent Json(string s) => new(s, Encoding.UTF8, "application/json");

        var (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/renders", Json("""{"scenario":"s-a","take":"main","capture":{"size":"640x360","fps":15}}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.Equal("r1", Assert.Single(body["data"]!["queuedIds"]!.AsArray())!.GetValue<string>());
        var r1 = renders.Find("r1")!;
        Assert.Equal((RenderState.Queued, 640, 360, 15), (r1.State, r1.Request.Width, r1.Request.Height, r1.Request.Fps));

        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/renders",
            Json("""{"renders":[{"kind":"stills","take":"main","times":[1]},{"take":"main","capture":{"encode":false}}]}""")));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.Equal("r2", Assert.Single(body["data"]!["queuedIds"]!.AsArray())!.GetValue<string>());
        var refusal = Assert.Single(body["data"]!["refused"]!.AsArray())!;
        Assert.Equal((0, DirectorStills.CannotSeek), (refusal["index"]!.GetValue<int>(), refusal["error"]!.GetValue<string>()));

        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/renders", Json("""{"recording":"/x/node_1.fdp","take":"main"}""")));
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal(DebugApiHost.RecordingRefused, body["error"]!.GetValue<string>());

        (status, body) = await DebugApiTestHost.Send(queue, _client.GetAsync(url + "/director/renders"));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(new[] { "r1", "r2" }, body["data"]!["jobs"]!.AsArray().Select(j => j!["id"]!.GetValue<string>()));
        Assert.Equal(2, body["data"]!["queued"]!.GetValue<int>());

        (status, body) = await DebugApiTestHost.Send(queue, _client.DeleteAsync(url + "/director/renders/r2"));
        Assert.True(status == HttpStatusCode.OK, body.ToJsonString());
        Assert.Equal(RenderState.Cancelled, renders.Find("r2")!.State);
        Assert.Equal("cancelled", body["data"]!["jobs"]!.AsArray().Single(j => j!["id"]!.GetValue<string>() == "r2")!["state"]!.GetValue<string>());
        (status, _) = await DebugApiTestHost.Send(queue, _client.DeleteAsync(url + "/director/renders/r2"));
        Assert.Equal(HttpStatusCode.Conflict, status);
        (status, _) = await DebugApiTestHost.Send(queue, _client.DeleteAsync(url + "/director/renders/r9"));
        Assert.Equal(HttpStatusCode.NotFound, status);

        renders.Tick();                                                                     // the queue starts r1: it holds the director
        Assert.True(ReferenceEquals(r1, renders.Running), r1.ToJson().ToJsonString());
        Assert.True(runner.Busy);
        (status, body) = await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/director/play", Json("""{"scenario":"s-a","take":"main"}""")));
        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal(DebugApiHost.RendersHold, body["error"]!.GetValue<string>());
        (status, _) = await DebugApiTestHost.Send(queue, _client.DeleteAsync(url + "/director/renders/r1"));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.False(runner.Busy);
    }

    /// <summary>
    /// ⭐ <c>CE-4121</c> — <c>GET /director/moments</c> says <c>complete</c> by the host's timeline SOURCE (<c>DirectorDrafts.IndexComplete</c>, the same figure <c>/timeline/lanes</c> reports), not by the index's own flag
    /// (<c>ScannedFrames &gt;= TotalFrames</c>, true as 0 ≥ 0 before a frame is read): while the recording's index is unread the route answers <c>complete: false</c>, then <c>true</c>.
    /// 🔴 Mutation: the route reading <c>drafts.Index.IsComplete</c> again ⇒ an index that claims itself complete shows <c>true</c> while the source says no ⇒ red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE4121_TheMomentsRoute_SaysCompleteBy_TheSource_NotTheIndexsOwnZeroOfZero()
    {
        var store = new TakeStore(() => _root, () => null);
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers());
        var session = new DirectorTakeSession(() => store, () => runner, () => null);
        var index = ShotIndex();
        Assert.True(index.IsComplete);   // the index itself claims it (scanned ≥ total) — as an UNREAD one does with 0 ≥ 0
        bool sourceDone = false;
        var drafts = new DirectorDrafts(() => index, id => id switch { 1 => "Alpha", 2 => "Bravo", _ => null }, _ => SubjectKind.Vehicle, () => "s-a", session, indexComplete: () => sourceDone);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, drafts);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";

        var (_, body) = await DebugApiTestHost.Send(queue, _client.GetAsync(url + "/director/moments"));
        Assert.False(body["data"]!["complete"]!.GetValue<bool>(), "the source has not finished reading the recording");
        sourceDone = true;
        (_, body) = await DebugApiTestHost.Send(queue, _client.GetAsync(url + "/director/moments"));
        Assert.True(body["data"]!["complete"]!.GetValue<bool>());
        Assert.True(new DirectorDrafts(() => index, _ => null, _ => SubjectKind.Vehicle, () => "s", session).IndexComplete);   // no source given: the index's own flag
    }

    /// <summary>
    /// ⭐ <c>CE-4119</c> part 1 — a shown world that holds NO names for the indexed units (a stale or wrong one) used to give <c>complete: true, count: 0</c> and nothing else. Now <c>/director/moments</c> also answers
    /// <c>skipped</c> (the events the drafter could not turn into a moment) and <c>skippedWhy</c> (the cause, with what the shown world holds), so the agent sees why from the answer alone.
    /// 🔴 Mutations: <c>Skips()</c> returning (0, null) ⇒ no skipped ⇒ red; the census left out ⇒ the world's figures are missing ⇒ red.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE4119_TheMomentsRoute_SaysWhyItFoundNoMoments_WhenTheShownWorldHasNoNames()
    {
        var store = new TakeStore(() => _root, () => null);
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers());
        var session = new DirectorTakeSession(() => store, () => runner, () => null);
        var index = ShotIndex();   // a shot (1 → 2) and a hit (2): two events in the drafter's lanes
        var drafts = new DirectorDrafts(() => index, _ => null /* the shown world names nobody */, _ => SubjectKind.Vehicle, () => "s-a", session, census: () => (24, 0));

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, drafts);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";

        var (_, body) = await DebugApiTestHost.Send(queue, _client.GetAsync(url + "/director/moments"));
        var data = body["data"]!;
        Assert.Equal(0, data["count"]!.GetValue<int>());
        Assert.Equal(2, data["skipped"]!.GetValue<int>());
        var why = data["skippedWhy"]!.GetValue<string>();
        Assert.Contains("no name in the shown world", why);
        Assert.Contains("24 entities, 0 of them named", why);
        Assert.Contains("combat.shot #0", why);

        // the named world: nothing skipped, no reason
        var named = new DirectorDrafts(() => index, id => id switch { 1 => "Alpha", 2 => "Bravo", _ => null }, _ => SubjectKind.Vehicle, () => "s-a", session);
        Assert.Equal((0, (string?)null), named.Skips());
    }

    /// <summary>A linked client, faked: every job and frame it is handed.</summary>
    private sealed class CaptureClient : Hrot.Common.Infrastructure.ILinkedClient
    {
        public readonly List<Hrot.Common.Infrastructure.FilmJob> Begins = new();
        public readonly List<Hrot.Common.Infrastructure.FilmFrame> Frames = new();
        public readonly List<Hrot.Common.Infrastructure.FilmJobOutcome> Ends = new();
        public bool Films = true;
        public string Name => "fake client";
        public void BeginWorld(Guid loadId) { }
        public bool IsWorldReady(Guid loadId, out string? failure, out string? step) { failure = null; step = null; return true; }
        public bool CanFilm => Films;
        public Task BeginFilm(Hrot.Common.Infrastructure.FilmJob job) { lock (Begins) Begins.Add(job); return Task.CompletedTask; }
        public Task Frame(Hrot.Common.Infrastructure.FilmFrame frame) { lock (Frames) Frames.Add(frame); return Task.CompletedTask; }
        public Task<Hrot.Common.Infrastructure.FilmTrack?> EndFilm(Hrot.Common.Infrastructure.FilmJob job, Hrot.Common.Infrastructure.FilmJobOutcome outcome)
        { lock (Ends) Ends.Add(outcome); return Task.FromResult<Hrot.Common.Infrastructure.FilmTrack?>(null); }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-11090</c> (ST-1, ST-2, ST-3; DESIGN_Linked_Client_Director.md §5) — <c>POST /film/capture</c> with <c>frames</c>, over a REAL <see cref="DebugApiHost"/> and the pack's ONE sink, the map faked as a thread
    /// that serves the film studio's mailbox: <c>map</c> = today's direct capture (the map writes it, the client hears nothing; the answer adds <c>framesTo</c>); <c>auto</c> with no client = the map
    /// as today and says so; <c>client</c> with no client that films = REFUSED with the reason (400), the map untouched; <c>client</c> / <c>auto</c> with one = ONE <c>Still</c> job of one scene
    /// frame owning no step, the pose the map placed, the answer <c>{path, width, height, simTime, framesTo}</c> naming the client, the job ended Ok; a bad value is 400.
    /// 🔴 Mutations: the route ignoring <c>frames</c> ⇒ the client rows; <c>Choose</c> mapping Client to the map ⇒ the refusal row; the frame's context carrying a step ⇒ the Step row.
    /// </summary>
    [Fact(Timeout = 60_000)]
    public async Task CE11090_FilmCapture_FramesMap_Auto_Client_ThroughThePacksSink()
    {
        Hrot.UI.Common.Map3D.FilmStudio.Reset();
        var store = new TakeStore(() => _root, () => null);
        var clients = new Hrot.Common.Infrastructure.LinkedClients();
        var client = new CaptureClient();
        var sink = new RoutingFrameSink(new NullSink(), () => clients);
        var runner = new DirectorRunner(new Host(store), new NoCinema(), new NoLayers(), sink);
        var stills = new DirectorStills(runner, sink, canSeek: () => false);
        var renders = new DirectorRenders(runner, stills, sink, () => false, () => store, () => null);
        var capture = new DirectorCapture(sink, () => runner.Busy || stills.Busy || renders.Busy, () => 7.25);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDirector(runner, store, () => null, stills: stills, renders: renders, capture: capture);
        host.AttachService(new DebugApiService(new Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher(
            Array.Empty<Hrot.Presentation.DebugApi.ISubsystemDebugProvider>(), () => "Scenario", null)));
        host.Start();
        string url = $"http://localhost:{port}";
        StringContent Json(string s) => new(s, Encoding.UTF8, "application/json");

        // the map: serves every capture the film studio is asked for (a pose-only one hands back its camera, nothing is written)
        var served = new List<(string Path, bool PoseOnly)>();
        using var stop = new CancellationTokenSource();
        var pump = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                while (Hrot.UI.Common.Map3D.FilmStudio.TryTake(out var req, out var done))
                {
                    lock (served) served.Add((req.Path, req.PoseOnly));
                    done.TrySetResult(new Hrot.UI.Common.Map3D.FilmFrame(req.Path, req.Width, req.Height, 12.5d)
                        { Camera = new Hrot.Common.Infrastructure.FilmCamera(new System.Numerics.Vector3(1, 2, 3), System.Numerics.Vector3.UnitX, System.Numerics.Vector3.UnitZ, 55f) });
                }
                await Task.Delay(2);
            }
        });
        try
        {
            async Task<(HttpStatusCode Status, JsonNode Body)> Capture(string body) => await DebugApiTestHost.Send(queue, _client.PostAsync(url + "/film/capture", Json(body)));
            string P(string name) => Path.Combine(_root, name + ".png").Replace('\\', '/');

            // map: today's path — the map writes it; the answer is today's four fields plus where the frames went
            var (st, b) = await Capture($$"""{"path":"{{P("m")}}","frames":"map","width":320,"height":180}""");
            Assert.True(st == HttpStatusCode.OK, b.ToJsonString());
            var d = b["data"]!;
            Assert.Equal((P("m"), 320, 180, 12.5, "HROT's map (frames: map)"), (d["path"]!.GetValue<string>(), d["width"]!.GetValue<int>(), d["height"]!.GetValue<int>(), d["simTime"]!.GetValue<double>(), d["framesTo"]!.GetValue<string>()));
            lock (served) Assert.Equal((P("m"), false), Assert.Single(served));

            // auto, no client: the map as today, and it says so
            (st, b) = await Capture($$"""{"path":"{{P("a")}}"}""");
            Assert.True(st == HttpStatusCode.OK, b.ToJsonString());
            Assert.Equal("HROT's map (no linked client)", b["data"]!["framesTo"]!.GetValue<string>());
            Assert.Equal(12.5, b["data"]!["simTime"]!.GetValue<double>());
            lock (served) Assert.Equal(2, served.Count);

            // client, none connected: refused with the reason — the map is not asked
            (st, b) = await Capture($$"""{"path":"{{P("c0")}}","frames":"client"}""");
            Assert.Equal(HttpStatusCode.BadRequest, st);
            Assert.Contains("no linked client", b["error"]!.GetValue<string>());
            // client offered but unable to film now: the same refusal, naming it
            client.Films = false;
            clients.Offer(client);
            (st, b) = await Capture($$"""{"path":"{{P("c1")}}","frames":"client"}""");
            Assert.Equal(HttpStatusCode.BadRequest, st);
            Assert.Contains("cannot film now", b["error"]!.GetValue<string>());
            Assert.Empty(client.Begins);
            lock (served) Assert.Equal(2, served.Count);                                      // the map was never asked

            // client that films: ONE still job, one scene frame owning no step, at the pose the map placed
            client.Films = true;
            (st, b) = await Capture($$"""{"path":"{{P("c2")}}","frames":"client","width":640,"height":360}""");
            Assert.True(st == HttpStatusCode.OK, b.ToJsonString());
            d = b["data"]!;
            Assert.Equal((Path.GetFullPath(P("c2")), 640, 360, 7.25, "the linked client 'fake client'"),
                         (d["path"]!.GetValue<string>(), d["width"]!.GetValue<int>(), d["height"]!.GetValue<int>(), d["simTime"]!.GetValue<double>(), d["framesTo"]!.GetValue<string>()));
            var job = Assert.Single(client.Begins);
            Assert.Equal((Hrot.Common.Infrastructure.FilmJobKind.Still, Hrot.Common.Infrastructure.FilmFrames.Client, 640, 360), (job.Kind, job.Frames, job.Width, job.Height));
            var frame = Assert.Single(client.Frames);
            Assert.Equal((job.JobId, 0, Hrot.Common.Infrastructure.FilmFrameKind.Scene, 0L), (frame.JobId, frame.Index, frame.Kind, frame.Step));   // ⭐ ST-3 — owns no step
            Assert.Equal(new System.Numerics.Vector3(1, 2, 3), frame.Camera.Position);                                                               // the pose the map placed
            Assert.Equal(Hrot.Common.Infrastructure.FilmJobEnd.Ok, Assert.Single(client.Ends).End);
            lock (served) Assert.Equal((Path.GetFullPath(P("c2")), true), served[^1]);        // asked for the POSE only: nothing drawn by the map

            // auto, a client that films: the same route, a second job
            (st, b) = await Capture($$"""{"path":"{{P("c3")}}","frames":"auto"}""");
            Assert.True(st == HttpStatusCode.OK, b.ToJsonString());
            Assert.Equal("the linked client 'fake client'", b["data"]!["framesTo"]!.GetValue<string>());
            Assert.Equal(2, client.Begins.Count);

            (st, b) = await Capture($$"""{"path":"{{P("x")}}","frames":"sideways"}""");
            Assert.Equal(HttpStatusCode.BadRequest, st);
            Assert.Contains("auto, map or client", b["error"]!.GetValue<string>());
        }
        finally { stop.Cancel(); await pump; }
    }
}
