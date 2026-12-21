using Fdp.Toolkit.Tkb.Attributes;

namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-13027</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §12.1 DW-9 / DW-10, §12.2) — a type that is a DRONE HQ: its drones launch and land at
    /// <see cref="LaunchForwardM"/> ahead of it and their link's station is its position (<c>DroneHqs.StationOf</c>); damaged, it launches nothing until
    /// <see cref="RepairSeconds"/> have passed (<c>DroneHqs.CanLaunch</c>). ⭐ It is also the DW-4 role: a drone strike's "drone crew" is a type carrying this
    /// (and EW is one carrying <see cref="JammerDto"/>) — no separate role field. ⚠ Design values, not sourced.
    /// </summary>
    [TkbDescriptor("Gen.DroneHq")]
    public record DroneHqDto
    {
        /// <summary>Where its drones launch and land: this far (m) ahead of it, on the ground.</summary>
        public float LaunchForwardM { get; init; } = 6f;

        /// <summary>Damaged (below its health's full value): no launch until this long (s) has passed since the last damage.</summary>
        public float RepairSeconds { get; init; } = 120f;
    }
}
