using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>
/// ⭐ §25 SP-1…SP-3 — a durable outbox in front of ANY <see cref="ITrainingService"/> (the embedded one today, the HTTP client at CE-4752): an attempt is written to
/// the spool BEFORE it is sent, so a crash or an outage loses nothing. <c>Unavailable</c> (or a transport exception) keeps it and answers <c>Unavailable</c>, which
/// the flow treats as "saved, will be sent" (A-3). Every other call is forwarded unchanged.
/// <para>Two cases are kept apart: the flow's OWN call (<see cref="RecordAttemptAsync"/>) — a refusal other than Unavailable removes the draft, the flow shows it
/// — and a RESEND (<see cref="Flush"/>) — a refusal other than Unavailable (e.g. <c>UnknownStep</c> after a service restart, SP-3) keeps the file, counts it in
/// <see cref="Pending"/> and lists it in <see cref="Stuck"/>: ⛔ never dropped silently.</para>
/// </summary>
public sealed class SpoolingTrainingService : ITrainingService
{
    private readonly ITrainingService _inner;
    private readonly AttemptSpool _spool;
    private readonly ITrainingClock _clock;
    private readonly SemaphoreSlim _order = new(1, 1);
    private readonly object _stuckGate = new();
    private readonly Dictionary<string, RefusalCode> _stuck = new(StringComparer.Ordinal);

    public SpoolingTrainingService(ITrainingService inner, string spoolFolder, ITrainingClock? clock = null)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _spool = new AttemptSpool(spoolFolder);
        _clock = clock ?? new SystemTrainingClock();
        Flush();   // SP-2: at construction — what an earlier run kept is sent now
    }

    /// <summary>Attempts still in the spool (kept for a later send, or stuck).</summary>
    public int Pending => _spool.Count;

    /// <summary>Spooled attempts whose last RESEND was refused with a code other than Unavailable (SP-3), with that code — what the debrief reports.</summary>
    public IReadOnlyDictionary<string, RefusalCode> Stuck { get { lock (_stuckGate) return new Dictionary<string, RefusalCode>(_stuck); } }

    public AttemptSpool Spool => _spool;

    /// <summary>Resends every spooled draft, oldest first, stopping at the first Unavailable. Blocks until done: call it off the frame.</summary>
    public void Flush() => Task.Run(() => FlushAsync()).GetAwaiter().GetResult();

    public async Task FlushAsync(CancellationToken ct = default)
    {
        await _order.WaitAsync(ct).ConfigureAwait(false);
        try { await FlushLockedAsync(ct).ConfigureAwait(false); }
        finally { _order.Release(); }
    }

    private async Task FlushLockedAsync(CancellationToken ct)
    {
        foreach (var e in _spool.All())
        {
            Result<ProgressSnapshot> r;
            try { r = await _inner.RecordAttemptAsync(new SessionToken(e.Session), e.Draft, ct).ConfigureAwait(false); }
            catch (Exception ex) when (ex is not OperationCanceledException) { return; }   // a transport failure: stop, keep everything
            if (r.Ok) { _spool.Remove(e.Draft.Id.Value); lock (_stuckGate) _stuck.Remove(e.Draft.Id.Value); }
            else if (r.Refusal!.Code == RefusalCode.Unavailable) return;                    // the service is still away: oldest first, so stop here
            else lock (_stuckGate) _stuck[e.Draft.Id.Value] = r.Refusal.Code;               // SP-3: kept, counted, reported
        }
    }

    public async Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default)
    {
        if (!AttemptSpool.IsSafeId(draft.Id.Value))
            return Result<ProgressSnapshot>.Fail(RefusalCode.InvalidInput, "That attempt id cannot be spooled.");
        await _order.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            await FlushLockedAsync(ct).ConfigureAwait(false);   // SP-2: what is older goes first
            _spool.Put(new SpoolEntry(s.Value ?? "", draft, _clock.UtcNow));   // SP-1: durable BEFORE it is sent
            Result<ProgressSnapshot> r;
            try { r = await _inner.RecordAttemptAsync(s, draft, ct).ConfigureAwait(false); }
            catch (Exception ex) when (ex is not OperationCanceledException) { return Saved(); }
            if (!r.Ok && r.Refusal!.Code == RefusalCode.Unavailable) return Saved();
            _spool.Remove(draft.Id.Value);                       // Ok, or a refusal the flow shows: the draft is not kept
            lock (_stuckGate) _stuck.Remove(draft.Id.Value);
            return r;
        }
        finally { _order.Release(); }
    }

    private static Result<ProgressSnapshot> Saved() =>
        Result<ProgressSnapshot>.Fail(RefusalCode.Unavailable, "Saved on this station; it will be sent when the training service is back.");

    // ───────────────────────────── everything else, unchanged ─────────────────────────────

    public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default) => _inner.LogInAsync(militaryId, pin, station, ct);
    public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default) => _inner.LogOutAsync(s, ct);
    public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) => _inner.GetAreasAsync(s, ct);
    public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) => _inner.GetOfferAsync(s, area, ct);
    public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) => _inner.GetBriefingAsync(s, step, ct);
    public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default) => _inner.StartAttemptAsync(s, step, run, id, ct);
    public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) => _inner.PreviewAsync(s, draft, ct);
    public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) => _inner.GetProgressAsync(s, ct);
    public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        _inner.GetHistoryAsync(s, area, fromUtc, toUtc, grain, ct);
    public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default) => _inner.CheckInAsync(request, ct);
    public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default) => _inner.WaitCheckInAsync(station, after, ct);
    public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default) => _inner.CheckOutAsync(checkIn, reason, ct);
    public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default) => _inner.ValidateCheckInAsync(checkIn, station, ct);
    public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default) => _inner.ReportDepartureAsync(checkIn, reason, ct);
    public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default) => _inner.ReportReplicaAsync(checkIn, replicaId, lost, ct);
}
