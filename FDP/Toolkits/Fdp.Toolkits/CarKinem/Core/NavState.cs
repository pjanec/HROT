using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Fdp.Core;

namespace CarKinem.Core
{
    /// <summary>
    /// Navigation/control state.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.NavState)]
    [DataPolicy(DataPolicy.NoScenario)]   // ⭐⭐ CE-168 (user 2026-12-21: "In scenario, we certainly doesn't want to save derived data"; R-136; DESIGN_Entity_State_Sourcing §3) —
                                          //   runtime (the muscle's working state): never saved, and ignored in an old file on load. Still recorded and snapshotted. ⛔ was: Default (CE-3299 D7)
    public struct NavState
    {
        // Navigation mode and state
        public KinematicsMode Mode;       // Current navigation mode
        public RoadGraphPhase RoadPhase;  // Road graph state machine (only if Mode == RoadGraph)
        
        // Trajectory references
        public int TrajectoryId;     // Index into custom trajectory pool (-1 if none)
        public int CurrentSegmentId; // Current road segment ID (only if Mode == RoadGraph)
        
        // Progress tracking
        public float ProgressS;      // Arc-length progress along path (meters)
        public float TargetSpeed;    // Desired cruise/arrival speed (m/s)
        
        // Destination (for RoadGraph mode: final off-road target). Vector3 (Sim Z-up): Z is
        // carried for fidelity/translators; steering math projects to XY (§0.2, P3D-302).
        public WorldPoint FinalDestination;
        public float ArrivalRadius;  // Distance to consider "arrived" (meters)
        
        // Controller internals (for stability)
        public float SpeedErrorInt;  // Speed integral term (for PI control)
        public float LastSteerCmd;   // Previous steering command
        
        // Flags (use byte for blittable safety)
        public byte ReverseAllowed;  // 1 = allow reverse (NOT IMPLEMENTED in v1)
        public byte HasArrived;      // 1 = within arrival tolerance
        public byte IsBlocked;       // 1 = obstacle detected ahead
        
        // Padding for alignment if necessary (optional, but good for explicit structs. 
        // 2 bytes + 2 ints + 2 floats + Vector2(2 floats) + 1 float + 2 floats + 3 bytes = 
        // 1+1 + 4*2 + 4*2 + 8 + 4 + 4*2 + 3 = 2+8+8+8+4+8+3 = 41 bytes?
        // Let's rely on StructLayout for now, usually it automates padding unless Pack is specified.
        // It says "Sequential" so it should be fine.
    }
}
