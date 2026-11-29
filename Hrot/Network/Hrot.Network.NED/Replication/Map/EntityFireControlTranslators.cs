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
    /// SD-S4b (docs/designs/devices/DESIGN_Simulated_Devices.md sec 3.13b D-82 / D-88 / D-96; the cluster-correct fire-control path) - publishes a fire-control device's <see cref="FireControl"/> from the node
    /// owning its <c>dtFireControl</c> (the Brain group: the device's own brain writes it) keyed by the device's network id, on change. The node that flies the round (the muscle) applies it and reads the guide line /
    /// the stick from it. A ghost with no authority record never echoes it back.
    /// </summary>
    public sealed class EntityFireControlEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityFireControl> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.FireControl };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityFireControl>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtFireControl;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityFireControlEgressTranslator(DdsParticipant? participant)
            : this(participant is not null ? new DdsWriterAdapter<EntityFireControl>(participant) : null) { }

        /// <summary>The test seam: a capturing writer instead of a live participant.</summary>
        internal EntityFireControlEgressTranslator(IDdsWriter<EntityFireControl>? writer)
            => _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), static key => new EntityFireControl { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<FireControl>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<FireControl>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;   // a ghost no node recorded as ours never echoes
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, view.GetComponentRO<FireControl>(e));
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityFireControl ToSample(int netId, in FireControl c) => new()
        {
            EntityId = netId, Ready = c.Ready, ViewFromRound = c.ViewFromRound, Selected = c.Selected, Trigger = c.Trigger, FireMode = c.FireMode, Aim = c.Aim, Guide = c.Guide,
            LockState = c.LockState, LaunchSeq = c.LaunchSeq, TargetSeq = c.TargetSeq, TargetNetId = c.Target.NetworkId,
            GuideOriginX = c.GuideOrigin.X, GuideOriginY = c.GuideOrigin.Y, GuideOriginZ = c.GuideOrigin.Z, GuideDirX = c.GuideDir.X, GuideDirY = c.GuideDir.Y, GuideDirZ = c.GuideDir.Z,
            LayDirX = c.LayDir.X, LayDirY = c.LayDir.Y, LayDirZ = c.LayDir.Z, AimPointX = c.AimPoint.X, AimPointY = c.AimPoint.Y, AimPointZ = c.AimPoint.Z,
            Steer0 = c.Steer0, Steer1 = c.Steer1, Zoom = c.Zoom, RangeM = c.RangeM,
        };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);   // the delete goes on the wire
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// SD-S4b (D-88 / D-99) - publishes the flight of the round a device launched (<see cref="GuidedFlight"/>) from the node owning the WEAPON's <c>dtGuidedFlight</c> (the Muscle group - the muscle writes it), keyed by the
    /// weapon's network id, on change. The round goes as its network id (0 when none or unknown); the device's brain, on another node, reads it.
    /// </summary>
    public sealed class EntityGuidedFlightEgressTranslator : IDescriptorTranslator
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityGuidedFlight> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.GuidedFlight };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityGuidedFlight>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtGuidedFlight;
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityGuidedFlightEgressTranslator(DdsParticipant? participant)
            : this(participant is not null ? new DdsWriterAdapter<EntityGuidedFlight>(participant) : null) { }

        internal EntityGuidedFlightEgressTranslator(IDdsWriter<EntityGuidedFlight>? writer)
            => _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), static key => new EntityGuidedFlight { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<GuidedFlight>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var e in view.Query().With<GuidedFlight>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                ref readonly var c = ref view.GetComponentRO<GuidedFlight>(e);
                int round = !c.Round.IsNull && view.IsAlive(c.Round) && view.HasComponent<NetworkIdentity>(c.Round) ? view.GetComponentRO<NetworkIdentity>(c.Round).Value : 0;
                var sample = ToSample(netId, in c, round);
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        internal static EntityGuidedFlight ToSample(int netId, in GuidedFlight c, int roundNetId) => new()
        {
            EntityId = netId, LaunchSeq = c.LaunchSeq, RoundNetId = roundNetId, Live = c.Live, State = (byte)c.State, AimBearing10 = c.AimBearing10, AimElevation10 = c.AimElevation10,
            SeekerHit = c.SeekerHit, SeekerRangeM = c.SeekerRangeM, TargetBearing10 = c.TargetBearing10, TargetElevation10 = c.TargetElevation10,
        };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// SD-S4b - applies a published <see cref="FireControl"/> to this node's copy of the device (the muscle that flies the round reads it). The recorded owner never takes its own sample back; an unknown entity is dropped
    /// (the owner resends the WHOLE component on its next change); the component is added when the copy has none yet.
    /// </summary>
    public sealed class EntityFireControlIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtFireControl;
        private readonly DdsReader<EntityFireControl>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityFireControl>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityFireControlIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityFireControl>(participant) : null;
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
        internal void Apply(in EntityFireControl s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<FireControl>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            }
            cmd.AddComponent(e, FromSample(in s));
        }

        internal static FireControl FromSample(in EntityFireControl s) => new()
        {
            Ready = s.Ready, ViewFromRound = s.ViewFromRound, Selected = s.Selected, Trigger = s.Trigger, FireMode = s.FireMode, Aim = s.Aim, Guide = s.Guide, LockState = s.LockState,
            LaunchSeq = s.LaunchSeq, TargetSeq = s.TargetSeq, Target = new Fdp.Toolkit.Replication.EntityRef(s.TargetNetId),
            GuideOrigin = new Vector3(s.GuideOriginX, s.GuideOriginY, s.GuideOriginZ), GuideDir = new Vector3(s.GuideDirX, s.GuideDirY, s.GuideDirZ),
            LayDir = new Vector3(s.LayDirX, s.LayDirY, s.LayDirZ), AimPoint = new Vector3(s.AimPointX, s.AimPointY, s.AimPointZ),
            Steer0 = s.Steer0, Steer1 = s.Steer1, Zoom = s.Zoom, RangeM = s.RangeM,
        };

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>
    /// SD-S4b - applies the published flight of a device's round to this node's copy of the WEAPON (the device's brain reads it). The round is resolved to this node's handle when it is known here, else null (the aim
    /// offset the muscle computed travels in the flight itself, so the brain never needs the round).
    /// </summary>
    public sealed class EntityGuidedFlightIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtGuidedFlight;
        private readonly DdsReader<EntityGuidedFlight>? _reader;
        private readonly NetworkEntityMap _entityMap;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityGuidedFlight>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityGuidedFlightIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityGuidedFlight>(participant) : null;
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

        internal void Apply(in EntityGuidedFlight s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(s.EntityId, out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<GuidedFlight>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(OrdinalValue, 0))) return;
            }
            var round = s.RoundNetId != 0 && _entityMap.TryGetEntity(s.RoundNetId, out var r) && view.IsAlive(r) ? r : Entity.Null;
            cmd.AddComponent(e, new GuidedFlight
            {
                LaunchSeq = s.LaunchSeq, Round = round, Live = s.Live, State = (GuidedFlightState)s.State, AimBearing10 = s.AimBearing10, AimElevation10 = s.AimElevation10,
                SeekerHit = s.SeekerHit, SeekerRangeM = s.SeekerRangeM, TargetBearing10 = s.TargetBearing10, TargetElevation10 = s.TargetElevation10,
            });
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
