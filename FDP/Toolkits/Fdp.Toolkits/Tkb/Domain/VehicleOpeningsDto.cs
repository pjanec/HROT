using System.Collections.Generic;
using System.ComponentModel;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>⭐ <c>CE-4670</c> (VA-8) — what an opening is: a hatch a crewman's head comes out of, a door, a ramp, a cargo door.</summary>
    public enum OpeningKind : byte
    {
        Hatch = 0,
        Door = 1,
        Ramp = 2,
        CargoDoor = 3,
    }

    /// <summary>⭐ <c>CE-13409</c> (§6h) — WHICH door it is, as every renderer names it. Two leaves of one double door carry the same name (an ambulance's <see cref="Rear"/>).</summary>
    public enum DoorName : byte
    {
        Unnamed = 0,
        FrontLeft = 1,
        FrontRight = 2,
        RearLeft = 3,
        RearRight = 4,
        Rear = 5,
        SideLeft = 6,
        SideRight = 7,
    }

    /// <summary>⭐ <c>CE-13409</c> (§6h, agreed with the IG) — how a man gets in through a door: a DESIGNER's fact per type, never read off the heights.</summary>
    public enum BoardingStyle : byte
    {
        /// <summary>A car: he steps in and sits down.</summary>
        Sit = 0,
        /// <summary>A jeep, an SUV, a van's cab: one step up, then he sits.</summary>
        StepUp = 1,
        /// <summary>A truck's cab, a tracked vehicle's hatch: he climbs with his hands.</summary>
        Climb = 2,
    }

    /// <summary>
    /// ⭐ <c>CE-4670</c> (VA-S2, VA-8; docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md §4) — ONE opening of a vehicle type: its id (the
    /// renderer's key, stable per type), its kind, the SEAT ROLES it serves (a class template cannot know a type's seat indices — a man boarding a seat of a
    /// served role opens it), how long it takes to open, and the model socket a renderer maps it to.
    /// </summary>
    public record OpeningDto
    {
        [Description("The opening's id, stable per type (a renderer keys its model part by it).")]
        public byte Id { get; init; }

        [Description("Hatch, Door, Ramp or CargoDoor.")]
        public OpeningKind Kind { get; init; }

        [Description("The seat roles it serves: a man boarding or leaving a seat of one of these roles opens it.")]
        public List<SeatRole> Roles { get; init; } = new();

        [Description("Seconds to open fully (and to close).")]
        public float OpenSeconds { get; init; } = 1f;

        [Description("The model socket a renderer maps the opening to.")]
        public string? Socket { get; init; }

        // ⭐⭐ CE-13409 (§6h) — a door men board through: its name, the SEATS it serves, where a man stands to use it, and how he gets in
        [Description("Door: which one it is (FrontLeft, RearRight, ...).")]
        public DoorName Name { get; init; }

        [Description("The seats (indices of this type) it serves; empty = every seat of the roles.")]
        public List<int> Seats { get; init; } = new();

        [Description("Door: how a man gets in through it.")]
        public BoardingStyle Style { get; init; }

        [Description("Door: where a man stands outside to use it, in the vehicle's frame (m: x forward, y left; on the ground). Both 0 = not declared: he boards beside the hull.")]
        public float PointX { get; init; }
        [Description("Door: where a man stands outside to use it: y (m, left).")]
        public float PointY { get; init; }

        // ⭐ CE-13409 step 2 — measured in the IG's boarding lab: getting out ends nearer the car than getting in begins
        [Description("Door: where he stands when he has got out by it, in the vehicle's frame (m). Both 0 = at the point he boards from.")]
        public float ExitPointX { get; init; }
        [Description("Door: where he stands when he has got out by it: y (m, left).")]
        public float ExitPointY { get; init; }

        /// <summary>Does it say where he stands after getting out?</summary>
        public bool HasExitPoint => ExitPointX != 0f || ExitPointY != 0f;

        /// <summary>Does it say where a man stands to use it?</summary>
        public bool HasPoint => PointX != 0f || PointY != 0f;

        [Description("A type's override only: true drops the class template's opening of this id.")]
        public bool Remove { get; init; }

        // ⭐ CE-3746 (Vehicles_With_Decks H-7 / H-8, slice A) — a RAMP's shape, in the vehicle's frame (x forward, z up): the hinge, its length and width, and how far
        //   it turns from up to down (the LCM's (7.54, 0, 0.27), 95°: unreal-ig's kit). Length 0 = no shape (a man leaves beside the hull as before).
        [Description("Ramp, door: the hinge's x in the vehicle's frame (m, forward).")]
        public float HingeX { get; init; }
        [Description("Ramp, door: the hinge's y in the vehicle's frame (m, left).")]
        public float HingeY { get; init; }
        [Description("Ramp, door: the hinge's z in the vehicle's frame (m, up).")]
        public float HingeZ { get; init; }
        [Description("Ramp: its length from the hinge to its lip (m); 0 = no ramp shape.")]
        public float LengthM { get; init; }
        [Description("Ramp: its width (m).")]
        public float WidthM { get; init; }
        [Description("Ramp: how far it turns from up (closed, vertical) to down (degrees, outward about the hinge).")]
        public float DownDegrees { get; init; } = 90f;
        // ⭐ CE-3785 — which way it opens, in the vehicle's frame: 0 = forward (+x, the LCM's bow ramp), 180 = aft (a cargo aircraft's or an APC's rear ramp), 90 = to the left
        [Description("Ramp: the way it opens, in the vehicle's frame (degrees, 0 = forward, 180 = aft, 90 = left).")]
        public float FacingDegrees { get; init; }
        [Description("Ramp: a ship's GANGWAY - down by itself while she lies still with its foot ashore, up before she sails.")]
        public bool Gangway { get; init; }   // ⭐ CE-19038 (docs/designs/naval/DESIGN_Gangway.md G-4)
    }

    /// <summary>
    /// ⭐ <c>CE-4670</c> (VA-8; HL-12's rule — 🔒 "not for each tkb type separately (class templates?), but customizable per tkb type if really needed") — a TKB
    /// type's SPARSE override of its class's openings (the class template rides on the body profile matched by DIS class, <c>bodies.json</c>): an entry with
    /// the id of a class opening replaces it, <see cref="OpeningDto.Remove"/> drops it, a new id adds one.
    /// </summary>
    [TkbDescriptor("Gen.Openings")]
    public record VehicleOpeningsDto
    {
        public List<OpeningDto> Openings { get; init; } = new();
    }
}
