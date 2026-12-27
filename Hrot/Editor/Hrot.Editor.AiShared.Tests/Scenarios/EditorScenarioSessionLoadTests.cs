using System;
using System.IO;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Scenario;
using Hrot.Editor.AiShared.Scenarios;
using Hrot.ScenarioEditor.Services;
using Hrot.UI.Common.Adapters;
using Hrot.UI.Common.RunMode;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Scenarios;

/// <summary>
/// ⭐ <c>CE-295</c> — the session's loads go through the shared sequence: from a loaded cluster it asks for Idle first and
/// sends the load once the cluster reports Idle. <see cref="EditorScenarioSession.LoadForLive"/> used to send one request,
/// which from Live planned an EMPTY path and only copied the files. 📄 <c>docs/DESIGN_Cluster_Load_Phase.md</c> §9.
/// </summary>
public sealed class EditorScenarioSessionLoadTests
{
    // CE-1436 - the node's ONE cluster view over the bus; the tests advance it (as ClusterSlave.Tick does) before the session / facade frame
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<FdpEventBus, Fdp.Toolkit.Orchestration.ClusterView> Views = new();
    private static Fdp.Toolkit.Orchestration.ClusterView ViewOf(FdpEventBus bus) => Views.GetValue(bus, b => new Fdp.Toolkit.Orchestration.ClusterView(b));

    private static EditorScenarioSession NewSession(FdpEventBus bus)
    {
        var fileService = new ScenarioFileService(new ScenarioSerializerBuilder("Hrot.Scenario").Build());
        return new EditorScenarioSession(fileService, bus, () => ViewOf(bus), new EntityRepository(),
                                         () => Path.Combine(Path.GetTempPath(), "hrot-scnroot-should-not-be-written"));
    }

    private static TransitionStateIntent[] Drain(FdpEventBus bus)
    {
        bus.SwapBuffers();
        return bus.ReadManaged<TransitionStateIntent>().ToArray();
    }

    private static void ClusterIs(FdpEventBus bus, EditorScenarioSession session, ClusterState state)
    {
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state });
        bus.SwapBuffers();
        ViewOf(bus).Update(); session.Update();
    }

    // ── ⭐⭐⭐ CE-4101 (AQ108 §2.11a) — the session's public verbs ARE the guarded door; the raw verbs are explicit members only the run choice is handed ─────────────

    private sealed class Asks : IUnsavedChangesQuery
    {
        public UnsavedAnswer Answer = UnsavedAnswer.Unchanged;
        public int Asked;
        public void Ask(Action<UnsavedAnswer> reply) { Asked++; reply(Answer); }
    }

    private static (RunModeChoice Choice, ClusterTimeTransportAdapter Adapter, Asks Q) WithChoice(FdpEventBus bus, EditorScenarioSession session, UnsavedAnswer answer = UnsavedAnswer.Unchanged)
    {
        var adapter = new ClusterTimeTransportAdapter(bus, () => ViewOf(bus));
        var q = new Asks { Answer = answer };
        return (adapter.AttachRunChoice(session.RunControl, q), adapter, q);   // ⭐ the RAW verbs go to the choice only
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> — the rail that FAILS when production code can reach a raw open: <see cref="IScenarioSession"/> (what every caller holds) does not extend the raw <see cref="IRunScenarioControl"/>, and the class's
    /// RAW verbs are EXPLICIT (non-public) interface members — the session's public <c>OpenForEdit</c> / <c>LoadForLive</c> / <c>OpenRecording</c> are the door's. 🔴 Mutation: <c>IScenarioSession : IRunScenarioControl</c> again, or
    /// a raw verb made public ⇒ red.
    /// </summary>
    [Fact]
    public void CE4101_NoUnguardedPublicOpen_TheRawVerbsAreExplicitMembersOfTheRawInterfaceOnly()
    {
        Assert.False(typeof(IRunScenarioControl).IsAssignableFrom(typeof(IScenarioSession)));
        var map = typeof(EditorScenarioSession).GetInterfaceMap(typeof(IRunScenarioControl));
        foreach (var verb in new[] { "OpenForEdit", "LoadForLive", "OpenRecording" })
        {
            var targets = map.TargetMethods.Where(m => m.Name.EndsWith("." + verb, StringComparison.Ordinal)).ToList();
            Assert.NotEmpty(targets);
            Assert.All(targets, m => Assert.False(m.IsPublic, $"the raw {verb} must be an explicit interface member, not a public one"));
        }
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> — every IN verb a caller of the REAL session can reach (the menu, the pickers, New-from-a-recipe, the director's load, the Orchestrator panel's <i>Load into Live</i>, an Open Recording pick all end in
    /// these) asks <i>Stop &amp; Load</i> over a live run in the run choice's pending slot and PUBLISHES NOTHING until the button; Cancel publishes nothing at all; the OUT verb (New Exercise) stops a run without asking.
    /// 🔴 Red-proof: the session's <c>OpenForEdit</c> calling the raw verb ⇒ the first <c>Pending</c> is null and an Idle intent is already on the bus.
    /// </summary>
    [Fact]
    public void CE4101_EveryInVerbOfTheRealSession_OverALiveRun_AsksStopAndLoad_AndPublishesNothingUntilConfirmed()
    {
        var exercise = Guid.NewGuid();
        var verbs = new (string Name, Action<EditorScenarioSession> Call, Func<TransitionStateIntent, bool> FirstIntent)[]
        {
            ("OpenForEdit",    s => s.OpenForEdit("x"),            t => t.TargetState == ClusterState.Idle),                                         // the load's own unload first (CE-295)
            ("LoadForLive",    s => s.LoadForLive("x"),            t => t.TargetState == ClusterState.Idle),
            ("OpenRecording",  s => s.OpenRecording(exercise),     t => t.TargetState == ClusterState.OperatingReplay && t.ExerciseId == exercise),
        };
        foreach (var verb in verbs)
        {
            var bus = new FdpEventBus();
            var session = NewSession(bus);
            var (choice, _, q) = WithChoice(bus, session);
            ClusterIs(bus, session, ClusterState.OperatingLive);

            verb.Call(session);
            var ask = Assert.IsType<RunModeConfirmation>(choice.Pending);
            Assert.Equal(new[] { RunModeRunGuard.StopAndLoad, "Cancel" }, ask.Buttons.Select(b => b.Label));
            Assert.Empty(Drain(bus));                                                    // asked, nothing published
            Assert.Equal(0, q.Asked);                                                    // a run holds no scenario of its own: no unsaved round
            ask.Cancel();
            Assert.Empty(Drain(bus));                                                    // Cancel: the run is untouched

            verb.Call(session);
            choice.Pending!.Resolve(choice.Pending.Buttons[0]);
            Assert.True(verb.FirstIntent(Assert.Single(Drain(bus))), verb.Name);
        }

        // the OUT door over a run: stopped without asking
        var b2 = new FdpEventBus();
        var s2 = NewSession(b2);
        var (c2, _, _) = WithChoice(b2, s2);
        ClusterIs(b2, s2, ClusterState.OperatingLive);
        s2.Close();
        Assert.Null(c2.Pending);
        Assert.Equal(ClusterState.Idle, Assert.Single(Drain(b2)).TargetState);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4101</c> / <c>CE-1443</c> (the OUT door; <i>New Exercise</i> — replaced by <c>Close</c> — used to discard silently) — over UNSAVED edits <c>Close</c> asks <i>Save / Discard / Cancel</i> FIRST: nothing is published while it asks; Cancel leaves the scenario
    /// open; Save publishes the scenario save and THEN the Idle intent; Discard only the Idle intent; a CLEAN scenario goes at once. Opens over unsaved edits (every IN verb) ask the same.
    /// 🔴 Red-proof: <c>Close</c> calling <c>RawLeave</c> directly ⇒ the Idle intent is on the bus before any question.
    /// </summary>
    [Fact]
    public void CE4101_OverUnsavedEdits_CloseAndEveryOpen_AskSaveDiscardCancel_BeforeAnythingIsPublished()
    {
        var exercise = Guid.NewGuid();
        var moves = new (string Name, Action<EditorScenarioSession> Call)[]
        {
            ("Close",         s => s.Close()),
            ("OpenForEdit",   s => s.OpenForEdit("other")),
            ("LoadForLive",   s => s.LoadForLive("other")),
            ("OpenRecording", s => s.OpenRecording(exercise)),
        };
        foreach (var move in moves)
        {
            EditorScenarioSession Editing(UnsavedAnswer answer, out FdpEventBus bus, out RunModeChoice choice)
            {
                bus = new FdpEventBus();
                var session = NewSession(bus);
                (choice, _, _) = WithChoice(bus, session, answer);
                ClusterIs(bus, session, ClusterState.Idle);                              // ⭐ CE-1442 — the run gate is closed until the master's state has reached this node
                session.OpenForEdit("hill");                                             // from Idle: out at once, and the name is remembered
                Drain(bus);
                ClusterIs(bus, session, ClusterState.OperatingEdit);
                return session;
            }

            var s = Editing(UnsavedAnswer.Changed, out var b, out var c);
            move.Call(s);
            var ask = Assert.IsType<RunModeConfirmation>(c.Pending);
            Assert.Equal(new[] { "Save", "Discard", "Cancel" }, ask.Buttons.Select(x => x.Label));
            Assert.Empty(Drain(b));                                                      // asked FIRST — nothing out yet
            ask.Cancel();
            Assert.Empty(Drain(b));

            move.Call(s);
            c.Pending!.Resolve(c.Pending.Buttons[0]);                                    // Save
            b.SwapBuffers();
            var save = Assert.Single(b.ReadManaged<ExecuteStorageOpIntent>());
            Assert.Equal(StorageOpType.SaveScenario, save.Operation);
            Assert.Equal("hill", save.ScenarioName);
            Assert.NotEmpty(b.ReadManaged<TransitionStateIntent>());                     // …and then the move itself

            var d = Editing(UnsavedAnswer.Changed, out var b3, out var c3);
            move.Call(d);
            c3.Pending!.Resolve(c3.Pending.Buttons[1]);                                  // Discard
            b3.SwapBuffers();
            Assert.NotEmpty(b3.ReadManaged<TransitionStateIntent>());
            Assert.Empty(b3.ReadManaged<ExecuteStorageOpIntent>());                      // nothing saved

            var clean = Editing(UnsavedAnswer.Unchanged, out var b4, out var c4);
            move.Call(clean);
            Assert.Null(c4.Pending);
            Assert.NotEmpty(Drain(b4));
        }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> (the ONE Idle intent) — Close (ex-New Exercise), the transport's raw ■ (a host with no run choice) and <see cref="ScenarioLoadSequence.UnloadIntent"/> publish the SAME intent apart from the TransactionId; a load's
    /// own unload is it too. 🔴 Red-proof: <c>RawLeave</c> building its own intent (any extra field) ⇒ the equality fails.
    /// </summary>
    [Fact]
    public void CE4101_CloseAndTheRawStopAndTheLoadsUnload_PublishTheOneIdleIntent()
    {
        static TransitionStateIntent Normalised(TransitionStateIntent t, Guid id) { t.TransactionId = id; return t; }
        var id = Guid.NewGuid();
        var one = Normalised(ScenarioLoadSequence.UnloadIntent(), id);

        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);
        session.Close();
        Assert.Equal(one, Normalised(Assert.Single(Drain(bus)), id));

        var rawBus = new FdpEventBus();
        var rawSession = NewSession(rawBus);
        var rawStop = new ClusterTimeTransportAdapter(rawBus, () => ViewOf(rawBus));      // no run choice attached: ■ is the raw one
        ClusterIs(rawBus, rawSession, ClusterState.OperatingLive);
        rawStop.Stop();
        Assert.Equal(one, Normalised(Assert.Single(Drain(rawBus)), id));

        var loadBus = new FdpEventBus();
        var loadSession = NewSession(loadBus);
        ClusterIs(loadBus, loadSession, ClusterState.OperatingLive);
        loadSession.LoadForLive("b");                                                    // unbound door: a run is stopped
        Assert.Equal(one, Normalised(Assert.Single(Drain(loadBus)), id));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> follow-up (AQ108 §2.11a ④) — the REAL session's <c>Door.Leave(Exit)</c> (what the composition's exit guard calls): a cluster at REST sends nothing (no Idle intent to stop nothing), a live run is
    /// stopped by the ONE Idle intent, and — unlike New Exercise — the local world is NOT wiped (the process is going away, the scenario name is kept).
    /// 🔴 Mutations: <c>RawLeave</c> without the Exit-at-Idle early return ⇒ the at-rest row publishes an intent; <c>RawLeave</c> clearing the world for any reason ⇒ the name row fails.
    /// </summary>
    [Fact]
    public void CE4101_ExitThroughTheDoor_StopsALiveRunWithTheOneIdleIntent_SendsNothingAtRest_AndKeepsTheWorld()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.Idle);
        session.Door.Leave(LeaveReason.Exit);
        Assert.Empty(Drain(bus));                                   // at rest: nothing to stop

        session.OpenForEdit("kept");
        session.Update();
        Drain(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);
        session.Door.Leave(LeaveReason.Exit);
        var sent = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.Idle, sent.TargetState);          // the run is stopped
        Assert.Equal("kept", session.LoadedScenarioName);           // Exit is not New Exercise: the world is not wiped
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3345</c> (R-3073, AQ108 §2.15) — <i>File › Close</i>: the REAL session's <c>Door.Leave(Close)</c> reaches Idle with the ONE Idle intent (the way out of a cluster in its error state), and keeps the
    /// scenario name like Exit (the unload to Idle clears the world; Close is not New Exercise).
    /// 🔴 Mutation: <c>DoorMove.Leaving</c> / <c>RawLeave</c> ignoring <c>Close</c> (the reason not leaving) ⇒ no Idle intent; <c>RawLeave</c> wiping the world for Close ⇒ the name row fails.
    /// </summary>
    [Fact]
    public void CE3345_CloseThroughTheDoor_SendsTheOneIdleIntent_AndIsNotNewExercise()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        session.OpenForEdit("kept");
        session.Update();
        Drain(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);
        session.Door.Leave(LeaveReason.Close);
        var sent = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.Idle, sent.TargetState);
        Assert.Equal("kept", session.LoadedScenarioName);
        Assert.Equal("Closing", DoorMove.Leaving(LeaveReason.Close).What);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-1443</c> S3 (R-1043), on the REAL session and the REAL door: <c>LoadScenario</c> goes into the cluster's CURRENT armed mode — Live armed ⇒ the live load (<c>TargetState = OperatingLive</c>, a clock at 0 paused,
    /// a fresh exercise id), Preview armed ⇒ the edit open, AAR armed ⇒ the edit open (the last load's mode is not on the cluster view yet) — it is the SAME guarded door (a run asks <i>Stop &amp; Load</i>), and ⛔ it publishes no
    /// <c>SetRunSettingsIntent</c> (the armed mode is the indicator's to change).
    /// 🔴 Red-proofs: <c>LoadScenario</c> calling <c>OpenForEdit</c> (the withdrawn "open always edits") ⇒ the Live row; <c>Door.Load</c> not asking <c>LoadTarget</c> ⇒ the same; the withdrawn open hook sending the armed mode ⇒ the op assertion.
    /// </summary>
    [Fact]
    public void CE1443_S3_LoadScenario_GoesIntoTheClustersArmedMode_ThroughTheDoor_AndSendsNoArmedMode()
    {
        // ⭐ R-1043 (merged 9e00ef397): AAR armed follows the LAST load's mode, which the master broadcasts (ClusterView.LastLoadMode) — ⛔ was "AAR ⇒ edit",
        //   written before that fact reached the cluster view; an unset LastLoadMode is Live (= 0), so each AAR row now states it.
        foreach (var (armed, lastLoad, target) in new[]
        {
            (ClusterArmedMode.Live,    ClusterArmedMode.Live,    ClusterState.OperatingLive),
            (ClusterArmedMode.Preview, ClusterArmedMode.Live,    ClusterState.OperatingEdit),
            (ClusterArmedMode.AAR,     ClusterArmedMode.Preview, ClusterState.OperatingEdit),
            (ClusterArmedMode.AAR,     ClusterArmedMode.Live,    ClusterState.OperatingLive),
        })
        {
            var bus = new FdpEventBus();
            var session = NewSession(bus);
            WithChoice(bus, session);
            bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.Idle, ArmedMode = armed, LastLoadMode = lastLoad });   // the master's broadcast: at rest, armed as bootstrapped
            bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();

            session.LoadScenario("hill");
            bus.SwapBuffers();
            var load = Assert.Single(bus.ReadManaged<TransitionStateIntent>());
            Assert.Equal(target, load.TargetState);
            Assert.Equal("hill", load.ScenarioId);
            if (target == ClusterState.OperatingLive) Assert.Equal("Deterministic", load.TimeMode);   // live loads start paused at the start
            Assert.Empty(bus.ReadManaged<SetRunSettingsIntent>());                                    // R-1043: no load sends an armed mode
            Assert.Equal("hill", session.LoadedScenarioName);
        }

        // the same guarded door: over a run it asks Stop & Load first, and publishes nothing until the button
        var runBus = new FdpEventBus();
        var runSession = NewSession(runBus);
        var (choice, _, _) = WithChoice(runBus, runSession);
        runBus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive, ArmedMode = ClusterArmedMode.Live });
        runBus.SwapBuffers(); ViewOf(runBus).Update(); runSession.Update();
        runSession.LoadScenario("other");
        Assert.NotNull(choice.Pending);
        Assert.Empty(Drain(runBus));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4101</c> — <c>then</c> of a guarded open (New-from-a-recipe saves the seed as the new name AFTER the open) runs only once the open WENT OUT: not while the question is open, never after Cancel.
    /// 🔴 Red-proof: the door running <c>then</c> before <c>Admit</c> ⇒ the first assertion fails.
    /// </summary>
    [Fact]
    public void CE4101_TheThenOfAGuardedOpen_RunsOnlyOnceTheOpenWentOut()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        var (choice, _, _) = WithChoice(bus, session);
        ClusterIs(bus, session, ClusterState.OperatingLive);
        int ran = 0;

        session.Door.Open("seed", then: () => ran++);
        Assert.Equal(0, ran);
        choice.Pending!.Cancel();
        Assert.Equal(0, ran);                                                            // cancelled: the save-as must not follow

        session.Door.Open("seed", then: () => ran++);
        choice.Pending!.Resolve(choice.Pending.Buttons[0]);
        Assert.Equal(1, ran);
    }

    [Fact]
    public void LoadForLive_FromLive_UnloadsFirst_ThenLoads()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);

        session.LoadForLive("b");
        var first = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.Idle, first.TargetState);

        ClusterIs(bus, session, ClusterState.Idle);
        var load = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.OperatingLive, load.TargetState);
        Assert.Equal("b", load.ScenarioId);
        Assert.Equal("b", session.LoadedScenarioName);
    }

    [Fact]
    public void LoadForLive_FromIdle_LoadsAtOnce()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);

        session.LoadForLive("a");
        var load = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.OperatingLive, load.TargetState);
        Assert.Equal("a", load.ScenarioId);
    }

    // ── ⭐ CE-4099 (AQ108 §4c A7) — the session half: the door reads the scenario's REAL autosave files and the recovery rides the load intent ──────────────────

    /// <summary>A session over a temp NAS (<c>{tmp}/scenarios</c>) holding scenario <c>alpha</c> with an autosave taken at 14:41 UTC; <paramref name="staleSince"/> rewrites the saved file after it.</summary>
    private static (EditorScenarioSession Session, FdpEventBus Bus, RunModeChoice Choice, string Nas) WithAutosave(bool staleSince = false, string subFolder = "")
    {
        string nas = Path.Combine(Path.GetTempPath(), "hrot-autosave-" + Guid.NewGuid().ToString("N"));
        string dir = Path.Combine(nas, "scenarios", subFolder, "alpha");   // ⭐ CE-4360 — the scenario may be filed in a sub-folder; its NAME stays "alpha"
        Directory.CreateDirectory(Path.Combine(dir, ".autosave"));
        const string saved = "{\"entities\":[]}";
        File.WriteAllText(Path.Combine(dir, "scenario.json"), saved);
        File.WriteAllText(Path.Combine(dir, ".autosave", "autosave.json"), "{\"entities\":[1]}");
        File.WriteAllText(Path.Combine(dir, ".autosave", "autosave.meta.json"),
            new System.Text.Json.Nodes.JsonObject { ["at"] = "2026-11-08T14:41:00Z", ["savedHash"] = Fdp.Toolkit.Scenario.ScenarioDescription.HashOf(saved) }.ToJsonString());
        if (staleSince) File.WriteAllText(Path.Combine(dir, "scenario.json"), "{\"entities\":[2]}");
        var bus = new FdpEventBus();
        var session = new EditorScenarioSession(new ScenarioFileService(new ScenarioSerializerBuilder("Hrot.Scenario").Build()), bus, () => ViewOf(bus), new EntityRepository(), () => Path.Combine(nas, "scenarios"));
        var (choice, _, _) = WithChoice(bus, session);
        ClusterIs(bus, session, ClusterState.Idle);   // ⭐ CE-1442 — the run gate is closed until the master's state has reached this node
        return (session, bus, choice, nas);
    }

    /// <summary>
    /// ⭐ File › Open of a scenario whose autosave is on disk asks <i>Recover unsaved changes from HH:mm?</i>; <i>Recover</i> sends the edit load with <c>RecoverAutosave = true</c>, <i>Open the saved one</i> the plain load. The session's own door
    /// reads the real files (<c>AutosaveFiles.Read</c>) — a forwarding rail on the CONSTRUCTED session, not on the door's source.
    /// 🔴 Mutations: the session not giving the door its <c>AutosaveOf</c> ⇒ no question; the raw verb dropping the flag ⇒ <c>RecoverAutosave</c> false.
    /// </summary>
    [Fact]
    public void CE4099_TheSessionsDoorReadsTheRealAutosave_AndRecoverRidesTheLoadIntent()
    {
        var (session, bus, choice, nas) = WithAutosave();
        try
        {
            session.OpenForEdit("alpha");                                                    // the door's Open (File › Open's Load ends here when Preview is armed)
            Assert.Empty(Drain(bus));                                                          // nothing is sent before the answer
            Assert.Equal($"Recover unsaved changes from {new DateTime(2026, 11, 8, 14, 41, 0, DateTimeKind.Utc).ToLocalTime():HH:mm}?", choice.Pending!.Text);
            choice.Pending.Resolve(choice.Pending.Buttons[0]);                                // Recover
            var load = Assert.Single(Drain(bus));
            Assert.Equal(ClusterState.OperatingEdit, load.TargetState);
            Assert.Equal("alpha", load.ScenarioId);
            Assert.True(load.RecoverAutosave);

            session.OpenForEdit("alpha");
            choice.Pending!.Resolve(choice.Pending.Buttons[1]);                               // Open the saved one
            Assert.False(Assert.Single(Drain(bus)).RecoverAutosave);
        }
        finally { Directory.Delete(nas, recursive: true); }
    }

    /// <summary>
    /// ⭐⭐ CE-4360 (the LOAD half of "done when") — the SAME scenario filed under <c>scenarios/demos/air/alpha</c> is opened by its unchanged name <c>alpha</c>: the door finds its real autosave through the
    /// ONE resolver and the load carries the name. 🔴 Mutation: the resolver without its sub-folder index ⇒ no autosave is found, no question stands.
    /// </summary>
    [Fact]
    public void CE4360_AScenarioFiledInASubFolder_IsOpenedByItsUnchangedName()
    {
        var (session, bus, choice, nas) = WithAutosave(subFolder: "demos/air");
        try
        {
            session.OpenForEdit("alpha");
            Assert.NotNull(choice.Pending);                                                   // the filed scenario's autosave was found
            choice.Pending!.Resolve(choice.Pending.Buttons[0]);
            var load = Assert.Single(Drain(bus));
            Assert.Equal("alpha", load.ScenarioId);
            Assert.True(load.RecoverAutosave);
        }
        finally { Directory.Delete(nas, recursive: true); }
    }

    /// <summary>A stale autosave (the scenario was saved since) is not offered: the load goes out plain at once. 🔴 Mutation: the door ignoring <c>Refusal</c> ⇒ a question stands.</summary>
    [Fact]
    public void CE4099_AStaleAutosaveOnDisk_IsNotOffered()
    {
        var (session, bus, choice, nas) = WithAutosave(staleSince: true);
        try
        {
            session.OpenForEdit("alpha");
            Assert.Null(choice.Pending);
            Assert.False(Assert.Single(Drain(bus)).RecoverAutosave);
        }
        finally { Directory.Delete(nas, recursive: true); }
    }

    [Fact]
    public void OpenForEdit_FromEdit_UnloadsFirst_ThenLoadsForEdit()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.OperatingEdit);

        session.OpenForEdit("c");
        Assert.Equal(ClusterState.Idle, Assert.Single(Drain(bus)).TargetState);

        ClusterIs(bus, session, ClusterState.Idle);
        var load = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.OperatingEdit, load.TargetState);
        Assert.Equal("c", load.ScenarioId);
    }

    /// <summary>
    /// ⭐ <c>CE-4098</c> (AQ108 D16) — File › Open Recording ends in the ONE replay intent <c>ReplaySessionIntents.EnterReplay(exerciseId)</c> (what
    /// <c>POST /replay {exerciseId}</c> publishes), in ONE request from ANY state — no Idle hop (the master plans the unload) — and it drops a
    /// scenario load still waiting for Idle, which would otherwise fire after it and undo it.
    /// 🔴 Red-proof: swap the intent for <c>EnterReview()</c> ⇒ the target-state assertion fails.
    /// </summary>
    [Fact]
    public void OpenRecording_PublishesTheOneReplayIntent_FromAnyState_AndDropsAWaitingLoad()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);
        session.OpenForEdit("waiting");   // asks for Idle first and waits
        Assert.Equal(ClusterState.Idle, Assert.Single(Drain(bus)).TargetState);

        var exercise = Guid.NewGuid();
        session.OpenRecording(exercise);

        var replay = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.OperatingReplay, replay.TargetState);
        Assert.Equal(exercise, replay.ExerciseId);

        ClusterIs(bus, session, ClusterState.Idle);
        Assert.Empty(Drain(bus));   // the waiting edit-open was cancelled — it must not follow the replay request
    }

    [Fact]
    public void OpenRecording_WithNoExercise_PublishesNothing()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);

        session.OpenRecording(Guid.Empty);   // Empty means "the master picks" on the wire; a pick always names one

        Assert.Empty(Drain(bus));
    }

    [Fact]
    public void Close_DropsAWaitingLoad()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.OperatingLive);

        session.LoadForLive("b");
        session.Close();
        Drain(bus);

        ClusterIs(bus, session, ClusterState.Idle);
        Assert.Empty(Drain(bus));
    }

    /// <summary>⭐ <c>CE-1025</c> (R-1031) — every load request (and Close) leaves the host's dry run FIRST, before anything is asked
    /// of the cluster. 🔴 Red-proof: drop the <c>_leaveRun</c> call in <c>LoadForLive</c> ⇒ red.</summary>
    [Fact]
    public void CE1025_EveryLoad_LeavesTheDryRunFirst()
    {
        var bus = new FdpEventBus();
        int left = 0;
        var fileService = new ScenarioFileService(new ScenarioSerializerBuilder("Hrot.Scenario").Build());
        var session = new EditorScenarioSession(fileService, bus, () => ViewOf(bus), new EntityRepository(),
            () => Path.Combine(Path.GetTempPath(), "hrot-scnroot-should-not-be-written"), leaveRun: () => left++);

        session.LoadForLive("b");
        Assert.Equal(1, left);
        session.OpenForEdit("c");
        Assert.Equal(2, left);
        ClusterIs(bus, session, ClusterState.OperatingEdit);                   // (a Close at a cluster at REST sends nothing and leaves nothing)
        session.Close();
        Assert.Equal(3, left);
        session.LoadForLive(" ");                                              // no scenario, no load: the run is not touched
        Assert.Equal(3, left);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4097</c> (AQ108 §2.8) → <c>CE-4101</c> — the ONE session class IS the run-mode picker's scenario control (<see cref="EditorScenarioSession.RunControl"/>, the RAW verbs) AND the guarded
    /// <see cref="IScenarioSession"/> every other caller holds; the two interfaces are disjoint (CE-4101: <c>IScenarioSession</c> no longer extends the raw one), and <c>RunControl</c> is the session itself — no second implementation.
    /// 🔴 Red-proof: <c>RunControl</c> returning a different object ⇒ the <c>Same</c> fails.
    /// </summary>
    [Fact]
    public void CE4097_TheOneSessionClass_IsBothTheRawRunControl_AndTheGuardedSession()
    {
        Assert.False(typeof(Hrot.UI.Common.RunMode.IRunScenarioControl).IsAssignableFrom(typeof(IScenarioSession)));
        Assert.True(typeof(Hrot.UI.Common.RunMode.IRunScenarioControl).IsAssignableFrom(typeof(EditorScenarioSession)));
        Assert.True(typeof(IScenarioSession).IsAssignableFrom(typeof(EditorScenarioSession)));
        var session = NewSession(new FdpEventBus());
        Assert.Same(session, session.RunControl);   // the one class, through the narrow seam
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4097</c> — ■ in a live run, through the REAL session: the run's scenario (the inventory's) is opened for editing by the session's ordinary
    /// two-leg load — the unload the sequence always sends, then <c>OperatingEdit</c> with that scenario once the cluster reports Idle — and nothing stops at Idle.
    /// 🔴 Red-proof: <c>RunModeChoice.StopLive</c> not calling <c>OpenForEdit</c> ⇒ no <c>OperatingEdit</c> ever follows.
    /// </summary>
    [Fact]
    public void CE4097_StopInALiveRun_ThroughTheRealSession_OpensTheRunsScenarioForEditing()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        var facade = new Hrot.UI.Common.Adapters.ClusterTimeTransportAdapter(bus, () => ViewOf(bus));
        facade.AttachRunChoice(session);
        var run = Guid.NewGuid();
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive, ExerciseId = (Fdp.Core.ExerciseId)(run) });
        bus.PublishManaged(new AssetInventoryUpdateEvent { LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(run), DateTime.UtcNow, TimeSpan.Zero, "hill-attack") } });
        bus.SwapBuffers();
        ViewOf(bus).Update(); session.Update();
        facade.Update();
        bus.SwapBuffers();

        facade.Stop();
        var unload = Drain(bus);
        Assert.Single(unload);
        Assert.Equal(ClusterState.Idle, unload[0].TargetState);                // the sequence's first leg …
        ClusterIs(bus, session, ClusterState.Idle);
        var load = Drain(bus);
        var edit = Assert.Single(load);                                        // … and the second: the run's scenario, for editing
        Assert.Equal(ClusterState.OperatingEdit, edit.TargetState);
        Assert.Equal("hill-attack", edit.ScenarioId);
        Assert.Equal(Hrot.UI.Common.RunMode.RunArmed.Live, facade.RunChoice!.Armed);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4097</c> part two (AQ108 D8, D22) — Save in a run, through the REAL session: in a Live run <c>SaveCurrent</c> (what File › Save, Ctrl+S and the toolbar all end in) publishes a
    /// <c>TakeCheckpointIntent</c> and NO <c>ExecuteStorageOpIntent</c> — the scenario is never written; in editing the same call is the ordinary scenario save. The choice installs the intercept on
    /// the session by construction. 🔴 Red-proof: <c>EditorScenarioSession.SaveCurrent</c> without its <c>SaveIntercept</c> line ⇒ the Live row publishes a scenario save.
    /// </summary>
    [Fact]
    public void CE4097_SaveInALiveRun_ThroughTheRealSession_IsACheckpoint_NeverAScenarioWrite()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        var facade = new Hrot.UI.Common.Adapters.ClusterTimeTransportAdapter(bus, () => ViewOf(bus));
        facade.AttachRunChoice(session);
        Assert.NotNull(session.SaveIntercept);                                  // installed by the choice's constructor, not by a host remembering to
        ClusterIs(bus, session, ClusterState.Idle);                             // ⭐ CE-1442 — the run gate is closed until the master's state has reached this node
        session.LoadForLive("hill-attack");                                     // names the scenario (and the load itself is not what is under test)
        bus.SwapBuffers();

        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive, ExerciseId = (Fdp.Core.ExerciseId)(Guid.NewGuid()) });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update(); facade.Update(); bus.SwapBuffers();
        session.SaveCurrent();
        bus.SwapBuffers();
        Assert.Single(bus.ReadManaged<TakeCheckpointIntent>());
        Assert.Empty(bus.ReadManaged<ExecuteStorageOpIntent>());                // the scenario was never written

        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update(); facade.Update(); bus.SwapBuffers();
        session.SaveCurrent();
        bus.SwapBuffers();
        Assert.Empty(bus.ReadManaged<TakeCheckpointIntent>());
        var save = Assert.Single(bus.ReadManaged<ExecuteStorageOpIntent>());    // editing: the ordinary save
        Assert.Equal(StorageOpType.SaveScenario, save.Operation);
        Assert.Equal("hill-attack", save.ScenarioName);
    }

    /// <summary>
    /// ⭐ <c>CE-4097</c> part two (D21) — the session opens a recording AT a moment: <c>OpenRecording(id, atSimSeconds)</c> publishes the ONE replay intent with the sim target (the sim target wins on
    /// either axis), and the one-argument form still opens at the start. 🔴 Red-proof: the two-argument overload dropping <c>simSeconds:</c> ⇒ the target is null.
    /// </summary>
    [Fact]
    public void CE4097_OpenRecording_AtAMoment_PublishesTheReplayIntentWithTheSimTarget()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        var id = Guid.NewGuid();

        session.OpenRecording(id, 42.5);
        var at = Assert.Single(Drain(bus));
        Assert.Equal(ClusterState.OperatingReplay, at.TargetState);
        Assert.Equal(id, at.ExerciseId);
        Assert.Equal(42.5, at.TargetSimSeconds);

        session.OpenRecording(id);
        var start = Assert.Single(Drain(bus));
        Assert.Null(start.TargetSimSeconds);                                    // its start
    }

    /// <summary>
    /// ⭐⭐ CE-1436 (R-3066; AQ108 §2.8a) — the session's cluster state IS the node's <c>ClusterView</c> state (it folds none of its own): the view (fed by its owner, here on another bus) says
    /// OperatingLive while the session's own bus carries a broadcast saying Edit ⇒ <c>CurrentClusterState</c> is Live, and the load sequence reads the same state (a load from Live
    /// unloads to Idle first). With no view at all it reads Idle.
    /// 🔴 Red-proof: re-adding the <c>ClusterStateUpdateEvent</c> drain (and its own state field) to <c>EditorScenarioSession.Update</c> ⇒ the state follows the bus (Edit) and the first row fails.
    /// </summary>
    [Fact]
    public void CE1436_TheSessionsClusterState_IsTheViewsState_NotItsOwnBusFold()
    {
        var nodeBus = new FdpEventBus();
        var view = new Fdp.Toolkit.Orchestration.ClusterView(nodeBus);
        nodeBus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingLive });
        nodeBus.SwapBuffers(); view.Update();

        var ownBus = new FdpEventBus();
        var fileService = new ScenarioFileService(new ScenarioSerializerBuilder("Hrot.Scenario").Build());
        var session = new EditorScenarioSession(fileService, ownBus, () => view, new EntityRepository(),
                                                () => Path.Combine(Path.GetTempPath(), "hrot-scnroot-should-not-be-written"));
        ownBus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit });
        ownBus.SwapBuffers();
        session.Update();

        Assert.Equal(ClusterState.OperatingLive, session.CurrentClusterState);
        session.LoadForLive("b");
        var first = Assert.Single(Drain(ownBus));
        Assert.Equal(ClusterState.Idle, first.TargetState);                    // from Live: the unload first

        var none = new EditorScenarioSession(fileService, new FdpEventBus(), () => null, new EntityRepository(),
                                             () => Path.Combine(Path.GetTempPath(), "hrot-scnroot-should-not-be-written"));
        Assert.Equal(ClusterState.Idle, none.CurrentClusterState);
    }

    /// <summary>
    /// ⭐ <c>CE-6607</c> (ui; tutorial T13) — New from a recipe's save-as, made as the seed's open goes out (cluster still Idle), is NOT published until the cluster
    /// reports that load done (<c>OperatingEdit</c>, the seed as its last load) — then it is, under the new name. 📐 live: published at once, it wrote the new scenario
    /// with no header and no terrain. 🔴 Red-proof (compiles): the save published at once ⇒ a save before the load ⇒ red.
    /// </summary>
    [Fact]
    public void CE6607_NewFromARecipe_SavesTheNewNameOnlyOnceTheSeedIsLoaded()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        ClusterIs(bus, session, ClusterState.Idle);
        session.Door.Open("recipes/scenarios/basic-desert", then: () => session.SaveAs("tutorials/new-one"));
        bus.SwapBuffers();
        Assert.Empty(bus.ReadManaged<ExecuteStorageOpIntent>());                     // the seed is still loading: nothing saved yet
        Assert.Equal("tutorials/new-one", session.LoadedScenarioName);              // … the new name shows at once
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit, LastLoadRequestId = Guid.NewGuid(), LastLoadScenario = "recipes/scenarios/basic-desert" });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        bus.SwapBuffers();
        var save = Assert.Single(bus.ReadManaged<ExecuteStorageOpIntent>());
        Assert.Equal("tutorials/new-one", save.ScenarioName);                       // saved once the seed is in the world, under the new name
        Assert.Equal("tutorials/new-one", session.LoadedScenarioName);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-15022</c> (found walking tutorial T69) — New from a recipe while ANOTHER scenario is open for editing: the load waits for the unload, and so does the save-as — nothing is written from the world still open,
    /// the session keeps the new name when the load goes out and when its broadcast arrives, and the save follows the loaded seed. The seed is even the scenario that was open (the same name must not read as "done").
    /// 🔴 Red-proof (compiles): the waiting load not looked at in <c>SaveAs</c> ⇒ a save before the load, and the name goes back to the recipe.
    /// </summary>
    [Theory]
    [InlineData("tutorials/open-one")]
    [InlineData("recipes/scenarios/basic-desert")]
    public void CE15022_NewFromARecipe_OverAnOpenScenario_KeepsTheNewName_AndSavesOnlyTheSeed(string open)
    {
        const string seed = "recipes/scenarios/basic-desert";
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        void Broadcast(ClusterState state, Guid id, string? scenario)
        {
            bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, LastLoadRequestId = id, LastLoadScenario = scenario });
            bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        }
        var first = Guid.NewGuid();
        Broadcast(ClusterState.OperatingEdit, first, open);
        ((IRunScenarioControl)session).OpenForEdit(seed);
        session.SaveAs("tutorials/new-one");
        session.Update();
        bus.SwapBuffers();
        Assert.Empty(bus.ReadManaged<ExecuteStorageOpIntent>());              // the open scenario's world is not written under the new name
        Broadcast(ClusterState.Idle, first, open);                            // unloaded ⇒ the seed's load goes out
        Assert.Equal("tutorials/new-one", session.LoadedScenarioName);
        bus.SwapBuffers();
        Assert.Empty(bus.ReadManaged<ExecuteStorageOpIntent>());
        Broadcast(ClusterState.OperatingEdit, Guid.NewGuid(), seed);          // the seed is in the world
        Assert.Equal("tutorials/new-one", session.LoadedScenarioName);
        bus.SwapBuffers();
        Assert.Equal("tutorials/new-one", Assert.Single(bus.ReadManaged<ExecuteStorageOpIntent>()).ScenarioName);
    }

    /// <summary>
    /// ⭐ <c>CE-6607</c> (ui; tutorial T13) — New from a recipe: the session opens the SEED, saves AS the new name at once (the open's <c>then</c>), and only THEN hears the
    /// master's broadcast of the seed's load — the rename stands (📐 live: the session was named back to the recipe, so Save would have overwritten it). A later NEW
    /// load still names the session. 🔴 Red-proof (compiles): the rename not remembered ⇒ the broadcast names it back to the seed ⇒ red.
    /// </summary>
    [Fact]
    public void CE6607_ASaveAsBeforeTheLoadsBroadcast_KeepsTheNewName()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        void Broadcast(Guid id, string? scenario)
        {
            bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingEdit, LastLoadRequestId = id, LastLoadScenario = scenario });
            bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        }
        Broadcast(Guid.NewGuid(), "harbour");
        Assert.Equal("harbour", session.LoadedScenarioName);
        session.SaveAs("tutorials/new-one");                                      // New from a recipe: saved AS the new name before the seed's broadcast …
        Broadcast(Guid.NewGuid(), "harbour");                                     // … which arrives now, under the load's own (new) request id
        Assert.Equal("tutorials/new-one", session.LoadedScenarioName);
        Broadcast(Guid.NewGuid(), "hill-attack");                                 // a later load still names the session
        Assert.Equal("hill-attack", session.LoadedScenarioName);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4857</c> — the session's scenario NAME follows the master's broadcast of ANY load (HTTP <c>/scenario/load/live</c> has its own sequence with no <c>beforeLoad</c>; so do the command line, the training flow, another node):
    /// a new request id ⇒ <c>LoadedScenarioName</c> = that scenario (and the history restarts); the SAME request id again ⇒ no change (a Save-As rename stands); a clear ⇒ null and stays null; a later request ⇒ its scenario.
    /// 🔴 Red-proof: drop <c>HearTheClustersLoad()</c> from <c>Update</c> ⇒ the first assert reads null.
    /// </summary>
    [Fact]
    public void CE4857_TheSessionsName_FollowsTheClustersLoadBroadcast_WhoeverSentIt()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        int opened = 0; session.Opened += () => opened++;
        void Broadcast(Guid id, string? scenario)
        {
            bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.LoadingLive, LastLoadRequestId = id, LastLoadScenario = scenario });
            bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        }
        Assert.Null(session.LoadedScenarioName);

        var first = Guid.NewGuid();
        Broadcast(first, "harbour");
        Assert.Equal("harbour", session.LoadedScenarioName);
        Assert.Equal(1, opened);

        session.SaveAs("harbour-copy");                                            // a rename is the session's own act …
        Broadcast(first, "harbour");                                               // … and the SAME request id again does not undo it
        Assert.Equal("harbour-copy", session.LoadedScenarioName);

        session.ClearWorld();
        Assert.Null(session.LoadedScenarioName);
        Broadcast(first, "harbour");
        Assert.Null(session.LoadedScenarioName);                                   // the cleared world stays cleared until a NEW load

        Broadcast(Guid.NewGuid(), "hill-attack");
        Assert.Equal("hill-attack", session.LoadedScenarioName);
        Broadcast(Guid.NewGuid(), null);                                           // a broadcast naming nothing leaves the name
        Assert.Equal("hill-attack", session.LoadedScenarioName);
    }

    /// <summary>
    /// ⭐ <c>CE-4875</c> — a REPLAY names its scenario too: after a review of one run, <c>POST /replay</c> to another recording (no scenario load, so the load broadcast
    /// still names the old one) ⇒ the session's name is the replayed exercise's scenario, from the cluster's inventory; an exercise the inventory has not listed yet
    /// changes nothing until it is listed. 🔴 Red-proof: drop <c>HearTheClustersReplay</c> ⇒ the name stays the reviewed scenario (unreal-ig's report).
    /// </summary>
    [Fact]
    public void CE4875_InAReplay_TheSessionsName_IsTheReplayedExercisesScenario()
    {
        var bus = new FdpEventBus();
        var session = NewSession(bus);
        var reviewed = Guid.NewGuid();
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingReview, LastLoadRequestId = Guid.NewGuid(), LastLoadScenario = "ua-armed-bomber",
                                                         ExerciseId = (Fdp.Core.ExerciseId)(reviewed) });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        Assert.Equal("ua-armed-bomber", session.LoadedScenarioName);

        var other = Guid.NewGuid();
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = ClusterState.OperatingReplay, ExerciseId = (Fdp.Core.ExerciseId)(other) });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        Assert.Equal("ua-armed-bomber", session.LoadedScenarioName);                // not in the inventory yet: unchanged

        bus.PublishManaged(new AssetInventoryUpdateEvent
        {
            LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(other), DateTime.UtcNow, TimeSpan.FromMinutes(3), "uf-alone-under-fire") },
        });
        bus.SwapBuffers(); ViewOf(bus).Update(); session.Update();
        Assert.Equal("uf-alone-under-fire", session.LoadedScenarioName);
    }
}
