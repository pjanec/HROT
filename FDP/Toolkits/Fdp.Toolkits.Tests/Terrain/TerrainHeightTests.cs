using Fdp.Testing;
using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation.Recast;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ CE-1034 H1 (<c>docs/DESIGN_Terrain_Height.md</c> §5 H1) — the ground has height: the grid file, the ground at a point,
    /// surfaces and levels over relief, buildings standing on a slope, the navmesh soup following the ground — and a flat terrain
    /// unchanged.
    /// </summary>
    public sealed class TerrainHeightTests
    {
        [Fact]
        public void H1_TheAsciiGrid_ReadsCornerOrCentre_NorthRowFirst_AndNoData()
        {
            var corner = TerrainHeightGrid.ParseAsciiGrid("ncols 3\nnrows 2\nxllcorner 100\nyllcorner 200\ncellsize 10\nNODATA_value -9999\n1 2 3\n4 -9999 6\n", "t", noData: 7f);
            Assert.Equal(new Vector2(105, 205), corner.Origin);          // a corner ⇒ the first cell's centre
            Assert.Equal(4f, corner[0, 0]);                              // the file's LAST row is the south row
            Assert.Equal(7f, corner[1, 0]);                              // NODATA ⇒ the given value
            Assert.Equal(3f, corner[2, 1]);
            var centre = TerrainHeightGrid.ParseAsciiGrid("ncols 2\nnrows 2\nxllcenter 0\nyllcenter 0\ncellsize 5\n0 0\n0 0\n", "t");
            Assert.Equal(Vector2.Zero, centre.Origin);
            Assert.Throws<ArgumentException>(() => TerrainHeightGrid.ParseAsciiGrid("ncols 2\nnrows 2\nxllcenter 0\nyllcenter 0\ncellsize 5\n0 0 0\n", "t"));
        }

        [Fact]
        public void H1_TheGround_FollowsTheGrid_AndSurfacesAndLevelsStandOnIt()
        {
            var w = SlopeFixture.World();
            Assert.NotNull(w.Grid());
            foreach (var (x, y) in new[] { (0f, 0f), (55f, 37f), (120f, 199f), (199f, 5f) })
            {
                float g = SlopeFixture.Rise * y;
                Assert.Equal(g, w.GroundHeightAt(x, y), 3);
                Assert.Equal(g, w.SurfaceZ(x, y, g + 0.2f), 3);            // standing on the slope
                Assert.Equal(g, w.ResolveLevel(x, y, 0), 3);               // level 0 is the ground HERE
                var levels = w.SurfacesAt(x, y, out int ground);
                Assert.Equal(g, levels[ground], 3);
            }
            Assert.Equal(20f, w.GroundHeightAt(50f, 200f), 3);             // at the grid's edge the edge holds (past it: the hills fade in — CE-4122, see Beyond_*)
            Assert.Equal(new TerrainWorldQuery(w).GroundHeightAt(50f, 120f), w.GroundHeightAt(50f, 120f));
        }

        [Fact]
        public void H1_OnASlope_ABuildingAndAWallStandOnTheLowestGroundUnderThem_TH_C()
        {
            var w = SlopeFixture.World(
                "{ \"type\": \"Feature\", \"properties\": { \"kind\": \"building\", \"height\": 6, \"label\": \"B\" }, " +
                "  \"geometry\": { \"type\": \"Polygon\", \"coordinates\": [[[40,60],[80,60],[80,100],[40,100],[40,60]]] } }," +
                "{ \"type\": \"Feature\", \"properties\": { \"kind\": \"wall\", \"height\": 1.5 }, " +
                "  \"geometry\": { \"type\": \"LineString\", \"coordinates\": [[120,30],[120,90]] } }," +
                "{ \"type\": \"Feature\", \"properties\": { \"kind\": \"building\", \"height\": 6, \"baseZ\": 50, \"label\": \"Raised\" }, " +
                "  \"geometry\": { \"type\": \"Polygon\", \"coordinates\": [[[150,150],[160,150],[160,160],[150,160],[150,150]]] } }");
            var building = w.Prisms.Single(p => p.Label == "B");
            Assert.Equal(SlopeFixture.Rise * 60f, building.BaseZ, 3);     // its downhill (south) edge
            var wall = w.Prisms.First(p => p.Kind == TerrainPrismKind.Wall);
            Assert.Equal(SlopeFixture.Rise * 30f, wall.BaseZ, 3);         // its lowest end
            Assert.Equal(50f, w.Prisms.Single(p => p.Label == "Raised").BaseZ);   // an explicit base still wins
        }

        /// <summary>
        /// ⭐ The APRON (user, 2026-10-30: the space round the terrain drew empty while cars drove there) — fake ground drawn round the terrain:
        /// every vertex at <c>GroundHeightAt</c> (the height a unit out there is clamped to), its inner edge ON the ground mesh's own edge vertices
        /// (no crack), out to its extent — and ⛔ only in the RENDER geometry: the navmesh soup never reaches past the bounds.
        /// </summary>
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TheApron_SitsOnTheClampedGround_MeetsTheGroundEdge_AndIsDrawnOnly(bool sloped)
        {
            var w = sloped ? SlopeFixture.World()
                           : TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 40, 30], "groundZ": 1.5 }, "features": [] }""");
            TerrainWorldMesh.BuildApron(w, out var av, out var ai, extent: 500f);
            Assert.NotEmpty(ai);
            foreach (var p in av) Assert.Equal(w.GroundHeightAt(p.X, p.Y), p.Z, 3);

            TerrainWorldMesh.Build(w, out var gv, out _);
            float minX = gv.Min(p => p.X), maxX = gv.Max(p => p.X), minY = gv.Min(p => p.Y), maxY = gv.Max(p => p.Y);
            Assert.True(minX >= w.BoundsMin.X - 1e-3f || w.Grid() != null, "the navmesh soup stays on the terrain");
            Assert.True(av.Min(p => p.X) <= minX - 499f && av.Max(p => p.Y) >= maxY + 499f, "the apron reaches its extent");
            // ⭐ no crack: every ground vertex on the ground's outer edge is also an apron vertex, and every apron vertex on that edge is a ground vertex
            static (int, int, int) Key(Vector3 p) => ((int)MathF.Round(p.X * 100f), (int)MathF.Round(p.Y * 100f), (int)MathF.Round(p.Z * 100f));
            bool OnEdge(Vector3 p) => (MathF.Abs(p.X - minX) < 1e-3f || MathF.Abs(p.X - maxX) < 1e-3f) && p.Y >= minY - 1e-3f && p.Y <= maxY + 1e-3f
                                   || (MathF.Abs(p.Y - minY) < 1e-3f || MathF.Abs(p.Y - maxY) < 1e-3f) && p.X >= minX - 1e-3f && p.X <= maxX + 1e-3f;
            var groundEdge = gv.Where(OnEdge).Select(Key).ToHashSet();
            var apronEdge = av.Where(OnEdge).Select(Key).ToHashSet();
            Assert.NotEmpty(groundEdge);
            Assert.Equal(groundEdge.OrderBy(k => k), apronEdge.OrderBy(k => k));

            // drawn only: the render geometry carries it, tagged; the soup Build() hands the navmesh does not
            var q = new TerrainWorldQuery(w);
            ((Fdp.Toolkit.World.ITerrainRenderGeometry)q).BuildTagged(out var rv, out var ri, out var kinds, out var materials);
            Assert.Contains(TerrainWorldMesh.ApronMaterial, materials);
            q.Build(out var sv, out _, out _);
            Assert.Equal(gv.Length, sv.Length);
        }

        // ── ⭐ CE-4122 (docs/DESIGN_Map_3D_Mode.md §6ad-2) — the apron is HILLY: one ground function beyond the terrain ──────────────────────

        /// <summary>A synthetic outside field (the SUMO net's role): a plane, over a footprint 1 km east of the 200 m slope terrain, rotated 20°.</summary>
        private static BeyondGround SyntheticSumo()
        {
            var c = new Vector2(1600f, 100f);
            Vector2 R(float x, float y) { float a = 20f * MathF.PI / 180f; return c + new Vector2(x * MathF.Cos(a) - y * MathF.Sin(a), x * MathF.Sin(a) + y * MathF.Cos(a)); }
            return new BeyondGround((x, y) => 30f + 0.01f * x - 0.02f * y, new[] { R(-500f, -400f), R(500f, -400f), R(500f, 400f), R(-500f, 400f) });
        }

        private static TerrainWorld WithSumo()
        {
            var w = SlopeFixture.World();
            w.AttachBeyond(SyntheticSumo());
            return w;
        }

        [Fact]
        public void Beyond_AtOurEdgeItIsTheEdge_ThenHillsFadeIn_AndInsideTheGridNothingChanged()
        {
            foreach (var w in new[] { SlopeFixture.World(), WithSumo() })
            {
                var flat = SlopeFixture.World();
                for (float t = 0f; t <= 200f; t += 25f)   // on the rectangle's four edges: the edge height, exactly
                    foreach (var (x, y) in new[] { (t, 0f), (t, 200f), (0f, t), (200f, t) })
                        Assert.Equal(flat.Grid()!.Sample(x, y), w.GroundHeightAt(x, y), 4);
                foreach (var (x, y) in new[] { (0f, 0f), (55f, 37f), (199f, 5f), (100f, 100f) })   // inside: the grid
                    Assert.Equal(SlopeFixture.Rise * y, w.GroundHeightAt(x, y), 4);
                // 1 m out: still within a hair of the edge (the ramp is smooth from zero)
                Assert.InRange(MathF.Abs(w.GroundHeightAt(-1f, 100f) - 10f), 0f, 0.01f);
                Assert.InRange(MathF.Abs(w.GroundHeightAt(100f, 201f) - 20f), 0f, 0.01f);
            }
        }

        [Fact]
        public void Beyond_FarAway_TheGroundIsHilly_AndNeverMoreThanTheAmplitudeFromTheLevel()
        {
            var w = SlopeFixture.World();
            var zs = new System.Collections.Generic.List<float>();
            for (int a = 0; a < 720; a++)   // a 2 km ring round the terrain's centre
            {
                float r = a * MathF.PI / 360f;
                float x = 100f + 2000f * MathF.Cos(r), y = 100f + 2000f * MathF.Sin(r);
                float z = w.GroundHeightAt(x, y);
                zs.Add(z);
                float edge = w.Grid()!.Sample(Math.Clamp(x, 0f, 200f), Math.Clamp(y, 0f, 200f));
                Assert.InRange(MathF.Abs(z - edge), 0f, BeyondGround.HillAmplitude + 1e-3f);
            }
            // ⭐ on a FLAT terrain (so the edge contributes nothing) the ring's whole spread is the hills
            var flat = TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 1.5 }, "features": [] }""");
            var fz = Enumerable.Range(0, 720).Select(a => { float r = a * MathF.PI / 360f; return flat.GroundHeightAt(100f + 2000f * MathF.Cos(r), 100f + 2000f * MathF.Sin(r)); }).ToList();
            Assert.True(fz.Max() - fz.Min() > 3f, $"a 2 km ring round a flat terrain is hilly (spread {fz.Max() - fz.Min():0.0} m)");
            Assert.True(zs.Max() - zs.Min() > 3f);
            Assert.Equal(w.GroundHeightAt(1234f, -987f), w.GroundHeightAt(1234f, -987f));   // a fixed function of (x, y)
        }

        [Fact]
        public void Beyond_InsideTheSumoFootprint_TheGroundIsTheSumoField_AndTheFieldPullsInOver300m()
        {
            var w = WithSumo();
            var b = w.Beyond!;
            Assert.True(b.HasField);
            Assert.Equal(SyntheticSumo().FieldQuad.Length, b.FieldQuad.Length);
            int checkedPoints = 0;
            for (float x = b.FieldMin.X; x <= b.FieldMax.X; x += 37f)
                for (float y = b.FieldMin.Y; y <= b.FieldMax.Y; y += 41f)
                    if (b.InField(x, y))
                    {
                        checkedPoints++;
                        Assert.Equal(b.Field!(x, y), w.GroundHeightAt(x, y), 3);   // >300 m from our terrain here ⇒ exactly the field
                    }
            Assert.True(checkedPoints > 200, $"the footprint was sampled ({checkedPoints})");
            // between the terrain and the field the level is pulled over, smoothly (no jump)
            float prev = w.GroundHeightAt(200f, 100f);
            for (float x = 201f; x < 700f; x += 1f)
            {
                float z = w.GroundHeightAt(x, 100f);
                Assert.InRange(MathF.Abs(z - prev), 0f, 0.5f);
                prev = z;
            }
        }

        [Fact]
        public void Beyond_ASecondAttach_Throws_AndAWithDerivedWorldKeepsIt()
        {
            var w = WithSumo();
            Assert.Throws<InvalidOperationException>(() => w.AttachBeyond(BeyondGround.Default));
            var derived = TerrainObstacles.With(w, new[] { new TerrainPrism { Footprint = new[] { new Vector2(10, 10), new Vector2(20, 10), new Vector2(20, 20) }, BaseZ = 0, TopZ = 3, Triangles = new[] { 0, 1, 2 }, Min = new Vector2(10, 10), Max = new Vector2(20, 20) } });
            Assert.Same(w.Beyond, derived.Beyond);
            Assert.Equal(w.GroundHeightAt(1500f, 100f), derived.GroundHeightAt(1500f, 100f));
        }

        // ── ⭐ CE-5093 (sparse terrain B2 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §2.1) — the OUTER ground round the fine rectangle ─────────

        /// <summary>The slope terrain (200 m, z = Rise·y) inside a 20 m outer grid over [−1000, 1200]² whose ground is 50 + 0.02·x — far from the slope's
        /// own heights, so a seam that steps would show.</summary>
        private static TerrainWorld WithOuter()
        {
            var w = SlopeFixture.World();
            int n = 111; var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = 50f + 0.02f * (-1000f + c * 20f);
            w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1000f, -1000f), 20f, n, n, z)));
            return w;
        }

        /// <summary>
        /// ⭐ CE-5093 — inside the rectangle nothing changes; ON its edge the ground is the edge; one outer cell (20 m) out it is the outer; between, the fine
        /// edge blends into the outer with no step (every 0.1 m along lines crossing all four edges). 🔴 Red-proof: no seam (the outer straight from the edge) ⇒
        /// a 40 m step at the edge.
        /// </summary>
        [Fact]
        public void Outer_InsideNothingChanges_TheSeamBlendsOneOuterCell_WithNoStep()
        {
            var w = WithOuter();
            foreach (var (x, y) in new[] { (0f, 0f), (55f, 37f), (199f, 5f), (100f, 100f), (200f, 200f) })
                Assert.Equal(SlopeFixture.Rise * y, w.GroundHeightAt(x, y), 4);
            Assert.Equal(w.Outer!.Grid.Sample(-25f, 100f), w.GroundHeightAt(-25f, 100f), 3);   // past the seam: the outer, exactly
            Assert.Equal(w.Outer!.Grid.Sample(100f, 230f), w.GroundHeightAt(100f, 230f), 3);
            float worst = 0f;
            foreach (var (ax, ay, bx, by) in new[] { (100f, 100f, -60f, 100f), (100f, 100f, 260f, 100f), (100f, 100f, 100f, -60f), (100f, 100f, 100f, 260f), (100f, 100f, -40f, -50f) })
            {
                float len = MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); int steps = (int)(len / 0.1f);
                float prev = w.GroundHeightAt(ax, ay);
                for (int i = 1; i <= steps; i++) { float t = i / (float)steps; float z = w.GroundHeightAt(ax + (bx - ax) * t, ay + (by - ay) * t); worst = MathF.Max(worst, MathF.Abs(z - prev)); prev = z; }
            }
            Assert.True(worst < 0.3f, $"the ground steps {worst:F3} m in 0.1 m somewhere across the rectangle's edge");
        }

        /// <summary>⭐ CE-5507 (R-5081; was CE-5093's "the beyond's hills from the outer's edge") — past the OUTER's own rectangle the ground is the outer's EDGE height,
        /// exactly: nothing is invented past the outer (it is the end of the world), however far out. 🔴 Red-proof: <see cref="BeyondGround"/> back past the outer ⇒ the hills ⇒ red.</summary>
        [Fact]
        public void Outer_PastTheOuter_HoldsTheOutersEdgeHeight()
        {
            var w = WithOuter();
            foreach (var (x, y) in new[] { (1800f, 100f), (-1600f, -1700f), (100f, 2000f), (3200f, 400f), (-900f, -3000f) })
            {
                float edge = w.Outer!.Grid.Sample(Math.Clamp(x, -1000f, 1200f), Math.Clamp(y, -1000f, 1200f));
                Assert.Equal(edge, w.GroundHeightAt(x, y));
            }
        }

        /// <summary>⭐ CE-5093 — attached ONCE (a second attach throws), and every place that copies a world keeps it: the obstacle derive, the merge with an
        /// overlay, the removal of features. 🔴 Red-proof: a copier that forgets it ⇒ its world's ground beyond the rectangle falls back to the hills.</summary>
        [Fact]
        public void Outer_ASecondAttachThrows_AndEveryCopierKeepsIt()
        {
            var w = WithOuter();
            Assert.Throws<InvalidOperationException>(() => w.AttachOuter(w.Outer!));
            var derived = TerrainObstacles.With(w, new[] { new TerrainPrism { Footprint = new[] { new Vector2(10, 10), new Vector2(20, 10), new Vector2(20, 20) }, BaseZ = 0, TopZ = 3, Triangles = new[] { 0, 1, 2 }, Min = new Vector2(10, 10), Max = new Vector2(20, 20) } });
            var merged = TerrainWorldMerge.Merge(w, TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [] }"""));
            var without = TerrainWorldMerge.Without(w, new[] { "nothing" });
            foreach (var (name, copy) in new[] { ("obstacles", derived), ("merge", merged), ("without", without) })
            {
                Assert.True(ReferenceEquals(w.Outer, copy.Outer), $"{name} dropped the outer ground");
                Assert.Equal(w.GroundHeightAt(-500f, 100f), copy.GroundHeightAt(-500f, 100f), 3);
            }
        }

        /// <summary>The slope terrain inside an outer whose ground carries a 60 m RIDGE (x −320…−280) west of it and rolling hills elsewhere.</summary>
        private static TerrainWorld WithRidgedOuter()
        {
            var w = SlopeFixture.World();
            int n = 111; var z = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++)
            {
                float x = -1000f + c * 20f, y = -1000f + r * 20f;
                z[r * n + c] = 10f + 8f * MathF.Sin(x / 180f) * MathF.Cos(y / 230f) + (x >= -320f && x <= -280f ? 60f : 0f);
            }
            w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1000f, -1000f), 20f, n, n, z)));
            return w;
        }

        /// <summary>
        /// ⭐ CE-5093 (B2 ②, §15.1) — a RIDGE out on the outer ground blocks a line of sight from inside the terrain; the same ray short of the ridge is clear.
        /// Without an outer the ridge does not exist and the ray is clear — the trace's old one-grid answer. 🔴 Red-proof: no composed trace (the fine grid
        /// alone) ⇒ the ridge is never seen.
        /// </summary>
        [Fact]
        public void Outer_ARidgeOnTheOuterGround_BlocksSight()
        {
            var w = WithRidgedOuter();
            Vector3 Eye(TerrainWorld world, float x, float y) => new(x, y, world.GroundHeightAt(x, y) + 30f);   // 30 m up: clear of the rolling ground, not of the 70 m ridge
            Assert.True(w.GroundCrosses(Eye(w, 100f, 100f), Eye(w, -600f, 100f), null), "the 60 m ridge at x −300 must block");
            Assert.False(w.GroundCrosses(Eye(w, 100f, 100f), Eye(w, -150f, 100f), null), "short of the ridge the line is clear");
            Assert.True(w.GroundCrosses(Eye(w, 100f, 100f), Eye(w, -600f, 100f), null, out float t, out float crest));
            Assert.InRange(t, 0f, 1f); Assert.True(crest > 60f, $"the crest is the ridge's ({crest:0.0})");
            var plain = SlopeFixture.World();
            Assert.False(plain.GroundCrosses(Eye(plain, 100f, 100f), Eye(plain, -600f, 100f), null), "no outer: the old one-grid trace");
        }

        /// <summary>⭐ CE-5093 — the composed trace against a brute-force 0.25 m march over the composed ground (5 000 rays on the outer and across the
        /// rectangle, eyes 2 m up): it never MISSES ground the march finds, and a false block is only a graze (≤ 5 cm, the grid's triangles vs the
        /// march's bilinear surface — Z4). And it allocates nothing.</summary>
        [Fact]
        public void Outer_TheComposedTrace_NeverMissesTheGround_AndAllocatesNothing()
        {
            var w = WithRidgedOuter();
            var rng = new Random(5093);
            bool Under(Vector3 p) => p.Z < w.GroundHeightAt(p.X, p.Y) - TerrainHeightGrid.EndTolerance;
            int misses = 0; float worstGraze = 0f; var rays = new System.Collections.Generic.List<(Vector3, Vector3)>();
            for (int k = 0; k < 5000; k++)
            {
                float ax = -700f + (float)rng.NextDouble() * 1100f, ay = -700f + (float)rng.NextDouble() * 1100f, bx = -700f + (float)rng.NextDouble() * 1100f, by = -700f + (float)rng.NextDouble() * 1100f;
                var a = new Vector3(ax, ay, w.GroundHeightAt(ax, ay) + 2f); var b = new Vector3(bx, by, w.GroundHeightAt(bx, by) + 2f);
                rays.Add((a, b));
                int steps = Math.Max(2, (int)(Vector3.Distance(a, b) / 0.25f)); bool brute = false; float clear = float.MaxValue;
                for (int i = 1; i < steps; i++) { var q = Vector3.Lerp(a, b, i / (float)steps); clear = MathF.Min(clear, q.Z - w.GroundHeightAt(q.X, q.Y)); if (Under(q)) brute = true; }
                bool traced = w.GroundCrosses(a, b, null);
                if (brute && !traced) misses++;
                if (traced && !brute) worstGraze = MathF.Max(worstGraze, MathF.Abs(clear));
            }
            Assert.Equal(0, misses);
            Assert.True(worstGraze <= 0.05f, $"a false block {worstGraze:0.000} m clear of the ground — not a graze");
            foreach (var (a, b) in rays) w.GroundCrosses(a, b, null);
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            foreach (var (a, b) in rays) { w.GroundCrosses(a, b, null); w.GroundCrosses(a, b, null, out _, out _); }
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - a0);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Beyond_TheApron_IsOneFunction_WithNoCrack_AndTheNavmeshSoupIsUntouched(bool withSumo)
        {
            var w = withSumo ? WithSumo() : SlopeFixture.World();
            TerrainWorldMesh.BuildApron(w, out var av, out var ai, extent: 2200f);
            Assert.NotEmpty(ai);
            int sunk = 0;
            foreach (var p in av)
            {
                float h = w.GroundHeightAt(p.X, p.Y);
                if (MathF.Abs(p.Z - h) < 1e-3f) continue;
                // the only exception: the overlap ring under the SUMO ground, sunk by exactly the drop, inside its footprint
                Assert.True(withSumo && w.Beyond!.InField(p.X, p.Y) && MathF.Abs(p.Z - (h - TerrainWorldMesh.ApronOverlapDrop)) < 1e-3f, $"({p.X}, {p.Y}): {p.Z} vs ground {h}");
                sunk++;
            }
            if (withSumo) Assert.True(sunk > 0, "the SUMO footprint's ring is drawn (sunk)"); else Assert.Equal(0, sunk);

            // relief is drawn: the apron's heights wander from the level they start at (the edge / the field), by more than 3 m somewhere
            if (!withSumo)   // (with the SUMO plane the heights vary by the plane itself; the 2 km ring rail pins the hills there too)
            {
                float E(Vector3 p) => w.Grid()!.Sample(Math.Clamp(p.X, 0f, 200f), Math.Clamp(p.Y, 0f, 200f));
                Assert.True(av.Max(p => p.Z - E(p)) - av.Min(p => p.Z - E(p)) > 3f);
            }

            // every triangle faces up, none is degenerate
            for (int i = 0; i < ai.Length; i += 3)
            {
                var a = av[ai[i]]; var b = av[ai[i + 1]]; var c = av[ai[i + 2]];
                Assert.True((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y) > 0f, "counter-clockwise from above");
            }

            // water-tight except at the terrain's edge, the outer rim and (with SUMO) the hole its footprint leaves
            static (int, int) Q(Vector3 p) => ((int)MathF.Round(p.X * 10f), (int)MathF.Round(p.Y * 10f));
            var uses = new System.Collections.Generic.Dictionary<((int, int), (int, int)), int>();
            void Edge(Vector3 a, Vector3 b) { var ka = Q(a); var kb = Q(b); var k = ka.CompareTo(kb) < 0 ? (ka, kb) : (kb, ka); uses[k] = uses.GetValueOrDefault(k) + 1; }
            for (int i = 0; i < ai.Length; i += 3) { Edge(av[ai[i]], av[ai[i + 1]]); Edge(av[ai[i + 1]], av[ai[i + 2]]); Edge(av[ai[i + 2]], av[ai[i]]); }
            float minX = av.Min(p => p.X), maxX = av.Max(p => p.X), minY = av.Min(p => p.Y), maxY = av.Max(p => p.Y);
            foreach (var (k, n) in uses)
            {
                Assert.InRange(n, 1, 2);
                if (n == 2) continue;
                float mx = (k.Item1.Item1 + k.Item2.Item1) / 20f, my = (k.Item1.Item2 + k.Item2.Item2) / 20f;
                bool onTerrainEdge = mx >= -0.2f && mx <= 200.2f && my >= -0.2f && my <= 200.2f && (MathF.Abs(mx) < 0.2f || MathF.Abs(mx - 200f) < 0.2f || MathF.Abs(my) < 0.2f || MathF.Abs(my - 200f) < 0.2f);
                bool onRim = MathF.Abs(mx - minX) < 0.2f || MathF.Abs(mx - maxX) < 0.2f || MathF.Abs(my - minY) < 0.2f || MathF.Abs(my - maxY) < 0.2f;
                bool atSumoHole = withSumo && w.Beyond!.DistanceToField(mx, my) < 2f * TerrainWorldMesh.ApronCoarseCell;
                Assert.True(onTerrainEdge || onRim || atSumoHole, $"a crack at ({mx}, {my})");
            }

            // the navmesh soup is the same with or without the beyond
            TerrainWorldMesh.Build(w, out var sv, out var si);
            TerrainWorldMesh.Build(SlopeFixture.World(), out var sv0, out var si0);
            Assert.Equal(sv0, sv);
            Assert.Equal(si0, si);
        }

        [Fact]
        public void H1_TheNavmeshSoup_FollowsTheGround_AndAFlatTerrainIsUnchanged()
        {
            var w = SlopeFixture.World();
            TerrainWorldMesh.Build(w, out var v, out var idx, cellSize: 2f);
            Assert.NotEmpty(v);
            foreach (var p in v) Assert.Equal(w.GroundHeightAt(p.X, p.Y), p.Z, 3);   // every ground vertex sits on the grid
            Assert.Contains(v, p => p.Z > 15f);                                        // the high end is really high

            var flat = TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 40, 40], "groundZ": 1.5 }, "features": [] }""");
            Assert.Null(flat.Grid());
            TerrainWorldMesh.Build(flat, out var fv, out _, cellSize: 2f);
            Assert.All(fv, p => Assert.Equal(1.5f, p.Z));
            Assert.Equal(1.5f, flat.GroundHeightAt(10f, 10f));
        }

        // ── ⭐ CE-1034 H2 (TH-D) — a hill blocks sight and fire ──────────────────────────────────────────────

        [Fact]
        public void H2_AHill_BlocksSight_AndALineOverItOrAlongTheCrestIsClear()
        {
            var w = SlopeFixture.Ridge();
            float G(float y) => w.GroundHeightAt(100f, y);
            var southEye = new Vector3(100f, 20f, G(20f) + 1.8f);
            var northEye = new Vector3(100f, 180f, G(180f) + 1.8f);
            Assert.True(w.SegmentBlocked(southEye, northEye), "two men on either side of a 10 m ridge cannot see each other");
            Assert.False(w.SegmentBlocked(southEye with { Z = 40f }, northEye with { Z = 40f }), "a line well above the crest is clear");
            Assert.False(w.SegmentBlocked(new Vector3(20f, 100f, 11.8f), new Vector3(180f, 100f, 11.8f)), "along the crest is clear");
            Assert.False(w.SegmentBlocked(new Vector3(100f, 30f, G(30f)), new Vector3(100f, 40f, G(40f) + 1.8f)), "feet on the slope are not a hill in the way");
            Assert.False(w.SegmentBlocked(new Vector3(100f, 50f, -5f), northEye), "an end under the ground is malformed, not an occluder");

            var sight = w.QuerySight(southEye, northEye);
            Assert.Contains(sight.Crossed, c => c.Kind == TerrainWorld.GroundKind && c.Transmittance == 0f);
            Assert.Equal(0f, sight.Transmittance);
            Assert.True(new TerrainWorldQuery(w).SightBlocked(southEye, northEye));
        }

        [Fact]
        public void H2_AHill_StopsARound_AndItsCrestIsTheBlastShadowsTop()
        {
            var w = SlopeFixture.Ridge();
            var a = new Vector3(100f, 20f, w.GroundHeightAt(100f, 20f) + 1.5f);
            var b = new Vector3(100f, 180f, w.GroundHeightAt(100f, 180f) + 1.5f);
            var fire = w.QueryFire(a, b);
            var ground = Assert.Single(fire, c => c.Kind == TerrainWorld.GroundKind);
            Assert.Equal(TerrainWorld.GroundResistanceMmRha, ground.ResistanceMmRha);
            Assert.InRange(ground.TopZ, SlopeFixture.RidgeTop - 0.01f, SlopeFixture.RidgeTop + 0.01f);
            // a level line 1.5 m over the ground at y = 20 (z 3.5) meets the slope where the ground reaches 3.5 — y = 35, t = 15/160
            Assert.InRange(ground.T, 0.093f, 0.095f);

            float damage = 1f, pen = 2000f;
            Assert.True(Fdp.Toolkit.Combat.TerrainPenetration.Carry(new TerrainWorldQuery(w), a, b, ref damage, ref pen, out float stopT));
            Assert.InRange(stopT, 0.093f, 0.095f);
            var traced = new System.Collections.Generic.List<Fdp.Toolkit.World.TraceCrossing>();
            new TerrainWorldQuery(w).Trace(a, b, Fdp.Toolkit.World.TracePurpose.Fire, traced);
            Assert.False(traced.Single(c => c.Kind == TerrainWorld.GroundKind).ClosedBarrier);   // a hill diffracts a blast, like a wall
        }

        [Fact]
        public void H2_TheGroundTrace_AllocatesNothing_AndAFlatTerrainHasNone()
        {
            var w = SlopeFixture.Ridge();
            var a = new Vector3(100f, 20f, 3.8f); var b = new Vector3(100f, 180f, 3.8f);
            w.SegmentBlocked(a, b);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 200; i++) w.SegmentBlocked(a, b);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

            var flat = TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [] }""");
            Assert.False(flat.SegmentBlocked(new Vector3(0, 0, 0.1f), new Vector3(200, 200, 0.1f)));
            Assert.DoesNotContain(flat.QueryFire(new Vector3(0, 0, 0.1f), new Vector3(200, 200, 0.1f)), c => c.Kind == TerrainWorld.GroundKind);
        }

        // ── ⭐ CE-1034 H3 (TH-F) — points that arrive 2-D stand on the real ground ────────────────────────────

        [Fact]
        public void H3_ARoadRoute_OverASlope_PutsItsRoadPointsOnTheGround()
        {
            var w = SlopeFixture.World();
            using var roads = new RoadsHolder(Fdp.Toolkit.Tests.Squad.TestTownRoads.Build());
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner { World = new TerrainWorldQuery(w) };
            var q = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(20f, 200f, w.GroundHeightAt(20f, 200f)),
                new Vector3(200f, 20f, w.GroundHeightAt(200f, 20f)), Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer,
                Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in q, in roads.Blob, navmesh: null, doors: null, out _));
            Assert.True(planner.Points.Count >= 3);
            foreach (var p in planner.Points) Assert.Equal(w.GroundHeightAt(p.X, p.Y), p.Z, 2);   // never at 0 on a hill
        }

        private sealed class RoadsHolder : IDisposable
        {
            public global::CarKinem.Road.RoadNetworkBlob Blob;
            public RoadsHolder(global::CarKinem.Road.RoadNetworkBlob blob) => Blob = blob;
            public void Dispose() => Blob.Dispose();
        }

        [Fact]
        public void H1_TheNavmesh_BakesOverTheSlope_AndAPathClimbsIt()
        {
            var w = SlopeFixture.World();
            var provider = new RecastNavmeshFactory().Build(w);
            Assert.NotNull(provider);
            var low = new Vector3(100f, 10f, SlopeFixture.Rise * 10f);
            var high = new Vector3(100f, 190f, SlopeFixture.Rise * 190f);
            Assert.True(provider!.PathExists(low, high), "a path must climb the 10 % slope");
            // ⭐ CE-1048 — per layer: asked with ALL layers, the infantry path alone satisfied this while the Vehicle layer was empty
            Assert.True(provider.PathExists(low, high, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry), "infantry must climb the slope");
            Assert.True(provider.PathExists(low, high, (uint)Fdp.Toolkit.Navigation.NavLayerMask.Vehicle), "vehicles must climb the slope");
        }
    
        // ── H5a — bridges: ground-relative walkables (TH-I), the buried ramp foot (TH-K), the steep-ramp warning ──

        private static string Feature(string kind, string props, string ring)
            => "{ \"type\": \"Feature\", \"properties\": { \"kind\": \"" + kind + "\"" + props + " }, \"geometry\": { \"type\": \"Polygon\", \"coordinates\": [ " + ring + " ] } }";

        [Fact]
        public void H5a_ASlabAboveGround_StandsThatHighAboveTheSlopeAtEveryVertex()
        {
            var world = SlopeFixture.World(Feature("slab", ", \"aboveGround\": 6", "[ [80, 60], [120, 60], [120, 140], [80, 140], [80, 60] ]"));
            var deck = Assert.Single(world.Walkables);
            Assert.All(deck.Vertices, v => Assert.Equal(SlopeFixture.Rise * v.Y + 6f, v.Z, 3));
            Assert.Equal(SlopeFixture.Rise * 100f + 6f, world.SurfaceZ(100f, 100f, 50f), 3);   // standing on the deck
            Assert.Equal(SlopeFixture.Rise * 100f, world.SurfaceZ(100f, 100f, SlopeFixture.Rise * 100f), 3);   // and under it
            Assert.Empty(world.Warnings);
        }

        [Fact]
        public void H5a_ARampFromTheGroundToADeck_IsBuriedAtItsFoot_SoTheSurfaceRisesWithoutAStep()
        {
            // a ramp eastwards: its west edge AT the ground (0), its east edge 4 m up — heights above the ground per vertex
            var world = SlopeFixture.World(Feature("ramp", ", \"zRef\": \"ground\"", "[ [40, 90, 0], [64, 90, 4], [64, 110, 4], [40, 110, 0], [40, 90, 0] ]"));
            var ramp = Assert.Single(world.Walkables);
            Assert.Equal(SlopeFixture.Rise * 90f - TerrainWorldParser.RampFootSink, ramp.Vertices.Min(v => v.Z), 3);   // the foot is sunk
            Assert.Equal(SlopeFixture.Rise * 90f + 4f, ramp.Vertices.Where(v => v.Y < 95f).Max(v => v.Z), 3);

            // drive east along y = 100 from the ground: every step up stays within the VEHICLE layer's 0.1 m, and it ends on the ramp
            float z = world.GroundHeightAt(30f, 100f), maxStep = 0f;
            for (float x = 30f; x <= 63f; x += 0.15f)
            {
                float next = world.SurfaceZ(x, 100f, z);
                maxStep = MathF.Max(maxStep, next - z);
                z = next;
            }
            Assert.True(maxStep < 0.1f, $"a step of {maxStep:F3} m where the ramp meets the ground");
            Assert.InRange(z, SlopeFixture.Rise * 100f + 3.6f, SlopeFixture.Rise * 100f + 4.01f);   // near the top (the sunk foot steepens it slightly)
            Assert.Empty(world.Warnings);   // 4 m over 24 m is 9.5°
        }

        [Fact]
        public void H5a_ARampTooSteepForVehicles_LoadsWithAWarning_AndAbsoluteHeightsAreUnchanged()
        {
            var steep = SlopeFixture.World(Feature("ramp", ", \"zRef\": \"ground\"", "[ [40, 90, 0], [48, 90, 6], [48, 110, 6], [40, 110, 0], [40, 90, 0] ]"));
            Assert.Contains(steep.Warnings, w => w.Contains("steeper than the vehicle navmesh"));
            // ⭐ CE-5056 ④ — a flight of STEPS (the importer's entrance steps) is for feet: the same slope warns nothing
            var steps = SlopeFixture.World(Feature("ramp", ", \"zRef\": \"ground\", \"steps\": true", "[ [40, 90, 0], [48, 90, 6], [48, 110, 6], [40, 110, 0], [40, 90, 0] ]"));
            Assert.DoesNotContain(steps.Warnings, w => w.Contains("steeper than the vehicle navmesh"));
            Assert.Single(steps.Walkables);

            var absolute = SlopeFixture.World(Feature("slab", ", \"z\": 30", "[ [80, 60], [120, 60], [120, 140], [80, 140], [80, 60] ]"));
            Assert.All(Assert.Single(absolute.Walkables).Vertices, v => Assert.Equal(30f, v.Z, 3));
        }
    
        // ── H5b — the navmesh on a bridge (TH-K): the deck AND the ground under it, the ramp feet joined, both layers ──

        /// <summary>An east–west overpass on the slope: a deck 6 m above the ground (x 80–120), a 30 m ramp each side, 10 m wide.</summary>
        internal static TerrainWorld Overpass() => SlopeFixture.World(string.Join(", ",
            Feature("slab", ", \"aboveGround\": 6", "[ [80, 95], [120, 95], [120, 105], [80, 105], [80, 95] ]"),
            Feature("ramp", ", \"zRef\": \"ground\"", "[ [50, 95, 0], [80, 95, 6], [80, 105, 6], [50, 105, 0], [50, 95, 0] ]"),
            Feature("ramp", ", \"zRef\": \"ground\"", "[ [120, 95, 6], [150, 95, 0], [150, 105, 0], [120, 105, 6], [120, 95, 6] ]")));

        [Theory]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Infantry)]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Vehicle)]   // ⭐ CE-1048 — was empty on any slope until the step reached one voxel
        public void H5b_TheNavmesh_HasTheDeckAndTheGroundUnderIt_AndTheRampFeetJoinTheGround(Fdp.Toolkit.Navigation.NavLayerMask layer)
        {
            var w = Overpass();
            Assert.Empty(w.Warnings);
            var provider = new RecastNavmeshFactory { TileCache = null }.Build(w);
            Assert.NotNull(provider);
            uint mask = (uint)layer;
            float g(float x, float y) => w.GroundHeightAt(x, y);

            // ① the deck is baked: projected from just above it, a point lands ON the deck
            Assert.True(provider!.ProjectToNavmesh(new Vector3(100f, 100f, g(100f, 100f) + 6.5f), out var onDeck, mask), "no navmesh on the deck");
            Assert.InRange(onDeck.Z, g(100f, 100f) + 5.6f, g(100f, 100f) + 6.4f);
            // ② and so is the ground under it: projected from the ground, the same XY lands on the ground
            Assert.True(provider.ProjectToNavmesh(new Vector3(100f, 100f, g(100f, 100f) + 0.2f), out var under, mask), "no navmesh under the deck");
            Assert.InRange(under.Z, g(100f, 100f) - 0.4f, g(100f, 100f) + 0.4f);
            // ③ the deck is reached from the ground beyond EACH ramp — only through the buried feet
            Assert.True(provider.PathExists(onDeck, new Vector3(30f, 100f, g(30f, 100f)), mask), "the west ramp's foot does not join the ground");
            Assert.True(provider.PathExists(onDeck, new Vector3(170f, 100f, g(170f, 100f)), mask), "the east ramp's foot does not join the ground");
            // ④ and the road under the bridge passes from south to north beneath it
            Assert.True(provider.PathExists(new Vector3(100f, 60f, g(100f, 60f)), new Vector3(100f, 140f, g(100f, 140f)), mask), "no passage under the deck");
        }
    
    
        // ── H5c — roads carry their own height (TH-L): over the bridge on the deck, under it on the ground, at every join ──

        /// <summary>The overpass's roads: "Bridge Road" east–west over the deck (its nodes at the ramp feet 0, the deck ends +6), and
        /// "Under Road" north–south beneath it on the ground. Nodes: 0–5 Bridge Road west→east, 6–8 Under Road south→north.</summary>
        private static global::CarKinem.Road.RoadNetworkBlob OverpassRoads()
        {
            var b = new global::CarKinem.Road.RoadNetworkBuilder();
            var nodes = new (Vector2 P, float Up)[]
            {
                (new(20, 100), 0f), (new(50, 100), 0f), (new(80, 100), 6f), (new(120, 100), 6f), (new(150, 100), 0f), (new(180, 100), 0f),
                (new(100, 20), 0f), (new(100, 100), 0f), (new(100, 180), 0f),
            };
            foreach (var n in nodes) b.AddNode(n.P, n.Up);
            void Seg(int a, int c)
            {
                var t = nodes[c].P - nodes[a].P;
                b.AddSegment(nodes[a].P, t, nodes[c].P, t, laneWidth: 3.5f, laneCount: 2, startNodeIdx: a, endNodeIdx: c);
            }
            Seg(0, 1); Seg(1, 2); Seg(2, 3); Seg(3, 4); Seg(4, 5);
            Seg(6, 7); Seg(7, 8);
            return b.Build(cellSize: 10f, gridWidth: 20, gridHeight: 20);
        }

        [Fact]
        public void H5c_ARoadPoint_IsOnTheDeckOverTheBridge_OnTheRamp_AndOnTheGroundUnderIt()
        {
            var w = Overpass();
            var q = new TerrainWorldQuery(w);
            using var roads = new RoadsHolder(OverpassRoads());
            float deck = w.GroundHeightAt(100f, 100f) + 6f;

            var onDeck = Fdp.Toolkit.Navigation.RoadGraphRouter.NearestAccess(roads.Blob, new Vector2(100f, 100.5f), 1f);
            Assert.True(onDeck.IsValid);
            float bridgeZ = Fdp.Toolkit.Navigation.RoadHeights.At(roads.Blob, 2, 20f, new Vector2(100f, 100f), q);   // Bridge Road, mid-deck
            Assert.Equal(deck, bridgeZ, 1);
            float rampZ = Fdp.Toolkit.Navigation.RoadHeights.At(roads.Blob, 1, 15f, new Vector2(65f, 100f), q);      // half-way up the west ramp
            Assert.InRange(rampZ, w.GroundHeightAt(65f, 100f) + 2.4f, w.GroundHeightAt(65f, 100f) + 3.4f);
            float underZ = Fdp.Toolkit.Navigation.RoadHeights.At(roads.Blob, 5, 80f, new Vector2(100f, 100f), q);    // Under Road, beneath the deck
            Assert.Equal(w.GroundHeightAt(100f, 100f), underZ, 2);
        }

        /// <summary>
        /// ⭐ <c>CE-4591</c> (P-4, V-20) — a crater on a road (a bowl that does not cover its full width, so the road stays open): the road's height there is the
        /// CRATERED ground — a truck dips into it — not the node line carried over it like a bridge over a valley; the bridge's deck is unchanged.
        /// 🔴 Red-proof: drop the crater branch in <c>RoadHeights.At</c> ⇒ the road point stays at the old ground.
        /// </summary>
        [Fact]
        public void CE4591_ARoadPointOverACrater_IsOnTheCrateredGround_AndTheDeckIsUnchanged()
        {
            var w = Overpass();
            using var roads = new RoadsHolder(OverpassRoads());
            using var repo = new EntityRepository();
            repo.RegisterComponent<GroundDamage>();
            repo.SetSingletonManaged(w);
            var c = new Crater(new Vector2(102.5f, 40f), 2f, 0.8f, 0.15f, (SimInstant)0, CraterKind.Small);
            var d = new GroundDamage(); (d.CellX, d.CellY) = GroundDamages.CellOf(c.Centre); GroundDamages.Add(ref d, in c, out _);
            var e = repo.CreateEntity(); repo.AddComponent(e, d);
            var q = TerrainWorldQuery.ForView(repo, w);
            float ground = w.GroundHeightAt(102.5f, 40f);
            Assert.Equal(ground - 0.8f, Fdp.Toolkit.Navigation.RoadHeights.At(roads.Blob, 5, 20f, new Vector2(102.5f, 40f), q), 2);
            Assert.Equal(w.GroundHeightAt(100f, 100f) + 6f, Fdp.Toolkit.Navigation.RoadHeights.At(roads.Blob, 2, 20f, new Vector2(100f, 100f), q), 1);
        }

        [Fact]
        public void H5c_AUnitUnderTheBridge_SentAlongTheBridgeRoad_JoinsItOnTheDeck_AndTheUnderRoadStaysOnTheGround()
        {
            var w = Overpass();
            using var roads = new RoadsHolder(OverpassRoads());
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner { World = new TerrainWorldQuery(w) };
            float g(float x, float y) => w.GroundHeightAt(x, y);

            // standing on the ground under the deck, nearest to Bridge Road in plan: the road is joined AT THE DECK, not at his level
            var over = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(92f, 101f, g(92f, 101f)), new Vector3(178f, 100f, g(178f, 100f)),
                Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in over, in roads.Blob, navmesh: null, doors: null, out _));
            var deckPoints = planner.Points.Where(p => p.X > 82f && p.X < 118f && MathF.Abs(p.Y - 100f) < 1f).ToList();
            Assert.NotEmpty(deckPoints);
            Assert.All(deckPoints, p => Assert.InRange(p.Z, g(p.X, p.Y) + 5.5f, g(p.X, p.Y) + 6.5f));

            // the road beneath the bridge, south to north: every point on the ground, including under the deck
            var under = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(100f, 30f, g(100f, 30f)), new Vector3(100f, 170f, g(100f, 170f)),
                Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in under, in roads.Blob, navmesh: null, doors: null, out _));
            Assert.All(planner.Points, p => Assert.Equal(g(p.X, p.Y), p.Z, 1));
        }

        /// <summary>⭐ AQ104 I (R-2079) — the planner's half-metre short move is two points only on ONE level: a man on the ground under
        /// the deck sent to the point straight above him gets no two-point "path" (it would arrive at once, a floor short); his own level
        /// still gets the two points.</summary>
        [Fact]
        public void AQ104I_AShortMove_ToTheLevelAbove_IsNotTheTwoPoints()
        {
            var w = Overpass();
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner { World = new TerrainWorldQuery(w) };
            float g = w.GroundHeightAt(100f, 100f);
            var none = default(global::CarKinem.Road.RoadNetworkBlob);
            var up = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(100f, 100f, g), new Vector3(100.2f, 100f, g + 6f), Fdp.Toolkit.Navigation.RoadUse.Neutral);
            Assert.Null(planner.Plan(in up, in none, navmesh: null, doors: null, out _));   // no navmesh, no roads: no way up
            var same = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(100f, 100f, g), new Vector3(100.2f, 100f, g), Fdp.Toolkit.Navigation.RoadUse.Neutral);
            Assert.NotNull(planner.Plan(in same, in none, navmesh: null, doors: null, out _));
            Assert.Equal(2, planner.Points.Count);
        }

        [Fact]
        public void H5c_AVehicleBornOnTheBridgeRoad_StandsOnTheDeck_AndOneBesideIt_OnTheGround()
        {
            var w = Overpass();
            using var repo = new Fdp.Core.EntityRepository();
            repo.SetSingletonManaged(w);
            repo.SetSingletonManaged(new global::CarKinem.Road.RoadNetworkHolder(OverpassRoads(), takeOwnership: true));
            var query = Fdp.Toolkit.World.WorldQuery.Of(repo);
            Assert.NotNull(query);

            Assert.Equal(w.GroundHeightAt(100f, 100f) + 6f,
                global::CarKinem.Systems.VehicleCommandSystem.OnRoadHeight(repo, new Vector2(100f, 101f), query)!.Value, 1);
            Assert.Null(global::CarKinem.Systems.VehicleCommandSystem.OnRoadHeight(repo, new Vector2(60f, 140f), query));   // off any road
            repo.GetSingletonManaged<global::CarKinem.Road.RoadNetworkHolder>()!.Dispose();
        }
    
        // ── H5d — the highway-rest test terrain (U-TH5): a highway under an overpass to a drivers' rest area ──

        private static string HighwayRestFolder()
        {
            return System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "highway-rest");
        }

        internal static TerrainWorld HighwayRest()
        {
            var folder = HighwayRestFolder();
            return TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "highway-rest.world.geojson")),
                "highway-rest", TerrainAssets.ForFolder(folder));
        }

        [Fact]
        public void H5d_HighwayRest_LoadsOnItsGrid_WithTheOverpassOverTheHighway_AndNoWarnings()
        {
            var w = HighwayRest();
            Assert.NotNull(w.Grid());                                   // a real grid, not the flat bed (R-248)
            Assert.Empty(w.Warnings);                                   // both ramps within the vehicles' 20°
            Assert.Equal(3, w.Walkables.Count);                         // the deck and two ramps
            float g = w.GroundHeightAt(200f, 150f);
            Assert.Equal(g + 6f, w.SurfaceZ(200f, 150f, g + 6f), 1);    // on the deck over the highway
            Assert.Equal(g, w.SurfaceZ(200f, 150f, g), 1);              // on the highway under it
            var levels = w.SurfacesAt(200f, 150f);
            Assert.True(levels.Length >= 2, "two levels over the highway");
        }

        [Theory]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Infantry)]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Vehicle)]
        public void H5d_HighwayRest_TheNavmesh_CrossesTheHighwayByTheBridge_AndRunsAlongTheHighwayUnderIt(Fdp.Toolkit.Navigation.NavLayerMask layer)
        {
            var w = HighwayRest();
            var provider = new RecastNavmeshFactory { TileCache = null }.Build(w)!;
            uint mask = (uint)layer;
            float g(float x, float y) => w.GroundHeightAt(x, y);

            // on the deck, and the highway under it
            Assert.True(provider.ProjectToNavmesh(new Vector3(200f, 150f, g(200f, 150f) + 6.5f), out var onDeck, mask), "no navmesh on the deck");
            Assert.InRange(onDeck.Z, g(200f, 150f) + 5.6f, g(200f, 150f) + 6.4f);
            Assert.True(provider.ProjectToNavmesh(new Vector3(200f, 150f, g(200f, 150f) + 0.2f), out var under, mask), "no navmesh under the deck");
            Assert.InRange(under.Z, g(200f, 150f) - 0.4f, g(200f, 150f) + 0.4f);
            // a non-road, navmesh-navigated entity reaches the rest area from the near side THROUGH the deck (both ramps join the ground)
            Assert.True(provider.PathExists(onDeck, new Vector3(200f, 60f, g(200f, 60f)), mask), "the south ramp does not join the near side");
            Assert.True(provider.PathExists(onDeck, new Vector3(246f, 238f, g(246f, 238f)), mask), "the north ramp does not join the rest area");
            // and along the highway, under the bridge, west to east
            Assert.True(provider.PathExists(new Vector3(120f, 150f, g(120f, 150f)), new Vector3(280f, 150f, g(280f, 150f)), mask), "no passage under the deck");
        }

        [Fact]
        public void H5d_HighwayRest_TheLocalRoadGoesOverTheDeck_AndTheHighwayUnderIt()
        {
            var w = HighwayRest();
            using var roads = new RoadsHolder(global::CarKinem.Road.RoadNetworkLoader.LoadFromJson(
                System.IO.Path.Combine(HighwayRestFolder(), "roads.json")));
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner { World = new TerrainWorldQuery(w) };
            float g(float x, float y) => w.GroundHeightAt(x, y);

            var toRest = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(200f, 20f, g(200f, 20f)), new Vector3(244f, 240f, g(244f, 240f)),
                Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in toRest, in roads.Blob, navmesh: null, doors: null, out _));
            var overHighway = planner.Points.Where(p => p.Y > 140f && p.Y < 160f).ToList();
            Assert.NotEmpty(overHighway);
            Assert.All(overHighway, p => Assert.InRange(p.Z, g(p.X, p.Y) + 5.5f, g(p.X, p.Y) + 6.5f));   // on the deck

            var alongHighway = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(20f, 150f, g(20f, 150f)), new Vector3(380f, 150f, g(380f, 150f)),
                Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in alongHighway, in roads.Blob, navmesh: null, doors: null, out _));
            Assert.All(planner.Points, p => Assert.Equal(g(p.X, p.Y), p.Z, 1));                          // under it, on the ground
        }

        // ── H4 — basic-desert's ridge and wadi on a real grid (CE-3086, TH-G; §5d) ──

        internal static TerrainWorld BasicDesert()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "basic-desert");
            return TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "basic-desert.world.geojson")),
                "basic-desert", TerrainAssets.ForFolder(folder));
        }

        /// <summary>
        /// ⭐ H4 — the relief is where the design puts it, within the vehicles' 20°, and it moves NOTHING that already stood on
        /// basic-desert: the ground is 0 under every rock, the compound, and every grounded entity of every scenario on this terrain.
        /// </summary>
        [Fact]
        public void H4_BasicDesert_HasItsRidgeAndWadi_AndThePlainUnderEverythingThatStoodOnItIsUnchanged()
        {
            var w = BasicDesert();
            Assert.NotNull(w.Grid());
            Assert.Empty(w.Warnings);
            Assert.Equal(10f, w.GroundHeightAt(275f, 210f), 1);      // the crest
            Assert.Equal(-3f, w.GroundHeightAt(520f, 400f), 1);      // the wadi's bed
            Assert.Equal(0f, w.GroundHeightAt(275f, 295f), 2);       // the track, north of the ridge's foot

            // steepest ground anywhere: a 1 m probe in four directions, every 5 m
            float steepest = 0f;
            for (float x = 0; x < 600; x += 5)
            for (float y = 0; y < 600; y += 5)
            {
                float z = w.GroundHeightAt(x, y);
                steepest = MathF.Max(steepest, MathF.Max(MathF.Abs(w.GroundHeightAt(x + 1, y) - z), MathF.Abs(w.GroundHeightAt(x, y + 1) - z)));
            }
            Assert.True(MathF.Atan(steepest) * 180f / MathF.PI < 20f, $"steepest ground {MathF.Atan(steepest) * 180f / MathF.PI:F1}° — vehicles climb 20°");

            // under every feature (each vertex and its box, every 2 m)
            Assert.NotEmpty(w.Prisms);
            foreach (var b in w.Prisms.Select(pr => pr.Footprint))   // the rocks, the hut and the compound wall
            {
                float x0 = b.Min(p => p.X), x1 = b.Max(p => p.X), y0 = b.Min(p => p.Y), y1 = b.Max(p => p.Y);
                for (float x = x0; x <= x1; x += 2f)
                for (float y = y0; y <= y1; y += 2f)
                    Assert.Equal(0f, w.GroundHeightAt(x, y), 3);
            }

            // under every grounded entity of every scenario that stood on basic-desert when H4 raised its relief (§5d: "nothing that
            //   stood on basic-desert moves"). ⭐ A scenario placed AFTER H4 may stand on the ridge or in the wadi: a Z-0 entity on relief
            //   needs no special case, the motion model settles it (R-249, §4a) — 📐 ua-air-attack's column lead on the wadi bank.
            int checkedEntities = 0;
            foreach (var name in new[] { "ua-air-strike", "ua-fire-distribution", "ua-weapon-choice" })
            {
                var file = TestRepo.ScenarioFile(name);
                using var doc = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(file));
                if (!doc.RootElement.TryGetProperty("header", out var h) || !h.TryGetProperty("terrainName", out var t) || t.GetString() != "basic-desert") continue;
                foreach (var e in doc.RootElement.GetProperty("entities").EnumerateObject())
                {
                    if (!e.Value.TryGetProperty("SimTransform", out var st)) continue;
                    var p = st.GetProperty("Position");
                    if (p[2].GetSingle() != 0f) continue;                // airborne
                    float ex = p[0].GetSingle(), ey = p[1].GetSingle();
                    var (rmin, rmax, _) = w.GroundRect;
                    float dOut = MathF.Sqrt(MathF.Pow(MathF.Max(MathF.Max(rmin.X - ex, ex - rmax.X), 0f), 2) + MathF.Pow(MathF.Max(MathF.Max(rmin.Y - ey, ey - rmax.Y), 0f), 2));
                    // ⭐ CE-4122 — OUTSIDE the terrain's rectangle the ground is the hilly beyond (ua-air-strike has one tank 40 m east of the bounds): it may differ
                    //   from the plain by what the hills have faded in over that distance, never by more; inside, nothing moves.
                    float allowed = dOut == 0f ? 0.01f : BeyondGround.HillAmplitude * BeyondGround.Ramp(dOut) + 0.01f;
                    Assert.True(MathF.Abs(w.GroundHeightAt(ex, ey)) < allowed, $"{file}: {e.Name} would stand off the ground");
                    checkedEntities++;
                }
            }
            Assert.True(checkedEntities >= 10, $"only {checkedEntities} grounded entities found — the scenarios moved?");   // the 3 have them
        }

        /// <summary>
        /// ⭐ H4 — the ridge does the job a ridge is for (two men either side cannot see each other, a round between them meets the
        /// ground), yet adds no block to the weapon-choice demo's lines (U5: the Bradley to the insurgent and to the T-72).
        /// </summary>
        [Fact]
        public void H4_BasicDesert_TheRidgeHidesOneSideFromTheOther_AndLeavesTheWeaponChoiceLinesOpen()
        {
            var w = BasicDesert();
            float G(float x, float y) => w.GroundHeightAt(x, y);
            var north = new Vector3(275f, 270f, G(275f, 270f) + 1.8f);
            var south = new Vector3(275f, 150f, G(275f, 150f) + 1.8f);
            Assert.True(w.Grid()!.Crosses(north, south), "the ridge must hide one side from the other");
            Assert.False(w.Grid().Crosses(new Vector3(275f, 160f, 12f), new Vector3(275f, 260f, 12f)), "a line over the crest is clear");

            var bradley = new Vector3(100f, 520f, 2.5f);
            Assert.False(w.Grid().Crosses(bradley, new Vector3(100f, 220f, 1.6f)), "U5: the Bradley to the insurgent");
            Assert.False(w.Grid().Crosses(bradley, new Vector3(480f, 160f, 2.2f)), "U5: the Bradley to the T-72");
        }

        /// <summary>
        /// ⭐ H4 — the navmesh bakes over the ridge and through the wadi on BOTH layers (CE-1048 measured an empty vehicle layer on
        /// slopes once), and the track drapes into the wadi like a car drives it (TH-J).
        /// </summary>
        [Theory]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Infantry)]
        [InlineData(Fdp.Toolkit.Navigation.NavLayerMask.Vehicle)]
        public void H4_BasicDesert_TheNavmesh_GoesOverTheRidge_AndThroughTheWadi(Fdp.Toolkit.Navigation.NavLayerMask layer)
        {
            var w = BasicDesert();
            var provider = new RecastNavmeshFactory { TileCache = null }.Build(w)!;
            uint mask = (uint)layer;
            float g(float x, float y) => w.GroundHeightAt(x, y);

            Assert.True(provider.ProjectToNavmesh(new Vector3(275f, 210f, 10.5f), out var crest, mask), "no navmesh on the crest");
            Assert.InRange(crest.Z, 9.4f, 10.6f);
            Assert.True(provider.PathExists(new Vector3(275f, 280f, g(275f, 280f)), crest, mask), "no way up the north face");
            Assert.True(provider.PathExists(crest, new Vector3(275f, 140f, g(275f, 140f)), mask), "no way down the south face");
            Assert.True(provider.ProjectToNavmesh(new Vector3(520f, 400f, -2.5f), out var bed, mask), "no navmesh in the wadi");
            Assert.InRange(bed.Z, -3.6f, -2.4f);
            Assert.True(provider.PathExists(new Vector3(480f, 400f, 0f), new Vector3(560f, 400f, 0f), mask), "no way across the wadi");
        }

        [Fact]
        public void H4_BasicDesert_TheTrack_DipsIntoTheWadi_OnTheGround()
        {
            var w = BasicDesert();
            using var roads = new RoadsHolder(global::CarKinem.Road.RoadNetworkLoader.LoadFromJson(System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "basic-desert", "roads.json")));
            var planner = new Fdp.Toolkit.Navigation.RoutePlanner { World = new TerrainWorldQuery(w) };
            var q = new Fdp.Toolkit.Navigation.RouteQuery(new Vector3(20f, 295f, 0f), new Vector3(580f, 295f, 0f),
                Fdp.Toolkit.Navigation.RoadUse.StronglyPrefer, Fdp.Toolkit.Navigation.NavigationBackend.NavRoadGraph);
            Assert.NotNull(planner.Plan(in q, in roads.Blob, navmesh: null, doors: null, out _));
            Assert.All(planner.Points, p => Assert.Equal(w.GroundHeightAt(p.X, p.Y), p.Z, 1));
            Assert.Contains(planner.Points, p => p.X > 510f && p.X < 530f && p.Z < -2f);
        }
    
        // ── ⭐⭐ CE-5094 (sparse terrain B3 ①, DESIGN_Sparse_Terrain_Build §2, §2.1) — INSETS ───────────────────────────────────────────────────────────────────

        /// <summary>A 200 × 200 m inset of 2 m cells at <paramref name="x0"/>: flat at <paramref name="z"/>, plus <paramref name="ridgeZ"/> on a 20 m band at its centre.</summary>
        private static TerrainInset Inset(string name, float x0, float z, float ridgeZ = 0f)
        {
            int n = 101; var h = new float[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) { float x = x0 + c * 2f; h[r * n + c] = z + (MathF.Abs(x - (x0 + 100f)) <= 10f ? ridgeZ : 0f); }
            return new TerrainInset { Name = name, Min = new Vector2(x0, 0f), Max = new Vector2(x0 + 200f, 200f), Height = new TerrainHeightGrid(new Vector2(x0, 0f), 2f, n, n, h) };
        }

        /// <summary>Two insets 800 m apart (village at z 10, farm at z 30 with a 50 m ridge across it) on a flat outer at 0 (20 m cells ⇒ a 20 m seam).</summary>
        private static TerrainWorld TwoInsets()
        {
            var w = new TerrainWorld { Name = "two", BoundsMin = new Vector2(-1000f, -1000f), BoundsMax = new Vector2(2200f, 1200f), Insets = new[] { Inset("village", 0f, 10f), Inset("farm", 1000f, 30f, ridgeZ: 50f) } };
            int cols = 161, rows = 111;
            w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1000f, -1000f), 20f, cols, rows, new float[cols * rows])));
            return w;
        }

        /// <summary>
        /// ⭐ CE-5094 — each inset answers its OWN ground (exactly its grid, nothing blends inside); between them the outer; within one outer cell of an inset's edge the
        /// seam blends that inset's edge into the outer, with no step. 🔴 Red-proof: the composed ground reading only the first inset ⇒ the farm reads the outer (0).
        /// </summary>
        [Fact]
        public void Insets_EachAnswersItsOwnGround_TheOuterLiesBetween_AndTheSeamBlends()
        {
            var w = TwoInsets();
            Assert.Equal(2, w.Insets.Count);
            Assert.Equal(10f, w.GroundHeightAt(100f, 100f), 3);
            Assert.Equal(30f, w.GroundHeightAt(1050f, 100f), 3);
            Assert.Equal(80f, w.GroundHeightAt(1100f, 100f), 3);       // the farm's ridge
            Assert.Equal(0f, w.GroundHeightAt(600f, 100f), 3);         // between: the outer
            Assert.Equal(5f, w.GroundHeightAt(210f, 100f), 2);         // half a seam off the village: halfway to the outer
            Assert.Equal(10f, w.GroundHeightAt(200.01f, 100f), 1);     // no step at the edge
            Assert.Equal("farm", w.InsetAt(1100f, 50f)!.Name);
            Assert.Null(w.InsetAt(600f, 50f));
            Assert.Equal(30f, w.LowestGroundUnder(new[] { new Vector2(1010f, 10f), new Vector2(1030f, 10f), new Vector2(1030f, 30f) }), 3);
            Assert.Equal(0f, w.LowestGroundUnder(new[] { new Vector2(500f, 10f), new Vector2(520f, 10f), new Vector2(520f, 30f) }), 3);
            Assert.Equal((10f, 80f), w.GroundZRange());
            Assert.Equal(2f, w.FinestCell(5f));
        }

        /// <summary>
        /// ⭐ CE-5094 — the sight trace walks every inset it crosses: the farm's ridge hides a man beyond it from an eye in the village, 1 km away across the outer; short of
        /// the ridge the line is clear. 🔴 Red-proof: the composed trace tracing only the first inset ⇒ the ridge is never seen.
        /// </summary>
        [Fact]
        public void Insets_ARidgeInTheSecondInset_BlocksSight_FromTheFirst()
        {
            var w = TwoInsets();
            var eye = new Vector3(100f, 100f, 40f);
            Assert.True(w.GroundCrosses(eye, new Vector3(1180f, 100f, 40f), null), "the farm's 80 m ridge stands between");
            Assert.False(w.GroundCrosses(eye, new Vector3(1050f, 100f, 40f), null), "short of the ridge the line is clear");
            Assert.True(w.SegmentBlocked(eye, new Vector3(1180f, 100f, 40f)));
        }

        /// <summary>
        /// ⭐ CE-5094 — a terrain built from ONE <c>Height</c> has ONE whole-terrain inset whose rectangle is its world's ground rectangle — and a copier that widens the
        /// bounds widens it (the obstacle bake with a deck past the edge). Given BOTH a <c>Height</c> and <c>Insets</c>, the world refuses. Every copier forwards the insets.
        /// </summary>
        [Fact]
        public void Insets_OneGridIsOneWholeInset_RehomedByEveryCopier_AndBothInputsAreRefused()
        {
            var w = SlopeFixture.World();
            var only = Assert.Single(w.Insets);
            Assert.True(only.Whole);
            Assert.Equal(w.GroundRect.Min, only.Min);
            Assert.Equal(w.GroundRect.Max, only.Max);
            Assert.Same(only, w.InsetAt(-5000f, -5000f));              // it answers for every point, as the one grid always did
            var wide = new TerrainWorld { Name = "wide", BoundsMin = w.BoundsMin - new Vector2(50f), BoundsMax = w.BoundsMax + new Vector2(50f), Insets = w.Insets };
            Assert.Same(only.Height, Assert.Single(wide.Insets).Height);
            Assert.Equal(wide.GroundRect.Max, wide.Insets[0].Max);       // re-homed to the new world's rectangle
            Assert.Throws<InvalidOperationException>(() => new TerrainWorld { Name = "both", Height = only.Height, Insets = w.Insets }.Insets);

            var two = TwoInsets();
            var removed = TerrainWorldMerge.Without(two, new[] { "nothing" });
            Assert.Same(two.Insets[1].Height, removed.Insets[1].Height);
            var derived = TerrainObstacles.With(two, Array.Empty<TerrainPrism>(), null);
            Assert.Equal(2, derived.Insets.Count);
            Assert.Same(two.Insets[0].Height, derived.Insets[0].Height);
            var merged = TerrainWorldMerge.Merge(two, TerrainWorldParser.Parse("""{ "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [0, 0, 200, 200], "groundZ": 0 }, "features": [] }"""));
            Assert.Equal(new[] { "village", "farm" }, merged.Insets.Select(i => i.Name).ToArray());
            Assert.Equal(80f, merged.GroundHeightAt(1100f, 100f), 3);
        }

        /// <summary>
        /// ⭐ CE-5096 (sparse terrain B5 ②, §16 "The soup") — the OUTER soup cuts the cells under an inset's INTERIOR and keeps those across its edge (the ring lies on both
        /// meshes), and cuts every cell a water polygon OVERLAPS — an 8 m brook (y 111–119) inside one row of 20 m cells (centres at y 110, corners at 100 and 120), which no cell centre or corner touches. Its vertices are the outer
        /// posts. 🔴 Red-proof: the cut by cell centre only ⇒ the brook's cells stay.
        /// </summary>
        [Fact]
        public void OuterSoup_CutsInsetInteriorsAndEveryCellAWaterPolygonOverlaps_KeepsTheRing()
        {
            int cols = 161, rows = 111;
            var brook = new TerrainSurface { Type = TerrainSurfaceType.Water, Min = new Vector2(500f, 111f), Max = new Vector2(900f, 119f), Polygon = new[] { new Vector2(500f, 111f), new Vector2(900f, 111f), new Vector2(900f, 119f), new Vector2(500f, 119f) } };
            var w = new TerrainWorld { Name = "two+brook", BoundsMin = new Vector2(-1000f, -1000f), BoundsMax = new Vector2(2200f, 1200f),
                                       Insets = new[] { Inset("village", 0f, 10f), Inset("farm", 1000f, 30f) }, Surfaces = new[] { brook } };
            w.AttachOuter(new OuterGround(new TerrainHeightGrid(new Vector2(-1000f, -1000f), 20f, cols, rows, new float[cols * rows])));
            int C(float x) => (int)((x + 1000f) / 20f);
            Assert.True(TerrainWorldMesh.OuterCellCut(w, C(100f), C(100f)), "a cell inside the village is cut");
            Assert.False(TerrainWorldMesh.OuterCellCut(w, C(-10f), C(100f)), "the cell across the village's west edge stays (the ring)");
            Assert.False(TerrainWorldMesh.OuterCellCut(w, C(-30f), C(100f)), "a ring cell stays");
            Assert.True(TerrainWorldMesh.OuterCellCut(w, C(700f), C(105f)), "the brook's cell is cut though no centre or corner is wet");
            Assert.False(TerrainWorldMesh.OuterCellCut(w, C(700f), C(150f)), "a dry outer cell stays");
            var v = new System.Collections.Generic.List<Vector3>(); var t = new System.Collections.Generic.List<int>();
            TerrainWorldMesh.BuildOuterRegion(w, new Vector2(600f, 200f), new Vector2(640f, 240f), v, t);
            Assert.NotEmpty(t);
            Assert.All(v, p => Assert.Equal(w.Outer!.Grid.Sample(p.X, p.Y), p.Z, 4));
        }
}
}
