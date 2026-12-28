using System.Numerics;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.Import;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5512</c> (DESIGN_Terrain_World W-8, for wood POLYGONS) — a road through a wood stays open and the trees stand <see cref="RoadClearing.Gap"/> back from it.
/// 📐 The case: on Peleliu the roads to the runway were planted over (WorldCover / OSM wood polygons ignored the net).
/// </summary>
public sealed class WoodRoadClearingTests
{
    private static readonly (double X, double Y)[] Wood = { (0, 0), (200, 0), (200, 200), (0, 200) };

    private static bool In(List<List<(double X, double Y)>> rings, double x, double y)
        => rings.Any(r => Clipper.PointInPolygon(new PointD(x, y), new PathD(r.Select(p => new PointD(p.X, p.Y)))) != PointInPolygonResult.IsOutside);

    /// <summary>A road across the wood splits it in two; no tree within the lane's half width + the gap of its line; the wood away from it stays.
    /// 🔴 Red-proof: a corridor of the lane alone (gap 0) ⇒ the gap row reds.</summary>
    [Fact]
    public void CE5512_ARoadAcrossAWood_LeavesItOpen_WithTheGap()
    {
        var corridors = RoadClearing.Corridors(new[] { new TerrainWoods.RoadSegment(new Vector2(-50, 100), new Vector2(250, 100), 3f) }, RoadClearing.Gap);
        var pieces = RoadClearing.Cut(Wood, corridors)!;
        Assert.NotNull(pieces);
        Assert.Equal(2, pieces.Count);
        for (double x = 0; x <= 200; x += 10)
        {
            Assert.False(In(pieces, x, 100), $"the road at x {x}");
            Assert.False(In(pieces, x, 100 + 3 + 3 - 0.5), $"the 3 m gap north of the road at x {x}");   // ⚠ literal: the rail pins the gap, it does not read it
            Assert.False(In(pieces, x, 100 - 3 - 3 + 0.5), $"the 3 m gap south of the road at x {x}");
        }
        Assert.True(In(pieces, 100, 150)); Assert.True(In(pieces, 100, 20)); Assert.True(In(pieces, 100, 100 + 3 + 3 + 1), "wood again just past the gap");
    }

    /// <summary>A road LOOP inside a wood would leave a hole an area cannot hold (and dropping it would plant over the loop) ⇒ the pieces are hole-free and the
    /// wood inside the loop is still wood. A wood no road touches is kept exactly (null).</summary>
    [Fact]
    public void CE5512_ARoadLoopInsideAWood_GivesHoleFreePieces_AndAWoodNoRoadTouches_IsKept()
    {
        var loop = new[] { (50f, 50f), (150f, 50f), (150f, 150f), (50f, 150f), (50f, 50f) };
        var segs = Enumerable.Range(0, 4).Select(i => new TerrainWoods.RoadSegment(new Vector2(loop[i].Item1, loop[i].Item2), new Vector2(loop[i + 1].Item1, loop[i + 1].Item2), 2.5f)).ToList();
        var corridors = RoadClearing.Corridors(segs, RoadClearing.Gap);
        var pieces = RoadClearing.Cut(Wood, corridors)!;
        Assert.All(pieces, r => Assert.True(Clipper.Area(new PathD(r.Select(p => new PointD(p.X, p.Y)))) > 0));
        Assert.True(In(pieces, 100, 100), "the wood inside the loop");
        Assert.True(In(pieces, 20, 20), "the wood outside the loop");
        Assert.False(In(pieces, 100, 50), "the loop's road");
        Assert.Null(RoadClearing.Cut(new[] { (1000.0, 1000.0), (1100.0, 1000.0), (1100.0, 1100.0), (1000.0, 1100.0) }, corridors));
        Assert.True(RoadClearing.Inside(corridors, 100, 52)); Assert.False(RoadClearing.Inside(corridors, 100, 100));
    }
}
