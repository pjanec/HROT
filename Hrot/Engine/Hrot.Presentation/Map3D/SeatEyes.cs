using System.Numerics;
using Fdp.Core;
using Fdp.Interfaces;
using Fdp.Toolkit.Behavior.Components;
using Hrot.Common.Orders;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ <c>CE-11099</c> — the one piece of the seat rule that needs the presentation: a seated man's eye on the vehicle's DRAWN pose (<see cref="EntityBodyLayer3D.SwayOf"/>, a dragon's wingbeat bob, a motorcycle's bank).
/// The rest of <see cref="SeatSwitch"/> moved to <c>Hrot.Common.Orders</c> (the gateway's seat switch shares it); this reads the sway and hands it to the one eye rule there.
/// </summary>
public static class SeatEyes
{
    /// <summary>The eye of <paramref name="man"/> on <paramref name="bodies"/>' drawn pose of his vehicle; <see cref="SeatSwitch.TryEye(EntityRepository, Entity, ITkbDatabase?, out Vector3)"/> (the sim pose) when <paramref name="bodies"/> is null.</summary>
    public static bool TryEye(EntityRepository w, Entity man, ITkbDatabase? tkb, EntityBodyLayer3D? bodies, out Vector3 eye)
    {
        if (bodies is null || !w.IsComponentTypeRegistered<IsEmbarkedTag>() || !w.HasComponent<IsEmbarkedTag>(man)) return SeatSwitch.TryEye(w, man, tkb, out eye);
        return SeatSwitch.TryEye(w, man, tkb, bodies.SwayOf(w.GetComponentRO<IsEmbarkedTag>(man).VehicleEntity), out eye);
    }
}
