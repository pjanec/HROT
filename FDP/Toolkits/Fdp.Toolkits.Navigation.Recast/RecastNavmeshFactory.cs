using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐ <b>The terrain world as Recast input</b> — <see cref="TerrainWorldMesh"/> (engine, Z-up) swizzled to Recast's
/// Y-up and re-wound so walkable faces point +Y (docs/DESIGN_Terrain_World.md §3, W7: the conversion lives only
/// INSIDE the Recast implementation).
/// <para>⚠ The swizzle <c>(x, y, z) → (x, z, y)</c> is a reflection, so it flips handedness: an engine triangle
/// wound counter-clockwise seen from above would face DOWN in Recast. Every triangle is therefore re-wound.</para>
/// </summary>
public sealed class TerrainWorldGeometrySource : ISceneGeometrySource
{
    private readonly TerrainWorld _world;
    private readonly float _cellSize;

    /// <param name="cellSize">Ground grid cell size; 0 ⇒ <see cref="TerrainWorldMesh.DefaultCellSize"/>.</param>
    public TerrainWorldGeometrySource(TerrainWorld world, float cellSize = 0f)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _cellSize = cellSize;
    }

    public bool TryGetTriangles(out float[] verts, out int[] indices)
    {
        TerrainWorldMesh.Build(_world, out Vector3[] v, out int[] i, _cellSize);
        verts = new float[v.Length * 3];
        for (int k = 0; k < v.Length; k++)
        {
            verts[(k * 3) + 0] = v[k].X;   // east
            verts[(k * 3) + 1] = v[k].Z;   // up
            verts[(k * 3) + 2] = v[k].Y;   // north
        }
        indices = new int[i.Length];
        for (int t = 0; t + 2 < i.Length; t += 3)
        {
            indices[t]     = i[t];
            indices[t + 1] = i[t + 2];      // re-wind: the swizzle mirrored the triangle
            indices[t + 2] = i[t + 1];
        }
        return indices.Length > 0;
    }
}

/// <summary>
/// ⭐⭐ <b>W6 — the DotRecast navmesh for a terrain world</b> (docs/DESIGN_Terrain_World.md §4.1). Called OFF the main
/// thread from <c>TerrainResidency.Prepare</c>; the returned provider is published into the node's
/// <see cref="SwitchableNavmeshProvider"/> at commit.
/// <para>⭐⭐ TILED (CE-3111 · CE-1029 · R-218 P2 — 📄 docs/designs/navig-2/Navigation_Design_v2_0.md §14 "P2 as built"): infantry
/// tiles over a building bake at 0.15 m (real 0.8–0.9 m doors pass), everything else at 0.3 m; tiles bake in parallel and come
/// from <see cref="TileCache"/> when their inputs are unchanged — a second load bakes nothing, and <see cref="Rebake"/> after a
/// geometry change bakes only the tiles it touched.</para>
/// </summary>
public sealed class RecastNavmeshFactory : IIncrementalNavmeshFactory, INavmeshCarver
{
    /// <summary>⭐ CE-13037 (V-2) — the jump links and the climb links, in one list (one off-mesh machinery, two flags).</summary>
    private static List<Fdp.Toolkit.Navigation.JumpLinks.Link> JumpAndClimbLinks(Fdp.Toolkit.Terrain.TerrainWorld world, bool shore = false)
    {
        var all = Fdp.Toolkit.Navigation.JumpLinks.For(world);
        all.AddRange(Fdp.Toolkit.Navigation.ClimbLinks.For(world));
        all.AddRange(Fdp.Toolkit.Navigation.LadderLinks.For(world));   // ⭐ CE-3721 — the buildings' ladders (DESIGN_Link_Traversal LT-12)
        all.AddRange(Fdp.Toolkit.Navigation.LiftLinks.For(world));     // ⭐ CE-3615 — the lift cars' stops (underground §7.6a)
        if (shore) all.AddRange(ShoreLinks.For(world));                 // ⭐ CE-3826 — the shore band's steep edges: climb out, drop in (Swimmers R2; opened only by a move that may swim)
        return all;
    }

    /// <summary>The movement layers baked from the GROUND (default: infantry + vehicles). ⭐ CE-13092 — <see cref="NavLayerMask.Naval"/> is never baked from the
    /// ground: see <see cref="NavalDraughtM"/>.</summary>
    /// ⭐ <c>CE-3823</c> — and the boats' layers (<see cref="NavLayerMask.Naval"/>, <see cref="NavLayerMask.Ship"/>, baked from the WATER) only when asked here: the default asks for all four (every
    /// production host — the editor, SimHost, CGF, the importer's prefill, the overlay compiler — plans boats); a factory asked for <see cref="NavLayerMask.Infantry"/> alone bakes no boat layer.
    /// ⛔ Was: the boats' layers baked on every bake whenever the world had water, whatever this said (📐 coast: ~2.4 s / ~1 GB per rebuild of an infantry-only factory).
    public NavLayerMask Layers { get; init; } = NavLayerMask.Infantry | NavLayerMask.Vehicle | NavLayerMask.Naval | NavLayerMask.Ship;

    /// <summary>
    /// ⭐⭐ <c>CE-13092</c> (NV-8, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the boats' layer: whenever the world has water, <see cref="NavLayerMask.Naval"/> is baked
    /// from the water's SURFACE where it is at least this deep (m; <see cref="WaterTileTriangles"/>) — one draught class (patrol boats, landing craft; a deeper hull
    /// checks <c>TerrainWater.DepthAt</c> itself). 0 ⇒ no Naval layer.
    /// </summary>
    public float NavalDraughtM { get; init; } = Fdp.Toolkit.Navigation.NavalClasses.SmallCraftDraughtM;   // ⭐ CE-13128 — was 1.0 (one class)

    /// <summary>⭐ <c>CE-13128</c> (SR-6, §9g NB-3) — the SHIPS' layer (<see cref="NavLayerMask.Ship"/>): baked from the water where it is at least this deep (m),
    /// beside the small craft's. 0 ⇒ no Ship layer.</summary>
    public float ShipDraughtM { get; init; } = Fdp.Toolkit.Navigation.NavalClasses.ShipDraughtM;

    /// <summary>⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1) — bake the shore band's water into the infantry layer (default on). Off only for a rail
    /// that measures the world without it.</summary>
    public bool BandWater { get; init; } = true;

    /// <summary>⭐ <c>CE-3826</c> (Swimmers R2) — bake the shore links on the band's steep edges (default on, with <see cref="BandWater"/>). Off only for a rail that measures the bake without them.</summary>
    public bool ShoreLinkBake { get; init; } = true;

    /// <summary>⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-2, VW-3) — the vehicle layer gets the band's carved BED (<see cref="Recast.VehicleWater.Source"/>) and its water areas
    /// (fords, deep water, brooks — closed unless a fording filter opens them). Off = the vehicle layer has no water (before CE-3844; a rail compares).</summary>
    public bool VehicleWater { get; init; } = true;

    /// <summary>⭐ <c>CE-5096</c> — the recipe every mesh of this factory bakes with (cells, tile, agents, links, path cap); it is in every tile's cache key.</summary>
    public NavmeshBakeSettings Settings { get; init; } = NavmeshBakeSettings.Default;

    /// <summary>⭐ <c>CE-5096</c> (sparse terrain B5 ②) — the recipe of the OUTER mesh a world with an outer ground also gets.</summary>
    public NavmeshBakeSettings OuterSettings { get; init; } = NavmeshBakeSettings.Outer;

    /// <summary>⭐ <c>CE-5096</c> — what the last OUTER bake did, and its tile keys (their own map: the outer's tile edge and tiles are not the fine's).</summary>
    public RecastNavmeshBaker.BakeStats LastOuterStats { get; private set; }
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> LastOuterKeys => _outer?.Keys ?? new Dictionary<(NavLayerMask, int, int), NavTileKey>();

    private sealed record OuterBake(OuterGround Ground, Dictionary<NavLayerMask, DotRecast.Detour.DtNavMesh> Meshes,
        IReadOnlyDictionary<long, ulong> TileKeys, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> Keys, IReadOnlyList<CrossingLinks.Crossing> Crossings);

    /// <summary>⭐ <c>CE-5096</c> (B5 ③) — bake the outer's crossing links (default on). Off only for a rail that measures the mesh without them.</summary>
    public bool CrossingLinkBake { get; init; } = true;
    private OuterBake? _outer;

    /// <summary>The tile edge (m) — the settings'.</summary>
    public float TileMetres => Settings.TileMetres;

    /// <summary>
    /// The tile cache (default: the process-wide <see cref="NavTileCache.Default"/> — memory + this machine's folder). Null ⇒ every
    /// tile bakes on every load.
    /// </summary>
    public NavTileCache? TileCache { get; init; } = NavTileCache.Default;

    /// <summary>⭐ O-4 (CE-4415) — a PREFILL bake (<see cref="NavTileCacheMode.Prefill"/>) also reads the world's seed folders, so a tile a seed already has is a hit and is NOT written: the overlay compile writes only the tiles the base lacks.
    /// ⛔ Off for the importer's prefill of a terrain's own folder (it is its own seed).</summary>
    public bool SeedPrefill { get; init; }

    /// <summary>⭐ CE-4393 (N-3) — tiles done / total as the bake goes (the importer's "navmesh" stage); called from worker threads.</summary>
    public Action<int, int>? Progress { get; init; }

    /// <summary>⭐ CE-4393 (N-3) — cancels the bake between tiles.</summary>
    public System.Threading.CancellationToken Cancel { get; init; }

    /// <summary>⭐ <c>CE-3823</c> — what the last bake did for each WATER layer it baked (<see cref="NavLayerMask.Naval"/>, <see cref="NavLayerMask.Ship"/>): tiles, baked, reused (a rail and the log read it).</summary>
    public IReadOnlyDictionary<NavLayerMask, RecastNavmeshBaker.BakeStats> LastWaterStats { get; private set; } = new Dictionary<NavLayerMask, RecastNavmeshBaker.BakeStats>();

    /// <summary>What the last bake did (tiles, fine tiles, baked, from the cache, ms).</summary>
    public RecastNavmeshBaker.BakeStats LastStats { get; private set; }

    public INavmeshProvider? Build(TerrainWorld world) => Build(world, null);

    /// <summary>
    /// ⭐ O-7 A (§18e) — as <see cref="Build(TerrainWorld)"/>, told WHERE the world changed since this factory's previous bake (engine XY rectangles): the tiles outside them are taken by their previous key,
    /// with no gather and no hash. <c>null</c> = unknown = the full bake. Ignored (a full bake) when the previous bake's world bounds, layers or tile size differ.
    /// </summary>
    public INavmeshProvider? Build(TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty) => BuildWithKeys(world, dirty).Provider;

    /// <inheritdoc/>
    public INavmeshProvider? Build(TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty, long previousSerial, out long bakeSerial)
    {
        var r = BuildWithKeys(world, dirty, previousSerial);
        bakeSerial = r.Serial;
        return r.Provider;
    }

    /// <summary>⭐ CE-4427 R-6 — what ONE <see cref="BuildWithKeys"/> made: the provider (null when nothing is walkable), the serial of THIS bake and ITS tile-key map. Returned with the result, never read back from the factory's fields afterwards (another bake may have run in between).</summary>
    public sealed record BuildResult(INavmeshProvider? Provider, long Serial, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> Keys, RecastNavmeshBaker.BakeStats Stats);

    /// <summary>
    /// ⭐ CE-4427 R-6 — <see cref="Build(TerrainWorld, IReadOnlyList{ValueTuple{Vector2, Vector2}})"/> returning its own serial and keys. Bakes are SERIALISED on this factory (a lock): a staged terrain load and an obstacle
    /// bake overlapping used to read and write the previous-keys map, the serial and the tile keys under each other.
    /// </summary>
    public BuildResult BuildWithKeys(TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty, long? previousSerial = null)
    {
        lock (_bakeGate)
        {
            if (previousSerial != null && previousSerial.Value != BakeSerial) dirty = null;   // the key map is not the caller's committed bake's: full bake
            var o = BakeMeshes(world, dirty);
            var fine = o.Meshes == null || o.Meshes.Count == 0 ? null
                : new DotRecastNavmeshProvider(o.Meshes, world, o.Doorways) { TileMetres = TileMetres, MaxPath = Settings.MaxPath, TileKeys = o.TileKeys };
            INavmeshProvider? provider = fine;
            // ⭐⭐ CE-5096 — a world with an outer ground gets BOTH meshes behind one provider: every host that builds a navmesh has it by construction
            if (world.Outer != null)
            {
                var outer = o.Outer is not { Meshes.Count: > 0 } ob ? null
                    : new DotRecastNavmeshProvider(ob.Meshes, world, "outer", ob.Crossings)
                    {
                        TileMetres = OuterSettings.TileMetres, TileKeys = ob.TileKeys, MaxPath = OuterSettings.MaxPath,
                        MaxStraight = OuterSettings.MaxPath, TruncationIsPartial = true,
                        HeightAt = world.GroundHeightAt,
                    };
                provider = fine == null && outer == null ? null : new DomainNavmeshProvider(fine, outer, world);
            }
            return new BuildResult(provider, o.Serial, o.Keys, o.Stats);
        }
    }

    /// <summary>
    /// ⭐ R-218 P2 — the touched-tile rebuild: re-bakes <paramref name="world"/> through the tile cache (only the tiles whose inputs
    /// changed are baked) and swaps the result into <paramref name="provider"/> as ONE new snapshot; queries in flight finish on the
    /// old one (P1). Off the main thread, like the load bake. Returns false (provider untouched) when nothing is walkable.
    /// </summary>
    public bool Rebake(DotRecastNavmeshProvider provider, TerrainWorld world) => Rebake(provider, world, null);

    /// <summary>⭐ O-7 A — <see cref="Rebake(DotRecastNavmeshProvider, TerrainWorld)"/> told where the world changed (see <see cref="Build(TerrainWorld, IReadOnlyList{ValueTuple{Vector2, Vector2}})"/>).</summary>
    public bool Rebake(DotRecastNavmeshProvider provider, TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty)
    {
        lock (_bakeGate)
        {
            var o = BakeMeshes(world, dirty);   // the FINE mesh's provider (a sparse world's outer is its own, DomainNavmeshProvider.Outer)
            if (o.Meshes == null || o.Meshes.Count == 0) return false;
            provider.Rebake(o.Meshes, world, o.Doorways);
            return true;
        }
    }

    private (TerrainWorld World, InfantryInputs Inputs)? _lastInputs;

    // ── ⭐⭐ CE-3829 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §4 ①) — the hull carve ─────────────────────────────────

    /// <inheritdoc/>
    public INavmeshProvider? Carve(INavmeshProvider basis, TerrainWorld world, IReadOnlyList<HullCut> cuts, IReadOnlyList<HullCut> previous, out CarveStats stats)
    {
        stats = default;
        if (basis is DomainNavmeshProvider sparse)   // ⭐ CE-5096 — a hull is cut from the FINE mesh; the outer is carried over
        {
            if (sparse.Fine == null || Carve(sparse.Fine, world, cuts, previous, out stats) is not DotRecastNavmeshProvider carved) return null;
            return new DomainNavmeshProvider(carved, sparse.Outer, world);
        }
        if (basis is not DotRecastNavmeshProvider from || from.MeshOf(NavLayerMask.Infantry) is not { } mesh || (Layers & NavLayerMask.Infantry) == 0) return null;
        InfantryInputs inputs;
        lock (_bakeGate)
        {
            if (_lastInputs is { } li && ReferenceEquals(li.World, world)) inputs = li.Inputs;
            else { inputs = InfantryInputsFor(world); _lastInputs = (world, inputs); }
        }
        return NavmeshCut.Carve(this, from, mesh, world, inputs.Source, inputs.Doorways, inputs.Volumes, inputs.Links, inputs.Extra, inputs.Fine,
            NavmeshCut.InBand(world, cuts), NavmeshCut.InBand(world, previous), out stats);
    }

    /// <inheritdoc/>
    public void Published(INavmeshProvider carved) => ((carved as DomainNavmeshProvider)?.Fine ?? carved as DotRecastNavmeshProvider)?.RegisterUnderFire();

    private readonly object _bakeGate = new();   // ⭐ CE-4427 R-6 — one bake at a time on this factory
    private IReadOnlyDictionary<long, ulong> _lastTileKeys = new Dictionary<long, ulong>();

    // ⭐ O-7 A — the previous bake's key map and what it was baked for: a dirty bake only trusts it for the same world bounds, layers and tile size
    private IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey>? _previousKeys;
    private (Vector2 Min, Vector2 Max, NavLayerMask Layers, float Tile) _previousFor;

    /// <summary>⭐ O-7 A — counts this factory's bakes: a caller that keeps "the world this factory's last bake was of" compares serials to know the key map still describes it (an abandoned staged bake moves it).</summary>
    public long BakeSerial { get; private set; }   // ⚠ the LAST bake's — a caller that needs ITS bake's serial uses BuildWithKeys / Build(…, out serial)

    /// <summary>⭐ O-7 A — the last bake's full tile-key map <c>(layer, ax, az) → key</c> (what a rail compares between a dirty and a full bake).</summary>
    public IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> LastKeys => _previousKeys ?? new Dictionary<(NavLayerMask, int, int), NavTileKey>();

    private sealed record BakeOutput(Dictionary<NavLayerMask, DotRecast.Detour.DtNavMesh>? Meshes, IReadOnlyList<NavDoorways.Volume> Doorways, long Serial,
        IReadOnlyDictionary<long, ulong> TileKeys, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> Keys, RecastNavmeshBaker.BakeStats Stats,
        OuterBake? Outer);

    /// <summary>⭐ CE-5120 — did the last full build take its tiles by the bake stamp (no gather, no hash)?</summary>
    public bool LastStamped { get; private set; }

    /// <summary>⭐ CE-5120 — bakes without looking for a stamp (a rail compares the two loads).</summary>
    public bool IgnoreStamp { get; init; }

    /// <summary>Called under <see cref="_bakeGate"/> only.</summary>
    /// <summary>⭐ CE-3829 — what the ground layers are baked FROM, for one world: the per-tile source, the doorways (the provider maps them), every area volume in its marking order, the
    /// off-mesh links, the infantry's second source (the band's water) and the fine areas. ONE builder for the full bake and the hull carve (never two lists that drift).</summary>
    private sealed record InfantryInputs(TerrainTileTriangles Source, IReadOnlyList<NavDoorways.Volume> Doorways, IReadOnlyList<NavDoorways.Volume> Volumes,
        List<Fdp.Toolkit.Navigation.JumpLinks.Link> Links, ITileTriangles? Extra, IReadOnlyList<RecastNavmeshBaker.Area> Fine)
    {
        /// <summary>⭐ CE-3844 — the vehicle layer's second source (the band's bed); null = none.</summary>
        public ITileTriangles? VehicleExtra { get; init; }
    }

    // ⭐ CE-5100 — the input stages say WHICH one runs: the director's stall clock compares the step's TEXT, and Report() alone leaves it unchanged
    //   (📐 sparse-sea-tiny: 15 s of inputs under the text "import write 1000/1000" — a loaded machine passed 30 s and the scenario failed as stalled)
    private const int InputStages = 11;

    private InfantryInputs InfantryInputsFor(TerrainWorld world)
    {
        // ⭐ CE-4366 (L-4) — per TILE from the terrain (TerrainTileTriangles): the whole soup is never built here (scale-1 at 1 m: 61 M
        //   triangles, 7 GB peak); each tile gets exactly the triangles the whole-soup bake gave it
        var source = new TerrainTileTriangles(world);
        var laps = new StageLaps();   // ⭐ CE-5120 — where a load's input time goes, one log line
        // ⭐ Stage 5c — the doorways become their own polygons, judged at query time by the door's live state (§3j "5c").
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 1, InputStages);   // ⭐ CE-2417 — between the bake's stages (docs/DESIGN_Cluster_Load_Phase.md §12)
        var doorways = NavDoorways.For(world);
        var glass = NavDoorways.GlazedWindows(world);   // ⭐ CE-13469 — a pane is no way in
        laps.Lap("doorways");
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 2, InputStages);
        // ⭐ CE-4623 AB-6 — the low free walls' jump links (excluded by every filter but a jumper's) + ⭐ CE-13037 (V-2) the climb links over earthwork edges (excluded unless the mover is allowed to climb)
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 3, InputStages);   // ⭐ CE-2603 — between EVERY builder: this window ran 13.5 s silent on city-battle (> the master's 5 s heartbeat)
        var links = JumpAndClimbLinks(world, shore: (Layers & NavLayerMask.Infantry) != 0 && BandWater && ShoreLinkBake);
        laps.Lap("links(+shore band)");
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 4, InputStages);
        // ⭐⭐ CE-3824 (DESIGN_Swimmers_On_The_Navmesh §1 R1) — the shore band's water: a second source of the INFANTRY layer only (vehicles never see it)
        var extra = (Layers & NavLayerMask.Infantry) != 0 && BandWater ? Recast.BandWater.Source(world) : null;
        laps.Lap("band source");
        // ⭐ CE-4369 (L-7) — the woods first, the doorways after (a doorway's area wins where both overlap); the provider gets the doorways only
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 5, InputStages);
        var woods = NavDoorways.Woods(world);
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 6, InputStages);
        var craters = NavDoorways.Craters(world);   // ⭐ CE-4591 (D-2) — after the woods (a crater in a wood is a crater), before the doorways
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 7, InputStages);
        var ditches = NavDoorways.Ditches(world);   // ⭐ CE-4593 (G-28) — a ditch is the same area
        laps.Lap("woods/craters/ditches");
        if (ditches.Count > 0) { var both = new List<NavDoorways.Volume>(craters.Count + ditches.Count); both.AddRange(craters); both.AddRange(ditches); craters = both; }
        // ⭐⭐ CE-3824 (R1) — the band water's depth classes (shallow / wade / swim), after the craters, before the minefields (a field under water is a composite)
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 8, InputStages);
        var band = (Layers & NavLayerMask.Infantry) != 0 && BandWater ? Recast.BandWater.Volumes(world) : Array.Empty<NavDoorways.Volume>();
        laps.Lap("band volumes");
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 9, InputStages);
        // ⭐⭐ CE-3844 (VW-2, VW-3) — the vehicle layer's water: the band's bed (a second source) and its areas by depth, marking the vehicle layer only — BEFORE the minefields (a mined ford is a composite)
        bool vehicleWater = (Layers & NavLayerMask.Vehicle) != 0 && BandWater && VehicleWater;
        var vehicleExtra = vehicleWater ? Recast.VehicleWater.Source(world) : null;
        var fords = vehicleWater ? Recast.VehicleWater.Volumes(world) : Array.Empty<NavDoorways.Volume>();
        laps.Lap("vehicle water");
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 10, InputStages);
        IReadOnlyList<NavDoorways.Volume> waters = band;
        if (fords.Count > 0) { var both = new List<NavDoorways.Volume>(band.Count + fords.Count); both.AddRange(band); both.AddRange(fords); waters = both; }
        var mines = NavDoorways.Minefields(world, woods, craters, waters);   // ⭐ CE-4624 MS-T3 (MR-3) — AFTER the woods and craters (composites keep their rules), before the doorways
        Fdp.Core.LoadProgress.ReportDetail("navmesh inputs", 11, InputStages);
        IReadOnlyList<NavDoorways.Volume> volumes = doorways;
        if (woods.Count > 0 || craters.Count > 0 || waters.Count > 0 || mines.Count > 0 || glass.Count > 0)
        {
            var all = new List<NavDoorways.Volume>(woods.Count + craters.Count + waters.Count + mines.Count + glass.Count + doorways.Count);
            all.AddRange(woods); all.AddRange(craters); all.AddRange(waters); all.AddRange(mines); all.AddRange(glass); all.AddRange(doorways);
            volumes = all;
        }
        var fine = FineAreas(world, Settings.DoorFineHalfMetres);
        laps.Lap("mines/fine");
        Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info($"[Navmesh] '{world.Name}' inputs (ms): {laps} (CE-5120)");
        return new InfantryInputs(source, doorways, volumes, links, extra, fine) { VehicleExtra = vehicleExtra };
    }

    private sealed class StageLaps
    {
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private readonly System.Text.StringBuilder _text = new();
        public void Lap(string stage)
        {
            _text.Append(System.Globalization.CultureInfo.InvariantCulture, $"{stage} {_clock.ElapsedMilliseconds}; ");
            _clock.Restart();
        }
        public override string ToString() => _text.ToString();
    }

    private BakeOutput BakeMeshes(TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty)
    {
        // ⭐ CE-4393 (UTM §12.1 N-1) — the tiles the importer baked into the terrain folder, read only, before this machine's own folder
        NavTileCache? seed = null;
        List<string>? stampFolders = null;
        if (TileCache != null)
        {
            // ⭐ O-2 (CE-4416) — every seed folder of the world: the terrain's, then an overlay's (TerrainWorld.SeedFolders)
            List<string>? seedFolders = null;
            foreach (var folder in world.SeedFolders)
            {
                var navtiles = System.IO.Path.Combine(folder, NavTileCache.TerrainFolderName);
                if (System.IO.Directory.Exists(navtiles) && !ReferenceEquals(TileCache.Folder, navtiles) && (TileCache.Mode != NavTileCacheMode.Prefill || SeedPrefill))
                    (seedFolders ??= new List<string>()).Add(navtiles);
            }
            if (seedFolders != null) seed = NavTileCache.ForSeeds(seedFolders);
            stampFolders = seedFolders;
        }
        Fdp.Core.LoadProgress.Report();
        // ⭐⭐ CE-5120 (DESIGN_Terrain_Import_UTM §14) — a FULL bake of the folder's own world whose stamp matches takes every tile by its saved key: no inputs
        //   prepared, no tile gathered or hashed. Anything missing ⇒ the ordinary bake below, which writes the stamp for the next load.
        LastStamped = false;
        string? stampKey = dirty == null && TileCache != null && !IgnoreStamp ? NavBakeStamp.KeyFor(this, world) : null;
        if (stampKey != null && TileCache!.Mode == NavTileCacheMode.Normal && NavBakeStamp.Find(stampKey, stampFolders, TileCache.Folder) is { } saved)
        {
            if (BakeStamped(world, seed, saved, stampFolders) is { } stamped) return stamped;
            Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info($"[Navmesh] '{world.Name}': the bake stamp matches but a tile is missing — the ordinary bake (CE-5120).");
        }
        var inputs = InfantryInputsFor(world);
        _lastInputs = (world, inputs);   // ⭐ CE-3829 — the hull carve re-bakes its tiles from the same inputs
        var source = inputs.Source; var doorways = inputs.Doorways; var volumes = inputs.Volumes;
        bool same = _previousKeys != null && _previousFor == (world.BoundsMin, world.BoundsMax, Layers, TileMetres);
        var baker = new RecastNavmeshBaker
        {
            Settings = Settings, Cache = TileCache, Seed = seed, Progress = Progress, Cancel = Cancel,
            Previous = same ? _previousKeys : null, Dirty = same ? dirty : null,
            JumpLinkList = inputs.Links, InfantryExtra = inputs.Extra, VehicleExtra = inputs.VehicleExtra,   // ⭐ CE-3844
        };
        var after = new StageLaps();
        var meshes = baker.Bake(source, Layers & ~(NavLayerMask.Naval | NavLayerMask.Ship), volumes, inputs.Fine);
        after.Lap("land tiles");
        LastStats = baker.LastStats;
        var tileKeys = baker.LastTileKeys; var keys = baker.LastKeys;
        // ⭐⭐ CE-13092 (NV-8) — the boats' layer, from the water's surface (never the ground, which cuts the water out)
        // ⭐ CE-13128 (§9g NB-3) — one layer per DRAUGHT CLASS: the small craft's (Naval) and the ships' (Ship), each from the water at least its draught deep
        var waterStats = new Dictionary<NavLayerMask, RecastNavmeshBaker.BakeStats>();
        if (Fdp.Toolkit.Terrain.TerrainWater.Of(world).Any)
            foreach (var (layer, draught) in WaterLayers())   // ⭐ CE-3823 — only a layer this factory was asked for
            {
                // ⭐ CE-3823 — the infantry layer's O-7 A reuse for the water layers too: a tile outside every dirty rectangle is taken by its previous key (the same cache bytes a full bake
                //   would hit, since its inputs did not change); the previous keys are this factory's own map, which already folds every layer
                var naval = new RecastNavmeshBaker { Settings = Settings, Cache = TileCache, Seed = seed, Cancel = Cancel, Previous = same ? _previousKeys : null, Dirty = same ? dirty : null };
                var wet = naval.Bake(new WaterTileTriangles(world, draught), layer);
                waterStats[layer] = naval.LastStats;
                if (wet.TryGetValue(layer, out var navalMesh)) meshes[layer] = navalMesh;
                (tileKeys, keys) = Folded(tileKeys, keys, naval);
            }
        LastWaterStats = waterStats;
        after.Lap("boats' layers");
        var outerBake = BakeOuter(world, dirty, seed);
        after.Lap("outer");
        Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info($"[Navmesh] '{world.Name}' bake (ms): {after} (CE-5120)");
        TileCache?.Seal();   // ⭐ CE-3428 (UTM §12.4) — a bake INTO a terrain folder (a prefill cache) leaves it packed; every other cache: no-op
        // ⭐ CE-5120 — the stamp of this bake: beside the packs for a prefill, in the machine cache otherwise
        if (stampKey != null && TileCache!.Folder is { } cacheFolder && TileCache.Mode != NavTileCacheMode.Seed)
            new NavBakeStamp(stampKey, keys, outerBake?.Keys ?? new Dictionary<(NavLayerMask, int, int), NavTileKey>())
                .Write(TileCache.Mode == NavTileCacheMode.Prefill ? System.IO.Path.Combine(cacheFolder, NavBakeStamp.FileName) : NavBakeStamp.MachinePath(cacheFolder, stampKey));
        if (stampKey != null && TileCache!.Folder is { } inputsFolder && TileCache.Mode != NavTileCacheMode.Seed)
            NavBakeInputs.Write(TileCache.Mode == NavTileCacheMode.Prefill ? System.IO.Path.Combine(inputsFolder, NavBakeInputs.FileName) : NavBakeInputs.MachinePath(inputsFolder, stampKey),
                stampKey, world, this);
        _lastTileKeys = tileKeys;   // ⭐ CE-4391 S-3 (P3-a)
        _previousKeys = keys; _previousFor = (world.BoundsMin, world.BoundsMax, Layers, TileMetres); long serial = ++BakeSerial;
        var st = LastStats;
        Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info(
            $"[Navmesh] '{world.Name}': {st.Tiles} tiles ({st.FineTiles} fine) — {st.Baked} baked, {st.FromCache} from the cache, {st.Milliseconds} ms "
          + $"(parallel {st.ParallelMs} ms wall; thread-ms: gather {st.GatherMs}, hash {st.HashMs}, cache {st.CacheMs}, bake {st.BakeMs}; assemble {st.AssembleMs} ms wall; {st.Reused} reused).");
        return new BakeOutput(meshes, doorways, serial, tileKeys, keys, st, outerBake);
    }

    /// <summary>
    /// ⭐⭐ <c>CE-5120</c> — the bake of a world whose stamp matched: the ordinary bake's reuse path (<see cref="RecastNavmeshBaker.TryReuse"/>) over every tile.
    /// Only what the provider itself needs is built: the doorways, the fine areas, the outer's crossings. The full bake inputs are built when something asks
    /// for them (a hull carve, an obstacle rebake). Null = a tile was missing.
    /// </summary>
    private BakeOutput? BakeStamped(TerrainWorld world, NavTileCache? seed, NavBakeStamp saved, IReadOnlyList<string>? stampFolders)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var laps = new StageLaps();
        bool primed = NavBakeInputs.Prime(saved.Key, world, stampFolders, TileCache!.Folder);
        laps.Lap("inputs read");
        var doorways = NavDoorways.For(world);
        var fine = FineAreas(world, Settings.DoorFineHalfMetres);
        var none = Array.Empty<(Vector2 Min, Vector2 Max)>();
        var baker = new RecastNavmeshBaker { Settings = Settings, Cache = TileCache, Seed = seed, Progress = Progress, Cancel = Cancel, Previous = saved.Keys, Dirty = none, ReuseOnly = true };
        var meshes = baker.Bake(new TerrainTileTriangles(world), Layers & ~(NavLayerMask.Naval | NavLayerMask.Ship), doorways, fine);
        if (baker.Missed) return null;
        laps.Lap("land tiles");
        LastStats = baker.LastStats;
        var tileKeys = baker.LastTileKeys; var keys = baker.LastKeys;
        var waterStats = new Dictionary<NavLayerMask, RecastNavmeshBaker.BakeStats>();
        if (Fdp.Toolkit.Terrain.TerrainWater.Of(world).Any)
            foreach (var (layer, draught) in WaterLayers())
            {
                var naval = new RecastNavmeshBaker { Settings = Settings, Cache = TileCache, Seed = seed, Cancel = Cancel, Previous = saved.Keys, Dirty = none, ReuseOnly = true };
                var wet = naval.Bake(new WaterTileTriangles(world, draught), layer);
                if (naval.Missed) return null;
                waterStats[layer] = naval.LastStats;
                if (wet.TryGetValue(layer, out var navalMesh)) meshes[layer] = navalMesh;
                (tileKeys, keys) = Folded(tileKeys, keys, naval);
            }
        LastWaterStats = waterStats;
        laps.Lap("boats' layers");
        OuterBake? outer = null;
        var land = Layers & (NavLayerMask.Infantry | NavLayerMask.Vehicle);
        if (world.Outer is { } ground && land != 0)
        {
            var crossings = OuterCrossings(world, ground);
            laps.Lap("outer crossings");
            var coarse = new RecastNavmeshBaker { Settings = OuterSettings, Cache = TileCache, Seed = seed, Cancel = Cancel, Previous = saved.OuterKeys, Dirty = none, ReuseOnly = true };
            var outerMeshes = coarse.Bake(new OuterTileTriangles(world), land);
            if (coarse.Missed) return null;
            LastOuterStats = coarse.LastStats;
            outer = new OuterBake(ground, outerMeshes, coarse.LastTileKeys, coarse.LastKeys, crossings);
        }
        _outer = outer;
        _lastInputs = null;
        _lastTileKeys = tileKeys;
        _previousKeys = keys; _previousFor = (world.BoundsMin, world.BoundsMax, Layers, TileMetres); long serial = ++BakeSerial;
        LastStamped = true;
        laps.Lap("outer tiles");
        Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"[Navmesh] '{world.Name}': stamped load — {LastStats.Tiles} tiles taken by the bake stamp in {watch.ElapsedMilliseconds} ms{(primed ? ", bake inputs read" : ", no saved inputs")} ({laps}ms) (CE-5120)."));
        return new BakeOutput(meshes, doorways, serial, tileKeys, keys, LastStats, outer);
    }

    /// <summary>The boats' layers this factory bakes, with their draughts.</summary>
    private IEnumerable<(NavLayerMask Layer, float Draught)> WaterLayers()
    {
        if (NavalDraughtM > 0f && (Layers & NavLayerMask.Naval) != 0) yield return (NavLayerMask.Naval, NavalDraughtM);
        if (ShipDraughtM > 0f && (Layers & NavLayerMask.Ship) != 0) yield return (NavLayerMask.Ship, ShipDraughtM);
    }

    /// <summary>A water layer's keys folded into the land's: one key per tile over all layers (CE-4391), and every layer's key kept.</summary>
    private static (IReadOnlyDictionary<long, ulong>, IReadOnlyDictionary<(NavLayerMask, int, int), NavTileKey>) Folded(
        IReadOnlyDictionary<long, ulong> tileKeys, IReadOnlyDictionary<(NavLayerMask Layer, int Ax, int Az), NavTileKey> keys, RecastNavmeshBaker water)
    {
        var tiles = new Dictionary<long, ulong>(tileKeys);
        foreach (var (tile, k) in water.LastTileKeys)
            tiles[tile] = tiles.TryGetValue(tile, out var g) ? g ^ (k * 0x9E3779B97F4A7C15UL) : k;
        var all = new Dictionary<(NavLayerMask, int, int), NavTileKey>(keys);
        foreach (var (k, v) in water.LastKeys) all[k] = v;
        return (tiles, all);
    }

    private IReadOnlyList<CrossingLinks.Crossing> OuterCrossings(TerrainWorld world, OuterGround ground)
        => CrossingLinkBake && ground.Roads is { } roads ? CrossingLinks.For(world, roads, ground.Bridges) : Array.Empty<CrossingLinks.Crossing>();

    /// <summary>
    /// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ②) — the OUTER mesh: the coarse recipe over <see cref="OuterTileTriangles"/>, land layers only, none of the fine
    /// inputs (doorways, craters, minefields, ditches, links, fine areas; woods and built-up areas are B5 ④). ⭐ Baked on a FULL build only: a dirty rebuild keeps
    /// the last one (a crater on the outer stays analytic, D2; an edit of the outer is refused). Called under <see cref="_bakeGate"/> only.
    /// </summary>
    private OuterBake? BakeOuter(TerrainWorld world, IReadOnlyList<(Vector2 Min, Vector2 Max)>? dirty, NavTileCache? seed)
    {
        var land = Layers & (NavLayerMask.Infantry | NavLayerMask.Vehicle);
        if (world.Outer is not { } ground || land == 0) { _outer = null; return null; }
        if (dirty != null && _outer != null && ReferenceEquals(_outer.Ground, ground)) return _outer;
        // ⭐ CE-5096 (B5 ③) — the roads' crossings over the cut cells, built from the roads the world's folder gave its outer
        var crossings = OuterCrossings(world, ground);
        var links = new List<JumpLinks.Link>(crossings.Count);
        foreach (var c in crossings) links.Add(c.Link);
        var baker = new RecastNavmeshBaker { Settings = OuterSettings, Cache = TileCache, Seed = seed, Cancel = Cancel, JumpLinkList = links };
        var meshes = baker.Bake(new OuterTileTriangles(world), land, NavDoorways.OuterAreas(world, OuterSettings.CoarseCellSize));   // ⭐ CE-5096 (B5 ④)
        LastOuterStats = baker.LastStats;
        var st = baker.LastStats;
        Fdp.Core.Logging.FdpLog<RecastNavmeshFactory>.Info(string.Create(System.Globalization.CultureInfo.InvariantCulture,
            $"[Navmesh] '{world.Name}' outer: {st.Tiles} tiles — {st.Baked} baked, {st.FromCache} from the cache, {st.Milliseconds} ms (CE-5096)."));
        return _outer = new OuterBake(ground, meshes, baker.LastTileKeys, baker.LastKeys, crossings);
    }

    /// <summary>
    /// ⭐ CE-3111 — where infantry bakes fine: every building's footprint box (doors, interior walls, stairs — the places a 0.3 m
    /// cell cannot resolve) and every doorway (a door may stand in a wall outside any building). RECAST x/z = engine x/y.
    /// </summary>
    public static IReadOnlyList<RecastNavmeshBaker.Area> FineAreas(TerrainWorld world) => FineAreas(world, NavmeshBakeSettings.Default.DoorFineHalfMetres);

    private static IReadOnlyList<RecastNavmeshBaker.Area> FineAreas(TerrainWorld world, float doorHalf)
    {
        var areas = new List<RecastNavmeshBaker.Area>(world.Buildings.Count + world.Doors.Count);
        foreach (var b in world.Buildings)
        {
            if (b.Footprint.Length == 0) continue;
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var pt in b.Footprint) { x0 = MathF.Min(x0, pt.X); x1 = MathF.Max(x1, pt.X); y0 = MathF.Min(y0, pt.Y); y1 = MathF.Max(y1, pt.Y); }
            areas.Add(new RecastNavmeshBaker.Area(x0, y0, x1, y1));
        }
        foreach (var d in world.Doors)
            areas.Add(new RecastNavmeshBaker.Area(d.Center.X - doorHalf, d.Center.Y - doorHalf, d.Center.X + doorHalf, d.Center.Y + doorHalf));
        // ⭐ CE-4599 (B-2, V-10) — every baked PASSAGE breach: a gap in a garden wall stands outside any building box and would bake at the coarse cell
        foreach (var (min, max) in world.BakedPassages)
            areas.Add(new RecastNavmeshBaker.Area(min.X, min.Y, max.X, max.Y));
        return areas;
    }
}
