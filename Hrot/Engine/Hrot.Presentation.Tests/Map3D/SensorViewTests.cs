using System.Text.Json;
using Fdp.Toolkit.Input;
using Fdp.Toolkit.Vis2D;
using Fdp.Toolkit.Vis2D.Abstractions;
using Fdp.Toolkit.Vis2D.Components;
using Fdp.Toolkit.Vis3D;
using Hrot.Common.Diagnostics.Gizmos;
using Hrot.UI.Common.Map3D;
using NodeEditor.Primitives;
using Xunit;

namespace Hrot.Presentation.Tests.Map3D;

/// <summary>
/// ⭐ <c>CE-1989</c> (📄 docs/designs/sensor-view/DESIGN_Sensor_View.md §10, §11 KEY) — the map's sensor-view key, headless: F4 is a keymap row (Global, qualifier
/// <c>map-view</c>) the sensor view reads; three presses return to normal (night vision → thermal once it is offered); the View ▸ Sensor View items show the
/// key as their shortcut, and the menu JSON parses.
/// </summary>
public sealed class SensorViewTests
{
    private static (SensorView View, ManualChordInput Keys) Make()
    {
        var keys = new ManualChordInput();
        var view = new SensorView(new MapViewSwitch(new MapCanvas(input: null), new MapCamera()), bus: null, keys, new Keymap());
        return (view, keys);
    }

    /// <summary>⭐ KEY — F4 cycles normal → night vision → normal while thermal is not offered (CE-1985), one step per press, nothing without one.
    /// 🔴 Red-proof: the <c>Pressed(SensorViewKeys.Next)</c> line removed from <c>SensorView.Update</c> ⇒ the mode stays None.</summary>
    [Fact]
    public void CE1989_F4_CyclesTheView_AndAFrameWithoutAPressDoesNothing()
    {
        var (view, keys) = Make();
        view.Update(0.016f);
        Assert.Equal(SceneSensor.None, view.Mode);
        keys.Press(EditorKey.F4); view.Update(0.016f); keys.NextFrame();
        Assert.Equal(SceneSensor.NightVision, view.Mode);
        view.Update(0.016f);
        Assert.Equal(SceneSensor.NightVision, view.Mode);   // held, not pressed again
        keys.Release(EditorKey.F4);
        keys.Press(EditorKey.F4); view.Update(0.016f); keys.NextFrame();
        Assert.Equal(SensorView.ThermalOffered ? SceneSensor.Thermal : SceneSensor.None, view.Mode);
        Assert.Equal("F4", view.CycleKey);
    }

    /// <summary>⭐ KEY — the View ▸ Sensor View submenu: its three mode items carry the key as a shortcut, the current mode checked; the whole View menu
    /// still parses as the menu adapter's DTO array.</summary>
    [Fact]
    public void CE1989_TheSensorViewMenu_ShowsTheKey_AndParses()
    {
        var (view, _) = Make();
        view.SetMode(SceneSensor.NightVision);
        string json = SensorViewMenu.Json(view.MenuState, view.CycleKey);
        Assert.Contains("\"shortcut\":\"F4\"", json);
        using var doc = JsonDocument.Parse("[" + json + "]");
        var items = doc.RootElement[0].GetProperty("children");
        Assert.True(items[1].GetProperty("checked").GetBoolean());              // Night Vision checked
        Assert.Equal("F4", items[1].GetProperty("shortcut").GetString());
        var full = LayerControlGizmo.MainMenuJsonFor(false, false);
        Assert.EndsWith("}]}]", full);   // the splice point the per-frame menu relies on
    }

    /// <summary>
    /// ⭐⭐ CE-11082 (DESIGN_Sensor_View §5; handoff HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md) — ONE rule per thermal fact, out of the raylib layer:
    /// ① the view's air °C is <see cref="Fdp.Toolkit.Perception.Signatures.ThermalScene.AirC"/> — the air at the GROUND, not at the sample's height (a sample taken 300 m up
    /// whose own air is 2 K colder reads the ground's), the same rule the AI's background reads; ② the shader's plain-ground code (250) is classed by THE surface rule — the
    /// data file's <c>ground</c> (soil-dry), as the AI's bare ground is (⛔ it was a hard-coded Grass), the forest and water codes too.
    /// 🔴 Red-proof: <c>ApplyThermal</c> taking <c>TemperatureC</c> ⇒ 12 ⇒ red; code 250 back to Grass ⇒ red.
    /// </summary>
    [Fact]
    public void CE11082_TheViewReadsTheOneAirRule_AndClassesTheGroundByTheOneSurfaceTable()
    {
        var (view, _) = Make();
        Assert.Null(view.SetMode(SceneSensor.Thermal));
        var sample = new Fdp.Toolkit.Weather.WeatherSample
        {
            Utc = new System.DateTime(2026, 6, 21, 12, 0, 0, System.DateTimeKind.Utc), GroundTemperatureC = 14f, TemperatureC = 12f, CloudOctas = 4f, SunElevationDeg = 60f,
        };
        view.Apply(sample, true, SceneAtmosphere.Default, 50.0, 14.4);
        Assert.Equal(Fdp.Toolkit.Perception.Signatures.ThermalScene.AirC(in sample), view.AirC);
        Assert.Equal(14f, view.AirC);

        var materials = Fdp.Toolkit.Terrain.TerrainMaterialLibrary.Shared;
        var codes = new int[32];
        TerrainLayer3D.ThermalClassTable(codes, materials);
        Assert.Equal((int)Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "ground"), codes[250 - 224]);
        Assert.Equal((int)Fdp.Toolkit.Perception.Signatures.ThermalClassId.SoilDry, codes[250 - 224]);   // the data file: bare ground = soil-dry
        Assert.Equal((int)Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "forest"), codes[249 - 224]);
        Assert.Equal((int)Fdp.Toolkit.Perception.Signatures.ThermalScene.SurfaceClass(materials, "water"), codes[255 - 224]);
    }

    /// <summary>
    /// ⭐⭐ D-71 (the view half; user `2026-11-30`) — while the view looks through a device with sensor modes (<see cref="SensorView.Source"/>), the DEVICE's mode is the
    /// view's mode; the user's own setting (F4, the menu) is kept and returns when the view stops looking through it — a user change made meanwhile is the one that
    /// returns. 🔴 Red-proof: <c>Update</c> not reading <c>Source</c> ⇒ the mode stays the user's ⇒ red.
    /// </summary>
    [Fact]
    public void D71_TheViewFollowsTheDevicesSensor_AndReturnsToTheUsersSetting()
    {
        var (view, _) = Make();
        Fdp.Toolkit.Behavior.Devices.ViewSensor? device = null;
        view.Source = () => device;
        view.SetMode(SceneSensor.NightVision);                       // the user's own setting
        view.Update(0f);
        Assert.Equal(SceneSensor.NightVision, view.Mode);
        Assert.False(view.FollowsDevice);

        device = Fdp.Toolkit.Behavior.Devices.ViewSensor.Thermal;    // looking through a device in THERMAL
        view.Update(0f);
        Assert.Equal(SceneSensor.Thermal, view.Mode);
        Assert.True(view.FollowsDevice);
        device = Fdp.Toolkit.Behavior.Devices.ViewSensor.Eye;        // its SENSOR pressed back to DAY: the device decides — a plain view
        view.Update(0f);
        Assert.Equal(SceneSensor.None, view.Mode);
        Assert.Equal(SceneSensor.NightVision, view.UserMode);

        view.Act(Hrot.Common.Constants.GlobalActionIds.SensorViewOff);  // the user turns the map's sensor off meanwhile
        device = null;                                               // and looks away
        view.Update(0f);
        Assert.Equal(SceneSensor.None, view.Mode);
        Assert.False(view.FollowsDevice);
    }
}
