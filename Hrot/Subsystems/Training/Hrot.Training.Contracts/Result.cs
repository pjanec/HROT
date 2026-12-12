namespace Hrot.Training.Contracts;

/// <summary>An expected refusal is a VALUE (the sentence the screen shows), never an exception (§12 A-1). An exception means a bug.</summary>
public readonly record struct Result<T>(T? Value, Refusal? Refusal)
{
    public bool Ok => Refusal is null;
    public static Result<T> Success(T value) => new(value, null);
    public static Result<T> Fail(RefusalCode code, string message) => new(default, new Refusal(code, message));
    public static Result<T> Fail(Refusal refusal) => new(default, refusal);
}

/// <summary>Why a call was refused. <c>Message</c> is the sentence the screen shows.</summary>
public sealed record Refusal(RefusalCode Code, string Message);

public enum RefusalCode
{
    WrongPin, LockedOut, SessionElsewhere, SessionExpired, StepLocked, RehearsalGated, UnknownStep,
    ScenarioChanged, Unavailable,
    // §19 (the store)
    StaleWrite, NotFound, AlreadyExists, Deleted,
    /// <summary>A key / login / id / PIN that is not acceptable (a path escape, a short PIN) — refused before any IO.</summary>
    InvalidInput,
    // §21 SC-4 — the check-in refusals
    NotCheckedIn, CheckInElsewhere, CheckedOut, ReplicaBusy, ReplicaInactive, ReplicaNotSeen, UnknownStation, StationInactive,
    PositionTaken, UnknownPosition, PositionHardwareNotSeen, CabinFull,
    // §10.2 — named by the request itself, added beyond SC-4 for the fake
    UnknownTrainee, UnknownReplica, TraineeInactive,
    /// <summary>⭐ CE-4727 MR-3 — the plan is GUIDED: the station offers only its first recommendation (R-4); the sentence names it.</summary>
    Guided,
    /// <summary>⭐ CE-4753 IA-2 — the trainee or unit is outside the instructor's units (an Admin has none outside).</summary>
    OutOfScope,
    /// <summary>⭐ CE-4775 (§17 HC-3) — a SCENARIO check-in arrived after the exercise ENDED: nothing is left to run him in, so the station flow does not spawn him
    /// (no debrief of nothing) and checks him out with this refusal's sentence. ⛔ Never the episode path (E-68): an episode check-in spans every episode on its site.</summary>
    ExerciseEnded,
    /// <summary>⭐ CE-3567 PE-8 — the call needs the Admin role (a plan is created, saved, published, retired or discarded by an Admin only).</summary>
    NotAllowed,
}
