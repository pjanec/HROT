using System.Collections.Generic;
using System;
using System.Numerics;
using System.Text.Json;
using ImGuiNET;

namespace GizmoMap.Presentation
{
    /// <summary>
    /// Schedules and renders a JSON-defined context menu using ImGui popups.
    ///
    /// Usage pattern:
    ///   1. Call <see cref="Schedule"/> from input handling code when a right-click is detected.
    ///   2. Call <see cref="DrawScheduled"/> inside an rlImGui Begin/End block each frame.
    ///
    /// The menu JSON format is an array of <c>ContextMenuItem</c> objects:
    /// <code>
    /// [
    ///   { "id": 1, "label": "Do Something", "shortcut": "S", "enabled": true },
    ///   { "separator": true },
    ///   { "label": "Submenu", "children": [ { "id": 2, "label": "Sub-item" } ] }
    /// ]
    /// </code>
    /// </summary>
    public sealed class ContextMenuAdapter
    {
        private const string PopupId = "##GizmoCtxMenu";

        private bool   _requestOpen;
        private long   _pendingAnchorId;
        private string? _pendingMenuJson;
        private readonly List<MenuItemInfo> _drawing = new(), _shown = new();

        /// <summary>⭐ CE-1994 — one item the open menu drew this frame: its label (unpadded), action id, enabled, and its rectangle in window pixels.</summary>
        public readonly record struct MenuItemInfo(string Label, int ActionId, bool Enabled, System.Numerics.Vector2 Min, System.Numerics.Vector2 Max, bool Submenu = false);   // ⭐ CE-6592 ⑤ — Submenu: a header (Add Entity ▸), ActionId −1

        /// <summary>⭐ CE-1994 (docs/DESIGN_Simulated_User_Input.md §10) — whether the menu is open, and the leaf items it drew on its last frame (the <c>/ui/map/menu</c>
        /// routes list and click them — a machine-readable menu, never a picture).</summary>
        public bool IsOpen { get; private set; }
        /// <inheritdoc cref="IsOpen"/>
        public IReadOnlyList<MenuItemInfo> OpenItems => _shown;

        /// <summary>
        /// Optional resolver that maps a menu item's <c>"icon"</c> key to a colored atlas sprite,
        /// drawn in an aligned left gutter. Null (default) renders text-only.
        /// </summary>
        public MenuIconResolver? IconResolver { get; set; }

        /// <summary>
        /// Records a right-click event on the entity with the given anchor ID.
        /// Must be called before <see cref="DrawScheduled"/> in the same frame.
        /// </summary>
        public void Schedule(long anchorId, string menuJson)
        {
            // ⭐ CE-6592 — a menu with no items opens nothing (a placed ladder with terrain authoring closed gave an empty box; its menu is "[]", R-5036)
            if (IsEmpty(menuJson)) return;
            _requestOpen    = true;
            _pendingAnchorId = anchorId;
            _pendingMenuJson = menuJson;
        }

        private static bool IsEmpty(string? menuJson)
        {
            if (menuJson is null) return true;
            var t = menuJson.AsSpan().Trim();
            return t.Length == 0 || (t.Length >= 2 && t[0] == '[' && t[^1] == ']' && t[1..^1].Trim().Length == 0);
        }

        /// <summary>A menu is waiting to open (for tests).</summary>
        public bool IsScheduled => _requestOpen;

        /// <summary>
        /// Must be called inside an rlImGui Begin/End block each frame.
        /// Opens or continues the popup and fires <paramref name="onAction"/> when an item is clicked.
        /// </summary>
        public void DrawScheduled(Action<long, int>? onAction = null)
        {
            if (_requestOpen)
            {
                Console.WriteLine($"[Debug] Calling ImGui.OpenPopup({PopupId})");
                ImGui.OpenPopup(PopupId);
                _requestOpen = false;
            }

            if (_pendingMenuJson == null) return;

            bool isOpen = ImGui.BeginPopup(PopupId);
            Console.WriteLine($"[Debug] ImGui.BeginPopup returned: {isOpen}");
            if (isOpen)
            {
                // ⭐⭐ CE-3155 — ESCAPE CLOSES THE MENU. 🔒 User, 2026-10-10: "Context menu once open can not be
                //   closed by ESC key."
                //   📐 Measured: this popup had exactly two exits — picking an item, or clicking outside. ImGui's own
                //   "Escape closes a popup" only fires with keyboard NAVIGATION on, and every shell here sets
                //   ImGuiConfigFlags.DockingEnable alone (RaylibPresentationShell.cs:131-135). The gizmo raw-input
                //   route cannot deliver it either: this menu is terminal-side ImGui state, not a gizmo handler.
                //   ⭐ So it is handled here, the way every other popup in the repo already does it
                //   (WindowManager.cs:650,665 · EntityRenameModal.cs:97) — IsKeyPressed needs no nav flag.
                //   ⚠ A CENTRAL Escape is designed and unbuilt (UX_Feature_Tool_Model.md migration step 6,
                //   UX_Issues.md:68); when it lands this folds into it. Until then a menu that cannot be dismissed
                //   from the keyboard is the worse state.
                if (ImGui.IsKeyPressed(ImGuiKey.Escape))
                    ImGui.CloseCurrentPopup();

                _drawing.Clear();
                DrawMenuItems(_pendingMenuJson, _pendingAnchorId, onAction);
                ImGui.EndPopup();
                _shown.Clear();
                _shown.AddRange(_drawing);
                IsOpen = true;
            }
            else
            {
                // Popup was closed (click-outside or item selected).
                _pendingMenuJson = null;
                _shown.Clear();
                IsOpen = false;
            }
        }

        // ---- Private rendering helpers --------------------------------------

        private void DrawMenuItems(string json, long anchorId, Action<long, int>? onAction)
        {
            JsonDocument doc;
            try { doc = JsonDocument.Parse(json); }
            catch { ImGui.TextDisabled("[invalid menu json]"); return; }

            using (doc)
            {
                bool reserve = (IconResolver != null || MenuIconRenderer.GlyphResolver != null) && LevelHasIcon(doc.RootElement);
                foreach (var item in doc.RootElement.EnumerateArray())
                    DrawItem(item, anchorId, onAction, reserve);
            }
        }

        // True when any sibling at this array level carries a non-empty "icon" property.
        private static bool LevelHasIcon(JsonElement array)
        {
            if (array.ValueKind != JsonValueKind.Array) return false;
            foreach (var el in array.EnumerateArray())
                if (el.TryGetProperty("icon", out var ic)
                    && ic.ValueKind == JsonValueKind.String
                    && !string.IsNullOrEmpty(ic.GetString()))
                    return true;
            return false;
        }

        private void DrawItem(JsonElement item, long anchorId, Action<long, int>? onAction, bool reserve)
        {
            // Separator
            if (item.TryGetProperty("separator", out var sep) && sep.ValueKind == JsonValueKind.True)
            {
                ImGui.Separator();
                return;
            }

            string rawLabel = item.TryGetProperty("label",   out var lbl) ? lbl.GetString() ?? "" : "?";
            string shortcut = item.TryGetProperty("shortcut", out var sc) ? sc.GetString() ?? "" : "";
            bool enabled   = !item.TryGetProperty("enabled", out var en) || en.GetBoolean();
            string? iconKey = item.TryGetProperty("icon", out var ik) && ik.ValueKind == JsonValueKind.String
                ? ik.GetString() : null;

            // Reserve the aligned gutter (pad the label) so icon and non-icon rows line up.
            var p0 = ImGui.GetCursorScreenPos();
            float gutter = 0f;
            string label = reserve ? MenuIconRenderer.Pad(rawLabel, out gutter) : rawLabel;

            // Submenu
            if (item.TryGetProperty("children", out var children)
                && children.ValueKind == JsonValueKind.Array)
            {
                bool open = MenuIconRenderer.BeginMenu(label, enabled, IconResolver, iconKey, p0, gutter);   // ⭐ CE-1027
                // ⭐ CE-6592 ⑤ (ui; found walking tutorial M1, asked by the tutorial lane) — the SUBMENU HEADER is a drawn item too (Add Entity ▸): ⛔ only leaves were
                //   recorded, so GET /ui/map/menu listed the empty-ground menu as just "Measurement Tool" and an agent could not reach Add Entity ▸ Friendly…. Recorded
                //   with ActionId −1 and Submenu; its rectangle is the header's (BeginMenu is the last item); clicking / hovering it opens the children, which record as usual.
                _drawing.Add(new MenuItemInfo(rawLabel, -1, enabled, ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), Submenu: true));
                if (open)
                {
                    bool childReserve = (IconResolver != null || MenuIconRenderer.GlyphResolver != null) && LevelHasIcon(children);
                    foreach (var child in children.EnumerateArray())
                        DrawItem(child, anchorId, onAction, childReserve);
                    ImGui.EndMenu();
                }
                return;
            }

            // Leaf item
            if (!enabled) ImGui.BeginDisabled();

            // ⭐ CE-1347 — a checked item (a pinned gizmo family, the trace switch) draws its check mark; the menu READ "checked" and dropped it
            bool isChecked = item.TryGetProperty("checked", out var ck) && ck.ValueKind == JsonValueKind.True;
            bool clicked = ImGui.MenuItem(label, shortcut, isChecked);
            if (item.TryGetProperty("id", out var drawnId) && drawnId.ValueKind == JsonValueKind.Number)
                _drawing.Add(new MenuItemInfo(rawLabel, drawnId.GetInt32(), enabled, ImGui.GetItemRectMin(), ImGui.GetItemRectMax()));   // ⭐ CE-1994
            MenuIconRenderer.DrawIcon(IconResolver, iconKey, p0, gutter);

            if (!enabled) ImGui.EndDisabled();

            if (clicked && item.TryGetProperty("id", out var idProp))
            {
                int actionId = idProp.GetInt32();
                onAction?.Invoke(anchorId, actionId);
                ImGui.CloseCurrentPopup();
            }
        }
    }
}
