using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Testing;

public sealed record FakeTrainee(string MilitaryId, string Key, string DisplayName, string Unit, string Pin);
public sealed record FakeStation(string Id, bool Active = true);
public sealed record FakeReplica(string Id, string Kind, long DeviceType, bool Active = true);
public sealed record FakeSeed(FakeTrainee[] Trainees, FakeStation[] Stations, FakeReplica[] Replicas);

/// <summary>
/// §21 SC-5 — an in-memory <see cref="ITrainingService"/> that BEHAVES like the real one (backend's rails need a service, not a mock per test): seeded,
/// lock-protected, deterministic (ids from counters <c>ci-0001</c> / <c>s-0001</c>, time from the injected clock), every call but
/// <see cref="WaitCheckInAsync"/> already completed. <see cref="Calls"/> records what the server asked.
/// </summary>
public sealed class FakeTrainingService : ITrainingService
{
    private sealed class OpenCheckIn
    {
        public required CheckInInfo Info; public bool Closed; public long Seq; public DateTime ClosedUtc;
        public required string TraineeKey; public required string TraineeName;
    }

    private sealed record Waiter(string Station, long AfterSeq, TaskCompletionSource<Result<CheckInInfo>> Tcs);
    private long _checkInSeq;

    private readonly object _gate = new();
    private readonly ITrainingClock _clock;
    private readonly Dictionary<string, FakeTrainee> _trainees;
    private readonly Dictionary<string, FakeStation> _stations;
    private readonly Dictionary<string, FakeReplica> _replicas;
    private readonly List<OpenCheckIn> _checkIns = new();
    private readonly Dictionary<string, Result<CheckInInfo>> _byRequest = new();
    private readonly Dictionary<string, FakeTrainee> _sessions = new();           // session id → trainee
    private readonly Dictionary<string, (string Trainee, bool Recorded)> _attempts = new();
    private readonly List<Waiter> _waiters = new();
    private readonly List<string> _calls = new();
    private int _ci, _s;

    public FakeTrainingService(ITrainingClock clock, FakeSeed seed)
    {
        _clock = clock;
        _trainees = seed.Trainees.ToDictionary(t => t.MilitaryId);
        _stations = seed.Stations.ToDictionary(s => s.Id);
        _replicas = seed.Replicas.ToDictionary(r => r.Id);
    }

    /// <summary>One line per call, in order (<c>ValidateCheckIn ci-0001 @lane-3</c>) — a snapshot.</summary>
    public IReadOnlyList<string> Calls { get { lock (_gate) return _calls.ToArray(); } }

    private static Task<Result<T>> Done<T>(Result<T> r) => Task.FromResult(r);
    private static Task<Result<T>> Fail<T>(RefusalCode c, string m) => Task.FromResult(Result<T>.Fail(c, m));
    private static string N(int v, string prefix) => prefix + v.ToString("0000", CultureInfo.InvariantCulture);
    private bool Log(string line) { _calls.Add(line); return true; }

    private Result<FakeTrainee> Who(SessionToken s) =>
        _sessions.TryGetValue(s.Value, out var t) ? Result<FakeTrainee>.Success(t) : Result<FakeTrainee>.Fail(RefusalCode.SessionExpired, "Your session is not open.");

    private static TraineeInfo Info(FakeTrainee t) => new(t.Key, t.MilitaryId, t.DisplayName, t.Unit);

    // ───────────────────────────── session ─────────────────────────────

    public Task<Result<Session>> LogInAsync(string militaryId, string pin, string station, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"LogIn {militaryId} @{station}");
            if (!_stations.ContainsKey(station)) return Fail<Session>(RefusalCode.UnknownStation, $"Station '{station}' is unknown.");
            if (!_trainees.TryGetValue(militaryId, out var t) || t.Pin != pin) return Fail<Session>(RefusalCode.WrongPin, "Wrong military id or PIN.");
            if (_checkIns.Any(c => !c.Closed && c.TraineeKey == t.Key && c.Info.Station != station))
                return Fail<Session>(RefusalCode.SessionElsewhere, "You are already checked in at another station.");
            string id = N(++_s, "s-");
            _sessions[id] = t;
            return Done(Result<Session>.Success(new Session(new SessionToken(id), Info(t), Array.Empty<string>())));
        }
    }

    public Task<Result<bool>> LogOutAsync(SessionToken s, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"LogOut {s.Value}");
            return _sessions.Remove(s.Value) ? Done(Result<bool>.Success(true)) : Fail<bool>(RefusalCode.SessionExpired, "Your session is not open.");
        }
    }

    // ───────────────────────────── minimal fixed answers ─────────────────────────────

    private Task<Result<T>> WithSession<T>(string line, SessionToken s, Func<T> answer)
    {
        lock (_gate)
        {
            Log(line);
            var w = Who(s);
            return w.Ok ? Done(Result<T>.Success(answer())) : Done(Result<T>.Fail(w.Refusal!));
        }
    }

    private static readonly ProgressSnapshot Empty = new(Array.Empty<AreaProgress>());

    public Task<Result<AreaOverview[]>> GetAreasAsync(SessionToken s, CancellationToken ct = default) =>
        WithSession($"GetAreas {s.Value}", s, () => Array.Empty<AreaOverview>());

    public Task<Result<Offer>> GetOfferAsync(SessionToken s, string area, CancellationToken ct = default) =>
        WithSession($"GetOffer {s.Value} {area}", s, () => new Offer(Array.Empty<OfferStep>(), Array.Empty<OfferRecommendation>(), false));

    public Task<Result<Briefing>> GetBriefingAsync(SessionToken s, StepRef step, CancellationToken ct = default) =>
        WithSession($"GetBriefing {s.Value} {step.Step}", s, () => new Briefing(step, new ScenarioRunStamp("", new ContentRef("", 0, "")), step.Step, "",
                                                                                 Array.Empty<IndicatorInfo>(), "", null));

    public Task<Result<AttemptPreview>> PreviewAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default) =>
        WithSession($"Preview {s.Value} {draft.Id.Value}", s, () => new AttemptPreview(Empty, Empty, null, Array.Empty<StepRef>(), Array.Empty<OfferRecommendation>()));

    public Task<Result<ProgressSnapshot>> GetProgressAsync(SessionToken s, CancellationToken ct = default) =>
        WithSession($"GetProgress {s.Value}", s, () => Empty);

    public Task<Result<ProgressHistory>> GetHistoryAsync(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default) =>
        WithSession($"GetHistory {s.Value} {area}", s, () => new ProgressHistory(new(), new(), Array.Empty<LevelPoint>()));

    // ───────────────────────────── attempts ─────────────────────────────

    public Task<Result<AttemptId>> StartAttemptAsync(SessionToken s, StepRef step, RunStamp run, AttemptId id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"StartAttempt {s.Value} {step.Step} {id.Value}");
            var w = Who(s);
            if (!w.Ok) return Done(Result<AttemptId>.Fail(w.Refusal!));
            if (string.IsNullOrEmpty(id.Value)) return Fail<AttemptId>(RefusalCode.InvalidInput, "An attempt id is required.");
            _attempts.TryAdd(id.Value, (w.Value!.Key, false));   // a known id answers the existing attempt (TDR-12)
            return Done(Result<AttemptId>.Success(id));
        }
    }

    public Task<Result<ProgressSnapshot>> RecordAttemptAsync(SessionToken s, AttemptDraft draft, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"RecordAttempt {s.Value} {draft.Id.Value}");
            var w = Who(s);
            if (!w.Ok) return Done(Result<ProgressSnapshot>.Fail(w.Refusal!));
            _attempts[draft.Id.Value] = (w.Value!.Key, true);
            return Done(Result<ProgressSnapshot>.Success(Empty));
        }
    }

    // ───────────────────────────── check-in ─────────────────────────────

    public Task<Result<CheckInInfo>> CheckInAsync(CheckInRequest r, CancellationToken ct = default)
    {
        List<Waiter>? wake = null; Result<CheckInInfo> answer;
        lock (_gate)
        {
            Log($"CheckIn {r.RequestId} @{r.Station}");
            if (_byRequest.TryGetValue(r.RequestId, out var again)) return Done(again);   // E-27: the same answer, never a second check-in

            answer = Decide(r);
            if (answer.Ok)
            {
                _byRequest[r.RequestId] = answer;
                long seq = _checkIns.First(c => c.Info.CheckIn == answer.Value!.CheckIn).Seq;
                wake = _waiters.Where(x => x.Station == r.Station && x.AfterSeq < seq && !x.Tcs.Task.IsCompleted).ToList();
            }
        }
        if (wake is not null) foreach (var w in wake) w.Tcs.TrySetResult(answer);
        return Done(answer);
    }

    private Result<CheckInInfo> Decide(CheckInRequest r)
    {
        static Result<CheckInInfo> No(RefusalCode c, string m) => Result<CheckInInfo>.Fail(c, m);
        if (!_stations.TryGetValue(r.Station, out var st)) return No(RefusalCode.UnknownStation, $"Station '{r.Station}' is unknown.");
        if (!st.Active) return No(RefusalCode.StationInactive, $"Station '{r.Station}' is out of service.");
        if (!_trainees.TryGetValue(r.Trainee, out var t)) return No(RefusalCode.UnknownTrainee, $"No trainee has the military id '{r.Trainee}'.");
        if (r.Pin is not null && r.Pin != t.Pin) return No(RefusalCode.WrongPin, "Wrong PIN.");

        var mine = _checkIns.FirstOrDefault(c => !c.Closed && c.TraineeKey == t.Key);
        if (mine is not null)
            return mine.Info.Station == r.Station ? Result<CheckInInfo>.Success(mine.Info)
                : No(RefusalCode.SessionElsewhere, $"{t.DisplayName} is already checked in at {mine.Info.Station}.");

        if (r.Position is not null)
        {
            var holder = _checkIns.FirstOrDefault(c => !c.Closed && c.Info.Station == r.Station && c.Info.Position?.Name == r.Position);
            if (holder is not null)
                return No(RefusalCode.PositionTaken, $"The {r.Position} position of {r.Station} is taken by {holder.TraineeName} since {holder.Info.CheckedInUtc.ToString("HH:mm", CultureInfo.InvariantCulture)}.");
        }

        var infos = new List<ReplicaInfo>();
        foreach (string id in r.Replicas ?? Array.Empty<string>())
        {
            if (!_replicas.TryGetValue(id, out var rep)) return No(RefusalCode.UnknownReplica, $"Replica '{id}' is unknown.");
            if (!rep.Active) return No(RefusalCode.ReplicaInactive, $"Replica {id} is out of service.");
            var holder = _checkIns.FirstOrDefault(c => !c.Closed && c.Info.Replicas.Any(x => x.Id == id));
            if (holder is not null)
                return No(RefusalCode.ReplicaBusy, $"{rep.Kind} replica {id} is held by {holder.TraineeName} at {holder.Info.Station} since {holder.Info.CheckedInUtc.ToString("HH:mm", CultureInfo.InvariantCulture)}.");
            infos.Add(new ReplicaInfo(id, rep.Kind, rep.DeviceType, null, null, null, true));
        }

        string ci = N(++_ci, "ci-"), session = N(++_s, "s-");
        _sessions[session] = t;
        var pos = r.Position is null ? null : new PositionInfo(r.Position, 0, r.Position, "", true);
        var info = new CheckInInfo(r.RequestId, ci, session, r.Station, Info(t), infos.ToArray(), pos, r.Mode, "ready", _clock.UtcNow);
        _checkIns.Add(new OpenCheckIn { Seq = ++_checkInSeq, Info = info, TraineeKey = t.Key, TraineeName = t.DisplayName });
        return Result<CheckInInfo>.Success(info);
    }

    public Task<Result<CheckInInfo>> WaitCheckInAsync(string station, string? after = null, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log(after is null ? $"WaitCheckIn @{station}" : $"WaitCheckIn @{station} after {after}");
            if (!_stations.ContainsKey(station)) return Fail<CheckInInfo>(RefusalCode.UnknownStation, $"Station '{station}' is unknown.");
            long afterSeq = after is null ? 0 : _checkIns.FirstOrDefault(c => c.Info.CheckIn == after)?.Seq ?? 0;
            var ready = _checkIns.FirstOrDefault(c => !c.Closed && c.Info.Station == station && c.Seq > afterSeq);
            if (ready is not null) return Done(Result<CheckInInfo>.Success(ready.Info));

            var tcs = new TaskCompletionSource<Result<CheckInInfo>>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiters.RemoveAll(w => w.Tcs.Task.IsCompleted);
            _waiters.Add(new Waiter(station, afterSeq, tcs));
            if (ct.CanBeCanceled) ct.Register(() => tcs.TrySetCanceled(ct));
            return tcs.Task;
        }
    }

    public Task<Result<CheckOutResult>> CheckOutAsync(string checkIn, string reason, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"CheckOut {checkIn} {reason}");
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return Fail<CheckOutResult>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (c.Closed) return Fail<CheckOutResult>(RefusalCode.CheckedOut, $"{checkIn} is already checked out.");
            var closed = Close(c);
            return Done(Result<CheckOutResult>.Success(new CheckOutResult(checkIn, c.ClosedUtc, c.Info.Replicas.Select(x => x.Id).ToArray(), closed)));
        }
    }

    public Task<Result<CheckInInfo>> ValidateCheckInAsync(string checkIn, string station, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"ValidateCheckIn {checkIn} @{station}");
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return Fail<CheckInInfo>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (c.Closed) return Fail<CheckInInfo>(RefusalCode.CheckedOut, $"{checkIn} has been checked out.");
            if (c.Info.Station != station) return Fail<CheckInInfo>(RefusalCode.CheckInElsewhere, $"{checkIn} is checked in at {c.Info.Station}, not {station}.");
            return Done(Result<CheckInInfo>.Success(c.Info));
        }
    }

    public Task<Result<bool>> ReportReplicaAsync(string checkIn, string replicaId, bool lost, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"ReportReplica {checkIn} {replicaId} {(lost ? "lost" : "back")}");
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return Fail<bool>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (c.Closed) return Fail<bool>(RefusalCode.CheckedOut, $"{checkIn} has been checked out.");
            if (c.Info.Replicas.All(r => r.Id != replicaId)) return Fail<bool>(RefusalCode.UnknownReplica, $"{checkIn} does not hold replica '{replicaId}'.");
            c.Info = c.Info with { Replicas = c.Info.Replicas.Select(r => r.Id == replicaId ? r with { Lost = lost } : r).ToArray() };
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<bool>> ReportDepartureAsync(string checkIn, string reason, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"ReportDeparture {checkIn} {reason}");
            var c = _checkIns.FirstOrDefault(x => x.Info.CheckIn == checkIn);
            if (c is null) return Fail<bool>(RefusalCode.NotCheckedIn, $"There is no check-in '{checkIn}'.");
            if (!c.Closed) Close(c);
            return Done(Result<bool>.Success(true));
        }
    }

    /// <summary>Frees the replicas (they are held only by open check-ins) and closes the attempts the trainee started and never recorded (E-29).</summary>
    private ClosedAttempt? Close(OpenCheckIn c)
    {
        c.Closed = true; c.ClosedUtc = _clock.UtcNow;
        ClosedAttempt? closed = null;
        foreach (var key in _attempts.Where(a => a.Value.Trainee == c.TraineeKey && !a.Value.Recorded).Select(a => a.Key).ToList())
        {
            _attempts[key] = (c.TraineeKey, true);
            closed ??= new ClosedAttempt(key, Outcome.Aborted, "left the lane");
        }
        return closed;
    }
}
