using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DotRecast.Detour;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Orchestration;
using Fdp.Toolkit.Terrain;
using Xunit;

namespace Fdp.Toolkit.Navigation.Recast.Tests;

/// <summary>
/// ⭐ <c>CE-4366</c> (L-4, docs/DESIGN_Scale_Rig.md §5) — the bake from the terrain's TILE source (no whole soup) is the bake from the whole
/// soup: every tile's inputs are the same (its cache key — a bake into a cache, then the other bake from it, bakes nothing) and every tile's
/// baked data is the same, byte for byte, on the shipped terrains (buildings, doors, heights, bridges, water, woods).
/// </summary>
public class TileSourceEqualityTests
{
    private static TerrainWorld Load(string name)
    {
        var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), name);
        var world = Directory.GetFiles(folder, "*.world.geojson").Single();
        return TerrainWorldParser.Parse(File.ReadAllText(world), name, TerrainAssets.ForFolder(folder));
    }

    private static Dictionary<NavLayerMask, DtNavMesh> WholeSoup(TerrainWorld w, NavTileCache? cache, out RecastNavmeshBaker.BakeStats stats)
    {
        Assert.True(new TerrainWorldGeometrySource(w).TryGetTriangles(out var v, out var i));
        var baker = new RecastNavmeshBaker { Cache = cache };
        var m = baker.Bake(v, i, NavLayerMask.Infantry | NavLayerMask.Vehicle, NavDoorways.For(w), RecastNavmeshFactory.FineAreas(w));
        stats = baker.LastStats;
        return m;
    }

    private static Dictionary<NavLayerMask, DtNavMesh> PerTile(TerrainWorld w, NavTileCache? cache, out RecastNavmeshBaker.BakeStats stats)
    {
        var baker = new RecastNavmeshBaker { Cache = cache };
        var m = baker.Bake(new TerrainTileTriangles(w), NavLayerMask.Infantry | NavLayerMask.Vehicle, NavDoorways.For(w), RecastNavmeshFactory.FineAreas(w));
        stats = baker.LastStats;
        return m;
    }

    [Theory]
    [InlineData("demo-city")]
    [InlineData("test-town")]
    [InlineData("bt-range")]
    [InlineData("highway-rest")]
    [InlineData("basic-desert")]
    public void CE4366_ThePerTileBake_IsTheWholeSoupBake(string terrain)
    {
        var w = Load(terrain);

        // ① the same inputs: the whole-soup bake fills a cache, the per-tile bake then finds every tile in it
        var dir = Path.Combine(Path.GetTempPath(), "ce4366-" + Guid.NewGuid().ToString("N"));
        try
        {
            WholeSoup(w, new NavTileCache(dir), out var a);
            PerTile(w, new NavTileCache(dir), out var b);
            Assert.Equal(a.Tiles, b.Tiles);
            Assert.Equal(a.FineTiles, b.FineTiles);
            Assert.Equal(0, b.Baked);
            Assert.Equal(b.Tiles, b.FromCache);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

        // ② the same output: both bakes fresh (no cache), tile by tile
        var whole = WholeSoup(w, null, out _);
        var tiled = PerTile(w, null, out _);
        Assert.Equal(whole.Keys.OrderBy(k => k), tiled.Keys.OrderBy(k => k));
        foreach (var layer in whole.Keys)
        {
            var x = Tiles(whole[layer]); var y = Tiles(tiled[layer]);
            Assert.Equal(x.Keys.OrderBy(k => k), y.Keys.OrderBy(k => k));
            foreach (var (k, a) in x)
            {
                var b = y[k];
                Assert.Equal(a.header.polyCount, b.header.polyCount);
                Assert.Equal(a.verts, b.verts);
                Assert.Equal(a.detailVerts, b.detailVerts);
                Assert.Equal(a.polys.Select(p => (p.GetArea(), string.Join(",", p.verts))), b.polys.Select(p => (p.GetArea(), string.Join(",", p.verts))));
            }
        }
    }

    private static Dictionary<(int, int), DtMeshData> Tiles(DtNavMesh mesh)
    {
        var d = new Dictionary<(int, int), DtMeshData>();
        for (int i = 0; i < mesh.GetMaxTiles(); i++)
        {
            var t = mesh.GetTile(i);
            if (t?.data?.header != null) d[(t.data.header.x, t.data.header.y)] = t.data;
        }
        return d;
    }

    /// <summary>A 240 × 240 m inset of 1 m cells at (<paramref name="x0"/>, 0), flat at 5 m.</summary>
    private static TerrainInset FlatInset(string name, float x0)
    {
        int n = 241;
        return new TerrainInset { Name = name, Min = new System.Numerics.Vector2(x0, 0f), Max = new System.Numerics.Vector2(x0 + 240f, 240f),
                                  Height = new TerrainHeightGrid(new System.Numerics.Vector2(x0, 0f), 1f, n, n, Enumerable.Repeat(5f, n * n).ToArray()) };
    }

    /// <summary>
    /// ⭐⭐ CE-5094 (sparse terrain B3 ②, design §17 gate: "the fine bake visits only the tiles of each inset ⊕ ring") — two insets 4 km apart on an outer: the bake
    /// visits only the tiles that meet an inset ⊕ ring (≈ 2 × 12² of 24 m, not the 4 km window's ≈ 1 800), and each inset's tiles hold a walkable mesh while the
    /// outer between them holds none. A one-grid terrain visits its whole window, as before. 🔴 Red-proof: the baker ignoring the regions ⇒ it visits the window.
    /// </summary>
    [Fact]
    public void CE5094_TwoInsets4kmApart_TheFineBakeVisitsOnlyTheirTiles()
    {
        var w = new TerrainWorld { Name = "two-far", BoundsMin = new System.Numerics.Vector2(-500f, -500f), BoundsMax = new System.Numerics.Vector2(5000f, 740f),
                                   Insets = new[] { FlatInset("village", 0f), FlatInset("farm", 4000f) } };
        int cols = 276, rows = 63;
        w.AttachOuter(new OuterGround(new TerrainHeightGrid(new System.Numerics.Vector2(-500f, -500f), 20f, cols, rows, Enumerable.Repeat(5f, cols * rows).ToArray())));
        var baker = new RecastNavmeshBaker();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var meshes = baker.Bake(new TerrainTileTriangles(w), NavLayerMask.Infantry, null, null);
        sw.Stop();
        var stats = baker.LastStats;
        float ring = TerrainWorldMesh.InsetRingMetres(w);
        int perInset = (int)Math.Pow(Math.Ceiling((240f + 2f * ring) / baker.TileMetres) + 2, 2);
        Assert.InRange(stats.Visited, 2 * 11 * 11, 2 * perInset);
        Assert.True(meshes.TryGetValue(NavLayerMask.Infantry, out var mesh));
        int village = 0, farm = 0, between = 0;
        for (int i = 0; i < mesh.GetMaxTiles(); i++)
        {
            var tile = mesh.GetTile(i);
            if (tile?.data?.header == null || tile.data.header.polyCount == 0) continue;
            float x = tile.data.header.bmin.X;
            if (x < 400f) village++; else if (x > 3600f) farm++; else between++;
        }
        Assert.True(village > 50 && farm > 50, $"village {village}, farm {farm} tiles");
        Assert.Equal(0, between);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5130</c> follow-up — the LARGE-LAND concept, built in memory (≤ 5 s with its bake): a 10 km outer on 50 m posts, two 240 m town insets 8 km
    /// apart and a ridge too steep to drive between them. A vehicle's plan leaves one town, goes round the ridge on the coarse outer mesh and ends in the other,
    /// whole and no more than 1.5 × the straight line. The production planner (the navmesh provider a unit's solver asks).
    /// 🔴 Red-proof: the ridge flattened ⇒ the plan crosses x = 4000 inside it.
    /// </summary>
    [Fact]
    public void CE5130_Concept_ALargeLand_AVehicleDrivesFromTownToTown_OverTheCoarseMesh_RoundTheRidge()
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var w = new TerrainWorld { Name = "concept-land", BoundsMin = new System.Numerics.Vector2(-1000f, -5000f), BoundsMax = new System.Numerics.Vector2(9000f, 5000f),
                                   Insets = new[] { FlatInset("east town", -120f), FlatInset("west town", 7880f) } };
        const int n = 201;
        var z = new float[n * n];
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                float x = -1000f + c * 50f, y = -5000f + r * 50f;
                // the ridge: x 3900 … 4100, |y| ≤ 2000, 300 m high (slopes well past a vehicle's limit)
                z[r * n + c] = MathF.Abs(x - 4000f) <= 100f && MathF.Abs(y) <= 2000f ? 305f : 5f;
            }
        w.AttachOuter(new OuterGround(new TerrainHeightGrid(new System.Numerics.Vector2(-1000f, -5000f), 50f, n, n, z)));
        var nav = new RecastNavmeshFactory { TileCache = null, Layers = NavLayerMask.Vehicle, NavalDraughtM = 0f, ShipDraughtM = 0f, BandWater = false }.Build(w)!;

        var from = new System.Numerics.Vector3(0f, 120f, 5f);
        var to = new System.Numerics.Vector3(8000f, 120f, 5f);
        var buf = new NavWaypoint[512];
        int count = nav.PlanPath(from, to, buf, (uint)NavLayerMask.Vehicle);
        clock.Stop();

        Assert.True(count > 2, "a plan");
        var end = buf[count - 1].Position;
        Assert.True(System.Numerics.Vector2.Distance(new(end.X, end.Y), new(to.X, to.Y)) <= 5f, $"… whole, into the other town, not {end}");
        float length = 0f;
        for (int i = 1; i < count; i++)
        {
            length += System.Numerics.Vector3.Distance(buf[i - 1].Position, buf[i].Position);
            var a = buf[i - 1].Position; var b = buf[i].Position;
            if ((a.X - 4000f) * (b.X - 4000f) <= 0f && a.X != b.X)
            {
                float y = a.Y + (b.Y - a.Y) * (4000f - a.X) / (b.X - a.X);
                Assert.True(MathF.Abs(y) > 2000f, $"over the ridge at y {y:0}");
            }
        }
        Assert.InRange(length, 8000f, 1.5f * 8000f);
        Assert.True(clock.Elapsed.TotalSeconds < 5.0, $"the concept fixture takes {clock.Elapsed.TotalSeconds:0.0} s (budget 5 s)");
    }

    // ── ⭐⭐ CE-5096 (sparse terrain B5 ①) — the bake recipe is one record, NavmeshBakeSettings ──────────────────────────────

    private static (RecastNavmeshFactory Factory, INavmeshProvider? Provider) Bake(TerrainWorld w, NavmeshBakeSettings settings)
    {
        var factory = new RecastNavmeshFactory { TileCache = new NavTileCache(), Settings = settings };
        var provider = factory.Build(w);
        return (factory, provider);
    }

    private static string KeysDigest(RecastNavmeshFactory f)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(string.Join("\n",
            f.LastKeys.Values.Select(k => FormattableString.Invariant($"{(int)k.Layer},{k.TileX},{k.TileZ},{k.Hash}")).OrderBy(x => x, StringComparer.Ordinal)))));

    /// <summary>
    /// ⭐ The default recipe's tile keys are the ones every cache already holds: the numbers below were taken from the bake BEFORE the settings record existed.
    /// ⚠ A deliberate edit of one of these terrains, or a <see cref="RecastNavmeshBaker.BakeFormat"/> bump, changes them — update the row then. 📌 `2026-12-24`: test-town
    /// re-keyed when the ground soup stopped clipping every cell inside a water polygon's BOX (CE-5096) — its mesh did not change, only the triangles that feed the key.
    /// 🔴 Red-proof: the default's bytes folded into the key too.
    /// </summary>
    [Theory]
    [InlineData("test-town", 610, "57FBAF3E0CCDE09D3403CD30E20795131EBEAB4F63141F22E91FDB090CAB446E")]   // ⭐ re-keyed by the acro merge `2026-12-25` (acro's CE-3851 shoreline-edge water cut: acro's own head gives this digest) · ⭐ re-keyed twice `2026-12-24` (CE-5096): water cuts a cell by POLYGON overlap, and a footprint triangle that misses a piece is skipped — the same navmesh both times (0 of 574 tiles differ), new keys
    [InlineData("bt-range", 162, "151790B8C35795218986F596DC39AF0CAC857EDC8DD22C2007C008BBC552C6B2")]
    [InlineData("cqb-village", 280, "D5EE4C0E4D6DA74D3C68957BCA1F7909797B555F55AF46791D38533EA4A9B976")]
    public void CE5096_TheDefaultRecipe_KeepsEveryTileKey(string terrain, int tiles, string digest)
    {
        var (f, _) = Bake(Load(terrain), new NavmeshBakeSettings());   // an explicitly built default is the default
        Assert.Equal(tiles, f.LastKeys.Count);
        Assert.Equal(digest, KeysDigest(f));
    }

    /// <summary>
    /// ⭐ Any other recipe keys every baked tile differently, so no cache answers it with another recipe's mesh — and EVERY property of the record is in that key.
    /// 🔴 Red-proof: the settings left out of the tile hash; a property left out of Encode.
    /// </summary>
    [Fact]
    public void CE5096_AnotherRecipe_KeysEveryTileDifferently()
    {
        var w = Load("bt-range");
        var (a, _) = Bake(w, NavmeshBakeSettings.Default);
        // ⭐ a change that leaves the soup, the cells and the agents alone: only the record itself tells the two apart
        var (b, _) = Bake(w, NavmeshBakeSettings.Default with { EdgeMaxError = 1.4f });
        Assert.Equal(a.LastKeys.Keys.OrderBy(k => k), b.LastKeys.Keys.OrderBy(k => k));
        foreach (var (k, key) in a.LastKeys)
            if (key.Hash != RecastNavmeshBaker.EmptyLayerHash) Assert.NotEqual(key.Hash, b.LastKeys[k].Hash);
        Assert.Equal(0, b.LastStats.FromCache);

        foreach (var p in typeof(NavmeshBakeSettings).GetProperties().Where(p => p.SetMethod != null))
        {
            var changed = NavmeshBakeSettings.Default with { };
            object value = p.GetValue(changed)!;
            p.SetValue(changed, value switch
            {
                float v => v + 1f,
                int v => v + 1,
                bool v => !v,
                NavLayerMask v => v | NavLayerMask.Vehicle,
                DotRecast.Recast.RcPartition => DotRecast.Recast.RcPartition.LAYERS,
                RecastNavmeshBaker.LayerParams v => v with { AgentRadius = v.AgentRadius + 1f },
                _ => throw new InvalidOperationException($"teach this rail the type of {p.Name}"),
            });
            Assert.True(!changed.Encode().AsSpan().SequenceEqual(NavmeshBakeSettings.Default.Encode()), $"{p.Name} is not in the key");
        }
    }

    /// <summary>
    /// ⭐ The bake READS the record: a 48 m tile bakes 48 m tiles, the provider answers with the settings' tile and path cap, and a tile that is not a multiple
    /// of the settings' cells is refused.
    /// 🔴 Red-proof: the baker on its constant tile; the factory not handing the provider the cap.
    /// </summary>
    [Fact]
    public void CE5096_TheBakeReadsTheSettings()
    {
        var w = new TerrainWorld { Name = "flat", BoundsMin = new System.Numerics.Vector2(0f, 0f), BoundsMax = new System.Numerics.Vector2(192f, 24f),
                                   Insets = new[] { new TerrainInset { Name = "a", Min = new System.Numerics.Vector2(0f, 0f), Max = new System.Numerics.Vector2(192f, 24f),
                                       Height = new TerrainHeightGrid(new System.Numerics.Vector2(0f, 0f), 1f, 193, 25, Enumerable.Repeat(5f, 193 * 25).ToArray()) } } };
        var settings = NavmeshBakeSettings.Default with { TileMetres = 48f, MaxPath = 2 };
        var (f, provider) = Bake(w, settings);
        Assert.Equal(48f, Assert.IsType<DotRecastNavmeshProvider>(provider).TileMetres);
        var baker = new RecastNavmeshBaker { Settings = settings };
        var mesh = baker.Bake(new TerrainTileTriangles(w), NavLayerMask.Infantry)[NavLayerMask.Infantry];
        foreach (var t in Tiles(mesh).Values) Assert.True(t.header.bmax.X - t.header.bmin.X <= 48.01f);
        Assert.Contains(Tiles(mesh).Values, t => t.header.bmax.X - t.header.bmin.X > 30f);

        // a corridor capped at 2 polygons stops short; the default's reaches the goal
        var from = new System.Numerics.Vector3(4f, 12f, 5f); var to = new System.Numerics.Vector3(188f, 12f, 5f);
        Span<NavWaypoint> path = stackalloc NavWaypoint[64];
        var (_, whole) = Bake(w, settings with { MaxPath = 256 });
        int n = whole!.PlanPath(from, to, path);
        Assert.True(n > 0 && System.Numerics.Vector3.Distance(path[n - 1].Position, to) < 2f, "the default cap reaches the goal");
        n = provider.PlanPath(from, to, path);
        Assert.True(n > 0 && path[n - 1].Position.X < 120f, "a cap of 2 polygons of 48 m tiles stops short");

        var bad = Assert.Throws<ArgumentException>(() => new RecastNavmeshBaker { Settings = NavmeshBakeSettings.Default with { CoarseCellSize = 0.35f } }
            .Bake(new TerrainTileTriangles(w), NavLayerMask.Infantry));
        Assert.Contains("0.35", bad.Message);
    }
}

/// <summary>
/// ⭐ the warm-load gather (DESIGN_Sparse_Terrain_Build §20, step 2; CLAUDE.md "HOT PATH — NO ALLOCATION") — gathering a terrain's tiles a SECOND time allocates
/// nothing: the region lists and the water / volume clip's lists are the thread's own, reused (📐 sparse-land-mini: 1 663 MB → 1 MB for the gather alone).
/// 🔴 Red-proof: the clip's pool handing out a NEW list each time ⇒ bytes on the second pass.
/// </summary>
public class TileGatherAllocationTests
{
    [Fact]
    public void TheSecondGatherOfEveryTile_AllocatesNothing_ClippedWaterCellsIncluded()
    {
        var folder = Path.Combine(ContentLayout.TerrainAssets(ContentLayout.TryFindSourceTree()!), "test-town");
        var w = TerrainWorldParser.Parse(File.ReadAllText(Directory.GetFiles(folder, "*.world.geojson").Single()), "test-town", TerrainAssets.ForFolder(folder));
        var src = new TerrainTileTriangles(w);
        Assert.True(src.TryGetBounds(out var mn, out var mx));
        var v = new List<float>(); var i = new List<int>();
        int tris = 0;
        long Pass()
        {
            long a0 = GC.GetAllocatedBytesForCurrentThread();
            for (float x = mn.X; x < mx.X; x += 24f)
                for (float z = mn.Z; z < mx.Z; z += 24f)
                { v.Clear(); i.Clear(); src.Gather(x - 3f, z - 3f, x + 27f, z + 27f, v, i); tris += i.Count / 3; }
            return GC.GetAllocatedBytesForCurrentThread() - a0;
        }
        Pass();
        tris = 0;
        long bytes = Pass();
        if (bytes != 0)   // name the tiles that still allocate (the diagnosis a red needs)
        {
            var hits = new System.Text.StringBuilder(); int calls = 0;
            for (float x = mn.X; x < mx.X; x += 24f)
                for (float z = mn.Z; z < mx.Z; z += 24f)
                {
                    calls++;
                    long b0 = GC.GetAllocatedBytesForCurrentThread();
                    v.Clear(); i.Clear(); src.Gather(x - 3f, z - 3f, x + 27f, z + 27f, v, i);
                    long d = GC.GetAllocatedBytesForCurrentThread() - b0;
                    if (d != 0 && hits.Length < 600) hits.Append(FormattableString.Invariant($"({x:0},{z:0}) {d} B; "));
                }
            Assert.Fail($"{bytes} B over {calls} gathers: {hits}");
        }
        Assert.True(tris > 10000, $"{tris} triangles");
        Assert.Equal(0, bytes);
    }
}
