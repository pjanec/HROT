// ⭐ zones spike Z6 — EQS out on the OUTER (§11.2 SampleNavmeshPoints, B6 ④⑤): (E1) today's sampler gives one point per POLYGON — how many does a coarse
// mesh give round a unit? (E2) a lattice snapped onto the outer mesh, z from the ground: how many candidates? (E3) reverse-slope cover: of those, how many
// are hidden from a threat 800 m off (the composed trace = the outer grid here), and reachable? (E4) cost.
using System.Diagnostics;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;
using Fdp.Toolkit.Terrain;
using L = Hrot.Tools.TerrainSynth.SparseLandMiniSynth;

const float Half = 4000, Post = 20, Cs = 10, TileM = 1200;
int N = (int)(2 * Half / Post) + 1, C = N - 1;
var post = new float[N * N];
Parallel.For(0, N, j => { for (int i = 0; i < N; i++) { double x = -Half + i * Post, y = -Half + j * Post, s = 0; int n = 0; for (double dy = -10; dy <= 10; dy += 2) for (double dx = -10; dx <= 10; dx += 2) { s += L.Height(x + dx, y + dy); n++; } post[j * N + i] = (float)(s / n); } });
var grid = new TerrainHeightGrid(new System.Numerics.Vector2(-Half, -Half), Post, N, N, post);
bool Water(double x, double y) => Math.Abs(x - L.RiverX(y)) < L.RiverHalf + Post;
// the outer infantry mesh (Z1's recipe, water cut, no links: E3 asks for cover, not crossings)
var verts = new float[N * N * 3]; for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int k = (j * N + i) * 3; verts[k] = -Half + i * Post; verts[k + 1] = post[j * N + i]; verts[k + 2] = -Half + j * Post; }
var tris = new List<int>(); for (int j = 0; j < C; j++) for (int i = 0; i < C; i++) { if (Water(-Half + (i + 0.5) * Post, -Half + (j + 0.5) * Post)) continue; int v0 = j * N + i, v1 = v0 + 1, v3 = v0 + N, v2 = v3 + 1; tris.AddRange(new[] { v0, v2, v1, v0, v3, v2 }); }
var geom = new RcSampleInputGeomProvider(verts, tris.ToArray());
int tc = (int)(TileM / Cs), t0 = (int)Math.Floor(-Half / TileM), t1 = (int)Math.Floor((Half - 0.01) / TileM);
var nav = new DtNavMesh(); nav.Init(new DtNavMeshParams { orig = RcVec3f.Zero, tileWidth = TileM, tileHeight = TileM, maxTiles = 64, maxPolys = 1 << 14 }, 6);
for (int az = t0; az <= t1; az++) for (int ax = t0; ax <= t1; ax++)
{
    var cfg = new RcConfig(true, tc, tc, RcConfig.CalcBorder(0, Cs), RcPartition.MONOTONE, Cs, 0.2f, 46, 1.8f, 0, Cs * MathF.Tan(46 * MathF.PI / 180), Cs * Cs * 4, Cs * Cs * 20, 12 * Cs, 1.3f, 6, 6 * Cs, 1f, true, false, true, new RcAreaModification(RcAreaModification.RC_AREA_FLAGS_MASK), true);
    var r = new RcBuilder().BuildTile(geom, cfg, new RcVec3f(ax * TileM, -200, az * TileM), new RcVec3f((ax + 1) * TileM, 600, (az + 1) * TileM), 0, 0, new RcAtomicInteger(0), 1, false);
    var pm = r.Mesh; if (pm == null || pm.npolys == 0) continue; var fl = new int[pm.npolys]; Array.Fill(fl, 1);
    var cp = new DtNavMeshCreateParams { verts = pm.verts, vertCount = pm.nverts, polys = pm.polys, polyAreas = pm.areas, polyFlags = fl, polyCount = pm.npolys, nvp = pm.nvp, walkableHeight = 1.8f, walkableRadius = 0, walkableClimb = cfg.WalkableClimb * cfg.Ch, bmin = pm.bmin, bmax = pm.bmax, cs = cfg.Cs, ch = cfg.Ch, buildBvTree = true, tileX = ax, tileZ = az };
    if (r.MeshDetail is { } dm) { cp.detailMeshes = dm.meshes; cp.detailVerts = dm.verts; cp.detailVertsCount = dm.nverts; cp.detailTris = dm.tris; cp.detailTriCount = dm.ntris; }
    var data = DtNavMeshBuilder.CreateNavMeshData(cp); if (data != null) nav.AddTile(data, 0, 0, out _);
}
var q = new DtNavMeshQuery(nav); var f = new DtQueryDefaultFilter(0xffff, 0, Enumerable.Repeat(1f, 64).ToArray());
var rng = new Random(5091); int units = 0; double sumPolys = 0, sumLattice = 0, sumHidden = 0, sumReach = 0; int noCover = 0; long ms = 0;
for (int u = 0; u < 200; u++)
{
    float ux = (float)(rng.NextDouble() * 6000 - 3000), uy = (float)(rng.NextDouble() * 6000 - 3000);
    if (Water(ux, uy) || (ux > L.InsetMinX && ux < L.InsetMaxX && uy > L.InsetMinY && uy < L.InsetMaxY)) continue;
    var U = new RcVec3f(ux, L.Height(ux, uy), uy); q.FindNearestPoly(U, new RcVec3f(20, 100, 20), f, out long ur, out var up, out _); if (ur == 0) continue;
    units++; var sw = Stopwatch.StartNew();
    float R = float.Parse(Environment.GetEnvironmentVariable("R") ?? "150", System.Globalization.CultureInfo.InvariantCulture);
    // E1 — today: one point per polygon touching the disc
    var polys = new List<long>(); var coll = new Collector(polys); q.QueryPolygons(U, new RcVec3f(R, 100, R), f, coll); sumPolys += polys.Count;
    // E2 — the lattice, spacing min(R/3, 25 m), snapped onto the mesh, z from the ground
    float sp = MathF.Min(R / 3, 25); var cand = new List<System.Numerics.Vector3>();
    for (float dy = -R; dy <= R; dy += sp) for (float dx = -R; dx <= R; dx += sp) { if (dx * dx + dy * dy > R * R) continue; var p = new RcVec3f(ux + dx, L.Height(ux + dx, uy + dy), uy + dy); q.FindNearestPoly(p, new RcVec3f(sp / 2, 50, sp / 2), f, out long pr, out var pp, out _); if (pr != 0) cand.Add(new(pp.X, pp.Z, L.Height(pp.X, pp.Z))); }
    sumLattice += cand.Count;
    // E3 — reverse-slope cover from a threat 800 m off (a random bearing), eye 2 m; a candidate is cover when the line to a 1 m-high body there crosses the ground
    double bear = rng.NextDouble() * Math.PI * 2; float tx = ux + 800 * (float)Math.Cos(bear), ty = uy + 800 * (float)Math.Sin(bear);
    var T = new System.Numerics.Vector3(tx, ty, grid.Sample(tx, ty) + 2);
    int hidden = 0, reach = 0;
    foreach (var c in cand)
    {
        if (!grid.Crosses(T, new System.Numerics.Vector3(c.X, c.Y, grid.Sample(c.X, c.Y) + 1f))) continue; hidden++;
        var cp3 = new RcVec3f(c.X, c.Z, c.Y); q.FindNearestPoly(cp3, new RcVec3f(10, 50, 10), f, out long cr, out var cpp, out _);
        var path = new long[512]; q.FindPath(ur, cr, up, cpp, f, path.AsSpan(), out int n, path.Length); if (n > 0 && path[n - 1] == cr) reach++;
    }
    sumHidden += hidden; sumReach += reach; if (reach == 0) noCover++; ms += sw.ElapsedMilliseconds;
}
Console.WriteLine($"{units} units on the outer, R = {Environment.GetEnvironmentVariable("R") ?? "150"} m, a threat 800 m off at a random bearing:");
Console.WriteLine($"  E1 today's sampler (one point per polygon): {sumPolys / units:F1} points per query");
Console.WriteLine($"  E2 lattice snapped to the outer mesh: {sumLattice / units:F1} candidates per query");
Console.WriteLine($"  E3 reverse-slope cover: {sumHidden / units:F1} hidden from the threat, {sumReach / units:F1} of them reachable; {noCover}/{units} units find NO cover within R");
Console.WriteLine($"  E4 {(double)ms / units:F1} ms per unit query (lattice + sight + a path per hidden candidate)");

sealed class Collector : IDtPolyQuery
{
    private readonly List<long> _l; public Collector(List<long> l) => _l = l;
    public void Process(DtMeshTile tile, ReadOnlySpan<int> poly, ReadOnlySpan<long> refs, int count) { for (int i = 0; i < count; i++) _l.Add(refs[i]); }
}
