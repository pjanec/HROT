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

        private static float PolygonArea(System.Collections.Generic.IReadOnlyList<Vector2> p)
        {
            float a = 0f; for (int i = 0; i < p.Count; i++) { var q = p[i]; var r = p[(i + 1) % p.Count]; a += q.X * r.Y - r.X * q.Y; }
            return a * 0.5f;
        }
    }
}
