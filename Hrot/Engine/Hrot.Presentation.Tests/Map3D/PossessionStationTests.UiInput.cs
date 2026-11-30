using System.Numerics;
using Fdp.Presentation.Raylib;
using Fdp.Toolkit.Behavior.Devices;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

public sealed partial class PossessionStationTests
{
    /// <summary>A null hardware (a hidden window nobody touches): only injected input.</summary>
    private sealed class IdleHardware : IWindowHardware
    {
        public bool KeyDown(int key) => false;
        public bool KeyPressed(int key) => false;
        public bool KeyReleased(int key) => false;
        public int NextKeyPressed() => 0;
        public int NextCharPressed() => 0;
        public bool ButtonDown(int button) => false;
        public bool ButtonPressed(int button) => false;
        public bool ButtonReleased(int button) => false;
        public Vector2 MousePosition => new(5, 5);
        public Vector2 MouseDelta => Vector2.Zero;
        public Vector2 Wheel => Vector2.Zero;
        public void SetMousePosition(Vector2 position) { }
    }

    /// <summary>The window's provider over an <see cref="InputFrame"/> (what <c>RaylibInputProvider</c> is over <see cref="WindowInput"/>, without ImGui).</summary>
    private sealed class FrameProvider : IInputProvider
    {
        private readonly InputFrame _f;
        public FrameProvider(InputFrame f) => _f = f;
        public Vector2 MousePosition => _f.MousePosition;
        public Vector2 MouseDelta => _f.MouseDelta;
        public float MouseWheelMove => _f.Wheel.Y;
        public bool IsMouseButtonPressed(MapMouseButton b) => _f.IsButtonPressed((int)b);
        public bool IsMouseButtonDown(MapMouseButton b) => _f.IsButtonDown((int)b);
        public bool IsMouseButtonReleased(MapMouseButton b) => _f.IsButtonReleased((int)b);
        public bool IsKeyPressed(MapKeyboardKey k) => _f.IsKeyPressed((int)k);
        public bool IsKeyDown(MapKeyboardKey k) => _f.IsKeyDown((int)k);
        public bool IsKeyReleased(MapKeyboardKey k) => _f.IsKeyReleased((int)k);
        public int GetKeyPressed() => _f.GetKeyPressed();
        public bool IsMouseCaptured => false;
        public bool IsKeyboardCaptured => false;
        public void SetCursorLocked(bool locked) => _f.CursorLocked = locked;
        public void SetMousePosition(Vector2 p) => _f.SetMousePosition(p);
    }

    private static void UiFrames(PanelRig r, InputFrame f, int n)
    {
        var provider = new FrameProvider(f);
        for (int i = 0; i < n; i++)
        {
            f.BeginFrame();
            r.Station.Update(0.016f);
            r.View.Camera3D.HandleInput(provider);
            r.W.Bus.SwapBuffers();
            r.Probe.Read(r.W);
        }
    }

    /// <summary>
    /// ⭐⭐ CE-1994 / TI-2 layer ② (docs/DESIGN_Simulated_User_Input.md §5 U-R2) — a device HUD button BY NAME, through the real station: <c>HudInput.List</c> names every
    /// element of the type with its chip; <c>Click("POWER")</c> injects a click at the chip's CENTRE and the station's own hit test presses the switch;
    /// <c>Key("RANGE")</c> presses the keymap's chord and the type's hotkey row presses the button — the same counters a person's click and key bump. Every
    /// refusal says why. 🔴 Red-proof (compiles): <c>Click</c> aiming at the chip's top-left instead of <c>CentreOnView</c> ⇒ the hit misses ⇒ red.
    /// </summary>
    [Fact]
    public void CE1994_AHudButtonByName_IsClickedAndKeyedThroughTheRealStation_AndEveryRefusalSaysWhy()
    {
        using var r = BoundToADevice();
        var f = new InputFrame(new IdleHardware());
        UiFrames(r, f, 1);                                                   // a bound frame: the panel knows the view size

        var (hud, none) = HudInput.List(r.Station, r.W);
        Assert.Null(none);
        Assert.Equal(new[] { "RANGE", "POWER", "ZOOM" }, System.Array.ConvertAll(hud!.Buttons, b => b.Name));
        var power = hud.Buttons[1];
        Assert.True(power.Drawn);
        Assert.Equal("Switch", power.Kind);
        Assert.Equal(1100f, power.X + power.W / 2f, 1);                      // the chip's centre on the 1280 × 720 view
        Assert.Equal(425f, power.Y + power.H / 2f, 1);
        Assert.False(hud.Buttons[2].Drawn);                                  // ZOOM has no chip this frame

        var (at, refused) = HudInput.Click(r.Station, r.W, f, "power");
        Assert.Null(refused);
        Assert.Equal(PanelRig.Power, at);
        UiFrames(r, f, 3);                                                   // move · press · release
        Assert.Equal((byte)1, r.Input.Switches[0]);                          // ⭐ OFF → ON, by the station's own hit test
        Assert.Equal(1, r.Driver.Panel.Clicks);

        var (chord, keyRefused) = HudInput.Key(r.Station, r.W, f, "RANGE");
        Assert.Null(keyRefused);
        Assert.Equal("R", chord);
        UiFrames(r, f, 2);
        Assert.Equal((byte)1, r.Input.Presses[0]);                           // ⭐ the type's hotkey row: RANGE pressed
        Assert.Equal(1, r.Driver.Panel.HotkeyPresses);

        var (_, unknown) = HudInput.Click(r.Station, r.W, f, "LASER");
        Assert.Equal(404, unknown!.Status);
        Assert.Contains("RANGE, POWER, ZOOM", unknown.Reason);
        var (_, hidden) = HudInput.Click(r.Station, r.W, f, "ZOOM");
        Assert.Equal(409, hidden!.Status);
        Assert.Contains("not drawn", hidden.Reason);
        var (_, noKey) = HudInput.Key(r.Station, r.W, f, "ZOOM");
        Assert.Equal(409, noKey!.Status);

        var b = new Input(); b.Pressed.Add((int)Raylib_cs.KeyboardKey.B);
        r.Frame(b);                                                          // B: the plain eye — no device
        var (_, unbound) = HudInput.Click(r.Station, r.W, f, "POWER");
        Assert.Equal(409, unbound!.Status);
        Assert.Contains("No device is bound", unbound.Reason);
    }
}
