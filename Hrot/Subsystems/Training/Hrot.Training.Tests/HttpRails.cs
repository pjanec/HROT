using System.Net;
using System.Net.Sockets;
using System.Text;
using Hrot.Training.Contracts;
using Hrot.Training.Http;

namespace Hrot.Training.Tests;

internal static class HttpKit
{
    public static string FreePrefix()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return $"http://localhost:{port}/";   // the HOSTNAME: 127.0.0.1 answers 404 (RUNBOOK_Cluster_Debugging_Over_Http)
    }

    /// <summary>A host over <paramref name="service"/> and a client to it; both die with this.</summary>
    public sealed class Pair : IDisposable
    {
        public TrainingHttpHost Host { get; }
        public HttpTrainingServiceClient Client { get; }
        public string Prefix { get; }
        public Pair(ITrainingService service, int waitSeconds = 25)
        {
            Prefix = FreePrefix();
            Host = new TrainingHttpHost(service, Prefix);
            Host.Start();
            Client = new HttpTrainingServiceClient(new Uri(Prefix)) { WaitSeconds = waitSeconds };
        }
        public void Dispose() => Host.Dispose();
    }
}

/// <summary>⭐ CE-4752 (§30) — the WHOLE abstract suite through <see cref="HttpTrainingServiceClient"/> → <see cref="TrainingHttpHost"/> → the embedded service: the wire adds nothing and loses nothing.
/// 🔴 Red-proof (compiles): the client dropping the Bearer header ⇒ every session call refused ⇒ red.</summary>
public sealed class HttpTrainingServiceContract : TrainingServiceContract, IDisposable
{
    private readonly List<IDisposable> _pairs = new();

    internal override ITrainingService Create(ServiceEnv env)
    {
        var pair = new HttpKit.Pair(env.Embedded);
        _pairs.Add(pair);
        return pair.Client;
    }

    public void Dispose() { foreach (var p in _pairs) p.Dispose(); }
}

public class HttpRails
{
    /// <summary>🔴 Red-proof (compiles): <c>HttpRequestException</c> escaping the client ⇒ the call throws ⇒ red.</summary>
    [Fact]
    public async Task Http_NoServer_IsUnavailable()
    {
        var client = new HttpTrainingServiceClient(new Uri(HttpKit.FreePrefix()));   // nothing listens there
        var r = await client.LogInAsync("DEV-001", "000000", "lane-3");
        Assert.Equal(RefusalCode.Unavailable, r.Refusal!.Code);
        Assert.Equal("The training server cannot be reached.", r.Refusal.Message);
        Assert.Equal(RefusalCode.Unavailable, (await client.GetProgressAsync(new SessionToken("x"))).Refusal!.Code);
        Assert.Equal(RefusalCode.Unavailable, (await client.CheckOutAsync("ci-1", "done")).Refusal!.Code);
        Assert.Equal(RefusalCode.Unavailable, (await client.WaitCheckInAsync("lane-3")).Refusal!.Code);   // the poll gives up on an unreachable server, it does not spin
    }

    [Fact]
    public async Task Http_RefusalIsAValue()
    {
        using var env = new ServiceEnv();
        using var pair = new HttpKit.Pair(env.Embedded);
        var r = await pair.Client.LogInAsync("DEV-001", "999999", "lane-3");
        Assert.Equal(RefusalCode.WrongPin, r.Refusal!.Code);
        Assert.Contains("tries left", r.Refusal.Message);

        // on the wire: status 200 and the Result JSON (HT-3)
        using var http = new HttpClient();
        var resp = await http.PostAsync(pair.Prefix + "api/v1/sessions", new StringContent("""{"militaryId":"DEV-001","pin":"999999","station":"lane-3"}""", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal(RefusalCode.WrongPin, TrainingJson.Deserialize<Result<Session>>(await resp.Content.ReadAsStringAsync()).Refusal!.Code);

        // a malformed request is a 400, an unknown route a 404, a session call without a token a refusal (not an HTTP error)
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(pair.Prefix + "api/v1/sessions", new StringContent("{not json", Encoding.UTF8, "application/json"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(pair.Prefix + "api/v1/nothing/here")).StatusCode);
        var noToken = await http.GetAsync(pair.Prefix + "api/v1/me/progress");
        Assert.Equal(HttpStatusCode.OK, noToken.StatusCode);
        Assert.Equal(RefusalCode.SessionExpired, TrainingJson.Deserialize<Result<ProgressSnapshot>>(await noToken.Content.ReadAsStringAsync()).Refusal!.Code);
    }

    [Fact]
    public async Task Http_WaitCheckIn_LongPolls()
    {
        using var env = new ServiceEnv();
        using var pair = new HttpKit.Pair(env.Embedded, waitSeconds: 1);   // the host holds 1 s, answers 204, the client polls again
        using var http = new HttpClient();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var empty = await http.GetAsync(pair.Prefix + "api/v1/stations/lane-5/checkin?waitSeconds=1");
        Assert.Equal(HttpStatusCode.NoContent, empty.StatusCode);
        Assert.InRange(sw.Elapsed.TotalSeconds, 0.8, 5);

        var wait = pair.Client.WaitCheckInAsync("lane-5");
        await Task.Delay(2500);                                                 // two empty holds at least: the client keeps polling
        Assert.False(wait.IsCompleted);
        var ci = await pair.Client.CheckInAsync(new CheckInRequest("req-lp", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.True(ci.Ok, ci.Refusal?.Message);
        Assert.Equal(ci.Value!.CheckIn, (await wait.WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);

        using var cts = new CancellationTokenSource();                           // a cancelled token ends the poll
        var cancelled = pair.Client.WaitCheckInAsync("lane-3", ct: cts.Token);
        cts.CancelAfter(300);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
    }

    [Fact]
    public async Task Http_Json_Invariant()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture; var ui = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo("cs-CZ");
            Assert.Equal(",", System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);   // the culture really is Czech

            using var env = new ServiceEnv();
            using var pair = new HttpKit.Pair(env.Embedded);
            var tok = (await pair.Client.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
            Assert.True((await pair.Client.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), new AttemptId("att-cz-1"))).Ok);
            var progress = await pair.Client.RecordAttemptAsync(tok, env.Draft("att-cz-1", score: 0.9));
            Assert.True(progress.Ok, progress.Refusal?.Message);
            Assert.Equal(0.9, progress.Value!.Areas.Single(a => a.Area == "navigation").Skills["navigation.route"], 6);

            // the raw wire carries 0.9, never 0,9 — and the history query's times are ISO, not culture text
            using var http = new HttpClient();
            http.DefaultRequestHeaders.Authorization = new("Bearer", tok.Value);
            string raw = await (await http.GetAsync(pair.Prefix + "api/v1/me/progress")).Content.ReadAsStringAsync();
            Assert.Contains("0.9", raw);
            Assert.DoesNotContain("0,9", raw);
            var hist = await pair.Client.GetHistoryAsync(tok, "navigation", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), HistoryGrain.Attempt);
            Assert.True(hist.Ok, hist.Refusal?.Message);
            Assert.Single(hist.Value!.Skills["navigation.route"]);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = culture; System.Globalization.CultureInfo.CurrentUICulture = ui; }
    }
}

/// <summary>⭐ CE-4761 part 2 (§41 CL-2) — the forwarder resolves the host on EVERY call, never a captured one; no host ⇒ <c>Unavailable</c>.
/// 🔴 Red-proof (compiles): the forwarder capturing <c>current()</c> once in its constructor ⇒ red.</summary>
public sealed class TrainingHostForwarderRails
{
    [Fact]
    public async Task TrainingHostForwarder_ResolvesEveryCall()
    {
        using var a = new TempStore(); using var b = new TempStore();
        var hostA = Hrot.Training.Hosting.TrainingHost.ForNas(System.IO.Path.GetDirectoryName(a.Root)!); var hostB = Hrot.Training.Hosting.TrainingHost.ForNas(System.IO.Path.GetDirectoryName(b.Root)!);
        var put = hostA.Store.PutInstructor(Samples.Instructor("only-in-a") with { Active = true }, 0); Assert.True(put.Ok, put.Refusal?.Message);                       // an instructor only A knows
        var sec = hostA.Store.SetSecret("instructor:only-in-a", "000000", 0); Assert.True(sec.Ok, sec.Refusal?.Message);

        Hrot.Training.Hosting.TrainingHost? current = hostA;
        var fwd = new TrainingHostForwarder(() => current);
        var inst = (IInstructorService)fwd;

        var first = await inst.LogInInstructorAsync("only-in-a", "000000"); Assert.True(first.Ok, first.Refusal?.Message);   // A answers
        current = hostB;
        Assert.Equal(RefusalCode.WrongPin, (await inst.LogInInstructorAsync("only-in-a", "000000")).Refusal!.Code);   // the swap is seen at the NEXT call: B has never heard of him
        current = null;
        Assert.Equal(RefusalCode.Unavailable, (await inst.LogInInstructorAsync("only-in-a", "000000")).Refusal!.Code);
        Assert.Equal(RefusalCode.Unavailable, (await ((ITrainingService)fwd).GetProgressAsync(new SessionToken("x"))).Refusal!.Code);
        current = hostA;
        Assert.True((await inst.LogInInstructorAsync("only-in-a", "000000")).Ok);                               // and back
    }

    /// <summary>⭐ ui's NOTE (CE-4812 sweep, `2026-12-02`) — the forwarder passes the caller's token (and the long poll's cursor) through: a held
    /// <c>WaitCheckInAsync</c> through it ENDS when its token is cancelled — the HTTP host's hold timeout becomes a 204, not a request held forever.
    /// 🔴 Red-proof (compiles): forward <c>default</c> as the token again ⇒ the wait never ends ⇒ red.</summary>
    [Fact]
    public async Task TrainingHostForwarder_PassesTheTokenAndTheCursor()
    {
        using var a = new TempStore();
        var stations = new InMemoryStationCatalog().Add(new StationDef("lane-3", true, "lane", Array.Empty<PositionDef>()));   // a KNOWN station: its wait HOLDS (an unknown one is refused at once)
        var host = Hrot.Training.Hosting.TrainingHost.ForNas(System.IO.Path.GetDirectoryName(a.Root)!, stations: stations);
        var fwd = (ITrainingService)new TrainingHostForwarder(() => host);
        using var cts = new System.Threading.CancellationTokenSource();
        var wait = fwd.WaitCheckInAsync("lane-3", "ci-0001", cts.Token);
        await Task.Delay(100);
        Assert.False(wait.IsCompleted);                                                                       // it is held (nothing checked in)
        cts.Cancel();
        var done = await Task.WhenAny(wait, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.Same(wait, done);                                                                              // it ended, by the caller's token
    }
}
