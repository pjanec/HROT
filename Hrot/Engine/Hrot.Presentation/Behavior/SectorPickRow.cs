using System;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Fdp.Presentation.Editing;
using Fdp.Toolkit.Vis2D.Gizmos;
using Hrot.Map.Definitions.Behavior;
using ImGuiNET;
using StructEdit.Core;

namespace Hrot.Presentation.Behavior;

/// <summary>
/// ⭐ <c>CE-4979</c> (walk 6 S-1; mockup docs/UX/defend-sector-visual.svg ①; docs/DESIGN_Orders_Params_Entity_Classes.md §"Pick sector on map") — the <i>Sector</i>
/// row of a params form whose DTO carries <see cref="SectorFieldsAttribute"/>: drawn right after the last sector field, it asks the map for a sector from the
/// apex field (<see cref="IMapPickContext.RequestSectorPick"/>) and writes the picked bearings (and range) into the form's fields — so it is ONE edit of the
/// form's buffer, committed with the rest on Apply (one undo step). Disabled until the apex is set. ⭐ Steady frame: no allocation (the values are read through
/// <see cref="IValueBinding.TryGetSpan"/>, the read-out text is rebuilt only when they change).
/// </summary>
public sealed class SectorPickRow
{
    /// <summary>The pick's key under the form's scope (no field has this path).</summary>
    public const string PickPath = "$.Sector";
    /// <summary>The disabled hint while the apex is unset.</summary>
    public const string NeedsApexHint = "pick the Position first";

    private readonly SectorFieldsAttribute _fields;
    private readonly string _anchor;
    private EditNode? _apex, _left, _right, _range;
    private float _shownLeft = float.NaN, _shownRight = float.NaN, _shownRange = float.NaN;
    private string _readout = "";

    private SectorPickRow(SectorFieldsAttribute fields)
    {
        _fields = fields;
        _anchor = fields.MaxRange ?? fields.Right;
        AfterField = OnField;
    }

    /// <summary>The row for <paramref name="paramsType"/>, or null when its DTO does not honour a sector.</summary>
    public static SectorPickRow? For(Type? paramsType)
        => paramsType?.GetCustomAttribute<SectorFieldsAttribute>() is { } a ? new SectorPickRow(a) : null;

    /// <summary>The pick context of the frame being drawn (set by the form before it draws).</summary>
    public IMapPickContext? Picks { get; set; }

    /// <summary>⭐ <c>CE-4986</c> — the form's drawer (set by the form before it draws): told after a pick writes the fields, so their cells show the new values.</summary>
    public Fdp.Presentation.Editing.ComponentEditDrawer? Drawer { get; set; }

    /// <summary>The drawer hook (<see cref="ComponentEditDrawer.AfterField"/>) — cached, so assigning it allocates nothing.</summary>
    public Action<EditNode> AfterField { get; }

    /// <summary>For rails: the read-out the row last showed ("300°→30° · 180 m").</summary>
    public string Readout => _readout;

    /// <summary>For rails: whether the apex is set (the button is enabled).</summary>
    public bool HasApex { get; private set; }

    /// <summary>Finds the sector's fields among the owner's children (index loop; no allocation).</summary>
    public void Bind(EditNode owner)
    {
        _apex = _left = _right = _range = null;
        for (int i = 0, n = owner.Children.Count; i < n; i++)
        {
            var c = owner.Children[i];
            if (c.Name == _fields.Apex) _apex = c;
            else if (c.Name == _fields.Left) _left = c;
            else if (c.Name == _fields.Right) _right = c;
            else if (_fields.MaxRange != null && c.Name == _fields.MaxRange) _range = c;
        }
    }

    /// <summary>Writes a picked sector into the form's fields (the consume side; a rail calls it directly).</summary>
    public void Apply(PickedSector s)
    {
        _left?.Binding?.SetBoxed(new Fdp.Core.Bearing(s.Left));
        _right?.Binding?.SetBoxed(new Fdp.Core.Bearing(s.Right));
        _range?.Binding?.SetBoxed(s.MaxRange <= 0f ? 0f : MathF.Round(s.MaxRange));   // ⭐ CE-4985 — 0 too: a pick ended with Enter ("no limit") clears an earlier range; ⭐ whole metres (a click is not finer — the field read 200.19757)
        Drawer?.ValuesWrittenOutside();   // ⭐ CE-4986 — the cells re-read the values
    }

    private void OnField(EditNode node)
    {
        if (node.Name != _anchor || _left == null || _right == null) return;
        var picks = Picks;
        if (picks != null && picks.TryConsumeSectorPick(PickPath, out var picked)) Apply(picked);

        HasApex = TryReadXY(_apex, out var apex) && apex != Vector2.Zero;
        UpdateReadout(ReadFloat(_left), ReadFloat(_right), _range != null ? ReadFloat(_range) : 0f);

        ImGui.TableNextRow();
        ImGui.TableSetColumnIndex(0);
        ImGui.TreeNodeEx("Sector##sectorrow", ImGuiTreeNodeFlags.Leaf | ImGuiTreeNodeFlags.NoTreePushOnOpen | ImGuiTreeNodeFlags.SpanAvailWidth);
        ImGui.TableSetColumnIndex(1);
        if (picks == null) { ImGui.TextUnformatted(_readout); return; }
        if (picks.IsPickPendingFor(PickPath))
            ImGui.TextColored(new Vector4(1f, 1f, 0f, 1f), "[Picking...]");
        else
        {
            if (!HasApex) ImGui.BeginDisabled();
            if (ImGui.Button("Pick sector on map##sector"))
                picks.RequestSectorPick(PickPath, new Fdp.Core.WorldPoint(apex.X, apex.Y, 0f), _range != null);
            NodeEditor.Core.Widgets.KitProbe.Set(NodeEditor.Core.Widgets.KitProbe.PickSector, ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            if (!HasApex) ImGui.EndDisabled();
        }
        ImGui.SameLine();
        if (HasApex) ImGui.TextUnformatted(_readout);
        else ImGui.TextDisabled(NeedsApexHint);
    }

    private void UpdateReadout(float left, float right, float range)
    {
        if (left == _shownLeft && right == _shownRight && range == _shownRange) return;
        _shownLeft = left; _shownRight = right; _shownRange = range;
        _readout = FormatReadout(left, right, range);
    }

    /// <summary>"300°→30° · 180 m" — compass degrees (normalised), the range only when set; "not set" when both edges are 0. Invariant culture.</summary>
    public static string FormatReadout(float left, float right, float range)
    {
        if (left == 0f && right == 0f) return "not set";
        static string Deg(float d) => (((d % 360f) + 360f) % 360f).ToString("0", CultureInfo.InvariantCulture) + "°";
        string s = Deg(left) + "→" + Deg(right);
        return range > 0f ? s + " · " + range.ToString("0", CultureInfo.InvariantCulture) + " m" : s;
    }

    private static float ReadFloat(EditNode? node)
    {
        if (node?.Binding is not { } b) return 0f;
        if (b.TryGetSpan(out var bytes) && bytes.Length >= 4) return MemoryMarshal.Read<float>(bytes);
        return b.GetBoxed() switch { Fdp.Core.Bearing br => br.Degrees, float f => f, _ => 0f };
    }

    private static bool TryReadXY(EditNode? node, out Vector2 xy)
    {
        xy = default;
        if (node?.Binding is not { } b) return false;
        if (b.TryGetSpan(out var bytes) && bytes.Length >= 8) { xy = new Vector2(MemoryMarshal.Read<float>(bytes), MemoryMarshal.Read<float>(bytes.Slice(4))); return true; }   // PointLink / WorldPoint: Local.X, Local.Y first
        switch (b.GetBoxed())
        {
            case Fdp.Toolkit.Replication.PointLink p: xy = new Vector2(p.Local.X, p.Local.Y); return true;
            case Fdp.Core.WorldPoint w: xy = new Vector2(w.X, w.Y); return true;
            default: return false;
        }
    }
}
