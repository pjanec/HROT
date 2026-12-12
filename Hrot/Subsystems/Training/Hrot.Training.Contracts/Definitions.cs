using System.Text.Json;

namespace Hrot.Training.Contracts;

// §4.1 areas.json — seeded definitions, one file, no concurrency version.
public sealed record AreasRecord
{
    public int SchemaVersion { get; init; } = 1;
    public AreaRecord[] Areas { get; init; } = Array.Empty<AreaRecord>();
}

public sealed record AreaRecord
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Domain { get; init; } = "";
    public string Icon { get; init; } = "";
    public LevelRecord[] Levels { get; init; } = Array.Empty<LevelRecord>();
    public SkillRecord[] Skills { get; init; } = Array.Empty<SkillRecord>();
    public AreaParams Params { get; init; } = new();
}

public sealed record LevelRecord(int Level, string Name);

public sealed record SkillRecord(string Id, string Name);

public sealed record AreaParams
{
    public double Alpha { get; init; } = 0.3;
    public double FadeHalfLifeDays { get; init; } = 60;
    public double Ready { get; init; } = 0.8;
    public double Nearly { get; init; } = 0.6;
    public double RehearsalCooldownHours { get; init; } = 24;
    public int RetrainingRuns { get; init; } = 2;
    public int? ValidityMonths { get; init; }
}

// §4.2 / §15.1 plans/<id>.json — Version is the plan's content version AND its concurrency version (ST-2).
public sealed record PlanRecord
{
    public int SchemaVersion { get; init; } = 1;
    public string Id { get; init; } = "";
    public int Version { get; init; }
    public string Name { get; init; } = "";
    /// <summary>The recommendation settings (§13). Null = the defaults of <see cref="RecommendSettings"/>.</summary>
    public RecommendSettings? Recommend { get; init; }
    /// <summary>§13 R-4: the station offers only the first recommendation.</summary>
    public bool Guided { get; init; }
    public PlanPart[] Parts { get; init; } = Array.Empty<PlanPart>();
    /// <summary>⭐ CE-3567 PE-11 — a RETIRED plan is offered to nobody and cannot be assigned; its trainees keep the assignment and their history. Absent = false: no existing plan file changes.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Retired { get; init; }
}

public sealed record PlanPart
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>The unlock grammar (§4.2) — kept as JSON; CE-4717 parses it.</summary>
    public JsonElement? Unlock { get; init; }
    public PlanStep[] Steps { get; init; } = Array.Empty<PlanStep>();
}

public sealed record PlanStep
{
    public string Id { get; init; } = "";
    /// <summary>The §4.2 form: a scenario path (read as <c>run.scenario</c>, §15.1).</summary>
    public string? Scenario { get; init; }
    /// <summary>The §15.1 form: a scenario or an episode (course + host + args).</summary>
    public PlanRun? Run { get; init; }
    public JsonElement? Unlock { get; init; }
    /// <summary>⭐ CE-2514 DT4-6 / CE-2515 C (drone §9.10 DC-8) — the step needs STICK input (a pad): the station locks it while it has none, and an attempt flown with the keyboard does not count. Default false.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]   // absent = false: no existing plan file changes
    public bool NeedsSticks { get; init; }
}

public sealed record PlanRun
{
    public string? Scenario { get; init; }
    public string? Episode { get; init; }
    public string? Host { get; init; }
    public JsonElement? Args { get; init; }
}

/// <summary>§13 <c>recommend</c> block. Policy: "weakest-skill" | "in-order". RehearsalWhen: "ready" | "nearly" | "unlocked".</summary>
public sealed record RecommendSettings
{
    public string Policy { get; init; } = "weakest-skill";
    public string RehearsalWhen { get; init; } = "ready";
    public int MaxSuggestions { get; init; } = 3;
    public int StaleDays { get; init; } = 21;
}
