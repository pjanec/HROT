using System;
using System.Numerics;
using System.Reflection;
using Fdp.Presentation.Editing;
using Hrot.Map.Definitions.Behavior;
using ImGuiNET;
using StructEdit.Core;

namespace Hrot.Presentation.Behavior;

/// <summary>
/// ⭐ <c>CE-18077</c> (found walking tutorial T60; docs/DESIGN_Orders_Params_Entity_Classes.md §"Pick point on map") — the pick row of a params form whose DTO carries
/// <see cref="PointFieldsAttribute"/>: drawn right after the point's last number, as <see cref="SectorPickRow"/> is after its last field. The picked x and y go into the form's
/// fields (one edit of its buffer, committed on Apply); the height only when the pick has one (a 2-D click's 0 is "not picked", CE-3713). Steady frame: no allocation.
/// ⭐ <c>CE-13273</c> — the ONE pick row for a place kept as numbers: drone's <c>PlacePickRow</c> (CE-15024, bare X / Y found by the fields) folded in. Every params DTO that keeps
/// a place as bare X / Y carries <see cref="PointFieldsAttribute"/> — <c>CE18090_EveryPlaceKeptAsNumbers_OffersTheMapPick</c> keeps a new one from forgetting it. The picked
/// numbers are rounded to 0.1 m (a click is not finer — drone's rule).
/// </summary>
public sealed class PointPickRow
{
    /// <summary>The pick's key under the form's scope (no field has this path).</summary>
    public const string PickPath = "$.PointFields";

    private readonly PointFieldsAttribute _fields;
    private EditNode? _x, _y, _z;

    private PointPickRow(PointFieldsAttribute fields) { _fields = fields; AfterField = OnField; }

    /// <summary>The row for <paramref name="paramsType"/>, or null when its DTO keeps no point as three numbers.</summary>
    public static PointPickRow? For(Type? paramsType)
        => paramsType?.GetCustomAttribute<PointFieldsAttribute>() is { } a ? new PointPickRow(a) : null;

    /// <summary>The pick context and the drawer of the frame being drawn (set by the form before it draws).</summary>
    public IMapPickContext? Picks { get; set; }
    public ComponentEditDrawer? Drawer { get; set; }

    /// <summary>The drawer hook (<see cref="ComponentEditDrawer.AfterField"/>), cached.</summary>
    public Action<EditNode> AfterField { get; }

    /// <summary>Finds the point's fields among the owner's children.</summary>
    public void Bind(EditNode owner)
    {
        _x = _y = _z = null;
        for (int i = 0, n = owner.Children.Count; i < n; i++)
        {
            var c = owner.Children[i];
            if (c.Name == _fields.X) _x = c;
            else if (c.Name == _fields.Y) _y = c;
            else if (c.Name == _fields.Z) _z = c;
        }
    }

    private void OnField(EditNode node)
    {
        if (Picks is not { } picks || _x == null || _y == null || !ReferenceEquals(node, _z ?? _y)) return;
        if (picks.TryConsumeLocationPick(PickPath, out var picked))
        {
            var at = picked.Local;
            _x.Binding?.SetBoxed(MathF.Round(at.X, 1));   // a click is not finer
            _y.Binding?.SetBoxed(MathF.Round(at.Y, 1));
            if (at.HasHeight && at.Z != 0f) _z?.Binding?.SetBoxed(MathF.Round(at.Z, 1));
            Drawer?.ValuesWrittenOutside();   // the cells re-read the values (CE-4986)
        }

        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.TreeNodeEx("Point##pointrow", ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.NoTreePushOnOpen | ImGuiTreeNodeFlags.SpanAvailWidth);
        ImGui.TableSetColumnIndex(1);
        if (picks.IsPickPendingFor(PickPath)) ImGui.TextColored(new Vector4(1f, 1f, 0f, 1f), "[Picking...]");
        else
        {
            if (ImGui.Button("Pick point on map##point")) picks.RequestLocationPick(PickPath);
            NodeEditor.Core.Widgets.KitProbe.Set(NodeEditor.Core.Widgets.KitProbe.PickMap, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());   // the place picks' one slot
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip(_z == null ? "Sets x and y." : "Sets x and y. A click on the flat map leaves the height (z) as it is.");
    }
}
