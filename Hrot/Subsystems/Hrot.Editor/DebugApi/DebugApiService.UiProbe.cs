using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Hrot.Editor.DebugApi
{
    public sealed partial class DebugApiService
    {
        /// <summary>
        /// ⭐⭐ CE-18012 (docs/DESIGN_Simulated_User_Input.md §7.2a) — the kit's inner clickables as last drawn, by name:
        /// a list's <i>Add</i> chip, a popup menu's rows, an entity field's <i>Pick on the map</i>, the long list's filter box …
        /// <para>📌 Why: these are drawn INSIDE widgets, so they have no addressable ImGui window and no label a caller could hash —
        /// <c>POST /ui/imgui/activate</c> cannot reach them. 📐 Measured on the T8a walk: the carrier's <i>Crew &amp; cargo ▸ Seats ▸
        /// Put aboard…</i> chip answered to nothing, and its real label turned out to be <c>"        Put aboard..."</c> (eight spaces,
        /// `FieldTable.cs:530`) inside several <c>PushID</c> scopes.</para>
        /// <para>⭐ The rectangles already EXIST — <c>NodeEditor.Core.Widgets.KitProbe</c> records them every frame for the frame rails
        /// (*"nothing in the product reads it"*). ⛔ This adds no recording and no cost: it only puts what the rails already see on the
        /// HTTP surface, so a walking agent can click what a person clicks. ⚠ Each slot is the LAST widget of its kind drawn that
        /// frame — read it right after the frame that drew the form you mean.</para>
        /// </summary>
        public UiAnswer GetUiProbe()
        {
            if (NoWindow() is { } no) return no;
            var slots = new JsonArray();
            foreach (var (slot, name) in ProbeSlotNames())
            {
                if (!NodeEditor.Core.Widgets.KitProbe.TryGet(slot, out var min, out var max)) continue;
                slots.Add(new JsonObject
                {
                    ["slot"] = slot, ["name"] = name,
                    // ⭐⭐ CE-18020 — WHEN it was drawn. ⛔ KitProbe never clears a slot, so without this every slot reads as if it were
                    //   drawn now: measured on the Orders tab, where `list.add` was published from an older frame and a click on it did
                    //   nothing. ⚠ `ageFrames` > a few ⇒ the widget is NOT on screen now; do not click it.
                    ["frame"] = NodeEditor.Core.Widgets.KitProbe.FrameOf(slot),
                    ["ageFrames"] = NodeEditor.Core.Widgets.KitProbe.CurrentFrame - NodeEditor.Core.Widgets.KitProbe.FrameOf(slot),
                    ["x"] = min.X, ["y"] = min.Y, ["x2"] = max.X, ["y2"] = max.Y,
                    ["centreX"] = (min.X + max.X) * 0.5f, ["centreY"] = (min.Y + max.Y) * 0.5f,
                });
            }
            // ⭐⭐ CE-18016 — ImGui's OWN view of the pointer, so a click that "does nothing" can be told apart from a click ImGui never saw.
            //   📌 Why: a live click at the published ##speed rect types fine while the same click on a combo never opens it, and the frame
            //   rail (TheWaypointFormIsDrivableTests) proves the widget is correct ⇒ the difference is what reaches `io`, and nothing on the
            //   HTTP surface showed `io`. ⚠ `ImGuiInput.cs:66` only calls AddMousePosEvent when `wantSetMousePos` is FALSE: if this reads
            //   true, ImGui is driving the cursor and the injected position never lands.
            var io = ImGuiNET.ImGui.GetIO();
            var imgui = new JsonObject
            {
                ["mouseX"] = io.MousePos.X, ["mouseY"] = io.MousePos.Y,
                ["mouseDown0"] = io.MouseDown[0],
                ["wantSetMousePos"] = io.WantSetMousePos,
                ["wantCaptureMouse"] = io.WantCaptureMouse,
                ["wantTextInput"] = io.WantTextInput,
                ["navActive"] = io.NavActive,
                ["anyPopupOpen"] = ImGuiNET.ImGui.IsPopupOpen("", ImGuiNET.ImGuiPopupFlags.AnyPopupId | ImGuiNET.ImGuiPopupFlags.AnyPopupLevel),
                ["hoveredWindow"] = ImGuiNET.ImGui.IsWindowHovered(ImGuiNET.ImGuiHoveredFlags.AnyWindow),
                // ⭐⭐ CE-18020 — is the pointer over an ITEM, or merely over a window? 📌 The distinction CE-18018 turned on: a control can be
                //   drawn, have a published rectangle, and still not hit-test (it was clipped). `hoveredWindow` says only that SOME window is
                //   under the pointer; this says whether anything CLICKABLE is.
                ["anyItemHovered"] = ImGuiNET.ImGui.IsAnyItemHovered(),
                ["anyItemActive"] = ImGuiNET.ImGui.IsAnyItemActive(),
            };

            return UiOk(new JsonObject
            {
                ["slots"] = slots,
                ["imgui"] = imgui,
                ["currentFrame"] = NodeEditor.Core.Widgets.KitProbe.CurrentFrame,
                ["note"] = "each slot is the LAST widget of its kind drawn; click it with POST /ui/input {click:{x:centreX,y:centreY}} "
                         + "(a move in the same events list first is more reliable). ⛔ CE-18020: a slot is NEVER cleared, so check "
                         + "ageFrames — more than a few frames means the widget is not on screen now and clicking its point does nothing.",
            });
        }

        /// <summary>⭐ The names of the probe's slots — the one place the kit's numbering is spelled out for a caller.</summary>
        private static IEnumerable<(int Slot, string Name)> ProbeSlotNames()
        {
            for (int i = 0; i < 9; i++) yield return (NodeEditor.Core.Widgets.KitProbe.MenuRow + i, $"menu.row{i}");
            for (int i = 0; i < 8; i++) yield return (NodeEditor.Core.Widgets.KitProbe.KindRow + i, $"add.kind{i}");
            for (int i = 0; i < 8; i++) yield return (NodeEditor.Core.Widgets.KitProbe.CandidateRow + i, $"entityField.candidate{i}");
            yield return (NodeEditor.Core.Widgets.KitProbe.Entry + 0, "entityField.pickOnMap");
            yield return (NodeEditor.Core.Widgets.KitProbe.Entry + 1, "entityField.byKey");
            yield return (NodeEditor.Core.Widgets.KitProbe.Entry + 2, "entityField.clear");
            yield return (NodeEditor.Core.Widgets.KitProbe.Entry + 3, "entityField.search");
            for (int i = 0; i < 7; i++) yield return (NodeEditor.Core.Widgets.KitProbe.Chip + i, $"chipRow.chip{i}");
            yield return (NodeEditor.Core.Widgets.KitProbe.ChipAdd, "chipRow.add");
            yield return (NodeEditor.Core.Widgets.KitProbe.ListHandle, "list.handle");
            yield return (NodeEditor.Core.Widgets.KitProbe.ListBody, "list.body");
            yield return (NodeEditor.Core.Widgets.KitProbe.ListMenuButton, "list.menuButton");
            yield return (NodeEditor.Core.Widgets.KitProbe.HeaderFilter, "list.filter");
            yield return (NodeEditor.Core.Widgets.KitProbe.HeaderPrev, "list.prev");
            yield return (NodeEditor.Core.Widgets.KitProbe.HeaderNext, "list.next");
            yield return (NodeEditor.Core.Widgets.KitProbe.HeaderFold, "list.fold");
            yield return (NodeEditor.Core.Widgets.KitProbe.TextCell, "table.textCell");
            yield return (NodeEditor.Core.Widgets.KitProbe.SetBox, "table.setBox");
            yield return (NodeEditor.Core.Widgets.KitProbe.ResetMark, "table.reset");
            yield return (NodeEditor.Core.Widgets.KitProbe.ShowOnMap, "table.showOnMap");
            yield return (NodeEditor.Core.Widgets.KitProbe.EntityChip, "entityField.chip");
            yield return (NodeEditor.Core.Widgets.KitProbe.ListAdd, "list.add");          // ⭐ the Seats list's "Put aboard…"
            yield return (NodeEditor.Core.Widgets.KitProbe.PickMap, "row.pickMap");
            yield return (NodeEditor.Core.Widgets.KitProbe.PickSector, "row.pickSector");
        }
    }
}
