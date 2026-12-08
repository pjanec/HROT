using System.Numerics;
using Raylib_cs;
using ImGuiNET;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Presentation.Raylib;

namespace Fdp.Toolkit.Vis2D.Defaults
{
    /// <summary>The window's <see cref="IInputProvider"/>. ⭐ CE-1994 — reads <see cref="WindowInput"/> (the hardware AND injected input, one per process), never
    /// raylib's keyboard / mouse directly; the gamepad is raylib's (not keyboard / mouse).</summary>
    public class RaylibInputProvider : IInputProvider
    {
        public Vector2 MousePosition => WindowInput.GetMousePosition();
        public Vector2 MouseDelta => WindowInput.GetMouseDelta();
        public float MouseWheelMove => WindowInput.GetMouseWheelMove();

        /// <remarks>⭐ CE-1072 — never while the cursor is LOCKED: the hidden cursor's position still wanders, and over a docked panel
        /// ImGui would claim the mouse and the first-person view would stop receiving its input until it wandered back.</remarks>
        public bool IsMouseCaptured => !CursorLocked && ImGuiNET.ImGui.GetIO().WantCaptureMouse;

        /// <summary>⭐ CE-1072 — true while <see cref="SetCursorLocked"/> holds the cursor (the map owns the mouse).</summary>
        public bool CursorLocked { get; private set; }
        /// <remarks>⭐ B-10 K1 (docs/UX/DESIGN_Input_And_Commands.md §5 ⑥, CE-4282) — the map reads keys only while it HAS THE KEYBOARD
        /// (<see cref="Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard"/>: a click on the map takes it, a click on a panel gives it back) — ⛔ no
        /// longer whenever the mouse happens to be over it. A locked cursor (first person) is the map's, keyboard included.</remarks>
        public bool IsKeyboardCaptured => ImGuiNET.ImGui.GetIO().WantCaptureKeyboard
                                          || (!CursorLocked && !Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard);

        public bool IsMouseButtonPressed(MapMouseButton button) =>
            WindowInput.IsMouseButtonPressed((Raylib_cs.MouseButton)(int)button);
        public bool IsMouseButtonDown(MapMouseButton button) =>
            WindowInput.IsMouseButtonDown((Raylib_cs.MouseButton)(int)button);
        public bool IsMouseButtonReleased(MapMouseButton button) =>
            WindowInput.IsMouseButtonReleased((Raylib_cs.MouseButton)(int)button);

        public bool IsKeyPressed(MapKeyboardKey key) =>
            WindowInput.IsKeyPressed((Raylib_cs.KeyboardKey)(int)key);
        public bool IsKeyDown(MapKeyboardKey key) =>
            WindowInput.IsKeyDown((Raylib_cs.KeyboardKey)(int)key);
        public bool IsKeyReleased(MapKeyboardKey key) =>
            WindowInput.IsKeyReleased((Raylib_cs.KeyboardKey)(int)key);
        public int GetKeyPressed() => WindowInput.GetKeyPressed();

        // ⭐ SD-S2a (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-102) — pad 0, raw (the keymap reader applies the one deadzone)
        private const int Pad = 0;
        public bool GamepadAvailable => Raylib.IsGamepadAvailable(Pad);
        public float GamepadAxis(MapGamepadAxis axis) => Raylib.GetGamepadAxisMovement(Pad, (Raylib_cs.GamepadAxis)(int)axis);
        public bool GamepadButtonDown(MapGamepadButton button) => Raylib.IsGamepadButtonDown(Pad, (Raylib_cs.GamepadButton)(int)button);
        public bool GamepadButtonPressed(MapGamepadButton button) => Raylib.IsGamepadButtonPressed(Pad, (Raylib_cs.GamepadButton)(int)button);
        // ⭐ CE-2514 (DT-4) — the joystick / transmitter's axes by index
        public int GamepadAxisCount => Raylib.IsGamepadAvailable(Pad) ? Raylib.GetGamepadAxisCount(Pad) : 0;
        public float GamepadAxisRaw(int index) => index >= 0 && Raylib.IsGamepadAvailable(Pad) ? Raylib.GetGamepadAxisMovement(Pad, (Raylib_cs.GamepadAxis)index) : 0f;
        public string GamepadName => Raylib.IsGamepadAvailable(Pad) ? Raylib.GetGamepadName_(Pad) ?? "" : "";

        /// <summary>⭐ CE-3174 — the first-person view's cursor lock (Raylib keeps reporting <see cref="MouseDelta"/>).</summary>
        public void SetCursorLocked(bool locked)
        {
            if (locked == CursorLocked) return;
            CursorLocked = locked;
            WindowInput.Current.CursorLocked = locked;   // ⭐ CE-1994 §7.1 — a locked cursor's motion never takes an injected pointer back
            if (locked) Fdp.Presentation.Input.KeyboardFocus.MapHasKeyboard = true;   // ⭐ B-10 K1 — first person: the map has the keyboard
            if (locked) Raylib.DisableCursor();
            else Raylib.EnableCursor();
            // ⭐ CE-1072 — and ImGui ignores the mouse meanwhile, so no panel hovers, clicks or captures under the hidden cursor
            var io = ImGuiNET.ImGui.GetIO();
            if (locked) io.ConfigFlags |= ImGuiConfigFlags.NoMouse;
            else io.ConfigFlags &= ~ImGuiConfigFlags.NoMouse;
        }

        /// <summary>⭐ SD-S5v (devices §3.13e D-123) — the RMB-look gives the cursor back where it was (raylib's EnableCursor centres it).</summary>
        public void SetMousePosition(Vector2 position) => WindowInput.SetMousePosition(position);
    }
}
