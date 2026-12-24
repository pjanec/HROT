using System.Numerics;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Replication.Services;
using Fdp.Modules.Geographic;
using Fdp.ModuleHost.Abstractions;

using EcsNavigationIntent = Fdp.Toolkit.Navigation.NavigationIntent;
using EcsNavMode          = Fdp.Toolkit.Navigation.NavigationMode;

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// Ingress translator: polls the DDS <c>NavigationIntent</c> topic and
    /// updates the ECS <see cref="EcsNavigationIntent"/> component for the
    /// matching entity.
    ///
    /// <para>
    /// The wire destination (local ENU metres, AQ107 B) is copied into the ECS destination.
    /// Entities not yet registered in the <see cref="NetworkEntityMap"/> are silently skipped.
    /// </para>
    /// </summary>
    public sealed class NavigationIntentIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private readonly DdsReader<Hrot.NED.Descriptors.NavigationIntent> _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly NodeId _localNodeId;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<Hrot.NED.Descriptors.NavigationIntent>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtNavigationIntent;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public NavigationIntentIngressTranslator(
            DdsParticipant      dds,
            NetworkEntityMap    entityMap,
            int localNodeId)
        {
            _reader       = new DdsReader<Hrot.NED.Descriptors.NavigationIntent>(dds);
            _entityMap    = entityMap    ?? throw new System.ArgumentNullException(nameof(entityMap));
            _localNodeId  = (Fdp.Core.NodeId)(localNodeId);
        }

        /// <inheritdoc />
        public int DiscardIngress() => _reader.DiscardAll();   // ⭐ CE-3329 W5

        /// <summary>
        /// Polls DDS reader and updates <see cref="EcsNavigationIntent"/> on matching entities.
        /// </summary>
        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            using var loan = _reader.Take();

            foreach (var sample in loan)
            {
                if (!sample.IsValid)
                    continue;

                ReceivedSampleCount++;
                var msg = sample.Data;

                if (!_entityMap.TryGetEntity(msg.EntityId, out var entity))
                {
                    // Entity not yet known — skip silently (no ghost creation for intent).
                    FdpLog<NavigationIntentIngressTranslator>.Debug(
                        "[Node-{0}] NavigationIntent ingress: unknown EntityId={1} — skipped", _localNodeId, msg.EntityId);
                    continue;
                }

                // ⭐ S8 / F-5 — skip our OWN sample looping back: the descriptor's RECORDED owner writes this state, so the
                //   last value it published must not overwrite the one it holds now. ⛔ Recorded owner only (IsRecordedOwner):
                //   a ghost still being built has no record and takes the sample. 📄 docs/DESIGN_Ownership_Groups_And_Grants.md
                //   §3 F-5, §5.6 S8.
                if (Fdp.Toolkit.Replication.Extensions.AuthorityExtensions.IsRecordedOwner(
                        view, entity, Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(DescriptorOrdinal, 0)))
                    continue;

                cmd.SetComponent(entity, FromWire(in msg));

                FdpLog<NavigationIntentIngressTranslator>.Debug(
                    "[Node-{0}] NavigationIntent ingress: EntityId={1} IntentId={2} Mode={3}",
                    _localNodeId, msg.EntityId, msg.IntentId, msg.Mode);
            }
        }

        /// <summary>The intent of one wire sample (⭐ the one mapping; its inverse is the egress translator's <c>ToWire</c>).</summary>
        internal static EcsNavigationIntent FromWire(in Hrot.NED.Descriptors.NavigationIntent msg)
            => new()
            {
                IntentId         = msg.IntentId,
                Mode             = MapMode(msg.Mode),
                // ⭐ AQ107 B — the wire destination is local ENU, Z up (P3D-304): the ECS destination as it is — a copy.
                FinalDestination = Hrot.Map.Common.Replication.Utils.EnuWire.FromWire(msg.FinalDestination),
                TargetSpeed      = msg.TargetSpeed,
                ArrivalRadius    = msg.ArrivalRadius,
                // ⭐ CE-3026 — RouteHandle was sent and dropped here; the rest is new on the wire.
                RouteHandle      = msg.RouteHandle,
                LayerMask        = msg.LayerMask,
                BackendForce     = msg.BackendForce,
                Flags            = msg.Flags,
                MaxReplans       = msg.MaxReplans,
                ReverseAllowed   = msg.ReverseAllowed,
                RouteEntityId    = msg.RouteEntityId,   // ⭐ CE-2171
                RunwayEnd        = Hrot.Map.Common.Replication.Utils.EnuWire.FromWire(msg.RunwayEnd),   // ⭐ CE-13136
                OrderedOffDeck   = msg.OrderedOffDeck,   // ⭐ CE-3814
                MaySwim          = msg.MaySwim,          // ⭐ CE-3824
            };

        /// <summary>No egress for this translator.</summary>
        public void ScanAndPublish(ISimulationView view) { }

        /// <summary>No DDS dispose needed.</summary>
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }

        /// <summary>No DDS dispose needed.</summary>
        public void Dispose(int networkEntityId) { }

        // ── Enum mapping ──────────────────────────────────────────────────────

        internal static EcsNavMode MapMode(ENavigationMode mode) => mode switch
        {
            ENavigationMode.NAV_DIRECT_POINT   => EcsNavMode.DirectPoint,
            ENavigationMode.NAV_FOLLOW_ROUTE   => EcsNavMode.FollowRoute,
            ENavigationMode.NAV_JOIN_FORMATION => EcsNavMode.JoinFormation,
            // ⭐ CE-3026 — the two the egress always sent and this side never mapped: RoadGraph arrived as None
            //   (a road-graph order from the Brain stopped the vehicle), and PathToPoint is new.
            ENavigationMode.NAV_ROAD_GRAPH     => EcsNavMode.RoadGraph,
            ENavigationMode.NAV_PATH_TO_POINT  => EcsNavMode.PathToPoint,
            ENavigationMode.NAV_MANUAL         => EcsNavMode.Manual,   // ⭐ CE-3173
            ENavigationMode.NAV_TRAFFIC        => EcsNavMode.Traffic,  // ⭐ AQ93 R-4023
            ENavigationMode.NAV_AIR_COMBAT     => EcsNavMode.AirCombat,   // ⭐ CE-10000 (AC-2, RV-6)
            ENavigationMode.NAV_INDOOR         => EcsNavMode.FlyIndoors,      // ⭐ CE-13076 (DW-16)
            ENavigationMode.NAV_LAND           => EcsNavMode.Land,            // ⭐ CE-13137
            ENavigationMode.NAV_DROP_RUN       => EcsNavMode.DropRun,         // ⭐ CE-13163
            _                                  => EcsNavMode.None,
        };
    }
}
