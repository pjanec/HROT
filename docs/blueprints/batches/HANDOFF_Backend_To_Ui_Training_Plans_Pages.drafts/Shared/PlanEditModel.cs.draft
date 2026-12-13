using System.Text.Json;
using Hrot.Training.Contracts;

namespace Hrot.Training.Web.Shared;

public sealed class EditStep
{
    public string Id { get; set; } = "";
    /// <summary><c>scenario</c> or <c>course</c> (a <see cref="PlanRun.Episode"/>).</summary>
    public string Kind { get; set; } = "scenario";
    public string Path { get; set; } = "";
    public string Host { get; set; } = "";
    public JsonElement? Args { get; set; }
    public bool NeedsSticks { get; set; }
    public RuleSet Rule { get; set; } = new();
}

public sealed class EditPart
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public RuleSet Rule { get; set; } = new();
    public List<EditStep> Steps { get; } = new();
}

/// <summary>
/// ⭐ CE-3567 (§50 W6) — the editor's WORKING COPY of a plan: mutable, so the form can bind it, and converted to and from the one <see cref="PlanRecord"/> (no second plan model). <see cref="ToRecord"/> names every
/// unlock text that is not JSON instead of writing it.
/// </summary>
public sealed class EditPlan
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Policy { get; set; } = "in-order";
    public string RehearsalWhen { get; set; } = "ready";
    public int Suggest { get; set; } = 3;
    public int StaleDays { get; set; } = 21;
    public bool Guided { get; set; }
    public List<EditPart> Parts { get; } = new();

    public static EditPlan From(PlanRecord p)
    {
        var e = new EditPlan { Id = p.Id, Name = p.Name, Guided = p.Guided };
        var r = p.Recommend ?? new RecommendSettings();
        (e.Policy, e.RehearsalWhen, e.Suggest, e.StaleDays) = (r.Policy, r.RehearsalWhen, r.MaxSuggestions, r.StaleDays);
        foreach (var part in p.Parts)
        {
            var ep = new EditPart { Id = part.Id, Name = part.Name, Rule = RuleSet.From(part.Unlock) };
            foreach (var s in part.Steps)
            {
                bool course = !string.IsNullOrEmpty(s.Run?.Episode);
                ep.Steps.Add(new EditStep
                {
                    Id = s.Id, Kind = course ? "course" : "scenario", Path = (course ? s.Run!.Episode : s.Run?.Scenario ?? s.Scenario) ?? "",
                    Host = s.Run?.Host ?? "", Args = s.Run?.Args, NeedsSticks = s.NeedsSticks, Rule = RuleSet.From(s.Unlock),
                });
            }
            e.Parts.Add(ep);
        }
        return e;
    }

    /// <summary>The record to save (the draft's version is the store's to set) and the unlock texts that are not valid JSON ("where: …").</summary>
    public (PlanRecord Record, string[] Problems) ToRecord()
    {
        var problems = new List<string>();
        JsonElement? Unlock(RuleSet r, string where)
        {
            if (r.TryParse(out var c)) return c;
            problems.Add($"{where}: the unlock is not valid JSON.");
            return null;
        }
        var parts = Parts.Select(p => new PlanPart
        {
            Id = p.Id, Name = p.Name, Unlock = Unlock(p.Rule, "part " + p.Id),
            Steps = p.Steps.Select(s => new PlanStep
            {
                Id = s.Id, Unlock = Unlock(s.Rule, s.Id), NeedsSticks = s.NeedsSticks,
                Run = s.Kind == "course" ? new PlanRun { Episode = s.Path, Host = s.Host.Length == 0 ? null : s.Host, Args = s.Args } : new PlanRun { Scenario = s.Path, Host = s.Host.Length == 0 ? null : s.Host, Args = s.Args },
            }).ToArray(),
        }).ToArray();
        return (new PlanRecord { Id = Id, Name = Name, Guided = Guided, Recommend = new RecommendSettings { Policy = Policy, RehearsalWhen = RehearsalWhen, MaxSuggestions = Suggest, StaleDays = StaleDays }, Parts = parts }, problems.ToArray());
    }

    /// <summary>The next free id of the form <c>prefix-n</c> (a new part "p3", a new step "S-5").</summary>
    public string FreeId(string prefix, IEnumerable<string> taken)
    {
        var set = new HashSet<string>(taken, StringComparer.Ordinal);
        for (int n = 1; ; n++) { string id = prefix + n.ToString(System.Globalization.CultureInfo.InvariantCulture); if (!set.Contains(id)) return id; }
    }

    public IEnumerable<EditStep> AllSteps => Parts.SelectMany(p => p.Steps);
}
