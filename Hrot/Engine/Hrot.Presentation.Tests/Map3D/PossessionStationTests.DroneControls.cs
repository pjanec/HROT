using System;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐⭐ CE-2514 (DT-4, docs/designs/training/DESIGN_Drone_Operator_Training.md §5, §8 D4) — the drone ground station's CONTROLS on a real station bound to the drone type: the keyboard-and-mouse
/// adapter is rows of the type's own keymap place (W S pitch · A D roll · Q E yaw · R F climb · 1 2 3 the mode buttons, one press each), a pad or a transmitter in joystick mode is read through the
/// ONE input seam by axis INDEX through the calibration and the stick mode (Mode 2 default, Mode 1 swaps throttle and pitch), and the input in use is what <see cref="VirtualPanelAdapter.DroneInput"/>
/// says (the attempt records it). Red-proofs (compile): the Mode 1 branch of <c>DroneControls.Map</c> dropped ⇒ the Mode 1 row; the keyboard rows undeclared ⇒ the keyboard rows.
/// </summary>
public sealed partial class PossessionStationTests
{
    private static Input Keyboard(params Raylib_cs.KeyboardKey[] held)
    {
        var i = new Input();
        foreach (var k in held) i.Keys.Add((int)k);
        return i;
    }

    private static Input Transmitter(float a0 = 0f, float a1 = 0f, float a2 = 0f, float a3 = 0f, int axes = 8, string name = "RadioMaster Pocket")
    {
        var i = new Input { PadConnected = true, PadRaw = new float[axes], PadName = name };
        i.PadRaw[0] = a0; i.PadRaw[1] = a1; i.PadRaw[2] = a2; i.PadRaw[3] = a3;
        return i;
    }

    [Fact]
    public void DT4_TheKeyboardAdapter_FliesTheFourAxes_AndTheNumberKeysPressTheModeButtonsOnce()
    {
        using var r = BoundToADevice(drone: true);
        r.Driver.Panel.DroneSettings = DroneControlSettings.Default;
        r.Frame(Keyboard(Raylib_cs.KeyboardKey.W, Raylib_cs.KeyboardKey.E, Raylib_cs.KeyboardKey.R, Raylib_cs.KeyboardKey.D));
        var c = r.Input;
        Assert.Equal(DroneInputKind.Keyboard, r.Driver.Panel.DroneInput);
        Assert.Equal(1f, c.Axes[DroneControls.Pitch]); Assert.Equal(1f, c.Axes[DroneControls.Yaw]);       // W forward · E turn right
        Assert.Equal(1f, c.Axes[DroneControls.Throttle]); Assert.Equal(1f, c.Axes[DroneControls.Roll]);   // R climb · D right
        r.Frame(Keyboard(Raylib_cs.KeyboardKey.S, Raylib_cs.KeyboardKey.Q, Raylib_cs.KeyboardKey.F, Raylib_cs.KeyboardKey.A));
        c = r.Input;
        Assert.Equal(-1f, c.Axes[DroneControls.Pitch]); Assert.Equal(-1f, c.Axes[DroneControls.Yaw]);
        Assert.Equal(-1f, c.Axes[DroneControls.Throttle]); Assert.Equal(-1f, c.Axes[DroneControls.Roll]);
        r.Frame(Keyboard());
        Assert.Equal(0f, r.Input.Axes[DroneControls.Pitch]);

        // 1 / 2 / 3 = ARM (button 1) / TAKEOFF (2) / LAND (3): ONE press each — TAKEOFF also has its own key T, listed once
        long before = r.Input.Presses[2];
        var two = Keyboard(); two.Pressed.Add((int)Raylib_cs.KeyboardKey.Two);
        r.Frame(two);
        Assert.Equal(before + 1, r.Input.Presses[2]);
        long arm = r.Input.Presses[1];
        var one = Keyboard(); one.Pressed.Add((int)Raylib_cs.KeyboardKey.One);
        r.Frame(one);
        Assert.Equal(arm + 1, r.Input.Presses[1]);
        long takeoff = r.Input.Presses[2];
        var t = Keyboard(); t.Pressed.Add((int)Raylib_cs.KeyboardKey.T);
        r.Frame(t);
        Assert.Equal(takeoff + 1, r.Input.Presses[2]);   // the type's own key still presses the same button
    }

    [Fact]
    public void DT4_ATransmitter_IsReadByAxisIndex_ThroughMode2ByDefault_AndMode1SwapsThrottleAndPitch()
    {
        using var r = BoundToADevice(drone: true);
        // raw: axis0 left X = 0.5 · axis1 left Y = −1 (up) · axis2 right X = −0.5 · axis3 right Y = −1 (up)
        r.Driver.Panel.DroneSettings = DroneControlSettings.Default with { Mode = DroneStickMode.Mode2 };
        r.Frame(Transmitter(0.5f, -1f, -0.5f, -1f));
        var c = r.Input;
        Assert.Equal(DroneInputKind.Joystick, r.Driver.Panel.DroneInput);   // 8 axes: a transmitter, not a pad
        float half = (0.5f - DroneAxisCalibration.DefaultDeadzone) / (1f - DroneAxisCalibration.DefaultDeadzone);
        Assert.Equal(half, c.Axes[DroneControls.Yaw], 4);
        Assert.Equal(1f, c.Axes[DroneControls.Throttle], 4);                // Mode 2: left up = throttle
        Assert.Equal(-half, c.Axes[DroneControls.Roll], 4);
        Assert.Equal(1f, c.Axes[DroneControls.Pitch], 4);                   // right up = pitch forward
        r.Driver.Panel.DroneSettings = DroneControlSettings.Default with { Mode = DroneStickMode.Mode1 };
        r.Frame(Transmitter(0.5f, -1f, -0.5f, 0f));
        c = r.Input;
        Assert.Equal(1f, c.Axes[DroneControls.Pitch], 4);                   // Mode 1: left up = pitch …
        Assert.Equal(0f, c.Axes[DroneControls.Throttle], 4);                // … right up = throttle (at rest here)
        Assert.Equal(half, c.Axes[DroneControls.Yaw], 4);                   // yaw and roll stay on the X axes
        // a six-axis pad with a pad's name is a GAMEPAD
        r.Frame(Transmitter(axes: 6, name: "Xbox Wireless Controller"));
        Assert.Equal(DroneInputKind.Gamepad, r.Driver.Panel.DroneInput);
    }

    [Fact]
    public void DT4_TheCalibration_ReachesBothEnds_OfAnOffCentreStick_AndAnAxisCanBeReassignedAndReversed()
    {
        using var r = BoundToADevice(drone: true);
        var axes = DroneControlSettings.DefaultAxes();
        axes[0] = axes[0] with { Centre = 0.2f, Min = -0.6f, Max = 0.9f, Deadzone = 0.05f };   // an off-centre stick that does not reach −1
        axes[1] = axes[1] with { Index = 5, Invert = false };                                    // throttle read from hardware axis 5, not reversed
        r.Driver.Panel.DroneSettings = DroneControlSettings.Default with { Axes = axes };
        var i = Transmitter(); i.PadRaw[0] = -0.6f; i.PadRaw[5] = 1f;
        r.Frame(i);
        Assert.Equal(-1f, r.Input.Axes[DroneControls.Yaw], 4);               // the low end of ITS range is full deflection
        Assert.Equal(1f, r.Input.Axes[DroneControls.Throttle], 4);           // the reassigned axis, not reversed
        i.PadRaw[0] = 0.2f; i.PadRaw[5] = 0f;
        r.Frame(i);
        Assert.Equal(0f, r.Input.Axes[DroneControls.Yaw], 4);                // its own centre is zero
    }

    [Fact]
    public void DT4_TheMouse_TiltsTheGimbalInSteps_OnlyForKeyboardAndMouse()
    {
        using var r = BoundToADevice(drone: true);
        r.Driver.Panel.DroneSettings = DroneControlSettings.Default;
        var look = Keyboard(); look.RightDown = true; look.MouseDelta = new System.Numerics.Vector2(0f, VirtualPanelAdapter.GimbalPixelsPerStep * 2.1f);   // right button held, dragged down
        long down = r.Input.Presses[6];
        r.Frame(look); r.Frame(look);
        Assert.True(r.Input.Presses[6] - down >= 2, $"CAM DOWN pressed by the drag ({r.Input.Presses[6] - down})");
        // the same drag with a transmitter plugged in tilts nothing: the transmitter's own switch does
        var tx = Transmitter(); tx.RightDown = true; tx.MouseDelta = look.MouseDelta;
        long now = r.Input.Presses[6];
        r.Frame(tx);
        Assert.Equal(now, r.Input.Presses[6]);
    }
}
