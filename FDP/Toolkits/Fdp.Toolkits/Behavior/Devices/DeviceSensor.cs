using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Fdp.Core;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-11081 (handoff <c>HANDOFF_UiIntegration_To_Ui_Device_And_Thermal_Data_For_Gateway.md</c>; DESIGN_Simulated_Devices D-71 — its DATA half, SD-7 / SD-14 "the
    /// device owns … the sensor mode") — the sensor a device's optic shows now: the eye (day), image-intensifier night vision, or thermal — the viewer's sensor of the
    /// ONE visibility rule (<see cref="ViewSensor"/>, D-158). Written ONLY by the device's own logic (<see cref="DeviceSensors.Follow"/>, from its <c>SENSOR</c> press);
    /// present only on a device whose TYPE has sensor modes (<see cref="DeviceDefDto.Sensors"/>) once it has left its first mode — absent reads as the type's first mode (<see cref="DeviceSensors.Of"/>). Unmanaged, recorded, replicated as the
    /// device's other state is. The IG gateway sends it; HROT's own view following it is D-71's view half.
    /// <para>⚠ A component of its own, not a field appended to <see cref="DevicePose"/>: 📐 the device scenarios' goldens hash <c>DevicePose</c>'s bytes (≈ 40 of them),
    /// and a device with no sensor mode must not move them.</para>
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DeviceSensor)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct DeviceSensor
    {
        /// <summary>The optic's sensor now.</summary>
        public ViewSensor Mode;
    }

    /// <summary>⭐⭐ CE-11081 — THE device sensor-mode rule: what modes a device type's optic has (TKB data, <see cref="DeviceDefDto.Sensors"/>, parsed once per type), what a
    /// device shows now, and the step a <c>SENSOR</c> press makes (the modes in order, wrapping). 0 B per steady tick: the parse is cached per thread, a write only on a change.</summary>
    public static class DeviceSensors
    {
        [ThreadStatic] private static Dictionary<DeviceDefDto, ViewSensor[]>? t_modes;

        /// <summary>The modes of a device type, in its order (<c>Eye</c> / <c>Day</c>, <c>NightVision</c>, <c>Thermal</c>; case-insensitive; an unknown name is skipped); empty for
        /// a type with none or only the eye (no mode to switch).</summary>
        public static ViewSensor[] ModesOf(DeviceDefDto? def)
        {
            if (def == null || def.Sensors.Count == 0) return Array.Empty<ViewSensor>();
            var cache = t_modes ??= new Dictionary<DeviceDefDto, ViewSensor[]>(ReferenceEqualityComparer.Instance);
            if (cache.TryGetValue(def, out var modes)) return modes;
            var list = new List<ViewSensor>(def.Sensors.Count);
            foreach (var name in def.Sensors)
            {
                string n = (name ?? "").Trim();
                ViewSensor m;
                if (string.Equals(n, "Day", StringComparison.OrdinalIgnoreCase)) m = ViewSensor.Eye;
                else if (!Enum.TryParse(n, ignoreCase: true, out m) || !Enum.IsDefined(m)) continue;
                if (!list.Contains(m)) list.Add(m);
            }
            modes = list.Count > 1 || (list.Count == 1 && list[0] != ViewSensor.Eye) ? list.ToArray() : Array.Empty<ViewSensor>();
            cache[def] = modes;
            return modes;
        }

        /// <summary>A device type's sensor facts, resolved once: its modes and the index of its <c>SENSOR</c> button (−1: none).</summary>
        private readonly record struct SensorType(ViewSensor[] Modes, int Button);

        [ThreadStatic] private static Dictionary<long, SensorType>? t_byType;
        [ThreadStatic] private static Fdp.Interfaces.ITkbDatabase? t_byTypeOf;

        /// <summary>The name of the button that steps the optic's sensor mode — the same on every device type (⭐ one press, one meaning).</summary>
        public const string ButtonName = "SENSOR";

        private static SensorType TypeOf(EntityRepository w, long type)
        {
            var db = w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
            if (db == null) return new SensorType(Array.Empty<ViewSensor>(), -1);
            if (!ReferenceEquals(db, t_byTypeOf) || t_byType == null) { t_byType = new Dictionary<long, SensorType>(); t_byTypeOf = db; }
            if (t_byType.TryGetValue(type, out var known)) return known;
            var def = db.TryGetByType(type, out var t) ? t.GetDescriptor<DeviceDefDto>() : null;
            known = new SensorType(ModesOf(def), def?.ButtonOf(ButtonName) ?? -1);
            t_byType[type] = known;
            return known;
        }

        /// <summary>The modes of device type <paramref name="type"/> in the world's TKB, resolved once per type (0 B after — the steady tick does no TKB lookup).</summary>
        public static ViewSensor[] ModesOf(EntityRepository w, long type) => TypeOf(w, type).Modes;

        /// <summary>The index of device type <paramref name="type"/>'s <c>SENSOR</c> button (−1: it has none) — its press channel and its HUD chip.</summary>
        public static int ButtonOf(EntityRepository w, long type) => TypeOf(w, type).Button;

        private static long TypeIdOf(EntityRepository w, Entity device)
            => !device.IsNull && w.IsAlive(device) && w.IsComponentTypeRegistered<DeviceInfo>() && w.HasComponent<DeviceInfo>(device) ? w.GetComponentRO<DeviceInfo>(device).DeviceType : long.MinValue;

        /// <summary>The sensor <paramref name="device"/>'s optic shows now: its <see cref="DeviceSensor"/>, else its type's FIRST mode (a fresh device), else the eye.</summary>
        public static ViewSensor Of(EntityRepository w, Entity device)
        {
            if (!device.IsNull && w.IsAlive(device) && w.IsComponentTypeRegistered<DeviceSensor>() && w.HasComponent<DeviceSensor>(device))
                return w.GetComponentRO<DeviceSensor>(device).Mode;
            long type = TypeIdOf(w, device);
            if (type == long.MinValue) return ViewSensor.Eye;
            var modes = ModesOf(w, type);
            return modes.Length > 0 ? modes[0] : ViewSensor.Eye;
        }

        /// <summary>⭐ D-71 (the view half) — true when <paramref name="device"/>'s optic HAS sensor modes, with the one it shows now: a view looking through it shows THAT
        /// (the device decides); false for the plain eye or a device with no modes (the map-wide setting stays). 0 B.</summary>
        public static bool TryViewOf(EntityRepository w, Entity device, out ViewSensor mode)
        {
            mode = ViewSensor.Eye;
            long type = TypeIdOf(w, device);
            if (type == long.MinValue || ModesOf(w, type).Length == 0) return false;
            mode = Of(w, device);
            return true;
        }

        /// <summary>The mode after <paramref name="presses"/> steps from <paramref name="current"/> through <paramref name="modes"/> (wrapping); a mode not in the list starts at the first.</summary>
        public static ViewSensor Step(ReadOnlySpan<ViewSensor> modes, ViewSensor current, int presses)
        {
            if (modes.Length == 0) return ViewSensor.Eye;
            int i = -1;
            for (int k = 0; k < modes.Length; k++) if (modes[k] == current) { i = k; break; }
            if (i < 0) return modes[0];
            if (presses <= 0) return current;
            return modes[(i + presses) % modes.Length];
        }

        /// <summary>
        /// One tick of the device's sensor (its own logic calls it, self only — the parallel rule), with the presses it read this tick (<paramref name="moved"/>, by channel):
        /// a device whose type has sensor modes steps by the presses of its <c>SENSOR</c> button and writes the result on a change. ⭐ A fresh device in its type's FIRST mode
        /// carries no component (absent reads as that mode — <see cref="Of"/>), so a device nobody switches records nothing new (📐 the device scenarios' goldens stay).
        /// A device with no modes is untouched. 0 B.
        /// </summary>
        public static void Follow(EntityRepository w, Entity self, ReadOnlySpan<int> moved)
        {
            if (!w.IsComponentTypeRegistered<DeviceSensor>()) return;
            long type = TypeIdOf(w, self);
            if (type == long.MinValue) return;
            var t = TypeOf(w, type);
            if (t.Modes.Length == 0) return;
            int presses = t.Button >= 0 && t.Button < moved.Length ? moved[t.Button] : 0;
            bool has = w.HasComponent<DeviceSensor>(self);
            var now = has ? w.GetComponentRO<DeviceSensor>(self).Mode : t.Modes[0];
            var next = Step(t.Modes, now, presses);
            if (!has) { if (next != t.Modes[0]) w.AddComponent(self, new DeviceSensor { Mode = next }); }
            else if (next != now) w.SetComponent(self, new DeviceSensor { Mode = next });
        }

        /// <summary>⭐ The SENSOR chip's look on every device HUD (mockup <c>devices-hud-sensor.svg</c> ①): LIT while the optic is not in DAY, pressable otherwise —
        /// ONE rule, so no HUD lights it differently.</summary>
        public static Fdp.Toolkit.Diagnostics.Gizmos.PanelButtonState ChipState(EntityRepository w, Entity device)
            => Of(w, device) != ViewSensor.Eye ? Fdp.Toolkit.Diagnostics.Gizmos.PanelButtonState.Lit : Fdp.Toolkit.Diagnostics.Gizmos.PanelButtonState.Normal;
    }
}
