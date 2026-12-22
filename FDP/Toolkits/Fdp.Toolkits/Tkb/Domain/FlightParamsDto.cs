using System.ComponentModel;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ M7 (docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md §2) — the TKB descriptor <c>Gen.Flight</c>: how a flyer flies. A point mass:
    /// a top speed, a climb rate, a turn rate, a battery and the radius at which it meets what it flies into.
    /// </summary>
    [TkbDescriptor("Gen.Flight")]
    public record FlightParamsDto
    {
        [EditUnit("m/s")] [Description("Top speed.")]
        public float MaxSpeedMps { get; init; } = 30f;

        [EditUnit("m/s")] [Description("Climb and descent rate.")]
        public float ClimbMps { get; init; } = 8f;

        [EditUnit("deg/s")] [Description("Yaw rate.")]
        public float TurnRateDeg { get; init; } = 120f;

        [EditUnit("s")] [Description("The battery: how long it can fly. A drone's battery (DroneBattery) drains by it while it is airborne, frozen in pause.")]
        public float EnduranceSeconds { get; init; } = 600f;

        [EditUnit("m")] [Description("It meets a body or the ground within this distance.")]
        public float ContactRadiusM { get; init; } = 0.8f;

        [EditUnit("m")] [Description("Its own body (the collider others hit): radius and height.")]
        public float BodyRadiusM { get; init; } = 0.3f;

        /// <inheritdoc cref="BodyRadiusM"/>
        [EditUnit("m")]
        public float BodyHeightM { get; init; } = 0.3f;

        // ⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, §6) — a route's geometry for this flyer.
        [EditUnit("m")] [Description("The height above the ground a route flies at where a waypoint states none, and from which it lands.")]
        public float HoverHeightM { get; init; } = 30f;

        [EditUnit("m")] [Description("The radius a route's corners are rounded to; 0 = top speed / turn rate (a plane: cruise² / (g·tan max bank)).")]
        public float TurnRadiusM { get; init; } = 0f;

        // ⭐ Air Ops slice 4 (DESIGN_Air_Operations §6) — a fixed-wing aircraft: it never stops, it banks to turn.
        [EditUnit("m/s")] [Description("A plane never flies slower than this (no stall is modelled: the floor is the stall).")]
        public float StallSpeedMps { get; init; } = 0f;

        [EditUnit("m/s")] [Description("A plane's route speed where nothing else says.")]
        public float CruiseSpeedMps { get; init; } = 0f;

        [EditUnit("deg")] [Description("A plane's steepest bank; it sets the turn radius at cruise.")]
        public float MaxBankDeg { get; init; } = 0f;

        // ⭐ Air Ops follow-up (user, 2026-10-14, R-3007) — how fast it changes speed, and whether meeting something sets off its warhead.
        [EditUnit("m/s²")] [Description("How fast it speeds up and slows down — on a route, to a point and under a pilot; 0 = the model's own (rotorcraft 3, plane 5).")]
        public float AccelMps2 { get; init; } = 0f;

        [Description("It IS a munition (an FPV drone): meeting a body or the ground bursts its first weapon mount. Otherwise a crash only destroys it.")]
        public bool DetonatesOnImpact { get; init; } = false;

        // ⭐ CE-10001 (air lane, AC-3; docs/designs/air-attack/DESIGN_Air_Combat.md §5a) — a fighter's airframe for the one integrator (Steer3D).
        //   AccelMps2 above is its THRUST (R-3007; no second thrust field, RV-13). 0 = the defaults (6 g, corner 1.6 × stall, 0.3, 60 deg/s).
        [EditUnit("g")] [Description("The most g the airframe pulls (0 = 6 g).")]
        public float MaxG { get; init; } = 0f;

        [EditUnit("m/s")] [Description("Corner speed: below it the g available falls with speed squared (0 = 1.6 x stall).")]
        public float CornerSpeedMps { get; init; } = 0f;

        [EditUnit("m/s²")] [Description("Induced drag per (n² - 1): how much speed a hard turn costs (0 = 0.3).")]
        public float DragK { get; init; } = 0f;

        [EditUnit("deg/s")] [Description("Roll rate (0 = 60 deg/s).")]
        public float RollRateDeg { get; init; } = 0f;

        // ⭐ CE-13138 (docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §12a C4) — a plane that uses runways. 0 = derived from the stall speed (FlightParams.VrMps, .ApproachMps) or the default named.
        [EditUnit("m/s")] [Description("Rotation speed: it lifts off the runway from this (0 = 1.15 x stall).")]
        public float RotateSpeedMps { get; init; } = 0f;

        [EditUnit("m/s")] [Description("Speed on the final approach (0 = 1.3 x stall).")]
        public float ApproachSpeedMps { get; init; } = 0f;

        [EditUnit("deg")] [Description("Glide path angle of the final approach (0 = 3 deg).")]
        public float GlideDeg { get; init; } = 0f;

        [EditUnit("m")] [Description("Take-off run: brakes off to lift-off (0 = 900 m).")]
        public float TakeOffRunM { get; init; } = 0f;

        [EditUnit("m")] [Description("Landing run: touchdown to taxi speed (0 = 800 m).")]
        public float LandingRunM { get; init; } = 0f;

        [EditUnit("m/s")] [Description("Taxi speed (0 = 8 m/s).")]
        public float TaxiSpeedMps { get; init; } = 0f;

        [EditUnit("s")] [Description("How long it stands parked before it is rearmed and refuelled (0 = 600 s).")]
        public float TurnaroundSeconds { get; init; } = 0f;
    }
}
