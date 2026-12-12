using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Testing;

public sealed record FakeTrainee(string MilitaryId, string Key, string DisplayName, string Unit, string Pin);
public sealed record FakeStation(string Id, bool Active = true);
public sealed record FakeReplica(string Id, string Kind, long DeviceType, bool Active = true, long Weapon = 0);   // ⭐ CE-3510 — the carried weapon it stands for (0 = none)
public sealed record FakeInstructor(string Login, string Password, string Name, string Role, string[] Units);
public sealed record FakeSeed(FakeTrainee[] Trainees, FakeStation[] Stations, FakeReplica[] Replicas, FakeInstructor[]? Instructors = null);

/// <summary>
/// §21 SC-5 — an in-memory <see cref="ITrainingService"/> that BEHAVES like the real one (backend's rails need a service, not a mock per test): seeded,
/// lock-protected, deterministic (ids from counters <c>ci-0001</c> / <c>s-0001</c>, time from the injected clock), every call but
/// <see cref="WaitCheckInAsync"/> already completed. <see cref="Calls"/> records what the server asked.
/// </summary>
public sealed class FakeTrainingService : ITrainingService, IInstructorService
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
        _instructors = (seed.Instructors ?? Array.Empty<FakeInstructor>()).ToDictionary(i => i.Login);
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
            infos.Add(new ReplicaInfo(id, rep.Kind, rep.DeviceType, null, null, null, true, Weapon: rep.Weapon > 0 ? rep.Weapon : null));
        }

        string ci = N(++_ci, "ci-"), session = N(++_s, "s-");
        _sessions[session] = t;
        var pos = r.Position is null ? null : new PositionInfo(r.Position, 0, r.Position, "", true);
        var info = new CheckInInfo(r.RequestId, ci, session, r.Station, Info(t), infos.ToArray(), pos, r.Mode, "ready", _clock.UtcNow, r.Links is { Length: > 0 } ? r.Links : null, r.Controls is { Length: > 0 } ? r.Controls : null);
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

    // ═══════════ ⭐ CE-4753 part A (§36) — the instructor face: scope, events and PINs like the real one; no attempts, so every figure is the empty one ═══════════

    private readonly Dictionary<string, FakeInstructor> _instructors;
    private readonly Dictionary<string, FakeInstructor> _instructorSessions = new();
    private readonly Dictionary<string, List<ProgressEventRecord>> _events = new();
    private readonly Dictionary<string, List<string>> _plans = new();
    private int _i, _ev;

    private Result<FakeInstructor> Inst(InstructorSession s) =>
        _instructorSessions.TryGetValue(s.Token.Value ?? "", out var i) ? Result<FakeInstructor>.Success(i) : Result<FakeInstructor>.Fail(RefusalCode.SessionExpired, "Your session is not open.");

    private static bool InScope(FakeInstructor i, string unit) => string.Equals(i.Role, "admin", StringComparison.OrdinalIgnoreCase) || i.Units.Contains(unit);

    private Result<FakeTrainee> Scoped(FakeInstructor i, string key)
    {
        var t = _trainees.Values.FirstOrDefault(x => x.Key == key);
        if (t is null) return Result<FakeTrainee>.Fail(RefusalCode.NotFound, $"There is no trainee '{key}'.");
        return InScope(i, t.Unit) ? Result<FakeTrainee>.Success(t) : Result<FakeTrainee>.Fail(RefusalCode.OutOfScope, $"Trainee '{key}' is outside your units.");
    }

    private void AddEvent(FakeInstructor i, string key, string kind, object payload)
    {
        if (!_events.TryGetValue(key, out var list)) _events[key] = list = new List<ProgressEventRecord>();
        list.Add(new ProgressEventRecord { Id = N(++_ev, "ev-"), Trainee = key, Utc = _clock.UtcNow, By = "instructor:" + i.Login, Kind = kind, Payload = System.Text.Json.JsonSerializer.SerializeToElement(payload) });
    }

    public Task<Result<InstructorSession>> LogInInstructorAsync(string login, string password, CancellationToken ct = default)
    {
        lock (_gate)
        {
            Log($"LogInInstructor {login}");
            if (!_instructors.TryGetValue(login ?? "", out var i) || i.Password != password) return Fail<InstructorSession>(RefusalCode.WrongPin, "Wrong login or password.");
            string token = N(++_i, "i-");
            _instructorSessions[token] = i;
            return Done(Result<InstructorSession>.Success(new InstructorSession(new SessionToken(token), i.Login, i.Name, i.Role, i.Units)));
        }
    }

    public Task<Result<bool>> LogOutInstructorAsync(InstructorSession s, CancellationToken ct = default)
    {
        lock (_gate) return _instructorSessions.Remove(s.Token.Value ?? "") ? Done(Result<bool>.Success(true)) : Fail<bool>(RefusalCode.SessionExpired, "Your session is not open.");
    }

    public Task<Result<UnitOverview>> GetUnitAsync(InstructorSession s, string unit, string area, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<UnitOverview>(i.Refusal!.Code, i.Refusal.Message);
            if (!InScope(i.Value!, unit)) return Fail<UnitOverview>(RefusalCode.OutOfScope, $"Unit '{unit}' is outside your units.");
            var rows = _trainees.Values.Where(t => t.Unit == unit).OrderBy(t => t.DisplayName, StringComparer.Ordinal)
                .Select(t => new TraineeRow(t.Key, t.DisplayName, 0, 0, new double[8], null, TraineeFlag.None)).ToArray();
            return Done(Result<UnitOverview>.Success(new UnitOverview(unit, area ?? "", rows.Length == 0 ? new Dictionary<int, int>() : new Dictionary<int, int> { [0] = rows.Length }, 0, new double[4], rows)));
        }
    }

    public Task<Result<TraineePage>> GetTraineeAsync(InstructorSession s, string key, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<TraineePage>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<TraineePage>(t.Refusal!.Code, t.Refusal.Message);
            return Done(Result<TraineePage>.Success(new TraineePage(Info(t.Value!), new ProgressSnapshot(Array.Empty<AreaProgress>()), new Dictionary<string, string?>(), Array.Empty<AttemptRecord>())));
        }
    }

    public Task<Result<ProgressHistory>> GetTraineeHistoryAsync(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<ProgressHistory>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<ProgressHistory>(t.Refusal!.Code, t.Refusal.Message);
            return Done(Result<ProgressHistory>.Success(new ProgressHistory(new Dictionary<string, SeriesPoint[]>(), new Dictionary<string, AttemptPoint[]>(), Array.Empty<LevelPoint>())));
        }
    }

    public Task<Result<TraineeInfo>> CreateTraineeAsync(InstructorSession s, NewTrainee n, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<TraineeInfo>(i.Refusal!.Code, i.Refusal.Message);
            var problems = TraineeRules.Validate(n);
            if (problems.Length > 0) return Fail<TraineeInfo>(RefusalCode.InvalidInput, string.Join(" ", problems));
            if (!InScope(i.Value!, n.Unit)) return Fail<TraineeInfo>(RefusalCode.OutOfScope, $"Unit '{n.Unit}' is outside your units.");
            if (_trainees.ContainsKey(n.MilitaryId)) return Fail<TraineeInfo>(RefusalCode.AlreadyExists, $"A trainee with military id '{n.MilitaryId}' exists.");
            var t = new FakeTrainee(n.MilitaryId, n.MilitaryId.ToLowerInvariant(), string.Join(" ", new[] { n.FirstName, n.MiddleName, n.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))), n.Unit, "");
            _trainees[t.MilitaryId] = t;
            _plans[t.Key] = (n.Plans ?? Array.Empty<string>()).ToList();
            AddEvent(i.Value!, t.Key, "created", new { militaryId = n.MilitaryId, unit = n.Unit });
            return Done(Result<TraineeInfo>.Success(Info(t)));
        }
    }

    public Task<Result<string>> ResetPinAsync(InstructorSession s, string key, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<string>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<string>(t.Refusal!.Code, t.Refusal.Message);
            string pin = System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            _trainees[t.Value!.MilitaryId] = t.Value with { Pin = pin };
            AddEvent(i.Value!, key, "pinReset", new { });
            return Done(Result<string>.Success(pin));
        }
    }

    public Task<Result<bool>> ReleaseLevelAsync(InstructorSession s, string key, string area, int level, string reason, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<bool>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<bool>(t.Refusal!.Code, t.Refusal.Message);
            if (string.IsNullOrWhiteSpace(reason)) return Fail<bool>(RefusalCode.InvalidInput, "A reason is required to release a level.");
            AddEvent(i.Value!, key, "release", new { area, level, reason = reason.Trim() });
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<bool>> AssignPlanAsync(InstructorSession s, string key, string plan, bool on, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<bool>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<bool>(t.Refusal!.Code, t.Refusal.Message);
            if (!_plans.TryGetValue(key, out var list)) _plans[key] = list = new List<string>();
            if (list.Contains(plan) == on) return Done(Result<bool>.Success(true));
            if (on) list.Add(plan); else list.Remove(plan);
            AddEvent(i.Value!, key, on ? "planAssign" : "planUnassign", new { plan });
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<ScenarioStats>> GetScenarioStatsAsync(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<ScenarioStats>(i.Refusal!.Code, i.Refusal.Message);
            return Done(Result<ScenarioStats>.Success(new ScenarioStats(plan, step, 0, 0, new int[10], Array.Empty<IndicatorFailures>(), Array.Empty<SeriesPoint>())));
        }
    }

    public Task<Result<ProgressEventRecord[]>> GetEventsAsync(InstructorSession s, string key, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<ProgressEventRecord[]>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<ProgressEventRecord[]>(t.Refusal!.Code, t.Refusal.Message);
            return Done(Result<ProgressEventRecord[]>.Success(_events.TryGetValue(key, out var l) ? l.ToArray() : Array.Empty<ProgressEventRecord>()));
        }
    }

    // ═══════════ ⭐ CE-3567 (§50) — the plans half, in memory: the same check (PlanCheck over the catalogue passed in), Admin-only writes, the published plan beside its draft ═══════════

    private readonly Dictionary<string, PlanRecord> _publishedPlans = new(), _draftPlans = new();
    /// <summary>What <see cref="ListContentAsync"/> lists and the plan check resolves against (rails fill it).</summary>
    public InMemoryStepCatalog Catalogue { get; } = new();
    /// <summary>A published plan the fake holds from the start (a seeded definition).</summary>
    public FakeTrainingService WithPlan(PlanRecord plan) { lock (_gate) _publishedPlans[plan.Id] = plan; return this; }

    private static bool IsAdminRole(FakeInstructor i) => string.Equals(i.Role, "admin", StringComparison.OrdinalIgnoreCase);

    private Result<FakeInstructor> AdminInst(InstructorSession s)
    {
        var i = Inst(s); if (!i.Ok) return i;
        return IsAdminRole(i.Value!) ? i : Result<FakeInstructor>.Fail(RefusalCode.NotAllowed, "Only an administrator can change plans.");
    }

    private PlanProblem[] FakeProblems(PlanRecord shown, PlanRecord? published) => Rules.PlanCheck.Check(shown, Catalogue, new AreasRecord(), null, published);

    private PlanPage FakePage(string id, bool canEdit)
    {
        _publishedPlans.TryGetValue(id, out var p); _draftPlans.TryGetValue(id, out var d);
        return new PlanPage(p, d, FakeProblems(d ?? p!, d is null ? null : p), Array.Empty<StepUse>(), canEdit);
    }

    public Task<Result<PlanSummary[]>> ListPlansAsync(InstructorSession s, bool includeRetired, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<PlanSummary[]>(i.Refusal!.Code, i.Refusal.Message);
            var rows = _publishedPlans.Keys.Concat(_draftPlans.Keys).Distinct().OrderBy(x => x, StringComparer.Ordinal)
                .Where(id => includeRetired || !(_publishedPlans.TryGetValue(id, out var q) && q.Retired))
                .Select(id =>
                {
                    _publishedPlans.TryGetValue(id, out var p); _draftPlans.TryGetValue(id, out var d);
                    var shown = d ?? p!; var problems = FakeProblems(shown, d is null ? null : p);
                    return new PlanSummary(id, shown.Name, p?.Version ?? 0, (p ?? shown).Parts.Sum(x => x.Steps.Length), _plans.Count(kv => kv.Value.Contains(id)), d is not null,
                                           problems.Count(x => x.IsError), problems.Count(x => !x.IsError), p?.Retired ?? false, false);
                }).ToArray();
            return Done(Result<PlanSummary[]>.Success(rows));
        }
    }

    public Task<Result<PlanPage>> GetPlanAsync(InstructorSession s, string id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<PlanPage>(i.Refusal!.Code, i.Refusal.Message);
            if (!_publishedPlans.ContainsKey(id ?? "") && !_draftPlans.ContainsKey(id ?? "")) return Fail<PlanPage>(RefusalCode.NotFound, $"There is no plan '{id}'.");
            return Done(Result<PlanPage>.Success(FakePage(id!, IsAdminRole(i.Value!))));
        }
    }

    public Task<Result<PlanPage>> CreatePlanAsync(InstructorSession s, string id, string name, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<PlanPage>(i.Refusal!.Code, i.Refusal.Message);
            if (string.IsNullOrWhiteSpace(id) || id.Any(c => char.IsWhiteSpace(c) || c is '/' or '\\' or ':' || c == '.') ) return Fail<PlanPage>(RefusalCode.InvalidInput, $"'{id}' is not a valid plan id.");
            if (string.IsNullOrWhiteSpace(name)) return Fail<PlanPage>(RefusalCode.InvalidInput, "A plan needs a name.");
            if (_publishedPlans.ContainsKey(id) || _draftPlans.ContainsKey(id)) return Fail<PlanPage>(RefusalCode.AlreadyExists, $"A plan '{id}' exists.");
            _draftPlans[id] = new PlanRecord { Id = id, Name = name.Trim(), Version = 1 };
            AddEvent(i.Value!, "-", "planCreate", new { plan = id, name = name.Trim() });
            return Done(Result<PlanPage>.Success(FakePage(id, true)));
        }
    }

    public Task<Result<PlanPage>> SaveDraftAsync(InstructorSession s, PlanRecord draft, int expectedDraftVersion, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<PlanPage>(i.Refusal!.Code, i.Refusal.Message);
            if (!_publishedPlans.ContainsKey(draft.Id) && !_draftPlans.ContainsKey(draft.Id)) return Fail<PlanPage>(RefusalCode.NotFound, $"There is no plan '{draft.Id}'.");
            int have = _draftPlans.TryGetValue(draft.Id, out var cur) ? cur.Version : 0;
            if (have != expectedDraftVersion) return Fail<PlanPage>(RefusalCode.StaleWrite, $"Changed by another edit since you read it (now version {have}).");
            _draftPlans[draft.Id] = draft with { Version = have + 1 };
            return Done(Result<PlanPage>.Success(FakePage(draft.Id, true)));
        }
    }

    public Task<Result<PlanPage>> PublishPlanAsync(InstructorSession s, string id, int expectedVersion, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<PlanPage>(i.Refusal!.Code, i.Refusal.Message);
            if (!_draftPlans.TryGetValue(id ?? "", out var d)) return Fail<PlanPage>(RefusalCode.NotFound, $"Plan '{id}' has no draft to publish.");
            _publishedPlans.TryGetValue(id!, out var p);
            if ((p?.Version ?? 0) != expectedVersion) return Fail<PlanPage>(RefusalCode.StaleWrite, $"Changed by another edit since you read it (now version {p?.Version ?? 0}).");
            var errors = FakeProblems(d, p).Where(x => x.IsError).ToArray();
            if (errors.Length > 0) return Fail<PlanPage>(RefusalCode.InvalidInput, $"The draft has {errors.Length.ToString(CultureInfo.InvariantCulture)} error(s): " + string.Join(" ", errors.Take(3).Select(e => e.Text)));
            _publishedPlans[id!] = d with { Version = (p?.Version ?? 0) + 1, Retired = p?.Retired ?? false };
            _draftPlans.Remove(id!);
            AddEvent(i.Value!, "-", "planPublish", new { plan = id, version = (p?.Version ?? 0) + 1 });
            return Done(Result<PlanPage>.Success(FakePage(id!, true)));
        }
    }

    public Task<Result<bool>> DiscardDraftAsync(InstructorSession s, string id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<bool>(i.Refusal!.Code, i.Refusal.Message);
            if (!_draftPlans.Remove(id ?? "")) return Fail<bool>(RefusalCode.NotFound, $"There is no draft of plan '{id}'.");
            AddEvent(i.Value!, "-", "planDiscard", new { plan = id });
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<bool>> RetirePlanAsync(InstructorSession s, string id, bool on, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<bool>(i.Refusal!.Code, i.Refusal.Message);
            if (!_publishedPlans.TryGetValue(id ?? "", out var p)) return Fail<bool>(RefusalCode.NotFound, $"There is no published plan '{id}' to retire.");
            if (p.Retired == on) return Done(Result<bool>.Success(true));
            _publishedPlans[id!] = p with { Retired = on, Version = p.Version + 1 };
            AddEvent(i.Value!, "-", "planRetire", new { plan = id, version = p.Version + 1, retired = on });
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<PlanPage>> TakeInstalledAsync(InstructorSession s, string id, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = AdminInst(s); if (!i.Ok) return Fail<PlanPage>(i.Refusal!.Code, i.Refusal.Message);
            return Fail<PlanPage>(RefusalCode.NotFound, $"There is no installed copy of plan '{id}'.");   // the fake has no installed folder
        }
    }

    public Task<Result<ContentEntry[]>> ListContentAsync(InstructorSession s, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<ContentEntry[]>(i.Refusal!.Code, i.Refusal.Message);
            return Done(Result<ContentEntry[]>.Success(Catalogue.Content()));
        }
    }

    public Task<Result<bool>> ReleaseStepAsync(InstructorSession s, string key, string plan, string step, string reason, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<bool>(i.Refusal!.Code, i.Refusal.Message);
            var t = Scoped(i.Value!, key); if (!t.Ok) return Fail<bool>(t.Refusal!.Code, t.Refusal.Message);
            if (string.IsNullOrWhiteSpace(reason)) return Fail<bool>(RefusalCode.InvalidInput, "A reason is required to release a step.");
            AddEvent(i.Value!, key, "release", new { plan, step, reason = reason.Trim() });
            return Done(Result<bool>.Success(true));
        }
    }

    public Task<Result<ProgressEventRecord[]>> ListEventsAsync(InstructorSession s, DateTime fromUtc, DateTime toUtc, string? kind, string? by, CancellationToken ct = default)
    {
        lock (_gate)
        {
            var i = Inst(s); if (!i.Ok) return Fail<ProgressEventRecord[]>(i.Refusal!.Code, i.Refusal.Message);
            var rows = _events.Values.SelectMany(l => l)
                .Where(e => (e.Trainee == "-" || (_trainees.Values.FirstOrDefault(t => t.Key == e.Trainee) is { } t && InScope(i.Value!, t.Unit))) && e.Utc >= fromUtc && e.Utc <= toUtc
                            && (string.IsNullOrEmpty(kind) || e.Kind == kind) && (string.IsNullOrEmpty(by) || e.By == by || e.By == "instructor:" + by))
                .OrderByDescending(e => e.Utc).ThenByDescending(e => e.Id, StringComparer.Ordinal).ToArray();
            return Done(Result<ProgressEventRecord[]>.Success(rows));
        }
    }
}
