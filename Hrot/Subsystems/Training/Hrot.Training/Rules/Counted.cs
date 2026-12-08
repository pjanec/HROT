using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>RE-2: only Go and NoGo count; Aborted and Abandoned count nowhere (§5.6).</summary>
public static class Counted
{
    /// <summary>The <c>IndicatorValue.State</c> of a step that ended before the trainee joined (<c>ObjectiveState.NotObserved</c>).</summary>
    public const string NotObserved = "NotObserved";

    public static bool IsCounted(AttemptRecord a) => a.Outcome is Outcome.Go or Outcome.NoGo && a.Uncounted.Length == 0;   // ⭐ CE-2514 DT4-6 (drone §9.10 DC-6): a Go that does not count (a keyboard run of a stick step) raises nothing

    /// <summary>The mean score of the attempt's indicators that name <paramref name="skill"/>, or null when none does.</summary>
    public static double? SkillScore(AttemptRecord a, string skill)
    {
        double sum = 0; int n = 0;
        foreach (var i in a.Indicators)
            if (i.Skill == skill && i.State != NotObserved) { sum += i.Score; n++; }   // ⭐ CE-4744 L-1: a step that ended before he joined is left out of the denominator
        return n == 0 ? null : sum / n;
    }
}
