// ⭐ zones spike Z1 — the OUTER (coarse) navmesh premises of DESIGN_Sparse_Terrain_Build.md §16, measured on sparse-land-mini's generator.
// Premises: (P1) DotRecast bakes 10 m cells in 1 200 m tiles with agent radius 0; (P2) a road CROSSING LINK (one per run of cut cells along a road edge,
// radius 15 m) carries a vehicle across the river (bridge), the pass and the narrow notch; (P3) the river is never crossed elsewhere; (P4) the steep cut
// keeps the 12 m cliff closed; (P5) the built-up area closes the hamlet's blocks to vehicles while the street volume keeps its street open;
// (P6) costs: bake time, tiles, polys, the height error against the true ground.
using System.Diagnostics;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;
using L = Hrot.Tools.TerrainSynth.SparseLandMiniSynth;

const float Cs = 10f, Ch = 0.2f, TileM = 1200f, Post = 20f, Half = 4000f;
const int AreaBuiltUp = 9, AreaStreet = 10, FlagWalk = 1, FlagBuiltUp = 2, FlagCross = 32;
int N = (int)(2 * Half / Post) + 1, C = N - 1;
var sw = Stopwatch.StartNew();

// ── posts: box mean of 2 m samples over the post's 20 m footprint (§12) ──────────────────────────────────────────────
var post = new float[N * N];
Parallel.For(0, N, j => { for (int i = 0; i < N; i++) { double x = -Half + i * Post, y = -Half + j * Post, s = 0; int n = 0;
    for (double dy = -10; dy <= 10; dy += 2) for (double dx = -10; dx <= 10; dx += 2) { s += L.Height(x + dx, y + dy); n++; } post[j * N + i] = (float)(s / n); } });
// ── per 20 m cell: the steepest 1 m slope (B4's `steepest` byte) and water overlap ─────────────────────────────────────
var steep = new float[C * C]; var water = new bool[C * C];
Parallel.For(0, C, j => { var h = new float[21 * 21]; for (int i = 0; i < C; i++) { double x0 = -Half + i * Post, y0 = -Half + j * Post; bool w = false;
    for (int b = 0; b <= 20; b++) for (int a = 0; a <= 20; a++) { double x = x0 + a, y = y0 + b; h[b * 21 + a] = L.Height(x, y); if (Math.Abs(x - L.RiverX(y)) < L.RiverHalf) w = true; }
    float m = 0; for (int b = 0; b <= 20; b++) for (int a = 0; a <= 20; a++) { if (a < 20) m = MathF.Max(m, MathF.Abs(h[b * 21 + a + 1] - h[b * 21 + a])); if (b < 20) m = MathF.Max(m, MathF.Abs(h[(b + 1) * 21 + a] - h[b * 21 + a])); }
    steep[j * C + i] = MathF.Atan(m) * 180f / MathF.PI; water[j * C + i] = w; } });
bool InInset(double x, double y) => (x > L.InsetMinX && x < L.InsetMaxX && y > L.InsetMinY && y < L.InsetMaxY) || (x > L.FarmMinX && x < L.FarmMaxX && y > L.FarmMinY && y < L.FarmMaxY);
Console.WriteLine($"posts + cells: {sw.ElapsedMilliseconds} ms; cells steeper than 20°: {steep.Count(s => s > 20) * 100.0 / steep.Length:F1} %, than 46°: {steep.Count(s => s > 46)}, water cells: {water.Count(w => w)}");

foreach (var (layer, maxSlope, agentH) in new[] { ("vehicle", 20f, 2.5f), ("infantry", 46f, 1.8f) })
{
    sw.Restart();
    float climb = Cs * MathF.Tan(maxSlope * MathF.PI / 180f);
    bool Cut(int i, int j) => water[j * C + i] || steep[j * C + i] > maxSlope || InInset(-Half + (i + 0.5) * Post, -Half + (j + 0.5) * Post);
    // soup
    var verts = new float[N * N * 3]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int k = (j * N + i) * 3; verts[k] = -Half + i * Post; verts[k + 1] = post[j * N + i]; verts[k + 2] = -Half + j * Post; }
    var tris = new List<int>(C * C * 6); int cut = 0;
    for (int j = 0; j < C; j++) for (int i = 0; i < C; i++) { if (Cut(i, j)) { cut++; continue; } int v0 = j * N + i, v1 = v0 + 1, v3 = v0 + N, v2 = v3 + 1; tris.AddRange(new[] { v0, v2, v1, v0, v3, v2 }); }
    var geom = new RcSampleInputGeomProvider(verts, tris.ToArray());
    // areas: the hamlet's built-up block, then its street (the last volume wins — §16)
    float hy0 = (float)(L.HamletY - 70), hy1 = (float)(L.HamletY + 70);
    geom.AddConvexVolume(new float[] { -30, 0, hy0, 30, 0, hy0, 30, 0, hy1, -30, 0, hy1 }, -100, 400, new RcAreaModification(AreaBuiltUp));
    float sw2 = MathF.Max(8f, 2 * Cs) / 2;   // a street volume at least one cell wide each side of the centre line
    geom.AddConvexVolume(new float[] { -sw2, 0, hy0 - 100, sw2, 0, hy0 - 100, sw2, 0, hy1 + 100, -sw2, 0, hy1 + 100 }, -100, 400, new RcAreaModification(AreaStreet));
    // crossing links: walk every road edge in 10 m samples; a run of samples in CUT cells becomes one two-way link (§16 CrossingLinks)
    var links = new List<(RcVec3f A, RcVec3f B)>();
    bool CutAt(double x, double y) { int i = (int)Math.Floor((x + Half) / Post), j = (int)Math.Floor((y + Half) / Post); return i < 0 || j < 0 || i >= C || j >= C || Cut(i, j); }
    foreach (var (_, pts) in L.Roads())
    {
        var samples = new List<(double X, double Y)>();
        for (int s = 1; s < pts.Count; s++) { var (ax, ay) = pts[s - 1]; var (bx, by) = pts[s]; double len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); int n = Math.Max(1, (int)Math.Ceiling(len / 10)); for (int k = (s == 1 ? 0 : 1); k <= n; k++) samples.Add((ax + (bx - ax) * k / n, ay + (by - ay) * k / n)); }
        int lastOpen = -1; bool inRun = false;
        for (int k = 0; k < samples.Count; k++)
        {
            bool c = CutAt(samples[k].X, samples[k].Y);
            if (!c) { if (inRun && lastOpen >= 0) { var p = samples[lastOpen]; var e = samples[k]; links.Add((new RcVec3f((float)p.X, L.Height(p.X, p.Y), (float)p.Y), new RcVec3f((float)e.X, L.Height(e.X, e.Y), (float)e.Y))); } inRun = false; lastOpen = k; }
            else inRun = true;
        }
    }
    // bake: 1 200 m tiles, absolute tile coordinates, world origin (as RecastNavmeshBaker)
    int tileCells = (int)MathF.Round(TileM / Cs), t0 = (int)Math.Floor(-Half / TileM), t1 = (int)Math.Floor((Half - 0.01) / TileM);
    var prm = new DtNavMeshParams { orig = RcVec3f.Zero, tileWidth = TileM, tileHeight = TileM, maxTiles = (t1 - t0 + 1) * (t1 - t0 + 1), maxPolys = 1 << 16 };
    var nav = new DtNavMesh(); if (nav.Init(prm, 6).Failed()) throw new Exception("init");
    int polys = 0, tilesBaked = 0, linksPlaced = 0;
    for (int az = t0; az <= t1; az++) for (int ax = t0; ax <= t1; ax++)
    {
        var cfg = new RcConfig(true, tileCells, tileCells, RcConfig.CalcBorder(0f, Cs), RcPartition.MONOTONE, Cs, Ch, maxSlope, agentH, 0f, climb,
            Cs * Cs * 4, Cs * Cs * 20, 12f * Cs, 1.3f, 6, 6f * Cs, 1f, true, false, true, new RcAreaModification(RcAreaModification.RC_AREA_FLAGS_MASK), true);
        var bmin = new RcVec3f(ax * TileM, -200, az * TileM); var bmax = new RcVec3f((ax + 1) * TileM, 600, (az + 1) * TileM);
        var r = new RcBuilder().BuildTile(geom, cfg, bmin, bmax, 0, 0, new RcAtomicInteger(0), 1, false);
        var pm = r.Mesh; if (pm == null || pm.npolys == 0) continue;
        var flags = new int[pm.npolys]; for (int p = 0; p < pm.npolys; p++) flags[p] = pm.areas[p] == AreaBuiltUp ? FlagBuiltUp : FlagWalk;
        var cp = new DtNavMeshCreateParams { verts = pm.verts, vertCount = pm.nverts, polys = pm.polys, polyAreas = pm.areas, polyFlags = flags, polyCount = pm.npolys, nvp = pm.nvp,
            walkableHeight = agentH, walkableRadius = 0, walkableClimb = climb, bmin = pm.bmin, bmax = pm.bmax, cs = cfg.Cs, ch = cfg.Ch, buildBvTree = true, tileX = ax, tileZ = az };
        var mine = links.Where(l => (int)Math.Floor(l.A.X / TileM) == ax && (int)Math.Floor(l.A.Z / TileM) == az).ToList();
        if (mine.Count > 0)
        {
            int n = mine.Count; var lv = new float[n * 6]; var rad = new float[n]; var lf = new int[n]; var la = new int[n]; var ld = new int[n]; var lu = new int[n];
            for (int k = 0; k < n; k++) { var (a, b) = mine[k]; lv[k * 6] = a.X; lv[k * 6 + 1] = a.Y; lv[k * 6 + 2] = a.Z; lv[k * 6 + 3] = b.X; lv[k * 6 + 4] = b.Y; lv[k * 6 + 5] = b.Z; rad[k] = 1.5f * Cs; lf[k] = FlagCross; la[k] = 63; ld[k] = 1; lu[k] = k; }
            cp.offMeshConVerts = lv; cp.offMeshConRad = rad; cp.offMeshConFlags = lf; cp.offMeshConAreas = la; cp.offMeshConDir = ld; cp.offMeshConUserID = lu; cp.offMeshConCount = n; linksPlaced += n;
        }
        if (r.MeshDetail is { } dm) { cp.detailMeshes = dm.meshes; cp.detailVerts = dm.verts; cp.detailVertsCount = dm.nverts; cp.detailTris = dm.tris; cp.detailTriCount = dm.ntris; }
        var data = DtNavMeshBuilder.CreateNavMeshData(cp); if (data == null) { Console.WriteLine($"  tile {ax},{az}: CreateNavMeshData null"); continue; }
        if (nav.AddTile(data, 0, 0, out _).Failed()) { Console.WriteLine($"  tile {ax},{az}: AddTile failed"); continue; }
        polys += pm.npolys; tilesBaked++;
    }
    int builtUpPolys = 0, streetPolys = 0;
    for (int ti = 0; ti < nav.GetMaxTiles(); ti++) { var t = nav.GetTile(ti); if (t?.data == null) continue; for (int pi = 0; pi < t.data.header.polyCount; pi++) { int ar = t.data.polys[pi].GetArea(); if (ar == AreaBuiltUp) builtUpPolys++; if (ar == AreaStreet) streetPolys++; } }
    Console.WriteLine($"\n[{layer}] built-up polys {builtUpPolys}, street polys {streetPolys}");
    Console.WriteLine($"[{layer}] slope {maxSlope}°, climb {climb:F1} m, cut cells {cut * 100.0 / (C * C):F1} %; baked {tilesBaked} tiles, {polys} polys, {links.Count} crossing links ({linksPlaced} placed) in {sw.ElapsedMilliseconds} ms");
    foreach (var l in links) Console.WriteLine($"  link ({l.A.X:F0},{l.A.Z:F0}) → ({l.B.X:F0},{l.B.Z:F0})  {RcVec3f.Distance(l.A, l.B):F0} m");

    var q = new DtNavMeshQuery(nav);
    var withLinks = new DtQueryDefaultFilter(layer == "vehicle" ? FlagWalk | FlagCross : FlagWalk | FlagBuiltUp | FlagCross, 0, new float[64].Select(_ => 1f).ToArray());
    var noLinks = new DtQueryDefaultFilter(layer == "vehicle" ? FlagWalk : FlagWalk | FlagBuiltUp, 0, new float[64].Select(_ => 1f).ToArray());
    void Route(string what, double ax, double ay, double bx, double by, DtQueryDefaultFilter f)
    {
        var a = new RcVec3f((float)ax, L.Height(ax, ay), (float)ay); var b = new RcVec3f((float)bx, L.Height(bx, by), (float)by); var ext = new RcVec3f(30, 100, 30);
        q.FindNearestPoly(a, ext, f, out long ra, out var pa, out _); q.FindNearestPoly(b, ext, f, out long rb, out var pb, out _);
        if (ra == 0 || rb == 0) { Console.WriteLine($"  {what}: NO POLY at {(ra == 0 ? "start" : "goal")}"); return; }
        var path = new long[4096]; var st = q.FindPath(ra, rb, pa, pb, f, path.AsSpan(), out int n, path.Length);
        bool complete = n > 0 && path[n - 1] == rb;
        var straight = new DtStraightPath[1024]; q.FindStraightPath(pa, pb, path.AsSpan(0, n), n, straight.AsSpan(), out int sn, straight.Length, 0);
        float len = 0, maxErr = 0; int crossLinks = 0;
        for (int k = 0; k < sn; k++) { if (k > 0) len += RcVec3f.Distance(straight[k - 1].pos, straight[k].pos); if ((straight[k].flags & DtStraightPathFlags.DT_STRAIGHTPATH_OFFMESH_CONNECTION) != 0) crossLinks++;   // one flagged vertex per link taken
            maxErr = MathF.Max(maxErr, MathF.Abs(straight[k].pos.Y - L.Height(straight[k].pos.X, straight[k].pos.Z))); }
        Console.WriteLine($"  {what}: {(complete ? "COMPLETE" : "partial/none")}, {n} polys, {len:F0} m (straight {Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)):F0}), {crossLinks} links taken, END GAP {(sn > 0 ? Math.Sqrt((straight[sn - 1].pos.X - bx) * (straight[sn - 1].pos.X - bx) + (straight[sn - 1].pos.Z - by) * (straight[sn - 1].pos.Z - by)) : -1):F0} m, waypoint z error max {maxErr:F1} m");
    }
    double rx0 = L.RiverX(-600);
    Route("west bank → east bank, cross-country (needs the bridge)      ", rx0 - 500, -600, rx0 + 500, -600, withLinks);
    Route("   … same, links OFF (the river must stay closed)           ", rx0 - 500, -600, rx0 + 500, -600, noLinks);
    Route("west of ridge → east of ridge (a pass or the notch)          ", L.RidgeX - 700, 1200, L.RidgeX + 700, 1200, withLinks);
    Route("   … same, links OFF                                         ", L.RidgeX - 700, 1200, L.RidgeX + 700, 1200, noLinks);
    Route("below the cliff → above it (must go round)                   ", -2800, -3700, -2800, -3300, withLinks);
    Route("off-road → the hamlet street (egress lands on the street)    ", 600, -2000, 0, -2000, withLinks);
    Route("the hamlet street, south end → north end                     ", 0, -2120, 0, -1880, withLinks);
    Route("into a block between houses (x 22, closed to vehicles)       ", 600, -2000, 22, -2000, withLinks);
    Route("far west → village ring west edge (8 km diagonal-ish)        ", -3900, -3900, L.InsetMinX - 50, 0, withLinks);
}
