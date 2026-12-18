using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using CarKinem.Core;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-13010</c> (MF-1 B-3, D-4; R-4405; 📄 docs/designs/modern-front/DESIGN_Fighting_Position.md) — the fighting position's own suite: the earthwork IS the position
    /// (<see cref="FightingPositions.Of"/>, FP-1/FP-2), the brain finds a FREE one through the cover database (FP-5), and the muscle tells a man he is in one (FP-3/FP-4).
    /// </summary>
    public class FightingPositionTests
    {
        private static TerrainWorld FlatBase()
        {
            int n = 201;
            return new TerrainWorld { Name = "flat", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Height = new TerrainHeightGrid(new Vector2(-100f), 1f, n, n, new float[n * n]) };
        }

        private static System.Text.Json.Nodes.JsonObject[] Earthwork(string key, string mode, uint order, Vector2 at, float heading, params Vector2[] line)
            => FeatureExpander.OfKind(TerrainFeature.Ground, key, mode, heading, 0f, order, at, line, FlatBase(), new TerrainAssets(), Array.Empty<string?>()).ToArray();   // ⭐ CE-13036 — ALL the parts (a V's boards too)

        private static System.Text.Json.Nodes.JsonArray Feats(params System.Text.Json.Nodes.JsonObject[][] groups)
            => new(groups.SelectMany(g => g).Select(o => (System.Text.Json.Nodes.JsonNode?)o).ToArray());

        /// <summary>A flat world with a foxhole at (0, −40) facing east, a 1 m ditch along y = 0 and an anti-tank ditch along y = 30.</summary>
        private static TerrainWorld Works()
        {
            var doc = new System.Text.Json.Nodes.JsonObject
            {
                ["type"] = "FeatureCollection",
                ["features"] = Feats(
                    Earthwork("d", "ditch", 1, Vector2.Zero, 0f, new Vector2(-10f, 0f), new Vector2(10f, 0f)),
                    Earthwork("a", "at-ditch", 2, Vector2.Zero, 0f, new Vector2(-20f, 30f), new Vector2(20f, 30f)),
                    Earthwork("f", "foxhole", 3, new Vector2(0f, -40f), 90f)),
            };
            return TerrainWorldMerge.Merge(FlatBase(), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>
        /// FP-1 / FP-2 — a foxhole is a pair of positions at its centre, facing each long side; a 1 m ditch is a trench with a bay every 2.5 m facing each bank; an anti-tank
        /// ditch (2 m) is no position (too deep to fire out of). 🔴 Red-proof: no depth ceiling ⇒ the anti-tank ditch gives positions.
        /// </summary>
        [Fact]
        public void TheEarthworkIsThePosition_AFoxholeAPair_ATrenchABayEvery25m_NotAnAntiTankDitch()
        {
            var list = new List<FightingPosition>();
            FightingPositions.Of(Works(), list);
            var fox = list.Where(p => p.Kind == FightingPositionKind.Foxhole).ToList();
            Assert.Equal(2, fox.Count);
            Assert.All(fox, p => Assert.True(Vector2.Distance(new Vector2(p.At.X, p.At.Y), new Vector2(0f, -40f)) < 0.2f));
            Assert.Equal(-1.5f, fox[0].At.Z, 1);                                                        // on its BOARDS, 1.5 m down (CE-13036)
            Assert.True(Vector2.Dot(fox[0].LipFacing, fox[1].LipFacing) < -0.99f);                     // facing opposite lips
            var trench = list.Where(p => p.Kind == FightingPositionKind.Trench).ToList();
            Assert.Equal(2 * 8, trench.Count);                                                          // 20 m (+ squared ends) / 2.5 m, a pair per bay
            Assert.All(trench, p => Assert.InRange(p.At.Y, -0.2f, 0.2f));                               // on the 1 m ditch's floor, never the anti-tank ditch's
            Assert.All(trench, p => Assert.Equal(1.5f, p.Depth, 2));
        }

        /// <summary>FP-5 — the cover database serves them as <see cref="CoverKind.FightingPosition"/> points (the brain's EQS source), beside the ditch's plain cover points,
        /// which stay. 🔴 Red-proof: no <c>AddFightingPositions</c> ⇒ none of that kind.</summary>
        [Fact]
        public void TheCoverDatabase_ServesThemAsFightingPositionPoints_PlainCoverStays()
        {
            var cover = TerrainCoverProvider.Build(Works());
            Span<CoverPoint> buf = stackalloc CoverPoint[256];
            int holes = cover.GetCoverPointsInRadius(new Vector2(0f, -40f), 3f, buf, CoverKind.FightingPosition);
            Assert.Equal(2, holes);
            Assert.Equal(2, buf[0].StanceHeight);                                                         // the boards are 1.5 m down (CE-13036): standing cover
            Assert.True(cover.GetCoverPointsInRadius(new Vector2(0f, 30f), 3f, buf, CoverKind.Cover) > 0);   // the anti-tank ditch keeps its plain cover (a V's cover IS its fighting positions)
        }

        private static (EntityRepository Repo, Entity Man) ManOn(TerrainWorld world, Vector2 at, float yaw)
        {
            var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.RegisterComponent<VehicleParams>();
            repo.RegisterComponent<FightingPositionOccupant>();
            repo.RegisterManagedComponent<TerrainWorld>();
            repo.SetSingletonManaged(world);
            repo.SetSingletonUnmanaged(new GlobalTime { DeltaTime = 1f / 60f, TimeScale = 1f });
            var man = repo.CreateEntity();
            repo.AddComponent(man, new SimTransform { Position = new Vector3(at, FightingPositions.BoardZ(world, at)), Rotation = SimMath.FromYaw(yaw) });
            repo.AddComponent(man, VehiclePresets.GetPreset(VehicleClass.Pedestrian));
            return (repo, man);
        }

        /// <summary>
        /// FP-3 / FP-4 — a man on the foxhole's floor is told he is in it (its point, the lip he faces — the one nearest his own facing — its depth, its kind); climbing out removes
        /// it; a man on the open ground next to it never gets it. 🔴 Red-proof: no depth test in <c>TryStandingIn</c> ⇒ the man on the rim is "in" it.
        /// </summary>
        [Fact]
        public void AManOnTheFloorIsInIt_FacingTheNearerLip_OutOfItWhenHeClimbsOut()
        {
            var world = Works();
            var sys = new FightingPositionOccupancySystem();
            var fox = new List<FightingPosition>(); FightingPositions.Of(world, fox);
            var lip = fox.First(p => p.Kind == FightingPositionKind.Foxhole).LipFacing;
            var (repo, man) = ManOn(world, new Vector2(0.2f, -40f), MathF.Atan2(lip.Y, lip.X) + 0.3f);
            sys.Execute(repo, 1f / 60f);
            Assert.True(repo.HasComponent<FightingPositionOccupant>(man));
            var o = repo.GetComponentRO<FightingPositionOccupant>(man);
            Assert.Equal(FightingPositionKind.Foxhole, o.Kind);
            Assert.Equal(1.5f, o.Depth, 2);
            Assert.True(Vector2.Dot(o.LipFacing, lip) > 0.99f, "the lip he faces, not the one behind him");
            // he climbs out onto the open ground beside it
            repo.SetComponent(man, new SimTransform { Position = new Vector3(0f, -36f, world.GroundHeightAt(0f, -36f)), Rotation = SimMath.FromYaw(0f) });
            sys.Execute(repo, 1f / 60f);
            Assert.False(repo.HasComponent<FightingPositionOccupant>(man));
            // standing on the rim over the point (ground level, not its floor) is not "in" it
            repo.SetComponent(man, new SimTransform { Position = new Vector3(0f, -40f, 0f), Rotation = SimMath.FromYaw(0f) });
            sys.Execute(repo, 1f / 60f);
            Assert.False(repo.HasComponent<FightingPositionOccupant>(man));
            repo.Dispose();
        }

        /// <summary>A flat world with a zig-zag 1 m trench (2 m wide) from (−30, 0) via (−15, 10), (0, 0), (15, 10) to (30, 0), and an anti-tank ditch along y = −30.</summary>
        private static TerrainWorld ZigZag()
        {
            var doc = new System.Text.Json.Nodes.JsonObject
            {
                ["type"] = "FeatureCollection",
                ["features"] = Feats(
                    Earthwork("z", "ditch", 1, Vector2.Zero, 0f, new Vector2(-30f, 0f), new Vector2(-15f, 10f), new Vector2(0f, 0f), new Vector2(15f, 10f), new Vector2(30f, 0f)),
                    Earthwork("a", "at-ditch", 2, Vector2.Zero, 0f, new Vector2(-30f, -30f), new Vector2(30f, -30f))),
            };
            return TerrainWorldMerge.Merge(FlatBase(), TerrainWorldParser.Parse(doc.ToJsonString(), "overlay"));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13016</c> (DESIGN_Terrain_Height §10.2 TR-1…TR-3; R-4406) — a man ordered from one end of a zig-zag trench to the other KEEPS TO IT: the trench floor is
        /// <c>TrenchArea</c> (the one rule, <see cref="FightingPositions.IsTrench"/>), cheaper ground for infantry, so the route follows the bays instead of the straight line
        /// through the open between them. The anti-tank ditch stays a plain crater; a vehicle never enters either. 🔴 Red-proof: drop the trench factor in
        /// <c>DoorAwareQueryFilter.GetCost</c> ⇒ the route cuts across the open (passes within 3 m of (−15, 0) and (15, 0)).
        /// </summary>
        [Fact]
        public void CE13016_AManKeepsToTheTrench_NotTheStraightLineThroughTheOpen()
        {
            var world = ZigZag();
            Assert.True(world.GroundShapes.Any(FightingPositions.IsTrench), "the 1 m ditch is a trench");
            Assert.Contains(world.GroundShapes, s => s.Obstacle && !FightingPositions.IsTrench(s));   // the anti-tank ditch is not
            var nav = (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            Assert.True(nav.TrenchPolyCount(Fdp.Toolkit.Navigation.NavLayerMask.Infantry) > 0, "the trench floor is baked as TrenchArea");
            Assert.True(Fdp.Toolkit.Navigation.Recast.NavDoorways.IsCrater(Fdp.Toolkit.Navigation.Recast.NavDoorways.TrenchArea), "a trench is still a crater to a vehicle");

            Span<Fdp.Toolkit.Navigation.NavWaypoint> w = new Fdp.Toolkit.Navigation.NavWaypoint[256];
            var from = new Vector3(-29f, 0.5f, -1f); var to = new Vector3(29f, 0.5f, -1f);
            int n = nav.PlanPath(from, to, w, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(n > 1, "a route exists");
            var open = new[] { new Vector2(-15f, 0f), new Vector2(15f, 0f) };
            for (int i = 0; i + 1 < n; i++)
                for (int s = 0; s <= 10; s++)   // the legs between waypoints, sampled — a straight leg through the open passes the point between two corners
                {
                    var p = Vector3.Lerp(w[i].Position, w[i + 1].Position, s / 10f);
                    foreach (var o in open)
                        Assert.True(Vector2.Distance(new Vector2(p.X, p.Y), o) > 3f, $"the route keeps to the trench: ({p.X:0.0}, {p.Y:0.0}) is within 3 m of the open point {o}");
                }
        }


    
        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (VT-9) — the fighting positions of a V: a trench a bay every 2.5 m along its line facing each bank, a foxhole a pair at its middle, EVERY ONE standing ON THE BOARDS (1.5 m down, depth 1.5 — inside 0.9–1.8 although the V is
        /// 4 m deep, which alone would give none). 🔴 Red-proof: the V's own depth read (4.0 > MaxDepth) ⇒ no position.
        /// </summary>
        [Fact]
        public void CE13036_AVTrench_GivesBaysOnTheBoards_AFoxholeAPair()
        {
            var trench = DugoutTestWorld.Trench(0f, new Vector2(-20f, 0f), new Vector2(0f, 0f));
            Assert.True(trench.GroundShapes.Any(FightingPositions.IsTrench));
            var list = new List<FightingPosition>();
            FightingPositions.Of(trench, list);
            Assert.Equal(2 * 8, list.Count);                                                   // 20 m / 2.5 m, a pair per bay
            Assert.All(list, p => { Assert.Equal(FightingPositionKind.Trench, p.Kind); Assert.Equal(-DitchPresets.BoardDepth, p.At.Z, 2); Assert.Equal(DitchPresets.BoardDepth, p.Depth, 2); });
            var fox = DugoutTestWorld.MergeParts(0f, FeatureExpander.OfKind(TerrainFeature.Ground, "fx", "foxhole", 90f, 0f, 1, new Vector2(30f, 30f), Array.Empty<Vector2>(), DugoutTestWorld.Flat(), new TerrainAssets(), Array.Empty<string?>()));
            var pair = new List<FightingPosition>();
            FightingPositions.Of(fox, pair);
            Assert.Equal(2, pair.Count);
            Assert.All(pair, p => { Assert.Equal(FightingPositionKind.Foxhole, p.Kind); Assert.Equal(-DitchPresets.BoardDepth, p.At.Z, 2); Assert.True(Vector2.Distance(new Vector2(p.At.X, p.At.Y), new Vector2(30f, 30f)) < 0.2f); });
            Assert.True(Vector2.Dot(pair[0].LipFacing, pair[1].LipFacing) < -0.99f);
            // a man on the boards IS in the position (the occupant mark), one on the natural ground is not
            Assert.True(FightingPositions.TryStandingIn(list, new Vector3(-8.75f, 0.1f, -DitchPresets.BoardDepth), new Vector2(0f, 1f), out _));
            Assert.False(FightingPositions.TryStandingIn(list, new Vector3(-8.75f, 0.1f, 0f), new Vector2(0f, 1f), out _));
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13036</c> (VT-2, VT-9) — the INFANTRY NAVMESH's floor is the BOARDS, everywhere: a man ordered from one end of a 45° trench to the other walks a route whose every waypoint is on the board level (1.5 m down) and within a
        /// metre of the trench's line — never the V's 4 m floor, never climbing out. 🔴 Red-proof: the boards not emitted ⇒ no walkable floor ⇒ no route (or one on the open ground).
        /// </summary>
        [Fact]
        public void CE13036_TheInfantryNavmeshFloor_IsTheBoards_AlongADiagonalTrench()
        {
            var world = DugoutTestWorld.Trench(0f, new Vector2(-30f, -30f), new Vector2(30f, 30f));
            var nav = (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            Span<Fdp.Toolkit.Navigation.NavWaypoint> w = new Fdp.Toolkit.Navigation.NavWaypoint[256];
            int n = nav.PlanPath(new Vector3(-27f, -27f, -DitchPresets.BoardDepth), new Vector3(27f, 27f, -DitchPresets.BoardDepth), w, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry);
            Assert.True(n > 1, "a route exists along the boards");
            for (int i = 0; i + 1 < n; i++)
                for (int s = 0; s <= 10; s++)
                {
                    var p = Vector3.Lerp(w[i].Position, w[i + 1].Position, s / 10f);
                    float lateral = MathF.Abs(p.X - p.Y) / MathF.Sqrt(2f);                       // distance to the line y = x
                    Assert.True(lateral < 1.0f, $"the route stays in the trench: ({p.X:0.0}, {p.Y:0.0}) is {lateral:0.0} m from its line");
                    Assert.InRange(p.Z, -DitchPresets.BoardDepth - 0.35f, -DitchPresets.BoardDepth + 0.35f);   // on the boards, not the V's floor
                }
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13037</c> (V-2; DESIGN_Earthworks_V_Trench VT-3) — CLIMB LINKS: every V trench gets an off-mesh link every 2.5 m along EACH side, from the boards' edge up to the natural ground 1.6 m from the line (flag
        /// <c>Climb</c>, ids from 1 000 000 — the animals' jump links count from 0); a wall's jump links are untouched. 🔴 Red-proof: the spacing doubled ⇒ half the links · the board end at the ground's height ⇒ the first assertion.
        /// </summary>
        [Fact]
        public void CE13037_ATrenchGetsClimbLinksEvery25m_BothSides_FromTheBoardsToTheGround()
        {
            var world = DugoutTestWorld.Trench(0f, new Vector2(-20f, 0f), new Vector2(0f, 0f));
            var links = Fdp.Toolkit.Navigation.ClimbLinks.For(world);
            Assert.Equal(2 * 8, links.Count);                                                    // 20 m / 2.5 m, both sides
            Assert.All(links, l =>
            {
                Assert.Equal(Fdp.Toolkit.Navigation.NavPolyFlags.Climb, l.Flag);
                Assert.Equal(-DitchPresets.BoardDepth, l.Y0, 2);                                   // starts ON the boards (Recast y = up)
                Assert.Equal(0f, l.Y1, 2);                                                         // ends on the natural ground
                Assert.InRange(MathF.Abs(l.Z0), 0.49f, 0.51f); Assert.InRange(MathF.Abs(l.Z1), 1.59f, 1.61f);   // lateral 0.5 m → 1.6 m (Recast z = north = our y)
            });
            Assert.Equal(links.Count, links.Select(l => l.UserId).Distinct().Count());
            Assert.True(links.Min(l => l.UserId) >= Fdp.Toolkit.Navigation.ClimbLinks.FirstUserId);
            Assert.Empty(Fdp.Toolkit.Navigation.JumpLinks.For(world));                         // a trench is no wall
        }

        /// <summary>
        /// ⭐⭐ <c>CE-13037</c> (V-2; VT-3, VT-4) — the climb is CLOSED unless he is allowed: a man on the boards of a 40 m trench has NO route to the ground 6 m beside it (the V's ends are cut walls too, nothing to walk out by), and WITH the
        /// <c>ClimbModifier</c> on his layer mask the route exists, crosses a climb link (up from the boards' level to the ground) and arrives. 🔴 Red-proofs: the climb flag not filtered ⇒ the closed case routes · the modifier ignored ⇒ the open case does not.
        /// </summary>
        [Fact]
        public void CE13037_TheClimbIsClosedUnlessTheMoverIsAllowed_AndOpenWhenHeIs()
        {
            var world = DugoutTestWorld.Trench(0f, new Vector2(-20f, 0f), new Vector2(20f, 0f));
            var nav = (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(world)!;
            Span<Fdp.Toolkit.Navigation.NavWaypoint> w = new Fdp.Toolkit.Navigation.NavWaypoint[256];
            var from = new Vector3(0f, 0f, -DitchPresets.BoardDepth); var to = new Vector3(0f, 6f, 0f);
            uint infantry = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry;
            int closed = nav.PlanPath(from, to, w, infantry);
            bool reachedClosed = closed > 0 && Vector2.Distance(new Vector2(w[closed - 1].Position.X, w[closed - 1].Position.Y), new Vector2(0f, 6f)) < 1.5f;
            Assert.False(reachedClosed, "without the modifier he cannot climb out: no route to the ground beside the trench");
            int open = nav.PlanPath(from, to, w, infantry | Fdp.Toolkit.Navigation.NavLayerSelection.ClimbModifier);
            Assert.True(open > 1, "allowed to climb, he has a route");
            Assert.True(Vector2.Distance(new Vector2(w[open - 1].Position.X, w[open - 1].Position.Y), new Vector2(0f, 6f)) < 1.5f, "and it arrives");
            bool crossed = false;
            for (int i = 0; i + 1 < open; i++) if (w[i].Position.Z < -1f && w[i + 1].Position.Z > -0.5f) crossed = true;
            Assert.True(crossed, "the route goes up over the edge: a leg from the boards' level to the ground's");
        }
}
}
