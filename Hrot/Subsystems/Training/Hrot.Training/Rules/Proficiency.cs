using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>A skill's proficiency, or the area's: the value, what is still untrained, and the band.</summary>
public sealed record AreaProficiency(double Value, Dictionary<string, double> Skills, string[] Untrained, Readiness Readiness);

/// <summary>§5.2 — pure: the attempts and <c>now</c> are arguments (RE-1).</summary>
public static class Proficiency
{
    /// <summary>
    /// EWMA (α from the area) over the counted attempts that name the skill, in StartedUtc order, faded by <c>0.5 ^ (days since the last of them / fadeHalfLifeDays)</c>.
    /// Null = untrained (absent, not 0). <paramref name="attempts"/> must be the trainee's attempts of the skill's area.
    /// </summary>
    public static double? Skill(AreaParams p, IEnumerable<AttemptRecord> attempts, string skill, DateTime now)
    {
        double? value = null; DateTime last = default;
        foreach (var a in attempts.Where(Counted.IsCounted).OrderBy(a => a.StartedUtc).ThenBy(a => a.Id, StringComparer.Ordinal))
        {
            double? s = Counted.SkillScore(a, skill);
            if (s is null) continue;
            value = value is null ? s : p.Alpha * s.Value + (1 - p.Alpha) * value.Value;
            last = a.EndedUtc;
        }
        if (value is null) return null;
        double days = Math.Max(0, (now - last).TotalDays);
        return value.Value * Math.Pow(0.5, days / p.FadeHalfLifeDays);
    }

    /// <summary>The mean of the trained skills; the untrained ones are listed, never counted as 0.</summary>
    public static AreaProficiency Area(AreaRecord area, IEnumerable<AttemptRecord> attempts, DateTime now)
    {
        var mine = attempts.Where(a => a.Area == area.Id).ToList();
        var skills = new Dictionary<string, double>(); var untrained = new List<string>();
        foreach (var s in area.Skills)
        {
            double? v = Skill(area.Params, mine, s.Id, now);
            if (v is null) untrained.Add(s.Id); else skills[s.Id] = v.Value;
        }
        double value = skills.Count == 0 ? 0 : skills.Values.Average();
        return new AreaProficiency(value, skills, untrained.ToArray(), skills.Count == 0 ? Readiness.NotYet : Band(value, area.Params));
    }

    public static Readiness Band(double value, AreaParams p) =>
        value >= p.Ready ? Readiness.Ready : value >= p.Nearly ? Readiness.Nearly : Readiness.NotYet;

    /// <summary>"0.82" — invariant, never "0,82" (RE-9).</summary>
    public static string Fmt(double v) => v.ToString("0.00", CultureInfo.InvariantCulture);
}
