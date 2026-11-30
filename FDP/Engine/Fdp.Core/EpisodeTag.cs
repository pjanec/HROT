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
    }
}
