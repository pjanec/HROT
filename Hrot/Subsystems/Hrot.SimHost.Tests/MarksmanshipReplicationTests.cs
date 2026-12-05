using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Replication.Services;
using Hrot.NED.Descriptors;
using Hrot.Map.Common.Replication.Egress;
using Hrot.Map.Common.Replication.Ingress;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐⭐ CE-3519 (marksmanship design §25 BR-1 … BR-5, BR-8) — a CLOSED <c>AimedShot</c> record and an <c>EngagementFigure</c> row cross to the brain whole and are built there as a local COPY by key: every field of the record, its trace and its references (resolved
    /// through the network ids), idempotent on a repeated sample, one copy for two samples of one poll, ignored from this node's own id, a sample whose target does not exist STILL produces a copy (Null references, the origin network ids kept), nothing during a replay, a copy never sent on, and the egress sends a record ONCE
    /// when it closes (a row when it changes) and allocates nothing when nothing did. 🔴 Red-proof (compiles): the own-node guard dropped ⇒ the fused node builds a second copy ⇒ red.
    /// </summary>
    public sealed class MarksmanshipReplicationTests
    {
        private const int Muscle = 11, Brain = 22;

        private static (EntityRepository World, NetworkEntityMap Map, Entity Man, Entity Target, Entity Device) Node(bool withMan = true)
        {
            var w = new EntityRepository();
            w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<AimedShot>(); w.RegisterComponent<EngagementFigure>();
            var map = new NetworkEntityMap();
            Entity Net(int id) { var e = w.CreateEntity(); w.AddComponent(e, new NetworkIdentity { Value = id }); map.Register(id, e); return e; }
            return (w, map, withMan ? Net(101) : Entity.Null, Net(303), Net(202));
        }

        private static AimedShot ClosedRecord(Entity man, Entity target, Entity device, Entity shooter = default)
        {
            var r = new AimedShot
            {
                Shooter = shooter, Man = man, Device = device, Target = target, FiredAt = (SimInstant)12.34, Start = new Vector3(1f, 2f, 1.7f), LastSampleT = 12.9,
                Outcome = AimedShotOutcome.Hit, Open = 0, ShotIndex = 7, FaceX = -57, FaceY = 31, Zone = 3, Score = 9, OffFace = 0b101, Steadiness = 1.5f, Exposure = 4, ReactionTime = 1.25f, Stance = 2,
                HitPart = 5, HitX = 100, HitY = -200, HitZ = 300, HitFace = 1, Range = 24.5f, PlaneOrigin = new Vector3(5f, 6f, 1.18f), Episode = new EpisodeId(Guid.NewGuid()),
                PlaneW = 2500, PlaneH = 2400,   // ⭐ CE-4828 — the figure plane's size, mm
                RequestId = 4711, BurstIndex = 3,   // ⭐ CE-3533 (§26 D-2) — the shot's identity: the muscle's shot rows find the brain's copy by it
            };
            var xy = new short[] { 1, 2, 3, 4, -5, -6 };
            r.SetTrace(3, xy, 0b101);
            return r;
        }

        private static void Ingest(AimedShotRecordIngressTranslator ing, in AimedShotRecordWire s, EntityRepository w)
        {
            using var cmd = new EntityCommandBuffer(); ing.Apply(in s, cmd, w); cmd.Playback(w);
        }

        private static int Copies(EntityRepository w) { int n = 0; foreach (var e in w.Query().With<AimedShot>().Build()) if (w.GetComponentRO<AimedShot>(e).OriginNode != 0) n++; return n; }

        [Fact]
        public void AClosedRecord_RoundTripsTheWire_EveryFieldTheTraceAndTheResolvedReferences()
        {
            var (muscle, _, man, target, device) = Node();
            var rec = ClosedRecord(man, target, device);
            var sample = AimedShotRecordEgressTranslator.ToSample(Muscle, 5, in rec, 0, 101, 202, 303);
            var (brain, map, bman, btarget, bdevice) = Node();
            using (muscle) using (brain)
            {
                Ingest(new AimedShotRecordIngressTranslator(null, map, Brain), in sample, brain);
                Assert.Equal(1, Copies(brain));
                AimedShot got = default;
                foreach (var e in brain.Query().With<AimedShot>().Build()) if (brain.GetComponentRO<AimedShot>(e).OriginNode != 0) got = brain.GetComponentRO<AimedShot>(e);
                Assert.Equal((bman, btarget, bdevice), (got.Man, got.Target, got.Device));               // the references, resolved on the brain
                Assert.Equal((Muscle, 5, (byte)0), (got.OriginNode, got.RecordSeq, got.Open));
                Assert.Equal(((double)rec.FiredAt, rec.LastSampleT, rec.Start), ((double)got.FiredAt, got.LastSampleT, got.Start));
                Assert.Equal((rec.Outcome, rec.ShotIndex, rec.FaceX, rec.FaceY, rec.Zone, rec.Score, rec.OffFace), (got.Outcome, got.ShotIndex, got.FaceX, got.FaceY, got.Zone, got.Score, got.OffFace));
                Assert.Equal((rec.Steadiness, rec.Exposure, rec.ReactionTime, rec.Stance, rec.Range), (got.Steadiness, got.Exposure, got.ReactionTime, got.Stance, got.Range));
                Assert.Equal((rec.HitPart, rec.HitX, rec.HitY, rec.HitZ, rec.HitFace, rec.PlaneOrigin, rec.Episode), (got.HitPart, got.HitX, got.HitY, got.HitZ, got.HitFace, got.PlaneOrigin, got.Episode));
                Assert.Equal((rec.PlaneW, rec.PlaneH), (got.PlaneW, got.PlaneH));   // ⭐ CE-4828 — 252 appends the plane's size
                Assert.Equal((short)2500, got.PlaneW);
                Assert.Equal(rec.Points, got.Points);
                Assert.Equal((rec.RequestId, rec.BurstIndex), (got.RequestId, got.BurstIndex));   // ⭐ CE-3533 — 251 appends the shot
                for (int i = 0; i < rec.Points; i++) Assert.Equal((rec.PointAt(i).X, rec.PointAt(i).Y), (got.PointAt(i).X, got.PointAt(i).Y));   // the trace, point for point
            }
        }

        [Fact]
        public void ARepeatedSample_ChangesNothing_TwoInOnePollMakeOneCopy_OwnNodeIsIgnored_AnUnresolvedTargetIsStillBuilt_WithItsOriginIds()
        {
            var (muscle, _, man, target, device) = Node();
            var rec = ClosedRecord(man, target, device);
            var sample = AimedShotRecordEgressTranslator.ToSample(Muscle, 5, in rec, 0, 101, 202, 303);
            var (brain, map, _, _, _) = Node();
            using (muscle) using (brain)
            {
                var ing = new AimedShotRecordIngressTranslator(null, map, Brain);
                using (var cmd = new EntityCommandBuffer()) { ing.Apply(in sample, cmd, brain); ing.Apply(in sample, cmd, brain); cmd.Playback(brain); }
                Assert.Equal(1, Copies(brain));                                          // two samples of one poll: one copy
                Ingest(ing, in sample, brain); Ingest(ing, in sample, brain);
                Assert.Equal(1, Copies(brain));                                          // a repeat: the same copy, updated
                var own = AimedShotRecordEgressTranslator.ToSample(Brain, 9, in rec, 0, 101, 202, 303);
                Ingest(ing, in own, brain);
                Assert.Equal(1, Copies(brain));                                          // BR-5: this node's own sample builds nothing
                var gone = AimedShotRecordEgressTranslator.ToSample(Muscle, 6, in rec, 0, 101, 202, 999);   // a target the brain has not got (§24: a late brain meets the record after the course removed it)
                Ingest(ing, in gone, brain);
                Assert.Equal((2, 1L), (Copies(brain), ing.UnresolvedTargetCount));        // STILL built — the records outlive the course
                AimedShot lone = default; foreach (var e in brain.Query().With<AimedShot>().Build()) if (brain.GetComponentRO<AimedShot>(e).RecordSeq == 6) lone = brain.GetComponentRO<AimedShot>(e);
                Assert.True(lone.Target.IsNull);                                           // unresolved stays Null …
                Assert.Equal((999, 101, 202), (lone.TargetNet, lone.ManNet, lone.DeviceNet));   // … and the origin network ids are kept, so a reader can still group by the target
                Assert.Equal((rec.Outcome, rec.Zone, rec.HitPart), (lone.Outcome, lone.Zone, lone.HitPart));   // and every other field is there
            }
        }

        [Fact]
        public void ARow_RoundTripsTheWire_IsUpdatedByKey_AndIgnoredFromItsOwnNode()
        {
            var (muscle, _, _, figure, _) = Node();
            var row = new EngagementFigure { Figure = figure, Name = new FixedString32("Enemy 2"), Site = 7, NoShoot = 0, FirstSeenAt = (SimInstant)22.1, DownAt = (SimInstant)EngagementFigure.None, Episode = new EpisodeId(Guid.NewGuid()), Kind = EngagementFigure.KindVehicle };
            for (int i = 0; i < 70; i++) row.AddPath(i * 1.5, 100f + i, -50f - i * 2f);   // ⭐ CE-4828 — a wrapped path ring (70 taken, the newest 64 kept)
            var (brain, map, _, bfigure, _) = Node();
            using (muscle) using (brain)
            {
                var ing = new EngagementFigureRowIngressTranslator(null, map, Brain);
                void Ingest2(in EngagementFigureRowWire s) { using var cmd = new EntityCommandBuffer(); ing.Apply(in s, cmd, brain); cmd.Playback(brain); }
                EngagementFigure Only() { EngagementFigure g = default; int n = 0; foreach (var e in brain.Query().With<EngagementFigure>().Build()) if (brain.GetComponentRO<EngagementFigure>(e).OriginNode != 0) { g = brain.GetComponentRO<EngagementFigure>(e); n++; } Assert.Equal(1, n); return g; }
                Ingest2(EngagementFigureRowEgressTranslator.ToSample(Muscle, 3, in row, 303));
                var got = Only();
                Assert.Equal((bfigure, "Enemy 2", 7, (byte)0, 22.1, row.Episode), (got.Figure, got.Name.ToString(), got.Site, got.NoShoot, (double)got.FirstSeenAt, got.Episode));
                Assert.False(got.Down);
                Assert.Equal((EngagementFigure.KindVehicle, row.PathTotal, row.PathCount), (got.Kind, got.PathTotal, got.PathCount));   // ⭐ CE-4828 — Kind and the path ring round-trip
                for (int i = 0; i < row.PathCount; i++) Assert.Equal((row.PathAt(i).At, row.PathAt(i).X, row.PathAt(i).Y), (got.PathAt(i).At, got.PathAt(i).X, got.PathAt(i).Y));
                row.DownAt = (SimInstant)23.3;                                          // he fell: the SAME key updates the copy
                Ingest2(EngagementFigureRowEgressTranslator.ToSample(Muscle, 3, in row, 303)); Ingest2(EngagementFigureRowEgressTranslator.ToSample(Muscle, 3, in row, 303));
                got = Only();
                Assert.Equal(23.3, (double)got.DownAt);
                Ingest2(EngagementFigureRowEgressTranslator.ToSample(Brain, 4, in row, 303));   // BR-5: own node ignored
                Only();
            }
        }

        /// <summary>
        /// ⭐⭐ CE-3525 (§25 BR-7 ON A SPLIT) — <c>EpisodeTag</c> is brain-only (the episode load adds it, removal reads it, no translator carries it), so a MUSCLE stamps an EMPTY Episode on its records and rows. The brain's
        /// ingress then takes the run from ITS OWN tag on the resolved target / figure, or the measure (filtering on the run) finds 0 rounds and the attempt never closes (found by the first <c>mk-grouping-25</c> split run).
        /// A non-empty wire value stays as it is. 🔴 Red-proof: <c>BrainEpisode</c> returning the wire value ⇒ the copies have no Episode ⇒ red.
        /// </summary>
        [Fact]
        public void AnEmptyEpisodeSample_TakesTheBrainsOwnTagOnTheTargetAndTheFigure_ANonEmptyOneIsKept()
        {
            var (brain, map, _, btarget, _) = Node();
            using (brain)
            {
                brain.RegisterComponent<EpisodeTag>();
                var mine = new EpisodeId(Guid.NewGuid());
                brain.AddComponent(btarget, new EpisodeTag { EpisodeId = mine });
                // a record from a muscle that stamps nothing
                var rec = ClosedRecord(Entity.Null, Entity.Null, Entity.Null); rec.Episode = EpisodeId.Empty;
                var s1 = AimedShotRecordEgressTranslator.ToSample(Muscle, 1, in rec, 0, 0, 0, 303);
                Ingest(new AimedShotRecordIngressTranslator(null, map, Brain), in s1, brain);
                // one that already knows its run (all-in-one, or a muscle that does)
                var other = new EpisodeId(Guid.NewGuid()); rec.Episode = other;
                var s2 = AimedShotRecordEgressTranslator.ToSample(Muscle, 2, in rec, 0, 0, 0, 303);
                Ingest(new AimedShotRecordIngressTranslator(null, map, Brain), in s2, brain);
                var seen = new Dictionary<int, EpisodeId>();
                foreach (var e in brain.Query().With<AimedShot>().Build()) { var r = brain.GetComponentRO<AimedShot>(e); if (r.OriginNode != 0) seen[r.RecordSeq] = r.Episode; }
                Assert.Equal(mine, seen[1]);    // the brain's tag on the resolved target
                Assert.Equal(other, seen[2]);   // a non-empty wire value is kept
                // the row, the same rule
                var row = new EngagementFigure { Figure = Entity.Null, Name = new FixedString32("E"), DownAt = (SimInstant)EngagementFigure.None, Episode = EpisodeId.Empty };
                var ing = new EngagementFigureRowIngressTranslator(null, map, Brain);
                using (var cmd = new EntityCommandBuffer()) { ing.Apply(EngagementFigureRowEgressTranslator.ToSample(Muscle, 3, in row, 303), cmd, brain); cmd.Playback(brain); }
                EpisodeId rowEpisode = default;
                foreach (var e in brain.Query().With<EngagementFigure>().Build()) if (brain.GetComponentRO<EngagementFigure>(e).OriginNode != 0) rowEpisode = brain.GetComponentRO<EngagementFigure>(e).Episode;
                Assert.Equal(mine, rowEpisode);
            }
        }

        [Fact]
        public void TheEgress_SendsAClosedRecordOnce_NeverACopy_NeverAnOpenOne_AndAChangedRowOnce_AllocatingNothingWhenNothingChanged()
        {
            var (w, _, man, target, device) = Node();
            using (w)
            {
                var eg = new AimedShotRecordEgressTranslator(null, Muscle); var rg = new EngagementFigureRowEgressTranslator(null, Muscle);
                var open = ClosedRecord(man, target, device); open.Open = 1; var openE = w.CreateEntity(); w.AddComponent(openE, open);
                var closed = ClosedRecord(man, target, device); var closedE = w.CreateEntity(); w.AddComponent(closedE, closed);
                var copy = ClosedRecord(man, target, device); copy.OriginNode = 99; copy.RecordSeq = 1; w.AddComponent(w.CreateEntity(), copy);
                var row = new EngagementFigure { Figure = target, Name = new FixedString32("E"), Site = 7, FirstSeenAt = (SimInstant)1, DownAt = (SimInstant)EngagementFigure.None };
                var rowE = w.CreateEntity(); w.AddComponent(rowE, row);
                eg.ScanAndPublish(w); eg.ScanAndPublish(w); rg.ScanAndPublish(w); rg.ScanAndPublish(w);
                Assert.Equal((1L, 1L), (eg.SentSampleCount, rg.SentSampleCount));       // the closed record once; not the open one, not the copy; the row once
                w.GetComponentRW<AimedShot>(openE).Open = 0; eg.ScanAndPublish(w);
                Assert.Equal(2L, eg.SentSampleCount);                                    // the open one, once it closes
                w.GetComponentRW<EngagementFigure>(rowE).DownAt = (SimInstant)5; rg.ScanAndPublish(w);
                Assert.Equal(2L, rg.SentSampleCount);                                    // a change: sent again
                for (int i = 0; i < 300; i++) { eg.ScanAndPublish(w); rg.ScanAndPublish(w); }   // warm
                long Window(Action scan) { long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 1000; i++) scan(); return GC.GetAllocatedBytesForCurrentThread() - before; }
                Action recordScan = () => eg.ScanAndPublish(w), rowScan = () => rg.ScanAndPublish(w);
                Window(recordScan); Window(rowScan);
                long r1 = Window(recordScan), r2 = Window(recordScan), q1 = Window(rowScan), q2 = Window(rowScan);
                Assert.True(r2 == 0 && q2 == 0, $"steady scans allocated record {r1} / {r2} B, row {q1} / {q2} B (the first of each pair may carry a one-off; the second must be 0)");
            }
        }
    
        /// <summary>
        /// ⭐ FC-8 / B-6 (CE-4824; fire-control design §4 module diagram) — the row's TRACKING RING crosses the wire: the copy a station on ANOTHER node builds reads the same ring as its original (<c>TrackTotal</c>, the retained samples oldest first, each time and angle), also after
        /// the ring has wrapped (70 samples taken, 64 kept). A tracking sample is a CHANGE: the egress sends the row again when <c>TrackTotal</c> moved and sends nothing while it stands still. 🔴 Red-proof (compiles): the ingress not calling <c>SetTrack</c> ⇒ the copy's ring is empty ⇒ red.
        /// </summary>
        [Fact]
        public void FC8_ARowsTrackingRing_RoundTripsTheWire_WrappedToo_AndAGrowingRingIsSentAgain()
        {
            var (muscle, _, _, figure, _) = Node();
            var row = new EngagementFigure { Figure = figure, Name = new FixedString32("Truck 1"), Site = 7, FirstSeenAt = (SimInstant)22.1, DownAt = (SimInstant)EngagementFigure.None };
            for (int i = 0; i < 70; i++) row.AddTrack(30d + i * 0.25, 10f + i * 0.5f);   // sample i = 10 + 0.5 i mrad at 30 + 0.25 i s
            row.UpdateExposure(true, 30d); row.UpdateExposure(false, 35d); row.UpdateExposure(true, 40d);   // FC-6: a closed window and an open one
            var (brain, map, _, _, _) = Node();
            using (muscle) using (brain)
            {
                var ing = new EngagementFigureRowIngressTranslator(null, map, Brain);
                using (var cmd = new EntityCommandBuffer()) { ing.Apply(EngagementFigureRowEgressTranslator.ToSample(Muscle, 3, in row, 303), cmd, brain); cmd.Playback(brain); }
                EngagementFigure got = default; int n = 0;
                foreach (var e in brain.Query().With<EngagementFigure>().Build()) if (brain.GetComponentRO<EngagementFigure>(e).OriginNode != 0) { got = brain.GetComponentRO<EngagementFigure>(e); n++; }
                Assert.Equal(1, n);
                Assert.Equal((70u, 64), (got.TrackTotal, got.TrackCount));
                for (int i = 0; i < 64; i++) Assert.Equal((row.TrackAt(i).At, row.TrackAt(i).Mrad10), (got.TrackAt(i).At, got.TrackAt(i).Mrad10));
                Assert.Equal(10f + 6 * 0.5f, got.TrackAt(0).Mrad10 / 10f, 1);                // the oldest retained is sample 6: 13.0 mrad
                Assert.Equal(row.MeanTrackMrad(), got.MeanTrackMrad(), 3);
                Assert.Equal((2, true, 30d, 35d, 40d), (got.ExposureCount, got.ExposureOpen, (double)got.ExposureAt(0).From, (double)got.ExposureAt(0).To, (double)got.ExposureAt(1).From));   // FC-6: the windows too, the open one still open

                var rg = new EngagementFigureRowEgressTranslator(null, Muscle);
                var rowE = muscle.CreateEntity(); muscle.AddComponent(rowE, row);
                rg.ScanAndPublish(muscle); rg.ScanAndPublish(muscle);
                Assert.Equal(1L, rg.SentSampleCount);                                       // once, and nothing while it stands still
                muscle.GetComponentRW<EngagementFigure>(rowE).AddTrack(48d, 12f); rg.ScanAndPublish(muscle);
                Assert.Equal(2L, rg.SentSampleCount);                                       // a new sample is a change
                muscle.GetComponentRW<EngagementFigure>(rowE).UpdateExposure(false, 49d); rg.ScanAndPublish(muscle);
                Assert.Equal(3L, rg.SentSampleCount);                                       // FC-6: a window closing is a change too
            }
        }
}
}
