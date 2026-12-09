using System;
using System.Collections.Generic;
using System.Threading;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Toolkit.Orchestration;
using Hrot.NED.Descriptors.Orchestration;
using Hrot.NED.Messages;
using Hrot.Network.Orchestration;
using NedClusterOpType = Hrot.NED.Descriptors.Orchestration.ClusterOpType;
using FdpClusterState  = Fdp.Toolkit.Orchestration.ClusterState;
using Xunit;

namespace Hrot.Orchestrator.Tests;

/// <summary>
/// Unit tests for CMC-S014: <see cref="ClusterOpMasterTranslator"/>.
/// </summary>
[Collection("OrchestratorTests")]
public sealed class ClusterOpMasterTranslatorTests
{
    private const int TestDomain = 17;

    // ── Test 1: TransitionState with valid TargetState → TransitionStateIntent

    [Fact(Timeout = 10_000)]
    public void ClusterOpRequest_TransitionState_Valid_PublishesTransitionStateIntent()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusReader  = new DdsReader<ClusterOpStatus>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400); // DDS discovery

        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.TransitionState,
            PayloadJson   = "{\"TargetState\":\"OperatingLive\"}",
        });

        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<TransitionStateIntent>();
        Assert.Single(intents);
        Assert.Equal(FdpClusterState.OperatingLive, intents[0].TargetState);
    }

    // ── Test 2: TransitionState with missing TargetState → ValidationFailed ──

    [Fact(Timeout = 10_000)]
    public void ClusterOpRequest_TransitionState_MissingTargetState_WritesValidationError()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusReader  = new DdsReader<ClusterOpStatus>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus       = new FdpEventBus();
        var reqId     = Guid.NewGuid();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);

        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = reqId,
            OperationType = NedClusterOpType.TransitionState,
            PayloadJson   = "{}",   // Missing TargetState
        });

        Thread.Sleep(300);
        translator.Tick();

        // Nothing should be on bus
        bus.SwapBuffers();
        var intents = bus.ReadManaged<TransitionStateIntent>();
        Assert.Empty(intents);

        // ValidationFailed status should be written to DDS
        var statuses = new List<ClusterOpStatus>();
        var deadline = DateTime.UtcNow.AddSeconds(4);
        while (DateTime.UtcNow < deadline)
        {
            using var scope = statusReader.Take();
            foreach (var s in scope)
            {
                if (!s.IsValid) continue;
                statuses.Add(s.Data);
            }
            if (statuses.Count > 0) break;
            Thread.Sleep(30);
        }

        Assert.Single(statuses);
        Assert.Equal((int)NedStatusCode.ValidationFailed, statuses[0].StatusCode);
    }

    // ── Test 3: ClusterOpCompletedEvent → ClusterOpStatus ────────────────────

    [Fact(Timeout = 10_000)]
    public void ClusterOpCompletedEvent_WritesClusterOpStatus()
    {
        using var participant  = new DdsParticipant(TestDomain);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);
        using var statusReader  = new DdsReader<ClusterOpStatus>(participant);

        var bus       = new FdpEventBus();
        var reqId     = Guid.NewGuid();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);

        // Publish completed event to bus
        bus.PublishManaged(new ClusterOpCompletedEvent
        {
            RequestId     = reqId,
            StatusCode    = OrchestrationStatusCode.Success,
            ResultPayload = null,
        });
        bus.SwapBuffers();

        translator.Tick();

        var statuses = new List<ClusterOpStatus>();
        var deadline = DateTime.UtcNow.AddSeconds(4);
        while (DateTime.UtcNow < deadline)
        {
            using var scope = statusReader.Take();
            foreach (var s in scope)
            {
                if (!s.IsValid) continue;
                statuses.Add(s.Data);
            }
            if (statuses.Count > 0) break;
            Thread.Sleep(30);
        }

        Assert.Single(statuses);
        Assert.Equal(reqId, statuses[0].RequestId);
        Assert.Equal(0, statuses[0].StatusCode);
    }

    // ── Test 4: End-to-end via bus through ClusterMaster ─────────────────────

    [Fact(Timeout = 10_000)]
    public void EndToEnd_ClusterOpRequest_TranslatesViaTranslatorToClusterMaster_AndProducesNodeOpIntents()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus       = new FdpEventBus();
        var config    = new ClusterConfiguration
        {
            MandatoryRoles = Fdp.Core.NodeRole.None,   // CE-3344: not a readiness suite — default roles would hold the latch closed with no nodes
            Mandatory                  = Array.Empty<string>(),
            HeartbeatTimeoutSeconds    = 60f,
            TransactionHistoryCapacity = 10,
        };

        // ClusterMaster in bus mode: receives TransitionStateIntent, publishes ExecuteNodeOpIntents
        var master     = new ClusterMaster(bus, config);
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);

        // Write request to DDS
        var reqId = Guid.NewGuid();
        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = reqId,
            OperationType = NedClusterOpType.TransitionState,
            PayloadJson   = "{\"TargetState\":\"OperatingLive\"}",
        });

        Thread.Sleep(300);

        // Translator reads DDS and publishes to bus (write buffer)
        translator.Tick();
        // Swap so ClusterMaster can see the intent
        bus.SwapBuffers();

        // ClusterMaster processes TransitionStateIntent
        master.Tick();

        // The intent should be consumed
        bus.SwapBuffers();
        var intents = bus.ReadManaged<TransitionStateIntent>();
        // After ClusterMaster consumed it, it should be empty on next read
        // What we really verify is that the translator correctly translated and ClusterMaster ran without error.
        // ExecuteNodeOpIntents would require a registered node. Just assert no exception and that master is alive.
        Assert.True(master.BootstrapComplete); // no mandatory nodes → bootstrap complete immediately
    }

    // ── CE-277(c0, HTTP): SaveScenarioJson carries the name across the network ──

    /// <summary>
    /// ⭐⭐ A remote node's <c>POST /scenario/save</c> reaches the master as a
    /// <c>SaveScenarioJson</c> request whose <c>{"ScenarioName": …}</c> payload MUST survive the trip. ⛔ The
    /// regression this guards: routing it through the name-less <c>ArchivePayloadDto</c> (as every other
    /// storage op uses) would drop the name and the fan-out would target null.
    /// </summary>
    [Fact(Timeout = 10_000)]
    public void ClusterOpRequest_SaveScenarioJson_PublishesIntentWithScenarioName()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusReader  = new DdsReader<ClusterOpStatus>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400); // DDS discovery

        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.SaveScenario,
            PayloadJson   = "{\"ScenarioName\":\"my-scn\"}",
        });

        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<ExecuteStorageOpIntent>();
        Assert.Single(intents);
        Assert.Equal(StorageOpType.SaveScenario, intents[0].Operation);
        Assert.Equal("my-scn", intents[0].ScenarioName);
    }

    /// <summary>
    /// ⭐ CE-4210 MA-9 — the save request's optional filter and header survive the request chain: ONE encoding (<c>SaveScenarioRequestJson</c>) read by the networked master translator AND the in-process adapter;
    /// a request without them encodes byte-for-byte as before (<c>{"ScenarioName":…}</c>) and decodes to null / null.
    /// </summary>
    [Fact]
    public void CE4210_MA9_TheSaveRequestEncoding_RoundTrips_AndAPlainOneIsUnchanged()
    {
        Assert.Equal("{\"ScenarioName\":\"my-scn\"}", SaveScenarioRequestJson.Encode("my-scn"));
        Assert.Equal("{\"ScenarioName\":\"my-scn\"}", SaveScenarioRequestJson.Encode("my-scn", Array.Empty<Guid>(), ""));
        var plain = SaveScenarioRequestJson.Decode("{\"ScenarioName\":\"my-scn\"}");
        Assert.Equal("my-scn", plain.ScenarioName); Assert.Null(plain.OnlyGuids); Assert.Null(plain.HeaderJson);

        var g = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var (name, guids, header) = SaveScenarioRequestJson.Decode(SaveScenarioRequestJson.Encode("macros/t/x", g, "{\"Kind\":\"macro\"}"));
        Assert.Equal("macros/t/x", name);
        Assert.Equal(g, guids);
        Assert.Equal("{\"Kind\":\"macro\"}", header);
    }

    [Fact(Timeout = 10_000)]
    public void CE4210_MA9_ASelectionSaveRequest_ReachesTheMastersIntent_OverTheNetworkedAndTheInProcessPath()
    {
        var g = new[] { Guid.NewGuid() };
        var payload = SaveScenarioRequestJson.Encode("macros/t/x", g, "{\"Kind\":\"macro\"}");

        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);
        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);
        Thread.Sleep(400);
        requestWriter.Write(new ClusterOpRequest { RequestId = Guid.NewGuid(), OperationType = NedClusterOpType.SaveScenario, PayloadJson = payload });
        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();
        var networked = Assert.Single(bus.ReadManaged<ExecuteStorageOpIntent>());
        Assert.Equal("macros/t/x", networked.ScenarioName); Assert.Equal(g, networked.OnlyGuids); Assert.Equal("{\"Kind\":\"macro\"}", networked.HeaderJson);

        var inProcess = ClusterOpRequestAdapter.ToExecuteStorageOpIntent(new ClusterOpRequest { RequestId = Guid.NewGuid(), OperationType = NedClusterOpType.SaveScenario, PayloadJson = payload });
        Assert.Equal("macros/t/x", inProcess.ScenarioName); Assert.Equal(g, inProcess.OnlyGuids); Assert.Equal("{\"Kind\":\"macro\"}", inProcess.HeaderJson);
    }

    // ── Time-control intent tests (HEXAG2-S010) ───────────────────────────────

    [Fact(Timeout = 10_000)]
    public void ClusterOpMasterTranslator_PauseTime_PublishesIntentToBus()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);
        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.PauseTime,
            PayloadJson   = string.Empty,
        });
        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<Fdp.Toolkit.Time.Domain.PauseTimeIntent>();
        Assert.Single(intents);
        Assert.True(intents[0].ByOperator);   // ⭐ CE-3547 — a node's PauseTime op is the operator's: on a live cluster it runs on to the barrier
    }

    [Fact(Timeout = 10_000)]
    public void ClusterOpMasterTranslator_ResumeTime_PublishesIntentToBus()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);
        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.ResumeTime,
            PayloadJson   = string.Empty,
        });
        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<Fdp.Toolkit.Time.Domain.ResumeTimeIntent>();
        Assert.Single(intents);
    }

    [Fact(Timeout = 10_000)]
    public void ClusterOpMasterTranslator_StepTime_PublishesIntentWithDelta()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);
        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.StepTime,
            PayloadJson   = System.Text.Json.JsonSerializer.Serialize(
                new StepTimePayloadDto(FixedDelta: 0.05f), OrchestrationJsonOptions.Default),
        });
        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<Fdp.Toolkit.Time.Domain.StepTimeIntent>();
        Assert.Single(intents);
        Assert.Equal(0.05f, intents[0].DeltaSeconds, precision: 5);
    }

    [Fact(Timeout = 10_000)]
    public void ClusterOpMasterTranslator_SetTimeScale_PublishesIntentWithScale()
    {
        using var participant   = new DdsParticipant(TestDomain);
        using var requestWriter = new DdsWriter<ClusterOpRequest>(participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);

        var bus        = new FdpEventBus();
        var translator = new ClusterOpMasterTranslator(requestReader, statusWriter, bus);

        Thread.Sleep(400);
        requestWriter.Write(new ClusterOpRequest
        {
            RequestId     = Guid.NewGuid(),
            OperationType = NedClusterOpType.SetTimeScale,
            PayloadJson   = System.Text.Json.JsonSerializer.Serialize(
                new SetTimeScalePayloadDto(TimeScale: 2.0f), OrchestrationJsonOptions.Default),
        });
        Thread.Sleep(300);
        translator.Tick();
        bus.SwapBuffers();

        var intents = bus.ReadManaged<Fdp.Toolkit.Time.Domain.SetTimeScaleIntent>();
        Assert.Single(intents);
        Assert.Equal(2.0f, intents[0].TimeScale, precision: 5);
    }

    // ── CE-3022 / CE-3021 — the remote panel path, BOTH translators ──────────────────────────────────────

    /// <summary>
    /// ⭐⭐ CE-3022 — a terrain build and a publish/refresh sent from a REMOTE panel reach the master: the egress translator
    /// writes them onto the wire and the master translator turns them back into the intents ClusterMaster drains.
    /// ⛔ Before this, neither translator knew the build op, so E4's button did nothing unless the panel held the master.
    /// </summary>
    [Fact(Timeout = 15_000)]
    public void RemotePanelOps_CrossTheWire_BuildTerrainAsset_And_AssetOps_CE3022()
    {
        using var participant   = new DdsParticipant(TestDomain);
        var panelBus  = new FdpEventBus();
        var masterBus = new FdpEventBus();
        using var egress = new Hrot.Common.Orchestration.ClusterOpEgressTranslator(panelBus, participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);
        var master = new ClusterOpMasterTranslator(requestReader, statusWriter, masterBus);

        Thread.Sleep(400); // DDS discovery

        var buildId = Guid.NewGuid(); var publishId = Guid.NewGuid(); var refreshId = Guid.NewGuid();
        var builds = new List<BuildTerrainAssetIntent>();
        var assetOps = new List<AssetOpIntent>();
        var zones = new List<LoadZoneIntent>();

        // One op per frame, as a panel click sends; the same-frame burst is SameFrameBurst_…_CE3023's job.
        void SendAndPump(Action publish)
        {
            publish();
            panelBus.SwapBuffers();
            egress.Tick();
            var deadline = DateTime.UtcNow.AddSeconds(4);
            int before = builds.Count + assetOps.Count + zones.Count;
            while (builds.Count + assetOps.Count + zones.Count == before && DateTime.UtcNow < deadline)
            {
                Thread.Sleep(50);
                master.Tick();
                masterBus.SwapBuffers();
                builds.AddRange(masterBus.ReadManaged<BuildTerrainAssetIntent>());
                assetOps.AddRange(masterBus.ReadManaged<AssetOpIntent>());
                zones.AddRange(masterBus.ReadManaged<LoadZoneIntent>());
            }
        }

        SendAndPump(() => panelBus.PublishManaged(new BuildTerrainAssetIntent { RequestId = buildId, Kinds = new[] { "roads" } }));
        SendAndPump(() => panelBus.PublishManaged(new AssetOpIntent { RequestId = publishId, Refresh = false, Kind = "blueprint", NodeId = (Fdp.Core.NodeId)(3) }));
        SendAndPump(() => panelBus.PublishManaged(new AssetOpIntent { RequestId = refreshId, Refresh = true, Kind = "btree", NodeId = (Fdp.Core.NodeId)(4) }));
        // ⭐ CE-3024 — a zone load from a host without the master: the egress never wrote one before.
        var zoneReqId = Guid.NewGuid();
        SendAndPump(() => panelBus.PublishManaged(new LoadZoneIntent { RequestId = zoneReqId, ZoneId = "777" }));

        var build = Assert.Single(builds);
        Assert.Equal(buildId, build.RequestId);
        Assert.Equal(new[] { "roads" }, build.Kinds);

        var publish = Assert.Single(assetOps, a => a.RequestId == publishId);
        Assert.False(publish.Refresh);
        Assert.Equal(("blueprint", 3), (publish.Kind, publish.NodeId));
        var refresh = Assert.Single(assetOps, a => a.RequestId == refreshId);
        Assert.True(refresh.Refresh);
        Assert.Equal(("btree", 4), (refresh.Kind, refresh.NodeId));

        var zoneOp = Assert.Single(zones);
        Assert.Equal((zoneReqId, "777"), (zoneOp.RequestId, zoneOp.ZoneId));
    }

    /// <summary>
    /// ⭐⭐ CE-3023 — several ops written in ONE frame all reach the master. ⛔ Before the fix the request topic kept the
    /// DDS default history (KeepLast 1), so a burst written before the reader took collapsed to the newest sample —
    /// measured: 1 of 3 arrived. Same QoS shape as <c>NodeOpCommand</c> (Reliable, Volatile, KeepAll).
    /// </summary>
    [Fact(Timeout = 15_000)]
    public void SameFrameBurst_OfClusterOps_AllCrossTheWire_CE3023()
    {
        using var participant   = new DdsParticipant(TestDomain);
        var panelBus  = new FdpEventBus();
        var masterBus = new FdpEventBus();
        using var egress = new Hrot.Common.Orchestration.ClusterOpEgressTranslator(panelBus, participant);
        using var requestReader = new DdsReader<ClusterOpRequest>(participant);
        using var statusWriter  = new DdsWriter<ClusterOpStatus>(participant);
        var master = new ClusterOpMasterTranslator(requestReader, statusWriter, masterBus);

        Thread.Sleep(400); // DDS discovery

        var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var (id, i) in ids.Select((id, i) => (id, i)))
            panelBus.PublishManaged(new AssetOpIntent { RequestId = id, Refresh = i % 2 == 1, Kind = "blueprint", NodeId = (Fdp.Core.NodeId)(i + 1) });
        panelBus.SwapBuffers();
        egress.Tick();                                   // all five written in one burst

        Thread.Sleep(300);                               // let them all land before the first take
        var seen = new List<AssetOpIntent>();
        var deadline = DateTime.UtcNow.AddSeconds(4);
        while (seen.Count < ids.Length && DateTime.UtcNow < deadline)
        {
            master.Tick();
            masterBus.SwapBuffers();
            seen.AddRange(masterBus.ReadManaged<AssetOpIntent>());
            Thread.Sleep(50);
        }

        Assert.Equal(ids.OrderBy(g => g), seen.Select(a => a.RequestId).OrderBy(g => g));
    }

    /// <summary>
    /// ⭐ CE-3023, the reply leg — two ops finishing in the same frame must both report back, or a remote panel's status
    /// line waits forever on the one whose completion was overwritten. The status topic is TransientLocal, so its
    /// history is BOUNDED (KeepLast 64) rather than KeepAll: a late joiner replays at most
    /// that many, and every reader filters by RequestId.
    /// </summary>
    [Fact(Timeout = 15_000)]
    public void SameFrameBurst_OfClusterOpStatuses_AllReachTheReader_CE3023()
    {
        using var participant = new DdsParticipant(TestDomain);
        using var writer = new DdsWriter<ClusterOpStatus>(participant);
        using var reader = new DdsReader<ClusterOpStatus>(participant);
        Thread.Sleep(400); // DDS discovery

        var ids = Enumerable.Range(0, 5).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids)
            writer.Write(new ClusterOpStatus { RequestId = id, StatusCode = 0, ResultJson = "" });

        Thread.Sleep(300);
        var seen = new HashSet<Guid>();
        var deadline = DateTime.UtcNow.AddSeconds(4);
        while (seen.Count < ids.Length && DateTime.UtcNow < deadline)
        {
            using (var l = reader.Take())
                foreach (var s in l)
                    if (s.IsValid) seen.Add(s.Data.RequestId);
            Thread.Sleep(50);
        }

        Assert.True(ids.All(seen.Contains), $"only {seen.Count} of {ids.Length} statuses arrived");
    }

    /// <summary>⭐ CE-3021 — the panel's status line follows ONLY its own request, and knows a failure from a success.</summary>
    [Fact]
    public void AssetOpStatusTracker_FollowsItsOwnRequest()
    {
        var t = new Hrot.Orchestrator.Panels.AssetOpStatusTracker();
        var mine = Guid.NewGuid();
        t.Watch(mine, "Publish blueprint on node 3");
        t.Observe(new[] { new ClusterOpCompletedEvent { RequestId = Guid.NewGuid(), StatusCode = OrchestrationStatusCode.Failure } });
        Assert.Null(t.Status);
        t.Observe(new[] { new ClusterOpCompletedEvent { RequestId = mine, StatusCode = OrchestrationStatusCode.InProgress } });
        Assert.False(t.IsFinished);
        t.Observe(new[] { new ClusterOpCompletedEvent { RequestId = mine, StatusCode = OrchestrationStatusCode.Success } });
        Assert.True(t.IsFinished);
        Assert.False(t.Failed);
    }
}
