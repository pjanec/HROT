using System;
using System.Linq;
using System.Numerics;
using CarKinem.Road;
using Fdp.Core;
using Fdp.Toolkit.Spatial.Eqs;
using Fdp.Toolkit.Terrain;
using FDP.Eqs;
using Xunit;

namespace Fdp.Toolkit.Spatial.Eqs.Tests
{
    /// <summary>⭐⭐ <c>CE-13444</c> S-1 (📄 docs/designs/city-life/DESIGN_Taxi_Service.md T-5, §8) — WHERE TO GO: the one search for a trip's end, over a made map and over the shipped city.</summary>
    public sealed class TripSpotsTests
    {
        private static RoadNetworkBlob Street()
        {
            var b = new RoadNetworkBuilder();
            b.AddNode(new Vector2(0, 0)); b.AddNode(new Vector2(1000, 0));
            b.AddSegment(new Vector2(0, 0), new Vector2(1000, 0), new Vector2(1000, 0), new Vector2(1000, 0), speedLimit: 13.9f, laneWidth: 3.5f, laneCount: 2, startNodeIdx: 0, endNodeIdx: 1);
            return b.Build(cellSize: 20f, gridWidth: 60, gridHeight: 20);
        }

        private static TerrainWorld Cafes(params (float X, float Y)[] at)
            => TerrainWorldParser.Parse("""{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-50,-200,1050,200],"groundZ":0},"features":[""" + string.Join(",", at.Select(c => FormattableString.Invariant(
                $"{{\"type\":\"Feature\",\"properties\":{{\"kind\":\"poi\",\"poiKind\":\"Venue\",\"tag\":\"amenity=cafe\"}},\"geometry\":{{\"type\":\"Point\",\"coordinates\":[{c.X},{c.Y}]}}}}"))) + "]}", "c");

        /// <summary>Only the cafés in the band, each with the road point beside it; the one far from every road left out. 🔴 Red-proofs: the near end of the band ignored · the kerb not required.</summary>
        [Fact]
        public void CE13444_OnlyPlacesInTheBand_EachWithItsKerb()
        {
            using var roads = Street();
            var world = Cafes((50, 10), (400, 12), (600, -8), (500, 150), (980, 10));
            Span<TripSpot> found = new TripSpot[8];
            int n = TripSpots.Find(world, in roads, Vector2.Zero, 300f, 800f, TripSpotKinds.Venue, 7u, found);
            Assert.Equal(new[] { 400f, 600f }, found[..n].ToArray().Select(s => s.At.X).OrderBy(x => x).ToArray());
            foreach (var s in found[..n]) Assert.True(Vector2.Distance(s.Kerb, new Vector2(s.At.X, 0f)) < 3f, $"{s}");
        }

        /// <summary>The draw: one seed always the same answer, other seeds another first place. 🔴 Red-proof: the order by distance ⇒ everybody goes to the same café.</summary>
        [Fact]
        public void CE13444_TheOrderIsADraw_TheSameForOneSeed()
        {
            using var roads = Street();
            var world = Cafes(Enumerable.Range(0, 20).Select(i => (320f + i * 20f, 10f)).ToArray());
            var firsts = new System.Collections.Generic.HashSet<float>();
            for (uint seed = 1; seed <= 20; seed++)
            {
                var a = new TripSpot[4]; var b = new TripSpot[4];
                Assert.Equal(4, TripSpots.Find(world, in roads, Vector2.Zero, 300f, 800f, TripSpotKinds.Venue, seed, a));
                TripSpots.Find(world, in roads, Vector2.Zero, 300f, 800f, TripSpotKinds.Venue, seed, b);
                Assert.Equal(a, b);
                Assert.Equal(4, a.Distinct().Count());
                firsts.Add(a[0].At.X);
            }
            Assert.True(firsts.Count >= 8, $"20 askers, {firsts.Count} first choices");
        }

        /// <summary>The road is the LAST resort: answered only when nothing else is there, and only when asked for. 🔴 Red-proof: the road offered beside the cafés.</summary>
        [Theory]
        [InlineData(true, TripSpotKinds.Venue | TripSpotKinds.Road, TripSpotKinds.Venue)]
        [InlineData(false, TripSpotKinds.Venue | TripSpotKinds.Road, TripSpotKinds.Road)]
        [InlineData(false, TripSpotKinds.Venue, TripSpotKinds.None)]
        public void CE13444_ARoadPoint_OnlyWhenThereIsNoPlace(bool cafe, TripSpotKinds asked, TripSpotKinds got)
        {
            using var roads = Street();
            Span<TripSpot> found = new TripSpot[8];
            int n = TripSpots.Find(cafe ? Cafes((500, 10)) : Cafes(), in roads, Vector2.Zero, 300f, 800f, asked, 3u, found);
            if (got == TripSpotKinds.None) { Assert.Equal(0, n); return; }
            Assert.True(n > 0);
            foreach (var s in found[..n]) { Assert.Equal(got, s.Kind); Assert.InRange(s.At.Length(), 300f, 800f); }
        }

        /// <summary>⭐⭐ The SHIPPED city, which marks no cafés at all: its front doors answer, each OUTSIDE its building, within the band, a road beside it. 🔴 Red-proof: the point inside the door.</summary>
        [Fact]
        public void CE13444_TheNiceCity_AnswersWithFrontDoors()
        {
            var folder = System.IO.Path.Combine(Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!), "demo-city-green");
            var world = TerrainWorldParser.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(folder, "demo-city-green.world.geojson")), "demo-city-green", TerrainAssets.ForFolder(folder));
            using var roads = RoadNetworkLoader.LoadFromJson(System.IO.Path.Combine(folder, "roads.json"));
            var from = new Vector2(500, 395);
            Span<TripSpot> found = new TripSpot[8];
            int n = TripSpots.Find(world, in roads, from, 300f, 1500f, TripSpotKinds.Venue | TripSpotKinds.Entrance | TripSpotKinds.Road, 11u, found);
            Assert.Equal(8, n);
            foreach (var s in found[..n])
            {
                Assert.Equal(TripSpotKinds.Entrance, s.Kind);
                Assert.InRange(Vector2.Distance(s.At, from), 300f, 1500f);
                Assert.False(InsideTest.IsInside(world, s.At, out _), $"{s.At} is indoors");
                Assert.True(Vector2.Distance(s.At, s.Kerb) <= TripSpots.KerbMetres);
            }
        }

        /// <summary>⭐ Asked through EQS: pairs, readable, the band from the sensor's two radii; a split pair is no spot. The template's id is its asset's.</summary>
        [Fact]
        public void CE13444_ThroughEqs_EachPlaceIsAPair()
        {
            Assert.Equal(EqsTemplateRegistry.BlueprintIdOf(Guid.Parse(FindTripSpots.AssetId)), FindTripSpots.BlueprintId);
            using var repo = new EntityRepository();
            repo.RegisterComponent<SimTransform>();
            repo.SetSingletonManaged(Cafes((400, 12), (600, -8), (50, 10)));
            repo.SetSingletonManaged(new RoadNetworkHolder(Street(), takeOwnership: true));
            try
            {
                var self = repo.CreateEntity();
                repo.AddComponent(self, new SimTransform { Position = Vector3.Zero, Rotation = Quaternion.Identity });
                var sensor = new EqsSensor { SearchRadius = 800f, KeepOutRadius = 300f, ContextSlot0 = self, ContextPointMask = EqsSensor.Point1Bit };
                var t = FindTripSpots.Build(null!);
                var c = new EqsResult[t.MaxCandidates];
                int n = t.Generator.Generate(self, ref sensor, repo, c);
                Assert.Equal(6, n);   // two places, each with its kerb; then the road point where he starts and where he waits beside it
                Assert.True(EqsTripSpot.TryStart(c.AsSpan(0, n), out var start, out var wait));
                Assert.True(start.Length() < 6f, $"his own kerb: {start}");
                Assert.False(EqsTripSpot.TryStart(c.AsSpan(0, 5), out _, out _));
                Assert.False(EqsTripSpot.TryRead(c.AsSpan(0, n), 3, out _, out _, out _));   // a kerb and the start are no spot
                Assert.False(EqsTripSpot.TryRead(c.AsSpan(0, n), 4, out _, out _, out _));
                for (int i = 0; i < 4; i += 2)
                {
                    Assert.True(EqsTripSpot.TryRead(c.AsSpan(0, n), i, out var kind, out var at, out var kerb));
                    Assert.Equal(TripSpotKinds.Venue, kind);
                    Assert.True(MathF.Sign(kerb.Y) == MathF.Sign(at.Y) && MathF.Abs(kerb.Y) < 4f && MathF.Abs(kerb.X - at.X) < 3f);   // at its own side of the street
                }
                Assert.False(EqsTripSpot.TryRead(c.AsSpan(0, n), 1, out _, out _, out _));
            }
            finally { repo.GetSingletonManaged<RoadNetworkHolder>()!.Dispose(); }
        }

        /// <summary>⭐ He waits beside the road, on his own side, clear of ALL its lanes, however many. 🔴 Red-proof: a fixed distance from the middle line ⇒ he stands in the outer lane of the wide street.</summary>
        [Theory]
        [InlineData(3.5f, 2, 8f)]
        [InlineData(3.2f, 4, -9f)]
        [InlineData(3.2f, 6, 2f)]   // he stands on the road itself: off it, to his side
        public void CE13444_HeWaitsClearOfTheLanes_OnHisOwnSide(float laneWidth, int lanes, float y)
        {
            float half = laneWidth * lanes / 2f;
            var w = TripSpots.WaitingPlace(new Vector2(30f, y), new Vector2(30f, 0f), half);
            Assert.Equal(30f, w.X, 3);
            Assert.Equal(MathF.Sign(y), MathF.Sign(w.Y));
            Assert.InRange(MathF.Abs(w.Y), half + 1f, half + 2f);
            var stop = TripSpots.KerbSide(new Vector2(30f, y), new Vector2(30f, 0f), half);   // and the car stops in the lanes of his side
            Assert.Equal(MathF.Sign(y), MathF.Sign(stop.Y));
            Assert.InRange(MathF.Abs(stop.Y), half * 0.5f, half);
        }
    }
}
