using System;
using System.Numerics;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.Toolkit.Replication.Systems;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐⭐ <c>CE-3909</c> (📄 docs/designs/weapons/DESIGN_Flame_Weapons.md §9.8; R-3136) — publishes a unit's <see cref="LiquidStream"/> (the arc and where it ends) from the
    /// node owning its <c>dtLiquidStream</c> (the muscle — LiquidStreamSystem) when it CHANGES. ⛔ Nothing while it holds; 0 B in the steady state (a struct sample).
    /// </summary>
    public sealed class EntityLiquidStreamEgressTranslator : IDescriptorTranslator
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLiquidStream;
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityLiquidStream> _instances;
        private EntityQuery? _query;
        private ISimulationView? _queryView;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLiquidStream>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityLiquidStreamEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityLiquidStream>(participant) : null, static key => new EntityLiquidStream { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            _instances.OnFrame(view);
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<LiquidStream>()) return;
            if (!ReferenceEquals(view, _queryView) || _query == null)
            {
                _query = view.Query().With<LiquidStream>().DefaultRoutePublishable().Build();
                _queryView = view;
            }
            long packedKey = OwnershipExtensions.PackKey(OrdinalValue, 0);
            foreach (var unit in _query)
            {
                if (!view.HasAuthority(unit, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(unit).Value;
                var sample = ToSample(netId, view.GetComponentRO<LiquidStream>(unit));
                if (_instances.TryGetLast(netId, out var prev) && prev.Equals(sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityLiquidStream ToSample(int netId, in LiquidStream s)
            => new()
            {
                EntityId = netId, Active = s.Active, Kind = s.Kind, Mount = s.Mount, LandedOn = s.LandedOn,
                OriginX = s.Origin.X, OriginY = s.Origin.Y, OriginZ = s.Origin.Z, VelocityX = s.Velocity.X, VelocityY = s.Velocity.Y, VelocityZ = s.Velocity.Z,
                FlightSeconds = s.FlightSeconds, LandingX = s.Landing.X, LandingY = s.Landing.Y, LandingZ = s.Landing.Z, Building = s.Building, Room = s.Room,
                FlowLps = s.FlowLps, SplashRadiusM = s.SplashRadiusM, Intensity = s.Intensity, BurnSeconds = s.BurnSeconds, HalfAngleRad = s.HalfAngleRad,
            };

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>⭐ <c>CE-3909</c> — applies a unit's published <see cref="LiquidStream"/> on every node that does not own it (a late joiner included); the owner never takes its own back.</summary>
    public sealed class EntityLiquidStreamIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtLiquidStream;
        private readonly DdsReader<EntityLiquidStream>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly GhostCreationSystem _ghostCreationSystem;
        private readonly NodeId _localNodeId;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityLiquidStream>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityLiquidStreamIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, GhostCreationSystem ghostCreationSystem, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<EntityLiquidStream>(participant) : null;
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

        /// <summary>Takes one sample (the test seam).</summary>
        internal void Receive(in EntityLiquidStream d, IEntityCommandBuffer cmd, ISimulationView view) { ReceivedSampleCount++; Apply(in d, cmd, view); }

        private void Apply(in EntityLiquidStream d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!ThermalIngress.Resolve(d.EntityId, _entityMap, _ghostCreationSystem, view, _localNodeId, out var entity)) return;
            if (view is EntityRepository repo && Owns(repo, entity)) return;
            cmd.SetComponent(entity, FromSample(in d));
        }

        /// <summary>The component a sample carries (the test seam).</summary>
        internal static LiquidStream FromSample(in EntityLiquidStream d)
            => new()
            {
                Active = d.Active, Kind = d.Kind, Mount = d.Mount, LandedOn = d.LandedOn,
                Origin = new WorldPoint(d.OriginX, d.OriginY, d.OriginZ), Velocity = new Vector3(d.VelocityX, d.VelocityY, d.VelocityZ), FlightSeconds = d.FlightSeconds,
                Landing = new WorldPoint(d.LandingX, d.LandingY, d.LandingZ), Building = d.Building, Room = d.Room,
                FlowLps = d.FlowLps, SplashRadiusM = d.SplashRadiusM, Intensity = d.Intensity, BurnSeconds = d.BurnSeconds, HalfAngleRad = d.HalfAngleRad,
            };

        public void ScanAndPublish(ISimulationView view) { }

        public void ApplyToEntity(Entity entity, object data, EntityRepository repo)
        {
            if (data is not EntityLiquidStream d || Owns(repo, entity)) return;
            repo.SetComponent(entity, FromSample(in d));
        }

        public void Dispose(int networkEntityId) { }

        private static bool Owns(EntityRepository repo, Entity entity)
            => AuthorityExtensions.IsRecordedOwner(repo, entity, OwnershipExtensions.PackKey(OrdinalValue, 0));
    }
}
