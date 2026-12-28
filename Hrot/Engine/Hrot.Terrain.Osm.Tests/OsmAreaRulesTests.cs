using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

/// <summary>
/// ⭐ <c>CE-5515</c> (DESIGN_Terrain_From_OSM §15.4, R-5082) — every rule an <see cref="OsmArea"/> is checked by: HARD where the terrain could not hold it (the layout format's
/// own limits), a RECOMMENDATION (amber, allowed) over a recommended size. The boxes are PLAN_Build_OSM_Coarse_Insets §4's small area (Štěchovice + Hradištko).
/// </summary>
public sealed class OsmAreaRulesTests
{
    private static readonly GeoBox Strip = new(49.846, 14.400, 49.874, 14.416);                 // ≈ 1.2 × 3.1 km
    private static readonly OsmInsetBox Stechovice = new("stechovice", new GeoBox(49.8497, 14.4034, 49.8523, 14.4076));
    private static readonly OsmInsetBox Hradistko = new("hradistko", new GeoBox(49.8676, 14.4070, 49.8702, 14.4112));
    private const double Lat = 1 / 111.2, Lon = 1 / 71.7;                                         // degrees per km here (cos 49.86°)

    private static List<AreaFinding> Check(params OsmInsetBox[] insets) => OsmAreaRules.Check(new OsmArea(Strip, insets));

    /// <summary>The plan's own area is clean: no finding at all, as two insets, as one, and as one box alone (a dense 1 m terrain — today's path).</summary>
    [Fact]
    public void ThePlansSmallArea_IsClean_WithTwoInsets_OneInset_AndAlone()
    {
        Assert.Empty(Check(Stechovice, Hradistko));
        Assert.Empty(Check(Stechovice));
        Assert.True(OsmArea.Dense(Strip).IsDense);
        Assert.Empty(OsmAreaRules.Check(OsmArea.Dense(Strip)));
    }

    /// <summary>⛔ HARD — an inset's name becomes a folder of the set: the ONE folder-name rule (<c>TerrainName</c>).
    /// 🔴 Red-proof: drop the <c>TerrainName.IsValid</c> line ⇒ every refused row reds.</summary>
    [Theory]
    [InlineData("a/b", false)]
    [InlineData("..", false)]
    [InlineData("a b", false)]
    [InlineData("-x", false)]
    [InlineData("stechovice-2", true)]
    public void AnInsetName_MustBeAFolderName(string name, bool ok)
    {
        var f = Check(Stechovice with { Name = name });
        if (ok) Assert.Empty(f);
        else
        {
            var only = Assert.Single(f);
            Assert.Equal((AreaSeverity.Hard, name, Hrot.Terrain.InputSet.TerrainName.InsetRefusal), (only.Severity, only.Who, only.Text));
        }
    }

    /// <summary>⛔ HARD — two insets closer than twice the ring (200 m), overlapping, an inset outside the area, an inset whose ring leaves it, a duplicate name.
    /// 🔴 Red-proof: drop the gap rule ⇒ the "needs 200 m" row reds.</summary>
    [Fact]
    public void TheHardRules_AreTheLayoutFormatsOwn()
    {
        var near = new OsmInsetBox("near", Shift(Stechovice.Box, 0.150 * Lon + (Stechovice.Box.East - Stechovice.Box.West), 0));   // 150 m east of it
        var f = Check(Stechovice, near);
        Assert.Contains(f, x => x.Severity == AreaSeverity.Hard && x.Who == "near" && x.Text.Contains("from stechovice — needs 200 m"));
        Assert.True(OsmAreaRules.AnyHard(f));

        var over = new OsmInsetBox("over", Shift(Stechovice.Box, 0.1 * Lon, 0));
        Assert.Contains(Check(Stechovice, over), x => x.Who == "over" && x.Text == "overlaps stechovice");

        var outside = new OsmInsetBox("port", Shift(Stechovice.Box, 1.0 * Lon, 0));
        Assert.Contains(Check(outside), x => x.Severity == AreaSeverity.Hard && x.Text == "outside the area");

        var edge = new OsmInsetBox("edge", new GeoBox(Strip.South + 0.05 * Lat, 14.405, Strip.South + 0.35 * Lat, 14.409));   // 50 m from the south edge
        Assert.Contains(Check(edge), x => x.Severity == AreaSeverity.Hard && x.Text.StartsWith("its 100 m ring leaves the area"));

        Assert.Contains(Check(Stechovice, Hradistko with { Name = "stechovice" }), x => x.Text == "two insets have this name");
        Assert.Equal(2 * 100.0, 2 * OsmAreaRules.RingM);   // ⚠ the format's ring: InputSetChecks refuses rings that overlap ⇒ 200 m apart
    }

    /// <summary>⚠ RECOMMENDATIONS — never a refusal (R-5082): a 1 m box over 6 × 6 km (an inset, or a dense terrain) and a coarse area over 40 × 40 km are amber;
    /// only over 64 M posts is a 1 m box hard. 🔒 It used to REFUSE at 6 km (Q-O3). 🔴 Red-proof: make the 6 km rule Hard ⇒ the first row reds.</summary>
    [Fact]
    public void TheSizes_AreRecommendations_UntilTheGridCannotHoldIt()
    {
        var sevenKm = new GeoBox(49.80, 14.30, 49.80 + 7 * Lat, 14.30 + 7 * Lon);
        var dense = OsmAreaRules.Check(OsmArea.Dense(sevenKm));
        Assert.Single(dense);
        Assert.Equal(AreaSeverity.Recommendation, dense[0].Severity);
        Assert.Equal("over 6 × 6 km at 1 m", dense[0].Text);
        Assert.Null(AreaFrame.Measure(sevenKm).Refusal);                              // the pipeline's own check agrees

        var nineKm = new GeoBox(49.80, 14.30, 49.80 + 9 * Lat, 14.30 + 9 * Lon);   // 9 000² posts > 64 M
        Assert.Contains(OsmAreaRules.Check(OsmArea.Dense(nineKm)), x => x.Severity == AreaSeverity.Hard && x.Text.Contains("M posts"));
        Assert.NotNull(AreaFrame.Measure(nineKm).Refusal);

        var big = new GeoBox(49.50, 14.00, 49.50 + 45 * Lat, 14.00 + 45 * Lon);
        var inset = new OsmInsetBox("town", new GeoBox(49.60, 14.10, 49.60 + 7 * Lat, 14.10 + 7 * Lon));
        var f = OsmAreaRules.Check(new OsmArea(big, new[] { inset }));
        Assert.Contains(f, x => x.Who == null && x.Severity == AreaSeverity.Recommendation && x.Text == "over 40 × 40 km");
        Assert.Contains(f, x => x.Who == "town" && x.Severity == AreaSeverity.Recommendation && x.Text == "over 6 × 6 km");
        Assert.False(OsmAreaRules.AnyHard(f));
        Assert.Contains(OsmAreaRules.Check(new OsmArea(big, new[] { inset }, OuterCellM: 1)), x => x.Who == null && x.Severity == AreaSeverity.Hard);   // 45 km at 1 m
    }

    /// <summary>Merge = the union box of the two; two insets that clashed merge into one clean inset.</summary>
    [Fact]
    public void Merge_IsTheUnionBox_AndClearsTheClash()
    {
        var near = new OsmInsetBox("near", Shift(Stechovice.Box, 0.150 * Lon + (Stechovice.Box.East - Stechovice.Box.West), 0));
        var merged = new OsmInsetBox("stechovice", OsmAreaRules.Union(Stechovice.Box, near.Box));
        Assert.Equal(Stechovice.Box.West, merged.Box.West); Assert.Equal(near.Box.East, merged.Box.East);
        Assert.Empty(Check(merged, Hradistko));
    }

    private static GeoBox Shift(GeoBox b, double dLon, double dLat) => new(b.South + dLat, b.West + dLon, b.North + dLat, b.East + dLon);
}
