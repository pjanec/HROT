using System;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.CarKinem.Systems;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Orchestration;
using System.IO;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ CE-2168 (docs/designs/motion-models/DESIGN_Motion_Domains.md MD-C, MD-D, MD-H) + M7 (DESIGN_FPV_Drone.md §2, §5) — the air
    /// domain: <see cref="AirMotionSystem"/> routes an air body to its model through <see cref="MotionModelTable"/>, the first model is
    /// <see cref="RotorcraftModel"/> (autonomous AND manual), a dead flyer falls, and nothing else moves it twice.
    /// </summary>
    public sealed class RotorcraftModelTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private readonly AirMotionSystem _air = new();
        private const float Dt = 1f / 60f;

        public RotorcraftModelTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<FlightParams>();
            _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<ManualDrive>();
            _w.RegisterComponent<AirframeCondition>();   // ⭐ CE-2509
            _w.RegisterComponent<Health>();
            _w.RegisterComponent<VehicleState>();
        }

        public void Dispose() => _w.Dispose();

        private Entity Drone(Vector3 at, LocomotionClass cls = LocomotionClass.Rotorcraft, float accel = 0f)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Locomotion { Class = cls });
            _w.AddComponent(e, FlightParams.From(new FlightParamsDto { AccelMps2 = accel }));   // 30 m/s, climb 8, 120°/s, 3 m/s² unless stated
            _w.AddComponent(e, new FlightState { Airborne = 1 });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Health { Current = 10, Max = 10 });
            _w.SetAuthority<SimTransform>(e, true);   // this node owns its position (the air system moves only owned bodies)
            return e;
        }

        private void Run(int frames) { for (int i = 0; i < frames; i++) _air.Execute(_w, Dt); }

        /// <summary>⭐⭐ <c>CE-13447</c> — on the ground with a man in its doorway it does not take off; once he is through, it does. In the air a doorway holds nothing. 🔴 Red-proof: the doorways not asked ⇒ it leaves with him in the door.</summary>
        [Fact]
        public void CE13447_ALandedHelicopter_WaitsForTheManInItsDoorway()
        {
            _w.RegisterComponent<LinkTraversal>();
            var (h, air, _) = Heli(new Vector3(0, 0, RestZ), onTheGround: true);
            void Run(int frames) { for (int i = 0; i < frames; i++) air.Execute(_w, Dt); }
            var man = _w.CreateEntity();
            _w.AddComponent(man, new LinkTraversal { Kind = TraversalKind.EnterVehicle, Vehicle = h });
            _w.SetComponent(h, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 7, FinalDestination = new Vector3(0, 200, 60), TargetSpeed = 20 });
            Run(60);
            Assert.Equal(RestZ, _w.GetComponent<SimTransform>(h).Position.Z, 3);           // ★ it waits
            _w.RemoveComponent<LinkTraversal>(man);
            Run(60);
            Assert.True(_w.GetComponent<SimTransform>(h).Position.Z > RestZ + 1f);         // ★ and goes
            _w.SetComponent(h, new FlightState { Airborne = 1 });
            _w.AddComponent(man, new LinkTraversal { Kind = TraversalKind.ExitVehicle, Vehicle = h });
            float z = _w.GetComponent<SimTransform>(h).Position.Z;
            Run(60);
            Assert.True(_w.GetComponent<SimTransform>(h).Position.Z > z + 1f);
        }

        /// <summary>⭐ M7 — autonomous: it turns toward a 3-D point (≤ 120°/s), climbs (≤ 8 m/s) and flies there at the intent's speed,
        /// then reports Arrived on NavigationStatus (the contract LocomotionMoveTo reads) and hovers.</summary>
        [Fact]
        public void M7_ARotorcraft_FliesToA3DPoint_AndReportsArrival()
        {
            var d = Drone(new Vector3(0, 0, 10));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 7, FinalDestination = new Vector3(0, 200, 60), TargetSpeed = 20 });

            Run(30);   // half a second: a 90° turn at 120°/s is not done yet, the climb is capped
            var mid = _w.GetComponent<SimTransform>(d);
            Assert.InRange(mid.Position.Z, 10f, 10f + 8f * 0.5f + 0.01f);
            Assert.InRange(RotorcraftModel.YawOf(mid.Rotation), 0.9f, 1.1f);   // 60° of the 90° turn
            Assert.Equal(NavigationResult.InProgress, _w.GetComponent<NavigationStatus>(d).Result);

            Run(60 * 20);
            var end = _w.GetComponent<SimTransform>(d);
            Assert.True(Vector3.Distance(end.Position, new Vector3(0, 200, 60)) <= RotorcraftModel.DefaultArrivalRadiusM, $"at {end.Position}");
            var status = _w.GetComponent<NavigationStatus>(d);
            Assert.Equal((NavigationResult.Arrived, 7u), (status.Result, status.IntentId));
            Assert.Equal(Vector3.Zero, _w.GetComponent<SimVelocity>(d).Linear);   // it hovers there
        }

        /// <summary>⭐ <c>CE-3778</c> (behaviors' NOTE Indoor_Flight_Stair_And_Landing ②) — a point move to a point ON THE GROUND lands: it comes down over the point,
        /// sets down (<c>Airborne</c> 0, phase <c>Landed</c>, Arrived) and stays down on that order. 🔴 Red-proof: the landing branch removed ⇒ it "arrives" ~2 m up,
        /// airborne, and hovers there (📐 front-drone-house-radio: z 1.93) ⇒ red.</summary>
        [Fact]
        public void CE3778_APointMoveToTheGround_Lands_AndStaysDown()
        {
            var d = Drone(new Vector3(0, 0, 10));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 9, FinalDestination = new Vector3(20, 0, 0), TargetSpeed = 10 });
            Run(60 * 20);
            var end = _w.GetComponent<SimTransform>(d);
            Assert.InRange(end.Position.Z, -0.01f, 0.05f);
            Assert.Equal((byte)0, _w.GetComponent<FlightState>(d).Airborne);
            var status = _w.GetComponent<NavigationStatus>(d);
            Assert.Equal((NavigationResult.Arrived, NavigationPhase.Landed, 9u), (status.Result, status.Phase, status.IntentId));
            Run(60);
            Assert.Equal((byte)0, _w.GetComponent<FlightState>(d).Airborne);   // it does not take off again on the same order
            Assert.InRange(_w.GetComponent<SimTransform>(d).Position.Z, -0.01f, 0.05f);
        }


        /// <summary>
        /// ⭐⭐ <c>CE-14004</c> (📄 docs/designs/naval/DESIGN_Shipboard_Aviation.md §3 SA-R1) — A HELICOPTER LANDS ON A MOVING BUILDING'S DECK AND
        /// TAKES OFF FROM IT. 📐 The defect: the landing test, the resting pose and the TAKE-OFF CLIMB all asked <c>MotionFrame.Ground</c> —
        /// <c>GroundHeightAt</c>, the BARE TERRAIN. So a point on a deck 6 m up was 6 m above "the ground" and the landing branch never ran (it
        /// arrived and hovered, CE-3778's old symptom one deck higher), and the take-off climbed to hover height over the SEA — below the deck it
        /// was standing on, so it never climbed at all.
        /// ⭐ This is <see cref="B7_ARouteFromTheGround_TakesOff_FliesAndLands_OnItsGear"/>'s shape, on a deck instead of the ground.
        /// 🔴 Red-proof: any <c>f.Surface</c> put back to <c>f.Ground</c> ⇒ red.
        /// </summary>
        [Fact]
        public void CE14004_AHelicopterOnAFramesDeck_LandsOnIt_AndClimbsFromIt()
        {
            // ⭐ the REAL carrier deck (cvn65-flight-deck, 342 x 85 m, floor +19.54 — CE-3818's rail measures it): a 10 x 6 m test platform is
            //   smaller than the helicopter, so its tail wheel (6.2 m behind the reference point) hangs over the side into the sea and the
            //   resting pose sits the body 1.3 m low. That is correct behaviour and a wrong fixture.
            const float DeckZ = 19.54f;
            var assets = TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));
            var terrain = TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-500,-500,500,500],"groundZ":0},"features":[]}""", "ce14004", assets);
            _w.RegisterComponent<DoorState>();
            _w.RegisterManagedComponent<TerrainObjectKey>();
            _w.RegisterComponent<FramedBuilding>();
            _w.SetSingletonManaged(terrain);
            var ship = _w.CreateEntity();
            _w.AddComponent(ship, new FramedBuilding { Template = new FixedString32("cvn65-flight-deck") });
            _w.AddComponent(ship, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
            // the fixture, not the claim: the deck reads 6 and the bare ground 0, so the two functions cannot be confused
            Assert.Equal(DeckZ, terrain.SurfaceZ(0f, 0f, DeckZ + 0.3f, DoorStates.Of(_w, terrain)), 2);
            Assert.Equal(0f, terrain.GroundHeightAt(0f, 0f), 2);

            // ── ① it TAKES OFF from the deck, climbing to hover height over the DECK (36 m), not over the sea (30 m) ──
            var (heli, air, _) = Heli(new Vector3(0f, 0f, DeckZ + RestZ), onTheGround: true);
            _w.SetComponent(heli, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(600f, 0f, DeckZ + RestZ), TargetSpeed = 20 });
            float maxZ = 0f;
            for (int i = 0; i < 60 * 30; i++) { air.Execute(_w, Dt); maxZ = MathF.Max(maxZ, _w.GetComponent<SimTransform>(heli).Position.Z); }
            Assert.True(maxZ > DeckZ + 30f - 1f, $"it must climb to hover height over the DECK (~{DeckZ + 30f} m), reached {maxZ} — ~30 m means it measured from the sea");
            Assert.Equal((byte)1, _w.GetComponent<FlightState>(heli).Airborne);

            // ── ② and it LANDS back on the deck, on its gear ───────────────────────────────────────────────────────
            _w.SetComponent(heli, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 2, FinalDestination = new Vector3(0f, 0f, DeckZ), TargetSpeed = 20 });
            for (int i = 0; i < 60 * 120; i++) air.Execute(_w, Dt);
            var at = _w.GetComponent<SimTransform>(heli).Position;
            Assert.InRange(at.Z, DeckZ + RestZ - 0.1f, DeckZ + RestZ + 0.1f);   // on its gear ON the deck, never through it to the sea
            Assert.Equal((byte)0, _w.GetComponent<FlightState>(heli).Airborne);
            var status = _w.GetComponent<NavigationStatus>(heli);
            Assert.Equal((NavigationResult.Arrived, NavigationPhase.Landed), (status.Result, status.Phase));
        }

        /// <summary>
        /// ⭐ <c>CE-13299</c> (📄 docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md §10.1) — A HELICOPTER LANDS ON A BUILDING'S FLAT ROOF AND
        /// LIFTS OFF AGAIN. A route with a Ground stop at a roof pad (the waypoint's z is the roof's height): it sets down on its gear on the roof, not in
        /// the street below, and on release takes off from the roof to its next point. 🔴 Red-proof: <c>RestOn</c> asks <c>GroundHeightAt</c> (the bare
        /// terrain) ⇒ it lands at the street ⇒ red.
        /// </summary>
        [Fact]
        public void CE13299_AHelicopterLandsOnAFlatRoof_AndLiftsOffAgain()
        {
            const float RoofZ = 8f;
            const string wall = "\"walls\":[{\"from\":[0,0],\"to\":[20,0]},{\"from\":[20,0],\"to\":[20,20]},{\"from\":[20,20],\"to\":[0,20]},{\"from\":[0,20],\"to\":[0,0]}]";
            const string storey = "{\"height\":4," + wall + "}";
            _w.RegisterManagedComponent<TerrainWorld>();
            var terrain = TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,600,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"H\",\"building\":{\"footprint\":[[0,0],[20,0],[20,20],[0,20]]," +
                "\"storeys\":[" + storey + "," + storey + "]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[190,-10]}}]}");
            _w.SetSingletonManaged(terrain);
            // the fixture, not the claim: the roof reads 8 and the street 0
            Assert.Equal(RoofZ, terrain.SurfaceZ(200f, 0f, 30f), 2);
            Assert.Equal(0f, terrain.GroundHeightAt(200f, 0f), 2);

            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            var pad = new NavRouteWaypoint(new Vector3(200f, 0f, RoofZ), 0f, RouteWaypointKind.Ground, 0f, RouteHold.Unload, 0f, 0);
            routes.Waypoints.AddRange(new[] { Wp(0, 0), pad, Wp(400, 0) });
            Order(heli);

            for (int i = 0; i < 60 * 90 && _w.GetComponent<NavigationStatus>(heli).Phase != NavigationPhase.Unloading; i++) air.Execute(_w, Dt);
            var down = _w.GetComponent<SimTransform>(heli).Position;
            Assert.Equal(NavigationPhase.Unloading, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.True(Vector2.Distance(new Vector2(down.X, down.Y), new Vector2(200f, 0f)) < 0.5f, $"at {down}");
            Assert.InRange(down.Z, RoofZ + RestZ - 0.5f, RoofZ + RestZ + 0.5f);   // on its gear on the roof
            Assert.Equal((byte)0, _w.GetComponent<FlightState>(heli).Airborne);

            var intent = _w.GetComponent<NavigationIntent>(heli);
            intent.ReleaseHold = true;
            _w.SetComponent(heli, intent);
            float maxZ = 0f;
            for (int i = 0; i < 60 * 60 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                maxZ = MathF.Max(maxZ, _w.GetComponent<SimTransform>(heli).Position.Z);
            }
            var end = _w.GetComponent<SimTransform>(heli).Position;
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(heli).Result);
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(400f, 0f)) < 0.5f, $"at {end}");
            Assert.True(maxZ > RoofZ + 10f, $"it must climb off the roof, reached {maxZ}");
            Assert.Equal((byte)1, _w.GetComponent<FlightState>(heli).Airborne);
        }

        /// <summary>⭐ CE-2211 (Air Operations §9i) — a flyer that IS its warhead (<c>DetonatesOnImpact</c>), sent to a point with arrival radius
        /// 0, STRIKES it: it does not brake for the point and dives faster than its 8 m/s climb, so it is at the point 60 m below and 40 m
        /// ahead in under 4 s (⭐ CE-2213: the straight 72 m line at its 30 m/s, from rest at 15 m/s² ≈ 3.4 s), never reporting Arrived; the same body with an arrival radius brakes and hovers there as before.
        /// ✅ Red-proof (mutant): strike off ⇒ the 8 m/s descent takes 7.5 s ⇒ red.</summary>
        [Fact]
        public void CE2211_AFlyerThatIsItsWarhead_StrikesItsPoint_ItDoesNotBrakeOrArrive()
        {
            var d = Drone(new Vector3(0, 0, 60), accel: 15f);
            _w.SetComponent(d, FlightParams.From(new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = true }));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 3, FinalDestination = new Vector3(40, 0, 0), TargetSpeed = 30, ArrivalRadius = 0f });
            int frames = 0;
            while (frames < 60 * 4 && Vector3.Distance(_w.GetComponent<SimTransform>(d).Position, new Vector3(40, 0, 0)) > 1f) { Run(1); frames++; }
            Assert.True(frames < 60 * 4, $"at the point in {frames / 60f:F2} s — at {_w.GetComponent<SimTransform>(d).Position}");
            Assert.NotEqual(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(d).Result);

            var h = Drone(new Vector3(0, 50, 60), accel: 15f);
            _w.SetComponent(h, FlightParams.From(new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = true }));
            _w.SetComponent(h, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 4, FinalDestination = new Vector3(40, 50, 0), TargetSpeed = 30, ArrivalRadius = 2f });
            Run(60 * 3);
            Assert.True(_w.GetComponent<SimTransform>(h).Position.Z > 30f, "with an arrival radius it still descends at its climb rate");
        }

        /// <summary>⭐ CE-2213 — the strike flies the STRAIGHT LINE to its point at its speed: a drone at full speed 60 m up, sent at a point
        /// 30 m ahead on the ground, comes DOWN the line — by the time it is over the point it has already lost most of its height —
        /// instead of flying level to above it and dropping from there. 📐 Measured: over the point at 38.5 m (CE-2211's rule: 52.9 m).
        /// ✅ Red-proof (mutant): CE-2211's full horizontal speed in a strike ⇒ over the point at 52.9 m ⇒ red.</summary>
        [Fact]
        public void CE2213_AStrike_FliesTheLineToItsPoint_NotLevelThenDown()
        {
            var d = Drone(new Vector3(0, 0, 60), accel: 15f);
            _w.SetComponent(d, FlightParams.From(new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = true }));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 5, FinalDestination = new Vector3(2000, 0, 60), TargetSpeed = 30, ArrivalRadius = 0f });
            Run(60 * 3);   // up to its full speed, flying east at 60 m
            var at = _w.GetComponent<SimTransform>(d).Position;
            Assert.True(_w.GetComponent<SimVelocity>(d).Linear.X > 29f, $"at full speed first ({_w.GetComponent<SimVelocity>(d).Linear})");
            var point = new Vector3(at.X + 30f, 0f, 0f);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 6, FinalDestination = point, TargetSpeed = 30, ArrivalRadius = 0f });
            float heightOver = float.NaN; int frames = 0;
            while (frames < 60 * 8 && float.IsNaN(heightOver))
            {
                Run(1); frames++;
                var pos = _w.GetComponent<SimTransform>(d).Position;
                if (point.X - pos.X <= 1f) heightOver = pos.Z;
            }
            Assert.True(!float.IsNaN(heightOver), "it got over the point");
            Assert.True(heightOver < 45f, $"down the line: over the point at {heightOver:F1} m, not still near its 60 m (frames {frames})");
        }

        /// <summary>⭐ M7 / MD-D — manual: Vertical climbs, Forward flies along the nose, Yaw turns it (≤ 120°/s), nothing ⇒ it brakes to a
        /// hover and holds it. ⭐ R-3007: the axes ask for a velocity the body reaches at its type's acceleration (here 60 m/s²).</summary>
        [Fact]
        public void M7_ARotorcraft_Hovers_ClimbsAndYaws_UnderManualDrive()
        {
            var d = Drone(new Vector3(0, 0, 20), accel: 60f);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.Manual });
            _w.SetComponent(d, new ManualDrive { Vertical = 1 });
            Run(60);
            Assert.Equal(20f + 8f - 8f * 8f / (2f * 60f), _w.GetComponent<SimTransform>(d).Position.Z, 1);   // 8 m/s, reached in 0.13 s

            _w.SetComponent(d, new ManualDrive { Yaw = MathF.PI / 2 });
            Run(30);
            Assert.Equal(MathF.PI / 3, RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(d).Rotation), 2);   // 60° in half a second
            Run(30);
            Assert.Equal(MathF.PI / 2, RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(d).Rotation), 2);

            var before = _w.GetComponent<SimTransform>(d).Position;
            _w.SetComponent(d, new ManualDrive { Yaw = MathF.PI / 2, Forward = 1 });
            Run(60);
            var after = _w.GetComponent<SimTransform>(d).Position;
            Assert.InRange(after.Y - before.Y, 22.4f, 22.9f);   // along the nose (+Y): top speed in half a second (22.5 m; 22.75 stepped per frame)
            Assert.Equal(0f, after.X - before.X, 1);

            _w.SetComponent(d, new ManualDrive { Yaw = MathF.PI / 2 });
            Run(40);
            Assert.Equal(Vector3.Zero, _w.GetComponent<SimVelocity>(d).Linear);   // no axis ⇒ it braked to a hover
        }

        /// <summary>⭐ R-3007 — each type speeds up and brakes at ITS OWN acceleration: after a second of full forward an FPV drone
        /// (15 m/s²) flies at 15 m/s, a UH-60 (3 m/s²) at 3; keys released, each brakes at that rate to a hover and holds it.</summary>
        [Fact]
        public void R3007_ADroneAndAHelicopter_ChangeSpeed_AtTheirOwnAcceleration()
        {
            var drone = Drone(new Vector3(0, 0, 50), accel: 15f);
            var heli = Drone(new Vector3(0, 100, 50), accel: 3f);
            foreach (var e in new[] { drone, heli })
            {
                _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.Manual });
                _w.SetComponent(e, new ManualDrive { Forward = 1 });
            }
            Run(60);
            Assert.Equal(15f, _w.GetComponent<SimVelocity>(drone).Linear.Length(), 1);
            Assert.Equal(3f, _w.GetComponent<SimVelocity>(heli).Linear.Length(), 1);

            foreach (var e in new[] { drone, heli }) _w.SetComponent(e, new ManualDrive());
            Run(30);
            Assert.Equal(7.5f, _w.GetComponent<SimVelocity>(drone).Linear.Length(), 1);   // braking at 15 m/s²
            Assert.Equal(1.5f, _w.GetComponent<SimVelocity>(heli).Linear.Length(), 1);    // at 3 m/s²
            Run(60);
            var held = (_w.GetComponent<SimTransform>(drone).Position, _w.GetComponent<SimTransform>(heli).Position);
            Run(60);
            Assert.Equal(held, (_w.GetComponent<SimTransform>(drone).Position, _w.GetComponent<SimTransform>(heli).Position));   // the hover hold
        }

        /// <summary>⭐ B3 (slice 6, E5) — manual flight tilts as a route draws it: the nose down while it flies forward, rolled into a
        /// strafe to the left (left side down); keys released, it holds its hover where it is and levels out.</summary>
        [Fact]
        public void B3_AHelicopter_UnderManualDrive_TiltsAsItFlies_AndHoldsItsHover()
        {
            var d = Drone(new Vector3(0, 0, 50), accel: 60f);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.Manual });
            _w.SetComponent(d, new ManualDrive { Forward = 1 });
            Run(60);
            var (pitch, roll) = RotorcraftModel.TiltOf(_w.GetComponent<SimTransform>(d).Rotation);
            Assert.Equal(-RotorcraftModel.MaxPitchDeg * MathF.PI / 180f, pitch, 2);   // full forward: the nose fully down
            Assert.Equal(0f, roll, 2);
            Assert.Equal(0f, RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(d).Rotation), 3);   // the tilt does not turn it

            _w.SetComponent(d, new ManualDrive { Lateral = 1 });
            Run(90);
            (pitch, roll) = RotorcraftModel.TiltOf(_w.GetComponent<SimTransform>(d).Rotation);
            Assert.Equal(-RotorcraftModel.MaxBankDeg * MathF.PI / 180f, roll, 2);   // strafing left: left side down
            Assert.Equal(0f, pitch, 2);

            _w.SetComponent(d, new ManualDrive());
            Run(60);
            var held = _w.GetComponent<SimTransform>(d).Position;
            Run(120);
            var tf = _w.GetComponent<SimTransform>(d);
            Assert.Equal(held, tf.Position);   // the hover hold: no drift
            (pitch, roll) = RotorcraftModel.TiltOf(tf.Rotation);
            Assert.Equal(0f, pitch, 3);
            Assert.Equal(0f, roll, 3);
        }

        /// <summary>⭐ M7 — a dead rotorcraft falls under gravity whatever it is told.</summary>
        [Fact]
        public void M7_ADeadRotorcraft_Falls()
        {
            var d = Drone(new Vector3(0, 0, 50));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = new Vector3(0, 0, 80), TargetSpeed = 10 });
            _w.SetComponent(d, new Health { Current = 0, Max = 10 });
            Run(60);
            var z = _w.GetComponent<SimTransform>(d).Position.Z;
            Assert.InRange(z, 50f - 0.5f * 9.81f - 0.3f, 50f - 0.5f * 9.81f + 0.3f);
            Assert.True(_w.GetComponent<FlightState>(d).VerticalSpeed < -9f);
        }

        /// <summary>
        /// ⭐ CE-3579 (unreal-ig's note) — a SPENT drone (down, no gear, dead) that burst in the air — on a man, 1.3 m up — FALLS onto the ground under it and stays there;
        /// one already resting on the ground stays put. 📐 The wreck hung 1.3 m above the ground for the rest of the run. 🔴 Red-proof: <c>StaysDown</c> holding it
        /// where it met ⇒ z stays 1.3.
        /// </summary>
        [Fact]
        public void CE3579_ASpentDroneThatBurstInTheAir_FallsToTheGround_AndStaysThere()
        {
            var d = Drone(new Vector3(0, 0, 1.3f));
            _w.SetComponent(d, new FlightState { Airborne = 0 });          // spent: DroneImpactSystem put it down where it met
            _w.SetComponent(d, new Health { Current = 0, Max = 10 });
            Run(60);
            Assert.Equal(0f, _w.GetComponent<SimTransform>(d).Position.Z, 3);
            Assert.Equal(Vector3.Zero, _w.GetComponent<SimVelocity>(d).Linear);
            Run(60);
            Assert.Equal(0f, _w.GetComponent<SimTransform>(d).Position.Z, 3);   // and stays
        }

        /// <summary>⭐ CE-2168 (MD-C, MD-H) — the air module moves only air bodies; a class whose model is not built fails LOUDLY; and the
        /// projectile integrator leaves a body with a motion model alone (it was moving every SimTransform + SimVelocity body).</summary>
        [Fact]
        public void CE2168_OnlyAirBodies_FailLoudlyForAnUnbuiltClass_AndNoBodyIsIntegratedTwice()
        {
            var ground = Drone(new Vector3(0, 0, 0), LocomotionClass.Wheeled);
            _w.SetComponent(ground, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = new Vector3(100, 0, 0), TargetSpeed = 10 });
            Run(10);
            Assert.Equal<System.Numerics.Vector3>(Vector3.Zero, _w.GetComponent<SimTransform>(ground).Position);

            var drone = Drone(new Vector3(0, 0, 10));
            _w.SetComponent(drone, new SimVelocity { Linear = new Vector3(5, 0, 0) });
            new LinearKinematicsSystem().Execute(_w, 1f);
            Assert.Equal<System.Numerics.Vector3>(new Vector3(0, 0, 10), _w.GetComponent<SimTransform>(drone).Position);

            // ⭐ Air Ops slice 4 — MD-H's FixedWing row is built (FixedWingModel): a plane is moved, not refused
            var plane = Drone(new Vector3(0, 0, 100), LocomotionClass.FixedWing);
            Run(1);
            Assert.IsType<FixedWingModel>(MotionModelTable.Model(LocomotionClass.FixedWing));
            Assert.NotEqual<System.Numerics.Vector3>(new Vector3(0, 0, 100), _w.GetComponent<SimTransform>(plane).Position);
            Assert.Null(MotionModelTable.Model(LocomotionClass.Amphibious));   // ⭐ CE-3856 (VW-10) — an amphibian is a ground body: CarKinematics moves it, never a model of its own (CE-3872: the row kept throwing here)
            Assert.Null(MotionModelTable.Model(LocomotionClass.Tracked));   // v1: the ground still runs CarKinematics
            Assert.Equal(MotionDomain.Air, Locomotions.DomainOf(LocomotionClass.Rotorcraft));
            Assert.Equal(MotionDomain.Ground, Locomotions.DomainOf(LocomotionClass.Amphibious));
        }

        // ── ⭐⭐ Air Ops slice 2 (docs/designs/air-attack/DESIGN_Air_Operations.md §5, §6, as-built §5b) — the route ─────────────

        private const long HeliType = 9404;
        private const float RestZ = 1.75f;   // the gear's tyres 1.75 m under the reference point (the UH-60's figures)

        private sealed class Routes : IRouteSource
        {
            public readonly System.Collections.Generic.List<NavRouteWaypoint> Waypoints = new();
            public bool TryGetTrajectory(EntityRepository repo, int routeNetworkId, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(EntityRepository repo, int routeNetworkId, System.Collections.Generic.List<NavRouteWaypoint> into, out bool loop, out int version)
            {
                into.Clear(); into.AddRange(Waypoints); loop = false; version = 1;
                return into.Count > 0;
            }
        }

        private (Entity heli, AirMotionSystem air, Routes routes) Heli(Vector3 at, bool onTheGround, CarrierDefDto? carrier = null)
        {
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("heli", HeliType);
            t.AddDescriptor(new BodyGeometryDto
            {
                ReferencePoint = ReferencePointKind.CentreOfGravity,
                GroundContacts =
                {
                    new GroundContactPoint { Name = "main left",  X = 2.6f,  Y = 1.35f, Z = -RestZ, Kind = GroundContactKind.Wheel },
                    new GroundContactPoint { Name = "main right", X = 2.6f,  Y = -1.35f, Z = -RestZ, Kind = GroundContactKind.Wheel },
                    new GroundContactPoint { Name = "tail",       X = -6.2f, Y = 0f,    Z = -RestZ, Kind = GroundContactKind.Wheel },
                },
            });
            if (carrier != null) t.AddDescriptor(carrier);
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);

            var e = Drone(at);
            _w.SetComponent(e, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 40f, ClimbMps = 8f, HoverHeightM = 30f, TurnRadiusM = 60f }));
            _w.SetComponent(e, new FlightState { Airborne = (byte)(onTheGround ? 0 : 1) });
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(HeliType) });
            var routes = new Routes();
            return (e, new AirMotionSystem { RouteSource = routes }, routes);
        }

        private static NavRouteWaypoint Wp(float x, float y, RouteWaypointKind kind = RouteWaypointKind.Pass, RouteHold hold = RouteHold.None)
            => new(new Vector3(x, y, 0f), 0f, kind, 0f, hold, 0f, 0);

        private void Order(Entity e) => _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = 1, RouteEntityId = 900 });

        /// <summary>⭐ B7 — a route from the ground: the helicopter on its gear takes off straight up to the hover height, flies the route
        /// (the nose down as it gathers speed, rolled into the left turn) and, at the last Ground waypoint, sets down on its gear.</summary>
        [Fact]
        public void B7_ARouteFromTheGround_TakesOff_FliesAndLands_OnItsGear()
        {
            var (heli, air, routes) = Heli(new Vector3(0, 0, RestZ), onTheGround: true);
            routes.Waypoints.AddRange(new[] { Wp(0, 0, RouteWaypointKind.Ground), Wp(300, 0), Wp(300, 300), Wp(600, 300, RouteWaypointKind.Ground) });
            Order(heli);

            var seen = new System.Collections.Generic.HashSet<NavigationPhase>();
            float maxZ = 0f, minPitch = 0f, minRoll = 0f;
            Vector2 firstMove = default; bool movedSideways = false;
            for (int i = 0; i < 60 * 120; i++)
            {
                air.Execute(_w, Dt);
                var tf = _w.GetComponent<SimTransform>(heli);
                var st = _w.GetComponent<NavigationStatus>(heli);
                seen.Add(st.Phase);
                maxZ = MathF.Max(maxZ, tf.Position.Z);
                var fwd = Vector3.Transform(Vector3.UnitX, tf.Rotation);
                var left = Vector3.Transform(Vector3.UnitY, tf.Rotation);
                minPitch = MathF.Min(minPitch, fwd.Z);
                minRoll = MathF.Min(minRoll, left.Z);
                if (!movedSideways && new Vector2(tf.Position.X, tf.Position.Y).Length() > 0.5f) { movedSideways = true; firstMove = new Vector2(tf.Position.Z, 0); }
                if (st.Result == NavigationResult.Arrived) break;
            }

            var end = _w.GetComponent<SimTransform>(heli);
            var status = _w.GetComponent<NavigationStatus>(heli);
            Assert.Equal((NavigationResult.Arrived, NavigationPhase.Landed), (status.Result, status.Phase));
            Assert.True(Vector2.Distance(new Vector2(end.Position.X, end.Position.Y), new Vector2(600, 300)) < 0.5f, $"at {end.Position}");
            Assert.InRange(end.Position.Z, RestZ - 0.01f, RestZ + 0.01f);                 // on its gear
            Assert.Equal(0, _w.GetComponent<FlightState>(heli).Airborne);
            Assert.InRange(maxZ, 29.5f, 30.5f);                                            // the hover height over the ground
            Assert.True(firstMove.X >= 29f, $"it left the spot only at the route height, at Z {firstMove.X}");   // straight up first
            Assert.Contains(NavigationPhase.TakingOff, seen);
            Assert.Contains(NavigationPhase.Landing, seen);
            Assert.True(minPitch < -0.05f, "the nose goes down while it gathers speed");
            Assert.True(minRoll < -0.05f, "it rolls into the left turn (left side down)");
        }

        /// <summary>⭐ B7 — a Ground waypoint with an Unload hold: it lands and reports Unloading, and stays there until its Brain
        /// releases it (<see cref="NavigationIntent.ReleaseHold"/>); then it takes off and flies on to the end of the route.</summary>
        [Fact]
        public void B7_AGroundWaypoint_HoldsUntilReleased_ThenTakesOff()
        {
            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            routes.Waypoints.AddRange(new[] { Wp(0, 0), Wp(200, 0, RouteWaypointKind.Ground, RouteHold.Unload), Wp(400, 0) });
            Order(heli);

            int frames = 0;
            while (_w.GetComponent<NavigationStatus>(heli).Phase != NavigationPhase.Unloading && frames++ < 60 * 60) air.Execute(_w, Dt);
            var down = _w.GetComponent<SimTransform>(heli).Position;
            Assert.Equal(NavigationPhase.Unloading, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.True(Vector2.Distance(new Vector2(down.X, down.Y), new Vector2(200, 0)) < 0.5f, $"at {down}");
            Assert.InRange(down.Z, RestZ - 0.01f, RestZ + 0.01f);
            Assert.Equal(0, _w.GetComponent<FlightState>(heli).Airborne);

            for (int i = 0; i < 60 * 10; i++) air.Execute(_w, Dt);                        // ten seconds: nobody released it
            Assert.Equal(NavigationPhase.Unloading, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.Equal(down, _w.GetComponent<SimTransform>(heli).Position);

            var intent = _w.GetComponent<NavigationIntent>(heli);
            intent.ReleaseHold = true;
            _w.SetComponent(heli, intent);
            var seen = new System.Collections.Generic.HashSet<NavigationPhase>();
            for (int i = 0; i < 60 * 60 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                seen.Add(_w.GetComponent<NavigationStatus>(heli).Phase);
            }
            Assert.Contains(NavigationPhase.TakingOff, seen);
            var end = _w.GetComponent<SimTransform>(heli).Position;
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(heli).Result);
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(400, 0)) < 0.5f, $"at {end}");
            Assert.Equal(1, _w.GetComponent<FlightState>(heli).Airborne);                  // a Pass end: it hovers there
        }

        /// <summary>⭐ B2 — the smoothed path: every corner an arc no tighter than the turn radius, and the helicopter that flies it passes
        /// every waypoint within that radius — each corner at exactly the fillet's R·(1/cos(φ/2) − 1).</summary>
        [Fact]
        public void B2_TheSmoothedPath_PassesEveryWaypoint_WithinTheTurnRadius()
        {
            const float R = 60f;
            var wps = new[] { Wp(0, 0), Wp(200, 0), Wp(250, 150), Wp(450, 100), Wp(500, 300) };
            var path = AirRoute.Compile(new Vector3(0, 0, 30), wps, loop: false, turnRadius: R, hoverAgl: 30f, ground: null);
            for (int j = 0; j < path.Curvature.Length; j++)
                Assert.True(MathF.Abs(path.Curvature[j]) <= 1.05f / R, $"curvature {path.Curvature[j]} at {path.Points[j]} is tighter than 1/{R}");

            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            routes.Waypoints.AddRange(wps);
            Order(heli);
            var closest = new float[wps.Length];
            Array.Fill(closest, float.MaxValue);
            for (int i = 0; i < 60 * 120 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                var p = _w.GetComponent<SimTransform>(heli).Position;
                for (int k = 0; k < wps.Length; k++)
                    closest[k] = MathF.Min(closest[k], Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(wps[k].Position.X, wps[k].Position.Y)));
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(heli).Result);
            for (int k = 0; k < wps.Length; k++) Assert.True(closest[k] <= R, $"waypoint {k} passed at {closest[k]:F1} m");
            for (int k = 1; k < wps.Length - 1; k++)
            {
                // a plain fillet passes the corner at R·(1/cos(φ/2) − 1), φ the turn there
                var a = Vector2.Normalize(new Vector2(wps[k].Position.X - wps[k - 1].Position.X, wps[k].Position.Y - wps[k - 1].Position.Y));
                var b = Vector2.Normalize(new Vector2(wps[k + 1].Position.X - wps[k].Position.X, wps[k + 1].Position.Y - wps[k].Position.Y));
                float turn = MathF.Acos(Math.Clamp(Vector2.Dot(a, b), -1f, 1f));
                float expected = R * (1f / MathF.Cos(turn / 2f) - 1f);
                Assert.InRange(closest[k], expected - 1f, expected + 1f);
            }
        }
    
        // ── ⭐⭐ Airborne insertion B-3 (docs/designs/airborne/DESIGN_Airborne_Insertion.md D-7, D-8) — Rope / Drop holds ──────────

        /// <summary>A terrain with one 12 m (four-storey) building over (190..210, −10..10).</summary>
        private void ARoofAt200()
        {
            const string wall = "\"walls\":[{\"from\":[0,0],\"to\":[20,0]},{\"from\":[20,0],\"to\":[20,20]},{\"from\":[20,20],\"to\":[0,20]},{\"from\":[0,20],\"to\":[0,0]}]";
            string storey = "{\"height\":3," + wall + "}";
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,600,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"label\":\"R\",\"building\":{\"footprint\":[[0,0],[20,0],[20,20],[0,20]]," +
                "\"storeys\":[" + storey + "," + storey + "," + storey + "," + storey + "]}},\"geometry\":{\"type\":\"Point\",\"coordinates\":[190,-10]}}]}"));
            Assert.Equal(12f, DescentRules.HighestSurface(Fdp.Toolkit.World.WorldQuery.Of(_w)!, 200f, 0f), 2);
        }

        private void Release(Entity heli, bool on)
        {
            var intent = _w.GetComponent<NavigationIntent>(heli);
            intent.ReleaseHold = on;
            _w.SetComponent(heli, intent);
        }

        /// <summary>⭐ B-3 — a Rope hold hovers its height (12 m by default) above the ROOF under the waypoint, not above the ground: over a
        /// 12 m building at 24 m. It reports <see cref="NavigationPhase.Roping"/>, holds until its Brain releases it, then flies on.
        /// ✅ Red-proof: AirborneHolds without the roof term ⇒ it hovers 12 m above the ground, ON the roof ⇒ red.</summary>
        [Fact]
        public void B3_ARopeHold_HoversItsHeightAboveTheRoof_ReportingRoping_UntilReleased()
        {
            ARoofAt200();
            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            routes.Waypoints.AddRange(new[] { Wp(0, 0), Wp(200, 0, RouteWaypointKind.Pass, RouteHold.Rope), Wp(400, 0) });
            Order(heli);

            int frames = 0;
            while (_w.GetComponent<NavigationStatus>(heli).Phase != NavigationPhase.Roping && frames++ < 60 * 60) air.Execute(_w, Dt);
            var at = _w.GetComponent<SimTransform>(heli).Position;
            Assert.Equal(NavigationPhase.Roping, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(200, 0)) < 0.5f, $"at {at}");
            Assert.InRange(at.Z, 12f + AirMotionSystem.DefaultRopeHoverM - 0.3f, 12f + AirMotionSystem.DefaultRopeHoverM + 0.3f);
            Assert.Equal(1, _w.GetComponent<FlightState>(heli).Airborne);

            for (int i = 0; i < 60 * 10; i++) air.Execute(_w, Dt);                        // nobody released it: it hangs there
            Assert.Equal(NavigationPhase.Roping, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.Equal(at, _w.GetComponent<SimTransform>(heli).Position);

            Release(heli, true);
            for (int i = 0; i < 60 * 60 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++) air.Execute(_w, Dt);
            var end = _w.GetComponent<SimTransform>(heli).Position;
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(400, 0)) < 0.5f, $"at {end}");
        }

        /// <summary>⭐ B-3 — a Rope hold higher above the roof than the carrier's rope is refused (warned) and flown through: a 30 m hover on
        /// a 20 m rope never reports Roping.</summary>
        [Fact]
        public void B3_ARopeHoldHigherThanItsRope_IsRefused_AndFlownThrough()
        {
            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false, new CarrierDefDto { RopeLengthM = 20f });
            routes.Waypoints.AddRange(new[] { Wp(0, 0), new NavRouteWaypoint(new Vector3(200, 0, 0), 0f, RouteWaypointKind.Pass, 30f, RouteHold.Rope, 0f, 0), Wp(400, 0) });
            Order(heli);
            var seen = new System.Collections.Generic.HashSet<NavigationPhase>();
            for (int i = 0; i < 60 * 60 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++)
            {
                air.Execute(_w, Dt);
                seen.Add(_w.GetComponent<NavigationStatus>(heli).Phase);
            }
            Assert.DoesNotContain(NavigationPhase.Roping, seen);
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(heli).Result);
        }

        /// <summary>⭐ B-3 (D-8) — an Unload hold on an AIR waypoint hovering more than 3 m up is refused as a hover (warned) and LANDS
        /// instead: nobody steps down from 30 m any more (they used to stand beside the hull and be clamped to the ground).</summary>
        [Fact]
        public void B3_AnUnloadHoverAbove3m_LandsInstead()
        {
            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            routes.Waypoints.AddRange(new[] { Wp(0, 0), Wp(200, 0, RouteWaypointKind.Pass, RouteHold.Unload), Wp(400, 0) });
            Order(heli);
            int frames = 0;
            while (_w.GetComponent<NavigationStatus>(heli).Phase != NavigationPhase.Unloading && frames++ < 60 * 60) air.Execute(_w, Dt);
            Assert.Equal(NavigationPhase.Unloading, _w.GetComponent<NavigationStatus>(heli).Phase);
            Assert.InRange(_w.GetComponent<SimTransform>(heli).Position.Z, RestZ - 0.01f, RestZ + 0.01f);   // on its gear
            Assert.Equal(0, _w.GetComponent<FlightState>(heli).Airborne);
        }

        /// <summary>⭐ B-3 (D-7) — a Drop waypoint is NOT a stop: the helicopter flies through it at speed and reports
        /// <see cref="NavigationPhase.Dropping"/> along the DZ leg until its Brain releases it, then plain Following to the route's end.</summary>
        [Fact]
        public void B3_ADropWaypoint_IsFlownThrough_ReportingDropping_UntilReleased()
        {
            var (heli, air, routes) = Heli(new Vector3(0, 0, 30), onTheGround: false);
            routes.Waypoints.AddRange(new[] { Wp(0, 0), Wp(300, 0, RouteWaypointKind.Pass, RouteHold.Drop), Wp(1200, 0) });
            Order(heli);
            float speedAtDz = -1f;
            NavigationPhase phaseAt600 = default, phaseAfter = default;
            bool released = false;
            for (int i = 0; i < 60 * 120 && _w.GetComponent<NavigationStatus>(heli).Result != NavigationResult.Arrived; i++)
            {
                float x0 = _w.GetComponent<SimTransform>(heli).Position.X;
                air.Execute(_w, Dt);
                float x = _w.GetComponent<SimTransform>(heli).Position.X;
                if (x0 < 300f && x >= 300f) speedAtDz = (x - x0) / Dt;
                if (!released && x >= 600f) { phaseAt600 = _w.GetComponent<NavigationStatus>(heli).Phase; Release(heli, true); released = true; }
                else if (released && x >= 650f && phaseAfter == default) phaseAfter = _w.GetComponent<NavigationStatus>(heli).Phase;
            }
            Assert.True(speedAtDz > 20f, $"it slowed to {speedAtDz} m/s at the DZ — a Drop is not a stop");
            Assert.Equal(NavigationPhase.Dropping, phaseAt600);
            Assert.Equal(NavigationPhase.Following, phaseAfter);
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(heli).Result);
        }

        // ── ⭐⭐ CE-2184 (AT3, R-2021, DESIGN_Air_Operations §7c) — a killed aircraft FALLS and comes to rest ───────────────────────

        private void FlatGround()
        {
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse("""{"type":"FeatureCollection","features":[]}"""));
        }

        /// <summary>Kills <paramref name="e"/> the way the product does: Health 0, and death ENDS the move (CE-3091: the
        /// dispatcher's OnExit stops the intent) — the reported phase is left as it was.</summary>
        private void Kill(Entity e)
        {
            _w.SetComponent(e, new Health { Current = 0, Max = 800 });
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.None });
        }

        /// <summary>Frames until <paramref name="e"/> is down (Airborne 0), the air model then the impact, as the Air module orders them.</summary>
        private int FramesToTheGround(Entity e, AirMotionSystem air, int max)
        {
            var impact = new DroneImpactSystem();
            for (int i = 1; i <= max; i++)
            {
                air.Execute(_w, Dt);
                impact.Execute(_w, Dt);
                if (_w.GetComponent<FlightState>(e).Airborne == 0) return i;
            }
            return -1;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2184</c> — a helicopter at 60 m killed mid-route falls (its model's dead branch: gravity, the speed it had) and
        /// reaches the ground within the free-fall time (± 10 %), then rests there: down, still, on the ground — a wreck, not a hover.
        /// </summary>
        [Fact]
        public void CE2184_AHelicopterKilledMidRoute_FallsToTheGround_InTheFreeFallTime_AndRestsThere()
        {
            FlatGround();
            var (heli, air, routes) = Heli(new Vector3(0, 0, 60), onTheGround: false);
            _w.SetComponent(heli, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 40f, ClimbMps = 8f, HoverHeightM = 60f, TurnRadiusM = 60f }));
            routes.Waypoints.AddRange(new[] { Wp(0, 0), Wp(3000, 0) });
            Order(heli);
            for (int i = 0; i < 60 * 8; i++) air.Execute(_w, Dt);   // cruising east
            var at = _w.GetComponent<SimTransform>(heli).Position;
            Assert.True(_w.GetComponent<SimVelocity>(heli).Linear.X > 10f, "it is flying when it is killed");

            Kill(heli);
            float h = at.Z - FlightParams.From(new FlightParamsDto()).ContactRadiusM;
            float freeFall = MathF.Sqrt(2f * h / RotorcraftModel.Gravity);
            int frames = FramesToTheGround(heli, air, 60 * 30);
            Assert.True(frames > 0, "it never reached the ground (it hovers)");
            Assert.InRange(frames * Dt, 0.9f * freeFall, 1.1f * freeFall);

            for (int i = 0; i < 60; i++) { air.Execute(_w, Dt); new DroneImpactSystem().Execute(_w, Dt); }
            var rest = _w.GetComponent<SimTransform>(heli).Position;
            // ⭐ CE-4122 — it fell 1+ km past the terrain's rectangle, where the ground is the hilly beyond: it rests ON THAT ground (not on Z = 0)
            float ground = _w.GetSingletonManaged<Fdp.Toolkit.Terrain.TerrainWorld>()!.GroundHeightAt(rest.X, rest.Y);
            Assert.InRange(rest.Z, ground - 0.01f, ground + 1f);
            Assert.Equal(Vector3.Zero, _w.GetComponent<SimVelocity>(heli).Linear);
            Assert.True(rest.X > at.X, "it fell forward, along its track");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-2184</c> — a helicopter killed on its way DOWN to a landing (the reported phase is still Landing) meets the ground
        /// too. 🔴 Red-proof: the impact skipped every flyer in a ground phase, alive or dead ⇒ it fell through the ground.
        /// </summary>
        [Fact]
        public void CE2184_AHelicopterKilledWhileLanding_DoesNotFallThroughTheGround()
        {
            FlatGround();
            var (heli, air, _) = Heli(new Vector3(0, 0, 12), onTheGround: false);
            _w.SetComponent(heli, new NavigationStatus { Phase = NavigationPhase.Landing });
            Kill(heli);

            Assert.True(FramesToTheGround(heli, air, 60 * 5) > 0, "it fell through the ground");
            Assert.True(_w.GetComponent<SimTransform>(heli).Position.Z >= -0.01f);
        }

        /// <summary>⭐ <c>CE-2184</c> — a plane killed at 300 m falls along its track (ballistic: its speed kept, gravity) and rests where
        /// it lands, about speed × the fall time ahead.</summary>
        [Fact]
        public void CE2184_APlaneKilledAt300m_FallsAlongItsTrack()
        {
            FlatGround();
            var plane = Drone(new Vector3(0, 0, 300), LocomotionClass.FixedWing);
            _w.SetComponent(plane, new SimVelocity { Linear = new Vector3(100f, 0f, 0f) });
            Kill(plane);

            float freeFall = MathF.Sqrt(2f * 300f / RotorcraftModel.Gravity);
            int frames = FramesToTheGround(plane, _air, 60 * 30);
            Assert.InRange(frames * Dt, 0.9f * freeFall, 1.1f * freeFall);
            var rest = _w.GetComponent<SimTransform>(plane).Position;
            Assert.InRange(rest.X, 0.9f * 100f * freeFall, 1.1f * 100f * freeFall);
            Assert.InRange(rest.Y, -0.5f, 0.5f);
        }

        // ── ⭐ CE-2508 (docs/designs/training/DESIGN_Drone_Operator_Training.md §9.2 DR-0) — POS / ATTI and the wind ────────────────────────────

        /// <summary>The World Environment with ONE steady wind blowing toward <paramref name="toward"/> at every height (the scenario's global weather).</summary>
        private void Wind(Vector2 toward)
        {
            _w.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
            _w.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks });
            _w.AddComponent(env, Fdp.Toolkit.Weather.WeatherConditions.SteadyWind(toward));
        }

        private Entity Hovering(Vector3 at, byte flags)
        {
            var d = Drone(at, accel: 15f);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.Manual });
            _w.SetComponent(d, new ManualDrive { Yaw = 0f, Flags = flags });   // sticks centred, nose east
            return d;
        }

        /// <summary>⭐ CE-2508 ① — POS in a 6 m/s wind: the sticks centred, the hover hold cancels the wind — after 30 s it is within 1 m of where it
        /// was, and it LEANS INTO the wind to hold (nose up, facing downwind). 🔴 Red-proof (compiles): the POS ground speed taken as the airspeed
        /// (<c>ground = airspeed + wind</c> with the hold's airspeed 0) ⇒ it rides the wind 180 m ⇒ red.</summary>
        [Fact]
        public void CE2508_Pos_HoldsItsPoint_InA6MpsWind_LeaningIntoIt()
        {
            Wind(new Vector2(6f, 0f));   // toward the east: from behind a drone facing east
            var d = Hovering(new Vector3(0, 0, 20), 0);
            var start = _w.GetComponent<SimTransform>(d).Position;
            Run(60 * 30);
            var end = _w.GetComponent<SimTransform>(d);
            Assert.True(Vector3.Distance(start, end.Position) <= 1f, $"drifted {Vector3.Distance(start, end.Position):F2} m");
            Assert.True(RotorcraftModel.TiltOf(end.Rotation).Pitch > 0.03f, $"pitch {RotorcraftModel.TiltOf(end.Rotation).Pitch:F3}: it must lean back against a tail wind");
        }

        /// <summary>⭐ CE-2508 ② — ATTI in the same wind: the sticks centred level it and NOTHING holds its point — the wind carries it more than 20 m in 30 s
        /// (downwind), at its height. 🔴 Red-proof (compiles): the ATTI flag ignored (the POS branch for every drive) ⇒
        /// it holds ⇒ red.</summary>
        [Fact]
        public void CE2508_Atti_DriftsWithA6MpsWind_MoreThan20mIn30s()
        {
            Wind(new Vector2(6f, 0f));
            var d = Hovering(new Vector3(0, 0, 20), ManualDrive.FlagAtti);
            var start = _w.GetComponent<SimTransform>(d).Position;
            Run(60 * 30);
            var end = _w.GetComponent<SimTransform>(d).Position;
            Assert.True(end.X - start.X > 20f, $"drifted only {end.X - start.X:F1} m downwind");
            Assert.Equal(0f, end.Y - start.Y, 1);           // straight downwind
            Assert.Equal(20f, end.Z, 1);                      // ATTI still holds its height (the collective)
        }

        /// <summary>⭐ CE-2508 — ATTI in still air: full stick forward tilts it to the top pitch, and the drag makes that tilt fly the type's top speed
        /// (± 5 %) along its nose; centred again it levels and slows to a stop by drag alone (no brake), so it overshoots the POS stop.</summary>
        [Fact]
        public void CE2508_Atti_FullStick_FliesTheTopSpeed_AndCoastsToAStop()
        {
            var d = Hovering(new Vector3(0, 0, 20), ManualDrive.FlagAtti);
            _w.SetComponent(d, new ManualDrive { Yaw = 0f, Forward = 1f, Flags = ManualDrive.FlagAtti });
            Run(60 * 45);   // the drag's time constant is top speed / (g tan 20°) ≈ 8.4 s: 45 s is > 5 of them
            var v = _w.GetComponent<SimVelocity>(d).Linear;
            Assert.InRange(v.X, 30f * 0.95f, 30f * 1.05f);
            Assert.Equal(0f, v.Y, 1);
            Assert.True(RotorcraftModel.TiltOf(_w.GetComponent<SimTransform>(d).Rotation).Pitch < -0.3f);   // nose down ≈ 20°
            _w.SetComponent(d, new ManualDrive { Yaw = 0f, Flags = ManualDrive.FlagAtti });
            Run(60 * 2);
            Assert.True(_w.GetComponent<SimVelocity>(d).Linear.X > 5f, "ATTI has no brake: two seconds after release it still coasts");
            Run(60 * 60);
            Assert.True(_w.GetComponent<SimVelocity>(d).Linear.Length() < 0.5f);
        }

        /// <summary>⭐ CE-2508 ③ — a wind STRONGER than its top speed beats the POS hold: it is carried at the difference (8 m/s wind, a 5 m/s drone ⇒
        /// 3 m/s downwind).</summary>
        [Fact]
        public void CE2508_Pos_AWindAboveItsTopSpeed_CarriesItAtTheDifference()
        {
            Wind(new Vector2(0f, 8f));
            var d = Drone(new Vector3(0, 0, 20), accel: 15f);
            _w.SetComponent(d, FlightParams.From(new FlightParamsDto { AccelMps2 = 15f, MaxSpeedMps = 5f }));
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.Manual });
            _w.SetComponent(d, new ManualDrive { Yaw = 0f });
            Run(60 * 5);
            Assert.Equal(3f, _w.GetComponent<SimVelocity>(d).Linear.Y, 2);
        }

        /// <summary>⭐ CE-2508 ④ (R-2084) — a steady frame in a wind, POS and ATTI drones together, allocates NOTHING (the wind read, the airframe seam).</summary>
        [Fact]
        public void CE2508_ASteadyWindyFrame_AllocatesNothing()
        {
            Wind(new Vector2(6f, 2f));
            Hovering(new Vector3(0, 0, 20), 0);
            Hovering(new Vector3(50, 0, 20), ManualDrive.FlagAtti);
            Run(120);   // warm: every path jitted, the weather's entities found
            long before = GC.GetAllocatedBytesForCurrentThread();
            Run(60);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }
        // ── ⭐ CE-2509 (docs/designs/training/DESIGN_Drone_Operator_Training.md §13.10, MF-3) — the airframe's condition the muscle applies ─────────────

        /// <summary>⭐ CE-2509 ① — a MOTOR FAILURE as the brain hands it over (<see cref="AirframeCondition"/>: half its thrust, 20 °/s yaw): with the sticks centred it
        /// SINKS at (1 − 0.5) × <see cref="RotorcraftModel.SinkShare"/> × its climb rate (2 m/s for 8 m/s), it yaws by itself, and full collective barely climbs.
        /// 🔴 Red-proof (compiles): <c>AirframeOf</c> returning Healthy ⇒ it holds 20 m ⇒ red.</summary>
        [Fact]
        public void CE2509_AMotorFailure_Sinks_AndYaws_TheCollectiveCannotHoldIt()
        {
            var d = Hovering(new Vector3(0, 0, 20), 0);
            _w.AddComponent(d, new AirframeCondition { ThrustFactor = 0.5f, YawDriftDegS = 20f });
            for (int i = 0; i < 60 * 3; i++)
            {
                // the brain holds no heading while a motor is out: its drive's heading follows where the nose is (RemotePilot)
                _w.SetComponent(d, new ManualDrive { Yaw = RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(d).Rotation) });
                Run(1);
            }
            var v = _w.GetComponent<SimVelocity>(d).Linear;
            Assert.Equal(-0.5f * RotorcraftModel.SinkShare * 8f, v.Z, 1);
            float yaw = RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(d).Rotation) * 180f / MathF.PI;
            Assert.InRange(yaw, 20f * 3f - 3f, 20f * 3f + 3f);   // the drift's rate
            _w.SetComponent(d, new ManualDrive { Yaw = 0f, Vertical = 1f });
            Run(60 * 2);
            Assert.InRange(_w.GetComponent<SimVelocity>(d).Linear.Z, 0f, 0.5f * 8f - 0.5f * RotorcraftModel.SinkShare * 8f + 0.01f);   // what thrust is left climbs
        }

        /// <summary>⭐ CE-2509 ② — a GUST in POS pushes it at <see cref="RotorcraftModel.PosGustSlip"/> of the gust (10 m/s east ⇒ 3.5 m/s) while it blows; once it ends the
        /// hold stops it WHERE IT IS (it does not fly back — that is the trainee's reaction). 🔴 Red-proof (compiles): the slip removed ⇒ it holds its point ⇒ red.</summary>
        [Fact]
        public void CE2509_AGustInPos_PushesItOffItsPoint_AndItStaysThere()
        {
            var d = Hovering(new Vector3(0, 0, 20), 0);
            _w.AddComponent(d, new AirframeCondition { ThrustFactor = 1f, GustMps = new Vector2(10f, 0f) });
            Run(60 * 4);
            float pushed = _w.GetComponent<SimTransform>(d).Position.X;
            Assert.InRange(pushed, 4f * 3.5f - 0.5f, 4f * 3.5f + 0.5f);
            _w.SetComponent(d, AirframeCondition.Healthy);
            Run(60 * 5);
            Assert.Equal(pushed, _w.GetComponent<SimTransform>(d).Position.X, 1);
            Assert.Equal(20f, _w.GetComponent<SimTransform>(d).Position.Z, 1);
        }

        /// <summary>⭐ CE-2509 ③ — the same gust in ATTI is wind: it carries it, faster and faster (past the POS slip's speed). And a healthy airframe component changes nothing.</summary>
        [Fact]
        public void CE2509_AGustInAtti_CarriesIt_AHealthyConditionChangesNothing()
        {
            var atti = Hovering(new Vector3(0, 0, 20), ManualDrive.FlagAtti);
            _w.AddComponent(atti, new AirframeCondition { ThrustFactor = 1f, GustMps = new Vector2(10f, 0f) });
            var healthy = Hovering(new Vector3(100, 0, 20), 0);
            _w.AddComponent(healthy, AirframeCondition.Healthy);
            Run(60 * 4);
            // ATTI: the gust is wind — the airspeed relaxes toward it at the drag's time constant (≈ 8 s), so it is carried ever faster (not a steady slip)
            Assert.True(_w.GetComponent<SimTransform>(atti).Position.X > 5f, $"ATTI carried only {_w.GetComponent<SimTransform>(atti).Position.X:F1} m");
            Assert.True(_w.GetComponent<SimVelocity>(atti).Linear.X > 3.5f, "ATTI is still gathering speed downwind");
            var hp = _w.GetComponent<SimTransform>(healthy).Position;
            Assert.Equal(100f, hp.X, 3); Assert.Equal(0f, hp.Y, 3); Assert.Equal(20f, hp.Z, 3);
        }

        /// <summary>⭐ CE-2509 ④ (R-2084) — a steady frame with a failed motor and a gust allocates NOTHING.</summary>
        [Fact]
        public void CE2509_ASteadyFaultyFrame_AllocatesNothing()
        {
            var a = Hovering(new Vector3(0, 0, 200), 0);
            _w.AddComponent(a, new AirframeCondition { ThrustFactor = 0.7f, YawDriftDegS = 10f, GustMps = new Vector2(3f, 1f) });
            var b = Hovering(new Vector3(50, 0, 200), ManualDrive.FlagAtti);
            _w.AddComponent(b, new AirframeCondition { ThrustFactor = 0.7f, GustMps = new Vector2(3f, 1f) });
            Run(120);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Run(60);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        // ── ⭐⭐ CE-3740 (docs/designs/air-attack/DESIGN_Air_Operations.md §5c) — a point move clears what stands on its line ──────────

        /// <summary>A terrain with one <paramref name="height"/> m tower over (140..160, −10..10) on flat ground.</summary>
        private void ATowerAt150(float height)
        {
            _w.RegisterManagedComponent<Fdp.Toolkit.Terrain.TerrainWorld>();
            _w.SetSingletonManaged(Fdp.Toolkit.Terrain.TerrainWorldParser.Parse(
                "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"bounds\":[-100,-100,600,100],\"groundZ\":0},\"features\":[" +
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"building\",\"height\":" + height.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"label\":\"T\"}," +
                "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[140,-10],[160,-10],[160,10],[140,10],[140,-10]]]}}]}"));
            Assert.Equal(height, Fdp.Toolkit.World.WorldQuery.Of(_w)!.SurfaceZ(150f, 0f, 100000f), 1);
        }

        /// <summary>⭐ CE-3740 — a flyer sent to a point beyond a tower taller than its height climbs over it early (never lower than the roof
        /// over the footprint, at least the clearance above it), flies on and arrives; with no tower the same move stays level.
        /// 📐 Live: an FPV at its 60 m cruise flew into a 73.5 m tower (demo-city, front-seen-then-struck).
        /// ✅ Red-proof (mutant): <c>ClearAhead</c> answers false ⇒ it flies into the tower at 30 m ⇒ red.</summary>
        [Fact]
        public void CE3740_APointMove_ClimbsOverATowerOnItsLine_AndArrives()
        {
            ATowerAt150(40f);
            var d = Drone(new Vector3(0, 0, 30), accel: 15f);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 5, FinalDestination = new Vector3(300, 0, 30), TargetSpeed = 30 });
            float lowestOver = float.MaxValue;
            for (int i = 0; i < 60 * 30 && _w.GetComponent<NavigationStatus>(d).Result != NavigationResult.Arrived; i++)
            {
                Run(1);
                var at = _w.GetComponent<SimTransform>(d).Position;
                if (at.X >= 139f && at.X <= 161f) lowestOver = MathF.Min(lowestOver, at.Z);
            }
            Assert.True(lowestOver >= 40f + 0.5f * RotorcraftModel.ObstacleClearanceM, $"lowest over the tower {lowestOver:F1} m (roof 40 m)");
            Assert.Equal(NavigationResult.Arrived, _w.GetComponent<NavigationStatus>(d).Result);
            Assert.True(Vector3.Distance(_w.GetComponent<SimTransform>(d).Position, new Vector3(300, 0, 30)) <= RotorcraftModel.DefaultArrivalRadiusM);
        }

        /// <summary>⭐ CE-3740 — what the rule must NOT change: a drone flying 2 m above open ground stays 2 m up (the ground is no obstacle to
        /// a low flyer), and a strike onto a target ON a roof still comes down on it (the last stretch before the point is not looked at).
        /// ✅ Red-proof (mutant): no final stretch (<c>ObstacleFinalM</c> 0) ⇒ the strike climbs to 52 m over the roof and drops onto the point from above (measured) ⇒ red.</summary>
        [Fact]
        public void CE3740_ALowFlyerStaysLow_AndAStrikeStillComesDownOntoARoof()
        {
            ATowerAt150(40f);
            var low = Drone(new Vector3(0, 50, 2), accel: 15f);
            _w.SetComponent(low, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 6, FinalDestination = new Vector3(100, 50, 2), TargetSpeed = 10 });
            float highest = 0f;
            for (int i = 0; i < 60 * 15; i++) { Run(1); highest = MathF.Max(highest, _w.GetComponent<SimTransform>(low).Position.Z); }
            Assert.True(highest <= 2.5f, $"the low flyer climbed to {highest:F1} m");

            var s = Drone(new Vector3(60, 0, 45), accel: 15f);
            _w.SetComponent(s, FlightParams.From(new FlightParamsDto { AccelMps2 = 15f, DetonatesOnImpact = true }));
            _w.SetComponent(s, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 7, FinalDestination = new Vector3(150, 0, 40), TargetSpeed = 30, ArrivalRadius = 0f });
            int frames = 0; float top = 0f;
            while (frames < 60 * 10 && Vector3.Distance(_w.GetComponent<SimTransform>(s).Position, new Vector3(150, 0, 40)) > 1f)
            { Run(1); frames++; top = MathF.Max(top, _w.GetComponent<SimTransform>(s).Position.Z); }
            Assert.True(frames < 60 * 10, $"the strike never reached the roof target — at {_w.GetComponent<SimTransform>(s).Position}");
            Assert.True(top <= 45.5f, $"the strike climbed to {top:F1} m over the roof it strikes instead of coming down its line from 45 m");
        }
    }
}
