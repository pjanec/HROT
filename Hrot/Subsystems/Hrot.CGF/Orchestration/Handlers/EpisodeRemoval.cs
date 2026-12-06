using System.Runtime.InteropServices;
using Fdp.Core;

namespace Hrot.CGF.Orchestration.Handlers
{
    /// <summary>
    /// ⭐ CE-4746 B-3 (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §46, L-5) — the PENDING REMOVAL of a course episode, as a component of the course instance: the stop CLOSED the course and its
    /// tagged entities are to be removed once the instance is <c>Ended</c> (the verdict stands first) or at <see cref="Deadline"/>. It was <c>EpisodeRemovalSystem</c>'s own list (class C state outside the ECS): a keyframe
    /// restored the world and kept the list, so a restore to BEFORE the stop destroyed a running course, and a restore to after it lost the removal. In the world, the stop's intent — <c>keep</c> included (a kept stop adds
    /// none) — restores with the world by construction.
    /// ⭐ UNMANAGED, recorded (CLAUDE.md "NEW COMPONENTS"), <c>NoScenario</c> (a runtime fact, never saved), node-local (no wire descriptor — every node that ran the stop holds its own; the removal is a command each node publishes).
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.EpisodeRemoval)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EpisodeRemoval
    {
        /// <summary>Sim time (s) after which the course is removed even if it never ended (EP-22's <c>MaxCloseSeconds</c> after the stop).</summary>
        public SimInstant Deadline;
        /// <summary>1 once the destroy commands were published (they take effect a frame later): never published twice.</summary>
        public byte Sent;
    }
}
