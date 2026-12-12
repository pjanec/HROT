using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// §23 SV-1 — forwards each call to the ONE <see cref="TrainingService"/> it owns, on the thread pool: the station's frame never runs store IO (§12 A-2).
/// </summary>
public sealed class EmbeddedTrainingService : ITrainingService, IInstructorService
{
    private readonly TrainingService _core;

    public EmbeddedTrainingService(TrainingService core) => _core = core ?? throw new ArgumentNullException(nameof(core));

    public TrainingService Core => _core;

    public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) =>
        Task.Run(() => _core.LogIn(militaryId, pin, station), ct);
    public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => Task.Run(() => _core.LogOut(s), ct);
    public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => Task.Run(() => _core.GetAreas(s), ct);
    public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => Task.Run(() => _core.GetOffer(s, area), ct);
    public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => Task.Run(() => _core.GetBriefing(s, step), ct);
    public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) =>
        Task.Run(() => _core.StartAttempt(s, step, run, id), ct);
    public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => Task.Run(() => _core.Preview(s, draft), ct);
    public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) =>
        Task.Run(() => _core.RecordAttempt(s, draft), ct);
    public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => Task.Run(() => _core.GetProgress(s), ct);
    public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        Task.Run(() => _core.GetHistory(s, area, fromUtc, toUtc, grain), ct);
    public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) => Task.Run(() => _core.CheckIn(request), ct);
    public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => Task.Run(() => _core.WaitCheckIn(station, after, ct), ct);
    public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) => Task.Run(() => _core.CheckOut(checkIn, reason), ct);
    public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) =>
        Task.Run(() => _core.ValidateCheckIn(checkIn, station), ct);
    public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) =>
        Task.Run(() => _core.ReportDeparture(checkIn, reason), ct);
    public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) =>
        Task.Run(() => _core.ReportReplica(checkIn, replicaId, lost), ct);

    // ⭐ CE-4753 part A (§36) — the instructor face: each call on the thread pool, as the station's
    public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default) => Task.Run(() => _core.LogInInstructor(login, password), ct);
    public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default) => Task.Run(() => _core.LogOutInstructor(s), ct);
    public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default) => Task.Run(() => _core.GetUnit(s, unit, area), ct);
    public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default) => Task.Run(() => _core.GetTrainee(s, key), ct);
    public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        Task.Run(() => _core.GetTraineeHistory(s, key, area, fromUtc, toUtc, grain), ct);
    public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee trainee, CancellationToken ct = default) => Task.Run(() => _core.CreateTrainee(s, trainee), ct);
    public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default) => Task.Run(() => _core.ResetPin(s, key), ct);
    public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default) => Task.Run(() => _core.ReleaseLevel(s, key, area, level, reason), ct);
    public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default) => Task.Run(() => _core.AssignPlan(s, key, plan, on), ct);
    public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) => Task.Run(() => _core.GetScenarioStats(s, plan, step, fromUtc, toUtc), ct);
    public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default) => Task.Run(() => _core.GetEvents(s, key), ct);

    // ⭐ CE-3567 (§50) — the plans half
    public Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default) => Task.Run(() => _core.ListPlans(s, includeRetired), ct);
    public Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default) => Task.Run(() => _core.GetPlan(s, id), ct);
    public Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default) => Task.Run(() => _core.CreatePlan(s, id, name), ct);
    public Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default) => Task.Run(() => _core.SaveDraft(s, draft, expectedDraftVersion), ct);
    public Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default) => Task.Run(() => _core.PublishPlan(s, id, expectedVersion), ct);
    public Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default) => Task.Run(() => _core.DiscardDraft(s, id), ct);
    public Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default) => Task.Run(() => _core.RetirePlan(s, id, on), ct);
    public Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default) => Task.Run(() => _core.TakeInstalled(s, id), ct);
    public Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default) => Task.Run(() => _core.ListContent(s), ct);
    public Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default) => Task.Run(() => _core.ReleaseStep(s, key, plan, step, reason), ct);
    public Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default) => Task.Run(() => _core.ListEvents(s, fromUtc, toUtc, kind, by), ct);
}
