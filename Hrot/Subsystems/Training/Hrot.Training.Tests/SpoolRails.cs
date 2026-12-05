using Hrot.Training.Contracts;

namespace Hrot.Training.Tests;

/// <summary>CE-4721 — the attempt spool (DESIGN_Training_Data_And_Rules §25): written before it is sent, kept on Unavailable, exactly once STORED.</summary>
public class SpoolRails
{
    /// <summary>An inner whose RecordAttemptAsync is scripted and whose every other call is logged and answered with a fixed value.</summary>
    private sealed class ScriptedInner : ITrainingService
    {
        public readonly List<string> Calls = new();
        public Func<SessionToken, AttemptDraft, Result<ProgressSnapshot>> OnRecord = (_, _) => Result<ProgressSnapshot>.Success(new ProgressSnapshot(Array.Empty<AreaProgress>()));
        public Exception? ThrowOnRecord;
        public readonly List<string> Sent = new();
        public readonly Dictionary<string, object> Answers = new();

        private Task<Result<T>> Log<T>(string call, T fixedValue)
        {
            Calls.Add(call);
            var r = Result<T>.Success(fixedValue);
            Answers[call.Split(' ')[0]] = r;
            return Task.FromResult(r);
        }

        public Task<Result<Session>> LogInAsync(string m, string pin, string station, CancellationToken ct = default) => Log($"LogIn {m} {pin} {station}", new Session(new SessionToken("t"), new TraineeInfo("k", m, "n", "u"), Array.Empty<string>()));
        public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => Log($"LogOut {s.Value}", true);
        public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => Log($"GetAreas {s.Value}", Array.Empty<AreaOverview>());
        public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => Log($"GetOffer {s.Value} {area}", new Offer(Array.Empty<OfferStep>(), Array.Empty<OfferRecommendation>(), true));
        public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => Log($"GetBriefing {s.Value} {step.Step}", new Briefing(step, new ScenarioRunStamp("r", new ContentRef("p", 1, "h")), "t", "w", Array.Empty<IndicatorInfo>(), "r", null));
        public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) => Log($"StartAttempt {s.Value} {step.Step} {id.Value}", id);
        public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft d, CancellationToken ct = default) => Log($"Preview {s.Value} {d.Id.Value}", new AttemptPreview(new ProgressSnapshot(Array.Empty<AreaProgress>()), new ProgressSnapshot(Array.Empty<AreaProgress>()), null, Array.Empty<StepRef>(), Array.Empty<OfferRecommendation>()));
        public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => Log($"GetProgress {s.Value}", new ProgressSnapshot(Array.Empty<AreaProgress>()));
        public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime f, DateTime t, HistoryGrain g, CancellationToken ct = default) => Log($"GetHistory {s.Value} {area} {g}", new ProgressHistory(new(), new(), Array.Empty<LevelPoint>()));
        public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest r, CancellationToken ct = default) => Log($"CheckIn {r.RequestId}", Info(r.Station));
        public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => Log($"WaitCheckIn {station}", Info(station));
        public Task<Result<CheckOutResult>> CheckOutAsync(string ci, string reason, CancellationToken ct = default) => Log($"CheckOut {ci} {reason}", new CheckOutResult(ci, DateTime.UnixEpoch, Array.Empty<string>(), null));
        public Task<Result<CheckInInfo>> ValidateCheckInAsync(string ci, string station, CancellationToken ct = default) => Log($"ValidateCheckIn {ci} {station}", Info(station));
        public Task<Result<bool>> ReportReplicaAsync(string ci, string replica, bool lost, CancellationToken ct = default) => Log($"ReportReplica {ci} {replica} {lost}", true);
        public Task<Result<bool>> ReportDepartureAsync(string ci, string reason, CancellationToken ct = default) => Log($"ReportDeparture {ci} {reason}", true);

        private static CheckInInfo Info(string station) => new("r", "ci-1", "s-1", station, new TraineeInfo("k", "m", "n", "u"), Array.Empty<ReplicaInfo>(), null, CheckInMode.SelfTraining, "ready", DateTime.UnixEpoch);

        public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default)
        {
            Sent.Add(draft.Id.Value);
            if (ThrowOnRecord is not null) throw ThrowOnRecord;
            return Task.FromResult(OnRecord(s, draft));
        }
    }

    private static AttemptDraft Draft(string id) =>
        new(new AttemptId(id), new ScenarioRunStamp("r-1", new ContentRef("training/x", 1, "sha256:a")), VerdictSource.MemberRoot, Outcome.Go, "done",
            Samples.T0, Samples.T0.AddMinutes(5), 0, 300, Samples.Indicators(), null, null);

    private static Result<ProgressSnapshot> Unavailable() => Result<ProgressSnapshot>.Fail(RefusalCode.Unavailable, "away");
    private static Result<ProgressSnapshot> Ok() => Result<ProgressSnapshot>.Success(new ProgressSnapshot(Array.Empty<AreaProgress>()));

    private sealed class TempFolder : IDisposable
    {
        public string Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-spool-" + Guid.NewGuid().ToString("N"));
        public IEnumerable<string> Files() => Directory.Exists(Path) ? Directory.EnumerateFiles(Path) : Array.Empty<string>();
        public void Dispose() { try { Directory.Delete(Path, true); } catch (IOException) { } }
    }

    /// <summary>The real service on a seeded temp store, behind a decorator that loses the first <c>unavailable</c> answers (and, with <c>lostOk</c>, the stored attempt's answer).</summary>
    private sealed class FlakyAroundTheService : ITrainingService
    {
        private readonly ITrainingService _real;
        public int Unavailable; public bool LostOk; public int Calls;
        public FlakyAroundTheService(ITrainingService real) => _real = real;
        public async Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft d, CancellationToken ct = default)
        {
            Calls++;
            if (Unavailable > 0)
            {
                Unavailable--;
                if (LostOk) await _real.RecordAttemptAsync(s, d, ct);   // the service STORED it, the answer was lost
                return Result<ProgressSnapshot>.Fail(RefusalCode.Unavailable, "away");
            }
            return await _real.RecordAttemptAsync(s, d, ct);
        }
        public Task<Result<Session>> LogInAsync(string m, string p, string st, CancellationToken ct = default) => _real.LogInAsync(m, p, st, ct);
        public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => _real.LogOutAsync(s, ct);
        public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => _real.GetAreasAsync(s, ct);
        public Task<Result<Offer>> GetOfferAsync(SessionToken s, string a, CancellationToken ct = default) => _real.GetOfferAsync(s, a, ct);
        public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef st, CancellationToken ct = default) => _real.GetBriefingAsync(s, st, ct);
        public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef st, RunStamp r, AttemptId id, CancellationToken ct = default) => _real.StartAttemptAsync(s, st, r, id, ct);
        public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft d, CancellationToken ct = default) => _real.PreviewAsync(s, d, ct);
        public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => _real.GetProgressAsync(s, ct);
        public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string a, DateTime f, DateTime t, HistoryGrain g, CancellationToken ct = default) => _real.GetHistoryAsync(s, a, f, t, g, ct);
        public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest r, CancellationToken ct = default) => _real.CheckInAsync(r, ct);
        public Task<Result<CheckInInfo>> WaitCheckInAsync(string st, string? after = null, CancellationToken ct = default) => _real.WaitCheckInAsync(st, after, ct);
        public Task<Result<CheckOutResult>> CheckOutAsync(string c, string r, CancellationToken ct = default) => _real.CheckOutAsync(c, r, ct);
        public Task<Result<CheckInInfo>> ValidateCheckInAsync(string c, string st, CancellationToken ct = default) => _real.ValidateCheckInAsync(c, st, ct);
        public Task<Result<bool>> ReportDepartureAsync(string c, string r, CancellationToken ct = default) => _real.ReportDepartureAsync(c, r, ct);
        public Task<Result<bool>> ReportReplicaAsync(string c, string rep, bool lost, CancellationToken ct = default) => _real.ReportReplicaAsync(c, rep, lost, ct);
    }

    [Fact]
    public async Task Spool_ExactlyOnce()
    {
        using var env = new ServiceEnv(); using var folder = new TempFolder();
        var token = env.LogIn();
        var id = new AttemptId("att-lane-3-0001");
        Assert.True(env.Core.StartAttempt(token, ServiceEnv.N("N-1"), ServiceEnv.Run(), id).Ok);
        var flaky = new FlakyAroundTheService(env.Embedded) { Unavailable = 2 };
        var spool = new SpoolingTrainingService(flaky, folder.Path);

        // the inner answers Unavailable twice, then accepts
        var first = await spool.RecordAttemptAsync(token, env.Draft(id.Value));
        Assert.Equal(RefusalCode.Unavailable, first.Refusal!.Code);                       // A-3: saved, answered Unavailable
        Assert.Equal(1, spool.Pending);
        Assert.Empty(env.Store.Attempts("dev-trainee-1").Value!);
        await spool.FlushAsync();                                                           // still away
        Assert.Equal(1, spool.Pending);
        await spool.FlushAsync();                                                           // accepted: removed
        Assert.Equal(0, spool.Pending);
        await spool.FlushAsync();                                                           // nothing left to send
        Assert.Equal(id.Value, Assert.Single(env.Store.Attempts("dev-trainee-1").Value!).Id);   // stored ONCE
        Assert.Equal(3, flaky.Calls);

        // a resend after a LOST OK stores nothing new: the service stored it, the answer never arrived
        var id2 = new AttemptId("att-lane-3-0002");
        Assert.True(env.Core.StartAttempt(token, ServiceEnv.N("N-1"), ServiceEnv.Run(), id2).Ok);
        flaky.Unavailable = 1; flaky.LostOk = true;
        var lost = await spool.RecordAttemptAsync(token, env.Draft(id2.Value));
        Assert.Equal(RefusalCode.Unavailable, lost.Refusal!.Code);
        Assert.Equal(1, spool.Pending);
        Assert.Equal(2, env.Store.Attempts("dev-trainee-1").Value!.Length);                // stored already (the answer was lost)
        await spool.FlushAsync();
        Assert.Equal(0, spool.Pending);
        Assert.Equal(new[] { id.Value, id2.Value }, env.Store.Attempts("dev-trainee-1").Value!.Select(a => a.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray());   // still two: nothing new
    }

    [Fact]
    public async Task Spool_SurvivesARestart()
    {
        using var env = new ServiceEnv(); using var folder = new TempFolder();
        var token = env.LogIn();
        var a = new AttemptId("att-lane-3-0001"); var b = new AttemptId("att-lane-3-0002");
        Assert.True(env.Core.StartAttempt(token, ServiceEnv.N("N-1"), ServiceEnv.Run(), a).Ok);
        Assert.True(env.Core.StartAttempt(token, ServiceEnv.N("N-1"), ServiceEnv.Run(), b).Ok);

        var away = new ScriptedInner { OnRecord = (_, _) => Unavailable() };
        var before = new SpoolingTrainingService(away, folder.Path);
        await before.RecordAttemptAsync(token, env.Draft(a.Value));
        await before.RecordAttemptAsync(token, env.Draft(b.Value));
        Assert.Equal(2, before.Pending);
        Assert.Equal(2, folder.Files().Count(f => f.EndsWith(".json")));                    // on disk, one file per attempt

        // the station restarts: a NEW decorator over the same folder sends what the old one kept — at construction
        var after = new SpoolingTrainingService(env.Embedded, folder.Path);
        Assert.Equal(0, after.Pending);
        Assert.Equal(new[] { a.Value, b.Value }, env.Store.Attempts("dev-trainee-1").Value!.Select(x => x.Id).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Empty(folder.Files());
    }

    [Fact]
    public async Task Spool_RefusalIsNotKept()
    {
        using var folder = new TempFolder();
        var inner = new ScriptedInner { OnRecord = (_, _) => Result<ProgressSnapshot>.Fail(RefusalCode.StepLocked, "locked") };
        var spool = new SpoolingTrainingService(inner, folder.Path);

        var r = await spool.RecordAttemptAsync(new SessionToken("s"), Draft("a1"));
        Assert.Equal(RefusalCode.StepLocked, r.Refusal!.Code);                              // the flow shows it
        Assert.Equal(0, spool.Pending);
        Assert.Empty(folder.Files());                                                         // and nothing is kept for it

        // written BEFORE it is sent: the file exists while the inner is being asked
        int filesWhileSending = -1;
        inner.OnRecord = (_, _) => { filesWhileSending = folder.Files().Count(); return Ok(); };
        await spool.RecordAttemptAsync(new SessionToken("s"), Draft("a2"));
        Assert.Equal(1, filesWhileSending);
        Assert.Equal(0, spool.Pending);

        // an id that cannot name a file is refused, and nothing is written or sent
        inner.Sent.Clear();
        var bad = await spool.RecordAttemptAsync(new SessionToken("s"), Draft("../x"));
        Assert.Equal(RefusalCode.InvalidInput, bad.Refusal!.Code);
        Assert.Empty(inner.Sent); Assert.Empty(folder.Files());
    }

    /// <summary>SP-3 — a RESEND refused with something other than Unavailable (UnknownStep after a service restart) stays, is counted and reported; a transport exception keeps it too.</summary>
    [Fact]
    public async Task Spool_RefusedResend_IsKeptAndReported_NeverDroppedSilently()
    {
        using var folder = new TempFolder();
        var inner = new ScriptedInner { OnRecord = (_, _) => Unavailable() };
        var spool = new SpoolingTrainingService(inner, folder.Path);
        await spool.RecordAttemptAsync(new SessionToken("s-old"), Draft("a1"));
        Assert.Equal(1, spool.Pending);

        inner.OnRecord = (_, _) => Result<ProgressSnapshot>.Fail(RefusalCode.UnknownStep, "This session did not start that attempt.");
        await spool.FlushAsync();
        Assert.Equal(1, spool.Pending);                                                      // kept, counted
        Assert.Equal(RefusalCode.UnknownStep, spool.Stuck["a1"]);                            // and reported with its code
        await spool.FlushAsync();
        Assert.Equal(1, spool.Pending);

        // the draft carries the session it was recorded under
        Assert.Equal("s-old", spool.Spool.All().Single().Session);

        // a transport exception keeps it and answers Unavailable; oldest first, the flush stops at the first Unavailable
        inner.ThrowOnRecord = new HttpRequestException("down");
        var r = await spool.RecordAttemptAsync(new SessionToken("s-new"), Draft("a2"));
        Assert.Equal(RefusalCode.Unavailable, r.Refusal!.Code);
        Assert.Equal(2, spool.Pending);
        inner.ThrowOnRecord = null; inner.OnRecord = (_, _) => Ok();
        await spool.FlushAsync();
        Assert.Equal(0, spool.Pending);
        Assert.Empty(spool.Stuck);
    }

    [Fact]
    public async Task Spool_ForwardsEverythingElse()
    {
        using var folder = new TempFolder();
        var inner = new ScriptedInner();
        ITrainingService spool = new SpoolingTrainingService(inner, folder.Path);
        var s = new SessionToken("tok"); var step = new StepRef("nav-basic", 1, "N-1");

        var login = await spool.LogInAsync("DEV-001", "000000", "lane-3");
        Assert.Equal("dev", login.Value!.Trainee.MilitaryId == "DEV-001" ? "dev" : "x");
        await spool.LogOutAsync(s); await spool.GetAreasAsync(s); await spool.GetOfferAsync(s, "navigation"); await spool.GetBriefingAsync(s, step);
        await spool.StartAttemptAsync(s, step, new ScenarioRunStamp("r", new ContentRef("p", 1, "h")), new AttemptId("att-1"));
        await spool.PreviewAsync(s, Draft("att-1")); await spool.GetProgressAsync(s);
        await spool.GetHistoryAsync(s, "navigation", Samples.T0, Samples.T0.AddDays(1), HistoryGrain.Week);
        await spool.CheckInAsync(new CheckInRequest("req", "lane-3", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining));
        await spool.WaitCheckInAsync("lane-3"); await spool.CheckOutAsync("ci-1", "done"); await spool.ValidateCheckInAsync("ci-1", "lane-3"); await spool.ReportDepartureAsync("ci-1", "gone");

        Assert.Equal(new[]
        {
            "LogIn DEV-001 000000 lane-3", "LogOut tok", "GetAreas tok", "GetOffer tok navigation", "GetBriefing tok N-1", "StartAttempt tok N-1 att-1", "Preview tok att-1", "GetProgress tok",
            "GetHistory tok navigation Week", "CheckIn req", "WaitCheckIn lane-3", "CheckOut ci-1 done", "ValidateCheckIn ci-1 lane-3", "ReportDeparture ci-1 gone",
        }, inner.Calls.ToArray());
        Assert.Empty(inner.Sent);                         // none of them is a RecordAttempt: nothing was spooled or sent
        Assert.Empty(folder.Files());
        Assert.True((await spool.GetOfferAsync(s, "navigation")).Value!.Guided);   // the inner's answer comes back unchanged
    }

    /// <summary>⭐ CE-4727 MR-2 — the spool over the host's <see cref="Hrot.Training.Hosting.OfflineSwitch"/>: an attempt recorded while offline is KEPT (the flow sees "saved"), nothing reaches the service;
    /// back online a flush sends it, exactly once. 🔴 Red-proof: the spool dropping a draft on Unavailable ⇒ the inner never sees it ⇒ red.</summary>
    [Fact]
    public async Task Spool_OverTheOfflineSwitch_KeepsWhileOffline_AndSendsOnceWhenBack()
    {
        using var folder = new TempFolder();
        var inner = new ScriptedInner();
        var link = new Hrot.Training.Hosting.OfflineSwitch(inner);
        var spool = new SpoolingTrainingService(link, folder.Path);
        var s = new SessionToken("tok");

        link.Offline = true;
        var kept = await spool.RecordAttemptAsync(s, Draft("att-off-1"));
        Assert.Equal(RefusalCode.Unavailable, kept.Refusal!.Code);   // "saved, will be sent"
        Assert.Equal(1, spool.Pending);
        Assert.Empty(inner.Sent);                                    // nothing reached the service

        await spool.FlushAsync();                                    // still away: nothing moves, nothing is lost
        Assert.Equal(1, spool.Pending); Assert.Empty(inner.Sent);

        link.Offline = false;
        await spool.FlushAsync();
        Assert.Equal(0, spool.Pending);
        Assert.Equal(new[] { "att-off-1" }, inner.Sent.ToArray());   // sent exactly once
        await spool.FlushAsync();
        Assert.Single(inner.Sent);
    }
}
