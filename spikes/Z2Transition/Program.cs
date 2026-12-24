// ⭐ zones spike Z2 — the TRANSITION premises of DESIGN_Sparse_Terrain_Build.md §11.2: (T1) the fine mesh baked over inset ⊕ ring and the outer mesh
// OVERLAP in the ring, so portals exist (road crossings + 100 m samples snapping onto BOTH within one outer cell); (T2) a joined route outer → portal →
// fine exists and the joint is continuous; (T3) the choice of the cheapest COMPLETE portal works when the goal is cut off from some portals (the farm:
// the river splits it); (T4) inset → outer → inset; (T5) a re-plan from inside the ring plans straight on the goal's mesh (stateless); (T6) the cost.
using System.Collections.Concurrent;
using System.Diagnostics;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;
using L = Hrot.Tools.TerrainSynth.SparseLandMiniSynth;

const float Half = 4000f, Ring = 100f;
bool Water(double x, double y) => Math.Abs(x - L.RiverX(y)) < L.RiverHalf;
bool InHouse(double x, double y) { foreach (var b in L.Buildings()) { double x0 = double.MaxValue, x1 = double.MinValue, y0 = double.MaxValue, y1 = double.MinValue; foreach (var (px, py) in b.Footprint) { x0 = Math.Min(x0, px); x1 = Math.Max(x1, px); y0 = Math.Min(y0, py); y1 = Math.Max(y1, py); } if (x >= x0 && x <= x1 && y >= y0 && y <= y1) return true; } return false; }
var insets = new[] { ("village", L.InsetMinX, L.InsetMinY, L.InsetMaxX, L.InsetMaxY), ("farm", L.FarmMinX, L.FarmMinY, L.FarmMaxX, L.FarmMaxY) };
bool InAnyInset(double x, double y) => insets.Any(r => x > r.Item2 && x < r.Item4 && y > r.Item3 && y < r.Item5);

// ── the OUTER vehicle mesh (Z1's recipe), inset interiors cut, rings kept ─────────────────────────────────────────────
var sw = Stopwatch.StartNew();
var outer = BakeGrid(-Half, -Half, 2 * Half, 20f, 10f, 1200f, 20f, 0f, 2.0f, 10f * MathF.Tan(20f * MathF.PI / 180f), (x0, y0, x1, y1) => {
    double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2; if (InAnyInset(cx, cy)) return true;
    for (double y = y0; y <= y1; y += 2) for (double x = x0; x <= x1; x += 2) if (Water(x, y)) return true;
    float m = 0; for (double y = y0; y < y1; y += 1) for (double x = x0; x < x1; x += 1) { float h = L.Height(x, y); m = MathF.Max(m, MathF.Max(MathF.Abs(L.Height(x + 1, y) - h), MathF.Abs(L.Height(x, y + 1) - h))); }
    return MathF.Atan(m) * 180 / MathF.PI > 20f; }, roadLinks: true);
Console.WriteLine($"outer vehicle mesh: {outer.Tiles} tiles, {outer.Polys} polys, {outer.Links} links, {sw.ElapsedMilliseconds} ms");

// ── the FINE vehicle meshes over inset ⊕ ring: 1 m posts, 0.3 m cells, 24 m tiles, radius 1.8 m (RecastNavmeshBaker.VehicleParams) ─────────
var fine = new Dictionary<string, Mesh>();
foreach (var (name, x0, y0, x1, y1) in insets)
{
    sw.Restart();
    double ox = x0 - Ring, oy = y0 - Ring, size = Math.Max(x1 - x0, y1 - y0) + 2 * Ring;
    fine[name] = BakeGrid(ox, oy, size, 1f, 0.3f, 24f, 20f, 1.8f, 2.0f, 0.3f, (a, b, c, d) => { double cx = (a + c) / 2, cy = (b + d) / 2; return Water(cx, cy) || InHouse(cx, cy); }, roadLinks: false);
    Console.WriteLine($"fine mesh {name} ({size:F0} m square incl. ring): {fine[name].Tiles} tiles, {fine[name].Polys} polys, {sw.ElapsedMilliseconds} ms");
}

// ── T1: the portals per ring ─────────────────────────────────────────────────────────────────────────────────────────
var portals = new Dictionary<string, List<(RcVec3f P, string Kind)>>();
foreach (var (name, x0, y0, x1, y1) in insets)
{
    double m = Ring / 2, rx0 = x0 - m, ry0 = y0 - m, rx1 = x1 + m, ry1 = y1 + m;   // the ring's middle line
    var cand = new List<(double X, double Y, string Kind)>();
    var sq = new[] { (rx0, ry0), (rx1, ry0), (rx1, ry1), (rx0, ry1), (rx0, ry0) };
    foreach (var (_, pts) in L.Roads()) for (int s = 1; s < pts.Count; s++) for (int e = 0; e < 4; e++) if (Intersect(pts[s - 1], pts[s], sq[e], sq[e + 1], out var ip)) cand.Add((ip.X, ip.Y, "road"));
    for (int e = 0; e < 4; e++) { var (ax, ay) = sq[e]; var (bx, by) = sq[e + 1]; double len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)); for (double t = 0; t < len; t += 100) cand.Add((ax + (bx - ax) * t / len, ay + (by - ay) * t / len, "sample")); }
    var list = new List<(RcVec3f, string)>(); int rejected = 0;
    foreach (var (cx, cy, kind) in cand)
    {
        var p = new RcVec3f((float)cx, L.Height(cx, cy), (float)cy);
        bool okF = fine[name].Snap(p, 10f, out var pf), okO = outer.Snap(p, 10f, out var po);
        if (okF && okO && Dist2(pf, po) <= 10f) list.Add((new RcVec3f(pf.X, L.Height(pf.X, pf.Z), pf.Z), kind)); else rejected++;
    }
    portals[name] = list;
    Console.WriteLine($"ring {name}: {list.Count} portals ({list.Count(p => p.Item2 == "road")} road, {list.Count(p => p.Item2 == "sample")} sampled), {rejected} candidates rejected (off a mesh or > one outer cell apart)");
}

// ── T2/T3/T4: joined routes ───────────────────────────────────────────────────────────────────────────────────────────
float Plan(Mesh m, RcVec3f a, RcVec3f b, out bool complete, out float gap) => m.Path(a, b, out complete, out gap);
void OuterToInset(string what, double ax, double ay, string inset, double gx, double gy)
{
    var t = Stopwatch.StartNew(); var A = new RcVec3f((float)ax, L.Height(ax, ay), (float)ay); var G = new RcVec3f((float)gx, L.Height(gx, gy), (float)gy);
    int searches = 0; float best = float.MaxValue; (RcVec3f P, string Kind) bestP = default; int completeOuter = 0, completeFine = 0;
    foreach (var p in portals[inset])
    {
        float a = Plan(outer, A, p.P, out bool ca, out _); searches++; if (!ca) continue; completeOuter++;
        float g = Plan(fine[inset], p.P, G, out bool cg, out _); searches++; if (!cg) continue; completeFine++;
        if (a + g < best) { best = a + g; bestP = p; }
    }
    Console.WriteLine($"  {what}: {(best < float.MaxValue ? $"JOINED {best:F0} m via a {bestP.Kind} portal at ({bestP.P.X:F0},{bestP.P.Z:F0})" : "NO COMPLETE ROUTE")}; portals complete on the outer leg {completeOuter}/{portals[inset].Count}, then on the fine leg {completeFine}; straight {Math.Sqrt((gx - ax) * (gx - ax) + (gy - ay) * (gy - ay)):F0} m; {searches} searches, {t.ElapsedMilliseconds} ms (all-portal; §11.2's one-to-many makes it 2 searches)");
}
OuterToInset("outer (2000,-800) → village crossroads             ", 2000, -800, "village", 3000, 0);
OuterToInset("outer (3900,800) → village crossroads (from the east)", 3900, 800, "village", 3000, 0);
double eastOfRiver = L.RiverX(1150) + 120, westOfRiver = L.RiverX(1150) - 150;
OuterToInset("outer west (-2200,1150) → farm WEST of the river    ", -2200, 1150, "farm", westOfRiver, 1150);
OuterToInset("outer west (-2200,1150) → farm EAST of the river    ", -2200, 1150, "farm", eastOfRiver, 1150);

{   // T4: village → farm, through the outer
    var t = Stopwatch.StartNew(); var A = new RcVec3f(3000, L.Height(3000, 0), 0); var G = new RcVec3f((float)westOfRiver, L.Height(westOfRiver, 1150), 1150);
    float best = float.MaxValue; int searches = 0;
    var legA = portals["village"].Select(p => (p, Plan(fine["village"], A, p.P, out bool c, out _), c)).Where(x => x.c).ToList(); searches += portals["village"].Count;
    var legG = portals["farm"].Select(p => (p, Plan(fine["farm"], p.P, G, out bool c, out _), c)).Where(x => x.c).ToList(); searches += portals["farm"].Count;
    foreach (var a in legA.OrderBy(x => x.Item2).Take(4)) foreach (var g in legG.OrderBy(x => x.Item2).Take(4)) { float mid = Plan(outer, a.p.P, g.p.P, out bool c, out _); searches++; if (c) best = MathF.Min(best, a.Item2 + mid + g.Item2); }
    Console.WriteLine($"  village crossroads → farm (west of the river), inset → outer → inset: {(best < float.MaxValue ? $"JOINED {best:F0} m" : "NO ROUTE")}; {legA.Count} village portals reachable, {legG.Count} farm portals reach the goal; {searches} searches, {t.ElapsedMilliseconds} ms");
}
{   // T5: a re-plan from inside the village's ring — planned straight on the fine mesh, no portal
    var S = new RcVec3f((float)(L.InsetMinX - 40), L.Height(L.InsetMinX - 40, -200), -200); var G = new RcVec3f(3000, L.Height(3000, 0), 0);
    float d = Plan(fine["village"], S, G, out bool c, out float gap); bool onOuter = outer.Snap(S, 2f, out _);
    Console.WriteLine($"  re-plan from inside the village ring (40 m out): fine mesh {(c ? $"COMPLETE {d:F0} m" : "none")}, the same point on the outer mesh too: {onOuter}");
}

static float Dist2(RcVec3f a, RcVec3f b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
static bool Intersect((double X, double Y) p1, (double X, double Y) p2, (double X, double Y) q1, (double X, double Y) q2, out (double X, double Y) ip)
{
    ip = default; double d = (p2.X - p1.X) * (q2.Y - q1.Y) - (p2.Y - p1.Y) * (q2.X - q1.X); if (Math.Abs(d) < 1e-9) return false;
    double t = ((q1.X - p1.X) * (q2.Y - q1.Y) - (q1.Y - p1.Y) * (q2.X - q1.X)) / d, u = ((q1.X - p1.X) * (p2.Y - p1.Y) - (q1.Y - p1.Y) * (p2.X - p1.X)) / d;
    if (t < 0 || t > 1 || u < 0 || u > 1) return false; ip = (p1.X + t * (p2.X - p1.X), p1.Y + t * (p2.Y - p1.Y)); return true;
}

// One square grid of posts → one Detour mesh. cut(x0,y0,x1,y1) drops a post cell. roadLinks: Z1's crossing links.
static Mesh BakeGrid(double ox, double oy, double size, float post, float cs, float tileM, float slope, float radius, float agentH, float climb, Func<double, double, double, double, bool> cut, bool roadLinks)
{
    int n = (int)Math.Round(size / post) + 1, c = n - 1;
    var verts = new float[n * n * 3];
    Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { double x = ox + i * post, y = oy + j * post; int k = (j * n + i) * 3; verts[k] = (float)x; verts[k + 1] = L.Height(x, y); verts[k + 2] = (float)y; } });
    var isCut = new bool[c * c];
    Parallel.For(0, c, j => { for (int i = 0; i < c; i++) isCut[j * c + i] = cut(ox + i * post, oy + j * post, ox + (i + 1) * post, oy + (j + 1) * post); });
    var tris = new List<int>(c * c * 6);
    for (int j = 0; j < c; j++) for (int i = 0; i < c; i++) { if (isCut[j * c + i]) continue; int v0 = j * n + i, v1 = v0 + 1, v3 = v0 + n, v2 = v3 + 1; tris.AddRange(new[] { v0, v2, v1, v0, v3, v2 }); }
    var geom = new RcSampleInputGeomProvider(verts, tris.ToArray());
    var links = new List<(RcVec3f A, RcVec3f B)>();
    if (roadLinks)
    {
        bool CutAt(double x, double y) { int i = (int)Math.Floor((x - ox) / post), j = (int)Math.Floor((y - oy) / post); return i < 0 || j < 0 || i >= c || j >= c || isCut[j * c + i]; }
        foreach (var (_, pts) in L.Roads())
        {
            var s = new List<(double X, double Y)>();
            for (int q = 1; q < pts.Count; q++) { var (ax, ay) = pts[q - 1]; var (bx, by) = pts[q]; int m = Math.Max(1, (int)Math.Ceiling(Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)) / 10)); for (int k = (q == 1 ? 0 : 1); k <= m; k++) s.Add((ax + (bx - ax) * k / m, ay + (by - ay) * k / m)); }
            int last = -1; bool run = false;
            for (int k = 0; k < s.Count; k++) { if (!CutAt(s[k].X, s[k].Y)) { if (run && last >= 0) links.Add((new RcVec3f((float)s[last].X, L.Height(s[last].X, s[last].Y), (float)s[last].Y), new RcVec3f((float)s[k].X, L.Height(s[k].X, s[k].Y), (float)s[k].Y))); run = false; last = k; } else run = true; }
        }
    }
    int tileCells = (int)MathF.Round(tileM / cs);
    int tx0 = (int)Math.Floor(ox / tileM), tx1 = (int)Math.Floor((ox + size - 0.01) / tileM), ty0 = (int)Math.Floor(oy / tileM), ty1 = (int)Math.Floor((oy + size - 0.01) / tileM);
    var jobs = new List<(int X, int Z)>(); for (int az = ty0; az <= ty1; az++) for (int ax = tx0; ax <= tx1; ax++) jobs.Add((ax, az));
    var results = new ConcurrentBag<(DtMeshData Data, int Polys)>();
    Parallel.ForEach(jobs, job =>
    {
        var cfg = new RcConfig(true, tileCells, tileCells, RcConfig.CalcBorder(radius, cs), RcPartition.MONOTONE, cs, 0.2f, slope, agentH, radius, climb,
            MathF.Max(cs * cs * 4, 2 * 2 * 0.09f), MathF.Max(cs * cs * 20, 10 * 10 * 0.09f), MathF.Max(12f, 12f * cs), 1.3f, 6, MathF.Max(6f, 6f * cs), 1f, true, false, true, new RcAreaModification(RcAreaModification.RC_AREA_FLAGS_MASK), true);
        var r = new RcBuilder().BuildTile(geom, cfg, new RcVec3f(job.X * tileM, -200, job.Z * tileM), new RcVec3f((job.X + 1) * tileM, 600, (job.Z + 1) * tileM), 0, 0, new RcAtomicInteger(0), 1, false);
        var pm = r.Mesh; if (pm == null || pm.npolys == 0) return;
        var flags = new int[pm.npolys]; Array.Fill(flags, 1);
        var cp = new DtNavMeshCreateParams { verts = pm.verts, vertCount = pm.nverts, polys = pm.polys, polyAreas = pm.areas, polyFlags = flags, polyCount = pm.npolys, nvp = pm.nvp,
            walkableHeight = agentH, walkableRadius = radius, walkableClimb = climb, bmin = pm.bmin, bmax = pm.bmax, cs = cfg.Cs, ch = cfg.Ch, buildBvTree = true, tileX = job.X, tileZ = job.Z };
        var mine = links.Where(l => (int)Math.Floor(l.A.X / tileM) == job.X && (int)Math.Floor(l.A.Z / tileM) == job.Z).ToList();
        if (mine.Count > 0)
        {
            int m = mine.Count; var lv = new float[m * 6]; var rad = new float[m]; var lf = new int[m]; var la = new int[m]; var ld = new int[m]; var lu = new int[m];
            for (int k = 0; k < m; k++) { var (a, b) = mine[k]; lv[k * 6] = a.X; lv[k * 6 + 1] = a.Y; lv[k * 6 + 2] = a.Z; lv[k * 6 + 3] = b.X; lv[k * 6 + 4] = b.Y; lv[k * 6 + 5] = b.Z; rad[k] = 15f; lf[k] = 32; la[k] = 63; ld[k] = 1; lu[k] = k; }
            cp.offMeshConVerts = lv; cp.offMeshConRad = rad; cp.offMeshConFlags = lf; cp.offMeshConAreas = la; cp.offMeshConDir = ld; cp.offMeshConUserID = lu; cp.offMeshConCount = m;
        }
        if (r.MeshDetail is { } dm) { cp.detailMeshes = dm.meshes; cp.detailVerts = dm.verts; cp.detailVertsCount = dm.nverts; cp.detailTris = dm.tris; cp.detailTriCount = dm.ntris; }
        var data = DtNavMeshBuilder.CreateNavMeshData(cp); if (data != null) results.Add((data, pm.npolys));
    });
    var nav = new DtNavMesh(); nav.Init(new DtNavMeshParams { orig = RcVec3f.Zero, tileWidth = tileM, tileHeight = tileM, maxTiles = Math.Max(1, results.Count), maxPolys = 1 << 14 }, 6);
    int polys = 0, tiles = 0; foreach (var (d, p) in results.OrderBy(x => x.Data.header.x).ThenBy(x => x.Data.header.y)) if (nav.AddTile(d, 0, 0, out _).Succeeded()) { polys += p; tiles++; }
    return new Mesh(nav, tiles, polys, links.Count);
}

sealed record Mesh(DtNavMesh Nav, int Tiles, int Polys, int Links)
{
    private readonly DtNavMeshQuery _q = new(Nav);
    private readonly DtQueryDefaultFilter _f = new(0xffff, 0, Enumerable.Repeat(1f, 64).ToArray());
    public bool Snap(RcVec3f p, float r, out RcVec3f s) { _q.FindNearestPoly(p, new RcVec3f(r, 60, r), _f, out long rf, out s, out _); return rf != 0; }
    public float Path(RcVec3f a, RcVec3f b, out bool complete, out float gap)
    {
        complete = false; gap = float.MaxValue; var ext = new RcVec3f(10, 60, 10);
        _q.FindNearestPoly(a, ext, _f, out long ra, out var pa, out _); _q.FindNearestPoly(b, ext, _f, out long rb, out var pb, out _);
        if (ra == 0 || rb == 0) return float.MaxValue;
        var path = new long[8192]; _q.FindPath(ra, rb, pa, pb, _f, path.AsSpan(), out int n, path.Length);
        if (n == 0) return float.MaxValue;
        var st = new DtStraightPath[2048]; _q.FindStraightPath(pa, pb, path.AsSpan(0, n), n, st.AsSpan(), out int sn, st.Length, 0);
        float len = 0; for (int k = 1; k < sn; k++) len += RcVec3f.Distance(st[k - 1].pos, st[k].pos);
        gap = sn > 0 ? MathF.Sqrt((st[sn - 1].pos.X - b.X) * (st[sn - 1].pos.X - b.X) + (st[sn - 1].pos.Z - b.Z) * (st[sn - 1].pos.Z - b.Z)) : float.MaxValue;
        complete = path[n - 1] == rb && gap < 3f;
        return len;
    }
}
