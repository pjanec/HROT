namespace Hrot.Terrain.InputSet;

/// <summary>
/// ⭐⭐ <c>CE-5105</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3c B-1 / B-2) — a brook's centreline cut into REACHES of about
/// <see cref="ReachMetres"/>, each a water body of its own (one body has one still level, and a stream runs downhill). Adjacent reaches share their butt
/// edge exactly, so they touch and never overlap. Plain geometry, pure: both producers of an input set (the OSM import and the synth) use it.
/// </summary>
public static class BrookReaches
{
    /// <summary>A reach's arc length, m. ⭐ CE-5106 — a reach has one still level and stays wet only while it drops about 0.5 m, so the length sets the
    /// steepest brook that holds water (7 m: ~7 %). 📐 Coast's straight test line (up to 13 %) through the importer: 20 m 66 % wet, 10 m 84 %, 9 m 87 %,
    /// 8 m 91 %, 7 m 95 %; import time unchanged, about three times the bodies of 20 m.</summary>
    public const double ReachMetres = 7;

    /// <summary>The longest a mitred corner reaches from the centreline, in half widths.</summary>
    private const double MitreLimit = 2;

    /// <summary>
    /// The closed, counter-clockwise rings of <paramref name="line"/> at <paramref name="width"/> m: one per reach of about <paramref name="reachMetres"/>, in the
    /// line's direction. A leftover shorter than half a reach joins the reach before it. Cuts are at least <paramref name="width"/> apart, each at the place
    /// nearest its target: on a segment at least <paramref name="width"/> from either of its ends (square to it), or ⭐ CE-5106 ON a vertex along its BISECTOR
    /// (the end edge is the vertex ± the mitre offset) — only where the mitre is not clamped. Where the line offers neither, it is not cut there. Empty for a line
    /// without length.
    /// </summary>
    public static List<List<(double X, double Y)>> Split(IReadOnlyList<(double X, double Y)> line, double width, double reachMetres = ReachMetres)
    {
        var rings = new List<List<(double X, double Y)>>();
        var pts = new List<(double X, double Y)>(line.Count);
        foreach (var p in line)
            if (pts.Count == 0 || Distance(pts[^1], p) > 1e-6) pts.Add(p);
        if (pts.Count < 2 || !(width > 0)) return rings;

        var at = new double[pts.Count];   // the arc length at each vertex
        for (int i = 1; i < pts.Count; i++) at[i] = at[i - 1] + Distance(pts[i - 1], pts[i]);
        double total = at[^1];

        // a cut stands mid-segment (Vertex -1: at arc S on Segment) or ON a vertex (Segment is the one ending there)
        var cuts = new List<(int Segment, double S, int Vertex)>();
        double last = 0;
        for (double target = reachMetres; total - target >= reachMetres / 2; target += reachMetres)
        {
            (int Segment, double S, int Vertex) found = (-1, 0, -1);
            double best = double.MaxValue;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                double lo = Math.Max(at[i] + width, last + width), hi = at[i + 1] - width;
                if (hi < lo) continue;
                double here = Math.Clamp(target, lo, hi), off = Math.Abs(here - target);
                if (off < best) { best = off; found = (i, here, -1); }
            }
            for (int v = 1; v + 1 < pts.Count; v++)   // ⭐ CE-5106 — the vertices a densely digitised line offers
            {
                if (at[v] < last + width || at[v] > total - width) continue;
                double off = Math.Abs(at[v] - target);
                if (off < best && MitreFactor(pts[v - 1], pts[v], pts[v + 1]) < MitreLimit) { best = off; found = (v - 1, at[v], v); }
            }
            // no place left, or the nearest one belongs to a later target: this cut is not made
            if (found.Segment < 0 || best > reachMetres / 2) continue;
            cuts.Add(found);
            last = found.S;
        }

        double half = width / 2;
        int from = 0;                       // the segment the reach starts on
        (int Segment, double S, int Vertex)? start = null;
        for (int k = 0; k <= cuts.Count; k++)
        {
            (int Segment, double S, int Vertex)? end = k < cuts.Count ? cuts[k] : null;
            int to = end?.Segment ?? pts.Count - 2;   // the last segment the reach runs on
            var right = new List<(double X, double Y)>();
            var left = new List<(double X, double Y)>();
            void Add((double X, double Y) p, (double X, double Y) offset)
            {
                right.Add((p.X - offset.X, p.Y - offset.Y));
                left.Add((p.X + offset.X, p.Y + offset.Y));
            }
            void Corner(int v) => Add(pts[v], Mitre(pts[v - 1], pts[v], pts[v + 1], half));
            void Butt((int Segment, double S, int Vertex) c)
            {
                if (c.Vertex >= 0) { Corner(c.Vertex); return; }   // both reaches take these very points
                var (a, b) = (pts[c.Segment], pts[c.Segment + 1]);
                var n = Normal(a, b);
                double t = (c.S - at[c.Segment]) / (at[c.Segment + 1] - at[c.Segment]);
                Add((a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t), (n.X * half, n.Y * half));
            }

            Butt(start ?? (0, 0, -1));
            for (int v = from + 1; v <= to; v++) Corner(v);
            Butt(end ?? (pts.Count - 2, total, -1));

            left.Reverse();
            var ring = new List<(double X, double Y)>(right.Count + left.Count + 1);
            ring.AddRange(right);   // forward on the right, back on the left: counter-clockwise
            ring.AddRange(left);
            ring.Add(ring[0]);
            rings.Add(ring);
            start = end;
            from = end is { Vertex: >= 0 } c ? c.Vertex : to;
        }
        return rings;
    }

    private static double Distance((double X, double Y) a, (double X, double Y) b)
        => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

    /// <summary>The unit normal to the LEFT of a → b.</summary>
    private static (double X, double Y) Normal((double X, double Y) a, (double X, double Y) b)
    {
        double d = Distance(a, b);
        return (-(b.Y - a.Y) / d, (b.X - a.X) / d);
    }

    /// <summary>The offset to the left at the corner <paramref name="p"/>: the two segments' offsets meet (a mitre), clamped at <see cref="MitreLimit"/> half widths.</summary>
    private static (double X, double Y) Mitre((double X, double Y) before, (double X, double Y) p, (double X, double Y) after, double half)
    {
        var a = Normal(before, p);
        var b = Normal(p, after);
        double x = a.X + b.X, y = a.Y + b.Y, len = Math.Sqrt(x * x + y * y);
        if (len < 1e-9) return (a.X * half, a.Y * half);   // the line doubles back on itself
        x /= len; y /= len;
        double k = Math.Min(MitreLimit, MitreFactor(before, p, after));
        return (x * half * k, y * half * k);
    }

    /// <summary>How far the two offsets' meeting point lies from the corner, in half widths (unclamped; ∞ for a line doubling back).</summary>
    private static double MitreFactor((double X, double Y) before, (double X, double Y) p, (double X, double Y) after)
    {
        var a = Normal(before, p);
        var b = Normal(p, after);
        double x = a.X + b.X, y = a.Y + b.Y, len = Math.Sqrt(x * x + y * y);
        if (len < 1e-9) return double.PositiveInfinity;
        double cos = (x * a.X + y * a.Y) / len;
        return cos < 1e-9 ? double.PositiveInfinity : 1 / cos;
    }
}
