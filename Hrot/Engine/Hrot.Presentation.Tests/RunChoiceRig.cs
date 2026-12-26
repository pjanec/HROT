using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Time.Domain;
using Fdp.Toolkit.Time.Messages;
using Hrot.UI.Common.Adapters;
using Hrot.UI.Common.Facades;
using Hrot.UI.Common.RunMode;

namespace Hrot.Presentation.Tests;

/// <summary>
/// ⭐ <c>CE-4097</c> — the ONE rig the run-choice rails share (<c>TheOneTimeFacadeTests</c>: the facade; <c>MainToolbarTimeControlTests</c>: the indicator, menu and
/// modal): a REAL <see cref="ClusterTimeTransportAdapter"/> on a REAL bus with a run choice attached, a fake scenario session
/// (<see cref="IRunScenarioControl"/>) and a fake unsaved-changes seam. The cluster is "heard" by publishing the master's broadcast.
/// </summary>
internal static class RunChoiceRig
{
    internal class FakeControl : IRunScenarioControl, ISaveInterception
    {
        public Func<bool>? SaveIntercept { get; set; }
        public string? LoadedScenarioName { get; set; } = "hill-attack";
        public string? SaveDisabledReason { get; set; }   // ⭐ CE-3406 — the ONE "can I save" answer (null ⇒ saveable)
        public readonly List<string> Calls = new();
        public void LoadForLive(string scenarioName) => Calls.Add($"LoadForLive:{scenarioName}");
        public void LoadForLive(string scenarioName, string? argsJson) => Calls.Add($"LoadForLive:{scenarioName}:{argsJson}");   // ⭐ AQ108 D24 — a load WITH a run setup
        public void OpenForEdit(string scenarioName) => Calls.Add($"OpenForEdit:{scenarioName}");
        public void OpenForEdit(string scenarioName, string? argsJson) => Calls.Add($"OpenForEdit:{scenarioName}:{argsJson}");   // ⭐ CE-3393 — an edit open WITH a preset
        public void OpenForEdit(string scenarioName, string? argsJson, bool recoverAutosave) => Calls.Add($"OpenForEdit:{scenarioName}:{argsJson}:recover={recoverAutosave}");   // ⭐ CE-4099 A7 — the recovery open
        public string? LoadedArgsJson { get; set; }                                                                                  // ⭐ CE-3393 — which preset the world holds
        public void OpenRecording(Guid exerciseId) => Calls.Add($"OpenRecording:{exerciseId}");
        public void OpenRecording(Guid exerciseId, double? atSimSeconds) => Calls.Add($"OpenRecording:{exerciseId}@{atSimSeconds?.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}");
        public void SaveCurrent() => Calls.Add("SaveCurrent");
        public void TakeCheckpoint() => Calls.Add("TakeCheckpoint");
    }

    /// <summary>⭐ CE-4101 — a fake session that, like <c>EditorScenarioSession</c>, owns its ONE <see cref="ScenarioDoor"/> over its raw verbs (the choice binds to it); a leave is recorded as <c>Leave:&lt;reason&gt;</c>.</summary>
    internal sealed class FakeDoorControl : FakeControl, IHasScenarioDoor
    {
        public FakeDoorControl() { Door = new ScenarioDoor(this, () => TransportMode.Idle, reason => Calls.Add($"Leave:{reason}")); }
        public ScenarioDoor Door { get; }
    }

    internal sealed class FakeUnsaved : IUnsavedChangesQuery
    {
        public UnsavedAnswer Answer = UnsavedAnswer.Unchanged;
        public int Asked;
        public void Ask(Action<UnsavedAnswer> reply) { Asked++; reply(Answer); }
    }

    internal static readonly Guid RunId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    internal sealed record Rig(ClusterTimeTransportAdapter F, FdpEventBus Bus, FakeControl C, FakeUnsaved Q, RunModeChoice Choice, ClusterView View);

    /// <summary>A real adapter on a real bus with a run choice attached; the cluster is heard in <paramref name="state"/> (exercise <see cref="RunId"/>). ⭐ CE-1443 (R-1043): <paramref name="initialArmed"/> is the armed mode the cluster's MASTER was bootstrapped with
    /// (the first broadcast carries it) — there is no host default on the choice any more.</summary>
    internal static Rig With(ClusterState state, RunArmed initialArmed = RunArmed.Preview, UnsavedAnswer answer = UnsavedAnswer.Unchanged,
                             bool running = false, double clock = 0, bool withControl = true, string? inventoryScenario = "hill-attack",
                             bool runNotRecorded = false, bool recordLiveRunsOff = false, bool withDoor = false,
                             HostGatePolicy gatePolicy = HostGatePolicy.Operator, Action<string?>? cancelLoad = null)
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);   // ⭐ CE-1436 — the node's ONE cluster view; the rig advances it as ClusterSlave.Tick does
        var facade = new ClusterTimeTransportAdapter(bus, () => view, () => clock);
        var control = withDoor ? new FakeDoorControl() : new FakeControl();
        var unsaved = new FakeUnsaved { Answer = answer };
        var choice = facade.AttachRunChoice(withControl ? control : null, unsaved, gatePolicy: gatePolicy, cancelLoad: cancelLoad);
        var rig = new Rig(facade, bus, control, unsaved, choice, view);
        bus.Publish(new SwitchTimeModeEvent { TargetMode = running ? Fdp.ModuleHost.Time.TimeMode.Continuous : Fdp.ModuleHost.Time.TimeMode.Deterministic });
        if (inventoryScenario != null)
            bus.PublishManaged(new AssetInventoryUpdateEvent { LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(RunId), DateTime.UtcNow, TimeSpan.Zero, inventoryScenario) } });
        Hear(rig, state, runNotRecorded, recordLiveRunsOff, armed: Enum.Parse<ClusterArmedMode>(initialArmed.ToString()));   // the master's bootstrap armed mode, as its first broadcast says it
        return rig;
    }

    /// <summary>⭐ CE-4097 part two — what a host's cluster read model answers about the check rounds: observes or not, and the outcome per request id (filled by the test).</summary>
    internal sealed class FakeReads
    {
        public bool Observes = true;
        public readonly Dictionary<Guid, UnsavedCheckOutcome> Outcomes = new();
        public UnsavedCheckReads Reads => new(() => Observes, id => Outcomes.TryGetValue(id, out var o) ? o : null);
        /// <summary>The master "answers" the round the facade published last (<paramref name="changed"/> or, with null, a refusal).</summary>
        public void Answer(IEnumerable<CheckUnsavedIntent> asked, bool? changed)
        {
            foreach (var i in asked)
                Outcomes[i.RequestId] = changed is { } c
                    ? new UnsavedCheckOutcome(new UnsavedCheckResult(c, c ? new[] { 1 } : System.Array.Empty<int>()), null)
                    : new UnsavedCheckOutcome(null, UnsavedCheckOutcome.NotEditingReason);
        }
    }

    internal sealed record CheckRig(ClusterTimeTransportAdapter F, FdpEventBus Bus, FakeControl C, RunModeChoice Choice, FakeReads R, ClusterView View);

    /// <summary>⭐ CE-4097 part two — a REAL adapter on a real bus whose run choice asks the production <see cref="ClusterUnsavedChangesQuery"/> (the master's check round),
    /// reading its answer through <see cref="FakeReads"/>; the cluster is heard in <paramref name="state"/>.</summary>
    internal static CheckRig WithCheckRound(ClusterState state, RunArmed initialArmed = RunArmed.Live, string? loadedName = "hill-attack", bool observes = true)
    {
        var bus = new FdpEventBus();
        var view = new ClusterView(bus);
        var facade = new ClusterTimeTransportAdapter(bus, () => view, () => 0);
        var control = new FakeControl { LoadedScenarioName = loadedName };
        var reads = new FakeReads { Observes = observes };
        var choice = facade.AttachRunChoice(control, unsavedReads: reads.Reads);
        bus.PublishManaged(new AssetInventoryUpdateEvent { LocalExercises = new[] { new ExerciseInventoryItem((Fdp.Core.ExerciseId)(RunId), DateTime.UtcNow, TimeSpan.Zero, "hill-attack") } });
        bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, ExerciseId = (Fdp.Core.ExerciseId)(RunId), ArmedMode = Enum.Parse<ClusterArmedMode>(initialArmed.ToString()) });   // CE-1443: the master's bootstrap armed mode
        bus.SwapBuffers(); view.Update(); facade.Update(); bus.SwapBuffers();
        return new CheckRig(facade, bus, control, choice, reads, view);
    }

    /// <summary>One frame of the facade (<c>Update</c> between swaps), as the host runs it — delivers a check answer that has arrived.</summary>
    internal static void Frame(CheckRig rig) { rig.Bus.SwapBuffers(); rig.View.Update(); rig.F.Update(); rig.Bus.SwapBuffers(); }

    /// <summary>The cluster state changes (as the master's broadcast says), then the facade's frame runs.</summary>
    /// <remarks>⭐ CE-3341 — <paramref name="armed"/> is the cluster's armed mode the broadcast carries; <see langword="null"/> repeats what the view last held (a state change alone never moves it).</remarks>
    internal static void Hear(Rig rig, ClusterState state, bool runNotRecorded = false, bool recordLiveRunsOff = false, ClusterArmedMode? armed = null, ClusterArmedMode? lastLoad = null)
    {
        rig.Bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, ExerciseId = (Fdp.Core.ExerciseId)(RunId), RunNotRecorded = runNotRecorded, RecordLiveRunsOff = recordLiveRunsOff, ArmedMode = armed ?? rig.View.ArmedMode,
                                                             LastLoadMode = lastLoad ?? rig.View.LastLoadMode });
        rig.Bus.SwapBuffers();
        rig.View.Update();
        rig.F.Update();
        rig.Bus.SwapBuffers();
    }

    /// <summary>⭐ CE-1442 — the master's broadcast with the readiness facts the run gate reads (the view folds them as in production), then the facade's frame.</summary>
    internal static void HearGate(Rig rig, ClusterState state, string waitingFor = "", string errorReason = "", string loadProgress = "", bool clusterPlayReady = false, string lastLoadError = "")
    {
        rig.Bus.PublishManaged(new ClusterStateUpdateEvent { CurrentState = state, ExerciseId = (Fdp.Core.ExerciseId)(RunId), ArmedMode = rig.View.ArmedMode,
            WaitingFor = waitingFor, ErrorReason = errorReason, LoadProgress = loadProgress, ClusterPlayReady = clusterPlayReady, LastLoadError = lastLoadError });
        rig.Bus.SwapBuffers();
        rig.View.Update();
        rig.F.Update();
        rig.Bus.SwapBuffers();
    }

    /// <summary>The resume intents the facade published DURING <see cref="Hear"/>'s frame (its closing swap already exposed them — no second swap).</summary>
    internal static List<ResumeTimeIntent> Resumes(Rig rig) => rig.Bus.ReadManaged<ResumeTimeIntent>().ToList();

    /// <summary>Everything of type <typeparamref name="T"/> the facade published since the last look.</summary>
    internal static List<T> Sent<T>(Rig rig) => Sent<T>(rig.Bus);
    internal static List<T> Sent<T>(CheckRig rig) => Sent<T>(rig.Bus);
    internal static List<T> Sent<T>(FdpEventBus bus) { bus.SwapBuffers(); return bus.ReadManaged<T>().ToList(); }
}
