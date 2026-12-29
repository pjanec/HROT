using System;
using System.Linq;
using System.Numerics;
using System.Collections.Generic;
using Hrot.Map.Common.Components;
using Hrot.UI.Common.Panels;
using ImGuiNET;
using Raylib_cs;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐⭐ CE-18016 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the waypoint form must be DRIVABLE, not merely readable: an agent walking a
/// tutorial has to set a waypoint's <c>Hold</c>, and the only ways in are a click on the combo and a click on one of its items.
/// <para>📌 Why this rail exists: against the LIVE editor a click at the published <c>##hold</c> rect never opened the popup, while a click
/// at the published <c>##speed</c> rect plus <c>text:"7"</c> DID set the speed — so clicks reach the window and the fault is specific to the
/// combo. ⛔ A live probe could not say whether that is the widget or the live input path; this rail drives ImGui's own io, so a GREEN here
/// means the widget is fine and the live path is at fault.</para>
/// </summary>
[Collection("UiFrame")]
public class TheWaypointFormIsDrivableTests
{
    private sealed class State : Hrot.ScenarioEditor.Gizmos.IRouteWaypointEditorState
    {
        private RouteWaypoint _wp = new() { Position = new Vector3(652, 200, 0), TargetSpeed = 5f };
        public int SelectedVertexIndex => 0;
        public ref RouteWaypoint GetSelectedWaypointRef() => ref _wp;
        public int Commits;
        public void CommitEdits() => Commits++;
    }

    private static void Pos(ImGuiIOPtr io, float x, float y)
    {
        io.AddMousePosEvent(x, y);
        Raylib.SetMousePosition((int)MathF.Round(x), (int)MathF.Round(y));
    }

    [SkippableFact]
    public void ClickingTheHoldCombo_OpensIt_AndClickingUnload_SetsTheHold()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        var state = new State();
        var panel = new WaypointEditorPanel(() => state);

        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(640, 480);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGui.GetIO());
                ImGui.SetNextWindowPos(Vector2.Zero); ImGui.SetNextWindowSize(new Vector2(620, 460));
                if (ImGui.Begin("rail")) panel.DrawContent();
                ImGui.End();
            });
        }
        WaypointEditorControl? Find(string id) => panel.BuildViewModel("p", "k").Controls?.FirstOrDefault(c => c.Id == id) is { Id: not null } c ? c : null;

        // ① settle, then learn where the combo is drawn
        Step(null, 4);
        var hold = Find("##hold");
        Assert.True(hold is { } h0 && h0.X2 > h0.X, "the Hold combo published no rectangle");
        float cx = (hold!.Value.X + hold.Value.X2) / 2f, cy = (hold.Value.Y + hold.Value.Y2) / 2f;

        // ② click it, exactly as the live walker does
        Step(io => Pos(io, cx, cy), 2);
        Step(io => { Pos(io, cx, cy); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io, cx, cy); io.AddMouseButtonEvent(0, false); }, 2);

        var items = panel.BuildViewModel("p", "k").Controls!.Where(c => c.Id.StartsWith("##hold/", StringComparison.Ordinal)).ToArray();
        Assert.True(items.Length > 0, "clicking the Hold combo did not open its popup — no item was drawn");

        // ③ click Unload — ⚠ re-read the rect from the SETTLED popup: the one captured in the frame it opened can still move
        Step(null, 2);
        var fresh = panel.BuildViewModel("p", "k").Controls!.Where(c => c.Id.StartsWith("##hold/", StringComparison.Ordinal)).ToArray();
        Assert.True(fresh.Length > 0, "the popup closed before its items could be clicked");
        var unload = fresh.Single(c => c.Id == "##hold/Unload");
        float ux = (unload.X + unload.X2) / 2f, uy = (unload.Y + unload.Y2) / 2f;
        Step(io => Pos(io, ux, uy), 2);
        Step(io => { Pos(io, ux, uy); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io, ux, uy); io.AddMouseButtonEvent(0, false); }, 2);

        Assert.Equal("Unload", panel.BuildViewModel("p", "k").Hold);
    }

    /// <summary>⭐ <c>CE-6699</c> — the unit a Pickup waypoint waits for is chosen by NAME. 🔴 Red-proof: the combo removed ⇒ no <c>##unit</c> item.</summary>
    [SkippableFact]
    public void CE6699_APickupWaypoint_PicksItsUnitByName()
    {
        Skip.IfNot(Hrot.Editor.UiFrameRail.UiFrameHarness.IsAvailable(), Hrot.Editor.UiFrameRail.UiFrameHarness.UnavailableReason);
        var state = new State();
        state.GetSelectedWaypointRef().Hold = Fdp.Toolkit.Navigation.RouteHold.Pickup;
        var panel = new WaypointEditorPanel(() => state) { Units = into => { into.Add((41, "Alpha Squad")); into.Add((42, "Bravo Squad")); } };

        using var frame = Hrot.Editor.UiFrameRail.UiFrameHarness.Begin(640, 480);
        new Fdp.Presentation.Fonts.EditorFontService().Initialize(1f, 1f);
        void Step(Action<ImGuiIOPtr>? input = null, int n = 1)
        {
            for (int i = 0; i < n; i++) frame.Step(() =>
            {
                input?.Invoke(ImGui.GetIO());
                ImGui.SetNextWindowPos(Vector2.Zero); ImGui.SetNextWindowSize(new Vector2(620, 460));
                if (ImGui.Begin("rail")) panel.DrawContent();
                ImGui.End();
            });
        }
        WaypointEditorControl? Find(string id) => panel.BuildViewModel("p", "k").Controls?.FirstOrDefault(c => c.Id == id) is { Id: not null } c ? c : null;

        // ① settle, then learn where the combo is drawn
        Step(null, 4);
        var hold = Find("##unit");
        Assert.True(hold is { } h0 && h0.X2 > h0.X, "the unit combo published no rectangle");
        float cx = (hold!.Value.X + hold.Value.X2) / 2f, cy = (hold.Value.Y + hold.Value.Y2) / 2f;

        // ② click it, exactly as the live walker does
        Step(io => Pos(io, cx, cy), 2);
        Step(io => { Pos(io, cx, cy); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io, cx, cy); io.AddMouseButtonEvent(0, false); }, 2);

        var items = panel.BuildViewModel("p", "k").Controls!.Where(c => c.Id.StartsWith("##unit/", StringComparison.Ordinal)).ToArray();
        Assert.True(items.Length > 0, "clicking the unit combo did not open its popup — no item was drawn");

        // ③ click Unload — ⚠ re-read the rect from the SETTLED popup: the one captured in the frame it opened can still move
        Step(null, 2);
        var fresh = panel.BuildViewModel("p", "k").Controls!.Where(c => c.Id.StartsWith("##unit/", StringComparison.Ordinal)).ToArray();
        Assert.True(fresh.Length > 0, "the popup closed before its items could be clicked");
        var unload = fresh.Single(c => c.Id == "##unit/Bravo Squad");
        float ux = (unload.X + unload.X2) / 2f, uy = (unload.Y + unload.Y2) / 2f;
        Step(io => Pos(io, ux, uy), 2);
        Step(io => { Pos(io, ux, uy); io.AddMouseButtonEvent(0, true); });
        Step(io => { Pos(io, ux, uy); io.AddMouseButtonEvent(0, false); }, 2);

        Assert.Equal(42, panel.BuildViewModel("p", "k").HoldUnit);
    }
}
