using Fdp.Core;
namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ECS component ID catalog for <c>FDP.Toolkit.Navigation.Contracts</c>.
    /// IDs 67–68 were previously defined in <c>Fdp.Core.GlobalComponentIds</c> and
    /// have been moved here as part of DB-MOD1-23.  The numeric values are unchanged to
    /// preserve ECS registry compatibility.
    /// </summary>
    // ⛔ ALIASES ONLY (CE-4628 follow-up, user 2026-11-19: "all component ids ... written at one single place"): every id lives in
    //   Fdp.Core GlobalComponentIds (values unchanged); a NEW id is added THERE, never here. Rail: ComponentIdCatalogueTests.
    public static class NavigationContractsComponentIds
    {
        // IDs 67–68: formerly in GlobalComponentIds, moved here (DB-MOD1-23).
        // The 20–49 toolkit block is full; these IDs remain in the 50–79 range
        // where they were originally allocated to avoid circular assembly dependencies.

        /// <summary><c>NavigationIntent</c> — CQRS command component carrying the Brain's navigation order.</summary>
        public const int NavigationIntent = GlobalComponentIds.NavigationIntent;

        /// <summary><c>NavigationStatus</c> — CQRS status component carrying the Muscle's navigation result.</summary>
        public const int NavigationStatus = GlobalComponentIds.NavigationStatus;

        // IDs 257-261: Nav subsystem v2 components (NAV-P0-T5).
        // IDs 69-73 cannot be used — they are occupied by FrustrationTicks, InFormationTag,
        // Faction, PerceptionReceptor, and TargetMemory in GlobalComponentIds.
        // The 257-261 block is in the extended 256-511 range (ecs-512-comps).

        /// <summary><c>NavAgentProfile</c> — locomotion profile used by the nav solver.</summary>
        public const int NavAgentProfile                = GlobalComponentIds.NavAgentProfile;

        /// <summary><c>NavigationCorridorMuscle</c> — Muscle-owned active corridor runtime state.</summary>
        public const int NavigationCorridorMuscle       = GlobalComponentIds.NavigationCorridorMuscle;

        /// <summary><c>NavigationCorridorPreview</c> — Brain-readable look-ahead of first 8 corridor waypoints.</summary>
        public const int NavigationCorridorPreview      = GlobalComponentIds.NavigationCorridorPreview;

        /// <summary><c>NavigationPathDetailsBuffer</c> — full waypoint snapshot fetched from the path registry.</summary>
        public const int NavigationPathDetailsBuffer    = GlobalComponentIds.NavigationPathDetailsBuffer;

        /// <summary><c>CrowdAgent</c> — tag component opting the entity into Detour crowd avoidance.</summary>
        public const int CrowdAgent                     = GlobalComponentIds.CrowdAgent;

        // CrowdMotorIntent is at 265, continuing the navigation block. 262-264 and 267-269 are free (CE-13274, R-4451: the navigation
        // fakes that held them are deleted).

        /// <summary>
        /// <c>CrowdMotorIntent</c> — engine-agnostic steering output written by
        /// <c>CrowdAgentUpdateSystem</c> (P2-T4) and read by <c>BulletCharacterMotor</c>
        /// (P1-T3, design §5.3).
        /// </summary>
        public const int CrowdMotorIntent               = GlobalComponentIds.CrowdMotorIntent;
    }
}
