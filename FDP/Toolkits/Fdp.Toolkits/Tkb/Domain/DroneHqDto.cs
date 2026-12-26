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

        /// <summary>⭐ <c>CE-19048</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10 F-7) — and this far (m) to its LEFT (negative: right): a hull's boats appear BESIDE it, one behind the other along it,
        /// never ahead of a bow under way. 0 = straight ahead, side by side, as before.</summary>
        public float LaunchSideM { get; init; }

        /// <summary>Damaged (below its health's full value): no launch until this long (s) has passed since the last damage.</summary>
        public float RepairSeconds { get; init; } = 120f;

        /// <summary>⭐ <c>CE-19028</c> (📄 docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3a) — the <c>Id</c> of the vehicle's own opening its drones come out
        /// of, one by one, once it is fully open; the place is that opening's hinge point (vehicle frame). −1: none — all at once beside it, as a post does.</summary>
        public int ReleaseOpening { get; init; } = -1;

        /// <summary>Through a hatch: how many drones one launch order releases (0 = the whole stock).</summary>
        public int PerLaunch { get; init; }

        /// <summary>Through a hatch: the least pause (s) between two drones; the next one also waits until the last is clear of the hatch.</summary>
        public float ReleaseGapSeconds { get; init; } = 2f;
    }
}
