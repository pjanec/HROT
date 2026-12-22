using System.Collections.Generic;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Components
{
    /// <summary>
    /// ⭐ <c>CE-13088</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §14.10 DW-28 / DW-29) — the strike groups a drone HQ ASKED to be created and is
    /// waiting for (creation is a cross-cluster operation, R-2081 — nothing local and immediate; the <c>OneManCommand</c> pattern, CE-2375). Each is recognised by NAME
    /// when it appears (no creation result reaches the brain node). Brain-local; a record — immutable, replaced whole (CLAUDE.md "NEW COMPONENTS").
    /// </summary>
    [DataPolicy(DataPolicy.NoScenario | DataPolicy.NoReplay)]
    [ComponentId(GlobalComponentIds.PendingStrikeGroups)]
    public sealed record PendingStrikeGroups
    {
        public IReadOnlyList<PendingStrikeGroup> Groups { get; init; } = System.Array.Empty<PendingStrikeGroup>();
    }

    /// <summary>One asked-for strike group: its name, its drones (by name and type), the play to give it, and when it was asked.</summary>
    public sealed record PendingStrikeGroup
    {
        public string GroupName { get; init; } = "";
        public IReadOnlyList<string> DroneNames { get; init; } = System.Array.Empty<string>();
        public IReadOnlyList<long> DroneTypes { get; init; } = System.Array.Empty<long>();
        public string Play { get; init; } = "";
        public string ParamsJson { get; init; } = "";
        public SimInstant AskedAt { get; init; }
    }
}
