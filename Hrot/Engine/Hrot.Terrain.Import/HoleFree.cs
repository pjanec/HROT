using Clipper2Lib;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐ <c>CE-5511</c> / <c>CE-5512</c> — polygons with every hole cut open. An area of the input set or the world (a wood, a sand patch) holds ONE ring, and a hole
/// dropped is a hole FILLED: a beach round an islet would turn the islet to sand, a road loop through a wood would be planted over. ⭐ One implementation, used by the
/// archipelago synth's shore sand and the importer's road clearing.
/// </summary>
public static class HoleFree
{
    /// <summary><paramref name="paths"/> unioned, each polygon that holds a hole split by a north–south line through that hole, until none is left (same area).</summary>
    public static PathsD Split(PathsD paths)
    {
        var all = Clipper.Union(paths, new PathsD(), FillRule.NonZero, 2);
        var hole = all.FirstOrDefault(p => Clipper.Area(p) < 0);
        if (hole == null) return all;
        var b = Clipper.GetBounds(all); var h = Clipper.GetBounds(new PathsD { hole });
        double cut = (h.left + h.right) / 2;
        var west = Clipper.Intersect(all, new PathsD { Rect(b.left - 1, b.top - 1, cut, b.bottom + 1) }, FillRule.NonZero, 2);
        var east = Clipper.Intersect(all, new PathsD { Rect(cut, b.top - 1, b.right + 1, b.bottom + 1) }, FillRule.NonZero, 2);
        var result = Split(west);
        result.AddRange(Split(east));
        return result;
    }

    private static PathD Rect(double x0, double y0, double x1, double y1) => new(new[] { new PointD(x0, y0), new PointD(x1, y0), new PointD(x1, y1), new PointD(x0, y1) });
}
