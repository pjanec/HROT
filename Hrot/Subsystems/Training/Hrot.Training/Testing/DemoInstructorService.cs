using Hrot.Training.Contracts;

namespace Hrot.Training.Testing;

/// <summary>
/// ⭐ CE-4753 B — an <see cref="IInstructorService"/> seeded with the figures of the mockup (<c>docs/designs/training/mockups/training-web-app.svg</c>, panels W1–W4): the web app's page rails render
/// against it (bUnit) and the fidelity check serves it over <c>TrainingHttpHost</c>. The <see cref="FakeTrainingService"/> keeps no attempts, so its instructor figures are empty;
/// this one is the same contract with the picture's numbers. Login <c>novak</c> / <c>dev</c>; unit <c>2nd Company</c>; trainee <c>adam-kral</c>; step <c>marksmanship/M-6</c>.
/// </summary>
public sealed class DemoInstructorService : IInstructorService
{
    public const string Unit = "2nd Company", Area = "marksmanship", Plan = "marksmanship", Step = "M-6", Adam = "adam-kral", Tomas = "tomas-simek";

    private readonly Func<DateTime> _now;
    public DemoInstructorService(Func<DateTime> now) { _now = now; }

    /// <summary>What the writes were asked, in order (a page rail reads it).</summary>
    public List<string> Calls { get; } = new();

    private static readonly AreaLabel Label = new("Marksmanship — rifle", new Dictionary<int, string> { [1] = "Basic", [2] = "Qualified", [3] = "Advanced", [4] = "Expert" }, 0.8);
    private InstructorSession Session => new(new SessionToken("i-1"), "novak", "Sgt. Petr Novák", "instructor", new[] { Unit });

    private static Task<Result<T>> Ok<T>(T v) => Task.FromResult(Result<T>.Success(v));
    private static Task<Result<T>> No<T>(RefusalCode c, string m) => Task.FromResult(Result<T>.Fail(c, m));
    private Task<Result<T>> Authed<T>(InstructorSession s, Func<T> make) => s.Token.Value is "i-1" or "i-2" ? Ok(make()) : No<T>(RefusalCode.SessionExpired, "Your session is not open.");
    /// <summary>⭐ CE-3567 — the Admin session (<c>horakova</c> / <c>dev</c>, token <c>i-2</c>): the one that may change plans (PE-8).</summary>
    private static InstructorSession AdminSession => new(new SessionToken("i-2"), "horakova", "Maj. Jana Horáková", "admin", Array.Empty<string>());
    private Task<Result<T>> AdminOnly<T>(InstructorSession s, Func<T> make) =>
        s.Token.Value == "i-2" ? Ok(make()) : s.Token.Value == "i-1" ? No<T>(RefusalCode.NotAllowed, "Only an administrator can change plans.") : No<T>(RefusalCode.SessionExpired, "Your session is not open.");

    public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) =>
        login == "novak" && password == "dev" ? Ok(Session) : login == "horakova" && password == "dev" ? Ok(AdminSession) : No<InstructorSession>(RefusalCode.WrongPin, "Wrong login or password.");

    public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default) => Ok(true);

    public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default)
    {
        if (unit != Unit) return No<UnitOverview>(RefusalCode.OutOfScope, $"Unit '{unit}' is outside your units.");
        return Authed(s, () =>
        {
            DateTime now = _now();
            var rows = new[]
            {
                new TraineeRow(Adam, "Pvt. Adam Král", 1, 0.68, new[] { 0.35, 0.40, 0.45, 0.49, 0.53, 0.58, 0.62, 0.68 }, now.AddHours(-2), TraineeFlag.None),
                new TraineeRow("jan-dvorak", "Pvt. Jan Dvořák", 2, 0.71, new[] { 0.60, 0.61, 0.62, 0.64, 0.66, 0.68, 0.70, 0.71 }, now.AddDays(-2), TraineeFlag.None),
                new TraineeRow("eva-mala", "Cpl. Eva Malá", 2, 0.32, new[] { 0.55, 0.52, 0.49, 0.46, 0.42, 0.38, 0.35, 0.32 }, now.AddDays(-9), TraineeFlag.Falling),
                new TraineeRow(Tomas, "Pvt. Tomáš Šimek", 1, 0.25, new[] { 0.24, 0.25, 0.25, 0.25, 0.24, 0.25, 0.25, 0.25 }, now.AddDays(-21), TraineeFlag.Stalled),
                new TraineeRow("lukas-benes", "Pvt. Lukáš Beneš", 0, 0, new double[8], null, TraineeFlag.None),
            };
            return new UnitOverview(Unit, Area, new Dictionary<int, int> { [1] = 14, [2] = 9, [3] = 3, [4] = 1, [0] = 5 }, 0.61, new[] { 0.57, 0.58, 0.60, 0.61 }, rows, Label);
        });
    }

    public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default) =>
        key != Adam && key != Tomas ? No<TraineePage>(RefusalCode.NotFound, $"There is no trainee '{key}'.") : Authed(s, () =>
        {
            DateTime now = _now();
            var attempt = (string id, string step, string kind, Outcome o, double score, DateTime ended) => new AttemptRecord
            {
                Id = id, Trainee = key, Unit = Unit, Area = Area, Plan = new PlanStamp { Id = Plan, Step = step }, Kind = kind, Outcome = o, RootScore = score, EndedUtc = ended, StartedUtc = ended.AddMinutes(-5),
            };
            var attempts = new[]
            {
                attempt("a-3", "M-4", "training", Outcome.NoGo, 0.58, now.AddDays(-4)),
                attempt("a-2", "M-6", "rehearsal", Outcome.NoGo, 0.52, now.AddDays(-3)),
                attempt("a-1", "M-4", "training", Outcome.Go, 0.71, now.AddDays(-2)),
            };
            return new TraineePage(new TraineeInfo(key, "CZ-104-88213", key == Adam ? "Pvt. Adam Král" : "Pvt. Tomáš Šimek", "2nd Coy"),
                new ProgressSnapshot(new[] { new AreaProgress(Area, 1, new Dictionary<string, double> { ["marksmanship.hits"] = 0.68 }, 0.68, Readiness.Nearly, now.AddHours(5), 1) }),
                new Dictionary<string, string?> { [Area] = "M-6 Qualification: NO-GO 27 Nov — opens after: cool-down 5 h · 1 more training run (T-56)" },
                attempts, new Dictionary<string, AreaLabel> { [Area] = Label }, BareStepTitles ? Bare(TraineePlans()) : TraineePlans(), new[] { NavPlan, "mk-basic" });
        });

    /// <summary>CE-6652 — titles as a real catalogue gives them (a scenario's description, no step id in it).</summary>
    public bool BareStepTitles { get; set; }

    private static TraineePlan[] Bare(TraineePlan[] plans)
        => Array.ConvertAll(plans, p => p with { Steps = Array.ConvertAll(p.Steps, st => st with { Title = st.Title.Substring(st.Step.Length + 1) }) });

    /// <summary>W9 — Adam's navigation plan as his station shows it: two passed, one open, two shut with the evaluator's reasons.</summary>
    private static TraineePlan[] TraineePlans() => new[]
    {
        new TraineePlan(NavPlan, "Checkpoint navigation — basic", 3, new[]
        {
            new TraineePlanStep("N-1", "N-1 three checkpoints", "navigation", 1, "training", true, true, false, null, 3, "0.91"),
            new TraineePlanStep("N-2", "N-2 qualification", "navigation", 1, "rehearsal", true, true, false, null, 1, "0.84"),
            new TraineePlanStep("N-3", "N-3 five checkpoints", "navigation", 2, "training", false, true, false, null, 2, "0.71"),
            new TraineePlanStep("N-4", "N-4 qualification", "navigation", 2, "rehearsal", false, false, false, "Needs one of: Needs Finding the checkpoints at 0.80 (now 0.71). or Needs an instructor's release.", 0, null),
            new TraineePlanStep("N-5", "N-5 night", "navigation", 2, "training", false, false, false, "Pass N-4 first.", 0, null),
        }, "N-4"),
    };

    public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        Authed(s, () =>
        {
            DateTime now = _now();
            double[] v = { 0.30, 0.35, 0.44, 0.45, 0.50, 0.55, 0.57, 0.62, 0.68 };
            var pts = v.Select((x, i) => new SeriesPoint(now.AddDays(-7 * (v.Length - 1 - i)), x)).ToArray();
            return new ProgressHistory(new Dictionary<string, SeriesPoint[]> { ["marksmanship.hits"] = pts }, new Dictionary<string, AttemptPoint[]>(), Array.Empty<LevelPoint>());
        });

    public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee t, CancellationToken ct = default)
    {
        var problems = TraineeRules.Validate(t);
        if (problems.Length > 0) return No<TraineeInfo>(RefusalCode.InvalidInput, string.Join(" ", problems));
        Calls.Add($"create {t.MilitaryId}");
        return Authed(s, () => new TraineeInfo(t.MilitaryId.ToLowerInvariant(), t.MilitaryId, $"{t.FirstName} {t.LastName}", t.Unit));
    }

    public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default) { Calls.Add("pin " + key); return Authed(s, () => "481037"); }

    public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) return No<bool>(RefusalCode.InvalidInput, "A reason is required to release a level.");
        Calls.Add($"release {key} {area} {level} {reason}");
        return Authed(s, () => true);
    }

    public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) { Calls.Add($"assign {key} {plan} {on}"); return Authed(s, () => true); }

    public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        if (plan != Plan || step != Step) return No<ScenarioStats>(RefusalCode.NotFound, $"There is no step {plan}/{step}.");
        return Authed(s, () =>
        {
            DateTime now = _now();
            double[] weekly = { 0.52, 0.55, 0.54, 0.57, 0.58, 0.56, 0.59, 0.58 };
            return new ScenarioStats(plan, step, 43, 25d / 43, new[] { 1, 1, 2, 2, 4, 8, 9, 8, 5, 3 },
                new[]
                {
                    new IndicatorFailures("hits250", 62, 100, "Hits at 250–300 m", "target"), new IndicatorFailures("reaction", 31, 100, "Reaction time", "timer"),
                    new IndicatorFailures("steady", 24, 100, "Steadiness (standing)", "hand"), new IndicatorFailures("bias", 18, 100, "Miss bias low-left", "bias"),
                },
                weekly.Select((x, i) => new SeriesPoint(now.AddDays(-7 * (weekly.Length - 1 - i)), x)).ToArray(), "M-6 Qualification · Rehearsal · Level 2");
        });
    }

    public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default) => Authed(s, () => Array.Empty<ProgressEventRecord>());

    // ═══════════ ⭐ CE-3567 (§50) — plans, with the figures of the mockup training-web-plans.svg (W5–W10) ═══════════

    public const string NavPlan = "nav-basic";

    private static PlanStep S(string id, string scenario, string unlock) => new() { Id = id, Scenario = scenario, Unlock = Samples(unlock) };
    private static System.Text.Json.JsonElement Samples(string json) { using var d = System.Text.Json.JsonDocument.Parse(json); return d.RootElement.Clone(); }

    /// <summary>The published nav-basic v3 (W6): Level 1 (N-1, N-2) and Level 2 (N-3, N-4).</summary>
    public static PlanRecord NavPublished() => new()
    {
        Id = NavPlan, Version = 3, Name = "Checkpoint navigation — basic", Recommend = new RecommendSettings { Policy = "in-order", RehearsalWhen = "ready", MaxSuggestions = 3, StaleDays = 21 },
        Parts = new[]
        {
            new PlanPart { Id = "p1", Name = "Level 1", Unlock = Samples("""{ "always": true }"""), Steps = new[]
            {
                S("N-1", "training/navigation/nav-n1-three-checkpoints", """{ "always": true }"""),
                S("N-2", "rehearsal/navigation/nav-n2-three-checkpoints", """{ "anyOf": [ { "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } }, { "released": true } ] }"""),
            } },
            new PlanPart { Id = "p2", Name = "Level 2", Unlock = Samples("""{ "levelHeld": { "area": "navigation", "level": 1 } }"""), Steps = new[]
            {
                S("N-3", "training/navigation/nav-n3-five-checkpoints", """{ "always": true }"""),
                S("N-4", "rehearsal/navigation/nav-n4-five-checkpoints", """{ "anyOf": [ { "proficiency": { "skillsOf": "N-3", "atLeast": "ready" } }, { "released": true } ] }"""),
            } },
        },
    };

    /// <summary>The draft beside it (W6): N-5 added, naming a scenario that does not exist and a step that is not in the plan; N-2 removed.</summary>
    public static PlanRecord NavDraft()
    {
        var p = NavPublished();
        var l1 = p.Parts[0] with { Steps = new[] { p.Parts[0].Steps[0] } };
        var l2 = p.Parts[1] with { Steps = p.Parts[1].Steps.Append(S("N-5", "training/navigation/nav-n5-night", """{ "stepPassed": "N-9" }""")).ToArray() };
        return p with { Version = 2, Parts = new[] { l1, l2 } };
    }

    public static readonly PlanProblem[] NavDraftProblems =
    {
        new(PlanProblem.Error, "N-5", "scenario training/navigation/nav-n5-night was not found."),
        new(PlanProblem.Error, "N-5", "unlock: stepPassed names N-9, which is not in this plan."),
        new(PlanProblem.Warning, "N-2", "Removing N-2 drops 12 attempts of 9 trainees from their progress."),
    };

    private PlanRecord? _navDraft = NavDraft();
    private PlanRecord _nav = NavPublished();

    private PlanPage NavPage(bool canEdit) => new(_nav, _navDraft, _navDraft is null ? Array.Empty<PlanProblem>() : NavDraftProblems,
        new[] { new StepUse("N-1", 31, 18), new StepUse("N-2", 12, 9), new StepUse("N-3", 8, 6), new StepUse("N-4", 31, 11) }, canEdit, false, _navDraft is null ? null : _now().AddMinutes(-3));

    public Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default) => Authed(s, () =>
    {
        var rows = new List<PlanSummary>
        {
            new(NavPlan, "Checkpoint navigation — basic", 3, 4, 18, _navDraft is not null, 0, 0, false, false, _navDraft is null ? null : _now().AddMinutes(-3)),
            new("mk-basic", "Marksmanship — rifle, basic", 2, 12, 27, false, 0, 0, false, false),
            new("dr-basic", "Drone operator — basic", 1, 6, 4, false, 2, 0, false, false),
            new("fc-courses", "Fire control — courses", 1, 9, 0, false, 0, 0, false, true),
        };
        if (includeRetired) rows.Add(new PlanSummary("mk-test", "Marksmanship — test lane", 4, 4, 0, false, 0, 0, true, false));
        return rows.ToArray();
    });

    public Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default) =>
        id != NavPlan ? No<PlanPage>(RefusalCode.NotFound, $"There is no plan '{id}'.") : Authed(s, () => NavPage(s.Token.Value == "i-2"));

    public Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default)
    {
        Calls.Add($"createPlan {id} {name}");
        return AdminOnly(s, () => new PlanPage(null, new PlanRecord { Id = id, Name = name, Version = 1 }, Array.Empty<PlanProblem>(), Array.Empty<StepUse>(), true));
    }

    public Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default)
    {
        Calls.Add($"saveDraft {draft.Id} v{expectedDraftVersion}");
        return AdminOnly(s, () => { if (draft.Id == NavPlan) _navDraft = draft with { Version = expectedDraftVersion + 1 }; return NavPage(true); });
    }

    public Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default)
    {
        Calls.Add($"publish {id} v{expectedVersion}");
        if (_navDraft is not null && NavDraftProblems.Any(p => p.IsError)) return s.Token.Value == "i-2" ? No<PlanPage>(RefusalCode.InvalidInput, "The draft has 2 errors: N-5: scenario training/navigation/nav-n5-night was not found. N-5: unlock: stepPassed names N-9, which is not in this plan.") : AdminOnly(s, () => NavPage(true));
        return AdminOnly(s, () => NavPage(true));
    }

    public Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default) { Calls.Add("discard " + id); return AdminOnly(s, () => { _navDraft = null; return true; }); }
    public Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default) { Calls.Add($"retire {id} {on}"); return AdminOnly(s, () => true); }
    public Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default) { Calls.Add("takeInstalled " + id); return AdminOnly(s, () => NavPage(true)); }

    public Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default) => Authed(s, () => new[]
    {
        new ContentEntry("scenario", "training/navigation/nav-n5-night-3cp", "N-5 Night navigation", "navigation", 2, "training", new[] { "nav.route", "nav.pace", "nav.map-read" },
                         "three checkpoints after dusk, NVG allowed", "all three checkpoints in 25 minutes", null),
        new ContentEntry("scenario", "rehearsal/navigation/nav-n6-night-3cp", "N-6 Night — qualification", "navigation", 2, "rehearsal", new[] { "nav.route", "nav.pace", "nav.map-read" }, "the night qualification", "GO on every indicator", null),
        new ContentEntry("scenario", "training/navigation/nav-n1-three-checkpoints", "N-1 Three checkpoints", "navigation", 1, "training", new[] { "nav.route", "nav.pace" }, "walk three checkpoints in order", "the course reaches GO", null),
        new ContentEntry("course", "training/drone/dr-basic-t-course", "Drone basic route", "drone", 1, "training", new[] { "drone.route" }, "the drone course", "GO", "training/drone/dr-basic-t-host"),
    });

    public Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason)) return No<bool>(RefusalCode.InvalidInput, "A reason is required to release a step.");
        Calls.Add($"releaseStep {key} {plan} {step} {reason}");
        return Authed(s, () => true);
    }

    public Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default) => Authed(s, () =>
    {
        DateTime now = _now();
        ProgressEventRecord E(string id, string trainee, string byWho, string k, DateTime utc, object payload) => new()
        { Id = id, Trainee = trainee, By = "instructor:" + byWho, Kind = k, Utc = utc, Payload = System.Text.Json.JsonSerializer.SerializeToElement(payload) };
        var all = new[]
        {
            E("e6", "-", "horakova", "planPublish", now.AddHours(-1), new { plan = "nav-basic", version = 4 }),
            E("e5", Adam, "novak", "release", now.AddHours(-4), new { plan = Plan, step = "N-4", reason = "passed the same course on the live range 9 Dec" }),
            E("e4", Tomas, "novak", "pinReset", now.AddDays(-1), new { }),
            E("e3", "oliver-vesely", "novak", "planAssign", now.AddDays(-2), new { plan = "dr-basic" }),
            E("e2", "oliver-vesely", "novak", "created", now.AddDays(-2).AddMinutes(-1), new { militaryId = "CZ-104-90001", unit = Unit }),
            E("e1", "-", "horakova", "planRetire", now.AddDays(-3), new { plan = "mk-test", version = 5, retired = true }),
        };
        return all.Where(e => e.Utc >= fromUtc && e.Utc <= toUtc && (string.IsNullOrEmpty(kind) || e.Kind == kind) && (string.IsNullOrEmpty(by) || e.By == "instructor:" + by || e.By == by)).ToArray();
    });
}
