using System;
using System.Collections.Generic;
using ImGuiNET;

namespace Fdp.Presentation.Forms;

/// <summary>
/// ⭐ CE-6669 — a combo over a long list of names with a filter box on top: the filter clears at each opening and takes the keyboard, rows match by
/// substring (case ignored). The steady frame allocates nothing (the list is walked by index, the filter is the caller's field).
/// </summary>
public static class FilterableCombo
{
    public static bool Matches(string item, string filter) => filter.Length == 0 || item.Contains(filter, StringComparison.OrdinalIgnoreCase);

    /// <param name="shown">Rails: receives the rows drawn this frame.</param>
    public static bool Draw(string label, ref int index, string[] items, ref string filter, List<string>? shown = null)
    {
        string preview = index >= 0 && index < items.Length ? items[index] : "";
        if (!ImGuiNET.ImGui.BeginCombo(label, preview)) return false;
        if (ImGuiNET.ImGui.IsWindowAppearing()) { filter = ""; ImGuiNET.ImGui.SetKeyboardFocusHere(); }
        ImGuiNET.ImGui.InputTextWithHint("##filter", "filter", ref filter, 64);
        bool changed = false;
        for (int i = 0; i < items.Length; i++)
        {
            if (!Matches(items[i], filter)) continue;
            shown?.Add(items[i]);
            ImGuiNET.ImGui.PushID(i);
            if (ImGuiNET.ImGui.Selectable(items[i], i == index)) { index = i; changed = true; }
            ImGuiNET.ImGui.PopID();
        }
        ImGuiNET.ImGui.EndCombo();
        return changed;
    }
}
