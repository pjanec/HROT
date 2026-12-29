using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Spatial.Eqs
{
    /// <summary>
    /// Single ranked EQS candidate. 32 bytes (StructLayout.Sequential).
    /// Handles both entity-shaped queries (EntityId != 0) and positional queries (EntityId == 0).
    /// Rejection sentinel: EntityId == -1L.
    ///
    /// <para>Since the 3D Cognitive Spatial Awareness promotion (P3D-201) the candidate carries a
    /// world-space altitude (<see cref="PositionZ"/>, Sim Z-up). The <c>long EntityId</c> governs
    /// 8-byte alignment, so 28 raw bytes round to 32 — which packs exactly two candidates per
    /// 64-byte cache line.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct EqsResult
    {
        /// <summary>Packed entity value for entity-shaped queries. 0 = positional candidate. -1 = rejected.</summary>
        public long EntityId;
        /// <summary>World-space X coordinate (positional queries).</summary>
        public float PositionX;
        /// <summary>World-space Y coordinate (positional queries).</summary>
        public float PositionY;
        /// <summary>World-space altitude (Sim Z-up). 3D Cognitive Spatial Awareness promotion (P3D-201).</summary>
        public float PositionZ;
        /// <summary>Final computed score used for Top-K ranking.</summary>
        public float Score;
        /// <summary>Bitfield of result flags (e.g., HasLOSToContext).</summary>
        public short Flags;
        /// <summary>
        /// Parallel bitset indicating which bits in <see cref="Flags"/> were actually computed
        /// by the template's tests. A bit not set here must not be read by consumers.
        /// </summary>
        public short FlagsMeaningful;
        /// <summary>
        /// ⭐ <c>CE-3135</c> / peek-and-fire D5 — the stance this point is MEANT for, stored as
        /// <c>(byte)StanceId + 1</c>; <c>0</c> = none (every non-cover generator, and every recording made before it —
        /// a former padding byte, so the struct stays 32 bytes). Read it through <see cref="TryGetStance"/>.
        /// </summary>
        public byte Stance;
        /// <summary>
        /// ⭐ <c>CE-3158</c> G1 (📄 docs/DESIGN_Peek_And_Fire.md §10.5) — what kind of cover point this is, stored as
        /// <c>(byte)CoverKind + 1</c>; <c>0</c> = not a cover point (every other generator, and every recording made before it — a
        /// former padding byte, the struct stays 32 bytes). Read it through <see cref="TryGetKind"/>.
        /// </summary>
        public byte Kind;

        /// <summary>
        /// ⭐ <c>CE-3283</c> (Q95 A; Sensing §8.4) — an acoustic answer's SIGNATURE as the node's ring token (<c>SoundEmissionRing.TypeOf</c> turns
        /// it back into the TKB type, in the same solve); <c>0</c> = none (every other generator, and every recording made before it). The
        /// struct's LAST two padding bytes, so it stays 32 bytes (the layout rails pin it).
        /// </summary>
        public ushort SignatureToken;

        /// <summary>The <see cref="Kind"/> encoding of <paramref name="kind"/>.</summary>
        public static byte EncodeKind(CoverKind kind) => (byte)((byte)kind + 1);

        /// <summary>The point's cover kind, or <see langword="false"/> when it is not a cover point.</summary>
        public readonly bool TryGetKind(out CoverKind kind)
        {
            kind = Kind == 0 ? default : (CoverKind)(Kind - 1);
            return Kind != 0;
        }

        /// <summary>The <see cref="Stance"/> encoding of <paramref name="stance"/>.</summary>
        public static byte EncodeStance(Fdp.Toolkit.Tkb.Domain.StanceId stance) => (byte)((byte)stance + 1);

        /// <summary>The point's stance, or <see langword="false"/> when the generator gave none.</summary>
        public readonly bool TryGetStance(out Fdp.Toolkit.Tkb.Domain.StanceId stance)
        {
            stance = Stance == 0 ? default : (Fdp.Toolkit.Tkb.Domain.StanceId)(Stance - 1);
            return Stance != 0;
        }
    }

    /// <summary>
    /// Fixed-size C# 12 inline array storing up to 16 ranked <see cref="EqsResult"/> entries.
    /// IMPORTANT: never write through a direct index assignment — use
    /// <see cref="EqsCognitiveBuffer.GetSpanRW"/> to avoid the ldobj defensive-copy trap.
    /// </summary>
    [InlineArray(16)]
    public struct EqsResultArray
    {
        private EqsResult _element;
    }

    /// <summary>
    /// Brain-tier cognitive buffer holding the most recent Top-K query result.
    /// Written by <c>EqsResultUpdateSystem</c>; read synchronously by BTree/HSM nodes.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EqsCognitiveBuffer)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EqsCognitiveBuffer
    {
        /// <summary>Number of valid entries in <see cref="Results"/> (0–16).</summary>
        public int Count;
        /// <summary>Simulation tick when the buffer was last written.</summary>
        public uint LastUpdateTick;
        /// <summary>
        /// Simulation time in seconds when the buffer was last written.
        /// Written by <c>EqsResultUpdateSystem</c> from <c>view.Time</c>.
        /// Distinct from <see cref="LastUpdateTick"/> which is the determinism-friendly
        /// publish-side timestamp.
        /// </summary>
        public float LastUpdateTimeSeconds;
        /// <summary>Packed Top-K result entries (inline array, 16 slots).</summary>
        public EqsResultArray Results;

        // ── Safe memory accessors (bypass the [InlineArray] ldobj defensive-copy trap) ──

        /// <summary>
        /// Returns a writable span over the result array.
        /// Uses <see cref="MemoryMarshal.CreateSpan"/> via an unsafe cast to bypass the
        /// C# compiler's defensive copy emitted for [InlineArray] index assignments (Design §8.1).
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Span<EqsResult> GetSpanRW()
        {
            return MemoryMarshal.CreateSpan(
                ref Unsafe.As<EqsResultArray, EqsResult>(ref Results), 16);
        }

        /// <summary>
        /// Returns a read-only span over the result array for BTree node evaluation.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ReadOnlySpan<EqsResult> GetSpanRO()
        {
            return MemoryMarshal.CreateReadOnlySpan(
                ref Unsafe.As<EqsResultArray, EqsResult>(ref Results), 16);
        }

        /// <summary>True once the buffer has received its first result from the solver.</summary>
        public bool IsReady => LastUpdateTick > 0;

        /// <summary>
        /// ⭐ <c>CE-4652</c> — while NOT ready: the top score of the answer before the sensor was re-asked (<c>EqsChildSensor.Refresh</c>
        /// keeps the entries and zeroes entry 0's score when that answer was empty), 0 for a sensor that never answered. Only a SCORE
        /// reader uses it (the utility <c>EqsTopScore</c> input); ⛔ never a point to move to — that answer was for the old aim.
        /// </summary>
        public float PendingTopScore => IsReady ? 0f : GetSpanRO()[0].Score;

        /// <summary>
        /// Returns a read-only reference to the top-ranked result (index 0).
        /// The buffer must not be empty.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ref readonly EqsResult GetTop()
        {
            return ref GetSpanRO()[0];
        }
    }

    /// <summary>
    /// Discriminators controlling when <see cref="EqsSolverSystem"/> emits an
    /// <c>EqsResultEvent</c> after a successful evaluation.
    /// </summary>
    public enum EqsPublishPolicy : byte
    {
        /// <summary>Always emit a result event after each evaluation (default).</summary>
        AlwaysPush  = 0,
        /// <summary>Emit only when the top-ranked candidate identity changes.</summary>
        TopChanged  = 1,
        /// <summary>Reserved (not yet implemented).</summary>
        _Reserved2  = 2,
        /// <summary>
        /// Emit only when any top-K score changes by more than
        /// <see cref="EqsSensor.ScoreDeltaThreshold"/> since the last publish.
        /// </summary>
        ScoreDelta  = 3,
    }

    /// <summary>
    /// Standing query configuration attached to a Brain entity.
    /// Replicated from Brain to Muscle via DDS to trigger the background EQS solver.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EqsSensor)]
    [DataPolicy(DataPolicy.Default)]   // ⭐ CE-3299 D7 — declared: world state: recorded, saved, snapshotted (what it got by default)
    public struct EqsSensor
    {
        /// <summary>FNV-1a 32-bit hash of the query template BlueprintId.</summary>
        public uint BlueprintId;
        /// <summary>
        /// Version counter incremented each time any sensor parameter changes.
        /// The Muscle solver resets evaluation state when this differs from its cached epoch.
        /// </summary>
        public uint Epoch;
        /// <summary>Search radius in world-space units.</summary>
        public float SearchRadius;
        /// <summary>Bitmask of target faction affiliations to include.</summary>
        public uint FactionFilter;
        /// <summary>Minimum threat score required to pass the cheap LOS filter.</summary>
        public float ThreatThreshold;
        /// <summary>Publish policy controlling when results are broadcast (see <see cref="EqsPublishPolicy"/>).</summary>
        public byte PublishPolicy;
        /// <summary>Solver scheduling priority band: Critical, Normal, or Low.</summary>
        public byte Priority;
        /// <summary>
        /// Score change threshold for the <see cref="EqsPublishPolicy.ScoreDelta"/> publish policy.
        /// The solver skips emitting a result event when all top-K score deltas are at or below
        /// this value since the last published result. Default 0.0f (every change triggers a publish).
        /// </summary>
        public float ScoreDeltaThreshold;
        /// <summary>Context slot 0 (by convention: Self). Position source for tests that need
        /// the observer position. Filled by the spawn/maintain helper.</summary>
        public Entity ContextSlot0;
        /// <summary>Context slot 1 (by convention: Target). Primary position source for LOS
        /// tests. Replaces TargetMemory[0] position read.</summary>
        public Entity ContextSlot1;
        /// <summary>Context slot 2 (by convention: Leader / Squad-mate). Optional secondary
        /// LOS context.</summary>
        public Entity ContextSlot2;
        /// <summary>
        /// ⭐ <c>CE-486</c> — the sensor has ENDED: the solver publishes nothing for it. A child sensor's descriptor
        /// instance is never disposed while its parent lives (BDC/NED descriptor rules), so this is how an end reaches
        /// the Muscle. ⚠ <c>false</c> = running, so every existing creator stays correct (the approved "Active" flag with
        /// its polarity flipped — decision B-1). 📄 <c>DESIGN_Behaviour_Fault_And_Teardown.md</c> §1 D5 ③.
        /// </summary>
        [MarshalAs(UnmanagedType.I1)]   // the ECS layout contract for a bool (recorder / StructEdit buffers)
        public bool Suspended;

        /// <summary>
        /// ⭐ <c>CE-3063</c> ③ — a POSITION standing in for context slot 1 when the threat is a heard contact (no entity; 🔒 user
        /// <c>2026-10-05</c>: "hide from a point is OK"). Read through <see cref="EqsContext.AnchorPosition"/> only when slot 1 is
        /// null and <see cref="ContextPointMask"/> has <see cref="Point1Bit"/>. 📄 <c>docs/DESIGN_Thermal_And_Acoustic_Sensing.md</c> §8.
        /// </summary>
        public Fdp.Core.WorldPoint ContextPoint1;

        /// <summary>⭐ <c>CE-3063</c> — which context slots carry a point (bit = 1 &lt;&lt; slot; only slot 1 has one).</summary>
        public byte ContextPointMask;

        /// <summary>⭐ <c>CE-13321</c> (SP-4) — the HAZARD: a second radius round the scene nothing may be placed inside (<c>HazardTest</c>);
        /// <see cref="SearchRadius"/> is the ring the query searches. 0 = no hazard.</summary>
        public float KeepOutRadius;

        /// <summary>The <see cref="ContextPointMask"/> bit of <see cref="ContextPoint1"/>.</summary>
        public const byte Point1Bit = 1 << 1;
    }
}
