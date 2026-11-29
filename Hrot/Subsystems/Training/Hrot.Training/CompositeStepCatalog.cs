using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>⭐ §27 HB-4 — the first catalogue that knows the step (or scenario) wins; the header catalogue first, the temporary dev one as the fallback.</summary>
public sealed class CompositeStepCatalog : IStepCatalog
{
    private readonly IStepCatalog[] _parts;
    public CompositeStepCatalog(params IStepCatalog[] parts) => _parts = parts;

    public StepInfo? Step(string plan, string step)
    {
        foreach (var p in _parts) if (p.Step(plan, step) is { } s) return s;
        return null;
    }

    public ScenarioInfo? Scenario(string path)
    {
        foreach (var p in _parts) if (p.Scenario(path) is { } s) return s;
        return null;
    }
}
