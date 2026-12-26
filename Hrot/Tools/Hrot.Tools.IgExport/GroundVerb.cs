using System.Globalization;
using Fdp.Toolkit.Terrain;

/// <summary>
/// CE-11121 — HROT's ground for an external image generator: <c>core.heights</c> (the terrain's bounds on a fine grid, every post HROT's own ground), <c>band.heights</c> (the apron's coarse lattice out beyond it),
/// <c>ground.json</c> (placements). The computing is <see cref="GroundExport"/> (Fdp.Toolkits, tested without this exe); this verb loads the folder and writes the files.
/// </summary>
internal static class GroundVerb
{
    public static int Run(string[] args)
    {
        if (args.Length < 3) throw new ExportException("usage: hrot-ig-export ground <terrain folder> <out folder> [--core-cell 1] [--band-cell 40] [--band-extent 4000]");
        var (folder, _, definition, name, world) = Loaded.Open(args[1]);
        Loaded.PrepareNet(definition, folder, name, world);   // a node's ground: the SUMO net attaches its ground beyond the terrain
        float coreCell = (float)Loaded.Option(args, 3, "--core-cell", 1.0);
        float bandCell = (float)Loaded.Option(args, 3, "--band-cell", DefaultBandCell(world));
        float extent = (float)Loaded.Option(args, 3, "--band-extent", TerrainWorldMesh.ApronDefaultExtent);
        return Write(folder, name, world, Path.GetFullPath(args[2]), coreCell, bandCell, extent);
    }

    public static int Write(string folder, string name, TerrainWorld world, string outDir, float coreCell, float bandCell, float extent)
    {
        if (IsSparse(world)) return WriteParts(folder, name, world, outDir, bandCell, extent);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Directory.CreateDirectory(outDir);
        var core = GroundExport.Core(world, coreCell);
        long tCore = sw.ElapsedMilliseconds;
        var band = GroundExport.Band(world, bandCell, extent);
        long tBand = sw.ElapsedMilliseconds;
        string corePath = Path.Combine(outDir, "core.heights"), bandPath = Path.Combine(outDir, "band.heights"), jsonPath = Path.Combine(outDir, "ground.json");
        using (var fs = File.Create(corePath)) core.Write(fs);
        using (var fs = File.Create(bandPath)) band.Write(fs);
        File.WriteAllText(jsonPath, GroundExport.Manifest(world, core, band, extent, CommitOf(folder)));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{name}: core {core.Cols}x{core.Rows} at {core.Cell} m ({new FileInfo(corePath).Length / 1048576.0:0.0} MB, {tCore} ms), band {band.Cols}x{band.Rows} at {band.Cell} m ({new FileInfo(bandPath).Length / 1048576.0:0.0} MB, {tBand - tCore} ms), written in {sw.ElapsedMilliseconds - tBand} ms -> {outDir}"));
        return 0;
    }

    private static bool IsSparse(TerrainWorld world) => world.Insets.Count > 0 && !world.Insets[0].Whole;

    /// <summary>The apron's cell; a terrain with insets: its outer's (⭐ CE-5094 — the band's cell must divide the outer's, so the outer's collar is on both lattices).</summary>
    public static float DefaultBandCell(TerrainWorld world) => IsSparse(world) && world.Outer is { } o ? o.Grid.CellSize : TerrainWorldMesh.ApronCoarseCell;

    /// <summary>⭐ CE-5094 — a terrain with insets: one store per inset, outer, band, and ground.json schemaVersion 2 (GroundExport.Parts).</summary>
    private static int WriteParts(string folder, string name, TerrainWorld world, string outDir, float bandCell, float extent)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        System.Collections.Generic.IReadOnlyList<GroundExport.SparsePart> parts;
        try { parts = GroundExport.Parts(world, bandCell, extent); }
        catch (InvalidOperationException e) { throw new ExportException(e.Message); }
        Directory.CreateDirectory(outDir);
        foreach (var p in parts)
        {
            using var fs = File.Create(Path.Combine(outDir, p.File));
            p.Write(fs);
        }
        File.WriteAllText(Path.Combine(outDir, "ground.json"), GroundExport.PartsManifest(world, parts, CommitOf(folder)));
        foreach (var p in parts)
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: {p.Kind} {p.Name} {p.Cols}x{p.Rows} at {p.Cell} m, origin ({p.Origin.X}, {p.Origin.Y})"));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: {parts.Count} parts written in {sw.ElapsedMilliseconds} ms -> {outDir}"));
        return 0;
    }

    /// <summary>The HROT commit for the manifest: the HROT_COMMIT environment variable, else the HEAD of the git checkout above the terrain folder or this tool (read from .git/HEAD and its ref: no git process), else "unknown".</summary>
    internal static string CommitOf(string folder)
    {
        if (Environment.GetEnvironmentVariable("HROT_COMMIT") is { Length: > 0 } env) return env;
        foreach (string start in new[] { folder, AppContext.BaseDirectory })
            for (var dir = new DirectoryInfo(start); dir is not null; dir = dir.Parent)
            {
                string head = Path.Combine(dir.FullName, ".git", "HEAD");
                if (!File.Exists(head)) continue;
                string text = File.ReadAllText(head).Trim();
                if (!text.StartsWith("ref: ", StringComparison.Ordinal)) return text;
                string refName = text[5..], refFile = Path.Combine(dir.FullName, ".git", refName);
                if (File.Exists(refFile)) return File.ReadAllText(refFile).Trim();
                string packed = Path.Combine(dir.FullName, ".git", "packed-refs");
                if (File.Exists(packed))
                    foreach (string line in File.ReadLines(packed))
                        if (line.EndsWith(" " + refName, StringComparison.Ordinal)) return line.Split(' ')[0];
                return "unknown";
            }
        return "unknown";
    }
}
