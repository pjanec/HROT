using Clipper2Lib;
using Hrot.Tools.TerrainSynth;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5511</c> (DESIGN_Archipelago_Showcase §0.2 "shore sand"; NOTE_UnrealIg_To_Terrain_Shore_Sand) — a beach along every low shore: from the waterline inland while
/// the ground stays at or below <see cref="ShoreSand.Top"/>, at most <see cref="ShoreSand.MaxDepth"/>.
/// </summary>
public sealed class ShoreSandTests
{
    // a round island, radius 200 m, counter-clockwise; the ground rises 1 : 10 on its east half and 1 : 1 on its west half
    private static PathD Island()
    {
        var ring = new PathD();
        for (int i = 0; i < 360; i++) { double a = i * Math.PI / 180; ring.Add(new PointD(200 * Math.Cos(a), 200 * Math.Sin(a))); }
        return ring;
    }

    private static double Height(double x, double y)
    {
        double inland = 200 - Math.Sqrt(x * x + y * y);
        return x >= 0 ? inland * 0.1 : inland * 1.0;
    }

    private static bool In(PathsD p, double x, double y)
    {
        int w = 0;
        foreach (var r in p) if (Clipper.PointInPolygon(new PointD(x, y), r) != PointInPolygonResult.IsOutside) w += Clipper.Area(r) >= 0 ? 1 : -1;
        return w > 0;
    }

    /// <summary>The gentle shore gets the full band (the ground reaches the top only 40 m in, so the 30 m cap rules); the steep shore only its first few metres.
    /// 🔴 Red-proof: a band of fixed depth (no height test) ⇒ the steep-shore row reds.</summary>
    [Fact]
    public void CE5511_AGentleShore_GetsAWideBeach_ASteepOne_ANarrowOne()
    {
        var band = ShoreSand.Band(Island(), Height);
        Assert.True(In(band, 200 - 25, 0), "sand 25 m in on the gentle east shore");
        Assert.False(In(band, 200 - ShoreSand.MaxDepth - 4, 0), "no sand past the band's widest");
        Assert.True(In(band, -200 + 1.5, 0), "the steep west shore still has its first metre or two");
        Assert.False(In(band, -200 + 8, 0), "no sand 8 m up the steep west shore (8 m high there)");
        Assert.False(In(band, 0, 0), "the island's middle is not sand");
    }

    /// <summary>A beach all round an island is a RING; the written areas hold one ring each, so it is split into hole-free pieces of the same area — never filled.
    /// 🔴 Red-proof: return the union as it is ⇒ the hole row reds.</summary>
    [Fact]
    public void CE5511_ABeachAllRound_IsSplitIntoHoleFreePieces_OfTheSameArea()
    {
        var ring = ShoreSand.Band(Island(), (x, y) => 200 - Math.Sqrt(x * x + y * y) <= 10 ? 0 : 50);   // a 10 m beach all round
        double area = ring.Sum(Clipper.Area);
        Assert.Contains(ring, p => Clipper.Area(p) < 0);                                                 // the input does hold a hole
        var pieces = Hrot.Terrain.Import.HoleFree.Split(ring);
        Assert.All(pieces, p => Assert.True(Clipper.Area(p) > 0, "no hole left"));
        Assert.Equal(area, pieces.Sum(Clipper.Area), 0);
        Assert.False(pieces.Any(p => Clipper.PointInPolygon(new PointD(0, 0), p) != PointInPolygonResult.IsOutside), "the island's middle is in no piece");
    }
}
