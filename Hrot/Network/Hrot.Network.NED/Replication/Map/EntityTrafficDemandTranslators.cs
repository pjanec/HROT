using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Traffic;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Extensions;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐ AQ93 §12 N4 (R-4056; 📄 docs/blueprints/Architect_Question_93_Sumo_Traffic_Node.md §12) — publishes the scenario's
    /// <see cref="TrafficDemand"/> from the node owning its <c>dtTrafficDemand</c> (the Traffic node the creating Brain granted the
    /// Traffic group to, or the Brain itself when there is none), on change. The scenario clock's shape
    /// (<see cref="EntityScenarioClockEgressTranslator"/>). ⭐ The entity has no <c>SimTransform</c> and nothing here asks for one.
    /// </summary>
    public sealed class EntityTrafficDemandEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        // ⭐⭐ CE-4007 (Cluster Load Phase §8.3) — what this writer published: the send-on-change cache AND the instances it deletes on a
        //   destruction, a wipe or (as an unregister) a hand-over.
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EntityTrafficDemand> _instances;

        [Fdp.Core.NotState("static readonly component-id list, fixed at type load")]
        private static readonly int[] s_targetIds = { GlobalComponentIds.TrafficDemand };

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTrafficDemand>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtTrafficDemand;
        /// <summary>The component this descriptor republishes.</summary>
        public IReadOnlyList<int> TargetComponentIds => s_targetIds;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EntityTrafficDemandEgressTranslator(DdsParticipant? participant)
            => _instances = new(participant is not null ? new DdsWriter<EntityTrafficDemand>(participant) : null, static key => new EntityTrafficDemand { EntityId = (int)key });

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view)
        {
            BeginFrame(view);
            ScanState(view, offFrame: false);
        }

        /// <summary>⭐ CE-3427 N-1 (docs/DESIGN_Egress_Change_Detection.md §7) — on the LIVE world, in the egress system's slot: the world-epoch and
        /// destruction bookkeeping (it reads the bus).</summary>
        public void BeginFrame(ISimulationView view)
        {
            _instances.OnFrame(view);   // a wiped world: every instance this writer published is deleted (CE-4007, §8.3)
        }

        /// <summary>⭐ CE-3427 N-1 — the state scan: reads only <paramref name="view"/>'s components and writes nothing to it, so it may run
        /// on the off-frame replica.</summary>
        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is EntityRepository r && !r.IsComponentTypeRegistered<TrafficDemand>()) return;
            long packedKey = OwnershipExtensions.PackKey(DescriptorOrdinal, 0);
            foreach (var env in view.Query().With<TrafficDemand>().DefaultRoutePublishable().Build())
            {
                if (!view.HasAuthority(env, packedKey)) continue;
                int netId = view.GetComponentRO<NetworkIdentity>(env).Value;
                var sample = ToSample(netId, view.GetComponentRO<TrafficDemand>(env));
                if (_instances.Unchanged(netId, sample)) continue;
                _instances.Write(netId, sample);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EntityTrafficDemand ToSample(int netId, in TrafficDemand c)
            => new() { EntityId = netId, TargetCars = c.TargetCars, Seed = c.Seed, StepSeconds = c.StepSeconds,
                       TargetPedestrians = c.TargetPedestrians, ShotPanicRadius = c.ShotPanicRadius, BlastPanicRadius = c.BlastPanicRadius,
                       MaxConverted = c.MaxConverted, CarSpawnPerStep = c.CarSpawnPerStep,
                       Hourly0 = PackHours(in c.Hourly, 0), Hourly1 = PackHours(in c.Hourly, 8), Hourly2 = PackHours(in c.Hourly, 16) };

        /// <summary>⭐ CE-13446 B-1 — eight hours of the curve from <paramref name="first"/>, a byte each in tenths (the wire form).</summary>
        internal static ulong PackHours(in Fdp.Toolkit.CityLife.HourlyCurve curve, int first)
        {
            ulong v = 0;
            for (int i = 0; i < 8; i++) v |= (ulong)(byte)System.Math.Clamp((int)System.MathF.Round(curve[first + i] * 10f), 0, 255) << (8 * i);
            return v;
        }

        /// <summary>⭐ CE-13446 B-1 — the curve back from the three words.</summary>
        internal static Fdp.Toolkit.CityLife.HourlyCurve UnpackHours(ulong a, ulong b, ulong c)
        {
            var curve = new Fdp.Toolkit.CityLife.HourlyCurve();
            for (int i = 0; i < 8; i++) { curve[i] = (byte)(a >> (8 * i)) / 10f; curve[8 + i] = (byte)(b >> (8 * i)) / 10f; curve[16 + i] = (byte)(c >> (8 * i)) / 10f; }
            return curve;
        }

        public void Dispose(int networkEntityId) => _instances.Dispose(networkEntityId);   // ⭐ CE-4007 — the delete goes on the wire

        /// <summary>⭐ CE-4079 ② — the grantee confirmed (F7): let go of the instance WITHOUT disposing it, and forget the cache so a reclaim republishes.</summary>
        public void ReleaseInstance(int networkEntityId, long instanceId) => _instances.Release(networkEntityId);
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐ AQ93 §12 N4 — applies the published traffic settings on every node that does not own them (the Brain that saves them included). A sample for an entity this node does
    /// not know yet is HELD (the newest per entity) until it does — it is sent once per change (TransientLocal). The recorded owner
    /// never takes its own sample back (S8 / F-5). The scenario clock's shape (<see cref="EntityScenarioClockIngressTranslator"/>).
    /// </summary>
    public sealed class EntityTrafficDemandIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private const long OrdinalValue = (long)EDescriptorType.dtTrafficDemand;
        private readonly DdsReader<EntityTrafficDemand>? _reader;
        private readonly NetworkEntityMap _entityMap;
        [Fdp.Core.ProtocolCache("sample held until vehicle/target is known here; applied then removed")]
        private readonly Dictionary<int, EntityTrafficDemand> _pending = new();
        private int _worldEpoch;   // ⭐ R-4297 ④ (CE-1980) — a world replacement forgets the pending samples (they named the old world)
        [Fdp.Core.WorldDerived("scratch list cleared at end of every Flush")]
        private readonly List<int> _done = new();

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EntityTrafficDemand>();
        public long DescriptorOrdinal => OrdinalValue;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        /// <summary>Samples waiting for an entity this node does not know yet.</summary>
        public int PendingCount => _pending.Count;
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EntityTrafficDemandIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap)
        {
            _reader = participant is not null ? new DdsReader<EntityTrafficDemand>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
        }

        /// <inheritdoc />
        public int DiscardIngress() => _reader.DiscardAll();   // ⭐ CE-3329 W5

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (Fdp.Toolkit.Replication.Services.WorldEpoch.Moved(view, ref _worldEpoch)) _pending.Clear();   // ⭐ R-4297 ④ (CE-1980; DESIGN_System_State_Inventory §9) — the precedent: MapVisualOverlayIngressTranslator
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
            Flush(cmd, view);
        }

        /// <summary>Takes one sample (the test seam) — it is applied by the next <see cref="Flush"/>.</summary>
        internal void Receive(in EntityTrafficDemand d) { ReceivedSampleCount++; _pending[d.EntityId] = d; }

        /// <summary>Applies every held sample whose entity is known.</summary>
        internal void Flush(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_pending.Count == 0) return;
            foreach (var (id, d) in _pending)
                if (TryApply(in d, cmd, view)) _done.Add(id);
            foreach (var id in _done) _pending.Remove(id);
            _done.Clear();
        }

        private bool TryApply(in EntityTrafficDemand d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (!_entityMap.TryGetEntity(d.EntityId, out var env) || !view.IsAlive(env)) return false;
            if (view is EntityRepository repo
                && AuthorityExtensions.IsRecordedOwner(repo, env, OwnershipExtensions.PackKey(OrdinalValue, 0))) return true;   // ours: drop
            cmd.AddComponent(env, new TrafficDemand { TargetCars = d.TargetCars, Seed = d.Seed, StepSeconds = d.StepSeconds,
                TargetPedestrians = d.TargetPedestrians, ShotPanicRadius = d.ShotPanicRadius, BlastPanicRadius = d.BlastPanicRadius,
                MaxConverted = d.MaxConverted, CarSpawnPerStep = d.CarSpawnPerStep,
                Hourly = Hrot.Map.Common.Replication.Egress.EntityTrafficDemandEgressTranslator.UnpackHours(d.Hourly0, d.Hourly1, d.Hourly2) });   // ⭐ CE-13446 B-1
            return true;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) => _pending.Remove(networkEntityId);
    }
}
