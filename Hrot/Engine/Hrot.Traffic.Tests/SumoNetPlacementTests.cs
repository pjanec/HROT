using Fdp.Core;
using Fdp.Toolkit.Terrain;
using Hrot.Map.Common.Services;
using Hrot.Traffic;
using Sim.Ingest;
using Fdp.Modules.Geographic.Transforms;

namespace Hrot.Traffic.Tests;

/// <summary>
/// AQ93 E1 / E1b (R-4025, R-4052) — where a SUMO net sits on the terrain, and that it rides the terrain load (R-4021).
/// </summary>
public sealed class SumoNetPlacementTests
{
    // ── UTM ──────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void Utm_TheCentralMeridianOnTheEquator_IsTheFalseEasting()
    {
        var (lat, lon) = Utm.ToGeodetic(500000.0, 0.0, zone: 33, south: false);
        Assert.Equal(0.0, lat, 9);
        Assert.Equal(15.0, lon, 9);
    }

    [Theory]
    [InlineData(52.52, 13.405, 33, false)]   // Berlin
    [InlineData(46.2, 6.14, 32, false)]      // Geneva (SumoSharp's georef fixture zone)
    [InlineData(-33.87, 151.21, 56, true)]   // Sydney
    [InlineData(-22.95, -42.10, 23, true)]   // CE-4372: south, 2.9° from zone 23's central meridian (-45°), just inside its east edge
    public void Utm_RoundTrips_ToWellUnderAMillimetre(double lat, double lon, int zone, bool south)
    {
        var (e, n) = Utm.FromGeodetic(lat, lon, zone, south);
        var (lat2, lon2) = Utm.ToGeodetic(e, n, zone, south);
        Assert.Equal(lat, lat2, 8);    // 1e-8 deg ≈ 1 mm
        Assert.Equal(lon, lon2, 8);
    }

    /// <summary>⭐ CE-4372 — an OSM box (≤ 6 km) uses its CENTRE's zone, so a box centred on a zone edge has a corner ≈ 3.04° from the
    /// central meridian. Measured: the round trip is 0.47 mm there (0.29 mm on the meridian, 0.66 mm at 3.2°, 2.8 mm at 4°) — asserted in
    /// METRES, because an 8-decimal degree comparison rounds across its own boundary at that size.</summary>
    [Theory]
    [InlineData(50.03, 18.04, 33, false)]    // north, past zone 33's east edge (18°)
    [InlineData(-22.95, -48.04, 23, true)]   // south, past zone 23's west edge (-48°)
    public void Utm_AtTheFarCornerOfABoxOnAZoneEdge_RoundTripsUnderAMillimetre(double lat, double lon, int zone, bool south)
    {
        var (e, n) = Utm.FromGeodetic(lat, lon, zone, south);
        var (lat2, lon2) = Utm.ToGeodetic(e, n, zone, south);
        double metres = Math.Sqrt(Math.Pow((lat2 - lat) * 110_574.0, 2) + Math.Pow((lon2 - lon) * 111_320.0 * Math.Cos(lat * Math.PI / 180), 2));
        Assert.True(metres < 0.001, $"round trip {metres * 1000:0.000} mm");
    }

    [Theory]
    [InlineData("+proj=utm +zone=32 +ellps=WGS84 +datum=WGS84 +units=m +no_defs", 32, false)]
    [InlineData("+proj=utm +zone=56 +south +ellps=WGS84", 56, true)]
    public void Utm_ParsesTheProjString(string proj, int zone, bool south)
    {
        Assert.True(Utm.TryParseProj(proj, out var z, out var s));
        Assert.Equal(zone, z);
        Assert.Equal(south, s);
    }

    [Theory]
    [InlineData("!")]
    [InlineData("+proj=merc +ellps=WGS84")]
    [InlineData("")]
    public void Utm_RefusesAnythingElse(string proj) => Assert.False(Utm.TryParseProj(proj, out _, out _));

    // ── placement ────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void E1b_ANonGeoreferencedNet_IsPlacedByTheAnchor()
    {
        var net = NetworkParser.Parse(DemoCityNet());
        var place = SumoNetPlacement.For(net, new TerrainSumoNet("demo-city.net.xml", 2200, 2200), TerrainGeoFrame.Of(new TerrainGeoOrigin(52.52, 13.405, 0)));

        Assert.False(place.IsGeoreferenced);
        Assert.Equal((150.0, -50.0), place.ToLocal(2350.0, 2150.0));
    }

    /// <summary>⭐ CE-1475 (R-4221) — a UTM net's location element, its numbers written culture-NEUTRAL: on a Czech Windows a plain interpolation wrote
    /// <c>-391779,259</c> and the parser read four numbers for two. ⛔ The fix is the output — the parser stays strict.</summary>
    private static string UtmNetXml(double e, double n, int zone)
        => FormattableString.Invariant($"<net><location netOffset=\"{-e:R},{-n:R}\" convBoundary=\"0,0,1,1\" origBoundary=\"\" projParameter=\"+proj=utm +zone={zone} +ellps=WGS84\"/></net>");

    /// <summary>⭐ CE-1475 — the E1 placement under <c>cs-CZ</c> (the user's machine). 🔴 Red-proof: <see cref="UtmNetXml"/> as a plain <c>$"…"</c> ⇒ a decimal
    /// comma ⇒ the net's offset is misread ⇒ red.</summary>
    [Fact]
    public void CE1475_AUtmNet_IsPlacedTheSame_UnderACzechCulture()
    {
        var was = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("cs-CZ");
            var (e, n) = Utm.FromGeodetic(52.52, 13.405, 33, false);
            var place = SumoNetPlacement.For(NetworkParser.ParseXml(UtmNetXml(e, n, 33)), new TerrainSumoNet("x.net.xml", 0, 0), TerrainGeoFrame.Of(new TerrainGeoOrigin(52.52, 13.405, 0)));
            Assert.True(place.IsGeoreferenced);
            var (x0, y0) = place.ToLocal(0, 0);
            Assert.Equal(0.0, x0, 2);
            Assert.Equal(0.0, y0, 2);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = was; }
    }

    [Fact]
    public void E1_AUtmNet_IsPlacedThroughTheTerrainOrigin()
    {
        // A net whose (0, 0) is the UTM point of the terrain origin must place (0, 0) at local (0, 0), and 100 m of UTM
        // easting at ~100 m east (UTM scale and grid convergence make it not exactly 100).
        var (e, n) = Utm.FromGeodetic(52.52, 13.405, 33, false);
        string xml = UtmNetXml(e, n, 33);
        var net = NetworkParser.ParseXml(xml);
        var place = SumoNetPlacement.For(net, new TerrainSumoNet("x.net.xml", 0, 0), TerrainGeoFrame.Of(new TerrainGeoOrigin(52.52, 13.405, 0)));

        Assert.True(place.IsGeoreferenced);
        var (x0, y0) = place.ToLocal(0, 0);
        Assert.Equal(0.0, x0, 2);
        Assert.Equal(0.0, y0, 2);
        var (x1, y1) = place.ToLocal(100, 0);
        Assert.InRange(x1, 99.5, 100.5);
        Assert.InRange(Math.Abs(y1), 0.0, 3.0);
    }

    /// <summary>⭐ AQ93 §13 F5 — what SUMO is told about our bodies goes back through the exact inverse: ToNet ∘ ToLocal is the identity,
    /// for an anchored net and a UTM one.</summary>
    [Fact]
    public void F5_ToNet_InvertsToLocal_AnchoredAndUtm()
    {
        var anchored = SumoNetPlacement.For(NetworkParser.Parse(DemoCityNet()), new TerrainSumoNet("demo-city.net.xml", 2200, 2200), null);
        var (e, n) = Utm.FromGeodetic(52.52, 13.405, 33, false);
        var utm = SumoNetPlacement.For(NetworkParser.ParseXml(
                UtmNetXml(e, n, 33)),
            new TerrainSumoNet("x.net.xml", 0, 0), TerrainGeoFrame.Of(new TerrainGeoOrigin(52.52, 13.405, 0)));

        foreach (var place in new[] { anchored, utm })
            foreach (var (x, y) in new[] { (0.0, 0.0), (386.0, 386.0), (-1500.0, 720.0), (2400.0, -900.0) })
            {
                var (nx, ny) = place.ToNet(x, y);
                var (lx, ly) = place.ToLocal(nx, ny);
                Assert.Equal(x, lx, 1);   // float local frame: decimetre
                Assert.Equal(y, ly, 1);
            }
    }

    /// <summary>⭐ CE-4396 UE-c (R-4197) — a net in the node frame's OWN UTM zone is placed by a pure translation (exactly net − netOffset − (E0, N0)),
    /// a net in ANOTHER zone goes through geodetic and the node's transform, and a terrain with no geo frame refuses a georeferenced net.</summary>
    [Fact]
    public void UE_c_SameZone_IsATranslation_AnotherZone_GoesViaGeodetic_NoFrame_Refuses()
    {
        var node = UtmTransform.AtOrigin(52.52, 13.405, 0);   // zone 33 N
        var (e33, n33) = Utm.FromGeodetic(52.52, 13.405, 33, false);   // the node's own frame origin
        var same = SumoNetPlacement.For(NetworkParser.ParseXml(
            "<net><location netOffset=\"-100,-200\" convBoundary=\"0,0,1,1\" origBoundary=\"\" projParameter=\"+proj=utm +zone=33 +ellps=WGS84\"/></net>"),
            new TerrainSumoNet("x", 0, 0), node);
        Assert.Equal((1000.0 + 100 - node.E0, 2000.0 + 200 - node.N0), same.ToLocal(1000, 2000));   // exact: no geodetic round trip
        var (nx, ny) = same.ToNet(1100 - node.E0, 2200 - node.N0);
        Assert.Equal(1000.0, nx, 6); Assert.Equal(2000.0, ny, 6);
        _ = (e33, n33);

        var (e32, n32) = Utm.FromGeodetic(52.52, 13.405, 32, false);
        var other = SumoNetPlacement.For(NetworkParser.ParseXml(
            UtmNetXml(e32, n32, 32)),
            new TerrainSumoNet("x", 0, 0), node);
        var (x0, y0) = other.ToLocal(0, 0);
        Assert.True(Math.Abs(x0) < 0.01 && Math.Abs(y0) < 0.01, $"the net's origin is the terrain's origin: ({x0}, {y0})");
        var (lat, lon) = Utm.ToGeodetic(e32 + 100, n32, 32, false);
        var expected = node.ToCartesian(lat, lon, 0);
        var (x1, y1) = other.ToLocal(100, 0);
        Assert.Equal(expected.X, x1, 2); Assert.Equal(expected.Y, y1, 2);
        Assert.InRange(y1, -9, -4);   // zone 32's grid is turned against zone 33's by the difference of their convergences

        Assert.Throws<InvalidDataException>(() => SumoNetPlacement.For(NetworkParser.ParseXml(
            "<net><location netOffset=\"0,0\" convBoundary=\"0,0,1,1\" origBoundary=\"\" projParameter=\"+proj=utm +zone=33 +ellps=WGS84\"/></net>"),
            new TerrainSumoNet("x", 0, 0), new LocalOnlyFrame()));
    }

    [Fact]
    public void E1_AnUnsupportedProjection_IsRefused()
    {
        var net = NetworkParser.ParseXml("<net><location netOffset=\"0,0\" convBoundary=\"0,0,1,1\" projParameter=\"+proj=merc\"/></net>");
        Assert.Throws<InvalidDataException>(() => SumoNetPlacement.For(net, new TerrainSumoNet("x", 0, 0), null));
    }

    // ── it rides the terrain load ────────────────────────────────────────────────────────────

    [Fact]
    public void R4021_TheDemoCityTerrainLoad_PublishesTheNetCache_AndAnUnloadClearsIt()
    {
        using var world = new EntityRepository();
        var residency = new TerrainResidency(new TerrainCatalog(new[] { TerrainRoot() }), new CarKinem.Road.RoadNetworkHolder());
        residency.AttachContent(new SumoNetTerrainLoader());

        residency.Commit(world, residency.Prepare("demo-city"));

        var cache = TrafficNetCache.Of(world);
        Assert.NotNull(cache);
        Assert.Equal("demo-city.net.xml", cache!.File);
        Assert.Equal(16, cache.NetHash.Length);
        Assert.True(cache.Model.TlLogicsById.Count >= 51);

        residency.Unload(world);
        Assert.Null(TrafficNetCache.Of(world));
    }

    // ── living-town (CE-13307) ────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ <c>CE-13307</c> (step 3) — the committed <c>living-town</c> net, placed by its <c>terrain.json</c> anchor: every Garage door (the four stations, the two
    /// houses) and both car-park gaps, and the apron 8 m south of each, is within SUMO's snap radius of a drivable lane — so a car sent there is taken on the net.
    /// 🔴 Red-proof: ask 15 m further south ⇒ <c>onNet</c> false.
    /// </summary>
    [Fact]
    public void CE13307_EveryBayAndApronOfLivingTown_IsWithinSumosSnapRadius()
    {
        string definitionPath = Path.Combine(TerrainRoot(), "living-town", "terrain.json");
        var definition = TerrainFolderWorld.ReadDefinition(definitionPath);
        var net = definition.SumoNet!;
        var model = NetworkParser.ParseXml(File.ReadAllText(Path.Combine(Path.GetDirectoryName(definitionPath)!, net.File)));
        var placement = SumoNetPlacement.For(model, net, TerrainGeoFrame.Of(definition.Origin, definition.Utm));
        var world = TerrainFolderWorld.ReadWorld(definitionPath, definition, "living-town")!;

        var ways = new List<System.Numerics.Vector2>();
        for (int i = 0; i < world.Doors.Count; i++)
            if (world.DoorKindOf(i) == TerrainDoorKind.Garage) ways.Add(world.Doors[i].Center);
        Assert.Equal(7, ways.Count);
        int park = Enumerable.Range(0, world.Buildings.Count).Single(i => world.Buildings[i].Label == "car-park");
        foreach (var panel in world.Panels.Where(x => x.Building == park))
            foreach (var gap in panel.Openings.Where(o => o.Kind == TerrainOpeningKind.Gap))
                if (gap.SillZ < 0.5f) ways.Add(panel.A + System.Numerics.Vector2.Normalize(panel.B - panel.A) * (gap.At + gap.Width / 2f));
        Assert.Equal(9, ways.Count);

        foreach (var way in ways)
            foreach (var point in new[] { way, way - new System.Numerics.Vector2(0f, 8f) })
            {
                Assert.True(TrafficRoadPoint.Near(model, placement, point, out _, out bool onNet));
                Assert.True(onNet, $"({point.X:0.0}, {point.Y:0.0}) is {TrafficRoadPoint.OffNet(model, placement, point):0.0} m from a lane");
            }
    }

    private static string TerrainRoot()
    {
        return Fdp.Toolkit.Orchestration.ContentLayout.TerrainAssets(Fdp.Toolkit.Orchestration.ContentLayout.TryFindSourceTree()!);
    }

    private static string DemoCityNet() => Path.Combine(TerrainRoot(), "demo-city", "demo-city.net.xml");
}
