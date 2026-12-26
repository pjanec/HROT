using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5500</c> (HANDOFF_Zones_To_Terrain_Big_Land_Preset; docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6) — the BIG sparse LAND test terrain: a 40 × 40 km
/// COARSE land at 20 m (rolling hills, ONE north–south river with ONE road BRIDGE, two woods) and THREE 2 × 2 km TOWN insets at 1 m (a street grid, houses, an open
/// square at the centre), about 6 km apart and joined by roads across the outer — so a route from one town to another runs on the coarse mesh between them
/// (🔒 user `2026-12-25`: "navigation from the city to another city across the low-res terrain"). Always written as ONE sparse input set (a manifest
/// <c>layout</c>, schemaVersion 2). Deterministic: the ground is a closed-form function, so the same build writes the same bytes. Generated, never committed.
/// ⭐ Reuses <see cref="SparseLandMiniSynth"/>'s river reach and house and <see cref="SparseSeaMiniSynth"/>'s heights writer — no copies.
/// </summary>
public static class BigLandSynth
{
    public const string Name = "bigland";
    public const double Half = 20000, OuterCell = 20, InsetCell = 1, RingM = 100, TownHalf = 1000;

    /// <summary>The three towns: each one's name and its SQUARE (the inset's centre, input frame). ⭐ Named in the handoff report: zones writes
    /// <c>sp-big-land-town-to-town</c> against them.</summary>
    public static readonly (string Name, double X, double Y)[] Towns =
    {
        ("westford", -6000, 0),
        ("midtown", 0, 0),
        ("eastvale", 5000, 3500),
    };

    /// <summary>The river: its centre line (between westford and midtown), half width, still level, depth; the road bridge crosses it at <see cref="BridgeY"/>.</summary>
    public const double RiverHalf = 20, RiverLevel = 80, RiverDepth = 3, BridgeY = 0, BridgeReach = 250;
    public static double RiverX(double y) => -3000 + 400 * Math.Sin(y / 1800.0);

    /// <summary>The town street grid's pitch and extent from the square (m), the open square's half size, the houses' spacing along a street.</summary>
    public const double StreetPitch = 250, StreetExtent = 750, SquareHalf = 60, HousePitch = 50, HouseSetback = 15;

    /// <summary>The ground (the river's bed under its water), input frame.</summary>
    public static float Height(double x, double y)
    {
        double h = 110 + 30 * Math.Sin(x / 2500.0) * Math.Cos(y / 3100.0) + 15 * Math.Sin((x + y) / 1300.0);
        // the valley: within 500 m of the river the ground eases down to 82 m, so the river's still level sits below its banks everywhere
        double dr = Math.Abs(x - RiverX(y));
        double valley = Math.Clamp((dr - 80) / 420.0, 0, 1);
        h = 82 + (Math.Max(h, 82) - 82) * valley;
        if (dr < RiverHalf) h = RiverLevel - RiverDepth;
        return (float)h;
    }

    public static List<AreaFeature> Water() => new()
    {
        new(SparseLandMiniSynth.RiverReach(RiverX, RiverHalf, -Half, Half), "river") { Level = RiverLevel },
    };

    public static List<AreaFeature> Woods() => new()
    {
        new(Box(1500, 1200, 3500, 2600), "forest", Density: 0.6),     // across the midtown – eastvale road
        new(Box(-12000, -6000, -9000, -3000), "forest", Density: 0.5),   // away from every road
    };

    private static List<(double, double)> Box(double x0, double y0, double x1, double y1) => new() { (x0, y0), (x1, y0), (x1, y1), (x0, y1), (x0, y0) };

    /// <summary>The roads: west edge → westford → the bridge → midtown → eastvale → east edge, and each town's street grid (a vertex at every crossing, so the
    /// streets join). Every point is in the input frame.</summary>
    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads()
    {
        var (w, m, e) = (Towns[0], Towns[1], Towns[2]);
        var list = new List<(RoadClass, IReadOnlyList<(double X, double Y)>)>
        {
            (RoadClass.Secondary, new (double, double)[] { (-Half + 50, 0), (w.X - TownHalf, 0), (w.X - StreetExtent, 0) }),
            (RoadClass.Secondary, new (double, double)[] { (w.X + StreetExtent, 0), (w.X + TownHalf, 0), (RiverX(BridgeY) - BridgeReach, BridgeY), (RiverX(BridgeY) + BridgeReach, BridgeY), (m.X - TownHalf, 0), (m.X - StreetExtent, 0) }),
            (RoadClass.Secondary, new (double, double)[] { (m.X + StreetExtent, 0), (m.X + TownHalf, 0), (2500, 1200), (e.X - TownHalf, e.Y), (e.X - StreetExtent, e.Y) }),
            (RoadClass.Secondary, new (double, double)[] { (e.X + StreetExtent, e.Y), (e.X + TownHalf, e.Y), (Half - 50, e.Y) }),
        };
        foreach (var t in Towns)
            for (double o = -StreetExtent; o <= StreetExtent + 1e-9; o += StreetPitch)
            {
                var ew = new List<(double X, double Y)>(); var ns = new List<(double X, double Y)>();
                for (double k = -StreetExtent; k <= StreetExtent + 1e-9; k += StreetPitch) { ew.Add((t.X + k, t.Y + o)); ns.Add((t.X + o, t.Y + k)); }
                // ⭐ the main street (o = 0) carries the through road's class, so the town's own grid joins it at the town's edge
                list.Add((o == 0 ? RoadClass.Secondary : RoadClass.Residential, ew));
                list.Add((RoadClass.Residential, ns));
            }
        return list;
    }

    /// <summary>Houses on both sides of every east–west street of every town, one per <see cref="HousePitch"/> m, set back <see cref="HouseSetback"/> m; none on the
    /// open square or on a north–south street.</summary>
    public static List<Building> Buildings()
    {
        var list = new List<Building>();
        foreach (var t in Towns)
            for (double o = -StreetExtent; o <= StreetExtent + 1e-9; o += StreetPitch)
                for (double k = -StreetExtent + HousePitch / 2; k < StreetExtent; k += HousePitch)
                {
                    if (Math.Abs(((k + StreetExtent) % StreetPitch) - StreetPitch / 2) > StreetPitch / 2 - 15) continue;   // clear of a crossing street
                    foreach (double side in new[] { -HouseSetback, HouseSetback })
                    {
                        double cx = t.X + k, cy = t.Y + o + side;
                        if (Math.Abs(cx - t.X) < SquareHalf && Math.Abs(cy - t.Y) < SquareHalf) continue;   // the open square
                        list.Add(SparseLandMiniSynth.House($"{t.Name}-{list.Count}", cx, cy, Height));
                    }
                }
        return list;
    }

    /// <summary>The set's layout: the 40 km outer and one inset per town.</summary>
    public static SetLayout Layout()
    {
        var insets = new LayoutInset[Towns.Length];
        for (int i = 0; i < Towns.Length; i++)
        {
            var t = Towns[i];
            insets[i] = new LayoutInset(t.Name, t.X - TownHalf, t.Y - TownHalf, t.X + TownHalf, t.Y + TownHalf, InsetCell, InputSetLayout.InsetHeights(t.Name));
        }
        return new SetLayout(new LayoutPart(-Half, -Half, Half, Half, OuterCell, InputSetLayout.OuterHeights), RingM, insets);
    }

    /// <summary>Writes the whole sparse set to <paramref name="dir"/> and returns the format checks' findings.</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var frame = new UtmFrame(33, false, 500000, 5560000);
        var layout = Layout();
        SparseSeaMiniSynth.WriteHeights(dir, layout.Outer, 0, frame, Height);
        foreach (var inset in layout.Insets) SparseSeaMiniSynth.WriteHeights(dir, inset, layout.RingM, frame, Height);
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), Buildings());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), Woods());
        double bx0 = RiverX(BridgeY) - BridgeReach, bx1 = RiverX(BridgeY) + BridgeReach;
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, Roads(), (a, b) => a.Y == BridgeY && b.Y == BridgeY && Math.Abs(a.X - bx0) < 1 && Math.Abs(b.X - bx1) < 1);   // the river crossing is the bridge
        string rd = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, rd);
        SumoWriter.TryNetconvert(rd, log);
        Manifest.Write(dir, new ManifestHead(Name, frame, -Half, -Half, Half, Half) { Layout = layout }, "generator",
            w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6"); });
        return InputSetChecks.Check(dir);
    }
}
