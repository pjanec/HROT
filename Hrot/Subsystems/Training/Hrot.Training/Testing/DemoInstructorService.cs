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
    private Task<Result<T>> Authed<T>(InstructorSession s, Func<T> make) => s.Token.Value == "i-1" ? Ok(make()) : No<T>(RefusalCode.SessionExpired, "Your session is not open.");

    public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) =>
        login == "novak" && password == "dev" ? Ok(Session) : No<InstructorSession>(RefusalCode.WrongPin, "Wrong login or password.");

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
                attempts, new Dictionary<string, AreaLabel> { [Area] = Label });
        });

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

    public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) => Authed(s, () => true);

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
}
