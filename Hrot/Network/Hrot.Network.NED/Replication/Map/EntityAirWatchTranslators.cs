using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Perception.Components;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>⭐ <c>CE-13030</c> (Drone_War §6.2a) — publishes a soldier's <see cref="AirWatch"/> from the owner of its <c>dtAirWatch</c> (the Brain group) on change (the PlaceRequest pair).</summary>
    public sealed class EntityAirWatchEgressTranslator : IDescriptorTranslator
    {
        private const long OrdinalValue = (long)EDescriptorType.dtAirWatch;
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityAirWatch> _instances;
        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityAirWatch>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityAirWatchEgressTranslator(DdsParticipant participant)
            => _instances = new(new DdsWriter<EntityAirWatch>(participant), static key => new EntityAirWatch { EntityId = (int)key });

        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<AirWatch>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<AirWatch>().DefaultRoutePublishable().WithLifecycle(EntityLifecycle.AllButTearDown).Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var entity in _query)
            {
                if (!view.HasAuthority(entity, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(entity) && view.HasComponent<GhostStateTracker>(entity)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(entity).Value;
                ref readonly var c = ref view.GetComponentRO<AirWatch>(entity);
                if (_instances.TryGetLast(netId, out var prev) && Same(in prev, in c)) continue;
                _instances.Write(netId, ToSample(netId, in c));
                SentSampleCount++;
            }
        }

        internal static EntityAirWatch ToSample(int netId, in AirWatch c) => new() { EntityId = netId, On = c.On };

        internal static bool Same(in EntityAirWatch s, in AirWatch c)
            => s.On == c.On;

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-13030</c> (Drone_War §6.2a) — applies a soldier's <see cref="AirWatch"/> on every node that does not own its <c>dtAirWatch</c> (the perception node reads it on the observer). The component is ADDED with its final value (a soldier carries none until he first watches).</summary>
    public sealed class EntityAirWatchIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtAirWatch;
        private readonly DdsReader<EntityAirWatch>? _reader;
        private readonly NetworkEntityMap _entityMap;
        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityAirWatch>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityAirWatchIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityAirWatch>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
        }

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

        internal void Receive(in EntityAirWatch d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntityAirWatch d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var entity) || !view.IsAlive(entity)) return;
            if (view is EntityRepository repo && AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            cmd.AddComponent(entity, FromSample(in d));
        }

        internal static AirWatch FromSample(in EntityAirWatch d) => new() { On = d.On };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is EntityAirWatch d && !AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0))) repo.AddComponent(entity, FromSample(in d));
        }
        public void Dispose(int networkEntityId) { }
    }
}
