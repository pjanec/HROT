using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ CE-4735 (training stations §16 E-42 — "binoculars (slice 1) gets one with what it already reads from the TKB") — the BINOCULARS' params: the
    /// magnification it starts at (<c>zoom</c>: one of its steps, 5 · 7 · 10; 0 / absent = the type's default step). Its validator refuses any other value,
    /// naming the allowed ones (`tr-device-params-range`); an unknown key is refused by the strict read (`tr-device-params-typo`).
    /// </summary>
    [ParamsDto]
    public struct BinocularsParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.DeviceBinoculars;

        /// <summary>The starting magnification (×); 0 = the default step.</summary>
        public float Zoom;

        /// <summary>⭐ user `2026-11-30` — the sensor modes THESE binoculars have (<c>sensors</c>: <c>Day</c> · <c>DayNightVision</c> · <c>DayThermal</c> ·
        /// <c>DayNightVisionThermal</c>); absent / <c>FromType</c> = the type's (DAY ⇄ THERMAL). The SENSOR button steps them; <c>Day</c> takes the switch away.</summary>
        public Fdp.Toolkit.Behavior.Devices.SensorSet Sensors;
    }
}
