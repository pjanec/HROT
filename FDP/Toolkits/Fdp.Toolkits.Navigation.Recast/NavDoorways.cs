using System;
using System.Collections.Generic;
using System.Numerics;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐ Buildings Stage 5c (📄 docs/DESIGN_Building_Interiors.md §3j "5c") — the doorways of a <see cref="TerrainWorld"/> as navmesh
/// convex volumes. The navmesh is baked with every door OPEN (§3a); each doorway's spans are marked with <see cref="DoorArea"/>, so
/// its passage becomes polygons of their own that the query filter (<see cref="DoorAwareQueryFilter"/>) can recognise and judge by
/// the door's LIVE state — nothing is written into the mesh after the bake (CE-2122: it is shared read-only by two threads).
/// </summary>
public static class NavDoorways
{
    /// <summary>⭐ <c>CE-5096</c> — one crossing-link polygon: the length of the road it stands for and the bridges that carry it.</summary>
    public readonly record struct CrossingPoly(float Road, string[] Bridges);

    /// <summary>⭐ <c>CE-5096</c> — the mesh's crossing-link polygons → their road, by each connection's user id (the door pattern: a map beside the mesh,
    /// nothing written into it).</summary>
    public static IReadOnlyDictionary<long, CrossingPoly> CrossingPolys(DtNavMesh mesh, IReadOnlyList<Fdp.Toolkit.Navigation.CrossingLinks.Crossing> crossings)
    {
        var map = new Dictionary<long, CrossingPoly>();
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.offMeshCons == null) continue;
            long baseRef = mesh.GetPolyRefBase(tile);
            for (int i = 0; i < tile.data.header.offMeshConCount; i++)
            {
                int c = tile.data.offMeshCons[i].userId - Fdp.Toolkit.Navigation.CrossingLinks.FirstUserId;
                if ((uint)c < (uint)crossings.Count) map[baseRef | (long)(tile.data.header.offMeshBase + i)] = new CrossingPoly(crossings[c].Length, crossings[c].Bridges);
            }
        }
        return map;
    }

    /// <summary>⭐ <c>CE-5096</c> (B5 ④, G9) — the area of a BUILT-UP block on the outer mesh: the filter prices it as a wood (infantry a little, a tracked vehicle
    /// a lot) and closes it to a wheeled vehicle. ⛔ Not 9 as first designed (the shallows took it); 16…35 are the vehicles' water.</summary>
    public const int BuiltUpArea = 36;

    /// <summary>⭐ <c>CE-5095</c> / <c>CE-5096</c> — the area of an outer cell steeper than a vehicle's limit (20–46°): infantry walks it as ground, no vehicle enters.</summary>
    public const int SteepArea = 37;

    /// <summary>
    /// ⭐⭐ <c>CE-5096</c> (sparse terrain B5 ④, §16 "Areas") — the outer mesh's area volumes, in marking order (Recast keeps the last): the WOODS, the BUILT-UP areas,
    /// then the STREETS — every road's corridor, reaching one outer cell each side of its line, reopened as plain ground, so a town is closed to wheels between
    /// its houses and open along its streets. A road is stamped only where it can meet a wood or a town.
    /// </summary>
    public static IReadOnlyList<Volume> OuterAreas(TerrainWorld world, float cell)
    {
        if (world.Outer is not { } outer) return Array.Empty<Volume>();
        float lo = outer.Grid.MinZ - 2f, hi = outer.Grid.MaxZ + 2f;
        var list = new List<Volume>(Woods(world, lo, hi));
        foreach (var ring in outer.BuiltUp ?? Array.Empty<Vector2[]>())
        {
            var t = PolygonMath.Triangulate(ring);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector2 a = ring[t[i]], b = ring[t[i + 1]], c = ring[t[i + 2]];
                list.Add(new Volume(-1, new[] { a.X, lo, a.Y, b.X, lo, b.Y, c.X, lo, c.Y }, lo, hi) { Area = BuiltUpArea });
            }
        }
        if (outer.Steep is { } steep)   // ⭐ CE-5096 — the steep band, one quad per run of cells in a row
        {
            var o = outer.Grid.Origin; float c0 = outer.Grid.CellSize;
            for (int r = 0; r < steep.Rows; r++)
                for (int c = 0; c < steep.Cols; c++)
                {
                    if (!Band(steep[c, r])) continue;
                    int from = c;
                    while (c + 1 < steep.Cols && Band(steep[c + 1, r])) c++;
                    float x0 = o.X + from * c0, x1 = o.X + (c + 1) * c0, y0 = o.Y + r * c0, y1 = y0 + c0;
                    list.Add(new Volume(-1, new[] { x0, lo, y0, x1, lo, y0, x1, lo, y1, x0, lo, y1 }, lo, hi) { Area = SteepArea });
                }
            static bool Band(int degrees) => degrees > TerrainSteepGrid.VehicleLimitDegrees && degrees <= TerrainSteepGrid.InfantryCutDegrees;
        }
        if (list.Count == 0 || outer.Roads == null) return list;
        var boxes = new (Vector2 Min, Vector2 Max)[list.Count];
        for (int i = 0; i < boxes.Length; i++)
        {
            var v = list[i].Verts;
            Vector2 mn = new(float.MaxValue), mx = new(float.MinValue);
            for (int k = 0; k + 2 < v.Length; k += 3) { var p = new Vector2(v[k], v[k + 2]); mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
            boxes[i] = (mn, mx);
        }
        float half = cell;
        foreach (var chain in outer.Roads)
        {
            var road = chain.Line;
            int from = 0;
            for (int i = 1; i < road.Length; i++)
            {
                // the straight run from road[from]: it goes on while the next point stays on it
                if (i + 1 < road.Length)
                {
                    var run = Vector2.Normalize(road[i] - road[from]); var next = Vector2.Normalize(road[i + 1] - road[i]);
                    if (Vector2.Dot(run, next) > 0.9999f) continue;
                }
                Vector2 a = road[from], b = road[i];
                from = i;
                if (a == b) continue;
                Vector2 lower = Vector2.Min(a, b) - new Vector2(half), upper = Vector2.Max(a, b) + new Vector2(half);
                bool near = false;
                foreach (var (mn, mx) in boxes) if (lower.X <= mx.X && upper.X >= mn.X && lower.Y <= mx.Y && upper.Y >= mn.Y) { near = true; break; }
                if (!near) continue;
                var d = Vector2.Normalize(b - a) * half; var n = new Vector2(-d.Y, d.X);
                Vector2 p0 = a - d + n, p1 = b + d + n, p2 = b + d - n, p3 = a - d - n;
                list.Add(new Volume(-1, new[] { p0.X, lo, p0.Y, p1.X, lo, p1.Y, p2.X, lo, p2.Y, p3.X, lo, p3.Y }, lo, hi) { Area = GroundArea });
            }
        }
        return list;
    }

    /// <summary>The Recast area id of a doorway's polygons (the ordinary walkable area is 63).</summary>
    public const int DoorArea = 2;

    /// <summary>How far the marked box reaches beyond the wall on each side (≥ the infantry radius, so the passage is covered).</summary>
    public const float ReachMetres = 0.4f;

    /// <summary>The marked box's height above the sill (a person's height, with margin).</summary>
    public const float HeightMetres = 2.2f;

    /// <summary>One doorway: its door index in <see cref="TerrainWorld.Doors"/> and its box in RECAST space (Y-up).</summary>
    public readonly record struct Volume(int Door, float[] Verts, float MinY, float MaxY)
    {
        /// <summary>⭐ CE-4369 — the area the volume marks (<see cref="DoorArea"/> for a doorway, <see cref="WoodsArea"/> for a wood).</summary>
        public int Area { get; init; } = DoorArea;

        /// <summary>⭐⭐ <c>CE-3844</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-3) — the layers the volume marks; 0 = EVERY layer (every volume before CE-3844). The shore band's
        /// water marks the infantry layer only, the vehicle layer's water the vehicle layer only: the baker files each tile's volumes per layer (its list, its geometry, its key).</summary>
        public Fdp.Toolkit.Navigation.NavLayerMask Layers { get; init; }

        /// <summary>⭐ CE-3844 — does the volume mark <paramref name="layer"/>?</summary>
        public bool Marks(Fdp.Toolkit.Navigation.NavLayerMask layer) => Layers == 0 || (Layers & layer) != 0;
    }

    /// <summary>
    /// ⭐ <c>CE-4369</c> (L-7, R-4190 T-3, docs/DESIGN_Terrain_World.md §11) — the area id a wood's spans carry: the polygons stay walkable and
    /// the query filter prices them per mover (<see cref="DoorAwareQueryFilter"/>). A doorway's area wins where both overlap (marked after).
    /// </summary>
    public const int WoodsArea = 3;

    /// <summary>⭐ CE-4369 — the woods of <paramref name="world"/> as convex volumes (each forest surface's triangles), in RECAST
    /// coordinates, spanning the ground's whole height range: the bake marks their spans <see cref="WoodsArea"/>.</summary>
    public static IReadOnlyList<Volume> Woods(TerrainWorld world)
    {
        var (zMin, zMax) = world.GroundZRange();   // ⭐ CE-5094 — every inset
        return Woods(world, zMin - 2f, zMax + 2f);
    }

    /// <summary>⭐ <c>CE-5096</c> — the woods' volumes between <paramref name="lo"/> and <paramref name="hi"/> (the outer mesh's own height range).</summary>
    public static IReadOnlyList<Volume> Woods(TerrainWorld world, float lo, float hi)
    {
        var list = new List<Volume>();
        foreach (var s in world.Surfaces)
        {
            if (s.Type != TerrainSurfaceType.Forest) continue;
            for (int t = 0; t + 2 < s.Triangles.Length; t += 3)
            {
                var verts = new float[9];
                for (int k = 0; k < 3; k++)
                {
                    var p = s.Polygon[s.Triangles[t + k]];
                    verts[k * 3 + 0] = p.X; verts[k * 3 + 1] = lo; verts[k * 3 + 2] = p.Y;
                }
                list.Add(new Volume(-1, verts, lo, hi) { Area = WoodsArea });
            }
        }
        return list;
    }

    /// <summary>
    /// ⭐⭐ <c>CE-4591</c> (P-4 part 2; 📄 docs/DESIGN_Ground_Patches_And_Road_Blockage.md G-9, D-2 R-4233) — the area id a crater's spans carry: EVERY vehicle keeps
    /// out (<see cref="DoorAwareQueryFilter"/> refuses it to a mover that cannot open doors), infantry crosses at its plain cost. Marked after the woods, before
    /// the doorways.
    /// </summary>
    public const int CraterArea = 4;

    /// <summary>The sides of the polygon a crater's disc is marked with.</summary>
    public const int CraterSides = 12;

    /// <summary>
    /// ⭐ <c>CE-4591</c> — the craters baked into <paramref name="world"/>'s height grid (<see cref="TerrainWorld.HeightCraters"/>) as convex volumes in RECAST
    /// coordinates: a fan of <see cref="CraterSides"/> triangles round each changed disc (rim included), spanning from below its bowl to above its rim.
    /// </summary>
    public static IReadOnlyList<Volume> Craters(TerrainWorld world)
    {
        var craters = world.HeightCraters;
        if (craters == null || craters.Count == 0) return Array.Empty<Volume>();
        var list = new List<Volume>(craters.Count * CraterSides);
        for (int i = 0; i < craters.Count; i++)
        {
            var c = craters[i];
            float o = c.OuterRadius / MathF.Cos(MathF.PI / CraterSides);   // the polygon holds the whole disc
            float ground = world.BareGroundHeightAt(c.Centre.X, c.Centre.Y);
            float lo = ground - c.Depth - 2f, hi = ground + c.Rim + 2f;
            for (int k = 0; k < CraterSides; k++)
            {
                float a0 = 2f * MathF.PI * k / CraterSides, a1 = 2f * MathF.PI * (k + 1) / CraterSides;
                var verts = new float[9]
                {
                    c.Centre.X, lo, c.Centre.Y,
                    c.Centre.X + o * MathF.Cos(a0), lo, c.Centre.Y + o * MathF.Sin(a0),
                    c.Centre.X + o * MathF.Cos(a1), lo, c.Centre.Y + o * MathF.Sin(a1),
                };
                list.Add(new Volume(-1, verts, lo, hi) { Area = CraterArea });
            }
        }
        return list;
    }

    /// <summary>
    /// ⭐ <c>CE-4593</c> (P-6, G-28, D-2) — every OBSTACLE-class ground shape (a ditch, an anti-tank ditch) as a convex volume of <see cref="CraterArea"/> (the area every
    /// vehicle keeps out of, infantry crosses): its quad grown by its banks, spanning below its floor to above the ground.
    /// </summary>
    public static IReadOnlyList<Volume> Ditches(TerrainWorld world)
    {
        List<Volume>? list = null;
        foreach (var s in world.GroundShapes)
        {
            if (s.Mode == Fdp.Toolkit.Terrain.GroundShapeMode.V)
            {
                // ⭐ CE-13036 (VT-1/VT-9) — a V trench (an obstacle) is closed to vehicles, its board floor cheap ground for infantry: per segment a volume of the V's width, spanning below the V's floor to above the ground
                // ⭐ CE-13056 — per ≤ 2 m piece: the BOARDS' spans carry the trench area (an obstacle), and every walkable span of the V's own bottom UNDER them (> 0.7 m below the boards) is made NOT walkable
                // (area 0) — the boards are the only floor, the climb links the only way in or out. 📐 the earlier volume spanned the ground's carved height −4 … −2, i.e. it stamped the bottom and missed the boards.
                bool obstacle = s.Obstacle;
                int vArea = Fdp.Toolkit.Terrain.FightingPositions.IsTrench(s) ? TrenchArea : CraterArea;
                for (int i = 0; i + 1 < s.Polygon.Length; i++)
                {
                    var a0 = s.Polygon[i]; var b0 = s.Polygon[i + 1]; var dir = b0 - a0; float len = dir.Length(); if (len < 1e-3f) continue;
                    dir /= len; var n = new Vector2(-dir.Y, dir.X) * GroundShapes.VHalfWidth;
                    int pieces = Math.Max(1, (int)MathF.Ceiling(len / 2f));
                    for (int k = 0; k < pieces; k++)
                    {
                        var p0 = a0 + dir * (len * k / pieces); var p1 = a0 + dir * (len * (k + 1) / pieces);
                        var m = (p0 + p1) * 0.5f; float zb = Fdp.Toolkit.Terrain.FightingPositions.BoardZ(world, m);
                        float g = world.BareGroundHeightAt(m.X, m.Y);
                        var q4 = new[] { p0 - dir * 0.5f + n, p0 - dir * 0.5f - n, p1 + dir * 0.5f - n, p1 + dir * 0.5f + n };
                        foreach (var (pa, pb, pd) in new[] { (q4[0], q4[1], q4[2]), (q4[0], q4[2], q4[3]) })
                        {
                            if (obstacle)
                                (list ??= new List<Volume>()).Add(new Volume(-1, new float[] { pa.X, zb - 0.6f, pa.Y, pb.X, zb - 0.6f, pb.Y, pd.X, zb - 0.6f, pd.Y }, zb - 0.6f, zb + 2f) { Area = vArea });
                            float nlo = g - 2f;   // under the V's own floor
                            (list ??= new List<Volume>()).Add(new Volume(-1, new float[] { pa.X, nlo, pa.Y, pb.X, nlo, pb.Y, pd.X, nlo, pd.Y }, nlo, zb - 0.7f) { Area = 0 });
                        }
                    }
                }
                continue;
            }
            if (!s.Obstacle || s.Polygon.Length != 4) continue;
            var c = (s.Polygon[0] + s.Polygon[2]) * 0.5f;
            float ground = world.BareGroundHeightAt(c.X, c.Y);
            float lo = ground - MathF.Abs(s.Value) - 2f, hi = ground + 2f;
            int area = Fdp.Toolkit.Terrain.FightingPositions.IsTrench(s) ? TrenchArea : CraterArea;   // ⭐ CE-13016 (TR-1) — a trench is cheaper ground for infantry; the one trench rule
            float grow = GroundShapes.SkirtOf(s);   // ⭐ CE-13002 — the banks the ground was built with (one rule; was a copy of CE-4593's 0.6·d + 0.3)
            var q = new Vector2[4];
            for (int k = 0; k < 4; k++) { var v = s.Polygon[k] - c; q[k] = s.Polygon[k] + (v.LengthSquared() > 1e-9f ? Vector2.Normalize(v) * grow : Vector2.Zero); }
            foreach (var (a, b, d) in new[] { (q[0], q[1], q[2]), (q[0], q[2], q[3]) })
                (list ??= new List<Volume>()).Add(new Volume(-1, new float[] { a.X, lo, a.Y, b.X, lo, b.Y, d.X, lo, d.Y }, lo, hi) { Area = area });
        }
        return (IReadOnlyList<Volume>?)list ?? Array.Empty<Volume>();
    }

    // ── ⭐⭐ CE-4624 MS-T3 (DESIGN_Minefields.md MR-3, MR-20) — MINEFIELDS: composite areas, stamped after the woods and craters ─────────────────────────────────────────────────────

    /// <summary>
    /// The area id of a minefield's spans over plain ground (= <see cref="Minefields.NavArea"/>). ⚠ ONE area per span and a later stamp wins, so a field over a wood or a crater would
    /// have erased what is underneath (wheels into the wood, vehicles through the crater): the field is stamped as COMPOSITES — <see cref="MinefieldWoodsArea"/> over a wood,
    /// <see cref="MinefieldCraterArea"/> over a crater or ditch — cut by GEOMETRY (the field's triangles clipped against the wood's and the crater's volumes), so every area test
    /// that asks "is this a wood / a crater?" must ask <see cref="IsWoods"/> / <see cref="IsCrater"/>, never <c>== WoodsArea</c>.
    /// </summary>
    public const int MinefieldArea = Fdp.Toolkit.Terrain.Minefields.NavArea;   // 5
    /// <summary>The composite area of a minefield over a wood (free ids 6, 7 measured: only 2, 3, 4, 5 and Recast's 63 are used).</summary>
    public const int MinefieldWoodsArea = 6;
    /// <summary>The composite area of a minefield over a crater or a ditch.</summary>
    public const int MinefieldCraterArea = 7;
    /// <summary>Recast's walkable ground (<c>RC_WALKABLE_AREA</c>) — what a lane restores where nothing else lies underneath.</summary>
    public const int GroundArea = 63;

    /// <summary>True for the plain wood area and its minefield composite.</summary>
    public static bool IsWoods(int area) => area == WoodsArea || area == MinefieldWoodsArea;
    /// <summary>True for the plain crater area and its minefield composite.</summary>
    public static bool IsCrater(int area) => area == CraterArea || area == MinefieldCraterArea || area == TrenchArea;   // ⭐ CE-13016 — a trench is a crater to every vehicle

    /// <summary>⭐ <c>CE-13016</c> (DESIGN_Terrain_Height §10.2 TR-1) — the area a TRENCH floor carries (<see cref="Fdp.Toolkit.Terrain.FightingPositions.IsTrench"/>):
    /// still a crater to every vehicle (<see cref="IsCrater"/>), and CHEAPER ground for infantry (<see cref="DoorAwareQueryFilter.TrenchCostFactor"/>). Free id: 2–7 and 63 in use.</summary>
    public const int TrenchArea = 8;

    /// <summary>⭐ <c>CE-13016</c> — is <paramref name="area"/> a trench floor?</summary>
    public static bool IsTrench(int area) => area == TrenchArea;
    /// <summary>True for a minefield area (plain or composite).</summary>
    public static bool IsMinefield(int area) => area == MinefieldArea || area == MinefieldWoodsArea || area == MinefieldCraterArea
                                                || area == MinefieldShallowArea || area == MinefieldWadeArea || area == MinefieldSwimArea   // ⭐ CE-3824 — a field under water
                                                || Fdp.Toolkit.Navigation.WaterCrossing.IsMinefield(area);   // ⭐ CE-3842 (VW-3) — a mined ford / brook / deep reach (26…35)

    // ── ⭐⭐ CE-3824 (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R1 / R1a) — THE SHORE BAND'S WATER: three areas by depth, closed unless the move MAY SWIM ─────────────

    /// <summary>⭐ CE-3824 — the band's water no deeper than <see cref="Fdp.Toolkit.Terrain.Swim.WadeDepthM"/> (0.5 m): he walks it. Free ids: 2–8 and 63 in use.</summary>
    public const int ShallowArea = 9;
    /// <summary>⭐ CE-3824 — the band's water over <see cref="Fdp.Toolkit.Terrain.Swim.WadeDepthM"/> and no deeper than <see cref="Fdp.Toolkit.Terrain.Swim.DeepM"/> (1.2 m): he wades.</summary>
    public const int WadeArea = 10;
    /// <summary>⭐ CE-3824 — the band's water deeper than <see cref="Fdp.Toolkit.Terrain.Swim.DeepM"/>: he swims.</summary>
    public const int SwimArea = 11;
    /// <summary>⭐ CE-3824 — the composite of a minefield over shallow water (the <see cref="MinefieldWoodsArea"/> precedent: one area per span, so a field over water must stay water).</summary>
    public const int MinefieldShallowArea = 12;
    /// <summary>⭐ CE-3824 — a minefield over wading water.</summary>
    public const int MinefieldWadeArea = 13;
    /// <summary>⭐ CE-3824 — a minefield over swimming water.</summary>
    public const int MinefieldSwimArea = 14;

    /// <summary>
    /// ⭐⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5) — a slow vessel's hull CUT from the infantry mesh: the spans under its walls (swept by its drift)
    /// carry this area. CLOSED to every filter but a boarding one (<see cref="DoorAwareQueryFilter.BoardHull"/>), which opens THAT hull's polygons at <see cref="DoorAwareQueryFilter.HullBoardCostFactor"/>.
    /// Marked LAST (after the doorways), so a hull over water, a wood or a minefield is a hull.
    /// </summary>
    public const int HullArea = 15;

    /// <summary>⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-6b) — is <paramref name="area"/> the VEHICLE layer's water (fords, deep water, brooks; 16…35 with their
    /// minefield composites — <see cref="Fdp.Toolkit.Navigation.WaterCrossing"/>)? CLOSED in the base filter: only a filter made <see cref="DoorAwareQueryFilter.WithFording"/> opens it.</summary>
    public static bool IsVehicleWater(int area) => Fdp.Toolkit.Navigation.WaterCrossing.IsVehicleWater(area);

    /// <summary>⭐ CE-3824 — is <paramref name="area"/> the band's water (plain or under a minefield)? ⛔ Never <c>== SwimArea</c>: ask this.</summary>
    public static bool IsWater(int area) => area >= ShallowArea && area <= MinefieldSwimArea;

    /// <summary>
    /// ⭐ CE-3824 R1a — what a metre of <paramref name="area"/> costs relative to walking: the gait's own speeds (walk 1.5 m/s, wade <see cref="Fdp.Toolkit.Terrain.Swim.WadeSpeedMps"/>,
    /// swim <see cref="Fdp.Toolkit.Terrain.Swim.SpeedMps"/>) ⇒ shallow ×1, wade ×1.5, swim ×2.1 — derived, not a deterrent (whether he may enter at all is the filter's water include). 1 on land. Every
    /// factor is ≥ 1, so the A* heuristic stays admissible (§4 ③).
    /// </summary>
    public static float WaterCostFactor(int area) => area switch
    {
        WadeArea or MinefieldWadeArea => WadeCostFactor,
        SwimArea or MinefieldSwimArea => SwimCostFactor,
        _ => 1f,
    };

    /// <summary>⭐ CE-3824 R1a — walk ÷ wade (1.5 / 1.0).</summary>
    public const float WadeCostFactor = 1.5f;
    /// <summary>⭐ CE-3824 R1a — walk ÷ swim (1.5 / 0.7 ≈ 2.1).</summary>
    public const float SwimCostFactor = 2.1f;

    /// <summary>⭐ CE-3824 — the minefield composite of a water area (a field laid under water keeps the water's depth class).</summary>
    public static int MinefieldOver(int waterArea) => waterArea switch
    {
        ShallowArea => MinefieldShallowArea, WadeArea => MinefieldWadeArea, SwimArea => MinefieldSwimArea,
        _ when Fdp.Toolkit.Navigation.WaterCrossing.IsVehicleWater(waterArea) && !Fdp.Toolkit.Navigation.WaterCrossing.IsMinefield(waterArea)
            => waterArea + Fdp.Toolkit.Navigation.WaterCrossing.MinefieldOffset,   // ⭐ CE-3844 (VW-3) — a mined ford / brook / deep reach (26…35)
        _ => MinefieldArea,
    };

    /// <summary>
    /// ⭐ <c>CE-4624</c> MS-T3 — the minefields of <paramref name="world"/> as convex volumes in RECAST coordinates, to be stamped AFTER <paramref name="woods"/> and <paramref name="craters"/> and before the doorways:
    /// ① each field's ear-clipped triangles as <see cref="MinefieldArea"/>; ② each triangle ∩ each wood triangle as <see cref="MinefieldWoodsArea"/>, ∩ each crater / ditch piece as <see cref="MinefieldCraterArea"/>
    /// (a crater wins over a wood, as the plain stamps do); ③ each LANE (a strip, authored or cleared at runtime) ∩ the field's triangles restoring what lies underneath — <see cref="GroundArea"/>, then the wood
    /// and the crater pieces again — so a lane is a passage in the mesh whose polygons the filter can price for who may USE it. Spans the ground's whole height range, like the woods.
    /// </summary>
    public static IReadOnlyList<Volume> Minefields(TerrainWorld world, IReadOnlyList<Volume> woods, IReadOnlyList<Volume> craters)
        => Minefields(world, woods, craters, Array.Empty<Volume>());

    /// <summary>⭐ <c>CE-3824</c> — as above, with the shore band's WATER volumes (<see cref="BandWater.Volumes"/>): a field's triangle ∩ a water piece becomes the composite of that depth
    /// (<see cref="MinefieldOver"/>), and a lane over water restores the water, exactly as woods and craters (the same clipping).</summary>
    public static IReadOnlyList<Volume> Minefields(TerrainWorld world, IReadOnlyList<Volume> woods, IReadOnlyList<Volume> craters, IReadOnlyList<Volume> water)
    {
        if (world.Minefields.Count == 0) return Array.Empty<Volume>();
        var (zMin, zMax) = world.GroundZRange(); float lo = zMin - 2f, hi = zMax + 2f;   // ⭐ CE-5094 — every inset
        var list = new List<Volume>();
        var woodTris = TrianglesOf(woods);
        var craterTris = TrianglesOf(craters);
        var waterTris = TrianglesOf(water);   // ⭐ CE-3824 — index-aligned with water (its Area says the depth class)
        var fieldTris = new List<Vector2[]>[world.Minefields.Count];
        for (int f = 0; f < fieldTris.Length; f++)
        {
            var field = world.Minefields[f];
            var tris = fieldTris[f] = new List<Vector2[]>();
            var idx = PolygonMath.Triangulate(field.Outline);
            for (int t = 0; t + 2 < idx.Length; t += 3)
                tris.Add(new[] { field.Outline[idx[t]], field.Outline[idx[t + 1]], field.Outline[idx[t + 2]] });
            AddClearanceRing(field.Outline, MinePattern.RouteClearance(field.Params), tris);   // ⭐ CE-4655 — the ring outside: a route round the field keeps its clearance
            foreach (var tri in tris) list.Add(Vol(tri, lo, hi, MinefieldArea));
        }
        for (int f = 0; f < fieldTris.Length; f++)
            foreach (var tri in fieldTris[f])
                foreach (var w in woodTris) if (Clip(tri, w) is { } p) list.Add(Vol(p, lo, hi, MinefieldWoodsArea));
        for (int f = 0; f < fieldTris.Length; f++)
            foreach (var tri in fieldTris[f])
                foreach (var c in craterTris) if (Clip(tri, c) is { } p) list.Add(Vol(p, lo, hi, MinefieldCraterArea));
        for (int f = 0; f < fieldTris.Length; f++)   // ⭐ CE-3824 — a field under water stays water (its depth class), mined
            foreach (var tri in fieldTris[f])
                for (int w = 0; w < waterTris.Count; w++) if (Clip(tri, waterTris[w]) is { } p) list.Add(Vol(p, water[w].MinY, water[w].MaxY, MinefieldOver(water[w].Area)) with { Layers = water[w].Layers });   // ⭐ CE-3844 — on the water's own layer
        for (int f = 0; f < fieldTris.Length; f++)
            foreach (var lane in world.Minefields[f].Lanes)
            {
                if (!(lane.Width > 0f)) continue;
                var strip = LaneStrip(lane, MinePattern.RouteClearance(world.Minefields[f].Params));   // ⭐ CE-4655 — on through the ring at both ends
                foreach (var tri in fieldTris[f])
                {
                    if (Clip(tri, strip) is not { } piece) continue;
                    list.Add(Vol(piece, lo, hi, GroundArea));
                    foreach (var w in woodTris) if (Clip(piece, w) is { } p) list.Add(Vol(p, lo, hi, WoodsArea));
                    foreach (var c in craterTris) if (Clip(piece, c) is { } p) list.Add(Vol(p, lo, hi, CraterArea));
                    for (int w = 0; w < waterTris.Count; w++) if (Clip(piece, waterTris[w]) is { } p) list.Add(Vol(p, water[w].MinY, water[w].MaxY, water[w].Area) with { Layers = water[w].Layers });   // ⭐ CE-3824 — a lane through water is water (⭐ CE-3844 — on its own layer)
                }
            }
        return list;
    }

    private static Volume Vol(Vector2[] poly, float lo, float hi, int area)
    {
        var verts = new float[poly.Length * 3];
        for (int i = 0; i < poly.Length; i++) { verts[i * 3] = poly[i].X; verts[i * 3 + 1] = lo; verts[i * 3 + 2] = poly[i].Y; }
        return new Volume(-1, verts, lo, hi) { Area = area };
    }

    /// <summary>The XZ footprints (engine x, y) of volumes' triangles / convex polygons.</summary>
    private static List<Vector2[]> TrianglesOf(IReadOnlyList<Volume> volumes)
    {
        var list = new List<Vector2[]>(volumes.Count);
        foreach (var v in volumes)
        {
            int n = v.Verts.Length / 3;
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) p[i] = new Vector2(v.Verts[i * 3], v.Verts[i * 3 + 2]);
            list.Add(p);
        }
        return list;
    }

    /// <summary>The strip a lane covers: its segment grown to its width on both sides (a convex quad).</summary>
    public static Vector2[] LaneStrip(MinefieldLane lane) => LaneStrip(lane, 0f);

    /// <summary>⭐ CE-4655 — the strip run on by <paramref name="extend"/> m past both ends (through the field's clearance ring).</summary>
    public static Vector2[] LaneStrip(MinefieldLane lane, float extend)
    {
        var d = lane.B - lane.A; float len = d.Length();
        var dir = len > 1e-4f ? d / len : Vector2.UnitX;
        var n = new Vector2(-dir.Y, dir.X) * (lane.Width * 0.5f);
        var a = lane.A - dir * extend; var b = lane.B + dir * extend;
        return new[] { a - n, b - n, b + n, a + n };
    }

    /// <summary>
    /// ⭐ CE-4655 — the field's CLEARANCE RING as convex pieces (each a quad): per outline edge the band <paramref name="clearance"/> m outside it, and per vertex the
    /// parallelogram between its two edges' outward normals (fills a convex corner; at a reflex one it lies over the field, the same area). Stamped as the field.
    /// </summary>
    public static void AddClearanceRing(Vector2[] outline, float clearance, List<Vector2[]> into)
    {
        int n = outline.Length;
        if (n < 3 || !(clearance > 0f)) return;
        float area2 = 0f;
        for (int i = 0, j = n - 1; i < n; j = i++) area2 += outline[j].X * outline[i].Y - outline[i].X * outline[j].Y;
        float side = area2 >= 0f ? 1f : -1f;   // counter-clockwise ⇒ the outward normal of a→b is (dy, −dx)
        Vector2 Out(Vector2 a, Vector2 b)
        {
            var d = b - a; float len = d.Length();
            return len < 1e-5f ? Vector2.Zero : new Vector2(d.Y, -d.X) / len * side * clearance;
        }
        for (int i = 0; i < n; i++)
        {
            var a = outline[i]; var b = outline[(i + 1) % n];
            var o = Out(a, b);
            if (o == Vector2.Zero) continue;
            into.Add(new[] { a, b, b + o, a + o });
            var prev = outline[(i - 1 + n) % n];
            var op = Out(prev, a);
            if (op != Vector2.Zero) into.Add(new[] { a, a + op, a + op + o, a + o });
        }
    }

    /// <summary>
    /// The intersection of two CONVEX polygons (Sutherland–Hodgman, either winding), or null when it is empty or a sliver (area &lt; 0.05 m²).
    /// </summary>
    public static Vector2[]? Clip(Vector2[] subject, Vector2[] clip)
    {
        // quick reject on the boxes
        float sx0 = float.MaxValue, sy0 = float.MaxValue, sx1 = float.MinValue, sy1 = float.MinValue, cx0 = float.MaxValue, cy0 = float.MaxValue, cx1 = float.MinValue, cy1 = float.MinValue;
        foreach (var p in subject) { sx0 = MathF.Min(sx0, p.X); sx1 = MathF.Max(sx1, p.X); sy0 = MathF.Min(sy0, p.Y); sy1 = MathF.Max(sy1, p.Y); }
        foreach (var p in clip) { cx0 = MathF.Min(cx0, p.X); cx1 = MathF.Max(cx1, p.X); cy0 = MathF.Min(cy0, p.Y); cy1 = MathF.Max(cy1, p.Y); }
        if (sx0 > cx1 || sx1 < cx0 || sy0 > cy1 || sy1 < cy0) return null;

        bool ccw = PolygonMath.SignedArea2(clip) > 0f;
        var output = new List<Vector2>(subject);
        for (int e = 0; e < clip.Length && output.Count > 0; e++)
        {
            var a = clip[e]; var b = clip[(e + 1) % clip.Length];
            if (!ccw) (a, b) = (b, a);
            var input = output; output = new List<Vector2>(input.Count + 2);
            for (int i = 0; i < input.Count; i++)
            {
                var cur = input[i]; var prev = input[(i + input.Count - 1) % input.Count];
                float sCur = Side(a, b, cur), sPrev = Side(a, b, prev);
                if (sCur >= 0f)
                {
                    if (sPrev < 0f) output.Add(Cross(a, b, prev, cur));
                    output.Add(cur);
                }
                else if (sPrev >= 0f) output.Add(Cross(a, b, prev, cur));
            }
        }
        if (output.Count < 3 || MathF.Abs(PolygonMath.SignedArea2(output)) < 0.1f) return null;
        return output.ToArray();

        static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
        static Vector2 Cross(Vector2 a, Vector2 b, Vector2 p, Vector2 q)
        {
            float sp = Side(a, b, p), sq = Side(a, b, q), t = sp / (sp - sq);
            return p + (q - p) * t;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-4624</c> MS-T3 (MR-3, KR-14) — the polygons of <paramref name="mesh"/> that belong to a minefield: a polygon with a minefield area (<see cref="IsMinefield"/>) or lying in a lane strip of a field it is inside,
    /// each with its field, its lane (−1 = the field proper) and the knowledge cells it covers. Built once after the bake (the <see cref="DoorPolys"/> precedent), read-only afterwards.
    /// </summary>
    /// <summary>⭐ CE-13016 (TR-3) — how many (ground) polygons of <paramref name="mesh"/> carry <paramref name="area"/>; once per layer at a bake.</summary>
    public static int CountArea(DtNavMesh mesh, int area)
    {
        int n = 0;
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            for (int p = 0; p < tile.data.header.polyCount; p++)
                if (tile.data.polys[p].GetPolyType() != DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION && tile.data.polys[p].GetArea() == area) n++;
        }
        return n;
    }

    public static MinefieldPolyMap MinefieldPolys(DtNavMesh mesh, TerrainWorld world)
    {
        var fields = world.Minefields;
        if (fields.Count == 0) return MinefieldPolyMap.Empty;
        var map = new Dictionary<long, MinePoly>();
        var pts = new List<Vector2>(8);
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            var data = tile.data;
            long baseRef = mesh.GetPolyRefBase(tile);
            for (int p = 0; p < data.header.polyCount; p++)
            {
                var poly = data.polys[p];
                if (poly.GetPolyType() == DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION) continue;
                pts.Clear();
                var c = Vector2.Zero;
                for (int j = 0; j < poly.vertCount; j++)
                {
                    int v = poly.verts[j] * 3;
                    var q = new Vector2(data.verts[v], data.verts[v + 2]);   // engine x, y = Recast x, z
                    pts.Add(q); c += q;
                }
                if (pts.Count < 3) continue;
                c /= pts.Count;
                bool mine = IsMinefield(poly.GetArea());
                int fi = -1;
                for (int f = 0; f < fields.Count; f++) if (fields[f].Contains(c)) { fi = f; break; }
                if (fi < 0)
                {
                    if (!mine) continue;
                    // a thin polygon along the outline can have its centre just outside it: take the field whose box (grown 2 m) holds the centre
                    for (int f = 0; f < fields.Count; f++)
                    {
                        float g = MinePattern.RouteClearance(fields[f].Params) + 2f;   // ⭐ CE-4655 — a ring polygon lies up to the clearance outside the outline
                        if (c.X >= fields[f].Min.X - g && c.X <= fields[f].Max.X + g && c.Y >= fields[f].Min.Y - g && c.Y <= fields[f].Max.Y + g) { fi = f; break; }
                    }
                    if (fi < 0) continue;
                }
                int lane = fields[fi].LaneAt(c, 0.25f, MinePattern.RouteClearance(fields[fi].Params));   // ⭐ CE-4655 — a lane runs on through the ring
                if (!mine && lane < 0) continue;
                map[baseRef | (long)p] = new MinePoly { Field = fi, Lane = lane, Cells = CellsOf(fields[fi], pts, c) };
            }
        }
        return map.Count == 0 ? MinefieldPolyMap.Empty : new MinefieldPolyMap(fields, map);
    }

    /// <summary>The knowledge cells a (convex) polygon touches: those holding a vertex, an edge midpoint or the centre, and every cell whose centre lies inside it.</summary>
    private static int[] CellsOf(TerrainMinefield field, List<Vector2> poly, Vector2 centre)
    {
        var g = field.Grid;
        var cells = new SortedSet<int>();
        void Add(Vector2 p)
        {
            MinefieldKnowledgeOps.CellOf(g, p, out int col, out int row);
            col = Math.Clamp(col, 0, g.Cols - 1); row = Math.Clamp(row, 0, g.Rows - 1);
            cells.Add(row * MinefieldKnowledge.MaxCols + col);
        }
        Add(centre);
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < poly.Count; i++)
        {
            Add(poly[i]); Add((poly[i] + poly[(i + 1) % poly.Count]) * 0.5f);
            x0 = MathF.Min(x0, poly[i].X); x1 = MathF.Max(x1, poly[i].X); y0 = MathF.Min(y0, poly[i].Y); y1 = MathF.Max(y1, poly[i].Y);
        }
        // every cell whose centre is inside: scan the cells of the box's corners in the field frame
        var corners = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1) };
        float u0 = float.MaxValue, v0 = float.MaxValue, u1 = float.MinValue, v1 = float.MinValue;
        foreach (var k in corners)
        {
            var uv = MinePattern.ToField(k, g.Anchor, g.OrientationDeg) - g.OriginUv;
            u0 = MathF.Min(u0, uv.X); u1 = MathF.Max(u1, uv.X); v0 = MathF.Min(v0, uv.Y); v1 = MathF.Max(v1, uv.Y);
        }
        int c0 = Math.Max(0, (int)MathF.Floor(u0 / g.Cell)), c1 = Math.Min(g.Cols - 1, (int)MathF.Floor(u1 / g.Cell));
        int r0 = Math.Max(0, (int)MathF.Floor(v0 / g.Cell)), r1 = Math.Min(g.Rows - 1, (int)MathF.Floor(v1 / g.Cell));
        for (int r = r0; r <= r1; r++)
            for (int col = c0; col <= c1; col++)
                if (PolygonMath.Contains(poly, MinefieldKnowledgeOps.CentreOf(g, col, r))) cells.Add(r * MinefieldKnowledge.MaxCols + col);
        var arr = new int[cells.Count];
        cells.CopyTo(arr);
        return arr;
    }

    /// <summary>Nobody walks here (Recast's null area).</summary>
    public const int NoWalkArea = 0;

    /// <summary>A window whose sill is at most this high over its floor (m) is low enough to step onto (the mover's 0.4 m step, a voxel, a rise of the ground outside).</summary>
    public const float LowSillMetres = 0.7f;

    /// <summary>
    /// ⭐⭐ <c>CE-13469</c> (the user, live: <i>"they both went into a house through a window (big and with very low parapet …) but with glass, instead of going through the door"</i>; 📄 docs/DESIGN_Glass_Windows.md D-11) —
    /// every GLAZED window low enough to step onto is no way: its sill is marked unwalkable, in every layer. 📐 The shops' display windows have a sill of 0.4 m, exactly a man's step: six of eight passers-by and a dog walked
    /// in through the panes, beside the door. ⛔ Not a broken one's way in either (D-7: no rebake for glass); a gap with no glass stays what it was.
    /// </summary>
    public static IReadOnlyList<Volume> GlazedWindows(TerrainWorld world)
    {
        var list = new List<Volume>();
        foreach (var panel in world.Panels)
        {
            var dir = panel.B - panel.A;
            float len = dir.Length();
            if (len < 1e-3f) continue;
            dir /= len;
            var n = new Vector2(-dir.Y, dir.X) * (panel.Thickness * 0.5f + 0.1f);
            foreach (var o in panel.Openings)
            {
                if (!o.Glazed || o.Kind != TerrainOpeningKind.Window || o.SillZ - panel.BaseZ > LowSillMetres) continue;
                var p0 = panel.A + dir * o.At; var p1 = panel.A + dir * (o.At + o.Width);
                var fp = new[] { p0 - n, p1 - n, p1 + n, p0 + n };
                var verts = new float[fp.Length * 3];
                for (int k = 0; k < fp.Length; k++) { verts[k * 3] = fp[k].X; verts[k * 3 + 1] = o.SillZ; verts[k * 3 + 2] = fp[k].Y; }
                list.Add(new Volume(-1, verts, o.SillZ - 0.5f, o.HeadZ) { Area = NoWalkArea });
            }
        }
        return list;
    }

    /// <summary>The doorway boxes of <paramref name="world"/>, in RECAST coordinates (x east, y up, z north).</summary>
    public static IReadOnlyList<Volume> For(TerrainWorld world)
    {
        var list = new List<Volume>(world.Doors.Count);
        for (int i = 0; i < world.Doors.Count; i++)
        {
            var d = world.Doors[i];
            var panel = world.Panels[d.Panel];
            var o = panel.Openings[d.Opening];
            var dir = panel.B - panel.A;
            float len = dir.Length();
            dir = len > 0f ? dir / len : Vector2.UnitX;
            var n = new Vector2(-dir.Y, dir.X) * (panel.Thickness * 0.5f + ReachMetres);
            var p0 = panel.A + dir * o.At;
            var p1 = panel.A + dir * (o.At + o.Width);
            var fp = new[] { p0 - n, p1 - n, p1 + n, p0 + n };
            var verts = new float[fp.Length * 3];
            for (int k = 0; k < fp.Length; k++)
            {
                verts[k * 3 + 0] = fp[k].X;      // east
                verts[k * 3 + 1] = o.SillZ;      // up (ignored by the marking, kept for a valid triple)
                verts[k * 3 + 2] = fp[k].Y;      // north
            }
            list.Add(new Volume(i, verts, o.SillZ - 0.5f, o.SillZ + HeightMetres));
        }
        return list;
    }

    /// <summary>
    /// The polygons of <paramref name="mesh"/> that carry <see cref="DoorArea"/>, each assigned to the doorway whose box contains its
    /// centre. Built once after the bake; read-only afterwards (safe from every query thread).
    /// </summary>
    /// <summary>
    /// ⭐ <c>CE-3829</c> — the hull polygons of <paramref name="mesh"/> (area <see cref="HullArea"/>) → the hull they belong to (<see cref="Volume.Door"/> of the cut volume whose footprint
    /// centre is nearest): the <see cref="DoorPolys"/> shape. Empty when no hull is cut.
    /// </summary>
    public static IReadOnlyDictionary<long, int> HullPolys(DtNavMesh mesh, IReadOnlyList<Volume> hulls)
    {
        var map = new Dictionary<long, int>();
        if (hulls.Count == 0) return map;
        var centres = new (float X, float Z, int Hull)[hulls.Count];
        for (int i = 0; i < hulls.Count; i++)
        {
            var v = hulls[i]; float cx = 0, cz = 0; int n = v.Verts.Length / 3;
            for (int k = 0; k < n; k++) { cx += v.Verts[k * 3]; cz += v.Verts[k * 3 + 2]; }
            centres[i] = (cx / n, cz / n, v.Door);
        }
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            long baseRef = mesh.GetPolyRefBase(tile);
            for (int p = 0; p < tile.data.header.polyCount; p++)
            {
                if (tile.data.polys[p].GetArea() != HullArea) continue;
                long r = baseRef | (long)p;
                var c = mesh.GetPolyCenter(r);
                int best = -1; float bestD = float.MaxValue;
                foreach (var (x, z, h) in centres)
                {
                    float dx = c.X - x, dz = c.Z - z, dd = dx * dx + dz * dz;
                    if (dd < bestD) { bestD = dd; best = h; }
                }
                map[r] = best;
            }
        }
        return map;
    }

    /// <summary>⭐ <c>CE-13292</c> (D-7) — per door of <paramref name="world"/>: is it a <see cref="TerrainDoorKind.Garage"/> door (the only doorway a vehicle uses)? Null when
    /// the world has none (the vehicle filter then refuses every doorway, as before).</summary>
    public static bool[]? GarageDoors(TerrainWorld world)
    {
        bool[]? map = null;
        for (int i = 0; i < world.Doors.Count; i++)
            if (world.DoorKindOf(i) == TerrainDoorKind.Garage) (map ??= new bool[world.Doors.Count])[i] = true;
        return map;
    }

    public static IReadOnlyDictionary<long, int> DoorPolys(DtNavMesh mesh, IReadOnlyList<Volume> doorways)
    {
        var map = new Dictionary<long, int>();
        if (doorways.Count == 0) return map;
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            long baseRef = mesh.GetPolyRefBase(tile);
            for (int p = 0; p < tile.data.header.polyCount; p++)
            {
                var poly = tile.data.polys[p];
                if (poly.GetArea() != DoorArea) continue;
                long r = baseRef | (long)p;
                var c = mesh.GetPolyCenter(r);
                int best = -1; float bestD = float.MaxValue;
                foreach (var v in doorways)
                {
                    if (c.Y < v.MinY - 0.5f || c.Y > v.MaxY) continue;
                    float cx = 0, cz = 0;
                    for (int k = 0; k < 4; k++) { cx += v.Verts[k * 3]; cz += v.Verts[k * 3 + 2]; }
                    float dx = c.X - cx / 4f, dz = c.Z - cz / 4f, dd = dx * dx + dz * dz;
                    if (dd < bestD) { bestD = dd; best = v.Door; }
                }
                if (best >= 0) map[r] = best;
            }
        }
        return map;
    }
}

/// <summary>
/// ⭐ Buildings Stage 5c (§3j "5c", N1–N3) — the query filter that judges a doorway polygon by its door's state in the CALLER's view
/// (<see cref="DoorStates"/>, R-219): built per query from the table the caller passes, or per layer with the authored states. Infantry: a Locked door is
/// impassable, a Closed one costs <see cref="ClosedDoorPenaltyMetres"/> on entry. Every other layer (vehicles): no doorway polygon.
/// Everything else defers to <see cref="DtQueryDefaultFilter"/>.
/// </summary>
public sealed class DoorAwareQueryFilter : IDtQueryFilter
{
    private const int WoodsAreaId = NavDoorways.WoodsArea;

    /// <summary>N3 — what entering a closed door costs, in metres of walking: a detour shorter than this wins.</summary>
    public const float ClosedDoorPenaltyMetres = 10f;

    // ⭐ R-220 — ONE default filter for every instance: DtQueryDefaultFilter's PassFilter/GetCost only READ its flags and area costs.
    private static readonly DtQueryDefaultFilter Base = new();
    private readonly IReadOnlyDictionary<long, int> _doorPolys;
    private DoorStates? _doors;   // ⛔ written only on a working copy (JudgeBy) — a published filter never changes
    private readonly bool _canOpenDoors;
    private readonly bool _isWorkingCopy;
    private readonly int _linkFlags;    // ⭐ CE-4623 AB-6 / CE-13037 V-2 — the off-mesh link flags this filter OPENS: Jump for a jumper, Climb for a mover carrying the ClimbModifier; every other filter excludes both
    private readonly float _woodsCost;   // ⭐ CE-4369 — the cost factor on a woods polygon; ≤ 0 ⇒ the mover may not enter it
    private readonly MinefieldPolyMap? _mines;   // ⭐ CE-4624 MS-T3 — the minefield polygons of this mesh (null = none): priced per side by what it knows

    /// <summary>⭐ CE-4369 (R-4190 T-3 / Q-T1 / Q-T2) — what a woods polygon costs each mover, as a factor on its length: infantry a little,
    /// a tracked vehicle a lot; a wheeled vehicle may not enter (0). Tuning values.</summary>
    public const float InfantryWoodsCost = 1.5f, TrackedWoodsCost = 4f, WheeledWoodsCost = 0f;

    /// <param name="doors">the door states to judge by; null = every door open (no terrain doors)</param>
    public DoorAwareQueryFilter(IReadOnlyDictionary<long, int> doorPolys, DoorStates? doors, bool canOpenDoors)
        : this(doorPolys, doors, canOpenDoors, isWorkingCopy: false, canOpenDoors ? InfantryWoodsCost : WheeledWoodsCost) { }

    /// <summary>⭐ CE-4369 — with an explicit woods cost factor (≤ 0 ⇒ woods are closed to this mover).</summary>
    public DoorAwareQueryFilter(IReadOnlyDictionary<long, int> doorPolys, DoorStates? doors, bool canOpenDoors, float woodsCost)
        : this(doorPolys, doors, canOpenDoors, isWorkingCopy: false, woodsCost) { }

    /// <summary>⭐ CE-4624 MS-T3 — with the mesh's minefield polygons (<see cref="NavDoorways.MinefieldPolys"/>): a query that carries a side prices them by that side's knowledge.</summary>
    public DoorAwareQueryFilter(IReadOnlyDictionary<long, int> doorPolys, DoorStates? doors, bool canOpenDoors, MinefieldPolyMap? mines)
        : this(doorPolys, doors, canOpenDoors, isWorkingCopy: false, canOpenDoors ? InfantryWoodsCost : WheeledWoodsCost, linkFlags: 0, mines) { }

    /// <summary>⭐ CE-13016 (TR-3) — with the mesh's minefields AND how many TRENCH polygons it holds (<see cref="NavDoorways.CountArea"/>): an infantry filter on a mesh
    /// with trenches prices them ×<see cref="TrenchCostFactor"/> and scales its A* heuristic by the same (<see cref="HeuristicScale"/>).</summary>
    public DoorAwareQueryFilter(IReadOnlyDictionary<long, int> doorPolys, DoorStates? doors, bool canOpenDoors, MinefieldPolyMap? mines, int trenchPolys)
        : this(doorPolys, doors, canOpenDoors, isWorkingCopy: false, canOpenDoors ? InfantryWoodsCost : WheeledWoodsCost, linkFlags: 0, mines, trenchPolys) { }

    private DoorAwareQueryFilter(IReadOnlyDictionary<long, int> doorPolys, DoorStates? doors, bool canOpenDoors, bool isWorkingCopy, float woodsCost, int linkFlags = 0, MinefieldPolyMap? mines = null, int trenchPolys = 0, bool water = false, IReadOnlyDictionary<long, int>? hulls = null, int fordBand = 0)
    {
        _fordBand = fordBand;
        _hulls = hulls ?? NoHulls;
        _water = water;
        _trenchPolys = trenchPolys;
        _mines = mines;
        _linkFlags = linkFlags;
        _doorPolys = doorPolys;
        _doors = doors;
        _canOpenDoors = canOpenDoors;
        _isWorkingCopy = isWorkingCopy;
        _woodsCost = woodsCost;
    }

    /// <summary>⭐ CE-4369 — the same doorways and doors, priced for another mover's woods cost.</summary>
    public DoorAwareQueryFilter WithWoodsCost(float woodsCost) => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, woodsCost, _linkFlags, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ CE-4623 AB-6 — the same filter for a JUMPER: the navmesh's off-mesh jump links are open to it. ⭐ CE-3824 — ADDED to the families this filter already opens (the link flags are a SET; ⛔ was overwritten).</summary>
    public DoorAwareQueryFilter WithJump() => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, linkFlags: _linkFlags | Fdp.Toolkit.Navigation.NavPolyFlags.Jump, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ <c>CE-3721</c> — the same filter with the off-mesh link families <paramref name="linkFlags"/> OPEN (any of Jump, Climb, Ladder — a man allowed to climb takes ladders too). ⭐ CE-3824 — added to the set already open.</summary>
    public DoorAwareQueryFilter WithLinks(int linkFlags) => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, linkFlags: _linkFlags | linkFlags, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ <c>CE-5096</c> / <c>CE-3853</c> (R-3134) — the same filter with the FORD links open (<see cref="Fdp.Toolkit.Navigation.NavPolyFlags.Ford"/>): the provider's
    /// composed filter for a vehicle with a water band (<c>DotRecastNavmeshProvider.MakeComposedFilter</c>); <see cref="PassFilter"/> then opens each link by its depth band
    /// (<see cref="Fdp.Toolkit.Navigation.WaterCrossing.OpensRoadFordArea"/>), exactly as the fine mesh's road fords.</summary>
    public DoorAwareQueryFilter WithFords() => WithLinks(Fdp.Toolkit.Navigation.NavPolyFlags.Ford);

    /// <summary>⭐ CE-13037 (V-2, VT-3) — the same filter for a mover ALLOWED TO CLIMB (the <c>ClimbModifier</c> on its layer mask): the navmesh's climb links over earthwork edges are open to it; closed to everyone else. ⭐ CE-3824 — added to the set already open.</summary>
    public DoorAwareQueryFilter WithClimb() => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, linkFlags: _linkFlags | Fdp.Toolkit.Navigation.NavPolyFlags.Climb, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>
    /// ⭐⭐ <c>CE-3824</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R3) — the same filter for a move that MAY SWIM (<see cref="Fdp.Toolkit.Navigation.NavLayerSelection.WaterModifier"/>):
    /// the shore band's water areas (<see cref="NavDoorways.IsWater"/>) and the shore links (<see cref="Fdp.Toolkit.Navigation.NavPolyFlags.Shore"/>) are OPEN, priced by the gait
    /// (<see cref="NavDoorways.WaterCostFactor"/>). Its OWN include field — it composes with <see cref="WithClimb"/> / <see cref="WithJump"/> / <see cref="WithLinks"/>. Every other filter
    /// (EQS, placement, cover, <c>KeepAboard</c>, a mission-plan move) keeps the water closed.
    /// </summary>
    public DoorAwareQueryFilter WithWater() => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, _linkFlags, _mines, _trenchPolys, water: true, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    private readonly bool _water;   // ⭐ CE-3824 — the band's water and the shore links are open to this filter

    /// <summary>
    /// ⭐⭐ <c>CE-3842</c> (📄 docs/designs/naval/DESIGN_Vehicles_In_Water.md VW-6, VW-6b, VW-8) — the same filter for a VEHICLE of water band <paramref name="band"/> (1…6 a ford band, 7 it floats —
    /// <see cref="Fdp.Toolkit.Navigation.WaterCrossing.BandOf"/>): the vehicle layer's water areas (<see cref="NavDoorways.IsVehicleWater"/>) open by <see cref="Fdp.Toolkit.Navigation.WaterCrossing.Opens"/> —
    /// a brook by depth alone, a ford by depth AND the order (this filter's <see cref="WithWater"/>), deep water to a floater — priced by <see cref="Fdp.Toolkit.Navigation.WaterCrossing.CostOf"/>.
    /// Every filter not made this way (EQS, placement, cover, CornerRounding, the default) keeps them CLOSED.
    /// </summary>
    public DoorAwareQueryFilter WithFording(int band) => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, _linkFlags, _mines, _trenchPolys, _water, _hulls, band) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    private readonly int _fordBand;   // ⭐ CE-3842 — the vehicle's water band (0 = the vehicle layer's water is closed)

    /// <summary>⭐ CE-3842 — the water band this filter opens the vehicle layer's water for (0 = closed; a rail reads it).</summary>
    public int FordBand => _fordBand;

    /// <summary>⭐ CE-3842 — the woods cost factor this filter prices (a rail reads it: the composed cache keeps it).</summary>
    public float WoodsCost => _woodsCost;

    // ── ⭐⭐ CE-3829 (R5) — the hulls cut from the mesh ──────────────────────────────────────────────────────────────────────────
    private static readonly IReadOnlyDictionary<long, int> NoHulls = new Dictionary<long, int>();
    private readonly IReadOnlyDictionary<long, int> _hulls;   // hull polygon → its hull (NavDoorways.HullPolys); shared by every copy of the layer's filter
    private int _boardHull = -1;   // ⛔ written only on a working copy (BoardHull): the hull this query boards, -1 = none

    /// <summary>⭐ CE-3829 — what a metre inside the hull a query BOARDS costs: it is open, but a route goes round the hull and enters it where it must (the goal on its side, a ladder), never across it.</summary>
    public const float HullBoardCostFactor = 100f;

    /// <summary>⭐ CE-3829 — <see cref="BoardHull"/> with this opens EVERY hull: the provider's probe for "is the goal on a hull?".</summary>
    public const int AnyHull = int.MaxValue;

    /// <summary>⭐ CE-3829 — the same filter knowing the mesh's hull polygons (<see cref="NavDoorways.HullPolys"/>).</summary>
    public DoorAwareQueryFilter WithHulls(IReadOnlyDictionary<long, int> hulls) => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, _linkFlags, _mines, _trenchPolys, _water, hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ CE-3829 — how many hull polygons this filter knows (a rail reads it).</summary>
    public int HullPolyCount => _hulls.Count;

    /// <summary>⭐ CE-3829 — the hull a polygon belongs to, or −1.</summary>
    public int HullOf(long polyRef) => _hulls.TryGetValue(polyRef, out int h) ? h : -1;

    /// <summary>⭐ CE-3829 — the hull this query boards (−1 = none): its cut is open, priced ×<see cref="HullBoardCostFactor"/>. Only on a <see cref="WorkingCopy"/>, owned by one thread; reset by the caller after the query.</summary>
    public DoorAwareQueryFilter BoardHull(int hull)
    {
        if (!_isWorkingCopy) throw new InvalidOperationException("Only a WorkingCopy may be re-pointed — a shared filter never changes.");
        _boardHull = hull;
        return this;
    }

    /// <summary>⭐ CE-3824 — does this filter open the water?</summary>
    public bool OpensWater => _water;

    /// <summary>⭐ CE-3824 — the off-mesh link families this filter opens (a rail reads it).</summary>
    public int OpenLinkFlags => _linkFlags | (_water ? Fdp.Toolkit.Navigation.NavPolyFlags.Shore | (_canOpenDoors ? Fdp.Toolkit.Navigation.NavPolyFlags.Ford : 0) : 0);   // ⭐ CE-3861 — and a FORD link for a PERSON that may swim

    /// <summary>The same doorway polygons and agent class, judged by <paramref name="doors"/> instead. ⚠ Allocates — a per-query
    /// caller uses a <see cref="WorkingCopy"/> (R-220).</summary>
    public DoorAwareQueryFilter With(DoorStates? doors) => ReferenceEquals(doors, _doors) ? this : new(_doorPolys, doors, _canOpenDoors, isWorkingCopy: false, _woodsCost, _linkFlags, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ R-220 — a copy whose doors one THREAD re-points per query (<see cref="JudgeBy"/>): the provider keeps one per
    /// thread and layer, so a query judged by its caller's doors allocates nothing.</summary>
    public DoorAwareQueryFilter WorkingCopy() => new(_doorPolys, _doors, _canOpenDoors, isWorkingCopy: true, _woodsCost, _linkFlags, _mines, _trenchPolys, _water, _hulls, _fordBand) { CrossingMap = CrossingMap, GarageDoors = GarageDoors };

    /// <summary>⭐ R-220 — judge by <paramref name="doors"/> from now on (no side: no minefield knowledge applied). Only on a <see cref="WorkingCopy"/>, owned by one thread.</summary>
    public DoorAwareQueryFilter JudgeBy(DoorStates? doors) => JudgeBy(doors, 0);

    /// <summary>⭐ CE-4624 MS-T3 (MR-4, KR-8) — judge by <paramref name="doors"/> AND price minefields by what side <paramref name="sidePlus1"/> − 1 knows (<see cref="DoorStates.Knowledge"/>);
    /// 0 = no knowledge applied. Only on a <see cref="WorkingCopy"/>, owned by one thread.</summary>
    public DoorAwareQueryFilter JudgeBy(DoorStates? doors, byte sidePlus1)
    {
        if (!_isWorkingCopy) throw new InvalidOperationException("Only a WorkingCopy may be re-pointed — a shared filter never changes.");
        _doors = doors;
        _sidePlus1 = sidePlus1;
        _boardHull = -1;   // ⭐ CE-3829 — a re-pointed copy boards nothing until told (BoardHull)
        return this;
    }

    private byte _sidePlus1;   // ⛔ written only on a working copy (JudgeBy)

    /// <summary>⭐ CE-4624 — the side + 1 this filter prices minefields for (0 = none).</summary>
    public byte SidePlus1 => _sidePlus1;

    /// <summary>⭐ CE-4624 MS-T3 — how many minefield polygons this filter prices (a rail reads it).</summary>
    public int MinefieldPolyCount => _mines?.Count ?? 0;

    /// <summary>⭐ CE-13016 (TR-2) — what a TRENCH floor costs infantry, relative to open ground: a covered route up to 1 / 0.7 ≈ 1.43 × the straight line wins.</summary>
    public const float TrenchCostFactor = 0.7f;

    private readonly int _trenchPolys;   // ⭐ CE-13016 (TR-3) — the mesh's trench polygons (0 ⇒ no factor below 1, the heuristic unscaled)

    /// <summary>⭐ CE-13016 — how many trench polygons this filter's mesh holds (a rail reads it).</summary>
    public int TrenchPolyCount => _trenchPolys;

    /// <summary>⭐ CE-13016 (TR-3) — the factor the A* scales its distance heuristic by so it never over-estimates: the cheapest factor this filter can return
    /// (<see cref="TrenchCostFactor"/> for infantry on a mesh with trenches, else 1).</summary>
    public float HeuristicScale => _canOpenDoors && _trenchPolys > 0 ? TrenchCostFactor : 1f;

    /// <summary>⭐ CE-4624 MS-T3 — the mesh's minefield polygon map (null = none).</summary>
    public MinefieldPolyMap? Minefields => _mines;

    /// <summary>How many doorway polygons this filter knows.</summary>
    public int DoorPolyCount => _doorPolys.Count;

    /// <summary>⭐ <c>CE-5096</c> — the crossing links of this mesh by polygon (<see cref="NavDoorways.CrossingPolys"/>): the road each stands for and the bridges
    /// that carry it. Every copy of the filter keeps it; null = none.</summary>
    internal IReadOnlyDictionary<long, NavDoorways.CrossingPoly>? CrossingMap { get; init; }

    /// <summary>⭐⭐ <c>CE-13292</c> (Living City S1, D-7; 📄 docs/DESIGN_Building_Interiors.md §3m.5) — door index → a <see cref="TerrainDoorKind.Garage"/> door: the ONLY
    /// doorway a vehicle filter passes (Open, or Closed at its cost — <c>DoorPassageSystem</c> opens it; Locked = a wall). Built once per bake from the world (a door's
    /// kind never changes); every copy of the filter keeps it; null = no garage door (every doorway closed to vehicles, N2 as before).</summary>
    internal bool[]? GarageDoors { get; init; }

    /// <summary>⭐⭐ <c>CE-5096</c> (B5 ⑤) — a crossing whose bridge has fallen in this view is closed: the door pattern — the mesh is never rewritten, the view's
    /// <see cref="DoorStates.Damage"/> is read at query time.</summary>
    private bool Fallen(long refs, DtPoly poly)
        => poly.GetPolyType() == DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION && CrossingMap != null && _doors?.Damage is { CollapsedCount: > 0 } damage
           && CrossingMap.TryGetValue(refs, out var crossing) && damage.AnyCollapsedLabelled(crossing.Bridges);

    /// <summary>The door index of a doorway polygon, or −1.</summary>
    public int DoorOf(long polyRef) => _doorPolys.TryGetValue(polyRef, out int d) ? d : -1;

    private TerrainDoorState StateOf(int door)
        => _doors != null && door < _doors.Count ? _doors[door] : TerrainDoorState.Closed;   // ⭐ CE-3290 — an unknown door is closed (passable, at its cost)

    /// <summary>⭐ CE-3824 — every off-mesh link family a filter must OPEN to cross (Jump · Climb · Ladder · Lift · Shore · Ford).</summary>
    private const int LinkFamilies = Fdp.Toolkit.Navigation.NavPolyFlags.Jump | Fdp.Toolkit.Navigation.NavPolyFlags.Climb | Fdp.Toolkit.Navigation.NavPolyFlags.Ladder
                                   | Fdp.Toolkit.Navigation.NavPolyFlags.Lift | Fdp.Toolkit.Navigation.NavPolyFlags.Shore
                                   | Fdp.Toolkit.Navigation.NavPolyFlags.Ford;

    public bool PassFilter(long refs, DtMeshTile tile, DtPoly poly)
    {
        if (!Base.PassFilter(refs, tile, poly)) return false;
        if ((poly.flags & LinkFamilies) != 0 && (poly.flags & OpenLinkFlags) == 0) return false;   // ⭐ CE-3824 — and a SHORE link for a move that may swim   // ⭐ CE-3721 — and a LADDER link for a mover carrying the LadderModifier (every person)   // ⭐ CE-4623 AB-6 — a jump link is for a jumper alone; ⭐ CE-13037 — a climb link for a mover allowed to climb
        if (poly.GetArea() == NavDoorways.HullArea) return _boardHull == AnyHull || (_boardHull >= 0 && _hulls.TryGetValue(refs, out int hull) && hull == _boardHull);   // ⭐⭐ CE-3829 (R5) — a cut hull is closed but to a query boarding it
        if (!_water && NavDoorways.IsWater(poly.GetArea())) return false;   // ⭐⭐ CE-3824 (R3) — the band's water is closed unless the move MAY SWIM
        // ⭐⭐ CE-3853 (R-3134, VW-13) — a FORD link (the outer mesh's wet road run, its area = the water's depth band) opens as a ROAD ford: by band, with or without an order
        // ⭐⭐ CE-3861 — and to a PERSON as the fine mesh's water at the same place does (Swimmers R3: at every depth band, only a move that MAY SWIM — he wades it, or swims the deep one)
        if ((poly.flags & Fdp.Toolkit.Navigation.NavPolyFlags.Ford) != 0)
            return _fordBand != 0 ? Fdp.Toolkit.Navigation.WaterCrossing.OpensRoadFordArea(poly.GetArea(), _fordBand, _water) : _water && _canOpenDoors;
        if (NavDoorways.IsVehicleWater(poly.GetArea()) && (_fordBand == 0 || !Fdp.Toolkit.Navigation.WaterCrossing.Opens(poly.GetArea(), _fordBand, _water))) return false;   // ⭐⭐ CE-3842 (VW-6b) — closed but to a fording filter, which opens it by band and order
        if (NavDoorways.IsWoods(poly.GetArea()) && _woodsCost <= 0f) return false;   // ⭐ CE-4369 — a wheeled vehicle never enters a wood (Q-T1); ⭐ CE-4624 — a minefield over a wood is still a wood
        if (poly.GetArea() == NavDoorways.SteepArea && !_canOpenDoors) return false;   // ⭐ CE-5096 — no vehicle on a 20–46° flank (a street through it is stamped plain)
        if (poly.GetArea() == NavDoorways.BuiltUpArea && _woodsCost <= 0f) return false;   // ⭐ CE-5096 (G9) — a wheeled vehicle keeps to a town's streets
        if (NavDoorways.IsCrater(poly.GetArea()) && !_canOpenDoors) return false;   // ⭐ CE-4591 (D-2) — no vehicle drives through a crater; infantry crosses; ⭐ CE-4624 — nor through a mined one
        if (Fallen(refs, poly)) return false;
        if (!_doorPolys.TryGetValue(refs, out int door)) return true;
        // N2 (⭐ CE-13292, D-7, the rule CHANGED) — a vehicle uses ONLY a Garage door: Open passes, Closed passes at its cost (GetCost), Locked is a wall
        if (!_canOpenDoors) return GarageDoors != null && door < GarageDoors.Length && GarageDoors[door] && StateOf(door) != TerrainDoorState.Locked;
        return StateOf(door) != TerrainDoorState.Locked;                    // a locked door is a wall
    }

    public float GetCost(RcVec3f pa, RcVec3f pb,
        long prevRef, DtMeshTile prevTile, DtPoly prevPoly,
        long curRef, DtMeshTile curTile, DtPoly curPoly,
        long nextRef, DtMeshTile nextTile, DtPoly nextPoly)
    {
        float cost = Base.GetCost(pa, pb, prevRef, prevTile, prevPoly, curRef, curTile, curPoly, nextRef, nextTile, nextPoly);
        // ⭐⭐ CE-5096 — a CROSSING link costs its ROAD, not the straight chord between its ends (a link can be hundreds of metres longer by road): leaving the link
        //   Detour charges pa → pb, the chord; the rest of the road is added. Never less than the chord, so the heuristic stays admissible
        if (CrossingMap != null && curPoly.GetPolyType() == DtPolyTypes.DT_POLYTYPE_OFFMESH_CONNECTION && CrossingMap.TryGetValue(curRef, out var over))
            cost += MathF.Max(0f, over.Road - RcVec3f.Distance(pa, pb));
        if ((NavDoorways.IsWoods(curPoly.GetArea()) || curPoly.GetArea() == NavDoorways.BuiltUpArea) && _woodsCost > 0f) cost *= _woodsCost;   // ⭐ CE-4369 — a wood priced per mover; ⭐ CE-5096 — and a town
        if (curPoly.GetArea() == NavDoorways.HullArea) cost *= HullBoardCostFactor;   // ⭐ CE-3829 — only a boarding query passes one (PassFilter)
        cost *= NavDoorways.WaterCostFactor(curPoly.GetArea());   // ⭐ CE-3824 R1a — wading / swimming priced by the gait (≥ 1: the heuristic stays admissible)
        if (_fordBand != 0) cost *= Fdp.Toolkit.Navigation.WaterCrossing.CostOf(curPoly.GetArea(), _fordBand);   // ⭐ CE-3842 (VW-8) — a ford / brook / deep reach priced by the vehicle's band (≥ 1); 1 elsewhere
        // ⭐ CE-4624 MS-T3 (KR-10, MR-20) — a minefield polygon priced by what THIS mover's side knows of the cells it covers (never closed: a route goes round when it can, through only when it must); no side ⇒ no knowledge
        if (_sidePlus1 != 0 && _doors != null && _mines != null && _mines.TryGet(curRef, out var mine)) cost *= _mines.FactorFor(mine, _doors.Knowledge, _sidePlus1);
        // ⭐ CE-2468 UF-5 (K4, K8) — ground a known enemy of THIS mover's side covers (Direct only): its polygon's factor, one lookup in the map the serial pass built; never closed
        bool trench = _canOpenDoors && NavDoorways.IsTrench(curPoly.GetArea());
        if (trench) cost *= TrenchCostFactor;   // ⭐ CE-13016 (TR-2) — a trench floor is cheaper ground for infantry, ALWAYS (the order is planned before any threat is known)
        // ⭐ CE-13016 (TR-2) — and never priced as under fire: the floor is below the lip (the 5 m sight grid would price a 2 m trench in a seen cell as seen)
        if (!trench && _sidePlus1 != 0 && _doors != null && _doors.UnderFireSight.CostOf(_doorPolys, _sidePlus1) is { } underFire && underFire.TryGetValue(curRef, out float covered)) cost *= covered;
        // ⭐ CE-18126 — ground that burns, for everybody: round it when there is a way, through it only when the way ends in it
        if (_doors != null && _doors.UnderFireSight.BurningOf(_doorPolys) is { } burns && burns.TryGetValue(curRef, out float fire)) cost *= fire;
        if (_doorPolys.TryGetValue(curRef, out int door)
            && !(prevRef != 0 && _doorPolys.TryGetValue(prevRef, out int prevDoor) && prevDoor == door)   // once per door, on entry
            && StateOf(door) == TerrainDoorState.Closed)
            cost += ClosedDoorPenaltyMetres;
        return cost;
    }
}
