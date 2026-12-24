using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Hrot.Editor.Director;
using Xunit;

namespace Hrot.Editor.Tests;

/// <summary>
/// ⭐ CE-6613 (ui; found writing tutorial T13's answer key) — a verify run's cast names an editor-made RULE (an empty entity name, its title in its params)
/// by its title, through the ONE name the checks and shots use (<c>WorldUnits.NameOf</c>): ⛔ the copy here read entity names only, so a check's FIELD row
/// on <c>who: "Bridge laid"</c> found no unit. 🔴 Red-proof (compiles): the copy's own name read restored ⇒ the rule is absent ⇒ red.
/// </summary>
public sealed class VerifyWorldNamesTests
{
    [Fact]
    public void CE6613_ARuleWithNoEntityName_IsInTheCastByItsTitle_ANamedUnitByItsName()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<NetworkIdentity>(); w.RegisterComponent<EntityInfo>(); w.RegisterComponent<Fdp.Toolkit.ScenarioRules.ObjectiveStatus>();
        w.RegisterManagedComponent<Fdp.Toolkit.Behavior.Components.UnitIntent>();
        var rule = w.CreateEntity();
        w.AddComponent(rule, new NetworkIdentity { Value = 24 });
        w.AddComponent(rule, new EntityInfo { Name = "", ForceId = ForceId.Neutral });
        w.SetManagedComponent(rule, new Fdp.Toolkit.Behavior.Components.UnitIntent
        {
            Behavior = new Fdp.Toolkit.Behavior.Components.IntentSlot { Name = "Trigger", Params = """{"common":{"title":"Bridge laid"}}""" },
        });
        var man = w.CreateEntity();
        w.AddComponent(man, new NetworkIdentity { Value = 5 });
        w.AddComponent(man, new EntityInfo { Name = "Alpha", ForceId = ForceId.Friend });
        var cast = VerifyWorldNames.Named(w);
        Assert.Contains((24, "Bridge laid"), cast);
        Assert.Contains((5, "Alpha"), cast);
    }
}
