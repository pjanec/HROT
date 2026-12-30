using System;
using System.IO;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace CarKinem.Tests.Systems
{
    /// <summary>
    /// ⭐ <c>CE-3721</c> (📄 docs/designs/motion-models/DESIGN_Link_Traversal.md §4a LT-12 A, §5) — TEMPLATE LADDERS: <c>assets/buildings/ladder-house</c> (8 × 6 m, two
    /// storeys of 3 m, a flat roof at 6 m reached ONLY by a ladder on its east wall at (8, 3)) at the origin on flat 0 m ground.
    /// </summary>
    public class LadderTests
    {
        private static TerrainWorld? s_world;
        private static INavmeshProvider? s_nav;
        private static (TerrainWorld, INavmeshProvider) House()
        {
            if (s_world == null)
            {
                s_world = TerrainWorldParser.Parse("""
                    {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
                     {"type":"Feature","properties":{"kind":"building","template":"ladder-house","label":"L","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
                    """, "ladders", TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));
                s_nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(s_world)!;
            }
            return (s_world, s_nav!);
        }

        private const float Roof = 6f;
        private static readonly Vector3 Ground = new(14f, 3f, 0f);     // east of the house, on the ground
        private static readonly Vector3 OnRoof = new(4f, 3f, Roof);    // the roof's middle
        private static string Describe(Span<NavWaypoint> w, int n)
        {
            var sb = new System.Text.StringBuilder();
            for (int k = 0; k < n; k++) sb.Append($"({w[k].Position.X:0.0},{w[k].Position.Y:0.0},{w[k].Position.Z:0.0}){w[k].Traversal} ");
            return sb.ToString();
        }

        /// <summary>A path really ON the roof: its last two points on the roof (the provider appends the asked end to a PARTIAL path, so the end alone proves nothing).</summary>
        private static bool ReachesRoof(Span<NavWaypoint> w, int n) => n > 2 && MathF.Abs(w[n - 1].Position.Z - Roof) < 0.3f && MathF.Abs(w[n - 2].Position.Z - Roof) < 0.3f;

        private const uint Person = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier;

        /// <summary>
        /// ⭐ ① — the template's ladder bakes ONE link: its foot 0.6 m out in front of the east wall on the ground, its top 0.6 m in on the roof. 🔴 Red-proof: the
        /// <c>ladders</c> rows not read ⇒ no link.
        /// </summary>
        [Fact]
        public void CE3721_ATemplatesLadder_BakesOneLink_FromTheGroundInFrontToTheRoof()
        {
            var (world, _) = House();
            var links = LadderLinks.For(world);
            var l = Assert.Single(links);
            Assert.Equal(NavPolyFlags.Ladder, l.Flag);
            Assert.Equal(8.6f, l.X0, 2); Assert.Equal(3f, l.Z0, 2); Assert.Equal(0f, l.Y0, 2);     // the foot (Recast: Y up, Z north)
            Assert.Equal(7.4f, l.X1, 2); Assert.Equal(3f, l.Z1, 2); Assert.Equal(Roof, l.Y1, 1);   // the top, on the roof
        }

        /// <summary>
        /// ⭐ ② ④ — a PERSON's path from the ground to the roof (no stair goes there) takes the ladder; the same path for an animal (the infantry layer, jumper or not) or a
        /// vehicle has none; a person carries the ladder permission by default, an animal does not. 🔴 Red-proof: ladder links not closed to other filters ⇒ the animal routes.
        /// </summary>
        [Fact]
        public void CE3721_APersonsPathToTheRoof_TakesTheLadder_AnAnimalsAndAVehiclesNever()
        {
            var (_, nav) = House();
            Span<NavWaypoint> w = new NavWaypoint[128];
            int n = nav.PlanPath(Ground, OnRoof, w, Person);
            Assert.True(ReachesRoof(w, n), "a person has a route onto the roof: " + Describe(w, n));
            bool ladder = false; for (int i = 0; i < n; i++) ladder |= w[i].Traversal == TraversalKind.Ladder;
            Assert.True(ladder, "and it crosses the ladder");
            foreach (uint mask in new[] { (uint)NavLayerMask.Infantry, (uint)NavLayerMask.Infantry | NavLayerSelection.JumpModifier, (uint)NavLayerMask.Vehicle })
            {
                int m = nav.PlanPath(Ground, OnRoof, w, mask);
                Assert.False(ReachesRoof(w, m), $"mask {mask:X}: no route onto the roof without the ladder permission: " + Describe(w, m));
                for (int k = 0; k < m; k++) Assert.NotEqual(TraversalKind.Ladder, w[k].Traversal);
            }
            Assert.Equal(NavPolyFlags.Ladder | NavPolyFlags.Lift, NavLayerSelection.LinkFlagsOf(Person));   // ⭐ CE-3615 — a person opens the lifts too

            // ⭐ the permission is GIVEN by the one mask builder: a person's move carries it whatever it asks for; an animal's and a vehicle's never
            using var repo = new EntityRepository();
            repo.RegisterComponent<VehicleParams>();
            foreach (var (cls, has) in new[] { (VehicleClass.Pedestrian, true), (VehicleClass.Quadruped, false), (VehicleClass.PersonalCar, false) })
            {
                var e = repo.CreateEntity();
                repo.AddComponent(e, new VehicleParams { Class = cls });
                uint given = (uint)NavLayerSelection.For(repo, e, (uint)NavLayerMask.Infantry);
                Assert.True(((given & NavLayerSelection.LadderModifier) != 0) == has, $"{cls}: the ladder permission {(has ? "given" : "never")} ({given:X})");
            }
            // ⭐ CE-3730 — and a person known only by his TYPE's locomotion (no VehicleParams: the node that builds his path request on a split cluster) is given it too
            repo.RegisterComponent<Fdp.Toolkit.Motion.Locomotion>();
            var walker = repo.CreateEntity();
            repo.AddComponent(walker, new Fdp.Toolkit.Motion.Locomotion { Class = Fdp.Toolkit.Tkb.Domain.LocomotionClass.Pedestrian });
            Assert.NotEqual(0u, (uint)NavLayerSelection.For(repo, walker, (uint)NavLayerMask.Infantry) & NavLayerSelection.LadderModifier);
        }

        /// <summary>
        /// ⭐ ③ ⑤ — he climbs it: UPRIGHT, facing the rungs (west), his hands busy (his carried weapons hold — <see cref="LinkTraversals.HandsFree"/> false) while on
        /// it, and arrives on the roof; and down again. 🔴 Red-proof: the ladder's posture crouched ⇒ the upright check fails; the ladder kind never begun ⇒ he stays below.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3721_AManClimbsTheLadder_UprightFacingTheRungs_HandsBusy(bool up)
        {
            var (world, nav) = House();
            using var w = LinkTraversalTests.Walk(world, nav, up ? Ground : OnRoof, up ? OnRoof : Ground, Person);
            bool on = false; bool arrived = false;
            for (int i = 0; i < 40 * 60 && !arrived; i++)
            {
                LinkTraversalTests.Tick(w);
                if (w.Repo.HasComponent<LinkTraversal>(w.Man) && w.Repo.GetComponent<LinkTraversal>(w.Man).Phase == 1)
                {
                    on = true;
                    Assert.Equal(TraversalKind.Ladder, w.Repo.GetComponent<LinkTraversal>(w.Man).Kind);
                    Assert.Equal(Fdp.Toolkit.Tkb.Domain.StanceId.Standing, w.Repo.GetComponent<Hrot.MuscleCharacter.Animation.Components.StanceStatus>(w.Man).CurrentStance);
                    Assert.False(LinkTraversals.HandsFree(w.Repo, w.Man), "hands on the rungs");
                    var fwd = Vector3.Transform(Vector3.UnitX, (Quaternion)w.Repo.GetComponent<SimTransform>(w.Man).Rotation);
                    Assert.True(fwd.X < -0.9f, $"facing the rungs (west), not {fwd}");
                }
                var p = LinkTraversalTests.At(w);
                arrived = !w.Repo.HasComponent<LinkTraversal>(w.Man) && (up ? p.Z > Roof - 0.2f : p.Z < 0.2f && p.X > 8.5f);   // off the ladder
            }
            Assert.True(on, "he never got onto the ladder");
            Assert.True(arrived, $"he never got {(up ? "onto the roof" : "down")}: {LinkTraversalTests.At(w)}");
            Assert.True(LinkTraversals.HandsFree(w.Repo, w.Man));
            if (!up) return;
            for (int i = 0; i < 10 * 60; i++) LinkTraversalTests.Tick(w);                                         // and he walks on to the roof's middle, ON the roof
            var end = LinkTraversalTests.At(w);
            Assert.True(MathF.Abs(end.Z - Roof) < 0.3f, $"he stays up on the roof, not {end}");
            Assert.True(Vector2.Distance(new Vector2(end.X, end.Y), new Vector2(OnRoof.X, OnRoof.Y)) < 1f, $"and walks on to its middle, not {end}");
        }
    
        // ── ⭐ CE-3723 — PLACED ladders (LT-12 B): a ladder ENTITY leaning on house-2f's east wall (10 × 8 m, roof 6 m, no stair to the roof) ─────────────────────────

        private static TerrainWorld? s_plain;
        private static TerrainWorld Plain()
            => s_plain ??= TerrainWorldParser.Parse("""
                {"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-60,-60,60,60],"groundZ":0},"features":[
                 {"type":"Feature","properties":{"kind":"building","template":"house-2f","label":"H","rotation":0},"geometry":{"type":"Point","coordinates":[0,0]}}]}
                """, "placed", TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range")));

        /// <summary>The house with one placed ladder on its east wall's middle (10, 4), the climber facing west, reaching <paramref name="reach"/> m — the world the obstacle bake would make (<see cref="TerrainObstacles.With(TerrainWorld, System.Collections.Generic.IReadOnlyList{TerrainPrism}, BuildingDamageTable?, CraterTable?, FelledTrees?, MinefieldSet?, System.Collections.Generic.IReadOnlyList{TerrainWalkable}?, CollapsedSolids?, System.Collections.Generic.IReadOnlyList{TerrainPlacedLadder}?)"/>).</summary>
        private static TerrainWorld WithLadder(float reach, Entity entity = default)
            => TerrainObstacles.With(Plain(), Array.Empty<TerrainPrism>(), null, null, null, null, null, null, new[] { new TerrainPlacedLadder(new Vector3(10f, 4f, 0f), MathF.PI, reach, entity) });

        private static readonly Vector3 East = new(15f, 4f, 0f), HouseRoof = new(5f, 4f, 6f);

        /// <summary>
        /// ⭐ <c>CE-3723</c> ① ③ — a placed ladder's link: its foot 0.6 m out on the ground, its top FOUND 0.6 m in on the roof (6 m, within its 7 m reach); a person's path from the ground to the roof climbs it;
        /// the same ladder reaching 3 m finds nothing within reach — no link; and the house with no ladder has no way up. 🔴 Red-proof: placed ladders not read by the link builder ⇒ no link; the reach not checked ⇒ the short ladder links.
        /// </summary>
        [Fact]
        public void CE3723_APlacedLadder_LinksTheGroundToTheRoof_ItsTopFound_AShortOneReachesNothing()
        {
            var w = WithLadder(7f);
            var link = Assert.Single(LadderLinks.For(w));
            Assert.Equal(10.6f, link.X0, 2); Assert.Equal(0f, link.Y0, 1); Assert.Equal(4f, link.Z0, 2);   // the foot (Recast: Y up, Z north)
            Assert.Equal(9.4f, link.X1, 2); Assert.Equal(6f, link.Y1, 1); Assert.Equal(4f, link.Z1, 2);    // the top, on the roof — found
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w)!;
            Span<NavWaypoint> wp = new NavWaypoint[128];
            int n = nav.PlanPath(East, HouseRoof, wp, Person);
            Assert.True(ReachesRoof6(wp, n), "a person climbs the placed ladder onto the roof: " + Describe(wp, n));
            bool ladder = false; for (int k = 0; k < n; k++) ladder |= wp[k].Traversal == TraversalKind.Ladder;
            Assert.True(ladder, Describe(wp, n));

            Assert.Empty(LadderLinks.For(WithLadder(3f)));                                                   // a wall too tall for it
            Assert.Empty(LadderLinks.For(WithLadder(5.8f)));                                                 // 0.2 m short of the eave: within a step of it, still out of reach
            var bare = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(Plain())!;
            int m = bare.PlanPath(East, HouseRoof, wp, Person);
            Assert.False(ReachesRoof6(wp, m), "no ladder, no way up: " + Describe(wp, m));
        }

        private static bool ReachesRoof6(Span<NavWaypoint> w, int n) => n > 2 && MathF.Abs(w[n - 1].Position.Z - 6f) < 0.3f && MathF.Abs(w[n - 2].Position.Z - 6f) < 0.3f;

        /// <summary>
        /// ⭐ <c>CE-3723</c> ② — the ladder is TAKEN AWAY before its rebake lands (its entity gone, the committed world still holding it): a man at its foot does NOT climb (he waits; the watchdog re-plans on the rebaked
        /// world). While it stands, he climbs. 🔴 Red-proof: the walker not asking whether its ladder still stands ⇒ he climbs air.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void CE3723_ALadderTakenAway_IsNotClimbed_OneStandingIs(bool stands)
        {
            var w0 = WithLadder(7f);
            var nav = new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w0)!;
            using var w = LinkTraversalTests.Walk(w0, nav, East, HouseRoof, Person);
            var ladderEntity = w.Repo.CreateEntity();
            w.Repo.SetSingletonManaged(WithLadder(7f, ladderEntity));                                         // the committed world names the ladder's entity
            if (!stands) w.Repo.DestroyEntity(ladderEntity);
            bool climbed = false;
            for (int i = 0; i < 25 * 60; i++)
            {
                LinkTraversalTests.Tick(w);
                climbed |= w.Repo.HasComponent<LinkTraversal>(w.Man);
            }
            Assert.Equal(stands, climbed);
            if (stands) Assert.True(LinkTraversalTests.At(w).Z > 5.7f, $"he is up on the roof: {LinkTraversalTests.At(w)}");
            else Assert.True(LinkTraversalTests.At(w).Z < 0.3f, $"he stays on the ground: {LinkTraversalTests.At(w)}");
        }
    
        /// <summary>
        /// ⭐⭐⭐ <c>CE-16031</c> (📄 docs/designs/naval/DESIGN_Piracy_And_Ship_Defence.md §5.6 — route ①, the user's) — DOES A LADDER BAKE INTO A MOVING FRAME'S OWN
        /// MESH? The piracy question: a ship carries her interior as a <see cref="FramedBuilding"/>, so a ladder authored into THAT building should bake into the
        /// frame's own navmesh and be CARRIED with her — unlike a world-placed ladder beside her hull, which cannot form a link at any offset (§5.5).
        /// 📐 Measures the chain: <see cref="FramePieces.NavWorld"/> (the template on a scratch world) → <see cref="LadderLinks.For"/>, the same call the world bake
        /// makes (<c>RecastNavmeshFactory</c>). 🔴 Red-proof: ask for a template with no ladder (<c>house-2f</c>) ⇒ no ladder link.
        /// </summary>
        [Fact]
        public void CE16031_ALaddersLink_BakesIntoAMovingFramesOwnMesh()
        {
            var assets = TerrainAssets.ForFolder(Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "bt-range"));

            var pieces = FramePieces.Of(assets, "ladder-house");
            var links  = LadderLinks.For(pieces.NavWorld);

            Assert.True(links.Count >= 1,
                $"a ladder authored into a FRAME's template must bake a ladder link into the frame's own world; got {links.Count}");

            var l = links[0];
            // ⭐ the geometry, PINNED (Y is up in a Link, as CE3721 above asserts): ladder-house's ladder runs from the
            //   scratch GROUND at the frame's own base to its ROOF at 6 m. ⚠ This is what decides the SHIP case: the foot
            //   stands on the frame's BASE PLANE, so a ship whose inner building STARTS at her deck has nothing below the
            //   deck for a ladder's foot — the inner building must reach DOWN TO THE WATERLINE for a boarding ladder.
            // ⭐ THE CAPABILITY — the TOP lands on the template's own roof, exactly where the WORLD bake puts it (CE3721 above
            //   asserts the same 7.4 / 6.0 / 3.0 for the same ladder). ⇒ a ladder authored into a ship's inner building
            //   gives a real, carried ladder link in her own mesh.
            Assert.Equal(7.4f, l.X1, 2); Assert.Equal(3f, l.Z1, 2); Assert.Equal(6f, l.Y1, 1);

            // ⛔⛔ THE CONSTRAINT, and it decides how a ship's inner building must be AUTHORED — measured 2026-12-27.
            //   The foot binds to the SCRATCH WORLD'S GROUND, which Expand() sets at -GroundDepth so the template's own
            //   floors are the only walkable surfaces (FramedBuildings.Expand: "groundZ": -GroundDepth). It is NOT the
            //   frame's base plane. ⇒ a ladder's foot has NOTHING TO STAND ON unless the TEMPLATE provides a floor there.
            //   📌 For piracy (DESIGN_Piracy_And_Ship_Defence §5.6 route ①): damen-lsv-deck is frameZ 3.7, ONE storey,
            //   roof "none" — it begins AT the deck, so a boarding ladder down her side would foot at -50. The inner
            //   building must reach DOWN TO THE WATERLINE for a boarding ladder to have a foot.
            Assert.True(l.Y0 < -10f,
                $"the foot binds to the scratch ground, not the frame's base — foot z {l.Y0:0.00} (expected ≈ -GroundDepth)");
            Assert.True(MathF.Abs(l.Y1 - l.Y0) >= LadderLinks.MinRiseM,
                $"the baked link must rise at least MinRiseM ({LadderLinks.MinRiseM} m) — foot z {l.Y0:0.00}, top z {l.Y1:0.00}");

            // ⭐ the control: a frame template with NO ladder bakes none (so the row above is about the ladder, not about frames)
            Assert.Empty(LadderLinks.For(FramePieces.Of(assets, "house-2f").NavWorld));
        }

    }
}
