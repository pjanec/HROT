using System;
using System.Collections.Generic;
using System.Linq;
using Hrot.UI.Common.Facades;

namespace Hrot.UI.Common.RunMode;

/// <summary>
/// ⭐⭐⭐ <c>CE-4101</c> (AQ108 §2.11a) — <b>why the user is LEAVING the open scenario for Idle</b> (the OUT door). The reason words the question ("<i>Starting a new exercise</i> leaves editing")
/// and tells a rail which entry point it drove. ⚠ <see cref="Exit"/> is called by the composition's exit guard (CE-4101 follow-up).
/// </summary>
public enum LeaveReason
{
    /// <summary>HTTP <c>POST /replay/stop</c> — explicit, answers 409 instead of asking.</summary>
    HttpStop,
    /// <summary>The film director's stop of its live run (no unsaved scenario can be in play there — it ends a run).</summary>
    DirectorStop,
    /// <summary>⭐ <c>CE-3345</c> (AQ108 §2.15, R-3073) — <i>File › Close</i>: back to Idle (the Start perspective), through the ONE door like every leave (unsaved edits ask first). The way out of a cluster in its ERROR state:
    /// exempt from the readiness gate. ⭐ <c>CE-1443</c> (U2a): it REPLACES <i>New Exercise</i> (the member is gone) — no local world wipe, the unload to Idle is what clears the world. It also IS the old "back to Start" action: the unused <c>BackToStart</c> member was folded into it (CE-3345 part B).</summary>
    Close,
    /// <summary>Exit the application — the <c>ScenarioExitGuard</c> the window composition builds over the picked owner's door (File › Exit, the window's [X]).</summary>
    Exit,
}

/// <summary>
/// ⭐ <c>CE-1443</c> (U2a, R-1043) — what a scenario LOAD goes into: the one resolution of <see cref="ScenarioDoor.Load"/> (the cluster's armed mode, answered by <see cref="RunModeChoice.LoadTarget"/>).
/// ⛔ SUPERSEDED: CE-3341's use of this enum to say which open the operator made, so the choice could SEND the host default — no open sends an armed mode any more.
/// </summary>
public enum DoorOpen
{
    /// <summary>Into EDITING (<see cref="ScenarioDoor.Open"/>) — Preview armed.</summary>
    Scenario,
    /// <summary>Into a LIVE run, paused at the start (<see cref="ScenarioDoor.LoadLive"/>) — Live armed.</summary>
    Live,
}

/// <summary>What a <see cref="DoorQuestion"/> asks (a host may answer the kinds differently: HTTP stops a run and refuses a loss).</summary>
public enum DoorQuestionKind
{
    /// <summary>A run is running and the move stops it (<i>Stop &amp; Load</i>).</summary>
    StopAndLoad,
    /// <summary>The scenario being edited has unsaved changes (<i>Save / Discard</i>).</summary>
    Unsaved,
    /// <summary>The scenario being edited was never saved (<i>Discard</i>).</summary>
    NeverSaved,
    /// <summary>⭐ <c>CE-1442</c> (U1) — the run gate is closed (the cluster is not ready / loading / in error): the move is REFUSED; <see cref="DoorQuestion.Text"/> is the reason. Not a question: it has no buttons.</summary>
    Refused,
    /// <summary>⭐ <c>CE-4099</c> (AQ108 §4c A7) — the scenario being opened for editing has a recoverable autosave: <i>Recover unsaved changes from HH:mm?</i> — <i>Recover</i> / <i>Open the saved one</i> (the asker adds Cancel).
    /// Asked ONLY of an asker that <see cref="IDoorAsker.CanPrompt"/>s: HTTP never gets it (it keeps its explicit <c>recoverAutosave</c> flag).</summary>
    RecoverAutosave,
}

/// <summary>
/// ⭐ One question the door puts to its asker: its words and its buttons (each carries the move that continues — the asker adds Cancel, which does nothing). <see cref="Run"/> names
/// the run a <see cref="DoorQuestionKind.StopAndLoad"/> would stop ("a live run" / "a dry run").
/// </summary>
public sealed record DoorQuestion(DoorQuestionKind Kind, string Title, string Text, IReadOnlyList<RunModeConfirmation.Button> Buttons, string? Run = null);

/// <summary>
/// ⭐⭐ <c>CE-4101</c> — <b>who answers the door's questions</b>, injected per host role: a UI host asks the user (<see cref="ConfirmingAsker"/>), HTTP never prompts
/// (<see cref="RefusingAsker"/>: it stops a run and refuses a loss). The DECISION is the door's; only the answer is the host's.
/// </summary>
public interface IDoorAsker
{
    /// <summary>The caller has already said it does not care about unsaved edits (a harness's <c>discardUnsaved</c>): the door then asks no check round at all.</summary>
    bool DiscardsUnsaved { get; }

    /// <summary>⭐ CE-4099 A7 — this asker has someone to ask. <see langword="false"/> (HTTP, the film director): an optional question — the autosave offer — is never put to it; the move goes ahead as the caller asked.</summary>
    bool CanPrompt => true;

    /// <summary>Puts <paramref name="question"/> to whoever answers; the button pressed runs its action (that is how the move continues).</summary>
    void Ask(DoorQuestion question);
}

/// <summary>
/// ⭐⭐ <c>CE-4101</c> — the UI's asker: a question becomes the ONE <see cref="RunModeConfirmation"/> in a single pending slot, which the toolbar already draws through
/// <see cref="ConfirmationModal"/>. ⭐ The run choice's own mode confirmations (R3) go through the SAME slot (<see cref="Show"/>), so the toolbar draws one thing.
/// </summary>
public sealed class ConfirmingAsker : IDoorAsker
{
    /// <summary>The confirmation waiting for a button; <see langword="null"/> when none.</summary>
    public RunModeConfirmation? Pending { get; private set; }

    /// <inheritdoc/>
    public bool DiscardsUnsaved => false;

    /// <inheritdoc/>
    public void Ask(DoorQuestion question)
    {
        if (question.Kind == DoorQuestionKind.Refused)
        {
            // ⭐ CE-1442 — an information confirmation: the reason and one OK (the last button closes it, like every confirmation's Cancel)
            Pending = new RunModeConfirmation(question.Text, new[] { new RunModeConfirmation.Button("OK", null) },
                done => { if (ReferenceEquals(Pending, done)) Pending = null; }, question.Title, "mt_run_confirm");
            return;
        }
        Show(question.Title, question.Text, question.Buttons.ToArray());
    }

    /// <summary>Sets <see cref="Pending"/> to <paramref name="actions"/> followed by Cancel.</summary>
    public void Show(string title, string text, params RunModeConfirmation.Button[] actions)
        => Show(title, text, RunModeConfirmation.CancelLabel, actions);

    /// <summary>⭐ R-8 — the same with the closing button worded <paramref name="cancelLabel"/> (<i>Keep running</i>).</summary>
    public void Show(string title, string text, string cancelLabel, params RunModeConfirmation.Button[] actions)
        => Pending = RunModeConfirmation.WithCancel(text, done => { if (ReferenceEquals(Pending, done)) Pending = null; }, title, "mt_run_confirm", cancelLabel, actions);

    /// <summary>⭐ CE-4330 ③ — the same with radios (<see cref="RunModeConfirmation.Choices"/>); returns the confirmation so an action can read its <see cref="RunModeConfirmation.Selected"/>.</summary>
    public RunModeConfirmation ShowChoices(string title, string text, IReadOnlyList<RunModeConfirmation.Choice> choices, int selected, params RunModeConfirmation.Button[] actions)
        => Pending = RunModeConfirmation.WithChoices(text, done => { if (ReferenceEquals(Pending, done)) Pending = null; }, title, "mt_run_confirm", RunModeConfirmation.CancelLabel, choices, selected, actions);
}

/// <summary>
/// ⭐⭐ <c>CE-4101</c> (AQ108 D22) — HTTP's asker (and any non-interactive caller's): <b>nothing is prompted</b>. A run is stopped (CE-1025, ruling 53: the load's own unload ends it — <see cref="StoppedRun"/>
/// says which); a LOSS of unsaved edits is refused — <see cref="Refusal"/> is the text the route answers 409 with. <paramref name="refusalText"/> words it (HTTP's own text, e.g. with the changed nodes);
/// <paramref name="discardUnsaved"/> is the caller saying it will lose them (the door then does not even ask the cluster).
/// </summary>
public sealed class RefusingAsker : IDoorAsker
{
    private readonly Func<DoorQuestion, string?>? _refusalText;
    private readonly bool _discard;

    /// <param name="refusalText">The refusal's words for a question; <see langword="null"/> (or a null return) ⇒ the question's own text.</param>
    /// <param name="discardUnsaved">The caller accepts losing unsaved edits (HTTP <c>discardUnsaved: true</c>, the director's own world).</param>
    public RefusingAsker(Func<DoorQuestion, string?>? refusalText = null, bool discardUnsaved = false)
    {
        _refusalText = refusalText;
        _discard = discardUnsaved;
    }

    /// <inheritdoc/>
    public bool DiscardsUnsaved => _discard;

    /// <inheritdoc/>
    public bool CanPrompt => false;   // ⭐ CE-4099 A7 — nobody to ask: HTTP recovers only with its explicit flag

    /// <summary>The text of the refusal, or <see langword="null"/> when nothing was refused (the move went, or is still deciding).</summary>
    public string? Refusal { get; private set; }

    /// <summary>The run the move stopped ("a live run" / "a dry run"), or <see langword="null"/>.</summary>
    public string? StoppedRun { get; private set; }

    /// <inheritdoc/>
    public void Ask(DoorQuestion question)
    {
        if (question.Kind == DoorQuestionKind.StopAndLoad)
        {
            StoppedRun = question.Run;
            question.Buttons[0].Action?.Invoke();   // non-interactive: the run is stopped, as HTTP always did
            return;
        }
        Refusal = _refusalText?.Invoke(question) ?? question.Text;
    }
}

/// <summary>⭐ What a move through the door is called in its questions, and how a run it would stop is worded (<see langword="null"/> = the move stops a run without asking: the OUT door, ■ never asks).</summary>
public readonly record struct DoorMove(string What, Func<string, string>? RunText, bool IsLeave = false)
{
    /// <summary>Opening <paramref name="scenario"/> for editing.</summary>
    public static DoorMove OpeningScenario(string scenario) => new("Opening another scenario", run => RunModeRunGuard.LoadPrompt(run, scenario));
    /// <summary>Loading <paramref name="scenario"/> live.</summary>
    public static DoorMove LoadingLive(string scenario) => new("Loading a scenario live", run => RunModeRunGuard.LoadPrompt(run, scenario));
    /// <summary>Opening a recording into AAR.</summary>
    public static DoorMove OpeningRecording => new("Opening a recording", RunModeRunGuard.RecordingPrompt);
    /// <summary>Leaving the open scenario for Idle.</summary>
    public static DoorMove Leaving(LeaveReason reason) => new(reason switch
    {
        LeaveReason.Exit        => "Exiting",
        LeaveReason.Close       => "Closing",
        _                       => "Stopping",
    }, null, IsLeave: true);
}

/// <summary>A scenario session that owns its <see cref="ScenarioDoor"/>; the run choice binds to it (<see cref="ScenarioDoor.Bind"/>), HTTP asks through it.</summary>
public interface IHasScenarioDoor
{
    /// <summary>The ONE door in and out of the open scenario on this host.</summary>
    ScenarioDoor Door { get; }
}

/// <summary>
/// ⭐⭐⭐ <b><c>CE-4101</c> (AQ108 §2.11a) — THE guarded door: the ONE decision for every way of opening a scenario or a recording (IN) and of leaving the open scenario for Idle (OUT).</b>
/// 📄 <c>docs/blueprints/Architect_Question_108_Run_Mode_Picker.md</c> §2.11a (the classes and sequences), §2.11 (CE-1438, the decision this moves), §2.13 (CE-1440, the one unsaved asker it reuses).
/// <list type="bullet">
/// <item>a run is running (<see cref="RunModeRunGuard"/>) ⇒ <i>Stop &amp; Load</i> (the OUT door stops it without asking — ■ never asks, R3);</item>
/// <item>editing (<see cref="TransportMode.Edit"/>) ⇒ the cluster's check round (<see cref="IUnsavedChangesQuery"/>, no deadline, <see cref="CancelCheck"/> while it runs): unsaved ⇒ <i>Save / Discard / Cancel</i>, never saved ⇒ <i>Discard / Cancel</i>;</item>
/// <item>otherwise the move goes out at once.</item>
/// </list>
/// ⭐ The session COMPOSES it: its public <c>OpenForEdit</c> / <c>LoadForLive</c> / <c>OpenRecording</c> / <c>Close</c> are these calls, and its RAW verbs are explicit
/// <see cref="IRunScenarioControl"/> members handed only to the <see cref="RunModeChoice"/> (the same shape as <c>WindowManager.SwitchPerspective</c> over <c>TrySwitchPerspective</c>).
/// ⛔ No unguarded public open remains: a caller can only reach this.
/// </summary>
public sealed class ScenarioDoor
{
    private readonly IRunScenarioControl? _raw;
    private readonly Action<LeaveReason>? _leave;
    private Func<TransportMode> _mode;
    private IUnsavedChangesQuery _unsaved;
    private IDoorAsker _asker = new RefusingAsker();   // until a run choice binds a UI asker: nothing can prompt, so a loss is refused
    private bool _asking;

    /// <param name="raw">The raw verbs (the session's explicit <see cref="IRunScenarioControl"/> members); <see langword="null"/> for a door that only DECIDES (<see cref="Admit"/> — HTTP's own, on a host with no scenario session).</param>
    /// <param name="mode">The facade's mode for the cluster state (<see cref="ClusterReplayControls.ModeOf"/> of the session's state until a choice binds its transport).</param>
    /// <param name="leave">The raw leave to Idle (the session's); <see langword="null"/> on a host whose door has no OUT.</param>
    public ScenarioDoor(IRunScenarioControl? raw, Func<TransportMode> mode, Action<LeaveReason>? leave = null)
    {
        _raw   = raw;
        _mode  = mode ?? throw new ArgumentNullException(nameof(mode));
        _leave = leave;
        _unsaved = new NoCheck();
    }

    /// <summary>A door nobody bound (no run choice, so no check round to ask) cannot tell: nothing is asked and the answer is "unchanged".</summary>
    private sealed class NoCheck : IUnsavedChangesQuery
    {
        public void Ask(Action<UnsavedAnswer> reply) => reply(UnsavedAnswer.Unchanged);
        public void Poll() { }
        public void Cancel() { }
    }

    /// <summary>⭐ Called by the <see cref="RunModeChoice"/> constructor: the transport's mode, the host's unsaved seam and the UI's asker.</summary>
    public void Bind(Func<TransportMode> mode, IUnsavedChangesQuery unsaved, IDoorAsker asker)
    {
        _mode     = mode     ?? throw new ArgumentNullException(nameof(mode));
        _unsaved  = unsaved  ?? throw new ArgumentNullException(nameof(unsaved));
        _asker    = asker    ?? throw new ArgumentNullException(nameof(asker));
    }

    /// <summary>⭐ Set by the run choice: a recording is about to be opened (its <c>LastExercise</c> / AAR-armed bookkeeping) — so EVERY way of opening one, the picker's included, leaves the choice right.</summary>
    public Action<Guid>? RecordingOpening { get; set; }

    /// <summary>⭐ CE-3561 ui half — set by the run choice: why a recording of this exercise cannot be played (the master's words), or null. A refused open sends nothing and says it on <see cref="Notify"/>.</summary>
    public Func<Guid, string?>? RecordingRefusal { get; set; }

    /// <summary>
    /// ⭐⭐ <c>CE-1443</c> (U2a, R-1043) — set by the run choice: what a <see cref="Load"/> goes into NOW — the CLUSTER's armed mode (<see cref="RunModeChoice.LoadTarget"/>). <see langword="null"/> (a door nobody bound: a bare rail,
    /// a host with no choice) ⇒ editing. ⛔ Nothing is SENT with a load any more: the armed mode is the cluster's one fact, changed only by the indicator (CE-3341 decision ③ withdrawn).
    /// </summary>
    public Func<DoorOpen>? LoadTarget { get; set; }

    /// <summary>
    /// ⭐⭐ <c>CE-4099</c> (AQ108 §4c A7, §4c.3) — set by the host's session: the state of a scenario's autosave (<c>AutosaveFiles.Read</c> over the NAS root). <see langword="null"/> (a door nobody gave one: a bare rail, a host with no NAS) ⇒ the open
    /// never offers a recovery. Read ONCE per open of a scenario for editing — a user action, a file read, never per frame.
    /// </summary>
    public Func<string, Fdp.Toolkit.Orchestration.AutosaveFiles.Status>? AutosaveOf { get; set; }

    /// <summary>⭐ CE-4099 A7 — set by the run choice: the ONE toast (<see cref="RunModeChoice.Toasts"/>) — where "the autosave was not offered" is said.</summary>
    public Action<string>? Notify { get; set; }

    /// <summary>⭐ CE-3413 — this door has a raw leave to Idle (the session gave one); a bare door has only the unsaved question for Exit.</summary>
    public bool CanLeave => _leave is not null;

    /// <summary>The check round is open (shown as "checking…"; no timeout — the operator may <see cref="CancelCheck"/>).</summary>
    public bool IsCheckingUnsaved => _asking;

    /// <summary>⭐ CE-6545 — why another move is refused while <see cref="IsBusy"/> (the one toast says it; ⛔ the click was swallowed in silence before): the check round, a question waiting for a button, or the run choice's own round. Null when not busy.</summary>
    public string? BusyReason
        => _asking || (AlsoBusy?.Invoke() ?? false) ? BusyCheckingText
         : _asker is ConfirmingAsker { Pending: not null } ? BusyQuestionText
         : null;

    /// <summary>⭐ CE-6545 — the toast when a move meets the running unsaved-changes check.</summary>
    public const string BusyCheckingText = "Not now — still checking every node for unsaved edits (Cancel it to stop waiting).";
    /// <summary>⭐ CE-6545 — the toast when a move meets a question that waits for a button.</summary>
    public const string BusyQuestionText = "Not now — a question is waiting for your answer (answer or cancel it first).";

    /// <summary>A question is open or a check round is running: another move does not stack on it.</summary>
    public bool IsBusy => _asking || (_asker is ConfirmingAsker { Pending: not null }) || (AlsoBusy?.Invoke() ?? false);

    /// <summary>
    /// ⭐⭐ <c>CE-1442</c> (U1, §11.7 ②) — set by the run choice: the run gate's reason while it is CLOSED (<see langword="null"/> = open). <see cref="Admit"/> refuses every move that is not a LEAVE while it is non-null
    /// — the BACKSTOP for HTTP and any direct caller (the menus and the start surface already grey their items through the shared command registration). ⛔ A leave (Close / Exit) is never gated.
    /// </summary>
    public Func<string?>? ClosedReason { get; set; }

    /// <summary>⭐ Set by the run choice: its own check round (▶ in Live armed) shares the one unsaved seam, so a door move must not start a second round over it.</summary>
    public Func<bool>? AlsoBusy { get; set; }

    /// <summary>The operator gives up waiting for the check round: nothing proceeds.</summary>
    public void CancelCheck()
    {
        if (!_asking) return;
        _unsaved.Cancel();
        _asking = false;
    }

    private IRunScenarioControl Raw => _raw ?? throw new InvalidOperationException("this door only decides (Admit): it has no scenario session to open with");

    // ── IN ─────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens <paramref name="scenarioName"/> for EDITING. <paramref name="asker"/> (default: the host's UI asker) answers the questions; <paramref name="answered"/> is a check round the caller already ran (HTTP's);
    /// <paramref name="then"/> runs once the open went out.
    /// </summary>
    /// <remarks>⭐ CE-3375 — <paramref name="argsJson"/>: a preset's load args (<c>ScenarioPreset.ArgsJson</c>); null ⇒ as authored, the plain open.</remarks>
    public void Open(string scenarioName, IDoorAsker? asker = null, UnsavedAnswer? answered = null, Action? then = null, string? argsJson = null)
    {
        if (string.IsNullOrWhiteSpace(scenarioName)) return;
        var raw = Raw;
        var a = asker ?? _asker;
        Admit(DoorMove.OpeningScenario(scenarioName), asker, answered, () => OfferRecovery(scenarioName, a, recover =>
        {
            if (recover) raw.OpenForEdit(scenarioName, argsJson, recoverAutosave: true);   // ⭐ CE-4099 A7 — the edit load carries RecoverAutosave
            else if (argsJson is null) raw.OpenForEdit(scenarioName); else raw.OpenForEdit(scenarioName, argsJson);
            then?.Invoke();
        }));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4099</c> (AQ108 §4c A7) — <b>the recovery offer</b>, after the door let the open through (a run stopped, unsaved edits answered): a scenario with a recoverable autosave asks <i>Recover unsaved changes from HH:mm?</i>
    /// through THIS door's one asker (no second dialog type); a STALE autosave (the scenario was saved since) is not offered — the open proceeds and the toast says why; no autosave, no lookup seam or an asker with nobody to ask
    /// (<see cref="IDoorAsker.CanPrompt"/>: HTTP keeps its explicit flag) ⇒ the plain open.
    /// </summary>
    private void OfferRecovery(string scenarioName, IDoorAsker asker, Action<bool> open)
    {
        if (AutosaveOf is not { } lookup || !asker.CanPrompt) { open(false); return; }
        // ⭐ CE-15022 (found walking tutorial T69) — a TEMPLATE is opened to make something new from it, never to go on with someone's work on it. 📌 A stray autosave in its folder asked here; "Open the saved one"
        //   then left the TEMPLATE as the open document (the new name's save-as lost its race with the load it follows), and the next plain Save overwrote the template.
        if (Fdp.Toolkit.Orchestration.ContentLayout.IsScenarioRecipeName(scenarioName)) { open(false); return; }
        Fdp.Toolkit.Orchestration.AutosaveFiles.Status st;
        try { st = lookup(scenarioName); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or ArgumentException) { open(false); return; }   // a name that has no folder of its own (a recipe, a macro) or an unreadable share: no offer
        if (!st.Exists) { open(false); return; }
        if (st.Refusal is { } why)
        {
            Notify?.Invoke($"The autosave of '{scenarioName}' was not offered: {why}.");
            open(false);
            return;
        }
        asker.Ask(new DoorQuestion(DoorQuestionKind.RecoverAutosave, "Recover", RecoverText(st.AtUtc),
            new[]
            {
                new RunModeConfirmation.Button(RecoverLabel, () => open(true)),
                new RunModeConfirmation.Button(OpenSavedLabel, () => open(false)),
            }));
    }

    /// <summary>⭐ CE-4099 A7 — the first button: open the autosave.</summary>
    public const string RecoverLabel = "Recover";
    /// <summary>⭐ CE-4099 A7 — the second button: ignore the autosave and open the saved file.</summary>
    public const string OpenSavedLabel = "Open the saved one";

    /// <summary>⭐ CE-4099 A7 — the question's words: <i>Recover unsaved changes from 14:41?</i> (the autosave's time in the operator's local clock).</summary>
    public static string RecoverText(DateTime atUtc) => $"Recover unsaved changes from {atUtc.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)}?";

    /// <summary>
    /// ⭐⭐⭐ <c>CE-1443</c> (U2a, R-1043) — <b>THE operator's scenario load: it goes into the cluster's CURRENT armed mode, on every host.</b> Live armed ⇒ <see cref="LoadLive"/> (a fresh exercise, paused at the start); Preview armed (and, until the master
    /// broadcasts the last load's mode, AAR / DAR armed) ⇒ <see cref="Open"/>. The resolution is <see cref="LoadTarget"/> (the run choice's, one place); the File menu, Start's Recent rows and every picker call THIS, never a verb of their own.
    /// ⛔ Sends no armed mode — the indicator's move is the only writer.
    /// </summary>
    public void Load(string scenarioName, IDoorAsker? asker = null, UnsavedAnswer? answered = null, Action? then = null)
    {
        if (LoadTarget?.Invoke() == DoorOpen.Live) LoadLive(scenarioName, asker, answered, then);
        else Open(scenarioName, asker, answered, then);
    }

    /// <summary>Loads <paramref name="scenarioName"/> LIVE (the Orchestrator panel's <i>Load into Live</i>) — the same decision as <see cref="Open"/>.</summary>
    public void LoadLive(string scenarioName, IDoorAsker? asker = null, UnsavedAnswer? answered = null, Action? then = null, string? argsJson = null)
    {
        if (string.IsNullOrWhiteSpace(scenarioName)) return;
        var raw = Raw;
        Admit(DoorMove.LoadingLive(scenarioName), asker, answered, () =>
        {
            if (argsJson is null) raw.LoadForLive(scenarioName); else raw.LoadForLive(scenarioName, argsJson);   // ⭐ D24 — the run setup rides the load
            then?.Invoke();
        });
    }

    /// <summary>Opens a recording into AAR (at its start, or at <paramref name="atSimSeconds"/> of its own clock).</summary>
    public void OpenRecording(Guid exerciseId, double? atSimSeconds = null, IDoorAsker? asker = null, UnsavedAnswer? answered = null, Action? then = null)
    {
        if (exerciseId == Guid.Empty) return;   // Empty means "the master picks" on the wire; an open names one
        // ⭐ CE-3561 ui half — a recording nothing can show is refused HERE, before any question and without sending the request: the master's own words on the ONE toast
        if (RecordingRefusal?.Invoke(exerciseId) is { } why) { Notify?.Invoke(why); return; }
        var raw = Raw;
        Admit(DoorMove.OpeningRecording, asker, answered, () =>
        {
            RecordingOpening?.Invoke(exerciseId);   // LastExercise bookkeeping — for every caller
            if (atSimSeconds is { } at) raw.OpenRecording(exerciseId, at);
            else raw.OpenRecording(exerciseId);
            then?.Invoke();
        });
    }

    // ── OUT ────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ The OUT door: leave the open scenario for Idle. A run is simply stopped (■ never asks); editing with unsaved edits asks <i>Save / Discard / Cancel</i> first — so Close never discards silently.
    /// </summary>
    public void Leave(LeaveReason reason, IDoorAsker? asker = null, UnsavedAnswer? answered = null, Action? then = null)
    {
        // ⭐ CE-4101 follow-up — Exit asks the door even on a host whose session gave no raw leave (a bare choice): there is then nothing to unload, only the unsaved question to ask. Any other reason needs the leave.
        if (_leave is null && reason != LeaveReason.Exit) throw new InvalidOperationException("this door has no leave (the host's session did not give one)");
        Admit(DoorMove.Leaving(reason), asker, answered, () => { _leave?.Invoke(reason); then?.Invoke(); });
    }

    // ── the decision ───────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐⭐ <b>The decision alone</b> — <paramref name="go"/> runs once <paramref name="move"/> is let through: at once, or when the answer to the question the door asked says so. ⭐ The named verbs above are this with the raw verb as
    /// <paramref name="go"/>; HTTP's <c>POST /scenario/load/live</c> and <c>/replay/stop</c> use it with THEIR OWN publish (their intents carry what the session's raw verbs do not — <c>ForceRecording</c>, the route's reply), so
    /// ⛔ the decision is still not theirs to make twice.
    /// </summary>
    public void Admit(DoorMove move, IDoorAsker? asker, UnsavedAnswer? answered, Action go)
    {
        var runText = move.RunText;
        var what = move.What;
        var proceed = go ?? throw new ArgumentNullException(nameof(go));
        var a = asker ?? _asker;
        if (ReferenceEquals(a, _asker) && IsBusy) { Notify?.Invoke(BusyReason!); return; }   // a question is already open: the move is not made twice — ⭐ CE-6545 and it SAYS so (was: silent)

        // ⭐ CE-1442 — a closed gate refuses every move but a LEAVE, and says why (the UI asker shows it, HTTP's answers it as the refusal)
        if (!move.IsLeave && ClosedReason?.Invoke() is { } closed)
        {
            a.Ask(new DoorQuestion(DoorQuestionKind.Refused, "Not ready", closed, Array.Empty<RunModeConfirmation.Button>()));
            return;
        }

        var mode = _mode();
        if (runText is not null && RunModeRunGuard.Of(mode) is { } run)
        {
            a.Ask(new DoorQuestion(DoorQuestionKind.StopAndLoad, RunModeRunGuard.Title, runText(run),
                                   new[] { new RunModeConfirmation.Button(RunModeRunGuard.StopAndLoad, proceed) }, run));
            return;
        }
        if (mode != TransportMode.Edit || a.DiscardsUnsaved) { proceed(); return; }   // nothing of a scenario is being edited (a run holds none; the master refuses a round there)

        void Decide(UnsavedAnswer answer)
        {
            switch (answer)
            {
                case UnsavedAnswer.Unchanged:
                    proceed();
                    break;
                case UnsavedAnswer.Changed:
                    a.Ask(new DoorQuestion(DoorQuestionKind.Unsaved, "Confirm", $"This scenario has unsaved changes. {what} leaves editing.",
                        new[]
                        {
                            new RunModeConfirmation.Button("Save", () => { _raw?.SaveCurrent(); proceed(); }),
                            new RunModeConfirmation.Button("Discard", proceed),
                        }));
                    break;
                case UnsavedAnswer.NeverSaved:
                    a.Ask(new DoorQuestion(DoorQuestionKind.NeverSaved, "Confirm", $"This scenario has never been saved. {what} discards it.",
                        new[] { new RunModeConfirmation.Button("Discard", proceed) }));
                    break;
            }
        }

        if (answered is { } known) { Decide(known); return; }
        _asking = true;
        _unsaved.Ask(answer => { _asking = false; Decide(answer); });
    }
}
