using System;
using System.Collections.Generic;
using CarKinem.Core;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Modules.Geographic;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Lifecycle;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.NetworkSpawning.Systems;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Hrot.Common.Systems;
using Hrot.Map.Common;
using Hrot.Map.Common.Translators;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Hrot.Network.Systems;
using Hrot.Network.Translators;
using Hrot.Common;
using Hrot.Common.Abstractions;
using Fdp.ModuleHost.Abstractions;
using Fdp.ModuleHost.Scheduling;
using Fdp.Network.Cyclone.Modules;
using Fdp.Network.Cyclone.Systems;
using Fdp.Toolkit.Navigation;
using FdpIDescriptorTranslator = Fdp.Interfaces.IDescriptorTranslator;
using DescriptorOwnershipMap    = Fdp.Toolkit.Replication.Services.DescriptorOwnershipMap;
using EDescriptorType           = Hrot.NED.Descriptors.EDescriptorType;

namespace Hrot.Network.Replication;

/// <summary>
/// Composite <see cref="IEcsModule"/> that bundles NED translator packs with their
/// tightly-coupled ECS systems (ghost lifecycle, dead-reckoning, cleanup) behind a
/// single module boundary.
///
/// <para><b>Role mapping:</b></para>
/// <list type="table">
///   <item>
///     <term><see cref="NodeRole.MuscleGround"/></term>
///     <description>Shared + kinematic packs; GhostCreationSystem; SmartEgressSystem; cleanup.</description>
///   </item>
///   <item>
///     <term><see cref="NodeRole.Map2D"/></term>
///     <description>Shared pack (the same ingress as every node — CE-1148); GhostCreationSystem; DeadReckoningSyncSystem (driveFromNetwork=true).</description>
///   </item>
///   <item>
///     <term><see cref="NodeRole.Brain"/></term>
///     <description>Shared + cognitive packs; GhostCreationSystem; SmartEgressSystem; cleanup.</description>
///   </item>
/// </list>
/// </summary>
[TickMode(TickPolicy.EveryFrame)]
public sealed class NedReplicationModule : INedReplicationModule
{
    public string Name => "NedReplication";
    public ExecutionPolicy Policy => ExecutionPolicy.Synchronous();

    // ── Role state ────────────────────────────────────────────────────────────
    private readonly NodeRole _role;
    private readonly bool _roleHasMuscle;
    private readonly bool _roleHasPlayer;
    private readonly bool _roleHasBrain;
    private readonly bool _driveFromNetwork;

    // ── DDS params (held for RegisterSystems) ─────────────────────────────────
    private readonly DdsParticipant?     _participant;
    private readonly NetworkEntityMap    _entityMap;
    private readonly FdpEventBus         _eventBus;
    private readonly NodeId                 _localNodeId;

    // ── Ghost lifecycle deps (IG role — GhostPromotionSystem) ─────────────────
    private readonly ITkbDatabase?         _tkbDb;
    private readonly EntityLifecycleModule? _lifecycleModule;
    [Fdp.Core.NotState("translator pack assigned once in ctor, never mutated")]
    private readonly IReadOnlyList<ITkbEntityTranslator>? _tkbEntityTranslators;
    private readonly BehaviorRegistry? _behaviorRegistry;   // ⭐ CE-3048 — the Brain hand-over starts behaviours by name
    // CE-288 (C2): self-heal sink — records a peer that missed the short phase-1 probe as !fdp.reliable-init.
    private readonly System.Action<int>? _onPeerUnsupported;

    // ── Translator lists ───────────────────────────────────────────────────────
    [Fdp.Core.NotState("translator pack assigned once in ctor, never mutated")]
    private readonly IEnumerable<INetworkTranslator> _sharedTranslators;
    [Fdp.Core.NotState("translator pack assigned once in ctor, never mutated")]
    private readonly IEnumerable<FdpIDescriptorTranslator>? _kinematicTranslators;
    // ⭐ AQ93 §14 G2 (R-4023) — a node that SERVES traffic reads the bodies' NavigationIntent (read-only): a vehicle handed to SUMO
    //   says so in its intent, and the shadow car is spawned where SUMO runs. Not built when the Muscle pack already reads it.
    [Fdp.Core.NotState("translator pack assigned once in ctor, never mutated")]
    private readonly IEnumerable<FdpIDescriptorTranslator>? _trafficTranslators;
    [Fdp.Core.NotState("translator pack assigned once in ctor, never mutated")]
    private readonly IEnumerable<FdpIDescriptorTranslator>? _cognitiveTranslators;

    // ── Reliable-init construction barrier (CE-283, §3a.4) ────────────────────
    // The creator waiter (a GLOBAL ELM participant: acks fast-mode entities immediately, holds a
    // reliable entity until its peers report Active) + the peer status egress/ingress. Present only
    // with a participant AND an ELM. The gateway is registered on every NED node so any node can be
    // creator (waits) or peer (reports) — symmetric.
    private const int RELIABLE_GATEWAY_MODULE_ID = 918273;
    private readonly NetworkGatewaySystem? _reliableGateway;
    private readonly INetworkTranslator? _reliableStatusEgress;
    private readonly INetworkTranslator? _reliableStatusIngress;

    // CE-291 (piece C, C5): the peer-side FAKE local-init participant. Holds a reliable ghost in
    // Constructing for a simulated navmesh/model-load window (no real subsystem exists — user steer
    // 2026-09-16), then acks. Off unless FDP_FAKE_INIT_FRAMES > 0, so production timing is unchanged.
    private const int SIMULATED_INIT_MODULE_ID = 918274;
    private readonly SimulatedInitReadinessParticipant? _simulatedInitParticipant;

    // CE-291 (piece C): the SHARED cluster-membership machinery, hosted here so EVERY ECS node gets it (the
    // node-centric gating — only CGF ingested capabilities + stamped peers — is obsolete, user 2026-09-16).
    // ⭐ The cache, the capability-ingest system, and the wait-set provider all sit on ONE cache instance the
    // factory shares with the gateway's C2 self-heal callback.
    private readonly Hrot.Network.Routing.SimpleClusterStateCache? _clusterCache;

    /// <summary>⭐ CE-1446 B1 — the node's cluster-state cache (membership ingest + reliable-init wait-set). The node's network factory adopts THIS one when it is configured for the node, so the
    /// ownership strategy / wait-set the entity-creation pack reads and the module that FILLS the cache are the same object.</summary>
    public Hrot.Network.Routing.SimpleClusterStateCache? ClusterCache => _clusterCache;
    private readonly Hrot.Network.Routing.ClusterCapabilityIngestSystem? _capabilityIngest;
    private readonly Fdp.Toolkit.Replication.Abstractions.IExpectedPeersProvider? _expectedPeers;

    /// <summary>CE-291: the reliable-init wait-set provider over this node's shared cluster cache. Non-null on a
    /// networked node (participant + cache present); the shared entity-creation wiring reads it uniformly so any
    /// node can be a reliable creator.</summary>
    public Fdp.Toolkit.Replication.Abstractions.IExpectedPeersProvider? ExpectedPeers => _expectedPeers;

    // ── Descriptor → ECS component mapping (Single Source of Truth) ───────────
    // Populated from FdpIDescriptorTranslator.TargetComponentIds during construction
    // so that OwnershipIngressSystem and DeferredTakeoverSystem can call
    // SetAuthority(entity, exactComponentId, bool) without try/catch.
    private readonly DescriptorOwnershipMap _descriptorOwnershipMap = new();

    /// <summary>⭐ CE-276 — the node's descriptor↔component ownership map (populated from the registered
    /// translators). Exposed so the ai-debug HTTP surface can name an entity's descriptors and resolve a
    /// transfer scope. Read-only handle; the module owns its lifetime.</summary>
    public DescriptorOwnershipMap DescriptorOwnershipMap => _descriptorOwnershipMap;

    // ── Pre-genesis routing translators (Brain egress / Muscle ingress) ────────
    private readonly DeferredTakeOwnershipEgressTranslator?  _dtoEgress;
    private readonly DeferredTakeOwnershipIngressTranslator? _dtoIngress;

    private CycloneNetworkCleanupSystem? _cleanupSystem;

    /// <summary>
    /// Ghost-creation system creates replica entities from incoming DDS samples.
    /// Exposed so Phase 4 can wire it into <c>ReplayLoadClusterOpHandler</c>.
    /// </summary>
    public GhostCreationSystem GhostCreationSystem { get; }

    /// <summary>
    /// Groups <see cref="GhostCreationSystem"/> under a lifecycle gate for replay control.
    /// Phase 4 <c>ReplayLoadClusterStateHandler</c> sets <see cref="NetworkLifecycleSystemGroup.Enabled"/>
    /// to <c>false</c> during replay playback to prevent ghost promotions.
    /// </summary>
    public NetworkLifecycleSystemGroup NetworkLifecycleGroup { get; }

    /// <summary>Exposes the <see cref="CycloneNetworkCleanupSystem"/> for composition-root afterSeek wiring.</summary>
    public CycloneNetworkCleanupSystem? CleanupSystem => _cleanupSystem;

    /// <inheritdoc/>
    /// <summary>
    /// ⛔⛔ <b>Returns <c>null</c> — this module owes the seek chain NOTHING.</b> 📄 <c>CE-259aq</c>.
    ///
    /// <para>⚠⚠ <b>It used to return a NON-NULL EMPTY LAMBDA</b> whose only statement was a commented-out
    /// <c>_cleanupSystem.ResetTracking()</c> — and <c>ResetTracking</c> exists in <b>zero</b> C# files,
    /// while <c>T-RMF-23</c> is ticked DONE in its tracker. 🔴 A non-null empty lambda is <b>strictly worse
    /// than null</b>: every downstream null-check passes and every rail asserting "the afterSeek callback is
    /// wired" is satisfied by a callback that does nothing.</para>
    ///
    /// <para>⭐ <b>The clear is NOT needed here.</b> 📐 Measured <c>2026-09-11</c>:
    /// <c>CycloneNetworkCleanupSystem.Execute</c> re-scans the whole world every frame and re-adds
    /// (<c>:44-62</c>), disposing only on a <c>DestructionOrder</c> event (<c>:65-104</c>) ⇒ its
    /// <c>_trackedEntities</c> SELF-HEALS after a seek. *(The "mass DISPOSE flood" its onboarding describes
    /// belonged to a liveness-scanning version of that system which no longer exists.)*</para>
    ///
    /// <para>⭐⭐ <b>The seek clear that IS needed goes elsewhere</b> — the ELM's in-flight queues, composed
    /// into the controller's <c>afterSeek</c> chain by the composition roots. 📄
    /// <c>docs/designs/replay-and-modules/DESIGN.md</c> §2.1m step 3.</para>
    /// </summary>
    public Action? AfterSeekCallback => null;

    /// <summary>
    /// Whether dead-reckoning is configured to run on all remote entities (<c>true</c>)
    /// or only on entities still in <c>EntityLifecycle.Ghost</c> state (<c>false</c>).
    /// <para>
    /// <c>true</c> for pure <see cref="NodeRole.Map2D"/>; <c>false</c> for
    /// combined roles that also own entities locally (e.g. <see cref="NodeRole.AllInOne"/>).
    /// </para>
    /// </summary>
    public bool DriveFromNetwork => _driveFromNetwork;

    /// <summary>
    /// Constructs the module for the given role.
    /// </summary>
    /// <param name="participant">Live DDS participant (may be <c>null</c> in headless tests).</param>
    /// <param name="role">Node role; must include at least one of MuscleGround, ImageGenerator, Brain, or AllInOne.</param>
    /// <param name="entityMap">Shared network entity map.</param>
    /// <param name="eventBus">Application event bus.</param>
    /// <param name="localNodeId">Local DDS node identifier.</param>
    /// <param name="domainId">DDS domain ID (unused in this version; reserved for future use).</param>
    /// <param name="behaviorRegistry">
    ///   Optional behavior registry forwarded to <see cref="CognitiveTranslatorPack"/> for
    ///   <c>EntityMissionEgressTranslator</c> and <c>EntityMissionIngressTranslator</c>.
    /// </param>
    /// <param name="tkbDb">
    ///   Optional TKB database needed by <see cref="GhostPromotionSystem"/> (ImageGenerator role).
    ///   When <c>null</c>, ghost promotion is disabled and entities remain in Ghost state.
    /// </param>
    /// <param name="lifecycleModule">
    ///   Optional <see cref="EntityLifecycleModule"/> that <see cref="GhostPromotionSystem"/>
    ///   uses to look up TKB templates for ghost-to-Constructing lifecycle transitions.
    ///   Required when <paramref name="tkbDb"/> is provided.
    /// </param>
    /// <param name="tkbEntityTranslators">
    ///   Optional translator list forwarded to <see cref="GhostPromotionSystem"/> so that
    ///   component injection uses the same translator instances as
    ///   <see cref="Fdp.Toolkit.NetworkSpawning.Systems.NetworkSpawningSystem"/> and
    ///   <see cref="Fdp.Toolkit.Lifecycle.Systems.BlueprintApplicationSystem"/>.
    /// </param>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="role"/> is not one of the supported replication roles
    /// (MuscleGround, ImageGenerator, Brain, AllInOne).
    /// </exception>
    public NedReplicationModule(
        DdsParticipant?       participant,
        NodeRole              role,
        NetworkEntityMap      entityMap,
        FdpEventBus           eventBus,
        int                   localNodeId,
        int                   domainId,
        BehaviorRegistry?     behaviorRegistry  = null,
        ITkbDatabase?         tkbDb             = null,
        EntityLifecycleModule? lifecycleModule  = null,
        IReadOnlyList<ITkbEntityTranslator>? tkbEntityTranslators = null,
        System.Action<int>?   onPeerUnsupported = null,
        Hrot.Network.Routing.SimpleClusterStateCache? clusterCache = null)
    {
        _onPeerUnsupported = onPeerUnsupported;   // CE-288 (C2): gateway self-heal sink.
        _clusterCache      = clusterCache;        // CE-291: shared cluster-state cache (ingest + wait-set).
        _participant     = participant;
        _role            = role;
        _entityMap       = entityMap  ?? throw new ArgumentNullException(nameof(entityMap));
        _eventBus        = eventBus   ?? throw new ArgumentNullException(nameof(eventBus));
        _localNodeId     = (Fdp.Core.NodeId)(localNodeId);
        _tkbDb           = tkbDb;
        _lifecycleModule = lifecycleModule;
        _tkbEntityTranslators = tkbEntityTranslators;
        _behaviorRegistry = behaviorRegistry;

        // Validate role
        _roleHasMuscle = role.HasFlag(NodeRole.MuscleGround);
        _roleHasPlayer     = role.HasFlag(NodeRole.Map2D);
        _roleHasBrain  = role.HasFlag(NodeRole.Brain);

        // ⭐⭐ R-4057 (CE-4013 D14) — EVERY networked ECS node replicates, whatever its role. 🔒 User, 2026-10-17: "i think it shoukd
        //   be enabled by default". ⛔ Was: the ctor refused any role without MuscleGround / Map2D / Brain (Traffic added by AQ93
        //   N1), so a Perception-only or NavigationSolver-only node could not boot networked. The role still gates INSIDE the
        //   module (the kinematic / cognitive packs, R-3015 "a ROLE gates inside it"); it never decides whether the module exists.
        //   📄 docs/DESIGN_Node_Roles_And_Policies.md §3.6.

        // driveFromNetwork = true when ONLY IG (no local physics)
        // driveFromNetwork = false when Muscle or AllInOne is present (local entities must not be overridden)
        _driveFromNetwork = !_roleHasMuscle && !_roleHasBrain;

        // Ghost creation — shared by all ingress translators + replay handler
        GhostCreationSystem = new GhostCreationSystem(entityMap);

        var lifecycleInnerSystems = new List<IEcsModuleSystem> { GhostCreationSystem };


        // ── Deferred Takeover — ROLE-INDEPENDENT (CE-142) ──
        // Executes a split-authority handover: claims the local ECS authority bits for any
        // descriptor grant addressed to this node, once the ghost finishes constructing.
        //
        // ⭐⭐⭐ CE-142 — this used to be gated on _roleHasMuscle. Measured: the class contains
        //   ZERO role logic; its only "Muscle" was a comment. Gating it on the role removed a
        //   capability from every other node, which R-138 forbids ("the ECS component ownership
        //   is transferrable per entity during entity lifetime … nodes should be equal").
        //   Delegation is "here is a grant, addressed to a node id" — node-agnostic in both
        //   directions. Role belongs on the POLICY (IOwnershipDistributionStrategy), never here.
        //
        // ⭐ Safe: ExecuteTakeover is doubly guarded — it self-filters on `ownerNodeId !=
        //   _localNodeId`, then checks HasComponentByTypeId per component, so a grant naming a
        //   component this node does not carry is skipped silently rather than throwing.
        //   A node nobody addresses a grant to pays one idle system.
        lifecycleInnerSystems.Add(new DeferredTakeoverSystem(_entityMap, _localNodeId, _descriptorOwnershipMap, _tkbDb));

        NetworkLifecycleGroup = new NetworkLifecycleSystemGroup(lifecycleInnerSystems.ToArray());

        // Build translator sets — deferred until RegisterSystems to allow null-participant
        // headless contexts to construct the module without creating DDS writers/readers.
        if (participant != null)
        {
            _sharedTranslators = SharedTranslatorPack.Create(
                participant, entityMap, localNodeId, eventBus, GhostCreationSystem);

            if (_roleHasMuscle)
                _kinematicTranslators = KinematicTranslatorPack.Create(
                    participant, entityMap, localNodeId: localNodeId);

            if (role.HasFlag(NodeRole.Traffic) && !_roleHasMuscle)
                _trafficTranslators = new FdpIDescriptorTranslator[]
                {
                    new Hrot.Map.Common.Replication.Ingress.NavigationIntentIngressTranslator(participant, entityMap, localNodeId),
                };

            if (_roleHasBrain)
                _cognitiveTranslators = CognitiveTranslatorPack.Create(
                    participant, entityMap,
                    behaviorRegistry,
                    GhostCreationSystem,
                    localNodeId: localNodeId);

            // ── DeferredTakeOwnership transport — ROLE-INDEPENDENT (CE-142) ──
            // ⭐⭐⭐ These were gated `_roleHasBrain` (egress) and `_roleHasMuscle` (ingress), i.e.
            //   "Brain publishes, Muscle receives" — a one-directional assumption baked into the
            //   TRANSPORT. Measured: neither class has role logic. The egress converts a
            //   DescriptorGrant into one DDS sample; the ingress already self-filters to entries
            //   whose NodeId equals the local node.
            //
            // 🔒 R-138: ownership is per-component, dynamic and transferable, and NodeRole is a
            //   convention, never a protocol restriction. Delegation must therefore work in EVERY
            //   direction — including a Muscle-originated entity handing its cognitive descriptors
            //   to a Brain node, which the old gating made silently impossible: the originator had
            //   no egress translator, so its grants were computed and then dropped with no error.
            //
            // ⭐ Role now selects only the POLICY (which grants are computed at all — see
            //   IOwnershipDistributionStrategy and CreateEntityRequestSystem's `_ownershipStrategy
            //   != null` lever). A node nobody addresses grants to pays two idle translators.
            _dtoEgress  = new DeferredTakeOwnershipEgressTranslator(participant, localNodeId: localNodeId);
            _dtoIngress = new DeferredTakeOwnershipIngressTranslator(
                participant, entityMap, GhostCreationSystem, localNodeId);

            // ── Reliable-init construction barrier (CE-283) ──
            // The gateway needs the ELM to register as a construction participant; the peer status
            // egress/ingress carry the Active-ack over DDS. Without an ELM (headless) there is no
            // construction pipeline, so the barrier does not exist.
            if (lifecycleModule != null)
            {
                _reliableGateway = new NetworkGatewaySystem(RELIABLE_GATEWAY_MODULE_ID, localNodeId, lifecycleModule,
                                                            onPeerUnsupported: _onPeerUnsupported);
                _reliableStatusEgress  = new PeerLifecycleStatusEgressSystem(participant, entityMap, localNodeId);
                _reliableStatusIngress = new PeerLifecycleStatusIngressTranslator(participant, entityMap, _reliableGateway, localNodeId);

                // CE-291 (C5): the peer-side FAKE local-init participant, opt-in via FDP_FAKE_INIT_FRAMES.
                // It holds a reliable ghost in Constructing for the simulated window, standing in for the
                // not-yet-real navmesh (muscle) / model-load (IG) waits. Off (unregistered) unless the env
                // asks for it, so it never changes production reliable-init timing.
                int fakeInitFrames = ParseFakeInitFrames();
                if (fakeInitFrames > 0)
                {
                    string label = _roleHasMuscle ? "navmesh" : "model-load";
                    _simulatedInitParticipant = new SimulatedInitReadinessParticipant(
                        SIMULATED_INIT_MODULE_ID, lifecycleModule, fakeInitFrames, label);
                }
            }
        }
        else
        {
            // Headless / test mode — no DDS translators
            _sharedTranslators    = System.Array.Empty<INetworkTranslator>();
            _kinematicTranslators = null;
            _cognitiveTranslators = null;
            _trafficTranslators   = null;
        }

        // CE-291 (piece C): the SHARED cluster-membership machinery. The wait-set provider works off the cache
        // for any node; the ingest system fills that cache from the durable capability/heartbeat topics and runs
        // on every ECS node (participant present). This replaces the CGF-only PollNetwork pumping so a SimHost /
        // IG / Stride creator sees its peers and engages the barrier (user ruling 2026-09-16, symmetric creators).
        if (_clusterCache != null)
        {
            _expectedPeers = new Hrot.Network.Routing.ClusterCacheExpectedPeersProvider(_clusterCache);
            if (participant != null)
            {
                var hbReader  = new CycloneDDS.Runtime.DdsReader<Hrot.NED.Descriptors.Orchestration.NodeHeartbeat>(participant);
                var capReader = new CycloneDDS.Runtime.DdsReader<Hrot.NED.Descriptors.Orchestration.NodeCapabilitiesTopic>(participant);
                var ctxReader = new CycloneDDS.Runtime.DdsReader<Hrot.NED.Descriptors.Orchestration.OrchestratorContextTopic>(participant);   // ⭐ C6
                _capabilityIngest = new Hrot.Network.Routing.ClusterCapabilityIngestSystem(hbReader, capReader, _clusterCache, ctxReader);
            }
        }

        // Populate DescriptorOwnershipMap from every translator's TargetComponentIds.
        // This is the Single Source of Truth for descriptor → ECS component ID mapping.
        PopulateDescriptorOwnershipMap();
    }

    public void RegisterSystems(ISystemRegistry registry)
    {
        // ── Ghost lifecycle systems (all roles) ─────────────────────────────
        registry.RegisterSystem(GhostCreationSystem);
        // ⭐ CE-3293 S2 — the lifecycle group's members (Tick runs them) go through the scheduler's one gate too.
        NetworkLifecycleGroup.RouteThrough(registry);

        // ── Reliable-init barrier: the creator waiter runs in the sim loop (CE-283) ──
        if (_reliableGateway != null)
            registry.RegisterSystem(_reliableGateway);

        // ── Reliable-init barrier: the peer-side fake local-init participant (CE-291, C5) ──
        if (_simulatedInitParticipant != null)
            registry.RegisterSystem(_simulatedInitParticipant);

        // ── Shared cluster-membership ingest (CE-291): fills the cache the wait-set reads, on EVERY node ──
        if (_capabilityIngest != null)
            registry.RegisterSystem(_capabilityIngest);

        // ── Translator routing systems ───────────────────────────────────────
        var allTranslators = new List<INetworkTranslator>(_sharedTranslators);
        if (_roleHasMuscle && _kinematicTranslators != null)
            allTranslators.AddRange(_kinematicTranslators);
        if (_roleHasBrain && _cognitiveTranslators != null)
            allTranslators.AddRange(_cognitiveTranslators);
        if (_trafficTranslators != null)
            allTranslators.AddRange(_trafficTranslators);
        // The peer status egress (publishes Active) + creator status ingress (drives the gateway) are
        // routed by Direction like any other translator. CE-283 §3a.4.
        if (_reliableStatusEgress != null)  allTranslators.Add(_reliableStatusEgress);
        if (_reliableStatusIngress != null) allTranslators.Add(_reliableStatusIngress);

        // DeferredTakeOwnership translators are inserted FIRST on Muscle (ingress before EntityMaster)
        // and added at the end on Brain (egress after cognitive pack).
        var ingressTranslators = new List<INetworkTranslator>(allTranslators.Count + 1);
        if (_dtoIngress != null) ingressTranslators.Add(_dtoIngress);
        foreach (var t in allTranslators)
        {
            if ((t.Direction & TranslatorDirection.Ingress) != 0)
                ingressTranslators.Add(t);
        }

        var egressTranslators = new List<INetworkTranslator>(allTranslators.Count + 1);
        foreach (var t in allTranslators)
        {
            if ((t.Direction & TranslatorDirection.Egress) != 0)
                egressTranslators.Add(t);
        }
        if (_dtoEgress != null) egressTranslators.Add(_dtoEgress);


        // ⭐⭐ CE-1148 S1 (docs/DESIGN_Node_Roles_And_Policies.md §3.5, R-3015) — ONE ingress path on every node. A pure IG used to skip
        //   this and poll a second, hand-kept list (EntityStatesIngressPack), which had to be grown by hand for every new pair and missed
        //   several (manual drive, weapon tasks, fire events, and the ownership yield — seam ⑥). Its readers here were built and never
        //   polled. The "self-ghosting" reason concerned a node that SIMULATES entities reading a second EntityMaster reader; one list
        //   means one reader per topic on every node.
        if (_participant != null)
        {
            registry.RegisterSystem(new CycloneNetworkIngressSystem(ingressTranslators.ToArray()));
            registry.RegisterSystem(new CycloneEgressSystem(egressTranslators.ToArray()));
            // ⭐ CE-3427 N-1 (docs/DESIGN_Egress_Change_Detection.md §7) — EVERY networked node can send its state egress off the main
            //   thread, by construction: the launch sits beside the egress every node composes here. ⚠ An experiment, OFF on every node by
            //   default: FDP_EGRESS_OFFFRAME=1 (the process) or POST /diagnostics/egress {"mode":"offframe"} (that node, at runtime).
            //   ⛔ Was registered for the SimHost alone (MuscleRoleInputs) — O-G is WHICH node is switched on first, not which can be.
            registry.RegisterSystem(new Fdp.Network.Cyclone.Egress.EgressPipelineLaunchSystem());
        }

        // ⭐⭐ CE-3053 — sub-entity cleanup on EVERY node, as the replication design makes it (REPL-DESIGN §4.4, §5.2: replication
        //    infrastructure, PostSimulation). 🔴 It was registered only for a PURE IG, so on SimHost and CGF a unit's children —
        //    weapon mounts, EQS carriers, sensors — outlived it forever (EqsSensorConfigIngressTranslator relied on it). Found
        //    when CE-3038 gave every seeing unit a visual sensor child and SubEntityCascadeDestroyTests stopped passing vacuously.
        //    ⭐⭐ CE-4982 — MOVED to the shared EntityCreationPack (EntityCreation.PartCleanupSystem): the offline editor composes no NED module and
        //    so never ran it (a deleted unit's parts lived on). ⛔ Not registered here as well — two would be two owners of one rule.

        // ── Dead reckoning: EVERY node, regardless of role (CE-211) ──────────
        // Holding a usable position for entities this node does not own is what lets the network
        // publish sparsely; it is not presentation. This used to sit inside the two ImageGenerator
        // arms above with a hard-coded `driveFromNetwork: false`, while the ctor had already
        // computed the correct value at _driveFromNetwork and exposed it as a property nothing
        // read — a node that owned nothing therefore got the narrowed ghost-only behaviour it did
        // not want, and a node with no IG flag got no smoothing at all. The predicate is about
        // OWNERSHIP ("this node owns nothing"), never about what the node renders, and it is
        // character-for-character the one the (since removed, R-4095) BDC replication module used.
        // 📄 docs/DESIGN_Dead_Reckoning.md rule R1 + §5.1.
        registry.RegisterSystem(new DeadReckoningSyncSystem(_driveFromNetwork));

        // ── Ownership RECEIVE — EVERY node (CE-276 unification) ──────────────
        // Applies an incoming OwnershipUpdate: DescriptorOwnership.Map + AuthorityMask, and — for the
        // EntityMaster descriptor — the PrimaryOwnerId mirror (OQ12). Previously registered only on
        // pure-Brain + pure-IG, so a MUSCLE received the wire ingress but never APPLIED it and could not
        // receive an EntityMaster transfer (measured live 2026-09-15). Now role-independent so every NED
        // host can receive. Consuming this node's OWN takeover loopback is idempotent (isAuth = NewOwner
        // == local, same SetAuthority/SetOwner the takeover already did).
        registry.RegisterSystem(new OwnershipIngressSystem(_entityMap, _localNodeId, _descriptorOwnershipMap));

        // ── Record recompute — EVERY node (R-159, ownership build S5) ────────
        // After every OwnershipUpdate this node sees, and on creation/promotion (ConstructionOrder), the record of
        // each descriptor is made to agree with the claim — except a granted descriptor still in its F7 window
        // (OutgoingGrantsPending). 📄 docs/DESIGN_Ownership_Groups_And_Grants.md §5.6 S5.
        registry.RegisterSystem(new OwnershipRecomputeSystem(_entityMap, _localNodeId, _descriptorOwnershipMap));

        // ── Partial-owner reclaim — EVERY node (R-167, ownership build S7) ───
        // When a node leaves (ClusterCapabilityIngestSystem raises NodeDeparted from its heartbeat going not-alive),
        // every key whose record names it returns to the entity's primary owner, and a grant whose target left before
        // taking over is taken back by its creator — a direct call on every node, no message.
        // 📄 docs/DESIGN_Ownership_Groups_And_Grants.md §5.3, §5.6 S7.
        registry.RegisterSystem(new PartialOwnerReclaimSystem(_localNodeId, _descriptorOwnershipMap));

        // ── Brain hand-over — Brain nodes (CE-3048, V7) ──────────────────────
        // A node that GAINS a unit's dtBrainIntent (grant, debug transfer, failover reclaim — all through OwnershipApplier)
        // runs what the previous owner published (BrainIntentIngressTranslator keeps it). 📄 Sensors_And_Doctrine §7.7.
        if (_roleHasBrain && _behaviorRegistry != null)
            registry.RegisterSystem(new Fdp.Toolkit.Behavior.Systems.BrainHandOverSystem(
                _behaviorRegistry, Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey((long)EDescriptorType.dtBrainIntent, 0)));

        // ── Ownership transfer INITIATION — EVERY node (CE-276) ──────────────
        // The push/hand-away counterpart of DeferredTakeoverSystem. Any node may hand an entity
        // (or a subset of its descriptors) it owns to another node; the system is a no-op on a
        // node that owns none of the requested descriptors, so it is safe to register everywhere.
        registry.RegisterSystem(new OwnershipTransferInitiationSystem(_entityMap, _localNodeId, _descriptorOwnershipMap));

        // ── Role-specific systems ────────────────────────────────────────────
        if (_roleHasMuscle || _roleHasBrain)
            registry.RegisterSystem(new SmartEgressSystem());

        // ── Ghost destruction (pure-Brain only) ─────────────────────────────────
        // Brain role receives entities from remote Muscle nodes as ghosts; when the remote
        // owner destroys an entity, EntityMasterIngressTranslator publishes DestroyEntityCommand
        // on the local event bus — GhostDestructionSystem consumes it and purges the ghost.
        //
        // For AllInOne, entities are locally-owned and must go through NetworkSpawningSystem's
        // TearDown lifecycle when destroyed. If GhostDestructionSystem ran here too, it would
        // consume the DestroyEntityCommand first and bypass TearDown, skipping EntityMaster
        // DISPOSE publication to DDS (and thus the IG ghost would never be removed).
        // ── LocalAuthorityYieldSystem (EVERY NED host) ───────────────────────
        // ⭐⭐ CE-508 — whichever node creates an entity and grants a group away gives up that group's claim the
        //    same way (push-only ownership, docs/DESIGN_Ownership_Groups_And_Grants.md §5.6 S2). It used to be
        //    pure-Brain only, with no recorded reason (Q79 §0.2 F15). It acts only on grants addressed to OTHER
        //    nodes, so a node that grants nothing is unaffected. (OwnershipIngressSystem is role-independent
        //    too — CE-276.)
        registry.RegisterSystem(new LocalAuthorityYieldSystem(_entityMap, _localNodeId, _descriptorOwnershipMap));



        // ── Ghost promotion — ROLE-INDEPENDENT ───────────────────────────────
        // ⭐⭐⭐ CE-155. This registration used to exist TWICE, each behind a role gate: once inside
        //   the pureIgRole block and once behind `_roleHasMuscle`. Pure-Brain (CGF) matched NEITHER,
        //   so a CGF that RECEIVES a ghost it did not spawn never promoted it — the ghost kept only
        //   its replicated network components and never gained its TKB projection.
        //
        // 📐 MEASURED 2026-09-01 (MissionToMovementChainProbe): SimHost spawns a tank, CGF receives
        //   the ghost, a MoveToLocation MissionControlRequest is ACKed and lands correctly as
        //   MissionPlanQueue{Phase 0/1} + ActiveMissionPlan{BehaviorName="MoveToLocation"} on the CGF
        //   ghost — and then nothing happens, forever. The CGF ghost carried 12 components and NONE
        //   of the brain tier; MissionAdapterSystem queries `MissionPlanQueue AND BehaviorState`, so
        //   the missing BehaviorState made it a silent zero-iteration loop. The whole cognitive chain
        //   (tactical intent → behaviour → BTree → LocomotionChannel → NavigationIntent → NavState →
        //   kinematics) never started. Meanwhile the SimHost copy of the same entity had all 35
        //   components including the entire brain tier — the tiers were exactly inverted.
        //
        // 🔒 Q65-B (Architect_Question_65_Entity_Genesis_Uniformity.md §4) prescribes precisely this:
        //   "collapse the two role-gated sites into ONE registration valid for ANY role, once _tkbDb
        //   and _lifecycleModule are present."
        //
        // ⚠ Q65-B also said to sequence this AFTER Q65-A′, because "before A′, pure-Brain promotion
        //   is dead code". That caveat's PREMISE — Q65 obstacle 2b's "pure-Brain spawns rather than
        //   receives" — is superseded by R-138 (2026-09-01, later than both): every ECS node can
        //   create entities, nodes are equal, and NodeRole is a convention rather than a protocol
        //   restriction. A Brain node receiving a ghost of an entity another node originated is
        //   therefore a normal configuration, not dead code, and gating promotion on the role
        //   removes a capability — which Q65 section 0's governing ruling forbids without exception.
        //
        // ⛔ HONEST SCOPE: this turns NO test green on its own. Measured 2026-09-01, before and
        //   after: the same 9 reds in the cluster suite. Ghost promotion is only the first of three
        //   pieces — see CE-142 for the delegation transport and the tracker for the remaining
        //   POLICY half (nothing computes Brain-ward grants yet). An earlier version of this comment
        //   claimed the caveat was refuted by the movement test's behaviour; that argument was
        //   circular, because that test reaches CGF through a spawn hook the design excludes.
        //
        // ⭐ Safe by tkb-1/DESIGN.md §6.5b gate ②: every translator guards each write with
        //   IsComponentTypeRegistered<T>(), so widening the ROLE gate cannot write a component a host
        //   never registered. The per-host lever is the REGISTRATION SET, never the role.
        //
        // ⚠ The two null guards remain the real (and silent) per-host lever — a role that supplies no
        //   TKB database still skips promotion with no diagnostic. Not converted to a throw here:
        //   which hosts pass null has not been measured.
        // ⛔⛔⛔ REMOVED BY P2, 2026-09-11 — GHOST PROMOTION IS REGISTERED BY `EntityCreationPack` NOW.
        //   📄 docs/DESIGN_Role_Affinity_Ownership.md §3.7 · §6 step 0a. ⭐ The concerns had been bundled
        //   by LIFECYCLE ADJACENCY, not by subject: ghost CREATION (`GhostCreationSystem`, still
        //   registered above, still on `IReplicationModule`) is genuinely a NETWORK concern; ghost
        //   PROMOTION applies the TKB template and consumes the translator list — a SIMULATION concern
        //   that had no business living in one network implementation.
        //
        //   🔴 It was already a defect independent of that design: the BDC replication module (removed since,
        //     R-4095) registered `GhostCreationSystem` and NO promotion, so a BDC node's ghosts were never
        //     promoted. ⭐ The move closed that as a side effect.
        //
        //   ⚠⚠ THE WHOLE POINT OF THE ONE-COMMIT RULE IS HERE: the add and this removal ship together, or
        //     promotion runs TWICE per frame. It is now also structural — `GhostPromotionSystem` carries
        //     `[SingleInstance]`, so re-adding a registration here throws at `BeginRun()`.
        //
        //   ⭐ WHAT THIS ALSO DELETED, deliberately: the `if (_tkbDb != null && _lifecycleModule != null)`
        //     guard. The comment above it called that "the real (and silent) per-host lever — a role that
        //     supplies no TKB database still skips promotion with no diagnostic", and admitted "which
        //     hosts pass null has not been measured". ⇒ in the pack both are REQUIRED inputs
        //     (`EntityCreationContext.Validate` throws), so the lever cannot exist and the unmeasured
        //     question cannot recur.
        //
        //   ⚠ And this SUPERSEDES the Q65-B change of 2026-09-01, which collapsed two role-gated
        //     registrations here into one un-gated one. That was correct for where the code sat; §3.7
        //     says the relocation is the end state and the earlier change "disappears" with it.
        //
        // ── Cleanup systems (all roles) ──────────────────────────────────────
        var allCleanupTranslators = new List<FdpIDescriptorTranslator>(allTranslators.OfType<FdpIDescriptorTranslator>());
        if (_dtoIngress != null) allCleanupTranslators.Add(_dtoIngress);
        if (_dtoEgress  != null) allCleanupTranslators.Add(_dtoEgress);
        _cleanupSystem = new CycloneNetworkCleanupSystem(allCleanupTranslators);
        registry.RegisterSystem(_cleanupSystem);
        registry.RegisterSystem(new DisposalMonitoringSystem(_entityMap));
    }

    // ── DescriptorOwnershipMap population ────────────────────────────────────

    // CE-291 (C5): the simulated local-init window, in frames, from FDP_FAKE_INIT_FRAMES.
    // ≤0 / unset / unparseable ⇒ 0 ⇒ the fake participant is not registered (production timing intact).
    private static int ParseFakeInitFrames()
    {
        var raw = EnvVars.Read(EnvVars.FdpFakeInitFrames);
        return int.TryParse(raw, out var n) && n > 0 ? n : 0;
    }

    private void PopulateDescriptorOwnershipMap()
    {
        foreach (var t in _sharedTranslators.OfType<FdpIDescriptorTranslator>())
            _descriptorOwnershipMap.RegisterFromTranslator(t.DescriptorOrdinal, t.TargetComponentIds);
        if (_kinematicTranslators != null)
            foreach (var t in _kinematicTranslators)
                _descriptorOwnershipMap.RegisterFromTranslator(t.DescriptorOrdinal, t.TargetComponentIds);
        if (_cognitiveTranslators != null)
            foreach (var t in _cognitiveTranslators)
                _descriptorOwnershipMap.RegisterFromTranslator(t.DescriptorOrdinal, t.TargetComponentIds);
        if (_trafficTranslators != null)
            foreach (var t in _trafficTranslators)
                _descriptorOwnershipMap.RegisterFromTranslator(t.DescriptorOrdinal, t.TargetComponentIds);

        // ⭐ S3 — the explicit dtWorldPos / dtNavigationStatus mappings moved INTO NedOwnershipGroupBinding.Apply
        //   (below), so the binding is the ONE source of every group descriptor and the grant strategy can read
        //   the same lists without a module instance. 📄 docs/DESIGN_Ownership_Groups_And_Grants.md §5.6 S3.

        // ⭐⭐⭐ OQ12 / CE-275 ④ — BDC compliance: the EntityMaster descriptor DEFINES entity /
        // primary (save) ownership. Record its ordinal so the transport-agnostic
        // OwnershipIngressSystem can mirror an incoming EntityMaster OwnershipUpdate into the
        // network-agnostic NetworkAuthority.PrimaryOwnerId (the save-gate fact) — without the
        // toolkit ever naming "EntityMaster". This is the compliant receive-side of a primary-
        // ownership transfer, which may originate from an EXTERNAL system handing us an entity.
        // 📄 docs/DESIGN_Distributed_Scenario_Persistence.md §6c.
        _descriptorOwnershipMap.PrimaryOwnerDescriptorOrdinal = (long)EDescriptorType.dtEntityMaster;

        // ⭐⭐ Ownership groups (DESIGN_Ownership_Groups_And_Grants.md §2, step S1) — LAST, after every mapping.
        NedOwnershipGroupBinding.Apply(_descriptorOwnershipMap, _localNodeId);
    }

    public void Tick(ISimulationView view, float dt)
    {
        ContributeDescriptorPairings(view);

        NetworkLifecycleGroup.ExecuteGroup(view, dt);
    }

    /// <summary>⭐ Set once, on the first tick that hands this module a world.</summary>
    [Fdp.Core.NotState("one-shot idempotent registration of pairings into world map on first tick")]
    private bool _contributedDescriptorPairings;

    /// <summary>
    /// ⭐⭐⭐ <b><c>AX-022</c> — publishes this module's descriptor↔component pairings into the WORLD, so the
    /// attribute apply path sees everything this module knows.</b>
    ///
    /// <para>📄 <c>docs/blueprints/Architect_Question_59_…md</c> §13.6.</para>
    ///
    /// <para>🔴 <b>The gap this closes.</b> <c>AX-019</c> made the FDP attribute path resolve descriptor
    /// ordinals from a PER-WORLD <see cref="DescriptorOwnershipMap"/>, contributed by
    /// <c>CycloneEgressSystem</c> — i.e. from the <b>egress</b> translators only. ⛔ This module knows more:
    /// its shared, kinematic and cognitive packs include <b>ingress</b> translators that also declare
    /// <c>TargetComponentIds</c>. ⇒ ⚠ a component covered only by an ingress-side declaration would have been
    /// invisible to the attribute path, and a write to it would never have been marked for republication —
    /// the <c>AX-015</c> failure mode, reached by a different route.</para>
    ///
    /// <para>⭐⭐ <b>Additive, so ORDER DOES NOT MATTER.</b> <c>ContributeTranslators</c> merges, and
    /// <c>RegisterFromTranslator</c> is idempotent per (ordinal, component) pair ⇒ this module and every
    /// egress system can contribute in any order, any number of times, and the result is their union.</para>
    ///
    /// <para>⚠⚠ <b>What this deliberately does NOT do: collapse the two instances into one.</b>
    /// <see cref="_descriptorOwnershipMap"/> stays private and stays the one handed to
    /// <c>OwnershipIngressSystem</c>, <c>DeferredTakeoverSystem</c> and <c>LocalAuthorityYieldSystem</c> at
    /// CONSTRUCTION — before any world exists. ⛔ Rewiring those three to resolve from the world would change
    /// how <b>authority</b> is decided, which is far more load-bearing than the tidiness it would buy. ⭐ The
    /// real hazard was the world's map being a SUBSET; that is what is fixed. 📌 Two instances holding the
    /// same knowledge is cosmetic — one holding LESS was not.</para>
    /// </summary>
    private void ContributeDescriptorPairings(ISimulationView view)
    {
        if (_contributedDescriptorPairings) return;
        if (view is not EntityRepository repo) return;   // ⭐ the established pattern in the translators

        var provider = Fdp.Toolkit.Replication.Attributes.AttributeInterpreterProvider.GetDescriptorMap(repo);

        foreach (int componentId in _descriptorOwnershipMap.CoveredComponentIds.ToArray())
            foreach (long ordinal in _descriptorOwnershipMap.GetDescriptorsForComponentId(componentId))
                provider.RegisterFromTranslator(ordinal, new[] { componentId });

        _contributedDescriptorPairings = true;
    }

    // ── Ghost destruction system ──────────────────────────────────────────────

    /// <summary>
    /// Purges ghost entities when their remote owner publishes a DDS DISPOSE.
    /// <para>
    /// <see cref="EntityMasterIngressTranslator"/> publishes <see cref="DestroyEntityCommand"/>
    /// on the local event bus when a remote EntityMaster goes DISPOSE; this system
    /// consumes that event and removes the corresponding local ghost from the ECS world
    /// and from <see cref="NetworkEntityMap"/>.
    /// </para>
    /// </summary>
    /// <summary>
    /// Clears authority bits on the Brain for descriptors delegated to remote nodes.
    /// Runs in BeforeSync after <see cref="NetworkSpawningSystem"/> so the entity is already
    /// registered in <see cref="NetworkEntityMap"/> when this system executes.
    /// </summary>
    [UpdateInPhase(SystemPhase.BeforeSync)]
    [UpdateAfter(typeof(NetworkSpawningSystem))]
    [TickMode(TickPolicy.EveryFrame)]
    private sealed class LocalAuthorityYieldSystem : IEcsModuleSystem
    {
        private readonly NetworkEntityMap    _entityMap;
        private readonly NodeId                 _localNodeId;
        private readonly DescriptorOwnershipMap _descriptorMap;

        internal LocalAuthorityYieldSystem(
            NetworkEntityMap    entityMap,
            int                 localNodeId,
            DescriptorOwnershipMap descriptorMap)
        {
            _entityMap    = entityMap;
            _localNodeId  = (Fdp.Core.NodeId)(localNodeId);
            _descriptorMap = descriptorMap;
        }

        public void Execute(ISimulationView view, float dt)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            if (view is not EntityRepository repo) return;

            var commands = view.ReadManagedEvents<DeferredTakeOwnershipCommand>();
            foreach (var cmd in commands)
            {
                if (!_entityMap.TryGetEntity(cmd.NetworkId, out Entity entity)) continue;
                if (!repo.IsAlive(entity)) continue;

                Fdp.Toolkit.Replication.Components.OutgoingGrantsPending? pending = null;
                foreach (var grant in cmd.Grants)
                {
                    if (grant.NodeId == _localNodeId) continue;

                    var componentIds = _descriptorMap.GetComponentIdsForDescriptor(grant.DescriptorTypeId);
                    foreach (int cid in componentIds)
                    {
                        if (repo.HasComponentByTypeId(entity, cid))
                            repo.SetAuthority(entity, cid, false);
                    }

                    // ⭐ S5 — the claim is gone but the record still says "mine" until the grantee confirms (F7):
                    //   mark the descriptor so OwnershipRecomputeSystem leaves it alone in that window (Q79 P6).
                    pending ??= repo.HasManagedComponent<Fdp.Toolkit.Replication.Components.OutgoingGrantsPending>(entity)
                        ? repo.GetComponent<Fdp.Toolkit.Replication.Components.OutgoingGrantsPending>(entity)
                        : new Fdp.Toolkit.Replication.Components.OutgoingGrantsPending();
                    pending.Descriptors[grant.DescriptorTypeId] = grant.NodeId;
                }
                if (pending != null)
                    repo.SetManagedComponent(entity, pending);
            }
        }
    }

}
