using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Tests;

internal sealed class FakeClock : ITrainingClock
{
    public DateTime UtcNow { get; set; } = new(2026, 11, 29, 8, 0, 0, DateTimeKind.Utc);
    public void Advance(TimeSpan by) => UtcNow += by;
}

/// <summary>A store over its own temp folder; deleted on dispose.</summary>
internal sealed class TempStore : IDisposable
{
    public string Parent { get; } = Path.Combine(Path.GetTempPath(), "hrot-training-" + Guid.NewGuid().ToString("N"));
    public string Root { get; }
    public FakeClock Clock { get; } = new();
    public JsonFolderTrainingStore Store { get; }

    public TempStore()
    {
        Directory.CreateDirectory(Parent);
        Root = Path.Combine(Parent, "training");
        Store = new JsonFolderTrainingStore(Root, Clock);
    }

    public IEnumerable<string> AllFiles() => Directory.Exists(Root) ? Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories) : Array.Empty<string>();

    public void Dispose()
    {
        try { Directory.Delete(Parent, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

internal static class Samples
{
    public static readonly DateTime T0 = new(2026, 11, 29, 14, 2, 11, DateTimeKind.Utc);

    public static JsonElement Json(string text)
    {
        using var d = JsonDocument.Parse(text);
        return d.RootElement.Clone();
    }

    public static TraineeRecord Trainee(string key = "7f3c1e2a-5b0d-4c51-9e3e-1f2a4b6c8d90") => new()
    {
        Key = key, MilitaryId = "CZ-104-88213", FirstName = "Adam", LastName = "Král", Unit = "2coy",
        Plans = new[] { "nav-basic" }, Active = true, Dev = true,
    };

    public static InstructorRecord Instructor(string login = "novak.p") => new()
    {
        Login = login, Name = "Sgt. Petr Novák", Role = "instructor", Units = new[] { "2coy" }, Dev = true,
    };

    public static PlanRecord Plan(string id = "nav-basic", string name = "Checkpoint navigation — basic course") => new()
    {
        Id = id, Name = name,
        Recommend = new RecommendSettings { Policy = "in-order", MaxSuggestions = 2 }, Guided = true,
        Parts = new[]
        {
            new PlanPart
            {
                Id = "p1", Name = "Level 1", Unlock = Json("""{ "always": true }"""),
                Steps = new[]
                {
                    new PlanStep { Id = "N-1", Scenario = "training/navigation/nav-n1-three-checkpoints", Unlock = Json("""{ "always": true }""") },
                    new PlanStep
                    {
                        Id = "M-1", Run = new PlanRun { Episode = "courses/field-fire", Host = "ranges/flat-range", Args = Json("""{ "upSeconds": [5, 10.5] }""") },
                        Unlock = Json("""{ "stepPassed": "N-1" }"""),
                    },
                },
            },
        },
    };

    public static AreasRecord Areas() => new()
    {
        Areas = new[]
        {
            new AreaRecord
            {
                Id = "navigation", Name = "Checkpoint navigation", Domain = "tactics", Icon = "route",
                Levels = new[] { new LevelRecord(1, "Basic"), new LevelRecord(2, "Qualified") },
                Skills = new[] { new SkillRecord("navigation.route", "Finding the checkpoints") },
                Params = new AreaParams { Alpha = 0.3, FadeHalfLifeDays = 60, Ready = 0.8, Nearly = 0.6, RehearsalCooldownHours = 24, RetrainingRuns = 2, ValidityMonths = null },
            },
        },
    };

    public static IndicatorValue[] Indicators() => new[]
    {
        new IndicatorValue { Id = "course-time", Skill = "navigation.pace", Value = 448.6, Unit = "s", Score = 0.76, State = "Achieved" },
        new IndicatorValue { Id = "cp-reached", Skill = "navigation.route", Value = 2, Unit = "count", Score = 0.67, State = "Failed" },
    };

    public static AttemptRecord ScenarioAttempt(string id, string trainee, int planVersion = 2, DateTime? started = null) => new()
    {
        Id = id, Trainee = trainee, Unit = "2coy", Session = "s-1", Station = "lane-3-pc",
        Plan = new PlanStamp { Id = "nav-basic", Version = planVersion, Step = "N-2" },
        Run = new ScenarioRunStamp("r-9d2e", new ContentRef("rehearsal/navigation/nav-n2", 3, "sha256:aa")),
        RunKey = "scenario:rehearsal/navigation/nav-n2",
        Area = "navigation", Level = 1, Kind = "rehearsal",
        StartedUtc = started ?? T0, EndedUtc = (started ?? T0).AddSeconds(448.6), Sim = new SimWindow(0, 448.6),
        VerdictSource = VerdictSource.MemberRoot, Outcome = Outcome.NoGo, EndReason = "time limit", RootScore = 0.62,
        Indicators = Indicators(), Summary = null, Recording = null,
    };

    public static AttemptRecord EpisodeAttempt(string id, string trainee) => ScenarioAttempt(id, trainee) with
    {
        Plan = new PlanStamp { Id = "mk-rifle", Version = 1, Step = "M-2" },
        Run = new EpisodeRunStamp(id, new ContentRef("courses/field-fire", 2, "sha256:bb"), Json("""{ "upSeconds": [5, 10.5] }"""), "sha256:cc",
                                   new ContentRef("ranges/flat-range", 0, "sha256:dd"), "@Lane3", Guid.Parse("c7e10000-0000-0000-0000-000000000001"),
                                   Variant: 7, DrawSeed: Guid.Parse("5a170000-0000-4000-8000-000000000042")),   // ⭐ CE-2515 B — the draw it RAN
        RunKey = "episode:courses/field-fire#sha256:cc",
        VerdictSource = VerdictSource.EpisodeRoot, Outcome = Outcome.Go, Kind = "training", Sim = new SimWindow(1312.4, 1460.9),
        Summary = Json("""{ "groupMm": { "a": 24.5 } }"""),
        Recording = new EpisodeRecordingRef("episodes/c7e1_node1.fdp", "r-1", 1312.4, 1460.9),
        Input = "gamepad",   // ⭐ CE-2514 (DT4-5) — how it was flown
        Malfunctions = new[] { "drone.link-loss", "drone.wind-gust" },   // ⭐ CE-2515 C (DC-5)
        Uncounted = "keyboard on a stick step",                           // ⭐ CE-2514 DT4-6 (DC-6)
    };

    public static ProgressEventRecord Event(string id, string trainee, DateTime? utc = null) => new()
    {
        Id = id, Trainee = trainee, Utc = utc ?? T0, By = "instructor:novak.p", Kind = "release",
        Payload = Json("""{ "area": "navigation", "level": 1, "step": "N-2", "reason": "qualified" }"""),
    };

    public static ProgressCacheRecord Progress(string trainee) => new()
    {
        Trainee = trainee, ComputedUtc = T0,
        BuiltFrom = new ProgressBuiltFrom { Attempts = 7, Events = 1, LastAttempt = "a1", LastEvent = "e1" },
        Areas = new()
        {
            ["navigation"] = new ProgressAreaRecord
            {
                Level = 1, ProvenUtc = T0, Skills = new() { ["navigation.route"] = 0.71, ["navigation.pace"] = 0.82 }, Area = 0.80, Readiness = "ready",
                Rehearsal = new ProgressRehearsal { NextOpensUtc = T0.AddDays(1), RetrainingOwed = 2, AfterNoGo = "a1" },
            },
        },
        Plans = new() { ["nav-basic"] = new ProgressPlanRecord { Version = 2, Unlocked = new[] { "N-1", "N-2" }, Passed = new[] { "N-1" } } },
    };
}

internal static class TaskExtensions
{
    /// <summary>The fake completes its tasks synchronously; reading <c>.Result</c> here (outside a test method) keeps the rails short.</summary>
    public static T R<T>(this Task<T> t) => t.Result;
}
