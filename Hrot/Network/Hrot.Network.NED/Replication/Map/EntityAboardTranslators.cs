using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐⭐ <c>CE-3611</c> (C7; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.7; unreal-ig's CE-11133 rule 1) — publishes a body's <see cref="Aboard"/> from the node owning
    /// its <c>dtAboard</c> (the Muscle — the node that moves it): when he BOARDS (a frame, a place), when his place in the frame moves by <see cref="MoveM"/> or turns by <see cref="TurnRad"/>, and once
    /// when he LEAVES (<c>Active</c> 0). ⛔ Never while he stands still on a moving deck (his <c>Local</c> holds; the frame's own pose replicates). The bodies aboard are kept in a reused list (no
    /// allocation in the steady state) to publish the leave of one that has gone.
    /// </summary>
    public sealed class EntityAboardEgressTranslator : IDescriptorTranslator
    {
        /// <summary>A place in the frame this far from the last one sent is sent again (m).</summary>
        public const float MoveM = 0.05f;
        /// <summary>A heading in the frame this far from the last one sent is sent again (rad, ~2°).</summary>
        public const float TurnRad = 0.035f;

        private const long OrdinalValue = (long)EDescriptorType.dtAboard;
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityAboard> _instances;
        [Fdp.Core.ProtocolCache("the bodies published aboard, forgotten when the instances are (OnFrame)")]
        private readonly List<(int NetId, Entity Entity)> _on = new();
        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityAboard>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityAboardEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityAboard>(participant) : null, static key => new EntityAboard { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            // ⭐ CE-3803 — a replaced world deleted the instances: the list of what was published goes with them (a reused handle / id must get no stale leave)
            if (_instances.OnFrame(view)) _on.Clear();
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<Aboard>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<Aboard>().DefaultRoutePublishable().Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(OrdinalValue, 0);
            // ① the bodies that LEFT a frame since the last frame: one Active 0 sample each
            for (int i = _on.Count - 1; i >= 0; i--)
            {
                var (netId, e) = _on[i];
                if (view.IsAlive(e) && view.HasComponent<Aboard>(e)) continue;
                var last = _instances.TryGetLast(netId, out var prev) ? prev : new EntityAboard { EntityId = netId };
                last.Active = 0;
                _instances.Write(netId, last);
                SentSampleCount++;
                _on.RemoveAt(i);
            }
            // ② the bodies aboard now: a sample when one boards, changes frame, or moves / turns in it beyond the thresholds
            foreach (var unit in _query)
            {
                if (!view.HasAuthority(unit, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(unit).Value;
                var sample = ToSample(netId, view.GetComponentRO<Aboard>(unit));
                if (_instances.TryGetLast(netId, out var prev) && Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
                bool listed = false;
                for (int i = 0; i < _on.Count; i++) if (_on[i].NetId == netId) { listed = true; break; }
                if (!listed) _on.Add((netId, unit));
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityAboard ToSample(int netId, in Aboard a)
            => new()
            {
                EntityId = netId, Active = 1, FrameId = a.Frame.NetworkId,
                LocalX = a.Local.X, LocalY = a.Local.Y, LocalZ = a.Local.Z, LocalYaw = a.LocalYaw,
            };

        /// <summary>The same place aboard: active, the same frame, within <see cref="MoveM"/> and <see cref="TurnRad"/> of the last one sent.</summary>
        internal static bool Same(in EntityAboard a, in EntityAboard b)
        {
            if (a.Active != b.Active || a.FrameId != b.FrameId) return false;
            float dx = a.LocalX - b.LocalX, dy = a.LocalY - b.LocalY, dz = a.LocalZ - b.LocalZ;
            if (dx * dx + dy * dy + dz * dz > MoveM * MoveM) return false;
            return MathF.Abs(MathF.IEEERemainder(a.LocalYaw - b.LocalYaw, 2f * MathF.PI)) <= TurnRad;
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ <c>CE-3611</c> (C7) — applies a body's published <see cref="Aboard"/> on every node that does not move it (a late joiner included: TransientLocal): <c>Active</c> 1 ⇒ set (the frame
    /// by its network id), 0 ⇒ removed. ⛔ The receiver does not CARRY him (<c>CarrySystem</c> carries only a body whose position it owns); it knows he rides, and a client draws him on the frame's
    /// replica × <c>Local</c>. An unknown id makes a ghost; the recorded owner never takes its own sample back.
    /// </summary>
    public sealed class EntityAboardIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtAboard;
        private readonly DdsReader<EntityAboard>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly GhostCreationSystem _ghostCreationSystem;
        private readonly NodeId _localNodeId;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityAboard>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityAboardIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, GhostCreationSystem ghostCreationSystem, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<EntityAboard>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _ghostCreationSystem = ghostCreationSystem ?? throw new ArgumentNullException(nameof(ghostCreationSystem));
            _localNodeId = (NodeId)localNodeId;
        }

        /// <inheritdoc />
        public int DiscardIngress() => _reader.DiscardAll();

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_reader is null) return;
            using var loan = _reader.Take();
            foreach (var sample in loan)
            {
                if (!sample.IsValid || sample.Info.InstanceState != DdsInstanceState.Alive) continue;
                ReceivedSampleCount++;
                Apply(sample.Data, cmd, view);
            }
        }

        /// <summary>Takes one sample (the test seam), as <see cref="PollIngress"/> does for each one it reads.</summary>
        internal void Receive(in EntityAboard d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntityAboard d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!ThermalIngress.Resolve(d.EntityId, _entityMap, _ghostCreationSystem, view, _localNodeId, out var entity)) return;
            if (view is EntityRepository repo && Owns(repo, entity)) return;
            if (d.Active != 0) cmd.SetComponent(entity, FromSample(in d));
            else if (view.HasComponent<Aboard>(entity)) cmd.RemoveComponent<Aboard>(entity);
        }

        /// <summary>The component a sample carries (the test seam).</summary>
        internal static Aboard FromSample(in EntityAboard d)
            => new() { Frame = new Fdp.Toolkit.Replication.EntityRef(d.FrameId), Local = new Vector3(d.LocalX, d.LocalY, d.LocalZ), LocalYaw = d.LocalYaw };

        public void ScanAndPublish(ISimulationView view) { }

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is not EntityAboard d || Owns(repo, entity)) return;
            if (d.Active != 0) repo.SetComponent(entity, FromSample(in d));
            else if (repo.HasComponent<Aboard>(entity)) repo.RemoveComponent<Aboard>(entity);
        }

        public void Dispose(int networkEntityId) { }

        private static bool Owns(EntityRepository repo, Entity entity)
            => AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0));
    }
}
