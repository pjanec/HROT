using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2503 (DESIGN_Malfunctions.md §3a) — ONE malfunction on its entity: 48 bytes, no padding (4-byte fields, bytes to 16, floats to 24, doubles at 24 / 32 / 40),
    /// no <see cref="Entity"/> — the owner is the entity carrying it. <see cref="Kind"/> is <c>BehaviorHash.FromName(name)</c> (0 = an empty row).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MalfunctionRow
    {
        [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionKindJsonConverter))]
        public int Kind;
        public uint RequestSeq;
        public ushort RowId;
        public MalfunctionState State;
        public MalfunctionExit EndedBy;
        public MalfunctionSource Source;
        public MalfunctionExit Expected;
        public byte Mistakes;
        public byte Progress;
        public float Severity;
        public float WithinSeconds;
        public double StartedAt;
        public double EndsAt;
        public double EndedAt;

        public readonly bool IsLive => State is MalfunctionState.Active or MalfunctionState.Isolated;
    }

    [InlineArray(Malfunctions.Capacity)]
    [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionRowArrayJsonConverter))]
    public struct MalfunctionRowArray { private MalfunctionRow _element; }

    /// <summary>
    /// ⭐ CE-2503 (DESIGN_Malfunctions.md §3, §3a; M-1) — the malfunction REGISTRY on a device or a brain-hosted entity: at most <see cref="Capacity"/> rows.
    /// ⭐⭐ Written ONLY by the entity itself — <see cref="MalfunctionStep"/> (requests, expiry) and its own logic (<see cref="MalfunctionOps"/>: heal, clear, isolate) — in its own tick.
    /// Unmanaged, recorded, never saved into a scenario. 392 B.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.Malfunctions)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct Malfunctions
    {
        public const int Capacity = 8;
        public ushort NextRowId;
        public byte Count;
        public byte Reserved;
        public uint Reserved2;
        public MalfunctionRowArray Rows;
    }

    /// <summary>One request in <see cref="MalfunctionControl"/>'s ring (28 B).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct MalfunctionRequest
    {
        public int Seq;
        [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionKindJsonConverter))]
        public int Kind;
        public ushort RowId;
        public MalfunctionOp Op;
        public MalfunctionSource Source;
        public MalfunctionExit Expected;
        public byte R0, R1, R2;
        public float Severity;
        public float DurationSeconds;
        public float WithinSeconds;
    }

    [InlineArray(MalfunctionControl.RingSize)]
    [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionRequestRingJsonConverter))]
    public struct MalfunctionRequestRing { private MalfunctionRequest _element; }

    /// <summary>
    /// ⭐ CE-2503 (DESIGN_Malfunctions.md §3, §8a; M-2) — the REQUEST slot, the <c>RuleControl</c> twin, BRAIN-LOCAL (never replicated). A request arrives through the attribute path
    /// (<see cref="MalfunctionCommands"/> → <c>EditRequests</c> → the owner): its fields land in the STAGING fields, and its <see cref="Seq"/> — written last — COMMITS them into
    /// <see cref="Ring"/>[Seq % <see cref="RingSize"/>]. 📐 Measured (CE-2503 step 0): each write is applied at the owner at once, so two requests to one entity in one frame would
    /// overwrite a single slot — the ring keeps up to <see cref="RingSize"/> in order; a fifth un-handled one is refused at once (never silently dropped).
    /// The entity's <see cref="MalfunctionStep"/> handles every committed Seq above <see cref="Done"/>, in order. <see cref="Done"/> is written only by the entity.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.MalfunctionControl)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct MalfunctionControl
    {
        public const int RingSize = 4;
        // ── the staging fields: the attribute path writes them, the Seq commits them ──
        [System.Text.Json.Serialization.JsonConverter(typeof(MalfunctionKindJsonConverter))]
        public int StageKind;
        public ushort StageRowId;
        public MalfunctionOp StageOp;
        public MalfunctionSource StageSource;
        public MalfunctionExit StageExpected;
        public byte S0, S1, S2;
        public float StageSeverity;
        public float StageDuration;
        public float StageWithin;
        // ── the committed requests ──
        /// <summary>The highest Seq committed into the ring.</summary>
        public int Seq;
        /// <summary>The highest Seq the entity has handled (written by the entity only).</summary>
        public int Done;
        public MalfunctionRequestRing Ring;

        /// <summary>Requests committed and not yet handled.</summary>
        public readonly int Pending => Seq - Done;
    }
}
