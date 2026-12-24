using System.Numerics;
using Hrot.NED.Descriptors;
using Hrot.NED.Common;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Interfaces;
using Fdp.Core;
using Fdp.Core.Logging;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Modules.Geographic;
using Fdp.ModuleHost.Abstractions;

using EcsNavigationIntent = Fdp.Toolkit.Navigation.NavigationIntent;
using EcsNavMode          = Fdp.Toolkit.Navigation.NavigationMode;
using NodeId = Fdp.Core.NodeId;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// Egress translator: reads the ECS <see cref="EcsNavigationIntent"/> component
    /// for all locally-owned entities and publishes a DDS <see cref="Hrot.NED.Descriptors.NavigationIntent"/>
    /// sample for each.
    /// </summary>
    public sealed class NavigationIntentEgressTranslator : IDescriptorTranslator
    {
        // ⭐⭐ CE-4007 (Cluster Load Phase §8.3) — what this writer published: the instances it deletes on a destruction, a wipe or (as an
        //   unregister) a hand-over.
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<Hrot.NED.Descriptors.NavigationIntent> _instances;
        private readonly NetworkEntityMap _entityMap;
        private readonly NodeId _localNodeId;
        // Tracks the tick of the last scan so QueryDelta can skip unchanged chunks.
        [Fdp.Core.ProtocolCache("egress QueryDelta cursor; reset to 0 on time-travel gives full republish")]
        private uint _lastScanTick;
        // Fine-grained per-entity change filter: stores the last-published IntentId so that
        // chunk-level false positives (multiple entities in a dirty 64KB block) are dropped
        // without any executor coupling or shadow ECS component.
        // Key = full Entity handle (Index + Generation), Value = last IntentId that was
        // published to DDS for that exact entity instance.
        // ⭐ CE-2208 — the fingerprint is (IntentId, Flags): a FLAG change on the same command must cross too. The Brain's hold release
        //   (FlagBitReleaseHold, FollowRouteExecutor — a level, written without a new IntentId) never left the Brain node before, so on a
        //   split cluster a helicopter held its Rope / Unload / Drop stop for ever (live ua-fast-rope-roof, 2026-10-16).
        [Fdp.Core.ProtocolCache("last-sent (IntentId,Flags,RunwayEnd) per entity for egress change detection")]
        private readonly System.Collections.Generic.Dictionary<Entity, (uint IntentId, byte Flags, Fdp.Core.WorldPoint RunwayEnd)> _lastPublishedIntentId
            = new System.Collections.Generic.Dictionary<Entity, (uint IntentId, byte Flags, Fdp.Core.WorldPoint RunwayEnd)>();

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<Hrot.NED.Descriptors.NavigationIntent>();
        public long   DescriptorOrdinal => (long)EDescriptorType.dtNavigationIntent;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        // NavigationIntent ECS component ID = NavigationContractsComponentIds.NavigationIntent = 67
        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly IReadOnlyList<int> _targetIds = new int[] { Fdp.Toolkit.Navigation.NavigationContractsComponentIds.NavigationIntent };
        public IReadOnlyList<int> TargetComponentIds => _targetIds;

        public NavigationIntentEgressTranslator(
            DdsParticipant      dds,
            NetworkEntityMap    entityMap,
            int localNodeId)
            : this(new DdsWriterAdapter<Hrot.NED.Descriptors.NavigationIntent>(dds),
                   entityMap, localNodeId)
        {
        }

        /// <summary>
        /// Testable constructor. Accepts a pre-built writer so unit tests can
        /// capture published samples without a live DDS participant.
        /// </summary>
        internal NavigationIntentEgressTranslator(
            IDdsWriter<Hrot.NED.Descriptors.NavigationIntent> writer,
            NetworkEntityMap    entityMap,
            int localNodeId)
        {
            if (writer is null) throw new System.ArgumentNullException(nameof(writer));
            _instances = new(s => writer.Write(s), s => writer.DisposeInstance(s), s => writer.UnregisterInstance(s),
                static key => new Hrot.NED.Descriptors.NavigationIntent { EntityId = (int)key });
            _entityMap    = entityMap    ?? throw new System.ArgumentNullException(nameof(entityMap));
            _localNodeId  = (Fdp.Core.NodeId)(localNodeId);
        }

        /// <summary>The wire sample of one intent (⭐ the one mapping; its inverse is the ingress translator's <c>FromWire</c>).</summary>
        internal static Hrot.NED.Descriptors.NavigationIntent ToWire(int entityId, in EcsNavigationIntent intent)
            => new()
            {
                EntityId         = entityId,
                IntentId         = intent.IntentId,
                Mode             = MapMode(intent.Mode),
                FinalDestination = Hrot.Map.Common.Replication.Utils.EnuWire.ToWire(intent.FinalDestination),
                TargetSpeed      = intent.TargetSpeed,
                ArrivalRadius    = intent.ArrivalRadius,
                RouteHandle      = intent.RouteHandle,
                LayerMask        = intent.LayerMask,
                BackendForce     = intent.BackendForce,
                Flags            = intent.Flags,
                MaxReplans       = intent.MaxReplans,
                ReverseAllowed   = intent.ReverseAllowed,
                RouteEntityId    = intent.RouteEntityId,   // ⭐ CE-2171
                RunwayEnd        = Hrot.Map.Common.Replication.Utils.EnuWire.ToWire(intent.RunwayEnd),   // ⭐ CE-13136
                OrderedOffDeck   = intent.OrderedOffDeck,   // ⭐ CE-3814
                MaySwim          = intent.MaySwim,          // ⭐ CE-3824
            };

        /// <summary>No ingress for this translator.</summary>
        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        /// <summary>
        /// Publishes <see cref="Hrot.NED.Descriptors.NavigationIntent"/> to DDS for every
        /// authority-owned entity whose <see cref="EcsNavigationIntent"/> has changed since
        /// the last scan.
        ///
        /// Two-tier filtering:
        ///   1. Coarse (unmanaged, zero-alloc): QueryDelta skips entire 64KB EntityHeader
        ///      chunks that have not been written since _lastScanTick.
        ///   2. Fine (per-entity, O(1)): IntentId comparison in a local dictionary drops the
        ///      remaining chunk-level false positives — entities adjacent in memory to the one
        ///      that actually changed — without requiring any executor coupling or shadow ECS
        ///      component.  Because every executor (MoveToExecutor, FollowRouteExecutor, etc.)
        ///      increments IntentId on each new command, a change in IntentId is a strict
        ///      proxy for "this entity's navigation order actually changed".
        /// </summary>
        public void ScanAndPublish(ISimulationView view)
        {
            if (_instances.OnFrame(view)) _lastPublishedIntentId.Clear();   // a wiped world: every instance this writer published is deleted (CE-4007, §8.3)
            // QueryDelta is a concrete-repository API; bail out gracefully when view
            // is a snapshot or test double that does not implement it.
            var repo = view as EntityRepository;
            if (repo == null)
                return;

            // Detect time-travel and force a full network baseline
            if (repo.GlobalVersion < _lastScanTick)
            {
                _lastScanTick = 0;
                _lastPublishedIntentId.Clear();
            }

            var query = view.Query()
                .With<EcsNavigationIntent>()
                .DefaultRoutePublishable()
                .WithLifecycle(EntityLifecycle.AllButTearDown)
                .Build();

            long packedKey = Fdp.Toolkit.Replication.Extensions.OwnershipExtensions.PackKey(DescriptorOrdinal, 0);

            // 1. Coarse unmanaged filter: skips all chunks unchanged since the last scan.
            foreach (var entity in repo.QueryDelta(query, _lastScanTick))
            {
                // Only publish navigation intent for locally-owned entities.
                if (!view.HasAuthority(entity, packedKey))
                    continue;

                ref readonly var intent = ref view.GetComponentRO<EcsNavigationIntent>(entity);

                // Skip an entity that was never commanded (the default intent). ⭐ CE-3026 — a Mode=None WITH an IntentId is a
                //   STOP (MoveToExecutor.OnExit, a cancelled behavior) and must cross the wire: it used to be skipped too, so on a
                //   cluster the vehicle kept driving after the Brain finished or aborted the move (live run 2026-10-03: ~10 m
                //   past the destination), while in the editor the same stop was applied — two behaviours for one command.
                if (intent.Mode == EcsNavMode.None && intent.IntentId == 0)
                    continue;

                // 2. Fine-grained per-entity filter: only publish when IntentId (or, CE-2208, Flags) changed.
                //    IntentId is incremented by every executor (MoveToExecutor, FollowRouteExecutor,
                //    etc.) on each new navigation command, making it a zero-coupling change
                //    fingerprint that needs no MarkDirty calls anywhere in the AI layer.
                if (_lastPublishedIntentId.TryGetValue(entity, out var last)
                    && last.IntentId == intent.IntentId && last.Flags == intent.Flags
                    && last.RunwayEnd.Equals(intent.RunwayEnd))   // ⭐ CE-13136 — a runway named or changed on the same order crosses too
                    continue;

                ref readonly var netId = ref view.GetComponentRO<NetworkIdentity>(entity);

                // ⭐ AQ107 B — the 3D destination (local ENU, Z up — P3D-304) goes onto the wire as it is: a copy.
                _instances.Write(netId.Value, ToWire((int)netId.Value, in intent));

                SentSampleCount++;
                // Record the published IntentId so the same command is not resent next frame.
                _lastPublishedIntentId[entity] = (intent.IntentId, intent.Flags, intent.RunwayEnd);

                FdpLog<NavigationIntentEgressTranslator>.Trace(
                    "[Node-{0}] NavigationIntent egress: EntityId={1} IntentId={2} Mode={3}",
                    _localNodeId, netId.Value, intent.IntentId, intent.Mode);
            }

            _lastScanTick = repo.GlobalVersion;
        }

        /// <summary>
        /// Ghost promotion is not needed for NavigationIntent egress.
        /// </summary>
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }

        /// <summary>No DDS dispose needed for navigation intent.</summary>
        public void Dispose(int networkEntityId)
        {
            if (_entityMap.TryGetEntity(networkEntityId, out var entity)) _lastPublishedIntentId.Remove(entity);
            _instances.Dispose(networkEntityId);   // ⭐ CE-4007 — a destroyed entity's intent is deleted on the wire
        }

        /// <summary>⭐ CE-4079 ② — the grantee confirmed (F7): let go of the instance WITHOUT disposing it, and forget what was published so a reclaim republishes.</summary>
        public void ReleaseInstance(int networkEntityId, long instanceId)
        {
            if (_entityMap.TryGetEntity(networkEntityId, out var entity)) _lastPublishedIntentId.Remove(entity);
            _lastScanTick = 0;   // the next scan looks at every chunk again, so a reclaimed intent is republished
            _instances.Release(networkEntityId);
        }

        // â”€â”€ Enum mapping â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€

        internal static ENavigationMode MapMode(EcsNavMode mode) => mode switch
        {
            EcsNavMode.DirectPoint   => ENavigationMode.NAV_DIRECT_POINT,
            EcsNavMode.FollowRoute   => ENavigationMode.NAV_FOLLOW_ROUTE,
            EcsNavMode.JoinFormation => ENavigationMode.NAV_JOIN_FORMATION,
            EcsNavMode.RoadGraph     => ENavigationMode.NAV_ROAD_GRAPH,
            EcsNavMode.PathToPoint   => ENavigationMode.NAV_PATH_TO_POINT,
            EcsNavMode.Manual        => ENavigationMode.NAV_MANUAL,   // ⭐ CE-3173
            EcsNavMode.Traffic       => ENavigationMode.NAV_TRAFFIC,  // ⭐ AQ93 R-4023
            EcsNavMode.AirCombat     => ENavigationMode.NAV_AIR_COMBAT,   // ⭐ CE-10000 (AC-2, RV-6) — mode 8 crosses the wire
            EcsNavMode.FlyIndoors        => ENavigationMode.NAV_INDOOR,       // ⭐ CE-13076 (DW-16) — mode 9 crosses the wire
            EcsNavMode.Land          => ENavigationMode.NAV_LAND,         // ⭐ CE-13137 — mode 10 crosses the wire
            EcsNavMode.DropRun       => ENavigationMode.NAV_DROP_RUN,     // ⭐ CE-13163
            _                        => ENavigationMode.NAV_NONE,
        };
    }
}
