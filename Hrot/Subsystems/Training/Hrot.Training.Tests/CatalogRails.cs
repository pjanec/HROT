using Hrot.Training.Contracts;

namespace Hrot.Training.Tests;

/// <summary>
/// ⭐ CE-4725 part 1 (DESIGN_Training_Data_And_Rules §27 HB-2…HB-4) — the header step catalogue over a temp scenarios + macros tree in the REAL file shapes
/// (a scenario's <c>entities</c> map keyed by guid with a <c>RefKey</c>; the evaluation macro at <c>&lt;lib&gt;/Default/scenario.json</c>).
/// 🔴 Red-proof (compiles): <c>HeaderStepCatalog.Cached</c> never re-reading ⇒ <c>HeaderCatalog_SeesAnEdit</c> red.
/// </summary>
public class CatalogRails
{
    private const string ScenarioPath = "training/navigation/nav-n1-three-checkpoints";

    private sealed class Tree : IDisposable
    {
        public string Nas { get; } = Path.Combine(Path.GetTempPath(), "hrot-catalog-" + Guid.NewGuid().ToString("N"));
        public string ScenarioFile => Path.Combine(Nas, "scenarios", "training", "navigation", "nav-n1-three-checkpoints", "scenario.json");
        public string MacroFile => Path.Combine(Nas, "macros", "evaluation", "navigation", "Default", "scenario.json");
        public HeaderStepCatalog Catalog { get; }

        public Tree(string? scenarioTraining = null, string? macroTraining = null)
        {
            Write(ScenarioFile, Scenario(scenarioTraining ?? ScenarioBlock()));
            Write(MacroFile, Macro(macroTraining ?? MacroBlock()));
            Catalog = new HeaderStepCatalog(Path.Combine(Nas, "scenarios"), Path.Combine(Nas, "macros"),
                (plan, step) => plan == "nav-basic" && step == "N-1" ? ScenarioPath : null);
        }

        public static void Write(string file, string text) { Directory.CreateDirectory(Path.GetDirectoryName(file)!); File.WriteAllText(file, text); }
        public void Dispose() { try { Directory.Delete(Nas, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    private static string ScenarioBlock(string area = "\"area\": \"navigation\",", int version = 3) => $$"""
        { "schemaVersion": 1, "version": {{version}}, {{area}} "level": 1, "kind": "training", "debrief": null, "role": "Trainee", "start": "@Start",
          "evaluation": "@TraineeEvaluation", "timeLimitSeconds": 900 }
        """;

    private static string Scenario(string trainingBlock) => $$"""
        {
          "$meta": { "docType": "Hrot.Scenario", "schemaVersion": 1 },
          "header": { "subsystemType": "Hrot.Scenario", "schemaVersion": "1.0", "terrainName": "test-town",
                      "description": "What: walk three checkpoints in order. Keep out of the minefield. · Judge: the course reaches GO.",
                      "training": {{trainingBlock}} },
          "entities": {
            "9157a710-0000-4000-8000-000000000001": { "EntityInfo": { "Name": "Trainee" }, "RefKey": { "Value": "Trainee" } },
            "9157a710-0000-4000-8000-000000000002": { "EntityInfo": { "Name": "Other eval" }, "RefKey": { "Value": "Other" },
                "Behavior": { "Name": "MemberEvaluation", "Params": { "library": "macros/evaluation/other" } } },
            "9157a710-0000-4000-8000-000000000003": { "EntityInfo": { "Name": "Evaluation" }, "RefKey": { "Value": "TraineeEvaluation" },
                "Behavior": { "Name": "MemberEvaluation", "Params": { "common": { "title": "Course" }, "library": "macros/evaluation/navigation", "members": "side" } } }
          }
        }
        """;

    private static string MacroBlock(string skill2 = "navigation.pace") => $$"""
        { "schemaVersion": 1, "root": "@Course", "indicators": [
            { "id": "cp-reached", "objective": "@CheckpointsReached", "skill": "navigation.route", "icon": "location-dot", "unit": "count", "good": 3, "bad": 0, "hud": true },
            { "id": "course-time", "objective": "@CourseTime", "skill": "{{skill2}}", "icon": "stopwatch", "unit": "s", "good": 420.5, "bad": 900, "hud": false },
            { "id": "second-route", "objective": "@More", "skill": "navigation.route", "icon": "flag", "unit": "count", "good": 1, "bad": 0, "hud": true } ] }
        """;

    private static string Macro(string trainingBlock) => $$"""
        { "$meta": { "docType": "Hrot.Scenario", "schemaVersion": 1 },
          "header": { "subsystemType": "Hrot.Scenario", "Kind": "macro", "Training": {{trainingBlock}} }, "entities": {} }
        """;

    [Fact]
    public void HeaderCatalog_ReadsAStep()
    {
        using var t = new Tree();
        var step = t.Catalog.Step("nav-basic", "N-1")!;
        Assert.Equal(new StepInfo("nav-basic", "N-1", "navigation", 1, "training", Array.Empty<string>()) with { Skills = step.Skills }, step with { Skills = step.Skills });
        Assert.Equal(new[] { "navigation.route", "navigation.pace" }, step.Skills);   // distinct, in indicator order

        var sc = t.Catalog.Scenario(ScenarioPath)!;
        Assert.Equal(3, sc.TrainingVersion);
        Assert.Equal("walk three checkpoints in order", sc.Title);
        Assert.StartsWith("walk three checkpoints in order.", sc.What);
        Assert.Equal(3, sc.Indicators.Length);
        Assert.Equal(new IndicatorInfo("cp-reached", "cp-reached", "location-dot", "count", 3, 0, "", true), sc.Indicators[0]);
        Assert.Equal(420.5, sc.Indicators[1].Good);
        Assert.False(sc.Indicators[1].Hud);
        string expected = "sha256:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(t.ScenarioFile))).ToLowerInvariant();
        Assert.Equal(expected, sc.ContentHash);
        Assert.Equal("", step.Mode);                        // CE-2514 — no training.mode: assisted
        Assert.Null(t.Catalog.Step("nav-basic", "N-9"));    // a step the plan does not have
        Assert.Null(t.Catalog.Scenario("training/nowhere"));
        Assert.Null(t.Catalog.Scenario("../escape"));
        Assert.Equal(RefusalCode.InvalidInput, t.Catalog.Resolve("../escape").Refusal?.Code);
    }

    [Fact]
    public void HeaderCatalog_ReadsTheFlightMode()   // ⭐ CE-2514 (Q-4) — the keyboard cap keys on it
    {
        using var t = new Tree();
        Tree.Write(t.ScenarioFile, Scenario(ScenarioBlock().Replace("\"level\": 1,", "\"level\": 2, \"mode\": \"Manual\",")));
        Assert.Equal("manual", t.Catalog.Step("nav-basic", "N-1")!.Mode);
        Assert.Equal("manual", TrainingBlocks.ParseScenario(System.Text.Json.JsonDocument.Parse("{\"area\":\"drone\",\"level\":2,\"kind\":\"training\",\"evaluation\":\"@E\",\"mode\":\"manual\"}").RootElement, "f").Value!.Mode);
        Assert.Equal("", TrainingBlocks.ParseScenario(System.Text.Json.JsonDocument.Parse("{\"area\":\"drone\",\"level\":2,\"kind\":\"training\",\"evaluation\":\"@E\"}").RootElement, "f").Value!.Mode);
    }

    [Fact]
    public void HeaderCatalog_RefusesABadBlock()
    {
        using var t = new Tree(ScenarioBlock(area: ""));
        Assert.Null(t.Catalog.Step("nav-basic", "N-1"));
        Assert.Null(t.Catalog.Scenario(ScenarioPath));
        var r = t.Catalog.Resolve(ScenarioPath);
        Assert.Equal(RefusalCode.InvalidInput, r.Refusal?.Code);
        Assert.Contains("scenario.json", r.Refusal!.Message);
        Assert.Contains("training.area", r.Refusal.Message);

        using var m = new Tree(macroTraining: """{ "root": "@Course", "indicators": [ { "id": "x", "objective": "@X" } ] }""");   // an indicator with no skill
        var rm = m.Catalog.Resolve(ScenarioPath);
        Assert.Contains("Default", rm.Refusal!.Message);
        Assert.Contains("indicators[0].skill", rm.Refusal.Message);

        using var k = new Tree(ScenarioBlock().Replace("@TraineeEvaluation", "@Nobody"));   // an evaluation key no entity carries
        Assert.Contains("training.evaluation", k.Catalog.Resolve(ScenarioPath).Refusal!.Message);
    }

    [Fact]
    public void HeaderCatalog_SeesAnEdit()
    {
        using var t = new Tree();
        Assert.Equal(3, t.Catalog.Scenario(ScenarioPath)!.TrainingVersion);
        string hash1 = t.Catalog.Scenario(ScenarioPath)!.ContentHash;

        Tree.Write(t.ScenarioFile, Scenario(ScenarioBlock(version: 4)));          // the author raised the version
        File.SetLastWriteTimeUtc(t.ScenarioFile, DateTime.UtcNow.AddMinutes(5));  // …and the write time moved
        var again = t.Catalog.Scenario(ScenarioPath)!;
        Assert.Equal(4, again.TrainingVersion);
        Assert.NotEqual(hash1, again.ContentHash);

        Tree.Write(t.MacroFile, Macro(MacroBlock(skill2: "navigation.discipline")));
        File.SetLastWriteTimeUtc(t.MacroFile, DateTime.UtcNow.AddMinutes(5));
        Assert.Equal(new[] { "navigation.route", "navigation.discipline" }, t.Catalog.Step("nav-basic", "N-1")!.Skills);
    }

    [Fact]
    public void CompositeCatalog_FallsBack()
    {
        using var t = new Tree();
        var dev = new InMemoryStepCatalog()
            .Add(new StepInfo("nav-basic", "N-1", "dev-area", 9, "training", new[] { "dev.skill" }))
            .Add(new StepInfo("nav-basic", "N-2", "navigation", 1, "rehearsal", new[] { "navigation.route" }))
            .Add(new ScenarioInfo("dev/only", "Dev only", "w", "r", Array.Empty<IndicatorInfo>(), 1, "sha256:dev"));
        var both = new CompositeStepCatalog(t.Catalog, dev);

        Assert.Equal("navigation", both.Step("nav-basic", "N-1")!.Area);          // the header catalogue wins where it knows the step
        Assert.Equal("rehearsal", both.Step("nav-basic", "N-2")!.Kind);           // the header catalogue knows no N-2 ⇒ the dev one answers
        Assert.Null(both.Step("nav-basic", "N-3"));
        Assert.Equal(3, both.Scenario(ScenarioPath)!.TrainingVersion);
        Assert.Equal("Dev only", both.Scenario("dev/only")!.Title);
        Assert.Null(both.Scenario("nothing/here"));

        // a BAD header does not hide the dev answer — the composite falls back
        using var bad = new Tree(ScenarioBlock(area: ""));
        Assert.Equal("dev-area", new CompositeStepCatalog(bad.Catalog, dev).Step("nav-basic", "N-1")!.Area);
    }
}
