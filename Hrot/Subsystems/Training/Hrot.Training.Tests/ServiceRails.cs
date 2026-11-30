using Fdp.Toolkit.Orchestration;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;
using static Hrot.Training.Tests.RulesKit;

namespace Hrot.Training.Tests;

/// <summary>A temp NAS seeded from the REAL <c>&lt;repo&gt;/training/</c> (§22), the store over it, two catalogues and the service — all on one fake clock.</summary>
internal sealed class ServiceEnv : IDisposable
{
    public string Parent = Path.Combine(Path.GetTempPath(), "hrot-svc-" + Guid.NewGuid().ToString("N"));
    public FakeClock Clock = new();
    public JsonFolderTrainingStore Store;
    public InMemoryStepCatalog Steps = new();
    public InMemoryStationCatalog Stations = new();
    public TrainingService Core;
    public EmbeddedTrainingService Embedded;

    public ServiceEnv(TrainingServiceOptions? options = null)
    {
        string? repo = AppContext.BaseDirectory;
        while (repo is not null && !File.Exists(Path.Combine(repo, "HROT.sln"))) repo = Path.GetDirectoryName(repo);
        string src = Path.Combine(Parent, "src"), nas = Path.Combine(Parent, "nas");
        Directory.CreateDirectory(src); Directory.CreateDirectory(nas);
        string from = Path.Combine(repo!, "training");
        foreach (string f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            string dst = Path.Combine(src, "training", Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(f, dst);
        }
        ContentSeed.SeedTreeFrom(src, nas);
        Store = new JsonFolderTrainingStore(Path.Combine(nas, "training"), Clock);

        string[] skills = { "navigation.route", "navigation.pace" };
        Steps.Add(new StepInfo("nav-basic", "N-1", "navigation", 1, "training", skills))
             .Add(new StepInfo("nav-basic", "N-2", "navigation", 1, "rehearsal", skills))
             .Add(new StepInfo("nav-basic", "N-3", "navigation", 2, "training", skills))
             .Add(new StepInfo("nav-basic", "N-4", "navigation", 2, "rehearsal", skills))
             .Add(new ScenarioInfo("training/navigation/nav-n1-three-checkpoints", "Three checkpoints", "Find three checkpoints.", "Stay out of the forbidden area.",
                                   new[] { new IndicatorInfo("cp", "Checkpoints", "flag", "count", 3, 0, "all", true) }, 1, "sha256:x"));
        Stations.Add(new StationDef("lane-3", true, "lane", Array.Empty<PositionDef>()))
                .Add(new StationDef("lane-5", true, "lane", Array.Empty<PositionDef>()))
                .Add(new StationDef("off", false, "lane", Array.Empty<PositionDef>()))
                .Add(new StationDef("cabin-2", true, "cabin", new[]
                {
                    new PositionDef("Driver", 65557, "Driver", "wheel-usb-hid"), new PositionDef("Gunner", 131093, "Gunner", "handles-usb-hid"),
                }))
                .Add(new ReplicaDef("R-1", "rifle", 650, true)).Add(new ReplicaDef("R-2", "rifle", 650, true)).Add(new ReplicaDef("R-OFF", "rifle", 650, false));
        Core = new TrainingService(Store, Steps, Stations, Clock, options);
        Embedded = new EmbeddedTrainingService(Core);
    }

    public SessionToken LogIn(string militaryId = "DEV-001", string station = "lane-3")
    {
        var r = Core.LogIn(militaryId, "000000", station);
        Assert.True(r.Ok, r.Refusal?.Message);
        return r.Value!.Token;
    }

    public static ScenarioRunStamp Run(string runId = "r-1") => new(runId, new ContentRef("training/navigation/nav-n1-three-checkpoints", 1, "sha256:x"));
    public static StepRef N(string step, int version = 1) => new("nav-basic", version, step);

    public AttemptDraft Draft(string id, Outcome outcome = Outcome.Go, double score = 0.9, string runId = "r-1") =>
        new(new AttemptId(id), Run(runId), VerdictSource.MemberRoot, outcome, "done", Clock.UtcNow, Clock.UtcNow.AddMinutes(5), 0, 300,
            new[]
            {
                new IndicatorValue { Id = "cp", Skill = "navigation.route", Value = 3, Unit = "count", Score = score, State = "Achieved" },
                new IndicatorValue { Id = "t", Skill = "navigation.pace", Value = 280, Unit = "s", Score = score, State = "Achieved" },
            }, null, null);

    public void Dispose() { try { Directory.Delete(Parent, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
}

/// <summary>§23 SV-8 — one suite run against every <see cref="ITrainingService"/> that implements the rules: the embedded one now, the HTTP client at CE-4752.</summary>
public abstract class TrainingServiceContract
{
    internal abstract ITrainingService Create(ServiceEnv env);

    [Fact]
    public async Task Contract_RoundTrip()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);

        Assert.Equal(RefusalCode.WrongPin, (await svc.LogInAsync("DEV-001", "999999", "lane-3")).Refusal!.Code);
        var login = await svc.LogInAsync("DEV-001", "000000", "lane-3");
        Assert.True(login.Ok);
        var tok = login.Value!.Token;
        Assert.Equal("dev-trainee-1", login.Value.Trainee.Key);
        Assert.Equal(new[] { "nav-basic" }, login.Value.Plans);

        var areas = (await svc.GetAreasAsync(tok)).Value!;
        var nav = Assert.Single(areas);
        Assert.Equal("navigation", nav.Area); Assert.Equal(0, nav.LevelHeld); Assert.Equal(Readiness.NotYet, nav.Readiness);

        var offer = (await svc.GetOfferAsync(tok, "navigation")).Value!;
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4" }, offer.Steps.Select(x => x.Step.Step).ToArray());
        Assert.Equal(StepOpen.Open, offer.Steps[0].Open);
        Assert.Equal("Three checkpoints", offer.Steps[0].Title);
        Assert.Equal(StepOpen.Locked, offer.Steps[1].Open);
        Assert.False(string.IsNullOrEmpty(offer.Steps[1].Why));
        Assert.Equal("N-1", offer.Recommended[0].Step.Step);
        Assert.False(offer.Guided);

        var brief = (await svc.GetBriefingAsync(tok, ServiceEnv.N("N-1"))).Value!;
        Assert.Equal("Find three checkpoints.", brief.What); Assert.Null(brief.GateReason);
        Assert.Equal("training/navigation/nav-n1-three-checkpoints", ((ScenarioRunStamp)brief.Run).Scenario.Path);

        var id = new AttemptId("att-lane-3-0001");
        Assert.Equal(id, (await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id)).Value);
        Assert.Equal(RefusalCode.StepLocked, (await svc.StartAttemptAsync(tok, ServiceEnv.N("N-2"), ServiceEnv.Run(), new AttemptId("att-lane-3-0002"))).Refusal!.Code);

        var draft = env.Draft(id.Value);
        var preview = (await svc.PreviewAsync(tok, draft)).Value!;
        Assert.Contains(preview.Unlocked, x => x.Step == "N-2");                 // the Go would open the rehearsal
        Assert.Empty((await svc.GetProgressAsync(tok)).Value!.Areas.Single().Skills);   // …and nothing was stored

        var after = (await svc.RecordAttemptAsync(tok, draft)).Value!.Areas.Single();
        Assert.Equal(0.9, after.Skills["navigation.route"], 6);
        Assert.Equal(Readiness.Ready, after.Readiness);
        Assert.Equal(TrainingJson.Serialize(after), TrainingJson.Serialize((await svc.GetProgressAsync(tok)).Value!.Areas.Single()));

        var offer2 = (await svc.GetOfferAsync(tok, "navigation")).Value!;
        Assert.Equal(StepOpen.Open, offer2.Steps[1].Open);                        // N-2: proficiency of N-1's skills is ready
        Assert.Equal("0.90", offer2.Steps[0].Best); Assert.Equal(1, offer2.Steps[0].Attempts);
        Assert.Equal(StepOpen.Locked, offer2.Steps[2].Open);                      // level 2 needs a held level 1

        var hist = (await svc.GetHistoryAsync(tok, "navigation", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), HistoryGrain.Attempt)).Value!;
        Assert.Single(hist.Skills["navigation.route"]); Assert.Single(hist.Indicators["cp"]); Assert.Empty(hist.Levels);

        // the check-in round trip: another trainee checks in at the lane while the station waits
        var wait = svc.WaitCheckInAsync("lane-5");
        Assert.False(wait.IsCompleted);
        var ci = await svc.CheckInAsync(new CheckInRequest("req-1", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.True(ci.Ok, ci.Refusal?.Message);
        Assert.Equal(ci.Value!.CheckIn, (await wait.WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);
        Assert.True((await svc.ValidateCheckInAsync(ci.Value.CheckIn, "lane-5")).Ok);
        Assert.Equal(RefusalCode.CheckInElsewhere, (await svc.ValidateCheckInAsync(ci.Value.CheckIn, "lane-3")).Refusal!.Code);
        var outRes = (await svc.CheckOutAsync(ci.Value.CheckIn, "done")).Value!;
        Assert.Equal(new[] { "R-1" }, outRes.Released);
        Assert.Equal(RefusalCode.CheckedOut, (await svc.ValidateCheckInAsync(ci.Value.CheckIn, "lane-5")).Refusal!.Code);

        Assert.True((await svc.LogOutAsync(tok)).Ok);
        Assert.Equal(RefusalCode.SessionExpired, (await svc.GetProgressAsync(tok)).Refusal!.Code);
    }
    /// <summary>
    /// ⭐ FS-G6 FR-4 — <c>ReportReplicaAsync</c> records the replica lost / back ON the check-in (<see cref="ReplicaInfo.Lost"/>), visible to the next read; a replica the check-in does not hold, an unknown
    /// check-in and a closed one are refused. Run by the embedded service AND through HTTP (the route <c>POST /api/v1/checkins/{id}/replicas/{replicaId}</c>).
    /// 🔴 Red-proof (compiles): <c>ReportReplica</c> not writing the flag ⇒ the read-back stays false ⇒ red.
    /// </summary>
    [Fact]
    public async Task ReportReplica_RoundTrips()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var ci = await svc.CheckInAsync(new CheckInRequest("req-rr", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.True(ci.Ok, ci.Refusal?.Message);
        Assert.False(ci.Value!.Replicas.Single().Lost);

        Assert.True((await svc.ReportReplicaAsync(ci.Value.CheckIn, "R-1", true)).Ok);
        Assert.True((await svc.ValidateCheckInAsync(ci.Value.CheckIn, "lane-5")).Value!.Replicas.Single().Lost);     // recorded on the check-in
        Assert.True((await svc.ReportReplicaAsync(ci.Value.CheckIn, "R-1", true)).Ok);                                // idempotent
        Assert.True((await svc.ReportReplicaAsync(ci.Value.CheckIn, "R-1", false)).Ok);
        Assert.False((await svc.ValidateCheckInAsync(ci.Value.CheckIn, "lane-5")).Value!.Replicas.Single().Lost);    // back

        Assert.Equal(RefusalCode.UnknownReplica, (await svc.ReportReplicaAsync(ci.Value.CheckIn, "R-2", true)).Refusal!.Code);
        Assert.Equal(RefusalCode.NotCheckedIn, (await svc.ReportReplicaAsync("ci-9999", "R-1", true)).Refusal!.Code);
        Assert.True((await svc.CheckOutAsync(ci.Value.CheckIn, "done")).Ok);
        Assert.Equal(RefusalCode.CheckedOut, (await svc.ReportReplicaAsync(ci.Value.CheckIn, "R-1", true)).Refusal!.Code);
    }

    /// <summary>⭐ the long-poll CURSOR: the service keeps no delivered state — an answer the caller never received (a dropped connection) is returned again by the next wait with the same
    /// <c>after</c>. 🔴 Red-proof (compiles): marking a check-in Delivered when a waiter takes it ⇒ the second wait pends ⇒ red.</summary>
    [Fact]
    public async Task WaitCheckIn_LostAnswer_IsDeliveredAgain()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var first = svc.WaitCheckInAsync("lane-5");
        var ci = await svc.CheckInAsync(new CheckInRequest("req-lost", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.True(ci.Ok, ci.Refusal?.Message);
        Assert.Equal(ci.Value!.CheckIn, (await first.WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);   // …and the station never got that answer: it waits again with the same cursor
        var again = svc.WaitCheckInAsync("lane-5");
        Assert.Equal(ci.Value.CheckIn, (await again.WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);
    }

    /// <summary>The cursor skips what the caller has seen and returns the OLDEST open one after it (creation order); a closed check-in is never returned.</summary>
    [Fact]
    public async Task WaitCheckIn_Cursor_SkipsSeen()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var a = (await svc.CheckInAsync(new CheckInRequest("req-a", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining))).Value!;
        var b = (await svc.CheckInAsync(new CheckInRequest("req-b", "lane-5", "DEV-001", null, new[] { "R-2" }, null, CheckInMode.SelfTraining))).Value!;
        Assert.Equal(a.CheckIn, (await svc.WaitCheckInAsync("lane-5").WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);            // the oldest open one
        Assert.Equal(b.CheckIn, (await svc.WaitCheckInAsync("lane-5", a.CheckIn).WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);  // after the first: the second
        var none = svc.WaitCheckInAsync("lane-5", b.CheckIn);
        await Task.Delay(200);
        Assert.False(none.IsCompleted);                                                                                                  // nothing after the last one: it waits
        await svc.CheckOutAsync(a.CheckIn, "done");
        Assert.Equal(b.CheckIn, (await svc.WaitCheckInAsync("lane-5").WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);            // a closed one is no longer offered
    }
}

public sealed class EmbeddedTrainingServiceContract : TrainingServiceContract
{
    internal override ITrainingService Create(ServiceEnv env) => env.Embedded;
}

/// <summary>CE-4720 — the service's rails (DESIGN_Training_Data_And_Rules §23), through the sync core on one fake clock.</summary>
public class ServiceRails
{
    [Fact]
    public void LogIn_Lockout()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        for (int tries = 4; tries >= 1; tries--)
        {
            var r = s.LogIn("DEV-001", "111111", "lane-3");
            Assert.Equal(RefusalCode.WrongPin, r.Refusal!.Code);
            Assert.Contains($"{tries} {(tries == 1 ? "try" : "tries")} left", r.Refusal.Message);
        }
        // a right PIN before the 5th wrong one resets the count
        var tok = env.LogIn();
        Assert.True(s.LogOut(tok).Ok);
        for (int i = 0; i < 4; i++) Assert.Equal(RefusalCode.WrongPin, s.LogIn("DEV-001", "111111", "lane-3").Refusal!.Code);
        Assert.Equal(4, env.Store.Lockout("trainee:dev-trainee-1").Value!.FailedAttempts);

        // the 5th wrong one locks, and the refusal names when it lifts
        var fifth = s.LogIn("DEV-001", "111111", "lane-3");
        Assert.Equal(RefusalCode.LockedOut, fifth.Refusal!.Code);
        Assert.Contains("2026-11-29 08:15 UTC", fifth.Refusal.Message);
        Assert.Equal(env.Clock.UtcNow.AddMinutes(15), env.Store.Lockout("trainee:dev-trainee-1").Value!.LockedUntil);
        var right = s.LogIn("DEV-001", "000000", "lane-3");                                  // even the right PIN, while locked
        Assert.Equal(RefusalCode.LockedOut, right.Refusal!.Code);
        Assert.Contains("08:15", right.Refusal.Message);

        env.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.True(s.LogIn("DEV-001", "000000", "lane-3").Ok);
        Assert.Null(env.Store.Lockout("trainee:dev-trainee-1").Value!.LockedUntil);
        Assert.Equal(0, env.Store.Lockout("trainee:dev-trainee-1").Value!.FailedAttempts);

        // a lock that has lifted starts the count afresh
        var b = new ServiceEnv();
        using (b)
        {
            for (int i = 0; i < 5; i++) b.Core.LogIn("DEV-002", "111111", "lane-3");
            b.Clock.Advance(TimeSpan.FromMinutes(16));
            Assert.Contains("4 tries left", b.Core.LogIn("DEV-002", "111111", "lane-3").Refusal!.Message);
        }

        // the seed's locked-out trainee, and the other refusals
        var locked = s.LogIn("DEV-003", "000000", "lane-3");
        Assert.Equal(RefusalCode.LockedOut, locked.Refusal!.Code); Assert.Contains("2099-01-01", locked.Refusal.Message);
        Assert.Equal(RefusalCode.UnknownTrainee, s.LogIn("NOBODY", "000000", "lane-3").Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownStation, s.LogIn("DEV-002", "000000", "nowhere").Refusal!.Code);
        Assert.Equal(RefusalCode.StationInactive, s.LogIn("DEV-002", "000000", "off").Refusal!.Code);
        var dev2 = env.Store.Trainee("dev-trainee-2").Value!;
        env.Store.MarkDeleted("dev-trainee-2", "instructor:x", dev2.Version);
        Assert.Equal(RefusalCode.Deleted, s.LogIn("DEV-002", "000000", "lane-3").Refusal!.Code);
    }

    [Fact]
    public void LogIn_OneSession()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var tok = env.LogIn("DEV-001", "lane-3");
        var second = s.LogIn("DEV-001", "000000", "lane-5");
        Assert.Equal(RefusalCode.SessionElsewhere, second.Refusal!.Code);
        Assert.Contains("lane-3", second.Refusal.Message); Assert.Contains("2026-11-29 08:00 UTC", second.Refusal.Message);

        Assert.True(env.LogIn("DEV-002", "lane-5").Value.Length > 0);                     // another trainee is fine
        Assert.True(s.LogOut(tok).Ok);
        Assert.Equal(RefusalCode.SessionExpired, s.LogOut(tok).Refusal!.Code);
        var tok2 = env.LogIn("DEV-001", "lane-5");

        // an idle session expires, and then he may log in again
        env.Clock.Advance(TimeSpan.FromHours(11));
        Assert.True(s.GetProgress(tok2).Ok);                                               // use keeps it alive…
        env.Clock.Advance(TimeSpan.FromHours(11));
        Assert.True(s.GetProgress(tok2).Ok);
        env.Clock.Advance(TimeSpan.FromHours(13));                                          // …13 h idle does not
        Assert.Equal(RefusalCode.SessionExpired, s.GetProgress(tok2).Refusal!.Code);
        Assert.True(s.LogIn("DEV-001", "000000", "lane-3").Ok);
    }

    [Fact]
    public void StartAttempt_RefusesALockedStep()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var tok = env.LogIn();

        var locked = s.StartAttempt(tok, ServiceEnv.N("N-2"), ServiceEnv.Run(), new AttemptId("a-n2"));
        Assert.Equal(RefusalCode.StepLocked, locked.Refusal!.Code);
        Assert.Contains("release", locked.Refusal.Message);
        var part = s.StartAttempt(tok, ServiceEnv.N("N-3"), ServiceEnv.Run(), new AttemptId("a-n3"));
        Assert.Equal(RefusalCode.StepLocked, part.Refusal!.Code);
        Assert.Contains("Needs level 1", part.Refusal.Message);
        Assert.Equal(RefusalCode.UnknownStep, s.StartAttempt(tok, ServiceEnv.N("N-9"), ServiceEnv.Run(), new AttemptId("a-n9")).Refusal!.Code);
        Assert.Equal(RefusalCode.ScenarioChanged, s.StartAttempt(tok, ServiceEnv.N("N-1", version: 7), ServiceEnv.Run(), new AttemptId("a-n1v")).Refusal!.Code);
        Assert.Equal(RefusalCode.ScenarioChanged, s.StartAttempt(tok, ServiceEnv.N("N-1"),
            new ScenarioRunStamp("r", new ContentRef("training/navigation/nav-n1-three-checkpoints", 1, "sha256:OTHER")), new AttemptId("a-n1h")).Refusal!.Code);
        Assert.True(s.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), new AttemptId("a-n1")).Ok);
        Assert.Empty(env.Store.Attempts("dev-trainee-1").Value!);   // a refusal, or a start, stores nothing

        // a gated rehearsal: unlocked by proficiency, but a NoGo cooled it down and re-training is owed
        var good = Att(env.Clock.UtcNow.AddHours(-2), Outcome.Go, "training", step: "N-1", ind: new[] { ("navigation.route", 0.9), ("navigation.pace", 0.9) }) with { Trainee = "dev-trainee-1" };
        var noGo = Att(env.Clock.UtcNow.AddMinutes(-10), Outcome.NoGo, "rehearsal", step: "N-2", ind: ("navigation.discipline", 0.3)) with { Trainee = "dev-trainee-1" };
        Assert.True(env.Store.AppendAttempt(good).Ok); Assert.True(env.Store.AppendAttempt(noGo).Ok);
        var gated = s.StartAttempt(tok, ServiceEnv.N("N-2"), ServiceEnv.Run(), new AttemptId("a-n2g"));
        Assert.Equal(RefusalCode.RehearsalGated, gated.Refusal!.Code);
        Assert.Contains("rehearsal opens in", gated.Refusal.Message);
        // the list shows exactly what the start enforces
        Assert.Equal(StepOpen.Gated, s.GetOffer(tok, "navigation").Value!.Steps.Single(x => x.Step.Step == "N-2").Open);
    }

    [Fact]
    public void RecordAttempt_Idempotent()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var tok = env.LogIn();
        var id = new AttemptId("att-lane-3-0001");
        Assert.True(s.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id).Ok);
        Assert.Equal(id, s.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id).Value);   // a repeated start answers itself

        var draft = env.Draft(id.Value);
        var first = s.RecordAttempt(tok, draft);
        var again = s.RecordAttempt(tok, draft);
        Assert.True(first.Ok); Assert.True(again.Ok);
        Assert.Equal(TrainingJson.Serialize(first.Value), TrainingJson.Serialize(again.Value));
        var stored = Assert.Single(env.Store.Attempts("dev-trainee-1").Value!);
        Assert.Equal("att-lane-3-0001", stored.Id);
        Assert.Equal("r-1@editor", stored.RunKey);                                              // §18.1: <runId>@<role>
        Assert.Equal(("navigation", 1, "training", "dev"), (stored.Area, stored.Level, stored.Kind, stored.Unit));
        Assert.Equal(tok.Value, stored.Session); Assert.Equal("lane-3", stored.Station);
        Assert.Equal(new PlanStamp { Id = "nav-basic", Version = 1, Step = "N-1" }, stored.Plan);

        // an id this session never started is refused, and so is another session's
        Assert.Equal(RefusalCode.UnknownStep, s.RecordAttempt(tok, env.Draft("never-started")).Refusal!.Code);
        var other = env.LogIn("DEV-002", "lane-5");
        Assert.Equal(RefusalCode.UnknownStep, s.RecordAttempt(other, draft).Refusal!.Code);
        Assert.Single(env.Store.Attempts("dev-trainee-1").Value!);

        // the host role is an option
        using var b = new ServiceEnv(new TrainingServiceOptions { HostRole = "node-3" });
        var t2 = b.LogIn();
        b.Core.StartAttempt(t2, ServiceEnv.N("N-1"), ServiceEnv.Run(), id);
        b.Core.RecordAttempt(t2, b.Draft(id.Value));
        Assert.Equal("r-1@node-3", b.Store.Attempts("dev-trainee-1").Value!.Single().RunKey);
    }

    [Fact]
    public void Abandoned_Sweep()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var tok = env.LogIn();
        Assert.True(s.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), new AttemptId("a1")).Ok);
        DateTime started = env.Clock.UtcNow;

        env.Clock.Advance(TimeSpan.FromHours(23).Add(TimeSpan.FromMinutes(59)));
        env.LogIn("DEV-002", "lane-5");                                                          // any call sweeps: nothing is due yet
        Assert.Empty(env.Store.Attempts("dev-trainee-1").Value!);

        env.Clock.Advance(TimeSpan.FromMinutes(2));
        var tok2 = env.LogIn("DEV-001", "lane-3");                                               // …24 h later it is written Abandoned
        var a = Assert.Single(env.Store.Attempts("dev-trainee-1").Value!);
        Assert.Equal(Outcome.Abandoned, a.Outcome); Assert.Equal("a1", a.Id);
        Assert.Equal(started.AddHours(24), a.EndedUtc);
        Assert.Contains("abandoned", a.EndReason);

        // it counts nowhere
        Assert.Equal(RefusalCode.SessionExpired, s.GetProgress(tok).Refusal!.Code);              // the old session idled out long ago
        Assert.Equal(RefusalCode.UnknownStep, s.RecordAttempt(tok2, env.Draft("a1")).Refusal!.Code);   // and a new one never started it
        Assert.Empty(s.GetProgress(tok2).Value!.Areas.Single().Skills);

        // swept once, not again
        env.Clock.Advance(TimeSpan.FromHours(5));
        s.GetProgress(tok2);
        Assert.Single(env.Store.Attempts("dev-trainee-1").Value!);
    }

    [Fact]
    public void CheckIn_Lifecycle()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var ci = s.CheckIn(new CheckInRequest("r1", "lane-3", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Value!;
        Assert.Equal(CheckInPhase.Open, s.PhaseOf(ci.CheckIn));
        Assert.Equal("ready", s.ValidateCheckIn(ci.CheckIn, "lane-3").Value!.State);

        // Open → Playing when his session starts an attempt
        var tok = new SessionToken(ci.SessionId);
        Assert.True(s.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), new AttemptId("att-1")).Ok);
        Assert.Equal(CheckInPhase.Playing, s.PhaseOf(ci.CheckIn));
        Assert.Equal("playing", s.ValidateCheckIn(ci.CheckIn, "lane-3").Value!.State);
        Assert.Equal(RefusalCode.InvalidInput, s.RefuseCheckIn(ci.CheckIn, "late").Refusal!.Code);   // Playing → Refused is illegal
        Assert.Equal(CheckInPhase.Playing, s.PhaseOf(ci.CheckIn));

        // Playing → CheckedOut: the attempt he never recorded is closed, his session ends
        var o = s.CheckOut(ci.CheckIn, "left").Value!;
        Assert.Equal(CheckInPhase.CheckedOut, s.PhaseOf(ci.CheckIn));
        Assert.Equal(new ClosedAttempt("att-1", Outcome.Aborted, "left the lane"), o.Attempt);
        Assert.Equal(Outcome.Aborted, env.Store.Attempts("dev-trainee-1").Value!.Single().Outcome);
        Assert.Equal(RefusalCode.SessionExpired, s.GetProgress(tok).Refusal!.Code);
        Assert.Equal(RefusalCode.CheckedOut, s.CheckOut(ci.CheckIn, "again").Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, s.RefuseCheckIn(ci.CheckIn, "x").Refusal!.Code);      // nothing leaves CheckedOut

        // Open → Refused
        var ci2 = s.CheckIn(new CheckInRequest("r2", "lane-5", "DEV-002", null, new[] { "R-2" }, null, CheckInMode.InstructorLed)).Value!;
        Assert.True(s.RefuseCheckIn(ci2.CheckIn, "not today").Ok);
        Assert.Equal(CheckInPhase.Refused, s.PhaseOf(ci2.CheckIn));
        Assert.Equal(RefusalCode.CheckedOut, s.ValidateCheckIn(ci2.CheckIn, "lane-5").Refusal!.Code);
        Assert.Equal(RefusalCode.CheckedOut, s.CheckOut(ci2.CheckIn, "x").Refusal!.Code);
        Assert.True(s.CheckIn(new CheckInRequest("r3", "lane-5", "DEV-002", null, new[] { "R-2" }, null, CheckInMode.SelfTraining)).Ok);   // R-2 was freed by the refusal

        // Open → CheckedOut with nothing played; the departure report is idempotent
        var ci4 = s.CheckIn(new CheckInRequest("r4", "lane-3", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Value!;
        Assert.True(s.ReportDeparture(ci4.CheckIn, "NodeDeparted").Ok);
        Assert.True(s.ReportDeparture(ci4.CheckIn, "again").Ok);
        Assert.Equal(CheckInPhase.CheckedOut, s.PhaseOf(ci4.CheckIn));
        Assert.Equal(RefusalCode.NotCheckedIn, s.ReportDeparture("ci-nope", "x").Refusal!.Code);

        // idempotent by request id; refusals
        var a = s.CheckIn(new CheckInRequest("same", "lane-3", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining));
        Assert.Equal(a.Value, s.CheckIn(new CheckInRequest("same", "lane-3", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Value);
        Assert.Equal(RefusalCode.SessionElsewhere, s.CheckIn(new CheckInRequest("x1", "lane-5", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Refusal!.Code);
        Assert.Equal(RefusalCode.WrongPin, s.CheckIn(new CheckInRequest("x2", "lane-5", "DEV-002", null, Array.Empty<string>(), null, CheckInMode.SelfTraining, Pin: "111111")).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownStation, s.CheckIn(new CheckInRequest("x3", "nowhere", "DEV-002", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownTrainee, s.CheckIn(new CheckInRequest("x4", "lane-5", "NOBODY", null, Array.Empty<string>(), null, CheckInMode.SelfTraining)).Refusal!.Code);

        // a cabin: positions
        using var cab = new ServiceEnv(); s = cab.Core;
        var drv = s.CheckIn(new CheckInRequest("c1", "cabin-2", "DEV-002", "Driver", Array.Empty<string>(), null, CheckInMode.InstructorLed)).Value!;
        Assert.Equal(new PositionInfo("Driver", 65557, "Driver", "wheel-usb-hid", true), drv.Position);
        var taken = s.CheckIn(new CheckInRequest("c2", "cabin-2", "DEV-001", "Driver", Array.Empty<string>(), null, CheckInMode.InstructorLed));
        Assert.Equal(RefusalCode.PositionTaken, taken.Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownPosition, s.CheckIn(new CheckInRequest("c3", "cabin-2", "DEV-001", "Pilot", Array.Empty<string>(), null, CheckInMode.InstructorLed)).Refusal!.Code);
    }

    [Fact]
    public async Task Replica_Holding()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var a = s.CheckIn(new CheckInRequest("a", "lane-3", "DEV-001", null, new[] { "R-1" }, null, CheckInMode.SelfTraining)).Value!;
        var busy = s.CheckIn(new CheckInRequest("b", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.Equal(RefusalCode.ReplicaBusy, busy.Refusal!.Code);
        Assert.Contains("lane-3", busy.Refusal.Message);

        // waiting for check-ins, and a check-in being delivered, hold and free nothing
        Assert.Equal(a.CheckIn, (await s.WaitCheckIn("lane-3").WaitAsync(TimeSpan.FromSeconds(5))).Value!.CheckIn);
        var pending = s.WaitCheckIn("lane-3", a.CheckIn);
        Assert.False(pending.IsCompleted);
        Assert.Equal(RefusalCode.ReplicaBusy, s.CheckIn(new CheckInRequest("b2", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining)).Refusal!.Code);

        // a refusal holds nothing: R-2 was named beside the busy R-1
        Assert.Equal(RefusalCode.ReplicaBusy, s.CheckIn(new CheckInRequest("b3", "lane-5", "DEV-002", null, new[] { "R-2", "R-1" }, null, CheckInMode.SelfTraining)).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownReplica, s.CheckIn(new CheckInRequest("b4", "lane-5", "DEV-002", null, new[] { "R-9" }, null, CheckInMode.SelfTraining)).Refusal!.Code);
        Assert.Equal(RefusalCode.ReplicaInactive, s.CheckIn(new CheckInRequest("b5", "lane-5", "DEV-002", null, new[] { "R-OFF" }, null, CheckInMode.SelfTraining)).Refusal!.Code);

        // freed on check-out
        Assert.Equal(new[] { "R-1" }, s.CheckOut(a.CheckIn, "returned").Value!.Released);
        var b = s.CheckIn(new CheckInRequest("b6", "lane-5", "DEV-002", null, new[] { "R-1", "R-2" }, null, CheckInMode.SelfTraining));
        Assert.True(b.Ok, b.Refusal?.Message);

        // …or on the departure report only
        Assert.Equal(RefusalCode.ReplicaBusy, s.CheckIn(new CheckInRequest("a2", "lane-3", "DEV-001", null, new[] { "R-2" }, null, CheckInMode.SelfTraining)).Refusal!.Code);
        Assert.True(s.ReportDeparture(b.Value!.CheckIn, "NodeDeparted").Ok);
        Assert.True(s.CheckIn(new CheckInRequest("a3", "lane-3", "DEV-001", null, new[] { "R-2" }, null, CheckInMode.SelfTraining)).Ok);

        // the embedded form delivers the same answers (through the pool)
        using var e = new ServiceEnv();
        var x = await e.Embedded.CheckInAsync(new CheckInRequest("x", "lane-3", "DEV-001", null, new[] { "R-1" }, null, CheckInMode.SelfTraining));
        Assert.Equal(RefusalCode.ReplicaBusy, (await e.Embedded.CheckInAsync(new CheckInRequest("y", "lane-5", "DEV-002", null, new[] { "R-1" }, null, CheckInMode.SelfTraining))).Refusal!.Code);
        Assert.True((await e.Embedded.CheckOutAsync(x.Value!.CheckIn, "done")).Ok);
    }

    [Fact]
    public void Levels_And_History()
    {
        using var env = new ServiceEnv();
        var s = env.Core;
        var tok = env.LogIn();
        var t0 = env.Clock.UtcNow;
        // a rehearsal Go holds level 1 and opens level 2's training step
        Assert.True(env.Store.AppendAttempt(Att(t0.AddDays(-9), Outcome.Go, "training", step: "N-1", ind: new[] { ("navigation.route", 0.5), ("navigation.pace", 0.5) }) with { Trainee = "dev-trainee-1" }).Ok);
        Assert.True(env.Store.AppendAttempt(Att(t0.AddDays(-2), Outcome.Go, "rehearsal", step: "N-2", ind: new[] { ("navigation.route", 0.9), ("navigation.pace", 0.9) }) with { Trainee = "dev-trainee-1" }).Ok);
        var area = s.GetAreas(tok).Value!.Single();
        Assert.Equal(1, area.LevelHeld); Assert.Equal("Basic", area.LevelName);
        Assert.Equal(StepOpen.Open, s.GetOffer(tok, "navigation").Value!.Steps.Single(x => x.Step.Step == "N-3").Open);

        var all = s.GetHistory(tok, "navigation", t0.AddDays(-30), t0, HistoryGrain.Attempt).Value!;
        Assert.Equal(2, all.Skills["navigation.route"].Length);
        var lv = Assert.Single(all.Levels); Assert.Equal(1, lv.Level);
        Assert.Equal(2, all.Skills["navigation.route"].Length);
        // the Week grain keeps the last value of each ISO week
        var week = s.GetHistory(tok, "navigation", t0.AddDays(-30), t0, HistoryGrain.Week).Value!;
        Assert.InRange(week.Skills["navigation.route"].Length, 1, 2);
        // a window that holds neither attempt is empty
        Assert.Empty(s.GetHistory(tok, "navigation", t0.AddDays(-1), t0, HistoryGrain.Attempt).Value!.Skills);
        Assert.Equal(RefusalCode.NotFound, s.GetHistory(tok, "nope", t0.AddDays(-1), t0, HistoryGrain.Attempt).Refusal!.Code);
    }
}
