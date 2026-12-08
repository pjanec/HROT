using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>Everything a rule may read: the plan, the catalogue of its steps, the definitions, the trainee's history, and <c>now</c> (RE-1).</summary>
public sealed record RuleContext(PlanRecord Plan, StepInfo[] Steps, AreasRecord Areas, AttemptRecord[] Attempts, ProgressEventRecord[] Events, DateTime Now)
{
    public StepInfo? StepOf(string step) => Steps.FirstOrDefault(s => s.Plan == Plan.Id && s.Step == step);

    public AreaRecord AreaOf(string id) => Areas.Areas.FirstOrDefault(a => a.Id == id) ?? new AreaRecord { Id = id, Name = id };

    public AttemptRecord[] AttemptsOf(string area) => Attempts.Where(a => a.Area == area).ToArray();

    public bool Passed(string step) => Attempts.Any(a => a.Plan.Id == Plan.Id && a.Plan.Step == step && Counted.IsCounted(a) && a.Outcome == Outcome.Go);   // ⭐ CE-2515 C DC-6: the one rule that read Go directly — an uncounted Go does not pass a step
}

/// <summary>A clause's answer, with the sentence that says why not (empty when met).</summary>
public readonly record struct UnlockResult(bool Met, string Reason);

/// <summary>One step of the offer: open (unlocked and not gated), locked, or gated, and why.</summary>
public sealed record StepState(string Step, bool Unlocked, bool Gated, bool Passed, string? Reason, DateTime? OpensUtc = null)
{
    public bool Open => Unlocked && !Gated;
}

public sealed record Recommendation(string Step, string Reason);

public sealed record RuleOffer(StepState[] Steps, Recommendation[] Recommended, bool Guided);
