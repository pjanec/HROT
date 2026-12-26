using System;
using System.Collections.Generic;
using System.Globalization;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using NodeEditor.UI.Picker;

namespace Hrot.Presentation.Orders;

/// <summary>
/// ⭐ <c>CE-1059</c> (F6, U3) — the searchable entity LIST an entity field can be filled from instead of a map click: every
/// networked entity the field's <c>[MapPickableEntity]</c> presets admit — by the SAME filter the map pick uses
/// (<see cref="Hrot.Presentation.Map.HrotEntityFilterFactory"/>, <c>CE-1060</c>) — named as the ORBAT names it
/// (<see cref="EntityInfo.Name"/>) and foldered by side, shown in the node editor's fuzzy <see cref="PickerRegistry"/>.
/// 📄 <c>docs/DESIGN_Orders_Params_Entity_Classes.md</c> §13.12 O3, O4.
/// </summary>
public static class EntityListSource
{
    public const string ContextKey = "order-entity-list";

    /// <summary>The entities the list offers: networked, admitted by <paramref name="presets"/>, not in <paramref name="exclude"/>
    /// (the units being ordered), in name order.</summary>
    public static IReadOnlyList<PickerEntry> Entries(EntityRepository world, string[]? presets, ICollection<int>? exclude = null)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));
        var list = new List<PickerEntry>();
        if (!world.IsComponentTypeRegistered<NetworkIdentity>()) return list;
        // ⚠ The layer filter reads MapDisplayComponent (assigned by MapLayerAssignmentSystem on every map host); no presets, or a
        //   world without it (a test), is not narrowed — the same rule as CanvasMapPickAdapter's default.
        // ⭐ U-25 / S4 — a "tkb:<type>" preset (Fdp.Presentation.Editing.IMapPickContext.NamedPointsPreset) admits only entities of that TKB type (the Points list); the rest are layer names, as before
        int onlyType = TkbTypeOf(presets, out var layerPresets);
        IEntityFilter? filter = layerPresets is { Length: > 0 } && world.IsComponentTypeRegistered<MapDisplayComponent>()
            ? new Hrot.Presentation.Map.HrotEntityFilterFactory(world).CreateFilter(layerPresets)
            : null;
        bool typed = onlyType > 0 && world.IsComponentTypeRegistered<TkbIdentity>();
        bool info = world.IsComponentTypeRegistered<EntityInfo>();
        bool targets = AttackableTargets.Asked(presets);   // ⭐ CE-6592 — an ATTACK target list
        var ownSides = targets ? AttackableTargets.SidesOf(world, exclude) : 0;
        foreach (var e in world.Query().With<NetworkIdentity>().Build())
        {
            int id = world.GetComponentRO<NetworkIdentity>(e).Value;
            if (id <= 0 || (exclude != null && exclude.Contains(id))) continue;
            if (targets) { if (!AttackableTargets.IsTarget(world, e, ownSides)) continue; }
            else if (filter != null && !filter.IsMatch(e)) continue;
            if (onlyType > 0 && (!typed || !world.HasComponent<TkbIdentity>(e) || world.GetComponentRO<TkbIdentity>(e).TkbType.Value != onlyType)) continue;
            string idText = "#" + id.ToString(CultureInfo.InvariantCulture);
            string name = idText;
            string category = "Other";
            if (info && world.HasComponent<EntityInfo>(e))
            {
                ref readonly var i = ref world.GetComponentRO<EntityInfo>(e);
                var n = i.Name.ToString();
                if (!string.IsNullOrWhiteSpace(n)) name = n;
                category = i.ForceId switch { ForceId.Friend => "Friendly", ForceId.Hostile => "Hostile", _ => "Neutral" };
            }
            list.Add(new PickerEntry(
                Id: id.ToString(CultureInfo.InvariantCulture),
                Name: name,
                Description: idText,
                Category: category,
                Keywords: new[] { idText },
                IconTextureId: null,
                Tag: id));
        }
        list.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return list;
    }

    /// <summary>⭐ CE-4973 (LC-47) — the network ids of the SELECTED entities: what a Details form edits, so its entity list does not offer a unit itself
    /// (a man was offered himself as his Attack target). Read when the list OPENS (allocates once, never per frame); null without a world or a selection.</summary>
    public static ICollection<int>? SelectedUnits(EntityRepository? world)
    {
        if (world is null || !world.IsComponentTypeRegistered<Hrot.Map.Common.Components.SelectionState>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return null;
        HashSet<int>? set = null;
        foreach (var e in world.Query().With<Hrot.Map.Common.Components.SelectionState>().With<NetworkIdentity>().Build())
            if (world.GetComponentRO<Hrot.Map.Common.Components.SelectionState>(e).IsSelected) (set ??= new HashSet<int>()).Add(world.GetComponentRO<NetworkIdentity>(e).Value);
        return set;
    }

    /// <summary>The TKB type a <c>tkb:&lt;type&gt;</c> preset names (0 = none), and the remaining layer presets.</summary>
    internal static int TkbTypeOf(string[]? presets, out string[]? layerPresets) => Fdp.Toolkit.Scenario.LiveRefScope.TkbTypeOf(presets, out layerPresets);   // ⭐ CE-3399 — the ONE parse (the scope's)

    /// <summary>The picker request for <see cref="Entries"/> (built lazily, so the list is fresh when it opens).</summary>
    public static PickerRequest Request(EntityRepository world, string[]? presets, ICollection<int>? exclude = null)
        => new()
        {
            ContextKey = ContextKey,
            Title = AttackableTargets.Asked(presets) ? "Choose a target" : presets is { Length: > 0 } ? (TkbTypeOf(presets, out _) > 0 && presets.Length == 1 ? "Choose a named point" : "Choose: " + string.Join(", ", presets)) : "Choose an entity",
            ItemsProvider = () => Entries(world, presets, exclude),
            FoldSingleChildFolders = true,
        };

    /// <summary>
    /// ⭐ THE opener a <see cref="Hrot.Presentation.Facades.MapPickBroker.EntityList"/> takes: opens the list in the map's picker
    /// registry and calls back with the chosen network id; <c>false</c> when the host has no world or no registry yet (both are
    /// read at OPEN time — hosts build their panels before their world, ⭐ <c>CE-1059</c>). <paramref name="exclude"/> null ⇒ the selected units
    /// (<see cref="SelectedUnits"/>, CE-4973): the form being filled is theirs.
    /// </summary>
    public static Func<string[]?, Action<int>, bool> Opener(Func<EntityRepository?> world, Func<PickerRegistry?> pickers,
        Func<ICollection<int>?>? exclude = null)
    {
        if (world is null) throw new ArgumentNullException(nameof(world));
        if (pickers is null) throw new ArgumentNullException(nameof(pickers));
        return (presets, onChosen) =>
        {
            if (world() is not { } w || pickers() is not { } registry) return false;
            registry.OpenPicker(Request(w, presets, exclude?.Invoke() ?? SelectedUnits(w)), result =>   // ⭐ CE-4973 — no exclusion of the host's own ⇒ the selected units (every host, by construction)
            {
                if (result.Selection.Count > 0 && result.Selection[0].Tag is int id) onChosen(id);
            });
            return true;
        };
    }
}

/// <summary>
/// ⭐ <c>CE-6592</c> (walking tutorials M1 / T5) — what an ATTACK target list / pick offers: <c>[MapPickableEntity(<see cref="Preset"/>)]</c>. 📌 The list offered the placed
/// earthworks as Neutral targets and the attacker's own gunner and Kornet. ⇒ a target is never a terrain AUTHORING mark (a placed feature / block — a placed obstacle
/// still is one) nor a map graphic, and — in the LIST, which knows who is ordered — never on the ordered units' own side.
/// </summary>
public static class AttackableTargets
{
    public const string Preset = "targets";

    /// <summary>Does the field ask for a target?</summary>
    public static bool Asked(string[]? presets)
    {
        if (presets != null)
            foreach (var p in presets)
                if (string.Equals(p, Preset, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>The sides (bit per <see cref="ForceId"/>) of the units being ordered; only Friend and Hostile have an "own side".</summary>
    public static int SidesOf(EntityRepository world, ICollection<int>? units)
    {
        int sides = 0;
        if (units is null || !world.IsComponentTypeRegistered<EntityInfo>() || !world.IsComponentTypeRegistered<NetworkIdentity>()) return 0;
        foreach (var e in world.Query().With<NetworkIdentity>().With<EntityInfo>().Build())
            if (units.Contains(world.GetComponentRO<NetworkIdentity>(e).Value))
            {
                var f = world.GetComponentRO<EntityInfo>(e).ForceId;
                if (f is ForceId.Friend or ForceId.Hostile) sides |= 1 << (int)f;
            }
        return sides;
    }

    /// <summary>Is <paramref name="e"/> a thing one can attack (from the sides <paramref name="ownSides"/>)? Allocates nothing (the map pick asks it per candidate).</summary>
    public static bool IsTarget(EntityRepository world, Entity e, int ownSides = 0)
    {
        if (world.IsComponentTypeRegistered<Fdp.Toolkit.Terrain.TerrainFeature>() && Fdp.Toolkit.Terrain.TerrainLock.IsAuthoringMark(world, e)) return false;
        if (world.IsComponentTypeRegistered<Fdp.Toolkit.Perception.MapGraphic>() && world.HasComponent<Fdp.Toolkit.Perception.MapGraphic>(e)) return false;
        return ownSides == 0 || !world.IsComponentTypeRegistered<EntityInfo>() || !world.HasComponent<EntityInfo>(e)
               || (ownSides & (1 << (int)world.GetComponentRO<EntityInfo>(e).ForceId)) == 0;
    }
}
