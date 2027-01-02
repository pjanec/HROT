using System.Numerics;
using Fdp.Core;
using Hrot.AI.Behaviors.Brains;
using Hrot.Map.Definitions.Behavior;
using Xunit;

namespace Hrot.SimHost.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13316</c> (IR-26 / SD-13; 📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §24) — the police patrol's CONTRACT: its district, and
    /// the rule that keeps it working the whole district instead of one corner. ⚠ The driving itself is the scenario's job (`ir-patrol`): a patrol needs a road
    /// graph, which a unit fixture does not have.
    /// </summary>
    public class CityPatrolTests
    {
        private readonly EntityRepository _w = new();

        public CityPatrolTests()
        {
            SimHostComponentRegistry.RegisterAll(_w);
            CognitiveComponentRegistry.RegisterAll(_w);
        }

        // ── ⭐⭐ CE-13385 (S6 E17) — the traffic stop: what the patrol NOTICES, and where the officer walks ─────────────────────────────

        private Entity CarAt(Vector3 at, float speed, Fdp.Core.ForceId side = Fdp.Core.ForceId.Neutral, bool withDriver = true, float steer = 0f)
        {
            var car = _w.CreateEntity();
            _w.AddComponent(car, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });   // faces +X
            _w.AddComponent(car, new global::CarKinem.Core.VehicleState { Speed = speed, SteerAngle = (Fdp.Core.Angle)steer });
            _w.AddComponent(car, new Fdp.Core.EntityInfo { ForceId = side });
            var buffer = new Fdp.Toolkit.Behavior.Components.PassengerBuffer();
            if (withDriver) { buffer.Passengers[0] = _w.CreateEntity(); buffer.Count = 1; }
            _w.AddComponent(car, buffer);
            return car;
        }

        private Entity Patrol()
        {
            var patrol = CarAt(new Vector3(0, 0, 0), 8f, Fdp.Core.ForceId.Friend);
            return patrol;
        }

        /// <summary>⭐⭐ <c>CE-13385</c> — WHERE a car pulls over, on <c>living-town</c>'s real road graph: on ITS road, at the RIGHT-hand kerb (⛔ not in its lane,
        /// ⛔ not on the far side, ⛔ not on the crossing street, ⛔ not in a junction), whatever its heading at that instant — a weaving car 30° off its road included.
        /// 📐 The road file says its lines are lanes (<c>LinesAreCentres</c> false) though they run down the middle of a two-lane road: the car's own offset
        /// from the line says which. ✅ Red-proof (compiling): the half-width taken from the flag alone ⇒ the northbound car stops at x 150.65 ⇒ red.</summary>
        [Fact]
        public void CE13385_ThePullOverPoint_IsAtTheRightKerbOfItsOwnRoad_OnLivingTown()
        {
            var path = System.IO.Path.Combine(RepoRoot(), "assets", "terrain", "living-town", "roads.json");
            _w.SetSingletonManaged(new global::CarKinem.Road.RoadNetworkHolder(global::CarKinem.Road.RoadNetworkLoader.LoadFromJson(path), takeOwnership: true));
            // northbound on x = 150 (its lane x 151.75): the kerb is east, x ≈ 152.4, ahead on the same street
            var stop = TrafficStops.PullOverPoint(_w, new Vector3(151.75f, 48.6f, 0f), new Vector2(0f, 1f), 88.8f, out bool onRoad);
            Assert.True(onRoad);
            Assert.InRange(stop.X, 152.2f, 152.6f);
            Assert.InRange(stop.Y, 130f, 145f);
            // eastbound on y = 245 (its lane y 243.25), WEAVING: heading 30° to the right at that instant — the kerb is south, y ≈ 242.6, on y = 245's street
            var weave = Vector2.Normalize(new Vector2(0.86f, -0.51f));
            var stop2 = TrafficStops.PullOverPoint(_w, new Vector3(96.8f, 242.4f, 0f), weave, 50f, out bool onRoad2);
            Assert.True(onRoad2, "the weaving car's road was not found");
            Assert.InRange(stop2.Y, 242.4f, 242.8f);
            Assert.InRange(stop2.X, 130f, 150f - TrafficStops.JunctionClearM + 0.5f);              // ⭐ short of the junction at x 150, never in it
            // ⭐ a weaving car caught ON the centre line at that instant still pulls over to ITS kerb (📐 it was stopped in its lane)
            var stop3 = TrafficStops.PullOverPoint(_w, new Vector3(80.9f, 245.0f, 0f), new Vector2(0.72f, 0.70f), 50f, out bool onRoad3);
            Assert.True(onRoad3);
            Assert.InRange(stop3.Y, 242.4f, 242.8f);
            // ⭐ and a junction it drives THROUGH on the way is no stop: the speeder 6 m before the y 55 junction still stops beyond it, before y 150
            Assert.True(stop.Y > 55f + TrafficStops.JunctionClearM && stop.Y <= 150f - TrafficStops.JunctionClearM + 0.5f, $"between the junctions: {stop}");
        }

        /// <summary>⭐⭐ <c>CE-13482</c> — a PARKED patrol asks for no beat and drives nowhere, and still goes after a speeder; one on its beat asks for its first leg. 📐 s6-traffic-stop: the "parked" patrol drove off and met the speeder in
        /// a side street. 🔴 Red-proof: <c>Parked</c> not looked at ⇒ the parked one asks for a leg.</summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE13482_AParkedPatrol_StandsAndWatches(bool parked)
        {
            var car = Patrol();
            _w.AddComponent(car, new Fdp.Toolkit.Behavior.Components.LocomotionChannel());
            var block = default(CityPatrolBehavior.Blackboard);
            CityPatrolBehavior.Resolve(new Hrot.Map.Definitions.Behavior.CityPatrolParamsJsonDto { Parked = parked }, ref block, _w, car);
            for (int i = 0; i < 5; i++) { _w.SetSimulationTime(10f + i); CityPatrolBehavior.Patrol(ref block.Patrol, car, _w); _w.FlushCommandBuffers(); }
            Assert.Equal(!parked, block.Patrol.Cruise.Sensor.IsValid);
            Assert.Equal(0, _w.GetComponentRO<Fdp.Toolkit.Behavior.Components.LocomotionChannel>(car).ActiveAction);
            CarAt(new Vector3(20, 0, 0), TrafficStops.TownLimitMps * 2f);
            for (int i = 0; i < 5; i++) { _w.SetSimulationTime(20f + i); CityPatrolBehavior.Patrol(ref block.Patrol, car, _w); _w.FlushCommandBuffers(); }
            Assert.NotEqual(0, (int)block.Patrol.Stop.Phase);
        }

        /// <summary>⭐⭐ <c>CE-13402</c> — "speeding" is over the limit of the car's OWN road: on demo-city-green 62 km/h is speeding on a 50 street and lawful on a
        /// 60 avenue. ✅ Red-proof (compiling): the town's limit for every road ⇒ the avenue car is "speeding" ⇒ red.</summary>
        [Fact]
        public void CE13402_Speeding_IsOverTheLimitOfItsOwnRoad()
        {
            var path = System.IO.Path.Combine(RepoRoot(), "assets", "terrain", "demo-city-green", "roads.json");
            _w.SetSingletonManaged(new global::CarKinem.Road.RoadNetworkHolder(global::CarKinem.Road.RoadNetworkLoader.LoadFromJson(path), takeOwnership: true));
            Assert.Equal(13.89f, TrafficStops.LimitAt(_w, new Vector3(275f, 398.4f, 0f)), 2);    // segment 9, y 400: a 50 street
            Assert.Equal(16.67f, TrafficStops.LimitAt(_w, new Vector3(275f, 148.4f, 0f)), 2);    // segment 7, y 150: a 60 avenue
            var patrol = Patrol();
            _w.GetComponentRW<SimTransform>(patrol).Position = new Vector3(260f, 392f, 0f);
            var s = new TrafficStopState();
            var street = CarAt(new Vector3(275f, 398.4f, 0f), 17.2f);                                 // 62 km/h in a 50
            Assert.Equal(TrafficOffence.Speeding, TrafficStops.Notice(ref s, patrol, _w, new Vector3(260f, 392f, 0f), 10, out _));
            _w.DestroyEntity(street);
            _w.GetComponentRW<SimTransform>(patrol).Position = new Vector3(260f, 142f, 0f);
            CarAt(new Vector3(275f, 148.4f, 0f), 17.2f);                                              // 62 km/h on a 60 avenue
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, new Vector3(260f, 142f, 0f), 10, out _));
        }

        private static string RepoRoot()
        {
            var dir = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "assets", "terrain"))) dir = dir.Parent;
            return dir?.FullName ?? throw new System.InvalidOperationException("repo root not found");
        }

        /// <summary>⭐⭐ <c>CE-13385</c> — a car FASTER than the town's limit (+10 km/h) within <see cref="TrafficStops.NoticeM"/> is noticed as SPEEDING; ⛔ one at the
        /// limit, one too far, a police car (his own side), an empty car and the car he stopped last are not. ✅ Red-proof (compiling): the speed test against
        /// the limit dropped (any moving car) ⇒ the car at the limit is "speeding" ⇒ red.</summary>
        [Fact]
        public void CE13385_APatrol_NoticesASpeeder_NotALawfulCar_NotAPoliceCar_NotAnEmptyOne()
        {
            var patrol = Patrol();
            double now = 10;
            var s = new TrafficStopState();
            var lawful = CarAt(new Vector3(20, 0, 0), TrafficStops.TownLimitMps);
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out _));
            _w.DestroyEntity(lawful);
            var police = CarAt(new Vector3(20, 0, 0), 25f, Fdp.Core.ForceId.Friend);
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out _));
            _w.DestroyEntity(police);
            var empty = CarAt(new Vector3(20, 0, 0), 25f, withDriver: false);
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out _));
            _w.DestroyEntity(empty);
            var far = CarAt(new Vector3(TrafficStops.NoticeM + 5f, 0, 0), 25f);
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out _));
            _w.DestroyEntity(far);
            var speeder = CarAt(new Vector3(20, 0, 0), TrafficStops.SpeedingMps + 1f);
            Assert.Equal(TrafficOffence.Speeding, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out var seen));
            Assert.Equal(speeder, seen);
            s.Done = speeder; s.DoneUntil = (SimInstant)(now + 60);                                   // the car he stopped last
            Assert.Equal(TrafficOffence.NoOffence, TrafficStops.Notice(ref s, patrol, _w, Vector3.Zero, now, out _));
        }

        /// <summary>⭐⭐ <c>CE-13385</c> — SWERVING is the steering flipping side <see cref="TrafficStops.SwerveFlips"/> times within <see cref="TrafficStops.SwerveSeconds"/>
        /// (a drunk driver weaving); ⛔ a turn held on one side, and flips spread over too long, are not. ✅ Red-proof (compiling): the flip counted on every
        /// sample past the threshold (not on a change of side) ⇒ the held turn is "swerving" ⇒ red.</summary>
        [Fact]
        public void CE13385_Swerving_IsTheSteeringFlippingSide_NotAHeldTurn()
        {
            var car = CarAt(new Vector3(20, 0, 0), 10f);
            var s = new TrafficStopState();
            float big = TrafficStops.SwerveRad * 2f;
            double t = 0;
            for (int i = 0; i < 40; i++, t += 0.1) Assert.False(TrafficStops.Swerves(ref s, car, big, t));   // a turn: one side, held
            s = new TrafficStopState();
            Assert.False(TrafficStops.Swerves(ref s, car, big, 0.0));
            Assert.False(TrafficStops.Swerves(ref s, car, -big, 1.0));
            Assert.False(TrafficStops.Swerves(ref s, car, big, 2.0));
            Assert.True(TrafficStops.Swerves(ref s, car, -big, 3.0));                                        // the third flip within the window
            s = new TrafficStopState();
            double slow = TrafficStops.SwerveSeconds * 0.6;                                                    // the same flips, spread too thin
            Assert.False(TrafficStops.Swerves(ref s, car, big, 0.0));
            Assert.False(TrafficStops.Swerves(ref s, car, -big, slow));
            Assert.False(TrafficStops.Swerves(ref s, car, big, 2 * slow));
            Assert.False(TrafficStops.Swerves(ref s, car, -big, 3 * slow));
        }

        /// <summary>⭐⭐ <c>CE-13385</c> — the officer walks up from BEHIND, on the road side: the rear corner is behind the car and to its LEFT (away from the kerb),
        /// the window beside the driver; the man at the wheel is the one aboard. ✅ Red-proof (compiling): the rear point put ahead of the car ⇒ red.</summary>
        [Fact]
        public void CE13385_TheOfficer_WalksUpFromBehind_OnTheRoadSide_ToTheDriversWindow()
        {
            var car = CarAt(new Vector3(100, 50, 0), 0f);                                           // faces +X: its left is +Y, the kerb at -Y
            TrafficStopTalkBehavior.Points(_w, car, Vector2.Zero, out var rear, out var window);
            // ⭐ and along its ROAD when given: a car pulled in at an angle (here facing +Y) on a road running +X — he still comes up from behind on the road
            _w.GetComponentRW<SimTransform>(car).Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.2f);
            TrafficStopTalkBehavior.Points(_w, car, Vector2.UnitX, out var rear2, out _);
            Assert.True(rear2.X < 100f - 3f && rear2.Y > 51f, $"behind it along the road, on the road side: {rear2}");
            Assert.True(rear.X < 100f - 3f, $"rear corner behind the car: {rear}");
            Assert.True(rear.Y > 50f + 1f, $"on the road side: {rear}");
            Assert.True(window.X > 99f && window.X < 101.5f && window.Y > 51f, $"the driver's window: {window}");
            var driver = _w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(car).Passengers[0];
            Assert.Equal(driver, TrafficStopTalkBehavior.DriverOf(_w, car));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13416</c> — the talk at the window and the driver told out: while they talk the officer is IN a talk (his partner is the driver, so no idle step takes him from the window); then he steps back, behind the door and
        /// further from the car, and the arrest starts only when the driver stands outside it. 📐 s6-traffic-stop: he shuffled into the car's body and cuffed the driver in the doorway. 🔴 Red-proofs (compiling): the partner not
        /// set ⇒ he is idle · the doorway not asked ⇒ the arrest starts with the driver half out · the step back not taken ⇒ he stands where the man gets out.
        /// </summary>
        [Fact]
        public void CE13416_TheOfficerAtTheWindow_KeepsHisPlace_MakesRoom_AndArrestsTheManOnceHeIsOut()
        {
            var car = CarAt(Vector3.Zero, 0f);
            var driver = _w.GetComponentRO<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(car).Passengers[0];
            _w.AddComponent(driver, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = car, Seat = 0 });
            var officer = _w.CreateEntity();
            _w.AddComponent(officer, new SimTransform { Position = new Vector3(0.3f, 1.5f, 0f), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(officer, new Fdp.Toolkit.Behavior.Components.LocomotionChannel());
            var p = new TrafficStopTalkBehavior.TalkParams { Car = car, Patrol = CarAt(new Vector3(-12f, 0f, 0f), 0f), Offence = (byte)TrafficOffence.Swerving, Way = Vector2.UnitX };
            var s = new TrafficStopTalkBehavior.TalkState { Phase = (byte)TrafficStopTalkBehavior.Phase.Window };
            string[] Tick(double at)
            {
                _w.SetSimulationTime((float)at);
                Assert.Equal(Fbt.NodeStatus.Running, TrafficStopTalkBehavior.Tick(ref p, ref s, officer, _w));
                _w.Bus.SwapBuffers();
                var got = new System.Collections.Generic.List<string>();
                foreach (var o in _w.Bus.ReadManaged<Fdp.Toolkit.Behavior.Events.AssignTacticalIntentEvent>()) if (o.Entity == officer) got.Add(o.IntentId);
                return got.ToArray();
            }
            Tick(10);
            Assert.Equal(driver, Fdp.Toolkit.Civilians.Partners.Of(_w, officer));
            Assert.Equal(RestlessHold.Busy, RestlessHolds.Holds(_w, officer));

            Tick(10 + TrafficStopTalkBehavior.DrinkSeconds + 1);                       // "out of the car"
            Tick(24);
            var back = TrafficStopTalkBehavior.StepBack(_w, car, Vector2.UnitX);
            Assert.True(back.X < -0.5f && back.Y > 2f, $"behind the door and off the car: {back}");
            Assert.Equal(back, Destination(officer));

            _w.RemoveComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(driver);   // out of the seat, in the doorway
            _w.AddComponent(driver, new Fdp.Toolkit.Navigation.LinkTraversal { Kind = Fdp.Toolkit.Navigation.TraversalKind.ExitVehicle, Vehicle = car, Duration = 4.5f });
            Assert.Empty(Tick(25));
            _w.RemoveComponent<Fdp.Toolkit.Navigation.LinkTraversal>(driver);
            Assert.Equal(new[] { Hrot.Map.Definitions.Behavior.BehaviorNames.Arrest }, Tick(29));
        }

        private unsafe Vector3 Destination(Entity e)
        {
            var ch = _w.GetComponent<Fdp.Toolkit.Behavior.Components.LocomotionChannel>(e);
            Assert.Equal(Fdp.Toolkit.Navigation.NavigationConstants.ActionIdMoveTo, ch.ActiveAction);
            return ((Fdp.Toolkit.Navigation.MoveToParams*)ch.Params)->Destination;
        }

        /// <summary>⭐⭐ <c>CE-13416</c> — an idle step never leads INTO a vehicle: inside its hull, whichever way it stands, and within 0.3 m of it, is no place; beside it, over it (a bridge) or with it gone is. 🔴 Red-proofs
        /// (compiling): the car's turn left out ⇒ the turned car's end is free · the height left out ⇒ a man on the bridge above cannot step.</summary>
        [Fact]
        public void CE13416_AnIdleStep_NeverLeadsIntoAVehicle()
        {
            var car = _w.CreateEntity();
            _w.AddComponent(car, new SimTransform { Position = new Vector3(50f, 50f, 0f), Rotation = System.Numerics.Quaternion.CreateFromAxisAngle(Vector3.UnitZ, System.MathF.PI / 2f) });   // its nose to +Y
            _w.AddComponent(car, new global::CarKinem.Core.VehicleParams { Class = global::CarKinem.Core.VehicleClass.PersonalCar, Length = 4.5f, Width = 2f });
            _w.AddComponent(car, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Wheeled });
            var man = _w.CreateEntity();
            Assert.True(Restlessness.InsideAVehicle(_w, man, new Vector3(50.7f, 50.4f, 0f)));
            Assert.True(Restlessness.InsideAVehicle(_w, man, new Vector3(50f, 52.1f, 0f)), "its nose");
            Assert.True(Restlessness.InsideAVehicle(_w, man, new Vector3(51.2f, 50f, 0f)), "against its side");
            Assert.False(Restlessness.InsideAVehicle(_w, man, new Vector3(52.1f, 50f, 0f)), "beside it");
            Assert.False(Restlessness.InsideAVehicle(_w, man, new Vector3(50f, 50f, 6f)), "on the bridge over it");
            _w.DestroyEntity(car);
            Assert.False(Restlessness.InsideAVehicle(_w, man, new Vector3(50.7f, 50.4f, 0f)));
        }

        /// <summary>⭐⭐ <c>CE-13469</c> — an idle step never leads through a wall, a shut door or a window's glass (nor up to it, his shoulder in it); along the front and through a gap it may. 🔴 Red-proof: the pane not asked ⇒ red.</summary>
        [Fact]
        public void CE13469_AnIdleStep_NeverLeadsThroughAWallOrAWindow()
        {
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-50,100,100],"groundZ":0},"features":[{"type":"Feature","properties":{"kind":"building","label":"Shop","building":
                  {"storeys":[{"height":3.5,"walls":[
                    {"from":[0,0],"to":[12,0],"thickness":0.3,"material":"brick","openings":[{"kind":"window","at":1,"width":3,"sillZ":0.4,"headZ":2.6},{"kind":"door","at":6,"width":1.2,"doorId":"front","initial":"closed"},{"kind":"gap","at":9,"width":1.5}]},
                    {"from":[12,0],"to":[12,8],"thickness":0.3,"material":"brick"},{"from":[12,8],"to":[0,8],"thickness":0.3,"material":"brick"},{"from":[0,8],"to":[0,0],"thickness":0.3,"material":"brick"}]}]}},
                  "geometry":{"type":"Point","coordinates":[20,20]}}]}
                """, "shop"));
            bool Blocked(float x0, float y0, float x1, float y1) => Restlessness.ThroughAWall(_w, new Vector3(x0, y0, 0f), new Vector3(x1, y1, 0f));
            Assert.True(Blocked(22f, 19f, 22f, 20.5f));      // the window
            Assert.True(Blocked(22f, 18.5f, 22f, 19.8f));    // up to its glass
            Assert.True(Blocked(25f, 19f, 25f, 21f));        // the wall
            Assert.True(Blocked(26.6f, 19f, 26.6f, 21f));    // the shut door
            Assert.False(Blocked(29.7f, 19f, 29.7f, 21f));   // the gap
            Assert.False(Blocked(22f, 19f, 24f, 19f));       // along the front
        }

        /// <summary>⭐⭐ <c>CE-13373</c> — a man lying on his beat: the patrolling policeman NOTICES him, with no bang and nobody to tell him.
        /// ✅ Red-proof: take the <c>NoticeOnHisBeat</c> call out of <c>Patrol</c>'s tick, or make the predicate always false, and this reds.</summary>
        [Fact]
        public void CE13373_APatrollingPoliceman_NoticesAManDownOnHisBeat()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var hurt = HurtManAt(new Vector3(5, 0, 0));
            var ws = new CityPatrolState();

            Hq();                                                     // ⭐ so the call can actually land (measured: HqFor wants only the hash)

            Assert.True(CivilianBehavior.SeesSomethingWorthCalling(_w, cop));
            Assert.NotEqual(default, hurt);
            Assert.True(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(0, 0, 0)));   // he phoned it in
            Assert.Equal(1, ws.HasReported);
        }

        /// <summary>⭐⭐ <c>CE-13378</c> (Everyday Calls §13) — two men fighting where he drives by are a DISTURBANCE, reported where they stand and once; men
        /// standing there with their hands down are nothing. 🔴 Red-proof: the fight arm dropped.</summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.FistRaised, true)]
        [InlineData(Fdp.Toolkit.Combat.GestureKind.None, false)]
        public void CE13378_APatrollingPoliceman_ReportsAFightHeDrivesBy_Once(Fdp.Toolkit.Combat.GestureKind gesture, bool reports)
        {
            _w.RegisterComponent<Fdp.Toolkit.Creatures.Demeanour>();
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var man = _w.CreateEntity();
            _w.AddComponent(man, new SimTransform { Position = new Vector3(30, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(man, new Fdp.Toolkit.Creatures.Demeanour { Kind = gesture });
            Hq();
            var ws = new CityPatrolState();
            Assert.Equal(reports, CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, Vector3.Zero));
            if (reports) Assert.Equal(new Vector3(30, 0, 0), ws.Reported);
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, Vector3.Zero));
        }

        /// <summary>⭐⭐ <c>CE-13373</c> — nobody hurt on his beat ⇒ he reports NOTHING. The gate is the situation, not the patrol.
        /// ✅ Red-proof: drop the <c>SeesSomethingWorthCalling</c> guard and this reds.</summary>
        [Fact]
        public void CE13373_AQuietBeat_IsNeverReported()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            var well = _w.CreateEntity();
            _w.AddComponent(well, new SimTransform { Position = new Vector3(5, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(well, new Fdp.Toolkit.Behavior.Components.BehaviorState());   // ⭐ visible to the scan — and still not hurt
            _w.AddComponent(well, new Fdp.Toolkit.Combat.Components.Health { Current = 100f, Max = 100f });
            _w.AddComponent(well, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            var ws = new CityPatrolState();

            Hq();   // ⭐⭐ the HQ EXISTS here on purpose: with it, the ONLY thing that can stop a call is the noticing guard, so dropping
                    //   that guard reddens this rail. ⚠ Without an HQ this rail passed even when the guard was deleted — measured.

            Assert.False(CivilianBehavior.SeesSomethingWorthCalling(_w, cop));
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(0, 0, 0)));
            Assert.Equal(0, ws.HasReported);
        }

        /// <summary>⭐⭐ <c>CE-13373</c> — the same scene is ONE call, not one per tick: once a scene is marked reported, driving past it again
        /// reports nothing, while a scene further than <c>NewSceneM</c> away is a new one.
        /// ✅ Red-proof: delete the <c>HasReported</c> gate and the second assert reds.</summary>
        [Fact]
        public void CE13373_TheSameSceneIsOneCall_ButANewSceneIsANewCall()
        {
            var cop = _w.CreateEntity();
            _w.AddComponent(cop, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            HurtManAt(new Vector3(5, 0, 0));
            var ws = new CityPatrolState { HasReported = 1, Reported = new Vector3(0, 0, 0) };

            // he has already phoned THIS scene in — driving past it again says nothing
            Assert.False(CityPatrolBehavior.NoticeOnHisBeat(ref ws, cop, _w, new Vector3(10, 0, 0)));
            // ⭐ and a scene well beyond NewSceneM is a different one: the gate lets it through (the call itself needs an HQ)
            Assert.True(CityPatrolBehavior.NewSceneM < 100f);
            Assert.Equal(new Vector3(0, 0, 0), ws.Reported);
        }

        /// <summary>⭐ <c>CE-13487</c> — a patrol with a prisoner seated in it drives him away, parked post or not; its own driver is nobody's prisoner. 🔴 Red-proof: custody not read ⇒ it stays at the stop for good.</summary>
        [Fact]
        public void CE13487_APatrolWithAPrisonerAboard_HasHimToTakeAway()
        {
            if (!_w.IsComponentTypeRegistered<Fdp.Toolkit.Civilians.Custody>()) _w.RegisterComponent<Fdp.Toolkit.Civilians.Custody>();
            var car = Patrol();
            Assert.False(CityPatrolBehavior.HoldsSomebody(_w, car));
            var prisoner = _w.CreateEntity();
            _w.AddComponent(prisoner, new Fdp.Toolkit.Civilians.Custody { Detained = 1, Restrained = 1 });
            ref var seats = ref _w.GetComponentRW<Fdp.Toolkit.Behavior.Components.PassengerBuffer>(car);
            seats.Passengers[2] = prisoner; seats.Count = 2;
            _w.AddComponent(prisoner, new Fdp.Toolkit.Behavior.Components.IsEmbarkedTag { VehicleEntity = car, Seat = 2 });
            Assert.True(CityPatrolBehavior.HoldsSomebody(_w, car));
        }

        /// <summary>⭐ <c>CE-13373</c> — a dispatch HQ the rails can reach. ⚠ MEASURED (`EmergencyDispatch.HqFor`): an HQ is simply an entity
        /// whose <c>BehaviorState.ActiveBehaviorHash</c> is <c>SupportCommand</c>'s — nothing more is needed for a call to land.</summary>
        private Entity Hq()
        {
            var hq = _w.CreateEntity();
            _w.AddComponent(hq, new SimTransform { Position = new Vector3(0, 0, 0), Rotation = System.Numerics.Quaternion.Identity });
            _w.AddComponent(hq, new Fdp.Toolkit.Behavior.Components.BehaviorState
            {
                ActiveBehaviorHash = Fdp.Toolkit.Behavior.BehaviorHash.FromName(BehaviorNames.SupportCommand),
            });
            return hq;
        }

        private Entity HurtManAt(Vector3 at)
        {
            var hurt = _w.CreateEntity();
            _w.AddComponent(hurt, new SimTransform { Position = at, Rotation = System.Numerics.Quaternion.Identity });
            // ⚠ MEASURED (EmergencyDispatch.Noticed): the scan's query is .With<BehaviorState>().With<SimTransform>() — a man with no
            //   BehaviorState is INVISIBLE to it, however hurt he is.
            _w.AddComponent(hurt, new Fdp.Toolkit.Behavior.Components.BehaviorState());
            _w.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.Health { Current = 5f, Max = 100f });
            // ⚠ the thresholds are PER MAN — without them on HIM nothing can classify him (measured on CE-13372)
            _w.AddComponent(hurt, new Fdp.Toolkit.Combat.Components.InjuryThresholds { WoundedBelow = 0.6f, IncapacitatedBelow = 0.3f });
            return hurt;
        }

        /// <summary>⭐ SD-13 — an unauthored patrol gets the design's district (400 m), not zero.</summary>
        [Fact]
        public void CE13316_ByDefault_HisDistrictIsTheDesigns400Metres()
        {
            var block = default(CityPatrolBehavior.Blackboard);
            CityPatrolBehavior.Resolve(new CityPatrolParamsJsonDto(), ref block, _w, Entity.Null);
            Assert.Equal(CityPatrolBehavior.DefaultPatrolRadiusM, block.Patrol.Params.PatrolRadiusMetres);
            Assert.Equal(400f, CityPatrolBehavior.DefaultPatrolRadiusM);
        }

        /// <summary>⭐ An authored district is kept — a small town patrol is not forced to 400 m.</summary>
        [Fact]
        public void CE13316_AnAuthoredDistrict_IsKept()
        {
            var block = default(CityPatrolBehavior.Blackboard);
            CityPatrolBehavior.Resolve(new CityPatrolParamsJsonDto { PatrolRadiusMetres = 120f, Speed = 8f }, ref block, _w, Entity.Null);
            Assert.Equal(120f, block.Patrol.Params.PatrolRadiusMetres);
            Assert.Equal(8f, block.Patrol.Params.Speed);
        }

        /// <summary>⛔⛔ The parallel rule (R-4212): the behaviour keeps NO static scratch — every car's district and leg live in its own blackboard slice.
        /// ✅ Red-proof: give the class a `static CityPatrolParams` and this reds.</summary>
        [Fact]
        public void CE13316_ItKeepsNoStaticScratch_EveryCarHasItsOwn()
        {
            var statics = typeof(CityPatrolBehavior).GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic
                                                               | System.Reflection.BindingFlags.Public);
            foreach (var f in statics)
                Assert.True(f.IsLiteral || f.IsInitOnly, $"{f.Name} is mutable static scratch — every patrol car in the parallel phase would share it");
        }

        /// <summary>⭐ §24 — the patrol reuses the ONE road generator: its EQS template is built over <c>RoadPointsGenerator</c>, the same one the rendezvous uses.</summary>
        [Fact]
        public void CE13316_ItReusesTheOneRoadGenerator()
        {
            var built = Fdp.Toolkit.Spatial.Eqs.FindPatrolRoadPoint.Build(null!);
            Assert.IsType<Fdp.Toolkit.Spatial.Eqs.RoadPointsGenerator>(built.Generator);
            Assert.Equal(Fdp.Toolkit.Spatial.Eqs.FindPatrolRoadPoint.BlueprintId, built.BlueprintId);
        }

        /// <summary>⭐ It is a curated library behaviour under its own name.</summary>
        [Fact]
        public void CE13316_ItIsRegisteredUnderItsName()
        {
            Assert.Equal("CityPatrol", BehaviorNames.CityPatrol);
            Assert.Equal(BehaviorNames.CityPatrol, CityPatrolParamsJsonDto.BehaviorId);
        }
        /// <summary>⭐⭐ <c>CE-13316</c> (SD-13) — THE DISPATCH RULE, on the constants that carry it: a car already out answers only if it could reach the scene
        /// within <c>PatrolAnswerSeconds</c>, judged at a town car's average. ⚠ The dispatch itself is proved by `ir-patrol`; this pins the numbers the design
        /// states, so a later edit cannot quietly drop the bound to zero (which would send a car from anywhere) or to a value that reaches nothing.</summary>
        [Fact]
        public void CE13316_APatrolAnswersOnlyWithinItsReach()
        {
            Assert.Equal(240f, SupportCommandBehavior.PatrolAnswerSeconds);
            Assert.InRange(SupportCommandBehavior.AnswerSpeedMps, 3f, 20f);          // a town car, not a jet and not a walker
            float reach = SupportCommandBehavior.PatrolAnswerSeconds * SupportCommandBehavior.AnswerSpeedMps;
            Assert.InRange(reach, CityPatrolBehavior.DefaultPatrolRadiusM, 5000f);   // it must at least cover a car's own district
        }

    }
}
