using System;
using System.Numerics;

namespace Hrot.Map.Common.Components;

/// <summary>
/// ⭐ CE-2513 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.7 DT3-2) — THE route geometry: how far a point is from a <see cref="RoutePlan"/>'s
/// polyline (its waypoints in order; closed when it loops) and which waypoint comes NEXT (the end of the nearest segment). ONE implementation for the
/// <c>RouteAdherence</c> measure and the drone station's OSD, so the chip can never disagree with the judge. Horizontal (x, y) only. 0 B (index loops).
/// </summary>
public static class RouteGeometry
{
    /// <summary>The horizontal distance from <paramref name="p"/> to <paramref name="plan"/>'s polyline, and the index of the next waypoint
    /// (<paramref name="next"/>: the end of the nearest segment; 0 for a one-waypoint plan; -1 for an empty one, distance +∞).</summary>
    public static float Nearest(Vector2 p, RoutePlan plan, out int next)
    {
        var w = plan.Waypoints;
        int n = w.Count;
        next = -1;
        if (n == 0) return float.PositiveInfinity;
        if (n == 1) { next = 0; return Vector2.Distance(p, new Vector2(w[0].Position.X, w[0].Position.Y)); }
        float best = float.MaxValue;
        int segs = plan.IsLoop ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            var a = new Vector2(w[i].Position.X, w[i].Position.Y);
            int j = (i + 1) % n;
            var c = new Vector2(w[j].Position.X, w[j].Position.Y);
            var ab = c - a;
            float len2 = ab.LengthSquared();
            float t = len2 > 1e-9f ? Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f) : 0f;
            float d = Vector2.Distance(p, a + ab * t);
            if (d < best) { best = d; next = j; }
        }
        return best;
    }
}
