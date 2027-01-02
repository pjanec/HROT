using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ CE-2168 (docs/designs/motion-models/DESIGN_Motion_Domains.md MD-A) — HOW a body moves. The class picks the motion DOMAIN (which
    /// module moves it: ground, air, naval) and, inside it, the motion MODEL. <c>VehicleClass</c> stays the ground preset key.
    /// </summary>
    public enum LocomotionClass : byte
    {
        /// <summary>Not stated (a type with no motion, or one built before CE-2168: read by its <c>VehicleParams</c>).</summary>
        Unknown = 0,
        Pedestrian = 1,
        Wheeled = 2,
        Tracked = 3,
        /// <summary>A helicopter, a quadcopter: hovers, climbs, yaws (MD-H's first air class).</summary>
        Rotorcraft = 4,
        /// <summary>Later — a table row that fails loudly until built (MD-H).</summary>
        FixedWing = 5,
        /// <summary>Later — a boat on the water (the naval domain).</summary>
        Surface = 6,
        /// <summary>Later — ONE ground model composing the wheeled and boat integrators by the surface below (MD-F).</summary>
        Amphibious = 7,
        /// <summary>⭐ Airborne insertion B-2 (D-2) — a man sliding down a fast rope (<c>RopeSlideModel</c>). Never a type's class: implied by
        /// his <c>Descent</c>.</summary>
        Rope = 8,
        /// <summary>⭐ Airborne insertion B-2 (D-2) — a man under (or falling before) a canopy (<c>ParachuteModel</c>). Never a type's class.</summary>
        Parachute = 9,
        /// <summary>⭐ <c>CE-4623</c> AB-2 (Animals AR-1) — a four-legged ANIMAL on the ground (cattle, horses, dogs …): turns while it moves
        /// (no human turn-then-walk), never a PERSON to the hit band, the fire hold, gas or the crowd. Its own ground model row.</summary>
        Quadruped = 10,
        /// <summary>⭐ <c>CE-4623</c> AB-2 (Animals AR-2) — a BIRD in the air (a flock entity or a lone bird): a light point-mass model, ⛔ NOT an
        /// aircraft (radar, the radar warning, air contacts and air defence never see it).</summary>
        Bird = 11,
        /// <summary>⭐ <c>CE-19010</c> (docs/designs/undersea/DESIGN_Undersea_Warfare.md US-1, §10 F-1) — a submarine: a boat (<see cref="Surface"/>'s motion model) that can also dive (<c>Gen.Dive</c>).</summary>
        Subsurface = 12,
        /// <summary>⭐ <c>CE-13481</c> (docs/designs/animals/DESIGN_Sea_Animals.md SA-2) — an ANIMAL in the water (a dolphin, a shark): swims at a depth, pitches, rolls into its turns, leaps. Never a vessel, never a person.</summary>
        SeaAnimal = 13,
    }

    /// <summary>⭐ CE-2168 (MD-A) — the TKB descriptor <c>Gen.Locomotion</c>: the type's <see cref="LocomotionClass"/>.</summary>
    [TkbDescriptor("Gen.Locomotion")]
    public record LocomotionDto
    {
        public LocomotionClass Class { get; init; }

        /// <summary>⭐ <c>CE-3841</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-4) — the deepest water (m) the type fords UNPREPARED (no snorkel, no kit); for an
        /// amphibian, the depth at which it FLOATS. 0 = not authored ⇒ the class default (<c>Locomotions.FordingDepthOf</c>: wheeled 0.3, tracked 1.0, amphibious 1.1).</summary>
        public float FordingDepthM { get; init; }

        /// <summary>⭐ <c>CE-3841</c> (VW-4) — an amphibian's speed AFLOAT (m/s); 0 = not authored ⇒ <c>Locomotions.DefaultWaterSpeedMps</c> (2.0). Ignored by a type that does not float.</summary>
        public float WaterSpeedMps { get; init; }

        /// <summary>⭐ <c>CE-3841</c> (VW-4, VW-11a) — 1 when the RUNNING GEAR is tracks (an amphibian on tracks — the AAV7); a <see cref="LocomotionClass.Tracked"/> type is tracked whatever this says.</summary>
        public byte Tracks { get; init; }
    }
}
