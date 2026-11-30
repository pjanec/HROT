using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Modules.Geographic;
using Fdp.Toolkit.Replication.Services;
using Hrot.Common.Orders;

namespace Hrot.Gameplay;

/// <summary>
/// ⭐ CE-4726a (📄 docs/designs/training/DESIGN_Training_Data_And_Rules.md §32 SE-1; Player Join §12.2-§12.3, Q114) — THE seat recipe: one further STATION of a node, as the gateway and the training flow
/// make it, over the node's in-process <see cref="LocalGameplayHub"/>. A client end of the hub, a <c>register: false</c> <see cref="DeployFlowSystem"/> (found by <see cref="DeployFlowSystem.Of(EntityRepository?, int)"/>, never
/// as the world's own), the <see cref="PlayerSlotReaderSystem"/> that feeds it its slot, and the seat's own <see cref="EntityOrders"/> (<c>Station</c> = the seat's), which the flow possesses through. ⛔ Ticked by its OWNER
/// (<see cref="Tick"/>) on the node's main thread — it registers no system. The editor test, a gateway and <c>TrainingSeats</c> all build seats here: ONE recipe.
/// </summary>
public sealed class LocalSeat : IDisposable
{
    private readonly EntityRepository _world;

    public StationId Station { get; }
    public LocalGameplayEnd End { get; }
    public EntityOrders Orders { get; }
    public PlayerSlotReaderSystem Slots { get; }
    public DeployFlowSystem Flow { get; }

    private LocalSeat(EntityRepository world, NetworkEntityMap map, IGeographicTransform? geo, StationId station)
    {
        _world = world;
        Station = station;
        End = LocalGameplayHub.Of(world).ClientEnd();
        Orders = new EntityOrders(world, map, geo) { Station = station.Value };
        // the editor IS the all-in-one server and always live to its own seats: the gate, the cluster state and the server are not waited for (the seats test's env)
        var env = new DeployFlowEnvironment(() => true, () => true, () => true, unit => { var r = Orders.Possess(unit); return (r.Accepted, r.Detail); });
        Flow = new DeployFlowSystem(End, world, map, station.Value, env, register: false);
        Slots = new PlayerSlotReaderSystem(End, () => Flow.ServerExists);
        Flow.Slots = Slots.TryGetSlot;
    }

    /// <summary>A seat of <paramref name="station"/> on the node whose world, entity map and geo transform are given.</summary>
    public static LocalSeat Create(EntityRepository world, NetworkEntityMap map, IGeographicTransform? geo, StationId station)
    {
        ArgumentNullException.ThrowIfNull(world); ArgumentNullException.ThrowIfNull(map);
        return new LocalSeat(world, map, geo, station);
    }

    /// <summary>One frame of the seat: the slot reader, then the flow (the order the node's own client pack ticks them).</summary>
    public void Tick(float deltaTime = 0.016f)
    {
        Slots.Execute(_world, deltaTime);
        Flow.Execute(_world, deltaTime);
    }

    /// <summary>The seat ends: a man it plays is released (<see cref="DeployFlowSystem.Leave"/>), the flow is forgotten and the end closes.</summary>
    public void Dispose()
    {
        if (Flow.State == DeployFlowState.Playing || Flow.State == DeployFlowState.TakingControl) Flow.Leave();
        Flow.Unregister();
        End.Dispose();
    }
}
