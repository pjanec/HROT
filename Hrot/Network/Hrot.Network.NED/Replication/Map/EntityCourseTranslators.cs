using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐⭐ <c>CE-3526</c> (marksmanship §25.1 BR-9a) — publishes a course controller's AUTHORED <see cref="CourseDefinition"/> from the node that CREATED it (the brain: it loaded the course
    /// macro) to the muscle, whose <c>CourseSystem</c> runs the course. The creator's authority (no ownership-group entry — the <c>dtTargetSchedule</c> shape). The record is immutable, so it is
    /// sent when first seen and again only if it is REPLACED (a different instance): ⭐ 0 B while nothing changed (a reference compare per controller, no sample built).
    /// </summary>
    public sealed class EntityCourseDefinitionEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityCourseDefinition> _instances;
        private readonly Dictionary<int, CourseDefinition> _sent = new();

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityCourseDefinition>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtCourseDefinition;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityCourseDefinitionEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityCourseDefinition>(participant) : null, static key => new EntityCourseDefinition { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            BeginFrame(view);
            ScanState(view, offFrame: false);
        }

        private EntityRepository? _queryWorld;
        private EntityQuery? _query;
        private EntityQuery QueryOf(ISimulationView view)
        {
            if (view is EntityRepository repo)
            {
                if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<CourseProgress>().DefaultRoutePublishable().Build(); }
                return _query;
            }
            return view.Query().With<CourseProgress>().DefaultRoutePublishable().Build();
        }

        public void BeginFrame(ISimulationView view)
        {
            if (_instances.OnFrame(view)) _sent.Clear();   // a wiped world: every instance this writer published is deleted (CE-4007, 8.3) — so is what it remembers
        }

        /// <summary>The scan: reads only <paramref name="view"/> and writes nothing to it (it may run on the off-frame replica). 0 B when nothing changed.</summary>
        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && (!r.IsComponentTypeRegistered<CourseProgress>() || !r.TryGetTable(typeof(CourseDefinition), out _))) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in QueryOf(view))
            {
                if (!view.HasAuthority(e, packedKey) || !view.HasManagedComponent<CourseDefinition>(e)) continue;
                if (view.GetManagedComponentRO<CourseDefinition>(e) is not { } def) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                if (_sent.TryGetValue(netId, out var was) && ReferenceEquals(was, def)) continue;
                _instances.Write(netId, ToSample(netId, def));
                _sent[netId] = def;
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam): each row's target as its network id.</summary>
        internal static EntityCourseDefinition ToSample(int netId, CourseDefinition def)
        {
            var rows = new List<DdsCourseRow>(def.Rows.Count);
            foreach (var row in def.Rows)
                rows.Add(new DdsCourseRow { TargetNet = row.Target.Ref.NetworkId, Start = row.Start, Up = row.Up, FallsWhenHit = row.FallsWhenHit ? (byte)1 : (byte)0, Group = row.Group });
            return new EntityCourseDefinition { EntityId = netId, Shuffle = def.Shuffle ? (byte)1 : (byte)0, Seed = def.Seed, Rows = rows };
        }

        public void Dispose(int networkEntityId) { _instances.Dispose(networkEntityId); _sent.Remove(networkEntityId); }
        public void ReleaseInstance(int networkEntityId, long instanceId) { _instances.Release(networkEntityId); _sent.Remove(networkEntityId); }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3526</c> (marksmanship §25.1 BR-9b) — publishes where a course stands (<see cref="CourseProgress"/>, every field) from the node owning its <c>dtCourseProgress</c> (the Muscle:
    /// <c>CourseSystem</c> runs there), on change — the brain's course trigger and its checks read <c>Done</c>. The <c>dtTargetMechanism</c> shape. ⭐ 0 B when nothing changed.
    /// </summary>
    public sealed class EntityCourseProgressEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityCourseProgress> _instances;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityCourseProgress>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtCourseProgress;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityCourseProgressEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityCourseProgress>(participant) : null, static key => new EntityCourseProgress { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            BeginFrame(view);
            ScanState(view, offFrame: false);
        }

        private EntityRepository? _queryWorld;
        private EntityQuery? _query;
        private EntityQuery QueryOf(ISimulationView view)
        {
            if (view is EntityRepository repo)
            {
                if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<CourseProgress>().DefaultRoutePublishable().Build(); }
                return _query;
            }
            return view.Query().With<CourseProgress>().DefaultRoutePublishable().Build();
        }

        public void BeginFrame(ISimulationView view) => _instances.OnFrame(view);

        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<CourseProgress>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in QueryOf(view))
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<CourseProgress>(e));
                if (_instances.Unchanged(netId, sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam): the 64-slot order and states packed eight bytes per <c>ulong</c>, low byte first.</summary>
        internal static EntityCourseProgress ToSample(int netId, in CourseProgress p)
        {
            var d = new EntityCourseProgress { EntityId = netId, Built = p.Built, Done = p.Done, Rows = p.Rows, ActiveSlot = p.ActiveSlot, NextSlot = p.NextSlot, Origin = p.Origin, NextRise = p.NextRise };
            d.Order0 = Pack(p.Order, 0); d.Order1 = Pack(p.Order, 1); d.Order2 = Pack(p.Order, 2); d.Order3 = Pack(p.Order, 3);
            d.Order4 = Pack(p.Order, 4); d.Order5 = Pack(p.Order, 5); d.Order6 = Pack(p.Order, 6); d.Order7 = Pack(p.Order, 7);
            d.State0 = Pack(p.State, 0); d.State1 = Pack(p.State, 1); d.State2 = Pack(p.State, 2); d.State3 = Pack(p.State, 3);
            d.State4 = Pack(p.State, 4); d.State5 = Pack(p.State, 5); d.State6 = Pack(p.State, 6); d.State7 = Pack(p.State, 7);
            return d;
        }

        private static ulong Pack(in CourseOrder a, int word) { ulong v = 0; for (int i = 0; i < 8; i++) v |= (ulong)a[word * 8 + i] << (8 * i); return v; }
        private static ulong Pack(in CourseRowStates a, int word) { ulong v = 0; for (int i = 0; i < 8; i++) v |= (ulong)a[word * 8 + i] << (8 * i); return v; }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐⭐ <c>CE-3526</c> (BR-9a) — the muscle ADDS a course controller's <see cref="CourseDefinition"/> (the targets resolved by their network ids) and an EMPTY <see cref="CourseProgress"/>,
    /// ONCE; a controller that already has a definition keeps it (the muscle owns the running course; on one node the creator's own world already has both). A sample for a controller not
    /// built yet WAITS (a TransientLocal sample is delivered once) and is applied when it appears — never dropped.
    /// </summary>
    public sealed class EntityCourseDefinitionIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtCourseDefinition;
        private readonly DdsReader<EntityCourseDefinition>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly Dictionary<int, EntityCourseDefinition> _pending = new();
        private readonly List<int> _applied = new();

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityCourseDefinition>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long PendingCount => _pending.Count;
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityCourseDefinitionIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityCourseDefinition>(participant) : null;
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

        /// <summary>Applies one sample (the test seam); false while the controller is not built yet.</summary>
        internal bool Apply(in EntityCourseDefinition d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var e) || !view.IsAlive(e)) return false;
            if (view is not EntityRepository repo) return false;
            if (repo.TryGetTable(typeof(CourseDefinition), out _) && repo.HasManagedComponent<CourseDefinition>(e)) return true;   // the creator's own world, or already added: never overwritten
            var rows = new List<CourseRow>(d.Rows?.Count ?? 0);
            if (d.Rows is not null)
                foreach (var r in d.Rows)
                    rows.Add(new CourseRow { Target = new EntityLink(new EntityRef(r.TargetNet)), Start = r.Start, Up = r.Up, FallsWhenHit = r.FallsWhenHit != 0, Group = r.Group });
            // ⭐ the definition WITH its final value (an immutable record, set once — the parallel rule) and the progress the course macro authors empty
            repo.RegisterManagedComponent<CourseDefinition>();
            cmd.SetManagedComponent(e, new CourseDefinition { Rows = rows, Shuffle = d.Shuffle != 0, Seed = d.Seed });
            if (!view.HasComponent<CourseProgress>(e)) cmd.AddComponent(e, new CourseProgress());
            return true;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { _pending.Remove(networkEntityId); }
    }

    /// <summary>⭐⭐ <c>CE-3526</c> (BR-9b) — applies where a course stands on this node (the brain's COPY): every field, unpacked; the recorded owner (the Muscle) never takes its own sample
    /// back; an unknown controller is dropped (the progress is re-sent on its next change, and TransientLocal gives a late joiner the current one).</summary>
    public sealed class EntityCourseProgressIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtCourseProgress;
        private readonly DdsReader<EntityCourseProgress>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityCourseProgress>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityCourseProgressIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityCourseProgress>(participant) : null;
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

        /// <summary>Applies one sample (the test seam).</summary>
        internal void Apply(in EntityCourseProgress d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo && AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            var p = new CourseProgress { Built = d.Built, Done = d.Done, Rows = d.Rows, ActiveSlot = d.ActiveSlot, NextSlot = d.NextSlot, Origin = d.Origin, NextRise = d.NextRise };
            Unpack(ref p.Order, 0, d.Order0); Unpack(ref p.Order, 1, d.Order1); Unpack(ref p.Order, 2, d.Order2); Unpack(ref p.Order, 3, d.Order3);
            Unpack(ref p.Order, 4, d.Order4); Unpack(ref p.Order, 5, d.Order5); Unpack(ref p.Order, 6, d.Order6); Unpack(ref p.Order, 7, d.Order7);
            Unpack(ref p.State, 0, d.State0); Unpack(ref p.State, 1, d.State1); Unpack(ref p.State, 2, d.State2); Unpack(ref p.State, 3, d.State3);
            Unpack(ref p.State, 4, d.State4); Unpack(ref p.State, 5, d.State5); Unpack(ref p.State, 6, d.State6); Unpack(ref p.State, 7, d.State7);
            cmd.AddComponent(e, p);
        }

        private static void Unpack(ref CourseOrder a, int word, ulong v) { for (int i = 0; i < 8; i++) a[word * 8 + i] = (byte)(v >> (8 * i)); }
        private static void Unpack(ref CourseRowStates a, int word, ulong v) { for (int i = 0; i < 8; i++) a[word * 8 + i] = (byte)(v >> (8 * i)); }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
