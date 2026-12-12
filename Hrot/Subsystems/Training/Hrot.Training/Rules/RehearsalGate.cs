using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>Open, or gated with when it opens, how many training runs are still owed, and the sentence the screen shows.</summary>
public sealed record GateState(bool Open, DateTime? OpensUtc, int TrainingOwed, string Sentence);

/// <summary>§5.4 / RE-5 — may a rehearsal step be taken now?</summary>
public static class RehearsalGate
{
    public static GateState State(AreaParams p, IEnumerable<AttemptRecord> attempts, IEnumerable<ProgressEventRecord> events, StepInfo step, DateTime now)
    {
        var mine = attempts.Where(a => a.Area == step.Area && a.Level == step.Level).ToList();
        var lastNoGo = mine.Where(a => a.Outcome == Outcome.NoGo && string.Equals(a.Kind, "rehearsal", StringComparison.OrdinalIgnoreCase))
                           .OrderBy(a => a.EndedUtc).LastOrDefault();
        if (lastNoGo is null) return new GateState(true, null, 0, "rehearsal open");

        DateTime opens = lastNoGo.EndedUtc.AddHours(p.RehearsalCooldownHours);
        int done = mine.Count(a => Counted.IsCounted(a) && string.Equals(a.Kind, "training", StringComparison.OrdinalIgnoreCase) && a.StartedUtc > lastNoGo.EndedUtc);
        int owed = Math.Max(0, p.RetrainingRuns - done);

        bool released = events.Any(e => e.Kind == "release" && e.Utc > lastNoGo.EndedUtc && EventPayload.Str(e, "step") == step.Step
                                       && (EventPayload.Str(e, "plan") is not { } named || named == step.Plan));   // ⭐ CE-3567 PE-14 — a release that names its plan opens THAT plan's step
        if (released || (now >= opens && owed == 0)) return new GateState(true, opens, 0, "rehearsal open");

        var parts = new List<string>();
        if (now < opens) parts.Add("rehearsal opens in " + Remaining(opens - now));
        if (owed > 0) parts.Add(owed.ToString(CultureInfo.InvariantCulture) + " more training run" + (owed == 1 ? "" : "s"));
        return new GateState(false, opens, owed, string.Join(" · ", parts));
    }

    private static string Remaining(TimeSpan left) =>
        left.TotalHours >= 1
            ? ((int)Math.Ceiling(left.TotalHours)).ToString(CultureInfo.InvariantCulture) + " h"
            : ((int)Math.Ceiling(left.TotalMinutes)).ToString(CultureInfo.InvariantCulture) + " min";
}
