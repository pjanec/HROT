using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using Hrot.Map.Common.Dds;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ CE-2502 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.5 / §13.10, DT-0b) — the drone ↔ ground-station state that never left its node: a station's
    /// <see cref="RemoteControl"/> (Brain), a drone's <see cref="DroneLink"/> and <see cref="DroneBattery"/> (Brain), a flyer's <see cref="FlightState.Airborne"/> (Muscle). Each is published
    /// from the node owning its descriptor, keyed by the entity's network id, ON CHANGE (the <c>EntityFireControlEgressTranslator</c> precedent). A ghost with no authority record never echoes.
    /// </summary>
    public abstract class DroneStateEgressTranslator<TSample, TComponent> : IDescriptorTranslator
        where TSample : unmanaged where TComponent : unmanaged
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<TSample> _instances;
        [Fdp.Core.NotState("the component ids it translates, fixed at construction")]
        private readonly int[] _targetIds;
        private readonly long _ordinal;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<TSample>();
        public long DescriptorOrdinal => _ordinal;
        public IReadOnlyList<int> TargetComponentIds => _targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        protected DroneStateEgressTranslator(IDdsWriter<TSample>? writer, EDescriptorType ordinal, int componentId, Func<long, TSample> keyOnly)
        {
            _ordinal = (long)ordinal;
            _targetIds = new[] { componentId };
            _instances = new(writer is null ? null : s => writer.Write(s), writer is null ? null : s => writer.DisposeInstance(s),
                writer is null ? null : s => writer.UnregisterInstance(s), key => keyOnly(key));
        }

        /// <summary>The wire form of one entity's component (the test seam).</summary>
        protected abstract TSample ToSample(int netId, in TComponent c);

        /// <summary>
        /// ⭐ CE-13162 — is it also sent while the entity is still CONSTRUCTING? For a component a SCENARIO writes and the MOTION node owns: the creator may publish it only then (it yields its Muscle group before the entity turns Active), the CE-2210 rule.
        /// 📐 Else the motion node never has it: on a cluster the C-130's HMMWVs were not "rigged" there and never left the hold.
        /// </summary>
        protected virtual bool FromBirth => false;

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<TComponent>()) return;
            long packedKey = OwnershipExtensions.PackKey(_ordinal, 0);
            var query = view.Query().With<TComponent>().DefaultRoutePublishable();
            if (FromBirth) query = query.WithLifecycle(EntityLifecycle.AllButTearDown);
            foreach (var e in query.Build())
            {
                if (!view.HasAuthority(e, packedKey)) continue;
                if (!view.HasComponent<NetworkAuthority>(e) && view.HasComponent<GhostStateTracker>(e)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(e).Value;
                var sample = ToSample(netId, in view.GetComponentRO<TComponent>(e));
                if (_instances.TryGetLast(netId, out var prev) && Fdp.Network.Cyclone.Translators.SampleEquality.Same(in prev, in sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>⭐ CE-2502 — a station's command (dtRemoteControl 256).</summary>
    public sealed class EntityRemoteControlEgressTranslator : DroneStateEgressTranslator<EntityRemoteControl, RemoteControl>
    {
        public EntityRemoteControlEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityRemoteControl>(participant) : null) { }
        internal EntityRemoteControlEgressTranslator(IDdsWriter<EntityRemoteControl>? writer)
            : base(writer, EDescriptorType.dtRemoteControl, GlobalComponentIds.RemoteControl, static k => new EntityRemoteControl { EntityId = (int)k }) { }
        protected override EntityRemoteControl ToSample(int netId, in RemoteControl c) => Sample(netId, in c);
        internal static EntityRemoteControl Sample(int netId, in RemoteControl c) => new()
        {
            EntityId = netId, Mode = (byte)c.Mode, Forward = c.Forward, Lateral = c.Lateral, Yaw = c.Yaw, Vertical = c.Vertical, CameraPitch = c.CameraPitch, Seq = c.Seq, Stabilise = (byte)c.Stabilise,   /* ⭐ CE-2508 */
        };
    }

    /// <summary>⭐ CE-2502 — a drone's link and telemetry (dtDroneLink 257).</summary>
    public sealed class EntityDroneLinkEgressTranslator : DroneStateEgressTranslator<EntityDroneLink, DroneLink>
    {
        public EntityDroneLinkEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDroneLink>(participant) : null) { }
        internal EntityDroneLinkEgressTranslator(IDdsWriter<EntityDroneLink>? writer)
            : base(writer, EDescriptorType.dtDroneLink, GlobalComponentIds.DroneLink, static k => new EntityDroneLink { EntityId = (int)k }) { }
        protected override EntityDroneLink ToSample(int netId, in DroneLink c) => Sample(netId, in c);
        internal static EntityDroneLink Sample(int netId, in DroneLink c) => new()
        {
            EntityId = netId, Phase = (byte)c.Phase, AckSeq = c.AckSeq,
            Alerts = (byte)c.Alerts, WindMps = c.WindMps,   // ⭐ CE-2509 — ⭐ CE-13077 the radio is dtRadioLink
        };
    }

    /// <summary>⭐ CE-13077 — a drone's radio (dtRadioLink 272), the motion node → every node.</summary>
    public sealed class EntityRadioLinkEgressTranslator : DroneStateEgressTranslator<EntityRadioLink, RadioLink>
    {
        public EntityRadioLinkEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityRadioLink>(participant) : null) { }
        internal EntityRadioLinkEgressTranslator(IDdsWriter<EntityRadioLink>? writer)
            : base(writer, EDescriptorType.dtRadioLink, GlobalComponentIds.RadioLink, static k => new EntityRadioLink { EntityId = (int)k }) { }
        protected override EntityRadioLink ToSample(int netId, in RadioLink c) => Sample(netId, in c);
        internal static EntityRadioLink Sample(int netId, in RadioLink c) => new()
        {
            EntityId = netId, Quality = c.Quality, Jammed = c.Jammed, Lost = c.Lost, GpsSats = c.GpsSats, Walls = c.Walls, TerrainBlocked = c.TerrainBlocked,
        };
    }

    /// <summary>⭐ CE-13088 — which drone HQ a drone belongs to (dtDroneHqLink 273), its HQ's brain → every node (the motion node's radio model reads it).</summary>
    public sealed class EntityDroneHqLinkEgressTranslator : DroneStateEgressTranslator<EntityDroneHqLink, DroneHqLink>
    {
        public EntityDroneHqLinkEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDroneHqLink>(participant) : null) { }
        internal EntityDroneHqLinkEgressTranslator(IDdsWriter<EntityDroneHqLink>? writer)
            : base(writer, EDescriptorType.dtDroneHqLink, GlobalComponentIds.DroneHqLink, static k => new EntityDroneHqLink { EntityId = (int)k }) { }
        protected override EntityDroneHqLink ToSample(int netId, in DroneHqLink c) => Sample(netId, in c);
        internal static EntityDroneHqLink Sample(int netId, in DroneHqLink c) => new() { EntityId = netId, HqNetworkId = c.Hq.Ref.NetworkId };
    }

    /// <summary>⭐ CE-13088 — a drone HQ's live stock (dtDroneStock 274), its brain → every node.</summary>
    public sealed class EntityDroneStockEgressTranslator : DroneStateEgressTranslator<EntityDroneStock, DroneStock>
    {
        public EntityDroneStockEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDroneStock>(participant) : null) { }
        internal EntityDroneStockEgressTranslator(IDdsWriter<EntityDroneStock>? writer)
            : base(writer, EDescriptorType.dtDroneStock, GlobalComponentIds.DroneStock, static k => new EntityDroneStock { EntityId = (int)k }) { }
        protected override EntityDroneStock ToSample(int netId, in DroneStock c) => Sample(netId, in c);
        internal static EntityDroneStock Sample(int netId, in DroneStock c) => new()
        {
            EntityId = netId, Type0 = c.Type0, Type1 = c.Type1, Type2 = c.Type2, Type3 = c.Type3,
            Count0 = c.Count0, Count1 = c.Count1, Count2 = c.Count2, Count3 = c.Count3, Launched = c.Launched, Recovered = c.Recovered,
            Type4 = c.Type4, Type5 = c.Type5, Type6 = c.Type6, Type7 = c.Type7, Count4 = c.Count4, Count5 = c.Count5, Count6 = c.Count6, Count7 = c.Count7,   // ⭐ CE-13109
        };
    }

    /// <summary>⭐ CE-2502 — a drone's battery (dtDroneBattery 258).</summary>
    public sealed class EntityDroneBatteryEgressTranslator : DroneStateEgressTranslator<EntityDroneBattery, DroneBattery>
    {
        public EntityDroneBatteryEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDroneBattery>(participant) : null) { }
        internal EntityDroneBatteryEgressTranslator(IDdsWriter<EntityDroneBattery>? writer)
            : base(writer, EDescriptorType.dtDroneBattery, GlobalComponentIds.DroneBattery, static k => new EntityDroneBattery { EntityId = (int)k }) { }
        protected override EntityDroneBattery ToSample(int netId, in DroneBattery c) => Sample(netId, in c);
        internal static EntityDroneBattery Sample(int netId, in DroneBattery c) => new() { EntityId = netId, Remaining01 = c.Remaining01 };
    }

    /// <summary>⭐ CE-3922 (R-2037) — the roof under a station's pad (dtStationPad 286), the node that holds the terrain → every node.</summary>
    public sealed class EntityStationPadEgressTranslator : DroneStateEgressTranslator<EntityStationPad, Fdp.Toolkit.Terrain.StationPadSurface>
    {
        public EntityStationPadEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityStationPad>(participant) : null) { }
        internal EntityStationPadEgressTranslator(IDdsWriter<EntityStationPad>? writer)
            : base(writer, EDescriptorType.dtStationPad, GlobalComponentIds.StationPadSurface, static k => new EntityStationPad { EntityId = (int)k }) { }
        protected override EntityStationPad ToSample(int netId, in Fdp.Toolkit.Terrain.StationPadSurface c) => Sample(netId, in c);
        internal static EntityStationPad Sample(int netId, in Fdp.Toolkit.Terrain.StationPadSurface c)
            => new() { EntityId = netId, X = c.At.X, Y = c.At.Y, GroundZ = c.At.Z, SurfaceZ = c.SurfaceZ, Raised = c.Raised };
    }

    /// <summary>⭐ CE-13161 — a vehicle rigged for an airdrop (dtCargoRig 279), the node that moves it → every node.</summary>
    public sealed class EntityCargoRigEgressTranslator : DroneStateEgressTranslator<EntityCargoRig, CargoRig>
    {
        public EntityCargoRigEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityCargoRig>(participant) : null) { }
        internal EntityCargoRigEgressTranslator(IDdsWriter<EntityCargoRig>? writer)
            : base(writer, EDescriptorType.dtCargoRig, GlobalComponentIds.CargoRig, static k => new EntityCargoRig { EntityId = (int)k }) { }
        protected override bool FromBirth => true;
        protected override EntityCargoRig ToSample(int netId, in CargoRig c) => Sample(netId, in c);
        internal static EntityCargoRig Sample(int netId, in CargoRig c) => new()
            { EntityId = netId, SinkMps = c.SinkMps, RatedMps = c.RatedMps, DeRigSeconds = c.DeRigSeconds, DeRigged01 = c.DeRigged01, TouchdownMps = c.TouchdownMps, FailedCanopies = c.FailedCanopies };
    }

    /// <summary>⭐ CE-19001 — an entity's coloured display smoke (dtDisplaySmoke 280), the node that moves it → every node. From birth: a scenario writes the aircraft's own colour on the loading node (the CargoRig rule).</summary>
    public sealed class EntityDisplaySmokeEgressTranslator : DroneStateEgressTranslator<EntityDisplaySmoke, DisplaySmoke>
    {
        public EntityDisplaySmokeEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDisplaySmoke>(participant) : null) { }
        internal EntityDisplaySmokeEgressTranslator(IDdsWriter<EntityDisplaySmoke>? writer)
            : base(writer, EDescriptorType.dtDisplaySmoke, GlobalComponentIds.DisplaySmoke, static k => new EntityDisplaySmoke { EntityId = (int)k }) { }
        protected override bool FromBirth => true;
        protected override EntityDisplaySmoke ToSample(int netId, in DisplaySmoke c) => Sample(netId, in c);
        internal static EntityDisplaySmoke Sample(int netId, in DisplaySmoke c) => new() { EntityId = netId, On = c.On, Rgba = c.Rgba, OwnRgba = c.OwnRgba, Since = c.Since };
    }

    /// <summary>⭐ CE-19004 — an aircraft's place in a display formation (dtDisplaySlot 281), its brain → every node.</summary>
    public sealed class EntityDisplaySlotEgressTranslator : DroneStateEgressTranslator<EntityDisplaySlot, DisplaySlot>
    {
        public EntityDisplaySlotEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityDisplaySlot>(participant) : null) { }
        internal EntityDisplaySlotEgressTranslator(IDdsWriter<EntityDisplaySlot>? writer)
            : base(writer, EDescriptorType.dtDisplaySlot, GlobalComponentIds.DisplaySlot, static k => new EntityDisplaySlot { EntityId = (int)k }) { }
        protected override EntityDisplaySlot ToSample(int netId, in DisplaySlot c) => Sample(netId, in c);
        internal static EntityDisplaySlot Sample(int netId, in DisplaySlot c) => new() { EntityId = netId, BackM = c.BackM, LeftM = c.LeftM, UpM = c.UpM, StartAt = c.StartAt, JoinUpM = c.JoinUpM };
    }

    /// <summary>⭐ CE-2509 (drone §13.10, MF-3) — an aircraft's physical condition (dtAirframeCondition 261), its brain → the muscle.</summary>
    public sealed class EntityAirframeConditionEgressTranslator : DroneStateEgressTranslator<EntityAirframeCondition, AirframeCondition>
    {
        public EntityAirframeConditionEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityAirframeCondition>(participant) : null) { }
        internal EntityAirframeConditionEgressTranslator(IDdsWriter<EntityAirframeCondition>? writer)
            : base(writer, EDescriptorType.dtAirframeCondition, GlobalComponentIds.AirframeCondition, static k => new EntityAirframeCondition { EntityId = (int)k }) { }
        protected override EntityAirframeCondition ToSample(int netId, in AirframeCondition c) => Sample(netId, in c);
        internal static EntityAirframeCondition Sample(int netId, in AirframeCondition c) => new()
        {
            EntityId = netId, ThrustFactor = c.ThrustFactor, YawDriftDegS = c.YawDriftDegS, GustX = c.GustMps.X, GustY = c.GustMps.Y,
            RadioFault = c.RadioFault, GpsLost = c.GpsLost, DrainFactor = c.DrainFactor,   // ⭐ CE-13077
        };
    }

    /// <summary>⭐ CE-2502 — a flyer's Airborne flag ONLY (dtFlightState 259) — the rest of <see cref="FlightState"/> stays the muscle's never-sent state.</summary>
    public sealed class EntityFlightStateEgressTranslator : DroneStateEgressTranslator<EntityFlightState, FlightState>
    {
        public EntityFlightStateEgressTranslator(DdsParticipant? participant) : this(participant is not null ? new DdsWriterAdapter<EntityFlightState>(participant) : null) { }
        internal EntityFlightStateEgressTranslator(IDdsWriter<EntityFlightState>? writer)
            : base(writer, EDescriptorType.dtFlightState, GlobalComponentIds.FlightState, static k => new EntityFlightState { EntityId = (int)k }) { }
        protected override EntityFlightState ToSample(int netId, in FlightState c) => Sample(netId, in c);
        internal static EntityFlightState Sample(int netId, in FlightState c) => new() { EntityId = netId, Airborne = c.Airborne };
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ CE-2502 — applies a published drone / station state to this node's copy (the <c>EntityFireControlIngressTranslator</c> precedent): the recorded owner never takes its own sample
    /// back; an unknown entity is dropped (the owner resends on its next change); the component is added when the copy has none yet.
    /// </summary>
    public abstract class DroneStateIngressTranslator<TSample, TComponent> : IDescriptorTranslator, IDiscardableIngress
        where TSample : unmanaged where TComponent : unmanaged
    {
        private readonly DdsReader<TSample>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly long _ordinal;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<TSample>();
        public long DescriptorOrdinal => _ordinal;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        protected DroneStateIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, EDescriptorType ordinal)
        {
            _reader = participant is not null ? new DdsReader<TSample>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _ordinal = (long)ordinal;
        }

        /// <summary>The entity id the sample is keyed by.</summary>
        protected abstract int KeyOf(in TSample s);

        /// <summary>The component this node's copy takes — <paramref name="current"/> is the copy's present value (default when it has none).</summary>
        protected abstract TComponent FromSample(in TSample s, in TComponent current);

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
        internal void Apply(in TSample s, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(KeyOf(in s), out var e) || !view.IsAlive(e)) { DroppedSampleCount++; return; }
            if (view is EntityRepository repo)
            {
                if (!repo.IsComponentTypeRegistered<TComponent>()) { DroppedSampleCount++; return; }
                if (AuthorityExtensions.IsRecordedOwner(repo, e, OwnershipExtensions.PackKey(_ordinal, 0))) return;
            }
            var current = view.HasComponent<TComponent>(e) ? view.GetComponentRO<TComponent>(e) : default;
            cmd.AddComponent(e, FromSample(in s, in current));
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>⭐ CE-2502 — a station's command, applied where the drone's brain reads it.</summary>
    public sealed class EntityRemoteControlIngressTranslator : DroneStateIngressTranslator<EntityRemoteControl, RemoteControl>
    {
        public EntityRemoteControlIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtRemoteControl) { }
        protected override int KeyOf(in EntityRemoteControl s) => s.EntityId;
        protected override RemoteControl FromSample(in EntityRemoteControl s, in RemoteControl current) => Component(in s);
        internal static RemoteControl Component(in EntityRemoteControl s) => new()
        {
            Mode = (RemoteMode)s.Mode, Forward = s.Forward, Lateral = s.Lateral, Yaw = s.Yaw, Vertical = s.Vertical, CameraPitch = s.CameraPitch, Seq = s.Seq, Stabilise = (RemoteStabilise)s.Stabilise,   /* ⭐ CE-2508 */
        };
    }

    /// <summary>⭐ CE-2502 — a drone's link and telemetry, applied where its station reads it.</summary>
    public sealed class EntityDroneLinkIngressTranslator : DroneStateIngressTranslator<EntityDroneLink, DroneLink>
    {
        public EntityDroneLinkIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDroneLink) { }
        protected override int KeyOf(in EntityDroneLink s) => s.EntityId;
        protected override DroneLink FromSample(in EntityDroneLink s, in DroneLink current) => Component(in s);
        internal static DroneLink Component(in EntityDroneLink s) => new()
        {
            Phase = (PilotPhase)s.Phase, AckSeq = s.AckSeq,
            Alerts = (DroneAlerts)s.Alerts, WindMps = s.WindMps,   // ⭐ CE-2509 — ⭐ CE-13077 the radio is dtRadioLink
        };
    }

    /// <summary>⭐ CE-13077 — a drone's radio, applied where its brain, its station and its OSD read it.</summary>
    public sealed class EntityRadioLinkIngressTranslator : DroneStateIngressTranslator<EntityRadioLink, RadioLink>
    {
        public EntityRadioLinkIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtRadioLink) { }
        protected override int KeyOf(in EntityRadioLink s) => s.EntityId;
        protected override RadioLink FromSample(in EntityRadioLink s, in RadioLink current) => Component(in s);
        internal static RadioLink Component(in EntityRadioLink s) => new()
        {
            Quality = s.Quality, Jammed = s.Jammed, Lost = s.Lost, GpsSats = s.GpsSats, Walls = s.Walls, TerrainBlocked = s.TerrainBlocked,
        };
    }

    /// <summary>⭐ CE-13088 — which drone HQ a drone belongs to, applied where the radio model and the HQ's brain read it.</summary>
    public sealed class EntityDroneHqLinkIngressTranslator : DroneStateIngressTranslator<EntityDroneHqLink, DroneHqLink>
    {
        public EntityDroneHqLinkIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDroneHqLink) { }
        protected override int KeyOf(in EntityDroneHqLink s) => s.EntityId;
        protected override DroneHqLink FromSample(in EntityDroneHqLink s, in DroneHqLink current) => Component(in s);
        internal static DroneHqLink Component(in EntityDroneHqLink s) => new() { Hq = new Fdp.Toolkit.Replication.EntityLink(new Fdp.Toolkit.Replication.EntityRef(s.HqNetworkId)) };
    }

    /// <summary>⭐ CE-3922 — the roof under a station's pad, applied where its brain launches.</summary>
    public sealed class EntityStationPadIngressTranslator : DroneStateIngressTranslator<EntityStationPad, Fdp.Toolkit.Terrain.StationPadSurface>
    {
        public EntityStationPadIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtStationPad) { }
        protected override int KeyOf(in EntityStationPad s) => s.EntityId;
        protected override Fdp.Toolkit.Terrain.StationPadSurface FromSample(in EntityStationPad s, in Fdp.Toolkit.Terrain.StationPadSurface current) => Component(in s);
        internal static Fdp.Toolkit.Terrain.StationPadSurface Component(in EntityStationPad s)
            => new() { At = new System.Numerics.Vector3(s.X, s.Y, s.GroundZ), SurfaceZ = s.SurfaceZ, Raised = s.Raised };
    }

    /// <summary>⭐ CE-13088 — a drone HQ's live stock.</summary>
    public sealed class EntityDroneStockIngressTranslator : DroneStateIngressTranslator<EntityDroneStock, DroneStock>
    {
        public EntityDroneStockIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDroneStock) { }
        protected override int KeyOf(in EntityDroneStock s) => s.EntityId;
        protected override DroneStock FromSample(in EntityDroneStock s, in DroneStock current) => Component(in s);
        internal static DroneStock Component(in EntityDroneStock s) => new()
        {
            Type0 = s.Type0, Type1 = s.Type1, Type2 = s.Type2, Type3 = s.Type3,
            Count0 = s.Count0, Count1 = s.Count1, Count2 = s.Count2, Count3 = s.Count3, Launched = s.Launched, Recovered = s.Recovered,
            Type4 = s.Type4, Type5 = s.Type5, Type6 = s.Type6, Type7 = s.Type7, Count4 = s.Count4, Count5 = s.Count5, Count6 = s.Count6, Count7 = s.Count7,   // ⭐ CE-13109
        };
    }

    /// <summary>⭐ CE-2502 — a drone's battery, applied where its station reads it.</summary>
    public sealed class EntityDroneBatteryIngressTranslator : DroneStateIngressTranslator<EntityDroneBattery, DroneBattery>
    {
        public EntityDroneBatteryIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDroneBattery) { }
        protected override int KeyOf(in EntityDroneBattery s) => s.EntityId;
        protected override DroneBattery FromSample(in EntityDroneBattery s, in DroneBattery current) => new() { Remaining01 = s.Remaining01 };
    }

    /// <summary>⭐ CE-13161 — a vehicle's airdrop rig, applied on every node that does not move it.</summary>
    public sealed class EntityCargoRigIngressTranslator : DroneStateIngressTranslator<EntityCargoRig, CargoRig>
    {
        public EntityCargoRigIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtCargoRig) { }
        protected override int KeyOf(in EntityCargoRig s) => s.EntityId;
        protected override CargoRig FromSample(in EntityCargoRig s, in CargoRig current) => new()
            { SinkMps = s.SinkMps, RatedMps = s.RatedMps, DeRigSeconds = s.DeRigSeconds, DeRigged01 = s.DeRigged01, TouchdownMps = s.TouchdownMps, FailedCanopies = s.FailedCanopies };
    }

    /// <summary>⭐ CE-19001 — a display smoke, applied on every node that does not move its entity.</summary>
    public sealed class EntityDisplaySmokeIngressTranslator : DroneStateIngressTranslator<EntityDisplaySmoke, DisplaySmoke>
    {
        public EntityDisplaySmokeIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDisplaySmoke) { }
        protected override int KeyOf(in EntityDisplaySmoke s) => s.EntityId;
        protected override DisplaySmoke FromSample(in EntityDisplaySmoke s, in DisplaySmoke current) => Component(in s);
        internal static DisplaySmoke Component(in EntityDisplaySmoke s) => new() { On = s.On, Rgba = s.Rgba, OwnRgba = s.OwnRgba, Since = s.Since };
    }

    /// <summary>⭐ CE-19004 — a formation place, applied where the aircraft is moved.</summary>
    public sealed class EntityDisplaySlotIngressTranslator : DroneStateIngressTranslator<EntityDisplaySlot, DisplaySlot>
    {
        public EntityDisplaySlotIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtDisplaySlot) { }
        protected override int KeyOf(in EntityDisplaySlot s) => s.EntityId;
        protected override DisplaySlot FromSample(in EntityDisplaySlot s, in DisplaySlot current) => Component(in s);
        internal static DisplaySlot Component(in EntityDisplaySlot s) => new() { BackM = s.BackM, LeftM = s.LeftM, UpM = s.UpM, StartAt = s.StartAt, JoinUpM = s.JoinUpM };
    }

    /// <summary>⭐ CE-2509 — an aircraft's physical condition, applied where its motion model (the muscle) reads it.</summary>
    public sealed class EntityAirframeConditionIngressTranslator : DroneStateIngressTranslator<EntityAirframeCondition, AirframeCondition>
    {
        public EntityAirframeConditionIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtAirframeCondition) { }
        protected override int KeyOf(in EntityAirframeCondition s) => s.EntityId;
        protected override AirframeCondition FromSample(in EntityAirframeCondition s, in AirframeCondition current) => Component(in s);
        internal static AirframeCondition Component(in EntityAirframeCondition s) => new()
        {
            ThrustFactor = s.ThrustFactor, YawDriftDegS = s.YawDriftDegS, GustMps = new System.Numerics.Vector2(s.GustX, s.GustY),
            RadioFault = s.RadioFault, GpsLost = s.GpsLost, DrainFactor = s.DrainFactor > 0f ? s.DrainFactor : 1f,   // ⭐ CE-13077
        };
    }

    /// <summary>⭐ CE-2502 — a flyer's Airborne flag onto this node's copy of <see cref="FlightState"/>; ⭐ the copy's other fields are KEPT (only the flag travels).</summary>
    public sealed class EntityFlightStateIngressTranslator : DroneStateIngressTranslator<EntityFlightState, FlightState>
    {
        public EntityFlightStateIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap) : base(participant, entityMap, EDescriptorType.dtFlightState) { }
        protected override int KeyOf(in EntityFlightState s) => s.EntityId;
        protected override FlightState FromSample(in EntityFlightState s, in FlightState current) => Component(in s, in current);
        internal static FlightState Component(in EntityFlightState s, in FlightState current) { var c = current; c.Airborne = s.Airborne; return c; }
    }
}
