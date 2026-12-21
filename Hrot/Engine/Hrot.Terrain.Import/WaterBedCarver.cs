using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>A water body as the importer writes it: its ring (terrain-local), its kind, the still level it took and an authored depth / slope (NaN ⇒ the kind's default).</summary>
internal sealed record WorldWater(IReadOnlyList<(double X, double Y)> Ring, string? Kind, float Level, float Depth, float Slope);

/// <summary>
/// ⭐⭐ <c>CE-13092</c> (NV-6, 📄 docs/designs/naval/DESIGN_Water_And_Boats.md §3a) — the BED is carved into the ground heights at import (user,
/// <c>2026-12-20</c>: <i>"go ahead with both leans"</i>): per water polygon the still level is taken ONCE on the final dry ground (an authored level — the
/// sea's — else the lowest bank − <see cref="TerrainWater.BelowBank"/>, the CE-11074 rule), then every post inside is lowered to
/// <c>level − WaterBed.DepthAt(distance to the shore)</c>. ⭐ After this the bed IS the ground, so every reader sees one bed. A road post (a ford —
/// <paramref name="roadLock"/>) is kept. The distance to the shore is a two-pass chamfer over the polygon's box (no per-post ring search).
/// </summary>
internal static class WaterBedCarver
{
    public static List<WorldWater> Carve(float[] posts, int cols, int rows, IReadOnlyList<WorldWater> water, bool[]? roadLock, ImportReport rep)
    {
        var ground = new TerrainHeightGrid(Vector2.Zero, 1f, cols, rows, posts);   // the final dry ground (it reads the array the carve then lowers)
        var levels = new List<WorldWater>(water.Count);
        foreach (var body in water) levels.Add(body with { Level = LevelOf(body, ground) });   // ALL levels first: a carve never moves another body's bank
        for (int b = 0; b < levels.Count; b++)
        {
            var body = levels[b];
            if (body.Ring.Count < 3 || !float.IsFinite(body.Level)) continue;
            rep.WaterPostsCarved += CarveOne(posts, cols, rows, body, roadLock, b, levels.Count);
        }
        rep.WaterBodies = levels.Count;
        return levels;
    }

    /// <summary>The still level: an authored one, else the sea at 0 m, else the lowest bank (the ring's vertices on the ground) − 0.15 m.</summary>
    internal static float LevelOf(WorldWater body, TerrainHeightGrid ground)
    {
        if (float.IsFinite(body.Level)) return body.Level;
        if (body.Kind == WaterBed.Sea) return 0f;
        if (body.Ring.Count < 3) return float.NaN;
        float level = float.MaxValue;
        foreach (var (x, y) in body.Ring) level = MathF.Min(level, ground.Sample((float)x, (float)y));
        return level - TerrainWater.BelowBank;
    }

    private static int CarveOne(float[] posts, int cols, int rows, WorldWater body, bool[]? roadLock, int index, int count)
    {
        var ring = body.Ring;
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        foreach (var (x, y) in ring) { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
        // the box one post wider, so the shore (the first post outside) is inside it
        int c0 = Math.Max(0, (int)Math.Floor(minX) - 1), c1 = Math.Min(cols - 1, (int)Math.Ceiling(maxX) + 1);
        int r0 = Math.Max(0, (int)Math.Floor(minY) - 1), r1 = Math.Min(rows - 1, (int)Math.Ceiling(maxY) + 1);
        if (c0 > c1 || r0 > r1) return 0;
        int w = c1 - c0 + 1, h = r1 - r0 + 1;
        var dist = new float[(long)w * h];

        // ① the mask by scanline: per row, the ring's crossings, filled between pairs (even-odd) — 0 outside, +∞ inside
        var xs = new List<double>(16);
        for (int r = r0; r <= r1; r++)
        {
            xs.Clear();
            double py = r;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                var (xi, yi) = ring[i]; var (xj, yj) = ring[j];
                if ((yi > py) != (yj > py)) xs.Add(xi + (py - yi) * (xj - xi) / (yj - yi));
            }
            xs.Sort();
            long row = (long)(r - r0) * w;
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                int a = Math.Max(c0, (int)Math.Ceiling(xs[k])), z = Math.Min(c1, (int)Math.Floor(xs[k + 1]));
                for (int c = a; c <= z; c++) dist[row + (c - c0)] = float.PositiveInfinity;
            }
        }

        // ② the distance to the shore: a two-pass chamfer (1, √2) — forward, then backward
        const float D1 = 1f, D2 = 1.41421356f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                long i = (long)y * w + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x > 0) d = MathF.Min(d, dist[i - 1] + D1);
                if (y > 0)
                {
                    d = MathF.Min(d, dist[i - w] + D1);
                    if (x > 0) d = MathF.Min(d, dist[i - w - 1] + D2);
                    if (x + 1 < w) d = MathF.Min(d, dist[i - w + 1] + D2);
                }
                dist[i] = d;
            }
        int carved = 0;
        for (int y = h - 1; y >= 0; y--)
        {
            // ⭐ CE-5066 — a long carve keeps a load's count moving (a first-use import runs inside the load)
            Fdp.Core.LoadProgress.ReportDetail("import water bed", (long)index * 1000 + (h - 1 - y) * 1000L / h, (long)count * 1000);
            for (int x = w - 1; x >= 0; x--)
            {
                long i = (long)y * w + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x + 1 < w) d = MathF.Min(d, dist[i + 1] + D1);
                if (y + 1 < h)
                {
                    d = MathF.Min(d, dist[i + w] + D1);
                    if (x + 1 < w) d = MathF.Min(d, dist[i + w + 1] + D2);
                    if (x > 0) d = MathF.Min(d, dist[i + w - 1] + D2);
                }
                dist[i] = d;
                // ③ the bed: level − depth(d); a road post (a ford) is kept; never raised
                long post = (long)(r0 + y) * cols + (c0 + x);
                if (roadLock != null && roadLock[post]) continue;
                float bed = body.Level - WaterBed.DepthAt(body.Kind, body.Depth, body.Slope, d);
                if (bed < posts[post]) { posts[post] = bed; carved++; }
            }
        }
        return carved;
    }
}
