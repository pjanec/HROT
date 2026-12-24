// ⭐ zones spike Z4 — §15.1's composed ground and sight trace on sparse-land-mini's village inset + a 20 m outer with the ring BAKED in (§12).
// (C1) the composed ground is continuous across the inset edge and the ring; (C2) the composed trace (ray split at the inset edge, each piece on its grid,
// the joint rule at piece boundaries) agrees with a brute-force march; (C3) the naive per-grid trace misses; (C4) cost, 0 B.
using System.Diagnostics;
using System.Numerics;
using Fdp.Toolkit.Terrain;
using L = Hrot.Tools.TerrainSynth.SparseLandMiniSynth;

const float Half = 4000, OuterCell = 20, RingM = 100, SeamM = OuterCell;
float ix0 = (float)L.InsetMinX, iy0 = (float)L.InsetMinY, ix1 = (float)L.InsetMaxX, iy1 = (float)L.InsetMaxY;
// the inset: 1 m posts, exact
int fc = (int)(ix1 - ix0) + 1, fr = (int)(iy1 - iy0) + 1; var fz = new float[fc * fr];
bool embank = Environment.GetEnvironmentVariable("EMBANK") == "1";   // ⭐ a 3 m embankment along the inset's west edge — FINE detail the outer's 20 m posts do not carry
Parallel.For(0, fr, r => { for (int c = 0; c < fc; c++) fz[r * fc + c] = L.Height(ix0 + c, iy0 + r) + (embank && c < 10 ? 3f : 0f); });
Console.WriteLine(embank ? "== WITH a 3 m embankment along the inset's west edge (fine grid only)" : "== plain terrain");
var fine = new TerrainHeightGrid(new Vector2(ix0, iy0), 1f, fc, fr, fz);
// the outer: 20 m posts — under the inset point samples of the fine grid, in the ring lerp(fine source, box-mean source, t), beyond the box mean (§12)
float Dist(float x, float y) { float dx = MathF.Max(0, MathF.Max(ix0 - x, x - ix1)), dy = MathF.Max(0, MathF.Max(iy0 - y, y - iy1)); return MathF.Sqrt(dx * dx + dy * dy); }
int oc = (int)(2 * Half / OuterCell) + 1; var oz = new float[oc * oc];
Parallel.For(0, oc, r => { for (int c = 0; c < oc; c++) { float x = -Half + c * OuterCell, y = -Half + r * OuterCell;
    double s = 0; int n = 0; for (double dy = -10; dy <= 10; dy += 2) for (double dx = -10; dx <= 10; dx += 2) { s += L.Height(x + dx, y + dy); n++; } float box = (float)(s / n);
    float d = Dist(x, y); float exact = L.Height(x, y);
    oz[r * oc + c] = d == 0 ? exact : d < RingM ? exact + (box - exact) * (d / RingM) : box; } });
var outer = new TerrainHeightGrid(new Vector2(-Half, -Half), OuterCell, oc, oc, oz);
bool InInset(float x, float y) => x >= ix0 && x <= ix1 && y >= iy0 && y <= iy1;
float Ground(float x, float y)   // §2.1: the inset inside; one SEAM cell lerps the inset (clamped) into the outer; the outer beyond
{
    if (InInset(x, y)) return fine.Sample(x, y);
    float d = Dist(x, y);
    if (d < SeamM) { float t = d / SeamM; return fine.Sample(Math.Clamp(x, ix0, ix1), Math.Clamp(y, iy0, iy1)) * (1 - t) + outer.Sample(x, y) * t; }
    return outer.Sample(x, y);
}

// C1 — continuity along 2 000 lines crossing the inset edge, sampled every 0.1 m
var rng = new Random(5091); float maxStep = 0, maxStepRing = 0;
for (int k = 0; k < 2000; k++)
{
    float y = iy0 + (float)rng.NextDouble() * (iy1 - iy0); float prev = Ground(ix0 - 150, y);
    for (float x = ix0 - 150 + 0.1f; x <= ix0 + 30; x += 0.1f) { float g = Ground(x, y); float st = MathF.Abs(g - prev); if (x > ix0 - 2 && x < ix0 + 2) maxStep = MathF.Max(maxStep, st); else maxStepRing = MathF.Max(maxStepRing, st); prev = g; }
}
Console.WriteLine($"C1 continuity: max height step per 0.1 m — at the inset edge {maxStep:F3} m, elsewhere on the line (seam + ring + outer) {maxStepRing:F3} m");

// the composed trace (§15.1, prototype): split the XY shadow at the inset rect; each piece on its grid; the joint rule at the boundaries
bool Under(Vector3 p) => p.Z < Ground(p.X, p.Y) - TerrainHeightGrid.EndTolerance;
bool PieceCrosses(TerrainHeightGrid g, Vector3 a, Vector3 b) => !Under(a) && !Under(b) && g.Crosses(a, b);
bool SeamCrosses(Vector3 a, Vector3 b) { float len = Vector2.Distance(new(a.X, a.Y), new(b.X, b.Y)); int n = Math.Max(1, (int)MathF.Ceiling(len)); for (int i = 1; i < n; i++) if (Under(Vector3.Lerp(a, b, i / (float)n))) return true; return false; }
float[] TsBuf = new float[16];
bool Composed(Vector3 a, Vector3 b)
{
    if (Under(a) || Under(b)) return false;   // a malformed ray, as today
    var ts = TsBuf; int nt = 0; ts[nt++] = 0; ts[nt++] = 1;   // a reused buffer (the production form is a stackalloc span in a non-capturing loop)
    // the parameters where the XY shadow crosses the inset rect and the seam band's outer edge
    void Edges(float x0, float y0, float x1, float y1) { float dx = b.X - a.X, dy = b.Y - a.Y;
        foreach (var (v, lo, hi, isX) in new[] { (x0, y0, y1, true), (x1, y0, y1, true), (y0, x0, x1, false), (y1, x0, x1, false) })
        { float den = isX ? dx : dy; if (MathF.Abs(den) < 1e-6f) continue; float t = (v - (isX ? a.X : a.Y)) / den; if (t <= 0 || t >= 1) continue; float o = isX ? a.Y + t * dy : a.X + t * dx; if (o >= lo && o <= hi && nt < ts.Length) ts[nt++] = t; } }
    Edges(ix0, iy0, ix1, iy1); Edges(ix0 - SeamM, iy0 - SeamM, ix1 + SeamM, iy1 + SeamM);
    Array.Sort(ts, 0, nt);
    for (int i = 0; i + 1 < nt; i++)
    {
        Vector3 p = Vector3.Lerp(a, b, ts[i]), q = Vector3.Lerp(a, b, ts[i + 1]);
        if (i > 0 && Under(p)) return true;   // the joint rule
        var mid = Vector3.Lerp(p, q, 0.5f);
        bool hit = InInset(mid.X, mid.Y) ? PieceCrosses(fine, p, q) : Dist(mid.X, mid.Y) < SeamM ? SeamCrosses(p, q) : PieceCrosses(outer, p, q);
        if (hit) return true;
    }
    return false;
}
bool Naive(Vector3 a, Vector3 b) => fine.Crosses(a, b) || outer.Crosses(a, b);   // "walk each grid with today's Crosses"
bool Brute(Vector3 a, Vector3 b) { if (Under(a) || Under(b)) return false; float len = Vector3.Distance(a, b); int n = Math.Max(2, (int)MathF.Ceiling(len / 0.25f)); for (int i = 1; i < n; i++) if (Under(Vector3.Lerp(a, b, i / (float)n))) return true; return false; }

// C2 / C3 — 20 000 rays from eyes 2 m up, 50 m – 3 km, most crossing the inset edge
int agreeC = 0, agreeN = 0, blocked = 0, total = 0; int cBlockMiss = 0, cFalseBlock = 0, nMiss = 0, nFalse = 0;
var rays = new List<(Vector3, Vector3)>();
for (int k = 0; k < 20000; k++)
{
    float ax = ix0 - 400 + (float)rng.NextDouble() * 1800, ay = iy0 - 400 + (float)rng.NextDouble() * 1800;
    float ang = (float)(rng.NextDouble() * Math.PI * 2), len = 50 + (float)rng.NextDouble() * 2950;
    float bx = ax + len * MathF.Cos(ang), by = ay + len * MathF.Sin(ang);
    var A = new Vector3(ax, ay, Ground(ax, ay) + 2); var B = new Vector3(bx, by, Ground(bx, by) + 2); rays.Add((A, B));
}
foreach (var (A, B) in rays)
{
    bool br = Brute(A, B), co = Composed(A, B), na = Naive(A, B); total++; if (br) blocked++;
    if (co == br) agreeC++; else if (br) cBlockMiss++; else cFalseBlock++;
    if (na == br) agreeN++; else if (br) nMiss++; else nFalse++;
}
Console.WriteLine($"C2 composed trace vs brute force: {agreeC}/{total} agree ({100.0 * agreeC / total:F2} %), {blocked} blocked; misses {cBlockMiss}, false blocks {cFalseBlock}");
Console.WriteLine($"C3 naive per-grid trace vs brute force: {agreeN}/{total} agree ({100.0 * agreeN / total:F2} %); misses {nMiss}, false blocks {nFalse}");

// C4 — cost and allocation of the composed trace
for (int w = 0; w < 2; w++) foreach (var (A, B) in rays) Composed(A, B);
long a0 = GC.GetAllocatedBytesForCurrentThread(); var sw = Stopwatch.StartNew(); foreach (var (A, B) in rays) Composed(A, B); sw.Stop(); long a1 = GC.GetAllocatedBytesForCurrentThread();
var sw2 = Stopwatch.StartNew(); foreach (var (A, B) in rays) outer.Crosses(A, B); sw2.Stop();
Console.WriteLine($"C4 composed: {sw.Elapsed.TotalMilliseconds * 1000 / rays.Count:F1} µs per ray (one grid alone: {sw2.Elapsed.TotalMilliseconds * 1000 / rays.Count:F1} µs), {(a1 - a0) / rays.Count} B per ray");

// C5 — what the disagreements are: the brute-force CLEARANCE (min of line z − ground) of each disagreeing ray, and composed vs naive directly
float Clearance(Vector3 a, Vector3 b) { float len = Vector3.Distance(a, b); int n = Math.Max(2, (int)MathF.Ceiling(len / 0.25f)); float m = float.MaxValue; for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); m = MathF.Min(m, p.Z - Ground(p.X, p.Y)); } return m; }
int diffCN = 0, cnInsetCross = 0; var clear = new List<float>(); int disInset = 0;
foreach (var (A, B) in rays)
{
    bool co = Composed(A, B), na = Naive(A, B), br = Brute(A, B);
    bool crossesEdge = InInset(A.X, A.Y) != InInset(B.X, B.Y);
    if (co != na) { diffCN++; if (crossesEdge) cnInsetCross++; }
    if (co != br) { clear.Add(Clearance(A, B)); if (crossesEdge || InInset(A.X, A.Y) || InInset(B.X, B.Y)) disInset++; }
}
clear.Sort(); float Q(double q) => clear.Count == 0 ? 0 : clear[(int)Math.Min(clear.Count - 1, q * clear.Count)];
Console.WriteLine($"C5 composed ≠ naive on {diffCN} rays ({cnInsetCross} of them cross the inset edge); composed ≠ brute on {clear.Count} rays ({disInset} touch the inset): their brute clearance p50 {Q(0.5):F3} m, p95 {Q(0.95):F3} m, max |.| {(clear.Count == 0 ? 0 : clear.Max(c => MathF.Abs(c))):F3} m");
int edgeRays = 0, edgeAgreeC = 0, edgeAgreeN = 0;
for (int k = 0; k < 20000; k++)   // C6 — rays that ENTER a hill exactly at the inset edge: start outside, end inside, aimed low at the edge
{
    float y = iy0 + 50 + (float)rng.NextDouble() * (iy1 - iy0 - 100); float x0 = ix0 - 50 - (float)rng.NextDouble() * 400, x1 = ix0 + 20 + (float)rng.NextDouble() * 400;
    var A = new Vector3(x0, y, Ground(x0, y) + 2); var B = new Vector3(x1, y + (float)(rng.NextDouble() - 0.5) * 100, 0); B.Z = Ground(B.X, B.Y) + 2;
    edgeRays++; bool br = Brute(A, B); if (Composed(A, B) == br) edgeAgreeC++; if (Naive(A, B) == br) edgeAgreeN++;
}
Console.WriteLine($"C6 rays crossing the inset edge: composed agrees {edgeAgreeC}/{edgeRays}, naive {edgeAgreeN}/{edgeRays}");

// C7 — one deep miss, dissected
foreach (var (A, B) in rays)
{
    if (!Brute(A, B) || Composed(A, B)) continue;
    float c = Clearance(A, B); if (c > -5) continue;
    float len = Vector2.Distance(new(A.X, A.Y), new(B.X, B.Y)); bool touches = InInset(A.X, A.Y) || InInset(B.X, B.Y);
    // where is it under, and what does the OUTER grid alone say along it?
    int n = (int)MathF.Ceiling(len / 0.25f); float worst = float.MaxValue; Vector3 at = default;
    for (int i = 1; i < n; i++) { var p = Vector3.Lerp(A, B, i / (float)n); float d = p.Z - Ground(p.X, p.Y); if (d < worst) { worst = d; at = p; } }
    float sOuter = outer.Sample(at.X, at.Y);
    bool ocx = outer.Crosses(A, B, out float t, out float crest);
    Console.WriteLine($"C7 miss: A ({A.X:F0},{A.Y:F0},{A.Z:F1}) B ({B.X:F0},{B.Y:F0},{B.Z:F1}) len {len:F0} m, touches inset {touches}; deepest at ({at.X:F0},{at.Y:F0}) line z {at.Z:F1} ground {Ground(at.X, at.Y):F1} outer.Sample {sOuter:F1}; outer.Crosses {ocx} t {t:F3} crest {crest:F1}; A under {Under(A)} B under {Under(B)}; in seam {Dist(at.X, at.Y) < SeamM && !InInset(at.X, at.Y)} inside {InInset(at.X, at.Y)}");
    break;
}

// C8 — the same comparison over rays wholly ON the outer grid (the beyond is untraced by design, §15.1)
bool OnMap(Vector3 p) => MathF.Abs(p.X) <= Half && MathF.Abs(p.Y) <= Half;
int on = 0, agreeOn = 0, missOn = 0, falseOn = 0, blockedOn = 0;
foreach (var (A, B) in rays) { if (!OnMap(A) || !OnMap(B)) continue; on++; bool br = Brute(A, B), co = Composed(A, B); if (br) blockedOn++; if (br == co) agreeOn++; else if (br) missOn++; else falseOn++; }
var cl = new List<float>(); foreach (var (A, B) in rays) if (OnMap(A) && OnMap(B) && Brute(A, B) != Composed(A, B)) cl.Add(Clearance(A, B));
Console.WriteLine($"C8 on-map rays: composed agrees {agreeOn}/{on} ({100.0 * agreeOn / Math.Max(1, on):F3} %), {blockedOn} blocked; misses {missOn}, false blocks {falseOn}; their clearance max |.| {(cl.Count == 0 ? 0 : cl.Max(c => MathF.Abs(c))):F3} m");

// C9 — the edge rays again (same seed stream continues ⇒ fresh rays), split: misses / false blocks and their clearance, composed and naive
int c9 = 0, cm = 0, cf = 0, nm = 0, nf = 0; float cMax = 0, nMax = 0;
for (int k = 0; k < 20000; k++)
{
    float y = iy0 + 50 + (float)rng.NextDouble() * (iy1 - iy0 - 100); float x0 = ix0 - 50 - (float)rng.NextDouble() * 400, x1 = ix0 + 20 + (float)rng.NextDouble() * 400;
    var A = new Vector3(x0, y, Ground(x0, y) + 2); var B = new Vector3(x1, y + (float)(rng.NextDouble() - 0.5) * 100, 0); B.Z = Ground(B.X, B.Y) + 2;
    bool br = Brute(A, B), co = Composed(A, B), na = Naive(A, B); c9++;
    if (co != br) { float c = MathF.Abs(Clearance(A, B)); cMax = MathF.Max(cMax, c); if (br) cm++; else cf++; }
    if (na != br) { float c = MathF.Abs(Clearance(A, B)); nMax = MathF.Max(nMax, c); if (br) nm++; else nf++; }
}
Console.WriteLine($"C9 {c9} edge rays — composed: misses {cm}, false blocks {cf}, worst |clearance| {cMax:F3} m · naive: misses {nm}, false blocks {nf}, worst |clearance| {nMax:F3} m");
