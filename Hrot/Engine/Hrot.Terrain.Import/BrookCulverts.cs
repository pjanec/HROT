using Clipper2Lib;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐⭐ <c>CE-5105</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3c B-5) — a brook never crosses a road: OSM rarely tags the culvert at a crossing, and a
/// brook polygon over a road would make every car route along it a ford. Every <c>stream</c> body loses the on-ground road corridors; each part left is its own
/// body (its own still level). Other water kinds are untouched.
/// </summary>
internal static class BrookCulverts
{
    /// <summary>Parts smaller than this (m²) are dropped.</summary>
    private const double MinPart = 1.0;

    public static List<WorldWater> Cut(IReadOnlyList<WorldWater> water, PathsD roads, ImportReport rep)
    {
        var result = new List<WorldWater>(water.Count);
        foreach (var body in water)
        {
            if (body.Kind != WaterBed.Stream || roads.Count == 0 || body.Ring.Count < 3) { result.Add(body); continue; }
            var ring = new PathD(body.Ring.Select(p => new PointD(p.X, p.Y)));
            if (Clipper.Intersect(new PathsD { ring }, roads, FillRule.NonZero, 3).Sum(p => Math.Abs(Clipper.Area(p))) < 0.01) { result.Add(body); continue; }
            rep.BrookCulverts++;
            foreach (var part in Clipper.Difference(new PathsD { ring }, roads, FillRule.NonZero, 3))
                if (Clipper.Area(part) >= MinPart)   // counter-clockwise outer rings only (a negative area is a hole)
                    result.Add(body with { Ring = part.Select(p => (Math.Round(p.x, 3), Math.Round(p.y, 3))).ToList() });
        }
        return result;
    }
}
