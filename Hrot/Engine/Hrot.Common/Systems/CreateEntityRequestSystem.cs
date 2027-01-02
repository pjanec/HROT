// ⭐⭐ MOVED HERE 2026-08-31 (Q65 obstacle 1) FROM Hrot/Subsystems/Hrot.CGF/Systems/.
//
// WHY: this is the REQUEST TIER of entity genesis, and it is not CGF's. Q65 measured that
// `isDefaultProcessor` is a BROADCAST TIEBREAKER, not an authority gate -- CreateEntityRequestSystem
// processes a request targeted at the LOCAL node regardless of that flag. So every ECS-equipped node
// should register this system; only one node carries isDefaultProcessor: true, for Owner == 0 broadcasts
// from non-ECS clients like ExCon.
//
// While it lived in the Hrot.CGF host assembly, "every node registers it" was not even EXPRESSIBLE:
// only CGF, the Editor and the Stride editor could construct it. This move is what makes
// EntityCreationPack (DESIGN step 3) possible, and it is a PURE MOVE -- no behaviour change.
//
// The namespace changed from Hrot.CGF.Systems to Hrot.Common.Systems deliberately: keeping "CGF" in
// the name of a type every node uses would perpetuate exactly the misconception Q65 exists to kill.
//
// WHY Hrot.Common AND NOT Hrot.Core (Q65 section 5.4 said Hrot.Core, and that was WRONG):
// CreateEntityRequestSystem constructs Hrot.Common.Serializers.InitialUnitSubordinateIntent by
// FULLY-QUALIFIED name in its child-blueprint branch. Hrot.Common already references Hrot.Core, so
// Hrot.Core -> Hrot.Common would be a CYCLE. Measured 2026-08-31. Hrot.Common is reachable from
// every host (CGF, SimHost, IG, Stride, ClusterRunner directly; Hrot.Editor transitively via
// SimHost/CGF/NED) and is where SharedApplicationBootstrapper already lives, so "every node can
// register it" holds.
//
// 📄 docs/blueprints/Architect_Question_65_Entity_Genesis_Uniformity.md sections 5.4 and 6
// 📄 docs/DESIGN_Entity_Creation_Unification.md section 3.4
using System;
using Hrot.Core.Network;
using System.Collections.Generic;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Replication.Patching;
using Fdp.Core.Logging;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Abstractions;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.NetworkSpawning;

namespace Hrot.Common.Systems
{
    /// <summary>
    /// Handles entity creation requests arriving from the network (protocol-neutral).
    ///
    /// <para>
    /// On every <see cref="Execute"/> call the system:
    /// <list type="number">
    ///   <item>Applies the Level-1 routing guard (<see cref="_isDefaultProcessor"/>) to prevent
    ///     cluster-wide broadcast storms where multiple nodes attempt to process the same default request.</item>
    ///   <item>Drains requests via a zero-allocation callback (no list alloc on ingress).</item>
    ///   <item>Validates each request and allocates a network ID immediately.</item>
    ///   <item>Sends a Phase 1 InProgress ACK right away so the ExCon client unblocks with minimal latency.</item>
    ///   <item>Registers the request with <see cref="EntityRequestFinalizationSystem"/> for Phase 2 tracking.</item>
    ///   <item>Enqueues the pre-validated data for time-sliced processing.</item>
    ///   <item>Pops up to <see cref="MaxRequestsPerTick"/> items and publishes
    ///     <see cref="SpawnEntityCommand"/> events for <c>NetworkSpawningSystem</c>.</item>
    /// </list>
    /// </para>
    ///
    /// Design constraint: this system is a thin translator.
    /// It must NOT call CreateEntity, ApplyTo, or BeginConstruction directly —
    /// all ECS spawning is delegated to NetworkSpawningSystem via the event bus.
    /// </summary>
    [UpdateInPhase(SystemPhase.Input)]
    [TickMode(TickPolicy.EveryFrame)]
    public class CreateEntityRequestSystem : IEcsModuleSystem
    {
        /// <summary>Maximum <see cref="SpawnEntityCommand"/> events published per tick.</summary>
        public const int MaxRequestsPerTick = 500;

        private readonly IEntityCreationRequestSource       _requestSource;
        private readonly IEntityAckSink                     _ackSink;
        private readonly ITkbDatabase                       _tkbDb;
        private readonly INetworkIdAllocator                _idAllocator;
        private readonly NodeId                                _localNodeId;
        private readonly bool                               _isDefaultProcessor;
        private readonly JsonAttributeCompiler?             _jsonCompiler;

        /// <summary>⭐ CE-4024 — true when a request's <c>InitialAttributesJson</c> is applied here (the host passed a compiler). The forwarding
        /// rail asserts it on every host's CONSTRUCTED pack: a host that holds a geo transform and passes no compiler drops every attribute.</summary>
        public bool AppliesAttributes => _jsonCompiler != null;
        private readonly EntityRequestFinalizationSystem?      _finalizationSystem;
        private readonly IOwnershipDistributionStrategy?    _ownershipStrategy;

        /// <summary>
        /// Reusable <see cref="ListPatchContext"/> instance. Reset per entity-creation call
        /// to avoid allocating a new instance (and two internal dictionaries) for every
        /// entity in a burst spawn, eliminating per-entity Gen0 GC pressure.
        /// </summary>
        private ListPatchContext? _reusablePatchContext;

        // Pre-validated requests waiting to be converted into SpawnEntityCommands.
        // Capacity pre-allocated to absorb large bursts without resizing.
        [Fdp.Core.ProtocolCache("accepted requests (already InProgress-acked) awaiting time-sliced spawn; requester handshake")]
        private readonly Queue<PendingRequest> _pendingQueue = new(capacity: MaxRequestsPerTick * 4);
        private int _worldEpoch;

        /// <param name="requestSource">Source of incoming entity-creation requests.</param>
        /// <param name="ackSink">Sink for entity lifecycle ACK messages.</param>
        /// <param name="tkbDb">TKB database used to validate that the requested entity type exists.</param>
        /// <param name="idAllocator">Allocator that produces unique network entity IDs.</param>
        /// <param name="localNodeId">This node's ID used as <c>OwnerNodeId</c> in SpawnEntityCommand.</param>
        /// <param name="isDefaultProcessor">
        ///   When <c>true</c> this node intercepts broadcast requests where <c>Owner == 0</c>
        ///   (no explicit target node).  Exactly one node in the cluster must set this to <c>true</c>
        ///   to avoid duplicate ID allocation.  The Brain (CGF) node is always the default processor;
        ///   Muscle (SimHost) nodes must set this to <c>false</c>.
        /// </param>
        /// <param name="jsonAttributeCompiler">
        /// Optional <see cref="JsonAttributeCompiler"/> for applying <c>InitialAttributesJson</c>
        /// overrides after descriptors have been mapped to components.
        /// When <c>null</c>, <c>InitialAttributesJson</c> is ignored.
        /// </param>
        /// <param name="finalizationSystem">
        /// Optional <see cref="EntityRequestFinalizationSystem"/> for Two-ACK lifecycle tracking.
        /// When provided, the system registers each creation request for Phase 2 ACK dispatch.
        /// </param>
        /// <param name="ownershipStrategy">
        ///   Optional <see cref="IOwnershipDistributionStrategy"/> used by the default processor
        ///   to build the pre-genesis <c>DeferredTakeOwnership</c> routing table.
        ///   When <c>null</c>, the default processor retains full ownership of all descriptors.
        /// </param>
        public CreateEntityRequestSystem(
            IEntityCreationRequestSource        requestSource,
            IEntityAckSink                      ackSink,
            ITkbDatabase                        tkbDb,
            INetworkIdAllocator                 idAllocator,
            int                                 localNodeId,
            JsonAttributeCompiler?              jsonAttributeCompiler = null,
            EntityRequestFinalizationSystem?       finalizationSystem    = null,
            bool                                isDefaultProcessor    = false,
            IOwnershipDistributionStrategy?     ownershipStrategy     = null)
        {
            _requestSource      = requestSource  ?? throw new ArgumentNullException(nameof(requestSource));
            _ackSink            = ackSink        ?? throw new ArgumentNullException(nameof(ackSink));
            _tkbDb              = tkbDb          ?? throw new ArgumentNullException(nameof(tkbDb));
            _idAllocator        = idAllocator    ?? throw new ArgumentNullException(nameof(idAllocator));
            _localNodeId        = (Fdp.Core.NodeId)(localNodeId);
            _isDefaultProcessor = isDefaultProcessor;
            _jsonCompiler       = jsonAttributeCompiler;
            _finalizationSystem = finalizationSystem;
            _ownershipStrategy  = ownershipStrategy;
            _processRequestDelegate = ProcessIncomingRequest;
        }

        /// <summary>Number of requests currently buffered and awaiting spawn commands.</summary>
        public int PendingQueueCount => _pendingQueue.Count;

        // Cached delegate for ProcessIncomingRequest — avoids a per-tick lambda allocation.
        private readonly Action<EntityCreationRequest> _processRequestDelegate;

        /// <inheritdoc />
        public void Execute(ISimulationView view, float deltaTime)
        {
            // ⭐ R-3039 S3 — a world replacement (a load, a restore): a request accepted but not yet spawned was in flight; the restored world never asked for it (R-3041).
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _worldEpoch)) _pendingQueue.Clear();
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            // ── Phase 1: Drain all incoming requests this frame ───────────────
            // The callback fires synchronously for each valid network sample so no
            // per-sample heap allocation occurs on ingress (GC03).
            // Each valid request is validated, ID-allocated, ACK'd, and enqueued
            // on the same frame it arrives, giving the requester minimum latency (GC04).
            _requestSource.ProcessRequests(_processRequestDelegate);

            // ── Phase 2: Time-sliced spawn dispatch ────────────────────────────
            // Convert at most MaxRequestsPerTick buffered requests into
            // SpawnEntityCommand events this tick to stay within the frame budget.
            int toProcess = Math.Min(_pendingQueue.Count, MaxRequestsPerTick);
            for (int i = 0; i < toProcess; i++)
                ProcessPendingRequest(view, _pendingQueue.Dequeue());
        }

        /// <summary>
        /// Processes a single incoming entity-creation request during the ingress phase.
        /// Extracted from the inline lambda so the delegate instance can be cached once and
        /// reused every tick (eliminates continuous Gen0 GC pressure from lambda captures).
        /// </summary>
        private void ProcessIncomingRequest(EntityCreationRequest request)
        {
            // ── Level-1 routing guard ──────────────────────────────────────────
            // If the request specifies an explicit target node, only that node processes it.
            // If the target is 0 (broadcast / "any default"), only the designated default
            // processor intercepts it — all other nodes drop the packet silently to prevent
            // duplicate ID allocation and cluster-wide race conditions.
            //
            // ⭐⭐ D1 — the rule itself now lives in EntityCreationRouting, because
            //   ForwardingEntityCreationRequestSource must ask the SAME question to decide whether to
            //   forward a locally-authored request. ⛔ Two copies of a routing rule is the duplicate-
            //   implementation defect this programme exists to remove, and here it would be vicious:
            //   if they ever disagreed a request would be serviced twice, or by nobody.
            //   📄 docs/DESIGN_Entity_Creation_Unification.md §3.4b
            if (!EntityCreationRouting.IsHandledLocally(request, _localNodeId, _isDefaultProcessor))
                return; // Not our responsibility — silently ignore.

            try
            {
                // Validate TkbType (already extracted by the adapter).
                if (request.TkbType == 0)
                {
                    FdpLog<CreateEntityRequestSystem>.Warn(
                        $"[Node-{_localNodeId}] CreateEntity {request.RequestId}: No EntityMaster descriptor or TkbType=0. Rejecting.");
                    _ackSink.WriteAck(request.RequestId, 0, EntityOperationStatus.UnknownDescriptorType);
                    return;
                }

                // Validate TkbType exists in the database.
                if (!_tkbDb.TryGetByType(request.TkbType, out var requestedTemplate))
                {
                    FdpLog<CreateEntityRequestSystem>.Warn(
                        $"[Node-{_localNodeId}] CreateEntity {request.RequestId}: TkbType={request.TkbType} not found. Rejecting.");
                    _ackSink.WriteAck(request.RequestId, 0, EntityOperationStatus.UnknownDescriptorType);
                    return;
                }

                // Allocate (or use pre-allocated) network ID, then immediately send Phase 1 ACK
                // (InProgress) so the client unblocks now.
                int newNetworkId = request.PreAllocatedNetworkId != 0
                    ? request.PreAllocatedNetworkId
                    : _idAllocator.AllocateId();
                _ackSink.WriteAck(request.RequestId, newNetworkId, EntityOperationStatus.InProgress);

                // Register for Phase 2 ACK dispatch once ELM confirms lifecycle.
                _finalizationSystem?.Track(newNetworkId, request.RequestId, RequestKind.Create);

                _pendingQueue.Enqueue(new PendingRequest
                {
                    Request   = request,
                    NetworkId = newNetworkId,
                    TkbType   = request.TkbType,
                    DisType   = UnitTakesItsTemplatesDisType(requestedTemplate!, request.DisType),
                });
            }
            catch (Exception ex)
            {
                FdpLog<CreateEntityRequestSystem>.Error(
                    $"[Node-{_localNodeId}] CreateEntity ingress failed for request {request.RequestId}: {ex.Message}");
                _ackSink.WriteAck(request.RequestId, 0, EntityOperationStatus.UnknownDescriptorType);
            }
        }

        // ─── Private helpers ─────────────────────────────────────────────────

        private void ProcessPendingRequest(ISimulationView view, in PendingRequest pending)
        {
            try
            {
                // 1. Seed component list from descriptor-converted components (if any).
                //    These are populated by the network adapter (e.g. NedEntityCreationRequestSource)
                //    via DescriptorMapper and represent the base state from the wire message.
                List<object> allComponents = pending.Request.InitialComponents != null
                    ? new List<object>(pending.Request.InitialComponents)
                    : new List<object>();
                // ⭐ CE-13108 (W&B §10.9 A3) — a carried LOAD is request-only: taken off here (it never reaches the host), filled at 3.6 / 4c as seat presets
                Hrot.Common.EntityCreation.CarriedLoad? carriedLoad = null;
                for (int k = allComponents.Count - 1; k >= 0; k--)
                    if (allComponents[k] is Hrot.Common.EntityCreation.CarriedLoad cl) { carriedLoad = cl; allComponents.RemoveAt(k); }

                // 1b. ⭐ CE-4153 (S2) — a scenario load carries the file key as an EntityGuid (StagingEntityExtractor keeps every staging
                //     component). An entity AUTHORED now gets its identity minted ONCE at step 4 below, where this system decides to materialise it
                //     (and its composite children / seat presets DERIVE theirs from it, EntityGuidDerivation) — this is the one creation point:
                //     both the wire CreateEntityRequest and the in-process intent converge here. ⛔ A scenario-load request WITHOUT a key is a defect
                //     of the loader: logged loudly (the mint below would otherwise give it a key that is not the file's). Rail:
                //     ScenarioEntityKeySweepTests.EveryShippedScenario_ExtractsEveryEntityWithItsFileKey.
                if (pending.Request.IsScenarioLoad && !allComponents.Exists(c => c is Fdp.Toolkit.Scenario.EntityGuid))
                    FdpLog<CreateEntityRequestSystem>.Error(
                        $"[Node-{_localNodeId}] CreateEntity {pending.Request.RequestId}: a SCENARIO-LOAD request carries no EntityGuid (tkb {pending.TkbType}) — the loader stamps every entity, so this is a defect. (CE-4153)");

                // 2. Apply JSON attribute patches from InitialAttributesJson (ATTR-S5T2).
                //    Patches are applied AFTER descriptor-based defaults so fine-grained
                //    overrides win over template values.
                if (_jsonCompiler != null && !string.IsNullOrEmpty(pending.Request.InitialAttributesJson))
                {
                    // Reuse the single cached context (Reset clears slots without releasing
                    // the underlying Dictionary objects, eliminating per-entity heap traffic).
                    _reusablePatchContext ??= new ListPatchContext(null);
                    _reusablePatchContext.Reset(allComponents);
                    _jsonCompiler.Compile(pending.Request.InitialAttributesJson, _reusablePatchContext);
                    allComponents = _reusablePatchContext.FlushComponents();
                }

                // 2b. ⭐⭐ CE-2596 (user 2026-12-21: point 1) — the BODY capabilities (change stance, aim) are always the type's: a saved
                //     ActorCapabilityState gets them OR'd in (the authored move / shoot / interact stay as saved). 📐 33 scenarios saved their men
                //     before types 200/201/207 got a body with stances (CE-2595); the saved list overrode the type and they could never crouch or
                //     lie down. Like CE-2139's DIS type below: the one funnel every creation path passes that holds the TKB.
                for (int k = 0; k < allComponents.Count; k++)
                    if (allComponents[k] is Fdp.Toolkit.Behavior.Components.ActorCapabilityState saved
                        && _tkbDb.TryGetByType(pending.TkbType, out var bodyOf))
                    {
                        saved.Capabilities |= Fdp.Toolkit.Behavior.Translators.BehaviorTkbTranslator.BodyCapabilities(bodyOf);
                        allComponents[k] = saved;
                    }

                // 3. Separate unmanaged structs into explicit typed SpawnEntityCommand fields
                //    to avoid boxing them as List<object> items on the LOH (GC02).
                SimTransform? initialTransform = null;
                SimVelocity?  initialVelocity  = null;
                List<object>? fallbackComponents = null;

                foreach (var comp in allComponents)
                {
                    if (comp is SimTransform st) { initialTransform = st; continue; }
                    if (comp is SimVelocity  sv) { initialVelocity  = sv; continue; }

                    // All other (managed or rare) components go into the fallback list.
                    fallbackComponents ??= new List<object>();
                    fallbackComponents.Add(comp);
                }

				// 3.5. Ensure parent has IgEntityData if it's an auto-spawn composite
				EntityInfo? parentInfo = null;
                int parentInfoIdx = -1;
                if (_tkbDb.TryGetByType(pending.TkbType, out var parentTemplate) && parentTemplate.ChildBlueprints.Count > 0)
                {
                    if (fallbackComponents != null)
                    {
                        for (int fi = 0; fi < fallbackComponents.Count; fi++)
                        {
                            if (fallbackComponents[fi] is EntityInfo info )
                            {
                                parentInfo = info;
                                parentInfoIdx = fi;
                                break; // Found the metadata component
                            }
                        }
                    }

                    // If the request didn't patch any metadata, ensure the parent has default metadata
                    // so it's visible in the ORBAT tree and can be tracked.
                    if (parentInfo == null)
                    {
                        var newInfo = new Fdp.Core.EntityInfo
                        {
                            Name = parentTemplate.Name,
                            ForceId = ForceId.Neutral
                        };
                        fallbackComponents ??= new List<object>();
                        fallbackComponents.Add(newInfo);
                        parentInfo = newInfo;
                    }
                    else if (parentInfo.Value.Name.IsEmpty)
                    {
                        // Ensure parent has a valid name; update both the local copy and the list entry.
                        var updated = parentInfo.Value;
                        updated.Name = parentTemplate.Name;
                        fallbackComponents![parentInfoIdx] = updated;
                        parentInfo = updated;
                    }
                }

                // 3.6 ⭐⭐ Weapon systems WS-4 (W-I, R-138; DESIGN_Weapon_Systems §4d) — the host's SEAT PRESETS (an M2 for its station, a
                //   rifleman for its gunner seat) are filled ONCE, here, by the node servicing its creation: the host is marked filled
                //   (SeatPresetsFilled, saved), so a scenario load — whose request carries that mark — never fills them again.
                var seatPresets = Hrot.Common.EntityCreation.SeatPresets.ToFill(parentTemplate, allComponents);
                // ⭐ CE-13108 — the carried load's men take the host's free passenger seats, as more presets (subordinated at 4c)
                HashSet<int>? loadSeats = null;
                Dictionary<int, string>? loadNames = null;
                if (carriedLoad != null && carriedLoad.Men.Count > 0)
                {
                    var load = Hrot.Common.EntityCreation.SeatPresets.LoadSeats(parentTemplate, carriedLoad, seatPresets, out int notPlaced);
                    if (notPlaced > 0)
                        FdpLog<CreateEntityRequestSystem>.Warn($"[CreateEntityRequest] {pending.TkbType}: {notPlaced} of the carried load's {carriedLoad.Men.Count} men have no free passenger seat — not created.");
                    loadSeats = new HashSet<int>();
                    foreach (var (s, _) in load) loadSeats.Add(s);
                    // ⭐ CE-13111 (W&B §10.11 D-2) — the load's men by name, in load order (LoadSeats keeps the men's order)
                    if (carriedLoad.Names != null)
                    {
                        loadNames = new Dictionary<int, string>();
                        for (int m = 0; m < load.Count && m < carriedLoad.Names.Count; m++)
                            if (!string.IsNullOrEmpty(carriedLoad.Names[m])) loadNames[load[m].Item1] = carriedLoad.Names[m];
                    }
                    seatPresets.AddRange(load);
                }
                if (seatPresets.Count > 0 || Hrot.Common.EntityCreation.SeatPresets.Of(parentTemplate).Count > 0 && fallbackComponents?.Exists(c => c is Fdp.Toolkit.Behavior.Components.SeatPresetsFilled) != true)   // ⭐ CE-13490 — filled by its author is filled too
                {
                    fallbackComponents ??= new List<object>();
                    fallbackComponents.Add(new Fdp.Toolkit.Behavior.Components.SeatPresetsFilled { Filled = 1 });
                }

                // 3.7 ⭐ Macros S3a ④ (DESIGN_Scenario_Macros §15 E-1/E-5) — an instance THIS node creates expands here: it is born Expanding with
                //   the wait the load gate knows (MacroExpansionSystem does the work). ⭐ A nested instance arrives Done (its parent's expansion
                //   flattened it); a ghost / promotion never passes here, so it never expands (SR-174).
                if (fallbackComponents != null && fallbackComponents.Exists(c => c is Fdp.Toolkit.Scenario.MacroInstance)
                    && !fallbackComponents.Exists(c => c is Fdp.Toolkit.Scenario.MacroExpansionStatus))
                {
                    fallbackComponents.Add(new Fdp.Toolkit.Scenario.MacroExpansionStatus { State = Fdp.Toolkit.Scenario.MacroExpansionState.Expanding });
                    fallbackComponents.Add(new Fdp.Toolkit.Scenario.MacroExpansionIntent());
                }

                // 4. Publish SpawnEntityCommand — NetworkSpawningSystem handles all ECS work.
                if (view is EntityRepository repo)
                {
                    // CQRS fix: if the request explicitly names an owner node, honour it.
                    // If Owner == 0 the default processor (this node) claims ownership.
                    int assignedOwner = (pending.Request.OwnerAppInstanceId == 0 || pending.Request.OwnerAppInstanceId == _localNodeId)
                        ? _localNodeId
                        : pending.Request.OwnerAppInstanceId;

                    // 4-guid. ⭐ CE-4153 (S2) — the entity's stable identity: the file's key if the request brought one, else minted ONCE now
                    //   (non-transient only: a sketch never reaches a scenario). The children and presets below derive theirs from it.
                    Guid parentGuid = Guid.Empty;
                    if (!pending.Request.IsTransient)
                    {
                        fallbackComponents ??= new List<object>();
                        foreach (var c in fallbackComponents)
                            if (c is Fdp.Toolkit.Scenario.EntityGuid g) { parentGuid = g.Value; break; }
                        if (parentGuid == Guid.Empty)
                        {
                            parentGuid = Guid.NewGuid();
                            fallbackComponents.Add(new Fdp.Toolkit.Scenario.EntityGuid(parentGuid));
                        }
                    }

                    repo.Bus.PublishManaged(new SpawnEntityCommand
                    {
                        NetworkId         = pending.NetworkId,
                        TkbType           = pending.TkbType,
                        OwnerNodeId       = (Fdp.Core.NodeId)(assignedOwner),
                        DisType           = pending.DisType,
                        // ⭐⭐ CE-143 — was hardcoded ReliableInitType.AllPeers. The request now carries
                        //   the axis, defaulted to AllPeers, so every existing caller is unchanged and an
                        //   IG map drawing can say "do not wait for peers" without a stall.
                        //   ⛔ Separate axis from OwnerAppInstanceId — see EntityCreationRequest.InitType.
                        InitType          = pending.Request.InitType,
                        ReliableInitTimeout = pending.Request.ReliableInitTimeout,   // CE-515 ③
                        // ⭐⭐ D2 — the throwaway flag rides the ORDER so every receiver derives
                        //   ScenarioIgnoreTag locally at spawn. See EntityCreationRequest.IsTransient.
                        IsTransient       = pending.Request.IsTransient,
                        SpawnHeight       = pending.Request.SpawnHeight,   // CE-1017 S2 — resolved by NetworkSpawningSystem
                        InitialTransform  = initialTransform,
                        InitialVelocity   = initialVelocity,
                        InitialComponents = fallbackComponents,
                        RequestId         = pending.Request.RequestId,
                    });

                    // 4b  The node servicing this creation OWNS the entity, so it MUST broadcast the
                    //     pre-genesis routing table BEFORE the EntityMaster is published (strict egress
                    //     ordering per Rule 1). The table is built by the injected
                    //     IOwnershipDistributionStrategy.
                    //
                    // ⭐⭐⭐ CE-271 — the gate is `_ownershipStrategy != null`, NOT `_isDefaultProcessor`.
                    //   🔒 R-138 (canon): the system is fully distributed; ANY ECS node that creates an
                    //   entity it owns hands off the components its role does not cover — that is what
                    //   auto-takeover (DeferredTakeOwnership) is FOR. Gating on `_isDefaultProcessor` was
                    //   the pre-auto-takeover "the broadcast arbiter is the sole owner" assumption — the
                    //   flag is a broadcast TIEBREAKER for Owner==0 requests (Q65 §4), not an authority
                    //   gate. A non-arbiter local owner (e.g. IG under R-138) kept everything and handed
                    //   off nothing, so a Muscle could never take dtWorldPos and the entity was frozen.
                    //   ⚠ Cannot double-grant: exactly one node services a given creation (the level-1
                    //   IsHandledLocally guard above), and only that node reaches this line. Reproduced
                    //   red then green by CreateEntityRequestSystemTests
                    //   .ProcessRequest_NonArbiterLocalOwner_PublishesDeferredTakeOwnership.
                    if (_ownershipStrategy != null)
                    {
                        var grants = BuildOwnershipGrants(pending, assignedOwner);
                        if (grants.Count > 0)
                        {
                            var dtoCmd = new Fdp.Toolkit.NetworkSpawning.Events.DeferredTakeOwnershipCommand
                            {
                                NetworkId = pending.NetworkId,
                            };
                            dtoCmd.Grants.AddRange(grants);
                            repo.Bus.PublishManaged(dtoCmd);
                        }
                    }

                    // 4c. ⭐⭐ WS-4 (W-I) — one spawn per seat preset, beside the host (the child-blueprint pattern below): of the host's
                    //   side, at its place, inheriting its owner, init type and transience; SeatPresetSystem boards each into its seat.
                    if (seatPresets.Count > 0)
                    {
                        var force = Hrot.Common.EntityCreation.SeatPresets.ForceOf(parentTemplate, allComponents);
                        // SD-S4c (devices sec 3.13f D-147 / D-155) - every preset's id is known before any is spawned: a preset DEVICE that commands the weapon of another seat (a remote
                        //   weapon station's console, SeatDto.ControlsSeat) is created with its ControlledEntities naming that weapon's network id
                        var presetIds = new Dictionary<int, int>();
                        foreach (var (presetSeat, _) in seatPresets) presetIds[presetSeat] = _idAllocator.AllocateId();
                        foreach (var (seat, presetType) in seatPresets)
                        {
                            int presetId = presetIds[seat];
                            _tkbDb.TryGetByType(presetType, out var presetTemplate);
                            ulong presetDis = presetTemplate?.DisType.Value ?? 0UL;
                            var presetComponents = new List<object>
                            {
                                new Fdp.Core.EntityInfo { Name = loadNames != null && loadNames.TryGetValue(seat, out var loadName) ? loadName : presetTemplate?.Name ?? $"preset-{seat}", ForceId = force },
                                new Fdp.Toolkit.Behavior.Components.PresetSeatIntent { HostNetworkId = pending.NetworkId, Seat = (byte)seat },
                            };
                            // ⭐ CE-11104 (DESIGN_Player_Join D-9; user, 2026-12-12: "yes, build both") — the CREW of a PLAYABLE vehicle is playable: a PERSON created for a seat of a vehicle that carries Playable is created WITH
                            //   Playable { the vehicle's side, "<vehicle name> — <seat role>" } (the parallel rule: with its value, never written after), so a crewman who got out and was let go can be possessed again.
                            //   A vehicle without Playable has an unplayable crew; a device or a weapon in a seat (the RWS console, the ring gun) is no crewman.
                            if (allComponents.Find(c => c is Hrot.Common.Playable) is Hrot.Common.Playable vehiclePlayable && Hrot.Core.Tkb.StochasticUnitFill.IsPerson(_tkbDb, (Fdp.Core.TkbTypeId)presetType))
                            {
                                string host = allComponents.Find(c => c is Fdp.Core.EntityInfo) is Fdp.Core.EntityInfo hi && !hi.Name.IsEmpty ? hi.Name.ToString() : parentTemplate?.Name ?? "vehicle";
                                string role = parentTemplate?.GetDescriptor<Fdp.Toolkit.Tkb.Domain.CarrierDefDto>() is { } carrier && seat >= 0 && seat < carrier.Seats.Count ? carrier.Seats[seat].Role.ToString() : "crew";
                                string slot = $"{host} — {role}";
                                presetComponents.Add(new Hrot.Common.Playable { Side = vehiclePlayable.Side, SlotName = new Fdp.Core.FixedString32(slot.Length > 31 ? slot[..31] : slot) });
                            }
                            // ⭐ CE-13108 — a man of the carried load belongs to its squad (resolved where the squad lives, GenesisMaterializationSystem)
                            if (loadSeats != null && loadSeats.Contains(seat) && carriedLoad!.SquadNetworkId != 0)
                                presetComponents.Add(new Hrot.Common.Serializers.InitialUnitSubordinateIntent { CommanderNetworkId = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(carriedLoad.SquadNetworkId)) });
                            int commanded = Hrot.Common.EntityCreation.SeatPresets.ControlsOf(parentTemplate, seat);
                            if (commanded >= 0 && presetIds.TryGetValue(commanded, out int commandedId))
                                presetComponents.Add(Fdp.Toolkit.Behavior.Devices.ControlledEntities.Of(commandedId));
                            // ⭐ CE-8333 (devices D-149) — a preset that starts with a TASK (SeatDto.StartTask) carries it as a pending intent, as a scenario-authored Behavior
                            if (Hrot.Common.EntityCreation.SeatPresets.TaskOf(parentTemplate, seat) is { } startTask)
                                presetComponents.Add(new Fdp.Toolkit.Behavior.Components.UnitIntent
                                {
                                    Behavior = new Fdp.Toolkit.Behavior.Components.IntentSlot { Name = startTask, Params = "{}", Origin = Fdp.Toolkit.Behavior.Components.BehaviorOrigin.Superior },
                                });
                            repo.Bus.PublishManaged(new SpawnEntityCommand
                            {
                                NetworkId           = presetId,
                                TkbType             = (Fdp.Core.TkbTypeId)(presetType),
                                OwnerNodeId         = (Fdp.Core.NodeId)(assignedOwner),
                                DisType             = presetDis,
                                InitType            = pending.Request.InitType,
                                ReliableInitTimeout = pending.Request.ReliableInitTimeout,
                                IsTransient         = pending.Request.IsTransient,
                                SpawnHeight         = pending.Request.SpawnHeight,
                                InitialTransform    = initialTransform,
                                InitialVelocity     = initialVelocity,
                                InitialComponents   = presetComponents.WithDerivedGuid(parentGuid, $"seat:{seat}"),   // ⭐ CE-4153 — derived from the host, like a child
                                RequestId           = Guid.NewGuid(),
                            });
                            if (_ownershipStrategy != null)
                            {
                                var presetGrants = _ownershipStrategy.GetInitialGrants(new GrantRequest(
                                    new Fdp.Core.DISEntityType { Value = presetDis }, presetTemplate, assignedOwner));
                                if (presetGrants != null && presetGrants.Count > 0)
                                {
                                    var presetCmd = new Fdp.Toolkit.NetworkSpawning.Events.DeferredTakeOwnershipCommand { NetworkId = presetId };
                                    presetCmd.Grants.AddRange(presetGrants);
                                    repo.Bus.PublishManaged(presetCmd);
                                }
                            }
                        }
                    }

                    // 5. Automatically spawn child entities if defined in the TKB template.
                    if (parentTemplate != null && parentTemplate.ChildBlueprints.Count > 0)
                    {
                        // ⭐ CE-3324 — a scenario load SAYS so (StagingEntityExtractor); ⛔ a fixed id is not one (an author may fix its id).
                        bool isScenarioLoad = pending.Request.IsScenarioLoad;

                        foreach (var childDef in parentTemplate.ChildBlueprints)
                        {
                            // FIX: Explicitly initialize the tuple to satisfy definite assignment rules
                            (int PreAllocatedId, IReadOnlyList<object> Components) overrideEntry = default;
            
                            bool hasOverride = pending.Request.ChildComponentOverrides != null
                                && pending.Request.ChildComponentOverrides.TryGetValue(childDef.InstanceId, out overrideEntry);

                            // Prevent duplicate ORBAT entities on scenario load.
                            // Tactical subordinates were extracted as root entities and must be skipped here.
                            if (isScenarioLoad && !hasOverride)
                            {
                                continue;
                            }

                            // Determine child network ID
                            int childNetworkId;
                            if (hasOverride && overrideEntry.PreAllocatedId != 0)
                            {
                                childNetworkId = overrideEntry.PreAllocatedId;
                            }
                            else
                            {
                                childNetworkId = _idAllocator.AllocateId();
                            }

                            SpawnChild(repo, pending, assignedOwner, parentGuid, pending.NetworkId, initialTransform, initialVelocity,
                                childDef.ChildTkbType, childNetworkId,
                                name: $"{parentInfo!.Value.Name}-{childDef.InstanceId}",
                                force: parentInfo.Value.ForceId,
                                designation: childDef.Designation, fireTeam: FireTeam.None,
                                overrideComponents: hasOverride ? overrideEntry.Components : null,
                                guidSlot: $"child:{childDef.InstanceId}");
                        }
                    }
                    // 5b. ⭐⭐ CE-4953 (DESIGN_Add_Entity_Picker §2k, K-1) — a composite placed WITH ITS MEN: the SAME per-child spawn, fed from a SECOND source — the composition slots.
                    //   Only when the placement asks (WithMembers), the template makes no child blueprints (step 5 owns those), it is not a scenario load (the file already holds the men)
                    //   and it has a composition. ⛔ Not a second spawner: ownership, init type, transience, height and GUID derivation are step 5's, by construction.
                    else if (pending.Request.WithMembers && !pending.Request.IsScenarioLoad
                             && parentTemplate?.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>() is { } composition)
                    {
                        string unitName = ParentNameOf(fallbackComponents, parentTemplate);
                        SpawnMembers(repo, pending, assignedOwner, parentGuid, pending.NetworkId, initialTransform, initialVelocity,
                            composition, unitName, ForceOf(fallbackComponents), slotPrefix: "", depth: 0);
                    }

                }

                FdpLog<CreateEntityRequestSystem>.Info(
                    $"[Node-{_localNodeId}] Queued spawn entity {pending.NetworkId} (TkbType={pending.TkbType}) " +
                    $"for request {pending.Request.RequestId}.");
            }
            catch (Exception ex)
            {
                FdpLog<CreateEntityRequestSystem>.Error(
                    $"[Node-{_localNodeId}] SpawnEntityCommand creation failed for request " +
                    $"{pending.Request.RequestId}: {ex.Message}");
            }
        }

        /// <summary>
        /// ⭐ The ONE per-child spawn of step 5 (a template's child blueprints) and step 5b (a composite's men, CE-4953): the child inherits the parent's owner, init type, transience and
        /// birth height, carries a GUID derived from the parent's and its slot, and — when it has a role or a fire team — an <c>InitialUnitSubordinateIntent</c> naming the parent as commander.
        /// </summary>
        private void SpawnChild(EntityRepository repo, in PendingRequest pending, int assignedOwner, Guid parentGuid, int commanderNetworkId,
            SimTransform? at, SimVelocity? initialVelocity, TkbTypeId childType, int childNetworkId,
            string name, ForceId force, TacticalDesignation designation, FireTeam fireTeam,
            IReadOnlyList<object>? overrideComponents, string guidSlot, bool heightGiven = false)
        {
            // Try to get child template to retrieve its DisType
            ulong childDisType = 0;
            if (_tkbDb.TryGetByType(childType, out var childTemplate))
            {
                childDisType = childTemplate.DisType.Value;
            }

            var childComponents = new List<object>
            {
                new Fdp.Core.EntityInfo
                {
                    Name = name,
                    ForceId = force,
                }
            };

            // Attach subordinate intent when the slot carries a designation (or a fire team)
            if (designation != TacticalDesignation.Undefined || fireTeam != FireTeam.None)
            {
                childComponents.Add(new Hrot.Common.Serializers.InitialUnitSubordinateIntent
                {
                    CommanderNetworkId = new Fdp.Toolkit.Replication.EntityRef(commanderNetworkId),   // ⭐ CE-4980 — the placed unit, or the sub-unit a man belongs to
                    Designation        = designation,
                    FireTeam           = fireTeam,
                });
            }

            // Merge component overrides for this child instance
            if (overrideComponents != null)
            {
                childComponents.AddRange(overrideComponents);
            }

            // ⭐ CE-4153 (S2) — a child gets its GUID DERIVED from the parent's and its slot (the file's own key, carried in
            //   its override, wins): the same parent gives the same child GUID on every load and node.
            childComponents.WithDerivedGuid(parentGuid, guidSlot);

            repo.Bus.PublishManaged(new SpawnEntityCommand
            {
                NetworkId         = childNetworkId,
                TkbType           = childType,
                OwnerNodeId       = (Fdp.Core.NodeId)(assignedOwner),
                DisType           = childDisType,
                // ⭐ CE-143 — children INHERIT the parent's InitType, decided explicitly
                //   rather than left implicit (Q65 §5.5's open line): a drawing's children
                //   are exactly as local as the drawing. ⛔ If a child ever needs to differ,
                //   that is a per-child override on the request, not a second hardcode here.
                InitType          = pending.Request.InitType,
                ReliableInitTimeout = pending.Request.ReliableInitTimeout,   // CE-515 ③ — inherited like InitType
                // ⭐ D2 — children INHERIT the parent's transience: a sketch's
                //   auto-spawned TKB children are part of the same sketch.
                IsTransient       = pending.Request.IsTransient,
                SpawnHeight       = heightGiven ? null : pending.Request.SpawnHeight,   // CE-1017 S2 — each child resolves the same level at its own x,y; ⭐ CE-6604 — a man in a trench bay stands at the bay's board height as given
                InitialTransform  = at,
                InitialVelocity   = initialVelocity,
                InitialComponents = childComponents.Count > 0 ? childComponents : null,
                RequestId         = Guid.NewGuid(),
            });

            // Broadcast pre-genesis routing table for auto-spawned children.
            // ⭐ CE-271 — same gate change as the parent above: any local owner hands off
            //   its children's non-role components, not only the arbiter. A child inherits
            //   its parent's owner (assignedOwner), so the same "exactly one servicer"
            //   argument makes double-grant impossible.
            if (_ownershipStrategy != null)
            {
                var childGrants = _ownershipStrategy.GetInitialGrants(new GrantRequest(
                    new Fdp.Core.DISEntityType { Value = childDisType },
                    childTemplate,
                    assignedOwner));

                if (childGrants != null && childGrants.Count > 0)
                {
                    var childDtoCmd = new Fdp.Toolkit.NetworkSpawning.Events.DeferredTakeOwnershipCommand
                    {
                        NetworkId = childNetworkId,
                    };
                    childDtoCmd.Grants.AddRange(childGrants);
                    repo.Bus.PublishManaged(childDtoCmd);
                }
            }
        }

        /// <summary>
        /// ⭐ CE-4953 step 5b, ⭐ CE-4980 recursive — one <see cref="SpawnChild"/> per member of <paramref name="composition"/>, each attached to <paramref name="commanderNetworkId"/>
        /// at the unit's place + its offset turned by the unit's heading. A member that is itself a UNIT (a platoon's squad: a composition and no child blueprints) gets its
        /// own members in turn, attached to IT — so a platoon arrives as 3 squads of 9 men. Every GUID is derived from the placed unit's and the member's PATH
        /// (<c>member:1/member:4</c>), the same on every load and node. ⛔ Still one spawner: every entity goes through <see cref="SpawnChild"/>.
        /// </summary>
        private void SpawnMembers(EntityRepository repo, in PendingRequest pending, int assignedOwner, Guid parentGuid, int commanderNetworkId,
            SimTransform? unitAt, SimVelocity? initialVelocity, Hrot.Map.Definitions.Tkb.TkbCompositionDef composition, string unitName, ForceId force,
            string slotPrefix, int depth)
        {
            var members = Hrot.Map.Definitions.Tkb.CompositeMembers.Of(composition, unitName, _unitOf ??= Hrot.Map.Definitions.Tkb.CompositeMembers.UnitsIn(_tkbDb));
            // ⭐ CE-6604 (ui; found walking tutorial T9; DESIGN_Add_Entity_Picker §2k K-7) — a unit placed IN A TRENCH takes its bays: the trench's fighting positions (the ONE derivation),
            //   nearest the click, on the bank it faces, each man on the boards facing that lip. 📌 A squad dropped into an east–west trench kept its north–south formation: 2 of 9 men
            //   on the boards, 7 on the surface beside it, and the V is closed to them from there. Men past the bays (and a unit not in a trench) keep the formation offsets.
            var bays = depth == 0 ? TrenchBays(repo, unitAt, CountMen(members)) : null;
            int bay = 0;
            for (int mi = 0; mi < members.Count; mi++)
            {
                var man = members[mi];
                // The member stands at the unit's place + his offset turned by the unit's heading; with no transform on the request there is no place to lay out around.
                SimTransform? at = null;
                bool tookBay = false;
                if (unitAt is { } ut)
                {
                    var rotated = System.Numerics.Vector3.Transform(man.Offset, (System.Numerics.Quaternion)ut.Rotation);
                    at = new SimTransform { Position = ut.Position + rotated, Rotation = ut.Rotation };
                    if (bays != null && man.Composition is null && bay < bays.Count)
                    {
                        var b = bays[bay++];
                        tookBay = true;   // its height is the boards' (TrenchBays): 📐 live, the placement's "level 0" request put every man on the V's FLOOR (−2) — the boards are level 1 (0.5)
                        at = new SimTransform { Position = b.At, Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, MathF.Atan2(b.LipFacing.Y, b.LipFacing.X)) };
                    }
                }
                int id = _idAllocator.AllocateId();
                string slot = $"{slotPrefix}member:{mi}";
                SpawnChild(repo, pending, assignedOwner, parentGuid, commanderNetworkId, at, initialVelocity,
                    man.TkbType, id, name: man.Name, force: force,
                    designation: man.Designation, fireTeam: man.FireTeam,
                    overrideComponents: null, guidSlot: slot, heightGiven: tookBay);
                if (man.Composition is { } sub && depth + 1 < Hrot.Map.Definitions.Tkb.CompositeMembers.MaxDepth)
                    SpawnMembers(repo, pending, assignedOwner, parentGuid, id, at, initialVelocity, sub, man.Name, force, slot + "/", depth + 1);
            }
        }

        private System.Func<Fdp.Core.TkbTypeId, Hrot.Map.Definitions.Tkb.TkbCompositionDef?>? _unitOf;

        /// <summary>⭐ CE-6604 — the bays of the trench <paramref name="unitAt"/> stands in (within a V's half width of its line, <see cref="Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint"/>),
        /// at most <paramref name="men"/>, within <see cref="TrenchBayReach"/> m, facing the bank the unit faces; null when there is no terrain or the unit is not in a trench. Cold (a placement).</summary>
        internal static System.Collections.Generic.List<Fdp.Toolkit.Terrain.FightingPosition>? TrenchBays(EntityRepository repo, SimTransform? unitAt, int men)
        {
            if (unitAt is not { } ut || men <= 0 || !repo.HasSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()) return null;
            var world = repo.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>();
            var at = new System.Numerics.Vector2(ut.Position.X, ut.Position.Y);
            if (world is null || !Fdp.Toolkit.Terrain.FightingPositions.TryBoardPoint(world, at, out _)) return null;
            var all = new System.Collections.Generic.List<Fdp.Toolkit.Terrain.FightingPosition>();
            Fdp.Toolkit.Terrain.FightingPositions.Of(world, all);
            var f = System.Numerics.Vector3.Transform(System.Numerics.Vector3.UnitX, (System.Numerics.Quaternion)ut.Rotation);   // the unit's forward (identity faces +X: PlacementSession.FacingNorth turns it to +Y)
            var bays = new System.Collections.Generic.List<Fdp.Toolkit.Terrain.FightingPosition>();
            Fdp.Toolkit.Terrain.FightingPositions.NearestFacing(all, at, System.Numerics.Vector2.Normalize(new System.Numerics.Vector2(f.X, f.Y) + new System.Numerics.Vector2(1e-6f, 0f)), TrenchBayReach, men, bays);
            // the board height through the VIEW's world query (its composed parts — the boards of a placed trench): 📐 the bare TerrainWorld held the V but not its
            //   boards, so FightingPositions.BoardZ answered the V's floor (−2) where GET /terrain/levels shows the boards at 0.5
            if (Fdp.Toolkit.World.WorldQuery.Of(repo) is { } q)
                for (int i = 0; i < bays.Count; i++)
                {
                    var p = bays[i].At;
                    bays[i] = bays[i] with { At = new System.Numerics.Vector3(p.X, p.Y, q.SurfaceZ(p.X, p.Y, q.GroundHeightAt(p.X, p.Y) + 2.8f)) };
                }
            return bays.Count > 0 ? bays : null;
        }

        /// <summary>⭐ CE-6604 — how far from the click a placed unit's men take bays (m): a squad's frontage and then some; past it they keep the formation.</summary>
        internal const float TrenchBayReach = 30f;

        private static int CountMen(System.Collections.Generic.IReadOnlyList<Hrot.Map.Definitions.Tkb.CompositeMember> members)
        {
            int n = 0;
            for (int i = 0; i < members.Count; i++) if (members[i].Composition is null) n++;
            return n;
        }

        /// <summary>CE-4953 — the placed unit's name (the request's own <c>EntityInfo</c>, else its template's), the stem of its men's names.</summary>
        private static string ParentNameOf(List<object>? components, TkbTemplate template)
        {
            if (components != null)
                foreach (var c in components)
                    if (c is Fdp.Core.EntityInfo info && !info.Name.IsEmpty) return info.Name.ToString();
            return string.IsNullOrWhiteSpace(template.Name) ? "Unit" : template.Name;
        }

        /// <summary>CE-4953 — the placed unit's force (its men fight on its side); neutral when the request names none.</summary>
        private static ForceId ForceOf(List<object>? components)
        {
            if (components != null)
                foreach (var c in components)
                    if (c is Fdp.Core.EntityInfo info) return info.ForceId;
            return ForceId.Neutral;
        }

        /// <summary>
        /// ⭐ <c>CE-2139</c> (C3, rule K2) — a COMPOSITE (a unit) always gets its template's DIS type, whatever the request
        /// carries. ⚠ A scenario saved before C3 stores a unit as <c>1.1.&lt;country&gt;</c> (a land platform, which every tank
        /// mask matches); <c>DisEntityTypeTranslator</c> injects that saved value and the staging extractor forwards it. ⭐ This
        /// is the one funnel every creation path passes that also holds the TKB — the translator runs before
        /// <c>TkbIdentity</c> is injected and the extractor holds no TKB.
        /// </summary>
        internal static ulong UnitTakesItsTemplatesDisType(TkbTemplate template, ulong requested)
            => template.GetDescriptor<Hrot.Map.Definitions.Tkb.TkbCompositionDef>() is not null && template.DisType.Value != 0
                ? template.DisType.Value
                : requested;

        /// <summary>
        /// Builds the list of descriptor grants that should be delegated to non-local
        /// nodes, according to the injected <see cref="_ownershipStrategy"/>.
        ///
        /// <para>Delegates entirely to the strategy: no network ordinal knowledge in the domain layer.</para>
        /// </summary>
        private List<DescriptorGrant> BuildOwnershipGrants(in PendingRequest pending, int assignedOwner)
        {
            if (_ownershipStrategy == null) return new List<DescriptorGrant>();

            var disType = new Fdp.Core.DISEntityType { Value = pending.DisType };

            // ⭐ D-6 — the template decides which role groups apply (G-4); the creator already holds the catalogue.
            _tkbDb.TryGetByType(pending.TkbType, out var template);

            // Delegate fully to the strategy: no network ordinal knowledge in the domain layer.
            return new List<DescriptorGrant>(_ownershipStrategy.GetInitialGrants(
                new GrantRequest(disType, template, assignedOwner)));
        }

        // ─── Inner types ─────────────────────────────────────────────────────

        /// <summary>Holds pre-validated spawn data waiting in the time-slice queue.</summary>
        private struct PendingRequest
        {
            public EntityCreationRequest Request;
            public int                  NetworkId;
            public TkbTypeId                  TkbType;
            public ulong                 DisType;
        }
    }
}

namespace Hrot.Common.Systems
{
    internal static class EntityGuidListExtensions
    {
        /// <summary>Adds the GUID derived from <paramref name="parent"/> and <paramref name="slot"/> unless the list already carries an
        /// <c>EntityGuid</c> (a scenario's own key) or the entity is transient (<paramref name="parent"/> empty).</summary>
        public static List<object> WithDerivedGuid(this List<object> components, Guid parent, string slot)
        {
            if (parent == Guid.Empty || components.Exists(c => c is Fdp.Toolkit.Scenario.EntityGuid)) return components;
            components.Add(new Fdp.Toolkit.Scenario.EntityGuid(Fdp.Toolkit.Scenario.EntityGuidDerivation.Derive(parent, slot)));
            return components;
        }
    }
}
