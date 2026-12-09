using System;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Tkb.Domain;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Controls;
using Hrot.UI.Common.Map3D;
using NodeEditor.Core.Action;
using NodeEditor.Primitives;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// CE-2514 (DT-4, drone design §9.8) — the drone station's controls: keys on an axis (W/S pitch, A/D roll, Q/E yaw, R/F climb), the Mode 1 / 2 pad swap,
/// the pad calibration before the one deadzone, and the "Input" fact (gamepad / keyboard) the attempt records.
/// </summary>
public sealed partial class PossessionStationTests
{
    private static DeviceDefDto DroneLikeType() => new()
    {
        Behavior = Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation,
        RcSticks = true,
        Elements =
        {
            DeviceElementDto.Axis("YAW", "E", "Q"), DeviceElementDto.Axis("THROTTLE", "R", "F"),
            DeviceElementDto.Axis("ROLL", "D", "A"), DeviceElementDto.Axis("PITCH", "W", "S"),
        },
    };

    private static PanelRig DroneRig(ControlSettings? controls = null) => BoundToADevice(custom: DroneLikeType(), typeName: "Drone station", controls: controls);

    private static Input KeysDown(params Raylib_cs.KeyboardKey[] keys)
    {
        var i = new Input();
        foreach (var k in keys) i.Keys.Add((int)k);
        return i;
    }

    private static Input PadAt(float leftX = 0f, float leftY = 0f, float rightX = 0f, float rightY = 0f)
    {
        var i = new Input { PadConnected = true };
        i.PadAxes[(int)MapGamepadAxis.LeftX] = leftX; i.PadAxes[(int)MapGamepadAxis.LeftY] = leftY;
        i.PadAxes[(int)MapGamepadAxis.RightX] = rightX; i.PadAxes[(int)MapGamepadAxis.RightY] = rightY;
        return i;
    }

    /// <summary>⭐ DT4-1/2 — every drone key drives ITS axis with the sign the station reads: W pitch +, D roll +, E yaw +, R climb +; the opposite key the opposite sign; and only that axis.</summary>
    [Fact]
    public void DT4_EveryDroneKey_DrivesItsAxis_WithTheRightSign()
    {
        // axes: YAW 0, THROTTLE 1, ROLL 2, PITCH 3
        var cases = new (Raylib_cs.KeyboardKey Key, int Axis, float Sign)[]
        {
            (Raylib_cs.KeyboardKey.W, 3, 1f), (Raylib_cs.KeyboardKey.S, 3, -1f),
            (Raylib_cs.KeyboardKey.D, 2, 1f), (Raylib_cs.KeyboardKey.A, 2, -1f),
            (Raylib_cs.KeyboardKey.E, 0, 1f), (Raylib_cs.KeyboardKey.Q, 0, -1f),
            (Raylib_cs.KeyboardKey.R, 1, 1f), (Raylib_cs.KeyboardKey.F, 1, -1f),
        };
        foreach (var (key, axis, sign) in cases)
        {
            using var r = DroneRig();
            r.Frame(KeysDown(key));
            for (int a = 0; a < 4; a++)
                Assert.Equal(a == axis ? sign : 0f, r.Input.Axes[a], 4);
            r.Frame(new Input());
            Assert.Equal(0f, r.Input.Axes[axis], 4);          // let go: at rest
        }
    }

    /// <summary>⭐ DT4-1 — opposite keys cancel; a key and the pad add and clamp to 1.</summary>
    [Fact]
    public void DT4_OppositeKeysCancel_AndAKeyPlusThePadClamps()
    {
        using var r = DroneRig();
        r.Frame(KeysDown(Raylib_cs.KeyboardKey.W, Raylib_cs.KeyboardKey.S));
        Assert.Equal(0f, r.Input.Axes[3], 4);
        var both = PadAt(rightY: 0f);
        both.PadAxes[(int)MapGamepadAxis.RightY] = -1f;       // pad up on the right stick = pitch +
        both.Keys.Add((int)Raylib_cs.KeyboardKey.W);
        r.Frame(both);
        Assert.Equal(1f, r.Input.Axes[3], 4);
    }

    /// <summary>⭐ DT4-1 — a rebind holds: the type's rows move to the new key, the old key does nothing.</summary>
    [Fact]
    public void DT4_ARebindOfAnAxisKey_Holds()
    {
        using var r = DroneRig();
        var map = r.Station.Keymap!;
        string hat = EmbodiedKeys.DeviceTypeHat("Drone station");
        var pitch = EmbodiedKeys.DeviceElement(PanelType, DeviceElementKind.Axis, 3);
        Assert.True(map.Unbind(InputScope.Hat, hat, pitch) > 0);
        Assert.True(map.Declare(new KeymapEntry(new KeyBinding(EditorKey.I, KeyModifiers.None), InputScope.Hat, hat, pitch, KeyTrigger.Axis, 1f)));
        Assert.True(map.Declare(new KeymapEntry(new KeyBinding(EditorKey.K, KeyModifiers.None), InputScope.Hat, hat, pitch, KeyTrigger.Axis, -1f)));
        r.Frame(KeysDown(Raylib_cs.KeyboardKey.W));
        Assert.Equal(0f, r.Input.Axes[3], 4);                 // the old key is free
        r.Frame(KeysDown(Raylib_cs.KeyboardKey.I));
        Assert.Equal(1f, r.Input.Axes[3], 4);
        r.Frame(KeysDown(Raylib_cs.KeyboardKey.K));
        Assert.Equal(-1f, r.Input.Axes[3], 4);
    }

    /// <summary>⭐ DT4-3 — Mode 2 (default) is the identity; Mode 1 swaps throttle (1) and pitch (3) for the PAD only; the keys do not swap.</summary>
    [Fact]
    public void DT4_Mode1_SwapsThrottleAndPitch_ForThePadOnly()
    {
        using (var m2 = DroneRig())
        {
            m2.Frame(PadAt(leftY: -1f, rightY: -0.5f));
            Assert.Equal(1f, m2.Input.Axes[1], 4);            // left stick up = throttle
            Assert.Equal((0.5f - KeymapReader.PadDeadzone) / (1f - KeymapReader.PadDeadzone), m2.Input.Axes[3], 4);
        }
        var s = new ControlSettings { StickMode = 1 };
        using var m1 = DroneRig(s);
        m1.Frame(PadAt(leftY: -1f, rightY: -0.5f));
        Assert.Equal((0.5f - KeymapReader.PadDeadzone) / (1f - KeymapReader.PadDeadzone), m1.Input.Axes[1], 4);   // right stick up = throttle
        Assert.Equal(1f, m1.Input.Axes[3], 4);                                                                     // left stick up = pitch
        var keys = KeysDown(Raylib_cs.KeyboardKey.W, Raylib_cs.KeyboardKey.R);
        m1.Frame(keys);
        Assert.Equal(1f, m1.Input.Axes[3], 4);                // W is still pitch
        Assert.Equal(1f, m1.Input.Axes[1], 4);                // R is still climb
        Assert.Equal(1, s.StickMode);
    }

    /// <summary>⭐ DT4-4 — calibration maps the raw ends and centre; the one deadzone applies AFTER it.</summary>
    [Fact]
    public void DT4_Calibration_MapsEndsAndCentre_AndTheDeadzoneComesAfter()
    {
        var s = new ControlSettings();
        s.PadCalibration.RightY = new AxisCalibration { Min = -0.8f, Centre = 0.1f, Max = 0.6f };
        Assert.Equal(-1f, s.Calibrate(EditorKey.PadRightY, -0.8f), 4);
        Assert.Equal(0f, s.Calibrate(EditorKey.PadRightY, 0.1f), 4);
        Assert.Equal(1f, s.Calibrate(EditorKey.PadRightY, 0.6f), 4);
        Assert.Equal(1f, s.Calibrate(EditorKey.PadRightY, 0.9f), 4);       // clamped
        Assert.Equal(-1f, s.Calibrate(EditorKey.PadRightY, -1f), 4);
        Assert.Equal(0.3f, s.Calibrate(EditorKey.PadLeftX, 0.3f), 4);      // an uncalibrated axis: identity

        using var r = DroneRig(s);
        r.Frame(PadAt(rightY: 0.1f));                          // the stick's own centre: dead, not drift
        Assert.Equal(0f, r.Input.Axes[3], 4);
        Assert.False(r.Station.InputKind == "gamepad");
        r.Frame(PadAt(rightY: -0.8f));                         // its raw end = full pitch
        Assert.Equal(1f, r.Input.Axes[3], 4);
        r.Frame(PadAt(rightY: 0.1f - 0.05f));                  // calibrated 0.05/0.9 ≈ 0.06 < deadzone ⇒ still dead
        Assert.Equal(0f, r.Input.Axes[3], 4);
    }

    /// <summary>⭐ DT4-5 — a run flown with the pad reads "gamepad"; with keys "keyboard"; the reset at run start clears it.</summary>
    [Fact]
    public void DT4_TheInputKind_IsGamepadOnceAPadStickMovedTheDevice_KeyboardOtherwise()
    {
        using var keys = DroneRig();
        keys.Frame(KeysDown(Raylib_cs.KeyboardKey.W));
        keys.Frame(PadAt());                                    // a connected, untouched pad is not "flown with the pad"
        Assert.Equal("keyboard", keys.Station.InputKind);

        using var pad = DroneRig();
        pad.Frame(PadAt(leftY: 0.05f));                         // inside the deadzone: nothing
        Assert.Equal("keyboard", pad.Station.InputKind);
        pad.Frame(PadAt(leftY: -1f));
        Assert.Equal("gamepad", pad.Station.InputKind);
        pad.Frame(KeysDown(Raylib_cs.KeyboardKey.W));
        Assert.Equal("gamepad", pad.Station.InputKind);         // sticky for the run
        pad.Station.ResetInputKind();
        Assert.Equal("keyboard", pad.Station.InputKind);
    }

    /// <summary>⭐ R-2084 / DT4 — the drone adapter's steady frame with the pad AND keys, Mode 1, a calibration: 0 B.</summary>
    [Fact]
    public void DT4_TheAdapter_SteadyFrameWithThePad_AllocatesNothing()
    {
        var s = new ControlSettings { StickMode = 1 };
        s.PadCalibration.LeftY = new AxisCalibration { Min = -0.9f, Centre = 0.02f, Max = 0.95f };
        using var r = DroneRig(s);
        var input = PadAt(leftX: 0.4f, leftY: -0.7f, rightX: 0.3f, rightY: 0.6f);
        input.Keys.Add((int)Raylib_cs.KeyboardKey.W);
        r.Frame(input);
        for (int i = 0; i < 50; i++) r.Driver.Panel.Frame(r.W, input, r.Device, r.Station.PanelIo, r.Layer.ViewFrame(), Viewport);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) r.Driver.Panel.Frame(r.W, input, r.Device, r.Station.PanelIo, r.Layer.ViewFrame(), Viewport);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
