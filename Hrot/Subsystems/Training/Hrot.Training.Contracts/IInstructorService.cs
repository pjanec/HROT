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
}
