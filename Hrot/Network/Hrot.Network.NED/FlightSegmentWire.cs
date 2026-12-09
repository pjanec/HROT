using System.Collections.Generic;
using CycloneDDS.Schema;

namespace Hrot.NED.Descriptors
{
    /// <summary>
    /// ⭐⭐ CE-2515 (drone design §9.6) — a SEALED <c>FlightSegment</c> on the wire, keyed by where it was made and its sequence there (NOT by an entity: a record is a state of the exercise, like <see cref="AimedShotRecordWire"/>).
    /// Sent ONCE, when the drone's brain sealed it; every other node builds a local COPY by key (never sent on). Reliable + TransientLocal + KeepLast 1: a late or restarted node still receives every sealed segment. The drone is named by
    /// its NETWORK id; the points travel as parallel lists (the first <c>Count</c> entries): time since <c>Origin</c> (s), ground X, Y, height above the ground (m), and the four small fields packed per point
    /// (<c>battery | link &lt;&lt; 8 | phase &lt;&lt; 16 | events &lt;&lt; 24</c>).
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-flight")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct FlightSegmentWire
    {
        [DdsKey] public int OriginNode;
        [DdsKey] public int RecordSeq;
        public int DroneNet;
        public ushort Index;
        public byte Count;
        public double Origin;
        [DdsManaged] public List<float> T;
        [DdsManaged] public List<float> X;
        [DdsManaged] public List<float> Y;
        [DdsManaged] public List<float> Alt;
        [DdsManaged] public List<int> Packed;
    }
}
