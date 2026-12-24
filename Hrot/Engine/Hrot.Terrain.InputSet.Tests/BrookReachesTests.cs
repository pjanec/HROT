using Hrot.Terrain.InputSet;
using Xunit;

namespace Hrot.Terrain.InputSet.Tests;

/// <summary>
/// ⭐⭐ <c>CE-5105</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3c B-1 / B-2) — a brook's line cut into ~20 m reaches that touch on a shared butt
/// edge and never overlap. 🔴 Red-proof: the cap offset taken from the neighbouring segment / the cut not made ⇒ red.
/// </summary>
public sealed class BrookReachesTests
{
    private static double Area(IReadOnlyList<(double X, double Y)> closed)
    {
        double a = 0;
        for (int i = 0; i + 1 < closed.Count; i++) a += closed[i].X * closed[i + 1].Y - closed[i + 1].X * closed[i].Y;
        return a / 2;
    }

    /// <summary>A reach of one straight stretch: its length along the line.</summary>
    private static double LengthX(IReadOnlyList<(double X, double Y)> ring) => ring.Max(p => p.X) - ring.Min(p => p.X);

    /// <summary>The corners two rings share, to a micrometre.</summary>
    private static int Shared(IReadOnlyList<(double X, double Y)> a, IReadOnlyList<(double X, double Y)> b)
        => a.Take(a.Count - 1).Count(p => b.Take(b.Count - 1).Any(q => Math.Abs(p.X - q.X) < 1e-6 && Math.Abs(p.Y - q.Y) < 1e-6));

    /// <summary>Sutherland–Hodgman: the area common to two CONVEX counter-clockwise rings.</summary>
    private static double Common(IReadOnlyList<(double X, double Y)> a, IReadOnlyList<(double X, double Y)> b)
    {
        var poly = a.Take(a.Count - 1).ToList();
        for (int i = 0; i + 1 < b.Count && poly.Count > 0; i++)
        {
            var (c, d) = (b[i], b[i + 1]);
            double Side((double X, double Y) p) => (d.X - c.X) * (p.Y - c.Y) - (d.Y - c.Y) * (p.X - c.X);
            var next = new List<(double X, double Y)>();
            for (int k = 0; k < poly.Count; k++)
            {
                var p = poly[k]; var q = poly[(k + 1) % poly.Count];
                double sp = Side(p), sq = Side(q);
                if (sp >= 0) next.Add(p);
                if (sp * sq < 0) next.Add((p.X + (q.X - p.X) * sp / (sp - sq), p.Y + (q.Y - p.Y) * sp / (sp - sq)));
            }
            poly = next;
        }
        if (poly.Count < 3) return 0;
        poly.Add(poly[0]);
        return Math.Abs(Area(poly));
    }

    [Fact]
    public void CE5105_AStraightLine_IsCutIntoReachesOf20m_ALeftoverUnder10mJoinsTheLast()
    {
        var r = BrookReaches.Split(new (double, double)[] { (0, 0), (66, 0) }, 3);
        Assert.Equal(new[] { 20.0, 20.0, 26.0 }, r.Select(LengthX).Select(l => Math.Round(l, 6)).ToArray());   // 6 m left over joins the third
        Assert.All(r, ring =>
        {
            Assert.Equal(ring[0], ring[^1]);                                   // closed
            Assert.True(Area(ring) > 0);                                       // counter-clockwise
            Assert.Equal(3.0, ring.Max(p => p.Y) - ring.Min(p => p.Y), 6);     // the width
        });
        Assert.Equal(new[] { 20.0, 20.0, 20.0, 10.0 }, BrookReaches.Split(new (double, double)[] { (0, 0), (70, 0) }, 3).Select(LengthX).Select(l => Math.Round(l, 6)).ToArray());
        Assert.Single(BrookReaches.Split(new (double, double)[] { (0, 0), (7, 0) }, 3));
        Assert.Empty(BrookReaches.Split(new (double, double)[] { (0, 0) }, 3));
    }

    [Fact]
    public void CE5105_AdjacentReaches_ShareTheirCutEdge_AndNeverOverlap()
    {
        var bent = new (double, double)[] { (0, 0), (33, 0), (61, 14), (90, 14), (120, -5) };
        var r = BrookReaches.Split(bent, 3);
        Assert.True(r.Count >= 6, $"{r.Count} reaches");
        for (int i = 0; i + 1 < r.Count; i++) Assert.Equal(2, Shared(r[i], r[i + 1]));
        // straight reaches are convex: their common area is computed exactly
        var s = BrookReaches.Split(new (double, double)[] { (0, 0), (60, 45) }, 5);
        Assert.Equal(4, s.Count);
        for (int i = 0; i < s.Count; i++)
            for (int j = i + 1; j < s.Count; j++) Assert.True(Common(s[i], s[j]) < 0.01, $"reaches {i} and {j} overlap {Common(s[i], s[j]):0.000} m²");
        Assert.True(Common(s[0], s[0]) > 70, "the measure sees an overlap");
    }

    [Fact]
    public void CE5105_ACut_StandsAtLeastTheWidthFromAVertex()
    {
        // a vertex 0.5 m before the first target: the cut moves to 17 m (on the first segment) or 22.5 m (on the second) — the nearer
        var r = BrookReaches.Split(new (double, double)[] { (0, 0), (19.5, 0), (60, 0) }, 3);
        Assert.Equal(22.5, r[0].Max(p => p.X), 6);
        // no segment long enough: no cut
        var dense = Enumerable.Range(0, 21).Select(i => (i * 3.0, 0.0)).ToArray();
        Assert.Single(BrookReaches.Split(dense, 3));
    }
}
