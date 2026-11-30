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
    /// ONE visibility rule (<see cref="LaserSensor"/>, D-158). Written ONLY by the device's own logic (<see cref="DeviceSensors.Follow"/>, from its <c>SENSOR</c> press);
    /// present only on a device whose TYPE has more than the eye (<see cref="DeviceDefDto.Sensors"/>) — absent reads as the eye. Unmanaged, recorded, replicated as the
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
        public LaserSensor Mode;
    }

    /// <summary>⭐⭐ CE-11081 — THE device sensor-mode rule: what modes a device type's optic has (TKB data, <see cref="DeviceDefDto.Sensors"/>, parsed once per type), what a
    /// device shows now, and the step a <c>SENSOR</c> press makes (the modes in order, wrapping). 0 B per steady tick: the parse is cached per thread, a write only on a change.</summary>
    public static class DeviceSensors
    {
        [ThreadStatic] private static Dictionary<DeviceDefDto, LaserSensor[]>? t_modes;

        /// <summary>The modes of a device type, in its order (<c>Eye</c> / <c>Day</c>, <c>NightVision</c>, <c>Thermal</c>; case-insensitive; an unknown name is skipped); empty for
        /// a type with none or only the eye (no mode to switch).</summary>
        public static LaserSensor[] ModesOf(DeviceDefDto? def)
        {
            if (def == null || def.Sensors.Count == 0) return Array.Empty<LaserSensor>();
            var cache = t_modes ??= new Dictionary<DeviceDefDto, LaserSensor[]>(ReferenceEqualityComparer.Instance);
            if (cache.TryGetValue(def, out var modes)) return modes;
            var list = new List<LaserSensor>(def.Sensors.Count);
            foreach (var name in def.Sensors)
            {
                string n = (name ?? "").Trim();
                LaserSensor m;
                if (string.Equals(n, "Day", StringComparison.OrdinalIgnoreCase)) m = LaserSensor.Eye;
                else if (!Enum.TryParse(n, ignoreCase: true, out m) || !Enum.IsDefined(m)) continue;
                if (!list.Contains(m)) list.Add(m);
            }
            modes = list.Count > 1 || (list.Count == 1 && list[0] != LaserSensor.Eye) ? list.ToArray() : Array.Empty<LaserSensor>();
            cache[def] = modes;
            return modes;
        }

        [ThreadStatic] private static Dictionary<long, LaserSensor[]>? t_byType;
        [ThreadStatic] private static Fdp.Interfaces.ITkbDatabase? t_byTypeOf;

        /// <summary>The modes of device type <paramref name="type"/> in the world's TKB, resolved once per type (0 B after — the steady tick does no TKB lookup).</summary>
        public static LaserSensor[] ModesOf(EntityRepository w, long type)
        {
            var db = w.HasSingletonManaged<Fdp.Interfaces.ITkbDatabase>() ? w.GetSingletonManaged<Fdp.Interfaces.ITkbDatabase>() : null;
            if (db == null) return Array.Empty<LaserSensor>();
            if (!ReferenceEquals(db, t_byTypeOf) || t_byType == null) { t_byType = new Dictionary<long, LaserSensor[]>(); t_byTypeOf = db; }
            if (t_byType.TryGetValue(type, out var modes)) return modes;
            modes = db.TryGetByType(type, out var t) ? ModesOf(t.GetDescriptor<DeviceDefDto>()) : Array.Empty<LaserSensor>();
            t_byType[type] = modes;
            return modes;
        }

        /// <summary>The sensor <paramref name="device"/>'s optic shows now (<see cref="LaserSensor.Eye"/> when it has none).</summary>
        public static LaserSensor Of(EntityRepository w, Entity device)
            => !device.IsNull && w.IsAlive(device) && w.IsComponentTypeRegistered<DeviceSensor>() && w.HasComponent<DeviceSensor>(device)
                ? w.GetComponentRO<DeviceSensor>(device).Mode : LaserSensor.Eye;

        /// <summary>The mode after <paramref name="presses"/> steps from <paramref name="current"/> through <paramref name="modes"/> (wrapping); a mode not in the list starts at the first.</summary>
        public static LaserSensor Step(ReadOnlySpan<LaserSensor> modes, LaserSensor current, int presses)
        {
            if (modes.Length == 0) return LaserSensor.Eye;
            int i = -1;
            for (int k = 0; k < modes.Length; k++) if (modes[k] == current) { i = k; break; }
            if (i < 0) return modes[0];
            if (presses <= 0) return current;
            return modes[(i + presses) % modes.Length];
        }

        /// <summary>
        /// One tick of the device's sensor (its own logic calls it, self only — the parallel rule): a device whose type has sensor modes starts on the first and steps by
        /// <paramref name="presses"/> (its <c>SENSOR</c> button since the last tick), written on a change (added WITH its value the first time); a device with none is untouched.
        /// </summary>
        public static void Follow(EntityRepository w, Entity self, int presses)
        {
            if (!w.IsComponentTypeRegistered<DeviceSensor>() || !w.IsComponentTypeRegistered<DeviceInfo>() || !w.HasComponent<DeviceInfo>(self)) return;
            var modes = ModesOf(w, w.GetComponentRO<DeviceInfo>(self).DeviceType);
            if (modes.Length == 0) return;
            bool has = w.HasComponent<DeviceSensor>(self);
            var now = has ? w.GetComponentRO<DeviceSensor>(self).Mode : modes[0];
            var next = Step(modes, now, presses);
            if (!has) w.AddComponent(self, new DeviceSensor { Mode = next });
            else if (next != now) w.SetComponent(self, new DeviceSensor { Mode = next });
        }
    }
}
