using System;
using System.Collections.Generic;
using System.Diagnostics;
using Fdp.Core;
using Fdp.Toolkit.Time;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;
using Fdp.ModuleHost.Time;

namespace Fdp.Toolkit.Time.Controllers
{
    /// <summary>
    /// Unified master time controller that subsumes <see cref="MasterTimeController"/>,
    /// <see cref="SteppedMasterController"/>, and <see cref="DistributedTimeCoordinator"/>.
    /// <para>
    /// Implements a state machine:
    /// <c>Continuous → BarrierPending → Stepping → Continuous</c>
    /// All DDS traffic flows through <see cref="FdpEventBus"/> — no direct DDS coupling.
    /// </para>
    /// </summary>
    public sealed class MasterSyncController : ISteppableTimeController
    {
        // ── State machine ────────────────────────────────────────────────────
        private enum MasterMode { Continuous, BarrierPending, Stepping }
        private MasterMode _mode = MasterMode.Continuous;

        private long _pendingBarrierWallTicks = -1;
        // ⭐⭐ CE-3547 — a Future Barrier pause in flight (an operator's pause of a live cluster, FutureBarrierNow): the clock runs on to _barrierSimTime, the
        //   sim time at _pendingBarrierWallTicks, and stops there; _barrierEvent is what was announced (re-sent on a repeat pause).
        private bool   _runsToBarrier;

        /// <summary>
        /// ⭐⭐ <c>CE-3547</c> (R-4312) — when it returns true, an OPERATOR's pause (<see cref="PauseTimeIntent.ByOperator"/>) is a Future
        /// Barrier: every node, this clock included, runs on to the announced instant and stops there, so none re-lives sim time. Set ONLY
        /// by the cluster's orchestrator (true while the cluster is live); ⛔ null — the single-node editor — means every pause stops at once.
        /// ⛔ Any other pause freezes at once, and one that arrives during the run-on cancels it (the old behaviour exactly).
        /// </summary>
        public Func<bool>? FutureBarrierNow { get; set; }
        private double _barrierSimTime;
        private SwitchTimeModeEvent _barrierEvent;
        private readonly HashSet<int> _expectedSlaves;
        private HashSet<int> _pendingAcks;

        // ── Time state ───────────────────────────────────────────────────────
        private long   _frameNumber;
        private double _totalTime;
        private double _unscaledTotalTime;
        private float  _timeScale = 1.0f;
        private long   _totalWallTicks;
        private float  _pendingStepDelta;
        private float  _pendingUnscaledStepDelta;

        // ── Deferred steps (AS-14) ───────────────────────────────────────────
        // A step requested while the previous step's ACKs are still outstanding used to be
        // DISCARDED, with no signal to the caller: N step requests produced ONE step's worth of
        // sim time.  It is now QUEUED here and drained the moment the ACK set clears, so a request
        // can be late but never silently lost.  Bounded by TimeConfig.MaxQueuedSteps: a slave that
        // has stopped ACKing altogether must not accumulate an unbounded burst that all fires at
        // once when it returns — past the bound the request is REFUSED AUDIBLY (warning + counter)
        // rather than absorbed.
        private readonly Queue<float> _queuedStepDeltas = new();
        private long _refusedStepCount;

        // ── Infrastructure ───────────────────────────────────────────────────
        private readonly FdpEventBus _eventBus;
        private readonly TimeConfig  _config;


        // ── Tick source (test seam; defaults to HighResUtcClock.GetTicks) ──────
        private long _lastTickSample;
        private readonly Func<long> _getTick;

        /// <summary>
        /// Constructs a <see cref="MasterSyncController"/>.
        /// </summary>
        /// <param name="eventBus">Shared event bus (must not be null).</param>
        /// <param name="slaveNodeIds">Node IDs of all slaves participating in lockstep. May be empty.</param>
        /// <param name="config">Time configuration; defaults to <see cref="TimeConfig.Default"/> when null.</param>
        /// <param name="tickSource">
        /// Optional override for <c>HighResUtcClock.GetTicks</c>. Inject a controlled counter
        /// in unit tests to avoid <c>Thread.Sleep</c>.
        /// </param>
        /// <param name="startPaused">
        /// ⭐⭐⭐ <b><c>CE-101</c> — boot with the cluster PAUSED instead of free-running.</b>
        ///
        /// <para>🔴 <b>Measured `2026-08-28` on `--mode all`:</b> the cluster's clock started by itself
        /// ~2 s after boot and ran at ~1× real time with <b>no scenario loaded and zero entities</b>.
        /// 🔒 User: <i>"simulation time is running from the beginning. Undesired, should start paused."</i></para>
        ///
        /// <para>⭐⭐ <b>The cause is that the baseline broadcast below is ALSO a command.</b> It exists to give
        /// late-joining slaves a t=0 anchor (see its comment) — but <c>ClusterTimeObservation.Apply</c> derives
        /// <c>PauseRequested = (TargetMode == Deterministic)</c>, so announcing <c>Continuous</c> in that anchor
        /// tells the whole cluster to RUN. ⛔ Two meanings on one message, and only one of them was intended.</para>
        ///
        /// <para>⚠⚠ <b>And it silently disabled STEPPING</b> (<c>CE-105</c>): <see cref="Step"/> is REFUSED in any
        /// mode but <c>Stepping</c>, so every <c>POST /sim/step</c> on a freshly booted cluster was dropped with
        /// a warning — the pause-step-inspect loop the debug API documents could not work at all.</para>
        ///
        /// <para>⛔ <b>Opt-in, and deliberately so.</b> A runtime deployment that should come up running keeps
        /// today's behaviour; an operator/authoring host (<c>--mode all</c>) asks for paused. ⚠ The anchor is
        /// still broadcast either way — it is load-bearing for clock alignment and is NOT removed.</para>
        /// </param>
        public MasterSyncController(
            FdpEventBus          eventBus,
            HashSet<int>?        slaveNodeIds = null,
            TimeConfig?          config       = null,
            Func<long>?          tickSource   = null,
            bool                 startPaused  = false)
        {
            _eventBus       = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _config         = config ?? TimeConfig.Default;
            _expectedSlaves = slaveNodeIds != null
                ? new HashSet<int>(slaveNodeIds)   // defensive copy
                : new HashSet<int>();
            _pendingAcks    = new HashSet<int>();  // starts empty; populated after each Step()
            _getTick        = tickSource ?? HighResUtcClock.GetTicks;

            // Pre-register event types for the types this controller publishes
            _eventBus.Register<SwitchTimeModeEvent>();
            // AdvanceFrameIntent and FrameStepCompletedEvent carry no [EventId] attribute —
            // they use the managed bus path (PublishManaged / ConsumeManaged). No registration needed.

            long now        = _getTick();
            _lastTickSample = now;
            _totalWallTicks = now;
            Fdp.Core.Logging.FdpLog<MasterSyncController>.Debug(
                "[TC3][Master] Initialized. _totalWallTicks={0}, TimeSpan.TicksPerSecond={1}",
                _totalWallTicks, TimeSpan.TicksPerSecond);

            // Bug 3 fix: broadcast the initial t=0 baseline so the DDS TransientLocal buffer
            // holds a valid reference for late-joining slaves.  Without this, IG and ExCon
            // that boot 200–500 ms after the Orchestrator have no anchor point and start their
            // clocks from an independent t=0, producing a permanent startup offset.
            // ⭐⭐⭐ CE-101 — the MODE this anchor announces is a COMMAND, so it follows `startPaused`.
            //    ⛔ `Deterministic` is what "paused" IS on this cluster: ClusterTimeObservation.Apply sets
            //       `PauseRequested = (TargetMode == Deterministic)`, and ClusterTimeTransportAdapter.IsPaused
            //       reads exactly that. ⇒ announcing it is what makes every node's UI say "paused".
            //    ⭐ And `_mode` moves with it: Step() refuses anything but Stepping (CE-105), and a master that
            //      announced Deterministic while still accumulating wall time in Continuous would be lying.
            if (startPaused)
                _mode = MasterMode.Stepping;

            _eventBus.Publish(new SwitchTimeModeEvent
            {
                TargetMode       = startPaused ? TimeMode.Deterministic : TimeMode.Continuous,
                BarrierWallTicks = _totalWallTicks,
                SimTimeSnapshot  = 0.0,
                TimeScale        = _timeScale,
                FixedDelta       = 0f,
            });

            Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                "[TC3][Master] Boot time mode = {0} (startPaused={1}). Press play / POST /sim/play to run.",
                startPaused ? "Deterministic (paused)" : "Continuous (running)", startPaused);
        }

        // ── ITimeController ──────────────────────────────────────────────────

        private long _timelineEpoch;

        /// <inheritdoc/>
        public long TimelineEpoch => _timelineEpoch;

        /// <summary>
        /// Advances the controller one frame.  In Continuous / BarrierPending: accumulates
        /// wall-clock and sim time (no pulse is published — slaves extrapolate from the last
        /// <see cref="SwitchTimeModeEvent"/> anchor, CE-11022).
        /// In Stepping: drains <see cref="FrameStepCompletedEvent"/> from bus to unlock the
        /// next <see cref="Step(float)"/> call.
        /// </summary>
        public GlobalTime Update()
        {
            // Drain bus-published time-control intents (HEXAG2-S011).
            // SlaveNodeSetUpdatedEvent must be consumed before PauseTimeIntent so
            // SwitchToDeterministic gets the correct slave roster.
            HashSet<int>? updatedSlaves = null;
            var setEvents = _eventBus.ReadManaged<SlaveNodeSetUpdatedEvent>();
            for (int i = 0; i < setEvents.Count; i++)     // CE-4412: index loops - a foreach over the interface boxes an enumerator per frame
                updatedSlaves = new HashSet<int>(setEvents[i].SlaveNodeIds);
            // ⭐⭐ P3 (Q91 §4-D′) — the set APPLIES when it arrives, not only at the next pause: a node that left the
            //   participating set stops gating the step in flight (its pending ACK is dropped), and the next step waits
            //   for the new set. ⛔ Before, only a pause read it, so a departed node froze stepping for good.
            if (updatedSlaves != null) ApplySlaveSet(updatedSlaves);

            // ⭐ Q86 §4-C — the snap first, so a same-frame resume (a load that runs) applies after it.
            var snaps = _eventBus.ReadManaged<SnapTimeIntent>();
            for (int i = 0; i < snaps.Count; i++)
            {
                var ev = snaps[i];
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] SNAP to SimTime {0:F3}s (pauses).", ev.Position.TotalTime);   // ⭐ CE-4087 — every time command leaves a line
                SnapAndPause(ev.Position);
            }
            var jumps = _eventBus.ReadManaged<JumpTimeIntent>();
            for (int i = 0; i < jumps.Count; i++)
            {
                var ev = jumps[i];
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info("[TimeSync] JUMP to SimTime {0:F3}s (keeps running).", ev.TotalTime);
                JumpWhileRunning(ev.TotalTime);   // ⭐ CE-3329 R4 — never a pause, never an epoch move
            }
            var pauses = _eventBus.ReadManaged<PauseTimeIntent>();
            for (int i = 0; i < pauses.Count; i++)
                SwitchToDeterministic(updatedSlaves ?? new HashSet<int>(_expectedSlaves), pauses[i].ByOperator);
            var resumes = _eventBus.ReadManaged<ResumeTimeIntent>();
            for (int i = 0; i < resumes.Count; i++)
                SwitchToContinuous();
            var stepIntents = _eventBus.ReadManaged<StepTimeIntent>();
            for (int i = 0; i < stepIntents.Count; i++)
                Step(stepIntents[i].DeltaSeconds);
            var scales = _eventBus.ReadManaged<SetTimeScaleIntent>();
            for (int i = 0; i < scales.Count; i++)
            {
                var ev = scales[i];
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info("[TimeSync] SCALE x{0}.", ev.TimeScale);
                SetTimeScale(ev.TimeScale);
            }

            long currentTicks  = _getTick();
            long elapsedTicks  = currentTicks - _lastTickSample;
            _lastTickSample    = currentTicks;

            double elapsedSeconds = (double)elapsedTicks / TimeSpan.TicksPerSecond;
            float  scaledDelta    = (float)(elapsedSeconds * _timeScale);

            return _mode switch
            {
                MasterMode.Continuous     => UpdateContinuous(currentTicks, elapsedTicks, elapsedSeconds, scaledDelta),
                MasterMode.BarrierPending => UpdateBarrierPending(currentTicks, elapsedTicks, elapsedSeconds, scaledDelta),
                MasterMode.Stepping       => UpdateStepping(elapsedTicks),
                _                         => GetCurrentState(),
            };
        }

        public void SetTimeScale(float scale)
        {
            if (scale < 0.0f)
                throw new ArgumentException("TimeScale cannot be negative.", nameof(scale));
            bool changed = scale != _timeScale;
            _timeScale = scale;
            // ⭐ CE-11019 — a slave has no pulse: it EXTRAPOLATES from the last anchor at the anchor's rate. A rate change while running must
            //   therefore re-anchor every slave, or each keeps the old rate and drifts from the master (measured: SimTimeSyncIntegrationTests
            //   TC-SYNC-7). The anchor is the tick `_totalTime` was last computed at — from there the new rate applies on the master too, so the
            //   sample is exact (the same shape as the already-running resume, CE-4087). Paused / mid-barrier: the next resume carries the rate.
            if (changed && _mode == MasterMode.Continuous && _pendingBarrierWallTicks < 0)
            {
                _eventBus.Publish(new SwitchTimeModeEvent
                {
                    TargetMode       = TimeMode.Continuous,
                    BarrierWallTicks = _lastTickSample,
                    SimTimeSnapshot  = _totalTime,
                    TimeScale        = _timeScale,
                    FixedDelta       = 0f,
                });
            }
        }

        public float    GetTimeScale()    => _timeScale;

        /// <summary>
        /// Returns <see cref="TimeMode.Continuous"/> for both the <c>Continuous</c> and
        /// <c>BarrierPending</c> internal states (the pending barrier is an implementation
        /// detail not exposed via the public API). Returns <see cref="TimeMode.Deterministic"/>
        /// only when in the <c>Stepping</c> state.
        /// </summary>
        public TimeMode GetMode()         => _mode == MasterMode.Stepping
                                            ? TimeMode.Deterministic
                                            : TimeMode.Continuous;

        public GlobalTime GetCurrentState() => BuildGlobalTime(0.0f, 0.0f);

        /// <summary>
        /// Seeds the controller with a previously saved time state (e.g. after scenario load).
        /// Resets the tick baseline so the next <see cref="Update()"/> measures a fresh delta.
        /// </summary>
        public void SeedState(GlobalTime state)
        {
            _frameNumber        = state.FrameNumber;
            _totalTime          = state.TotalTime;
            _unscaledTotalTime  = state.UnscaledTotalTime;
            _timeScale          = state.TimeScale;
            _totalWallTicks     = state.TotalWallTicks;

            long now            = _getTick();
            _lastTickSample     = now;
        }

        public void Dispose() { /* no unmanaged resources */ }

        // ── ISteppableTimeController ─────────────────────────────────────────

        /// <summary>Number of step requests currently deferred behind outstanding ACKs (AS-14).</summary>
        public int QueuedStepCount => _queuedStepDeltas.Count;

        /// <summary>
        /// True while a step has been issued and at least one slave has not acknowledged it (`T6`).
        ///
        /// <para>Distinguishes "mid-step, waiting on the cluster" from "paused and idle". Both are
        /// deterministic mode and both report a zero delta, so without this they are the same state
        /// from outside — and they are not: one is waiting on something and will proceed, the other
        /// will not move until the operator asks.</para>
        /// </summary>
        public bool IsAwaitingStepAcks => _mode == MasterMode.Stepping && _pendingAcks.Count > 0;

        /// <summary>
        /// True during the Future Barrier window: the operator's pause has been broadcast and the
        /// master's sim time is ALREADY frozen, but the barrier has not yet been crossed so the
        /// controller is not in <c>Stepping</c> mode (`T7`).
        ///
        /// <para><b>Why it has to be exposed.</b> <see cref="GetMode()"/> deliberately answers
        /// <c>Continuous</c> for this whole window — 200 ms by default — because the pending barrier
        /// is an implementation detail. That is fine for "which protocol am I speaking", and wrong
        /// for "why is time stopped": in the window the clock reports a zero delta and every probe
        /// says "nothing is holding it", so <c>HaltReasonResolver</c> answered <c>Unknown</c>. This
        /// is the missing probe its <c>Unknown</c> documentation predicted.</para>
        /// </summary>
        public bool IsPauseBarrierPending => _mode == MasterMode.BarrierPending;

        /// <summary>
        /// Number of step requests REFUSED since construction — because the controller was not in
        /// <c>Stepping</c> mode, or because the deferral queue was already full. A non-zero value
        /// means the caller asked for motion it did not get; it is paired with a logged warning.
        /// </summary>
        public long RefusedStepCount => _refusedStepCount;

        /// <summary>
        /// Advances one deterministic step of <paramref name="fixedDelta"/> seconds.
        ///
        /// <para>Only valid in <c>Stepping</c> mode; a call in any other mode is REFUSED — it
        /// returns the current state, logs a warning and increments
        /// <see cref="RefusedStepCount"/>.</para>
        ///
        /// <para>While the previous step's <see cref="FrameStepCompletedEvent"/> ACKs are still
        /// outstanding the step cannot be issued — a lockstep cluster must not run ahead of its
        /// slaves. It is therefore QUEUED (see <see cref="QueuedStepCount"/>) and applied by
        /// <c>UpdateStepping</c> as soon as the ACK set clears, rather than discarded. Past
        /// <see cref="TimeConfig.MaxQueuedSteps"/> the request is refused audibly.</para>
        /// </summary>
        public GlobalTime Step(float fixedDelta)
        {
            // `T7`: a step pressed inside the Future Barrier window is a step the operator asked for
            // AFTER pausing — the pause is broadcast and sim time is already frozen, the cluster has
            // simply not reached the barrier yet. Refusing it dropped the request for the first
            // 200 ms after every pause, which is precisely when an operator presses step. It goes in
            // the SAME queue AS-14 built, and UpdateStepping releases it on the first frame past the
            // barrier.
            if (_mode == MasterMode.BarrierPending)
            {
                if (_queuedStepDeltas.Count >= _config.MaxQueuedSteps)
                {
                    _refusedStepCount++;
                    Fdp.Core.Logging.FdpLog<MasterSyncController>.Warn(
                        "[TimeSync] STEP REFUSED: deferral queue is full ({0}) while the pause " +
                        "barrier is still pending. Delta={1:F4}s dropped (refusals so far={2}).",
                        _config.MaxQueuedSteps, fixedDelta, _refusedStepCount);
                    return GetCurrentState();
                }

                _queuedStepDeltas.Enqueue(fixedDelta);
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] STEP QUEUED: pause barrier still pending. Delta={0:F4}s, queued={1}.",
                    fixedDelta, _queuedStepDeltas.Count);
                return GetCurrentState();
            }

            if (_mode != MasterMode.Stepping)
            {
                _refusedStepCount++;
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Warn(
                    "[TimeSync] STEP REFUSED: controller is in {0} mode, not Stepping. " +
                    "Delta={1:F4}s dropped (refusals so far={2}).",
                    _mode, fixedDelta, _refusedStepCount);
                return GetCurrentState();
            }

            if (_pendingAcks.Count > 0)
            {
                if (_queuedStepDeltas.Count >= _config.MaxQueuedSteps)
                {
                    _refusedStepCount++;
                    Fdp.Core.Logging.FdpLog<MasterSyncController>.Warn(
                        "[TimeSync] STEP REFUSED: deferral queue is full ({0}) and nodes [{1}] " +
                        "have not ACKed. Delta={2:F4}s dropped (refusals so far={3}).",
                        _config.MaxQueuedSteps, string.Join(", ", _pendingAcks),
                        fixedDelta, _refusedStepCount);
                    return GetCurrentState();
                }

                _queuedStepDeltas.Enqueue(fixedDelta);
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] STEP QUEUED: awaiting ACKs from [{0}]. Delta={1:F4}s, queued={2}.",
                    string.Join(", ", _pendingAcks), fixedDelta, _queuedStepDeltas.Count);
                return GetCurrentState();
            }

            return ExecuteStep(fixedDelta);
        }

        /// <summary>
        /// Issues one deterministic step unconditionally: advances the master's own time state,
        /// publishes <see cref="AdvanceFrameIntent"/> and re-arms the ACK set. Callers must have
        /// established that the controller is in <c>Stepping</c> mode with no outstanding ACKs.
        /// </summary>
        private GlobalTime ExecuteStep(float fixedDelta)
        {
            _frameNumber++;
            float scaledDelta       = fixedDelta * _timeScale;
            _totalTime             += scaledDelta;
            _unscaledTotalTime     += fixedDelta;
            _totalWallTicks        += (long)(fixedDelta * TimeSpan.TicksPerSecond);
            _pendingStepDelta      += scaledDelta;
            _pendingUnscaledStepDelta += fixedDelta;

            _eventBus.PublishManaged(new AdvanceFrameIntent
            {
                FrameID       = _frameNumber,
                FixedDelta    = fixedDelta,
                TargetSimTime = _totalTime,
            });

            // Re-arm the pending ACK set so the next Step() blocks until all slaves confirm.
            _pendingAcks.Clear();                 // CE-4412: reuse the set, no per-step allocation
            foreach (int slave in _expectedSlaves) _pendingAcks.Add(slave);   // struct enumerator - UnionWith allocated

            // CE-4412: one line per step is a per-step cost (Run to = thousands of steps) - Trace only,
            // behind the level check so a disabled line formats nothing and boxes nothing.
            if (Fdp.Core.Logging.FdpLog<MasterSyncController>.IsTraceEnabled)
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Trace(
                    "[TimeSync] STEP #{0}. SimTime: {1}, StepSize: {2:F4}s, Waiting for nodes: [{3}]",
                    _frameNumber,
                    TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"),
                    fixedDelta,
                    string.Join(", ", _pendingAcks));

            return BuildGlobalTime(scaledDelta, fixedDelta);
        }

        // ── Mode switching ───────────────────────────────────────────────────

        /// <summary>
        /// Initiates a transition to Deterministic (lockstep) mode using the Future Barrier
        /// protocol.  Computes a barrier as
        /// <c>_totalWallTicks + config.LookaheadWallTicks</c> and broadcasts a
        /// <see cref="SwitchTimeModeEvent"/> with <c>TargetMode = Deterministic</c>.
        /// The actual switch to <c>Stepping</c> happens inside <see cref="Update()"/> when
        /// the virtual wall clock crosses the barrier.
        /// </summary>
        /// <param name="slaveNodeIds">
        /// The roster of slave node IDs that must ACK every step during lockstep. Replaces any prior slave set.
        /// </param>
        /// <summary>⭐ P3 — replace the participating set now; drop the pending ACKs of nodes no longer in it.</summary>
        private void ApplySlaveSet(HashSet<int> slaveNodeIds)
        {
            _expectedSlaves.Clear();
            _expectedSlaves.UnionWith(slaveNodeIds);
            int before = _pendingAcks.Count;
            _pendingAcks.IntersectWith(slaveNodeIds);
            if (_pendingAcks.Count != before)
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] slave set changed — the step in flight no longer waits for {0} node(s); remaining [{1}].",
                    before - _pendingAcks.Count, string.Join(", ", _pendingAcks));
        }

        public void SwitchToDeterministic(HashSet<int> slaveNodeIds, bool byOperator = false)
        {
            _expectedSlaves.Clear();
            if (slaveNodeIds != null)
                _expectedSlaves.UnionWith(slaveNodeIds);

            // ⭐⭐ CE-3547 — a second pause while the clock runs on to a barrier keeps THAT barrier (a new one would move the
            //   instant every node is already running to); it is announced again, so a node that missed it follows.
            //   ⛔ A NON-operator pause (a seek, a review, a restore, a stop) falls through: it freezes NOW, which cancels the run-on.
            if (_mode == MasterMode.BarrierPending && _runsToBarrier && byOperator)
            {
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] PAUSE (already running to the barrier at SimTime {0:F3}s) — announced again.", _barrierSimTime);
                _eventBus.Publish(_barrierEvent);
                return;
            }

            // Always use the physical clock for the barrier; _totalWallTicks may have drifted
            // synthetically during previous lockstep sessions.
            long barrierWallTicks       = _getTick() + _config.LookaheadWallTicks;

            // ⭐⭐ CE-3547 (R-4312, mgmt-1 §5.6.5) — the CLUSTER stops at a FUTURE instant: the snapshot is the sim time at the
            //   barrier and this clock runs on to it like every node. ⛔ Before, it froze here, and every node — still running
            //   while the event travelled — snapped BACK to this instant at the barrier and re-lived that sim time (−0.17 s on a
            //   two-process split). `_totalTime` belongs to `_lastTickSample` (Update samples the tick after draining the intents).
            //   ⭐ Only an OPERATOR's pause of a RUNNING, LIVE cluster runs on (FutureBarrierNow); the editor and every internal pause stop at once.
            _runsToBarrier = byOperator && _mode == MasterMode.Continuous && _timeScale > 0f && (FutureBarrierNow?.Invoke() ?? false);
            double snapshot = _totalTime;
            if (_runsToBarrier)
                snapshot += (double)(barrierWallTicks - _lastTickSample) / TimeSpan.TicksPerSecond * _timeScale;
            _barrierSimTime             = snapshot;
            _pendingBarrierWallTicks    = barrierWallTicks;
            _mode                       = MasterMode.BarrierPending;

            Fdp.Core.Logging.FdpLog<MasterSyncController>.Debug(
                "[TC3][Master] PAUSE issued. BarrierTicks={0}, SimTime={1}",
                barrierWallTicks,
                TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"));

            Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                "[TimeSync] PAUSE. SimTime: {0}, BarrierTicks: {1}, Expecting ACKs from {2} slave(s): [{3}]",
                TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"),
                barrierWallTicks,
                _expectedSlaves.Count,
                string.Join(", ", _expectedSlaves));

            _barrierEvent = new SwitchTimeModeEvent
            {
                TargetMode       = TimeMode.Deterministic,
                BarrierWallTicks = barrierWallTicks,
                FixedDelta       = _config.FixedDeltaSeconds,
                TimeScale        = _timeScale,
                SimTimeSnapshot  = snapshot,   // Bug 1 fix: was 0; slave needs this to sync on Pause · CE-3547: the time AT the barrier
                RunToBarrier     = _runsToBarrier,
            };
            _eventBus.Publish(_barrierEvent);
        }

        /// <summary>
        /// Initiates an immediate return to Continuous mode.
        /// Idempotent: no-op if already in <c>Continuous</c> with no pending barrier.
        /// Cancels any in-flight barrier, captures <c>SimTimeSnapshot</c>, and broadcasts
        /// a <see cref="SwitchTimeModeEvent"/> with <c>TargetMode = Continuous</c>.
        /// </summary>
        /// <param name="resumeTimeScale">
        /// When positive, updates <c>_timeScale</c> atomically with the resume event.
        /// When zero (default), retains the current time scale.
        /// </param>
        public void SwitchToContinuous(float resumeTimeScale = 0f)
        {
            // ⭐⭐⭐ CE-4087 — IDEMPOTENT IN STATE, NEVER SWALLOWED ON THE WIRE. A resume to a master that is already running used to
            //   return here without a log line and without a sample, so a node that was left behind — it missed the first resume, or
            //   sits on a stale pause — could never be brought back by pressing play: the operator's command reached the master and
            //   vanished (measured live: CGF and SimHost stayed `isPaused:true totalTime:0` while the master ran, and later
            //   /sim/pause and /sim/play "logged NOTHING on the master").
            //   ⇒ the mode, the sim time and the rate are untouched, but the running state is ANNOUNCED AGAIN (the same Continuous
            //   sample JumpWhileRunning publishes; followers re-anchor to the master's own sim time, a no-op for a node that is
            //   already right) and the command is LOGGED. The anchor is the tick `_totalTime` was last computed at, so the sample is
            //   exact; a requested scale applies as it does on any resume.
            if (_mode == MasterMode.Continuous && _pendingBarrierWallTicks < 0)
            {
                if (resumeTimeScale > 0f)
                    _timeScale = resumeTimeScale;

                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] RESUME (already running). SimTime: {0} — the running state is announced again so a node that missed it follows.",
                    TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"));

                _eventBus.Publish(new SwitchTimeModeEvent
                {
                    TargetMode       = TimeMode.Continuous,
                    BarrierWallTicks = _lastTickSample,   // the physical tick `_totalTime` belongs to
                    SimTimeSnapshot  = _totalTime,
                    TimeScale        = _timeScale,
                    FixedDelta       = 0f,
                });
                return;
            }

            Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                "[TimeSync] RESUME. SimTime: {0}, Cleared {1} pending ACK(s), dropped {2} queued step(s).",
                TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"),
                _pendingAcks.Count,
                _queuedStepDeltas.Count);

            _pendingAcks.Clear();

            // A step deferred during THIS pause is meaningless once time is free-running again —
            // releasing it into the next pause would step a cluster the operator did not ask to
            // step. Dropping is stated in the log above, so it is still not silent.
            _queuedStepDeltas.Clear();

            _pendingBarrierWallTicks = -1;
            _runsToBarrier           = false;
            double simTimeSnapshot   = _totalTime;
            _mode                    = MasterMode.Continuous;

            if (resumeTimeScale > 0f)
                _timeScale = resumeTimeScale;

            // Re-anchor the wall-clock baseline to the REAL clock so the slave's formula
            // (SyncedWallTicks - BarrierWallTicks) picks up from "now" rather than from
            // a synthetic tick value that accumulated (fixedDelta × Freq) per Step() and
            // has drifted from the real clock by the difference between real stepping time
            // and the sum of nominal step deltas.
            long now = _getTick();
            _totalWallTicks = now;
            _lastTickSample = now;  // prevent a large catch-up spike on the very next Update()

            _eventBus.Publish(new SwitchTimeModeEvent
            {
                TargetMode       = TimeMode.Continuous,
                BarrierWallTicks = now,  // real-clock anchor so slaves compute correct elapsed-since-resume
                SimTimeSnapshot  = simTimeSnapshot,
                TimeScale        = _timeScale,
                FixedDelta       = 0f,
            });
        }

        /// <summary>
        /// The ONE time discontinuity: jumps the clock to <paramref name="position"/> and pauses (Deterministic).
        /// Every position field is applied — <see cref="GlobalTime.FrameNumber"/>, <see cref="GlobalTime.TotalTime"/>,
        /// <see cref="GlobalTime.UnscaledTotalTime"/>, <see cref="GlobalTime.TotalWallTicks"/> — so nothing is left
        /// from the old timeline. <see cref="GlobalTime.TimeScale"/> is NOT part of a position and is left alone: the
        /// playback rate is its own control (<see cref="SetTimeScale"/>; the replay freeze/restore owns it around a branch).
        /// <para>Unlike <see cref="SwitchToDeterministic"/>, no future-barrier window is used — the published
        /// <see cref="SwitchTimeModeEvent"/> carries a <c>BarrierWallTicks</c> already in the past, so slaves snap
        /// immediately via the instant-snap path in <c>SlaveSyncController</c>. The abrupt-reset interlock:
        /// <c>docs/designs/cgf-1/mgmt-DESIGN.md</c> §5.6.4.</para>
        /// <para>Callers say WHY (a seek, a live branch, a scenario load); the clock only knows WHERE.</para>
        /// </summary>
        /// <param name="position">The time position to jump to.</param>
        /// <param name="slaveNodeIds">The slave roster that ACKs later steps; <see langword="null"/> keeps the current one.</param>
        public void SnapAndPause(GlobalTime position, HashSet<int>? slaveNodeIds = null)
        {
            _timelineEpoch++;   // ⭐ CE-3293 (R-3036 rule 7) — the kernel restarts the event history on it
            _frameNumber       = position.FrameNumber;
            _totalTime         = position.TotalTime;
            _unscaledTotalTime = position.UnscaledTotalTime;
            _totalWallTicks    = position.TotalWallTicks;
            _mode              = MasterMode.Stepping;
            _pendingAcks       = new HashSet<int>();
            _queuedStepDeltas.Clear();
            _pendingBarrierWallTicks = -1;
            _runsToBarrier           = false;

            if (slaveNodeIds != null)
            {
                _expectedSlaves.Clear();
                _expectedSlaves.UnionWith(slaveNodeIds);
            }

            _eventBus.Publish(new SwitchTimeModeEvent
            {
                TargetMode       = TimeMode.Deterministic,
                BarrierWallTicks = _getTick(),
                SimTimeSnapshot  = _totalTime,
                TimeScale        = _timeScale,
                FixedDelta       = _config.FixedDeltaSeconds,
            });

            _lastTickSample = _getTick();
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3329</c> P1 (R4 as amended, F14) — a RUNNING clock moves its sim time to <paramref name="totalTime"/> and keeps running:
        /// the mode, the rate and the <see cref="TimelineEpoch"/> are untouched (⛔ <see cref="SnapAndPause"/> moves the epoch, and the
        /// kernel then resets every slot). Slaves follow through the ordinary resume path (a Continuous <see cref="SwitchTimeModeEvent"/>
        /// carrying the new sim time), so every node's playhead lands on the same instant. Wall ticks move by the same amount.
        /// A paused / stepping clock ignores it: a seek is the way to move one.
        /// </summary>
        public void JumpWhileRunning(double totalTime)
        {
            if (_mode != MasterMode.Continuous) return;
            double delta = totalTime - _totalTime;
            _totalTime         = totalTime;
            _unscaledTotalTime += delta;
            _totalWallTicks    += (long)(delta * TimeSpan.TicksPerSecond);
            _eventBus.Publish(new SwitchTimeModeEvent
            {
                TargetMode       = TimeMode.Continuous,
                BarrierWallTicks = _getTick(),
                SimTimeSnapshot  = _totalTime,
                TimeScale        = _timeScale,
                FixedDelta       = _config.FixedDeltaSeconds,
            });
        }

        // ── Private helpers ──────────────────────────────────────────────────

        private GlobalTime UpdateContinuous(
            long   currentTicks,
            long   elapsedTicks,
            double elapsedSeconds,
            float  scaledDelta)
        {
            _frameNumber++;
            _totalTime         += scaledDelta;
            _unscaledTotalTime += elapsedSeconds;
            _totalWallTicks    += elapsedTicks;

            return BuildGlobalTime(scaledDelta, (float)elapsedSeconds);
        }

        private GlobalTime UpdateBarrierPending(
            long   currentTicks,
            long   elapsedTicks,
            double elapsedSeconds,
            float  scaledDelta)
        {
            if (_runsToBarrier)
                return RunToBarrier(elapsedTicks, elapsedSeconds, scaledDelta);

            // Bug fix: do NOT advance _totalTime during BarrierPending.
            // Sim time is logically frozen from the moment SwitchToDeterministic() is called.
            // The SwitchTimeModeEvent already carries SimTimeSnapshot = _totalTime (the paused
            // value) so slaves snap to that exact value.  If the master continues accumulating
            // here it goes 200ms+ ahead of slaves (= LookaheadWallTicks), causing the cluster
            // UI to show a different paused time than all slave nodes.
            // Only _totalWallTicks advances — that is what the barrier check needs.
            _totalWallTicks    += elapsedTicks;

            // Evaluate against the physical clock.  _totalWallTicks may be synthetic after stepping.
            if (_getTick() >= _pendingBarrierWallTicks)
            {
                _mode        = MasterMode.Stepping;
                // _pendingAcks starts empty; the first Step() populates it from _expectedSlaves.
                _pendingAcks = new HashSet<int>();
            }

            return BuildGlobalTime(0.0f, 0.0f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3547</c> — the Future Barrier window of a CLUSTER pause: the clock keeps running, never past the announced
        /// instant, and lands on it exactly on the frame the barrier is reached (the delta of that frame carries the remainder), then
        /// steps. Every node does the same, so the cluster pauses at one sim instant and no node goes back.
        /// </summary>
        private GlobalTime RunToBarrier(long elapsedTicks, double elapsedSeconds, float scaledDelta)
        {
            _frameNumber++;
            _unscaledTotalTime += elapsedSeconds;
            _totalWallTicks    += elapsedTicks;

            double before = _totalTime;
            bool   hit    = _getTick() >= _pendingBarrierWallTicks;
            double next   = before + scaledDelta;
            if (hit || next > _barrierSimTime) next = _barrierSimTime;
            if (next < before) next = before;   // ⛔ never back (a clock already past the instant cannot happen — it is clamped)
            _totalTime = next;

            if (hit)
            {
                _mode          = MasterMode.Stepping;
                _runsToBarrier = false;
                _pendingAcks   = new HashSet<int>();
                Fdp.Core.Logging.FdpLog<MasterSyncController>.Info(
                    "[TimeSync] PAUSED at the barrier. SimTime: {0:F3}s.", _totalTime);
            }
            return BuildGlobalTime((float)(next - before), (float)elapsedSeconds);
        }

        private GlobalTime UpdateStepping(long elapsedTicks)
        {
            // Drain any incoming ACKs from slaves.  Unknown node IDs are silently discarded.
            var acks = _eventBus.ReadManaged<FrameStepCompletedEvent>();
            bool wasWaiting = _pendingAcks.Count > 0;

            for (int i = 0; i < acks.Count; i++)
            {
                if (_pendingAcks.Remove(acks[i].NodeID) && Fdp.Core.Logging.FdpLog<MasterSyncController>.IsTraceEnabled)
                    Fdp.Core.Logging.FdpLog<MasterSyncController>.Trace(
                        "[TC3][Master] ACKs remaining={0}", _pendingAcks.Count);
            }

            if (wasWaiting && _pendingAcks.Count == 0)
            {
                if (Fdp.Core.Logging.FdpLog<MasterSyncController>.IsTraceEnabled)
                    Fdp.Core.Logging.FdpLog<MasterSyncController>.Trace(
                        "[TimeSync] STEP SUCCESS. All slaves ACKed. SimTime: {0}",
                        TimeSpan.FromSeconds(_totalTime).ToString(@"hh\:mm\:ss\.fff"));
            }

            _totalWallTicks += elapsedTicks;

            // AS-14: the ACK set is clear, so a step deferred while it was outstanding may now be
            // issued. Exactly one per frame — the next one waits for this one's ACKs, which is the
            // whole point of the guard. Must run BEFORE _pendingStepDelta is drained below so the
            // released step's delta is reported in this frame's GlobalTime, exactly as a directly
            // issued step would be.
            if (_pendingAcks.Count == 0 && _queuedStepDeltas.Count > 0)
            {
                float queued = _queuedStepDeltas.Dequeue();
                if (Fdp.Core.Logging.FdpLog<MasterSyncController>.IsTraceEnabled)   // CE-4412: per step
                    Fdp.Core.Logging.FdpLog<MasterSyncController>.Trace(
                        "[TimeSync] STEP RELEASED from queue. Delta={0:F4}s, still queued={1}.",
                        queued, _queuedStepDeltas.Count);
                ExecuteStep(queued);
            }

            float dt = _pendingStepDelta;
            float unscaledDt = _pendingUnscaledStepDelta;
            _pendingStepDelta = 0f;
            _pendingUnscaledStepDelta = 0f;

            return BuildGlobalTime(dt, unscaledDt);
        }

        private GlobalTime BuildGlobalTime(float deltaTime, float unscaledDelta) =>
            new GlobalTime
            {
                FrameNumber      = _frameNumber,
                DeltaTime        = deltaTime,
                TotalTime        = _totalTime,
                TimeScale        = _timeScale,
                UnscaledDeltaTime = unscaledDelta,
                UnscaledTotalTime = _unscaledTotalTime,
                StartWallTicks   = 0,
                TotalWallTicks   = _totalWallTicks,
            };
    }
}
