using System.Runtime.InteropServices;
using CycloneDDS.Schema;
using Fdp.Toolkit.Tkb.Domain;

namespace Hrot.Animation.Replication;

// =============================================================================
// DDS wire-format structs for Animation Replication topics (BATCH-13, DD-3 §5).
// These are internal to this assembly — only AnimationReplicationModule is public.
// All structs are blittable and fixed-size for zero-copy DDS serialization.
// =============================================================================

// ── Channel topics ────────────────────────────────────────────────────────────

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DdsAnimationChannelIntent
{
    public int EntityId;
    public ushort ActiveAction;
    public ushort Pad1;
    public uint ActionInstanceId;
    public uint BehaviorInstanceId;
    // 32-byte action-parameter payload (matches AnimationChannel.Params).
    public fixed byte ActionParams[32];
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsAnimationChannelStatus
{
    public int EntityId;
    public byte Status;           // NodeStatus cast to byte
    public byte Pad1;
    public ushort Pad2;
    public uint DispatchedInstanceId;
}

// ⭐ CE-3252 (LD-F, G5) — the look-at pair put on REAL DDS, as CE-2121 did for the stance pair. ⛔ Before, it had no generated
//   serialiser and the first live reader threw "does not have a public static GetDescriptorOps()" at boot (measured when the pair was
//   first registered on SimHost / CGF). State-bearing: Reliable + TransientLocal + KeepLast 1 (the QoS table's State()).
[DdsTopic]
[DdsIdlFile("hrot-anim-msgs")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
[StructLayout(LayoutKind.Sequential)]
public unsafe partial struct DdsLookAtChannelIntent
{
    [DdsKey]
    public int EntityId;
    public ushort ActiveAction;
    public ushort Pad1;
    public uint ActionInstanceId;
    public uint BehaviorInstanceId;
    // 32-byte action-parameter payload (matches LookAtChannel.Params).
    public fixed byte ActionParams[32];
}

[DdsTopic]
[DdsIdlFile("hrot-anim-msgs")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
[StructLayout(LayoutKind.Sequential)]
public partial struct DdsLookAtChannelStatus
{
    [DdsKey]
    public int EntityId;
    public byte Status;           // NodeStatus cast to byte
    public byte Pad1;
    public ushort Pad2;
    public uint DispatchedInstanceId;
}

// ── Descriptor topics ─────────────────────────────────────────────────────────

// ⭐ CE-2121 slice ② — the first animation topics put on REAL DDS: [DdsTopic] + the CycloneDDS generator. ⛔ Before, these structs
//   had no generated serialiser (only the loopback tests' fake writers used them) and the first live DdsWriter threw
//   "does not have a public static GetDescriptorOps()" at boot. ⭐ CE-3252 added the look-at pair (above); the montage / channel topics
//   stay test-only (CE-3010).
[DdsTopic]
[DdsIdlFile("hrot-anim-msgs")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
[StructLayout(LayoutKind.Sequential)]
public partial struct DdsStanceIntent
{
    [DdsKey]
    public int EntityId;
    public byte TargetStance;     // StanceId cast to byte
    public byte Pad1;
    public ushort Pad2;
    public float BlendTime;
    public uint Version;
}

[DdsTopic]
[DdsIdlFile("hrot-anim-msgs")]
[DdsQos(Reliability = DdsReliability.Reliable, Durability = DdsDurability.TransientLocal, HistoryKind = DdsHistoryKind.KeepLast, HistoryDepth = 1, AutodisposeUnregisteredInstances = false)]
[StructLayout(LayoutKind.Sequential)]
public partial struct DdsStanceStatus
{
    [DdsKey]
    public int EntityId;
    public byte CurrentStance;    // StanceId cast to byte
    public byte Phase;            // StanceTransitionPhase cast to byte
    public byte ProneBlocked;     // ⭐ CE-3568 — StanceStatus.ProneBlocked: one byte of the former ushort Pad1 (the message size is unchanged)
    public byte Swimming;         // ⭐ CE-13095 — StanceStatus.Swimming: the other byte of the former ushort Pad1 (the message size is unchanged)
    public float TransitionProgress;
    public uint AckVersion;
    public double TransitionStartedAt;   // ⭐ CE-11014 — sim seconds the body's transition began (StanceStatus.TransitionStartedAt)
    public byte FromStance;              // ⭐ CE-11014 — StanceId it leaves
    public float TransitionSeconds;      // ⭐ CE-11014 — its duration as applied
}

// ── Side-buffer topics ────────────────────────────────────────────────────────

[StructLayout(LayoutKind.Sequential)]
internal unsafe struct DdsMontageQueue
{
    public int EntityId;
    public uint QueueVersion;
    public byte Count;
    private byte _pad0;
    private ushort _pad1;
    // 128 bytes = 8 * 16 (sizeof MontageQueueEntry).
    // Only Count slots are considered valid by the receiver.
    public fixed byte EntriesData[128];
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsMontageQueueState
{
    public int EntityId;
    public byte CurrentEntryIndex;
    public byte InBlendOutWindow;  // bool as byte for blittability
    public ushort Pad;
    public float EntryElapsedSeconds;
}

// ── Event topics ──────────────────────────────────────────────────────────────

[StructLayout(LayoutKind.Sequential)]
internal struct DdsMontageStartedEvent
{
    public int Target;
    public int MontageId;
    public uint ActionInstanceId;
    public byte QueueIndex;
    private byte _p0;
    private ushort _p1;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsMontageEndedEvent
{
    public int Target;
    public int MontageId;
    public uint ActionInstanceId;
    public byte QueueIndex;
    public byte EndReason;        // MontageEndReason cast to byte
    private ushort _p;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsMontageSectionAdvancedEvent
{
    public int Target;
    public int MontageId;
    public byte FromSectionIndex;
    public byte ToSectionIndex;
    private ushort _p;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsStanceChangedEvent
{
    public int Target;
    public byte PreviousStance;   // StanceId cast to byte
    public byte NewStance;        // StanceId cast to byte
    private ushort _p;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsHitWindowOpenedEvent
{
    public int Target;
    public int MontageId;
    public byte WindowId;
    private byte _p0;
    private ushort _p1;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsHitWindowClosedEvent
{
    public int Target;
    public int MontageId;
    public byte WindowId;
    private byte _p0;
    private ushort _p1;
}

[StructLayout(LayoutKind.Sequential)]
internal struct DdsAnimNotifyEvent
{
    public int Target;
    public int MontageId;
    public uint MarkerHash;
    public float PayloadFloat;
    private int _pad;
}
