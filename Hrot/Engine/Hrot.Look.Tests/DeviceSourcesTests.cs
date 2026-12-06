using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;
using Hrot.Look;
using Hrot.Look.Devices;
using Xunit;

namespace Hrot.Look.Tests;

/// <summary>
/// ⭐ CE-11080 (handoff <c>HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md</c>) — the view source's label, glyph and colour are answered OUTSIDE the
/// raylib layer: the shared look library the IG gateway can reach. The 3-D station's <c>SourceLook</c> maps this rule (its rails, <c>PossessionStationTests.DeviceView</c>,
/// pin that its <c>VIEW ▸</c> strip is unchanged). 🔴 Red-proof: the binoculars' row answering the rangefinder's label ⇒ red.
/// </summary>
public sealed class DeviceSourcesTests
{
    private static Entity Device(EntityRepository w, string behaviour)
    {
        var e = w.CreateEntity();
        w.AddComponent(e, new DeviceInfo { Behavior = new FixedString64(behaviour) });
        return e;
    }

    [Fact]
    public void CE11080_TheSourceLook_IsAnsweredWithoutTheRaylibLayer()
    {
        using var w = new EntityRepository();
        w.RegisterComponent<DeviceInfo>();
        Assert.Equal(new SourceLook("PLAIN EYE", "eye", SourceGlyph.Eye, DeviceSources.EyeBlue), DeviceSources.Of(w, Entity.Null));
        Assert.Equal(new SourceLook("BINOCULARS", "binoculars", SourceGlyph.Binoculars, DeviceSources.DeviceTeal),
                     DeviceSources.Of(w, Device(w, Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars)));
        Assert.Equal(new SourceLook("LASER RANGEFINDER", "rangefinder", SourceGlyph.Crosshairs, DeviceSources.DeviceRed),
                     DeviceSources.Of(w, Device(w, Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRangefinder)));
        Assert.Equal("DRONE STATION", DeviceSources.Of(w, Device(w, Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation)).Label);
        Assert.Equal("LASER DESIGNATOR", DeviceSources.Of(w, Device(w, Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDesignator)).Label);
        Assert.Equal(new SourceLook("DEVICE", "device", SourceGlyph.Crosshairs, DeviceSources.DeviceGrey), DeviceSources.Of(w, Device(w, "Something.Else")));
    }
}
