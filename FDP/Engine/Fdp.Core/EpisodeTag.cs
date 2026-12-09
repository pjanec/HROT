using System;

namespace Fdp.Core
{
    /// <summary>
    /// ECS tag component marking an entity as belonging to a specific episode.
    /// Episode recorders use <c>Query().With&lt;EpisodeTag&gt;().Build()</c> as their
    /// entity-filter predicate so that only episode entities enter the episode's
    /// <c>AsyncRecorder</c>.  Episode load handlers stamp this tag on every entity
    /// created during a episode load (<c>asEpisode: true</c>).
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Canonical type:</b> This is the single authoritative <c>EpisodeTag</c> for the
    /// entire FDP platform.  <c>FDP.Toolkit.Replay</c> and <c>FDP.Toolkit.Scenario</c>
    /// both use this definition to guarantee that episode-membership queries are consistent.
    /// Component ID 84 is reserved for this type across all toolkits.
    /// </para>
    /// <para>
    /// <b>Data policy:</b> Marked <see cref="DataPolicy.NoScenario"/> — this is a runtime
    /// marker stamped at load time and must never appear in persisted scenario files.
    /// </para>
    /// </remarks>
    [ComponentId(GlobalComponentIds.EpisodeTag)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct EpisodeTag
    {
        /// <summary>Identifier of the episode this entity belongs to.</summary>
        public EpisodeId EpisodeId;

        /// <summary>
        /// ⭐ CE-4776 (DESIGN_Training_Data_And_Rules §43 OS-1) — the network id of the SITE the episode runs at (the course's <c>At</c> entity); 0 = no site. It travels with the tag:
        /// the expander copies the whole struct onto every child of a tagged instance (CE-4740), so a <c>MemberEvaluation</c> with <c>members: "site"</c> reads its OWN tag.
        /// </summary>
        public int SiteNetworkId;

        /// <summary>
        /// ⭐ CE-4744 (DESIGN_Training_Data_And_Rules §44 L-2) — the sim time (s) the course STARTED: stamped with the tag by the episode load, copied whole with it onto every child (so a member instance made later still carries
        /// the course's own start). An objective reads its deadline in COURSE time, <c>now − StartedAt</c> (0 here = a scenario, where it is world time). Recorded, no migration, no wire descriptor.
        /// </summary>
        public double StartedAt;

        /// <summary>
        /// ⭐ CE-2515 B (drone training §9.9 DB-3) — the salt of the random DRAW this episode's course was started with (<see cref="Guid.Empty"/> = none: a scenario episode). It travels with the tag onto every child, so a macro a child INSERTS at runtime
        /// (a trainee's kit) draws from it too — read from the inserter's OWN tag (the per-entity parallel rule forbids reading the instance entity). Recorded; no migration.
        /// </summary>
        public Guid DrawSalt;

        /// <summary>⭐ CE-2515 B — the variant the draw was made under; −1 = the host scenario's own.</summary>
        public int DrawVariant;
    }
}
