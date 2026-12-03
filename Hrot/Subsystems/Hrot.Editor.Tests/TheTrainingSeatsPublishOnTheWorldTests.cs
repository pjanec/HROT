using Fdp.Core;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-4820 — <c>TrainingStationCore.Tick</c> publishes its <c>TrainingSeats</c> as the node world's managed singleton (gateway DD-039 P-5, R-165). The type carried no
/// <c>[ComponentId]</c>, so the publish threw on the first frame of every editor run (every scenario crashed, exit 134). 🔴 Red-proof (compiles): drop the attribute ⇒ red.
/// </summary>
public sealed class TheTrainingSeatsPublishOnTheWorldTests
{
    [Fact]
    public void TheSeats_AreAManagedSingleton_TheWorldAccepts()
    {
        using var world = new EntityRepository();
        var seats = new Hrot.Training.Station.TrainingSeats(() => world, () => null, () => null, () => default, () => null);
        world.SetSingletonManaged(seats);
        Assert.Same(seats, world.GetSingletonManaged<Hrot.Training.Station.TrainingSeats>());
    }
}
