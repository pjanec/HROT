using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Fdp.Toolkit.ScenarioRules;
using Hrot.AI.Behaviors.Brains.Objectives;
using Hrot.Common;
using Hrot.Gameplay;
using Hrot.Training;
using Hrot.Training.Contracts;
using Hrot.Training.Hosting;
using Hrot.UI.Common.Rules;

namespace Hrot.Training.Station
{
    /// <summary>⭐ CE-4726b (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §33 FL-1) — where a station's training flow stands.</summary>
    public enum TrainingFlowState { Idle, Choosing, Briefing, Loading, WaitingLive, Spawning, Running, Debriefing, Saving, Unloading,
        /// <summary>⭐ CE-4776 (§43 OS-3, E-68 / E-69) — his man STANDS at a site spawn point (spawned ONCE); the flow waits for member instances of his, one attempt each (<see cref="TrainingFlow.Episodes"/>).</summary>
        OnSite,
        /// <summary>⭐ CE-6510 (§47 SE-4) — a SELF episode step: the host is Live and his man stands at its site; the flow sends the ONE <c>ManageEpisode</c> start, then is <see cref="OnSite"/>.</summary>
        Starting,
        /// <summary>⭐ CE-6510 (§47 SE-6) — the next episode step on the SAME host: the last episode's stop is sent (the two-step close, §42) and the flow waits until its entities are gone, then <see cref="Starting"/>.</summary>
        Stopping,
        /// <summary>⭐ CE-6512 (§48 LR-2) — the lane reset between two courses on one host: his last course is gone; the flow puts his man back at the lane point, standing, and waits until he is there, then <see cref="Starting"/>.</summary>
        Resetting }

    /// <summary>How the trainee ARRIVED: logged in at the station (<see cref="Self"/>) or checked in from outside while the instructor's scenario runs (<see cref="InstructorLed"/>).</summary>
    public enum TrainingFlowMode { None, Self, InstructorLed }

    /// <summary>The verdict the flow built for the attempt, and whether the service (or the spool) has it.</summary>
    public sealed record TrainingVerdict(Outcome Outcome, double Score, string EndReason, bool Recorded, string? SaveNote);

    /// <summary>⭐ A read-only picture of one station's flow — what part C's <c>/training/state</c> and the <c>on: training</c> cue read.</summary>
    public sealed record TrainingFlowSnapshot(TrainingFlowState State, TrainingFlowMode Mode, string Station, string? CheckIn, string? Session, string? Trainee, string? Scenario,
                                              string? RunId, string? AttemptId, string LastRefusal, TrainingVerdict? Verdict);

    /// <summary>What a flow asks of its editor: the node's world and cluster view, the load path, the training host and its (spooled) service. Each a delegate, so a rail supplies its own.</summary>
    /// <param name="World">The node world (the objectives, the result and the men live there).</param>
    /// <param name="State">The cluster state the node last heard.</param>
    /// <param name="ExerciseId">The exercise of the Live load the node last heard (empty when none).</param>
    /// <param name="LoadedScenario">The scenario the last load named.</param>
    /// <param name="Send">Sends a transition to the editor's master (the load path: <see cref="ScenarioLoadSequence"/>).</param>
    /// <param name="LoadFailed">Why load <c>requestId</c> failed, or null while it is pending / succeeded.</param>
    /// <param name="Host">The editor's training host (its catalogue, its store, its clock — a verify run's fresh one while a run lasts).</param>
    /// <param name="Service">The service the flow calls: the host's, behind the spool (§25).</param>
    /// <param name="RecordingFile">⭐ CE-4776 (§43 OS-5) — the file the node's ACTIVE recording writes (null = none): the host run's recording an episode attempt's window points into.</param>
    /// <param name="ManageEpisode">⭐ CE-6510 (§47 SE-1) — the host's master's episode op (the ONE op, §40): a SELF episode step starts and stops its course through it. Null (a host with no master) ⇒ an episode step is refused with the reason.</param>
    /// <param name="CourseInstanceGone">⭐ CE-4815 C-2a — whether an episode's COURSE instance is gone from the world (the host passes <c>CgfEpisodeLoadHandler.FindCourseInstance(world, id).IsNull</c>); null = never gone ⇒ the attempt keeps waiting for his member instance (the safe default: no Abort without proof).</param>
    public sealed record TrainingFlowEnv(Func<EntityRepository?> World, Func<ClusterState> State, Func<Guid> ExerciseId, Func<string?> LoadedScenario, Action<TransitionStateIntent> Send,
                                         Func<Guid, string?> LoadFailed, Func<TrainingHost?> Host, Func<ITrainingService?> Service, Func<long>? NowMs = null, Func<string?>? RecordingFile = null,
                                         Func<EntityRepository, Guid, bool>? CourseInstanceGone = null,
                                         Action<ManageEpisodeIntent>? ManageEpisode = null,
                                         Func<string>? InputKind = null, Action? ResetInput = null, Func<bool>? PadConnected = null);

    /// <summary>
    /// ⭐⭐⭐ CE-4726b (§33 FL-1…FL-6; trainee design §23.2; stations §10 / §19) — ONE station's training flow: LoggedOut/Idle → (Choosing → Briefing → Loading) | (WaitingLive) → Spawning → Running → Debriefing → Saving →
    /// (Unloading → Choosing) | Idle. It drives the service (every call a task POLLED in <see cref="Tick"/>, never awaited — one pending call at a time; the check-in long poll is its own task), the station's
    /// <see cref="LocalSeat"/> (the deploy client that spawns and possesses him), the editor's load, and the verdict from HIS member root. The two modes differ only in how he ARRIVES and who UNLOADS (FL-5).
    /// Owned and ticked by <see cref="TrainingSeats"/>. ⛔ Allocation-free while it waits (the hot-path rule): an idle tick touches fields and one completed-check.
    /// </summary>
    public sealed partial class TrainingFlow : IDisposable
    {
        public const long LoadTimeoutMs = 180_000;
        private const long RetryMs = 2_000, CheckInMs = 1_000;

        private TrainingFlowEnv _env;
        private readonly LocalSeat _seat;
        private readonly Func<long> _now;
        private readonly ScenarioLoadSequence _sequence;

        /// <summary>⭐ CE-6510 — a rail reads the CONSTRUCTED env (the forwarding rails) and, for the "no master" refusal, swaps it for one without the episode op.</summary>
        internal TrainingFlowEnv EnvForTest { get => _env; set => _env = value; }

        public string Station { get; }
        public TrainingFlowState State { get; private set; } = TrainingFlowState.Idle;
        public TrainingFlowMode Mode { get; private set; } = TrainingFlowMode.None;
        /// <summary>While Idle and not holding a check-in, the flow long-polls its station for the next check-in (instructor-led). Switch off for a station that only self-trains.</summary>
        public bool ListenForCheckIns { get; set; } = true;
        /// <summary>The last refusal / failure, in words (empty = none).</summary>
        public string LastRefusal { get; private set; } = "";
        /// <summary>⭐ CE-4726c (FC-3) — the <see cref="RefusalCode"/> of the last SERVICE refusal (empty = none; a flow-own failure has no code).</summary>
        public string LastRefusalCode { get; private set; } = "";
        public TrainingVerdict? Verdict { get; private set; }
        public SessionToken Session => _session;
        public string? RunId => _runId.Length == 0 ? null : _runId;
        public string? AttemptId => _attemptId.Length == 0 ? null : _attemptId;
        public StepRef? Step => _step;
        public Briefing? Briefing => _briefing;
        /// <summary>The man he plays (network id), 0 before he is spawned.</summary>
        public int ManNetId => _manNet;
        /// <summary>⭐ backend (LV-3, DESIGN_Scenario_Regression.md) — the devices the deploy server made with his man, in the request's order
        /// (<see cref="Hrot.Gameplay.DeployFlowSystem.DeviceNetIds"/>); empty before he plays.</summary>
        public IReadOnlyList<int> DeviceNetIds => _devices;
        /// <summary>⭐ CE-4750 — the device his CABIN position's seat operates (the deploy answer's <c>SeatDeviceNetId</c>); 0 when none.</summary>
        public int SeatDeviceNetId => _seatDevice;
        /// <summary>The service accepted this run's attempt (StartAttempt answered): a verdict will be recorded.</summary>
        public bool AttemptStarted => _attemptStarted;
        /// <summary>⭐ U-4 — the sim time the station last asked the review to open at (a Watch replay / Seek); the <c>flow(n).review.at</c> cue reads it. Set by the station adapter, cleared when the run ends.</summary>
        public double? ReviewAt { get; set; }
        /// <summary>⭐ cross-lane one-liner (ui lane, U-4 Watch replay) — the file the node's active recording writes while this run lasts (null = none): the debrief's replay needs it.</summary>
        public string? RecordingFile => _env.RecordingFile?.Invoke() is { Length: > 0 } f ? f : null;
        /// <summary>⭐ cross-lane one-liner (ui lane, U-4) — the run's start on the sim axis (the sim clock when its attempt began): where "from the start" reviews.</summary>
        public double RunStartSim => _simStart;

        /// <summary>⭐ U-2 (§5e) — the <c>Training</c> block of the loaded step's scenario header (its <c>debrief</c> kind and <c>area</c>), through THE header reader the flow already uses
        /// (<c>HeaderStepCatalog.Resolve</c>, cached per file); null when it cannot be resolved (the generic debrief then).</summary>
        public Hrot.Training.ScenarioTraining? ScenarioTrainingBlock
            => _scenarioPath.Length > 0 && _env.Host()?.Headers.Resolve(_scenarioPath) is { Ok: true } r ? r.Value!.Block : null;

        // the one pending service call, and the check-in long poll
        private Task? _call; private Action? _onCall; private long _callFrame = -1;   // ⭐ CE-4794 — _callFrame: the frame the call was made on (StepLanding)
        private Task<Result<CheckInInfo>>? _wait; private CancellationTokenSource? _waitCts; private long _waitRetryAt;
        private string? _cursor;
        private CheckInInfo? _checkIn; private long _nextCheck;

        private SessionToken _session; private string _trainee = "";
        private StepRef? _step; private Briefing? _briefing; private string _scenarioPath = ""; private ContentRef? _content;
        private string _runId = "", _attemptId = ""; private int _attemptSeq;
        private bool _attemptStarted, _requested, _sawRequesting, _giveUp, _wasPlaying;
        private bool _sawDead, _respawning; private long _respawnRetryAt;   // ⭐ CE-4745 B-4 — his man died / the flow is getting him a new one on the same check-in
        private Guid _loadExercise, _loadRequest; private long _loadDeadline;
        private int _manNet; private IReadOnlyList<int> _devices = Array.Empty<int>(); private int _seatDevice; private double _simStart; private DateTime _startedUtc;
        private AttemptDraft? _draft;
        // ⭐ CE-6510 (§47) — the SELF episode path: the step's course and args (the stamp's), the host the flow keeps Live between courses, the course it started
        private string _course = ""; private string? _courseArgs; private string _hostRunId = "";
        private int _pointNet; private bool _resetSent; private double _resetDeadline; private Vector3 _resetAt;
        private bool _hostKept; private string _keptHostPath = ""; private Guid _keptHostExercise; private Guid _episodeId; private bool _stopSent; private long _stopDeadline;

        public TrainingFlow(string stationId, LocalSeat seat, TrainingFlowEnv env)
        {
            if (string.IsNullOrWhiteSpace(stationId)) throw new ArgumentException("the stations.json id of the station is required", nameof(stationId));
            Station = stationId; _seat = seat ?? throw new ArgumentNullException(nameof(seat)); _env = env ?? throw new ArgumentNullException(nameof(env));
            _now = env.NowMs ?? (() => Environment.TickCount64);
            _sequence = new ScenarioLoadSequence(env.Send, env.State);
        }

        public TrainingFlowSnapshot Snapshot() => new(State, Mode, Station, _checkIn?.CheckIn, _session.Value is { Length: > 0 } s ? s : null, _trainee.Length == 0 ? null : _trainee,
                                                      _scenarioPath.Length == 0 ? null : _scenarioPath, RunId, AttemptId, LastRefusal, Verdict);

        // ═══════════════════════════════════════════ the frame ═══════════════════════════════════════════

        public void Tick()
        {
            PollCall();
            PollPreview();
            if (_now() >= _nextFlush) FlushSpool();
            if (_sequence.IsWaitingForIdle) _sequence.Pump();
            // ⭐⭐⭐ CE-4746 B-1 (DESIGN_Training_Data_And_Rules.md §46) — DEAF while the world shows a recording (a review, an AAR, a listening replay): the flow is ticked from the editor's update, NOT from the
            // brains' toggle group, so it would judge the REPLAYED world (a reviewed moment before his member instance ⇒ "gone" ⇒ an Aborted attempt, recorded). The one flag every world writer reads (§12l).
            // The check-in long poll's task is not world: it runs on, and is read again when the world is live.
            if (_env.World() is { } shown && Fdp.Toolkit.Replay.ReplayState.IsActive(shown)) return;
            switch (State)
            {
                case TrainingFlowState.Idle: TickIdle(); break;
                case TrainingFlowState.Loading: TickLoading(); break;
                case TrainingFlowState.WaitingLive: TickWaitingLive(); break;
                case TrainingFlowState.Spawning: TickSpawning(); break;
                case TrainingFlowState.Running: TickRunning(); break;
                case TrainingFlowState.OnSite: TickOnSite(); break;
                case TrainingFlowState.Starting: TickStarting(); break;
                case TrainingFlowState.Stopping: TickStopping(); break;
                case TrainingFlowState.Resetting: TickResetting(); break;
                case TrainingFlowState.Debriefing: AskPreview(); break;
                case TrainingFlowState.Unloading: if (_env.State() == ClusterState.Idle) State = TrainingFlowState.Choosing; break;
            }
            if (_checkIn is not null && Mode == TrainingFlowMode.InstructorLed) CheckStillOpen();
        }

        // ⭐ CE-4727 MR-2 — what the spool kept while the service was away is resent every few seconds once it is back (SP-2 resends at the next record too, but a station that
        // just waits for the next step would never reach it). Off the frame: FlushAsync runs on the pool; an empty spool costs one timestamp compare per tick.
        private const long FlushMs = 5_000;
        private long _nextFlush; private Task? _flush;

        private void FlushSpool()
        {
            _nextFlush = _now() + FlushMs;
            if (_flush is { IsCompleted: false }) return;
            if (_env.Service() is SpoolingTrainingService spool && spool.Pending > 0) _flush = spool.FlushAsync();
        }

        private void PollCall()
        {
            // ⭐ CE-4794 (Time Architecture §17.y.1) — in Deterministic mode a call's answer lands by the next step, waited for there (StepLanding, the one rule)
            if (_call is null || !Fdp.Core.Jobs.StepLanding.MayLand(_call, _callFrame, _env.World())) return;
            var then = _onCall; _call = null; _onCall = null;
            then?.Invoke();
        }

        // ⭐ cross-lane (ui lane, the debrief preview): the scenario path's proficiency change, asked ONCE when the attempt is judged — the episode path already does (EpisodePreview).
        // ⛔ Its own polled task, not the one call slot: CloseDebrief must never answer "a call is pending" because a read is still out.
        /// <summary>What the attempt will change in his progress (the debrief's proficiency line); null until the service answers, cleared when a new attempt starts.</summary>
        public AttemptPreview? Preview { get; private set; }
        private Task<Result<AttemptPreview>>? _previewTask; private bool _previewAsked;

        private void AskPreview()
        {
            if (_previewAsked || _draft is null || !_attemptStarted || _env.Service() is not { } service) return;
            _previewAsked = true;
            _previewTask = service.PreviewAsync(_session, _draft);
        }

        private void PollPreview()
        {
            if (_previewTask is not { IsCompleted: true } t) return;
            _previewTask = null;
            if (t.IsCompletedSuccessfully && t.Result.Ok) Preview = t.Result.Value;
        }

        private bool Call<T>(Task<Result<T>> task, Action<Result<T>> then)
        {
            if (_call is not null) return false;
            _call = task; _callFrame = Fdp.Core.Jobs.StepLanding.FrameOf(_env.World());
            _onCall = () => then(task.IsCompletedSuccessfully ? task.Result : Result<T>.Fail(RefusalCode.Unavailable, "The training server cannot be reached."));
            return true;
        }

        // ═══════════════════════════════════════════ arriving ═══════════════════════════════════════════

        private void TickIdle()
        {
            if (_wait is not null)
            {
                if (_wait.IsCompleted) OnWait();
                return;
            }
            if (!ListenForCheckIns || _checkIn is not null || _call is not null || _now() < _waitRetryAt) return;
            if (_env.Service() is not { } service) return;
            _waitCts = new CancellationTokenSource();
            _wait = service.WaitCheckInAsync(Station, _cursor, _waitCts.Token);
        }

        /// <summary>
        /// ⭐ CE-4794 (Time Architecture §17.y.1) — the check-in long poll is armed long before the check-in that completes it, so no step rule can pin it; the ONE
        /// wall-chosen hop is the pool's (the embedded service's <c>Task.Run</c> proxy over the core's waiter). A caller that has just made an ACCEPTED check-in at
        /// this station synchronously (the scenario's <c>checkIn</c> row) settles that hop here, bounded, so the flow lands it on its next tick — a fixed frame.
        /// </summary>
        public void SettleCheckInWait(int timeoutMs = 2000)
        {
            if (_wait is { } wait) System.Threading.SpinWait.SpinUntil(() => wait.IsCompleted, timeoutMs);
        }

        /// <summary>⭐ CE-4775 — the sentence a check-in after the end is refused with (also the check-out's reason).</summary>
        public const string ExerciseEndedSentence = "the exercise has ended";

        private void OnWait()
        {
            var task = _wait!; _wait = null; _waitCts?.Dispose(); _waitCts = null;
            if (!task.IsCompletedSuccessfully) { _waitRetryAt = _now() + RetryMs; return; }
            var r = task.Result;
            if (!r.Ok) { if (r.Refusal!.Code != RefusalCode.Unavailable) { LastRefusal = r.Refusal.Message; LastRefusalCode = r.Refusal.Code.ToString(); } _waitRetryAt = _now() + RetryMs; return; }
            var info = r.Value!;
            _cursor = info.CheckIn;                              // the cursor: the last check-in this flow HANDLED (a lost answer is delivered again, never skipped)
            // ⭐ CE-4750 (backend, cross-lane) — a CABIN has one seat per POSITION, each bound to the same cabin id: a seat takes only the check-in for ITS
            //   position (the position's seat number = this seat's station index; a catalogue with node ids gives node | seat << 16, one without the bare seat)
            if (info.Position is { } pos && SeatOf(pos.SeatStation) != _seat.Station.Index) { _waitRetryAt = _now(); return; }
            // ⭐ CE-4775 (§17 HC-3) — a SCENARIO check-in after the exercise ENDED is refused: not spawned, and answered by checking him out with the reason
            //   (the service accepted it before the flow saw it — the flow is the only place that knows the exercise's phase). ⛔ Not the episode path (E-68).
            if (_env.World() is { } ended && ExerciseResult.PhaseOf(ended) == ExercisePhase.Ended)
            {
                LastRefusal = ExerciseEndedSentence; LastRefusalCode = nameof(RefusalCode.ExerciseEnded);
                if (_env.Service() is { } svc && !Call(svc.CheckOutAsync(info.CheckIn, ExerciseEndedSentence), _ => { })) _ = svc.CheckOutAsync(info.CheckIn, ExerciseEndedSentence);
                _waitRetryAt = _now();
                return;
            }
            _checkIn = info; Mode = TrainingFlowMode.InstructorLed;
            _session = new SessionToken(info.SessionId); _trainee = info.Trainee.Key;
            ResetRun();
            LastRefusal = "";
            State = TrainingFlowState.WaitingLive;
        }

        /// <summary>The seat number of a cabin position's seat station (the high 16 bits when it carries the node, else the bare number).</summary>
        private static int SeatOf(long seatStation) => seatStation > 0xFFFF ? (int)((ulong)seatStation >> 16) : (int)seatStation;

        private void CancelWait()
        {
            if (_wait is null) return;
            try { _waitCts?.Cancel(); } catch (ObjectDisposedException) { }
            _wait = null; _waitCts = null;
        }

        /// <summary>Self-training (FL-1): the trainee logs in at this station. Null when asked, else why not.</summary>
        public string? LogIn(string militaryId, string pin) => LogIn(militaryId, pin, null);

        /// <summary>⭐ trainee §19a.3 RP-2 — <paramref name="replicas"/>: the rack replicas he ticked on T1; kept for the session (every Start's self check-in carries them), forgotten at log-out.</summary>
        public string? LogIn(string militaryId, string pin, string[]? replicas)
        {
            if (State != TrainingFlowState.Idle || _checkIn is not null) return $"the station is {State}" + (_checkIn is not null ? " with a check-in" : "");
            if (_call is not null || _env.Service() is not { } service) return "the training service is not ready";
            CancelWait();
            _militaryId = militaryId; _pickedReplicas = replicas is { Length: > 0 } ? (string[])replicas.Clone() : Array.Empty<string>();
            ListenForCheckIns = false;   // a self-training session is the station's one session (FL-6): the poll resumes at log-out
            return Call(service.LogInAsync(militaryId, pin, Station), r =>
            {
                if (!r.Ok) { LastRefusal = r.Refusal!.Message; LastRefusalCode = r.Refusal.Code.ToString(); ListenForCheckIns = true; return; }
                _session = r.Value!.Token; _trainee = r.Value.Trainee.Key; Mode = TrainingFlowMode.Self; LastRefusal = ""; State = TrainingFlowState.Choosing;
            }) ? null : "a call is pending";
        }

        /// <summary>Back to Idle and the check-in poll.</summary>
        public string? LogOut()
        {
            if (State != TrainingFlowState.Choosing) return $"the station is {State}";
            if (_call is not null || _env.Service() is not { } service) return "a call is pending";
            var token = _session;
            void Done() { DropKeptHost(); _session = default; _trainee = ""; _selfCheckIn = null; _selfCheckInInfo = null; _pickedReplicas = Array.Empty<string>(); _selfCheckInAsked = false; Mode = TrainingFlowMode.None; State = TrainingFlowState.Idle; ListenForCheckIns = true; ResetRun(); }
            // his check-in (made for the run) is closed first — that also ends his session; otherwise the log-out does
            return (_selfCheckIn is { } ci ? Call(service.CheckOutAsync(ci, "logged out"), _ => Done()) : Call(service.LogOutAsync(token), _ => Done())) ? null : "a call is pending";
        }

        /// <summary>
        /// Choosing → Briefing: the briefing of <paramref name="step"/> (a scenario step only). ⭐ CE-4727 MR-3 (R-4) — a GUIDED plan offers only its first recommendation: any other step is
        /// refused with <see cref="RefusalCode.Guided"/> and the sentence names the recommended one (the offer is asked of the service first, so the station and the rule agree).
        /// </summary>
        public string? Choose(StepRef step)
        {
            if (State != TrainingFlowState.Choosing) return $"the station is {State}";
            if (NeedsStickInput(step)) { LastRefusal = NeedsSticksText; LastRefusalCode = nameof(RefusalCode.StepLocked); return NeedsSticksText; }   // ⭐ CE-2514 DT4-6 (DC-7): a stick step is not offered to a station with no pad
            if (_repeatDraw is not null && _repeatStep != step) _repeatDraw = null;   // ⭐ CE-2515 B — a repeated draw belongs to the step it came from
            if (_call is not null || _env.Service() is not { } service) return "a call is pending";
            if (_env.Host()?.Store.Plan(step.Plan) is { Ok: true, Value.Guided: true })
                return Call(service.GetOfferAsync(_session, null!), r =>
                {
                    if (!r.Ok) { LastRefusal = r.Refusal!.Message; LastRefusalCode = r.Refusal.Code.ToString(); return; }
                    var first = r.Value!.Recommended.FirstOrDefault(x => x.Step.Plan == step.Plan);
                    if (first is not null && first.Step.Step != step.Step)
                    {
                        LastRefusal = $"This plan is guided: do {first.Step.Step} next ({first.Reason}).";
                        LastRefusalCode = nameof(RefusalCode.Guided);
                        return;
                    }
                    RequestBriefing(service, step);
                }) ? null : "a call is pending";
            return RequestBriefing(service, step) ? null : "a call is pending";
        }

        /// <summary>⭐ CE-6510 (§47 SE-2) — why an episode step is refused on a host that has no master.</summary>
        public const string EpisodeRefusal = "this host cannot start an episode";

        private bool RequestBriefing(ITrainingService service, StepRef step) =>
            Call(service.GetBriefingAsync(_session, step), r =>
            {
                if (!r.Ok) { LastRefusal = r.Refusal!.Message; LastRefusalCode = r.Refusal.Code.ToString(); return; }
                if (r.Value!.Run is EpisodeRunStamp ep)
                {
                    // ⭐ CE-6510 (§47 SE-2) — an EPISODE step: its HOST is what loads (_scenarioPath), its course and args are kept for the start. A host with no master cannot start one: refused WITH the reason
                    if (_env.ManageEpisode is null) { LastRefusal = EpisodeRefusal; LastRefusalCode = ""; return; }
                    if (ep.Host.Path.Length == 0) { LastRefusal = "the episode step names no host scenario"; return; }
                    _step = step; _briefing = r.Value; _scenarioPath = ep.Host.Path; _content = ep.Host; _course = ep.Course.Path;
                    _courseArgs = ep.Args is { ValueKind: System.Text.Json.JsonValueKind.Object } a ? a.GetRawText() : null;
                    LastRefusal = ""; LastRefusalCode = ""; State = TrainingFlowState.Briefing;
                    return;
                }
                if (r.Value!.Run is not ScenarioRunStamp stamp) { LastRefusal = "only scenario steps run at a station in this build"; return; }
                _step = step; _briefing = r.Value; _scenarioPath = stamp.Scenario.Path; _content = stamp.Scenario; _course = ""; _courseArgs = null; LastRefusal = ""; LastRefusalCode = "";
                State = TrainingFlowState.Briefing;
            });

        /// <summary>⭐ CE-4726c (§34 FC-1/FC-2) — <see cref="Choose(StepRef)"/> by step id (<c>"N-1"</c>): the first plan of the store that holds a step of that id. Null when asked, else why not.</summary>
        public string? Choose(string stepId)
        {
            if (string.IsNullOrWhiteSpace(stepId)) return "a step id is required";
            if (_env.Host() is not { } host) return "the training host is not ready";
            var mine = host.Store.Trainee(_trainee) is { Ok: true } t ? t.Value!.Plans : Array.Empty<string>();
            foreach (var plan in host.Store.Plans().OrderBy(p => mine.Contains(p.Id) ? 0 : 1).ThenBy(p => p.Id, StringComparer.Ordinal))
                foreach (var part in plan.Parts)
                    foreach (var st in part.Steps)
                        if (st.Id == stepId) return Choose(new StepRef(plan.Id, plan.Version, stepId));
            return $"no plan holds a step '{stepId}'";
        }

        public string? Back()
        {
            if (State != TrainingFlowState.Briefing) return $"the station is {State}";
            State = TrainingFlowState.Choosing;
            return null;
        }

        /// <summary>Briefing → Loading: the step's scenario is loaded LIVE through the editor's master (a fresh <c>ExerciseId</c> — the run id).</summary>
        public string? Start()
        {
            if (State != TrainingFlowState.Briefing || _briefing is null) return $"the station is {State}";
            if (_briefing.GateReason is { } gate)
            {
                // ⭐ CE-4727 — a gated rehearsal / locked step: the station shows the reason with the code (the offer's own state says which)
                LastRefusal = gate;
                LastRefusalCode = StepGateCode();
                return gate;
            }
            if (_course.Length > 0 && _hostKept && _keptHostPath == _scenarioPath && _env.State() == ClusterState.OperatingLive && _env.ExerciseId() == _keptHostExercise
                && _seat.Flow.State == DeployFlowState.Playing)
            {
                // ⭐ CE-6510 (§47 SE-3 / SE-6, P-3) — the host is still Live with his man on it: no reload. His last course is still in the world ⇒ stop it first
                _stopSent = false; Verdict = null; _draft = null; _attemptId = ""; _attemptStarted = false; Preview = null; _previewTask = null; _previewAsked = false; ReviewAt = null; EpisodeDebrief = null;
                LastRefusal = "";
                _resetSent = false; State = EpisodeInWorld(_env.World()) ? TrainingFlowState.Stopping : TrainingFlowState.Resetting;   // ⭐ CE-6512 — the lane reset comes after the course is gone, whether or not a stop was needed
                return null;
            }
            ReleaseKeptHost();   // ⭐ CE-6510 — another host / a scenario step: the kept host's world goes first (the load sequence unloads before it loads)
            ResetEpisodes();
            var intent = ScenarioLoadSequence.LiveLoadIntent(_scenarioPath, startPaused: false);
            _loadExercise = (Guid)intent.ExerciseId; _loadRequest = intent.TransactionId; _loadDeadline = _now() + LoadTimeoutMs;
            ResetRun(keepStep: true);   // the briefing's step and scenario are what we are about to load
            _sequence.Request(intent);
            LastRefusal = "";
            State = TrainingFlowState.Loading;
            return null;
        }

        /// <summary>⭐ CE-6510 — the host kept Live between courses is let go: his man leaves through the seat (the world goes with the next unload / load).</summary>
        /// <summary>⭐ CE-6510 follow-up — whether the flow holds a host Live between episode courses (his man stands on it).</summary>
        public bool HoldsHost => _hostKept;

        /// <summary>⭐ CE-4817 (BR-7) — the episode this run's course was started as (a self episode step); <see cref="Guid.Empty"/> on the scenario path. The engagement debrief takes only the rows and records of this run.</summary>
        public Guid EpisodeId => _course.Length > 0 ? _episodeId : Guid.Empty;

        /// <summary>⭐ CE-6510 follow-up — the ONE way a kept host goes: his man leaves through the seat and the world is unloaded. LogOut and the station's close call it. ⛔ Not from <see cref="Dispose"/>: a seat reset disposes flows and an unload there could race a load.</summary>
        public void DropKeptHost()
        {
            if (!_hostKept) return;
            ReleaseKeptHost(); _env.Send(ScenarioLoadSequence.UnloadIntent());
        }

        private void ReleaseKeptHost()
        {
            if (!_hostKept) return;
            _hostKept = false; _episodeId = Guid.Empty; _stopSent = false;
            if (_seat.Flow.State is DeployFlowState.Playing or DeployFlowState.TakingControl) _seat.Flow.Leave();
        }

        /// <summary>⭐ CE-2514 DT4-6 (drone §9.10 DC-7) — the sentence a stick step shows (and is refused with) while the station has no pad.</summary>
        public const string NeedsSticksText = "needs stick input";

        /// <summary>The station has no pad (the host reports it; a host that reports nothing never locks).</summary>
        public bool NoPad => _env.PadConnected is { } pad && !pad();

        /// <summary>True when <paramref name="step"/> is marked <c>needsSticks</c> in its plan and this station has no pad.</summary>
        public bool NeedsStickInput(StepRef step) => NoPad && StepNeedsSticks(step);

        private bool StepNeedsSticks(StepRef step) =>
            _env.Host()?.Store.Plan(step.Plan) is { Ok: true } p && p.Value!.Parts.SelectMany(x => x.Steps).Any(s => s.Id == step.Step && s.NeedsSticks);

        /// <summary>⭐ CE-4851 — how the attempt of <paramref name="episode"/> (Guid.Empty = the flow's own draft) was flown, for the drone debrief's header: the drawn variant, the input, and why it does not count (the service's own rule).</summary>
        public Hrot.UI.Common.Panels.DebriefAttempt? AttemptNote(Guid episode)
        {
            var draft = episode != Guid.Empty && AttemptOf(episode) is { } ep ? ep.Draft : _draft;
            if (draft is null) return null;
            string input = draft.Input ?? "";
            return new Hrot.UI.Common.Panels.DebriefAttempt((draft.Run as EpisodeRunStamp)?.Variant, input, _step is { } st ? Hrot.Training.TrainingService.UncountedFor(StepNeedsSticks(st), input) : "");
        }

        /// <summary>RehearsalGated when the offer says the chosen step is gated, else StepLocked.</summary>
        private string StepGateCode()
        {
            if (_step is { } st && _env.Host()?.Core.OfferOf(_trainee) is { Ok: true } offer
                && offer.Value!.Steps.FirstOrDefault(x => x.Step.Plan == st.Plan && x.Step.Step == st.Step) is { } os)
                return os.Open == StepOpen.Gated ? nameof(RefusalCode.RehearsalGated) : nameof(RefusalCode.StepLocked);
            return nameof(RefusalCode.StepLocked);
        }

        private void TickLoading()
        {
            if (_env.State() == ClusterState.OperatingLive && _env.ExerciseId() == _loadExercise) { BeginSpawn(); return; }
            if (_env.LoadFailed(_loadRequest) is { } why) { FailSpawn("the scenario did not load: " + why); return; }
            if (_now() > _loadDeadline) FailSpawn("the scenario did not load in time");
        }

        /// <summary>⭐ backend (CE-4732 scenarios) — the loaded scenario's PATH under the NAS <c>scenarios/</c> (what the header catalogue reads), from the load's
        /// NAME: a scenario is loaded by its LEAF name at any depth (CE-4360, <see cref="Fdp.Toolkit.Orchestration.ScenarioFolderIndex"/> — the one resolver), so
        /// <c>tr-checkin-spawn</c> is <c>tests/tr-checkin-spawn</c>. A name that is already a path, or that the index does not know, stays as it is.</summary>
        private string ScenarioPathOf(string name)
        {
            if (name.Contains('/') || _env.Host() is not { } host) return name;
            string root = System.IO.Path.Combine(host.ContentRoot, "scenarios");
            return Fdp.Toolkit.Orchestration.ScenarioFolderIndex.Find(root, name) is { } dir
                ? System.IO.Path.GetRelativePath(root, dir).Replace(System.IO.Path.DirectorySeparatorChar, '/')
                : name;
        }

        private void TickWaitingLive()
        {
            if (_env.State() == ClusterState.OperatingLive && _env.LoadedScenario() is { Length: > 0 } name) { _scenarioPath = ScenarioPathOf(name); BeginSpawn(); }
        }

        // ═══════════════════════════════════════════ spawning (FL-2) and running (FL-3) ═══════════════════════════════════════════

        private void BeginSpawn()
        {
            _runId = _hostRunId = RunIds.Scenario(_env.ExerciseId());   // ⛔ no ScenarioSession counter exists: the load's ExerciseId is the run (FL-3)
            if (_env.Host() is not { } host) { FailSpawn("no training host"); return; }
            if (Mode == TrainingFlowMode.InstructorLed)
            {
                _step = FindStep(host, _scenarioPath, _trainee);   // none ⇒ a free exercise: no attempt is kept
                _content = host.Catalogue.Scenario(_scenarioPath) is { } sc ? new ContentRef(_scenarioPath, sc.TrainingVersion, sc.ContentHash) : new ContentRef(_scenarioPath, 0, "");
            }
            _requested = false; _sawRequesting = false;
            State = TrainingFlowState.Spawning;
        }

        /// <summary>The plan step of the trainee whose scenario is <paramref name="path"/> (null = none).</summary>
        private static StepRef? FindStep(TrainingHost host, string path, string traineeKey)
        {
            var t = host.Store.Trainee(traineeKey);
            if (!t.Ok) return null;
            foreach (string planId in t.Value!.Plans)
            {
                var p = host.Store.Plan(planId);
                if (!p.Ok) continue;
                foreach (var part in p.Value!.Parts)
                    foreach (var st in part.Steps)
                        if ((st.Run?.Scenario ?? st.Scenario) == path) return new StepRef(p.Value.Id, p.Value.Version, st.Id);
            }
            return null;
        }

        private void TickSpawning()
        {
            var sf = _seat.Flow;
            if (!_requested)
            {
                if (Mode == TrainingFlowMode.Self && _selfCheckIn is null)   // TST-8: the deploy server spawns only a man whose check-in the service confirms open here: the self-trainee's own, made now (it reuses his login session)
                {
                    if (!_selfCheckInAsked && _call is null && _env.Service() is { } svc)
                    {
                        _selfCheckInAsked = true;
                        Call(svc.CheckInAsync(new CheckInRequest($"flow-{Station}-{++_selfRequests}", Station, _militaryId, null, _pickedReplicas, null, CheckInMode.SelfTraining)), r =>
                        {
                            if (r.Ok) { _selfCheckIn = r.Value!.CheckIn; _selfCheckInInfo = r.Value; } else FailSpawn("check-in refused: " + r.Refusal!.Message);
                        });
                    }
                    return;
                }
                if (sf.State != DeployFlowState.Choosing) return;   // the seat reads the server's offers first
                if (!TryFindSpawn(out var side, out int roleNet, out int pointNet, out string why)) { FailSpawn(why); return; }
                _pointNet = pointNet;   // ⭐ CE-6512 — the lane's point, kept for the reset between two courses
                if (_course.Length > 0 && _siteNet == 0) { FailSpawn("the host's start is not at a site: an episode needs one"); return; }   // ⭐ CE-6510 (§47 SE-4)
                // ⭐ CE-4750 (backend, cross-lane) — a CABIN check-in (it names a position): the man is seated in the cabin's vehicle and OPERATES his position's
                //   seat device; never possessed (TST-10). The vehicle: the station's type, at its spawn point for this scenario (made by the first in)
                if (_checkIn?.Position is { } position)
                {
                    var cabinDef = _env.Host()?.Stations.Station(_checkIn.Station);
                    // ⭐ CE-6658 — a scenario the cabin's map does not list uses the course's own start (the training block's `start`, `pointNet`): the vehicle is made there and the
                    //   men take its site (E-23). ⛔ 0 made the vehicle anywhere and left the men with no site, so no course's site evaluation counted them.
                    int vehicleSpawn = cabinDef?.Vehicle?.Spawn is { } spawns && spawns.TryGetValue(_scenarioPath, out var key) ? NetOfRefKey(key) : pointNet;
                    if (!sf.RequestCabin(side, roleNet, _trainee, _checkIn.CheckIn, _checkIn.Station, position.VehicleSeat, cabinDef?.Vehicle?.Type ?? 0, vehicleSpawn, DevicesOf(_checkIn ?? _selfCheckInInfo)))
                    { FailSpawn("the deploy flow refused the cabin request"); return; }
                    _requested = true; return;
                }
                if (!sf.RequestTraining(side, roleNet, pointNet, _trainee, _checkIn?.CheckIn ?? CheckInOfSelf(), DevicesOf(_checkIn ?? _selfCheckInInfo))) { FailSpawn("the deploy flow refused the request"); return; }
                _requested = true; return;
            }
            if (sf.State is DeployFlowState.Requesting or DeployFlowState.TakingControl) _sawRequesting = true;
            if (sf.State == DeployFlowState.Playing)
            {
                _manNet = sf.UnitNetId; _devices = sf.DeviceNetIds; _seatDevice = sf.SeatDeviceNetId; _wasPlaying = true;
                if (_siteNet != 0 && Mode == TrainingFlowMode.Self && _course.Length > 0 && !_respawning)
                {
                    // ⭐ CE-6510 (§47 SE-4) — a SELF episode step spawned at a site: the host stays Live between courses; the flow sends the ONE start next tick
                    _sawDead = false; _manSubject = ""; _hostKept = true; _keptHostPath = _scenarioPath; _keptHostExercise = _env.ExerciseId(); _stopSent = false; _episodeId = Guid.Empty;
                    State = TrainingFlowState.Starting;
                    return;
                }
                if (_siteNet != 0 && (Mode == TrainingFlowMode.InstructorLed || (Mode == TrainingFlowMode.Self && _course.Length > 0))) { _sawDead = false; _respawning = false; _manSubject = ""; State = TrainingFlowState.OnSite; return; }   // ⭐ CE-4745: also the way back from a respawn — the attempts are kept   // ⭐ CE-4776 — spawned ONCE; no attempt now: each member instance of his is one (TickOnSite)
                BeginAttempt();
                State = TrainingFlowState.Running;
                return;
            }
            if (_sawRequesting && sf.State == DeployFlowState.Choosing) FailSpawn(sf.LastRefusal.Length > 0 ? sf.LastRefusal : "the server refused the trainee");
        }

        /// <summary>A self-training session has no outside check-in; the deploy server needs ONE confirmed open at this station (TST-8) — the flow's own, made through the service.</summary>
        /// <summary>⭐ CE-4726c (§34 FC-4) — each replica of the check-in becomes a device request: its type, the replica id, the check-in's params for it, and the type's default seat (−1 = the first free carry station that accepts it).</summary>
        internal static List<DeployDeviceWire>? DevicesOf(CheckInInfo? checkIn)
        {
            if (checkIn?.Replicas is not { Length: > 0 } replicas) return null;
            var list = new List<DeployDeviceWire>(replicas.Length);
            foreach (var r in replicas)
                list.Add(new DeployDeviceWire { TkbType = r.DeviceType, Replica = r.Id, ParamsJson = r.Params is { } p && p.ValueKind == System.Text.Json.JsonValueKind.Object ? p.GetRawText() : "", Seat = -1,
                                                WeaponTkbType = r.Weapon ?? 0, LinkTo = -1, LinkTo2 = -1, Controls = ControlsOf(checkIn, r) });   // ⭐ CE-3510 (RW-3) — the weapon the replica stands for, made in his hands
            // ⭐ CE-4737 (stations §23 LK-2) — the check-in's links become indexes into THIS request's devices, on both ends (the service already checked the pairs)
            if (checkIn.Links is { Length: > 0 } links)
                foreach (var pair in links)
                {
                    int a = Array.FindIndex(replicas, x => x.Id == pair[0]), b = Array.FindIndex(replicas, x => x.Id == pair[1]);
                    if (a < 0 || b < 0 || a == b) continue;
                    AddLink(list, a, b); AddLink(list, b, a);
                }
            return list;
        }

        /// <summary>⭐ CE-2522 (stations §24 PK-1a / PK-1b) — the wire's <c>Controls</c> for replica <paramref name="r"/>: the drone the check-in names for it (&gt; 0); a drone station with NO entry asks for the scenario's only drone (−1); any other replica 0.</summary>
        internal static long ControlsOf(CheckInInfo checkIn, ReplicaInfo r)
        {
            if (checkIn.Controls is { Length: > 0 } picks)
                for (int i = 0; i < picks.Length; i++) if (picks[i].Replica == r.Id) return picks[i].Entity;
            return r.Kind == DroneStationKind ? -1 : 0;
        }

        /// <summary>The replica kind a drone ground station has (<c>training/equipment/replicas.json</c>).</summary>
        public const string DroneStationKind = "droneStation";

        /// <summary>
        /// ⭐ CE-2522 (stations §24 PK-1e) — the line a drone station's pairing shows, READ BACK from the world (<c>OperatedDrones.Of(his man)</c>, the ONE trainee → drone path), so it cannot disagree with what was written:
        /// <c>paired: &lt;drone's name&gt;</c> or <c>unpaired: …</c>; empty when the check-in has no drone station or his man is not deployed yet. Cue <c>flow(n).pairing</c>.
        /// </summary>
        public string Pairing
        {
            get
            {
                var info = _checkIn ?? _selfCheckInInfo;
                if (info?.Replicas is not { Length: > 0 } rs || _manNet == 0 || _env.World() is not { } world) return "";
                bool station = false;
                foreach (var r in rs) if (r.Kind == DroneStationKind) { station = true; break; }
                if (!station) return "";
                var man = new Fdp.Toolkit.Replication.EntityRef(_manNet).Resolve(world);
                var drone = Fdp.Toolkit.Behavior.Devices.OperatedDrones.Of(world, man);
                if (drone.IsNull) return "unpaired: pair it in the device form";
                string name = world.IsComponentTypeRegistered<EntityInfo>() && world.HasComponent<EntityInfo>(drone) ? world.GetComponentRO<EntityInfo>(drone).Name.ToString() : "";
                return "paired: " + (name.Length > 0 ? name : "#" + Fdp.Toolkit.Replication.Services.NetworkIdResolver.RuntimeNetworkIdOf(world, drone));
            }
        }

        private static void AddLink(List<DeployDeviceWire> list, int from, int to)
        {
            var d = list[from];
            if (d.LinkTo < 0) d.LinkTo = (sbyte)to; else d.LinkTo2 = (sbyte)to;
            list[from] = d;
        }

        private string CheckInOfSelf() => _selfCheckIn ?? "";
        /// <summary>⭐ RP-3 — the self check-in's answer (its replicas RESOLVED): one <see cref="DevicesOf"/> serves both modes.</summary>
        private CheckInInfo? _selfCheckInInfo; private string[] _pickedReplicas = Array.Empty<string>();
        /// <summary>The rack replicas picked at log-in (RP-2), for the station's T4 weapon line.</summary>
        public IReadOnlyList<string> PickedReplicas => _pickedReplicas;
        /// <summary>The service's station / replica catalogue the flow already uses (the T1 rack list reads it); null before the host is up.</summary>
        public Hrot.Training.IStationCatalog? Catalogue => _env.Host()?.Stations;
        private string? _selfCheckIn; private bool _selfCheckInAsked; private string _militaryId = ""; private int _selfRequests;

        private bool TryFindSpawn(out ForceId side, out int roleNet, out int pointNet, out string why)
        {
            side = ForceId.Neutral; roleNet = pointNet = 0; why = ""; _siteNet = 0;
            var world = _env.World();
            var host = _env.Host();
            if (world is null || host is null) { why = "no world"; return false; }
            var block = host.Headers.Resolve(_scenarioPath);
            if (!block.Ok) { why = block.Refusal!.Message; return false; }
            string role = block.Value!.Block.Role ?? "";
            string start = block.Value.Block.Start is { ValueKind: System.Text.Json.JsonValueKind.String } st ? st.GetString()!.TrimStart('@') : "";
            // ⭐ CE-4745 B-7 (§45, stations §8) — the STATION's own spawn point for this scenario wins over the header's: two stations, two points
            if (host.Stations.Station(_checkIn?.Station ?? Station) is { Spawns: { } stationSpawns } && stationSpawns.TryGetValue(_scenarioPath, out var stationStart) && stationStart.TrimStart('@') is { Length: > 0 } own) start = own;
            if (role.Length == 0) { why = "the scenario's training block names no role"; return false; }
            if (!world.IsComponentTypeRegistered<DeployRole>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) { why = "this node has no deploy roles"; return false; }
            foreach (var e in world.Query().With<DeployRole>().With<NetworkIdentity>().Build())
            {
                ref readonly var r = ref world.GetComponentRO<DeployRole>(e);
                if (!string.Equals(r.Name.ToString(), role, StringComparison.Ordinal)) continue;
                side = r.Side; roleNet = world.GetComponentRO<NetworkIdentity>(e).Value; break;
            }
            if (roleNet == 0) { why = $"the scenario has no deploy role '{role}'"; return false; }
            if (start.Length > 0)
            {
                if (!world.IsComponentTypeRegistered<RefKey>() || !world.IsComponentTypeRegistered<SpawnArea>()) { why = "this node has no spawn points"; return false; }
                foreach (var e in world.Query().With<SpawnArea>().With<RefKey>().With<NetworkIdentity>().Build())
                    if (world.GetComponentRO<RefKey>(e).Value.ToString() == start)
                    {
                        pointNet = world.GetComponentRO<NetworkIdentity>(e).Value;
                        _siteNet = world.GetComponentRO<SpawnArea>(e).Site.Ref.NetworkId;   // ⭐ CE-4776 (§43 OS-3) — a spawn point WITH a site takes the episode path; none = today's scenario path
                        break;
                    }
                if (pointNet == 0) { why = $"the scenario has no spawn point '@{start}'"; return false; }
            }
            return true;
        }

        /// <summary>The network id of the entity whose <c>RefKey</c> is <paramref name="key"/> (a leading <c>@</c> allowed); 0 when none.</summary>
        private int NetOfRefKey(string key)
        {
            var world = _env.World();
            string k = key.TrimStart('@');
            if (world is null || k.Length == 0 || !world.IsComponentTypeRegistered<RefKey>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return 0;
            foreach (var e in world.Query().With<RefKey>().With<NetworkIdentity>().Build())
                if (world.GetComponentRO<RefKey>(e).Value.ToString() == k) return world.GetComponentRO<NetworkIdentity>(e).Value;
            return 0;
        }

        private void BeginAttempt()
        {
            _attemptSeq++;
            _env.ResetInput?.Invoke();   // ⭐ CE-2514 (DT4-5) — a run begins: how it is flown is read from here on
            var world = _env.World(); var host = _env.Host();
            // the flow's counter restarts with the editor, the service's store does not: the training clock's minute makes the id unique across editor lifetimes (a verify run's clock is frozen, its store fresh)
            _attemptId = $"att-{Station}-{(host?.Clock.UtcNow ?? DateTime.UtcNow):yyMMddHHmmss}-{_attemptSeq:0000}";
            _simStart = world is null ? 0 : SimClockTime(world);
            _startedUtc = host?.Clock.UtcNow ?? DateTime.UtcNow;
            _attemptStarted = false;
            if (_step is not { } step || _env.Service() is not { } service || _content is null) return;   // a free exercise: the run is judged and shown, nothing is kept
            var stamp = new ScenarioRunStamp(_runId, _content);
            Call(service.StartAttemptAsync(_session, step, stamp, new AttemptId(_attemptId)), r =>
            {
                if (r.Ok) _attemptStarted = true; else { LastRefusal = "the attempt was not started: " + r.Refusal!.Message; LastRefusalCode = r.Refusal.Code.ToString(); }
            });
        }

        private static double SimClockTime(EntityRepository world) => Fdp.Toolkit.Time.SimClock.Of(world).TotalTime;

        private void FailSpawn(string why)
        {
            LastRefusal = why;
            _requested = false; _selfCheckInAsked = false;
            if (_respawning) { _sawRequesting = false; _respawnRetryAt = _now() + RetryMs; State = TrainingFlowState.OnSite; return; }   // ⭐ CE-4745 B-4: a refused respawn stays on the site and asks again after 2 s
            if (Mode == TrainingFlowMode.Self)
            {
                if (_env.State() != ClusterState.Idle) _env.Send(ScenarioLoadSequence.UnloadIntent());   // nothing started: the run's world goes
                State = _briefing is not null ? TrainingFlowState.Briefing : TrainingFlowState.Choosing;
            }
            else State = TrainingFlowState.Idle;   // instructor-led: the check-in stays held (the cursor has passed it); it is released when it closes
        }

        // ═══════════════════════════════════════════ running → the verdict (FL-4) → saving ═══════════════════════════════════════════

        /// <summary>⭐ CE-6685 — whether <see cref="GiveUp"/> would act now (the station screens draw their Give up button on this).</summary>
        public bool CanGiveUp => State == TrainingFlowState.Running
            || (State == TrainingFlowState.OnSite && Mode == TrainingFlowMode.Self && _course.Length > 0 && _episodeId != Guid.Empty && _env.ManageEpisode is not null);

        /// <summary>The trainee gives up: the attempt is recorded Aborted "gave up".</summary>
        public string? GiveUp()
        {
            if (State == TrainingFlowState.OnSite && Mode == TrainingFlowMode.Self && _course.Length > 0 && _episodeId != Guid.Empty && _env.ManageEpisode is { } manage)
            {
                // ⭐ CE-6510 — ending a SELF course by hand (an engagement has no end of its own): the §42 stop that CLOSES and JUDGES but removes nothing (Keep) — his attempt is judged by its EvaluationClose, as ever
                manage(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = new EpisodeSpec(new EpisodeId(_episodeId), null, null, null, null, false, Keep: true) });
                return null;
            }
            if (State != TrainingFlowState.Running) return $"the station is {State}";
            _giveUp = true;
            return null;
        }

        private void TickRunning()
        {
            var world = _env.World();
            if (world is null) return;
            if (_giveUp) { _draft = BuildDraft(world, aborted: true, "gave up"); State = TrainingFlowState.Debriefing; return; }
            if (ExerciseResult.PhaseOf(world) == ExercisePhase.Ended) { _draft = BuildDraft(world, aborted: false, "the exercise ended"); State = TrainingFlowState.Debriefing; return; }
            var sf = _seat.Flow;
            if (_wasPlaying && sf.State is DeployFlowState.Dead or DeployFlowState.Choosing) { _draft = BuildDraft(world, aborted: false, TraineeEvaluation.Died); State = TrainingFlowState.Debriefing; return; }
            WatchReplicas(world);
        }

        /// <summary>
        /// ⭐ CE-4737 (TST-16, the H-3 reply) — the station tells the service when a replica serving one of his devices goes silent and when it comes back
        /// (<c>ReportReplicaAsync(checkIn, replicaId, lost)</c>), from the device's own <see cref="Fdp.Toolkit.Behavior.Devices.DeviceInputBinding"/>.
        /// A replica that was never heard is not "lost" — only a heard → silent edge reports, and silent → heard after it. One call at a time (the flow's
        /// call slot); a change met while a call is pending is reported on a later tick. ⭐ 0 B per steady tick: index loops, a buffer sized once per run.
        /// </summary>
        private void WatchReplicas(EntityRepository world)
        {
            if (_devices.Count == 0 || (_checkIn?.CheckIn ?? _selfCheckIn) is not { Length: > 0 } checkIn || _env.Service() is not { } service) return;
            if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInputBinding>()) return;
            if (_replicaSaid.Length != _devices.Count) _replicaSaid = new byte[_devices.Count];
            for (int i = 0; i < _devices.Count; i++)
            {
                var e = new Fdp.Toolkit.Replication.EntityRef(_devices[i]).Resolve(world);
                if (e.IsNull || !world.HasComponent<Fdp.Toolkit.Behavior.Devices.DeviceInputBinding>(e)) continue;
                ref readonly var b = ref world.GetComponentRO<Fdp.Toolkit.Behavior.Devices.DeviceInputBinding>(e);
                byte now = b.NoSignal ? ReplicaSilent : ReplicaHeard;
                byte said = _replicaSaid[i];
                if (said == now) continue;
                if (said == ReplicaUnknown) { if (now == ReplicaHeard) _replicaSaid[i] = ReplicaHeard; continue; }   // first heard: not news; never heard: not lost
                if (Call(service.ReportReplicaAsync(checkIn, b.ReplicaId.ToString(), now == ReplicaSilent), static _ => { })) _replicaSaid[i] = now;
                return;   // one call at a time
            }
        }

        private const byte ReplicaUnknown = 0, ReplicaHeard = 1, ReplicaSilent = 2;
        private byte[] _replicaSaid = Array.Empty<byte>();   // per device of this run: what the service was last told

        private AttemptDraft BuildDraft(EntityRepository world, bool aborted, string reason)
        {
            var host = _env.Host();
            var entries = RulesReader.Read(world, includeAuthored: false);
            RulesReader.Entry? root = null;
            foreach (var e in TraineeDebrief.Roots(entries)) if (e.SubjectNetworkId == _manNet) { root = e; break; }   // HIS member root: the child of an evaluation whose subject is his man (§31)
            Outcome outcome; double score = 0;
            var indicators = new List<IndicatorValue>();
            if (root is not null)
            {
                score = root.Status.Score;
                outcome = aborted ? Outcome.Aborted : root.Status.State == ObjectiveState.Achieved ? Outcome.Go : Outcome.NoGo;
                var macro = host?.Headers.Resolve(_scenarioPath) is { Ok: true } resolved ? resolved.Value!.Macro : null;
                if (macro is not null)
                {
                    indicators.AddRange(ReadIndicators(world, entries, macro, root));
                }
            }
            else
            {
                outcome = Outcome.Aborted; reason = aborted ? reason : "no evaluation of his was found";
            }
            var stamp = new ScenarioRunStamp(_runId, _content ?? new ContentRef(_scenarioPath, 0, ""));
            var endedUtc = host?.Clock.UtcNow ?? DateTime.UtcNow;
            if (endedUtc < _startedUtc) endedUtc = _startedUtc;
            Verdict = new TrainingVerdict(outcome, score, reason, false, null);
            return new AttemptDraft(new AttemptId(_attemptId), stamp, VerdictSource.MemberRoot, outcome, reason, _startedUtc, endedUtc, _simStart, SimClockTime(world), indicators.ToArray(), null, null, Input: _env.InputKind?.Invoke() ?? "");   // ⭐ CE-2514 — how it was flown
        }

        /// <summary>The macro's indicators read from the statuses under <paramref name="root"/> (the member root): each names an objective INSIDE the evaluation macro by its key; one not found is "Missing".</summary>
        private static List<IndicatorValue> ReadIndicators(EntityRepository world, IReadOnlyList<RulesReader.Entry> entries, MacroTraining macro, RulesReader.Entry root)
        {
            var indicators = new List<IndicatorValue>();
            var subtree = RulesModel.SubtreeIds(entries, root.NetworkId);
            foreach (var ind in macro.Indicators)
            {
                RulesReader.Entry? hit = null;
                if (macro.Keys.TryGetValue(ind.Objective.TrimStart('@'), out var local))
                    foreach (var e in entries)
                        if (subtree.Contains(e.NetworkId) && world.IsComponentTypeRegistered<MacroOrigin>() && world.HasComponent<MacroOrigin>(e.Entity) && world.GetComponentRO<MacroOrigin>(e.Entity).Local == local) { hit = e; break; }
                indicators.Add(hit is null
                    ? new IndicatorValue { Id = ind.Id, Skill = ind.Skill, Unit = ind.Unit, State = "Missing" }
                    : new IndicatorValue { Id = ind.Id, Skill = ind.Skill, Value = hit.Status.Value, Unit = ind.Unit, Score = hit.Status.Score, State = hit.Status.State.ToString() });
            }
            return indicators;
        }

        /// <summary>Debriefing → Saving: the draft is recorded through the spool (sent or kept); self-training then unloads, instructor-led goes back to waiting.</summary>
        public string? CloseDebrief()
        {
            if (State == TrainingFlowState.OnSite) { EpisodeDebrief = null; return null; }   // ⭐ CE-4776 — the episode debrief is a view, never a stop: closing it leaves the site's hold as it is
            if (State != TrainingFlowState.Debriefing) return $"the station is {State}";
            if (_draft is null || !_attemptStarted || _env.Service() is not { } service) { AfterSaved(null); return null; }
            if (_call is not null) return "a call is pending";
            State = TrainingFlowState.Saving;
            var draft = _draft;
            Call(service.RecordAttemptAsync(_session, draft), r => AfterSaved(r.Ok ? null : r.Refusal!.Code == RefusalCode.Unavailable ? "saved, will be sent" : r.Refusal.Message, r.Ok || r.Refusal!.Code == RefusalCode.Unavailable));
            return null;
        }

        private void AfterSaved(string? note, bool recorded = false)
        {
            if (Verdict is { } v) Verdict = v with { Recorded = recorded, SaveNote = note };
            if (note is not null && !recorded) LastRefusal = note;
            _draft = null; _attemptStarted = false; _giveUp = false; _wasPlaying = false; _requested = false;
            if (Mode == TrainingFlowMode.Self && _course.Length > 0 && _hostKept)
            {
                State = TrainingFlowState.Choosing;   // ⭐ CE-6510 (§47 SE-6) — an episode run: the HOST stays Live and his man stays (P-3); the next choice stops / starts a course on it
                return;
            }
            if (Mode == TrainingFlowMode.Self)
            {
                if (_seat.Flow.State is DeployFlowState.Playing or DeployFlowState.TakingControl) _seat.Flow.Leave();   // the seat's env is always "live": it would stay Playing on a world that is gone
                _env.Send(ScenarioLoadSequence.UnloadIntent());   // FL-5: the trainee's own world goes
                State = TrainingFlowState.Unloading;
            }
            else State = TrainingFlowState.Idle;   // the instructor owns the world; the check-in stays held until it closes (CheckStillOpen)
        }

        // ═══════════════════════════════════════════ the check-in's life (FL-5, FL-6) ═══════════════════════════════════════════

        private void CheckStillOpen()
        {
            if (_call is not null || _now() < _nextCheck || _env.Service() is not { } service || _checkIn is null) return;
            _nextCheck = _now() + CheckInMs;
            string ci = _checkIn.CheckIn;
            Call(service.ValidateCheckInAsync(ci, Station), r =>
            {
                if (r.Ok || r.Refusal!.Code is RefusalCode.Unavailable) return;
                if (r.Refusal.Code == RefusalCode.CheckInElsewhere && State != TrainingFlowState.OnSite) return;   // ⭐ CE-4776 — on a site, a check-in ELSEWHERE ends this site's hold of him (the scenario path ignores it, as before)
                OnCheckInClosed();   // CheckedOut / NotCheckedIn: he left — his man is despawned through the seat (TST-6)
            });
        }

        private void OnCheckInClosed()
        {
            if (_seat.Flow.State is DeployFlowState.Playing or DeployFlowState.TakingControl) _seat.Flow.Leave();
            _checkIn = null; Mode = TrainingFlowMode.None; _session = default; _trainee = "";
            ResetRun();
            ResetEpisodes();
            State = TrainingFlowState.Idle;
            _draft = null; _attemptStarted = false;
        }

        private void ResetRun(bool keepStep = false)
        {
            _runId = ""; _attemptId = ""; _manNet = 0; _devices = Array.Empty<int>(); _seatDevice = 0; _replicaSaid = Array.Empty<byte>(); _giveUp = false; _wasPlaying = false; _requested = false; _sawRequesting = false; _attemptStarted = false;
            if (!keepStep && Mode != TrainingFlowMode.InstructorLed) { _step = null; _briefing = null; _scenarioPath = ""; _content = null; _course = ""; _courseArgs = null; }
            _hostRunId = "";
            Verdict = null; _draft = null; _siteNet = 0; _sawDead = false; _respawning = false;
            Preview = null; _previewTask = null; _previewAsked = false; ReviewAt = null;
        }

        public void Dispose()
        {
            CancelWait();
            _sequence.Cancel();
        }
    }
}
