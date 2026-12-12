using System.Globalization;
using Hrot.Training.Contracts;

namespace Hrot.Training.Rules;

/// <summary>
/// ⭐ CE-3567 PE-4 (DESIGN_Training_Data_And_Rules §50) — THE plan check: one pure function used by the plans grid, the editor and Publish alike, so a seeded or hand-placed bad file is visible before a trainee hits it.
/// ERRORS (they refuse Publish): ids empty / unsafe / duplicated (plan, part, step); a step with neither or both of <c>scenario</c> and <c>run</c> (and a run with neither or both of scenario and episode); a scenario,
/// course or host path the catalogue's <see cref="IStepCatalog.Content"/> does not hold (⛔ through the INTERFACE only — the production catalogue is a composite); an unlock <see cref="UnlockParser"/> refuses (the SAME parser the
/// offer uses); a clause naming a step or part the plan lacks (<c>stepPassed</c>, <c>skillsOf</c>, <c>partComplete</c>); <c>levelHeld</c> / <c>skills</c> naming an area, level or skill the definitions lack; recommend values outside their sets.
/// WARNINGS: a step the published plan has attempts for that this version removes or renames; a step that trains no skills (an episode step whose course names no evaluation library: <c>skillsOf</c> never opens).
/// </summary>
public static class PlanCheck
{
    public static readonly string[] Policies = { "weakest-skill", "in-order" };
    public static readonly string[] RehearsalWhen = { "ready", "nearly", "unlocked" };

    /// <param name="published">The published version the plan is an edit of (null = none, or checking the published plan itself): the removal warnings compare against it.</param>
    /// <param name="attemptsByStep">Attempts (and trainees) per step id of the published plan; null = none known.</param>
    public static PlanProblem[] Check(PlanRecord plan, IStepCatalog catalogue, AreasRecord areas, IReadOnlyDictionary<string, StepUse>? attemptsByStep = null, PlanRecord? published = null)
    {
        var list = new List<PlanProblem>();
        void Err(string where, string text) => list.Add(new PlanProblem(PlanProblem.Error, where, text));
        void Warn(string where, string text) => list.Add(new PlanProblem(PlanProblem.Warning, where, text));

        if (!SafeKey.IsSafe(plan.Id)) Err("", $"The plan id '{plan.Id}' is empty or not safe (no separators, no leading dot).");

        var content = catalogue.Content();
        var scenarios = content.Where(c => c.Kind == "scenario").ToDictionary(c => c.Path, StringComparer.Ordinal);
        var courses = content.Where(c => c.Kind == "course").ToDictionary(c => c.Path, StringComparer.Ordinal);

        var partIds = new HashSet<string>(StringComparer.Ordinal); var stepIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var part in plan.Parts)
        {
            if (!SafeKey.IsSafe(part.Id)) Err(part.Id, $"The part id '{part.Id}' is empty or not safe.");
            else if (!partIds.Add(part.Id)) Err(part.Id, $"The part id '{part.Id}' is used twice.");
            foreach (var step in part.Steps)
            {
                if (!SafeKey.IsSafe(step.Id)) Err(step.Id, $"The step id '{step.Id}' is empty or not safe.");
                else if (!stepIds.Add(step.Id)) Err(step.Id, $"The step id '{step.Id}' is used twice.");
            }
        }

        // the recommend block (§13)
        if (plan.Recommend is { } r)
        {
            if (!Policies.Contains(r.Policy)) Err("", $"The recommend policy '{r.Policy}' is not one of {string.Join(", ", Policies)}.");
            if (!RehearsalWhen.Contains(r.RehearsalWhen)) Err("", $"The rehearsal-when '{r.RehearsalWhen}' is not one of {string.Join(", ", RehearsalWhen)}.");
            if (r.MaxSuggestions < 0) Err("", "Suggest cannot be negative.");
            if (r.StaleDays < 0) Err("", "Stale days cannot be negative.");
        }

        foreach (var part in plan.Parts)
        {
            ClauseCheck(part.Unlock, part.Id, "part unlock", stepIds, partIds, areas, list);
            foreach (var step in part.Steps)
            {
                StepContent(step, scenarios, courses, Err, Warn);
                ClauseCheck(step.Unlock, step.Id, "unlock", stepIds, partIds, areas, list);
            }
        }

        // a step the published plan has attempts for that this version no longer has (removed, or its id changed)
        if (published is not null && attemptsByStep is not null)
            foreach (var old in published.Parts.SelectMany(p => p.Steps))
                if (!stepIds.Contains(old.Id) && attemptsByStep.TryGetValue(old.Id, out var use) && use.Attempts > 0)
                    Warn(old.Id, $"Removing {old.Id} drops {I(use.Attempts)} attempts of {I(use.Trainees)} trainees from their progress.");

        return list.ToArray();
    }

    private static void StepContent(PlanStep step, Dictionary<string, ContentEntry> scenarios, Dictionary<string, ContentEntry> courses, Action<string, string> err, Action<string, string> warn)
    {
        string id = step.Id;
        bool plain = !string.IsNullOrEmpty(step.Scenario), run = step.Run is not null && (!string.IsNullOrEmpty(step.Run.Scenario) || !string.IsNullOrEmpty(step.Run.Episode));
        if (plain == run) { err(id, plain ? "The step names both a scenario and a run: give one." : "The step runs nothing: name a scenario or a course."); return; }
        if (plain) { Scenario(id, step.Scenario!, "scenario", scenarios, err); return; }

        var rn = step.Run!;
        bool hasScenario = !string.IsNullOrEmpty(rn.Scenario), hasEpisode = !string.IsNullOrEmpty(rn.Episode);
        if (hasScenario == hasEpisode) { err(id, "The run names both a scenario and a course: give one."); return; }
        if (hasScenario) { Scenario(id, rn.Scenario!, "scenario", scenarios, err); return; }

        if (!courses.TryGetValue(rn.Episode!, out var course)) err(id, $"course {rn.Episode} was not found.");
        else
        {
            if (course.Problem is not null) err(id, $"course {rn.Episode} cannot be read: {course.Problem}");
            else if (course.Skills.Length == 0) warn(id, $"course {rn.Episode} names no evaluation library with indicators: it trains no skills, so a skillsOf rule on it never opens.");
        }
        if (!string.IsNullOrEmpty(rn.Host)) Scenario(id, rn.Host!, "host", scenarios, err);
        else if (course is null || course.Host is null) err(id, $"course {rn.Episode} needs a host scenario.");
    }

    private static void Scenario(string id, string path, string what, Dictionary<string, ContentEntry> scenarios, Action<string, string> err)
    {
        if (!scenarios.TryGetValue(path, out var e)) err(id, $"{what} {path} was not found.");
        else if (e.Problem is not null) err(id, $"{what} {path} cannot be read: {e.Problem}");
    }

    private static void ClauseCheck(System.Text.Json.JsonElement? unlock, string where, string label, HashSet<string> stepIds, HashSet<string> partIds, AreasRecord areas, List<PlanProblem> list)
    {
        var parsed = UnlockParser.ParseOptional(unlock);
        if (!parsed.Ok) { list.Add(new PlanProblem(PlanProblem.Error, where, $"{label}: {parsed.Refusal!.Message}")); return; }
        Walk(parsed.Value!);

        void E(string text) => list.Add(new PlanProblem(PlanProblem.Error, where, $"{label}: {text}"));
        void Walk(UnlockClause c)
        {
            switch (c)
            {
                case StepPassed sp when !stepIds.Contains(sp.Step): E($"stepPassed names {sp.Step}, which is not in this plan."); break;
                case PartComplete pc when !partIds.Contains(pc.Part): E($"partComplete names {pc.Part}, which is not in this plan."); break;
                case LevelHeld lh:
                    var area = areas.Areas.FirstOrDefault(a => a.Id == lh.Area);
                    if (area is null) E($"levelHeld names the area {lh.Area}, which the definitions lack.");
                    else if (area.Levels.All(l => l.Level != lh.Level)) E($"levelHeld names level {I(lh.Level)}, which area {lh.Area} lacks.");
                    break;
                case ProficiencyAtLeast pr:
                    if (pr.SkillsOf is not null && !stepIds.Contains(pr.SkillsOf)) E($"skillsOf names {pr.SkillsOf}, which is not in this plan.");
                    foreach (string skill in pr.Skills)
                        if (!areas.Areas.Any(a => a.Skills.Any(k => k.Id == skill))) E($"skills names {skill}, which the definitions lack.");
                    break;
                case AllOf all: foreach (var x in all.Clauses) Walk(x); break;
                case AnyOf any: foreach (var x in any.Clauses) Walk(x); break;
            }
        }
    }

    private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
}
