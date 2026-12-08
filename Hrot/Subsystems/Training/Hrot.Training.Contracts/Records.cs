using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hrot.Training.Contracts;

public enum Outcome { Go, NoGo, Aborted, Abandoned }

public enum VerdictSource { MemberRoot, EpisodeRoot }

public sealed record ContentRef(string Path, int TrainingVersion, string ContentHash);

// §17.2 the run union — discriminated by "kind": "scenario" | "episode".
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ScenarioRunStamp), "scenario")]
[JsonDerivedType(typeof(EpisodeRunStamp), "episode")]
public abstract record RunStamp(string RunId);

public sealed record ScenarioRunStamp(string RunId, ContentRef Scenario) : RunStamp(RunId);

public sealed record EpisodeRunStamp(string RunId, ContentRef Course, JsonElement? Args, string ArgsHash,
                                     ContentRef Host, string Lane, Guid EpisodeId,
                                     int? Variant = null, Guid? DrawSeed = null) : RunStamp(RunId);   // ⭐ CE-2515 B (drone §9.9 DB-1) — the random DRAW this run RAN: (variant, seed — the SALT of the draw; named seed because the store's secret-shape rail forbids a public "salt"); null on a record from before it ⇒ "Repeat — same" refuses (DB-6). Variant -1 = the host's own

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(RunRecordingRef), "run")]
[JsonDerivedType(typeof(EpisodeRecordingRef), "episode")]
public abstract record RecordingRef;

public sealed record RunRecordingRef(string File) : RecordingRef;

public sealed record EpisodeRecordingRef(string File, string HostRun, double WindowStart, double WindowEnd) : RecordingRef;

public sealed record PlanStamp
{
    public string Id { get; init; } = "";
    public int Version { get; init; }
    public string Step { get; init; } = "";
}

public sealed record SimWindow(double Start, double End);

public sealed record IndicatorValue
{
    public string Id { get; init; } = "";
    public string Skill { get; init; } = "";
    public double Value { get; init; }
    public string Unit { get; init; } = "";
    public double Score { get; init; }
    public string State { get; init; } = "";
}

// §4.5 / §17.1 attempts/<trainee>/<yyyy>/<id>.json — APPEND-ONLY, schemaVersion 2.
public sealed record AttemptRecord
{
    public int SchemaVersion { get; init; } = 2;
    public string Id { get; init; } = "";
    public string Trainee { get; init; } = "";
    public string Unit { get; init; } = "";
    public string Session { get; init; } = "";
    public string Station { get; init; } = "";
    public PlanStamp Plan { get; init; } = new();
    public RunStamp Run { get; init; } = new ScenarioRunStamp("", new ContentRef("", 0, ""));
    public string RunKey { get; init; } = "";
    public string Area { get; init; } = "";
    public int Level { get; init; }
    /// <summary>"training" | "rehearsal"</summary>
    public string Kind { get; init; } = "training";
    public DateTime StartedUtc { get; init; }
    public DateTime EndedUtc { get; init; }
    public SimWindow Sim { get; init; } = new(0, 0);
    public VerdictSource VerdictSource { get; init; }
    public Outcome Outcome { get; init; }
    public string EndReason { get; init; } = "";
    public double? RootScore { get; init; }
    public IndicatorValue[] Indicators { get; init; } = Array.Empty<IndicatorValue>();
    public JsonElement? Summary { get; init; }
    public RecordingRef? Recording { get; init; }
    /// <summary>§18 TDR-10: set when the trainee joined a running course.</summary>
    public double? JoinedAtSimTime { get; init; }
    /// <summary>⭐ CE-2514 (drone design §9.8 DT4-5) — how the run was flown: <c>gamepad</c> when a pad stick moved the station's device during it, <c>keyboard</c> otherwise, <c>""</c> for a run with no station input (an older record, a headless host). Additive: the schema stays 2.</summary>
    public string Input { get; init; } = "";
    /// <summary>⭐ CE-2515 C (drone §9.10 DC-5) — the malfunction KINDS that started on the trainee's drone during the run (<c>drone.link-loss</c>, …); empty = none / not a drone run / a record from before.</summary>
    public string[] Malfunctions { get; init; } = Array.Empty<string>();
    /// <summary>⭐ CE-2514 DT4-6 (drone §9.10 DC-6) — why this attempt does not COUNT (empty = it counts): the one gate <c>Counted.IsCounted</c> reads, so no rule learns about keyboards.</summary>
    public string Uncounted { get; init; } = "";
}

// §4.6 events/<trainee>/<yyyy>/<id>.json — APPEND-ONLY.
public sealed record ProgressEventRecord
{
    public int SchemaVersion { get; init; } = 1;
    public string Id { get; init; } = "";
    public string Trainee { get; init; } = "";
    public DateTime Utc { get; init; }
    /// <summary>"instructor:&lt;login&gt;" or "system"</summary>
    public string By { get; init; } = "system";
    /// <summary>release · levelSet · levelReset · pinReset · planAssign · planUnassign · deactivate · restore · erase</summary>
    public string Kind { get; init; } = "";
    public JsonElement? Payload { get; init; }
}

// §4.7 progress/<trainee>.json — the rebuildable cache.
public sealed record ProgressCacheRecord
{
    public int SchemaVersion { get; init; } = 1;
    public string Trainee { get; init; } = "";
    public DateTime ComputedUtc { get; init; }
    public ProgressBuiltFrom BuiltFrom { get; init; } = new();
    public Dictionary<string, ProgressAreaRecord> Areas { get; init; } = new();
    public Dictionary<string, ProgressPlanRecord> Plans { get; init; } = new();
    public int Version { get; init; }
}

public sealed record ProgressBuiltFrom
{
    public int Attempts { get; init; }
    public int Events { get; init; }
    public string? LastAttempt { get; init; }
    public string? LastEvent { get; init; }
}

public sealed record ProgressAreaRecord
{
    public int Level { get; init; }
    public DateTime? ProvenUtc { get; init; }
    public Dictionary<string, double> Skills { get; init; } = new();
    public double Area { get; init; }
    public string Readiness { get; init; } = "notYet";
    public ProgressRehearsal? Rehearsal { get; init; }
}

public sealed record ProgressRehearsal
{
    public DateTime? NextOpensUtc { get; init; }
    public int RetrainingOwed { get; init; }
    public string? AfterNoGo { get; init; }
}

public sealed record ProgressPlanRecord
{
    public int Version { get; init; }
    public string[] Unlocked { get; init; } = Array.Empty<string>();
    public string[] Passed { get; init; } = Array.Empty<string>();
}
