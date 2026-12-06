using System;
using System.Collections.Generic;
using System.Numerics;
using Fdp.Core;
using Fdp.Presentation.Raylib;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Diagnostics.Gizmos;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Tkb.Domain;
using NodeEditor.Core.Action;
using NodeEditor.Primitives;

namespace Hrot.UI.Common.Map3D
{
    /// <summary>
    /// ⭐⭐ CE-1994 / TI-2 layer ② (docs/DESIGN_Simulated_User_Input.md §1, §6 R-2 / R-7 / R-10 / R-11) — <b>a device HUD button by NAME</b>, through the real UI: the
    /// element's kind and index come from the device TYPE (the encoder's own mapping), its position from the station's KEPT HUD frame (the run the virtual panel
    /// hit-tests) at the station's own view size — and the click / key is INJECTED (<see cref="InputFrame"/>), so the hit test, ImGui's capture, the key routing,
    /// <c>DevicePanelClick</c>, the encoder, the flush and the A→S hop all run as for a person. ⛔ Never a direct <c>DevicePanelClick</c> (handoff, R-4305).
    /// Every refusal says why (a silent success is how CE-1993 hid). Not the hot path (a route's work).
    /// </summary>
    public static class HudInput
    {
        public sealed record Button(string Name, string Kind, int Index, string? Hotkey, string State, float X, float Y, float W, float H, bool Drawn);

        public sealed record Hud(long Device, string? Type, Button[] Buttons, bool Looking, long Clicks, long HotkeyPresses, long EventsPublished, long DroppedUnregistered);

        /// <summary>A refusal: the HTTP status and the reason.</summary>
        public sealed record Refusal(int Status, string Reason);

        /// <summary>The bound device's HUD — every element of its type, with where its chip is drawn this frame (if it is).</summary>
        public static (Hud? Hud, Refusal? Refusal) List(PossessionStation station, EntityRepository? w)
        {
            if (Bound(station, w, out var device, out var type, out var refusal) is not { } panel) return (null, refusal);
            var view = station.ViewLayer is { } vl ? vl.ViewFrame() : default;
            var size = panel.LastViewSize;
            var buttons = new List<Button>();
            Span<int> counts = stackalloc int[3];
            foreach (var e in type!.Elements)
            {
                int index = counts[(int)e.Kind]++;
                int at = PanelButtons.Find(view, (byte)e.Kind, (byte)index);
                var hotkey = HotkeyOf(station.Keymap, w!, device, e.Kind, index);
                if (at < 0) { buttons.Add(new Button(e.Name, e.Kind.ToString(), index, hotkey, "Hidden", 0, 0, 0, 0, false)); continue; }
                var p = view[at];
                var c = PanelButtons.CentreOnView(p, size);
                var tl = PanelButtons.CentreOnView(p with { PanelW = 0, PanelH = 0 }, size);
                buttons.Add(new Button(e.Name, e.Kind.ToString(), index, hotkey, p.PanelState.ToString(), tl.X, tl.Y, (c.X - tl.X) * 2f, (c.Y - tl.Y) * 2f, true));
            }
            long net = OperatedDevices.NetIdOf(w!, device);
            return (new Hud(net, DeviceTypes.TemplateOf(w!, device)?.Name, buttons.ToArray(), panel.Looking, panel.Clicks, panel.HotkeyPresses, panel.Encoder.EventsPublished, panel.Encoder.DroppedUnregistered), null);
        }

        /// <summary>Clicks the element's chip at its CENTRE through <paramref name="input"/> (with the button the keymap binds to Fire). The click lands one frame
        /// after the move (so ImGui's capture has seen the pointer there) and is released the frame after.</summary>
        public static (Vector2 At, Refusal? Refusal) Click(PossessionStation station, EntityRepository? w, InputFrame input, string element, Func<Vector2, string?>? panelOver = null)
        {
            if (Bound(station, w, out var device, out var type, out var refusal) is not { } panel) return (default, refusal);
            if (panel.Looking) return (default, new Refusal(409, "The panel is in LOOK (RMB held): the cursor is captured — release it first."));
            if (Element(type!, element) is not { } e) return (default, NoSuchElement(type!, element));
            var view = station.ViewLayer is { } vl ? vl.ViewFrame() : default;
            int at = PanelButtons.Find(view, (byte)e.Kind, (byte)e.Index);
            if (at < 0) return (default, new Refusal(409, $"'{element}' is not drawn on the HUD this frame (hidden by the device's state) — nothing to click."));
            if (view[at].PanelState == PanelButtonState.Disabled) return (default, new Refusal(409, $"'{element}' is disabled (greyed) this frame."));
            if (e.Kind == DeviceElementKind.Switch && station.PanelIo.LatchingOwnedElsewhere(device))
                return (default, new Refusal(409, $"'{element}' is a latching switch another source owns (D-135) — the panel refuses it."));
            int button = MouseButtonOf(station.Keymap, EmbodiedKeys.Fire);
            if (button < 0) return (default, new Refusal(409, "Fire is not bound to a mouse button in this keymap — a click cannot press a chip."));
            var centre = PanelButtons.CentreOnView(view[at], panel.LastViewSize);
            // ⭐ R-2 (measured live, §9.1) — a docked panel over the chip takes the mouse: the map would skip the press SILENTLY. Say so instead.
            if (panelOver?.Invoke(centre) is { } cover) return (centre, new Refusal(409, $"'{element}' is covered by the panel '{cover}' at ({centre.X:0}, {centre.Y:0}) — the map does not get a click there. Move or close the panel, or use POST /ui/hud/key."));
            input.Click(centre, button);
            return (centre, null);
        }

        /// <summary>Presses the element's keymap chord (modifiers held around the key) through <paramref name="input"/>.</summary>
        public static (string? Chord, Refusal? Refusal) Key(PossessionStation station, EntityRepository? w, InputFrame input, string element)
        {
            if (Bound(station, w, out var device, out var type, out var refusal) is null) return (null, refusal);
            if (Element(type!, element) is not { } e) return (null, NoSuchElement(type!, element));
            if (e.Kind == DeviceElementKind.Switch && station.PanelIo.LatchingOwnedElsewhere(device))
                return (null, new Refusal(409, $"'{element}' is a latching switch another source owns (D-135)."));
            if (Chord(station.Keymap, w!, device, e.Kind, e.Index) is not { } chord)
                return (null, new Refusal(409, $"'{element}' has no hotkey bound in this keymap."));
            int key = Fdp.Presentation.Input.RaylibKeyCodes.Of(chord.Key);
            if (key == 0) return (null, new Refusal(409, $"'{element}' is bound to {chord} — not a keyboard key (use the click)."));
            var mods = Modifiers(chord.Modifiers);
            foreach (var m in mods) input.HoldKey(m);
            input.PressKey(key);
            foreach (var m in mods) input.ReleaseKey(m, delay: 1);
            return (chord.ToString(), null);
        }

        private static VirtualPanelAdapter? Bound(PossessionStation station, EntityRepository? w, out Entity device, out DeviceDefDto? type, out Refusal? refusal)
        {
            device = station.BoundDevice;
            type = null;
            refusal = null;
            if (w is null) { refusal = new Refusal(409, "No world is shown."); return null; }
            if (!station.InFps) { refusal = new Refusal(409, "Nothing is possessed or operated on this station — possess a unit (or sit at a cabin seat) first."); return null; }
            if (device.IsNull) { refusal = new Refusal(409, "No device is bound to the view — press B to cycle to one (POST /ui/input {\"key\":\"B\"})."); return null; }
            type = DeviceTypes.Of(w, device);
            if (type is null) { refusal = new Refusal(409, "The bound device has no type descriptor (DeviceDefDto)."); return null; }
            if (station.PanelAdapter is not { } panel) { refusal = new Refusal(409, "The station has no virtual panel (no first-person driver)."); return null; }
            if (panel.LastViewSize == Vector2.Zero) { refusal = new Refusal(409, "The HUD has not been drawn yet (no frame since the device was bound) — retry next frame."); return null; }
            return panel;
        }

        private readonly record struct Found(DeviceElementKind Kind, int Index);

        private static Found? Element(DeviceDefDto type, string name)
        {
            Span<int> counts = stackalloc int[3];
            foreach (var e in type.Elements)
            {
                int index = counts[(int)e.Kind]++;
                if (string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase)) return new Found(e.Kind, index);
            }
            return null;
        }

        private static Refusal NoSuchElement(DeviceDefDto type, string name)
        {
            var names = new List<string>();
            foreach (var e in type.Elements) names.Add(e.Name);
            return new Refusal(404, $"The device has no element '{name}'. Its elements: {string.Join(", ", names)}.");
        }

        private static KeyBinding? Chord(Keymap keymap, EntityRepository w, Entity device, DeviceElementKind kind, int index)
        {
            if (!w.HasComponent<DeviceInfo>(device)) return null;
            var action = EmbodiedKeys.DeviceElement((int)w.GetComponentRO<DeviceInfo>(device).DeviceType, kind, index);
            for (int i = 0; i < keymap.Count; i++) if (keymap[i].Action.Equals(action)) return keymap[i].Chord;
            return null;
        }

        private static string? HotkeyOf(Keymap keymap, EntityRepository w, Entity device, DeviceElementKind kind, int index)
            => Chord(keymap, w, device, kind, index)?.ToString();

        private static int MouseButtonOf(Keymap keymap, ActionRef action)
        {
            for (int i = 0; i < keymap.Count; i++)
            {
                if (!keymap[i].Action.Equals(action)) continue;
                var key = keymap[i].Chord.Key;
                if (key == EditorKey.MouseLeft) return 0;
                if (key == EditorKey.MouseRight) return 1;
                if (key == EditorKey.MouseMiddle) return 2;
            }
            return -1;
        }

        private static List<int> Modifiers(KeyModifiers m)
        {
            var r = new List<int>();
            if ((m & KeyModifiers.Ctrl) != 0) r.Add((int)Raylib_cs.KeyboardKey.LeftControl);
            if ((m & KeyModifiers.Shift) != 0) r.Add((int)Raylib_cs.KeyboardKey.LeftShift);
            if ((m & KeyModifiers.Alt) != 0) r.Add((int)Raylib_cs.KeyboardKey.LeftAlt);
            return r;
        }
    }
}
