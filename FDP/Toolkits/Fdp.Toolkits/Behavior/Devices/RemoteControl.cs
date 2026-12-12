using System.Runtime.InteropServices;
using Fdp.Core;

namespace Fdp.Toolkit.Behavior.Devices
{
    /// <summary>⭐ SD-S2c (§3.13c D-104 / D-110) — the command a ground station sends its drone (the GCS's mode as the drone obeys it).</summary>
    public enum RemoteMode : byte
    {
        /// <summary>The station is off: no radio ⇒ the drone's link is lost.</summary>
        Off = 0,
        /// <summary>On, not armed: the drone answers and stays down.</summary>
        Idle = 1,
        /// <summary>Armed on the ground: ready to take off.</summary>
        Armed = 2,
        /// <summary>Fly: from the ground it takes off to its hover height, then the sticks fly it (manual).</summary>
        Fly = 3,
        /// <summary>Land where it is.</summary>
        Land = 4,
        /// <summary>Return to the launch point and land.</summary>
        ReturnHome = 5,
    }

    /// <summary>
    /// ⭐⭐ Simulated devices SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-104) — THE GROUND STATION'S COMMAND, written by the station
    /// device's own logic ON ITSELF (live frames only, on change) and READ by the paired drone's own brain (<c>RemotePilot</c>, a declared tick-start read):
    /// the drone is flown THROUGH the device, never possessed. The pairing is <see cref="ControlledEntities"/> slot 0 (D-147). <see cref="Seq"/> moves on
    /// every MODE press, so the drone tells a new command from the standing one (a failsafe ends on a new command, D-107). The sticks are Mode 2, already
    /// mapped to the drone's frame: <see cref="Forward"/> / <see cref="Lateral"/> (+ left) / <see cref="Yaw"/> (a RATE, + left / counter-clockwise) /
    /// <see cref="Vertical"/> (+ up), each −1 … 1. Unmanaged, recorded; not authored.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.RemoteControl)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct RemoteControl
    {
        public RemoteMode Mode;
        public float Forward, Lateral, Yaw, Vertical;
        /// <summary>The gimbal's pitch (radians, 0 level … −π/2 straight down).</summary>
        public float CameraPitch;
        /// <summary>Bumped on every mode press.</summary>
        public uint Seq;
        /// <summary>⭐ CE-2508 (drone §9.2 DR-0) — how the sticks fly it: POS (0, the default — every pre-CE-2508 station) or ATTI. APPENDED.</summary>
        public RemoteStabilise Stabilise;
    }

    /// <summary>⭐ CE-2508 (drone §9.2 DR-0) — the flight mode switch: what a ground station's sticks ask its drone for.</summary>
    public enum RemoteStabilise : byte
    {
        /// <summary>Position: the sticks ask a velocity over the ground; centred, it holds its point against the wind (GPS).</summary>
        Pos = 0,
        /// <summary>Attitude: the sticks ask a tilt; centred, it levels and the wind carries it — nothing holds its point.</summary>
        Atti = 1,
    }

    /// <summary>⭐ SD-S2c (§3.13c D-109) — how a view bound to a device films through <see cref="DeviceView.Entity"/>.</summary>
    public enum DeviceViewMode : byte
    {
        /// <summary>At the entity's eye (a drone's camera), at <see cref="DeviceView.Pitch"/>.</summary>
        Eyes = 0,
        /// <summary>Behind it, looking along its flight (the missile's view, SD-S4b).</summary>
        Chase = 1,
        /// <summary>SD-S4c (sec 3.13f D-152) - on a WEAPON's sight: the camera at the weapon's turret looking along its replicated <c>TurretPose</c> (the ACTUAL aim, which lags the command), at the console's zoom.</summary>
        WeaponSight = 2,
    }

    /// <summary>
    /// ⭐⭐ Simulated devices SD-S2c (docs/designs/devices/DESIGN_Simulated_Devices.md §3.13c D-109) — ONE "a view follows an entity" rule: a view bound to a
    /// device whose <see cref="Entity"/> resolves on this node puts the camera on that entity (the station's existing <c>FollowCameraDriver</c> — at its eye at
    /// <see cref="Pitch"/> for <see cref="DeviceViewMode.Eyes"/>); none ⇒ the operator's own view. Written by the device's own logic ON ITSELF (in pause too:
    /// the gimbal is the device's state). Unmanaged, recorded; not authored.
    /// ⚠ AS BUILT: <see cref="Entity"/> is this node's handle (as <see cref="ControlledEntities"/>), not a network id — SD-C re-keys both by network id.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [ComponentId(GlobalComponentIds.DeviceView)]
    [DataPolicy(DataPolicy.NoScenario)]
    public struct DeviceView
    {
        public Entity Entity;
        public DeviceViewMode Mode;
        /// <summary>The camera's pitch below the entity's horizon (radians, 0 level … −π/2 down) — the gimbal.</summary>
        public float Pitch;
    }

    /// <summary>⭐ SD-S2c (D-109) — the one reader and the one writer of <see cref="DeviceView"/>.</summary>
    public static class DeviceViews
    {
        /// <summary>True when <paramref name="device"/> films through a live entity on this node: that entity, the mode and the pitch.</summary>
        public static bool TryTarget(EntityRepository w, Entity device, out Entity target, out DeviceViewMode mode, out float pitch)
        {
            target = Entity.Null; mode = default; pitch = 0f;
            if (device.IsNull || !w.IsAlive(device) || !w.IsComponentTypeRegistered<DeviceView>() || !w.HasComponent<DeviceView>(device)) return false;
            ref readonly var v = ref w.GetComponentRO<DeviceView>(device);
            if (v.Entity.IsNull || !w.IsAlive(v.Entity) || !w.HasComponent<SimTransform>(v.Entity)) return false;
            target = v.Entity; mode = v.Mode; pitch = v.Pitch;
            return true;
        }

        /// <summary>
        /// ⭐⭐ <c>CE-11109</c> (SD-S4c, DESIGN_Simulated_Devices D-152 / D-181) — THE pose of a <see cref="DeviceViewMode.WeaponSight"/> view, for every host (HROT's station, the gateway's player station; formerly
        /// <c>FpsCameraDriver.WeaponSightPose</c>): the weapon's SIGHT HEAD - at the point its sight line leaves from (<see cref="Fdp.Toolkit.Combat.ShotOrigin.Eye"/>, the roof gun's sensor, NOT the console in the cab) -
        /// looking along the console's commanded line (<see cref="FireControl.LayDir"/>), else along the barrel. False when <paramref name="device"/> has no WeaponSight view.
        /// </summary>
        public static bool WeaponSightPose(EntityRepository w, Entity device, out System.Numerics.Vector3 eye, out System.Numerics.Vector3 direction)
        {
            eye = default; direction = System.Numerics.Vector3.UnitX;
            if (device.IsNull || !TryTarget(w, device, out var weapon, out var mode, out _) || mode != DeviceViewMode.WeaponSight) return false;
            eye = Fdp.Toolkit.Combat.ShotOrigin.Eye(w, weapon, out _);
            if (w.IsComponentTypeRegistered<FireControl>() && w.HasComponent<FireControl>(device)
                && w.GetComponentRO<FireControl>(device).LayDir is var lay && lay.LengthSquared() > 0.25f) direction = System.Numerics.Vector3.Normalize(lay);
            else if (Fdp.Toolkit.Combat.Muzzle.TryOf(w, weapon, 0, out _, out var barrel) && barrel.LengthSquared() > 0.25f) direction = System.Numerics.Vector3.Normalize(barrel);   // no lay yet: along the barrel
            return true;
        }

        /// <summary>The world rotation of a view looking along <paramref name="direction"/> (HROT's frame: forward +X, up +Z): yaw about Z, then pitch.</summary>
        public static System.Numerics.Quaternion LookRotation(System.Numerics.Vector3 direction)
        {
            float yaw = System.MathF.Atan2(direction.Y, direction.X);
            float pitch = System.MathF.Asin(System.Math.Clamp(direction.Z, -1f, 1f));
            return System.Numerics.Quaternion.Concatenate(System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY, -pitch),
                                                          System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitZ, yaw));
        }

        /// <summary>Writes the device's own view on change (added WITH its value — the parallel rule).</summary>
        public static void Write(EntityRepository w, Entity self, in DeviceView next)
        {
            if (!w.IsComponentTypeRegistered<DeviceView>()) return;
            if (w.HasComponent<DeviceView>(self))
            {
                ref readonly var now = ref w.GetComponentRO<DeviceView>(self);
                if (now.Entity == next.Entity && now.Mode == next.Mode && now.Pitch == next.Pitch) return;
                w.SetComponent(self, next);
            }
            else w.AddComponent(self, next);
        }
    }
}
