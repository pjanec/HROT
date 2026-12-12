using Hrot.Training.Contracts;
using Hrot.Training.Rules;

namespace Hrot.Training.Tests;

/// <summary>
/// ⭐ CE-3567 PE-4 (DESIGN_Training_Data_And_Rules §50) — the ONE plan check, pure: one rail per error and per warning, plus the seeded plans.
/// 🔴 Red-proofs (compile): each row's check removed from <c>PlanCheck</c> ⇒ its rail red (the rail names the sentence it expects).
/// </summary>
public class PlanCheckRails
{
    private static InMemoryStepCatalog Content() => new InMemoryStepCatalog()
        .Add(new ContentEntry("scenario", "training/navigation/nav-n1", "N-1", "navigation", 1, "training", new[] { "navigation.route" }, "walk", "go", null))
        .Add(new ContentEntry("scenario", "rehearsal/navigation/nav-n2", "N-2", "navigation", 1, "rehearsal", new[] { "navigation.route" }, "walk", "go", null))
        .Add(new ContentEntry("scenario", "ranges/flat", "Flat range", "marksmanship", 1, "training", Array.Empty<string>(), "host", "", null))
        .Add(new ContentEntry("scenario", "bad/header", "bad", "", 0, "training", Array.Empty<string>(), "", "", null, "bad/header: training.area is required."))
        .Add(new ContentEntry("course", "courses/field-fire", "Field fire", "marksmanship", 1, "training", new[] { "navigation.route" }, "fire", "go", "ranges/flat"))
        .Add(new ContentEntry("course", "courses/no-skills", "No skills", "marksmanship", 1, "training", Array.Empty<string>(), "x", "", null))
        .Add(new ContentEntry("course", "courses/no-host", "No host", "marksmanship", 1, "training", new[] { "navigation.route" }, "x", "", null));

    private static AreasRecord Areas() => new() { Areas = new[] { RulesKit.Area() } };

    private static PlanStep Sc(string id, string path, string unlock = """{ "always": true }""") => new() { Id = id, Run = new PlanRun { Scenario = path }, Unlock = Samples.Json(unlock) };
    private static PlanRecord Plan(params PlanStep[] steps) => new()
    {
        Id = "p1", Version = 1, Name = "P",
        Parts = new[] { new PlanPart { Id = "a", Name = "A", Unlock = Samples.Json("""{ "always": true }"""), Steps = steps } },
    };

    private static PlanProblem[] Run(PlanRecord p, IStepCatalog? c = null, IReadOnlyDictionary<string, StepUse>? uses = null, PlanRecord? published = null) =>
        PlanCheck.Check(p, c ?? Content(), Areas(), uses, published);

    private static void HasError(PlanProblem[] ps, string where, string contains) =>
        Assert.Contains(ps, p => p.IsError && p.Where == where && p.Text.Contains(contains, StringComparison.Ordinal));

    [Fact]
    public void PlanCheck_AValidPlan_HasNoProblems()
    {
        var p = Plan(Sc("N-1", "training/navigation/nav-n1"),
                     Sc("N-2", "rehearsal/navigation/nav-n2", """{ "anyOf": [ { "proficiency": { "skillsOf": "N-1", "atLeast": "ready" } }, { "released": true }, { "levelHeld": { "area": "navigation", "level": 1 } } ] }"""),
                     new PlanStep { Id = "M-1", Run = new PlanRun { Episode = "courses/field-fire", Host = "ranges/flat" }, Unlock = Samples.Json("""{ "stepPassed": "N-1" }""") });
        Assert.Empty(Run(p));
    }

    [Fact]
    public void PlanCheck_Ids_EmptyUnsafeDuplicated()
    {
        var p = Plan(Sc("N-1", "training/navigation/nav-n1"), Sc("N-1", "training/navigation/nav-n1"), Sc("", "training/navigation/nav-n1"), Sc("a/b", "training/navigation/nav-n1")) with { Id = "../x" };
        p = p with { Parts = p.Parts.Append(new PlanPart { Id = "a", Name = "dup", Steps = Array.Empty<PlanStep>() }).Append(new PlanPart { Id = "", Name = "empty" }).ToArray() };
        var ps = Run(p);
        HasError(ps, "", "plan id");
        HasError(ps, "N-1", "used twice");
        HasError(ps, "", "step id '' is empty or not safe");
        HasError(ps, "a/b", "not safe");
        HasError(ps, "a", "part id 'a' is used twice");
        HasError(ps, "", "part id '' is empty or not safe");
    }

    [Fact]
    public void PlanCheck_Step_NeedsExactlyOneOfScenarioAndRun()
    {
        var neither = new PlanStep { Id = "S-0" };
        var both = new PlanStep { Id = "S-1", Scenario = "training/navigation/nav-n1", Run = new PlanRun { Scenario = "training/navigation/nav-n1" } };
        var runBoth = new PlanStep { Id = "S-2", Run = new PlanRun { Scenario = "training/navigation/nav-n1", Episode = "courses/field-fire" } };
        var plain = new PlanStep { Id = "S-3", Scenario = "training/navigation/nav-n1" };   // the §4.2 plain form is fine
        var ps = Run(Plan(neither, both, runBoth, plain));
        HasError(ps, "S-0", "runs nothing");
        HasError(ps, "S-1", "both a scenario and a run");
        HasError(ps, "S-2", "both a scenario and a course");
        Assert.DoesNotContain(ps, p => p.Where == "S-3");
    }

    [Fact]
    public void PlanCheck_ContentPaths_MustBeInTheCatalogue()
    {
        var ps = Run(Plan(Sc("S-1", "training/navigation/missing"),
                          new PlanStep { Id = "S-2", Run = new PlanRun { Episode = "courses/missing", Host = "ranges/flat" } },
                          new PlanStep { Id = "S-3", Run = new PlanRun { Episode = "courses/field-fire", Host = "ranges/missing" } },
                          Sc("S-4", "bad/header"),
                          new PlanStep { Id = "S-5", Run = new PlanRun { Episode = "courses/no-host" } }));
        HasError(ps, "S-1", "scenario training/navigation/missing was not found");
        HasError(ps, "S-2", "course courses/missing was not found");
        HasError(ps, "S-3", "host ranges/missing was not found");
        HasError(ps, "S-4", "cannot be read: bad/header: training.area is required.");
        HasError(ps, "S-5", "needs a host");
    }

    [Fact]
    public void PlanCheck_Unlock_RefusedByTheOffersParser()
    {
        var ps = Run(Plan(Sc("N-1", "training/navigation/nav-n1", """{ "sometimes": true }"""), Sc("N-2", "training/navigation/nav-n1", """{ "stepPassed": 4 }""")));
        HasError(ps, "N-1", "unknown clause 'sometimes'");
        HasError(ps, "N-2", "a step id (string) is expected");
        var part = Plan(Sc("N-1", "training/navigation/nav-n1"));
        part = part with { Parts = new[] { part.Parts[0] with { Unlock = Samples.Json("""{ "always": false }""") } } };
        HasError(Run(part), "a", "part unlock: ");
    }

    [Fact]
    public void PlanCheck_Unlock_NamesAStepOrPartTheMissing()
    {
        var ps = Run(Plan(Sc("N-1", "training/navigation/nav-n1", """{ "allOf": [ { "stepPassed": "N-9" }, { "partComplete": "zz" }, { "proficiency": { "skillsOf": "N-8", "atLeast": "ready" } } ] }""")));
        HasError(ps, "N-1", "stepPassed names N-9, which is not in this plan");
        HasError(ps, "N-1", "partComplete names zz, which is not in this plan");
        HasError(ps, "N-1", "skillsOf names N-8, which is not in this plan");
        Assert.Empty(Run(Plan(Sc("N-1", "training/navigation/nav-n1"), Sc("N-2", "training/navigation/nav-n1", """{ "partComplete": "a" }"""))));   // a part of this plan
    }

    [Fact]
    public void PlanCheck_Unlock_AnAreaLevelOrSkillTheDefinitionsLack()
    {
        var ps = Run(Plan(Sc("N-1", "training/navigation/nav-n1", """{ "anyOf": [ { "levelHeld": { "area": "swimming", "level": 1 } }, { "levelHeld": { "area": "navigation", "level": 9 } }, { "proficiency": { "skills": ["navigation.route", "nav.nope"], "atLeast": 0.5 } } ] }""")));
        HasError(ps, "N-1", "area swimming, which the definitions lack");
        HasError(ps, "N-1", "level 9, which area navigation lacks");
        HasError(ps, "N-1", "skills names nav.nope, which the definitions lack");
        Assert.Equal(3, ps.Count(p => p.IsError));   // navigation.route is known: no row for it
    }

    [Fact]
    public void PlanCheck_Recommend_OutsideItsSets()
    {
        var bad = Plan(Sc("N-1", "training/navigation/nav-n1")) with { Recommend = new RecommendSettings { Policy = "random", RehearsalWhen = "never", MaxSuggestions = -1, StaleDays = -2 } };
        var ps = Run(bad);
        HasError(ps, "", "recommend policy 'random'");
        HasError(ps, "", "rehearsal-when 'never'");
        HasError(ps, "", "Suggest cannot be negative");
        HasError(ps, "", "Stale days cannot be negative");
        Assert.Empty(Run(Plan(Sc("N-1", "training/navigation/nav-n1")) with { Recommend = new RecommendSettings { Policy = "in-order", RehearsalWhen = "unlocked", MaxSuggestions = 0 } }));
    }

    [Fact]
    public void PlanCheck_Warning_AStepWithAttemptsRemovedOrRenamed()
    {
        var published = Plan(Sc("N-1", "training/navigation/nav-n1"), Sc("N-2", "rehearsal/navigation/nav-n2"), Sc("N-3", "training/navigation/nav-n1"));
        var uses = new Dictionary<string, StepUse> { ["N-1"] = new("N-1", 4, 2), ["N-2"] = new("N-2", 12, 9) };
        var draft = Plan(Sc("N-1", "training/navigation/nav-n1"), Sc("N-2b", "rehearsal/navigation/nav-n2"));   // N-2 renamed, N-3 removed (no attempts)
        var ps = Run(draft, uses: uses, published: published);
        Assert.Equal(new[] { "Removing N-2 drops 12 attempts of 9 trainees from their progress." }, ps.Where(p => !p.IsError).Select(p => p.Text).ToArray());
        Assert.Empty(ps.Where(p => p.IsError));                                    // a warning never blocks
        Assert.Empty(Run(published, uses: uses));                                  // the published plan itself: nothing removed
        Assert.Empty(Run(draft, uses: null, published: published));                // no usage known ⇒ no claim
    }

    [Fact]
    public void PlanCheck_Warning_ACourseThatTrainsNoSkills()
    {
        var ps = Run(Plan(new PlanStep { Id = "M-1", Run = new PlanRun { Episode = "courses/no-skills", Host = "ranges/flat" } }));
        var w = Assert.Single(ps);
        Assert.False(w.IsError); Assert.Equal("M-1", w.Where); Assert.Contains("trains no skills", w.Text);
    }

    /// <summary>⭐ PE-5 — the check works through the INTERFACE: the composite production hands the service (the first part that lists a path wins).</summary>
    [Fact]
    public void PlanCheck_WorksThroughAComposite()
    {
        var a = new InMemoryStepCatalog().Add(new ContentEntry("scenario", "training/navigation/nav-n1", "from a", "navigation", 1, "training", new[] { "navigation.route" }, "", "", null));
        var b = new InMemoryStepCatalog().Add(new ContentEntry("scenario", "rehearsal/navigation/nav-n2", "from b", "navigation", 1, "rehearsal", new[] { "navigation.route" }, "", "", null))
                                         .Add(new ContentEntry("scenario", "training/navigation/nav-n1", "from b too", "x", 9, "training", Array.Empty<string>(), "", "", null));
        var composite = new CompositeStepCatalog(a, b);
        Assert.Equal(new[] { "from a", "from b" }, composite.Content().Select(e => e.Title).OrderBy(x => x, StringComparer.Ordinal).ToArray());
        Assert.Empty(Run(Plan(Sc("N-1", "training/navigation/nav-n1"), Sc("N-2", "rehearsal/navigation/nav-n2")), composite));
    }

    /// <summary>The seeded plans (<c>training/plans/*.json</c>) pass the check over the REAL scenarios and macros — a seeded plan that fails is a finding, never a weakened check.</summary>
    [Fact]
    public void PlanCheck_AllSeededPlansPass()
    {
        string? repo = AppContext.BaseDirectory;
        while (repo is not null && !File.Exists(Path.Combine(repo, "HROT.sln"))) repo = Path.GetDirectoryName(repo);
        var catalogue = new HeaderStepCatalog(Path.Combine(repo!, "scenarios"), Path.Combine(repo!, "macros"));
        var areas = TrainingJson.FromBytes<AreasRecord>(File.ReadAllBytes(Path.Combine(repo!, "training", "areas.json")))!;
        var files = Directory.GetFiles(Path.Combine(repo!, "training", "plans"), "*.json");
        Assert.True(files.Length >= 11);
        var failures = new List<string>();
        foreach (string f in files)
        {
            var plan = TrainingJson.FromBytes<PlanRecord>(File.ReadAllBytes(f))!;
            foreach (var p in PlanCheck.Check(plan, catalogue, areas)) failures.Add($"{Path.GetFileName(f)} [{p.Severity}] {p.Where}: {p.Text}");
        }
        Assert.True(failures.Count == 0, string.Join("\n", failures));
    }
}
