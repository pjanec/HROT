using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5090</c> (docs/designs/naval/DESIGN_Open_Sea_Navigation.md §6, the measurement terrain) — the OPEN-SEA test terrain: a 40 × 40 km sea with a small piece of
/// continent at its north edge (6 × 5 km of coast, hills), a HARBOUR dredged into it (a 15 m basin, a quay), an ISLAND and a 3 m SHOAL squarely on the direct line from
/// the south to the harbour (an open-sea ship must go ROUND both — user <c>2026-12-23</c>: "it should not ignore islands, it should avoid them"), and a second island off
/// that line. ⭐ Its purpose is to MEASURE whether one world can hold a huge sea next to a small land area (the spatial grids, the navmesh, the heights) before the
/// large-sea design is written; the height grid is coarse (<see cref="DefaultCell"/>, 20 m ⇒ 16 MB) and its cell is an option.
/// </summary>
public static class OpenSeaSynth
{
    public const string Name = "opensea";
    public const double MinX = -20000, MinY = -20000, MaxX = 20000, MaxY = 20000, DefaultCell = 20.0;
    public const double SeaLevel = 0.0;

    /// <summary>The coast's piece of land: x in ±<see cref="LandHalfWidth"/>, north of <see cref="ShoreY"/> to the map's edge.</summary>
    public const double LandHalfWidth = 3000, ShoreBase = 15000;
    /// <summary>The harbour basin, dredged into the land: x in ±<see cref="BasinHalfWidth"/>, from the shore north to <see cref="QuayY"/>, <see cref="BasinDepth"/> deep.</summary>
    public const double BasinHalfWidth = 300, QuayY = 15500, BasinDepth = 15, QuayApron = 2.0;
    /// <summary>On the direct line south → harbour: the island and the shoal.</summary>
    public static readonly (double X, double Y) IslandOnTheLine = (0, 2000), Shoal = (0, 10000), IslandAside = (5000, 8000);
    public const double IslandRadius = 900, IslandTop = 40, IslandAsideRadius = 500, ShoalRadius = 600, ShoalDepth = 3;

    /// <summary>The coast's shoreline (input frame): a gentle wave about <see cref="ShoreBase"/>.</summary>
    public static double ShoreY(double x) => ShoreBase + 150 * Math.Sin(x / 700.0);

    private static bool InBasin(double x, double y) => Math.Abs(x) <= BasinHalfWidth && y <= QuayY && y >= ShoreY(x) - 1;

    /// <summary>The ground's height (the sea bed under water) at (x, y), input frame.</summary>
    public static float Height(double x, double y)
    {
        double h;
        bool land = Math.Abs(x) <= LandHalfWidth && y >= ShoreY(x);
        if (land)
        {
            double up = y - ShoreY(x);
            h = 1.5 + Math.Min(60, up * 0.02) + 6 * Math.Sin(x / 400.0) * Math.Cos(y / 530.0) * Math.Clamp(up / 300.0, 0, 1);
            if (InBasin(x, y)) h = -BasinDepth;
            else if (Math.Abs(x) <= BasinHalfWidth + 60 && y > QuayY && y < QuayY + 40) h = QuayApron;   // the quay's apron
        }
        else
        {
            // the sea bed: shelving away from the land patch, deep offshore
            double dx = Math.Max(0, Math.Abs(x) - LandHalfWidth), dy = Math.Max(0, ShoreY(Math.Clamp(x, -LandHalfWidth, LandHalfWidth)) - y);
            double d = Math.Sqrt(dx * dx + dy * dy);
            h = -Math.Min(150, 4 + d * 0.03);
            // the harbour's approach is dredged: a 400 m wide channel 16 m deep from the basin 2 km out to sea
            if (Math.Abs(x) <= 200 && y > ShoreBase - 2200) h = Math.Min(h, -16);
        }
        h = Math.Max(h, Mound(x, y, IslandOnTheLine, IslandRadius, IslandTop));
        h = Math.Max(h, Mound(x, y, IslandAside, IslandAsideRadius, IslandTop * 0.6));
        h = Math.Max(h, Mound(x, y, Shoal, ShoalRadius, -ShoalDepth));
        return (float)h;
    }

    /// <summary>A round hill (an island when its top is above the sea, a shoal when below): <paramref name="top"/> at its centre, falling to −30 m at 1.3 × its radius.</summary>
    private static double Mound(double x, double y, (double X, double Y) c, double r, double top)
    {
        double q = Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) / r;
        return q >= 1.3 ? double.NegativeInfinity : top - (top + 30) * (q / 1.3) * (q / 1.3);
    }

    /// <summary>One sea body: the whole map minus the land patch (the basin is part of the sea); islands and the shoal are the bed's height, not holes.</summary>
    public static List<AreaFeature> Water() => new() { new(SeaRing(), "sea") { Level = SeaLevel } };

    private static List<(double, double)> SeaRing()
    {
        var shore = new List<(double X, double Y)>();
        // east to west along the shore, the basin notched in
        for (double x = LandHalfWidth; x >= -LandHalfWidth - 1e-9; x -= 50)
        {
            if (x < BasinHalfWidth + 50 && x > BasinHalfWidth) { shore.Add((x, ShoreY(x))); shore.Add((BasinHalfWidth, ShoreY(BasinHalfWidth))); shore.Add((BasinHalfWidth, QuayY)); shore.Add((-BasinHalfWidth, QuayY)); shore.Add((-BasinHalfWidth, ShoreY(-BasinHalfWidth))); continue; }
            if (Math.Abs(x) <= BasinHalfWidth) continue;
            shore.Add((x, ShoreY(x)));
        }
        var ring = new List<(double X, double Y)> { (MinX, MinY), (MaxX, MinY), (MaxX, MaxY), (LandHalfWidth, MaxY) };
        ring.AddRange(shore);
        ring.Add((-LandHalfWidth, MaxY)); ring.Add((MinX, MaxY));
        var ccw = Ccw(ring);
        ccw.Add(ccw[0]);   // a closed ring (first == last)
        return ccw;
    }

    private static List<(double, double)> Ccw(List<(double X, double Y)> ring)
    {
        double a = 0;
        for (int i = 0; i < ring.Count; i++) { var p = ring[i]; var q = ring[(i + 1) % ring.Count]; a += p.X * q.Y - q.X * p.Y; }
        var r = new List<(double, double)>(ring.Count);
        if (a >= 0) foreach (var p in ring) r.Add(p); else for (int i = ring.Count - 1; i >= 0; i--) r.Add(ring[i]);
        return r;
    }

    /// <summary>A short net from the quay inland.</summary>
    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (0, QuayY + 20), (0, 17000), (-1500, 18500), (-2800, 19500) }),
        (RoadClass.Unclassified, new (double, double)[] { (0, 17000), (2000, 18000) }),
    };

    /// <summary>Lone trees on the land, on a fixed lattice off the roads and the harbour.</summary>
    public static List<(double X, double Y, double Z)> Trees()
    {
        var trees = new List<(double, double, double)>();
        for (double x = -2900; x <= 2900; x += 173)
            for (double y = 16000; y <= 19900; y += 151)
            {
                double jx = x + 31 * Math.Sin(y), jy = y + 27 * Math.Cos(x);
                if (Math.Abs(jx) < 80 || jy < ShoreY(jx) + 100) continue;
                trees.Add((jx, jy, Height(jx, jy)));
            }
        return trees;
    }

    /// <summary>
    /// ⭐ <c>CE-5095</c> — the SPARSE variant for the scale check (DESIGN_Sparse_Terrain_Build §7 <c>opensea</c>): the same ground, the 40 km outer at
    /// <paramref name="cell"/> m and three 2 × 2 km insets at 1 m — the harbour, a piece of the coast's inland, and the island on the line.
    /// </summary>
    public static SetLayout Layout(double cell = DefaultCell) => new(
        new LayoutPart(MinX, MinY, MaxX, MaxY, cell, InputSetLayout.OuterHeights), SparseSeaMiniSynth.RingM,
        new[]
        {
            new LayoutInset("harbour", -1000, 14500, 1000, 16500, 1, InputSetLayout.InsetHeights("harbour")),
            new LayoutInset("inland", -2800, 17500, -800, 19500, 1, InputSetLayout.InsetHeights("inland")),
            new LayoutInset("island", -1000, 1000, 1000, 3000, 1, InputSetLayout.InsetHeights("island")),
        });

    /// <summary>Writes the input set to <paramref name="dir"/> at <paramref name="cell"/> m (heights, water, roads, trees, empty buildings / walls, the manifest).</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log, double cell = DefaultCell, bool sparse = false)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 4790000);
        int cols = (int)Math.Round((MaxX - MinX) / cell) + 1, rows = (int)Math.Round((MaxY - MinY) / cell) + 1;
        if (sparse)
        {
            var layout = Layout(cell);
            SparseSeaMiniSynth.WriteHeights(dir, layout.Outer, 0, frame, Height);
            foreach (var inset in layout.Insets) SparseSeaMiniSynth.WriteHeights(dir, inset, layout.RingM, frame, Height);
        }
        else
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(MinX, MinY, cell, cols, rows, frame)))
        {
            var row = new float[cols];
            for (int r = 0; r < rows; r++)
            {
                double y = MinY + (rows - 1 - r) * cell;   // the first row is the north one
                for (int c = 0; c < cols; c++) row[c] = Height(MinX + c * cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), Trees());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads());
        string roads = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, roads);
        SumoWriter.TryNetconvert(roads, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, MinX, MinY, MaxX, MaxY) { Layout = sparse ? Layout(cell) : null }, "generator", w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/naval/DESIGN_Open_Sea_Navigation.md §6"); });
        return InputSetChecks.Check(dir);
    }
}
