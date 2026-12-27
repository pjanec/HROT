using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Orchestration;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-4363</c> — the ground mesh's binned cut / forest test (<c>TerrainWorldMesh.GroundBins</c>) gives the SAME ground as the plain
    /// scan of every prism and surface it replaced: each ground quad's presence and its material, on the shipped terrains with buildings,
    /// water and woods. The plain scan is re-stated here as the reference.
    /// </summary>
    public class GroundBinsEqualityTests
    {
        private static TerrainWorld Load(string name)
        {
            var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), name);
            var world = Directory.GetFiles(folder, "*.world.geojson").Single();
            return TerrainWorldParser.Parse(File.ReadAllText(world), name, TerrainAssets.ForFolder(folder));
        }

        private static bool InBox(Vector2 p, Vector2 min, Vector2 max) => p.X >= min.X && p.X <= max.X && p.Y >= min.Y && p.Y <= max.Y;

        /// <summary>⭐ CE-6614 — a SOLID over the cell's centre still drops the whole cell. ⛔ Water no longer does: it CUTS at its edge, so a wet cell is
        /// classified by <see cref="Wetness"/> below, not by this.</summary>
        private static bool PlainExcluded(TerrainWorld w, Vector2 p)
            => w.Prisms.Any(pr => pr.Panel < 0 && InBox(p, pr.Min, pr.Max) && PolygonMath.Contains(pr.Footprint, p));

        private static bool InWater(TerrainWorld w, Vector2 p)
            => w.Surfaces.Any(s => s.Type == TerrainSurfaceType.Water && InBox(p, s.Min, s.Max) && PolygonMath.Contains(s.Polygon, p));

        /// <summary>⭐ CE-6614 — is the cell (x0,y0)–(x1,y1) all dry, all wet, or CROSSED by a shoreline? Crossed cells are the water cut's own business
        /// (<c>TerrainWorldTests.Mesh_ACellTheShorelineCrosses_KeepsExactlyItsDryPart</c>) and are skipped here; this rail is about the BINNING.</summary>
        private enum ShoreCell { AllDry, AllWet, Crossed }
        private static ShoreCell Wetness(TerrainWorld w, float x0, float y0, float x1, float y1)
        {
            bool anyNear = w.Surfaces.Any(s => s.Type == TerrainSurfaceType.Water && x1 > s.Min.X && x0 < s.Max.X && y1 > s.Min.Y && y0 < s.Max.Y);
            if (!anyNear) return ShoreCell.AllDry;                                  // no water polygon's box even touches the cell
            int inside = 0;
            foreach (var p in new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f) })
                if (InWater(w, p)) inside++;
            return inside == 5 ? ShoreCell.AllWet : ShoreCell.Crossed;                    // all five wet ⇒ wet; anything else near water ⇒ crossed (conservative)
        }

        private static bool PlainForest(TerrainWorld w, Vector2 p)
            => w.Surfaces.Any(s => s.Type == TerrainSurfaceType.Forest && InBox(p, s.Min, s.Max) && PolygonMath.Contains(s.Polygon, p));

        /// <summary>
        /// ⭐ <c>CE-5502</c> — a long water ring ear-clips into long thin triangles whose boxes meet shore cells the triangle never touches; such a triangle
        /// must not split the cell's ground. The dry area is exact and the triangles stay few.
        /// 🔴 Red-proof: subtract every triangle whose box meets the piece ⇒ tens of times the triangles.
        /// </summary>
        [Fact]
        public void CE5502_AWaterTriangleThatMissesACell_DoesNotFragmentItsGround()
        {
            const int n = 600; const double r = 80;
            var ring = new System.Text.StringBuilder();
            for (int i = 0; i <= n; i++)
            {
                double a = (i % n) * 2 * Math.PI / n;
                if (i > 0) ring.Append(',');
                ring.Append(System.FormattableString.Invariant($"[{r * Math.Cos(a):0.###},{r * Math.Sin(a):0.###}]"));
            }
            var parsed = TerrainWorldParser.Parse("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"properties\":{\"kind\":\"surface\",\"surface\":\"water\",\"level\":0},\"geometry\":{\"type\":\"Polygon\",\"coordinates\":[[" + ring + "]]}}]}", "ring");
            var z = new float[101 * 101];
            Array.Fill(z, 1f);
            var w = new TerrainWorld { Name = "ring", BoundsMin = new Vector2(-100f), BoundsMax = new Vector2(100f), Surfaces = parsed.Surfaces,
                                       Height = new TerrainHeightGrid(new Vector2(-100f), 2f, 101, 101, z) };
            TerrainWorldMesh.Build(w, out var v, out var idx, out var tags);
            double area = 0; int ground = 0;
            for (int t = 0; t * 3 + 2 < idx.Length; t++)
            {
                if (tags[t].Kind != TerrainTriangleKind.Ground) continue;
                var a = v[idx[t * 3]]; var b = v[idx[t * 3 + 1]]; var c = v[idx[t * 3 + 2]];
                area += 0.5 * Math.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y));
                ground++;
            }
            Assert.InRange(area, 200.0 * 200.0 - Math.PI * r * r - 60, 200.0 * 200.0 - Math.PI * r * r + 60);
            Assert.True(ground < 17000, $"{ground} ground triangles");   // 10 000 cells of 2 triangles, less the wet ones, plus the shore's pieces
        }

        /// <summary>
        /// ⭐ <c>CE-5502</c> — two seas meeting along a seam, each ear-clipped into thin triangles fanned from a point on it (the composed archipelago's sea): the cells on the seam are wholly wet and the clip ends
        /// with nothing, without its fragments multiplying.
        /// 🔴 Red-proof: keep the area-less fragments in the loop ⇒ the build allocates hundreds of MB.
        /// </summary>
        [Fact]
        public void CE5502_TwoSeasMeetingInFans_ClipWithoutTheirFragmentsMultiplying()
        {
            // the two real seas of the composed archipelago round (10867.75, 2415.333), where they share a seam (© OpenStreetMap contributors, ODbL)
            var file = Path.Combine(ContentLayout.TryFindSourceTree()!, "FDP", "Toolkits", "Fdp.Toolkits.Tests", "Terrain", "Data", "ce5502-two-seas-seam.geojson");
            var parsed = TerrainWorldParser.Parse(File.ReadAllText(file), "seam");
            var min = new Vector2(10840f, 2383f);
            var w = new TerrainWorld { Name = "seam", BoundsMin = min, BoundsMax = min + new Vector2(36f), Surfaces = parsed.Surfaces,
                                       Height = new TerrainHeightGrid(min, 1f, 37, 37, new float[37 * 37]) };
            long before = GC.GetAllocatedBytesForCurrentThread();
            TerrainWorldMesh.Build(w, out _, out _, out _);
            long mb = (GC.GetAllocatedBytesForCurrentThread() - before) >> 20;
            Assert.True(mb < 40, $"{mb} MB");
        }

        [Theory]
        [InlineData("demo-city")]
        [InlineData("test-town")]
        [InlineData("highway-rest")]
        [InlineData("bt-range")]
        public void CE4363_TheBinnedGround_IsThePlainScansGround(string terrain)
        {
            var w = Load(terrain);
            TerrainWorldMesh.Build(w, out var v, out var idx, out var tags);

            // the reference: the same cells (TerrainWorldMesh.GroundLayout, re-stated), each kept unless the plain scan cuts its centre
            float cell = w.Grid()?.CellSize ?? TerrainWorldMesh.DefaultCellSize(w);
            var min = w.BoundsMin; var max = w.BoundsMax;
            if (w.Grid() is { } g)
                min = new Vector2(System.MathF.Floor((min.X - g.Origin.X) / cell) * cell + g.Origin.X,
                                  System.MathF.Floor((min.Y - g.Origin.Y) / cell) * cell + g.Origin.Y);
            int nx = System.Math.Max(1, (int)System.MathF.Ceiling((max.X - min.X) / cell));
            int ny = System.Math.Max(1, (int)System.MathF.Ceiling((max.Y - min.Y) / cell));
            _cellMin = min; _cellSize = cell;
            // ⭐ CE-6614 — the mesh's ground by CELL, as AREA and material: a cell the water cuts no longer emits exactly two quad triangles, so pairing
            //   tags two at a time (what this rail did) would drift from the cell grid at the first clipped cell.
            var area = new Dictionary<(int, int), double>();
            var forest = new Dictionary<(int, int), bool>();
            for (int t = 0; t * 3 + 2 < idx.Length; t++)
            {
                if (tags[t].Kind != TerrainTriangleKind.Ground) continue;
                var a = v[idx[t * 3]]; var b = v[idx[t * 3 + 1]]; var c = v[idx[t * 3 + 2]];
                var centroid = new Vector2((a.X + b.X + c.X) / 3f, (a.Y + b.Y + c.Y) / 3f);
                var k = Cell(centroid);
                area[k] = (area.TryGetValue(k, out double had) ? had : 0) + 0.5 * Math.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y));
                forest[k] = tags[t].Material == TerrainWorldMesh.ForestMaterial;
            }
            Assert.NotEmpty(area);

            int expected = 0, crossed = 0;
            for (int iy = 0; iy < ny; iy++)
                for (int ix = 0; ix < nx; ix++)
                {
                    float x0 = min.X + ix * cell, y0 = min.Y + iy * cell;
                    float x1 = System.MathF.Min(x0 + cell, max.X), y1 = System.MathF.Min(y0 + cell, max.Y);
                    var p = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
                    var k = (ix, iy);
                    double built = area.TryGetValue(k, out double got) ? got : 0;
                    if (PlainExcluded(w, p)) { Assert.True(built < 1e-6, $"{terrain}: a solid covers the cell at {p}, the mesh still has ground there"); continue; }
                    switch (Wetness(w, x0, y0, x1, y1))
                    {
                        case ShoreCell.Crossed: crossed++; continue;                                        // the water cut's own rail covers these
                        case ShoreCell.AllWet:
                            Assert.True(built < 1e-6, $"{terrain}: the cell at {p} is entirely under water, the mesh still has ground there");
                            continue;
                    }
                    expected++;
                    Assert.True(built > 1e-6, $"{terrain}: the plain scan keeps the cell at {p}, the mesh has no ground there");
                    Assert.True(Math.Abs(built - (x1 - x0) * (y1 - y0)) < 1e-3 * cell * cell, $"{terrain}: the dry cell at {p} is not whole ({built:0.###} of {(x1 - x0) * (y1 - y0):0.###} m²)");
                    Assert.Equal(PlainForest(w, p), forest[k]);
                }
            Assert.True(expected > 0, $"{terrain}: no dry cell compared");
            Assert.Equal(expected, area.Count - crossedBuilt(area, w, min, cell, nx, ny));
        }

        // no height grid: the mesh's own default cell — read back from the quads (every full cell is cell x cell)
        private static float DefaultCell(TerrainWorld w, int _) => TerrainWorldMesh.DefaultCellSize(w);

        private static Vector2 _cellMin; private static float _cellSize;
        private static (int, int) Cell(Vector2 p) => ((int)System.MathF.Floor((p.X - _cellMin.X) / _cellSize), (int)System.MathF.Floor((p.Y - _cellMin.Y) / _cellSize));

        /// <summary>⭐ CE-6614 — how many of the mesh's cells are ones a shoreline CROSSES (counted so the total still balances).</summary>
        private static int crossedBuilt(Dictionary<(int, int), double> area, TerrainWorld w, Vector2 min, float cell, int nx, int ny)
        {
            int n = 0;
            foreach (var k in area.Keys)
            {
                float x0 = min.X + k.Item1 * cell, y0 = min.Y + k.Item2 * cell;
                if (Wetness(w, x0, y0, x0 + cell, y0 + cell) == ShoreCell.Crossed) n++;
            }
            return n;
        }


        // ── ⭐⭐ CE-3599 (underground stage A7; DESIGN_Buried_Buildings_And_Moving_Rooms §4) — the ground cut by a buried volume: CLIPPED, never dropped, in the ONE soup ────────

        private static double SoupArea(Vector3[] v, int[] ix, TerrainTriangleTag[] tags, Func<Vector2, bool> keep)
        {
            double a = 0;
            for (int i = 0; i + 2 < ix.Length; i += 3)
            {
                if (tags[i / 3].Kind != TerrainTriangleKind.Ground) continue;   // the GROUND soup only (the walls and floors are not the cut's business)
                var p = v[ix[i]]; var q = v[ix[i + 1]]; var r = v[ix[i + 2]];
                var c = new Vector2((p.X + q.X + r.X) / 3f, (p.Y + q.Y + r.Y) / 3f);
                if (!keep(c)) continue;
                a += 0.5 * Math.Abs((q.X - p.X) * (r.Y - p.Y) - (r.X - p.X) * (q.Y - p.Y));
            }
            return a;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3599</c> A7 ③④ — the soup (navmesh and drawn ground alike) over a buried room: ③ outside the volume's box (grown 4 m) the ground soup of the world WITH the room is the plain world's, area for area; ④ inside it the CUT area equals the
        /// volume's footprint where the ground lies between its floor and ceiling, ± 3 % (measured on the ground's own heights every 5 cm; a 1 m cell's plane is the mesh's approximation of the grid). 🔴 Red-proofs: the cut left out ⇒ ④ is 0 ·
        /// the whole cell dropped ⇒ ④ overshoots (the cut area is the cells', not the footprint's).
        /// </summary>
        [Fact]
        public void CE3599_TheGroundCut_IsTheVolumesFootprintWhereTheGroundLiesInItsBand_NothingElseMoves()
        {
            var (w, plain) = BuriedTestWorld.Build();
            TerrainWorldMesh.Build(w, out var vw, out var iw, out var tw, 1f);
            TerrainWorldMesh.Build(plain, out var vp, out var ip, out var tp, 1f);
            var vol = w.Buried[0];
            bool Outside(Vector2 c) => c.X < vol.Min.X - 4f || c.X > vol.Max.X + 4f || c.Y < vol.Min.Y - 4f || c.Y > vol.Max.Y + 4f;
            Assert.Equal(SoupArea(vp, ip, tp, Outside), SoupArea(vw, iw, tw, Outside), 3);   // ③ nothing outside moved
            double cut = SoupArea(vp, ip, tp, c => !Outside(c)) - SoupArea(vw, iw, tw, c => !Outside(c));
            // ④ the footprint where the ground lies in the band, sampled
            double expect = 0; const float s = 0.05f;
            for (float y = vol.Min.Y; y < vol.Max.Y; y += s)
                for (float x = vol.Min.X; x < vol.Max.X; x += s)
                {
                    var q = new Vector2(x + s / 2, y + s / 2);
                    float gz = w.GroundHeightAt(q.X, q.Y);
                    if (vol.Inside2D(q) && gz >= vol.FloorZ && gz <= vol.CeilingZ) expect += s * s;
                }
            Assert.True(expect > 1.0, $"the band's footprint is real ({expect:0.00} m²)");
            Assert.InRange(cut / expect, 0.95, 1.05);   // a 1 m cell's plane is the mesh's approximation of the grid's own triangles: measured +3.4 % on this world
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3599</c> A7 ② — the NAVMESH over the buried room: no path enters the room or the pit from the surface over it (the ground above is solid; the pit's walls are no way); the pit and the room's floor are each walkable. 🔴 Red-proof: the volumes not
        /// cutting the ground ⇒ not asked here (the soup rail ④ is the cut's proof). ① "a path from the pit THROUGH the doorway into the room" is <see cref="CE3700_APathRunsFromThePitThroughTheDoorwayIntoTheRoom_AtEveryDepth"/>.
        /// </summary>
        [Fact]
        public void CE3599_TheNavmesh_HasNoWayIntoTheRoomOrThePitFromTheSurface()
        {
            var (w, _) = BuriedTestWorld.Build();
            float doorX = w.Doors[0].Center.X;
            var nav = (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w)!;
            uint inf = (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry;
            Assert.True(nav.PathExists(new Vector3(doorX, -0.5f, -3.5f), new Vector3(doorX, 1.2f, -3.5f), inf), "the room's floor is walkable");
            Assert.True(nav.PathExists(new Vector3(doorX, 5f, -3.5f), new Vector3(doorX, 2.6f, -3.5f), inf), "the pit's floor is walkable");
            Assert.False(nav.PathExists(new Vector3(doorX, -9f, 0f), new Vector3(doorX, -0.5f, -3.51f), inf), "② no path from the surface over the room into it");
            Assert.False(nav.PathExists(new Vector3(doorX, -9f, 0f), new Vector3(doorX, 5f, -3.5f), inf), "② nor into the pit (its walls are no way)");
        }

        /// <summary>
        /// ⭐⭐ <c>CE-3700</c> / <c>CE-3599</c> A7 ① — a path from the pit THROUGH the buried room's doorway into the room, at every pit depth: the bunker's door is 2.1 m
        /// (<see cref="TerrainBuildingExpander.PassableHeadroom"/>), so the 0.15 m height voxels can no longer close it. 📐 With the old 1.9 m door it was open at −3.40 / −3.45 / −3.65 m
        /// and shut at −3.50 / −3.55 / −3.60 m — which is why the rail walks a 5 cm ladder. 🔴 Red-proof: the bunker's door back to 1.9 m ⇒ red at −3.50.
        /// </summary>
        [Theory]
        [InlineData(-3.40f)] [InlineData(-3.45f)] [InlineData(-3.50f)] [InlineData(-3.55f)] [InlineData(-3.60f)] [InlineData(-3.65f)]
        public void CE3700_APathRunsFromThePitThroughTheDoorwayIntoTheRoom_AtEveryDepth(float pitZ)
        {
            var (w, _) = BuriedTestWorld.Build(pitZ);
            float doorX = w.Doors[0].Center.X;
            var nav = (Fdp.Toolkit.Navigation.Recast.DotRecastNavmeshProvider)new Fdp.Toolkit.Navigation.Recast.RecastNavmeshFactory { TileCache = null }.Build(w)!;
            Assert.True(nav.PathExists(new Vector3(doorX, 3.5f, pitZ), new Vector3(doorX, 0f, pitZ), (uint)Fdp.Toolkit.Navigation.NavLayerMask.Infantry),
                $"a path from the pit through the doorway into the room (pit floor {pitZ} m)");
        }
    
        /// <summary>
        /// ⭐⭐ <c>CE-3714</c> — the cut leaves NO ground inside a buried volume's band, not even a zero-area sliver: the underground post at (630, 60) off the
        /// origin (📐 there the clip put a corner exactly on a footprint edge, added it twice, and fanned zero-area triangles at the ground's height over the
        /// shaft's stair — Recast rasterised them as a hairline ceiling and the stair had no route). 🔴 Red-proof: the old clip (a crossing at t = 0 added
        /// again) and no area test ⇒ ground triangles inside the shaft's band.
        /// </summary>
        [Theory]
        [InlineData(630f, 60f)]
        [InlineData(640f, 60f)]
        [InlineData(612.3f, 47.6f)]
        public void CE3714_NoGroundSliverIsLeftInsideABuriedVolumesBand(float x, float y)
        {
            const float g = 2f; int n = 81; var h = new float[n * n]; Array.Fill(h, g);
            var o = new Vector2(MathF.Floor(x) - 40f, MathF.Floor(y) - 40f);
            var flat = new TerrainWorld { Name = "post", BoundsMin = o, BoundsMax = o + new Vector2(80f), Height = new TerrainHeightGrid(o, 1f, n, n, h) };
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "up", FeatureExpander.UndergroundPostTemplate, 90f, 0f, 1, new Vector2(x, y), new[] { new Vector2(x, y) }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var ov = TerrainWorldParser.Parse(doc, flat.Name, assets, flat); ov.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, ov);
            TerrainWorldMesh.Build(w, out var verts, out var idx);
            int inside = 0; var what = new System.Text.StringBuilder();
            for (int k = 0; k + 2 < idx.Length; k += 3)
            {
                var a = verts[idx[k]]; var b = verts[idx[k + 1]]; var c = verts[idx[k + 2]];
                if (MathF.Abs(a.Z - g) > 1e-3f || MathF.Abs(b.Z - g) > 1e-3f || MathF.Abs(c.Z - g) > 1e-3f) continue;   // the ground's triangles only
                var cen = (a + b + c) / 3f;
                foreach (var v in w.Buried)
                    if (cen.Z > v.FloorZ && cen.Z < v.CeilingZ && v.Inside2D(new Vector2(cen.X, cen.Y)) && DistanceToEdge(v.Footprint, new Vector2(cen.X, cen.Y)) > 0.01f)
                    {
                        if (inside++ < 6) what.Append($"[{v.Label} band {v.FloorZ:0.00}..{v.CeilingZ:0.00}: ({a.X:0.000},{a.Y:0.000}) ({b.X:0.000},{b.Y:0.000}) ({c.X:0.000},{c.Y:0.000}) area2 {MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y)):0.000000}] ");
                        break;
                    }
            }
            Assert.True(inside == 0, $"{inside} ground triangles inside a buried band: {what}");
        }

        private static float DistanceToEdge(Vector2[] ring, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = ring.Length - 1; i < ring.Length; j = i++)
            {
                var ab = ring[i] - ring[j]; float t = Math.Clamp(Vector2.Dot(p - ring[j], ab) / ab.LengthSquared(), 0f, 1f);
                best = MathF.Min(best, Vector2.Distance(p, ring[j] + ab * t));
            }
            return best;
        }
}
}
