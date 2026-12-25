using System;
using System.Collections.Generic;
using System.IO;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

#nullable enable

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-5120</c> (docs/DESIGN_Terrain_Import_UTM.md §14) — the EXPENSIVE products of a bake, saved beside its stamp: the shore band, the band's and the
/// vehicle layer's water volumes, the open-water grid and the outer cells' cut mask (📐 40 km sparse: ~20 s, 115 s, 115 s, 58 s to compute). A stamped load primes their caches, so the
/// first hull carve, obstacle rebake and vehicle step compute none of them. Keyed by the stamp's key: anything else is ignored.
/// </summary>
public static class NavBakeInputs
{
    public const string FileName = "bake.inputs";
    private const int Magic = 0x504E4948, Version = 2;   // "HINP"

    public static string MachinePath(string cacheFolder, string key) => Path.Combine(cacheFolder, "stamps", key + ".inputs");

    public static void Write(string path, string key, TerrainWorld world, RecastNavmeshFactory factory)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            using (var w = new BinaryWriter(new BufferedStream(File.Create(temp), 1 << 20)))
            {
                w.Write(Magic); w.Write(Version); w.Write(key);
                bool water = TerrainWater.Of(world).Any;
                bool band = water && factory.BandWater;
                w.Write(band);
                if (band)
                {
                    ShoreBand.Of(world).Write(w);
                    WriteVolumes(w, (factory.Layers & NavLayerMask.Infantry) != 0 ? BandWater.Volumes(world) : Array.Empty<NavDoorways.Volume>());
                    WriteVolumes(w, factory.VehicleWater && (factory.Layers & NavLayerMask.Vehicle) != 0 ? Recast.VehicleWater.Volumes(world) : Array.Empty<NavDoorways.Volume>());
                }
                w.Write(water);
                if (water) TerrainWaterGrid.Of(world).Write(w);
                w.Write(world.Outer != null);
                if (world.Outer != null)
                {
                    var cut = TerrainWorldMesh.OuterCutMask(world);
                    w.Write(cut.Length);
                    foreach (bool b in cut) w.Write(b);
                }
            }
            File.Move(temp, path, overwrite: true);
        }
        catch (IOException e) { Fdp.Core.Logging.FdpLog<NavBakeStamp>.Warn($"[Navmesh] the bake inputs '{path}' were not written ({e.Message})."); }
    }

    /// <summary>Primes the caches from the inputs saved for <paramref name="key"/> (the terrain's <c>navtiles/</c> first, then the machine's). False = none.</summary>
    public static bool Prime(string key, TerrainWorld world, IReadOnlyList<string>? seedFolders, string? cacheFolder)
    {
        if (seedFolders != null)
            foreach (var folder in seedFolders)
                if (TryPrime(Path.Combine(folder, FileName), key, world)) return true;
        return cacheFolder != null && TryPrime(MachinePath(cacheFolder, key), key, world);
    }

    private static bool TryPrime(string path, string key, TerrainWorld world)
    {
        try
        {
            if (!File.Exists(path)) return false;
            using var r = new BinaryReader(new BufferedStream(File.OpenRead(path), 1 << 20));
            if (r.ReadInt32() != Magic || r.ReadInt32() != Version || r.ReadString() != key) return false;
            Fdp.Core.LoadProgress.Report();
            if (r.ReadBoolean())
            {
                ShoreBand.Prime(world, r);
                BandWater.Prime(world, ReadVolumes(r));
                Recast.VehicleWater.Prime(world, ReadVolumes(r));
            }
            Fdp.Core.LoadProgress.Report();
            if (r.ReadBoolean()) TerrainWaterGrid.Prime(world, WaterGrid.Read(r));
            if (r.ReadBoolean())
            {
                var cut = new bool[r.ReadInt32()];
                for (int i = 0; i < cut.Length; i++) cut[i] = r.ReadBoolean();
                TerrainWorldMesh.PrimeOuterCuts(world, cut);
            }
            Fdp.Core.LoadProgress.Report();
            return true;
        }
        catch (Exception e) when (e is IOException or EndOfStreamException) { return false; }   // torn: compute as before
    }

    private static void WriteVolumes(BinaryWriter w, IReadOnlyList<NavDoorways.Volume> volumes)
    {
        w.Write(volumes.Count);
        foreach (var v in volumes)
        {
            w.Write(v.Door); w.Write(v.Verts.Length);
            foreach (var f in v.Verts) w.Write(f);
            w.Write(v.MinY); w.Write(v.MaxY); w.Write(v.Area); w.Write((int)v.Layers);
        }
    }

    private static IReadOnlyList<NavDoorways.Volume> ReadVolumes(BinaryReader r)
    {
        int n = r.ReadInt32();
        var list = new List<NavDoorways.Volume>(n);
        for (int i = 0; i < n; i++)
        {
            int door = r.ReadInt32();
            var verts = new float[r.ReadInt32()];
            for (int k = 0; k < verts.Length; k++) verts[k] = r.ReadSingle();
            float minY = r.ReadSingle(), maxY = r.ReadSingle();
            list.Add(new NavDoorways.Volume(door, verts, minY, maxY) { Area = r.ReadInt32(), Layers = (NavLayerMask)r.ReadInt32() });
        }
        return list;
    }
}
