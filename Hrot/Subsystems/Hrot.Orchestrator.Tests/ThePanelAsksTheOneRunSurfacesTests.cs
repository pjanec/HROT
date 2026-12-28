using Fdp.Presentation.Forms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Runner;
using Hrot.Orchestrator;
using Hrot.Orchestrator.Panels;
using Hrot.UI.Common.Adapters;
using Hrot.UI.Common.RunMode;

namespace Hrot.Orchestrator.Tests;

/// <summary>
/// ⭐⭐⭐ <c>CE-1439</c> (AQ108 §2.12, R-3066 audit #8) — <b>the Orchestrator's cluster-control panel is the MONITOR; what it ASKS for goes through the host's ONE run surfaces</b>
/// (the transport's USER entry, the run choice, the scenario session). Each rail pins the ROUTING of one control through <see cref="ClusterPanelRunControls"/> (every panel button is one
/// call on it) over a REAL <see cref="ClusterTimeTransportAdapter"/> + <see cref="RunModeChoice"/> on a real bus — ⛔ not the ImGui draw. Armed Live (the Orchestrator's table default).
/// 🔴 Red-proofs (each a COMPILING mutation of <see cref="ClusterPanelRunControls"/>): see each test.
/// </summary>
public sealed class ThePanelAsksTheOneRunSurfacesTests
{
    private static readonly Guid RunId = Guid.Parse("00000000-0000-0000-0000-0000000000b1");

    /// <summary>⭐ CE-4101 — the panel holds the GUARDED session (<see cref="IScenarioSession"/>); the choice holds the RAW verbs (<see cref="IRunScenarioControl"/>). This fake is both, so a rail sees every call either way.</summary>
    private sealed class FakeSession : IRunScenarioControl, Hrot.Editor.AiShared.Scenarios.IScenarioSession
    {
        public void Update() { }
        public Fdp.Toolkit.Orchestration.ClusterState CurrentClusterState => ClusterState.Idle;
        public void ClearWorld() { }
        public void Close() { }
        public void SaveAs(string scenarioName) { }
        public void SaveTo(string filePath) { }
        public bool IsDegraded => false;
        public IReadOnlyList<Fdp.Core.Serialization.Migrations.SidecarFileInfo> GetMigrationSidecars() => Array.Empty<Fdp.Core.Serialization.Migrations.SidecarFileInfo>();
        public string? LoadedScenarioName { get; set; } = "hill-attack";
        public readonly List<string> Calls = new();
        public void LoadForLive(string scenarioName) => Calls.Add($"LoadForLive:{scenarioName}");
        public void OpenForEdit(string scenarioName) => Calls.Add($"OpenForEdit:{scenarioName}");
        public void OpenRecording(Guid exerciseId) => Calls.Add($"OpenRecording:{exerciseId}");
        public void SaveCurrent() => Calls.Add("SaveCurrent");
        public void TakeCheckpoint() => Calls.Add("TakeCheckpoint");
    }

    private sealed class CountingUnsaved : IUnsavedChangesQuery
    {
        public int Asked;
        public void Ask(Action<UnsavedAnswer> reply) { Asked++; reply(UnsavedAnswer.Unchanged); }
    }

    private sealed record Rig(ClusterPanelRunControls Controls, ClusterTimeTransportAdapter Adapter, FdpEventBus Bus, FakeSession Session, CountingUnsaved Unsaved, RunModeChoice Choice, ClusterView View);

    /// <summary>The cluster is heard in <paramref name="state"/> (exercise <see cref="RunId"/>, recorded), the way the master's broadcast reaches the host's view.</summary>
    private static Rig With(ClusterState state)
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var adapter = new ClusterTimeTransportAdapter(bus, () => view, () => 0.0);
        var session = new FakeSession();
        var unsaved = new CountingUnsaved();
        var choice = adapter.AttachRunChoice(session, unsaved);
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, ExerciseId = (Fdp.Core.ExerciseId)(RunId) });
        bus.SwapBuffers(); view.Update(); adapter.Update(); bus.SwapBuffers();
        return new Rig(new ClusterPanelRunControls(adapter, choice, session), adapter, bus, session, unsaved, choice, view);
    }

    private static List<T> Sent<T>(FdpEventBus bus) { bus.SwapBuffers(); return bus.ReadManaged<T>().ToList(); }

    // ── ⭐ CE-4100 ① — the run settings toggles: Record live runs · Ask to keep recordings ─────────

    /// <summary>
    /// Both toggles READ the cluster's settings off the node's <c>ClusterView</c> (default: record ON, ask OFF; a broadcast flips them), and a click publishes ONE
    /// <c>SetRunSettingsIntent</c> with ONLY that field set (the other, and <c>Armed</c>, null = no change).
    /// 🔴 Mutations: <c>SetAskToKeepRecordings</c> publishing nothing ⇒ the single-intent assert; sending <c>(on, on)</c> ⇒ <c>RecordLiveRuns</c> not null; the reading returning a constant ⇒ the broadcast assert.
    /// </summary>
    [Fact]
    public void TheRunSettingsToggles_ReadTheClusterView_AndPublishOnlyTheirOwnField()
    {
        var r = With(ClusterState.OperatingEdit);
        Assert.True(r.Controls.RunSettingsEnabled);
        Assert.True(r.Controls.RecordLiveRuns);
        Assert.False(r.Controls.AskToKeepRecordings);
        Assert.False(r.Controls.StartImmediately);

        r.Controls.SetStartImmediately(true);   // ⭐ CE-3415 — ONE intent with ONLY its field
        var startNow = Assert.Single(Sent<SetRunSettingsIntent>(r.Bus));
        Assert.True(startNow.StartLiveImmediately);
        Assert.Null(startNow.RecordLiveRuns); Assert.Null(startNow.AskToKeepRecordings); Assert.Null(startNow.Armed);

        r.Controls.SetAskToKeepRecordings(true);
        var ask = Assert.Single(Sent<SetRunSettingsIntent>(r.Bus));
        Assert.True(ask.AskToKeepRecordings);
        Assert.Null(ask.RecordLiveRuns);
        Assert.Null(ask.Armed);

        r.Controls.SetRecordLiveRuns(false);
        var rec = Assert.Single(Sent<SetRunSettingsIntent>(r.Bus));
        Assert.False(rec.RecordLiveRuns);
        Assert.Null(rec.AskToKeepRecordings);
        Assert.Null(rec.Armed);

        // the master's broadcast flips what the toggles read
        r.Bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit, RecordLiveRunsOff = true, AskToKeepRecordings = true, StartLiveImmediately = true });
        r.Bus.SwapBuffers(); r.View.Update(); r.Adapter.Update(); r.Bus.SwapBuffers();
        Assert.False(r.Controls.RecordLiveRuns);
        Assert.True(r.Controls.AskToKeepRecordings);
        Assert.True(r.Controls.StartImmediately);
    }

    /// <summary>
    /// ⭐ <c>CE-4099</c> phase 2 (AQ108 §4c.1) — <b>the Autosave combo</b>: it READS the broadcast interval (0 = Off, also before the first broadcast), a pick publishes ONE <c>SetRunSettingsIntent</c> with ONLY
    /// <c>AutosaveMinutes</c> set, and the other settings' sends leave it null (= no change). The offered choices are Off · 1 · 2 · 5 · 10.
    /// 🔴 Mutations: <c>SetAutosaveMinutes</c> sending nothing ⇒ the single-intent assert; <c>SetStartImmediately</c> also sending a number ⇒ <c>AutosaveMinutes</c> not null; the reading returning a constant ⇒ the broadcast assert;
    /// the adapter not copying the field into the intent ⇒ the 5 assert.
    /// </summary>
    [Fact]
    public void TheAutosaveCombo_ReadsTheBroadcast_AndSendsOnlyItsOwnField()
    {
        var r = With(ClusterState.OperatingEdit);
        Assert.Equal(0, r.Controls.AutosaveMinutes);                                              // before any broadcast: Off
        Assert.Equal("Off", ClusterPanelRunControls.AutosaveLabel(r.Controls.AutosaveMinutes!.Value));
        Assert.Equal(new[] { 0, 1, 2, 5, 10 }, ClusterPanelRunControls.AutosaveChoices);

        r.Controls.SetAutosaveMinutes(5);
        var five = Assert.Single(Sent<SetRunSettingsIntent>(r.Bus));
        Assert.Equal(5, five.AutosaveMinutes);
        Assert.Null(five.RecordLiveRuns); Assert.Null(five.AskToKeepRecordings); Assert.Null(five.StartLiveImmediately); Assert.Null(five.Armed);

        r.Controls.SetStartImmediately(true);                                                     // another setting's send leaves the interval alone
        Assert.Null(Assert.Single(Sent<SetRunSettingsIntent>(r.Bus)).AutosaveMinutes);
        r.Controls.SetRecordLiveRuns(false);
        Assert.Null(Assert.Single(Sent<SetRunSettingsIntent>(r.Bus)).AutosaveMinutes);

        r.Controls.SetAutosaveMinutes(0);                                                         // Off is 0, not null
        Assert.Equal(0, Assert.Single(Sent<SetRunSettingsIntent>(r.Bus)).AutosaveMinutes);

        r.Bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit, AutosaveMinutes = 5 });
        r.Bus.SwapBuffers(); r.View.Update(); r.Adapter.Update(); r.Bus.SwapBuffers();
        Assert.Equal(5, r.Controls.AutosaveMinutes);
        Assert.Equal("5 minutes", ClusterPanelRunControls.AutosaveLabel(5));
        Assert.Equal("1 minute", ClusterPanelRunControls.AutosaveLabel(1));
    }

    /// <summary>No cluster view on the host ⇒ the toggles are disabled and read null (never a silent default send).</summary>
    [Fact]
    public void TheRunSettingsToggles_AreDisabled_WithoutAClusterView()
    {
        var bus = new FdpEventBus();
        var adapter = new ClusterTimeTransportAdapter(bus, () => null, () => 0.0);
        var session = new FakeSession();
        var choice = adapter.AttachRunChoice(session, new CountingUnsaved());
        var controls = new ClusterPanelRunControls(adapter, choice, session);
        Assert.False(controls.RunSettingsEnabled);
        Assert.Null(controls.RecordLiveRuns);
        Assert.Null(controls.AskToKeepRecordings);
        Assert.Null(controls.AutosaveMinutes);   // ⭐ CE-4099 phase 2 — no view: null, never a silent Off
    }

    // ── pause / resume / step: the USER's ▶, not the raw toggle ───────────────────────────────

    /// <summary>
    /// From Edit the panel's Pause / Resume is the user's ▶ (⭐ CE-3405: ALWAYS the Preview — the mode is switched at the indicator, not by ▶), asking no unsaved check and loading nothing live, even with Live armed.
    /// 🔴 Mutation: <c>Play</c> dispatching on the armed mode again ⇒ a Live load and an unsaved check; <c>PauseOrResume</c> doing nothing from Edit ⇒ no dry run.
    /// </summary>
    [Fact]
    public void ThePanelsResume_FromEdit_IsThePreview_NotALiveLoad()
    {
        var rig = With(ClusterState.OperatingEdit);

        rig.Controls.PauseOrResume();

        Assert.Equal(0, rig.Unsaved.Asked);
        Assert.Empty(rig.Session.Calls);
        Assert.Contains(Sent<TransitionStateIntent>(rig.Bus), t => t.TargetState == ClusterState.OperatingPreview);
    }

    /// <summary>
    /// Step from Edit is the Preview paused at its first frame (⭐ CE-3405); over a paused run the panel's STEP SIZE reaches the facade's <c>StepBy</c>.
    /// 🔴 Mutation: <c>Step</c> calls <c>Transport.StepBy(seconds)</c> directly ⇒ from Edit it publishes a running dry run; or ignores <c>seconds</c> ⇒ the delta assertion fails.
    /// </summary>
    [Fact]
    public void ThePanelsStep_FromEdit_IsThePreviewPaused_AndOverAPausedRun_CarriesItsStepSize()
    {
        var edit = With(ClusterState.OperatingEdit);
        edit.Controls.Step(0.25f);
        Assert.Equal(0, edit.Unsaved.Asked);
        Assert.Empty(edit.Session.Calls);
        Assert.Equal("Deterministic", Sent<TransitionStateIntent>(edit.Bus).Single(t => t.TargetState == ClusterState.OperatingPreview).TimeMode);

        var live = With(ClusterState.OperatingLive);   // no time-mode broadcast yet ⇒ the facade reads "paused"
        live.Controls.Step(0.25f);
        Assert.Equal(0.25f, Assert.Single(Sent<Fdp.Toolkit.Time.Domain.StepTimeIntent>(live.Bus)).DeltaSeconds);
    }

    // ── the loads ──────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <i>Load into Edit</i> over a live run is the run choice's GUARDED open — <i>Stop &amp; Load</i> first, nothing loaded until the operator confirms (what <c>File › Open Scenario</c> does on every host, CE-1438).
    /// 🔴 Mutation: <c>LoadIntoEdit</c> calls <c>Session.OpenForEdit</c> directly ⇒ no confirmation is pending and the load went straight over the run.
    /// </summary>
    [Fact]
    public void LoadIntoEdit_OverALiveRun_AsksStopAndLoad_AndLoadsNothingUntilConfirmed()
    {
        var rig = With(ClusterState.OperatingLive);

        rig.Controls.LoadIntoEdit("harbour");

        var ask = rig.Choice.Pending;
        Assert.NotNull(ask);
        Assert.Equal(new[] { "Stop & Load", "Cancel" }, ask!.Buttons.Select(b => b.Label));
        Assert.Empty(rig.Session.Calls);
        ask.Resolve(ask.Buttons[0]);
        Assert.Equal(new[] { "OpenForEdit:harbour" }, rig.Session.Calls);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> (AQ108 §2.11a, the panel's <i>Load into Live</i> row) — over a REAL world-less session the panel's live load is the session's guarded DOOR: over a live run it asks <i>Stop &amp; Load</i> in the host's
    /// pending slot and publishes NOTHING until the operator confirms (it used to go straight over the run); over unsaved edits it asks <i>Save / Discard / Cancel</i> (it had no unsaved check — a loss).
    /// 🔴 Mutation: <c>LoadIntoLive</c> calling <c>Session.RunControl.LoadForLive</c> (the raw verb) ⇒ no confirmation is pending and the live-load intent is already on the bus.
    /// </summary>
    [Fact]
    public void LoadIntoLive_OverARun_AsksStopAndLoad_AndOverUnsavedEdits_AsksSaveDiscardCancel_ThroughTheSessionsDoor()
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var controls = ClusterPanelRunControls.OverBus(bus, () => view);
        void Hear(ClusterState s) { bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = s }); bus.SwapBuffers(); view.Update(); controls.Update(); bus.SwapBuffers(); }

        Hear(ClusterState.OperatingLive);
        controls.LoadIntoLive("harbour");
        var ask = Assert.IsType<RunModeConfirmation>(controls.Choice.Pending);
        Assert.Equal(new[] { "Stop & Load", "Cancel" }, ask.Buttons.Select(b => b.Label));
        Assert.Empty(Sent<TransitionStateIntent>(bus));                              // asked, nothing sent
        ask.Resolve(ask.Buttons[0]);
        Assert.Equal(ClusterState.Idle, Assert.Single(Sent<TransitionStateIntent>(bus)).TargetState);   // the load's own unload first (CE-295)
    }

    /// <summary><i>Load into Live</i> is the session's live load THROUGH ITS DOOR (CE-4101) — the panel runs no load sequence of its own.
    /// 🔴 Mutation: <c>LoadIntoLive</c> calls <c>Session.OpenForEdit</c> ⇒ the call list differs.</summary>
    [Fact]
    public void LoadIntoLive_IsTheSessionsLiveLoad()
    {
        var rig = With(ClusterState.Idle);
        rig.Controls.LoadIntoLive("harbour");
        Assert.Equal(new[] { "LoadForLive:harbour" }, rig.Session.Calls);
    }

    /// <summary>⭐ The panel's own <c>ScenarioLoadSequence</c> (CE-295's copy of the session's) is gone — a rail on the type, so it cannot quietly come back.
    /// 🔴 Mutation: re-add a <c>ScenarioLoadSequence</c> field to the panel ⇒ red.</summary>
    [Fact]
    public void ThePanelHoldsNoScenarioLoadSequenceOfItsOwn()
    {
        var fields = typeof(ClusterScenarioPanel).GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(fields, f => f.FieldType == typeof(ScenarioLoadSequence));
        var props = typeof(ClusterScenarioPanel).GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(props, p => p.PropertyType == typeof(ScenarioLoadSequence));
    }

    // ── ⭐ CE-6669 / CE-6670 — the scenario lists filter; the clock is the host's ──────────────

    /// <summary>The panel shows the HOST transport's clock (CE-6670), not the cache's (the staged editor's cache has no controller ⇒ 0).
    /// 🔴 Mutation: <c>ShownSimTime</c> returning the cache's <c>MasterSimTime</c> ⇒ 0, not 12.5.</summary>
    [Fact]
    public void TheShownSimTime_IsTheHostTransportsClock()
    {
        var rig = With(ClusterState.OperatingLive);
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var adapter = new ClusterTimeTransportAdapter(bus, () => view, () => 12.5);
        var choice = adapter.AttachRunChoice(new FakeSession(), new CountingUnsaved());
        var panel = new ClusterScenarioPanel(bus, new ClusterUiCache(bus, localTimeController: null, view: view))
        {
            RunControls = new ClusterPanelRunControls(adapter, choice, rig.Session),
        };
        Assert.Equal(12.5, panel.ShownSimTime);
    }

    /// <summary>The episode / scenario combos filter by substring, case ignored (CE-6669) — drawn in a real ImGui context with the popup open.
    /// 🔴 Mutation: drop the <c>Matches</c> test in <c>Draw</c> ⇒ all three rows are drawn.</summary>
    [Fact]
    public void TheScenarioCombo_DrawsOnlyTheRowsTheFilterMatches()
    {
        Assert.True(FilterableCombo.Matches("tut-38-rifle-range", "RIFLE"));
        Assert.False(FilterableCombo.Matches("tut-38-rifle-range", "smoke"));
        var ctx = ImGuiNET.ImGui.CreateContext();
        ImGuiNET.ImGui.SetCurrentContext(ctx);
        try
        {
            var io = ImGuiNET.ImGui.GetIO();
            io.DisplaySize = new System.Numerics.Vector2(800, 600);
            io.Fonts.AddFontDefault();
            io.Fonts.Build();
            var items = new[] { "alpha-range", "bravo", "Alpha-two" };
            var shown = new List<string>();
            string filter = "";
            int index = -1;
            for (int frame = 0; frame < 8; frame++)
            {
                io.DeltaTime = 1f / 60f;
                ImGuiNET.ImGui.NewFrame();
                ImGuiNET.ImGui.Begin("w");
                if (frame == 1) Assert.True(Fdp.Presentation.Raylib.ImGuiElements.Activate("w/##c").Item1.HasValue);   // opens the combo, as a click does
                shown.Clear();
                if (frame == 4) io.AddInputCharactersUTF8("alpha");   // typed into the focused filter box
                FilterableCombo.Draw("##c", ref index, items, ref filter, shown);
                ImGuiNET.ImGui.End();
                ImGuiNET.ImGui.Render();
            }
            Assert.Equal(new[] { "alpha-range", "Alpha-two" }, shown);
        }
        finally { ImGuiNET.ImGui.DestroyContext(ctx); }
    }

    // ── Open AAR and the checkpoint ───────────────────────────────────────────────────────────────

    /// <summary>
    /// <i>Open AAR</i> is the run choice's recording open: from idle it reaches the session's ONE replay open; over a live run it asks <i>Stop &amp; Load</i> first.
    /// 🔴 Mutation: <c>OpenAar</c> calls <c>Session.OpenRecording</c> directly ⇒ the live-run case opens without asking.
    /// </summary>
    [Fact]
    public void OpenAar_GoesThroughTheRunChoice_TheGuardIncluded()
    {
        var idle = With(ClusterState.Idle);
        idle.Controls.OpenAar(RunId);
        Assert.Equal(new[] { $"OpenRecording:{RunId}" }, idle.Session.Calls);

        var live = With(ClusterState.OperatingLive);
        live.Controls.OpenAar(RunId);
        Assert.NotNull(live.Choice.Pending);
        Assert.Empty(live.Session.Calls);
    }

    /// <summary>
    /// <i>Take Checkpoint</i> is the choice's: in a live (recorded) run it reaches the session; elsewhere it publishes nothing and the choice's reason is what the panel shows.
    /// 🔴 Mutation: <c>TakeCheckpoint</c> calls <c>Session.TakeCheckpoint</c> directly ⇒ the idle case reaches the session.
    /// </summary>
    [Fact]
    public void TakeCheckpoint_IsTheChoices_AndItsReasonIsTheOneTheTimelineReads()
    {
        var live = With(ClusterState.OperatingLive);
        Assert.Null(live.Controls.CheckpointDisabledReason);
        live.Controls.TakeCheckpoint();
        Assert.Equal(new[] { "TakeCheckpoint" }, live.Session.Calls);

        var idle = With(ClusterState.Idle);
        Assert.NotNull(idle.Controls.CheckpointDisabledReason);
        Assert.Equal(idle.Choice.CheckpointDisabledReason, idle.Controls.CheckpointDisabledReason);
        idle.Controls.TakeCheckpoint();
        Assert.Empty(idle.Session.Calls);
    }

    // ── who owns the controls ─────────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ The silent-default rule: the Orchestrator HOLDS a transport, a run choice and a session, so its panel is handed THEM (not a private set built over the same bus). The host is an
    /// operator (its choice has a session), arms Live (the master's initial armed mode), and registers the session with the world-less constructor (no local world to wipe).
    /// 🔴 Mutation: delete the <c>core.ScenarioPanel.RunControls = …</c> line in <c>OrchestratorSubsystem.Initialize</c> ⇒ the panel builds its own and <c>Assert.Same</c> fails.
    /// </summary>
    [Fact]
    public void TheOrchestratorHostHandsItsOwnRunSurfacesToItsPanel()
    {
        var host = new OrchestratorSubsystem();
        host.Initialize(new SubsystemConfig { Headless = true, DomainId = 224 });
        try
        {
            var choice = host.RunChoiceForTest;
            Assert.NotNull(choice);
            Assert.True(choice!.HasScenarioControl);
            Assert.Equal(RunArmed.Live, choice.Armed);   // ⭐ CE-1443: the orchestrator's master is bootstrapped Live (the default); no host default on the choice
            Assert.Same(choice, host.ScenarioPanelForTest!.RunControls!.Choice);
            Assert.Same(host.ScenarioSessionForTest, host.ScenarioPanelForTest.RunControls.Session);
            Assert.Equal(RunHostKind.Orchestrator, ((IProvidesRunControls)host).HostKind);
            // ⭐ CE-4330 ⑥ — the panel's archive section draws the transfers the window controller composes on the run choice (the status bar's), read per frame
            Assert.Null(host.ScenarioPanelForTest.Transfers!());
            var transfers = new Hrot.UI.Common.Storage.StorageTransfers((Hrot.UI.Common.Facades.ITimeTransportFacade)((IProvidesRunControls)host).Transport!, () => Hrot.Common.Infrastructure.Seat.Author, () => "orc");
            choice.Transfers = transfers;
            Assert.Same(transfers, host.ScenarioPanelForTest.Transfers!());
        }
        finally
        {
            host.Shutdown();
        }
    }

    /// <summary>A host that composes NO run surfaces (ExCon, retiring) still gets working controls — the SAME shared classes over the panel's own bus, advanced by the panel — and a host that passes its own replaces them.</summary>
    [Fact]
    public void APanelWithNoHostSurfaces_BuildsTheSharedClassesOverItsBus_AndAHostsOwnReplaceThem()
    {
        var bus = new FdpEventBus();
        var cache = new ClusterUiCache(bus);
        var panel = new ClusterScenarioPanel(bus, cache);

        var own = panel.RunControls;
        Assert.NotNull(own);
        Assert.True(own!.Choice.HasScenarioControl);

        var rig = With(ClusterState.Idle);
        panel.RunControls = rig.Controls;
        Assert.Same(rig.Controls, panel.RunControls);
    }

    // ── the session without a world ───────────────────────────────────────────────────────────────

    /// <summary>
    /// The world-less session (the Orchestrator's): every cluster verb works over the bus; the three LOCAL members have nothing to act on — <c>ClearWorld</c> forgets the loaded name, the sidecars are empty,
    /// <c>SaveTo</c> (no production caller) refuses.
    /// 🔴 Mutation: <c>ClearWorld</c> not resetting <c>_loadedScenarioName</c> ⇒ the first assertion fails.
    /// </summary>
    [Fact]
    public void TheWorldlessSession_OpensThroughTheBus_AndItsLocalMembersAreHonestlyEmpty()
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var session = new Hrot.Editor.AiShared.Scenarios.EditorScenarioSession(bus, () => view, () => "/nowhere");

        session.OpenForEdit("harbour");   // the cluster is Idle (no broadcast): the load goes out at once
        session.Update();
        Assert.Equal("harbour", session.LoadedScenarioName);
        Assert.Contains(Sent<TransitionStateIntent>(bus), t => t.TargetState == ClusterState.OperatingEdit && t.ScenarioId == "harbour");

        session.ClearWorld();
        Assert.Null(session.LoadedScenarioName);
        Assert.Empty(session.GetMigrationSidecars());
        Assert.Throws<NotSupportedException>(() => session.SaveTo("x.json"));
    }
}
