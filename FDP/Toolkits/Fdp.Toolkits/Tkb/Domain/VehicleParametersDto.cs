using CarKinem.Core;
using Fdp.Toolkit.Tkb.Attributes;
using StructEdit.Core.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// Physical vehicle parameters used by the dynamics subsystem.
    /// </summary>
    /// <remarks>
    /// Consumed by <c>VehicleKinematicsTkbTranslator</c>, which resolves a
    /// <see cref="CarKinem.Core.VehiclePresets"/> baseline from <see cref="VehicleClass"/>
    /// and then overrides it with whichever fields here are set.
    /// <para>
    /// <b>Absent-safe by construction.</b>  A float left at <c>0</c> means "not authored"
    /// and keeps the preset's value; the translator guards every override with
    /// <c>&gt; 0f</c>.  <see cref="VehicleClass"/> is the one field that cannot use that
    /// convention -- its <c>0</c> is <c>PersonalCar</c>, a legitimate value -- so it is
    /// nullable and absence is explicit.
    /// </para>
    /// <para>
    /// This matters because TKB templates reach this record from <b>two independent
    /// producers</b>: <c>NedTkbBuilder.WithPhysics</c> in code, and
    /// <c>TkbDeserializer</c> deserializing a <c>Gen.VehicleParameters</c> block from a
    /// staged TKB zip.  JSON authored against an older, narrower version of this record
    /// simply lacks the newer properties, and System.Text.Json leaves them at their
    /// defaults without complaint -- so every field added here must be safe when absent.
    /// </para>
    /// <para>
    /// Vehicle <i>height</i> deliberately does not live here: nothing on the kinematics
    /// path consumes it (<c>VehicleParams</c> has no height field and
    /// <c>PhysicsCollider</c> carries only <c>Radius</c>).  Its real home is the render /
    /// collider descriptor -- <c>StrideRenderModelDefDto.ShapeHeight</c>.
    /// </para>
    /// </remarks>
    [TkbDescriptor("Gen.VehicleParameters")]
    public record VehicleParametersDto
    {
        /// <summary>Total vehicle mass.</summary>
        [EditUnit("kg")]
        public float Mass { get; init; }

        /// <summary>Vehicle length.</summary>
        [EditUnit("m")]
        public float Length { get; init; }

        /// <summary>Vehicle width.</summary>
        [EditUnit("m")]
        public float Width { get; init; }

        /// <summary>Maximum forward speed.</summary>
        [EditUnit("m/s")]
        public float MaxSpeedFwd { get; init; }

        /// <summary>Maximum reverse speed.</summary>
        [EditUnit("m/s")]
        public float MaxSpeedRev { get; init; }

        /// <summary>Maximum linear acceleration.</summary>
        [EditUnit("m/s^2")]
        public float MaxAccel { get; init; }

        /// <summary>⭐ <c>CE-1208</c> — a person's WALK: the operator's walking gait (his run is <see cref="MaxSpeedFwd"/>, R-265).
        /// <c>0</c> = not authored ⇒ <c>HumanGait.WalkSpeed</c>.</summary>
        [EditUnit("m/s")]
        public float WalkSpeed { get; init; }

        /// <summary>
        /// Maximum turn rate in degrees per second.  The translator converts this to
        /// <c>VehicleParams.MaxSteerRate</c> in radians.  <c>0</c> means "not authored"
        /// and keeps the preset's steer rate.
        /// </summary>
        [EditUnit("deg/s")]
        public float TurnRate { get; init; }

        /// <summary>⭐ <c>CE-1204</c> (Entity Control §8l LK-3, R-1017) — a person's NECK: how far his head turns off his body, either way.
        /// <c>0</c> = not authored ⇒ <c>LookOf.MaxHeadYaw</c> (70°). Read through <c>LookOf.HeadLimit</c> by his eyes (vision's cone) AND
        /// the operator's free look, so the two never disagree.</summary>
        [EditUnit("deg")]
        public float HeadYawLimitDeg { get; init; }

        /// <summary>
        /// ⭐ <c>CE-2336</c> (R-2065, AQ99 A) — how far this type keeps from others when it walks round them (m; RVO's hard shell is twice
        /// it). <c>0</c> = not authored ⇒ the preset's (a person's 0.8: a crowd keeps its distance). Soldier and security-force types
        /// author <see cref="CloseOrderAvoidanceRadius"/> — they stack at a door, pass in a hallway, stand in a line.
        /// </summary>
        [EditUnit("m")]
        public float AvoidanceRadius { get; init; }

        /// <summary>⭐ R-2065 — the close order of soldiers and security forces: the body the navmesh is baked for (m).</summary>
        public const float CloseOrderAvoidanceRadius = 0.3f;

        /// <summary>
        /// Kinematic vehicle class, selecting the <see cref="VehiclePresets"/> baseline
        /// (steer limits, accel gain, lookahead, avoidance radius).  <c>null</c> means the
        /// template did not author a class, and the translator falls back to
        /// <see cref="CarKinem.Core.VehicleClass.PersonalCar"/>.
        /// <para>
        /// Nullable on purpose: <c>PersonalCar</c> is <c>0</c>, so a non-nullable enum
        /// could not distinguish "authored as PersonalCar" from "absent" -- and getting
        /// that wrong is what made a tank derive a car's steering.
        /// </para>
        /// </summary>
        public VehicleClass? VehicleClass { get; init; }

        /// <summary>
        /// ⭐ <c>CE-4621</c> MC-2 (docs/designs/vehicle-tactics/DESIGN_Motorcycle.md §2) — this TYPE's top speed off the road, as a factor on
        /// <see cref="MaxSpeedFwd"/>, on OPEN ground (a field, a meadow). A road is 1.0. <c>0</c> = not authored ⇒ 1.0 (every type authored
        /// before CE-4621 is unchanged). Read from the surface-class grid in the one ground integrator.
        /// </summary>
        public float OffRoadOpen { get; init; }

        /// <summary>⭐ <c>CE-4621</c> MC-2 — the same on SCRUB (low brush). <c>0</c> = not authored ⇒ 1.0.</summary>
        public float OffRoadScrub { get; init; }

        /// <summary>
        /// ⭐ <c>CE-4621</c> MC-2 / MC-2a — the same in a FOREST. <c>0</c> = not authored ⇒ 1.0 in the integrator AND today's per-class route rule
        /// (a wheeled mover kept out of woods); authored ⇒ the route planner may enter a wood at a cost of 1 / factor.
        /// </summary>
        public float OffRoadForest { get; init; }

        /// <summary>
        /// ⭐ <c>CE-13005</c> (MF-1 B-2, D-2; 📄 docs/DESIGN_Terrain_Height.md §10.1 VG-2) — the steepest grade this TYPE climbs (degrees): tanks and IFVs ~30,
        /// wheeled military ~25, pickups and cars ~20. <c>0</c> = not authored ⇒ the locomotion's default (<c>VehicleGrade.ClimbOf</c>: tracked 30, wheeled 20).
        /// The speed falls toward a crawl as the grade nears it, and no step climbs past it (on or off the navmesh).
        /// </summary>
        public float MaxClimbDegrees { get; init; }

        // ⛔ CE-2151 (R-2009 B2) — PassengerExposure MOVED to CarrierDefDto.Exposure (Gen.Carrier): one producer, the carrier's descriptor.
    }
}
