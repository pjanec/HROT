using System;
using System.IO;
using Hrot.Editor.AiShared.Browser;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Rules;

/// <summary>⭐ CE-15055 (found walking tutorial T119) — every incident the instructor may insert says what it does, in the macro's own words: its button's tooltip and <c>GET /incidents</c>.
/// 🔴 Red-proof (compiling): the description read beside the header (as it was) ⇒ every one is empty.</summary>
public sealed class TheIncidentListTests
{
    [Fact]
    public void CE15055_EveryIncident_SaysWhatItDoes_WithoutItsDesignReference()
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(RepoFiles.Find("macros/inject/street-fight/scenario.json"))!, "..", ".."));
        var all = IncidentCatalog.Of(Hrot.Editor.AiShared.Catalog.ScenarioEnumeration.EnumerateRelPaths(root), root);
        Assert.True(all.Count >= 6);
        Assert.All(all, i =>
        {
            Assert.True(i.What.Length > 20, $"{i.Macro} says nothing");
            Assert.DoesNotContain("docs/", i.What, StringComparison.Ordinal);
            Assert.DoesNotContain("Judge:", i.What, StringComparison.Ordinal);
        });
    }
}
