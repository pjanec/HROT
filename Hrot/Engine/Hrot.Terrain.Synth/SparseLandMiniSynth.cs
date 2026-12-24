using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5091</c> (docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6, stage B0) — the LIGHT land test terrain for sparse terrain: an 8 × 8 km COARSE land
/// (rolling hills, a north–south RIDGE with ONE pass, a river with ONE road BRIDGE and ONE FORD, a woods band) and ONE 1 × 1 km fine INSET east of the ridge (a crossroads
/// on a low hill). A convoy from the west edge must cross the river (bridge or ford) and the ridge (the pass) to reach the inset — every stage B2–B6 has a situation here.
/// ⭐ Until the importer knows insets (B4) the set is written in TWO parts: <c>--part inset</c> (the inset's 1 km at 1 m — imports today) and <c>--part outer</c> (the whole
/// 8 km at 20 m — the coarse measurements); <c>insets.json</c> beside them names the future layout.
/// </summary>
public static class SparseLandMiniSynth
{
    public const string Name = "sparse-land-mini";
    public const double Half = 4000, OuterCell = 20, InsetCell = 1;
    /// <summary>The inset (input frame).</summary>
    public const double InsetMinX = 2500, InsetMinY = -500, InsetMaxX = 3500, InsetMaxY = 500;
    /// <summary>⭐ the SECOND inset — B3's two insets, B6's inset-to-inset route; ⭐ pass 4: placed ACROSS the river, so the river crosses its edges and its ring
    /// (CE-5095's "a river crossing an inset edge", `sp-river-ring`).</summary>
    public const double FarmMinX = -1500, FarmMinY = 900, FarmMaxX = -1000, FarmMaxY = 1400;
    /// <summary>⭐ pass 4 — a 12 m CLIFF (a step down to the south along <see cref="CliffY"/>) for B5's "a cliff stays closed on the outer" rail.</summary>
    public const double CliffY = -3500, CliffMinX = -3800, CliffMaxX = -1800, CliffDrop = 12;
    /// <summary>⭐ pass 4 — a NARROW pass (a 16 m road cut through the ridge at <see cref="NotchY"/>) for G2: a narrow crossing must survive the coarse bake.</summary>
    public const double NotchY = 2600, NotchHalf = 8;
    /// <summary>⭐ pass 4 — a hamlet on the OUTER (G9: buildings outside insets become a built-up area).</summary>
    public const double HamletX = 0, HamletY = -2000;
    /// <summary>The ridge's crest x, its height over the hills, its flank slope, the pass's half width and height.</summary>
    public const double RidgeX = 1500, RidgeTop = 200, PassHalfWidth = 150, PassTop = 15;
    /// <summary>The river: its centre line, half width, still level, deep and ford depths; the bridge's and the ford's y.</summary>
    public const double RiverHalf = 15, RiverLevel = 60, RiverDepth = 4, FordDepth = 0.6, BridgeY = 0, FordY = 2000, FordHalf = 25;
    public static double RiverX(double y) => -1500 + 300 * Math.Sin(y / 1200.0);
    /// <summary>The woods band (input frame).</summary>
    public const double WoodsMinX = -3500, WoodsMaxX = -2500, WoodsMinY = -3000, WoodsMaxY = 3000;

    /// <summary>The ground (the river's bed under its water), input frame.</summary>
    public static float Height(double x, double y)
    {
        double h = 80 + 40 * Math.Sin(x / 900.0) * Math.Cos(y / 1100.0) + 25 * Math.Sin((x + y) / 600.0);
        // the valley: within 400 m of the river the ground eases down to 62 m, so the river's still level sits below its banks everywhere
        double dr = Math.Abs(x - RiverX(y));
        double valley = Math.Clamp((dr - 60) / 340.0, 0, 1);
        h = 62 + (Math.Max(h, 62) - 62) * valley;
        if (dr < RiverHalf) h = RiverLevel - (Math.Abs(y - FordY) < FordHalf ? FordDepth : RiverDepth);
        // the ridge, with one pass
        double ridge = Math.Max(0, RidgeTop - Math.Abs(x - RidgeX) * Math.Tan(30 * Math.PI / 180));
        if (Math.Abs(y) < PassHalfWidth) ridge = Math.Min(ridge, PassTop);
        if (Math.Abs(y - NotchY) < NotchHalf) ridge = Math.Min(ridge, PassTop);
        h += ridge;
        if (x >= CliffMinX && x <= CliffMaxX && y < CliffY) h -= CliffDrop * Math.Clamp((CliffY - y) / 2.0, 0, 1) * Math.Clamp((x - CliffMinX) / 200.0, 0, 1) * Math.Clamp((CliffMaxX - x) / 200.0, 0, 1);   // the step, over 2 m; ⭐ Z1 — it tapers out over 200 m at both ends, so the cliff can be walked ROUND (it was a closed pit)
        // the inset's low hill
        double ix = (InsetMinX + InsetMaxX) / 2, iy = (InsetMinY + InsetMaxY) / 2;
        double q = Math.Sqrt((x - ix) * (x - ix) + (y - iy) * (y - iy)) / 450;
        if (q < 1) h += 12 * (1 - q * q);
        return (float)h;
    }

    public static List<AreaFeature> Water()
    {
        var deepS = new List<(double, double)>(); var ford = new List<(double, double)>(); var deepN = new List<(double, double)>();
        List<(double, double)> Reach(double y0, double y1)
        {
            var l = new List<(double, double)>(); var r = new List<(double, double)>();
            for (double y = y0; y <= y1 + 1e-9; y += 25) { l.Add((RiverX(y) - RiverHalf, y)); r.Add((RiverX(y) + RiverHalf, y)); }
            r.Reverse(); l.AddRange(r); l.Reverse(); l.Add(l[0]); return l;   // counter-clockwise
        }
        return new List<AreaFeature>
        {
            new(Reach(-Half, FordY - FordHalf), "river") { Level = RiverLevel },
            new(Reach(FordY - FordHalf, FordY + FordHalf), "river") { Level = RiverLevel, Depth = FordDepth },
            new(Reach(FordY + FordHalf, Half), "river") { Level = RiverLevel },
        };
    }

    public static List<AreaFeature> Woods() => new()
    {
        new(new List<(double, double)> { (WoodsMinX, WoodsMinY), (WoodsMaxX, WoodsMinY), (WoodsMaxX, WoodsMaxY), (WoodsMinX, WoodsMaxY), (WoodsMinX, WoodsMinY) }, "forest", Density: 0.6),
    };

    /// <summary>The road: west edge → the bridge → the pass → the inset's crossroads; a lane north to the ford.</summary>
    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Secondary, new (double, double)[] { (-Half + 50, 0), (RiverX(0) - 200, 0), (RiverX(0) + 200, 0), (HamletX, 0), (RidgeX, 0), ((InsetMinX + InsetMaxX) / 2, 0), (InsetMaxX - 20, 0) }),
        (RoadClass.Tertiary, new (double, double)[] { ((InsetMinX + InsetMaxX) / 2, InsetMinY + 20), ((InsetMinX + InsetMaxX) / 2, InsetMaxY - 20) }),
        (RoadClass.Unclassified, new (double, double)[] { (RiverX(0) - 400, 0), (RiverX(FordY) - 300, FordY), (RiverX(FordY) + 300, FordY) }),
        (RoadClass.Tertiary, new (double, double)[] { (RidgeX - 600, NotchY), (RidgeX + 600, NotchY) }),   // through the narrow pass
        (RoadClass.Residential, new (double, double)[] { (HamletX, 0), (HamletX, HamletY + 100), (HamletX, HamletY - 150) }),   // ⭐ the hamlet's street (streets stay open in a coarse town)
    };

    /// <summary>⭐ pass 4 — 10 houses in the outer hamlet, 8 in the village round the crossroads, and ONE straddling the village's west edge (CE-5095's
    /// "a building straddling an inset edge"). Flat, one storey, not enterable (the sparse tests need their footprints, not their rooms).</summary>
    public static List<Building> Buildings()
    {
        var list = new List<Building>();
        void House(string id, double cx, double cy)
        {
            var ring = new List<(double X, double Y)> { (cx - 5, cy - 4), (cx + 5, cy - 4), (cx + 5, cy + 4), (cx - 5, cy + 4), (cx - 5, cy - 4) };
            double z = double.MaxValue;
            foreach (var (x, y) in ring) z = Math.Min(z, Height(x, y));
            list.Add(new Building(id, ring, Math.Round(z, 2), 4, "flat", null, new[] { Math.Round(z, 2) }, Array.Empty<Opening>(), Enterable: false));
        }
        for (int i = 0; i < 10; i++) House($"hamlet-{i}", HamletX + (i % 2 == 0 ? -15 : 15), HamletY + (i / 2) * 25 - 50);   // ⭐ two rows either side of the hamlet's street
        double vx = (InsetMinX + InsetMaxX) / 2;
        for (int i = 0; i < 8; i++) House($"village-{i}", vx + (i % 4) * 25 - 37.5 + (i % 4 >= 2 ? 30 : -30), (i / 4) * 40 - 20 + (i / 4 == 0 ? -10 : 10));
        House("village-edge", InsetMinX, 200);   // straddles x = InsetMinX
        return list;
    }

    /// <summary>Writes one part (<c>inset</c> or <c>outer</c>) to <paramref name="dir"/>, and <c>insets.json</c> naming the future layout.</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log, string part)
    {
        Directory.CreateDirectory(dir);
        bool farm = part == "farm", inset = part == "inset" || farm;
        double minX = farm ? FarmMinX : inset ? InsetMinX : -Half, minY = farm ? FarmMinY : inset ? InsetMinY : -Half, maxX = farm ? FarmMaxX : inset ? InsetMaxX : Half, maxY = farm ? FarmMaxY : inset ? InsetMaxY : Half, cell = inset ? InsetCell : OuterCell;
        var frame = new UtmFrame(33, false, 500000, 5550000);
        int cols = (int)Math.Round((maxX - minX) / cell) + 1, rows = (int)Math.Round((maxY - minY) / cell) + 1;
        using (var hw = new HeightsWriter(Path.Combine(dir, "heights"), new HeightsInfo(minX, minY, cell, cols, rows, frame)))
        {
            var row = new float[cols];
            for (int r = 0; r < rows; r++)
            {
                double y = minY + (rows - 1 - r) * cell;
                for (int c = 0; c < cols; c++) row[c] = Height(minX + c * cell, y);
                hw.WriteRow(row);
            }
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings),
            Buildings().Where(b => !inset || b.Footprint.All(p => p.X >= minX && p.X <= maxX && p.Y >= minY && p.Y <= maxY)).ToList());   // an inset part keeps only what lies wholly inside it
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), new List<(double, double, double)>());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water());   // ⭐ pass 4 — every part: the farm inset straddles the river
        if (!inset) GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), Woods());
        var roads = Roads().Select(r => (r.Class, (IReadOnlyList<(double X, double Y)>)r.Points.Where(p => !inset || (p.X >= minX && p.X <= maxX && p.Y >= minY && p.Y <= maxY)).ToList()))
                           .Where(r => r.Item2.Count >= 2).ToList();
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, roads, (a, b) => a.Y == BridgeY && b.Y == BridgeY && Math.Abs(a.X - (RiverX(BridgeY) - 200)) < 1 && Math.Abs(b.X - (RiverX(BridgeY) + 200)) < 1);   // the river crossing is the bridge
        string rd = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, rd);
        SumoWriter.TryNetconvert(rd, log);
        Manifest.Write(dir, new ManifestHead(Name + (farm ? "-farm" : inset ? "-inset" : "-outer"), frame, minX, minY, maxX, maxY), "generator",
            w => { w.WriteString("name", Name); w.WriteString("part", part); w.WriteString("design", "docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §6"); });
        File.WriteAllText(Path.Combine(dir, "insets.json"), System.FormattableString.Invariant(
            $"{{ \"outer\": {{ \"bounds\": [{-Half}, {-Half}, {Half}, {Half}], \"cellM\": {OuterCell} }}, \"insets\": [ {{ \"name\": \"village\", \"bounds\": [{InsetMinX}, {InsetMinY}, {InsetMaxX}, {InsetMaxY}], \"cellM\": {InsetCell} }}, {{ \"name\": \"farm\", \"bounds\": [{FarmMinX}, {FarmMinY}, {FarmMaxX}, {FarmMaxY}], \"cellM\": {InsetCell} }} ] }}\n"));
        return InputSetChecks.Check(dir);
    }
}
