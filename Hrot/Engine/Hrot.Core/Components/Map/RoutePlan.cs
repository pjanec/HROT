using Hrot.Map.Definitions;
using Fdp.Core;
using System.Collections.Generic;
using System.Numerics;

namespace Hrot.Map.Common.Components;

/// <summary>
/// Represents a single waypoint on a route.
///
/// Stored in absolute Cartesian world-space coordinates (ENU, metres from map origin).
/// Coordinate conversion to/from geodetic happens only at the DDS boundary.
/// </summary>
public struct RouteWaypoint
{
    /// <summary>
    /// Absolute Cartesian position in local world space (ENU, metres from map origin).
    /// Valid for world domains ≤ 100 km.
    /// </summary>
    public Vector3 Position;

    /// <summary>
    /// Desired vehicle speed on this segment in m/s. 0 = use vehicle default.
    /// </summary>
    public float TargetSpeed;

    /// <summary>
    /// Optional JSON object with "soft advice" hints for the vehicle's behavior tree.
    /// Example: {"dangerLevel": 2, "tacticalStance": "cautious"}
    /// Nullable.
    /// </summary>
    public string? ExtensionJson;

    // ⭐⭐ Air Ops B1 / B7 (docs/designs/air-attack/DESIGN_Air_Operations.md §5) — a ground unit ignores these; a flyer reads them.

    /// <summary>Passed through, or a point on the ground a flyer lands on.</summary>
    public Fdp.Toolkit.Navigation.RouteWaypointKind Kind;

    /// <summary>&gt; 0 ⇒ a flyer holds this height ABOVE THE TERRAIN here (m); 0 ⇒ <see cref="Position"/>'s Z, as before.</summary>
    public float HeightAgl;

    /// <summary>How long a flyer stays on a Ground waypoint (Seconds — timed by the motion side; Unload / Pickup — released by its brain).</summary>
    public Fdp.Toolkit.Navigation.RouteHold Hold;

    /// <summary>The hold for <see cref="Fdp.Toolkit.Navigation.RouteHold.Seconds"/> (s).</summary>
    public SimDuration HoldSeconds;

    /// <summary>The unit whose members a <see cref="Fdp.Toolkit.Navigation.RouteHold.Pickup"/> waits for; None = none. S9': a reference a person authors is an <c>EntityLink</c> (the file holds the unit's GUID; the loader fills <c>.Ref</c>).</summary>
    public Fdp.Toolkit.Replication.EntityLink HoldUnit;

    // ⭐⭐ CE-19000 (docs/designs/air-show/DESIGN_Air_Show.md) — a plane reads these, everyone else ignores them.

    /// <summary>The aerobatic figure flown from here on.</summary>
    public Fdp.Toolkit.Navigation.RouteFigure Figure;

    /// <summary>Its size (m; what of it: <see cref="Fdp.Toolkit.Navigation.RouteFigure"/>); 0 = by the speed it is entered at.</summary>
    public float FigureSizeM;

    /// <summary>Its angle (deg): the side of a knife edge, the direction a burst leaves in.</summary>
    public float FigureAngleDeg;

    /// <summary>What the coloured smoke does here.</summary>
    public Fdp.Toolkit.Navigation.RouteSmoke Smoke;

    /// <summary>The smoke's colour (0xRRGGBBAA); 0 = the aircraft's own.</summary>
    public uint SmokeRgba;
}

/// <summary>
/// Managed ECS component storing a route entity's ordered list of waypoints,
/// loop flag, and a version stamp.
///
/// <para>
/// Defined in <c>Hrot.Map.Common</c> so that both SimHost and IG can reference
/// it without circular dependencies. Registered via
/// <c>repo.RegisterManagedComponent&lt;RoutePlan&gt;()</c> in both hosts.
/// </para>
///
/// <para>
/// <b>Immutable record:</b> a change is a NEW value (<see cref="WithWaypoints"/>, which
/// increments <see cref="Version"/>) written back with SetManagedComponent, so the
/// flight recorder sees it.
/// </para>
/// </summary>
[ComponentId(GlobalComponentIds.RoutePlan)]
[DataPolicy(DataPolicy.NoPreview)]   // ⭐ CE-3299 D7 — declared: world state, a mutable class: recorded and saved, kept out of the background snapshot (the convention it got by default)
public sealed record RoutePlan
{
    /// <summary>Ordered waypoints (immutable; build a new plan via <see cref="WithWaypoints"/>). Recorded as <c>Waypoints</c>
    /// (CE-4046: it was the private <c>_waypoints</c> — old recordings lose the route).</summary>
    public IReadOnlyList<RouteWaypoint> Waypoints { get; init; } = System.Array.Empty<RouteWaypoint>();

    /// <summary>
    /// When true, the vehicle loops back to waypoint 0 upon reaching the last waypoint.
    /// </summary>
    public bool IsLoop { get; init; }

    /// <summary>
    /// Monotonically-incremented version stamp. Reactive systems
    /// (e.g. <c>RouteTrajectorySyncSystem</c>) compare against their cached
    /// version to detect changes without polling every field.
    /// Incremented by <see cref="WithWaypoints"/>.
    /// </summary>
    public int Version { get; init; }

    /// <summary>
    /// Returns a NEW plan: this plan's waypoints after <paramref name="mutation"/> edited a copy,
    /// <see cref="Version"/> + 1. This instance is unchanged - the caller must Set the result.
    /// </summary>
    public RoutePlan WithWaypoints(Action<List<RouteWaypoint>> mutation)
    {
        var list = new List<RouteWaypoint>(Waypoints);
        mutation(list);
        return this with { Waypoints = list, Version = Version + 1 };
    }
}
