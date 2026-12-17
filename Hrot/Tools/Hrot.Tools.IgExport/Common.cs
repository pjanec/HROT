using System.Globalization;
using Fdp.Toolkit.Terrain;
using Hrot.Traffic;

/// <summary>A verb's usage or input error: the message goes to stderr, the exit code is 1.</summary>
internal sealed class ExportException(string message) : Exception(message);

/// <summary>The one folder -> world step every verb starts from.</summary>
internal static class Loaded
{
    /// <summary>The terrain of <paramref name="folder"/> as a node's load reads it: <see cref="TerrainFolderWorld.ReadDefinition"/> + <see cref="TerrainFolderWorld.ReadWorld"/> (TerrainResidency.Prepare's step). The base terrain only: a scenario's overlay is not merged.</summary>
    public static (string Folder, string Defpath, TerrainDefinition Definition, string Name, TerrainWorld World) Open(string folderArg)
    {
        string folder = Path.GetFullPath(folderArg);
        string defPath = Path.Combine(folder, "terrain.json");
        if (!File.Exists(defPath)) throw new ExportException($"{folder}: no terrain.json");
        var definition = TerrainFolderWorld.ReadDefinition(defPath);
        string name = definition.Name ?? Path.GetFileName(folder);
        var world = TerrainFolderWorld.ReadWorld(defPath, definition, name) ?? throw new ExportException($"{folder}: the terrain declares no world");
        return (folder, defPath, definition, name, world);
    }

    /// <summary>
    /// The step a node runs after the folder -> world one: <c>SumoNetTerrainLoader.Prepare</c> (places the SUMO net, builds the road scene and ATTACHES the SUMO field's ground beyond the terrain to <paramref name="world"/>:
    /// <c>TerrainWorld.Beyond</c>). The roads need its scene, and the ground's band must be the one a node draws and stands units on, so both verbs call it - once per world (the attach happens once). Null: the terrain declares no SUMO net.
    /// </summary>
    public static TrafficNetCache? PrepareNet(TerrainDefinition definition, string folder, string name, TerrainWorld world)
        => new SumoNetTerrainLoader().Prepare(definition, folder, name, world, null) as TrafficNetCache;

    /// <summary>The value of option <paramref name="name"/> from <paramref name="args"/>[<paramref name="from"/>..] (invariant), or <paramref name="fallback"/>.</summary>
    public static double Option(string[] args, int from, string name, double fallback)
    {
        for (int i = from; i < args.Length; i++)
            if (args[i] == name)
                return i + 1 < args.Length && double.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0 ? v : throw new ExportException($"{name} needs a positive number");
        return fallback;
    }
}
