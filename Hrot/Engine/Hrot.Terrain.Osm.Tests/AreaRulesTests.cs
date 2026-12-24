using Clipper2Lib;
using Hrot.Terrain.InputSet;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

public class AreaRulesTests
{
    private static (string, string) T(string k, string v) => (k, v);
    private static readonly AreaBounds B = Fx.Bounds;

    // ---- F-3 woods are POLYGONS
    [Fact]
    public void Woods_ArePolygonsWithADensity_HolesSplit_NotInventedTreePoints()
    {
        var v = VegetationRules.Apply(Fx.Model.Value, B);
        Assert.Equal(2, v.Woods.Count);                       // the clearing splits the wood into two hole-free parts
        Assert.All(v.Woods, w => { Assert.Equal(115.0, w.Density); Assert.Null(w.Kind); });
        Assert.InRange(v.WoodsAreaM2, 15190, 15210);          // 120 × 140 − 40 × 40
        Assert.DoesNotContain(v.Woods, w => Polygons.Contains(w.Ring, -190, 120));   // the clearing stays clear
        Assert.Contains(v.Woods, w => Polygons.Contains(w.Ring, -240, 70));
        // trees.csv holds ONLY the lone tree and the tree row — nothing inside the wood
        Assert.Equal(6, v.Trees.Count);
        Assert.DoesNotContain(v.Trees, t => t.X < -130 && t.Y > 60);
        Assert.InRange(v.EstimatedWoodsTrees, 174, 176);
    }

    [Fact]
    public void LoneTree_AndATreeRowEvery10m_MakeTheTrees()
    {
        var v = VegetationRules.Apply(Fx.Model.Value, B);
        Assert.Equal(1, v.LoneTrees);
        Assert.Equal(5, v.RowTrees);                          // a 40 m row: 0, 10, 20, 30, 40
        var row = v.Trees.Where(t => Math.Abs(t.X - (-150)) < 0.5).OrderBy(t => t.Y).ToList();
        Assert.Equal(5, row.Count);
        for (int i = 1; i < row.Count; i++) Assert.Equal(10.0, row[i].Y - row[i - 1].Y, 1);
    }

    [Fact]
    public void Scrub_IsAScrubPolygon()
    {
        var v = VegetationRules.Apply(Fx.Model.Value, B);
        var s = Assert.Single(v.Scrub);
        Assert.Equal("scrub", s.Kind); Assert.Equal(2000.0, s.Area, 0);
    }

    // ---- walls
    [Fact]
    public void Barriers_GetTheirHeightByType()
    {
        var w = BarrierRules.Apply(Fx.Model.Value, B);
        Assert.Equal(5, w.Count);
        double H(string b) => w.Single(x => x.Barrier == b).Height;
        Assert.Equal(2.0, H("wall")); Assert.Equal(1.5, H("fence")); Assert.Equal(1.5, H("hedge")); Assert.Equal(2.0, H("retaining_wall")); Assert.Equal(6.0, H("city_wall"));
        Assert.All(w, x => Assert.True(x.Thickness > 0));
    }

    [Fact]
    public void ABarrierLeavingTheArea_IsClippedToTheBounds()
    {
        var mb = new ModelBuilder();
        mb.Line(new double[] { 250, 0, 400, 0 }, T("barrier", "wall"));
        var w = Assert.Single(BarrierRules.Apply(mb.Model, ModelBuilder.Bounds));
        Assert.Equal(300, w.Line.Max(p => p.x), 6);
    }

    // ---- CE-13092 (NV-7) the sea from natural=coastline
    /// <summary>
    /// ⭐⭐ <c>CE-13092</c> (DESIGN_Water_And_Boats §3a) — OSM draws the coast as lines with the LAND on their LEFT: a coast drawn WEST (two ways sharing a node) leaves
    /// the sea NORTH of it; drawn EAST, south of it; an island (a closed coastline, land inside) is cut out of the sea. The sea is a <c>sea</c> water polygon.
    /// 🔴 Red-proof: the edge walked counter-clockwise in <c>CoastlineRules.Close</c> ⇒ the land side becomes the sea ⇒ red.
    /// </summary>
    [Fact]
    public void CE13092_TheSea_IsAssembledFromTheCoastline_OnItsRight_WithIslandsCutOut()
    {
        var mb = new ModelBuilder();
        long a = mb.Node(400, 0), m = mb.Node(0, 0), c = mb.Node(-400, 0);
        mb.Way(new[] { a, m }, T("natural", "coastline"));
        mb.Way(new[] { m, c }, T("natural", "coastline"));          // the coast drawn west: land south, the sea north
        long i1 = mb.Node(100, 100), i2 = mb.Node(150, 100), i3 = mb.Node(150, 150), i4 = mb.Node(100, 150);
        mb.Way(new[] { i1, i2, i3, i4, i1 }, T("natural", "coastline"));   // an island (counter-clockwise: land inside)
        int f = 0;
        var water = WaterRules.Apply(mb.Model, ModelBuilder.Bounds, ref f);
        var sea = water.Where(w => w.Kind == "sea").ToList();
        Assert.NotEmpty(sea);
        Assert.Contains(sea, w => Polygons.Contains(w.Ring, 0, 150));
        Assert.DoesNotContain(sea, w => Polygons.Contains(w.Ring, 0, -150));   // the land
        Assert.DoesNotContain(sea, w => Polygons.Contains(w.Ring, 125, 140));  // the island
        Assert.InRange(sea.Sum(w => Polygons.Area(w.Ring)), 600.0 * 300.0 - 50.0 * 50.0 - 50, 600.0 * 300.0 - 50.0 * 50.0 + 50);

        var east = new ModelBuilder();
        east.Line(new double[] { -400, 0, 400, 0 }, T("natural", "coastline"));   // drawn east: land north, the sea south
        var flipped = WaterRules.Apply(east.Model, ModelBuilder.Bounds, ref f).Where(w => w.Kind == "sea").ToList();
        Assert.Contains(flipped, w => Polygons.Contains(w.Ring, 0, -150));
        Assert.DoesNotContain(flipped, w => Polygons.Contains(w.Ring, 0, 150));
    }

    // ---- F-5 water
    [Fact]
    public void RiverLine_IsBufferedBy10m_StreamIsBrookReaches_LakeIsAPolygon()
    {
        int filled = 0;
        var water = WaterRules.Apply(Fx.Model.Value, B, ref filled);
        Assert.Equal(2, water.Count(w => w.Kind != "stream"));   // the river and the lake
        var river = water.Single(w => w.Kind == "river");
        Assert.InRange(river.Area, B.Width * 10.0 - 10, B.Width * 10.0 + 10);         // 10 m wide, clipped to the bounds
        Assert.True(Polygons.Contains(river.Ring, 0, -154)); Assert.False(Polygons.Contains(river.Ring, 0, -156));
        var lake = water.Single(w => w.Kind == "lake");
        Assert.Equal(1500.0, lake.Area, 0);
        Assert.Contains(water, w => w.Kind == "stream" && Polygons.Contains(w.Ring, 200, 125));   // ⭐ CE-5105 — the stream (150,100)→(250,150)
    }

    /// <summary>⭐ CE-13152 — a runway mapped in two ways end to end (one drawn backwards) is ONE; the width tag, else grass 30 m / paved 45 m; a taxiway, a water runway, an area and a stump cut below 300 m by the edge are none.
    /// 🔴 Red-proof: drop the joining ⇒ two short pieces ⇒ red.</summary>
    [Fact]
    public void Runways_AreJoined_TakeTheirWidth_AndTheRestIsLeftOut()
    {
        var mb = new ModelBuilder();
        long mid = mb.Node(0, 0);
        mb.Way(new[] { mb.Node(-280, 0), mid }, T("aeroway", "runway"), T("ref", "09/27"), T("width", "60"));
        mb.Way(new[] { mb.Node(280, 5), mid }, T("aeroway", "runway"), T("ref", "09/27"), T("width", "60"));
        mb.Line(new double[] { -250, 100, 250, 100 }, T("aeroway", "runway"), T("surface", "grass"));
        mb.Line(new double[] { -900, -100, 900, -100 }, T("aeroway", "runway"), T("surface", "asphalt"));      // leaves the area on both sides
        mb.Line(new double[] { 100, 200, 900, 200 }, T("aeroway", "runway"));                                  // 200 m of it lie inside
        mb.Line(new double[] { -250, 150, 250, 150 }, T("aeroway", "taxiway"));
        mb.Line(new double[] { -250, 160, 250, 160 }, T("aeroway", "runway"), T("surface", "water"));
        mb.Rect(-250, -200, 250, -170, T("aeroway", "runway"));
        var r = RunwayRules.Apply(mb.Model, ModelBuilder.Bounds);
        Assert.Equal(new double?[] { 60, 30, 45 }, r.Select(x => x.Width).ToArray());
        Assert.Equal("runway 09/27", r[0].Label);
        Assert.Equal(new[] { -280.0, 280.0 }, r[0].Points.Select(p => p.X).OrderBy(x => x).ToArray());
        Assert.Equal(new[] { -300.0, 300.0 }, r[2].Points.Select(p => p.X).OrderBy(x => x).ToArray());
        Assert.All(r, x => Assert.False(x.Area));
    }

    [Fact]
    public void RiverWidthTag_AndCanalDefault()
    {
        var mb = new ModelBuilder();
        mb.Line(new double[] { -100, 0, 100, 0 }, T("waterway", "river"), T("width", "30"));
        mb.Line(new double[] { -100, 100, 100, 100 }, T("waterway", "canal"));
        int f = 0;
        var water = WaterRules.Apply(mb.Model, ModelBuilder.Bounds, ref f);
        Assert.Equal(2, water.Count);
        Assert.True(water.Any(w => Polygons.Contains(w.Ring, 0, 14)) && !water.Any(w => Polygons.Contains(w.Ring, 0, 16)));      // 30 m wide
        Assert.True(water.Any(w => Polygons.Contains(w.Ring, 0, 103.9)) && !water.Any(w => Polygons.Contains(w.Ring, 0, 104.5)));  // a canal is 8 m
    }

    /// <summary>⭐ CE-5105 (DESIGN_Water_And_Boats §3c B-1, B-6) — brooks: a stream is 3 m, a ditch / drain 1.5 m, the width tag wins, each reach its own area (never
    /// unioned), a tunnelled piece is no water; a river is unchanged. 🔴 Red-proof: the tunnel not skipped ⇒ red.</summary>
    [Fact]
    public void CE5105_BrookLines_BecomeStreamReaches_ATunnelIsDropped()
    {
        var mb = new ModelBuilder();
        mb.Line(new double[] { -100, 0, 100, 0 }, T("waterway", "stream"));
        mb.Line(new double[] { -100, 40, -50, 40 }, T("waterway", "ditch"));
        mb.Line(new double[] { -100, 80, -50, 80 }, T("waterway", "drain"), T("width", "4"));
        mb.Line(new double[] { -100, 120, -50, 120 }, T("waterway", "stream"), T("tunnel", "culvert"));
        mb.Line(new double[] { -100, 160, -50, 160 }, T("waterway", "stream"), T("tunnel", "no"));
        mb.Line(new double[] { -100, -100, 100, -100 }, T("waterway", "river"));
        int f = 0;
        var water = WaterRules.Apply(mb.Model, ModelBuilder.Bounds, ref f);
        var brooks = water.Where(w => w.Kind == "stream").ToList();
        double WidthAt(double y) => brooks.Where(b => Math.Abs(b.Ring.Average(p => p.y) - y) < 5).Select(b => b.Ring.Max(p => p.y) - b.Ring.Min(p => p.y)).Distinct().Single();
        Assert.Equal(29, brooks.Count(b => Math.Abs(b.Ring.Average(p => p.y)) < 5));     // 200 m of stream: 29 reaches of ~7 m, not one union
        Assert.Equal(3.0, WidthAt(0), 3);
        Assert.Equal(1.5, WidthAt(40), 3);
        Assert.Equal(4.0, WidthAt(80), 3);
        Assert.Equal(3.0, WidthAt(160), 3);
        Assert.DoesNotContain(brooks, b => Polygons.Contains(b.Ring, -75, 120));
        var river = Assert.Single(water, w => w.Kind == "river");
        Assert.InRange(river.Area, 1990, 2100);   // one 200 m x 10 m body with round ends
    }

    [Fact]
    public void Wood_OuterRingFromTwoOpenWays_IsJoinedAndAHoleSplitsOnlyWhenItIsInside()
    {
        var asm = new GeometryAssembler(Fx.Model.Value);
        var shape = asm.Areas(t => OsmTags.Is(t, "landuse", "forest")).Single();
        Assert.Equal("r9002", shape.Id);
        var region = Assert.Single(shape.Regions);
        Assert.Single(region.Holes);
        Assert.Equal(16800.0, Polygons.Area(region.Outer), 0);
    }

    [Fact]
    public void SplitHoles_CutsAcrossTheShorterAxis_ThroughTheHolesCentre()
    {
        var outer = Polygons.Rect(0, 0, 100, 50);
        var region = new PolyRegion(outer);
        region.Holes.Add(Polygons.Cw(Polygons.Rect(40, 20, 60, 30)));   // 20 wide × 10 tall: the shorter axis is y ⇒ a cut parallel to y
        int filled = 0;
        var parts = Polygons.SplitHoles(region, 12, ref filled);
        Assert.Equal(2, parts.Count);
        Assert.Equal(0, filled);
        Assert.Equal(5000.0 - 200.0, parts.Sum(p => Polygons.Area(p)), 1);
        Assert.All(parts, p => Assert.False(Polygons.Contains(p, 50, 25)));
        Assert.All(parts, p => Assert.True(Polygons.SignedArea(p) > 0));   // counter-clockwise
    }
}
