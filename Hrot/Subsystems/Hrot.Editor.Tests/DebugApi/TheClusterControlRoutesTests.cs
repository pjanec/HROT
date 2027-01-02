using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Hrot.Editor.DebugApi;
using Hrot.Presentation.DebugApi;
using Xunit;

namespace Hrot.Editor.Tests.DebugApi;

/// <summary>
/// ⭐⭐⭐ R-3052…R-3055 — every route that drives the cluster is ONE master intent, published through the host's
/// <see cref="IClusterMasterControl"/>: save, preview, checkpoint, replay, seek. 📄 docs/DESIGN_Http_Control_Through_The_Cluster_Master.md §3.
/// </summary>
public sealed class TheClusterControlRoutesTests
{
    private readonly RecordingMasterControl _master = new();
    private ClusterState _state = ClusterState.Idle;

    private static readonly ExerciseInventoryItem Older = new((Fdp.Core.ExerciseId)(Guid.NewGuid()), new DateTime(2026, 10, 1, 8, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(5), "a");
    private static readonly ExerciseInventoryItem Newer = new((Fdp.Core.ExerciseId)(Guid.NewGuid()), new DateTime(2026, 10, 2, 8, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(3), "b");

    private DebugApiService Host(bool withMaster = true)
        => new(new PerspectiveScopedDispatcher(
                   new ISubsystemDebugProvider[]
                   {
                       new SubsystemDebugProvider("CGF", "CGF",
                           master:    withMaster ? () => _master : null,
                           exercises: () => new[] { Older, Newer },
                           replayAxis: () => ReplayAxis.Wall),
                   },
                   currentPerspective: () => "CGF",
                   acksPending: null),
               clusterState: () => _state);

    [Fact]
    public void A_save_is_one_storage_intent_to_the_master()
    {
        Host().SaveScenario("folder/my-scenario");

        var save = Assert.IsType<ExecuteStorageOpIntent>(Assert.Single(_master.Sent));
        Assert.Equal(StorageOpType.SaveScenario, save.Operation);
        Assert.Equal("folder/my-scenario", save.ScenarioName);
    }

    /// <summary>⭐ CE-4058 ③ — "Keep for films" is the cluster's Export op for one exercise (the newest when none is named): one storage
    /// intent to the master, never a host-side copy.</summary>
    [Fact]
    public void Keep_for_films_is_the_masters_export_of_one_exercise()
    {
        var svc = Host();
        Assert.Null(svc.KeepExercise(new JsonObject { ["exerciseId"] = Older.ExerciseId.ToString() }).Error);
        var named = Assert.IsType<ExecuteStorageOpIntent>(Assert.Single(_master.Sent));
        Assert.Equal(StorageOpType.Export, named.Operation);
        Assert.Equal(Older.ExerciseId, named.ExerciseId);

        Assert.Null(svc.KeepExercise(null).Error);
        Assert.Equal(Newer.ExerciseId, Assert.IsType<ExecuteStorageOpIntent>(_master.Sent[^1]).ExerciseId);   // the newest

        int sent = _master.Sent.Count;
        Assert.NotNull(svc.KeepExercise(new JsonObject { ["exerciseId"] = "not-a-guid" }).Error);
        Assert.Equal(sent, _master.Sent.Count);
        Assert.NotNull(Host(withMaster: false).KeepExercise(null).Error);
    }

    [Fact]
    public void Preview_is_the_clusters_dry_run_entered_and_left_through_the_master()
    {
        _state = ClusterState.OperatingEdit;
        var svc = Host();

        Assert.Null(svc.EnterPreview(startPaused: true).Error);
        var enter = Assert.Single(_master.Transitions);
        Assert.Equal(ClusterState.OperatingPreview, enter.TargetState);
        Assert.Equal("Deterministic", enter.TimeMode);   // a start-paused dry run (ClusterMaster pauses it)

        _state = ClusterState.OperatingPreview;
        Assert.Null(svc.ExitPreview().Error);
        Assert.Equal(ClusterState.OperatingEdit, _master.Transitions[1].TargetState);
    }

    [Fact]
    public void A_checkpoint_is_a_named_keyframe_of_the_live_recording_and_a_restore_names_it()
    {
        var svc = Host();

        var (taken, error, _) = svc.TakeCheckpoint(label: null);
        Assert.Null(error);
        var take = Assert.IsType<TakeCheckpointIntent>(Assert.Single(_master.Sent));
        Assert.False(string.IsNullOrWhiteSpace(take.Label));                        // named here: a restore finds it by its label
        Assert.Equal(take.Label, taken!["label"]!.GetValue<string>());

        Assert.NotNull(svc.RestoreCheckpoint(label: null).Error);                    // the master refuses an unnamed restore
        Assert.Null(svc.RestoreCheckpoint(take.Label).Error);
        Assert.Equal(take.Label, Assert.IsType<RestoreCheckpointIntent>(_master.Sent[^1]).Label);
    }

    [Fact]
    public void Entering_a_replay_is_one_transition_from_any_state_and_the_MASTER_picks_the_exercise()
    {
        _state = ClusterState.OperatingLive;   // ⭐ R-3055: no /cluster/transition walk — the planner plans the way

        var (result, error, _) = Host().EnterReplay(new JsonObject { ["atSeconds"] = 30 });

        Assert.Null(error);
        var t = Assert.Single(_master.Transitions);
        Assert.Equal(ClusterState.OperatingReplay, t.TargetState);
        // ⭐ none named ⇒ Guid.Empty on EVERY host: the master resolves it (ClusterMaster.ResolveReplayExercise) — ⛔ the asker never
        //   picks from a cache it may not have (measured: the same request worked on the editor and was refused on CGF)
        Assert.Equal(Guid.Empty, t.ExerciseId);
        Assert.Equal(TimeSpan.FromSeconds(30).Ticks, t.TargetWallTicks);   // C9: ticks after the replay's zero
        Assert.Null(result!["exerciseId"]);

        var named = Guid.NewGuid();
        Assert.Null(Host().EnterReplay(new JsonObject { ["exerciseId"] = named.ToString() }).Error);
        Assert.Equal(named, _master.Transitions[^1].ExerciseId);   // a named exercise is kept
    }

    [Fact]
    public void A_seek_is_the_masters_seek_round_and_only_in_a_replay()
    {
        var svc = Host();

        _state = ClusterState.OperatingLive;
        Assert.Contains("POST /replay", svc.SeekReplayTo(new JsonObject { ["atSeconds"] = 45 }).Error);
        Assert.Empty(_master.Sent);

        _state = ClusterState.OperatingReplay;
        Assert.Null(svc.SeekReplayTo(new JsonObject { ["atSeconds"] = 45 }).Error);
        Assert.Equal(TimeSpan.FromSeconds(45).Ticks, Assert.IsType<SeekReplayIntent>(Assert.Single(_master.Sent)).TargetWallTicks);

        Assert.Null(svc.StopReplay().Error);
        Assert.Equal(ClusterState.Idle, _master.Transitions.Last().TargetState);
    }

    /// <summary>⭐ CE-3329 R11 — a seek or an entry in RECORDED sim time is the SAME master intent carrying <c>TargetSimSeconds</c>;
    /// the master resolves it (nodes unchanged). Malformed input is refused here.</summary>
    [Fact]
    public void A_seek_or_an_entry_in_sim_time_carries_the_sim_target_to_the_master()
    {
        _state = ClusterState.OperatingReplay;
        var svc = Host();

        Assert.Null(svc.SeekReplayTo(new JsonObject { ["atSimSeconds"] = 12.5 }).Error);
        Assert.Equal(12.5, Assert.IsType<SeekReplayIntent>(Assert.Single(_master.Sent)).TargetSimSeconds);

        Assert.Null(Host().EnterReplay(new JsonObject { ["atSimSeconds"] = 3 }).Error);
        Assert.Equal(3.0, _master.Transitions[^1].TargetSimSeconds);

        Assert.NotNull(svc.SeekReplayTo(new JsonObject { ["atSimSeconds"] = -1 }).Error);
        Assert.NotNull(svc.SeekReplayTo(new JsonObject()).Error);
    }

    /// <summary>⭐ CE-3329 R-3058 — <c>POST /replay/axis</c> is one master intent from any host; the status reports the session's axis.</summary>
    [Fact]
    public void The_axis_is_one_master_intent_and_the_status_reports_it()
    {
        var svc = Host();
        Assert.Null(svc.SetReplayAxis(new JsonObject { ["axis"] = "wall" }).Error);
        Assert.Equal(ReplayAxis.Wall, Assert.IsType<SetReplayAxisIntent>(Assert.Single(_master.Sent)).Axis);
        Assert.NotNull(svc.SetReplayAxis(new JsonObject { ["axis"] = "sideways" }).Error);

        Assert.Equal("Wall", svc.GetReplayStatus()["axis"]!.GetValue<string>());
    }

    /// <summary>⭐ CE-3329 §12n — <c>POST /replay/loop</c> is one master intent from any host: wall bounds, sim bounds, or none (= clear); a
    /// non-number, a half loop or a mix of the two units is refused here and publishes nothing. The status reports the session's loop.</summary>
    [Fact]
    public void The_loop_is_one_master_intent_and_the_status_reports_it()
    {
        var svc = Host();
        Assert.Null(svc.SetReplayLoop(new JsonObject { ["fromSeconds"] = 2, ["toSeconds"] = 5 }).Error);
        var wall = Assert.IsType<SetReplayLoopIntent>(Assert.Single(_master.Sent));
        Assert.Equal(2, wall.FromSeconds); Assert.Equal(5, wall.ToSeconds);
        Assert.Null(wall.FromSimSeconds);

        Assert.Null(svc.SetReplayLoop(new JsonObject { ["fromSimSeconds"] = 1.5, ["toSimSeconds"] = 3 }).Error);
        var sim = Assert.IsType<SetReplayLoopIntent>(_master.Sent[^1]);
        Assert.Equal(1.5, sim.FromSimSeconds); Assert.Equal(3, sim.ToSimSeconds);
        Assert.Null(sim.FromSeconds);

        Assert.Null(svc.SetReplayLoop(new JsonObject()).Error);                       // {} clears
        var clear = Assert.IsType<SetReplayLoopIntent>(_master.Sent[^1]);
        Assert.Null(clear.FromSeconds); Assert.Null(clear.ToSeconds); Assert.Null(clear.FromSimSeconds); Assert.Null(clear.ToSimSeconds);

        int sent = _master.Sent.Count;
        Assert.NotNull(svc.SetReplayLoop(new JsonObject { ["fromSeconds"] = "abc", ["toSeconds"] = 5 }).Error);   // not a number
        Assert.NotNull(svc.SetReplayLoop(new JsonObject { ["fromSeconds"] = -1, ["toSeconds"] = 5 }).Error);     // negative
        Assert.NotNull(svc.SetReplayLoop(new JsonObject { ["fromSeconds"] = 2 }).Error);                         // half a loop
        Assert.NotNull(svc.SetReplayLoop(new JsonObject { ["fromSeconds"] = 2, ["toSimSeconds"] = 5 }).Error);   // two units
        Assert.Equal(sent, _master.Sent.Count);                                                                  // none of them published

        Assert.Null(svc.GetReplayStatus()["loop"]);                                   // no session loop on this host
        var bus = new FdpEventBus();
        var view = new Fdp.Toolkit.Orchestration.ClusterView(bus);   // CE-1436 - the node's one view, advanced by its owner
        var facade = new Hrot.UI.Common.Adapters.ClusterTimeTransportAdapter(bus, () => view, () => 0);
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingReplay, ReplayAxis = ReplayAxis.Wall });
        bus.PublishManaged(new ReplaySessionUpdateEvent { Session = new ReplaySession { Active = true, LoopFromSeconds = 2, LoopToSeconds = 5 } });
        bus.SwapBuffers(); view.Update(); facade.Update();
        var withLoop = new DebugApiService(new PerspectiveScopedDispatcher(
            new ISubsystemDebugProvider[] { new SubsystemDebugProvider("CGF", "CGF", master: () => _master, drive: () => facade) },
            currentPerspective: () => "CGF", acksPending: null), clusterState: () => _state);
        var loop = withLoop.GetReplayStatus()["loop"]!.AsObject();
        Assert.Equal(2, loop["fromSeconds"]!.GetValue<double>()); Assert.Equal(5, loop["toSeconds"]!.GetValue<double>());
    }

    /// <summary>⭐ CE-3329 P3 — <c>POST /review</c> is ONE transition to OperatingReview (the live point unless a moment is named), only
    /// from a live run; <c>/review/exit</c> goes back to OperatingLive; the host reports it shows a recording (world-changing routes 409).</summary>
    [Fact]
    public void A_review_is_one_transition_from_live_and_the_exit_goes_back_to_live()
    {
        _state = ClusterState.OperatingLive;
        var svc = Host();
        Assert.False(svc.ShowsRecording);

        // ⭐ CE-4090 (AQ108 D9) — a review always has an explicit start: "no moment named ⇒ the live point" is retired
        Assert.NotNull(svc.EnterReview(null).Error);
        Assert.NotNull(svc.EnterReview(new JsonObject()).Error);
        Assert.Empty(_master.Transitions);

        Assert.Null(svc.EnterReview(new JsonObject { ["atSeconds"] = 5 }).Error);
        var enter = Assert.Single(_master.Transitions);
        Assert.Equal(ClusterState.OperatingReview, enter.TargetState);
        Assert.Equal(TimeSpan.FromSeconds(5).Ticks, enter.TargetWallTicks);
        Assert.Null(enter.TargetSimSeconds);

        Assert.Null(svc.EnterReview(new JsonObject { ["atSimSeconds"] = 20 }).Error);
        Assert.Equal(20.0, _master.Transitions[^1].TargetSimSeconds);

        _state = ClusterState.OperatingReview;
        Assert.True(svc.ShowsRecording);
        Assert.Null(svc.SeekReplayTo(new JsonObject { ["atSeconds"] = 3 }).Error);   // a review seeks like a replay
        Assert.Null(svc.ExitReview().Error);
        Assert.Equal(ClusterState.OperatingLive, _master.Transitions[^1].TargetState);

        _state = ClusterState.OperatingEdit;
        Assert.NotNull(svc.EnterReview(new JsonObject { ["atSeconds"] = 5 }).Error);       // only from a live run
    }

    /// <summary>⭐ CE-3329 D-E — every route the host refuses during a review / replay is a real, documented route (a renamed route would
    /// silently fall out of the guard).</summary>
    [Fact]
    public void Every_guarded_world_changing_route_exists()
    {
        foreach (var route in DebugApiHost.WorldChangingRoutes)
            Assert.True(DebugApiRouteDocs.ByRoute.ContainsKey(route), $"{route.Method} {route.Template} is guarded but is not a route");
    }

    /// <summary>⭐⭐ CE-3344 (R-3069) — every route the cluster-ready gate refuses is a real route, and the ones that must ALWAYS work (cancel, every GET) are not in the set.</summary>
    [Fact]
    public void CE3344_Every_cluster_gated_route_exists_and_cancel_and_the_reads_are_not_gated()
    {
        foreach (var route in DebugApiHost.ClusterGatedRoutes)
            Assert.True(DebugApiRouteDocs.ByRoute.ContainsKey(route), $"{route.Method} {route.Template} is gated but is not a route");
        Assert.DoesNotContain(("POST", "/cluster/cancel"), DebugApiHost.ClusterGatedRoutes);   // a cancel must always work
        Assert.DoesNotContain(DebugApiHost.ClusterGatedRoutes, r => r.Method == "GET");
        foreach (var world in DebugApiHost.WorldChangingRoutes) Assert.Contains(world, DebugApiHost.ClusterGatedRoutes);   // the world-changing routes need a ready cluster too
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-3344</c> (R-3069) success 6 — on a REAL <see cref="DebugApiHost"/>: while the node's <c>ClusterView.CanOperate</c> is false a cluster route answers <b>409</b> naming what the cluster
    /// is waiting for and publishes NOTHING to the master; a status read answers 200 (carrying <c>canOperate:false</c> + the reason); <c>POST /cluster/cancel</c> is NOT gated; the frame the
    /// cluster is ready the same request goes through. 🔴 Mutations (each compiles): the gate removed from <c>HandleRequestAsync</c> ⇒ the 409 cells red; <c>/cluster/cancel</c> added to
    /// <c>ClusterGatedRoutes</c> ⇒ the cancel cell red; <c>ClusterView.CanOperate</c> ignoring <c>WaitingFor</c> ⇒ the first cell red.
    /// </summary>
    [Fact(Timeout = 90_000)]
    public async Task CE3344_WhileTheClusterIsNotOperable_TheClusterRoutesAnswer409WithTheReason_AStatusReadAnswers200_AndCancelIsNeverGated()
    {
        var bus = new FdpEventBus();
        OrchestrationEventRegistry.RegisterAll(bus);
        var view = new ClusterView(bus, nodeId: 5);
        void Hear<T>(T ev) where T : struct { bus.PublishManaged(ev); bus.SwapBuffers(); view.Update(); }
        Hear(new ClusterStateUpdateEvent { CurrentState = ClusterState.Idle, WaitingFor = "Brain (CGF)" });
        Hear(new InSyncSetChangedEvent { NodeIds = new[] { 5 } });

        var dispatcher = new PerspectiveScopedDispatcher(
            new ISubsystemDebugProvider[]
            {
                new SubsystemDebugProvider("Player", "Player"),
                new SubsystemDebugProvider("CGF", "CGF", master: () => _master, clusterView: () => view),
            },
            currentPerspective: () => "CGF", acksPending: null);
        var service = new DebugApiService(dispatcher, clusterState: () => _state);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDispatcher(dispatcher);
        host.AttachService(service);
        host.Start();
        string url = $"http://localhost:{port}";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        StringContent Json(string t) => new(t, Encoding.UTF8, "application/json");
        Task<(HttpStatusCode Status, JsonNode Body)> Send(Task<HttpResponseMessage> request) => DebugApiTestHost.Send(queue, request);

        // ── not operable: the cluster waits for its Brain ───────────────────────────────────────────────────────────────────────
        foreach (var (method, path, body) in new[]
                 {
                     ("POST", "/scenario/load/live", """{"scenario":"s1"}"""), ("POST", "/sim/play", "{}"), ("POST", "/run-mode", """{"armed":"preview"}"""),
                     ("POST", "/cluster/transition", """{"target":"OperatingEdit","scenario":"s1"}"""), ("POST", "/checkpoint", "{}"),   // ⭐ CE-3345: a transition to Idle is a way OUT and is no longer gated (its own test below) ("POST", "/run-settings", """{"recordLiveRuns":true}"""),
                 })
        {
            var (status, json) = await Send(client.PostAsync(url + path, Json(body)));
            Assert.True(status == HttpStatusCode.Conflict, $"{method} {path} answered {(int)status}, expected 409 while the cluster waits");
            Assert.Contains("waiting for: Brain (CGF)", json["error"]!.GetValue<string>());
            Assert.Contains("waiting for: Brain (CGF)", json["data"]!["notOperable"]!.GetValue<string>());
        }
        Assert.Empty(_master.Sent);                                                                  // ⭐ nothing reached the master

        var (st, status0) = await Send(client.GetAsync(url + "/status"));                             // a status read is open …
        Assert.Equal(HttpStatusCode.OK, st);
        Assert.False(status0["data"]!["canOperate"]!.GetValue<bool>());                               // … and says why the cluster routes are not
        Assert.Contains("Brain (CGF)", status0["data"]!["notOperable"]!.GetValue<string>());

        (st, _) = await Send(client.PostAsync(url + "/cluster/cancel", Json($"{{\"targetId\":\"{Guid.NewGuid()}\"}}")));   // ⭐ cancel always works
        Assert.Equal(HttpStatusCode.OK, st);
        Assert.Single(_master.Cancels);
        _master.Sent.Clear();

        // ── the cluster is ready: the same request goes through ─────────────────────────────────────────────────────────────────
        Hear(new ClusterStateUpdateEvent { CurrentState = ClusterState.Idle, WaitingFor = "" });
        Assert.True(view.CanOperate);
        (st, _) = await Send(client.PostAsync(url + "/run-settings", Json("""{"recordLiveRuns":true}""")));
        Assert.Equal(HttpStatusCode.OK, st);
        Assert.Single(_master.Sent.OfType<SetRunSettingsIntent>());
        (st, status0) = await Send(client.GetAsync(url + "/status"));
        Assert.True(status0["data"]!["canOperate"]!.GetValue<bool>());
        Assert.Null(status0["data"]!["notOperable"]);
    }

    /// <summary>⭐⭐ CE-3345 — every way back to Idle is a real route, and none of them is in the gated set (the rule: a way out is never gated).</summary>
    [Fact]
    public void CE3345_Every_way_back_to_Idle_exists_and_is_not_gated()
    {
        foreach (var route in DebugApiHost.ClusterExitRoutes)
        {
            Assert.True(DebugApiRouteDocs.ByRoute.ContainsKey(route), $"{route.Method} {route.Template} is an exit but is not a route");
            Assert.DoesNotContain(route, DebugApiHost.ClusterGatedRoutes);
        }
        Assert.Contains(("POST", "/replay/stop"), DebugApiHost.ClusterExitRoutes);   // the CE-3344 gap: it was gated and HTTP had no way back to Idle
        Assert.Contains(("POST", "/cluster/cancel"), DebugApiHost.ClusterExitRoutes);
        Assert.True(DebugApiHost.IsWayBackToIdle("POST", "/cluster/transition", JsonNode.Parse("""{"target":"Idle"}""")));
        Assert.False(DebugApiHost.IsWayBackToIdle("POST", "/cluster/transition", JsonNode.Parse("""{"target":"OperatingLive"}""")));
        Assert.False(DebugApiHost.IsWayBackToIdle("POST", "/scenario/load/live", JsonNode.Parse("""{"target":"Idle"}""")));
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-3345</c> (R-3073, success 5) — on a REAL <see cref="DebugApiHost"/>, while the cluster is in its ERROR state — and, as a control, while it is merely not ready — the ways back to Idle
    /// (<c>POST /replay/stop</c>, <c>/cluster/cancel</c>, <c>/sim/stop</c>, <c>/cluster/transition {target: Idle}</c>) are NOT refused by the gate, while a gated route still answers 409 naming the error and a scenario
    /// SAVE is refused with it. 🔴 Mutations (each compiles): <c>/replay/stop</c> put back in <c>ClusterGatedRoutes</c> ⇒ its cell red; <c>IsWayBackToIdle</c> without the transition arm ⇒ the Idle-transition cell red;
    /// <c>ClusterView.NotOperableReason</c> without the error line ⇒ the 409 cells' reason red.
    /// </summary>
    [Fact(Timeout = 90_000)]
    public async Task CE3345_WhileTheClusterIsInError_TheWaysBackToIdleAreNotGated_AGatedRouteAnswers409WithTheError_AndSaveIsRefused()
    {
        var bus = new FdpEventBus();
        OrchestrationEventRegistry.RegisterAll(bus);
        var view = new ClusterView(bus, nodeId: 5);
        void Hear<T>(T ev) where T : struct { bus.PublishManaged(ev); bus.SwapBuffers(); view.Update(); }
        Hear(new InSyncSetChangedEvent { NodeIds = new[] { 5 } });
        Hear(new ClusterStateUpdateEvent { CurrentState = ClusterState.Degraded, WaitingFor = "Brain (CGF)", ErrorReason = "Brain (CGF, node 3) lost at sim 00:12:31" });
        Assert.True(view.IsInError);

        var dispatcher = new PerspectiveScopedDispatcher(
            new ISubsystemDebugProvider[]
            {
                new SubsystemDebugProvider("Player", "Player"),
                new SubsystemDebugProvider("CGF", "CGF", master: () => _master, clusterView: () => view),
            },
            currentPerspective: () => "CGF", acksPending: null);
        var service = new DebugApiService(dispatcher, clusterState: () => _state);

        int port = DebugApiTestHost.FreePort();
        var queue = new MainThreadJobQueue();
        using var host = new DebugApiHost(port, queue, () => { });
        host.AttachDispatcher(dispatcher);
        host.AttachService(service);
        host.Start();
        string url = $"http://localhost:{port}";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        StringContent Json(string t) => new(t, Encoding.UTF8, "application/json");
        Task<(HttpStatusCode Status, JsonNode Body)> Send(Task<HttpResponseMessage> request) => DebugApiTestHost.Send(queue, request);
        static bool RefusedByTheGate(JsonNode body) => body["data"]?["notOperable"] is not null;

        async Task AssertTheGateRefusesAndTheExitsWork(string phase)
        {
            _master.Sent.Clear(); _master.Transitions.Clear();   // each phase starts from nothing published
            // a gated route: 409 naming the reason, nothing published
            foreach (var (path, body) in new[]
                     {
                         ("/scenario/load/live", """{"scenario":"s1"}"""), ("/sim/play", "{}"), ("/checkpoint", "{}"),
                         ("/cluster/transition", """{"target":"OperatingEdit","scenario":"s1"}"""), ("/scenario/save", """{"name":"x"}"""),
                     })
            {
                var (status, json) = await Send(client.PostAsync(url + path, Json(body)));
                Assert.True(status == HttpStatusCode.Conflict, $"[{phase}] POST {path} answered {(int)status}, expected 409");
                Assert.Contains(view.NotOperableReason!, json["data"]!["notOperable"]!.GetValue<string>());
            }
            Assert.Empty(_master.Sent);
            Assert.Empty(_master.Transitions);

            // the ways back to Idle: NOT refused by the gate
            var (st, json2) = await Send(client.PostAsync(url + "/replay/stop", Json("{}")));
            Assert.False(RefusedByTheGate(json2), $"[{phase}] POST /replay/stop was refused by the cluster gate");
            Assert.Equal(HttpStatusCode.OK, st);
            Assert.Equal(ClusterState.Idle, Assert.Single(_master.Transitions).TargetState);
            _master.Transitions.Clear();

            (st, json2) = await Send(client.PostAsync(url + "/cluster/transition", Json("""{"target":"Idle"}""")));
            Assert.False(RefusedByTheGate(json2), $"[{phase}] POST /cluster/transition {{target: Idle}} was refused by the cluster gate");
            Assert.Equal(HttpStatusCode.OK, st);
            Assert.Equal(ClusterState.Idle, Assert.Single(_master.Transitions).TargetState);
            _master.Transitions.Clear();

            (st, json2) = await Send(client.PostAsync(url + "/sim/stop", Json("{}")));
            Assert.False(RefusedByTheGate(json2), $"[{phase}] POST /sim/stop was refused by the cluster gate");

            int cancels = _master.Cancels.Count;
            (st, _) = await Send(client.PostAsync(url + "/cluster/cancel", Json($"{{\"targetId\":\"{Guid.NewGuid()}\"}}")));
            Assert.Equal(HttpStatusCode.OK, st);
            Assert.Equal(cancels + 1, _master.Cancels.Count);
        }

        // ── in ERROR: the reason is the error ────────────────────────────────────────────────────────────────────────────
        Assert.Contains("the cluster is in error", view.NotOperableReason);
        await AssertTheGateRefusesAndTheExitsWork("error");

        // ── merely NOT READY (no error): the same ───────────────────────────────────────────────────────────────────────
        Hear(new ClusterStateUpdateEvent { CurrentState = ClusterState.Idle, WaitingFor = "Brain (CGF)", ErrorReason = "" });
        Assert.False(view.IsInError);
        Assert.Contains("waiting for: Brain (CGF)", view.NotOperableReason);
        await AssertTheGateRefusesAndTheExitsWork("not ready");
    }

    [Fact]
    public void The_exercises_are_listed_newest_first()
    {
        var host = Host(); host.RecordingsRoot = () => "/nowhere";   // ⭐ CE-13440: the disk is another rail's
        var (result, error, _) = host.ListExercises();

        Assert.Null(error);
        var ids = result!["exercises"]!.AsArray().Select(x => x!["exerciseId"]!.GetValue<string>()).ToArray();
        Assert.Equal(new[] { Newer.ExerciseId.ToString(), Older.ExerciseId.ToString() }, ids);
    }

    /// <summary>
    /// ⭐⭐ CE-4097 (AQ108 D5, success 4) — the inventory's wire form carries a branched exercise's parent and branch point: the master's JSON
    /// (<c>ClusterOpMasterTranslator</c>'s options) decoded by the ONE reader every host uses (<c>InventoryOf</c>) keeps both, an OLD peer's JSON
    /// (no such fields) reads as not-a-branch, and <c>GET /exercises</c> shows both fields (the parent null for a run from a load).
    /// 🔴 Mutation: <c>ListExercises</c> without the two fields ⇒ red.
    /// </summary>
    [Fact]
    public void CE4097_The_inventory_wire_carries_the_parent_and_point_and_GET_exercises_shows_them()
    {
        var parent = Guid.NewGuid();
        var branched = new ExerciseInventoryItem((Fdp.Core.ExerciseId)(Guid.NewGuid()), new DateTime(2026, 10, 3, 8, 0, 0, DateTimeKind.Utc), TimeSpan.FromMinutes(2), "c", (Fdp.Core.ExerciseId)(parent), 638_900_000_000_000_000L);
        var json = System.Text.Json.JsonSerializer.Serialize(new[] { branched, Older }, Fdp.Core.Serialization.FdpJsonOptionsRegistry.DefaultRelaxed);
        var topic = new Hrot.NED.Descriptors.Orchestration.AssetInventoryTopic { LocalExercisesJson = json };

        var decoded = Hrot.Common.Orchestration.ClusterFactsIngress.InventoryOf(topic).LocalExercises!;
        Assert.Equal((parent, branched.BranchWallTicks), (decoded[0].ParentExerciseId, decoded[0].BranchWallTicks));
        Assert.Equal((Guid.Empty, 0L), (decoded[1].ParentExerciseId, decoded[1].BranchWallTicks));

        // an old peer's inventory: no such fields on the wire
        var old = $"[{{\"ExerciseId\":\"{Older.ExerciseId}\",\"StartTimeUtc\":\"2026-10-01T08:00:00Z\",\"Duration\":\"00:05:00\",\"ScenarioId\":\"a\"}}]";
        var oldDecoded = Hrot.Common.Orchestration.ClusterFactsIngress.InventoryOf(
            new Hrot.NED.Descriptors.Orchestration.AssetInventoryTopic { LocalExercisesJson = old }).LocalExercises!;
        Assert.Equal((Older.ExerciseId, Guid.Empty, 0L), (oldDecoded[0].ExerciseId, oldDecoded[0].ParentExerciseId, oldDecoded[0].BranchWallTicks));

        var host = new DebugApiService(new PerspectiveScopedDispatcher(
                       new ISubsystemDebugProvider[] { new SubsystemDebugProvider("CGF", "CGF", exercises: () => decoded, replayAxis: () => ReplayAxis.Wall) },
                       currentPerspective: () => "CGF", acksPending: null),
                   clusterState: () => _state);
        var (result, error, _) = host.ListExercises();
        Assert.Null(error);
        var rows = result!["exercises"]!.AsArray().Select(x => x!.AsObject()).ToList();
        var b = rows.Single(r => r["exerciseId"]!.GetValue<string>() == branched.ExerciseId.ToString());
        Assert.Equal(parent.ToString(), b["parentExerciseId"]!.GetValue<string>());
        Assert.Equal(branched.BranchWallTicks, b["branchWallTicks"]!.GetValue<long>());
        var plain = rows.Single(r => r["exerciseId"]!.GetValue<string>() == Older.ExerciseId.ToString());
        Assert.Null(plain["parentExerciseId"]);
        Assert.Equal(0L, plain["branchWallTicks"]!.GetValue<long>());
    }

    // ── RB-1 / RB-2 (docs/DESIGN_Replay_Browser_Debug_Http.md) — the standalone Replay Browser answers the same routes ────────────────

    private sealed class RecordingBrowserControl : IReplayBrowserControl
    {
        public readonly System.Collections.Generic.List<(string[] Paths, double At)> Opened = new();
        public string? Refuse;
        /// <summary>⭐ CE-1391 — the ONE opener (every open of this host lands here).</summary>
        public string? Open(RecordingName recording, double atSeconds)
        {
            Opened.Add((recording.Paths.ToArray(), atSeconds));
            if (Refuse == null) Shown = recording;
            return Refuse;
        }
        public RecordingName? Shown { get; private set; }
        public JsonObject Status() => new() { ["frame"] = 7 };
        public string? View(string view) => null;
        public string? History(bool back) => null;
        public string? SelectionHistory(bool back) => null;
        public (string? Job, string? Error) Export(ReplayExportRequest request) => ("job1", null);
        public JsonObject? ExportStatus(string job) => new() { ["job"] = job };
    }

    private DebugApiService BrowserHost(RecordingBrowserControl browser)
        => new(new PerspectiveScopedDispatcher(
                   new ISubsystemDebugProvider[]
                   {
                       new SubsystemDebugProvider("ReplayBrowser", "ReplayBrowser",
                           master: () => _master, clusterState: () => _state, replayBrowser: () => browser),
                   },
                   currentPerspective: () => "ReplayBrowser",
                   acksPending: null));

    [Fact]
    public void RB2_A_recording_file_opens_through_the_Replay_Browsers_own_seam_and_a_cluster_host_refuses_it()
    {
        var body = new JsonObject { ["paths"] = new JsonArray("a/node_1.fdp", "a/node_2.fdp"), ["atSeconds"] = 12.5 };

        // ⛔ a cluster host replays what its master recorded — it refuses a path rather than publish a transition it cannot honour
        var refused = Host().EnterReplay(body.DeepClone());
        Assert.Contains("Only the Replay Browser", refused.Error);
        Assert.Empty(_master.Sent);

        var browser = new RecordingBrowserControl();
        var (result, error, _) = BrowserHost(browser).EnterReplay(body.DeepClone());
        Assert.Null(error);
        var opened = Assert.Single(browser.Opened);
        Assert.Equal(new[] { "a/node_1.fdp", "a/node_2.fdp" }, opened.Paths);
        Assert.Equal(12.5, opened.At);
        Assert.True(result!["published"]!.GetValue<bool>());   // ⭐ waitForReady then finds OperatingReplay at once
        Assert.Empty(_master.Sent);                             // ⛔ never a transition for a file

        browser.Refuse = "exercise mismatch";
        Assert.Equal("exercise mismatch", BrowserHost(browser).EnterReplay(new JsonObject { ["path"] = "x.fdp" }).Error);
    }

    [Fact]
    public void RB2_The_replay_status_carries_the_Replay_Browsers_own_fields_and_none_elsewhere()
    {
        Assert.Equal(7, BrowserHost(new RecordingBrowserControl()).GetReplayStatus()["browser"]!["frame"]!.GetValue<int>());
        Assert.Null(Host().GetReplayStatus()["browser"]);
    }

    [Fact]
    public void RB1_A_master_that_refuses_in_place_answers_with_its_reason_not_a_crash()
    {
        var svc = new DebugApiService(new PerspectiveScopedDispatcher(
                new ISubsystemDebugProvider[]
                {
                    new SubsystemDebugProvider("ReplayBrowser", "ReplayBrowser",
                        master: () => new RefusingMaster(), clusterState: () => ClusterState.OperatingReplay),
                },
                currentPerspective: () => "ReplayBrowser",
                acksPending: null));

        Assert.Equal("no such exercise", svc.EnterReplay(null).Error);
        Assert.Equal("no such exercise", svc.SeekReplayTo(new JsonObject { ["atSeconds"] = 1 }).Error);
    }

    private sealed class RefusingMaster : IClusterMasterControl
    {
        public void Transition(TransitionStateIntent intent) => throw new InvalidOperationException("no such exercise");
        public void SeekReplay(SeekReplayIntent intent) => throw new InvalidOperationException("no such exercise");
        public void SetReplayAxis(SetReplayAxisIntent intent) => throw new InvalidOperationException("no such exercise");
        public void SetReplayLoop(SetReplayLoopIntent intent) => throw new InvalidOperationException("no such exercise");
        public void Storage(ExecuteStorageOpIntent intent) => throw new InvalidOperationException("no such exercise");
        public void TakeCheckpoint(TakeCheckpointIntent intent) => throw new InvalidOperationException("no such exercise");
        public void RestoreCheckpoint(RestoreCheckpointIntent intent) => throw new InvalidOperationException("no such exercise");
        public void SetRunSettings(SetRunSettingsIntent intent) => throw new InvalidOperationException("no such exercise");
        public void CheckUnsaved(CheckUnsavedIntent intent) => throw new InvalidOperationException("no such exercise");
        public void Cancel(CancelOperationIntent intent) => throw new InvalidOperationException("no such exercise");
        public void Dump(ExecuteDiagnosticDumpIntent intent) => throw new InvalidOperationException("no such exercise");
        public void ManageEpisode(ManageEpisodeIntent intent) => throw new InvalidOperationException("no such exercise");
    }

    // ── RB-2 — the seek forms that are lookups over the recording, resolved here for every host ─────────────────────────────────────

    private static readonly long Zero = TimeSpan.FromSeconds(1).Ticks;

    /// <summary>A node's recording: a keyframe at 1 s, then frames 1 s apart to 5 s; unit 1042's Health drops 100 → 60 at frame 3.</summary>
    private static string RecordUnit(string dir)
    {
        System.IO.Directory.CreateDirectory(dir);
        string path = System.IO.Path.Combine(dir, "node_1.fdp");
        using var repo = new Fdp.Core.EntityRepository();
        repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
        var unit = repo.CreateEntity();
        repo.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1042 });
        repo.AddComponent(unit, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
        using var rec = new Fdp.Core.FlightRecorder.AsyncRecorder(path,
            new Fdp.Core.FlightRecorder.Metadata.RecordingMetadata { ExerciseId = (Fdp.Core.ExerciseId)(Guid.NewGuid()), NodeId = (Fdp.Core.NodeId)(1) });
        repo.Tick();
        rec.CaptureKeyframe(repo, Zero, blocking: true, eventBus: repo.Bus);
        uint prev = repo.GlobalVersion;
        for (int f = 1; f <= 4; f++)
        {
            repo.Tick();
            if (f == 3) repo.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(unit).Current = 60;
            rec.CaptureFrame(repo, prev, Zero + TimeSpan.FromSeconds(f).Ticks, blocking: true, eventBus: repo.Bus);
            prev = repo.GlobalVersion;
        }
        return path;
    }

    private DebugApiService ReplayingHost(string recording, Func<int> nowFrame)
        => new(new PerspectiveScopedDispatcher(
                   new ISubsystemDebugProvider[]
                   {
                       new SubsystemDebugProvider("CGF", "CGF",
                           master:          () => _master,
                           clusterState:    () => ClusterState.OperatingReplay,
                           replayRecording: () => recording,
                           replayPosition:  () => new ReplayPosition(Zero, Zero + TimeSpan.FromSeconds(nowFrame()).Ticks)),
                   },
                   currentPerspective: () => "CGF",
                   acksPending: null));

    private long LastSeekTicks => Assert.IsType<SeekReplayIntent>(_master.Sent[^1]).TargetWallTicks;

    [Fact]
    public void RB2_A_frame_a_step_back_and_a_causality_jump_resolve_to_their_moment_and_seek_through_the_master()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rb2_" + Guid.NewGuid().ToString("N"));
        try
        {
            int now = 2;
            var svc = ReplayingHost(RecordUnit(dir), () => now);

            var frame = svc.ResolveReplaySeek(new JsonObject { ["frame"] = 4 });
            Assert.Null(frame.Error);
            Assert.Null(frame.Scan);
            Assert.Equal(TimeSpan.FromSeconds(4).Ticks, LastSeekTicks);              // frame 4 is 4 s after the zero
            Assert.Equal(4, frame.Result!["frame"]!.GetValue<int>());

            Assert.Null(svc.ResolveReplaySeek(new JsonObject { ["frames"] = -1 }).Error);
            Assert.Equal(TimeSpan.FromSeconds(1).Ticks, LastSeekTicks);              // one back from frame 2

            var cause = svc.ResolveReplaySeek(new JsonObject { ["cause"] = new JsonObject { ["frame"] = 2, ["entity"] = 1042 } });
            Assert.Equal(TimeSpan.FromSeconds(3).Ticks, LastSeekTicks);              // the frame AFTER the event
            Assert.Equal("1042", cause.Result!["entity"]!.ToJsonString());

            Assert.Null(svc.ResolveReplaySeek(new JsonObject { ["frame"] = 99 }).Error);
            Assert.Equal(TimeSpan.FromSeconds(4).Ticks, LastSeekTicks);              // clamped to the last frame
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void RB2_The_next_change_of_a_unit_is_a_scan_off_the_main_thread_in_a_reader_of_its_own()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rb2_" + Guid.NewGuid().ToString("N"));
        try
        {
            int now = 1;
            var svc = ReplayingHost(RecordUnit(dir), () => now);

            var r = svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["entity"] = 1042, ["component"] = "Health" }, ["direction"] = 1 });
            Assert.Null(r.Error);
            var scan = Assert.IsType<DebugApiService.ChangeScan>(r.Scan);
            Assert.Empty(_master.Sent);                                              // ⛔ nothing seeks before the scan answers
            Assert.Equal(3, DebugApiService.RunChangeScan(scan));                    // Health changed at frame 3

            now = 4;
            var back = svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["entity"] = 1042 }, ["direction"] = -1 });
            Assert.Equal(3, DebugApiService.RunChangeScan(back.Scan!));             // the last change before frame 4

            now = 1;
            var none = svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["entity"] = 1042, ["component"] = "NetworkIdentity" }, ["direction"] = 1 });
            Assert.Null(DebugApiService.RunChangeScan(none.Scan!));                 // a component that never changes: no frame
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void RB5_The_replay_search_has_the_Search_panels_lifecycle_mode()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rb5_" + Guid.NewGuid().ToString("N"));
        try
        {
            var svc = ReplayingHost(RecordUnit(dir), () => 0);
            var (result, error) = svc.SearchReplay(new JsonObject
            {
                ["lifecycle"] = new JsonObject { ["IdentifierType"] = "NetworkId", ["TargetValue"] = "1042" },
            });
            Assert.Null(error);
            Assert.Equal("lifecycle", result!["mode"]!.GetValue<string>());
            var span = Assert.Single(result["hits"]!.AsArray())!;
            Assert.Equal(0, span["startFrame"]!.GetValue<int>());              // the unit lives the whole recording
            Assert.Equal(4, span["endFrame"]!.GetValue<int>());
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>⭐ <c>CE-13440</c> ① — an unfiltered search names the unit of EVERY hit, read at the hit's frame: one born after the frame the reader stands at, and one
    /// removed on the hit's own frame. 🔴 Before: looked up in a reader at frame 0 ⇒ <c>null</c> for both.</summary>
    [Fact]
    public void CE13440_An_unfiltered_search_names_the_unit_of_every_hit()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ce13440_" + Guid.NewGuid().ToString("N"));
        try
        {
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, "node_1.fdp");
            using (var repo = new Fdp.Core.EntityRepository())
            {
                repo.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
                repo.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
                Fdp.Core.Entity Unit(int id)
                {
                    var e = repo.CreateEntity();
                    repo.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = id });
                    repo.AddComponent(e, new Fdp.Toolkit.Combat.Components.Health { Current = 100, Max = 100 });
                    return e;
                }
                Unit(1042);
                using var rec = new Fdp.Core.FlightRecorder.AsyncRecorder(path,
                    new Fdp.Core.FlightRecorder.Metadata.RecordingMetadata { ExerciseId = (Fdp.Core.ExerciseId)(Guid.NewGuid()), NodeId = (Fdp.Core.NodeId)(1) });
                repo.Tick();
                rec.CaptureKeyframe(repo, Zero, blocking: true, eventBus: repo.Bus);
                uint prev = repo.GlobalVersion;
                var late = Fdp.Core.Entity.Null;
                for (int f = 1; f <= 4; f++)
                {
                    repo.Tick();
                    if (f == 2) late = Unit(2000);
                    if (f == 4) repo.DestroyEntity(late);
                    rec.CaptureFrame(repo, prev, Zero + TimeSpan.FromSeconds(f).Ticks, blocking: true, eventBus: repo.Bus);
                    prev = repo.GlobalVersion;
                }
            }
            var svc = ReplayingHost(path, () => 0);
            (int Frame, int? Id)[] Hits(JsonObject condition)
            {
                var (result, error) = svc.SearchReplay(new JsonObject { ["condition"] = condition });
                Assert.Null(error);
                return result!["hits"]!.AsArray().Select(h => (h!["frame"]!.GetValue<int>(), (int?)h["networkId"]?.GetValue<long>())).ToArray();
            }

            var alive = Hits(new JsonObject
            {
                ["$type"] = "PropertyMatch", ["ComponentType"] = "Health", ["PropertyPath"] = "Current", ["Operator"] = "Equals",
                ["Predicate"] = new JsonObject { ["$type"] = "Numeric", ["MinValue"] = 100, ["MaxValue"] = 100 },
            });
            Assert.Equal(new int?[] { 1042, 2000 }, alive.Select(h => h.Id).Distinct().OrderBy(x => x).ToArray());
            Assert.Equal(2, alive.Where(h => h.Id == 2000).Min(h => h.Frame));

            var gone = Hits(new JsonObject { ["$type"] = "Structural", ["ComponentType"] = "Health", ["ModificationType"] = "Removed" });
            Assert.Equal(new (int, int?)[] { (4, 2000) }, gone);

            var (spans, _) = svc.SearchReplay(new JsonObject { ["lifecycle"] = new JsonObject { ["IdentifierType"] = "NetworkId", ["TargetValue"] = "2000" } });
            Assert.Equal(2000, Assert.Single(spans!["hits"]!.AsArray())!["networkId"]!.GetValue<long>());
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>⭐ <c>CE-13440</c> ② — a complete recording on disk the master did not make (copied in) is listed, marked <c>disk</c>; one it lists is listed once, as its own.
    /// 🔴 Before: only the master's ledger was read.</summary>
    [Fact]
    public void CE13440_A_recording_copied_in_is_listed_and_marked()
    {
        string root = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ce13440_" + Guid.NewGuid().ToString("N"));
        try
        {
            var copied = Guid.NewGuid();
            foreach (var id in new[] { copied, (Guid)Newer.ExerciseId })
            {
                string dir = System.IO.Path.Combine(root, "nodes", "node-1", "exercises", id.ToString());
                System.IO.Directory.CreateDirectory(dir);
                string fdp = System.IO.Path.Combine(dir, "node_1.fdp");
                System.IO.File.WriteAllText(fdp, "fdp");
                System.IO.File.WriteAllText(fdp + ".meta.json", Fdp.Core.FlightRecorder.Metadata.MetadataSerializer.Serialize(new Fdp.Core.FlightRecorder.Metadata.RecordingMetadata
                {
                    ExerciseId = (Fdp.Core.ExerciseId)id, NodeId = (Fdp.Core.NodeId)1, ScenarioName = "lc-showcase-square",
                    Timestamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc), Duration = TimeSpan.FromSeconds(90),
                }));
            }
            var host = Host(); host.RecordingsRoot = () => root;

            var rows = host.ListExercises().Result!["exercises"]!.AsArray()
                .Select(x => (x!["exerciseId"]!.GetValue<string>(), x["source"]!.GetValue<string>())).ToArray();
            Assert.Equal(new[] { (Newer.ExerciseId.ToString(), "inventory"), (Older.ExerciseId.ToString(), "inventory"), (copied.ToString(), "disk") }, rows);
            var last = host.ListExercises().Result!["exercises"]![2]!;
            Assert.Equal(("lc-showcase-square", 90.0), (last["scenario"]!.GetValue<string>(), last["durationSeconds"]!.GetValue<double>()));
            Assert.Equal(404, host.DeleteExercise(copied.ToString()).Status);   // ⛔ listed is not owned: the master discards only its own
        }
        finally { try { System.IO.Directory.Delete(root, true); } catch { } }
    }

    /// <summary>⭐⭐ <c>CE-13467</c> — a recording outside this store is opened by its FOLDER, where it lies: the master gets its exercise, this node reads that very file, and after a full
    /// analysis (search · next change · seek · the timeline's index) the folder holds the same files, byte for byte. 🔴 The index was written beside the recording.</summary>
    [Fact]
    public void CE13467_A_recording_is_opened_by_its_folder_and_nothing_is_written_there()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ce13467_" + Guid.NewGuid().ToString("N"));
        Guid id = Guid.Empty;
        try
        {
            string file = RecordUnit(dir);
            id = (Guid)Fdp.Core.FlightRecorder.Metadata.RecordingSidecar.Read(file)!.ExerciseId;
            (string, string)[] Folder() => System.IO.Directory.GetFiles(dir, "*", System.IO.SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal)
                .Select(f => (f, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.IO.File.ReadAllBytes(f))) + System.IO.File.GetLastWriteTimeUtc(f).Ticks)).ToArray();
            var before = Folder();
            _state = ClusterState.Idle;
            var host = Host(); host.RecordingsRoot = () => "/nowhere";

            var (opened, error, _) = host.EnterReplay(new JsonObject { ["path"] = dir });
            Assert.Null(error);
            Assert.Equal((id.ToString(), true, dir), (opened!["exerciseId"]!.GetValue<string>(), opened["finished"]!.GetValue<bool>(), opened["folder"]!.GetValue<string>()));
            Assert.Equal(id, (Guid)Assert.IsType<TransitionStateIntent>(_master.Sent[^1]).ExerciseId);
            Assert.Equal(file, RecordingMounts.FileFor(id, 1));
            Assert.Null(RecordingMounts.FileFor(id, 2));       // another node's: it listens

            var svc = ReplayingHost(RecordingMounts.FileFor(id, 1)!, () => 1);
            var (hits, why) = svc.SearchReplay(new JsonObject { ["lifecycle"] = new JsonObject { ["IdentifierType"] = "NetworkId", ["TargetValue"] = "1042" } });
            Assert.Null(why);
            Assert.Equal(1, hits!["count"]!.GetValue<int>());
            var next = svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["entity"] = 1042, ["component"] = "Health" }, ["direction"] = 1 });
            Assert.Equal(3, DebugApiService.RunChangeScan(next.Scan!));
            using (var timeline = Fdp.Toolkit.ReplayBrowser.Timeline.RecordingTimelineSource.Open(file, Array.Empty<Fdp.Toolkit.ReplayBrowser.Timeline.IndexedLaneDefinition>(), TimelineCompiler(), background: false))
                Assert.Null(timeline.Error);
            Assert.StartsWith(Fdp.Toolkit.Orchestration.OrchestrationConstants.ResolveStagingRoot(), Fdp.Toolkit.ReplayBrowser.Timeline.TimelineSidecar.PathFor(file));
            Assert.Equal(before, Folder());

            // a place with nothing to open says so, and nothing goes to the master
            int sent = _master.Sent.Count;
            Assert.Contains("no file or folder", host.EnterReplay(new JsonObject { ["path"] = dir + "x" }).Error);
            Assert.Contains("name one", host.EnterReplay(new JsonObject { ["path"] = dir, ["exerciseId"] = id.ToString() }).Error);
            Assert.Equal(sent, _master.Sent.Count);
        }
        finally { RecordingMounts.Release(id); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    private static Fdp.Toolkit.ReplayBrowser.Timeline.TimelineLaneCompiler TimelineCompiler()
    {
        var edit = new StructEdit.Reflection.ComponentEditServiceBuilder().Build();
        return new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineLaneCompiler(new Fdp.Toolkit.ReplayBrowser.Search.EventScannerCompiler(edit), new Fdp.Toolkit.ReplayBrowser.Search.PredicateCompiler(edit));
    }

    /// <summary>⭐⭐ <c>CE-13467</c> — a recording still being written (its last frame half there, its sidecar with no length yet) opens up to its last COMPLETE frame, while its recorder holds it open.
    /// 🔴 The half frame was listed as a frame.</summary>
    [Fact]
    public void CE13467_A_recording_in_progress_opens_up_to_its_last_complete_frame()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ce13467_" + Guid.NewGuid().ToString("N"));
        Guid id = Guid.Empty;
        try
        {
            string file = RecordUnit(dir);
            int whole;
            using (var p = new Fdp.Core.FlightRecorder.PlaybackController(file)) whole = p.TotalFrames;
            byte[] bytes = System.IO.File.ReadAllBytes(file);
            var meta = Fdp.Core.FlightRecorder.Metadata.RecordingSidecar.Read(file)!;
            id = (Guid)meta.ExerciseId;
            meta.Duration = TimeSpan.Zero;
            System.IO.File.WriteAllText(file + ".meta.json", Fdp.Core.FlightRecorder.Metadata.MetadataSerializer.Serialize(meta));
            using var recorder = new System.IO.FileStream(file, System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.Read);   // as the recorder holds it
            recorder.Write(bytes, 0, bytes.Length - 3); recorder.Flush();

            _state = ClusterState.Idle;
            var host = Host(); host.RecordingsRoot = () => "/nowhere";
            var (opened, error, _) = host.EnterReplay(new JsonObject { ["path"] = file });
            Assert.Null(error);
            Assert.False(opened!["finished"]!.GetValue<bool>());
            using var playing = new Fdp.Core.FlightRecorder.PlaybackController(RecordingMounts.FileFor(id, 1)!);
            Assert.Equal(whole - 1, playing.TotalFrames);
        }
        finally { RecordingMounts.Release(id); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void RB2_A_lookup_outside_a_replay_is_refused_before_anything_is_read()
    {
        _state = ClusterState.OperatingLive;
        var r = new DebugApiService(new PerspectiveScopedDispatcher(
                new ISubsystemDebugProvider[] { new SubsystemDebugProvider("CGF", "CGF", master: () => _master, clusterState: () => _state) },
                currentPerspective: () => "CGF", acksPending: null))
            .ResolveReplaySeek(new JsonObject { ["frame"] = 1 });
        Assert.Contains("POST /replay", r.Error);
        Assert.Empty(_master.Sent);
    }

    [Fact]
    public void RB3_The_Replay_Browsers_own_routes_are_not_supported_on_a_cluster_host()
    {
        var svc = Host();
        Assert.Throws<NotSupportedHereException>(() => svc.SetReplayView(new JsonObject { ["view"] = "merged" }));
        Assert.Throws<NotSupportedHereException>(() => svc.StepReplayHistory(new JsonObject { ["direction"] = "back" }));
        Assert.Throws<NotSupportedHereException>(() => svc.StepSelectionHistory(new JsonObject { ["direction"] = "back" }));
        Assert.Throws<NotSupportedHereException>(() => svc.StartReplayExport(new JsonObject()));
        // ⭐ a malformed request is told so before anything else
        Assert.Contains("back", BrowserHost(new RecordingBrowserControl()).StepReplayHistory(new JsonObject { ["direction"] = "up" }).Error);
    }

    // ── RB-6 — the timeline index's reads, a user's lane, and the lane form of seek ──────────────────────────────────────────────

    private sealed class FixedTimeline : Fdp.Toolkit.ReplayBrowser.Timeline.ITimelineSource
    {
        public Fdp.Toolkit.ReplayBrowser.Timeline.TimelineIndex Index { get; init; } = Fdp.Toolkit.ReplayBrowser.Timeline.TimelineIndex.Empty;
        public float Progress => 1f;
        public bool IsComplete => true;
        public string? Error => null;
    }

    private static Fdp.Toolkit.ReplayBrowser.Timeline.IndexedLaneDefinition Lane(string id)
        => new(new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineLaneDescriptor(id, id.ToUpperInvariant()), new Fdp.Toolkit.ReplayBrowser.Search.PropertyMatchDto());

    [Fact]
    public void RB6_The_timeline_lanes_and_events_come_from_the_index_and_a_lane_seek_lands_on_its_next_event()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "rb6_" + Guid.NewGuid().ToString("N"));
        try
        {
            string recording = RecordUnit(dir);
            var index = new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineIndex(
                new System.Collections.Generic.Dictionary<string, Fdp.Toolkit.ReplayBrowser.Timeline.TimelineEvent[]>
                {
                    ["shots"] = new[] { new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineEvent(1, "shots", 1042, 7, 0, 0, 0),
                                        new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineEvent(3, "shots", 1043, 0, 0, 0, 0) },
                },
                new long[5], scannedFrames: 5, totalFrames: 5);
            var catalog = new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineLaneCatalog().Register(Lane("shots"));
            int now = 1;
            var svc = new DebugApiService(new PerspectiveScopedDispatcher(
                new ISubsystemDebugProvider[]
                {
                    new SubsystemDebugProvider("ReplayBrowser", "ReplayBrowser",
                        master: () => _master, clusterState: () => ClusterState.OperatingReplay, replayRecording: () => recording,
                        replayPosition: () => new ReplayPosition(Zero, Zero + TimeSpan.FromSeconds(now).Ticks),
                        timeline: () => new TimelineAccess(() => new FixedTimeline { Index = index }, catalog,
                                                           new Fdp.Toolkit.ReplayBrowser.Timeline.TimelineLaneContext(Recording: true))),
                },
                currentPerspective: () => "ReplayBrowser", acksPending: null));

            var lanes = svc.GetTimelineLanes();
            Assert.Equal(2, lanes["lanes"]![0]!["count"]!.GetValue<int>());

            var (events, error) = svc.GetTimelineEvents("shots", from: null, to: null, entity: 1043, limit: 10);
            Assert.Null(error);
            Assert.Equal(3, Assert.Single(events!["events"]!.AsArray())!["frame"]!.GetValue<int>());   // only 1043's
            Assert.NotNull(svc.GetTimelineEvents("nope", null, null, null, 10).Error);

            var seek = svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["lane"] = "shots" } });
            Assert.Null(seek.Error);
            Assert.Equal(TimeSpan.FromSeconds(3).Ticks, LastSeekTicks);                          // the next shot after frame 1
            now = 3;
            Assert.False(svc.ResolveReplaySeek(new JsonObject { ["next"] = new JsonObject { ["lane"] = "shots" } }).Result!["found"]!.GetValue<bool>());

            var added = svc.AddTimelineLane(JsonNode.Parse("{\"Lane\":{\"Id\":\"dmg\",\"DisplayName\":\"Damage\"},\"When\":{\"$type\":\"PropertyMatch\"}}"));
            Assert.Null(added.Error);
            Assert.NotNull(catalog.Find("dmg"));                                                    // the catalogue's own Register
            Assert.Contains("exists", svc.AddTimelineLane(JsonNode.Parse("{\"Lane\":{\"Id\":\"dmg\",\"DisplayName\":\"X\"},\"When\":{\"$type\":\"PropertyMatch\"}}")).Error);
        }
        finally { try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void RB6_A_host_with_no_timeline_index_says_so()
        => Assert.Throws<NotSupportedHereException>(() => Host().GetTimelineLanes());

    // ── RB-7 (R-4083) — POST /selection goes through the UI's own request path ──────────────────────────────────────────────────────

    [Fact]
    public void RB7_A_selection_is_a_SelectEntityCommand_on_the_shown_world_never_a_state_write()
    {
        var world = new Fdp.Core.EntityRepository();
        world.RegisterComponent<Fdp.Toolkit.Replication.Components.NetworkIdentity>();
        var unit = world.CreateEntity();
        world.AddComponent(unit, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = 1042 });
        var map = new Fdp.Toolkit.Replication.Services.NetworkEntityMap();
        map.Register(1042, unit);
        var svc = new DebugApiService(new PerspectiveScopedDispatcher(
            new ISubsystemDebugProvider[] { new SubsystemDebugProvider("CGF", "CGF", world: () => world, entityMap: () => map) },
            currentPerspective: () => "CGF", acksPending: null));

        Assert.Contains("runs no selection", svc.SelectEntity(new JsonObject { ["entity"] = 1042 }).Error);   // ⛔ never a silent no-op
        world.RegisterEvent<Hrot.Common.Events.SelectEntityCommand>();
        Assert.Contains("not found", svc.SelectEntity(new JsonObject { ["entity"] = 9 }).Error);
        Assert.Null(svc.SelectEntity(new JsonObject { ["entity"] = 1042 }).Error);

        world.Bus.SwapBuffers();
        var sent = Assert.Single(world.ReadEvents<Hrot.Common.Events.SelectEntityCommand>().ToArray());
        Assert.Equal(1042, sent.NetworkId);
    }

    [Fact]
    public void A_host_that_reaches_no_master_says_so()
    {
        var svc = Host(withMaster: false);

        Assert.StartsWith("No subsystem", svc.TakeCheckpoint("x").Error);   // ⭐ the host maps this prefix to 503
        Assert.StartsWith("No subsystem", svc.EnterReplay(null).Error);
        Assert.StartsWith("No subsystem", svc.StopReplay().Error);
    }

    /// <summary>
    /// ⭐ CE-4330 ⑩ — every storage ask is ONE intent to the master, built by the one construction (StorageIntents): archive and import of an exercise,
    /// a delete from the ARCHIVE only with confirm (409 and nothing sent without it), a cancel by job id; malformed ids send nothing.
    /// 🔴 Mutation: the delete's confirm check removed ⇒ the unconfirmed delete is sent ⇒ red.
    /// </summary>
    [Fact]
    public void CE4330_EveryStorageAsk_IsOneIntentToTheMaster_AndADeleteFromTheArchiveNeedsConfirm()
    {
        var svc = Host();
        var id = Older.ExerciseId.ToString();
        Assert.Null(svc.AskStorage(id, StorageJobKind.Archive).Error);
        Assert.Null(svc.AskStorage(id, StorageJobKind.Import).Error);
        var refused = svc.AskStorage(id, StorageJobKind.Delete, confirmed: false);
        Assert.Equal(409, refused.Status);
        Assert.Null(svc.AskStorage(id, StorageJobKind.Delete, confirmed: true).Error);
        Assert.Equal(400, svc.AskStorage("nope", StorageJobKind.Archive).Status);

        Assert.Equal(3, _master.Sent.Count);
        var archive = Assert.IsType<ExecuteStorageOpIntent>(_master.Sent[0]);
        var import  = Assert.IsType<ExecuteStorageOpIntent>(_master.Sent[1]);
        var delete  = Assert.IsType<ExecuteStorageOpIntent>(_master.Sent[2]);
        Assert.Equal((StorageOpType.Export, false), (archive.Operation, archive.FromArchive));
        Assert.Equal(StorageOpType.Import, import.Operation);
        Assert.Equal((StorageOpType.Delete, true), (delete.Operation, delete.FromArchive));
        Assert.Equal(Older.ExerciseId, delete.ExerciseId);

        var job = Guid.NewGuid();
        Assert.Null(svc.CancelStorageJob(job.ToString()).Error);
        Assert.Equal(job, Assert.IsType<CancelOperationIntent>(_master.Sent[^1]).TargetRequestId);
    }

    /// <summary>
    /// ⭐ CE-4330 ⑥ (§3 P1, Q1 / Q3) — the close question's ONE model: Archive is the default and first, no question for a run not recorded, and each
    /// answer's storage request (Archive ⇒ an export, Discard ⇒ a discard of the UNARCHIVED copy, Keep ⇒ nothing).
    /// 🔴 Mutation: Question asking for an unrecorded run ⇒ red.
    /// </summary>
    [Fact]
    public void CE4330_TheCloseQuestion_DefaultsToArchive_AndAsksNothingForAnUnrecordedRun()
    {
        var ex = Guid.NewGuid();
        Assert.Equal(SessionCloseAnswer.Archive, SessionClose.DefaultAnswer);
        Assert.Equal(SessionCloseAnswer.Archive, SessionClose.Answers[0]);
        Assert.Null(SessionClose.Question(recorded: false, ex, "18:40", "hill"));
        Assert.Contains("Archive to NAS", SessionClose.Question(recorded: true, ex, "18:40", "hill"));
        Assert.Equal(StorageOpType.Export, SessionClose.IntentFor(SessionCloseAnswer.Archive, ex)!.Value.Operation);
        var discard = SessionClose.IntentFor(SessionCloseAnswer.Discard, ex)!.Value;
        Assert.Equal((StorageOpType.Delete, false), (discard.Operation, discard.FromArchive));
        Assert.Null(SessionClose.IntentFor(SessionCloseAnswer.Keep, ex));
        Assert.True(SessionClose.TryParse("KEEP", out var keep) && keep == SessionCloseAnswer.Keep);
        Assert.False(SessionClose.TryParse("later", out _));
    }
}
