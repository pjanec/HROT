// ⭐ zones spike Z8 — the WATER hand-over (§11.1, §17 B7 ②, CE-5102) on sparse-sea-mini: (W1) the inset's boats' layer (small craft) over inset ⊕ ring;
// (W2) the 50 m water grid with every cell inside the inset CLOSED; (W3) water portals computed where the layer meets open grid cells in the ring;
// (W4) a joined route basin → open sea (and back) through the cheapest portal; (W5) joint continuity, cost.
using System.Collections.Concurrent;
using System.Diagnostics;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;
using S = Hrot.Tools.TerrainSynth.SparseSeaMiniSynth;

const float Draught = 1.5f, Clearance = 2.5f, Ring = 100f, Cell = 50f, Half = 10000f;
float ix0 = (float)S.InsetMinX, iy0 = (float)S.InsetMinY, ix1 = (float)S.InsetMaxX, iy1 = (float)S.InsetMaxY;
float Dist(float x, float y) { float dx = MathF.Max(0, MathF.Max(ix0 - x, x - ix1)), dy = MathF.Max(0, MathF.Max(iy0 - y, y - iy1)); return MathF.Sqrt(dx * dx + dy * dy); }

// ── W1: the boats' layer over inset ⊕ ring: the WATER SURFACE (z 0) where depth ≥ draught, 1 m posts; cs 0.5 m (production 0.3 m — a spike economy)
var sw = Stopwatch.StartNew();
float ox = ix0 - Ring, oy = iy0 - Ring; int w = (int)(ix1 - ix0 + 2 * Ring), h = (int)(iy1 - iy0 + 2 * Ring);
var verts = new float[(w + 1) * (h + 1) * 3]; for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++) { int k = (j * (w + 1) + i) * 3; verts[k] = ox + i; verts[k + 1] = 0; verts[k + 2] = oy + j; }
var wet = new bool[w * h]; Parallel.For(0, h, j => { for (int i = 0; i < w; i++) wet[j * w + i] = -S.Height(ox + i + 0.5, oy + j + 0.5) >= Draught; });
var tris = new List<int>(); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { if (!wet[j * w + i]) continue; int v0 = j * (w + 1) + i, v1 = v0 + 1, v3 = v0 + w + 1, v2 = v3 + 1; tris.AddRange(new[] { v0, v2, v1, v0, v3, v2 }); }
var geom = new RcSampleInputGeomProvider(verts, tris.ToArray());
const float Cs = 0.5f, TileM = 24f; int tc = (int)(TileM / Cs);
int tx0 = (int)Math.Floor(ox / TileM), tx1 = (int)Math.Floor((ox + w - 0.01) / TileM), ty0 = (int)Math.Floor(oy / TileM), ty1 = (int)Math.Floor((oy + h - 0.01) / TileM);
var jobs = new List<(int, int)>(); for (int az = ty0; az <= ty1; az++) for (int ax = tx0; ax <= tx1; ax++) jobs.Add((ax, az));
var tiles = new ConcurrentBag<DtMeshData>();
Parallel.ForEach(jobs, job => { var (ax, az) = job;
    var cfg = new RcConfig(true, tc, tc, RcConfig.CalcBorder(Clearance, Cs), RcPartition.MONOTONE, Cs, 0.2f, 5f, 2f, Clearance, 1.5f, 2 * 2 * 0.09f, 10 * 10 * 0.09f, 12f, 1.3f, 6, 6f, 1f, true, false, true, new RcAreaModification(RcAreaModification.RC_AREA_FLAGS_MASK), true);
    var r = new RcBuilder().BuildTile(geom, cfg, new RcVec3f(ax * TileM, -5, az * TileM), new RcVec3f((ax + 1) * TileM, 5, (az + 1) * TileM), 0, 0, new RcAtomicInteger(0), 1, false);
    var pm = r.Mesh; if (pm == null || pm.npolys == 0) return; var fl = new int[pm.npolys]; Array.Fill(fl, 1);
    var cp = new DtNavMeshCreateParams { verts = pm.verts, vertCount = pm.nverts, polys = pm.polys, polyAreas = pm.areas, polyFlags = fl, polyCount = pm.npolys, nvp = pm.nvp, walkableHeight = 2, walkableRadius = Clearance, walkableClimb = 1.5f, bmin = pm.bmin, bmax = pm.bmax, cs = cfg.Cs, ch = cfg.Ch, buildBvTree = true, tileX = ax, tileZ = az };
    if (r.MeshDetail is { } dm) { cp.detailMeshes = dm.meshes; cp.detailVerts = dm.verts; cp.detailVertsCount = dm.nverts; cp.detailTris = dm.tris; cp.detailTriCount = dm.ntris; }
    var d = DtNavMeshBuilder.CreateNavMeshData(cp); if (d != null) tiles.Add(d); });
var nav = new DtNavMesh(); nav.Init(new DtNavMeshParams { orig = RcVec3f.Zero, tileWidth = TileM, tileHeight = TileM, maxTiles = tiles.Count, maxPolys = 1 << 14 }, 6);
foreach (var d in tiles) nav.AddTile(d, 0, 0, out _);
var q = new DtNavMeshQuery(nav); var f = new DtQueryDefaultFilter(0xffff, 0, Enumerable.Repeat(1f, 64).ToArray());
Console.WriteLine($"W1 boats' layer over inset ⊕ ring ({w} × {h} m): {tiles.Count} tiles in {sw.ElapsedMilliseconds} ms");

// ── W2: the water grid (§11.1): shallowest depth per 50 m cell (5 m samples), open ⇔ ≥ draught, eroded ⌈clearance / cell⌉ = 1 cell; inside the inset CLOSED
int n = (int)(2 * Half / Cell); var shallow = new float[n * n];
Parallel.For(0, n, j => { for (int i = 0; i < n; i++) { float m = float.MaxValue; for (float b = 0; b <= Cell; b += 5) for (float a = 0; a <= Cell; a += 5) m = MathF.Min(m, -S.Height(-Half + i * Cell + a, -Half + j * Cell + b)); shallow[j * n + i] = m; } });
var open = new bool[n * n]; for (int k = 0; k < n * n; k++) open[k] = shallow[k] >= Draught;
var er = new bool[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { bool ok = open[j * n + i]; for (int b = -1; ok && b <= 1; b++) for (int a = -1; a <= 1; a++) { int ii = i + a, jj = j + b; if (ii >= 0 && jj >= 0 && ii < n && jj < n && !open[jj * n + ii]) { ok = false; break; } } er[j * n + i] = ok; }
open = er;
(float X, float Y) Centre(int i, int j) => (-Half + (i + 0.5f) * Cell, -Half + (j + 0.5f) * Cell);
for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { var (x, y) = Centre(i, j); if (Dist(x, y) == 0) open[j * n + i] = false; }

// ── W3: the water portals — open grid cells in the ring whose centre snaps onto the boats' layer within 10 m; runs of adjacent ones → one portal each
var cand = new List<(int I, int J, RcVec3f P)>();
for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
{
    if (!open[j * n + i]) continue; var (x, y) = Centre(i, j); float d = Dist(x, y); if (d <= 0 || d > Ring) continue;
    q.FindNearestPoly(new RcVec3f(x, 0, y), new RcVec3f(10, 5, 10), f, out long r, out var p, out _); if (r != 0) cand.Add((i, j, p));
}
var seen = new HashSet<(int, int)>(); var portals = new List<(int I, int J, RcVec3f P, int Cells)>();
foreach (var c in cand)
{
    if (seen.Contains((c.I, c.J))) continue; var run = new List<(int I, int J, RcVec3f P)>(); var st = new Stack<(int, int, RcVec3f)>(); st.Push(c); seen.Add((c.I, c.J));
    while (st.Count > 0) { var (i, j, p) = st.Pop(); run.Add((i, j, p)); foreach (var o in cand) if (!seen.Contains((o.I, o.J)) && Math.Abs(o.I - i) <= 1 && Math.Abs(o.J - j) <= 1) { seen.Add((o.I, o.J)); st.Push(o); } }
    float mx = run.Average(r => r.P.X), mz = run.Average(r => r.P.Z); var best = run.OrderBy(r => (r.P.X - mx) * (r.P.X - mx) + (r.P.Z - mz) * (r.P.Z - mz)).First();
    portals.Add((best.I, best.J, best.P, run.Count));
}
Console.WriteLine($"W3 {cand.Count} ring cells qualify → {portals.Count} water portal(s): " + string.Join(", ", portals.Select(p => $"({p.P.X:F0},{p.P.Z:F0}) over {p.Cells} cells")));

// ── W4: joined routes
var g = new float[n * n]; var par = new int[n * n]; var gen = new int[n * n]; var closed = new int[n * n]; int cur = 0; var heap = new PriorityQueue<int, float>();
float WaterRoute(int s, int t)
{
    cur++; heap.Clear(); g[s] = 0; gen[s] = cur; heap.Enqueue(s, 0); int tc2 = t % n, tr = t / n;
    while (heap.TryDequeue(out int u, out _)) { if (closed[u] == cur) continue; closed[u] = cur; if (u == t) return g[t] * Cell; int uc = u % n, ur = u / n;
        for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++) { if (a == 0 && b == 0) continue; int vc = uc + a, vr = ur + b; if (vc < 0 || vr < 0 || vc >= n || vr >= n) continue; int v = vr * n + vc; if (!open[v]) continue;
            if (a != 0 && b != 0 && (!open[ur * n + vc] || !open[vr * n + uc])) continue; float nd = g[u] + (a != 0 && b != 0 ? 1.41421356f : 1f);
            if (gen[v] != cur || nd < g[v]) { g[v] = nd; gen[v] = cur; par[v] = u; int dc = Math.Abs(vc - tc2), dr = Math.Abs(vr - tr); heap.Enqueue(v, nd + Math.Max(dc, dr) + 0.41421356f * Math.Min(dc, dr)); } } }
    return float.MaxValue;
}
int CellOf(float x, float y) => (int)((y + Half) / Cell) * n + (int)((x + Half) / Cell);
float FinePath(RcVec3f a, RcVec3f b, out bool complete)
{
    complete = false; q.FindNearestPoly(a, new RcVec3f(10, 5, 10), f, out long ra, out var pa, out _); q.FindNearestPoly(b, new RcVec3f(10, 5, 10), f, out long rb, out var pb, out _);
    if (ra == 0 || rb == 0) return float.MaxValue; var path = new long[4096]; q.FindPath(ra, rb, pa, pb, f, path.AsSpan(), out int k, path.Length); if (k == 0 || path[k - 1] != rb) return float.MaxValue;
    var stp = new DtStraightPath[1024]; q.FindStraightPath(pa, pb, path.AsSpan(0, k), k, stp.AsSpan(), out int sn, stp.Length, 0); float len = 0; for (int i = 1; i < sn; i++) len += RcVec3f.Distance(stp[i - 1].pos, stp[i].pos); complete = true; return len;
}
void Joined(string what, float bx, float by, float sx, float sy)
{
    var t = Stopwatch.StartNew(); var basin = new RcVec3f(bx, 0, by); int goal = CellOf(sx, sy); float best = float.MaxValue; string via = "";
    foreach (var p in portals) { float a = FinePath(basin, p.P, out bool c); if (!c) continue; float b = WaterRoute(p.J * n + p.I, goal); if (b == float.MaxValue) continue; if (a + b < best) { best = a + b; via = $"({p.P.X:F0},{p.P.Z:F0})"; } }
    Console.WriteLine($"W4 {what}: {(best < float.MaxValue ? $"JOINED {best:F0} m via the portal {via}" : "NO ROUTE")}; straight {MathF.Sqrt((sx - bx) * (sx - bx) + (sy - by) * (sy - by)):F0} m; {t.ElapsedMilliseconds} ms");
}
Joined("the basin (0,8100) → 6 km out (3000,2800)      ", 0, 8100, 3000, 2800);
Joined("the basin (0,8100) → beyond the island (0,-3000)", 0, 8100, 0, -3000);
{   // a boat cannot leave by the grid INSIDE the inset: is any open cell inside? and does the grid alone reach the basin?
    int inside = 0; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { var (x, y) = Centre(i, j); if (Dist(x, y) == 0 && open[j * n + i]) inside++; }
    Console.WriteLine($"W5 open grid cells inside the inset: {inside} (must be 0) · the basin's own cell open on the grid: {open[CellOf(0, 8100)]} (must be False)");
}
