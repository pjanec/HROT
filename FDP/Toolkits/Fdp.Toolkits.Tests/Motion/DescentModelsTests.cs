using System;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Combat.Components;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Weather;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ Airborne insertion B-1 / B-2 (docs/designs/airborne/DESIGN_Airborne_Insertion.md §5, §7 acceptance) — a body with a
    /// <see cref="Descent"/> is a Rope / Parachute body (<see cref="Locomotions.Of"/>), moved by <see cref="RopeSlideModel"/> /
    /// <see cref="ParachuteModel"/> through the existing <see cref="AirMotionSystem"/>, and a Pedestrian again once
    /// <see cref="DescentLandingSystem"/> takes the Descent away.
    /// </summary>
    public sealed class DescentModelsTests : IDisposable
    {
        private readonly EntityRepository _w = new();
        private AirMotionSystem _air = new();
        private readonly DescentLandingSystem _landing = new();
        private double _t;

        public DescentModelsTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<Descent>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<Health>();
            _w.RegisterEvent<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>();
            _w.SetSingleton(new GlobalTime());
        }

        public void Dispose() => _w.Dispose();

        private void Step(float dt)
        {
            _t += dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _t, DeltaTime = dt });
            _air.Execute(_w, dt);
            _landing.Execute(_w, dt);
        }

        private Entity Body(Vector3 at, Descent d, Vector3 velocity = default)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(e, new SimVelocity { Linear = velocity });
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.Pedestrian });
            _w.AddComponent(e, new NavigationIntent());
            d.PhaseSince = (SimInstant)_t;
            _w.AddComponent(e, d);
            _w.SetAuthority<SimTransform>(e, true);
            return e;
        }

        private Entity Hover(Vector3 at)
        {
            var h = _w.CreateEntity();
            _w.AddComponent(h, new SimTransform { Position = at, Rotation = Quaternion.Identity });
            _w.AddComponent(h, new SimVelocity());
            _w.AddComponent(h, new Health { Current = 100, Max = 100 });
            return h;
        }

        /// <summary>⭐ B-1 — the descent decides the class: a Pedestrian TYPE with a parachute Descent is a Parachute body, a roped one a
        /// Rope body; both in the AIR domain, neither an aircraft (D-4); without the Descent he is a Pedestrian again.</summary>
        [Fact]
        public void B1_AManWithADescent_ReportsItsClass_AndIsNoAircraft()
        {
            var jumper = Body(new Vector3(0, 0, 400), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Canopy, Canopy = CanopyKind.Round });
            var roper = Body(new Vector3(0, 0, 10), new Descent { Kind = DescentKind.FastRope, Phase = DescentPhase.Slide });
            Assert.Equal(LocomotionClass.Parachute, Locomotions.Of(_w, jumper));
            Assert.Equal(LocomotionClass.Rope, Locomotions.Of(_w, roper));
            Assert.Equal(MotionDomain.Air, Locomotions.DomainOf(Locomotions.Of(_w, jumper)));
            Assert.False(Locomotions.IsAircraft(_w, jumper));
            Assert.False(Locomotions.IsAircraft(_w, roper));
            _w.RemoveComponent<Descent>(jumper);
            Assert.Equal(LocomotionClass.Pedestrian, Locomotions.Of(_w, jumper));
        }

        /// <summary>⭐ B-2 (§5.1) — down a 12 m rope in ~3.5 s, x, y under the anchor the whole way (the helicopter's right door), landed on
        /// the surface, and the Descent gone a second later. ✅ Red-proof: a flat 1 m/s brake over the last 3 m ⇒ ~5 s ⇒ red.</summary>
        [Fact]
        public void B2_ARopedMan_Slides12m_InAbout3Point5s_UnderTheAnchor()
        {
            var heli = Hover(new Vector3(50, 20, 12f - 0.5f));                               // the anchor 0.5 m up ⇒ 12 m of rope to the ground
            var man = Body(new Vector3(50, 20, 11.5f), new Descent { Kind = DescentKind.FastRope, Phase = DescentPhase.Exit, Anchor = heli, AnchorIndex = 0 });
            const float dt = 1f / 60f;
            double landedAt = -1;
            float worstXy = 0f;
            for (int i = 0; i < 60 * 10 && _w.HasComponent<Descent>(man); i++)
            {
                Step(dt);
                var p = _w.GetComponent<SimTransform>(man).Position;
                worstXy = MathF.Max(worstXy, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(50f, 21.2f)));
                if (landedAt < 0 && _w.GetComponent<Descent>(man).Phase == DescentPhase.Landed) landedAt = _t;
            }
            Assert.InRange(landedAt, 3.0, 4.0);
            Assert.True(worstXy < 1e-3f, $"off the rope by {worstXy} m");
            Assert.Equal(0f, _w.GetComponent<SimTransform>(man).Position.Z, 3);
            Assert.False(_w.HasComponent<Descent>(man));                                     // cleared the rope: a Pedestrian again
        }

        /// <summary>⭐ B-2 (§5.1, §5.3) — the helicopter killed while he is on the rope: he falls (gravity) and lands.</summary>
        [Fact]
        public void B2_TheAnchorKilledMidRope_HeFalls()
        {
            var heli = Hover(new Vector3(0, 0, 20f));
            var man = Body(new Vector3(0, 1.2f, 20.5f), new Descent { Kind = DescentKind.FastRope, Phase = DescentPhase.Exit, Anchor = heli });
            for (int i = 0; i < 60; i++) Step(1f / 60f);
            _w.SetComponent(heli, new Health { Current = 0, Max = 100 });
            Step(1f / 60f);
            Assert.Equal(DescentPhase.Falling, _w.GetComponent<Descent>(man).Phase);
            for (int i = 0; i < 60 * 3 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(1f / 60f);
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            Assert.Equal(0f, _w.GetComponent<SimTransform>(man).Position.Z, 3);
        }

        /// <summary>
        /// ⭐ B-6 (§5.3) — a fall hurts by the speed he hits at: 1.5 m (5.4 m/s) nothing, 3.5 m (8.3 m/s) 75 % of his health (incapacitated),
        /// 20 m all of it — a whole-body damage, through the existing chain. ✅ Red-proof: Fall without the impact ⇒ no damage ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(1.5f, 0f)]
        [InlineData(3.5f, 75f)]
        [InlineData(20f, 100f)]
        public void B6_AFall_HurtsByTheSpeedItHitsAt(float height, float damage)
        {
            var heli = Hover(new Vector3(0, 0, 40));
            _w.SetComponent(heli, new Health { Current = 0, Max = 100 });                   // the anchor is dead: he falls from where he is
            var man = Body(new Vector3(5, 5, height), new Descent { Kind = DescentKind.FastRope, Phase = DescentPhase.Falling, Anchor = heli });
            _w.AddComponent(man, new Health { Current = 100, Max = 100 });
            float hurt = 0f;
            for (int i = 0; i < 60 * 5 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++)
            {
                Step(1f / 60f);
                _w.Bus.SwapBuffers();
                foreach (var e in _w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) if (e.HitEntity == man) hurt += e.TotalDamage;
            }
            _w.Bus.SwapBuffers();
            foreach (var e in _w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) if (e.HitEntity == man) hurt += e.TotalDamage;
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            Assert.Equal(damage, hurt, 3);
        }

        /// <summary>
        /// ⭐ B-7 (§7 slice 2) — the EJECTION: a pilot leaving a level A-10 at 300 m / 150 m/s (spawned with its velocity + the rocket's
        /// climb) rides the seat 1.5 s, then his round canopy (his type's 1.5 s opening) is open by ~3 s — at least 50 m above the ejection
        /// height — and he comes down under it. ✅ Red-proof: Exit without the seat's arc ⇒ the static line's Deploying at once, never above
        /// 300 m ⇒ red.
        /// </summary>
        [Fact]
        public void B7_AnEjectedPilot_HasHisCanopyOpenBy3s_AtLeast50mAboveTheEjection()
        {
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var pilot = new Fdp.Interfaces.TkbTemplate("Pilot", 206);
            pilot.AddDescriptor(new ParachuteDto { Canopy = CanopyKind.Round, OpenSeconds = 1.5f });
            db.Register(pilot);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
            var man = Body(new Vector3(0, 0, 300), new Descent { Kind = DescentKind.Ejection, Phase = DescentPhase.Exit, Canopy = CanopyKind.Round },
                           velocity: new Vector3(150f, 0f, ParachuteModel.EjectUpMps));
            _w.AddComponent(man, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (Fdp.Core.TkbTypeId)(206) });
            const float dt = 1f / 60f;
            double openAt = -1;
            float zOpen = 0f, apex = 0f;
            for (int i = 0; i < 60 * 30; i++)
            {
                Step(dt);
                var d = _w.GetComponent<Descent>(man);
                float z = _w.GetComponent<SimTransform>(man).Position.Z;
                apex = MathF.Max(apex, z);
                if (openAt < 0 && d.Phase == DescentPhase.Canopy) { openAt = _t; zOpen = z; }
            }
            Assert.InRange(openAt, 2.9, 3.2);
            Assert.True(zOpen >= 350f, $"canopy open at {zOpen:F0} m");
            Assert.InRange(apex - 300f, 50f, 100f);                                           // the seat's apex (§7 B-7)
            Assert.True(_w.GetComponent<SimTransform>(man).Position.Z < zOpen, "he comes down under it");
        }

        /// <summary>Flies a ram-air jumper from <paramref name="height"/> above <paramref name="start"/> to the ground; returns where he landed.</summary>
        private Vector3 FlyRamAir(Vector3 start, Vector3 target, float height)
        {
            var man = Body(start + new Vector3(0, 0, height),
                           new Descent { Kind = DescentKind.FreeFall, Phase = DescentPhase.Exit, Canopy = CanopyKind.RamAir, Target = target });
            const float dt = 1f / 30f;
            for (int i = 0; i < 30 * 600 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(dt);
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            return _w.GetComponent<SimTransform>(man).Position;
        }

        /// <summary>⭐ B-2 (§5.2) — a ram-air canopy from 1 000 m is flown to his point: within 10 m, in calm air and in a 5 m/s wind.
        /// ✅ Red-proof: guidance returning (0, 0) ⇒ he lands where the glide takes him, hundreds of metres off ⇒ red.</summary>
        [Theory]
        [InlineData(0f, 0f)]
        [InlineData(5f, 0f)]
        [InlineData(-3f, 4f)]
        public void B2_ARamAirJumper_From1000m_LandsWithin10mOfHisPoint(float windX, float windY)
        {
            if (windX != 0f || windY != 0f) Weather(WeatherConditions.SteadyWind(new Vector2(windX, windY)));   // ⭐ CE-3216 W-5
            var target = new Vector3(400, -250, 0);
            var at = FlyRamAir(Vector3.Zero, target, 1000f);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(target.X, target.Y)) <= 10f, $"landed at {at}, wind ({windX},{windY})");
        }

        private sealed class OneRoute : IRouteSource
        {
            public Vector3[] Points = Array.Empty<Vector3>();
            public bool TryGetTrajectory(EntityRepository repo, int id, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(EntityRepository repo, int id, System.Collections.Generic.List<NavRouteWaypoint> into, out bool loop, out int version)
            {
                into.Clear(); loop = false; version = 1;
                for (int i = 0; i < Points.Length; i++) into.Add(new NavRouteWaypoint { Position = Points[i], Kind = i == Points.Length - 1 ? RouteWaypointKind.Ground : RouteWaypointKind.Pass });
                return true;
            }
        }

        /// <summary>A jumper on a route, out of the aircraft <paramref name="height"/> up.</summary>
        private Entity RouteJumper(float height, params Vector3[] points)
        {
            _air = new AirMotionSystem { RouteSource = new OneRoute { Points = points } };
            _w.RegisterComponent<NavigationStatus>();
            var man = Body(new Vector3(0, 0, height), new Descent { Kind = DescentKind.FreeFall, Phase = DescentPhase.Exit, Canopy = CanopyKind.RamAir }, new Vector3(35, 0, 0));
            _w.SetComponent(man, new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = 7, RouteEntityId = 50 });
            _w.AddComponent(man, new NavigationStatus());
            return man;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13154</c> (AB-1) — a canopy flies a ROUTE: from 2 000 m past every waypoint in order and down on the last one, facing the wind, and it opens high because the route needs the height; the order reads Arrived. Only the
        /// turns allocate nothing: a steady canopy frame costs 0 bytes. 🔴 Red-proofs: the pattern flown downwind (<c>up</c> = the wind) ⇒ he lands with it · the waypoints ignored ⇒ none passed · pull at 1 100 m only ⇒ the route is cut.
        /// </summary>
        [Fact]
        public void CE13154_ACanopy_FliesItsRoute_AndLandsIntoTheWind()
        {
            Weather(WeatherConditions.SteadyWind(new Vector2(3f, 0f)));
            var way = new Vector3[] { new(500, 0, 0), new(1970, -300, 0), new(3440, 0, 0), new(4000, 0, 0) };
            var man = RouteJumper(2000f, way);
            int next = 0; float openAt = 0f; double maxTurn = 0; long bytes = 0; float yawAt40 = 99f;
            for (int i = 0; i < 30 * 700 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++)
            {
                if (i == 3000) bytes = GC.GetAllocatedBytesForCurrentThread();
                Step(1f / 30f);
                if (i == 3000) bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var p = (Vector3)_w.GetComponent<SimTransform>(man).Position;
                if (openAt == 0f && _w.GetComponent<Descent>(man).Phase == DescentPhase.Canopy) openAt = p.Z;
                if (next < 3 && Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(way[next].X, way[next].Y)) < 60f) next++;
                Assert.NotEqual(NavigationPhase.RouteCut, _w.GetComponent<NavigationStatus>(man).Phase);
                if (p.Z < 40f && p.Z > 1f)
                {
                    float off = MathF.Abs(MathF.IEEERemainder(RotorcraftModel.YawOf(_w.GetComponent<SimTransform>(man).Rotation) - MathF.PI, 2f * MathF.PI));
                    maxTurn = Math.Max(maxTurn, off * 180 / Math.PI);
                }
                if (p.Z < 40f && yawAt40 == 99f) yawAt40 = p.Z;
            }
            var at = _w.GetComponent<SimTransform>(man).Position;
            Assert.True(openAt > 1500f, $"open at {openAt:F0} m");
            Assert.Equal(3, next);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(4000, 0)) <= 15f, $"landed at {at}");
            Assert.True(maxTurn < 30, $"{maxTurn:F0} deg off the wind on final");
            Assert.Equal(0, bytes);
            Step(1f / 30f);
            var s = _w.GetComponent<NavigationStatus>(man);
            Assert.Equal((7u, NavigationResult.Arrived, NavigationPhase.Landed), (s.IntentId, s.Result, s.Phase));
        }

        /// <summary>⭐⭐ <c>CE-13154</c> (AB-2) — a second leg into a 12 m/s wind his 11 m/s canopy cannot make: the route is CUT, he goes for the landing point and lands within 50 m of it. 🔴 Red-proof: no energy check ⇒ he hangs on the leg ⇒ red.</summary>
        [Fact]
        public void CE13154_ALegTheWindForbids_CutsTheRoute()
        {
            Weather(WeatherConditions.SteadyWind(new Vector2(-12f, 0f)));
            var man = RouteJumper(1500f, new(-800, 0, 0), new(600, 0, 0), new(600, -400, 0), new(-1700, 0, 0));
            bool cut = false;
            for (int i = 0; i < 30 * 500 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++)
            {
                Step(1f / 30f);
                cut |= _w.GetComponent<NavigationStatus>(man).Phase == NavigationPhase.RouteCut;
            }
            var at = _w.GetComponent<SimTransform>(man).Position;
            Assert.True(cut);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(-1700, 0)) <= 50f, $"landed at {at}");
        }

        /// <summary>A rigged vehicle on its place in the hold of an aircraft flying east at 67 m/s, 400 m up.</summary>
        private Entity Load(out Entity plane, byte failed = 0)
        {
            if (!_w.IsComponentTypeRegistered<CargoRig>()) _w.RegisterComponent<CargoRig>();
            plane = Hover(new Vector3(0, 0, 400)); _w.SetComponent(plane, new SimVelocity { Linear = new Vector3(67, 0, 0) });
            var e = Body(new Vector3(-3.2f, 0, 398.35f), default);
            Assert.True(CargoDrop.Start(_w, e, plane, new Vector3(-3.2f, 0, -1.65f), _t));
            _w.SetComponent(e, new Locomotion { Class = LocomotionClass.Wheeled });
            _w.AddComponent(e, new Health { Current = 300, Max = 300 });
            _w.AddComponent(e, new CargoRig { DeRigSeconds = 30, FailedCanopies = failed });
            return e;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13161</c> (HD-2; §11.12) — a VEHICLE dropped: pulled aft down the hold at its floor's height until it is clear of the aircraft, then down under its canopies with the wind — never faster than 15 m/s once they are open —
        /// steered by nobody (the order it holds is ignored), touching down at its canopies' 8 m/s, undamaged; two seconds later it is a vehicle again, still rigged. A steady frame allocates nothing. 🔴 Red-proofs: the branch dropped ⇒ it slips
        /// toward its order's point · the touchdown speed not recorded ⇒ 0.
        /// </summary>
        [Fact]
        public void CE13161_AVehicle_LeavesOverTheRamp_AndLandsUnderItsCanopies()
        {
            Weather(WeatherConditions.SteadyWind(new Vector2(-4f, 0f)));
            var e = Load(out var plane);
            _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, IntentId = 3, FinalDestination = new Vector3(0, 5000, 0) });
            float worst = 0f, outAt = -1f; long bytes = 0;
            for (int i = 0; i < 60 * 120 && _w.GetComponent<Descent>(e).Phase != DescentPhase.Landed; i++)
            {
                var t = _w.GetComponent<SimTransform>(plane); t.Position = (Vector3)t.Position + new Vector3(67f / 60f, 0, 0); _w.SetComponent(plane, t);
                if (i == 1200) bytes = GC.GetAllocatedBytesForCurrentThread();
                Step(1f / 60f);
                if (i == 1200) bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
                var d = _w.GetComponent<Descent>(e);
                var p = (Vector3)_w.GetComponent<SimTransform>(e).Position;
                if (d.Phase == DescentPhase.Exit) Assert.Equal(398.35f, p.Z, 2);
                else if (outAt < 0f) { outAt = (float)_t; Assert.True(p.X - ((Vector3)_w.GetComponent<SimTransform>(plane).Position).X <= -10f, "clear of the aircraft"); }
                if (d.Phase == DescentPhase.Canopy) worst = MathF.Min(worst, _w.GetComponent<SimVelocity>(e).Linear.Z);
            }
            var rig = _w.GetComponent<CargoRig>(e);
            var at = _w.GetComponent<SimTransform>(e).Position;
            Assert.InRange(outAt, 0.8f, 2.5f);
            Assert.True(worst > -15f, $"{worst} m/s under its canopies");
            Assert.InRange(rig.TouchdownMps, 7.5f, 8.5f);
            Assert.InRange(at.Y, -1f, 1f);
            Assert.Equal(0, bytes);
            for (int i = 0; i < 60 * 3; i++) Step(1f / 60f);
            Assert.False(_w.HasComponent<Descent>(e));
            Assert.Equal(LocomotionClass.Wheeled, Locomotions.Of(_w, e));
            Assert.True(CargoRig.Holds(_w, e));
        }

        /// <summary>⭐ <c>CE-13161</c> (§11.8 A7, C) — a canopy that does not open: two carry it down at 9.8 m/s, above the platform's 8.5 ⇒ damaged past driving; with none it falls like a stone (what the scenario's R1 row must be able to see).
        /// 🔴 Red-proof: the failed canopies ignored ⇒ 8 m/s, no damage.</summary>
        [Theory, InlineData(0, 8f, 0f), InlineData(1, 9.8f, 0.65f), InlineData(3, 60f, 1f)]
        public void CE13161_AFailedCanopy_HitsHarder(int failed, float speed, float share)
        {
            var e = Load(out _, (byte)failed);
            float damage = 0f;
            for (int i = 0; i < 60 * 120 && _w.GetComponent<Descent>(e).Phase != DescentPhase.Landed; i++) Step(1f / 60f);
            _w.Bus.SwapBuffers();
            foreach (var hit in _w.Bus.Read<Fdp.Toolkit.Combat.Events.DamageAssessedEvent>()) if (hit.HitEntity == e) damage += hit.TotalDamage;
            Assert.InRange(_w.GetComponent<CargoRig>(e).TouchdownMps, speed * 0.85f, speed * 1.05f);
            Assert.InRange(damage / 300f, share - 0.05f, share + 0.05f);
        }

        /// <summary>⭐ <c>CE-13161</c> (HD-5, §11.8 B6) — two living men of its side beside it free it in its 30 s; one man, two dead ones or two enemies do not. 🔴 Red-proof: count anyone ⇒ the enemies free it.</summary>
        [Fact]
        public void CE13161_TwoMenBesideIt_FreeTheVehicle()
        {
            _w.RegisterComponent<EntityInfo>(); _w.RegisterComponent<CargoRig>();
            var system = new CargoRigSystem();
            Entity Man(ForceId side, float health = 100)
            {
                var m = _w.CreateEntity();
                _w.AddComponent(m, new SimTransform { Position = new Vector3(3, 0, 0), Rotation = Quaternion.Identity });
                _w.AddComponent(m, new Locomotion { Class = LocomotionClass.Pedestrian });
                _w.AddComponent(m, new Health { Current = health, Max = 100 });
                _w.AddComponent(m, new EntityInfo { ForceId = side });
                return m;
            }
            var v = _w.CreateEntity();
            _w.AddComponent(v, new SimTransform { Rotation = Quaternion.Identity }); _w.SetAuthority<SimTransform>(v, true);
            _w.AddComponent(v, new EntityInfo { ForceId = ForceId.Friend });
            _w.AddComponent(v, new CargoRig { DeRigSeconds = 30, TouchdownMps = 8 });
            void Wait(int seconds) { for (int i = 0; i < seconds; i++) system.Execute(_w, 1f); }
            Man(ForceId.Friend); Man(ForceId.Friend, 0); Man(ForceId.Hostile); Man(ForceId.Hostile);
            Wait(20);
            Assert.Equal(0f, _w.GetComponent<CargoRig>(v).DeRigged01);
            Man(ForceId.Friend);
            Wait(29);
            Assert.True(CargoRig.Holds(_w, v));
            Wait(2);
            Assert.False(CargoRig.Holds(_w, v));
        }

        /// <summary>⭐ <c>CE-13154</c> (AB-2) — a route longer than his height carries him (3.4 km round from 1 000 m, still air; he glides about 2.4 km): cut, and he still lands on his point, 1 km off. 🔴 Red-proof: only an IMPOSSIBLE leg cuts ⇒ he comes down
        /// on his way to the second waypoint.</summary>
        [Fact]
        public void CE13154_ARouteTooLongForHisHeight_IsCut()
        {
            var man = RouteJumper(1000f, new(200, 0, 0), new(200, 1500, 0), new(1000, 0, 0));
            bool cut = false;
            for (int i = 0; i < 30 * 500 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++)
            {
                Step(1f / 30f);
                cut |= _w.GetComponent<NavigationStatus>(man).Phase == NavigationPhase.RouteCut;
            }
            var at = _w.GetComponent<SimTransform>(man).Position;
            Assert.True(cut);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(1000, 0)) <= 20f, $"landed at {at}");
        }

        /// <summary>⭐ <c>CE-13157</c> — a man of a team jumped for a point beside the first waypoint: he keeps that offset to the end and lands beside the landing point; an aim point far from the route's start is no lane. 🔴 Red-proof: no lane ⇒ he lands ON the point.</summary>
        [Theory, InlineData(400f, 45f, 45f), InlineData(1500f, 0f, 0f)]
        public void CE13157_AManOfATeam_FliesTheRouteInHisLane(float aimX, float aimY, float landsAtY)
        {
            var man = RouteJumper(1500f, new(400, 0, 0), new(1500, 0, 0));
            _w.GetComponentRW<Descent>(man).Target = new Vector3(aimX, aimY, 0f);
            for (int i = 0; i < 30 * 700 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(1f / 30f);
            var at = (Vector3)_w.GetComponent<SimTransform>(man).Position;
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(1500, landsAtY)) <= 15f, $"landed at {at}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13157</c> — a team of four on one route, out of a level aircraft (35 m/s) one after the other, each in his lane: no two within 15 m of each other from the first gap of 20 m until the first is down — in the free fall, at the opening, round the
        /// waypoints and circling over the landing point. What keeps them apart where the lanes do not (a circle is wider than a lane) is HEIGHT: equal canopies sink alike, so the exit gap stays a height gap. 🔴 Red-proof: one second between the men ⇒ closer (measured in both scenarios).
        /// </summary>
        [Theory]
        [InlineData("high opening", 3000f, 300f, 3f, 0f), InlineData("high opening", 3000f, 300f, 0f, 4f), InlineData("high opening", 3000f, 300f, 0f, 0f)]
        [InlineData("low opening", 4000f, 1500f, 3f, 0f), InlineData("low opening", 4000f, 1500f, 0f, -5f), InlineData("low opening", 4000f, 1500f, -4f, 3f)]
        public void CE13157_ATeamOnOneRoute_StaysApart(string jump, float height, float from, float windX, float windY)
        {
            const float gap = 1f, fly = 35f;
            var wind = new Vector2(windX, windY);
            Weather(WeatherConditions.SteadyWind(wind));
            var side = CanopyFlight.PatternSide(wind);
            Vector3[] way = jump == "high opening" ? new Vector3[] { new(900, 0, 0), new(2400, -300, 0), new(3900, 0, 0), new(4500, 0, 0) } : new Vector3[] { new(2000, 0, 0), new(2500, 0, 0) };
            _air = new AirMotionSystem { RouteSource = new OneRoute { Points = way } };
            _w.RegisterComponent<NavigationStatus>();
            var men = new System.Collections.Generic.List<Entity>();
            var apart = new bool[4, 4];
            float least = float.MaxValue; string where = "";
            for (int i = 0; i < 30 * 900; i++)
            {
                float t = i / 30f;
                if (men.Count < 4 && t >= men.Count * gap)
                {
                    var m = Body(new Vector3(from + fly * t, 0, height), new Descent { Kind = DescentKind.FreeFall, Phase = DescentPhase.Exit, Canopy = CanopyKind.RamAir, Target = way[0] + new Vector3(side * ((men.Count - 1.5f) * 30f), 0) }, new Vector3(35, 0, 0));
                    _w.SetComponent(m, new NavigationIntent { Mode = NavigationMode.FollowRoute, IntentId = 7, RouteEntityId = 50 });
                    _w.AddComponent(m, new NavigationStatus());
                    men.Add(m);
                }
                Step(1f / 30f);
                bool down = false;
                foreach (var m in men) down |= !_w.HasComponent<Descent>(m) || _w.GetComponent<Descent>(m).Phase == DescentPhase.Landed;
                if (down) break;
                for (int a = 0; a < men.Count; a++)
                    for (int b = a + 1; b < men.Count; b++)
                    {
                        float d = Vector3.Distance(_w.GetComponent<SimTransform>(men[a]).Position, _w.GetComponent<SimTransform>(men[b]).Position);
                        if (d > 20f) apart[a, b] = true;
                        if (apart[a, b] && d < least) { least = d; where = $"men {a + 1} and {b + 1} at {t:0} s, {((Vector3)_w.GetComponent<SimTransform>(men[a]).Position).Z:0} m up"; }
                    }
            }
            Assert.Equal(4, men.Count);
            Assert.True(least >= 15f, $"{jump}, wind {windX} {windY}: {least:0.0} m - {where}");
        }

        /// <summary>⭐ <c>CE-13154</c> (S7) — a man killed under his canopy is not steered: he comes down where it takes him, at its own sink. 🔴 Red-proof: the check dropped ⇒ a dead man lands on his point.</summary>
        [Fact]
        public void CE13154_AKilledJumper_IsNoLongerSteered()
        {
            var man = RouteJumper(900f, new(600, 0, 0), new(900, 400, 0));
            _w.AddComponent(man, new Health { Current = 100, Max = 100 });
            for (int i = 0; i < 30 * 15; i++) Step(1f / 30f);
            _w.SetComponent(man, new Health { Current = 0, Max = 100 });
            for (int i = 0; i < 30 * 400 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++)
            {
                Step(1f / 30f);
                if (_w.GetComponent<Descent>(man).Phase == DescentPhase.Canopy) Assert.InRange(_w.GetComponent<SimVelocity>(man).Linear.Z, -7f, -3f);
            }
            var at = _w.GetComponent<SimTransform>(man).Position;
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(900, 400)) > 200f, $"landed at {at}");
        }

        /// <summary>⭐ B-2 (§5.2) — a round canopy cannot fly to a point: it drifts with the wind, so with no point it lands downwind by the
        /// wind × its time under the canopy (the release point is the real aim, §6).</summary>
        [Fact]
        public void B2_ARoundCanopy_LandsWithinItsDrift()
        {
            Weather(WeatherConditions.SteadyWind(new Vector2(3f, 0f)));   // ⭐ CE-3216 W-5
            var man = Body(new Vector3(0, 0, 400), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Exit, Canopy = CanopyKind.Round });
            const float dt = 1f / 30f;
            for (int i = 0; i < 30 * 300 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(dt);
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            var at = _w.GetComponent<SimTransform>(man).Position;
            float expected = 3f * (float)_t;                                                 // the wind for the whole descent
            Assert.InRange(at.X, 0.85f * expected, 1.05f * expected);
            Assert.InRange(at.Y, -1f, 1f);
            Assert.InRange(_t, 400 / 5.5 - 5, 400 / 5.5 + 10);                               // the round canopy's sink
        }

        /// <summary>
        /// ⭐ CE-3216 W-5 (DESIGN_Weather_And_Time.md §4, §5 S1) — a round canopy drifts on the wind AT ITS HEIGHT: calm at 10 m, 6 m/s from the
        /// west at 400 m, linear between. From 400 m he lands about HALF the high wind × his time under the canopy downwind — not the full
        /// high wind (one constant) and not nothing (the ground wind). 🔴 Red-proof: read the wind at the ground (or at a fixed 400 m) ⇒ ~0
        /// (or ~1.0) of it.
        /// </summary>
        [Fact]
        public void CE3216_ARoundCanopy_DriftsOnTheWindAtItsHeight()
        {
            var profile = WeatherConditions.Standard;
            profile.SetWind(0, 10f, 270f, 0f, 0f);
            profile.SetWind(1, 400f, 270f, 6f, 0f);
            profile.WindCount = 2;
            Weather(profile);
            var man = Body(new Vector3(0, 0, 400), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Exit, Canopy = CanopyKind.Round });
            const float dt = 1f / 30f;
            for (int i = 0; i < 30 * 300 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(dt);
            Assert.Equal(DescentPhase.Landed, _w.GetComponent<Descent>(man).Phase);
            var at = _w.GetComponent<SimTransform>(man).Position;
            float fullHigh = 6f * (float)_t;
            Assert.InRange(at.X / fullHigh, 0.35f, 0.65f);
            Assert.InRange(at.Y, -1f, 1f);
        }

        /// <summary>⭐ CE-3216 — the scenario's weather as the World Environment carries it (positionless, with its clock), for <see cref="WeatherField"/>.</summary>
        private void Weather(WeatherConditions weather)
        {
            if (!_w.IsComponentTypeRegistered<ScenarioClock>()) _w.RegisterComponent<ScenarioClock>();
            if (!_w.IsComponentTypeRegistered<WeatherConditions>()) _w.RegisterComponent<WeatherConditions>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, ScenarioClock.Default);
            _w.AddComponent(env, weather);
        }

        /// <summary>
        /// ⭐ B-5 (design §6) — the RELEASE POINT: a static-line jumper who leaves a 35 m/s helicopter 400 m up at the point the helper gives,
        /// in a 4 m/s crosswind and with no point to steer to, lands within 30 m of the DZ point — where leaving over the point lands him
        /// some 300 m downwind. Calm and at rest, the release point IS the point. ✅ Red-proof: a helper returning the point itself ⇒ ~300 m off
        /// ⇒ red.
        /// </summary>
        [Fact]
        public void B5_AStaticLineJumper_LeavingAtTheReleasePoint_LandsOnTheDz()
        {
            var chute = ParachuteModel.Defaults(CanopyKind.Round);
            var dz = new Vector2(1000f, 500f);
            Assert.Equal(dz, ReleasePoint.For(dz, 400f, chute, Vector2.Zero, Vector2.Zero));

            var wind = new Vector2(1f, 4f);
            var carrier = new Vector2(35f, 0f);
            Weather(WeatherConditions.SteadyWind(wind));   // ⭐ CE-3216 W-5
            var at = ReleasePoint.For(dz, 400f, chute, wind, carrier);
            var man = Body(new Vector3(at, 400f), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Exit, Canopy = CanopyKind.Round },
                           velocity: new Vector3(carrier, 0f));
            const float dt = 1f / 30f;
            for (int i = 0; i < 30 * 300 && _w.GetComponent<Descent>(man).Phase != DescentPhase.Landed; i++) Step(dt);
            var landed = _w.GetComponent<SimTransform>(man).Position;
            Assert.True(Vector2.Distance(new Vector2(landed.X, landed.Y), dz) <= 30f, $"released at {at}, landed at {landed}");
        }

        /// <summary>
        /// ⭐ B-2 (§5.2, D-5) — under a ram-air canopy in a steady turn the BANK is the body's roll and obeys φ = atan(V ψ̇ / g) (± 2°), and
        /// the spiral sinks faster than a straight glide. A point straight below a jumper far too high is the spiral (§5.2 guidance ①).
        /// </summary>
        [Fact]
        public void B2_TheBank_IsAtanOfVPsiDotOverG_AndASpiralSinksFasterThanAStraightGlide()
        {
            // (a Target of exactly zero means "no point" — Descent.Target's contract)
            var spiral = Body(new Vector3(100, 100, 900), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Canopy, Canopy = CanopyKind.RamAir, Target = new Vector3(100, 100, 0) });
            var straight = Body(new Vector3(5000, 0, 900), new Descent { Kind = DescentKind.StaticLine, Phase = DescentPhase.Canopy, Canopy = CanopyKind.RamAir });
            const float dt = 1f / 60f;
            for (int i = 0; i < 60 * 8; i++) Step(dt);                                      // the bank lag settles

            var t0 = _w.GetComponent<SimTransform>(spiral);
            float z0s = _w.GetComponent<SimTransform>(straight).Position.Z;
            Step(dt);
            var t1 = _w.GetComponent<SimTransform>(spiral);
            float psiDot = MathF.IEEERemainder(RotorcraftModel.YawOf(t1.Rotation) - RotorcraftModel.YawOf(t0.Rotation), 2f * MathF.PI) / dt;
            float v = Vector2.Distance(new Vector2(t1.Position.X, t1.Position.Y), new Vector2(t0.Position.X, t0.Position.Y)) / dt;
            var (_, roll) = RotorcraftModel.TiltOf(t1.Rotation);
            float expected = MathF.Atan(v * MathF.Abs(psiDot) / DescentRules.Gravity);
            Assert.True(MathF.Abs(psiDot) > 0.3f, $"turning at {psiDot} rad/s");
            Assert.InRange(MathF.Abs(roll) * 180f / MathF.PI, expected * 180f / MathF.PI - 2f, expected * 180f / MathF.PI + 2f);

            float sinkSpiral = (t0.Position.Z - t1.Position.Z) / dt;
            float sinkStraight = (z0s - _w.GetComponent<SimTransform>(straight).Position.Z) / dt;
            // ⭐ CE-13157 — the circle is flown at the pattern's brakes and a gentle turn (one sink rate down to the ground): against a straight glide at the SAME brakes the bank still costs height
            float sinkBraked = sinkStraight * CanopyFlight.Sink(ParachuteModel.Defaults(CanopyKind.RamAir), CanopyFlight.PlanBrakes) / CanopyFlight.Sink(ParachuteModel.Defaults(CanopyKind.RamAir), 0f);
            Assert.True(sinkSpiral > sinkBraked + 0.1f, $"spiral {sinkSpiral} m/s vs straight at its brakes {sinkBraked} m/s");
        }
    }
}
