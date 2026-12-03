using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ <c>CE-11088</c> (marksmanship design §25 BR-6) — publishes a pop-up target's CHANGING <see cref="TargetMechanism"/> fields (Up, UpSince, Exposure, DownReason, Origin, Armed) from the node owning its <c>dtTargetMechanism</c> (the Muscle: <c>TargetMechanismSystem</c> runs
    /// there), on change. The <c>EntityHitMarks</c> / <c>EntityPartDamage</c> shape; the authored schedule stays scenario data on every node.
    /// </summary>
    public sealed class EntityTargetMechanismEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityTargetMechanism> _instances;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTargetMechanism>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtTargetMechanism;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityTargetMechanismEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityTargetMechanism>(participant) : null, static key => new EntityTargetMechanism { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            BeginFrame(view);
            ScanState(view, offFrame: false);
        }

        public void BeginFrame(ISimulationView view) => _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted (CE-4007, 8.3)

        /// <summary>The state scan: reads only <paramref name="view"/>'s components and writes nothing to it, so it may run on the off-frame replica. 0 B when nothing changed.</summary>
        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<TargetMechanism>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<TargetMechanism>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<TargetMechanism>(e));
                if (_instances.Unchanged(netId, sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityTargetMechanism ToSample(int netId, in TargetMechanism m)
            => new() { EntityId = netId, Up = m.Up, DownReason = m.DownReason, Armed = m.Armed, Exposure = m.Exposure, UpSince = m.UpSince, Origin = m.Origin };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-11088</c> (BR-6) — applies a pop-up target's published changing state on this node: the brain's copy of the target keeps its AUTHORED schedule and takes Up / UpSince / Exposure / DownReason / Origin / Armed from the Muscle.
    /// An unknown entity is dropped; the recorded owner never takes its own sample back.</summary>
    public sealed class EntityTargetMechanismIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtTargetMechanism;
        private readonly DdsReader<EntityTargetMechanism>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTargetMechanism>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityTargetMechanismIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityTargetMechanism>(participant) : null;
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

        /// <summary>Applies one sample (the test seam): the target's own authored schedule is kept; a target with none yet gets the changing fields on a default mechanism.</summary>
        internal void Apply(in EntityTargetMechanism d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo && AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            var m = view.HasComponent<TargetMechanism>(e) ? view.GetComponentRO<TargetMechanism>(e) : new TargetMechanism { Kind = TargetMechanism.PopUp };
            m.Up = d.Up; m.DownReason = d.DownReason; m.Armed = d.Armed; m.Exposure = d.Exposure; m.UpSince = d.UpSince; m.Origin = d.Origin;
            cmd.AddComponent(e, m);
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
