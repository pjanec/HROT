using System.Globalization;
using System.Text.Json;
using Fdp.Toolkit.Terrain;

/// <summary>
/// ⭐ CE-13041 (DRAFT_Unreal_Image_Generator U-30) — a terrain's DERIVED parts for an offline image-generator level: the trench boards, a dugout's thin roof, an anti-drone net …
/// exactly the list a live image generator receives on <c>DPS_TerrainPart</c> (<see cref="ScenarioTerrain.PartsOf"/>: the gateway's source, CE-11128), so the offline level and the
/// live view draw the SAME parts. Nothing is re-derived here: a base terrain's features are expanded by its load (<see cref="TerrainFolderWorld.ReadWorld"/> → <c>BaseFeatures.Expand</c>).
/// <para><c>parts.json</c> = <c>{ "terrain", "parts": [{ "label", "kind", "material", "points": [[x, y, z]…], "groundRelative", "height", "thickness", "baseZ", "structure" }] }</c>,
/// terrain-local metres; a slab's corner Z is absolute unless <c>groundRelative</c>; a building / prism stands from <c>baseZ</c> up <c>height</c>.</para>
/// </summary>
internal static class PartsVerb
{
    public static int Run(string[] args)
    {
        if (args.Length != 3) throw new ExportException("usage: hrot-ig-export parts <terrain folder> <out.json>");
        var (_, _, _, name, world) = Loaded.Open(args[1]);
        Write(world, name, Path.GetFullPath(args[2]));
        return 0;
    }

    public static void Write(TerrainWorld world, string name, string path)
    {
        var parts = ScenarioTerrain.PartsOf(world);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using (var fs = File.Create(path))
        using (var w = new Utf8JsonWriter(fs, new JsonWriterOptions { Indented = false }))
        {
            w.WriteStartObject();
            w.WriteString("terrain", name);
            w.WriteStartArray("parts");
            foreach (var p in parts)
            {
                w.WriteStartObject();
                w.WriteString("label", p.Label);
                w.WriteString("kind", p.Kind.ToString());
                w.WriteString("material", p.Material);
                w.WriteStartArray("points");
                foreach (var v in p.Points) { w.WriteStartArray(); w.WriteNumberValue(Math.Round(v.X, 3)); w.WriteNumberValue(Math.Round(v.Y, 3)); w.WriteNumberValue(Math.Round(v.Z, 3)); w.WriteEndArray(); }
                w.WriteEndArray();
                w.WriteBoolean("groundRelative", p.GroundRelative);
                w.WriteNumber("height", Math.Round(p.Height, 3));
                w.WriteNumber("thickness", Math.Round(p.Thickness, 3));
                w.WriteNumber("baseZ", Math.Round(p.BaseZ, 3));
                w.WriteString("structure", p.Structure);
                w.WriteEndObject();
            }
            w.WriteEndArray();
            w.WriteEndObject();
        }
        var byMaterial = parts.GroupBy(p => p.Material.Length > 0 ? p.Material : p.Kind.ToString()).OrderBy(g => g.Key, StringComparer.Ordinal)
                              .Select(g => string.Create(CultureInfo.InvariantCulture, $"{g.Key} {g.Count()}"));
        Console.WriteLine($"{name}: {parts.Count} derived parts ({string.Join(", ", byMaterial)}) -> {path}");
    }
}
