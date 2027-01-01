using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ <c>CE-3725</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md LT-8) — publishes a body's <see cref="LinkTraversal"/> from the node owning its <c>dtLinkTraversal</c> (the Muscle — the
    /// node that moves it): ONCE when it starts (kind, ends, duration, the sim time it started) and once when it ends (<c>Active</c> 0) — never per tick. A crossing's lifetime is seconds, so the
    /// set of men on one is small: it is kept in a reused list (no allocation in the steady state) to publish the end of a crossing that has gone.
    /// </summary>
    public sealed class EntityLinkTraversalEgressTranslator : IDescriptorTranslator
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLinkTraversal;
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityLinkTraversal> _instances;
        [Fdp.Core.ProtocolCache("the crossings published on, forgotten when the instances are (OnFrame)")]
        private readonly List<(int NetId, Entity Entity)> _on = new();
        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLinkTraversal>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityLinkTraversalEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityLinkTraversal>(participant) : null, static key => new EntityLinkTraversal { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            // ⭐ CE-3803 — a replaced world deleted the instances: the list of what was published goes with them (a reused handle / id must get no stale leave)
            if (_instances.OnFrame(view)) _on.Clear();
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<LinkTraversal>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<LinkTraversal>().DefaultRoutePublishable().Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(OrdinalValue, 0);
            double now = view.Time;
            // ① the crossings that ENDED since the last frame: one Active 0 sample each
            for (int i = _on.Count - 1; i >= 0; i--)
            {
                var (netId, e) = _on[i];
                if (view.IsAlive(e) && view.HasComponent<LinkTraversal>(e)) continue;
                var last = _instances.TryGetLast(netId, out var prev) ? prev : new EntityLinkTraversal { EntityId = netId };
                last.Active = 0;
                _instances.Write(netId, last);
                SentSampleCount++;
                _on.RemoveAt(i);
            }
            // ② the crossings on now: a sample when one STARTS (or changes kind / ends) — the time on it is not resent, a reader derives it from Start
            foreach (var unit in _query)
            {
                if (!view.HasAuthority(unit, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(unit).Value;
                var crossing = view.GetComponentRO<LinkTraversal>(unit);
                int vehicleId = !crossing.Vehicle.IsNull && view.IsAlive(crossing.Vehicle) && view.HasComponent<NetworkIdentity>(crossing.Vehicle)
                    ? view.GetComponentRO<NetworkIdentity>(crossing.Vehicle).Value : 0;   // ⭐ CE-13433
                var sample = ToSample(netId, crossing, now, vehicleId);
                if (_instances.TryGetLast(netId, out var prev) && SameCrossing(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
                bool listed = false;
                for (int i = 0; i < _on.Count; i++) if (_on[i].NetId == netId) { listed = true; break; }
                if (!listed) _on.Add((netId, unit));
            }
        }

        /// <summary>The wire form (the test seam): <paramref name="now"/> − <see cref="LinkTraversal.Elapsed"/> is when it started.</summary>
        internal static EntityLinkTraversal ToSample(int netId, in LinkTraversal c, double now, int vehicleId = 0)
            => new()
            {
                EntityId = netId, Active = 1, Kind = (byte)c.Kind,
                FromX = c.From.X, FromY = c.From.Y, FromZ = c.From.Z, ToX = c.To.X, ToY = c.To.Y, ToZ = c.To.Z,
                Start = now - c.Elapsed, Duration = c.Duration, OpeningIdPlus1 = c.OpeningIdPlus1, Side = c.Side > 0 ? (byte)1 : c.Side < 0 ? (byte)2 : (byte)0,   // ⭐ CE-13409
                VehicleId = vehicleId,   // ⭐ CE-13433
            };

        /// <summary>The same crossing — its kind and ends, active — whatever its time on it (the start drifts by float rounding as Elapsed grows).</summary>
        internal static bool SameCrossing(in EntityLinkTraversal a, in EntityLinkTraversal b)
            => a.Active == b.Active && a.Kind == b.Kind && a.FromX == b.FromX && a.FromY == b.FromY && a.FromZ == b.FromZ && a.ToX == b.ToX && a.ToY == b.ToY && a.ToZ == b.ToZ
               && a.Duration == b.Duration && Math.Abs(a.Start - b.Start) < 0.05;

        /// <summary>The last sample sent for an entity (the test seam).</summary>
        internal bool TryGetLast(int netId, out EntityLinkTraversal sample) => _instances.TryGetLast(netId, out sample);

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ <c>CE-3725</c> (LT-8) — applies a body's published crossing on every node that does not move it (a late joiner included: TransientLocal): <c>Active</c> 1 ⇒ the <see cref="LinkTraversal"/>
    /// set, its time on it from the sample's start; <c>Active</c> 0 ⇒ removed. An unknown id makes a ghost; the recorded owner never takes its own sample back.
    /// </summary>
    public sealed class EntityLinkTraversalIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLinkTraversal;
        private readonly DdsReader<EntityLinkTraversal>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly GhostCreationSystem _ghostCreationSystem;
        private readonly NodeId _localNodeId;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLinkTraversal>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityLinkTraversalIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, GhostCreationSystem ghostCreationSystem, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<EntityLinkTraversal>(participant) : null;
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
        internal void Receive(in EntityLinkTraversal d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntityLinkTraversal d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!ThermalIngress.Resolve(d.EntityId, _entityMap, _ghostCreationSystem, view, _localNodeId, out var entity)) return;
            if (view is EntityRepository repo && Owns(repo, entity)) return;
            if (d.Active != 0) cmd.SetComponent(entity, FromSample(in d, view.Time, VehicleOf(in d, view)));
            else if (view.HasComponent<LinkTraversal>(entity)) cmd.RemoveComponent<LinkTraversal>(entity);
        }

        /// <summary>The crossing a sample carries at sim time <paramref name="now"/> (the test seam): its time on it is now − its start, within its duration.</summary>
        internal static LinkTraversal FromSample(in EntityLinkTraversal d, double now, Entity vehicle = default)
            => new()
            {
                Kind = (TraversalKind)d.Kind, Phase = 1,
                From = new System.Numerics.Vector3(d.FromX, d.FromY, d.FromZ), To = new System.Numerics.Vector3(d.ToX, d.ToY, d.ToZ),
                OpeningIdPlus1 = d.OpeningIdPlus1, Side = d.Side switch { 1 => (sbyte)1, 2 => (sbyte)-1, _ => (sbyte)0 },   // ⭐ CE-13409
                Vehicle = vehicle,   // ⭐ CE-13433
                Duration = d.Duration, Elapsed = (float)Math.Clamp(now - d.Start, 0d, d.Duration),
            };

        /// <summary>⭐ <c>CE-13433</c> — the vehicle the sample names, as this node knows it (Null: none, or not here yet).</summary>
        private Entity VehicleOf(in EntityLinkTraversal d, ISimulationView view)
            => d.VehicleId != 0 && _entityMap.TryGetEntity(d.VehicleId, out var v) && view.IsAlive(v) ? v : Entity.Null;

        public void ScanAndPublish(ISimulationView view) { }

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is not EntityLinkTraversal d || Owns(repo, entity)) return;
            if (d.Active != 0) repo.SetComponent(entity, FromSample(in d, ((ISimulationView)repo).Time, VehicleOf(in d, repo)));
            else if (repo.HasComponent<LinkTraversal>(entity)) repo.RemoveComponent<LinkTraversal>(entity);
        }

        public void Dispose(int networkEntityId) { }

        private static bool Owns(EntityRepository repo, Entity entity)
            => AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0));
    }
}
