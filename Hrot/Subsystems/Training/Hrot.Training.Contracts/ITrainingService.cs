namespace Hrot.Training.Contracts;

/// <summary>
/// DESIGN_Training_Data_And_Rules §12 + §21: the one contract of the training service. Every call is <c>Task&lt;Result&lt;T&gt;&gt;</c> and takes a
/// <c>CancellationToken</c>: an expected refusal is a VALUE (the sentence to show), an exception is a bug. Implemented by the embedded service (CE-4720)
/// and by <c>Hrot.Training.Testing.FakeTrainingService</c>.
/// </summary>
public interface ITrainingService
{
    // session
    Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default);
    /// <summary>§12 had a bare <c>Task</c>; <c>Result&lt;bool&gt;</c> keeps every call uniform (true = the session ended; SessionExpired when it was not open).</summary>
    Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default);

    // choosing and briefing
    Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default);
    Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default);
    Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default);

    // one attempt — the station mints the id; a repeat of a known id answers the existing attempt (TDR-12)
    Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default);
    Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default);
    Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default);

    // progress
    Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default);
    Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default);

    // check-in (stations §10) — idempotent by RequestId (E-27)
    Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest request, CancellationToken ct = default);
    /// <summary>
    /// The station's long poll (§10.4) with a CURSOR: completes with the OLDEST check-in at <paramref name="station"/> that is still open (ready or playing) and was created AFTER the
    /// check-in <paramref name="after"/> (null, or an id the service does not know = the oldest open one). The service keeps NO delivered state: an answer the caller never received
    /// (a dropped connection) is returned again by the next wait with the same <paramref name="after"/>; the caller passes the id of the last check-in it SAW. Honours the token.
    /// </summary>
    Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default);
    Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default);

    // the deploy server's two questions (TST-8, TST-15)
    /// <summary>Open AND at that station ⇒ the info; else NotCheckedIn · CheckedOut · CheckInElsewhere.</summary>
    Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default);
    /// <summary>After <c>NodeDeparted</c>: closes the check-in and frees its replicas. Idempotent.</summary>
    Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default);
    /// <summary>⭐ FS-G6 FR-4 — the station's watcher reports replica <paramref name="replicaId"/> of check-in <paramref name="checkIn"/> LOST (its feed went silent) or back: the service records it on the check-in
    /// (<see cref="ReplicaInfo.Lost"/>). A replica the check-in does not hold ⇒ UnknownReplica; a closed check-in ⇒ CheckedOut; unknown ⇒ NotCheckedIn.</summary>
    Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default);
}
