using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Terrain;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ <c>CE-11116</c> (R-11025; docs/designs/structure-damage/DESIGN_Solid_Building_Collapse.md P-2) — publishes a cell's collapsed-solid-building <see cref="SolidDamage"/> from the node that owns the
    /// entity's <c>dtSolidDamage</c> descriptor — the node that felled the trunks — on change. The <see cref="EntityBuildingDamageEgressTranslator"/> shape (send-on-change
    /// keyed by network id, a ghost never published), without its key: a solid is keyed by its centre, the same on every node.
    /// </summary>
    public sealed class EntitySolidDamageEgressTranslator : IDescriptorTranslator
    {
        private const long OrdinalValue = (long)EDescriptorType.dtSolidDamage;

        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntitySolidDamage> _instances;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntitySolidDamage>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntitySolidDamageEgressTranslator(DdsParticipant participant)
        {
            _instances = new(new DdsWriter<EntitySolidDamage>(participant), static key => new EntitySolidDamage { EntityId = (int)key });
        }

        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<SolidDamage>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<SolidDamage>().DefaultRoutePublishable().WithLifecycle(EntityLifecycle.AllButTearDown).Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var entity in _query)
            {
                if (!view.HasAuthority(entity, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(entity) && view.HasComponent<GhostStateTracker>(entity)) continue;   // a ghost is never the owner (CE-2335)
                int netId = view.GetComponentRO<NetworkIdentity>(entity).Value;
                ref readonly var damage = ref view.GetComponentRO<SolidDamage>(entity);
                if (_instances.TryGetLast(netId, out var prev) && Matches(in prev, in damage)) continue;   // compare BEFORE converting: a steady tick builds nothing
                _instances.Write(netId, ToSample(netId, in damage));
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntitySolidDamage ToSample(int netId, in SolidDamage c)
        {
            int n = Math.Min((int)c.Count, SolidDamage.Capacity);
            var list = new List<DdsSolidCollapse>(n);
            for (int i = 0; i < n; i++)
            {
                var k = c.Get(i);
                list.Add(new DdsSolidCollapse { X = k.X, Y = k.Y, At = k.At, Cause = k.Cause, BlastX = k.BlastX, BlastY = k.BlastY, BlastZ = k.BlastZ });
            }
            return new EntitySolidDamage { EntityId = netId, CellX = c.CellX, CellY = c.CellY, Solids = list };
        }

        internal static bool Matches(in EntitySolidDamage prev, in SolidDamage c)
        {
            if (prev.CellX != c.CellX || prev.CellY != c.CellY) return false;
            int n = Math.Min((int)c.Count, SolidDamage.Capacity);
            if ((prev.Solids?.Count ?? 0) != n) return false;
            for (int i = 0; i < n; i++)
            {
                var k = c.Get(i); var p = prev.Solids![i];
                if (p.X != k.X || p.Y != k.Y || p.At != k.At || p.Cause != k.Cause || p.BlastX != k.BlastX || p.BlastY != k.BlastY || p.BlastZ != k.BlastZ) return false;
            }
            return true;
        }
        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);   // the delete goes on the wire

        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ <c>CE-11116</c> — applies a cell's collapsed-solid-building published <see cref="SolidDamage"/> on every node that does not own it; every reader then builds its
    /// <see cref="CollapsedSolids"/> from the view it runs on (<c>DoorStates.Of</c> → <see cref="DoorStates.Solids"/>). The <see cref="EntityBuildingDamageIngressTranslator"/>
    /// shape — an unknown id makes a ghost, the recorded owner never takes its own sample back — with nothing to resolve or defer (a solid needs no terrain index).
    /// </summary>
    public sealed class EntitySolidDamageIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtSolidDamage;

        private readonly DdsReader<EntitySolidDamage>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly GhostCreationSystem _ghostCreationSystem;
        private readonly NodeId _localNodeId;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntitySolidDamage>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntitySolidDamageIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, GhostCreationSystem ghostCreationSystem, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<EntitySolidDamage>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _ghostCreationSystem = ghostCreationSystem ?? throw new ArgumentNullException(nameof(ghostCreationSystem));
            _localNodeId = (Fdp.Core.NodeId)(localNodeId);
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
        internal void Receive(in EntitySolidDamage d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntitySolidDamage data, IEntityCommandBuffer cmd, ISimulationView view)
        {
            int netId = data.EntityId;
            if (!_entityMap.TryGetEntity(netId, out var entity))
            {
                if (view is not EntityRepository repo)
                {
                    FdpLog<EntitySolidDamageIngressTranslator>.Warn("[Node-{0}] Cannot create ghost for NetID {1}: view is read-only.", _localNodeId, netId);
                    return;
                }
                entity = _ghostCreationSystem.CreateGhost(repo, netId);
            }
            if (view is EntityRepository ownerCheck && Owns(ownerCheck, entity)) return;
            cmd.SetComponent(entity, FromSample(in data));
        }

        /// <summary>The component a sample carries (the test seam).</summary>
        internal static SolidDamage FromSample(in EntitySolidDamage d)
        {
            var c = new SolidDamage { CellX = d.CellX, CellY = d.CellY };
            int n = Math.Min(d.Solids?.Count ?? 0, SolidDamage.Capacity);
            for (int i = 0; i < n; i++)
            {
                var k = d.Solids![i];
                c.Set(i, new SolidCollapse { X = k.X, Y = k.Y, At = k.At, Cause = k.Cause, BlastX = k.BlastX, BlastY = k.BlastY, BlastZ = k.BlastZ });
            }
            c.Count = (byte)n;
            return c;
        }

        public void ScanAndPublish(ISimulationView view) { }

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is not EntitySolidDamage d || Owns(repo, entity)) return;
            repo.SetComponent(entity, FromSample(in d));
        }

        public void Dispose(int networkEntityId) { }

        private static bool Owns(EntityRepository repo, Entity entity)
            => AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0));
    }
}
