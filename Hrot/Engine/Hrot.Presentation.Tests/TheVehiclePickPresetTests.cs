using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Hrot.Presentation.Map;
using Xunit;

namespace Hrot.Presentation.Tests;

/// <summary>⭐ <c>CE-6700</c> — a field that names something to board takes a vehicle, never a squad or a man. 🔴 Red-proof: the factory's
/// "vehicles" branch removed ⇒ the preset is unknown and everything matches.</summary>
public sealed class TheVehiclePickPresetTests
{
    [Fact]
    public void CE6700_VehiclesPreset_TakesCarriersOnly()
    {
        using var world = new EntityRepository();
        world.RegisterComponent<PassengerBuffer>();
        world.RegisterComponent<PersonCarrier>();
        var truck = world.CreateEntity(); world.AddComponent(truck, new PassengerBuffer());
        var man = world.CreateEntity(); world.AddComponent(man, new PassengerBuffer()); world.AddComponent(man, new PersonCarrier());
        var squad = world.CreateEntity();

        var filter = new HrotEntityFilterFactory(world).CreateFilter(new[] { HrotEntityFilterFactory.VehiclesPreset });

        Assert.True(filter.IsMatch(truck));
        Assert.False(filter.IsMatch(man));
        Assert.False(filter.IsMatch(squad));
    }
}
