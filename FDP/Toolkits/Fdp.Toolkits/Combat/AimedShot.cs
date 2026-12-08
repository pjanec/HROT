using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐ B-3 (CE-4799; docs/designs/training/DESIGN_Marksmanship_Training.md §16, B3-1) — the tag a prop type with a scoring face (<c>ScoringFaceDto</c>, or the <c>ArcheryTargetDto</c> shorthand) gets at creation
    /// (<c>ScoringTargetTkbTranslator</c>): the faces <see cref="Systems.AimedShotSystem"/> searches for a round's start line. Unmanaged, a type fact: never saved into a scenario.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ScoringTarget)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ScoringTarget
    {
        public byte Reserved;
    }

    /// <summary>One point of an <see cref="AimedShot"/>'s trace: where the bore line met the face, mm from its centre (x the shooter's right, y up), clamped to int16.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TracePoint
    {
        public short X, Y;
    }

    [InlineArray(AimedShot.TraceCapacity)]
    public struct TracePoints
    {
        private TracePoint _element;
    }

    /// <summary>How an <see cref="AimedShot"/> ended.</summary>
    public static class AimedShotOutcome
    {
        public const byte Pending = 0, Hit = 1, Miss = 2;
    }

    /// <summary>
    /// ⭐⭐ B-3 (CE-4799; §16 B3-1) — the per-shot RECORD: ONE entity per round fired at or striking a scoring face, any shooter, created LOCALLY by <see cref="Systems.AimedShotSystem"/> (as a bullet is) and
    /// filled from events that already exist. Every reader of a shot (the shot row the scenarios judge, later the measures, the debrief, the gizmo) reads this one record. Unmanaged, ~150 B, RECORDED (a seek
    /// restores it), never saved into a scenario. The trace is the bore line's path ON THE FACE PLANE: the aim ring's last samples before the shot, the round's own start line, the samples after.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.AimedShot)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct AimedShot
    {
        public const int TraceCapacity = 15;
        /// <summary>The round (its bullet entity: the join to the shot row and to <c>DetonationNotification.Round</c>), the weapon that fired it, the man who controlled it, his rifle device and the face
        /// (the one struck; for a miss, the one the bore line passed closest to).</summary>
        public Entity Round, Shooter, Man, Device, Target;
        public SimInstant FiredAt;
        /// <summary>Where the round left (the man's eye: the origin of every trace line) and the sim time of the newest aim sample the trace took.</summary>
        public Vector3 Start;
        public double LastSampleT;
        public byte Outcome;   // AimedShotOutcome
        public byte Open;      // 1 while the trace is still being filled
        public byte Points;    // trace points filled (0–15)
        /// <summary>⭐ ui NOTE (AimedShot.ShotIndex) — the 0-based index of the trace point that is the ROUND'S START LINE: the history samples before it (up to 7) come first, so it is 7 with a full history and smaller right after the device came up. 0 for a record born of a strike with no fire event (no start line was taken). Was the unused <c>Reserved</c> byte: the struct's size is unchanged.</summary>
        public byte ShotIndex;
        /// <summary>The strike on the face (a hit) or where the round's start line met it (a miss), mm — int16-clamped.</summary>
        public short FaceX, FaceY;
        /// <summary>The zone index in the face's zones (≥ 0), −1 = on the face in no zone, −2 = off the face; and its score.</summary>
        public short Zone, Score;
        /// <summary>Bit i = trace point i lies OFF the face (outside its extent); the point's value is clamped to int16.</summary>
        public ushort OffFace;
        /// <summary>The device's <c>ShotSteadiness</c> at the shot (mils).</summary>
        public float Steadiness;
        /// <summary>⭐ B-4 (§17 B4-4) — when the face is a POP-UP that was up at the shot: which exposure (its <c>TargetMechanism.Exposure</c>) and the REACTION TIME = <see cref="FiredAt"/> − its <c>UpSince</c> (s); −1 = not a pop-up exposure.</summary>
        public uint Exposure;
        public float ReactionTime;
        public TracePoints Trace;
        /// <summary>⭐ P-6 (CE-4813; marksmanship design §21 P6-1) — the shooter's man's stance when the record opened: <c>StanceId</c> as a byte (0 Standing · 1 Crouched · 2 Prone); 0 for a shot with no man or no stance. APPENDED: the older fields keep their offsets.</summary>
        public byte Stance;
        /// <summary>⭐ §24 EO-1 (CE-4809) — a record at a FIGURE that is a HIT: the strike's <c>HitMarks</c> entry COPIED onto the record, so the record outlives the man (a course stop removes him and his ring): the part (<c>PersonPart</c>, <see cref="NoPart"/> for a miss,
        /// a face, or a strike that wrote no mark), the point INSIDE that part's unit box (<c>HitMarks.Quantise</c>, -0.5...0.5) and the face of the part it entered by. APPENDED; replaces §22 EF-3's <c>MarkSeq</c> (a pointer into the dead man's ring).</summary>
        public byte HitPart;
        public short HitX, HitY, HitZ;
        public byte HitFace;
        /// <summary>⭐ §24 EO-2 (CE-4809; ui's gizmo NOTE) — a record at a figure: the figure plane's CENTRE (his torso centre) on the last tick the record was open (the tick it closes); each trace point was projected on its own tick's plane, so the gizmo draws the trace on this plane (the stated approximation, T-99). Zero for a face. APPENDED.</summary>
        public Vector3 PlaneOrigin;
        /// <summary>⭐ CE-4828 (DESIGN_Fire_Control_Training §11.5) — a record at a FIGURE: the figure plane's width and height in MILLIMETRES (clamped to the int16 range, so up to 32.7 m), as seen from the shooter (<c>FigurePlane</c>; it changes with the view angle), stamped each tick the record is open — the last write is the closing tick's, like <see cref="PlaneOrigin"/>. 0 for a face or when never computed. APPENDED. The debrief places a hit at <c>FaceX/Y</c> on an outline of this size after the figure is gone.</summary>
        public short PlaneW, PlaneH;
        /// <summary>⭐ §25 BR-7 (CE-4809) — the RUN this record belongs to: the <c>EpisodeId</c> of its target's <c>EpisodeTag</c> (a face or a figure of a course run), stamped while the record is open. A measure of that run filters on it — NOT on the live target, which a course stop removes
        /// (<see cref="EpisodeId.Empty"/> = a target of a plain scenario). APPENDED.</summary>
        public EpisodeId Episode;
        /// <summary>⭐ §25 BR-1 / BR-5 (CE-3519) — where the record was MADE: 0 = on this node (the shot system wrote it); otherwise the node id of the Muscle that sent it and <see cref="RecordSeq"/> its key there — a COPY the brain's ingress built from the wire.
        /// A copy is never sent on again, and a node ignores samples of its own node id. APPENDED.</summary>
        public int OriginNode, RecordSeq;
        /// <summary>⭐ §25 BR-4 (CE-3519) — on a COPY: the ORIGIN network ids of the references (the Muscle's shooter, man, device and target), kept even when an id does not resolve on the brain (a late or restarted brain receives a record after the course removed its
        /// target): <see cref="Target"/> etc. stay <c>Entity.Null</c> then, and a reader groups by <see cref="TargetNet"/>. 0 on a record made here. APPENDED.</summary>
        public int ShooterNet, ManNet, DeviceNet, TargetNet;
        /// <summary>⭐ E-1 (EF-4) — a record at a figure: the distance (m) from <see cref="Start"/> to his torso centre at the shot. 0 for a face. APPENDED.</summary>
        public float Range;
        /// <summary>⭐ CE-3533 (marksmanship §26 D-2 corrected) — APPENDED: WHICH SHOT the record is, in the brain's own terms — the fire request id (0 = unasked) and the round's index in
        /// its burst. A strike from a node that flew the round names the same pair (<c>DetonationNotification.RequestId</c> / <c>BurstIndex</c>), so the record joins it with no copy of the round.</summary>
        public uint RequestId;
        public byte BurstIndex;

        /// <summary><see cref="HitPart"/> when there is none (a part is 0...9).</summary>
        public const byte NoPart = 0xFF;

        /// <summary>Metres → millimetres clamped to int16 (±32.767 m).</summary>
        public static short Mm(float metres)
        {
            float mm = metres * 1000f;
            if (float.IsNaN(mm)) return 0;
            return (short)Math.Clamp(MathF.Round(mm), short.MinValue, short.MaxValue);
        }

        /// <summary>⭐ §25 — the trace as the wire carries it: <paramref name="count"/> points as x, y pairs of int16 mm (the exact values <see cref="PointAt"/> reads), and the off-face bits. A copy rebuilt from a sample reads the same trace.</summary>
        public void SetTrace(int count, ReadOnlySpan<short> xy, ushort offFace)
        {
            Points = (byte)Math.Clamp(count, 0, TraceCapacity);
            for (int i = 0; i < Points; i++) Unsafe.Add(ref Unsafe.As<TracePoints, TracePoint>(ref Trace), i) = new TracePoint { X = xy[2 * i], Y = xy[2 * i + 1] };
            OffFace = offFace;
        }

        public readonly TracePoint PointAt(int i) => Unsafe.Add(ref Unsafe.As<TracePoints, TracePoint>(ref Unsafe.AsRef(in Trace)), i);

        /// <summary>Appends a trace point (metres on the face plane); <paramref name="offFace"/> sets its OffFace bit. Full ⇒ false.</summary>
        public bool AddPoint(float xM, float yM, bool offFace)
        {
            if (Points >= TraceCapacity) return false;
            ref var p = ref Unsafe.Add(ref Unsafe.As<TracePoints, TracePoint>(ref Trace), Points);
            p = new TracePoint { X = Mm(xM), Y = Mm(yM) };
            if (offFace) OffFace |= (ushort)(1 << Points);
            Points++;
            return true;
        }
    }
}
