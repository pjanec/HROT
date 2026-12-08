using System;
using System.Collections.Generic;
using System.Numerics;
using Hrot.Map.Common.Components;
using Xunit;

namespace Hrot.Core.Tests;

/// <summary>
/// ⭐ CE-2513 (DT-3) — <see cref="RouteGeometry"/>, the one route geometry the <c>RouteAdherence</c> measure and the drone OSD's ROUTE chip share (lifted from the measure, drone design §9.2c DC-7):
/// the distance to the polyline (open / loop / one point / empty) and the waypoint AHEAD (the end of the nearest segment; a loop wraps). 0 B.
/// 🔴 Red-proof (compiles): <c>NextWaypoint</c> returning the segment's START ⇒ the "ahead" rows go red.
/// </summary>
public sealed class RouteGeometryTests
{
    private static RoutePlan Plan(bool loop, params (float x, float y)[] pts)
    {
        var l = new List<RouteWaypoint>();
        foreach (var (x, y) in pts) l.Add(new RouteWaypoint { Position = new Vector3(x, y, 5f) });
        return new RoutePlan { Waypoints = l, IsLoop = loop };
    }

    [Fact]
    public void TheDistance_IsToTheNearestPointOfThePolyline_NotToAWaypoint()
    {
        var open = Plan(false, (0, 0), (100, 0), (100, 100));
        Assert.Equal(0f, RouteGeometry.DistanceTo(open, new Vector2(50, 0)), 3);
        Assert.Equal(7f, RouteGeometry.DistanceTo(open, new Vector2(50, 7)), 3);          // beside a segment, between its waypoints
        Assert.Equal(5f, RouteGeometry.DistanceTo(open, new Vector2(105, 100)), 3);
        var square = new[] { (0f, 0f), (100f, 0f), (100f, 100f), (0f, 100f) };
        Assert.Equal(10f, RouteGeometry.DistanceTo(Plan(true, square), new Vector2(-10, 50)), 3);     // a loop closes: the leg from the last waypoint back to the first
        Assert.True(RouteGeometry.DistanceTo(Plan(false, square), new Vector2(-10, 50)) > 50f);       // the open route does not
    }

    [Fact]
    public void ADegenerateRoute_OnePoint_Empty_AndTwoEqualPoints()
    {
        Assert.Equal(5f, RouteGeometry.DistanceTo(Plan(false, (10, 10)), new Vector2(13, 14)), 3);
        Assert.Equal(0, RouteGeometry.NextWaypoint(Plan(false, (10, 10)), new Vector2(13, 14)));
        Assert.Equal(float.MaxValue, RouteGeometry.DistanceTo(Plan(false), Vector2.Zero));
        Assert.Equal(-1, RouteGeometry.NextWaypoint(Plan(false), Vector2.Zero));
        Assert.Equal(5f, RouteGeometry.DistanceTo(Plan(false, (0, 0), (0, 0)), new Vector2(3, 4)), 3);
    }

    [Fact]
    public void TheNextWaypoint_IsTheEndOfTheNearestSegment_AndALoopWraps()
    {
        var open = Plan(false, (0, 0), (100, 0), (100, 100), (0, 100));
        Assert.Equal(1, RouteGeometry.NextWaypoint(open, new Vector2(10, 3)));     // on the first leg ⇒ WP 2
        Assert.Equal(2, RouteGeometry.NextWaypoint(open, new Vector2(97, 40)));    // on the second ⇒ WP 3
        Assert.Equal(3, RouteGeometry.NextWaypoint(open, new Vector2(60, 99)));    // on the last ⇒ the last waypoint (it stays until the end)
        var loop = Plan(true, (0, 0), (100, 0), (100, 100), (0, 100));
        Assert.Equal(0, RouteGeometry.NextWaypoint(loop, new Vector2(2, 60)));     // the closing leg ends at WP 1 (index 0)
    }

    [Fact]
    public void ASteadyCall_AllocatesNothing()
    {
        var plan = Plan(true, (0, 0), (100, 0), (100, 100), (0, 100));
        float sink = 0;
        for (int i = 0; i < 2000; i++) sink += RouteGeometry.DistanceTo(plan, new Vector2(i % 90, 7)) + RouteGeometry.NextWaypoint(plan, new Vector2(3, i % 90));
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) sink += RouteGeometry.DistanceTo(plan, new Vector2(i % 90, 7)) + RouteGeometry.NextWaypoint(plan, new Vector2(3, i % 90));
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(sink > 0);
    }
}
