using Clipper2Lib;
using Hrot.Terrain.InputSet;
using Hrot.Terrain.Osm;
using Hrot.Terrain.Osm.Dem;
using Hrot.Terrain.Osm.Roads;

namespace Hrot.Tools.TerrainSynth;

/// <summary>
/// ⭐ <c>CE-5502</c> / <c>CE-5504</c> (docs/designs/terrain/DESIGN_Archipelago_Showcase.md §0) — REAL islands: Peleliu (Palau: its runway and landing beaches), Ko Phawt
/// (Mergui Archipelago, Myanmar — CE-5510: it replaced Phang Nga's karst) and Ko Lipe, each from OSM, the Copernicus DEM and ESA WorldCover. Three STANDALONE terrains (<see cref="Peleliu"/>, <see cref="Phawt"/>,
/// <see cref="Lipe"/>: one grid at 1 m with a sea margin, at their true place on Earth) and the composed <see cref="Name"/>: the same three, placed by translation into
/// one 20 × 20 km sea. An island's inset box goes through the existing OSM pipeline (<see cref="OsmTerrainPipeline"/>); this class adds what that lacks, ONCE for
/// every island: the sea bed (designed), a karst islet's sheer sides (where an island asks for them), WorldCover where OSM maps no vegetation, and sand. Local coordinates are the same in a standalone
/// terrain and in the composed one. The sources are committed (<c>assets/terrain-input/archipelago-sources</c>, scripts/archipelago-sources.py).
/// </summary>
public static class ArchipelagoSynth
{
    public const string Name = "archipelago";
    public const string Peleliu = "arch-peleliu", Phawt = "arch-phawt", Lipe = "arch-lipe";
    public const string SourcesFolder = "archipelago-sources";
    public const double Half = 10000, OuterCell = 50, InsetCell = 1, RingM = 100, SeaMargin = 300;

    /// <summary>The designed reef across the karst → Ko Lipe short cut (composed set only).</summary>
    public static readonly Box Reef = new(-2200, 3000, -400, 3250);
    /// <summary>The submarine's water in the karst: a deep pool and a reef bar standing in it from its south side.</summary>
    /// ⭐ CE-5510: in the open water W of Ko Phawt, ≥ 150 m from land and 150 m inside the inset's edge.
    public static readonly Box Pool = new(-8546, -1289, -7496, -739), PoolBar = new(-8046, -1639, -7996, -1069);
    public const double ReefDepth = 3, PoolDepth = 35;

    public readonly record struct Box(double MinX, double MinY, double MaxX, double MaxY)
    {
        public bool Contains(double x, double y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;
        public double DistanceTo(double x, double y)
        {
            double dx = Math.Max(0, Math.Max(MinX - x, x - MaxX)), dy = Math.Max(0, Math.Max(MinY - y, y - MaxY));
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>One island: its sources' folder name, its standalone terrain, the box the OSM pipeline is run on, and where the source point (<c>Lat, Lon</c>) lands.</summary>
    public sealed record IslandSource(string Name, string Terrain, GeoBox Inset, double Lat, double Lon, double X, double Y, bool SheerKarst)
    {
        public int Zone => (int)Math.Floor((Lon + 180) / 6) + 1;
        /// <summary>The island's TRUE frame for composed coordinates: a local point + (E0, N0) is its place in its own UTM zone.</summary>
        public UtmFrame TrueFrame
        {
            get { var (e, n) = AreaFrame.ToLocal(new UtmFrame(Zone, false, 0, 0), Lat, Lon); return new UtmFrame(Zone, false, e - X, n - Y); }
        }
        /// <summary>The inset box in composed coordinates (the OSM pipeline's own bounds, moved).</summary>
        public Box LocalBox
        {
            get
            {
                var b = AreaFrame.FromBox(Inset); var f = TrueFrame;
                double dx = b.Frame.E0 - f.E0, dy = b.Frame.N0 - f.N0;
                return new Box(Math.Ceiling(b.MinX + dx), Math.Ceiling(b.MinY + dy), Math.Floor(b.MaxX + dx), Math.Floor(b.MaxY + dy));
            }
        }
    }

    public static readonly IslandSource[] Islands =
    {
        new("peleliu", Peleliu, new GeoBox(6.984, 134.214, 7.011, 134.250), 7.025, 134.240, 3000, -3300, false),
        new("phawt", Phawt, new GeoBox(10.810, 98.170, 10.8642, 98.214), 10.8371, 98.192, -6300, 0, false),   // ⭐ CE-5510: Ko Phawt and its islets, every one whole (user: "Replace Phang Nga with Ko Phawt")
        new("kolipe", Lipe, new GeoBox(6.476, 99.290, 6.497, 99.318), 6.490, 99.300, 5500, 5000, false),
    };

    private const float BareClass = 60, TreeClass = 10, ShrubClass = 20;   // ESA WorldCover
    private const double KarstMaxArea = 1_000_000;                          // a karst islet; a larger island keeps the DEM's shape
    private static readonly UtmFrame ComposedFrame = new(47, false, 500000, 1000000);

    // ── one island, placed ──────────────────────────────────────────────────────────────────────────

    private sealed class Placed
    {
        public required IslandSource Source;
        public required UtmFrame True;
        public required CopernicusDem Dem;
        public required List<PathD> Land;      // composed frame, counter-clockwise
        public required float[] KarstTop;      // per ring: the sheer top; 0 = keep the DEM
        public (double Lat, double Lon) ToGeo(double x, double y) => AreaFrame.ToGeo(True, x, y);
        public (double X, double Y) Local(double lat, double lon) => AreaFrame.ToLocal(True, lat, lon);
    }

    private static Placed Place(IslandSource s, string sources)
    {
        var frame = s.TrueFrame;
        var model = OsmXmlReader.Read(Path.Combine(sources, s.Name + ".osm"), frame);
        var land = CoastlineRules.Islands(model).Where(r => r.Count >= 3).ToList();
        if (land.Count == 0) throw new InvalidDataException($"{s.Name}: no island outline in its OSM data");
        var dem = new CopernicusDem(new FolderRangeSource(Path.Combine(sources, s.Name)));
        var placed = new Placed { Source = s, True = frame, Dem = dem, Land = land, KarstTop = new float[land.Count] };
        var all = Clipper.GetBounds(new PathsD(land));
        var (s0, w0) = placed.ToGeo(all.left, all.top);
        var (n0, e0) = placed.ToGeo(all.right, all.bottom);
        dem.PrepareAsync(new GeoBox(Math.Min(s0, s.Inset.South), Math.Min(w0, s.Inset.West), Math.Max(n0, s.Inset.North), Math.Max(e0, s.Inset.East)),
                         sources, null, CancellationToken.None).GetAwaiter().GetResult();
        if (s.SheerKarst)
            for (int i = 0; i < land.Count; i++)
            {
                if (Math.Abs(Clipper.Area(land[i])) > KarstMaxArea) continue;
                var b = Clipper.GetBounds(new PathsD { land[i] });
                float top = 0;
                for (double y = b.top; y <= b.bottom; y += 10)
                    for (double x = b.left; x <= b.right; x += 10)
                        if (Polygons.Contains(land[i], x, y)) { var (la, lo) = placed.ToGeo(x, y); top = Math.Max(top, dem.HeightAt(la, lo)); }
                placed.KarstTop[i] = Math.Clamp(top, 30, 220);
            }
        return placed;
    }

    // ── the ground ──────────────────────────────────────────────────────────────────────────────────

    /// <summary>The ground over a box: the islands' land from their outlines and DEM, the designed sea bed elsewhere. A pure function after construction.</summary>
    private sealed class Ground
    {
        private const double Cell = 10, BinM = 200;
        private readonly List<Placed> _islands;
        private readonly Box _area;
        private readonly float[] _distance;   // to the nearest coast, a 10 m grid (20 m over the whole composed sea)
        private readonly int _nx, _ny;
        private readonly double _cell;
        private readonly Dictionary<(int, int), List<(int Island, int Ring)>> _bins = new();

        public Ground(List<Placed> islands, Box area)
        {
            _islands = islands; _area = area;
            _cell = area.MaxX - area.MinX > 12000 ? 2 * Cell : Cell;
            _nx = (int)((area.MaxX - area.MinX) / _cell) + 1; _ny = (int)((area.MaxY - area.MinY) / _cell) + 1;
            _distance = new float[_nx * _ny];
            Array.Fill(_distance, float.MaxValue);
            for (int i = 0; i < islands.Count; i++)
                for (int k = 0; k < islands[i].Land.Count; k++)
                {
                    var ring = islands[i].Land[k];
                    var b = Clipper.GetBounds(new PathsD { ring });
                    for (int by = (int)Math.Floor(b.top / BinM); by <= (int)Math.Floor(b.bottom / BinM); by++)
                        for (int bx = (int)Math.Floor(b.left / BinM); bx <= (int)Math.Floor(b.right / BinM); bx++)
                        {
                            if (!_bins.TryGetValue((bx, by), out var list)) _bins[(bx, by)] = list = new();
                            list.Add((i, k));
                        }
                    for (int p = 0; p < ring.Count; p++)
                    {
                        var a = ring[p]; var c = ring[(p + 1) % ring.Count];
                        double len = Math.Sqrt((c.x - a.x) * (c.x - a.x) + (c.y - a.y) * (c.y - a.y));
                        for (double t = 0; t <= len; t += _cell / 2)
                        {
                            double f = len > 0 ? t / len : 0;
                            int gx = (int)Math.Round((a.x + (c.x - a.x) * f - area.MinX) / _cell), gy = (int)Math.Round((a.y + (c.y - a.y) * f - area.MinY) / _cell);
                            if (gx >= 0 && gy >= 0 && gx < _nx && gy < _ny) _distance[gy * _nx + gx] = 0;
                        }
                    }
                }
            float s1 = (float)_cell, s2 = (float)(_cell * 1.41421356);
            void Relax(int x, int y, int dx, int dy, float step)
            {
                int ox = x + dx, oy = y + dy;
                if (ox < 0 || oy < 0 || ox >= _nx || oy >= _ny) return;
                float v = _distance[oy * _nx + ox] + step;
                if (v < _distance[y * _nx + x]) _distance[y * _nx + x] = v;
            }
            for (int y = 0; y < _ny; y++) for (int x = 0; x < _nx; x++) { Relax(x, y, -1, 0, s1); Relax(x, y, 0, -1, s1); Relax(x, y, -1, -1, s2); Relax(x, y, 1, -1, s2); }
            for (int y = _ny - 1; y >= 0; y--) for (int x = _nx - 1; x >= 0; x--) { Relax(x, y, 1, 0, s1); Relax(x, y, 0, 1, s1); Relax(x, y, 1, 1, s2); Relax(x, y, -1, 1, s2); }
        }

        private double DistanceToCoast(double x, double y)
        {
            double fx = Math.Clamp((x - _area.MinX) / _cell, 0, _nx - 1.001), fy = Math.Clamp((y - _area.MinY) / _cell, 0, _ny - 1.001);
            int ix = (int)fx, iy = (int)fy; double tx = fx - ix, ty = fy - iy;
            double At(int cx, int cy) => Math.Min(_distance[cy * _nx + cx], 100000f);
            return (At(ix, iy) * (1 - tx) + At(ix + 1, iy) * tx) * (1 - ty) + (At(ix, iy + 1) * (1 - tx) + At(ix + 1, iy + 1) * tx) * ty;
        }

        private static double ToRing(PathD ring, double x, double y)
        {
            double best = double.MaxValue;
            for (int p = 0; p < ring.Count; p++)
            {
                var a = ring[p]; var b = ring[(p + 1) % ring.Count];
                double dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy;
                double t = l > 0 ? Math.Clamp(((x - a.x) * dx + (y - a.y) * dy) / l, 0, 1) : 0;
                double ex = a.x + t * dx - x, ey = a.y + t * dy - y;
                best = Math.Min(best, ex * ex + ey * ey);
            }
            return Math.Sqrt(best);
        }

        public float Height(double x, double y)
        {
            if (_bins.TryGetValue(((int)Math.Floor(x / BinM), (int)Math.Floor(y / BinM)), out var list))
                foreach (var (i, k) in list)
                {
                    var island = _islands[i];
                    if (!Polygons.Contains(island.Land[k], x, y)) continue;
                    var (lat, lon) = island.ToGeo(x, y);
                    double h = Math.Max(0.3, island.Dem.HeightAt(lat, lon));
                    if (island.KarstTop[k] > 0)
                    {
                        // ⭐ the DEM smooths a karst tower into a low hill: sheer to near its top within 4 m of the outline, a domed top inland
                        double d = ToRing(island.Land[k], x, y), top = island.KarstTop[k];
                        h = Math.Max(h, top * (0.7 + 0.3 * Math.Min(1, d / 40)) * Math.Min(1, d / 4));
                    }
                    return (float)h;
                }
            // the designed bed: shelving 1 : 20 from the coast down to 35–55 m
            double deep = 45 + 10 * Math.Sin(x / 1900) * Math.Cos(y / 2300);
            double z = -Math.Min(deep, 0.1 + DistanceToCoast(x, y) * 0.05);   // ⭐ from the waterline: a beach has no step
            double reef = Reef.DistanceTo(x, y);
            if (reef < 150) z = Math.Max(z, -ReefDepth - reef * 0.15);
            double pool = Pool.DistanceTo(x, y);
            if (pool < 60) z = Math.Min(z, -PoolDepth * (1 - pool / 60));
            if (PoolBar.Contains(x, y)) z = Math.Max(z, -ReefDepth);
            return (float)z;
        }
    }

    // ── the features ────────────────────────────────────────────────────────────────────────────────

    private sealed class Features
    {
        public readonly List<Building> Buildings = new();
        public readonly List<WallFeature> Walls = new();
        public readonly List<(double X, double Y)> Trees = new();
        public readonly List<AreaFeature> Woods = new(), Scrub = new(), Sand = new(), Water = new();
        public readonly List<GroundFeature> Ground = new();
    }

    // the island's inset box through the OSM pipeline, its features in composed coordinates, the vegetation gaps from WorldCover, the sand
    private static void AddIsland(Placed island, string sources, string work, Box cover, Box beachArea, Features f, TextWriter log)
    {
        var s = island.Source;
        var bounds = AreaFrame.FromBox(s.Inset);
        var pipeline = new OsmTerrainPipeline(new FileOsmSource(Path.Combine(sources, s.Name + ".osm")), new CopernicusDem(new FolderRangeSource(Path.Combine(sources, s.Name))),
            new NetconvertRoadBuilder(bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY), new DownloadCache(Path.Combine(work, "cache", s.Name)));
        var folder = pipeline.WriteInputSetAsync(s.Inset, new OsmImportOptions { Name = s.Name }, Path.Combine(work, s.Name), null, CancellationToken.None).GetAwaiter().GetResult();
        var set = InputSetReader.Open(folder);
        var sf = set.Manifest.Frame;
        if (sf.Zone != s.Zone) throw new InvalidDataException($"{s.Name}: the pipeline took UTM zone {sf.Zone}, the placement {s.Zone}");
        (double X, double Y) Move(double x, double y) => (Math.Round(x + sf.E0 - island.True.E0, 2), Math.Round(y + sf.N0 - island.True.N0, 2));
        var buildings = set.ReadBuildings();
        f.Buildings.AddRange(buildings.Select(b => b with
        {
            Id = s.Name + "-" + b.Id,
            Footprint = b.Footprint.Select(p => Move(p.X, p.Y)).ToList(),
            Openings = b.Openings.Select(o => { var (x, y) = Move(o.X, o.Y); return o with { X = x, Y = y }; }).ToList(),
        }));
        f.Walls.AddRange(set.ReadWalls().Select(w => w with { Line = w.Line.Select(p => Move(p.X, p.Y)).ToList() }));
        var runways = set.ReadGround().Select(g => g with { Points = g.Points.Select(p => Move(p.X, p.Y)).ToList() }).ToList();
        AreaFeature Moved(AreaFeature a) => a with { Ring = a.Ring.Select(p => Move(p.X, p.Y)).ToList() };
        f.Water.AddRange(set.ReadAreas(InputSetLayout.Water).Where(a => a.Kind is not ("sea" or "stream")).Select(a => Moved(a) with { Level = null }));
        var osmWoods = set.ReadAreas(InputSetLayout.Woods).Select(Moved).ToList();
        var osmScrub = set.ReadAreas(InputSetLayout.Scrub).Select(Moved).ToList();

        // OSM's beaches, the land in the box, then WorldCover where OSM maps nothing (OSM wins)
        var model = OsmXmlReader.Read(Path.Combine(sources, s.Name + ".osm"), island.True);
        var box = Polygons.Rect(cover.MinX, cover.MinY, cover.MaxX, cover.MaxY);   // ⭐ the whole written box: land in the sea margin is covered too
        PathsD PathsOf(IEnumerable<AreaFeature> areas) => new(areas.Select(a => Polygons.Ccw(new PathD(a.Ring.Select(p => new PointD(p.X, p.Y))))));
        PathsD InBox(PathsD p) => Clipper.Intersect(p, new PathsD { box }, FillRule.NonZero, 2);
        var land = InBox(new PathsD(island.Land));
        var beaches = InBox(new PathsD(new GeometryAssembler(model).Areas(t => OsmTags.Is(t, "natural", "beach") || OsmTags.Is(t, "natural", "sand"))
            .SelectMany(a => a.Regions).Select(r => Polygons.Ccw(new PathD(r.Outer)))));
        var classes = WorldCover(island, sources, cover);
        PathsD Gap(float cls, params PathsD[] taken)
        {
            var area = Clipper.Intersect(classes(cls), land, FillRule.NonZero, 2);
            foreach (var t in taken) if (t.Count > 0) area = Clipper.Difference(area, t, FillRule.NonZero, 2);
            return new PathsD(Clipper.SimplifyPaths(area, 6, true).Where(p => Math.Abs(Clipper.Area(p)) > 400));
        }
        var trees = Gap(TreeClass, PathsOf(osmWoods), PathsOf(osmScrub), beaches);
        var shrubs = Gap(ShrubClass, PathsOf(osmWoods), PathsOf(osmScrub), beaches, trees);
        // ⭐ CE-5511 — a beach along every low shore (ShoreSand): no tree, bush or wood stands on it
        var beach = new PathsD();
        for (int k = 0; k < island.Land.Count; k++)
            if (island.KarstTop[k] <= 0)
                beach.AddRange(ShoreSand.Band(island.Land[k], (x, y) => { var (la, lo) = island.ToGeo(x, y); return Math.Max(0.3, island.Dem.HeightAt(la, lo)); }));
        // ⭐ the beach follows the WHOLE coastline (`beachArea`: the composed sea), not only the inset box the OSM pipeline and WorldCover cover — it needs only the outline
        // and the DEM; 📐 most of Peleliu lies outside its inset (user: "unreal did not show it for the island with the runway")
        beach = Clipper.Intersect(Clipper.Union(beach, new PathsD(), FillRule.NonZero, 2), new PathsD { Polygons.Rect(beachArea.MinX, beachArea.MinY, beachArea.MaxX, beachArea.MaxY) }, FillRule.NonZero, 2);
        if (beach.Count > 0)
        {
            int kept = 0;
            osmWoods = RunwayClearing.Cut(osmWoods, beach, ref kept); osmScrub = RunwayClearing.Cut(osmScrub, beach, ref kept);
            trees = Clipper.Difference(trees, beach, FillRule.NonZero, 2); shrubs = Clipper.Difference(shrubs, beach, FillRule.NonZero, 2);
            if (kept > 0) log.WriteLine($"{s.Name}: {kept} wood/scrub area(s) enclose a beach and keep it (an area cannot hold a hole)");
        }
        // ⭐ CE-5509 — a runway fills its treeless band, and no tree or bush stands within RunwayClearing.Gap of its paving
        var vegetation = Clipper.Union(PathsOf(osmWoods), Clipper.Union(trees, PathsOf(osmScrub), FillRule.NonZero, 2), FillRule.NonZero, 2);
        runways = runways.Select(g => g.Mode == RunwayRules.Mode ? RunwayClearing.FitToBand(g, vegetation) : g).ToList();
        var clear = Clipper.Union(new PathsD(runways.Where(g => g.Mode == RunwayRules.Mode).SelectMany(g => RunwayClearing.Corridor(g))), new PathsD(), FillRule.NonZero, 2);
        if (clear.Count > 0)
        {
            osmWoods = RunwayClearing.Cut(osmWoods, clear); osmScrub = RunwayClearing.Cut(osmScrub, clear);
            trees = Clipper.Difference(trees, clear, FillRule.NonZero, 2); shrubs = Clipper.Difference(shrubs, clear, FillRule.NonZero, 2);
        }
        f.Ground.AddRange(runways);
        foreach (var g in runways) log.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{s.Name}: {g.Label} {g.Width:0} m wide, woods held {RunwayClearing.Gap:0} m clear"));
        f.Trees.AddRange(set.ReadTrees().Select(t => Move(t.X, t.Y)).Where(t => !RunwayClearing.Inside(clear, t.X, t.Y) && !RunwayClearing.Inside(beach, t.X, t.Y)));
        // bare ground along the shore is sand where OSM has no beach
        var shore = Clipper.Difference(land, Clipper.InflatePaths(land, -45, JoinType.Round, EndType.Polygon), FillRule.NonZero, 2);
        var bare = Clipper.Intersect(Gap(BareClass, beaches), shore, FillRule.NonZero, 2);
        // ⚠ a hole ring (negative area) is dropped: the clearing inside an area is filled
        List<AreaFeature> AsAreas(PathsD paths, string? kind, double? density) => paths.Where(p => Clipper.Area(p) > 400)
            .Select(p => new AreaFeature(p.Append(p[0]).Select(q => (Math.Round(q.x, 2), Math.Round(q.y, 2))).ToList(), kind, density)).ToList();
        f.Woods.AddRange(osmWoods); f.Woods.AddRange(AsAreas(trees, null, VegetationRules.DefaultDensityPerHa));
        f.Scrub.AddRange(osmScrub); f.Scrub.AddRange(AsAreas(shrubs, "scrub", null));
        f.Sand.AddRange(AsAreas(Hrot.Terrain.Import.HoleFree.Split(Clipper.Union(Clipper.Union(beaches, bare, FillRule.NonZero, 2), beach, FillRule.NonZero, 2)), "sand", null));   // ⭐ CE-5511: OSM beaches, WorldCover bare shore and the shore band, one set

        static double Ha(PathsD p) => p.Sum(Clipper.Area) / 10000.0;
        log.WriteLine(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{s.Name}: {buildings.Count} buildings, {runways.Count} runway(s); forest {Ha(PathsOf(osmWoods)):0.0} ha OSM + {Ha(trees):0.0} ha WorldCover; scrub {Ha(PathsOf(osmScrub)):0.0} ha OSM + {Ha(shrubs):0.0} ha WorldCover; sand {Ha(beaches):0.0} ha OSM + {Ha(beach):0.0} ha shore band (CE-5511) + {Ha(bare):0.0} ha WorldCover"));
    }

    // WorldCover's pixels of one class inside a box, as squares (a row's run joined), composed coordinates
    private static Func<float, PathsD> WorldCover(Placed island, string sources, Box box)
    {
        var cog = CogReader.OpenAsync(new FolderRangeSource(Path.Combine(sources, island.Source.Name)), "worldcover.tif", CancellationToken.None).GetAwaiter().GetResult()
                  ?? throw new FileNotFoundException($"{island.Source.Name}: worldcover.tif is missing");
        cog.LoadWindowAsync(0, 0, cog.Width - 1, cog.Height - 1, CancellationToken.None).GetAwaiter().GetResult();
        return cls =>
        {
            var squares = new PathsD();
            for (int r = 0; r < cog.Height; r++)
            {
                int from = -1;
                for (int c = 0; c <= cog.Width; c++)
                {
                    bool hit = c < cog.Width && cog.Pixel(c, r) == cls;
                    if (hit) { if (from < 0) from = c; continue; }
                    if (from < 0) continue;
                    // ⭐ the four corners, not a rectangle: the pixel grid is slightly turned in UTM (meridian convergence), and a long run's rectangle leaves stripes
                    double south = cog.OriginLat - (r + 0.5) * cog.StepLat, north = cog.OriginLat - (r - 0.5) * cog.StepLat;
                    double west = cog.OriginLon + (from - 0.5) * cog.StepLon, east = cog.OriginLon + (c - 0.5) * cog.StepLon;
                    from = -1;
                    var quad = new[] { island.Local(south, west), island.Local(south, east), island.Local(north, east), island.Local(north, west) };
                    if (quad[2].X < box.MinX || quad[0].X > box.MaxX || quad[2].Y < box.MinY || quad[0].Y > box.MaxY) continue;
                    squares.Add(new PathD(quad.Select(q => new PointD(Math.Round(q.X, 2), Math.Round(q.Y, 2)))));
                }
            }
            return Clipper.Intersect(Clipper.Union(squares, new PathsD(), FillRule.NonZero, 2), new PathsD { Polygons.Rect(box.MinX, box.MinY, box.MaxX, box.MaxY) }, FillRule.NonZero, 2);
        };
    }

    // ── composing and writing ───────────────────────────────────────────────────────────────────────

    private sealed record Composed(Ground Ground, Features Features, string Sources, string Work, List<Placed> Islands);

    private static Composed Compose(string dir, IReadOnlyList<IslandSource> which, Box area, TextWriter log)
    {
        string sources = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar))!, SourcesFolder);
        if (!Directory.Exists(sources)) sources = Path.Combine(Netconvert.RepoRoot() ?? ".", "assets", "terrain-input", SourcesFolder);
        var work = Path.Combine(Path.GetTempPath(), "hrot-archipelago-" + Guid.NewGuid().ToString("N")[..8]);
        var islands = which.Select(s => Place(s, sources)).ToList();
        var features = new Features();
        foreach (var island in islands)
        {
            var b = island.Source.LocalBox;   // one island alone: its whole box and sea margin; in the composed sea: its inset and ring
            double grow = which.Count == 1 ? SeaMargin : RingM;
            var cover = new Box(b.MinX - grow, b.MinY - grow, b.MaxX + grow, b.MaxY + grow);
            AddIsland(island, sources, work, cover, which.Count == 1 ? cover : area, features, log);
        }
        return new Composed(new Ground(islands, area), features, sources, work, islands);
    }

    /// <summary>Writes one island alone (<see cref="Peleliu"/> / <see cref="Phawt"/> / <see cref="Lipe"/>): its box and a sea margin, ONE grid at 1 m, at its true place.</summary>
    public static IReadOnlyList<string> WriteIsland(string dir, string terrain, TextWriter log)
    {
        var island = Islands.FirstOrDefault(i => i.Terrain == terrain) ?? throw new ArgumentException($"'{terrain}' is not an island of the archipelago");
        var inner = island.LocalBox;
        var box = new Box(inner.MinX - SeaMargin, inner.MinY - SeaMargin, inner.MaxX + SeaMargin, inner.MaxY + SeaMargin);
        Directory.CreateDirectory(dir);
        var c = Compose(dir, new[] { island }, box, log);
        try
        {
            var frame = island.TrueFrame;
            Heights(dir, new LayoutPart(box.MinX, box.MinY, box.MaxX, box.MaxY, InsetCell, InputSetLayout.HeightsDir), 0, frame, c.Ground);
            WriteFeatures(dir, c, box, frame, log);
            WriteManifest(dir, terrain, new ManifestHead(terrain, frame, box.MinX, box.MinY, box.MaxX, box.MaxY));
            return InputSetChecks.Check(dir);
        }
        finally { Delete(c.Work); }
    }

    public static SetLayout Layout()
    {
        var insets = Islands.Select(s => { var b = s.LocalBox; return new LayoutInset(s.Name, b.MinX, b.MinY, b.MaxX, b.MaxY, InsetCell, InputSetLayout.InsetHeights(s.Name)); }).ToArray();
        return new SetLayout(new LayoutPart(-Half, -Half, Half, Half, OuterCell, InputSetLayout.OuterHeights), RingM, insets);
    }

    /// <summary>Writes the composed sparse set (the three islands in one sea) to <paramref name="dir"/> and returns the format checks' findings.</summary>
    public static IReadOnlyList<string> Write(string dir, TextWriter log)
    {
        Directory.CreateDirectory(dir);
        var all = new Box(-Half, -Half, Half, Half);
        var c = Compose(dir, Islands, all, log);
        try
        {
            var layout = Layout();
            Heights(dir, layout.Outer, 0, ComposedFrame, c.Ground);
            foreach (var inset in layout.Insets) Heights(dir, inset, layout.RingM, ComposedFrame, c.Ground);
            WriteFeatures(dir, c, all, ComposedFrame, log);
            WriteManifest(dir, Name, new ManifestHead(Name, ComposedFrame, -Half, -Half, Half, Half) { Layout = layout });
            return InputSetChecks.Check(dir);
        }
        finally { Delete(c.Work); }
    }

    private static void Delete(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (IOException) { }
    }

    private static void Heights(string dir, LayoutPart p, double ring, UtmFrame frame, Ground ground)
    {
        // rows in parallel (a pure function), written in order, north first
        double minX = p.MinX - ring, minY = p.MinY - ring, cell = p.CellM;
        int cols = (int)Math.Round((p.MaxX + ring - minX) / cell) + 1, rows = (int)Math.Round((p.MaxY + ring - minY) / cell) + 1;
        using var hw = new HeightsWriter(Path.Combine(dir, p.Heights), new HeightsInfo(minX, minY, cell, cols, rows, frame));
        var block = new float[256][];
        for (int i = 0; i < block.Length; i++) block[i] = new float[cols];
        for (int r0 = 0; r0 < rows; r0 += block.Length)
        {
            int n = Math.Min(block.Length, rows - r0);
            Parallel.For(0, n, k =>
            {
                double y = minY + (rows - 1 - (r0 + k)) * cell;
                for (int c = 0; c < cols; c++) block[k][c] = ground.Height(minX + c * cell, y);
            });
            for (int k = 0; k < n; k++) hw.WriteRow(block[k]);
        }
    }

    private static void WriteFeatures(string dir, Composed c, Box box, UtmFrame frame, TextWriter log)
    {
        var f = c.Features;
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
        // a building stands on the composed ground: its base the lowest under its corners, its storeys and openings with it
        var buildings = f.Buildings.Where(b => b.Footprint.All(p => box.Contains(p.X, p.Y))).Select(b =>
        {
            double z = Math.Round(b.Footprint.Min(p => (double)c.Ground.Height(p.X, p.Y)), 2), up = z - b.BaseZ;
            return b with
            {
                BaseZ = z, RidgeZ = b.RidgeZ + up, StoreyZ = b.StoreyZ.Select(v => Math.Round(v + up, 2)).ToList(),
                Openings = b.Openings.Select(o => o with { Z = Math.Round(o.Z + up, 2) }).ToList(),
            };
        }).ToList();
        GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), buildings);
        GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
        TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), f.Trees.Where(t => box.Contains(t.X, t.Y)).Select(t => (t.X, t.Y, Math.Round((double)c.Ground.Height(t.X, t.Y), 2))).ToList());
        GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), f.Walls.Where(w => w.Line.All(p => box.Contains(p.X, p.Y))).ToList(), "no walls in this area");
        var sea = new AreaFeature(new List<(double, double)> { (box.MinX, box.MinY), (box.MaxX, box.MinY), (box.MaxX, box.MaxY), (box.MinX, box.MaxY), (box.MinX, box.MinY) }, "sea") { Level = 0 };
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), Clip(f.Water).Prepend(sea).ToList());
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), Clip(f.Woods));
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Scrub), Clip(f.Scrub));
        GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Sand), Clip(f.Sand));
        GeoJsonWriter.WriteGround(Path.Combine(dir, InputSetLayout.Ground), f.Ground.Where(g => g.Points.All(p => box.Contains(p.X, p.Y))).ToList());
        WriteRoads(dir, c, box, frame, log);
    }

    // every island's highways as ONE OSM file in the set's frame, through netconvert (the pipeline's own road builder)
    private static void WriteRoads(string dir, Composed c, Box box, UtmFrame frame, TextWriter log)
    {
        Directory.CreateDirectory(c.Work);
        var file = Path.Combine(c.Work, "roads.osm");
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        var ways = new List<(long[] Nodes, IReadOnlyDictionary<string, string> Tags)>();
        using (var w = System.Xml.XmlWriter.Create(file, new System.Xml.XmlWriterSettings { Indent = true }))
        {
            w.WriteStartElement("osm"); w.WriteAttributeString("version", "0.6");
            long next = 1;
            foreach (var island in c.Islands)
            {
                var model = OsmXmlReader.Read(Path.Combine(c.Sources, island.Source.Name + ".osm"), island.True);
                var ids = new Dictionary<long, long>();
                foreach (var way in model.Ways)
                {
                    if (!way.Tags.ContainsKey("highway")) continue;
                    var pts = way.Nodes.Where(model.Nodes.ContainsKey).ToList();
                    if (pts.Count < 2 || !pts.Any(id => box.Contains(model.Nodes[id].X, model.Nodes[id].Y))) continue;
                    var at = new long[pts.Count];
                    for (int i = 0; i < pts.Count; i++)
                    {
                        if (!ids.TryGetValue(pts[i], out var mine))
                        {
                            ids[pts[i]] = mine = next++;
                            var (lat, lon) = AreaFrame.ToGeo(frame, model.Nodes[pts[i]].X, model.Nodes[pts[i]].Y);
                            w.WriteStartElement("node"); w.WriteAttributeString("id", mine.ToString(inv)); w.WriteAttributeString("lat", lat.ToString("0.0000000", inv));
                            w.WriteAttributeString("lon", lon.ToString("0.0000000", inv)); w.WriteAttributeString("version", "1"); w.WriteEndElement();
                        }
                        at[i] = mine;
                    }
                    ways.Add((at, way.Tags));
                }
            }
            for (int k = 0; k < ways.Count; k++)
            {
                w.WriteStartElement("way"); w.WriteAttributeString("id", (k + 1).ToString(inv)); w.WriteAttributeString("version", "1");
                foreach (var n in ways[k].Nodes) { w.WriteStartElement("nd"); w.WriteAttributeString("ref", n.ToString(inv)); w.WriteEndElement(); }
                foreach (var (key, value) in ways[k].Tags) { w.WriteStartElement("tag"); w.WriteAttributeString("k", key); w.WriteAttributeString("v", value); w.WriteEndElement(); }
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        if (ways.Count == 0) return;
        try
        {
            new NetconvertRoadBuilder(box.MinX, box.MinY, box.MaxX, box.MaxY).BuildAsync(file, frame, Path.GetFullPath(Path.Combine(dir, "roads")), CancellationToken.None).GetAwaiter().GetResult();
            log.WriteLine($"roads: {ways.Count} ways");
        }
        catch (Exception e) when (e is not OperationCanceledException) { log.WriteLine("WARNING: this terrain has NO ROADS — SUMO's netconvert is required (run scripts/install-sumo.sh, or set HROT_SUMO_HOME): " + e.Message); /* ⭐ CE-5133 */ }
    }

    private static void WriteManifest(string dir, string name, ManifestHead head)
        => Manifest.Write(dir, head, "generator", w =>
        {
            w.WriteString("name", name);
            w.WriteString("design", "docs/designs/terrain/DESIGN_Archipelago_Showcase.md §0");
            w.WriteString("attribution", "Map data © OpenStreetMap contributors (ODbL 1.0); Copernicus DEM GLO-30 © DLR e.V. 2010-2014 and © Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS by the European Union and ESA; © ESA WorldCover project 2021 / Contains modified Copernicus Sentinel data (2021) processed by ESA WorldCover consortium (CC-BY 4.0)");
        });
}
