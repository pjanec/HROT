namespace Hrot.Terrain.InputSet;

/// <summary>
/// ⭐⭐ <c>CE-5105</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3c B-1 / B-2) — a brook's centreline cut into REACHES of about
/// <see cref="ReachMetres"/>, each a water body of its own (one body has one still level, and a stream runs downhill). Adjacent reaches share their butt
/// edge exactly, so they touch and never overlap. Plain geometry, pure: both producers of an input set (the OSM import and the synth) use it.
/// </summary>
public static class BrookReaches
{
    /// <summary>A reach's arc length, m.</summary>
    public const double ReachMetres = 20;

    /// <summary>The longest a mitred corner reaches from the centreline, in half widths.</summary>
    private const double MitreLimit = 2;

    /// <summary>
    /// The closed, counter-clockwise rings of <paramref name="line"/> at <paramref name="width"/> m: one per reach, in the line's direction. A leftover shorter
    /// than half a reach joins the reach before it. A cut stands on a segment at least <paramref name="width"/> from either of its ends (moved along to the
    /// nearest such place); where the line has none, it is not cut there. Empty for a line without length.
    /// </summary>
    public static List<List<(double X, double Y)>> Split(IReadOnlyList<(double X, double Y)> line, double width)
    {
        var rings = new List<List<(double X, double Y)>>();
        var pts = new List<(double X, double Y)>(line.Count);
        foreach (var p in line)
            if (pts.Count == 0 || Distance(pts[^1], p) > 1e-6) pts.Add(p);
        if (pts.Count < 2 || !(width > 0)) return rings;

        var at = new double[pts.Count];   // the arc length at each vertex
        for (int i = 1; i < pts.Count; i++) at[i] = at[i - 1] + Distance(pts[i - 1], pts[i]);
        double total = at[^1];

        var cuts = new List<(int Segment, double S)>();
        double last = 0;
        for (double target = ReachMetres; total - target >= ReachMetres / 2; target += ReachMetres)
        {
            int segment = -1;
            double best = double.MaxValue, s = 0;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                double lo = Math.Max(at[i] + width, last + width), hi = at[i + 1] - width;
                if (hi < lo) continue;
                double here = Math.Clamp(target, lo, hi), off = Math.Abs(here - target);
                if (off < best) { best = off; s = here; segment = i; }
            }
            // no place left, or the nearest one belongs to a later target: this cut is not made
            if (segment < 0 || best > ReachMetres / 2) continue;
            cuts.Add((segment, s));
            last = s;
        }

        double half = width / 2;
        int from = 0;                       // the first vertex after the reach's start
        (int Segment, double S)? start = null;
        for (int k = 0; k <= cuts.Count; k++)
        {
            (int Segment, double S)? end = k < cuts.Count ? cuts[k] : null;
            int to = end?.Segment ?? pts.Count - 2;   // the last segment the reach runs on
            var right = new List<(double X, double Y)>();
            var left = new List<(double X, double Y)>();
            void Add((double X, double Y) p, (double X, double Y) offset)
            {
                right.Add((p.X - offset.X, p.Y - offset.Y));
                left.Add((p.X + offset.X, p.Y + offset.Y));
            }
            void Butt(int segment, double s)
            {
                var n = Normal(pts[segment], pts[segment + 1]);
                double t = (s - at[segment]) / (at[segment + 1] - at[segment]);
                var p = (pts[segment].X + (pts[segment + 1].X - pts[segment].X) * t, pts[segment].Y + (pts[segment + 1].Y - pts[segment].Y) * t);
                Add(p, (n.X * half, n.Y * half));
            }

            Butt(start?.Segment ?? 0, start?.S ?? 0);
            for (int v = from + 1; v <= to; v++) Add(pts[v], Mitre(pts[v - 1], pts[v], pts[v + 1], half));
            if (end is { } e) Butt(e.Segment, e.S);
            else Butt(pts.Count - 2, total);

            left.Reverse();
            var ring = new List<(double X, double Y)>(right.Count + left.Count + 1);
            ring.AddRange(right);   // forward on the right, back on the left: counter-clockwise
            ring.AddRange(left);
            ring.Add(ring[0]);
            rings.Add(ring);
            start = end;
            from = to;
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
        double k = Math.Min(MitreLimit, 1 / Math.Max(1e-9, x * a.X + y * a.Y));
        return (x * half * k, y * half * k);
    }
}
