using System;
using System.Threading.Tasks;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Panels;

namespace Hrot.Training.Station
{
    /// <summary>
    /// ⭐ 📄 docs/designs/training/DESIGN_Trainee_Training_And_Assessment.md §19a (SS-1…SS-6) — the editor's adapter of <see cref="ITrainingStation"/> over the <see cref="TrainingFlow"/> of seat <c>n</c> of
    /// <see cref="TrainingSeats"/>: the snapshot is the flow's (mapped by name, rebuilt only when something in it changed), the verbs are the flow's — POSTED to the sim thread when the editor is staged (the seats are ticked
    /// there; a posted verb's refusal is kept and shown like the flow's own), and the reads (areas · the first area's offer · progress) are ONE task per entry into Choosing through the service the flow uses,
    /// polled, never awaited, never per frame. ⛔ Read-only: it never writes to the service; ⛔ it never creates a seat or a flow.
    /// </summary>
    public sealed class StationSession : ITrainingStation, IStationFlow
    {
        private readonly TrainingSeats _seats;
        private readonly int _n;
        private readonly Func<ITrainingService?> _service;
        private readonly Action<string, Action>? _post;
        private readonly Func<Hrot.UI.Common.Facades.ITimeTransportFacade?>? _transport;   // the editor's ONE time facade — passed, never looked up (the silent-default rule)

        private readonly Func<Fdp.Core.EntityRepository?>? _world;        // ⭐ U-2 — the world the debrief reads the run's records from (the UI's: the one the gizmos draw) — passed, never looked up
        private readonly DebriefControllers? _controllers;                  // ⭐ U-2 — the registry (generic + marksmanship), passed by the editor
        private IDebriefController? _debrief; private TrainingEpisodeInfo? _episodeShown;

        private TrainingFlowView? _view;
        private TrainingFlowState _vState; private TrainingFlowMode _vMode; private string _vRefusal = ""; private TrainingVerdict? _vVerdict; private string? _vDeferred;
        private volatile string? _deferred;   // the refusal of a verb that ran on the sim thread

        private TrainingFlowState _prev = TrainingFlowState.Idle;
        private int _generation; private Task? _read;
        private volatile string? _queuedChoice;   // Repeat / Next: chosen once the flow is back at Choosing
        private int _historyGen; private volatile string? _historyArea; private volatile ProgressHistory? _history;
        private int _offerGen; private volatile string? _offerArea;
        private volatile AreaOverview[]? _areas; private volatile Offer? _offer; private volatile ProgressSnapshot? _progress;

        /// <param name="seats">The editor's seats (the flow of seat <paramref name="n"/> is looked up, never made).</param>
        /// <param name="service">The service the flow calls (the editor's spooled one).</param>
        /// <param name="post">Posts a verb to the thread the seats are ticked on (staged editor); null = call directly.</param>
        /// <param name="world">⭐ U-2 — the world the run's records are read from; null = no debrief controller is made (the screen draws the old body).</param>
        /// <param name="controllers">⭐ U-2 — the debrief controllers by kind; null = none (as above).</param>
        public StationSession(TrainingSeats seats, int n, Func<ITrainingService?> service, Action<string, Action>? post = null, Func<Hrot.UI.Common.Facades.ITimeTransportFacade?>? transport = null,
                                     Func<Fdp.Core.EntityRepository?>? world = null, DebriefControllers? controllers = null, Func<string?>? devAccountsHint = null)
        {
            _seats = seats ?? throw new ArgumentNullException(nameof(seats)); _n = n; _service = service ?? throw new ArgumentNullException(nameof(service)); _post = post; _transport = transport;
            _world = world; _controllers = controllers; _devAccountsHint = devAccountsHint;
        }

        private readonly Func<string?>? _devAccountsHint;   // ⭐ CE-3566 (§49 DM-1) — the host's dev roster, as one line (null = none)

        /// <summary>⭐ CE-3566 (training §49 DM-1) — T1's hint line naming the DEV accounts and their PIN; null when the host's roster holds none (a site's real roster never prints).</summary>
        public string? DevAccountsHint => _devAccountsHint?.Invoke();

        /// <summary>⭐ U-2 (§5e) — the debrief controller of the attempt: begun on entering Debriefing, KEPT through the review (the state stays Debriefing), dropped once the flow leaves Debriefing / Saving.</summary>
        public IDebriefController? Debrief { get { _ = Snapshot; return _debrief; } }

        private void BeginDebrief(TrainingFlow f)
        {
            if (_controllers is null || _world is null) return;
            var world = _world();
            var block = f.ScenarioTrainingBlock;
            var man = world is not null && f.ManNetId != 0 ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, f.ManNetId) : Fdp.Core.Entity.Null;
            _debrief = _controllers.For(block?.Debrief, block?.Area);
            _debrief.Begin(new DebriefRun(world, man, f.RunStartSim, block?.Area, f.EpisodeId, f.AttemptNote(f.EpisodeId)));
        }

        /// <summary>⭐ CE-4851 (NOTE_Behaviors_To_Ui_Episode_Debrief_Has_No_Controller) — the EPISODE path's debrief: <see cref="TrainingFlow.EpisodeDebrief"/> turns non-null (the flow stays OnSite, §43 OS-6: no blocking state) ⇒
        /// the SAME controller is begun on the HOST's training block with the episode's man, start and id; it is dropped when the view clears. ONE begin path for both runs.</summary>
        private void BeginEpisodeDebrief(TrainingFlow f, TrainingEpisodeInfo ep)
        {
            if (_controllers is null || _world is null) return;
            var world = _world();
            var block = f.ScenarioTrainingBlock;
            var man = world is not null && ep.ManNet != 0 ? Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, ep.ManNet) : Fdp.Core.Entity.Null;
            _debrief = _controllers.For(block?.Debrief, block?.Area);
            _debrief.Begin(new DebriefRun(world, man, ep.SimStart, block?.Area, ep.EpisodeId, f.AttemptNote(ep.EpisodeId)));
            _episodeShown = ep;
        }

        private void ObserveEpisodeDebrief(TrainingFlow f, TrainingFlowState state)
        {
            var ep = f.EpisodeDebrief;
            if (ep is not null && !ReferenceEquals(ep, _episodeShown) && state is not (TrainingFlowState.Debriefing or TrainingFlowState.Saving)) BeginEpisodeDebrief(f, ep);
            else if (ep is null && _episodeShown is not null) { _episodeShown = null; if (state is not (TrainingFlowState.Debriefing or TrainingFlowState.Saving)) _debrief = null; }
        }

        /// <summary>The flow of the seat, if it exists.</summary>
        private TrainingFlow? Flow => _seats.ExistingFlow(_n);

        public TrainingFlowView? Snapshot
        {
            get
            {
                if (Flow is not { } f) { ResetReads(); _view = null; return null; }
                var state = f.State; var mode = f.Mode; var refusal = f.LastRefusal; var verdict = f.Verdict; var deferred = _deferred;
                Observe(f, state);
                ObserveEpisodeDebrief(f, state);
                if (_view is null || state != _vState || mode != _vMode || !ReferenceEquals(refusal, _vRefusal) || !ReferenceEquals(verdict, _vVerdict) || !ReferenceEquals(deferred, _vDeferred))
                {
                    _vState = state; _vMode = mode; _vRefusal = refusal; _vVerdict = verdict; _vDeferred = deferred;
                    _view = new TrainingFlowView(Map(state), mode switch { TrainingFlowMode.Self => TrainingStationMode.Self, TrainingFlowMode.InstructorLed => TrainingStationMode.InstructorLed, _ => TrainingStationMode.None },
                        f.Snapshot().Trainee, refusal.Length > 0 ? refusal : deferred ?? "",
                        verdict is null ? null : new StationVerdictView(verdict.Outcome, verdict.Score, verdict.Recorded, verdict.SaveNote));
                }
                return _view;
            }
        }

        private static StationScreenState Map(TrainingFlowState s) => s switch
        {
            TrainingFlowState.Idle => StationScreenState.Idle, TrainingFlowState.Choosing => StationScreenState.Choosing, TrainingFlowState.Briefing => StationScreenState.Briefing,
            TrainingFlowState.Loading => StationScreenState.Loading, TrainingFlowState.WaitingLive => StationScreenState.WaitingLive, TrainingFlowState.Spawning => StationScreenState.Spawning,
            TrainingFlowState.Running => StationScreenState.Running, TrainingFlowState.Debriefing => StationScreenState.Debriefing, TrainingFlowState.Saving => StationScreenState.Saving,
            TrainingFlowState.Unloading => StationScreenState.Unloading, TrainingFlowState.Starting or TrainingFlowState.Stopping or TrainingFlowState.Resetting => StationScreenState.Spawning, _ => StationScreenState.OnSite,
        };

        /// <summary>⭐ CE-4755 (§19a.2 EP-1 / EP-3) — the end of a self-training run: nothing to open — the flow's own Debriefing draws T6.</summary>
        public void OnEnded() { }

        // ── ⭐ §5c U-4 — Watch replay: the cluster's During Action Review of the run, through the editor's time facade ──
        public bool InReview => _transport?.Invoke() is { Mode: Hrot.UI.Common.Facades.TransportMode.Review };

        public string? WatchReplayReason
        {
            get
            {
                if (_transport?.Invoke() is not { } t) return "a review is not available here";
                if (t.Mode == Hrot.UI.Common.Facades.TransportMode.Review) return "already reviewing";
                if (Flow is not { State: TrainingFlowState.Debriefing } f) return "the run is not at its debrief";
                return f.RecordingFile is null ? "this run was not recorded" : null;
            }
        }

        public bool CanWatchReplay => WatchReplayReason is null;

        public bool CanGiveUp => Flow is { CanGiveUp: true };   // ⭐ CE-6685

        public double? RunStartSim => Flow is { } f ? f.RunStartSim : null;

        /// <summary>⭐ <c>EnterReviewAtSim</c>, not <c>EnterReview</c>: from LIVE the host has no session yet, and the master takes a SIM target on either axis (the facade's own words) — so no axis switch is needed.</summary>
        public string? WatchReplay(double at)
        {
            if (WatchReplayReason is { } why) return why;
            _transport!.Invoke()!.EnterReviewAtSim(at);
            if (Flow is { } rf) rf.ReviewAt = at;
            return null;
        }

        public string? BackToDebrief()
        {
            if (_transport?.Invoke() is not { Mode: Hrot.UI.Common.Facades.TransportMode.Review } t) return "not reviewing";
            t.ExitReview();
            return null;
        }

        public AreaOverview[]? Areas { get { _ = Snapshot; return _areas; } }
        public Offer? Offer { get { _ = Snapshot; return WithPadLock(_offer); } }

        /// <summary>⭐ CE-2514 DT4-6 (drone §9.10 DC-7) — the offer as THIS station may take it: a step that needs sticks reads <c>Locked</c> with "needs stick input" while the station has no pad (the service cannot know).</summary>
        private Offer? WithPadLock(Offer? offer)
        {
            if (offer is null || Flow is not { NoPad: true }) return offer;
            if (ReferenceEquals(offer, _lockedFrom)) return _locked;   // ⭐ R-2084: the getter is read every frame — build the locked copy once per offer
            bool any = false;
            for (int i = 0; i < offer.Steps.Length && !any; i++) any = offer.Steps[i] is { NeedsSticks: true, Open: StepOpen.Open };
            _lockedFrom = offer;
            if (!any) return _locked = offer;
            var steps = new OfferStep[offer.Steps.Length];
            for (int i = 0; i < steps.Length; i++) steps[i] = offer.Steps[i] is { NeedsSticks: true, Open: StepOpen.Open } s ? s with { Open = StepOpen.Locked, Why = TrainingFlow.NeedsSticksText } : offer.Steps[i];
            return _locked = offer with { Steps = steps };
        }

        private Offer? _lockedFrom, _locked;
        public ProgressHistory? History { get { _ = Snapshot; return _history; } }
        public string? HistoryArea { get { _ = Snapshot; return _historyArea; } }
        public string? OfferArea { get { _ = Snapshot; return _offerArea; } }
        public ProgressSnapshot? Progress { get { _ = Snapshot; return _progress; } }
        public Briefing? Briefing => Flow?.Briefing;   // the step he chose (kept through the run, so the debrief can name it)
        public AttemptPreview? Preview => Flow is { } f ? f.Preview ?? f.EpisodePreview : null;

        /// <summary>Entering Choosing starts ONE read; back at Idle the data is dropped (the next trainee must not see it).</summary>
        private void Observe(TrainingFlow f, TrainingFlowState state)
        {
            if (state == _prev) return;
            var was = _prev;
            _prev = state;
            if (state == TrainingFlowState.Debriefing && was != TrainingFlowState.Saving) BeginDebrief(f);
            else if (state is not (TrainingFlowState.Debriefing or TrainingFlowState.Saving)) _debrief = null;
            if (state == TrainingFlowState.Choosing)
            {
                StartRead(f.Session);
                if (_queuedChoice is { } step) { _queuedChoice = null; Choose(step); }
            }
            else if (state == TrainingFlowState.Idle) { ResetReads(); _queuedChoice = null; }
        }

        private void ResetReads() { _generation++; _offerGen++; _historyGen++; _history = null; _historyArea = null; _areas = null; _offer = null; _offerArea = null; _progress = null; _read = null; }

        private void StartRead(SessionToken session)
        {
            if (_service() is not { } svc) return;
            int gen = ++_generation;
            _areas = null; _offer = null; _offerArea = null; _progress = null;
            _read = ReadAsync(svc, session, gen, ++_offerGen);
        }

        private async Task ReadAsync(ITrainingService svc, SessionToken session, int gen, int offerGen)
        {
            try
            {
                var areas = await svc.GetAreasAsync(session).ConfigureAwait(false);
                if (gen != _generation) return;
                if (areas.Ok) _areas = areas.Value;
                if (areas.Ok && areas.Value is { Length: > 0 } a)
                {
                    var offer = await svc.GetOfferAsync(session, a[0].Area).ConfigureAwait(false);
                    if (gen != _generation) return;
                    if (offer.Ok && offerGen == _offerGen) { _offer = offer.Value; _offerArea = a[0].Area; }
                }
                var progress = await svc.GetProgressAsync(session).ConfigureAwait(false);
                if (gen != _generation) return;
                if (progress.Ok) _progress = progress.Value;
            }
            catch (Exception) { /* the service cannot be reached: the pages show their own "pending" — the flow reports the refusal */ }
        }

        /// <summary>T3: ONE read of <paramref name="area"/>'s offer, replacing the one shown (a read for another area that is still running is dropped).</summary>
        public void ShowArea(string area)
        {
            if (Flow is not { } f || _service() is not { } svc || string.IsNullOrEmpty(area)) return;
            int gen = _generation, og = ++_offerGen; var session = f.Session;
            _offer = null; _offerArea = null;
            _ = ReadOfferAsync(svc, session, area, gen, og);
        }

        private async Task ReadOfferAsync(ITrainingService svc, SessionToken session, string area, int gen, int og)
        {
            try
            {
                var offer = await svc.GetOfferAsync(session, area).ConfigureAwait(false);
                if (gen == _generation && og == _offerGen && offer.Ok) { _offer = offer.Value; _offerArea = area; }
            }
            catch (Exception) { /* the page keeps saying it is loading */ }
        }

        /// <summary>T7: ONE read of <paramref name="area"/>'s last 12 weeks by week (the UI's own calendar: the wall clock, not sim time).</summary>
        public void ShowHistory(string area)
        {
            if (Flow is not { } f || _service() is not { } svc || string.IsNullOrEmpty(area)) return;
            int gen = _generation, hg = ++_historyGen; var session = f.Session;
            _history = null; _historyArea = null;
            _ = ReadHistoryAsync(svc, session, area, gen, hg);
        }

        private async Task ReadHistoryAsync(ITrainingService svc, SessionToken session, string area, int gen, int hg)
        {
            try
            {
                var now = DateTime.UtcNow;
                var h = await svc.GetHistoryAsync(session, area, now.AddDays(-84), now, HistoryGrain.Week).ConfigureAwait(false);
                if (gen == _generation && hg == _historyGen && h.Ok) { _history = h.Value; _historyArea = area; }
            }
            catch (Exception) { /* the page keeps saying it is loading */ }
        }

        // ── the verbs: the flow's, on the thread that ticks it ──────────────────────────────

        public string? LogIn(string militaryId, string pin) => Verb("training station: log in", f => f.LogIn(militaryId, pin));
        public string? LogIn(string militaryId, string pin, string[] replicas) => Verb("training station: log in", f => f.LogIn(militaryId, pin, replicas));

        // ⭐ trainee §19a.3 RP-1 / RP-4 — the rack through the catalogue the flow already uses (host.Stations), built once per bound station; the weapon is the first picked replica, cached by id
        private RackItem[]? _rack; private string? _rackStation; private RackItem? _weapon;
        public RackItem[]? Rack
        {
            get
            {
                var f = Flow; var cat = f?.Catalogue;
                if (f is null || cat is null) return null;
                if (_rack is not null && _rackStation == f.Station) return _rack;
                if (cat.Station(f.Station) is not { } def) return null;
                var list = new System.Collections.Generic.List<RackItem>(def.Rack.Length);
                foreach (var id in def.Rack)
                    if (cat.Replica(id) is { Active: true } r) list.Add(new RackItem(r.Id, r.Name is { Length: > 0 } n ? n : r.Id, r.Kind));
                _rackStation = f.Station;
                return _rack = list.ToArray();
            }
        }

        public string? StationId => Flow?.Station;

        public RackItem? Weapon
        {
            get
            {
                if (Flow?.PickedReplicas is not { Count: > 0 } picked) return null;
                string id = picked[0];
                if (_weapon is not null && _weapon.Id == id) return _weapon;
                RackItem? hit = null;
                if (Rack is { } rack) foreach (var r in rack) if (r.Id == id) { hit = r; break; }
                return _weapon = hit ?? new RackItem(id, id, "");
            }
        }
        public string? LogOut() => Verb("training station: log out", f => f.LogOut());

        /// <summary>⭐ CE-4814 ST-6 (§19a.5) — closes the station (seat <c>n</c>: its flow and seat disposed, its gate binding dropped) so the Start surface shows. Refused while a run is active; posted to the sim thread when staged, like the verbs.</summary>
        public string? CloseStation()
        {
            if (Flow is not { } f) return null;   // already closed
            if (f.State is TrainingFlowState.Loading or TrainingFlowState.WaitingLive or TrainingFlowState.Spawning or TrainingFlowState.Running or TrainingFlowState.Saving or TrainingFlowState.Debriefing
                or TrainingFlowState.Unloading or TrainingFlowState.OnSite or TrainingFlowState.Starting or TrainingFlowState.Stopping or TrainingFlowState.Resetting)
                return "a run is active: finish it before closing the station";
            int n = _n;
            void Close() { f.DropKeptHost(); _seats.Close(n); }   // ⭐ CE-6510 — a kept episode host goes BEFORE the seat (one action, so the order holds on the sim thread)
            if (_post is null) Close(); else _post("training station: close", Close);
            return null;
        }

        public string? Choose(string stepId) => Verb("training station: choose", f => f.Choose(stepId));
        public string? Back() => Verb("training station: back", f => f.Back());
        public string? Start() => Verb("training station: start", f => f.Start());
        public string? GiveUp() => Verb("training station: give up", f => f.GiveUp());
        public string? CloseDebrief() => Verb("training station: close debrief", f => f.CloseDebrief());

        public string? CloseAndChoose(string stepId)
        {
            _queuedChoice = stepId;
            var why = CloseDebrief();
            if (why is not null) _queuedChoice = null;
            return why;
        }

        /// <summary>⭐ CE-2515 B (drone §9.9 DB-4) — "Repeat — same": close the debrief, arm the attempt's draw, choose the SAME step again (the debrief's other button, <see cref="CloseAndChoose"/>, draws afresh).</summary>
        public string? RepeatSame()
        {
            if (Flow?.Step is not { } step) return "the station is not ready";
            _queuedChoice = step.Step;
            var why = Verb("training station: repeat same", f => f.RepeatSame());
            if (why is not null) _queuedChoice = null;
            return why;
        }

        private string? Verb(string label, Func<TrainingFlow, string?> verb)
        {
            if (Flow is not { } flow) return "the station is not ready";
            _deferred = null;
            if (_post is null) return verb(flow);
            _post(label, () => { if (verb(flow) is { } why) { _deferred = why; _queuedChoice = null; } });
            return null;   // accepted for the sim thread; a refusal comes back as the view's LastRefusal
        }
    }
}
