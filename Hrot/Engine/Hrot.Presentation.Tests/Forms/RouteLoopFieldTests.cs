using System.Linq;
using System.Numerics;
using Fdp.Core;
using Hrot.Map.Common;
using Hrot.Map.Common.Components;
using Fdp.ModuleHost.Abstractions;
using Hrot.Presentation.Forms;
using Xunit;

namespace Hrot.Presentation.Tests.Forms;

/// <summary>⭐ <c>CE-15015</c> (found walking tutorial T68; docs/UX/DESIGN_Details_Forms.md) — a drawn route is CLOSED from its Unit page: the <i>Closed loop</i> tick (the <i>Follow route</i> order's own <i>Loop</i> repeats the order); no other entity shows it.
/// 🔴 Red-proof (compiles): <c>Apply</c> writing the plan back unchanged ⇒ red.</summary>
public sealed class RouteLoopFieldTests
{
    [Fact]
    public void CE15015_ARouteHasALoopTick_ItsWaypointsStay_AndAUnitHasNone()
    {
        using var w = new EntityRepository();
        w.RegisterManagedComponent<RoutePlan>();
        var route = w.CreateEntity();
        w.SetManagedComponent(route, new RoutePlan().WithWaypoints(l => { l.Add(new RouteWaypoint { Position = new Vector3(1, 0, 0) }); l.Add(new RouteWaypoint { Position = new Vector3(2, 0, 0) }); }));
        var man = w.CreateEntity();
        HrotForms.EnsureRegistered();
        var loop = HrotForms.Unit.Fields.Single(f => f.Label == "Closed loop");

        Assert.False(loop.Has!(w, man));
        Assert.True(loop.Has!(w, route));
        Assert.Equal(0, loop.ReadNumber!(w, route));
        int before = ((ISimulationView)w).GetManagedComponentRO<RoutePlan>(route).Version;
        Assert.Null(loop.Apply!(w, route, 1, null));
        Assert.Equal(1, loop.ReadNumber!(w, route));
        var plan = ((ISimulationView)w).GetManagedComponentRO<RoutePlan>(route);
        Assert.Equal(2, plan.Waypoints.Count);
        Assert.True(plan.Version > before, "the route's readers see a change by its version");
        Assert.Null(loop.Apply!(w, route, 0, null));
        Assert.Equal(0, loop.ReadNumber!(w, route));
    }
}
