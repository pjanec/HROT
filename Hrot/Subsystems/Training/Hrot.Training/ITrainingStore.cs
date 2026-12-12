using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// The records of the NAS <c>training/</c> tree (§2, DESIGN_Training_Data_And_Rules §19). Every mutable put names the version it read (0 = create) and
/// returns the NEW version, or <see cref="RefusalCode.StaleWrite"/> with nothing written. Attempts and events are append-only. No member returns a
/// salt or a hash: the secret has only <see cref="SetSecret"/> / <see cref="VerifySecret"/>.
/// </summary>
public interface ITrainingStore
{
    // definitions
    Result<AreasRecord> Areas();
    Result<int> PutAreas(AreasRecord areas);                       // seeded definitions: replaced whole, no version
    Result<PlanRecord> Plan(string id);
    PlanRecord[] Plans();
    Result<int> PutPlan(PlanRecord plan, int expectedVersion);
    // ⭐ CE-3567 (§50 PE-3 / PE-6) — a plan's DRAFT (plans/drafts/<id>.json: versioned like PutPlan, its own concurrency version; never read by a station) and the release's INSTALLED copy (plans/installed/<id>.json: read-only here)
    Result<PlanRecord> Draft(string id);
    PlanRecord[] Drafts();
    Result<int> PutDraft(PlanRecord draft, int expectedVersion);
    Result<bool> DeleteDraft(string id);
    /// <summary>When the draft was last written (UTC); null = no draft.</summary>
    DateTime? DraftSavedUtc(string id);
    Result<PlanRecord> Installed(string id);

    // people
    Result<TraineeRecord> Trainee(string key);
    TraineeRecord[] Trainees(bool includeDeleted);
    Result<int> PutTrainee(TraineeRecord trainee, int expectedVersion);
    Result<int> MarkDeleted(string key, string by, int expectedVersion);
    Result<int> Restore(string key, string by, int expectedVersion);
    Result<InstructorRecord> Instructor(string login);
    InstructorRecord[] Instructors();
    Result<int> PutInstructor(InstructorRecord instructor, int expectedVersion);

    // secrets — subject is "trainee:<key>" or "instructor:<login>"
    Result<int> SetSecret(string subject, string pin, int expectedVersion);
    bool VerifySecret(string subject, string pin);
    Result<LockoutState> Lockout(string subject);
    Result<int> PutLockout(string subject, LockoutState state);   // state.Version is the expected version

    // history — append-only
    Result<int> AppendAttempt(AttemptRecord attempt);
    Result<AttemptRecord[]> Attempts(string traineeKey);
    Result<int> AppendEvent(ProgressEventRecord evt);
    Result<ProgressEventRecord[]> Events(string traineeKey);
    /// <summary>⭐ CE-3567 PE-15 — every event of every subject (the trainees' and the plan events of key <c>-</c>), oldest first: the Audit page's source.</summary>
    Result<ProgressEventRecord[]> AllEvents();

    // the rebuildable cache
    Result<ProgressCacheRecord> Progress(string traineeKey);
    Result<int> PutProgress(ProgressCacheRecord progress, int expectedVersion);
}
