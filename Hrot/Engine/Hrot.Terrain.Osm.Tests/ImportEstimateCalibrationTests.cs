using System.Globalization;
using System.Text.Json;
using Hrot.Terrain.Osm;
using Xunit;

namespace Hrot.Terrain.Osm.Tests;

/// <summary>
/// ⭐ <c>CE-5518</c> — the estimate against terrains imported for real (<c>Calibration/osm-import-measured.json</c>, written from
/// <c>scripts/osm-estimate-calibrate.py</c>): disk, import time and import peak memory each within ±30 %. The load rows are not measured there.
/// </summary>
public sealed class ImportEstimateCalibrationTests
{
    private const double Tolerance = 0.30;

    /// <summary>🔴 Red-proof: the flat 80 s for the coarse layers ⇒ cal-two-insets' import time reds.</summary>
    [Fact]
    public void EveryMeasuredCase_IsWithin30Percent()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Calibration", "osm-import-measured.json")));
        var cases = doc.RootElement.GetProperty("cases").EnumerateArray().ToList();
        Assert.True(cases.Count >= 3, "the calibration has its cases");
        var off = new List<string>();
        foreach (var c in cases)
        {
            double N(string name) => c.GetProperty(name).GetDouble();
            var e = ImportEstimate.From(N("fineKm2"), N("coarseKm2"), N("cellM"), (int)N("buildings"));
            foreach (var (row, estimate, measured) in new[] { ("disk MB", e.DiskMb, N("diskMb")), ("import s", e.ImportSeconds, N("importSeconds")), ("import peak GB", e.ImportPeakGb, N("importPeakGb")) })
                if (Math.Abs(estimate - measured) > Tolerance * measured)
                    off.Add(string.Create(CultureInfo.InvariantCulture, $"{c.GetProperty("case").GetString()} {row}: estimate {estimate:0.00}, measured {measured:0.00}"));
        }
        Assert.True(off.Count == 0, string.Join("; ", off));
    }
}
