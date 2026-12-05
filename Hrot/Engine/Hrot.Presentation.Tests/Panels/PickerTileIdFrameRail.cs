using System;
using System.Collections.Generic;
using System.Linq;
using Hrot.Common.Constants;
using Hrot.Presentation.Tests.AddEntity;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Facades;
using Fdp.Presentation.Raylib;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using ImGuiNET;
using NodeEditor.Core.Interfaces;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ U-1c (docs/designs/training/DESIGN_Marksmanship_Training.md, scenario <c>mk-targets-placed</c>) — a picker tile's ImGui id is the ENTRY's stable id, never its filtered index: a <c>ui</c> row's
/// <c>imgui</c> path <c>"&lt;title&gt;##picker/##gallery_right/##gallery_tiles/&lt;entry id&gt;/##tile"</c> (the gallery; the Add Entity gallery has its side pane, so <c>##picker_split_left</c> comes after the title) names ONE entry whatever the filter shows. In a real frame (Xvfb): open a Grid request of three entries, activate the tile of
/// <c>Zulu</c> by that path, OK ⇒ the host gets Zulu; then type a filter that moves Zulu to filtered index 0 and the SAME path still picks Zulu. 🔴 Red-proof (compiles): the tile's <c>PushID(entry.Id)</c> back to
/// <c>PushID(i)</c> ⇒ the path resolves to another widget ⇒ red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class PickerTileIdFrameRail
{
    private const string Window = "Pick a type##picker";
    private static readonly string TilePath = Window + "/##gallery_right/##gallery_tiles/Zulu/##tile";

    private static PickerResult? Run(string filter, string? tilePath = null, bool gallery = false)
    {
        tilePath ??= TilePath;
        var registry = new PickerRegistry();
        PickerResult? got = null;
        registry.OpenPicker(new PickerRequest
        {
            ContextKey = gallery ? "rail.tileid.gallery" : "rail.tileid", Title = "Pick a type", Layout = PickerLayout.Grid, SelectionMode = PickerSelectionMode.Single,
            GroupSidebar = gallery ? new PickerGroupSidebar(new[] { "Letters" }) : null, InitialGroup = gallery ? "Letters" : null,
            ItemsProvider = () => new[] { "Alpha", "Message", "Zulu" }.Select(n => new PickerEntry(n, n, null, gallery ? "Letters" : null, null, null, n)),
        }, r => got = r);
        using var frame = UiFrameHarness.Begin(1000, 700);
        void Step(Action<ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() => { input?.Invoke(ImGui.GetIO()); registry.DrawFrame(); });
        }
        Step(null, 6);
        foreach (char ch in filter) Step(io => io.AddInputCharacter(ch));
        Step(null, 3);
        var (r, error) = ImGuiElements.Activate(tilePath);
        Assert.True(r.HasValue, error);
        Step(null, 3);
        var (ok, error2) = ImGuiElements.Activate(Window + "/OK");
        Assert.True(ok.HasValue, error2);
        Step(null, 4);
        return got;
    }

    [SkippableFact]
    public void TheTilePath_NamesTheEntryById_WhateverTheFilterShows()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        Assert.Equal("Zulu", Run("", gallery: true)?.First?.Id);       // Zulu is the third tile
        Assert.Equal("Zulu", Run("Zul", gallery: true)?.First?.Id);    // the filter leaves Zulu as the ONLY tile (index 0): the same path
    }

    private sealed class RecordingSpawn : ISpawnController
    {
        public readonly List<string> Calls = new();
        public void StartPlacementMode(long tkbType, string? initialPropertiesJson = null) => Calls.Add($"point {tkbType}");
        public void StartAreaAuthoringMode(string styleOverrideJson = "") => Calls.Add("area");
        public void StartAreaAuthoringMode(long tkbType, string styleOverrideJson = "") => Calls.Add($"area:{tkbType}");
        public void StartRouteAuthoringMode() => Calls.Add("route");
        public void StartZoneAuthoringMode(string styleOverrideJson = "") => Calls.Add("zone");
    }

    /// <summary>⭐ U-1c — the REAL Add Entity gallery, driven only by ui paths: the Targets group row, the tile of type 2024 by its TKB type id, <i>Place on map</i> ⇒ the point tool is armed for 2024 (what a scenario's
    /// <c>imgui</c> rows do before its <c>mapClick</c>).</summary>
    [SkippableFact]
    public void TheAddEntityGallery_PlacesATargetByItsTypeId_ThroughUiPathsOnly()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var spawn = new RecordingSpawn();
        var registry = new PickerRegistry();
        var action = new AddEntityAction(() => Map3D.Map3DTests.BuiltIn(), () => registry.OpenPicker, () => spawn, gallery: () => EntityTypeCatalogTests.ShippedGallery());
        Assert.True(action.Open(GlobalActionIds.AddEntityFriendly));
        using var frame = UiFrameHarness.Begin(1400, 900);
        void Step(int n = 1) { for (int i = 0; i < n; i++) frame.Step(() => registry.DrawFrame()); }
        const string P = "Add Friendly Entity##picker";
        Step(8);
        void Act(string path) { var (r, e) = ImGuiElements.Activate(path); Assert.True(r.HasValue, e); Step(4); }
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Targets/Targets");
        Act(P + "/##picker_split_left/##gallery_right/##gallery_tiles/2024/##tile");
        Act(P + "/Place on map##act_place");
        Assert.Equal(new[] { "point 2024" }, spawn.Calls);
    }
}
