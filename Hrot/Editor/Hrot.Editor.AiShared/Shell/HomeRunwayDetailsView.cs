using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Toolkit.Motion;
using Fdp.Toolkit.Terrain;
using Hrot.UI.Common.AddEntity;
using ImGuiNET;
using NodeEditor.Core.Widgets;

namespace Hrot.Editor.AiShared.Shell;

/// <summary>
/// ⭐ <c>CE-13144</c> (docs/designs/air-attack/runway-editor.svg, "c") — the <b>Home runway</b> tab of Details for one plane that uses a runway: a pick of the scenario's runways, or none
/// (the one it starts at). The choice is <see cref="HomeRunway"/>, written by <see cref="HomeRunwayOps"/>. A steady closed frame allocates nothing.
/// </summary>
public sealed class HomeRunwayDetailsView : IDetailsViewInstance
{
    private readonly Func<EntityRepository?> _world;
    private TerrainWorld? _namedFor;
    private HomeRunway _namedHome;
    private string _preview = HomeRunwayOps.None;
    private bool _open;
    private readonly List<string> _names = new();

    /// <summary>The screen rectangle of the pick in the last <see cref="Draw"/> (the frame rail's measure).</summary>
    public (Vector2 Min, Vector2 Max) PickRect { get; private set; }

    /// <summary>The rows of the open list as last drawn: "none", then each runway (the frame rail clicks them).</summary>
    public List<(Vector2 Min, Vector2 Max)> RowRects { get; } = new();

    /// <summary>What the closed pick says, as of the last <see cref="Draw"/>.</summary>
    public string Preview => _preview;

    public HomeRunwayDetailsView(Func<EntityRepository?> world) => _world = world ?? throw new ArgumentNullException(nameof(world));

    private const string Form = "homerunway.form";

    /// <summary>The rows' icons: "none" and a runway (docs/UX/DESIGN_Colour_Icons.md).</summary>
    public const string NoneIcon = "resolution/unpin", RunwayIcon = "terrain/runway";

    private static void Glyph(in IconGlyph icon) { ImGui.TextColored(icon.Color, icon.Glyph); ImGui.SameLine(ImGui.GetStyle().WindowPadding.X + ImGui.GetFontSize() * 1.7f); }   // the names in one column

    private void Name(EntityRepository w, TerrainWorld? terrain, in HomeRunway home)
    {
        if (ReferenceEquals(_namedFor, terrain) && _namedHome.RunwayA == home.RunwayA && _namedHome.RunwayB == home.RunwayB) return;
        _namedFor = terrain; _namedHome = home;
        _preview = !home.IsSet ? HomeRunwayOps.None
            : HomeRunwayOps.Find(terrain, in home, w) is { } r ? HomeRunwayOps.Name(w, r)   // ⭐ CE-6630 — a deck home too
            : "a runway the terrain no longer has";
    }

    public void Draw(DetailsContext context, string idScope)
    {
        if (context.Entities is not { Count: 1 } || _world() is not { } world) return;
        var e = context.Entities[0];
        if (!HomeRunwayOps.Applies(world, e)) return;
        var terrain = world.HasSingletonManaged<TerrainWorld>() ? world.GetSingletonManaged<TerrainWorld>() : null;
        var home = HomeRunwayOps.Read(world, e);
        Name(world, terrain, in home);

        ImGui.PushID(idScope + "/homerunway");
        FormGrid.BeginField(Form, "Home runway");
        ImGui.SetNextItemWidth(-1f);
        bool open = ImGui.BeginCombo("##home", _preview);
        PickRect = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        if (open)
        {
            if (!_open) Names(world, terrain);   // the names are read when the list is opened
            RowRects.Clear();
            Glyph(Icons.Get(NoneIcon));
            if (ImGui.Selectable(HomeRunwayOps.None, !home.IsSet)) HomeRunwayOps.Set(world, e, default);
            RowRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
            var runways = terrain is null ? null : HomeRunwayOps.Runways(world, terrain);   // ⭐ CE-6630 — the terrain's and a deck's
            for (int i = 0; runways is not null && i < _names.Count && i < runways.Count; i++)
            {
                var r = runways[i];
                ImGui.PushID(i);   // two runways may be named alike
                Glyph(Icons.Get(RunwayIcon));
                if (ImGui.Selectable(_names[i], ReferenceEquals(HomeRunwayOps.Find(terrain, in home, world), r))) HomeRunwayOps.Set(world, e, HomeRunwayOps.Of(r));
                ImGui.PopID();
                RowRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
            }
            ImGui.EndCombo();
        }
        _open = open;
        FormGrid.EndField();
        ImGui.PopID();
    }

    private void Names(EntityRepository w, TerrainWorld? terrain)
    {
        _names.Clear();
        if (terrain is null) return;
        var runways = HomeRunwayOps.Runways(w, terrain);
        for (int i = 0; i < runways.Count; i++) _names.Add(HomeRunwayOps.Name(w, runways[i]));
    }

    public void Dispose() { }
}

/// <summary>The Home runway view's descriptor — offered for exactly one plane that uses a runway, while authoring.</summary>
public static class HomeRunwayDetailsViewDescriptor
{
    public const string ViewId = "details.homerunway";
    /// <summary>Above the arena's (40), with the other placed-thing tabs.</summary>
    public const int Rank = 41;

    public static DetailsViewDescriptor For(Func<EntityRepository?> world)
    {
        ArgumentNullException.ThrowIfNull(world);
        var instance = new HomeRunwayDetailsView(world);
        return new DetailsViewDescriptor(
            Id:        ViewId,
            Title:     "Home runway",
            Rank:      Rank,
            AppliesTo: ctx => DetailsViewPredicates.ExactlyOneEntity(ctx) && world() is { } w && HomeRunwayOps.Applies(w, ctx.Entities[0]),
            Create:    () => instance)
        {
            Availability = new Hrot.Common.Actions.ActionAvailability(Hrot.Common.Actions.ActionModes.InEdit),
        };
    }
}
