using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using Fdp.Toolkit.Navigation;
using Fdp.Toolkit.Terrain;

namespace Fdp.Toolkit.Navigation.Recast;

/// <summary>
/// ⭐⭐ <c>CE-3829</c> (📄 docs/designs/naval/DESIGN_Swimmers_On_The_Navmesh.md §1 R5, §4 ① — "copy-on-write at the MESH level") — the hull carve's mesh step: a NEW infantry
/// <see cref="DtNavMesh"/> whose tiles under the hull pieces (old and new) are re-baked through the ONE baker with the pieces as <see cref="NavDoorways.HullArea"/> volumes, and whose
/// every other tile is a COPY of the previous mesh's (<see cref="CopyOf"/>): new <see cref="DtPoly"/> objects (their <c>firstLink</c> is per mesh), copied <c>verts</c> and off-mesh
/// connections (<c>AddTile</c> snaps link ends into them — an untouched neighbour's too, §9 T1), the detail mesh and BV tree SHARED (read-only). The vehicle and boat layers are not
/// touched (their states are shared by the new provider). ⛔ Not the factory's whole-world bake (0.6–0.9 s on coast, CE-3823): this bakes only the touched tiles.
/// </summary>
internal static class NavmeshCut
{
    /// <summary>The hull volumes reach this far under the lowest piece (m): the band's water lies a hand's breadth under a craft's deck, its bed under the keel.</summary>
    internal const float BelowKeelM = 3f;

    /// <summary>The pieces of every hull with a corner on the shore band's water (R5: "every vessel in the band"); a hull wholly ashore or out at sea is not cut.</summary>
    public static IReadOnlyList<HullCut> InBand(TerrainWorld world, IReadOnlyList<HullCut> cuts)
    {
        if (cuts.Count == 0) return cuts;
        var keep = new HashSet<int>();
        var seen = new HashSet<int>();
        foreach (var c in cuts)
        {
            seen.Add(c.Hull);
            if (keep.Contains(c.Hull)) continue;
            foreach (var p in c.Footprint)
                if (BandWater.IsBandWater(world, p)) { keep.Add(c.Hull); break; }
        }
        if (keep.Count == seen.Count) return cuts;
        var list = new List<HullCut>(cuts.Count);
        foreach (var c in cuts) if (keep.Contains(c.Hull)) list.Add(c);
        return list;
    }

    /// <summary>A piece is grown by this much (m) before it is marked: a SWIMMER's clearance — he lies flat, his head and feet ~1 m from his centre, and the walker's step
    /// rounds a corner inside the path (📐 nv-swim-round-the-hull: at the infantry radius, 0.3 m, every step at the stern's corner was refused by the frame's wall trace and he
    /// was failed Blocked there). A marked area gets no erosion of its own, and a 0.15 m shell plate is thinner than a cell.</summary>
    internal const float PadM = 1f;

    /// <summary>A piece as a convex volume (Recast space: x east, y up, z north), grown by <see cref="PadM"/> (each corner pushed out along both of its edges' normals), its hull in
    /// <see cref="NavDoorways.Volume.Door"/>.</summary>
    public static NavDoorways.Volume VolumeOf(in HullCut c)
    {
        var f = c.Footprint; int n = f.Length;
        float area = 0f;
        for (int i = 0; i < n; i++) { var a = f[i]; var b = f[(i + 1) % n]; area += a.X * b.Y - b.X * a.Y; }
        float side = area >= 0f ? 1f : -1f;   // counter-clockwise ⇒ the outward normal of edge a→b is (dy, −dx)
        var pts = new List<Vector2>(n * 2);
        for (int i = 0; i < n; i++)
        {
            var a = f[i]; var b = f[(i + 1) % n];
            var d = b - a; if (d.LengthSquared() < 1e-12f) continue;
            var nrm = Vector2.Normalize(new Vector2(d.Y, -d.X)) * side * PadM;
            pts.Add(a + nrm); pts.Add(b + nrm);
        }
        var grown = Hull(pts);
        var verts = new float[grown.Count * 3];
        for (int i = 0; i < grown.Count; i++)
        {
            verts[i * 3] = grown[i].X; verts[i * 3 + 1] = c.MinZ; verts[i * 3 + 2] = grown[i].Y;
        }
        return new NavDoorways.Volume(c.Hull, verts, c.MinZ, c.MaxZ) { Area = NavDoorways.HullArea };
    }

    public static DotRecastNavmeshProvider? Carve(RecastNavmeshFactory factory, DotRecastNavmeshProvider from, DtNavMesh mesh, TerrainWorld world,
        ITileTriangles source, IReadOnlyList<NavDoorways.Volume> doorways, IReadOnlyList<NavDoorways.Volume> volumes, List<JumpLinks.Link> links, ITileTriangles? extra,
        IReadOnlyList<RecastNavmeshBaker.Area> fine, IReadOnlyList<HullCut> cuts, IReadOnlyList<HullCut> previous, out CarveStats stats)
    {
        var sw = Stopwatch.StartNew();
        stats = default;
        // the touched rectangles: every piece's box, the old cuts (released) and the new ones
        var rects = new List<(Vector2 Min, Vector2 Max)>(cuts.Count + previous.Count);
        foreach (var c in cuts) rects.Add(BoxOf(c));
        foreach (var c in previous) rects.Add(BoxOf(c));
        if (rects.Count == 0) return null;
        // the pieces as volumes, marked LAST (a hull over water, a wood, a minefield or a doorway is a hull); sorted by their geometry, never by a node-local id, so every node marks alike
        var hulls = new List<NavDoorways.Volume>(cuts.Count);
        foreach (var c in cuts) hulls.Add(VolumeOf(c));
        hulls.Sort(static (a, b) => Compare(a.Verts, b.Verts));
        var all = new List<NavDoorways.Volume>(volumes.Count + hulls.Count);
        all.AddRange(volumes); all.AddRange(hulls);

        long g0 = GC.GetTotalAllocatedBytes(false);
        var baker = new RecastNavmeshBaker { TileMetres = factory.TileMetres, JumpLinkList = links, InfantryExtra = extra, OnlyWhere = rects };
        baker.Bake(source, NavLayerMask.Infantry, all, fine);
        long bakeMs = sw.ElapsedMilliseconds;
        long g1 = GC.GetTotalAllocatedBytes(false);
        var touched = new Dictionary<long, DtMeshData?>();
        foreach (var (layer, ax, az, data) in baker.LastOnlyTiles)
            if (layer == NavLayerMask.Infantry) touched[Key(ax, az)] = data;

        // the new mesh: the old tiles in their order (copied, or replaced when touched), then the touched tiles that are new
        long a0 = sw.ElapsedMilliseconds;
        int count = 0, maxPolys = 1, copied = 0, shared = 0;
        var order = new List<DtMeshData>(mesh.GetMaxTiles() + touched.Count);
        var placed = new HashSet<long>();
        var keys = new Dictionary<long, ulong>(from.TileKeys);
        for (int t = 0; t < mesh.GetMaxTiles(); t++)
        {
            var tile = mesh.GetTile(t);
            if (tile?.data?.header == null) continue;
            long k = Key(tile.data.header.x, tile.data.header.y);
            if (touched.TryGetValue(k, out var fresh))
            {
                placed.Add(k);
                Rekey(keys, k, tile.data, fresh);
                if (fresh != null) order.Add(fresh);
                continue;
            }
            // ⭐ CE-3830 — a tile with no touched tile within one tile (and no off-mesh link ending in one) is SHARED with the previous mesh, not copied: AddTile writes its
            //   polygons' firstLink and its off-mesh vertices, but every value it writes there is the one it wrote before (the link lists are rebuilt in the same order from
            //   the same tile and the same neighbours, added in the same relative order; a snapped vertex from the same polygons) — so the previous snapshot reads the same
            //   bytes throughout (railed: NavalLayerTests.CE3829_TheOldSnapshot_IsUnchangedByACarve). A tile next to a change gets a copy: its border links and its
            //   links' snapped ends can change.
            if (NearAChange(tile.data, touched, factory.TileMetres)) { order.Add(CopyOf(tile.data)); copied++; }
            else { order.Add(tile.data); shared++; }
        }
        var added = new List<long>();
        foreach (var (k, data) in touched) if (data != null && !placed.Contains(k)) added.Add(k);
        added.Sort();
        foreach (long k in added) { order.Add(touched[k]!); Rekey(keys, k, null, touched[k]); }
        foreach (var d in order) { count++; maxPolys = Math.Max(maxPolys, d.header.polyCount); }
        if (count == 0) return null;
        var prm = new DtNavMeshParams { orig = RcVec3f.Zero, tileWidth = factory.TileMetres, tileHeight = factory.TileMetres, maxTiles = count, maxPolys = maxPolys };
        var nav = new DtNavMesh();
        if (nav.Init(prm, 6).Failed()) return null;
        foreach (var d in order)
            if (nav.AddTile(d, 0, 0, out _).Failed()) return null;
        long g2 = GC.GetTotalAllocatedBytes(false);
        var provider = new DotRecastNavmeshProvider(from, NavLayerMask.Infantry, nav, world, doorways, hulls, keys);
        long g3 = GC.GetTotalAllocatedBytes(false);
        stats = new CarveStats(touched.Count, copied, bakeMs, sw.ElapsedMilliseconds - a0, sw.ElapsedMilliseconds) { TilesShared = shared, BakeBytes = g1 - g0, AssembleBytes = g2 - g1, ProviderBytes = g3 - g2 };
        return provider;
    }

    // ⭐ CE-3830 — is a touched tile within one tile of this one (Detour links a tile to its 8 neighbours), or does one of its off-mesh links end in a touched tile?
    private static bool NearAChange(DtMeshData d, Dictionary<long, DtMeshData?> touched, float tileM)
    {
        int x = d.header.x, z = d.header.y;
        for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
                if (touched.ContainsKey(Key(x + dx, z + dz))) return true;
        if (d.offMeshCons != null)
        {
            foreach (var c in d.offMeshCons)
                foreach (var q in c.pos)
                {
                    int cx = (int)MathF.Floor(q.X / tileM), cz = (int)MathF.Floor(q.Z / tileM);   // the grid is anchored at the world origin (tiles carry absolute coordinates)
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (touched.ContainsKey(Key(cx + dx, cz + dz))) return true;
                }
        }
        return false;
    }

    /// <summary>A copy of <paramref name="d"/> that a SECOND mesh may <c>AddTile</c>: everything <c>AddTile</c> writes is fresh (header, polygons, vertices, off-mesh connections);
    /// the detail mesh and the BV tree are shared (read-only to Detour).</summary>
    internal static DtMeshData CopyOf(DtMeshData d)
    {
        var h = d.header;
        var header = new DtMeshHeader
        {
            magic = h.magic, version = h.version, x = h.x, y = h.y, layer = h.layer, userId = h.userId, polyCount = h.polyCount, vertCount = h.vertCount,
            maxLinkCount = h.maxLinkCount, detailMeshCount = h.detailMeshCount, detailVertCount = h.detailVertCount, detailTriCount = h.detailTriCount,
            bvNodeCount = h.bvNodeCount, offMeshConCount = h.offMeshConCount, offMeshBase = h.offMeshBase, walkableHeight = h.walkableHeight,
            walkableRadius = h.walkableRadius, walkableClimb = h.walkableClimb, bmin = h.bmin, bmax = h.bmax, bvQuantFactor = h.bvQuantFactor,
        };
        var polys = new DtPoly[d.polys.Length];
        for (int i = 0; i < polys.Length; i++)
        {
            var o = d.polys[i];
            var p = new DtPoly(o.index, o.verts.Length);
            Array.Copy(o.verts, p.verts, o.verts.Length);
            Array.Copy(o.neis, p.neis, o.neis.Length);
            p.flags = o.flags; p.vertCount = o.vertCount; p.areaAndtype = o.areaAndtype;
            polys[i] = p;
        }
        DtOffMeshConnection[]? cons = null;
        if (d.offMeshCons != null)
        {
            cons = new DtOffMeshConnection[d.offMeshCons.Length];
            for (int i = 0; i < cons.Length; i++)
            {
                var o = d.offMeshCons[i];
                cons[i] = new DtOffMeshConnection { pos = (RcVec3f[])o.pos.Clone(), rad = o.rad, poly = o.poly, flags = o.flags, side = o.side, userId = o.userId };
            }
        }
        return new DtMeshData
        {
            header = header, polys = polys, verts = (float[])d.verts.Clone(), offMeshCons = cons!,
            detailMeshes = d.detailMeshes, detailVerts = d.detailVerts, detailTris = d.detailTris, bvTree = d.bvTree,
        };
    }

    private static (Vector2 Min, Vector2 Max) BoxOf(in HullCut c)
    {
        var mn = new Vector2(float.MaxValue); var mx = new Vector2(float.MinValue);
        foreach (var p in c.Footprint) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
        return (mn - new Vector2(PadM), mx + new Vector2(PadM));
    }

    // the convex hull (monotone chain), counter-clockwise
    private static List<Vector2> Hull(List<Vector2> pts)
    {
        pts.Sort(static (a, b) => a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
        var h = new List<Vector2>(pts.Count * 2);
        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        foreach (var p in pts) { while (h.Count >= 2 && Cross(h[^2], h[^1], p) <= 0f) h.RemoveAt(h.Count - 1); h.Add(p); }
        int lower = h.Count + 1;
        for (int i = pts.Count - 2; i >= 0; i--) { var p = pts[i]; while (h.Count >= lower && Cross(h[^2], h[^1], p) <= 0f) h.RemoveAt(h.Count - 1); h.Add(p); }
        if (h.Count > 1) h.RemoveAt(h.Count - 1);
        return h;
    }

    private static long Key(int ax, int az) => ((long)ax << 32) | (uint)az;

    // the provider's folded per-tile key, the infantry tile's old content taken out and its new one put in (a tile changes ⇒ its key changes ⇒ its version moves, CE-4391)
    private static void Rekey(Dictionary<long, ulong> keys, long k, DtMeshData? before, DtMeshData? after)
    {
        keys.TryGetValue(k, out ulong key);
        key ^= ContentHash(before) ^ ContentHash(after);
        keys[k] = key;
    }

    private static ulong ContentHash(DtMeshData? d)
    {
        if (d == null) return 0UL;
        ulong h = 1469598103934665603UL ^ 0x9E3779B97F4A7C15UL;
        foreach (float f in d.verts) { h ^= (uint)BitConverter.SingleToInt32Bits(f); h *= 1099511628211UL; }
        foreach (var p in d.polys) { h ^= (uint)p.areaAndtype; h *= 1099511628211UL; h ^= (uint)p.vertCount; h *= 1099511628211UL; }
        return h | 1UL;
    }

    private static int Compare(float[] a, float[] b)
    {
        int n = Math.Min(a.Length, b.Length);
        for (int i = 0; i < n; i++) { int c = a[i].CompareTo(b[i]); if (c != 0) return c; }
        return a.Length.CompareTo(b.Length);
    }
}
