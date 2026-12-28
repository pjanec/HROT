using Clipper2Lib;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5511</c> (docs/designs/terrain/DESIGN_Archipelago_Showcase.md §0.2, "shore sand") — a beach along every low shore. 🔒 User (via unreal-ig,
/// NOTE_UnrealIg_To_Terrain_Shore_Sand, `2026-12-27`): <i>"most slopes are grass close to the water - looks more like flooded meadow than a seashore - i would expect a
/// band of sand beach around the shore"</i>. From each coast point (every <see cref="Station"/> m) the band runs inland, along the inward normal, while the ground stays at
/// or below <see cref="Top"/> and at most <see cref="MaxDepth"/>: a flat shore gets a wide beach, a steep or cliffed one little or none. 📐 Measured on Ko Phawt:
/// 55 % of the land 2–10 m from the water is ≤ 2 m high, 19 % at 20–30 m, 5 % beyond 30 m.
/// </summary>
public static class ShoreSand
{
    /// <summary>The highest ground a beach reaches (m above the sea), its widest (m), the spacing of the coast stations and of the inland steps (m).</summary>
    public const double Top = 4, MaxDepth = 30, Station = 5, Step = 2;

    /// <summary>The beach along <paramref name="coast"/> (one counter-clockwise land ring), as polygons inside it; <paramref name="heightAt"/> is the ground at a point.</summary>
    public static PathsD Band(PathD coast, Func<double, double, double> heightAt)
    {
        int n = coast.Count;
        if (n > 1 && coast[0] == coast[^1]) n--;
        if (n < 3) return new PathsD();
        // the stations along the ring, each with its inward normal (left of travel on a counter-clockwise ring) and how far the beach reaches
        var stations = new List<(double X, double Y, double Nx, double Ny, double Depth)>();
        for (int i = 0; i < n; i++)
        {
            var a = coast[i]; var b = coast[(i + 1) % n];
            double dx = b.x - a.x, dy = b.y - a.y, len = Math.Sqrt(dx * dx + dy * dy);
            if (len <= 0) continue;
            double nx = -dy / len, ny = dx / len;
            for (double t = 0; t < len; t += Station)
            {
                double x = a.x + dx * t / len, y = a.y + dy * t / len, d = 0;
                while (d + Step <= MaxDepth && heightAt(x + nx * (d + Step), y + ny * (d + Step)) <= Top) d += Step;
                stations.Add((x, y, nx, ny, d));
            }
        }
        var quads = new PathsD();
        for (int i = 0; i < stations.Count; i++)
        {
            var p = stations[i]; var q = stations[(i + 1) % stations.Count];
            if (p.Depth <= 0 && q.Depth <= 0) continue;
            // a little seaward overlap so the band closes on the waterline; the land cut below trims it back
            quads.Add(new PathD(new[]
            {
                new PointD(p.X - p.Nx, p.Y - p.Ny), new PointD(q.X - q.Nx, q.Y - q.Ny),
                new PointD(q.X + q.Nx * q.Depth, q.Y + q.Ny * q.Depth), new PointD(p.X + p.Nx * p.Depth, p.Y + p.Ny * p.Depth),
            }));
        }
        if (quads.Count == 0) return new PathsD();
        var band = Clipper.Union(quads, new PathsD(), FillRule.NonZero, 2);
        return Clipper.Intersect(band, new PathsD { coast }, FillRule.NonZero, 2);
    }

    /// <summary><paramref name="paths"/> with every hole cut open: a polygon that holds a hole is split by a north–south line through that hole, until none is left.
    /// ⭐ An area feature holds one ring, and dropping a hole fills it — a beach all round an islet would turn the whole islet to sand.</summary>
    public static PathsD WithoutHoles(PathsD paths)
    {
        var all = Clipper.Union(paths, new PathsD(), FillRule.NonZero, 2);
        var hole = all.FirstOrDefault(p => Clipper.Area(p) < 0);
        if (hole == null) return all;
        var b = Clipper.GetBounds(all); var h = Clipper.GetBounds(new PathsD { hole });
        double cut = (h.left + h.right) / 2;
        var west = Clipper.Intersect(all, new PathsD { Rect(b.left - 1, b.top - 1, cut, b.bottom + 1) }, FillRule.NonZero, 2);
        var east = Clipper.Intersect(all, new PathsD { Rect(cut, b.top - 1, b.right + 1, b.bottom + 1) }, FillRule.NonZero, 2);
        var result = WithoutHoles(west);
        result.AddRange(WithoutHoles(east));
        return result;
    }

    private static PathD Rect(double x0, double y0, double x1, double y1) => new(new[] { new PointD(x0, y0), new PointD(x1, y0), new PointD(x1, y1), new PointD(x0, y1) });
}
