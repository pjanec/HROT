using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using Fdp.Core;
using Fdp.Diagnostics.Contracts.Panels;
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
/// <summary>⭐ One row of the open pick, as the frame drew it — the name and its rectangle, so a walk can CLICK it.</summary>
public sealed record HomeRunwayRowViewModel(string Name, bool Chosen, float X, float Y, float X2, float Y2);

/// <summary>
/// ⭐⭐ <b><c>CE-18105</c></b> — the Home runway view's dump: what the frame showed, for <c>GET /panels</c> and the rails.
/// ⭐ Published EVERY frame the view is drawn, <b>including when it does not apply</b> (<see cref="Applies"/> false) —
/// ⛔ so a reader can tell "this unit has no home runway" from "this view published nothing", which is the distinction
/// the walk could not make before (T89's take 89.2).
/// ⚠ <see cref="Rows"/> is filled only while the pick is <see cref="Open"/>, because that is when the frame draws them
/// and when the names are read.
/// </summary>
public sealed record HomeRunwayDetailsViewPanelViewModel(
    string PanelId, string PanelKind, bool Applies, bool HasTarget,
    string? Preview, bool IsSet, bool Open,
    float PickX, float PickY, float PickX2, float PickY2,
    IReadOnlyList<HomeRunwayRowViewModel> Rows) : IPanelViewModel
{
    public JsonNode Dump() => PanelDump.Of(this);
}

public sealed class HomeRunwayDetailsView : IDetailsViewInstance
{
    private readonly Func<EntityRepository?> _world;
    private TerrainWorld? _namedFor;
    private HomeRunway _namedHome;
    private string _preview = HomeRunwayOps.None;
    private bool _open;
    private bool _lastIsSet;
    private readonly List<string> _names = new();
    private readonly List<HomeRunwayRowViewModel> _rows = new();
    private readonly List<bool> _rowChosen = new();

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

    private HomeRunwayDetailsViewPanelViewModel Publish(string idScope, bool applies, bool hasTarget)
    {
        var panelId = $"{idScope}/{HomeRunwayDetailsViewDescriptor.ViewId}";
        PanelSnapshot.DeclareInstrumented(panelId);
        var vm = new HomeRunwayDetailsViewPanelViewModel(
            panelId, HomeRunwayDetailsViewDescriptor.ViewId, applies, hasTarget,
            applies ? _preview : null, applies && _lastIsSet, applies && _open,
            PickRect.Min.X, PickRect.Min.Y, PickRect.Max.X, PickRect.Max.Y,
            applies && _open ? _rows.ToArray() : Array.Empty<HomeRunwayRowViewModel>());
        if (PanelSnapshot.CaptureEnabled) PanelSnapshot.Register(vm);
        return vm;
    }

    /// <summary>⭐ Test hook — the BUILD + CAPTURE half, with no ImGui context (the family shape).</summary>
    internal HomeRunwayDetailsViewPanelViewModel SimulateDraw(string idScope, bool applies = true, bool hasTarget = true)
        => Publish(idScope, applies, hasTarget);

    public void Draw(DetailsContext context, string idScope)
    {
        bool hasTarget = context.Entities is { Count: 1 };
        if (!hasTarget || _world() is not { } world) { Publish(idScope, applies: false, hasTarget); return; }
        var e = context.Entities[0];
        if (!HomeRunwayOps.Applies(world, e)) { Publish(idScope, applies: false, hasTarget); return; }
        var terrain = world.HasSingletonManaged<TerrainWorld>() ? world.GetSingletonManaged<TerrainWorld>() : null;
        var home = HomeRunwayOps.Read(world, e);
        _lastIsSet = home.IsSet;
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
            _rows.Clear();
            _rows.Add(new HomeRunwayRowViewModel(HomeRunwayOps.None, !home.IsSet,
                ImGui.GetItemRectMin().X, ImGui.GetItemRectMin().Y, ImGui.GetItemRectMax().X, ImGui.GetItemRectMax().Y));
            var runways = terrain is null ? null : HomeRunwayOps.Runways(world, terrain);   // ⭐ CE-6630 — the terrain's and a deck's
            for (int i = 0; runways is not null && i < _names.Count && i < runways.Count; i++)
            {
                var r = runways[i];
                ImGui.PushID(i);   // two runways may be named alike
                Glyph(Icons.Get(RunwayIcon));
                if (ImGui.Selectable(_names[i], ReferenceEquals(HomeRunwayOps.Find(terrain, in home, world), r))) HomeRunwayOps.Set(world, e, HomeRunwayOps.Of(r));
                ImGui.PopID();
                RowRects.Add((ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));
                _rows.Add(new HomeRunwayRowViewModel(_names[i], ReferenceEquals(HomeRunwayOps.Find(terrain, in home, world), r),
                    ImGui.GetItemRectMin().X, ImGui.GetItemRectMin().Y, ImGui.GetItemRectMax().X, ImGui.GetItemRectMax().Y));
            }
            ImGui.EndCombo();
        }
        _open = open;
        FormGrid.EndField();
        ImGui.PopID();
        Publish(idScope, applies: true, hasTarget: true);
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
