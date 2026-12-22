using System.Runtime.InteropServices;
using Fdp.Core;

namespace CarKinem.Core
{
    /// <summary>
    /// Per-vehicle configuration (flyweight pattern).
    /// Referenced by index from VehicleState.
    /// Stored in global NativeArray<VehicleParams> table.
    /// </summary>
    /// <remarks>
    /// <b>Data policy:</b> marked <see cref="DataPolicy.NoScenario"/> -- this component is
    /// entirely <i>derived</i>, built by <c>VehicleKinematicsTkbTranslator</c> from the
    /// TKB's <c>Gen.VehicleParameters</c> descriptor at entity creation.  The TKB is the
    /// single source of vehicle parameters and is present on every node offline, so
    /// persisting a copy into a scenario adds no information and creates a second source
    /// that silently goes stale when the TKB is edited.
    /// <para>
    /// Saved copies are not overrides: ⭐ <c>CE-168</c> (2026-12-21) — an OLD file's block is ignored on load
    /// (<c>ScenarioSerializer.NotScenarioState</c>). ⛔ Before it, the load DID apply it over the translator's value
    /// (NetworkSpawningSystem applies InitialComponents after the translators) — this comment said otherwise and was wrong.
    /// </para>
    /// <para>
    /// Same reasoning as <c>UnitRoster</c>, which is <c>NoScenario</c> because it is derived
    /// from <c>UnitSubordinate</c> records.
    /// </para>
    /// </remarks>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.VehicleParams)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct VehicleParams
    {
        public VehicleClass Class;   // Vehicle classification
        public float Length;         // Vehicle length (meters)
        public float Width;          // Vehicle width (meters)
        public float WheelBase;      // Distance between axles (meters)
        
        public float MaxSpeedFwd;    // Max forward speed (m/s)
        public float MaxSpeedRev;    // Max reverse speed (m/s, ≥ 0) — used when NavState.ReverseAllowed (CE-2167) and by the manual drive
        
        public float MaxAccel;       // Max acceleration (m/s²)
        public float MaxDecel;       // Max braking deceleration (m/s²)
        
        public Angle MaxSteerAngle;  // Max steering angle (radians)
        public float MaxSteerRate;   // Max steering rate (rad/s)
        
        public float MaxLatAccel;    // Max lateral acceleration for curvature limits
        public float AvoidanceRadius; // Collision radius for RVO (meters)
        
        // Control tuning
        public float LookaheadTimeMin; // Pure Pursuit lookahead min (seconds)
        public float LookaheadTimeMax; // Pure Pursuit lookahead max (seconds)
        public float AccelGain;        // Speed controller proportional gain

        public float WalkSpeed;        // ⭐ CE-1208 — a person's walk (m/s, the operator's walking gait); 0 = HumanGait.WalkSpeed

        // ⭐ CE-4621 MC-2 — this TYPE's off-road top-speed factors (open · scrub · forest; a road is 1.0); 0 = not authored ⇒ 1.0
        //   (VehicleParametersDto). The one ground integrator reads them with the surface-class grid (OffRoad.Factor).
        public float OffRoadOpen;
        public float OffRoadScrub;
        public float OffRoadForest;

        // ⭐ CE-13005 (MF-1 B-2, VG-2) — this TYPE's climb grade (degrees); 0 = not authored ⇒ the locomotion default (VehicleGrade.ClimbOf)
        public float MaxClimbDegrees;
    }
}
