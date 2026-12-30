using Xunit;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Import.Tests;

/// <summary>
/// ⭐ CE-4393 — the navmesh baked at import (docs/DESIGN_Terrain_Import_UTM.md §12.1): the importer bakes the written terrain into its
/// <c>navtiles/</c> through the same folder → world step and baker a node's load uses, and a load reads them as a read-only seed. Real
/// importer, real baker, real tile cache; only the per-machine cache folder is a temp folder.
/// </summary>
public sealed class NavmeshPrefillTests : IDisposable
{
    private readonly Env _env = new();
    public void Dispose() => _env.Dispose();

    private static MiniSet Town(double shift = 0)
    {
        var mini = new MiniSet();
        mini.Buildings.Add(MiniSet.Rect("a", -40 + shift, -30, -20 + shift, -14, storeys: 2));
        mini.Buildings.Add(MiniSet.Rect("b", 20, 10, 36, 24));
        return mini;
    }

    private TerrainImporter Importer(bool prefill = true) => new(_env.Terrains, _env.Scenarios) { NavmeshPrefill = prefill ? new NavmeshPrefill() : null };

    /// <summary>A node's load: the one folder → world step, then the factory over a fresh per-machine cache.</summary>
    private (RecastNavmeshFactory Factory, DotRecastNavmeshProvider Provider) Load(string folder, string ownCache)
    {
        string def = Path.Combine(folder, "terrain.json");
        var world = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), Path.GetFileName(folder))!;
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache(ownCache) };
        var provider = Assert.IsType<DotRecastNavmeshProvider>(factory.Build(world));
        return (factory, provider);
    }

    private static Dictionary<string, DateTime> Files(string dir)
        => Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.GetLastWriteTimeUtc);

    /// <summary>✅ Red-proof (run): the baker not consulting the seed ⇒ every tile bakes on the first load ⇒ red.</summary>
    [Fact]
    public async Task APrefilledTerrains_FirstLoad_BakesNoTile_ReadsTheSeedWithoutTouchingIt_AndCopiesNothing()
    {
        string set = Town().Write(Path.Combine(_env.Root, "set"));
        var importer = Importer();
        string folder = await importer.ImportAsync(set, "town", false, null, default);
        var rep = importer.LastReport!;
        string navtiles = Path.Combine(folder, NavTileCache.TerrainFolderName);
        Assert.True(Directory.Exists(navtiles));
        Assert.True(rep.NavmeshTiles > 0);
        Assert.Equal(rep.NavmeshTiles, rep.NavmeshBaked);                       // a fresh folder: every tile baked once, at import
        Assert.True(rep.NavmeshFiles > 0 && rep.NavmeshBytes > 0);
        Assert.True(rep.StageSeconds.ContainsKey("navmesh"));
        // ⭐ CE-3428 (UTM §12.4) — the folder is PACKED: no loose tile, one .navpack per layer per 32 × 32 tiles — far fewer files than tiles.
        //   🔴 Red-proof: drop TileCache.Seal() from RecastNavmeshFactory.Build ⇒ loose .navtile files, one per tile.
        Assert.Empty(Directory.EnumerateFiles(navtiles, "*.navtile", SearchOption.AllDirectories));
        int packs = Directory.EnumerateFiles(navtiles, "*" + NavTilePack.Extension, SearchOption.AllDirectories).Count();
        Assert.True(packs > 0 && packs < rep.NavmeshTiles, $"{packs} packs for {rep.NavmeshTiles} tiles");
        Assert.Equal(packs, rep.NavmeshFiles);

        var before = Files(navtiles);
        Thread.Sleep(20);                                                       // a touched file would carry a later time
        string own = Path.Combine(_env.Root, "own-cache");
        var (factory, _) = Load(folder, own);

        Assert.Equal(0, factory.LastStats.Baked);                               // ⭐ the first load bakes nothing
        Assert.True(factory.LastStamped);                                       // ⭐ CE-5120 — by the importer's stamp
        Assert.Equal(rep.NavmeshTiles, factory.LastStats.FromCache + factory.LastStats.Reused);
        Assert.Equal(before, Files(navtiles));                                  // ⭐ the seed: not touched, nothing written, nothing pruned
        Assert.False(Directory.Exists(own) && Directory.EnumerateFiles(own, "*", SearchOption.AllDirectories).Any());   // never copied
    }

    /// <summary>
    /// ⭐ <c>CE-5502</c> — a terrain whose committed <c>preview.jpg</c> is already in the folder (a fresh checkout's first use): the first load still takes the
    /// importer's bake stamp. 🔴 Red-proof: carry the preview only after the swap ⇒ the load gathers and hashes every tile (not stamped).
    /// </summary>
    [Fact]
    public async Task CE5502_AFolderHoldingOnlyItsPreview_StillLoadsByTheImportersStamp()
    {
        string set = Town().Write(Path.Combine(_env.Root, "set"));
        string target = Path.Combine(_env.Terrains, "town");
        Directory.CreateDirectory(target);
        await File.WriteAllBytesAsync(Path.Combine(target, "preview.jpg"), new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 7 });

        string folder = await Importer().ImportAsync(set, "town", true, null, default);
        var (factory, _) = Load(folder, Path.Combine(_env.Root, "own-cache"));

        Assert.Equal(target, folder);
        Assert.True(File.Exists(Path.Combine(folder, "preview.jpg")));
        Assert.True(factory.LastStamped);
    }

    /// <summary>⭐ A stale <c>navtiles/</c> (another terrain's, or one baked before the geometry changed) is a MISS, never a wrong tile: the
    /// tiles the change reaches bake, the rest come from the seed, and the result's tile keys equal a bake with no seed at all.</summary>
    [Fact]
    public async Task AStaleSeed_IsAMissWhereTheGeometryChanged_NeverAWrongTile()
    {
        string folderA = await Importer().ImportAsync(Town().Write(Path.Combine(_env.Root, "setA")), "a", false, null, default);
        string folderB = await Importer(prefill: false).ImportAsync(Town(shift: 30).Write(Path.Combine(_env.Root, "setB")), "b", false, null, default);
        CopyTree(Path.Combine(folderA, NavTileCache.TerrainFolderName), Path.Combine(folderB, NavTileCache.TerrainFolderName));   // A's tiles under B

        var (seeded, seededProvider) = Load(folderB, Path.Combine(_env.Root, "own-1"));
        Assert.True(seeded.LastStats.Baked > 0, "the moved building's tiles must bake");
        Assert.True(seeded.LastStats.FromCache > 0, "the untouched tiles come from the seed");

        var withoutSeed = new RecastNavmeshFactory { TileCache = new NavTileCache(Path.Combine(_env.Root, "own-2")) };
        Directory.Delete(Path.Combine(folderB, NavTileCache.TerrainFolderName), recursive: true);
        string def = Path.Combine(folderB, "terrain.json");
        var fresh = Assert.IsType<DotRecastNavmeshProvider>(withoutSeed.Build(TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "b")!));
        Assert.Equal(0, withoutSeed.LastStats.FromCache);
        Assert.Equal(fresh.TileKeys.OrderBy(k => k.Key), seededProvider.TileKeys.OrderBy(k => k.Key));   // ⭐ the same tiles, tile for tile
    }

    /// <summary>
    /// ⭐ CE-3428 — a terrain prefilled BEFORE the packs (loose <c>.navtile</c> files, one folder per tile) still seeds a load: the seed reads packs first,
    /// then loose files. 🔴 Red-proof: drop the loose fallback (<c>?? ReadDisk(key)</c>) in <c>NavTileCache.ReadSeedOwn</c> ⇒ every tile bakes.
    /// </summary>
    [Fact]
    public async Task CE3428_ATerrainPrefilledLoose_BeforeThePacks_StillSeedsALoad()
    {
        string folder = await Importer(prefill: false).ImportAsync(Town().Write(Path.Combine(_env.Root, "set")), "loose", false, null, default);
        string def = Path.Combine(folder, "terrain.json");
        var world = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), "loose")!;
        // the OLD prefill: tiles written loose into navtiles/ (a per-machine-shaped cache — it never seals)
        var old = new RecastNavmeshFactory { TileCache = new NavTileCache(Path.Combine(folder, NavTileCache.TerrainFolderName)) };
        old.Build(world);
        Assert.NotEmpty(Directory.EnumerateFiles(Path.Combine(folder, NavTileCache.TerrainFolderName), "*.navtile", SearchOption.AllDirectories));
        Assert.Empty(Directory.EnumerateFiles(Path.Combine(folder, NavTileCache.TerrainFolderName), "*" + NavTilePack.Extension, SearchOption.AllDirectories));

        var (factory, _) = Load(folder, Path.Combine(_env.Root, "own-loose"));
        Assert.Equal(0, factory.LastStats.Baked);
        Assert.Equal(old.LastStats.Tiles, factory.LastStats.FromCache);
    }

    [Fact]
    public async Task AnImportWithoutAPrefill_WritesNoNavtiles()
    {
        string folder = await Importer(prefill: false).ImportAsync(Town().Write(Path.Combine(_env.Root, "set")), "t", false, null, default);
        Assert.False(Directory.Exists(Path.Combine(folder, NavTileCache.TerrainFolderName)));
        Assert.False(_env.Importer().LastReport?.StageSeconds.ContainsKey("navmesh") ?? false);
    }

    [Fact]
    public async Task ACancelDuringTheNavmeshBake_LeavesNoFolder()
    {
        string set = Town().Write(Path.Combine(_env.Root, "set"));
        using var cts = new CancellationTokenSource();
        var progress = new SyncProgress(p => { if (p.Stage == "navmesh") cts.Cancel(); });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Importer().ImportAsync(set, "c", false, progress, cts.Token));
        Assert.Empty(Directory.GetFileSystemEntries(_env.Terrains));
    }

    /// <summary>Every tile of every layer of a provider's meshes, as bytes — by layer and tile coordinates.</summary>
    private static SortedDictionary<string, string> Tiles(INavmeshProvider provider)
    {
        var all = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void Of(DotRecastNavmeshProvider? p, string domain)
        {
            if (p == null) return;
            var meshOf = typeof(DotRecastNavmeshProvider).GetMethod("MeshOf", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
            foreach (NavLayerMask layer in new[] { NavLayerMask.Infantry, NavLayerMask.Vehicle, NavLayerMask.Naval, NavLayerMask.Ship })
            {
                if (meshOf.Invoke(p, new object[] { layer }) is not DotRecast.Detour.DtNavMesh mesh) continue;
                for (int i = 0; i < mesh.GetMaxTiles(); i++)
                {
                    var data = mesh.GetTile(i)?.data;
                    if (data?.header == null) continue;
                    using var ms = new MemoryStream();
                    using (var w = new BinaryWriter(ms, System.Text.Encoding.UTF8, leaveOpen: true))
                        new DotRecast.Detour.Io.DtMeshDataWriter().Write(w, data, DotRecast.Core.RcByteOrder.LITTLE_ENDIAN, false);
                    all[$"{domain}/{layer}/{data.header.x}_{data.header.y}"] = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms.ToArray()));
                }
            }
        }
        if (provider is DomainNavmeshProvider d) { Of(d.Fine, "fine"); Of(d.Outer, "outer"); }
        else Of(provider as DotRecastNavmeshProvider, "fine");
        return all;
    }

    /// <summary>The bake's expensive products as a world answers them — band, band water, vehicle water, open-water grid.</summary>
    private static string Inputs(TerrainWorld world)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        ShoreBand.Of(world).Write(w);
        foreach (var list in new[] { BandWater.Volumes(world), VehicleWater.Volumes(world) })
        {
            w.Write(list.Count);
            foreach (var v in list) { foreach (var f in v.Verts) w.Write(f); w.Write(v.MinY); w.Write(v.MaxY); w.Write(v.Area); w.Write((int)v.Layers); w.Write(v.Door); }
        }
        TerrainWaterGrid.Of(world).Write(w);
        foreach (bool cut in TerrainWorldMesh.OuterCutMask(world)) w.Write(cut);
        w.Flush();
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms.ToArray()));
    }

    private static (RecastNavmeshFactory Factory, RecastNavmeshFactory.BuildResult Built, TerrainWorld World) Build(string folder, bool ignoreStamp = false)
    {
        string def = Path.Combine(folder, "terrain.json");
        var world = TerrainFolderWorld.ReadWorld(def, TerrainFolderWorld.ReadDefinition(def), Path.GetFileName(folder))!;
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache(null), IgnoreStamp = ignoreStamp };
        return (factory, factory.BuildWithKeys(world, null), world);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5120</c> (DESIGN_Terrain_Import_UTM §14) — a STAMPED load is the gathered load, tile for tile: the imported sparse sea (fine, boats' and outer
    /// layers) loads by the importer's stamp with the same tile keys and the same tile bytes; a changed world file is not stamped.
    /// 🔴 Red-proofs: the terrain's content left out of the stamp key ⇒ the changed world still loads stamped; a layer's keys dropped from the stamp ⇒ not stamped.
    /// </summary>
    [Fact]
    public async Task CE5120_AStampedLoad_IsTheGatheredLoad_TileForTile()
    {
        string committed = Path.Combine(Netconvert.RepoRoot()!, "assets", "terrain-input", "sparse-sea-mini");
        string folder = await Importer().ImportAsync(committed, "sea-mini", false, null, default);
        Assert.True(File.Exists(Path.Combine(folder, NavTileCache.TerrainFolderName, NavBakeStamp.FileName)), "the import writes the stamp");

        Assert.True(File.Exists(Path.Combine(folder, NavTileCache.TerrainFolderName, NavBakeInputs.FileName)), "and the bake inputs");
        var (fast, stamped, fastWorld) = Build(folder);
        Assert.True(fast.LastStamped, "the load takes the importer's stamp");
        var (slow, gathered, slowWorld) = Build(folder, ignoreStamp: true);
        Assert.True(BandWater.Volumes(fastWorld).Count > 0, "the fixture has band water");
        Assert.Equal(Inputs(slowWorld), Inputs(fastWorld));                     // ⭐ the saved inputs are the computed ones
        Assert.False(slow.LastStamped);
        Assert.Equal(0, slow.LastStats.Baked);
        Assert.Equal(gathered.Keys.OrderBy(k => k.Key).Select(k => k.Value), stamped.Keys.OrderBy(k => k.Key).Select(k => k.Value));
        var a = Tiles(stamped.Provider!); var b = Tiles(gathered.Provider!);
        Assert.Contains(a.Keys, k => k.StartsWith("outer/", StringComparison.Ordinal));
        Assert.Contains(a.Keys, k => k.Contains("/Ship/", StringComparison.Ordinal));
        Assert.Equal(b, a);
        var fastDomain = Assert.IsType<DomainNavmeshProvider>(stamped.Provider);
        var slowDomain = Assert.IsType<DomainNavmeshProvider>(gathered.Provider);
        Assert.Equal(slowDomain.Fine!.TileKeys!.OrderBy(k => k.Key), fastDomain.Fine!.TileKeys!.OrderBy(k => k.Key));

        string worldFile = Directory.GetFiles(folder, "*.world.geojson").Single();
        File.AppendAllText(worldFile, "\n");
        var (changed, _, _) = Build(folder);
        Assert.False(changed.LastStamped, "a changed terrain file is never stamped");
    }

    private static void CopyTree(string from, string to)
    {
        foreach (var f in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            string dst = Path.Combine(to, Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(f, dst);
        }
    }
}
