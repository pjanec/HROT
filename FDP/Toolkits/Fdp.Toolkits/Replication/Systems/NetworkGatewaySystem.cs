using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Interfaces;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Lifecycle;
using Fdp.Toolkit.Lifecycle.Events;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Replication.Systems
{
    /// <summary>
    /// The creator-side waiter of the reliable-initialisation barrier: holds a locally-owned
    /// entity in <c>Constructing</c> until every peer node that must initialise a copy has
    /// reported <see cref="EntityLifecycle.Active"/>.
    ///
    /// <para>A <b>reactive</b> <see cref="DeferredConstructionParticipant"/>: it defers an entity
    /// that carries <see cref="PendingNetworkAck"/>, seeds the wait-set from the
    /// <see cref="NetworkAckPeerSet"/> stamped at spawn, and completes when the transport delivers
    /// each peer's Active status through <see cref="ReceiveLifecycleStatus"/> (or on the base
    /// timeout). An entity with no <see cref="PendingNetworkAck"/> — fast mode
    /// (<see cref="ReliableInitType.None"/>) — is acked immediately.</para>
    ///
    /// <para>The peer set is the roster membership (<c>NodeRoster.NodesWithRole</c> / the NED
    /// cluster cache) resolved at spawn and stamped onto <see cref="NetworkAckPeerSet"/>; the
    /// gateway no longer queries <c>INetworkTopology</c> (retired — no production implementation).
    /// Barrier design <c>docs/DESIGN_Cross_Node_Construction_Barrier.md</c> §1.1/§3a.4.</para>
    /// </summary>
    [UpdateInPhase(SystemPhase.BeforeSync)]
    [TickMode(TickPolicy.EveryFrame)]
    [Fdp.Core.NotState("a system/module, classified on its own")]
    public sealed class NetworkGatewaySystem : DeferredConstructionParticipant
    {
        private readonly NodeId _localNodeId;

        // Entity → the peer node ids we are still waiting for an Active ack from.
        [Fdp.Core.ProtocolCache("pending peer acks of construction handshake; cleared at world boundary")]
        private readonly Dictionary<Entity, HashSet<int>> _pendingPeerAcks = new();

        // CE-288 (C2): per-entity phase-1 tracking — the peers that have sent a prompt Constructing status
        // ("participating, in progress"), and the frame the entity was deferred (the phase-1 clock start).
        [Fdp.Core.ProtocolCache("phase-1 ack progress, handshake")]
        private readonly Dictionary<Entity, HashSet<int>> _phase1Received = new();
        [Fdp.Core.ProtocolCache("handshake start frame for timeout")]
        private readonly Dictionary<Entity, uint> _deferFrame = new();
        [Fdp.Core.ProtocolCache("once-per-entity prune latch in ack handshake")]
        private readonly HashSet<Entity> _phase1Checked = new();   // the short-timeout prune runs once per entity.

        // ⭐ CE-3529 — a peer's status that reached us BEFORE the entity was deferred. The creator publishes the entity in the frame it
        //   spawns it and defers it a frame later (the ConstructionOrder is read next frame); a fast peer answers in between. 📌 Measured
        //   on the CGF + SimHost split: SimHost published Active 95 ms before the CGF deferred ⇒ the status was dropped as "not waiting", the
        //   60-frame phase-1 probe then pruned the peer (~6 s at the windowed node's 10 fps) and marked it !fdp.reliable-init. Kept here and
        //   applied in OnDeferred; dropped on completion, destruction, the world boundary, or after EarlyStatusTtlFrames.
        [Fdp.Core.ProtocolCache("peer statuses received before the entity was deferred, handshake")]
        private readonly Dictionary<Entity, EarlyStatus> _early = new();
        [Fdp.Core.NotState("reusable scratch for the early-status age-out sweep")]
        private readonly List<Entity> _earlyExpired = new();

        /// <summary>⭐ CE-3529 — frames an early status is kept for an entity that is never deferred (one created by another node, a fast
        /// one acked at once).</summary>
        public const int EarlyStatusTtlFrames = 600;

        private sealed class EarlyStatus
        {
            public readonly HashSet<int> Seen = new();
            public readonly HashSet<int> Active = new();
            public uint Frame;
        }

        // CE-289/290 (C3/C4): the persistent creator world, cached at defer time so the reactive completion
        // path (ReceiveLifecycleStatus, called by the transport without a view) can reach the poll-store.
        private EntityRepository? _world;

        // CE-288 (C2): self-heal sink — invoked with a peer node id that missed the short phase-1 probe, so the
        // caller (NED layer) can record !fdp.reliable-init on the cluster cache and skip it next time. Null in
        // tests / when self-heal is not wired.
        private readonly System.Action<int>? _onPeerUnsupported;

        /// <summary>Sim tick rate used to convert the creator's <c>ReliableInitTimeout</c> (seconds) to frames.</summary>
        private const double FramesPerSecond = 60.0;

        /// <summary>CE-288 (C2): the SHORT phase-1 window — a wait-set peer that has not sent a Constructing
        /// status within this many frames of the entity being deferred is treated as not supporting reliable
        /// init, dropped from the wait-set, and remembered via <see cref="_onPeerUnsupported"/> (§3c ②). Much
        /// shorter than the long abort timeout, which still governs a peer that DID send phase-1 but never Active.</summary>
        public const int PHASE1_TIMEOUT_FRAMES = 60;   // ~1 s @ 60 Hz

        /// <summary>Reliable init ACK timeout in frames (5 sec @ 60Hz)</summary>
        public const int RELIABLE_INIT_TIMEOUT_FRAMES = DEFAULT_TIMEOUT_FRAMES;

        /// <summary>
        /// Constructs the creator waiter.
        /// </summary>
        /// <param name="gatewayModuleId">Module id registered with <paramref name="elm"/>.</param>
        /// <param name="localNodeId">This node's ownership node id (excluded from any peer set).</param>
        /// <param name="elm">The entity lifecycle module driving construction/destruction.</param>
        /// <param name="reliableInitTimeoutFrames">Frames before a pending ack is force-acked; ≤0 uses the default.</param>
        public NetworkGatewaySystem(
            int gatewayModuleId,
            int localNodeId,
            EntityLifecycleModule elm,
            int reliableInitTimeoutFrames = -1,
            System.Action<int>? onPeerUnsupported = null)
            : base(gatewayModuleId, elm, reliableInitTimeoutFrames)
        {
            _localNodeId = (Fdp.Core.NodeId)(localNodeId);
            _onPeerUnsupported = onPeerUnsupported;
        }

        /// <summary>The gateway is a GLOBAL waiter — it inspects every constructed entity.</summary>
        protected override bool Participates(ISimulationView view, Entity entity, long blueprintId) => true;

        /// <inheritdoc/>
        protected override void OnWorldBoundary() { _pendingPeerAcks.Clear(); _phase1Received.Clear(); _deferFrame.Clear(); _phase1Checked.Clear(); _early.Clear(); }   // ⭐ CE-3294 · CE-3529

        /// <summary>Ack immediately unless the entity is a reliable one with peers still to hear from.</summary>
        protected override bool TryImmediateComplete(ISimulationView view, Entity entity)
        {
            if (!view.HasComponent<PendingNetworkAck>(entity))
                return true; // fast mode — no cross-node wait

            // Reliable: defer only if there is at least one peer to wait for.
            return CollectPeers(view, entity).Count == 0;
        }

        /// <summary>Seed the wait-set for a deferred (reliable, non-empty-peer) entity.</summary>
        protected override void OnDeferred(ISimulationView view, Entity entity)
        {
            _world = view as EntityRepository;   // C4: cache the persistent world for the reactive path.
            var peers = CollectPeers(view, entity);
            _pendingPeerAcks[entity] = peers;

            // C2: start the phase-1 clock; no peer has reported Constructing yet.
            _deferFrame[entity] = GetFrame(view);
            var seen = new HashSet<int>();
            _phase1Received[entity] = seen;

            // ⭐ CE-3529 — what the peers already told us before we were waiting: phase-1 seen, and an Active one needs no more waiting
            //   (a wait-set emptied here completes in TryComplete this same frame)
            if (_early.Remove(entity, out var early))
            {
                seen.UnionWith(early.Seen);
                peers.ExceptWith(early.Active);
            }

            // C3: honour the creator's per-entity ReliableInitTimeout (stamped on NetworkAckPeerSet as seconds).
            if (view.HasManagedComponent<NetworkAckPeerSet>(entity))
            {
                double secs = view.GetManagedComponentRO<NetworkAckPeerSet>(entity).TimeoutSeconds;
                if (secs > 0)
                    SetPendingTimeout(entity, (int)(secs * FramesPerSecond));
            }

            // C4: publish the in-progress result so the local requestor's poll reads Pending, not "unknown".
            int netId = TryGetNetworkId(view, entity);
            if (netId != 0 && _world != null)
                ConstructionResults.GetOrCreate(_world).SetPending(netId, GetFrame(view));

            if (FdpLog<NetworkGatewaySystem>.IsDebugEnabled)
                FdpLog<NetworkGatewaySystem>.Debug(
                    "[Node-{0}] Entity {1}: reliable, waiting for {2} peer ack(s).",
                    _localNodeId, entity.Index, peers.Count);
        }

        /// <summary>Clear per-entity state and strip the transient ack tag once acked.</summary>
        protected override void OnCompleted(ISimulationView? view, Entity entity, IEntityCommandBuffer cmd)
        {
            _pendingPeerAcks.Remove(entity);
            ClearPhase1State(entity);
            _early.Remove(entity);   // ⭐ CE-3529
            cmd.RemoveComponent<PendingNetworkAck>(entity);
        }

        /// <summary>Drop wait-state for an entity destroyed before it completed.</summary>
        protected override void OnDestroyed(Entity entity)
        {
            _pendingPeerAcks.Remove(entity);
            ClearPhase1State(entity);
            _early.Remove(entity);   // ⭐ CE-3529
        }

        private void ClearPhase1State(Entity entity)
        {
            _phase1Received.Remove(entity);
            _deferFrame.Remove(entity);
            _phase1Checked.Remove(entity);
        }

        /// <summary>
        /// CE-288 (C2): the SHORT phase-1 probe. Polled each frame for a pending entity; once the phase-1 window
        /// has elapsed it prunes — exactly ONCE — every wait-set peer that never sent a Constructing/Active
        /// status (an older/external host that advertises <c>fdp.reliable-init</c> but does not deliver), records
        /// the self-heal so later creates skip it, and completes the entity if the pruned wait-set is now empty.
        /// A peer that DID report is left to the long abort timeout (§3b.3). Reactive Active acks still complete
        /// via <see cref="ReceiveLifecycleStatus"/>; this only fires when the short window lapses with holdouts.
        /// </summary>
        protected override bool TryComplete(ISimulationView view, Entity entity)
        {
            if (!_pendingPeerAcks.TryGetValue(entity, out var pending)) return false;
            if (pending.Count == 0) return ResolveSuccess(view, entity);   // ⭐ CE-3529 — every peer had answered before it was deferred
            if (_phase1Checked.Contains(entity)) return false;
            if (!_deferFrame.TryGetValue(entity, out var start)) return false;

            uint now = GetFrame(view);
            if (now - start < (uint)PHASE1_TIMEOUT_FRAMES) return false;   // window not elapsed yet

            _phase1Checked.Add(entity);   // prune once
            _phase1Received.TryGetValue(entity, out var seen);
            // Snapshot to avoid mutating the set under iteration.
            foreach (var peer in new System.Collections.Generic.List<int>(pending))
            {
                if (seen != null && seen.Contains(peer)) continue;   // it did send phase-1 → keep (long timeout governs)
                pending.Remove(peer);
                _onPeerUnsupported?.Invoke(peer);   // self-heal: record !fdp.reliable-init on the cache
                FdpLog<NetworkGatewaySystem>.Warn(
                    "[Node-{0}] Entity {1}: peer {2} missed the phase-1 probe — dropped + marked !fdp.reliable-init.",
                    _localNodeId, entity.Index, peer);
            }

            if (pending.Count != 0) return false;
            // Pruned to empty ⇒ the entity is live and nothing supporting is left to wait for → Success.
            return ResolveSuccess(view, entity);
        }

        private bool ResolveSuccess(ISimulationView view, Entity entity)
        {
            var world = (view as EntityRepository) ?? _world;
            int netId = TryGetNetworkId(view, entity);
            if (netId != 0 && world != null)
                ConstructionResults.GetOrCreate(world)
                    .Resolve(netId, ConstructionOutcome.Success, ConstructionFailReason.None, GetFrame(view));
            return true;   // base PollPending → Complete: ack + OnCompleted cleanup
        }

        /// <summary>
        /// Called by the transport when a remote node reports a lifecycle status. Removes the
        /// reporting node from the wait-set and, when it empties, acknowledges construction.
        /// Only <see cref="EntityLifecycle.Active"/> completes the handshake.
        /// </summary>
        public void ReceiveLifecycleStatus(
            Entity entity, int nodeId, EntityLifecycle state,
            IEntityCommandBuffer cmd, uint currentFrame)
        {
            if (!_pendingPeerAcks.TryGetValue(entity, out var pendingPeers))
            {
                RememberEarly(entity, nodeId, state, currentFrame);   // ⭐ CE-3529 — not waiting YET: keep it for OnDeferred
                return;
            }

            // C2: any status (Constructing phase-1 OR Active phase-2) proves the peer is participating, so it
            // has passed the short phase-1 probe and must not be pruned as unsupported.
            if (_phase1Received.TryGetValue(entity, out var seen))
                seen.Add(nodeId);

            if (state != EntityLifecycle.Active)
                return; // only Active confirmations complete the handshake

            pendingPeers.Remove(nodeId);

            if (pendingPeers.Count == 0)
            {
                // C4: record Success for the local requestor's poll-store BEFORE Complete strips state.
                int netId = _world != null ? TryGetNetworkId(_world, entity) : 0;
                Complete(entity, cmd, currentFrame); // base: ack + OnCompleted cleanup
                if (netId != 0 && _world != null)
                    ConstructionResults.GetOrCreate(_world)
                        .Resolve(netId, ConstructionOutcome.Success, ConstructionFailReason.None, currentFrame);
            }
        }

        /// <summary>⭐ CE-3529 — keep a status for an entity not (yet) deferred: only one this node may still defer (it carries
        /// <see cref="PendingNetworkAck"/>, when the world is known), and only for <see cref="EarlyStatusTtlFrames"/>.</summary>
        private void RememberEarly(Entity entity, int nodeId, EntityLifecycle state, uint currentFrame)
        {
            if (nodeId == _localNodeId) return;
            if (_world != null && (!_world.IsAlive(entity) || !_world.HasComponent<PendingNetworkAck>(entity))) return;
            if (_early.Count > 0)
            {
                _earlyExpired.Clear();
                foreach (var kv in _early)
                    if (currentFrame - kv.Value.Frame > (uint)EarlyStatusTtlFrames) _earlyExpired.Add(kv.Key);
                for (int i = 0; i < _earlyExpired.Count; i++) _early.Remove(_earlyExpired[i]);
            }
            if (!_early.TryGetValue(entity, out var e)) _early[entity] = e = new EarlyStatus();
            e.Frame = currentFrame;
            e.Seen.Add(nodeId);
            if (state == EntityLifecycle.Active) e.Active.Add(nodeId);
            if (FdpLog<NetworkGatewaySystem>.IsDebugEnabled)
                FdpLog<NetworkGatewaySystem>.Debug("[Node-{0}] Entity {1}: peer {2} reported {3} before the entity was deferred — kept.",
                    _localNodeId, entity.Index, nodeId, state);
        }

        /// <summary>
        /// CE-289 (C3): the creator's authoritative timeout expired with peers still unheard-from. ABORT — do
        /// NOT force-ack a reliable entity (§3b.3). Record <c>Failed(Timeout)</c> for the requestor, then tear the
        /// entity down locally: <c>BeginDestruction</c> emits the <c>DestructionOrder</c> that
        /// <c>CycloneNetworkCleanupSystem</c> turns into an <c>EntityMaster</c> dispose sample, so every peer's
        /// ghost is removed. The base's <c>DestructionOrder</c> path then runs <c>OnDestroyed</c> to clear our
        /// wait-state.
        /// </summary>
        protected override void OnTimeout(ISimulationView view, Entity entity, IEntityCommandBuffer cmd, uint currentFrame)
        {
            var world = (view as EntityRepository) ?? _world;
            int netId = TryGetNetworkId(view, entity);
            if (netId != 0 && world != null)
                ConstructionResults.GetOrCreate(world)
                    .Resolve(netId, ConstructionOutcome.Failed, ConstructionFailReason.Timeout, currentFrame);

            FdpLog<NetworkGatewaySystem>.Warn(
                "[Node-{0}] Entity {1} (NetId {2}): reliable-init timeout — aborting via EntityMaster dispose.",
                _localNodeId, entity.Index, netId);

            _pendingPeerAcks.Remove(entity);
            _elm.BeginDestruction(entity, currentFrame, "reliable-init-timeout", cmd);
            // ⛔ no AcknowledgeConstruction — the entity is torn down, not force-activated.
        }

        private static uint GetFrame(ISimulationView view) => view is EntityRepository r ? r.GlobalVersion : 0u;

        // The entity's network id, or 0 if it has no NetworkIdentity yet.
        private static int TryGetNetworkId(ISimulationView view, Entity entity)
            => view.HasComponent<NetworkIdentity>(entity)
                ? view.GetComponentRO<NetworkIdentity>(entity).Value
                : 0;

        // Reads the stamped peer set, excluding the local node (a node never waits for itself).
        private HashSet<int> CollectPeers(ISimulationView view, Entity entity)
        {
            var set = new HashSet<int>();
            if (!view.HasManagedComponent<NetworkAckPeerSet>(entity))
                return set;

            var peers = view.GetManagedComponentRO<NetworkAckPeerSet>(entity).ExpectedAckPeers;
            if (peers != null)
                foreach (var id in peers)
                    if (id != _localNodeId)
                        set.Add(id);
            return set;
        }
    }
}
