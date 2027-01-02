using Clipper2Lib;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐ <c>CE-13304</c> (DESIGN_Terrain_From_OSM §16, R-4453) — the Living City's points of interest from OSM: nodes and polygons (a polygon's centroid), a kind from
/// SumoSharp's <c>PedPoiKind</c> vocabulary plus <c>Helipad</c>, the deciding <c>key=value</c> as <see cref="PoiFeature.Tag"/>, and the entrance node when there is one.
/// A pure function of the model; only points inside the area's bounds.
/// </summary>
public static class PoiRules
{
    private const double OnRing = 0.6;   // as BuildingRules' entrance reach

    private static readonly HashSet<string> VenueAmenities = new() { "cafe", "restaurant", "bar", "pub", "fast_food", "hospital", "clinic", "police", "fire_station", "pharmacy" };

    public static List<PoiFeature> Apply(OsmModel model, AreaBounds bounds)
    {
        var pois = new List<PoiFeature>();
        var entrances = new List<(double X, double Y)>();
        foreach (var (id, tags) in model.NodeTags)
            if (tags.TryGetValue("entrance", out var v) && v != "no" && model.Nodes.TryGetValue(id, out var p)) entrances.Add(p);
        var buildings = new List<PathD>();
        var asm = new GeometryAssembler(model);
        var footways = new List<((double X, double Y) A, (double X, double Y) B)>();
        foreach (var l in asm.Lines(t => t.TryGetValue("highway", out var h) && h is "footway" or "path" or "pedestrian"))
            for (int i = 0; i + 1 < l.Points.Count; i++) footways.Add(((l.Points[i].x, l.Points[i].y), (l.Points[i + 1].x, l.Points[i + 1].y)));
        foreach (var shape in asm.Areas(BuildingRules.IsBuildingTag))
            foreach (var region in shape.Regions) buildings.Add(region.Outer);

        foreach (var (id, tags) in model.NodeTags.OrderBy(t => t.Key))
        {
            if (Classify(tags, node: true) is not var (kind, tag) || !model.Nodes.TryGetValue(id, out var at)) continue;
            (double X, double Y)? entrance = null;
            foreach (var ring in buildings)
                if (Polygons.Contains(ring, at.X, at.Y)) { entrance = EntranceOn(ring, entrances); break; }
            Add(pois, bounds, kind, at.X, at.Y, tag, tags, entrance, tag == BenchTag ? BenchFacing(tags, at, footways) : null, tag == BenchTag ? Capacity(tags) : null);
        }
        foreach (var shape in asm.Areas(t => Classify(t, node: false) != null))
        {
            if (Classify(shape.Tags, node: false) is not var (kind, tag) || shape.Regions.Count == 0) continue;
            var ring = shape.Regions[0].Outer;
            foreach (var r in shape.Regions) if (Polygons.Area(r.Outer) > Polygons.Area(ring)) ring = r.Outer;
            var (cx, cy) = Centroid(ring);
            Add(pois, bounds, kind, cx, cy, tag, shape.Tags, EntranceOn(ring, entrances), tag == BenchTag ? BenchFacing(shape.Tags, (cx, cy), footways) : null,
                tag == BenchTag ? Capacity(shape.Tags) : null);
        }
        return pois;
    }

    /// <summary>(Kind, deciding <c>key=value</c>) of an element's tags, or null. A <c>highway=bus_stop</c> counts as a NODE only.</summary>
    public static (string Kind, string Tag)? Classify(IReadOnlyDictionary<string, string> t, bool node)
    {
        if (t.TryGetValue("amenity", out var a))
        {
            if (VenueAmenities.Contains(a)) return ("Venue", "amenity=" + a);
            if (a == "bench") return ("DwellSpot", BenchTag);
            if (a == "parking") return ("ParkingLot", "amenity=parking");
            if (a == "parking_entrance") return ("ParkingAccess", "amenity=parking_entrance");
        }
        if (t.TryGetValue("shop", out var shop) && shop != "no" && shop.Length > 0) return ("Venue", "shop=" + shop);
        if (node && t.TryGetValue("highway", out var h) && h == "bus_stop") return ("TransitStop", "highway=bus_stop");
        if (t.TryGetValue("public_transport", out var pt) && pt == "platform") return ("TransitStop", "public_transport=platform");
        if (t.TryGetValue("aeroway", out var aw) && aw == "helipad") return ("Helipad", "aeroway=helipad");
        return null;
    }

    private const string BenchTag = "amenity=bench";
    private const double FootwayReach = 5;   // a bench with no direction faces the footway within this

    // ⭐ CE-13480 — OSM's `direction` on a bench is the way its sitters look: degrees clockwise from north, or a cardinal. Without one it faces the nearest
    //   footway within reach; with neither it faces nowhere (then it is no bench spot, and nobody sits on it).
    private static (double X, double Y)? BenchFacing(IReadOnlyDictionary<string, string> tags, (double X, double Y) at,
                                                     List<((double X, double Y) A, (double X, double Y) B)> footways)
    {
        if (tags.TryGetValue("direction", out var d) && Degrees(d) is { } deg)
        {
            double r = deg * Math.PI / 180.0;
            return (R3(Math.Sin(r)), R3(Math.Cos(r)));
        }
        double best = FootwayReach * FootwayReach;
        (double X, double Y)? toward = null;
        foreach (var (a, b) in footways)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, l2 = dx * dx + dy * dy;
            double t = l2 < 1e-12 ? 0 : Math.Clamp(((at.X - a.X) * dx + (at.Y - a.Y) * dy) / l2, 0, 1);
            double px = a.X + t * dx - at.X, py = a.Y + t * dy - at.Y, q = px * px + py * py;
            if (q > 1e-4 && q <= best) { best = q; double n = Math.Sqrt(q); toward = (R3(px / n), R3(py / n)); }
        }
        return toward;
    }

    private static double? Degrees(string s)
    {
        if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) return double.IsFinite(v) ? v : null;
        int i = Array.IndexOf(Cardinals, s.Trim().ToUpperInvariant());
        return i < 0 ? null : i * 22.5;
    }

    private static readonly string[] Cardinals = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };

    private static int? Capacity(IReadOnlyDictionary<string, string> tags)
    {
        foreach (var key in new[] { "capacity", "seats" })
            if (tags.TryGetValue(key, out var s) && int.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var n) && n > 0) return n;
        return null;
    }

    private static double R3(double v) => Math.Round(v, 3, MidpointRounding.AwayFromZero);

    private static void Add(List<PoiFeature> pois, AreaBounds b, string kind, double x, double y, string tag, IReadOnlyDictionary<string, string> tags, (double X, double Y)? entrance,
                            (double X, double Y)? facing, int? capacity)
    {
        if (x < b.MinX || x > b.MaxX || y < b.MinY || y > b.MaxY) return;
        pois.Add(new PoiFeature(kind, R2(x), R2(y), tag, tags.TryGetValue("name", out var n) && n.Length > 0 ? n : null,
                                entrance is { } e ? (R2(e.X), R2(e.Y)) : null, facing, capacity));
    }

    // the first entrance node on the ring
    private static (double X, double Y)? EntranceOn(PathD ring, List<(double X, double Y)> entrances)
    {
        foreach (var (ex, ey) in entrances)
            for (int i = 0; i < ring.Count; i++)
            {
                var a = ring[i]; var b = ring[(i + 1) % ring.Count];
                double dx = b.x - a.x, dy = b.y - a.y, l2 = dx * dx + dy * dy;
                double t = l2 < 1e-12 ? 0 : Math.Clamp(((ex - a.x) * dx + (ey - a.y) * dy) / l2, 0, 1);
                double px = a.x + t * dx - ex, py = a.y + t * dy - ey;
                if (px * px + py * py <= OnRing * OnRing) return (ex, ey);
            }
        return null;
    }

    private static (double X, double Y) Centroid(PathD ring)
    {
        double area = 0, x = 0, y = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            var a = ring[i]; var b = ring[(i + 1) % ring.Count];
            double cross = a.x * b.y - b.x * a.y;
            area += cross; x += (a.x + b.x) * cross; y += (a.y + b.y) * cross;
        }
        if (Math.Abs(area) < 1e-9) return (ring.Average(p => p.x), ring.Average(p => p.y));
        return (x / (3 * area), y / (3 * area));
    }

    private static double R2(double v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
