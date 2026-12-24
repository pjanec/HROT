using System.Collections.Generic;
using System.Numerics;
using Fdp.Interfaces;
using Fdp.Toolkit.Terrain;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐ <c>CE-6623</c> (docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.13 TE-3; found walking tutorial T17) — what a placed PATH car (a train car:
/// TKB <see cref="TrackDto"/> with <see cref="TrackKind.Path"/>) is BORN with: its route, two stations — where it stands and <see cref="DefaultRouteM"/> along its heading —
/// as an <c>EditablePolyline</c> of offsets from its origin (the frame <see cref="TrackStops.Of"/> reads, and Edit Shape edits as it is). ⛔ Before: no route ⇒ no stops ⇒
/// the car never moved, and Edit Shape had nothing to edit. A lift car gets nothing (its stops are FOUND, §7.6a TR-2). Called by <c>ScenarioSpawnAdapter.ArmPlacement</c>.
/// </summary>
public static class TrackBirth
{
    /// <summary>How far ahead (m) a new path car's second station is: long enough to see and drag at the default zoom.</summary>
    public const float DefaultRouteM = 40f;

    /// <summary>Adds the route when <paramref name="tkbType"/> is a path car and none is given; never twice.</summary>
    public static void BornWith(ITkbDatabase? tkb, long tkbType, Quaternion rotation, List<object> components)
    {
        if (tkb is null || !tkb.TryGetByType((Fdp.Core.TkbTypeId)tkbType, out var t)) return;
        if (t.GetDescriptor<TrackDto>() is not { Kind: TrackKind.Path }) return;
        if (components.Exists(c => c is Hrot.Map.Common.Components.EditablePolyline)) return;
        float yaw = TrackMotionSystem.YawOf(rotation);
        components.Add(new Hrot.Map.Common.Components.EditablePolyline
        {
            Points = new List<Vector2> { Vector2.Zero, new(System.MathF.Cos(yaw) * DefaultRouteM, System.MathF.Sin(yaw) * DefaultRouteM) },
        });
    }
}
