using System.Security.Cryptography;
using System.Text.Json;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;

namespace Hrot.Training;

/// <summary>
/// ⭐ CE-4753 part A (§36 IA-1…IA-7) — the INSTRUCTOR face of the one service: its own token map (a trainee token is never an instructor's), the scope rule (an Instructor sees the trainees of his
/// units, an Admin all), writes as events (<c>By = instructor:&lt;login&gt;</c>), and every figure from the code the station uses (<c>HistoryOf</c>, <see cref="Levels"/>, <see cref="RehearsalGate"/>,
/// <see cref="Proficiency"/> through <see cref="InstructorStats"/>). Synchronous behind the same lock; <see cref="EmbeddedTrainingService"/> puts each call on the thread pool.
/// </summary>
public sealed partial class TrainingService
{
    private sealed class InstructorState
    {
        public required string Token; public required InstructorRecord Who; public DateTime LastUsed;
    }

    private readonly Dictionary<string, InstructorState> _instructors = new();

    private const string AdminRole = "admin";

    // ───────────────────────────── log-in ─────────────────────────────

    public Result<InstructorSession> LogInInstructor(string login, string password)
    {
        lock (_gate)
        {
            Sweep();
            const string wrong = "Wrong login or password.";
            var rec = string.IsNullOrWhiteSpace(login) ? null : _store.Instructor(login).Value;
            if (rec is null) return No<InstructorSession>(RefusalCode.WrongPin, wrong);
            if (!rec.Active) return No<InstructorSession>(RefusalCode.TraineeInactive, "This account is not active.");
            if (SecretProblem("instructor:" + rec.Login, password ?? "", wrong) is { } bad) return No<InstructorSession>(bad);

            var state = new InstructorState { Token = Id("i-"), Who = rec, LastUsed = _clock.UtcNow };
            _instructors[state.Token] = state;
            return Result<InstructorSession>.Success(SessionOf(state));
        }
    }

    private static InstructorSession SessionOf(InstructorState s) => new(new SessionToken(s.Token), s.Who.Login, s.Who.Name, s.Who.Role, s.Who.Units);

    public Result<bool> LogOutInstructor(InstructorSession s)
    {
        lock (_gate)
        {
            Sweep();
            return _instructors.Remove(s.Token.Value ?? "") ? Result<bool>.Success(true) : No<bool>(RefusalCode.SessionExpired, "Your session is not open.");
        }
    }

    private Result<InstructorState> AuthInstructor(InstructorSession s)
    {
        if (!_instructors.TryGetValue(s.Token.Value ?? "", out var st)) return No<InstructorState>(RefusalCode.SessionExpired, "Your session is not open. Log in again.");
        var fresh = _store.Instructor(st.Who.Login).Value;
        if (fresh is null || !fresh.Active) { _instructors.Remove(st.Token); return No<InstructorState>(RefusalCode.SessionExpired, "This account is no longer active."); }
        st.Who = fresh; st.LastUsed = _clock.UtcNow;
        return Result<InstructorState>.Success(st);
    }

    /// <summary>IA-2 — may <paramref name="i"/> see a trainee of <paramref name="unit"/>? An Admin sees all.</summary>
    private static bool InScope(InstructorRecord i, string unit) => string.Equals(i.Role, AdminRole, StringComparison.OrdinalIgnoreCase) || i.Units.Contains(unit);

    private static Refusal Outside(string what) => new(RefusalCode.OutOfScope, $"{what} is outside your units.");

    /// <summary>The trainee, in scope, not deleted.</summary>
    private Result<TraineeRecord> ScopedTrainee(InstructorState who, string key)
    {
        var t = _store.Trainee(key ?? "");
        if (!t.Ok) return No<TraineeRecord>(t.Refusal!);
        if (t.Value!.Deleted is not null) return No<TraineeRecord>(RefusalCode.Deleted, "This trainee has been deleted.");
        return InScope(who.Who, t.Value.Unit) ? t : No<TraineeRecord>(Outside($"Trainee '{key}'"));
    }

    private Result<bool> Event(InstructorState who, string trainee, string kind, object payload)
    {
        var rec = new ProgressEventRecord
        {
            Id = Id("ev-") + "-" + _clock.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture), Trainee = trainee, Utc = _clock.UtcNow,
            By = "instructor:" + who.Who.Login, Kind = kind, Payload = JsonSerializer.SerializeToElement(payload),
        };
        var put = _store.AppendEvent(rec);
        return put.Ok ? Result<bool>.Success(true) : No<bool>(put.Refusal!);
    }

    // ───────────────────────────── reads ─────────────────────────────

    private static AreaLabel LabelOf(AreaRecord a) => new(a.Name, a.Levels.ToDictionary(l => l.Level, l => l.Name), a.Params.Ready);

    public Result<UnitOverview> GetUnit(InstructorSession s, string unit, string area)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<UnitOverview>(who.Refusal!);
            if (!InScope(who.Value!.Who, unit ?? "")) return No<UnitOverview>(Outside($"Unit '{unit}'"));
            var areas = Areas().Areas;
            var def = string.IsNullOrEmpty(area) ? areas.FirstOrDefault() : areas.FirstOrDefault(a => a.Id == area);
            if (def is null) return No<UnitOverview>(RefusalCode.NotFound, $"There is no area '{area}'.");
            var members = _store.Trainees(includeDeleted: false).Where(t => t.Unit == unit)
                .Select(t => { var (a, e) = History(t.Key); return (t.Key, InfoOf(t).DisplayName, a, e); }).ToList();
            return Result<UnitOverview>.Success(InstructorStats.Overview(unit!, def, members, _clock.UtcNow) with { Label = LabelOf(def) });
        }
    }

    public Result<TraineePage> GetTrainee(InstructorSession s, string key)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<TraineePage>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<TraineePage>(t.Refusal!);
            var (attempts, events) = History(key);
            var areas = Areas();
            var now = _clock.UtcNow;
            var gates = new Dictionary<string, string?>();
            foreach (var area in areas.Areas)
            {
                int held = Levels.Held(area.Id, attempts, events).Level;
                var g = RehearsalGate.State(area.Params, attempts, events, new StepInfo("", "", area.Id, held + 1, "rehearsal", Array.Empty<string>()), now);
                gates[area.Id] = g.Open ? null : g.Sentence;
            }
            return Result<TraineePage>.Success(new TraineePage(InfoOf(t.Value!), Snapshot(areas, attempts, events, now), gates,
                                                              attempts.OrderBy(a => a.EndedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToArray(),
                                                              areas.Areas.ToDictionary(a => a.Id, LabelOf), PlansOf(t.Value!, attempts, events, now), t.Value!.Plans));
        }
    }

    public Result<ProgressHistory> GetTraineeHistory(InstructorSession s, string key, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<ProgressHistory>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<ProgressHistory>(t.Refusal!);
            return HistoryOf(key, area, fromUtc, toUtc, grain);
        }
    }

    public Result<ProgressEventRecord[]> GetEvents(InstructorSession s, string key)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<ProgressEventRecord[]>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<ProgressEventRecord[]>(t.Refusal!);
            return Result<ProgressEventRecord[]>.Success(History(key).Events.OrderBy(e => e.Utc).ThenBy(e => e.Id, StringComparer.Ordinal).ToArray());
        }
    }

    public Result<ScenarioStats> GetScenarioStats(InstructorSession s, string plan, string step, DateTime fromUtc, DateTime toUtc)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<ScenarioStats>(who.Refusal!);
            if (!_store.Plan(plan ?? "").Ok) return No<ScenarioStats>(RefusalCode.NotFound, $"There is no plan '{plan}'.");
            var attempts = _store.Trainees(includeDeleted: false).Where(t => InScope(who.Value!.Who, t.Unit)).SelectMany(t => History(t.Key).Attempts);
            var stats = InstructorStats.Stats(plan!, step ?? "", attempts, fromUtc, toUtc);
            var ps = _store.Plan(plan!).Value!.Parts.SelectMany(p => p.Steps).FirstOrDefault(x => x.Id == step);
            var sc = ps is null ? null : _steps.Scenario(ps.Run?.Scenario ?? ps.Run?.Episode ?? ps.Scenario ?? "");
            if (sc is null) return Result<ScenarioStats>.Success(stats);
            var named = stats.MostFailed.Select(f => sc.Indicators.FirstOrDefault(i => i.Id == f.Indicator) is { } i ? f with { Name = i.Name, Icon = i.Icon } : f).ToArray();
            return Result<ScenarioStats>.Success(stats with { Title = sc.Title, MostFailed = named });
        }
    }

    // ───────────────────────────── writes (events, IA-3) ─────────────────────────────

    public Result<TraineeInfo> CreateTrainee(InstructorSession s, NewTrainee n)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<TraineeInfo>(who.Refusal!);
            var problems = TraineeRules.Validate(n);
            if (problems.Length > 0) return No<TraineeInfo>(RefusalCode.InvalidInput, string.Join(" ", problems));
            if (!InScope(who.Value!.Who, n.Unit)) return No<TraineeInfo>(Outside($"Unit '{n.Unit}'"));
            if (ByMilitaryId(n.MilitaryId) is not null) return No<TraineeInfo>(RefusalCode.AlreadyExists, $"A trainee with military id '{n.MilitaryId}' exists.");
            foreach (string plan in n.Plans ?? Array.Empty<string>())
            {
                var pr = _store.Plan(plan);
                if (!pr.Ok) return No<TraineeInfo>(RefusalCode.NotFound, $"There is no plan '{plan}'.");
                if (pr.Value!.Retired) return No<TraineeInfo>(RefusalCode.InvalidInput, $"Plan '{plan}' is retired and cannot be assigned.");   // ⭐ CE-3567 PE-11
            }

            string key = n.MilitaryId.ToLowerInvariant();
            var rec = new TraineeRecord
            {
                Key = key, MilitaryId = n.MilitaryId, FirstName = n.FirstName.Trim(), MiddleName = string.IsNullOrWhiteSpace(n.MiddleName) ? null : n.MiddleName.Trim(),
                LastName = n.LastName.Trim(), Unit = n.Unit, Plans = n.Plans ?? Array.Empty<string>(), Active = true,
            };
            var put = _store.PutTrainee(rec, 0);
            if (!put.Ok) return No<TraineeInfo>(put.Refusal!);
            var ev = Event(who.Value, key, "created", new { militaryId = n.MilitaryId, unit = n.Unit });
            return ev.Ok ? Result<TraineeInfo>.Success(InfoOf(rec)) : No<TraineeInfo>(ev.Refusal!);
        }
    }

    public Result<string> ResetPin(InstructorSession s, string key)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<string>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<string>(t.Refusal!);
            string subject = "trainee:" + key;
            string pin = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);   // 6 digits, a CSPRNG
            var lo = _store.Lockout(subject);
            var set = _store.SetSecret(subject, pin, lo.Ok ? lo.Value!.Version : 0);
            if (!set.Ok) return No<string>(set.Refusal!);
            var again = _store.Lockout(subject);
            if (again.Ok && (again.Value!.FailedAttempts != 0 || again.Value.LockedUntil is not null)) PutLockoutRetry(subject, 0, null, again.Value);   // a fresh PIN lifts a lock
            var ev = Event(who.Value!, key, "pinReset", new { });   // ⛔ the PIN is in no event, and is returned this once
            return ev.Ok ? Result<string>.Success(pin) : No<string>(ev.Refusal!);
        }
    }

    public Result<bool> ReleaseLevel(InstructorSession s, string key, string area, int level, string reason)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<bool>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<bool>(t.Refusal!);
            if (string.IsNullOrWhiteSpace(reason)) return No<bool>(RefusalCode.InvalidInput, "A reason is required to release a level.");
            var def = Areas().Areas.FirstOrDefault(a => a.Id == area);
            if (def is null) return No<bool>(RefusalCode.NotFound, $"There is no area '{area}'.");
            if (def.Levels.All(l => l.Level != level)) return No<bool>(RefusalCode.InvalidInput, $"Area '{area}' has no level {I(level)}.");
            return Event(who.Value!, key, "release", new { area, level, reason = reason.Trim() });
        }
    }

    public Result<bool> AssignPlan(InstructorSession s, string key, string plan, bool on)
    {
        lock (_gate)
        {
            Sweep();
            var who = AuthInstructor(s); if (!who.Ok) return No<bool>(who.Refusal!);
            var t = ScopedTrainee(who.Value!, key); if (!t.Ok) return No<bool>(t.Refusal!);
            var pr = _store.Plan(plan ?? "");
            if (!pr.Ok) return No<bool>(RefusalCode.NotFound, $"There is no plan '{plan}'.");
            bool has = t.Value!.Plans.Contains(plan!);
            if (has == on) return Result<bool>.Success(true);   // already so: nothing to write
            if (on && pr.Value!.Retired) return No<bool>(RefusalCode.InvalidInput, $"Plan '{plan}' is retired and cannot be assigned.");   // ⭐ CE-3567 PE-11
            var plans = on ? t.Value.Plans.Append(plan!).ToArray() : t.Value.Plans.Where(p => p != plan).ToArray();
            var put = _store.PutTrainee(t.Value with { Plans = plans }, t.Value.Version);
            if (!put.Ok) return No<bool>(put.Refusal!);
            return Event(who.Value!, key, on ? "planAssign" : "planUnassign", new { plan });
        }
    }
}
