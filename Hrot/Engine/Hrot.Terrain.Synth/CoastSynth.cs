using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐⭐ <c>CE-13104</c> (📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3b) — the COASTAL TEST TERRAIN <c>coast</c>, synthesized (user, <c>2026-12-20</c>:
/// <i>"go ahead with both leans"</i> — a real coast has no bathymetry in the DEM, and every feature must sit where the naval scenarios need it). A
/// 2 × 2 km input set written through the shared writers (heights, water, roads, trees, the manifest), the same files a real import reads:
/// <list type="bullet">
/// <item>the SEA (level 0 m) to the south; a gentle SANDY BEACH in the west (land 1 : 25, sea bed 1 : 40 — a landing craft can beach);</item>
/// <item>a steep ROCKY SHORE in the east (a 16 m cliff, the bed dropping to 25 m — a boat runs aground, men climb);</item>
/// <item>a QUAY in the east (x 450…600): a flat apron 2 m up, a vertical wall, 4.5 m of water at its foot; the ladder spot <see cref="QuayLadder"/>
/// (a template / placed ladder, link traversal LT-4, once those are built);</item>
/// <item>a RIVER flowing south into the sea in a flat valley (its water at sea level): a DEEP reach (3 m — swimming), a FORD (0.6 m — wading), the upper river;</item>
/// <item>a little ROAD behind the beach (and a lane down to it), a lane to the quay; lone trees on the hills.</item>
/// </list>
/// Pure and deterministic: no random stream, no input. ⭐ Every number the rails check is a constant here.
/// </summary>
public static class CoastSynth
{
    public const string Name = "coast";
    public const double MinX = -1000, MinY = -1000, MaxX = 1000, MaxY = 1000, Cell = 2.0;

    /// <summary>The sea's level, m (absolute).</summary>
    public const double SeaLevel = 0.0;
    /// <summary>The river's surface (an estuary at sea level), m.</summary>
    public const double RiverLevel = 0.0;
    /// <summary>The flat valley floor the river runs in, m.</summary>
    public const double ValleyFloor = 1.2;
    /// <summary>The river's half width, m.</summary>
    public const double RiverHalfWidth = 15;
    /// <summary>The ford: the river between these y (input frame) is <see cref="FordDepth"/> deep.</summary>
    public const double FordFromY = -120, FordToY = -90, FordDepth = 0.6;
    /// <summary>The quay: its wall runs along y = <see cref="QuayY"/> between these x; the apron is <see cref="QuayApron"/> m up, the water at its foot <see cref="QuayFoot"/> m deep.</summary>
    public const double QuayFromX = 450, QuayToX = 600, QuayY = -180, QuayApron = 2.0, QuayFoot = 4.5;
    /// <summary>The ladder spot on the quay wall (input frame): the top at the apron, facing the water (south).</summary>
    public static readonly (double X, double Y) QuayLadder = (525, -180);

    /// <summary>The shoreline's y at x: the beach (west), the rocky shore (east), the quay's straight wall, blended between x 0 and 200.</summary>
    public static double ShoreY(double x)
    {
        if (x >= QuayFromX && x <= QuayToX) return QuayY;
        double beach = -300 + 15 * Math.Sin(x / 180.0), rocky = -200 + 10 * Math.Sin(x / 90.0);
        double t = Math.Clamp(x / 200.0, 0, 1);
        return beach + (rocky - beach) * t;
    }

    /// <summary>The river's centre line x at y.</summary>
    public static double RiverX(double y) => -520 + 35 * Math.Sin((y + 300) / 220.0);

    /// <summary>How rocky the shore is at x: 0 the beach, 1 the rocks.</summary>
    private static double Rocky(double x) => Math.Clamp(x / 200.0, 0, 1);

    private static bool AtQuay(double x) => x >= QuayFromX && x <= QuayToX;

    /// <summary>The ground (and the sea bed) at (x, y), m — the input set's heights.</summary>
    public static float Height(double x, double y)
    {
        double s = y - ShoreY(x);   // + inland, − out at sea
        double rock = Rocky(x);
        if (s < 0)
        {
            double d = -s;
            if (AtQuay(x)) return (float)-Math.Min(8, QuayFoot + d * 0.05);   // the quay wall's foot: deep at once
            double beach = -d / 40.0, rocks = -Math.Min(25, 2 + d * 0.6);
            return (float)(beach + (rocks - beach) * rock);
        }
        double beachLand = s <= 100 ? 0.4 + s / 25.0 : 4.4 + (s - 100) * 0.03;
        double rockLand = s <= 17 ? 0.4 + s * 0.9 : 15.7 + (s - 17) * 0.02;
        double land = beachLand + (rockLand - beachLand) * rock;
        double inland = Math.Clamp((s - 120) / 200.0, 0, 1);
        land += inland * (6 * Math.Sin(x / 230.0) * Math.Cos(y / 310.0) + 4 * Math.Sin((x + y) / 170.0) + 10);
        if (AtQuay(x) && s < 90) land = s < 60 ? QuayApron : QuayApron + (land - QuayApron) * (s - 60) / 30.0;
        // the river's flat valley: the floor at the river's edges, banks rising 1 : 4 beyond 20 m
        double v = Math.Abs(x - RiverX(y)) - RiverHalfWidth;
        if (v < 80) land = Math.Min(land, ValleyFloor + Math.Max(0, v - 20) * 0.25);
        return (float)land;
    }

    /// <summary>The water bodies: the sea (level 0), the river's deep reach, its ford (0.6 m) and the upper river (all at the estuary's level).</summary>
    public static List<AreaFeature> Water()
    {
        double mouth = ShoreY(RiverX(-300));   // where the river meets the sea
        var list = new List<AreaFeature>
        {
            new(SeaRing(), "sea") { Level = SeaLevel },
            new(Reach(mouth, FordFromY, atTheSea: true), "river") { Level = RiverLevel },
            new(Reach(FordFromY, FordToY), "river") { Level = RiverLevel, Depth = FordDepth },
            new(Reach(FordToY, MaxY), "river") { Level = RiverLevel },
        };
        return list;
    }

    /// <summary>The sea: the shoreline west to east every 10 m (the quay's corners exact), then the far corners — a simple ring.</summary>
    private static List<(double, double)> SeaRing()
    {
        var shore = new List<(double X, double Y)>();
        for (double x = MinX; x <= MaxX + 1e-9; x += 10)
        {
            if (x > QuayFromX - 10 && x < QuayFromX) { shore.Add((x, ShoreY(x))); shore.Add((QuayFromX - 0.01, ShoreY(QuayFromX - 0.01))); shore.Add((QuayFromX, QuayY)); continue; }
            if (x > QuayToX && x < QuayToX + 10) { shore.Add((QuayToX, QuayY)); shore.Add((QuayToX + 0.01, ShoreY(QuayToX + 0.01))); shore.Add((x, ShoreY(x))); continue; }
            shore.Add((x, ShoreY(x)));
        }
        var ring = new List<(double, double)>(shore) { (MaxX, MinY), (MinX, MinY), shore[0] };
        return Ccw(ring);
    }

    /// <summary>The river between two y (input frame): its two banks every 10 m, closed.</summary>
    /// <remarks>⭐ CE-5069 — the reach <paramref name="atTheSea"/> begins ON the sea's own shoreline (its 10 m vertices, <see cref="SeaShore"/>): the two
    /// bodies SHARE that edge. A straight mouth overlapped the sea's curved shore by a square metre or two, and the import (one body per water) merged the
    /// river into the sea.</remarks>
    private static List<(double, double)> Reach(double fromY, double toY, bool atTheSea = false)
    {
        var west = new List<(double, double)>(); var east = new List<(double, double)>();
        double xw = RiverX(fromY) - RiverHalfWidth, xe = RiverX(fromY) + RiverHalfWidth;
        if (atTheSea) { west.Add((xw, SeaShore(xw))); east.Add((xe, SeaShore(xe))); fromY = Math.Max(SeaShore(xw), SeaShore(xe)) + 10; }
        for (double y = fromY; ; y = Math.Min(toY, y + 10))
        {
            double cx = RiverX(y);
            west.Add((cx - RiverHalfWidth, y)); east.Add((cx + RiverHalfWidth, y));
            if (y >= toY) break;
        }
        east.Reverse();
        var ring = new List<(double, double)>(west); ring.AddRange(east);
        if (atTheSea)   // back along the shore, east to west, through the sea's own vertices
            for (double x = Math.Floor(xe / 10) * 10; x > xw; x -= 10) if (x < xe) ring.Add((x, ShoreY(x)));
        ring.Add(west[0]);
        return Ccw(ring);
    }

    /// <summary>The sea polygon's shoreline at x: its 10 m vertices joined straight (what <see cref="SeaRing"/> writes), not the smooth <see cref="ShoreY"/>.</summary>
    private static double SeaShore(double x)
    {
        double x0 = Math.Floor(x / 10) * 10;
        return ShoreY(x0) + (ShoreY(x0 + 10) - ShoreY(x0)) * (x - x0) / 10;
    }

    /// <summary>A closed ring turned counter-clockwise (the input set's rule) — reversed when its signed area is negative.</summary>
    private static List<(double, double)> Ccw(List<(double X, double Y)> ring)
    {
        double a = 0;
        for (int i = 0; i + 1 < ring.Count; i++) a += ring[i].X * ring[i + 1].Y - ring[i + 1].X * ring[i].Y;
        if (a < 0) ring.Reverse();
        return ring.Select(p => (p.X, p.Y)).ToList();
    }

    /// <summary>The roads: one behind the beach (west of the river) with a lane down to the beach, and a lane to the quay.</summary>
    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (-990, -150), (-800, -150), (-650, -150), (-580, -150) }),
        (RoadClass.Unclassified, new (double, double)[] { (-800, -150), (-800, -260) }),
        (RoadClass.Unclassified, new (double, double)[] { (525, 600), (525, 200), (525, -120) }),
    };

    /// <summary>Lone trees on the hills (inland, off the river and the roads), on a fixed lattice.</summary>
    public static List<(double X, double Y, double Z)> Trees()
    {
        var trees = new List<(double, double, double)>();
        for (double x = -950; x <= 950; x += 97)
            for (double y = 0; y <= 950; y += 89)
            {
                double jx = x + 23 * Math.Sin(y), jy = y + 19 * Math.Cos(x);
                if (Math.Abs(jx - RiverX(jy)) < 120 || Math.Abs(jx - 525) < 30 || Math.Abs(jy + 150) < 30) continue;
                trees.Add((jx, jy, Height(jx, jy)));
            }
        return trees;
    }

    /// <summary>
    /// Writes the input set to <paramref name="dir"/> (heights, water, roads — the net through netconvert when it is installed —, trees, empty
    /// buildings / walls, the manifest) and returns the problems <see cref="InputSetChecks"/> finds (none for a good set).
    /// </summary>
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
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), new List<Building>());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), Trees());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads());
        string roads = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, roads);
        SumoWriter.TryNetconvert(roads, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, MinX, MinY, MaxX, MaxY), "generator", w => { w.WriteString("name", "coast"); w.WriteString("design", "docs/designs/naval/DESIGN_Water_And_Boats.md §3b"); });
        return InputSetChecks.Check(dir);
    }
}
