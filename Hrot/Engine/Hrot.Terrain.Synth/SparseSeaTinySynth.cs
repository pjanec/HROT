using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5091</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6, stage B0) — the TINY sea for stage B1 (the water route) on TODAY's importer: a 4 × 4 km sea with
/// ONE authored sea polygon, a coast at its north edge, an ISLAND and a 3 m SHOAL on the line from the south, deep water to the north. One part, 10 m posts (the importer's
/// 1 m resample over 4 km is 16 M posts — light).
/// </summary>
public static class SparseSeaTinySynth
{
    public const string Name = "sparse-sea-tiny";
    public const double Half = 2000, Cell = 10, ShoreY = 1700;   // ⭐ 10 m posts: the committed input set stays small (~0.7 MB); the importer resamples
    public static readonly (double X, double Y) Island = (0, -300), ShoalCentre = (0, 700);
    public const double IslandRadius = 250, IslandTop = 15, ShoalRadius = 150, ShoalDepth = 3;

    public static float Height(double x, double y)
    {
        double h = y >= ShoreY ? 0.5 + (y - ShoreY) * 0.05 : -Math.Min(40, 12 + (ShoreY - y) * 0.02);   // 12 m just off the shore, 40 m far out
        h = Math.Max(h, Mound(x, y, Island, IslandRadius, IslandTop));
        h = Math.Max(h, Mound(x, y, ShoalCentre, ShoalRadius, -ShoalDepth));
        return (float)h;
    }

    private static double Mound(double x, double y, (double X, double Y) c, double r, double top)
    {
        double q = Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) / r;
        return q >= 1.4 ? double.NegativeInfinity : top - (top + 40) * (q / 1.4) * (q / 1.4);
    }

    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 4810000);
        int n = (int)Math.Round(2 * Half / Cell) + 1;
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(-Half, -Half, Cell, n, n, frame)))
        {
            var row = new float[n];
            for (int r = 0; r < n; r++)
            {
                double y = -Half + (n - 1 - r) * Cell;
                for (int c = 0; c < n; c++) row[c] = Height(-Half + c * Cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        // ⭐ the sea as FOUR rectangles round the island's square (±200 m round it): ⚠ CE-5104 — the importer treats EVERY post inside a sea polygon as wet and lowers it
        //   to the bed (CE-13092), so an island INSIDE the polygon is erased (measured: +15 m → −30 m); outside every water body it stays land. (The shoal is still
        //   carved away — the same gap; the route's shoal rule is proven by its rails.)
        double ix0 = Island.X - 200, ix1 = Island.X + 200, iy0 = Island.Y - 200, iy1 = Island.Y + 200;
        List<(double, double)> Rect(double x0, double y0, double x1, double y1) => new() { (x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0) };   // counter-clockwise
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), new List<AreaFeature>
        {
            new(Rect(-Half, -Half, Half, iy0), "sea") { Level = 0 },
            new(Rect(-Half, iy1, Half, ShoreY), "sea") { Level = 0 },
            new(Rect(-Half, iy0, ix0, iy1), "sea") { Level = 0 },
            new(Rect(ix1, iy0, Half, iy1), "sea") { Level = 0 },
        });
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, new (RoadClass, IReadOnlyList<(double X, double Y)>)[] { (RoadClass.Tertiary, new (double, double)[] { (-1500, ShoreY + 100), (1500, ShoreY + 100) }) });
        string rd = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, rd);
        SumoWriter.TryNetconvert(rd, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, -Half, -Half, Half, Half), "generator",
            w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6"); });
        return InputSetChecks.Check(dir);
    }
}
