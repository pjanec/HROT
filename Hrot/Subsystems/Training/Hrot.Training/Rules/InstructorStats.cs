using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>
/// ⭐ CE-4753 part A (DESIGN_Training_Data_And_Rules §36 IA-5) — the figures of the instructor's pages: pure (the attempts and <c>now</c> are arguments, RE-1). ⛔ Not a second formula:
/// every proficiency is <see cref="Proficiency.Area"/> (the one the station and <c>GetHistory</c> use), every level <see cref="Levels"/>; only the chips and the roll-ups are new, and their
/// numbers are the NAMED constants below (a lean — §10 names the chips without numbers).
/// </summary>
public static class InstructorStats
{
    /// <summary>IA-5 — <i>stalled</i>: the last this-many counted attempts in the area …</summary>
    public const int StalledAttempts = 3;
    /// <summary>… raised the area's proficiency by LESS than this.</summary>
    public const double StalledMinGain = 0.01;
    /// <summary>IA-5 — <i>falling</i>: the proficiency trend over this many weeks …</summary>
    public const int FallingWeeks = 4;
    /// <summary>… is below this (negative) change.</summary>
    public const double FallingDrop = -0.05;
    /// <summary>The weekly sparkline's length (points, oldest first, the last = now).</summary>
    public const int SparklineWeeks = 8;
    /// <summary>The unit's trend length (weeks, oldest first).</summary>
    public const int TrendWeeks = 4;
    public const int HistogramBuckets = 10;
    public const int MostFailedShown = 5;

    private static IReadOnlyList<AttemptRecord> CountedIn(AreaRecord area, IEnumerable<AttemptRecord> attempts) =>
        attempts.Where(a => a.Area == area.Id && Counted.IsCounted(a)).OrderBy(a => a.EndedUtc).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();

    /// <summary>The area's proficiency at <paramref name="at"/>: the attempts that ended by then, faded to then (the same <see cref="Proficiency.Area"/>).</summary>
    public static double ProficiencyAt(AreaRecord area, IEnumerable<AttemptRecord> attempts, DateTime at) =>
        Proficiency.Area(area, attempts.Where(a => a.EndedUtc <= at), at).Value;

    /// <summary>The proficiency at the end of each of the last <paramref name="weeks"/> weeks (oldest first; the last point is <paramref name="now"/>).</summary>
    public static double[] Weekly(AreaRecord area, IEnumerable<AttemptRecord> attempts, DateTime now, int weeks = SparklineWeeks)
    {
        var all = attempts.ToList();
        var points = new double[weeks];
        for (int i = 0; i < weeks; i++) points[i] = Math.Round(ProficiencyAt(area, all, now.AddDays(-7 * (weeks - 1 - i))), 4);
        return points;
    }

    /// <summary>IA-5 — the chip: <see cref="TraineeFlag.Falling"/> (proficiency now vs <see cref="FallingWeeks"/> weeks ago, needing an attempt by then) wins over <see cref="TraineeFlag.Stalled"/>.</summary>
    public static TraineeFlag Flag(AreaRecord area, IEnumerable<AttemptRecord> attempts, DateTime now)
    {
        var counted = CountedIn(area, attempts);
        if (counted.Count == 0) return TraineeFlag.None;
        DateTime then = now.AddDays(-7 * FallingWeeks);
        if (counted.Any(a => a.EndedUtc <= then) && ProficiencyAt(area, counted, now) - ProficiencyAt(area, counted, then) < FallingDrop) return TraineeFlag.Falling;
        if (counted.Count >= StalledAttempts)
        {
            int n = counted.Count;
            double before = n > StalledAttempts ? ProficiencyAt(area, counted, counted[n - StalledAttempts - 1].EndedUtc) : 0d;
            double after = ProficiencyAt(area, counted, counted[n - 1].EndedUtc);
            if (after - before < StalledMinGain) return TraineeFlag.Stalled;
        }
        return TraineeFlag.None;
    }

    /// <summary>One trainee's row (W1).</summary>
    public static TraineeRow Row(string key, string name, AreaRecord area, IReadOnlyList<AttemptRecord> attempts, IReadOnlyList<ProgressEventRecord> events, DateTime now)
    {
        var mine = attempts.Where(a => a.Area == area.Id).ToList();
        DateTime? last = mine.Count == 0 ? null : mine.Max(a => a.EndedUtc);
        return new TraineeRow(key, name, Levels.Held(area.Id, attempts, events).Level, Math.Round(Proficiency.Area(area, mine, now).Value, 4),
                              Weekly(area, mine, now), last, Flag(area, mine, now));
    }

    /// <summary>The unit (W1): level distribution, mean proficiency and its <see cref="TrendWeeks"/>-week trend over <paramref name="members"/>.</summary>
    public static UnitOverview Overview(string unit, AreaRecord area, IReadOnlyList<(string Key, string Name, AttemptRecord[] Attempts, ProgressEventRecord[] Events)> members, DateTime now)
    {
        var rows = members.Select(m => Row(m.Key, m.Name, area, m.Attempts, m.Events, now)).OrderBy(r => r.Name, StringComparer.Ordinal).ToArray();
        var dist = new Dictionary<int, int>();
        foreach (var r in rows) dist[r.Level] = dist.TryGetValue(r.Level, out int c) ? c + 1 : 1;
        double mean = rows.Length == 0 ? 0 : Math.Round(rows.Average(r => r.Proficiency), 4);
        var trend = new double[TrendWeeks];
        for (int i = 0; i < TrendWeeks; i++)
        {
            DateTime at = now.AddDays(-7 * (TrendWeeks - 1 - i));
            trend[i] = members.Count == 0 ? 0 : Math.Round(members.Average(m => ProficiencyAt(area, m.Attempts.Where(a => a.Area == area.Id), at)), 4);
        }
        return new UnitOverview(unit, area.Id, dist, mean, trend, rows);
    }

    /// <summary>A step's statistics (W4) over <paramref name="attempts"/> (the step's attempts of the trainees in scope) that ended in <c>[from, to]</c>. Only counted attempts (Go / NoGo) count.</summary>
    public static ScenarioStats Stats(string plan, string step, IEnumerable<AttemptRecord> attempts, DateTime from, DateTime to)
    {
        var mine = attempts.Where(a => a.Plan.Id == plan && a.Plan.Step == step && Counted.IsCounted(a) && a.EndedUtc >= from && a.EndedUtc <= to).ToList();
        int go = mine.Count(a => a.Outcome == Outcome.Go);
        var hist = new int[HistogramBuckets];
        foreach (var a in mine)
        {
            double score = a.RootScore ?? (a.Indicators.Length == 0 ? 0 : a.Indicators.Average(i => i.Score));
            hist[Math.Clamp((int)(score * HistogramBuckets), 0, HistogramBuckets - 1)]++;
        }
        var failed = mine.SelectMany(a => a.Indicators).Where(i => i.State != Counted.NotObserved).GroupBy(i => i.Id)
                         .Select(g => new IndicatorFailures(g.Key, g.Count(i => i.State == "Failed"), g.Count()))
                         .Where(f => f.Failed > 0).OrderByDescending(f => f.Failed).ThenBy(f => f.Indicator, StringComparer.Ordinal).Take(MostFailedShown).ToArray();
        var weekly = mine.GroupBy(a => WeekStart(a.EndedUtc)).OrderBy(g => g.Key)
                         .Select(g => new SeriesPoint(g.Key, Math.Round(g.Count(a => a.Outcome == Outcome.Go) / (double)g.Count(), 4))).ToArray();
        return new ScenarioStats(plan, step, mine.Count, mine.Count == 0 ? 0 : Math.Round(go / (double)mine.Count, 4), hist, failed, weekly);
    }

    /// <summary>The Monday 00:00 UTC of the ISO week of <paramref name="utc"/>.</summary>
    public static DateTime WeekStart(DateTime utc)
    {
        var day = utc.Date;
        int back = ((int)day.DayOfWeek + 6) % 7;
        return DateTime.SpecifyKind(day.AddDays(-back), DateTimeKind.Utc);
    }
}
