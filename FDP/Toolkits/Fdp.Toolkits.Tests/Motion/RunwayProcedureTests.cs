using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Physics.Components;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Weather;
using Fdp.Toolkit.Combat.Events;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ CE-13135…13137 (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §16c) — a plane on a runway: parked, taxiing, taking off, landing, waiting, going around. The runway lies east-west along y 0 from x 0 to 2000 (its pads
    /// south of it, spots at y −67.5), on a 1 % slope; the plane has the A-10's numbers.
    /// </summary>
    public sealed class RunwayProcedureTests : IDisposable
    {
        private const float Dt = 1f / 60f, GearZ = 1.75f;
        private const long PlaneType = 9511;
        private static readonly TerrainRunway R = new("one", new(0, 0, 100), new(2000, 0, 120), 45f);

        private sealed class Routes : IRouteSource
        {
            public readonly List<NavRouteWaypoint> Waypoints = new();
            public bool TryGetTrajectory(EntityRepository repo, int id, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(EntityRepository repo, int id, List<NavRouteWaypoint> into, out bool loop, out int version)
            { into.Clear(); into.AddRange(Waypoints); loop = false; version = 1; return into.Count > 0; }
        }

        private readonly EntityRepository _w = new();
        private readonly Routes _routes = new();
        private readonly AirMotionSystem _air;

        public RunwayProcedureTests()
        {
            _w.RegisterComponent<SimTransform>(); _w.RegisterComponent<SimVelocity>(); _w.RegisterComponent<Locomotion>(); _w.RegisterComponent<FlightParams>(); _w.RegisterComponent<FlightState>();
            _w.RegisterComponent<NavigationIntent>(); _w.RegisterComponent<NavigationStatus>(); _w.RegisterComponent<Health>(); _w.RegisterComponent<ManualDrive>(); _w.RegisterComponent<PhysicsCollider>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("plane", PlaneType);
            t.AddDescriptor(new BodyGeometryDto
            {
                ReferencePoint = ReferencePointKind.CentreOfGravity,
                GroundContacts =
                {
                    new GroundContactPoint { Name = "nose", X = 4.2f, Y = 0f, Z = -GearZ, Kind = GroundContactKind.Wheel },
                    new GroundContactPoint { Name = "left", X = -0.5f, Y = 2.6f, Z = -GearZ, Kind = GroundContactKind.Wheel },
                    new GroundContactPoint { Name = "right", X = -0.5f, Y = -2.6f, Z = -GearZ, Kind = GroundContactKind.Wheel },
                },
            });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-9000, -3000), BoundsMax = new(9000, 3000), GroundZ = 100f, Runways = new[] { R } });
            _air = new AirMotionSystem { RouteSource = _routes };
        }

        public void Dispose() => _w.Dispose();

        private Entity Plane(Vector3 at, float yaw, float speed = 0f, bool gear = true)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw) });
            _w.AddComponent(e, new SimVelocity { Linear = new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0f) * speed });
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.FixedWing });
            _w.AddComponent(e, FlightParams.From(new FlightParamsDto { MaxSpeedMps = 200f, CruiseSpeedMps = 150f, StallSpeedMps = 60f, MaxBankDeg = 60f, ClimbMps = 30f, HoverHeightM = 300f, ContactRadiusM = 2f,
                TakeOffRunM = 950f, LandingRunM = 750f, TaxiSpeedMps = 10f }));
            _w.AddComponent(e, new FlightState { Airborne = 1 });
            _w.AddComponent(e, new NavigationIntent()); _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Health { Current = 600, Max = 600 });
            _w.AddComponent(e, new PhysicsCollider { Radius = 2f, Height = 4f });
            if (gear) _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)PlaneType });
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private Entity OnSpot(int end, int k) { var s = R.Spot(end, k); return Plane(new Vector3(s.X, s.Y, s.Z + GearZ), MathF.PI / 2f); }

        private Entity Truck(float x, float y)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = new Vector3(x, y, R.HeightAt(new(x, y))), Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new PhysicsCollider { Radius = 2f, Height = 3f });
            return e;
        }

        private Vector3 At(Entity e) => _w.GetComponentRO<SimTransform>(e).Position;
        private Vector3 Vel(Entity e) => _w.GetComponentRO<SimVelocity>(e).Linear;
        private float YawOf(Entity e) => RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(e).Rotation);
        private bool Down(Entity e) => _w.GetComponentRO<FlightState>(e).Airborne == 0;
        private NavigationStatus Status(Entity e) => _w.GetComponentRO<NavigationStatus>(e);
        private RunwayLog Log(Entity e) => _w.IsComponentTypeRegistered<RunwayLog>() && _w.HasComponent<RunwayLog>(e) ? _w.GetComponentRO<RunwayLog>(e) : default;
        private FieldStage Stage(Entity e) => _w.HasComponent<FieldProcedure>(e) ? _w.GetComponentRO<FieldProcedure>(e).Stage : FieldStage.None;

        /// <summary>Steps until <paramref name="done"/>, checking what no plane may do: leave the ground or meet it off the runway's paving, be fast off the strip, jump, or fly under its stall speed.</summary>
        private float Fly(Entity e, float most, Func<bool> done, Action? each = null)
        {
            var was = At(e); bool wasDown = Down(e); float speedWas = Vel(e).Length();
            for (float t = 0; t < most; t += Dt)
            {
                _air.Execute(_w, Dt);
                var at = At(e); var p = new Vector2(at.X, at.Y); float v = Vel(e).Length();
                Assert.True(Vector3.Distance(at, was) <= MathF.Max(v, speedWas) * Dt + 0.05f, $"it jumped {Vector3.Distance(at, was):0.00} m at {was} ({Stage(e)})");
                if (Down(e))
                {
                    Assert.True(R.OnPaved(p, 1f), $"on the ground off the paving at {at} ({Stage(e)})");
                    Assert.InRange(at.Z - R.HeightAt(p), GearZ - 0.01f, GearZ + 0.01f);
                    if (!R.OnStrip(p)) Assert.True(v <= 11f, $"{v:0.0} m/s off the strip at {at}");
                }
                else if (Stage(e) != FieldStage.None) Assert.True(v >= 60f, $"{v:0.0} m/s in the air ({Stage(e)})");
                if (wasDown != Down(e)) Assert.True(R.OnStrip(p), $"it left or met the ground off the strip at {at}");
                was = at; wasDown = Down(e); speedWas = v;
                each?.Invoke();
                if (done()) return t;
            }
            Assert.Fail($"not done after {most} s: stage {Stage(e)}, at {At(e)}, {Vel(e).Length():0.0} m/s, {Status(e).Phase} / {Status(e).Result}");
            return most;
        }

        /// <summary>
        /// ⭐ A1 / CE-13135 — a plane spawned on a spot (<c>Airborne</c> 1) is found parked and stays; ordered to a point it taxis, lines up at the threshold, lifts off at Vr or faster before the far end, climbs straight on until 150 m, then goes
        /// where it was told. From its own pad, from the FAR end's pad (it taxis down the strip), for both ends. 🔴 Red-proof: <c>IsDown ⇒ return false</c> in <c>OnField</c> ⇒ it never moves ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0, 1, 8000f)] [InlineData(1, 4, -6000f)] [InlineData(0, 5, 8000f)]
        public void AParkedPlane_TaxisAndTakesOff(int pad, int k, float x)
        {
            var e = OnSpot(pad, k); var spot = At(e);
            for (int i = 0; i < 120; i++) _air.Execute(_w, Dt);
            Assert.True(Vector3.Distance(spot, At(e)) < 0.01f); Assert.True(Down(e));
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(x, 1500, 600) });
            float heading = pad == 0 ? 0f : MathF.PI; bool taxied = false, straight = true;
            Fly(e, 240f, () => Log(e).LiftOffs == 1, () => taxied |= Status(e).Phase == NavigationPhase.Taxiing);
            Assert.True(taxied);
            Assert.InRange(Log(e).LiftOffSpeed, 69f, 72f);
            Assert.InRange(MathF.Abs(Log(e).LiftOffPoint.X - R.Threshold(pad).X), 900f, 1100f);
            Fly(e, 60f, () => Stage(e) == FieldStage.None, () => straight &= MathF.Abs(MathF.IEEERemainder(YawOf(e) - heading, 2f * MathF.PI)) < 0.03f && MathF.Abs(At(e).Y) < 1f);
            Assert.True(straight, "it left the runway's line before 150 m");
            Assert.InRange(At(e).Z - R.Threshold(pad).Z, 150f, 160f);
            Fly(e, 120f, () => Status(e).Result == NavigationResult.Arrived);
        }

        /// <summary>⭐ §12b R-1 — with the departure end named, a plane on the other end's pad waits off the strip for its release, then taxis the length of the strip under it. 🔴 Red-proof: drop the <c>Waits</c> term ⇒ it enters the strip unreleased ⇒ red.</summary>
        [Fact]
        public void ANamedRunway_IsEnteredOnlyWhenReleased()
        {
            var e = OnSpot(1, 0); _air.Execute(_w, Dt);
            var order = new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(8000, 0, 600), RunwayEnd = R.A };
            _w.SetComponent(e, order);
            Fly(e, 60f, () => Status(e).Phase == NavigationPhase.AwaitingClearance);
            for (int i = 0; i < 1200; i++) { _air.Execute(_w, Dt); Assert.False(R.OnStrip(new(At(e).X, At(e).Y), 2f)); }
            _w.SetComponent(e, order with { ReleaseHold = true });
            Fly(e, 420f, () => Log(e).LiftOffs == 1);
            Assert.InRange(Log(e).LiftOffPoint.X, 900f, 1100f);
        }

        private Entity Lander(float x = -8000f, float y = 0f, float yaw = 0f, float z = 500f)
        {
            var e = Plane(new Vector3(x, y, z), yaw, 150f);
            _routes.Waypoints.Clear();
            _routes.Waypoints.Add(new(new Vector3(-5000, 0, 0), 150f, RouteWaypointKind.Pass, 400f, RouteHold.None, 0f, 0));
            var s = R.Spot(0, 3);
            _routes.Waypoints.Add(new(new Vector3(s.X, s.Y, 0), 80f, RouteWaypointKind.Ground, 0f, RouteHold.None, 0f, 1));
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = 1, RouteEntityId = 77 });
            return e;
        }

        private bool ParkedAt(Entity e, Vector3 spot) => Status(e).Result == NavigationResult.Arrived && Down(e) && Vel(e) == Vector3.Zero && Vector2.Distance(new(At(e).X, At(e).Y), new(spot.X, spot.Y)) < 2f;

        /// <summary>
        /// ⭐ CE-13137 — a drawn route ending on the ground on a parking spot: down the 3° path (never 10 m below it), touchdown in the first third, onto the spot, facing the strip, Arrived once and only there; then the next order takes off again.
        /// 🔴 Red-proof: drop <c>lands</c> in <c>EnsurePath</c> ⇒ it flies over ⇒ red.
        /// </summary>
        [Fact]
        public void ARouteEndingOnASpot_LandsAndParks()
        {
            var e = Lander(); float below = 0f, sink = 0f; bool early = false;
            Fly(e, 500f, () => ParkedAt(e, R.Spot(0, 3)), () =>
            {
                early |= Status(e).Result == NavigationResult.Arrived && !Down(e);
                if (Stage(e) != FieldStage.Final) return;
                below = MathF.Max(below, 103f + MathF.Tan(3f * MathF.PI / 180f) * (300f - At(e).X) - At(e).Z);
                if (At(e).Z - R.HeightAt(new(At(e).X, At(e).Y)) < GearZ + 0.2f) sink = MathF.Max(sink, 0.01f * Vel(e).X - Vel(e).Z);   // against the 1 % slope
            });
            Assert.False(early, "it said Arrived in the air");
            Assert.True(below < 10f, $"{below:0.0} m below the glide path"); Assert.InRange(sink, 0.1f, 1.5f);
            Assert.Equal(1, Log(e).Touchdowns); Assert.InRange(Log(e).TouchdownPoint.X, 100f, 667f); Assert.InRange(Log(e).TouchdownSpeed, 60f, 80f);
            Assert.InRange(MathF.Abs(MathF.IEEERemainder(YawOf(e) - MathF.PI / 2f, 2f * MathF.PI)), 0f, 0.05f);
            var parked = At(e);
            for (int i = 0; i < 600; i++) _air.Execute(_w, Dt);
            Assert.Equal(parked, At(e));                                                   // the same order does not start again
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 2, FinalDestination = new Vector3(8000, 0, 600) });
            Fly(e, 240f, () => Log(e).LiftOffs == 1);
        }

        /// <summary>A plane anywhere, heading anywhere, told only to land: it joins, lands and parks. 🔴 Red-proof: swap the sign of word RSL's last arc in <c>JoinCurve</c> ⇒ a jump at the gate ⇒ red.</summary>
        [Theory]
        [InlineData(3000, 2000, 2.2f)] [InlineData(-1500, -900, 0.3f)] [InlineData(500, 60, 3.1f)] [InlineData(-3900, 50, 0.02f)] [InlineData(6000, -2500, -1.5f)]
        public void FromAnywhere_ALandOrder_JoinsAndLands(float x, float y, float yaw)
        {
            var e = Plane(new Vector3(x, y, 700), yaw, 150f);
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.Land, IntentId = 3 });
            Fly(e, 600f, () => Status(e).Result == NavigationResult.Arrived && Down(e));
            Assert.True(R.OnPad(new(At(e).X, At(e).Y))); Assert.Equal((1, 0), (Log(e).Touchdowns, Log(e).GoArounds));
        }

        /// <summary>⭐ A6 — a named runway not given: it circles at the gate, in the air, and lands when released. 🔴 Red-proof: <c>cleared = true</c> in <c>Join</c> ⇒ red.</summary>
        [Fact]
        public void NotCleared_ItCirclesAtTheGate()
        {
            var e = Plane(new Vector3(-7000, 0, 500), 0f, 150f);
            var order = new NavigationIntent { Mode = NavigationMode.Land, IntentId = 1, RunwayEnd = R.A, FinalDestination = R.Spot(0, 2) };
            _w.SetComponent(e, order);
            Fly(e, 120f, () => Status(e).Phase == NavigationPhase.AwaitingClearance);
            float far = 0f; float t0 = 0;
            Fly(e, 400f, () => (t0 += Dt) > 300f, () => { far = MathF.Max(far, Vector2.Distance(new(At(e).X, At(e).Y), new(-4000, 0))); Assert.Equal(NavigationPhase.AwaitingClearance, Status(e).Phase); });
            Assert.InRange(far, 1000f, 3000f);
            _w.SetComponent(e, order with { ReleaseHold = true });
            Fly(e, 400f, () => ParkedAt(e, R.Spot(0, 2)));
        }

        /// <summary>⭐ AF-6 — a body on the strip at 30 m: it goes around, flies the circuit and lands once the strip is clear; before it left, it never touched the ground. 🔴 Red-proof: drop <c>Busy</c> in <c>Final</c> ⇒ no go-around ⇒ red.</summary>
        [Fact]
        public void ABodyOnTheStrip_MakesItGoAround()
        {
            var e = Lander(); var truck = Truck(900, 5); float low = 1e9f;
            Fly(e, 300f, () => Log(e).GoArounds == 1, () => low = MathF.Min(low, At(e).Z));
            Fly(e, 30f, () => Stage(e) == FieldStage.Join, () => low = MathF.Min(low, At(e).Z));
            Assert.InRange(low, 115f, 130f);
            _w.GetComponentRW<SimTransform>(truck).Position = new Vector3(900, 400, 100);
            Fly(e, 400f, () => ParkedAt(e, R.Spot(0, 3)));
            Assert.Equal((1, 1), (Log(e).GoArounds, Log(e).Touchdowns));
        }

        /// <summary>⭐ AF-4 / C6 — it lands into the wind; in a calm (2 m/s) from the west it takes the nearer, west end. 🔴 Red-proof: negate <c>along</c> in <c>IntoWind</c> ⇒ red.</summary>
        [Theory]
        [InlineData(90f, 8f, true)] [InlineData(270f, 8f, false)] [InlineData(270f, 2f, true)]
        public unsafe void ItLandsIntoTheWind(float from, float mps, bool eastbound)
        {
            _w.RegisterComponent<WeatherConditions>(); _w.RegisterComponent<ScenarioClock>();
            var env = _w.CreateEntity(); var c = WeatherConditions.Standard; c.WindCount = 1; c.WindAltitudeM[0] = -1000f; c.WindFromDeg[0] = from; c.WindSpeedMps[0] = mps;
            _w.AddComponent(env, new ScenarioClock { StartUtcTicks = ScenarioClock.DefaultStartUtc.Ticks }); _w.AddComponent(env, c);
            var e = Lander(); float vx = 0f;
            Fly(e, 500f, () => Log(e).Touchdowns == 1, () => vx = Vel(e).X);
            Assert.Equal(eastbound, vx > 0f);
            if (eastbound) Assert.InRange(Log(e).TouchdownPoint.X, 0f, 667f); else Assert.InRange(Log(e).TouchdownPoint.X, 1333f, 2000f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-14011</c> (§55) — WIND OVER THE DECK: a carrier's OWN MOTION makes her wind. In a flat calm the true wind cannot pick an end;
        /// her 10 m/s does, and reversing her reverses the end. ⭐ Steaming EAST (+x) ⇒ the wind over her deck comes FROM the east ⇒ roll east,
        /// which is <c>a</c> → <c>b</c> = end 0.
        /// 🔴 Red-proof: drop the <c>SimVelocity</c> term in <c>IntoWindOver</c> ⇒ the calm decides nothing, <c>IntoWind</c> returns false, both asserts red.
        /// </summary>
        [Fact]
        public unsafe void ACarriersOwnMotion_MakesHerWind()
        {
            _w.RegisterComponent<WeatherConditions>(); _w.RegisterComponent<ScenarioClock>();
            var env = _w.CreateEntity(); var c = WeatherConditions.Standard;
            c.WindCount = 1; c.WindAltitudeM[0] = -1000f; c.WindFromDeg[0] = 0f; c.WindSpeedMps[0] = 0f;   // ⭐ a FLAT CALM: only she can decide
            _w.AddComponent(env, new ScenarioClock { StartUtcTicks = ScenarioClock.DefaultStartUtc.Ticks }); _w.AddComponent(env, c);

            var ship = _w.CreateEntity();
            _w.AddComponent(ship, new SimVelocity { Linear = new Vector3(10f, 0f, 0f) });   // steaming EAST at 10 m/s
            var deck = new Fdp.Toolkit.Terrain.TerrainRunway("deck", ship, new Vector3(-150f, 0f, 19.54f), new Vector3(150f, 0f, 19.54f), 30f);

            Assert.True(Fdp.Toolkit.Motion.Airfields.IntoWind(_w, deck, out int end), "her 10 m/s is not calm");
            Assert.Equal(0, end);

            _w.GetComponentRW<SimVelocity>(ship).Linear = new Vector3(-10f, 0f, 0f);   // ⭐ about turn
            Assert.True(Fdp.Toolkit.Motion.Airfields.IntoWind(_w, deck, out end));
            Assert.Equal(1, end);
        }

        /// <summary>
        /// ⭐⭐⭐ <c>CE-14033</c> (ui's NOTE, found walking T15) — A PLANE ON THE B-END PAD MUST DEPART.
        /// <para>📐 ui measured, same preview and only the <c>SimTransform</c> moved: from the WEST pad it lifts off at 69 m/s; from the EAST pad —
        /// where the Terrain-toolbar pad SNAP puts it — it never moves, <c>LocomotionChannel.Status = Failure</c> at once, and because
        /// <c>FieldProcedure</c> never leaves stage None, <c>Depart</c>'s <c>Refuse</c> never runs and NOTHING is logged.</para>
        /// ⚠ Their runway is 2 km as this fixture's is, and their plane sat **12.5 m in from the B end, 67.5 m off the centreline** — placed by
        /// COORDINATE here rather than by <c>Spot(1, k)</c>, because the snap may put it where <c>Spot</c> never does.
        /// ⚠ <c>AParkedPlane_TaxisAndTakesOff</c> already covers <c>Spot(1, 4)</c> and PASSES ⇒ if this passes too, the difference is ui's AUTHORED
        /// geometry (a <c>TerrainFeature</c> pad on terrain <c>airfield</c>), not the end.
        /// </summary>
        [Fact]
        public void CE14033_APlaneOnTheBEndPad_Departs()
        {
            var b = R.Threshold(1);
            var at = new Vector3(b.X - 12.5f, b.Y - 67.5f, b.Z + GearZ);   // ⭐ ui's snapped spot, in this fixture's frame
            var e = Plane(at, MathF.PI);                                    // ⭐ facing back down the strip, as the snap left it
            for (int i = 0; i < 120; i++) _air.Execute(_w, Dt);
            Assert.True(Down(e), "it must be found parked");

            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(-6000f, 1500f, 600f) });
            bool taxied = false;
            Fly(e, 240f, () => Log(e).LiftOffs == 1, () => taxied |= Status(e).Phase == NavigationPhase.Taxiing);

            Assert.True(taxied, "it never even taxied");
            Assert.Equal(1, Log(e).LiftOffs);
        }

        /// <summary>⭐ <c>CE-14011</c> — ASHORE is untouched: a runway with no frame still reads the true wind alone. 🔴 Red-proof: make <c>IntoWindOver</c> subtract unconditionally ⇒ it throws or reads a stranger's velocity.</summary>
        [Fact]
        public unsafe void AshoreTheWindRuleIsUnchanged()
        {
            _w.RegisterComponent<WeatherConditions>(); _w.RegisterComponent<ScenarioClock>();
            var env = _w.CreateEntity(); var c = WeatherConditions.Standard;
            c.WindCount = 1; c.WindAltitudeM[0] = -1000f; c.WindFromDeg[0] = 90f; c.WindSpeedMps[0] = 8f;   // from the EAST
            _w.AddComponent(env, new ScenarioClock { StartUtcTicks = ScenarioClock.DefaultStartUtc.Ticks }); _w.AddComponent(env, c);

            var field = new Fdp.Toolkit.Terrain.TerrainRunway("field", new Vector3(0f, 0f, 100f), new Vector3(2000f, 0f, 100f), 40f);
            Assert.True(Fdp.Toolkit.Motion.Airfields.IntoWind(_w, field, out int end));
            Assert.Equal(0, end);   // ⭐ a wind FROM the east ⇒ roll east ⇒ a → b
        }

        /// <summary>⭐ A8 — a taxiing plane stops for a body in its way (never within 9 m) and goes on when it has gone; while one stands on the strip it does not enter it. 🔴 Red-proof: <c>Ahead ⇒ false</c> ⇒ red.</summary>
        [Fact]
        public void ATaxiingPlane_StopsForABody()
        {
            var e = OnSpot(0, 5); _air.Execute(_w, Dt); var truck = Truck(70, -40); float near = 1e9f; float t = 0;
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(8000, 0, 600) });
            void Watch() => near = MathF.Min(near, Vector2.Distance(new(At(e).X, At(e).Y), new(_w.GetComponentRO<SimTransform>(truck).Position.X, _w.GetComponentRO<SimTransform>(truck).Position.Y)));
            Fly(e, 80f, () => (t += Dt) > 60f, Watch);
            Assert.True(near > 9f, $"{near:0.0} m"); Assert.Equal(0f, Vel(e).Length(), 3);
            _w.GetComponentRW<SimTransform>(truck).Position = new Vector3(1500, 0, 115); t = 0;
            Fly(e, 80f, () => (t += Dt) > 60f, Watch);
            Assert.False(R.OnStrip(new(At(e).X, At(e).Y)));
            _w.GetComponentRW<SimTransform>(truck).Position = new Vector3(1500, 300, 115);
            Fly(e, 200f, () => Log(e).LiftOffs == 1);
        }

        /// <summary>⭐ CE-15031 (found walking tutorial T82) — a truck that DRIVES across a taxiing plane's way, not one that stands there: seen in time, the plane stops short of its track and never
        /// comes within its own nose (9 m) of it, then goes on. 🔴 Red-proof: look 2 s ahead whatever the speed ⇒ 7-8 m ⇒ red.</summary>
        [Fact]
        public void CE15031_ATaxiingPlane_StopsShort_OfATruckDrivingAcross()
        {
            var e = OnSpot(0, 5); _air.Execute(_w, Dt);
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(8000, 0, 600) });
            float t = 0; Fly(e, 60f, () => At(e).Y > -41f && Vel(e).Length() > 8.5f || (t += Dt) > 50f, () => { });
            Assert.True(Vel(e).Length() > 8.5f, "rolling along the taxi lane");
            float dir = MathF.Sign(Vel(e).X), y0 = At(e).Y - 45f, near = 1e9f;   // 30 m ahead of its nose, 45 m aside, across at 10 m/s
            var truck = Truck(At(e).X + dir * 38f, y0);
            _w.SetComponent(truck, new SimVelocity { Linear = new Vector3(0f, 10f, 0f) });
            t = 0;
            Fly(e, 80f, () => t > 14f, () =>
            {
                t += Dt; ref var x = ref _w.GetComponentRW<SimTransform>(truck); x.Position.Y = y0 + 10f * t;
                near = MathF.Min(near, Vector2.Distance(new(At(e).X, At(e).Y), new(x.Position.X, x.Position.Y)));
            });
            Assert.True(near > 9f, $"{near:0.0} m");
            Assert.True(Vel(e).Length() > 1f, "and goes on");
        }

        /// <summary>⭐ A10 — a new order in the air breaks the approach off (it flies the new order); during the take-off roll it does not. 🔴 Red-proof: drop the <c>LandIntent</c> test ⇒ red.</summary>
        [Fact]
        public void ANewOrder_BreaksOffAnApproach_NotARoll()
        {
            var e = Lander();
            Fly(e, 200f, () => Stage(e) == FieldStage.Final);
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 2, FinalDestination = new Vector3(0, 2800, 700) });
            Fly(e, 120f, () => Status(e).Result == NavigationResult.Arrived);
            Assert.Equal(0, Log(e).Touchdowns);
            var d = OnSpot(0, 0); _air.Execute(_w, Dt);
            _w.SetComponent(d, new NavigationIntent { Mode = NavigationMode.DirectPoint, IntentId = 1, FinalDestination = new Vector3(8000, 0, 600) });
            Fly(d, 120f, () => Stage(d) == FieldStage.Roll && Vel(d).Length() > 20f);
            _w.SetComponent(d, new NavigationIntent { IntentId = 2 });
            Fly(d, 60f, () => Log(d).LiftOffs == 1);
        }

        /// <summary>
        /// ⭐ <c>CE-4272</c> — an A-10 spawned on bare ground, on a terrain with NO runway, stays parked and whole for 30 s: no order, then an order to fly, which it refuses (there is nothing to take off from) instead of crashing.
        /// 🔴 Red-proof: park only beside a runway again ⇒ it flies off its spawn point and is wrecked ⇒ red.
        /// </summary>
        [Fact]
        public void AGroundSpawnedPlane_StaysParkedAndWhole_WithNoRunwayAnywhere()
        {
            _w.SetSingletonManaged(new TerrainWorld { BoundsMin = new(-9000, -3000), BoundsMax = new(9000, 3000), GroundZ = 100f });
            var hits = new DroneImpactSystem();
            var e = Plane(new Vector3(-3000, 0, 100f), 0.7f);   // dropped with its reference point ON the ground, as the editor places it
            for (float t = 0; t < 30f; t += Dt)
            {
                if (t >= 10f && _w.GetComponentRO<NavigationIntent>(e).IntentId == 0) _w.SetComponent(e, new NavigationIntent { IntentId = 5, Mode = NavigationMode.DirectPoint, FinalDestination = new Vector3(3000, 0, 400) });
                _air.Execute(_w, Dt); hits.Execute(_w, Dt); _w.Bus.SwapBuffers();
                Assert.Equal(0, _w.Bus.Read<DamageAssessedEvent>().Length);
                Assert.True(Down(e) && Vel(e) == Vector3.Zero && Vector3.Distance(At(e), new Vector3(-3000, 0, 100f + GearZ)) < 0.01f, $"at {t:0.0} s: {At(e)}, {Vel(e)}");
            }
            Assert.Equal(NavigationResult.FailedUnreachable, Status(e).Result);
        }

        /// <summary>A plane with no landing gear, one hanging still above the ground, and one flying past are not touched by any of this; a dead one is not parked. 🔴 Red-proof: drop the <c>Gear</c> test ⇒ red.</summary>
        [Fact]
        public void OnlyAPlaneWithGearStandingOnTheGround_IsParked()
        {
            var bare = Plane(R.Spot(0, 0) + new Vector3(0, 0, 1), 0f, gear: false); var far = Plane(new Vector3(-3000, 0, 110), 0f); var past = Plane(new Vector3(500, 0, 160), 0f, 100f);
            var dead = OnSpot(0, 4); _w.GetComponentRW<Health>(dead).Current = 0f;
            _air.Execute(_w, Dt);
            Assert.False(Down(bare)); Assert.False(Down(far)); Assert.False(Down(past));
            Assert.False(_w.IsComponentTypeRegistered<FieldProcedure>() && _w.HasComponent<FieldProcedure>(dead));
        }

        /// <summary>⭐ R-2084 — a taxi, a roll, a climb-out, a join, an approach and a landing allocate nothing in the steady state.</summary>
        [Fact]
        public void TheProcedures_AllocateNothing()
        {
            var e = Lander(); Truck(900, 300);
            _w.RegisterComponent<BallisticProjectile>();
            Fly(e, 60f, () => Stage(e) == FieldStage.Join); for (int i = 0; i < 5; i++) _air.Execute(_w, Dt);
            Airfields.Taken(_w, e, default);                                               // the first look builds the query
            var seen = new HashSet<FieldStage>(); long bytes = 0; string where = "";
            for (int i = 0; i < 60 * 400 && Status(e).Result != NavigationResult.Arrived; i++)
            {
                var stage = Stage(e);
                long before = GC.GetAllocatedBytesForCurrentThread(); _air.Execute(_w, Dt); long got = GC.GetAllocatedBytesForCurrentThread() - before;
                if (seen.Add(stage) || Stage(e) != stage) continue;                              // a stage's first step may register or grow
                if (got > 0 && bytes == 0) where = $"{stage}: {got} B";
                bytes += got;
            }
            Assert.Superset(new HashSet<FieldStage> { FieldStage.Join, FieldStage.Final, FieldStage.Rollout, FieldStage.TaxiIn, FieldStage.Pivot }, seen);
            Assert.True(bytes == 0, where);
        }

        /// <summary>⭐ A8 — a crash is a crash: a plane rolling into a body on the strip is wrecked, one landing on the strip is not, and one that meets the ground beside the runway is, whatever its phase says.
        /// 🔴 Red-proof: skip the ground phases for a plane again ⇒ the last one flies on ⇒ red.</summary>
        [Fact]
        public void TheStrip_IsNoCrashSite_AnythingElseIs()
        {
            var hits = new DroneImpactSystem();
            int Wrecked(Entity e) { hits.Execute(_w, Dt); _w.Bus.SwapBuffers(); int n = _w.Bus.Read<DamageAssessedEvent>().Length; return n + (_w.GetComponentRO<FlightState>(e).Airborne == 0 && Vel(e) == Vector3.Zero ? 1 : 0); }
            var ok = Plane(new Vector3(400, 0, 104 + 1.8f), 0f, 75f); _w.GetComponentRW<SimVelocity>(ok).Linear = new(75, 0, -1);
            Assert.Equal(0, Wrecked(ok)); _w.DestroyEntity(ok);
            var beside = Plane(new Vector3(400, 200, 101f), 0f, 75f); _w.GetComponentRW<SimVelocity>(beside).Linear = new(75, 0, -4);
            _w.GetComponentRW<NavigationStatus>(beside).Phase = NavigationPhase.Landing;
            Assert.True(Wrecked(beside) > 0); _w.DestroyEntity(beside);
            var roll = Plane(new Vector3(900, 0, 109 + GearZ), 0f, 40f); _w.GetComponentRW<FlightState>(roll).Airborne = 0; Truck(901, 0);
            Assert.True(Wrecked(roll) > 0);
        }
    }
}
