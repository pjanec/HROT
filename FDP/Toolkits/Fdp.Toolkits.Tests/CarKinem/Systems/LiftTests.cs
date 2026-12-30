using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐ <c>CE-3615</c> (D3) / <c>CE-3616</c> (D4) — 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §7.6a, PLAN §2 stage D. The lift-house template (three
    /// storeys, NO stairs, a shaft at x 8–10 / y 2–4, landing doors at (8, 3)) at the origin on flat 0 m ground, its Lift Car placed in the shaft at (9, 3) facing west — the world
    /// the obstacle bake makes (the car a placed link source).
    /// </summary>
    public class LiftTests
    {
        private static TerrainWorld? s_house;
        private static TerrainWorld House()
            => s_house ??= TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"lift-house","label":"L","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
                """, "lifts", TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));

        private static readonly Vector3 CarAt = new(9f, 3f, 0f);

        private static TerrainWorld WithLift(Entity car = default)
            => TerrainObstacles.With(House(), Array.Empty<TerrainPrism>(), null, null, null, null, null, null, new[] { new TerrainPlacedLadder(CarAt, MathF.PI, 0f, car, Lift: true) });

        private static List<Vector3> Stops()
        {
            var l = new List<Vector3>();
            TrackStops.Of(House(), TrackKind.Vertical, CarAt, MathF.PI, null, l);
            return l;
        }

        private const uint Person = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier;
        private static string Describe(Span<NavWaypoint> w, int n)
        {
            var sb = new System.Text.StringBuilder();
            for (int k = 0; k < n; k++) sb.Append($"({w[k].Position.X:0.0},{w[k].Position.Y:0.0},{w[k].Position.Z:0.0}){w[k].Traversal} ");
            return sb.ToString();
        }

        /// <summary>⭐ <c>CE-16015</c> — the riders' lift table after a same-terrain reload: the car count is unchanged, the cars are new entities.
        /// 🔴 Red-proof: the epoch check dropped ⇒ the table still names the old car.</summary>
        [Fact]
        public void CE16015_TheLiftTable_ForgetsTheOldWorldsCars()
        {
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>(); repo.RegisterComponent<Track>();
            var world = WithLift();
            Entity Add()
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new SimTransform { Position = CarAt, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
                repo.AddComponent(e, new Track { Kind = TrackKind.Vertical, Speed = 1.5f });
                return e;
            }
            var old = Add();
            var table = new Fdp.Toolkit.Navigation.LiftRide.Table();
            table.Refresh(repo, world);
            Assert.Equal(old, Assert.Single(table.Cars).Entity);
            repo.DestroyEntity(old);
            repo.CreateEntity();   // takes the old slot
            var fresh = Add();
            Fdp.Toolkit.Replication.Services.WorldEpoch.Restored(repo);
            table.Refresh(repo, world);
            Assert.Equal(fresh, Assert.Single(table.Cars).Entity);
        }

        /// <summary>
        /// ⭐ D3 ① ② — the placed car bakes a LIFT link between the landings of every pair of its three stops (three links); a person's path from the ground floor to the top floor
        /// takes one; without the permission (an animal's mask) there is no way up — this house has no stairs. 🔴 Red-proof: the lift cars not read by the link builder ⇒ no link, no route.
        /// </summary>
        [Fact]
        public void CE3615_APlacedLift_LinksEveryPairOfItsLandings_APersonsPathUpTakesIt()
        {
            var world = WithLift();
            var stops = Stops();
            Assert.Equal(3, stops.Count);
            var links = LiftLinks.For(world);
            Assert.Equal(3, links.Count);
            Assert.All(links, l => Assert.Equal(NavPolyFlags.Lift, l.Flag));
            Assert.Empty(LadderLinks.For(world));   // a lift is never a ladder
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            Span<NavWaypoint> w = new NavWaypoint[128];
            var from = new Vector3(3f, 3f, stops[0].Z); var to = new Vector3(3f, 3f, stops[2].Z);
            int n = nav.PlanPath(from, to, w, Person);
            Assert.True(n > 2 && MathF.Abs(w[n - 1].Position.Z - stops[2].Z) < 0.3f && MathF.Abs(w[n - 2].Position.Z - stops[2].Z) < 0.3f, "a person has a route to the top floor: " + Describe(w, n));
            bool lift = false; for (int i = 0; i < n; i++) lift |= w[i].Traversal == TraversalKind.Lift;
            Assert.True(lift, "and it takes the lift: " + Describe(w, n));
            int m = nav.PlanPath(from, to, w, (uint)NavLayerMask.Infantry);
            Assert.False(m > 2 && MathF.Abs(w[m - 1].Position.Z - stops[2].Z) < 0.3f && MathF.Abs(w[m - 2].Position.Z - stops[2].Z) < 0.3f, "no lift permission, no stairs: no way up: " + Describe(w, m));
        }

        /// <summary>
        /// ⭐ D4 ① (TR-6) — a man on the ground floor whose path takes the lift RIDES it: he waits at the landing, the car comes and opens, he walks in (ABOARD the car), rides up while
        /// the car moves (carried — never left behind, never below the ground floor), walks out at the top landing and his move ends on the top floor.
        /// 🔴 Red-proof: the Lift kind not a man's crossing ⇒ he never begins it and stays below; Aboard not added on entering ⇒ the car leaves him (he is never carried up).
        /// </summary>
        [Fact]
        public void CE3616_AManWhosePathTakesTheLift_RidesItToTheTopFloor()
        {
            var stops = Stops();
            var world = WithLift();
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            var top = new Vector3(3f, 3f, stops[2].Z);
            using var w = LinkTraversalTests.Walk(world, nav, new Vector3(3f, 3f, stops[0].Z), top, Person);
            var repo = w.Repo;
            repo.RegisterComponent<Track>(); repo.RegisterComponent<TrackState>(); repo.RegisterComponent<TrackCoupling>();
            repo.RegisterComponent<Aboard>(); repo.RegisterComponent<NetworkIdentity>(); repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(); repo.RegisterComponent<DoorState>(); repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.Bus.Register<TrackCallEvent>(); repo.Bus.Register<DoorCommandEvent>();
            var car = repo.CreateEntity();
            repo.AddComponent(car, new SimTransform { Position = CarAt, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            repo.AddComponent(car, new SimVelocity());
            repo.AddComponent(car, new Track { Kind = TrackKind.Vertical, Speed = 1.5f, DoorSeconds = 2f });
            repo.AddComponent(car, new NetworkIdentity { Value = 4242 });
            repo.SetAuthority<SimTransform>(car, true);
            repo.AddComponent(w.Man, new NetworkIdentity { Value = 4243 });
            var tracks = new TrackMotionSystem();
            var carry = new CarrySystem();
            bool aboardSeen = false, rodeUp = false, firedInCabin = false, freeWaiting = false;
            float lowest = float.MaxValue;
            int ridingTicks = 0; float worstVel = 0f;   // ⭐ CE-3929 — while he rides a moving car, his velocity is the car's
            for (int i = 0; i < 90 * 60; i++)
            {
                repo.Tick();
                w.Spatial.Execute(repo, 1f / 60f);
                w.Kin.Execute(repo, 1f / 60f);
                tracks.Execute(repo, 1f / 60f);
                carry.Execute(repo, 1f / 60f);
                repo.Bus.SwapBuffers();
                var p = LinkTraversalTests.At(w);
                lowest = MathF.Min(lowest, p.Z);
                if (repo.HasComponent<Aboard>(w.Man)) { aboardSeen = true; if (p.Z > stops[1].Z) rodeUp = true; }
                if (repo.HasComponent<LinkTraversal>(w.Man))   // ⭐ behaviors' answer ④ — no fire from inside the cabin; at the landing he may
                {
                    var phase = repo.GetComponentRO<LinkTraversal>(w.Man).Phase;
                    if (phase == LiftRide.Ride && LinkTraversals.HandsFree(repo, w.Man)) firedInCabin = true;
                    var carVel = repo.GetComponentRO<SimVelocity>(car).Linear;
                    if (phase == LiftRide.Ride && repo.HasComponent<Aboard>(w.Man) && MathF.Abs(carVel.Z) > 0.5f)
                    {
                        ridingTicks++;
                        worstVel = MathF.Max(worstVel, Vector3.Distance(repo.GetComponentRO<SimVelocity>(w.Man).Linear, carVel));
                    }
                    if (phase == LiftRide.Wait && LinkTraversals.HandsFree(repo, w.Man)) freeWaiting = true;
                }
                if (!repo.HasComponent<LinkTraversal>(w.Man) && MathF.Abs(p.Z - top.Z) < 0.3f && Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(top.X, top.Y)) < 1f) break;
            }
            var end = LinkTraversalTests.At(w);
            Assert.True(aboardSeen, "he got into the car (Aboard)");
            Assert.True(rodeUp, "and rode it up, carried");
            Assert.True(MathF.Abs(end.Z - top.Z) < 0.3f && Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(top.X, top.Y)) < 1f, $"he ends on the top floor, not {end}");
            Assert.True(lowest > stops[0].Z - 0.3f, $"never below the ground floor (lowest {lowest:0.00})");
            Assert.False(repo.HasComponent<Aboard>(w.Man), "out of the car at the end");
            Assert.False(firedInCabin, "his hands are never free inside the cabin (④)");
            Assert.True(freeWaiting, "waiting at the landing, they are");
            // ⭐ CE-3929 (unreal-ig: "almost teleported … nothing smooth") — the IG dead-reckons by his velocity: riding, it is the car's, never his last walk's
            Assert.True(ridingTicks > 30, $"he rode a moving car ({ridingTicks} ticks) — else this proves nothing");
            Assert.True(worstVel < 0.1f, $"riding, his velocity is the car's: off by up to {worstVel:0.00} m/s");
        }

        /// <summary>
        /// ⭐ behaviors' answer ② (LT-5 for a lift) — a NEW ORDER while he WAITS at the landing ends the ride at once, unsuccessful: he has not boarded, so he stays on the landing and
        /// the order plans from there. The car's doors open slowly, so he is still waiting when the order comes. 🔴 Red-proof: no check in the Wait phase ⇒ he keeps waiting for the car.
        /// </summary>
        [Fact]
        public void CE3616_ANewOrderWhileHeWaits_EndsTheRide_HeStaysOnTheLanding()
        {
            var stops = Stops();
            var world = WithLift();
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            var top = new Vector3(3f, 3f, stops[2].Z);
            using var w = LinkTraversalTests.Walk(world, nav, new Vector3(3f, 3f, stops[0].Z), top, Person);
            var repo = w.Repo;
            repo.RegisterComponent<Track>(); repo.RegisterComponent<TrackState>(); repo.RegisterComponent<TrackCoupling>();
            repo.RegisterComponent<Aboard>(); repo.RegisterComponent<NetworkIdentity>(); repo.RegisterComponent<FramedBuilding>();
            repo.RegisterComponent<Fdp.Toolkit.Behavior.Components.IsEmbarkedTag>(); repo.RegisterComponent<DoorState>(); repo.RegisterManagedComponent<TerrainObjectKey>();
            repo.Bus.Register<TrackCallEvent>(); repo.Bus.Register<DoorCommandEvent>();
            var car = repo.CreateEntity();
            repo.AddComponent(car, new SimTransform { Position = CarAt, Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI) });
            repo.AddComponent(car, new SimVelocity());
            repo.AddComponent(car, new Track { Kind = TrackKind.Vertical, Speed = 1.5f, DoorSeconds = 10f });   // its doors open slowly: he waits at the landing
            repo.AddComponent(car, new NetworkIdentity { Value = 4242 });
            repo.SetAuthority<SimTransform>(car, true);
            repo.AddComponent(w.Man, new NetworkIdentity { Value = 4243 });
            var tracks = new TrackMotionSystem();
            var carry = new CarrySystem();
            void Step() { repo.Tick(); w.Spatial.Execute(repo, 1f / 60f); w.Kin.Execute(repo, 1f / 60f); tracks.Execute(repo, 1f / 60f); carry.Execute(repo, 1f / 60f); repo.Bus.SwapBuffers(); }
            int i = 0;
            for (; i < 60 * 60; i++)
            {
                Step();
                if (repo.HasComponent<LinkTraversal>(w.Man) && repo.GetComponentRO<LinkTraversal>(w.Man).Phase == LiftRide.Wait
                    && repo.GetComponentRO<LinkTraversal>(w.Man).Elapsed > 1f) break;
            }
            Assert.True(i < 60 * 60, "he waits at the landing for the car");
            var landing = LinkTraversalTests.At(w);
            ref var n = ref repo.GetComponentRW<NavState>(w.Man);
            n.TrajectoryId = -1;   // the new order: stop here (a new move works the same — any other path)
            for (int k = 0; k < 30; k++) Step();
            Assert.False(repo.HasComponent<LinkTraversal>(w.Man), "the wait ended at once");
            Assert.False(repo.HasComponent<Aboard>(w.Man), "never boarded");
            var end = LinkTraversalTests.At(w);
            Assert.True(MathF.Abs(end.Z - landing.Z) < 0.3f && Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(landing.X, landing.Y)) < 1f, $"he stays on the landing, not {end}");
        }
    
        /// <summary>
        /// ⭐ D3 — the ROUTE (the planner the brain's move goes through, not the bare navmesh path) keeps BOTH landings of the lift and its Lift mark on the FOOT: the two stand one over
        /// the other. 📐 Measured live (mb-lift-ride): the route's point merge took them for one point — the top replaced the foot, the mark moved 6 m up and the man never rode.
        /// 🔴 Red-proof: merge by x, y alone (RoadGraphRouter.Append) ⇒ one landing, the mark on the top one.
        /// </summary>
        [Fact]
        public void CE3615_TheRoute_KeepsBothLandings_TheLiftMarkOnTheFoot()
        {
            var stops = Stops();
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(WithLift())!;
            var planner = new RoutePlanner();
            var q = new RouteQuery(new Vector3(3f, 3f, stops[0].Z), new Vector3(2f, 4.5f, stops[2].Z), RoadUse.Unspecified, NavigationBackend.Navmesh, Person);
            Assert.NotNull(planner.Plan(in q, default, nav, null, out _));
            var pts = planner.Points; var kinds = planner.TraversalsOrNull();
            Assert.NotNull(kinds);
            int mark = -1;
            for (int i = 0; i < pts.Count; i++) if (kinds![i] == (byte)TraversalKind.Lift) mark = i;
            Assert.True(mark >= 0 && mark + 1 < pts.Count, "the route carries a Lift mark");
            var foot = TrackStops.Landing(stops[0], MathF.PI); var head = TrackStops.Landing(stops[2], MathF.PI);
            Assert.True(Vector3.Distance(pts[mark], foot) < 0.5f, $"the mark is on the FOOT landing {foot}, not {pts[mark]}");
            Assert.True(Vector3.Distance(pts[mark + 1], head) < 0.5f, $"and the next point is the top landing {head}, not {pts[mark + 1]}");
        }
    }
}
