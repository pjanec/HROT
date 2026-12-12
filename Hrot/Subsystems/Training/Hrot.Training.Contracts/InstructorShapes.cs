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

/// <summary>A trainee's page (W2; ⭐ CE-3567: <c>Plans</c> = his plans as the station offers them, <c>Assigned</c> = every plan id assigned to him, retired ones too): who, his progress, why each area's next rehearsal is closed (null = open) and every attempt.</summary>
public sealed record TraineePage(TraineeInfo Trainee, ProgressSnapshot Progress, Dictionary<string, string?> RehearsalGate, AttemptRecord[] Attempts, Dictionary<string, AreaLabel>? Labels = null,
                                 TraineePlan[]? Plans = null, string[]? Assigned = null);

/// <summary>IA-4 — what the new-trainee form sends (and <see cref="TraineeRules"/> checks, in the browser and in the service).</summary>
public sealed record NewTrainee(string MilitaryId, string FirstName, string? MiddleName, string LastName, string Unit, string[]? Plans = null);

/// <summary>One indicator and how often it failed (W4).</summary>
public sealed record IndicatorFailures(string Indicator, int Failed, int Of, string Name = "", string Icon = "");

/// <summary>A step's statistics over the trainees in scope (W4): pass rate, the score histogram (10 equal buckets over 0…1), the most-failed indicators and the weekly pass-rate trend.</summary>
public sealed record ScenarioStats(string Plan, string Step, int Attempts, double PassRate, int[] ScoreHistogram, IndicatorFailures[] MostFailed, SeriesPoint[] WeeklyPassRate, string Title = "");

// ⭐ CE-3567 (DESIGN_Training_Data_And_Rules §50) — plans maintained in the web app: the shapes the plan calls of IInstructorService share with the web app.

/// <summary>PE-14 (W9) — one step of a trainee's plan as the STATION's offer computes it: its state and the evaluator's own reason (null = open and nothing to say).</summary>
public sealed record TraineePlanStep(string Step, string Title, string Area, int Level, string Kind, bool Passed, bool Open, bool Gated, string? Reason, int Attempts, string? Best);

/// <summary>PE-14 (W9) — a trainee's assigned plan with every step's state (<c>OffersOf</c>, the station's own offer) and the first recommended step ("" = none).</summary>
public sealed record TraineePlan(string Plan, string Name, int Version, TraineePlanStep[] Steps, string Recommended);

/// <summary>PE-4 — one finding of the plan check. <c>Severity</c> is <c>error</c> (blocks Publish) or <c>warning</c>; <c>Where</c> names the part / step (empty = the plan); <c>Text</c> is the sentence.</summary>
public sealed record PlanProblem(string Severity, string Where, string Text)
{
    public const string Error = "error", Warning = "warning";
    public bool IsError => Severity == Error;
}

/// <summary>PE-2 (W5) — a row of the plans grid. <c>Errors</c> / <c>Warnings</c> count the check's findings on the draft when there is one, else on the published plan.</summary>
public sealed record PlanSummary(string Id, string Name, int Version, int Steps, int Trainees, bool HasDraft, int Errors, int Warnings, bool Retired, bool InstalledDiffers, DateTime? DraftUtc = null);

/// <summary>PE-4 / W6 — attempts that name a step (and how many trainees made them): what the editor needs to lock an id and to warn about a removal.</summary>
public sealed record StepUse(string Step, int Attempts, int Trainees);

/// <summary>PE-2 (W6) — a plan: the published record, the draft beside it (its <c>Version</c> is the DRAFT's own concurrency version), the check's findings on the draft (else the published plan), the use of each step.</summary>
public sealed record PlanPage(PlanRecord? Published, PlanRecord? Draft, PlanProblem[] Problems, StepUse[] Attempts, bool CanEdit, bool InstalledDiffers = false, DateTime? DraftUtc = null);

/// <summary>PE-5 (W7) — what the training content holds: a scenario with a <c>training</c> block (<c>Kind = "scenario"</c>) or a course macro with a per-trainee evaluation (<c>Kind = "course"</c>).
/// <c>ScenarioKind</c> is training / rehearsal; <c>Host</c> is the one scenario whose header names the course (null = none or several); <c>Problem</c> is the refusal of a header that cannot be read.</summary>
public sealed record ContentEntry(string Kind, string Path, string Title, string Area, int Level, string ScenarioKind, string[] Skills, string What, string Judge, string? Host, string? Problem = null);
