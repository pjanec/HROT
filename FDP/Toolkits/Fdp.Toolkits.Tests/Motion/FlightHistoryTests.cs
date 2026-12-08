using System.Collections.Generic;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐ CE-4851 — <see cref="FlightLogs.History"/>, THE one reader of a drone's flight history (the drone debrief page and the editor's combat report read it): the sealed segments in INDEX order, the live tail appended, a gap left as it is,
    /// a duplicate index (a wire copy of a local record) read once. ✅ Red-proof: drop the index sort ⇒ the order rail is red; drop the duplicate skip ⇒ the duplicate rail is red.
    /// </summary>
    public sealed class FlightHistoryTests
    {
        private static FlightSegment Seg(int net, ushort index, double origin, int firstX, int count, int originNode = 0)
        {
            var s = new FlightSegment { DroneNetId = net, Index = index, Count = (byte)count, Origin = origin, OriginNode = originNode, RecordSeq = originNode == 0 ? 0 : 7 };
            for (int i = 0; i < count; i++) s.Points[i] = new FlightPoint { T = i, X = firstX + i, Y = 0f, Alt = 10f, Battery = 90, Link = 100 };
            return s;
        }

        private static EntityRepository World()
        {
            var w = new EntityRepository();
            w.RegisterComponent<FlightSegment>(); w.RegisterComponent<FlightLog>();
            return w;
        }

        private static void Add(EntityRepository w, in FlightSegment s) { var e = w.CreateEntity(); w.AddComponent(e, s); }

        private static List<(double t, FlightPoint p)> Read(EntityRepository w, int net, Entity drone) { var l = new List<(double, FlightPoint)>(); FlightLogs.History(w, net, drone, l); return l; }

        [Fact]
        public void TheSegments_AreReadInIndexOrder_NotInTheOrderTheyWereMade()
        {
            using var w = World();
            Add(w, Seg(5, 1, 100d, 10, 3)); Add(w, Seg(5, 0, 100d, 0, 3)); Add(w, Seg(5, 2, 100d, 20, 2)); Add(w, Seg(9, 0, 50d, 900, 4));   // another drone's record is not read
            var h = Read(w, 5, Entity.Null);
            Assert.Equal(new float[] { 0, 1, 2, 10, 11, 12, 20, 21 }, h.ConvertAll(x => x.p.X).ToArray());
            Assert.Equal(100d, h[0].t); Assert.Equal(102d, h[2].t);   // absolute time = the origin + the point's own time
        }

        [Fact]
        public void TheLiveTail_IsAppendedAfterTheSealedOnes_AndOnlyWhenNotYetSealed()
        {
            using var w = World();
            Add(w, Seg(5, 0, 100d, 0, 3));
            var d = w.CreateEntity();
            var log = new FlightLog { Origin = 100d, Segment = 1, Count = 2 }; log.Points[0] = new FlightPoint { T = 3f, X = 3f }; log.Points[1] = new FlightPoint { T = 4f, X = 4f };
            w.AddComponent(d, log);
            var h = Read(w, 5, d);
            Assert.Equal(new float[] { 0, 1, 2, 3, 4 }, h.ConvertAll(x => x.p.X).ToArray());
            Assert.Equal(104d, h[4].t);
            // the same index already a record (the seal's follow-up has played, the tick has not cleared the log): the tail is not read twice
            Add(w, Seg(5, 1, 100d, 3, 2));
            Assert.Equal(5, Read(w, 5, d).Count);
        }

        [Fact]
        public void AGap_IsNotFilled_AndADuplicateIndex_IsReadOnce_TheLocalRecordFirst()
        {
            using var w = World();
            Add(w, Seg(5, 0, 0d, 0, 2)); Add(w, Seg(5, 2, 0d, 20, 2));                    // index 1 never arrived
            Add(w, Seg(5, 2, 0d, 99, 2, originNode: 3));                                   // a wire copy of segment 2
            Add(w, Seg(5, 1, 0d, 10, 2, originNode: 3));                                   // a wire copy counts when it is the only one
            var h = Read(w, 5, Entity.Null);
            Assert.Equal(new float[] { 0, 1, 10, 11, 20, 21 }, h.ConvertAll(x => x.p.X).ToArray());
            var gap = World(); Add(gap, Seg(5, 0, 0d, 0, 2)); Add(gap, Seg(5, 2, 0d, 20, 2));
            Assert.Equal(new float[] { 0, 1, 20, 21 }, Read(gap, 5, Entity.Null).ConvertAll(x => x.p.X).ToArray());
            gap.Dispose();
        }

        [Fact]
        public void NoRecords_NoDrone_IsAnEmptyHistory()
        {
            using var w = World();
            Assert.Empty(Read(w, 5, Entity.Null));
        }
    }
}
