using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ <c>CE-13010</c> (MF-1 B-3, FP-3; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — publishes a man's <see cref="FightingPositionOccupant"/> from the node
    /// owning its <c>dtFightingPosition</c> (the Muscle, where the terrain is), on change; when he leaves the hole, ONE "over" sample (Kind 0) — the <c>dtDescent</c> shape.
    /// </summary>
    public sealed class EntityFightingPositionEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityFightingPosition> _instances;
        [Fdp.Core.WorldDerived("scratch cleared at top of each scan")]
        private readonly HashSet<int> _seen = new();
        [Fdp.Core.WorldDerived("scratch cleared and refilled each scan")]
        private readonly List<int> _gone = new();

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.FightingPositionOccupant };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityFightingPosition>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtFightingPosition;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityFightingPositionEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityFightingPosition>(participant) : null, static key => new EntityFightingPosition { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted (CE-4007, §8.3)
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<FightingPositionOccupant>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            _seen.Clear();
            foreach (var man in view.Query().With<FightingPositionOccupant>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(man, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(man).Value;
                _seen.Add(netId);
                var sample = ToSample(netId, view.GetComponentRO<FightingPositionOccupant>(man));
                if (_instances.Unchanged(netId, sample)) continue;
                Send(netId, sample);
            }
            // he left the hole here: one "over" sample, then forgotten
            _gone.Clear();
            foreach (long key in _instances.Keys)
                if (_instances.TryGetLast(key, out var prev) && !_seen.Contains((int)key) && prev.Kind != 0) _gone.Add((int)key);
            foreach (var netId in _gone) Send(netId, new EntityFightingPosition { EntityId = netId });
        }

        private void Send(int netId, in EntityFightingPosition sample)
        {
            _instances.Write(netId, sample);
            SentSampleCount++;
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityFightingPosition ToSample(int netId, in FightingPositionOccupant o)
            => new() { EntityId = netId, AtX = o.At.X, AtY = o.At.Y, AtZ = o.At.Z, LipX = o.LipFacing.X, LipY = o.LipFacing.Y, Depth = o.Depth, Kind = (byte)o.Kind };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);   // ⭐ CE-4007 — the delete goes on the wire

        /// <summary>⭐ CE-4079 ② — the grantee confirmed (F7): let go of the instance WITHOUT disposing it, and forget the cache so a reclaim republishes.</summary>
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-13010</c> (MF-1 B-3; R-4405) — applies a man's published <see cref="FightingPositionOccupant"/> on this node (Kind 0 removes it): the brain on CGF reads it,
    /// never the terrain. An unknown unit is dropped; the recorded owner never takes its own sample back.</summary>
    public sealed class EntityFightingPositionIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtFightingPosition;
        private readonly DdsReader<EntityFightingPosition>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityFightingPosition>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityFightingPositionIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityFightingPosition>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
        }

        /// <inheritdoc />
        public int DiscardIngress() => _reader.DiscardAll();   // ⭐ CE-3329 W5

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
        internal void Apply(in EntityFightingPosition s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var man) || !view.IsAlive(man)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo && AuthorityExtensions.IsRecordedOwner(repo, man, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            if (s.Kind == 0)
            {
                if (view.HasComponent<FightingPositionOccupant>(man)) cmd.RemoveComponent<FightingPositionOccupant>(man);
                return;
            }
            cmd.AddComponent(man, FromSample(in s));
        }

        /// <summary>The component a sample carries (the test seam).</summary>
        internal static FightingPositionOccupant FromSample(in EntityFightingPosition s)
            => new() { At = new Vector3(s.AtX, s.AtY, s.AtZ), LipFacing = new Vector2(s.LipX, s.LipY), Depth = s.Depth, Kind = (FightingPositionKind)s.Kind };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
