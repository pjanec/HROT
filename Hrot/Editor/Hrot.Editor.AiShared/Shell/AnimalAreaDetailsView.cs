using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Animals;
using Hrot.UI.Common.AddEntity;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐⭐ CE-4623 (animals AU-7; docs/designs/animals/animals-visuals.svg panel F, DESIGN_Animals §6.3 / AN-16 / AN-18) — the <b>Animal area</b> tab of Details for a placed animal area: Species (the domestic ones), Count (1 … 200), Seed (typed, and a dice that re-rolls),
/// Enclosed (default on for pigs and goats). ⭐ A Details view on the existing seam (<see cref="DetailsViewDescriptor"/>, beside Block) — no parallel panel; every edit ONE undo step (<see cref="AnimalAreaOps"/>). Label-first rows (<see cref="FormGrid"/>).
/// </summary>
public sealed class AnimalAreaDetailsView : IDetailsViewInstance
{
    private readonly Func<EntityRepository?> _world;
    private readonly Func<Fdp.Toolkit.Behavior.BehaviorRegistry?> _behaviours;
    private Entity _entity = Entity.Null;
    private string _seed = "";
    private readonly List<TkbTypeId> _types = new(AnimalAreaOps.MaxTypes);
    private readonly List<(TkbTypeId Type, string Name)> _civilians = new();
    private IReadOnlyList<Hrot.UI.Common.Facades.BehaviorChoice> _choices = Array.Empty<Hrot.UI.Common.Facades.BehaviorChoice>();
    private (object? Db, object? Registry, TkbTypeId Type) _listedFor;

    /// <summary>The screen rectangles of what the last <see cref="Draw"/> placed, by name — <c>species</c>, <c>count</c>, <c>seed</c>, <c>dice</c>, <c>enclosed</c> (the frame rail's measure).</summary>
    public Dictionary<string, (Vector2 Min, Vector2 Max)> Rects { get; } = new();

    /// <param name="behaviours">The host's behaviour registry: the civilian half's Behaviour list.</param>
    public AnimalAreaDetailsView(Func<EntityRepository?> world, Func<Fdp.Toolkit.Behavior.BehaviorRegistry?> behaviours)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _behaviours = behaviours ?? throw new ArgumentNullException(nameof(behaviours));
    }

    public void Draw(DetailsContext context, string idScope)
    {
        if (context.Entities is not { Count: 1 } || _world() is not { } world) return;
        var e = context.Entities[0];
        if (!world.IsAlive(e) || !world.IsComponentTypeRegistered<AnimalArea>() || !world.HasComponent<AnimalArea>(e)) { ImGui.TextDisabled("Select one population area."); return; }
        if (e != _entity) { _entity = e; _seed = world.GetComponentRO<AnimalArea>(e).Seed.ToString(); }
        var area = world.GetComponentRO<AnimalArea>(e);
        Rects.Clear();
        ImGui.PushID(idScope + "/animalarea");

        bool civil = area.Kind == AreaPopulationKind.Civilian;
        FormGrid.BeginField(Form, "Kind");
        if (KindButton("Animals", !civil)) AnimalAreaOps.SetKind(world, e, AreaPopulationKind.Animal);
        Rects["kindAnimals"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine();
        if (KindButton("Civilians", civil)) AnimalAreaOps.SetKind(world, e, AreaPopulationKind.Civilian);
        Rects["kindCivilians"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (civil) DrawCivilians(world, e, area);
        else
        {
        FormGrid.BeginField(Form, "Species");
        ImGui.SetNextItemWidth(-1f);
        if (ImGui.BeginCombo("##species", AnimalAreaOps.NameOf(area.Species)))
        {
            foreach (var s in AnimalAreaOps.Species)
                if (ImGui.Selectable(AnimalAreaOps.NameOf(s) + "##s_" + (int)s, s == area.Species)) AnimalAreaOps.SetSpecies(world, e, s);
            ImGui.EndCombo();
        }
        Rects["species"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();
        }

        FormGrid.BeginField(Form, "Count");
        int count = area.Count;
        ImGui.SetNextItemWidth(-1f);
        if (ImGui.InputInt("##count", ref count, 1, 10) && count != area.Count) AnimalAreaOps.SetCount(world, e, count);
        Rects["count"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (civil) DrawBehaviour(world, e, area);

        FormGrid.BeginField(Form, "Seed");
        var dice = Icons.Get("terrain/reroll");
        ImGui.SetNextItemWidth(-(GlyphWidgets.WidthOf(dice) + ImGui.GetStyle().ItemSpacing.X));
        if (!ImGui.IsAnyItemActive()) _seed = area.Seed.ToString();
        ImGui.InputText("##seed", ref _seed, 10, ImGuiInputTextFlags.CharsDecimal);
        if (ImGui.IsItemDeactivatedAfterEdit() && uint.TryParse(_seed, out uint typed)) AnimalAreaOps.SetSeed(world, e, typed);
        Rects["seed"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine();
        if (GlyphWidgets.GlyphButton("##reroll", dice, "Re-roll the placement: a new seed, same place")) AnimalAreaOps.Reroll(world, e);
        Rects["dice"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();

        if (!civil)
        {
        FormGrid.BeginField(Form, "Enclosed");
        bool enclosed = area.Enclosed != 0;
        if (ImGui.Checkbox("##enclosed", ref enclosed)) AnimalAreaOps.SetEnclosed(world, e, enclosed);
        Rects["enclosed"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        ImGui.SameLine();
        ImGui.TextDisabled("never leave (on for pigs and goats by default)");
        FormGrid.EndField();
        }
        ImGui.PopID();
    }

    private static bool KindButton(string label, bool on)
    {
        if (on) ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetStyle().Colors[(int)ImGuiCol.ButtonActive]);
        bool hit = ImGui.Button(label);
        if (on) ImGui.PopStyleColor();
        return hit;
    }

    /// <summary>⭐ CE-13305 — the civilian rows: up to four types (dealt round-robin), then the caller draws the count, then <see cref="DrawBehaviour"/>.</summary>
    private void DrawCivilians(EntityRepository world, Entity e, in AnimalArea area)
    {
        AnimalAreaOps.TypesOf(in area, _types);
        List(world, _types.Count > 0 ? _types[0] : TkbTypeId.None);
        for (int i = 0; i < _types.Count; i++)
        {
            var current = _types[i];
            string row = i.ToString(System.Globalization.CultureInfo.InvariantCulture);
            ImGui.PushID(i);
            FormGrid.BeginField(Form, i == 0 ? "Types" : " ");
            var remove = Icons.Get("form/error");
            ImGui.SetNextItemWidth(-(GlyphWidgets.WidthOf(remove) + ImGui.GetStyle().ItemSpacing.X));
            if (ImGui.BeginCombo("##type", NameOf(current)))
            {
                foreach (var (type, name) in _civilians)
                    if (ImGui.Selectable(name, type == current)) AnimalAreaOps.SetType(world, e, i, type);
                ImGui.EndCombo();
            }
            Rects["type" + row] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.SameLine();
            if (GlyphWidgets.GlyphButton("##remove", remove, "Remove this type")) AnimalAreaOps.SetType(world, e, i, TkbTypeId.None);
            Rects["remove" + row] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            FormGrid.EndField();
            ImGui.PopID();
        }
        if (_types.Count < AnimalAreaOps.MaxTypes && _civilians.Count > 0)
        {
            FormGrid.BeginField(Form, _types.Count == 0 ? "Types" : " ");
            if (ImGui.Button("Add type")) AnimalAreaOps.SetType(world, e, _types.Count, NextUnused());
            Rects["addType"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            ImGui.SameLine();
            ImGui.TextDisabled("up to 4");
            FormGrid.EndField();
        }
    }

    private void DrawBehaviour(EntityRepository world, Entity e, in AnimalArea area)
    {
        FormGrid.BeginField(Form, "Behaviour");
        ImGui.SetNextItemWidth(-1f);
        string behaviour = area.Behavior.ToString();
        if (Hrot.Presentation.Behavior.BehaviorPickerTree.Combo("##behaviour", behaviour.Length == 0 ? "(the type's own)" : behaviour, _choices, behaviour, out var picked))
            AnimalAreaOps.SetBehaviour(world, e, picked);
        Rects["behaviour"] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        FormGrid.EndField();
    }

    private TkbTypeId NextUnused()
    {
        foreach (var (type, _) in _civilians) if (!_types.Contains(type)) return type;
        return _civilians[0].Type;
    }

    private string NameOf(TkbTypeId type)
    {
        foreach (var (t, name) in _civilians) if (t == type) return name;
        return "type " + ((long)type).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static long CivilianOrder(TkbTypeId t) => (long)t >= Hrot.Map.Common.TkbEntityTypes.Civilian_AdultMale ? (long)t : 100_000 + (long)t;
    private static readonly Fdp.Core.DisTypeMask CivilianMask = Fdp.Core.DisTypeMask.Parse("3.1.*.120-139");   // the gallery's Civilians group (assets/thumbnails/groups.json)

    /// <summary>The civilian types (from the TKB) and the behaviours that fit the first chosen one — rebuilt only when the database, the registry or that type changes.</summary>
    private void List(EntityRepository world, TkbTypeId first)
    {
        var db = world.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? world.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
        var registry = _behaviours();
        if (first == TkbTypeId.None) first = (TkbTypeId)Hrot.Map.Common.TkbEntityTypes.Civilian_AdultMale;
        if (ReferenceEquals(_listedFor.Db, db) && ReferenceEquals(_listedFor.Registry, registry) && _listedFor.Type == first) return;
        _listedFor = (db, registry, first);
        _civilians.Clear();
        _choices = Array.Empty<Hrot.UI.Common.Facades.BehaviorChoice>();
        if (db is null) return;
        foreach (var t in db.GetAll())
            if (CivilianMask.Matches(t.DisType)) _civilians.Add(((TkbTypeId)t.TkbType, t.Name));
        _civilians.Sort((a, b) => CivilianOrder(a.Type).CompareTo(CivilianOrder(b.Type)));   // the civilian family first: "Add type" offers a woman next, not a hunter
        if (registry is null || !db.TryGetByType(first, out var template) || template is null) return;
        var fitting = Hrot.UI.Common.Adapters.ScenarioMissionService.FittingBehaviours(registry, Hrot.Map.Definitions.Behavior.ParamsDtoRegistry.Default, Hrot.Core.Tkb.EntityClassTable.Default,
            template.DisType, (long)first, null, Entity.Null);
        var choices = new List<Hrot.UI.Common.Facades.BehaviorChoice>();
        foreach (var name in fitting)
            if (!(registry.TryGetId(name, out int id) && registry.TryGetDefinition(id, out var def) && def.CarriesSopOrders))
                choices.Add(new Hrot.UI.Common.Facades.BehaviorChoice(name, null) { Group = registry.GroupOf(name) ?? Hrot.UI.Common.Facades.BehaviorChoice.OtherGroup });
        _choices = choices;
    }

    private const string Form = "animal.area";

    public void Dispose() { }
}

/// <summary>The Animal area Details view's descriptor — offered for exactly one selected animal area, while authoring.</summary>
public static class AnimalAreaDetailsViewDescriptor
{
    public const string ViewId = "details.animalarea";
    /// <summary>Beside the Block view (37).</summary>
    public const int Rank = 38;

    public static DetailsViewDescriptor For(Func<EntityRepository?> world, Func<Fdp.Toolkit.Behavior.BehaviorRegistry?> behaviours)
    {
        ArgumentNullException.ThrowIfNull(world);
        var instance = new AnimalAreaDetailsView(world, behaviours);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Population area",
            Rank:      Rank,
            AppliesTo: ctx => DetailsViewPredicates.ExactlyOneEntity(ctx) && world() is { } w && w.IsAlive(ctx.Entities[0]),
            Create:    () => instance)
        {
            Requires     = new[] { typeof(AnimalArea) },
            Availability = new Hrot.Common.Actions.ActionAvailability(Hrot.Common.Actions.ActionModes.InEdit),
        };
    }
}
