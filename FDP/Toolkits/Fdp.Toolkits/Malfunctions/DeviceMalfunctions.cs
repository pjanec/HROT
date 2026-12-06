using System;
using Fdp.Core;
using Fdp.Toolkit.Replication.Components;

namespace Fdp.Toolkit.Malfunctions
{
    /// <summary>
    /// ⭐ CE-2506 (docs/designs/malfunctions/DESIGN_Malfunctions.md §5a, MF-2) — what the four generic device malfunctions DO, at the two places every device type already passes
    /// through: the ONE press reader (<c>DevicePressReader</c> → <see cref="FilterPresses"/>) and the ONE HUD rule (<c>DeviceHuds.IsVisible</c> → <see cref="HidesHud"/>), plus the
    /// NO VIDEO banner (<see cref="VideoLost"/>). ⭐ No device type's own code changes: a new type gets them by construction. Reads and writes only the device itself; 0 B.
    /// </summary>
    public static class DeviceMalfunctions
    {
        public static readonly int PowerLoss = MalfunctionKinds.HashOf("device.power-loss");
        public static readonly int DisplayFault = MalfunctionKinds.HashOf("device.display-fault");
        public static readonly int InputFault = MalfunctionKinds.HashOf("device.input-fault");
        public static readonly int VideoLoss = MalfunctionKinds.HashOf("device.video-loss");

        /// <summary>The power-cycle: the number of POWER presses (off, then on) that end a <c>device.power-loss</c> Cleared.</summary>
        public const int PowerCyclePresses = 2;

        /// <summary>
        /// The presses a device's logic sees this tick, after its malfunctions: an INPUT FAULT drops every press; a POWER LOSS drops every press but the type's POWER button —
        /// and the second POWER press of the loss (off, on) ends it <see cref="MalfunctionExit.Cleared"/> (the trainee's own procedure). ⛔ A dropped press is never queued: the
        /// reader has already re-based its counters.
        /// </summary>
        public static void FilterPresses(EntityRepository w, Entity self, Span<int> moved)
        {
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return;
            ref readonly var ro = ref w.GetComponentRO<Malfunctions>(self);
            if (ro.Count == 0) return;
            bool input = MalfunctionOps.IsActive(in ro, InputFault), power = MalfunctionOps.IsActive(in ro, PowerLoss);
            if (!input && !power) return;
            int channel = power && !input ? PowerChannel(w, self) : -1;
            int presses = channel >= 0 && channel < moved.Length ? moved[channel] : 0;
            moved.Clear();
            if (presses <= 0) return;
            moved[channel] = presses;   // the POWER button still acts on the device (it turns itself off and on)
            ref var m = ref w.GetComponentRW<Malfunctions>(self);
            int row = MalfunctionOps.IndexOfNewest(in m, PowerLoss);
            if (row < 0) return;
            ref var r = ref m.Rows[row];
            r.Progress = (byte)Math.Min(byte.MaxValue, r.Progress + presses);
            if (r.Progress >= PowerCyclePresses)
            {
                double now = w.HasSingletonUnmanaged<GlobalTime>() ? w.GetSingletonUnmanagedRO<GlobalTime>().TotalTime : 0d;
                MalfunctionOps.EndRow(ref r, MalfunctionExit.Cleared, now, 0);
            }
        }

        /// <summary>The device's own HUD is not drawn: a power loss, a display fault or a video loss is active (the banner then shows the video loss).</summary>
        public static bool HidesHud(EntityRepository w, Entity self)
        {
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return false;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(self);
            return m.Count != 0 && (MalfunctionOps.IsActive(in m, PowerLoss) || MalfunctionOps.IsActive(in m, DisplayFault) || MalfunctionOps.IsActive(in m, VideoLoss));
        }

        /// <summary>The device is dark: a power loss is active (nothing is drawn, not even a banner).</summary>
        public static bool PowerLost(EntityRepository w, Entity self)
            => w.IsComponentTypeRegistered<Malfunctions>() && w.HasComponent<Malfunctions>(self) && MalfunctionOps.IsActive(in w.GetComponentRO<Malfunctions>(self), PowerLoss);

        /// <summary>The NO VIDEO banner shows: a video loss is active and the power is not lost.</summary>
        public static bool VideoLost(EntityRepository w, Entity self)
        {
            if (!w.IsComponentTypeRegistered<Malfunctions>() || !w.HasComponent<Malfunctions>(self)) return false;
            ref readonly var m = ref w.GetComponentRO<Malfunctions>(self);
            return MalfunctionOps.IsActive(in m, VideoLoss) && !MalfunctionOps.IsActive(in m, PowerLoss);
        }

        private static int PowerChannel(EntityRepository w, Entity self)
            => w.IsComponentTypeRegistered<TkbIdentity>() && w.HasComponent<TkbIdentity>(self)
                ? MalfunctionCatalog.Of(w).PowerChannelOf(w.GetComponentRO<TkbIdentity>(self).TkbType.Value) : -1;
    }
}
