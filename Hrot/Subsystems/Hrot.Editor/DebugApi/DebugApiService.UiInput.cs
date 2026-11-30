using System;
using System.Numerics;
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
            });
        }

        /// <summary><c>POST /ui/input</c> — <c>{key}</c> press · <c>{keyDown}</c> · <c>{keyUp}</c> · <c>{click:{x,y,button?}}</c> · <c>{move:{x,y}}</c> ·
        /// <c>{wheel}</c> · <c>{text}</c> · or <c>{events:[…]}</c> of those, in order (each one a frame after the previous).</summary>
        public UiAnswer PostUiInput(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body is null) return UiFail(400, "A body: {key:'P'} · {keyDown:'Shift'} · {keyUp:'Shift'} · {click:{x,y,button}} · {move:{x,y}} · {wheel:1} · {text:'abc'} · {events:[…]}.");
            var f = WindowInput.Current;
            int queued = 0, delay = 0;
            if (body["events"] is JsonArray events)
            {
                foreach (var e in events)
                {
                    if (One(f, e, delay, ref queued) is { } err) return UiFail(400, err);
                    delay += 3;   // the next event after this one has landed (a click spans three frames)
                }
            }
            else if (One(f, body, 0, ref queued) is { } err) return UiFail(400, err);
            return UiOk(new JsonObject { ["queued"] = queued, ["frame"] = f.Frame, ["note"] = "applied from the next frame; GET /ui/input shows what landed" });
        }

        private static string? One(InputFrame f, JsonNode? e, int delay, ref int queued)
        {
            if (e is null) return "A null event.";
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
            return "An event is one of: key · keyDown · keyUp · click · move · wheel · text.";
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
            var (at, refusal) = HudInput.Click(ShownStation!, ShownWorld, WindowInput.Current, element);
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

        /// <summary><c>POST /ui/imgui/activate {path}</c> — an ImGui widget by its ID path, activated by ImGui on the next frame (§7.2).</summary>
        public UiAnswer ActivateImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body?["path"]?.GetValue<string>() is not { Length: > 0 } path) return UiFail(400, "A body {path:'Window/Label'} — the window's title, PushID scopes (#3 for an integer), child windows, then the label.");
            var (r, error) = ImGuiElements.Activate(path);
            if (r is not { } ok) return UiFail(404, error!);
            return UiOk(new JsonObject
            {
                ["path"] = path, ["window"] = ok.Window, ["id"] = ok.Id, ["frame"] = WindowInput.Current.Frame,
                ["note"] = "requested: ImGui activates it next frame if the widget is drawn then (unverified — a clipped row or a closed header is not activated)",
            });
        }

        /// <summary><c>POST /ui/imgui/type {path, text, enter?}</c> — activates a text field, then types into it (and Enter).</summary>
        public UiAnswer TypeImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body?["path"]?.GetValue<string>() is not { Length: > 0 } path) return UiFail(400, "A body {path, text, enter?}.");
            var text = body["text"]?.GetValue<string>() ?? "";
            var (r, error) = ImGuiElements.Activate(path);
            if (r is not { } ok) return UiFail(404, error!);
            var f = WindowInput.Current;
            f.Type(text, delay: 1);   // the field is editing from the next frame
            if (body["enter"]?.GetValue<bool>() == true) f.PressKey((int)Raylib_cs.KeyboardKey.Enter, delay: 2);
            return UiOk(new JsonObject { ["path"] = path, ["window"] = ok.Window, ["id"] = ok.Id, ["typed"] = text.Length, ["frame"] = f.Frame });
        }

        /// <summary><c>POST /ui/imgui/focus {window}</c> — focuses an ImGui window (then <c>/ui/input</c> keys go to it).</summary>
        public UiAnswer FocusImGui(JsonNode? body)
        {
            if (NoWindow() is { } no) return no;
            if (body?["window"]?.GetValue<string>() is not { Length: > 0 } window) return UiFail(400, "A body {window:'Title'}.");
            return ImGuiElements.Focus(window)
                ? UiOk(new JsonObject { ["window"] = window, ["frame"] = WindowInput.Current.Frame })
                : UiFail(404, $"No ImGui window named '{window}'.");
        }
    }
}
