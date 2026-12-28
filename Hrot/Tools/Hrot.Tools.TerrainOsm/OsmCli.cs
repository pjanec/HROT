using System.Globalization;
using Hrot.Terrain.Import;
using Hrot.Terrain.Osm;
using Hrot.Terrain.Osm.Dem;
using Hrot.Terrain.Osm.Roads;

namespace Hrot.Tools.TerrainOsm;

/// <summary>
/// ⭐ E-12: <c>hrot-terrain-osm --bbox s,w,n,e --name N [--inset NAME:s,w,n,e]… [--coarse-cell M] [--out DIR] [--preview-only] [--osm-file F] [--dem-dir D]</c>.
/// ⭐ CE-5517 (§15): with insets the box is the COARSE area and each inset is 1 m; <see cref="OsmAreaRules"/> are checked before any download.
/// Composes the REAL sources: Overpass (or <c>--osm-file</c>, offline), the Copernicus DEM (or <c>--dem-dir</c>, offline tiles) and netconvert.
/// </summary>
public static class OsmCli
{
    public const string Usage = "usage: hrot-terrain-osm --bbox south,west,north,east --name NAME [--inset NAME:south,west,north,east]... [--coarse-cell 10|20|50] [--out DIR] [--preview-only] [--osm-file FILE] [--dem-dir DIR] [--import [--replace] [--terrains DIR] [--no-navmesh]]";

    public sealed record Args(GeoBox Box, string Name, string Out, bool PreviewOnly, string? OsmFile, string? DemDir, bool Import = false, bool Replace = false, string? Terrains = null, bool NoNavmesh = false,
                              IReadOnlyList<OsmInsetBox>? Insets = null, double CoarseCell = OsmArea.DefaultOuterCellM)
    {
        /// <summary>The picked area: the box alone (dense), or the coarse area with its insets.</summary>
        public OsmArea Area => new(Box, Insets ?? Array.Empty<OsmInsetBox>(), CoarseCell);
    }

    public static Args Parse(string[] args)
    {
        string? bbox = null, name = null, outDir = null, osm = null, dem = null;
        bool previewOnly = false, import = false, replace = false, noNavmesh = false;
        string? terrains = null, coarseCell = null;
        var insets = new List<OsmInsetBox>();
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException(args[i] + " needs a value");
            switch (args[i])
            {
                case "--bbox": bbox = Next(); break;
                case "--name": name = Next(); break;
                case "--inset": insets.Add(ParseInset(Next())); break;
                case "--coarse-cell": coarseCell = Next(); break;
                case "--out": outDir = Next(); break;
                case "--preview-only": previewOnly = true; break;
                case "--osm-file": osm = Next(); break;
                case "--dem-dir": dem = Next(); break;
                case "--import": import = true; break;
                case "--replace": replace = true; break;
                case "--terrains": terrains = Next(); break;
                case "--no-navmesh": noNavmesh = true; break;   // ⭐ CE-4393 — skip the navmesh prefill
                default: throw new ArgumentException("unknown argument " + args[i]);
            }
        }
        if (import && previewOnly) throw new ArgumentException("--import needs a full write, not --preview-only");
        if (bbox == null) throw new ArgumentException("--bbox is required");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("--name is required");
        var box = ParseBox(bbox, "--bbox must be four numbers: south,west,north,east (degrees)");
        double cell = OsmArea.DefaultOuterCellM;
        if (coarseCell != null)
        {
            if (insets.Count == 0) throw new ArgumentException("--coarse-cell needs at least one --inset (one box alone is all 1 m)");
            if (!double.TryParse(coarseCell, NumberStyles.Float, CultureInfo.InvariantCulture, out cell) || Array.IndexOf(OsmArea.OuterCells, cell) < 0)
                throw new ArgumentException("--coarse-cell must be 10, 20 or 50");
        }
        return new Args(box, name, outDir ?? Path.Combine("terrain-input", name), previewOnly, osm, dem, import, replace, terrains, noNavmesh, insets, cell);
    }

    private static GeoBox ParseBox(string text, string refusal)
    {
        var p = text.Split(',');
        var v = new double[4];
        if (p.Length != 4) throw new ArgumentException(refusal);
        for (int i = 0; i < 4; i++)
            if (!double.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) throw new ArgumentException(refusal);
        return new GeoBox(v[0], v[1], v[2], v[3]);
    }

    private static OsmInsetBox ParseInset(string text)
    {
        const string refusal = "--inset must be NAME:south,west,north,east (degrees)";
        int colon = text.IndexOf(':');
        if (colon <= 0 || string.IsNullOrWhiteSpace(text[..colon])) throw new ArgumentException(refusal);
        return new OsmInsetBox(text[..colon], ParseBox(text[(colon + 1)..], refusal));
    }

    /// <param name="compose">The pipeline over the chosen sources; null = the real composition (<see cref="OsmPipelines.ForAreas"/>, netconvert). Tests pass an offline one.</param>
    public static async Task<int> RunAsync(string[] argv, TextWriter output, TextWriter error, CancellationToken ct,
                                           Func<IOsmSource, IDemSource, DownloadCache, IOsmTerrainPipeline>? compose = null)
    {
        Args a;
        try { a = Parse(argv); }
        catch (ArgumentException e) { error.WriteLine(e.Message); error.WriteLine(Usage); return 2; }

        var area = a.Area;
        var (w, h, refusal) = AreaFrame.Measure(a.Box);
        if (area.IsDense && refusal != null) { error.WriteLine(refusal); return 2; }   // a coarse area is not imported whole at 1 m
        var findings = OsmAreaRules.Check(area);   // ⭐ CE-5517 (§15.4) — before any download
        foreach (var f in findings)
        {
            bool hard = f.Severity == AreaSeverity.Hard;
            (hard ? error : output).WriteLine((hard ? "ERROR " : "NOTE ") + (f.Who is { } who ? who + ": " : "") + f.Text);
        }
        if (OsmAreaRules.AnyHard(findings)) return 2;

        string cacheRoot = a.OsmFile != null ? Path.Combine(Path.GetTempPath(), "hrot-terrain-osm-" + Guid.NewGuid().ToString("N")[..8])
                                             : Path.Combine(Path.GetTempPath(), "hrot-terrain-osm-cache");
        try
        {
            var http = HttpRetry.CreateClient();
            IOsmSource osm = a.OsmFile != null ? new FileOsmSource(a.OsmFile) : new OverpassSource(http);
            IDemSource dem = a.DemDir != null ? new CopernicusDem(new FolderRangeSource(a.DemDir)) : CopernicusDem.Online(http, Path.Combine(cacheRoot, "dem-tiles"));
            var cache = new DownloadCache(cacheRoot);
            var pipeline = compose?.Invoke(osm, dem, cache) ?? OsmPipelines.ForAreas(osm, dem, cache);   // ⭐ the ONE composition (CLI + editor wizard)
            var progress = new SyncProgress(m => output.WriteLine($"[{m.Stage}] {m.Message}"));
            var options = new OsmImportOptions { Name = a.Name };
            output.WriteLine(string.Create(CultureInfo.InvariantCulture, $"area {w:0} × {h:0} m"));

            var preview = await pipeline.PreviewAsync(area, options, progress, ct).ConfigureAwait(false);
            var c = preview.Counts;
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"enterable buildings {c.Buildings}, doors {c.Doors}, windows {c.Windows}, trees ≈ {c.EstimatedTrees:0} (lone {c.LoneTrees}, woods {c.WoodsAreaM2 / 10000:0.0} ha), roads {c.RoadKm:0.0} km, walls {c.Walls}, water {c.WaterAreas}"));
            foreach (var wn in preview.Warnings) output.WriteLine("  - " + wn);
            output.WriteLine($"budget: {preview.Verdict}" + (preview.VerdictReason != null ? " — " + preview.VerdictReason : ""));
            var est = ImportEstimate.Of(area, c.Buildings);
            output.WriteLine(string.Create(CultureInfo.InvariantCulture,
                $"estimate: 1 m ground {est.FineKm2:0.00} km², coarse {est.CoarseKm2:0.00} km², ≈ {est.DiskMb:0} MB on disk, ≈ {est.ImportSeconds / 60:0.0} min to import, ≈ {est.ImportPeakGb:0.0} GB peak, load ≈ {est.LoadGb:0.0} GB / {est.LoadSeconds:0} s"));
            output.WriteLine(preview.Attribution);
            if (preview.Verdict == BudgetVerdict.Refused) return 2;
            if (a.PreviewOnly) return 0;

            string folder = await pipeline.WriteInputSetAsync(area, options, a.Out, progress, ct).ConfigureAwait(false);
            output.WriteLine("input set written to " + Path.GetFullPath(folder));
            if (a.Import)
            {
                var importer = new TerrainImporter(a.Terrains) { NavmeshPrefill = a.NoNavmesh ? null : new NavmeshPrefill() };   // ⭐ CE-4393
                string terrain = await importer.ImportAsync(folder, a.Name, a.Replace, null, ct).ConfigureAwait(false);
                importer.LastReport!.WriteTo(output);
                output.WriteLine("terrain written to " + Path.GetFullPath(terrain));
            }
            return 0;
        }
        catch (OperationCanceledException) { error.WriteLine("cancelled — nothing was written"); return 130; }
        catch (Exception e) when (e is OsmServiceException or IOException or InvalidOperationException or ArgumentException or InvalidDataException)
        {
            error.WriteLine("failed: " + e.Message);
            return 1;
        }
        finally
        {
            if (a.OsmFile != null) { try { Directory.Delete(cacheRoot, true); } catch (IOException) { } }
        }
    }

    private sealed class SyncProgress : IProgress<OsmProgress>
    {
        private readonly Action<OsmProgress> _f;
        private OsmStage? _last;
        public SyncProgress(Action<OsmProgress> f) => _f = f;
        public void Report(OsmProgress value) { if (_last != value.Stage || value.Fraction >= 1) { _last = value.Stage; _f(value); } }
    }
}
