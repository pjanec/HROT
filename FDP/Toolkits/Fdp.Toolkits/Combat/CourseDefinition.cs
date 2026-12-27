using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Replication;

namespace Fdp.Toolkit.Combat
{
    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; docs/designs/training/DESIGN_Marksmanship_Training.md §19 CH2-1) — ONE row of a course: which target shows (<see cref="Target"/>, an authored <c>@Key</c> of the course macro, resolved to the child's network id as every link is), how long after the PREVIOUS row's
    /// target went down it shows (<see cref="Start"/> s; the first row: after the course began), how long it stays up (<see cref="Up"/> s) and whether a strike brings it down (<see cref="FallsWhenHit"/>). <see cref="Group"/> &gt; 0 puts rows into a shuffle group (see <see cref="CourseDefinition.Shuffle"/>).
    /// </summary>
    public sealed record CourseRow
    {
        public EntityLink Target { get; init; }
        public float Start { get; init; }
        public float Up { get; init; } = 5f;
        public bool FallsWhenHit { get; init; } = true;
        public int Group { get; init; }
    }

    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; §19 CH2-1) — a COURSE's schedule: a MANAGED, IMMUTABLE record set once on the course controller (authored in the course macro as the controller's component JSON; the precedent is <c>ActiveMissionPlan</c> beside <c>MissionPlanQueue</c>): the rows, whether the rows of each
    /// group are <see cref="Shuffle"/>d among the slots the group occupies, and the <see cref="Seed"/> that makes the shuffle repeatable (recorded, so a replay and every thread count agree). Authored:
    /// <c>"CourseDefinition": {"Rows": [{"Target": "@Pop50", "Start": 2, "Up": 8, "Group": 1}, …], "Shuffle": true, "Seed": 7}</c>. What the course DOES is <see cref="Systems.CourseSystem"/>; where it stands is <see cref="CourseProgress"/> (unmanaged: a fixed block can say it, the rows with their options cannot, T-101).
    /// </summary>
    [ComponentId(GlobalComponentIds.CourseDefinition)]
    [DataPolicy(DataPolicy.NoPreview)]
    public sealed record CourseDefinition
    {
        /// <summary>⭐ K-11 (CE-4046) — immutable: a recorded managed component is changed only by a NEW instance (`with` + Set), never in place.</summary>
        public IReadOnlyList<CourseRow> Rows { get; init; } = System.Array.Empty<CourseRow>();
        public bool Shuffle { get; init; }
        public uint Seed { get; init; }
    }

    /// <summary>The order the rows run in (row indices, <see cref="CourseProgress.MaxRows"/> of them).</summary>
    [InlineArray(CourseProgress.MaxRows)]
    public struct CourseOrder { private byte _element; }

    /// <summary>Each row's state (<see cref="CourseProgress.Pending"/> …), indexed by SLOT in the order.</summary>
    [InlineArray(CourseProgress.MaxRows)]
    public struct CourseRowStates { private byte _element; }

    /// <summary>
    /// ⭐⭐ CH-2 (CE-4803; §19 CH2-1) — where a course stands: unmanaged and RECORDED (a seek restores it; fixed arrays of <see cref="MaxRows"/>), written ONLY by <see cref="Systems.CourseSystem"/>. <see cref="Order"/>[slot] = the row that runs in that slot (the shuffle's result); <see cref="State"/>[slot] its state;
    /// <see cref="ActiveSlot"/> the slot whose target is exposed (−1 = none: waiting for the next row's <see cref="CourseRow.Start"/>); <see cref="Done"/> = 1 once the last row has gone down.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.CourseProgress)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct CourseProgress
    {
        public const int MaxRows = 64;
        public const byte Pending = 0, Exposed = 1, DownByHit = 2, DownByTimeout = 3, Skipped = 4;

        /// <summary>1 once the order is built (the system's first tick on the controller).</summary>
        public byte Built;
        /// <summary>1 after the last row's target went down.</summary>
        public byte Done;
        public byte Reserved1, Reserved2;
        /// <summary>Rows in the course (≤ <see cref="MaxRows"/>; a longer definition is cut).</summary>
        public int Rows;
        /// <summary>The slot whose target is up now; −1 = none.</summary>
        public int ActiveSlot;
        /// <summary>The next slot to run (== <see cref="Rows"/> after the last).</summary>
        public int NextSlot;
        /// <summary>Sim time the course began (the controller's first tick) and the time the next row may start.</summary>
        public double Origin, NextRise;
        public CourseOrder Order;
        public CourseRowStates State;
    }

    /// <summary>
    /// ⭐ CE-3530 (marksmanship §25.1 BR-9b) — the TKB marker of the "Course" template (8870): it makes the MUSCLE ownership group apply, so the
    /// Brain that creates a course controller grants its <see cref="CourseProgress"/> to the Muscle that runs <see cref="Systems.CourseSystem"/>,
    /// whose progress then travels back (dtCourseProgress). It carries no values: the course is authored per macro (<see cref="CourseDefinition"/>).
    /// The precedent is the Traffic settings' <c>TrafficDemandDto</c>.
    /// </summary>
    [Fdp.Toolkit.Tkb.Attributes.TkbDescriptor("Combat.Course")]
    public sealed record CourseDto;
}
