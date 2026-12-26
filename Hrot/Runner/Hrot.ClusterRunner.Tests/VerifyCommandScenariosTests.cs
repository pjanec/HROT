using System;
using System.IO;
using System.Linq;
using Hrot.ClusterRunner;
using Xunit;

namespace Hrot.ClusterRunner.Tests;

/// <summary>
/// ⭐⭐ CE-4360 (the VERIFY half of "done when"; docs/DESIGN_Content_Layout.md §6) — <c>--verify all</c> lists every scenario that carries a <c>checks.json</c> at ANY depth under
/// <c>scenarios/</c>, each by its unchanged LEAF name, so filing a scenario into a sub-folder (CE-4361) does not drop it from the regression. 🔴 Mutation: <c>WithChecks</c> enumerating only the
/// top-level folders ⇒ the filed scenarios vanish from the list.
/// </summary>
public sealed class VerifyCommandScenariosTests
{
    [Fact]
    public void CE4360_VerifyAll_ListsTheScenariosWithChecks_AtAnyDepth_ByLeafName()
    {
        string root = Path.Combine(Path.GetTempPath(), "ce4360-verify-" + Guid.NewGuid().ToString("N"));
        try
        {
            foreach (var rel in new[] { "top-with", "top-without", "demos/air/filed-with", "demos/air/filed-without", "tests/perf/t-with" })
            {
                var dir = Path.Combine(root, rel);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "scenario.json"), "{}");
                if (rel.EndsWith("-with", StringComparison.Ordinal)) File.WriteAllText(Path.Combine(dir, "checks.json"), "{}");
            }
            Assert.Equal(new[] { "filed-with", "t-with", "top-with" }, VerifyCommand.WithChecks(root).ToArray());
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// ⭐ CE-4746 B-6 (§46) — a scenario whose <c>checks.json</c> says <c>"review": {"at": s}</c> is routed to the review check (H5) by <c>--verify</c>: the runner reads the opt-in from the scenario's own data, so
    /// <c>scenario-regression.sh</c> needs no change; one without the key is a plain verify. 🔴 Red-proof: <c>ReviewAtIn</c> returning null ⇒ a plain verify of a scenario that asked for a review ⇒ red.
    /// </summary>
    [Fact]
    public void AScenarioAskingForAReview_RunsTheReviewCheck()
    {
        string root = Path.Combine(Path.GetTempPath(), "ce4746-review-" + Guid.NewGuid().ToString("N"));
        try
        {
            string Make(string name, string checks)
            {
                var dir = Path.Combine(root, "tests", name);
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "scenario.json"), "{}");
                File.WriteAllText(Path.Combine(dir, "checks.json"), checks);
                return name;
            }
            const string Expect = "\"expect\": [{\"name\": \"e\", \"on\": \"field\", \"who\": \"R\", \"path\": \"Health.Current\", \"value\": 1}]";
            Assert.Equal(20d, VerifyCommand.ReviewAtIn(root, Make("asks", "{ \"runFor\": 34, \"live\": true, \"review\": {\"at\": 20}, " + Expect + "}")));
            Assert.Null(VerifyCommand.ReviewAtIn(root, Make("plain", "{ \"runFor\": 34, \"live\": true, " + Expect + "}")));
            Assert.Null(VerifyCommand.ReviewAtIn(root, "no-such-scenario"));
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// ⭐⭐ <c>CE-3876</c> (aero's NOTE_Aero_To_All_Terrain_Reimport_Blocks_The_Harness ②) — a run that produced nothing (the child's item says <c>"void"</c>, or: failed with 0 steps and a run
    /// problem) is VOID in the parent's report: a JUnit ERROR of type "void", never a scenario FAILURE; a real failure stays a failure. 🔴 Red-proof: <c>IsVoidItem</c> always false ⇒
    /// the void case is a failure, errors="0".
    /// </summary>
    [Fact]
    public void CE3876_AVoidRun_IsAnErrorNamedVoid_NotAFailure()
    {
        var voidItem = System.Text.Json.Nodes.JsonNode.Parse("""{"scenario":"tut-15","status":"failed","steps":0,"simEnd":0,"runProblems":["the scenario's load made no progress for 30 s"],"void":true}""")!.AsObject();
        var oldChild = System.Text.Json.Nodes.JsonNode.Parse("""{"scenario":"old","status":"failed","steps":0,"simEnd":0,"runProblems":["the preview did not start"]}""")!.AsObject();
        var failItem = System.Text.Json.Nodes.JsonNode.Parse("""{"scenario":"red","status":"failed","steps":900,"simEnd":900,"verdicts":[{"name":"(R) nobody in the water","ok":false}]}""")!.AsObject();
        Assert.True(VerifyCommand.IsVoidItem(voidItem));
        Assert.True(VerifyCommand.IsVoidItem(oldChild));
        Assert.False(VerifyCommand.IsVoidItem(failItem));
        var xml = VerifyCommand.JUnit(new (string, int, double, System.Text.Json.Nodes.JsonObject?, string)[] { ("tut-15", 1, 30, voidItem, "a.log"), ("red", 1, 90, failItem, "b.log") }, 120);
        Assert.Contains("failures=\"1\" errors=\"1\"", xml);
        Assert.Contains("<error type=\"void\" message=\"VOID", xml);
        Assert.Contains("<failure message=\"FAIL (R) nobody in the water\"", xml);
    }
}
