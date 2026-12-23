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
                new List<AssetPickerRow>()));
            return;
        }

        var rows = new List<AssetPickerRow>();
        foreach (var r in pickers.TreeRows()) rows.Add(new AssetPickerRow(r.IsFolder, r.Label, r.Depth, r.ActivateScope, r.ActivateLabel));
        PanelSnapshot.Register(new AssetPickerPanelViewModel(
            PanelIdLiteral, PanelKindLiteral, true, name, pickers.OpenTitle, pickers.ListedCount, pickers.ShowHidden, rows));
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
public readonly record struct AssetPickerRow(bool IsFolder, string Label, int Depth, string ActivateScope, string ActivateLabel);

/// <summary>⭐⭐ CE-18002 — what the open picker is showing, as data.</summary>
/// <param name="PanelId">The declared literal <c>asset_picker</c> (one picker is open at a time per host).</param>
/// <param name="PanelKind"><c>asset-picker</c> — the same kind on every host.</param>
/// <param name="IsOpen">Whether a picker is open at all; ⛔ false is published too, so silence means "not instrumented".</param>
/// <param name="WindowName">⭐ The full ImGui window name (<c>"{Title}##picker"</c>) — the key every <c>/ui/imgui/*</c> route needs.</param>
/// <param name="Title">The visible title, without the <c>##picker</c> id.</param>
/// <param name="ListedCount">How many entries the current filter lists (⚠ not the row count: folders are rows too).</param>
/// <param name="ShowHidden">The hide tick's state (a task picker's <i>Show tests and demos</i>).</param>
/// <param name="Rows">The tree rows as last drawn; empty when closed or when the layout is not the tree.</param>
public sealed record AssetPickerPanelViewModel(
    string PanelId,
    string PanelKind,
    bool IsOpen,
    string? WindowName,
    string? Title,
    int ListedCount,
    bool ShowHidden,
    IReadOnlyList<AssetPickerRow> Rows) : IPanelViewModel
{
    /// <summary>⭐ The whole public shape, camelCase, through the shared serialiser — ⛔ never a formatted blob.</summary>
    public System.Text.Json.Nodes.JsonNode Dump() => PanelDump.Of(this);
}
