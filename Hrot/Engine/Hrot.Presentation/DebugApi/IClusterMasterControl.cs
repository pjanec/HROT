using System;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;

namespace Hrot.Presentation.DebugApi;

/// <summary>
/// ⭐⭐⭐ <c>R-3052</c>…<c>R-3055</c> — <b>the ONE way the debug surface drives the cluster: publish a master intent onto this host's
/// orchestration bus.</b> 📄 <c>docs/DESIGN_Http_Control_Through_The_Cluster_Master.md</c> §3.
/// </summary>
/// <remarks>
/// <para>⭐ On a node without the master the intent leaves through <c>ClusterOpEgressTranslator</c> (DDS); on the host that holds it
/// (the orchestrator, the editor's embedded core) the master reads the same bus. ⇒ ⛔ no route has an editor arm — the editor is a
/// one-node cluster.</para>
/// <para>⭐ Typed per intent, not "publish anything": the debug host may ask the master to act, never inject arbitrary events into a
/// node's control plane (the reason the per-intent delegates it replaces were narrow, kept).</para>
/// </remarks>
public interface IClusterMasterControl
{
    /// <summary>A cluster state change — the planner plans the way through the intermediate states (<c>R-3055</c>).</summary>
    void Transition(TransitionStateIntent intent);

    /// <summary>A replay seek round (<c>TargetWallTicks</c> after the replay's zero, <c>C9</c>).</summary>
    void SeekReplay(SeekReplayIntent intent);

    /// <summary>⭐ CE-3329 R-3058 — the replay session's time axis (Sim | Wall), for every host.</summary>
    void SetReplayAxis(SetReplayAxisIntent intent);

    /// <summary>⭐ CE-3329 §12n — set or clear the replay's loop range (a session setting of the master's replay clock), for every host.</summary>
    void SetReplayLoop(SetReplayLoopIntent intent);

    /// <summary>A storage operation (a scenario save, an export, …).</summary>
    void Storage(ExecuteStorageOpIntent intent);

    /// <summary>A named keyframe of the live recording (<c>R-3044</c>).</summary>
    void TakeCheckpoint(TakeCheckpointIntent intent);

    /// <summary>A restore of a named checkpoint.</summary>
    void RestoreCheckpoint(RestoreCheckpointIntent intent);

    /// <summary>⭐ <c>CE-4090</c> (AQ108 D14) — the cluster-wide run settings (<i>Record live runs</i>), held by the master, set from any host.</summary>
    void SetRunSettings(SetRunSettingsIntent intent);

    /// <summary>⭐⭐ <c>CE-4093</c> (AQ108 D20) — ask for a CHECK ROUND: does the scenario open for editing have unsaved changes? The answer comes back as the
    /// op's result (<c>ISubsystemDebugProvider.UnsavedCheck</c>); the master refuses it outside editing.</summary>
    void CheckUnsaved(CheckUnsavedIntent intent);

    /// <summary>The operator's cancel (<c>R-4004</c>).</summary>
    void Cancel(CancelOperationIntent intent);

    /// <summary>A cluster-wide diagnostic dump (<c>MD-006</c>).</summary>
    void Dump(ExecuteDiagnosticDumpIntent intent);

    /// <summary>⭐ <c>CE-4767</c> (DESIGN_Scenario_Regression §18 ED-1) — start or stop an EPISODE (a scenario or a course at a place; <c>EpisodeSpec</c>): the one issuer path beside the cluster panel (§29).</summary>
    void ManageEpisode(ManageEpisodeIntent intent);
}

/// <summary>⭐ The one implementation: every intent goes onto the host's orchestration bus.</summary>
public sealed class OrchestrationBusMasterControl : IClusterMasterControl
{
    private readonly Func<FdpEventBus?> _bus;

    /// <param name="bus">The host's orchestration bus, read at publish time (a host builds it in <c>Initialize</c>).</param>
    public OrchestrationBusMasterControl(Func<FdpEventBus?> bus) => _bus = bus ?? throw new ArgumentNullException(nameof(bus));

    public void Transition(TransitionStateIntent intent) => Bus.PublishManaged(intent);
    public void SeekReplay(SeekReplayIntent intent) => Bus.PublishManaged(intent);
    public void SetReplayAxis(SetReplayAxisIntent intent) => Bus.PublishManaged(intent);   // CE-3329
    public void SetReplayLoop(SetReplayLoopIntent intent) => Bus.PublishManaged(intent);   // CE-3329 §12n
    public void Storage(ExecuteStorageOpIntent intent) => Bus.PublishManaged(intent);
    public void TakeCheckpoint(TakeCheckpointIntent intent) => Bus.PublishManaged(intent);
    public void RestoreCheckpoint(RestoreCheckpointIntent intent) => Bus.PublishManaged(intent);
    public void SetRunSettings(SetRunSettingsIntent intent) => Bus.PublishManaged(intent);   // CE-4090 D14
    public void CheckUnsaved(CheckUnsavedIntent intent) => Bus.PublishManaged(intent);   // CE-4093 D20
    public void Cancel(CancelOperationIntent intent) => Bus.PublishManaged(intent);
    public void Dump(ExecuteDiagnosticDumpIntent intent) => Bus.PublishManaged(intent);
    public void ManageEpisode(ManageEpisodeIntent intent) => Bus.PublishManaged(intent);   // CE-4767 ED-1

    private FdpEventBus Bus => _bus() ?? throw new InvalidOperationException("The host's orchestration bus is gone (shut down).");

    /// <summary>
    /// ⭐ The ONE way a subsystem contributes <see cref="ISubsystemDebugProvider.Master"/>. ⚠ The bus is re-read on every access —
    /// subsystem buses are created in <c>Initialize</c> and nulled in <c>Shutdown</c>.
    /// </summary>
    public static Func<IClusterMasterControl?> Via(Func<FdpEventBus?> orchestrationBus)
    {
        if (orchestrationBus is null) throw new ArgumentNullException(nameof(orchestrationBus));
        var control = new OrchestrationBusMasterControl(orchestrationBus);
        return () => orchestrationBus() is null ? null : control;
    }
}
