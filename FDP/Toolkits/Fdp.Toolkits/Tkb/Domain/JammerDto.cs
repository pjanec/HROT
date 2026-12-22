using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-7014</c> (City Battle §11 R-2; DESIGN_FPV_Drone §1 "jamming … later") — a type that JAMS the control link of small drones within
    /// <see cref="RadiusM"/>: a drone of ANOTHER force inside the bubble loses its link (<c>DroneJamming</c>) — an FPV in its dive falls where it is.
    /// </summary>
    [TkbDescriptor("Electronic.DroneJammer")]
    public record JammerDto
    {
        /// <summary>The bubble's radius (m) around the jammer.</summary>
        public float RadiusM { get; init; } = 400f;

        /// <summary>⭐ <c>CE-13083</c> (Drone_War §14.3 DW-24) — a SATCOM / GNSS jammer: it jams a drone linked by SATELLITE (<see cref="DroneLinkSource.Satellite"/>) and nothing
        /// else; an ordinary jammer (false) jams a radio link to an HQ or a relay and never a satellite one.</summary>
        public bool Satcom { get; init; }

        /// <summary>⭐ <c>CE-13044</c> (Trench_Fighting §6, R-5) — transmitting from its creation (a vehicle jammer, the post's) or silent until switched on (a hand-held
        /// one, <c>JammerEmissions.Switch</c>). Either way it transmits through the ONE emission record the direction finding reads (R-1).</summary>
        public bool StartsOn { get; init; } = true;
    }
}
