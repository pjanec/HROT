using System;
using Hrot.NED.Descriptors;
using Hrot.NED.Messages;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Combat.Events;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Network.NED.SimHost
{
    /// <summary>
    /// Brain-node egress translator: consumes <see cref="WeaponFireIntent"/> ECS events
    /// from the local event bus and publishes a <see cref="WeaponFireRequest"/> DDS message
    /// to the Muscle node.
    ///
    /// <para>
    /// <b>Authority gate:</b> Only publishes if the local node has authority for the
    /// shooter entity (i.e. the Brain is the cognitive owner).  Remote shooters are
    /// skipped to avoid duplicate publishes in a multi-Brain topology.
    /// </para>
    ///
    /// <para>
    /// <b>AllInOne compatibility:</b> In an AllInOne process <see cref="FireProcessingSystem"/>
    /// runs in the Input phase and consumes all <see cref="WeaponFireIntent"/> events before
    /// <see cref="ScanAndPublish"/> is reached in the egress phase.  The translator therefore
    /// finds an empty span and produces no DDS traffic, which is the desired behaviour.
    /// </para>
    ///
    /// <para>
    /// <b>PACK-P003:</b> <see cref="WeaponFireIntent"/> now carries local ECS
    /// <see cref="Entity"/> handles. The authority check uses the <c>Shooter</c> entity
    /// directly; network IDs are resolved via <see cref="NetworkEntityMap"/> only when
    /// writing the DDS wire message.  If either entity is unmapped the event is skipped
    /// without an exception.
    /// </para>
    /// </summary>
    public sealed class WeaponFireIntentEgressTranslator : IDescriptorTranslator
    {

        private readonly IDdsWriter<WeaponFireRequest> _writer;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<WeaponFireRequest>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtWeaponFireRequest;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        /// <summary>Production constructor — creates a live DDS writer.</summary>
        public WeaponFireIntentEgressTranslator(DdsParticipant participant, NetworkEntityMap entityMap)
            : this(new DdsWriterAdapter<WeaponFireRequest>(participant), entityMap)
        {
        }

        /// <summary>Testable constructor — accepts an injected writer stub.</summary>
        internal WeaponFireIntentEgressTranslator(
            IDdsWriter<WeaponFireRequest> writer,
            NetworkEntityMap entityMap)
        {
            _writer    = writer    ?? throw new ArgumentNullException(nameof(writer));
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
        }

        /// <inheritdoc/>
        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        /// <summary>
        /// Drains <see cref="WeaponFireIntent"/> events from the view and publishes a
        /// <see cref="WeaponFireRequest"/> DDS message for each shooter entity that the
        /// local node has authority over.
        /// </summary>
        public void ScanAndPublish(ISimulationView view)
        {
            var events = view.ReadEvents<WeaponFireIntent>();

            foreach (ref readonly var evt in events)
            {
                if (evt.IsRemote) continue;

                // Authority check: only publish for locally-owned shooter entities.
                if (!view.HasAuthority(evt.Shooter))
                    continue;

                // Resolve shooter entity → network ID for the DDS wire message.
                if (!_entityMap.TryGetNetworkId(evt.Shooter, out int shooterNetId))
                {
                    FdpLog<WeaponFireIntentEgressTranslator>.Warn(
                        "[WeaponFireIntentEgress] Shooter entity #{0} not in NetworkEntityMap — skipping intent.",
                        evt.Shooter.Index);
                    continue;
                }

                // Resolve target entity → network ID for the DDS wire message.
                int targetNetId = 0;   // ⭐ CE-1032 W-8 — 0 = fire at the point
                if (!evt.AtPoint && !_entityMap.TryGetNetworkId(evt.Target, out targetNetId))
                {
                    FdpLog<WeaponFireIntentEgressTranslator>.Warn(
                        "[WeaponFireIntentEgress] Target entity #{0} not in NetworkEntityMap — skipping intent.",
                        evt.Target.Index);
                    continue;
                }

                _writer.Write(new WeaponFireRequest
                {
                    ShooterEntityId = shooterNetId,
                    TargetEntityId  = targetNetId,
                    WeaponIndex     = evt.WeaponIndex,
                    PointX          = evt.TargetPoint.X,
                    PointY          = evt.TargetPoint.Y,
                    PointZ          = evt.TargetPoint.Z,
                    AmmoGuid        = evt.AmmoGuid,   // ⭐ M8 — the loaded round (R-169: the one new wire field)
                    Charge          = evt.Charge,     // ⭐ IF-1 (I3, R-169 appended) — the fire solution
                    HighArc         = evt.HighArc,
                    BodyStance      = evt.BodyStance,   // ⭐ CE-2326 (appended)
                    RaisedAt        = evt.RaisedAt,   // ⭐ CE-2180 (R-169 appended) — when the brain raised it
                    FuzeSeconds     = evt.FuzeSeconds,   // ⭐ CE-3235 (R-169 appended) — a thrown-back live round's fuze left
                    BurnSeconds     = evt.BurnSeconds,   // ⭐ CE-3236 (R-169 appended) — a thrown-back canister's burn left
                    RequestId       = evt.RequestId,     // ⭐ Q94 A-1 (R-3018)
                    BurstId = evt.BurstId, BurstRounds = evt.BurstRounds, BurstIndex = evt.BurstIndex,   // ⭐ CE-11033 (R-11013)
                    Human = evt.Human,   // ⭐ SD-S7 R-1 (D-193, appended)
                    OriginalShooterEntityId = !evt.OriginalShooter.IsNull && _entityMap.TryGetNetworkId(evt.OriginalShooter, out int originalNetId) ? originalNetId : 0,   // ⭐ CE-4155 (SR-82)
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
