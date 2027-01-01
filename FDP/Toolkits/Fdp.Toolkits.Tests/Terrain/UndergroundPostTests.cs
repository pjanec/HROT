using System;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐⭐ <c>CE-3603</c> (underground stage B3; 📄 docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md §6.2) — the UNDERGROUND POST: the <c>underground-post</c> template's two buried storeys and a generated ENTRANCE (a shaft
    /// and a stair hut on the surface; <c>-zigzag</c>: two flights and a landing). Flat ground, the post at the origin, its entrance to the EAST (heading 90°).
    /// </summary>
    public sealed class UndergroundPostTests
    {
        private static TerrainWorld Flat(float ground, Vector2 centre = default)
        {
            int n = 61; var h = new float[n * n]; Array.Fill(h, ground);
            var o = new Vector2(MathF.Floor(centre.X) - 30f, MathF.Floor(centre.Y) - 30f);
            return new TerrainWorld { Name = "post", BoundsMin = o, BoundsMax = o + new Vector2(60f), Height = new TerrainHeightGrid(o, 1f, n, n, h) };
        }

        private static TerrainWorld Build(string template, float ground, float pad = 0f, Vector2 at = default)
        {
            var flat = Flat(ground, at);
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "up", template, 90f, pad, 1, at, new[] { at }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
        }

        /// <summary>⭐⭐ <c>CE-18138</c> — an earthwork PLACED (heading anticlockwise from north, 270 = east) is built looking where it was turned: the same parts as its recipe at the compass bearing; a
        /// clutter item keeps its own. 🔴 Red-proof: the heading passed on as it is ⇒ every east row is the WEST one.</summary>
        [Theory]
        [InlineData("underground-post", 270f, 90f)]
        [InlineData("underground-post-zigzag", 270f, 90f)]
        [InlineData("side-dugout", 270f, 90f)]
        [InlineData("foxhole", 270f, 90f)]
        [InlineData("dugout", 315f, 45f)]
        [InlineData("underground-post", 0f, 0f)]
        [InlineData("underground-post", 180f, 180f)]
        public void CE18138_APlacedEarthwork_LooksWhereItWasTurned(string template, float placed, float bearing)
        {
            var flat = Flat(2f);
            var assets = BuriedTestWorld.Assets();
            string Parts(System.Collections.Generic.IReadOnlyList<System.Text.Json.Nodes.JsonObject> p) => string.Join("\n", p.Select(o => o.ToJsonString()));
            var points = new[] { Vector2.Zero };
            string built = Parts(OverlayExpansion.Feature(new OverlayExpansion.FeatureSpec("up", TerrainFeature.Ground, template, placed, 0f, 1, Vector2.Zero, points), flat, assets, Array.Empty<string?>()));
            Assert.Equal(Parts(FeatureExpander.OfKind(TerrainFeature.Ground, "up", template, bearing, 0f, 1, Vector2.Zero, points, flat, assets, Array.Empty<string?>())), built);
            if (placed % 180f != 0f) Assert.NotEqual(Parts(FeatureExpander.OfKind(TerrainFeature.Ground, "up", template, placed, 0f, 1, Vector2.Zero, points, flat, assets, Array.Empty<string?>())), built);
        }

        private static int Index(TerrainWorld w, string suffix) => w.Buildings.ToList().FindIndex(b => b.Label!.EndsWith(suffix, StringComparison.Ordinal));

        /// <summary>⭐ ① both storeys and the hut are rooms: the post's two storeys each two indoor rooms (the inner wall's door between them), the upper ceiling 1 m under the ground, the hut's floor 0.15 m over it; THREE volumes (two storeys + the shaft), none for
        /// the hut (it stands over the ground). 🔴 Red-proof: the CE-3603 cover waiver removed ⇒ the shaft (its ceiling at the hut's floor) is refused for earth.</summary>
        [Theory]
        [InlineData(DitchPresetsAlias.Straight)]
        [InlineData(DitchPresetsAlias.Zigzag)]
        public void CE3603_ThePostsTwoStoreys_AndItsHut_AreRooms(string template)
        {
            const float ground = 2f;
            var w = Build(template, ground);
            Assert.Equal(3, w.Buried.Count);
            int post = Index(w, "/post"), entrance = Index(w, "/entrance");
            Assert.True(post >= 0 && entrance >= 0);
            var storeys = w.Buried.Where(v => v.Building == post).OrderBy(v => v.FloorZ).ToArray();
            Assert.Equal(2, storeys.Length);
            Assert.Equal(ground - 1f, storeys[1].CeilingZ, 2);                                  // 1 m of earth over the post (D-11)
            Assert.All(storeys, v => Assert.True(v.CeilingZ - v.FloorZ >= TerrainBuildingExpander.PassableHeadroom));
            var shaft = Assert.Single(w.Buried, v => v.Building == entrance);
            Assert.Equal(storeys[1].FloorZ, shaft.FloorZ, 2);                                   // the shaft starts at the upper storey's floor
            Assert.Equal(ground + FeatureExpander.PostHutStep, shaft.CeilingZ, 2);               // … and rises to the hut's floor
            var layout = BuildingLayout.Derive(w, post);
            Assert.Equal(2, layout.Rooms.Count(r => r.Indoors && r.Level == 0));
            Assert.Equal(2, layout.Rooms.Count(r => r.Indoors && r.Level == 1));
            var hut = BuildingLayout.Derive(w, entrance);
            Assert.Contains(hut.Rooms, r => r.Indoors && r.Level == 1);                          // the hut on the surface
            Assert.Contains(hut.Portals, p => p.Kind == BuildingPortalKind.Door && (p.RoomA == -1 || p.RoomB == -1));
        }

        /// <summary>⭐ ② a path from outside the hut's door AND from its top landing down both storeys to the lower storey's far (west) room — on a LADDER of ground heights AND positions (CE-3700, CE-3704, CE-3705: a passage open at one voxel
        /// alignment can be shut at the next); both variants. ⭐ (630, 60) — the scenario's — is here: CE-3714's ground slivers cut the stair there and at most positions off the origin. 🔴 Red-proofs: the hut's door 0.4 m ⇒ no route from outside; the stairs 1.0 m wide ⇒ no route at (33.55, 41.2) (measured).</summary>
        [Theory]
        [InlineData(DitchPresetsAlias.Straight, 0f, 0f, 0f)] [InlineData(DitchPresetsAlias.Straight, 0.05f, 0f, 0f)] [InlineData(DitchPresetsAlias.Straight, 0.1f, 0f, 0f)] [InlineData(DitchPresetsAlias.Straight, 0.15f, 0f, 0f)] [InlineData(DitchPresetsAlias.Straight, 2.1f, 0f, 0f)]
        [InlineData(DitchPresetsAlias.Straight, 2f, 630f, 60f)] [InlineData(DitchPresetsAlias.Straight, 2f, 12.3f, -7.6f)] [InlineData(DitchPresetsAlias.Straight, 2.05f, 33.55f, 41.2f)] [InlineData(DitchPresetsAlias.Straight, 0.1f, -20.7f, 5.35f)]
        [InlineData(DitchPresetsAlias.Zigzag, 0f, 0f, 0f)] [InlineData(DitchPresetsAlias.Zigzag, 0.05f, 0f, 0f)] [InlineData(DitchPresetsAlias.Zigzag, 0.1f, 0f, 0f)] [InlineData(DitchPresetsAlias.Zigzag, 0.15f, 0f, 0f)] [InlineData(DitchPresetsAlias.Zigzag, 2.1f, 0f, 0f)]
        [InlineData(DitchPresetsAlias.Zigzag, 2f, 630f, 60f)] [InlineData(DitchPresetsAlias.Zigzag, 2f, 12.3f, -7.6f)] [InlineData(DitchPresetsAlias.Zigzag, 2.05f, 33.55f, 41.2f)] [InlineData(DitchPresetsAlias.Zigzag, 0.1f, -20.7f, 5.35f)]
        public void CE3603_AManWalksFromTheHutsDoor_DownBothStoreys(string template, float ground, float x, float y)
        {
            var at = new Vector2(x, y);
            var w = Build(template, ground, at: at);
            int entrance = Index(w, "/entrance");
            var lower = w.Buried.Where(v => v.Building == Index(w, "/post")).OrderBy(v => v.FloorZ).First();
            var shaft = Assert.Single(w.Buried, v => v.Building == entrance);
            // the hut's door: straight — in its far (east) wall; zigzag — in its near (west) wall, the north lane
            var door = w.Doors.Single(d => d.Key.Contains("up/entrance", StringComparison.Ordinal) && d.Key.EndsWith("hut", StringComparison.Ordinal));
            var outward = template == DitchPresetsAlias.Straight ? new Vector2(1f, 0f) : new Vector2(-1f, 0f);
            var outside = door.Center + outward * 1.2f;
            var landing = door.Center - outward * 0.5f;   // just inside the door, on the hut's floor
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            uint inf = (uint)NavLayerMask.Infantry;
            var goal = new Vector3(at.X - 2f, at.Y, lower.FloorZ);
            float cost = nav.PathCost(new Vector3(outside.X, outside.Y, ground), goal, inf);
            Assert.True(cost < 80f, $"{template} at ground {ground}, ({x}, {y}): a route from outside the hut's door to the lower storey's west room: cost {cost} (shaft {shaft.FloorZ - ground:0.00}…{shaft.CeilingZ - ground:0.00})");
            float fromLanding = nav.PathCost(new Vector3(landing.X, landing.Y, shaft.CeilingZ), goal, inf);
            Assert.True(fromLanding < 80f, $"{template} at ground {ground}, ({x}, {y}): a route from inside the hut down: cost {fromLanding}");
        }

        /// <summary>⭐ ③ no sunken ring at the hut (D-4): the ground round the entrance and over the post is the natural ground, sampled; nothing of the hut stands below it but the shaft's own walls.</summary>
        [Theory]
        [InlineData(DitchPresetsAlias.Straight)]
        [InlineData(DitchPresetsAlias.Zigzag)]
        public void CE3603_TheGroundMeetsTheHut_WithNoSunkenRing(string template)
        {
            const float ground = 2f;
            var w = Build(template, ground);
            var shaft = Assert.Single(w.Buried, v => v.Building == Index(w, "/entrance"));
            for (float x = shaft.Min.X - 1.5f; x <= shaft.Max.X + 1.5f; x += 0.25f)
                foreach (float y in new[] { shaft.Min.Y - 0.6f, shaft.Min.Y - 1.5f, shaft.Max.Y + 0.6f, shaft.Max.Y + 1.5f })
                    Assert.Equal(ground, w.GroundHeightAt(x, y), 2);
            foreach (float y in new[] { -1.5f, 0f, 1.5f })
                Assert.Equal(ground, w.GroundHeightAt(shaft.Max.X + 0.6f, y), 2);
            for (float x = -3.5f; x <= 3.5f; x += 0.5f)
                Assert.Equal(ground, w.GroundHeightAt(x, 2.5f), 2);                                  // over the post: as it was
        }

        /// <summary>⭐ CE-3604 (the claim `ug-underground-post` R1 rests on) — from a man on a 3 m hill 30 m north, NO body point anywhere inside the post's two storeys, its shaft or its hut is visible (the earth, the walls, the hut's
        /// roof), while a man standing in the open 10 m east of the hut IS (the test can see). 📐 Why a rail and not only the scenario: a live observer leaves the hill within 5 s once any enemy is in his sight (even under Order.Defend) and
        /// walks to where he looks in at the hut's open door — realistic, and not this claim. 🔴 Red-proof: the hut built without walls ⇒ a man in it is seen.</summary>
        [Theory]
        [InlineData(DitchPresetsAlias.Straight)]
        [InlineData(DitchPresetsAlias.Zigzag)]
        public void CE3603_FromTheHill_NothingInsideThePostIsSeen_AManInTheOpenIs(string template)
        {
            const float g = 2f;
            int n = 121; var h = new float[n * n]; Array.Fill(h, g);
            var flat = new TerrainWorld { Name = "post", BoundsMin = new Vector2(-60f), BoundsMax = new Vector2(60f), Height = new TerrainHeightGrid(new Vector2(-60f), 1f, n, n, h) };
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "up", template, 90f, 0f, 1, Vector2.Zero, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>()).ToList();
            parts.AddRange(FeatureExpander.OfKind(TerrainFeature.Ground, "hill", "raise", 0f, 3f, 1, new Vector2(-10, 25), new[] { new Vector2(-10, 25), new Vector2(10, 25), new Vector2(10, 35), new Vector2(-10, 35) }, flat, assets, Array.Empty<string?>()));
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var ov = TerrainWorldParser.Parse(doc, flat.Name, assets, flat); ov.AttachOverlayJson(doc);
            var w = TerrainWorldMerge.Merge(flat, ov);
            var eye = new Vector3(0f, 30f, w.GroundHeightAt(0f, 30f) + 1.6f);
            var shaft = Assert.Single(w.Buried, v => v.Building == Index(w, "/entrance"));
            int seen = 0, tested = 0;
            for (float x = -3.8f; x <= shaft.Max.X - 0.2f; x += 0.4f)
                for (float y = -2.8f; y <= 2.8f; y += 0.4f)
                    for (float z = g - 5.7f; z <= g + 2.5f; z += 0.3f)
                    {
                        var p = new Vector3(x, y, z);
                        bool underground = z < w.GroundHeightAt(x, y);
                        if (underground ? !w.InVolume(p) : !(x > shaft.Min.X && x < shaft.Max.X && y > shaft.Min.Y && y < shaft.Max.Y)) continue;   // a point a man can be at: in a volume, or in the hut
                        tested++;
                        if (!w.SegmentBlocked(eye, p)) seen++;
                    }
            Assert.True(tested > 500, $"tested {tested}");
            Assert.Equal(0, seen);
            Assert.False(w.SegmentBlocked(eye, new Vector3(shaft.Max.X + 10f, 10f, g + 1.0f)), "a man in the open is seen (the rail is not blind)");
        }

        /// <summary>⭐ the waiver is narrow: the post itself (its top storey under the ground, no storey above) still demands 1 m of earth — under 0.5 m it is refused, naming the shortfall.</summary>
        [Fact]
        public void CE3603_APostUnderTooLittleEarth_IsStillRefused()
        {
            var ex = Assert.Throws<ArgumentException>(() => Build(DitchPresetsAlias.Straight, 2f, pad: 0.5f));
            Assert.Contains("shortfall", ex.Message);
        }

        private static class DitchPresetsAlias
        {
            public const string Straight = FeatureExpander.UndergroundPostTemplate, Zigzag = FeatureExpander.UndergroundPostZigzag;
        }
    }
}
