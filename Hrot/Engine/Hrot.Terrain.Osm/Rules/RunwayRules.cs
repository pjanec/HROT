using Clipper2Lib;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐ <c>CE-13152</c> (AF-12; 📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §18) — <c>aeroway=runway</c> LINES become the terrain's runways: one <c>ground</c> feature of mode <see cref="Mode"/> per runway (its two
/// thresholds and its width), which the world expands on load exactly as a drawn one (graded strip, paving, pads, the runway table — <c>FeatureExpander.Runway</c>). ⛔ No second runway maker.
/// <list type="bullet">
/// <item>ways that share an end node and run on in the same direction are ONE runway (a mapper splits it at a displaced threshold or a change of surface);</item>
/// <item>the width is OSM's <c>width</c>, else 30 m for grass, earth or gravel and 45 m for a paved or unstated surface;</item>
/// <item>cut to the imported area; what is left shorter than <see cref="TerrainRunway.MinLength"/>, a water runway, and one mapped only as an AREA (no centreline) are left out.</item>
/// </list>
/// </summary>
public static class RunwayRules
{
    public const string Mode = "runway";
    public const double UnpavedWidth = 30;
    /// <summary>Two ways are one runway when their directions differ by less than this (deg).</summary>
    private const double SameLineDeg = 5;
    private static readonly HashSet<string> Unpaved = new(StringComparer.Ordinal) { "grass", "dirt", "earth", "ground", "gravel", "fine_gravel", "compacted", "sand", "unpaved", "clay", "mud", "snow" };

    public static List<GroundFeature> Apply(OsmModel model, AreaBounds bounds)
    {
        var ways = new GeometryAssembler(model)
            .Lines(t => OsmTags.Is(t, "aeroway", "runway") && !OsmTags.Is(t, "surface", "water") && !OsmTags.Is(t, "area", "yes"))
            .Where(l => l.NodeIds[0] != l.NodeIds[^1]).OrderBy(l => l.WayId).ToList();
        var used = new bool[ways.Count];
        var result = new List<GroundFeature>();
        for (int i = 0; i < ways.Count; i++)
        {
            if (used[i]) continue;
            used[i] = true;
            var (a, b) = (ways[i].Points[0], ways[i].Points[^1]);
            var (na, nb) = (ways[i].NodeIds[0], ways[i].NodeIds[^1]);
            for (bool grew = true; grew;)
            {
                grew = false;
                for (int j = i + 1; j < ways.Count; j++)
                {
                    if (used[j]) continue;
                    var w = ways[j]; var (p, q) = (w.Points[0], w.Points[^1]); var (np, nq) = (w.NodeIds[0], w.NodeIds[^1]);
                    if (nb == np && Same(a, b, p, q)) { b = q; nb = nq; }
                    else if (nb == nq && Same(a, b, q, p)) { b = p; nb = np; }
                    else if (na == nq && Same(a, b, p, q)) { a = p; na = np; }
                    else if (na == np && Same(a, b, q, p)) { a = q; na = nq; }
                    else continue;
                    used[j] = grew = true;
                }
            }
            foreach (var piece in Polygons.ClipLines(new PathD { a, b }, bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY))
            {
                if (piece.Count < 2 || Length(piece[0], piece[^1]) < TerrainRunway.MinLength + 0.1) continue;   // the 0.1: rounded to centimetres below
                result.Add(new GroundFeature(new[] { Cm(piece[0]), Cm(piece[^1]) }, false, Mode, null, WidthOf(ways[i].Tags), "runway " + (OsmTags.Get(ways[i].Tags, "ref") ?? "w" + ways[i].WayId), 0));
            }
        }
        return result;
    }

    private static double WidthOf(IReadOnlyDictionary<string, string> tags)
        => BuildingRules.ParseNumber(OsmTags.Get(tags, "width")) is double w && w >= TerrainRunway.MinWidth ? w
         : Unpaved.Contains(OsmTags.Get(tags, "surface") ?? "") ? UnpavedWidth : TerrainRunway.DefaultWidth;

    private static double Length(PointD p, PointD q) => Math.Sqrt((q.x - p.x) * (q.x - p.x) + (q.y - p.y) * (q.y - p.y));

    private static bool Same(PointD a, PointD b, PointD p, PointD q)
    {
        double l = Length(a, b) * Length(p, q);
        return l > 0 && ((b.x - a.x) * (q.x - p.x) + (b.y - a.y) * (q.y - p.y)) / l > Math.Cos(SameLineDeg * Math.PI / 180);
    }

    private static (double, double) Cm(PointD p) => (Math.Round(p.x, 2), Math.Round(p.y, 2));
}
