using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;

namespace Fdp.Toolkit.Perception.Signatures
{
    /// <summary>
    /// ⭐⭐ <c>CE-3565</c> (R-3039 S1; docs/DESIGN_System_State_Inventory.md §2d) — <see cref="HeatSourceSystem"/>'s memory of one entity: the timers that
    /// decide its <see cref="HeatSource"/> state (was <c>HeatSourceSystem._tracks</c>, simulation memory outside the ECS). On the entity it is about, so a
    /// keyframe carries it: 🔴 measured, after a dry run's Stop the second Play found the abandoned future's track and skipped the first sight — unit 1001's
    /// heat state started where the first Play's had got to. Never replicated (the owning node's private state, §4), never saved; recorded.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.HeatTrack)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct HeatTrack
    {
        public Vector3 Last;
        [MarshalAs(UnmanagedType.I1)] public bool Moving;
        public double StillSince;        // NaN while it moves above MoveOffSpeed
        [MarshalAs(UnmanagedType.I1)] public bool Crewed;
        public double CrewChangedAt;     // NaN while the crew matches Crewed
        // the current stand (an engine vehicle)
        public double StandSince;
        public Vector3 StandAt;
        public float StandHeading;
        public float EngineOnSeconds;
    }
}
