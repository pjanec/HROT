using System.Globalization;

namespace Hrot.Training.Web.Shared;

/// <summary>WA-5 / R-4221 — every number and date the pages show is formatted with the INVARIANT culture, explicitly.</summary>
public static class Fmt
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Prof(double v) => v.ToString("0.00", Inv);
    public static string Signed(double v) => (v >= 0 ? "+" : "-") + Math.Abs(v).ToString("0.00", Inv);
    public static string Percent(double v) => Math.Round(v * 100, 0).ToString("0", Inv) + " %";
    public static string Number(int v) => v.ToString(Inv);
    /// <summary>"28 Nov 14:02" (UTC).</summary>
    public static string When(DateTime utc) => utc.ToUniversalTime().ToString("d MMM HH:mm", Inv);

    /// <summary>"today" · "2 d" · "never".</summary>
    public static string Ago(DateTime? utc, DateTime now)
    {
        if (utc is null) return "never";
        int days = (int)(now.ToUniversalTime().Date - utc.Value.ToUniversalTime().Date).TotalDays;
        return days <= 0 ? "today" : days.ToString(Inv) + " d";
    }

    public static string Readiness(Hrot.Training.Contracts.Readiness r) => r switch { Hrot.Training.Contracts.Readiness.Ready => "ready", Hrot.Training.Contracts.Readiness.Nearly => "nearly ready", _ => "not yet ready" };

    /// <summary>The HUD's ramp (the station colours proficiency the same way): below nearly = orange, nearly = yellow-green, ready = green.</summary>
    public static string RampColour(double v) => v >= 0.8 ? "#4CAF50" : v >= 0.6 ? "#B5B13F" : v >= 0.4 ? "#F59B2E" : "#EF6C35";

    public static string Level(int level, Dictionary<int, string>? names) => level <= 0 ? "—" : names is not null && names.TryGetValue(level, out var n) ? n : "Level " + Number(level);
}
