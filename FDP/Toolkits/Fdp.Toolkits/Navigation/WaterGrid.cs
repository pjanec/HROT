using System;
using System.Collections.Generic;

namespace Fdp.Toolkit.Navigation
{
    /// <summary>
    /// ⭐ <c>CE-5092</c> (sparse terrain B1 ①, docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §11.1) — the open-water depth grid the
    /// <see cref="WaterRoute"/> plans on: per cell the SHALLOWEST depth found in it (metres), or dry. A hull may enter a cell whose shallowest depth is
    /// at least its draught, ERODED by ⌈clearance / cell⌉ cells (the boats' layers' own rule: a draught, and a horizontal bank clearance —
    /// <see cref="NavalClasses"/>). Immutable once built; the eroded mask per (draught, clearance) is built once and cached (thread-safe).
    /// <para>⛔ No navmesh, by design (R-5073 S10, Open-Sea OS-R1): open water at 50 m cells.</para>
    /// </summary>
    public sealed class WaterGrid
    {
        /// <summary>The value of a dry cell (no water found in it).</summary>
        public const short Dry = short.MinValue;

        public float OriginX { get; }
        public float OriginY { get; }
        public float CellM { get; }
        public int Cols { get; }
        public int Rows { get; }

        private readonly short[] _shallowDm;   // decimetres; Dry = no water
        private readonly Dictionary<(int Draught, int Erode), bool[]> _masks = new();
        private readonly object _gate = new();

        private WaterGrid(float ox, float oy, float cell, int cols, int rows, short[] shallowDm)
        {
            OriginX = ox; OriginY = oy; CellM = cell; Cols = cols; Rows = rows; _shallowDm = shallowDm;
        }

        /// <summary>
        /// Builds the grid over [<paramref name="minX"/>, <paramref name="maxX"/>] × [<paramref name="minY"/>, <paramref name="maxY"/>]: each cell sampled
        /// every <paramref name="sampleM"/> metres (edges included) by <paramref name="depthAt"/> — the water depth at a point, or null where there is
        /// no water. A cell with any dry sample is dry (a shoreline cell is never open water).
        /// </summary>
        public static WaterGrid Build(float minX, float minY, float maxX, float maxY, float cellM, float sampleM, Func<float, float, float?> depthAt)
        {
            if (cellM <= 0 || sampleM <= 0) throw new ArgumentOutOfRangeException(nameof(cellM));
            int cols = Math.Max(1, (int)MathF.Ceiling((maxX - minX) / cellM)), rows = Math.Max(1, (int)MathF.Ceiling((maxY - minY) / cellM));
            var z = new short[cols * rows];
            // ⭐ CE-5120 — rows in parallel (each writes its own cells; the depth is a pure function of the terrain) and each row reported: on a 40 km terrain this ran
            //   silent past the master's 5 s heartbeat and the loading node was ejected
            int done = 0;
            System.Threading.Tasks.Parallel.For(0, rows, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, r =>
            {
                for (int c = 0; c < cols; c++)
                {
                    float x0 = minX + c * cellM, y0 = minY + r * cellM, shallow = float.MaxValue;
                    bool dry = false;
                    for (float b = 0; b <= cellM + 1e-3f && !dry; b += sampleM)
                        for (float a = 0; a <= cellM + 1e-3f; a += sampleM)
                        {
                            float? d = depthAt(x0 + a, y0 + b);
                            if (d is not { } dv || dv <= 0f) { dry = true; break; }
                            shallow = MathF.Min(shallow, dv);
                        }
                    z[r * cols + c] = dry ? Dry : (short)Math.Clamp((int)MathF.Floor(shallow * 10f), 0, short.MaxValue);
                }
                Fdp.Core.LoadProgress.ReportDetail("open-water grid", System.Threading.Interlocked.Increment(ref done), rows);
            });
            return new WaterGrid(minX, minY, cellM, cols, rows, z);
        }

        /// <summary>⭐ CE-5120 — the grid as saved beside a navmesh stamp (<see cref="Read"/> reads it back).</summary>
        public void Write(System.IO.BinaryWriter w)
        {
            w.Write(OriginX); w.Write(OriginY); w.Write(CellM); w.Write(Cols); w.Write(Rows);
            foreach (var d in _shallowDm) w.Write(d);
        }

        public static WaterGrid Read(System.IO.BinaryReader r)
        {
            float ox = r.ReadSingle(), oy = r.ReadSingle(), cell = r.ReadSingle();
            int cols = r.ReadInt32(), rows = r.ReadInt32();
            var z = new short[cols * rows];
            for (int i = 0; i < z.Length; i++) z[i] = r.ReadInt16();
            return new WaterGrid(ox, oy, cell, cols, rows, z);
        }

        /// <summary>The cell's shallowest depth (m), or null when it is dry.</summary>
        public float? Shallowest(int c, int r) => _shallowDm[r * Cols + c] == Dry ? null : _shallowDm[r * Cols + c] / 10f;

        /// <summary>The cell holding (x, y), or false off the grid.</summary>
        public bool CellOf(float x, float y, out int c, out int r)
        {
            c = (int)MathF.Floor((x - OriginX) / CellM); r = (int)MathF.Floor((y - OriginY) / CellM);
            return c >= 0 && r >= 0 && c < Cols && r < Rows;
        }

        /// <summary>The centre of a cell.</summary>
        public System.Numerics.Vector2 Centre(int c, int r) => new(OriginX + (c + 0.5f) * CellM, OriginY + (r + 0.5f) * CellM);

        /// <summary>
        /// The cells a hull of <paramref name="draughtM"/> and <paramref name="clearanceM"/> may enter: deep enough, then eroded by ⌈clearance / cell⌉
        /// (a clearance of 0 erodes nothing). Built once per class and cached; the returned array is shared — read it, never write it.
        /// </summary>
        public bool[] OpenMask(float draughtM, float clearanceM)
        {
            var key = ((int)MathF.Round(draughtM * 10f), (int)MathF.Ceiling(clearanceM / CellM - 1e-6f));
            lock (_gate)
            {
                if (_masks.TryGetValue(key, out var hit)) return hit;
                var open = new bool[Cols * Rows];
                for (int i = 0; i < open.Length; i++) open[i] = _shallowDm[i] != Dry && _shallowDm[i] >= key.Item1;
                int k = key.Item2;
                if (k > 0)
                {
                    var eroded = new bool[open.Length];
                    for (int r = 0; r < Rows; r++)
                        for (int c = 0; c < Cols; c++)
                        {
                            if (!open[r * Cols + c]) continue;
                            bool ok = true;
                            for (int b = -k; ok && b <= k; b++)
                                for (int a = -k; a <= k; a++)
                                {
                                    int cc = c + a, rr = r + b;
                                    if (cc < 0 || rr < 0 || cc >= Cols || rr >= Rows) continue;   // the grid's edge is open water beyond
                                    if (!open[rr * Cols + cc]) { ok = false; break; }
                                }
                            eroded[r * Cols + c] = ok;
                        }
                    open = eroded;
                }
                _masks[key] = open;
                return open;
            }
        }
    }
}
