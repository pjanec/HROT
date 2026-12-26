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
        // ⭐ CE-3567 — the content the plan check resolves nav-basic's scenarios against (the in-memory catalogue's table), plus the night scenario a rail adds as N-5
        foreach (var (path, level, kind) in new[] { ("training/navigation/nav-n1-three-checkpoints", 1, "training"), ("rehearsal/navigation/nav-n2-three-checkpoints", 1, "rehearsal"),
                                                    ("training/navigation/nav-n3-five-checkpoints", 2, "training"), ("rehearsal/navigation/nav-n4-five-checkpoints", 2, "rehearsal"),
                                                    ("training/navigation/nav-n5-night", 2, "training") })
            Steps.Add(new ContentEntry("scenario", path, path, "navigation", level, kind, skills, "what " + path, "judge", null));
        Steps.Add(new StepInfo("nav-basic", "N-5", "navigation", 2, "training", skills));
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
        Assert.Equal(new[] { "nav-basic", "mk-test", "mk-basic" }, login.Value.Plans);   // the seeded plans of dev-trainee-1 (navigation, then the marksmanship pair — CE-4816)

        var areas = (await svc.GetAreasAsync(tok)).Value!;
        Assert.Equal(new[] { "drone", "firecontrol", "marksmanship", "navigation" }, areas.Select(a => a.Area).OrderBy(x => x, StringComparer.Ordinal).ToArray());   // four seeded areas (CE-4816; drone, CE-2520; firecontrol, CE-4826): this rail tests navigation
        var nav = areas.Single(a => a.Area == "navigation");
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
        Assert.Empty((await svc.GetProgressAsync(tok)).Value!.Areas.Single(a => a.Area == "navigation").Skills);   // …and nothing was stored

        var after = (await svc.RecordAttemptAsync(tok, draft)).Value!.Areas.Single(a => a.Area == "navigation");
        Assert.Equal(0.9, after.Skills["navigation.route"], 3);
        Assert.Equal(Readiness.Ready, after.Readiness);
        Assert.Equal(TrainingJson.Serialize(after), TrainingJson.Serialize((await svc.GetProgressAsync(tok)).Value!.Areas.Single(a => a.Area == "navigation")));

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

    /// <summary>
    /// ⭐ CE-4735 (backend's keyed device params, stations §16 E-43) ACROSS THE WIRE — the check-in's <c>Params</c> keyed by replica id reach that replica's
    /// <see cref="ReplicaInfo.Params"/>; the old FLAT form is refused <c>InvalidInput</c>. Run by the embedded service AND through HTTP (the route deserialises
    /// the request whole, so the keyed object must survive the round trip). 🔴 Red-proof: the shape check skipped ⇒ the flat form is accepted ⇒ red.
    /// </summary>
    [Fact]
    public async Task CheckIn_KeyedParams_CrossTheWire()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var keyed = System.Text.Json.JsonDocument.Parse("{\"R-1\": {\"zoom\": 5}}").RootElement.Clone();
        var ci = await svc.CheckInAsync(new CheckInRequest("req-kp", "lane-5", "DEV-002", null, new[] { "R-1" }, keyed, CheckInMode.SelfTraining));
        Assert.True(ci.Ok, ci.Refusal?.Message);
        var p = ci.Value!.Replicas.Single().Params;
        Assert.True(p.HasValue, "the replica carries the check-in's params for it");
        Assert.Equal(5, p!.Value.GetProperty("zoom").GetInt32());
        Assert.True((await svc.CheckOutAsync(ci.Value.CheckIn, "done")).Ok);

        var flat = System.Text.Json.JsonDocument.Parse("{\"zoom\": 5}").RootElement.Clone();
        var refused = await svc.CheckInAsync(new CheckInRequest("req-kp2", "lane-5", "DEV-002", null, new[] { "R-1" }, flat, CheckInMode.SelfTraining));
        Assert.Equal(RefusalCode.InvalidInput, refused.Refusal!.Code);
    }

    // ═══════════ ⭐ CE-4753 part A (§36) — the INSTRUCTOR half, run by the embedded service AND through HTTP ═══════════

    private static async Task<(IInstructorService Svc, InstructorSession S)> Instructor(ITrainingService svc, string login = "dev-instructor")
    {
        var inst = (IInstructorService)svc;
        var r = await inst.LogInInstructorAsync(login, "000000");
        Assert.True(r.Ok, r.Refusal?.Message);
        return (inst, r.Value!);
    }

    [Fact]
    public async Task Instructor_LogIn_WrongPassword_Refused()
    {
        using var env = new ServiceEnv();
        var inst = (IInstructorService)Create(env);
        Assert.Equal(RefusalCode.WrongPin, (await inst.LogInInstructorAsync("dev-instructor", "nope")).Refusal!.Code);
        Assert.Equal(RefusalCode.WrongPin, (await inst.LogInInstructorAsync("nobody", "000000")).Refusal!.Code);   // an unknown login says the same
        var ok = await inst.LogInInstructorAsync("dev-instructor", "000000");                                       // IA-7: the dev seed
        Assert.True(ok.Ok);
        Assert.Equal(("dev-instructor", "instructor"), (ok.Value!.Login, ok.Value.Role));
        Assert.Equal(new[] { "demo", "dev" }, ok.Value.Units);   // ⭐ CE-3566 — the dev seed scopes the demo unit first (the web app opens on it)
        Assert.True((await inst.LogOutInstructorAsync(ok.Value)).Ok);
        Assert.Equal(RefusalCode.SessionExpired, (await inst.GetUnitAsync(ok.Value, "dev", "navigation")).Refusal!.Code);
    }

    [Fact]
    public async Task Instructor_TraineeToken_IsNotAnInstructor()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var inst = (IInstructorService)svc;
        var trainee = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!;
        var asInstructor = new InstructorSession(trainee.Token, "x", "x", "admin", new[] { "dev" });
        Assert.Equal(RefusalCode.SessionExpired, (await inst.GetUnitAsync(asInstructor, "dev", "navigation")).Refusal!.Code);   // a trainee token never acts as an instructor's
        var i = (await inst.LogInInstructorAsync("dev-instructor", "000000")).Value!;
        Assert.Equal(RefusalCode.SessionExpired, (await svc.GetProgressAsync(i.Token)).Refusal!.Code);                        // …and an instructor's never as a trainee's
    }

    /// <summary>🔴 Red-proof (compiles): <c>InScope</c> always true ⇒ the instructor reads another unit ⇒ red.</summary>
    [Fact]
    public async Task Scope_OtherUnit_OutOfScope()
    {
        using var env = new ServiceEnv();
        var (admin, a) = await Instructor(Create(env), "dev-admin");
        var made = await admin.CreateTraineeAsync(a, new NewTrainee("OTH-001", "Eva", null, "Other", "other-unit"));
        Assert.True(made.Ok, made.Refusal?.Message);

        var (inst, i) = await Instructor((ITrainingService)admin);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.GetUnitAsync(i, "other-unit", "navigation")).Refusal!.Code);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.GetTraineeAsync(i, made.Value!.Key)).Refusal!.Code);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.ResetPinAsync(i, made.Value.Key)).Refusal!.Code);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.ReleaseLevelAsync(i, made.Value.Key, "navigation", 1, "why")).Refusal!.Code);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.GetEventsAsync(i, made.Value.Key)).Refusal!.Code);
        Assert.Equal(RefusalCode.OutOfScope, (await inst.CreateTraineeAsync(i, new NewTrainee("OTH-002", "Ivo", null, "Other", "other-unit"))).Refusal!.Code);
        Assert.True((await inst.GetUnitAsync(i, "dev", "navigation")).Ok);                                            // his own unit is fine
    }

    [Fact]
    public async Task Admin_SeesAllUnits()
    {
        using var env = new ServiceEnv();
        var (admin, a) = await Instructor(Create(env), "dev-admin");
        var made = (await admin.CreateTraineeAsync(a, new NewTrainee("OTH-001", "Eva", null, "Other", "other-unit"))).Value!;
        var other = (await admin.GetUnitAsync(a, "other-unit", "navigation")).Value!;
        Assert.Equal(new[] { made.Key }, other.Trainees.Select(t => t.Key).ToArray());
        var dev = (await admin.GetUnitAsync(a, "dev", "navigation")).Value!;
        Assert.Contains(dev.Trainees, t => t.Key == "dev-trainee-1");
        Assert.True((await admin.GetTraineeAsync(a, made.Key)).Ok);
    }

    /// <summary>The release is an EVENT (By = the instructor, the reason kept) and the STATION's next offer sees the level — judged through <see cref="ITrainingService"/>.
    /// 🔴 Red-proof (compiles): <c>ReleaseLevel</c> returning ok without appending the event ⇒ N-3 stays locked ⇒ red.</summary>
    [Fact]
    public async Task Release_WritesTheEvent_AndTheOfferOpens()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        Assert.Equal(StepOpen.Locked, (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.Single(x => x.Step.Step == "N-3").Open);

        Assert.Equal(RefusalCode.InvalidInput, (await inst.ReleaseLevelAsync(i, "dev-trainee-1", "navigation", 1, "  ")).Refusal!.Code);   // the reason is required
        Assert.Equal(RefusalCode.NotFound, (await inst.ReleaseLevelAsync(i, "dev-trainee-1", "swimming", 1, "x")).Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, (await inst.ReleaseLevelAsync(i, "dev-trainee-1", "navigation", 9, "x")).Refusal!.Code);
        Assert.Equal(StepOpen.Locked, (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.Single(x => x.Step.Step == "N-3").Open);   // refused ⇒ nothing written

        Assert.True((await inst.ReleaseLevelAsync(i, "dev-trainee-1", "navigation", 1, "passed the live range")).Ok);
        var ev = (await inst.GetEventsAsync(i, "dev-trainee-1")).Value!.Single(e => e.Kind == "release");
        Assert.Equal("instructor:dev-instructor", ev.By);
        Assert.Equal("passed the live range", ev.Payload!.Value.GetProperty("reason").GetString());
        Assert.Equal(1, ev.Payload.Value.GetProperty("level").GetInt32());
        Assert.Equal(StepOpen.Open, (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.Single(x => x.Step.Step == "N-3").Open);   // the station sees it (R-2)
        Assert.Equal(1, (await svc.GetAreasAsync(tok)).Value!.Single(a => a.Area == "navigation").LevelHeld);
    }

    [Fact]
    public async Task ResetPin_ReturnsOnce_AndTheNewPinLogsIn()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var pin = (await inst.ResetPinAsync(i, "dev-trainee-1")).Value!;
        Assert.Matches("^[0-9]{6}$", pin);
        if (pin != "000000") Assert.Equal(RefusalCode.WrongPin, (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Refusal!.Code);   // the old PIN is gone
        Assert.True((await svc.LogInAsync("DEV-001", pin, "lane-3")).Ok);                                                             // the new one works

        // returned ONCE: no read of the service shows it
        var page = TrainingJson.Serialize((await inst.GetTraineeAsync(i, "dev-trainee-1")).Value!);
        var events = (await inst.GetEventsAsync(i, "dev-trainee-1")).Value!;
        Assert.DoesNotContain(pin, page); Assert.DoesNotContain(pin, TrainingJson.Serialize(events));
        Assert.Equal("instructor:dev-instructor", events.Single(e => e.Kind == "pinReset").By);
        Assert.Equal(RefusalCode.NotFound, (await inst.ResetPinAsync(i, "no-such-trainee")).Refusal!.Code);
    }

    [Fact]
    public async Task CreateTrainee_ValidatedBySharedRules()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var bad = new NewTrainee("x", "", null, "", "");
        var refused = await inst.CreateTraineeAsync(i, bad);
        Assert.Equal(RefusalCode.InvalidInput, refused.Refusal!.Code);
        Assert.Equal(string.Join(" ", TraineeRules.Validate(bad)), refused.Refusal.Message);       // the SAME sentences the browser form shows

        var good = new NewTrainee("NEW-042", "Jan", "K.", "Novak", "dev");
        Assert.Empty(TraineeRules.Validate(good));
        var made = await inst.CreateTraineeAsync(i, good);
        Assert.True(made.Ok, made.Refusal?.Message);
        Assert.Equal(("new-042", "NEW-042", "Jan K. Novak", "dev"), (made.Value!.Key, made.Value.MilitaryId, made.Value.DisplayName, made.Value.Unit));
        Assert.Equal(RefusalCode.AlreadyExists, (await inst.CreateTraineeAsync(i, good)).Refusal!.Code);
        Assert.Contains((await inst.GetEventsAsync(i, "new-042")).Value!, e => e.Kind == "created" && e.By == "instructor:dev-instructor");
        var pin = (await inst.ResetPinAsync(i, "new-042")).Value!;
        Assert.True((await svc.LogInAsync("NEW-042", pin, "lane-3")).Ok);                            // created, given a PIN, he logs in
        Assert.Equal(RefusalCode.NotFound, (await inst.CreateTraineeAsync(i, good with { MilitaryId = "NEW-043", Plans = new[] { "no-such-plan" } })).Refusal!.Code);
    }

    /// <summary>CE-4753's own "done when": an assigned plan is on the STATION's choose list, judged through <see cref="ITrainingService"/>.</summary>
    [Fact]
    public async Task AssignPlan_TheStationsChooseSeesIt()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        Assert.True((await inst.CreateTraineeAsync(i, new NewTrainee("NEW-050", "Eva", null, "Nova", "dev"))).Ok);
        var pin = (await inst.ResetPinAsync(i, "new-050")).Value!;
        var session = (await svc.LogInAsync("NEW-050", pin, "lane-3")).Value!;
        Assert.Empty((await svc.GetOfferAsync(session.Token, "navigation")).Value!.Steps);                       // no plan, nothing to choose

        Assert.True((await inst.AssignPlanAsync(i, "new-050", "nav-basic", true)).Ok);
        var offer = (await svc.GetOfferAsync(session.Token, "navigation")).Value!;
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4" }, offer.Steps.Select(x => x.Step.Step).ToArray());     // the same session now chooses from it
        Assert.Equal(StepOpen.Open, offer.Steps[0].Open);
        var events = (await inst.GetEventsAsync(i, "new-050")).Value!;
        Assert.Contains(events, e => e.Kind == "planAssign" && e.Payload!.Value.GetProperty("plan").GetString() == "nav-basic");
        Assert.True((await inst.AssignPlanAsync(i, "new-050", "nav-basic", true)).Ok);                           // already so: nothing more written
        Assert.Single(events.Where(e => e.Kind == "planAssign"));

        Assert.True((await inst.AssignPlanAsync(i, "new-050", "nav-basic", false)).Ok);
        Assert.Empty((await svc.GetOfferAsync(session.Token, "navigation")).Value!.Steps);
        Assert.Contains((await inst.GetEventsAsync(i, "new-050")).Value!, e => e.Kind == "planUnassign");
        Assert.Equal(RefusalCode.NotFound, (await inst.AssignPlanAsync(i, "new-050", "no-such-plan", true)).Refusal!.Code);
    }

    /// <summary>⭐ CE-4744 B-6 — the draft's optional <c>JoinedAtSimTime</c> lands in the stored record; a draft without it stores null. 🔴 Red-proof: <c>TrainingService.Build</c> not copying it ⇒ null ⇒ red.</summary>
    [Fact]
    public async Task RecordAttempt_StoresTheLateJoinTime()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var late = new AttemptId("att-lane-3-0001"); var onTime = new AttemptId("att-lane-3-0002");
        Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run("r-late"), late)).Ok);
        Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(late.Value, runId: "r-late") with { JoinedAtSimTime = 14.25, Input = "gamepad" })).Ok);
        Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run("r-on"), onTime)).Ok);
        Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(onTime.Value, runId: "r-on"))).Ok);
        var stored = env.Store.Attempts("dev-trainee-1").Value!;
        Assert.Equal(14.25, stored.Single(a => a.Id == late.Value).JoinedAtSimTime);
        Assert.Null(stored.Single(a => a.Id == onTime.Value).JoinedAtSimTime);
        Assert.Equal("gamepad", stored.Single(a => a.Id == late.Value).Input);   // ⭐ CE-2514 (DT4-5) — Build copies the draft's Input; 🔴 red-proof: not copied ⇒ "" ⇒ red
        Assert.Equal("", stored.Single(a => a.Id == onTime.Value).Input);
    }

    /// <summary>
    /// ⭐ CE-2514 DT4-6 / CE-2515 C (drone §9.10 DC-5 / DC-6 / DC-7) — a step marked <c>needsSticks</c>: its OFFER row says so; a draft flown with the KEYBOARD is stored <c>Uncounted</c> "keyboard on a stick step" (a gamepad run, or the same keyboard run
    /// of a step that needs no sticks, is not); the draft's malfunction kinds are copied onto the record; an uncounted Go neither raises the progress nor passes the step. 🔴 Red-proof: <c>Build</c> not setting <c>Uncounted</c> ⇒ a keyboard Go counts ⇒ red.
    /// </summary>
    [Fact]
    public async Task RecordAttempt_AKeyboardRunOfAStickStep_IsUncounted_AndTheFaultsAreCopied()
    {
        using var env = new ServiceEnv();
        var plan = env.Store.Plan("nav-basic").Value!;
        var sticky = plan with { Parts = plan.Parts.Select(p => p with { Steps = p.Steps.Select(st => st.Id is "N-1" ? st with { NeedsSticks = true } : st).ToArray() }).ToArray() };
        var put = env.Store.PutPlan(sticky, plan.Version); Assert.True(put.Ok);
        int ver = put.Value;
        var svc = Create(env);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var offer = (await svc.GetOfferAsync(tok, "navigation")).Value!;
        Assert.True(offer.Steps.Single(x => x.Step.Step == "N-1").NeedsSticks);                    // the offer says which steps need a pad
        Assert.False(offer.Steps.Single(x => x.Step.Step == "N-2").NeedsSticks);

        async Task<AttemptRecord> Run(string step, string input, params string[] kinds)
        {
            string id = "att-lane-3-" + (env.Store.Attempts("dev-trainee-1").Value!.Length + 1).ToString("0000");
            Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N(step, ver), ServiceEnv.Run("r-" + id), new AttemptId(id))).Ok);
            Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(id, runId: "r-" + id) with { Input = input, Malfunctions = kinds })).Ok);
            return env.Store.Attempts("dev-trainee-1").Value!.Single(a => a.Id == id);
        }
        var keys = await Run("N-1", "keyboard", "drone.link-loss", "drone.gps-loss");
        Assert.Equal(TrainingService.UncountedKeyboard, keys.Uncounted);
        Assert.Equal(new[] { "drone.link-loss", "drone.gps-loss" }, keys.Malfunctions);
        Assert.Empty((await svc.GetProgressAsync(tok)).Value!.Areas.Single(a => a.Area == "navigation").Skills);   // it raised nothing
        var offerAfter = (await svc.GetOfferAsync(tok, "navigation")).Value!;
        Assert.NotEqual(StepOpen.Open, offerAfter.Steps.Single(x => x.Step.Step == "N-2").Open);                  // …and did not open the rehearsal that N-1's pass would
        Assert.Equal("", (await Run("N-1", "gamepad")).Uncounted);                                                  // a pad run counts
        Assert.Equal("", (await Run("N-1", "")).Uncounted);                                                         // an unknown input is not "keyboard"
    }

    [Fact]
    public async Task UnitOverview_FromAttempts()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var id = new AttemptId("att-lane-3-0001");
        Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id)).Ok);
        Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(id.Value))).Ok);
        env.Clock.Advance(TimeSpan.FromMinutes(10));                                                        // the attempt has ended by "now"

        var unit = (await inst.GetUnitAsync(i, "dev", "navigation")).Value!;
        var row = unit.Trainees.Single(t => t.Key == "dev-trainee-1");
        Assert.Equal(0.9, row.Proficiency, 3);
        Assert.NotNull(row.LastUtc);
        Assert.Equal(8, row.Weekly.Length);
        Assert.Equal(0d, unit.Trainees.Single(t => t.Key == "dev-trainee-2").Proficiency);                 // untrained
        Assert.Equal(unit.Trainees.Length, unit.LevelDistribution.Values.Sum());
        Assert.Equal(unit.Trainees.Average(t => t.Proficiency), unit.MeanProficiency, 3);
        Assert.Equal(4, unit.Trend.Length);
        Assert.Equal(unit.MeanProficiency, unit.Trend[^1], 3);                                              // the trend ends at now
        Assert.Equal(0d, unit.Trend[0]);                                                                    // three weeks ago nothing had been done
        Assert.Equal(unit.Trainees.Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal), unit.Trainees.Select(t => t.Name));
        Assert.Equal("Checkpoint navigation", unit.Label!.Name);                                            // CE-4753 B: the names the web app shows
        Assert.Equal("Basic", unit.Label.Levels[1]); Assert.Equal(0.8, unit.Label.Ready);
        Assert.Equal(RefusalCode.NotFound, (await inst.GetUnitAsync(i, "dev", "swimming")).Refusal!.Code);

        var page = (await inst.GetTraineeAsync(i, "dev-trainee-1")).Value!;                                 // W2: progress + gates + attempts
        Assert.Equal(0.9, page.Progress.Areas.Single(a => a.Area == "navigation").Skills["navigation.route"], 3);
        Assert.Single(page.Attempts);
        Assert.Equal("Checkpoint navigation", page.Labels!["navigation"].Name);
        Assert.True(page.RehearsalGate.ContainsKey("navigation"));
        var hist = (await inst.GetTraineeHistoryAsync(i, "dev-trainee-1", "navigation", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), HistoryGrain.Attempt)).Value!;
        Assert.Equal(TrainingJson.Serialize((await svc.GetHistoryAsync(tok, "navigation", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), HistoryGrain.Attempt)).Value!),
                     TrainingJson.Serialize(hist));                                                         // the SAME series the station draws
    }

    [Fact]
    public async Task ScenarioStats_PassRateAndHistogram()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        foreach (var (id, outcome, score, run) in new[] { ("att-lane-3-0001", Outcome.Go, 0.9, "r-1"), ("att-lane-3-0002", Outcome.NoGo, 0.3, "r-2"), ("att-lane-3-0003", Outcome.Go, 0.95, "r-3") })
        {
            Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(run), new AttemptId(id))).Ok);
            Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(id, outcome, score, run))).Ok);
        }
        var stats = (await inst.GetScenarioStatsAsync(i, "nav-basic", "N-1", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1))).Value!;
        Assert.Equal(3, stats.Attempts); Assert.Equal(2d / 3, stats.PassRate, 3);
        Assert.Equal(10, stats.ScoreHistogram.Length);
        Assert.Equal(new[] { 0, 0, 0, 1, 0, 0, 0, 0, 0, 2 }, stats.ScoreHistogram);                          // 0.3 ⇒ bucket 3; 0.9 and 0.95 ⇒ bucket 9
        Assert.Single(stats.WeeklyPassRate);
        Assert.Equal(stats.PassRate, stats.WeeklyPassRate[0].Value, 4);
        Assert.Equal(0, (await inst.GetScenarioStatsAsync(i, "nav-basic", "N-2", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1))).Value!.Attempts);
        Assert.Equal(RefusalCode.NotFound, (await inst.GetScenarioStatsAsync(i, "no-such-plan", "N-1", env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1))).Refusal!.Code);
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

    // ═══════════ ⭐ CE-3567 (§50) — PLANS maintained in the web app, run by the embedded service AND through HTTP ═══════════

    private static PlanStep N5() => new() { Id = "N-5", Run = new PlanRun { Scenario = "training/navigation/nav-n5-night" }, Unlock = Samples.Json("""{ "always": true }""") };

    /// <summary>The published plan with one step added to its last part (what an editor saves).</summary>
    private static PlanRecord WithStep(PlanRecord p, PlanStep step) => p with { Parts = p.Parts.Take(p.Parts.Length - 1).Append(p.Parts[^1] with { Steps = p.Parts[^1].Steps.Append(step).ToArray() }).ToArray() };

    private static async Task<string[]> NavSteps(ITrainingService svc, SessionToken tok) =>
        (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.Select(x => x.Step.Step).ToArray();

    [Fact]
    public async Task Plans_List_ShowsVersionTraineesDraftProblems()
    {
        using var env = new ServiceEnv();
        var (admin, a) = await Instructor(Create(env), "dev-admin");
        var made = await admin.CreatePlanAsync(a, "nav-adv", "Advanced navigation");
        Assert.True(made.Ok, made.Refusal?.Message);
        Assert.Null(made.Value!.Published);                                                       // an empty draft only: nothing a trainee sees
        Assert.Equal(("nav-adv", "Advanced navigation", 1), (made.Value.Draft!.Id, made.Value.Draft.Name, made.Value.Draft.Version));
        Assert.True(made.Value.CanEdit);
        Assert.Equal(RefusalCode.AlreadyExists, (await admin.CreatePlanAsync(a, "nav-adv", "again")).Refusal!.Code);
        Assert.Equal(RefusalCode.AlreadyExists, (await admin.CreatePlanAsync(a, "nav-basic", "published one")).Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, (await admin.CreatePlanAsync(a, "a b", "spaces")).Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, (await admin.CreatePlanAsync(a, "../x", "escape")).Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, (await admin.CreatePlanAsync(a, "nav-none", " ")).Refusal!.Code);

        // a hand-placed bad file is visible before a trainee hits it
        Assert.True(env.Store.PutPlan(new PlanRecord { Id = "hand-made", Name = "Hand made", Parts = new[] { new PlanPart { Id = "a", Steps = new[] { new PlanStep { Id = "S", Scenario = "nowhere/at-all" } } } } }, 0).Ok);

        var list = (await admin.ListPlansAsync(a, false)).Value!;
        var nav = list.Single(r => r.Id == "nav-basic");
        Assert.Equal((1, 4, false, 0, false), (nav.Version, nav.Steps, nav.HasDraft, nav.Errors, nav.Retired));
        Assert.Equal(env.Store.Trainees(false).Count(t => t.Plans.Contains("nav-basic")), nav.Trainees);
        Assert.True(nav.Trainees >= 3);
        var adv = list.Single(r => r.Id == "nav-adv");
        Assert.Equal((0, 0, true), (adv.Version, adv.Steps, adv.HasDraft));                       // listed as a draft, published nowhere
        Assert.NotNull(adv.DraftUtc);
        var bad = list.Single(r => r.Id == "hand-made");
        Assert.True(bad.Errors >= 1);
        Assert.Contains((await admin.GetPlanAsync(a, "hand-made")).Value!.Problems, p => p.IsError && p.Where == "S" && p.Text.Contains("nowhere/at-all"));
        Assert.Equal(RefusalCode.NotFound, (await admin.GetPlanAsync(a, "no-such-plan")).Refusal!.Code);
    }

    [Fact]
    public async Task Plans_Draft_IsNotOffered_UntilPublished()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4" }, await NavSteps(svc, tok));

        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!;
        var saved = await admin.SaveDraftAsync(a, WithStep(published, N5()), 0);
        Assert.True(saved.Ok, saved.Refusal?.Message);
        Assert.Equal(5, saved.Value!.Draft!.Parts.Sum(p => p.Steps.Length));
        Assert.Equal(1, saved.Value.Draft.Version);                                                // the DRAFT's own version
        Assert.Equal(1, saved.Value.Published!.Version);                                           // the published plan is untouched
        Assert.DoesNotContain(saved.Value.Problems, p => p.IsError);
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4" }, await NavSteps(svc, tok));              // the station never reads a draft
    }

    /// <summary>The next offer after a publish lists the new step — judged through <see cref="ITrainingService.GetOfferAsync"/>, and the publish is ONE audit event.
    /// 🔴 Red-proof (compiles): <c>PublishPlan</c> not writing the plan (only deleting the draft) ⇒ N-5 never offered ⇒ red.</summary>
    [Fact]
    public async Task Plans_Publish_NextOfferSeesTheNewStep()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!;
        Assert.True((await admin.SaveDraftAsync(a, WithStep(published, N5()), 0)).Ok);

        var done = await admin.PublishPlanAsync(a, "nav-basic", published.Version);
        Assert.True(done.Ok, done.Refusal?.Message);
        Assert.Equal(2, done.Value!.Published!.Version);
        Assert.Null(done.Value.Draft);                                                              // the draft is gone
        Assert.Equal(new[] { "N-1", "N-2", "N-3", "N-4", "N-5" }, await NavSteps(svc, tok));       // the station's next read IS the migration (R-2)
        Assert.Equal(2, (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.Single(x => x.Step.Step == "N-5").Step.PlanVersion);

        var ev = (await admin.ListEventsAsync(a, env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), "planPublish", null)).Value!.Single();
        Assert.Equal(("-", "instructor:dev-admin"), (ev.Trainee, ev.By));
        Assert.Equal(("nav-basic", 2), (ev.Payload!.Value.GetProperty("plan").GetString(), ev.Payload.Value.GetProperty("version").GetInt32()));
        Assert.Equal(RefusalCode.NotFound, (await admin.PublishPlanAsync(a, "nav-basic", 2)).Refusal!.Code);   // nothing left to publish
    }

    /// <summary>Any error refuses Publish and NOTHING is written: the version, the draft and the audit trail stay as they were.
    /// 🔴 Red-proof (compiles): <c>PublishPlan</c> without the error check ⇒ the plan with a missing scenario is published ⇒ red.</summary>
    [Fact]
    public async Task Plans_Publish_RefusedWithErrors_NothingWritten()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!;
        var saved = await admin.SaveDraftAsync(a, WithStep(published, new PlanStep { Id = "N-5", Run = new PlanRun { Scenario = "training/navigation/nope" }, Unlock = Samples.Json("""{ "stepPassed": "N-9" }""") }), 0);
        Assert.True(saved.Ok);                                                                      // a draft may be saved with errors (it is work in progress)
        Assert.Equal(2, saved.Value!.Problems.Count(p => p.IsError));
        Assert.Contains(saved.Value.Problems, p => p.Where == "N-5" && p.Text.Contains("training/navigation/nope was not found"));
        Assert.Contains(saved.Value.Problems, p => p.Where == "N-5" && p.Text.Contains("stepPassed names N-9"));

        var refused = await admin.PublishPlanAsync(a, "nav-basic", 1);
        Assert.Equal(RefusalCode.InvalidInput, refused.Refusal!.Code);
        Assert.Contains("2 errors", refused.Refusal.Message);
        var after = (await admin.GetPlanAsync(a, "nav-basic")).Value!;
        Assert.Equal(1, after.Published!.Version);
        Assert.Equal(4, after.Published.Parts.Sum(p => p.Steps.Length));
        Assert.NotNull(after.Draft);                                                                // the draft is kept
        Assert.Empty((await admin.ListEventsAsync(a, env.Clock.UtcNow.AddDays(-1), env.Clock.UtcNow.AddDays(1), "planPublish", null)).Value!);
    }

    /// <summary>An offer shown before the publish is refused at START with the existing <c>ScenarioChanged</c> (PE-7).</summary>
    [Fact]
    public async Task Plans_Publish_OldOfferStart_ScenarioChanged()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var shown = (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps[0].Step;               // the list the trainee is looking at: nav-basic v1
        Assert.Equal(1, shown.PlanVersion);
        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!;
        Assert.True((await admin.SaveDraftAsync(a, WithStep(published, N5()), 0)).Ok);
        Assert.True((await admin.PublishPlanAsync(a, "nav-basic", 1)).Ok);

        var old = await svc.StartAttemptAsync(tok, shown, ServiceEnv.Run(), new AttemptId("att-old-1"));
        Assert.Equal(RefusalCode.ScenarioChanged, old.Refusal!.Code);
        Assert.Contains("plan changed", old.Refusal.Message);
        var fresh = (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps[0].Step;               // choosing again works
        Assert.Equal(2, fresh.PlanVersion);
        Assert.True((await svc.StartAttemptAsync(tok, fresh, ServiceEnv.Run(), new AttemptId("att-new-1"))).Ok);
    }

    [Fact]
    public async Task Plans_Draft_StaleWrite()
    {
        using var env = new ServiceEnv();
        var (admin, a) = await Instructor(Create(env), "dev-admin");
        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!;
        var mine = WithStep(published, N5());
        var first = await admin.SaveDraftAsync(a, mine, 0);
        Assert.Equal(1, first.Value!.Draft!.Version);
        var other = await admin.SaveDraftAsync(a, published with { Name = "someone else's edit" }, 0);   // a second Admin who read "no draft" saves
        Assert.Equal(RefusalCode.StaleWrite, other.Refusal!.Code);
        Assert.Equal(5, (await admin.GetPlanAsync(a, "nav-basic")).Value!.Draft!.Parts.Sum(p => p.Steps.Length));   // nothing of theirs was written
        var second = await admin.SaveDraftAsync(a, mine with { Name = "renamed" }, 1);
        Assert.Equal(2, second.Value!.Draft!.Version);
        Assert.Equal(RefusalCode.NotFound, (await admin.SaveDraftAsync(a, published with { Id = "no-such-plan" }, 0)).Refusal!.Code);
        Assert.True((await admin.DiscardDraftAsync(a, "nav-basic")).Ok);
        Assert.Null((await admin.GetPlanAsync(a, "nav-basic")).Value!.Draft);
        Assert.Equal(RefusalCode.NotFound, (await admin.DiscardDraftAsync(a, "nav-basic")).Refusal!.Code);
    }

    /// <summary>PE-8 — every signed-in instructor LISTS and READS; only an Admin writes.
    /// 🔴 Red-proof (compiles): <c>AdminOf</c> answering ok for any role ⇒ the instructor's writes succeed ⇒ red.</summary>
    [Fact]
    public async Task Plans_InstructorReads_AdminWrites_NotAllowed()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        Assert.Contains((await inst.ListPlansAsync(i, false)).Value!, r => r.Id == "nav-basic");
        var page = (await inst.GetPlanAsync(i, "nav-basic")).Value!;
        Assert.False(page.CanEdit);
        Assert.NotEmpty((await inst.ListContentAsync(i)).Value!);
        var plan = page.Published!;
        Assert.Equal(RefusalCode.NotAllowed, (await inst.CreatePlanAsync(i, "nav-x", "x")).Refusal!.Code);
        Assert.Equal(RefusalCode.NotAllowed, (await inst.SaveDraftAsync(i, plan, 0)).Refusal!.Code);
        Assert.Equal(RefusalCode.NotAllowed, (await inst.PublishPlanAsync(i, "nav-basic", 1)).Refusal!.Code);
        Assert.Equal(RefusalCode.NotAllowed, (await inst.DiscardDraftAsync(i, "nav-basic")).Refusal!.Code);
        Assert.Equal(RefusalCode.NotAllowed, (await inst.RetirePlanAsync(i, "nav-basic", true)).Refusal!.Code);
        Assert.Equal(RefusalCode.NotAllowed, (await inst.TakeInstalledAsync(i, "nav-basic")).Refusal!.Code);
        Assert.Null((await inst.GetPlanAsync(i, "nav-basic")).Value!.Draft);                            // nothing was written
        var (admin, a) = await Instructor(svc, "dev-admin");
        Assert.True((await admin.GetPlanAsync(a, "nav-basic")).Value!.CanEdit);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        Assert.Equal(RefusalCode.SessionExpired, (await inst.ListPlansAsync(new InstructorSession(tok, "x", "x", "admin", Array.Empty<string>()), false)).Refusal!.Code);   // a trainee token is never an instructor's
    }

    /// <summary>PE-11 — a retired plan is offered to nobody and cannot be assigned; its trainees keep the assignment (un-retire restores it).
    /// 🔴 Red-proof (compiles): <c>OffersOf</c> without the <c>Retired</c> skip ⇒ the retired plan is still offered ⇒ red.</summary>
    [Fact]
    public async Task Plans_Retire_NotOffered_NotAssignable()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var login = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!;
        Assert.Equal(4, (await NavSteps(svc, login.Token)).Length);

        Assert.True((await admin.RetirePlanAsync(a, "nav-basic", true)).Ok);
        Assert.Empty(await NavSteps(svc, login.Token));                                                // offered to nobody
        Assert.DoesNotContain((await admin.ListPlansAsync(a, false)).Value!, r => r.Id == "nav-basic");   // hidden unless asked
        var row = (await admin.ListPlansAsync(a, true)).Value!.Single(r => r.Id == "nav-basic");
        Assert.True(row.Retired); Assert.Equal(2, row.Version);                                         // published as a version
        Assert.True((await admin.RetirePlanAsync(a, "nav-basic", true)).Ok);                            // already so: nothing written
        Assert.Equal(2, (await admin.GetPlanAsync(a, "nav-basic")).Value!.Published!.Version);

        var made = (await admin.CreateTraineeAsync(a, new NewTrainee("NEW-060", "Eva", null, "Nova", "dev"))).Value!;
        Assert.Equal(RefusalCode.InvalidInput, (await admin.AssignPlanAsync(a, made.Key, "nav-basic", true)).Refusal!.Code);   // not assignable
        Assert.Equal(RefusalCode.InvalidInput, (await admin.CreateTraineeAsync(a, new NewTrainee("NEW-061", "Ivo", null, "Nova", "dev", new[] { "nav-basic" }))).Refusal!.Code);
        var dev1 = (await svc.LogInAsync("DEV-002", "000000", "lane-5")).Value!;
        Assert.Contains("nav-basic", dev1.Plans);                                                       // the assignment is kept …
        Assert.True((await admin.AssignPlanAsync(a, "dev-trainee-1", "nav-basic", false)).Ok);          // … and may still be removed

        Assert.True((await admin.RetirePlanAsync(a, "nav-basic", false)).Ok);                           // un-retire
        Assert.True((await admin.AssignPlanAsync(a, made.Key, "nav-basic", true)).Ok);
        Assert.Equal(RefusalCode.NotFound, (await admin.RetirePlanAsync(a, "nav-adv", true)).Refusal!.Code);   // only a published plan retires
    }

    /// <summary>PE-6 — the release's installed copy becomes the DRAFT; published like any edit, the plan no longer "differs".</summary>
    [Fact]
    public async Task Plans_TakeInstalled_BecomesTheDraft()
    {
        using var env = new ServiceEnv();
        var (admin, a) = await Instructor(Create(env), "dev-admin");
        Assert.False((await admin.ListPlansAsync(a, false)).Value!.Single(r => r.Id == "nav-basic").InstalledDiffers);   // seeded: the same
        Assert.Equal(RefusalCode.NotFound, (await admin.TakeInstalledAsync(a, "nav-none")).Refusal!.Code);

        string file = Path.Combine(env.Parent, "nas", "training", "plans", "installed", "nav-basic.json");     // a newer release lands its copy
        var installed = TrainingJson.FromBytes<PlanRecord>(File.ReadAllBytes(file))!;
        File.WriteAllBytes(file, TrainingJson.ToBytes(installed with { Name = "The release's name", Version = 2 }));

        var row = (await admin.ListPlansAsync(a, false)).Value!.Single(r => r.Id == "nav-basic");
        Assert.True(row.InstalledDiffers); Assert.False(row.HasDraft);
        var page = (await admin.TakeInstalledAsync(a, "nav-basic")).Value!;
        Assert.Equal("The release's name", page.Draft!.Name);
        Assert.Equal("Checkpoint navigation — basic course", page.Published!.Name);                       // the published plan is untouched until Publish
        Assert.True(page.InstalledDiffers);
        var done = (await admin.PublishPlanAsync(a, "nav-basic", 1)).Value!;
        Assert.Equal(("The release's name", 2), (done.Published!.Name, done.Published.Version));
        Assert.False(done.InstalledDiffers);
    }

    /// <summary>PE-14 — a step release names the plan and the step, needs a reason, opens THAT step only, judged through the STATION's offer.
    /// 🔴 Red-proof (compiles): <c>ReleaseStep</c> returning ok without appending the event ⇒ N-2 stays locked ⇒ red.</summary>
    /// <summary>⭐ CE-6653 — a release on a step whose unlock rule names no release is REFUSED with a sentence, and no event is written: it opened nothing, silently.
    /// (N-3 of nav-basic unlocks by <c>levelHeld</c> only.) 🔴 Red-proof: <c>ReleaseStep</c> not probing ⇒ Ok and an event ⇒ red.</summary>
    [Fact]
    public async Task CE6653_AReleaseThatCannotOpenTheStep_IsRefused_NothingWritten()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);

        var r = await inst.ReleaseStepAsync(i, "dev-trainee-1", "nav-basic", "N-3", "seen him walk");

        Assert.False(r.Ok);
        Assert.Equal(RefusalCode.InvalidInput, r.Refusal!.Code);
        Assert.Contains("A release does not open N-3", r.Refusal.Message);
        Assert.True(r.Refusal.Message.Contains("level 1", StringComparison.Ordinal), r.Refusal.Message);   // the rule's own reason
        Assert.DoesNotContain((await inst.GetEventsAsync(i, "dev-trainee-1")).Value!, e => e.Kind == "release");
    }

    [Fact]
    public async Task ReleaseStep_OpensThatStepOnly_ReasonRequired()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        async Task<Dictionary<string, StepOpen>> State() => (await svc.GetOfferAsync(tok, "navigation")).Value!.Steps.ToDictionary(x => x.Step.Step, x => x.Open);
        var before = await State();
        Assert.Equal(StepOpen.Locked, before["N-2"]); Assert.Equal(StepOpen.Locked, before["N-4"]);

        Assert.Equal(RefusalCode.InvalidInput, (await inst.ReleaseStepAsync(i, "dev-trainee-1", "nav-basic", "N-2", "  ")).Refusal!.Code);   // the reason is required
        Assert.Equal(RefusalCode.NotFound, (await inst.ReleaseStepAsync(i, "dev-trainee-1", "no-plan", "N-2", "x")).Refusal!.Code);
        Assert.Equal(RefusalCode.UnknownStep, (await inst.ReleaseStepAsync(i, "dev-trainee-1", "nav-basic", "N-9", "x")).Refusal!.Code);
        Assert.Equal(RefusalCode.InvalidInput, (await inst.ReleaseStepAsync(i, "dev-trainee-1", "dr-basic", "DR-BASIC-T", "x")).Refusal!.Code);   // a plan he is not on
        Assert.Equal(RefusalCode.NotFound, (await inst.ReleaseStepAsync(i, "no-such-trainee", "nav-basic", "N-2", "x")).Refusal!.Code);
        Assert.Equal(before, await State());                                                                                                      // refused ⇒ nothing written

        Assert.True((await inst.ReleaseStepAsync(i, "dev-trainee-1", "nav-basic", "N-2", "passed it on the live range")).Ok);
        var after = await State();
        Assert.Equal(StepOpen.Open, after["N-2"]);
        Assert.Equal(StepOpen.Locked, after["N-4"]); Assert.Equal(StepOpen.Locked, after["N-3"]);                                                 // that step ONLY
        var ev = (await inst.GetEventsAsync(i, "dev-trainee-1")).Value!.Single(e => e.Kind == "release");
        Assert.Equal("instructor:dev-instructor", ev.By);
        Assert.Equal(("nav-basic", "N-2", "passed it on the live range"), (ev.Payload!.Value.GetProperty("plan").GetString(), ev.Payload.Value.GetProperty("step").GetString(), ev.Payload.Value.GetProperty("reason").GetString()));
    }

    /// <summary>PE-14 — the instructor's plan tab IS the station's offer (one computation): same steps, same state, the evaluator's own reason, his attempts and best.</summary>
    [Fact]
    public async Task TraineePage_PlansAreTheStationsOffer()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (inst, i) = await Instructor(svc);
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var id = new AttemptId("att-lane-3-0001");
        Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id)).Ok);
        Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(id.Value))).Ok);

        var offer = (await svc.GetOfferAsync(tok, "navigation")).Value!;
        var plan = (await inst.GetTraineeAsync(i, "dev-trainee-1")).Value!.Plans!.Single(p => p.Plan == "nav-basic");
        Assert.Equal(("Checkpoint navigation — basic course", 1), (plan.Name, plan.Version));
        Assert.Equal(offer.Steps.Select(s => s.Step.Step), plan.Steps.Select(s => s.Step));
        for (int n = 0; n < offer.Steps.Length; n++)
        {
            var o = offer.Steps[n]; var p = plan.Steps[n];
            Assert.Equal((o.Open == StepOpen.Open, o.Open == StepOpen.Gated, o.Why, o.Attempts, o.Best, o.Title), (p.Open, p.Gated, p.Reason, p.Attempts, p.Best, p.Title));
        }
        Assert.Equal(offer.Recommended[0].Step.Step, plan.Recommended);
        Assert.Equal(new[] { "nav-basic", "mk-test", "mk-basic" }, (await inst.GetTraineeAsync(i, "dev-trainee-1")).Value!.Assigned);   // the assigned ids (a retired plan's too)
        var n1 = plan.Steps[0];
        Assert.True(n1.Passed); Assert.Equal(1, n1.Attempts); Assert.Equal("0.90", n1.Best);
        Assert.False(plan.Steps.Single(s => s.Step == "N-4").Open);
        Assert.False(string.IsNullOrEmpty(plan.Steps.Single(s => s.Step == "N-4").Reason));
    }

    /// <summary>PE-4 — a step the published plan has attempts for that the draft removes is WARNED about, with the numbers.</summary>
    [Fact]
    public async Task Plans_Draft_WarnsAboutARemovedStepWithAttempts()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var tok = (await svc.LogInAsync("DEV-001", "000000", "lane-3")).Value!.Token;
        var id = new AttemptId("att-lane-3-0001");
        Assert.True((await svc.StartAttemptAsync(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(), id)).Ok);
        Assert.True((await svc.RecordAttemptAsync(tok, env.Draft(id.Value))).Ok);

        var published = (await admin.GetPlanAsync(a, "nav-basic")).Value!;
        Assert.Equal(new StepUse("N-1", 1, 1), published.Attempts.Single(u => u.Step == "N-1"));
        var draft = published.Published! with { Parts = new[] { published.Published.Parts[0] with { Steps = published.Published.Parts[0].Steps.Skip(1).ToArray() }, published.Published.Parts[1] } };
        var saved = (await admin.SaveDraftAsync(a, draft, 0)).Value!;
        Assert.Contains(saved.Problems, p => !p.IsError && p.Where == "N-1" && p.Text == "Removing N-1 drops 1 attempts of 1 trainees from their progress.");
    }

    /// <summary>PE-15 — the Audit page's source: trainee events within the instructor's scope plus EVERY plan event; filtered by time, kind and who; newest first.</summary>
    [Fact]
    public async Task Audit_ListsScopedEvents()
    {
        using var env = new ServiceEnv();
        var svc = Create(env);
        var (admin, a) = await Instructor(svc, "dev-admin");
        var from = env.Clock.UtcNow.AddMinutes(-1);
        Assert.True((await admin.CreateTraineeAsync(a, new NewTrainee("OTH-001", "Eva", null, "Other", "other-unit"))).Ok);      // an event of a unit the instructor does not see
        env.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await admin.CreatePlanAsync(a, "nav-adv", "Advanced")).Ok);                                                  // a plan event
        env.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await admin.ResetPinAsync(a, "dev-trainee-1")).Ok);                                                          // an event of his unit
        var to = env.Clock.UtcNow.AddMinutes(1);

        var all = (await admin.ListEventsAsync(a, from, to, null, null)).Value!;
        Assert.Equal(new[] { "pinReset", "planCreate", "created" }, all.Select(e => e.Kind).ToArray());                           // newest first
        var (inst, i) = await Instructor(svc);
        var mine = (await inst.ListEventsAsync(i, from, to, null, null)).Value!;
        Assert.Equal(new[] { "pinReset", "planCreate" }, mine.Select(e => e.Kind).ToArray());                                     // not the other unit's trainee
        Assert.Equal(new[] { "planCreate" }, (await inst.ListEventsAsync(i, from, to, "planCreate", null)).Value!.Select(e => e.Kind).ToArray());
        Assert.Equal(3, (await admin.ListEventsAsync(a, from, to, null, "dev-admin")).Value!.Length);                             // by the login …
        Assert.Equal(3, (await admin.ListEventsAsync(a, from, to, null, "instructor:dev-admin")).Value!.Length);                  // … or the stored form
        Assert.Empty((await admin.ListEventsAsync(a, from, to, null, "dev-instructor")).Value!);
        Assert.Empty((await admin.ListEventsAsync(a, to, to.AddDays(1), null, null)).Value!);                                     // outside the range
        Assert.Equal(RefusalCode.SessionExpired, (await inst.ListEventsAsync(new InstructorSession(new SessionToken("x"), "x", "x", "admin", Array.Empty<string>()), from, to, null, null)).Refusal!.Code);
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

    /// <summary>⭐ CE-4739 / CE-4776 (§43 OS-4) — the ONE table of run ids: a scenario run is <c>scn-&lt;ExerciseId&gt;</c>, an episode run is <c>epi-&lt;EpisodeId&gt;</c> (36-character "D" guid, nothing else), one helper for both paths.</summary>
    [Fact]
    public void RunIds_ScnAndEpi()
    {
        var g = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");
        Assert.Equal("scn-0f8fad5b-d9cb-469f-a165-70867728950e", RunIds.Scenario(g));
        Assert.Equal("epi-0f8fad5b-d9cb-469f-a165-70867728950e", RunIds.Episode(g));
        Assert.NotEqual(RunIds.Scenario(g), RunIds.Episode(g));
        Assert.Equal("scn-".Length + 36, RunIds.Scenario(Guid.NewGuid()).Length);
        Assert.Equal("scn-00000000-0000-0000-0000-000000000000", RunIds.Scenario(Guid.Empty));
        Assert.Equal("epi-1@cgf", RunIds.Key("epi-1", "cgf"));
    }

    /// <summary>
    /// ⭐ CE-4776 (§43 OS-4) — the stored <c>runKey</c> ends <c>@&lt;role&gt;</c> for a scenario run AND an episode run, with the role the HOST names (<c>TrainingServiceOptions.HostRole</c>: the editor's default
    /// "editor"; a CGF node's "cgf" — the CGF host composes its options with it), so the editor and a cluster node of the same run never share one. 🔴 Red-proof: the key without the role ⇒ red.
    /// </summary>
    [Fact]
    public void RunKey_EndsWithTheRole()
    {
        var episode = Guid.NewGuid();
        var epiRun = new EpisodeRunStamp(RunIds.Episode(episode), new ContentRef("macros/evaluation/navigation", 1, "sha256:c"), null, "sha256:a", new ContentRef("training/host", 1, "sha256:h"), "lane-3", episode);
        foreach (var (role, options) in new[] { ("editor", new TrainingServiceOptions()), ("cgf", new TrainingServiceOptions { HostRole = "cgf" }) })
        {
            using var env = new ServiceEnv(options);
            var tok = env.LogIn();
            var scn = RunIds.Scenario(Guid.NewGuid());
            var id1 = new AttemptId("att-lane-3-0001"); var id2 = new AttemptId("att-lane-3-0002");
            Assert.True(env.Core.StartAttempt(tok, ServiceEnv.N("N-1"), ServiceEnv.Run(scn), id1).Ok);
            Assert.True(env.Core.RecordAttempt(tok, env.Draft(id1.Value, runId: scn)).Ok);
            var stored = env.Store.Attempts("dev-trainee-1").Value!;
            Assert.Equal(scn + "@" + role, Assert.Single(stored).RunKey);
            Assert.EndsWith("@" + role, stored[0].RunKey);
            // an episode run: the same rule — the run id is epi-<EpisodeId>, the key ends with the role
            Assert.True(env.Core.StartAttempt(tok, ServiceEnv.N("N-1"), epiRun, id2).Ok);
            Assert.True(env.Core.RecordAttempt(tok, env.Draft(id2.Value) with { Run = epiRun }).Ok);
            var epiStored = env.Store.Attempts("dev-trainee-1").Value!.Single(x => x.Id == id2.Value);
            Assert.Equal(RunIds.Episode(episode) + "@" + role, epiStored.RunKey);
            Assert.StartsWith("epi-", epiStored.RunKey);
        }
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
        Assert.Empty(s.GetProgress(tok2).Value!.Areas.Single(a => a.Area == "navigation").Skills);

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
        var area = s.GetAreas(tok).Value!.Single(a => a.Area == "navigation");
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
