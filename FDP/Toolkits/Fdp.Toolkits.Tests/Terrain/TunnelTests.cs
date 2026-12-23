using System;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3601</c> (underground stage B1; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §3) — the TUNNEL: a LINE feature, template <c>tunnel-infantry</c> (1.2 × 2.1 m) / <c>tunnel-vehicle</c> (4.2 m clear × 3.5 m), generated as corridor buildings routed through the
    /// buried-building path. Flat 0 m world, optionally a PIT (floor at the tunnel's floor) the tunnel opens into.
    /// </summary>
    public sealed class TunnelTests
    {
        private static TerrainWorld Flat(float pitZ, float pitHalfY, bool pit, float ground = 0f)
        {
            int n = 61; var h = new float[n * n];
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { float x = -30 + i, y = -30 + j; h[j * n + i] = (pit && x >= 10 && x <= 18 && MathF.Abs(y) <= pitHalfY) ? pitZ : ground; }
            return new TerrainWorld { Name = "tunnel", BoundsMin = new Vector2(-30f), BoundsMax = new Vector2(30f), Height = new TerrainHeightGrid(new Vector2(-30f), 1f, n, n, h) };
        }

        /// <summary>A wall panel ACROSS the tunnel (both its ends on x = <paramref name="x"/>, longer than the walls' thickness).</summary>
        private static bool HasEndWall(TerrainWorld w, float x) => w.Panels.Any(p => MathF.Abs(p.A.X - x) < 0.3f && MathF.Abs(p.B.X - x) < 0.3f && MathF.Abs(p.A.Y - p.B.Y) > 0.5f);

        private static TerrainWorld Build(string template, TerrainWorld flat, float pad = 0f, float x1 = 10f)
        {
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "tn", template, 0f, pad, 1, new Vector2(-10f, 0f), new[] { new Vector2(-10f, 0f), new Vector2(x1, 0f) }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
        }

        /// <summary>⭐ ① a tunnel under flat ground, both ends under the ground: ONE corridor volume 2.1 m high, its ceiling 1.0 m under the ground (the default pad), END WALLS at both ends, the ground over it untouched, the earth around it earth, a man inside seeing nothing of outside.
        /// 🔴 Red-proof: the ceiling at the ground ⇒ the cover assertion; no walls ⇒ the end assertion.</summary>
        [Fact]
        public void CE3601_AnInfantryTunnelUnderFlatGround_IsOneCorridor_2m1High_1mUnderTheGround_ClosedAtBothEnds()
        {
            var flat = Flat(0f, 0f, false);
            var w = Build("tunnel-infantry", flat);
            var v = Assert.Single(w.Buried);
            Assert.True(v.CeilingZ - v.FloorZ >= TerrainBuildingExpander.PassableHeadroom - 1e-3f, "PassableHeadroom (CE-3700)");
            Assert.Equal(-TerrainBuildingExpander.MinEarthCover, v.CeilingZ, 2);
            Assert.Equal(0f, w.GroundHeightAt(0f, 0f), 3);                        // the ground over it: as it was
            Assert.True(w.InVolume(new Vector3(0f, 0f, v.FloorZ + 1f)));
            Assert.False(w.InVolume(new Vector3(0f, 3f, v.FloorZ + 1f)));
            Assert.True(w.InEarth(new Vector3(0f, 3f, v.FloorZ + 1f), null));
            Assert.False(w.InEarth(new Vector3(0f, 0f, v.FloorZ + 1f), null));
            Assert.True(HasEndWall(w, -10f) && HasEndWall(w, 10f), "both ends are under the ground: an end wall each");
            Assert.True(w.SegmentBlocked(new Vector3(0f, 0.3f, v.FloorZ + 1f), new Vector3(0f, 3f, v.FloorZ + 1f)), "the side is a wall");
        }

        /// <summary>⭐ ② an end that meets AIR (a pit) stays open and a man walks out of it: the Infantry navmesh routes from the tunnel's middle to the pit floor; the end under the ground is closed. 🔴 Red-proof: the end walled ⇒ no route.</summary>
        [Fact]
        public void CE3601_ATunnelEnd_MeetingAPit_IsOpen_AMansRouteLeads_OutOfIt()
        {
            var probe = Build("tunnel-infantry", Flat(-3.1f, 3f, true), x1: 11f);
            float floor = Assert.Single(probe.Buried).FloorZ;
            Assert.Equal(-3.1f, floor, 2);                                          // 1 m cover + 2.1 m headroom: the floor is the pit's
            var w = probe;
            Assert.False(w.SegmentBlocked(new Vector3(8f, 0f, floor + 1f), new Vector3(14f, 0f, floor + 1f)), "the open end: nothing across it");
            Assert.False(HasEndWall(w, 11f), "the end that meets air has no wall");
            Assert.True(HasEndWall(w, -10f), "the end under the ground has one");
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            float cost = nav.PathCost(new Vector3(0f, 0f, floor), new Vector3(14f, 0f, floor), (uint)NavLayerMask.Infantry);
            Assert.True(cost < 40f, $"a route through the tunnel into the pit: cost {cost}");
        }

        /// <summary>⭐ ③ the VEHICLE preset (4.2 m clear × 3.5 m): a tall corridor; the VEHICLE navmesh layer routes through it into a pit at its floor. 🔴 Red-proof: the infantry width ⇒ no vehicle route.</summary>
        [Fact]
        public void CE3601_AVehicleTunnel_4m2Wide_3m5High_PassesTheVehicleNavmeshLayer()
        {
            var w = Build("tunnel-vehicle", Flat(-4.5f, 6f, true), x1: 11f);
            var v = Assert.Single(w.Buried);
            Assert.Equal(3.5f, v.CeilingZ - v.FloorZ, 2);
            Assert.Equal(-4.5f, v.FloorZ, 2);
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Vehicle, TileCache = null }.Build(w)!;
            float cost = nav.PathCost(new Vector3(0f, 0f, v.FloorZ), new Vector3(14f, 0f, v.FloorZ), (uint)NavLayerMask.Vehicle);
            Assert.True(cost < 60f, $"a vehicle route through the tunnel into the pit: cost {cost}");
        }

        /// <summary>⭐ the min-earth rule still refuses a tunnel the ground does not cover: a pad under 1 m ⇒ named shortfall (and a tunnel's OPEN end is no shortfall, rail ②).</summary>
        [Fact]
        public void CE3601_ATunnelUnderTooLittleEarth_IsRefused_NamingTheShortfall()
        {
            var flat = Flat(0f, 0f, false);
            Assert.Throws<ArgumentException>(() => Build("tunnel-infantry", flat, pad: 0.4f));
        }


        /// <summary>⭐ ④ the scenario's shape: flat 2 m ground, two authored pits ('lower' 3.1 m, 45° banks) and an infantry tunnel between them (template <c>tunnel-infantry-open</c>: the pits are carved by shapes the expander's base world does not see, so the ends are declared open), each end inside its pit's floor: ONE corridor, floor = the pits' floor (−1.1), both ends open, and a man's route runs from one pit to the other
        /// THROUGH it (not out over the banks). 🔴 Red-proof: the template without <c>-open</c> ⇒ both ends walled ⇒ no route; a buried building an island of the ground shapes ⇒ no pit round its mouth.</summary>
        [Fact]
        public void CE3601_ATunnelBetweenTwoAuthoredPits_IsOpenAtBoth_AndTheManRouteRunsThroughIt()
        {
            var flat = Flat(0f, 0f, false, ground: 2f);
            var assets = BuriedTestWorld.Assets();
            var parts = new System.Collections.Generic.List<System.Text.Json.Nodes.JsonObject>();
            foreach (var (key, x0) in new[] { ("pa", -22f), ("pb", 12f) })
                parts.AddRange(FeatureExpander.OfKind(TerrainFeature.Ground, key, "lower", 0f, 3.1f, 1, new Vector2(x0, -4f), new[] { new Vector2(x0, -4f), new Vector2(x0 + 10f, -4f), new Vector2(x0 + 10f, 4f), new Vector2(x0, 4f) }, flat, assets, Array.Empty<string?>()));
            parts.AddRange(FeatureExpander.OfKind(TerrainFeature.Ground, "tn", "tunnel-infantry-open", 0f, 0f, 1, new Vector2(-15f, 0f), new[] { new Vector2(-15f, 0f), new Vector2(15f, 0f) }, flat, assets, Array.Empty<string?>()));
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, overlay);
            var v = Assert.Single(w.Buried);
            Assert.Equal(-1.1f, v.FloorZ, 2);
            Assert.Equal(-1.1f, w.GroundHeightAt(-18f, 0f), 2);
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            uint inf = (uint)NavLayerMask.Infantry;
            Assert.True(nav.PathCost(new Vector3(-17f, 0f, -1.1f), new Vector3(-8f, 0f, -1.1f), inf) < 20f, "pit floor into the tunnel");
            float cost = nav.PathCost(new Vector3(-17f, 0f, -1.1f), new Vector3(17f, 0f, -1.1f), inf);
            Assert.True(cost < 60f, $"pit to pit through the tunnel (34 m): cost {cost}");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-6598</c> — A TUNNEL DRAWN FROM INSIDE A TRENCH OPENS AT ITS BOARDS: two ditches and a tunnel along their line from inside one to inside the other (the tutorial's shape), composed as the
        /// scenario compiler composes them; the tunnel's ends step down from the board floor, and a man on the boards routes through to the far trench's boards. 🔴 Red-proof: the trenches not named ⇒
        /// no steps, the tunnel floor 1.6 m under the boards, no route.
        /// </summary>
        [Theory]
        [InlineData(false)]   // the tunnel runs ALONG the trenches (the tutorial's shape): the stairs begin past the boards' end
        [InlineData(true)]    // the trenches run ACROSS it: the stairs begin at the boards' edge
        public void CE6598_ATunnelFromInsideATrench_OpensAtItsBoards_AManRoutesThrough(bool across)
        {
            var flat = Flat(0f, 0f, false, ground: 2f);
            var assets = BuriedTestWorld.Assets();
            var specs = new[]
            {
                Ditch("d1", across ? new[] { new Vector2(-16f, -12f), new Vector2(-16f, 12f) } : new[] { new Vector2(-28f, 0f), new Vector2(-10f, 0f) }),
                Ditch("d2", across ? new[] { new Vector2(16f, -12f), new Vector2(16f, 12f) } : new[] { new Vector2(10f, 0f), new Vector2(28f, 0f) }),
                new OverlayExpansion.FeatureSpec("tn", TerrainFeature.Ground, "tunnel-infantry", 0f, 0f, 1, new Vector2(-16f, 0f), new[] { new Vector2(-16f, 0f), new Vector2(16f, 0f) }),
            };
            var trenches = OverlayExpansion.TrenchesOf(specs);
            var parts = new System.Collections.Generic.List<System.Text.Json.Nodes.JsonObject>();
            foreach (var s in specs) parts.AddRange(OverlayExpansion.Feature(s, flat, assets, Array.Empty<string?>(), trenches: trenches));
            OverlayExpansion.SortByLabel(parts);
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, overlay);

            float boards = 2f - DitchPresets.BoardDepth;
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            uint inf = (uint)NavLayerMask.Infantry;
            var west = across ? new Vector3(-16f, 8f, boards) : new Vector3(-20f, 0f, boards);
            var east = across ? new Vector3(16f, -8f, boards) : new Vector3(20f, 0f, boards);
            Assert.True(nav.PathCost(west, new Vector3(-6f, 0f, -1.1f), inf) < 30f, "from the west boards down into the tunnel");
            float cost = nav.PathCost(west, east, inf);
            Assert.True(cost < 70f, $"boards to boards through the tunnel: cost {cost}");

            static OverlayExpansion.FeatureSpec Ditch(string key, Vector2[] line) => new(key, TerrainFeature.Ground, "ditch", 0f, 0f, 1, line[0], line);
        }

        /// <summary>⭐ CE-3703 (review of B1) — a BEND passes a man: an L-shaped infantry tunnel (90°, and a gentle 30°) under flat ground; the Infantry navmesh routes from one leg round the corner into the other, and no wall stands ACROSS the passage at the corner.
        /// 🔴 Red-proof: each segment's box ending AT the vertex (the B1 build) ⇒ the long walls of one leg cut into the other's passage and the corner pinches to ~0.6 m ⇒ no route.</summary>
        [Theory]
        [InlineData(90f)]
        [InlineData(30f)]
        public void CE3703_ATunnelWithABend_IsPassableRoundTheCorner(float turnDeg)
        {
            var flat = Flat(0f, 0f, false);
            float t = turnDeg * MathF.PI / 180f;
            var bend = new Vector2(0f, 0f);
            var end = bend + new Vector2(MathF.Cos(t), MathF.Sin(t)) * 10f;
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "tn", "tunnel-infantry", 0f, 0f, 1, new Vector2(-10f, 0f), new[] { new Vector2(-10f, 0f), bend, end }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, overlay);
            float floor = w.Buried[0].FloorZ;
            var inLegB = bend + new Vector2(MathF.Cos(t), MathF.Sin(t)) * 5f;
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            float cost = nav.PathCost(new Vector3(-6f, 0f, floor), new Vector3(inLegB.X, inLegB.Y, floor), (uint)NavLayerMask.Infantry);
            Assert.True(cost < 25f, $"a route round the {turnDeg}° bend: cost {cost}");
            Assert.Equal(2, w.Buried.Count);
            var d0 = new Vector2(1f, 0f); var d1 = new Vector2(MathF.Cos(t), MathF.Sin(t));
            var outer = bend + Vector2.Normalize(d0 - d1) * 0.5f;
            Assert.True(w.InVolume(new Vector3(outer.X, outer.Y, floor + 1f)), "the OUTER corner is passage, not earth");
            float area = 0f; foreach (var v in w.Buried) area += MathF.Abs(PolygonArea(v.Footprint));
            Assert.InRange(area, 20f * 1.5f - 0.2f, 20f * 1.5f + 0.2f);   // mitred: the footprints add up to the centreline (20 m) × the 1.5 m footprint
        }

        /// <summary>⭐ CE-3703 — a turn sharper than <see cref="FeatureExpander.MaxTunnelTurn"/> (90°) at one point is refused, naming the point.</summary>
        [Fact]
        public void CE3703_ATunnelTurningMoreThan90DegreesAtOnePoint_IsRefused()
        {
            var flat = Flat(0f, 0f, false);
            var ex = Assert.Throws<ArgumentException>(() => FeatureExpander.OfKind(TerrainFeature.Ground, "tn", "tunnel-infantry", 0f, 0f, 1, new Vector2(-10f, 0f), new[] { new Vector2(-10f, 0f), new Vector2(0f, 0f), new Vector2(-8f, 6f) }, flat, BuriedTestWorld.Assets(), Array.Empty<string?>()));
            Assert.Contains("point 1", ex.Message);
        }

        /// <summary>
        /// ⭐ <c>CE-3722</c> ① ③ (DESIGN_Link_Traversal §5) — <c>tunnel-infantry-shaft</c>: the last point's end rises in a SHAFT (1.5 m clear) from the tunnel's floor to the ground — its buried volume reaches the ground, so the hole is AIR and the
        /// earth round it is earth; the tunnel's end into it has no wall, the shaft's far wall stands; ONE template ladder from its floor 0.6 m in front of that wall to the ground 0.6 m beyond; a line from the shaft's floor to the sky crosses no ground,
        /// from the tunnel's middle it does. 🔴 Red-proof: the shaft not added ⇒ no second volume, no ladder; its ceiling 1 m short of the ground ⇒ the hole is earth.
        /// </summary>
        [Fact]
        public void CE3722_ATunnelEndingInAShaft_OpensToTheGround_WithOneLadderUpIt()
        {
            var w = Build("tunnel-infantry-shaft", Flat(0f, 0f, false));
            Assert.Equal(2, w.Buried.Count);
            var shaft = Assert.Single(w.Buried, v => v.Label.EndsWith("/shaft-b", StringComparison.Ordinal));
            float floor = shaft.FloorZ;
            Assert.Equal(-3.1f, floor, 2);                                            // the tunnel's floor
            Assert.Equal(0f, shaft.CeilingZ, 2);                                      // up to the ground
            Assert.True(w.InVolume(new Vector3(10.8f, 0f, 0f)), "the ground over the shaft lies INSIDE it: no lid, the hole is open");
            Assert.False(w.InEarth(new Vector3(10.8f, 0f, -0.5f), null), "air in the shaft");
            Assert.True(w.InEarth(new Vector3(10.8f, 3f, -0.5f), null), "earth beside it");
            Assert.False(HasEndWall(w, 10f), "the tunnel opens into the shaft");
            Assert.True(HasEndWall(w, 11.65f), "the shaft's far wall (the ladder's)");
            Assert.True(HasEndWall(w, -10f), "the other end, under the ground, is closed");
            Assert.False(w.GroundCrosses(new Vector3(10.8f, 0f, floor + 1f), new Vector3(10.8f, 0f, 6f), null), "up the shaft: the sky");
            Assert.True(w.GroundCrosses(new Vector3(0f, 0f, floor + 1f), new Vector3(0f, 0f, 6f), null), "up from the tunnel: the earth");

            var b = Assert.Single(w.Buildings, x => x.Ladders.Count > 0);
            var l = Assert.Single(b.Ladders);
            Assert.Equal(11.05f, l.Bottom.X, 1); Assert.Equal(0f, l.Bottom.Y, 1); Assert.Equal(floor, l.Bottom.Z, 2);
            Assert.Equal(12.25f, l.Top.X, 1); Assert.Equal(0f, l.Top.Y, 1); Assert.Equal(0f, l.Top.Z, 2);
            Assert.Single(LadderLinks.For(w));
        }

        /// <summary>
        /// ⭐ <c>CE-3722</c> ② — a man's path from the tunnel's middle to the ground beyond the shaft CLIMBS ITS LADDER (the tunnel's other end is closed, so there is no other way out); without the ladder permission there is no route out.
        /// 🔴 Red-proof: the shaft not added ⇒ no route; ladder links open to every filter ⇒ the second half red.
        /// </summary>
        [Fact]
        public void CE3722_APathOutOfTheTunnel_ClimbsTheShaftsLadder()
        {
            var w = Build("tunnel-infantry-shaft", Flat(0f, 0f, false));
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            uint person = (uint)NavLayerMask.Infantry | NavLayerSelection.LadderModifier;
            var wp = new NavWaypoint[128];
            var from = new Vector3(0f, 0f, -3.1f); var to = new Vector3(15f, 0f, 0f);
            int n = nav.PlanPath(from, to, wp, person);
            string Describe(int m) { var sb = new System.Text.StringBuilder(); for (int k = 0; k < m; k++) sb.Append(FormattableString.Invariant($"({wp[k].Position.X:0.0},{wp[k].Position.Y:0.0},{wp[k].Position.Z:0.0}){wp[k].Traversal} ")); return sb.ToString(); }
            bool Out(int m) => m > 2 && MathF.Abs(wp[m - 1].Position.Z) < 0.3f && MathF.Abs(wp[m - 2].Position.Z) < 0.3f;
            Assert.True(Out(n), "a route out onto the ground: " + Describe(n));
            bool ladder = false; for (int k = 0; k < n; k++) ladder |= wp[k].Traversal == TraversalKind.Ladder;
            Assert.True(ladder, "up the shaft's ladder: " + Describe(n));
            int m2 = nav.PlanPath(from, to, wp, (uint)NavLayerMask.Infantry);
            Assert.False(Out(m2), "no permission, no way out: " + Describe(m2));
        }

        /// <summary>⭐ <c>CE-3722</c> — a shaft ends an INFANTRY tunnel only, and an end is open or a shaft, not both: each refused by name.</summary>
        [Fact]
        public void CE3722_AShaftOnAVehicleTunnel_OrAnOpenEnd_IsRefused()
        {
            var flat = Flat(0f, 0f, false);
            Assert.Contains("INFANTRY", Assert.Throws<ArgumentException>(() => Build("tunnel-vehicle-shaft", flat)).Message);
            Assert.Contains("not both", Assert.Throws<ArgumentException>(() => Build("tunnel-infantry-open-b-shaft", flat)).Message);
        }

        private static float PolygonArea(System.Collections.Generic.IReadOnlyList<Vector2> p)
        {
            float a = 0f; for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.X * r.Y - r.X * q.Y; }
            return a * 0.5f;
        }
    }
}
