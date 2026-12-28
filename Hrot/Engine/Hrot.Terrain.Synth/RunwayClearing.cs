using System.Numerics;
using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5509</c> (docs/designs/terrain/DESIGN_Archipelago_Showcase.md §0.2, "runway width + clearing") — a runway as wide as the treeless band it lies in (at most 45 m), centred on it, and the woods held back from it.
/// 📐 OSM maps Peleliu's 04/22 as <c>width=12</c>, so it came out a 12 m strip down the middle of a ~65 m clearing (user, `2026-12-27`: <i>"just 12 m wide road … needs
/// to be full width of the current treeless band … some gap between the road and trees"</i>). <see cref="FitToBand"/> measures the band from the vegetation (the
/// median free distance each side, across the middle 80 % of the strip — the ends run into the woods) and returns the runway that fills it, re-centred on it;
/// <see cref="Corridor"/> is the strip and its two pads (<see cref="TerrainRunway.Areas"/> — the SAME shapes the world paves on load) grown by <see cref="Gap"/>:
/// the ground no tree may stand on.
/// </summary>
public static class RunwayClearing
{
    /// <summary>The clear ground between the paving and the first tree (m).</summary>
    public const double Gap = 20;
    /// <summary>The widest a runway is made: the standard runway (<see cref="TerrainRunway.DefaultWidth"/>, 45 m). 🔒 User, `2026-12-27`, on the 66 m band fill:
    /// <i>"66m is too much please make it 45m"</i>.</summary>
    public const double MaxWidth = TerrainRunway.DefaultWidth;
    /// <summary>The spacing of the measuring stations along the strip, the share of each end left out, and how far a ray looks for a tree (m).</summary>
    private const double Station = 25, EndShare = 0.1, Reach = 150;

    /// <summary>
    /// <paramref name="runway"/> widened to the treeless band of <paramref name="vegetation"/> around it, at most <see cref="MaxWidth"/>, and moved across onto the band's
    /// middle; ⛔ never narrowed.
    /// No vegetation within reach ⇒ unchanged.
    /// </summary>
    public static GroundFeature FitToBand(GroundFeature runway, PathsD vegetation)
    {
        var (a, b) = (runway.Points[0], runway.Points[^1]);
        double len = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
        if (len <= 0) return runway;
        double ux = (b.X - a.X) / len, uy = (b.Y - a.Y) / len, nx = -uy, ny = ux;   // n: the left of A→B
        // only what is near the strip: the rays then test a handful of rings
        double pad = Reach + 1;
        var near = Clipper.Intersect(vegetation, new PathsD { new PathD(new[]
        {
            new PointD(a.X + nx * pad, a.Y + ny * pad), new PointD(b.X + nx * pad, b.Y + ny * pad),
            new PointD(b.X - nx * pad, b.Y - ny * pad), new PointD(a.X - nx * pad, a.Y - ny * pad),
        }) }, FillRule.NonZero, 2);
        if (near.Count == 0) return runway;
        var left = new List<double>(); var right = new List<double>();
        for (double t = len * EndShare; t <= len * (1 - EndShare); t += Station)
        {
            double px = a.X + ux * t, py = a.Y + uy * t;
            left.Add(Free(near, px, py, nx, ny));
            right.Add(Free(near, px, py, -nx, -ny));
        }
        double l = Median(left), r = Median(right);
        double width = Math.Min(Math.Round(l + r), MaxWidth);
        if (width <= (runway.Width ?? 0)) return runway;
        double s = (l - r) / 2;   // toward the wider side
        (double, double) Shift((double X, double Y) p) => (Math.Round(p.X + nx * s, 2), Math.Round(p.Y + ny * s, 2));
        return runway with { Points = runway.Points.Select(Shift).ToList(), Width = width };
    }

    /// <summary>The ground <paramref name="runway"/>'s strip and pads cover, grown by <paramref name="gap"/>.</summary>
    public static PathsD Corridor(GroundFeature runway, double gap = Gap)
    {
        var (a, b) = (runway.Points[0], runway.Points[^1]);
        var r = TerrainRunway.Fit(runway.Label ?? "runway", new Vector2((float)a.X, (float)a.Y), new Vector2((float)b.X, (float)b.Y),
            (float)(runway.Width is > 0 ? runway.Width.Value : TerrainRunway.DefaultWidth), (_, _) => 0f);
        var areas = new PathsD(r.Areas().Select(q => new PathD(q.Select(v => new PointD(v.X, v.Y)))));
        return Clipper.InflatePaths(Clipper.Union(areas, new PathsD(), FillRule.NonZero, 2), gap, JoinType.Round, EndType.Polygon, 2, 2);
    }

    /// <summary><paramref name="areas"/> with <paramref name="clear"/> cut out; an area it does not touch is kept as it was. ⛔ A cut that would leave a HOLE throws —
    /// an area feature has no holes, and dropping one would fill the clearing.</summary>
    public static List<AreaFeature> Cut(IEnumerable<AreaFeature> areas, PathsD clear)
    {
        int ignored = -1;
        return Cut(areas, clear, ref ignored);
    }

    /// <summary>As <see cref="Cut(IEnumerable{AreaFeature}, PathsD)"/>, but an area the cut would leave with a hole is KEPT whole and counted in <paramref name="keptWhole"/>
    /// (⭐ CE-5511: a beach round an island inside one wood polygon must not throw). <paramref name="keptWhole"/> = −1 on entry ⇒ throw instead.</summary>
    public static List<AreaFeature> Cut(IEnumerable<AreaFeature> areas, PathsD clear, ref int keptWhole)
    {
        var bounds = Clipper.GetBounds(clear);
        var result = new List<AreaFeature>();
        foreach (var area in areas)
        {
            var ring = new PathD(area.Ring.Select(p => new PointD(p.X, p.Y)));
            if (clear.Count == 0 || !Clipper.GetBounds(ring).Intersects(bounds)) { result.Add(area); continue; }
            var left = Clipper.Difference(new PathsD { ring }, clear, FillRule.NonZero, 2);
            if (Math.Abs(left.Sum(Clipper.Area) - Math.Abs(Clipper.Area(ring))) < 0.01) { result.Add(area); continue; }   // within the bounds, but clear of it
            if (left.Any(p => Clipper.Area(p) < -1))   // a boolean op's outers come out positive, its holes negative
            {
                if (keptWhole < 0) throw new InvalidDataException("a runway's clearing lies wholly inside one vegetation area: cutting it would leave a hole");
                keptWhole++; result.Add(area); continue;
            }
            foreach (var p in left)
            {
                if (Math.Abs(Clipper.Area(p)) <= 1) continue;
                result.Add(area with { Ring = p.Append(p[0]).Select(q => (Math.Round(q.x, 2), Math.Round(q.y, 2))).ToList() });
            }
        }
        return result;
    }

    /// <summary>Is (<paramref name="x"/>, <paramref name="y"/>) inside <paramref name="paths"/> (holes counted)?</summary>
    public static bool Inside(PathsD paths, double x, double y)
    {
        int winding = 0;
        var pt = new PointD(x, y);
        foreach (var p in paths)
            if (Clipper.PointInPolygon(pt, p) != PointInPolygonResult.IsOutside) winding += Clipper.Area(p) >= 0 ? 1 : -1;
        return winding > 0;
    }

    // the free distance from (x, y) along (dx, dy) to the first vegetation, 1 m steps, at most Reach
    private static double Free(PathsD veg, double x, double y, double dx, double dy)
    {
        for (int k = 0; k < Reach; k++)
            if (Inside(veg, x + dx * k, y + dy * k)) return k;
        return Reach;
    }

    private static double Median(List<double> v)
    {
        v.Sort();
        return v.Count == 0 ? 0 : v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }
}
