using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Navigation.Recast;
using Fdp.Toolkit.Terrain;
using Fdp.Toolkit.Terrain.Tests;
using Xunit;

namespace Fdp.Toolkit.Navigation.Recast.Tests;

/// <summary>
/// ⭐ O-7 A (CE-4418, DESIGN_Terrain_Authoring §18e A-1) — the dirty-region rebake: tiles outside the dirty rectangles are taken by their PREVIOUS key (no gather, no hash). The rail's meaning: a dirty bake's
/// tile-key map equals a full bake's whenever the dirty region covers the change — and DIFFERS when it does not (so the rail can see a wrong region).
/// </summary>
public sealed class DirtyRegionBakeTests : IDisposable
{
    private readonly OverlayFixture _f = new();
    public void Dispose() => _f.Dispose();

    private static RecastNavmeshFactory Factory(NavTileCache? cache = null) => new() { TileCache = cache ?? new NavTileCache() };

    private TerrainPrism Wall(TerrainWorld w, Vector2 at)
        => TerrainObstacles.PrismOf(new Vector3(at.X, at.Y, 0f), 0f, new ObstacleShape { Length = 5f, Width = 0.3f, Height = 2f }, w.Materials.Get("concrete", "t"), "obstacle:1");

    private static (Vector2, Vector2) Box(TerrainPrism p) => (p.Min, p.Max);

    private static Dictionary<(NavLayerMask, int, int), NavTileKey> Keys(RecastNavmeshFactory f) => f.LastKeys.ToDictionary(kv => kv.Key, kv => kv.Value);

    /// <summary>Full bake of <paramref name="w"/> by a fresh factory sharing <paramref name="cache"/> (every tile a hit): the reference key map.</summary>
    private static Dictionary<(NavLayerMask, int, int), NavTileKey> FullKeys(TerrainWorld w, NavTileCache cache)
    {
        var f = Factory(cache); f.Build(w); return Keys(f);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3828</c> — A DIRTY REBUILD GATHERS ONLY ITS DIRTY TILES: on a 400 m field with a 200 m lake drawn on it (no triangles in the lake's tiles, for any layer), an infantry + vehicle
    /// rebuild after one wall is added gathers only the tiles near the wall — the lake's empty tiles are reused as empty, never gathered again — and its keys equal a full bake's.
    /// 📐 coast: the infantry rebuild 0.51 → 0.06 s, the vehicle 0.93 → 0.03 s, all four layers ~2.3 s / ~750 MB → ~0.07 s / ~100 MB. 🔴 Red-proof: an empty tile left without its keys ⇒ every lake tile gathered.
    /// </summary>
    [Fact]
    public void CE3828_ADirtyRebuild_GathersOnlyItsDirtyTiles_NeverTheEmptyOnes()
    {
        const string field = """
            {"type":"FeatureCollection","features":[
             {"type":"Feature","properties":{"kind":"surface","surface":"open","label":"field"},"geometry":{"type":"Polygon","coordinates":[[[-200,-200],[200,-200],[200,200],[-200,200],[-200,-200]]]}},
             {"type":"Feature","properties":{"kind":"surface","surface":"water","water":"lake","level":0,"label":"lake 0"},"geometry":{"type":"Polygon","coordinates":[[[-150,-150],[50,-150],[50,50],[-150,50],[-150,-150]]]}}]}
            """;
        var w = TerrainWorldParser.Parse(field);
        var cache = new NavTileCache();
        var f = new RecastNavmeshFactory { TileCache = cache, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle };
        f.Build(w);
        var wall = Wall(w, new Vector2(150f, 150f));
        var moved = TerrainObstacles.With(w, new[] { wall });
        f.Build(moved, new[] { Box(wall) });
        var st = f.LastStats;
        Assert.True(st.Gathered <= 16, $"only the tiles near the wall are gathered ({st.Gathered} of {st.Tiles} — the lake's empty tiles must be reused)");
        var full = new RecastNavmeshFactory { TileCache = cache, Layers = NavLayerMask.Infantry | NavLayerMask.Vehicle };
        full.Build(moved);
        Assert.Equal(full.LastKeys.Count, f.LastKeys.Count);
        foreach (var (k, v) in full.LastKeys) Assert.Equal(v, f.LastKeys[k]);
    }

    /// <summary>
    /// (a) A MOVED WALL: a dirty bake of the moved world has the same tile-key map as a full bake, and reused tiles outside the dirty box. 🔴 Red-proof: have <c>MeetsDirty</c> answer false (reuse everything) ⇒ the maps differ;
    /// have the baker ignore <c>Dirty</c> ⇒ <c>Reused</c> is 0.
    /// </summary>
    [Fact]
    public void AMovedWall_DirtyBakeKeysEqualAFullBakes_AndTilesAreReused()
    {
        var baseWorld = _f.BaseWorld();
        var w1 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(250, 250)) });
        var w2 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(252, 250)) });
        var cache = new NavTileCache();
        var f = Factory(cache);
        f.Build(w1);
        var dirty = new List<(Vector2, Vector2)> { Box(w1.Prisms[^1]), Box(w2.Prisms[^1]) };
        f.Build(w2, dirty);
        Assert.True(f.LastStats.Reused > 0, "tiles outside the dirty box are reused");
        Assert.InRange(f.LastStats.Baked, 1, f.LastStats.Tiles / 20);   // only the wall's own tiles are new
        Assert.Equal(FullKeys(w2, cache), Keys(f));
    }

    /// <summary>
    /// ⭐⭐ <c>CE-8309</c> — a parked CAR (4.5 × 1.8 × 1.5 m, the live 'Bold Cover'; a platform-typed obstacle that DRAWS ITS OWN BODY, CE-4656) ADDED by a
    /// dirty rebake over a bare first bake is in the navmesh: a walker's path from 0.8 m beside it to far beyond goes AROUND it, in a full bake and in
    /// the dirty one. 📐 live ts-aggression: the obstacle rebake reported "0 baked, 18 from the cache" (the car changed no tile) and the walker's path
    /// ran straight through the car onto its roof. 🔴 Red-proof: the navmesh soup skipping a self-drawn prism (CE-4656's IsDrawn) ⇒ the path crosses.
    /// </summary>
    [Fact]
    public void CE8309_ACarAddedByADirtyRebake_IsInTheNavmesh_AndAPathGoesAround()
    {
        var baseWorld = _f.BaseWorld();
        var cache = new NavTileCache();
        var f = Factory(cache);
        f.Build(baseWorld);
        var car = TerrainObstacles.PrismOf(new Vector3(250f, 250f, 0f), 0f, new ObstacleShape { Length = 4.5f, Width = 1.8f, Height = 1.5f }, baseWorld.Materials.Get("concrete", "t"), "obstacle:car", drawnByEntity: true);   // a platform-typed car draws its own body (CE-4656)
        var withCar = TerrainObstacles.With(baseWorld, new[] { car });
        var nav = f.Build(withCar, new List<(Vector2, Vector2)> { Box(withCar.Prisms[^1]) })!;
        var full = Factory(new NavTileCache()).Build(withCar)!;
        Span<NavWaypoint> wps = stackalloc NavWaypoint[64];
        foreach (var (name, mesh) in new[] { ("full bake", full), ("dirty rebake", nav) })
        {
            int n = mesh.PlanPath(new Vector3(248.9f, 248.3f, 0f), new Vector3(250f, 280f, 0f), wps, (uint)NavLayerMask.Infantry);
            Assert.True(n >= 2, $"{name}: no path");
            for (int i = 0; i + 1 < n; i++)
                for (int k = 0; k <= 20; k++)
                {
                    var q = Vector3.Lerp(wps[i].Position, wps[i + 1].Position, k / 20f);
                    Assert.False(q.X > 247.8f && q.X < 252.2f && q.Y > 249.15f && q.Y < 250.85f, $"{name}: the path crosses the car at {q} (n={n}, stats {f.LastStats})");
                }
        }
    }

    /// <summary>(a, hamlet) A MOVED HAMLET (a merged overlay world): the dirty region = the old and new block's parts; keys equal the full bake's.</summary>
    [Fact]
    public void AMovedHamlet_DirtyBakeKeysEqualAFullBakes()
    {
        var baseWorld = _f.BaseWorld();
        var assets = TerrainAssets.ForFolder(_f.TerrainFolder);
        var recipe = _f.Recipe("village");
        TerrainWorld Overlay(float dx)
        {
            var x = FeatureExpander.Expand(recipe, 21, new Vector2(300 + dx, 300), 0f, TerrainBlock.FitAll, baseWorld, "g1", assets);
            string json = "{\"type\":\"FeatureCollection\",\"hrot\":{\"schemaVersion\":1,\"groundZ\":0,\"bounds\":[0,0,400,400]},\"features\":[" + string.Join(",", x.Features.Select(ft => ft.ToJsonString())) + "]}";
            return TerrainWorldParser.Parse(json, "base-t", assets);
        }
        var o1 = Overlay(0f); var o2 = Overlay(20f);
        var m1 = TerrainWorldMerge.Merge(baseWorld, o1); var m2 = TerrainWorldMerge.Merge(baseWorld, o2);
        var cache = new NavTileCache();
        var f = Factory(cache);
        f.Build(m1);
        var dirty = new List<(Vector2, Vector2)>();
        foreach (var o in new[] { o1, o2 })
        {
            foreach (var p in o.Prisms) dirty.Add((p.Min, p.Max));
            foreach (var w in o.Walkables) dirty.Add((w.Min, w.Max));
            foreach (var s in o.Surfaces) dirty.Add((s.Min, s.Max));
        }
        f.Build(m2, dirty);
        Assert.True(f.LastStats.Reused > 0);
        Assert.Equal(FullKeys(m2, cache), Keys(f));
    }

    /// <summary>
    /// (b) The meaning of (a): a dirty rectangle that MISSES the old position (a wall moved 30 m, dirty = the new box only) leaves the old place's tiles with their stale keys — the maps DIFFER. 🔴 Red-proof: none needed
    /// (it IS the red case); if this passed with equal maps the rail could not see a wrong region.
    /// </summary>
    [Fact]
    public void AShrunkDirtyRect_MissingTheOldPosition_MakesTheKeysDiffer()
    {
        var baseWorld = _f.BaseWorld();
        var w1 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(250, 250)) });
        var w2 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(280, 250)) });
        var cache = new NavTileCache();
        var f = Factory(cache);
        f.Build(w1);
        f.Build(w2, new List<(Vector2, Vector2)> { Box(w2.Prisms[^1]) });   // the old position is NOT in it
        Assert.NotEqual(FullKeys(w2, cache), Keys(f));
        // and with the old place included they agree again
        var g = Factory(cache); g.Build(w1);
        g.Build(w2, new List<(Vector2, Vector2)> { Box(w1.Prisms[^1]), Box(w2.Prisms[^1]) });
        Assert.Equal(FullKeys(w2, cache), Keys(g));
    }

    /// <summary>A null dirty region is today's full bake exactly (nothing reused); a different world bounds ignores a given region (a full bake, never a wrong one).</summary>
    [Fact]
    public void NullDirty_IsTheFullBake_AndChangedBoundsIgnoreTheRegion()
    {
        var baseWorld = _f.BaseWorld();
        var w1 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(250, 250)) });
        var cache = new NavTileCache();
        var f = Factory(cache);
        f.Build(w1);
        f.Build(w1, null);
        Assert.Equal(0, f.LastStats.Reused);
        var outside = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(450, 250)) });   // grows the bounds past the base's
        f.Build(outside, new List<(Vector2, Vector2)> { Box(outside.Prisms[^1]) });
        Assert.Equal(0, f.LastStats.Reused);
        Assert.Equal(FullKeys(outside, cache), Keys(f));
    }

    /// <summary>
    /// ⭐ CE-4427 R-6 — a dirty region is trusted ONLY when the factory's last bake is the one the caller committed, checked under the factory's lock: after ANOTHER world's bake slipped in (serial 2), a dirty bake that
    /// names serial 1 is a FULL bake (Reused 0), while naming the current serial reuses. 🔴 Red-proof: drop the <c>previousSerial</c> check in <c>BuildWithKeys</c> ⇒ the stale call reuses tiles of the wrong world.
    /// </summary>
    [Fact]
    public void CE4427_R6_ADirtyBake_NamingASerialThatIsNoLongerTheLast_IsAFullBake()
    {
        var baseWorld = _f.BaseWorld();
        var a1 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(250, 250)) });
        var a2 = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(252, 250)) });
        var other = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(100, 300)) });   // another bake (a staged load) in between
        var dirty = new List<(Vector2, Vector2)> { Box(a1.Prisms[^1]), Box(a2.Prisms[^1]) };
        var cache = new NavTileCache();
        var f = Factory(cache);

        var first = f.BuildWithKeys(a1, null);
        f.BuildWithKeys(other, null);
        Assert.Equal(first.Serial + 1, f.BakeSerial);
        var stale = f.BuildWithKeys(a2, dirty, previousSerial: first.Serial);
        Assert.Equal(0, stale.Stats.Reused);                                   // the key map was another world's: a full bake
        Assert.Equal(FullKeys(a2, cache), stale.Keys.ToDictionary(kv => kv.Key, kv => kv.Value));

        var fresh = f.BuildWithKeys(a1, null);
        var ok = f.BuildWithKeys(a2, dirty, previousSerial: fresh.Serial);
        Assert.True(ok.Stats.Reused > 0);                                      // the committed serial: the dirty bake reuses
        Assert.Equal(ok.Serial, f.BakeSerial);
    }

    /// <summary>
    /// ⭐ CE-4427 R-6 — two OVERLAPPING builds of different worlds on one factory each get THEIR OWN serial and key map back with the result (never read from the factory's fields afterwards), the factory ends describing the
    /// later one, and each result equals a sequential bake of its world. The bakes are serialised on the factory (a lock).
    /// </summary>
    [Fact]
    public void CE4427_R6_TwoConcurrentBuilds_EachGetTheirOwnSerialAndKeys()
    {
        var baseWorld = _f.BaseWorld();
        var wa = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(250, 250)) });
        var wb = TerrainObstacles.With(baseWorld, new[] { Wall(baseWorld, new Vector2(100, 300)) });
        var cache = new NavTileCache();
        var expectA = FullKeys(wa, cache); var expectB = FullKeys(wb, cache);
        var f = Factory(cache);
        var go = new System.Threading.ManualResetEventSlim();
        RecastNavmeshFactory.BuildResult? ra = null, rb = null;
        var ta = new System.Threading.Thread(() => { go.Wait(); ra = f.BuildWithKeys(wa, null); });
        var tb = new System.Threading.Thread(() => { go.Wait(); rb = f.BuildWithKeys(wb, null); });
        ta.Start(); tb.Start(); go.Set(); ta.Join(); tb.Join();

        Assert.NotEqual(ra!.Serial, rb!.Serial);
        Assert.Equal(new[] { 1L, 2L }, new[] { ra.Serial, rb.Serial }.OrderBy(x => x));
        Assert.Equal(expectA, ra.Keys.ToDictionary(kv => kv.Key, kv => kv.Value));
        Assert.Equal(expectB, rb.Keys.ToDictionary(kv => kv.Key, kv => kv.Value));
        Assert.Equal(Math.Max(ra.Serial, rb.Serial), f.BakeSerial);
        Assert.Equal((ra.Serial > rb.Serial ? ra : rb).Keys.ToDictionary(kv => kv.Key, kv => kv.Value), Keys(f));   // the factory describes the LAST bake
    }
}
