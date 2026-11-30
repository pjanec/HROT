using Fdp.Core;

namespace Fdp.Toolkit.Orchestration
{
    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == TransitionState</c> arrives. Consumed by <c>ClusterMaster</c>.
    /// </summary>
    [EventId(9050)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct TransitionStateIntent
    {
        public Guid TransactionId;
        public ClusterState TargetState;
        /// <summary>Target wall-clock tick; 0 = not specified.</summary>
        public long TargetWallTicks;
        public string? ScenarioId;
        public ExerciseId ExerciseId;
        public string? TimeMode;
        /// <summary>⭐ CE-3299 D17 (R-3045) — the live session's recording mode: 0 = FULL, N &gt; 0 = a keyframe every N s of sim time.</summary>
        public double CheckpointingSeconds;
        /// <summary>⭐ CE-3329 P1 (R-3057 R11) — a replay's entry point in the RECORDED sim time (<c>atSimSeconds</c>); the master turns it
        /// into wall ticks with the cluster's time map. Wins over <see cref="TargetWallTicks"/> when set.</summary>
        public double? TargetSimSeconds;
        /// <summary>⭐ CE-4090 (AQ108 D14, §5a) — a live load that MUST record whatever the cluster's <i>Record live runs</i> setting says: the
        /// scenario verifier compares the run's recording against a golden, so a verify run with recording off would fail for no reason.
        /// Default false = follow the setting.</summary>
        public bool ForceRecording;
        /// <summary>⭐ Macros S3a ⑦ (SR-41, SR-176) — a LOAD's scenario args: a JSON object, param name → value, applied over the scenario
        /// header's defaults on every node and kept in the recording. Null = none (the defaults).</summary>
        public string? ScenarioArgsJson;
        /// <summary>⭐ CE-4099 (AQ108 §4c A7, §4c.3) — a load into editing that RECOVERS the scenario's autosave: the nodes stage its
        /// <c>.autosave/autosave.json</c> as the <c>scenario.json</c> of THIS load (the name and folder stay); the cluster then reads "changed" until a
        /// real save. Refused when there is none or it is stale.</summary>
        public bool RecoverAutosave;
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == ManageEpisode</c> arrives. Consumed by <c>ClusterMaster</c>.
    /// </summary>
    [EventId(9051)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct ManageEpisodeIntent
    {
        public Guid TransactionId;
        /// <summary>⭐ CE-4764 — the episode op, ONE shape (<see cref="Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec"/>): was <c>IsStart</c> / <c>EpisodeId</c> / <c>ScenarioId</c> as loose fields.</summary>
        public Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec Spec;
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == ReplaySeek</c> arrives. Consumed by <c>ClusterMaster</c>.
    /// </summary>
    [EventId(9052)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct SeekReplayIntent
    {
        public Guid RequestId;
        public long TargetWallTicks;
        /// <summary>⭐ CE-3329 P1 (R-3057 R11) — the target in the RECORDED sim time (<c>atSimSeconds</c>): the master resolves it to wall
        /// ticks with the cluster's time map (a paused instant lands at its end — the pause's changes shown). Nodes are unchanged.</summary>
        public double? TargetSimSeconds;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3329</c> P1 (R-3058) — the replay's time AXIS, a property of the cluster's replay session: it decides what the
    /// timeline draws, what a seek means and how playback runs — on <see cref="ReplayAxis.Sim"/> a paused stretch is jumped over, on
    /// <see cref="ReplayAxis.Wall"/> it plays out. Any host asks; the master's <c>ReplayClockProcessManager</c> holds it.
    /// 📄 docs/DESIGN_Replay_Time_Axis_And_Review.md §5 R2.
    /// </summary>
    [EventId(9069)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct SetReplayAxisIntent
    {
        public Guid RequestId;
        public ReplayAxis Axis;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4090</c> (AQ108 D14) — set the cluster-wide RUN SETTINGS: today <i>Record live runs</i> (default ON). A setting of the
    /// MASTER (⛔ never per host — two hosts would disagree about whether a run records); it takes effect at the NEXT live load and
    /// travels to every node on that load's payload. Any host asks. 📄 Architect_Question_108_Run_Mode_Picker.md D14, D22.
    /// </summary>
    [EventId(9074)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct SetRunSettingsIntent
    {
        public Guid RequestId;
        /// <summary>Whether a live run starts a recording. ⭐ The scenario verifier forces recording on regardless (<see cref="TransitionStateIntent.ForceRecording"/>).</summary>
        /// <summary>⭐ CE-3341: <see langword="null"/> = leave the setting as it is (a sender that only changes the armed mode).</summary>
        public bool? RecordLiveRuns;
        /// <summary>⭐ CE-3341 (AQ108 D12a, R-3068) — the cluster's armed run mode; <see langword="null"/> = no change (an older sender changes nothing).</summary>
        public ClusterArmedMode? Armed;
        /// <summary>⭐ AQ108 D15 (CE-4100 ①) — the cluster's <i>Ask to keep recordings</i> setting; <see langword="null"/> = no change (an older sender, or one that sets only another setting).</summary>
        public bool? AskToKeepRecordings;
        /// <summary>⭐ Node Features F-16 — the cluster's feature overrides (the whole list); <see langword="null"/> = no change, empty = none.</summary>
        public FeatureOverrideSpec[]? FeatureOverrides;
        /// <summary>⭐ CE-3415 (AQ108 §0 D31) — the cluster's <i>Start immediately</i> setting: a Live load resumes by itself instead of pausing at 0:00 for the briefing; <see langword="null"/> = no change.</summary>
        public bool? StartLiveImmediately;
        /// <summary>⭐ CE-4099 phase 2 (AQ108 §4c.2 A1) — the cluster's <i>Autosave</i> interval in MINUTES while editing a scenario; 0 = off; <see langword="null"/> = no change. A negative value is treated as 0 by the master.</summary>
        public int? AutosaveMinutes;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3329 §12n</c> — set or clear the replay's LOOP range: a SESSION setting of the cluster's replay clock, held by the master
    /// and enforced by its <c>ReplayClockProcessManager</c> (⛔ never per host — two panels would fight over one clock). Bounds are
    /// WALL seconds after the replay's zero, OR the recording's SIM seconds (the master resolves them with its time map); all null = clear.
    /// 📄 docs/DESIGN_Replay_Time_Axis_And_Review.md §12n.
    /// </summary>
    [EventId(9072)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct SetReplayLoopIntent
    {
        public Guid RequestId;
        public double? FromSeconds;
        public double? ToSeconds;
        public double? FromSimSeconds;
        public double? ToSimSeconds;

        /// <summary>A clear: no bound set.</summary>
        public bool IsClear => FromSeconds is null && ToSeconds is null && FromSimSeconds is null && ToSimSeconds is null;

        /// <summary>
        /// ⭐ §12n — the ONE resolution and validation of a loop request (the master's and the Replay Browser's own clock both use it):
        /// sim bounds go through <paramref name="relativeSecondsForSim"/> (seconds after the zero, null = unresolvable); valid only
        /// <c>0 ≤ from &lt; to ≤ length</c> (length checked when &gt; 0). <see langword="null"/> = refused (and for a clear — test
        /// <see cref="IsClear"/> first).
        /// </summary>
        public (double FromSeconds, double ToSeconds)? Resolve(System.Func<double, double?> relativeSecondsForSim, double lengthSeconds)
        {
            double? from = null, to = null;
            if (FromSimSeconds.HasValue || ToSimSeconds.HasValue)
            {
                if (FromSimSeconds is { } fs && ToSimSeconds is { } ts) { from = relativeSecondsForSim(fs); to = relativeSecondsForSim(ts); }
            }
            else if (FromSeconds is { } fw && ToSeconds is { } tw) { from = fw; to = tw; }

            if (from is not { } f || to is not { } t || double.IsNaN(f) || double.IsNaN(t) || f < 0 || f >= t) return null;
            if (lengthSeconds > 0 && t > lengthSeconds) return null;
            return (f, t);
        }
    }

    /// <summary>⭐ CE-3329 R-3058 — the two views of the ONE replay clock (wall). <see cref="Sim"/> is the default (R2).</summary>
    public enum ReplayAxis
    {
        /// <summary>The run's own clock: every paused stretch collapsed to the instant it ended.</summary>
        Sim = 0,

        /// <summary>The wall clock the nodes align on (R-4012): pauses play out.</summary>
        Wall = 1,
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == CancelOperation</c> arrives. Consumed by <c>ClusterMaster</c>.
    /// </summary>
    [EventId(9053)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct CancelOperationIntent
    {
        public Guid TargetRequestId;
    }

    /// <summary>
    /// Discriminator for storage operations dispatched via <see cref="ExecuteStorageOpIntent"/>.
    /// </summary>
    public enum StorageOpType
    {
        Export,
        Import,

        // CE-278: the legacy .fdp-archive scenario-save op (op=2) was retired; the name is reclaimed below
        // by the declarative JSON scenario save (formerly SaveScenarioJson), the operation CGF-1 always meant.

        /// <summary>
        /// ⭐⭐⭐ CE-275 ③ — the DECLARATIVE scenario save (per-node gated <c>ScenarioSerializer</c> JSON).
        /// CE-278: reclaims the name <c>SaveScenario</c> (was <c>SaveScenarioJson</c>) after the legacy
        /// .fdp-archive op=2 was retired — this is the operation CGF-1 always meant by "SaveScenario".
        /// Carries a <see cref="ExecuteStorageOpIntent.ScenarioName"/>; the fan-out runs the ONE gated
        /// scenario save handler on EVERY host (IG included — it can author persistable entities; it just
        /// usually owns nothing savable, so its file is empty BY THE GATE, not by a missing handler) so
        /// each host writes exactly the slice it owns.
        /// 📄 docs/DESIGN_Distributed_Scenario_Persistence.md §4.
        /// </summary>
        SaveScenario,

        /// <summary>⭐ CE-4090 (AQ108 D15) — discard an UNARCHIVED recording: <see cref="ExecuteStorageOpIntent.ExerciseId"/>'s ledger entry and
        /// its staging copies (<c>ExerciseRetention.Delete</c>, CE-3218). ⛔ Not a kept (archived) exercise, and not the run still recording.</summary>
        Delete,

        /// <summary>⭐ New scenario N2 (R-4135) — write a BLANK scenario at the master: <see cref="ExecuteStorageOpIntent.ScenarioName"/>, its terrain in
        /// <see cref="ExecuteStorageOpIntent.HeaderJson"/> (<c>{"terrainName": …}</c>). ⭐ The master runs it BEFORE the frame's load transitions, so a
        /// create and the load of the same name sent together are ordered by construction. Refused: an existing name, an unknown terrain.</summary>
        CreateBlankScenario,
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a storage-related DDS
    /// <c>ClusterOpRequest</c> arrives (ExportArchive, ImportArchive, SaveScenario).
    /// Consumed by <c>ClusterMaster</c>.
    /// </summary>
    [EventId(9054)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct ExecuteStorageOpIntent
    {
        public Guid RequestId;
        public StorageOpType Operation;
        public ExerciseId ExerciseId;

        /// <summary>
        /// The relative scenario name / subfolder under the NAS scenarios root to write to. Used ONLY by
        /// <see cref="StorageOpType.SaveScenario"/> (CE-275 ③). ⛔ The operator never picks a full
        /// filesystem path — at most a subfolder of the standard scenarios folder — so this is a name, not
        /// a path. Null/ignored for every other operation.
        /// </summary>
        public string? ScenarioName;

        /// <summary>⭐ CE-4210 MA-9 — <see cref="StorageOpType.SaveScenario"/> only: write ONLY the entities with these <c>EntityGuid</c>s (Save selection as macro). Null / empty = everything, as before.</summary>
        public Guid[]? OnlyGuids;

        /// <summary>⭐ CE-4210 MA-9 — <see cref="StorageOpType.SaveScenario"/> only: the macro header fields (the object <c>ScenarioHeaderJson.Write</c> produces) the slice header uses INSTEAD of the resident's. Null / empty = from the resident, as before.</summary>
        public string? HeaderJson;

        /// <summary>⭐ CE-4330 ② — who asked (a station name), shown on the job; empty when not said.</summary>
        public string? AskedBy;

        /// <summary>⭐ CE-4330 ⑦ (R-4174) — a <see cref="StorageOpType.Delete"/> of an ARCHIVED exercise (its NAS folder), not a discard of an unarchived one.</summary>
        public bool FromArchive;
    }

    /// <summary>
    /// Published by <c>ClusterMaster</c> when a storage operation completes.
    /// Consumed by translators to write the DDS <c>ClusterOpStatus</c> topic.
    /// </summary>
    [EventId(9055)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct StorageOpCompletedEvent
    {
        public Guid RequestId;
        public OrchestrationStatusCode StatusCode;
        public int SuccessCount;
        public int FailureCount;
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == TakeCheckpoint</c> arrives (and by local panels). ⭐ CE-3299 B3 (R-3044): it names a keyframe
    /// every node's recording writes at one wall time; the optional <see cref="Label"/> rides the request's <c>PayloadJson</c>.
    /// </summary>
    [EventId(9056)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct TakeCheckpointIntent
    {
        public Guid RequestId;
        /// <summary>⭐ CE-3299 B3 — the checkpoint's name; null ⇒ the master names it after its wall time.</summary>
        public string? Label;
        /// <summary>⭐ CE-1467 (e) — a MARK's record (Bookmarks §2: <i>TakeCheckpoint + the note</i>): the master adds it under the label it ACTUALLY used, which it makes unique
        /// (two stations pressing B together asked for the same <see cref="Label"/>). Null = a plain checkpoint.</summary>
        public ExerciseNote? Note;
    }

    /// <summary>
    /// ⭐ CE-3299 B3 (R-3044 "collect") — export checkpoint <see cref="Label"/> on every node as a one-frame recording beside that
    /// node's recording (a bug report's state). Published by <c>ClusterOpMasterTranslator</c> for a DDS <c>CollectCheckpoint</c>.
    /// </summary>
    [EventId(9067)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct CollectCheckpointIntent
    {
        public Guid RequestId;
        public string? Label;
    }

    /// <summary>
    /// ⭐ CE-3299 B4 — restore checkpoint <see cref="Label"/> on every node and go on live, paused, as a NEW exercise (D18).
    /// Published by <c>ClusterOpMasterTranslator</c> for a DDS <c>RestoreCheckpoint</c>.
    /// </summary>
    [EventId(9068)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct RestoreCheckpointIntent
    {
        public Guid RequestId;
        public string? Label;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4093</c> (AQ108 D20) — ask the master for a CHECK ROUND: every node answers whether its whole world differs from its baseline; the
    /// master's answer is an <see cref="UnsavedCheckResult"/> on <c>ClusterOpCompletedEvent</c> (RequestId = this one). Refused outside editing.
    /// Published by <c>ClusterOpMasterTranslator</c> for a DDS <c>CheckUnsaved</c>, and by any host's debug surface / UI. No payload.
    /// </summary>
    [EventId(9075)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct CheckUnsavedIntent
    {
        public Guid RequestId;
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == LoadZone</c> arrives.
    /// <para>
    /// ✅ CONSUMED since `2026-09-17` by <c>ClusterMaster.ProcessLoadZoneIntents</c>, which starts ONE
    /// <c>PrepareZone</c> → <c>CommitZone</c> round per zone
    /// (<c>docs/DESIGN_Terrain_Zones_And_Assets.md</c> §9.3).
    /// ⚠ HISTORY: this comment previously claimed "Consumed by <c>ClusterMaster</c>" while nothing
    /// subscribed at all — the publish genuinely dead-ended (§4, dead edge 1). It is true again now,
    /// and the rail that keeps it true is <c>ClusterMasterZoneRoundTests</c>.
    /// </para>
    /// </summary>
    [EventId(9057)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct LoadZoneIntent
    {
        public Guid RequestId;
        public string? ZoneId;
    }

    /// <summary>
    /// Published by <c>ClusterOpMasterTranslator</c> when a DDS <c>ClusterOpRequest</c>
    /// with <c>OperationType == DumpDiagnostics</c> arrives. Consumed by
    /// <c>DiagnosticsDumpProcessManager</c> which orchestrates the per-node collection.
    /// <para><c>PayloadJson</c> is a JSON-serialised <c>DiagnosticDumpPayloadDto</c>.</para>
    /// </summary>
    [EventId(9058)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct ExecuteDiagnosticDumpIntent
    {
        public Guid   RequestId;
        /// <summary>JSON-serialised <c>DiagnosticDumpPayloadDto</c> from the ExCon.</summary>
        public string PayloadJson;
    }

    /// <summary>
    /// ⭐⭐ <c>E4</c> — published when a <c>ClusterOpRequest</c> with
    /// <c>OperationType == BuildTerrainAsset</c> arrives. Consumed by
    /// <c>ClusterMaster.ProcessBuildTerrainAssetIntents</c>, which runs ONE
    /// <c>PrepareTerrainAsset</c> → <c>CommitTerrainAsset</c> round over every active node.
    ///
    /// <para>⭐ <c>Kinds</c> names the asset kinds to rebuild; null or empty means ALL. ⚠ Empty is
    /// "everything", not "nothing" — an op that asked for nothing would never be published.</para>
    ///
    /// <para>⛔ <b>EVENT ID 9061 IS PERMANENT (<c>R-42</c>), and it was chosen by measuring the whole
    /// 9xxx range rather than taking "the next one after 9058".</b> 📐 That sweep found <b>9059 already
    /// used TWICE</b> — <c>StagingRemapPublishedEvent</c> (Fdp.Toolkits.Orchestration) and
    /// <c>MergeLogsIntent</c> (Hrot.Orchestrator), both production — and 9060 taken by
    /// <c>MergeLogsCompletedEvent</c>. ⇒ 9061 is the first genuinely free value. The 9059 collision is
    /// PRE-EXISTING and reported separately; it is not this intent's to fix.</para>
    ///
    /// 📄 docs/DESIGN_Terrain_Zones_And_Assets.md §3.1, §9.2 U3, §8.3 N5.
    /// </summary>
    [EventId(9061)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct BuildTerrainAssetIntent
    {
        public Guid      RequestId;
        /// <summary>Asset kinds to rebuild; <c>null</c>/empty means all.</summary>
        public string[]? Kinds;
    }

    /// <summary>
    /// ⭐ CE-3021 — an explicit, user-triggered asset operation: PUBLISH an author's <see cref="Kind"/> tree to NAS, or
    /// REFRESH it from NAS (docs/DESIGN_Asset_Management.md §5, §7.3c, §10 D7). Carried on the wire as
    /// <c>ClusterOpType.PublishAssets</c> / <c>RefreshAssets</c> with an <c>AssetOpPayloadDto</c>.
    /// </summary>
    [EventId(9062)]
    [DataPolicy(DataPolicy.NoReplay)]
    public struct AssetOpIntent
    {
        public Guid    RequestId;
        /// <summary>false = publish (node→NAS), true = refresh (NAS→the author's folder).</summary>
        public bool    Refresh;
        /// <summary>The behaviour-asset kind id (<c>blueprint</c>, <c>btree</c>, <c>hsm</c>).</summary>
        public string? Kind;
        /// <summary>The authoring node.</summary>
        public NodeId     NodeId;
    }
}
