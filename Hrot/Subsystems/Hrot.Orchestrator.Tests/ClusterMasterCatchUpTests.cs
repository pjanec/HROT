using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Orchestration.Handlers;
using Fdp.Toolkit.Time.Domain;
using Hrot.NED.Descriptors.Orchestration;
using ClusterState  = Hrot.NED.Descriptors.Orchestration.ClusterState;
using ClusterOpType = Hrot.NED.Descriptors.Orchestration.ClusterOpType;
using FdpNodeOpType = Fdp.Toolkit.Orchestration.NodeOpType;
using Xunit;

namespace Hrot.Orchestrator.Tests;

/// <summary>
/// ⭐⭐⭐ <c>C3</c> + <c>C7</c> (Q91 §4-M) — the master's <c>InSync</c> set and a late joiner's catch-up: a node joining a cluster
/// at rest is in sync at once; a node joining a RUNNING cluster is caught up by node ops addressed to it alone — reset to
/// Idle, the universal load parts (<c>IsCatchUp</c>, no scenario), the operating state — and is in sync after its answers;
/// operator rounds target in-sync nodes only; one attempt per node per cluster commit (K7).
/// </summary>
public sealed class ClusterMasterCatchUpTests
{
    private static ClusterConfiguration Config() => new()
    {
        MandatoryRoles = Fdp.Core.NodeRole.None,   // CE-3344: not a readiness suite — default roles would hold the latch closed with no nodes
        Mandatory = Array.Empty<string>(), HeartbeatTimeoutSeconds = 60f, TransactionHistoryCapacity = 10,
    };

    private static void Heartbeat(FdpEventBus bus, ClusterMaster master, params int[] nodeIds)
    {
        foreach (var id in nodeIds)
            bus.PublishManaged(new NodeHeartbeatEvent
            {
                NodeId = (Fdp.Core.NodeId)(id), SubsystemName = "TestNode",
                LocalStateId = (int)Fdp.Toolkit.Orchestration.ClusterState.Idle,
                WallTicksUtc = DateTimeOffset.UtcNow.Ticks,
            });
        bus.SwapBuffers();
        master.Tick();
        bus.SwapBuffers();
    }

    /// <summary>A joiner whose capability advert (Brain + MuscleGround — the all-in-one case) lands in the same frame as its first heartbeat.</summary>
    private static void HeartbeatWithMuscle(FdpEventBus bus, ClusterMaster master, int nodeId)
    {
        bus.PublishManaged(new NodeCapabilitiesEvent { NodeId = (Fdp.Core.NodeId)(nodeId), Capabilities = new[] { NodeRoleTokens.Brain, NodeRoleTokens.MuscleGround } });
        Heartbeat(bus, master, nodeId);
    }

    /// <summary>Drives the cluster to OperatingLive (no scenario ⇒ nothing parked), answering every prepare from every target.</summary>
    private static void GoLive(FdpEventBus bus, ClusterMaster master)
    {
        master.HandleClusterOpRequest(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState,
            PayloadJson = "{\"TargetState\":\"OperatingLive\"}",
        });
        master.Tick();
        bus.SwapBuffers();
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList());
        Assert.Equal(ClusterState.OperatingLive, master.CurrentClusterState);
    }

    private static void AnswerAll(FdpEventBus bus, ClusterMaster master, List<ExecuteNodeOpIntent> ops,
                                  OrchestrationStatusCode code = OrchestrationStatusCode.Success)
    {
        foreach (var op in ops.Where(o => o.Operation != FdpNodeOpType.CommitState))
            bus.PublishManaged(new NodeOpCompletedEvent
                { TransactionId = op.TransactionId, Operation = op.Operation, NodeId = op.TargetNodeId, StatusCode = code });
        bus.SwapBuffers();
        master.Tick();
        bus.SwapBuffers();
    }

    [Fact(Timeout = 10_000)]
    public void A_node_joining_a_cluster_at_rest_is_in_sync_at_once()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        Heartbeat(bus, master, 1, 2);
        Assert.Equal(new[] { 1, 2 }, master.InSyncNodeIds.OrderBy(x => x));
        Assert.Empty(master.CatchingUpNodeIds);
    }

    /// <summary>
    /// ⭐ A node joining while a load is PARKED (waiting for its files) is admitted: the parked load has not chosen its targets
    /// yet. 📐 Measured live: it was left out and caught up afterwards — fatal had it been the scenario's Brain.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void A_node_joining_while_a_load_is_parked_is_in_sync_and_takes_part()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        HeartbeatWithMuscle(bus, master, 1);   // CE-4087 — a scenario load needs its roles present
        master.HandleClusterOpRequest(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState,
            PayloadJson = "{\"TargetState\":\"OperatingLive\",\"ScenarioId\":\"s1\"}",
        });
        master.Tick();
        bus.SwapBuffers();
        Assert.NotNull(master.ParkedRequestId);

        Heartbeat(bus, master, 2);
        Assert.Contains(2, master.InSyncNodeIds);
    }

    private static ClusterConfiguration LobbyConfig() => new()
    {
        MandatoryRoles = Fdp.Core.NodeRole.None, Mandatory = Array.Empty<string>(), HeartbeatTimeoutSeconds = 60f, TransactionHistoryCapacity = 10,
        AdmissionPolicy = AdmissionPolicy.Lobby,
    };

    /// <summary>
    /// ⭐⭐ <c>CE-3346</c> (R-3072, AQ110 E) — under <see cref="AdmissionPolicy.Lobby"/> a node joining while a load is PARKED is NOT admitted into it: it is not in the load
    /// round's targets, waits in the roster not in sync, and is caught up (C7: staging, then Idle · universal load · operating state — to it alone) once the cluster operates.
    /// ⭐ The DEFAULT (<see cref="AdmissionPolicy.JoinTheLoadWhenParked"/>) is pinned by <see cref="A_node_joining_while_a_load_is_parked_is_in_sync_and_takes_part"/>.
    /// 🔴 Red-proof: <c>AdmitJoinedNode</c> ignoring the policy ⇒ node 2 is in sync at once and takes part in the load.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void Under_Lobby_a_node_joining_while_a_load_is_parked_waits_and_is_caught_up_once_the_cluster_operates()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, LobbyConfig());
        HeartbeatWithMuscle(bus, master, 1);
        master.HandleClusterOpRequest(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState,
            PayloadJson = "{\"TargetState\":\"OperatingLive\",\"ScenarioId\":\"s1\"}",
        });
        master.Tick();
        bus.SwapBuffers();
        var parked = master.ParkedRequestId;
        Assert.NotNull(parked);

        Heartbeat(bus, master, 2);                                   // joins while the load is parked
        Assert.DoesNotContain(2, master.InSyncNodeIds);              // ⭐ Lobby: not admitted into the parked load
        Assert.Contains(1, master.InSyncNodeIds);

        // the files are staged ⇒ the load resumes; its rounds must never name node 2
        bus.PublishManaged(new PrefetchDistributionCompletedEvent { RequestId = parked!.Value, ScenarioId = "s1", IsSuccess = true });
        bus.SwapBuffers(); master.Tick(); bus.SwapBuffers();
        var loadOps = new List<ExecuteNodeOpIntent>();
        for (var ops = bus.ReadManaged<ExecuteNodeOpIntent>().ToList(); ops.Count > 0 && loadOps.Count < 100; ops = bus.ReadManaged<ExecuteNodeOpIntent>().ToList())
        {
            loadOps.AddRange(ops);
            AnswerAll(bus, master, ops);
        }
        Assert.Equal(ClusterState.OperatingLive, master.CurrentClusterState);
        Assert.NotEmpty(loadOps);
        Assert.DoesNotContain(loadOps, o => o.TargetNodeId == 2);    // ⭐ not in the load round's targets
        Assert.DoesNotContain(2, master.InSyncNodeIds);

        // now the cluster operates: the lobby node is caught up — its files first, then the three prepares, to it alone
        var staging = bus.ReadManaged<ExecutePrefetchIntent>().Single(x => x.ActiveNodeIds.SequenceEqual(new[] { 2 }));
        Assert.Contains(2, master.CatchingUpNodeIds);
        bus.PublishManaged(new PrefetchDistributionCompletedEvent { RequestId = staging.RequestId, ScenarioId = "s1", IsSuccess = true });
        bus.SwapBuffers(); master.Tick(); bus.SwapBuffers();
        var catchUpOps = bus.ReadManaged<ExecuteNodeOpIntent>().ToList();
        Assert.NotEmpty(catchUpOps);
        Assert.All(catchUpOps, o => Assert.Equal(2, o.TargetNodeId));
        Assert.True(Assert.IsType<EditLoadHandlerPayload>(catchUpOps.First(o => o.Operation == FdpNodeOpType.PrepareLive).DomainPayload).IsCatchUp);

        AnswerAll(bus, master, catchUpOps);
        Assert.Contains(2, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
    }

    /// <summary>⭐ CE-3346 — at rest in Idle (nothing parked) BOTH policies admit at once; the policy only decides what happens to a joiner during a parked load.</summary>
    [Fact(Timeout = 10_000)]
    public void Under_Lobby_a_node_joining_a_cluster_at_rest_is_still_in_sync_at_once()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, LobbyConfig());
        Heartbeat(bus, master, 1, 2);
        Assert.Equal(new[] { 1, 2 }, master.InSyncNodeIds.OrderBy(x => x));
    }

    /// <summary>
    /// ⭐⭐⭐ The whole catch-up: node 2 joins a RUNNING cluster ⇒ not in sync; it receives — alone — Idle, a load marked
    /// <c>IsCatchUp</c> naming no scenario, then the operating state; after its three answers it is in sync. ⛔ Node 1 (in sync)
    /// receives none of it.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void A_node_joining_a_running_cluster_is_caught_up_alone_then_is_in_sync()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        Heartbeat(bus, master, 1);
        GoLive(bus, master);

        Heartbeat(bus, master, 2);
        Assert.DoesNotContain(2, master.InSyncNodeIds);

        // the catch-up started in that same tick (no scenario known ⇒ no staging step)
        var ops = bus.ReadManaged<ExecuteNodeOpIntent>().ToList();
        Assert.Contains(2, master.CatchingUpNodeIds);
        Assert.All(ops, o => Assert.Equal(2, o.TargetNodeId));
        Assert.Equal(new[] { FdpNodeOpType.PrepareState, FdpNodeOpType.CommitState, FdpNodeOpType.PrepareLive,
                             FdpNodeOpType.CommitState, FdpNodeOpType.PrepareState, FdpNodeOpType.CommitState },
                     ops.Select(o => o.Operation).ToArray());
        var load = Assert.IsType<EditLoadHandlerPayload>(ops[2].DomainPayload);
        Assert.True(load.IsCatchUp);
        Assert.False(load.IsWorldBoundary);   // ⭐ measured live: a boundary clear here destroyed the current world the joiner already held
        Assert.Null(load.ScenarioId);   // ⭐ K5′ — a late joiner never reads the scenario

        AnswerAll(bus, master, ops);
        Assert.Contains(2, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
    }

    /// <summary>
    /// ⭐⭐⭐ <c>CE-4087</c> (R-4014 / Q91 §4-K K6 — "a node not in sync never participates", in the step barrier too) — a SimHost that
    /// registers while the cluster RUNS (or restarts mid-run) is not in the step set while it is still being caught up, and is in
    /// it — with the roster republished to the clock — the moment its catch-up completes. 📐 Before, the barrier admitted it on its
    /// advert alone, so a node still loading gated every step; and nothing pinned that it entered the set at all.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void CE4087_A_node_joining_a_running_cluster_enters_the_step_set_when_it_is_in_sync_and_not_before()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        HeartbeatWithMuscle(bus, master, 1);                         // joins at rest ⇒ in sync at once
        GoLive(bus, master);
        Assert.Equal(new[] { 1 }, master.StepRoster().OrderBy(x => x));

        HeartbeatWithMuscle(bus, master, 2);                         // joins the RUNNING cluster: advert landed, catch-up in flight
        Assert.Contains(2, master.CatchingUpNodeIds);
        Assert.Equal(new[] { 1 }, master.StepRoster().OrderBy(x => x));   // ⭐ still being caught up ⇒ not in the barrier

        var ops = bus.ReadManaged<ExecuteNodeOpIntent>().Where(o => o.TargetNodeId == 2).ToList();
        bus.ReadManaged<SlaveNodeSetUpdatedEvent>().ToList();        // drop what was published so far
        AnswerAll(bus, master, ops);                                 // the catch-up completes ⇒ in sync

        Assert.Contains(2, master.InSyncNodeIds);
        Assert.Equal(new[] { 1, 2 }, master.StepRoster().OrderBy(x => x));   // ⭐ in sync ⇒ in the barrier
        bus.SwapBuffers(); master.Tick(); bus.SwapBuffers();         // and the clock is told (the roster is republished on change)
        Assert.Contains(bus.ReadManaged<SlaveNodeSetUpdatedEvent>(), e => e.SlaveNodeIds.SetEquals(new[] { 1, 2 }));
    }

    /// <summary>⭐ K7 — a failed catch-up is not retried within the same cluster commit; the node stays out of sync.</summary>
    [Fact(Timeout = 10_000)]
    public void A_failed_catch_up_is_not_retried_until_the_cluster_commits_again()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        Heartbeat(bus, master, 1);
        GoLive(bus, master);
        Heartbeat(bus, master, 2);
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList(), OrchestrationStatusCode.Failure);

        for (int i = 0; i < 3; i++) { master.Tick(); bus.SwapBuffers(); }
        Assert.DoesNotContain(2, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
        Assert.DoesNotContain(bus.ReadManaged<ExecuteNodeOpIntent>(), o => o.TargetNodeId == 2);
    }

    /// <summary>⭐ J1 — a trajectory through Idle reaches the whole roster and leaves every node that answered it in sync.</summary>
    [Fact(Timeout = 10_000)]
    public void A_round_through_Idle_reaches_every_node_and_resyncs_them()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        Heartbeat(bus, master, 1);
        GoLive(bus, master);
        Heartbeat(bus, master, 2);
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList(), OrchestrationStatusCode.Failure);   // stuck out of sync

        master.HandleClusterOpRequest(new ClusterOpRequest
        {
            RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState, PayloadJson = "{\"TargetState\":\"Idle\"}",
        });
        master.Tick();
        bus.SwapBuffers();
        var ops = bus.ReadManaged<ExecuteNodeOpIntent>().ToList();
        Assert.Contains(ops, o => o.TargetNodeId == 2);          // ⭐ the out-of-sync node is reached too
        AnswerAll(bus, master, ops);
        Assert.Equal(new[] { 1, 2 }, master.InSyncNodeIds.OrderBy(x => x));
    }

    // ── ⭐ CE-4873 — the ONLY holder of the world is never reset by a catch-up ───────────────────────────────────────────

    private static void Beat(FdpEventBus bus, ClusterMaster master, int nodeId, Fdp.Toolkit.Orchestration.ClusterState state, NodePhase phase)
    {
        bus.PublishManaged(new NodeHeartbeatEvent
        {
            NodeId = (Fdp.Core.NodeId)(nodeId), SubsystemName = "Editor", LocalStateId = (int)state, Phase = phase,
            WallTicksUtc = DateTimeOffset.UtcNow.Ticks,
        });
        bus.SwapBuffers();
        master.Tick();
        bus.SwapBuffers();
    }

    /// <summary>The editor alone: node 1 (Brain + MuscleGround) runs the cluster live, then is ejected (its frame went silent) — the cluster's world exists on node 1 only.</summary>
    private static ClusterMaster EditorAloneEjected(FdpEventBus bus)
    {
        var master = new ClusterMaster(bus, Config());
        HeartbeatWithMuscle(bus, master, 1);
        GoLive(bus, master);
        master.EjectNode(1);
        bus.ReadManaged<ExecuteNodeOpIntent>().ToList();
        Assert.DoesNotContain(1, master.InSyncNodeIds);
        return master;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4873</c> — the only node holding the world comes back reporting the cluster's state, played ⇒ re-admitted AS IT IS: no reset to Idle, no
    /// catch-up load (which would have emptied its world — 📐 measured on Windows: 1591 entities ⇒ 0, "in sync").
    /// 🔴 Red-proof: without <c>HoldsTheOnlyWorld</c> the master sends it Idle · a universal load · the state (the old C7).
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void CE4873_The_only_holder_of_the_world_is_readmitted_as_it_is_never_reset()
    {
        var bus = new FdpEventBus();
        using var master = EditorAloneEjected(bus);
        Beat(bus, master, 1, Fdp.Toolkit.Orchestration.ClusterState.OperatingLive, NodePhase.PlayReady);
        Assert.Contains(1, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
        Assert.DoesNotContain(bus.ReadManaged<ExecuteNodeOpIntent>(), o => o.TargetNodeId == 1);
        Assert.DoesNotContain(bus.ReadManaged<ExecutePrefetchIntent>(), x => x.ActiveNodeIds.Contains(1));
        Assert.False(master.IsInError);
    }

    /// <summary>⭐ <c>CE-4873</c> — while that node's own load still runs (it fell out mid-load), the master waits; once it reports played in the cluster's state, it is re-admitted.</summary>
    [Fact(Timeout = 10_000)]
    public void CE4873_The_only_holder_still_loading_is_waited_for_then_readmitted()
    {
        var bus = new FdpEventBus();
        using var master = EditorAloneEjected(bus);
        Beat(bus, master, 1, Fdp.Toolkit.Orchestration.ClusterState.LoadingLive, NodePhase.Loading);
        Beat(bus, master, 1, Fdp.Toolkit.Orchestration.ClusterState.LoadingLive, NodePhase.Loading);
        Assert.DoesNotContain(1, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
        Assert.DoesNotContain(bus.ReadManaged<ExecuteNodeOpIntent>(), o => o.TargetNodeId == 1);
        Assert.False(master.IsInError);

        Beat(bus, master, 1, Fdp.Toolkit.Orchestration.ClusterState.OperatingLive, NodePhase.PlayReady);
        Assert.Contains(1, master.InSyncNodeIds);
    }

    /// <summary>
    /// ⭐ <c>CE-4873</c> — the only holder comes back in ANOTHER state (here: Idle, its world gone) ⇒ the cluster ERROR (CE-3345: the world kept, Close is the
    /// way out) with the reason — ⛔ never a catch-up that reports an empty world "in sync".
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void CE4873_The_only_holder_out_of_the_clusters_state_is_the_cluster_error_not_an_empty_catch_up()
    {
        var bus = new FdpEventBus();
        using var master = EditorAloneEjected(bus);
        Beat(bus, master, 1, Fdp.Toolkit.Orchestration.ClusterState.Idle, NodePhase.Ready);
        Assert.True(master.IsInError);
        Assert.Contains("the only node holding the world", master.ErrorReason);
        Assert.DoesNotContain(1, master.InSyncNodeIds);
        Assert.Empty(master.CatchingUpNodeIds);
        Assert.DoesNotContain(bus.ReadManaged<ExecuteNodeOpIntent>(), o => o.TargetNodeId == 1 && o.Operation is FdpNodeOpType.PrepareState or FdpNodeOpType.PrepareLive or FdpNodeOpType.PrepareEdit);
    }

    /// <summary>⭐ <c>CE-4873</c> — with ANOTHER simulating node in sync the world can arrive by replication (K5′): the ordinary catch-up runs, unchanged.</summary>
    [Fact(Timeout = 10_000)]
    public void CE4873_With_another_simulating_node_in_sync_the_ordinary_catch_up_runs()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        HeartbeatWithMuscle(bus, master, 1);
        HeartbeatWithMuscle(bus, master, 2);
        GoLive(bus, master);
        master.EjectNode(2);
        bus.ReadManaged<ExecuteNodeOpIntent>().ToList();
        Beat(bus, master, 2, Fdp.Toolkit.Orchestration.ClusterState.OperatingLive, NodePhase.PlayReady);
        Assert.Contains(2, master.CatchingUpNodeIds);
        Assert.Contains(bus.ReadManaged<ExecuteNodeOpIntent>(), o => o.TargetNodeId == 2 && o.Operation == FdpNodeOpType.PrepareLive);
    }

    /// <summary>
    /// ⭐ <c>CE-3565</c> — the master tells the clock's put-back the moment it ACCEPTS a dry run's exit (Preview → Edit), before the round reaches any node;
    /// entering the preview does not. 🔴 Red-proof: drop the <c>DryRunExitAccepted</c> call ⇒ 0 calls.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void CE3565_AcceptingADryRunsExit_RaisesTheClocksPutBack_BeforeAnyNodeAnswers()
    {
        var bus = new FdpEventBus();
        using var master = new ClusterMaster(bus, Config());
        int calls = 0;
        master.DryRunExitAccepted = () => calls++;
        HeartbeatWithMuscle(bus, master, 1);
        void Ask(string target)
        {
            master.HandleClusterOpRequest(new ClusterOpRequest
            {
                RequestId = Guid.NewGuid(), OperationType = ClusterOpType.TransitionState, PayloadJson = "{\"TargetState\":\"" + target + "\"}",
            });
            master.Tick();
            bus.SwapBuffers();
        }
        Ask("OperatingEdit");
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList());
        Ask("OperatingPreview");
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList());
        Assert.Equal(ClusterState.OperatingPreview, master.CurrentClusterState);
        Assert.Equal(0, calls);                                  // entering is no exit

        Ask("OperatingEdit");
        Assert.Equal(1, calls);                                  // ⭐ at the accept — no node has answered yet
        AnswerAll(bus, master, bus.ReadManaged<ExecuteNodeOpIntent>().ToList());
        Assert.Equal(1, calls);
    }
}
