using System;
using Fdp.Presentation.Editing;
using ImGuiNET;
using StructEdit.Core;

namespace Hrot.Presentation.Behavior;

/// <summary>
/// ⭐ <c>CE-15024</c> (found walking tutorial T80; docs/DESIGN_Orders_Params_Entity_Classes.md) — the <i>Place</i> row of a params form whose DTO keeps its place as bare
/// <c>X</c> / <c>Y</c> (<c>/ Z</c>) numbers (<i>Fire at point</i>, <i>Suppress</i>, <i>Baton charge</i>, <i>Carry casualty</i>, <i>Door locksmith</i>): drawn right after them, it asks the
/// map for a point and writes the three numbers — ONE edit of the form's buffer, as <see cref="SectorPickRow"/>. ⛔ Before, an author read coordinates off the map and typed them.
/// ⭐ By the FIELDS, not by an attribute, so a DTO cannot be written without it. The stored JSON is unchanged. Steady frame: no allocation.
/// </summary>
public sealed class PlacePickRow
{
    /// <summary>The pick's key under the form's scope (no field has this path).</summary>
    public const string PickPath = "$.PlaceXY";

    private EditNode? _x, _y, _z;

    private PlacePickRow() => AfterField = OnField;

    /// <summary>The row for <paramref name="paramsType"/>, or null when it has no float <c>X</c> and <c>Y</c> of its own.</summary>
    public static PlacePickRow? For(Type? paramsType)
        => paramsType?.GetField("X")?.FieldType == typeof(float) && paramsType.GetField("Y")?.FieldType == typeof(float) ? new PlacePickRow() : null;

    /// <summary>The pick context of the frame being drawn (set by the form before it draws).</summary>
    public IMapPickContext? Picks { get; set; }

    /// <summary>The form's drawer: told after a pick writes the fields, so their cells show the new values (CE-4986).</summary>
    public ComponentEditDrawer? Drawer { get; set; }

    /// <summary>The drawer hook (<see cref="ComponentEditDrawer.AfterField"/>) — cached, so assigning it allocates nothing.</summary>
    public Action<EditNode> AfterField { get; }

    /// <summary>Finds the numbers among the owner's children (index loop; no allocation).</summary>
    public void Bind(EditNode owner)
    {
        _x = _y = _z = null;
        for (int i = 0, n = owner.Children.Count; i < n; i++)
        {
            var c = owner.Children[i];
            if (c.Name == "X") _x = c; else if (c.Name == "Y") _y = c; else if (c.Name == "Z") _z = c;
        }
    }

    private void OnField(EditNode node)
    {
        if (!ReferenceEquals(node, _z ?? _y) || Picks is not { } picks) return;
        if (picks.TryConsumeLocationPick(PickPath, out var at))
        {
            _x?.Binding?.SetBoxed(MathF.Round(at.Local.X, 1));   // a click is not finer
            _y?.Binding?.SetBoxed(MathF.Round(at.Local.Y, 1));
            _z?.Binding?.SetBoxed(MathF.Round(at.Local.Z, 1));
            Drawer?.ValuesWrittenOutside();
        }
        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.TreeNodeEx("Place##placerow", ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.NoTreePushOnOpen | ImGuiTreeNodeFlags.SpanAvailWidth);
        ImGui.TableSetColumnIndex(1);
        if (picks.IsPickPendingFor(PickPath)) ImGui.TextColored(new System.Numerics.Vector4(1f, 1f, 0f, 1f), "[Picking...]");
        else if (ImGui.Button("Pick on map##place")) picks.RequestLocationPick(PickPath);
    }
}
