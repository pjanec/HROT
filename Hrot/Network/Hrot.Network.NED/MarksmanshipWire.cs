using System.Collections.Generic;
using CycloneDDS.Schema;

namespace Hrot.NED.Descriptors
{
    /// <summary>
    /// ⭐⭐ CE-3519 (marksmanship design §25 BR-1 / BR-2 / BR-4) — a CLOSED <c>AimedShot</c> record on the wire, keyed by where it was made and its sequence there (NOT by an entity: a record is a state of the exercise, "holes as state", R-164).
    /// Sent ONCE, when it closes, by the node that made it (the Muscle: <c>AimedShotSystem</c> runs there); the brain's ingress builds a local COPY by key. Reliable + TransientLocal + KeepLast 1 (the <c>EntityBrainIntent</c> QoS): a late or restarted brain still
    /// receives every closed record. References travel as NETWORK ids (0 = none) and resolve on the receiving node (BR-4): <c>TargetNet</c> is the scoring face's — or the figure's — network id (a scenario prop is a network entity; measured on the cluster run, §25).
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-marksmanship")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct AimedShotRecordWire
    {
        [DdsKey] public int OriginNode;
        [DdsKey] public int RecordSeq;
        public int ShooterNet, ManNet, DeviceNet, TargetNet;
        public double FiredAt, LastSampleT;
        public float StartX, StartY, StartZ;
        public byte Outcome, Points, ShotIndex, Stance, HitPart, HitFace;
        public short FaceX, FaceY, Zone, Score, HitX, HitY, HitZ;
        public ushort OffFace;
        public float Steadiness, ReactionTime, Range, PlaneX, PlaneY, PlaneZ;
        public uint Exposure;
        public long EpisodeHi, EpisodeLo;
        /// <summary>The trace: <c>Points</c> x, y pairs, int16 mm.</summary>
        [DdsManaged] public List<short> Trace;
        /// <summary>⭐ CE-3533 (marksmanship §26 D-2) — APPENDED (R-169): the SHOT the record is (the fire request id and the round's place in its burst), so a node that flew the round
        /// (the muscle) joins its shot row to the brain's record without a copy of the round.</summary>
        public uint RequestId;
        public byte BurstIndex;
        /// <summary>⭐ CE-4828 (R-169: APPENDED) — the figure plane's width and height in millimetres (int16-clamped), stamped while the record is open (0 = a face).</summary>
        public short PlaneW, PlaneH;
    }

    /// <summary>
    /// ⭐⭐ CE-3519 (§25 BR-1 / BR-2) — an <c>EngagementFigure</c> ROW on the wire, keyed by where it was made and its sequence there; sent when it CHANGES (created, seen, down) by the node that made it. The brain's ingress builds / updates a local COPY by key.
    /// <c>FigureNet</c> is the figure's network id (resolved on the receiver; a figure that is gone there leaves the copy unmade). Same QoS as <see cref="AimedShotRecordWire"/>.
    /// </summary>
    [DdsTopic]
    [DdsIdlFile("hrot-marksmanship")]
    [DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
    public partial struct EngagementFigureRowWire
    {
        [DdsKey] public int OriginNode;
        [DdsKey] public int RowSeq;
        public int FigureNet, Site;
        public byte NoShoot;
        public double FirstSeenAt, DownAt;
        public long EpisodeHi, EpisodeLo;
        [DdsManaged] public string Name;
        /// <summary>⭐ FC-8 (CE-4824; fire-control design §3, R-169: APPENDED) — the tracking ring: how many samples the row ever took, and the retained ones (at most 64, oldest first): the sim time (s) and the angle in 0.1 mrad.</summary>
        public uint TrackTotal;
        [DdsManaged] public List<float> TrackAt;
        [DdsManaged] public List<short> TrackMrad10;
        /// <summary>⭐ FC-6 (CE-4824; R-169: APPENDED) — the exposure windows (at most 4, oldest first): start and end sim time (s); an end of -1 = still open.</summary>
        [DdsManaged] public List<double> ExposureFrom;
        [DdsManaged] public List<double> ExposureTo;
        /// <summary>⭐ CE-4828 (R-169: APPENDED) — what the figure IS (0 man, 1 vehicle) and its PATH ring: how many samples the row ever took, and the retained ones (at most 64, oldest first): the sim time (s) and the ground X, Y (m).</summary>
        public byte Kind;
        public uint PathTotal;
        [DdsManaged] public List<float> PathAt;
        [DdsManaged] public List<float> PathX;
        [DdsManaged] public List<float> PathY;
    }
}
