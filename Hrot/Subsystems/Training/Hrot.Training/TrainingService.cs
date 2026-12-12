using System.Globalization;
using Hrot.Training.Contracts;
using Hrot.Training.Rules;

namespace Hrot.Training;

/// <summary>
/// ⭐ §23 SV-1 — the ONE implementation of the rules behind <see cref="ITrainingService"/>: sessions · lockout · offers via the <see cref="Recommender"/> ·
/// StartAttempt re-checks · idempotent RecordAttempt · progress · check-ins · replica holding · the Abandoned sweep. Synchronous, behind ONE lock;
/// <see cref="EmbeddedTrainingService"/> puts each call on the thread pool. Sessions, started attempts and check-ins live in memory (a restart logs everyone out).
/// </summary>
public sealed partial class TrainingService
{
    private sealed class SessionState
    {
        public required string Token; public required string TraineeKey; public required string Station;
        public required DateTime Created; public DateTime LastUsed; public string? CheckInId;
    }

    /// <summary>⭐ CE-2514 DT4-6 — the reason a keyboard run of a stick step does not count (the record's <c>Uncounted</c>).</summary>
    public const string UncountedKeyboard = "keyboard on a stick step";

    /// <summary>⭐ CE-4851 — THE rule of <c>Uncounted</c>: a keyboard run of a step that needs sticks does not count (the record's building and the drone debrief's header read it here).</summary>
    public static string UncountedFor(bool needsSticks, string? input) => needsSticks && input == "keyboard" ? UncountedKeyboard : "";

    private sealed class StartedAttempt
    {
        public required string Id; public required string TraineeKey; public required string Session; public required string Station;
        public required StepRef Step; public StepInfo? Info; public required RunStamp Run; public required DateTime StartedUtc; public bool Done; public bool NeedsSticks;
    }

    private readonly object _gate = new();
    private readonly ITrainingStore _store;
    private readonly IStepCatalog _steps;
    private readonly IStationCatalog _stations;
    private readonly ITrainingClock _clock;
    private readonly ITrainingIds _ids;   // ⭐ CE-4791 — injectable, as the clock is
    private readonly TrainingServiceOptions _o;
    private readonly Dictionary<string, SessionState> _sessions = new();
    private readonly Dictionary<string, StartedAttempt> _started = new();

    public TrainingService(ITrainingStore store, IStepCatalog steps, IStationCatalog stations, ITrainingClock clock, TrainingServiceOptions? options = null, ITrainingIds? ids = null, IReplicaSighting? sightings = null)
    {
        _sightings = sightings;
        _ids = ids ?? new RandomTrainingIds(); _store = store; _steps = steps; _stations = stations; _clock = clock; _o = options ?? new TrainingServiceOptions();
    }

    /// <summary>⭐ CE-4730 (stations §23 RS-3) — what the host that composes this service says it has HEARD (null = the host has no sighting source).</summary>
    private readonly IReplicaSighting? _sightings;

    private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
    private static string When(DateTime utc) => utc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC";
    private string Id(string prefix) => _ids.Next(prefix);
    private static Result<T> No<T>(RefusalCode c, string m) => Result<T>.Fail(c, m);
    private static Result<T> No<T>(Refusal r) => Result<T>.Fail(r);

    // ───────────────────────────── housekeeping ─────────────────────────────

    /// <summary>SV-5: run at the start of every call (no timer thread). Idle sessions expire; an attempt started and never recorded within the window is written Abandoned.</summary>
    private void Sweep()
    {
        DateTime now = _clock.UtcNow;
        foreach (var key in _sessions.Where(kv => now - kv.Value.LastUsed >= TimeSpan.FromHours(_o.SessionIdleHours)).Select(kv => kv.Key).ToList())
            _sessions.Remove(key);
        foreach (var a in _started.Values.Where(a => !a.Done && now - a.StartedUtc >= TimeSpan.FromHours(_o.AbandonAfterHours)).ToList())
            WriteClosed(a, Outcome.Abandoned, "abandoned: never recorded", a.StartedUtc.AddHours(_o.AbandonAfterHours));
    }

    /// <summary>Writes the attempt a session never recorded (Abandoned by the sweep, Aborted by a check-out or a departure); it counts nowhere (RE-2).</summary>
    private void WriteClosed(StartedAttempt a, Outcome outcome, string reason, DateTime endedUtc)
    {
        a.Done = true;
        var unit = _store.Trainee(a.TraineeKey).Value?.Unit ?? "";
        var rec = new AttemptRecord
        {
            Id = a.Id, Trainee = a.TraineeKey, Unit = unit, Session = a.Session, Station = a.Station,
            Plan = new PlanStamp { Id = a.Step.Plan, Version = a.Step.PlanVersion, Step = a.Step.Step },
            Run = a.Run, RunKey = RunKey(a.Run), Area = a.Info?.Area ?? "", Level = a.Info?.Level ?? 0, Kind = a.Info?.Kind ?? "training",
            StartedUtc = a.StartedUtc, EndedUtc = endedUtc < a.StartedUtc ? a.StartedUtc : endedUtc, Sim = new SimWindow(0, 0),
            VerdictSource = a.Run is EpisodeRunStamp ? VerdictSource.EpisodeRoot : VerdictSource.MemberRoot, Outcome = outcome, EndReason = reason,
        };
        _store.AppendAttempt(rec);   // an existing id (recorded elsewhere) is answered by the store's AlreadyExists: nothing to do
    }

    private string RunKey(RunStamp run) => RunIds.Key(run.RunId, _o.HostRole);   // ⭐ CE-4776 (§43 OS-4) — <runId>@<role>, the ONE table

    private readonly record struct Who(SessionState S, TraineeRecord T);

    private Result<Who> Auth(SessionToken token)
    {
        if (!_sessions.TryGetValue(token.Value ?? "", out var s)) return No<Who>(RefusalCode.SessionExpired, "Your session is not open. Log in again.");
        var t = _store.Trainee(s.TraineeKey);
        if (!t.Ok || t.Value!.Deleted is not null) { _sessions.Remove(s.Token); return No<Who>(RefusalCode.Deleted, "This trainee is no longer active."); }
        s.LastUsed = _clock.UtcNow;
        return Result<Who>.Success(new Who(s, t.Value!));
    }

    private AreasRecord Areas() => _store.Areas().Value ?? new AreasRecord();

    // ───────────────────────────── log-in (SV-2) ─────────────────────────────

    private TraineeRecord? ByMilitaryId(string militaryId) => _store.Trainees(includeDeleted: true).FirstOrDefault(t => t.MilitaryId == militaryId);

    private Refusal? CheckTrainee(TraineeRecord? t, string militaryId)
    {
        if (t is null) return new Refusal(RefusalCode.UnknownTrainee, $"No trainee has the military id '{militaryId}'.");
        if (t.Deleted is not null) return new Refusal(RefusalCode.Deleted, "This trainee has been deleted.");
        if (!t.Active) return new Refusal(RefusalCode.TraineeInactive, "This trainee is not active.");
        return null;
    }

    private Result<LockoutState> PutLockoutRetry(string subject, int failed, DateTime? lockedUntil, LockoutState read)
    {
        var put = _store.PutLockout(subject, new LockoutState(failed, lockedUntil, read.Version));
        if (!put.Ok && put.Refusal!.Code == RefusalCode.StaleWrite)
        {
            var again = _store.Lockout(subject);                                           // a stale lockout write: re-read and retry once
            if (again.Ok) put = _store.PutLockout(subject, new LockoutState(failed, lockedUntil, again.Value!.Version));
        }
        return put.Ok ? Result<LockoutState>.Success(read) : No<LockoutState>(put.Refusal!);
    }

    /// <summary>The PIN, the lockout and the count of tries — shared by log-in and a check-in that carries a PIN.</summary>
    private Refusal? CheckPin(TraineeRecord t, string pin) => SecretProblem("trainee:" + t.Key, pin, null);

    /// <summary>⭐ CE-4753 — THE secret check, for a trainee's PIN and an instructor's password alike: the lockout, the count of tries, the lock. <paramref name="wrongMessage"/> null = the PIN sentence with the tries left.</summary>
    private Refusal? SecretProblem(string subject, string pin, string? wrongMessage)
    {
        DateTime now = _clock.UtcNow;
        var lo = _store.Lockout(subject);
        if (!lo.Ok) return new Refusal(RefusalCode.WrongPin, wrongMessage ?? "No PIN is set for this trainee.");
        var state = lo.Value!;
        if (state.LockedUntil is { } until && until > now)
            return new Refusal(RefusalCode.LockedOut, $"Locked until {When(until)}.");

        if (_store.VerifySecret(subject, pin))
        {
            if (state.FailedAttempts > 0 || state.LockedUntil is not null) PutLockoutRetry(subject, 0, null, state);
            return null;
        }
        int prior = state.LockedUntil is not null ? 0 : state.FailedAttempts;   // a lock that has lifted starts the count afresh
        int failed = prior + 1;
        if (failed >= _o.MaxFailedLogins)
        {
            DateTime lockedUntil = now.AddMinutes(_o.LockoutMinutes);
            PutLockoutRetry(subject, failed, lockedUntil, state);
            return new Refusal(RefusalCode.LockedOut, $"Too many wrong {(wrongMessage is null ? "PINs" : "passwords")}. Locked until {When(lockedUntil)}.");
        }
        PutLockoutRetry(subject, failed, null, state);
        int left = _o.MaxFailedLogins - failed;
        return new Refusal(RefusalCode.WrongPin, wrongMessage is null ? $"Wrong PIN — {I(left)} {(left == 1 ? "try" : "tries")} left." : $"{wrongMessage} {I(left)} {(left == 1 ? "try" : "tries")} left.");
    }

    private static TraineeInfo InfoOf(TraineeRecord t) =>
        new(t.Key, t.MilitaryId, string.Join(" ", new[] { t.FirstName, t.MiddleName, t.LastName }.Where(x => !string.IsNullOrWhiteSpace(x))), t.Unit);

    public Result<Session> LogIn(string militaryId, string pin, string station)
    {
        lock (_gate)
        {
            Sweep();
            var t = ByMilitaryId(militaryId);
            if (CheckTrainee(t, militaryId) is { } bad) return No<Session>(bad);
            var st = _stations.Station(station);
            if (st is null) return No<Session>(RefusalCode.UnknownStation, $"Station '{station}' is unknown.");
            if (!st.Active) return No<Session>(RefusalCode.StationInactive, $"Station '{station}' is out of service.");

            var pinProblem = CheckPin(t!, pin ?? "");
            if (pinProblem is not null) return No<Session>(pinProblem);

            var live = _sessions.Values.FirstOrDefault(s => s.TraineeKey == t!.Key);
            if (live is not null)   // G-8: ONE live session per trainee
                return No<Session>(RefusalCode.SessionElsewhere, $"You are already logged in at {live.Station} since {When(live.Created)}.");

            var now = _clock.UtcNow;
            var session = new SessionState { Token = Id("s-"), TraineeKey = t!.Key, Station = station, Created = now, LastUsed = now };
            _sessions[session.Token] = session;
            return Result<Session>.Success(new Session(new SessionToken(session.Token), InfoOf(t), t.Plans));
        }
    }

    public Result<bool> LogOut(SessionToken s)
    {
        lock (_gate)
        {
            Sweep();
            return _sessions.Remove(s.Value ?? "") ? Result<bool>.Success(true) : No<bool>(RefusalCode.SessionExpired, "Your session is not open.");
        }
    }

    // ───────────────────────────── offers (SV-3) ─────────────────────────────

    private sealed record PlanOffer(PlanRecord Plan, RuleContext Ctx, RuleOffer Offer);

    private Result<List<PlanOffer>> OffersOf(TraineeRecord t, AttemptRecord[] attempts, ProgressEventRecord[] events, DateTime now)
    {
        var areas = Areas();
        var list = new List<PlanOffer>();
        foreach (string planId in t.Plans)
        {
            var plan = _store.Plan(planId);
            if (!plan.Ok) continue;   // an assigned plan the NAS does not hold: nothing to offer
            if (plan.Value!.Retired) continue;   // ⭐ CE-3567 PE-11 — a retired plan is offered to nobody (its trainees keep the assignment and the history)
            var infos = plan.Value!.Parts.SelectMany(p => p.Steps).Select(s => _steps.Step(planId, s.Id)).Where(i => i is not null).Select(i => i!).ToArray();
            var ctx = new RuleContext(plan.Value!, infos, areas, attempts, events, now);
            var offer = Recommender.Offer(ctx);
            if (!offer.Ok) return No<List<PlanOffer>>(offer.Refusal!);
            list.Add(new PlanOffer(plan.Value!, ctx, offer.Value!));
        }
        return Result<List<PlanOffer>>.Success(list);
    }

    private (AttemptRecord[] Attempts, ProgressEventRecord[] Events) History(string key) =>
        (_store.Attempts(key).Value ?? Array.Empty<AttemptRecord>(), _store.Events(key).Value ?? Array.Empty<ProgressEventRecord>());

    private OfferStep MapStep(PlanOffer po, StepState st, AttemptRecord[] attempts)
    {
        var info = po.Ctx.StepOf(st.Step);
        var step = po.Plan.Parts.SelectMany(p => p.Steps).First(s => s.Id == st.Step);
        string path = step.Run?.Scenario ?? step.Run?.Episode ?? step.Scenario ?? "";
        string title = _steps.Scenario(path)?.Title ?? st.Step;
        var mine = attempts.Where(a => a.Plan.Id == po.Plan.Id && a.Plan.Step == st.Step).ToArray();
        var scored = mine.Where(Counted.IsCounted).Select(a => a.RootScore ?? (a.Indicators.Length == 0 ? 0 : a.Indicators.Average(x => x.Score))).ToArray();
        string? best = scored.Length == 0 ? null : Proficiency.Fmt(scored.Max());
        var open = !st.Unlocked ? StepOpen.Locked : st.Gated ? StepOpen.Gated : StepOpen.Open;
        return new OfferStep(new StepRef(po.Plan.Id, po.Plan.Version, st.Step), title, info?.Kind ?? "", info?.Level ?? 0, open, st.Reason, best, mine.Length, step.NeedsSticks);
    }

    private static OfferRecommendation MapRec(PlanOffer po, Recommendation r) => new(new StepRef(po.Plan.Id, po.Plan.Version, r.Step), r.Reason);

    private Offer BuildOffer(List<PlanOffer> offers, AttemptRecord[] attempts, string? area)
    {
        bool InArea(PlanOffer po, string step) => area is null || po.Ctx.StepOf(step)?.Area == area;
        var steps = offers.SelectMany(po => po.Offer.Steps.Where(s => InArea(po, s.Step)).Select(s => MapStep(po, s, attempts))).ToArray();
        var recs = offers.SelectMany(po => po.Offer.Recommended.Where(r => InArea(po, r.Step)).Select(r => MapRec(po, r))).ToArray();
        return new Offer(steps, recs, offers.Any(o => o.Plan.Guided));
    }

    public Result<Offer> GetOffer(SessionToken s, string area)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<Offer>(who.Refusal!);
            return OfferCore(who.Value.T, area);
        }
    }

    private Result<Offer> OfferCore(TraineeRecord t, string? area)
    {
        var (attempts, events) = History(t.Key);
        var offers = OffersOf(t, attempts, events, _clock.UtcNow);
        return offers.Ok ? Result<Offer>.Success(BuildOffer(offers.Value!, attempts, area)) : No<Offer>(offers.Refusal!);
    }

    // ───────────────────────────── core queries without a session (CE-4723: what a scenario's training cue reads — never the files) ─────────────────────────────

    /// <summary>A trainee's offer by KEY (every area when <paramref name="area"/> is null) — the same computation as <see cref="GetOffer"/>.</summary>
    public Result<Offer> OfferOf(string traineeKey, string? area = null)
    {
        lock (_gate)
        {
            Sweep();
            var t = _store.Trainee(traineeKey);
            return t.Ok ? OfferCore(t.Value!, area) : No<Offer>(t.Refusal!);
        }
    }

    /// <summary>A trainee's stored attempts (empty for an unknown or invalid key), oldest first.</summary>
    public AttemptRecord[] AttemptsOf(string traineeKey)
    {
        lock (_gate)
        {
            Sweep();
            var r = _store.Attempts(traineeKey);
            return r.Ok ? r.Value! : Array.Empty<AttemptRecord>();
        }
    }

    public Result<AreaOverview[]> GetAreas(SessionToken s)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<AreaOverview[]>(who.Refusal!);
            var (attempts, events) = History(who.Value.T.Key);
            var now = _clock.UtcNow;
            var offers = OffersOf(who.Value.T, attempts, events, now);
            if (!offers.Ok) return No<AreaOverview[]>(offers.Refusal!);
            var result = new List<AreaOverview>();
            foreach (var area in Areas().Areas)
            {
                var prof = Proficiency.Area(area, attempts, now);
                int held = Levels.Held(area.Id, attempts, events).Level;
                string levelName = area.Levels.FirstOrDefault(l => l.Level == held)?.Name ?? "";
                var next = BuildOffer(offers.Value!, attempts, area.Id).Recommended.FirstOrDefault();
                result.Add(new AreaOverview(area.Id, area.Name, area.Icon, held, levelName, prof.Value, prof.Readiness, next));
            }
            return Result<AreaOverview[]>.Success(result.ToArray());
        }
    }

    public Result<Briefing> GetBriefing(SessionToken s, StepRef step)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<Briefing>(who.Refusal!);
            var (attempts, events) = History(who.Value.T.Key);
            var offers = OffersOf(who.Value.T, attempts, events, _clock.UtcNow);
            if (!offers.Ok) return No<Briefing>(offers.Refusal!);
            var po = offers.Value!.FirstOrDefault(o => o.Plan.Id == step.Plan);
            var planStep = po?.Plan.Parts.SelectMany(p => p.Steps).FirstOrDefault(x => x.Id == step.Step);
            if (po is null || planStep is null) return No<Briefing>(RefusalCode.UnknownStep, $"Step {step.Step} of plan {step.Plan} is not yours.");
            var state = po.Offer.Steps.First(x => x.Step == step.Step);
            string path = planStep.Run?.Scenario ?? planStep.Run?.Episode ?? planStep.Scenario ?? "";
            var sc = _steps.Scenario(path);
            RunStamp run = planStep.Run?.Episode is { } course
                ? new EpisodeRunStamp("", new ContentRef(course, sc?.TrainingVersion ?? 0, sc?.ContentHash ?? ""), planStep.Run.Args, "",
                                      new ContentRef(planStep.Run.Host ?? "", 0, ""), "", Guid.Empty)
                : new ScenarioRunStamp("", new ContentRef(path, sc?.TrainingVersion ?? 0, sc?.ContentHash ?? ""));
            return Result<Briefing>.Success(new Briefing(new StepRef(po.Plan.Id, po.Plan.Version, step.Step), run, sc?.Title ?? step.Step, sc?.What ?? "",
                                                         sc?.Indicators ?? Array.Empty<IndicatorInfo>(), sc?.Rules ?? "", state.Unlocked && !state.Gated ? null : state.Reason));
        }
    }

    // ───────────────────────────── attempts (SV-3, SV-4) ─────────────────────────────

    public Result<AttemptId> StartAttempt(SessionToken s, StepRef step, RunStamp run, AttemptId id)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<AttemptId>(who.Refusal!);
            if (string.IsNullOrEmpty(id.Value)) return No<AttemptId>(RefusalCode.InvalidInput, "An attempt id is required.");

            if (_started.TryGetValue(id.Value, out var known))   // TDR-12: a known id answers itself
                return known.TraineeKey == who.Value.T.Key ? Result<AttemptId>.Success(id) : No<AttemptId>(RefusalCode.InvalidInput, "That attempt id belongs to someone else.");

            var (attempts, events) = History(who.Value.T.Key);
            if (attempts.Any(a => a.Id == id.Value)) return Result<AttemptId>.Success(id);   // recorded earlier (a restart lost the memory)

            var offers = OffersOf(who.Value.T, attempts, events, _clock.UtcNow);
            if (!offers.Ok) return No<AttemptId>(offers.Refusal!);
            var po = offers.Value!.FirstOrDefault(o => o.Plan.Id == step.Plan);
            var state = po?.Offer.Steps.FirstOrDefault(x => x.Step == step.Step);
            if (po is null || state is null) return No<AttemptId>(RefusalCode.UnknownStep, $"Step {step.Step} of plan {step.Plan} is not yours.");
            if (po.Plan.Version != step.PlanVersion) return No<AttemptId>(RefusalCode.ScenarioChanged, "The plan changed since the list was shown. Choose again.");
            if (!state.Unlocked) return No<AttemptId>(RefusalCode.StepLocked, state.Reason ?? "This step is locked.");   // R-2: the SAME evaluator as the list
            if (state.Gated) return No<AttemptId>(RefusalCode.RehearsalGated, state.Reason ?? "This rehearsal is not open yet.");

            var info = po.Ctx.StepOf(step.Step);
            if (run is ScenarioRunStamp sr && _steps.Scenario(sr.Scenario.Path) is { } sc && sc.ContentHash.Length > 0 && sr.Scenario.ContentHash.Length > 0 && sc.ContentHash != sr.Scenario.ContentHash)
                return No<AttemptId>(RefusalCode.ScenarioChanged, "The scenario changed since the briefing. Choose again.");

            _started[id.Value] = new StartedAttempt
            {
                Id = id.Value, TraineeKey = who.Value.T.Key, Session = who.Value.S.Token, Station = who.Value.S.Station,
                Step = new StepRef(po.Plan.Id, po.Plan.Version, step.Step), Info = info, Run = run, StartedUtc = _clock.UtcNow,
                NeedsSticks = po.Plan.Parts.SelectMany(p => p.Steps).Any(s => s.Id == step.Step && s.NeedsSticks),
            };
            MarkPlaying(who.Value.S);
            return Result<AttemptId>.Success(id);
        }
    }

    private Result<AttemptRecord> Build(Who who, StartedAttempt started, AttemptDraft d)
    {
        static DateTime Utc(DateTime t) => t.Kind == DateTimeKind.Utc ? t : t.ToUniversalTime();
        var rec = new AttemptRecord
        {
            Id = d.Id.Value, Trainee = who.T.Key, Unit = who.T.Unit, Session = who.S.Token, Station = who.S.Station,
            Plan = new PlanStamp { Id = started.Step.Plan, Version = started.Step.PlanVersion, Step = started.Step.Step },
            Run = d.Run, RunKey = RunKey(d.Run),
            Area = started.Info?.Area ?? "", Level = started.Info?.Level ?? 0, Kind = started.Info?.Kind ?? "training",
            StartedUtc = Utc(d.StartedUtc), EndedUtc = Utc(d.EndedUtc), Sim = new SimWindow(d.SimStart, d.SimEnd),
            VerdictSource = d.VerdictSource, Outcome = d.Outcome, EndReason = d.EndReason, Indicators = d.Indicators, Summary = d.Summary, Recording = d.Recording,
            JoinedAtSimTime = d.JoinedAtSimTime,   // ⭐ CE-4744 (TDR-10)
            Input = d.Input ?? "",                  // ⭐ CE-2514 (DT4-5) — how the run was flown
            Malfunctions = d.Malfunctions ?? Array.Empty<string>(),   // ⭐ CE-2515 C (DC-5)
            Uncounted = UncountedFor(started.NeedsSticks, d.Input),   // ⭐ CE-2514 DT4-6 (DC-6): a keyboard run of a stick step does not count
        };
        return Result<AttemptRecord>.Success(rec);
    }

    private Result<(Who Who, StartedAttempt Started)> OwnStarted(SessionToken s, AttemptDraft d)
    {
        var who = Auth(s); if (!who.Ok) return No<(Who, StartedAttempt)>(who.Refusal!);
        if (!_started.TryGetValue(d.Id.Value ?? "", out var st) || st.Session != who.Value.S.Token)
            return No<(Who, StartedAttempt)>(RefusalCode.UnknownStep, "This session did not start that attempt.");
        return Result<(Who, StartedAttempt)>.Success((who.Value, st));
    }

    public Result<ProgressSnapshot> RecordAttempt(SessionToken s, AttemptDraft draft)
    {
        lock (_gate)
        {
            Sweep();
            var own = OwnStarted(s, draft); if (!own.Ok) return No<ProgressSnapshot>(own.Refusal!);
            var (who, started) = own.Value;
            var (attempts, events) = History(who.T.Key);
            var now = _clock.UtcNow;

            if (!started.Done && !attempts.Any(a => a.Id == started.Id))   // an id already stored (or written closed by the sweep) answers itself: nothing is appended twice
            {
                var rec = Build(who, started, draft).Value!;
                var append = _store.AppendAttempt(rec);
                if (!append.Ok && append.Refusal!.Code != RefusalCode.AlreadyExists) return No<ProgressSnapshot>(append.Refusal!);
                started.Done = true;
                (attempts, events) = History(who.T.Key);
            }
            started.Done = true;
            return Result<ProgressSnapshot>.Success(Snapshot(Areas(), attempts, events, now));
        }
    }

    public Result<AttemptPreview> Preview(SessionToken s, AttemptDraft draft)
    {
        lock (_gate)
        {
            Sweep();
            var own = OwnStarted(s, draft); if (!own.Ok) return No<AttemptPreview>(own.Refusal!);
            var (who, started) = own.Value;
            var (attempts, events) = History(who.T.Key);
            var now = _clock.UtcNow;
            var areas = Areas();
            var rec = Build(who, started, draft).Value!;
            var after = attempts.Where(a => a.Id != rec.Id).Append(rec).ToArray();   // the same computation, nothing stored

            var before = OffersOf(who.T, attempts, events, now);
            var next = OffersOf(who.T, after, events, now);
            if (!before.Ok) return No<AttemptPreview>(before.Refusal!);
            if (!next.Ok) return No<AttemptPreview>(next.Refusal!);

            int? newLevel = null;
            if (rec.Area.Length > 0)
            {
                int was = Levels.Held(rec.Area, attempts, events).Level, now2 = Levels.Held(rec.Area, after, events).Level;
                if (now2 > was) newLevel = now2;
            }
            bool Open(OfferStep x) => x.Open == StepOpen.Open;
            var openBefore = BuildOffer(before.Value!, attempts, null).Steps.Where(Open).Select(x => x.Step.Step).ToHashSet();
            var offerAfter = BuildOffer(next.Value!, after, null);
            var unlocked = offerAfter.Steps.Where(x => Open(x) && !openBefore.Contains(x.Step.Step)).Select(x => x.Step).ToArray();
            return Result<AttemptPreview>.Success(new AttemptPreview(Snapshot(areas, attempts, events, now), Snapshot(areas, after, events, now), newLevel, unlocked, offerAfter.Recommended));
        }
    }

    // ───────────────────────────── progress ─────────────────────────────

    private ProgressSnapshot Snapshot(AreasRecord areas, AttemptRecord[] attempts, ProgressEventRecord[] events, DateTime now)
    {
        var list = new List<AreaProgress>();
        foreach (var area in areas.Areas)
        {
            var prof = Proficiency.Area(area, attempts, now);
            int held = Levels.Held(area.Id, attempts, events).Level;
            var gate = RehearsalGate.State(area.Params, attempts, events, new StepInfo("", "", area.Id, held + 1, "rehearsal", Array.Empty<string>()), now);
            list.Add(new AreaProgress(area.Id, held, prof.Skills, prof.Value, prof.Readiness, gate.Open ? null : gate.OpensUtc, gate.TrainingOwed));
        }
        return new ProgressSnapshot(list.ToArray());
    }

    public Result<ProgressSnapshot> GetProgress(SessionToken s)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<ProgressSnapshot>(who.Refusal!);
            return ProgressCore(who.Value.T.Key);
        }
    }

    /// <summary>A trainee's progress by KEY, with no session — what the editor's debug routes show (CE-4722); GetProgress is the same computation.</summary>
    public Result<ProgressSnapshot> ProgressOf(string traineeKey)
    {
        lock (_gate)
        {
            Sweep();
            var t = _store.Trainee(traineeKey);
            return t.Ok ? ProgressCore(traineeKey) : No<ProgressSnapshot>(t.Refusal!);
        }
    }

    private Result<ProgressSnapshot> ProgressCore(string traineeKey)
    {
        var (attempts, events) = History(traineeKey);
        return Result<ProgressSnapshot>.Success(Snapshot(Areas(), attempts, events, _clock.UtcNow));
    }

    public Result<ProgressHistory> GetHistory(SessionToken s, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain)
    {
        lock (_gate)
        {
            Sweep();
            var who = Auth(s); if (!who.Ok) return No<ProgressHistory>(who.Refusal!);
            return HistoryOf(who.Value.T.Key, area, fromUtc, toUtc, grain);
        }
    }

    /// <summary>⭐ CE-4753 — the series the charts draw, for ANY trainee: the station's <see cref="GetHistory"/> and the instructor's W2 call this ONE computation. Caller holds the lock.</summary>
    private Result<ProgressHistory> HistoryOf(string traineeKey, string area, DateTime fromUtc, DateTime toUtc, HistoryGrain grain)
    {
        {
            var def = Areas().Areas.FirstOrDefault(a => a.Id == area);
            if (def is null) return No<ProgressHistory>(RefusalCode.NotFound, $"There is no area '{area}'.");
            var (all, events) = History(traineeKey);
            var mine = all.Where(a => a.Area == area && Counted.IsCounted(a)).OrderBy(a => a.EndedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToArray();
            bool In(DateTime t) => t >= fromUtc && t <= toUtc;

            var skills = new Dictionary<string, SeriesPoint[]>();
            foreach (var skill in def.Skills)
            {
                var pts = new List<SeriesPoint>();
                for (int i = 0; i < mine.Length; i++)
                {
                    if (Counted.SkillScore(mine[i], skill.Id) is null || !In(mine[i].EndedUtc)) continue;
                    double? v = Proficiency.Skill(def.Params, mine.Take(i + 1), skill.Id, mine[i].EndedUtc);
                    if (v is not null) pts.Add(new SeriesPoint(mine[i].EndedUtc, v.Value));
                }
                if (grain == HistoryGrain.Week)   // the last value of each ISO week
                    pts = pts.GroupBy(p => (ISOWeek.GetYear(p.Utc), ISOWeek.GetWeekOfYear(p.Utc))).Select(g => g.Last()).ToList();
                if (pts.Count > 0) skills[skill.Id] = pts.ToArray();
            }

            var indicators = new Dictionary<string, AttemptPoint[]>();
            foreach (var g in mine.Where(a => In(a.EndedUtc)).SelectMany(a => a.Indicators.Select(i => (a, i))).GroupBy(x => x.i.Id))
                indicators[g.Key] = g.Select(x => new AttemptPoint(x.a.EndedUtc, x.i.Value, x.i.Score, x.a.Outcome)).ToArray();

            // levels over time: replay the history, emit a point whenever the held level changes
            var times = all.Where(a => a.Area == area && Counted.IsCounted(a)).Select(a => a.EndedUtc)
                           .Concat(events.Where(e => EventPayload.Str(e, "area") == area).Select(e => e.Utc)).Distinct().OrderBy(t => t).ToArray();
            var levels = new List<LevelPoint>(); int last = 0;
            foreach (var t in times)
            {
                int lv = Levels.Held(area, all.Where(a => a.EndedUtc <= t), events.Where(e => e.Utc <= t)).Level;
                if (lv != last) { last = lv; if (In(t)) levels.Add(new LevelPoint(t, lv)); }
            }
            return Result<ProgressHistory>.Success(new ProgressHistory(skills, indicators, levels.ToArray()));
        }
    }
}
