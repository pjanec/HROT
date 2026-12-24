#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using Fdp.Interfaces;
using Fdp.Toolkit.Lifecycle;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.NetworkSpawning.Systems;
using Hrot.Common.Systems;
using Hrot.Core.Network;
using Fdp.Core;

namespace Hrot.Common.EntityCreation
{
    /// <summary>
    /// ⭐ <c>CE-515</c> — a subsystem that built an <see cref="EntityCreationPack"/> exposes the result, so composition
    /// code (the cluster debug API) can resolve the pack for a given world. <c>null</c> until the node is initialised.
    /// </summary>
    public interface IEntityCreationHost
    {
        EntityCreation? EntityCreation { get; }
    }

    /// <summary>
    /// What <see cref="EntityCreationPack.Build"/> produced. ⛔ Nothing here is scheduled — the host
    /// registers the <b>four</b> systems with its own kernel and then calls
    /// <see cref="Unserviceable"/> so an omission is loud instead of silent.
    /// <para>⚠ <b>FOUR since <c>P2</c> (<c>2026-09-11</c>)</b> — <see cref="PromotionSystem"/> joined when
    /// ghost promotion's registrar moved out of <c>NedReplicationModule</c>.</para>
    /// </summary>
    public sealed class EntityCreation
    {
        internal EntityCreation(
            IReadOnlyList<ITkbEntityTranslator> translators,
            EntityLifecycleModule elm,
            CreateEntityRequestSystem requestSystem,
            EntityRequestFinalizationSystem finalizationSystem,
            NetworkSpawningSystem spawnSystem,
            Fdp.Toolkit.Replication.Systems.GhostPromotionSystem promotionSystem,
            int nodeId,
            IReadOnlyList<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> networkSystems,
            Fdp.Toolkit.Replication.Systems.LightweightRoundIdentitySystem roundIdentitySystem,
            Fdp.Core.EntityRepository world,
            Hrot.Map.Common.Services.StaticObstacleBakeSystem obstacleBakeSystem,
            SeatPresetSystem seatPresetSystem,
            Fdp.Toolkit.NetworkSpawning.Systems.SpawnLevelSystem spawnLevelSystem,
            Hrot.Common.Macros.MacroExpansionSystem macroExpansionSystem,
            Fdp.Toolkit.NetworkSpawning.INetworkIdAllocator idAllocator,
            Fdp.Toolkit.Aggregate.HeldChildParticipant heldChildren)
        {
            HeldChildParticipant = heldChildren ?? throw new ArgumentNullException(nameof(heldChildren));
            _idAllocator         = idAllocator ?? throw new ArgumentNullException(nameof(idAllocator));
            MacroExpansionSystem = macroExpansionSystem;
            SpawnLevelSystem   = spawnLevelSystem;
            ObstacleBakeSystem = obstacleBakeSystem;
            SeatPresetSystem   = seatPresetSystem;
            Translators        = translators;
            Elm                = elm;
            RequestSystem      = requestSystem;
            FinalizationSystem = finalizationSystem;
            SpawnSystem        = spawnSystem;
            PromotionSystem    = promotionSystem;
            NodeId             = (Fdp.Core.NodeId)(nodeId);
            NetworkSystems     = networkSystems;
            RoundIdentitySystem = roundIdentitySystem ?? throw new ArgumentNullException(nameof(roundIdentitySystem));
            World              = world;
        }

        private readonly Fdp.Toolkit.NetworkSpawning.INetworkIdAllocator _idAllocator;

        /// <summary>
        /// ⭐ CE-4266 — a network id from this node's allocator (the one the request system would otherwise use), for an author that must know
        /// its entity from the start: it names it as the request's <c>PreAllocatedNetworkId</c> and finds the entity by that id once it exists
        /// (the load phase, terrain objects and traffic do the same). ⛔ Nothing about the request is kept on the entity.
        /// </summary>
        public int AllocateNetworkId() => _idAllocator.AllocateId();

        /// <summary>
        /// ⭐ The world this node creates entities in. 📌 <c>CE-515</c>: lets a multi-node process (<c>--mode all</c>)
        /// find the pack that belongs to the ACTIVE perspective's world, so the debug API's create-request reaches
        /// the selected node instead of a hard-wired one.
        /// </summary>
        public Fdp.Core.EntityRepository World { get; }

        /// <summary>
        /// ⭐ <c>CE-3136</c> P-7a (R-243) — the terrain lifecycle participant: bakes static obstacles into this node's terrain and acks
        /// their construction only then. ⛔ Not optional — the pack registered the lifecycle rule that WAITS for it, so a host that does
        /// not schedule it leaves every obstacle Constructing until the lifecycle timeout destroys it. Schedule it
        /// (<c>RegisterGlobalSystem</c>); <see cref="Unserviceable"/> names it when missing.
        /// </summary>
        public Hrot.Map.Common.Services.StaticObstacleBakeSystem ObstacleBakeSystem { get; }

        /// <summary>⭐ CE-3829 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5) — the hull carve: beside the obstacle bake on every host, by construction.</summary>
        public Hrot.Map.Common.Services.HullCarveSystem HullCarveSystem { get; } = new();

        /// <summary>
        /// ⭐ <c>CE-8013</c> ② (SV-6) — holds a stochastic unit's split children Constructing until the handover. ⛔ Not optional — the pack
        /// registered the per-entity rule that WAITS for it (unbounded), so a host that does not schedule it leaves every split child held
        /// forever. Schedule it (<c>RegisterGlobalSystem</c>); <see cref="Unserviceable"/> names it when missing.
        /// </summary>
        public Fdp.Toolkit.Aggregate.HeldChildParticipant HeldChildParticipant { get; }

        /// <summary>
        /// ⭐ Weapon systems WS-4 (W-I) — boards a host's seat presets (the M2, the gunner) into their seats once the host is there. ⛔ Not
        /// optional where this node creates a host that has presets: unscheduled, they stand beside it unboarded. Schedule it
        /// (<c>RegisterGlobalSystem</c>); <see cref="Unserviceable"/> names it when missing.
        /// </summary>
        public SeatPresetSystem SeatPresetSystem { get; }

        /// <summary>⭐⭐ CE-4982 — a part (<c>PartMetadata</c>: a weapon mount, an EQS sensor) dies with its parent, on EVERY host. ⛔ It was registered by
        /// <c>NedReplicationModule</c> only (CE-3053), so the offline editor (<c>NullReplicationModule</c>) never ran it: every deleted unit's parts lived on for
        /// the session (a platoon deleted with its men left 93). The pack is what every host composes, so the cleanup lives here — the same MOVE as ghost
        /// promotion (P2). 📄 docs/DESIGN_Sensors_And_Doctrine.md CE-3053 row.</summary>
        public Fdp.Toolkit.Replication.Systems.SubEntityCleanupSystem PartCleanupSystem { get; } = new();

        /// <summary>⭐ Macros S3a ④ — expands the macro instances this node creates (§15).</summary>
        public Hrot.Common.Macros.MacroExpansionSystem MacroExpansionSystem { get; }

        /// <summary>
        /// ⭐ <c>CE-3271</c> (Q94 D, R-3018) — applies a spawn's birth level on the node that owns its position. ⛔ Not optional: the spawn
        /// system only ASKS for the level (8b), so unscheduled, an Add Entity person keeps the sent height. Schedule it
        /// (<c>RegisterGlobalSystem</c>); <see cref="Unserviceable"/> names it when missing.
        /// </summary>
        public Fdp.Toolkit.NetworkSpawning.Systems.SpawnLevelSystem SpawnLevelSystem { get; }

        /// <summary>
        /// ⭐⭐ <b>This node's app-instance id — the value an author passes as <c>owner</c> to say
        /// <i>"I own this one."</i></b>
        ///
        /// <para>📄 <c>docs/DESIGN_Entity_Authoring_Surface.md</c> §4. ⚠ <b>It was NOT here before that
        /// design was built</b> — §4 asserted <i>"<c>creation.NodeId</c> is already on it"</i> and §6's
        /// class diagram drew it as an existing member; both were wrong, and the design carries the
        /// correction. The value was already a composition input (<c>EntityCreationContext.NodeId</c>),
        /// handed to the request system and the spawn system; it simply was never surfaced, so an author
        /// wanting <c>owner: myNodeId</c> had to reach back to the host for a number the pack held.</para>
        /// </summary>
        public NodeId NodeId { get; }

        /// <summary>
        /// ⭐ The ONE list instance for this node. It has already been handed to
        /// <see cref="Elm"/> and <see cref="SpawnSystem"/>. ⚠ Pass <b>this same instance</b> to anything
        /// else that projects TKB descriptors — notably the replication module's ghost promotion —
        /// rather than calling <c>TkbTranslatorSet.Base()</c> again. 📄 <c>tkb-1/DESIGN.md</c> §6.3.
        /// </summary>
        public IReadOnlyList<ITkbEntityTranslator> Translators { get; }

        /// <summary>The lifecycle module, with <see cref="Translators"/> already set on it.</summary>
        public EntityLifecycleModule Elm { get; }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-3228</c> (docs/DESIGN_Entity_Creation_Unification.md §3.4d) — a TRANSLATOR (§2) with a fully-determined request (the
        /// scenario extractor, the debug API's raw path) PUBLISHES it on this world's bus exactly as <see cref="RequestEntityCreation"/> does;
        /// the request system reads it next frame. ⛔ The <c>LocalRequests</c> queue singleton this replaced is gone: every local author runs
        /// on the frame thread.
        /// </summary>
        public void Publish(EntityCreationRequest request)
            => World.Bus.PublishManaged(request ?? throw new ArgumentNullException(nameof(request)));

        /// <summary>
        /// ⭐⭐⭐ <b>THE AUTHORING AFFORDANCE — ask for an entity to exist.</b> Returns the request id,
        /// which is what the answer (<c>EntityEditOutcome</c>, edit framework F2) is keyed by.
        ///
        /// <para>📄 <c>docs/DESIGN_Entity_Authoring_Surface.md</c> §4 (the API), §4b (why ONE method and
        /// not two), §4c (the sequence this sets in motion, including the double ACK).</para>
        ///
        /// <para>⭐⭐ <b>WHO MUST USE IT — the AUTHOR/TRANSLATOR rule</b> (§2, and it is the load-bearing
        /// rule of that design):
        /// <list type="bullet">
        ///   <item>⭐⭐⭐ <b>AUTHOR</b> — a NEW INTENT originates here: a human gesture, an AI decision, a
        ///     tool. Nothing outside has decided the fields yet. <b>It MUST call this method.</b></item>
        ///   <item>⛔ <b>TRANSLATOR</b> — an EXISTING external representation is being mapped in: a
        ///     scenario file, a DDS sample, another node's message. The representation already fixed the
        ///     owner, the components and the id. <b>It constructs <c>EntityCreationRequest</c> directly
        ///     onto the bus (<see cref="Publish"/>), and that is CORRECT — not a loophole.</b> Forcing it
        ///     through here would add a defaulting layer over fields that are already determined, and it
        ///     needs <c>PreAllocatedNetworkId</c> / <c>ChildComponentOverrides</c>, which this affordance
        ///     deliberately excludes (§3). The two production translators are
        ///     <c>StagingEntityExtractor</c> (scenario load) and <c>NedCgfEntityLifecycleAdapters</c>
        ///     (wire ingress).</item>
        /// </list>
        /// ⚠ <b>Stated as the weaker guarantee it is:</b> since <paramref name="owner"/> accepts any node
        /// id, a translator now *could* call this. The exemption is by DEFINITION above, not by the type
        /// system (§7 R1).</para>
        ///
        /// <para>⛔⛔ <b>SCOPE — NETWORKED entities only</b> (§7b). The trigger is <i>"does this entity
        /// need a network identity?"</i>, ⛔ NOT <i>"am I creating an entity?"</i>. Local probe entities
        /// such as the AI's EQS sensor children are created straight through <c>ctx.World</c> and must
        /// NOT come through here — it would give them a network id and a lifecycle handshake they have
        /// no use for.</para>
        /// </summary>
        /// <param name="tkbType">The TKB entity type code. ⚠ An unknown type is rejected with an
        /// <c>UnknownDescriptorType</c> ack and there is no phase-2 ack.</param>
        /// <param name="transform">Where it starts. ⭐ Folded into the request's component list — the
        /// request system pulls the <see cref="Fdp.Core.SimTransform"/> back out of it
        /// (<c>CreateEntityRequestSystem</c>) — so there is no transform field on the DTO and no second
        /// way to say it.</param>
        /// <param name="initialComponents">Ordinary ECS components to apply at spawn. ⭐ Geometry needs
        /// NOTHING special: <c>EditablePolyline</c> / <c>RoutePlan</c> ride here exactly like
        /// <c>SimTransform</c> does, so the shared base never learns what a polyline is.</param>
        /// <param name="owner">
        /// ⭐⭐⭐ <b>WHO RUNS GENESIS AND OWNS THE RESULT.</b> The sole routing input
        /// (<see cref="EntityCreationRouting.IsHandledLocally"/>), and it has THREE legal values, which
        /// is why this is a parameter and not two verbs:
        /// <see cref="EntityCreationRouting.DefaultEntityCreationRequestProcessor"/> (the default — the
        /// broadcast arbiter owns it), <see cref="NodeId"/> (<i>"mine"</i>), or any other node's id.
        /// ⭐ Whichever it is, the call is identical: the request is enqueued locally, and the pack's
        /// forwarder sends it on if it is addressed elsewhere.
        /// </param>
        /// <param name="initType">⭐ Whether the creator WAITS for peers before the entity goes
        /// <c>Active</c> — a SEPARATE axis from <paramref name="owner"/> (<c>Q65</c> §5.5): owning
        /// something does not mean nobody needs to ack it. ⭐ Pass <c>None</c> for a scratch drawing
        /// nobody should have to ack.</param>
        /// <param name="initialAttributesJson">Operator-supplied property overrides, compiled on top of
        /// the template. ⭐ An AUTHORING input — the human typed it.</param>
        /// <param name="isTransient">⭐ Marks a THROWAWAY that must never reach a saved scenario
        /// (<c>R-140</c>). A third independent axis: a temporary entity may still want peers to ack it.
        /// ⚠ The receiver stamps <c>ScenarioIgnoreTag</c> locally at spawn, so nothing depends on the
        /// author still being alive.</param>
        /// <param name="disType">
        /// ⭐ An explicit OVERRIDE of the TKB template's DIS entity type. <b>Leaving it <c>0</c> is correct
        /// and safe</b>: <c>NetworkSpawningSystem</c> stamps
        /// <c>cmd.DisType != 0 ? cmd.DisType : template.DisType.Value</c>, so the template's value is used
        /// unless an author deliberately supplies a different one (a variant of one template).
        ///
        /// <para>⚠ An earlier version of this remark claimed the value is copied VERBATIM and that leaving
        /// it <c>0</c> leaves the entity with no DIS type. ⛔ That was measured one hop too early —
        /// <c>CreateEntityRequestSystem</c> does copy it verbatim, but the SPAWN system it feeds falls back
        /// to the template, and the only other consumer
        /// (<c>IOwnershipDistributionStrategy.GetInitialGrants</c>) never reads the parameter in its one
        /// production implementation. 📄 <c>docs/DESIGN_Entity_Authoring_Surface.md</c> §3.</para>
        /// </param>
        /// <param name="requestId">Supply one to correlate the two-phase ACK yourself; omit it and one
        /// is minted. ⭐ Either way the value actually used is RETURNED.</param>
        /// <param name="reliableInitTimeout">The creator's reliable-init abort timeout (<c>CE-292</c>); <c>null</c> ⇒ the
        /// gateway default. Meaningful only with a waiting <paramref name="initType"/>. (<c>CE-515</c> ③)</param>
        /// <param name="spawnHeight">⭐ <c>CE-1017</c> S2 — the birth height as a terrain LEVEL (0 = ground, +n / −n; on or
        /// above it), resolved on the creating node by <c>NetworkSpawningSystem</c>. <c>null</c> ⇒ <paramref name="transform"/>'s
        /// Z stands. 📄 <c>docs/DESIGN_Add_Entity_Picker.md</c> §2e.</param>
        /// <param name="withMembers">⭐ <c>CE-4953</c> — a composite is created WITH ITS MEN (one per composition slot, role and fire team attached); see <c>EntityCreationRequest.WithMembers</c>. 📄 §2k.</param>
        public Guid RequestEntityCreation(
            long                   tkbType,
            Fdp.Core.SimTransform? transform             = null,
            IReadOnlyList<object>? initialComponents     = null,
            int                    owner                 = EntityCreationRouting.DefaultEntityCreationRequestProcessor,
            Fdp.Toolkit.Replication.ReliableInitType initType
                                                         = Fdp.Toolkit.Replication.ReliableInitType.AllPeers,
            string?                initialAttributesJson = null,
            bool                   isTransient           = false,
            ulong                  disType               = 0,
            Guid                   requestId             = default,
            TimeSpan?              reliableInitTimeout   = null,
            Fdp.Toolkit.NetworkSpawning.SpawnHeight? spawnHeight = null,
            bool                   withMembers           = false)
        {
            // ⭐ Mint only when the caller did not name its own request. An author that must be told the
            //   outcome supplies one; one that does not care ignores the return value.
            if (requestId == Guid.Empty) requestId = Guid.NewGuid();

            // ⭐⭐ The transform rides in the component list. ⛔ Deliberately NOT a DTO field: the request
            //   system already separates SimTransform/SimVelocity back out of InitialComponents, so a
            //   second channel for the same fact is the duplicate-mechanism trap.
            List<object>? components = null;
            if (initialComponents is { Count: > 0 }) components = new List<object>(initialComponents);
            if (transform.HasValue) (components ??= new List<object>(1)).Add(transform.Value);

            Publish(new EntityCreationRequest
            {
                RequestId             = requestId,
                OwnerAppInstanceId    = owner,
                TkbType               = (Fdp.Core.TkbTypeId)(tkbType),
                DisType               = disType,
                InitialComponents     = components,
                InitialAttributesJson = initialAttributesJson,
                InitType              = initType,
                ReliableInitTimeout   = reliableInitTimeout,   // CE-515 ③
                IsTransient           = isTransient,
                SpawnHeight           = spawnHeight,           // CE-1017 S2
                WithMembers           = withMembers,           // CE-4953 — a composite WITH ITS MEN (DESIGN_Add_Entity_Picker §2k)
                // ⛔ PreAllocatedNetworkId and ChildComponentOverrides are NOT exposed: one producer
                //   each, and that producer is the scenario extractor — a TRANSLATOR (§3).
            });

            return requestId;
        }

        /// <summary>Turns requests into orders. Schedule this.</summary>
        public CreateEntityRequestSystem RequestSystem { get; }

        /// <summary>Dispatches phase-2 ACKs once the lifecycle confirms. Schedule this.</summary>
        public EntityRequestFinalizationSystem FinalizationSystem { get; }

        /// <summary>Turns orders into live entities. Schedule this.</summary>
        public NetworkSpawningSystem SpawnSystem { get; }

        /// <summary>
        /// ⭐⭐⭐ <b><c>P2</c> — applies the TKB template to an arrived ghost and advances its lifecycle.
        /// Schedule this.</b> 📄 <c>docs/DESIGN_Role_Affinity_Ownership.md</c> §3.7, §6 step <c>0a</c>.
        ///
        /// <para>⭐ Its registrar moved here from <c>NedReplicationModule.RegisterSystems</c> — one network
        /// implementation — because promotion consumes the TKB and the translator list, neither of which is
        /// networked. ⭐ Ghost CREATION stays on <c>IReplicationModule</c>, where it belongs.</para>
        ///
        /// <para>⭐⭐ <b>Ordering needs nothing from the host:</b> the system carries
        /// <c>[UpdateAfter(typeof(GhostCreationSystem))]</c>, so *creation precedes promotion* is true by
        /// construction rather than by which registrar the host wired first. And <c>[SingleInstance]</c>
        /// makes a double registration throw at <c>BeginRun()</c> instead of promoting twice a frame.</para>
        /// </summary>
        public Fdp.Toolkit.Replication.Systems.GhostPromotionSystem PromotionSystem { get; }

        /// <summary>
        /// ⭐⭐ <b><c>S2b</c> — the systems that exist only with a live network. Schedule each one
        /// (<c>RegisterGlobalSystem</c>).</b> Empty offline. Today: the per-frame network poll that feeds the
        /// ownership strategy's cluster cache, and the delete-request system. 📄
        /// <c>docs/DESIGN_Ownership_Groups_And_Grants.md</c> §5.6 S2b.
        /// </summary>
        public IReadOnlyList<Fdp.ModuleHost.Abstractions.IEcsModuleSystem> NetworkSystems { get; }

        /// <summary>⭐ CE-11050 — gives every visible round (<c>LightweightRound</c>) its network id and local ownership, on EVERY host: the editor (no adapters) included,
        /// so the gateway gathers its rounds like any other entity. ⛔ Not a <see cref="NetworkSystems"/> member: those need a live network, this needs only the id allocator.</summary>
        public Fdp.Toolkit.Replication.Systems.LightweightRoundIdentitySystem RoundIdentitySystem { get; }

        /// <summary>
        /// ⭐⭐ <b>The <c>S2b</c> diagnostic habit: report what the pack built and the host did NOT
        /// schedule.</b> 📌 Every one of the five entity-creation defects that produced this design was a
        /// SILENT omission — this is the mechanism that makes the next one loud.
        ///
        /// <para>Pass whatever the host actually registered. Returns an empty string when nothing is
        /// missing, otherwise a human-readable list naming each unscheduled piece.</para>
        /// </summary>
        /// <example>
        /// <code>
        /// var scheduled = new object[] { creation.RequestSystem, creation.SpawnSystem };
        /// var missing = creation.Unserviceable(scheduled);
        /// if (missing.Length > 0) FdpLog&lt;MyHost&gt;.Warn(missing);
        /// </code>
        /// </example>
        /// <summary>
        /// ⭐⭐ CE-4013 D6 — schedules EVERY piece of the pack on <paramref name="kernel"/>, in one order, for every host
        /// (📄 docs/DESIGN_Subsystem_Composition_Unification.md §4.1ae.1). ⛔ Six hosts used to write these eight lines by hand, in
        /// four orders, with the spawner a global system on two of them and a module on four.
        /// </summary>
        /// <remarks>
        /// The globals first (the network systems, then request → finalization → promotion → obstacle bake → seat presets), then
        /// <see cref="SpawnSystem"/> as a <c>SingleSystemModule</c> — the host still calls this at ITS point, so its module order is unchanged.
        /// Anything the pack built and this did not schedule is logged (there is nothing left out by construction; the check guards a
        /// future piece added to the pack but not here).
        /// </remarks>
        public void RegisterOn(Fdp.ModuleHost.ModuleHostKernel kernel)
        {
            if (kernel is null) throw new ArgumentNullException(nameof(kernel));
            foreach (var sys in NetworkSystems)
                kernel.RegisterGlobalSystem(sys);
            kernel.RegisterGlobalSystem(RoundIdentitySystem);  // CE-11050 — a round's id, on every host (after the network systems, as before)
            kernel.RegisterGlobalSystem(RequestSystem);        // Input
            kernel.RegisterGlobalSystem(FinalizationSystem);   // PostSimulation
            kernel.RegisterGlobalSystem(PromotionSystem);      // BeforeSync — [UpdateAfter(GhostCreationSystem)] orders it
            kernel.RegisterGlobalSystem(ObstacleBakeSystem);   // CE-3136 P-7a — static obstacles become terrain
            kernel.RegisterGlobalSystem(HullCarveSystem);      // ⭐ CE-3829 (Swimmers R5) — slow vessels cut from the infantry mesh, on every node (its own sim-time loop)
            kernel.RegisterGlobalSystem(HeldChildParticipant); // CE-8013 ② — a split's children held until the handover
            kernel.RegisterGlobalSystem(SeatPresetSystem);     // WS-4 (W-I) — a host's seat presets board their seats
            kernel.RegisterGlobalSystem(SpawnLevelSystem);     // CE-3271 (Q94 D) — the birth level, where the position is owned
            kernel.RegisterGlobalSystem(MacroExpansionSystem); // macros S3a ④ — an instance created here expands here
            kernel.RegisterGlobalSystem(PartCleanupSystem);    // CE-4982 — a part dies with its parent, on every host (PostSimulation)
            kernel.RegisterModule(new Fdp.ModuleHost.Scheduling.SingleSystemModule("NetworkSpawning", SpawnSystem));   // BeforeSync

            var missing = Unserviceable(new object[]
            {
                SpawnSystem, RequestSystem, FinalizationSystem, PromotionSystem, ObstacleBakeSystem, HullCarveSystem, SeatPresetSystem, SpawnLevelSystem,
                MacroExpansionSystem, HeldChildParticipant, RoundIdentitySystem, PartCleanupSystem,
            }.Concat(NetworkSystems));
            if (missing.Length > 0)
                Fdp.Core.Logging.FdpLog<EntityCreation>.Warn(missing);
        }

        public string Unserviceable(IEnumerable<object> scheduled)
        {
            var seen = new HashSet<object>(scheduled ?? Enumerable.Empty<object>(),
                                           ReferenceEqualityComparer.Instance);

            var missing = new List<string>(4);
            // ⭐⭐ P2 — the FOURTH row, and it is the one this mechanism was most needed for: the other
            //   three were new capabilities a host had never had, while promotion is a capability every
            //   host ALREADY HAD from its replication module. ⇒ a host that adopts the pack and forgets
            //   to schedule this would SILENTLY LOSE ghost promotion — the exact regression shape the
            //   design warns about ("a host that has not adopted the pack would LOSE ghost promotion the
            //   moment the NED module stops registering it").
            if (!seen.Contains(PromotionSystem))
                missing.Add($"{nameof(PromotionSystem)} (GhostPromotionSystem) — arrived ghosts will " +
                            "never get their TKB projection and will stay in EntityLifecycle.Ghost " +
                            "forever. ⚠ This USED to be registered by NedReplicationModule; if this host " +
                            "relied on that, scheduling it here is not optional");
            if (!seen.Contains(RequestSystem))
                missing.Add($"{nameof(RequestSystem)} (CreateEntityRequestSystem) — this node cannot " +
                            "process entity-creation requests, including ones it targets at itself");
            if (!seen.Contains(SpawnSystem))
                missing.Add($"{nameof(SpawnSystem)} (NetworkSpawningSystem) — orders will never become entities");
            if (!seen.Contains(ObstacleBakeSystem))
                missing.Add($"{nameof(ObstacleBakeSystem)} (StaticObstacleBakeSystem) — every static obstacle (a parked car, a sandbag " +
                            "wall) stays Constructing until the lifecycle timeout DESTROYS it: the pack registered the rule that waits for it");
            if (!seen.Contains(HeldChildParticipant))
                missing.Add($"{nameof(HeldChildParticipant)} (CE-8013) — a stochastic unit's split children stay Constructing forever: the pack " +
                            "registered the rule that holds them until the handover, and nothing would release them");
            if (!seen.Contains(SeatPresetSystem))
                missing.Add($"{nameof(SeatPresetSystem)} (WS-4) — a host's seat presets (a technical's gun and gunner) are created but never " +
                            "boarded: they stand beside it, and its gun has no gunner");
            if (!seen.Contains(SpawnLevelSystem))
                missing.Add($"{nameof(SpawnLevelSystem)} (CE-3271) — a spawn's requested level (Add Entity's ground / floor) is never applied: " +
                            "the entity keeps the sent height");
            if (!seen.Contains(MacroExpansionSystem))
                missing.Add($"{nameof(MacroExpansionSystem)} (macros S3a) — a macro instance created here stays Expanding forever and the load never finishes");
            if (!seen.Contains(RoundIdentitySystem))
                missing.Add($"{nameof(RoundIdentitySystem)} (LightweightRoundIdentitySystem, CE-11050) — visible rounds (shells, grenades, rockets, tracers) never get a network id, " +
                            "so no viewer and no gateway sees them (R-271)");
            if (!seen.Contains(PartCleanupSystem))
                missing.Add($"{nameof(PartCleanupSystem)} (SubEntityCleanupSystem, CE-4982) — a deleted unit's parts (weapon mounts, EQS sensors) outlive it " +
                            "for the session. ⚠ This USED to be registered by NedReplicationModule");
            if (!seen.Contains(FinalizationSystem))
                missing.Add($"{nameof(FinalizationSystem)} — phase-2 ACKs will never be dispatched, so a " +
                            "requester waits forever");

            foreach (var sys in NetworkSystems)
                if (!seen.Contains(sys))
                    missing.Add($"{nameof(NetworkSystems)} ({sys.GetType().Name}) — " +
                                (sys is NetworkPollingSystem
                                    ? "the ownership strategy's cluster cache is never fed, so created entities grant nothing"
                                    : "delete requests addressed to this node are never processed"));

            if (missing.Count == 0) return string.Empty;

            return "EntityCreationPack built pieces this host did not schedule: " +
                   string.Join(" · ", missing);
        }
    }
}
