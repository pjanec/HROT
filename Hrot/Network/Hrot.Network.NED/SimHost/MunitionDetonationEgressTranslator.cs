using System;
using Hrot.NED.Descriptors;
using Hrot.NED.Messages;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Combat.Contracts;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Network.NED.SimHost
{
    /// <summary>
    /// Muscle-node egress translator: consumes <see cref="DetonationNotification"/> ECS events
    /// from the local event bus and publishes a <see cref="MunitionDetonation"/> DDS message.
    ///
    /// <para>
    /// Consumed by the IG for explosion particle effects and by the Damage Assessment Module
    /// (via <c>MunitionDetonationIngressTranslator</c>) to trigger damage computation.
    /// </para>
    ///
    /// <para>
    /// <b>No authority check:</b> <see cref="DetonationNotification"/> is only ever emitted by
    /// <c>HitResolutionSystem</c> on the authoritative Muscle node; a guard is therefore
    /// unnecessary.
    /// </para>
    ///
    /// <para>
    /// <b>PACK-P003:</b> <see cref="DetonationNotification"/> now carries local ECS
    /// <see cref="Entity"/> handles.  This translator resolves them to network IDs via
    /// <see cref="NetworkEntityMap"/>.  If either entity is not in the map the event is
    /// logged and skipped â€” no exception is thrown.
    /// </para>
    /// </summary>
    public sealed class MunitionDetonationEgressTranslator : IDescriptorTranslator
    {

        private readonly IDdsWriter<MunitionDetonation> _writer;
        private readonly NetworkEntityMap _entityMap;
        private readonly NodeId _localNodeId;   // ⭐ CE-1148 S2 — stamped as SourceNodeId so this node's own ingress drops it

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<MunitionDetonation>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtMunitionDetonation;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        /// <summary>Production constructor â€” creates a live DDS writer.</summary>
        public MunitionDetonationEgressTranslator(DdsParticipant participant, NetworkEntityMap entityMap, int localNodeId)
            : this(new DdsWriterAdapter<MunitionDetonation>(participant), entityMap, localNodeId)
        {
        }

        /// <summary>Testable constructor â€” accepts an injected writer stub.</summary>
        internal MunitionDetonationEgressTranslator(IDdsWriter<MunitionDetonation> writer, NetworkEntityMap entityMap, int localNodeId = 0)
        {
            _writer    = writer     ?? throw new ArgumentNullException(nameof(writer));
            _entityMap = entityMap  ?? throw new ArgumentNullException(nameof(entityMap));
            _localNodeId = (Fdp.Core.NodeId)(localNodeId);
        }

        /// <inheritdoc/>
        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        /// <summary>
        /// Drains <see cref="DetonationNotification"/> events from the view and publishes a
        /// <see cref="MunitionDetonation"/> DDS message for each one.
        /// Resolves local ECS <see cref="Entity"/> handles to network IDs via
        /// <see cref="NetworkEntityMap"/>.  Skips events where either entity is unmapped.
        /// </summary>
        public void ScanAndPublish(ISimulationView view)
        {
            var events = view.ReadEvents<DetonationNotification>();

            foreach (ref readonly var evt in events)
            {
                if (evt.IsRemote) continue;

                if (!_entityMap.TryGetNetworkId(evt.Shooter, out int shooterNetId))
                {
                    FdpLog<MunitionDetonationEgressTranslator>.Warn(
                        "[MunitionDetonationEgress] Shooter entity #{0} not in NetworkEntityMap â€” skipping detonation.",
                        evt.Shooter.Index);
                    continue;
                }

                int hitNetId = 0;   // ⭐ CE-1032 W-3 — a round that detonated on the terrain has no target
                if (evt.Target != Entity.Null && !_entityMap.TryGetNetworkId(evt.Target, out hitNetId))
                {
                    FdpLog<MunitionDetonationEgressTranslator>.Warn(
                        "[MunitionDetonationEgress] Target entity #{0} not in NetworkEntityMap â€” skipping detonation.",
                        evt.Target.Index);
                    continue;
                }

                _writer.Write(new MunitionDetonation
                {
                    SourceNodeId = _localNodeId,
                    ShooterEntityId = shooterNetId,
                    HitEntityId     = hitNetId,
                    HitX            = evt.HitX,
                    HitY            = evt.HitY,
                    HitZ            = evt.HitZ,
                    MunitionType    = evt.Ammo,
                    // ⭐ CE-3533 (§26 D-2) — which shot, the part met, the travel: the brain scores the strike from these
                    RequestId = evt.RequestId, BurstIndex = evt.BurstIndex, HasBodyPart = evt.HasBodyPart, BodyPart = evt.BodyPart, Face = evt.Face,
                    TravelX = evt.TravelX, TravelY = evt.TravelY, TravelZ = evt.TravelZ,
                });
                SentSampleCount++;
            }
        }

        /// <inheritdoc/>
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }

        /// <inheritdoc/>
        public void Dispose(int networkEntityId) { }
    }
}
