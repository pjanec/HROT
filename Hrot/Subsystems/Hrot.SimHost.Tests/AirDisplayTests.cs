using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fbt;
using Fdp.Core;
using Fdp.Core.CommandHierarchy;
using Fdp.Toolkit.Behavior;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Behavior.Events;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Common.Components;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>⭐⭐ <c>CE-19004</c> (📄 docs/designs/air-show/DESIGN_Air_Show.md §2) — the air show's brains: the flight's commander and one aircraft's part. (The flying itself: <c>DisplayFiguresTests</c>.)</summary>
    [Collection("SerialTests")]
    public sealed class AirDisplayTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private double _t;

        public AirDisplayTests() { Hrot.SimHost.SimHostComponentRegistry.RegisterAll(_w); CognitiveComponentRegistry.RegisterAll(_w); Clock(1); }
        public void Dispose() => _w.Dispose();

        private void Clock(double t) { _t = t; _w.SetSingleton(new GlobalTime { TotalTime = t, DeltaTime = 0.1f }); }

        private Entity Make(int net, Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.NetworkIdentity(net));
            return e;
        }

        /// <summary>Three aircraft and a route 9 km on: once they have reported in each is ordered the SAME route and start time, its own place in the V, the start late enough for the farthest of them; the flight is done when none is busy any more.
        /// 🔴 Red-proof: the start time from the leader alone ⇒ the straggler's 6 km more are not in it.</summary>
        [Fact]
        public void CE19004_TheFlight_OrdersOneRouteOneSecondAndAPlaceForEach()
        {
            var roster = new UnitRoster();
            for (int i = 0; i < 3; i++)
            {
                var jet = Make(10 + i, new Vector3(i == 2 ? -6000 : 0, 0, 500));
                _w.AddComponent(jet, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 240f, CruiseSpeedMps = 160f, StallSpeedMps = 45f }));
                UnitRoster.Add(ref roster, jet);
            }
            var flight = Make(1, default); _w.AddComponent(flight, roster); _w.AddComponent(flight, new BehaviorState { InstanceId = 5 });
            var route = Make(50, default);
            _w.SetManagedComponent(route, new RoutePlan().WithWaypoints(w => { w.Add(new RouteWaypoint { Position = new Vector3(9000, 0, 500), TargetSpeed = 150 }); w.Add(new RouteWaypoint { Position = new Vector3(12000, 0, 500), TargetSpeed = 150 }); }));
            var p = new AirDisplayBehaviors.AirDisplayParams { Count = 1, Formation = DisplayFormation.Vic, Spacing = 16 };
            unsafe { p.Routes[0] = 50; }
            var s = new AirDisplayBehaviors.AirDisplayState();
            Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Display(ref p, ref s, flight, _w));
            Assert.Equal(0, s.Stage);
            Clock(2.5); Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Display(ref p, ref s, flight, _w));
            _w.Bus.SwapBuffers();
            var orders = _w.Bus.ReadManaged<AssignTacticalIntentEvent>().Where(o => o.IntentId == BehaviorNames.FlyDisplay).Select(o => System.Text.Json.Nodes.JsonNode.Parse(o.JsonParams!)!).ToList();
            Assert.Equal(3, orders.Count);
            Assert.All(orders, o => Assert.Equal(50, (int)o["Route"]!));
            double start = (double)orders[0]["StartAt"]!;
            Assert.All(orders, o => Assert.Equal(start, (double)o["StartAt"]!));
            Assert.InRange(start - _t, 15000 / 150.0, 15000 / 150.0 + 5);
            Assert.Equal(new[] { (0f, 0f), (16f, 16f), (16f, -16f) }, orders.Select(o => ((float)o["Back"]!, (float)o["Left"]!)));
            Clock(3); Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Display(ref p, ref s, flight, _w));
            Clock(9); Assert.Equal(NodeStatus.Success, AirDisplayBehaviors.Display(ref p, ref s, flight, _w));   // (no brain took the orders here: nobody is busy)
        }

        /// <summary>No two places of any formation are nearer than the spacing (a trail's 1.3 of it), for up to eight aircraft.</summary>
        [Theory]
        [InlineData(DisplayFormation.Vic)] [InlineData(DisplayFormation.Abreast)] [InlineData(DisplayFormation.Trail)] [InlineData(DisplayFormation.EchelonRight)] [InlineData(DisplayFormation.Diamond)]
        public void CE19004_NoTwoPlaces_AreTooClose(DisplayFormation f)
        {
            for (int i = 0; i < 8; i++) for (int j = 0; j < i; j++)
                Assert.True(Vector3.Distance(AirDisplayBehaviors.SlotOf(f, i, 16f), AirDisplayBehaviors.SlotOf(f, j, 16f)) >= 15.9f, $"{f}: {i} and {j}");
        }

        /// <summary>One aircraft: takes its place, follows the route as a NEW flight though its last one was a route too, is done when that flight has arrived - not before the start, and not by the last one's success.</summary>
        [Fact]
        public void CE19004_AnAircraft_FliesItsPart_Once()
        {
            var jet = Make(10, new Vector3(0, 0, 500));
            _w.AddComponent(jet, new BehaviorState { InstanceId = 7 });
            _w.AddComponent(jet, new LocomotionChannel { ActiveAction = NavigationConstants.ActionIdFollowRoute, ActionInstanceId = 4, Status = NodeStatus.Success });
            var slot = new DisplaySlot { BackM = 16, LeftM = 16, StartAt = 60 };
            var p = new AirDisplayBehaviors.FlyDisplayParams { Route = 50, Slot = slot }; var s = new AirDisplayBehaviors.FlyDisplayState();
            Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Fly(ref p, ref s, jet, _w));
            Assert.Equal(slot, _w.GetComponent<DisplaySlot>(jet));
            var c = _w.GetComponent<LocomotionChannel>(jet);
            Assert.Equal((NavigationConstants.ActionIdFollowRoute, 5u, NodeStatus.Running), (c.ActiveAction, (uint)c.ActionInstanceId, c.Status));
            c.Status = NodeStatus.Success; _w.SetComponent(jet, c);
            Clock(30); Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Fly(ref p, ref s, jet, _w));
            Clock(90); Assert.Equal(NodeStatus.Success, AirDisplayBehaviors.Fly(ref p, ref s, jet, _w));
        }
    }
}
