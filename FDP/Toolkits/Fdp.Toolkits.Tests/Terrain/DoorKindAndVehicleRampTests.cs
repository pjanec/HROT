using System;
using System.Linq;
using System.Numerics;
using System.Text.Json.Nodes;
using Xunit;

namespace Fdp.Toolkit.Terrain.Tests
{
    /// <summary>
    /// ⭐ <c>CE-13291</c> / <c>CE-13293</c> (Living City S1, R-4453; 📄 docs/DESIGN_Building_Interiors.md §3m) — a door's KIND (<c>doorKind</c>: Single / Double /
    /// Garage, D-5) rides the opening and the door record and is exported for the IG (D-11); a VEHICLE ramp (<c>vehicleRamps</c>, D-13) is a stair's exact
    /// shape with a vehicle's validation (≥ 4.5 m wide, ≤ 12°, ≥ 2.4 m headroom).
    /// </summary>
    public sealed class DoorKindAndVehicleRampTests
    {
        private static string House(string groundOpenings, string groundExtra = "", float groundHeight = 3f) => $$"""
            { "type": "FeatureCollection", "features": [
              { "type": "Feature", "properties": { "kind": "building", "label": "H",
                  "building": { "footprint": [[0,0],[30,0],[30,20],[0,20]],
                    "storeys": [
                      { "height": {{groundHeight.ToString(System.Globalization.CultureInfo.InvariantCulture)}}, "walls": [
                        { "from": [0,0], "to": [30,0], "thickness": 0.3, "material": "brick", "openings": [ {{groundOpenings}} ] },
                        { "from": [30,0], "to": [30,20], "thickness": 0.3, "material": "brick" },
                        { "from": [30,20], "to": [0,20], "thickness": 0.3, "material": "brick" },
                        { "from": [0,20], "to": [0,0], "thickness": 0.3, "material": "brick" } ]{{groundExtra}} },
                      { "height": 3, "walls": [
                        { "from": [0,0], "to": [30,0], "thickness": 0.3, "material": "brick" } ] } ] } },
                "geometry": { "type": "Point", "coordinates": [100, 100] } } ] }
            """;

        private const string ThreeDoors =
            """{ "kind": "door", "at": 1, "width": 1, "doorId": "single" }, """ +
            """{ "kind": "door", "at": 4, "width": 1.8, "doorId": "double", "doorKind": "Double" }, """ +
            """{ "kind": "door", "at": 8, "width": 5, "headZ": 2.6, "doorId": "garage", "doorKind": "Garage" }, """ +
            """{ "kind": "window", "at": 20, "width": 1.2 }""";

        private static TerrainWorld Parse(string json) => TerrainWorldParser.Parse(json, "lc");

        [Fact]
        public void CE13291_DoorKind_RidesTheOpeningAndTheDoor_SingleByDefault()
        {
            var w = Parse(House(ThreeDoors));
            TerrainDoorKind KindOf(string id) => w.Doors.Single(d => d.Key.EndsWith("/" + id)).Kind;
            Assert.Equal(TerrainDoorKind.Single, KindOf("single"));
            Assert.Equal(TerrainDoorKind.Double, KindOf("double"));
            Assert.Equal(TerrainDoorKind.Garage, KindOf("garage"));
            var openings = w.Panels.SelectMany(p => p.Openings).ToList();
            Assert.Equal(TerrainDoorKind.Garage, openings.Single(o => o.DoorKey?.EndsWith("/garage") == true).DoorKind);
            Assert.Equal(TerrainDoorKind.Single, openings.Single(o => o.Kind == TerrainOpeningKind.Window).DoorKind);
        }

        [Fact]
        public void CE13291_DoorKind_OnlyOnADoor_AndOnlyTheThreeNames()
        {
            var onWindow = Assert.Throws<ArgumentException>(() => Parse(House("""{ "kind": "window", "at": 2, "width": 1, "doorKind": "Garage" }""")));
            Assert.Contains("only a door may carry a doorKind", onWindow.Message);
            var unknown = Assert.Throws<ArgumentException>(() => Parse(House("""{ "kind": "door", "at": 2, "width": 1, "doorKind": "kind" }""")));
            Assert.Contains("unknown doorKind 'kind'", unknown.Message);
        }

        /// <summary>⭐ D-11 — the IG export carries <c>doorKind</c> on every door opening (and none on a window).</summary>
        [Fact]
        public void CE13291_TheExport_CarriesDoorKind_OnEveryDoor()
        {
            var dump = (JsonObject)JsonNode.Parse(BuildingPanelDump.ToJson(Parse(House(ThreeDoors))))!;
            var openings = dump["buildings"]!.AsArray().SelectMany(b => b!["panels"]!.AsArray()).SelectMany(p => p!["openings"]!.AsArray()).ToList();
            Assert.Equal(new[] { "Single", "Double", "Garage" },
                openings.Where(o => (string)o!["kind"]! == "door").Select(o => (string)o!["doorKind"]!).ToArray());
            Assert.Null(openings.Single(o => (string)o!["kind"]! == "window")!["doorKind"]);
        }

        private const string RampFrom = """, "vehicleRamps": [ { "from": [10,10], "to": [""";

        /// <summary>⭐ D-12 / D-13 — a vehicle ramp is a stair's EXACT shape: the same walkable a stair with the same keys makes.</summary>
        [Fact]
        public void CE13293_AVehicleRamp_IsTheStairsShape()
        {
            var ramp = Parse(House("", RampFrom + """25,10], "width": 5 } ]"""));
            var stair = Parse(House("", """, "stairs": [ { "from": [10,10], "to": [25,10], "width": 5 } ]"""));
            var r = ramp.Walkables.Where(x => x.Kind == TerrainWalkableKind.Ramp).ToList();
            var s = stair.Walkables.Where(x => x.Kind == TerrainWalkableKind.Ramp).ToList();
            Assert.Single(r);
            Assert.Equal(s.Single().Vertices, r[0].Vertices);
        }

        [Fact]
        public void CE13293_AVehicleRamp_TooNarrow_TooSteep_OrTooLow_IsAnErrorNamingIt()
        {
            var narrow = Assert.Throws<ArgumentException>(() => Parse(House("", RampFrom + """25,10], "width": 4 } ]""")));
            Assert.Contains("storeys[0].vehicleRamps[0]", narrow.Message);
            Assert.Contains("narrower", narrow.Message);
            var steep = Assert.Throws<ArgumentException>(() => Parse(House("", RampFrom + """20,10], "width": 5 } ]""")));   // 3 m over 10 m = 16.7°
            Assert.Contains("steeper", steep.Message);
            var low = Assert.Throws<ArgumentException>(() => Parse(House("", RampFrom + """25,10], "width": 5 } ]""", groundHeight: 2.2f)));
            Assert.Contains("headroom", low.Message);
            // the same shape as STAIRS is no vehicle ramp and is not validated as one (stairs keep their rules)
            Parse(House("", """, "stairs": [ { "from": [10,10], "to": [20,10], "width": 1 } ]"""));
        }
    }
}
