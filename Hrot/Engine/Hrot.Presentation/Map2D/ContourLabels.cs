using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace Hrot.UI.Common.Map2D;

/// <summary>One elevation label: where it sits (ON the contour line), its angle along the line (degrees, world frame, y up; text upright: within (−90, 90]), the level and its text.</summary>
public readonly record struct ContourLabel(Vector2 Position, float AngleDeg, int Level, string Text);

/// <summary>
/// ⭐ CE-6515 S-3 (docs/DESIGN_Map2D_Relief_Background.md RB-5) — the contour labels, traced ON THE CPU once per grid instance: marching squares over <see cref="ReliefBicubic"/> (the shader's own
/// surface) for the INDEX levels of each tier (250 / 100 / 50 m), segments chained into polylines, a few anchors along each line (their spacing the tier's, in screen pixels at the zoom the tier is
/// seen at, converted to metres), each anchor refined onto the exact contour, its angle along the line, its text the level in metres in the INVARIANT culture (never a decimal comma).
/// Pure — no GL, no frame: built on a worker, drawn from the cache.
/// </summary>
public static class ContourLabels
{
    /// <summary>The zoom (px per metre) a tier is mainly seen at, and the spacing of its labels in screen pixels there: far 0.15 → 1.5 km, mid 0.45 → 600 m, near 1.6 → 160 m between a line's labels
    /// (a 1.5 × 1 km window then shows a few per line, as the mockup's middle panel).</summary>
    public static readonly float[] TierZoom = { 0.15f, 0.45f, 1.6f };
    public const float SpacingPx = 270f;
    /// <summary>A line shorter than this fraction of the spacing gets no label (a ring of a few posts).</summary>
    public const float MinLengthFraction = 0.3f;

    /// <summary>The index interval (m) of a tier: <c>interval × <see cref="ReliefStyle.IndexEvery"/></c> — 250, 100, 50.</summary>
    public static float IndexInterval(int tier) => ReliefStyle.IntervalOfTier(tier) * ReliefStyle.IndexEvery;

    /// <summary>The labels of all three tiers (index 0 far, 1 middle, 2 near).</summary>
    public static ContourLabel[][] TraceTiers(ReliefSource s)
    {
        var all = new ContourLabel[3][];
        if (s.IsFlat) { for (int t = 0; t < 3; t++) all[t] = Array.Empty<ContourLabel>(); return all; }
        var grid = Sample(s, out int nx, out int ny, out float x0, out float y0, out float step);
        for (int t = 0; t < 3; t++) all[t] = Trace(s, grid, nx, ny, x0, y0, step, IndexInterval(t), SpacingPx / TierZoom[t]);
        return all;
    }

    /// <summary>One tier's labels (a rail's entry).</summary>
    public static ContourLabel[] Trace(ReliefSource s, int tier)
    {
        if (s.IsFlat) return Array.Empty<ContourLabel>();
        var grid = Sample(s, out int nx, out int ny, out float x0, out float y0, out float step);
        return Trace(s, grid, nx, ny, x0, y0, step, IndexInterval(tier), SpacingPx / TierZoom[tier]);
    }

    private static float[] Sample(ReliefSource s, out int nx, out int ny, out float x0, out float y0, out float step)
    {
        float w = (s.Cols - 1) * s.CellSize, h = (s.Rows - 1) * s.CellSize;
        step = MathF.Max(s.CellSize * 0.5f, MathF.Max(w, h) / 1200f);   // never finer than half a post; a huge terrain bounded to ~1 200 samples a side
        x0 = s.Origin.X; y0 = s.Origin.Y;
        nx = Math.Max(1, (int)MathF.Ceiling(w / step)); ny = Math.Max(1, (int)MathF.Ceiling(h / step));
        var z = new float[(nx + 1) * (ny + 1)];
        for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++) z[j * (nx + 1) + i] = ReliefBicubic.Z(s, x0 + i * step, y0 + j * step);
        return z;
    }

    private static ContourLabel[] Trace(ReliefSource s, float[] z, int nx, int ny, float x0, float y0, float step, float interval, float spacing)
    {
        var result = new List<ContourLabel>();
        int stride = nx + 1;
        int k0 = (int)MathF.Ceiling(s.MinZ / interval), k1 = (int)MathF.Floor(s.MaxZ / interval);
        var segA = new List<int>(); var segB = new List<int>();
        var first = new Dictionary<int, int>(); var second = new Dictionary<int, int>();
        for (int k = k0; k <= k1; k++)
        {
            float lev = k * interval;
            segA.Clear(); segB.Clear(); first.Clear(); second.Clear();
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    float z00 = z[j * stride + i], z10 = z[j * stride + i + 1], z11 = z[(j + 1) * stride + i + 1], z01 = z[(j + 1) * stride + i];
                    int m = (z00 > lev ? 1 : 0) | (z10 > lev ? 2 : 0) | (z11 > lev ? 4 : 0) | (z01 > lev ? 8 : 0);
                    if (m == 0 || m == 15) continue;
                    // cell edges: bottom (h, i, j), right (v, i+1, j), top (h, i, j+1), left (v, i, j) — an id each: 2 × (row × stride + col) + (vertical ? 1 : 0)
                    int B = 2 * (j * stride + i), R = 2 * (j * stride + i + 1) + 1, T = 2 * ((j + 1) * stride + i), L = 2 * (j * stride + i) + 1;
                    switch (m)
                    {
                        case 1: case 14: Add(L, B); break;
                        case 2: case 13: Add(B, R); break;
                        case 3: case 12: Add(L, R); break;
                        case 4: case 11: Add(R, T); break;
                        case 6: case 9: Add(B, T); break;
                        case 7: case 8: Add(L, T); break;
                        case 5: case 10:
                        {
                            float c = (z00 + z10 + z11 + z01) * 0.25f;
                            if ((c > lev) == (m == 5)) { Add(L, T); Add(B, R); } else { Add(L, B); Add(R, T); }
                            break;
                        }
                    }
                }
            var used = new bool[segA.Count];
            for (int n0 = 0; n0 < segA.Count; n0++)
            {
                if (used[n0]) continue;
                used[n0] = true;
                var chain = new LinkedList<Vector2>();
                chain.AddLast(EdgePoint(segA[n0])); chain.AddLast(EdgePoint(segB[n0]));
                int headEdge = segB[n0], tailEdge = segA[n0];
                Grow(ref headEdge, true); Grow(ref tailEdge, false);
                Place(chain, lev);

                void Grow(ref int edge, bool atEnd)
                {
                    while (true)
                    {
                        int next = Other(edge, used);
                        if (next < 0) return;
                        used[next] = true;
                        int far = segA[next] == edge ? segB[next] : segA[next];
                        if (atEnd) chain.AddLast(EdgePoint(far)); else chain.AddFirst(EdgePoint(far));
                        edge = far;
                    }
                }
            }

            void Add(int a, int b)
            {
                int n = segA.Count; segA.Add(a); segB.Add(b);
                Link(a, n); Link(b, n);
            }
            void Link(int e, int n) { if (!first.ContainsKey(e)) first[e] = n; else second[e] = n; }
            int Other(int e, bool[] u)
            {
                if (first.TryGetValue(e, out int a) && !u[a]) return a;
                if (second.TryGetValue(e, out int b) && !u[b]) return b;
                return -1;
            }
            Vector2 EdgePoint(int id)
            {
                int vertical = id & 1, cell = id >> 1, j = cell / stride, i = cell % stride;
                float za = z[cell], zb = vertical == 1 ? z[(j + 1) * stride + i] : z[j * stride + i + 1];
                float f = (lev - za) / (zb - za);
                return vertical == 1 ? new Vector2(x0 + i * step, y0 + (j + f) * step) : new Vector2(x0 + (i + f) * step, y0 + j * step);
            }
            void Place(LinkedList<Vector2> chain, float level)
            {
                var pts = new Vector2[chain.Count]; chain.CopyTo(pts, 0);
                float[] cum = new float[pts.Length];
                for (int q = 1; q < pts.Length; q++) cum[q] = cum[q - 1] + Vector2.Distance(pts[q - 1], pts[q]);
                float total = cum[^1];
                if (total < spacing * MinLengthFraction) return;
                int count = Math.Max(1, (int)MathF.Floor(total / spacing + 0.5f));
                for (int a = 0; a < count; a++)
                {
                    float target = total * (a + 0.5f) / count;
                    int q = Array.BinarySearch(cum, target); if (q < 0) q = ~q; q = Math.Clamp(q, 1, pts.Length - 1);
                    float f = (target - cum[q - 1]) / MathF.Max(cum[q] - cum[q - 1], 1e-6f);
                    var p = Vector2.Lerp(pts[q - 1], pts[q], f);
                    p = Refine(s, p, level);
                    // the tangent over a span either side of the anchor (a short chord would follow the sampling's kinks)
                    float span = MathF.Min(spacing * 0.08f, total * 0.25f);
                    var d = PointAt(pts, cum, MathF.Min(total, target + span)) - PointAt(pts, cum, MathF.Max(0f, target - span));
                    float ang = MathF.Atan2(d.Y, d.X) * 180f / MathF.PI;
                    if (ang > 90f) ang -= 180f; else if (ang <= -90f) ang += 180f;   // upright
                    int lv = (int)MathF.Round(level);
                    result.Add(new ContourLabel(p, ang, lv, lv.ToString(CultureInfo.InvariantCulture)));
                }
            }
        }
        return result.ToArray();
    }

    private static Vector2 PointAt(Vector2[] pts, float[] cum, float s)
    {
        int q = Array.BinarySearch(cum, s); if (q < 0) q = ~q; q = Math.Clamp(q, 1, pts.Length - 1);
        float f = (s - cum[q - 1]) / MathF.Max(cum[q] - cum[q - 1], 1e-6f);
        return Vector2.Lerp(pts[q - 1], pts[q], Math.Clamp(f, 0f, 1f));
    }

    /// <summary>Slides a point onto the exact contour (Newton along the gradient): the polyline is sampled at half a post, the anchor must sit on the line the shader draws.</summary>
    public static Vector2 Refine(ReliefSource s, Vector2 p, float level)
    {
        for (int it = 0; it < 4; it++)
        {
            ReliefBicubic.Eval(s, p.X, p.Y, out float z, out float gx, out float gy);
            float g2 = gx * gx + gy * gy;
            if (g2 < 1e-12f) break;
            float e = z - level;
            if (MathF.Abs(e) < 1e-3f) break;
            p -= new Vector2(gx, gy) * (e / g2);
        }
        return p;
    }
}
