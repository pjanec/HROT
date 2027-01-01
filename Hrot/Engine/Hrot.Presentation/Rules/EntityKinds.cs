using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Scenario;
using Hrot.Core.Tkb;

namespace Hrot.UI.Common.Rules;

/// <summary>
/// ⭐ U-8 (docs/UX/DESIGN_Condition_Editor.md §8.2 ④) — what KIND of thing an entity is, for a person, so an entity link reads
/// <i>Objective: Hold the bridge</i> and never <i>Key #10</i>. The editor's one reference scope (<see cref="AuthoredRules.ScopeOf"/>) asks it once per
/// entity per rebuild. ⭐ A rule entity (TKB 8860 / 8861) is an <i>Objective</i> / <i>Trigger</i>; anything else is its most specific entity class
/// (<see cref="EntityClassTable"/> — THE one answer to "what kind of entity is this", CE-2138); no class ⇒ no kind (the chip shows the name alone).
/// </summary>
public static class EntityKinds
{
    public static EntityKind? Describe(EntityRepository world, Entity e)
    {
        if (world.IsComponentTypeRegistered<TkbIdentity>() && world.HasComponent<TkbIdentity>(e))
        {
            long tkb = world.GetComponentRO<TkbIdentity>(e).TkbType;
            if (tkb == Hrot.Map.Common.TkbEntityTypes.Objective) return new EntityKind("Objective", "thing/objective");
            if (tkb == Hrot.Map.Common.TkbEntityTypes.Trigger) return new EntityKind("Trigger", "thing/trigger");
            if (tkb == Hrot.Map.Common.TkbEntityTypes.ControlMarker) return new EntityKind("Control marker", "thing/trigger");
        }
        var chain = EntityClassTable.Default.Chain(world.GetDisType(e));
        return chain.Count == 0 ? null : new EntityKind(chain[chain.Count - 1].ShownName, "thing/entity");   // ⭐ CE-4973 (LC-47) — never the table's " (HROT)" tag (the Attack target list read "Infantry (HROT)")
    }

    /// <summary>
    /// ⭐ CE-6635 (found walking tutorial T21) — the name a person knows a RULE by: its <c>common.title</c>. The reference scope asks it for an entity with no
    /// <c>EntityInfo.Name</c>, so a rule is in the entity picker (a condition's WHO, a parent, a target) as <i>Objective: Reach the crossroads</i>.
    /// ⭐ The title is read once per params text (cached on the string instance), so a rebuild of an unchanged world parses nothing.
    /// </summary>
    public static string? NameOf(EntityRepository world, Entity e)
    {
        if (RuleSentence.ParamsOf(world, e) is not { } p || string.IsNullOrEmpty(p.Json) || !p.Json.Contains("common", System.StringComparison.Ordinal)) return null;
        return Titles.GetValue(p.Json, TitleIn).Value;
    }

    private sealed class Title { public string? Value; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<string, Title> Titles = new();

    private static Title TitleIn(string json)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(json);
            return new Title
            {
                Value = doc.RootElement.ValueKind == System.Text.Json.JsonValueKind.Object && doc.RootElement.TryGetProperty("common", out var c) && c.ValueKind == System.Text.Json.JsonValueKind.Object
                        && c.TryGetProperty("title", out var t) && t.ValueKind == System.Text.Json.JsonValueKind.String ? t.GetString() : null,
            };
        }
        catch (System.Text.Json.JsonException) { return new Title(); }
    }
}
