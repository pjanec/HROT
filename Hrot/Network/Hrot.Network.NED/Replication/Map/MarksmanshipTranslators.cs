using System;
using System.Collections.Generic;
using Hrot.NED.Descriptors;
using CycloneDDS.Runtime;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Fdp.ModuleHost.Abstractions;

namespace Hrot.Map.Common.Replication.Egress
{
    /// <summary>
    /// ⭐⭐ CE-3519 (marksmanship design §25 BR-1 / BR-2 / BR-5) — publishes each CLOSED <see cref="AimedShot"/> record of THIS node ONCE (<see cref="AimedShot.OriginNode"/> 0: a copy built from the wire is never sent on) as keyed state
    /// (<see cref="AimedShotRecordWire"/>: key = this node + a sequence). The references (shooter, man, device, target) go as NETWORK ids captured the first tick the record is seen — while the target stands: a course stop removes it before the record closes.
    /// A scan allocates nothing when no record closed (cached query, dictionaries that do not grow).
    /// </summary>
    public sealed class AimedShotRecordEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<AimedShotRecordWire> _instances;
        private readonly int _node;
        [Fdp.Core.SessionState("the record key counter, only grows")]
        private int _next = 1;
        [Fdp.Core.ProtocolCache("the references of records still open, forgotten when the instances are (OnFrame)")]
        private readonly Dictionary<Entity, (int Shooter, int Man, int Device, int Target)> _refs = new();   // taken while the record is OPEN
        [Fdp.Core.ProtocolCache("records already sent, forgotten when the instances are (OnFrame)")]
        private readonly HashSet<Entity> _sent = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<AimedShotRecordWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtAimedShotRecord;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public AimedShotRecordEgressTranslator(DdsParticipant? participant, int localNodeId)
        {
            _node = localNodeId;
            _instances = new(participant is not null ? new DdsWriter<AimedShotRecordWire>(participant) : null,
                static key => new AimedShotRecordWire { OriginNode = (int)(key >> 32), RecordSeq = (int)(key & 0xFFFFFFFF) });
        }

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view) { BeginFrame(view); ScanState(view, offFrame: false); }

        public void BeginFrame(ISimulationView view)
        {
            if (_instances.OnFrame(view)) { _refs.Clear(); _sent.Clear(); }   // a wiped world: forget what was sent (the instances are deleted)
        }

        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AimedShot>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<AimedShot>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<AimedShot>(e);
                if (r.OriginNode != 0 || _sent.Contains(e)) continue;
                if (r.Open != 0)
                {
                    if (!_refs.ContainsKey(e)) _refs[e] = (NetId(repo, r.Shooter), NetId(repo, r.Man), NetId(repo, r.Device), NetId(repo, r.Target));   // while the target still stands
                    continue;
                }
                if (r.Outcome == AimedShotOutcome.Pending) continue;
                if (!_refs.TryGetValue(e, out var refs)) refs = (NetId(repo, r.Shooter), NetId(repo, r.Man), NetId(repo, r.Device), NetId(repo, r.Target));
                int seq = _next++;
                _instances.Write(((long)_node << 32) | (uint)seq, ToSample(_node, seq, in r, refs.Shooter, refs.Man, refs.Device, refs.Target));
                _sent.Add(e); _refs.Remove(e);
                SentSampleCount++;
            }
            if (_sent.Count > 4096) PruneSent(repo);   // bounded: a dead record entity is forgotten
        }

        /// <summary>Its OWN method: a lambda capturing <c>repo</c> inside <c>ScanState</c> made the compiler allocate its closure at the method's entry, on EVERY tick (measured: 24 B / tick).</summary>
        private void PruneSent(EntityRepository repo) => _sent.RemoveWhere(x => !repo.IsAlive(x));

        private static int NetId(EntityRepository repo, Entity e) => !e.IsNull && repo.IsAlive(e) && repo.HasComponent<NetworkIdentity>(e) ? repo.GetComponentRO<NetworkIdentity>(e).Value : 0;

        /// <summary>The wire form (the test seam).</summary>
        internal static AimedShotRecordWire ToSample(int node, int seq, in AimedShot r, int shooterNet, int manNet, int deviceNet, int targetNet)
        {
            var trace = new List<short>(r.Points * 2);
            for (int i = 0; i < r.Points; i++) { var p = r.PointAt(i); trace.Add(p.X); trace.Add(p.Y); }
            var g = r.Episode.Value.ToByteArray();
            return new AimedShotRecordWire
            {
                OriginNode = node, RecordSeq = seq, ShooterNet = shooterNet, ManNet = manNet, DeviceNet = deviceNet, TargetNet = targetNet,
                FiredAt = (double)r.FiredAt, LastSampleT = r.LastSampleT, StartX = r.Start.X, StartY = r.Start.Y, StartZ = r.Start.Z,
                Outcome = r.Outcome, Points = r.Points, ShotIndex = r.ShotIndex, Stance = r.Stance, HitPart = r.HitPart, HitFace = r.HitFace,
                FaceX = r.FaceX, FaceY = r.FaceY, Zone = r.Zone, Score = r.Score, HitX = r.HitX, HitY = r.HitY, HitZ = r.HitZ, OffFace = r.OffFace,
                Steadiness = r.Steadiness, ReactionTime = r.ReactionTime, Range = r.Range, PlaneX = r.PlaneOrigin.X, PlaneY = r.PlaneOrigin.Y, PlaneZ = r.PlaneOrigin.Z,
                Exposure = r.Exposure, EpisodeHi = BitConverter.ToInt64(g, 0), EpisodeLo = BitConverter.ToInt64(g, 8), Trace = trace,
                RequestId = r.RequestId, BurstIndex = r.BurstIndex,   // ⭐ CE-3533 — the shot
                PlaneW = r.PlaneW, PlaneH = r.PlaneH,   // ⭐ CE-4828
            };
        }

        public void Dispose(int networkEntityId) { }
        public void ReleaseInstance(int networkEntityId, long instanceId) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }

    /// <summary>
    /// ⭐⭐ CE-3519 (§25 BR-1 / BR-2 / BR-5) — publishes each <see cref="EngagementFigure"/> ROW of THIS node (<c>OriginNode</c> 0) as keyed state (<see cref="EngagementFigureRowWire"/>) when it CHANGES (created, seen, down). The figure's network id is
    /// remembered from the first tick (the figure is removed with the course; the row stays, unchanged). A scan allocates nothing when no row changed.
    /// </summary>
    public sealed class EngagementFigureRowEgressTranslator : IDescriptorTranslator, Fdp.Network.Cyclone.Egress.IOffFrameEgress
    {
        private readonly Fdp.Network.Cyclone.Translators.PublishedInstances<EngagementFigureRowWire> _instances;
        private readonly int _node;
        [Fdp.Core.SessionState("the record key counter, only grows")]
        private int _next = 1;
        [Fdp.Core.ProtocolCache("what was last sent per row, forgotten when the instances are (OnFrame)")]
        private readonly Dictionary<Entity, (int Seq, int FigureNet, double Seen, double Down, uint Track, int Expo, uint Path)> _rows = new();   // what was last SENT: a row is compared to it, no sample is built for an unchanged one
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EngagementFigureRowWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtEngagementFigureRow;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Egress;

        public EngagementFigureRowEgressTranslator(DdsParticipant? participant, int localNodeId)
        {
            _node = localNodeId;
            _instances = new(participant is not null ? new DdsWriter<EngagementFigureRowWire>(participant) : null,
                static key => new EngagementFigureRowWire { OriginNode = (int)(key >> 32), RowSeq = (int)(key & 0xFFFFFFFF) });
        }

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view) { }

        public void ScanAndPublish(ISimulationView view) { BeginFrame(view); ScanState(view, offFrame: false); }

        public void BeginFrame(ISimulationView view)
        {
            if (_instances.OnFrame(view)) _rows.Clear();
        }

        public void ScanState(ISimulationView view, bool offFrame)
        {
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<EngagementFigure>()) return;
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<EngagementFigure>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<EngagementFigure>(e);
                if (r.OriginNode != 0) continue;
                bool fresh = !_rows.TryGetValue(e, out var known);
                if (fresh) known = (_next++, 0, double.NaN, double.NaN, 0u, -1, 0u);
                int figNet = known.FigureNet != 0 ? known.FigureNet
                    : !r.Figure.IsNull && repo.IsAlive(r.Figure) && repo.HasComponent<NetworkIdentity>(r.Figure) ? repo.GetComponentRO<NetworkIdentity>(r.Figure).Value : 0;
                double seen = r.FirstSeenAt, down = r.DownAt;
                if (!fresh && figNet == known.FigureNet && seen == known.Seen && down == known.Down && r.TrackTotal == known.Track && ExposureSignature(in r) == known.Expo && r.PathTotal == known.Path) continue;   // unchanged: nothing is built, nothing allocated (the name, site, no-shoot and run never change after the row is made)
                long key = ((long)_node << 32) | (uint)known.Seq;
                _instances.Write(key, ToSample(_node, known.Seq, in r, figNet));
                _rows[e] = (known.Seq, figNet, seen, down, r.TrackTotal, ExposureSignature(in r), r.PathTotal);
                SentSampleCount++;
            }
        }

        /// <summary>The wire form (the test seam).</summary>
        internal static EngagementFigureRowWire ToSample(int node, int seq, in EngagementFigure r, int figureNet)
        {
            var g = r.Episode.Value.ToByteArray();
            return new EngagementFigureRowWire
            {
                OriginNode = node, RowSeq = seq, FigureNet = figureNet, Site = r.Site, NoShoot = r.NoShoot, FirstSeenAt = (double)r.FirstSeenAt, DownAt = (double)r.DownAt,
                EpisodeHi = BitConverter.ToInt64(g, 0), EpisodeLo = BitConverter.ToInt64(g, 8), Name = r.Name.ToString(),
                TrackTotal = r.TrackTotal, TrackAt = TrackAtOf(in r), TrackMrad10 = TrackMradOf(in r), ExposureFrom = ExposureOf(in r, true), ExposureTo = ExposureOf(in r, false),
                Kind = r.Kind, PathTotal = r.PathTotal, PathAt = PathOf(in r, 0), PathX = PathOf(in r, 1), PathY = PathOf(in r, 2),   // ⭐ CE-4828
            };
        }

        /// <summary>⭐ FC-6 — what changes when a window opens or closes: the count and whether the newest is open.</summary>
        private static int ExposureSignature(in EngagementFigure r) => r.ExposureCount * 2 + (r.ExposureOpen ? 1 : 0);
        private static List<double> ExposureOf(in EngagementFigure r, bool from) { var l = new List<double>(r.ExposureCount); for (int i = 0; i < r.ExposureCount; i++) l.Add(from ? r.ExposureAt(i).From : r.ExposureAt(i).To); return l; }

        /// <summary>⭐ FC-8 — the retained tracking samples, oldest first, as the wire carries them (built only when the row changed: a steady row sends nothing).</summary>
        private static List<float> TrackAtOf(in EngagementFigure r) { var l = new List<float>(r.TrackCount); for (int i = 0; i < r.TrackCount; i++) l.Add(r.TrackAt(i).At); return l; }
        /// <summary>⭐ CE-4828 — the retained path samples, oldest first: <paramref name="field"/> 0 = At, 1 = X, 2 = Y (built only when the row changed, like the track's lists).</summary>
        private static List<float> PathOf(in EngagementFigure r, int field) { var l = new List<float>(r.PathCount); for (int i = 0; i < r.PathCount; i++) { var p = r.PathAt(i); l.Add(field == 0 ? p.At : field == 1 ? p.X : p.Y); } return l; }
        private static List<short> TrackMradOf(in EngagementFigure r) { var l = new List<short>(r.TrackCount); for (int i = 0; i < r.TrackCount; i++) l.Add(r.TrackAt(i).Mrad10); return l; }

        public void Dispose(int networkEntityId) { }
        public void ReleaseInstance(int networkEntityId, long instanceId) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
    }
}

namespace Hrot.Map.Common.Replication.Ingress
{
    /// <summary>
    /// ⭐⭐ CE-3519 (§25 BR-3 / BR-5 / BR-8) — builds (or updates) the brain's local COPY of a closed <see cref="AimedShot"/> record from its wire sample, by key (<see cref="AimedShot.OriginNode"/> + <see cref="AimedShot.RecordSeq"/>): a repeated sample
    /// changes nothing, a sample of THIS node's own id is ignored (one node: no copy), nothing happens while a replay is shown. The references resolve through the <see cref="NetworkEntityMap"/>; a sample whose references do not resolve here is STILL built (§24: the records outlive the course; the unresolved ones stay <c>Entity.Null</c> and the origin network ids are kept on the copy; counted).
    /// A COPY — never a second <c>AimedShotSystem</c> (ruling 9).
    /// </summary>
    public sealed class AimedShotRecordIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private readonly DdsReader<AimedShotRecordWire>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly int _node;
        [Fdp.Core.FrameScratch("the keys created in this poll: cleared at the top of each poll")]
        private readonly HashSet<long> _pending = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<AimedShotRecordWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtAimedShotRecord;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public long UnresolvedTargetCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public AimedShotRecordIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<AimedShotRecordWire>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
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
                if (replay) { DroppedSampleCount++; continue; }   // BR-8: the replay restores the copies; nothing is written meanwhile
                Apply(sample.Data, cmd, view);
            }
        }

        /// <summary>Applies one sample (the test seam).</summary>
        internal void Apply(in AimedShotRecordWire d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (d.OriginNode == _node) return;                                              // BR-5: one node, no copy
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<AimedShot>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            long key = ((long)d.OriginNode << 32) | (uint)d.RecordSeq;
            Entity target = Resolve(d.TargetNet, view);
            if (target.IsNull) UnresolvedTargetCount++;   // ⭐ §24 / BR-4: the record is built ANYWAY — a late or restarted brain meets it after the course removed the target; the origin ids below let a reader still group by the target
            var s = new AimedShot
            {
                Shooter = Resolve(d.ShooterNet, view), Man = Resolve(d.ManNet, view), Device = Resolve(d.DeviceNet, view), Target = target,
                FiredAt = (SimInstant)d.FiredAt, LastSampleT = d.LastSampleT, Start = new System.Numerics.Vector3(d.StartX, d.StartY, d.StartZ),
                Outcome = d.Outcome, Open = 0, ShotIndex = d.ShotIndex, Stance = d.Stance, HitPart = d.HitPart, HitFace = d.HitFace,
                FaceX = d.FaceX, FaceY = d.FaceY, Zone = d.Zone, Score = d.Score, HitX = d.HitX, HitY = d.HitY, HitZ = d.HitZ,
                Steadiness = d.Steadiness, ReactionTime = d.ReactionTime, Range = d.Range, PlaneOrigin = new System.Numerics.Vector3(d.PlaneX, d.PlaneY, d.PlaneZ),
                Exposure = d.Exposure, Episode = BrainEpisode(EpisodeOf(d.EpisodeHi, d.EpisodeLo), target, repo), OriginNode = d.OriginNode, RecordSeq = d.RecordSeq,
                ShooterNet = d.ShooterNet, ManNet = d.ManNet, DeviceNet = d.DeviceNet, TargetNet = d.TargetNet,
                RequestId = d.RequestId, BurstIndex = d.BurstIndex,   // ⭐ CE-3533 — the shot: the muscle's shot row finds its record by it
                PlaneW = d.PlaneW, PlaneH = d.PlaneH,   // ⭐ CE-4828
            };
            int n = d.Trace?.Count ?? 0;
            if (n > 0) { var xy = new short[n]; d.Trace!.CopyTo(xy); s.SetTrace(n / 2, xy, d.OffFace); } else s.OffFace = d.OffFace;
            if (Find(repo, d.OriginNode, d.RecordSeq) is { } existing && !existing.IsNull)   // a repeated sample: the same copy
            {
                if (s.Episode.Equals(EpisodeId.Empty)) s.Episode = repo.GetComponentRO<AimedShot>(existing).Episode;   // the target is gone now: the run stamped at first sight stays
                cmd.SetComponent(existing, s); return;
            }
            if (!_pending.Add(key)) return;                                                  // twice in one poll: one copy
            var copy = cmd.CreateEntity();
            cmd.AddComponent(copy, s);
        }

        private Entity? Find(EntityRepository repo, int origin, int seq)
        {
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<AimedShot>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<AimedShot>(e);
                if (r.OriginNode == origin && r.RecordSeq == seq) return e;
            }
            return null;
        }

        private Entity Resolve(int netId, ISimulationView view) => netId != 0 && _entityMap.TryGetEntity(netId, out var e) && view.IsAlive(e) ? e : Entity.Null;

        /// <summary>
        /// ⭐ CE-3525 (§25 BR-7 on a split) — the run scope is a BRAIN concept (<c>EpisodeTag</c> is added by the brain's episode load and is never replicated: removal stays brain-only). A muscle stamps nothing, so a sample
        /// with an EMPTY episode takes the brain's own tag on the resolved target / figure at receive time; a non-empty wire value (the all-in-one node, a muscle that knows it) is kept.
        /// ⚠ Known limit: a late-joining brain whose target is already gone gets no Episode — a live evaluation never needs that copy.
        /// </summary>
        internal static EpisodeId BrainEpisode(EpisodeId wire, Entity resolved, EntityRepository repo)
            => !wire.Equals(EpisodeId.Empty) || resolved.IsNull || !repo.IsAlive(resolved) || !repo.IsComponentTypeRegistered<EpisodeTag>() || !repo.HasComponent<EpisodeTag>(resolved)
                ? wire : repo.GetComponentRO<EpisodeTag>(resolved).EpisodeId;

        internal static EpisodeId EpisodeOf(long hi, long lo)
        {
            var b = new byte[16]; BitConverter.GetBytes(hi).CopyTo(b, 0); BitConverter.GetBytes(lo).CopyTo(b, 8);
            return new EpisodeId(new Guid(b));
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }

    /// <summary>
    /// ⭐⭐ CE-3519 (§25 BR-3 / BR-5 / BR-8) — builds or updates the brain's local COPY of an <see cref="EngagementFigure"/> row from its wire sample, by key (<c>OriginNode</c> + <c>RowSeq</c>): idempotent, own node ignored, nothing during a replay. The figure resolves
    /// through the <see cref="NetworkEntityMap"/>; the row is built even when the figure is already gone here (its <c>Figure</c> stays null: the records name the figure by the same network id, so a row is a row for the lane; see <c>UnresolvedFigureCount</c>).
    /// </summary>
    public sealed class EngagementFigureRowIngressTranslator : IDescriptorTranslator, IDiscardableIngress
    {
        private readonly DdsReader<EngagementFigureRowWire>? _reader;
        private readonly NetworkEntityMap _entityMap;
        private readonly int _node;
        [Fdp.Core.FrameScratch("the keys created in this poll: cleared at the top of each poll")]
        private readonly HashSet<long> _pending = new();
        private EntityRepository? _queryWorld;
        private EntityQuery? _query;

        public string TopicName { get; } = CycloneDDS.Schema.DdsTopicName.Of<EngagementFigureRowWire>();
        public long DescriptorOrdinal => (long)EDescriptorType.dtEngagementFigureRow;
        public long ReceivedSampleCount { get; private set; }
        public long SentSampleCount { get; private set; }
        public long DroppedSampleCount { get; private set; }
        public long UnresolvedFigureCount { get; private set; }
        public TranslatorDirection Direction => TranslatorDirection.Ingress;

        public EngagementFigureRowIngressTranslator(DdsParticipant? participant, NetworkEntityMap entityMap, int localNodeId)
        {
            _reader = participant is not null ? new DdsReader<EngagementFigureRowWire>(participant) : null;
            _entityMap = entityMap ?? throw new ArgumentNullException(nameof(entityMap));
            _node = localNodeId;
        }

        public int DiscardIngress() => _reader.DiscardAll();

        public void PollIngress(IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (_reader is null) return;
            _pending.Clear();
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
        internal void Apply(in EngagementFigureRowWire d, IEntityCommandBuffer cmd, ISimulationView view)
        {
            if (d.OriginNode == _node) return;
            if (view is not EntityRepository repo || !repo.IsComponentTypeRegistered<EngagementFigure>()) return;
            if (Fdp.Toolkit.Replay.ReplayState.IsActive(view)) return;
            long key = ((long)d.OriginNode << 32) | (uint)d.RowSeq;
            Entity figure = d.FigureNet != 0 && _entityMap.TryGetEntity(d.FigureNet, out var fe) && view.IsAlive(fe) ? fe : Entity.Null;
            if (figure.IsNull) UnresolvedFigureCount++;
            var row = new EngagementFigure
            {
                Figure = figure, Name = new FixedString32(d.Name ?? ""), Site = d.Site, NoShoot = d.NoShoot, Kind = d.Kind,
                FirstSeenAt = (SimInstant)d.FirstSeenAt, DownAt = (SimInstant)d.DownAt, Episode = AimedShotRecordIngressTranslator.BrainEpisode(AimedShotRecordIngressTranslator.EpisodeOf(d.EpisodeHi, d.EpisodeLo), figure, repo),
                OriginNode = d.OriginNode, RowSeq = d.RowSeq, FigureNet = d.FigureNet,
            };
            row.SetExposure(d.ExposureFrom is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.ExposureFrom), d.ExposureTo is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.ExposureTo));   // ⭐ FC-6
            row.SetTrack(d.TrackTotal, d.TrackAt is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.TrackAt), d.TrackMrad10 is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.TrackMrad10));   // ⭐ FC-8 — the copy's ring reads as the original's
            row.SetPath(d.PathTotal, d.PathAt is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.PathAt), d.PathX is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.PathX), d.PathY is null ? default : System.Runtime.InteropServices.CollectionsMarshal.AsSpan(d.PathY));   // ⭐ CE-4828
            if (Find(repo, d.OriginNode, d.RowSeq) is { } existing && !existing.IsNull)
            {
                if (figure.IsNull) row.Figure = repo.GetComponentRO<EngagementFigure>(existing).Figure;   // an update after the figure is gone keeps the one it had
                if (row.Episode.Equals(EpisodeId.Empty)) row.Episode = repo.GetComponentRO<EngagementFigure>(existing).Episode;   // …and the run it was stamped with
                cmd.SetComponent(existing, row);
                return;
            }
            if (!_pending.Add(key)) return;
            var copy = cmd.CreateEntity();
            cmd.AddComponent(copy, row);
        }

        private Entity? Find(EntityRepository repo, int origin, int seq)
        {
            if (!ReferenceEquals(repo, _queryWorld) || _query is null) { _queryWorld = repo; _query = repo.Query().With<EngagementFigure>().Build(); }
            foreach (var e in _query)
            {
                ref readonly var r = ref repo.GetComponentRO<EngagementFigure>(e);
                if (r.OriginNode == origin && r.RowSeq == seq) return e;
            }
            return null;
        }

        public void ScanAndPublish(ISimulationView view) { }
        public void ApplyToEntity(Entity entity, object data, EntityRepository repo) { }
        public void Dispose(int networkEntityId) { }
    }
}
