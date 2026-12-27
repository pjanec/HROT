using Fdp.Toolkit.Terrain;

/// <summary>CE-11121 — every output for one terrain into one folder: <c>panels.json</c>, <c>parts.json</c> (CE-13041), <c>surfaces.geojson</c> (CE-5506), <c>roads/</c> (skipped, with a note, when the terrain has no SUMO net), <c>ground/</c>. The terrain is loaded once.</summary>
internal static class AllVerb
{
    public static int Run(string[] args)
    {
        if (args.Length != 3) throw new ExportException("usage: hrot-ig-export all <terrain folder> <out folder>");
        var (folder, _, definition, name, world) = Loaded.Open(args[1]);
        string outDir = Path.GetFullPath(args[2]);
        Directory.CreateDirectory(outDir);
        PanelsVerb.Write(world, name, Path.Combine(outDir, "panels.json"));
        PartsVerb.Write(world, name, Path.Combine(outDir, "parts.json"));   // CE-13041 — before the net is placed: the parts are the terrain's own
        SurfacesVerb.Write(folder, world, name, Path.Combine(outDir, "surfaces.geojson"));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var cache = Loaded.PrepareNet(definition, folder, name, world);   // after the panels: the panels are the base world, as the retired tool wrote them
        if (cache is null) Console.WriteLine($"{name}: no SUMO net - no road tiles");
        else RoadsVerb.Write(cache, name, world, Path.Combine(outDir, "roads"), 500, 0.08, sw.ElapsedMilliseconds);
        return GroundVerb.Write(folder, name, world, Path.Combine(outDir, "ground"), 1f, GroundVerb.DefaultBandCell(world), TerrainWorldMesh.ApronDefaultExtent);
    }
}
