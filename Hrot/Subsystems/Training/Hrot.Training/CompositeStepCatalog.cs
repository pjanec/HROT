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

    /// <summary>⭐ CE-3567 PE-5 — the parts' content unioned by path, the FIRST part that lists a path wins (as <see cref="Step"/> / <see cref="Scenario"/>).</summary>
    public ContentEntry[] Content()
    {
        var seen = new Dictionary<string, ContentEntry>(StringComparer.Ordinal);
        foreach (var p in _parts)
            foreach (var e in p.Content())
                seen.TryAdd(e.Kind + ":" + e.Path, e);
        return seen.Values.OrderBy(e => e.Path, StringComparer.Ordinal).ThenBy(e => e.Kind, StringComparer.Ordinal).ToArray();
    }
}
