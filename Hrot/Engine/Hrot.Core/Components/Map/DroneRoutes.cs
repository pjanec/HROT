using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;

namespace Hrot.Map.Common.Components;

/// <summary>
/// ⭐ CE-2513 / CE-4851 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.7 DT3-1, §8 D3) — THE rule that says which route a drone station flies: its device's <see cref="ControlledEntities"/> slot 1 when that is a live
/// <see cref="RoutePlan"/>, else none. ONE implementation for the station's own tick (<c>DroneStationBehavior.RouteOf</c>) and for the debrief page's map, which walks man → station → device the way <see cref="OperatedDrones"/> does.
/// </summary>
public static class DroneRoutes
{
    /// <summary>The route <paramref name="device"/> (a drone ground station) flies, or null.</summary>
    public static Entity OfDevice(EntityRepository world, Entity device)
    {
        if (!world.IsComponentTypeRegistered<ControlledEntities>() || !world.HasComponent<ControlledEntities>(device)) return Entity.Null;
        var r = world.GetComponentRO<ControlledEntities>(device).Resolve(world, 1);
        return !r.IsNull && world.IsAlive(r) && world.HasManagedComponent<RoutePlan>(r) ? r : Entity.Null;
    }

    /// <summary>The route of the drone <paramref name="subject"/> operates (his station's devices, in order), or null. Once per debrief: stack-only, 0 B.</summary>
    public static Entity Of(EntityRepository world, Entity subject)
    {
        if (subject.IsNull || !world.IsAlive(subject) || OperatedDevices.StationOf(world, subject, null) is not { } station) return Entity.Null;
        System.Span<Entity> devices = stackalloc Entity[8];
        int n = OperatedDevices.Of(world, station, devices);
        for (int i = 0; i < n; i++) { var r = OfDevice(world, devices[i]); if (!r.IsNull) return r; }
        return Entity.Null;
    }
}
