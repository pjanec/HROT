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
}
