#nullable enable
using System;
using System.Buffers.Binary;
using System.IO;
using DotRecast.Recast;
using Fdp.Toolkit.Navigation;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ①, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §16 "The settings") — EVERY recipe constant of one navmesh:
/// cells, tile, per-layer agent, region areas, contour and detail tolerances, filters, links, path cap. <see cref="Default"/> is the recipe every shipped terrain
/// bakes with; the baker and the factory read nothing else.
/// <para>⭐ The WHOLE record is part of every tile's cache key (<see cref="Encode"/>), so a cache hit can never serve a tile baked with another recipe; the default
/// adds NOTHING to the key, so its keys are the ones every cache already holds. ⛔ A new setting MUST be written by <see cref="Encode"/> (a rail walks the
/// properties); a changed DEFAULT must bump <see cref="RecastNavmeshBaker.BakeFormat"/> (the default is not in the key).</para>
/// <para>⚠ Not settings, because they are formats: the polygon's vertex count (6 — the tile cache reads no other), the poly flag <c>Walk</c>, Recast's walkable
/// area id, and the world-input builders (doorway, wood, crater, minefield, band-water volumes, the links' ends), which the key holds by their CONTENT.</para>
/// </summary>
public sealed record NavmeshBakeSettings
{
    /// <summary>The recipe of the shipped terrains.</summary>
    public static NavmeshBakeSettings Default { get; } = new();

    /// <summary>
    /// ⭐ <c>CE-5096</c> (sparse terrain B5 ②, §16 "The settings") — the COARSE OUTER mesh's recipe: 10 m cells in 1 200 m tiles, no agent erosion (a 0.3 m radius
    /// eats 10 m of every bank), the climb a 10 m cell needs for its slope, a long corridor. Its links (B5 ③) go on every layer, 15 m round.
    /// </summary>
    public static NavmeshBakeSettings Outer { get; } = OuterRecipe();

    private static NavmeshBakeSettings OuterRecipe()
    {
        var d = new NavmeshBakeSettings();
        static RecastNavmeshBaker.LayerParams Flat(RecastNavmeshBaker.LayerParams p) => p with { AgentRadius = 0f };
        return d with
        {
            TileMetres = 1200f, CoarseCellSize = 10f, FineCellSize = 10f, CellHeight = 0.2f,
            Infantry = Flat(d.Infantry) with { MaxSlope = Fdp.Toolkit.Terrain.TerrainSteepGrid.InfantryCutDegrees, MaxStepHeight = 10.4f },
            Vehicle = Flat(d.Vehicle) with { MaxSlope = Fdp.Toolkit.Terrain.TerrainSteepGrid.VehicleLimitDegrees, MaxStepHeight = 3.6f },
            Naval = Flat(d.Naval), Ship = Flat(d.Ship), Air = Flat(d.Air),
            MaxPath = 4096, LinkRadiusMetres = 15f,
            // ⭐ CE-5096 — Recast counts this in whole cells: the default 12 m is ONE 10 m cell, so it split every contour edge (📐 land-mini: 5 154 / 6 539 polygons
            //   infantry / vehicle, against 714 / 884 at 100 m and a bake 3× faster)
            EdgeMaxLength = 100f,
            LinkLayers = NavLayerMask.Infantry | NavLayerMask.Vehicle | NavLayerMask.Naval | NavLayerMask.Ship | NavLayerMask.Air,
        };
    }

    // ── tiles and cells ──
    /// <summary>The tile edge (m): a multiple of both cell sizes.</summary>
    public float TileMetres { get; init; } = RecastNavmeshBaker.DefaultTileMetres;
    /// <summary>The cell of an ordinary tile (m).</summary>
    public float CoarseCellSize { get; init; } = RecastNavmeshBaker.CoarseCellSize;
    /// <summary>The cell of an infantry tile over a fine area (m).</summary>
    public float FineCellSize { get; init; } = RecastNavmeshBaker.FineCellSize;
    /// <summary>The voxel height (m).</summary>
    public float CellHeight { get; init; } = RecastNavmeshBaker.CellHeight;
    /// <summary>How far past a tile a fine area still makes it fine (m).</summary>
    public float FineMarginMetres { get; init; } = RecastNavmeshBaker.FineMarginMetres;
    /// <summary>A door's fine area reaches this far round its centre (m).</summary>
    public float DoorFineHalfMetres { get; init; } = 1f;
    /// <summary>A tile's height extent goes this far under its lowest triangle, and over its highest plus the agent (m).</summary>
    public float HeightPadMetres { get; init; } = 0.5f;
    /// <summary>A volume this close to a tile (m), past the border, is marked in it and is in its key.</summary>
    public float VolumeReachMetres { get; init; } = 3f;

    // ── the agents ──
    public RecastNavmeshBaker.LayerParams Infantry { get; init; } = new()
    {
        AgentRadius   = 0.3f,
        // ⭐ CE-13003 (MF-1a SL-4; 📄 docs/DESIGN_Terrain_Height.md §10) — THE people limit, the gait's own (45°), + 1°: Recast keeps a triangle only when
        //   STRICTLY flatter, and house-3f's upper flight is exactly 45°. ⛔ SUPERSEDED 60° (§10.1): men planned over ground no walker climbs.
        MaxSlope      = global::CarKinem.Controllers.HumanGait.MaxSlopeDegrees + 1f,
        MaxStepHeight = 0.4f,
        AgentHeight   = 1.8f,
    };

    // ⭐ CE-3027 (user-approved 2026-10-03): the Vehicle layer is baked at the widest vehicle class's hull half-width
    //   (Bradley, 3.6 m wide ⇒ 1.8 m). ⛔ SUPERSEDED: 1.5 m (§10.1) — narrower than the hull, so planned paths let a
    //   tank's side scrape building corners.
    public RecastNavmeshBaker.LayerParams Vehicle { get; init; } = new()
    {
        AgentRadius   = 1.8f,
        // ⭐ CE-13005 (MF-1 B-2 VG-1; user 2026-12-17: one layer for every vehicle) — the wheeled grade, read from the one grade table
        MaxSlope      = global::CarKinem.Controllers.VehicleGrade.WheeledLayerDegrees,
        // ⭐ CE-1048 (user-approved 2026-10-11) — at least ONE voxel (CellHeight 0.2 m): Recast's climb is floor(step / cell), and on
        //   relief neighbouring spans sit one voxel apart, so a step below a voxel filtered EVERY span on a slope as a ledge — the
        //   Vehicle layer was empty on any hill. 0.3 m covers a 20° slope over a 0.3 m cell (0.11 m) and a curb.
        //   ⛔ SUPERSEDED: 0.1 m (§10.1). 📄 docs/DESIGN_Terrain_Height.md §3.4.
        MaxStepHeight = 0.3f,
        AgentHeight   = 2.0f,
    };

    // ⭐⭐ CE-13128 / CE-13127 (DESIGN_Water_And_Boats §9g NB-3, NB-4) — the boats' classes: eroded by half the class's widest beam (the bank margin by
    //   construction), and a step of NavalClasses.BodyStepM where two water bodies meet at different levels (a river's reaches; a dam still blocks).
    //   ⛔ SUPERSEDED: radius 1.0 m, step 0.05 m (one 1 m class, CE-13092)
    public RecastNavmeshBaker.LayerParams Naval { get; init; } = new()
    {
        AgentRadius = NavalClasses.SmallCraftClearanceM, MaxSlope = 5f, MaxStepHeight = NavalClasses.BodyStepM, AgentHeight = 2.0f,
    };

    public RecastNavmeshBaker.LayerParams Ship { get; init; } = new()
    {
        AgentRadius = NavalClasses.ShipClearanceM, MaxSlope = 5f, MaxStepHeight = NavalClasses.BodyStepM, AgentHeight = 2.0f,
    };

    public RecastNavmeshBaker.LayerParams Air { get; init; } = new() { AgentRadius = 2.0f, MaxSlope = 90f, MaxStepHeight = 0.5f, AgentHeight = 2.0f };

    /// <summary>The agent of a single-bit layer (an unknown one: the infantry's).</summary>
    public RecastNavmeshBaker.LayerParams For(NavLayerMask layer) => layer switch
    {
        NavLayerMask.Vehicle => Vehicle,
        NavLayerMask.Naval   => Naval,
        NavLayerMask.Ship    => Ship,
        NavLayerMask.Air     => Air,
        _                    => Infantry,
    };

    // ── Recast ──
    public RcPartition Partition { get; init; } = RcPartition.MONOTONE;   // ⭐ CE-3709 — see RecastNavmeshBaker.BakeTile
    /// <summary>Region thresholds in SQUARE METRES (2 / 10 cells at 0.3 m), so a fine tile drops the same islands a coarse one does.</summary>
    public float MinRegionM2 { get; init; } = 2 * 2 * RecastNavmeshBaker.CoarseCellSize * RecastNavmeshBaker.CoarseCellSize;
    public float MergeRegionM2 { get; init; } = 10 * 10 * RecastNavmeshBaker.CoarseCellSize * RecastNavmeshBaker.CoarseCellSize;
    public float EdgeMaxLength { get; init; } = 12f;
    public float EdgeMaxError { get; init; } = 1.3f;
    public float DetailSampleDistance { get; init; } = 6f;
    public float DetailSampleMaxError { get; init; } = 1f;
    public bool FilterLowHangingObstacles { get; init; } = true;
    public bool FilterLedgeSpans { get; init; }   // off: flat terrain edges are valid
    public bool FilterWalkableLowHeightSpans { get; init; } = true;

    // ── links and queries ──
    /// <summary>The layers whose tiles carry the off-mesh links.</summary>
    public NavLayerMask LinkLayers { get; init; } = NavLayerMask.Infantry;
    /// <summary>An off-mesh link's end radius (m).</summary>
    public float LinkRadiusMetres { get; init; } = JumpLinks.RadiusM;
    /// <summary>The longest corridor (polygons) a path query over this mesh returns.</summary>
    public int MaxPath { get; init; } = 256;

    /// <summary>What the settings add to a tile's key: NOTHING for the default (its keys are the shipped caches'), else every setting.</summary>
    internal byte[] KeyBytes() => Equals(Default) ? Array.Empty<byte>() : Encode();

    /// <summary>Every setting, in a fixed order, culture-free. ⛔ A new property goes here.</summary>
    public byte[] Encode()
    {
        var ms = new MemoryStream(256);
        var w = new BinaryWriter(ms);   // little-endian by contract
        w.Write(0x54455342);            // "BSET"
        w.Write(TileMetres); w.Write(CoarseCellSize); w.Write(FineCellSize); w.Write(CellHeight); w.Write(FineMarginMetres); w.Write(DoorFineHalfMetres);
        w.Write(HeightPadMetres); w.Write(VolumeReachMetres);
        foreach (var p in new[] { Infantry, Vehicle, Naval, Ship, Air }) { w.Write(p.AgentRadius); w.Write(p.MaxSlope); w.Write(p.MaxStepHeight); w.Write(p.AgentHeight); }
        w.Write((int)Partition); w.Write(MinRegionM2); w.Write(MergeRegionM2); w.Write(EdgeMaxLength); w.Write(EdgeMaxError);
        w.Write(DetailSampleDistance); w.Write(DetailSampleMaxError);
        w.Write(FilterLowHangingObstacles); w.Write(FilterLedgeSpans); w.Write(FilterWalkableLowHeightSpans);
        w.Write((int)LinkLayers); w.Write(LinkRadiusMetres); w.Write(MaxPath);
        w.Flush();
        return ms.ToArray();
    }
}
