using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// §23 SV-1 — forwards each call to the ONE <see cref="TrainingService"/> it owns, on the thread pool: the station's frame never runs store IO (§12 A-2).
/// </summary>
public sealed class EmbeddedTrainingService : ITrainingService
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
}
