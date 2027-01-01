using Sim.Ingest;

namespace Hrot.Traffic;

/// <summary>
/// ⭐ <c>CE-13444</c> (📄 docs/designs/city-life/DESIGN_Taxi_Service.md §9.7) — WHICH SIDE of the street an ordinary car arrives on when its destination is in the MIDDLE of it: the side it reaches sooner.
/// <para>📐 Measured (<c>lc-showcase-taxi</c>): SUMO snaps a destination to the nearest lane, and a road-graph point lies on the middle line, as near to one direction as to the other: the tie fell on the far side
/// half the time, and with no U-turn a taxi 120 m from its caller drove round the edge of the city for over three minutes.</para>
/// <para>⭐ A destination nearer to one direction is left as it is (somebody meant that side), and so is a priority vehicle's. Cold: once per hand-over, on the stepping thread.</para>
/// </summary>
public static class StreetSide
{
    /// <summary>Two directions whose lanes are this equally near (m) are a tie.</summary>
    public const double TieMetres = 0.75;
    /// <summary>How far a lane may be from a point to be its lane (m): SUMO's own snap radius is no smaller.</summary>
    public const double NearMetres = 15.0;

    /// <summary>The destination to hand SUMO: (<paramref name="destX"/>, <paramref name="destY"/>) itself, or the same place on the lane of the quicker direction.</summary>
    public static (double X, double Y) Quicker(NetworkModel net, NetworkRouter router, double x, double y, double heading, double destX, double destY)
    {
        var start = Nearest(net, x, y, heading, out _, out double startAt);
        var nearest = Nearest(net, destX, destY, null, out double d, out _);
        if (start is null || nearest is null) return (destX, destY);
        // ⭐ every direction that is as near as the nearest — two on a street, more where a ramp's road overlaps it
        Lane? best = null;
        double bestCost = double.PositiveInfinity, bestAt = 0;
        int ways = 0;
        string? edge = null;
        foreach (var lane in net.LanesByHandle)
        {
            if (!Drivable(lane)) continue;
            var (offset, _, off) = LaneProjection.Project(lane.Shape, destX, destY);
            if (off - d > TieMetres) continue;
            if (lane.EdgeId != edge) { ways++; edge = lane.EdgeId; }
            double at = Math.Clamp(offset, 0.0, lane.Length), cost = Seconds(net, router, start, startAt, lane, at);
            if (cost < bestCost) { best = lane; bestCost = cost; bestAt = at; }
        }
        if (ways < 2 || best is null) return (destX, destY);
        var p = LaneGeometry.PositionAtOffset(best.Shape, bestAt);
        return (p.X, p.Y);
    }

    private static bool Drivable(Lane lane) => lane.AllowsRoadVehicle && lane.Shape.Count >= 2 && !lane.EdgeId.StartsWith(':');

    /// <summary>Free-flow time from a point of one lane to a point of another; infinite when there is no way (or it lies behind on the same edge: SUMO does not loop back to it).</summary>
    private static double Seconds(NetworkModel net, NetworkRouter router, Lane from, double fromAt, Lane to, double toAt)
    {
        if (from.EdgeId == to.EdgeId) return toAt > fromAt ? (toAt - fromAt) / from.Speed : double.PositiveInfinity;
        if (router.Route(from.EdgeId, to.EdgeId) is not { } edges) return double.PositiveInfinity;
        double s = (from.Length - fromAt) / from.Speed + toAt / to.Speed;
        for (int i = 1; i < edges.Count - 1; i++) { var lane = net.EdgesById[edges[i]].Lanes[0]; s += lane.Length / lane.Speed; }
        return s;
    }

    private static Lane? Nearest(NetworkModel net, double x, double y, double? heading, out double distance, out double at)
    {
        Lane? best = null;
        distance = NearMetres; at = 0;
        foreach (var lane in net.LanesByHandle)
        {
            if (!Drivable(lane)) continue;
            var (offset, _, d) = LaneProjection.Project(lane.Shape, x, y);
            if (d >= distance) continue;
            if (heading is { } h)
            {
                double navi = LaneGeometry.PositionAtOffset(lane.Shape, offset).AngleDeg * Math.PI / 180.0;   // 0 = +y, clockwise
                if (Math.Sin(navi) * Math.Cos(h) + Math.Cos(navi) * Math.Sin(h) <= 0.0) continue;
            }
            best = lane; distance = d; at = Math.Clamp(offset, 0.0, lane.Length);
        }
        return best;
    }
}
