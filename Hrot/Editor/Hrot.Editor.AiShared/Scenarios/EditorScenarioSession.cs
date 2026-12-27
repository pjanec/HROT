using System;
using System.Threading;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fdp.Core;
using Fdp.Core.Serialization.Migrations;
using Fdp.Toolkit.Orchestration;
using Hrot.ScenarioEditor.Services;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.RunMode;

namespace Hrot.Editor.AiShared.Scenarios;

/// <summary>
/// ⭐⭐⭐ <b>The one implementation of <see cref="IScenarioSession"/> — instantiated by EVERY host.</b>
/// 📄 <b><c>docs/DESIGN_Cgf_Scenario_Session_Slice.md</c></b> §3 ①/③, §4 *(class diagram)*, §5
/// *(sequence)*. Axis-C increment <b>E1</b>; ruling <b>R1</b> — the whole editor moves to shared, and
/// nothing here is capability-level editor-only.
///
/// <para>⭐⭐ <b>The world is a CONSTRUCTOR PARAMETER, and that is the whole reason this slice is
/// cheap.</b> 📐 Measured <c>2026-08-26</c> *(design §2)*: every dependency the scenario half of
/// <c>EditorApplication</c> touched was already engine- or shared-level, and the world was already
/// injected. ⇒ ⛔ nothing had to be re-architected for CGF; the same class simply runs over
/// <c>_context.World</c> and <c>_context.EventBus</c> there.</para>
///
/// <para>⭐⭐⭐ <b>The DEFERRED-LOAD state machine is preserved EXACTLY.</b> An edit-open first asks the
/// cluster for <see cref="ClusterState.Idle"/>; only when <see cref="Update"/> observes idle does it wipe
/// locally and request the target. ⚠ <b>Do not "simplify" this into a single publish</b> — the two-phase
/// shape is what keeps a reload from materialising into a world that is still standing, and it is what
/// <c>DebugApiService.LoadScenarioEdit</c> calls the *"editor driver"* and deliberately prefers.</para>
///
/// <para>⭐ <b>A live load has NO idle hop</b>, deliberately — <c>DebugApiService.LoadScenarioLive</c>:
/// *"Uniform in every host — there is no editor-only live-load driver to prefer."* ⇒ the asymmetry is
/// the design, not an oversight; each node's own live-load handler does its own clearing.</para>
/// </summary>
public sealed class EditorScenarioSession : IScenarioSession, IRunScenarioControl, IHasScenarioDoor, Hrot.UI.Common.RunMode.ISaveInterception
{
    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> (AQ108 §2.11a) — <b>the ONE guarded door in and out of the open scenario.</b> This session's PUBLIC <see cref="OpenForEdit"/> / <see cref="LoadForLive"/> / <see cref="OpenRecording(Guid)"/> /
    /// <see cref="Close"/> are calls on it (a run ⇒ <i>Stop &amp; Load</i> · unsaved edits ⇒ <i>Save / Discard / Cancel</i>); the RAW verbs are EXPLICIT <see cref="IRunScenarioControl"/> members, handed only to the
    /// <see cref="RunModeChoice"/> (<see cref="RunControl"/>). HTTP asks through <see cref="Door"/> with its refusing asker.
    /// </summary>
    public ScenarioDoor Door { get; }

    /// <summary>
    /// ⭐ <c>CE-4101</c> — the RAW verbs, for the run choice and for nobody else (<c>AttachRunChoice</c>): its mode moves (■ in Live, → Preview, go-live from Edit) ask their own R3 confirmation and then must open WITHOUT the door asking again.
    /// ⛔ Any other caller holds the session (<see cref="IScenarioSession"/>) and reaches only the door.
    /// </summary>
    public IRunScenarioControl RunControl => this;

    /// <inheritdoc/>
    public Func<bool>? SaveIntercept { get; set; }

    /// <summary>The file name every scenario directory stores its world under.</summary>
    public const string ScenarioFileName = ContentLayout.ScenarioFileName;

    // ⭐ CE-1439 — BOTH null together on a host with no world of its own (the Orchestrator, the cluster master's window): the only three members that touch them
    //   (ClearWorld, SaveTo, GetMigrationSidecars) then have nothing local to act on. ⛔ Never one without the other.
    private readonly ScenarioFileService?    _fileService;
    private readonly FdpEventBus             _orchestrationBus;
    private readonly EntityRepository?       _world;
    private readonly MigrationAlertManager   _alertManager;
    private readonly Func<string>            _scenariosRoot;

    private string?      _loadedScenarioName;
    private Guid         _heardLoadRequest;   // ⭐ CE-4857 — the last cluster-wide load this session took its name from
    private readonly Func<Fdp.Toolkit.Orchestration.ClusterView?> _clusterView;   // ⭐ CE-1436 — the node's ONE cluster read model; this session folds no state of its own

    // ⭐ CE-295 — every load goes through the ONE shared sequence (Idle first, then the load); this session's own
    //   wait-for-Idle was where the sequence came from, and LoadForLive used to skip it.
    private readonly ScenarioLoadSequence _loads;

    /// <summary>
    /// ⭐ <b>The scenarios root is a DELEGATE, not a captured string</b>, and that is deliberate: the
    /// editor's <c>EditorBootstrap.ScenariosRoot</c> is a computed property over
    /// <c>ClusterConfiguration.Default.NasBasePath</c>. ⛔ Snapshotting it at construction would silently
    /// change when the value is read, so the late binding is preserved.
    /// </summary>
    /// <param name="alertManager">
    /// ⭐ Optional only because a headless rail has no alerts to show; a production host that HAS one must
    /// pass it *(CLAUDE.md's silent-default rule)*. When null a private instance is used, so
    /// <see cref="IsDegraded"/> still answers truthfully.
    /// </param>
    public EditorScenarioSession(
        ScenarioFileService    fileService,
        FdpEventBus            orchestrationBus,
        Func<Fdp.Toolkit.Orchestration.ClusterView?> clusterView,
        EntityRepository       world,
        Func<string>           scenariosRoot,
        MigrationAlertManager? alertManager = null,
        Action?                leaveRun     = null)
        : this(
            fileService ?? throw new ArgumentNullException(nameof(fileService)),
            orchestrationBus, clusterView,
            world       ?? throw new ArgumentNullException(nameof(world)),
            scenariosRoot, alertManager, leaveRun, worldless: false)
    {
    }

    /// <summary>
    /// ⭐⭐ <c>CE-1439</c> (AQ108 §2.12) — <b>the SAME session on a host with NO world of its own</b>: the Orchestrator, whose window operates the cluster (open a scenario, open a
    /// recording, checkpoint, save through the master) while the entities live on the nodes. ⭐ Not a second implementation: every cluster verb is the shared body; what a world-less host
    /// legitimately has nothing to act on is exactly the three LOCAL members — <see cref="ClearWorld"/> (resets the loaded name and the migration alert, wipes nothing),
    /// <see cref="SaveTo"/> (the raw-path writer; throws — it has no production caller) and <see cref="GetMigrationSidecars"/> (empty). 📐 Measured: those are the only
    /// <c>_world</c> / <c>_fileService</c> readers in this class.
    /// </summary>
    public EditorScenarioSession(
        FdpEventBus            orchestrationBus,
        Func<Fdp.Toolkit.Orchestration.ClusterView?> clusterView,
        Func<string>           scenariosRoot,
        MigrationAlertManager? alertManager = null,
        Action?                leaveRun     = null)
        : this(null, orchestrationBus, clusterView, null, scenariosRoot, alertManager, leaveRun, worldless: true)
    {
    }

    private EditorScenarioSession(
        ScenarioFileService?   fileService,
        FdpEventBus            orchestrationBus,
        Func<Fdp.Toolkit.Orchestration.ClusterView?> clusterView,
        EntityRepository?      world,
        Func<string>           scenariosRoot,
        MigrationAlertManager? alertManager,
        Action?                leaveRun,
        bool                   worldless)
    {
        if (worldless != (fileService is null) || worldless != (world is null))
            throw new ArgumentException("A session has its file service AND its world, or neither (CE-1439).");
        _leaveRun         = leaveRun;
        _clusterView      = clusterView      ?? throw new ArgumentNullException(nameof(clusterView));
        _fileService      = fileService;
        _orchestrationBus = orchestrationBus ?? throw new ArgumentNullException(nameof(orchestrationBus));
        _world            = world;
        _scenariosRoot    = scenariosRoot    ?? throw new ArgumentNullException(nameof(scenariosRoot));
        _alertManager     = alertManager     ?? new MigrationAlertManager();
        _loads = new ScenarioLoadSequence(
            send:         intent => _orchestrationBus.PublishManaged(intent),
            currentState: () => CurrentClusterState,
            beforeLoad:   load =>
            {
                // An authoring load starts the editor's world on a blank slate (WorldResetEvent + SoftClear); a live
                // load is cleared on every node by the world boundary (CE-2101), as before.
                // ⭐ CE-15022 — a save-as asked for while THIS load still waited for the unload stays asked for (ClearWorld and the resets below are about the world before it)
                string? saveAs = load.TargetState == ClusterState.OperatingEdit && _deferredSaveAs is not null
                                 && string.Equals(_editLoadPending, load.ScenarioId, StringComparison.Ordinal) ? _deferredSaveAs : null;
                if (load.TargetState == ClusterState.OperatingEdit) ClearWorld();
                _renamedFrom = null;   // ⭐ CE-6607 — a new load: an earlier save-as rename no longer waits for its load's broadcast
                _deferredSaveAs = null;
                _editLoadPending = load.TargetState == ClusterState.OperatingEdit ? load.ScenarioId : null;   // ⭐ CE-6607 — a save-as waits for THIS load
                _loadedScenarioName = load.ScenarioId;   // ⭐ CE-4857 — names the PENDING load at once (the menu, the title, Save read it before the master answers); the cluster's broadcast (Update) confirms it and covers every OTHER sender
                if (saveAs is not null) { _deferredSaveAs = _loadedScenarioName = saveAs; _renamedFrom = load.ScenarioId; }   // ⭐ CE-15022 — still the new name, never the template's
                Opened?.Invoke();   // ⭐ B-14 — a load (to edit, or Live) starts a new history
            });
        Door = new ScenarioDoor(this, () => ClusterReplayControls.ModeOf(CurrentClusterState), RawLeave)
        {
            AutosaveOf = AutosaveOfScenario,   // ⭐ CE-4099 A7 — the door's recovery offer
        };
    }

    /// <summary>
    /// ⭐ CE-4099 A7 — a scenario's autosave state, read by the door ONCE per open (a user action, never per frame): <c>AutosaveFiles.Read</c> — the ONE reader HTTP's <c>GET /scenario/autosave</c> and the master's prefetch use — under the NAS
    /// root of THIS session's scenarios root (<c>{nas}/scenarios</c>, so a host and its rails agree on one tree); a root of another shape falls back to the shared NAS root.
    /// </summary>
    private Fdp.Toolkit.Orchestration.AutosaveFiles.Status AutosaveOfScenario(string scenarioName)
    {
        string scenarios = _scenariosRoot().TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string nas = string.Equals(Path.GetFileName(scenarios), Fdp.Toolkit.Orchestration.ContentLayout.ScenariosDirectoryName, StringComparison.Ordinal) && Path.GetDirectoryName(scenarios) is { Length: > 0 } parent
            ? parent
            : Fdp.Toolkit.Orchestration.OrchestrationConstants.GetSharedRoot();
        return Fdp.Toolkit.Orchestration.AutosaveFiles.Read(nas, scenarioName, Fdp.Toolkit.Scenario.ScenarioDescription.HashOf);
    }

    // ⭐ CE-1025 (R-1031, load design §9.1) — leaves the host's own dry run WITHOUT a rewind, FIRST, at every load request (and New
    //   Exercise): the editor's dry run never moves the cluster, so the Idle the load asks for would not end it, and Stop rewound the new
    //   world to the old one. Null on a host with no dry run of its own (CGF).
    private readonly Action? _leaveRun;

    /// <summary>The alert manager this session reports migration state through.</summary>
    public MigrationAlertManager AlertManager => _alertManager;

    /// <inheritdoc/>
    public ClusterState CurrentClusterState => _clusterView()?.State ?? ClusterState.Idle;

    /// <inheritdoc/>
    public string? LoadedScenarioName => _loadedScenarioName;

    /// <inheritdoc/>
    public bool IsDegraded => _alertManager.IsDegradedMode;

    /// <inheritdoc/>
    public void Update()
    {
        // ⭐ CE-295 — a load waiting for the unload goes out once the cluster reports Idle.
        _loads.Pump();
        HearTheClustersLoad();
        SaveDeferredSaveAs();
    }

    /// <summary>
    /// ⭐ CE-6607 (ui; found walking tutorial T13) — a save-as made while this session's own EDIT load is still in flight (New from a recipe: the door's <c>then</c>
    /// runs as the seed's open goes out) is published once the cluster reports that load done (<c>OperatingEdit</c> with it as the last load). 📐 live: published
    /// at once, it ran before the load and wrote <c>tutorials/tut-13-build</c> with NO header and no terrain — the seed's content was never in it.
    /// </summary>
    private void SaveDeferredSaveAs()
    {
        if (_deferredSaveAs is not { } name || _loads.IsWaitingForIdle) return;   // ⭐ CE-15022 — the load has not gone out yet: the edit state seen is still the old scenario's
        var view = _clusterView();
        if (view is null || view.State != ClusterState.OperatingEdit || !string.Equals(view.LastLoadScenario, _editLoadPending, StringComparison.Ordinal)) return;
        _deferredSaveAs = null;
        _editLoadPending = null;
        PublishScenarioSave(name);
    }

    /// <summary>⭐ CE-6607 — the save-as waiting for the edit load <see cref="_editLoadPending"/> to be done (null = none).</summary>
    private string? _deferredSaveAs;
    /// <summary>⭐ CE-6607 — the scenario of this session's edit load still in flight (set when it goes out; cleared once a waiting save-as went).</summary>
    private string? _editLoadPending;

    /// <summary>
    /// ⭐⭐ CE-4857 — this session's scenario NAME follows the cluster's load, whoever sent it: the master's broadcast of EVERY load (<c>ClusterView.LastLoadRequestId</c> / <c>LastLoadScenario</c>: HTTP, the command line's startup load,
    /// the training flow, another node's panel) — not only this session's own sequence (<c>beforeLoad</c>). A NEW request id sets the name; the same id again changes nothing (a Save-As rename or a clear stands).
    /// A different name than the session held is a new scenario opened: <see cref="Opened"/> restarts the history.
    /// </summary>
    private void HearTheClustersLoad()
    {
        var view = _clusterView();
        HearTheClustersReplay(view);
        if (view is null || view.LastLoadRequestId == _heardLoadRequest) return;
        _heardLoadRequest = view.LastLoadRequestId;
        if (view.LastLoadScenario is not { Length: > 0 } name) return;
        // ⭐ CE-6607 (ui; found walking tutorial T13) — New from a recipe saves AS the new name as soon as the seed's open WENT OUT, before the master broadcasts that
        //   load: the broadcast, heard after, named the session back to the RECIPE (📐 live: the File menu read "Save Scenario 'recipes/scenarios/basic-desert'" — a
        //   plain Save would have overwritten the recipe). The broadcast of the load the rename followed leaves the rename standing.
        if (_renamedFrom is not null && string.Equals(name, _renamedFrom, StringComparison.Ordinal)) { _renamedFrom = null; return; }
        _renamedFrom = null;
        bool changed = !string.Equals(_loadedScenarioName, name, StringComparison.Ordinal);
        _loadedScenarioName = name;
        if (changed) Opened?.Invoke();
    }

    /// <summary>⭐ CE-6607 — the name a save-as renamed AWAY from while its load's broadcast was still to come (null = none waiting).</summary>
    private string? _renamedFrom;

    private Guid _heardReplayExercise;   // ⭐ CE-4875 — the last replayed exercise this session took its name from

    /// <summary>
    /// ⭐ <c>CE-4875</c> — a REPLAY is no scenario load (the master's load broadcast keeps the previous one), so the shown name followed nothing and
    /// <c>/status</c> kept naming the PREVIOUS scenario after <c>POST /replay</c> to another recording (unreal-ig). ⇒ in a replay the name is the replayed
    /// exercise's scenario, from the cluster's own inventory (the master's broadcast of the exercise + the inventory item's <c>ScenarioId</c>) — the same
    /// one place (CE-4857). Not found yet (the inventory still on its way) ⇒ asked again next frame.
    /// </summary>
    private void HearTheClustersReplay(ClusterView? view)
    {
        if (view is null || view.State != ClusterState.OperatingReplay) return;
        var exercise = (Guid)view.ExerciseId;
        if (exercise == Guid.Empty || exercise == _heardReplayExercise) return;
        if (ScenarioOfExercise(view, exercise) is not { Length: > 0 } name) return;
        _heardReplayExercise = exercise;
        bool changed = !string.Equals(_loadedScenarioName, name, StringComparison.Ordinal);
        _loadedScenarioName = name;
        if (changed) Opened?.Invoke();
    }

    private static string? ScenarioOfExercise(ClusterView view, Guid exercise)
    {
        foreach (var list in new[] { view.AvailableExercises, view.UnarchivedLocalExercises, view.ArchivedExercises })
            for (int i = 0; i < list.Length; i++)
                if ((Guid)list[i].ExerciseId == exercise && list[i].ScenarioId is { Length: > 0 } s) return s;
        return null;
    }

    /// <inheritdoc/>
    public void ClearWorld()
    {
        _fileService?.NewScenario(_world!);   // a world-less host (CE-1439) has no local world to wipe
        _loadedScenarioName = null;
        _renamedFrom = null;   // ⭐ CE-6607
        _deferredSaveAs = null; _editLoadPending = null;
        _alertManager.OnScenarioCleared();
        Opened?.Invoke();
    }

    /// <summary>⭐ B-14 / Edit-mode undo U5 (📄 docs/UX/DESIGN_Edit_Mode_Undo.md §2.2 lifetime) — a scenario was opened, created or cleared: the undo history
    /// starts over (an undo across it would hit the wrong entities).</summary>
    public event Action? Opened;

    /// <summary>⭐ B-14 / U5 — the scenario was written (Save, Save As; ⛔ not a checkpoint, not a selection saved as a macro): the clean point.</summary>
    public event Action? Saved;

    /// <inheritdoc/>
    /// <remarks>⭐ <c>CE-4101</c> / <c>CE-1443</c> — the OUT door: editing with unsaved edits asks <i>Save / Discard / Cancel</i> first; a run is simply stopped. Replaced <i>New Exercise</i>.</remarks>
    public void Close() => Door.Leave(LeaveReason.Close);

    /// <inheritdoc/>
    /// <remarks>⭐ <c>CE-1443</c> (R-1043) — the operator's load: the door resolves the cluster's armed mode (<see cref="RunModeChoice.LoadTarget"/>) and opens / loads live.</remarks>
    public void LoadScenario(string scenarioName) => Door.Load(scenarioName);

    /// <summary>
    /// ⭐ The raw leave to Idle the door calls once it has decided: leaves the host's dry run, sends the ONE Idle intent (<see cref="ScenarioLoadSequence.Unload"/>), abandons a queued load (the operator just asked
    /// for a fresh exercise — honouring it afterwards would undo the request) and, reaches the other nodes (⛔ not <see cref="ClearWorld"/>, which is local; the unload to Idle clears the world on every node, CE-2101).
    /// </summary>
    /// <summary>⭐ N-6 — the raw leave, for a threaded node's UI door (its decision made on the UI thread; this runs on the sim thread).</summary>
    public void LeaveRaw(LeaveReason reason) => RawLeave(reason);

    /// <summary>⭐ N-6 — the autosave reader (a file read), for a threaded node's UI door.</summary>
    public Fdp.Toolkit.Orchestration.AutosaveFiles.Status AutosaveOf(string scenarioName) => AutosaveOfScenario(scenarioName);

    private void RawLeave(LeaveReason reason)
    {
        if (reason is LeaveReason.Exit or LeaveReason.Close && CurrentClusterState == ClusterState.Idle) return;   // ⭐ CE-4101 follow-up / CE-1443 — exiting or closing a cluster at rest: nothing to stop, no Idle intent to send
        _leaveRun?.Invoke();
        _loads.Unload();
        _loads.Cancel();   // the operator just asked to leave — honouring a queued load afterwards would undo the request
    }

    /// <inheritdoc/>
    public void OpenForEdit(string scenarioName) => Door.Open(scenarioName);

    /// <inheritdoc/>
    public void LoadForLive(string scenarioName) => Door.LoadLive(scenarioName);

    /// <inheritdoc/>
    public void OpenRecording(Guid exerciseId) => Door.OpenRecording(exerciseId);

    /// <inheritdoc/>
    public void OpenRecording(Guid exerciseId, double? atSimSeconds) => Door.OpenRecording(exerciseId, atSimSeconds);

    // ── ⭐ CE-4101 — the RAW verbs: explicit IRunScenarioControl members, reached only through the door (after it decided) or the run choice (after its own confirmation) ──────────

    void IRunScenarioControl.OpenForEdit(string scenarioName) => ((IRunScenarioControl)this).OpenForEdit(scenarioName, null);

    /// <summary>⭐ CE-3393 — the args the resident load applied (which preset the world holds).</summary>
    string? IRunScenarioControl.LoadedArgsJson => _world is null ? null : ReadsOnSimThread ? Volatile.Read(ref _loadedArgsJson) : Fdp.Toolkit.Scenario.ScenarioDescription.ArgsOf(_world);

    /// <summary>⭐ CE-3375 — the edit open with a preset's args (null ⇒ the plain open, exactly as before).</summary>
    void IRunScenarioControl.OpenForEdit(string scenarioName, string? argsJson) => ((IRunScenarioControl)this).OpenForEdit(scenarioName, argsJson, recoverAutosave: false);

    /// <summary>⭐ CE-4099 A7 (backend's session half, one pass-through) — the edit open; <paramref name="recoverAutosave"/> rides the load's <c>TransitionStateIntent.RecoverAutosave</c> (the wire carries it, the nodes stage the autosave).</summary>
    void IRunScenarioControl.OpenForEdit(string scenarioName, string? argsJson, bool recoverAutosave)
    {
        if (string.IsNullOrWhiteSpace(scenarioName)) return;
        _leaveRun?.Invoke();
        _loads.Request(new TransitionStateIntent
        {
            TransactionId    = Guid.NewGuid(),
            TargetState      = ClusterState.OperatingEdit,
            ScenarioId       = scenarioName,
            ExerciseId       = Fdp.Core.ExerciseId.NewId(),
            ScenarioArgsJson = string.IsNullOrWhiteSpace(argsJson) ? null : argsJson,
            RecoverAutosave  = recoverAutosave,
        });
    }

    void IRunScenarioControl.LoadForLive(string scenarioName) => ((IRunScenarioControl)this).LoadForLive(scenarioName, null);

    /// <summary>
    /// ⭐ A fresh ExerciseId per load, mirroring the orchestrator panel's "Load into Live" button and DebugApiService.LoadScenarioLive: a live load IS a new exercise run, and the id is what recording/replay keys off.
    /// ⭐ CE-295 — through the shared sequence: from Live or Edit it unloads first (a single request planned an empty path and only copied the files).
    /// ⭐ CE-4141 / AQ108 D24 — the intent is the ONE <see cref="ScenarioLoadSequence.LiveLoadIntent"/> (this used to be a hand-written copy of it): paused at 0 (Q86 §4-G, 🔒 "Scenario load should reset the clock to zero and paused";
    /// running after a load is a property of the load, and the editor's load does not ask for it) and, when the picker's run setup asked for any, the args every node's load reads.
    /// </summary>
    void IRunScenarioControl.LoadForLive(string scenarioName, string? argsJson)
    {
        if (string.IsNullOrWhiteSpace(scenarioName)) return;
        _leaveRun?.Invoke();
        _loads.Request(ScenarioLoadSequence.LiveLoadIntent(scenarioName, startPaused: true, scenarioArgsJson: argsJson));
    }

    void IRunScenarioControl.OpenRecording(Guid exerciseId) => ((IRunScenarioControl)this).OpenRecording(exerciseId, null);

    void IRunScenarioControl.OpenRecording(Guid exerciseId, double? atSimSeconds)
    {
        if (exerciseId == Guid.Empty) return;   // ⭐ Empty means "the master picks" on the wire; an Open-Recording pick always names one
        _leaveRun?.Invoke();
        // A queued scenario load would otherwise fire after the replay request and undo it.
        _loads.Cancel();
        // ⭐ CE-4098 — the ONE construction of the replay intent (POST /replay {exerciseId} and the orchestrator's Load Replay end in it);
        //   the master plans the unload + the replay from ANY state in one request, so there is no Idle hop here. ⭐ CE-4097 part two (D21): at a moment
        //   of the recording's own sim clock when the timeline's "AAR from here" names one (the sim target wins on either axis); null = its start.
        var enter = Hrot.UI.Common.Facades.ReplaySessionIntents.EnterReplay(exerciseId, simSeconds: atSimSeconds);
        _clusterView()?.NoteReplayAsk(enter.TransactionId, exerciseId);   // ⭐ CE-3561 — the master's answer (a refusal) is read as THIS exercise's: the toast where the user clicked, the row unplayable
        _orchestrationBus.PublishManaged(enter);
        RecordingOpened?.Invoke(exerciseId);   // ⭐ R-5 / V6 — the ONE branch where a recording opens: the host decides what fills its world (this node's part ⇒ today's AAR; a group with no part here ⇒ its ReviewSource)
    }

    /// <summary>
    /// ⭐ R-5 / V6 (docs/UX/DESIGN_Review_Perspective.md §3 D6) — raised AFTER the replay intent went out, for EVERY path that opens a recording (the door's, the run choice's raw verbs, HTTP's):
    /// they all end in <see cref="IRunScenarioControl.OpenRecording(Guid, double?)"/>. A host with a review source classifies the exercise here. ⛔ Not the door and not the run choice
    /// (<c>ScenarioDoor</c> / <c>RunModeChoice</c> are untouched): the raw verb is where every route has already converged.
    /// </summary>
    public event Action<Guid>? RecordingOpened;

    /// <inheritdoc/>
    /// <remarks>⭐ <c>CE-4097</c> part two (AQ108 D8, D22) — in a Live / DAR / AAR run a run choice (<see cref="SaveIntercept"/>) turns a Save into a checkpoint and the
    /// scenario is NEVER written. Every user save path ends here (File › Save, Ctrl+S, the toolbar); HTTP <c>POST /scenario/save</c> is explicit and 409s in those states.</remarks>
    public void SaveCurrent()
    {
        if (SaveIntercept?.Invoke() == true) return;
        if (string.IsNullOrEmpty(_loadedScenarioName)) return;
        if (VariantSaveRefusal is not null) return;   // ⭐ CE-3394 — a variant world is never written (the menu says why); the cluster half gates the SURFACES (CE-3407)
        PublishScenarioSave(_loadedScenarioName!);
        Saved?.Invoke();
    }

    /// <inheritdoc/>
    /// <remarks>⭐ CE-3407 (AQ108 §0 D27, R-3083) — ONE answer: the cluster first (<see cref="SaveRefusal.Of"/> — an error, or any state but Edit), then the variant gate.
    /// The variant gate is cached per world version (it walks the entities): a menu reads it every frame it is open, the world changes only on a load.</remarks>
    public string? SaveDisabledReason
    {
        get
        {
            if (SaveRefusal.Of(_clusterView()) is { } cluster) return cluster;
            return VariantSaveRefusal;
        }
    }

    /// <summary>⭐ CE-3394 — the variant half alone: the backstop <see cref="SaveCurrent"/> / <see cref="SaveAs"/> keep.</summary>
    /// <remarks>⛔ Not the cluster half: <c>New from a recipe</c> calls <see cref="SaveAs"/> as soon as its open WENT OUT (<c>ScenarioDoor.Open</c>'s <c>then</c>), while the
    /// cluster may still be Idle — the master orders the save after the load. The cluster half gates the user's surfaces, which all read <see cref="SaveDisabledReason"/>.</remarks>
    private string? VariantSaveRefusal
    {
        get
        {
            if (_world is null) return null;
            if (ReadsOnSimThread) return Volatile.Read(ref _gateReason);   // ⭐ N-6 — the threaded node: computed on the sim thread (RefreshOnSim)
            RefreshGate();
            return _gateReason;
        }
    }
    private void RefreshGate()
    {
        uint v = _world!.GlobalVersion;
        if (v != _gateVersion || !_gateRead) { _gateVersion = v; _gateRead = true; Volatile.Write(ref _gateReason, Fdp.Toolkit.Scenario.ScenarioSaveGate.CanSave(_world)); }
    }
    private uint _gateVersion;
    private bool _gateRead;
    private string? _gateReason;

    /// <summary>⭐ N-6 (CE-4468) — set by a THREADED node, whose world is the simulation's: every read of the world the UI's surfaces make (the save
    /// gate, the loaded args) is answered from values the SIM thread computes after each tick (<see cref="RefreshOnSim"/>) — ⛔ never a walk of
    /// the world from the UI thread while the sim writes it (measured: a query's candidate index rebuilt under it — IndexOutOfRange).</summary>
    public bool ReadsOnSimThread { get; set; }

    /// <summary>⭐ N-6 — the sim thread, after each tick: refreshes the values <see cref="ReadsOnSimThread"/> serves.</summary>
    public void RefreshOnSim()
    {
        if (_world is null) return;
        RefreshGate();
        Volatile.Write(ref _loadedArgsJson, Fdp.Toolkit.Scenario.ScenarioDescription.ArgsOf(_world));
    }
    private string? _loadedArgsJson;

    /// <inheritdoc/>
    public void SaveAs(string scenarioName)
    {
        if (string.IsNullOrWhiteSpace(scenarioName)) return;
        if (VariantSaveRefusal is not null) return;   // ⭐ CE-3394 — under a new name it would lose the absent entities just the same
        // ⭐⭐ CE-15022 (found walking tutorial T69) — over an edit load that has not even gone OUT yet (a scenario was open ⇒ the unload goes first): the save is about THAT scenario. 📌 It was published at once — the world
        //   still open went into the new name's file — and the load, going out after, named the session back to the template: the next plain Save overwrote recipes/scenarios/<terrain>.
        if (_loads.PendingEditScenario is { } waiting)
        {
            _editLoadPending = waiting;
            _deferredSaveAs = scenarioName;
            CopyTakes(waiting, scenarioName);
            _loadedScenarioName = scenarioName;
            Saved?.Invoke();
            return;
        }
        // ⭐ CE-6607 — over this session's own edit load still in flight: wait for it (the seed's header and entities must be IN the world being saved)
        var loadView = _clusterView();
        bool loadDone = _editLoadPending is null || (loadView is not null && loadView.State == ClusterState.OperatingEdit
                                                     && string.Equals(loadView.LastLoadScenario, _editLoadPending, StringComparison.Ordinal));
        if (loadDone) { _editLoadPending = null; PublishScenarioSave(scenarioName); }
        else _deferredSaveAs = scenarioName;
        CopyTakes(_loadedScenarioName, scenarioName);
        if (!string.Equals(_loadedScenarioName, scenarioName, StringComparison.Ordinal)) _renamedFrom = _loadedScenarioName;   // ⭐ CE-6607
        _loadedScenarioName = scenarioName;
        Saved?.Invoke();
    }

    /// <summary>
    /// ⭐ CE-4038 B1 (docs/DESIGN_Film_Director.md §4a, D-2) — a scenario's film takes live BESIDE it (<c>takes/*.take.json</c>), so "Save As"
    /// and "new from" (which loads the seed, then saves it as) carry them to the copy. ⛔ Never over a scenario that has takes of its own.
    /// (The same rule as <c>TakeStore.CopyTakes</c>, which this assembly cannot reach.)
    /// </summary>
    private void CopyTakes(string? from, string to)
    {
        if (string.IsNullOrWhiteSpace(from) || string.Equals(from, to, StringComparison.Ordinal)) return;
        try
        {
            var src = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.ResolveUnderScenariosRoot(_scenariosRoot(), from), "takes");   // ⭐ L6 — "new from a recipe": `from` is the recipe's own name
            var dst = Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.ResolveUnderScenariosRoot(_scenariosRoot(), to), "takes");   // ⭐ CE-4360 — an existing scenario in a sub-folder keeps its takes where it lives
            if (!Directory.Exists(src) || (Directory.Exists(dst) && Directory.EnumerateFiles(dst).Any())) return;
            Directory.CreateDirectory(dst);
            foreach (var file in Directory.EnumerateFiles(src, "*.take.json"))
                File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), overwrite: false);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>
    /// ⭐⭐⭐ CE-275 — routes the scenario save through the cluster orchestrator, IDENTICALLY on every host
    /// (this one class is instantiated by the editor AND CGF). ⛔ There is no local/direct file write and no
    /// editor-only save path: the master fans <c>SerializeLocal</c> out to every node, and each node's
    /// <c>HrotScenarioSaveHandler</c> writes the slice it owns through the shared <c>ScenarioSaveCore</c>. The
    /// operator picks a NAME / subfolder under the NAS scenarios root, never a filesystem path.
    /// 📄 docs/DESIGN_Distributed_Scenario_Persistence.md §4.
    /// </summary>
    private void PublishScenarioSave(string scenarioName, Guid[]? onlyGuids = null, string? headerJson = null)
    {
        _orchestrationBus.PublishManaged(new ExecuteStorageOpIntent
        {
            RequestId    = Guid.NewGuid(),
            Operation    = StorageOpType.SaveScenario,
            ScenarioName = scenarioName,
            OnlyGuids    = onlyGuids,    // ⭐ CE-4210 MA-9 — null for every ordinary save
            HeaderJson   = headerJson,
        });
    }

    /// <inheritdoc/>
    /// <remarks>⭐ New scenario N2 — the same storage-op door as a save (<see cref="ExecuteStorageOpIntent"/>), so it is identical on every host.</remarks>
    public void CreateBlank(string scenarioName, string terrainName)
    {
        if (string.IsNullOrWhiteSpace(scenarioName) || string.IsNullOrWhiteSpace(terrainName)) return;
        _orchestrationBus.PublishManaged(BlankScenarioIntent(scenarioName, terrainName));
    }

    /// <summary>⭐ N2 — the ONE construction of the blank-create intent (the session and <c>POST /scenario/new</c>).</summary>
    public static ExecuteStorageOpIntent BlankScenarioIntent(string scenarioName, string terrainName) => new()
    {
        RequestId    = Guid.NewGuid(),
        Operation    = StorageOpType.CreateBlankScenario,
        ScenarioName = scenarioName,
        HeaderJson   = new System.Text.Json.Nodes.JsonObject { ["terrainName"] = terrainName }.ToJsonString(),
    };

    /// <inheritdoc/>
    /// <remarks>⭐ CE-4210 MA-9 — the ONE save path with a filter and a header. ⛔ Unlike <see cref="SaveAs"/> it changes NOTHING of the open scenario: not its loaded name, not its takes.</remarks>
    public void SaveSelectionAs(string scenarioName, Guid[] onlyGuids, string? headerJson)
    {
        if (string.IsNullOrWhiteSpace(scenarioName) || onlyGuids is not { Length: > 0 }) return;
        if (SaveIntercept?.Invoke() == true) return;
        PublishScenarioSave(scenarioName, onlyGuids, headerJson);
    }

    /// <inheritdoc/>
    /// <remarks>⚠ CE-275 — the ONLY remaining raw-path writer, and it has no production caller (the facade
    /// method that reaches it is unreferenced). Scheduled for removal; all real saves go through
    /// <see cref="SaveAs"/>/<see cref="SaveCurrent"/> and the cluster handler.</remarks>
    public void SaveTo(string filePath)
    {
        if (_fileService is null || _world is null) throw new NotSupportedException("This host has no world of its own to write (the cluster saves through the master — SaveAs / SaveCurrent).");
        _fileService.SaveScenario(_world, filePath);
    }

    /// <inheritdoc/>
    public void TakeCheckpoint()
        => _orchestrationBus.PublishManaged(new TakeCheckpointIntent { RequestId = Guid.NewGuid() });

    /// <inheritdoc/>
    public void RestoreCheckpoint(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) return;
        _orchestrationBus.PublishManaged(new RestoreCheckpointIntent { RequestId = Guid.NewGuid(), Label = label });   // ⭐ CE-1443 — the existing restore path (the master refuses outside a recorded live run)
    }

    /// <inheritdoc/>
    public IReadOnlyList<SidecarFileInfo> GetMigrationSidecars()
        => _fileService is null ? Array.Empty<SidecarFileInfo>() : _fileService.GetSidecarsForLastLoadAsync().GetAwaiter().GetResult();

    private void WriteScenarioDirectory(string scenarioName)
    {
        var dir = Fdp.Toolkit.Orchestration.ContentLayout.ResolveUnderScenariosRoot(_scenariosRoot(), scenarioName);   // ⭐ CE-4360 — an EXISTING scenario saves where it lives (any sub-folder); a new one at the top level (Q-S3)
        Directory.CreateDirectory(dir);
        SaveTo(Path.Combine(dir, ScenarioFileName));
    }
}
