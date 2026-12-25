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
using Hrot.Map.Common;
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

        /// <summary>
        /// Whole shows as the scenario files have them - programme, commander, orders, routes, joining - flown to the end by the real behaviours and the real motion: every item is finished, no route is refused, and no two aircraft ever come within 9 m.
        /// As on one node, and as on a cluster: the orders reach one aircraft after another, between two items they fly on without any for some seconds, and the steps are long and uneven (found by the cluster: a jet that had reached the end of its line lost one step, and the next flew into it).
        /// 🔴 Red-proof: <c>JoinStepM</c> 0 ⇒ a near miss between two items of <c>as-trio</c>.
        /// </summary>
        [Theory]
        [InlineData("as-trio", 3, false)]
        [InlineData("as-full-show", 5, false)]
        [InlineData("as-trio", 3, true)]
        [InlineData("as-full-show", 5, true)]
        public void CE19005_TheWholeShow_IsFlown_WithoutANearMiss(string scenario, int aircraft, bool cluster)
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "scenarios", "demos", "air"))) dir = dir.Parent;
            var all = System.Text.Json.Nodes.JsonNode.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(dir!.FullName, "scenarios", "demos", "air", scenario, "scenario.json")))!["entities"]!.AsObject();
            var tkb = Hrot.Map.Common.HrotEnvironment.CreateTkb().GetByType(TkbEntityTypes.Jet_MB339)!;
            var mb339 = FlightParams.From(tkb.GetDescriptor<FlightParamsDto>()!);
            var ids = new Dictionary<string, int>(); int next = 100;
            foreach (var (guid, _) in all) ids[guid] = next++;
            var roster = new UnitRoster(); var jets = new List<Entity>(); System.Text.Json.Nodes.JsonArray? plan = null; int flightId = 0;
            foreach (var (guid, e) in all)
            {
                float N(System.Text.Json.Nodes.JsonNode? n) => n == null ? 0f : n.GetValue<float>();
                var at = e!["SimTransform"]!["Position"]!.AsArray();
                if (e["RoutePlan"] is { } route)
                {
                    var r = Make(ids[guid], default);
                    _w.SetManagedComponent(r, new RoutePlan().WithWaypoints(w =>
                    {
                        foreach (var p in route["Waypoints"]!.AsArray())
                            w.Add(new RouteWaypoint
                            {
                                Position = new Vector3(N(p!["X"]), N(p["Y"]), N(p["Z"])), TargetSpeed = N(p["TargetSpeed"]), FigureSizeM = N(p["FigureSizeM"]), FigureAngleDeg = N(p["FigureAngleDeg"]),
                                Figure = Enum.TryParse<RouteFigure>(p["Figure"]?.ToString(), out var fig) ? fig : default, Smoke = Enum.TryParse<RouteSmoke>(p["Smoke"]?.ToString(), out var sm) ? sm : default,
                            });
                    }));
                }
                else if (e["MissionPlan"] is { } m) { plan = m["PlanData"]!["tasks"]!.AsArray(); flightId = ids[guid]; }
                else
                {
                    var jet = Make(ids[guid], new Vector3(N(at[0]), N(at[1]), N(at[2])));
                    _w.AddComponent(jet, new SimVelocity { Linear = new Vector3(165, 0, 0) }); _w.AddComponent(jet, new Locomotion { Class = LocomotionClass.FixedWing }); _w.AddComponent(jet, mb339);
                    _w.AddComponent(jet, new FlightState { Airborne = 1 }); _w.AddComponent(jet, new NavigationIntent()); _w.AddComponent(jet, new NavigationStatus()); _w.AddComponent(jet, new LocomotionChannel()); _w.AddComponent(jet, new BehaviorState { InstanceId = 1 });
                    _w.SetAuthority<SimTransform>(jet, true); jets.Add(jet); UnitRoster.Add(ref roster, jet);
                }
            }
            Assert.Equal(aircraft, jets.Count);
            var flight = Make(flightId, default); _w.AddComponent(flight, roster); _w.AddComponent(flight, new BehaviorState { InstanceId = 5 });
            var air = new AirMotionSystem { RouteSource = new Hrot.Map.Common.Components.HrotRouteSource() };
            var part = new AirDisplayBehaviors.FlyDisplayParams[aircraft]; var mind = new AirDisplayBehaviors.FlyDisplayState[aircraft]; var done = new bool[aircraft];
            double dt = 1 / 60.0; int step = 0; var misses = new List<string>(); uint intent = 0;
            for (int item = 0; item < plan!.Count; item++)
            {
                var b = plan[item]!["behaviorParams"]!;
                var p = new AirDisplayBehaviors.AirDisplayParams { Formation = Enum.Parse<DisplayFormation>(b["Formation"]!.ToString()), Spacing = b["Spacing"]!.GetValue<float>() is > 0f and var d ? d : AirDisplayBehaviors.DefaultSpacingM };
                foreach (var r in b["Routes"]!.AsArray()) unsafe { p.Routes[p.Count++] = ids[r!.ToString()]; }
                var s = new AirDisplayBehaviors.AirDisplayState(); bool ordered = false; float least = 999f; string where = ""; double began = _t;
                Array.Clear(done); double orderedAt = 0; double free = cluster && item > 0 ? _t + 5 : 0;
                if (free > 0) foreach (var jet in jets) _w.SetComponent(jet, new NavigationIntent { IntentId = ++intent });
                while (true)
                {
                    if (cluster) dt = ++step % 7 == 0 ? 0.2 : step % 3 == 0 ? 0.1 : 1 / 30.0;   // a loaded node's steps
                    Clock(_t + dt);
                    Assert.True(_t - began < 400, $"item {item + 1} never ends");
                    if (_t < free) { }   // the last orders are over, the next not there yet
                    else if (!ordered)
                    {
                        Assert.Equal(NodeStatus.Running, AirDisplayBehaviors.Display(ref p, ref s, flight, _w));
                        _w.Bus.SwapBuffers();
                        foreach (var o in _w.Bus.ReadManaged<AssignTacticalIntentEvent>())
                        {
                            var j = System.Text.Json.Nodes.JsonNode.Parse(o.JsonParams!)!; int k = jets.IndexOf(o.Entity);
                            part[k] = new AirDisplayBehaviors.FlyDisplayParams { Route = (int)j["Route"]!, Slot = new DisplaySlot { BackM = (float)j["Back"]!, LeftM = (float)j["Left"]!, UpM = (float)j["Up"]!, StartAt = (double)j["StartAt"]!, JoinUpM = (float)j["JoinUp"]! } };
                            mind[k] = default; ordered = true; orderedAt = _t;
                        }
                    }
                    if (ordered)
                        for (int k = 0; k < aircraft; k++)
                        {
                            if (done[k] || cluster && _t < orderedAt + 0.4 * k) continue;
                            bool first = mind[k].Stage == 0;
                            var result = AirDisplayBehaviors.Fly(ref part[k], ref mind[k], jets[k], _w);
                            Assert.NotEqual(NodeStatus.Failure, result);
                            done[k] = result == NodeStatus.Success;
                            if (first) { _w.SetComponent(jets[k], new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = ++intent, RouteEntityId = part[k].Route }); _w.SetComponent(jets[k], new NavigationStatus()); }
                        }
                    air.Execute(_w, (float)dt);
                    for (int k = 0; k < aircraft; k++)
                        if (_w.GetComponent<NavigationStatus>(jets[k]) is { Result: NavigationResult.Arrived }) { var c = _w.GetComponent<LocomotionChannel>(jets[k]); c.Status = NodeStatus.Success; _w.SetComponent(jets[k], c); }
                    for (int i = 0; i < aircraft; i++) for (int j = 0; j < i; j++)
                    {
                        Vector3 a = _w.GetComponent<SimTransform>(jets[i]).Position, c = _w.GetComponent<SimTransform>(jets[j]).Position;
                        if (Vector3.Distance(a, c) is var near && near < least) { least = near; where = FormattableString.Invariant($"aircraft {j + 1} and {i + 1}, {near:0.0} m, {_t - part[i].Slot.StartAt:0.0} s from the start, at {a}"); }
                    }
                    if (ordered && done.All(x => x)) break;
                }
                foreach (var jet in jets) Assert.True(((Fdp.ModuleHost.Abstractions.ISimulationView)_w).GetManagedComponentRO<AirPath>(jet).IsDisplay, $"item {item + 1}: a route was refused");
                Console.WriteLine(FormattableString.Invariant($"SHOW {scenario}{(cluster ? " cluster" : "")} item {item + 1}: {began:0} to {_t:0} s, nearest {where}"));
                if (least < 9f) misses.Add($"item {item + 1}: {where}");
            }
            Assert.True(misses.Count == 0, string.Join("\n", misses));
        }
    }
}
