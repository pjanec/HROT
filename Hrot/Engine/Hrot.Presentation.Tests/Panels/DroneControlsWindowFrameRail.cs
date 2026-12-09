using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Hrot.Editor.UiFrameRail;
using Hrot.Presentation.Tests.Map3D;
using Hrot.Presentation.Windows;
using Hrot.UI.Common.Controls;
using ImGuiNET;
using Xunit;

namespace Hrot.Presentation.Tests.Panels;

/// <summary>
/// ⭐ CE-2514 (DT-4, DT4-7; drone design §9.8, mockup <c>drone-training.svg</c> panel D4) — the "Drone controls" window on a REAL frame (Xvfb). Layout is MEASURED, not eyeballed (R-4138): labels at one x, the
/// controls (input, the two mode buttons, the stick boxes) at the mockup's x with a fixed pitch, two 150 × 150 stick boxes 230 px apart, the switches in one column at a 22 px pitch, the calibrate
/// button under them, the key grid in two columns on a 24 px pitch, the level-cap notice at the label x; a pad pushed to its corner moves the live value text; Done saves (through the injected save), Mode 1 saves
/// and re-names the axes. The frame goes to <c>HROT_RAIL_SHOTS</c> as <c>drone-controls-d4.png</c>, never committed.
/// 🔴 Red-proof (compiles): the right stick's x drawn at <c>LeftStickX</c> ⇒ the sticks overlap ⇒ red.
/// </summary>
[Collection(Map3DFrameRail.Serial)]
public sealed class DroneControlsWindowFrameRail
{
    [SkippableFact]
    public void D4_LayoutIsTheMockups_TheSticksAreLive_ModeAndCalibrationSave()
    {
        Skip.IfNot(UiFrameHarness.IsAvailable(), UiFrameHarness.UnavailableReason);
        var input = new PossessionStationTests.Input { PadConnected = true };
        var settings = new ControlSettings();
        int saves = 0;
        var window = new DroneControlsWindow(settings, () => input, _ => saves++);
        string shots = AirCombatLooksRail.ShotsDir();
        using var frame = UiFrameHarness.Begin(760, 560);
        void Draw(int n = 1)
        {
            for (int i = 0; i < n; i++)
                frame.Step(() =>
                {
                    ImGui.SetNextWindowPos(new Vector2(10f, 10f)); ImGui.SetNextWindowSize(new Vector2(740f, 540f));
                    ImGui.Begin("Drone controls##rail", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
                    window.DrawInto();
                    ImGui.End();
                });
        }
        (Vector2 Min, Vector2 Max) R(string name) { var it = window.Items.Single(i => i.Name == name); return (it.Min, it.Max); }

        Draw(4);
        Assert.Equal("throttle", window.AxisNames().Left.Up);                       // Mode 2 by default

        // labels: one x; the controls: one x (the mode-1 button, the input text), the second mode button one pitch right
        float lx = R("label:Input").Min.X;
        Assert.Equal(lx, R("label:Stick mode").Min.X, 0.01f);
        Assert.Equal(lx, R("keys-title").Min.X, 0.01f);
        Assert.Equal(lx, R("cap-notice").Min.X, 0.01f);
        Assert.Equal(lx + DroneControlsWindow.ControlX - DroneControlsWindow.LabelX, R("input").Min.X, 0.01f);
        Assert.Equal(R("input").Min.X, R("mode-1").Min.X, 0.01f);
        Assert.Equal(180f, R("mode-1").Max.X - R("mode-1").Min.X, 0.01f);
        Assert.Equal(R("mode-1").Min.X + 190f, R("mode-2").Min.X, 0.01f);
        Assert.Equal(R("mode-1").Min.Y, R("mode-2").Min.Y, 0.01f);
        Assert.True(R("mode-1").Min.Y > R("input").Min.Y);                        // the rows go down: input, then the mode
        // the sticks: two 150 × 150 boxes on one y, 230 px apart, the left at the mockup's offset
        var (ls0, ls1) = R("stick-left"); var (rs0, rs1) = R("stick-right");
        Assert.Equal(new Vector2(DroneControlsWindow.StickBox), ls1 - ls0);
        Assert.Equal(new Vector2(DroneControlsWindow.StickBox), rs1 - rs0);
        Assert.Equal(ls0.Y, rs0.Y, 0.01f);
        Assert.Equal(DroneControlsWindow.RightStickX - DroneControlsWindow.LeftStickX, rs0.X - ls0.X, 0.01f);
        Assert.Equal(lx - DroneControlsWindow.LabelX + DroneControlsWindow.LeftStickX, ls0.X, 0.01f);
        Assert.True(ls0.Y > R("mode-1").Max.Y);
        Assert.Equal(ls0.X, R("stick-left-title").Min.X, 0.01f);
        Assert.Equal(ls0.X, R("stick-left-values").Min.X, 0.01f);
        Assert.Equal(rs0.X, R("stick-right-values").Min.X, 0.01f);
        // the switches: one title x, the pad names in one column and the functions in another, a 22 px pitch, beginning at the sticks' top
        float sx = R("switches-title").Min.X;
        Assert.Equal(lx - DroneControlsWindow.LabelX + DroneControlsWindow.SwitchesX, sx, 0.01f);
        Assert.True(sx > rs1.X);                                                   // the column is right of the sticks
        for (int i = 0; i < DroneControlsWindow.Switches.Length; i++)
        {
            Assert.Equal(sx, R("switch-pad-" + i).Min.X, 0.01f);
            Assert.Equal(sx + 36f, R("switch-fn-" + i).Min.X, 0.01f);
            if (i > 0) Assert.Equal(22f, R("switch-pad-" + i).Min.Y - R("switch-pad-" + (i - 1)).Min.Y, 0.01f);
        }
        Assert.Equal(sx, R("calibrate").Min.X, 0.01f);
        Assert.Equal(140f, R("calibrate").Max.X - R("calibrate").Min.X, 0.01f);
        Assert.True(R("calibrate").Min.Y > R("switch-pad-5").Max.Y);
        // the keyboard map: two columns on a 24 px pitch, the function 90 px right of its keys, under the sticks' captions
        var keyCount = DroneControlsWindow.KeyMap.Length;
        for (int i = 0; i < keyCount; i++)
        {
            float colX = lx + 10f + (i % 2) * 320f;
            Assert.Equal(colX, R("key-" + i).Min.X, 0.01f);
            Assert.Equal(colX + 90f, R("key-fn-" + i).Min.X, 0.01f);
            if (i >= 2) Assert.Equal(24f, R("key-" + i).Min.Y - R("key-" + (i - 2)).Min.Y, 0.01f);
        }
        Assert.True(R("keys-title").Min.Y > R("stick-left-values").Max.Y);
        Assert.True(R("cap-notice").Min.Y > R("key-" + (keyCount - 1)).Max.Y);
        Assert.Contains("level 2", DroneControlsWindow.CapNotice);
        Assert.Contains("assisted", DroneControlsWindow.CapNotice);
        Assert.Equal("W / S", DroneControlsWindow.KeyMap[0].Keys);                    // the keys the station has by default
        frame.Screenshot(Path.Combine(shots, "drone-controls-d4.png"));

        // the sticks are live: the left stick pushed up and right, as the station receives them (the deadzone, the calibration)
        input.PadAxes[(int)Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftY] = -1f;
        input.PadAxes[(int)Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftX] = 0.5f;
        Draw(2);
        var (l, r) = window.Sticks();
        Assert.Equal(1f, l.Y, 4); Assert.Equal((0.5f - Fdp.Toolkit.Input.KeymapReader.PadDeadzone) / (1f - Fdp.Toolkit.Input.KeymapReader.PadDeadzone), l.X, 4); Assert.Equal(Vector2.Zero, r);
        Assert.Equal("connected · not calibrated", window.InputState);

        // Mode 1 saves, and re-names the axes: left = yaw / pitch, right = roll / throttle
        int before = saves;
        window.SetStickMode(1);
        Draw(2);
        Assert.Equal(before + 1, saves);
        Assert.Equal(1, settings.StickMode);
        Assert.Equal(("yaw", "pitch"), window.AxisNames().Left);
        Assert.Equal(("roll", "throttle"), window.AxisNames().Right);
        window.SetStickMode(2);

        // Calibrate: the capture reads the pad's travel and Done saves it
        window.Capture.Begin();
        Draw(1);
        foreach (var (a, b) in new[] { (-0.8f, 0.7f), (0.9f, -0.9f) })
        {
            foreach (var axis in new[] { Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftY, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightY })
                input.PadAxes[(int)axis] = a;
            Draw(1);
            foreach (var axis in new[] { Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftY, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightY })
                input.PadAxes[(int)axis] = b;
            Draw(1);
        }
        foreach (var axis in new[] { Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.LeftY, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightX, Fdp.Toolkit.Vis2D.Abstractions.MapGamepadAxis.RightY })
            input.PadAxes[(int)axis] = 0.05f;
        Draw(1);
        before = saves;
        int taken = window.Capture.Finish(settings);
        Assert.Equal(4, taken);
        Assert.False(settings.PadCalibration.LeftX.IsIdentity);
        Assert.Equal(-0.9f, settings.PadCalibration.LeftX.Min, 4);
        Assert.Equal(0.9f, settings.PadCalibration.LeftX.Max, 4);
        Assert.Equal(0.05f, settings.PadCalibration.LeftX.Centre, 4);
        Assert.True(window.IsCalibrated);
    }
}
