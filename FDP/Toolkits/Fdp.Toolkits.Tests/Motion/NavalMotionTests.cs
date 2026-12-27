using System.Linq;
using System.Collections.Generic;
using System;
using System.Numerics;
using Fdp.Core;
using Fdp.ModuleHost.Abstractions;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Tkb.Domain;
using Xunit;

namespace Fdp.Toolkit.Tests.Motion
{
    /// <summary>
    /// ⭐⭐ <c>CE-13094</c> part 2 (📄 docs/designs/naval/DESIGN_Water_And_Boats.md NV-5 / NV-8, §9b) — the NAVAL domain: <see cref="NavalMotionSystem"/> moves a
    /// Surface body through <see cref="NavalMotionModel"/>: it sails to its point turning no faster than its rudder and arrives on the water line; ordered onto
    /// land it stops AGROUND at the shore (never past it); in a sea it rides the waves (z, pitch and roll from <see cref="HullFloat"/>); a steady frame
    /// allocates nothing. 🔴 Red-proofs: the depth test dropped ⇒ the boat sails onto the beach; the hull's z kept ⇒ it never rides the waves.
    /// </summary>
    public sealed class NavalMotionTests : IDisposable
    {
        private const long BoatType = 9127;
        private const float Dt = 1f / 30f;

        /// <summary>Flat ground at 0; a SEA 2 m deep (level 2) over x 0…400, y 0…400; dry land beyond.</summary>
        private const string Sea = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":2,"label":"sea 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[0,400],[0,0]]]}}]}
            """;

        private readonly EntityRepository _w = new();
        private readonly NavalMotionSystem _naval = new();
        private double _t;

        public NavalMotionTests()
        {
            _w.RegisterComponent<SimTransform>();
            _w.RegisterComponent<SimVelocity>();
            _w.RegisterComponent<Locomotion>();
            _w.RegisterComponent<NavigationIntent>();
            _w.RegisterComponent<NavigationStatus>();
            _w.RegisterComponent<ManualDrive>();
            _w.RegisterComponent<Fdp.Toolkit.Replication.Components.TkbIdentity>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(Sea));
            var db = new Fdp.Toolkit.Tkb.TkbDatabase();
            var t = new Fdp.Interfaces.TkbTemplate("boat", BoatType);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 8f, Width = 3f, Height = 2f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 12f, TurnRateDeg = 20f, AccelMps2 = 2f, DraughtM = 0.8f });
            db.Register(t);
            _w.SetSingletonManaged<Fdp.Interfaces.ITkbDatabase>(db);
        }

        public void Dispose() => _w.Dispose();

        private Entity Boat(Vector3 at)
        {
            var e = _w.CreateEntity();
            _w.AddComponent(e, new SimTransform { Position = at, Rotation = Quaternion.Identity });   // bow east
            _w.AddComponent(e, new SimVelocity());
            _w.AddComponent(e, new Locomotion { Class = LocomotionClass.Surface });
            _w.AddComponent(e, new NavigationIntent());
            _w.AddComponent(e, new NavigationStatus());
            _w.AddComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)BoatType });
            _w.SetAuthority<SimTransform>(e, true);   // this node owns its position (the naval system moves only owned bodies)
            return e;
        }

        private void Order(Entity e, Vector3 to) => _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = to, IntentId = 7 });

        private void Waves(float heightM, float periodS)
        {
            _w.RegisterComponent<Fdp.Toolkit.Weather.ScenarioClock>();
            _w.RegisterComponent<Fdp.Toolkit.Weather.WeatherConditions>();
            var env = _w.CreateEntity();
            _w.AddComponent(env, new Fdp.Toolkit.Weather.ScenarioClock { StartUtcTicks = Fdp.Toolkit.Weather.ScenarioClock.DefaultStartUtc.Ticks });
            var weather = Fdp.Toolkit.Weather.WeatherConditions.Standard;
            weather.WaveHeightM = heightM; weather.WavePeriodS = periodS; weather.WaveFromDeg = 270f;
            _w.AddComponent(env, weather);
        }

        private void Tick()
        {
            _t += Dt;
            if (_w.HasSingleton<GlobalTime>()) { var g = _w.GetSingleton<GlobalTime>(); g.TotalTime = _t; _w.SetSingleton(g); }
            else _w.SetSingleton(new GlobalTime { TotalTime = _t });
            _naval.Execute(_w, Dt);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-19010</c> (📄 docs/designs/undersea/DESIGN_Undersea_Warfare.md §10 F-1) — A SUBMARINE: with no order it lies surfaced, its axis 2.5 m under the water line; ordered to 25 m it goes there under way,
        /// bow down, without losing its course; ordered deeper than the sea it stops its keel clearance above the bed; ordered up it surfaces; a steady frame allocates nothing.
        /// 🔴 Red-proofs: the depth step dropped ⇒ it stays on top; the bed limit dropped ⇒ it lies in the bed.
        /// </summary>
        [Fact]
        public void CE19010_ASubmarine_DivesUnderWay_KeepsOffTheBed_AndSurfaces()
        {
            const long Sub = 9128;
            _w.RegisterComponent<HullFlooding>(); _w.RegisterComponent<DiveOrder>();
            _w.SetSingletonManaged(TerrainWorldParser.Parse(Sea.Replace("\"level\":2", "\"level\":60").Replace("400", "4000")));   // 60 m of water over the ground at 0
            var t = new Fdp.Interfaces.TkbTemplate("sub", Sub);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 56f, Width = 6f, Height = 11.5f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 10f, TurnRateDeg = 3f, AccelMps2 = 0.25f, DraughtM = 5.5f });
            t.AddDescriptor(new DiveParamsDto { AxisBelowWaterM = 2.5f, KeelClearanceM = 5f });
            _w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>().Register(t);
            var e = Boat(new Vector3(500f, 2000f, 57.5f));
            _w.SetComponent(e, new Locomotion { Class = LocomotionClass.Subsurface });
            _w.SetComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)Sub });
            float Z() => (float)_w.GetComponentRO<SimTransform>(e).Position.Z;
            void Run(float seconds) { for (int i = 0; i < seconds / Dt; i++) Tick(); }

            Order(e, new Vector3(3500f, 2000f, 60f));
            Run(40f);
            Assert.Equal(57.5f, Z(), 2);
            _w.AddComponent(e, new DiveOrder { DepthM = 25f, Quick = 1 });
            Run(8f);
            Assert.True(Vector3.Transform(Vector3.UnitX, _w.GetComponentRO<SimTransform>(e).Rotation).Z < -0.05f, "its bow points down");
            Run(32f);
            Assert.Equal(32.5f, Z(), 1);
            _w.SetComponent(e, new DiveOrder { DepthM = 200f });
            Run(60f);
            Assert.Equal(57.5f - (60f - 5.5f - 5f), Z(), 1);   // its keel 5 m above the bed
            _w.SetComponent(e, new DiveOrder { DepthM = 0f });
            Run(90f);
            Assert.Equal(57.5f, Z(), 1);
            Assert.True(_w.GetComponentRO<SimTransform>(e).Position.X > 2000d && Math.Abs(_w.GetComponentRO<SimTransform>(e).Position.Y - 2000d) < 5d, "still on its course");

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) Tick();
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>⭐⭐ <c>CE-19009</c> (§10 F-8) — WATER DIMS SIGHT: from an aircraft and from a ship, a hull awash is seen and one 25 m down is not; both sight arms say the same; over dry land nothing changes.
        /// 🔴 Red-proof: the haze out of <c>SightBlocked</c> ⇒ the dived one is seen.</summary>
        [Fact]
        public void CE19009_WaterHidesADivedHull_FromTheAirAndFromAShip()
        {
            var world = TerrainWorldParser.Parse(Sea.Replace("\"level\":2", "\"level\":60"));
            var q = new TerrainWorldQuery(world);
            var crossed = new List<Fdp.Toolkit.World.TraceCrossing>();
            float Left(Vector3 a, Vector3 b) { q.Trace(a, b, Fdp.Toolkit.World.TracePurpose.Sight, crossed); float k = 1f; foreach (var c in crossed) k *= c.Loss; return k; }
            foreach (var eye in new[] { new Vector3(100f, 100f, 260f), new Vector3(350f, 200f, 78f) })
            {
                Vector3 awash = new(200f, 200f, 60.5f), swimmer = new(200f, 200f, 59.7f), deep = new(200f, 200f, 35f);
                Assert.False(q.SightBlocked(eye, awash));
                Assert.Equal(1f, Left(eye, awash));
                Assert.False(q.SightBlocked(eye, swimmer) && eye.Z > 200f, "a swimmer's shoulders, from the air");
                Assert.True(q.SightBlocked(eye, deep));
                Assert.True(q.SightBlocked(deep, eye), "nor does it see out");
                Assert.True(Left(eye, deep) < TerrainWorld.SightThreshold);
            }
            Assert.False(q.SightBlocked(new Vector3(500f, 500f, 30f), new Vector3(600f, 500f, 1f)));
        }

        /// <summary>
        /// ⭐ <c>CE-13124</c> (Raids SR-12; the user approved the road convoy's follow for boats, `2026-12-23`) — a boat in a COLUMN follows its lead on the lead's
        /// own trail: the road convoy's systems (<c>ConvoyLeadSystem</c> records the trail, <c>ConvoyFollowSystem</c> places the follower on it), the boat's own
        /// motion steering to that point. The lead sails east, then turns north under way; the follower takes the same water (within 6 m of the lead's track), never passes it,
        /// and closes to about the gap. 🔴 Red-proof: no column step in <c>NavalMotionSystem</c> ⇒ the follower never moves.
        /// </summary>
        [Fact]
        public void CE13124_ABoatInAColumn_FollowsItsLeadOnTheLeadsTrail_AtTheGap()
        {
            _w.RegisterComponent<global::CarKinem.Formation.FormationTarget>(); _w.RegisterComponent<global::CarKinem.Formation.FormationController>();
            _w.RegisterComponent<global::CarKinem.Formation.FormationFollower>(); _w.RegisterComponent<global::CarKinem.Convoy.ConvoyTrail>(); _w.RegisterComponent<global::CarKinem.Convoy.ConvoyProgress>();
            var lead = Boat(new Vector3(100f, 100f, 2f));
            var follower = Boat(new Vector3(80f, 100f, 2f));
            _w.AddComponent(lead, new global::CarKinem.Formation.FormationController { Type = global::CarKinem.Formation.FormationType.Column, Params = new global::CarKinem.Formation.FormationParams { Spacing = 20f } });
            _w.AddComponent(follower, new global::CarKinem.Formation.FormationFollower { Leader = lead, SlotIndex = 1, IsInFormation = 1 });
            var leadSys = new global::CarKinem.Systems.ConvoyLeadSystem();
            var followSys = new global::CarKinem.Systems.ConvoyFollowSystem();
            var track = new List<Vector2>();
            float worstOff = 0f;
            string worstAt = "";
            bool turned = false;
            for (int i = 0; i < 30 * 90; i++)
            {
                if (_w.GetComponentRO<SimTransform>(lead).Position.X > 240f) turned = true;   // the second leg given under way, as a planned route turns
                Order(lead, turned ? new Vector3(300f, 300f, 2f) : new Vector3(300f, 100f, 2f));
                leadSys.Execute(_w, Dt);
                followSys.Execute(_w, Dt);
                Tick();
                var lp = _w.GetComponentRO<SimTransform>(lead).Position;
                track.Add(new Vector2(lp.X, lp.Y));
                var fp = _w.GetComponentRO<SimTransform>(follower).Position;
                var f2 = new Vector2(fp.X, fp.Y);
                if (fp.X > 105f)   // once it is on the lead's water: its distance from the lead's track
                {
                    float best = float.MaxValue;
                    foreach (var q in track) best = MathF.Min(best, Vector2.Distance(q, f2));
                    if (best > worstOff) { worstOff = best; worstAt = $"frame {i} at ({fp.X:0.0}, {fp.Y:0.0}), lead ({lp.X:0.0}, {lp.Y:0.0})"; }
                }
                Assert.True(Vector2.Distance(f2, new Vector2(lp.X, lp.Y)) > 3f, $"the follower ran into its lead at frame {i}");
            }
            var end = _w.GetComponentRO<SimTransform>(follower).Position;
            var lend = _w.GetComponentRO<SimTransform>(lead).Position;
            Assert.True(end.Y > 200f, $"the follower turned north after its lead: it is at ({end.X:0}, {end.Y:0})");
            Assert.True(worstOff < 6f, $"the follower left the lead's track by {worstOff:0.0} m, {worstAt}");
            float gap = Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(lend.X, lend.Y));
            Assert.InRange(gap, 8f, 40f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5102</c> (sparse terrain B7 ②) — the WATER PORTAL: a boat in an inset ordered out to sea gets ONE path — the boats' layer to a portal in the
        /// inset's ring, the open-water route past it — and back; a boat already on the outer sea never asks the navmesh; the choice allocates nothing when warm.
        /// 🔴 Red-proofs: no join (the path is the open-water route from the basin); the portal not the cheapest; the at-sea case asking the navmesh.
        /// </summary>
        [Fact]
        public void CE5102_ABoatLeavesAnInsetAndReturns_ThroughAWaterPortal()
        {
            var world = Fdp.Toolkits.Tests.Terrain.WaterSurfaceTests.SparseSea(
                "{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0},"
              + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-100,-100],[100,-100],[100,0],[-100,0],[-100,-100]]]}}");
            var mesh = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(world);
            var counting = new CountingNavmesh(mesh);
            var counter = counting;
            _w.SetSingletonManaged(world);
            _w.SetSingletonManaged<INavmeshProvider>(counting);

            var basin = new Vector3(0f, -50f, 0f);
            var far = new Vector3(400f, -450f, 0f);
            uint layer = (uint)NavLayerMask.Naval;
            var set = NavalPortals.Of(world, counting, layer, 0.8f, 1.5f);
            Assert.NotEmpty(set.OnLayer);
            Assert.All(set.OnLayer, p =>
            {
                Assert.False(MathF.Abs(p.X) <= 100f && MathF.Abs(p.Y) <= 100f, $"a portal inside the inset at {p}");
                Assert.True(MathF.Abs(p.X) <= 150f && MathF.Abs(p.Y) <= 150f, $"a portal outside the ring at {p}");
            });
            var scratch = new WaterRouteScratch();
            int best = NavalPlanner.ChoosePortal(world, counting, set, basin, new Vector2(far.X, far.Y), layer, scratch);
            Assert.True(best >= 0);
            var portal = set.OnLayer[best];
            Assert.True(portal.X > 0f, $"the portal towards the goal (south-east), not {portal}");

            foreach (var (from, to) in new[] { (basin, far), (far, basin) })
            {
                var boat = Boat(from);
                Order(boat, to);
                Tick();
                var path = ((ISimulationView)_w).GetManagedComponentRO<AirPath>(boat);
                Assert.True(path.Points.Length > 2, "a path");
                Assert.True(Vector2.Distance(new Vector2(path.Points[^1].X, path.Points[^1].Y), new Vector2(to.X, to.Y)) < 3f, $"… to its end: {path.Points[^1]}");
                float near = float.MaxValue;
                for (int i = 0; i < path.Points.Length; i++)
                {
                    near = MathF.Min(near, Vector2.Distance(new Vector2(path.Points[i].X, path.Points[i].Y), new Vector2(portal.X, portal.Y)));
                    if (i > 0) Assert.True(Vector3.Distance(path.Points[i - 1], path.Points[i]) < 20f, "one unbroken path");
                }
                Assert.True(near < 6f, $"through the portal in the ring ({near:0.0} m off it)");
                _w.DestroyEntity(boat);
            }

            // already out on the sea: the open-water route alone
            int before = counter.Calls;
            var out1 = Boat(new Vector3(-400f, -400f, 0f));
            Order(out1, far);
            Tick();
            Assert.True(((ISimulationView)_w).GetManagedComponentRO<AirPath>(out1).Points.Length > 2);
            Assert.Equal(before, counter.Calls);

            NavalPlanner.ChoosePortal(world, mesh, set, basin, new Vector2(far.X, far.Y), layer, scratch);
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) NavalPlanner.ChoosePortal(world, mesh, set, basin, new Vector2(far.X, far.Y), layer, scratch);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - bytes);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5130</c> follow-up — the LARGE-SEA concept, built in memory (no import, no files; ≤ 5 s with its bake): a 10 km sea on 50 m outer posts, a
        /// 300 m harbour inset on the coast and one island. A boat's plan leaves the basin by a water portal, crosses the open sea round the island and ends at
        /// its goal. The production planner (an order, one naval step). 🔴 Red-proof: the open-water grid calling every cell wet ⇒ the plan crosses the island.
        /// </summary>
        [Fact]
        public void CE5130_Concept_ALargeSea_ABoatLeavesTheHarbour_RoundsTheIsland_ToItsGoal()
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var island = new Vector2(0f, -3000f);
            const float islandR = 500f;
            float Ground(float x, float y) => Vector2.Distance(new Vector2(x, y), island) <= islandR ? 30f : y < 0f ? -10f : 5f;
            TerrainHeightGrid Grid(float x0, float cell, int posts)
            {
                var z = new float[posts * posts];
                for (int r = 0; r < posts; r++) for (int c = 0; c < posts; c++) z[r * posts + c] = Ground(x0 + c * cell, x0 + r * cell);
                return new TerrainHeightGrid(new Vector2(x0), cell, posts, posts, z);
            }
            var surfaces = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"sea\",\"level\":0},"
              + "\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[[-150,-150],[150,-150],[150,0],[-150,0],[-150,-150]]]}}]}", "harbour").Surfaces;
            var world = new TerrainWorld
            {
                Name = "concept-sea", BoundsMin = new Vector2(-5000f, -8000f), BoundsMax = new Vector2(5000f, 2000f), Surfaces = surfaces,
                Insets = new[] { new TerrainInset { Name = "harbour", Min = new Vector2(-150f), Max = new Vector2(150f), Height = Grid(-170f, 2f, 171) } },
            };
            var outer = new OuterGround(new TerrainHeightGrid(new Vector2(-5000f, -8000f), 50f, 201, 201,
                Enumerable.Range(0, 201 * 201).Select(i => Ground(-5000f + i % 201 * 50f, -8000f + i / 201 * 50f)).ToArray()));
            outer.AttachSea(0f);
            world.AttachOuter(outer);
            var mesh = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(world);
            _w.SetSingletonManaged(world);
            _w.SetSingletonManaged<INavmeshProvider>(mesh);

            var from = new Vector3(0f, -60f, 0f);
            var goal = new Vector3(0f, -4600f, 0f);   // behind the island
            var boat = Boat(from);
            Order(boat, goal);
            Tick();
            var path = ((ISimulationView)_w).GetManagedComponentRO<AirPath>(boat);
            clock.Stop();

            Assert.True(path.Points.Length > 2, "a plan");
            var last = path.Points[^1];
            Assert.True(Vector2.Distance(new Vector2(last.X, last.Y), new Vector2(goal.X, goal.Y)) < 5f, $"… to its goal, not {last}");
            float nearIsland = float.MaxValue, nearPortal = float.MaxValue;
            var portals = NavalPortals.Of(world, mesh, (uint)NavLayerMask.Naval, 0.8f, 1.5f).OnLayer;
            for (int i = 0; i < path.Points.Length; i++)
            {
                var p = new Vector2(path.Points[i].X, path.Points[i].Y);
                nearIsland = MathF.Min(nearIsland, Vector2.Distance(p, island));
                foreach (var q in portals) nearPortal = MathF.Min(nearPortal, Vector2.Distance(p, new Vector2(q.X, q.Y)));
                if (i > 0) Assert.True(Vector3.Distance(path.Points[i - 1], path.Points[i]) < 100f, "one unbroken path");
            }
            Assert.True(nearPortal < 6f, $"out of the harbour by a water portal ({nearPortal:0.0} m off the nearest)");
            Assert.True(nearIsland > islandR, $"round the island, not over it ({nearIsland:0} m from its centre)");
            Assert.True(path.Length < 1.5f * Vector3.Distance(from, goal), $"no long way round: {path.Length:0} m");
            Assert.True(clock.Elapsed.TotalSeconds < 5.0, $"the concept fixture takes {clock.Elapsed.TotalSeconds:0.0} s (budget 5 s)");
        }

        /// <summary>Counts the queries on a navmesh provider, forwarding each.</summary>
        private sealed class CountingNavmesh : INavmeshProvider
        {
            private readonly INavmeshProvider _real;
            public int Calls;
            public CountingNavmesh(INavmeshProvider real) => _real = real;
            public bool IsWalkable(Vector3 p, uint mask = 0xFFFFFFFF) { Calls++; return _real.IsWalkable(p, mask); }
            public bool ProjectToNavmesh(Vector3 p, out Vector3 at, uint mask = 0xFFFFFFFF) { Calls++; return _real.ProjectToNavmesh(p, out at, mask); }
            public bool ProjectNear(Vector3 p, float radius, out Vector3 at, uint mask = 0xFFFFFFFF) { Calls++; return _real.ProjectNear(p, radius, out at, mask); }
            public int SampleNavmeshPoints(Vector3 c, float radius, Span<Vector3> results, uint mask = 0xFFFFFFFF) { Calls++; return _real.SampleNavmeshPoints(c, radius, results, mask); }
            public bool PathExists(Vector3 a, Vector3 b, uint mask = 0xFFFFFFFF) { Calls++; return _real.PathExists(a, b, mask); }
            public float PathCost(Vector3 a, Vector3 b, uint mask = 0xFFFFFFFF) { Calls++; return _real.PathCost(a, b, mask); }
            public uint QueryVersion() => _real.QueryVersion();
            public int PlanPath(Vector3 a, Vector3 b, Span<NavWaypoint> w, uint mask = 0xFFFFFFFF) { Calls++; return _real.PlanPath(a, b, w, mask); }
            public int PathCosts(Vector3 from, ReadOnlySpan<Vector3> to, Span<float> costs, float reach, uint mask, DoorStates? doors) { Calls++; return _real.PathCosts(from, to, costs, reach, mask, doors); }
        }

        /// <summary>The Surface row is the boat's model. ⭐ CE-3856 (DESIGN_Vehicles_In_Water VW-10) — ⛔ SUPERSEDED "Amphibious still fails loudly": an amphibian is a GROUND body now
        /// (null — CarKinematics moves it, afloat by HullFloat), never the boat's planner.</summary>
        [Fact]
        public void CE13094_TheSurfaceRow_IsTheBoat_AnAmphibianIsGround()
        {
            Assert.IsType<NavalMotionModel>(MotionModelTable.Model(LocomotionClass.Surface));
            Assert.Null(MotionModelTable.Model(LocomotionClass.Amphibious));
        }

        /// <summary>⭐ A boat sails to its point: it arrives within the default radius, on the water line (z 2), its heading never turning faster than its rudder.</summary>
        [Fact]
        public void CE13094_ABoat_SailsToItsPoint_TurningAtItsRudder_AndArrivesOnTheWaterLine()
        {
            var boat = Boat(new Vector3(50f, 100f, 2f));
            var to = new Vector3(300f, 300f, 2f);
            Order(boat, to);
            float yaw = 0f, maxTurn = 0f;
            int frames = 0;
            while (_w.GetComponentRO<NavigationStatus>(boat).Result != NavigationResult.Arrived && frames++ < 30 * 120)
            {
                Tick();
                float now = RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(boat).Rotation);
                maxTurn = MathF.Max(maxTurn, MathF.Abs(MathF.IEEERemainder(now - yaw, 2f * MathF.PI)));
                yaw = now;
                Assert.Equal(2f, _w.GetComponentRO<SimTransform>(boat).Position.Z, 3);
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponentRO<NavigationStatus>(boat).Result);
            var at = (Vector3)_w.GetComponentRO<SimTransform>(boat).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(to.X, to.Y)) <= NavalMotionModel.DefaultArrivalRadiusM + 0.5f);
            Assert.True(maxTurn <= 20f * MathF.PI / 180f * Dt + 1e-4f, $"turned {maxTurn} rad in one frame");
            Assert.True(frames < 30 * 60, $"took {frames} frames");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3905</c> (aero's NOTE_Aero_To_Backend_The_Jet_Ski_Will_Not_Run_At_Its_Top_Speed) — ON A LONG STRAIGHT LEG A BOAT REACHES ITS OWN TOP SPEED: ordered with no speed, or
        /// faster than it can go, it runs at its <c>MaxSpeedMps</c> (12 here) and never above; ordered slower (8), it holds that. 📐 The jet ski's "never above 10 m/s" was a misread
        /// scenario row (a once-row `SimVelocity.y > -10`, true at t 0), not the motion: live it ran 29.98 m/s. 🔴 Red-proof: the direct move's top capped at 10 ⇒ red.
        /// </summary>
        [Theory]
        [InlineData(0f, 12f)]     // no speed asked: its own top
        [InlineData(30f, 12f)]    // asked faster than it can go: its own top, never above
        [InlineData(8f, 8f)]      // asked slower: what was asked
        public void CE3905_OnALongStraightLeg_ABoatReachesItsTopSpeed_OrWhatItWasAsked(float asked, float expected)
        {
            var boat = Boat(new Vector3(20f, 200f, 2f));   // bow east, 370 m of open water ahead
            _w.SetComponent(boat, new NavigationIntent { Mode = NavigationMode.DirectPoint, FinalDestination = new Vector3(390f, 200f, 2f), TargetSpeed = asked, IntentId = 7 });
            float most = 0f;
            for (int f = 0; f < 30 * 20; f++)   // 20 s: 12 m/s at 2 m/s² takes 6 s
            {
                Tick();
                most = MathF.Max(most, ((Vector3)_w.GetComponentRO<SimVelocity>(boat).Linear).Length());
            }
            Assert.InRange(most, expected - 0.3f, expected + 0.01f);
        }

        /// <summary>⭐ Ordered onto land (x 450 is dry), it stops AGROUND at the shore — the bow never past x 400 — and the order fails blocked.</summary>
        [Fact]
        public void CE13094_ABoatOrderedOntoLand_StopsAground_AtTheShore()
        {
            var boat = Boat(new Vector3(300f, 200f, 2f));
            Order(boat, new Vector3(450f, 200f, 2f));
            float maxX = 0f;
            for (int i = 0; i < 30 * 40; i++)
            {
                Tick();
                maxX = MathF.Max(maxX, _w.GetComponentRO<SimTransform>(boat).Position.X);
            }
            var s = _w.GetComponentRO<NavigationStatus>(boat);
            Assert.Equal((NavigationResult.FailedBlocked, NavigationPhase.Aground), (s.Result, s.Phase));
            Assert.True(maxX + 4f <= 400f, $"the bow reached x {maxX + 4f}");
            Assert.True(maxX > 380f, $"it stopped short at x {maxX}");
            Assert.Equal(Vector3.Zero, _w.GetComponentRO<SimVelocity>(boat).Linear);
        }

        /// <summary>⭐ In a 2 m sea an idle boat rides the waves: its z is <see cref="HullFloat"/>'s (never the still 2), and it pitches and rolls.</summary>
        [Fact]
        public void CE13094_InASea_AnIdleBoat_RidesTheWaves_PitchingAndRolling()
        {
            Waves(2f, 6f);
            var boat = Boat(new Vector3(200f, 200f, 2f));
            var sea = SeaState.Of(Fdp.Toolkit.Weather.WeatherField.GlobalOf(_w, out _));
            var world = _w.GetSingletonManaged<TerrainWorld>();
            float zMin = float.MaxValue, zMax = float.MinValue, pitchMax = 0f, rollMax = 0f;
            for (int i = 0; i < 30 * 12; i++)
            {
                Tick();
                var tr = _w.GetComponentRO<SimTransform>(boat);
                Assert.True(HullFloat.Place(world, sea, tr.Position.X, tr.Position.Y, RotorcraftModel.YawOf(tr.Rotation), 8f, 3f, _t, out float z, out float pitch, out _));
                Assert.Equal(z, tr.Position.Z, 4);
                var (p, r) = RotorcraftModel.TiltOf(tr.Rotation);
                Assert.Equal(pitch, p, 3);
                zMin = MathF.Min(zMin, z); zMax = MathF.Max(zMax, z);
                pitchMax = MathF.Max(pitchMax, MathF.Abs(p)); rollMax = MathF.Max(rollMax, MathF.Abs(r));
            }
            Assert.True(zMax - zMin > 0.3f && zMax - zMin <= 2f, $"z {zMin}…{zMax}");
            Assert.True(pitchMax > 0.01f, $"pitch {pitchMax}");
            Assert.True(rollMax > 0.005f, $"roll {rollMax}");
        }

        /// <summary>⭐ A steady frame allocates nothing (CLAUDE.md hot path).</summary>
        [Fact]
        public void CE13094_ASteadyFrame_AllocatesNothing()
        {
            Waves(1f, 5f);
            var boat = Boat(new Vector3(50f, 100f, 2f));
            Order(boat, new Vector3(350f, 350f, 2f));
            for (int i = 0; i < 10; i++) Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Tick();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13096</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §9f, NV-10) — SINKING: a WRECKED boat (Health 0) floods full in its FloodSeconds, riding lower
        /// as it does, then settles to the BED (its keel on it) at its sink rate — never more than the rate in one tick — listing; an undamaged boat beside it never
        /// floods. 🔴 Red-proofs: no flooding from damage ⇒ the wreck floats on; the settle not eased ⇒ it drops to the bed in one tick.
        /// </summary>
        [Fact]
        public void CE13096_AWreckFloods_ThenSettlesToTheBed_Listing_AnUndamagedBoatFloats()
        {
            _w.RegisterComponent<HullFlooding>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var t = new Fdp.Interfaces.TkbTemplate("sinker", BoatType + 1);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 8f, Width = 3f, Height = 2f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 12f, TurnRateDeg = 20f, AccelMps2 = 2f, DraughtM = 0.8f, FloodSeconds = 10f, FreeboardM = 0.5f, SinkRateMps = 0.5f, ListDegrees = 10f });
            db.Register(t);
            var wreck = Boat(new Vector3(100f, 100f, 2f));
            _w.SetComponent(wreck, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)(BoatType + 1) });
            _w.AddComponent(wreck, new Fdp.Toolkit.Combat.Components.Health { Current = 0f, Max = 1000f });
            var sound = Boat(new Vector3(200f, 100f, 2f));
            _w.SetComponent(sound, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)(BoatType + 1) });
            _w.AddComponent(sound, new Fdp.Toolkit.Combat.Components.Health { Current = 1000f, Max = 1000f });
            var world = _w.GetSingletonManaged<TerrainWorld>();
            float keelOnBed = world.GroundHeightAt(100f, 100f) + 0.8f;
            float lastZ = 2f; float at10 = 0f;
            for (int i = 0; i < (int)(40f / Dt); i++)
            {
                Tick();
                float z = _w.GetComponentRO<SimTransform>(wreck).Position.Z;
                Assert.True(lastZ - z <= 0.5f * Dt + 0.02f, $"tick {i}: it fell {lastZ - z:F3} m in one tick");
                lastZ = z;
                if (i == (int)(10.5f / Dt)) at10 = _w.GetComponentRO<HullFlooding>(wreck).Flooding;
            }
            Assert.Equal(1f, at10, 3);                                                        // full in its FloodSeconds
            Assert.InRange(lastZ, keelOnBed - 0.05f, keelOnBed + 0.05f);                     // on the bed
            var q = (Quaternion)_w.GetComponentRO<SimTransform>(wreck).Rotation;
            float roll = MathF.Atan2(2f * (q.W * q.X + q.Y * q.Z), 1f - 2f * (q.X * q.X + q.Y * q.Y)) * 180f / MathF.PI;
            Assert.InRange(MathF.Abs(roll), 8f, 12f);                                        // listing
            Assert.False(_w.HasComponent<HullFlooding>(sound));
            Assert.InRange(_w.GetComponentRO<SimTransform>(sound).Position.Z, 1.95f, 2.05f);
        }
    
        /// <summary>⭐⭐ <c>CE-16004</c> (Water_And_Boats §9f: "its TOP speed falls by (1 − Flooding)") — a boat with a little water in it still makes nearly its top speed, a half-full one about half of it, a
        /// full one lies still. 🔴 Red-proof: the flooding multiplied onto the fed-back speed (as it was) ⇒ 5 % of water leaves 0.7 m/s of 12.</summary>
        [Theory]
        [InlineData(0.05f, 10.5f, 11.5f)]
        [InlineData(0.5f, 5f, 6.1f)]
        [InlineData(1f, 0f, 0.05f)]
        public void CE16004_AFloodedBoat_LosesItsTopSpeedByItsShareOfWater_NotNearlyAllOfIt(float flooding, float min, float max)
        {
            _w.RegisterComponent<HullFlooding>();
            _w.RegisterComponent<Fdp.Toolkit.Combat.Components.Health>();
            var boat = Boat(new Vector3(30f, 200f, 2f));
            _w.AddComponent(boat, new HullFlooding { Flooding = flooding });
            _w.AddComponent(boat, new Fdp.Toolkit.Combat.Components.Health { Current = 1000f, Max = 1000f });   // the hole is stopped: the water stays as it is
            Order(boat, new Vector3(380f, 200f, 2f));
            for (int i = 0; i < (int)(12f / Dt); i++) Tick();
            Assert.InRange(_w.GetComponentRO<SimVelocity>(boat).Linear.Length(), min, max);
        }

        // ── CE-13129 / CE-13130 / CE-13107 — boats find their way (DESIGN_Water_And_Boats §9g) ─────────────────────────────────────────────

        /// <summary>An L of water 2 m deep (level 2, the ground at 0): a 60 m reach east along y 0…60, then north along x 340…400 to y 400 (land beyond);
        /// and a pond (2 m) at x 100…160, y 200…260 that joins nothing.</summary>
        private const string Channel = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"river","level":2,"label":"river 0"},
              "geometry":{"type":"Polygon","coordinates":[[[0,0],[400,0],[400,400],[340,400],[340,60],[0,60],[0,0]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"pond","level":2,"label":"pond 1"},
              "geometry":{"type":"Polygon","coordinates":[[[100,200],[160,200],[160,260],[100,260],[100,200]]]}}]}
            """;

        private void ChannelWorld()
        {
            var world = TerrainWorldParser.Parse(Channel);
            _w.SetSingletonManaged(world);
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(world)!;
            _w.SetSingletonManaged<INavmeshProvider>(nav);
        }

        private void Order(Entity e, Vector3 to, uint id) => _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = to, IntentId = id });

        private bool Afloat(Entity e) => NavalMotionModel.Floats(_w.GetSingletonManaged<TerrainWorld>(), _w.GetComponentRO<SimTransform>(e).Position.X, _w.GetComponentRO<SimTransform>(e).Position.Y, 0.8f);

        /// <summary>
        /// ⭐⭐ <c>CE-13129</c> / <c>CE-13130</c> (§9g NB-1, NB-5) — ordered to a point whose straight line crosses LAND, a boat plans its way on the water and FOLLOWS it:
        /// along the reach, round the corner, up the arm — arriving, never aground, its centre always afloat, braking for the bend before it reaches it.
        /// 🔴 Red-proofs: no plan (<c>EnsurePlan</c> skipped) ⇒ it steers straight at the point and stops aground on the reach's north bank; no speed for the
        /// bend (<c>bend = top</c>) ⇒ it reaches the bend at full speed.
        /// </summary>
        [Fact]
        public void CE13129_ABoat_PlansRoundTheLand_AndFollowsTheWater_ToItsPoint()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(30f, 30f, 2f));
            Order(boat, new Vector3(370f, 370f, 2f), 11);
            float approachSpeed = 0f, straightSpeed = 0f;
            int frames = 0;
            while (_w.GetComponentRO<NavigationStatus>(boat).Result != NavigationResult.Arrived && frames++ < 30 * 150)
            {
                Tick();
                var s = _w.GetComponentRO<NavigationStatus>(boat);
                Assert.NotEqual(NavigationResult.FailedBlocked, s.Result);
                Assert.NotEqual(NavigationResult.FailedUnreachable, s.Result);
                Assert.True(Afloat(boat), $"frame {frames}: its centre left the water at {_w.GetComponentRO<SimTransform>(boat).Position}");
                var at = _w.GetComponentRO<SimTransform>(boat).Position;
                float v = ((Vector3)_w.GetComponentRO<SimVelocity>(boat).Linear).Length();
                if (at.X > 330f && at.X < 355f && at.Y < 60f) approachSpeed = MathF.Max(approachSpeed, v);   // still on the straight, the bend ahead
                if (at.X > 120f && at.X < 220f) straightSpeed = MathF.Max(straightSpeed, v);
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponentRO<NavigationStatus>(boat).Result);
            var end = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(370f, 370f)) <= NavalMotionModel.DefaultArrivalRadiusM + 1f);
            // it BRAKES FOR THE BEND AHEAD (ω / |κ| over its braking distance) while its heading is still on the straight
            Assert.True(approachSpeed < straightSpeed - 2f, $"the approach to the bend at {approachSpeed:0.0} m/s, the straight at {straightSpeed:0.0} m/s");
        }

        /// <summary>
        /// ⭐ <c>CE-13129</c> (§9g NB-6) — ordered to water no water joins (the pond), the move fails UNREACHABLE at once and the boat stays where it lay.
        /// 🔴 Red-proof: an unreachable order planned as the straight line ⇒ it sails off and runs aground.
        /// </summary>
        [Fact]
        public void CE13129_AnOrderToWaterNothingJoins_FailsUnreachable_AndTheBoatStays()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(30f, 30f, 2f));
            Order(boat, new Vector3(130f, 230f, 2f), 12);
            for (int i = 0; i < 30 * 5; i++) Tick();
            Assert.Equal(NavigationResult.FailedUnreachable, _w.GetComponentRO<NavigationStatus>(boat).Result);
            var at = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(30f, 30f)) < 1f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13107</c> (§9g NB-7, NV-9) — ordered to a point ASHORE (20 m past the arm's north end) a boat runs in on its path, slows for the last leg and
        /// BEACHES: its bow meets the shore, the move ends Arrived + Unloading and it is held there; ordered back out, it backs off astern until it floats and goes.
        /// 🔴 Red-proofs: the beach leg treated as any contact ⇒ FailedBlocked + Aground; no refloat ⇒ the next order is blocked at the shore.
        /// </summary>
        [Fact]
        public void CE13107_OrderedAshore_ABoatBeaches_IsHeld_ThenBacksOffAstern()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(370f, 250f, 2f));
            _w.SetComponent(boat, new SimTransform { Position = new Vector3(370f, 250f, 2f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });
            Order(boat, new Vector3(370f, 420f, 2f), 13);
            int frames = 0;
            while (_w.GetComponentRO<NavigationStatus>(boat).Phase != NavigationPhase.Unloading && frames++ < 30 * 120) Tick();
            var s = _w.GetComponentRO<NavigationStatus>(boat);
            Assert.Equal((NavigationResult.Arrived, NavigationPhase.Unloading), (s.Result, s.Phase));
            float y = _w.GetComponentRO<SimTransform>(boat).Position.Y;
            Assert.InRange(y + 4f, 395f, 400.5f);                                             // the bow at the shore, never past it
            for (int i = 0; i < 30 * 5; i++) Tick();
            Assert.InRange(_w.GetComponentRO<SimTransform>(boat).Position.Y, y - 0.1f, y + 0.1f);   // held
            Assert.Equal(NavigationPhase.Unloading, _w.GetComponentRO<NavigationStatus>(boat).Phase);

            Order(boat, new Vector3(370f, 150f, 2f), 14);   // pull back
            frames = 0;
            bool Done() { var st = _w.GetComponentRO<NavigationStatus>(boat); return st.IntentId == 14 && st.Result == NavigationResult.Arrived; }
            while (!Done() && frames++ < 30 * 120)
            {
                Tick();
                Assert.NotEqual(NavigationResult.FailedBlocked, _w.GetComponentRO<NavigationStatus>(boat).Result);
            }
            var end = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(370f, 150f)) <= NavalMotionModel.DefaultArrivalRadiusM + 1f, $"ended at {end}");
        }

        /// <summary>
        /// ⭐ <c>CE-3738</c> — a boat PUT on a beach (its bow on the land, never run there by an order) and ordered back out: it backs off astern and
        /// sails; ordered further up the beach it still stops. 🔴 Red-proof: the start-of-order refloat dropped ⇒ it is blocked, Aground.
        /// </summary>
        [Fact]
        public void CE3738_ABoatPutOnABeach_OrderedOut_BacksOff()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(370f, 399f, 2f));
            _w.SetComponent(boat, new SimTransform { Position = new Vector3(370f, 399f, 2f), Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2f) });   // bow north at y 403: on the land
            Order(boat, new Vector3(370f, 150f, 2f), 15);
            bool Done() => _w.GetComponentRO<NavigationStatus>(boat).Result == NavigationResult.Arrived;
            int frames = 0;
            while (!Done() && frames++ < 30 * 120)
            {
                Tick();
                Assert.NotEqual(NavigationResult.FailedBlocked, _w.GetComponentRO<NavigationStatus>(boat).Result);
            }
            Assert.True(Done());
            Assert.True(_w.GetComponentRO<SimTransform>(boat).Position.Y < 165f);
        }

        /// <summary>⭐ <c>CE-13129</c> — a RE-SENT move to the same point (a brain re-issuing its order) keeps the path and the follower's place on it: no stop, no replan.</summary>
        [Fact]
        public void CE13129_AReSentMove_KeepsThePathAndItsPlace()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(30f, 30f, 2f));
            Order(boat, new Vector3(370f, 370f, 2f), 21);
            for (int i = 0; i < 30 * 10; i++) Tick();
            float before = _w.GetComponentRO<AirFollower>(boat).Progress;
            var path = ((ISimulationView)_w).GetManagedComponentRO<AirPath>(boat);
            Order(boat, new Vector3(370.3f, 370.2f, 2f), 22);
            Tick();
            Assert.True(_w.GetComponentRO<AirFollower>(boat).Progress >= before, "its place on the path kept");
            Assert.True(path.S == ((ISimulationView)_w).GetManagedComponentRO<AirPath>(boat).S, "the same compiled path (not replanned)");
            Assert.Equal(22u, ((ISimulationView)_w).GetManagedComponentRO<AirPath>(boat).IntentId);
        }

        /// <summary>⭐ <c>CE-13130</c> — following a path, a steady frame allocates nothing (CLAUDE.md hot path).</summary>
        [Fact]
        public void CE13130_FollowingAPath_ASteadyFrame_AllocatesNothing()
        {
            ChannelWorld();
            var boat = Boat(new Vector3(30f, 30f, 2f));
            Order(boat, new Vector3(370f, 370f, 2f), 31);
            for (int i = 0; i < 30 * 3; i++) Tick();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Tick();
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }
    
        private sealed class OneRoute : IRouteSource
        {
            public readonly List<NavRouteWaypoint> Points = new();
            public bool TryGetTrajectory(EntityRepository repo, int routeNetworkId, out int trajectoryId) { trajectoryId = 0; return false; }
            public bool TryGetRoute(EntityRepository repo, int routeNetworkId, List<NavRouteWaypoint> into, out bool loop, out int version)
            {
                into.Clear(); into.AddRange(Points); loop = false; version = 1; return true;
            }
        }

        /// <summary>A boat ordered along: (100, 100) → a Moor at (200, 100) with <paramref name="hold"/> → (100, 300).</summary>
        private (Entity Boat, NavalMotionSystem System) Berthing(RouteHold hold, float seconds)
        {
            var routes = new OneRoute();
            routes.Points.Add(new NavRouteWaypoint(new Vector3(100f, 100f, 2f), 4f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0));
            routes.Points.Add(new NavRouteWaypoint(new Vector3(200f, 100f, 2f), 1.5f, RouteWaypointKind.Moor, 0f, hold, seconds, 0));
            routes.Points.Add(new NavRouteWaypoint(new Vector3(100f, 300f, 2f), 4f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0));
            var boat = Boat(new Vector3(50f, 100f, 2f));
            _w.SetComponent(boat, new NavigationIntent { Mode = NavigationMode.FollowRoute, RouteEntityId = 5, IntentId = 9 });
            return (boat, new NavalMotionSystem { RouteSource = routes });
        }

        private void Tick(NavalMotionSystem system)
        {
            _t += Dt;
            _w.SetSingleton(new GlobalTime { TotalTime = _t });
            system.Execute(_w, Dt);
        }

        private bool IsMoored(Entity e) => _w.IsComponentTypeRegistered<Moored>() && _w.HasComponent<Moored>(e);

        /// <summary>
        /// ⭐⭐ <c>CE-5087</c> (Open-Sea Navigation OS-R5…R7) — a route with a Moor waypoint: the boat stands there within 0.5 m and 2° of the leg's heading, still,
        /// for its hold; then it backs straight out to the approach point (heading kept) and sails on. 🔴 Red-proofs: the berth approach not run (the Moor flown
        /// through) ⇒ never moored; the back-out skipped ⇒ it turns at the berth and never returns to the approach point bow-east.
        /// </summary>
        [Fact]
        public void CE5087_AMoorWaypoint_BerthsOnTheLegsHeading_HoldsItsTime_BacksOut_AndSailsOn()
        {
            var (boat, system) = Berthing(RouteHold.Seconds, 5f);
            for (int i = 0; i < 30 * 200 && !IsMoored(boat); i++) Tick(system);
            Assert.True(IsMoored(boat), "never moored");
            var at = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.InRange(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(200f, 100f)), 0f, NavalMotionModel.BerthToleranceM);
            Assert.InRange(MathF.Abs(RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(boat).Rotation)) * 180f / MathF.PI, 0f, NavalMotionModel.BerthHeadingDeg);
            for (int i = 0; i < 30 * 4; i++) Tick(system);
            var held = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.Equal((at.X, at.Y), (held.X, held.Y));
            Assert.Equal(0f, _w.GetComponentRO<SimVelocity>(boat).Linear.Length());

            float backHeading = 0f, nearApproach = float.MaxValue;
            for (int i = 0; i < 30 * 200 && IsMoored(boat); i++)
            {
                Tick(system);
                backHeading = MathF.Max(backHeading, MathF.Abs(RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(boat).Rotation)));
                var p = _w.GetComponentRO<SimTransform>(boat).Position;
                nearApproach = MathF.Min(nearApproach, Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(100f, 100f)));
            }
            Assert.False(IsMoored(boat));
            Assert.InRange(nearApproach, 0f, 1f);
            Assert.InRange(backHeading * 180f / MathF.PI, 0f, 2f);
            var result = NavigationResult.InProgress;
            for (int i = 0; i < 30 * 300 && result != NavigationResult.Arrived; i++) { Tick(system); result = _w.GetComponentRO<NavigationStatus>(boat).Result; }
            Assert.Equal(NavigationResult.Arrived, result);
            var end = _w.GetComponentRO<SimTransform>(boat).Position;
            Assert.InRange(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(100f, 300f)), 0f, NavalMotionModel.DefaultArrivalRadiusM + 1f);
        }

        /// <summary>
        /// ⭐ <c>CE-5087</c> — a Pickup hold is the BRAIN's to end (as a helicopter's): Loading is reported, the boat holds until the release rises; a moored and a
        /// backing-out steady frame allocate nothing. 🔴 Red-proof: the release ignored ⇒ still moored.
        /// </summary>
        [Fact]
        public void CE5087_APickupHold_IsReleasedByTheBrain_AndABerthAllocatesNothing()
        {
            var (boat, system) = Berthing(RouteHold.Pickup, 0f);
            for (int i = 0; i < 30 * 200 && !IsMoored(boat); i++) Tick(system);
            for (int i = 0; i < 30 * 30; i++) Tick(system);
            Assert.Equal(MooredState.Moored, _w.GetComponentRO<Moored>(boat).State);
            Assert.Equal(NavigationPhase.Loading, _w.GetComponentRO<NavigationStatus>(boat).Phase);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Tick(system);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);

            var intent = _w.GetComponentRO<NavigationIntent>(boat);
            intent.ReleaseHold = true;
            _w.SetComponent(boat, intent);
            for (int i = 0; i < 30 * 5; i++) Tick(system);
            Assert.Equal(MooredState.BackingOut, _w.GetComponentRO<Moored>(boat).State);
            before = GC.GetAllocatedBytesForCurrentThread();
            Tick(system);
            Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5132</c> (Open-Sea Navigation OS-R5a) — a ship whose ramp is at the STERN berths stern-first: at the approach point she stops and swings on the spot, then goes astern down the leg; moored
        /// within 0.5 m with her heading the leg's REVERSE (2°); released, she leaves AHEAD to the approach point, the heading kept, and the route goes on. A steady frame of the swing, the way in and the way
        /// out allocates nothing. 🔴 Red-proofs: the stern ramp not read ⇒ she lies bow-to; the way out not reversed ⇒ she backs over the quay.
        /// </summary>
        [Fact]
        public void CE5132_AShipWithASternRamp_SwingsAndBerthsSternFirst_AndLeavesAhead()
        {
            const long type = BoatType + 5132;
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>()!;
            var t = new Fdp.Interfaces.TkbTemplate("stern ferry", type);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 24f, Width = 6f, Height = 4f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 8f, TurnRateDeg = 6f, AccelMps2 = 0.5f, DraughtM = 0.8f });
            t.AddDescriptor(new VehicleOpeningsDto { Openings = new List<OpeningDto> { new() { Id = 0, Kind = OpeningKind.Ramp, FacingDegrees = 180f, HingeX = -12f, LengthM = 4f, WidthM = 4f, OpenSeconds = 5f } } });
            db.Register(t);
            var (boat, system) = Berthing(RouteHold.Seconds, 5f);
            _w.SetComponent(boat, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)type });
            float Yaw() => RotorcraftModel.YawOf(_w.GetComponentRO<SimTransform>(boat).Rotation) * 180f / MathF.PI;
            Vector2 At() { var q = _w.GetComponentRO<SimTransform>(boat).Position; return new Vector2(q.X, q.Y); }
            float farthest = 0f, turnedPast = 200f;
            long allocated = 0;
            for (int i = 0; i < 30 * 700 && !IsMoored(boat); i++)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                Tick(system);
                if (i > 30 * 60 && !IsMoored(boat)) allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                farthest = MathF.Max(farthest, At().X);
                if (MathF.Abs(Yaw()) > 30f && MathF.Abs(Yaw()) < 150f) turnedPast = MathF.Min(turnedPast, 200f - At().X);
            }
            Assert.True(IsMoored(boat), $"never moored: at {At()}, heading {Yaw():0.0}, {_w.GetComponentRO<NavigationStatus>(boat).Result}");
            Assert.Equal(0L, allocated);
            Assert.InRange(Vector2.Distance(At(), new Vector2(200f, 100f)), 0f, NavalMotionModel.BerthToleranceM);
            Assert.InRange(180f - MathF.Abs(Yaw()), 0f, NavalMotionModel.BerthHeadingDeg);
            Assert.True(turnedPast > 85f, $"she swung at the approach point, not {turnedPast:0} m off the quay");
            Assert.True(farthest < 200.6f, $"she ran past the berth: {farthest:0.0}");

            // her ramp was used and is going up (5 s): released, she waits for it, and no longer. 🔴 Red-proof: the state asked for Closed (it stays Closing) ⇒ she never leaves
            _w.RegisterComponent<Fdp.Toolkit.Behavior.Components.VehicleOpenings>();
            var ramp = new Fdp.Toolkit.Behavior.Components.VehicleOpenings { Count = 1 };
            ramp.Slots[0] = new Fdp.Toolkit.Behavior.Components.OpeningSlot { State = Fdp.Toolkit.Behavior.Components.OpeningState.Closing, Since = _t + 4d };
            _w.AddComponent(boat, ramp);
            for (int i = 0; i < 30 * 8; i++) Tick(system);
            Assert.Equal(MooredState.Releasing, _w.GetComponentRO<Moored>(boat).State);

            float nearApproach = float.MaxValue;
            for (int i = 0; i < 30 * 300 && IsMoored(boat); i++)
            {
                Tick(system);
                farthest = MathF.Max(farthest, At().X);
                Assert.InRange(180f - MathF.Abs(Yaw()), 0f, 2.1f);
                nearApproach = MathF.Min(nearApproach, Vector2.Distance(At(), new Vector2(100f, 100f)));
            }
            Assert.False(IsMoored(boat));
            Assert.InRange(nearApproach, 0f, 1f);
            Assert.True(farthest < 200.6f, $"she went into the quay on leaving: {farthest:0.0}");
            var result = NavigationResult.InProgress;
            for (int i = 0; i < 30 * 300 && result != NavigationResult.Arrived; i++) { Tick(system); result = _w.GetComponentRO<NavigationStatus>(boat).Result; }
            Assert.Equal(NavigationResult.Arrived, result);

            // the route check: the swing needs the whole hull's circle; a bow-to ship does not
            var world = _w.GetSingletonManaged<TerrainWorld>()!;
            var route = new[] { new NavRouteWaypoint(new Vector3(30f, 100f, 2f), 4f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0), new NavRouteWaypoint(new Vector3(200f, 100f, 2f), 1.5f, RouteWaypointKind.Moor, 0f, RouteHold.None, 0f, 0) };
            var from = new Vector3(25f, 100f, 2f);
            bool bow = NavalRouteCheck.TryFindShallow(world, from, route, false, 0.8f, 6f, 6f, out _);
            Assert.False(bow);
            Assert.True(NavalRouteCheck.TryFindShallow(world, from, route, false, 0.8f, 6f, 6f, out var leg, sternToLengthM: 120f) && leg.Turn && leg.Waypoint == 0, "her stern would swing over the bank");
        }

        /// <summary>
        /// ⭐ <c>CE-5115</c> (Open-Sea Navigation OS-R4) — a ship's authored route with a leg too shallow for it is a SCENARIO PROBLEM: judged from the intent the
        /// scenario gave it (not yet applied) and from the one it is running; the leg judged after a Moor starts at the approach point; a route in deep water says
        /// nothing. 🔴 Red-proof: the check never finds a leg ⇒ no problem listed.
        /// </summary>
        [Fact]
        public void CE5115_AnAuthoredLegThroughShallowWater_IsAScenarioProblem()
        {
            var routes = new OneRoute();
            void Route(params (float X, float Y, RouteWaypointKind Kind)[] points)
            {
                routes.Points.Clear();
                foreach (var p in points) routes.Points.Add(new NavRouteWaypoint(new Vector3(p.X, p.Y, 2f), 4f, p.Kind, 0f, RouteHold.None, 0f, 0));
            }
            var boat = Boat(new Vector3(50f, 100f, 2f));
            _w.RegisterManagedComponent<Fdp.Toolkit.Behavior.Components.UnitIntent>();
            _w.SetManagedComponent(boat, new Fdp.Toolkit.Behavior.Components.UnitIntent
            {
                Behavior = new Fdp.Toolkit.Behavior.Components.IntentSlot { Name = "FollowRoute", Params = "{\"routeEntityId\":5}" },
            });
            var problems = new List<Fdp.Toolkit.Scenario.ScenarioProblem>();

            Route((200f, 100f, RouteWaypointKind.Pass), (200f, 300f, RouteWaypointKind.Pass));
            Assert.Equal(0, Fdp.Toolkit.Scenario.ScenarioProblems.Collect(_w, problems, routes));

            Route((200f, 100f, RouteWaypointKind.Pass), (460f, 100f, RouteWaypointKind.Pass));   // east of x 400 is dry land
            Assert.Equal(1, Fdp.Toolkit.Scenario.ScenarioProblems.Collect(_w, problems, routes));
            Assert.Equal((Fdp.Toolkit.Scenario.ScenarioProblemKind.ShallowRoute, boat), (problems[0].Kind, problems[0].Culprit));
            Assert.Contains("waypoint 2 is over dry land at (40", Fdp.Toolkit.Scenario.ScenarioProblems.Text(_w, problems[0], routes));

            // after a Moor the ship backs to the approach point: the next leg is judged from THERE, not from the berth
            var from = new Vector3(50f, 100f, 2f);
            Route((100f, 100f, RouteWaypointKind.Pass), (390f, 100f, RouteWaypointKind.Moor), (100f, 300f, RouteWaypointKind.Pass));
            Assert.False(NavalRouteCheck.TryFindShallow(_w.GetSingletonManaged<TerrainWorld>(), from, routes.Points, false, 0.8f, 0.5f, 90f, out _));
            Assert.True(NavalRouteCheck.TryFindShallow(_w.GetSingletonManaged<TerrainWorld>(), from, routes.Points, false, 1.8f, 0.5f, 90f, out var leg), "2 m of water, a 1.8 m draught");
            Assert.Equal((0, 2f), (leg.Waypoint, MathF.Round(leg.DepthM)));

            // running, the same route is judged from its intent
            _w.SetManagedComponent(boat, new Fdp.Toolkit.Behavior.Components.UnitIntent());
            Route((460f, 100f, RouteWaypointKind.Pass));
            _w.SetComponent(boat, new NavigationIntent { Mode = NavigationMode.FollowRoute, RouteEntityId = 5, IntentId = 9 });
            Assert.Equal(1, Fdp.Toolkit.Scenario.ScenarioProblems.Collect(_w, problems, routes));
        }

        /// <summary>
        /// ⭐ <c>CE-5116</c> — the TURNS are swept too: on <c>sparse-sea-mini</c> a carrier backed out to an approach point near the shore (y 17750) turns right
        /// about out of the dredged channel ⇒ warned at that turn, though every straight leg is deep; with the approach point at 17400, and on the committed
        /// docks route, nothing is. 🔴 Red-proof: the turn not swept ⇒ no warning at 17750.
        /// </summary>
        [Fact]
        public void CE5116_TheTurnAfterBackingOutOfABerth_IsSwept()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "sparse-sea-mini");
            var world = TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "sparse-sea-mini.world.geojson")), "sparse-sea-mini", TerrainAssets.ForFolder(folder));
            var from = new Vector3(10000f, 16500f, 0f);
            NavRouteWaypoint[] Berth(float approach, float? on) => new[]
            {
                new NavRouteWaypoint(new Vector3(10000f, approach, 0f), 6f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0),
                new NavRouteWaypoint(new Vector3(10000f, 18070f, 0f), 1.5f, RouteWaypointKind.Moor, 0f, RouteHold.Seconds, 60f, 0),
            }.Concat(on is { } y ? new[] { new NavRouteWaypoint(new Vector3(10000f, y, 0f), 6f, RouteWaypointKind.Pass, 0f, RouteHold.None, 0f, 0) } : Array.Empty<NavRouteWaypoint>()).ToArray();
            bool Shallow(NavRouteWaypoint[] route, out ShallowLeg leg) => NavalRouteCheck.TryFindShallow(world, from, route, false, 11f, 43.3f, 1.2f, out leg);

            Assert.True(Shallow(Berth(17750f, 16800f), out var found), "the right-about turn from 17750 leaves the channel");
            Assert.True(found.Turn);
            Assert.Equal(0, found.Waypoint);
            Assert.InRange(MathF.Abs(found.At.X - 10000f), 200f, 320f);
            Assert.False(Shallow(Berth(17400f, 16800f), out var deep), $"{deep}");   // os-carrier-backs-out
            Assert.False(Shallow(Berth(17750f, null), out var docks), $"{docks}");   // os-carrier-docks
        }

        /// <summary>
        /// ⭐ <c>CE-13129</c> (§9g.1) — a route LONGER than the navmesh's corridor (256 polygons) is planned whole: one query comes back partial (📐 a 2.7 km zigzag
        /// river: 1031 m short) and the planner chains its legs to the end. 📐 Štěchovice's river → the reservoir is such a route.
        /// 🔴 Red-proof: one leg only (<c>MaxLegs</c> 1) ⇒ no path.
        /// </summary>
        [Fact]
        public void CE13129_ARouteLongerThanTheNavmeshCorridor_IsPlannedWhole()
        {
            var north = new System.Collections.Generic.List<string>(); var south = new System.Collections.Generic.List<string>();
            for (int i = 0; i <= 20; i++) { float x = i * 100f, y = (i % 2) * 120f; north.Add($"[{x},{y + 40}]"); south.Add($"[{x},{y}]"); }
            south.Reverse();
            string ring = string.Join(",", north) + "," + string.Join(",", south) + "," + north[0];
            var world = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"water\":\"river\",\"level\":3,\"label\":\"river 0\"},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[" + ring + "]]}}]}");
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(world)!;
            uint m = (uint)NavLayerMask.Naval;
            var a = new Vector3(10, 20, 3); var b = new Vector3(1990, 20, 3);
            var one = new NavWaypoint[256];
            int k = nav.PlanPath(a, b, one, m);
            Assert.True(Vector2.Distance(new Vector2(one[k - 1].Position.X, one[k - 1].Position.Y), new Vector2(b.X, b.Y)) > 100f, "one query stops short (the corridor's cap)");
            var path = NavalPlanner.Plan(world, nav, new NavWaypoint[256], new System.Collections.Generic.List<Vector3>(), new System.Collections.Generic.List<NavRouteWaypoint>(), a, b, m, 8f, 20f);
            Assert.NotNull(path);
            var end = path!.Points[^1];
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(b.X, b.Y)) < 3f, $"the path ends at {end}");
            Assert.True(path.Length > 2500f, $"the whole zigzag: {path.Length:0} m");
        }
    
        // ── ⭐ CE-5092 (sparse terrain B1 ②, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1) — the OPEN-WATER route, no navmesh ───────────────
        private const long DeepType = 9128;

        /// <summary>sparse-sea-tiny's shape: a 4 km sea (level 0) 30 m deep, an island (dry, r 250 m) at (0, −300), a 3 m shoal (r 150 m) at (0, 700),
        /// the coast north of y 1700 — a seabed GRID under one sea polygon, and NO navmesh at all.</summary>
        private void OpenSeaWorld()
        {
            var sea = TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","features":[
                 {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"sea","level":0,"label":"sea"},
                  "geometry":{"type":"Polygon","coordinates":[[[-2000,-2000],[2000,-2000],[2000,1700],[-2000,1700],[-2000,-2000]]]}}]}
                """);
            const float cell = 10f; int n = 401; var z = new float[n * n];
            for (int r = 0; r < n; r++)
                for (int c = 0; c < n; c++)
                {
                    float x = -2000 + c * cell, y = -2000 + r * cell;
                    float h = y >= 1700 ? 2f : -30f;
                    float di = MathF.Sqrt(x * x + (y + 300) * (y + 300)), ds = MathF.Sqrt(x * x + (y - 700) * (y - 700));
                    if (di < 250) h = 5f; else if (di < 350) h = MathF.Max(h, -30f * (di - 250) / 100f);
                    if (ds < 150) h = MathF.Max(h, -3f);
                    z[r * n + c] = h;
                }
            var world = new TerrainWorld
            {
                Name = "open-sea", BoundsMin = new Vector2(-2000, -2000), BoundsMax = new Vector2(2000, 2000),
                Height = new TerrainHeightGrid(new Vector2(-2000, -2000), cell, n, n, z), Surfaces = sea.Surfaces,
            };
            _w.SetSingletonManaged(world);
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var t = new Fdp.Interfaces.TkbTemplate("deep ship", DeepType);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 120f, Width = 20f, Height = 15f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 15f, TurnRateDeg = 4f, AccelMps2 = 1f, DraughtM = 11f });
            db.Register(t);
        }

        private static bool NearIslandOrShoal(Vector3 p, float islandR, float shoalR)
            => MathF.Sqrt(p.X * p.X + (p.Y + 300) * (p.Y + 300)) < islandR || MathF.Sqrt(p.X * p.X + (p.Y - 700) * (p.Y - 700)) < shoalR;

        private (NavigationResult Result, Vector3 End, bool EverOverShoal) Sail(Entity boat, Vector3 to, float draught, int maxFrames)
        {
            _w.SetComponent(boat, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = to, IntentId = 21 });
            bool overShoal = false; int frames = 0;
            var world = _w.GetSingletonManaged<TerrainWorld>();
            while (_w.GetComponentRO<NavigationStatus>(boat).Result is not (NavigationResult.Arrived or NavigationResult.FailedUnreachable or NavigationResult.FailedBlocked) && frames++ < maxFrames)
            {
                Tick();
                var at = _w.GetComponentRO<SimTransform>(boat).Position;
                Assert.True(NavalMotionModel.Floats(world, at.X, at.Y, draught), $"frame {frames}: aground at {at}");
                if (NearIslandOrShoal(at, 0f, 150f)) overShoal = true;
            }
            return (_w.GetComponentRO<NavigationStatus>(boat).Result, _w.GetComponentRO<SimTransform>(boat).Position, overShoal);
        }

        /// <summary>
        /// ⭐ <c>CE-5092</c> (D7, R-5077) — a hull deeper than the ships' class (11 m) plans on the OPEN-WATER route only, with no navmesh in the world: south →
        /// north it goes ROUND the island and the 3 m shoal, always afloat, and arrives. 🔴 Red-proof: no open-water fallback ⇒ no plan ⇒ it steers straight
        /// at the point and is stopped at the shoal.
        /// </summary>
        [Fact]
        public void CE5092_ADeepHull_SailsRoundTheIslandAndTheShoal_OnOpenWater_WithNoNavmesh()
        {
            OpenSeaWorld();
            var ship = Boat(new Vector3(0f, -1800f, 0f));
            _w.SetComponent(ship, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)DeepType });
            var (result, end, overShoal) = Sail(ship, new Vector3(0f, 1400f, 0f), 11f, 30 * 600);
            Assert.Equal(NavigationResult.Arrived, result);
            Assert.False(overShoal, "an 11 m hull never crosses the 3 m shoal");
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(0f, 1400f)) <= NavalMotionModel.DefaultArrivalRadiusM + 1f);
        }

        /// <summary>
        /// ⭐⭐ <c>CE-5088</c> (Open-Sea Navigation OS-R8) — two deep hulls ordered through each other: each rounds the other by the ONE open-water detour (the
        /// swimmers', with the vessel table filled once per tick as the kinematics pre-pass does), their centres never closer than a beam, both arrive; and a steady
        /// frame with a detour on allocates nothing. 🔴 Red-proofs: ships left out of <c>VesselBoxes.Fill</c>, or the detour not asked ⇒ they sail through each other.
        /// </summary>
        [Fact]
        public void CE5088_TwoShipsOrderedThroughEachOther_GiveWay_AndBothArrive()
        {
            OpenSeaWorld();
            _w.RegisterComponent<Fdp.Toolkit.Physics.Components.PhysicsCollider>();
            var vessels = new VesselBoxes();
            var system = new NavalMotionSystem { Vessels = vessels };
            var water = TerrainWater.Of(_w.GetSingletonManaged<TerrainWorld>());
            Entity Ship(float x, float toX, float yaw)
            {
                var e = Boat(new Vector3(x, -1500f, 0f));
                _w.SetComponent(e, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)DeepType });
                _w.GetComponentRW<SimTransform>(e).Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yaw);
                _w.AddComponent(e, new Fdp.Toolkit.Physics.Components.PhysicsCollider());
                _w.SetComponent(e, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(toX, -1500f, 0f), IntentId = 21 });
                return e;
            }
            var a = Ship(-1200f, 1200f, 0f);
            var b = Ship(1200f, -1200f, MathF.PI);
            bool Arrived(Entity e) => _w.GetComponentRO<NavigationStatus>(e).Result == NavigationResult.Arrived;
            void Step() { vessels.Fill(_w, water); Tick(system); }
            float closest = float.MaxValue; long allocated = -1;
            for (int i = 0; i < 30 * 600 && !(Arrived(a) && Arrived(b)); i++)
            {
                Step();
                var pa = _w.GetComponentRO<SimTransform>(a).Position; var pb = _w.GetComponentRO<SimTransform>(b).Position;
                float d = Vector2.Distance(new Vector2(pa.X, pa.Y), new Vector2(pb.X, pb.Y));
                closest = MathF.Min(closest, d);
                if (allocated < 0 && d < 500f)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    system.Execute(_w, Dt);
                    allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                }
            }
            Assert.Equal(2, vessels.Count);
            Assert.True(closest >= 20f, $"they came within {closest:0.0} m (beam 20)");
            Assert.True(Arrived(a) && Arrived(b), "both reach their points");
            Assert.Equal(0L, allocated);
        }

        /// <summary>
        /// ⭐ <c>CE-5107</c> (aero's CE-14031) — a deep hull ordered OUTSIDE the open-water grid gets no route (it holds, as before) and a WARNING says so: the goal,
        /// that it is outside, and the grid's extent — ONCE for the order, not every tick. 🔴 Red-proof: <c>Refused</c> returning the empty path without the warning.
        /// </summary>
        [Fact]
        public void CE5107_ARefusedOpenWaterRoute_IsLoggedOnce_WithTheGoalAndTheGridsExtent()
        {
            OpenSeaWorld();
            var ship = Boat(new Vector3(0f, -1800f, 0f));
            _w.SetComponent(ship, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)DeepType });
            var target = new NLog.Targets.MemoryTarget("ce5107") { Layout = "${message}" };
            var old = NLog.LogManager.Configuration;
            var cfg = new NLog.Config.LoggingConfiguration();
            cfg.AddRule(NLog.LogLevel.Warn, NLog.LogLevel.Fatal, target, "*");
            NLog.LogManager.Configuration = cfg;
            try
            {
                _w.SetComponent(ship, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(2600f, 0f, 0f), IntentId = 22 });
                for (int i = 0; i < 30; i++) Tick();
                NLog.LogManager.Flush();
                var lines = target.Logs.Where(l => l.Contains("[NAVAL] no route")).ToList();
                Assert.Single(lines);
                Assert.Contains("to (2600, 0)", lines[0]);
                Assert.Contains("OUTSIDE the grid", lines[0]);
                Assert.Matches(@"the open-water grid is \(-?\d+, -?\d+\)\.\.\(\d+, \d+\)", lines[0]);
                var at = _w.GetComponentRO<SimTransform>(ship).Position;
                Assert.True(Vector2.Distance(new Vector2(at.X, at.Y), new Vector2(0f, -1800f)) < 5f, $"the hull holds: {at}");
            }
            finally { NLog.LogManager.Configuration = old; }
        }

        /// <summary>
        /// ⭐ <c>CE-5092</c> — a small craft whose boats' LAYER gives nothing (the navmesh holds a layer, but nowhere near the boat or its point) falls back to the
        /// open-water route: round the island, and arrives. 🔴 Red-proof: no fallback ⇒ an empty plan ⇒ FailedUnreachable.
        /// </summary>
        [Fact]
        public void CE5092_ASmallCraftWhoseLayerGivesNothing_FallsBackToTheOpenWaterRoute()
        {
            // a boats' layer far away (the Channel world's, 0…400 m) — the open sea's boat at (0, −1800) finds none of it within reach
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Naval }.Build(TerrainWorldParser.Parse(Channel))!;
            OpenSeaWorld();
            _w.SetSingletonManaged<INavmeshProvider>(nav);
            var boat = Boat(new Vector3(0f, -1800f, 0f));
            var (result, end, _) = Sail(boat, new Vector3(0f, 200f, 0f), 0.8f, 30 * 400);
            Assert.Equal(NavigationResult.Arrived, result);
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(0f, 200f)) <= NavalMotionModel.DefaultArrivalRadiusM + 1f);
        }

        /// <summary>
        /// ⭐ <c>CE-5092</c> (found with the carrier, <c>sp-deep-hull-round-the-island</c>) — a LONG, slow-turning hull (342 m, 1.2°/s) starting broadside to its
        /// leg settles onto it and HOLDS it: after the first turn its track crosses the leg's line at most twice and never strays more than a hull's beam ×3.
        /// 🔴 Red-proof: the pursuit's carrot one second ahead (3 m at 3 m/s — far inside the 143 m circle the hull can turn) ⇒ it weaves ±150 m and its bow
        /// grounds on the island's flank.
        /// </summary>
        [Fact]
        public void CE5092_ALongSlowTurningHull_HoldsItsLeg_WithoutWeaving()
        {
            OpenSeaWorld();
            var db = (Fdp.Toolkit.Tkb.TkbDatabase)_w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>();
            var t = new Fdp.Interfaces.TkbTemplate("carrier", 9139);
            t.AddDescriptor(new BodyGeometryDto { ReferencePoint = ReferencePointKind.GroundCentre, Length = 342.3f, Width = 43.3f, Height = 19.5f });
            t.AddDescriptor(new HullParamsDto { MaxSpeedMps = 15.5f, TurnRateDeg = 1.2f, AccelMps2 = 0.15f, DraughtM = 11f });
            db.Register(t);
            var ship = Boat(new Vector3(0f, -1800f, 0f));   // bow EAST, its leg NORTH
            _w.SetComponent(ship, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)9139 });
            _w.SetComponent(ship, new NavigationIntent { Mode = NavigationMode.PathToPoint, FinalDestination = new Vector3(0f, -700f, 0f), IntentId = 31 });
            int crossings = 0; float worst = 0f, lastX = float.NaN;
            for (int f = 0; f < 30 * 600; f++)
            {
                Tick();
                var st = _w.GetComponentRO<NavigationStatus>(ship);
                Assert.NotEqual(NavigationResult.FailedBlocked, st.Result);
                var at = _w.GetComponentRO<SimTransform>(ship).Position;
                if (at.Y > -1500f)   // past the first turn
                {
                    worst = MathF.Max(worst, MathF.Abs(at.X));
                    if (!float.IsNaN(lastX) && MathF.Sign(at.X) != MathF.Sign(lastX) && MathF.Abs(at.X) > 1f) crossings++;
                    if (MathF.Abs(at.X) > 1f) lastX = at.X;
                }
                if (st.Result == NavigationResult.Arrived) break;
            }
            Assert.Equal(NavigationResult.Arrived, _w.GetComponentRO<NavigationStatus>(ship).Result);
            Assert.True(crossings <= 2, $"it crossed its leg {crossings} times — weaving");
            Assert.True(worst < 3f * 43.3f, $"it strayed {worst:0} m off its leg");
        }

        /// <summary>
        /// ⭐ <c>CE-5092</c> (found with <c>nv-carrier-deck</c>) — a DEEP hull ordered to a point that floats it (15 m deep, 300 m from the island's centre) but whose
        /// 50 m cell the grid closes (its shallow samples, the erosion) still gets there: the route's last leg runs straight from the snapped cell to the point.
        /// 🔴 Red-proof: a snapped end refused for deep hulls too ⇒ FailedUnreachable, it never moves.
        /// </summary>
        [Fact]
        public void CE5092_ADeepHull_ReachesAFloatingGoal_TheGridClosesForItsCoarseness()
        {
            OpenSeaWorld();
            var ship = Boat(new Vector3(0f, -1800f, 0f));
            _w.SetComponent(ship, new Fdp.Toolkit.Replication.Components.TkbIdentity { TkbType = (TkbTypeId)DeepType });
            var goal = new Vector3(300f, -300f, 0f);
            Assert.True(NavalMotionModel.Floats(_w.GetSingletonManaged<TerrainWorld>(), goal.X, goal.Y, 11f), "the goal itself floats the hull");
            var (result, end, _) = Sail(ship, goal, 11f, 30 * 600);
            Assert.Equal(NavigationResult.Arrived, result);
            // it stops where its BOW still floats: its last leg points at the island, so the end comes back up to half its length (the bow's room)
            float off = Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(goal.X, goal.Y));
            Assert.True(off <= 0.5f * 120f + NavalMotionModel.DefaultArrivalRadiusM + 1f, $"it stopped {off:0} m from the goal");
        }
}
}
