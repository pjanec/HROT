using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Motion;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Replication.Services;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐⭐ CE-2515 (drone design §9.6) — publishes each SEALED <see cref="FlightSegment"/> of THIS node ONCE (<see cref="FlightSegment.OriginNode"/> 0: a copy built from the wire is never sent on) as keyed state
    /// (<see cref="FlightSegmentWire"/>: key = this node + a sequence) — the <see cref="AimedShotRecordEgressTranslator"/> pattern. A sealed record NEVER changes, so one write is the whole story. A scan allocates nothing when
    /// no record is new (cached query, a set that does not grow without bound).
    /// </summary>
    public sealed class FlightSegmentEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<FlightSegmentWire> _instances;
        private readonly int _node;
        private int _next = 1;
        private readonly HashSet<Entity> _sent = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<FlightSegmentWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtFlightSegment;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public FlightSegmentEgressTranslator(DdsParticipant? participant, int localNodeId)
        {
            _node = localNodeId;
            _instances = new(participant is not null ? new DdsWriter<FlightSegmentWire>(participant) : null,
                static key => new FlightSegmentWire { OriginNode = (int)(key >> 32), RecordSeq = (int)(key & 0xFFFFFFFF) });
        }

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view) { BeginFrame(view); ScanState(view, offFrame: false); }

        public void BeginFrame(ISimulationView view)
        {
            if (_instances.OnFrame(view)) _sent.Clear();   // a wiped world: forget what was sent (the instances are deleted)
        }

        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FlightSegment>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<FlightSegment>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<FlightSegment>(e);
                if (r.OriginNode != 0 || _sent.Contains(e)) continue;
                int seq = _next++;
                _instances.Write(((long)_node << 32) | (uint)seq, ToSample(_node, seq, in r));
                _sent.Add(e);
                SentSampleCount++;
            }
            if (_sent.Count > 4096) PruneSent(repo);   // bounded: a dead record entity is forgotten
        }

        /// <summary>Its OWN method: a lambda capturing <c>repo</c> inside <c>ScanState</c> would allocate its closure on every tick.</summary>
        private void PruneSent(EntityRepository repo) => _sent.RemoveWhere(x => !repo.IsAlive(x));

        /// <summary>The wire form (the test seam).</summary>
        internal static FlightSegmentWire ToSample(int node, int seq, in FlightSegment r)
        {
            int n = r.Count;
            var t = new List<float>(n); var x = new List<float>(n); var y = new List<float>(n); var alt = new List<float>(n); var packed = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                var p = r.At(i);
                t.Add(p.T); x.Add(p.X); y.Add(p.Y); alt.Add(p.Alt);
                packed.Add(p.Battery | (p.Link << 8) | (p.Phase << 16) | (p.Events << 24));
            }
            return new FlightSegmentWire { OriginNode = node, RecordSeq = seq, DroneNet = r.DroneNetId, Index = r.Index, Count = r.Count, Origin = r.Origin, T = t, X = x, Y = y, Alt = alt, Packed = packed };
        }

        public void Dispose(int networkEntityId) { }
        public void ReleaseInstance(int networkEntityId, long instanceId) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐⭐ CE-2515 (drone design §9.6) — builds the local COPY of a sealed <see cref="FlightSegment"/> from its wire sample, by key (<see cref="FlightSegment.OriginNode"/> + <see cref="FlightSegment.RecordSeq"/>): a repeated
    /// sample changes nothing (a sealed segment never changes), a sample of THIS node's own id is ignored (one node: no copy), nothing happens while a replay is shown (the replay restores the copies). The copy is created WITH its
    /// final value and never sent on. A COPY — never a second writer of the drone's log (ruling 9).
    /// </summary>
    public sealed class FlightSegmentIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private readonly DdsReader<FlightSegmentWire>? _reader;
        private readonly int _node;
        private readonly HashSet<long> _pending = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<FlightSegmentWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtFlightSegment;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public FlightSegmentIngressTranslator(DdsParticipant? participant, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<FlightSegmentWire>(participant) : null;
            _node = localNodeId;
        }

        public int DiscardIngress() => _reader.DiscardAll();

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_reader is null) return;
            _pending.Clear();   // last frame's creations are in the world now
            bool replay = Fdp.Toolkit.Replay.ReplayState.IsActive(view);
            using var loan = _reader.Take();
            foreach (var sample in loan)
            {
                if (!sample.IsValid || sample.Info.InstanceState != DdsInstanceState.Alive) continue;
                ReceivedSampleCount++;
                if (replay) { DroppedSampleCount++; continue; }
                Apply(sample.Data, cmd, view);
            }
        }

        /// <summary>Applies one sample (the test seam).</summary>
        internal void Apply(in FlightSegmentWire d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (d.OriginNode == _node) return;                                              // one node, no copy
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<FlightSegment>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            long key = ((long)d.OriginNode << 32) | (uint)d.RecordSeq;
            if (Exists(repo, d.OriginNode, d.RecordSeq) || !_pending.Add(key)) return;      // a repeat: the same copy, unchanged; twice in one poll: one copy
            var s = new FlightSegment { DroneNetId = d.DroneNet, Index = d.Index, Count = (byte)Math.Min((int)d.Count, FlightLog.Capacity), Origin = d.Origin, OriginNode = d.OriginNode, RecordSeq = d.RecordSeq };
            int n = Math.Min(Math.Min((int)s.Count, d.T?.Count ?? 0), Math.Min(Math.Min(d.X?.Count ?? 0, d.Y?.Count ?? 0), Math.Min(d.Alt?.Count ?? 0, d.Packed?.Count ?? 0)));
            s.Count = (byte)n;
            ref var ring = ref System.Runtime.CompilerServices.Unsafe.As<FlightPointArray, FlightPoint>(ref s.Points);
            for (int i = 0; i < n; i++)
            {
                int k = d.Packed![i];
                System.Runtime.CompilerServices.Unsafe.Add(ref ring, i) = new FlightPoint
                {
                    T = d.T![i], X = d.X![i], Y = d.Y![i], Alt = d.Alt![i],
                    Battery = (byte)(k & 0xFF), Link = (byte)((k >> 8) & 0xFF), Phase = (byte)((k >> 16) & 0xFF), Events = (byte)((k >> 24) & 0xFF),
                };
            }
            var copy = cmd.CreateEntity();
            cmd.AddComponent(copy, s);
        }

        private bool Exists(EntityRepository repo, int origin, int seq)
        {
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<FlightSegment>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<FlightSegment>(e);
                if (r.OriginNode == origin && r.RecordSeq == seq) return true;
            }
            return false;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
