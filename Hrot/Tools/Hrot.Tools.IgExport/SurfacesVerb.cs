using System.Globalization;
using Fdp.Toolkit.Terrain;

/// <summary>CE-5506 — the loaded world's surfaces (water, forest, sand, paved — the expanded runway) as <c>surfaces.geojson</c>. The rule is <see cref="SurfaceExport"/> (Fdp.Toolkits).</summary>
internal static class SurfacesVerb
{
    public static int Run(string[] args)
    {
        if (args.Length != 3) throw new ExportException("usage: hrot-ig-export surfaces <terrain folder> <out.geojson>");
        var (folder, _, _, name, world) = Loaded.Open(args[1]);
        Write(folder, world, name, Path.GetFullPath(args[2]));
        return 0;
    }

    public static void Write(string folder, TerrainWorld world, string name, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var fs = File.Create(path)) SurfaceExport.Write(fs, world, GroundVerb.CommitOf(folder));
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"{name}: {world.Surfaces.Count} surfaces -> {path}"));
    }
}
