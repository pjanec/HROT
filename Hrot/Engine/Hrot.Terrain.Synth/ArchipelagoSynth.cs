using Hrot.Terrain.InputSet;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5502</c> (docs/designs/terrain/DESIGN_Archipelago_Showcase.md) — the ARCHIPELAGO showcase: a 20 × 20 km sea at 50 m with four 1 m insets — a Phang Nga-style
/// <c>karst</c> cluster of sheer towers, the <c>harbour</c> island (town, quay and 12 m basin, village, helipad, ridge, a 2 km runway), <c>beach</c> island A (with an
/// 800 m strip) and <c>resort</c> island B — a deep channel, a reef, ~30 skerries and a ferry route. ⭐ ONE <see cref="Height"/> and one set of feature functions: the
/// small cuts (<see cref="KarstMini"/>, <see cref="BeachMini"/>, <see cref="RunwayMini"/>; one grid at 1 m) crop them, never a second shape. Deterministic.
/// </summary>
public static class ArchipelagoSynth
{
    public const string Name = "archipelago";
    public const string KarstMini = "archipelago-karst-mini", BeachMini = "archipelago-beach-mini", RunwayMini = "archipelago-runway-mini";
    public const double Half = 10000, OuterCell = 50, InsetCell = 1, RingM = 100;

    /// <summary>The insets (input frame) — design §3.</summary>
    public static readonly Box Karst = new(-8000, 2000, -4000, 5000), Harbour = new(1000, -2000, 6000, 1000), Beach = new(-5000, -6500, -3000, -5000), Resort = new(5000, 4500, 6500, 6000);
    /// <summary>The cuts (input frame).</summary>
    public static readonly Box KarstCut = new(-7000, 2500, -5000, 4500), BeachCut = new(-5000, -6750, -3000, -4750), RunwayCut = new(2100, -1500, 4900, -500);

    public readonly record struct Box(double MinX, double MinY, double MaxX, double MaxY)
    {
        public bool Contains(double x, double y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0, Math.Max(MinX - x, x - MaxX)), dy = Math.Max(0, Math.Max(MinY - y, y - MaxY));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    // ── the islands ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>A wobbled ellipse: <paramref name="Top"/> its hills' height, <paramref name="BeachSlope"/> its rise per metre from the coast.</summary>
    public readonly record struct Island(double X, double Y, double A, double B, double Phase, double Top, double BeachSlope)
    {
        private double Wobble(double theta) => 1 + 0.07 * Math.Sin(5 * theta + Phase) + 0.04 * Math.Sin(11 * theta);
        /// <summary>&lt; 1 inside the coast, &gt; 1 outside.</summary>
        public double Q(double x, double y)
        {
            double u = (x - X) / A, v = (y - Y) / B;
            return Math.Sqrt(u * u + v * v) / Wobble(Math.Atan2(v, u));
        }
        /// <summary>The point at angle <paramref name="degrees"/> (0 = east, counter-clockwise) and fraction <paramref name="q"/> of the coast.</summary>
        public (double X, double Y) At(double degrees, double q)
        {
            double t = degrees * Math.PI / 180, w = Wobble(t) * q;
            return (Math.Round(X + A * w * Math.Cos(t), 2), Math.Round(Y + B * w * Math.Sin(t), 2));
        }
        public double Metres => Math.Min(A, B);
    }

    public static readonly Island HarbourIsle = new(3500, -500, 2100, 1100, 0.7, 60, 0.05);
    public static readonly Island BeachIsle = new(-4000, -5750, 800, 560, 2.1, 40, 0.035);
    public static readonly Island ResortIsle = new(5750, 5250, 560, 500, 4.0, 35, 0.05);

    // the harbour island's works
    public static readonly Box Town = new(2300, -100, 3400, 260), Quay = new(2550, 220, 3150, 320), Basin = new(2650, 320, 3050, 1500);
    public const double QuayTop = 2.0, TownTop = 2.5, BasinDepth = 12;
    public static readonly (double X, double Y) Village = (4100, -750), Helipad = (3900, -150), Ridge = (4650, 0);
    public const double VillageTop = 10, HelipadTop = 12, RidgeTop = 110;
    public static readonly (double X, double Y) BeachVillage = (-4000, -5620);
    public const double BeachVillageTop = 5;

    // ── the runways (decision H) ──
    /// <summary>The harbour island's runway: 2000 × 45 m, east–west, level; its parking pads lie south of it (right of A→B), the hangar beyond them.</summary>
    public static readonly (double X, double Y) RunwayWest = (2500, -1100), RunwayEast = (4500, -1100);
    public const double RunwayWidth = 45, RunwayTop = 4;
    public static readonly Box RunwayGround = new(2350, -1290, 4650, -1020);
    public static readonly (double X, double Y) Hangar = (2760, -1250);
    /// <summary>Island A's strip for light aircraft: 800 × 30 m.</summary>
    public static readonly (double X, double Y) StripWest = (-4400, -5900), StripEast = (-3600, -5900);
    public const double StripWidth = 30, StripTop = 3;

    /// <summary>The reef across the karst ↔ island A short cut: centre, half length (east–west), half width, depth.</summary>
    public static readonly (double X, double Y) ReefCentre = (-5000, -1500);
    public const double ReefHalfLength = 1400, ReefHalfWidth = 150, ReefDepth = 3;

    /// <summary>The submarine's test water in the karst (design §5): a deep pool, a reef bar across it from its south edge, open at the north.</summary>
    public static readonly Box Pool = new(-6900, 2550, -5100, 3150);
    public const double PoolDepth = 35, BarX = -6000, BarHalf = 25, BarTopY = 2900, BarDepth = 3;

    /// <summary>The speedboat run through the towers: no tower comes within 40 m of it.</summary>
    public static readonly (double X, double Y)[] KarstRun = { (-7800, 3400), (-6950, 3650), (-6500, 3450), (-6000, 3700), (-5500, 3550), (-5050, 3700), (-4200, 3600) };

    /// <summary>The ferry's way: the harbour basin → the resort's berth.</summary>
    public static readonly (double X, double Y)[] FerryRoute = { (2850, 320), (2850, 1600), (3600, 2900), (4500, 4300), (4800, 5100), (5180, 5100) };

    public readonly record struct Tower(double X, double Y, double Radius, double Height);
    public static readonly IReadOnlyList<Tower> Towers = PlaceTowers();
    public static readonly IReadOnlyList<(double X, double Y, double Radius, double Top)> Skerries = PlaceSkerries();

    private static List<Tower> PlaceTowers()
    {
        var rng = new Rng(20261226);
        var list = new List<Tower>();
        // ten around the run inside the karst cut, the rest over the whole inset
        for (int tries = 0; list.Count < 22 && tries < 100000; tries++)
        {
            var box = list.Count < 10 ? KarstCut : Karst;
            double r = 40 + Unit(rng) * (list.Count < 10 ? 70 : 110);
            double x = box.MinX + r + 30 + Unit(rng) * (box.MaxX - box.MinX - 2 * r - 60);
            double y = box.MinY + r + 30 + Unit(rng) * (box.MaxY - box.MinY - 2 * r - 60);
            if (list.Any(t => Distance(t.X, t.Y, x, y) < t.Radius + r + 35)) continue;
            if (ToLine(KarstRun, x, y) < r + 40) continue;
            if (Pool.DistanceTo(x, y) < r + 80) continue;
            list.Add(new Tower(Math.Round(x), Math.Round(y), Math.Round(r), Math.Round(60 + Unit(rng) * 140)));
        }
        return list;
    }

    private static List<(double, double, double, double)> PlaceSkerries()
    {
        var rng = new Rng(77);
        var list = new List<(double, double, double, double)>();
        for (int tries = 0; list.Count < 30 && tries < 100000; tries++)
        {
            double r = 80 + Unit(rng) * 120, x = -Half + 400 + Unit(rng) * (2 * Half - 800), y = -Half + 400 + Unit(rng) * (2 * Half - 800);
            if (new[] { Karst, Harbour, Beach, Resort }.Any(b => b.DistanceTo(x, y) < 700)) continue;
            if (x > -2900 && x < 900) continue;                                   // the deep channel stays clear
            if (ToLine(FerryRoute, x, y) < 600) continue;
            if (Math.Abs(y - RunwayWest.Y) < 500) continue;                       // the runway's approaches stay open sea
            if (Math.Abs(x - ReefCentre.X) < ReefHalfLength + 500 && Math.Abs(y - ReefCentre.Y) < 700) continue;
            if (list.Any(s => Distance(s.Item1, s.Item2, x, y) < 700)) continue;
            list.Add((Math.Round(x), Math.Round(y), Math.Round(r), Math.Round(4 + Unit(rng) * 21)));
        }
        return list;
    }

    private static double Unit(Rng rng) => (rng.NextU64() >> 11) * (1.0 / (1UL << 53));
    private static double Distance(double ax, double ay, double bx, double by) => Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

    private static double ToLine((double X, double Y)[] line, double x, double y)
    {
        double best = double.MaxValue;
        for (int i = 0; i + 1 < line.Length; i++)
        {
            var (ax, ay) = line[i]; var (bx, by) = line[i + 1];
            double dx = bx - ax, dy = by - ay, t = Math.Clamp(((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy), 0, 1);
            best = Math.Min(best, Distance(x, y, ax + t * dx, ay + t * dy));
        }
        return best;
    }

    // ── the ground ──────────────────────────────────────────────────────────────────────────────────

    public static float Height(double x, double y)
    {
        // the open sea, 40–100 m; a deep channel south → north between the karst and the harbour island
        double h = -70 + 18 * Math.Sin(x / 2300) * Math.Cos(y / 1700) + 9 * Math.Sin((x + y) / 900);
        if (x > -2500 && x < 500) h = Math.Min(h, -45);
        // the karst's shallow channels, 11–23 m, fading out over 500 m
        double k = Math.Clamp(1 - Karst.DistanceTo(x, y) / 500, 0, 1);
        if (k > 0) h += (-(17 + 6 * Math.Sin(x / 170) * Math.Cos(y / 210)) - h) * k;

        if (Math.Abs(x - ReefCentre.X) < ReefHalfLength + 200 && Math.Abs(y - ReefCentre.Y) < ReefHalfWidth + 400)
            h = Math.Max(h, -ReefDepth - Math.Max(0, Math.Abs(y - ReefCentre.Y) - ReefHalfWidth) * 0.15 - Math.Max(0, Math.Abs(x - ReefCentre.X) - ReefHalfLength + 200) * 0.2);

        foreach (var s in Skerries)
        {
            if (Math.Abs(x - s.X) > 1.3 * s.Radius || Math.Abs(y - s.Y) > 1.3 * s.Radius) continue;
            double q = Distance(x, y, s.X, s.Y) / s.Radius;
            if (q < 1.3) h = Math.Max(h, s.Top - (s.Top + 30) * (q / 1.3) * (q / 1.3));
        }

        h = Land(HarbourIsle, x, y, h);
        h = Land(BeachIsle, x, y, h);
        h = Land(ResortIsle, x, y, h);
        h = HarbourWorks(x, y, h);

        // island A: a flat for its village, its strip (and the strip's approaches), a jetty tongue on the east side
        h = Flat(x, y, h, BeachVillage, 130, BeachVillageTop, BeachIsle);
        h = Strip(x, y, h, StripWest, StripEast, StripTop, 40);
        if (Math.Abs(y - (-5750)) <= 4 && x > -3420 && x < -3080) h = Math.Max(h, 1.5);
        // island B: a cove opening south, and the ferry's far berth on the west side
        if (Math.Abs(x - ResortIsle.X) < 120 && y < 4970 && y > 4500) h = Math.Min(h, -4);
        if (x > 5000 && x < 5250 && Math.Abs(y - 5100) < 50) h = Math.Min(h, -10);

        // the karst towers: sheer (the wall falls in 2 m), a domed top
        foreach (var t in Towers)
        {
            if (Math.Abs(x - t.X) > t.Radius + 2 || Math.Abs(y - t.Y) > t.Radius + 2) continue;
            double d = Distance(x, y, t.X, t.Y);
            if (d >= t.Radius + 2) continue;
            double top = t.Height * (1 - 0.15 * Math.Min(1, d / t.Radius) * Math.Min(1, d / t.Radius));
            h = Math.Max(h, d <= t.Radius ? top : top + (h - top) * (d - t.Radius) / 2);
        }

        // the submarine's pool and its reef bar (last: the bar stands in the pool)
        if (Pool.DistanceTo(x, y) < 40) h = Math.Min(h, -PoolDepth + (PoolDepth - 17) * Pool.DistanceTo(x, y) / 40);
        if (Math.Abs(x - BarX) <= BarHalf && y >= KarstCut.MinY - 1 && y <= BarTopY) h = Math.Max(h, -BarDepth);
        return (float)h;
    }

    // an island over the sea bed: a beach rising from the coast, hills inland; a shelf falling 1 : 20 outside
    private static double Land(Island isle, double x, double y, double sea)
    {
        if (Math.Abs(x - isle.X) > isle.A * 1.15 + 1500 || Math.Abs(y - isle.Y) > isle.B * 1.15 + 1500) return sea;
        double q = isle.Q(x, y);
        if (q >= 1)
        {
            double output = (q - 1) * isle.Metres;
            return output > 1200 ? sea : Math.Max(sea, -(0.4 + output * 0.05));
        }
        double d = (1 - q) * isle.Metres;
        double h = Math.Min(3, d * isle.BeachSlope);
        if (d > 90) h += Math.Min(isle.Top, (d - 90) * 0.14) * (0.72 + 0.28 * Math.Sin(x / 300) * Math.Cos(y / 250));
        return h;
    }

    private static double HarbourWorks(double x, double y, double h)
    {
        if (!Harbour.Contains(x, y)) return h;
        h = Flat(x, y, h, Village, 160, VillageTop, HarbourIsle);
        h = Flat(x, y, h, Helipad, 45, HelipadTop, HarbourIsle);
        if (HarbourIsle.Q(x, y) < 0.9)
        {
            double along = Math.Clamp(Math.Min(y - (Ridge.Y - 500), Ridge.Y + 500 - y) / 250, 0, 1);
            h = Math.Max(h, RidgeTop * Math.Max(0, 1 - Math.Abs(x - Ridge.X) / 320) * along);
        }
        double town = Town.DistanceTo(x, y);
        if (town < 80) h = TownTop + (h - TownTop) * town / 80;
        if (Quay.Contains(x, y)) h = QuayTop;
        if (Basin.Contains(x, y) && y > Quay.MaxY) h = Math.Min(h, -BasinDepth);
        // the runway: its ground level (the pads and the hangar on it); its approaches cut to the runway's height, out to the sea
        h = Strip(x, y, h, RunwayWest, RunwayEast, RunwayTop, 150);
        if (RunwayGround.Contains(x, y)) h = RunwayTop;
        return h;
    }

    // ground never higher than `top` within `half` of an east–west strip's line (its approaches), easing up 1 : 8 beyond; on the strip itself exactly `top`
    private static double Strip(double x, double y, double h, (double X, double Y) a, (double X, double Y) b, double top, double half)
    {
        double off = Math.Abs(y - a.Y);
        if (off > half + 400) return h;
        h = Math.Min(h, top + Math.Max(0, off - half) / 8);
        if (off <= half * 0.6 && x >= a.X - 60 && x <= b.X + 60) h = top;
        return h;
    }

    // a level spot on an island, its edge eased over 60 m
    private static double Flat(double x, double y, double h, (double X, double Y) c, double radius, double top, Island isle)
    {
        double d = Distance(x, y, c.X, c.Y);
        if (d >= radius + 60 || isle.Q(x, y) >= 0.97) return h;
        return d <= radius ? top : top + (h - top) * (d - radius) / 60;
    }

    // ── the features ────────────────────────────────────────────────────────────────────────────────

    public static List<AreaFeature> Water(Box box) => new()
    {
        new(new List<(double, double)> { (box.MinX, box.MinY), (box.MaxX, box.MinY), (box.MaxX, box.MaxY), (box.MinX, box.MaxY), (box.MinX, box.MinY) }, "sea") { Level = 0 },
    };

    // the band between two fractions of an island's coast, from one angle to another (counter-clockwise ring)
    private static List<(double X, double Y)> Band(Island isle, double from, double to, double inner, double outer)
    {
        var ring = new List<(double X, double Y)>();
        for (double a = from; a <= to + 1e-9; a += 5) ring.Add(isle.At(a, outer));
        for (double a = to; a >= from - 1e-9; a -= 5) ring.Add(isle.At(a, inner));
        ring.Add(ring[0]);
        return ring;
    }

    public static List<AreaFeature> Woods()
    {
        var list = new List<AreaFeature>
        {
            new(Band(HarbourIsle, 0, 60, 0.45, 0.86), "forest", Density: 0.6),      // the ridge's north-east
            new(Band(HarbourIsle, 135, 190, 0.55, 0.86), "forest", Density: 0.5),   // the west hill
            new(Band(BeachIsle, 25, 160, 0.4, 0.82), "forest", Density: 0.7),
            new(Band(ResortIsle, 20, 160, 0.45, 0.82), "forest", Density: 0.6),
        };
        foreach (var t in Towers)
        {
            var ring = new List<(double X, double Y)>();
            for (int a = 0; a < 360; a += 30)
                ring.Add((Math.Round(t.X + t.Radius * 0.85 * Math.Cos(a * Math.PI / 180), 2), Math.Round(t.Y + t.Radius * 0.85 * Math.Sin(a * Math.PI / 180), 2)));
            ring.Add(ring[0]);
            list.Add(new(ring, "forest", Density: 0.7));
        }
        return list;
    }

    /// <summary>The beaches: (island, from, to) in degrees of its coast.</summary>
    private static readonly (Island Isle, double From, double To)[] Beaches = { (HarbourIsle, 215, 325), (BeachIsle, 200, 340), (ResortIsle, 290, 350), (ResortIsle, 195, 250) };

    public static List<AreaFeature> Sand() => Beaches.Select(b => new AreaFeature(Band(b.Isle, b.From, b.To, 1 - 45 / b.Isle.Metres, 1 + 4 / b.Isle.Metres), "sand")).ToList();

    /// <summary>Palms along the beaches, about 25 m apart, behind the sand; none near a runway.</summary>
    public static List<(double X, double Y, double Z)> Trees()
    {
        var list = new List<(double, double, double)>();
        foreach (var (isle, from, to) in Beaches)
        {
            double step = 25 / isle.Metres * 180 / Math.PI;
            int i = 0;
            for (double a = from; a <= to; a += step, i++)
            {
                var (x, y) = isle.At(a, 1 - (50 + 9 * (i % 3)) / isle.Metres);
                if (Math.Abs(y - RunwayWest.Y) < 200 && x > 1000 || Math.Abs(y - StripWest.Y) < 70 && x < 0) continue;
                list.Add((x, y, Math.Round(Height(x, y), 2)));
            }
        }
        return list;
    }

    /// <summary>The runways as the terrain's own ground features (compiled on load, AF-16): the two thresholds and the width.</summary>
    public static List<GroundFeature> Runways() => new()
    {
        new(new List<(double, double)> { RunwayWest, RunwayEast }, false, "runway", null, RunwayWidth, "harbour-runway", 0),
        new(new List<(double, double)> { StripWest, StripEast }, false, "runway", null, StripWidth, "beach-strip", 0),
    };

    public static IReadOnlyList<(RoadClass Class, IReadOnlyList<(double X, double Y)> Points)> Roads() => new (RoadClass, IReadOnlyList<(double X, double Y)>)[]
    {
        (RoadClass.Tertiary, new (double, double)[] { (2400, 160), (2850, 160), (3300, 160) }),                      // the quay road
        (RoadClass.Tertiary, new (double, double)[] { (3300, 160), (3600, -100), (3850, -450), (Village.X, Village.Y) }),
        (RoadClass.Unclassified, new (double, double)[] { (Village.X, Village.Y), (4350, -400), (Ridge.X - 80, Ridge.Y) }),
        (RoadClass.Residential, new (double, double)[] { (2850, 160), (2850, -60) }),
        (RoadClass.Unclassified, new (double, double)[] { (2400, 160), (2250, -500), (2280, -1250), (Hangar.X - 40, Hangar.Y) }),   // round the runway's west end to the hangar
        (RoadClass.Residential, new (double, double)[] { (-3430, -5750), (-3700, -5690), (BeachVillage.X, BeachVillage.Y), (-4150, -5620) }),   // the jetty → the beach village
        (RoadClass.Residential, new (double, double)[] { (5270, 5100), (5500, 5180), (5700, 5250) }),                // the resort's berth → its centre
    };

    public static List<Building> Buildings()
    {
        var list = new List<Building>();
        void House(string id, double cx, double cy) => list.Add(SparseLandMiniSynth.House(id, cx, cy, Height));
        for (int i = 0; i < 16; i++) House($"town-{i}", 2430 + (i % 8) * 55 + (i % 8 >= 7 ? 20 : 0), i < 8 ? 190 : 120);
        for (int i = 0; i < 10; i++) House($"harbour-village-{i}", Village.X - 60 + (i % 5) * 28, Village.Y + (i < 5 ? 22 : -22));
        for (int i = 0; i < 8; i++) House($"beach-village-{i}", BeachVillage.X - 45 + (i % 4) * 28, BeachVillage.Y + (i < 4 ? 25 : -20));
        for (int i = 0; i < 4; i++) House($"resort-{i}", 5640 + i * 34, 5290);
        var hangar = new List<(double, double)> { (Hangar.X - 20, Hangar.Y - 15), (Hangar.X + 20, Hangar.Y - 15), (Hangar.X + 20, Hangar.Y + 15), (Hangar.X - 20, Hangar.Y + 15), (Hangar.X - 20, Hangar.Y - 15) };
        list.Add(new Building("hangar", hangar, RunwayTop, 10, "flat", null, new[] { RunwayTop }, Array.Empty<Opening>(), Enterable: false));
        return list;
    }

    // ── writing ─────────────────────────────────────────────────────────────────────────────────────

    private static readonly UtmFrame Frame = new(47, false, 430000, 920000);

    public static SetLayout Layout()
    {
        LayoutInset Inset(string name, Box b) => new(name, b.MinX, b.MinY, b.MaxX, b.MaxY, InsetCell, InputSetLayout.InsetHeights(name));
        return new SetLayout(new LayoutPart(-Half, -Half, Half, Half, OuterCell, InputSetLayout.OuterHeights), RingM,
            new[] { Inset("karst", Karst), Inset("harbour", Harbour), Inset("beach", Beach), Inset("resort", Resort) });
    }

    /// <summary>Writes the whole sparse set to <paramref name="dir"/> and returns the format checks' findings.</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var layout = Layout();
        SparseSeaMiniSynth.WriteHeights(dir, layout.Outer, 0, Frame, Height);
        foreach (var inset in layout.Insets) SparseSeaMiniSynth.WriteHeights(dir, inset, layout.RingM, Frame, Height);
        WriteFeatures(dir, new Box(-Half, -Half, Half, Half), log);
        Manifest.Write(dir, new ManifestHead(Name, Frame, -Half, -Half, Half, Half) { Layout = layout }, "generator",
            w => { w.WriteString("name", Name); w.WriteString("design", "docs/designs/terrain/DESIGN_Archipelago_Showcase.md"); });
        return InputSetChecks.Check(dir);
    }

    /// <summary>Writes a cut of the archipelago: ONE grid at 1 m over its box, the same features clipped to it.</summary>
    public static IReadOnlyList<string> WriteCut(string dir, string name, TextWriter log)
    {
        var box = name switch
        {
            KarstMini => KarstCut, BeachMini => BeachCut, RunwayMini => RunwayCut,
            _ => throw new ArgumentException($"'{name}' is not a cut of the archipelago"),
        };
        Directory.CreateDirectory(dir);
        SparseSeaMiniSynth.WriteHeights(dir, new LayoutPart(box.MinX, box.MinY, box.MaxX, box.MaxY, InsetCell, InputSetLayout.HeightsDir), 0, Frame, Height);
        WriteFeatures(dir, box, log);
        Manifest.Write(dir, new ManifestHead(name, Frame, box.MinX, box.MinY, box.MaxX, box.MaxY), "generator",
            w => { w.WriteString("name", name); w.WriteString("source", Name); w.WriteString("design", "docs/designs/terrain/DESIGN_Archipelago_Showcase.md"); });
        return InputSetChecks.Check(dir);
    }

    private static void WriteFeatures(string dir, Box box, TextWriter log)
    {
        List<AreaFeature> Clip(IEnumerable<AreaFeature> areas)
        {
            var kept = new List<AreaFeature>();
            foreach (var a in areas)
            {
                var ring = TerrainCrop.ClipToBox(a.Ring, box.MinX, box.MinY, box.MaxX, box.MaxY);
                if (ring.Count >= 4) kept.Add(a with { Ring = ring });
            }
            return kept;
        }
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), Buildings().Where(b => b.Footprint.All(p => box.Contains(p.X, p.Y))).ToList());
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), Trees().Where(t => box.Contains(t.X, t.Y)).ToList());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), new List<WallFeature>(), "none");
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Water(box));
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), Clip(Woods()));
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Sand), Clip(Sand()));
        GeoJsonWriter.WriteGround(Path.Combine(dir, InputSetLayout.Ground), Runways().Where(r => r.Points.All(p => box.Contains(p.X, p.Y))).ToList());
        var roads = Roads().Select(r => (r.Class, Points: (IReadOnlyList<(double X, double Y)>)r.Points.Where(p => box.Contains(p.X, p.Y)).ToList())).Where(r => r.Points.Count >= 2).ToList();
        if (roads.Count == 0) return;
        var net = RoadNetwork.FromPolylines(SynthProfile.Tiny, roads);
        string rd = Path.Combine(dir, "roads");
        SumoWriter.WritePlain(net, rd);
        SumoWriter.TryNetconvert(rd, log);
    }
}
