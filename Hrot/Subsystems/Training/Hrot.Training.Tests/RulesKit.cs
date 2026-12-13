using Hrot.Training.Contracts;

namespace Hrot.Training.Tests;

internal static class RulesKit
{
    public static readonly DateTime Day0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    public static AreaParams Params(double alpha = 0.3) => new()
    {
        Alpha = alpha, FadeHalfLifeDays = 60, Ready = 0.8, Nearly = 0.6, RehearsalCooldownHours = 24, RetrainingRuns = 2,
    };

    public static AreaRecord Area(string id = "navigation", params string[] skills) => new()
    {
        Id = id, Name = "Navigation", Params = Params(),
        Levels = new[] { new LevelRecord(1, "Basic"), new LevelRecord(2, "Qualified") },
        Skills = (skills.Length == 0 ? new[] { "navigation.route", "navigation.pace" } : skills).Select(s => new SkillRecord(s, s)).ToArray(),
    };

    private static int _n;

    /// <summary>One attempt: indicators are (skill, score) pairs. Ends 5 minutes after it starts.</summary>
    public static AttemptRecord Att(DateTime startedUtc, Outcome outcome, string kind = "training", int level = 1, string area = "navigation",
                                    string plan = "nav-basic", string step = "N-1", params (string Skill, double Score)[] ind) => new()
    {
        Id = "a" + (++_n).ToString(System.Globalization.CultureInfo.InvariantCulture), Trainee = "t1", Area = area, Level = level, Kind = kind,
        Plan = new PlanStamp { Id = plan, Version = 1, Step = step },
        Run = new ScenarioRunStamp("r", new ContentRef("x", 1, "h")),
        StartedUtc = startedUtc, EndedUtc = startedUtc.AddMinutes(5), Outcome = outcome,
        Indicators = ind.Select(i => new IndicatorValue { Id = i.Skill + "-i", Skill = i.Skill, Score = i.Score }).ToArray(),
    };

    public static AttemptRecord Score(DateTime started, double score, Outcome o = Outcome.Go, string skill = "navigation.route") =>
        Att(started, o, ind: (skill, score));

    public static ProgressEventRecord Evt(DateTime utc, string kind, string? area = "navigation", int? level = null, string? step = null, string? plan = null) => new()
    {
        Id = "e" + (++_n).ToString(System.Globalization.CultureInfo.InvariantCulture), Trainee = "t1", Utc = utc, Kind = kind, By = "instructor:x",
        Payload = Samples.Json("{" + string.Join(",", new[]
        {
            area is null ? null : $"\"area\":\"{area}\"", level is null ? null : $"\"level\":{level}", step is null ? null : $"\"step\":\"{step}\"", plan is null ? null : $"\"plan\":\"{plan}\"",
        }.Where(s => s is not null)) + "}"),
    };

    public static StepInfo Step(string step, string kind = "training", int level = 1, string area = "navigation", params string[] skills) =>
        new("nav-basic", step, area, level, kind, skills);
}
