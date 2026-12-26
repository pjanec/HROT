using System;
using System.Threading;
using System.Threading.Tasks;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Orchestration.Preview;
using Fdp.Toolkit.Replay;

namespace Fdp.Toolkit.Orchestration.Handlers
{
    /// <summary>
    /// Reference implementation of the dry-run snapshot / rewind handler (CGF1-G0405).
    ///
    /// <para>
    /// Handles <c>PrepareState (operationId=1)</c> payloads that target
    /// <c>ClusterState.LoadingPreview</c> or <c>ClusterState.UnloadingPreview</c>.
    /// All other <c>PrepareState</c> targets are passed through as no-ops.
    /// </para>
    ///
    /// <para>
    /// <b>LoadingPreview:</b> captures a RAM snapshot of the live
    /// <see cref="EntityRepository"/> so that the cluster can preview a scenario
    /// branch without modifying the authoritative state.
    /// </para>
    ///
    /// <para>
    /// <b>UnloadingPreview:</b> restores the live repository from the snapshot,
    /// effectively rewinding all changes made during the dry-run session.
    /// </para>
    ///
    /// <para>
    /// This handler never performs disk I/O and does not implement
    /// <see cref="ITickableClusterStateHandler"/>.
    /// </para>
    ///
    /// <para>
    /// Subsystems that carry no <see cref="EntityRepository"/> (ExCon, CGF skeleton, IG)
    /// should pass <c>liveRepo: null</c>; <see cref="Commit"/> will log a warning and
    /// skip the copy safely.
    /// </para>
    /// </summary>
    /// <remarks>
    /// ⭐⭐ <c>D14</c> (<c>R-3046</c>) — <b>THE ONE dry-run handler.</b> The editor's twin
    /// (<c>PreviewClusterOpHandler</c>, driven directly by the editor's Play/Stop and registered on no slave) is gone:
    /// the editor's controller calls <see cref="TriggerLoadingPreview"/> / <see cref="TriggerUnloadingPreview"/> on the
    /// SAME instance its cluster slave holds (<c>EcsHostClusterHandlers</c>), so a dry run started from the toolbar
    /// and one started by the cluster master take one path. 📄 docs/DESIGN_Checkpoint_And_Dry_Run_Restore.md §1b U1.
    /// </remarks>
    public sealed class ReferencePreviewHandler : IClusterStateHandler
    {
        private readonly EntityRepository? _liveRepo;

        // ⭐⭐ CE-3299 B2 — the dry run's rewind point is a RAM KEYFRAME (the flight recorder's own format, R-3040), not a SyncFrom copy.
        //   📐 Measured (restore design §1e): after CE-3305 the keyframe rewind puts back the capture point EXACTLY (0 of ≈ 9 000 values on a
        //   live uc-urban-battle), where SyncFrom left a managed component it shares BY REFERENCE mutated (AirPath).
        private WorldKeyframe? _keyframe;

        // ⭐⭐ CE-3565 — ONE type set for every dry run, on every host: the whole ECS (CaptureOptions.DryRun — every type and the singletons). 🔴 Measured
        //   on the split cluster: the nodes' set left out Transient types (HN-016's divergence), so ReportLifecycleOnActive came back from the
        //   abandoned run on SimHost.

        // ⭐ B2 / D4 — the step window restarts after the rewind (a window must not span two worlds). Null: the host has no accumulator.
        private readonly RestoreParticipants _restore;   // ⭐ CE-3565 — the node's ONE restore set (accumulator, ELM, kernel), shared with the checkpoint and the review
        private EventAccumulator.OwedEvents? _owed;     // ⭐ CE-3565 — the events no step had read at Play (the load's, for the first step)

        // ⭐⭐⭐ HN-017 — the SAME bracket the editor's handler uses. 📄 DESIGN_Deterministic_Network_Ids.md §4c.
        // ⭐⭐ This is the handler on the 2PC path — registered on FIVE production ClusterSlaves (IG, CGF ×2,
        //    SimHost, ExCon) — so the master's PrepareState broadcast makes the restore CLUSTER-WIDE with no
        //    new protocol: every node puts back its OWN reservation. 🔒 The user's requirement, `2026-08-23`.
        // ⛔ It shares PreviewStateBracket rather than reimplementing it: HN-016 records that two preview
        //    handlers exist and have already diverged once (includeTransient) — one more divergence is one
        //    too many.
        private readonly PreviewStateBracket? _bracket;

        /// <param name="liveRepo">
        /// The subsystem's authoritative entity repository.
        /// Pass <see langword="null"/> for subsystems that carry no ECS state
        /// (ExCon, IG, CGF skeleton) — the handler then behaves as a no-op for
        /// both LoadingPreview and UnloadingPreview while remaining registered
        /// so the ClusterSlave can ACK the two-phase commit correctly.
        /// </param>
        /// <param name="rewindables">
        /// ⭐⭐ The non-ECS state this NODE must also put back — its id allocator and entity map.
        /// 📄 <c>DESIGN_Deterministic_Network_Ids.md</c> §2b/§4c.
        /// <para>⛔⛔ <b>Pass BOTH or neither</b> — restoring the allocator alone guarantees a duplicate-id
        /// throw from <c>NetworkEntityMap.Register</c> on the second preview.</para>
        /// <para>⚠ Null/empty for the nodes that pass <c>liveRepo: null</c> — they carry no ECS state and no
        /// allocator to rewind.</para>
        /// </param>
        /// <param name="accumulator">⭐ B2 — the host's step-event accumulator, restarted after the rewind (D4).</param>
        /// <param name="scenarioSerializer">⭐ CE-4326 (Presets §9a.2) — the host's scenario serializer: a preset's PARAMS reach the bound fields in place
        /// through it (the one binder, on the entity's file JSON). Null ⇒ a preset's params are not applied in place (counted, and the Preview warns).</param>
        public ReferencePreviewHandler(
            EntityRepository? liveRepo,
            System.Collections.Generic.IEnumerable<IPreviewRewindable>? rewindables = null,
            RestoreParticipants? restore = null,
            Fdp.Toolkit.Scenario.ScenarioSerializer? scenarioSerializer = null)
        {
            ScenarioSerializer = scenarioSerializer;
            _liveRepo    = liveRepo;
            _bracket     = rewindables is null ? null : new PreviewStateBracket(rewindables);
            _restore     = restore ?? RestoreParticipants.None;
        }

        /// <summary>⭐ <c>D14</c> — the local entry point (the editor's Play): the same capture the master's
        /// <c>LoadingPreview</c> commits.</summary>
        public void TriggerLoadingPreview() => LoadingPreviewCommit();

        /// <summary>⭐ <c>D14</c> — the local entry point (the editor's Stop): the same rewind the master's
        /// <c>UnloadingPreview</c> commits.</summary>
        public void TriggerUnloadingPreview() => UnloadingPreviewCommit();

        /// <summary>⭐ <c>CE-1025</c> (R-1031, load design §9.1) — the local entry point for a dry run left WITHOUT a rewind (a load replaces
        /// the world): the keyframe is dropped and the id / entity-map bracket discarded, exactly as <see cref="Abort"/> does.</summary>
        public void TriggerForgetPreview()
        {
            _keyframe = null;
            _unchangedAtPlay = false;   // ⭐ CE-3885
            _bracket?.Discard();
        }

        /// <summary>True between a capture and its rewind.</summary>
        public bool HasSnapshot => _keyframe != null;

        /// <summary>⭐ Exposed for rails — a rail must reach the CONSTRUCTED object.</summary>
        public PreviewStateBracket? TestHook_Bracket => _bracket;

        /// <inheritdoc />
        public bool CanHandle(NodeOpType operation) => operation == NodeOpType.PrepareState;

        /// <inheritdoc />
        public bool CanHandle(ExecuteNodeOpIntent intent)
        {
            if (intent.Operation != NodeOpType.PrepareState) return false;
            return intent.DomainPayload is EditLoadHandlerPayload p &&
                   (p.TargetState == ClusterState.LoadingPreview || p.TargetState == ClusterState.UnloadingPreview);
        }

        /// <inheritdoc />
        public Task<object?> PrepareAsync(ExecuteNodeOpIntent intent, CancellationToken ct)
            => Task.FromResult<object?>(null);

        /// <inheritdoc />
        public void Commit(ExecuteNodeOpIntent intent, EntityRepository? repo)
        {
            var target = intent.DomainPayload switch
            {
                EditLoadHandlerPayload elp => elp.TargetState,
                _                          => (ClusterState)0,
            };

            switch (target)
            {
                case ClusterState.LoadingPreview:
                    LoadingPreviewCommit((intent.DomainPayload as EditLoadHandlerPayload?)?.ScenarioArgsJson);
                    break;

                case ClusterState.UnloadingPreview:
                    UnloadingPreviewCommit();
                    break;
            }
        }

        /// <inheritdoc />
        public void Abort(ExecuteNodeOpIntent intent, EntityRepository? repo)
        {
            _keyframe = null;
            // ⭐ Nothing was rewound ⇒ nothing is restored. Drop the capture rather than applying it.
            _bracket?.Discard();
        }

        // ── Internal test accessor ─────────────────────────────────────────────

        /// <summary>
        /// The dry run's rewind point (a RAM keyframe), or <see langword="null"/> when no dry run is active. Exposed for unit tests only.
        /// </summary>
        public WorldKeyframe? TestHook_Keyframe => _keyframe;

        /// <summary>
        /// ⭐ <c>CE-3885</c> (ui's CE-6592; AQ108 D20 + R-4166) — the node's unsaved-changes check (one per node, the host composition's). A Preview THROWS AWAY what it
        /// did (R-4166: "changes are thrown away on Stop"), so a world that was UNCHANGED when Play was pressed reads unchanged after Stop: the put-back starts a
        /// SETTLING, exactly as a load does (the first steps after the put-back re-run every slow module and re-initialise runtime state — 📐 26 types on
        /// <c>tut-9-underground</c>, the entity index and every authored value identical). ⭐ A world with unsaved edits at Play keeps its old baseline and still
        /// reads changed (D20: anything that changes counts — the edits are not thrown away). Null on a host with no check (a test) ⇒ nothing is re-baselined.
        /// </summary>
        public Fdp.Toolkit.Replay.WorldChangeCheck? ChangeCheck { get; init; }
        private bool _unchangedAtPlay;

        /// <summary>⭐ CE-4326 §9a.2 — the serializer a preset's params are bound through (exposed for the forwarding rail — the CONSTRUCTED object).</summary>
        public Fdp.Toolkit.Scenario.ScenarioSerializer? ScenarioSerializer { get; }

        /// <summary>⭐ CE-4326 — what the last Preview's preset changed (null before any preset Preview).</summary>
        public Fdp.Toolkit.Scenario.PresetInPlace.Result? LastPresetApplied { get; private set; }

        // ── Private helpers ────────────────────────────────────────────────────

        /// <param name="presetArgs">⭐ CE-4326 (Presets §9a) — the Preview's run setup (a preset's args); null / empty = as authored (nothing applied, nothing paid).</param>
        private void LoadingPreviewCommit(string? presetArgs = null)
        {
            if (_liveRepo == null)
            {
                FdpLog<ReferencePreviewHandler>.Warn(
                    "[ReferencePreviewHandler] LoadingPreview: liveRepo is null — snapshot skipped. " +
                    "This subsystem carries no ECS state.");
                _keyframe = null;
                return;
            }

            // ⭐ D14 — two entry points reach this one handler (the master's LoadingPreview, the editor's Play). A second
            //   capture while one is held would move the rewind point forward; the first one stands.
            if (_keyframe != null)
            {
                FdpLog<ReferencePreviewHandler>.Warn(
                    "[ReferencePreviewHandler] LoadingPreview: a dry run is already captured — kept, not re-captured.");
                return;
            }

            _keyframe = WorldKeyframes.Capture(_liveRepo, CaptureOptions.DryRun);
            _unchangedAtPlay = ChangeCheck is { HasBaseline: true, IsSettling: false } check && !check.HasChanged(_liveRepo);   // ⭐ CE-3885 — before the run touches anything
            // ⭐⭐ CE-3565 (restore design §1n) — and what no step has read yet: in a paused Edit the step history holds every event since the load (a
            //   unit's SOP and default behaviour arrive as events at spawn) for the first step. The exit hands them back to that first step, as a
            //   checkpoint's unconsumed events are (CE-3316). ⛔ Dropped before (D2): the second Play's brains never started (measured).
            _owed = _restore.Accumulator?.TakeOwed();

            _bracket?.Capture();

            // ⭐⭐ CE-4326 (Presets §9 / §9a, R-4168) — a Preview WITH a preset: applied IN PLACE, AFTER the capture, so the rewind puts the authored world
            //   (unsaved edits included) back with nothing new. The load's own decisions (PresetInPlace — P1). Default: not called.
            if (!string.IsNullOrWhiteSpace(presetArgs))
            {
                var applied = Fdp.Toolkit.Scenario.PresetInPlace.Apply(_liveRepo, presetArgs, ScenarioSerializer);
                LastPresetApplied = applied;
                if (applied.Refused is { } why)
                    FdpLog<ReferencePreviewHandler>.Warn("[ReferencePreviewHandler] LoadingPreview: the preset was refused — {0}; the Preview runs as authored.", why);
                else
                {
                    FdpLog<ReferencePreviewHandler>.Info("[ReferencePreviewHandler] LoadingPreview: preset applied in place — {0} removed, {1} placed, {2} macro(s) chosen, {3} bound.",
                        applied.Removed, applied.Placed, applied.MacrosChosen, applied.Bound);
                    if (applied.Unbound > 0)
                        FdpLog<ReferencePreviewHandler>.Warn("[ReferencePreviewHandler] LoadingPreview: {0} entit(ies) carry param bindings this host cannot apply in place (no scenario serializer) — they keep their authored values.", applied.Unbound);
                }
            }

            FdpLog<ReferencePreviewHandler>.Info(
                "[ReferencePreviewHandler] LoadingPreview: snapshot captured.");
        }

        private void UnloadingPreviewCommit()
        {
            if (_keyframe == null)
            {
                FdpLog<ReferencePreviewHandler>.Warn(
                    "[ReferencePreviewHandler] UnloadingPreview: no snapshot present — rewind skipped. " +
                    "Was LoadingPreview committed successfully?");
                return;
            }

            if (_liveRepo == null)
            {
                FdpLog<ReferencePreviewHandler>.Warn(
                    "[ReferencePreviewHandler] UnloadingPreview: liveRepo is null — snapshot discarded without rewind.");
                _keyframe = null;
                return;
            }

            // ⭐⭐ CE-3565 (restore design §1n) — THE put-back every restore runs: the keyframe (D8: versions only grow), the captured id pool and entity
            //   map, AfterRestore (D4), the ELM's world replacement, and the history's readers handed back what they were owed at Play, and every
            //   slow module run on the first step (slotsRan: false — Play's start, exactly as after a load). The clock is snapped back by the master afterwards.
            WorldPutBack.Run(_liveRepo, _keyframe, _restore, _bracket, _owed, slotsRan: false);
            _keyframe = null;
            _owed = null;
            if (_unchangedAtPlay) ChangeCheck?.BeginSettling();   // ⭐ CE-3885 — the run is thrown away: the world that was saved is the baseline again, once it settles
            _unchangedAtPlay = false;

            FdpLog<ReferencePreviewHandler>.Info(
                "[ReferencePreviewHandler] UnloadingPreview: live repo rewound to snapshot.");
        }
    }
}
