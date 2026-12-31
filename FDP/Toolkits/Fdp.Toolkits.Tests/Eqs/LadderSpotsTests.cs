using System;
using System.Linq;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using FDP.Eqs;
using Xunit;

namespace Fdp.Toolkit.Spatial.Eqs.Tests
{
    /// <summary>⭐ <c>CE-13374</c> (docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §10) — where a ladder reaches a man upstairs.</summary>
    public class LadderSpotsTests
    {
        private static EqsResult[] Ask(Vector3 man, float reach, out TerrainWorld w)
        {
            var assets = TerrainAssets.ForFolder(System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "bt-range"));
            w = TerrainWorldParser.Parse("""
                { "type": "FeatureCollection", "hrot": { "schemaVersion": 1, "bounds": [-40, -40, 40, 40], "groundZ": 0 }, "features": [
                  { "type": "Feature", "properties": { "kind": "building", "template": "house-2f", "label": "H", "rotation": 0 }, "geometry": { "type": "Point", "coordinates": [0, 0] } } ] }
                """, "house", assets);
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(w);
            var self = repo.CreateEntity();
            repo.AddComponent(self, new SimTransform { Position = new Vector3(-10, -10, 0), Rotation = Quaternion.Identity });
            var sensor = new EqsSensor { SearchRadius = reach, ContextSlot0 = self, ContextPoint1 = man, ContextPointMask = EqsSensor.Point1Bit };
            var results = new EqsResult[16];
            int n = new LadderSpotsGenerator().Generate(self, ref sensor, repo, results);
            return results.Take(n).ToArray();
        }

        /// <summary>
        /// The upper storey of house-2f has three windows: three places, each on the outer wall at the ground, its heading into the house, and each one a ladder there leads up onto HIS floor — by the test the
        /// climb link is built with. A short ladder reaches none; a man on the ground floor, in the open, or on the roof gets none.
        /// 🔴 Red-proofs (compiling): the heading turned the wrong way (`!= building` ⇒ `== building`) ⇒ no place at all · the wall below counts too ⇒ a window of the ground floor is an answer. ⚠ Not proved: the turn itself for a wall listed clockwise (every house template lists its walls counter-clockwise).
        /// </summary>
        [Fact]
        public void CE13374_UnderEveryWindowOfHisStorey_AndNowhereElse()
        {
            var spots = Ask(new Vector3(2.3f, 2.5f, 3f), 7f, out var w);
            Assert.Equal(3, spots.Length);
            foreach (var s in spots)
            {
                var into = TrenchSections.DecodeHeading(s.SignatureToken);
                var at = new Vector2(s.PositionX, s.PositionY);
                Assert.True(PolygonMath.Contains(w.Buildings[0].Footprint, at + into), $"{at} faces {into}: into the house");
                Assert.False(PolygonMath.Contains(w.Buildings[0].Footprint, at - into), $"{at}: on the outer wall");
                Assert.InRange(s.PositionZ, -0.1f, 0.3f);
                Assert.True(LadderLinks.TryPlaced(w, new TerrainPlacedLadder(new Vector3(at, s.PositionZ), MathF.Atan2(into.Y, into.X), LadderSpotsGenerator.LengthFor(3f - s.PositionZ), Entity.Null), out _, out var top));
                Assert.Equal(3f, top.Z, 1);
            }
            Assert.Empty(Ask(new Vector3(2.3f, 2.5f, 3f), 2f, out _));
            Assert.Empty(Ask(new Vector3(2.3f, 2.5f, 0f), 7f, out _));
            Assert.Empty(Ask(new Vector3(2.3f, 2.5f, 6f), 7f, out _));
            Assert.Empty(Ask(new Vector3(-20f, 2.5f, 0f), 7f, out _));
        }

        [Fact]
        public void CE13374_TheTemplatesIdIsItsAssets() => Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindLadderSpot.AssetId)), FindLadderSpot.BlueprintId);
    }
}
