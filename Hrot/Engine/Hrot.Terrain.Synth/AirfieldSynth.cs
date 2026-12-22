using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐⭐ <c>CE-13132</c> (📄 docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §14, §15) — the AIRFIELD TEST TERRAIN <c>airfield</c>, synthesized: 8 × 4 km of open
/// ground on which the airfield scenarios (<c>scenarios/demos/air/af-*</c>) draw their two runways. ⚠ The terrain holds the GROUND only — a runway is a scenario's
/// terrain feature (AF-16), compiled into its overlay; the constants here are where the scenarios draw them.
/// <list type="bullet">
/// <item>RUNWAY 1 (<see cref="Runway1West"/> → <see cref="Runway1East"/>, 2000 m, due east) on almost level ground, its approaches open and level to both map edges
/// (beyond an edge the ground runs on at the edge's height, so a plane 8 km out flies over level ground);</item>
/// <item>RUNWAY 2 (<see cref="Runway2West"/> → <see cref="Runway2East"/>, ~1600 m, slightly turned) ~3 km away — the divert — on ground rising <see cref="Slope"/>
/// (steeper than a runway's 1.5 % ⇒ the strip must be graded);</item>
/// <item>a SHED and a lone TREE standing on the parking side of runway 1's EAST end — some of its parking spots are not clear (the EQS spot filter);</item>
/// <item>a road north of runway 1, and lone trees elsewhere — none within 250 m of a runway's extended centre line.</item>
/// </list>
/// Pure and deterministic: no random stream, no input. ⭐ Every number the rails check is a constant here. The input frame is centred; a terrain-local point is
/// (x − <see cref="MinX"/>, y − <see cref="MinY"/>).
/// </summary>
public static class AirfieldSynth
{
    public const string Name = "airfield";
    public const double MinX = -4000, MinY = -2000, MaxX = 4000, MaxY = 2000, Cell = 10.0;

    /// <summary>The level ground's height, m, and the height the slope gains (runway 2's end of the map).</summary>
    public const double Base = 100, Slope = 0.022;
    /// <summary>The slope runs from this x over <see cref="SlopeRun"/> m, north of y = <see cref="SlopeFullY"/> (fading out to y = <see cref="SlopeFromY"/>).</summary>
    public const double SlopeFromX = 1000, SlopeRun = 2000, SlopeFromY = 0, SlopeFullY = 600;

    /// <summary>The runways' width, m.</summary>
    public const double RunwayWidth = 45;
    public static readonly (double X, double Y) Runway1West = (-1600, -900), Runway1East = (400, -900);
    public static readonly (double X, double Y) Runway2West = (1200, 900), Runway2East = (2800, 1100);

    /// <summary>The shed on the parking side (south) of runway 1's east end: its south-west and north-east corners.</summary>
    public static readonly (double X, double Y) ShedMin = (270, -985), ShedMax = (290, -975);
    public const double ShedHeight = 5;
    /// <summary>The lone tree on the same side.</summary>
    public static readonly (double X, double Y) PadTree = (360, -975);

    private static double Smooth(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>The natural ground at (x, y), m: level with a metre of undulation, rising east in the north. Level at every edge.</summary>
    public static float Height(double x, double y)
    {
        double rise = Slope * Math.Clamp(x - SlopeFromX, 0, SlopeRun) * Smooth((y - SlopeFromY) / (SlopeFullY - SlopeFromY));
        double edge = Smooth(Math.Min(Math.Min(x - MinX, MaxX - x), Math.Min(y - MinY, MaxY - y)) / 300);
        return (float)(Base + rise + edge * (0.6 * Math.Sin(x / 170.0) * Math.Cos(y / 140.0) + 0.4 * Math.Sin((x + y) / 260.0)));
    }

    /// <summary>How far (m) a point is from a runway's centre line extended to both sides without end.</summary>
    private static double OffLine((double X, double Y) a, (double X, double Y) b, double x, double y)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y;
        return Math.Abs((x - a.X) * dy - (y - a.Y) * dx) / Math.Sqrt(dx * dx + dy * dy);
    }

    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (-3900, -300), (-1000, -300), (3900, -300) }),
    };

    /// <summary>The pad tree, then lone trees on a fixed lattice — clear of the runways' lines, the road and the map's edges.</summary>
    public static List<(double X, double Y, double Z)> Trees()
    {
        var trees = new List<(double, double, double)> { (PadTree.X, PadTree.Y, Height(PadTree.X, PadTree.Y)) };
        for (double x = -3800; x <= 3800; x += 211)
            for (double y = -1850; y <= 1850; y += 193)
            {
                double jx = x + 40 * Math.Sin(y), jy = y + 35 * Math.Cos(x);
                if (OffLine(Runway1West, Runway1East, jx, jy) < 250 || OffLine(Runway2West, Runway2East, jx, jy) < 250 || Math.Abs(jy + 300) < 30) continue;
                trees.Add((jx, jy, Height(jx, jy)));
            }
        return trees;
    }

    public static List<Building> Buildings()
    {
        double z = Height((ShedMin.X + ShedMax.X) / 2, (ShedMin.Y + ShedMax.Y) / 2);
        var ring = new List<(double, double)> { (ShedMin.X, ShedMin.Y), (ShedMax.X, ShedMin.Y), (ShedMax.X, ShedMax.Y), (ShedMin.X, ShedMax.Y), (ShedMin.X, ShedMin.Y) };
        return new List<Building> { new("airfield-shed", ring, z, ShedHeight, "flat", null, new List<double> { z }, new List<Opening>()) };
    }

    /// <summary>Writes the input set to <paramref name="dir"/> and returns the problems <see cref="InputSetChecks"/> finds (none for a good set).</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 4790000);
        int cols = (int)Math.Round((MaxX - MinX) / Cell) + 1, rows = (int)Math.Round((MaxY - MinY) / Cell) + 1;
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(MinX, MinY, Cell, cols, rows, frame)))
        {
            var row = new float[cols];
            for (int r = 0; r < rows; r++)
            {
                double y = MinY + (rows - 1 - r) * Cell;   // the first row is the north one
                for (int c = 0; c < cols; c++) row[c] = Height(MinX + c * Cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), Buildings());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), Trees());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads());
        string roads = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, roads);
        SumoWriter.TryNetconvert(roads, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, MinX, MinY, MaxX, MaxY), "generator",
                       w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/air-attack/DESIGN_Airfields_And_Runways.md §14 CE-13132"); });
        return InputSetChecks.Check(dir);
    }
}
