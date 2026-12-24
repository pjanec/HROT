// ⭐ zones spike Z7 — D9 ⓪: today's fixed 300² grid stretched over 40 km (133 m cells) vs the GROWN grid capped at 2048² (≈ 20 m) vs a 5 m reference,
// on a crowded inset (3 000 bodies in 1 km²) + 500 scattered over 40 km. Per frame: Clear + refill. Queries: 2 000 bullet segments (300 m),
// 2 000 neighbour queries (50 m), 200 hearing queries (2 km). Measured: time and candidates.
using System.Diagnostics;
using System.Numerics;
using CarKinem.Spatial;
using Fdp.Core;
using Fdp.Core.Collections;

const float World = 40000; const int Crowd = 3000, Scattered = 500;
var rng = new Random(5091);
var pos = new Vector2[Crowd + Scattered];
for (int i = 0; i < Crowd; i++) pos[i] = new Vector2(20000 + (float)rng.NextDouble() * 1000, 20000 + (float)rng.NextDouble() * 1000);
for (int i = Crowd; i < pos.Length; i++) pos[i] = new Vector2((float)rng.NextDouble() * World, (float)rng.NextDouble() * World);
var segs = new (Vector2 A, Vector2 B)[2000]; for (int i = 0; i < segs.Length; i++) { var a = pos[rng.Next(Crowd)]; double t = rng.NextDouble() * Math.PI * 2; segs[i] = (a, a + 300 * new Vector2((float)Math.Cos(t), (float)Math.Sin(t))); }
var near = new Vector2[2000]; for (int i = 0; i < near.Length; i++) near[i] = pos[rng.Next(Crowd)];
var outBuf = new (Entity entity, Vector2 pos)[8192];

foreach (var (name, side, cell, ox, oy) in new[] { ("today: 300² stretched over 40 km", 300, World / 300, 0f, 0f), ("grown: 2048² capped over 40 km", 2048, World / 2048, 0f, 0f), ("reference: 5 m cells (a 10 km world)", 2000, 5f, 15000f, 15000f) })
{
    var g = SpatialHashGrid.Create(side, side, cell, 4096, Allocator.Persistent, ox, oy);
    long Frame() { var sw = Stopwatch.StartNew(); g.Clear(); for (int i = 0; i < pos.Length; i++) g.Add(new Entity(i + 1, 1), pos[i]); return sw.ElapsedTicks; }
    for (int w = 0; w < 5; w++) Frame();
    long fr = 0; for (int k = 0; k < 50; k++) fr += Frame();
    // ⭐ the "touched-cell clear" premise: the refill alone vs the whole frame
    var swa = Stopwatch.StartNew(); for (int k = 0; k < 50; k++) for (int i = 0; i < pos.Length; i++) { } ; swa.Stop();
    var swc = Stopwatch.StartNew(); for (int k = 0; k < 50; k++) g.Clear(); swc.Stop();
    Frame();   // refill — the clear-timing loop above left the grid empty
    long cand = 0; var s1 = Stopwatch.StartNew(); bool ov = false; foreach (var (a, b) in segs) { cand += g.QuerySegment(a, b, 0.5f, outBuf, out bool o); ov |= o; } s1.Stop();
    long ncand = 0; var s2 = Stopwatch.StartNew(); foreach (var p in near) ncand += g.QueryNeighbors(p, 50f, outBuf); s2.Stop();
    long hcand = 0; var s3 = Stopwatch.StartNew(); for (int i = 0; i < 200; i++) hcand += g.QueryNeighbors(near[i], 2000f, outBuf); s3.Stop();
    double ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
    Console.WriteLine($"{name}: cell {cell:F1} m, {(long)side * side / 1e6:F2} M cells ({(long)side * side * 4 / 1048576.0:F1} MB heads)");
    Console.WriteLine($"   frame (Clear + 3 500 Add): {ms(fr) / 50:F3} ms, of which Clear {swc.Elapsed.TotalMilliseconds / 50:F3} ms");
    Console.WriteLine($"   bullet QuerySegment 300 m: {s1.Elapsed.TotalMilliseconds * 1000 / segs.Length:F2} µs each, {cand / (double)segs.Length:F1} candidates{(ov ? " (OVERFLOW seen)" : "")}");
    Console.WriteLine($"   neighbours 50 m: {s2.Elapsed.TotalMilliseconds * 1000 / near.Length:F2} µs each, {ncand / (double)near.Length:F1} candidates");
    Console.WriteLine($"   hearing 2 km: {s3.Elapsed.TotalMilliseconds * 1000 / 200:F1} µs each, {hcand / 200.0:F0} candidates");
    g.Dispose();
}
