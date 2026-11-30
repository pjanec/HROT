using Hrot.Training.Contracts;

namespace Hrot.Training.Hosting;

/// <summary>
/// ⭐ CE-4727 MR-2 — a switch BENEATH the spool: while <see cref="Offline"/> every call answers <see cref="RefusalCode.Unavailable"/> (what a station sees when the
/// training server is away), otherwise it forwards unchanged. A scenario's <c>training: {offline: true|false}</c> row flips it, so the spool's outbox (§25) is
/// proven by a real run. ⛔ Pass-through when off: one volatile read per call.
/// </summary>
public sealed class OfflineSwitch : ITrainingService
{
    private readonly ITrainingService _inner;
    private volatile bool _offline;

    public OfflineSwitch(ITrainingService inner) => _inner = inner ?? throw new ArgumentNullException(nameof(inner));

    /// <summary>True: the service is unreachable.</summary>
    public bool Offline { get => _offline; set => _offline = value; }

    private static Task<Result<T>> Down<T>() => Task.FromResult(Result<T>.Fail(RefusalCode.Unavailable, "The training service is offline."));

    public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) => _offline ? Down<Session>() : _inner.LogInAsync(militaryId, pin, station, ct);
    public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => _offline ? Down<bool>() : _inner.LogOutAsync(s, ct);
    public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => _offline ? Down<AreaOverview[]>() : _inner.GetAreasAsync(s, ct);
    public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => _offline ? Down<Offer>() : _inner.GetOfferAsync(s, area, ct);
    public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => _offline ? Down<Briefing>() : _inner.GetBriefingAsync(s, step, ct);
    public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) => _offline ? Down<AttemptId>() : _inner.StartAttemptAsync(s, step, run, id, ct);
    public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _offline ? Down<AttemptPreview>() : _inner.PreviewAsync(s, draft, ct);
    public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _offline ? Down<ProgressSnapshot>() : _inner.RecordAttemptAsync(s, draft, ct);
    public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => _offline ? Down<ProgressSnapshot>() : _inner.GetProgressAsync(s, ct);
    public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        _offline ? Down<ProgressHistory>() : _inner.GetHistoryAsync(s, area, fromUtc, toUtc, grain, ct);
    public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) => _offline ? Down<CheckInInfo>() : _inner.CheckInAsync(request, ct);
    public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => _offline ? Down<CheckInInfo>() : _inner.WaitCheckInAsync(station, after, ct);
    public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) => _offline ? Down<CheckOutResult>() : _inner.CheckOutAsync(checkIn, reason, ct);
    public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) => _offline ? Down<CheckInInfo>() : _inner.ValidateCheckInAsync(checkIn, station, ct);
    public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) => _offline ? Down<bool>() : _inner.ReportDepartureAsync(checkIn, reason, ct);
    public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) => _offline ? Down<bool>() : _inner.ReportReplicaAsync(checkIn, replicaId, lost, ct);
}
