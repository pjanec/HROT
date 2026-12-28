using Clipper2Lib;
using Hrot.Terrain.InputSet;
using Hrot.Tools.TerrainSynth;
using Xunit;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ <c>CE-5509</c> (DESIGN_Archipelago_Showcase §0.2) — an island runway fills its treeless band and the woods stand <see cref="RunwayClearing.Gap"/> back from
/// its paving. 📐 The case: OSM maps Peleliu's 04/22 as 12 m wide in a ~65 m clearing.
/// </summary>
public sealed class RunwayClearingTests
{
    // a 1 000 m east-west strip on y = 0, 12 m wide as OSM had it; a wood from 30 m north to 300 m, another from 35 m south to 300 m
    private static readonly GroundFeature Osm = new(new[] { (0.0, 0.0), (1000.0, 0.0) }, false, "runway", null, 12, "runway 04/22", 0);
    private static PathD Rect(double x0, double y0, double x1, double y1) => new(new[] { new PointD(x0, y0), new PointD(x1, y0), new PointD(x1, y1), new PointD(x0, y1) });
    private static readonly PathsD Woods = new() { Rect(-200, 30, 1200, 300), Rect(-200, -300, 1200, -35) };

    /// <summary>The runway is as wide as the band (30 + 35 = 65 m) up to 45 m, and on its middle (y = −2.5); its thresholds keep their place along it.
    /// 🔴 Red-proof: return the OSM runway unchanged ⇒ red.</summary>
    [Fact]
    public void CE5509_TheRunway_FillsTheTreelessBand_OnItsMiddle()
    {
        var fitted = RunwayClearing.FitToBand(Osm, Woods);
        Assert.Equal(45, fitted.Width);                                                          // the band is 65 m: capped at 45 (user)
        Assert.Equal(new[] { (0.0, -2.5), (1000.0, -2.5) }, fitted.Points);
        Assert.Equal(Osm.Label, fitted.Label);
        Assert.Same(Osm, RunwayClearing.FitToBand(Osm, new PathsD()));                         // no woods near: as mapped
        var wide = Osm with { Width = 80 };
        Assert.Same(wide, RunwayClearing.FitToBand(wide, Woods));                                // ⛔ never narrowed
        var narrow = RunwayClearing.FitToBand(Osm, new PathsD { Rect(-200, 20, 1200, 300), Rect(-200, -300, 1200, -20) });
        Assert.Equal(40, narrow.Width);                                                          // a band under the cap: filled
    }

    /// <summary>After the cut no wood lies within the gap of the strip or of either pad, wood away from the runway stays, and a lone tree beside the paving is
    /// inside the clearing. 🔴 Red-proof: a corridor of the strip alone (no gap) ⇒ red.</summary>
    [Fact]
    public void CE5509_TheWoods_StandTheGapBackFromThePaving_AndThePads()
    {
        var fitted = RunwayClearing.FitToBand(Osm, Woods);
        var clear = RunwayClearing.Corridor(fitted);
        var areas = Woods.Select(p => new AreaFeature(p.Append(p[0]).Select(q => (q.x, q.y)).ToList(), null, 400)).ToList();
        var cut = new PathsD(RunwayClearing.Cut(areas, clear).Select(a => new PathD(a.Ring.Select(p => new PointD(p.X, p.Y)))));
        Assert.All(RunwayClearing.Cut(areas, clear), a => Assert.Equal(400, a.Density));
        double half = 22.5, gap = RunwayClearing.Gap;
        for (double x = 0; x <= 1000; x += 10)
        {
            Assert.False(RunwayClearing.Inside(cut, x, -2.5 + half + gap - 1), $"wood within the gap north of the strip at x {x}");
            Assert.False(RunwayClearing.Inside(cut, x, -2.5 - half - gap + 1), $"wood within the gap south of the strip at x {x}");
        }
        // the pads lie right of A→B (south here), 65 m deep, 160 m long, inward from each threshold
        Assert.False(RunwayClearing.Inside(cut, 80, -2.5 - half - 65 - gap + 1));
        Assert.False(RunwayClearing.Inside(cut, 920, -2.5 - half - 65 - gap + 1));
        Assert.True(RunwayClearing.Inside(cut, 500, -2.5 - half - gap - 5));                    // mid-strip, past the gap: still wood
        Assert.True(RunwayClearing.Inside(cut, 500, 200));
        Assert.True(RunwayClearing.Inside(clear, 500, 35));                                      // a lone tree 15 m off the paving goes
    }

    /// <summary>⛔ A clearing wholly inside one area would leave a hole an area cannot hold (and dropping it would fill the clearing) ⇒ it throws.</summary>
    [Fact]
    public void CE5509_AClearingInsideOneWood_Throws()
    {
        var clear = RunwayClearing.Corridor(Osm);
        var all = new AreaFeature(new[] { (-500.0, -500.0), (1500.0, -500.0), (1500.0, 500.0), (-500.0, 500.0), (-500.0, -500.0) });
        Assert.Throws<InvalidDataException>(() => RunwayClearing.Cut(new[] { all }, clear));
    }
}
