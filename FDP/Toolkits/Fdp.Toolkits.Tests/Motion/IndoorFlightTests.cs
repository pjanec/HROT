using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13076</c> (docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §13.9, DW-14 / DW-16) — a drone INDOORS: the motion node plans room to room
    /// through the building's OPEN ways only and flies them; a closed door and an intact pane are never ways; a pane met is a crash. On the shipped
    /// bt-range's House A (house-2f: front door LOCKED, back and hall doors open, every window glazed by default).
    /// </summary>
    public sealed class IndoorFlightTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private const float Dt = 1f / 60f;

        public IndoorFlightTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<FlightParams>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<ManualDrive>();
            _w.RegisterComponent<AirframeCondition>();
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<VehicleState>();
        }

        public void Dispose() => _w.Dispose();

        private static TerrainWorld BtRange()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range");
            return TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "bt-range.world.geojson")), "bt-range", TerrainAssets.ForFolder(folder));
        }

        // House A's template metres + (100, 100) (rotation 0)
        private static Vector3 A(float x, float y, float z) => new(100f + x, 100f + y, z);

        private static (int Building, BuildingLayout Layout) HouseA(TerrainWorld w)
        {
            int i = w.Buildings.ToList().FindIndex(b => b.Label == "House A");
            Assert.True(i >= 0);
            return (i, BuildingLayoutCache.Of(w, i));
        }

        private static BuildingPortal Door(TerrainWorld w, BuildingLayout l, string id)
            => Assert.Single(l.Portals, p => p.Door == w.DoorIndexOf("bt-range/House A/" + id));

        /// <summary>Every leg of <paramref name="route"/> (from <paramref name="from"/>) is clear for a flyer: no wall, roof, deck or closed door (the sight
        /// question the impact arm asks) and no intact pane or net (<c>FlyerCaught</c>) — the exact tests <c>DroneImpactSystem</c> ends a drone by.</summary>
        private static void AssertFlyable(TerrainWorldQuery q, Vector3 from, IReadOnlyList<Vector3> route)
        {
            var at = from;
            for (int i = 0; i < route.Count; i++)
            {
                Assert.False(q.SightBlocked(at, route[i]), $"leg {i} {at} → {route[i]} meets a wall, a roof or a closed door");
                Assert.False(q.FlyerCaught(at, route[i], out _), $"leg {i} {at} → {route[i]} meets an intact pane");
                at = route[i];
            }
        }

        /// <summary>
        /// ⭐ ① From outside (south, 10 m up) into the UPPER room: the front door is LOCKED and every window glazed, so the only way is ROUND THE BACK — the
        /// back door, the east room, the stair. Every leg flyable; the front door's line never crossed; the second plan allocates nothing (R-2084).
        /// 🔴 Red-proof: a closed door counted passable (<c>IndoorFlight.Passable</c> → true) ⇒ the route takes the front door ⇒ red.
        /// </summary>
        [Fact]
        public void CE13076_FromOutside_ToTheUpperRoom_GoesRoundTheBack_ThroughTheOpenDoorAndUpTheStair()
        {
            var w = BtRange();
            var (b, l) = HouseA(w);
            var q = new TerrainWorldQuery(w);
            int up = l.RoomAt(new Vector2(A(2.5f, 4f, 0).X, A(2.5f, 4f, 0).Y), 1);
            Assert.True(up >= 0);
            var target = IndoorFlight.LookPoint(w, b, up);
            var from = A(5f, -15f, 10f);
            var route = new List<Vector3>();

            Assert.True(IndoorFlight.Plan(w, null, from, target, route), "no way in");
            AssertFlyable(q, from, route);
            var back = Door(w, l, "back").Centre; var front = Door(w, l, "front").Centre;
            Assert.Contains(route, p => Vector3.Distance(p, back) < 0.05f);
            var head = Assert.Single(l.Portals, p => p.Kind == BuildingPortalKind.Stair).Head;
            Assert.Contains(route, p => new Vector2(p.X - head.X, p.Y - head.Y).Length() < 0.05f);   // up the stair to its head
            Assert.DoesNotContain(route, p => Vector3.Distance(p, front) < 1.0f);
            Assert.Equal(target, route[^1]);

            IndoorFlight.Plan(w, null, from, target, route);
            long before = GC.GetAllocatedBytesForCurrentThread();
            IndoorFlight.Plan(w, null, from, target, route);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private static TerrainWorld OneRoom(string opening)
            => TerrainWorldParser.Parse($$$"""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[0,0,200,200],"groundZ":0},"features":[
                  {"type":"Feature","properties":{"kind":"building","label":"R","building":{
                     "footprint":[[0,0],[6,0],[6,5],[0,5]],
                     "storeys":[{"height":3,"walls":[
                          {"from":[0,0],"to":[6,0],"openings":[{{{opening}}}]},{"from":[6,0],"to":[6,5]},{"from":[6,5],"to":[0,5]},{"from":[0,5],"to":[0,0]}]}]}},
                   "geometry":{"type":"Point","coordinates":[100,100]}}]}
                """);

        /// <summary>
        /// ⭐ ② A one-room house whose only opening is: a CLOSED door ⇒ no way; the same door OPEN ⇒ a way through it; a GLAZED window ⇒ no way, and a
        /// line through its glass is caught (the impact arm crashes a drone there — before, the sight test let it through); a window with NO pane ⇒ a way.
        /// 🔴 Red-proof: the pane rule dropped from <c>FlyerCaught</c> ⇒ the glazed line is not caught ⇒ red.
        /// </summary>
        [Theory]
        [InlineData("""{"kind":"door","at":2.5,"width":0.9,"doorId":"d","initial":"closed"}""", false)]
        [InlineData("""{"kind":"door","at":2.5,"width":0.9,"doorId":"d","initial":"open"}""", true)]
        [InlineData("""{"kind":"window","at":2.5,"width":1.2}""", false)]
        [InlineData("""{"kind":"window","at":2.5,"width":1.2,"glazed":false}""", true)]
        public void CE13076_TheOnlyOpening_IsAWayOnlyWhenOpen(string opening, bool way)
        {
            var w = OneRoom(opening);
            var q = new TerrainWorldQuery(w);
            var inside = new Vector3(103f, 102.5f, 1.5f);
            var from = new Vector3(103f, 90f, 1.5f);
            var route = new List<Vector3>();
            Assert.Equal(way, IndoorFlight.Plan(w, null, from, inside, route));
            if (way) AssertFlyable(q, from, route);
            if (opening.Contains("window") && !way)
                Assert.True(q.FlyerCaught(new Vector3(103.1f, 99f, 1.5f), new Vector3(103.1f, 101f, 1.5f), out _), "a line through the intact pane is caught");
        }

        private Entity Drone(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.Rotorcraft });
            _w.AddComponent(e, FlightParams.From(new FlightParamsDto()));
            _w.AddComponent(e, new FlightState { Airborne = 1 });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Health { Current = 10, Max = 10 });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        /// <summary>
        /// ⭐ ③ THE FLIGHT: an Indoor order to House A's upper room, flown by the air module with the impact arm running — the drone ARRIVES at the room's
        /// look point (within reach), still flying (never met a wall or a pane), never faster than the indoor speed inside the house; reported Arrived.
        /// 🔴 Red-proof: the Indoor branch dropped from the rotorcraft model ⇒ it flies the straight line into the wall ⇒ it is down ⇒ red.
        /// </summary>
        [Fact]
        public void CE13076_AnIndoorOrder_IsFlown_IntoTheUpperRoom_AndHoversThere()
        {
            var w = BtRange();
            _w.RegisterManagedComponent<TerrainWorld>();
            _w.SetSingletonManaged(w);
            var (b, l) = HouseA(w);
            int up = l.RoomAt(new Vector2(A(2.5f, 4f, 0).X, A(2.5f, 4f, 0).Y), 1);
            var target = IndoorFlight.LookPoint(w, b, up);
            var drone = Drone(A(5f, -15f, 10f));
            _w.SetComponent(drone, new NavigationIntent { Mode = NavigationMode.FlyIndoors, IntentId = 7, FinalDestination = target });
            var air = new AirMotionSystem();
            var impact = new DroneImpactSystem();
            float fastestInside = 0f;
            for (int i = 0; i < 60 * 120 && _w.GetComponent<NavigationStatus>(drone).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                impact.Execute(_w, Dt);
                var p = _w.GetComponent<SimTransform>(drone).Position.AsVector3;
                Assert.True(_w.GetComponent<FlightState>(drone).Airborne == 1, $"down at {p} after {i * Dt:0.00} s (route point {_w.GetComponent<NavigationStatus>(drone).ProgressS})");
                if (l.Contains(new Vector2(p.X, p.Y))) fastestInside = MathF.Max(fastestInside, _w.GetComponent<SimVelocity>(drone).Linear.Length());
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(drone).Result);
            Assert.True(Vector3.Distance(_w.GetComponent<SimTransform>(drone).Position.AsVector3, target) <= IndoorFlight.ReachM + 0.05f);
            Assert.InRange(fastestInside, 0.5f, IndoorFlight.SpeedMps + 0.05f);
        }

        /// <summary>
        /// ⭐ ④ <c>CE-3779</c> (behaviors' NOTE Indoor_Flight_Stair_And_Landing ①) — the flight BACK OUT: from the upper room's look point DOWN the stair and out of
        /// House A to where ③ began — airborne all the way (never set down on a step), arriving outside. 📐 front-drone-house-look: down at (107.8, 103.0, 1.17),
        /// <c>Airborne</c> 0, over the stair at t 40 s.
        /// </summary>
        [Fact]
        public void CE3779_AnIndoorOrder_FromTheUpperRoom_FliesDownTheStairAndOut_NeverSetDown()
        {
            var w = BtRange();
            _w.RegisterManagedComponent<TerrainWorld>();
            _w.SetSingletonManaged(w);
            var (b, l) = HouseA(w);
            int up = l.RoomAt(new Vector2(A(2.5f, 4f, 0).X, A(2.5f, 4f, 0).Y), 1);
            var start = IndoorFlight.LookPoint(w, b, up);
            var outside = A(8f, 25f, 15f);
            var drone = Drone(start);
            _w.SetComponent(drone, new NavigationIntent { Mode = NavigationMode.FlyIndoors, IntentId = 8, FinalDestination = outside });
            var air = new AirMotionSystem();
            var impact = new DroneImpactSystem();
            for (int i = 0; i < 60 * 120 && _w.GetComponent<NavigationStatus>(drone).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                impact.Execute(_w, Dt);
                var p = _w.GetComponent<SimTransform>(drone).Position.AsVector3;
                Assert.True(_w.GetComponent<FlightState>(drone).Airborne == 1, $"down at {p} after {i * Dt:0.00} s (route point {_w.GetComponent<NavigationStatus>(drone).ProgressS})");
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(drone).Result);
        }
    }
}
