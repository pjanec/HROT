using System;
using Hrot.NED.Descriptors;
using Hrot.NED.Messages;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Network.NED.SimHost
{
    /// <summary>⭐ <c>CE-1128</c> (docs/DESIGN_Visual_Effects.md §10) — the Muscle's local <see cref="RoundImpactNotification"/>s to the wire
    /// (DDS <c>RoundImpact</c>), for every map host's puffs and marks.</summary>
    public sealed class RoundImpactEgressTranslator : IDescriptorTranslator
    {
        private readonly IDdsWriter<RoundImpact> _writer;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<RoundImpact>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtRoundImpact;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        private readonly NodeId _localNodeId;   // ⭐ CE-1148 S2 — stamped as SourceNodeId so this node's own ingress drops it

        public RoundImpactEgressTranslator(DdsParticipant participant, NetworkEntityMap entityMap, int localNodeId)
            : this(new DdsWriterAdapter<RoundImpact>(participant), entityMap, localNodeId) { }

        internal RoundImpactEgressTranslator(IDdsWriter<RoundImpact> writer, NetworkEntityMap entityMap, int localNodeId = 0)
        {
            _writer    = writer    ?? throw new ArgumentNullException(nameof(writer));
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _localNodeId = (Fdp.Core.NodeId)(localNodeId);
        }

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            foreach (ref readonly var evt in view.ReadEvents<RoundImpactNotification>())
            {
                if (evt.IsRemote) continue;
                _entityMap.TryGetNetworkId(evt.Shooter, out int shooterId);   // a mark needs no shooter: 0 when unknown
                int obstacleId = 0;
                if (!evt.Obstacle.IsNull) _entityMap.TryGetNetworkId(evt.Obstacle, out obstacleId);   // ⭐ CE-11119 — the parked car this impact marks
                _writer.Write(new RoundImpact
                {
                    ShooterEntityId = shooterId, X = evt.X, Y = evt.Y, Z = evt.Z,
                    NormalX = evt.NormalX, NormalY = evt.NormalY, NormalZ = evt.NormalZ,
                    TravelX = evt.TravelX, TravelY = evt.TravelY, TravelZ = evt.TravelZ,
                    MunitionType = evt.Ammo, Kind = evt.Kind, Material = evt.Material, SourceNodeId = _localNodeId, ObstacleEntityId = obstacleId,   // ⭐ CE-11009 (RR-9); ⭐ CE-11119
                });
                SentSampleCount++;
            }
        }

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>⭐ <c>CE-1128</c> — a DDS <c>RoundImpact</c> becomes a remote <see cref="RoundImpactNotification"/>, which
    /// <c>EffectSpawnSystem</c> draws. ⭐ CE-1148 S2 (Node Roles §3.5) — on every node: this node's own samples come back and are dropped
    /// by <c>SourceNodeId</c>, so a marking node draws each of its marks once.</summary>
    public sealed class RoundImpactIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private readonly DdsReader<RoundImpact>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<RoundImpact>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtRoundImpact;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        private readonly NodeId _localNodeId;

        public RoundImpactIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, int localNodeId)
        {
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _localNodeId = (Fdp.Core.NodeId)(localNodeId);
            _reader    = participant is not null ? new DdsReader<RoundImpact>(participant) : null;
        }

        /// <inheritdoc />
        public int DiscardIngress() => _reader.DiscardAll();   // ⭐ CE-3329 W5

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_reader is null) return;
            using var loan = _reader.Take();
            foreach (var sample in loan)
            {
                if (!sample.IsValid) continue;
                ReceivedSampleCount++;
                var d = sample.Data;
                ProcessSample(in d, cmd);
            }
        }

        internal void ProcessSample(in RoundImpact d, IEntityCommandBuffer cmd)
        {
            if (d.SourceNodeId != 0 && d.SourceNodeId == _localNodeId) return;   // ⭐ CE-1148 S2 — this node's own mark
            _entityMap.TryGetEntity(d.ShooterEntityId, out var shooter);
            Entity obstacle = default;
            if (d.ObstacleEntityId != 0) _entityMap.TryGetEntity(d.ObstacleEntityId, out obstacle);   // ⭐ CE-11119 (a car this node does not know yet: null)
            cmd.PublishEvent(new RoundImpactNotification
            {
                Shooter = shooter, X = d.X, Y = d.Y, Z = d.Z, NormalX = d.NormalX, NormalY = d.NormalY, NormalZ = d.NormalZ,
                TravelX = d.TravelX, TravelY = d.TravelY, TravelZ = d.TravelZ, Ammo = d.MunitionType, Kind = d.Kind, Material = d.Material, IsRemote = true, Obstacle = obstacle,   // ⭐ CE-11009 (RR-9); ⭐ CE-11119
            });
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
