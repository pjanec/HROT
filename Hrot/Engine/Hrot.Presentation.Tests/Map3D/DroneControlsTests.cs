using System;
using System.Globalization;
using System.IO;
using Fdp.Toolkit.Vis2D.Abstractions;
using Hrot.UI.Common.Map3D;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ CE-2514 (DT-4, drone design §5, §8 D4, Q-4) — the pure rules of the drone station's controls: the calibration of an axis (centre, ends, reversal, deadzone), the stick mode, the calibration CAPTURE,
/// the settings file (per station, a bad file never stops it), the input in use and the keyboard cap, every number invariant under cs-CZ, 0 B per read.
/// 🔴 Red-proof (compiles): <c>Allows</c> with <c>level &lt;= 2</c> ⇒ the cap row; <c>Apply</c> ignoring the centre ⇒ the off-centre row.
/// </summary>
public sealed class DroneControlsTests
{
    private sealed class Pad : IInputProvider
    {
        public System.Numerics.Vector2 MousePosition => default; public System.Numerics.Vector2 MouseDelta => default; public float MouseWheelMove => 0f;
        public bool IsMouseButtonPressed(MapMouseButton b) => false; public bool IsMouseButtonDown(MapMouseButton b) => false; public bool IsMouseButtonReleased(MapMouseButton b) => false;
        public bool IsKeyPressed(MapKeyboardKey k) => false; public bool IsKeyDown(MapKeyboardKey k) => false; public bool IsKeyReleased(MapKeyboardKey k) => false;
        public int GetKeyPressed() => 0; public bool IsMouseCaptured => false; public bool IsKeyboardCaptured => false;
        public bool Connected = true; public string Name = ""; public float[] Raw = new float[4];
        public bool GamepadAvailable => Connected; public int GamepadAxisCount => Connected ? Raw.Length : 0; public string GamepadName => Name;
        public float GamepadAxisRaw(int index) => Connected && index >= 0 && index < Raw.Length ? Raw[index] : 0f;
    }

    [Fact]
    public void AnAxis_IsCentredScaledByItsOwnEnds_ReversedAndDeadzoned()
    {
        var a = new DroneAxisCalibration { Centre = 0.2f, Min = -0.6f, Max = 0.9f, Deadzone = 0.1f };
        Assert.Equal(0f, a.Apply(0.2f)); Assert.Equal(0f, a.Apply(0.2f + 0.07f * 0.7f));          // inside the deadzone
        Assert.Equal(1f, a.Apply(0.9f), 4); Assert.Equal(-1f, a.Apply(-0.6f), 4);                 // each end of ITS range is full deflection
        Assert.Equal(1f, a.Apply(2f), 4);                                                         // past the end clamps
        Assert.Equal(-1f, (a with { Invert = true }).Apply(0.9f), 4);
        Assert.Equal(0f, (a with { Min = 0.2f }).Apply(0f));                                      // a degenerate range never divides by zero
        Assert.Equal(0.5f, (new DroneAxisCalibration { Deadzone = 0f }).Apply(0.5f), 4);          // the default centre and ends are the raw value
    }

    [Fact]
    public void TheStickMode_Mode2IsTheDefault_Mode1SwapsThrottleAndPitch()
    {
        Span<float> flight = stackalloc float[4];
        ReadOnlySpan<float> pos = stackalloc float[] { 0.1f, 0.2f, 0.3f, 0.4f };   // left X, left up, right X, right up
        DroneControls.Map(DroneStickMode.Mode2, pos, flight);
        Assert.Equal(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, flight.ToArray());   // yaw, throttle, roll, pitch
        DroneControls.Map(DroneStickMode.Mode1, pos, flight);
        Assert.Equal(new[] { 0.1f, 0.4f, 0.3f, 0.2f }, flight.ToArray());
        Assert.Equal(DroneStickMode.Mode2, DroneControlSettings.Default.Mode);
    }

    [Fact]
    public void TheCalibrationCapture_TakesTheCentre_TheSweptEnds_AndKeepsAnEndNotReached()
    {
        var pad = new Pad { Raw = new[] { 0.05f, -0.02f, 0f, 0.1f } };
        var cal = new DroneCalibration();
        cal.Begin(DroneControlSettings.Default, pad);
        pad.Raw[0] = -0.9f; cal.Sample(pad); pad.Raw[0] = 0.95f; cal.Sample(pad);   // axis 0 swept both ways
        pad.Raw[1] = 0.8f; cal.Sample(pad);                                         // axis 1: only the high end
        Assert.Equal(8 - 3, cal.NotSwept);
        var done = cal.Finish(DroneControlSettings.Default, "2026-12-08T10:00:00Z");
        Assert.Equal(0.05f, done.Axes[0].Centre); Assert.Equal(-0.9f, done.Axes[0].Min); Assert.Equal(0.95f, done.Axes[0].Max);
        Assert.Equal(0.8f, done.Axes[1].Max); Assert.Equal(-1f, done.Axes[1].Min);                   // the low end was never pushed: kept
        Assert.Equal("2026-12-08T10:00:00Z", done.CalibratedUtc);
        Assert.True(done.Axes[1].Invert);                                                            // the page's own settings survive
        Assert.False(cal.Active);
    }

    [Fact]
    public void TheSettings_RoundTripInTheUserFile_AndABadFileGivesTheDefaults()
    {
        string path = Path.Combine(Path.GetTempPath(), "hrot-dc-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var s = DroneControlSettings.Default with { Mode = DroneStickMode.Mode1, Choice = DroneInputChoice.Joystick, CalibratedUtc = "2026-12-08T10:00:00Z" };
            var axes = s.Axes; axes[2] = axes[2] with { Centre = 0.125f, Deadzone = 0.05f };
            Assert.True(s.Save(path));
            var back = DroneControlSettings.Load(path);
            Assert.Equal(DroneStickMode.Mode1, back.Mode); Assert.Equal(DroneInputChoice.Joystick, back.Choice);
            Assert.Equal(0.125f, back.Axes[2].Centre); Assert.Equal("2026-12-08T10:00:00Z", back.CalibratedUtc);
            File.WriteAllText(path, "{ not json");
            Assert.Equal(DroneStickMode.Mode2, DroneControlSettings.Load(path).Mode);
            File.WriteAllText(path, "{\"Axes\":[]}");
            Assert.Equal(4, DroneControlSettings.Load(path).Axes.Length);
            var missing = DroneControlSettings.Load(Path.Combine(Path.GetTempPath(), "does-not-exist-" + Guid.NewGuid().ToString("N")));
            Assert.Equal(DroneStickMode.Mode2, missing.Mode); Assert.Equal(4, missing.Axes.Length); Assert.NotSame(missing.Axes, DroneControlSettings.Default.Axes);   // a missing file: the defaults, never a shared array
        }
        finally { try { File.Delete(path); } catch (IOException) { } }
    }

    [Fact]
    public void TheInputInUse_IsTheBestAttached_AndTheKeyboardIsCappedOnTheManualMode()
    {
        var auto = DroneControlSettings.Default;
        Assert.Equal(DroneInputKind.Keyboard, DroneControls.Effective(auto, null));
        Assert.Equal(DroneInputKind.Keyboard, DroneControls.Effective(auto, new Pad { Connected = false }));
        Assert.Equal(DroneInputKind.Gamepad, DroneControls.Effective(auto, new Pad { Name = "Xbox Wireless Controller", Raw = new float[6] }));
        Assert.Equal(DroneInputKind.Joystick, DroneControls.Effective(auto, new Pad { Name = "FrSky Taranis Joystick" }));
        Assert.Equal(DroneInputKind.Joystick, DroneControls.Effective(auto, new Pad { Name = "Generic", Raw = new float[8] }));
        Assert.Equal(DroneInputKind.Keyboard, DroneControls.Effective(auto with { Choice = DroneInputChoice.Keyboard }, new Pad { Raw = new float[8] }));   // chosen: keyboard even with a pad
        Assert.Equal(DroneInputKind.Keyboard, DroneControls.Effective(auto with { Choice = DroneInputChoice.Joystick }, null));                            // chosen but missing: the keyboard is always there
        Assert.True(DroneControls.Allows(DroneInputKind.Keyboard, manual: false));   // an assisted step — whatever its level — is open to the keyboard (Q-4)
        Assert.False(DroneControls.Allows(DroneInputKind.Keyboard, manual: true));   // a manual-mode step needs sticks
        Assert.True(DroneControls.Allows(DroneInputKind.Joystick, manual: true)); Assert.True(DroneControls.Allows(DroneInputKind.Gamepad, manual: true));
        Assert.True(DroneControls.IsManualHeader("{\"header\":{\"training\":{\"area\":\"drone\",\"level\":2,\"mode\":\"manual\"}}}"u8));
        Assert.False(DroneControls.IsManualHeader("{\"header\":{\"training\":{\"area\":\"drone\",\"level\":2}}}"u8));   // no marker: assisted, at level 2 too
        Assert.False(DroneControls.IsManualHeader("{\"header\":{\"training\":{\"mode\":\"assisted\"}}}"u8)); Assert.False(DroneControls.IsManualHeader("{ not json"u8));
        Assert.Equal(DroneInputKind.Joystick, DroneControls.Parse("Joystick")); Assert.Null(DroneControls.Parse("mouse")); Assert.Equal("keyboard", DroneControls.Word(DroneInputKind.Keyboard));
    }

    [Fact]
    public void TheNumbers_AreLanguageNeutral_AndASteadyReadAllocatesNothing()
    {
        var keep = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("cs-CZ");
            Assert.Equal("+0.25", DroneControls.Signed(0.25f)); Assert.Equal("-0.50", DroneControls.Signed(-0.5f));
            Assert.Contains("0.15", DroneControlSettings.Default.ToJson());   // a decimal point in the file whatever the culture
        }
        finally { CultureInfo.CurrentCulture = keep; }
        var pad = new Pad { Name = "x", Raw = new[] { 0.3f, -0.4f, 0.5f, -0.6f } };
        var s = DroneControlSettings.Default;
        Span<float> flight = stackalloc float[4];
        for (int i = 0; i < 2000; i++) { DroneControls.Sticks(s, pad, flight); DroneControls.Effective(s, pad); }
        long a = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) { DroneControls.Sticks(s, pad, flight); DroneControls.Effective(s, pad); }
        Assert.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - a);
    }
}
