using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;

namespace Fdp.Toolkit.Squad.Command
{
    // ⭐⭐ CE-2291 CC-A (R-2043 CC-1, R-2050 CC-16) — a commander's knowledge as a UNIT: three components, written by the staff systems,
    //   read by any behaviour through the picture guards. ⭐ Every buffer is a FIXED-LIST WRAPPER (exactly `int Count` + one [InlineArray]
    //   field, FixedListShape) so GET /entities/{id} prints it as a plain array (FixedListJsonConverter) — no special reader (CC-16).
    //   Brain-local and never saved (NoScenario): rebuilt from reports. 📄 docs/designs/group-maneuvers/DESIGN_Command_Chain_Example.md §6, §8.

    /// <summary>One element a subordinate REPORTED (SPOT / CONTACT, CB-33 as revised by CC-1).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReportedElement
    {
        public Vector3 At;
        public float Radius;
        public byte Count;
        public ElementSize Size;
        public ElementActivity Activity;
        public ElementEquipment Equipment;
        /// <summary>The reporting subordinate's network id.</summary>
        public int FromNetId;
        /// <summary>CB-31 — when it was observed (sim s); the element ages from it.</summary>
        public SimInstant ObservedAt;
        /// <summary>When the report arrived here (sim s) — CC-12 shows both.</summary>
        public SimInstant ReceivedAt;
        public uint Seq;
        public byte Synthetic;
    }

    [InlineArray(CommandPicture.MaxElements)]
    public struct ReportedElementSlots { private ReportedElement _e0; }

    /// <summary>The picture's elements (a fixed-list wrapper).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReportedElementList
    {
        public int Count;
        public ReportedElementSlots Items;
    }

    /// <summary>What a commander last heard from ONE direct subordinate.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SubordinateRow
    {
        /// <summary>The subordinate's network id.</summary>
        public int UnitNetId;
        /// <summary>The LATEST PROGRESS it reported for its current order (<see cref="ProgressKind"/>, not ordinal: FallingBack after
        /// Foothold is news, not a regression); reset when the commander orders it again (CC-B).</summary>
        public ProgressKind Progress;
        public StatusColour Strength;
        public StatusColour Ammo;
        public ushort Phase;
        /// <summary>When its last report of any kind arrived (sim s) — "overdue" is measured from it (CC-12).</summary>
        public SimInstant LastReportAt;
        public SimInstant LastSitrepAt;
        /// <summary>The newest sequence taken in from it (CB-32: an older one arriving late is dropped).</summary>
        public uint LastSeq;
        /// <summary>⭐ <c>CE-2294</c> CC-D — when the commander last gave it a fresh order (sim s): a PROGRESS observed before it belongs to
        /// the previous order and is not taken (a Set still on its way when a play re-orders must not satisfy the new wait).</summary>
        public SimInstant OrderedAt;
    }

    [InlineArray(CommandPicture.MaxSubordinates)]
    public struct SubordinateRowSlots { private SubordinateRow _e0; }

    /// <summary>The picture's subordinates (a fixed-list wrapper).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SubordinateRowList
    {
        public int Count;
        public SubordinateRowSlots Items;
    }

    /// <summary>A REQUEST a subordinate sent, not yet answered.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PendingRequest
    {
        public int FromNetId;
        public RequestKind Kind;
        public Vector3 At;
        public SimInstant ReceivedAt;
        public uint Seq;
        /// <summary>⭐ <c>CE-2305</c> RQ-2 — what it is about (the casualty of a Casevac): a network id, since the picture is replicated (0 = none).</summary>
        public int SubjectNetId;
        /// <summary>⭐ <c>CE-7025</c> (IF-5) — a FireSupport request's round (<see cref="FireSupportRound"/>): the report's
        /// <see cref="ElementEquipment.Smoke"/> flag (a byte the wire already carries — no new field).</summary>
        public FireSupportRound Round;
        /// <summary>⭐ <c>CE-2436</c> AU-3 (A-5) — a FireSupport request's rounds per gun (the report's <see cref="CommandReport.Count"/>, a byte
        /// the wire already carries): above 1 a SUSTAINED mission; 0 / 1 the battery's default.</summary>
        public byte Rounds;
    }

    /// <summary>⭐ <c>CE-7025</c> (IF-5) — the round a FireSupport REQUEST asks for (the report's <see cref="ElementEquipment.Smoke"/> flag).</summary>
    public enum FireSupportRound : byte
    {
        HighExplosive = 0,
        Smoke = 1,
    }

    [InlineArray(CommandPicture.MaxRequests)]
    public struct PendingRequestSlots { private PendingRequest _e0; }

    /// <summary>The picture's open requests (a fixed-list wrapper).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PendingRequestList
    {
        public int Count;
        public PendingRequestSlots Items;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2291</c> CC-A — on a commander that RECEIVES reports: what its subordinates told it. Written ONLY by the staff's inbox
    /// (CC-C, <c>StaffInboxSystem</c>) and a play's own <c>ProgressReached</c> reset (CC-B); read by the picture guards. ⭐ One per entity,
    /// whichever behaviour runs — a reaction that pauses the task reads the same picture (R-2042). Sizes: PC-8.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CommandPicture)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct CommandPicture
    {
        public const int MaxElements = 8;
        /// <summary>PC-8 — 3 squads + the weapons squad + two attachments.</summary>
        public const int MaxSubordinates = 6;
        public const int MaxRequests = 4;

        public ReportedElementList Elements;
        public SubordinateRowList Subordinates;
        public PendingRequestList Requests;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2291</c> CC-A (CC-2, CC-8) — on a commander that SENDS reports: the EXTRA requirements its superior set (the standing
    /// minimum needs none). Written ONLY by <see cref="ReportingRequirementsSystem"/> from a <see cref="SetReportingEvent"/> — the ROE twin:
    /// origin-gated, persists across tasks. ⛔ A behaviour never reads it (CC-8); the staff's composer does. The addressee is always the
    /// direct superior (<c>UnitSubordinate.Commander</c>, R-2040) — not stored here.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ReportingRequirements)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ReportingRequirements
    {
        public PirFlags Pir;
        public FfirFlags Ffir;
        /// <summary>A routine SITREP every this many seconds; 0 = none beyond the standing minimum.</summary>
        public SimDuration SitrepEverySeconds;
        /// <summary>PC-3 — the network id of the area entity <see cref="PirFlags.InArea"/> / <see cref="PirFlags.NearArea"/> refer to (0 = none).</summary>
        public long PirArea;
        /// <summary>Who set it last — a lower origin cannot change it (<see cref="BehaviorOriginRank"/>).</summary>
        public BehaviorOrigin SetBy;
    }

    [InlineArray(ReportOutbox.MaxQueued)]
    public struct QueuedReportSlots { private QueuedReport _e0; }

    /// <summary>A report waiting to be sent.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct QueuedReport
    {
        public CommandReport Report;
        /// <summary>When it may go (sim s) — the send delay (R-2031: 3 s by default).</summary>
        public SimInstant DueAt;
        /// <summary>⭐ <c>CE-2305</c> RQ-2 — what it is about (the casualty of a Casevac); the flush puts it on the notification.</summary>
        public Entity Subject;
    }

    /// <summary>The outbox's queue (a fixed-list wrapper).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct QueuedReportList
    {
        public int Count;
        public QueuedReportSlots Items;
    }

    /// <summary>⭐ <c>CE-2291</c> — how a behaviour shapes its unit's reporting (CC-8).</summary>
    public enum ReportingPosture : byte
    {
        /// <summary>Everything goes when due.</summary>
        Normal = 0,
        /// <summary>Sneaking: everything is queued except a CONTACT under fire.</summary>
        Silent = 1,
    }

    /// <summary>
    /// ⭐⭐ <c>CE-2291</c> CC-A — on a commander that SENDS reports: what is queued to go up, written by the staff's composer (CC-C) and a
    /// play's <c>SendReport</c> (CC-B), flushed when due. <see cref="NextSeq"/> numbers this sender's reports (CB-32).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.ReportOutbox)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct ReportOutbox
    {
        public const int MaxQueued = 8;

        public QueuedReportList Queued;
        /// <summary>The next report's sequence number (1-based; 0 = nothing sent yet).</summary>
        public uint NextSeq;
        public ReportingPosture Posture;
        /// <summary>CC-15 — lost comms: nothing is sent before this sim time.</summary>
        public SimInstant MutedUntil;
        /// <summary>⭐ CE-2293 — the composer's memory of the element it last SPOTted (1 = one is reported and not yet lost), where, and
        /// its size class: a new SPOT goes only when the element is new, changes size or moves.</summary>
        public byte SpotSent;
        public System.Numerics.Vector3 SpotAt;
        public ElementSize SpotSize;
        /// <summary>⭐ CE-2293 — when the composer last queued a routine SITREP (sim s; 0 = never).</summary>
        public SimInstant LastSitrepAt;
        /// <summary>⭐ CE-2294 — when the composer last queued a SPOT of the element (sim s): it re-reports a still-held element every
        /// <c>SpotRefreshSeconds</c> (CB-33: a reported contact is forgotten "unless re-reported").</summary>
        public SimInstant SpotSentAt;
        /// <summary>⭐ <c>CE-2305</c> RQ-1, RQ-5 — one bit per roster slot: that man's Casevac has been asked for (once per man).</summary>
        public ushort CasevacAsked;
        /// <summary>⭐ CE-2309 (HQ-2) — the equipment of the element it last SPOTted: a change is news.</summary>
        public ElementEquipment SpotEquipment;
        /// <summary>⭐ CE-2309 (HQ-1) — the last heard launch it SPOTted, and when (0 = none).</summary>
        public System.Numerics.Vector3 LaunchAt;
        public SimInstant LaunchSentAt;
        /// <summary>⭐ CE-2310 (HQ-3) — the support elements it relayed up (where, which flag, when), newest replacing the oldest.</summary>
        public RelayedElementList Relayed;
        /// <summary>⭐ CE-2310 (HQ-4) — where and when it last asked for fire support (0 = never).</summary>
        public System.Numerics.Vector3 SupportAskedAt;
        public SimInstant SupportAskedTime;
        /// <summary>⭐ CE-2310 (HQ-5) — when it last asked to be reinforced (0 = never).</summary>
        public SimInstant ReinforceAskedTime;
        /// <summary>⭐ CE-4686 ① (HQ-3b) — the GROUND element groups a commander of units relayed up (where, when): one is re-sent only when it
        /// moved or its refresh is due. <see cref="RelayedElement.Flag"/> is unused here.</summary>
        public RelayedElementList RelayedGround;
        /// <summary>⭐ <c>CE-5068</c> A — when it last sent a CONTACT ("under fire, from there"; 0 = never): at most one per
        /// <c>StaffComposerSystem.ContactAgainSeconds</c>.</summary>
        public SimInstant ContactSentAt;
    }

    /// <summary>⭐ CE-2310 (HQ-3) — one element a commander relayed up.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RelayedElement
    {
        public System.Numerics.Vector3 At;
        public ElementEquipment Flag;
        public SimInstant SentAt;
    }

    [InlineArray(RelayedElementList.Capacity)]
    public struct RelayedElementSlots { private RelayedElement _e0; }

    /// <summary>The relayed elements (a fixed-list wrapper).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct RelayedElementList
    {
        /// <summary>⭐ CE-6697 — two flags for each of the picture's <see cref="CommandPicture.MaxElements"/>: a memory SMALLER than what can
        /// be held forgot one element as it remembered the next, so a commander holding five launches relayed all of them every frame and
        /// flooded its eight-slot outbox.</summary>
        public const int Capacity = 2 * CommandPicture.MaxElements;
        public int Count;
        public RelayedElementSlots Items;
    }
}
