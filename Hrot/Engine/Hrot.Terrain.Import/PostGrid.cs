using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐ <c>CE-5095</c> (sparse terrain B4 step 2, 📄 docs/designs/terrain/DESIGN_Sparse_Terrain_Build.md §12) — the posts every ground stage of the import works on:
/// row-major heights (row 0 = south), post (c, r) standing at the terrain-local point <c>(OriginX + c·Cell, OriginY + r·Cell)</c>. The stages change
/// <see cref="Z"/> in place; a mask over the posts (a road lock, the water) is indexed by <see cref="Index"/>. A stage never takes a coordinate as an index:
/// it converts through this. Today's dense sets are one grid at origin (0, 0), cell 1.
/// </summary>
internal sealed class PostGrid
{
    public PostGrid(float[] z, int cols, int rows, double originX = 0, double originY = 0, double cell = 1)
    {
        if (z.LongLength != (long)cols * rows) throw new ArgumentException($"a {cols}×{rows} post grid needs {(long)cols * rows} posts (got {z.LongLength})", nameof(z));
        if (!(cell > 0)) throw new ArgumentException($"a post grid's cell must be positive (got {cell})", nameof(cell));
        Z = z; Cols = cols; Rows = rows; OriginX = originX; OriginY = originY; Cell = cell;
    }

    public float[] Z { get; }
    public int Cols { get; }
    public int Rows { get; }
    /// <summary>Terrain-local metres of post (0, 0).</summary>
    public double OriginX { get; }
    public double OriginY { get; }
    /// <summary>Metres between neighbouring posts.</summary>
    public double Cell { get; }

    /// <summary><see cref="OriginX"/> / <see cref="OriginY"/> and <see cref="Cell"/> as the toolkit's ground functions take them.</summary>
    public Vector2 Origin => new((float)OriginX, (float)OriginY);
    public float CellSize => (float)Cell;

    public long Index(int c, int r) => (long)r * Cols + c;

    /// <summary>The fractional column of a terrain-local x (and row of a y).</summary>
    public double ColumnOf(double x) => (x - OriginX) / Cell;
    public double RowOf(double y) => (y - OriginY) / Cell;

    /// <summary>The terrain-local x of a (fractional) column (and y of a row).</summary>
    public double XOf(double c) => OriginX + c * Cell;
    public double YOf(double r) => OriginY + r * Cell;

    /// <summary>The height of the post nearest to a terrain-local point; a point off the grid takes the edge's.</summary>
    public float Nearest(float x, float y)
    {
        int c = Math.Clamp((int)MathF.Round((x - (float)OriginX) / CellSize), 0, Cols - 1);
        int r = Math.Clamp((int)MathF.Round((y - (float)OriginY) / CellSize), 0, Rows - 1);
        return Z[Index(c, r)];
    }

    /// <summary>The posts covering a terrain-local box, <paramref name="margin"/> posts wider, clamped to the grid; empty when C0 &gt; C1 or R0 &gt; R1.</summary>
    public (int C0, int R0, int C1, int R1) Covering(double minX, double minY, double maxX, double maxY, int margin = 0)
        => (Math.Max(0, (int)Math.Floor(ColumnOf(minX)) - margin), Math.Max(0, (int)Math.Floor(RowOf(minY)) - margin),
            Math.Min(Cols - 1, (int)Math.Ceiling(ColumnOf(maxX)) + margin), Math.Min(Rows - 1, (int)Math.Ceiling(RowOf(maxY)) + margin));

    /// <summary>The posts as a height grid (it copies them: a change to <see cref="Z"/> after this call is not in it).</summary>
    public TerrainHeightGrid Sampler() => new(Origin, CellSize, Cols, Rows, Z);
}
