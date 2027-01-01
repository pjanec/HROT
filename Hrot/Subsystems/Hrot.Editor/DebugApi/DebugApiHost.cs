using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core.Serialization;

using Hrot.CGF.Commander;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// Lightweight <see cref="HttpListener"/>-based HTTP host for the AI Debug API.
    /// No ASP.NET Core / generic host dependency.
    ///
    /// <para>
    /// Routing is table-driven (<see cref="RouteEntry"/>). World-touching handlers run on the
    /// main thread via <see cref="MainThreadJobQueue"/>; the payload they return is a
    /// <see cref="JsonNode"/> that is embedded verbatim in the response envelope so it is never
    /// re-cased by the host's CamelCase options (the keys inside a JsonNode are written as-is).
    /// </para>
    /// </summary>
    public sealed partial class DebugApiHost : IDisposable
    {
        private readonly int _port;
        private readonly MainThreadJobQueue _jobQueue;
        private readonly Action _shutdownCallback;
        private readonly HttpListener _listener = new HttpListener();
        private readonly List<RouteEntry> _routes = new();
        private DebugApiService? _service;
        private bool _disposed;

        /// <summary>⭐ CE-3340 ⑤ — cancelled by <see cref="Dispose"/>: the only bound of a wait that has no deadline of its own (a check round ends by the protocol).</summary>
        private readonly System.Threading.CancellationTokenSource _shutdown = new();

        /// <summary>Maximum wall-clock seconds to wait for a scenario load to reach OperatingEdit.</summary>
        // ⭐ CE-5135 — no fixed cap on a ready wait: it follows the load's progress (LoadWait: CE-11023's stall rule, and a 30 min ceiling)
        private async Task<(string? Progress, int Count)> LoadSignalAsync()
            => await _jobQueue.RunOnMainThread(() => (Service().LoadProgressNow(), Service().WorldEntityCountOrNull() ?? -1)).ConfigureAwait(false);

        /// <summary>
        /// ⚠⚠ <b><c>HN-015</c> — REGISTERING THE SAFE-FLOAT CONVERTERS HERE DOES NOT FIX THE 500. Measured,
        /// and recorded so nobody repeats the attempt.</b>
        ///
        /// <para>📐 <b>The symptom:</b> spawn one entity at runtime, then <c>GET /entities</c> ⇒ HTTP 500,
        /// <i>"positive and negative infinity cannot be written as valid JSON"</i>. ⇒ one entity with a
        /// non-finite float takes down the WHOLE listing.</para>
        ///
        /// <para>⛔⛔ <b>But the throw is UPSTREAM of this options object.</b> 📐 The payload reaches the host
        /// as an already-built <c>JsonNode</c> *(see the class remarks — deliberately, so keys are not
        /// re-cased)*, and the write that fails happens inside
        /// <c>EntityStateExtractionService.ExtractEntities</c> → <c>ScenarioSerializer.SerializeEntity</c>.
        /// ⇒ ⛔ converters added to the HOST's options are never consulted for it. 📌 <b>Tried and measured
        /// on `2026-08-23`: the 500 was unchanged</b>, so the registration was reverted rather than left in
        /// place looking like a fix.</para>
        ///
        /// <para>⭐⭐ <b>Where the real fix has to go, and why it is not a drive-by:</b> either the SCENARIO
        /// SERIALIZER learns sentinels *(⚠ that changes the on-disk scenario format — persistence blast
        /// radius)*, or <c>ExtractEntities</c> becomes resilient PER ENTITY so one bad row cannot kill the
        /// listing *(⭐ the containment fix, and the disproportionate part of the defect)*, or the
        /// un-initialised transform that carries the <c>Infinity</c> is fixed at the source. ⇒ ⭐ a design
        /// call, not a serialisation tweak — 📌 <c>DebugApiSafeFloatConverters.cs</c> still has ZERO
        /// application sites, and that remains a real finding.</para>
        /// </summary>
        /// <summary>Parses <c>"x,y,z"</c> (invariant culture) into a vector.</summary>
        private static bool TryVec3(string? text, out System.Numerics.Vector3 v)
        {
            v = default;
            var parts = text?.Split(',');
            if (parts is not { Length: 3 }) return false;
            var f = new float[3];
            for (int i = 0; i < 3; i++)
                if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f[i])) return false;
            v = new System.Numerics.Vector3(f[0], f[1], f[2]);
            return true;
        }

        // CE-3187 (R-2005): the shared options plus two deltas — the camelCase envelope ("ok", "data", "error") every client
        // reads, and nulls KEPT ("data": null) because clients index the key.
        private static readonly JsonSerializerOptions _jsonOptions = FdpJsonOptionsRegistry.Derive(o =>
        {
            o.PropertyNamingPolicy   = JsonNamingPolicy.CamelCase;
            o.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never;
        });

        /// <summary>⭐ How this process was started — reported by <c>GET /capabilities</c>. See its remarks.</summary>
        private readonly string _mode;

        /// <summary>⭐ Cluster mode only: supplies the MEASURED per-perspective capability matrix.</summary>
        private Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher? _dispatcher;

        public DebugApiHost(int port, MainThreadJobQueue jobQueue, Action shutdownCallback, string mode = "editor")
        {
            _port = port;
            _jobQueue = jobQueue;
            _shutdownCallback = shutdownCallback;
            _mode = mode;
        }

        /// <summary>
        /// ⭐⭐ Cluster mode: hands the host the dispatcher so <c>GET /capabilities</c> can report the
        /// per-perspective matrix it MEASURES. ⛔ Not needed in editor mode *(one context)*.
        /// </summary>
        public void AttachDispatcher(Hrot.Presentation.DebugApi.PerspectiveScopedDispatcher dispatcher)
            => _dispatcher = dispatcher;

        /// <summary>
        /// Supplies the service layer once the editor has finished initializing. Until this is
        /// called, capability endpoints return 503; <c>/status</c> and <c>/shutdown</c> still work.
        /// </summary>
        public void AttachService(DebugApiService service) => _service = service;

        /// <summary>Starts the HTTP listener and the background accept loop.</summary>
        public void Start()
        {
            BuildRoutes();
            _listener.Prefixes.Add($"http://localhost:{_port}/");
            _listener.Start();
            _ = Task.Run(AcceptLoopAsync);
        }

        // ── Route table ─────────────────────────────────────────────────────────

        private delegate Task<RouteResult> RouteHandler(RequestContext ctx);

        /// <param name="NeedsService">
        /// ⭐ <see langword="false"/> for a route that answers without the service layer, so the
        /// *"Debug API not ready"* 503 gate below does not apply to it. ⛔ Only <c>/shutdown</c> today.
        /// </param>
        /// <param name="AfterResponse">
        /// ⭐⭐ Runs AFTER the response has been written. ⛔ Exists for exactly one reason: <c>/shutdown</c>
        /// must answer <b>before</b> it tears the process down, and a handler that shut down first would kill
        /// the process with the client still waiting for its 200.
        /// </param>
        /// <summary>
        /// ⭐ CE-3329 P3 (D-E) — the routes that change the WORLD (or save it): refused with 409 while the cluster shows a recording. A
        /// rail asserts every one exists. ⚠ Not here: time, seek, selection, view, panels, assets, diagnostics — they change no world state.
        /// </summary>
        internal static readonly HashSet<(string Method, string Template)> WorldChangingRoutes = new()
        {
            ("POST", "/scenario/save"), ("POST", "/scenario/paste"), ("POST", "/entities/command"), ("POST", "/entities/spawn"), ("POST", "/entities/create-request"),
            ("POST", "/missions/{networkId}/task"), ("DELETE", "/missions/{networkId}/tasks"), ("POST", "/missions/{networkId}/run"),
            ("POST", "/entities/{networkId}/order"), ("DELETE", "/entities/{networkId}/order"),
            ("POST", "/entities/{networkId}/possess"), ("DELETE", "/entities/{networkId}/possess"), ("POST", "/entities/{networkId}/control"),
            ("POST", "/orders"), ("POST", "/orders/side-lock"), ("POST", "/entities/{networkId}/sector"),
            ("POST", "/entities/{networkId}/attribute"), ("POST", "/entities/{networkId}/component"), ("POST", "/entities/{networkId}/revive"), ("POST", "/objectives/{networkId}/control"), ("POST", "/entities/{networkId}/malfunction"), ("POST", "/incidents/insert"),
            ("POST", "/entities/{networkId}/ownership/transfer"), ("POST", "/entities/{networkId}/variable"),
            ("POST", "/entities/{networkId}/attach-blueprint"), ("POST", "/entities/{networkId}/detach-blueprint"),
            ("DELETE", "/entities/{networkId}"), ("POST", "/checkpoint"), ("POST", "/checkpoint/restore"),
        };

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3344</c> (R-3069) — <b>the CLUSTER routes</b>: those that change the cluster (a transition, play / stop / pause / step / time scale, the armed run mode, the run
        /// settings, opening or leaving a scenario, a replay or a review, a checkpoint, a recording kept or discarded) plus every <see cref="WorldChangingRoutes"/> entry. They answer <b>409</b>
        /// with the reason (<c>ClusterView.NotOperableReason</c>: <i>waiting for: Brain (CGF)</i>, Degraded, no master, this node not in sync) until <c>ClusterView.CanOperate</c> holds.
        /// ⛔ Open on purpose: every GET (status, diagnostics, roster, inventory, state), selection / view / panels / assets, and <c>POST /cluster/cancel</c> — a cancel must ALWAYS work.
        /// A rail asserts every one exists and that the exempt ones are not here.
        /// </summary>
        internal static readonly HashSet<(string Method, string Template)> ClusterGatedRoutes = new(WorldChangingRoutes)
        {
            ("POST", "/sim/play"), ("POST", "/sim/pause"), ("POST", "/sim/step"), ("POST", "/sim/run-to"), ("POST", "/sim/timescale"),
            ("POST", "/run-mode"), ("POST", "/run-settings"), ("POST", "/preview/enter"), ("POST", "/preview/exit"),
            ("POST", "/scenario/load/edit"), ("POST", "/scenario/load/live"), ("POST", "/scenario/new"), ("POST", "/scenario/check-unsaved"),
            ("POST", "/exercises/keep"), ("DELETE", "/exercises/{id}"),
            ("POST", "/exercises/{id}/archive"), ("POST", "/exercises/{id}/import"), ("DELETE", "/archive/{id}"),   // ⭐ CE-4330 ⑩
            ("POST", "/storage/jobs/{job}/cancel"), ("POST", "/storage/jobs/{job}/resume"), ("POST", "/session/close"),
            ("POST", "/replay"), ("POST", "/replay/seek"), ("POST", "/replay/advance-frames"), ("POST", "/review/seek"), ("POST", "/review"), ("POST", "/review/exit"),
            ("POST", "/replay/axis"), ("POST", "/replay/loop"),
            ("POST", "/cluster/transition"),
        };

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3345</c> (R-3073, <c>DESIGN_Cluster_Load_Phase.md</c> §11.5) — <b>the ways back to Idle are NEVER gated</b>: a cluster that is not ready, or is in its ERROR state, must still be leavable
        /// (CE-3344 gated <c>POST /replay/stop</c> and left HTTP no way out). The routes that LEAVE to Idle: <c>POST /replay/stop</c> (the explicit stop → Idle), <c>POST /sim/stop</c> (■ ends a run → Idle)
        /// and <c>POST /cluster/cancel</c> (a cancel always works); plus <c>POST /cluster/transition</c> when its body targets <c>Idle</c> — <see cref="IsWayBackToIdle"/>. ⛔ Not in <see cref="ClusterGatedRoutes"/>;
        /// a rail asserts every one exists. ⚠ The master stays the authority: a cluster in error accepts only a transition to Idle there too.
        /// </summary>
        internal static readonly HashSet<(string Method, string Template)> ClusterExitRoutes = new()
        {
            ("POST", "/replay/stop"), ("POST", "/sim/stop"), ("POST", "/cluster/cancel"),
        };

        /// <summary>⭐ CE-3345 — is this request a way back to Idle? A route of <see cref="ClusterExitRoutes"/>, or <c>POST /cluster/transition {target: Idle}</c> — the one body-dependent exit.</summary>
        internal static bool IsWayBackToIdle(string method, string template, JsonNode? body)
            => ClusterExitRoutes.Contains((method, template))
               || (method == "POST" && template == "/cluster/transition"
                   && Enum.TryParse<Fdp.Toolkit.Orchestration.ClusterState>(body?["target"]?.ToString(), ignoreCase: true, out var target)
                   && target == Fdp.Toolkit.Orchestration.ClusterState.Idle);

        /// <summary>⭐ N-8 — every registered route's (method, template), for the side rail.</summary>
        internal IEnumerable<(string Method, string Template)> RouteTemplates() { foreach (var r in _routes) yield return (r.Method, r.Template); }

        private sealed record RouteEntry(
            string Method,
            string Template,
            RouteHandler Handler,
            bool NeedsService = true,
            Action? AfterResponse = null);

        /// <param name="Fault">
        /// ⭐⭐ <c>CE-190</c> — where an unhandled exception actually happened. Set only on the 500 paths;
        /// see <see cref="DebugApiFault"/> for why the site travels in BOTH this field and the
        /// <see cref="Error"/> string.
        /// </param>
        private readonly record struct RouteResult(
            int Status, JsonNode? Data, string? Error, JsonNode? Hint = null, JsonNode? Fault = null, string? Text = null,
            Func<HttpListenerResponse, Task>? Stream = null);   // ⭐ CE-4679 — a route that writes its own response (server-sent events)

        private static RouteResult Ok(JsonNode? data) => new(200, data, null);

        /// <summary>⭐ CE-3289 — <c>POST /film/shot</c>: a pose, an eye and a target, or a unit to follow (§6ab's shot table).</summary>
        private static RouteResult DirectFilm(JsonNode? body)
        {
            // CE-11065 (unreal-ig H-5) - the fallback is in DEGREES like the value: it was returned unconverted, so a shot with no pitchDeg had -30 RAD (-1718.87 deg)
            static float Deg(JsonNode? n, float fallbackDeg) => (n is null ? fallbackDeg : n.GetValue<float>()) * MathF.PI / 180f;
            static System.Numerics.Vector3? V(JsonNode? n) => n is JsonArray { Count: 3 } a
                ? new System.Numerics.Vector3(a[0]!.GetValue<float>(), a[1]!.GetValue<float>(), a[2]!.GetValue<float>()) : null;
            try
            {
                Hrot.UI.Common.Map3D.FilmShot? shot;
                if (body?["follow"] is JsonNode follow)
                    shot = new Hrot.UI.Common.Map3D.FilmShot
                    {
                        Follow = follow.GetValue<int>(),
                        Distance = body["distance"]?.GetValue<float>() ?? 30f,
                        Yaw = Deg(body["yawDeg"], 0f),
                        Pitch = Deg(body["pitchDeg"], -20f),
                        Lift = body["lift"]?.GetValue<float>() ?? 1f,
                    };
                else if (V(body?["eye"]) is { } eye && V(body?["target"]) is { } target)
                    shot = Hrot.UI.Common.Map3D.FilmShot.Looking(eye, target)
                           ?? throw new ArgumentException("eye and target are the same point");
                else if (V(body?["lookAt"]) is { } lookAt)
                    shot = new Hrot.UI.Common.Map3D.FilmShot
                    {
                        Pose = new Fdp.Toolkit.Vis3D.CameraPose(lookAt, body!["distance"]?.GetValue<float>() ?? 100f,
                                                                Deg(body["yawDeg"], 0f), Deg(body["pitchDeg"], -30f)),
                    };
                else
                    return Fail(400, "a shot needs one of: {follow: networkId, distance?, yawDeg?, pitchDeg?, lift?} · {eye:[x,y,z], target:[x,y,z]} · {lookAt:[x,y,z], distance?, yawDeg?, pitchDeg?}");
                if (body?["fovDeg"] is JsonNode fov) shot = shot with { FovDeg = fov.GetValue<float>() };
                Hrot.UI.Common.Map3D.FilmStudio.Direct(shot);
                // ⭐ CE-4385 (handoff L-3) — twoD:true holds the shot on the 2-D map (its look-at the centre, its distance the scale), the film's own 2-D path
                Hrot.UI.Common.Map3D.FilmStudio.TwoD = body?["twoD"]?.GetValue<bool>() ?? false;
                return Ok(new JsonObject
                {
                    ["twoD"] = Hrot.UI.Common.Map3D.FilmStudio.TwoD,
                    ["follow"] = shot.Follow == 0 ? null : shot.Follow,
                    ["lookAt"] = shot.Pose is { } p ? new JsonArray(p.LookAt.X, p.LookAt.Y, p.LookAt.Z) : null,
                    ["distance"] = shot.Pose?.Distance ?? shot.Distance,
                    ["yawDeg"] = MathF.Round((shot.Pose?.Yaw ?? shot.Yaw) * 180f / MathF.PI, 2),
                    ["pitchDeg"] = MathF.Round((shot.Pose?.Pitch ?? shot.Pitch) * 180f / MathF.PI, 2),
                    ["fovDeg"] = shot.FovDeg,
                });
            }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException or ArgumentException)
            {
                return Fail(400, "bad shot: " + ex.Message);
            }
        }

        /// <summary>⭐ CE-4038 D-9 — <c>POST /film/shot {spec, t?}</c>: a take's shot evaluated in-process (<see cref="DebugApiService.EvaluateShot"/>).</summary>
        private async Task<RouteResult> DirectFilmSpec(JsonNode body)
        {
            var problems = new List<string>();
            var spec = Hrot.UI.Common.Map3D.Director.TakeJson.ParseShot(body["spec"]!.AsObject(), 1, problems);
            problems.RemoveAll(p => p.Contains("seconds must be positive"));
            if (problems.Count > 0) return Fail(400, "bad shot: " + string.Join("; ", problems));
            double t = Hrot.UI.Common.Map3D.Director.TakeJson.Double(body["t"]) ?? 0d;
            var shot = await _jobQueue.RunOnMainThread(() => Service().EvaluateShot(spec, t)).ConfigureAwait(false);
            if (shot is null) return Fail(404, "a unit the shot names is not here (GET /entities lists them)", DebugApiHints.Entity);
            // ⭐ CE-4268 — the shot's own layers (R-4060's per-shot set, the one a take's shot carries) through the pack's ONE override: `layers: {}` is the take's clean start (the scene rows only — no unit cards),
            //   `{on, off}` adds and removes by name. Held until DELETE /film/shot; never written to the user's settings.
            if (spec.Layers is { } layers)
            {
                if (_layerOverride is not { } layerOverride) return Fail(503, "This host has no film director, so a shot's layers cannot be applied (the editor and the Replay Browser have one).");
                var unknown = await _jobQueue.RunOnMainThread(() => { layerOverride.Apply(layers.On, layers.Off); return layerOverride.Unknown; }).ConfigureAwait(false);
                _shotLayersHeld = true;
                if (unknown.Count > 0) return Fail(400, $"no such layer: {string.Join(", ", unknown)} — GET /map/layers lists them", DebugApiHints.Panel);
            }
            Hrot.UI.Common.Map3D.FilmStudio.Direct(shot);
            return Ok(new JsonObject
            {
                ["follow"] = shot.Follow == 0 ? null : shot.Follow,
                ["lookAt"] = shot.Pose is { } p ? new JsonArray(p.LookAt.X, p.LookAt.Y, p.LookAt.Z) : null,
                ["distance"] = shot.Pose?.Distance ?? shot.Distance,
                ["yawDeg"] = MathF.Round((shot.Pose?.Yaw ?? shot.Yaw) * 180f / MathF.PI, 2),
                ["pitchDeg"] = MathF.Round((shot.Pose?.Pitch ?? shot.Pitch) * 180f / MathF.PI, 2),
                ["fovDeg"] = shot.FovDeg,
            });
        }

        /// <summary>
        /// ⭐ CE-3289 — <c>POST /film/capture</c>: waits for the map on screen to write the scene (30 s at most). ⭐ CE-11090 (ST-2) — <c>frames</c>: <c>map</c> (the node's own map,
        /// directly — the code path as it always was) · <c>auto</c> (the default: the linked client when one can film, else the map) · <c>client</c> (ALWAYS the linked client — refused
        /// with the reason when none can film). Not <c>map</c> ⇒ ONE <c>Still</c> job of one scene frame through the director pack's ONE sink (<see cref="DirectorCapture"/>); the answer
        /// names <c>framesTo</c>, so a fallback to the map is never silent.
        /// </summary>
        private async Task<RouteResult> CaptureFilmFrame(JsonNode? body)
        {
            var path = body?["path"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(path)) return Fail(400, "path is required (a .png file)");
            string? framesError = null;
            var frames = FramesOf(body?["frames"], ref framesError);
            if (framesError != null) return Fail(400, framesError);
            int width = body!["width"]?.GetValue<int>() ?? 1280, height = body["height"]?.GetValue<int>() ?? 720, supersample = body["supersample"]?.GetValue<int>() ?? 1;
            string framesTo = "HROT's map (frames: map)";
            if (frames != Hrot.Common.Infrastructure.FilmFrames.Map)
            {
                var cap = _capture;
                var choice = cap == null ? null : await _jobQueue.RunOnMainThread(() => cap.Choose(frames)).ConfigureAwait(false);
                if (choice is { Client: not null } || (frames == Hrot.Common.Infrastructure.FilmFrames.Client && cap != null))
                    return await CaptureThroughSink(cap!, path, width, height, supersample, frames).ConfigureAwait(false);
                if (frames == Hrot.Common.Infrastructure.FilmFrames.Client)
                    return Fail(400, "frames: client — this host has no frame sink (it has no film director, or it is headless), so no linked client can film");
                framesTo = choice?.Route ?? "HROT's map";   // auto, and no client that can film: the map, as today — and it says so
            }
            var request = new Hrot.UI.Common.Map3D.FilmCaptureRequest(path, width, height, supersample);
            var capture = Hrot.UI.Common.Map3D.FilmStudio.Capture(request);
            if (await Task.WhenAny(capture, Task.Delay(TimeSpan.FromSeconds(30))).ConfigureAwait(false) != capture)
                return Fail(504, "no map drew a frame within 30 s — is a window open (a headless runner has none: run under Xvfb), and the map visible?");
            try
            {
                var frame = await capture.ConfigureAwait(false);
                return Ok(new JsonObject { ["path"] = frame.Path, ["width"] = frame.Width, ["height"] = frame.Height, ["simTime"] = frame.SimTime, ["framesTo"] = framesTo });
            }
            catch (Exception ex)
            {
                return Fail(400, "capture failed: " + ex.Message);
            }
        }

        /// <summary>How long a capture through the sink waits for its frame (a linked client may load before it renders).</summary>
        private const double CaptureThroughSinkSeconds = 60d;

        /// <summary>⭐ CE-11090 (ST-2 / ST-3) — the capture as ONE still job through the pack's sink: Begin and Frame on the main thread, the wait off it, End on it again.</summary>
        private async Task<RouteResult> CaptureThroughSink(Hrot.UI.Common.Map3D.Director.DirectorCapture cap, string path, int width, int height, int supersample,
                                                           Hrot.Common.Infrastructure.FilmFrames frames)
        {
            var (run, refusal) = await _jobQueue.RunOnMainThread(() => cap.Start(path, width, height, supersample, frames)).ConfigureAwait(false);
            if (run == null) return Fail(409, refusal!);
            string? failure = null;
            var frame = run.Frame;
            if (await Task.WhenAny(frame, Task.Delay(TimeSpan.FromSeconds(CaptureThroughSinkSeconds))).ConfigureAwait(false) != frame)
                failure = $"no frame was written within {CaptureThroughSinkSeconds:0} s — is a map drawn (a headless runner has none: run under Xvfb), and the linked client rendering?";
            else if (frame.IsFaulted) failure = frame.Exception!.GetBaseException().Message;
            var end = await _jobQueue.RunOnMainThread(() => run.End(failure == null ? Hrot.Common.Infrastructure.FilmJobOutcome.Ok
                : new Hrot.Common.Infrastructure.FilmJobOutcome(Hrot.Common.Infrastructure.FilmJobEnd.Failed, failure))).ConfigureAwait(false);
            await Task.WhenAny(end, Task.Delay(TimeSpan.FromSeconds(30))).ConfigureAwait(false);   // the client is told the job ended (a dead one does not hold the answer)
            if (failure != null)
                return run.Begin.IsFaulted ? Fail(400, "capture refused: " + failure) : Fail(failure.StartsWith("no frame", StringComparison.Ordinal) ? 504 : 400, "capture failed: " + failure);
            return Ok(new JsonObject { ["path"] = run.Path, ["width"] = width, ["height"] = height, ["simTime"] = run.SimTime, ["framesTo"] = run.Route });
        }

        /// <summary>
        /// ⭐⭐ <c>CE-107</c> — a SUCCESS that still carries advice. ⛔ Not an error: the request was served,
        /// but the caller may not have got what they meant *(a filter that was silently ignored, a default
        /// that is wrong for this host)*. ⚠ Leniency is right for a diagnostic endpoint; going SILENT about
        /// it is not.
        /// </summary>
        private static RouteResult OkWithHint(JsonNode? data, string why)
            => new(200, data, null, new JsonObject { ["why"] = why });

        /// <summary>
        /// Fails a request, optionally attaching the machine-readable pointer for
        /// <paramref name="hintCategory"/> (<c>MX8</c>). ⭐ Pass a category wherever the caller could
        /// have got the input right by asking the API first — a bad condition, an unknown entity, an
        /// unregistered component. ⛔ Never hand-write a <c>seeEndpoint</c> here; the map owns them.
        /// </summary>
        private static RouteResult Fail(int status, string error, string? hintCategory = null)
            => new(status, null, error, DebugApiHints.For(hintCategory));

        /// <summary>
        /// ⭐⭐ <c>CE-190</c> — <see cref="Fail"/> for a route that CAUGHT an exception: same envelope, plus
        /// the throw site in <c>fault</c>.
        /// </summary>
        /// <remarks>
        /// ⛔ The <paramref name="error"/> string stays the caller's own sentence — a route that has built a
        /// better explanation than the raw exception (<i>"the mission verb threw before it acknowledged"</i>)
        /// must keep it. ⭐ This only adds the location the sentence could never carry.
        /// </remarks>
        private static RouteResult FailFault(int status, string error, Exception ex, string? hintCategory = null)
            => new(status, null, error, DebugApiHints.For(hintCategory), DebugApiFault.Describe(ex));

        /// <summary>
        /// ⭐⭐ The status classification the AUTHORING routes share *(Group W)*, in one place so six
        /// handlers cannot disagree about what a given refusal MEANS.
        /// </summary>
        /// <remarks>
        /// ⭐ Three distinct causes, three codes — 📌 the <c>/perspective</c> lesson: collapsing them makes
        /// a wiring defect look like a bad request.
        /// <list type="bullet">
        ///   <item><b>503</b> — the host wires no asset shell / no create path. A COMPOSITION defect; the
        ///   caller could not have avoided it.</item>
        ///   <item><b>404</b> — the asset is not open, or the id names nothing. An addressing mistake the
        ///   caller fixes by opening the asset or re-reading the graph.</item>
        ///   <item><b>400</b> — the body is malformed, or the EDITOR ITSELF refused the edit *(an invalid
        ///   wire, an unknown node kind, a value the pin cannot hold)*. ⚠ A refusal by the validator is a
        ///   legitimate answer, ⛔ not a server error.</item>
        /// </list>
        /// </remarks>
        private static RouteResult AuthoringResult(JsonNode? result, string? error, string? hintCategory)
        {
            if (error == null) return Ok(result);

            if (error.StartsWith("No AI-asset shell", StringComparison.Ordinal)
             || error.StartsWith("This host wires no", StringComparison.Ordinal))
                return Fail(503, error, hintCategory);

            if (error.StartsWith("No OPEN document", StringComparison.Ordinal)
             || error.Contains("is not a pin in this graph", StringComparison.Ordinal)
             || error.StartsWith("Not in this graph", StringComparison.Ordinal))
                return Fail(404, error, hintCategory);

            return Fail(400, error, hintCategory);
        }

        /// <summary>CE-276 — map an ownership endpoint's (result, error) to an HTTP result: 503 when the host
        /// wires no NED transport, 404 when the entity is unknown (both null), 400 on a bad request, else 200.</summary>
        private static RouteResult OwnershipResult(JsonNode? result, string? error, int id)
        {
            if (error == null)
                return result is null
                    ? Fail(404, $"Entity {id} not found. List entities with GET /entities.", DebugApiHints.Entity)
                    : Ok(result);
            if (error.StartsWith("This host wires no", StringComparison.Ordinal))
                return Fail(503, error);
            return Fail(400, error);
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The route table, without binding a port or booting anything</b> — <c>HN-030</c>'s enabling
        /// seam, and the reason generation is cheap.
        ///
        /// <para>📐 <see cref="BuildRoutes"/> only CREATES closures; nothing in it touches the service, the
        /// world or the listener. ⇒ ⭐ a throwaway host can enumerate the complete table in-process, which is
        /// what both <c>EveryRouteIsDocumentedTests</c> and <c>--mode dump-api</c> need. ⛔ Neither has to run
        /// an editor to ask what the API looks like.</para>
        /// </summary>
        public static IReadOnlyList<(string Method, string Template)> EnumerateRouteTemplates()
        {
            var probe = new DebugApiHost(0, new MainThreadJobQueue(), static () => { });
            probe.BuildRoutes();
            return probe._routes.Select(r => (r.Method, r.Template)).ToList();
        }

        /// <summary>
        /// ⭐⭐⭐ <b>The manifest as a JSON string, for <c>--mode dump-api</c></b> — the artefact
        /// what the route table IS, with no world started (GET /help's text is <see cref="HelpText"/>).
        ///
        /// <para>⭐ The DESCRIPTION half *(endpoints + their <see cref="RouteDoc"/>s)* is all the generator
        /// reads, and it is host-independent. ⚠ The AVAILABILITY half is deliberately reported as
        /// <c>"dump"</c> mode with every editor cell <see langword="true"/>: a dump is not a running host and
        /// must not be mistaken for one. ⛔ Ask a LIVE <c>GET /capabilities</c> for what a host can actually
        /// do.</para>
        /// </summary>
        public static string DumpManifestJson()
        {
            var caps = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var key in new[]
                     {
                         Hrot.Presentation.DebugApi.DebugCapabilities.WorldRead,
                         Hrot.Presentation.DebugApi.DebugCapabilities.EntityMap,
                         Hrot.Presentation.DebugApi.DebugCapabilities.TimeDrive,
                         Hrot.Presentation.DebugApi.DebugCapabilities.Panels,
                         Hrot.Presentation.DebugApi.DebugCapabilities.GizmoFrame,
                         Hrot.Presentation.DebugApi.DebugCapabilities.Preview,
                         Hrot.Presentation.DebugApi.DebugCapabilities.EditorAuthoring,
                         Hrot.Presentation.DebugApi.DebugCapabilities.ScenarioLoad,
                     })
                caps[key] = true;

            var manifest = CapabilityManifest.Build(
                EnumerateRouteTemplates(), "dump", dispatcher: null, editorCapabilities: caps);

            // ⚠ JsonSerializer.Serialize, NOT node.ToJsonString(options). 📐 Measured: passing a fresh
            //   JsonSerializerOptions to ToJsonString marks it read-only WITHOUT attaching the default
            //   reflection-based TypeInfoResolver, and the write then throws
            //   "JsonSerializerOptions instance must specify a TypeInfoResolver". ⭐ Going through
            //   JsonSerializer attaches it. 📌 Which is why the HTTP path, which serializes the same nodes
            //   through JsonSerializer, never hit this.
            return JsonSerializer.Serialize(manifest, FdpJsonOptionsRegistry.Indented);
        }

        /// <summary>⭐ CE-4525 — the agent guide (<see cref="AgentGuide"/>) over the full route table; <paramref name="available"/> marks what a
        /// host cannot serve now (null: <c>--help-api</c>, no host).</summary>
        public static string HelpText(Func<string, bool?>? available) => AgentGuide.Render(EnumerateRouteTemplates(), available, HelpAppendix());

        /// <summary>Sections other owners render into the guide: ⭐ CE-4586 — the environment variables, from the one table (<c>Fdp.Core.EnvVars</c>).</summary>
        internal static IEnumerable<string> HelpAppendix() => new[] { Fdp.Core.EnvVars.RenderHelp() };

        /// <summary>⭐ The editor's capability cells: one node, every editor capability wired (the same set <c>GET /capabilities</c> reports).</summary>
        private static Dictionary<string, bool> EditorCapabilities() => new(StringComparer.Ordinal)
        {
            [Hrot.Presentation.DebugApi.DebugCapabilities.WorldRead]        = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.EntityMap]        = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.TimeDrive]        = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.Panels]           = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.GizmoFrame]       = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.Preview]          = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.EditorAuthoring]  = true,
            // ⭐ HN-029: the editor is a ONE-NODE cluster and its own ClusterMaster reads the bus the composition root hands over
            [Hrot.Presentation.DebugApi.DebugCapabilities.ScenarioLoad]     = true,
            // ⭐ CE-4002: the editor runs the ONE OrchestratorCore in-process (R-215) — the master's roster and the cancel bus
            [Hrot.Presentation.DebugApi.DebugCapabilities.ClusterRoster]    = true,
            [Hrot.Presentation.DebugApi.DebugCapabilities.ClusterCancel]    = true,
        };

        /// <summary>⭐ CE-4525 — can THIS host serve <paramref name="capability"/> now: the current perspective's measured cell on a cluster, the
        /// editor's cells otherwise; null when the key is not measured (unmarked in the guide).</summary>
        private bool? Available(string capability)
        {
            if (_dispatcher is { } d)
                return d.CurrentPerspective is { } p && d.Matrix().TryGetValue(p, out var row) && row.TryGetValue(capability, out var on) ? on : null;
            return EditorCapabilities().TryGetValue(capability, out var e) ? e : null;
        }

        private void BuildRoutes()
        {
            // Group A — status
            _routes.Add(new("GET", "/status", _ => RunMain(s => s.GetStatus())));
            // ⭐ N-15 ② / P-6 (CE-4477) — the world's content hash (every live entity and every unmanaged component's bytes): two runs that took
            //   the same steps with the same edits agree on it exactly when their state is identical (the threads-independence gate)
            _routes.Add(new("GET", "/world/hash", ctx => RunMain(s => s.GetWorldHash(ctx.Query("byType") is "1" or "true", ctx.Query("rows"), ctx.Query("bytes") is "1" or "true"))));
            // ⭐ CE-1145 — the map view's frame rate and camera (a process-wide snapshot, no main-thread hop)
            _routes.Add(new("GET", "/diagnostics/render", _ => Task.FromResult(Ok(Hrot.UI.Common.Map3D.RenderTelemetry.ToJson()))));
            // ⭐ CE-3289 (docs/DESIGN_Map_3D_Mode.md §6ab) — filming: hold the map's camera on a shot, capture the scene alone as a PNG.
            //   The mailbox is process-wide (no main-thread hop); the map that the window draws serves the capture in its own update.
            _routes.Add(new("POST",   "/film/shot",    ctx => ctx.Body?["spec"] is JsonObject ? DirectFilmSpec(ctx.Body) : Task.FromResult(DirectFilm(ctx.Body))));
            _routes.Add(new("DELETE", "/film/shot",    async _ =>
            {
                Hrot.UI.Common.Map3D.FilmStudio.Release();
                // ⭐ CE-4268 — and the layers THIS shot set (never a take's: only what /film/shot {spec:{layers}} applied)
                if (_shotLayersHeld && _layerOverride is { } lo) { _shotLayersHeld = false; await _jobQueue.RunOnMainThread(() => { lo.Clear(); return 0; }).ConfigureAwait(false); }
                return Ok(new JsonObject { ["released"] = true });
            }));
            _routes.Add(new("POST",   "/film/capture", ctx => CaptureFilmFrame(ctx.Body)));
            // ⭐ CE-4038 (docs/DESIGN_Film_Director.md §4) — the film director, the map's layers and the sound (DebugApiHost.Director.cs)
            BuildDirectorRoutes();

            // ⭐⭐ /shutdown IS A ROUTE. 📌 It used to be handled inline before route dispatch, which made it
            //    invisible to GET /capabilities — a real endpoint the manifest did not list, in the very
            //    surface whose whole claim is "enumerated from the live route table, so it cannot drift".
            // ⭐ Two flags carry what the inline path was really doing: it answers with no service attached,
            //    and it tears the process down only AFTER the 200 has been written.
            _routes.Add(new("POST", "/shutdown", _ => Task.FromResult(Ok(null)),
                NeedsService:   false,
                AfterResponse:  () => _shutdownCallback?.Invoke()));

            // ⭐⭐⭐ GET /capabilities — D4's teaching surface. 📄 Architect_Question_54 § Manifest scope.
            // ⛔ The DESCRIPTION is enumerated from `_routes` itself, so it cannot drift from the code; the
            //    AVAILABILITY matrix is measured from wired dependencies. ⚠ Registered here but evaluated
            //    per request, so it always describes the COMPLETE table (including routes added below).
            _routes.Add(new("GET", "/capabilities", _ => Task.FromResult(Ok(
                CapabilityManifest.Build(
                    _routes.Select(r => (r.Method, r.Template)),
                    _mode,
                    _dispatcher,
                    // ⭐ Editor mode: one context, and every cell is measured from the service being
                    //   constructible with those deps at all.
                    _dispatcher is null ? EditorCapabilities() : null)))));

            // ⭐ CE-4585 (B-5) — what this process runs with and where each switch came from (PerformanceStatus — the one source)
            _routes.Add(new("GET", "/performance", _ => Task.FromResult(Ok(Fdp.Core.Jobs.PerformanceStatus.Report())), NeedsService: false));

            // ⭐⭐ CE-4525 (H-3) — GET /help: the agent guide, prose + every route rendered from the route docs, each marked when THIS host
            //   cannot serve it now. Plain text (markdown), not the JSON envelope: it is read, not parsed.
            _routes.Add(new("GET", "/help", _ => Task.FromResult(new RouteResult(200, null, null, Text: HelpText(Available))), NeedsService: false));

            // Group B — entities (with optional ?component= and ?near= filters)
            _routes.Add(new("GET", "/entities", ctx =>
            {
                var comp = ctx.Query("component");
                var near = ctx.Query("near");
                return RunMain(s => s.ListEntities(comp, near));
            }));
            _routes.Add(new("GET", "/entities/{networkId}", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().DumpEntity(id)).ConfigureAwait(false);
                return node is null
                    ? Fail(404, $"Entity {id} not found. List entities with GET /entities.", DebugApiHints.Entity)
                    : Ok(node);
            }));

            // Group C — event history (retrieval + DTO mapping are thread-safe → no marshalling)
            _routes.Add(new("GET", "/events", ctx =>
            {
                var bus   = ctx.Query("bus") ?? "world";
                var type  = ctx.Query("type");
                uint.TryParse(ctx.Query("since"), out var since);
                int max   = int.TryParse(ctx.Query("max"), out var m) ? m : DebugApiService.DefaultMaxEvents;
                return Task.FromResult(Ok(Service().GetEvents(bus, type, since, max)));
            }));

            // Group J — Logs (off-thread: sinks are lock-guarded, no RunMain needed)
            _routes.Add(new("GET", "/logs", ctx =>
            {
                var level  = ctx.Query("level");
                var logger = ctx.Query("logger");
                var since  = ctx.Query("since");
                int max    = int.TryParse(ctx.Query("max"), out var m) ? m : DebugApiService.DefaultMaxLogs;

                var logs = Service().GetLogs(level, logger, since, max);

                // ⭐⭐⭐ CE-107 — SAY WHAT WAS UNDERSTOOD. 📐 Measured `2026-08-28`: a call written as
                //    `/logs?limit=400` returned the WHOLE unfiltered ring — `limit` is not a parameter (it is
                //    `max`) and nothing said so — and on a cluster that ring is ~90% time-sync Trace chatter.
                //    ⇒ 🔴 the answer looked plausible and was to a different question; it produced a
                //    fabricated root cause before anyone noticed. ⛔ Still lenient (no 400): the fix is
                //    TELLING the caller, not refusing them.
                var unknown = ctx.QueryKeys
                    .Where(k => k is not ("level" or "logger" or "since" or "max"))
                    .ToArray();

                var advice = new List<string>();
                if (unknown.Length > 0)
                    advice.Add($"ignored unknown query key(s) [{string.Join(", ", unknown)}] — "
                             + "this endpoint reads level, logger, since, max");
                if (!string.IsNullOrWhiteSpace(level)
                 && !Enum.TryParse<Fdp.Core.Logging.LogSeverity>(level, ignoreCase: true, out _))
                    advice.Add($"level '{level}' is not a severity — the level filter was NOT applied "
                             + "(Trace|Debug|Info|Warning|Error|Critical)");
                if (string.IsNullOrWhiteSpace(level))
                    advice.Add("no level filter: on a cluster this ring is dominated by Trace-level "
                             + "time-sync entries — pass level=Info to see application logs");

                return Task.FromResult(advice.Count == 0
                    ? Ok(logs)
                    : OkWithHint(logs, string.Join("; ", advice)));
            }));

            // Group D — sim / preview / time
            _routes.Add(new("GET",  "/sim/state",     _   => RunMain(s => s.GetSimState())));
            _routes.Add(new("POST", "/sim/play",      _   => RunMain(s => s.Play())));
            // ⭐⭐ CE-4097 part two (AQ108 D22) — ■ = the toolbar's ■ (ONE ITimeTransportFacade.Stop), and the armed run mode, both explicit: /sim/play and /sim/step never follow it.
            _routes.Add(new("POST", "/sim/stop",      _   => RunMainResult(s => { var (r, e, h, st) = s.Stop(); return e is null ? Ok(r) : Fail(st, e, h); })));
            // ⭐ CE-3411 (AQ108 §0 R1′) — a switch out of Edit LOADS (Live) or opens a recording (AAR): the same unsaved check round the load routes run (discardUnsaved skips it), and the door decides at once with HTTP's refusing asker
            _routes.Add(new("POST", "/run-mode",      async ctx =>
            {
                var armed = ctx.Body?["armed"] is JsonValue av && av.TryGetValue(out string? w) ? w : null;
                DebugApiService.HttpUnsavedGate? gate = null;
                if (string.Equals(armed, "live", StringComparison.OrdinalIgnoreCase) || string.Equals(armed, "aar", StringComparison.OrdinalIgnoreCase))
                {
                    var (failure, g) = await ResolveUnsavedGateAsync(ctx, null, Fdp.Toolkit.Orchestration.ClusterState.OperatingLive).ConfigureAwait(false);
                    if (failure is not null) return failure.Value;
                    gate = g;
                }
                // ⭐ behaviors' NOTE_Behaviors_To_Backend_Editor_Live_Load_Rejected (📐 measured 2026-11-09): from Edit, arming Live STARTS the live load,
                //   which parks ~0.1 s for its staging (L8); the route answered at once, so a caller's next load landed while it was parked and was REJECTED
                //   (one parked transition at most, §7.2c). ⇒ a switch that loads is awaited here, like the load routes' waitForReady — the answer means "loaded".
                bool loads = string.Equals(armed, "live", StringComparison.OrdinalIgnoreCase)
                             && await _jobQueue.RunOnMainThread(() => Service().InEdit()).ConfigureAwait(false);
                var set = await RunMainResult(s => { var (r, e, h, st) = s.SetRunMode(ctx.Body, gate); return e is null ? Ok(r) : Fail(st, e, h); }).ConfigureAwait(false);
                if (!loads || set.Status != 200) return set;
                // ⚠ a switch that only ARMS (no scenario open, a host whose door does not load) leaves the cluster in Edit: give the load 2 s to start
                //   (📐 it started ~10 ms after the arm live), and wait for Live only once the cluster has left Edit.
                var sw = Stopwatch.StartNew();
                while (await _jobQueue.RunOnMainThread(() => Service().PollClusterStateIs(Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit)).ConfigureAwait(false))
                {
                    if (sw.Elapsed.TotalSeconds > 2) return set;
                    await Task.Delay(20).ConfigureAwait(false);
                }
                var wait = new Hrot.UI.Common.Map3D.Director.LoadWait();
                string? why;
                do
                {
                    if (await _jobQueue.RunOnMainThread(() => Service().PollClusterStateIs(Fdp.Toolkit.Orchestration.ClusterState.OperatingLive)).ConfigureAwait(false))
                        return set;
                    await Task.Delay(50).ConfigureAwait(false);
                    var (progress, count) = await LoadSignalAsync().ConfigureAwait(false);
                    why = wait.GiveUp(sw.Elapsed.TotalSeconds, progress, count);
                } while (why == null);
                return Fail(504, $"Live was armed, but the live load it started did not reach OperatingLive: {why}.");
            }));
            // ⭐⭐⭐ CE-104 — THE PAUSE ACK MEANS *APPLIED*, NOT *ACCEPTED*.
            //
            // 📐 Measured `2026-08-28` on --mode all: pause answered ok:true and the very next /status still
            //    read isPaused:false, with the clock running a FURTHER ~0.2 s before the flag flipped. ⛔ That
            //    is not a bug in the pause — a cluster-wide pause is a FUTURE BARRIER, so every node stops at
            //    the same simTime rather than whenever its own frame lands (see MasterSyncController's
            //    BarrierPending state). ⚠ The defect is that the CALLER could not tell "queued" from "done",
            //    which is the silent-success family this API keeps producing.
            //
            // ⭐⭐ Same shape as /sim/step's gate and for the same stated reason (Q54-2: issue where the user
            //    is, confirm where the truth is): the wait cannot live inside Pause() — the drain runs on the
            //    main thread — so it lives here on the HTTP thread and polls across frames.
            // ⭐ CE-4316 — Run to …: answers at once (the run goes on across frames, one ACK-gated step each); GET /sim/state's runTo says when it stopped.
            _routes.Add(new("POST", "/sim/run-to",    ctx =>
            {
                double? seconds = ctx.Body?["seconds"]?.GetValue<double>();
                string? condition = Fdp.Core.Serialization.Converters.JsonTextConverter.TextOf(ctx.Body?["condition"]);   // an object, or a string holding one
                bool cancel = ctx.Body?["cancel"]?.GetValue<bool>() ?? false;
                float? step = ctx.Body?["step"] is { } st ? (float)st.GetValue<double>() : null;
                return RunMainResult(s =>
                {
                    try { return Ok(s.RunTo(seconds, condition, cancel, step)); }
                    catch (ArgumentException ex) { return Fail(400, ex.Message); }
                    catch (InvalidOperationException ex) { return Fail(409, ex.Message); }
                });
            }));
            _routes.Add(new("POST", "/sim/pause",     async _ =>
            {
                var issued = await RunMain(s => s.Pause()).ConfigureAwait(false);
                if (issued.Status != 200) return issued;

                var settled = await AwaitPausedAsync().ConfigureAwait(false);
                return settled ?? issued;
            }));
            // ⭐⭐⭐ THE ACK-GATED STEP. 📄 DESIGN_Headless_Testability.md §6b/§6c · Architect_Question_54 Q54-2.
            //
            // ⛔⛔ A step is ASYNCHRONOUS under the hood: `Step()` publishes a StepTimeIntent, the master
            //    fans out AdvanceFrameIntent, and the tick is complete only when every roster node has
            //    published FrameStepCompletedEvent. ⇒ 🔴 returning as soon as the intent is published lets
            //    the next read observe a HALF-STEPPED cluster — "a golden of a race" (§6c).
            //
            // ⭐⭐ So this route returns only when the step has LANDED — the master is not mid-barrier AND the
            //    clock has moved. ⛔ NOT a sleep and NOT a fixed settle: those are what §6c names as the thing
            //    to replace. ⚠ And NOT the ACK flag alone: 📐 measured, that flag reads `false` before the
            //    master has even begun, so waiting on it confirmed nothing (see AwaitStepLandedAsync).
            //
            // ⚠⚠ The wait CANNOT live inside `Step()` — see DebugApiService.IsAwaitingStepAcks: the drain
            //    runs on the main thread, so blocking a main-thread job would deadlock the loop that clears
            //    the flag. ⭐ Here we are on the HTTP thread and can await across frames, which keeps the
            //    design's return contract while being executable.
            _routes.Add(new("POST", "/sim/step",      async ctx =>
            {
                int count = ctx.Body?["count"]?.GetValue<int>() ?? 1;
                if (count < 1) count = 1;
                // ⭐ CE-4038 — `dt` sizes each step (the film director's 20 / 15 Hz fallback, DESIGN_Film_Director.md D-1);
                //    the master honours a StepTimeIntent's delta as sent. ⛔ Not above 0.1 s: movers and rounds are tuned near 1/60.
                float? dt = ctx.Body?["dt"]?.GetValue<float>();
                if (dt is { } d && !(d > 0f && d <= 0.1f))
                    return Fail(400, $"dt must be in (0, 0.1] seconds; got {d}.");

                // ⭐⭐⭐ CE-105 — ONE STEP PER FRAME, GATED EACH TIME. ⛔ `count` used to be looped INSIDE the
                //    single main-thread job (`Service().Step(count)` → N × `_time.Step()`), which cannot work on
                //    a lockstep cluster: 📐 measured `2026-08-28` on --mode all, `count:120` advanced simTime by
                //    **0.0167 s — exactly ONE 1/60 frame** — and still answered ok:true. The master retires at
                //    most one step per frame *(it must not run ahead of its slaves)*, so the other 119 hit
                //    `MaxQueuedSteps` and were dropped with warnings nobody reads.
                //    ⭐⭐ The gate for ONE step already existed; the loop simply has to live OUTSIDE it, here on
                //      the HTTP thread where we can await across frames. ⇒ N steps = N gated frames.
                //    ⚠ Deliberately NOT a host-type gate: the editor's standalone master has an empty roster so
                //      `AwaitStepLandedAsync` returns as soon as its clock moves. Same code, both hosts.
                RouteResult issued = default!;

                for (int i = 0; i < count; i++)
                {
                    // ⭐⭐ The pre-step clock is the gate's PROGRESS ANCHOR — read BEFORE issuing, on the main
                    //    thread, so it cannot already include the step. 📄 See AwaitStepLandedAsync: the ACK
                    //    flag alone cannot tell "drained" from "not begun", and in --mode all it is reliably
                    //    the latter. ⚠ Re-read per iteration: step i+1's anchor is step i's result.
                    double? before = await _jobQueue.RunOnMainThread(() => Service().TotalTimeOrNull())
                                                    .ConfigureAwait(false);

                    bool editBefore = await _jobQueue.RunOnMainThread(() => Service().InEdit()).ConfigureAwait(false);
                    issued = await RunMain(s => s.Step(1, dt)).ConfigureAwait(false);
                    if (issued.Status != 200) return issued;

                    // ⭐⭐ CE-3077 — from EDIT the first step only ENTERS PREVIEW, paused, and does not tick: that is the editor's
                    //    Step button (the time facade's Step — "step from edit = preview, paused at t=0"). ⛔ This route
                    //    promises TICKS, so the gate below waited 20 s for a clock that could not move and answered 504 —
                    //    measured on every editor system rail that steps after an edit load (8 reds), and the runbook's
                    //    "the editor ignores /sim/step until it has been PLAYED once" trap was this. ⇒ the transition into
                    //    preview is not the tick: issue the tick now. ⛔ The button's meaning is unchanged (not this route).
                    // ⭐ CE-3329 row 21 (one facade) — the dry run is the CLUSTER's transition now (a commit round, not a local
                    //   switch): wait for the cluster to run it — the publishing routes' waitForReady contract — then tick.
                    if (editBefore)
                    {
                        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(20);
                        while (await _jobQueue.RunOnMainThread(() => Service().InPreviewOrNull()).ConfigureAwait(false) != true)
                        {
                            if (DateTime.UtcNow > deadline)
                                return Fail(504, "the dry run did not start within 20 s (the cluster stayed in edit)");
                            await Task.Delay(10).ConfigureAwait(false);
                        }
                        before = await _jobQueue.RunOnMainThread(() => Service().TotalTimeOrNull()).ConfigureAwait(false);
                        issued = await RunMain(s => s.Step(1, dt)).ConfigureAwait(false);
                        if (issued.Status != 200) return issued;
                    }

                    var settled = await AwaitStepLandedAsync(before).ConfigureAwait(false);
                    if (settled is { } failure) return failure;
                }

                // ⚠⚠ THE PAYLOAD IS THE ISSUING JOB'S STATE, deliberately — ⛔ NOT a second
                //    `GetSimState()` read after the gate. 📐 Measured `2026-08-24`: adding that extra
                //    main-thread round trip reddened `DeterminismRails.A_reload_*`, because
                //    `POST /scenario/load`'s readiness check is LEVEL-triggered on `OperatingEdit` and a
                //    RELOAD can satisfy it before the new world exists (filed as a finding). ⇒ ⭐ the gate
                //    itself is what the design asks for; a second read buys nothing and perturbs the very
                //    timing that exposes an unrelated defect.
                return issued;
            }));
            _routes.Add(new("POST", "/sim/timescale", ctx =>
            {
                var scale = ctx.Body?["scale"]?.GetValue<float>() ?? 1f;
                return RunMain(s => s.SetTimeScale(scale));
            }));
            // ⭐⭐⭐ R-3052…R-3055 — the cluster's dry run, through the master on every host (the editor is a one-node cluster).
            _routes.Add(new("POST", "/preview/enter", ctx =>
            {
                bool startPaused = ctx.Body?["startPaused"]?.GetValue<bool>() ?? false;
                // ⭐ CE-4326 (Presets §9a) — a Preview WITH a run setup, applied in place on every node: {args} and/or {variant: n}, or {preset: name} of the open scenario
                string? presetArgs = ctx.Body?["args"] is System.Text.Json.Nodes.JsonObject argsObj ? argsObj.ToJsonString() : null;
                if (ctx.Body?["variant"] is System.Text.Json.Nodes.JsonValue vv && vv.TryGetValue<int>(out int vn))
                {
                    var o = presetArgs is null ? new System.Text.Json.Nodes.JsonObject() : (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(presetArgs)!;
                    o[Fdp.Toolkit.Scenario.ScenarioVariants.ArgName] = vn;
                    presetArgs = o.ToJsonString();
                }
                if (ctx.Body?["preset"] is System.Text.Json.Nodes.JsonValue pn && pn.TryGetValue<string>(out var presetName) && !string.IsNullOrWhiteSpace(presetName))
                {
                    if (presetArgs is not null) return Task.FromResult(Fail(400, "send either preset or args / variant, not both.", DebugApiHints.Scenario));
                    return PresetPreview(ctx, startPaused, presetName);
                }
                return PublishAndAwait(ctx, s => s.EnterPreview(startPaused, presetArgs), Fdp.Toolkit.Orchestration.ClusterState.OperatingPreview);
            }));
            _routes.Add(new("POST", "/preview/exit", ctx =>
                PublishAndAwait(ctx, s => s.ExitPreview(), Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit)));

            // Group E — scenarios
            _routes.Add(new("GET",  "/scenarios", _ => RunMain(s => s.ListScenarios())));
            // ⭐⭐⭐ TWO LOAD MODES, BOTH CLUSTER-WIDE (HN-029). 📄 MCP_Integration.md § Group U.
            //
            // 🔒 User, 2026-08-24: "scenario/load is wrong abstraction. there are 2 load modes — live and
            //    edit … both should be cluster wide. editor is not special, also uses 2pc for its single
            //    process."
            //
            // ⛔⛔ THERE IS NO MODE-LESS `/scenario/load` — 🔒 user, `2026-08-24`: *"there should be no
            //    alias."* ⭐ A caller must say which of the two loads it means; the batch that introduced
            //    these endpoints kept an alias for one revision and the 14 harness call sites were migrated
            //    to `load/edit` explicitly instead. ⚠ An old client calling `/scenario/load` now gets a clean
            //    404, which is the honest answer — ⛔ better than silently choosing a mode for it.
            _routes.Add(new("POST", "/scenario/load/edit", ctx => HandleScenarioLoad(ctx, Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit)));
            // ⭐ CE-4099 (AQ108 §4c A7) — the scenario's autosave: {exists, at, stale, recoverable, reason}. A query, not a path: names hold slashes (macros/x).
            _routes.Add(new("GET", "/scenario/autosave", ctx => string.IsNullOrWhiteSpace(ctx.Query("name"))
                ? Task.FromResult(Fail(400, "name is required: GET /scenario/autosave?name=<scenario>", DebugApiHints.Scenario))
                : Task.FromResult(Ok(Service().AutosaveStatus(ctx.Query("name")!)))));
            _routes.Add(new("GET",  "/scenario/presets", ctx =>   // ⭐ CE-3375 — the scenario's presets, Default first
            {
                var pn = ctx.Query("name");
                return string.IsNullOrWhiteSpace(pn)
                    ? Task.FromResult(Fail(400, "name is required: GET /scenario/presets?name=<scenario>", DebugApiHints.Scenario))
                    : RunMain(sv => sv.ScenarioPresetsOf(pn!));
            }));
            _routes.Add(new("POST", "/scenario/load/live", ctx => HandleScenarioLoad(ctx, Fdp.Toolkit.Orchestration.ClusterState.OperatingLive)));
            // ⭐⭐ CE-4093 (AQ108 D20) — the CHECK ROUND: every node compares its whole world with its baseline; the master answers {changed, changedNodes}.
            //    ⛔ Runs a round each time it is called — GET /status.scenarioDirty only reports the last one.
            _routes.Add(new("POST", "/scenario/check-unsaved", _ => HandleCheckUnsaved()));
            _routes.Add(new("POST", "/scenario/save", ctx =>
            {
                var name = ctx.Body?["name"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(name)) return Task.FromResult(Fail(400, "name is required.", DebugApiHints.Scenario));
                // ⭐ CE-4210 MA-9 — optional: "onlyGuids" (entity GUIDs: write only those) and "header" (the macro header object): Save selection as macro over HTTP. Absent ⇒ the whole scenario, as before.
                var only = ctx.Body?["onlyGuids"] is JsonArray ga
                    ? ga.Select(n => Guid.TryParse(n?.GetValue<string>(), out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToArray() : null;
                var header = ctx.Body?["header"]?.ToJsonString();
                return RunMainResult(s => only is null && header is null && s.CannotSave() is { } why
                    ? Fail(409, why, DebugApiHints.Scenario)   // ⭐ CE-3394 (presets D10) — the ONE gate: a variant world is never saved as the scenario
                    : Ok(s.SaveScenario(name!, only, header)));
            }));

            // ⭐ New scenario N5 (docs/UX/DESIGN_New_Scenario_And_Recipe.md, R-4135) — both kinds of new scenario: from a recipe (the New-Asset path,
            //   POST /assets {kind: Scenario}) or blank on a terrain (the master writes it, then the ordinary edit load opens it).
            _routes.Add(new("POST", "/scenario/new", HandleScenarioNew));

            // ⭐ Port (docs/UX/DESIGN_Entity_Copy_Paste.md §5) — a whole saved scenario pasted into the open one, moved and turned (anchor → at).
            _routes.Add(new("POST", "/scenario/paste", async ctx =>
            {
                var name = ctx.Body?["scenario"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(name)) return Fail(400, "scenario is required.", DebugApiHints.Scenario);
                static (Fdp.Core.WorldPoint P, Fdp.Core.Bearing H, string? Error) Place(JsonNode? n, string what)
                {
                    if (n?["position"] is not JsonArray p || p.Count < 2) return (default, default, $"{what}.position [x, y(, z)] is required");
                    float z = p.Count > 2 ? (float)p[2]!.GetValue<double>() : 0f;
                    double h = n["heading"] is JsonValue hv && hv.TryGetValue<double>(out var hd) ? hd : 0d;
                    return (new Fdp.Core.WorldPoint((float)p[0]!.GetValue<double>(), (float)p[1]!.GetValue<double>(), z), new Fdp.Core.Bearing((float)h), null);
                }
                var (from, fromH, e1) = Place(ctx.Body?["anchor"], "anchor");
                var (to, toH, e2) = Place(ctx.Body?["at"], "at");
                if ((e1 ?? e2) is { } bad) return Fail(400, bad, DebugApiHints.Scenario);
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().PasteScenario(name!, from, fromH, to, toH)).ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.Scenario) : Ok(node);
            }));

            // Group F — commands + discovery + spawn
            _routes.Add(new("GET", "/commands", _ =>
                // Registry is safe off-thread (read-only after boot), but marshalling to
                // main thread avoids any race on late-registering event types.
                RunMain(s => s.ListCommands())));

            _routes.Add(new("GET", "/components", _ =>
                RunMain(s => s.ListComponents())));

            _routes.Add(new("POST", "/entities/command", async ctx =>
            {
                var eventType = ctx.Body?["eventType"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(eventType))
                    return Fail(400, "eventType is required.", DebugApiHints.Event);
                var payload = ctx.Body?["payload"];
                bool wait   = ctx.Body?["wait"]?.GetValue<bool>() ?? false;

                var (result, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().SendCommand(eventType!, payload, wait)).ConfigureAwait(false);

                if (error != null)
                    return Fail(400, error, DebugApiHints.Event);
                return Ok(result);
            }));

            _routes.Add(new("POST", "/entities/spawn", async ctx =>
            {
                if (!long.TryParse(ctx.Body?["tkbType"]?.ToString(), out var tkbType))
                    return Fail(400, "tkbType (long) is required.", DebugApiHints.TkbType);

                var transform      = ctx.Body?["transform"];
                var components     = ctx.Body?["components"];
                var attributesJson = ctx.Body?["attributesJson"]?.GetValue<string>();

                // ownerNodeId — optional; 0 ⇒ THIS node creates and owns it (CE-515 ③, through the pack). ⛔ It
                //   used to mean "the spawning node claims no authority" (CE-269's experiment knob).
                int ownerNodeId = int.TryParse(ctx.Body?["ownerNodeId"]?.ToString(), out var onid) ? onid : 0;

                // ⭐ CE-292 — RELIABLE-INIT knob: reliable=true opts the spawn into the cross-node construction
                //   barrier (InitType=AllPeers) so the creator holds the entity Constructing until the
                //   capability-filtered peers report Active. Pair it with ownerNodeId=<this node> so the host is
                //   the CREATOR (else it has no authority and the barrier never engages).
                //   reliableTimeoutSeconds>0 sets the creator's abort timeout (0 ⇒ gateway default).
                bool reliable = bool.TryParse(ctx.Body?["reliable"]?.ToString(), out var rel) && rel;
                double reliableTimeoutSeconds =
                    double.TryParse(ctx.Body?["reliableTimeoutSeconds"]?.ToString(), out var rts) ? rts : 0;

                // ⭐ CE-191 — the spawn now REFUSES a malformed transform or component list instead of
                //   quietly dropping it; 400, because the caller can fix their own body.
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().SpawnEntity(tkbType, transform, components, attributesJson, ownerNodeId,
                                          reliable, reliableTimeoutSeconds))
                    .ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.TkbType) : Ok(node);
            }));

            // ⭐⭐⭐ CE-271 seam ⑤ — create THROUGH the request path (routing + ownership grants). ⭐ CE-515 ③:
            //   /entities/spawn uses the same path; only its ownerNodeId:0 differs (this node, not the arbiter).
            _routes.Add(new("POST", "/entities/create-request", async ctx =>
            {
                if (!long.TryParse(ctx.Body?["tkbType"]?.ToString(), out var tkbType))
                    return Fail(400, "tkbType (long) is required.", DebugApiHints.TkbType);

                // ownerNodeId: this node's id ⇒ create + own locally; 0 ⇒ forward to the broadcast arbiter.
                int ownerNodeId = int.TryParse(ctx.Body?["ownerNodeId"]?.ToString(), out var onid) ? onid : 0;
                var transform      = ctx.Body?["transform"];
                var attributesJson = ctx.Body?["attributesJson"]?.GetValue<string>();

                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().CreateEntityViaRequestPath(tkbType, ownerNodeId, transform, attributesJson))
                    .ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.TkbType) : Ok(node);
            }));

            // Group P.0 / S — discovery WITH SCHEMA (MX4a, MX7). These exist so an agent never has
            // to author a behaviour's params or a breakpoint condition blind; DebugApiHints points
            // every schema-shaped rejection back at them.
            _routes.Add(new("GET", "/behaviors", ctx =>
            {
                long? tkbType  = long.TryParse(ctx.Query("tkbType"),  out var t) ? t : null;
                int? entityId = int.TryParse(ctx.Query("entityId"), out var e) ? e : null;

                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetBehaviors(tkbType, entityId);
                    // The right pointer depends on WHAT was wrong — a bad entity id sends the caller
                    // to /entities, not to the behaviour catalog — so the service names the category.
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Behavior)
                        : Ok(result);
                });
            }));

            _routes.Add(new("GET", "/breakpoint-types", _ => RunMain(s => s.GetBreakpointTypes())));

            // Group P — mission editing (MX4b). Missions are the PROPER way a behaviour attaches to an
            // entity (as a task). Every write is snapshot → modify → CommitMissionAsync(id, plan, version)
            // through the same IMissionEditorService the editor's Mission panel commits through — the
            // commit resolves ACROSS FRAMES (the editor loop's PollAcks reads the ack), so the write routes
            // publish on the main thread and then await the returned task OFF it, with a bounded timeout.
            _routes.Add(new("GET", "/missions/{networkId}", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMainResult(s =>
                {
                    var (result, error, hint) = s.GetMission(id);
                    return error != null ? MissionError(error, hint) : Ok(result);
                });
            }));

            _routes.Add(new("POST", "/missions/{networkId}/task", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var behavior = ctx.Body?["behavior"]?.GetValue<string>();
                var pars     = ctx.Body?["params"];
                var triggers = ctx.Body?["triggers"];

                var (commit, meta, error, hint) = await _jobQueue
                    .RunOnMainThread(() => Service().BeginAddMissionTask(id, behavior, pars, triggers))
                    .ConfigureAwait(false);
                if (commit is null)
                    return MissionError(error ?? "Mission task could not be added.", hint);
                return await AwaitMissionCommitAsync(commit, meta, "add-task").ConfigureAwait(false);
            }));

            _routes.Add(new("DELETE", "/missions/{networkId}/tasks", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");

                var (commit, meta, error, hint) = await _jobQueue
                    .RunOnMainThread(() => Service().BeginClearMissionTasks(id))
                    .ConfigureAwait(false);
                if (commit is null)
                    return MissionError(error ?? "Mission tasks could not be cleared.", hint);
                return await AwaitMissionCommitAsync(commit, meta, "clear").ConfigureAwait(false);
            }));

            _routes.Add(new("POST", "/missions/{networkId}/run", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                bool restart = ctx.Body?["restart"]?.GetValue<bool>() ?? false;

                var (commit, meta, error, hint) = await _jobQueue
                    .RunOnMainThread(() => Service().BeginRunMission(id, restart))
                    .ConfigureAwait(false);
                if (commit is null)
                    return MissionError(error ?? "Mission could not be run.", hint);
                return await AwaitMissionCommitAsync(commit, meta, restart ? "restart" : "run").ConfigureAwait(false);
            }));

            _routes.Add(new("POST", "/missions/{networkId}/resume", async ctx =>   // ⭐ CE-3494 (R-3115)
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var (commit, meta, error, hint) = await _jobQueue
                    .RunOnMainThread(() => Service().BeginResumeMission(id))
                    .ConfigureAwait(false);
                if (commit is null)
                    return MissionError(error ?? "Mission could not be resumed.", hint);
                return await AwaitMissionCommitAsync(commit, meta, "resume").ConfigureAwait(false);
            }));

            // Group M — TKB catalog
            _routes.Add(new("GET", "/tkb/types", ctx =>
            {
                var category = ctx.Query("category");
                return Task.FromResult(Ok(Service().ListTkbTypes(category)));
            }));

            _routes.Add(new("GET", "/tkb/types/{tkbType}", ctx =>
            {
                if (!long.TryParse(ctx.RouteValue("tkbType"), out var tkbType))
                    return Task.FromResult(Fail(400, "Invalid tkbType."));
                var node = Service().GetTkbType(tkbType);
                return Task.FromResult(node is null
                    ? Fail(404, $"TKB type {tkbType} not found.", DebugApiHints.TkbType)
                    : Ok(node));
            }));

            // ⭐ Buildings programme Stage 0 — every parameter of a type with its value and provenance.
            _routes.Add(new("GET", "/tkb/resolve", ctx =>
            {
                // ⭐ tuning T-1 — no type: the generated reference library (a pair with ammo=&weapon=, or the whole library)
                if (ctx.Query("type") is null && (ctx.Query("ammo") is not null || ctx.Query("library") is not null))
                    return Task.FromResult(Ok(ReferenceReport.Resolve(ctx.Query("ammo"), ctx.Query("weapon"))));
                if (!long.TryParse(ctx.Query("type"), out var tkbType))
                    return Task.FromResult(Fail(400, "Query 'type' (TKB type id) is required — or 'ammo' (and 'weapon') for the reference library, or 'library=1' to list it.", DebugApiHints.TkbType));
                var node = Service().ResolveTkbParameters(tkbType);
                return Task.FromResult(node is null
                    ? Fail(404, $"TKB type {tkbType} not found.", DebugApiHints.TkbType)
                    : Ok(node));
            }));

            // ⭐ Buildings programme Stage 1 — terrain diagnostics (docs/DESIGN_Terrain_Combat_Tuning.md §4).
            _routes.Add(new("GET", "/terrain/levels", ctx =>
            {
                if (!float.TryParse(ctx.Query("x"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)
                 || !float.TryParse(ctx.Query("y"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y))
                    return Task.FromResult(Fail(400, "Query 'x' and 'y' (local metres) are required."));
                return RunMain(s => s.GetTerrainLevels(x, y));   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world
            }));

            _routes.Add(new("GET", "/terrain/query", ctx =>
            {
                var purpose = ctx.Query("purpose") ?? "sight";
                if (purpose != "sight" && purpose != "fire")
                    return Task.FromResult(Fail(400, $"purpose '{purpose}' is not available yet — 'sight' and 'fire' are served (sound, fragment, blast come with their solvers)."));
                if (!TryVec3(ctx.Query("from"), out var from) || !TryVec3(ctx.Query("to"), out var to))
                    return Task.FromResult(Fail(400, "Query 'from' and 'to' are required as 'x,y,z' (local metres)."));
                if (purpose == "fire")
                {
                    float pen = 0f, dmg = 0f;
                    if (ctx.Query("penetration") is string ps && !float.TryParse(ps, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pen))
                        return Task.FromResult(Fail(400, $"penetration '{ps}' is not a number (mm RHA)."));
                    if (ctx.Query("damage") is string ds && !float.TryParse(ds, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dmg))
                        return Task.FromResult(Fail(400, $"damage '{ds}' is not a number."));
                    return RunMain(s => s.QueryTerrainFire(from, to, pen, dmg));   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world
                }
                return RunMain(s => s.QueryTerrain(from, to));
            }));

            _routes.Add(new("GET", "/doors", _ => RunMain(s => s.GetDoors())));   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world

            // ⭐ Tuning T-4 — line of sight with its evidence (docs/DESIGN_Terrain_Combat_Tuning.md §4).
            _routes.Add(new("GET", "/perception/los", ctx =>
            {
                if (!int.TryParse(ctx.Query("observer"), out var obs) || !int.TryParse(ctx.Query("target"), out var tgt))
                    return Task.FromResult(Fail(400, "Query 'observer' and 'target' (network ids) are required."));
                return RunMainResult(s => { var node = s.ExplainLos(obs, tgt); return node["error"] is JsonNode err ? Fail(404, (string)err!) : Ok(node); });   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world
            }));

            // ⭐ AQ106 L (R-3050) — hearing with its evidence: every sound near a listener, heard or why not, and the way it took.
            _routes.Add(new("GET", "/perception/hearing", ctx =>
            {
                if (!int.TryParse(ctx.Query("listener"), out var who))
                    return Task.FromResult(Fail(400, "Query 'listener' (a network id) is required."));
                double seconds = double.TryParse(ctx.Query("seconds"), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var sec) && sec > 0 ? sec : 10d;
                return RunMainResult(s => { var node = s.ExplainHearing(who, seconds); return node["error"] is JsonNode err ? Fail(404, (string)err!) : Ok(node); });   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world
            }));

            // ⭐ Tuning T-4 — the shot records the fire chain writes (docs/DESIGN_Terrain_Combat_Tuning.md §4).
            _routes.Add(new("GET", "/combat/shots", ctx =>
            {
                int last = int.TryParse(ctx.Query("last"), out var l) && l > 0 ? l : 20;
                int? shooter = int.TryParse(ctx.Query("shooter"), out var sh) ? sh : null;
                int? target = int.TryParse(ctx.Query("target"), out var tg) ? tg : null;
                // ⭐⭐ CE-5050 — on the main thread (sim side, between ticks). 📐 It ran on the HTTP thread and read the world while the tick ran: a split
                //   cluster's verify poll of this route (≈4 Hz) killed SimHost in QueryCandidateIndex.Build in 5 of 8 runs
                return RunMain(s => s.GetShots(last, shooter, target));
            }));

            // ⭐ CE-1032 (W-10) — the warhead bursts the area effect assessed (docs/DESIGN_Building_Interiors.md §3k).
            _routes.Add(new("GET", "/combat/detonations", ctx =>
            {
                int last = int.TryParse(ctx.Query("last"), out var l) && l > 0 ? l : 10;
                return RunMain(s => s.GetDetonations(last));   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world
            }));

            // Group N — world/coordinate info
            _routes.Add(new("GET", "/world/info", _ => RunMain(s => s.GetWorldInfo())));   // ⭐ CE-5050 — on the main thread (sim side, between ticks): it reads the world

            _routes.Add(new("POST", "/world/geo-to-local", ctx =>
            {
                double lat = ctx.Body?["lat"]?.GetValue<double>() ?? 0;
                double lon = ctx.Body?["lon"]?.GetValue<double>() ?? 0;
                double alt = ctx.Body?["alt"]?.GetValue<double>() ?? 0;
                float? headingDeg = ctx.Body?["headingDeg"] is JsonNode hNode
                    ? hNode.GetValue<float>()
                    : (float?)null;
                return Task.FromResult(Ok(Service().GeoToLocal(lat, lon, alt, headingDeg)));
            }));

            _routes.Add(new("POST", "/world/local-to-geo", ctx =>
            {
                float x = ctx.Body?["x"]?.GetValue<float>() ?? 0;
                float y = ctx.Body?["y"]?.GetValue<float>() ?? 0;
                float z = ctx.Body?["z"]?.GetValue<float>() ?? 0;
                System.Numerics.Quaternion? rotation = null;
                if (ctx.Body?["rotation"] is JsonObject rotObj)
                {
                    rotation = new System.Numerics.Quaternion(
                        rotObj["x"]?.GetValue<float>() ?? 0,
                        rotObj["y"]?.GetValue<float>() ?? 0,
                        rotObj["z"]?.GetValue<float>() ?? 0,
                        rotObj["w"]?.GetValue<float>() ?? 1);
                }
                return Task.FromResult(Ok(Service().LocalToGeo(x, y, z, rotation)));
            }));

            // Group G — Breakpoints (ADA-BATCH-07)
            // NOTE: GET /breakpoints/hits must be registered BEFORE DELETE /breakpoints/{id}
            // to avoid ambiguity. The GET /breakpoints/hits route has two literal segments
            // so it matches before the parameterized DELETE route.
            _routes.Add(new("GET", "/breakpoints/hits", _ => RunMain(s => s.GetBreakpointStatus())));

            // ⭐ Resume after a hit. Measured while building MX1/MX9: the API could ENTER the paused
            // state (arm a breakpoint, let it fire) and had no way OUT of it — and the staged-write
            // drain is gated on the debugger not being rewound, so every later live write was queued
            // and never applied. Deleting the breakpoint does NOT resume; only these do. See MX-009.
            _routes.Add(new("POST", "/breakpoints/continue", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ContinueFromBreakpoint(step: false);
                return error != null ? Fail(400, error, hintCategory ?? DebugApiHints.Breakpoint) : Ok(result);
            })));

            _routes.Add(new("POST", "/breakpoints/step", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ContinueFromBreakpoint(step: true);
                return error != null ? Fail(400, error, hintCategory ?? DebugApiHints.Breakpoint) : Ok(result);
            })));

            _routes.Add(new("POST", "/breakpoints", async ctx =>
            {
                var (node, error) = await _jobQueue.RunOnMainThread<(JsonNode?, string?)>(() =>
                {
                    try { return (Service().AddBreakpoint(ctx.Body), null); }
                    catch (ArgumentException ex) { return (null, ex.Message); }
                }).ConfigureAwait(false);
                // MX8: authoring a SearchPredicateDto blind is the mistake this hint exists for.
                return error != null ? Fail(400, error, DebugApiHints.Condition) : Ok(node);
            }));

            _routes.Add(new("GET", "/breakpoints", _ => RunMain(s => s.ListBreakpoints())));

            _routes.Add(new("DELETE", "/breakpoints/{id}", async ctx =>
            {
                var idStr = ctx.RouteValue("id");
                if (string.IsNullOrWhiteSpace(idStr)) return Fail(400, "breakpoint id is required.", DebugApiHints.Breakpoint);
                var error = await _jobQueue.RunOnMainThread<string?>(() =>
                {
                    try { Service().RemoveBreakpoint(idStr!); return null; }
                    catch (ArgumentException ex) { return ex.Message; }
                }).ConfigureAwait(false);
                return error != null ? Fail(404, error, DebugApiHints.Breakpoint) : Ok(new JsonObject { ["removed"] = idStr });
            }));

            // Group H — Checkpoint / Restore / Diff. ⭐ R-3044/R-3052: a checkpoint is a named keyframe of the LIVE recording, through the
            //   master; ⛔ no longer the preview snapshot under another name.
            _routes.Add(new("POST", "/checkpoint", ctx =>
                PublishAndAwait(ctx, s => s.TakeCheckpoint(ctx.Body?["label"]?.ToString()), waitFor: null)));
            _routes.Add(new("POST", "/checkpoint/restore", ctx =>
                PublishAndAwait(ctx, s => s.RestoreCheckpoint(ctx.Body?["label"]?.ToString()), waitFor: null)));

            _routes.Add(new("POST", "/diff/capture", async ctx =>
            {
                List<int>? ids = null;
                if (ctx.Body?["entities"] is JsonArray eArr)
                {
                    ids = new List<int>();
                    foreach (var item in eArr)
                        ids.Add(item!.GetValue<int>());
                }
                var (node, error) = await _jobQueue.RunOnMainThread<(JsonNode?, string?)>(() =>
                {
                    try { return (Service().CaptureBaseline(ids), null); }
                    catch (Exception ex) { return (null, ex.Message); }
                }).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            _routes.Add(new("POST", "/diff/compare", async ctx =>
            {
                var baselineId = ctx.Body?["baselineId"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(baselineId))
                    return Fail(400, "baselineId is required.", DebugApiHints.Baseline);
                List<int>? ids = null;
                if (ctx.Body?["entities"] is JsonArray eArr2)
                {
                    ids = new List<int>();
                    foreach (var item in eArr2)
                        ids.Add(item!.GetValue<int>());
                }
                var (node, error) = await _jobQueue.RunOnMainThread<(JsonNode?, string?)>(() =>
                {
                    try { return (Service().CompareBaseline(baselineId!, ids), null); }
                    catch (ArgumentException ex) { return (null, ex.Message); }
                    catch (Exception ex) { return (null, ex.Message); }
                }).ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.Baseline) : Ok(node);
            }));

            // Group I — Replay. ⭐⭐⭐ R-3052…R-3055 — the CLUSTER's replay, through the master on every host: one request enters it from any
            //   state (the planner plans the way), the seek is the operator timeline's round, and the ordinary readers (/entities,
            //   /entities/{id}/brain, /journal, /selection) read the replayed world. ⛔ /recording/* is retired: a live run records on every
            //   node and a preview never does (R-3053). ⛔ The debug service's own replay world (/replay/load, /step, /unload,
            //   /replay/entities…) is retired. 📄 docs/DESIGN_Http_Control_Through_The_Cluster_Master.md §3.
            _routes.Add(new("GET", "/exercises", _ => RunMainResult(s => ResultOf(s.ListExercises(), unavailable: 503))));
            _routes.Add(new("POST", "/exercises/keep", ctx => RunMainResult(s => ResultOf(s.KeepExercise(ctx.Body), unavailable: 503))));   // ⭐ CE-4058 ③
            // ⭐ CE-4090 (AQ108 D15) — discard an unarchived recording (404 for an id the inventory does not list); ⭐ D14 — the cluster-wide run settings
            _routes.Add(new("DELETE", "/exercises/{id}", ctx => RunMainResult(s =>
            {
                var (result, error, hint, status) = s.DeleteExercise(ctx.RouteValue("id"));
                return error is null ? Ok(result) : Fail(status, error, hint);
            })));
            // ⭐⭐ CE-4330 ⑩ (📄 docs/DESIGN_Recording_Storage.md §7.2) — the storage jobs: the list every station sees, an archive / import / delete-from-archive ask
            //   (one job per exercise: a second ask joins), cancel / resume (Author and Instructor seats); ⑥ ⏏ close the session with the recording's answer
            _routes.Add(new("GET", "/storage/jobs", _ => RunMainResult(s => ResultOf(s.ListStorageJobs(), unavailable: 503))));
            _routes.Add(new("POST", "/exercises/{id}/archive", ctx => RunMainResult(s => { var (r, e, h, st) = s.AskStorage(ctx.RouteValue("id"), Fdp.Toolkit.Orchestration.StorageJobKind.Archive); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("POST", "/exercises/{id}/import", ctx => RunMainResult(s => { var (r, e, h, st) = s.AskStorage(ctx.RouteValue("id"), Fdp.Toolkit.Orchestration.StorageJobKind.Import); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("DELETE", "/archive/{id}", ctx => RunMainResult(s =>
            {
                bool confirmed = string.Equals(ctx.Query("confirm"), "true", StringComparison.OrdinalIgnoreCase);
                var (r, e, h, st) = s.AskStorage(ctx.RouteValue("id"), Fdp.Toolkit.Orchestration.StorageJobKind.Delete, confirmed);
                return e is null ? Ok(r) : Fail(st, e, h);
            })));
            _routes.Add(new("POST", "/storage/jobs/{job}/cancel", ctx => RunMainResult(s => { var (r, e, h, st) = s.CancelStorageJob(ctx.RouteValue("job")); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("POST", "/storage/jobs/{job}/resume", ctx => RunMainResult(s => { var (r, e, h, st) = s.ResumeStorageJob(ctx.RouteValue("job")); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("POST", "/session/close", ctx => RunMainResult(s => { var (r, e, h, st) = s.CloseSession(ctx.Body); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("GET", "/run-settings", _ => RunMainResult(s => ResultOf(s.GetRunSettings(), unavailable: 503))));
            _routes.Add(new("POST", "/run-settings", ctx => RunMainResult(s => ResultOf(s.SetRunSettings(ctx.Body), unavailable: 503))));
            // ⭐ CE-4101 — opening a recording leaves editing: the editor's door decides (409 over unsaved edits unless discardUnsaved)
            _routes.Add(new("POST", "/replay", async ctx =>
            {
                var (failure, gate) = await ResolveUnsavedGateAsync(ctx, null, Fdp.Toolkit.Orchestration.ClusterState.OperatingReplay).ConfigureAwait(false);
                if (failure is { } f) return f;
                return await PublishAndAwait(ctx, s => s.EnterReplay(ctx.Body, gate), Fdp.Toolkit.Orchestration.ClusterState.OperatingReplay).ConfigureAwait(false);
            }));
            // ⭐ RB-2 — {atSeconds} | {frame} | {frames: ±n} | {cause: {frame, entity}} | {next: {entity, component?}, direction}: a
            //   lookup resolves on the main thread (a "next" scan runs off it, in a reader of its own), then the ordinary seek.
            RouteHandler seekRoute = async ctx =>
            {
                var r = await _jobQueue.RunOnMainThread(() => Service().ResolveReplaySeek(ctx.Body)).ConfigureAwait(false);
                if (r.Scan is not { } scan) return ResultOf((r.Result, r.Error, r.HintCategory), unavailable: 503);
                int? frame = await Task.Run(() => DebugApiService.RunChangeScan(scan)).ConfigureAwait(false);
                if (frame is null)
                    return Ok(new JsonObject
                    {
                        ["found"] = false, ["published"] = false,
                        ["note"] = $"Entity {scan.NetworkId} does not change {(scan.Direction > 0 ? "after" : "before")} frame {scan.StartFrame}"
                                 + (scan.Component is null ? "." : $" in {scan.Component}."),
                    });
                var seek = await _jobQueue.RunOnMainThread(() => Service().SeekReplayToFrame(frame.Value, "next")).ConfigureAwait(false);
                if (seek.Result is JsonObject o) o["found"] = true;
                return ResultOf(seek, unavailable: 503);
            };
            _routes.Add(new("POST", "/replay/seek", seekRoute));
            // ⭐ CE-3935 — advance by RECORDED FRAMES through the armed breakpoints (not /sim/step, which advances time)
            _routes.Add(new("POST", "/replay/advance-frames", ctx => RunMainResult(s => ResultOf(s.AdvanceReplayFrames(ctx.Body), unavailable: 503))));
            _routes.Add(new("POST", "/review/seek", seekRoute));   // ⭐ CE-3329 R11 — the same seek, named for a review
            // ⭐ RB-3 / RB-4 — what only the standalone Replay Browser has (every other host: NOT_SUPPORTED_HERE(replay.browser)).
            _routes.Add(new("POST", "/replay/view", ctx => RunMainResult(s => ResultOf(s.SetReplayView(ctx.Body), unavailable: 503))));
            _routes.Add(new("POST", "/replay/history", ctx => RunMainResult(s => ResultOf(s.StepReplayHistory(ctx.Body), unavailable: 503))));
            _routes.Add(new("POST", "/selection/history", ctx => RunMainResult(s => ResultOf(s.StepSelectionHistory(ctx.Body), unavailable: 503))));
            _routes.Add(new("POST", "/replay/export", ctx => RunMainResult(s => ResultOf(s.StartReplayExport(ctx.Body), unavailable: 503))));
            _routes.Add(new("GET", "/replay/export/{job}", ctx => RunMainResult(s =>
            {
                var (status, error) = s.GetReplayExport(ctx.RouteValue("job") ?? "");
                return error is null ? Ok(status) : Fail(404, error);
            })));
            // ⭐ CE-4101 — the OUT door: a stop while EDITING with unsaved changes answers 409 (the same check round and words as a load's, D22); a run is simply stopped
            _routes.Add(new("POST", "/replay/stop", async ctx =>
            {
                var (failure, gate) = await ResolveUnsavedGateAsync(ctx, null, Fdp.Toolkit.Orchestration.ClusterState.Idle).ConfigureAwait(false);
                if (failure is { } f) return f;
                return await PublishAndAwait(ctx, s => s.StopReplay(gate), Fdp.Toolkit.Orchestration.ClusterState.Idle).ConfigureAwait(false);
            }));
            // ⭐ CE-3329 P3 — During Action Review: enter / leave; a seek in a review is POST /replay/seek (or its alias /review/seek)
            _routes.Add(new("POST", "/review", ctx => PublishAndAwait(ctx, s => s.EnterReview(ctx.Body), Fdp.Toolkit.Orchestration.ClusterState.OperatingReview)));
            _routes.Add(new("POST", "/review/exit", ctx => PublishAndAwait(ctx, s => s.ExitReview(), Fdp.Toolkit.Orchestration.ClusterState.OperatingLive)));
            // ⭐ CE-3329 R-3058 — the replay session's time axis, from any host
            _routes.Add(new("POST", "/replay/axis", ctx => PublishAndAwait(ctx, s => s.SetReplayAxis(ctx.Body), waitFor: null)));
            // ⭐ CE-3329 §12n — the replay's LOOP range (a session setting of the master's replay clock), from any host
            _routes.Add(new("POST", "/replay/loop", ctx => PublishAndAwait(ctx, s => s.SetReplayLoop(ctx.Body), waitFor: null)));
            _routes.Add(new("GET", "/replay/status", _ => RunMain(s => s.GetReplayStatus())));

            // ⭐ CE-1265 (AV-8) — every journal entry of one unit across this node's replay recording; CE-1266 (AV-9) — the frames where a
            //   condition holds. Both scan the recording read-only; the replayed world is not touched.
            _routes.Add(new("GET", "/entities/{networkId}/journal/history", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id)) return Task.FromResult(Fail(400, "Invalid networkId."));
                int? from = int.TryParse(ctx.Query("from"), out var f) ? f : null;
                int? to = int.TryParse(ctx.Query("to"), out var t) ? t : null;
                return RunMainResult(s =>
                {
                    try { return Ok(s.GetJournalHistory(id, from, to)); }
                    catch (InvalidOperationException ex) { return Fail(409, ex.Message, DebugApiHints.Scenario); }
                });
            }));
            _routes.Add(new("POST", "/replay/search", async ctx =>
            {
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().SearchReplay(ctx.Body)).ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.Condition) : Ok(node);
            }));

            // Group K — AI Behavior Traces (ADA-BATCH-12)
            _routes.Add(new("POST", "/trace/observe", async ctx =>
            {
                int networkId = ctx.Body?["networkId"]?.GetValue<int>() ?? 0;
                bool on        = ctx.Body?["on"]?.GetValue<bool>() ?? false;
                if (networkId == 0) return Fail(400, "networkId is required.");
                var (node, error) = await _jobQueue.RunOnMainThread<(JsonNode?, string?)>(() =>
                {
                    var result = Service().ObserveTrace(networkId, on);
                    if (result is JsonObject obj && obj["error"] is not null)
                        return (null, obj["error"]!.GetValue<string>());
                    return (result, null);
                }).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            _routes.Add(new("GET", "/entities/{networkId}/trace", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityTrace(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-1248 (BV-8) — the Brain tab's snapshot; ⭐ CE-1249 — the brain journal after a Seq.
            _routes.Add(new("GET", "/entities/{networkId}/brain", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityBrain(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            _routes.Add(new("GET", "/entities/{networkId}/journal", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                uint since = uint.TryParse(ctx.Query("since"), out var s) ? s : 0u;
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityJournal(id, since)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-1262 / CE-1263 (AV-1…AV-4) — what the operator is looking at, and the selection.
            _routes.Add(new("GET", "/view", async ctx =>
            {
                int limit = int.TryParse(ctx.Query("limit"), out var l) && l > 0 ? Math.Min(l, 500) : 50;
                var node = await _jobQueue.RunOnMainThread(() => Service().GetView(limit)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-1293 (UC-10) — the map camera follows a unit (entity: null hands it back).
            _routes.Add(new("POST", "/view/follow", async ctx =>
            {
                int? id = ctx.Body?["entity"] is JsonValue v && v.TryGetValue<int>(out var n) ? n : null;
                float? distance = ctx.Body?["distance"] is JsonValue dv && dv.TryGetValue<float>(out var dn) ? dn : null;
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().FollowUnit(id, distance)).ConfigureAwait(false);
                return error != null ? Fail(409, error) : Ok(node);
            }));

            // ⭐ CE-1984 (DESIGN_Sensor_View D-10) — the map's sensor view (night vision; thermal CE-1985): read and set it.
            _routes.Add(new("GET", "/view/sensor", _ => RunMain(s => s.GetSensorView())));
            _routes.Add(new("POST", "/view/sensor", ctx => RunMainResult(s =>
            {
                var (node, error) = s.SetSensorView(ctx.Body);
                return error is null ? Ok(node) : Fail(409, error);
            })));

            // ⭐⭐ CE-1994 (docs/DESIGN_Simulated_User_Input.md) — simulated user input into the REAL UI path (the window hidden or shown, in parallel with a person)
            static RouteResult Ui(DebugApiService.UiAnswer a) => a.Error is null ? Ok(a.Node) : Fail(a.Status, a.Error);
            _routes.Add(new("GET", "/ui/input", _ => RunMainResult(s => Ui(s.GetUiInput()))));
            _routes.Add(new("POST", "/ui/input", ctx => RunMainResult(s => Ui(s.PostUiInput(ctx.Body)))));
            _routes.Add(new("GET", "/ui/hud", _ => RunMainResult(s => Ui(s.GetUiHud()))));
            _routes.Add(new("GET", "/ui/probe", _ => RunMainResult(s => Ui(s.GetUiProbe()))));
            _routes.Add(new("GET", "/ui/osm-wizard", _ => RunMainResult(s => Ui(s.GetOsmWizard()))));   // ⭐ CE-5517 — the OSM wizard as last drawn (read-only), for a walking agent
            _routes.Add(new("GET", "/ui/osm-wizard/screen", ctx => RunMainResult(s => Ui(s.GetOsmWizardScreen(ctx.Query("lat"), ctx.Query("lon"))))));   // ⭐ CE-18012 — the kit's inner clickables, by name
            _routes.Add(new("POST", "/ui/hud/click", ctx => RunMainResult(s => Ui(s.ClickUiHud(ctx.Body)))));
            _routes.Add(new("POST", "/ui/hud/key", ctx => RunMainResult(s => Ui(s.KeyUiHud(ctx.Body)))));
            _routes.Add(new("POST", "/ui/input/record", ctx => RunMainResult(s => Ui(s.RecordInput(ctx.Body)))));
            _routes.Add(new("POST", "/ui/input/replay", ctx => RunMainResult(s => Ui(s.ReplayInput(ctx.Body)))));
            _routes.Add(new("POST", "/ui/map/menu", ctx => RunMainResult(s => Ui(s.OpenMapMenu(ctx.Body)))));
            _routes.Add(new("GET", "/ui/map/menu", _ => RunMainResult(s => Ui(s.GetMapMenu()))));
            _routes.Add(new("POST", "/ui/map/menu/choose", ctx => RunMainResult(s => Ui(s.ChooseMapMenu(ctx.Body)))));
            _routes.Add(new("POST", "/ui/imgui/activate", ctx => RunMainResult(s => Ui(s.ActivateImGui(ctx.Body)))));
            _routes.Add(new("POST", "/ui/imgui/type", ctx => RunMainResult(s => Ui(s.TypeImGui(ctx.Body)))));
            _routes.Add(new("POST", "/ui/imgui/focus", ctx => RunMainResult(s => Ui(s.FocusImGui(ctx.Body)))));

            // ⭐ RB-7 (R-4083) — point the operator's panels at a unit, on every host, through SelectEntityCommand → SelectionRequestSystem.
            _routes.Add(new("POST", "/selection", ctx => RunMainResult(s =>
            {
                var (node, error) = s.SelectEntity(ctx.Body);
                return error is null ? Ok(node) : Fail(error.StartsWith("Entity", StringComparison.Ordinal) ? 404 : 400, error);
            })));

            // ⭐ RB-6 — the timeline index's reads and a user's lane (every host that keeps an index).
            _routes.Add(new("GET", "/timeline/lanes", _ => RunMain(s => s.GetTimelineLanes())));
            _routes.Add(new("GET", "/timeline/events", ctx => RunMainResult(s =>
            {
                int? from = int.TryParse(ctx.Query("from"), out var f) ? f : null;
                int? to = int.TryParse(ctx.Query("to"), out var t) ? t : null;
                long? entity = int.TryParse(ctx.Query("entity"), out var e) ? e : null;
                int limit = int.TryParse(ctx.Query("limit"), out var l) && l > 0 ? Math.Min(l, 5000) : 500;
                var (node, error) = s.GetTimelineEvents(ctx.Query("lane"), from, to, entity, limit);
                return error is null ? Ok(node) : Fail(400, error);
            })));
            _routes.Add(new("POST", "/timeline/lanes", ctx => RunMainResult(s =>
            {
                var (node, error) = s.AddTimelineLane(ctx.Body);
                return error is null ? Ok(node) : Fail(400, error);
            })));

            // ⭐ CE-4722 (DESIGN_Training_Data_And_Rules §24 ED-3) — the editor's training service: its clock and a read-only view of the store (never a credential).
            _routes.Add(new("GET", "/training/clock", _ => RunMainResult(s => { var (n, e, st) = s.GetTrainingClock(); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/clock", ctx => RunMainResult(s =>
            {
                var (n, e, st) = s.SetTrainingClock(ctx.Body?["utc"], ctx.Body?["addHours"]);
                return e is null ? Ok(n) : Fail(st, e);
            })));
            _routes.Add(new("GET", "/training/store/trainees", _ => RunMainResult(s => { var (n, e, st) = s.GetTrainingTrainees(); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("GET", "/training/store/trainee", ctx => RunMainResult(s => { var (n, e, st) = s.GetTrainingTrainee(ctx.Query("key")); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("GET", "/training/store/plans", _ => RunMainResult(s => { var (n, e, st) = s.GetTrainingPlans(); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("GET", "/training/store/progress", ctx => RunMainResult(s => { var (n, e, st) = s.GetTrainingProgress(ctx.Query("key")); return e is null ? Ok(n) : Fail(st, e); })));

            // ⭐ CE-4726c (§34 FC-1) — the station flow, each route the SAME call a screen button makes (the agent never calls the service directly, D-1).
            _routes.Add(new("GET", "/training/state", ctx => RunMainResult(s => { var (n, e, st) = s.GetTrainingState(ctx.Query("station")); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/login", ctx => RunMainResult(s =>
            {
                var (n, e, st) = s.TrainingLogin(ctx.Body?["station"]?.ToString(), ctx.Body?["militaryId"]?.ToString(), ctx.Body?["pin"]?.ToString());
                return e is null ? Ok(n) : Fail(st, e);
            })));
            _routes.Add(new("POST", "/training/logout", ctx => RunMainResult(s => { var (n, e, st) = s.DriveTrainingFlow(ctx.Body?["station"]?.ToString(), f => f.LogOut()); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/choose", ctx => RunMainResult(s =>
            {
                var (n, e, st) = s.TrainingChoose(ctx.Body?["station"]?.ToString(), ctx.Body?["step"]?.ToString());
                return e is null ? Ok(n) : Fail(st, e);
            })));
            _routes.Add(new("POST", "/training/start", ctx => RunMainResult(s => { var (n, e, st) = s.DriveTrainingFlow(ctx.Body?["station"]?.ToString(), f => f.Start()); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/back", ctx => RunMainResult(s => { var (n, e, st) = s.DriveTrainingFlow(ctx.Body?["station"]?.ToString(), f => f.Back()); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/giveup", ctx => RunMainResult(s => { var (n, e, st) = s.DriveTrainingFlow(ctx.Body?["station"]?.ToString(), f => f.GiveUp()); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/debrief/close", ctx => RunMainResult(s => { var (n, e, st) = s.DriveTrainingFlow(ctx.Body?["station"]?.ToString(), f => f.CloseDebrief()); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("POST", "/training/station", ctx => RunMainResult(s =>
            {
                int.TryParse(ctx.Body?["n"]?.ToString(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var num);
                var (n, e, st) = s.BindTrainingStation(num, ctx.Body?["id"]?.ToString());
                return e is null ? Ok(n) : Fail(st, e);
            })));

            // ⭐ CE-3525 (DESIGN_Scenario_Regression §11.6) — the multi-process tier: the brain judges a scenario's checks.json over its live world
            _routes.Add(new("POST", "/verify/live", ctx => RunMainResult(s => { var (n, e, st) = s.StartLiveVerify(ctx.Body?["scenario"]?.ToString(), int.TryParse(ctx.Body?["muscle"]?.ToString(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var musclePort) ? musclePort : null); return e is null ? Ok(n) : Fail(st, e); })));
            _routes.Add(new("GET", "/verify/live", _ => RunMainResult(s => { var (n, e, st) = s.GetLiveVerify(); return e is null ? Ok(n) : Fail(st, e); })));

            _routes.Add(new("GET", "/selection", async _ =>
            {
                var node = await _jobQueue.RunOnMainThread(() => Service().GetSelection()).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-1329 (Brain View §12r BV-72) — a unit's debug settings (pins, trace, follow) in the one store; ⛔ SUPERSEDED: POST /debug.
            _routes.Add(new("GET", "/entities/{networkId}/debug-settings", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().GetDebugSettings(id)).ConfigureAwait(false);
                return error != null ? Fail(404, error) : Ok(node);
            }));
            _routes.Add(new("POST", "/entities/{networkId}/debug-settings", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var body = ctx.Body;
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().SetDebugSettings(id, body)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));
            // ⭐ CE-1258 (BV-28) — stop when it changes its mind.

            _routes.Add(new("POST", "/entities/{networkId}/journal/break", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                string[]? kinds = ctx.Body?["kinds"] is JsonArray arr
                    ? System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(arr, k => k?.GetValue<string>() ?? ""))
                    : null;
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().ArmJournalBreak(id, kinds)).ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.Breakpoint) : Ok(node);
            }));

            // ⭐ CE-3069 G2 — the utility record of a unit armed by POST /trace/observe.
            _routes.Add(new("GET", "/entities/{networkId}/utility", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityUtility(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-1325 (docs/DESIGN_Utility_Decision_View.md) — what a utility decision IS, and which node binds it
            _routes.Add(new("GET", "/utility/decisions", _ => RunMain(s => s.ListUtilityDecisions())));
            _routes.Add(new("GET", "/utility/decisions/{key}", async ctx =>
            {
                string key = Uri.UnescapeDataString(ctx.RouteValue("key") ?? "");
                int? unit = int.TryParse(ctx.Query("networkId"), out var n) ? n : null;
                var node = await _jobQueue.RunOnMainThread(() => Service().GetUtilityDecision(key, unit)).ConfigureAwait(false);
                return node is null ? Fail(404, $"No utility decision '{key}'. List them with GET /utility/decisions.") : Ok(node);
            }));
            _routes.Add(new("GET", "/behaviours/{name}/decisions", async ctx =>
            {
                string name = Uri.UnescapeDataString(ctx.RouteValue("name") ?? "");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetBehaviourDecisions(name)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-3072 B5 — every sensor child of a unit, its kind / result family and its last answer in its own shape.
            _routes.Add(new("GET", "/entities/{networkId}/sensors", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntitySensors(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-3144 — a unit's RAW TargetMemory (heard + unmappable slots too; GET /entities/{id} drops them).
            _routes.Add(new("GET", "/entities/{networkId}/memory", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityMemory(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐⭐ CE-2288 (CC-16, R-2050) — every occurrence slot a unit carries (task, SOP, paused task, hosted children), named and decoded.
            _routes.Add(new("GET", "/entities/{networkId}/slots", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntitySlots(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐⭐ CE-3167 (docs/DESIGN_Entity_Control.md §4.1, R-270) — orders: the AI player's hands. One path (EntityOrders),
            //   shared with the map menu and the RTS tool; origin Operator; forwarded to the brain owner from any node.
            _routes.Add(new("POST", "/entities/{networkId}/order", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.PostOrder(id, body);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            _routes.Add(new("GET", "/entities/{networkId}/order", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMain(s => s.GetOrder(id));
            }));

            _routes.Add(new("DELETE", "/entities/{networkId}/order", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.DeleteOrder(id);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            // ⭐ CE-3172 (docs/DESIGN_Entity_Control.md §8b) — possession: this node as a station drives one unit.
            _routes.Add(new("POST", "/entities/{networkId}/possess", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.PostPossess(id);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            _routes.Add(new("DELETE", "/entities/{networkId}/possess", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.DeletePossess(id);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            _routes.Add(new("POST", "/entities/{networkId}/control", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.PostControl(id, body);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            // ⭐ CE-2148 (P5-f) — the order vocabulary with each order's fields and schema; ?entityId= narrows it to that unit.
            _routes.Add(new("GET", "/orders", ctx =>
            {
                int? entityId = int.TryParse(ctx.Query("entityId"), out var e) ? e : null;
                return RunMainResult(s =>
                {
                    var (result, status, error, hint) = s.GetOrders(entityId);
                    return error != null ? Fail(status, error, hint) : Ok(result);
                });
            }));

            _routes.Add(new("POST", "/orders", ctx =>
            {
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, error) = s.PostOrders(body);
                    return error != null ? Fail(400, error) : Ok(result);
                });
            }));

            // ⭐ Seats and hats H7 — the HTTP session's seat and hat (a virtual station; §2.5)
            _routes.Add(new("GET", "/session", ctx => RunMainResult(s => Ok(s.SessionJson()))));
            _routes.Add(new("POST", "/session/seat", ctx =>
            {
                var body = ctx.Body;
                return RunMainResult(s => { var (r, e) = s.SetSessionSeat(body); return e != null ? Fail(400, e) : Ok(r); });
            }));
            _routes.Add(new("POST", "/session/hat", ctx =>
            {
                var body = ctx.Body;
                return RunMainResult(s => { var (r, e) = s.SetSessionHat(body); return e != null ? Fail(400, e) : Ok(r); });
            }));

            _routes.Add(new("POST", "/orders/side-lock", ctx =>
            {
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, error) = s.SetSideLock(body);
                    return error != null ? Fail(400, error) : Ok(result);
                });
            }));

            _routes.Add(new("GET", "/sitrep", ctx =>
            {
                var side = ctx.Query("side");
                bool truth = bool.TryParse(ctx.Query("truth"), out var t) && t;
                return RunMainResult(s =>
                {
                    var (result, error) = s.GetSitrep(side, truth);
                    return error != null ? Fail(400, error) : Ok(result);
                });
            }));

            // ⭐ CE-3089 (G7) — a unit's weapon mounts; with ?target= the WeaponSelection inputs per mount and the choice.
            _routes.Add(new("GET", "/entities/{networkId}/weapons", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                int? target = int.TryParse(ctx.Query("target"), out var t) ? t : null;
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntityWeapons(id, target)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐ CE-3087 (G3) — a squad as its commander sees it: members with their assigned targets + the merged contact pool.
            _routes.Add(new("GET", "/entities/{networkId}/squad", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().GetEntitySquad(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            // ⭐⭐ CE-2295 CC-E (CC-12…CC-15, PC-11) — the reports up the chain of command: watch a commander's picture and a unit's outbox,
            //   fake a report as if the unit's staff sent it, cut its radio, and read the node's report log (docs/designs/group-maneuvers/
            //   DESIGN_Command_Chain_Example.md §7c).
            _routes.Add(new("GET", "/entities/{networkId}/reports", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                return RunMain(s => s.GetEntityReports(id));
            }));
            _routes.Add(new("POST", "/entities/{networkId}/reports", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, status, error) = s.PostEntityReport(id, body);
                    return error != null ? Fail(status, error) : Ok(result);
                });
            }));
            _routes.Add(new("POST", "/entities/{networkId}/reports/mute", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, status, error) = s.PostEntityReportMute(id, body);
                    return error != null ? Fail(status, error) : Ok(result);
                });
            }));
            // ⭐ CE-2298 (LD-5, DA-26) — the operator sets a sector (the ROE-twin event, origin Operator) where the brain runs.
            _routes.Add(new("POST", "/entities/{networkId}/sector", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId."));
                var body = ctx.Body;
                return RunMainResult(s =>
                {
                    var (result, status, error) = s.PostEntitySector(id, body);
                    return error != null ? Fail(status, error) : Ok(result);
                });
            }));
            _routes.Add(new("GET", "/squad/reports", ctx =>
            {
                int last = int.TryParse(ctx.Query("last"), out var l) && l > 0 ? l : 50;
                int? unit = int.TryParse(ctx.Query("unit"), out var u) ? u : null;
                return RunMain(s => s.GetSquadReports(last, unit));
            }));

            // ⭐⭐ CE-4679 (DESIGN_LLM_Commander §3, L-2) — the commander seats: what the model sees, and its answer. ⭐ Off the main thread except the
            //   mind switch: the seat's channel is thread-safe, and a long-poll must never hold the frame.
            _routes.Add(new("GET", "/commanders", _ => Task.FromResult(Ok(Service().GetCommanders()))));
            _routes.Add(new("GET", "/commanders/{id}/briefing", ctx => Task.FromResult(WithSeat(ctx, seat => Ok(Service().CommanderBriefing(seat))))));
            _routes.Add(new("GET", "/commanders/{id}/tools", ctx => Task.FromResult(WithSeat(ctx, _ => Ok(new JsonObject { ["tools"] = CommanderTools.Schema() })))));
            _routes.Add(new("GET", "/commanders/{id}/feed", ctx =>
            {
                long after = long.TryParse(ctx.Query("after"), out var a) ? a : 0;
                double wait = double.TryParse(ctx.Query("wait"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) ? w : 0;
                return Task.Run(() => WithSeat(ctx, seat => Ok(Service().CommanderFeed(seat, after, wait, CancellationToken.None))));
            }));
            _routes.Add(new("GET", "/commanders/{id}/stream", ctx =>
            {
                long after = long.TryParse(ctx.Query("after"), out var a) ? a : 0;
                return Task.FromResult(WithSeat(ctx, seat => new RouteResult(200, null, null, Stream: async response =>
                {
                    var items = new List<FeedItem>();
                    while (true)
                    {
                        seat.Channel.WaitForItems(after, TimeSpan.FromSeconds(15), CancellationToken.None);
                        items.Clear();
                        seat.Channel.ReadAfter(after, items);
                        var sb = new StringBuilder();
                        if (items.Count == 0) sb.Append(": keep-alive\n\n");
                        foreach (var item in items)
                        {
                            sb.Append("id: ").Append(item.Seq.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n')
                              .Append("data: ").Append(DebugApiService.FeedItemJson(item).ToJsonString()).Append("\n\n");
                            after = item.Seq;
                        }
                        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
                        await response.OutputStream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                        await response.OutputStream.FlushAsync().ConfigureAwait(false);
                    }
                })));
            }));
            _routes.Add(new("POST", "/commanders/{id}/act", ctx => Task.FromResult(WithSeat(ctx, seat =>
            {
                var (r, st, e) = Service().CommanderAct(seat, ctx.Body);
                return e is null ? Ok(r) : Fail(st, e);
            }))));
            _routes.Add(new("POST", "/commanders/{id}/mind", ctx =>
            {
                string? kind = ctx.Body?["kind"] is JsonValue kv && kv.TryGetValue(out string? k) ? k : null;
                string? mode = ctx.Body?["mode"] is JsonValue mv && mv.TryGetValue(out string? m) ? m : null;
                return RunMainResult(s => WithSeat(ctx, seat =>
                {
                    var (r, st, e) = s.CommanderSwitchMind(seat, kind, mode);
                    return e is null ? Ok(r) : Fail(st, e);
                }));
            }));

            // ⭐ rules S1-g — the minimal mission summary: every objective status on this node (replicated ones on a non-Brain node), the tree by Parent
            _routes.Add(new("GET", "/objectives", ctx =>
            {
                bool tree = ctx.Query("tree") is "1" or "true";
                return RunMain(s => s.GetObjectives(tree));
            }));

            // ⭐ rules V-4 (§00.10) — an instructor's / agent's runtime request to a rule entity, through the attribute write path
            _routes.Add(new("POST", "/objectives/{networkId}/control", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                string? request = ctx.Body?["request"] is System.Text.Json.Nodes.JsonValue rv && rv.TryGetValue<string>(out var rs) ? rs : null;
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().ControlObjective(id, request)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            // ⭐ CE-13428 (DESIGN_Scenario_Macros §1.1) — the instructor's incidents: the inject macros, and one inserted into the running exercise (the Game master's one-shot)
            _routes.Add(new("GET", "/incidents", ctx => RunMain(s => s.Incidents())));
            _routes.Add(new("POST", "/incidents/insert", async ctx =>
            {
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().InsertIncident(ctx.Body as System.Text.Json.Nodes.JsonObject)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            // ⭐ CE-2504 (DESIGN_Malfunctions.md §3) — the instructor's malfunction request to a device or a brain-hosted entity, through the attribute write path
            _routes.Add(new("POST", "/entities/{networkId}/malfunction", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var body = ctx.Body;
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().RequestMalfunction(id, body)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            // ⭐ CE-2380 part 2 — the outcome of a remote edit (applied / pending / refused + reason), by the requestId a write route answered with
            _routes.Add(new("GET", "/edits/{requestId}", async ctx =>
            {
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().GetEditOutcome(ctx.RouteValue("requestId"))).ConfigureAwait(false);
                if (error == null) return Ok(node);
                return Fail(error.StartsWith("No outcome known", StringComparison.Ordinal) ? 404 : 400, error);
            }));

            // ⭐ rules ② (§00.11a) — a live edit of a rule's params that keeps its state (the same write path as /control)
            _routes.Add(new("POST", "/objectives/{networkId}/edit", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var prm = ctx.Body?["params"];
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().EditObjective(id, prm)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            // Group L — Live Mutation / Fault Injection (ADA-BATCH-13)
            _routes.Add(new("GET", "/attributes/schema", _ =>
                Task.FromResult(Ok(Service().GetAttributesSchema()))));

            // ⭐ R-1 (AR-8) — the READ twins of the two write routes below: the vocabulary's attributes (through AttributeReaders) and a raw field (through ComponentJsonPath)
            _routes.Add(new("GET", "/entities/{networkId}/attributes", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                // ?path=a&path=b (the listener joins repeats with a comma; a path never contains one)
                var paths = ctx.Query("path")?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var (node, error, status) = await _jobQueue.RunOnMainThread(() => Service().GetEntityAttributes(id, paths)).ConfigureAwait(false);
                return error != null ? Fail(status, error, status == 404 ? DebugApiHints.Entity : null) : Ok(node);
            }));
            _routes.Add(new("GET", "/entities/{networkId}/field", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var path = ctx.Query("path");
                var (node, error, status) = await _jobQueue.RunOnMainThread(() => Service().GetEntityField(id, path)).ConfigureAwait(false);
                return error != null ? Fail(status, error, status == 404 ? DebugApiHints.Entity : null) : Ok(node);
            }));

            _routes.Add(new("POST", "/entities/{networkId}/attribute", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");

                // Accept patchJson as EITHER a JSON string OR a nested JSON object.
                string? patchJson = null;
                var patchJsonNode = ctx.Body?["patchJson"];
                if (patchJsonNode is System.Text.Json.Nodes.JsonValue jv)
                {
                    try { patchJson = jv.GetValue<string>(); }
                    catch { return Fail(400, "patchJson must be a JSON string or a JSON object."); }
                }
                else if (patchJsonNode is System.Text.Json.Nodes.JsonObject || patchJsonNode is System.Text.Json.Nodes.JsonArray)
                {
                    patchJson = patchJsonNode.ToJsonString();
                }

                if (string.IsNullOrWhiteSpace(patchJson))
                    return Fail(400, "patchJson is required.");
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().PatchEntityAttribute(id, patchJson!)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            _routes.Add(new("POST", "/entities/{networkId}/revive", async ctx =>   // ⭐ CE-11061 — the Unit form's Revive as a route
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var (node, error) = await _jobQueue.RunOnMainThread(() => Service().ReviveEntity(id)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));

            _routes.Add(new("POST", "/entities/{networkId}/component", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var componentType = ctx.Body?["componentType"]?.GetValue<string>();
                var patch         = ctx.Body?["patch"];
                if (string.IsNullOrWhiteSpace(componentType))
                    return Fail(400, "componentType is required.", DebugApiHints.Component);
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().EditEntityComponent(id, componentType!, patch)).ConfigureAwait(false);
                return error != null ? Fail(400, error, DebugApiHints.Component) : Ok(node);
            }));

            // ── CE-276 — descriptor ownership: read + transfer (NED nodes only) ───────────────
            _routes.Add(new("GET", "/entities/{networkId}/ownership", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().GetEntityOwnership(id)).ConfigureAwait(false);
                return OwnershipResult(node, error, id);
            }));
            _routes.Add(new("POST", "/entities/{networkId}/ownership/transfer", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().TransferEntityOwnership(id, ctx.Body)).ConfigureAwait(false);
                return OwnershipResult(node, error, id);
            }));

            // ── Group O — Variable addressing (MX1): the watch's own tuple, over HTTP ─────────
            //
            // A variable is addressed as (entity, asset, path) — never as a component and a byte
            // offset — so an agent reads and writes what the designer sees in the Details panel.
            // `asset` accepts the blueprint's NAME or its asset Guid, and may be omitted when the
            // entity carries exactly one blueprint.
            _routes.Add(new("GET", "/entities/{networkId}/variables", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                var asset = ctx.Query("asset");
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetEntityVariables(id, asset);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Variable)
                        : Ok(result);
                });
            }));

            _routes.Add(new("GET", "/entities/{networkId}/variable", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                var asset = ctx.Query("asset");
                var path  = ctx.Query("path");
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetEntityVariable(id, asset, path);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Variable)
                        : Ok(result);
                });
            }));

            // ⭐ STAGES, never writes through: the value lands on the next advancing tick, exactly as
            //   a Details-panel edit does. Answering 200 with pending:true is the honest report.
            _routes.Add(new("POST", "/entities/{networkId}/variable", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                var asset = ctx.Body?["asset"]?.GetValue<string>();
                var path  = ctx.Body?["path"]?.GetValue<string>();
                var value = ctx.Body?["value"];
                // ⭐ CE-1320 — with `owner`, ANY behaviour slot's params or variables (task · sop · paused · blueprint), no restart
                var owner = ctx.Body?["owner"]?.GetValue<string>();
                if (owner is not null)
                {
                    var behaviour  = ctx.Body?["behaviour"]?.GetValue<string>() ?? ctx.Body?["behavior"]?.GetValue<string>();
                    var part       = ctx.Body?["part"]?.GetValue<string>();
                    var role       = ctx.Body?["role"]?.GetValue<string>();
                    var paramsJson = ctx.Body?["paramsJson"] is { } pj ? (pj is System.Text.Json.Nodes.JsonValue jv && jv.TryGetValue<string>(out var str) ? str : pj.ToJsonString()) : null;
                    return RunMainResult(s =>
                    {
                        var (result, error, hintCategory) = s.StageSlotField(id, owner, behaviour, part, role, path, value, paramsJson);
                        return error != null
                            ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Variable)
                            : Ok(result);
                    });
                }
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.StageEntityVariable(id, asset, path, value);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Variable)
                        : Ok(result);
                });
            }));

            // ── Group Q — blueprint hot-attach (MX2) ──────────────────────────────────────────
            //
            // The runtime mechanism already exists; these publish the same lifecycle events the ingress
            // system consumes, so an attach behaves exactly as one authored in the editor would.
            _routes.Add(new("GET", "/blueprints", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetBlueprints();
                return error != null ? Fail(400, error, hintCategory ?? DebugApiHints.Blueprint) : Ok(result);
            })));

            _routes.Add(new("POST", "/entities/{networkId}/attach-blueprint", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                var blueprint  = ctx.Body?["blueprint"]?.GetValue<string>();
                var paramsJson = ctx.Body?["paramsJson"]?.ToJsonString();
                // A JSON object is accepted as well as a string — an agent should not have to escape.
                if (ctx.Body?["paramsJson"] is System.Text.Json.Nodes.JsonValue pv
                    && pv.TryGetValue<string>(out var raw)) paramsJson = raw;
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.AttachBlueprint(id, blueprint, paramsJson);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Blueprint)
                        : Ok(result);
                });
            }));

            _routes.Add(new("POST", "/entities/{networkId}/detach-blueprint", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                var blueprint = ctx.Body?["blueprint"]?.GetValue<string>();
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.DetachBlueprint(id, blueprint);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Blueprint)
                        : Ok(result);
                });
            }));

            // Q61-B/MX-035 — the instance blueprints currently attached to the entity (the slot table).
            _routes.Add(new("GET", "/entities/{networkId}/blueprints", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetEntityBlueprints(id);
                    return error != null
                        ? Fail(hintCategory == DebugApiHints.Entity ? 404 : 400, error, hintCategory ?? DebugApiHints.Blueprint)
                        : Ok(result);
                });
            }));

            // ── Group R — the entity state dump (MX3) ─────────────────────────────────────────
            _routes.Add(new("GET", "/entities/{networkId}/state", ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Task.FromResult(Fail(400, "Invalid networkId.", DebugApiHints.Entity));
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetEntityState(id);
                    return error != null ? Fail(404, error, hintCategory ?? DebugApiHints.Entity) : Ok(result);
                });
            }));

            // ── Group T — the panel snapshot, read (MX9) ──────────────────────────────────────
            //
            // The UI made machine-readable without pixels. ⚠ ROUTE ORDER MATTERS: TryMatch takes the
            // FIRST template whose segment count and literals match, so "_gizmo" must be registered
            // BEFORE "{panelId}" or it would be captured as a panel id.
            _routes.Add(new("GET", "/panels", _ => RunMain(s => s.GetPanels())));

            _routes.Add(new("GET", "/panels/_gizmo", ctx =>
            {
                int max = int.TryParse(ctx.Query("max"), out var m) ? m : 500;
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetGizmoFrame(max);
                    return error != null ? Fail(404, error, hintCategory ?? DebugApiHints.Panel) : Ok(result);
                });
            }));

            _routes.Add(new("GET", "/panels/{panelId}", ctx =>
            {
                var panelId = ctx.RouteValue("panelId");
                return RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.GetPanel(panelId);
                    return error != null ? Fail(404, error, hintCategory ?? DebugApiHints.Panel) : Ok(result);
                });
            }));

            // ── Group V — the AI-ASSET drive surface (cgf==editor slice 2) ────────────────────
            //
            // ⭐⭐⭐ 📄 DESIGN_Cgf_Editor_Sharing_Slice2_Open_Asset.md §3/§3a/§5. Discover · open ·
            //    switch tab · focus — the four verbs that make a POPULATED authoring panel reachable
            //    headlessly. ⛔ Before these, every asset panel could only ever be captured EMPTY.
            // ⚠ ROUTE ORDER: "/assets/open" (a literal) is registered BEFORE "/assets/{assetId}/open"
            //    — different segment counts, so neither can shadow the other, but the literal form is
            //    written first to make the intent obvious to the next reader.
            // ⭐⭐⭐ MD-006/MD-007 — the CLUSTER-WIDE dump, a second SURFACE on the built dump-diag
            //    pipeline. ⛔ Nothing is collected here; the intent is what the ExCon's Execute button
            //    publishes, and the status is the read model its results section renders.
            // ⚠ ROUTE ORDER: 3-segment literals; no "/cluster/{x}" pattern exists to shadow them.
            _routes.Add(new("POST", "/cluster/diagnostics/dump", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.TriggerClusterDump(ctx.Body);
                if (error == null) return Ok(result);
                // ⭐ 503 = this host cannot ask at all; 400 = the caller's request was malformed.
                return Fail(error.StartsWith("This host cannot", StringComparison.Ordinal) ? 503 : 400,
                            error, hintCategory);
            })));

            // ⭐⭐ CE-4002 — the membership routes (docs/DESIGN_Cluster_Membership_Use_Cases.md §3.1). 503 = this host
            //    has no master / no bus to ask; 400 = the caller's request was malformed.
            _routes.Add(new("GET", "/cluster/roster", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetClusterRoster();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));
            // ⭐ CE-4101 — a transition that OPENS a scenario / recording or LEAVES to Idle is the editor's door's decision: the cluster's check round first (only while editing), 409 over unsaved edits unless discardUnsaved
            _routes.Add(new("POST", "/cluster/transition", async ctx =>
            {
                var scenario = ctx.Body?["scenario"]?.ToString();
                DebugApiService.HttpUnsavedGate? gate = null;
                if (Enum.TryParse<Fdp.Toolkit.Orchestration.ClusterState>(ctx.Body?["target"]?.ToString(), ignoreCase: true, out var target)
                    && DebugApiService.TransitionMove(target, scenario) is not null)
                {
                    var (failure, resolved) = await ResolveUnsavedGateAsync(ctx, target is Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit or Fdp.Toolkit.Orchestration.ClusterState.OperatingLive ? scenario : null, target).ConfigureAwait(false);
                    if (failure is { } f) return f;
                    gate = resolved;
                }
                return await RunMainResult(s =>
                {
                    var (result, error, hintCategory) = s.RequestClusterTransition(ctx.Body, gate);
                    if (error == null) return Ok(result);
                    if (hintCategory == DebugApiService.ConflictHint) return Fail(409, error, DebugApiHints.Scenario);
                    return Fail(error.StartsWith("No subsystem", StringComparison.Ordinal) ? 503 : 400, error, hintCategory);
                }).ConfigureAwait(false);
            }));
            _routes.Add(new("POST", "/cluster/cancel", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.RequestClusterCancel(ctx.Body);
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No subsystem", StringComparison.Ordinal) ? 503 : 400, error, hintCategory);
            })));

            _routes.Add(new("GET", "/cluster/diagnostics/status", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetClusterDumpStatus();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            // ⭐ Node Features §7.1 ⑥ — the node's declared features, effective config and per-value source (this node only).
            _routes.Add(new("GET", "/features", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetFeatures();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            // ⭐ Player Join S1 — the Player's deploy flow: state, offers, and the request (404 on a node with no gameplay client).
            _routes.Add(new("GET", "/deploy", ctx => RunMainResult(s => { var (r, e, h, st) = s.Deploy(null, post: false, ctx.Query("station")); return e is null ? Ok(r) : Fail(st, e, h); })));
            _routes.Add(new("POST", "/deploy", ctx => RunMainResult(s => { var (r, e, h, st) = s.Deploy(ctx.Body, post: true); return e is null ? Ok(r) : Fail(st, e, h); })));

            // ⭐⭐ MD-002 — diagnostics live on the SHARED service so a cluster-limited node (a SimHost
            //    node) answers for its OWN kernel. 📄 DESIGN_Mcp_Diagnostics_Federation §1/§2.2.
            // ⭐ CE-3427 — what each world query costs in this PROCESS (terrain traces, navmesh, EQS templates and tests, cover, door scans)
            //   ⭐ R-4213 — the timer is OFF by default: ?enable=true|false switches it at runtime (the answer's "enabled" says which)
            _routes.Add(new("GET", "/diagnostics/queries", ctx => RunMainResult(s =>
            {
                if (ctx.Query("enable") is { Length: > 0 } en && bool.TryParse(en, out bool on)) Fdp.Toolkit.Diagnostics.QueryTimings.Enabled = on;
                return Ok(s.GetQueryTimings(string.Equals(ctx.Query("reset"), "true", StringComparison.OrdinalIgnoreCase)));
            })));

            // ⭐ CE-3427 N-1 — the off-frame state egress: its state, and the runtime switch (DESIGN_Egress_Change_Detection §7, O-F)
            _routes.Add(new("GET", "/diagnostics/egress", ctx => RunMainResult(s => ResultOf(s.EgressPipelines(null, post: false), unavailable: 400))));
            _routes.Add(new("POST", "/diagnostics/egress", ctx => RunMainResult(s => ResultOf(s.EgressPipelines(ctx.Body, post: true), unavailable: 400))));

            _routes.Add(new("GET", "/diagnostics/architecture", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetArchitecture(ctx.Query("subsystem"));
                if (error == null) return Ok(result);
                // ⭐ 503 = this host reports none at all; 404 = it reports some, but not the one asked for.
                return Fail(error.StartsWith("This host reports no", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            _routes.Add(new("GET", "/assets", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ListAssets();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            // ⭐⭐ MA-020 — the recipes POST /assets can create from. ⚠ ROUTE ORDER: a 2-segment LITERAL,
            //    and no "GET /assets/{assetId}" exists to shadow it (the id-addressed reads are all 3+).
            _routes.Add(new("GET", "/assets/recipes", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ListRecipes(ctx.Query("kind"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("This host wires no", StringComparison.Ordinal) ? 503 : 400,
                            error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/open", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.OpenAssetByPath(ctx.Body);
                if (error == null) return Ok(result);
                // ⭐ 503 = not wired; 400 = the caller's address was wrong or ambiguous. ⛔ Collapsing
                //   them would make a composition defect look like a bad request (the /perspective note).
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 400,
                            error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/open", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.OpenAssetById(ctx.RouteValue("assetId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            _routes.Add(new("GET", "/documents", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ListDocuments();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            _routes.Add(new("POST", "/documents/{assetId}/activate", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ActivateDocument(ctx.RouteValue("assetId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            // ⭐⭐ Slice 3 — save + reload. ⛔ THE COLLISION BOUNDARY (§8): node-authoring routes go in
            //    AQ56's own file and its own registration block, ⛔ never here.
            _routes.Add(new("POST", "/assets/{assetId}/save", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.SaveAsset(ctx.RouteValue("assetId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("This host wires no", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            // ⭐⭐ CE-1321 (BV-68) — the C# behaviour rebuild + hot swap. The rebuild is STARTED on the main thread and awaited here, off
            //   it: the swap itself is applied by the main loop's DrainPendingCallbacks, which a blocked main thread would never reach.
            _routes.Add(new("POST", "/ai/reload", async ctx =>
            {
                var run = await _jobQueue.RunOnMainThread(() => Service().RebuildAndReloadAi()).ConfigureAwait(false);
                return Ok(DebugApiService.AiReloadJson(await run.ConfigureAwait(false)));
            }));

            _routes.Add(new("POST", "/assets/{assetId}/reload", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ReloadAsset(ctx.RouteValue("assetId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("This host wires no", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            // ── Group W — the AI-ASSET AUTHORING surface (AQ56 / DESIGN_Mcp_Authoring.md) ────
            //
            // ⭐⭐⭐ Read-then-edit-by-guid: GET the graph with its IN-MEMORY ids, then mutate through the
            //    SAME command sink human editing uses. 📄 DESIGN_Mcp_Authoring.md §5/§6/§7.
            // ⚠ ROUTE ORDER: "/assets/{assetId}/graph" (3 segments) cannot shadow
            //    "/assets/{assetId}/graph/{verb}" (4 segments) — different lengths — but the read is
            //    written first because it is the one an agent must call before any of the others.
            // ⛔⛔ THE COLLISION BOUNDARY (§8), from this side: every handler below lives in
            //    DebugApiService.Authoring.cs. ⛔ Nothing here touches DebugApiService.Assets.cs.

            _routes.Add(new("GET", "/assets/{assetId}/graph", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ReadGraph(ctx.RouteValue("assetId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            _routes.Add(new("GET", "/assets/{assetId}/graph/catalog", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) =
                    s.ListGraphNodeKinds(ctx.RouteValue("assetId"), ctx.Query("filter"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/graph/nodes", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.AddGraphNode(ctx.RouteValue("assetId"), ctx.Body);
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/graph/links", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.AddGraphLink(ctx.RouteValue("assetId"), ctx.Body);
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/graph/params", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.SetGraphParam(ctx.RouteValue("assetId"), ctx.Body);
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/graph/remove", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.RemoveGraphElements(ctx.RouteValue("assetId"), ctx.Body);
                return AuthoringResult(result, error, hintCategory);
            })));

            // ── Group X — the UNION backbone, discovery and the editor command bus ───────────
            //
            // ⭐⭐⭐ 📄 DESIGN_Mcp_Authoring.md §10 (discovery) · §10.7 (UI commands) · §11 (the union).
            // ⚠ ROUTE ORDER: "/assets/{assetId}/graph/command" and "/assets/{assetId}/graph/catalog" are
            //   both 4 segments with distinct literals in the last one, so neither can shadow the other;
            //   "/assets/{assetId}/graph/catalog/{kind}" is 5 and cannot shadow either.

            _routes.Add(new("GET", "/assets/{assetId}/graph/command", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.DescribeGraphCommands(ctx.RouteValue("assetId"));
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets/{assetId}/graph/command", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ApplyGraphCommand(ctx.RouteValue("assetId"), ctx.Body);
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("GET", "/assets/{assetId}/graph/catalog/{kind}", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) =
                    s.GetNodeKindSchema(ctx.RouteValue("assetId"), ctx.RouteValue("kind"));
                return AuthoringResult(result, error, hintCategory);
            })));

            _routes.Add(new("GET", "/assets/{assetId}/graph/nodes/{nodeId}/properties", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) =
                    s.GetNodeProperties(ctx.RouteValue("assetId"), ctx.RouteValue("nodeId"));
                return AuthoringResult(result, error, hintCategory);
            })));

            // ⛔⛔ `/editor/commands`, NOT `/commands` — the latter has enumerated publishable FDP event
            //    types since Group F and `send_entity_command` depends on it. See the service's remarks.
            _routes.Add(new("GET", "/editor/commands", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.ListEditorCommands(ctx.Query("category"), ctx.Query("scope"));   // N-15 — ?scope=shell
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            _routes.Add(new("GET", "/editor/commands/{commandId}", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.DescribeEditorCommandById(ctx.RouteValue("commandId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No editor-command dispatcher", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            _routes.Add(new("POST", "/editor/commands/{commandId}/invoke", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) =
                    s.InvokeEditorCommand(ctx.RouteValue("commandId"), ctx.Body, ctx.Body?["scope"]?.GetValue<string>());   // N-15 — {"scope":"shell"}; ⭐ CE-4523 a POST reads its body (was ?scope=)
                if (error == null) return Ok(result);
                if (error.StartsWith(DebugApiService.HttpRefusedPrefix, StringComparison.Ordinal)) return Fail(403, error, hintCategory);   // ⭐ CE-4585
                if (error.StartsWith("No editor-command dispatcher", StringComparison.Ordinal))
                    return Fail(503, error, hintCategory);
                if (error.StartsWith("No editor command", StringComparison.Ordinal))
                    return Fail(404, error, hintCategory);
                // ⭐ A DISABLED command is a 409, not a 400: the request was well-formed and the id real —
                //   the editor's live state refuses it, and a caller can retry after changing that state.
                return Fail(error.Contains("is DISABLED right now", StringComparison.Ordinal) ? 409 : 400,
                            error, hintCategory);
            })));

            _routes.Add(new("POST", "/assets", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.CreateAsset(ctx.Body);
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("This host wires no", StringComparison.Ordinal) ? 503 : 400,
                            error, hintCategory);
            })));

            // ⭐ Scenario authoring = world manipulation (Q56-C). This is the ONE op the existing
            //   /entities/* set was missing — place/configure/assign already had routes, delete did not.
            _routes.Add(new("DELETE", "/entities/{networkId}", ctx => RunMainResult(s =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var netId))
                    return Fail(400, "networkId must be a number. List entities with GET /entities.",
                                DebugApiHints.Entity);
                var (result, error, hintCategory) = s.DeleteEntity(netId);
                return error != null ? Fail(404, error, hintCategory) : Ok(result);
            })));

            _routes.Add(new("POST", "/panels/{panelId}/focus", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.FocusPanel(ctx.RouteValue("panelId"));
                if (error == null) return Ok(result);
                return Fail(error.StartsWith("No AI-asset shell", StringComparison.Ordinal) ? 503 : 404,
                            error, hintCategory);
            })));

            // ── N0 — the perspective, read and switched ───────────────────────────────────────
            //
            // ⭐⭐⭐ This is what makes three of the four editor perspectives reachable at all: a panel
            //    publishes only when its draw runs, and only the ACTIVE perspective draws.
            // ⚠ ROUTE ORDER: "/perspectives" (GET, plural) and "/perspective" (POST, singular) are
            //    different templates with different verbs, so neither can shadow the other.
            _routes.Add(new("GET", "/perspectives", _ => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.GetPerspectives();
                return error != null ? Fail(503, error, hintCategory) : Ok(result);
            })));

            _routes.Add(new("POST", "/perspective", ctx => RunMainResult(s =>
            {
                var (result, error, hintCategory) = s.SwitchPerspective(ctx.Body);
                // ⭐ 503 means "not wired" and 400 means "you asked for a perspective that does not
                //   exist" — ⛔ collapsing them would make a composition-root defect look like a bad
                //   request, which is the reading error that costs an afternoon.
                if (error == null) return Ok(result);
                // ⭐ CE-4094 — 409 = "the window manager refused it" (the Start perspective shows): a state conflict, not a bad request.
                return Fail(error.StartsWith("No perspective access", StringComparison.Ordinal) ? 503
                          : error.StartsWith(DebugApiService.RefusedPrefix, StringComparison.Ordinal) ? 409 : 400,
                            error, hintCategory);
            })));

            // Group M — Focus + Annotations (ADA-BATCH-14)
            _routes.Add(new("POST", "/entities/{networkId}/focus", async ctx =>
            {
                if (!int.TryParse(ctx.RouteValue("networkId"), out var id))
                    return Fail(400, "Invalid networkId.");
                var node = await _jobQueue.RunOnMainThread(() => Service().FocusEntity(id)).ConfigureAwait(false);
                return Ok(node);
            }));

            _routes.Add(new("POST", "/annotations", async ctx =>
            {
                var (node, error) = await _jobQueue.RunOnMainThread(() =>
                    Service().AddAnnotation(ctx.Body)).ConfigureAwait(false);
                return error != null ? Fail(400, error) : Ok(node);
            }));
        }

        /// <summary>
        /// ⭐⭐⭐ <b>One handler, two modes</b> — <c>target</c> is <c>OperatingEdit</c> or <c>OperatingLive</c>.
        /// 📄 <c>MCP_Integration.md</c> § Group U. ⛔ Not two handlers: the readiness contract is identical and
        /// duplicating it is how the two modes would drift apart.
        /// </summary>
        /// <summary>⭐ N5 — <c>POST /scenario/new {name, recipe | terrain}</c>.</summary>
        private async Task<RouteResult> HandleScenarioNew(RequestContext ctx)
        {
            var name    = ctx.Body?["name"]?.GetValue<string>();
            var recipe  = ctx.Body?["recipe"]?.GetValue<string>();
            var terrain = ctx.Body?["terrain"]?.GetValue<string>();
            if (string.IsNullOrWhiteSpace(name)) return Fail(400, "name is required.", DebugApiHints.Scenario);
            if (string.IsNullOrWhiteSpace(recipe) == string.IsNullOrWhiteSpace(terrain))
                return Fail(400, "send exactly one of recipe (a name from GET /assets/recipes) or terrain (a blank scenario on that terrain).", DebugApiHints.Scenario);

            if (!string.IsNullOrWhiteSpace(recipe))   // ⭐ one creator: the New-Asset path the editor's picker uses
                return await RunMainResult(s =>
                {
                    var (result, error, hint) = s.CreateAsset(new JsonObject { ["kind"] = "Scenario", ["name"] = name, ["recipe"] = recipe });
                    return error == null ? Ok(result) : Fail(error.StartsWith("This host wires no", StringComparison.Ordinal) ? 503 : 400, error, hint);
                }).ConfigureAwait(false);

            Guid request;
            try { request = await _jobQueue.RunOnMainThread(() => Service().RequestBlankScenario(name!, terrain!)).ConfigureAwait(false); }
            catch (Hrot.Presentation.DebugApi.NotSupportedHereException e) { return Fail(501, e.Message, DebugApiHints.Scenario); }

            var sw = System.Diagnostics.Stopwatch.StartNew();
            var wait = new Hrot.UI.Common.Map3D.Director.LoadWait();
            string? gaveUp = null;
            while (gaveUp == null)
            {
                var phase = await _jobQueue.RunOnMainThread(() => Service().LoadPhaseOf(request)).ConfigureAwait(false);
                if (phase is { Phase: "Failed" } refused) return Fail(409, $"Scenario '{name}' was not created: {refused.Reason}", DebugApiHints.Scenario);
                if (phase is null || phase.Value.Phase == "Loaded")   // written (or a host with no cluster view: nothing to wait on)
                {
                    var load = await _jobQueue.RunOnMainThread(() => Service().LoadScenarioEdit(name!)).ConfigureAwait(false);
                    if (load?["refused"] is JsonValue r && r.TryGetValue(out string? why))
                        return Fail(409, $"Scenario '{name}' was created but not opened: {why}", DebugApiHints.Scenario);
                    return Ok(new JsonObject { ["created"] = name, ["terrain"] = terrain, ["requestId"] = request.ToString(), ["loading"] = name,
                                               ["note"] = "an empty scenario on the terrain, saved; GET /status shows the load" });
                }
                await Task.Delay(50).ConfigureAwait(false);
                var (progress, count) = await LoadSignalAsync().ConfigureAwait(false);
                gaveUp = wait.GiveUp(sw.Elapsed.TotalSeconds, progress, count);
            }
            return Fail(504, $"Scenario '{name}': the master did not answer the create: {gaveUp}.", DebugApiHints.Scenario);
        }

        private async Task<RouteResult> HandleScenarioLoad(RequestContext ctx, Fdp.Toolkit.Orchestration.ClusterState target)
        {
            var name = ctx.Body?["name"]?.GetValue<string>();

            // ⭐⭐ CE-4091 (AQ108 D7, D22) — {recorded: <exerciseId>}: open the recording's scenario copy as a NEW scenario for editing. The name it
            //   loads under is derived from the id (RecordedScenarioNames); the master's prefetch resolves it to the copy. ⛔ Edit only, and instead
            //   of a name: the original scenario folder and the recording are never written.
            if (ctx.Body?["recorded"] is { } recordedNode)
            {
                if (target != Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit)
                    return Fail(400, "recorded is for POST /scenario/load/edit: a recording's scenario copy opens for editing, never straight into a run.", DebugApiHints.Scenario);
                if (!string.IsNullOrWhiteSpace(name))
                    return Fail(400, "send either name or recorded, not both.", DebugApiHints.Scenario);
                var (recordedName, recordedError, recordedHint, recordedStatus) = await _jobQueue
                    .RunOnMainThread(() => Service().RecordedScenarioName(recordedNode is JsonValue rv && rv.TryGetValue(out string? rs) ? rs : recordedNode.ToJsonString()))
                    .ConfigureAwait(false);
                if (recordedError is not null) return Fail(recordedStatus, recordedError, recordedHint);
                name = recordedName;
            }

            if (string.IsNullOrWhiteSpace(name))
                return Fail(400, "name is required (or recorded: an exercise id, on load/edit).");

            // ⭐⭐ CE-4093 (AQ108 D22) — at the TOP: a load would lose the edits, so the master's check round runs first (ONE helper for both modes)
            var (unsavedFailure, unsavedGate) = await ResolveUnsavedGateAsync(ctx, name!, target).ConfigureAwait(false);
            if (unsavedFailure is { } unsaved) return unsaved;

            bool waitForReady = ctx.Body?["waitForReady"]?.GetValue<bool>() ?? false;
            bool startPaused  = ctx.Body?["startPaused"]?.GetValue<bool>() ?? true;   // Q86 §4-G: a property of the load
            string? scenarioArgs = ctx.Body?["args"] is System.Text.Json.Nodes.JsonObject argsObj ? argsObj.ToJsonString() : null;   // ⭐ macros S3a ⑦ / debt A5 (SR-41) — a live AND an edit load
            // ⭐ CE-3375 (presets §4) — {"preset": "Night attack"}: the preset's args (its overrides + $variant) through the ONE resolver; ⛔ not with args / variant
            if (ctx.Body?["preset"] is System.Text.Json.Nodes.JsonValue presetNode && presetNode.TryGetValue<string>(out var presetName) && !string.IsNullOrWhiteSpace(presetName))
            {
                if (scenarioArgs is not null || ctx.Body?["variant"] is not null)
                    return Fail(400, "send either preset or args / variant, not both: a preset IS a set of args and a variant.", DebugApiHints.Scenario);
                var (presetArgs, presetError) = await _jobQueue.RunOnMainThread(() => Service().PresetArgs(name!, presetName)).ConfigureAwait(false);
                if (presetError is not null) return Fail(404, presetError, DebugApiHints.Scenario);
                scenarioArgs = presetArgs;
            }
            // ⭐ AQ108 D22/D24 — {"variant": n | "random"}: a number is the run's variant ($variant, 0 = as authored); "random" or absent leaves it to the
            //   live intent's default draw (ScenarioLoadSequence.LiveLoadIntent). It overrides a $variant inside args.
            switch (ctx.Body?["variant"])
            {
                case null: break;
                case System.Text.Json.Nodes.JsonValue vv when vv.TryGetValue<int>(out int vn):
                {
                    var o = scenarioArgs is null ? new System.Text.Json.Nodes.JsonObject() : (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(scenarioArgs)!;
                    o[Fdp.Toolkit.Scenario.ScenarioVariants.ArgName] = vn;
                    scenarioArgs = o.ToJsonString();
                    break;
                }
                case System.Text.Json.Nodes.JsonValue vs when vs.TryGetValue<string>(out var s) && s == "random":
                    if (scenarioArgs is not null && System.Text.Json.Nodes.JsonNode.Parse(scenarioArgs) is System.Text.Json.Nodes.JsonObject ro && ro.Remove(Fdp.Toolkit.Scenario.ScenarioVariants.ArgName))
                        scenarioArgs = ro.ToJsonString();
                    break;
                default:
                    return Fail(400, "variant is a number (0 = as authored) or \"random\"");
            }

            // ⭐ CE-4099 (AQ108 §4c A7) — {"recoverAutosave": true}: the scenario's autosave instead of its saved file (an edit load only)
            bool recoverAutosave = ctx.Body?["recoverAutosave"] is System.Text.Json.Nodes.JsonValue rv && rv.TryGetValue<bool>(out bool rb) && rb;
            if (recoverAutosave && target != Fdp.Toolkit.Orchestration.ClusterState.OperatingEdit)
                return Fail(400, "recoverAutosave opens a scenario for editing: send it to /scenario/load/edit", DebugApiHints.Scenario);

            // ⭐ The count BEFORE the request: with CE-295's unload-first the world empties during the unload, which is
            //   the edge the readiness check needs to see.
            int? countBeforeLoad = await _jobQueue.RunOnMainThread(() => Service().WorldEntityCountOrNull())
                                                 .ConfigureAwait(false);

            var requested = await _jobQueue.RunOnMainThread(() =>
                target == Fdp.Toolkit.Orchestration.ClusterState.OperatingLive
                    ? Service().LoadScenarioLive(name!, startPaused, gate: unsavedGate, scenarioArgsJson: scenarioArgs)
                    : Service().LoadScenarioEdit(name!, unsavedGate, scenarioArgs, recoverAutosave)).ConfigureAwait(false);

            // ⭐⭐ CE-4101 — a load the editor's door REFUSED (unsaved edits it would lose) answers 409 with the door's text (D22: today's status and words)
            if (requested?["refused"] is JsonValue refused && refused.TryGetValue(out string? refusalText))
                return Fail(409, refusalText!, DebugApiHints.Scenario);

            // ⭐⭐ CE-295 — from Live or Edit the shared sequence asked for Idle first; the load itself goes out once the
            //   cluster reports Idle. This route pumps it (with or without waitForReady), so a load is never left waiting.
            bool unloadFirst = requested?["unloadFirst"]?.GetValue<bool>() ?? false;
            if (unloadFirst)
            {
                var unload = System.Diagnostics.Stopwatch.StartNew();
                bool sent = false;
                var idleWait = new Hrot.UI.Common.Map3D.Director.LoadWait();
                string? idleGaveUp = null;
                while (!sent && idleGaveUp == null)
                {
                    sent = await _jobQueue.RunOnMainThread(() => Service().PumpScenarioLoad()).ConfigureAwait(false);
                    if (sent) break;
                    await Task.Delay(50).ConfigureAwait(false);
                    var (progress, count) = await LoadSignalAsync().ConfigureAwait(false);
                    idleGaveUp = idleWait.GiveUp(unload.Elapsed.TotalSeconds, progress, count);
                }
                if (!sent)
                    return Fail(504, $"Scenario '{name}': the cluster did not reach Idle (the unload before the load): {idleGaveUp}.");
            }

            if (!waitForReady)
                return Ok(new JsonObject
                {
                    ["loading"] = name,
                    ["awaited"] = false,
                    ["target"]  = target.ToString(),
                    ["via"]     = requested?["via"]?.GetValue<string>(),
                    ["stoppedRun"] = requested?["stoppedRun"]?.DeepClone(),
                });

            // ⭐⭐⭐ READINESS IS AN EDGE, NOT A LEVEL — the rule (state = target AND the world seen changing AND settled, with the
            //    grace fallback for a count that never moves) lives in ONE place since CE-4038 B4: ScenarioReadyProbe, which the film
            //    director's runner polls too. 📄 See DebugApiService.WorldEntityCount for the measurement that made it an edge.
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var probe = new Hrot.UI.Common.Map3D.Director.ScenarioReadyProbe(unloadFirst
                ? countBeforeLoad
                : await _jobQueue.RunOnMainThread(() => Service().WorldEntityCountOrNull()).ConfigureAwait(false));

            // ⭐⭐ CE-3354 ④ (R-3075, design §11.10a) — and the load REQUEST's outcome over the whole cluster: ready only once the master said Success
            //   (every node's load chain resolved — a map-in-load node's 3-D map included); a failure answers 409 with the master's reason at once.
            //   ⛔ The state alone is not "loaded": the master advances it at the round's start. A host with no cluster view keeps today's rule.
            Guid? loadRequest = Guid.TryParse(requested?["requestId"]?.GetValue<string>(), out var rid) ? rid : null;
            bool settled = false;
            var readyWait = new Hrot.UI.Common.Map3D.Director.LoadWait();
            string? notReady = null;
            while (notReady == null)
            {
                var (ready, count, phase) = await _jobQueue
                    .RunOnMainThread(() => (Service().PollClusterStateIs(target), Service().WorldEntityCountOrNull(),
                                            loadRequest is { } lr ? Service().LoadPhaseOf(lr) : null))
                    .ConfigureAwait(false);

                if (phase is { Phase: "Failed" } failed)
                    return Fail(409, $"Scenario '{name}' failed to load: {failed.Reason}", DebugApiHints.Scenario);
                settled |= probe.Observe(ready, count, sw.Elapsed.TotalSeconds);
                if (settled && (phase is null || phase.Value.Phase == "Loaded"))
                    return Ok(new JsonObject
                    {
                        ["loaded"]      = name,
                        ["awaited"]     = true,
                        ["target"]      = target.ToString(),
                        ["entityCount"] = count,
                        ["requestId"]   = loadRequest?.ToString(),   // ⭐ CE-3354 ④ — the request GET /status.load follows
                        // ⭐ Reported so a caller can tell a genuine edge from the grace fallback — a load
                        //   that only ever passed on grace is worth knowing about.
                        ["sawWorldChange"] = probe.SawWorldChange,
                        ["hadWorldAnchor"] = probe.HadWorldAnchor,
                        // ⭐ CE-1025 — the run this load stopped ("a live run" / "a dry run"), or null (non-interactive: no prompt).
                        ["stoppedRun"] = requested?["stoppedRun"]?.DeepClone(),
                    });
                await Task.Delay(50).ConfigureAwait(false);
                var (progress, _) = await LoadSignalAsync().ConfigureAwait(false);
                notReady = readyWait.GiveUp(sw.Elapsed.TotalSeconds, progress, count ?? -1);
            }
            return Fail(504, $"Scenario '{name}' did not reach a settled {target}: {notReady} "
                           + $"({probe.Polls} polls, entityCount {probe.LastCount}, "
                           + $"sawWorldChange={probe.SawWorldChange}, hadWorldAnchor={probe.HadWorldAnchor}). "
                           // ⭐ CE-4087 — a load needs a Brain and a MuscleGround node; the master WAITS for them, then refuses. The
                           //   reason ("waiting for: MuscleGround (SimHost)") is on the node that hosts the master.
                           + "If the cluster has no node with a required role (Brain, MuscleGround) the master holds the load and refuses it "
                           + "after its wait: read load.notice in GET /cluster/roster on the orchestrator.");
        }

        /// <summary>
        /// ⭐⭐ CE-4093 (AQ108 D20) — runs ONE check round through the master and waits for its answer, polled through the main-thread queue (the master and the
        /// read model are ticked there). Returns the outcome, or the failure to send (no master reachable, or this host shut down while it waited).
        /// <para>⭐⭐ <b>CE-3340 ⑤ (R-4001) — NO deadline of its own.</b> The master ALWAYS ends the round: a node that dies is ejected on its heartbeat timeout
        /// and <c>ClusterMaster.DropFromInFlightRounds</c> completes the round on the nodes that remain (measured:
        /// <c>ClusterMasterUnsavedCheckTests.ARoundWhoseNodeIsEjected_StillCompletes_OnTheNodesThatRemain</c>), so the answer arrives within the heartbeat
        /// timeout — the one time limit in the protocol. ⛔ The earlier fixed 15 s answered 504 to a valid round that was merely waiting for that. The wait is
        /// bounded only by this host's lifetime (<see cref="_shutdown"/>, cancelled by <see cref="Dispose"/>): an <see cref="HttpListener"/> raises no per-request
        /// abort signal, so a client that gave up leaves at most this poll (one queued main-thread read per 20 ms) until the round — which always ends — answers.</para>
        /// </summary>
        private async Task<(Fdp.Toolkit.Orchestration.UnsavedCheckOutcome? Outcome, RouteResult? Failure)> RunCheckRoundAsync()
        {
            var started = await _jobQueue.RunOnMainThread(() => Service().StartUnsavedCheck()).ConfigureAwait(false);
            if (started.Error != null)
                return (null, Fail(started.Error.StartsWith("No subsystem", StringComparison.Ordinal) ? 503 : 400, started.Error, started.HintCategory));
            // ⭐ CE-1440 — the wait is the shared asker's (the toolbar's move polls the same object per frame)
            var outcome = await Service().UnsavedAsker.WaitAsync(started.RequestId, job => _jobQueue.RunOnMainThread(job), _shutdown.Token).ConfigureAwait(false);
            if (outcome is not null) return (outcome, null);
            return (null, Fail(503, "The debug API host shut down before the unsaved-changes check was answered.", DebugApiHints.Scenario));
        }

        /// <summary><c>POST /scenario/check-unsaved</c> — <c>{changed, changedNodes}</c>, the master's check round; 409 when the cluster is not open for editing.</summary>
        private async Task<RouteResult> HandleCheckUnsaved()
        {
            var (outcome, failure) = await RunCheckRoundAsync().ConfigureAwait(false);
            if (failure is not null) return failure.Value;
            if (outcome!.Result is not { } r)
                return Fail(outcome.Refusal == Fdp.Toolkit.Orchestration.UnsavedCheckOutcome.NotEditingReason ? 409 : 502,
                            outcome.Refusal ?? "the cluster did not answer the check.", DebugApiHints.Scenario);
            var nodes = new JsonArray();
            foreach (var n in r.ChangedNodes) nodes.Add(n);
            return Ok(new JsonObject { ["changed"] = r.Changed, ["changedNodes"] = nodes });
        }

        /// <summary>
        /// ⭐⭐ CE-4093 (AQ108 D22) → ⭐⭐ <c>CE-4101</c> — runs the master's check round for a move that would LOSE edits — a Live load always; an Edit load of ANOTHER scenario (reloading the one open is the harnesses' "start over",
        /// and the load of a scenario is not the loss D22 names); a stop (<paramref name="name"/> <see langword="null"/>) — and hands the verdict to the editor's door (<see cref="DebugApiService.HttpUnsavedGate"/>), which makes the
        /// DECISION and refuses with the 409 text through its <c>RefusingAsker</c>. ⛔ No decision here: this only asks the cluster (no deadline, R-4001) — and only while the cluster is open for editing and this host can see the master's
        /// answer; nothing is asked in Idle, a preview, a live run or a replay (the world there is not the scenario's). <c>discardUnsaved: true</c> in the body skips the round.
        /// </summary>
        private async Task<(RouteResult? Failure, DebugApiService.HttpUnsavedGate? Gate)> ResolveUnsavedGateAsync(RequestContext ctx, string? name, Fdp.Toolkit.Orchestration.ClusterState target)
        {
            if (ctx.Body?["discardUnsaved"] is JsonValue d && d.TryGetValue(out bool discard) && discard)
                return (null, new DebugApiService.HttpUnsavedGate(Hrot.UI.Common.RunMode.UnsavedAnswer.Unchanged, null, Discard: true));
            bool gated = await _jobQueue.RunOnMainThread(() =>
            {
                var s = Service();
                if (!s.IsEditingScenario || !s.ObservesUnsavedChecks) return false;
                return target == Fdp.Toolkit.Orchestration.ClusterState.OperatingLive || name is null
                    || !string.Equals(s.LoadedScenarioNameOrNull(), name, StringComparison.OrdinalIgnoreCase);
            }).ConfigureAwait(false);
            if (!gated) return (null, null);

            var (outcome, failure) = await RunCheckRoundAsync().ConfigureAwait(false);
            if (failure is not null) return (failure, null);
            if (outcome!.Result is not { Changed: true } changed) return (null, null);   // unchanged — or the master refused (the state moved): nothing to lose
            return (null, new DebugApiService.HttpUnsavedGate(Hrot.UI.Common.RunMode.UnsavedAnswer.Changed, string.Join(",", changed.ChangedNodes), Discard: false));
        }

        /// <summary>⭐ CE-4326 — <c>POST /preview/enter {preset}</c>: the open scenario's preset resolved through the ONE resolver (<c>PresetArgs</c>), then the same Preview.</summary>
        private async Task<RouteResult> PresetPreview(RequestContext ctx, bool startPaused, string presetName)
        {
            var (args, error) = await _jobQueue.RunOnMainThread(() =>
            {
                var s = Service();
                return s.LoadedScenarioNameOrNull() is { } open ? s.PresetArgs(open, presetName) : (null, "no scenario is open: a preset belongs to the open scenario");
            }).ConfigureAwait(false);
            if (error is not null) return Fail(404, error, DebugApiHints.Scenario);
            return await PublishAndAwait(ctx, s => s.EnterPreview(startPaused, args), Fdp.Toolkit.Orchestration.ClusterState.OperatingPreview).ConfigureAwait(false);
        }

        private DebugApiService Service()
            => _service ?? throw new InvalidOperationException("Debug API service not attached yet.");

        /// <summary>A service answer as a route result: 503 when no node here reaches the master, else 400 for a bad request.</summary>
        private static RouteResult ResultOf((JsonNode? Result, string? Error, string? HintCategory) r, int unavailable)
        {
            if (r.Error == null) return Ok(r.Result);
            // ⭐ CE-4090 (AQ108 D14, §5a) — "this run was not recorded" is a STATE conflict (the same request is fine on a recorded run): 409, not 400
            if (Fdp.Toolkit.Orchestration.RunRecordingGates.IsConflict(r.Error)) return Fail(409, r.Error, r.HintCategory);
            if (r.HintCategory == DebugApiService.ConflictHint) return Fail(409, r.Error, DebugApiHints.Scenario);   // ⭐ CE-4101 — the door refused
            return Fail(r.Error.StartsWith("No subsystem", StringComparison.Ordinal) ? unavailable : 400, r.Error, r.HintCategory);
        }

        /// <summary>
        /// ⭐ R-3052…R-3055 — publishes one master intent (main thread) and, with <c>waitForReady: true</c>, waits until the cluster
        /// reports <paramref name="waitFor"/> (like the scenario loads). ⚠ The state is the cluster's — the planner's intermediate states
        /// pass on the way.
        /// </summary>
        private async Task<RouteResult> PublishAndAwait(RequestContext ctx,
            Func<DebugApiService, (JsonNode? Result, string? Error, string? HintCategory)> publish,
            Fdp.Toolkit.Orchestration.ClusterState? waitFor)
        {
            var r = await _jobQueue.RunOnMainThread(() => publish(Service())).ConfigureAwait(false);
            if (r.Error != null || waitFor is null) return ResultOf(r, unavailable: 503);
            bool wait = ctx.Body?["waitForReady"]?.GetValue<bool>() ?? false;
            if (!wait || r.Result?["published"]?.GetValue<bool>() != true) return Ok(r.Result);

            // ⭐⭐ CE-1950 — and the ROUND's outcome, as the scenario loads follow theirs (CE-3354 ④, the same LoadPhaseOf): the master advances the
            //   state at the round's START, so the state alone is not "done" — a replay that failed to open on a node read OperatingReplay 1 s later
            //   and answered ok. ⭐ Failed ⇒ 409 with the node's reason at once; reached is ok only once the master said Success (a host with no
            //   cluster view keeps the state-only rule).
            Guid? round = Guid.TryParse(r.Result?["transactionId"]?.GetValue<string>(), out var tx) ? tx : null;
            var sw = Stopwatch.StartNew();
            var roundWait = new Hrot.UI.Common.Map3D.Director.LoadWait();
            string? gaveUp = null;
            while (gaveUp == null)
            {
                var (reached, phase) = await _jobQueue.RunOnMainThread(() =>
                    (Service().PollClusterStateIs(waitFor.Value), round is { } id ? Service().LoadPhaseOf(id) : null)).ConfigureAwait(false);
                var (done, failure) = RoundSettled(reached, phase);
                if (failure != null)
                    return Fail(409, $"The cluster did not reach {waitFor.Value}: {failure}", DebugApiHints.Scenario);
                if (done)
                {
                    if (r.Result is JsonObject o) { o["awaited"] = true; o["reached"] = waitFor.Value.ToString(); }
                    return Ok(r.Result);
                }
                await Task.Delay(50).ConfigureAwait(false);
                var (progress, count) = await LoadSignalAsync().ConfigureAwait(false);
                gaveUp = roundWait.GiveUp(sw.Elapsed.TotalSeconds, progress, count);
            }
            return Fail(504, $"The cluster did not reach {waitFor.Value}: {gaveUp}.");
        }

        /// <summary>
        /// ⭐ <c>CE-1950</c> — one poll of a publishing route's wait: the round FAILED (⇒ its reason), or it is done (the state reached AND the master answered
        /// Success; with no cluster view the state alone), or not yet. The ONE rule <see cref="PublishAndAwait"/> applies — <c>TheClusterMembershipRoutesTests</c> rails it.
        /// </summary>
        internal static (bool Done, string? Failure) RoundSettled(bool reached, (string Phase, string? Reason)? phase)
            => phase is { Phase: "Failed" } f ? (false, f.Reason ?? "the round failed")
             : (reached && (phase is null || phase.Value.Phase == "Loaded"), null);

        /// <summary>⭐ How long the ack-gate waits before calling the cluster stuck. Generous: a lockstep tick
        /// over DDS is milliseconds, so anything near this is a real stall, not slowness.</summary>
        private const double StepAckTimeoutSeconds = 20.0;

        /// <summary>
        /// ⭐⭐⭐ <b>Waits until the master reports the step acknowledged cluster-wide.</b> Returns
        /// <see langword="null"/> on success, or the failure result to send.
        ///
        /// <para>⭐ <b>Polled through the main-thread queue</b>, so each read is a consistent observation
        /// between frames — ⛔ never a direct cross-thread field read of the controller.</para>
        ///
        /// <para>⭐⭐ <b>In editor mode the first read is already <c>false</c></b> *(empty slave roster)*, so
        /// this costs one queued job and returns — ⚠ the same code path in both modes, deliberately.</para>
        ///
        /// <para>⛔⛔ A timeout is a <b>FAILURE</b>, not a shrug: it means a roster node never acknowledged,
        /// and every read after it would describe a half-stepped cluster. 📌 Reporting it as 504 with the
        /// elapsed time is what makes that visible instead of flaky.</para>
        /// </summary>
        /// <summary>
        /// ⭐⭐⭐ <b>Blocks until the issued step has LANDED: the master is not mid-barrier AND the clock moved.</b>
        ///
        /// <para>⛔⛔ <b>Why the ACK flag alone is not a gate.</b> 📐 Measured <c>2026-08-24</c>, <c>--mode all</c>,
        /// paused, one step: <c>isAwaitingStepAcks</c> read <c>false</c> 2 ms after issuing and <c>totalTime</c>
        /// was UNCHANGED; the tick appeared ~0.5 s later. ⇒ the flag was <c>false</c> because the master had not
        /// STARTED — the step is published as an intent that crosses DDS. ⭐ A wait on
        /// <c>!IsAwaitingStepAcks</c> therefore returned having confirmed nothing at all, which is worse than no
        /// gate: it looks like a guarantee. 📌 The same level-vs-edge defect as the scenario-load readiness race,
        /// found the same way.</para>
        ///
        /// <para>⭐⭐ <b>The fix is an AND with a MONOTONE observable</b> rather than an edge on the flag. An
        /// edge-trigger *("wait for awaiting to go true, then false")* cannot work in both hosts: the editor's
        /// standalone master has an EMPTY roster and is never observably awaiting, so phase one would always
        /// time out. ⭐ Clock progress is the one signal that means the same thing in both — a step that landed
        /// moved it.</para>
        ///
        /// <para>⚠ <b>Degrades deliberately:</b> when the host offers no clock *(IG / ExCon — <c>TotalTimeOrNull</c>
        /// is <see langword="null"/>)* there is no progress to anchor on, so this falls back to the flag alone and
        /// says so in the timeout text. ⛔ Those perspectives answer <c>501</c> before reaching here today; the
        /// fallback exists so a future clockless-but-drivable host degrades rather than hanging for 20 s.</para>
        ///
        /// <para>⚠ <c>count &gt; 1</c> is gated as "at least one tick, and the barrier drained" — the master
        /// stays in <c>Stepping</c> until every requested tick is acknowledged, so the flag covers the remainder
        /// without this needing to know the tick length.</para>
        /// </summary>
        /// <summary>
        /// ⭐⭐⭐ <b><c>CE-104</c> — waits until the pause has actually taken effect cluster-wide.</b> Returns
        /// <see langword="null"/> on success, or the failure result to send.
        ///
        /// <para>⭐ <b>The observable is <c>isPaused</c> itself</b>, polled through the main-thread queue so each
        /// read is a consistent between-frames observation. ⛔ Not the clock: a paused clock and a stalled clock
        /// look identical, so clock-progress cannot prove a pause the way it proves a step.</para>
        ///
        /// <para>⚠ <b>Degrades deliberately:</b> a host that cannot report <c>isPaused</c> *(no time controller —
        /// the read answers <see langword="null"/>)* has nothing to confirm, so this returns immediately rather
        /// than hanging for the timeout. ⛔ Such hosts answer 501 before reaching here today.</para>
        ///
        /// <para>⛔ A timeout is a FAILURE with the elapsed time named — a pause that never lands means the
        /// barrier is stuck, and every later read would describe a cluster that is neither running nor
        /// paused.</para>
        /// </summary>
        private async Task<RouteResult?> AwaitPausedAsync()
        {
            var sw = Stopwatch.StartNew();

            while (true)
            {
                var paused = await _jobQueue
                    .RunOnMainThread(() => Service().IsPausedOrNull())
                    .ConfigureAwait(false);

                if (paused is null) return null;   // nothing to confirm on this host
                if (paused.Value)   return null;

                if (sw.Elapsed.TotalSeconds > StepAckTimeoutSeconds)
                    return Fail(504,
                        $"Pause was issued but isPaused was still false after {StepAckTimeoutSeconds:0}s — "
                      + "the cluster pause barrier appears stuck (see GET /logs?level=Warning).");

                await Task.Delay(15).ConfigureAwait(false);
            }
        }

        private async Task<RouteResult?> AwaitStepLandedAsync(double? before)
        {
            var sw = Stopwatch.StartNew();
            bool sawBarrier = false;

            while (true)
            {
                var (awaiting, now) = await _jobQueue
                    .RunOnMainThread(() => (Service().IsAwaitingStepAcks, Service().TotalTimeOrNull()))
                    .ConfigureAwait(false);

                if (awaiting) sawBarrier = true;

                // ⭐ No anchor (clockless host, or the clock vanished mid-step) ⇒ the flag is all there is.
                bool advanced = before is null || now is null || now.Value > before.Value;

                if (!awaiting && advanced) return null;

                if (sw.Elapsed.TotalSeconds > StepAckTimeoutSeconds)
                    return Fail(504,
                        $"The step was issued but did not land within {StepAckTimeoutSeconds:0}s — "
                      + (awaiting
                            ? "the master still reports awaitingStepAcks, so a step-roster node (one holding a simulation role) is "
                            + "not advancing"
                            : sawBarrier
                                ? "the barrier drained but the clock never advanced past "
                                + $"{before?.ToString() ?? "(no anchor)"}, so the tick was acknowledged without "
                                + "being executed"
                                : "the master never entered the step barrier and the clock never advanced, so "
                                + "the step intent appears not to have reached it")
                      + ". Any read now would describe a half-stepped cluster.");

                await Task.Delay(2).ConfigureAwait(false);
            }
        }

        /// <summary>⭐ CE-4679 — the route's <c>{id}</c> seat, or a 404 that says how to find one.</summary>
        private RouteResult WithSeat(RequestContext ctx, Func<SeatRuntime, RouteResult> fn)
        {
            if (!int.TryParse(ctx.RouteValue("id"), out int id)) return Fail(400, "the commander id is his network id (GET /commanders)");
            var seat = Service().CommanderSeat(id, out var why);
            return seat == null ? Fail(404, why!) : fn(seat);
        }

        private Task<RouteResult> RunMain(Func<DebugApiService, JsonNode?> fn)
            => _jobQueue.RunOnMainThread(() => Ok(fn(Service())));

        /// <summary>
        /// Like <see cref="RunMain"/>, but the handler builds its OWN <see cref="RouteResult"/> —
        /// for world-touching endpoints that can fail with a status and a hint rather than only
        /// returning a payload.
        /// </summary>
        private Task<RouteResult> RunMainResult(Func<DebugApiService, RouteResult> fn)
            => _jobQueue.RunOnMainThread(() => fn(Service()));

        // ── mission editing (MX4b) ────────────────────────────────────────────

        /// <summary>
        /// ⭐ How long a mission commit/run may wait for its <c>MissionControlAckEvent</c> before the route
        /// gives up. The ack normally lands within a frame or two (the execution system runs in the Input
        /// phase every editor tick, and <c>PollAcks</c> runs right after), so a timeout means the host is
        /// not pumping the mission-control system at all — a real, reportable condition, not a slow tick.
        /// </summary>
        private const double MissionAckTimeoutSeconds = 15.0;

        /// <summary>
        /// The three-code classification the mission routes share: a missing service is a COMPOSITION
        /// defect (503) the caller could not avoid; an unknown entity is an addressing mistake (404); any
        /// other refusal is a bad request (400). ⭐ Mirrors <see cref="AuthoringResult"/>'s intent for the
        /// mission seam.
        /// </summary>
        private static RouteResult MissionError(string error, string? hintCategory)
            => Fail(
                hintCategory == DebugApiHints.Entity ? 404
                    : error.StartsWith("No mission service", StringComparison.Ordinal) ? 503
                    : 400,
                error, hintCategory);

        /// <summary>
        /// Awaits an in-flight mission commit/control task off the main thread, bounded by
        /// <see cref="MissionAckTimeoutSeconds"/>. Maps the resolved <c>MissionCommitResult</c>: success →
        /// 200 with the new OCC version merged into <paramref name="meta"/>; a rejected commit (e.g.
        /// <c>ERR_VERSION_CONFLICT</c>) → 409 — ⛔ never a silent overwrite; a timeout → 504 pointing at the
        /// sim controls.
        /// </summary>
        private static async Task<RouteResult> AwaitMissionCommitAsync(
            Task<Hrot.UI.Common.Models.MissionCommitResult> commit, JsonNode? meta, string verb)
        {
            var finished = await Task.WhenAny(
                commit, Task.Delay(TimeSpan.FromSeconds(MissionAckTimeoutSeconds))).ConfigureAwait(false);

            if (!ReferenceEquals(finished, commit))
                return Fail(504,
                    $"The mission {verb} was published but the engine did not acknowledge it within "
                    + $"{MissionAckTimeoutSeconds:0}s — advance the sim (POST /sim/play or POST /sim/step) so "
                    + "the mission-control system processes it.",
                    DebugApiHints.MissionTask);

            Hrot.UI.Common.Models.MissionCommitResult result;
            try
            {
                result = await commit.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                return FailFault(500, $"The mission {verb} threw before it acknowledged: {DebugApiFault.OneLine(ex)}", ex, DebugApiHints.MissionTask);
            }

            if (!result.Success)
                return Fail(409,
                    $"The mission {verb} was rejected: {result.ErrorMessage ?? "version conflict"}. "
                    + "Re-read GET /missions/{networkId} for the current version and retry.",
                    DebugApiHints.MissionTask);

            var data = meta as JsonObject ?? new JsonObject();
            data["committed"] = true;
            data["version"]   = result.NewVersion;
            return Ok(data);
        }

        // ── Accept / dispatch loop ────────────────────────────────────────────

        private async Task AcceptLoopAsync()
        {
            while (_listener.IsListening)
            {
                HttpListenerContext ctx;
                try
                {
                    ctx = await _listener.GetContextAsync().ConfigureAwait(false);
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }

                _ = Task.Run(() => HandleRequestAsync(ctx));
            }
        }

        private async Task HandleRequestAsync(HttpListenerContext ctx)
        {
            try
            {
                var method = ctx.Request.HttpMethod.ToUpperInvariant();
                var path   = ctx.Request.Url?.AbsolutePath ?? "/";

                // Before the service is attached (early startup, or foundation-only hosting),
                // /status answers with a minimal { ok:true } so liveness checks succeed.
                if (method == "GET" && path == "/status" && _service is null)
                {
                    await WriteResponseAsync(ctx, 200, new ApiResponse(true)).ConfigureAwait(false);
                    return;
                }

                if (!TryMatch(method, path, out var entry, out var routeValues))
                {
                    await WriteResponseAsync(ctx, 404, new ApiResponse(false, Error: "Not found")).ConfigureAwait(false);
                    return;
                }

                MainThreadJobQueue.CurrentRequestIsUiSide = DebugApiRouteSides.IsUiSide(entry.Template);   // ⭐ N-8 (CE-4470)

                if (_service is null && entry.NeedsService)
                {
                    await WriteResponseAsync(ctx, 503, new ApiResponse(false, Error: "Debug API not ready")).ConfigureAwait(false);
                    return;
                }

                // ⭐⭐⭐ CE-3344 (R-3069) — a cluster that is not READY (a mandatory subsystem / role has not reported, Degraded, no master, this node not in sync) cannot be driven:
                //   the cluster routes answer 409 with the ONE reason ClusterView carries (the same text the controls grey out with). ⛔ One gate here, before the handler — and BEFORE the
                //   recording gate below, whose refusal presumes a working cluster. ⭐ cancel and every GET are not in the set.
                JsonNode? body = await ReadBodyAsync(ctx).ConfigureAwait(false);   // ⭐ CE-3345 — read BEFORE the gate: a transition's target decides whether it is a way out
                if (ClusterGatedRoutes.Contains((method, entry.Template)) && !IsWayBackToIdle(method, entry.Template, body)
                    && _service?.ClusterNotOperableReason is { } notOperable)
                {
                    await WriteResponseAsync(ctx, 409, new ApiResponse(false,
                        Data: new JsonObject { ["notOperable"] = notOperable },
                        Error: $"The cluster is not operable yet: {notOperable}. Poll GET /status (canOperate, notOperable) or GET /cluster/roster; POST /cluster/cancel always works.")).ConfigureAwait(false);
                    return;
                }

                // ⭐⭐ CE-3329 P3 (D-E, F7, row 41) — a review or a replay SHOWS THE PAST: a command that would change the world is refused,
                //   on every host, before its handler runs. ⛔ Before: spawn / order / component / save … ran against the replayed world.
                if (WorldChangingRoutes.Contains((method, entry.Template)) && _service?.ShowsRecording == true)
                {
                    await WriteResponseAsync(ctx, 409, new ApiResponse(false,
                        Error: "The cluster shows a recording (a review or a replay): this would change the world. "
                             + "Return to live first — POST /review/exit, or POST /replay/stop.")).ConfigureAwait(false);
                    return;
                }

                // ⭐⭐ CE-4090 (AQ108 D22) — the scenario is never saved from a LIVE run either (the recording case is the guard above): its world is
                //   not the scenario — take a checkpoint, then make a scenario from it. The master refuses the same save (ClusterMaster).
                if (method == "POST" && entry.Template == "/scenario/save" && _service?.ShowsLiveRun == true)
                {
                    await WriteResponseAsync(ctx, 409, new ApiResponse(false,
                        Error: Fdp.Toolkit.Orchestration.RunRecordingGates.SaveRefusedInRunReason)).ConfigureAwait(false);
                    return;
                }

                var reqCtx = new RequestContext(ctx.Request, routeValues, body);

                RouteResult result;
                try
                {
                    result = await entry.Handler(reqCtx).ConfigureAwait(false);
                }
                catch (Hrot.Presentation.DebugApi.NotSupportedHereException nsh)
                {
                    // ⭐⭐⭐ THE TYPED ABSENCE. 📄 Architect_Question_54 Q54-1 Option C.
                    // ⛔ NOT a 404 ("a 404 to interpret" — a broken panel and an unported one look the same)
                    //    and ⛔ NOT an empty model (the false green D4 exists to kill).
                    // ⭐ 501 + the capability KEY, so conformance can read absence instead of inferring it.
                    result = new RouteResult(501, new JsonObject
                    {
                        ["code"]       = "NOT_SUPPORTED_HERE",
                        ["capability"] = nsh.Capability,
                    }, nsh.Message);
                }
                catch (AggregateException agg)
                    when (agg.InnerException is Hrot.Presentation.DebugApi.NotSupportedHereException inner)
                {
                    // ⚠ The main-thread job queue surfaces a job's throw wrapped; unwrap so a capability
                    //   absence does not read as a 500 just because it crossed a Task boundary.
                    result = new RouteResult(501, new JsonObject
                    {
                        ["code"]       = "NOT_SUPPORTED_HERE",
                        ["capability"] = inner.Capability,
                    }, inner.Message);
                }
                catch (Exception ex)
                {
                    // ⭐⭐⭐ CE-190 — an unhandled route fault reports WHERE it happened, not just what it
                    //   said. `ex.Message` alone is unusable for the types that actually turn up mid-refactor
                    //   (a NullReferenceException's message names no type, no method, no file, no line), and
                    //   the caller is an agent on the far side of MCP with no debugger.
                    // ⚠ The site goes in BOTH places on purpose: the node client reads `envelope.error` as
                    //   the tool-error message (index.mjs:215) and separately spreads the whole envelope
                    //   (:296), so a caller that only ever sees the string still gets the location.
                    result = new RouteResult(500, null, DebugApiFault.OneLine(ex), null, DebugApiFault.Describe(ex));
                }

                // ⭐⭐⭐ CE-107 — THE SUCCESS BRANCH CARRIES THE HINT TOO. ⛔ It used to drop it, so an
                //    endpoint could not advise a caller that had been served but had asked the wrong
                //    question — the envelope was structurally incapable of saying "ok, but…". 📐 That is why
                //    `/logs?limit=400` could return the whole unfiltered ring in silence.
                // ⭐⭐⭐ CE-112 — `?perspective=` IS NOT IMPLEMENTED, SO SAY SO ON EVERY ROUTE.
                //
                // 📐 Measured `2026-08-28`: `PerspectiveScopedDispatcher.Resolve(perspective)` exists and its
                //    own doc-comment calls it *"Q54-2's optional ?perspective= override"* — ⛔ and it has
                //    **ZERO CALLERS**. No route ever consults the query key, so passing it silently reads the
                //    ACTIVE perspective instead.
                //
                // 🔴🔴 **This cost a wrong diagnosis, and it is the third instrument fault in one
                //    investigation** (after `CE-107`'s ignored `/logs` key and `CE-110`'s empty TKB). Reading
                //    entity 1001 on `--mode all` with `?perspective=` set to SimHost, Scenario, IG and even
                //    **ExCon — which has no world at all** — returned FOUR IDENTICAL non-empty answers. ⚠ That
                //    is what proved the key was ignored: ExCon cannot answer, so an answer from ExCon is a lie.
                //    ⭐ The truth, found by `POST /perspective` instead: CGF holds `Class: Tank, AccelGain 1.8`
                //    and SimHost holds `PersonalCar, AccelGain 0` — the two worlds DISAGREE, and the ignored
                //    key had been hiding exactly the difference `CE-103` was hunting.
                //
                // ⛔ Deliberately NOT a 400, following `CE-107`'s ruling: leniency is right for a diagnostic
                //    endpoint, and going SILENT was the defect. ⚠ But the advice names the WORKING route, so a
                //    caller is never left with a plausible answer to a different question.
                // ⭐ ONE guard at the single envelope site rather than per-route: no route implements the
                //   override, so a per-route list would rot the moment one did. 📌 When a route DOES implement
                //   it, that route's own hint supersedes this — the check is skipped when a hint is present.
                var perspectiveOverride = reqCtx.Query("perspective");
                if (!string.IsNullOrWhiteSpace(perspectiveOverride) && result.Hint is null)
                {
                    result = result with
                    {
                        Hint = new JsonObject
                        {
                            ["why"] = $"the '?perspective={perspectiveOverride}' override is NOT implemented "
                                    + "on any route and was IGNORED — this answer is for the ACTIVE "
                                    + "perspective, which may be a DIFFERENT node with different state. "
                                    + "Switch first, then read.",
                            ["seeEndpoint"] = "POST /perspective",
                        },
                    };
                }

                // ⭐⭐⭐ CE-107 — THE SUCCESS BRANCH CARRIES THE HINT TOO. ⛔ It used to drop it, so an
                //    endpoint could not advise a caller that had been served but had asked the wrong
                //    question — the envelope was structurally incapable of saying "ok, but…". 📐 That is why
                //    `/logs?limit=400` could return the whole unfiltered ring in silence.
                if (result.Stream is { } stream && result.Error is null)
                {
                    // ⭐ CE-4679 — GET /commanders/{id}/stream: server-sent events, written until the client goes
                    ctx.Response.StatusCode = 200;
                    ctx.Response.ContentType = "text/event-stream; charset=utf-8";
                    ctx.Response.SendChunked = true;
                    ctx.Response.Headers["Cache-Control"] = "no-cache";
                    try { await stream(ctx.Response).ConfigureAwait(false); }
                    catch (Exception ex) when (ex is HttpListenerException or IOException or ObjectDisposedException) { }   // the client went
                    try { ctx.Response.Close(); } catch (Exception ex) when (ex is HttpListenerException or IOException or ObjectDisposedException) { }
                    return;
                }
                if (result.Text is { } text && result.Error is null)
                {
                    // ⭐ CE-4525 — a READ for people and agents (GET /help): plain UTF-8 markdown, not a JSON string in the envelope
                    var raw = Encoding.UTF8.GetBytes(text);
                    ctx.Response.StatusCode = result.Status;
                    ctx.Response.ContentType = "text/markdown; charset=utf-8";
                    ctx.Response.ContentLength64 = raw.Length;
                    await ctx.Response.OutputStream.WriteAsync(raw, 0, raw.Length).ConfigureAwait(false);
                    ctx.Response.Close();
                    return;
                }
                var envelope = result.Error is null
                    ? new ApiResponse(true, Data: result.Data, Hint: result.Hint)
                    : new ApiResponse(false, Error: result.Error, Hint: result.Hint, Fault: result.Fault);
                await WriteResponseAsync(ctx, result.Status, envelope).ConfigureAwait(false);

                // ⭐ Post-response hook — see RouteEntry.AfterResponse. Only /shutdown uses it, and only
                //   because tearing the process down must not race the 200 it just promised.
                if (result.Status == 200) entry.AfterResponse?.Invoke();
            }
            catch (Exception ex)
            {
                // ⭐ CE-190 — the OUTER catch too. This one fires for failures OUTSIDE any route handler
                //   (body parsing, routing, serializing the response), which are precisely the ones whose
                //   message names nothing recognisable. ⛔ It was the harder of the two to diagnose and had
                //   exactly the same one-line report.
                try { await WriteResponseAsync(ctx, 500,
                          new ApiResponse(false, Error: DebugApiFault.OneLine(ex), Fault: DebugApiFault.Describe(ex)))
                          .ConfigureAwait(false); }
                catch { /* response already started */ }
            }
        }

        private bool TryMatch(string method, string path, out RouteEntry entry, out Dictionary<string, string> routeValues)
        {
            routeValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var segs = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);

            foreach (var r in _routes)
            {
                if (!string.Equals(r.Method, method, StringComparison.OrdinalIgnoreCase)) continue;

                var tSegs = r.Template.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (tSegs.Length != segs.Length) continue;

                bool match = true;
                var captured = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < tSegs.Length; i++)
                {
                    if (tSegs[i].StartsWith("{") && tSegs[i].EndsWith("}"))
                        captured[tSegs[i].Trim('{', '}')] = Uri.UnescapeDataString(segs[i]);
                    else if (!string.Equals(tSegs[i], segs[i], StringComparison.OrdinalIgnoreCase))
                    {
                        match = false;
                        break;
                    }
                }
                if (match)
                {
                    entry = r;
                    routeValues = captured;
                    return true;
                }
            }
            entry = null!;
            return false;
        }

        private static async Task<JsonNode?> ReadBodyAsync(HttpListenerContext ctx)
        {
            if (!ctx.Request.HasEntityBody) return null;
            using var reader = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding ?? Encoding.UTF8);
            var text = await reader.ReadToEndAsync().ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(text)) return null;
            try { return JsonNode.Parse(text); }
            catch { return null; }
        }

        private static async Task WriteResponseAsync(HttpListenerContext ctx, int statusCode, ApiResponse obj)
        {
            var json  = JsonSerializer.Serialize(obj, _jsonOptions);
            var bytes = Encoding.UTF8.GetBytes(json);
            ctx.Response.StatusCode = statusCode;
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
            ctx.Response.Close();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _shutdown.Cancel(); } catch { /* ignore */ }
            try { _listener.Stop(); } catch { /* ignore */ }
            try { _listener.Close(); } catch { /* ignore */ }
        }

        // ── Per-request context ───────────────────────────────────────────────

        private sealed class RequestContext
        {
            private readonly HttpListenerRequest _request;
            private readonly Dictionary<string, string> _routeValues;

            public JsonNode? Body { get; }

            public RequestContext(HttpListenerRequest request, Dictionary<string, string> routeValues, JsonNode? body)
            {
                _request = request;
                _routeValues = routeValues;
                Body = body;
            }

            public string? RouteValue(string key) => _routeValues.TryGetValue(key, out var v) ? v : null;
            public string? Query(string key) => _request.QueryString[key];

            /// <summary>
            /// ⭐⭐ <c>CE-107</c> — every query key the caller actually sent, so a route can tell them which
            /// ones it did not understand. ⛔ Without this a typo'd filter is invisible: the value is simply
            /// never read and the endpoint answers a question nobody asked.
            /// </summary>
            public IEnumerable<string> QueryKeys
            {
                get
                {
                    foreach (var k in _request.QueryString.AllKeys)
                        if (!string.IsNullOrEmpty(k)) yield return k!;
                }
            }
        }
    }

    /// <summary>
    /// Standard API response envelope. <c>Data</c> is a <see cref="JsonNode"/> embedded verbatim.
    ///
    /// <para><c>Hint</c> (<c>MX8</c>) is the machine-readable half of an error: where a caller that
    /// got the input wrong should look — <c>{ seeEndpoint, why }</c>, filled from
    /// <see cref="DebugApiHints"/>. ⭐ The prose in <c>Error</c> is unchanged and still carries the
    /// human explanation; this spares an agent parsing an endpoint name out of a sentence.</para>
    /// </summary>
    /// <param name="Fault">
    /// ⭐⭐⭐ <c>CE-190</c> — the throw site, frames and inner chain of an unhandled exception, so an MCP
    /// caller can locate a 500 instead of only reading its message. Null on every non-500 response.
    /// ⭐ It reaches the agent with no client change: the envelope carries it (⛔ HISTORY: the retired MCP server spread the
    /// whole envelope into its tool error payload).
    /// </param>
    public record ApiResponse(bool Ok, JsonNode? Data = null, string? Error = null, bool? Awaited = null, JsonNode? Hint = null, JsonNode? Fault = null);
}
