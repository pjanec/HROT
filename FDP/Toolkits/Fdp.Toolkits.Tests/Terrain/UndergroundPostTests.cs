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
        private static TerrainWorld Flat(float ground)
        {
            int n = 61; var h = new float[n * n]; Array.Fill(h, ground);
            return new TerrainWorld { Name = "post", BoundsMin = new Vector2(-30f), BoundsMax = new Vector2(30f), Height = new TerrainHeightGrid(new Vector2(-30f), 1f, n, n, h) };
        }

        private static TerrainWorld Build(string template, float ground, float pad = 0f)
        {
            var flat = Flat(ground);
            var assets = BuriedTestWorld.Assets();
            var parts = FeatureExpander.OfKind(TerrainFeature.Ground, "up", template, 90f, pad, 1, Vector2.Zero, new[] { Vector2.Zero }, flat, assets, Array.Empty<string?>());
            string doc = OverlayExpansion.WorldDocument(flat, parts).ToJsonString();
            var overlay = TerrainWorldParser.Parse(doc, flat.Name, assets, flat.Height);
            overlay.AttachOverlayJson(doc);
            return TerrainWorldMerge.Merge(flat, overlay);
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

        /// <summary>⭐ ② a path from outside the hut's door down both storeys to the lower storey's far (west) room — on a LADDER of ground heights (CE-3700, CE-3704: a passage open at one voxel alignment can be shut at the next); both variants.
        /// 🔴 Red-proof: the hut's door closed off (no opening) ⇒ no route.</summary>
        [Theory]
        [InlineData(DitchPresetsAlias.Straight, 0f)] [InlineData(DitchPresetsAlias.Straight, 0.05f)] [InlineData(DitchPresetsAlias.Straight, 0.1f)] [InlineData(DitchPresetsAlias.Straight, 0.15f)] [InlineData(DitchPresetsAlias.Straight, 2.1f)]
        [InlineData(DitchPresetsAlias.Zigzag, 0f)] [InlineData(DitchPresetsAlias.Zigzag, 0.05f)] [InlineData(DitchPresetsAlias.Zigzag, 0.1f)] [InlineData(DitchPresetsAlias.Zigzag, 0.15f)] [InlineData(DitchPresetsAlias.Zigzag, 2.1f)]
        public void CE3603_AManWalksFromTheHutsDoor_DownBothStoreys(string template, float ground)
        {
            var w = Build(template, ground);
            int entrance = Index(w, "/entrance");
            var lower = w.Buried.Where(v => v.Building == Index(w, "/post")).OrderBy(v => v.FloorZ).First();
            var shaft = Assert.Single(w.Buried, v => v.Building == entrance);
            // the hut's door: straight — in its far (east) wall; zigzag — in its near (west) wall, the north lane
            var door = w.Doors.Single(d => d.Key.Contains("up/entrance", StringComparison.Ordinal) && d.Key.EndsWith("hut", StringComparison.Ordinal));
            var outward = template == DitchPresetsAlias.Straight ? new Vector2(1f, 0f) : new Vector2(-1f, 0f);
            var outside = door.Center + outward * 1.2f;
            var nav = new RecastNavmeshFactory { Layers = NavLayerMask.Infantry, TileCache = null }.Build(w)!;
            uint inf = (uint)NavLayerMask.Infantry;
            float cost = nav.PathCost(new Vector3(outside.X, outside.Y, ground), new Vector3(-2f, 0f, lower.FloorZ), inf);
            Assert.True(cost < 80f, $"{template} at ground {ground}: a route from the hut's door to the lower storey's west room: cost {cost} (shaft {shaft.FloorZ - ground:0.00}…{shaft.CeilingZ - ground:0.00})");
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
