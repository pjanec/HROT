using System;
using System.Numerics;

namespace Hrot.Map.Common.Components;

/// <summary>
/// ⭐ CE-2513 (DT-3, docs/designs/training/DESIGN_Drone_Operator_Training.md §8 D1, §9.2c DC-7) — the route's HORIZONTAL geometry, ONE implementation shared by the
/// <c>RouteAdherence</c> measure (the judge) and the ground station's OSD (the ROUTE chip and the next-waypoint marker): what the chip says is what the measure scores.
/// Lifted from <c>RouteAdherenceBehavior.DistanceToRoute</c> (ruling 9: no second copy). Pure and static, 0 B (index loops over the waypoint list, no enumerator).
/// </summary>
public static class RouteGeometry
{
    /// <summary>The horizontal distance (m) from <paramref name="p"/> to the route's polyline — its waypoints in order, closed when it loops; a one-point route is that point.
    /// <see cref="float.MaxValue"/> for a route with no waypoint.</summary>
    public static float DistanceTo(RoutePlan plan, Vector2 p) => Nearest(plan, p, out _);

    /// <summary>
    /// The index of the waypoint AHEAD of <paramref name="p"/>: the END of the nearest segment (the waypoint the drone is flying toward when it follows the route), −1 for a route with no
    /// waypoint. A loop wraps (the segment from the last waypoint ends at 0); a one-point route is 0.
    /// <para>⭐ Chosen over "the next UNVISITED waypoint": that needs a per-drone visited state (a second owner of state, replay and seek would have to restore it) and says "WP 2" to a drone that
    /// skipped it; the nearest segment's end is a pure function of position, so it is the same on every node and after every seek. Its weakness is a route that doubles back on itself,
    /// where the nearest segment can be the other leg — the marker then names that leg's end, which is still a waypoint the drone is close to.</para>
    /// </summary>
    public static int NextWaypoint(RoutePlan plan, Vector2 p)
    {
        Nearest(plan, p, out int ahead);
        return ahead;
    }

    private static float Nearest(RoutePlan plan, Vector2 p, out int ahead)
    {
        var w = plan.Waypoints;
        int n = w.Count;
        ahead = -1;
        if (n == 0) return float.MaxValue;
        if (n == 1) { ahead = 0; return Vector2.Distance(p, new Vector2(w[0].Position.X, w[0].Position.Y)); }
        float best = float.MaxValue;
        int segs = plan.IsLoop ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            int j = (i + 1) % n;
            var a = new Vector2(w[i].Position.X, w[i].Position.Y);
            var c = new Vector2(w[j].Position.X, w[j].Position.Y);
            var ab = c - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
            float d = Vector2.Distance(p, a + ab * t);
            if (d < best) { best = d; ahead = j; }
        }
        return best;
    }
}
