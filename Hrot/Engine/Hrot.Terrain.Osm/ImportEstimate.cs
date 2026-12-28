namespace Hrot.Terrain.Osm;

/// <summary>
/// ⭐ <c>CE-5518</c> (DESIGN_Terrain_From_OSM §15.5) — what an <see cref="OsmArea"/> will cost, before anything is downloaded: disk, import time and peak memory, load memory
/// and time. The constants are FIRST estimates calibrated on terrains measured here (arch-phawt, arch-lipe, the archipelago, bigland); the calibration rail refines them.
/// Shown as "≈"; an author's guide, never a gate (R-5079: an import is not gated) — the load rows turn amber over <see cref="LoadLimitGb"/> / <see cref="LoadLimitSeconds"/>.
/// </summary>
public static class ImportEstimate
{
    /// <summary>R-5079 — the load limits per node.</summary>
    public const double LoadLimitGb = 4, LoadLimitSeconds = 30;

    // the calibrated constants (§15.5): per km² of 1 m ground (rings included), per km² of coarse area, per building
    private const double HeightsMbPerKm2 = 4, NavmeshMbPerKm2 = 2, BuildingMb = 0.025;
    private const double BakeSecondsPerKm2 = 16, OuterLayerSeconds = 20, OuterLayers = 4, BuildingSeconds = 0.05;
    private const double ImportBaseGb = 0.4, ImportGbPerKm2 = 0.04;
    private const double LoadBaseGb = 0.8, LoadGbPerKm2 = 0.015, LoadGbPerBuilding = 0.0003;
    private const double LoadBaseSeconds = 3, LoadSecondsPerKm2 = 0.1, LoadSecondsPerBuilding = 0.003;

    /// <summary>One estimate: the 1 m area (km², rings included), the coarse area (km², 0 when dense), and the five figures.</summary>
    public readonly record struct Figures(double FineKm2, double CoarseKm2, double DiskMb, double ImportSeconds, double ImportPeakGb, double LoadGb, double LoadSeconds)
    {
        public bool LoadOverLimit => LoadGb > LoadLimitGb || LoadSeconds > LoadLimitSeconds;
    }

    /// <summary>The figures for <paramref name="area"/>; <paramref name="buildings"/> = the buildings inside its 1 m ground (Preview's count), null when not known yet
    /// (the rows then leave buildings out).</summary>
    public static Figures Of(OsmArea area, int? buildings = null)
    {
        if (Hrot.Terrain.Osm.AreaFrame.Validate(area.Outer) != null) return default;
        var outer = AreaFrame.FromBox(area.Outer);
        double fine, coarse;
        if (area.IsDense) { fine = outer.Width * outer.Height / 1e6; coarse = 0; }
        else
        {
            fine = 0;
            foreach (var inset in area.Insets)
            {
                if (AreaFrame.Validate(inset.Box) != null) continue;
                var b = OsmAreaRules.InFrame(outer.Frame, inset.Box);
                fine += (b.MaxX - b.MinX + 2 * OsmAreaRules.RingM) * (b.MaxY - b.MinY + 2 * OsmAreaRules.RingM) / 1e6;
            }
            coarse = outer.Width * outer.Height / 1e6;
        }
        return From(fine, coarse, area.IsDense ? 1 : area.OuterCellM, buildings);
    }

    /// <summary>The figures from the areas themselves: <paramref name="fineKm2"/> of 1 m ground (rings included), <paramref name="coarseKm2"/> of coarse area at
    /// <paramref name="coarseCellM"/> (0 = dense), <paramref name="buildings"/> inside the 1 m ground (null = not known yet).</summary>
    public static Figures From(double fineKm2, double coarseKm2, double coarseCellM, int? buildings)
    {
        double fine = fineKm2, coarse = coarseKm2;
        double n = buildings ?? 0;
        double c = coarseCellM > 0 ? coarseCellM : 1;
        double disk = (HeightsMbPerKm2 + NavmeshMbPerKm2) * fine + (coarse > 0 ? 8 * coarse / (c * c) : 0) + BuildingMb * n;   // coarse: 4 B × (heights + steep store) per post
        double import = BakeSecondsPerKm2 * fine + (coarse > 0 ? OuterLayerSeconds * OuterLayers : 0) + BuildingSeconds * n;
        double peak = ImportBaseGb + ImportGbPerKm2 * fine;
        double load = LoadBaseGb + LoadGbPerKm2 * fine + LoadGbPerBuilding * n;
        double loadS = LoadBaseSeconds + LoadSecondsPerKm2 * fine + LoadSecondsPerBuilding * n;
        return new Figures(fine, coarse, disk, import, peak, load, loadS);
    }
}
