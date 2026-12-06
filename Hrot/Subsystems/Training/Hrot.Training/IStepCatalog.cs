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
}

/// <summary>Rails and the dev seed, until CE-4725's header catalogue.</summary>
public sealed class InMemoryStepCatalog : IStepCatalog
{
    private readonly Dictionary<(string, string), StepInfo> _steps = new();
    private readonly Dictionary<string, ScenarioInfo> _scenarios = new();

    public InMemoryStepCatalog Add(StepInfo step) { _steps[(step.Plan, step.Step)] = step; return this; }
    public InMemoryStepCatalog Add(ScenarioInfo scenario) { _scenarios[scenario.Path] = scenario; return this; }

    public StepInfo? Step(string plan, string step) => _steps.TryGetValue((plan, step), out var s) ? s : null;
    public ScenarioInfo? Scenario(string path) => _scenarios.TryGetValue(path, out var s) ? s : null;
}
