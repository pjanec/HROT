namespace Hrot.Training.Contracts;

/// <summary>
/// ⭐ CE-4753 part A (DESIGN_Training_Data_And_Rules §36 IA-1…IA-7) — the INSTRUCTOR half of the service: the web app's calls, a SECOND contract implemented by the same
/// <c>TrainingService</c> (and its embedded, fake and HTTP faces). Every read is SCOPED (an <c>Instructor</c> sees the trainees of his units, an <c>Admin</c> all —
/// <see cref="RefusalCode.OutOfScope"/> otherwise) and every write appends an event <c>By = "instructor:&lt;login&gt;"</c> (T-57). Refusals are values (Result), as on the station.
/// </summary>
public interface IInstructorService
{
    Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default);
    Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default);

    /// <summary>W1 — the unit in <paramref name="area"/> (empty = the first area).</summary>
    Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default);
    /// <summary>W2.</summary>
    Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default);
    /// <summary>The charts of W2 — the SAME series the trainee's station draws (<c>GetHistoryAsync</c>).</summary>
    Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default);

    /// <summary>W3 — a new trainee (<see cref="TraineeRules"/>); version 0 plus a <c>created</c> event. He has no PIN until <see cref="ResetPinAsync"/>.</summary>
    Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee trainee, CancellationToken ct = default);
    /// <summary>W3 — a fresh 6-digit PIN (a CSPRNG, through <c>SetSecret</c>); returned ONCE.</summary>
    Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default);
    /// <summary>W3 — an instructor's release of <paramref name="level"/> in <paramref name="area"/> (a <c>release</c> event; the reason is required).</summary>
    Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default);
    /// <summary>W3 — assign (<paramref name="on"/>) or unassign a plan: <c>trainee.plans</c> through <c>PutTrainee</c> plus a <c>planAssign</c> / <c>planUnassign</c> event.</summary>
    Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default);

    /// <summary>W4 — a step's statistics over the trainees in scope in <c>[fromUtc, toUtc]</c>.</summary>
    Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);
    /// <summary>The trainee's events (release, levelSet, pinReset, planAssign …), oldest first.</summary>
    Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default);

    // ⭐ CE-3567 (§50 PE-2) — plans maintained in the web app. Reads: any signed-in instructor. Writes: an Admin only (PE-8, <see cref="RefusalCode.NotAllowed"/>).

    /// <summary>W5 — every plan (retired ones only when asked); each row carries the check's counts.</summary>
    Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default);
    /// <summary>W6 — one plan: published, draft, problems, step use.</summary>
    Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default);
    /// <summary>W5 — an EMPTY draft (nothing a trainee sees, PE-3); the id is fixed once created.</summary>
    Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default);
    /// <summary>W6 — save the draft (a versioned put: <c>StaleWrite</c> when another Admin saved since <paramref name="expectedDraftVersion"/>; 0 = no draft yet).</summary>
    Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default);
    /// <summary>W6 — check the draft (any error refuses, nothing written), then make it the next published version and delete the draft. <paramref name="expectedVersion"/> is the published version read (0 = none).</summary>
    Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default);
    /// <summary>W6 — delete the draft; the published plan is untouched.</summary>
    Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default);
    /// <summary>PE-11 — retire (<paramref name="on"/>) or un-retire: published as the next version with <c>Retired</c> set.</summary>
    Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default);
    /// <summary>PE-6 — load the release's installed copy as the DRAFT (reviewed, then published like any edit).</summary>
    Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default);
    /// <summary>W7 — the training content the picker lists (PE-5).</summary>
    Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default);
    /// <summary>W9 / PE-14 — open one STEP of a plan for a trainee: a <c>release</c> event <c>{plan, step, reason}</c> (the reason is required; scoped). A release never lifts a rehearsal cool-down (§5.4).</summary>
    Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default);
    /// <summary>W10 / PE-15 — the events in <c>[fromUtc, toUtc]</c> (newest first), optionally of one <paramref name="kind"/> and one <paramref name="by"/>: the trainee events within scope and every plan event.</summary>
    Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default);
}
