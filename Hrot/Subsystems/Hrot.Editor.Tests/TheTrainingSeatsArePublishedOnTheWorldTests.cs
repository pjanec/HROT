using Fdp.Core;
using Hrot.Training.Station;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ gateway DD-039 P-5 (R-165) — the station core publishes its <see cref="TrainingSeats"/> on the node's world on its tick, so a node extension (the
/// SimNetGateway's trainee seats) drives THESE seats, and re-publishes them for a new world. 🔴 Found live by unreal-ig (`0585902b1`): the publication
/// threw "missing a [ComponentId]" on the editor's first frame — no rail ticked the core over a REAL world. Red-proof: drop the <c>[ComponentId]</c> on
/// <c>TrainingSeats</c> ⇒ this throws.
/// </summary>
public sealed class TheTrainingSeatsArePublishedOnTheWorldTests
{
    [Fact]
    public void TheCoresTick_PublishesItsSeats_OnTheWorld_AndOnANewOne()
    {
        var world = new EntityRepository();
        EntityRepository current = world;
        var core = new TrainingStationCore(new TrainingStationServices(
            World: () => current, EntityMap: () => null, Geo: () => null, NodeId: () => new NodeId(1), NodeName: () => "editor",
            Gate: () => null, Cluster: () => null, Send: _ => { }, Host: () => null, Service: () => null,
            TimeTransport: () => null, RecordingFile: () => null, UiWorld: () => null, DebriefBody: () => null,
            Staged: () => false, PostToSim: (_, _) => { }));

        core.Tick(0.016f);
        Assert.True(world.HasSingletonManaged<TrainingSeats>());
        Assert.Same(core.Seats, world.GetSingletonManaged<TrainingSeats>());

        var next = new EntityRepository();   // a world replaced (a load) ⇒ published there too
        current = next;
        core.Tick(0.016f);
        Assert.Same(core.Seats, next.GetSingletonManaged<TrainingSeats>());
    }
}
