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
            var d = new EntityTargetMechanism { EntityId = netId, Up = m.Up, DownReason = m.DownReason, Armed = m.Armed, Exposure = m.Exposure, UpSince = m.UpSince, Origin = m.Origin, Kind = m.Kind, FallsWhenHit = m.FallsWhenHit, Count = m.Count, DownAt = m.DownAt };
            d.Rise0 = m.Rise[0]; d.Rise1 = m.Rise[1]; d.Rise2 = m.Rise[2]; d.Rise3 = m.Rise[3]; d.Rise4 = m.Rise[4]; d.Rise5 = m.Rise[5]; d.Rise6 = m.Rise[6]; d.Rise7 = m.Rise[7];
            d.Hold0 = m.Hold[0]; d.Hold1 = m.Hold[1]; d.Hold2 = m.Hold[2]; d.Hold3 = m.Hold[3]; d.Hold4 = m.Hold[4]; d.Hold5 = m.Hold[5]; d.Hold6 = m.Hold[6]; d.Hold7 = m.Hold[7];
            return d;
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐ <c>CE-3525</c> (marksmanship §25 BR-6 CORRECTION) — publishes a pop-up target's PLAN (Kind, FallsWhenHit, Count, Rise, Hold and — ⭐ CE-3533, §26 D-4 — Origin once armed: the brain's course writes each exposure there) from the node that CREATED the entity (the brain: it loaded the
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
            var d = new EntityTargetSchedule { EntityId = netId, Kind = m.Kind, FallsWhenHit = m.FallsWhenHit, Count = m.Count, Origin = m.Armed != 0 ? m.Origin : 0d };   // ⭐ CE-3533 D-4 — a course's exposure carries its origin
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
            bool has = view.HasComponent<TargetMechanism>(e);
            var m = has ? view.GetComponentRO<TargetMechanism>(e) : new TargetMechanism { Kind = TargetMechanism.PopUp };
            // ⭐⭐ CE-3533 (§26 D-4) — the node holding the PLAN (the creator: the brain, whose course writes each exposure) keeps it — Kind, FallsWhenHit, Count, Rise, Hold, Armed, Origin — and
            //   takes only the running state. ⛔ Taking the plan back would undo the course's write and dtTargetSchedule would ping-pong. A state sample for an OLDER plan (its origin is not
            //   the origin this node's plan set) is dropped: it would close the course's new row on the previous row's fall.
            if (has && view.HasAuthority(e, OwnershipExtensions.PackKey((long)EDescriptorType.dtTargetSchedule, 0)))
            {
                if (m.Armed != 0 && m.Origin != 0d && d.Origin != m.Origin) { DroppedSampleCount++; return; }
                m.Up = d.Up; m.DownReason = d.DownReason; m.Exposure = d.Exposure; m.UpSince = d.UpSince; m.DownAt = d.DownAt;
                cmd.AddComponent(e, m);
                return;
            }
            m.Up = d.Up; m.DownReason = d.DownReason; m.Armed = d.Armed; m.Exposure = d.Exposure; m.UpSince = d.UpSince; m.Origin = d.Origin; m.DownAt = d.DownAt;
            // ⭐ CE-3525 — a node without the plan (a player, an IG) takes the schedule fields too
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
    /// ⭐ <c>CE-3525</c> (BR-6 CORRECTION) — the muscle ADDS a pop-up target's <see cref="TargetMechanism"/> from the brain's plan, with <c>Up 0</c>, and owns the running state from then on. ⭐⭐ <c>CE-3533</c>
    /// (§26 D-4) — a CHANGED plan (it differs from the last plan applied here: the brain's course started an exposure) RESTARTS the mechanism on it: Exposure 0, Up 0, no reason; an Origin
    /// arms it at that time, none lets the muscle arm it at its own first tick. The same plan received again changes nothing. A sample for an entity not built yet WAITS (a TransientLocal sample is delivered once) and is applied when the entity appears — never dropped.
    /// </summary>
    public sealed class EntityTargetScheduleIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtTargetSchedule;
        private readonly DdsReader<EntityTargetSchedule>? _reader;
        private readonly NetworkEntityMap _entityMap;
        [Fdp.Core.ProtocolCache("samples waiting for their entity, forgotten at a world replacement")]
        private readonly Dictionary<int, EntityTargetSchedule> _pending = new();
        [Fdp.Core.ProtocolCache("the plan applied per network id, forgotten at a world replacement (ids are reused)")]
        private readonly Dictionary<int, EntityTargetSchedule> _appliedPlans = new();   // the last plan applied per target: a changed plan restarts the mechanism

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

        public int DiscardIngress() { _pending.Clear(); _appliedPlans.Clear(); return _reader.DiscardAll(); }

        private int _epoch;

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            // ⭐ CE-3803 — a replaced world reuses network ids: the last world's waiting and applied plans are not this one's
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _epoch)) { _pending.Clear(); _appliedPlans.Clear(); }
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

        [Fdp.Core.FrameScratch("cleared before each apply pass")]
        private readonly List<int> _applied = new();

        /// <summary>Applies one sample (the test seam); false while the entity is not built yet.</summary>
        internal bool Apply(in EntityTargetSchedule d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var e) || !view.IsAlive(e)) return false;
            // ⭐⭐ CE-3533 (§26 D-4) — the node that HOLDS the plan (the brain whose course wrote it) gets its own sample back from the bus: applying it would RESTART its own copy
            //   (Up 0, Exposure 0) and wipe the running state the muscle sent on 250 — so the brain never saw its target up (measured: every fire found the face lowered). Its own plan is skipped.
            if (view is EntityRepository owner && AuthorityExtensions.IsRecordedOwner(owner, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return true;
            bool has = view.HasComponent<TargetMechanism>(e);
            if (has && _appliedPlans.TryGetValue(d.EntityId, out var last) && SamePlan(in last, in d)) return true;   // the plan it runs: the running state is the muscle's
            if (has && !_appliedPlans.ContainsKey(d.EntityId) && d.Origin == 0d) { _appliedPlans[d.EntityId] = d; return true; }   // a mechanism it already holds (loaded with the scenario) and an un-started plan: kept
            _appliedPlans[d.EntityId] = d;
            var m = new TargetMechanism { Kind = d.Kind, FallsWhenHit = d.FallsWhenHit, Count = d.Count };
            if (d.Origin != 0d) { m.Armed = 1; m.Origin = d.Origin; }
            m.Rise[0] = d.Rise0; m.Rise[1] = d.Rise1; m.Rise[2] = d.Rise2; m.Rise[3] = d.Rise3; m.Rise[4] = d.Rise4; m.Rise[5] = d.Rise5; m.Rise[6] = d.Rise6; m.Rise[7] = d.Rise7;
            m.Hold[0] = d.Hold0; m.Hold[1] = d.Hold1; m.Hold[2] = d.Hold2; m.Hold[3] = d.Hold3; m.Hold[4] = d.Hold4; m.Hold[5] = d.Hold5; m.Hold[6] = d.Hold6; m.Hold[7] = d.Hold7;
            cmd.AddComponent(e, m);
            return true;
        }

        /// <summary>Two plans are the same exposure schedule (every field but the key).</summary>
        internal static bool SamePlan(in EntityTargetSchedule a, in EntityTargetSchedule b)
            => a.Kind == b.Kind && a.FallsWhenHit == b.FallsWhenHit && a.Count == b.Count && a.Origin == b.Origin
               && a.Rise0 == b.Rise0 && a.Rise1 == b.Rise1 && a.Rise2 == b.Rise2 && a.Rise3 == b.Rise3 && a.Rise4 == b.Rise4 && a.Rise5 == b.Rise5 && a.Rise6 == b.Rise6 && a.Rise7 == b.Rise7
               && a.Hold0 == b.Hold0 && a.Hold1 == b.Hold1 && a.Hold2 == b.Hold2 && a.Hold3 == b.Hold3 && a.Hold4 == b.Hold4 && a.Hold5 == b.Hold5 && a.Hold6 == b.Hold6 && a.Hold7 == b.Hold7;

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { _pending.Remove(networkEntityId); _appliedPlans.Remove(networkEntityId); }
    }
}
