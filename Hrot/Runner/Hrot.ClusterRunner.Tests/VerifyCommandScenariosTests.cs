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
}
