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
        }, null, CheckInMode.InstructorLed, "ready", DateTime.UtcNow);
        var devices = TrainingFlow.DevicesOf(info)!;
        Assert.Equal(2, devices.Count);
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
}
