using System.Collections.Generic;

namespace Hrot.Common.EntityCreation
{
    /// <summary>
    /// ⭐⭐ <c>CE-13108</c> (W&amp;B §10.9 A3 — 🔒 the review: <i>"ONE boat request carries its load"</i>) — a REQUEST-ONLY part of a host's creation: the men to create IN it (TKB types, in seat
    /// order) and the unit they belong to (its network id, 0 = none). <c>CreateEntityRequestSystem</c> takes it OFF the host's components and spawns each man as a seat preset (the same
    /// path as the type's crew, <c>SeatPresets.LoadSeats</c>), subordinated to <paramref name="SquadNetworkId"/> (<c>InitialUnitSubordinateIntent</c>). ⛔ Never a component: it is
    /// consumed by the creation and never reaches an entity. A caller that creates a boat mid-run with a squad aboard passes it (behaviors' wave play, CE-13109's stock).
    /// </summary>
    /// <remarks>⭐ <c>CE-13111</c> (W&amp;B §10.11 D-2, approved by the user <c>2026-12-22</c>) — <paramref name="Names"/>: each man's name, in the same order as
    /// <paramref name="Men"/> (the squad's own scheme, <c>CompositeMembers</c>: "&lt;squad&gt; A Rifleman"); null or short ⇒ the rest take their type's name.</remarks>
    public sealed record CarriedLoad(IReadOnlyList<long> Men, int SquadNetworkId, IReadOnlyList<string>? Names = null);
}
