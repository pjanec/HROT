using System.Text.Json;

namespace Hrot.Training.Contracts;

// §12 — the shapes the station, the server and the web app share, as amended by §17.2 (RunStamp) and §21 (SC-2 string AttemptId, SC-3 names).

public readonly record struct SessionToken(string Value);

/// <summary>SC-2: minted by the STATION (<c>att-&lt;station&gt;-&lt;seq&gt;</c>, §18.1) and passed into <c>StartAttemptAsync</c>; a repeat of a known id answers the existing attempt.</summary>
public readonly record struct AttemptId(string Value);

public sealed record Session(SessionToken Token, TraineeInfo Trainee, string[] Plans);

public sealed record TraineeInfo(string Key, string MilitaryId, string DisplayName, string Unit);

public sealed record StepRef(string Plan, int PlanVersion, string Step);

public enum StepOpen { Open, Locked, Gated }

public enum HistoryGrain { Week, Attempt }

public sealed record AreaOverview(string Area, string Name, string Icon, int LevelHeld, string LevelName, double Proficiency, Readiness Readiness,
                                  OfferRecommendation? Next);

/// <summary>SC-3: §12's <c>StepState</c> (the built rules own that name).</summary>
public sealed record OfferStep(StepRef Step, string Title, string Kind, int Level, StepOpen Open, string? Why, string? Best, int Attempts, bool NeedsSticks = false);   // ⭐ CE-2514 DT4-6: the step needs a pad (additive)

/// <summary>SC-3: §12's <c>Recommendation</c> (the built rules own that name).</summary>
public sealed record OfferRecommendation(StepRef Step, string Reason);

public sealed record Offer(OfferStep[] Steps, OfferRecommendation[] Recommended, bool Guided);

public sealed record IndicatorInfo(string Id, string Name, string Icon, string Unit, double Good, double Bad, string Pass, bool Hud);

/// <summary>§12's <c>ScenarioStamp</c> is replaced by §17.2's <see cref="RunStamp"/> (scenario | episode).</summary>
public sealed record Briefing(StepRef Step, RunStamp Run, string Title, string What, IndicatorInfo[] Indicators, string Rules, string? GateReason);

public sealed record AttemptDraft(AttemptId Id, RunStamp Run, VerdictSource VerdictSource, Outcome Outcome, string EndReason,
                                  DateTime StartedUtc, DateTime EndedUtc, double SimStart, double SimEnd,
                                  IndicatorValue[] Indicators, JsonElement? Summary, RecordingRef? Recording,
                                  double? JoinedAtSimTime = null,   // ⭐ CE-4744 (§44 Q4, TDR-10): the sim time he joined a RUNNING course (null = from its start); the service copies it into the record
                                  string Input = "",
                                  string[]? Malfunctions = null);   // ⭐ CE-2515 C (drone §9.10 DC-5): the malfunction kinds that started on his drone in the run; the service copies it onto the record               // ⭐ CE-2514 (drone §9.8 DT4-5): how the run was flown — "gamepad" | "keyboard" | "" (unknown); the service copies it onto the record

public sealed record AreaProgress(string Area, int Level, Dictionary<string, double> Skills, double Proficiency, Readiness Readiness,
                                  DateTime? RehearsalOpensUtc, int RetrainingOwed);

public sealed record ProgressSnapshot(AreaProgress[] Areas);

public sealed record AttemptPreview(ProgressSnapshot Before, ProgressSnapshot After, int? NewLevel, StepRef[] Unlocked, OfferRecommendation[] Next);

public readonly record struct SeriesPoint(DateTime Utc, double Value);

public readonly record struct AttemptPoint(DateTime Utc, double Value, double Score, Outcome Outcome);

public readonly record struct LevelPoint(DateTime Utc, int Level);

public sealed record ProgressHistory(Dictionary<string, SeriesPoint[]> Skills, Dictionary<string, AttemptPoint[]> Indicators, LevelPoint[] Levels);

// ───────────────────────────── the check-in (stations §10, §18) ─────────────────────────────

public enum CheckInMode { SelfTraining, InstructorLed }

/// <summary>§10.1 / §10.3 / §18.1. <c>Trainee</c> is the military id; <c>Pin</c> only from the station's own screen (checked, never stored or echoed).
/// ⭐ CE-4737 (stations §23 LK-1) — <see cref="Links"/>: pairs of replica ids of THIS request's <c>Replicas</c> whose devices are linked from their first frame (null = none).</summary>
public sealed record CheckInRequest(string RequestId, string Station, string Trainee, string? Position, string[] Replicas, JsonElement? Params,
                                    CheckInMode Mode, string? Pin = null, string? Spawn = null, string? Role = null,
                                    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string[][]? Links = null,
                                    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] ControlPick[]? Controls = null);

/// <summary>⭐ CE-2522 (stations §24 PK-1a) — which scenario drone the station replica <see cref="Replica"/> commands: <see cref="Entity"/> = the drone's network id from the LIVE world (never authored, S8).
/// A replica of the request appears at most once; none named = the deploy pairs the scenario's only drone, if there is exactly one.</summary>
public sealed record ControlPick(string Replica, long Entity);

/// <summary>"seen": the station's tracker sees the replica; a virtual one is always seen (E-28).</summary>
/// <summary>⭐ CE-3510 (training §22 RW-3) — <see cref="Weapon"/>: the carried weapon TKB type the replica stands for (null = none) — the station's deploy entry carries it.</summary>
public sealed record ReplicaInfo(string Id, string Kind, long DeviceType, JsonElement? Driver, JsonElement? Calibration, JsonElement? Params, bool Seen, bool Lost = false,
                                 [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] long? Weapon = null);

/// <summary>A cabin position (§18): its name, the seat station id, the vehicle seat it operates, its hardware and whether that hardware is seen.</summary>
public sealed record PositionInfo(string Name, long SeatStation, string VehicleSeat, string Hardware, bool Seen);

/// <summary>The answer to a check-in, to <c>WaitCheckInAsync</c> (§10.4) and to the server's <c>ValidateCheckInAsync</c>. State: "ready" | "queued".</summary>
public sealed record CheckInInfo(string RequestId, string CheckIn, string SessionId, string Station, TraineeInfo Trainee, ReplicaInfo[] Replicas,
                                 PositionInfo? Position, CheckInMode Mode, string State, DateTime CheckedInUtc,
                                 [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string[][]? Links = null,
                                 [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] ControlPick[]? Controls = null);

/// <summary>The attempt a check-out closed (E-29): only when he left a running scope.</summary>
public sealed record ClosedAttempt(string Id, Outcome Outcome, string Reason);

public sealed record CheckOutResult(string CheckIn, DateTime CheckedOutUtc, string[] Released, ClosedAttempt? Attempt);
