using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Lifecycle;
using Fdp.Toolkit.NetworkSpawning.Events;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.NetworkSpawning.Systems
{
    /// <summary>
    /// Centralised system that replaces per-node entity-spawning boilerplate.
    /// Consumes <see cref="SpawnEntityCommand"/>, <see cref="UpdateEntityCommand"/>,
    /// and <see cref="DestroyEntityCommand"/> managed events each tick and drives
    /// the ECS + ELM lifecycle machinery.
    /// </summary>
    [UpdateInPhase(SystemPhase.BeforeSync)]
    [TickMode(TickPolicy.EveryFrame)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public class NetworkSpawningSystem : IEcsModuleSystem
    {
        /// <summary>⭐ R-1068 — spawns whose command asked for a DIS other than its TKB type's (reported and not honoured). For rails and diagnostics.</summary>
        public int DisMismatches { get; private set; }

        private readonly ITkbDatabase _tkbDb;
        private readonly EntityLifecycleModule _elm;
        private readonly NetworkEntityMap _networkMap;
        private readonly INetworkIdAllocator _idAllocator;
        private readonly NodeId _localNodeId;
        [Fdp.Core.NotState("injected translator list, set in ctor")]
        private readonly IReadOnlyList<ITkbEntityTranslator> _translators;
        private readonly Action<EntityRepository, Entity, bool>? _onEntitySpawned;

        /// <param name="tkbDb">TKB template registry.</param>
        /// <param name="elm">Entity lifecycle module that manages construction/destruction handshakes.</param>
        /// <param name="networkMap">Entity ↔ network-ID registry.</param>
        /// <param name="idAllocator">Network-ID allocator (stub or DDS-backed).</param>
        /// <param name="translators">
        /// 🔴🔴 <b>The node's TKB→ECS projection list. Omitting it means "spawn entities with NO TKB
        /// template components at all" — not "spawn a default set".</b>
        ///
        /// <para>⚠⚠ <b>This parameter is optional and defaults to <c>Array.Empty</c>, which is a
        /// SILENT no-op:</b> step 4 of <c>ProcessSpawn</c> is <c>foreach (var t in _translators)
        /// t.Inject(...)</c> — the only writer of descriptor-derived components in this system — so an
        /// empty list turns it into a zero-iteration loop. The entity still gets its
        /// <c>NetworkIdentity</c>, <c>NetworkAuthority</c>, <c>TkbIdentity</c> and DIS header, so it
        /// looks spawned; it simply carries none of its type's kinematics, combat, perception,
        /// behaviour or presentation. 📌 Measured 2026-08-30 (<c>CE-138</c>): one host reached
        /// production this way.</para>
        ///
        /// <para>⛔⛔ <b>Do NOT use a short list to narrow what a host materialises.</b> That is not the
        /// narrowing lever. Every <see cref="ITkbEntityTranslator"/> is contractually required to guard
        /// each write with <c>repo.IsComponentTypeRegistered&lt;T&gt;()</c>, so a translator whose
        /// components this host never registered is already a no-op. ⇒ ⭐ <b>the per-host difference is
        /// the REGISTRATION SET; the translator list should be the node's full projection set.</b>
        /// A component the host does not want is excluded by not registering it, which fails loudly at
        /// one place, rather than by omitting a translator, which fails silently everywhere.</para>
        ///
        /// <para>⭐ Pass the SAME instance to <see cref="EntityLifecycleModule"/> and
        /// <c>GhostPromotionSystem</c> — <c>docs/designs/tkb-1/DESIGN.md</c> §6.5 calls that the node's
        /// "single point of truth".</para>
        /// </param>
        /// <param name="onEntitySpawned">
        /// Optional post-spawn hook: <c>(world, entity, isLocalAuthority)</c>, invoked after components
        /// and authority bits are set and before the entity is registered in the network map.
        /// </param>
        /// <param name="localNodeId">This node's logical ID, used to fill NetworkAuthority.</param>
        public NetworkSpawningSystem(
            ITkbDatabase tkbDb,
            EntityLifecycleModule elm,
            NetworkEntityMap networkMap,
            INetworkIdAllocator idAllocator,
            int localNodeId,
            IReadOnlyList<ITkbEntityTranslator>? translators = null,
            Action<EntityRepository, Entity, bool>? onEntitySpawned = null,
            Fdp.Toolkit.Replication.Abstractions.IExpectedPeersProvider? expectedPeers = null)
        {
            _tkbDb            = tkbDb       ?? throw new ArgumentNullException(nameof(tkbDb));
            _elm              = elm         ?? throw new ArgumentNullException(nameof(elm));
            _networkMap       = networkMap  ?? throw new ArgumentNullException(nameof(networkMap));
            _idAllocator      = idAllocator ?? throw new ArgumentNullException(nameof(idAllocator));
            _localNodeId      = (Fdp.Core.NodeId)(localNodeId);
            _translators      = translators ?? System.Array.Empty<ITkbEntityTranslator>();
            _onEntitySpawned  = onEntitySpawned;
            _expectedPeers    = expectedPeers;
        }

        // Resolves the peer set a reliable-init entity must wait for (null ⇒ no cross-node wait).
        // See DESIGN_Cross_Node_Construction_Barrier.md §3a.4/§3a.7.
        private readonly Fdp.Toolkit.Replication.Abstractions.IExpectedPeersProvider? _expectedPeers;


        /// <inheritdoc />
        public void Execute(ISimulationView view, float deltaTime)
        {
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;   // ⭐ CE-3329 P2 — a replay: the recording owns the world (DESIGN_Replay_Time_Axis_And_Review §12l)
            var world = view as EntityRepository;
            if (world == null) return;

            var cmdBuffer = view.GetCommandBuffer();

            foreach (var cmd in view.ReadManagedEvents<SpawnEntityCommand>())
                ProcessSpawn(world, view.Tick, cmd, cmdBuffer);

            foreach (var cmd in view.ReadManagedEvents<UpdateEntityCommand>())
                ProcessUpdate(world, cmd);

            foreach (var cmd in view.ReadManagedEvents<DestroyEntityCommand>())
                ProcessDestroy(world, view.Tick, cmd, cmdBuffer);
        }

        // ─── Spawn ────────────────────────────────────────────────────────────

        private void ProcessSpawn(EntityRepository world, uint tick,
            SpawnEntityCommand cmd, IEntityCommandBuffer cmdBuffer)
        {
            // 1. Resolve network ID (0 = allocate a new one)
            int networkId = cmd.NetworkId != 0 ? cmd.NetworkId : _idAllocator.AllocateId();
            FdpLog<NetworkSpawningSystem>.Debug(
                "[Node-{0}] ProcessSpawn: NetworkId={1} TkbType={2}", _localNodeId, networkId, cmd.TkbType);

            // 2. Duplicate guard — drop it if that id is already a LIVE entity here.
            //    ⭐ CE-13445 — an id whose entity is DEAD (torn down, its map entry not pruned yet) is free again: a car switched to SUMO comes back under its own id
            //    (📐 pl-house-garage: the returning car 1001 was dropped here, silently, 13 s after ours was destroyed). The stale entry goes, the spawn goes on.
            if (_networkMap.TryGetEntity(networkId, out var mapped))
            {
                if (world.IsAlive(mapped))
                {
                    FdpLog<NetworkSpawningSystem>.Warn("[Node-{0}] spawn of network id {1} dropped: it is already a live entity here", _localNodeId, networkId);
                    return;
                }
                FdpLog<NetworkSpawningSystem>.Info("[Node-{0}] network id {1} was a dead entity's (its map entry not yet pruned): freed for the new spawn", _localNodeId, networkId);
                _networkMap.Unregister(networkId, tick);
            }

            // 3. Validate TKB type before creating the entity
            if (!_tkbDb.TryGetByType(cmd.TkbType, out var template))
            {
                Console.Error.WriteLine(
                    $"[NS] Unknown TkbType {cmd.TkbType} – spawn of network entity {networkId} skipped.");
                return;
            }

            // 4. Create ECS entity and apply TKB blueprint defaults.
            // ⚠ This loop IS the "Apply TKB template components" step of the spawn flow in
            //   docs/projects/relationships/Hrot-Simulation-Pipeline.md §4.3, and it is the ONLY writer
            //   of descriptor-derived components in this method. With an empty _translators it is a
            //   zero-iteration loop and the entity is born with identity but no type — see the
            //   `translators` ctor doc.
            var entity = world.CreateEntity();
            // Set lifecycle header immediately so queries that filter by Constructing
            // can find this entity even before all peer ACKs arrive.
            world.SetLifecycleState(entity, EntityLifecycle.Constructing);
            foreach (var t in _translators)
                t.Inject(world, entity, template);

            // 5. Core network components (order matches design doc §4.3)
            world.SetComponent(entity, new NetworkIdentity(networkId));
            // NetworkAuthority is the single ownership component (CE-281 — NetworkOwnership retired,
            // it was a byte-identical duplicate written on the line below).
            world.AddComponent(entity, new NetworkAuthority(cmd.OwnerNodeId, _localNodeId));

            // Permanent identity component — lives on the entity forever and drives
            // the GhostPromotionSystem query on the receiver side.
            world.AddComponent(entity, new TkbIdentity { TkbType = cmd.TkbType });

            // ⭐⭐ R-1068 (CE-6557, user 2026-12-16: "give one TKB type exactly one DIS") — the entity's DIS IS its TKB type's DIS, always.
            //   A command carrying a DIFFERENT one is a defect upstream (no scenario stores a DIS any more, R-1068): it is reported and NOT honoured,
            //   so one TKB type can never show two DIS types. A command's DIS that equals the template's (the wire copy, a pass-through) is fine.
            ulong disValue = template.DisType.Value;
            if (cmd.DisType != 0 && cmd.DisType != disValue)
            {
                DisMismatches++;
                Console.Error.WriteLine(
                    "[NS] R-1068: spawn of network entity " + networkId + " (TkbType " + cmd.TkbType + ") asked for DIS " + new DISEntityType { Value = cmd.DisType } + " — its type's DIS is " + template.DisType + "; the type's is used.");
            }
            world.SetDisType(entity, new DISEntityType { Value = disValue });

            // 7. Optional reliable-init handshake component
            if (cmd.InitType != ReliableInitType.None)
            {
                world.AddComponent(entity, new PendingNetworkAck { ExpectedType = cmd.InitType });

                // Cross-node construction barrier (CE-283, §3a.4): stamp the peer set the creator must
                // collect Active acks from, in the SAME frame as PendingNetworkAck so the gateway sees it
                // when it processes the ConstructionOrder BeginConstruction publishes below. A null provider
                // (or an empty set) leaves the entity fast-mode: the gateway acks it immediately.
                if (_expectedPeers != null)
                {
                    // CE-287 (C1): the provider yields the capability-filtered present peers (advertising
                    // fdp.reliable-init) minus local. Intersect with the creator's OPTIONAL narrowing list
                    // (its own role policy) — null ⇒ wait for all of them (§3b.1).
                    var peers = _expectedPeers.GetExpectedPeers(cmd.TkbType, _localNodeId);
                    var arr = IntersectReliablePeers(peers, cmd.ReliableInitPeers);
                    if (arr.Length > 0)
                    {
                        world.AddComponent(entity, new NetworkAckPeerSet
                        {
                            ExpectedAckPeers = arr,
                            TimeoutSeconds   = cmd.ReliableInitTimeout?.TotalSeconds ?? 0.0,
                        });
                    }
                }
            }

            // 7b. ⭐⭐⭐ D2 — a THROWAWAY entity is stamped so the scenario serializer skips it.
            //   Every node that materialises the entity runs this, so the sketch is excluded from the
            //   save on the SAVING node too -- which is the whole point: the creator (e.g. an IG) never
            //   answers the cluster-wide save, but its entity still replicates into worlds that do.
            //   ⛔ Derived HERE rather than replicated as component state: the decision must survive the
            //   authoring node disconnecting, and a receiver cannot resolve a departed node's role.
            //   📄 docs/DESIGN_Node_Roles_And_Policies.md §7.3 (R-140).
            if (cmd.IsTransient)
                world.AddComponent(entity, new Fdp.Toolkit.Scenario.ScenarioIgnoreTag());

            // 8. Apply caller-supplied component overrides on top of TKB defaults.
            // Fast path: explicitly typed fields, no boxing, no reflection.
            if (cmd.InitialTransform.HasValue)
                world.SetComponent(entity, cmd.InitialTransform.Value);
            if (cmd.InitialVelocity.HasValue)
                world.SetComponent(entity, cmd.InitialVelocity.Value);

            // Fallback: rare/managed components via reflection.
            if (cmd.InitialComponents != null)
            {
                bool savedStance = false;
                foreach (var component in cmd.InitialComponents)
                {
                    EntityComponentReflector.SetComponent(world, entity, component);
                    savedStance |= component is Hrot.MuscleCharacter.Animation.Components.StanceIntent;
                }
                // ⭐ B-4 (Details forms D2, Q7) — a SAVED stance: the body starts IN it (status = intent, acknowledged) — no stand-up-then-drop transition
                if (savedStance) Fdp.Toolkit.Replication.Attributes.FormAttributes.SeedStatus(world, entity);
            }

            // 8b. ⭐ CE-1017 S2 — the birth-height request, AFTER every override so it wins over a transform carried in
            //   InitialComponents too. 📄 docs/DESIGN_Add_Entity_Picker.md §2e (here, not in CreateEntityRequestSystem: eleven
            //   direct publishers bypass that system). ⭐⭐ CE-3271 (Q94 D, R-3018) — ASKED here, not resolved: SpawnLevelSystem
            //   resolves it on the node that owns the position (this one, unless the yield grants it away this frame).
            if (cmd.SpawnHeight is { } height)
                SpawnLevels.Request(world, entity, height);

            bool isLocalAuthority = cmd.OwnerNodeId == _localNodeId;
            if (isLocalAuthority)
            {
                // Locally spawned entities must start with authority bits enabled for
                // every component currently present on the entity.
                ref var compNS = ref world.GetComponentMask(entity.Index);
                ref var metaNS = ref world.GetMetadata(entity.Index);
                metaNS.AuthorityMask = compNS;

                // ⭐⭐⭐ S4 / D-7 — the CREATOR CLAIMS ALL (push-only, R-164). 📄 docs/DESIGN_Ownership_Groups_And_Grants.md
                //   §5.5 D-7; Q79 §0.7 ③. The role-affinity decline that stood here (P3 step 2) is RETIRED: the
                //   creator keeps everything it did not GRANT away, and LocalAuthorityYieldSystem removes exactly the
                //   granted groups. ⛔ A creator that declines by role leaves those components unowned until a
                //   promoter claims them — and several nodes may hold one role (R-162), so "the promoter" is not one node.
            }
            _onEntitySpawned?.Invoke(world, entity, isLocalAuthority);


            // 9. Register BEFORE starting lifecycle so any system that responds to
            //    ConstructionOrder can already resolve the entity via the map.
            _networkMap.Register(networkId, entity);

            // 10. ELM BeginConstruction — must be the very last call
            _elm.BeginConstruction(entity, cmd.TkbType, tick, cmdBuffer);
        }

        /// <summary>CE-287 (C1): the effective reliable-init wait-set. <paramref name="capabilityFiltered"/> is
        /// the provider's capability-filtered present peers (already minus local); <paramref name="creatorList"/>
        /// is the creator's OPTIONAL narrowing (its own role policy). null ⇒ wait for all of the filtered set;
        /// otherwise the intersection. Empty ⇒ no cross-node wait (the gateway acks immediately, fast-mode).</summary>
        private static int[] IntersectReliablePeers(IReadOnlyList<int>? capabilityFiltered, int[]? creatorList)
        {
            if (capabilityFiltered == null || capabilityFiltered.Count == 0)
                return Array.Empty<int>();
            if (creatorList == null)
                return capabilityFiltered is int[] a ? a : System.Linq.Enumerable.ToArray(capabilityFiltered);

            var narrow = new HashSet<int>(creatorList);
            var result = new List<int>(capabilityFiltered.Count);
            foreach (var id in capabilityFiltered)
                if (narrow.Contains(id))
                    result.Add(id);
            return result.ToArray();
        }

        // ─── Update ───────────────────────────────────────────────────────────

        private void ProcessUpdate(EntityRepository world, UpdateEntityCommand cmd)
        {
            if (!_networkMap.TryGetEntity(cmd.NetworkId, out var entity))
            {
                Console.Error.WriteLine(
                    $"[NS] UpdateEntityCommand for unknown network entity {cmd.NetworkId} – ignored.");
                return;
            }

            if (cmd.ComponentsToUpdate == null) return;

            foreach (var component in cmd.ComponentsToUpdate)
                EntityComponentReflector.SetComponent(world, entity, component);
        }

        // ─── Destroy ──────────────────────────────────────────────────────────

        private void ProcessDestroy(EntityRepository world, uint tick,
            DestroyEntityCommand cmd, IEntityCommandBuffer cmdBuffer)
        {
            if (!_networkMap.TryGetEntity(cmd.NetworkId, out var entity))
            {
                Console.Error.WriteLine(
                    $"[NS] DestroyEntityCommand for unknown network entity {cmd.NetworkId} – ignored.");
                return;
            }

            // ⭐ CE-4276 (edit framework F2) — a user's delete on a node that does not own the entity: the egress asks the owner (with the request id);
            //   ⛔ the replica is NOT torn down here — the owner's dispose removes it. (Was: the local ghost torn down at once, before any answer.)
            if (cmd.RequestId != Guid.Empty && !cmd.IsRemote && !Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.HasAuthority(world, entity))
                return;

            // Mark TearDown in lifecycle state so queries / other systems see the intent
            // immediately (before ACK round-trip completes).
            cmdBuffer.SetLifecycleState(entity, EntityLifecycle.TearDown);

            _elm.BeginDestruction(entity, tick, cmd.Reason ?? "destroyed", cmdBuffer);
        }

    }
}
