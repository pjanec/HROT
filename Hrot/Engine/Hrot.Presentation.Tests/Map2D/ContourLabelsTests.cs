using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using Hrot.UI.Common.Map2D;
using Xunit;

namespace Hrot.Presentation.Tests.Map2D;

/// <summary>
/// ⭐ CE-6515 S-3 (docs/DESIGN_Map2D_Relief_Background.md RB-5) — the pure half of the contour labels: the CPU twin <see cref="ReliefBicubic"/> (exact at the posts, exact for a plane, its gradient
/// the derivative of its height) and <see cref="ContourLabels"/> (index levels only; every anchor ON its line; upright; a tier's own set; the text invariant under any culture).
/// The other half — the GPU's line under every anchor — is <c>ReliefLayer2DFrameRail</c>. 🔴 Red-proofs (compile): the culture dropped from the text ⇒ the sv-SE rail goes red;
/// the twin shifted half a post ⇒ the frame rail (the line is not under the anchor) goes red.
/// </summary>
public sealed class ContourLabelsTests
{
    private static ReliefSource Hill(float amp = 295f, float lift = 0f, int n = 60, float cell = 20f)
    {
        var o = new Vector2(-(n - 1) * cell / 2f);
        var z = new float[n * n];
        for (int r = 0; r < n; r++) for (int c = 0; c < n; c++)
        { float x = o.X + c * cell, y = o.Y + r * cell; z[r * n + c] = lift + amp * MathF.Exp(-(x * x + y * y) / (2f * 150f * 150f)); }
        return ReliefSource.From(new TerrainHeightGrid(o, cell, n, n, z));
    }

    [Fact]
    public void TheTwin_IsExactAtThePosts_ExactForAPlane_AndItsGradientIsTheHeightsDerivative()
    {
        var s = Hill();
        for (int k = 0; k < 40; k++)
        {
            int c = 5 + k % 7 * 6, r = 6 + k / 7 * 7;
            Assert.Equal(s.Heights[r * s.Cols + c], ReliefBicubic.Z(s, s.Origin.X + c * s.CellSize, s.Origin.Y + r * s.CellSize), 3);
        }
        // a plane z = 0.3 x − 0.2 y + 50 is reproduced exactly by Catmull-Rom away from the rim
        const int n = 20; var z = new float[n * n];
        for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) z[r * n + c] = 0.3f * (c * 10f) - 0.2f * (r * 10f) + 50f;
        var plane = ReliefSource.From(new TerrainHeightGrid(Vector2.Zero, 10f, n, n, z));
        foreach (var (x, y) in new[] { (47.3f, 62.9f), (101.1f, 88.8f), (133.7f, 40.2f) })
        {
            ReliefBicubic.Eval(plane, x, y, out float h, out float gx, out float gy);
            Assert.Equal(0.3f * x - 0.2f * y + 50f, h, 2); Assert.Equal(0.3f, gx, 4); Assert.Equal(-0.2f, gy, 4);
        }
        // and on the hill the gradient is the finite difference of the height
        for (int k = 0; k < 20; k++)
        {
            float x = -300f + k * 29f, y = -250f + k * 17f;
            ReliefBicubic.Eval(s, x, y, out _, out float gx, out float gy);
            Assert.Equal((ReliefBicubic.Z(s, x + 0.5f, y) - ReliefBicubic.Z(s, x - 0.5f, y)) / 1f, gx, 2);
            Assert.Equal((ReliefBicubic.Z(s, x, y + 0.5f) - ReliefBicubic.Z(s, x, y - 0.5f)) / 1f, gy, 2);
        }
    }

    [Theory]
    [InlineData(0, 250f)] [InlineData(1, 100f)] [InlineData(2, 50f)]
    public void TheLabels_AreOnIndexLevelsOnly_OnTheirLine_Upright_AFewPerLine(int tier, float index)
    {
        var s = Hill();
        var labels = ContourLabels.Trace(s, tier);
        Assert.Equal(index, ContourLabels.IndexInterval(tier));
        Assert.NotEmpty(labels);
        foreach (var l in labels)
        {
            Assert.Equal(0f, l.Level % index);                                                           // an index level of this tier
            Assert.Equal(l.Level, ReliefBicubic.Z(s, l.Position.X, l.Position.Y), 1);                   // ON its line (the twin's, to a decimetre)
            Assert.InRange(l.AngleDeg, -90f + 1e-3f, 90f + 1e-3f);                                       // upright, never upside down
            Assert.Equal(l.Level.ToString(CultureInfo.InvariantCulture), l.Text);
        }
        // every level that exists is labelled at least once, and no level more than a few times per ring
        var levels = labels.Select(l => l.Level).Distinct().OrderBy(v => v).ToArray();
        int expected = (int)(MathF.Floor(s.MaxZ / index) - MathF.Ceiling(MathF.Max(s.MinZ, 0.01f) / index) + 1);
        Assert.Equal(expected, levels.Length);
        foreach (var g in labels.GroupBy(l => l.Level)) Assert.InRange(g.Count(), 1, 16);
    }

    [Fact]
    public void TheTiers_HaveTheirOwnSets_TheFarOneTheFewest()
    {
        var all = ContourLabels.TraceTiers(Hill());
        Assert.Equal(3, all.Length);
        Assert.True(all[0].Length < all[1].Length && all[1].Length < all[2].Length, $"{all[0].Length} / {all[1].Length} / {all[2].Length}");
        Assert.True(all[0].All(l => l.Level % 250 == 0)); Assert.True(all[1].All(l => l.Level % 100 == 0)); Assert.True(all[2].All(l => l.Level % 50 == 0));
    }

    [Fact]
    public void AFlatTerrain_HasNoLabels()
    {
        foreach (var tier in ContourLabels.TraceTiers(ReliefSource.Flat)) Assert.Empty(tier);
        Assert.Empty(ContourLabels.Trace(ReliefSource.Flat, 1));
    }

    /// <summary>CLAUDE.md LANGUAGE-NEUTRAL: a label never carries the machine's culture — a Czech decimal comma, a Swedish minus (U+2212 for a level below sea level).</summary>
    [Theory]
    [InlineData("cs-CZ")] [InlineData("sv-SE")] [InlineData("de-DE")]
    public void TheText_IsInvariant_UnderAnyCulture(string culture)
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(culture);
            // a depression: levels −150 … −50 (below sea level) and above
            var labels = ContourLabels.Trace(Hill(amp: 300f, lift: -200f), 2);
            Assert.Contains(labels, l => l.Level < 0);
            foreach (var l in labels)
            {
                Assert.Equal(l.Level < 0 ? "-" + (-l.Level) : l.Level.ToString(), l.Text);      // ASCII hyphen-minus, no group separator, no decimals
                Assert.DoesNotContain(',', l.Text); Assert.DoesNotContain('.', l.Text); Assert.DoesNotContain('−', l.Text);
            }
        }
        finally { (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = before; }
    }
}
