using Hrot.Training.Station;
using Fdp.Toolkit.ScenarioRules;
using System;
using System.Linq;
using System.Text.Json;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Runner;
using Hrot.Common;
using Hrot.Editor.Director;
using Hrot.Gameplay;
using Hrot.Training.Contracts;
using Hrot.UI.Common.Panels;
using Moq;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-4726b (docs/designs/training/DESIGN_Training_Data_And_Rules.md §33 FL-1…FL-6) — the station flow in a REAL headless editor: a trainee arrives at station 1 (a check-in while the instructor's scenario is Live, or a log-in and a
/// choice), is spawned through his seat with <c>TraineeOf</c>, runs the scenario <c>tests/tr-flow-nav</c> (a deploy role, a spawn point, a <c>MemberEvaluation {members: trainees, at: self}</c> over <c>macros/test/tr-flow-eval</c>, a trigger
/// that ends the exercise at 25 s), and his verdict — from HIS member root — is recorded through the spool. 🔴 Red-proofs (compile): <c>Flow_InstructorLed_SpawnsOnCheckIn</c> — the check-in ignored; <c>Flow_Ended_RecordsHisVerdict</c> — another
/// member's root recorded (here: the root of any subject but his ⇒ none ⇒ Aborted, not Go).
/// </summary>
[Collection(TheEditorServesSeatsCollection.Name)]
public sealed class TheTrainingFlowTests
{
    private const string Station = "desk-01", Scenario = "tests/tr-flow-nav", PlanId = "flow-test", StepId = "F-1";

    private static EditorSubsystem NewEditor()
    {
        var editor = new EditorSubsystem();
        new SubsystemOrchestrator(new ISubsystem[] { editor }, new RunnerOptions { Headless = true }).Initialize();
        var store = editor.TrainingHost!.Store;
        if (!store.Plan(PlanId).Ok)
        {
            var always = JsonDocument.Parse("""{"always":true}""").RootElement.Clone();
            Assert.True(store.PutPlan(new PlanRecord
            {
                Id = PlanId, Version = 1, Name = "Flow test",
                Parts = new[] { new PlanPart { Id = "p1", Name = "Level 1", Unlock = always, Steps = new[] { new PlanStep { Id = StepId, Run = new PlanRun { Scenario = Scenario }, Unlock = always } } } },
            }, 0).Ok);
        }
        var t = store.Trainee("dev-trainee-1").Value!;
        if (!t.Plans.Contains(PlanId)) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append(PlanId).ToArray() }, t.Version).Ok);
        editor.TimeControllerForTest!.SwitchToContinuous();
        return editor;
    }

    private static void Frames(EditorSubsystem editor, Func<bool> done, string what, Func<string>? state = null, int timeoutMs = 120_000)
    {
        long until = Environment.TickCount64 + timeoutMs;
        while (!done())
        {
            Assert.True(Environment.TickCount64 < until, "timed out: " + what + " " + state?.Invoke());
            editor.Update(0.016f);
            System.Threading.Thread.Sleep(5);
        }
    }

    private static string Where(TrainingFlow f) => $"(flow {f.State}/{f.Mode}, refusal '{f.LastRefusal}')";

    private static void WaitLive(EditorSubsystem editor)
    {
        var view = editor.NodeForTest!.ClusterSlave.View;
        Frames(editor, () => view.State == ClusterState.OperatingLive && editor.NodeForTest!.World.EntityCount > 0, "the scenario is Live");
    }

    private static CheckInInfo CheckIn(EditorSubsystem editor, string requestId, CheckInMode mode)
    {
        var r = editor.TrainingHost!.Service.CheckInAsync(new CheckInRequest(requestId, Station, "DEV-001", null, Array.Empty<string>(), null, mode)).GetAwaiter().GetResult();
        Assert.True(r.Ok, r.Refusal?.Message);
        return r.Value!;
    }

    private static TrainingFlow SelfRun(EditorSubsystem editor)
    {
        var seats = editor.TrainingSeats; seats.Bind(1, Station);
        var flow = seats.FlowOf(1);
        Assert.Null(flow.LogIn("DEV-001", "000000"));
        Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
        Assert.Null(flow.Choose(new StepRef(PlanId, 1, StepId)));
        Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
        Assert.Null(flow.Start());
        Frames(editor, () => flow.State == TrainingFlowState.Running, "running", () => Where(flow));
        return flow;
    }

    private static Entity ManOf(EditorSubsystem editor, TrainingFlow flow)
    {
        Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(flow.ManNetId, out var man));
        return man;
    }

    /// <summary>⭐ §19 T6 / §19a — the scenario path's debrief PREVIEW and the queued choice: once an attempt is judged (here: given up) the flow's <c>Preview</c> fills from the service (asked once, its own polled task), and the port's
    /// <c>CloseAndChoose(step)</c> closes the debrief and — back at Choosing — chooses that step once: the flow ends in Briefing of it (Repeat). A new attempt clears the preview.</summary>
    [Fact(Timeout = 300_000)]
    public void Station_Debrief_HasAPreview_And_CloseAndChoose_Repeats()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            var station = new StationSession(editor.TrainingSeats, 1, () => editor.TrainingHost!.Service);
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Null(flow.Preview);
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Frames(editor, () => flow.Preview is not null, "the preview", () => Where(flow));
            Assert.Same(flow.Preview, station.Preview);
            Assert.NotNull(station.Briefing);   // the step he chose stays for the debrief to name
            Assert.Null(station.CloseAndChoose(StepId));
            Frames(editor, () => { _ = station.Snapshot; return flow.State == TrainingFlowState.Briefing; }, "back in the briefing of the same step", () => Where(flow));
            Assert.Equal(StepId, station.Briefing!.Step.Step);
            Assert.Equal(StationScreenState.Briefing, station.Snapshot!.State);
            Assert.Null(flow.Start());
            Assert.Null(flow.Preview);   // cleared when the next attempt starts
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ §5c U-4 — Watch replay through the editor's time facade (a Moq here): not at the debrief ⇒ <c>CanWatchReplay</c> false with its reason; at the debrief of a RECORDED run <c>WatchReplay(10)</c> reviews from sim second 10
    /// (<c>EnterReviewAtSim</c> — a sim target on either axis, so no axis switch) and the flow stays Debriefing (deaf to the recording); <c>BackToDebrief</c> exits the review. A run with no recording file is refused with that reason and
    /// the facade is never called. (Which branch runs depends on whether this headless editor records — the scenario <c>tr-watch-replay</c> proves the recorded one in a real run.)</summary>
    [Fact(Timeout = 300_000)]
    public void Station_WatchReplay_GoesThroughTheTransport_AndTheFlowStaysAtItsDebrief()
    {
        var editor = NewEditor();
        try
        {
            var transport = new Moq.Mock<Hrot.UI.Common.Facades.ITimeTransportFacade>();
            var mode = Hrot.UI.Common.Facades.TransportMode.Live;
            transport.SetupGet(t => t.Mode).Returns(() => mode);
            var flow = SelfRun(editor);
            var station = new StationSession(editor.TrainingSeats, 1, () => editor.TrainingHost!.Service, null, () => transport.Object);
            Assert.False(station.CanWatchReplay); Assert.Equal("the run is not at its debrief", station.WatchReplayReason);   // running, not debriefing
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.False(station.InReview);
            if (flow.RecordingFile is null)
            {
                Assert.Equal("this run was not recorded", station.WatchReplayReason);
                Assert.Equal("this run was not recorded", station.WatchReplay(10));
                transport.Verify(t => t.EnterReviewAtSim(It.IsAny<double>()), Moq.Times.Never());
            }
            else
            {
                Assert.True(station.CanWatchReplay);
                Assert.Null(station.WatchReplay(10));
                transport.Verify(t => t.EnterReviewAtSim(10), Moq.Times.Once());
                mode = Hrot.UI.Common.Facades.TransportMode.Review;
                Assert.True(station.InReview); Assert.False(station.CanWatchReplay); Assert.Equal("already reviewing", station.WatchReplayReason);
                for (int i = 0; i < 20; i++) editor.Update(0.016f);
                Assert.Equal(TrainingFlowState.Debriefing, flow.State);
                Assert.Null(station.BackToDebrief());
                transport.Verify(t => t.ExitReview(), Moq.Times.Once());
            }
            Assert.Equal(StepRunStart(flow), station.RunStartSim);
        }
        finally { editor.Shutdown(); }
    }

    private static double? StepRunStart(TrainingFlow f) => f.RunStartSim;

    private sealed class FakeController : Hrot.UI.Common.Panels.IDebriefController
    {
        public int Begins; public Hrot.UI.Common.Panels.DebriefRun? Run;
        public string Kind => "fake"; public bool ShowsHits => true;
        public void Begin(Hrot.UI.Common.Panels.DebriefRun run) { Begins++; Run = run; }
        public void Draw(System.Numerics.Vector2 size) { }
        public double? TakeReplay() => null;
        public Hrot.UI.Common.Panels.DebriefSummary Summary() => Hrot.UI.Common.Panels.DebriefSummary.None;
    }

    /// <summary>⭐ U-2 (§5e) — the adapter OWNS the debrief controller: made and begun ONCE when the flow enters Debriefing (with the run's start, the world and his man as the flow knows him), the SAME instance through a review
    /// (WatchReplay / BackToDebrief), and dropped once the debrief closes. Null before the debrief. 🔴 Red-proof (compiles): the controller dropped when a review starts (the state leaving Debriefing in <c>Observe</c>) ⇒ the "same instance" row goes red.</summary>
    [Fact(Timeout = 300_000)]
    public void Station_DebriefController_IsBegunOnce_KeptThroughTheReview_AndDroppedOnClose()
    {
        var editor = NewEditor();
        try
        {
            var transport = new Moq.Mock<Hrot.UI.Common.Facades.ITimeTransportFacade>();
            var mode = Hrot.UI.Common.Facades.TransportMode.Live;
            transport.SetupGet(t => t.Mode).Returns(() => mode);
            var fake = new FakeController();
            var flow = SelfRun(editor);
            var station = new StationSession(editor.TrainingSeats, 1, () => editor.TrainingHost!.Service, null, () => transport.Object,
                () => editor.NodeForTest!.World, new Hrot.UI.Common.Panels.DebriefControllers(() => fake));
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Null(station.Debrief);                                       // running: no debrief yet
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            var c = station.Debrief;
            Assert.Same(fake, c);                                               // begun on entering Debriefing
            Assert.Equal(1, fake.Begins);
            Assert.Equal(flow.RunStartSim, fake.Run!.RunStartSim);              // the run's start
            Assert.NotNull(fake.Run.World);
            if (flow.RecordingFile is not null)
            {
                Assert.Null(station.WatchReplay(10));
                mode = Hrot.UI.Common.Facades.TransportMode.Review;
                for (int i = 0; i < 20; i++) editor.Update(0.016f);
                Assert.Same(c, station.Debrief);                                // the review does not lose it
                Assert.Null(station.BackToDebrief());
                mode = Hrot.UI.Common.Facades.TransportMode.Live;
                for (int i = 0; i < 5; i++) editor.Update(0.016f);
            }
            Assert.Same(c, station.Debrief); Assert.Equal(1, fake.Begins);      // back at the debrief: the same controller, not begun again
            Assert.Null(station.CloseDebrief());
            Frames(editor, () => { _ = station.Snapshot; return flow.State is TrainingFlowState.Choosing or TrainingFlowState.Idle; }, "the debrief closed", () => Where(flow));
            Assert.Null(station.Debrief);                                       // dropped
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ U-2 — the silent-default rule: the port the EDITOR builds for seat 1 is handed the world and the debrief controllers (a station built without them draws the old body for ever): at the debrief of a run its <c>Debrief</c> is a controller
    /// of the registry (the generic one: a navigation scenario names no marksmanship kind).</summary>
    [Fact(Timeout = 300_000)]
    public void Station_TheEditorsPort_IsGivenTheWorldAndTheDebriefControllers()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            var station = editor.TrainingStationForTest!;
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Equal("generic", station.Debrief?.Kind);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ §19a (SS-1…SS-6) — the station screens' PORT over seat 1's flow: <c>StationSession</c> maps Idle, its <c>LogIn</c> reaches the flow (the flow leaves Idle for Choosing), and entering Choosing starts the one read of the service (areas arrive). It never makes a seat.</summary>
    [Fact(Timeout = 300_000)]
    public void Station_Port_MapsIdle_And_LogInReachesTheFlow()
    {
        var editor = NewEditor();
        try
        {
            var seats = editor.TrainingSeats;
            var station = new StationSession(seats, 1, () => editor.TrainingHost!.Service);
            Assert.Null(station.Snapshot);   // no flow yet ⇒ nothing (and no seat made by asking)
            Assert.Equal(0, seats.Count);
            seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Equal(StationScreenState.Idle, station.Snapshot!.State);
            Assert.Equal(TrainingStationMode.None, station.Snapshot!.Mode);
            Assert.Null(station.Areas);
            Assert.Null(station.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Equal(StationScreenState.Choosing, station.Snapshot!.State);
            Assert.Equal(TrainingStationMode.Self, station.Snapshot!.Mode);
            Frames(editor, () => station.Areas is not null, "the areas read", () => Where(flow));
            // T3: ShowArea reads THAT area's offer (replacing the first area's)
            var areas = station.Areas!;
            if (areas.Length > 0)
            {
                string area = areas[^1].Area;
                station.ShowArea(area);
                Frames(editor, () => station.OfferArea == area && station.Offer is not null, "the offer of " + area, () => Where(flow));
            }
            Assert.Null(station.LogOut());
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "logged out", () => Where(flow));
            Assert.Equal(StationScreenState.Idle, station.Snapshot!.State);
            Assert.Null(station.Areas);   // the next trainee never sees his data
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-4814 ST-6 (§19a.5) — the port's <c>CloseStation</c>: accepted at Idle (posted to the sim thread when staged, then seat 1's flow and seat are gone and <c>Snapshot</c> is null ⇒ the screens stop drawing); nothing to close ⇒ accepted; closable while logged in (only a run refuses); a port that does not override it refuses.</summary>
    [Fact(Timeout = 300_000)]
    public void Station_Port_CloseStation_ClosesSeat1_WhenIdle()
    {
        var editor = NewEditor();
        try
        {
            var seats = editor.TrainingSeats;
            var posted = new System.Collections.Generic.List<(string Label, Action Run)>();
            var station = new StationSession(seats, 1, () => editor.TrainingHost!.Service, (label, run) => posted.Add((label, run)));
            Assert.Null(station.CloseStation());                 // nothing to close ⇒ accepted, nothing posted
            Assert.Empty(posted);
            seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Equal(StationScreenState.Idle, station.Snapshot!.State);
            Assert.Null(station.CloseStation());                 // Idle ⇒ accepted — posted to the sim thread, not yet run
            Assert.Single(posted); Assert.Equal("training station: close", posted[0].Label);
            Assert.NotNull(seats.ExistingFlow(1));
            posted[0].Run();                                     // the sim thread runs it
            Assert.Null(seats.ExistingFlow(1)); Assert.Null(seats.Existing(1)); Assert.Equal(0, seats.Count);
            Assert.Null(station.Snapshot);                       // the screens' Visible turns false ⇒ the Start surface shows

            // direct (unstaged) host: closes at once; a logged-in station (Choosing) may be closed too — only a run refuses
            var direct = new StationSession(seats, 1, () => editor.TrainingHost!.Service);
            seats.Bind(1, Station); flow = seats.FlowOf(1);
            Assert.Null(direct.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(direct.CloseStation());
            Assert.Null(seats.ExistingFlow(1));
            // a default port (no override) refuses
            Assert.NotNull(((ITrainingStation)new DefaultPort()).CloseStation());
        }
        finally { editor.Shutdown(); }
    }

    private sealed class DefaultPort : ITrainingStation
    {
        public TrainingFlowView? Snapshot => null; public AreaOverview[]? Areas => null; public Offer? Offer => null; public string? OfferArea => null; public ProgressHistory? History => null; public string? HistoryArea => null;
        public void ShowHistory(string area) { } public void ShowArea(string area) { } public Briefing? Briefing => null; public ProgressSnapshot? Progress => null;
        public string? LogIn(string militaryId, string pin) => null; public string? LogOut() => null; public string? Choose(string stepId) => null; public string? Back() => null; public string? Start() => null;
        public string? GiveUp() => null; public string? CloseDebrief() => null; public AttemptPreview? Preview => null; public string? CloseAndChoose(string stepId) => null;
        public bool CanWatchReplay => false; public string? WatchReplayReason => null; public bool InReview => false; public string? WatchReplay(double at) => null; public string? BackToDebrief() => null; public double? RunStartSim => null;
    }

    /// <summary>FL-2 / FL-3 (instructor-led) — the scenario is Live, a check-in for station 1 arrives ⇒ the flow spawns him: <c>TraineeOf</c>, possessed by station 1's seat, an attempt started under the load's run.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_InstructorLed_SpawnsOnCheckIn()
    {
        var editor = NewEditor();
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            editor.OrchestrationBusForTest!.PublishManaged(ScenarioLoadSequence.LiveLoadIntent(Scenario, startPaused: false));
            WaitLive(editor);
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle");
            var ci = CheckIn(editor, "req-flow-il", CheckInMode.InstructorLed);
            Frames(editor, () => flow.State == TrainingFlowState.Running, "spawned and running", () => Where(flow));
            Assert.Equal(TrainingFlowMode.InstructorLed, flow.Mode);
            var man = ManOf(editor, flow);
            Assert.Equal(ci.CheckIn, world.GetComponentRO<TraineeOf>(man).CheckIn.ToString());
            Assert.Equal("dev-trainee-1", world.GetComponentRO<TraineeOf>(man).TraineeKey.ToString());
            Assert.Equal(seats.StationOf(1).Value, PossessionSystem.HolderOf(world, man));
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Equal("scn-" + ((Guid)node.ClusterSlave.View.ExerciseId).ToString("D"), flow.RunId);
            Assert.Matches(@"^att-desk-01-\d{12}-0001$", flow.AttemptId);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ CE-4775 (DESIGN_Scenario_Regression §17 HC-3) — a SCENARIO check-in that arrives once the exercise has ENDED is refused by the flow: not spawned (no debrief of
    /// nothing), <c>LastRefusalCode</c> = <c>ExerciseEnded</c> with the sentence, and the check-in is checked out. 🔴 Red-proof: the phase test in <c>OnWait</c> removed ⇒
    /// the flow spawns him (Running) ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void CheckIn_AfterTheExerciseEnded_IsRefused()
    {
        var editor = NewEditor();
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            editor.OrchestrationBusForTest!.PublishManaged(ScenarioLoadSequence.LiveLoadIntent("tests/tr-checkin-after-end", startPaused: false));
            WaitLive(editor);
            Frames(editor, () => ExerciseResult.PhaseOf(world) == ExercisePhase.Ended, "the exercise ended (the trigger, 0.5 s)", () => Where(flow));
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle");
            var ci = CheckIn(editor, "req-flow-after-end", CheckInMode.InstructorLed);
            Frames(editor, () => flow.LastRefusalCode == nameof(RefusalCode.ExerciseEnded), "the flow refused the check-in", () => Where(flow));
            Assert.Equal("the exercise has ended", flow.LastRefusal);
            for (int i = 0; i < 120; i++) editor.Update(0.016f);   // a spawn would have begun by now
            Assert.Equal(TrainingFlowState.Idle, flow.State);
            Assert.False(world.Query().With<TraineeOf>().Build().GetEnumerator().MoveNext(), "no man was spawned for the check-in");
            var again = editor.TrainingHost!.Service.CheckOutAsync(ci.CheckIn, "again").GetAwaiter().GetResult();
            Assert.True(!again.Ok && again.Refusal!.Code == RefusalCode.CheckedOut, "the check-in was already checked out: " + (again.Ok ? "accepted" : again.Refusal!.Code.ToString()));
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ CE-4726c (§34 FC-4) — the check-in's replicas reach the deploy request as devices: <c>TkbType = DeviceType</c>, <c>Replica = id</c>, <c>ParamsJson</c> = the check-in's params, the type's default seat.
    /// Proven on the wire (the pure mapping) AND on the world: an instructor-led check-in with replica <c>B-V01</c> ⇒ a device entity <c>ReplicaOf B-V01</c> exists once he is spawned.
    /// 🔴 Red-proof (compile): <c>RequestTraining</c> called without the devices ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_PassesTheReplicasAsDevices()
    {
        var info = new CheckInInfo("r", "ci", "s", Station, new TraineeInfo("k", "DEV-001", "A B", "U"), new[]
        {
            new ReplicaInfo("B-V01", "binoculars", 641, null, null, JsonDocument.Parse("""{"zoom":8}""").RootElement.Clone(), true),
            new ReplicaInfo("RF-V01", "rangefinder", 640, null, null, null, true),
            new ReplicaInfo("R-V01", "rifle", 649, null, null, null, true, Weapon: 625),   // ⭐ CE-3510 (RW-3) — a replica standing for a weapon
        }, null, CheckInMode.InstructorLed, "ready", DateTime.UtcNow);
        var devices = TrainingFlow.DevicesOf(info)!;
        Assert.Equal(3, devices.Count);
        Assert.Equal((649L, 625L, 0L), (devices[2].TkbType, devices[2].WeaponTkbType, devices[0].WeaponTkbType));   // ⭐ CE-3510 — the weapon rides the device's entry
        Assert.Equal((641L, "B-V01", """{"zoom":8}""", (sbyte)-1), (devices[0].TkbType, devices[0].Replica, devices[0].ParamsJson, devices[0].Seat));
        Assert.Equal((640L, "RF-V01", "", (sbyte)-1), (devices[1].TkbType, devices[1].Replica, devices[1].ParamsJson, devices[1].Seat));
        Assert.Null(TrainingFlow.DevicesOf(null));

        var editor = NewEditor();
        try
        {
            var node = editor.NodeForTest!; var world = node.World;
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            editor.OrchestrationBusForTest!.PublishManaged(ScenarioLoadSequence.LiveLoadIntent(Scenario, startPaused: false));
            WaitLive(editor);
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle");
            var r = editor.TrainingHost!.Service.CheckInAsync(new CheckInRequest("req-flow-dev", Station, "DEV-001", null, new[] { "B-V01" }, null, CheckInMode.InstructorLed)).GetAwaiter().GetResult();
            Assert.True(r.Ok, r.Refusal?.Message);
            Frames(editor, () => flow.State == TrainingFlowState.Running, "spawned and running", () => Where(flow));
            Frames(editor, () => HasDevice(world, "B-V01"), "the replica's device exists", () => Where(flow));
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ trainee §19a.3 RP-2 / RP-3 — a SELF check-in's answer gives the deploy server its devices through the ONE <c>DevicesOf</c> (R-V01 ⇒ one wire: rifle device 649, weapon 625); the flow's self check-in carries the ids ticked at log-in, a SECOND Start
    /// in the same session carries them again, and a log-out forgets them. 🔴 Red-proof: the self check-in sent with <c>Array.Empty</c> ⇒ the man has no R-V01 device.
    /// </summary>
    [Fact(Timeout = 400_000)]
    public void Flow_SelfRun_CarriesTheTickedReplicas_ThroughBothStarts_AndLogOutForgetsThem()
    {
        var self = new CheckInInfo("r", "ci", "s", Station, new TraineeInfo("k", "DEV-001", "A B", "U"), new[] { new ReplicaInfo("R-V01", "rifle", 649, null, null, null, true, Weapon: 625) }, null, CheckInMode.SelfTraining, "ready", DateTime.UtcNow);
        var wires = TrainingFlow.DevicesOf(self)!;
        Assert.Equal((1, 649L, 625L, "R-V01"), (wires.Count, wires[0].TkbType, wires[0].WeaponTkbType, wires[0].Replica));

        var editor = NewEditor();
        try
        {
            // the step: M-2 (an UNARMED trainee role — the rifle replica's weapon needs an unarmed kit to be carried by; tr-flow-nav's role has none)
            var store = editor.TrainingHost!.Store;
            if (!store.Plan("flow-test-mk").Ok)
            {
                var always = JsonDocument.Parse("{\"always\":true}").RootElement.Clone();
                Assert.True(store.PutPlan(new PlanRecord { Id = "flow-test-mk", Version = 1, Name = "Flow test M-2", Parts = new[] { new PlanPart { Id = "p1", Name = "Level 1", Unlock = always, Steps = new[] { new PlanStep { Id = "MK-2", Run = new PlanRun { Scenario = "training/marksmanship/mk-kd-100" }, Unlock = always } } } } }, 0).Ok);
            }
            var tr = store.Trainee("dev-trainee-1").Value!;
            if (!tr.Plans.Contains("flow-test-mk")) Assert.True(store.PutTrainee(tr with { Plans = tr.Plans.Append("flow-test-mk").ToArray() }, tr.Version).Ok);
            var world = editor.NodeForTest!.World;
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            var station = new StationSession(seats, 1, () => editor.TrainingHost!.Service);
            // the adapter's rack: the station's catalogue rows (active ones), named and kinded; the first picked replica is the T4 weapon
            Assert.Contains(station.Rack!, r => r is { Id: "R-V01", Kind: "rifle", Name: "Rifle (virtual)" });
            Assert.Equal(station.Rack!.Length, station.Rack!.Select(r => r.Id).Distinct().Count());
            Assert.Null(station.Weapon);
            Assert.Null(flow.LogIn("DEV-001", "000000", new[] { "R-V01" }));
            Assert.Equal(new[] { "R-V01" }, flow.PickedReplicas);
            Assert.Equal("R-V01", station.Weapon!.Id);
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(flow.Choose(new StepRef("flow-test-mk", 1, "MK-2")));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.Running, "running", () => Where(flow));
            Frames(editor, () => HasDevice(world, "R-V01"), "the picked replica's device exists", () => Where(flow));
            // a second Start in the SAME session carries them again
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "back at the steps", () => Where(flow));
            Assert.Equal(new[] { "R-V01" }, flow.PickedReplicas);
            Assert.Null(flow.Choose(new StepRef("flow-test-mk", 1, "MK-2")));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the second briefing", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.Running, "running again", () => Where(flow));
            Frames(editor, () => HasDevice(world, "R-V01"), "the replica's device exists again", () => Where(flow));
            // log-out forgets them
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing 2", () => Where(flow));
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "back at the steps 2", () => Where(flow));
            Assert.Null(flow.LogOut());
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "logged out", () => Where(flow));
            Assert.Empty(flow.PickedReplicas);
            Assert.Null(station.Weapon);
        }
        finally { editor.Shutdown(); }
    }

    private static void EnsurePlan(EditorSubsystem editor, string id, bool guided, params (string Step, string Unlock)[] steps)
    {
        var store = editor.TrainingHost!.Store;
        if (!store.Plan(id).Ok)
            Assert.True(store.PutPlan(new PlanRecord
            {
                Id = id, Version = 1, Name = id, Guided = guided,
                Parts = new[] { new PlanPart { Id = "p1", Name = "Part", Unlock = JsonDocument.Parse("""{"always":true}""").RootElement.Clone(), Steps = steps.Select(st => new PlanStep
                    { Id = st.Step, Run = new PlanRun { Scenario = Scenario }, Unlock = JsonDocument.Parse(st.Unlock).RootElement.Clone() }).ToArray() } },
            }, 0).Ok);
        var t = store.Trainee("dev-trainee-1").Value!;
        if (!t.Plans.Contains(id)) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append(id).ToArray() }, t.Version).Ok);
    }

    /// <summary>
    /// ⭐ CE-4727 MR-3 (R-4) — a GUIDED plan offers only its first recommendation: choosing any other step is refused <c>Guided</c> and the sentence names the recommended one;
    /// choosing the recommended one opens its briefing. 🔴 Red-proof: <c>Choose</c> not asking the offer ⇒ G-2 is accepted ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Guided_RefusesAnyStepButTheFirstRecommendation()
    {
        var editor = NewEditor();
        try
        {
            EnsurePlan(editor, "flow-guided", guided: true, ("G-1", """{"always":true}"""), ("G-2", """{"always":true}"""));
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));

            Assert.Null(flow.Choose("G-2"));                                                  // asked …
            Frames(editor, () => flow.LastRefusalCode == nameof(RefusalCode.Guided), "refused as guided", () => Where(flow));
            Assert.Equal(TrainingFlowState.Choosing, flow.State);                              // … and refused: no briefing
            Assert.Contains("G-1", flow.LastRefusal);                                          // the sentence names the recommended step

            Assert.Null(flow.Choose("G-1"));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the recommended step is briefed", () => Where(flow));
            Assert.Equal("G-1", flow.Step!.Step);
            Assert.Equal("", flow.LastRefusal);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-4727 — a step the rules keep closed is briefed with its reason, and Start is refused with the offer's CODE and sentence (the cue's <c>flow(n).refusal.code</c> / <c>.reason</c>).</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_ClosedStep_StartIsRefusedWithItsCodeAndReason()
    {
        var editor = NewEditor();
        try
        {
            EnsurePlan(editor, "flow-locked", guided: false, ("L-1", """{"released":true}"""));
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(flow.Choose("L-1"));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            string? why = flow.Start();
            Assert.False(string.IsNullOrEmpty(why));
            Assert.Equal(why, flow.LastRefusal);
            Assert.Equal(nameof(RefusalCode.StepLocked), flow.LastRefusalCode);
            Assert.Equal(TrainingFlowState.Briefing, flow.State);                              // nothing loads
        }
        finally { editor.Shutdown(); }
    }

    private static bool HasDevice(EntityRepository world, string replica)
    {
        if (!world.IsComponentTypeRegistered<Fdp.Toolkit.Behavior.Devices.ReplicaOf>()) return false;
        foreach (var e in world.Query().With<Fdp.Toolkit.Behavior.Devices.ReplicaOf>().Build())
            if (world.GetComponentRO<Fdp.Toolkit.Behavior.Devices.ReplicaOf>(e).ReplicaId.ToString() == replica) return true;
        return false;
    }

    /// <summary>FL-1 (self) — log in as dev-trainee-1, choose a step whose scenario carries a Training block, start ⇒ the scenario is loaded Live, he is spawned, the attempt is started.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Self_LoginChooseStartRun()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            Assert.Equal(TrainingFlowMode.Self, flow.Mode);
            var man = ManOf(editor, flow);
            Assert.Equal("dev-trainee-1", editor.NodeForTest!.World.GetComponentRO<TraineeOf>(man).TraineeKey.ToString());
            Assert.Equal(editor.TrainingSeats.StationOf(1).Value, PossessionSystem.HolderOf(editor.NodeForTest.World, man));
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>FL-3 — the run id is <c>scn-&lt;the load's ExerciseId&gt;</c> (no ScenarioSession counter exists), and a second run has another.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_RunId_IsTheLoadsExercise()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            var view = editor.NodeForTest!.ClusterSlave.View;
            string first = "scn-" + ((Guid)view.ExerciseId).ToString("D");
            Assert.Equal(first, flow.RunId);
            Assert.NotEqual(Guid.Empty, (Guid)view.ExerciseId);
            Frames(editor, () => flow.AttemptStarted, "the attempt started");
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "unloaded", () => Where(flow));
            Assert.Null(flow.Choose(new StepRef(PlanId, 1, StepId)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing");
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.Running, "running again", () => Where(flow));
            Assert.Equal("scn-" + ((Guid)view.ExerciseId).ToString("D"), flow.RunId);
            Assert.NotEqual(first, flow.RunId);
            Assert.Matches(@"^att-desk-01-\d{12}-0002$", flow.AttemptId);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>FL-4 — giving up records Aborted "gave up" through the spool, and (self-training) the world is unloaded.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_GiveUp_RecordsAborted()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            string id = flow.AttemptId!;
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Equal(Outcome.Aborted, flow.Verdict!.Outcome);
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "saved and unloaded", () => Where(flow));
            var rec = editor.TrainingHost!.Store.Attempts("dev-trainee-1").Value!.Single(a => a.Id == id);
            Assert.Equal(Outcome.Aborted, rec.Outcome);
            Assert.Equal("gave up", rec.EndReason);
            Assert.True(flow.Verdict.Recorded);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>FL-4 — the exercise ends (the scenario's trigger, 25 s): the verdict comes from HIS member root and its indicator objectives — Go, the indicator <c>reach</c> Achieved — and is recorded.
    /// 🔴 Red-proof: another member's root ⇒ none ⇒ Aborted ⇒ red.</summary>
    [Fact(Timeout = 400_000)]
    public void Flow_Ended_RecordsHisVerdict()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "the exercise ended", () => Where(flow), timeoutMs: 300_000);
            Assert.True(flow.Verdict!.Outcome == Outcome.Go, $"verdict {flow.Verdict.Outcome} '{flow.Verdict.EndReason}'");
            string id = flow.AttemptId!;
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "saved and unloaded", () => Where(flow));
            var rec = editor.TrainingHost!.Store.Attempts("dev-trainee-1").Value!.Single(a => a.Id == id);
            Assert.True(rec.Outcome == Outcome.Go, $"recorded {rec.Outcome} '{rec.EndReason}'; note '{flow.Verdict?.SaveNote}' recorded={flow.Verdict?.Recorded}");
            Assert.Equal(VerdictSource.MemberRoot, rec.VerdictSource);
            var reach = Assert.Single(rec.Indicators);
            Assert.Equal(("reach", "navigation.route", "Achieved"), (reach.Id, reach.Skill, reach.State));
            Assert.Equal(1.0, reach.Score, 3);
            Assert.StartsWith("scn-", rec.Run is ScenarioRunStamp s ? s.RunId : "");
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>The hot-path rule — a waiting flow (Idle, its check-in poll pending) allocates 0 B over 300 ticks.</summary>
    [Fact(Timeout = 120_000)]
    public void Flow_ZeroAllocationWhileWaiting()
    {
        var editor = NewEditor();
        try
        {
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            for (int i = 0; i < 60; i++) { editor.Update(0.016f); System.Threading.Thread.Sleep(2); }   // the poll is started, the buffers warm
            Assert.Equal(TrainingFlowState.Idle, flow.State);
            for (int i = 0; i < 50; i++) flow.Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) flow.Tick();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        finally { editor.Shutdown(); }
    }

    // ═══════════════ ⭐ CE-4776 (§43 OS-3 / OS-5 / OS-6) — the EPISODE path: a check-in at a SITE, one attempt per member instance ═══════════════

    private const string SiteHost = "tests/tr-episode-site-two-courses", SiteCourse = "test/tr-episode-site-course", EpisodePlan = "ep-site-flow", EpisodeStep = "E-1";

    /// <summary>The trainee follows a plan whose only step is the site course as an EPISODE (<c>run.episode</c>), open at once.</summary>
    private static void EnsureEpisodePlan(EditorSubsystem editor)
    {
        var store = editor.TrainingHost!.Store;
        if (!store.Plan(EpisodePlan).Ok)
        {
            var always = JsonDocument.Parse("""{"always":true}""").RootElement.Clone();
            Assert.True(store.PutPlan(new PlanRecord
            {
                Id = EpisodePlan, Version = 1, Name = "Site courses",
                Parts = new[] { new PlanPart { Id = "p1", Name = "Level 1", Unlock = always, Steps = new[] { new PlanStep { Id = EpisodeStep, Run = new PlanRun { Episode = SiteCourse, Host = SiteHost }, Unlock = always } } } },
            }, 0).Ok);
        }
        var t = store.Trainee("dev-trainee-1").Value!;
        if (!t.Plans.Contains(EpisodePlan)) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append(EpisodePlan).ToArray() }, t.Version).Ok);
    }

    /// <summary>The site host is Live and DEV-001 is checked in: the flow stands his man at the site's spawn point and waits there.</summary>
    private static (TrainingFlow Flow, CheckInInfo CheckIn) OnTheSite(EditorSubsystem editor)
    {
        var flow = SiteFlow(editor, SiteHost);
        return (flow, CheckInToTheSite(editor, flow));
    }

    /// <summary>The site host is Live, the flow Idle — nobody checked in yet.</summary>
    private static TrainingFlow SiteFlow(EditorSubsystem editor, string host)
    {
        EnsureEpisodePlan(editor);
        var seats = editor.TrainingSeats; seats.Bind(1, Station);
        var flow = seats.FlowOf(1);
        editor.OrchestrationBusForTest!.PublishManaged(ScenarioLoadSequence.LiveLoadIntent(host, startPaused: false));
        WaitLive(editor);
        Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle");
        return flow;
    }

    private static CheckInInfo CheckInToTheSite(EditorSubsystem editor, TrainingFlow flow)
    {
        var ci = CheckIn(editor, "req-site-" + Guid.NewGuid().ToString("N"), CheckInMode.InstructorLed);
        Frames(editor, () => flow.State == TrainingFlowState.OnSite, "on the site", () => Where(flow));
        return ci;
    }

    private const string LateHost = "tests/tr-episode-late-join", LateCourse = "test/tr-episode-late-course", EndedCourse = "test/tr-episode-ended-course";

    /// <summary>A plan whose steps run the two late-join courses as episodes (an episode with no plan step is "free": nothing is kept).</summary>
    private static void EnsureLatePlan(EditorSubsystem editor)
    {
        var store = editor.TrainingHost!.Store;
        const string id = "ep-late-flow";
        if (!store.Plan(id).Ok)
        {
            var always = JsonDocument.Parse("""{"always":true}""").RootElement.Clone();
            PlanStep St(string sid, string course) => new() { Id = sid, Run = new PlanRun { Episode = course, Host = LateHost }, Unlock = always };
            Assert.True(store.PutPlan(new PlanRecord { Id = id, Version = 1, Name = "Late joiner", Parts = new[] { new PlanPart { Id = "p1", Name = "Level 1", Unlock = always, Steps = new[] { St("L-1", LateCourse), St("L-2", EndedCourse) } } } }, 0).Ok);
        }
        var t = store.Trainee("dev-trainee-1").Value!;
        if (!t.Plans.Contains(id)) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append(id).ToArray() }, t.Version).Ok);
    }

    private static string Dbg(TrainingFlow f)
    {
        var l = (System.Collections.IEnumerable)f.GetType().GetField("_episodes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(f)!;
        var sb = new System.Text.StringBuilder();
        foreach (var e in l) { var t = e.GetType(); foreach (var n in new[] { "Step", "StartAsked", "Started", "Draft", "JoinedAt", "SimStart" }) sb.Append(n + "=" + (t.GetField(n)?.GetValue(e) ?? t.GetProperty(n)?.GetValue(e)) + " "); }
        return sb.ToString();
    }

    private static Guid StartCourseOf(EditorSubsystem editor, string course)
    {
        var id = Guid.NewGuid();
        var master = new Hrot.Presentation.DebugApi.OrchestrationBusMasterControl(() => editor.OrchestrationBusForTest);
        master.ManageEpisode(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(new EpisodeId(id), null, course, "@Lane1", null, true) });
        return id;
    }

    private static double SimNow(EditorSubsystem editor) => Hrot.AI.Behaviors.Brains.Objectives.ObjectiveHost.Now(editor.NodeForTest!.World);

    /// <summary>The course runs with NOBODY on the site; he checks in once <paramref name="afterCourseSeconds"/> of course time have passed; the course is stopped at the end.</summary>
    private static (AttemptRecord Attempt, Guid Episode) JoinCourseLate(EditorSubsystem editor, string course, double afterCourseSeconds)
    {
        EnsureLatePlan(editor);
        var flow = SiteFlow(editor, LateHost);
        var id = StartCourseOf(editor, course);
        double t0 = SimNow(editor);
        Frames(editor, () => SimNow(editor) - t0 >= afterCourseSeconds, "the course runs without him", () => Where(flow), timeoutMs: 120_000);
        var ci = CheckInToTheSite(editor, flow);
        Frames(editor, () => flow.Episodes.Count > 0 && flow.Episodes[^1].AttemptId.Length > 0 && flow.Episodes[^1].Phase == "Running", "his late attempt", () => Where(flow));
        Frames(editor, () => editor.TrainingHost!.Core.PhaseOf(ci.CheckIn) == Hrot.Training.CheckInPhase.Playing, "started at the service", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Course + "/" + e.Phase)) + " " + flow.LastRefusalCode + " phase " + editor.TrainingHost!.Core.PhaseOf(ci.CheckIn));
        double joined = SimNow(editor);   // his steps begin on their own ticks: the course runs a little with him before it is stopped (a stop within a tick of the join closes a composite that has not yet seen its children)
        Frames(editor, () => SimNow(editor) - joined >= 2d, "his steps have begun", () => Where(flow));
        StopCourse(editor, id);
        Frames(editor, () => flow.Episodes.Count > 0 && flow.Episodes[^1].Phase == "Done" && Attempts(editor, id).Length == 1, "judged and recorded", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)) + $" want {RunIds.Episode(id)} have [" + string.Join(";", editor.TrainingHost!.Store.Attempts("dev-trainee-1").Value!.Select(a => a.Run.RunId)) + "] " + flow.LastRefusal, timeoutMs: 60_000);
        return (Attempts(editor, id).Single(), id);
    }

    /// <summary>
    /// ⭐ CE-4744 B-7 (L-2/L-3) — he joins course time ~8 s in, after step 1's 4 s deadline: his attempt carries JoinedAtSimTime, step 1 is NotObserved (never failed), steps 2 and 3 are judged ⇒ the attempt is not a NO-GO.
    /// 🔴 Red-proof: the flow not stamping JoinedAt ⇒ null ⇒ red; BeginsAfterItsDeadline off ⇒ step 1 Failed ⇒ red.
    /// </summary>
    [Fact(Timeout = 400_000)]
    public void Flow_LateJoin_RecordsJoinedAt_AndNotObserved()
    {
        var editor = NewEditor();
        try
        {
            var (a, _) = JoinCourseLate(editor, LateCourse, 8d);
            Assert.NotNull(a.JoinedAtSimTime);
            Assert.True(a.JoinedAtSimTime > 0d);
            Assert.NotEqual(Outcome.Aborted, a.Outcome);
            Assert.True(a.Indicators.Count(i => i.State == "NotObserved") == 1, $"{a.Outcome} '{a.EndReason}' joined {a.JoinedAtSimTime}: " + string.Join(";", a.Indicators.Select(i => i.Id + "=" + i.State)));   // step 1: it ended before he joined
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ CE-4744 B-7 (L-4) — he joins after the LAST step ended (every step's deadline passed): every step is NotObserved ⇒ his attempt is Aborted "joined after the last step", never a NO-GO.
    /// 🔴 Red-proof: the L-4 branch of BuildEpisodeDraft removed ⇒ the root's verdict is read as a plain outcome ⇒ red.
    /// </summary>
    [Fact(Timeout = 400_000)]
    public void Flow_JoinAfterLastStep_Aborted()
    {
        var editor = NewEditor();
        try
        {
            var (a, _) = JoinCourseLate(editor, EndedCourse, 9d);
            Assert.True(a.Outcome == Outcome.Aborted, $"{a.Outcome} '{a.EndReason}' joined {a.JoinedAtSimTime}: " + string.Join(";", a.Indicators.Select(i => i.Id + "=" + i.State)));
            Assert.Contains("joined after the last step", a.EndReason ?? "");
            Assert.NotNull(a.JoinedAtSimTime);
        }
        finally { editor.Shutdown(); }
    }

    private static Guid StartCourse(EditorSubsystem editor)
    {
        var id = Guid.NewGuid();
        var master = new Hrot.Presentation.DebugApi.OrchestrationBusMasterControl(() => editor.OrchestrationBusForTest);
        master.ManageEpisode(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(new EpisodeId(id), null, SiteCourse, "@Lane1", null, true) });
        return id;
    }

    private static void StopCourse(EditorSubsystem editor, Guid id)
    {
        var master = new Hrot.Presentation.DebugApi.OrchestrationBusMasterControl(() => editor.OrchestrationBusForTest);
        master.ManageEpisode(new ManageEpisodeIntent { TransactionId = Guid.NewGuid(), Spec = new Fdp.Toolkit.Orchestration.Handlers.EpisodeSpec(new EpisodeId(id), null, null, null, null, false) });
    }

    /// <summary>The attempts of the given episodes (the editor's store is the real one: other rails' attempts stand in it).</summary>
    private static AttemptRecord[] Attempts(EditorSubsystem editor, params Guid[] episodes) =>
        editor.TrainingHost!.Store.Attempts("dev-trainee-1").Value!.Where(a => episodes.Any(e => a.Run.RunId == RunIds.Episode(e))).OrderBy(a => a.Id, StringComparer.Ordinal).ToArray();

    /// <summary>
    /// ⭐ OS-3 / OS-5 — ONE check-in, TWO courses one after the other ⇒ his man is spawned ONCE (the same network id, never a Running state), and each course's member instance is ONE attempt: distinct attempt ids,
    /// each run id <c>epi-&lt;its own episode id&gt;</c>, both recorded. 🔴 Red-proof: the second episode reusing the first attempt (the attempt id minted once) ⇒ one record ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_OneCheckIn_TwoEpisodes_TwoAttempts()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _) = OnTheSite(editor);
            int man = flow.ManNetId;
            Assert.NotEqual(0, man);
            Assert.NotEqual(0, flow.SiteNetId);
            var ids = new Guid[2];
            for (int n = 0; n < 2; n++)
            {
                ids[n] = StartCourse(editor);
                Frames(editor, () => flow.EpisodesSeen == n + 1 && flow.Episodes.Count > 0 && flow.Episodes[^1].AttemptId.Length > 0, "the course's member instance is his attempt", () => Where(flow));
                Frames(editor, () => flow.Episodes[^1].Phase == "Running", "running", () => Where(flow));
                StopCourse(editor, ids[n]);
                Frames(editor, () => flow.EpisodeDebrief is { Recorded: true } d && d.EpisodeId == ids[n], "judged and recorded", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)), timeoutMs: 60_000);
                Assert.Equal(TrainingFlowState.OnSite, flow.State);
                Assert.Equal(man, flow.ManNetId);   // his man stays (E-69): never respawned
            }
            var recs = Attempts(editor, ids);
            Assert.Equal(2, recs.Length);
            Assert.NotEqual(recs[0].Id, recs[1].Id);
            Assert.Equal(new[] { RunIds.Episode(ids[0]), RunIds.Episode(ids[1]) }.OrderBy(x => x, StringComparer.Ordinal), recs.Select(r => r.Run.RunId).OrderBy(x => x, StringComparer.Ordinal));
            foreach (var r in recs)
            {
                var stamp = Assert.IsType<EpisodeRunStamp>(r.Run);
                Assert.StartsWith("epi-", stamp.RunId);
                Assert.Equal(SiteCourse, stamp.Course.Path);
                Assert.Equal("Lane1", stamp.Lane);
                Assert.Equal(VerdictSource.MemberRoot, r.VerdictSource);
                Assert.EndsWith("@editor", r.RunKey);
                if (r.Recording is { } rec) { var w = Assert.IsType<EpisodeRecordingRef>(rec); Assert.True(w.WindowEnd > w.WindowStart); }
            }
            Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(man, out var alive) && editor.NodeForTest.World.IsAlive(alive));
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ OS-3 — a CHECK-OUT in the middle of a course ends the site: the flow goes Idle, his man despawns, his member instance is closed "left" by the deploy server (CE-4733's path) and his attempt is
    /// recorded Aborted (the service's own close) — while the COURSE goes on. 🔴 Red-proof: the check-out not closing his member ("left" dropped) ⇒ the instance stays Running ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_CheckInElsewhere_EndsTheSite()
    {
        var editor = NewEditor();
        try
        {
            var (flow, ci) = OnTheSite(editor);
            var world = editor.NodeForTest!.World;
            var id = StartCourse(editor);
            Frames(editor, () => flow.Episodes.Count == 1 && flow.Episodes[0].Phase == "Running", "his attempt runs", () => Where(flow));
            Frames(editor, () => flow.Episodes[0].AttemptId.Length > 0 && editor.TrainingHost!.Core.PhaseOf(ci.CheckIn) == Hrot.Training.CheckInPhase.Playing, "started at the service", () => Where(flow));
            Assert.True(editor.TrainingHost!.Service.CheckOutAsync(ci.CheckIn, "moved to another station").GetAwaiter().GetResult().Ok);
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle again", () => Where(flow));
            var recs = Attempts(editor, id);
            var one = Assert.Single(recs);
            Assert.Equal(Outcome.Aborted, one.Outcome);
            Assert.Equal(0, flow.Episodes.Count);
            // his member instance is closed "left"; the course instance is not
            Frames(editor, () => LeftMembers(world) == 1, "his member instance closed 'left'", () => $"members {LeftMembers(world)}");
            Assert.Equal(0, ClosedCourses(world));
            StopCourse(editor, id);
        }
        finally { editor.Shutdown(); }
    }

    private static int LeftMembers(EntityRepository world) => CountInstances(world, member: true, reason: "left");
    private static int ClosedCourses(EntityRepository world) => CountInstances(world, member: false, reason: null);

    private static int CountInstances(EntityRepository world, bool member, string? reason)
    {
        int n = 0;
        foreach (var e in world.Query().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build())
        {
            if (!world.HasManagedComponent<Fdp.Toolkit.Scenario.MacroInstance>(e)) continue;
            bool isMember = Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.IsMemberInstance(world, e);
            if (isMember != member) continue;
            bool has = world.HasComponent<EvaluationClose>(e);
            if (reason is null ? has : has && world.GetComponentRO<EvaluationClose>(e).Reason.ToString() == reason) n++;
        }
        return n;
    }

    /// <summary>⭐ OS-6 — two courses at once are two attempts: both run together (two Running attempts), both end, both are recorded with their own ids. 🔴 Red-proof: the set collapsed to one attempt ⇒ one record ⇒ red.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Overlapping_TwoAttempts()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _) = OnTheSite(editor);
            var a = StartCourse(editor); var b = StartCourse(editor);
            Frames(editor, () => flow.Episodes.Count == 2 && flow.Episodes.All(e => e.Phase == "Running"), "two attempts running at once", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)));
            Assert.NotEqual(flow.Episodes[0].AttemptId, flow.Episodes[1].AttemptId);
            StopCourse(editor, a); StopCourse(editor, b);
            Frames(editor, () => flow.Episodes.Count == 2 && flow.Episodes.All(e => e.Phase == "Done"), "both judged and recorded", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)), timeoutMs: 90_000);
            var recs = Attempts(editor, a, b);
            Assert.Equal(2, recs.Length);
            Assert.Equal(new[] { RunIds.Episode(a), RunIds.Episode(b) }.OrderBy(x => x, StringComparer.Ordinal), recs.Select(r => r.Run.RunId).OrderBy(x => x, StringComparer.Ordinal));
        }
        finally { editor.Shutdown(); }
    }

    // ═══════════════ ⭐ CE-4746 B-1 / B-2 (DESIGN_Training_Data_And_Rules.md §46) — the flow and a world that is SHOWN or PUT BACK ═══════════════

    /// <summary>The attempt of the site course is Running at the service (a running attempt with a started StartAttempt): the state every restore rail starts from.</summary>
    private static (TrainingFlow Flow, CheckInInfo CheckIn, Guid Episode) RunningAttempt(EditorSubsystem editor)
    {
        var (flow, ci) = OnTheSite(editor);
        var id = StartCourse(editor);
        Frames(editor, () => flow.Episodes.Count == 1 && flow.Episodes[0].Phase == "Running" && flow.Episodes[0].AttemptId.Length > 0, "his attempt runs", () => Where(flow));
        Frames(editor, () => editor.TrainingHost!.Core.PhaseOf(ci.CheckIn) == Hrot.Training.CheckInPhase.Playing, "started at the service", () => Where(flow));
        return (flow, ci, id);
    }

    /// <summary>His MEMBER instance of the course: the episode-tagged <c>MacroInstance</c> that is a member's.</summary>
    private static Entity MemberInstanceOf(EntityRepository world, Guid episode)
    {
        foreach (var e in world.Query().With<EpisodeTag>().WithLifecycle(EntityLifecycle.All).Build())
            if (world.GetComponentRO<EpisodeTag>(e).EpisodeId == episode && Hrot.AI.Behaviors.Brains.Objectives.TraineeEvaluation.IsMemberInstance(world, e)) return e;
        return Entity.Null;
    }

    /// <summary>
    /// ⭐ B-1 — while the world SHOWS a recording (<c>ReplayState</c>: a review, an AAR) the flow is DEAF: it judges nothing and records nothing. The editor ticks the flow from its own update, NOT from the brains' toggle group, so
    /// before the fix a reviewed moment before his member instance existed read as "the course was removed" and RECORDED an Aborted attempt. Here his member instance goes away under the flag (the review showing a moment before it).
    /// 🔴 Red-proof (compiles): the <c>ReplayState.IsActive</c> guard dropped from <c>TrainingFlow.Tick</c> ⇒ the attempt is Judged on the first tick ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_InAReview_IsDeaf()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningAttempt(editor);
            var world = editor.NodeForTest!.World;
            var member = MemberInstanceOf(world, id);
            Assert.False(member.IsNull);
            Fdp.Toolkit.Replay.ReplayState.Enter(world);
            world.DestroyEntity(member);                                   // the world shows a moment before his member instance existed
            for (int i = 0; i < 30; i++) { editor.Update(0.016f); System.Threading.Thread.Sleep(2); }
            Assert.Equal("Running", flow.Episodes[0].Phase);               // not judged, so nothing was recorded
            Assert.Empty(Attempts(editor, id));
            Assert.Null(flow.EpisodeDebrief);
            Fdp.Toolkit.Replay.ReplayState.Leave(world);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>The "restore": his member instance re-created under a NEW network id (what a keyframe restore + the census give), the entity map rebuilt and the epoch moved — <c>AfterRestore.Run</c>, the one step after every restore.</summary>
    private static int PutBackUnder(EntityRepository world, Entity member, int newNet, Guid? otherEpisode = null)
    {
        var tag = world.GetComponentRO<EpisodeTag>(member);
        var inst = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<Fdp.Toolkit.Scenario.MacroInstance>(member);
        int old = Fdp.Toolkit.Replication.EntityRef.Of(world, member).NetworkId;
        world.DestroyEntity(member);
        var e = world.CreateEntity();
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = newNet });
        world.AddComponent(e, otherEpisode is { } o ? tag with { EpisodeId = new EpisodeId(o) } : tag);
        world.SetManagedComponent(e, inst);
        Fdp.Toolkit.Replay.AfterRestore.Run(world);
        return old;
    }

    /// <summary>
    /// ⭐ B-2 — a restore puts his member instance back under ANOTHER network id: the Running attempt is REBOUND to it — one attempt, the same id, the service told once. 🔴 Red-proof: the rebind dropped (the scan treats it as new) ⇒ a SECOND attempt ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Restore_RunningAttempt_KeepsItsId()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningAttempt(editor);
            var world = editor.NodeForTest!.World;
            string attempt = flow.Episodes[0].AttemptId;
            PutBackUnder(world, MemberInstanceOf(world, id), 987_001);
            for (int i = 0; i < 10; i++) flow.Tick();
            Assert.Equal(1, flow.EpisodesSeen);
            var one = Assert.Single(flow.Episodes);
            Assert.Equal(attempt, one.AttemptId);
            Assert.Equal("Running", one.Phase);
            Assert.Equal(987_001, one.InstanceNet);                        // bound to the instance the world now holds
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>The slave's view is what the editor reads as "the exercise": a restore into a NEW exercise is the view hearing another id (its setter is private — the cluster's own event sets it).</summary>
    private static void HearExercise(EditorSubsystem editor, Guid exercise) =>
        typeof(Fdp.Toolkit.Orchestration.ClusterView).GetProperty("ExerciseId")!.SetValue(editor.NodeForTest!.ClusterSlave.View, new Fdp.Core.ExerciseId(exercise));

    /// <summary>A finished attempt (stopped, judged, recorded) whose member instance is no longer in the world: the tag and the instance as they were, to be put back.</summary>
    private static (FlowAfterDone Done, Guid Episode) DoneAttempt(EditorSubsystem editor)
    {
        var (flow, _, id) = RunningAttempt(editor);
        var world = editor.NodeForTest!.World;
        var member = MemberInstanceOf(world, id);
        var tag = world.GetComponentRO<EpisodeTag>(member);
        var inst = ((Fdp.ModuleHost.Abstractions.ISimulationView)world).GetManagedComponentRO<Fdp.Toolkit.Scenario.MacroInstance>(member);
        StopCourse(editor, id);
        Frames(editor, () => flow.Episodes[0].Phase == "Done", "the attempt is recorded", () => Where(flow), timeoutMs: 90_000);
        Assert.Single(Attempts(editor, id));
        return (new FlowAfterDone(flow, tag, inst, flow.Episodes[0].AttemptId), id);
    }

    private sealed record FlowAfterDone(TrainingFlow Flow, EpisodeTag Tag, Fdp.Toolkit.Scenario.MacroInstance Inst, string AttemptId);

    /// <summary>The restore: a member instance of the episode (as it was) is in the world under <paramref name="net"/>, and <c>AfterRestore.Run</c> moves the epoch.</summary>
    private static void Restore(EntityRepository world, FlowAfterDone d, int net)
    {
        var e = world.CreateEntity();
        world.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity { Value = net });
        world.AddComponent(e, d.Tag);
        world.SetManagedComponent(e, d.Inst);
        Fdp.Toolkit.Replay.AfterRestore.Run(world);
    }

    /// <summary>
    /// ⭐ L-1 (user-approved <c>2026-12-01</c>) — a world restored into a NEW exercise ("Restart from a checkpoint") puts back a course whose attempt is already RECORDED: his man's instance opens a NEW attempt (a new id; the service told once more).
    /// 🔴 Red-proof (compiles): the Done attempt of another exercise treated as "known" (the L-1 branch removed) ⇒ no second attempt ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Restore_NewExercise_NewAttempt()
    {
        var editor = NewEditor();
        try
        {
            var (done, _) = DoneAttempt(editor);
            var world = editor.NodeForTest!.World;
            HearExercise(editor, Guid.NewGuid());
            Restore(world, done, 987_101);
            for (int i = 0; i < 10; i++) done.Flow.Tick();
            Assert.Equal(2, done.Flow.EpisodesSeen);
            Assert.Equal(2, done.Flow.Episodes.Count);
            Assert.Equal("Done", done.Flow.Episodes[0].Phase);
            Assert.Equal("Running", done.Flow.Episodes[1].Phase);
            Assert.NotEqual(done.AttemptId, done.Flow.Episodes[1].AttemptId);
            Assert.Equal(987_101, done.Flow.Episodes[1].InstanceNet);
            for (int i = 0; i < 10; i++) done.Flow.Tick();               // a second scan finds nothing new: still ONE new attempt
            Assert.Equal(2, done.Flow.EpisodesSeen);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ L-1 — within the SAME exercise (a review's return) a recorded attempt's course put back opens NOTHING: one participation is one attempt. 🔴 Red-proof (compiles): the Done attempt always re-opened ⇒ a second attempt ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Restore_SameExercise_DoneAttempt_NothingOpened()
    {
        var editor = NewEditor();
        try
        {
            var (done, _) = DoneAttempt(editor);
            var world = editor.NodeForTest!.World;
            Restore(world, done, 987_102);
            for (int i = 0; i < 20; i++) done.Flow.Tick();
            Assert.Equal(1, done.Flow.EpisodesSeen);
            Assert.Equal("Done", Assert.Single(done.Flow.Episodes).Phase);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ B-2 — network ids REPEAT after a restore (<c>SequentialIdAllocator</c> is restorable): a NEW member instance (another episode) takes the id an earlier one had. The scan that remembered the ids would skip it — after the epoch moves
    /// the set is cleared and it is an attempt. 🔴 Red-proof: the <c>_instancesSeen.Clear()</c> dropped ⇒ no second attempt ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Restore_ReusedNetId_IsSeen()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningAttempt(editor);
            var world = editor.NodeForTest!.World;
            var member = MemberInstanceOf(world, id);
            int net = Fdp.Toolkit.Replication.EntityRef.Of(world, member).NetworkId;
            PutBackUnder(world, member, net, otherEpisode: Guid.NewGuid());   // the same id, a different course
            for (int i = 0; i < 10; i++) flow.Tick();
            Assert.Equal(2, flow.EpisodesSeen);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ B-2 — a restore to BEFORE the course: his member instance and the course are gone for good. The attempt waits <see cref="TrainingFlow.LateJoinSeconds"/> of sim time for the census, finds no course instance either, and is
    /// Aborted "the world was restored to before this course". 🔴 Red-proof: the course check dropped (wait for ever) ⇒ never Done ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Restore_BeforeTheCourse_Aborted()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningAttempt(editor);
            var world = editor.NodeForTest!.World;
            foreach (var e in Hrot.CGF.Orchestration.Handlers.CgfEpisodeLoadHandler.CollectEpisodeNetworkIds(world, id))
                if (editor.NodeForTest!.EntityMap.TryGetEntity(e, out var ent)) world.DestroyEntity(ent);
            Fdp.Toolkit.Replay.AfterRestore.Run(world);
            Frames(editor, () => flow.Episodes[0].Phase == "Done", "the attempt is judged", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)), timeoutMs: 40_000);
            var rec = Assert.Single(Attempts(editor, id));
            Assert.Equal(Outcome.Aborted, rec.Outcome);
            Assert.Contains("the world was restored to before this course", rec.EndReason ?? "");
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ HOT PATH (R-2084) — the flow on the site, nothing happening (the epoch check, the replay flag, the scan of no new instance) allocates 0 B per tick.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Steady_ZeroAlloc()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _) = OnTheSite(editor);
            for (int i = 0; i < 60; i++) { editor.Update(0.016f); System.Threading.Thread.Sleep(2); }
            for (int i = 0; i < 50; i++) flow.Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) flow.Tick();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        finally { editor.Shutdown(); }
    }

    // ═══════════════ ⭐ CE-4745 B-4 / B-5 / B-6 / B-7 (DESIGN_Training_Data_And_Rules.md §45) — his man DIES in a course, and comes back ═══════════════

    private const string DeathHost = "tests/tr-episode-death-continue", DeathCourse = "test/tr-episode-death-course", ContinueCourse = "test/tr-episode-continue-course";

    /// <summary>A plan whose two steps run the death courses as episodes (an episode with no plan step is "free": nothing is kept).</summary>
    private static void EnsureLifePlan(EditorSubsystem editor)
    {
        var store = editor.TrainingHost!.Store;
        const string id = "ep-life-flow";
        if (!store.Plan(id).Ok)
        {
            var always = JsonDocument.Parse("""{"always":true}""").RootElement.Clone();
            PlanStep St(string sid, string course) => new() { Id = sid, Run = new PlanRun { Episode = course, Host = DeathHost }, Unlock = always };
            Assert.True(store.PutPlan(new PlanRecord { Id = id, Version = 1, Name = "Death in a course", Parts = new[] { new PlanPart { Id = "p1", Name = "Level 1", Unlock = always, Steps = new[] { St("D-1", DeathCourse), St("D-2", ContinueCourse) } } } }, 0).Ok);
        }
        var t = store.Trainee("dev-trainee-1").Value!;
        if (!t.Plans.Contains(id)) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append(id).ToArray() }, t.Version).Ok);
    }

    /// <summary>The death host is Live (respawn delay 2 s), he is checked in on the site, <paramref name="course"/> runs there and his attempt is Running at the service.</summary>
    private static (TrainingFlow Flow, CheckInInfo CheckIn, Guid Episode) RunningLife(EditorSubsystem editor, string course)
    {
        EnsureLifePlan(editor);
        var flow = SiteFlow(editor, DeathHost);
        var ci = CheckInToTheSite(editor, flow);
        var id = StartCourseOf(editor, course);
        Frames(editor, () => flow.Episodes.Count == 1 && flow.Episodes[0].Phase == "Running" && flow.Episodes[0].AttemptId.Length > 0, "his attempt runs", () => Where(flow));
        Frames(editor, () => editor.TrainingHost!.Core.PhaseOf(ci.CheckIn) == Hrot.Training.CheckInPhase.Playing, "started at the service", () => Where(flow));
        return (flow, ci, id);
    }

    private static void KillHisMan(EditorSubsystem editor, TrainingFlow flow)
    {
        var world = editor.NodeForTest!.World;
        Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(flow.ManNetId, out var man));
        world.GetComponentRW<Fdp.Toolkit.Combat.Components.Health>(man).Current = 0f;
    }

    /// <summary>⭐ B-4 — his man dies on the site: after the respawn delay the flow asks for a NEW man on the SAME check-in; the server stamps his <c>TraineeOf</c> (key and check-in) and the flow is on the site again with its attempts kept. 🔴 Red-proof: the re-request dropped ⇒ the flow never leaves its man's corpse ⇒ red.</summary>
    [Fact(Timeout = 400_000)]
    public void Flow_Death_RespawnsOnTheSameCheckIn()
    {
        var editor = NewEditor();
        try
        {
            var (flow, ci, _) = RunningLife(editor, ContinueCourse);
            var world = editor.NodeForTest!.World;
            int first = flow.ManNetId;
            KillHisMan(editor, flow);
            Frames(editor, () => flow.ManNetId != first && flow.ManNetId != 0 && flow.State == TrainingFlowState.OnSite, "a new man on the site", () => Where(flow));
            Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(flow.ManNetId, out var man));
            Assert.Equal(ci.CheckIn, world.GetComponentRO<TraineeOf>(man).CheckIn.ToString());
            Assert.Equal("dev-trainee-1", world.GetComponentRO<TraineeOf>(man).TraineeKey.ToString());
            Assert.Single(flow.Episodes);                                  // the episodes list is kept, never reset
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ B-5 — onDeath fail: his instance closes "died" at the death ⇒ his attempt is recorded then (NO-GO, "died") and his respawned man gets NO second attempt in this course. 🔴 Red-proof: the census keyed by net id ⇒ a second attempt ⇒ red.</summary>
    [Fact(Timeout = 400_000)]
    public void Flow_Death_Fail_RecordsDied_NoSecondAttempt()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningLife(editor, DeathCourse);
            int first = flow.ManNetId;
            double tk = SimNow(editor);
            Frames(editor, () => SimNow(editor) - tk >= 6d, "step 2's deadline passes with him there");   // as the scenario: his instance has already failed a step when he dies
            KillHisMan(editor, flow);
            Frames(editor, () => Attempts(editor, id).Length == 1, "recorded at his death", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)), timeoutMs: 40_000);
            var rec = Attempts(editor, id).Single();
            Assert.Equal(Outcome.NoGo, rec.Outcome);
            Assert.Contains("died", rec.EndReason ?? "");
            Frames(editor, () => flow.ManNetId != first && flow.State == TrainingFlowState.OnSite, "his next man", () => Where(flow));
            double t0 = SimNow(editor);
            Frames(editor, () => SimNow(editor) - t0 >= 3d, "the new man stands there a while");
            Assert.Equal(1, flow.EpisodesSeen);
            Assert.Single(Attempts(editor, id));
            StopCourse(editor, id);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ B-5 — onDeath continue: ONE attempt over two lives. Step 2 (4 s) fails for the man who was there; he dies late, his next man joins after the deadline (step 2 NotObserved) ⇒ the verdict is the LAST life's: GO. 🔴 Red-proof: the judge reads the respawned life's root only when it is the one rebound — here the rebind dropped ⇒ the dead life's NO-GO is recorded ⇒ red.</summary>
    [Fact(Timeout = 400_000)]
    public void Flow_Death_Continue_OneAttemptTwoLives_VerdictFromTheLast()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningLife(editor, ContinueCourse);
            double t0 = SimNow(editor);
            Frames(editor, () => SimNow(editor) - t0 >= 6d, "step 2's deadline passes with him there");
            string attempt = flow.Episodes[0].AttemptId;
            KillHisMan(editor, flow);
            Frames(editor, () => flow.Episodes[0].Lives == 2, "his next life", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase + "/" + e.Lives + "/" + e.Died)) + " recorded: " + string.Join(";", Attempts(editor, id).Select(a => a.Outcome + " '" + a.EndReason + "'")), timeoutMs: 40_000);
            Assert.Equal("Running", flow.Episodes[0].Phase);
            Assert.Equal(attempt, flow.Episodes[0].AttemptId);
            Assert.False(flow.Episodes[0].Died);
            Assert.Empty(Attempts(editor, id));                            // nothing recorded at the death
            double t1 = SimNow(editor);
            Frames(editor, () => SimNow(editor) - t1 >= 5d, "his steps run (step 1 holds 2 s)");
            StopCourse(editor, id);
            Frames(editor, () => Attempts(editor, id).Length == 1, "judged and recorded", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase)), timeoutMs: 60_000);
            var rec = Attempts(editor, id).Single();
            Assert.Equal(1, flow.EpisodesSeen);
            Assert.True(rec.Outcome == Outcome.Go, $"{rec.Outcome} '{rec.EndReason}': " + string.Join(";", rec.Indicators.Select(i => i.Id + "=" + i.State)));
            Assert.Equal("NotObserved", rec.Indicators.Single(i => i.Id == "step-2").State);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ B-5 — onDeath continue, the course ends while his man is dead (before the respawn): the attempt says "died", not the course's "stopped". 🔴 Red-proof: the Died mark dropped from the draft ⇒ "stopped" ⇒ red.</summary>
    [Fact(Timeout = 400_000)]
    public void Flow_Death_Continue_CourseEndsWhileDead_ReasonDied()
    {
        var editor = NewEditor();
        try
        {
            var (flow, _, id) = RunningLife(editor, ContinueCourse);
            KillHisMan(editor, flow);
            Frames(editor, () => flow.Episodes[0].Died, "the flow saw him dead", () => Where(flow));
            StopCourse(editor, id);
            Frames(editor, () => Attempts(editor, id).Length == 1, "judged and recorded", () => Where(flow) + " " + string.Join(",", flow.Episodes.Select(e => e.Phase + "/" + e.Died)), timeoutMs: 60_000);
            Assert.Contains("died", Attempts(editor, id).Single().EndReason ?? "");
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ B-6 — the SCENARIO path (a self-training run): any death ends the attempt and the reason is the shared "died". 🔴 Red-proof: the reason reverted to the old sentence ⇒ red.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Scenario_DeathEndsTheAttempt()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            double t0 = SimNow(editor);
            Frames(editor, () => SimNow(editor) - t0 >= 3d, "his member evaluation exists");
            KillHisMan(editor, flow);
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "the attempt ends at his death", () => Where(flow));
            Assert.Equal("died", flow.Verdict!.EndReason);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-6685 — the SCENARIO path: releasing his man (Esc) is giving up, not dying — Aborted "released his man". 🔴 Red-proof: <c>Choosing</c> judged with <c>Dead</c> ⇒ "died" ⇒ red.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_Scenario_ReleaseIsGiveUp()
    {
        var editor = NewEditor();
        try
        {
            var flow = SelfRun(editor);
            Frames(editor, () => flow.AttemptStarted, "the attempt started", () => Where(flow));
            var world = editor.NodeForTest!.World;
            Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(flow.ManNetId, out var man));
            var station = world.GetComponentRO<Fdp.Toolkit.Behavior.Possession.PossessedBy>(man).StationNodeId;
            world.Bus.Publish(new Fdp.Toolkit.Behavior.Possession.ReleasePossessionEvent { Unit = man, StationNodeId = station });
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "the release ends the attempt", () => Where(flow));
            Assert.Equal(Outcome.Aborted, flow.Verdict!.Outcome);
            Assert.Equal("released his man", flow.Verdict.EndReason);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ B-7 — the station's own spawn point for the loaded scenario wins over the header's <c>start</c>: desk-02 stands his man at <c>@Start2</c> (y 120), not <c>@Start</c> (y 100). 🔴 Red-proof: the station's spawns ignored ⇒ he stands at <c>@Start</c> ⇒ red.</summary>
    [Fact(Timeout = 300_000)]
    public void Flow_StationSpawn_OverridesTheHeaderStart()
    {
        var editor = NewEditor();
        try
        {
            EnsureLifePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, "desk-02");
            var flow = seats.FlowOf(1);
            editor.OrchestrationBusForTest!.PublishManaged(ScenarioLoadSequence.LiveLoadIntent("tests/tr-episode-death-fail", startPaused: false));
            WaitLive(editor);
            Frames(editor, () => flow.State == TrainingFlowState.Idle, "idle");
            var r = editor.TrainingHost!.Service.CheckInAsync(new CheckInRequest("req-spawn-" + Guid.NewGuid().ToString("N"), "desk-02", "DEV-001", null, Array.Empty<string>(), null, CheckInMode.InstructorLed)).GetAwaiter().GetResult();
            Assert.True(r.Ok, r.Refusal?.Message);
            Frames(editor, () => flow.State == TrainingFlowState.OnSite, "on the site", () => Where(flow));
            Assert.True(editor.NodeForTest!.EntityMap.TryGetEntity(flow.ManNetId, out var man));
            Assert.InRange((double)editor.NodeForTest.World.GetComponentRO<SimTransform>(man).Position.Y, 115.0, 125.0);
        }
        finally { editor.Shutdown(); }
    }

    // ═══════════════ ⭐ CE-6510 (§47 SE-1…SE-9) — the SELF episode path: a self-trainee runs an EPISODE step ═══════════════

    /// <summary>
    /// ⭐ CE-2522 (stations §24 PK-1a / PK-1b) — what the flow puts on the deploy wire for a drone station: the drone the check-in NAMES for that replica (its network id); a drone station with NO entry asks for the
    /// scenario's only drone (−1); any other replica asks for none (0). 🔴 Mutation: the −1 default dropped ⇒ the unnamed station asks 0 ⇒ red.
    /// </summary>
    [Fact]
    public void TheDeployWire_CarriesTheNamedDrone_MinusOneForAnUnnamedDroneStation_ZeroForAnyOtherReplica()
    {
        ReplicaInfo R(string id, string kind, long type) => new(id, kind, type, null, null, null, true);
        CheckInInfo Info(params ControlPick[] picks) => new("r", "ci-1", "s", "desk-01", null!, new[] { R("DS-V01", TrainingFlow.DroneStationKind, 642), R("DS-V02", TrainingFlow.DroneStationKind, 642), R("B-V01", "binoculars", 641) },
            null, CheckInMode.SelfTraining, "ready", DateTime.UtcNow, null, picks.Length == 0 ? null : picks);
        var named = TrainingFlow.DevicesOf(Info(new ControlPick("DS-V02", 1007)))!;
        Assert.Equal(new long[] { -1, 1007, 0 }, named.Select(d => d.Controls).ToArray());
        var none = TrainingFlow.DevicesOf(Info())!;
        Assert.Equal(new long[] { -1, -1, 0 }, none.Select(d => d.Controls).ToArray());
    }

    private static int TagCount(EditorSubsystem editor, Guid episode)
    {
        var world = editor.NodeForTest!.World; int n = 0;
        foreach (var e in world.Query().With<EpisodeTag>().Build()) if ((Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId == episode) n++;
        return n;
    }

    /// <summary>⭐ CE-6512 — his man and the lane's point (where the spawn put him), read from the node's world.</summary>
    private static (Entity Man, System.Numerics.Vector3 Lane) ManAndLane(EditorSubsystem editor, TrainingFlow flow)
    {
        var world = editor.NodeForTest!.World;
        var man = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, flow.ManNetId);
        var point = Fdp.Toolkit.Replication.Services.NetworkIdResolver.ResolveNetworkId(world, flow.PointNetId);
        Assert.False(man.IsNull); Assert.False(point.IsNull);
        return (man, SpawnPoints.PlaceOf(world, point, out _));
    }

    private static float Away(EditorSubsystem editor, Entity man, System.Numerics.Vector3 lane)
    {
        var at = editor.NodeForTest!.World.GetComponentRO<SimTransform>(man).Position;
        return MathF.Sqrt((at.X - lane.X) * (at.X - lane.X) + (at.Y - lane.Y) * (at.Y - lane.Y));
    }

    private static Guid AnyOtherEpisode(EditorSubsystem editor, Guid not)
    {
        var world = editor.NodeForTest!.World;
        foreach (var e in world.Query().With<EpisodeTag>().Build()) if ((Guid)world.GetComponentRO<EpisodeTag>(e).EpisodeId is var id && id != not) return id;
        return Guid.Empty;
    }

    /// <summary>⭐ SE-1: the editor's CONSTRUCTED flow environment carries its master's episode op (the silent-default rule).</summary>
    [Fact(Timeout = 300_000)]
    public void SelfEpisode_TheEditorPassesItsMastersEpisodeOp()
    {
        var editor = NewEditor();
        try
        {
            Assert.True(editor.TrainingCore.PassesManageEpisode);
            editor.TrainingSeats.Bind(1, Station);
            Assert.NotNull(editor.TrainingSeats.FlowOf(1).EnvForTest.ManageEpisode);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-2514 (DT4-5): the editor's CONSTRUCTED flow environment carries the station-input fact AND its run-start reset (the silent-default rule: the editor HAS the possession station, so it must pass it).</summary>
    [Fact(Timeout = 300_000)]
    public void DT4_TheEditorPassesTheStationInputKind_ToItsFlowEnvironment()
    {
        var editor = NewEditor();
        try
        {
            Assert.True(editor.TrainingCore.PassesInputKind);
            editor.TrainingSeats.Bind(1, Station);
            var env = editor.TrainingSeats.FlowOf(1).EnvForTest;
            Assert.NotNull(env.InputKind);
            Assert.NotNull(env.ResetInput);
            Assert.NotNull(env.PadConnected);   // ⭐ CE-2514 DT4-6 — whether the station has a pad (a stick step is locked while it has none)
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ CE-2514 DT4-6 (drone §9.10 DC-7) — a step that <c>needsSticks</c> is REFUSED at a station with no pad (the headless editor has none): <c>Choose</c> answers "needs stick input" with <c>StepLocked</c>, and a step that needs none is chosen as before.
    /// 🔴 Red-proof: <c>NeedsStickInput</c> always false ⇒ the stick step reaches the briefing ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void DT4_AStickStep_IsRefusedAtAStationWithNoPad()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var store = editor.TrainingHost!.Store;
            var always = JsonDocument.Parse("""{"always":true}""").RootElement.Clone();
            if (!store.Plan("stick-plan").Ok) Assert.True(store.PutPlan(new PlanRecord
            {
                Id = "stick-plan", Version = 1, Name = "Stick",
                Parts = new[] { new PlanPart { Id = "p1", Name = "L1", Unlock = always, Steps = new[]
                {
                    new PlanStep { Id = "S-1", Run = new PlanRun { Episode = SiteCourse, Host = SiteHost }, Unlock = always, NeedsSticks = true },
                    new PlanStep { Id = "S-2", Run = new PlanRun { Episode = SiteCourse, Host = SiteHost }, Unlock = always },
                } } },
            }, 0).Ok);
            var t = store.Trainee("dev-trainee-1").Value!;
            if (!t.Plans.Contains("stick-plan")) Assert.True(store.PutTrainee(t with { Plans = t.Plans.Append("stick-plan").ToArray() }, t.Version).Ok);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.True(flow.NoPad);
            Assert.Equal(TrainingFlow.NeedsSticksText, flow.Choose(new StepRef("stick-plan", 1, "S-1")));
            Assert.Equal(TrainingFlow.NeedsSticksText, flow.LastRefusal); Assert.Equal(nameof(RefusalCode.StepLocked), flow.LastRefusalCode);
            Assert.Equal(TrainingFlowState.Choosing, flow.State);
            Assert.Null(flow.Choose(new StepRef("stick-plan", 1, "S-2")));   // a step that needs no sticks is chosen as before
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ SE-2: a host with no master refuses an episode step WITH the reason (never a silent wait).</summary>
    [Fact(Timeout = 300_000)]
    public void SelfEpisode_NoMaster_IsRefusedWithTheReason()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            var real = flow.EnvForTest;
            flow.EnvForTest = real with { ManageEpisode = null };
            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.LastRefusal.Length > 0, "the refusal", () => Where(flow));
            Assert.Equal(TrainingFlow.EpisodeRefusal, flow.LastRefusal);
            Assert.Equal(TrainingFlowState.Choosing, flow.State);
            flow.EnvForTest = real;
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ SE-2…SE-6 / SE-9 — a self-trainee chooses an EPISODE step: the HOST loads, his man stands at its site, the flow sends ONE start (a fresh episode id, the course at the site) → OnSite; the scan mints ONE attempt
    /// (run id <c>epi-…</c>); the course's verdict → Debriefing with that draft, NOTHING recorded yet; the one save records ONCE → Choosing with the host still Live and his man kept; choosing again STOPS the first course
    /// (none of its entities remain) BEFORE the second starts. 🔴 Red-proofs: <c>SelfJudged</c> bypassed (Advance records its own) ⇒ a record exists before the save ⇒ red; the Stopping wait dropped ⇒ the courses overlap ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void SelfEpisode_StepRunsTheCourse_OneAttempt_OneRecord_AndTheNextChoiceStopsBeforeItStarts()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            Assert.IsType<EpisodeRunStamp>(flow.Briefing!.Run);
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.OnSite, "on the site", () => Where(flow), timeoutMs: 180_000);
            Frames(editor, () => flow.Episodes.Count == 1 && flow.Episodes[0].AttemptId.Length > 0 && flow.Episodes[0].Phase == "Running", "his ONE attempt runs", () => Where(flow));
            var first = flow.Episodes[0].EpisodeId;
            Assert.Equal(SiteCourse, flow.Episodes[0].Course);
            Assert.StartsWith("epi-", flow.RunId);
            Assert.Equal(RunIds.Episode(first), flow.RunId);
            int man = flow.ManNetId;
            Assert.NotEqual(0, man); Assert.NotEqual(0, flow.SiteNetId);
            Assert.True(TagCount(editor, first) > 0);

            Assert.Null(flow.GiveUp());   // ends the course by hand: close + judge, remove nothing
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow) + string.Join(",", flow.Episodes.Select(e => e.Phase)));
            Assert.NotNull(flow.Verdict);
            Assert.Empty(Attempts(editor, first));   // SE-5: judged, NOT recorded by Advance — the one save is the debrief's
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "choosing again", () => Where(flow));
            Assert.Single(Attempts(editor, first));
            Assert.Equal(man, flow.ManNetId);
            Assert.Equal(ClusterState.OperatingLive, editor.NodeForTest!.ClusterSlave.View.State);   // SE-6: the host stays Live

            // ⭐ CE-6512 (§48) — between the courses he walked 10 m off his lane and crouched
            var (manEntity, lane) = ManAndLane(editor, flow);
            var live = editor.NodeForTest!.World;
            live.GetComponentRW<SimTransform>(manEntity).Position = lane + new System.Numerics.Vector3(10f, 0f, 0f);
            bool carriesStance = Hrot.MuscleCharacter.Animation.Stance.StanceRequest.Set(live, manEntity, Fdp.Toolkit.Tkb.Domain.StanceId.Crouched, 0f);
            Assert.True(Away(editor, manEntity, lane) > 9f);

            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing again", () => Where(flow));
            Assert.Null(flow.Start());
            bool overlapped = false; float awayAtSecondStart = -1f;
            Frames(editor, () =>
            {
                var second = AnyOtherEpisode(editor, first);
                if (second != Guid.Empty && awayAtSecondStart < 0f) awayAtSecondStart = Away(editor, manEntity, lane);   // the frame the second course appears
                if (second != Guid.Empty && TagCount(editor, first) > 0) overlapped = true;
                return flow.State == TrainingFlowState.OnSite && second != Guid.Empty && flow.Episodes.Count == 2 && flow.Episodes[1].AttemptId.Length > 0;
            }, "the second course", () => Where(flow), timeoutMs: 60_000);
            Assert.False(overlapped, "the first course was still in the world when the second started");
            Assert.Equal(0, TagCount(editor, first));
            Assert.Equal(man, flow.ManNetId);
            Assert.NotEqual(first, flow.Episodes[1].EpisodeId);
            Assert.Single(Attempts(editor, first));   // still ONE record of the first
            // ⭐ CE-6512 — the lane reset: at the second course's start he stands within 0.5 m of the lane point, facing it as the spawn did, standing; ONE request was sent (Seq 1)
            Assert.InRange(awayAtSecondStart, 0f, 0.5f);
            Assert.Equal(1u, live.GetComponentRO<Fdp.Toolkit.Navigation.PlaceRequest>(manEntity).Seq);
            Assert.Equal("", flow.LastRefusal);
            if (carriesStance) Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, live.GetComponentRO<Hrot.MuscleCharacter.Animation.Components.StanceIntent>(manEntity).TargetStance);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐⭐ CE-2515 B (drone §9.9 DB-1 / DB-4 / DB-6) — "Repeat — same": a course attempt's stamp holds the draw it RAN (the host's variant, the derived instance GUID — the owner's own helper); <c>RepeatSame</c> from its debrief closes the save
    /// and arms that draw, the next start sends it on the spec, and the second attempt's stamp equals the first. A stamp without a draw (a record from before) is refused with the DB-6 sentence and arms nothing; outside a debrief it is refused.
    /// 🔴 Red-proof: the flow stamping the override only when none is armed (always the fresh draw) ⇒ the second stamp differs ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void CE2515B_RepeatSame_PutsTheLastStampsDrawOnTheNextStart_AndTheNewStampEqualsIt_AStampWithoutOneRefuses()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Equal("the station is Choosing", flow.RepeatSame());                     // not from a step list
            var step = new StepRef(EpisodePlan, 1, EpisodeStep);
            Assert.Null(flow.Choose(step));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.OnSite, "on the site", () => Where(flow), timeoutMs: 180_000);
            Frames(editor, () => flow.Episodes.Count == 1 && flow.Episodes[0].AttemptId.Length > 0 && flow.Episodes[0].Phase == "Running", "his attempt runs", () => Where(flow));
            var first = flow.Episodes[0].EpisodeId;
            Assert.Null(flow.StartedDraw);                                                  // a fresh start carries no override
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));

            // DB-6 — a draft whose stamp holds no draw refuses, arms nothing, and the debrief stays open
            var draftField = typeof(TrainingFlow).GetField("_draft", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            var real = (Hrot.Training.Contracts.AttemptDraft)draftField.GetValue(flow)!;
            var realStamp = Assert.IsType<EpisodeRunStamp>(real.Run);
            Assert.NotNull(realStamp.DrawSeed);
            Assert.Equal(Fdp.Toolkit.Orchestration.Handlers.EpisodeCourseIdentity.InstanceGuid(first, realStamp.Course.Path), realStamp.DrawSeed);   // fresh: the derived instance GUID, the owner's helper
            draftField.SetValue(flow, real with { Run = realStamp with { Variant = null, DrawSeed = null } });
            Assert.Equal(TrainingFlow.NoDrawRecorded, flow.RepeatSame());
            Assert.Null(flow.RepeatDraw);
            Assert.Equal(TrainingFlowState.Debriefing, flow.State);
            draftField.SetValue(flow, real);

            Assert.Null(flow.RepeatSame());                                                 // DB-4: the save, and the draw armed
            var armed = Assert.NotNull(flow.RepeatDraw);
            Assert.Equal((realStamp.Variant ?? Fdp.Toolkit.Orchestration.Handlers.EpisodeDraw.HostVariant, realStamp.DrawSeed!.Value), (armed.Variant, armed.Salt));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "choosing again", () => Where(flow));
            var recorded = Assert.IsType<EpisodeRunStamp>(Attempts(editor, first).Single().Run);
            Assert.Equal((realStamp.Variant, realStamp.DrawSeed), (recorded.Variant, recorded.DrawSeed));   // the record carries what the draft held

            Assert.Null(flow.Choose(step));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing again", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.OnSite && flow.Episodes.Count == 2 && flow.Episodes[1].AttemptId.Length > 0, "the second course", () => Where(flow), timeoutMs: 60_000);
            Assert.Equal(armed, flow.StartedDraw);                                          // sent on the spec
            Assert.Null(flow.RepeatDraw);                                                   // used ONCE
            var second = flow.Episodes[1].EpisodeId;
            Assert.NotEqual(first, second);
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing the second", () => Where(flow));
            var secondStamp = Assert.IsType<EpisodeRunStamp>(((Hrot.Training.Contracts.AttemptDraft)draftField.GetValue(flow)!).Run);
            Assert.Equal((recorded.Variant, recorded.DrawSeed), (secondStamp.Variant, secondStamp.DrawSeed));   // the new stamp EQUALS the first
            Assert.NotEqual(Fdp.Toolkit.Orchestration.Handlers.EpisodeCourseIdentity.InstanceGuid(second, secondStamp.Course.Path), secondStamp.DrawSeed);   // …and is NOT the second episode's own derived one
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>
    /// ⭐ CE-6512 (§48 LR-5) — the lane reset waits on STATE, never a delay: when his man cannot be placed (here: the node does not own his <c>SimTransform</c>, so no <c>PlaceRequestSystem</c> moves him) the flow waits
    /// 10 sim seconds, says so in <c>LastRefusal</c> (naming the lane point and the distance) and the second course STARTS ANYWAY. 🔴 Red-proof: the deadline branch dropped ⇒ the course never starts ⇒ red.
    /// </summary>
    [Fact(Timeout = 300_000)]
    public void SelfEpisode_TheLaneResetDeadline_NamesTheReason_AndTheCourseStartsAnyway()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.OnSite && flow.Episodes.Count == 1 && flow.Episodes[0].Phase == "Running" && flow.Episodes[0].AttemptId.Length > 0, "his attempt runs", () => Where(flow), timeoutMs: 180_000);
            var first = flow.Episodes[0].EpisodeId;
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "choosing", () => Where(flow));

            var (man, lane) = ManAndLane(editor, flow);
            var live = editor.NodeForTest!.World;
            live.GetComponentRW<SimTransform>(man).Position = lane + new System.Numerics.Vector3(10f, 0f, 0f);
            live.SetAuthority<SimTransform>(man, false);   // the muscle's body is not this node's: nothing applies the request

            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing again", () => Where(flow));
            Assert.Null(flow.Start());
            bool waited = false;
            Frames(editor, () =>
            {
                if (flow.State == TrainingFlowState.Resetting) waited = true;
                return flow.State == TrainingFlowState.OnSite && flow.Episodes.Count == 2;
            }, "the second course starts anyway", () => Where(flow), timeoutMs: 120_000);
            Assert.True(waited, "the flow never reached Resetting");
            Assert.Contains("lane point", flow.LastRefusal);
            Assert.Contains("10 s", flow.LastRefusal);
            Assert.True(Away(editor, man, lane) > 9f, "he was not placed");
            Assert.NotEqual(first, flow.Episodes[1].EpisodeId);
        }
        finally { editor.Shutdown(); }
    }

    /// <summary>⭐ CE-6510 follow-up — a self episode run saved leaves Choosing with the host KEPT; closing the station drops it: exactly ONE unload is sent, the flow is gone and the cluster goes Idle. 🔴 Red-proof: <c>DropKeptHost</c> skipped in <c>CloseStation</c> ⇒ no unload ⇒ red.</summary>
    [Fact(Timeout = 300_000)]
    public void SelfEpisode_CloseStation_FromChoosing_DropsTheKeptHost_Once()
    {
        var editor = NewEditor();
        try
        {
            EnsureEpisodePlan(editor);
            var seats = editor.TrainingSeats; seats.Bind(1, Station);
            var flow = seats.FlowOf(1);
            int unloads = 0; var real = flow.EnvForTest;
            flow.EnvForTest = real with { Send = i => { if (i.TargetState == ClusterState.Idle) unloads++; real.Send(i); } };
            Assert.Null(flow.LogIn("DEV-001", "000000"));
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "logged in", () => Where(flow));
            Assert.Null(flow.Choose(new StepRef(EpisodePlan, 1, EpisodeStep)));
            Frames(editor, () => flow.State == TrainingFlowState.Briefing, "the briefing", () => Where(flow));
            Assert.Null(flow.Start());
            Frames(editor, () => flow.State == TrainingFlowState.OnSite && flow.Episodes.Count == 1 && flow.Episodes[0].Phase == "Running" && flow.Episodes[0].AttemptId.Length > 0, "his attempt runs", () => Where(flow), timeoutMs: 180_000);
            Assert.Null(flow.GiveUp());
            Frames(editor, () => flow.State == TrainingFlowState.Debriefing, "debriefing", () => Where(flow));
            Assert.Null(flow.CloseDebrief());
            Frames(editor, () => flow.State == TrainingFlowState.Choosing, "choosing", () => Where(flow));
            Assert.True(flow.HoldsHost);
            Assert.Equal(0, unloads);
            var station = new StationSession(seats, 1, () => editor.TrainingHost!.Service);
            Assert.Null(station.CloseStation());
            Assert.Null(seats.ExistingFlow(1));
            Assert.Equal(1, unloads);
            Frames(editor, () => editor.NodeForTest!.ClusterSlave.View.State == ClusterState.Idle, "the host is unloaded");
            Assert.False(flow.HoldsHost);
        }
        finally { editor.Shutdown(); }
    }
}
