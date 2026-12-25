using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-5092</c> — the caller-owned search buffers of <see cref="WaterRoute"/> (§11.1: ⛔ not <c>[ThreadStatic]</c> — every thread that ever
    /// asked would hold a grid's worth). Sized to one grid; re-sized when handed another. Not thread-safe: one per caller.
    /// </summary>
    public sealed class WaterRouteScratch
    {
        internal float[] G = Array.Empty<float>();
        internal int[] Parent = Array.Empty<int>();
        internal int[] Gen = Array.Empty<int>();
        internal int[] Closed = Array.Empty<int>();
        internal int Generation;
        internal readonly PriorityQueue<int, (float F, int Index)> Heap = new();
        internal readonly List<int> Cells = new();

        private float[] _layer = Array.Empty<float>(), _sea = Array.Empty<float>();

        /// <summary>⭐ <c>CE-5102</c> — the portal choice's two cost rows (grown, never shrunk).</summary>
        internal Span<float> LayerCosts(int n) { if (_layer.Length < n) _layer = new float[n]; return _layer.AsSpan(0, n); }
        internal Span<float> SeaCosts(int n) { if (_sea.Length < n) _sea = new float[n]; return _sea.AsSpan(0, n); }

        internal void Fit(int n)
        {
            if (G.Length == n) return;
            G = new float[n]; Parent = new int[n]; Gen = new int[n]; Closed = new int[n]; Generation = 0;
        }
    }

    /// <summary>
    /// ⭐ <c>CE-5092</c> (sparse terrain B1 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1; measured in C# — 1.56 ms per 17 km route,
    /// 0 B, §11.1) — the no-navmesh OPEN-WATER planner: an A* over a <see cref="WaterGrid"/>'s open cells for one hull class (8-connected, octile, no
    /// diagonal between two closed orthogonal neighbours, ties by cell index ⇒ the same route on every node), string-pulled by a SUPERCOVER walk (a
    /// line is kept only when every cell it touches is open). The start and the goal snap to the nearest open cell within <see cref="SnapCells"/>.
    /// <para>⭐ Pure: no world, no ECS. ⭐ 0 B per plan in the steady state (the caller's scratch and output list).</para>
    /// </summary>
    public static class WaterRoute
    {
        /// <summary>How far (cells) a start or goal off open water is snapped to the nearest open cell; farther ⇒ no route.</summary>
        public const int SnapCells = 3;

        /// <summary>
        /// Plans from <paramref name="from"/> to <paramref name="to"/> for a hull of <paramref name="draughtM"/> / <paramref name="clearanceM"/>: on
        /// success fills <paramref name="points"/> (cleared first) with the string-pulled route — the snapped start, the turns, the snapped goal — and
        /// returns true; false when either end has no open cell within <see cref="SnapCells"/> or no open path joins them.
        /// </summary>
        public static bool Plan(WaterGrid grid, Vector2 from, Vector2 to, float draughtM, float clearanceM, WaterRouteScratch scratch, List<Vector2> points)
            => Plan(grid, grid.OpenMask(draughtM, clearanceM), from, to, scratch, points);

        /// <summary>⭐ <c>CE-5102</c> — <see cref="Plan(WaterGrid, Vector2, Vector2, float, float, WaterRouteScratch, List{Vector2})"/> over a caller's mask of
        /// open cells (the hull's <see cref="WaterGrid.OpenMask"/> with some cells closed: an inset whose water the boats' layer owns).</summary>
        public static bool Plan(WaterGrid grid, bool[] open, Vector2 from, Vector2 to, WaterRouteScratch scratch, List<Vector2> points)
        {
            points.Clear();
            int cols = grid.Cols, rows = grid.Rows;
            if (!Snap(grid, open, from, out int s) || !Snap(grid, open, to, out int t)) return false;
            scratch.Fit(cols * rows);
            if (++scratch.Generation == int.MaxValue) { Array.Clear(scratch.Gen); Array.Clear(scratch.Closed); scratch.Generation = 1; }
            int gen = scratch.Generation;
            var g = scratch.G; var parent = scratch.Parent; var seen = scratch.Gen; var closed = scratch.Closed; var heap = scratch.Heap;
            heap.Clear();
            int tc = t % cols, tr = t / cols;
            g[s] = 0; seen[s] = gen; parent[s] = -1; heap.Enqueue(s, (H(s), s));
            bool reached = false;
            while (heap.TryDequeue(out int u, out _))
            {
                if (closed[u] == gen) continue;
                closed[u] = gen;
                if (u == t) { reached = true; break; }
                int uc = u % cols, ur = u / cols;
                for (int b = -1; b <= 1; b++)
                    for (int a = -1; a <= 1; a++)
                    {
                        if (a == 0 && b == 0) continue;
                        int vc = uc + a, vr = ur + b;
                        if (vc < 0 || vr < 0 || vc >= cols || vr >= rows) continue;
                        int v = vr * cols + vc;
                        if (!open[v] || closed[v] == gen) continue;
                        if (a != 0 && b != 0 && (!open[ur * cols + vc] || !open[vr * cols + uc])) continue;   // never cut a closed corner
                        float nd = g[u] + (a != 0 && b != 0 ? 1.41421356f : 1f);
                        if (seen[v] != gen || nd < g[v]) { g[v] = nd; seen[v] = gen; parent[v] = u; heap.Enqueue(v, (nd + H(v), v)); }
                    }
            }
            if (!reached) return false;

            // the cell path, start → goal
            var cells = scratch.Cells; cells.Clear();
            for (int k = t; k >= 0; k = parent[k]) cells.Add(k);
            cells.Reverse();
            // string-pull: from each anchor, the farthest cell still in supercover sight
            points.Add(grid.Centre(cells[0] % cols, cells[0] / cols));
            int anchor = 0;
            while (anchor < cells.Count - 1)
            {
                int far = anchor + 1;
                for (int k = cells.Count - 1; k > anchor + 1; k--)
                    if (Clear(grid, open, cells[anchor], cells[k])) { far = k; break; }
                points.Add(grid.Centre(cells[far] % cols, cells[far] / cols));
                anchor = far;
            }
            return true;

            float H(int i)
            {
                int dc = Math.Abs(i % cols - tc), dr = Math.Abs(i / cols - tr);
                return Math.Max(dc, dr) + 0.41421356f * Math.Min(dc, dr);
            }
        }

        /// <summary>
        /// ⭐ <c>CE-5102</c> (sparse terrain B7 ②, §19.8) — the ONE-TO-MANY choice's water half: the open-water distance (m) from <paramref name="from"/> to each of
        /// <paramref name="cells"/> (indices <c>r · Cols + c</c>) over <paramref name="open"/>, in one Dijkstra that stops when all are reached;
        /// <see cref="float.MaxValue"/> = not reached. 0 B in the steady state.
        /// </summary>
        public static void Distances(WaterGrid grid, bool[] open, Vector2 from, ReadOnlySpan<int> cells, Span<float> metres, WaterRouteScratch scratch)
        {
            metres[..cells.Length].Fill(float.MaxValue);
            if (cells.IsEmpty || !Snap(grid, open, from, out int s)) return;
            int cols = grid.Cols, rows = grid.Rows;
            scratch.Fit(cols * rows);
            if (++scratch.Generation == int.MaxValue) { Array.Clear(scratch.Gen); Array.Clear(scratch.Closed); scratch.Generation = 1; }
            int gen = scratch.Generation;
            var g = scratch.G; var seen = scratch.Gen; var closed = scratch.Closed; var heap = scratch.Heap;
            heap.Clear();
            g[s] = 0; seen[s] = gen; heap.Enqueue(s, (0f, s));
            int left = cells.Length;
            while (left > 0 && heap.TryDequeue(out int u, out _))
            {
                if (closed[u] == gen) continue;
                closed[u] = gen;
                for (int i = 0; i < cells.Length; i++) if (cells[i] == u) { metres[i] = g[u] * grid.CellM; left--; }
                int uc = u % cols, ur = u / cols;
                for (int b = -1; b <= 1; b++)
                    for (int a = -1; a <= 1; a++)
                    {
                        if (a == 0 && b == 0) continue;
                        int vc = uc + a, vr = ur + b;
                        if (vc < 0 || vr < 0 || vc >= cols || vr >= rows) continue;
                        int v = vr * cols + vc;
                        if (!open[v] || closed[v] == gen) continue;
                        if (a != 0 && b != 0 && (!open[ur * cols + vc] || !open[vr * cols + uc])) continue;
                        float nd = g[u] + (a != 0 && b != 0 ? 1.41421356f : 1f);
                        if (seen[v] != gen || nd < g[v]) { g[v] = nd; seen[v] = gen; heap.Enqueue(v, (nd, v)); }
                    }
            }
        }

        /// <summary>The nearest open cell to <paramref name="p"/> within <see cref="SnapCells"/> (ties by cell index), or false.</summary>
        private static bool Snap(WaterGrid grid, bool[] open, Vector2 p, out int cell)
        {
            cell = -1;
            int pc = (int)MathF.Floor((p.X - grid.OriginX) / grid.CellM), pr = (int)MathF.Floor((p.Y - grid.OriginY) / grid.CellM);
            float best = float.MaxValue;
            for (int r = pr - SnapCells; r <= pr + SnapCells; r++)
                for (int c = pc - SnapCells; c <= pc + SnapCells; c++)
                {
                    if (c < 0 || r < 0 || c >= grid.Cols || r >= grid.Rows || !open[r * grid.Cols + c]) continue;
                    float d = Vector2.DistanceSquared(grid.Centre(c, r), p);
                    int i = r * grid.Cols + c;
                    if (d < best || (d == best && i < cell)) { best = d; cell = i; }
                }
            return cell >= 0;
        }

        /// <summary>The SUPERCOVER test: every cell the segment between two cell centres touches is open (both cells at a corner crossing).</summary>
        private static bool Clear(WaterGrid grid, bool[] open, int from, int to)
        {
            int cols = grid.Cols;
            int x0 = from % cols, y0 = from / cols, x1 = to % cols, y1 = to / cols;
            int dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0), sx = x1 > x0 ? 1 : -1, sy = y1 > y0 ? 1 : -1;
            int x = x0, y = y0, nx = dx, ny = dy;
            int ix = 0, iy = 0;
            while (ix < nx || iy < ny)
            {
                // compare the crossings of the next vertical and horizontal cell edges ((0.5 + ix) / nx vs (0.5 + iy) / ny), exactly in integers
                long decision = ix >= nx ? 1 : iy >= ny ? -1 : (long)(1 + 2 * ix) * ny - (long)(1 + 2 * iy) * nx;   // an exhausted axis never steps again
                if (decision == 0)
                {   // through a corner: both side cells are touched
                    if (!open[y * cols + x + sx] || !open[(y + sy) * cols + x]) return false;
                    x += sx; y += sy; ix++; iy++;
                }
                else if (decision < 0) { x += sx; ix++; }
                else { y += sy; iy++; }
                if (!open[y * cols + x]) return false;
            }
            return true;
        }
    }
}
