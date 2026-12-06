using Fdp.Core;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.NetworkSpawning;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Scenario;
using Hrot.Core.Network;

namespace Hrot.CGF.Orchestration.Handlers
{
    /// <summary>
    /// ⭐ CE-4764 (DESIGN_Training_Data_And_Rules §40 EP-10) — the ONE factory of a node's episode handlers. <c>CgfNodeBootstrapper</c> and <c>EditorNodeBootstrapper</c> both call it, so the two hosts
    /// agree BY CONSTRUCTION (the editor used to pass an empty list: a StartEpisode there was ACKed "not participating" and spawned nothing). Builds the ONE <see cref="CgfEpisodeLoadHandler"/> —
    /// never the default <c>ReferenceEpisodeLoadHandler</c> beside it (two handlers for one op on one node).
    /// </summary>
    public static class EpisodeHandlers
    {
        /// <param name="scenarioLoader">Where a scenario episode's JSON comes from (the node's own loader).</param>
        public static IClusterStateHandler[] For(
            ScenarioSerializer serializer, IScenarioLoader scenarioLoader, StagingEntityExtractor extractor,
            INetworkIdAllocator idAllocator, EntityRepository world, ScenarioBehaviorRemapper? remapper)
        {
            EpisodeRemovalSystem.Register();   // ⭐ CE-4766 (§42 EP-22) — the serial wait between the two steps of a stop, on EVERY host that composes the handler (it runs in the brains' pre-pass)
            return new IClusterStateHandler[] { new CgfEpisodeLoadHandler(serializer, scenarioLoader, extractor, idAllocator, world, remapper) };
        }
    }
}
