using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace CarKinem.Core
{
    /// <summary>
    /// Per-vehicle physics state (double-buffered by ECS).
    /// Uses bicycle kinematic model.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.VehicleState)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐⭐ CE-168 (user 2026-12-21: "In scenario, we certainly doesn't want to save derived data"; R-136; DESIGN_Entity_State_Sourcing §3) —
                                          //   runtime (speed, steer): never saved, and ignored in an old file on load. Still recorded and snapshotted. ⛔ was: Default (CE-3299 D7)
    public struct VehicleState
    {
        public float Speed;         // Scalar forward speed (m/s, >= 0)
        public Angle SteerAngle;    // Current wheel angle (radians)
        public float Accel;         // Longitudinal acceleration (m/s²)
        
        // Metadata
        public int CurrentLaneIndex; // For lane-aware logic
    }
}
