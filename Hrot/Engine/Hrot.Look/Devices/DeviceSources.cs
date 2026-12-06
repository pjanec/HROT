using Fdp.Core;
using Fdp.Toolkit.Behavior.Devices;

namespace Hrot.Look.Devices;

/// <summary>⭐ CE-11080 — the icon a view source shows (each renderer maps it to its own glyph: the 3-D station's FontAwesome <c>HudText</c>, the IG's own).</summary>
public enum SourceGlyph : byte { Eye = 0, Binoculars = 1, Crosshairs = 2, Video = 3, Rocket = 4 }

/// <summary>⭐ CE-11080 — what a view source is called (the <c>VIEW ▸</c> label, the cycle strip's short name), its glyph and its colour.</summary>
public readonly record struct SourceLook(string Label, string Short, SourceGlyph Glyph, Rgba Colour);

/// <summary>
/// ⭐⭐ CE-11080 (handoff <c>HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md</c>; DESIGN_Simulated_Devices §3.6 S1d-3) — THE ONE rule for what a view
/// SOURCE is called and how it is marked: the plain eye, or a device by its behaviour (the binoculars teal, the laser devices red, the drone station's camera blue; the
/// fire-control unit as MISSILE while it shows the round's chase view, RWS CONSOLE for a control unit, 9S415 for the Malyutka box, else ATGM SIGHT). Moved out of the
/// 3-D station (<c>PossessionStation.SourceLook</c>, which now maps this to its glyphs and colours) so a node without the raylib layer — the IG gateway — sends the SAME
/// label. ⛔ No renderer type here (the <c>LookHasNoPresentationTests</c> rail). 0 B: every string is a literal.
/// </summary>
public static class DeviceSources
{
    /// <summary>The mockup kit's colours (C.BLUE, C.TEAL, C.RED) and the unnamed device's grey.</summary>
    public static readonly Rgba EyeBlue = new((byte)90, (byte)169, (byte)255, (byte)255), DeviceTeal = new((byte)62, (byte)198, (byte)176, (byte)255),
                                DeviceRed = new((byte)230, (byte)85, (byte)85, (byte)255), DeviceGrey = new((byte)160, (byte)160, (byte)170, (byte)255);

    private static readonly FixedString64 BinocularsName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceBinoculars);
    private static readonly FixedString64 RangefinderName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceRangefinder);
    private static readonly FixedString64 DroneStationName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDroneStation);
    private static readonly FixedString64 DesignatorName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceDesignator);
    private static readonly FixedString64 FireControlUnitName = new(Hrot.Map.Definitions.Behavior.BehaviorNames.DeviceFireControlUnit);

    /// <summary>The look of <paramref name="device"/> as a view source (<see cref="Entity.Null"/> = the plain eye). ⚠ Keyed on the device's behaviour until its TKB
    /// type names it (D-26 — <c>DeviceDefDto</c>), like its channels.</summary>
    public static SourceLook Of(EntityRepository w, Entity device)
    {
        if (device.IsNull) return new("PLAIN EYE", "eye", SourceGlyph.Eye, EyeBlue);
        var behaviour = w.IsComponentTypeRegistered<DeviceInfo>() && w.HasComponent<DeviceInfo>(device) ? w.GetComponentRO<DeviceInfo>(device).Behavior : default;
        if (behaviour.Equals(BinocularsName)) return new("BINOCULARS", "binoculars", SourceGlyph.Binoculars, DeviceTeal);
        if (behaviour.Equals(RangefinderName)) return new("LASER RANGEFINDER", "rangefinder", SourceGlyph.Crosshairs, DeviceRed);
        if (behaviour.Equals(DroneStationName)) return new("DRONE STATION", "drone station", SourceGlyph.Video, EyeBlue);   // ⭐ SD-S2d (mockup devices-hud-drone.svg) — the camera, blue
        if (behaviour.Equals(DesignatorName)) return new("LASER DESIGNATOR", "designator", SourceGlyph.Crosshairs, DeviceRed);   // ⭐ SD-S5c — a laser device, red as the rangefinder
        if (behaviour.Equals(FireControlUnitName))
        {
            if (DeviceViews.TryTarget(w, device, out _, out var vmode, out _) && vmode == DeviceViewMode.Chase)
                return new("MISSILE", "missile", SourceGlyph.Rocket, DeviceRed);   // SD-S4b (mockup panel 10): VIEW -> MISSILE
            if (DeviceTypes.Of(w, device)?.ControlUnit == true)
                return new("RWS CONSOLE", "console", SourceGlyph.Crosshairs, EyeBlue);
            if (w.GetComponentRO<DeviceInfo>(device).DeviceType == Hrot.Map.Common.TkbEntityTypes.Device_MalyutkaBox)
                return new("9S415", "9s415", SourceGlyph.Crosshairs, DeviceRed);   // SD-S4b (mockup panel 11)
            return new("ATGM SIGHT", "sight", SourceGlyph.Crosshairs, DeviceRed);
        }
        return new("DEVICE", "device", SourceGlyph.Crosshairs, DeviceGrey);
    }
}
