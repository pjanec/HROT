using System;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    public sealed partial class TerrainWater
    {
        /// <summary>
        /// ⭐⭐ <c>CE-5098</c> (sparse terrain B7 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §5, §12) — the OUTER SEA: the outer ground below its sea level
        /// (<see cref="OuterGround.SeaLevel"/>) that is CONNECTED to the outer's edge (a flood over the posts, once — an inland hollow below the level stays dry),
        /// outside every inset (an inset's water is its polygons: a 50 m mask would mark a quay as sea, §12). Its depth is read from the outer grid; no polygon.
        /// </summary>
        private sealed class OuterSea
        {
            private readonly TerrainHeightGrid _grid;
            public readonly float Level;
            private readonly bool[] _wet;          // per outer cell: a corner post of it is flooded
            private readonly int _cols, _rows;
            private readonly Vector2[] _insetMin, _insetMax;

            /// <summary>The one body every point of the outer sea answers with (its polygon is the outer's rectangle).</summary>
            public readonly TerrainSurface Body;

            /// <summary>Whether any cell is sea.</summary>
            public readonly bool Any;

            public OuterSea(OuterGround outer, System.Collections.Generic.IReadOnlyList<TerrainInset> insets)
            {
                var g = _grid = outer.Grid;
                Level = outer.SeaLevel;
                _insetMin = new Vector2[insets.Count]; _insetMax = new Vector2[insets.Count];
                for (int i = 0; i < insets.Count; i++) { _insetMin[i] = insets[i].Min; _insetMax[i] = insets[i].Max; }

                int pc = g.Cols, pr = g.Rows;
                var flooded = new bool[pc * pr];
                var stack = new System.Collections.Generic.Stack<int>();
                void Try(int c, int r)
                {
                    int i = r * pc + c;
                    if (flooded[i] || !(g[c, r] < Level)) return;
                    flooded[i] = true;
                    stack.Push(i);
                }
                for (int c = 0; c < pc; c++) { Try(c, 0); Try(c, pr - 1); }
                for (int r = 0; r < pr; r++) { Try(0, r); Try(pc - 1, r); }
                for (int n = 0; stack.Count > 0; n++)
                {
                    if ((n & 0xFFFF) == 0) Fdp.Core.LoadProgress.Report();   // ⭐ CE-2417 — a sea of millions of posts
                    int i = stack.Pop(), c = i % pc, r = i / pc;
                    if (c > 0) Try(c - 1, r);
                    if (c < pc - 1) Try(c + 1, r);
                    if (r > 0) Try(c, r - 1);
                    if (r < pr - 1) Try(c, r + 1);
                }

                _cols = pc - 1; _rows = pr - 1;
                _wet = new bool[Math.Max(0, _cols * _rows)];
                for (int r = 0; r < _rows; r++)
                    for (int c = 0; c < _cols; c++)
                        if (flooded[r * pc + c] || flooded[r * pc + c + 1] || flooded[(r + 1) * pc + c] || flooded[(r + 1) * pc + c + 1])
                        {
                            _wet[r * _cols + c] = true;
                            Any = true;
                        }

                Vector2 min = outer.Min, max = outer.Max;
                Body = new TerrainSurface
                {
                    Type = TerrainSurfaceType.Water, WaterKind = WaterBed.Sea, WaterLevel = Level, Min = min, Max = max,
                    Polygon = new[] { min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y) },
                };
            }

            public bool Contains(Vector2 p)
            {
                var o = _grid.Origin;
                float fx = (p.X - o.X) / _grid.CellSize, fy = (p.Y - o.Y) / _grid.CellSize;
                if (!(fx >= 0f && fy >= 0f && fx <= _cols && fy <= _rows) || _cols < 1 || _rows < 1) return false;
                int c = Math.Min(_cols - 1, (int)fx), r = Math.Min(_rows - 1, (int)fy);
                if (!_wet[r * _cols + c] || !(_grid.Sample(p.X, p.Y) < Level)) return false;
                for (int i = 0; i < _insetMin.Length; i++)
                    if (p.X > _insetMin[i].X && p.Y > _insetMin[i].Y && p.X < _insetMax[i].X && p.Y < _insetMax[i].Y) return false;   // strictly inside: the edge is sea (CE-5102: a seam of dry samples closed the ring cells)
                return true;
            }

            /// <summary>Does the sea reach into the rectangle? Exact for the bilinear ground: a clipped cell's lowest point is one of its corners.</summary>
            public bool Overlaps(Vector2 min, Vector2 max)
            {
                for (int i = 0; i < _insetMin.Length; i++)
                    if (min.X >= _insetMin[i].X && min.Y >= _insetMin[i].Y && max.X <= _insetMax[i].X && max.Y <= _insetMax[i].Y) return false;
                var o = _grid.Origin; float cell = _grid.CellSize;
                int c0 = Math.Max(0, (int)MathF.Floor((min.X - o.X) / cell)), c1 = Math.Min(_cols - 1, (int)MathF.Ceiling((max.X - o.X) / cell) - 1);
                int r0 = Math.Max(0, (int)MathF.Floor((min.Y - o.Y) / cell)), r1 = Math.Min(_rows - 1, (int)MathF.Ceiling((max.Y - o.Y) / cell) - 1);
                for (int r = r0; r <= r1; r++)
                    for (int c = c0; c <= c1; c++)
                    {
                        if (!_wet[r * _cols + c]) continue;
                        float x0 = MathF.Max(min.X, o.X + c * cell), x1 = MathF.Min(max.X, o.X + (c + 1) * cell);
                        float y0 = MathF.Max(min.Y, o.Y + r * cell), y1 = MathF.Min(max.Y, o.Y + (r + 1) * cell);
                        if (_grid.Sample(x0, y0) < Level || _grid.Sample(x1, y0) < Level || _grid.Sample(x0, y1) < Level || _grid.Sample(x1, y1) < Level) return true;
                    }
                return false;
            }
        }
    }
}
