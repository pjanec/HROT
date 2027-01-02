using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

/// <summary>⭐ <c>CE-13304</c> (DESIGN_Terrain_From_OSM §16) — the points of interest: every row of the mapping, the polygon centroid, the entrance node, the bounds.</summary>
public sealed class PoiRulesTests
{
    private static List<PoiFeature> Run()
        => PoiRules.Apply(OsmXmlReader.Read(Path.Combine(AppContext.BaseDirectory, "Fixtures", "pois.osm"), Fx.Bounds.Frame), Fx.Bounds);

    /// <summary>🔴 Red-proofs: a row of the mapping removed; the bounds check dropped.</summary>
    [Fact]
    public void EveryMappedKind_IsKept_AndTheUnmappedAndOutsideAreNot()
    {
        var p = Run();
        Assert.Equal(new[]
        {
            ("DwellSpot", "amenity=bench"), ("Helipad", "aeroway=helipad"), ("ParkingAccess", "amenity=parking_entrance"), ("ParkingLot", "amenity=parking"),
            ("TransitStop", "highway=bus_stop"), ("TransitStop", "public_transport=platform"), ("Venue", "amenity=cafe"), ("Venue", "amenity=hospital"), ("Venue", "shop=bakery"),
        }, p.Select(x => (x.Kind, x.Tag)).OrderBy(x => x).ToArray());
        Assert.DoesNotContain(p, x => x.X > 300);
    }

    /// <summary>A polygon's point is its centroid; the entrance is the entrance node on its ring, or — for a node inside a building — that building's; else none.
    /// 🔴 Red-proofs: no centroid (first vertex); the node-in-building entrance dropped.</summary>
    [Fact]
    public void Points_Centroids_AndEntrances()
    {
        var p = Run();
        var cafe = p.Single(x => x.Tag == "amenity=cafe");
        Assert.Equal("Kavarna", cafe.Name);
        Assert.InRange(cafe.X, 29.5, 30.5); Assert.InRange(cafe.Y, 29.5, 30.5);
        Assert.Equal((30, 20), ((int)Math.Round(cafe.Entrance!.Value.X), (int)Math.Round(cafe.Entrance!.Value.Y)));

        var hospital = p.Single(x => x.Tag == "amenity=hospital");
        Assert.Equal("City Hospital", hospital.Name);
        Assert.InRange(hospital.X, 68, 72); Assert.InRange(hospital.Y, -27, -23);
        Assert.Equal((70, -40), ((int)Math.Round(hospital.Entrance!.Value.X), (int)Math.Round(hospital.Entrance!.Value.Y)));

        var parking = p.Single(x => x.Tag == "amenity=parking");
        Assert.InRange(parking.X, -82, -78); Assert.InRange(parking.Y, 48, 52);
        Assert.Null(parking.Entrance);
        Assert.Null(p.Single(x => x.Tag == "amenity=bench").Entrance);
    }

    /// <summary>⭐ CE-13480 — a bench's `direction` (degrees or a cardinal) is the way its sitters look, else the footway within 5 m, else nowhere; `capacity` / `seats`
    /// its places; and both reach the input set and back. 🔴 Red-proofs: the direction ignored (a bench faces the footway); the writer dropping `facing`.</summary>
    [Fact]
    public void ABench_CarriesTheWayItFaces_AndItsPlaces()
    {
        const double lat = 49.022886770, lon = 15.0, m = 0.0000089932;   // about a metre of latitude
        string Node(int id, double north, double east, string tags) => FormattableString.Invariant($"<node id=\"{id}\" lat=\"{lat + north * m:F9}\" lon=\"{lon + east * m * 1.52:F9}\" version=\"1\">{tags}</node>\n");
        const string Bench = "<tag k=\"amenity\" v=\"bench\"/>";
        string osm = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<osm version=\"0.6\" generator=\"synthetic\">\n"
            + Node(1, 0, 0, Bench + "<tag k=\"direction\" v=\"90\"/><tag k=\"capacity\" v=\"4\"/>")
            + Node(2, 0, 30, Bench + "<tag k=\"direction\" v=\"SW\"/><tag k=\"seats\" v=\"2\"/>")
            + Node(3, -2, 60, Bench) + Node(4, -40, 90, Bench) + Node(10, 0, 50, "") + Node(11, 0, 70, "")
            + "<way id=\"20\" version=\"1\"><nd ref=\"10\"/><nd ref=\"11\"/><tag k=\"highway\" v=\"footway\"/></way>\n</osm>";
        string file = Path.Combine(Path.GetTempPath(), "benches-" + Guid.NewGuid().ToString("N") + ".osm");
        File.WriteAllText(file, osm);
        string set = file + ".geojson";
        try
        {
            var pois = PoiRules.Apply(OsmXmlReader.Read(file, Fx.Bounds.Frame), Fx.Bounds).OrderBy(p => p.X).ToList();
            Assert.Equal(4, pois.Count);
            Assert.Equal((1.0, 0.0), pois[0].Facing); Assert.Equal(4, pois[0].Capacity);
            Assert.Equal((-0.707, -0.707), pois[1].Facing); Assert.Equal(2, pois[1].Capacity);
            Assert.True(pois[2].Facing is { Y: > 0.99 }, "the bench 2 m south of the footway faces it");
            Assert.Null(pois[2].Capacity);
            Assert.Null(pois[3].Facing);
            GeoJsonWriter.WritePois(set, pois);
            var back = System.Text.Json.JsonDocument.Parse(File.ReadAllText(set)).RootElement.GetProperty("features").EnumerateArray().First().GetProperty("properties");
            Assert.Equal(1.0, back.GetProperty("facing")[0].GetDouble());
            Assert.Equal(4, back.GetProperty("capacity").GetInt32());
        }
        finally { File.Delete(file); File.Delete(set); }
    }
}
