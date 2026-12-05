using System;
using Fdp.Core;
using Fdp.Toolkit.Behavior.Components;
using Fdp.Toolkit.Tkb.Domain;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4810 G-4b (training design T-10 / T-17 — designed, never built) — THE ONE READER of a device's NAMED output: <c>DeviceDefDto.Outputs</c> names a slot of <c>DevicePanel.Values</c>;
    /// <see cref="TryRead"/> finds the device (the subject itself, or the first device in a man's kit whose type names the output) and reads that slot. A measure reads "HeartRate" here and knows nothing
    /// of a belt, a replica or a fake (T-10: a fake device is the same type with a synthetic source). Pure read, 0 B (string compares, no allocation).
    /// </summary>
    public static class DeviceOutputs
    {
        /// <summary>The slot (0-15) <paramref name="name"/> occupies in <paramref name="type"/>'s panel, or −1 (case-insensitive).</summary>
        public static int IndexOf(DeviceDefDto? type, string name)
        {
            if (type == null) return -1;
            var outs = type.Outputs;
            for (int i = 0; i < outs.Count; i++)
                if (string.Equals(outs[i].Name, name, StringComparison.OrdinalIgnoreCase) && outs[i].Index >= 0 && outs[i].Index < DevicePanelValues.Count) return outs[i].Index;
            return -1;
        }

        /// <summary>The value of the output <paramref name="name"/> of <paramref name="subject"/>: when it IS a device, that device's; else the first device in his kit (<see cref="PassengerBuffer"/>) whose type names it.
        /// False when there is none (no such device, no such output, no panel yet).</summary>
        public static bool TryRead(EntityRepository w, Entity subject, string name, out float value)
        {
            value = 0f;
            if (subject.IsNull || !w.IsAlive(subject) || !w.IsComponentTypeRegistered<DevicePanel>()) return false;
            if (DeviceMarker.IsDevice(w, subject)) return TryReadDevice(w, subject, name, out value);
            if (!w.IsComponentTypeRegistered<PassengerBuffer>() || !w.HasComponent<PassengerBuffer>(subject)) return false;
            ref readonly var seats = ref w.GetComponentRO<PassengerBuffer>(subject);
            for (int i = 0; i < PassengerBuffer.Capacity; i++)
            {
                var d = seats.Passengers[i];
                if (d.IsNull || !w.IsAlive(d) || !DeviceMarker.IsDevice(w, d)) continue;
                if (TryReadDevice(w, d, name, out value)) return true;
            }
            return false;
        }

        private static bool TryReadDevice(EntityRepository w, Entity device, string name, out float value)
        {
            value = 0f;
            int slot = IndexOf(DeviceTypes.Of(w, device), name);
            if (slot < 0 || !w.HasComponent<DevicePanel>(device)) return false;
            value = w.GetComponentRO<DevicePanel>(device).Values[slot];
            return true;
        }
    }
}
