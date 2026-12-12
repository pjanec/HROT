using Hrot.Training.Contracts;

namespace Hrot.Training;

/// <summary>What the briefing shows about a runnable (a scenario or a course) — from its header's training block (CE-4725 builds the reader).</summary>
public sealed record ScenarioInfo(string Path, string Title, string What, string Rules, IndicatorInfo[] Indicators, int TrainingVersion, string ContentHash);

/// <summary>
/// §23 SV-7 / G-2 — the service cannot read from its own store what a plan step TRAINS (area, level, kind, skills) or what to brief; it asks here.
/// CE-4725 adds the form that reads scenario headers and evaluation macros.
/// </summary>
public interface IStepCatalog
{
    StepInfo? Step(string plan, string step);
    ScenarioInfo? Scenario(string path);
    /// <summary>⭐ CE-3567 PE-5 — the training CONTENT: every scenario with a <c>training</c> block and every course with a per-trainee evaluation (what a plan step may name; the plan check and the editor's picker read it).
    /// ⛔ Through the interface only: a composite unions its parts, so a check never downcasts to one catalogue.</summary>
    ContentEntry[] Content();
}

/// <summary>Rails and the dev seed, until CE-4725's header catalogue.</summary>
public sealed class InMemoryStepCatalog : IStepCatalog
{
    private readonly Dictionary<(string, string), StepInfo> _steps = new();
    private readonly Dictionary<string, ScenarioInfo> _scenarios = new();
    private readonly Dictionary<string, ContentEntry> _content = new(StringComparer.Ordinal);

    public InMemoryStepCatalog Add(StepInfo step) { _steps[(step.Plan, step.Step)] = step; return this; }
    public InMemoryStepCatalog Add(ScenarioInfo scenario) { _scenarios[scenario.Path] = scenario; return this; }

    /// <summary>⭐ CE-3567 — a content entry (rails, the dev seed); a scenario added with <see cref="Add(ScenarioInfo)"/> and no entry of its own is listed from its info (area / level unknown).</summary>
    public InMemoryStepCatalog Add(ContentEntry entry) { _content[entry.Path] = entry; return this; }

    public ContentEntry[] Content()
    {
        var all = new Dictionary<string, ContentEntry>(_content, StringComparer.Ordinal);
        foreach (var sc in _scenarios.Values)
            if (!all.ContainsKey(sc.Path))
                all[sc.Path] = new ContentEntry("scenario", sc.Path, sc.Title, "", 0, "training", Array.Empty<string>(), sc.What, "", null);
        return all.Values.OrderBy(e => e.Path, StringComparer.Ordinal).ToArray();
    }

    public StepInfo? Step(string plan, string step) => _steps.TryGetValue((plan, step), out var s) ? s : null;
    public ScenarioInfo? Scenario(string path) => _scenarios.TryGetValue(path, out var s) ? s : null;
}
