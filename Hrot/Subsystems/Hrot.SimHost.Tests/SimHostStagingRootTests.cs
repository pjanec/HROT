using Hrot.Common.Infrastructure;
using Hrot.SimHost;
using Xunit;

namespace Hrot.SimHost.Tests;

/// <summary>
/// ⭐⭐ CE-3731 — the SimHost reads its staged scenario header from its NODE staging root (<c>&lt;root&gt;/nodes/node-N</c>, the root <see cref="HrotNodeConfig.ForNode"/>
/// gives the config — CE-4013 D13), where the gateway stages it. 📐 It was handed the bare root, so on a cluster the SimHost alone never loaded a scenario's terrain
/// overlay (its houses, trenches, ladders): <c>GET /terrain/levels</c> at lt-ladder-roof's house = the ground on the SimHost, the roof on every other node.
/// 🔴 Red-proof: take the root from anywhere but the config ⇒ the bare root.
/// </summary>
public sealed class SimHostStagingRootTests
{
    [Fact]
    public void TheSimHostsStagingRoot_IsItsNodeConfigsPerNodeRoot()
    {
        var config = HrotNodeConfig.ForNode(0, 7, "SimHost", participant: null, stagingRoot: "/tmp/hrot-staging");
        var boot = new SimHostNodeBootstrapper(networkFactory: null, Fdp.Core.NodeRole.MuscleGround, eventHistoryService: null, config);
        Assert.Equal(config.LocalTempRoot, boot.LocalTempRoot);
        Assert.Equal(Fdp.Toolkit.Orchestration.OrchestrationConstants.GetNodeStagingRoot("/tmp/hrot-staging", 7), boot.LocalTempRoot);
    }
}
