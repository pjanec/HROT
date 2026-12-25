#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// Bakes per-<see cref="NavLayerMask"/> DotRecast navmeshes from a triangle soup.
///
/// <para>
/// <b>Coordinate convention (the #1 risk).</b>
/// ⭐ The baker's input is in <b>RECAST space</b> (Y-up): <c>Vector3(x_east, up, z_north)</c> — the same as Stride world
/// space. It is NOT a navigation API: the engine-wide navigation contract is Z-up (R-182 / W7) and the swizzle
/// <c>(x, y, z) → (x, z, y)</c> happens inside <see cref="DotRecastNavmeshProvider"/> (queries) and in whichever
/// <see cref="ISceneGeometrySource"/> produces the triangles (a Stride source gets Y-up for free; an engine-space source
/// must swizzle itself). The synthetic soups used in headless tests are authored directly in Recast space.
/// </para>
///
/// <para>
/// DotRecast itself is Y-up (X=East, Y=Up, Z=North for axis-aligned geometry), which
/// matches navmesh-query space exactly — no additional swizzle is needed inside the baker.
/// </para>
///
/// <para>
/// <b>Per-layer params</b> (design §10.1):
/// <list type="table">
///   <item><term>Infantry</term><description>agent radius 0.3 m, max slope 60°, step 0.4 m, height 1.8 m</description></item>
///   <item><term>Vehicle</term> <description>agent radius 1.5 m, max slope 20°, step 0.1 m, height 2.0 m</description></item>
///   <item><term>Naval</term>   <description>the small craft (CE-13128): agent radius 2.5 m, max slope 5°, step 1.5 m (a reach's fall), height 2.0 m</description></item>
///   <item><term>Ship</term>    <description>the ships (CE-13128): agent radius 6 m, max slope 5°, step 1.5 m, height 2.0 m</description></item>
///   <item><term>Air</term>     <description>agent radius 2.0 m, max slope 90°, step 0.5 m, height 2.0 m</description></item>
/// </list>
/// </para>
/// </summary>
public sealed class RecastNavmeshBaker
{
    // ── Layer parameter table ────────────────────────────────────────────────

    /// <summary>
    /// Per-layer bake parameters passed to DotRecast <see cref="RcConfig"/>.
    /// </summary>
    public readonly record struct LayerParams
    {
        /// <summary>Horizontal radius of the agent capsule (metres).</summary>
        public float AgentRadius { get; init; }

        /// <summary>Maximum walkable slope angle (degrees).</summary>
        public float MaxSlope { get; init; }

        /// <summary>Maximum climbable step height (metres).</summary>
        public float MaxStepHeight { get; init; }

        /// <summary>Minimum agent standing height (metres).</summary>
        public float AgentHeight { get; init; }
    }

    // ── Tiling (CE-3111 / CE-1029 / R-218 P2) ────────────────────────────────

    /// <summary>
    /// ⭐ The tile edge (m). A multiple of BOTH cell sizes (<see cref="CoarseCellSize"/>, <see cref="FineCellSize"/>): every tile
    /// covers the same square of the world whatever its cell, so Detour can join a fine tile to a coarse one (the CE-3111 spike).
    /// </summary>
    public const float DefaultTileMetres = 24f;

    /// <summary>The cell of an ordinary tile (m).</summary>
    public const float CoarseCellSize = 0.3f;

    /// <summary>
    /// The cell of an INFANTRY tile over a building (m): a real 0.8–0.9 m door bakes at 0.15 m and not at 0.3 m (CE-3111 —
    /// 0.9 m: 5/5 grid alignments vs 0/5).
    /// </summary>
    public const float FineCellSize = 0.15f;

    /// <summary>The voxel height (m), every tile.</summary>
    public const float CellHeight = 0.2f;

    /// <summary>
    /// ⛔ BUMP whenever the bake changes what a tile CONTAINS (a setting below, the Recast filters, the area marking): it is part of
    /// every tile's cache key, so a stale disk cache can never serve a tile baked by older code.
    /// </summary>
    public const int BakeFormat = 2;   // ⭐ CE-3709 — 2: the monotone partition (every cached tile re-bakes once)

    /// <summary>
    /// ⭐ <c>CE-4623</c> AB-6 — the off-mesh JUMP LINKS to bake into the INFANTRY layer (<see cref="JumpLinks.For"/>; docs/designs/animals/DESIGN_Animals.md §9a): each goes to the
    /// tile holding its START, and is part of that tile's cache key ONLY when it has one — so every tile without a link keeps the key it always had
    /// (no <see cref="BakeFormat"/> bump: a bump would re-bake the whole world), and a tile with links can never be served from a cache baked without them.
    /// </summary>
    public IReadOnlyList<JumpLinks.Link>? JumpLinkList { get; init; }

    /// <summary>⭐ CE-5120 — a STAMPED load: every tile must come from <see cref="Previous"/> (with <see cref="Dirty"/> empty); a tile that cannot stops the bake
    /// (<see cref="Missed"/>) instead of being gathered, because this caller has no bake inputs for it.</summary>
    public bool ReuseOnly { get; init; }

    /// <summary>⭐ CE-5120 — with <see cref="ReuseOnly"/>: a tile's key or bytes were missing; the result is unusable.</summary>
    public bool Missed { get; private set; }

    /// <summary>
    /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1) — a SECOND geometry source baked into the INFANTRY layer only (the shore band's water,
    /// <see cref="BandWater.Source"/>): its triangles are appended after the tile's own for that layer, so a tile it does not reach keeps exactly the key it always had, and
    /// ⛔ every other layer (vehicles) never sees it. Null = none.
    /// </summary>
    public ITileTriangles? InfantryExtra { get; init; }

    /// <summary>
    /// ⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-2) — a SECOND geometry source baked into the VEHICLE layer only (the band's carved BED, <see cref="VehicleWater.Source"/>):
    /// appended after the tile's own triangles for that layer, as <see cref="InfantryExtra"/> is for infantry. Null = none.
    /// </summary>
    public ITileTriangles? VehicleExtra { get; init; }

    /// <summary>
    /// ⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §4 ①) — when set, <see cref="Bake(ITileTriangles, NavLayerMask, IReadOnlyList{NavDoorways.Volume}?, IReadOnlyList{Area}?)"/>
    /// bakes ONLY the tiles whose widest reach meets one of these rectangles (engine XY) and assembles no mesh: the tiles come back in <see cref="LastOnlyTiles"/> — the hull carve's copy-on-write
    /// re-bakes its touched tiles this way (every other tile is copied from the previous snapshot, <see cref="NavmeshCut"/>).
    /// </summary>
    public IReadOnlyList<(System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)>? OnlyWhere { get; init; }

    /// <summary>⭐ CE-3828 — the key a layer gets in a tile where it has no triangles at all (no bake, no cache entry): a dirty rebuild reuses it as "still empty".</summary>
    public const string EmptyLayerHash = "empty";

    /// <summary>⭐ CE-3829 — the tiles an <see cref="OnlyWhere"/> bake made: (layer, absolute tile x, z, data; null = empty now).</summary>
    public IReadOnlyList<(NavLayerMask Layer, int Ax, int Az, DtMeshData? Data)> LastOnlyTiles { get; private set; } = Array.Empty<(NavLayerMask, int, int, DtMeshData?)>();

    /// <summary>How far past a tile a fine area still makes it fine (m) — a door in a wall ON a tile edge is fine on both sides.</summary>
    public const float FineMarginMetres = 1f;

    /// <summary>A rectangle in RECAST space (x east, z north) where infantry tiles bake at <see cref="FineCellSize"/>.</summary>
    public readonly record struct Area(float MinX, float MinZ, float MaxX, float MaxZ);

    /// <summary>What the last <see cref="Bake"/> did (a rail and the load log read it).</summary>
    /// <param name="GatherMs">⭐ O-7 — THREAD time (summed over the worker threads) spent gathering and binning each tile's triangles (<c>TileTriangles</c>).</param>
    /// <param name="HashMs">THREAD time hashing tiles (<c>HashTile</c>; only with a <see cref="Cache"/>).</param>
    /// <param name="CacheMs">THREAD time in <c>Cache.TryGet</c> (memory lookup, seed/disk read, deserialise).</param>
    /// <param name="BakeMs">THREAD time baking the tiles that missed (Recast + <c>Cache.Put</c>).</param>
    /// <param name="ParallelMs">WALL time of the parallel tile section.</param>
    /// <param name="AssembleMs">WALL time of the serial assembly (the <c>AddTile</c> loop) over every layer.</param>
    /// <param name="Visited">⭐ CE-5094 (B3 ②) — the tiles the bake VISITED (the whole window, or only those meeting the source's regions).</param>
    /// <param name="Reused">⭐ O-7 A — layer-tiles taken from <see cref="Previous"/>'s key outside every <see cref="Dirty"/> rectangle: no gather, no hash (not counted in <c>FromCache</c>).</param>
    public readonly record struct BakeStats(int Tiles, int FineTiles, int Baked, int FromCache, long Milliseconds,
        long GatherMs = 0, long HashMs = 0, long CacheMs = 0, long BakeMs = 0, long ParallelMs = 0, long AssembleMs = 0, int Reused = 0, int Gathered = 0, int Visited = 0);   // ⭐ CE-3828 — Gathered: tiles whose triangles were gathered (not reused)

    /// <summary>⭐ <c>CE-5096</c> — the recipe: every constant this bake reads (<see cref="NavmeshBakeSettings.Default"/>: the shipped terrains').</summary>
    public NavmeshBakeSettings Settings { get; init; } = NavmeshBakeSettings.Default;

    /// <summary>The tile edge (m) — the settings'.</summary>
    public float TileMetres => Settings.TileMetres;

    /// <summary>The tile cache; null ⇒ every tile is baked.</summary>
    public NavTileCache? Cache { get; init; }

    /// <summary>⭐ CE-4393 (UTM §12.1 N-1) — the terrain's prefilled tiles (read only), consulted between <see cref="Cache"/>'s memory and its folder.</summary>
    public NavTileCache? Seed { get; init; }

    /// <summary>⭐ CE-4393 (N-3) — called as tiles finish (done, total), from the bake's worker threads (thread-safe callers only).</summary>
    public Action<int, int>? Progress { get; init; }

    /// <summary>⭐ CE-4393 (N-3) — cancels the bake between tiles (throws <see cref="OperationCanceledException"/>).</summary>
    public System.Threading.CancellationToken Cancel { get; init; }

    /// <summary>
    /// ⭐ <c>CE-4391</c> S-3 (P3-a) — each tile's CONTENT key from the last <see cref="Bake"/> (all layers folded together; <c>((long)ax &lt;&lt; 32) | (uint)az</c>): the tile
    /// cache's own hash, so two bakes agree on a tile exactly when its inputs are equal. Empty when <see cref="Cache"/> is null (no key is computed then).
    /// </summary>
    public IReadOnlyDictionary<long, ulong> LastTileKeys { get; private set; } = new Dictionary<long, ulong>();

    /// <summary>
    /// ⭐ O-7 A (DESIGN_Terrain_Authoring §18e A-1) — the previous bake's FULL key map <c>(layer, ax, az) → key</c> (its <see cref="LastKeys"/>). With <see cref="Dirty"/> it lets a tile OUTSIDE every dirty
    /// rectangle be fetched from the <see cref="Cache"/> by its previous key — a fresh copy of its bytes, no gather and no hash. A key whose bytes are gone falls back to the normal path.
    /// </summary>
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey>? Previous { get; init; }

    /// <summary>⭐ O-7 A — where the world changed since <see cref="Previous"/> was baked, engine XY rectangles (RECAST x/z): a tile whose gather rectangle meets none of them is reused. Null = unknown ⇒ the full bake, exactly as before.</summary>
    public IReadOnlyList<(System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)>? Dirty { get; init; }

    /// <summary>⭐ O-7 A — this bake's full key map (empty without a <see cref="Cache"/>): hand it to the next bake as <see cref="Previous"/>.</summary>
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> LastKeys { get; private set; } = new Dictionary<(NavLayerMask, int, int), NavTileKey>();

    /// <summary>The stats of the last <see cref="Bake"/>.</summary>
    public BakeStats LastStats { get; private set; }

    // ── Public API ───────────────────────────────────────────────────────────

    /// <summary>
    /// Gets the baked <see cref="LayerParams"/> used for the last bake of each layer.
    /// Populated by <see cref="Bake"/>.  Keyed by the layer's single-bit
    /// <see cref="NavLayerMask"/> value.
    /// </summary>
    public IReadOnlyDictionary<NavLayerMask, LayerParams> BakedParams => _bakedParams;

    private readonly Dictionary<NavLayerMask, LayerParams> _bakedParams = new();

    // ── Bake ────────────────────────────────────────────────────────────────

    /// <summary>
    /// ⭐ One flat ground quad (X = East, Y = 0 altitude, Z = North) baked for <paramref name="layers"/> — the shared way a test or harness
    /// gets a walkable world without a terrain asset. ⛔ Throws if a requested layer baked no polygons.
    /// </summary>
    public static Dictionary<NavLayerMask, DtNavMesh> BakeFlatGround(
        float xMin, float xMax, float zMin, float zMax,
        NavLayerMask layers = NavLayerMask.Infantry | NavLayerMask.Vehicle)
    {
        float[] verts =
        {
            xMin, 0f, zMin,
            xMax, 0f, zMin,
            xMax, 0f, zMax,
            xMin, 0f, zMax,
        };
        int[] indices = { 0, 2, 1,  0, 3, 2 };

        var meshes = new RecastNavmeshBaker().Bake(verts, indices, layers);
        foreach (NavLayerMask layer in LayerBits)
            if ((layers & layer) != 0 && !meshes.ContainsKey(layer))
                throw new InvalidOperationException($"{layer} navmesh bake failed for flat ground.");
        return meshes;
    }

    /// <summary>
    /// Bakes DotRecast navmeshes for the requested layers from the provided triangle soup.
    /// <para>⭐⭐ TILED (📄 docs/designs/navig-2/Navigation_Design_v2_0.md §14 "P2 as built"): the world is cut into
    /// <see cref="TileMetres"/> squares on a grid anchored at the world origin; INFANTRY tiles touching a
    /// <paramref name="fineAreas"/> rectangle bake at <see cref="FineCellSize"/>, every other tile at <see cref="CoarseCellSize"/>;
    /// the tiles bake in parallel, and a tile whose inputs are already in <see cref="Cache"/> is not baked at all.</para>
    /// </summary>
    /// <param name="verts">
    /// Flat vertex array in navmesh-query space: <c>[x0, y0, z0, x1, y1, z1, …]</c>.
    /// RECAST space (Y-up): X=East, Y=up, Z=North — not engine (Z-up) space; see the class remarks.
    /// </param>
    /// <param name="indices">
    /// Flat triangle index array: <c>[i0, i1, i2, …]</c> (one triangle per 3 elements).
    /// </param>
    /// <param name="layerMask">Which layers to bake (default: Infantry + Vehicle).</param>
    /// <param name="doorways">Doorway volumes marked with their own area (Stage 5c).</param>
    /// <param name="fineAreas">Where infantry tiles bake fine (building footprints — <see cref="RecastNavmeshFactory"/>).</param>
    /// <returns>
    /// Dictionary mapping each requested layer bit to its baked <see cref="DtNavMesh"/>.
    /// Layers for which baking produced no polygons are omitted.
    /// </returns>
    /// <exception cref="ArgumentException">If <paramref name="verts"/> or <paramref name="indices"/> are invalid.</exception>
    public Dictionary<NavLayerMask, DtNavMesh> Bake(
        float[]    verts,
        int[]      indices,
        NavLayerMask layerMask = NavLayerMask.Infantry | NavLayerMask.Vehicle,
        IReadOnlyList<NavDoorways.Volume>? doorways = null,
        IReadOnlyList<Area>? fineAreas = null)
    {
        if (verts   == null) throw new ArgumentNullException(nameof(verts));
        if (indices == null) throw new ArgumentNullException(nameof(indices));
        if (verts.Length % 3 != 0) throw new ArgumentException("verts length must be a multiple of 3.", nameof(verts));
        if (indices.Length % 3 != 0) throw new ArgumentException("indices length must be a multiple of 3.", nameof(indices));
        CheckTileMetres(Settings);

        return Bake(new ArrayTileTriangles(verts, indices, TileMetres), layerMask, doorways, fineAreas);
    }

    /// <summary>
    /// ⭐ <c>CE-4366</c> (L-4, docs/DESIGN_Scale_Rig.md §5) — the bake from a TILE SOURCE: each tile asks <paramref name="source"/> for the
    /// triangles that can reach it and keeps exactly those the whole-mesh binning kept (same test, same order ⇒ the same tile, the same
    /// cache key). No global mesh and no global Recast input exist, so a 5.5 km terrain at 1 m bakes in per-tile memory.
    /// </summary>
    public Dictionary<NavLayerMask, DtNavMesh> Bake(
        ITileTriangles source,
        NavLayerMask layerMask = NavLayerMask.Infantry | NavLayerMask.Vehicle,
        IReadOnlyList<NavDoorways.Volume>? doorways = null,
        IReadOnlyList<Area>? fineAreas = null)
    {
        if (source == null) throw new ArgumentNullException(nameof(source));
        CheckTileMetres(Settings);
        var sw = Stopwatch.StartNew();

        var layers = new List<NavLayerMask>();
        foreach (NavLayerMask layer in LayerBits)
            if ((layerMask & layer) != 0) layers.Add(layer);
        var result = new Dictionary<NavLayerMask, DtNavMesh>();
        if (!source.TryGetBounds(out var rawMin, out var rawMax) || layers.Count == 0) { LastStats = default; LastKeys = new Dictionary<(NavLayerMask, int, int), NavTileKey>(); return result; }

        // ⭐ The grid: anchored at the world origin, so tile (x, z) is the same square in every bake (Q71 R7 — the cache key).
        int firstX = (int)MathF.Floor(rawMin.X / TileMetres), firstZ = (int)MathF.Floor(rawMin.Z / TileMetres);
        int tilesX = Math.Max(1, (int)MathF.Floor(rawMax.X / TileMetres) - firstX + 1);
        int tilesZ = Math.Max(1, (int)MathF.Floor(rawMax.Z / TileMetres) - firstZ + 1);

        // Each tile's triangles: every triangle reaching into the tile or its widest border (what any layer's bake may rasterise).
        float margin = 0f;
        foreach (var layer in layers)
        {
            var p = Settings.For(layer);
            margin = Math.Max(margin, RcConfig.CalcBorder(p.AgentRadius, Settings.CoarseCellSize) * Settings.CoarseCellSize);
            margin = Math.Max(margin, RcConfig.CalcBorder(p.AgentRadius, Settings.FineCellSize) * Settings.FineCellSize);
        }
        var volumes = doorways ?? Array.Empty<NavDoorways.Volume>();
        // ⭐ CE-4623 AB-6 — the jump links FILED by the tile of their start (a connection is stored by the tile that holds its start)
        Dictionary<long, List<JumpLinks.Link>>? linksByTile = null;
        if (JumpLinkList is { Count: > 0 } jl)
        {
            linksByTile = new Dictionary<long, List<JumpLinks.Link>>();
            foreach (var l in jl)
            {
                long key = ((long)(int)MathF.Floor(l.X0 / TileMetres) << 32) | (uint)(int)MathF.Floor(l.Z0 / TileMetres);
                if (!linksByTile.TryGetValue(key, out var list)) linksByTile[key] = list = new List<JumpLinks.Link>();
                list.Add(l);
            }
        }
        // ⭐ CE-4369 (L-7) — each volume's box once, and the volumes FILED BY TILE (in their own order, so a tile's list — and its hash — is
        //   the one the plain scan gave). 📐 scale-1 with its woods: ≈ 24 000 volumes × 106 260 tiles scanned per load made the WARM load's
        //   navmesh step 80 s (every tile from the cache).
        float pad = margin + Settings.VolumeReachMetres;
        byte[] settingsKey = Settings.KeyBytes();   // ⭐ CE-5096 — once per bake; empty for the default
        var volumeBox = new (float X0, float Z0, float X1, float Z1)[volumes.Count];
        var volumesByTile = new List<int>?[tilesX * tilesZ];
        for (int vi = 0; vi < volumes.Count; vi++)
        {
            var d = volumes[vi];
            float vx0 = float.MaxValue, vz0 = float.MaxValue, vx1 = float.MinValue, vz1 = float.MinValue;
            for (int k = 0; k + 2 < d.Verts.Length; k += 3)
            {
                vx0 = MathF.Min(vx0, d.Verts[k]); vx1 = MathF.Max(vx1, d.Verts[k]);
                vz0 = MathF.Min(vz0, d.Verts[k + 2]); vz1 = MathF.Max(vz1, d.Verts[k + 2]);
            }
            volumeBox[vi] = (vx0, vz0, vx1, vz1);
            // ⭐ CE-3830 — a carve refresh (OnlyWhere) files only the volumes that can reach one of its tiles: 📐 coast's band volumes filed over the whole world were most of a
            //   refresh's 21 MB, for 8 tiles
            if (OnlyWhere != null && !VolumeMeetsOnly(vx0 - pad, vz0 - pad, vx1 + pad, vz1 + pad)) continue;
            int bx0 = Math.Max(0, (int)MathF.Floor((vx0 - pad) / TileMetres) - 1 - firstX), bx1 = Math.Min(tilesX - 1, (int)MathF.Floor((vx1 + pad) / TileMetres) + 1 - firstX);
            int bz0 = Math.Max(0, (int)MathF.Floor((vz0 - pad) / TileMetres) - 1 - firstZ), bz1 = Math.Min(tilesZ - 1, (int)MathF.Floor((vz1 + pad) / TileMetres) + 1 - firstZ);
            for (int bz = bz0; bz <= bz1; bz++)
                for (int bx = bx0; bx <= bx1; bx++)
                    (volumesByTile[bz * tilesX + bx] ??= new List<int>()).Add(vi);
        }

        // per tile (row-major) and layer: the baked data (null = no walkable polygon) — filled in parallel, one tile per task
        var baked = new DtMeshData?[tilesX * tilesZ, layers.Count];
        var present = new bool[tilesX * tilesZ];
        var fineOf = new bool[tilesX * tilesZ, layers.Count];
        int nBaked = 0, fromCache = 0;
        var tileKeys = new System.Collections.Concurrent.ConcurrentDictionary<long, ulong>();
        var allKeys = new System.Collections.Concurrent.ConcurrentDictionary<(NavLayerMask, int, int), NavTileKey>();
        int reused = 0, gathered = 0;
        // ⭐ O-7 A — a tile is "clean" when its widest reach (the gather margin, the doorway/hash margin, the fine-area margin) meets no dirty rectangle
        float reach = Math.Max(margin + Settings.VolumeReachMetres, Settings.FineMarginMetres);
        bool useDirty = Dirty != null && Previous != null && Cache != null;
        // ⭐⭐ CE-5094 (sparse terrain B3 ②, §19.5) — a source in a few separate places (a terrain's insets) names them: only the tiles that meet one (grown by the
        //   gather margin) are visited — the 8 km land-mini bakes its two insets' ~3 400 tiles, not the 62 500 between them. Null: every tile of the window, as always.
        int[]? visit = null;
        if (source.Regions is { } regions)
        {
            var mark = new bool[tilesX * tilesZ];
            int n = 0;
            foreach (var (rx0, rz0, rx1, rz1) in regions)
            {
                int bx0 = Math.Max(0, (int)MathF.Floor((rx0 - margin) / TileMetres) - firstX), bx1 = Math.Min(tilesX - 1, (int)MathF.Floor((rx1 + margin) / TileMetres) - firstX);
                int bz0 = Math.Max(0, (int)MathF.Floor((rz0 - margin) / TileMetres) - firstZ), bz1 = Math.Min(tilesZ - 1, (int)MathF.Floor((rz1 + margin) / TileMetres) - firstZ);
                for (int bz = bz0; bz <= bz1; bz++)
                    for (int bx = bx0; bx <= bx1; bx++)
                        if (!mark[bz * tilesX + bx]) { mark[bz * tilesX + bx] = true; n++; }
            }
            visit = new int[n];
            for (int ti = 0, k = 0; ti < mark.Length; ti++) if (mark[ti]) visit[k++] = ti;   // row-major: the same order as the whole window's
        }
        int tileCount = visit?.Length ?? tilesX * tilesZ, tilesDone = 0;
        // ⭐ CE-5109 (terrain) (aero's NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness) — at most one worker per core: the tiles are CPU-bound, so more workers bake no faster,
        //   and an unbounded Parallel.For floods the thread pool — 📐 a first-use airfield import (55 778 tiles) left OTHER pool work unrun for up to 63 s (the load's
        //   own detail moved every ≤ 3 s), so whatever relays a load's progress through the pool fell silent past the harness's 30 s and the run was void
        var parallel = new ParallelOptions { CancellationToken = Cancel, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) };
        // ⭐ O-7 — where the time of a bake goes: thread-time per stage (Stopwatch ticks, Interlocked), the parallel section's and the assembly's wall time. Allocation-free.
        long tGather = 0, tHash = 0, tCache = 0, tBake = 0;
        long parallelStart = System.Diagnostics.Stopwatch.GetTimestamp();
        // ⭐ the warm-load gather (zones → terrain handoff item 1): each worker thread's buffers, reused tile after tile — ⛔ before, every tile allocated its gather,
        //   clip and hash buffers anew (📐 sparse-land-mini warm: 3.66 GB per load, ~30 gen-0 + 2–4 gen-2 collections, the gather 16 ms per tile in parallel vs 1–2 alone)
        using var scratch = new ThreadLocal<TileScratch>(() => new TileScratch());
        Parallel.For(0, tileCount, parallel, i =>
        {
            try { BakeOneTile(visit?[i] ?? i); }
            finally
            {
                int done = Interlocked.Increment(ref tilesDone);
                Fdp.Core.LoadProgress.ReportDetail("navmesh", done, tileCount);   // ⭐ CE-11038 — the step's text moves while the tiles come (a warm load is ~34 s on 59 834 tiles)
                if (Progress != null && (done % 256 == 0 || done == tileCount)) Progress(done, tileCount);
            }
        });

        bool VolumeMeetsOnly(float x0, float z0, float x1, float z1)
        {
            float r = Math.Max(margin + Settings.VolumeReachMetres, Settings.FineMarginMetres) + TileMetres;   // a tile the volume can reach, and that tile's own reach
            foreach (var (mn, mx) in OnlyWhere!)
                if (mn.X - r <= x1 && mx.X + r >= x0 && mn.Y - r <= z1 && mx.Y + r >= z0) return true;
            return false;
        }

        bool MeetsAny(IReadOnlyList<(System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)> rects, int ax, int az, float r)
        {
            float x0 = ax * TileMetres - r, z0 = az * TileMetres - r, x1 = (ax + 1) * TileMetres + r, z1 = (az + 1) * TileMetres + r;
            foreach (var (mn, mx) in rects)
                if (mn.X <= x1 && mx.X >= x0 && mn.Y <= z1 && mx.Y >= z0) return true;
            return false;
        }

        bool MeetsDirty(int ax, int az, float r)
        {
            float x0 = ax * TileMetres - r, z0 = az * TileMetres - r, x1 = (ax + 1) * TileMetres + r, z1 = (az + 1) * TileMetres + r;
            foreach (var (mn, mx) in Dirty!)
                if (mn.X <= x1 && mx.X >= x0 && mn.Y <= z1 && mx.Y >= z0) return true;
            return false;
        }

        // the tile as it was: every layer's previous key through the cache (a fresh copy of the bytes); false (nothing recorded) when a key is missing or its bytes are gone
        bool TryReuse(int ti, int ax, int az)
        {
            var keys = new NavTileKey[layers.Count]; var data = new DtMeshData?[layers.Count];
            for (int li = 0; li < layers.Count; li++)
            {
                if (!Previous!.TryGetValue((layers[li], ax, az), out keys[li])) return false;
                if (keys[li].Hash == EmptyLayerHash) { data[li] = null; continue; }   // ⭐ CE-3828 — the layer had no triangles here: still none (the tile is clean)
                long c0 = System.Diagnostics.Stopwatch.GetTimestamp();
                bool hit = Cache!.TryGet(keys[li], Seed, out data[li]);
                Interlocked.Add(ref tCache, System.Diagnostics.Stopwatch.GetTimestamp() - c0);
                if (!hit) return false;
            }
            bool anyLayer = false;
            for (int li = 0; li < layers.Count; li++) anyLayer |= keys[li].Hash != EmptyLayerHash;
            if (anyLayer) present[ti] = true;   // ⭐ CE-3828 — a wholly empty tile stays absent, as a bake leaves it
            for (int li = 0; li < layers.Count; li++)
            {
                if (keys[li].Hash == EmptyLayerHash) { allKeys[(layers[li], ax, az)] = keys[li]; continue; }   // ⭐ CE-3828 — as the bake records it: a key, no tile, no fold
                baked[ti, li] = data[li];
                fineOf[ti, li] = layers[li] == NavLayerMask.Infantry && fineAreas != null && TouchesAny(fineAreas, ax, az);
                allKeys[(layers[li], ax, az)] = keys[li];
                ulong kh = 1469598103934665603UL ^ (ulong)(int)layers[li];
                foreach (char ch in keys[li].Hash) { kh ^= ch; kh *= 1099511628211UL; }
                tileKeys.AddOrUpdate(((long)ax << 32) | (uint)az, kh, (_, old) => old ^ kh);
                Interlocked.Increment(ref reused);
            }
            return true;
        }

        void BakeOneTile(int ti)
        {
            int tx = ti % tilesX, tz = ti / tilesX;
            int ax = firstX + tx, az = firstZ + tz;
            Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — the load advances (docs/DESIGN_Cluster_Load_Phase.md §12)
            if (OnlyWhere != null && !MeetsAny(OnlyWhere, ax, az, reach)) return;   // ⭐ CE-3829 — a carve refresh bakes only the tiles its hulls reach
            if (useDirty && !MeetsDirty(ax, az, reach) && TryReuse(ti, ax, az)) return;
            if (ReuseOnly) { Missed = true; return; }
            long g0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Interlocked.Increment(ref gathered);
            var sc = scratch.Value!;
            bool anyTriangles = TileTriangles(source, ax, az, firstX, firstZ, tilesX, tilesZ, margin, sc.Gv, sc.Gi, sc.Tv, sc.Ti);
            // ⭐ CE-3824 — the infantry layer's own triangles: the tile's, then the second source's (the band water) appended — the tile's own when it adds none
            bool extra = false, anyInfantry = anyTriangles;
            if (InfantryExtra != null && layers.Contains(NavLayerMask.Infantry)
                && TileTriangles(InfantryExtra, ax, az, firstX, firstZ, tilesX, tilesZ, margin, sc.Gv, sc.Gi, sc.Ev, sc.Ei))
            {
                sc.Iv.Clear(); sc.Iv.AddRange(sc.Tv); sc.Iv.AddRange(sc.Ev);
                sc.Ii.Clear(); sc.Ii.AddRange(sc.Ti);
                int vb = sc.Tv.Count / 3;
                for (int k = 0; k < sc.Ei.Count; k++) sc.Ii.Add(sc.Ei[k] + vb);
                extra = anyInfantry = true;
            }
            // ⭐ CE-3844 (VW-2) — the vehicle layer's own triangles: the tile's, then the band's bed appended — the tile's own when it adds none (the thread's buffers, as above)
            bool vehicleExtra = false, anyVehicle = anyTriangles;
            if (VehicleExtra != null && layers.Contains(NavLayerMask.Vehicle)
                && TileTriangles(VehicleExtra, ax, az, firstX, firstZ, tilesX, tilesZ, margin, sc.Gv, sc.Gi, sc.Bv, sc.Bi))
            {
                sc.Vv.Clear(); sc.Vv.AddRange(sc.Tv); sc.Vv.AddRange(sc.Bv);
                sc.Vi.Clear(); sc.Vi.AddRange(sc.Ti);
                int vb = sc.Tv.Count / 3;
                for (int k = 0; k < sc.Bi.Count; k++) sc.Vi.Add(sc.Bi[k] + vb);
                vehicleExtra = anyVehicle = true;
            }
            Interlocked.Add(ref tGather, System.Diagnostics.Stopwatch.GetTimestamp() - g0);
            if (!anyTriangles && !anyInfantry && !anyVehicle)
            {
                // ⭐⭐ CE-3828 — a tile with no triangles for ANY layer (📐 coast: ~5 600 of 11 326 — the open sea, beyond the band) is recorded EMPTY for every layer, so a dirty
                //   rebuild reuses it instead of gathering it again (⛔ before: every rebuild re-gathered them — most of its gather time: infantry 1.8 s, vehicle 6.8–8.1 s thread)
                if (Cache != null) for (int li = 0; li < layers.Count; li++) allKeys[(layers[li], ax, az)] = new NavTileKey(layers[li], ax, az, EmptyLayerHash);
                return;
            }
            present[ti] = true;
            // ⭐ CE-4366 — the Recast input (its chunky index) only when a layer must really bake: a warm load hashes and hits
            var tileVolumes = sc.Volumes;
            tileVolumes.Clear();
            // ⭐ Buildings Stage 5c — each doorway's spans get their own area (the mesh is baked with every door OPEN; the query filter
            //   judges those polygons by the door's live state, §3j "5c"). Only the volumes that can reach this tile (+ the hash's 3 m).
            float px = margin + Settings.VolumeReachMetres;
            float x0 = ax * TileMetres - px, z0 = az * TileMetres - px, x1 = (ax + 1) * TileMetres + px, z1 = (az + 1) * TileMetres + px;
            if (volumesByTile[ti] is { } filed)
                foreach (int vi in filed)
                {
                    var (vx0, vz0, vx1, vz1) = volumeBox[vi];
                    if (vx0 > x1 || vx1 < x0 || vz0 > z1 || vz1 < z0) continue;   // the exact test, as before
                    tileVolumes.Add(volumes[vi]);
                }
            // ⭐ CE-3844 (VW-3) — the volumes are filed PER LAYER: a layer-tagged one (the band's water: infantry; the vehicle's water: vehicle) marks its own layer only. A tile with no tagged
            //   volume keeps ONE list for every layer (and so the key it always had); with one, each layer gets its own list, geometry provider and key.
            bool tagged = false;
            foreach (var d in tileVolumes) if (d.Layers != 0) { tagged = true; break; }
            List<NavDoorways.Volume> VolumesFor(NavLayerMask layer)   // the thread's one list, refilled per layer (a layer's volumes are used up before the next layer's)
            {
                if (!tagged) return tileVolumes;
                var only = sc.LayerVolumes;
                only.Clear();
                foreach (var d in tileVolumes) if (d.Marks(layer)) only.Add(d);
                return only;
            }
            RcSampleInputGeomProvider? geom = null, infantryGeom = null;
            for (int li = 0; li < layers.Count; li++)
            {
                var layer = layers[li];
                // ⭐ CE-3824 — this layer's triangles (the infantry layer's carry the second source); none ⇒ no tile for this layer
                bool infantry = layer == NavLayerMask.Infantry, vehicle = layer == NavLayerMask.Vehicle;
                var lvList = infantry && extra ? sc.Iv : vehicle && vehicleExtra ? sc.Vv : sc.Tv;
                var liList = infantry && extra ? sc.Ii : vehicle && vehicleExtra ? sc.Vi : sc.Ti;
                ReadOnlySpan<float> lv = CollectionsMarshal.AsSpan(lvList); ReadOnlySpan<int> lidx = CollectionsMarshal.AsSpan(liList);
                var layerVolumes = VolumesFor(layer);
                if (lidx.Length == 0)
                {
                    // ⭐⭐ CE-3828 — the layer has NO triangles in this tile (📐 coast: the 1 130 band-water tiles — the band is the infantry layer's alone): record that it is EMPTY,
                    //   so a dirty rebuild reuses the tile (TryReuse needs every layer's previous key). ⛔ Before, the vehicle layer had no key there, and a combined
                    //   infantry + vehicle rebuild re-gathered, re-hashed and re-read those 1 130 tiles every time (2.1 s / ~720 MB on coast, CE-3823's measurement)
                    if (Cache != null) allKeys[(layer, ax, az)] = new NavTileKey(layer, ax, az, EmptyLayerHash);
                    continue;
                }
                bool fine = layer == NavLayerMask.Infantry && fineAreas != null && TouchesAny(fineAreas, ax, az);
                fineOf[ti, li] = fine;
                var p = Settings.For(layer);
                float cs = fine ? Settings.FineCellSize : Settings.CoarseCellSize;
                TileYRange(lv, lidx, p, out float yMin, out float yMax);
                List<JumpLinks.Link>? tileLinks = null;   // ⭐ CE-4623 AB-6 — the layers the settings give links (by default the infantry's only)
                if ((Settings.LinkLayers & layer) != 0 && linksByTile != null) linksByTile.TryGetValue(((long)ax << 32) | (uint)az, out tileLinks);
                NavTileKey key = default;
                if (Cache != null)
                {
                    long h0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    key = new NavTileKey(layer, ax, az, HashTile(ref sc.Hash, lv, lidx, layerVolumes, layer, p, cs, ax, az, yMin, yMax, settingsKey, tileLinks));
                    Interlocked.Add(ref tHash, System.Diagnostics.Stopwatch.GetTimestamp() - h0);
                    ulong kh = 1469598103934665603UL ^ (ulong)(int)layer;   // ⭐ CE-4391 — the tile's identity for P3-a, folded over its layers (xor: order-free)
                    foreach (char ch in key.Hash) { kh ^= ch; kh *= 1099511628211UL; }
                    tileKeys.AddOrUpdate(((long)ax << 32) | (uint)az, kh, (_, old) => old ^ kh);
                    allKeys[(layer, ax, az)] = key;
                    long c0 = System.Diagnostics.Stopwatch.GetTimestamp();
                    bool cached = Cache.TryGet(key, Seed, out var hit);
                    Interlocked.Add(ref tCache, System.Diagnostics.Stopwatch.GetTimestamp() - c0);
                    if (cached) { baked[ti, li] = hit; Interlocked.Increment(ref fromCache); continue; }
                }
                long b0 = System.Diagnostics.Stopwatch.GetTimestamp();
                // ⭐ CE-3844 — one provider shared only by layers with the SAME triangles and the SAME volumes (⛔ before: infantry's was shared with the vehicle's whenever it had no extra triangles)
                RcSampleInputGeomProvider? own = null;
                bool shares = !tagged && ReferenceEquals(lvList, sc.Tv);
                ref var g = ref (shares ? ref geom : ref own);
                if (!shares && infantry && !tagged) g = ref infantryGeom;
                if (g == null)
                {
                    g = new RcSampleInputGeomProvider(lvList.ToArray(), liList.ToArray());   // the Recast input owns its arrays: only for a tile that must really bake
                    foreach (var d in layerVolumes) g.AddConvexVolume(d.Verts, d.MinY, d.MaxY, new RcAreaModification(d.Area));   // ⭐ CE-4369 — a door or a wood
                }
                var data = BakeTile(g, p, cs, ax, az, yMin, yMax, tileLinks);
                baked[ti, li] = data;
                Interlocked.Increment(ref nBaked);
                if (Cache != null) Cache.Put(key, data);   // an EMPTY tile is cached too (null)
                Interlocked.Add(ref tBake, System.Diagnostics.Stopwatch.GetTimestamp() - b0);
            }
        }

        long parallelTicks = System.Diagnostics.Stopwatch.GetTimestamp() - parallelStart;
        if (OnlyWhere != null)
        {
            // ⭐ CE-3829 — the carve's tiles, no mesh assembled: (layer, ax, az) → data (null = the tile is now empty)
            var only = new List<(NavLayerMask Layer, int Ax, int Az, DtMeshData? Data)>();
            for (int ti = 0; ti < tilesX * tilesZ; ti++)
            {
                int ax = firstX + ti % tilesX, az = firstZ + ti / tilesX;
                if (!MeetsAny(OnlyWhere, ax, az, reach)) continue;
                for (int li = 0; li < layers.Count; li++) only.Add((layers[li], ax, az, baked[ti, li]));
            }
            LastOnlyTiles = only;
            LastStats = new BakeStats(only.Count, 0, nBaked, fromCache, sw.ElapsedMilliseconds);
            return result;
        }
        // the work in the old order (layer, then row-major tiles) for Assemble
        var work = new List<(NavLayerMask Layer, int Tx, int Tz, bool Fine)>();
        var tiles = new List<DtMeshData?>();
        int fineCount = 0;
        for (int li = 0; li < layers.Count; li++)
            for (int ti = 0; ti < tilesX * tilesZ; ti++)
            {
                if (!present[ti]) continue;
                work.Add((layers[li], ti % tilesX, ti / tilesX, fineOf[ti, li]));
                tiles.Add(baked[ti, li]);
                if (fineOf[ti, li]) fineCount++;
            }
        var tileArray = tiles.ToArray();
        long assembleStart = System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var layer in layers)
        {
            var p = Settings.For(layer);
            var mesh = Assemble(layer, work, tileArray);
            if (mesh != null)
            {
                result[layer] = mesh;
                _bakedParams[layer] = p;
            }
        }
        static long Ms(long ticks) => ticks * 1000L / System.Diagnostics.Stopwatch.Frequency;
        LastStats = new BakeStats(work.Count, fineCount, nBaked, fromCache, sw.ElapsedMilliseconds,
            Ms(tGather), Ms(tHash), Ms(tCache), Ms(tBake), Ms(parallelTicks), Ms(System.Diagnostics.Stopwatch.GetTimestamp() - assembleStart), reused, gathered, tileCount);
        LastTileKeys = tileKeys;
        LastKeys = allKeys;
        return result;
    }

    /// <summary>
    /// The triangles of absolute tile (<paramref name="ax"/>, <paramref name="az"/>): of the source's candidates, those whose x/z box reaches
    /// into the tile grown by <paramref name="margin"/> — the whole-mesh binning's own test (same arithmetic, same clamps, same order), copied
    /// into compact arrays (three fresh vertices per triangle). False when none.
    /// </summary>
    private bool TileTriangles(ITileTriangles source, int ax, int az, int firstX, int firstZ, int tilesX, int tilesZ, float margin,
                               List<float> cv, List<int> ci, List<float> ov, List<int> oi)
    {
        int tx = ax - firstX, tz = az - firstZ;
        cv.Clear(); ci.Clear(); ov.Clear(); oi.Clear();
        source.Gather(ax * TileMetres - margin, az * TileMetres - margin, (ax + 1) * TileMetres + margin, (az + 1) * TileMetres + margin, cv, ci);
        for (int t = 0; t + 2 < ci.Count; t += 3)
        {
            float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
            for (int k = 0; k < 3; k++)
            {
                int b = ci[t + k] * 3;
                minX = MathF.Min(minX, cv[b]); maxX = MathF.Max(maxX, cv[b]);
                minZ = MathF.Min(minZ, cv[b + 2]); maxZ = MathF.Max(maxZ, cv[b + 2]);
            }
            int tx0 = Math.Max(0, (int)MathF.Floor((minX - margin) / TileMetres) - firstX);
            int tx1 = Math.Min(tilesX - 1, (int)MathF.Floor((maxX + margin) / TileMetres) - firstX);
            int tz0 = Math.Max(0, (int)MathF.Floor((minZ - margin) / TileMetres) - firstZ);
            int tz1 = Math.Min(tilesZ - 1, (int)MathF.Floor((maxZ + margin) / TileMetres) - firstZ);
            if (tx < tx0 || tx > tx1 || tz < tz0 || tz > tz1) continue;
            for (int k = 0; k < 3; k++)
            {
                int b = ci[t + k] * 3;
                oi.Add(ov.Count / 3);
                ov.Add(cv[b]); ov.Add(cv[b + 1]); ov.Add(cv[b + 2]);
            }
        }
        return oi.Count > 0;
    }

    private static void CheckTileMetres(NavmeshBakeSettings s)
    {
        static bool Multiple(float t, float cs) => MathF.Abs(t / cs - MathF.Round(t / cs)) < 1e-3f;
        float t = s.TileMetres;
        if (t <= 0f || !Multiple(t, s.CoarseCellSize) || !Multiple(t, s.FineCellSize))
            throw new ArgumentException(FormattableString.Invariant($"TileMetres {t} must be a positive multiple of {s.CoarseCellSize} and {s.FineCellSize}."));
    }

    private bool TouchesAny(IReadOnlyList<Area> areas, int ax, int az)
    {
        float x0 = ax * TileMetres - Settings.FineMarginMetres, z0 = az * TileMetres - Settings.FineMarginMetres;
        float x1 = (ax + 1) * TileMetres + Settings.FineMarginMetres, z1 = (az + 1) * TileMetres + Settings.FineMarginMetres;
        foreach (var a in areas)
            if (a.MinX < x1 && a.MaxX > x0 && a.MinZ < z1 && a.MaxZ > z0) return true;
        return false;
    }

    /// <summary>
    /// The tile's vertical extent: its own triangles, padded (below for the ground voxels, above by the agent height so open spans
    /// pass the walkable-height test), SNAPPED to the cell-height lattice — so neighbouring tiles quantise heights the
    /// same way, and the extent depends on the tile's geometry only (never on a far-away hill: the cache key stays local).
    /// </summary>
    private void TileYRange(ReadOnlySpan<float> v, ReadOnlySpan<int> idx, LayerParams p, out float yMin, out float yMax)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        for (int t = 0; t + 2 < idx.Length; t += 3)
            for (int k = 0; k < 3; k++)
            {
                float y = v[idx[t + k] * 3 + 1];
                lo = MathF.Min(lo, y); hi = MathF.Max(hi, y);
            }
        float ch = Settings.CellHeight, pad = Settings.HeightPadMetres;
        yMin = MathF.Floor((lo - pad) / ch) * ch;
        yMax = MathF.Ceiling((hi + p.AgentHeight + pad) / ch) * ch;
    }

    /// <summary>
    /// The content key of one tile: everything its bake reads — the bake format, the layer and its params, the cell, the tile's
    /// place and vertical extent, its triangles and the doorway volumes over it. Equal key ⇔ the same tile.
    /// </summary>
    private string HashTile(ref byte[] buffer, ReadOnlySpan<float> v, ReadOnlySpan<int> idx, List<NavDoorways.Volume> volumes, NavLayerMask layer, LayerParams p,
        float cs, int ax, int az, float yMin, float yMax, byte[] settingsKey, List<JumpLinks.Link>? links = null)
    {
        // ⭐ CE-4366 — the same byte stream as before (so every cached tile keeps its key), built in one buffer and hashed ONCE: four bytes
        //   per interop call made hashing the warm load's biggest cost (scale-1: 105 800 tiles)
        int n4 = 14 + idx.Length * 3 + volumes.Count * 64;
        if (buffer.Length < n4 * 4) buffer = new byte[Math.Max(n4 * 4, buffer.Length * 2)];   // ⭐ the thread's buffer, grown never shrunk
        var bytes = buffer;
        int at = 0;
        void Grow() { if (at + 4 > bytes.Length) Array.Resize(ref bytes, bytes.Length * 2); }
        void F(float f) { Grow(); BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(at), f); at += 4; }
        void I(int n) { Grow(); BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(at), n); at += 4; }

        I(BakeFormat); I((int)layer); I(ax); I(az);
        F(TileMetres); F(cs); F(Settings.CellHeight); F(yMin); F(yMax);
        F(p.AgentRadius); F(p.AgentHeight); F(p.MaxSlope); F(p.MaxStepHeight);
        I(idx.Length / 3);
        for (int t = 0; t + 2 < idx.Length; t += 3)
            for (int k = 0; k < 3; k++)
            {
                int b = idx[t + k] * 3;
                F(v[b]); F(v[b + 1]); F(v[b + 2]);
            }
        float r = Settings.VolumeReachMetres;
        float x0 = ax * TileMetres - r, z0 = az * TileMetres - r, x1 = (ax + 1) * TileMetres + r, z1 = (az + 1) * TileMetres + r;
        foreach (var vol in volumes)
        {
            float vx0 = float.MaxValue, vz0 = float.MaxValue, vx1 = float.MinValue, vz1 = float.MinValue;
            for (int k = 0; k + 2 < vol.Verts.Length; k += 3)
            {
                vx0 = MathF.Min(vx0, vol.Verts[k]); vx1 = MathF.Max(vx1, vol.Verts[k]);
                vz0 = MathF.Min(vz0, vol.Verts[k + 2]); vz1 = MathF.Max(vz1, vol.Verts[k + 2]);
            }
            if (vx0 > x1 || vx1 < x0 || vz0 > z1 || vz1 < z0) continue;
            foreach (var f in vol.Verts) F(f);
            F(vol.MinY); F(vol.MaxY); I(new RcAreaModification(vol.Area).Value);   // as AddConvexVolume stored it
        }
        if (links != null)   // ⭐ CE-4623 AB-6 — only a tile WITH links carries them in its key (the stream above is unchanged for every other tile)
        {
            I(0x4B4E4C4A); I(links.Count);
            foreach (var l in links) { F(l.X0); F(l.Y0); F(l.Z0); F(l.X1); F(l.Y1); F(l.Z1); I(l.UserId); if (l.Flag == NavPolyFlags.Ford) { I(l.Flag); I(l.Area); } }   // ⭐ CE-5096 — a ford's gate is in the tile: a tile cached with the link open must not be served
            F(Settings.LinkRadiusMetres);
        }
        if (settingsKey.Length > 0)   // ⭐ CE-5096 — a recipe other than the default is in the key WHOLE (the default adds nothing: its keys are unchanged)
        {
            while (at + settingsKey.Length > bytes.Length) Array.Resize(ref bytes, bytes.Length * 2);
            settingsKey.CopyTo(bytes, at); at += settingsKey.Length;
        }
        buffer = bytes;   // a resize above grew it: keep the bigger one
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(bytes.AsSpan(0, at), digest);
        return Convert.ToHexString(digest[..12]);
    }

    /// <summary>One worker thread's buffers for a bake's tiles (gather, clip, the infantry layer's joined copy, the doorway volumes, the key's bytes).</summary>
    private sealed class TileScratch
    {
        public readonly List<float> Gv = new(), Tv = new(), Ev = new(), Iv = new(), Bv = new(), Vv = new();   // gather · the tile's · infantry extra / joined · vehicle extra / joined
        public readonly List<int> Gi = new(), Ti = new(), Ei = new(), Ii = new(), Bi = new(), Vi = new();
        public readonly List<NavDoorways.Volume> Volumes = new(), LayerVolumes = new();
        public byte[] Hash = new byte[64 * 1024];
    }

    // ── Layer enumeration ────────────────────────────────────────────────────

    private static readonly NavLayerMask[] LayerBits = {
        NavLayerMask.Infantry,
        NavLayerMask.Vehicle,
        NavLayerMask.Naval,
        NavLayerMask.Air,
        NavLayerMask.Ship,   // ⭐ CE-13128
    };

    // ── Per-layer params lookup ──────────────────────────────────────────────

    /// <summary>The DEFAULT recipe's params for the given single-bit layer (a bake reads its own <see cref="Settings"/>).</summary>
    public static LayerParams GetParams(NavLayerMask layer) => NavmeshBakeSettings.Default.For(layer);

    // ── One tile ─────────────────────────────────────────────────────────────

    /// <summary>
    /// Bakes one tile (absolute tile <paramref name="ax"/>, <paramref name="az"/>) at cell <paramref name="cs"/>; null when it has no
    /// walkable polygon.
    /// <para>
    /// <b>Triangle winding note.</b>
    /// DotRecast determines walkability from the triangle surface normal: surfaces with a
    /// positive Y component (upward-pointing normal) are walkable.  For a flat horizontal
    /// quad at Y=0 in navmesh-query space (X=East, Y=Up, Z=North), the vertices must be
    /// wound counter-clockwise when viewed from above (i.e., index order 0,2,1 not 0,1,2).
    /// The <see cref="ISceneGeometrySource"/> implementations are responsible for delivering
    /// correctly-wound geometry; this baker does not alter winding.
    /// </para>
    /// </summary>
    private DtMeshData? BakeTile(IRcInputGeomProvider geom, LayerParams p, float cs, int ax, int az, float yMin, float yMax, List<JumpLinks.Link>? links = null)
    {
        int tileCells = (int)MathF.Round(TileMetres / cs);
        var s = Settings;   // edgeMaxLen and the detail sampling are in metres already
        var cfg = new RcConfig(
            useTiles:          true,
            tileSizeX:         tileCells,
            tileSizeZ:         tileCells,
            borderSize:        RcConfig.CalcBorder(p.AgentRadius, cs),
            // ⭐⭐ CE-3709 (RESUME_Terrain_Underground_Followups.md §2) — MONOTONE, not watershed: a narrow walkable strip (a 1 m stair is ~0.4 m after the 0.3 m
            //   agent erosion, 2–3 fine voxels) was DROPPED by the watershed partition on one tile at some alignments — 📐 house-2f's stair across the y = 72
            //   seam lost its whole lower part in the south tile at origin y 67.15 / 67.20 (x 30), so no route reached the first floor. Monotone keeps it at all
            //   123 alignments tested (BuildingNavTests.CE3709_*), the navigation and terrain suites unchanged (1173 / 1175, the 2 reds are CE-3706), the bake faster.
            //   Tried and rejected: minRegionArea 0, a border + 8 voxels, a tighter contour error (0.5), the layers partition — none kept the strip.
            partition:         s.Partition,
            cellSize:          cs,
            cellHeight:        s.CellHeight,
            agentMaxSlope:     p.MaxSlope,
            agentHeight:       p.AgentHeight,
            agentRadius:       p.AgentRadius,
            agentMaxClimb:     p.MaxStepHeight,
            minRegionArea:     s.MinRegionM2,
            mergeRegionArea:   s.MergeRegionM2,
            edgeMaxLen:        s.EdgeMaxLength,
            edgeMaxError:      s.EdgeMaxError,
            vertsPerPoly:      6,
            detailSampleDist:  s.DetailSampleDistance,
            detailSampleMaxError: s.DetailSampleMaxError,
            filterLowHangingObstacles: s.FilterLowHangingObstacles,
            filterLedgeSpans:          s.FilterLedgeSpans,
            filterWalkableLowHeightSpans: s.FilterWalkableLowHeightSpans,
            walkableAreaMod:   new RcAreaModification(RcAreaModification.RC_AREA_FLAGS_MASK),
            buildMeshDetail:   true);

        // The tile's square is (ax, az) on the origin-anchored grid: hand Recast that tile's corner as the bounds origin, tile 0,0.
        var bmin = new RcVec3f(ax * TileMetres, yMin, az * TileMetres);
        var bmax = new RcVec3f((ax + 1) * TileMetres, yMax, (az + 1) * TileMetres);
        var r = new RcBuilder().BuildTile(geom, cfg, bmin, bmax, 0, 0, new RcAtomicInteger(0), 1, false);
        var polyMesh = r.Mesh;
        if (polyMesh == null || polyMesh.npolys == 0) return null;
        var detailMesh = r.MeshDetail;

        var @params = new DtNavMeshCreateParams
        {
            verts      = polyMesh.verts,
            vertCount  = polyMesh.nverts,
            polys      = polyMesh.polys,
            polyAreas  = polyMesh.areas,
            polyCount  = polyMesh.npolys,
            nvp        = polyMesh.nvp,
        };
        // DtQueryDefaultFilter's default includeFlags = 0xFFFF; if polyFlags[i] == 0,
        // PassFilter returns false and FindNearestPoly silently skips that polygon.
        // Mark every polygon with flag 1 (walkable) so queries work out of the box.
        var flags = new int[polyMesh.npolys];
        Array.Fill(flags, 1);
        @params.polyFlags = flags;   // NavPolyFlags.Walk
        if (links is { Count: > 0 })
        {
            // ⭐ CE-4623 AB-6 — the jump links whose start is in this tile: both ways, flag Jump (excluded by every filter but a jumper's)
            int n = links.Count;
            var verts = new float[n * 6]; var rad = new float[n]; var lf = new int[n]; var la = new int[n]; var ld = new int[n]; var lu = new int[n];
            for (int i = 0; i < n; i++)
            {
                var l = links[i];
                verts[i * 6 + 0] = l.X0; verts[i * 6 + 1] = l.Y0; verts[i * 6 + 2] = l.Z0;
                verts[i * 6 + 3] = l.X1; verts[i * 6 + 4] = l.Y1; verts[i * 6 + 5] = l.Z1;
                rad[i] = s.LinkRadiusMetres; lf[i] = l.Flag; la[i] = l.Area;   // Recast's walkable area (RC_WALKABLE_AREA); ⭐ CE-3853 — a ford link's depth band
                ld[i] = l.OneWay ? 0 : 1; lu[i] = l.UserId;   // ⭐ CE-3742 — a climb's out and in are two one-way links
            }
            @params.offMeshConVerts = verts; @params.offMeshConRad = rad; @params.offMeshConFlags = lf; @params.offMeshConAreas = la;
            @params.offMeshConDir = ld; @params.offMeshConUserID = lu; @params.offMeshConCount = n;
        }

        // Detail mesh (used for height lookups).
        if (detailMesh != null)
        {
            @params.detailMeshes     = detailMesh.meshes;
            @params.detailVerts      = detailMesh.verts;
            @params.detailVertsCount = detailMesh.nverts;
            @params.detailTris       = detailMesh.tris;
            @params.detailTriCount   = detailMesh.ntris;
        }

        @params.walkableHeight = p.AgentHeight;
        @params.walkableRadius = p.AgentRadius;
        @params.walkableClimb  = p.MaxStepHeight;
        @params.bmin           = polyMesh.bmin;
        @params.bmax           = polyMesh.bmax;
        @params.cs             = cfg.Cs;
        @params.ch             = cfg.Ch;
        @params.buildBvTree    = true;
        @params.tileX          = ax;   // ⭐ ABSOLUTE: the mesh's origin is the world origin, so a cached tile fits any bake
        @params.tileZ          = az;

        return DtNavMeshBuilder.CreateNavMeshData(@params);
    }

    /// <summary>One layer's tiles into one Detour mesh (origin = the world origin; tiles carry absolute coordinates).</summary>
    private DtNavMesh? Assemble(NavLayerMask layer, List<(NavLayerMask Layer, int Tx, int Tz, bool Fine)> work, DtMeshData?[] tiles)
    {
        int count = 0, maxPolys = 1;
        for (int i = 0; i < work.Count; i++)
            if (work[i].Layer == layer && tiles[i] != null) { count++; maxPolys = Math.Max(maxPolys, tiles[i]!.header.polyCount); }
        if (count == 0) return null;

        var prm = new DtNavMeshParams
        {
            orig = RcVec3f.Zero, tileWidth = TileMetres, tileHeight = TileMetres, maxTiles = count, maxPolys = maxPolys,
        };
        var nav = new DtNavMesh();
        if (nav.Init(prm, 6).Failed()) return null;
        for (int i = 0; i < work.Count; i++)
            if (work[i].Layer == layer && tiles[i] != null && nav.AddTile(tiles[i]!, 0, 0, out _).Failed()) return null;
        return nav;
    }
}
