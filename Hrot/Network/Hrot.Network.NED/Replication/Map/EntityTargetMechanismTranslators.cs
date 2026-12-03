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


        // ⭐ CE-3525 — the query is built ONCE per world (never per scan: a build allocates and walks the candidate index on the live world's egress path)
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;
        private EntityQuery QueryOf(ISimulationView view)
        {
            if (view is EntityRepository repo)
            {
                if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<TargetMechanism>().DefaultRoutePublishable().Build(); }
                return _query;
            }
            return view.Query().With<TargetMechanism>().DefaultRoutePublishable().Build();
        }
        public void BeginFrame(ISimulationView view) => _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted (CE-4007, 8.3)

        /// <summary>The state scan: reads only <paramref name="view"/>'s components and writes nothing to it, so it may run on the off-frame replica. 0 B when nothing changed.</summary>
        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<TargetMechanism>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in QueryOf(view))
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
        {
            var d = new EntityTargetMechanism { EntityId = netId, Up = m.Up, DownReason = m.DownReason, Armed = m.Armed, Exposure = m.Exposure, UpSince = m.UpSince, Origin = m.Origin, Kind = m.Kind, FallsWhenHit = m.FallsWhenHit, Count = m.Count };
            d.Rise0 = m.Rise[0]; d.Rise1 = m.Rise[1]; d.Rise2 = m.Rise[2]; d.Rise3 = m.Rise[3]; d.Rise4 = m.Rise[4]; d.Rise5 = m.Rise[5]; d.Rise6 = m.Rise[6]; d.Rise7 = m.Rise[7];
            d.Hold0 = m.Hold[0]; d.Hold1 = m.Hold[1]; d.Hold2 = m.Hold[2]; d.Hold3 = m.Hold[3]; d.Hold4 = m.Hold[4]; d.Hold5 = m.Hold[5]; d.Hold6 = m.Hold[6]; d.Hold7 = m.Hold[7];
            return d;
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐ <c>CE-3525</c> (marksmanship §25 BR-6 CORRECTION) — publishes a pop-up target's AUTHORED schedule (Kind, FallsWhenHit, Count, Rise, Hold) from the node that CREATED the entity (the brain: it loaded the
    /// scenario) to the muscle, on change. The authority check is the creator's — no ownership-group entry, like <c>dtEntityInfo</c>'s creator group. The muscle ADDS the mechanism once and owns it from then on.
    /// </summary>
    public sealed class EntityTargetScheduleEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityTargetSchedule> _instances;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTargetSchedule>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtTargetSchedule;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityTargetScheduleEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityTargetSchedule>(participant) : null, static key => new EntityTargetSchedule { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            BeginFrame(view);
            ScanState(view, offFrame: false);
        }


        // ⭐ CE-3525 — the query is built ONCE per world (never per scan: a build allocates and walks the candidate index on the live world's egress path)
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;
        private EntityQuery QueryOf(ISimulationView view)
        {
            if (view is EntityRepository repo)
            {
                if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<TargetMechanism>().DefaultRoutePublishable().Build(); }
                return _query;
            }
            return view.Query().With<TargetMechanism>().DefaultRoutePublishable().Build();
        }
        public void BeginFrame(ISimulationView view) => _instances.OnFrame(view);

        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<TargetMechanism>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in QueryOf(view))
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<TargetMechanism>(e));
                if (_instances.Unchanged(netId, sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        internal static EntityTargetSchedule ToSample(int netId, in TargetMechanism m)
        {
            var d = new EntityTargetSchedule { EntityId = netId, Kind = m.Kind, FallsWhenHit = m.FallsWhenHit, Count = m.Count };
            d.Rise0 = m.Rise[0]; d.Rise1 = m.Rise[1]; d.Rise2 = m.Rise[2]; d.Rise3 = m.Rise[3]; d.Rise4 = m.Rise[4]; d.Rise5 = m.Rise[5]; d.Rise6 = m.Rise[6]; d.Rise7 = m.Rise[7];
            d.Hold0 = m.Hold[0]; d.Hold1 = m.Hold[1]; d.Hold2 = m.Hold[2]; d.Hold3 = m.Hold[3]; d.Hold4 = m.Hold[4]; d.Hold5 = m.Hold[5]; d.Hold6 = m.Hold[6]; d.Hold7 = m.Hold[7];
            return d;
        }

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
            // ⭐ CE-3525 — the muscle owns the running mechanism, the course writes its schedule there: the brain takes the schedule fields too
            m.Kind = d.Kind; m.FallsWhenHit = d.FallsWhenHit; m.Count = d.Count;
            m.Rise[0] = d.Rise0; m.Rise[1] = d.Rise1; m.Rise[2] = d.Rise2; m.Rise[3] = d.Rise3; m.Rise[4] = d.Rise4; m.Rise[5] = d.Rise5; m.Rise[6] = d.Rise6; m.Rise[7] = d.Rise7;
            m.Hold[0] = d.Hold0; m.Hold[1] = d.Hold1; m.Hold[2] = d.Hold2; m.Hold[3] = d.Hold3; m.Hold[4] = d.Hold4; m.Hold[5] = d.Hold5; m.Hold[6] = d.Hold6; m.Hold[7] = d.Hold7;
            cmd.AddComponent(e, m);
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>
    /// ⭐ <c>CE-3525</c> (BR-6 CORRECTION) — the muscle ADDS a pop-up target's <see cref="TargetMechanism"/> from the brain's authored schedule, ONCE, with <c>Up 0</c>; a target that already has one keeps it (the muscle
    /// owns the running state). A sample for an entity not built yet WAITS (a TransientLocal sample is delivered once) and is applied when the entity appears — never dropped.
    /// </summary>
    public sealed class EntityTargetScheduleIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtTargetSchedule;
        private readonly DdsReader<EntityTargetSchedule>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly Dictionary<int, EntityTargetSchedule> _pending = new();

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTargetSchedule>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long PendingCount => _pending.Count;
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityTargetScheduleIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityTargetSchedule>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
        }

        public int DiscardIngress() { _pending.Clear(); return _reader.DiscardAll(); }

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_reader is not null)
            {
                using var loan = _reader.Take();
                foreach (var sample in loan)
                {
                    if (!sample.IsValid || sample.Info.InstanceState != DdsInstanceState.Alive) continue;
                    ReceivedSampleCount++;
                    _pending[sample.Data.EntityId] = sample.Data;
                }
            }
            if (_pending.Count == 0) return;
            _applied.Clear();
            foreach (var (id, d) in _pending) if (Apply(in d, cmd, view)) _applied.Add(id);
            foreach (var id in _applied) _pending.Remove(id);
        }

        private readonly List<int> _applied = new();

        /// <summary>Applies one sample (the test seam); false while the entity is not built yet.</summary>
        internal bool Apply(in EntityTargetSchedule d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var e) || !view.IsAlive(e)) return false;
            if (view.HasComponent<TargetMechanism>(e)) return true;   // the muscle owns the running mechanism: never overwritten by the authored one
            var m = new TargetMechanism { Kind = d.Kind, FallsWhenHit = d.FallsWhenHit, Count = d.Count };
            m.Rise[0] = d.Rise0; m.Rise[1] = d.Rise1; m.Rise[2] = d.Rise2; m.Rise[3] = d.Rise3; m.Rise[4] = d.Rise4; m.Rise[5] = d.Rise5; m.Rise[6] = d.Rise6; m.Rise[7] = d.Rise7;
            m.Hold[0] = d.Hold0; m.Hold[1] = d.Hold1; m.Hold[2] = d.Hold2; m.Hold[3] = d.Hold3; m.Hold[4] = d.Hold4; m.Hold[5] = d.Hold5; m.Hold[6] = d.Hold6; m.Hold[7] = d.Hold7;
            cmd.AddComponent(e, m);
            return true;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { _pending.Remove(networkEntityId); }
    }
}
