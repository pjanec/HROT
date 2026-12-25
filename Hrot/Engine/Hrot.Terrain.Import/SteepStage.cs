using Fdp.Toolkit.Terrain;
using Hrot.Terrain.InputSet;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐ <c>CE-5095</c> (B4 ⑤, DESIGN_Sparse_Terrain_Build §12) — the STEEPEST slope per outer cell, from the SOURCE heights: the carved fine grids where an inset (and
/// its ring) has them, else the outer input's own samples at their own resolution. A sample quad counts for every outer cell it covers; its slope is the steeper of
/// its two triangles'. Returns null when no cell is steeper than a vehicle's limit (nothing to write: the mesh then judges by its own posts).
/// </summary>
internal static class SteepStage
{
    public static TerrainSteepGrid? Measure(InputSetReader set, string outerHeightsDir, IReadOnlyList<PostGrid> fine, PostGrid outer, double swX, double swY, CancellationToken ct)
    {
        int cols = outer.Cols - 1, rows = outer.Rows - 1;
        var degrees = new byte[(long)cols * rows];
        double cell = outer.Cell, ox = outer.XOf(0), oy = outer.YOf(0);
        bool any = false;

        foreach (var g in fine)
            for (int r = 0; r + 1 < g.Rows; r++)
            {
                if ((r & 255) == 0) ct.ThrowIfCancellationRequested();
                for (int c = 0; c + 1 < g.Cols; c++)
                    Quad(g.XOf(c), g.YOf(r), g.Cell, g.Z[g.Index(c, r)], g.Z[g.Index(c + 1, r)], g.Z[g.Index(c, r + 1)], g.Z[g.Index(c + 1, r + 1)]);
            }

        // the outer's own samples (north row first), but not where a fine grid has already spoken
        var info = HeightsGrid.ReadInfo(set.Folder, outerHeightsDir);
        var north = new float[info.Cols];
        double top = info.OriginY + (info.Rows - 1) * info.CellSize;
        HeightsGrid.ReadRows(set.Folder, (r, row) =>
        {
            if ((r & 255) == 0) ct.ThrowIfCancellationRequested();
            if (r > 0)
            {
                double y = top - r * info.CellSize - swY;   // the south row of this pair
                for (int c = 0; c + 1 < info.Cols; c++)
                {
                    double x = info.OriginX + c * info.CellSize - swX;
                    double mx = x + info.CellSize / 2, my = y + info.CellSize / 2;
                    if (fine.Any(g => mx >= g.XOf(0) && mx <= g.XOf(g.Cols - 1) && my >= g.YOf(0) && my <= g.YOf(g.Rows - 1))) continue;
                    Quad(x, y, info.CellSize, row[c], row[c + 1], north[c], north[c + 1]);
                }
            }
            Array.Copy(row, north, info.Cols);
        }, outerHeightsDir);

        return any ? new TerrainSteepGrid(new System.Numerics.Vector2((float)ox, (float)oy), (float)cell, cols, rows, degrees) : null;

        // one sample quad: south-west (z00), south-east (z10), north-west (z01), north-east (z11)
        void Quad(double x, double y, double size, float z00, float z10, float z01, float z11)
        {
            if (z00 == HeightsInfo.NoData || z10 == HeightsInfo.NoData || z01 == HeightsInfo.NoData || z11 == HeightsInfo.NoData) return;
            double ax = (z10 - z00) / size, ay = (z11 - z10) / size, bx = (z11 - z01) / size, by = (z01 - z00) / size;
            double grade = Math.Sqrt(Math.Max(ax * ax + ay * ay, bx * bx + by * by));
            byte d = (byte)Math.Min(90, Math.Round(Math.Atan(grade) * 180.0 / Math.PI));
            if (d == 0) return;
            const double e = 1e-6;
            int c0 = Math.Max(0, (int)Math.Floor((x - ox) / cell + e)), c1 = Math.Min(cols - 1, (int)Math.Ceiling((x + size - ox) / cell - e) - 1);
            int r0 = Math.Max(0, (int)Math.Floor((y - oy) / cell + e)), r1 = Math.Min(rows - 1, (int)Math.Ceiling((y + size - oy) / cell - e) - 1);
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    long i = (long)r * cols + c;
                    if (d > degrees[i]) degrees[i] = d;
                    if (d > TerrainSteepGrid.VehicleLimitDegrees) any = true;
                }
        }
    }
}
