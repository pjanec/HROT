using Clipper2Lib;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐ The pipeline the editor's wizard and the CLI drive (docs/DESIGN_Terrain_From_OSM.md §14.3). PREVIEW needs no DEM and no netconvert — only the
/// (cached) OSM download and the rules. WRITE adds the DEM, the 1 m heights, the road net and the manifest, into a temp folder that is moved
/// into place only when everything succeeded and the result passes <see cref="InputSetChecks"/>.
/// </summary>
public sealed class OsmTerrainPipeline : IOsmTerrainPipeline
{
    public const double MarginMetres = 200;
    private readonly IOsmSource _osm;
    private readonly IDemSource _dem;
    private readonly IRoadBuilder _roads;
    private readonly DownloadCache _cache;
    private readonly OsmBudget _budget;

    public OsmTerrainPipeline(IOsmSource osm, IDemSource dem, IRoadBuilder roads, DownloadCache cache, OsmBudget? budget = null)
    {
        _osm = osm; _dem = dem; _roads = roads; _cache = cache; _budget = budget ?? OsmBudget.Default;
    }

    public double RecommendedSideMetres => AreaFrame.RecommendedSideMetres;

    public (double WidthM, double HeightM, string? Refusal) Measure(GeoBox area) => AreaFrame.Measure(area);

    public async Task<OsmPreview> PreviewAsync(GeoBox area, OsmImportOptions options, IProgress<OsmProgress>? progress, CancellationToken cancellation)
    {
        var a = await AnalyseAsync(area, options, progress, cancellation).ConfigureAwait(false);
        return PreviewBuilder.Build(a, _budget, _dem.Name);
    }

    private async Task<AreaAnalysis> AnalyseAsync(GeoBox area, OsmImportOptions options, IProgress<OsmProgress>? progress, CancellationToken ct, OsmArea? layout = null)
    {
        // a dense box is all 1 m (its size is the grid's); a COARSE area's size was checked by OsmAreaRules (CE-5516)
        var (_, _, refusal) = Measure(area);
        if (refusal != null && !(layout != null && AreaFrame.Validate(area) == null)) throw new ArgumentException(refusal, nameof(area));
        var bounds = AreaFrame.FromBox(area);
        var margin = AreaFrame.WithMargin(area, MarginMetres);

        ct.ThrowIfCancellationRequested();
        string file = layout == null ? await FetchAsync(margin, OsmQuery.Full, progress, ct).ConfigureAwait(false)
                                     : await FetchLayoutAsync(margin, layout, progress, ct).ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();
        progress?.Report(new OsmProgress(OsmStage.Parse, 0, "Reading the map data…"));
        var model = await Task.Run(() => OsmXmlReader.Read(file, bounds.Frame), ct).ConfigureAwait(false);
        progress?.Report(new OsmProgress(OsmStage.Parse, 1, "Map data read"));

        return await Task.Run(() =>
        {
            progress?.Report(new OsmProgress(OsmStage.Buildings, 0, "Building footprints, doors and windows…"));
            var buildings = options.Buildings ? BuildingRules.Apply(model, options, bounds) : new BuildingRulesResult();
            ct.ThrowIfCancellationRequested();
            progress?.Report(new OsmProgress(OsmStage.Vegetation, 0, "Woods, trees, walls and water…"));
            var veg = options.Trees ? VegetationRules.Apply(model, bounds) : new VegetationResult();
            var walls = options.Walls ? BarrierRules.Apply(model, bounds) : new List<WallDraft>();
            int filled = 0;
            var water = options.Water ? WaterRules.Apply(model, bounds, ref filled) : new List<AreaDraft>();
            var roads = RoadRules.PreviewLines(model, bounds);
            var pois = PoiRules.Apply(model, bounds);   // ⭐ CE-13304
            progress?.Report(new OsmProgress(OsmStage.Vegetation, 1, "Rules applied"));
            return new AreaAnalysis { Bounds = bounds, OsmFile = file, Model = model, Buildings = buildings, Vegetation = veg, Walls = walls, Water = water, Runways = RunwayRules.Apply(model, bounds), Roads = roads, Pois = pois, FilledHoles = filled };
        }, ct).ConfigureAwait(false);
    }

    // ⭐ CE-5520 — one cached download per box and query kind (a coarse file is never read as a full one; the old "area.osm" lacked the points of interest's keys)
    private Task<string> FetchAsync(GeoBox box, OsmQuery kind, IProgress<OsmProgress>? progress, CancellationToken ct)
        => _cache.GetOrFetchAsync(box, kind == OsmQuery.Full ? "area-full.osm" : "area-coarse.osm", dest => _osm.FetchAsync(box, kind, dest, progress, ct));

    // ⭐ CE-5520 (R-5083) — the coarse area with a COARSE query, each inset's box ⊕ ring ⊕ margin with a FULL one, merged by OSM id into the one file the analysis and
    //   netconvert read
    private async Task<string> FetchLayoutAsync(GeoBox outerMargin, OsmArea area, IProgress<OsmProgress>? progress, CancellationToken ct)
    {
        var parts = new List<string> { await FetchAsync(outerMargin, OsmQuery.Coarse, progress, ct).ConfigureAwait(false) };
        var key = new System.Text.StringBuilder();
        foreach (var inset in area.Insets)
        {
            var box = AreaFrame.WithMargin(inset.Box, OsmAreaRules.RingM + MarginMetres);
            parts.Add(await FetchAsync(box, OsmQuery.Full, progress, ct).ConfigureAwait(false));
            key.Append(_cache.FolderFor(box)).Append(';');
        }
        string hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key.ToString()))).ToLowerInvariant()[..16];
        return await _cache.GetOrFetchAsync(outerMargin, $"area-layout-{hash}.osm", dest => { OsmXmlMerge.Merge(parts, dest); return Task.CompletedTask; }).ConfigureAwait(false);
    }

    public async Task<string> WriteInputSetAsync(GeoBox area, OsmImportOptions options, string outputFolder, IProgress<OsmProgress>? progress, CancellationToken cancellation)
    {
        string full = Path.GetFullPath(outputFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (Directory.Exists(full) && Directory.EnumerateFileSystemEntries(full).Any())
            throw new IOException($"the output folder {full} already exists and is not empty — choose another name or remove it");

        var a = await AnalyseAsync(area, options, progress, cancellation).ConfigureAwait(false);
        var (verdict, reason) = _budget.Evaluate(PreviewBuilder.CountsOf(a));
        if (verdict == BudgetVerdict.Refused) throw new InvalidOperationException("the area is refused: " + reason);

        string parent = Path.GetDirectoryName(full) ?? throw new IOException("no parent folder for " + full);
        Directory.CreateDirectory(parent);
        string tmp = full + ".osm-tmp-" + Guid.NewGuid().ToString("N")[..8];
        Directory.CreateDirectory(tmp);
        try
        {
            await WriteAllAsync(a, area, options, tmp, progress, cancellation).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            if (Directory.Exists(full)) Directory.Delete(full);   // empty (checked above)
            Directory.Move(tmp, full);
            return full;
        }
        catch
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (IOException) { /* best effort */ } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    // ── ⭐ CE-5516 (DESIGN_Terrain_From_OSM §15) — an area with 1 m insets: ONE analysis of the coarse area, the content counted inside the insets ──

    public async Task<OsmPreview> PreviewAsync(OsmArea area, OsmImportOptions options, IProgress<OsmProgress>? progress, CancellationToken cancellation)
    {
        if (area.IsDense) return await PreviewAsync(area.Outer, options, progress, cancellation).ConfigureAwait(false);
        Refuse(area);
        var a = InsetsOnly(await AnalyseAsync(area.Outer, options, progress, cancellation, layout: area).ConfigureAwait(false), area);
        return PreviewBuilder.Build(a, _budget, _dem.Name, LayoutCounts(a, area));
    }

    public async Task<string> WriteInputSetAsync(OsmArea area, OsmImportOptions options, string outputFolder, IProgress<OsmProgress>? progress, CancellationToken cancellation)
    {
        if (area.IsDense) return await WriteInputSetAsync(area.Outer, options, outputFolder, progress, cancellation).ConfigureAwait(false);
        Refuse(area);
        string full = Path.GetFullPath(outputFolder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (Directory.Exists(full) && Directory.EnumerateFileSystemEntries(full).Any())
            throw new IOException($"the output folder {full} already exists and is not empty — choose another name or remove it");
        var a = InsetsOnly(await AnalyseAsync(area.Outer, options, progress, cancellation, layout: area).ConfigureAwait(false), area);
        var (verdict, reason) = _budget.Evaluate(LayoutCounts(a, area));
        if (verdict == BudgetVerdict.Refused) throw new InvalidOperationException("the area is refused: " + reason);
        string parent = Path.GetDirectoryName(full) ?? throw new IOException("no parent folder for " + full);
        Directory.CreateDirectory(parent);
        string tmp = full + ".osm-tmp-" + Guid.NewGuid().ToString("N")[..8];
        Directory.CreateDirectory(tmp);
        try
        {
            await WriteAllAsync(a, area.Outer, options, tmp, progress, cancellation, area).ConfigureAwait(false);
            cancellation.ThrowIfCancellationRequested();
            if (Directory.Exists(full)) Directory.Delete(full);
            Directory.Move(tmp, full);
            return full;
        }
        catch
        {
            try { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }

    private static void Refuse(OsmArea area)
    {
        var hard = OsmAreaRules.Check(area).Where(f => f.Severity == AreaSeverity.Hard).ToList();
        if (hard.Count > 0) throw new ArgumentException("the area cannot be a terrain: " + string.Join("; ", hard.Select(f => (f.Who != null ? f.Who + ": " : "") + f.Text)), nameof(area));
    }

    // an inset's rectangle in the coarse area's frame, inside its bounds (whole metres, so the 1 m posts lie on the outer's lattice)
    private static (double MinX, double MinY, double MaxX, double MaxY) InsetRect(AreaBounds outer, GeoBox box)
    {
        var r = OsmAreaRules.InFrame(outer.Frame, box);
        return (Math.Max(r.MinX, outer.MinX), Math.Max(r.MinY, outer.MinY), Math.Min(r.MaxX, outer.MaxX), Math.Min(r.MaxY, outer.MaxY));
    }

    // R-5083 — buildings and points of interest only inside the insets (outside, the coarse ground could only hold houses as built-up areas, and the coarse query
    // fetches neither); everything else stays whole
    private static AreaAnalysis InsetsOnly(AreaAnalysis a, OsmArea area)
    {
        var rects = area.Insets.Select(i => InsetRect(a.Bounds, i.Box)).ToList();
        bool Inside(BuildingDraft b) => rects.Any(r => b.Ring.All(p => p.x >= r.MinX && p.x <= r.MaxX && p.y >= r.MinY && p.y <= r.MaxY));
        var kept = new BuildingRulesResult();
        foreach (var b in a.Buildings.Buildings) if (Inside(b)) { kept.Buildings.Add(b); kept.Doors += b.Doors; kept.Windows += b.Windows; }
        return new AreaAnalysis
        {
            Bounds = a.Bounds, OsmFile = a.OsmFile, Model = a.Model, Buildings = kept, Vegetation = a.Vegetation, Walls = a.Walls, Water = a.Water,
            Runways = a.Runways, Roads = a.Roads, Pois = a.Pois.Where(p => rects.Any(r => p.X >= r.MinX && p.X <= r.MaxX && p.Y >= r.MinY && p.Y <= r.MaxY)).ToList(), FilledHoles = a.FilledHoles,
        };
    }

    // the content the budget weighs: buildings and openings in the insets (already filtered), lone trees in them, and the woods' trees on their share inside them
    private static OsmCounts LayoutCounts(AreaAnalysis a, OsmArea area)
    {
        var rects = area.Insets.Select(i => InsetRect(a.Bounds, i.Box)).ToList();
        var clip = new PathsD(rects.Select(r => new PathD(new[] { new PointD(r.MinX, r.MinY), new PointD(r.MaxX, r.MinY), new PointD(r.MaxX, r.MaxY), new PointD(r.MinX, r.MaxY) })));
        double woodsIn = 0, treesIn = 0;
        foreach (var w in a.Vegetation.Woods)
        {
            double inside = Math.Abs(Clipper.Area(Clipper.Intersect(new PathsD { w.Ring }, clip, FillRule.NonZero, 2)));
            woodsIn += inside; treesIn += inside * (w.Density ?? 0) / 10000.0;
        }
        int lone = a.Vegetation.Trees.Count(t => rects.Any(r => t.X >= r.MinX && t.X <= r.MaxX && t.Y >= r.MinY && t.Y <= r.MaxY));
        var all = PreviewBuilder.CountsOf(a);
        return all with { Buildings = a.Buildings.Enterable, Doors = a.Buildings.Doors, Windows = a.Buildings.Windows, LoneTrees = lone, WoodsAreaM2 = woodsIn, EstimatedTrees = lone + treesIn };
    }

    private async Task WriteAllAsync(AreaAnalysis a, GeoBox area, OsmImportOptions options, string dir, IProgress<OsmProgress>? progress, CancellationToken ct, OsmArea? layout = null)
    {
        var bounds = a.Bounds;

        progress?.Report(new OsmProgress(OsmStage.Heights, 0, "Fetching elevation data…"));
        await _dem.PrepareAsync(area, Path.Combine(_cache.FolderFor(area), "dem"), progress, ct).ConfigureAwait(false);
        var hb = new HeightBuilder(_dem, bounds, a.Model);
        SetLayout? setLayout = null;
        if (layout == null)
        {
            var heightProgress = new Progress<double>(f => progress?.Report(new OsmProgress(OsmStage.Heights, f, "Resampling the heights to 1 m…")));
            await Task.Run(() => hb.Write(Path.Combine(dir, "heights"), heightProgress, ct), ct).ConfigureAwait(false);
        }
        else
        {
            // ⭐ CE-5516 (§15.3) — the coarse outer at its cell, then each inset at 1 m over its box ⊕ ring: ONE ground (the DEM levelled across the roads), one frame
            double cell = layout.OuterCellM;
            var outerPart = new LayoutPart(bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY, cell, InputSetLayout.OuterHeights);
            var coarseProgress = new Progress<double>(f => progress?.Report(new OsmProgress(OsmStage.Heights, f * 0.2, $"The coarse area's heights at {cell:0} m…")));
            await Task.Run(() => hb.Write(Path.Combine(dir, InputSetLayout.OuterHeights), bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY, cell, coarseProgress, ct), ct).ConfigureAwait(false);
            var insets = new List<LayoutInset>();
            for (int i = 0; i < layout.Insets.Count; i++)
            {
                var inset = layout.Insets[i];
                var r = InsetRect(bounds, inset.Box);
                double ring = OsmAreaRules.RingM;
                int k = i;
                var insetProgress = new Progress<double>(f => progress?.Report(new OsmProgress(OsmStage.Heights, 0.2 + 0.8 * (k + f) / layout.Insets.Count, $"The inset '{inset.Name}' at 1 m…")));
                await Task.Run(() => hb.Write(Path.Combine(dir, InputSetLayout.InsetHeights(inset.Name)), r.MinX - ring, r.MinY - ring, r.MaxX + ring, r.MaxY + ring, 1.0, insetProgress, ct), ct).ConfigureAwait(false);
                insets.Add(new LayoutInset(inset.Name, r.MinX, r.MinY, r.MaxX, r.MaxY, 1.0, InputSetLayout.InsetHeights(inset.Name)));
            }
            setLayout = new SetLayout(outerPart, OsmAreaRules.RingM, insets);
        }

        progress?.Report(new OsmProgress(OsmStage.Roads, 0, "Building the road net…"));
        // ⭐ CE-4409 — roads are OPTIONAL: a failing netconvert imports the terrain WITHOUT roads and says so (a warning, never a stop). 🔒 User, 2026-11-10: "if sumo roadnet fails, it shouldn't fail the whole import."
        string roadsDir = Path.Combine(dir, "roads");
        try
        {
            await _roads.BuildAsync(a.OsmFile, bounds.Frame, roadsDir, ct).ConfigureAwait(false);
            // ⭐ AQ93 E2b — netconvert writes a FLAT net: give it OUR heights (the grid just written), so the roads lie on the ground in SUMO's own sim and in the 3-D map
            string net = Path.Combine(roadsDir, "roads.net.xml");
            if (File.Exists(net)) await Task.Run(() => { if (layout == null) NetElevation.Apply(net, dir); else NetElevation.Apply(net, hb.GroundAt); }, ct).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            try { if (Directory.Exists(roadsDir)) Directory.Delete(roadsDir, true); } catch (IOException) { /* best effort */ } catch (UnauthorizedAccessException) { }
            progress?.Report(new OsmProgress(OsmStage.Roads, 1, "No roads — the road net could not be built") { Warning = "No roads were imported — " + e.Message });
        }

        await Task.Run(() =>
        {
            progress?.Report(new OsmProgress(OsmStage.Buildings, 0, "Standing the buildings on the ground…"));
            var buildings = a.Buildings.Buildings.Select(d => BuildingRules.Finish(d, hb.GroundAt)).ToList();
            GeoJsonWriter.WriteBuildings(Path.Combine(dir, InputSetLayout.Buildings), buildings);
            GeoJsonWriter.WriteUnassigned(Path.Combine(dir, InputSetLayout.Unassigned), new List<Opening>());
            ct.ThrowIfCancellationRequested();

            progress?.Report(new OsmProgress(OsmStage.Vegetation, 0, "Trees, walls, water…"));
            var trees = a.Vegetation.Trees.Select(t => (t.X, t.Y, Math.Round(hb.GroundAt(t.X, t.Y), 2))).ToList();
            TreesCsv.Write(Path.Combine(dir, InputSetLayout.Trees), trees);
            GeoJsonWriter.WriteWalls(Path.Combine(dir, InputSetLayout.Walls), a.Walls.Select(w => w.ToFeature()).ToList(), "no walls or fences in this area");
            if (a.Pois.Count > 0) GeoJsonWriter.WritePois(Path.Combine(dir, InputSetLayout.Pois), a.Pois);   // ⭐ CE-13304
            if (a.Water.Count > 0) GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Water), a.Water.Select(w => w.ToFeature()).ToList());
            if (a.Runways.Count > 0) GeoJsonWriter.WriteGround(Path.Combine(dir, InputSetLayout.Ground), a.Runways);   // ⭐ CE-13152
            if (a.Vegetation.Scrub.Count > 0) GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Scrub), a.Vegetation.Scrub.Select(w => w.ToFeature()).ToList());
            if (a.Vegetation.Woods.Count > 0) GeoJsonWriter.WriteAreas(Path.Combine(dir, InputSetLayout.Woods), a.Vegetation.Woods.Select(w => w.ToFeature()).ToList());
            ct.ThrowIfCancellationRequested();

            progress?.Report(new OsmProgress(OsmStage.Write, 0, "Writing the manifest…"));
            var head = new ManifestHead(options.Name, bounds.Frame, bounds.MinX, bounds.MinY, bounds.MaxX, bounds.MaxY) { Layout = setLayout };
            Manifest.Write(dir, head, "source", w =>
            {
                w.WriteString("osm", a.Model.DataTimestamp ?? "unknown");
                w.WriteString("dem", _dem.Name);
                w.WriteString("attribution", PreviewBuilder.Attribution(_dem.Name));
                w.WriteString("licence", "OpenStreetMap data: ODbL 1.0 (https://www.openstreetmap.org/copyright)");
                w.WriteStartArray("box");
                w.WriteNumberValue(area.South); w.WriteNumberValue(area.West); w.WriteNumberValue(area.North); w.WriteNumberValue(area.East);
                w.WriteEndArray();
                w.WriteString("generator", "hrot-terrain-osm");
            });
            var problems = InputSetChecks.Check(dir);
            if (problems.Count > 0) throw new InvalidDataException("the written input set fails its format checks: " + string.Join("; ", problems.Take(5)));
            progress?.Report(new OsmProgress(OsmStage.Write, 1, "Input set written"));
        }, ct).ConfigureAwait(false);
    }
}
