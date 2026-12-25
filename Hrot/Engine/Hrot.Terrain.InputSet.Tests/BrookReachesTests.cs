using Hrot.Terrain.InputSet;
using Xunit;

namespace Hrot.Terrain.InputSet.Tests;

/// <summary>
/// ⭐⭐ <c>CE-5105</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3c B-1 / B-2) — a brook's line cut into short reaches that touch on a shared butt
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
    public void CE5105_AStraightLine_IsCutIntoReaches_ALeftoverUnderHalfAReachJoinsTheLast()
    {
        var r = BrookReaches.Split(new (double, double)[] { (0, 0), (66, 0) }, 3, 20);
        Assert.Equal(new[] { 20.0, 20.0, 26.0 }, r.Select(LengthX).Select(l => Math.Round(l, 6)).ToArray());   // 6 m left over joins the third
        Assert.All(r, ring =>
        {
            Assert.Equal(ring[0], ring[^1]);                                   // closed
            Assert.True(Area(ring) > 0);                                       // counter-clockwise
            Assert.Equal(3.0, ring.Max(p => p.Y) - ring.Min(p => p.Y), 6);     // the width
        });
        Assert.Equal(new[] { 20.0, 20.0, 20.0, 10.0 }, BrookReaches.Split(new (double, double)[] { (0, 0), (70, 0) }, 3, 20).Select(LengthX).Select(l => Math.Round(l, 6)).ToArray());
        Assert.Single(BrookReaches.Split(new (double, double)[] { (0, 0), (7, 0) }, 3));
        Assert.Empty(BrookReaches.Split(new (double, double)[] { (0, 0) }, 3));
    }

    [Fact]
    public void CE5105_AdjacentReaches_ShareTheirCutEdge_AndNeverOverlap()
    {
        var bent = new (double, double)[] { (0, 0), (33, 0), (61, 14), (90, 14), (120, -5) };
        var r = BrookReaches.Split(bent, 3, 20);
        Assert.True(r.Count >= 6, $"{r.Count} reaches");
        for (int i = 0; i + 1 < r.Count; i++) Assert.Equal(2, Shared(r[i], r[i + 1]));
        // straight reaches are convex: their common area is computed exactly
        var s = BrookReaches.Split(new (double, double)[] { (0, 0), (60, 45) }, 5, 20);
        Assert.Equal(4, s.Count);
        for (int i = 0; i < s.Count; i++)
            for (int j = i + 1; j < s.Count; j++) Assert.True(Common(s[i], s[j]) < 0.01, $"reaches {i} and {j} overlap {Common(s[i], s[j]):0.000} m²");
        Assert.True(Common(s[0], s[0]) > 70, "the measure sees an overlap");
    }

    [Fact]
    public void CE5105_ACut_StandsOnAGentleVertex_ElseAtLeastTheWidthFromIt()
    {
        // ⭐ CE-5106 — a vertex 0.5 m before the first target: the cut is ON it
        var r = BrookReaches.Split(new (double, double)[] { (0, 0), (19.5, 0), (60, 0) }, 3, 20);
        Assert.Equal(19.5, r[0].Max(p => p.X), 6);
        // a SHARP vertex (the mitre is clamped) is never cut on: the cut stands on a segment, the width from the vertex
        var sharp = new (double, double)[] { (0, 0), (19.5, 0), (0, 4) };
        var s = BrookReaches.Split(sharp, 3, 20);
        Assert.Equal(2, s.Count);
        Assert.Equal(2, Shared(s[0], s[1]));
        var edge = s[0].Take(s[0].Count - 1).Where(p => s[1].Any(q => Math.Abs(p.X - q.X) < 1e-6 && Math.Abs(p.Y - q.Y) < 1e-6)).ToList();
        double mx = edge.Average(p => p.X), my = edge.Average(p => p.Y);
        Assert.Equal(3.0, Math.Sqrt((mx - 19.5) * (mx - 19.5) + my * my), 6);   // the width past the vertex, on the second segment
    }

    /// <summary>⭐ <c>CE-5106</c> — a densely digitised line (a node every 2 m, no segment long enough for a square cut at width 3) is still cut into reaches,
    /// on its vertices: shared edges, no overlap. 🔴 Red-proof: the vertex cuts dropped ⇒ one 120 m reach ⇒ red.</summary>
    [Fact]
    public void CE5106_ADenselyDigitisedLine_IsCutOnItsVertices()
    {
        var straight = Enumerable.Range(0, 61).Select(i => (i * 2.0, 0.0)).ToArray();
        var r = BrookReaches.Split(straight, 3);                                  // the default length
        Assert.InRange(r.Count, (int)(120 / (BrookReaches.ReachMetres + 1)), (int)(120 / (BrookReaches.ReachMetres - 1)));
        Assert.All(r.Take(r.Count - 1), ring => Assert.InRange(LengthX(ring), BrookReaches.ReachMetres - 2, BrookReaches.ReachMetres + 2));
        Assert.Equal(6, BrookReaches.Split(straight, 3, 20).Count);
        // a gentle arc (nodes every 2 m on a 100 m radius)
        var arc = Enumerable.Range(0, 61).Select(i => (100 * Math.Sin(i * 0.02), 100 * (1 - Math.Cos(i * 0.02)))).ToArray();
        var b = BrookReaches.Split(arc, 3, 20);
        Assert.Equal(6, b.Count);
        for (int i = 0; i + 1 < b.Count; i++)
        {
            Assert.Equal(2, Shared(b[i], b[i + 1]));
            // both are on their own side of the shared bisector edge: no area in common (each is checked against the other, cell by cell)
            Assert.True(Sampled(b[i], b[i + 1]) < 0.01, $"reaches {i} and {i + 1} overlap {Sampled(b[i], b[i + 1]):0.000} m²");
        }
        Assert.True(Sampled(b[0], b[0]) > 50, "the measure sees an overlap");
        // the reach length is the caller's
        Assert.Equal(12, BrookReaches.Split(straight, 3, 10).Count);
    }

    /// <summary>The area two rings (any shape) have in common, sampled on a 5 cm grid at cell centres (m²).</summary>
    private static double Sampled(IReadOnlyList<(double X, double Y)> a, IReadOnlyList<(double X, double Y)> b)
    {
        static bool In(IReadOnlyList<(double X, double Y)> r, double x, double y)
        {
            bool inside = false;
            for (int i = 0, j = r.Count - 2; i < r.Count - 1; j = i++)
                if ((r[i].Y > y) != (r[j].Y > y) && x < (r[j].X - r[i].X) * (y - r[i].Y) / (r[j].Y - r[i].Y) + r[i].X) inside = !inside;
            return inside;
        }
        const double step = 0.05;
        int n = 0;
        for (double x = Math.Max(a.Min(p => p.X), b.Min(p => p.X)) + step / 2; x < Math.Min(a.Max(p => p.X), b.Max(p => p.X)); x += step)
            for (double y = Math.Max(a.Min(p => p.Y), b.Min(p => p.Y)) + step / 2; y < Math.Min(a.Max(p => p.Y), b.Max(p => p.Y)); y += step)
                if (In(a, x, y) && In(b, x, y)) n++;
        return n * step * step;
    }
}
