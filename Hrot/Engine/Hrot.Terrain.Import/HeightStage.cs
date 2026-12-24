using Fdp.Toolkit.Terrain;

namespace Hrot.Terrain.Import;

/// <summary>
/// ⭐ I-a / I-k: the input set's heights → the terrain's 1 m height STORE (<c>.heights</c>) over the manifest bounds in TERRAIN-LOCAL metres
/// (input local − the bounds' south-west corner), through the existing <see cref="TerrainHeightGrid.Resample"/> / <c>WriteStore</c> — as
/// <c>hrot-heights</c> calls them. NODATA posts take the nearest valid height.
/// </summary>
internal static class HeightStage
{
    public static void Run(InputSetReader set, string storePath, ImportReport rep, CancellationToken ct, IProgress<ImportProgress>? progress)
        => Write(Resample(set, rep, ct, progress), storePath, rep);

    /// <summary>⭐ CE-4403 (P-1, G-4) — a DENSE set's resampled 1 m posts, NOT yet written: the importer applies the house pads to them first.</summary>
    public static PostGrid Resample(InputSetReader set, ImportReport rep, CancellationToken ct, IProgress<ImportProgress>? progress)
    {
        var m = set.Manifest;
        return Resample(set, InputSetLayout.HeightsDir, m.MinX, m.MinY, m.MaxX, m.MaxY, 1.0, m.MinX, m.MinY, rep, ct, progress);
    }

    /// <summary>
    /// ⭐ <c>CE-5095</c> — the heights in <paramref name="heightsDir"/> over a rectangle (input frame) at <paramref name="cell"/> metres, row 0 = south, as a
    /// <see cref="PostGrid"/> in the terrain's local frame (input − <paramref name="swX"/>, <paramref name="swY"/>). Bilinear (point samples); a source finer
    /// than half the cell is box-meaned over each post's cell.
    /// </summary>
    public static PostGrid Resample(InputSetReader set, string heightsDir, double minX, double minY, double maxX, double maxY, double cell, double swX, double swY,
                                    ImportReport rep, CancellationToken ct, IProgress<ImportProgress>? progress)
    {
        var info = HeightsGrid.ReadInfo(set.Folder, heightsDir);
        int srcCols = info.Cols, srcRows = info.Rows;
        var src = new float[(long)srcCols * srcRows];
        HeightsGrid.ReadRows(set.Folder, (r, row) =>
        {
            Array.Copy(row, 0, src, (long)r * srcCols, srcCols);
            if ((r & 255) == 0) { ct.ThrowIfCancellationRequested(); progress?.Report(new ImportProgress("heights", 0.5 * r / srcRows)); }
        }, heightsDir);
        double ulx = info.OriginX, uly = info.OriginY + (srcRows - 1) * info.CellSize;
        int cols = (int)Math.Round((maxX - minX) / cell) + 1, rows = (int)Math.Round((maxY - minY) / cell) + 1;
        ct.ThrowIfCancellationRequested();
        var z = TerrainHeightGrid.Resample(src, srcCols, srcRows, ulx, uly, info.CellSize, info.CellSize, HeightsInfo.NoData,
                                           minX, minY, cols, rows, cell, out long filled);
        if (info.CellSize < cell / 2) BoxMean(z, cols, rows, minX, minY, cell, src, info, ct);
        src = null!;
        ct.ThrowIfCancellationRequested();
        rep.HeightPostsFilled += filled;
        progress?.Report(new ImportProgress("heights", 0.9));
        return new PostGrid(z, cols, rows, minX - swX, minY - swY, cell);
    }

    // each post takes the mean of the source samples in its own cell (north row first); a post with none keeps its point sample
    private static void BoxMean(float[] z, int cols, int rows, double minX, double minY, double cell, float[] src, HeightsInfo info, CancellationToken ct)
    {
        for (int r = 0; r < rows; r++)
        {
            ct.ThrowIfCancellationRequested();
            double y = minY + r * cell;
            int r0 = Math.Max(0, (int)Math.Ceiling((y - cell / 2 - info.OriginY) / info.CellSize)), r1 = Math.Min(info.Rows - 1, (int)Math.Floor((y + cell / 2 - info.OriginY) / info.CellSize));
            for (int c = 0; c < cols; c++)
            {
                double x = minX + c * cell;
                int c0 = Math.Max(0, (int)Math.Ceiling((x - cell / 2 - info.OriginX) / info.CellSize)), c1 = Math.Min(info.Cols - 1, (int)Math.Floor((x + cell / 2 - info.OriginX) / info.CellSize));
                double sum = 0; int n = 0;
                for (int sr = r0; sr <= r1; sr++)
                    for (int sc = c0; sc <= c1; sc++)
                    {
                        float v = src[(long)(info.Rows - 1 - sr) * info.Cols + sc];
                        if (v != HeightsInfo.NoData) { sum += v; n++; }
                    }
                if (n > 0) z[(long)r * cols + c] = (float)(sum / n);
            }
        }
    }

    /// <summary>Writes the posts as the terrain's height store.</summary>
    public static void Write(PostGrid posts, string storePath, ImportReport rep)
    {
        var grid = posts.Sampler();
        using (var o = File.Create(storePath)) grid.WriteStore(o);
        rep.HeightCols = posts.Cols; rep.HeightRows = posts.Rows;
    }
}
