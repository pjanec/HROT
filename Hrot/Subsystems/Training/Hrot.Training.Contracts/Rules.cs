namespace Hrot.Training.Contracts;

public enum Readiness { NotYet, Nearly, Ready }

/// <summary>
/// What the rules need to know about a plan step from the scenario / course catalogue (§20, G-2): the step's training block, resolved by the service.
/// Contracts, because the service's catalogue and the web app's DTOs name the same shape.
/// </summary>
public sealed record StepInfo(string Plan, string Step, string Area, int Level, string Kind, string[] Skills)
{
    public bool IsRehearsal => string.Equals(Kind, "rehearsal", StringComparison.OrdinalIgnoreCase);
    /// <summary>⭐ CE-2514 — the scenario header's <c>training.mode</c> (lower-cased; <c>""</c> when absent or unknown, e.g. a course step): <c>"manual"</c> = flown in the manual (ATTI) mode.</summary>
    public string Mode { get; init; } = "";
}
