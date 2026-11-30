using System;
using System.Numerics;
using System.Runtime.InteropServices;
using ImGuiNET;
using Raylib_cs;

namespace Fdp.Presentation.Raylib;

/// <summary>
/// ⭐⭐ CE-1994 / TI-2 R-3 (docs/DESIGN_Simulated_User_Input.md §6, user `2026-11-30`: <i>"make the imgui input consistent with others so it reads the wrapped input
/// source. we want the imgui panels driven."</i>) — <b>ImGui's frame start, reading <see cref="WindowInput"/></b>, never raylib: a host calls <see cref="Begin"/>
/// instead of <c>rlImGui.Begin()</c> (the pair is <see cref="ImGuiRenderer.End"/>). ⇒ the map and every ImGui panel see ONE input — a person's and an agent's —
/// and ImGui's <c>WantCaptureMouse</c> is judged where an injected click aims, not where the hidden window's real pointer happens to sit (R-2).
/// <para>⭐ Mirrors rlImGui 3.2.0's <c>NewFrame</c> + <c>FrameEvents</c> (display size, DPI, delta time, <c>WantSetMousePos</c>, the cursor shape, focus, modifiers,
/// the key map, the gamepad nav keys) with two changes: every input read goes through <see cref="WindowInput"/>, and keys are sent as LEVEL changes (a tap shorter
/// than a frame — pressed and released between two polls — is sent down then up, which rlImGui's queue-down / released-up pair left stuck down).
/// ⛔ 0 B per steady frame.</para>
/// </summary>
public static class ImGuiInput
{
    // rlImGui 3.2.0's RaylibKeyMap (raylib KeyboardKey → ImGuiKey), as pairs
    private static readonly int[] KeyMap =
    {
        39,596, 44,597, 45,598, 46,599, 47,600, 48,536, 49,537, 50,538, 51,539, 52,540, 53,541, 54,542, 55,543, 56,544, 57,545, 59,601, 61,602,
        65,546, 66,547, 67,548, 68,549, 69,550, 70,551, 71,552, 72,553, 73,554, 74,555, 75,556, 76,557, 77,558, 78,559, 79,560, 80,561, 81,562,
        82,563, 83,564, 84,565, 85,566, 86,567, 87,568, 88,569, 89,570, 90,571, 32,524, 256,526, 257,525, 258,512, 259,523, 260,521, 261,522,
        262,514, 263,513, 264,516, 265,515, 266,517, 267,518, 268,519, 269,520, 280,607, 281,608, 282,609, 283,610, 284,611, 290,572, 291,573,
        292,574, 293,575, 294,576, 295,577, 296,578, 297,579, 298,580, 299,581, 300,582, 301,583, 340,528, 341,527, 342,529, 343,530, 344,532,
        345,531, 346,533, 347,534, 348,535, 91,603, 92,604, 93,605, 96,606, 320,612, 321,613, 322,614, 323,615, 324,616, 325,617, 326,618,
        327,619, 328,620, 329,621, 330,622, 331,623, 332,624, 333,625, 334,626, 335,627, 336,628,
    };
    // rlImGui's mouse cursor map (ImGuiMouseCursor → raylib MouseCursor); −1 = not mapped (the default arrow)
    private static readonly int[] CursorMap = { 1, 2, 9, 6, 5, 8, 7, 4, 10 };
    // rlImGui's mouse buttons: raylib 0,1,2,5,6 → ImGui 0..4
    private static readonly int[] Buttons = { 0, 1, 2, 5, 6 };
    // the gamepad nav keys (only with NavEnableGamepad), rlImGui's table: raylib GamepadButton → ImGuiKey
    private static readonly int[] PadKeys = { 1,639, 2,638, 3,640, 4,637, 5,635, 6,633, 7,636, 8,634, 9,641, 10,643, 11,642, 12,644, 16,645, 17,646, 13,631, 15,632 };

    private static readonly bool[] s_keyDown = new bool[KeyMap.Length / 2];
    private static bool s_focused = true, s_ctrl, s_shift, s_alt, s_super;
    private static int s_cursor = 9;

    /// <summary>Instead of <c>rlImGui.Begin(dt)</c>: the display, the frame's input from <see cref="WindowInput"/>, then <c>ImGui.NewFrame()</c>.</summary>
    public static void Begin(float dt = -1f)
    {
        var input = WindowInput.Current;
        var io = ImGui.GetIO();
        NewFrame(io, input, dt);
        FrameEvents(io, input);
        ImGui.NewFrame();
    }

    private static void NewFrame(ImGuiIOPtr io, InputFrame input, float dt)
    {
        if (Raylib_cs.Raylib.IsWindowFullscreen())
        {
            int m = Raylib_cs.Raylib.GetCurrentMonitor();
            io.DisplaySize = new Vector2(Raylib_cs.Raylib.GetMonitorWidth(m), Raylib_cs.Raylib.GetMonitorHeight(m));
        }
        else io.DisplaySize = new Vector2(Raylib_cs.Raylib.GetScreenWidth(), Raylib_cs.Raylib.GetScreenHeight());
        io.DisplayFramebufferScale = Vector2.One;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX) || Raylib_cs.Raylib.IsWindowState(ConfigFlags.HighDpiWindow))
            io.DisplayFramebufferScale = Raylib_cs.Raylib.GetWindowScaleDPI();
        io.DeltaTime = dt >= 0f ? dt : Raylib_cs.Raylib.GetFrameTime();

        if (io.WantSetMousePos) input.SetMousePosition(io.MousePos);
        else { var p = input.MousePosition; io.AddMousePosEvent(p.X, p.Y); }
        for (int i = 0; i < Buttons.Length; i++)
        {
            if (input.IsButtonPressed(Buttons[i])) io.AddMouseButtonEvent(i, true);
            else if (input.IsButtonReleased(Buttons[i])) io.AddMouseButtonEvent(i, false);
        }
        var wheel = input.Wheel;
        io.AddMouseWheelEvent(wheel.X, wheel.Y);

        if ((io.ConfigFlags & ImGuiConfigFlags.NoMouseCursorChange) != 0) return;
        int cursor = (int)ImGui.GetMouseCursor();
        if (cursor == s_cursor && !io.MouseDrawCursor) return;
        s_cursor = cursor;
        if (io.MouseDrawCursor || cursor == (int)ImGuiMouseCursor.None) { Raylib_cs.Raylib.HideCursor(); return; }
        Raylib_cs.Raylib.ShowCursor();
        Raylib_cs.Raylib.SetMouseCursor((uint)cursor < (uint)CursorMap.Length ? (MouseCursor)CursorMap[cursor] : MouseCursor.Default);
    }

    private static void FrameEvents(ImGuiIOPtr io, InputFrame input)
    {
        bool focused = Raylib_cs.Raylib.IsWindowFocused();   // window state, not keyboard / mouse
        if (focused != s_focused) io.AddFocusEvent(focused);
        s_focused = focused;

        Modifier(io, ImGuiKey.ModCtrl, input.IsKeyDown((int)KeyboardKey.RightControl) || input.IsKeyDown((int)KeyboardKey.LeftControl), ref s_ctrl);
        Modifier(io, ImGuiKey.ModShift, input.IsKeyDown((int)KeyboardKey.RightShift) || input.IsKeyDown((int)KeyboardKey.LeftShift), ref s_shift);
        Modifier(io, ImGuiKey.ModAlt, input.IsKeyDown((int)KeyboardKey.RightAlt) || input.IsKeyDown((int)KeyboardKey.LeftAlt), ref s_alt);
        Modifier(io, ImGuiKey.ModSuper, input.IsKeyDown((int)KeyboardKey.RightSuper) || input.IsKeyDown((int)KeyboardKey.LeftSuper), ref s_super);

        // keys as LEVEL changes; a key pressed this frame but already up (a tap between two polls) goes down then up
        var tapped = input.KeysPressedThisFrame;
        for (int i = 0; i < s_keyDown.Length; i++)
        {
            int rl = KeyMap[i * 2];
            var key = (ImGuiKey)KeyMap[i * 2 + 1];
            bool down = input.IsKeyDown(rl);
            if (!down && !s_keyDown[i] && tapped.IndexOf(rl) >= 0) { io.AddKeyEvent(key, true); io.AddKeyEvent(key, false); continue; }
            if (down != s_keyDown[i]) io.AddKeyEvent(key, down);
            s_keyDown[i] = down;
        }
        var chars = input.CharsThisFrame;
        for (int i = 0; i < chars.Length; i++) io.AddInputCharacter((uint)chars[i]);

        // the gamepad nav keys (pad state is not keyboard / mouse; read as rlImGui does)
        if ((io.ConfigFlags & ImGuiConfigFlags.NavEnableGamepad) != 0 && Raylib_cs.Raylib.IsGamepadAvailable(0))
        {
            for (int i = 0; i < PadKeys.Length; i += 2)
            {
                if (Raylib_cs.Raylib.IsGamepadButtonPressed(0, (GamepadButton)PadKeys[i])) io.AddKeyEvent((ImGuiKey)PadKeys[i + 1], true);
                else if (Raylib_cs.Raylib.IsGamepadButtonReleased(0, (GamepadButton)PadKeys[i])) io.AddKeyEvent((ImGuiKey)PadKeys[i + 1], false);
            }
            Stick(io, GamepadAxis.LeftX, ImGuiKey.GamepadLStickLeft, ImGuiKey.GamepadLStickRight);
            Stick(io, GamepadAxis.LeftY, ImGuiKey.GamepadLStickUp, ImGuiKey.GamepadLStickDown);
            Stick(io, GamepadAxis.RightX, ImGuiKey.GamepadRStickLeft, ImGuiKey.GamepadRStickRight);
            Stick(io, GamepadAxis.RightY, ImGuiKey.GamepadRStickUp, ImGuiKey.GamepadRStickDown);
        }
    }

    private static void Modifier(ImGuiIOPtr io, ImGuiKey key, bool down, ref bool last)
    {
        if (down != last) io.AddKeyEvent(key, down);
        last = down;
    }

    private static void Stick(ImGuiIOPtr io, GamepadAxis axis, ImGuiKey neg, ImGuiKey pos)
    {
        float v = Raylib_cs.Raylib.GetGamepadAxisMovement(0, axis);
        io.AddKeyAnalogEvent(neg, v < -0.2f, v < -0.2f ? -v : 0f);
        io.AddKeyAnalogEvent(pos, v > 0.2f, v > 0.2f ? v : 0f);
    }
}
