using System.Collections.Generic;
using Fdp.Diagnostics.Contracts.Panels;
using NodeEditor.UI.Picker;

namespace Hrot.UI.Common.AddEntity;

/// <summary>
/// ⭐⭐ CE-18002 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the OPEN picker, published as a panel so an agent can READ what a dialog
/// offers instead of guessing its labels.
/// <para>📌 Why it exists, measured on the T8a tutorial walk: <c>POST /ui/imgui/activate</c> only HASHES the label, so
/// <c>New Scenario##picker/demo-city</c>, <c>/Blank, on a terrain</c> and <c>/Terrains</c> ALL resolve — an unknown label is
/// indistinguishable from a real one. CE-18000 made the dialog NAMEABLE; this makes it READABLE.</para>
/// <para>⭐ Published from <see cref="PickerRegistry.FrameObserver"/>, which the ONE picker factory
/// (<c>EntityAuthoring.CreatePickers</c>) wires ⇒ every host that draws a picker publishes it, by construction.</para>
/// <para>⚠ The rows are the TREE LAYOUT's rows as last drawn — what a person sees, folders included; a picker drawn in another layout
/// reports none, and says so by an empty list rather than by being absent.</para>
/// </summary>
public static class AssetPickerPanel
{
    /// <summary>⭐ The panel id every host publishes the open picker under (a singleton per host: one picker is open at a time).</summary>
    public const string PanelIdLiteral = "asset_picker";

    /// <summary>⭐⭐ The KIND — identical on every host, so a cross-host comparison groups by it.</summary>
    public const string PanelKindLiteral = "asset-picker";

    /// <summary>
    /// ⭐ Publishes <paramref name="pickers"/>'s open picker, or an explicitly CLOSED model when none is open.
    /// <para>⛔ The closed model is published on purpose: *"no picker is open"* and *"this host never instruments the picker"* are
    /// different facts, and only the second is a defect.</para>
    /// </summary>
    public static void Publish(PickerRegistry pickers)
    {
        PanelSnapshot.DeclareInstrumented(PanelIdLiteral);
        if (!PanelSnapshot.CaptureEnabled) return;

        var name = pickers.OpenWindowName;
        if (string.IsNullOrEmpty(name))
        {
            PanelSnapshot.Register(new AssetPickerPanelViewModel(PanelIdLiteral, PanelKindLiteral, false, null, null, 0, false,
                new List<AssetPickerRow>(), new List<AssetPickerButton>(), null, null, -1, "", "", new List<AssetPickerEntry>()));
            return;
        }

        var rows = new List<AssetPickerRow>();
        foreach (var r in pickers.TreeRows())
            rows.Add(new AssetPickerRow(r.IsFolder, r.Label, r.Depth, r.ActivateScope, r.ActivateLabel,
                r.Rect.X, r.Rect.Y, r.Rect.Z, r.Rect.W,
                r.IsFolder ? r.ToggleX : 0f, (r.Rect.Y + r.Rect.W) * 0.5f));
        var buttons = new List<AssetPickerButton>();
        foreach (var b in pickers.Buttons())
            buttons.Add(new AssetPickerButton(b.Label, b.ActivateLabel, b.Enabled,
                b.Rect.X, b.Rect.Y, b.Rect.Z, b.Rect.W));
        var choice = pickers.CurrentChoice();
        var listed = new List<AssetPickerEntry>();
        foreach (var e in pickers.ListedEntries()) listed.Add(new AssetPickerEntry(e.Id, e.Name, e.Rect.X, e.Rect.Y, e.Rect.Z, e.Rect.W));
        PanelSnapshot.Register(new AssetPickerPanelViewModel(
            PanelIdLiteral, PanelKindLiteral, true, name, pickers.OpenTitle, pickers.ListedCount, pickers.ShowHidden, rows, buttons,
            choice?.Id, choice?.Name, pickers.FocusedRow, pickers.SearchText, pickers.LayoutName, listed));
    }
}

/// <summary>⭐ CE-18002 / CE-18003 — one row of the picker's tree as a person sees it, AND how a machine clicks it.</summary>
/// <param name="IsFolder">A folder row (its chevron opens it) rather than a pickable entry.</param>
/// <param name="Label">⭐ What a PERSON reads. ⛔⛔ NOT the widget's id — activating this string does nothing (measured, CE-18003).</param>
/// <param name="Depth">Indent level in the tree, 0 at the root.</param>
/// <param name="ActivateScope">⭐⭐ The ImGui <c>PushID</c> scope: a folder's full path, an entry's id.</param>
/// <param name="ActivateLabel">⭐⭐ The widget's own label (<c>##row</c> / <c>##sel</c>). ⇒ click the row with
/// <c>POST /ui/imgui/activate {segments:[windowName, activateScope, activateLabel]}</c> — ⚠ <c>segments</c>, not <c>path</c>, because a
/// scope may contain <c>/</c> and the path grammar splits on it.</param>
/// <param name="X">The row's left edge in window pixels, as last drawn.</param>
/// <param name="Y">Its top edge.</param>
/// <param name="X2">Its right edge.</param>
/// <param name="Y2">Its bottom edge.</param>
/// <param name="ToggleX">⭐⭐ CE-18004 — a FOLDER's chevron centre X (0 for an entry): <c>POST /ui/input {click:{x:toggleX, y:centreY}}</c>
/// opens or closes it. ⛔ <c>activate</c> cannot: the node is <c>OpenOnArrow</c> and its open state moves on an arrow click or a
/// double-click, neither of which a nav activation is (measured, CE-18004).</param>
/// <param name="CentreY">The row's vertical centre — the y to click for either the chevron or the row itself.</param>
public readonly record struct AssetPickerRow(bool IsFolder, string Label, int Depth, string ActivateScope, string ActivateLabel,
    float X, float Y, float X2, float Y2, float ToggleX, float CentreY);

/// <summary>⭐⭐ CE-18002 — what the open picker is showing, as data.</summary>
/// <param name="PanelId">The declared literal <c>asset_picker</c> (one picker is open at a time per host).</param>
/// <param name="PanelKind"><c>asset-picker</c> — the same kind on every host.</param>
/// <param name="IsOpen">Whether a picker is open at all; ⛔ false is published too, so silence means "not instrumented".</param>
/// <param name="WindowName">⭐ The full ImGui window name (<c>"{Title}##picker"</c>) — the key every <c>/ui/imgui/*</c> route needs.</param>
/// <param name="Title">The visible title, without the <c>##picker</c> id.</param>
/// <param name="ListedCount">How many entries the current filter lists (⚠ not the row count: folders are rows too).</param>
/// <param name="ShowHidden">The hide tick's state (a task picker's <i>Show tests and demos</i>).</param>
/// <param name="Rows">The tree rows as last drawn; empty when closed or when the layout is not the tree.</param>
/// <param name="ChosenId">⭐⭐ CE-18007 — the id of the entry a confirm would act on (the selection, else the keyboard focus), or null.
/// ⛔ Without it, "my click did not select" and "the confirm button did nothing" are the same observation.</param>
/// <param name="ChosenName">That entry's display name, or null.</param>
/// <param name="FocusedRow">The Tree layout's focused row index, or -1.</param>
/// <param name="SearchText">⭐⭐ CE-18014 — what the search box HOLDS. ⚠ `/ui/imgui/type` APPENDS, so without this a second search
/// silently looks for both strings glued together.</param>
/// <param name="Layout">The layout in force; ⛔ <c>Rows</c> is published for <c>Tree</c> only.</param>
/// <param name="Listed">⭐⭐ CE-18014 — the entries the filter LISTS, whatever the layout (the Grid / Standard pickers published nothing
/// before). ⛔ No rectangles: this says WHAT is offered, not where it is drawn.</param>
/// <param name="Buttons">⭐⭐ CE-18004 — the footer buttons as last drawn. ⛔ Without these a caller cannot press <i>Create</i>: an
/// action's ImGui label is <c>"{Label}##act_{Id}"</c>, which no caller could guess, and <c>activate</c> cannot tell a wrong label
/// from a right one (measured: <c>Create</c>, <c>Create##create</c>, <c>OK</c> and <c>Open</c> all "resolved" and none pressed).</param>
public sealed record AssetPickerPanelViewModel(
    string PanelId,
    string PanelKind,
    bool IsOpen,
    string? WindowName,
    string? Title,
    int ListedCount,
    bool ShowHidden,
    IReadOnlyList<AssetPickerRow> Rows,
    IReadOnlyList<AssetPickerButton> Buttons,
    string? ChosenId,
    string? ChosenName,
    int FocusedRow,
    string SearchText,
    string Layout,
    IReadOnlyList<AssetPickerEntry> Listed) : IPanelViewModel
{
    /// <summary>⭐ The whole public shape, camelCase, through the shared serialiser — ⛔ never a formatted blob.</summary>
    public System.Text.Json.Nodes.JsonNode Dump() => PanelDump.Of(this);
}

/// <summary>⭐ CE-18004 — a footer button of the open picker: what it reads, how to press it, whether it is enabled, and where it is.</summary>
/// <param name="Label">What a PERSON reads.</param>
/// <param name="ActivateLabel">⭐ The full ImGui label for <c>POST /ui/imgui/activate {segments:[windowName, activateLabel]}</c>.</param>
/// <param name="Enabled">⛔ False ⇒ pressing it does nothing; the picker greys it with a reason.</param>
/// <param name="X">Left edge in window pixels.</param>
/// <param name="Y">Top edge.</param>
/// <param name="X2">Right edge.</param>
/// <param name="Y2">Bottom edge.</param>
public readonly record struct AssetPickerButton(string Label, string ActivateLabel, bool Enabled, float X, float Y, float X2, float Y2);

/// <summary>⭐ CE-18014 — one entry the picker's filter lists: its id and the name a person reads.</summary>
/// <param name="Id">The entry's stable id — also its tile's <c>PushID</c> scope.</param>
/// <param name="Name">What a person reads.</param>
/// <param name="X">⭐ CE-18014 — the GRID tile's rectangle, or 0 when the layout draws no tile (the Tree publishes its own rows).</param>
/// <param name="Y">Top edge.</param>
/// <param name="X2">Right edge.</param>
/// <param name="Y2">Bottom edge.</param>
public readonly record struct AssetPickerEntry(string Id, string Name, float X, float Y, float X2, float Y2);
