using System;
using System.Numerics;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Fdp.Presentation.Raylib;
using Hrot.UI.Common.Map3D;

namespace Hrot.Editor.DebugApi
{
    /// <summary>
    /// ⭐⭐ CE-1994 / TI-2 (docs/DESIGN_Simulated_User_Input.md) — the <c>/ui</c> routes: simulated user input into the REAL UI path, the window hidden or shown, in
    /// parallel with a person (§7.1). Layer ① <c>/ui/input</c> (keys, clicks, moves, wheel, text into <see cref="WindowInput"/>); layer ② <c>/ui/hud</c> (a device HUD
    /// button by name, <see cref="HudInput"/>); §7.2 <c>/ui/imgui</c> (an ImGui widget by its ID path, <see cref="ImGuiElements"/>). UI-side routes (the <c>/ui</c>
    /// prefix, <see cref="DebugApiRouteSides"/>). Every answer is "queued" — the effect lands on the next frame(s); poll the state you expect.
    /// </summary>
    public sealed partial class DebugApiService
    {
        public readonly record struct UiAnswer(JsonNode? Node, int Status, string? Error);

        private static UiAnswer UiOk(JsonNode n) => new(n, 200, null);
        private static UiAnswer UiFail(int status, string error) => new(null, status, error);

        /// <summary>No frame loop ⇒ no input to inject into (a headless host).</summary>
        private static UiAnswer? NoWindow()
            => WindowInput.Running ? null : UiFail(501, "This host runs no window frame loop (headless): there is no UI to drive. Start it windowed — hidden is fine (HROT_HIDDEN_WINDOW=1, or xvfb-run).");

        /// <summary><c>GET /ui/input</c> — the frame, what is pending, the last applied events.</summary>
        public UiAnswer GetUiInput()
        {
            if (NoWindow() is { } no) return no;
            var f = WindowInput.Current;
            var applied = new JsonArray();
            foreach (var a in f.LastApplied(32))
                applied.Add(new JsonObject
                {
                    ["frame"] = a.Frame, ["kind"] = a.Event.Kind.ToString(), ["code"] = a.Event.Code,
                    ["x"] = a.Event.Position.X, ["y"] = a.Event.Position.Y, ["wheel"] = a.Event.Wheel,
                });
            var pos = f.MousePosition;
            return UiOk(new JsonObject
            {
                ["frame"] = f.Frame, ["pending"] = f.Pending, ["applied"] = f.Applied, ["lastAppliedFrame"] = f.LastAppliedFrame,
                ["pointer"] = new JsonObject { ["x"] = pos.X, ["y"] = pos.Y, ["injected"] = f.PositionInjected },
                ["cursorLocked"] = f.CursorLocked, ["last"] = applied,
                // ⭐ CE-1995 — the journal: the flight recorder's fill, a session, a replay
                ["journal"] = f.Journal is not { } j ? null : new JsonObject
                {
                    ["flightRecorderEvents"] = Math.Min(j.Count, 32768), ["flightRecorderSeconds"] = InputJournal.RingSeconds,
                    ["recording"] = j.Recording, ["sessionEvents"] = j.SessionCount,
                    ["replay"] = f.Replay is not { } r ? null : new JsonObject { ["played"] = r.Played, ["total"] = r.Total, ["exclusive"] = r.Exclusive },
                },
                // ⭐ §10 — what ImGui makes of the pointer: a panel under it takes the mouse from the map
                ["imgui"] = ImGuiNET.ImGui.GetCurrentContext() == IntPtr.Zero ? null : new JsonObject
                {
                    ["wantCaptureMouse"] = ImGuiNET.ImGui.GetIO().WantCaptureMouse,
                    ["wantCaptureKeyboard"] = ImGuiNET.ImGui.GetIO().WantCaptureKeyboard,
                    ["mapHasKeyboard"] = Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard,   // ⭐ CE-4956 — the map reads keys only while it has the keyboard (a click on it takes it; an armed tool asks for it)
                    ["windowAtPointer"] = ImGuiElements.WindowAt(pos),
                    ["panelOverPointer"] = ImGuiElements.PanelOver(pos),
                },
            });
        }

        /// <summary><c>POST /ui/input</c> — <c>{key}</c> press · <c>{keyDown}</c> · <c>{keyUp}</c> · <c>{click:{x,y,button?}}</c> · <c>{move:{x,y}}</c> ·
        /// <c>{wheel}</c> · <c>{text}</c> · or <c>{events:[…]}</c> of those, in order (each one a frame after the previous).</summary>
        public UiAnswer PostUiInput(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body is null) return UiFail(400, "A body: {key:'P'} · {keyDown:'Shift'} · {keyUp:'Shift'} · {click:{x,y,button}} · {move:{x,y}} · {wheel:1} · {text:'abc'} · {events:[…]}.");
            // ⭐ CE-6585 — a WORLD point and the 3-D camera pose (the tutorial walk, R-4434): a person reads the point under the cursor in the status bar and steers the
            //   camera by eye; an agent cannot, so it names the world point / the pose — the SAME rows (and parser) a scenario's ui do-row has, the SAME handlers they run
            if (body is JsonObject bo && (bo.ContainsKey("mapClick") || bo.ContainsKey("mapView")))
            {
                var problems = new System.Collections.Generic.List<string>();
                var ui = Hrot.Editor.Director.ChecksJson.UiActionOf(bo, "body", problems);
                if (ui is null || problems.Count > 0) return UiFail(400, string.Join("; ", problems));
                return ui.Kind == "mapClick" ? MapClickAt(ui) : MapViewAt(ui);
            }
            // ⭐ CE-6585 — a DRAG between two WORLD points (a placement's heading, a gizmo handle): both through the shown map's own projection, then the SAME drag the pixel form queues
            if (body is JsonObject md && md["mapDrag"] is JsonObject drag)
            {
                if (WorldPoint(drag["from"]) is not { } a || WorldPoint(drag["to"]) is not { } b) return UiFail(400, "mapDrag needs {from:[x,y(,z)], to:[x,y(,z)], button?, steps?} (world metres).");
                if (ViewControl.Of(ShownWorld) is not { } layer) return UiFail(501, "No map canvas draws the shown world (a headless host): a world point has no pixel.");
                if (!layer.TryWorldToScreen(new Vector2(a.X, a.Y), a.Z, out var pa) || !layer.TryWorldToScreen(new Vector2(b.X, b.Y), b.Z, out var pb))
                    return UiFail(409, "A mapDrag point is behind the map camera: it has no pixel.");
                foreach (var px in new[] { pa, pb })
                    if (ImGuiElements.PanelOver(px) is { } panel) return UiFail(409, $"A mapDrag point is at pixel {px.X:0}, {px.Y:0}, covered by the panel '{panel}'.");
                var pixels = new JsonObject { ["from"] = new JsonObject { ["x"] = pa.X, ["y"] = pa.Y }, ["to"] = new JsonObject { ["x"] = pb.X, ["y"] = pb.Y } };
                if (drag["button"] is { } bn) pixels["button"] = bn.DeepClone();
                if (drag["steps"] is { } st) pixels["steps"] = st.DeepClone();
                return PostUiInput(new JsonObject { ["drag"] = pixels });
            }
            var f = WindowInput.Current;
            int queued = 0, delay = 0;
            if (body["events"] is JsonArray events)
            {
                foreach (var e in events)
                {
                    if (One(f, e, delay, ref queued, out int span) is { } err) return UiFail(400, err);
                    delay += Math.Max(3, span);   // the next event after this one has landed (a click spans three frames, a drag its steps + 3)
                }
            }
            else if (One(f, body, 0, ref queued, out _) is { } err) return UiFail(400, err);
            return UiOk(new JsonObject { ["queued"] = queued, ["frame"] = f.Frame, ["note"] = "applied from the next frame; GET /ui/input shows what landed" });
        }

        private static string? One(InputFrame f, JsonNode? e, int delay, ref int queued, out int span)
        {
            span = 3;
            if (e is null) return "A null event.";
            // ⭐ CE-4960 — the gestures a person has that a click cannot say: a DRAG (the ORBAT drop, a plan marker, a gizmo handle) and a button HELD at the pointer
            if (e["drag"] is JsonObject drag)
            {
                if (drag["from"] is not JsonObject fo || Point(fo) is not { } a || drag["to"] is not JsonObject to || Point(to) is not { } b)
                    return "drag needs {from:{x,y}, to:{x,y}, button?, steps?} (window pixels).";
                span = f.Drag(a, b, drag["button"]?.GetValue<int>() ?? 0, drag["steps"]?.GetValue<int>() ?? 10, delay,
                              drag["holdFrames"]?.GetValue<int>() ?? InputFrame.DefaultDragHoldFrames);   // ⭐ CE-4978 — the press held before the first move
                queued += span; return null;
            }
            if (e["buttonDown"] is JsonValue bd && bd.TryGetValue<int>(out var bdn))
            { f.Enqueue(new SyntheticInput(SyntheticInputKind.ButtonDown, bdn, Delay: delay)); queued++; span = 1; return null; }
            if (e["buttonUp"] is JsonValue bu && bu.TryGetValue<int>(out var bun))
            { f.Enqueue(new SyntheticInput(SyntheticInputKind.ButtonUp, bun, Delay: delay)); queued++; span = 1; return null; }
            if (e["key"]?.GetValue<string>() is { } k) { if (KeyCode(k) is not { } c) return UnknownKey(k); f.PressKey(c, delay); queued += 2; return null; }
            if (e["keyDown"]?.GetValue<string>() is { } kd) { if (KeyCode(kd) is not { } c) return UnknownKey(kd); f.HoldKey(c, delay); queued++; return null; }
            if (e["keyUp"]?.GetValue<string>() is { } ku) { if (KeyCode(ku) is not { } c) return UnknownKey(ku); f.ReleaseKey(c, delay); queued++; return null; }
            if (e["click"] is JsonObject click)
            {
                if (Point(click) is not { } p) return "click needs {x, y} (window pixels).";
                f.Click(p, click["button"]?.GetValue<int>() ?? 0, delay); queued += 3; return null;
            }
            if (e["move"] is JsonObject move)
            {
                if (Point(move) is not { } p) return "move needs {x, y} (window pixels).";
                f.Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: p, Delay: delay)); queued++; return null;
            }
            if (e["wheel"] is JsonValue w && w.TryGetValue<float>(out var notches))
            { f.Enqueue(new SyntheticInput(SyntheticInputKind.Wheel, Wheel: notches, Delay: delay)); queued++; return null; }
            if (e["text"]?.GetValue<string>() is { } text) { f.Type(text, delay); queued += text.Length; return null; }
            return "An event is one of: key · keyDown · keyUp · click · drag · buttonDown · buttonUp · move · wheel · text (and, alone, mapClick · mapView · mapDrag).";
        }

        /// <summary>⭐ CE-6585 — <c>[x, y]</c> or <c>[x, y, z]</c> world metres (no z = the ground the map's projection assumes); null when malformed.</summary>
        internal static (float X, float Y, float? Z)? WorldPoint(JsonNode? n)
        {
            if (n is not JsonArray a || a.Count is not (2 or 3)) return null;
            var v = new float[a.Count];
            for (int i = 0; i < a.Count; i++) if (a[i] is not JsonValue jv || !jv.TryGetValue<float>(out v[i]) || !float.IsFinite(v[i])) return null;
            return (v[0], v[1], a.Count == 3 ? v[2] : null);
        }

        private static Vector2? Point(JsonObject o)
            => o["x"] is JsonValue x && x.TryGetValue<float>(out var px) && o["y"] is JsonValue y && y.TryGetValue<float>(out var py) ? new Vector2(px, py) : null;

        private static string UnknownKey(string k) => $"Unknown key '{k}' — a raylib KeyboardKey name (P, F3, Escape, Enter, Space, LeftShift, Up …), a digit, or Shift / Ctrl / Alt / Esc.";

        /// <summary>A key name ⇒ the raylib key code: a raylib <c>KeyboardKey</c> name, a single letter or digit, or a common alias.</summary>
        public static int? KeyCode(string name)
        {
            var n = name.Trim();
            if (n.Length == 1)
            {
                char c = char.ToUpperInvariant(n[0]);
                if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') return c;   // raylib's letter / digit codes are their ASCII
            }
            switch (n.ToLowerInvariant())
            {
                case "shift": return (int)Raylib_cs.KeyboardKey.LeftShift;
                case "ctrl": case "control": return (int)Raylib_cs.KeyboardKey.LeftControl;
                case "alt": return (int)Raylib_cs.KeyboardKey.LeftAlt;
                case "esc": return (int)Raylib_cs.KeyboardKey.Escape;
                case "return": return (int)Raylib_cs.KeyboardKey.Enter;
            }
            return Enum.TryParse<Raylib_cs.KeyboardKey>(n, ignoreCase: true, out var key) && key != Raylib_cs.KeyboardKey.Null ? (int)key : null;
        }

        private PossessionStation? ShownStation => ViewControl.Of(ShownWorld)?.Possession;

        private UiAnswer? NoStation()
            => ShownStation is null ? UiFail(501, "No map canvas draws the shown world (a headless host): there is no first-person station.") : null;

        /// <summary><c>GET /ui/hud</c> — the bound device's HUD buttons (every element of its type, where each chip is drawn this frame).</summary>
        public UiAnswer GetUiHud()
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            var (hud, refusal) = HudInput.List(ShownStation!, ShownWorld);
            if (hud is null) return UiFail(refusal!.Status, refusal.Reason);
            var buttons = new JsonArray();
            foreach (var b in hud.Buttons)
                buttons.Add(new JsonObject
                {
                    ["name"] = b.Name, ["kind"] = b.Kind, ["index"] = b.Index, ["hotkey"] = b.Hotkey, ["state"] = b.State, ["drawn"] = b.Drawn,
                    ["x"] = b.X, ["y"] = b.Y, ["w"] = b.W, ["h"] = b.H,
                });
            return UiOk(new JsonObject
            {
                ["device"] = hud.Device, ["type"] = hud.Type, ["looking"] = hud.Looking, ["clicks"] = hud.Clicks, ["hotkeyPresses"] = hud.HotkeyPresses,
                ["buttons"] = buttons,
                // ⭐ diagnostics — where the station's device input goes (the path a press takes after the panel)
                ["encoder"] = new JsonObject { ["eventsPublished"] = hud.EventsPublished, ["droppedUnregistered"] = hud.DroppedUnregistered },
                ["worlds"] = new JsonObject
                {
                    ["shownIsInput"] = ReferenceEquals(ShownWorld, InputWorld),
                    ["shownKnowsDeviceInput"] = ShownWorld.Bus.IsRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>(),
                    ["inputKnowsDeviceInput"] = InputWorld?.Bus.IsRegistered<Fdp.Toolkit.Behavior.Devices.DeviceInputEvent>(),
                    ["staged"] = PresentationWorld is not null,
                },
            });
        }

        /// <summary><c>POST /ui/hud/click {element}</c> — clicks the named chip at its centre, through the real input path.</summary>
        public UiAnswer ClickUiHud(JsonNode? body)
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            if (body?["element"]?.GetValue<string>() is not { Length: > 0 } element) return UiFail(400, "A body {element:'POWER'} — the element's name (GET /ui/hud lists them).");
            var (at, refusal) = HudInput.Click(ShownStation!, ShownWorld, WindowInput.Current, element, ImGuiElements.PanelOver);
            if (refusal is not null) return UiFail(refusal.Status, refusal.Reason);
            return UiOk(new JsonObject
            {
                ["element"] = element, ["at"] = new JsonObject { ["x"] = at.X, ["y"] = at.Y }, ["frame"] = WindowInput.Current.Frame,
                ["clicksBefore"] = ShownStation!.PanelAdapter?.Clicks ?? 0,
                ["note"] = "the move lands next frame, the press the frame after; GET /ui/hud's clicks counts a press that hit a chip",
            });
        }

        /// <summary><c>POST /ui/hud/key {element}</c> — presses the chord the keymap binds to the named element.</summary>
        public UiAnswer KeyUiHud(JsonNode? body)
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            if (body?["element"]?.GetValue<string>() is not { Length: > 0 } element) return UiFail(400, "A body {element:'POWER'}.");
            var (chord, refusal) = HudInput.Key(ShownStation!, ShownWorld, WindowInput.Current, element);
            if (refusal is not null) return UiFail(refusal.Status, refusal.Reason);
            return UiOk(new JsonObject
            {
                ["element"] = element, ["chord"] = chord, ["frame"] = WindowInput.Current.Frame,
                ["hotkeyPressesBefore"] = ShownStation!.PanelAdapter?.HotkeyPresses ?? 0,
            });
        }

        // ── ⭐ CE-1994 §10 — the MAP'S right-click menu, machine-readable: open it on a unit, list its items, choose one — every step through injected input ──

        private GizmoMap.Presentation.ContextMenuAdapter? ShownMenu => ShownStation?.ViewLayer?.ContextMenu;

        /// <summary><c>POST /ui/map/menu {unit}</c> — right-clicks the unit where the map draws it (its screen point, as <c>GET /view</c> lists it).</summary>
        public UiAnswer OpenMapMenu(JsonNode? body)
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            if (body?["unit"] is not JsonValue uv || !uv.TryGetValue<int>(out int unit)) return UiFail(400, "A body {unit: networkId}.");
            if (ViewTelemetry.Of(ShownWorld) is not { } view) return UiFail(501, "No map canvas draws the shown world.");
            Vector2? at = null;
            foreach (var u in ViewReader.InView(ShownWorld, view, 500, MapProjector())) if (u.NetworkId == unit) { at = u.Screen; break; }
            if (at is not { } p) return UiFail(409, $"Unit {unit} is not in the map's view (GET /view lists what is) — frame it first (POST /view/follow, or pan).");
            if (ImGuiElements.PanelOver(p) is { } cover) return UiFail(409, $"Unit {unit} is under the panel '{cover}' at ({p.X:0}, {p.Y:0}) — the map would not get the click.");
            WindowInput.Current.Click(p, button: 1);
            return UiOk(new JsonObject { ["unit"] = unit, ["at"] = new JsonObject { ["x"] = p.X, ["y"] = p.Y }, ["frame"] = WindowInput.Current.Frame,
                ["note"] = "right-clicked; GET /ui/map/menu lists the items once the menu is drawn (a frame or two)" });
        }

        /// <summary><c>GET /ui/map/menu</c> — the open map menu's items (label, action id, enabled, rectangle).</summary>
        public UiAnswer GetMapMenu()
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            if (ShownMenu is not { IsOpen: true } menu) return UiFail(409, "No map menu is open — POST /ui/map/menu {unit} opens one.");
            var items = new JsonArray();
            foreach (var i in menu.OpenItems)
                items.Add(new JsonObject { ["label"] = i.Label, ["action"] = i.ActionId, ["enabled"] = i.Enabled,
                    ["x"] = i.Min.X, ["y"] = i.Min.Y, ["w"] = i.Max.X - i.Min.X, ["h"] = i.Max.Y - i.Min.Y,
                    ["submenu"] = i.Submenu });   // ⭐ CE-6592 ⑤ — a header (Add Entity ▸): choose it to open its items, then GET again
            return UiOk(new JsonObject { ["open"] = true, ["items"] = items });
        }

        /// <summary><c>POST /ui/map/menu/choose {item}</c> — clicks the open menu's item (by its label) at its centre.</summary>
        public UiAnswer ChooseMapMenu(JsonNode? body)
        {
            if ((NoWindow() ?? NoStation()) is { } no) return no;
            if (body?["item"]?.GetValue<string>() is not { Length: > 0 } item) return UiFail(400, "A body {item: 'Possess (FPS)'} — the label as GET /ui/map/menu lists it.");
            if (body["unit"] is JsonValue uv && uv.TryGetValue<int>(out int unit)) return ChooseFromUnitMenu(unit, item);
            if (ShownMenu is not { IsOpen: true } menu) return UiFail(409, "No map menu is open — POST /ui/map/menu {unit} opens one (or send {unit, item}).");
            GizmoMap.Presentation.ContextMenuAdapter.MenuItemInfo? found = null;
            var labels = new System.Collections.Generic.List<string>();
            foreach (var i in menu.OpenItems)
            {
                labels.Add(i.Label);
                if (string.Equals(i.Label.Trim(), item.Trim(), StringComparison.OrdinalIgnoreCase)) found = i;
            }
            if (found is not { } f) return UiFail(404, $"The open menu has no item '{item}'. Its items: {string.Join(" · ", labels)}.");
            if (!f.Enabled) return UiFail(409, $"'{f.Label}' is disabled in this menu.");
            var c = (f.Min + f.Max) * 0.5f;
            WindowInput.Current.Click(c);
            return UiOk(new JsonObject { ["item"] = f.Label, ["action"] = f.ActionId, ["at"] = new JsonObject { ["x"] = c.X, ["y"] = c.Y }, ["frame"] = WindowInput.Current.Frame });
        }

        /// <summary>⭐ §10 — <c>{unit, item}</c>: the unit's OWN menu (the host's resolver builds it, as for a right-click on him), the item found by label
        /// (missing / disabled refused), and its action fired through the SAME method the popup's click uses (<c>DebugGizmoLayer.InvokeMenuAction</c>).
        /// It skips only the pick and the popup — what follows (the order, the possession, the station) is a person's path.</summary>
        private UiAnswer ChooseFromUnitMenu(int unit, string item)
        {
            if (ShownStation?.ViewLayer is not { } layer) return UiFail(501, "No map gizmo layer on this host.");
            if (layer.MenuJsonFor(unit) is not { Length: > 0 } json) return UiFail(409, $"Unit {unit} has no map menu here (no menu builder, or not a unit of this world).");
            var labels = new System.Collections.Generic.List<string>();
            (int Id, bool Enabled, string Label)? found = null;
            void Walk(JsonNode? n)
            {
                if (n is not JsonArray a) return;
                foreach (var e in a)
                {
                    if (e is not JsonObject o) continue;
                    if (o["children"] is JsonArray kids) { Walk(kids); continue; }
                    if (o["label"]?.GetValue<string>() is not { } l || o["id"] is not JsonValue idv || !idv.TryGetValue<int>(out int id)) continue;
                    labels.Add(l);
                    bool enabled = o["enabled"] is not JsonValue ev || !ev.TryGetValue<bool>(out var en) || en;
                    if (found is null && string.Equals(l.Trim(), item.Trim(), StringComparison.OrdinalIgnoreCase)) found = (id, enabled, l);
                }
            }
            Walk(JsonNode.Parse(json));
            if (found is not { } f) return UiFail(404, $"Unit {unit}'s menu has no item '{item}'. Its items: {string.Join(" · ", labels)}.");
            if (!f.Enabled) return UiFail(409, $"'{f.Label}' is disabled in unit {unit}'s menu.");
            // ⭐ the right-click this form skips is a click ON THE MAP: the pointer is there afterwards, and the map has the keyboard (B-10 K1). 📌 Measured in the
            //   windowed verify run (dv-hud-click): without it the pointer stayed at (0, 0) over the menu bar, ImGui owned the mouse, the map skipped its whole
            //   input pipeline — and with it the station's keys (B never bound the device).
            WindowInput.Current.Enqueue(new SyntheticInput(SyntheticInputKind.Move, Position: MapPointFor(unit)));
            Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard = true;   // ⭐ the right-click this form skips is a click on the MAP: it gives the map the keyboard (B-10 K1), as a person's does
            layer.InvokeMenuAction(unit, f.Id);
            return UiOk(new JsonObject { ["unit"] = unit, ["item"] = f.Label, ["action"] = f.Id, ["via"] = "the menu's action (no pick)", ["frame"] = WindowInput.Current.Frame });
        }

        /// <summary>⭐ CE-1996 / TI-4 — a scenario's <c>ui</c> do-row, through the SAME handlers the <c>/ui</c> routes call; null when queued, else the refusal.</summary>
        public string? RunUiAction(Hrot.Editor.Director.UiAction ui, int? unit)
        {
            UiAnswer r = ui.Kind switch
            {
                "hud" => ClickUiHud(new JsonObject { ["element"] = ui.Value }),
                "hudKey" => KeyUiHud(new JsonObject { ["element"] = ui.Value }),
                "key" => PostUiInput(new JsonObject { ["key"] = ui.Value }),
                "click" => PostUiInput(new JsonObject { ["click"] = new JsonObject { ["x"] = ui.X, ["y"] = ui.Y } }),
                // ⭐ U-1c — a click at a WORLD point: the map camera's own projection gives the pixel, then the SAME click the "click" row queues
                "mapClick" => MapClickAt(ui),
                // ⭐ U-1c — View ▸ 2-D / 3-D Map (no /ui route: only the scenario row asks for it)
                "mapView" => MapViewAt(ui),
                // ⭐ SD-S7 R-1 — a click of that button WHERE THE POINTER IS (a person's LMB; the weapon device's trigger in the station's WEAPON mode)
                "button" => NoWindow() ?? PostUiInput(new JsonObject { ["click"] = new JsonObject { ["x"] = WindowInput.Current.MousePosition.X,
                    ["y"] = WindowInput.Current.MousePosition.Y, ["button"] = ui.Value switch { "right" => 1, "middle" => 2, _ => 0 } } }),
                "menu" => ChooseMapMenu(new JsonObject { ["unit"] = unit, ["item"] = ui.Value }),
                // ⭐ with a text: the SAME method the /ui/imgui/type route runs (never a second typing)
                "imgui" when ui.Type != null => TypeImGui(new JsonObject { ["path"] = ui.Value, ["text"] = ui.Type, ["enter"] = ui.Enter }),
                "imgui" => ActivateImGui(new JsonObject { ["path"] = ui.Value }),
                // ⭐ CE-4814 — a shell command by id: the SAME method POST /editor/commands/{id}/invoke runs (scope shell); an unknown id, a DISABLED command (with its reason) or a throwing handler is the row's problem
                "command" => CommandUi(ui.Value),
                _ => UiFail(400, $"unknown ui row '{ui.Kind}'"),
            };
            return r.Error;
        }

        private UiAnswer CommandUi(string id)
        {
            var (result, error, _) = InvokeEditorCommand(id, null, "shell");
            if (error != null) return UiFail(error.Contains("is DISABLED right now", StringComparison.Ordinal) ? 409 : error.StartsWith("No editor command", StringComparison.Ordinal) ? 404 : 400, error);
            return result is JsonObject o && o["success"]?.GetValue<bool>() == false ? UiFail(409, $"command '{id}' reported failure: {o["message"]}") : UiOk(result ?? new JsonObject());
        }

        /// <summary>⭐ U-1c — a <c>mapView</c> row: View ▸ 2-D / 3-D Map as a request on the shown map's view-mode layer (the 3-D map is built first when it is not, then the camera swaps).</summary>
        private UiAnswer MapViewAt(Hrot.Editor.Director.UiAction ui)
        {
            if (NoWindow() is { } no) return no;
            if (ViewControl.Of(ShownWorld) is not { } layer) return UiFail(501, "No map canvas draws the shown world (a headless host): there is no map to switch.");
            if (ui.Pose is { } p)
            {
                var pose = new Fdp.Toolkit.Vis3D.CameraPose(new Vector3(p.X, p.Y, p.Z), p.Distance, p.YawDeg is { } yaw ? yaw * MathF.PI / 180f : Fdp.Toolkit.Vis3D.MapCamera3D.NorthUpYaw, p.PitchDeg * MathF.PI / 180f);
                return layer.ShowPose(pose) ? UiOk(new JsonObject { ["pose"] = true, ["frame"] = WindowInput.Current.Frame })
                    : UiFail(409, "The map is not in 3-D (a mapView pose needs the 3-D map: a mapView \"3d\" row first, and a few seconds for it to build).");
            }
            layer.ShowThreeD(ui.Value == "3d");
            return UiOk(new JsonObject { ["requested"] = ui.Value, ["frame"] = WindowInput.Current.Frame });
        }

        /// <summary>⭐ U-1c — a <c>mapClick</c> row: the world point to its window pixel through the shown map's camera (<see cref="MapViewModeLayer.TryWorldToScreen"/>), then the click the
        /// <c>click</c> row queues (<see cref="PostUiInput"/>). Refused with the reason when there is no map, the point is off screen, or a panel covers it (the click would land on the panel, not the map).</summary>
        private UiAnswer MapClickAt(Hrot.Editor.Director.UiAction ui)
        {
            if (NoWindow() is { } no) return no;
            if (ViewControl.Of(ShownWorld) is not { } layer) return UiFail(501, "No map canvas draws the shown world (a headless host): a world point has no pixel.");
            if (!layer.TryWorldToScreen(new Vector2(ui.WorldX, ui.WorldY), ui.WorldZ, out var px))
                return UiFail(409, $"The world point ({ui.WorldX}, {ui.WorldY}) is behind the map camera: it has no pixel.");
            var vp = ViewTelemetry.Of(ShownWorld)?.Viewport ?? new Vector2(Raylib_cs.Raylib.GetScreenWidth(), Raylib_cs.Raylib.GetScreenHeight());
            if (px.X < 0 || px.Y < 0 || px.X >= vp.X || px.Y >= vp.Y)
                return UiFail(409, $"The world point ({ui.WorldX}, {ui.WorldY}) is off the map's view (pixel {px.X:0}, {px.Y:0} of {vp.X:0} x {vp.Y:0}).");
            if (ImGuiElements.PanelOver(px) is { } panel)
                return UiFail(409, $"The world point ({ui.WorldX}, {ui.WorldY}) is at pixel {px.X:0}, {px.Y:0}, covered by the panel '{panel}'.");
            return PostUiInput(new JsonObject { ["click"] = new JsonObject { ["x"] = px.X, ["y"] = px.Y, ["button"] = ui.MapButton == "right" ? 1 : 0 } });
        }

        /// <summary>⭐ CE-1998 (V-5) — the shown map's OWN world → window-pixel projection (<see cref="MapViewModeLayer.TryWorldToScreen"/>, as <c>mapClick</c> uses), or null where no map draws the world: <c>GET /view</c>'s
        /// screen points and <c>POST /ui/map/menu {unit}</c>'s aim both go through it, in 2-D and 3-D.</summary>
        private Func<Vector3, Vector2?>? MapProjector()
            => ViewControl.Of(ShownWorld) is { } layer ? p => layer.TryWorldToScreen(new Vector2(p.X, p.Y), p.Z, out var px) ? px : null : null;

        /// <summary>Where a person's right-click on <paramref name="unit"/> would be: his screen point when the map shows him uncovered, else the map's centre.</summary>
        private Vector2 MapPointFor(int unit)
        {
            if (ViewTelemetry.Of(ShownWorld) is { } view)
            {
                foreach (var u in ViewReader.InView(ShownWorld, view, 500, MapProjector()))
                    if (u.NetworkId == unit && ImGuiElements.PanelOver(u.Screen) is null) return u.Screen;
                return view.Viewport * 0.5f;
            }
            return new Vector2(Raylib_cs.Raylib.GetScreenWidth(), Raylib_cs.Raylib.GetScreenHeight()) * 0.5f;
        }

        // ── ⭐ CE-1995 / TI-3 (§12) — record and replay the PLAYER'S INPUT (never the world: the .fdp recordings keep that) ──────────────────────────

        /// <summary><c>POST /ui/input/record {action: start | stop | dump, path?, seconds?}</c> — a session from now (<c>start</c>), written at <c>stop</c>; or the
        /// always-on flight recorder's last <c>seconds</c> (default 120) written now (<c>dump</c>).</summary>
        public UiAnswer RecordInput(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (WindowInput.Current.Journal is not { } journal) return UiFail(501, "This host's input frame keeps no journal.");
            string action = body?["action"]?.GetValue<string>() ?? "";
            switch (action)
            {
                case "start":
                    journal.Start();
                    return UiOk(new JsonObject { ["recording"] = true, ["frame"] = WindowInput.Current.Frame });
                case "stop":
                    if (!journal.Recording) return UiFail(409, "No session is recording — {action:'start'} begins one (or {action:'dump'} writes the flight recorder).");
                    return WriteJournal(journal.Stop(), body, "session");
                case "dump":
                    double seconds = body?["seconds"] is JsonValue sv && sv.TryGetValue<double>(out var sec) && sec > 0 ? Math.Min(sec, InputJournal.RingSeconds) : InputJournal.RingSeconds;
                    return WriteJournal(journal.Dump(seconds), body, $"the last {seconds:0} s");
                default:
                    return UiFail(400, "A body {action: 'start' | 'stop' | 'dump', path?, seconds?}.");
            }
        }

        private UiAnswer WriteJournal(JournalEvent[] events, JsonNode? body, string what)
        {
            string path = body?["path"]?.GetValue<string>() is { Length: > 0 } p ? p
                : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "hrot-input", $"input-{DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture)}.jsonl");
            var header = new JsonObject
            {
                ["startedUtc"] = DateTime.UtcNow.ToString("o", System.Globalization.CultureInfo.InvariantCulture), ["what"] = what,
                ["viewport"] = new JsonArray(Raylib_cs.Raylib.GetScreenWidth(), Raylib_cs.Raylib.GetScreenHeight()),
                ["scenario"] = CurrentScenarioName(),
            };
            try { JournalFile.Write(path, header, events); }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException) { return UiFail(500, $"Could not write '{path}': {e.Message}"); }
            long frames = events.Length == 0 ? 0 : events[^1].Frame - events[0].Frame + 1;
            int person = 0; foreach (var e in events) if (e.Person) person++;
            return UiOk(new JsonObject { ["path"] = path, ["events"] = events.Length, ["personEvents"] = person, ["frames"] = frames,
                ["seconds"] = events.Length == 0 ? 0 : Math.Round(events[^1].Seconds - events[0].Seconds, 3), ["what"] = what });
        }

        /// <summary><c>POST /ui/input/replay {path, exclusive?, force?}</c> — plays a journal back as injected input, paced by frames; <c>{stop: true}</c> stops it.</summary>
        public UiAnswer ReplayInput(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            var f = WindowInput.Current;
            if (body?["stop"]?.GetValue<bool>() == true)
            {
                bool was = f.Replay != null;
                f.StopReplay();
                return UiOk(new JsonObject { ["stopped"] = was });
            }
            if (body?["path"]?.GetValue<string>() is not { Length: > 0 } path) return UiFail(400, "A body {path, exclusive?, force?} — a journal from POST /ui/input/record; or {stop: true}.");
            if (!System.IO.File.Exists(path)) return UiFail(404, $"No journal at '{path}'.");
            JsonObject header; JournalEvent[] events;
            try { (header, events) = JournalFile.Read(path); }
            catch (Exception e) when (e is System.IO.InvalidDataException or System.Text.Json.JsonException or InvalidOperationException) { return UiFail(400, $"'{path}' is not an input journal: {e.Message}"); }
            bool force = body["force"]?.GetValue<bool>() == true, exclusive = body["exclusive"]?.GetValue<bool>() == true;
            if (JournalFile.ViewportRefusal(header, new Vector2(Raylib_cs.Raylib.GetScreenWidth(), Raylib_cs.Raylib.GetScreenHeight()), force) is { } refused) return UiFail(409, refused);
            f.StartReplay(new JournalReplay(events, exclusive));
            return UiOk(new JsonObject { ["path"] = path, ["events"] = events.Length, ["frames"] = events.Length == 0 ? 0 : events[^1].Frame + 1, ["exclusive"] = exclusive,
                ["scenario"] = header["scenario"]?.DeepClone(), ["note"] = "best effort: the INPUT is reproduced, not a real-time run's outcome (GET /ui/input shows its progress)" });
        }

        private string? CurrentScenarioName() { try { return _editor.LoadedScenarioName; } catch (Exception) { return null; } }

        /// <summary><c>POST /ui/imgui/activate {path}</c> — an ImGui widget by its ID path, activated by ImGui on the next frame (§7.2).</summary>
        public UiAnswer ActivateImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            // ⭐⭐ CE-18003 (§7.2a) — {segments:[…]} beside {path}: a PushID scope may CONTAIN a slash (a picker folder's full path), which
            //   the string form cannot express because it splits on '/'. GET /panels/asset_picker publishes exactly these segments.
            string? path = body?["path"]?.GetValue<string>();
            List<string>? segments = null;
            if (body?["segments"] is JsonArray segs)
            {
                segments = new List<string>(segs.Count);
                foreach (var seg in segs)
                {
                    if (seg?.GetValue<string>() is not { Length: > 0 } one) return UiFail(400, "Every entry of segments is a non-empty string: [window, scope…, label].");
                    segments.Add(one);
                }
                if (segments.Count < 2) return UiFail(400, "segments needs at least the window and the label: [window, …, label].");
            }
            if (segments is null && path is not { Length: > 0 })
                return UiFail(400, "A body {path:'Window/Label'} — the window's title, PushID scopes (#3 for an integer), child windows, then the label — or {segments:['Window','scope','Label']} when a scope contains '/'.");
            var (r, error) = segments is not null ? ImGuiElements.Activate(segments) : ImGuiElements.Activate(path!);
            if (r is not { } ok) return UiFail(404, error!);
            return UiOk(new JsonObject
            {
                ["path"] = path ?? string.Join("/", segments!), ["window"] = ok.Window, ["id"] = ok.Id, ["frame"] = WindowInput.Current.Frame,
                ["note"] = "requested: ImGui activates it next frame if the widget is drawn then (unverified — a clipped row or a closed header is not activated)",
            });
        }

        /// <summary><c>POST /ui/imgui/type {path, text, enter?}</c> — activates a text field, then types into it (and Enter).</summary>
        public UiAnswer TypeImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body?["path"]?.GetValue<string>() is not { Length: > 0 } path) return UiFail(400, "A body {path, text, enter?}.");
            var text = body["text"]?.GetValue<string>() ?? "";
            // ⭐⭐ CE-18014 — {replace:true} CLEARS the box first (Ctrl+A, then the typing overwrites the selection, as for a person).
            //   ⛔ Without it this route APPENDS, and a second search silently looks for both strings glued together: measured on the
            //   Add Map Graphic picker, "route" then "Route" searched "routeRoute" and listed nothing.
            bool replace = body["replace"]?.GetValue<bool>() == true;
            var (r, error) = ImGuiElements.Activate(path);
            if (r is not { } ok) return UiFail(404, error!);
            var f = WindowInput.Current;
            int delay = 1;   // the field is editing from the next frame
            if (replace)
            {
                f.HoldKey((int)Raylib_cs.KeyboardKey.LeftControl, delay: 1);
                f.PressKey((int)Raylib_cs.KeyboardKey.A, delay: 1);
                f.ReleaseKey((int)Raylib_cs.KeyboardKey.LeftControl, delay: 3);
                delay = 4;
            }
            f.Type(text, delay);
            if (body["enter"]?.GetValue<bool>() == true) f.PressKey((int)Raylib_cs.KeyboardKey.Enter, delay: delay + 1);
            return UiOk(new JsonObject { ["path"] = path, ["window"] = ok.Window, ["id"] = ok.Id, ["typed"] = text.Length, ["replaced"] = replace, ["frame"] = f.Frame });
        }

        /// <summary><c>POST /ui/imgui/focus {window}</c> — focuses an ImGui window (then <c>/ui/input</c> keys go to it).</summary>
        public UiAnswer FocusImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body?["window"]?.GetValue<string>() is not { Length: > 0 } window) return UiFail(400, "A body {window:'Title'}.");
            return ImGuiElements.Focus(window)
                ? UiOk(new JsonObject { ["window"] = window, ["frame"] = WindowInput.Current.Frame })
                : UiFail(404, ImGuiElements.WindowMiss(window));   // ⭐ CE-18000 (§7.2a) — the miss NAMES the windows the host knows
        }
    }
}
