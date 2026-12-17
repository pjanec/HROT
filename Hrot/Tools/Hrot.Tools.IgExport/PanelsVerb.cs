using Fdp.Toolkit.Terrain;

/// <summary>CE-11052 — a terrain's wall panels and openings, in the order HROT's damage records index them (BuildingPanelDump over TerrainFolderWorld.ReadWorld). Moved from hrot-building-panels; the file is byte-identical.</summary>
internal static class PanelsVerb
{
    public static int Run(string[] args)
    {
        if (args.Length != 3) throw new ExportException("usage: hrot-ig-export panels <terrain folder> <out.json>");
        var (folder, _, _, name, world) = Loaded.Open(args[1]);
        return Write(world, name, Path.GetFullPath(args[2]));
    }

    public static int Write(TerrainWorld world, string name, string outPath)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        string? dir = Path.GetDirectoryName(outPath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        using (var fs = File.Create(outPath)) BuildingPanelDump.Write(world, fs);
        int groups = WallGroups.Count(world);
        Console.WriteLine($"{name}: {world.Buildings.Count} buildings, {groups - world.Buildings.Count} wall lines, {world.Panels.Count} panels; written in {sw.ElapsedMilliseconds} ms -> {outPath}");
        return 0;
    }
}
