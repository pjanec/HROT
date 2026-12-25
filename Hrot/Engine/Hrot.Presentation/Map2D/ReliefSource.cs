using System;
using System.Numerics;
using Fdp.Toolkit.Terrain;

namespace Hrot.UI.Common.Map2D;

/// <summary>
/// ⭐ CE-6515 S-1 (docs/DESIGN_Map2D_Relief_Background.md §3, RB-3) — the height grid as the relief layer uploads it: ONE float per post (an R32 texture),
/// <b>row 0 = south</b> exactly as <see cref="TerrainHeightGrid"/>, built once per grid INSTANCE (a ground edit's <see cref="TerrainHeightGrid.Patched"/> grid is a new
/// instance, so the relief refreshes). A side longer than <see cref="MaxSide"/> posts is box-decimated by a whole factor (each output post the mean of its
/// factor × factor block, its position the block's centre) so the texture fits any GPU. A terrain with no grid is <see cref="Flat"/>: a tint, no shading, no contours (RB-10).
/// </summary>
public sealed class ReliefSource
{
    /// <summary>The longest texture side drawn without decimation (RB-3: larger than 2048 posts a side ⇒ decimated).</summary>
    public const int MaxSide = 2048;
    /// <summary>⭐ CE-6515 — the finest post spacing the MAP shades (metres): a finer grid is box-averaged up to it. A 1 m imported grid carries every house pad and road cut, which shade
    /// as dark smudges around each house (user: "the rightmost picture is the best one" — the mockup shaded the 30 m ground). Overridable while it is chosen (HROT_RELIEF_CELL).</summary>
    public static readonly float MinCellMetres = float.TryParse(Fdp.Core.EnvVars.Read(Fdp.Core.EnvVars.HrotReliefCell), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float mc) ? mc : 10f;

    /// <summary>The source of a terrain with no height grid.</summary>
    public static readonly ReliefSource Flat = new(Array.Empty<float>(), 0, 0, Vector2.Zero, 0f, 0f, 0f, 1, isFlat: true);

    private ReliefSource(float[] heights, int cols, int rows, Vector2 origin, float cellSize, float minZ, float maxZ, int decimation, bool isFlat)
    {
        Heights = heights; Cols = cols; Rows = rows; Origin = origin; CellSize = cellSize; MinZ = minZ; MaxZ = maxZ; Decimation = decimation; IsFlat = isFlat;
    }

    /// <summary>The posts, row 0 = south, <see cref="Cols"/> per row.</summary>
    public float[] Heights { get; }
    public int Cols { get; }
    public int Rows { get; }
    /// <summary>The south-west post's world position (of the DECIMATED grid: the centre of its block).</summary>
    public Vector2 Origin { get; }
    /// <summary>The distance between posts (the grid's cell × <see cref="Decimation"/>).</summary>
    public float CellSize { get; }
    public float MinZ { get; }
    public float MaxZ { get; }
    /// <summary>1 = the grid as it is; n = each post stands for an n × n block.</summary>
    public int Decimation { get; }
    /// <summary>No grid: draw the flat tint only.</summary>
    public bool IsFlat { get; }

    /// <summary>The relief source of <paramref name="grid"/> (null ⇒ <see cref="Flat"/>).</summary>
    public static ReliefSource From(TerrainHeightGrid? grid)
    {
        if (grid == null) return Flat;
        int f = Math.Max(Math.Max(1, (Math.Max(grid.Cols, grid.Rows) + MaxSide - 1) / MaxSide), (int)MathF.Ceiling(MinCellMetres / grid.CellSize - 1e-3f));
        int cols = (grid.Cols + f - 1) / f, rows = (grid.Rows + f - 1) / f;
        var z = new float[cols * rows];
        float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                float v;
                if (f == 1) v = grid[c, r];
                else
                {
                    double sum = 0; int n = 0;
                    for (int rr = r * f; rr < Math.Min((r + 1) * f, grid.Rows); rr++)
                        for (int cc = c * f; cc < Math.Min((c + 1) * f, grid.Cols); cc++) { sum += grid[cc, rr]; n++; }
                    v = (float)(sum / n);
                }
                z[r * cols + c] = v;
                if (v < lo) lo = v;
                if (v > hi) hi = v;
            }
        var origin = grid.Origin + new Vector2((f - 1) * 0.5f * grid.CellSize);
        return new ReliefSource(z, cols, rows, origin, grid.CellSize * f, lo, hi, f, isFlat: false);
    }
}

/// <summary>⭐ <c>CE-5103</c> (sparse terrain B3 step 5, ui — docs/DESIGN_Map2D_Relief_Background.md §12) — one rectangle of the relief and the grid it is drawn from
/// (null = the flat tint).</summary>
public readonly record struct ReliefPart(Vector2 Min, Vector2 Max, TerrainHeightGrid? Grid);

/// <summary>⭐ <c>CE-5103</c> — the relief's parts in DRAW order: a one-grid terrain is ONE part over its ground rectangle (unchanged by construction); a terrain with
/// insets draws its OUTER first (the coarse ground round them, if it has one), then each inset over its own rectangle — the later part covers the earlier, so an inset's
/// fine relief sits on the outer's. ⛔ Never one inset drawn as if it were the whole (DESIGN_Sparse_Terrain_Build §13).</summary>
public static class ReliefParts
{
    /// <summary>The parts of <paramref name="terrain"/>, in draw order. Allocates — called once per ground (<see cref="TerrainWorld.GroundKey"/>), never per frame.</summary>
    public static ReliefPart[] Of(TerrainWorld terrain)
    {
        var ins = terrain.Insets;
        var (min, max, _) = terrain.GroundRect;
        if (ins.Count == 0) return new[] { new ReliefPart(min, max, null) };
        if (ins.Count == 1 && ins[0].Whole && terrain.Outer == null) return new[] { new ReliefPart(min, max, ins[0].Height) };
        var parts = new System.Collections.Generic.List<ReliefPart>(ins.Count + 1);
        if (terrain.Outer is { } outer) parts.Add(new ReliefPart(outer.Min, outer.Max, outer.Grid));
        for (int i = 0; i < ins.Count; i++) parts.Add(new ReliefPart(ins[i].Min, ins[i].Max, ins[i].Height));
        return parts.ToArray();
    }

    /// <summary>A contour label of part <paramref name="part"/> is drawn unless a LATER part (drawn over it) covers its anchor.</summary>
    public static bool LabelVisible(ReliefPart[] parts, int part, Vector2 at)
    {
        for (int j = part + 1; j < parts.Length; j++)
            if (at.X >= parts[j].Min.X && at.X <= parts[j].Max.X && at.Y >= parts[j].Min.Y && at.Y <= parts[j].Max.Y) return false;
        return true;
    }
}
