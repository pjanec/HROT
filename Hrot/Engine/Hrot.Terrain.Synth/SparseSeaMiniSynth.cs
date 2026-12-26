using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5091</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6, stage B0) — the LIGHT sea test terrain for sparse terrain: a 20 × 20 km SEA with a 3 km piece of
/// coast at its north edge, ONE 1.5 × 1 km fine coastal INSET (a harbour basin 15 m deep, a quay, a beach), an ISLAND and a 3 m SHOAL on the line from the south to the
/// harbour, and a dredged approach. ⭐ ONE set with a <see cref="SetLayout"/>, like <see cref="SparseLandMiniSynth"/>: the <c>harbour</c> inset (1 m) and the outer (50 m).
/// </summary>
public static class SparseSeaMiniSynth
{
    public const string Name = "sparse-sea-mini";
    public const double Half = 10000, OuterCell = 50, InsetCell = 1, RingM = 100;
    public const double CoastHalfWidth = 1500, ShoreY = 8000, BeachTop = 2.5;
    public const double InsetMinX = -750, InsetMinY = 7600, InsetMaxX = 750, InsetMaxY = 8600;
    public const double BasinHalfWidth = 200, BasinFromY = 7900, QuayY = 8250, BasinDepth = 15, QuayTop = 2.0;
    public static readonly (double X, double Y) Island = (0, 0), ShoalCentre = (0, 4000);
    public const double IslandRadius = 600, IslandTop = 25, ShoalRadius = 400, ShoalDepth = 3;

    private static bool Land(double x, double y) => Math.Abs(x) <= CoastHalfWidth && y >= ShoreY;
    private static bool InBasin(double x, double y) => Math.Abs(x) <= BasinHalfWidth && y >= BasinFromY && y <= QuayY;

    public static float Height(double x, double y)
    {
        double h;
        if (InBasin(x, y)) h = -BasinDepth;
        else if (Land(x, y))
        {
            double up = y - ShoreY;
            h = 0.5 + Math.Min(40, up * 0.04) + (Math.Abs(x) <= BasinHalfWidth + 80 && y > QuayY && y < QuayY + 60 ? QuayTop - 0.5 : 0);
        }
        else
        {
            double dx = Math.Max(0, Math.Abs(x) - CoastHalfWidth), dy = Math.Max(0, ShoreY - y);
            double d = Math.Sqrt(dx * dx + dy * dy);
            h = -Math.Min(80, 2 + d * 0.03);   // a beach shelving out to deep water
            if (Math.Abs(x) <= BasinHalfWidth && y < BasinFromY && y > ShoreY - 2000) h = Math.Min(h, -16);   // the dredged approach
        }
        h = Math.Max(h, Mound(x, y, Island, IslandRadius, IslandTop));
        h = Math.Max(h, Mound(x, y, ShoalCentre, ShoalRadius, -ShoalDepth));
        if (Land(x, y)) h = Math.Max(h, Mound(x, y, Bluff, BluffRadius, BluffTop));   // ⭐ pass 4 — sentry B's bluff (sp-hull-down), on the coast, outside the inset
        return (float)h;
    }

    public static readonly (double X, double Y) Bluff = (1200, 8150);
    public const double BluffRadius = 120, BluffTop = 65;

    private static double Mound(double x, double y, (double X, double Y) c, double r, double top)
    {
        double q = Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) / r;
        return q >= 1.3 ? double.NegativeInfinity : top - (top + 30) * (q / 1.3) * (q / 1.3);
    }

    /// <summary>The sea: the whole map minus the coast's land; the basin is sea, and the island and the shoal lie inside it (the importer keeps them, CE-5104).</summary>
    public static List<AreaFeature> Water()
    {
        var ring = new List<(double X, double Y)>
        {
            (-Half, -Half), (Half, -Half), (Half, Half), (CoastHalfWidth, Half),
            (CoastHalfWidth, ShoreY), (BasinHalfWidth, ShoreY), (BasinHalfWidth, QuayY), (-BasinHalfWidth, QuayY), (-BasinHalfWidth, ShoreY), (-CoastHalfWidth, ShoreY),
            (-CoastHalfWidth, Half), (-Half, Half), (-Half, -Half),
        };
        return new List<AreaFeature> { new(ring, "sea") { Level = 0 } };
    }

    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (0, QuayY + 30), (0, InsetMaxY - 20) }),
        (RoadClass.Unclassified, new (double, double)[] { (-600, QuayY + 30), (600, QuayY + 30) }),
    };

    /// <summary>The set's layout: the outer and the harbour inset.</summary>
    public static SetLayout Layout() => new(
        new LayoutPart(-Half, -Half, Half, Half, OuterCell, InputSetLayout.OuterHeights), RingM,
        new[] { new LayoutInset("harbour", InsetMinX, InsetMinY, InsetMaxX, InsetMaxY, InsetCell, InputSetLayout.InsetHeights("harbour")) });

    // one grid of the ground, north row first: the part's bounds widened by ring
    internal static void WriteHeights(string dir, LayoutPart p, double ring, UtmFrame frame, Func<double, double, float> height)
    {
        double minX = p.MinX - ring, minY = p.MinY - ring, cell = p.CellM;
        int cols = (int)Math.Round((p.MaxX + ring - minX) / cell) + 1, rows = (int)Math.Round((p.MaxY + ring - minY) / cell) + 1;
        using var hw = new HeightsWriter(Path.Combine(dir, p.Heights), new HeightsInfo(minX, minY, cell, cols, rows, frame));
        var row = new float[cols];
        for (int r = 0; r < rows; r++)
        {
            double y = minY + (rows - 1 - r) * cell;
            for (int c = 0; c < cols; c++) row[c] = height(minX + c * cell, y);
            hw.WriteRow(row);
        }
    }

    /// <summary>Writes the whole sparse set to <paramref name="dir"/> and returns the format checks' findings.</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 4800000);
        var layout = Layout();
        WriteHeights(dir, layout.Outer, 0, frame, Height);
        foreach (var inset in layout.Insets) WriteHeights(dir, inset, layout.RingM, frame, Height);
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads());
        string rd = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, rd);
        SumoWriter.TryNetconvert(rd, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, -Half, -Half, Half, Half) { Layout = layout }, "generator",
            w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6"); });
        return InputSetChecks.Check(dir);
    }
}
