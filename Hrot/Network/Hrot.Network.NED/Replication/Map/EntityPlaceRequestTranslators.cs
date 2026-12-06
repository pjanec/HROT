using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.Toolkit.Navigation;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>⭐ <c>CE-6512</c> (training §48 LR-1) — publishes a body's <see cref="PlaceRequest"/> from the owner of its <c>dtPlaceRequest</c> (the Brain group) on change — a new <c>Seq</c> is a change (the RamOrder pair).</summary>
    public sealed class EntityPlaceRequestEgressTranslator : IDescriptorTranslator
    {
        private const long OrdinalValue = (long)EDescriptorType.dtPlaceRequest;
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityPlaceRequest> _instances;
        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityPlaceRequest>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityPlaceRequestEgressTranslator(DdsParticipant participant)
            => _instances = new(new DdsWriter<EntityPlaceRequest>(participant), static key => new EntityPlaceRequest { EntityId = (int)key });

        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<PlaceRequest>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<PlaceRequest>().DefaultRoutePublishable().WithLifecycle(EntityLifecycle.AllButTearDown).Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var entity in _query)
            {
                if (!view.HasAuthority(entity, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(entity) && view.HasComponent<GhostStateTracker>(entity)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(entity).Value;
                ref readonly var c = ref view.GetComponentRO<PlaceRequest>(entity);
                if (_instances.TryGetLast(netId, out var prev) && Same(in prev, in c)) continue;
                _instances.Write(netId, ToSample(netId, in c));
                SentSampleCount++;
            }
        }

        internal static EntityPlaceRequest ToSample(int netId, in PlaceRequest c) => new()
        {
            EntityId = netId, PosX = c.Pos.X, PosY = c.Pos.Y, PosZ = c.Pos.Z, Yaw = c.Yaw, Seq = c.Seq,
        };

        internal static bool Same(in EntityPlaceRequest s, in PlaceRequest c)
            => s.Seq == c.Seq && s.PosX == c.Pos.X && s.PosY == c.Pos.Y && s.PosZ == c.Pos.Z && s.Yaw == c.Yaw;

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-6512</c> (training §48 LR-1) — applies a body's <see cref="PlaceRequest"/> on every node that does not own its <c>dtPlaceRequest</c> (the node that owns its <c>SimTransform</c> applies it, <c>PlaceRequestSystem</c>). The component is ADDED with its final value (the body carries none until its first request). An unknown entity waits for nothing: a request is a one-off the flow repeats with the next <c>Seq</c>.</summary>
    public sealed class EntityPlaceRequestIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtPlaceRequest;
        private readonly DdsReader<EntityPlaceRequest>? _reader;
        private readonly NetworkEntityMap _entityMap;
        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityPlaceRequest>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityPlaceRequestIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityPlaceRequest>(participant) : null;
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

        internal void Receive(in EntityPlaceRequest d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntityPlaceRequest d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var entity) || !view.IsAlive(entity)) return;
            if (view is EntityRepository repo && AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            cmd.AddComponent(entity, FromSample(in d));
        }

        internal static PlaceRequest FromSample(in EntityPlaceRequest d) => new()
        {
            Pos = new WorldPoint(d.PosX, d.PosY, d.PosZ), Yaw = d.Yaw, Seq = d.Seq,
        };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is EntityPlaceRequest d && !AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0))) repo.AddComponent(entity, FromSample(in d));
        }
        public void Dispose(int networkEntityId) { }
    }
}
