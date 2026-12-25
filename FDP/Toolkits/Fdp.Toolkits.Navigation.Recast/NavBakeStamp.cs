using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Fdp.Core;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;

#nullable enable

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-5120</c> (docs/DESIGN_Terrain_Import_UTM.md §14) — the STAMP of a navmesh bake: one key over everything the bake reads from the folder world it was
/// baked from, and the tile keys that bake produced. A load whose key is equal takes its tiles by those keys, with no gather and no hash (the same reuse an
/// obstacle rebake uses for untouched tiles); any difference means the ordinary bake.
/// <para>The key: the terrain folder's content hash, the recipe folders' files, the bake settings and switches, <see cref="RecastNavmeshBaker.BakeFormat"/> and
/// the module version ids of the assemblies that make geometry (deterministic builds: the same sources give the same ids). ⛔ No hand-kept input revision.</para>
/// </summary>
public sealed class NavBakeStamp
{
    /// <summary>The stamp's file name inside a terrain's <c>navtiles/</c>; the machine cache keeps its own under <c>stamps/</c>.</summary>
    public const string FileName = "bake.stamp";

    private const int Magic = 0x504D5348, Version = 1;   // "HSMP"

    public string Key { get; }

    /// <summary>The fine and water layers' tile keys, as a bake leaves them (empty layers included).</summary>
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> Keys { get; }

    /// <summary>The outer mesh's tile keys (empty when the terrain has no outer ground).</summary>
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> OuterKeys { get; }

    public NavBakeStamp(string key, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> keys,
        IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> outerKeys)
    {
        Key = key; Keys = keys; OuterKeys = outerKeys;
    }

    /// <summary>
    /// The key of <paramref name="world"/> baked by <paramref name="factory"/>, or null when the world is not the folder's own
    /// (<see cref="TerrainWorld.BakeSource"/>: a merged overlay, an obstacle or damage world) or it cannot be told.
    /// </summary>
    public static string? KeyFor(RecastNavmeshFactory factory, TerrainWorld world)
    {
        if (world.BakeSource is not { } definition || !File.Exists(definition)) return null;
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Text(string s) { sha.AppendData(Encoding.UTF8.GetBytes(s)); sha.AppendData(new byte[] { 0 }); }

        Text(TerrainContentHash.OfTerrain(definition));
        Fdp.Core.LoadProgress.Report();
        // the recipe folders beside and above the terrain: building templates and terrain recipes shape the geometry and are not in the folder's hash
        string folder = Path.GetDirectoryName(Path.GetFullPath(definition))!;
        var roots = new List<string?> { TerrainAssets.RecipesSibling(folder) };
        if (ContentLayout.TryFindSourceTree() is { } tree) roots.Add(ContentLayout.BuildingAssets(tree));
        try { roots.Add(TerrainAssets.DefaultSharedBuildingsRoot); } catch (Exception) { }
        roots.AddRange(TerrainRecipe.RootsFor(folder));
        foreach (var root in roots)
        {
            if (root == null || !Directory.Exists(root)) { Text("-"); continue; }
            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var file in files)
            {
                Text(Path.GetRelativePath(root, file).Replace('\\', '/'));
                sha.AppendData(SHA256.HashData(File.ReadAllBytes(file)));
            }
        }
        Fdp.Core.LoadProgress.Report();
        sha.AppendData(factory.Settings.Encode());
        sha.AppendData(factory.OuterSettings.Encode());
        Text(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"{(int)factory.Layers} {factory.TileMetres:R} {factory.NavalDraughtM:R} {factory.ShipDraughtM:R} {factory.BandWater} {factory.VehicleWater} {factory.ShoreLinkBake} {factory.CrossingLinkBake} {RecastNavmeshBaker.BakeFormat} {Version}"));
        foreach (var assembly in new[] { typeof(EntityRepository).Assembly, typeof(TerrainWorld).Assembly, typeof(NavBakeStamp).Assembly, typeof(DotRecast.Recast.RcConfig).Assembly })
            Text(assembly.ManifestModule.ModuleVersionId.ToString("N"));
        return Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>The stamp of key <paramref name="key"/> in one of <paramref name="seedFolders"/> (a terrain's <c>navtiles/</c>) or in the machine cache.</summary>
    public static NavBakeStamp? Find(string key, IReadOnlyList<string>? seedFolders, string? cacheFolder)
    {
        if (seedFolders != null)
            foreach (var folder in seedFolders)
                if (Read(Path.Combine(folder, FileName)) is { } s && s.Key == key) return s;
        return cacheFolder == null ? null : Read(MachinePath(cacheFolder, key)) is { } own && own.Key == key ? own : null;
    }

    public static string MachinePath(string cacheFolder, string key) => Path.Combine(cacheFolder, "stamps", key + ".stamp");

    public static NavBakeStamp? Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(path), writable: false));
            if (r.ReadInt32() != Magic || r.ReadInt32() != Version) return null;
            string key = r.ReadString();
            var keys = ReadKeys(r);
            return new NavBakeStamp(key, keys, ReadKeys(r));
        }
        catch (Exception) { return null; }   // a torn or foreign file is no stamp: the ordinary bake
    }

    /// <summary>Writes through a temp file and a rename; a stamp that cannot be written only means a slower next load.</summary>
    public void Write(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var w = new BinaryWriter(File.Create(temp)))
            {
                w.Write(Magic); w.Write(Version); w.Write(Key);
                WriteKeys(w, Keys); WriteKeys(w, OuterKeys);
            }
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception e) { Fdp.Core.Logging.FdpLog<NavBakeStamp>.Warn($"[Navmesh] the bake stamp '{path}' was not written ({e.Message})."); }
    }

    private static Dictionary<(NavLayerMask, int, int), NavTileKey> ReadKeys(BinaryReader r)
    {
        int n = r.ReadInt32();
        var keys = new Dictionary<(NavLayerMask, int, int), NavTileKey>(n);
        for (int i = 0; i < n; i++)
        {
            var layer = (NavLayerMask)r.ReadInt32();
            int x = r.ReadInt32(), z = r.ReadInt32();
            keys[(layer, x, z)] = new NavTileKey(layer, x, z, r.ReadString());
        }
        return keys;
    }

    private static void WriteKeys(BinaryWriter w, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> keys)
    {
        w.Write(keys.Count);
        foreach (var k in keys.Values.OrderBy(k => (int)k.Layer).ThenBy(k => k.TileX).ThenBy(k => k.TileZ))
        {
            w.Write((int)k.Layer); w.Write(k.TileX); w.Write(k.TileZ); w.Write(k.Hash);
        }
    }
}
