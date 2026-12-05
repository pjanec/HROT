namespace Hrot.Training.Contracts;

// ⭐ CE-4753 part A (DESIGN_Training_Data_And_Rules §36) — the shapes the instructor half of the service and the web app share.

/// <summary>IA-1 — an instructor's session: its OWN token (a trainee's token never acts as an instructor's).</summary>
public sealed record InstructorSession(SessionToken Token, string Login, string Name, string Role, string[] Units);

/// <summary>IA-5 — the chip a row carries (W1): <c>Falling</c> wins over <c>Stalled</c>.</summary>
public enum TraineeFlag { None, Stalled, Falling }

/// <summary>One trainee of a unit (W1): his level and proficiency in the area, the last weeks of proficiency (the sparkline), his last attempt and a flag.</summary>
public sealed record TraineeRow(string Key, string Name, int Level, double Proficiency, double[] Weekly, DateTime? LastUtc, TraineeFlag Flag);

/// <summary>⭐ CE-4753 B — an area's display names, so the browser need not read the definitions: its name, its levels' names (level ⇒ name) and the proficiency at which it counts as ready (the chart's ready line).</summary>
public sealed record AreaLabel(string Name, Dictionary<int, string> Levels, double Ready = 0.8);

/// <summary>A unit in an area (W1): the level distribution (level ⇒ trainees), the mean proficiency, the 4-week trend of that mean (oldest first) and the rows.</summary>
public sealed record UnitOverview(string Unit, string Area, Dictionary<int, int> LevelDistribution, double MeanProficiency, double[] Trend, TraineeRow[] Trainees, AreaLabel? Label = null);

/// <summary>A trainee's page (W2): who, his progress, why each area's next rehearsal is closed (null = open) and every attempt.</summary>
public sealed record TraineePage(TraineeInfo Trainee, ProgressSnapshot Progress, Dictionary<string, string?> RehearsalGate, AttemptRecord[] Attempts, Dictionary<string, AreaLabel>? Labels = null);

/// <summary>IA-4 — what the new-trainee form sends (and <see cref="TraineeRules"/> checks, in the browser and in the service).</summary>
public sealed record NewTrainee(string MilitaryId, string FirstName, string? MiddleName, string LastName, string Unit, string[]? Plans = null);

/// <summary>One indicator and how often it failed (W4).</summary>
public sealed record IndicatorFailures(string Indicator, int Failed, int Of, string Name = "", string Icon = "");

/// <summary>A step's statistics over the trainees in scope (W4): pass rate, the score histogram (10 equal buckets over 0…1), the most-failed indicators and the weekly pass-rate trend.</summary>
public sealed record ScenarioStats(string Plan, string Step, int Attempts, double PassRate, int[] ScoreHistogram, IndicatorFailures[] MostFailed, SeriesPoint[] WeeklyPassRate, string Title = "");
