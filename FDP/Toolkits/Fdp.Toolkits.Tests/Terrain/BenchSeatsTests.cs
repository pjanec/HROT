using System;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkits.Tests.Terrain
{
    /// <summary>⭐ <c>CE-13406</c> (City Pattern Of Life §11) — a bench in the terrain: what is read, what counts as a bench, and where people sit on it.</summary>
    public sealed class BenchSeatsTests
    {
        private static TerrainPoi[] Parse(string pois) => TerrainWorldParser.Parse(
            """{"type":"FeatureCollection","hrot":{"schemaVersion":1,"bounds":[-40,-40,40,40],"groundZ":0},"features":[""" + pois + "]}", "benches").Pois.ToArray();

        private static string Poi(string more, string kind = "DwellSpot", string tag = "amenity=bench")
            => "{\"type\":\"Feature\",\"properties\":{\"kind\":\"poi\",\"poiKind\":\"" + kind + "\",\"tag\":\"" + tag + "\"" + more + "},\"geometry\":{\"type\":\"Point\",\"coordinates\":[10,20]}}";

        /// <summary>🔴 Red-proofs: the parser dropping the facing · the capacity.</summary>
        [Fact]
        public void CE13406_ABench_IsReadWithItsFacingAndCapacity_AndWithoutAFacingItHasNoPlaces()
        {
            var pois = Parse(Poi(",\"facing\":[0,1],\"capacity\":2") + "," + Poi("") + "," + Poi(",\"facing\":[1,0]"));
            Assert.Equal((new Vector2(0, 1), 2), (pois[0].Facing!.Value, pois[0].Capacity!.Value));
            Assert.Null(pois[1].Facing);
            Assert.Null(pois[1].Capacity);
            Assert.Equal(new[] { 2, 0, BenchSeats.DefaultCapacity }, pois.Select(BenchSeats.Count).ToArray());
        }

        /// <summary>🔴 Red-proofs: places not centred · the front behind the bench.</summary>
        [Fact]
        public void CE13406_ThePlaces_LieAlongTheBench_CentredOnIt_AndTheFrontIsAheadOfEach()
        {
            var bench = Parse(Poi(",\"facing\":[0,2],\"capacity\":3"))[0];
            var places = Enumerable.Range(0, 3).Select(i => BenchSeats.Place(bench, i)).ToArray();
            Assert.Equal(new Vector2(10, 20), places[1]);
            Assert.Equal(BenchSeats.SpacingM, Vector2.Distance(places[0], places[1]), 4);
            Assert.Equal(BenchSeats.SpacingM * 2, Vector2.Distance(places[0], places[2]), 4);
            Assert.All(places, p => Assert.Equal(20f, p.Y, 4));
            for (int i = 0; i < 3; i++) Assert.True(Vector2.Distance(BenchSeats.Front(bench, i), places[i] + new Vector2(0, BenchSeats.FrontM)) < 1e-4f);
        }

        /// <summary>Only a dwell spot tagged as a bench is one; the other kinds keep SumoSharp's names and order. 🔴 Red-proof: the tag not asked.</summary>
        [Fact]
        public void CE13406_OnlyABenchIsABench_AndTheKindsAreSumoSharps()
        {
            var pois = Parse(Poi(",\"facing\":[0,1]") + "," + Poi(",\"facing\":[0,1]", tag: "leisure=picnic_table") + "," + Poi(",\"facing\":[0,1]", kind: "Venue") + "," + Poi("", kind: "Helipad"));
            Assert.Equal(new SpotKind?[] { SpotKind.Bench, SpotKind.DwellSpot, SpotKind.Venue, null }, pois.Select(ActivitySpots.KindOf).ToArray());
            Assert.Equal(new[] { "BuildingEntrance", "Venue", "DwellSpot", "TransitStop", "ParkingAccess", "ParkingLot", "Park", "Bench" }, Enum.GetNames<SpotKind>());
        }
    }
}
