using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Http;

/// <summary>
/// ⭐ §30 HT-1…HT-5 — ANY <see cref="ITrainingService"/> behind HTTP (one <see cref="HttpListener"/>, as the debug API; T-71). Each route is one service call; the body is the
/// <c>Result&lt;T&gt;</c> JSON (<see cref="TrainingJson"/>) with status 200 for a value AND for a refusal (A-1); 400 only for a malformed request; 404 / 405 for an unknown route /
/// method; 500 for a bug (the client reads it as Unavailable). The session token travels as <c>Authorization: Bearer</c>; a missing one is handed to the service as an empty token,
/// which refuses it like any unknown session. ⚠ Bind the <c>localhost</c> HOSTNAME (docs/RUNBOOK_Cluster_Debugging_Over_Http.md): <c>127.0.0.1</c> answers 404.
/// </summary>
public sealed class TrainingHttpHost : IDisposable
{
    private readonly ITrainingService _service;
    private readonly IInstructorService? _instructor;
    private readonly HttpListener _listener = new();
    private readonly CancellationTokenSource _stopping = new();
    private Task? _loop;
    private readonly string? _webRoot;

    /// <param name="instructor">⭐ CE-4753 (§36 IA-6) — the instructor face (default: <paramref name="service"/> itself when it implements it); null ⇒ the instructor routes answer 404.</param>
    /// <param name="webRoot">⭐ CE-4753 B (§37 WA-3) — the PUBLISHED web app's <c>wwwroot</c>: served as static files (MIME types, a <c>.br</c> sibling with <c>Content-Encoding: br</c> when the request accepts it)
    /// with a fallback to <c>index.html</c> for any non-<c>/api</c> GET; null = no app (every non-API path answers 404).</param>
    public TrainingHttpHost(ITrainingService service, string prefix, IInstructorService? instructor = null, string? webRoot = null)
    {
        _webRoot = string.IsNullOrWhiteSpace(webRoot) ? null : Path.GetFullPath(webRoot);
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _instructor = instructor ?? service as IInstructorService;
        if (string.IsNullOrWhiteSpace(prefix)) throw new ArgumentException("A prefix such as http://localhost:8080/ is required.", nameof(prefix));
        _listener.Prefixes.Add(prefix.EndsWith('/') ? prefix : prefix + "/");
    }

    public void Start()
    {
        if (_loop is not null) return;
        _listener.Start();
        _loop = Task.Run(AcceptLoop);
    }

    public void Stop()
    {
        if (_loop is null) return;
        _stopping.Cancel();
        try { _listener.Stop(); } catch (ObjectDisposedException) { }
        try { _loop.Wait(TimeSpan.FromSeconds(5)); } catch (AggregateException) { }
        _loop = null;
    }

    public void Dispose()
    {
        Stop();
        try { _listener.Close(); } catch (ObjectDisposedException) { }
        _stopping.Dispose();
    }

    private async Task AcceptLoop()
    {
        while (!_stopping.IsCancellationRequested)
        {
            HttpListenerContext ctx;
            try { ctx = await _listener.GetContextAsync().ConfigureAwait(false); }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
            _ = Task.Run(() => Handle(ctx));   // never block the loop on one request (a long poll holds its own)
        }
    }

    private async Task Handle(HttpListenerContext ctx)
    {
        try
        {
            await Route(ctx).ConfigureAwait(false);
        }
        catch (BadRequest b) { await Text(ctx, 400, b.Message).ConfigureAwait(false); }
        catch (JsonException j) { await Text(ctx, 400, "malformed JSON: " + j.Message).ConfigureAwait(false); }
        catch (OperationCanceledException) { await Text(ctx, 503, "the server is stopping").ConfigureAwait(false); }
        catch (Exception ex) { await Text(ctx, 500, ex.GetType().Name + ": " + ex.Message).ConfigureAwait(false); }
    }

    private static readonly Dictionary<string, string> Mime = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html; charset=utf-8", [".htm"] = "text/html; charset=utf-8", [".js"] = "text/javascript", [".mjs"] = "text/javascript", [".css"] = "text/css",
        [".json"] = "application/json", [".wasm"] = "application/wasm", [".map"] = "application/json", [".txt"] = "text/plain; charset=utf-8",
        [".svg"] = "image/svg+xml", [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".ico"] = "image/x-icon", [".gif"] = "image/gif",
        [".woff"] = "font/woff", [".woff2"] = "font/woff2", [".ttf"] = "font/ttf", [".otf"] = "font/otf", [".xml"] = "application/xml",
        [".dll"] = "application/octet-stream", [".dat"] = "application/octet-stream", [".pdb"] = "application/octet-stream", [".blat"] = "application/octet-stream",
    };

    /// <summary>§37 WA-3 — a file of the web root, or <c>index.html</c> (the SPA fallback) when the path names none. Never leaves the root (a <c>..</c> segment is a 404).</summary>
    private async Task Static(HttpListenerContext ctx, bool headOnly)
    {
        string root = _webRoot!;
        string rel = Uri.UnescapeDataString(ctx.Request.Url!.AbsolutePath).TrimStart('/');
        string full = Path.GetFullPath(Path.Combine(root, rel.Length == 0 ? "index.html" : rel));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) && full != root) { await Text(ctx, 404, "no such file").ConfigureAwait(false); return; }
        if (!File.Exists(full))
        {
            if (Path.HasExtension(rel) && rel.Length > 0) { await Text(ctx, 404, "no such file").ConfigureAwait(false); return; }   // a missing asset is a 404; only a page route falls back
            full = Path.Combine(root, "index.html");
            if (!File.Exists(full)) { await Text(ctx, 404, "no such file").ConfigureAwait(false); return; }
        }
        string sendPath = full;
        if ((ctx.Request.Headers["Accept-Encoding"] ?? "").Split(',').Any(e => e.Trim().StartsWith("br", StringComparison.OrdinalIgnoreCase)) && File.Exists(full + ".br"))
        {
            sendPath = full + ".br";
            ctx.Response.AddHeader("Content-Encoding", "br");
        }
        ctx.Response.AddHeader("Vary", "Accept-Encoding");
        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = Mime.TryGetValue(Path.GetExtension(full), out var m) ? m : "application/octet-stream";
        var info = new FileInfo(sendPath);
        ctx.Response.ContentLength64 = info.Length;
        if (!headOnly)
        {
            await using var fs = new FileStream(sendPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
            await fs.CopyToAsync(ctx.Response.OutputStream).ConfigureAwait(false);
        }
        ctx.Response.Close();
    }

    private sealed class BadRequest : Exception { public BadRequest(string m) : base(m) { } }

    private async Task Route(HttpListenerContext ctx)
    {
        var req = ctx.Request;
        string method = req.HttpMethod.ToUpperInvariant();
        string[] seg = req.Url!.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).ToArray();
        var ct = _stopping.Token;
        if (_webRoot is not null && (method is "GET" or "HEAD") && (seg.Length == 0 || seg[0] != "api")) { await Static(ctx, method == "HEAD").ConfigureAwait(false); return; }
        if (seg.Length < 3 || seg[0] != "api" || seg[1] != "v1") { await Text(ctx, 404, "no such route").ConfigureAwait(false); return; }
        var token = new SessionToken(Bearer(req));
        string[] r = seg.Skip(2).ToArray();   // after /api/v1

        switch (r[0])
        {
            case "sessions":
                if (r.Length == 1 && method == "POST")
                {
                    var b = await Body<Wire.LogInBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await _service.LogInAsync(b.MilitaryId, b.Pin, b.Station, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 2 && r[1] == "current" && method == "DELETE") { await Reply(ctx, await _service.LogOutAsync(token, ct).ConfigureAwait(false)).ConfigureAwait(false); return; }
                break;

            case "me" when r.Length >= 2:
                switch (r[1])
                {
                    case "areas" when method == "GET" && r.Length == 2: await Reply(ctx, await _service.GetAreasAsync(token, ct).ConfigureAwait(false)).ConfigureAwait(false); return;
                    case "areas" when method == "GET" && r.Length == 4 && r[3] == "offer": await Reply(ctx, await _service.GetOfferAsync(token, r[2], ct).ConfigureAwait(false)).ConfigureAwait(false); return;
                    case "briefing" when method == "POST" && r.Length == 2:
                        await Reply(ctx, await _service.GetBriefingAsync(token, (await Body<Wire.StepBody>(req).ConfigureAwait(false)).Step, ct).ConfigureAwait(false)).ConfigureAwait(false); return;
                    case "progress" when method == "GET" && r.Length == 2: await Reply(ctx, await _service.GetProgressAsync(token, ct).ConfigureAwait(false)).ConfigureAwait(false); return;
                    case "history" when method == "GET" && r.Length == 2:
                    {
                        string area = Query(req, "area") ?? throw new BadRequest("area is required");
                        var from = Utc(Query(req, "fromUtc"), "fromUtc"); var to = Utc(Query(req, "toUtc"), "toUtc");
                        if (!Enum.TryParse<HistoryGrain>(Query(req, "grain"), ignoreCase: true, out var grain)) throw new BadRequest("grain must be week or attempt");
                        await Reply(ctx, await _service.GetHistoryAsync(token, area, from, to, grain, ct).ConfigureAwait(false)).ConfigureAwait(false);
                        return;
                    }
                }
                break;

            case "attempts":
                if (r.Length == 1 && method == "POST")
                {
                    var b = await Body<Wire.StartAttemptBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await _service.StartAttemptAsync(token, b.Step, b.Run, b.Id, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 2 && r[1] == "preview" && method == "POST")
                {
                    await Reply(ctx, await _service.PreviewAsync(token, (await Body<Wire.DraftBody>(req).ConfigureAwait(false)).Draft, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 2 && method == "PUT")
                {
                    var draft = (await Body<Wire.DraftBody>(req).ConfigureAwait(false)).Draft;
                    if (draft.Id.Value != r[1]) throw new BadRequest("the attempt id in the path and in the draft differ");
                    await Reply(ctx, await _service.RecordAttemptAsync(token, draft, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                break;

            case "checkins":
                if (r.Length == 1 && method == "POST")
                {
                    await Reply(ctx, await _service.CheckInAsync((await Body<Wire.CheckInBody>(req).ConfigureAwait(false)).Request, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 3 && r[2] == "checkout" && method == "POST")
                {
                    await Reply(ctx, await _service.CheckOutAsync(r[1], (await Body<Wire.ReasonBody>(req).ConfigureAwait(false)).Reason, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 4 && r[2] == "replicas" && method == "POST")
                {
                    await Reply(ctx, await _service.ReportReplicaAsync(r[1], r[3], (await Body<Wire.LostBody>(req).ConfigureAwait(false)).Lost, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 3 && r[2] == "departure" && method == "POST")
                {
                    await Reply(ctx, await _service.ReportDepartureAsync(r[1], (await Body<Wire.ReasonBody>(req).ConfigureAwait(false)).Reason, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                if (r.Length == 2 && method == "GET")
                {
                    string station = Query(req, "station") ?? throw new BadRequest("station is required");
                    await Reply(ctx, await _service.ValidateCheckInAsync(r[1], station, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return;
                }
                break;

            case "instructor" or "units" or "trainees" or "stats" or "plans" or "content" or "events" when _instructor is not null:
                if (await InstructorRoute(ctx, req, method, r, token, ct).ConfigureAwait(false)) return;
                break;

            case "stations" when r.Length == 3 && r[2] == "checkin" && method == "GET":
                await LongPoll(ctx, r[1], Query(req, "waitSeconds"), Query(req, "after")).ConfigureAwait(false);
                return;
        }
        await Text(ctx, 404, $"no such route: {method} {req.Url.AbsolutePath}").ConfigureAwait(false);
    }

    /// <summary>⭐ CE-4753 (§36 IA-6) — the instructor routes; the token is the instructor's session token. False = no such route.</summary>
    private async Task<bool> InstructorRoute(HttpListenerContext ctx, HttpListenerRequest req, string method, string[] r, SessionToken token, CancellationToken ct)
    {
        var svc = _instructor!;
        var s = new InstructorSession(token, "", "", "", Array.Empty<string>());   // the service reads the token only
        switch (r[0])
        {
            case "instructor" when r.Length >= 2 && r[1] == "sessions":
                if (r.Length == 2 && method == "POST")
                {
                    var b = await Body<Wire.InstructorLogInBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await svc.LogInInstructorAsync(b.Login, b.Password, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && r[2] == "current" && method == "DELETE") { await Reply(ctx, await svc.LogOutInstructorAsync(s, ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                return false;

            case "units" when r.Length == 2 && method == "GET":
                await Reply(ctx, await svc.GetUnitAsync(s, r[1], Query(req, "area") ?? "", ct).ConfigureAwait(false)).ConfigureAwait(false);
                return true;

            case "trainees":
                if (r.Length == 1 && method == "POST")
                {
                    await Reply(ctx, await svc.CreateTraineeAsync(s, (await Body<Wire.NewTraineeBody>(req).ConfigureAwait(false)).Trainee, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 2 && method == "GET") { await Reply(ctx, await svc.GetTraineeAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 3 && method == "GET" && r[2] == "events") { await Reply(ctx, await svc.GetEventsAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 3 && method == "GET" && r[2] == "history")
                {
                    string area = Query(req, "area") ?? throw new BadRequest("area is required");
                    var from = Utc(Query(req, "from"), "from"); var to = Utc(Query(req, "to"), "to");
                    if (!Enum.TryParse<HistoryGrain>(Query(req, "grain"), ignoreCase: true, out var grain)) throw new BadRequest("grain must be week or attempt");
                    await Reply(ctx, await svc.GetTraineeHistoryAsync(s, r[1], area, from, to, grain, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && method == "POST" && r[2] == "pin") { await Reply(ctx, await svc.ResetPinAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 3 && method == "POST" && r[2] == "release")
                {
                    var b = await Body<Wire.ReleaseBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await svc.ReleaseLevelAsync(s, r[1], b.Area, b.Level, b.Reason, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && method == "POST" && r[2] == "release-step")
                {
                    var b = await Body<Wire.ReleaseStepBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await svc.ReleaseStepAsync(s, r[1], b.Plan, b.Step, b.Reason, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && method == "POST" && r[2] == "plans")
                {
                    var b = await Body<Wire.PlanBody>(req).ConfigureAwait(false);
                    await Reply(ctx, await svc.AssignPlanAsync(s, r[1], b.Plan, b.On, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                return false;

            // ⭐ CE-3567 (§50 PE-2 / PE-15) — plans, the content list, the audit events
            case "plans":
                if (r.Length == 1 && method == "GET") { await Reply(ctx, await svc.ListPlansAsync(s, string.Equals(Query(req, "includeRetired"), "true", StringComparison.OrdinalIgnoreCase), ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 2 && method == "GET") { await Reply(ctx, await svc.GetPlanAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 2 && method == "POST")
                {
                    await Reply(ctx, await svc.CreatePlanAsync(s, r[1], (await Body<Wire.CreatePlanBody>(req).ConfigureAwait(false)).Name, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && r[2] == "draft" && method == "PUT")
                {
                    var b = await Body<Wire.SaveDraftBody>(req).ConfigureAwait(false);
                    if (b.Draft.Id != r[1]) throw new BadRequest("the plan id in the path and in the draft differ");
                    await Reply(ctx, await svc.SaveDraftAsync(s, b.Draft, b.ExpectedDraftVersion, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && r[2] == "draft" && method == "DELETE") { await Reply(ctx, await svc.DiscardDraftAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                if (r.Length == 3 && r[2] == "publish" && method == "POST")
                {
                    await Reply(ctx, await svc.PublishPlanAsync(s, r[1], (await Body<Wire.PublishBody>(req).ConfigureAwait(false)).ExpectedVersion, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && r[2] == "retire" && method == "POST")
                {
                    await Reply(ctx, await svc.RetirePlanAsync(s, r[1], (await Body<Wire.RetireBody>(req).ConfigureAwait(false)).On, ct).ConfigureAwait(false)).ConfigureAwait(false);
                    return true;
                }
                if (r.Length == 3 && r[2] == "take-installed" && method == "POST") { await Reply(ctx, await svc.TakeInstalledAsync(s, r[1], ct).ConfigureAwait(false)).ConfigureAwait(false); return true; }
                return false;

            case "content" when r.Length == 1 && method == "GET":
                await Reply(ctx, await svc.ListContentAsync(s, ct).ConfigureAwait(false)).ConfigureAwait(false);
                return true;

            case "events" when r.Length == 1 && method == "GET":
                await Reply(ctx, await svc.ListEventsAsync(s, Utc(Query(req, "from"), "from"), Utc(Query(req, "to"), "to"), Query(req, "kind"), Query(req, "by"), ct).ConfigureAwait(false)).ConfigureAwait(false);
                return true;

            case "stats" when r.Length == 4 && r[1] == "steps" && method == "GET":
                await Reply(ctx, await svc.GetScenarioStatsAsync(s, r[2], r[3], Utc(Query(req, "from"), "from"), Utc(Query(req, "to"), "to"), ct).ConfigureAwait(false)).ConfigureAwait(false);
                return true;
        }
        return false;
    }

    /// <summary>§30 HT-4 — holds the request up to <c>waitSeconds</c> (default 25, at most 60); 204 when nothing came. <c>after</c> is the cursor (the last check-in id the caller saw).</summary>
    private async Task LongPoll(HttpListenerContext ctx, string station, string? waitSeconds, string? after)
    {
        int wait = Wire.DefaultWaitSeconds;
        if (waitSeconds is not null && (!int.TryParse(waitSeconds, NumberStyles.None, CultureInfo.InvariantCulture, out wait))) throw new BadRequest("waitSeconds must be a whole number");
        wait = Math.Clamp(wait, 0, Wire.MaxWaitSeconds);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(_stopping.Token);
        cts.CancelAfter(TimeSpan.FromSeconds(wait));
        try
        {
            await Reply(ctx, await _service.WaitCheckInAsync(station, string.IsNullOrEmpty(after) ? null : after, cts.Token).ConfigureAwait(false)).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!_stopping.IsCancellationRequested)
        {
            ctx.Response.StatusCode = 204;
            ctx.Response.Close();
        }
    }

    private static string Bearer(HttpListenerRequest req)
    {
        string? h = req.Headers["Authorization"];
        return h is not null && h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? h.Substring(7).Trim() : "";
    }

    private static string? Query(HttpListenerRequest req, string key) => req.QueryString[key];

    private static DateTime Utc(string? s, string name)
    {
        if (s is null || !DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d)) throw new BadRequest($"{name} must be an ISO-8601 time");
        return DateTime.SpecifyKind(d, DateTimeKind.Utc);
    }

    private static async Task<T> Body<T>(HttpListenerRequest req)
    {
        using var ms = new MemoryStream();
        await req.InputStream.CopyToAsync(ms).ConfigureAwait(false);
        if (ms.Length == 0) throw new BadRequest("the request needs a JSON body");
        return TrainingJson.FromBytes<T>(ms.ToArray()) ?? throw new BadRequest("the request body is null");
    }

    private static async Task Reply<T>(HttpListenerContext ctx, Result<T> result)
    {
        byte[] bytes = TrainingJson.ToBytes(result);
        ctx.Response.StatusCode = 200;   // a value AND a refusal (A-1)
        ctx.Response.ContentType = "application/json; charset=utf-8";
        ctx.Response.ContentLength64 = bytes.Length;
        await ctx.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
        ctx.Response.Close();
    }

    private static async Task Text(HttpListenerContext ctx, int status, string text)
    {
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text);
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "text/plain; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
            ctx.Response.Close();
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException) { }   // the client went away
    }
}
