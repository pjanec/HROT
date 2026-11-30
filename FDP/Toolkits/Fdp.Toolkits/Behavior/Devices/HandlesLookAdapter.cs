using System;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>
    /// ⭐⭐ CE-4749 (docs/designs/training/DESIGN_Training_Stations_And_Equipment.md §20 E-59, §21) — the CABIN GUNNER's HANDLES as a device source: two rate
    /// handles (TRAVERSE + = right, ELEVATION + = up, each −1 … 1) integrated into the device's LOOK RELATIVE TO ITS MOUNT (the yaw / pitch the encoder turns into
    /// an orientation — <c>DeviceLooks.Follow</c> puts it on the mount, so the device turns WITH the hull while the handles rest), and its buttons pressed on the
    /// device's own channels. ⭐ The ONE panel-IO seam (<see cref="IDevicePanelIo"/>, D-130): a <see cref="DeviceInputSource.Replica"/> source that OWNS the look —
    /// the station's virtual RMB-look steps back for that device (D-126). ⛔ It never touches the device's logic or state (the built <c>DesignatorBehavior</c>
    /// is unchanged, E-60). Station-local, main thread; 0 B per frame.
    /// </summary>
    public sealed class HandlesLookAdapter : IDevicePanelIo
    {
        /// <summary>A full handle slews the look this fast (rad/s, 30°/s — a gunner's handles, the RWS stick's order).</summary>
        public const float MaxRate = 30f * MathF.PI / 180f;
        /// <summary>The elevation's limits (rad): −20° … +60°.</summary>
        public const float PitchMin = -20f * MathF.PI / 180f, PitchMax = 60f * MathF.PI / 180f;

        private float _yaw, _pitch;

        public HandlesLookAdapter(Func<double>? clock = null)
        {
            Encoder = new DeviceInputEncoder(DeviceInputSource.Replica);
            if (clock is not null) Encoder.Clock = clock;
        }

        public DeviceInputSource Source => DeviceInputSource.Replica;
        public DeviceInputEncoder Encoder { get; }
        public bool OwnsLook => true;

        /// <summary>The look's yaw relative to the mount (rad, + = left).</summary>
        public float Yaw => _yaw;
        /// <summary>The look's pitch (rad, + = up).</summary>
        public float Pitch => _pitch;

        /// <summary>One frame of the handles: the rates integrated over <paramref name="dt"/> into the look, staged on <paramref name="device"/>'s orientation.</summary>
        public void Handles(Entity device, float traverse, float elevation, float dt)
        {
            if (dt > 0f)
            {
                _yaw -= Math.Clamp(traverse, -1f, 1f) * MaxRate * dt;   // traverse + = right = the yaw falling (yaw + = left, counter-clockwise)
                _pitch = Math.Clamp(_pitch + Math.Clamp(elevation, -1f, 1f) * MaxRate * dt, PitchMin, PitchMax);
                if (_yaw > MathF.PI) _yaw -= 2f * MathF.PI; else if (_yaw < -MathF.PI) _yaw += 2f * MathF.PI;
            }
            Encoder.SetOrientation(device, DeviceInputEncoder.Look(_yaw, _pitch));
        }

        /// <summary>A press of the device's button <paramref name="button"/> (the designator's POWER · LASE · CODE · RANGE).</summary>
        public void Press(Entity device, int button) => Encoder.Press(device, button);
    }
}
