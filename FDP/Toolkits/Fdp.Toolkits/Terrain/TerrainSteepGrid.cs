using System;
using System.IO;
using System.Numerics;

namespace Fdp.Toolkit.Terrain
{
    /// <summary>
    /// ⭐⭐ <c>CE-5095</c> (B4 ⑤, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §12, §16 "The soup") — per OUTER cell, the steepest slope (whole degrees, 0–90) of the
    /// SOURCE ground inside it, measured at import on the finest heights there. The outer posts are too coarse to show a cliff: this is what cuts it out of the
    /// coarse mesh (&gt; <see cref="InfantryCutDegrees"/>) and closes it to vehicles (&gt; <see cref="VehicleLimitDegrees"/>). Written beside the outer store as
    /// <c>&lt;name&gt;.outer.steep</c>: a header (magic, version, cols, rows, origin, cell) and one byte per cell, row 0 = south.
    /// </summary>
    public sealed class TerrainSteepGrid
    {
        /// <summary>A cell steeper than this is CUT from the outer mesh: the people limit (the outer recipe's infantry slope).</summary>
        public const int InfantryCutDegrees = 46;
        /// <summary>A cell steeper than this is closed to vehicles: their limit (the outer recipe's vehicle slope).</summary>
        public const int VehicleLimitDegrees = 20;
        /// <summary>The store's file suffix.</summary>
        public const string StoreSuffix = ".steep";

        private const uint Magic = 0x50545248;   // "HRTP" little-endian
        private const int Version = 1;
        private readonly byte[] _degrees;

        /// <summary>The south-west corner of cell (0, 0).</summary>
        public Vector2 Origin { get; }
        public float CellSize { get; }
        /// <summary>CELLS (one less than the outer grid's posts).</summary>
        public int Cols { get; }
        public int Rows { get; }

        public TerrainSteepGrid(Vector2 origin, float cellSize, int cols, int rows, byte[] degrees)
        {
            if (cols <= 0 || rows <= 0 || cellSize <= 0f) throw new ArgumentException("A steep grid needs a positive size.");
            if (degrees.LongLength != (long)cols * rows) throw new ArgumentException($"A steep grid of {cols} × {rows} cells needs {(long)cols * rows} values, got {degrees.LongLength}.");
            Origin = origin; CellSize = cellSize; Cols = cols; Rows = rows; _degrees = degrees;
        }

        /// <summary>The steepest slope in cell (<paramref name="c"/>, <paramref name="r"/>), degrees; 0 outside the grid.</summary>
        public int this[int c, int r] => (uint)c < (uint)Cols && (uint)r < (uint)Rows ? _degrees[r * Cols + c] : 0;

        public void WriteStore(Stream s)
        {
            using var w = new BinaryWriter(s, System.Text.Encoding.ASCII, leaveOpen: true);
            w.Write(Magic); w.Write(Version); w.Write(Cols); w.Write(Rows);
            w.Write((double)Origin.X); w.Write((double)Origin.Y); w.Write((double)CellSize);
            w.Write(_degrees);
        }

        public static TerrainSteepGrid ReadStore(Stream s, string where)
        {
            using var r = new BinaryReader(s, System.Text.Encoding.ASCII, leaveOpen: true);
            if (r.ReadUInt32() != Magic) throw new InvalidDataException($"Steep store {where}: not a steep store (no HRTP magic).");
            int version = r.ReadInt32();
            if (version != Version) throw new InvalidDataException($"Steep store {where}: version {version}, expected {Version}.");
            int cols = r.ReadInt32(), rows = r.ReadInt32();
            var origin = new Vector2((float)r.ReadDouble(), (float)r.ReadDouble());
            float cell = (float)r.ReadDouble();
            if (cols <= 0 || rows <= 0 || (long)cols * rows > int.MaxValue) throw new InvalidDataException($"Steep store {where}: bad size {cols} × {rows}.");
            var degrees = r.ReadBytes(cols * rows);
            if (degrees.Length != cols * rows) throw new InvalidDataException($"Steep store {where}: truncated.");
            return new TerrainSteepGrid(origin, cell, cols, rows, degrees);
        }
    }
}
