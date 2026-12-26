using System;
using System.Collections.Generic;
using Fdp.Core;
using Fdp.Presentation.Raylib;
using Hrot.Common.Constants;
using Hrot.Editor.UiFrameRail;
using Hrot.Map.Common;
using Hrot.Presentation.Tests.AddEntity;
using Hrot.Presentation.Tests.Map3D;
using Hrot.UI.Common.AddEntity;
using Hrot.UI.Common.Facades;
using ImGuiNET;
using NodeEditor.UI.Picker;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-4953 (W-1; docs/UX/with-its-men-visual.svg, DESIGN_Add_Entity_Picker §2k.2) — the REAL Add Entity gallery in a frame (Xvfb): <i>Units ▸ Infantry Squad</i> shows the <i>with its men</i> switch in the footer row,
/// on its own row above the buttons (the mockup), one frame high, the blue info mark after its label; a person (<i>Rifleman</i>) and a type with child blueprints (<i>Tank Platoon</i>) show none; the switch ON then <i>Place on map</i> arms the point tool WITH the mark, switched OFF
/// it arms without. 🔴 Red-proofs (compile): ① <c>DrawFooterExtra</c> not wired in <c>BuildGalleryRequest</c> ⇒ no switch; ② <c>WithItsMenSwitch.Offered</c> → <c>true</c> ⇒ the person shows it; ③ <c>Place</c> ignoring <c>men.On</c> ⇒ the OFF placement carries the mark.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class WithItsMenSwitchFrameRail
{
    private const string P = "Add Friendly Entity##picker";
    private const string Tiles = P + "/##picker_split_left/##gallery_right/##gallery_tiles/";

    private sealed class RecordingSpawn : ISpawnController
    {
        public readonly List<string> Calls = new();
        public void StartPlacementMode(long tkbType, string? initialPropertiesJson = null) => Calls.Add($"point {tkbType} {initialPropertiesJson}");
        public void StartAreaAuthoringMode(string styleOverrideJson = "") => Calls.Add("area");
        public void StartAreaAuthoringMode(long tkbType, string styleOverrideJson = "") => Calls.Add($"area:{tkbType}");
        public void StartRouteAuthoringMode() => Calls.Add("route");
        public void StartZoneAuthoringMode(string styleOverrideJson = "") => Calls.Add("zone");
    }

    [SkippableFact]
    public void TheSwitchIsInTheFooterRow_ForASquadOnly_AndItDecidesWhetherThePlacementCarriesTheMark()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var tkb = new Fdp.Toolkit.Tkb.TkbDatabase();
        Hrot.Map.Definitions.Tkb.NedTkbCatalog.RegisterAll(tkb);
        var spawn = new RecordingSpawn();
        var registry = new PickerRegistry();
        var action = new AddEntityAction(() => tkb, () => registry.OpenPicker, () => spawn, gallery: () => EntityTypeCatalogTests.ShippedGallery());
        var men = action.WithItsMen;
        Assert.True(action.Open(GlobalActionIds.AddEntityFriendly));
        using var frame = UiFrameHarness.Begin(1400, 900);
        void Step(int n = 1) { for (int i = 0; i < n; i++) frame.Step(() => registry.DrawFrame()); }
        void Act(string path) { var (r, e) = ImGuiElements.Activate(path); Assert.True(r.HasValue, e); Step(4); }
        Step(8);
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Units/Units");

        // a squad: the switch is drawn, one frame high, a full width, left of the next footer item and on its row
        men.ClearDrawn();
        Act(Tiles + TkbEntityTypes.Unit_InfantrySquad + "/##tile");
        Assert.NotNull(men.LastDrawn);
        var d = men.LastDrawn!.Value;
        if (Environment.GetEnvironmentVariable("HROT_RAIL_SHOTS") is { Length: > 0 } dir) frame.Screenshot(System.IO.Path.Combine(dir, "with-its-men-on.png"));
        Assert.Equal(d.RowStart.Y, d.Min.Y, 1.0);                              // the switch starts its OWN row, at the left edge of the footer (mockup: above the buttons)
        Assert.Equal(d.RowStart.X, d.Min.X, 1.0);
        Assert.InRange(d.Max.Y - d.Min.Y, 15f, 40f);                          // a control one frame high
        Assert.True(d.Max.X - d.Min.X > 60f, "the label is inside the control");
        Assert.True(d.Info.X > d.Max.X && d.Info.Y >= d.Min.Y - 2f && d.Info.Y < d.Max.Y, "the blue info mark follows the label on the SAME row");
        Assert.True(d.Min.Y > 500f, "the switch sits at the picker's foot, not in the pane");

        // ON ⇒ the placement carries the mark
        Act(P + "/Place on map##act_place");
        Assert.Contains("$members", Assert.Single(spawn.Calls));

        // OFF ⇒ it does not: reopen, pick the squad, untick the switch, place
        spawn.Calls.Clear();
        Assert.True(action.Open(GlobalActionIds.AddEntityFriendly)); Step(8);
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Units/Units");
        Act(Tiles + TkbEntityTypes.Unit_InfantrySquad + "/##tile");
        Act(P + "/" + WithItsMenSwitch.EmptyId);   // ⭐ CE-13182 — the three choices: EMPTY places it alone
        Assert.False(men.On);
        Act(P + "/Place on map##act_place");
        Assert.DoesNotContain("$members", Assert.Single(spawn.Calls));
        Assert.True(men.On == false, "the switch is remembered for the session");

        // ⭐ CE-13182 (found walking T18) — AS ONE UNIT ⇒ one stochastic unit: the placement carries Aggregate.Resolution = Stochastic, never the men mark
        spawn.Calls.Clear();
        Assert.True(action.Open(GlobalActionIds.AddEntityFriendly)); Step(8);
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Units/Units");
        Act(Tiles + TkbEntityTypes.Unit_InfantrySquad + "/##tile");
        Act(P + "/" + WithItsMenSwitch.AsOneUnitId);
        Assert.True(men.AsOneUnit);
        Act(P + "/Place on map##act_place");
        var one = Assert.Single(spawn.Calls);
        Assert.Contains("\"Aggregate.Resolution\":3", one);
        Assert.DoesNotContain("$members", one);

        // a type with child blueprints, and a person: no switch
        men.On = true;
        Assert.True(action.Open(GlobalActionIds.AddEntityFriendly)); Step(8);
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Units/Units");
        men.ClearDrawn();
        Act(Tiles + TkbEntityTypes.Unit_TankPlatoon_Auto + "/##tile");
        Assert.Null(men.LastDrawn);
        Act(P + "/##picker_split_left/##gallery_groups/##grp_Soldiers/Soldiers");
        men.ClearDrawn();
        Act(Tiles + TkbEntityTypes.Infantry_Rifleman + "/##tile");
        Assert.Null(men.LastDrawn);
    }
}
