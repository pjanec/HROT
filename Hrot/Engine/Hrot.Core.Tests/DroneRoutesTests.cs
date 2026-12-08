using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Behavior.Possession;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Replication.Components;
using Hrot.Map.Common.Components;
using Xunit;

namespace Hrot.Core.Tests;

/// <summary>
/// ⭐ CE-4851 — <see cref="DroneRoutes"/>, THE rule that names a drone station's route (the device's <c>ControlledEntities</c> slot 1, a live <see cref="RoutePlan"/>): the station's own tick and the drone debrief's map read it here.
/// ✅ Red-proof: reading slot 0 instead of slot 1 ⇒ both rows go red.
/// </summary>
public sealed class DroneRoutesTests
{
    private static (EntityRepository W, Entity Man, Entity Device, Entity Route) World(bool withRoute)
    {
        var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<ControlledEntities>(); w.RegisterComponent<PossessedBy>(); w.RegisterComponent<DeviceInfo>(); w.RegisterManagedComponent<RoutePlan>();
        var route = w.CreateEntity(); w.AddComponent(route, new NetworkIdentity { Value = 71 });
        if (withRoute) w.SetManagedComponent(route, new RoutePlan { Waypoints = new[] { new RouteWaypoint { Position = new Vector3(0, 0, 0) }, new RouteWaypoint { Position = new Vector3(0, 100, 0) } } });
        var device = w.CreateEntity(); w.AddComponent(device, new NetworkIdentity { Value = 72 }); w.AddComponent(device, new DeviceInfo { DeviceType = 1 });
        w.AddComponent(device, new ControlledEntities { Entity0 = new EntityLink(new EntityRef(70)), Entity1 = new EntityLink(new EntityRef(71)) });
        w.AddComponent(device, new PossessedBy { StationNodeId = (StationId)3, Mode = PossessionMode.Operated, Epoch = 1 });
        var man = w.CreateEntity(); w.AddComponent(man, new PossessedBy { StationNodeId = (StationId)3, Mode = PossessionMode.Fps, Epoch = 1 });
        return (w, man, device, route);
    }

    [Fact]
    public void TheDevicesSlotOne_IsItsRoute_AndTheManFindsItThroughHisStation()
    {
        var (w, man, device, route) = World(withRoute: true);
        Assert.Equal(route, DroneRoutes.OfDevice(w, device));
        Assert.Equal(route, DroneRoutes.Of(w, man));
        w.Dispose();
    }

    [Fact]
    public void ASlotOneThatIsNoRoute_OrAManWithNoStation_HasNone()
    {
        var (w, man, device, _) = World(withRoute: false);   // the entity named exists but carries no RoutePlan
        Assert.True(DroneRoutes.OfDevice(w, device).IsNull);
        Assert.True(DroneRoutes.Of(w, man).IsNull);
        Assert.True(DroneRoutes.Of(w, Entity.Null).IsNull);
        var bystander = w.CreateEntity();
        Assert.True(DroneRoutes.Of(w, bystander).IsNull);
        w.Dispose();
    }
}
