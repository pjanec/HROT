using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.NED.Descriptors;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ CE-3538 (docs/designs/devices/DESIGN_Simulated_Devices.md §3.8 LS-14, R7-8) — publishes a device's <see cref="LaserPointing"/> from the node owning its
    /// <c>dtLaserPointing</c> (the Brain group: the device's own logic writes it), keyed by the device's network id, on change. The muscle traces the beam from it
    /// (<see cref="LaserSpotSystem"/>). The <c>EntityFireControlEgressTranslator</c> shape. A ghost with no authority record never echoes it back.
    /// </summary>
    public sealed class EntityLaserPointingEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityLaserPointing> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.LaserPointing };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLaserPointing>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtLaserPointing;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityLaserPointingEgressTranslator(DdsParticipant? participant)
            : this(participant is not null ? new DdsWriterAdapter<EntityLaserPointing>(participant) : null) { }

        /// <summary>The test seam: a capturing writer instead of a live participant.</summary>
        internal EntityLaserPointingEgressTranslator(IDdsWriter<EntityLaserPointing>? writer)
            => _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), static key => new EntityLaserPointing { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<LaserPointing>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<LaserPointing>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<LaserPointing>(e));
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityLaserPointing ToSample(int netId, in LaserPointing c) => new()
        {
            EntityId = netId, On = c.On, Band = c.Band, Power = c.Power, DirX = c.Direction.X, DirY = c.Direction.Y, DirZ = c.Direction.Z, Seq = c.Seq, Code = c.Code,
        };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐ CE-3538 (D-48, R7-8) — publishes a device's <see cref="DevicePose"/> (where it points relative to its mount: its operator's look) from the node owning its
    /// <c>dtDevicePose</c> (the Brain group), keyed by the device's network id, on change. The muscle's beam leaves along it (<see cref="DevicePoses.TryWorld"/>).
    /// </summary>
    public sealed class EntityDevicePoseEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityDevicePose> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.DevicePose };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityDevicePose>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtDevicePose;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityDevicePoseEgressTranslator(DdsParticipant? participant)
            : this(participant is not null ? new DdsWriterAdapter<EntityDevicePose>(participant) : null) { }

        internal EntityDevicePoseEgressTranslator(IDdsWriter<EntityDevicePose>? writer)
            => _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), static key => new EntityDevicePose { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<DevicePose>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<DevicePose>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<DevicePose>(e));
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        internal static EntityDevicePose ToSample(int netId, in DevicePose c) => new()
        {
            EntityId = netId, OrientX = c.Orientation.X, OrientY = c.Orientation.Y, OrientZ = c.Orientation.Z, OrientW = c.Orientation.W,
            OffsetX = c.Offset.X, OffsetY = c.Offset.Y, OffsetZ = c.Offset.Z, FovDegrees = c.FovDegrees,
        };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐ CE-3538 (LS-14, R7-8) — publishes a device's <see cref="LaserSpot"/> from the node owning its <c>dtLaserSpot</c> (the Muscle group, applied to a device by its
    /// descriptor: <see cref="LaserSpotSystem"/> runs where the bodies are), keyed by the device's network id, on change. Each point's body goes as its network id
    /// (0 on terrain, or a body unknown here); the device's brain reads its range.
    /// </summary>
    public sealed class EntityLaserSpotEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityLaserSpot> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.LaserSpot };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLaserSpot>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtLaserSpot;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityLaserSpotEgressTranslator(DdsParticipant? participant)
            : this(participant is not null ? new DdsWriterAdapter<EntityLaserSpot>(participant) : null) { }

        internal EntityLaserSpotEgressTranslator(IDdsWriter<EntityLaserSpot>? writer)
            => _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), static key => new EntityLaserSpot { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<LaserSpot>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<LaserSpot>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                ref readonly var c = ref view.GetComponentRO<LaserSpot>(e);
                var sample = ToSample(netId, in c, view);
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        private static int NetIdOf(ISimulationView view, Entity hit)
            => !hit.IsNull && view.IsAlive(hit) && view.HasComponent<NetworkIdentity>(hit) ? view.GetComponentRO<NetworkIdentity>(hit).Value : 0;

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityLaserSpot ToSample(int netId, in LaserSpot c, ISimulationView view)
        {
            var s = new EntityLaserSpot { EntityId = netId, Count = c.Count, Preview = c.Preview, PointingSeq = c.PointingSeq };
            int n = Math.Min((int)c.Count, LaserSpotPoints.Count);
            if (n > 0) { var p = c.Points[0]; s.P0X = p.Point.X; s.P0Y = p.Point.Y; s.P0Z = p.Point.Z; s.P0Range = p.Range; s.P0Strength = p.Strength; s.P0HitNetId = NetIdOf(view, p.Hit); s.P0Part = p.Part; }
            if (n > 1) { var p = c.Points[1]; s.P1X = p.Point.X; s.P1Y = p.Point.Y; s.P1Z = p.Point.Z; s.P1Range = p.Range; s.P1Strength = p.Strength; s.P1HitNetId = NetIdOf(view, p.Hit); s.P1Part = p.Part; }
            if (n > 2) { var p = c.Points[2]; s.P2X = p.Point.X; s.P2Y = p.Point.Y; s.P2Z = p.Point.Z; s.P2Range = p.Range; s.P2Strength = p.Strength; s.P2HitNetId = NetIdOf(view, p.Hit); s.P2Part = p.Part; }
            if (n > 3) { var p = c.Points[3]; s.P3X = p.Point.X; s.P3Y = p.Point.Y; s.P3Z = p.Point.Z; s.P3Range = p.Range; s.P3Strength = p.Strength; s.P3HitNetId = NetIdOf(view, p.Hit); s.P3Part = p.Part; }
            return s;
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ CE-3538 — applies a published <see cref="LaserPointing"/> to this node's copy of the device (the muscle traces it). The recorded owner never takes its own sample back;
    /// an unknown entity is dropped (the owner resends the WHOLE component on its next change); the component is added when the copy has none yet.
    /// </summary>
    public sealed class EntityLaserPointingIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLaserPointing;
        private readonly DdsReader<EntityLaserPointing>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLaserPointing>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityLaserPointingIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityLaserPointing>(participant) : null;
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
        internal void Apply(in EntityLaserPointing s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<LaserPointing>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            }
            cmd.AddComponent(e, FromSample(in s));
        }

        internal static LaserPointing FromSample(in EntityLaserPointing s) => new()
        {
            On = s.On, Band = s.Band, Power = s.Power, Direction = new Vector3(s.DirX, s.DirY, s.DirZ), Seq = s.Seq, Code = s.Code,
        };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>⭐ CE-3538 — applies a published <see cref="DevicePose"/> to this node's copy of the device (the muscle's beam leaves along it).</summary>
    public sealed class EntityDevicePoseIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtDevicePose;
        private readonly DdsReader<EntityDevicePose>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityDevicePose>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityDevicePoseIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityDevicePose>(participant) : null;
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

        internal void Apply(in EntityDevicePose s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<DevicePose>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            }
            cmd.AddComponent(e, FromSample(in s));
        }

        internal static DevicePose FromSample(in EntityDevicePose s) => new()
        {
            Orientation = new Quaternion(s.OrientX, s.OrientY, s.OrientZ, s.OrientW), Offset = new Vector3(s.OffsetX, s.OffsetY, s.OffsetZ), FovDegrees = s.FovDegrees,
        };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>
    /// ⭐ CE-3538 — applies a published <see cref="LaserSpot"/> to this node's copy of the device (its brain reads the range answering its request seq). Each point's body
    /// is resolved to this node's handle when known here, else null.
    /// </summary>
    public sealed class EntityLaserSpotIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLaserSpot;
        private readonly DdsReader<EntityLaserSpot>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLaserSpot>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityLaserSpotIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityLaserSpot>(participant) : null;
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

        internal void Apply(in EntityLaserSpot s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<LaserSpot>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            }
            cmd.AddComponent(e, FromSample(in s, view));
        }

        private Entity HitOf(int netId, ISimulationView view)
            => netId != 0 && _entityMap.TryGetEntity(netId, out var h) && view.IsAlive(h) ? h : Entity.Null;

        internal LaserSpot FromSample(in EntityLaserSpot s, ISimulationView view)
        {
            var c = new LaserSpot { Count = s.Count, Preview = s.Preview, PointingSeq = s.PointingSeq };
            int n = Math.Min((int)s.Count, LaserSpotPoints.Count);
            if (n > 0) c.Points[0] = new LaserSpotPoint { Point = new Vector3(s.P0X, s.P0Y, s.P0Z), Range = s.P0Range, Strength = s.P0Strength, Hit = HitOf(s.P0HitNetId, view), Part = s.P0Part };
            if (n > 1) c.Points[1] = new LaserSpotPoint { Point = new Vector3(s.P1X, s.P1Y, s.P1Z), Range = s.P1Range, Strength = s.P1Strength, Hit = HitOf(s.P1HitNetId, view), Part = s.P1Part };
            if (n > 2) c.Points[2] = new LaserSpotPoint { Point = new Vector3(s.P2X, s.P2Y, s.P2Z), Range = s.P2Range, Strength = s.P2Strength, Hit = HitOf(s.P2HitNetId, view), Part = s.P2Part };
            if (n > 3) c.Points[3] = new LaserSpotPoint { Point = new Vector3(s.P3X, s.P3Y, s.P3Z), Range = s.P3Range, Strength = s.P3Strength, Hit = HitOf(s.P3HitNetId, view), Part = s.P3Part };
            return c;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
