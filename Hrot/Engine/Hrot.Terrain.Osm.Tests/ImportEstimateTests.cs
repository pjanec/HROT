using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

/// <summary>
/// ⭐ <c>CE-5518</c> (DESIGN_Terrain_From_OSM §15.5) — the estimate's formulas. The two states of the §15.1 mockup are the reference: the mockup shows what these give
/// (A: a 30 × 22.4 km area at 20 m, insets 4.3 × 4.8, 3.5 × 3.6 and 2.9 × 2.7 km, 3 310 buildings; B: insets 6.7 × 7.2, 3.6 × 3.1 and 4.1 × 3.0 km, 4 100 buildings).
/// </summary>
public sealed class ImportEstimateTests
{
    private static double Ring(double w, double h) => (w + 0.2) * (h + 0.2);   // km, a 100 m ring each side

    /// <summary>State A, as the mockup shows it: ≈ 1087 MB · 15 min · 29.6 GB · 2.5 GB · 17 s, the load inside R-5079's limits.
    /// 🔴 Red-proof: drop the buildings from the disk row ⇒ the 1087 MB row reds.</summary>
    [Fact]
    public void TheMockupsStateA_GivesItsNumbers()
    {
        var e = ImportEstimate.From(Ring(4.3, 4.8) + Ring(3.5, 3.6) + Ring(2.9, 2.7), 30 * 22.4, 20, 3310);
        Assert.InRange(e.DiskMb, 1082, 1092);                 // "≈ 1087 MB"
        Assert.InRange(e.ImportSeconds / 60, 15.0, 16.0);
        Assert.Equal(29.6, e.ImportPeakGb, 1);
        Assert.Equal(2.5, e.LoadGb, 1);
        Assert.InRange(e.LoadSeconds, 16.5, 17.5);
        Assert.False(e.LoadOverLimit);
    }

    /// <summary>State B: ≈ 1329 MB · 25 min · 31.0 GB · 3.2 GB · 23 s.</summary>
    [Fact]
    public void TheMockupsStateB_GivesItsNumbers()
    {
        var e = ImportEstimate.From(Ring(6.7, 7.2) + Ring(3.6, 3.1) + Ring(4.1, 3.0), 30 * 22.4, 20, 4100);
        Assert.InRange(e.DiskMb, 1324, 1334);                 // "≈ 1329 MB"
        Assert.InRange(e.ImportSeconds / 60, 24.0, 25.0);
        Assert.Equal(31.0, e.ImportPeakGb, 1);
        Assert.Equal(3.2, e.LoadGb, 1);
        Assert.InRange(e.LoadSeconds, 22.5, 23.5);
    }

    /// <summary>From an <see cref="OsmArea"/>: a dense box counts its whole area at 1 m and no coarse area; with insets, each inset with its ring, plus the coarse area —
    /// PLAN_Build_OSM_Coarse_Insets §4's small area is ≈ 0.5 km² of 1 m ground and imports in well under a minute. And over R-5079's load limit ⇒ flagged.</summary>
    [Fact]
    public void AnArea_CountsItsInsetsWithTheirRings_OrTheWholeBoxWhenDense()
    {
        var strip = new GeoBox(49.846, 14.400, 49.874, 14.416);
        var a = new OsmArea(strip, new[] { new OsmInsetBox("stechovice", new GeoBox(49.8497, 14.4034, 49.8523, 14.4076)), new OsmInsetBox("hradistko", new GeoBox(49.8676, 14.4070, 49.8702, 14.4112)) });
        var e = ImportEstimate.Of(a, 170);
        Assert.InRange(e.FineKm2, 0.45, 0.55);                // 2 × (0.3 + 0.2)² km²
        Assert.InRange(e.CoarseKm2, 3.4, 3.8);               // ≈ 1.15 × 3.1 km
        Assert.InRange(e.ImportSeconds, 10, 30);             // measured 19.7 s (cal-two-insets)
        var dense = ImportEstimate.Of(OsmArea.Dense(strip));
        Assert.Equal(0, dense.CoarseKm2);
        Assert.InRange(dense.FineKm2, 3.4, 3.8);
        Assert.True(ImportEstimate.From(300, 1600, 20, 20000).LoadOverLimit);
    }
}
