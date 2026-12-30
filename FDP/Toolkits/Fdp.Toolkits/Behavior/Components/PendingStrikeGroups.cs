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

        /// <summary>⭐ <c>CE-13316</c> (drone, 2026-12-30) — the behaviour each launched VEHICLE takes, as distinct from <see cref="Play"/>, which is the
        /// GROUP's. ⚠ They are not interchangeable: 📐 measured, giving a group a per-vehicle behaviour (<c>CityPatrol</c>) CRASHED the sim —
        /// <c>InvalidOperationException: Entity … missing NavigationIntent</c> — because a unit is not a thing that drives. Empty = none.</summary>
        public string PlayEach { get; init; } = "";

        public string ParamsJson { get; init; } = "";
        public SimInstant AskedAt { get; init; }

        /// <summary>⭐ <c>CE-19028</c> — a launch out of the carrier's hatch, one by one, until its group runs its play; null: all asked for at once (the post's way).</summary>
        public HatchRelease? Release { get; init; }
    }

    /// <summary>⭐ <c>CE-19028</c> — the stages of a release through a hatch: the carrier slows down · its hatch opens · the drones come out · all are out, the group waits to be
    /// given its play · it was given it, until it is seen running it (📐 the order to it lands a frame later: a launch that ended here was done before its group had anything).</summary>
    public enum HatchStage : byte { Stopping = 0, Opening = 1, Releasing = 2, AllOut = 3, HandedOver = 4 }

    /// <summary>
    /// ⭐ <c>CE-19028</c> (📄 docs/designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md §3a) — how far a release through a hatch has come. The release is a stage of the
    /// CARRIER: it ends when the group is given its play. Replaced whole at each step (a handful per launch), never in place.
    /// </summary>
    public sealed record HatchRelease
    {
        public HatchStage Stage { get; init; }
        /// <summary>When the stage began.</summary>
        public SimInstant Since { get; init; }
        /// <summary>Drones asked for so far, and how many of them have appeared and been sent up.</summary>
        public int Asked { get; init; }
        public int Rising { get; init; }
        /// <summary>When the last one was asked for.</summary>
        public SimInstant LastAskedAt { get; init; }
    }
}
