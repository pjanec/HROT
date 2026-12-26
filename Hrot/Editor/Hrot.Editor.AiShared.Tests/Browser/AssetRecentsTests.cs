using Hrot.Editor.AiShared.Browser;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Editor.AiShared.Tests.Browser;

/// <summary>⭐ CE-6592 — a scenario saved as is remembered by the key the Start screen's Recent list and the browser read.</summary>
public sealed class AssetRecentsTests
{
    [Fact]
    public void CE6592_ASavedAsScenario_IsInTheScenarioRecents()
    {
        var store = new RecentStore();
        AssetRecents.RememberScenario("tutorials/tut-1", store);
        Assert.True(store.IsRecent("recent.Scenario", AssetRecents.ScenarioKey("tutorials/tut-1")));
    }
}
